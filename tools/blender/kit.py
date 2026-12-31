"""Models made with Blender: every shape is made three times, and the dense one is baked onto the light ones.

A Forge has the words of a Fine (tools/shapes.py), so a model file can use either. The difference is what comes out:

    dense   round things really round, every edge rounded, and all that is made inside "with m.baked()": bolts, welds, panel
            gaps, louvres. It is never in the game. Cycles measures it: normals, shade, edges and corners.
    near    levels 0 and 1: as written, edges with bevel=... cut once and lit as if they were round
    far     levels 2 and 3: no rounded edges, round things with half as many sides, nothing hidden inside others

Near and far have pieces of their own in the texture, both baked from the dense shape. So what is seen from the normal height
has the shade and the edges of the dense model too, and they are painted broader there, or nobody would see them.

    m = Forge(1024, seed)                m.box, slab, solid, face, disc, sheet, loft, lathe, tube, hose, write, place, part, only, same, both: see Fine
    with m.baked(): ...                  only in the dense shape
    with m.thin(): ...                   aerials and rails: no trace of them on the far levels
    with m.carve(): ...                  what is made inside is cut out of the last shape before it (closed shapes only)
    m.bolts(points, normal, radius)      heads of bolts            m.weld(points)       a bead of welding
    m.gap(points, normal, wide)          a gap between plates      m.outline(corners)   a gap around a plate, with bolts
"""
import sys
from contextlib import contextmanager
from pathlib import Path

import bpy  # first: it brings bmesh and mathutils with it
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import make_models as old  # noqa: E402
import shapes  # noqa: E402
from make_models import UP, noise, smooth, unit  # noqa: E402
from pack_models import save, write_glb  # noqa: E402
from skins import SIGNS  # noqa: E402

DENSE, NEAR, FAR = 0, 1, 2
# What a face is made of, for game/unit_skin.gdshaderinc. What is not named here is paint.
MADE = {name: code for code, names in {2: "gun iron steel darksteel dark blade track grille mesh rusty chain", 3: "clay canvas rope sack uniform strap net drill", 4: "wood", 5: "rubber tread black boots",
                                       6: "gilt brass ingot nuggets goldheap goldglass goldshade", 7: "glass lens sky_glass pane panes amber white_lamp lantern blue_glow visor sight crystal mirror_a mirror_b mirror_c mirror_d"}.items() for name in names.split()}
FARTHER = 100.0    # added to what is baked, because light is never below 0


class Shape:
    def __init__(self, make, bevel, crease, part, levels, stamp, flags):
        self.make, self.bevel, self.crease, self.part, self.levels, self.stamp = make, bevel, crease, part, levels, stamp
        self.baked, self.thin, self.keep = flags
        self.mirror, self.carved = None, []


class Forge(shapes.Fine):
    def __init__(self, size=1024, seed=1):
        super().__init__(size, seed)
        self.shapes, self._baked, self._thin, self._carving = [], False, False, None
        self._whole = False
        self.sharper = {}    # paints that get more points of the picture than others, and how much more: faces
        self.lighter = False    # True: level 1 leaves out small parts. Without it levels 0 and 1 are the same
        self.kept = range(4)    # which levels are written
        self.dusty = True    # False: a ship, which has no ground under it
        self.sizes, self.paints = [], []    # of each flat piece or skin
        self.signs, self.trodden = [], []
        self.recast = False    # True: large faces of enamel are walls
        self.told = False    # True: the shader is told what each face is made of, and the wear of its paint lies in place of its metal

    # ---- How it is kept ----

    @contextmanager
    def baked(self):
        before, self._baked = self._baked, True
        yield self
        self._baked = before

    @contextmanager
    def thin(self):
        before, self._thin = self._thin, True
        yield self
        self._thin = before

    @contextmanager
    def whole(self):
        """Nothing of it is left out, even where something lies over it: for skins that show between the parts on them."""
        before, self._whole = self._whole, True
        yield self
        self._whole = before

    @contextmanager
    def carve(self):
        self._carving = self.shapes[-1]
        yield self
        self._carving = None

    def both(self, name=None):
        """What is made inside is mirrored to the other side. It always shares the texture."""
        start = len(self.shapes)
        yield 1
        for shape in self.shapes[start:]:
            twin = Shape(shape.make, shape.bevel, shape.crease, shape.part, shape.levels, None, (shape.baked, shape.thin, shape.keep))
            twin.mirror, twin.carved = shape, shape.carved
            self.shapes.append(twin)
        marks = [mark for mark in self.marks if mark.setdefault("first", start) == start and "twin" not in mark]
        for mark in marks:
            mark["twin"] = True

    def _keep(self, make, bevel=0.0, crease=40):
        """make(quality) gives a list of (corners, material, places along and up the piece, its width and height)."""
        way, at = self.way.copy(), self.at.copy()

        def placed(quality):
            return [(np.asarray(points, float) @ way.T + at, *rest) for points, *rest in make(quality)]
        shape = Shape(placed, bevel, crease, self.part, self._shown() if self._levels else (0, 3), self._next_stamp(), (self._baked, self._thin, self._whole))
        if self._carving:
            self._carving.carved.append(shape)
        else:
            self.shapes.append(shape)

    def _next_stamp(self):
        if not self._stamp:
            return None
        made, first, count = self._stamp
        count[0] += 1
        if first:
            made.append(len(self.shapes))
            return None
        assert count[0] <= len(made), "with m.same(...): these shapes are not the same as the first ones of this name"
        return made[count[0] - 1]

    # ---- Flat pieces ----

    @staticmethod
    def _flat(points, material):
        points = np.asarray(points, float)
        area = sum(np.cross(points[n] - points[0], points[n + 1] - points[0]) for n in range(1, len(points) - 1))
        flat = unit(area)
        u = unit(np.cross(UP, flat)) if abs(flat[1]) < 0.9 else unit(points[1] - points[0]) if len(points) == 4 else np.array([1.0, 0, 0])
        v = np.cross(flat, u)
        place = np.stack([points @ u, points @ v], 1)
        low, span = place.min(0), np.maximum(np.ptp(place, 0), 1e-3)
        return points, material, np.stack([place[:, 0] - low[0] - span[0] / 2, place[:, 1] - low[1]], 1), span

    def face(self, points, material, normals=None, inner=None, coarse=None):
        self._keep(lambda q: [self._flat(np.asarray(points, float)[coarse] if coarse is not None and q == FAR else points, material)])

    def solid(self, faces, material, bevel=0.0):
        paints = material if isinstance(material, (list, tuple)) else [material] * len(faces)
        self._keep(lambda q: [self._flat(f, p) for f, p in zip(faces, paints)], bevel, 25)

    def box(self, centre, size, material, top=None, bottom=False, taper=(1, 1), skip="", bevel=0.0, shift=(0, 0)):
        x, y, z = np.asarray(size, float) / 2
        c = np.asarray(centre, float)
        p = lambda sx, sy, sz: c + [sx * x * (taper[0] if sy > 0 else 1) + (shift[0] if sy > 0 else 0), sy * y, sz * z * (taper[1] if sy > 0 else 1) + (shift[1] if sy > 0 else 0)]
        sides = {"Z": [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)], "z": [(1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1)],
                 "X": [(1, -1, 1), (1, -1, -1), (1, 1, -1), (1, 1, 1)], "x": [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)],
                 "Y": [(-1, 1, 1), (1, 1, 1), (1, 1, -1), (-1, 1, -1)]}
        if bottom or self._carving:
            sides["y"] = [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]
        self.solid([[p(*q) for q in corners] for name, corners in sides.items() if name not in skip],
                   [(top or material) if name == "Y" else material for name in sides if name not in skip], bevel)

    def slab(self, outline, y0, y1, material, top=None, inset=0.0, bevel=0.0, bottom=False, high=None):
        low = [np.array([x, y0, z]) for x, z in outline]
        high = [np.array([x, y1, z]) for x, z in high] if high else [np.array([x * (1 - inset), y1, z * (1 - inset)]) for x, z in outline]
        faces = [[low[a], low[(a + 1) % len(low)], high[(a + 1) % len(low)], high[a]] for a in range(len(low))] + [high]
        paints = [material] * len(low) + [top or material]
        if bottom or self._carving:
            faces.append(low[::-1])
            paints.append(material)
        self.solid(faces, paints, bevel)

    def disc(self, centre, normal, radius, material, sides=12):
        n = unit(normal)
        a = unit(np.cross(UP if abs(n[1]) < 0.9 else [0, 0, 1.0], n))
        b = np.cross(n, a)
        ring = lambda count: [np.asarray(centre, float) + radius * (a * np.cos(t) + b * np.sin(t)) for t in np.linspace(0, 2 * np.pi, count, endpoint=False)]
        self._keep(lambda q: [self._flat(ring(max(32, sides) if q == DENSE else sides if q == NEAR else max(5, (sides + 1) // 2)), material)])

    # ---- Skins ----

    def _grid(self, grid, material, closed, crease, coarse, quality):
        grid = np.asarray(grid, float)
        rows, columns = list(range(grid.shape[0])), list(range(grid.shape[1]))
        if quality == FAR and coarse is not None:
            rows, columns = list(coarse[0]), [c for c in coarse[1] if c < grid.shape[1]]
        elif quality == FAR and len(columns) > 7:
            columns = columns[::2] if closed else sorted({*columns[::2], columns[-1]})
        grid = grid[np.ix_(rows, columns)]
        if quality == DENSE:
            grid = finer(finer(grid, 1, closed, crease), 0, False, crease)
        if closed:
            grid = np.concatenate([grid, grid[:, :1]], 1)
        across = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(grid, axis=1), axis=2).max(0).clip(1e-4))])
        up = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(grid, axis=0), axis=2).max(1).clip(1e-4))])
        size = np.array([across[-1], up[-1]])
        faces = []
        for j in range(len(up) - 1):
            for i in range(len(across) - 1):
                corners = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)]
                points = np.array([grid[c] for c in corners])
                spots = np.array([(across[c[1]] - size[0] / 2, up[c[0]]) for c in corners])
                keep = [n for n in range(4) if np.linalg.norm(points[n] - points[n - 1]) > 1e-4]
                if len(keep) > 2:
                    faces.append((points[keep], material, spots[keep], size))
        return faces

    def sheet(self, grid, material, closed=False, crease=40, normals=None, coarse=None):
        self._keep(lambda q: self._grid(grid, material, closed, crease, coarse, q), 0, crease)

    def loft(self, sections, material, ends=True, crease=40, coarse=None, closed=True, bevel=0.0):
        sections = np.asarray(sections, float)
        paint = material if isinstance(ends, bool) else ends

        def make(q):
            faces = self._grid(sections, material, closed, crease, coarse, q)
            if ends:
                for section, turned in ((sections[-1], False), (sections[0], True)):
                    if np.ptp(section, 0).max() > 1e-3:
                        ring = section
                        if q == DENSE:
                            ring = finer(ring[None], 1, closed, crease)[0]
                        elif q == FAR and (coarse or len(ring) > 7):
                            ring = ring[[c for c in coarse[1] if c < len(ring)]] if coarse else ring[::2]
                        faces.append(self._flat(ring[::-1] if turned else ring, paint))
            return faces
        self._keep(make, bevel, crease)

    def lathe(self, base, profile, material, sides=16, cap=None, smooth=True, half=1.0, bevel=0.0):
        base = np.asarray(base, float)
        paints = material if isinstance(material, (list, tuple)) else [material] * (len(profile) - 1)
        paints = [paints[min(n, len(paints) - 1)] for n in range(len(profile) - 1)]

        def make(q):
            large = max(r for r, _ in profile) > 1.1    # large round things keep their outline to the end
            count = sides if not smooth or q == NEAR else max(40, sides * 2) if q == DENSE else max(5, int(np.ceil(sides * (0.72 if large else 0.5))))
            angles = np.linspace(0, 2 * np.pi * half, count + 1)
            ring = lambda r, y: np.stack([base[0] + np.sin(angles) * r, np.full(count + 1, base[1] + y), base[2] + np.cos(angles) * r], 1)
            faces, start = [], 0
            for n in range(1, len(profile)):
                if n == len(profile) - 1 or paints[n] != paints[start]:
                    rows = np.array([ring(max(r, 1e-6), y) for r, y in profile[start:n + 1]])
                    if q == DENSE and smooth:
                        rows = finer(rows, 0, False, 40)
                    faces += self._grid(rows[:, :-1] if half == 1 else rows, paints[start], half == 1, 40, (range(len(rows)), range(count + 1)), NEAR)
                    start = n
            if cap:
                faces.append(self._flat(ring(*profile[-1])[:-1], cap))
            return faces
        self._keep(make, bevel, 40 if smooth else 1)

    def tube(self, a, b, radius, material, sides=8, smooth=True, ends=True, thin=None, bevel=0.0):
        a, b = np.asarray(a, float), np.asarray(b, float)
        along = unit(b - a)
        side = unit(np.cross(along, UP if abs(along[1]) < 0.95 else [1, 0, 0]))
        other = np.cross(along, side)

        def make(q):
            count = sides if not smooth or q == NEAR else max(24, sides * 2) if q == DENSE else max(4, int(np.ceil(sides / 2)))
            turn = np.pi / 4 if not smooth and sides == 4 else 0
            ring = [side * np.cos(t + turn) + other * np.sin(t + turn) for t in np.linspace(0, 2 * np.pi, count, endpoint=False)]
            low, high = [a + d * radius for d in ring], [b + d * (radius if thin is None else thin) for d in ring]
            faces = self._grid([low, high], material, True, 50, ([0, 1], range(count + 1)), NEAR)
            if ends:
                faces += [self._flat(high, material), self._flat(low[::-1], material)]
            return faces
        self._keep(make, bevel, 50 if smooth else 1)

    def hose(self, points, radius, material, sides=6):
        points = np.asarray(points, float)

        def make(q):
            path = finer(points[:, None], 0, False, 100)[:, 0] if q == DENSE else points
            count = 14 if q == DENSE else sides if q == NEAR else max(3, sides // 2)
            ways = [unit(path[min(n + 1, len(path) - 1)] - path[max(n - 1, 0)]) for n in range(len(path))]
            side = unit(np.cross(ways[0], UP if abs(ways[0][1]) < 0.95 else [1, 0, 0]))
            rows = []
            for p, way in zip(path, ways):
                side = unit(side - way * (side @ way))
                other = np.cross(way, side)
                rows.append([p + radius * (side * np.cos(t) + other * np.sin(t)) for t in np.linspace(0, 2 * np.pi, count, endpoint=False)])
            return self._grid(rows, material, True, 70, (range(len(rows)), range(count + 1)), NEAR)
        self._keep(make, 0, 70)

    # ---- What the crew paints, and where it goes ----

    def sign(self, name, at, normal, high=0.4, up=None, turned=0.0, on="plain", first=0, last=1):
        """A sign from the picture of all signs (skins.py), just above a flat place. on="team": it lies on the colour of the side."""
        n = unit(normal)
        up = unit(np.asarray(up, float)) if up is not None else np.array([0, 0, 1.0]) if abs(n[1]) > 0.995 else UP
        right = unit(np.cross(up, n))
        up = np.cross(n, right)
        c, s = np.cos(turned), np.sin(turned)
        right, up = right * c + up * s, up * c - right * s
        x, y, wide, tall = SIGNS[name]
        half, rise = right * high * wide / tall / 2, up * high / 2
        at = np.asarray(at, float) + n * 0.007
        corners = np.array([at - half - rise, at + half - rise, at + half + rise, at - half + rise]) @ self.way.T + self.at
        spots = np.array([[x, y + tall], [x + wide, y + tall], [x + wide, y], [x, y]], float)
        spots = spots + (spots.mean(0) - spots) * 0.02    # a little air, or the neighbour shows
        self.signs.append((corners, self.way @ n, spots / 8, 14 if name in ("number", "joke", "tally", "chalk") else 15 if name == "habit" else 13, on == "team", self.part, (first, last)))

    def tread(self, at, radius=0.35, much=0.6):
        """Boots and hands come here: the paint has gone."""
        self.trodden.append((self.way @ np.asarray(at, float) + self.at, radius, much))

    # ---- What only the dense shape has ----

    def bolts(self, points, normal, radius=0.022, material="bolt", high=0.6):
        n = unit(normal)
        a = unit(np.cross(n, UP if abs(n[1]) < 0.9 else [1.0, 0, 0]))
        b = np.cross(n, a)
        with self.baked():
            for p in np.atleast_2d(np.asarray(points, float)):
                ring = lambda r, h: [p + n * h + r * (a * np.cos(t) + b * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 6, endpoint=False)]
                self.solid([[low, low2, top2, top] for low, low2, top, top2 in zip(ring(radius, -0.01), np.roll(ring(radius, -0.01), -1, 0), ring(radius * 0.86, radius * high), np.roll(ring(radius * 0.86, radius * high), -1, 0))] + [ring(radius * 0.86, radius * high)], material)

    def row(self, a, b, normal, step=0.22, radius=0.02, material="bolt"):
        """Bolts from a to b."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        self.bolts([a + (b - a) * t for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / step) + 1))], normal, radius, material)

    def weld(self, points, radius=0.018, material="weld"):
        with self.baked():
            self.hose(points, radius, material, 8)

    def gap(self, points, normal, wide=0.026, material="gap", closed=False):
        """A gap between plates. It floats above them and looks as if it went in."""
        points, n = np.asarray(points, float), unit(normal)
        if closed:
            points = np.concatenate([points, points[:2]])
        with self.baked():
            for a, b in zip(points[:-1], points[1:]):
                side = unit(np.cross(n, b - a)) * wide / 2
                along = unit(b - a) * wide * 0.3
                rows = [[a - along + side + n * wide * 0.5, a - along + n * wide * 0.12, a - along - side + n * wide * 0.5],
                        [b + along + side + n * wide * 0.5, b + along + n * wide * 0.12, b + along - side + n * wide * 0.5]]
                self._keep(lambda q, rows=rows: [self._flat([rows[0][k + 1], rows[1][k + 1], rows[1][k], rows[0][k]], material) for k in range(2)], 0, 1)

    def outline(self, corners, inset=0.09, bolts=0.0, wide=0.026, radius=0.018):
        """A gap around a flat plate, this far inside of its corners, and bolts every so many m."""
        corners = np.asarray(corners, float)
        middle = corners.mean(0)
        normal = unit(np.cross(corners[1] - corners[0], corners[2] - corners[0]))
        inner = np.array([c + (unit(corners[k - 1] - c) + unit(corners[(k + 1) % len(corners)] - c)) * inset for k, c in enumerate(corners)])
        self.gap(inner, normal, wide, closed=True)
        if bolts:
            for a, b in zip(inner, np.roll(inner, -1, 0)):
                move = lambda p: p + unit(middle - p) * 0.07
                self.row(move(a), move(b), normal, bolts, radius)


def finer(grid, axis, closed, crease, most=5):
    """Puts points between those along one axis, on a smooth curve, but keeps bends of more than crease degrees."""
    g = np.moveaxis(np.asarray(grid, float), axis, 0)
    count = len(g)
    if count < 3:
        return np.asarray(grid, float)
    limit = np.cos(np.radians(crease))
    at = lambda n: g[n % count] if closed else g[min(max(n, 0), count - 1)]
    norm = lambda v: v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))
    sharp = []
    for n in range(count):
        if not closed and n in (0, count - 1):
            sharp.append(True)
            continue
        a, b = at(n) - at(n - 1), at(n + 1) - at(n)
        real = (np.linalg.norm(a, axis=-1) > 1e-4) & (np.linalg.norm(b, axis=-1) > 1e-4)
        bend = (norm(a) * norm(b)).sum(-1)
        sharp.append(bool((bend[real] < limit).any()))
    out = []
    for n in range(count if closed else count - 1):
        p, q = at(n), at(n + 1)
        long = lambda v: np.linalg.norm(v, axis=-1, keepdims=True)
        chord = long(q - p)
        # Tangents as long as the piece, so uneven steps make no bumps.
        start = q - p if sharp[n] else norm(norm(p - at(n - 1)) + norm(q - p)) * chord
        end = q - p if sharp[(n + 1) % count] else norm(norm(q - p) + norm(at(n + 2) - q)) * chord
        for t in np.arange(most) / most:
            out.append((2 * t**3 - 3 * t**2 + 1) * p + (t**3 - 2 * t**2 + t) * start + (3 * t**2 - 2 * t**3) * q + (t**3 - t**2) * end)
    if not closed:
        out.append(g[-1])
    return np.moveaxis(np.array(out), 0, axis)


# ---- From shapes to triangles ----

class Soup:
    """Triangles, corner by corner: places, normals, which flat piece, and where on it."""

    def __init__(self, places, normals, patch, local):
        self.places, self.normals, self.patch, self.local, self.uv, self.shown = places, normals, patch, local, None, None

    def mirrored(self):
        flip = np.array([-1.0, 1, 1])
        twin = Soup(self.places[:, ::-1] * flip, self.normals[:, ::-1] * flip, self.patch, self.local[:, ::-1])
        return twin


def _mesh(model, faces, name, shared):
    """A bmesh with the piece of each face and the place on it."""
    mesh = bmesh.new()
    piece, local = mesh.faces.layers.int.new("patch"), mesh.loops.layers.uv.new("local")
    for points, material, spots, size in faces:
        if model.recast and material == "enamel" and min(size) > 0.9 and size[0] * size[1] > 4: material = "cast"    # what is as large as a wall is a wall
        key = (id(size), material)
        if key not in shared:
            shared[key] = len(model.paints)
            model.paints.append(material)
            model.sizes.append(size)
            model.hold.append(size)
        face = mesh.faces.new([mesh.verts.new(p) for p in points])
        face[piece] = shared[key]
        for loop, spot in zip(face.loops, spots):
            loop[local].uv = spot
    bmesh.ops.remove_doubles(mesh, verts=mesh.verts, dist=2e-4)
    return mesh


def _cut(model, mesh, carved, quality):
    """Cuts closed shapes out of a closed shape."""
    def thing(bm, name):
        data = bpy.data.meshes.new(name)
        bm.to_mesh(data)
        bm.free()
        made = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(made)
        return made
    body = thing(mesh, "body")
    for shape in carved:
        tool = thing(_mesh(model, shape.make(quality), "tool", {}), "tool")
        change = body.modifiers.new("cut", "BOOLEAN")
        change.operation, change.solver, change.object = "DIFFERENCE", "EXACT", tool
        done = bpy.data.meshes.new_from_object(body.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        body.modifiers.clear()
        body.data = done
        bpy.data.objects.remove(tool)
    out = bmesh.new()
    out.from_mesh(body.data)
    bpy.data.objects.remove(body)
    bmesh.ops.remove_doubles(out, verts=out.verts, dist=2e-4)
    return out


def soup_of(model, shape, quality):
    faces = shape.make(quality)
    mesh = _mesh(model, faces, "shape", {})
    if shape.carved and quality != FAR:
        mesh = _cut(model, mesh, shape.carved, quality)
    points = np.array([v.co for v in mesh.verts])
    least = np.sort(np.ptp(points, 0))[1] if len(points) else 1
    width = shape.bevel or min(0.016, 0.10 * least)
    if quality == DENSE and width > 0.0015 or quality == NEAR and shape.bevel:
        edges = [e for e in mesh.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > np.radians(max(28, shape.crease * 0.9))]
        if edges:
            bmesh.ops.bevel(mesh, geom=edges, offset=width, offset_type="OFFSET", segments=3 if quality == DENSE else 1, profile=0.5, affect="EDGES", clamp_overlap=True)
    bmesh.ops.triangulate(mesh, faces=mesh.faces)
    bmesh.ops.dissolve_degenerate(mesh, dist=1e-5, edges=mesh.edges)
    bmesh.ops.triangulate(mesh, faces=mesh.faces)
    mesh.verts.index_update()
    piece, local = mesh.faces.layers.int["patch"], mesh.loops.layers.uv["local"]
    corner = np.array([[l.vert.index for l in f.loops] for f in mesh.faces]).reshape(-1, 3)
    points = np.array([v.co for v in mesh.verts]).reshape(-1, 3)
    patch = np.array([f[piece] for f in mesh.faces], int)
    spots = np.array([[l[local].uv[:] for l in f.loops] for f in mesh.faces]).reshape(-1, 3, 2)
    mesh.free()
    places = points[corner]
    way = np.cross(places[:, 1] - places[:, 0], places[:, 2] - places[:, 0])
    size = np.linalg.norm(way, axis=1)
    flat = way / np.maximum(size, 1e-12)[:, None]
    # Large faces decide: then a cut edge looks round and the plates beside it stay flat.
    limit = np.cos(np.radians(max(shape.crease, 62) if quality != FAR and (shape.bevel or quality == DENSE) else shape.crease + (22 if quality == FAR else 0)))
    if quality == FAR and shape.crease <= 25:
        limit = np.cos(np.radians(20))
    # For each corner: all faces around its point that look nearly the same way, in one go for all corners.
    at, face = corner.reshape(-1), np.arange(len(corner)).repeat(3)
    order = np.argsort(at, kind="stable")
    count = np.bincount(at, minlength=len(points))
    start = np.concatenate([[0], np.cumsum(count)])[:-1]
    many = count[at]
    mine = np.arange(len(at)).repeat(many)
    other = face[order[start[at].repeat(many) + np.arange(len(mine)) - (np.cumsum(many) - many).repeat(many)]]
    good = (flat[other] * flat[face[mine]]).sum(1) > limit
    normals = np.stack([np.bincount(mine[good], flat[other[good], k] * size[other[good]], len(at)) for k in range(3)], 1)
    long = np.linalg.norm(normals, axis=1, keepdims=True)
    normals = np.where(np.bincount(mine[good], minlength=len(at))[:, None] > 0, normals / np.maximum(long, 1e-9), flat[face]).reshape(places.shape)
    if quality != DENSE and getattr(shape, "lean", None) is not None:
        normals[:] = shape.lean    # what looks up, but must not take the paint of a roof: see the shaders
    keep = size > 1e-10
    return Soup(places[keep], normals[keep], patch[keep], spots[keep])


def seen_faces(places, tree, below):
    """Which triangles anybody can see from outside."""
    turn = np.pi * (3 - np.sqrt(5))
    z = 1 - (np.arange(26) + 0.5) / 13
    ways = np.stack([np.sqrt(1 - z * z) * np.cos(turn * np.arange(26)), z, np.sqrt(1 - z * z) * np.sin(turn * np.arange(26))], 1)
    if not below:
        ways = ways[ways[:, 1] > -0.12]
    flat = np.cross(places[:, 1] - places[:, 0], places[:, 2] - places[:, 0])
    flat /= np.maximum(np.linalg.norm(flat, axis=1), 1e-12)[:, None]
    middle = places.mean(1)
    seen = np.zeros(len(places), bool)
    for n in range(len(places)):
        good = [Vector(w) for w in ways[ways @ flat[n] > 0.08]]
        # A large triangle is looked at in more places, or a wall behind a porch would vanish.
        long = max(np.linalg.norm(places[n] - places[n][[1, 2, 0]], axis=1))
        steps = min(12, 1 + int(long / 0.5))
        spots = [middle[n], *(middle[n] * 0.15 + places[n] * 0.85)]
        if steps > 1:
            spots += [places[n][0] + (places[n][1] - places[n][0]) * (i + 0.33) / steps + (places[n][2] - places[n][0]) * (j + 0.33) / steps for i in range(steps) for j in range(steps - i)]
        for start in spots:
            start = Vector(start + flat[n] * 0.002)
            if any(tree.ray_cast(start, w, 80)[0] is None for w in good):
                seen[n] = True
                break
    return seen


# ---- Blender ----

def _object(name, places, normals, extra=None, uv=None):
    """An object out of triangles. Corners at the same place are one point."""
    flat = places.reshape(-1, 3)
    _, first, same = np.unique(np.round(flat, 5), axis=0, return_index=True, return_inverse=True)
    same = same.reshape(-1, 3)
    thin = np.flatnonzero((same[:, 0] == same[:, 1]) | (same[:, 1] == same[:, 2]) | (same[:, 0] == same[:, 2]))    # a triangle with one point twice brings Blender down: it gets points of its own
    same[thin] = len(first) + np.arange(len(thin) * 3).reshape(-1, 3)
    first = np.concatenate([first, (thin[:, None] * 3 + np.arange(3)).reshape(-1)])
    data = bpy.data.meshes.new(name)
    data.vertices.add(len(first))
    data.vertices.foreach_set("co", flat[first].astype("f4").reshape(-1))
    data.loops.add(len(flat))
    data.loops.foreach_set("vertex_index", same.reshape(-1).astype("i4"))
    data.polygons.add(len(places))
    data.polygons.foreach_set("loop_start", np.arange(0, len(flat), 3, dtype="i4"))
    data.polygons.foreach_set("loop_total", np.full(len(places), 3, "i4"))
    data.update(calc_edges=True)
    data.shade_smooth()
    data.normals_split_custom_set(normals.reshape(-1, 3).astype("f4"))
    if extra is not None:
        layer = data.attributes.new("local", "FLOAT_VECTOR", "CORNER")
        layer.data.foreach_set("vector", extra.reshape(-1).astype("f4"))
    if uv is not None:
        data.uv_layers.new(name="map").data.foreach_set("uv", uv.reshape(-1).astype("f4"))
    thing = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(thing)
    return thing


def _choose(*things):
    for o in bpy.context.scene.objects:
        o.select_set(o in things)
    bpy.context.view_layer.objects.active = things[-1]


def unwrap(places, starts, weights, size):
    """Lays the triangles out in one square. starts: the first triangle of each shape, weights: how fine its texture is."""
    # Shapes that touch must not be sewn together, so each one is moved away from the others.
    # A long row would end where Blender's numbers are too coarse for small shapes, and it crashes: then they stand in a block.
    number = np.arange(len(starts) - 1)
    away = np.stack([number, number * 0, number * 0] if len(number) <= 300 else [number % 9, number // 9 % 9, number // 81], 1) * 100.0
    moved = places + np.repeat(away, np.diff(starts), 0)[:, None]
    thing = _object("flat", moved, np.zeros_like(moved) + [0, 1, 0], uv=np.zeros(places.shape[:2] + (2,)))
    _choose(thing)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=np.radians(60), island_margin=0.0, area_weight=0.3, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    layer = thing.data.uv_layers.active.data
    uv = np.empty(len(layer) * 2, "f4")
    layer.foreach_get("uv", uv)
    uv = uv.reshape(-1, 3, 2) * np.repeat(weights, np.diff(starts))[:, None, None]
    bpy.data.objects.remove(thing)
    return lay(uv.astype(float), np.repeat(np.arange(len(starts) - 1), np.diff(starts)), size)


def lay(uv, shape, size, gutter=2.0):
    """Puts the pieces of texture into one square, turned to their smallest box, with a gutter of so many points around them."""
    corners = np.concatenate([uv.reshape(-1, 2), np.repeat(shape, 3)[:, None]], 1)
    _, same = np.unique(np.round(corners, 6), axis=0, return_inverse=True)
    corner = same.reshape(-1, 3)
    group = np.arange(corner.max() + 1)
    while True:
        before, low = group.copy(), group[corner].min(1)
        for side in range(3):
            np.minimum.at(group, corner[:, side], low)
        group = group[group]
        if (group == before).all():
            break
    piece = np.unique(group[corner[:, 0]], return_inverse=True)[1]
    order = np.argsort(piece, kind="stable")
    members = np.split(order, np.flatnonzero(np.diff(piece[order])) + 1)
    turned, boxes = uv.copy(), []
    for mine in members:
        points = uv[mine].reshape(-1, 2)
        edges = (uv[mine] - np.roll(uv[mine], 1, 1)).reshape(-1, 2)
        edges = edges[np.argsort(-np.linalg.norm(edges, axis=1))[:14]]
        best = None
        for angle in {0.0, *np.round(-np.arctan2(edges[:, 1], edges[:, 0]), 5)}:
            c, s = np.cos(angle), np.sin(angle)
            at = points @ np.array([[c, s], [-s, c]])
            span = np.ptp(at, 0)
            if best is None or span[0] * span[1] < best[0] - 1e-12:
                best = (span[0] * span[1], at, span)
        at, span = best[1], best[2]
        if span[0] < span[1]:    # lying down
            at, span = np.stack([at[:, 1], -at[:, 0]], 1), span[::-1]
        turned[mine] = (at - at.min(0)).reshape(-1, 3, 2)
        boxes.append(span)
    boxes = np.array(boxes)
    low, high, found = 0.0, size / np.sqrt((boxes[:, 0] * boxes[:, 1]).sum()), None
    while found is None or high - low > 0.004 * high:
        scale = (low + high) / 2 if found is not None or low else high * 0.7
        spots = skyline(np.ceil(boxes * scale + 2 * gutter).astype(int), size)
        if spots is None:
            high = scale
        else:
            low, found = scale, (scale, spots)
    scale, spots = found
    for mine, spot, box in zip(members, spots, boxes):
        at = turned[mine] * scale
        if spot[2]:
            at = np.stack([box[1] * scale - at[..., 1], at[..., 0]], -1)
        turned[mine] = (at + spot[:2] + gutter) / size
    return turned


def skyline(boxes, size):
    """Places boxes (whole points, wide ones) from the bottom up, each where it ends lowest. Returns x, y and whether it stands, or None when there is no room."""
    top, spots = np.zeros(size, int), np.zeros((len(boxes), 3), int)
    windows = np.lib.stride_tricks.sliding_window_view
    for n in np.lexsort((-boxes[:, 0], -np.minimum(boxes[:, 1], boxes[:, 0]))):
        best = None
        for stands in (0, 1):
            w, h = boxes[n][::-1] if stands else boxes[n]
            if w > size or h > size:
                continue
            step = max(1, size // 512)
            under = windows(top, w)[::step].max(1)
            x = int(np.argmin(under))
            end = int(under[x]) + h
            # Of two equal places the one that leaves less air below.
            if best is None or end < best[0]:
                best = (end, x * step, int(under[x]), stands, w, h)
        if best is None or best[0] > size:
            return None
        end, x, y, stands, w, h = best
        spots[n] = x, y, stands
        top[x:x + w] = end
    return spots


class Oven:
    """Measures the dense shape and writes it into pictures of the light one."""

    def __init__(self, side):
        self.side, scene = side, bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.device, scene.cycles.use_denoising, scene.cycles.use_adaptive_sampling = "CPU", False, False
        scene.render.bake.margin = 0
        self.paint = bpy.data.materials.new("dense")
        self.paint.use_nodes = True
        self.nodes, self.links = self.paint.node_tree.nodes, self.paint.node_tree.links
        self.nodes.clear()
        out, self.glow = self.nodes.new("ShaderNodeOutputMaterial"), self.nodes.new("ShaderNodeEmission")
        self.links.new(self.glow.outputs[0], out.inputs[0])
        self.shift = self.nodes.new("ShaderNodeVectorMath")
        self.shift.operation, self.shift.inputs[1].default_value = "ADD", (FARTHER,) * 3
        self.where = self.nodes.new("ShaderNodeNewGeometry")
        self.local = self.nodes.new("ShaderNodeAttribute")
        self.local.attribute_name = "local"
        self.rim, self.deep = self.nodes.new("ShaderNodeAmbientOcclusion"), self.nodes.new("ShaderNodeAmbientOcclusion")
        self.rim.inside = True
        self.rim.samples = self.deep.samples = 12
        self.both = self.nodes.new("ShaderNodeCombineXYZ")
        self.links.new(self.rim.outputs["AO"], self.both.inputs[0])
        self.links.new(self.deep.outputs["AO"], self.both.inputs[1])
        self.target = bpy.data.materials.new("light")
        self.target.use_nodes = True
        self.picture = self.target.node_tree.nodes.new("ShaderNodeTexImage")
        self.target.node_tree.nodes.active = self.picture

    def bake(self, what, light, dense=None, samples=1, reach=0.05, side=None):
        """what: place, normal, local, edges, SHADE or BUMPS. dense: where it is measured, or None for the light shape itself."""
        scene, side = bpy.context.scene, side or self.side
        image = bpy.data.images.new(what, side, side, alpha=True, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set(np.zeros(side * side * 4, "f4"))
        self.picture.image = image
        source = {"place": self.where.outputs["Position"], "normal": self.where.outputs["Normal"], "local": self.local.outputs["Vector"]}.get(what)
        if source:
            self.links.new(source, self.shift.inputs[0])
            self.links.new(self.shift.outputs[0], self.glow.inputs[0])
        elif what == "edges":
            self.links.new(self.both.outputs[0], self.glow.inputs[0])
        light.data.materials.clear()
        light.data.materials.append(self.target)
        if dense is None:    # it glows itself, and still needs its picture
            light.data.materials[0] = self.paint
            inside = self.nodes.get("own") or self.nodes.new("ShaderNodeTexImage")
            inside.name, inside.image = "own", image
            self.nodes.active = inside
        scene.cycles.samples = samples
        for o in scene.objects:
            o.hide_render = o not in (light, dense, getattr(self, "ground", None))
        _choose(*[o for o in (dense, light) if o])
        kind = {"SHADE": "AO", "BUMPS": "NORMAL"}.get(what, "EMIT")
        bpy.ops.object.bake(type=kind, use_selected_to_active=dense is not None, cage_extrusion=reach, max_ray_distance=reach * 3.5 if dense else 0, margin=0, use_clear=False, normal_space="TANGENT")
        pixels = np.empty(side * side * 4, "f4")
        image.pixels.foreach_get(pixels)
        bpy.data.images.remove(image)
        return pixels.reshape(side, side, 4)[..., :3]
