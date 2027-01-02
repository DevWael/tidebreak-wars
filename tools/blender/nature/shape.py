"""
The words for plants: tubes for wood, sprays for leaves, blobs for the dark inside of a crown, fronds and blades.

A plant is made of opaque triangles only. Leaves with holes in a picture would cost a graphics card far more, and shimmer from
far away. Every spray knows its foot, so the shader can let it shrink into the branch: that is how one level of detail turns
into the next without a jump, and how a crown loses its leaves in a fire.

Each point has: place, normal, picture (the number of the tile in front of the point), and
  colour  r how much of the sky it sees, g the luck of its leaf, b how much it moves by itself, a 1 leaf, 0 wood
  foot    x y z where its spray grows, w how large the spray is when the next level takes over (0: gone, 1: as now)
"""
import gzip
import struct

import numpy as np

UP = np.array([0.0, 1.0, 0.0])
INSIDE = 4.0  # this much is added to the second number of the picture where it is the inside of a crown: plant.gdshader makes its leaves smaller there


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))


def ball(times):
    """A ball of triangles: 20, 80 or 320 of them."""
    g = (1 + 5 ** 0.5) / 2
    p = [unit(v) for v in [(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)]]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(times):
        middle, new = {}, []

        def half(a, b):
            key = (min(a, b), max(a, b))
            if key not in middle:
                p.append(unit(p[a] + p[b]))
                middle[key] = len(p) - 1
            return middle[key]
        for a, b, c in f:
            ab, bc, ca = half(a, b), half(b, c), half(c, a)
            new += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        f = new
    return np.array(p), np.array(f)


# The outline of a spray in its tile, x -1 to 1 and y 0 (foot) to 1 (tip), from near: tips and notches around a middle.
OUTLINES = {
    "broad": [(0, 0), (.42, .06), (.36, .22), (.95, .34), (.52, .50), (.80, .78), (.26, .70), (0, 1), (-.26, .70), (-.80, .78), (-.52, .50), (-.95, .34), (-.36, .22), (-.42, .06)],
    "small": [(0, 0), (.50, .12), (.42, .30), (.86, .52), (.44, .62), (.42, .92), (.02, .80), (-.30, 1), (-.42, .66), (-.92, .60), (-.46, .34), (-.56, .14)],
    "needle": [(0, 0), (.22, .22), (.98, .30), (.30, .44), (.66, .88), (.14, .58), (0, 1), (-.14, .58), (-.66, .88), (-.30, .44), (-.98, .30), (-.22, .22)],
    "long": [(0, 0), (.30, .16), (.62, .52), (.22, .48), (.30, .84), (0, 1), (-.30, .84), (-.22, .48), (-.62, .52), (-.30, .16)],
}


class Plant:
    def __init__(self, seed):
        self.dice = np.random.default_rng(seed)
        self.place, self.normal, self.uv, self.colour, self.foot, self.faces, self.count = [], [], [], [], [], [], 0

    def add(self, place, normal, uv, colour, foot, faces):
        n = len(place)
        self.place.append(np.asarray(place, float))
        self.normal.append(unit(normal))
        self.uv.append(np.asarray(uv, float))
        self.colour.append(np.broadcast_to(np.asarray(colour, float), (n, 4)))
        self.foot.append(np.broadcast_to(np.asarray(foot, float), (n, 4)))
        self.faces.append(np.asarray(faces, int) + self.count)
        self.count += n

    def triangles(self):
        return sum(len(f) for f in self.faces)

    def tube(self, path, radius, sides, tile, sky=0.7, sway=0.0, rough=0.0, repeat=1.0, foot=None, end=True, leaf=0.0, luck=0.5):
        """Wood along a path. radius: one number for each point of it."""
        path, radius = np.asarray(path, float), np.asarray(radius, float)
        along = unit(np.gradient(path, axis=0))
        side = unit(np.cross(along[0], [0.31, 0.1, 0.94]))
        a = np.linspace(0, 2 * np.pi, sides + 1)
        place, normal, uv, colour = [], [], [], []
        gone = 0.0
        for n, at in enumerate(path):
            side = unit(side - along[n] * (side @ along[n]))
            other = np.cross(along[n], side)
            out = np.cos(a)[:, None] * side + np.sin(a)[:, None] * other
            r = radius[n] * (1 + rough * np.sin(a * 3 + n * 1.9 + self.count))[:, None]
            place.append(at + out * r)
            normal.append(out)
            if n:
                gone += np.linalg.norm(at - path[n - 1])
            uv.append(np.stack([tile + 0.02 + 0.96 * np.abs(a / np.pi - 1), np.full(sides + 1, gone * repeat)], 1))
            colour.append(np.tile([sky if np.isscalar(sky) else sky[n], luck, sway * n / max(1, len(path) - 1), leaf], (sides + 1, 1)))
        w, faces = sides + 1, []
        for n in range(len(path) - 1):
            for i in range(sides):
                if radius[n] > 1e-4:
                    faces.append((n * w + i, n * w + i + 1, n * w + w + i))
                if radius[n + 1] > 1e-4:
                    faces.append((n * w + i + 1, n * w + w + i + 1, n * w + w + i))
        self.add(np.concatenate(place), np.concatenate(normal), np.concatenate(uv), np.concatenate(colour), [0, 0, 0, 1] if foot is None else foot, faces)

    def blob(self, centre, radii, times, tile, sky, soft=None, lumps=0.12, luck=0.3, sway=0.15, w=1.0):
        """The dark inside of a heap of leaves. sky: a function of the places."""
        shape, faces = ball(times)
        bump = 1 + lumps * np.sin(shape @ self.dice.normal(0, 3.4, (3, 3))).sum(1) / 1.7
        place = np.asarray(centre) + shape * bump[:, None] * radii
        normal = unit(shape / np.asarray(radii)) if soft is None else soft(place)
        uv = np.stack([tile + 0.5 + 0.44 * shape[:, 0], INSIDE + 0.5 + 0.44 * shape[:, 2]], 1)
        colour = np.stack([sky(place), np.full(len(place), luck), np.full(len(place), sway), np.ones(len(place))], 1)
        self.add(place, normal, uv, colour, [*centre, w], faces)

    def skin(self, middle, reach, tile, sky, soft, luck=0.35, sway=0.15):
        """One lumpy body around all heaps, for the crown of a tree far away. reach: how far the crown goes in a direction."""
        shape, faces = ball(1)
        place = np.asarray(middle) + shape * reach(shape)[:, None]
        faces = faces[(shape[faces].mean(1)[:, 1] > -0.45)]  # nobody sees it from below
        uv = np.stack([tile + 0.5 + 0.44 * shape[:, 0], INSIDE + 0.5 + 0.44 * shape[:, 2]], 1)
        colour = np.stack([sky(place), np.full(len(place), luck), np.full(len(place), sway), np.ones(len(place))], 1)
        self.add(place, soft(place), uv, colour, [*middle, 1], faces)

    def spray(self, foot, tip, face, wide, tile, normal, sky, level, luck, w, outline="broad", bend=0.25, sway=1.0):
        """A handful of leaves. foot and tip are places, face is where its flat side looks, normal how the crown is lit here."""
        along = tip - foot
        long_ = np.linalg.norm(along)
        along = along / long_
        across = unit(np.cross(along, face))
        flat = np.cross(across, along)
        if level == 0:
            line = np.array(OUTLINES[outline])
            line = line * (1 + self.dice.uniform(-.10, .10, line.shape))
            points = np.concatenate([[(0, 0.46)], line])
            n = len(line)
            faces = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]
        elif level == 1:
            # A forked one and a slim one by turns: together they look like leaves and not like folded paper.
            points = np.array([(0, 0), (.98, .74), (0, .66), (-.98, .82)] if luck < 0.5 else [(0, -.05), (.62, .42), (.04, 1.1), (-.60, .48)])
            faces = [(0, 1, 2), (0, 2, 3)]
        else:
            points = np.array([(-.62, .12), (.74, .22), (.05, 1.0)])
            faces = [(0, 1, 2)]
        x, y = points[:, 0], points[:, 1]
        # It hangs a little at the tip and on both sides, like a hand.
        drop = bend * long_ * (0.55 * (y - 0.4) ** 2 * np.sign(y - 0.4) + 0.75 * np.abs(x) * 0.42)
        place = foot + along * (y * long_)[:, None] + across * (x * wide * 0.5)[:, None] - flat * drop[:, None]
        light = unit(normal + 0.20 * across * x[:, None] + 0.16 * along * (y - 0.4)[:, None] + 0.12 * flat)
        uv = np.stack([tile + 0.5 + 0.485 * x, 1 - np.clip(y, 0.01, .99)], 1)
        deep = sky * (0.62 + 0.38 * np.clip(y * 1.35 + 0.18, 0, 1))
        colour = np.stack([deep, np.full(len(y), luck), sway * (0.25 + 0.75 * y), np.ones(len(y))], 1)
        self.add(place, light, uv, colour, [*foot, w], faces)

    def mesh(self):
        place, normal, uv, colour, foot = (np.concatenate(p) for p in (self.place, self.normal, self.uv, self.colour, self.foot))
        faces = np.concatenate(self.faces)
        return place, normal, uv, np.clip(colour, 0, 1), foot, faces


def sorted_(array):
    """The first bytes of all rows, then all second ones, and so on: numbers that are nearly the same pack a fifth better this way."""
    return np.frombuffer(array.tobytes(), "u1").reshape(len(array), -1).T.tobytes()


def write(path, shapes):
    """shapes: a list of forms, each a list of levels, each what Plant.mesh gives."""
    out = [struct.pack("<4sBB", b"PLN2", len(shapes), len(shapes[0]))]
    for levels in shapes:
        for place, normal, uv, colour, foot, faces in levels:
            assert len(place) < 65536
            out.append(struct.pack("<ii", len(place), faces.size))
            steps = np.diff(faces.reshape(-1).astype(int), prepend=0).astype("<i2")    # of the corners only how far each is from the one before: 0, -1, 1, -2 ...
            out += [sorted_(place.astype("<f4")), sorted_(normal.astype("<f4")), sorted_(uv.astype("<f4")), sorted_((colour * 255 + .5).astype("u1")), sorted_(foot.astype("<f2")), sorted_((steps << 1 ^ steps >> 15).astype("<u2"))]
    data = b"".join(out)
    path.write_bytes(gzip.compress(data, 9, mtime=0))
    return len(data)
