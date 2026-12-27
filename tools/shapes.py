"""Finer models for tools/make_models.py: shapes with rounded edges, smooth skins, real levels of detail, and more kinds of paint.

A model file makes a Fine instead of a Model. All shapes of Model are there with the same arguments, and these are new:

    m = Fine(1024, seed)
    m.box(centre, size, "enamel", bevel=0.04)        edges are rounded when it is near, and sharp when it is far
    m.slab(outline, y0, y1, "enamel", bevel=0.04)    the same for a plate
    m.sheet(grid, "enamel")                          a skin over rows of points. loft() makes hulls and bodies out of cross-sections
    m.disc(centre, normal, radius, material)         a round plate
    with m.only(0, 1): ...                           only in these levels of detail: 0 is the nearest, 3 the farthest
    with m.same("wheel"): ...                        the second time these shapes share the texture of the first time. Use it for
                                                     everything that comes more than once: the texture gets finer for all the rest
    for _ in m.both("skirt"): ...                    makes everything inside twice: as written, and mirrored to the other side of the
                                                     model (x becomes -x) with the same texture. Write it for the side with x > 0.
                                                     Without a name each side gets its own texture; words need that
    m.write("214", centre, normal, up, height)       paints words or a picture on whatever is there

Levels: 0 is seen in the pictures of the menus and from very near, 1 from near, 2 from the normal height, 3 from far. Aim at
about 12,000, 5,000, 1,800 and 600 triangles for a vehicle. Round things have half as many sides from level 2 on by themselves.
"""
import ctypes
import subprocess
import tempfile
from contextlib import contextmanager
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import make_models as old
from make_models import UP, Model, Spot, lattice, lines, noise, pack, smooth, unit
from pack_models import save, write_glb

FONT = Path(__file__).resolve().parent.parent / "game" / "fonts"


class Patch:
    """A piece of the texture. at(a, b) gives places and directions on the model for places on the piece, in m."""

    def __init__(self, wide, high, at, material, edge, inside=None):
        self.wide, self.high, self.at, self.material, self.edge, self.inside = max(wide, 1e-3), max(high, 1e-3), at, material, edge, inside


class Fine(Model):
    def __init__(self, size=1024, seed=1):
        super().__init__(size, seed)
        self.patches, self.marks, self._levels, self._stamp, self._stamps, self._flip = [], [], None, None, {}, False

    # ---- Which level, which texture ----

    @contextmanager
    def only(self, first, last=None):
        """What is made inside is only in the levels of detail from first to last."""
        before, self._levels = self._levels, (first, first if last is None else last)
        if before:
            self._levels = (max(before[0], self._levels[0]), min(before[1], self._levels[1]))
        yield self
        self._levels = before

    @contextmanager
    def same(self, name):
        """Made a second time, these shapes wear the texture of the first time. They must be the same shapes in the same order."""
        before = self._stamp
        first = name not in self._stamps
        self._stamp = (self._stamps.setdefault(name, []), first, [0])
        yield self
        self._stamp = before

    def both(self, name=None):
        """Twice: for the side with x > 0, and mirrored for the other one."""
        for flip in (False, True):
            self._flip = flip
            if name:
                with self.same(name):
                    yield 1
            else:
                yield 1
        self._flip = False

    def _shown(self):
        first, last = self._levels or (0, 3)
        return first, min(last, 3 if self.fine <= 0 else 2 - self.fine)

    def _patch(self, wide, high, at, material, edge, inside=None):
        if self._stamp and not self._stamp[1]:
            made, _, next_one = self._stamp
            next_one[0] += 1
            assert next_one[0] <= len(made), "with m.same(...): these shapes are not the same as the first ones of this name (tools/parts.py uses names too)"
            return made[next_one[0] - 1]
        if self._flip:
            here, at = at, lambda a, b: [v * [-1, 1, 1] for v in here(a, b)]
        self.patches.append(Patch(wide, high, at, material, edge, inside))
        if self._stamp:
            self._stamp[0].append(len(self.patches) - 1)
        return len(self.patches) - 1

    def _add(self, points, normals, spots, patch, material, first, last):
        if first <= last:
            points, normals, spots = np.asarray(points), np.asarray(normals), np.asarray(spots)
            if self._flip:
                points, normals, spots = points[::-1] * [-1, 1, 1], normals[::-1] * [-1, 1, 1], spots[::-1]
            self.faces.append(dict(points=points, normals=normals, spots=spots, patch=patch, material=material, part=self.part, first=first, last=last))

    # ---- Flat faces ----

    def face(self, points, material, normals=None, inner=None, coarse=None):
        """inner: the same face drawn a little smaller while it is near, for rounded edges. coarse: fewer corners from level 2 on."""
        points = np.asarray(points, float) @ self.way.T + self.at
        area = sum(np.cross(points[n] - points[0], points[n + 1] - points[0]) for n in range(1, len(points) - 1))
        flat = unit(area)
        u = unit(np.cross(UP, flat)) if abs(flat[1]) < 0.9 else unit(points[1] - points[0]) if len(points) == 4 else np.array([1.0, 0, 0])
        v = np.cross(flat, u)
        place = np.stack([points @ u, points @ v], 1)
        low, span = place.min(0), np.ptp(place, 0)
        height = (points @ flat).max()    # corners need not lie in one plane

        def at(a, b):
            where = u * (a + low[0])[..., None] + v * (b + low[1])[..., None] + flat * height
            return where, np.broadcast_to(flat, where.shape)

        def edge(a, b):
            far = np.full(a.shape, 9.0)
            for n in range(len(place)):
                c, d = place[n], place[(n + 1) % len(place)]
                along = unit(d - c)
                far = np.minimum(far, np.maximum(0, (a + low[0] - c[0]) * -along[1] + (b + low[1] - c[1]) * along[0]))
            return far

        middle = place.mean(0) - low

        def inside(a, b):
            """The same places, those outside of the face moved onto it."""
            x, y, most = a - middle[0], b - middle[1], np.ones(a.shape)
            for n in range(len(place)):
                c, d = place[n] - low - middle, place[(n + 1) % len(place)] - low - middle
                out = unit([d[1] - c[1], c[0] - d[0]])
                room, go = c @ out, x * out[0] + y * out[1]
                most = np.minimum(most, np.where(go > 1e-9, 0.97 * room / np.maximum(go, 1e-9), 1))
            return middle[0] + x * most.clip(0), middle[1] + y * most.clip(0)

        patch = self._patch(span[0], span[1], at, material, edge, inside)
        given = np.repeat(flat[None], len(points), 0) if normals is None else np.asarray(normals, float) @ self.way.T
        first, last = self._shown()
        if inner is not None:
            near = np.asarray(inner, float) @ self.way.T + self.at
            self._add(near, np.repeat(flat[None], len(near), 0), np.stack([near @ u, near @ v], 1) - low, patch, material, first, min(last, 1))
            first = max(first, 2)
        elif coarse is not None:
            self._add(points, given, place - low, patch, material, first, min(last, 1))
            points, given, place = points[coarse], given[coarse], place[coarse]
            first = max(first, 2)
        self._add(points, given, place - low, patch, material, first, last)

    def _edges(self, faces, bevel, material):
        """Rounded edges between the flat faces of a closed shape. faces: lists of corners, against the clock from outside. Returns the smaller faces."""
        key = lambda p: tuple(np.round(p, 4))
        corner, small, normal = {}, [], []
        for f in faces:
            f = np.asarray(f, float)
            flat = unit(sum(np.cross(f[n] - f[0], f[n + 1] - f[0]) for n in range(1, len(f) - 1)))
            count, made = len(f), []
            for n in range(count):
                a, b = unit(f[n - 1] - f[n]), unit(f[(n + 1) % count] - f[n])
                # So far inwards that the new edges lie one bevel away from the old ones, but never past the middle.
                sharp = np.linalg.norm(np.cross(a, b))
                far = min(bevel / max(sharp, 0.3), 0.45 * min(np.linalg.norm(f[n - 1] - f[n]), np.linalg.norm(f[(n + 1) % count] - f[n])))
                made.append(f[n] + (a + b) * far)
            small.append(np.array(made))
            normal.append(flat)
        for i, f in enumerate(faces):
            for n in range(len(f)):
                a, b = key(f[n]), key(f[(n + 1) % len(f)])
                corner.setdefault(a, []).append((small[i][n], normal[i]))
                corner.setdefault(("edge", a, b), (small[i][n], small[i][(n + 1) % len(f)], normal[i]))
        with self.only(0, 1):
            for name, (a, b, n) in [(k, v) for k, v in corner.items() if k[0] == "edge"]:
                other = corner.get(("edge", name[2], name[1]))
                if other is None or name[1] > name[2] or n @ other[2] > 0.985:
                    continue
                c, d, k = other
                self.sheet([[b, a], [c, d]], "edge:" + material, normals=[[n, n], [k, k]])
            for name, spots in corner.items():
                if name[0] == "edge" or len(spots) < 3:
                    continue
                points, ways = np.array([s[0] for s in spots]), np.array([s[1] for s in spots])
                out = unit(ways.sum(0))
                side = unit(np.cross(out, [0.31, 0.52, 0.8]))
                turned = np.argsort(np.arctan2((points - points.mean(0)) @ np.cross(out, side), (points - points.mean(0)) @ side))
                self.face(points[turned], "edge:" + material, ways[turned])
        return small

    def box(self, centre, size, material, top=None, bottom=False, taper=(1, 1), skip="", bevel=0.0, shift=(0, 0)):
        """taper: how much smaller the top is. skip: sides to leave out, such as "xX". shift: how far the top is moved along x and z."""
        x, y, z = np.asarray(size, float) / 2
        c = np.asarray(centre, float)
        p = lambda sx, sy, sz: c + [sx * x * (taper[0] if sy > 0 else 1) + (shift[0] if sy > 0 else 0), sy * y, sz * z * (taper[1] if sy > 0 else 1) + (shift[1] if sy > 0 else 0)]
        sides = {"Z": [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)], "z": [(1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1)],
                 "X": [(1, -1, 1), (1, -1, -1), (1, 1, -1), (1, 1, 1)], "x": [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)],
                 "Y": [(-1, 1, 1), (1, 1, 1), (1, 1, -1), (-1, 1, -1)]}
        if bottom:
            sides["y"] = [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]
        sides = {name: [p(*q) for q in corners] for name, corners in sides.items() if name not in skip}
        inner = self._edges(list(sides.values()), bevel, top or material) if bevel else [None] * len(sides)
        for (name, corners), small in zip(sides.items(), inner):
            self.face(corners, (top or material) if name == "Y" else material, inner=small)

    def slab(self, outline, y0, y1, material, top=None, inset=0.0, bevel=0.0, bottom=False, high=None):
        """A plate with any convex outline [(x, z), ...], counted against the clock as seen from above. high: another outline for its top."""
        low = [np.array([x, y0, z]) for x, z in outline]
        high = [np.array([x, y1, z]) for x, z in high] if high else [np.array([x * (1 - inset), y1, z * (1 - inset)]) for x, z in outline]
        faces = [[low[a], low[(a + 1) % len(low)], high[(a + 1) % len(low)], high[a]] for a in range(len(low))] + [high]
        paints = [material] * len(low) + [top or material]
        if bottom:
            faces.append(low[::-1])
            paints.append(material)
        inner = self._edges(faces, bevel, top or material) if bevel else [None] * len(faces)
        for corners, paint, small in zip(faces, paints, inner):
            self.face(corners, paint, inner=small)

    def solid(self, faces, material, bevel=0.0):
        """Any closed shape of flat faces, each against the clock from outside. material may be a list, one for each face."""
        paints = material if isinstance(material, (list, tuple)) else [material] * len(faces)
        inner = self._edges(faces, bevel, paints[0]) if bevel else [None] * len(faces)
        for corners, paint, small in zip(faces, paints, inner):
            self.face(corners, paint, inner=small)

    def disc(self, centre, normal, radius, material, sides=12):
        n = unit(normal)
        a = unit(np.cross(UP if abs(n[1]) < 0.9 else [0, 0, 1.0], n))
        b = np.cross(n, a)
        self.face([np.asarray(centre, float) + radius * (a * np.cos(t) + b * np.sin(t)) for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)], material, coarse=self._half(sides))

    @staticmethod
    def _half(count):
        return list(range(0, count, 2)) if count >= 8 else list(range(count))

    # ---- Skins ----

    def sheet(self, grid, material, closed=False, crease=40, normals=None, coarse=None):
        """
        A skin over rows of points: grid[row][column]. Columns go around against the clock and rows go up, as seen from outside.
        closed: the last column meets the first. crease: a bend of more degrees stays sharp.
        coarse: the rows and columns that are left from level 2 on, as (rows, columns). Without it, every second column of a round skin.
        """
        grid = np.asarray(grid, float) @ self.way.T + self.at
        if closed:
            grid = np.concatenate([grid, grid[:, :1]], 1)
        rows, columns = grid.shape[:2]
        # How long the skin is along its rows and columns, at the widest place.
        across = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(grid, axis=1), axis=2).max(0).clip(1e-4))])
        up = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(grid, axis=0), axis=2).max(1).clip(1e-4))])
        given = None if normals is None else np.asarray(normals, float) @ self.way.T

        def at(a, b):
            x, y = np.interp(a, across, np.arange(columns)), np.interp(b, up, np.arange(rows))
            i, j = np.minimum(x.astype(int), columns - 2), np.minimum(y.astype(int), rows - 2)
            s, t = (x - i)[..., None], (y - j)[..., None]
            p, q, r, w = grid[j, i], grid[j, i + 1], grid[j + 1, i], grid[j + 1, i + 1]
            where = (p * (1 - s) + q * s) * (1 - t) + (r * (1 - s) + w * s) * t
            way = np.cross((q - p) * (1 - t) + (w - r) * t, (r - p) * (1 - s) + (w - q) * s)
            return where, way / np.maximum(1e-9, np.linalg.norm(way, axis=-1, keepdims=True))

        # A closed skin has no border along its columns.
        edge = (lambda a, b: np.minimum(b, up[-1] - b).clip(0)) if closed else (lambda a, b: np.minimum(np.minimum(b, up[-1] - b), np.minimum(a, across[-1] - a)).clip(0))
        patch = self._patch(across[-1], up[-1], at, material, edge)
        first, last = self._shown()
        if coarse is None:
            coarse = (list(range(rows)), sorted({*range(0, columns, 2), columns - 1})) if columns > 7 and given is None else None
        if coarse is not None:
            self._skin(grid, across, up, list(range(rows)), list(range(columns)), closed, crease, given, patch, material, first, min(last, 1))
            self._skin(grid, across, up, *map(list, coarse), closed, crease + 25, given, patch, material, max(first, 2), last)
        else:
            self._skin(grid, across, up, list(range(rows)), list(range(columns)), closed, crease, given, patch, material, first, last)

    def _skin(self, grid, across, up, rows, columns, closed, crease, given, patch, material, first, last):
        if first > last:
            return
        g = grid[np.ix_(rows, columns)]
        a, b = across[columns], up[rows]
        way = np.cross(g[1:, 1:] - g[:-1, :-1], g[1:, :-1] - g[:-1, 1:])
        size = np.linalg.norm(way, axis=2, keepdims=True)
        way = way / np.maximum(size, 1e-9)
        high, wide = way.shape[:2]
        limit = np.cos(np.radians(crease))
        for j in range(high):
            for i in range(wide):
                if size[j, i, 0] < 1e-9:
                    continue
                ways = []
                for dj, di in ((0, 0), (0, 1), (1, 1), (1, 0)):
                    if given is not None:
                        ways.append(given[rows[j + dj], columns[i + di]])
                        continue
                    total = np.zeros(3)
                    for y in (j + dj - 1, j + dj):
                        for x in (i + di - 1, i + di):
                            if closed:
                                x %= wide
                            if 0 <= y < high and 0 <= x < wide and way[y, x] @ way[j, i] > limit:
                                total += way[y, x] * size[y, x]
                    ways.append(unit(total))
                corners = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)]
                points, spots = [g[c] for c in corners], [(a[c[1]], b[c[0]]) for c in corners]
                keep = [n for n in range(4) if np.linalg.norm(points[n] - points[n - 1]) > 1e-6]
                if len(keep) > 2:
                    self._add([points[n] for n in keep], [ways[n] for n in keep], [spots[n] for n in keep], patch, material, first, last)

    def loft(self, sections, material, ends=True, crease=40, coarse=None, closed=True):
        """A body out of cross-sections with the same number of points: each against the clock as seen from its front, from the back to the front."""
        grid = np.asarray(sections, float)
        self.sheet(grid, material, closed, crease, coarse=coarse)
        paint = material if isinstance(ends, bool) else ends
        if ends:
            half = coarse[1] if coarse else self._half(grid.shape[1])
            for section, turned in ((grid[-1], False), (grid[0], True)):
                if np.ptp(section, 0).max() > 1e-3:
                    order = list(range(len(section)))
                    self.face(section[::-1] if turned else section, paint, coarse=[order[::-1].index(n) for n in half if n < len(section)][::-1] if turned else [n for n in half if n < len(section)])

    def lathe(self, base, profile, material, sides=16, cap=None, smooth=True, half=1.0):
        base = np.asarray(base, float)
        angles = np.linspace(0, 2 * np.pi * half, sides + 1)
        ring = lambda r, y: np.stack([base[0] + np.sin(angles) * r, np.full(sides + 1, base[1] + y), base[2] + np.cos(angles) * r], 1)
        paints = material if isinstance(material, (list, tuple)) else [material] * (len(profile) - 1)
        paints = [paints[min(n, len(paints) - 1)] for n in range(len(profile) - 1)]
        start = 0
        for n in range(1, len(profile)):
            if n == len(profile) - 1 or paints[n] != paints[start]:
                rows = [ring(max(r, 1e-5), y) for r, y in profile[start:n + 1]]
                self.sheet([row[:-1] for row in rows] if half == 1 else rows, paints[start], half == 1, 40 if smooth else 1)
                start = n
        if cap:
            self.face(ring(*profile[-1])[:-1], cap, coarse=self._half(sides))

    def tube(self, a, b, radius, material, sides=8, smooth=True, ends=True, thin=None):
        """thin: another radius at its end."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        along = unit(b - a)
        side = unit(np.cross(along, UP if abs(along[1]) < 0.95 else [1, 0, 0]))
        other = np.cross(along, side)
        if not smooth and sides == 4:
            turn = np.pi / 4
        else:
            turn = 0
        ring = [side * np.cos(t + turn) + other * np.sin(t + turn) for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
        low, high = [a + d * radius for d in ring], [b + d * (radius if thin is None else thin) for d in ring]
        self.sheet([low, high], material, True, 50 if smooth else 1, coarse=None if smooth else ([0, 1], range(sides + 1)))
        if ends:
            self.face(high, material, coarse=self._half(sides) if smooth else None)
            self.face(low[::-1], material, coarse=self._half(sides) if smooth else None)

    def hose(self, points, radius, material, sides=6):
        """A bent pipe in one piece."""
        points = np.asarray(points, float)
        ways = [unit(points[min(n + 1, len(points) - 1)] - points[max(n - 1, 0)]) for n in range(len(points))]
        side = unit(np.cross(ways[0], UP if abs(ways[0][1]) < 0.95 else [1, 0, 0]))
        rows = []
        for p, way in zip(points, ways):
            side = unit(side - way * (side @ way))
            other = np.cross(way, side)
            rows.append([p + radius * (side * np.cos(t) + other * np.sin(t)) for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)])
        self.sheet(rows, material, True, 70)

    # ---- Words and pictures ----

    def write(self, what, centre, normal, up, height, colour=(0.05, 0.05, 0.055), strong=0.85, depth=0.25):
        """what: words, or a picture as an array from 0 to 1. Dark and strong colours stay; white would take the paint of the country."""
        if isinstance(what, str):
            font = ImageFont.truetype(str(next(FONT.glob("*Bold*.ttf"), None) or next(FONT.glob("*.ttf"))), 96)
            box = font.getbbox(what)
            image = Image.new("L", (box[2] - box[0] + 8, box[3] - box[1] + 8))
            ImageDraw.Draw(image).text((4 - box[0], 4 - box[1]), what, 255, font)
            what = np.asarray(image, float) / 255
        n, u = self.way @ unit(normal), self.way @ unit(up)
        flip = np.array([-1.0 if self._flip else 1.0, 1, 1])
        n, u = n * flip, u * flip
        self.marks.append(dict(picture=what, at=(self.way @ np.asarray(centre, float) + self.at) * flip, n=n, up=u, right=np.cross(u, n), height=height, wide=height * what.shape[1] / what.shape[0], colour=np.array(colour), strong=strong, depth=depth))


# ---- Paint ----

class Finish(old.Paint):
    """The kinds of paint for a Fine. Those that are not here come from Paint in make_models.py."""

    @staticmethod
    def worn(s, colour, amount=1.0, bare=(0.40, 0.41, 0.42)):
        """Thin chips along the edges, dust that settles low, and rain that runs down."""
        grain = noise(s.P, 0.16, 5)
        chips = (1 - smooth(0.006, 0.030, s.edge)) * smooth(0.52, 0.64, grain) * amount
        spots = smooth(0.735, 0.76, noise(s.P, 0.30, 15)) * 0.35 * amount
        bared = np.maximum(chips, spots)
        colour = colour * (1 - bared[..., None]) + np.array(bare) * bared[..., None]
        wall = 1 - abs(s.N[1])
        streak = smooth(0.54, 0.78, noise(s.P * [1, 0.10, 1], 0.30, 9)) * wall * 0.16
        foot = smooth(0.75, 0.10, s.P[..., 1]) * wall * smooth(0.25, 0.75, noise(s.P, 0.4, 19)) * 0.5
        cloud = (noise(s.P, 2.2, 3) - 0.5) * 0.14
        colour = colour * (1 - np.clip(streak, 0, 0.5) * amount)[..., None] * (1 + cloud)[..., None]
        dust = np.array([0.46, 0.39, 0.29]) * 0.75
        return colour * (1 - foot[..., None]) + dust * foot[..., None], bared

    @staticmethod
    def enamel(s, base=(0.86, 0.87, 0.88), step=(1.5, 1.1)):
        colour = np.broadcast_to(np.array(base), s.P.shape).copy()
        big = min(s.wide, s.high) > 0.8
        seam = np.maximum(lines(s.a, step[0], 0.016), lines(s.b, step[1], 0.016)) * big
        near = np.abs((s.a / step[0] + 0.5) % 1 - 0.5) * step[0]
        bolt = (np.abs(near - 0.07) < 0.016) * (np.abs((s.b / 0.22) % 1 - 0.5) < 0.075) * big
        colour, bared = Finish.worn(s, colour)
        colour *= (1 - 0.55 * seam - 0.30 * bolt)[..., None]
        return colour, 0.62 + 0.1 * bared, 0.05 + 0.6 * bared, 0, -0.012 * seam + 0.006 * bolt

    @staticmethod
    def plain(s):
        """Enamel without seams, for small or curved parts."""
        return Finish.enamel(s, step=(1e6, 1e6))

    @staticmethod
    def team(s):
        return Finish.enamel(s, (0.84, 0.84, 0.84))

    @staticmethod
    def pale(s):
        """Paint in a second tone, for hatches, boxes and covers that should stand out from the hull."""
        return Finish.enamel(s, (0.66, 0.67, 0.68), (1e6, 1e6))

    @staticmethod
    def shadow(s):
        """Paint in a dark tone: recesses and undersides."""
        return Finish.enamel(s, (0.44, 0.45, 0.46), (1e6, 1e6))

    @staticmethod
    def gun(s, base=(0.115, 0.12, 0.13)):
        """Dark metal that keeps its own colour under every coat."""
        colour, bared = Finish.worn(s, np.broadcast_to(np.array(base), s.P.shape).copy(), 0.7, (0.34, 0.35, 0.36))
        return colour, 0.42 + 0.1 * bared, 0.7, 0, 0

    @staticmethod
    def blade(s):
        """The blades of fans and propellers: dark and even, because spots would flicker when they turn."""
        return np.broadcast_to(np.array([0.085, 0.088, 0.095]), s.P.shape), 0.5, 0.4, 0, 0

    @staticmethod
    def dark(s):
        return Finish.gun(s, (0.060, 0.063, 0.070))

    @staticmethod
    def steel(s):
        colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.30, 0.31, 0.33]), s.P.shape).copy(), 0.8, (0.52, 0.53, 0.54))
        rust = smooth(0.62, 0.80, noise(s.P, 0.5, 71)) * 0.4
        return colour * (1 - rust[..., None]) + np.array([0.27, 0.15, 0.08]) * rust[..., None], 0.5 + 0.3 * rust, 0.6 - 0.5 * rust, 0, 0

    @staticmethod
    def rust(s):
        """Hot exhausts and old iron."""
        spots = noise(s.P, 0.22, 73)
        return np.array([0.26, 0.135, 0.075]) * (0.55 + 0.9 * spots)[..., None], 0.85, 0.25, 0, 0.004 * spots

    @staticmethod
    def rubber(s):
        dust = smooth(0.40, 0.75, noise(s.P, 0.3, 25)) * 0.10
        return np.array([0.040, 0.039, 0.038]) + dust[..., None] * np.array([1, 0.85, 0.62]), 0.93, 0.0, 0, 0

    @staticmethod
    def tread(s):
        """The running side of a tyre: blocks in two rows. a goes around."""
        row = s.b > s.high / 2
        block = np.abs(((s.a + row * 0.11 + np.abs(s.b - s.high / 2) * 0.35) / 0.22) % 1 - 0.5) * 2
        high = smooth(0.30, 0.42, 1 - block) * smooth(0.0, 0.03, np.abs(s.b - s.high / 2))
        dust = (0.05 + 0.10 * noise(s.P, 0.3, 25)) * (1 - 0.6 * high)
        return np.array([0.036, 0.035, 0.034]) * (0.35 + 0.9 * high)[..., None] + dust[..., None] * np.array([1, 0.85, 0.62]), 0.93, 0.0, 0, 0.03 * high

    @staticmethod
    def track(s):
        """Links of a track: a goes across, b along."""
        link = np.abs((s.b / 0.17) % 1 - 0.5) * 2
        gap = smooth(0.80, 0.95, link)
        pad = smooth(0.10, 0.18, np.abs(np.abs(s.a) / max(s.wide, 0.1) - 0.24) * 2) * (1 - gap)
        dust = noise(s.P, 0.35, 25) * 0.13
        colour = np.array([0.115, 0.108, 0.10]) * (1 - 0.75 * gap - 0.35 * pad)[..., None] + dust[..., None] * np.array([0.85, 0.68, 0.46])
        return colour, 0.8, 0.45, 0, -0.03 * gap - 0.012 * pad

    @staticmethod
    def glass(s):
        """Dark panes that mirror the sky, with a frame."""
        frame = 1 - smooth(0.025, 0.045, s.edge)
        sky = smooth(0.15, 0.95, s.b / max(s.high, 0.01) + 0.18 * s.a / max(s.wide, 0.1))
        streak = smooth(0.82, 0.88, np.abs((s.a * 0.8 - s.b) % 1.9 - 0.95) + 0.05) * 0.5
        colour = np.array([0.012, 0.022, 0.030]) + (0.10 * sky + 0.05 * streak)[..., None] * np.array([0.55, 0.85, 1.0])
        return colour * (1 - frame[..., None]) + 0.045 * frame[..., None], 0.34 + 0.4 * frame, 0.2, 0, 0.006 * frame

    @staticmethod
    def white_lamp(s):
        """The glass of a lamp, brighter in its middle."""
        far = np.hypot(s.a, s.b - s.high / 2) / max(0.01, min(s.wide, s.high) / 2)
        return np.array([0.80, 0.86, 0.90]) * (1 - 0.45 * smooth(0.35, 0.95, far))[..., None], 0.2, 0.1, 0.30 * (1 - smooth(0.4, 0.9, far)) + 0.11, 0

    @staticmethod
    def lens(s):
        """An eye: dark blue, with a light spot."""
        return np.array([0.02, 0.05, 0.09]) + (0.45 * smooth(0.10, 0.0, np.abs(s.b - s.high * 0.72)) * smooth(0.12, 0.0, np.abs(s.a + s.wide * 0.15)))[..., None] * np.array([0.6, 0.85, 1.0]), 0.1, 0.4, 0, 0

    @staticmethod
    def grille(s):
        bar = smooth(0.35, 0.6, np.abs((s.b / 0.11) % 1 - 0.5) * 2)
        bar = np.maximum(bar, 1 - smooth(0.03, 0.05, s.edge))
        return np.array([0.15, 0.155, 0.165]) * bar[..., None] + 0.010, 0.6, 0.5, 0, 0.025 * bar

    @staticmethod
    def mesh(s):
        """Wire over a dark hole."""
        wire = np.maximum(lines(s.a, 0.10, 0.018), lines(s.b, 0.10, 0.018))
        wire = np.maximum(wire, 1 - smooth(0.03, 0.05, s.edge))
        return np.array([0.15, 0.155, 0.16]) * wire[..., None] + 0.012, 0.7, 0.4, 0, 0.012 * wire

    @staticmethod
    def canvas(s):
        fold = noise(s.P * [1, 0.35, 1], 0.28, 33)
        weave = 0.94 + 0.12 * noise(s.P, 0.03, 34, 1)
        return np.array([0.205, 0.180, 0.125]) * (0.60 + 0.8 * fold)[..., None] * weave[..., None], 0.95, 0.0, 0, 0.03 * fold

    @staticmethod
    def wood(s):
        grain = noise(s.P * [1, 1, 0.12], 0.07, 35)
        plank = lines(s.a, 0.22, 0.012)
        return np.array([0.27, 0.17, 0.09]) * (0.6 + 0.7 * grain)[..., None] * (1 - 0.6 * plank)[..., None], 0.9, 0.0, 0, -0.01 * plank

    @staticmethod
    def rope(s):
        turnv = np.abs(((s.b + s.a) / 0.06) % 1 - 0.5) * 2
        return np.array([0.24, 0.19, 0.12]) * (0.5 + 0.6 * turnv)[..., None], 0.95, 0.0, 0, 0.01 * turnv

    @staticmethod
    def brass(s):
        return Finish.gun(s, (0.36, 0.25, 0.09))

    @staticmethod
    def red(s):
        colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.50, 0.055, 0.035]), s.P.shape).copy())
        return colour, 0.45, 0.1, 0, 0

    @staticmethod
    def yellow(s):
        colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.74, 0.47, 0.05]), s.P.shape).copy())
        return colour, 0.5, 0.1, 0, 0

    @staticmethod
    def hazard(s):
        bar = smooth(0.46, 0.52, np.abs(((s.a + s.b) / 0.55) % 1 - 0.5) * 2)
        colour = np.array([0.74, 0.50, 0.05]) * bar[..., None] + 0.045 * (1 - bar[..., None])
        return Finish.worn(s, colour, 1.2)[0], 0.6, 0.1, 0, 0

    @staticmethod
    def antiskid(s):
        """Rough grey deck, darker than the hull."""
        grit = noise(s.P, 0.05, 36, 1)
        colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.30, 0.31, 0.32]), s.P.shape).copy(), 0.5)
        return colour * (0.82 + 0.36 * grit)[..., None], 0.95, 0.0, 0, 0.004 * grit

    @staticmethod
    def concrete(s, base=(0.60, 0.585, 0.56), slab=3.0):
        """Walls and floors cast in boards, with stains and thin joints."""
        colour = np.broadcast_to(np.array(base), s.P.shape).copy()
        joint = np.maximum(lines(s.a, slab, 0.035), lines(s.b, slab, 0.035)) * (max(s.wide, s.high) > slab)
        board = 0.965 + 0.07 * lattice(np.stack([np.floor(s.b / 0.35), s.b * 0, np.floor(s.a / slab + 0.5)], -1), 44)
        hole = smooth(0.055, 0.035, np.hypot((s.a + 0.75) % 1.5 - 0.75, (s.b + 0.75) % 1.5 - 0.75)) * (min(s.wide, s.high) > 1.8) * (abs(s.N[1]) < 0.5)
        wall = 1 - abs(s.N[1])
        run = smooth(0.54, 0.80, noise(s.P * [1, 0.08, 1], 0.55, 9)) * wall * 0.26
        colour *= (0.88 + 0.24 * noise(s.P, 1.8, 13, 4))[..., None] * board[..., None]
        stain = smooth(0.60, 0.80, noise(s.P, 1.5, 41)) * 0.18
        chips = (1 - smooth(0.02, 0.07, s.edge)) * smooth(0.50, 0.62, noise(s.P, 0.25, 5)) * 0.35
        colour = colour * (1 - chips[..., None]) + np.array([0.70, 0.68, 0.64]) * chips[..., None]
        return colour * (1 - 0.42 * joint - 0.5 * hole - run - stain)[..., None], 0.92, 0.0, 0, -0.02 * joint - 0.02 * hole


def paint(name, s):
    edge = name.startswith("edge:")
    name = name.removeprefix("edge:")
    made = list(getattr(Finish, name)(s))
    if edge:
        # Rounded edges are where paint wears off first.
        rub = smooth(0.42, 0.66, noise(s.P, 0.20, 5)) * 0.6 * (np.asarray(made[3]) < 0.1)
        made[0] = np.asarray(made[0]) * (1 + 0.30 * rub[..., None])
    return made


# ---- From shapes to files ----

_sky = None


def sky(points, normals, triangles, ground, reach, rays=64):
    """How much of the sky each point sees. In C when there is a compiler, because it is a hundred times faster."""
    global _sky
    if _sky is None:
        _sky = False
        with tempfile.TemporaryDirectory() as folder:
            for threads in (["-fopenmp"], []):    # not every compiler can use all processors
                library = Path(folder) / "sky.so"
                try:
                    subprocess.run(["cc", "-O3", *threads, "-shared", "-fPIC", str(Path(__file__).parent / "sky.c"), "-o", str(library), "-lm"], check=True, capture_output=True)
                    _sky = ctypes.CDLL(str(library)).sky
                    _sky.argtypes = [np.ctypeslib.ndpointer("f4"), ctypes.c_int, np.ctypeslib.ndpointer("f4"), np.ctypeslib.ndpointer("f4"), ctypes.c_int, np.ctypeslib.ndpointer("f4"), ctypes.c_int, ctypes.c_float, ctypes.c_int, np.ctypeslib.ndpointer("f4", flags="W")]
                    break
                except (OSError, subprocess.CalledProcessError):
                    continue
    if not _sky:
        return old.shade(points, normals, triangles, ground, reach)
    u, v = (np.arange(rays) + 0.5) / rays, (np.arange(rays) * 0.6180339887) % 1
    local = np.stack([np.sqrt(u) * np.cos(2 * np.pi * v), np.sqrt(u) * np.sin(2 * np.pi * v), np.sqrt(1 - u)], 1)
    seen = np.zeros(len(points), "f4")
    flat = lambda x: np.ascontiguousarray(x, "f4").reshape(-1)
    _sky(flat(triangles), len(triangles), flat(points), flat(normals), len(points), flat(local), rays, reach, int(ground), seen)
    return seen


def inwards(model, triangles, larger):
    """Tells of faces that can only be seen from behind: they are drawn as holes, and their corners are in the wrong order."""
    faces = [f for f in model.faces if f["first"] <= 1 <= f["last"]]
    middle = np.array([f["points"].mean(0) for f in faces]) * larger
    ways = np.array([unit(sum(np.cross(f["points"][n] - f["points"][0], f["points"][n + 1] - f["points"][0]) for n in range(1, len(f["points"]) - 1))) for f in faces])
    front, back = sky(middle, ways, triangles, False, 5.0), sky(middle, -ways, triangles, False, 5.0)
    wrong = [(f["material"], tuple(float(c) for c in np.round(f["points"].mean(0), 1))) for f, a, b in zip(faces, front, back) if b > 0.45 and b > a + 0.25]
    if wrong:
        print(f"  {len(wrong)} faces look inwards, such as {wrong[::max(1, len(wrong) // 6)][:6]}")


def build(model, out, ground=True, larger=1.0, quick=False):
    """larger: a small thing is painted as if it were so many times its size, so that panels, rivets and dirt fit it. quick: a rough texture, to look at the shape."""
    side, patches = model.size // (2 if quick else 1), model.patches
    for p in patches:
        p.w, p.h = p.wide * larger, p.high * larger
    density = side / np.sqrt(sum((p.w + 0.05) * (p.h + 0.05) for p in patches))
    while True:
        sizes = [tuple(int(np.ceil(max(2, s * density))) + 4 for s in (p.w, p.h)) for p in patches]
        spots = pack(sizes, side)
        if spots:
            break
        density *= 0.985
    corners = [(f["points"][0], f["points"][n], f["points"][n + 1]) for f in model.faces if f["first"] <= 1 <= f["last"] for n in range(1, len(f["points"]) - 1)]
    triangles = np.array(corners) * larger
    # The shade is soft, so a few points for each piece are enough. All of them are measured in one go.
    grids, points, ways = [], [], []
    for p in patches:
        many = [max(2, min(24, int(np.ceil(e / 0.30)) + 1)) for e in (p.w, p.h)]
        a, b = np.meshgrid(np.linspace(0.04, 0.96, many[0]) * p.wide, np.linspace(0.04, 0.96, many[1]) * p.high)
        where, way = p.at(*(p.inside(a, b) if p.inside else (a, b)))
        grids.append(a.shape)
        points.append((where + way * getattr(model, "off", 0)).reshape(-1, 3) * larger)    # off: a bent cloth would throw dark spots on itself, so it is measured a little in front of it
        ways.append(way.reshape(-1, 3))
    light = sky(np.concatenate(points), np.concatenate(ways), triangles, ground, 5.0 if larger <= 1 else 7.0)
    inwards(model, triangles, larger)
    colour, detail = np.zeros((side, side, 4)), np.zeros((side, side, 4))
    detail[..., :3] = (0.5, 0.5, 0.8)
    start = 0
    for p, (w, h), (x, y), grid in zip(patches, sizes, spots, grids):
        seen = light[start:start + grid[0] * grid[1]].reshape(grid)
        start += grid[0] * grid[1]
        # Pieces are at least two points wide, so each one has its own scale along both sides.
        p.scale, p.origin = np.array([(w - 4) / p.wide, (h - 4) / p.high]), np.array([x + 2, y + 2])
        rows, columns = np.mgrid[0:h, 0:w]
        a, b = (columns - 1.5) / p.scale[0], (h - 2.5 - rows) / p.scale[1]
        s = Spot()
        where, way = p.at(a.clip(0, p.wide), b.clip(0, p.high))
        s.P, s.N = where * larger, np.moveaxis(way, -1, 0)
        s.a, s.b, s.wide, s.high = (a - p.wide / 2) * larger, b * larger, p.w, p.h
        s.edge = np.broadcast_to(p.edge(a, b) * larger, a.shape)
        rgb, rough, metal, glow, bump = paint(p.material, s)
        rgb = np.broadcast_to(np.asarray(rgb, float), (h, w, 3)).copy()
        for mark in model.marks:
            to = where - mark["at"]
            across, up, deep = to @ mark["right"], to @ mark["up"], to @ mark["n"]
            inside = (np.abs(across) < mark["wide"] / 2) & (np.abs(up) < mark["height"] / 2) & (np.abs(deep) < mark["depth"]) & (way @ mark["n"] > 0.55)
            if inside.any():
                tall, broad = mark["picture"].shape
                i = ((0.5 - up / mark["height"]) * tall).clip(0, tall - 1).astype(int)
                j = ((across / mark["wide"] + 0.5) * broad).clip(0, broad - 1).astype(int)
                strong = (mark["picture"][i, j] * inside * mark["strong"] * smooth(0.25, 0.40, noise(s.P, 0.12, 8)))[..., None]
                rgb = rgb * (1 - strong) + mark["colour"] * strong
        seen = np.asarray(Image.fromarray(seen[::-1].astype("f4")).resize((w, h), Image.BICUBIC)).clip(0, 1)
        shine = np.where(np.asarray(glow) > 0.1, 1.0, 0.26 + 0.80 * seen)
        patch = np.zeros((h, w, 4))
        patch[..., :3], patch[..., 3] = rgb * shine[..., None], glow
        colour[y:y + h, x:x + w] = patch
        bump = np.broadcast_to(np.asarray(bump, float), (h, w)) * density
        dy, dx = np.gradient(bump)
        normal = np.stack([-dx, dy, np.ones_like(dx)], -1)
        normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
        patch = np.zeros((h, w, 4))
        patch[..., 0], patch[..., 1], patch[..., 2], patch[..., 3] = normal[..., 0] * 0.5 + 0.5, normal[..., 1] * 0.5 + 0.5, rough, metal
        detail[y:y + h, x:x + w] = patch
    levels = []
    for level in range(4):
        place, normal, uv, extra, index, start = [], [], [], [], [], 0
        for f in model.faces:
            if not f["first"] <= level <= f["last"]:
                continue
            p, k = patches[f["patch"]], len(f["points"])
            spot = f["spots"].clip(0, (p.wide, p.high)) * p.scale
            place.append(f["points"])
            normal.append(f["normals"])
            uv.append((p.origin + np.stack([spot[:, 0], p.high * p.scale[1] - spot[:, 1]], 1)) / side)
            extra.append(np.repeat([[f["part"], float(f["material"].endswith("team"))]], k, 0))
            index.append(np.array([(0, n, n + 1) for n in range(1, k - 1)]).reshape(-1) + start)
            start += k
        place, normal, uv, extra = (np.concatenate(c).astype("<f4") for c in (place, normal, uv, extra))
        # Corners that are the same in everything are kept once.
        _, first, same = np.unique(np.round(np.concatenate([place, normal, uv, extra], 1), 5), axis=0, return_index=True, return_inverse=True)
        levels.append((level, [place[first], normal[first], uv[first], extra[first], same.reshape(-1)[np.concatenate(index)].astype("<u4")]))
    out.parent.mkdir(parents=True, exist_ok=True)
    write_glb(out.with_suffix(".glb"), levels, True)
    byte = lambda p: (np.clip(p, 0, 1) * 255 + 0.5).astype("u1")
    save(out.with_name(out.name + "_colour.webp"), byte(colour))
    save(out.with_name(out.name + "_detail.webp"), byte(detail), 95)
    print(f"{out.name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels) + f", {density * larger:.0f} points a m, {len(patches)} pieces of texture")
