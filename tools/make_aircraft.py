#!/usr/bin/env python3
"""Makes the models that the asset pack does not have: aircraft and drones of 2035. Same files as tools/pack_models.py.

    python3 tools/make_aircraft.py [names ...]

Each model is a few smooth surfaces. The texture is a painting of the thing from above, so panel lines, glass and stripes
are drawn with PIL in metres. Paint in the pure colour of an army becomes the team colour in game/unit.gdshader.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import pack_models as pack

SIZE, FINE = 1024, 2
BLUE, RED = (16, 74, 176), (165, 22, 14)


class Shape:
    """Places and normals with a texture place that is the view from above. mirror: the same on the other side."""

    def __init__(self, reach):
        self.reach = reach          # half of the painted square, in m
        self.parts = []

    def add(self, place, faces, part=0, normal=None):
        place, faces = np.asarray(place, "f8"), np.asarray(faces).reshape(-1, 3)
        if normal is None:
            normal = np.zeros_like(place)
            cross = np.cross(place[faces[:, 1]] - place[faces[:, 0]], place[faces[:, 2]] - place[faces[:, 0]])
            for corner in range(3):
                np.add.at(normal, faces[:, corner], cross)
            normal /= np.linalg.norm(normal, axis=1, keepdims=True) + 1e-12
        self.parts.append((place, normal, faces, part))

    def sheet(self, grid, part=0, flip=False):
        """A surface from a grid of places, rows by columns."""
        rows, columns = grid.shape[:2]
        n = np.arange(rows * columns).reshape(rows, columns)
        a, b, c, d = n[:-1, :-1], n[1:, :-1], n[1:, 1:], n[:-1, 1:]
        faces = np.stack([a, b, c, a, c, d] if not flip else [a, c, b, a, d, c], -1).reshape(-1, 3)
        self.add(grid.reshape(-1, 3), faces, part)

    def body(self, rings, sides=14, part=0):
        """A round body along Z. rings: z, middle x, middle y, half width, half height, how square it is."""
        angle = np.linspace(0, 2 * np.pi, sides + 1)
        grid = []
        for z, x, y, wide, high, square in rings:
            power = 1 - 0.55 * square
            c, s = np.cos(angle), np.sin(angle)
            grid.append(np.stack([x + wide * np.sign(c) * np.abs(c) ** power, y + high * np.sign(s) * np.abs(s) ** power, np.full(sides + 1, z)], -1))
        self.sheet(np.array(grid), part)

    def wing(self, stations, across=9, part=0, both=True):
        """A wing. stations: x, y, z of the leading edge, z of the trailing edge, thickness."""
        t = (1 - np.cos(np.linspace(0, np.pi, across))) / 2
        fat = 2.6 * (0.55 * np.sqrt(t) - 0.35 * t - 0.2 * t ** 3)
        for side in (1, -1) if both else (1,):
            top, low = [], []
            for x, y, front, back, thick in stations:
                z = front + (back - front) * t
                top.append(np.stack([np.full(across, side * x), y + fat * thick / 2, z], -1))
                low.append(np.stack([np.full(across, side * x), y - fat * thick / 2, z], -1))
            self.sheet(np.array(top), part, flip=side < 0)
            self.sheet(np.array(low), part, flip=side > 0)

    def fin(self, foot, tip, front, back, tip_front, tip_back, thick=0.12):
        """A standing fin: foot and tip are x, y; the others are places along Z."""
        for side in (1, -1):
            grid = []
            for (x, y), f, b in ((foot, front, back), (tip, tip_front, tip_back)):
                z = f + (b - f) * np.linspace(0, 1, 5)
                fat = thick * np.array([0, 0.9, 1, 0.7, 0]) / 2
                grid.append(np.stack([x + side * fat, np.full(5, y), z], -1))
            self.sheet(np.array(grid), flip=side > 0)

    def mirrored(self, draw):
        """Adds something and the same on the other side."""
        first = len(self.parts)
        draw()
        for place, normal, faces, part in self.parts[first:]:
            turn = np.array([-1, 1, 1])
            self.parts.append((place * turn, normal * turn, faces[:, ::-1], part))

    def mesh(self):
        out, start = [], 0
        for place, normal, faces, part in self.parts:
            uv = np.stack([(place[:, 0] / self.reach + 1) / 2, (-place[:, 2] / self.reach + 1) / 2], -1)
            extra = np.tile([[part, 0]], (len(place), 1))
            # Triangles look outwards.
            corner = faces.copy()
            a, b, c = place[corner[:, 0]], place[corner[:, 1]], place[corner[:, 2]]
            wrong = (np.cross(b - a, c - a) * normal[corner].sum(1)).sum(1) < 0
            corner[wrong] = corner[wrong][:, ::-1]
            out.append((place.astype("<f4"), normal.astype("<f4"), uv.astype("<f4"), extra.astype("<f4"), (corner.reshape(-1) + start).astype("<u4")))
            start += len(place)
        return [np.concatenate(column) for column in zip(*out)]


class Paint:
    """The view from above, drawn in metres: x to the right, z up (forward)."""

    def __init__(self, reach, base, wear=7, seed=1):
        self.reach, self.wide = reach, SIZE * FINE
        self.colour = Image.new("RGB", (self.wide, self.wide), base)
        self.height = Image.new("L", (self.wide, self.wide), 128)
        self.rough = Image.new("L", (self.wide, self.wide), 140)
        self.metal = Image.new("L", (self.wide, self.wide), 40)
        self.glow = Image.new("L", (self.wide, self.wide), 0)
        self.wear, self.dice = wear, np.random.default_rng(seed)

    def at(self, points):
        return [((x / self.reach + 1) / 2 * self.wide, (-z / self.reach + 1) / 2 * self.wide) for x, z in points]

    def area(self, points, colour=None, height=None, rough=None, metal=None, glow=None, both=True):
        for side in (1, -1) if both else (1,):
            place = self.at([(side * x, z) for x, z in points])
            for picture, value in ((self.colour, colour), (self.height, height), (self.rough, rough), (self.metal, metal), (self.glow, glow)):
                if value is not None:
                    ImageDraw.Draw(picture).polygon(place, fill=value)

    def line(self, points, wide=0.05, colour=None, deep=70, both=True):
        for side in (1, -1) if both else (1,):
            place = self.at([(side * x, z) for x, z in points])
            thick = max(1, round(wide / self.reach / 2 * self.wide))
            ImageDraw.Draw(self.height).line(place, fill=deep, width=thick)
            shade = Image.new("L", self.colour.size, 0)
            ImageDraw.Draw(shade).line(place, fill=150, width=thick)
            self.colour.paste(Image.new("RGB", self.colour.size, colour or (52, 56, 60)), mask=shade)

    def ring(self, x, z, radius, colour, wide=0.1, both=False):
        for side in (1, -1) if both else (1,):
            (px, pz), = self.at([(side * x, z)])
            r = radius / self.reach / 2 * self.wide
            ImageDraw.Draw(self.colour).ellipse([px - r, pz - r, px + r, pz + r], outline=colour, width=max(1, round(wide / self.reach / 2 * self.wide)))

    def save(self, out):
        colour = np.asarray(self.colour.resize((SIZE, SIZE), Image.LANCZOS)).astype(float)
        # Weather: soft stains, and streaks along the way it flies.
        noise = lambda cells, stretch: np.asarray(Image.fromarray((self.dice.random((cells // stretch, cells)) * 255).astype("u1")).resize((SIZE, SIZE), Image.BICUBIC)).astype(float) - 127
        stain = noise(24, 1) * 0.5 + noise(160, 8) * 0.35 + noise(SIZE // 2, 1) * 0.18
        colour = np.clip(colour * (1 + stain[..., None] / 127 * self.wear / 100), 0, 255).astype("u1")
        glow = np.asarray(self.glow.resize((SIZE, SIZE), Image.LANCZOS))
        high = np.asarray(self.height.filter(ImageFilter.GaussianBlur(1.2)).resize((SIZE, SIZE), Image.LANCZOS)).astype(float) + stain * 0.02
        dz, dx = np.gradient(high)
        normal = np.stack([-dx * 0.16, dz * 0.16, np.ones_like(high)], -1)
        normal = ((normal / np.linalg.norm(normal, axis=-1, keepdims=True) + 1) * 127.5).astype("u1")
        rough = np.clip(np.asarray(self.rough.resize((SIZE, SIZE), Image.LANCZOS)) + stain * 0.25, 0, 255).astype("u1")
        metal = np.asarray(self.metal.resize((SIZE, SIZE), Image.LANCZOS))
        pack.save(out.with_name(out.name + "_colour.webp"), np.dstack([colour, glow]))
        pack.save(out.with_name(out.name + "_detail.webp"), np.dstack([normal[..., :2], rough, metal]), 95)


def nightjar():
    """NATO bomber: a flying wing without a tail, nearly invisible to radar. 17 m across."""
    half = 8.6
    front = lambda x: 4.6 - x * 0.84
    # The back edge is a wide W.
    back = lambda x: np.interp(x, [0, 1.6, 3.4, 8.0, half], [-3.4, -2.3, -3.9, -2.95, -2.75])

    def make(level):
        count, across = [(23, 17), (15, 11), (9, 7)][level]
        shape = Shape(9)
        xs = np.unique(np.concatenate([half * np.linspace(0, 1, count) ** 1.15, [1.6, 3.4]]))
        t = (1 - np.cos(np.linspace(0, np.pi, across))) / 2
        fat = 2.5 * (0.5 * np.sqrt(t) - 0.3 * t - 0.2 * t ** 3)
        for side in (1, -1):
            top, low = [], []
            for x in xs:
                f, b = front(min(x, half - 0.12)), back(x)
                z = f + (b - f) * t
                thick = 0.10 + 0.52 * (1 - x / half) ** 1.3
                bump = 1.05 * np.exp(-(x / 1.05) ** 2) * np.exp(-((z - 0.6) / 2.7) ** 2)                       # the cockpit
                bump += 0.50 * np.exp(-((x - 2.1) / 0.62) ** 2) * np.exp(-((z + 0.4) / 1.9) ** 2)              # the engines
                top.append(np.stack([np.full(across, side * x), fat * thick + bump * np.minimum(1, 4 * fat), z], -1))
                low.append(np.stack([np.full(across, side * x), -fat * thick * 0.55 - 0.3 * np.exp(-(x / 1.5) ** 2) * fat, z], -1))
            shape.sheet(np.array(top), flip=side < 0)
            shape.sheet(np.array(low), flip=side > 0)
        return shape.mesh()

    p = Paint(9, (150, 157, 164), seed=3)
    edge = [(x, front(x)) for x in np.linspace(0, half, 20)]
    p.area(edge + [(x, front(x) - 0.42) for x in np.linspace(half, 0, 20)], (104, 111, 118), rough=170)
    p.area([(x, back(x)) for x in np.linspace(0, half, 30)] + [(x, back(x) + 0.35) for x in np.linspace(half, 0, 30)], (104, 111, 118))
    p.area([(6.4, front(6.4) - 0.45), (7.7, front(7.7) - 0.45), (7.7, back(7.7) + 0.38), (6.4, back(6.4) + 0.38)], BLUE)
    p.area([(0, 2.75), (0.62, 2.35), (0.86, 1.75), (0.5, 1.62), (0, 1.9)], (18, 26, 34), rough=40, metal=120)              # the windows
    p.area([(1.62, 1.35), (2.6, 0.62), (2.55, 0.2), (1.6, 0.9)], (22, 25, 28), height=60)                                  # the intakes
    p.area([(1.7, -2.05), (2.55, -2.55), (2.5, -3.0), (1.7, -2.5)], (60, 52, 46), height=80, rough=90, metal=160)
    p.area([(1.85, -2.2), (2.4, -2.55), (2.38, -2.7), (1.85, -2.35)], (255, 150, 60), glow=120)
    for line in ([(0, 1.5), (0, -3.2)], [(1.1, 3.2), (1.1, -2.4)], [(3.3, 1.7), (3.3, -3.7)], [(5, 0.3), (5, -3.4)], [(6.35, -0.8), (6.35, -3.2)], [(7.75, -2), (7.75, -2.9)],
                 [(3.3, -2.9), (6.35, -2.4)], [(6.35, -2.4), (7.75, -2.35)], [(0, -0.9), (3.3, -0.9)], [(3.3, -0.2), (6.35, -1.5)], [(0.25, 0.9), (0.95, 0.7), (0.95, -0.7), (0.25, -0.7)]):
        p.line(line)
    p.ring(4.2, -1.55, 0.62, (232, 236, 240), 0.12, both=True)
    p.ring(4.2, -1.55, 0.34, BLUE, 0.3, both=True)
    return make, p


def ghost():
    """The bomber of the United States: a dark kite with a sawtooth edge, and two drones that fly beside it. 17 m across, 24 m with them."""
    half, away = 8.6, 10.3
    front = lambda x: 5.6 - x * 0.98
    back = lambda x: np.interp(x, [0, 2.3, 4.4, 6.4, half], [-4.9, -2.5, -4.1, -2.75, -3.05])

    def make(level):
        count, across = [(23, 17), (15, 11), (9, 7)][level]
        shape = Shape(13)
        xs = np.unique(np.concatenate([half * np.linspace(0, 1, count) ** 1.1, [2.3, 4.4, 6.4]]))
        t = (1 - np.cos(np.linspace(0, np.pi, across))) / 2
        fat = 2.5 * (0.5 * np.sqrt(t) - 0.3 * t - 0.2 * t ** 3)
        for side in (1, -1):
            top, low = [], []
            for x in xs:
                f, b = front(min(x, half - 0.12)), back(x)
                z = f + (b - f) * t
                thick = 0.08 + 0.46 * (1 - x / half) ** 1.4
                bump = 1.15 * np.exp(-(x / 0.95) ** 2) * np.exp(-((z - 1.1) / 3.1) ** 2) + 0.42 * np.exp(-((x - 2.3) / 0.7) ** 2) * np.exp(-((z + 0.2) / 2.2) ** 2)
                top.append(np.stack([np.full(across, side * x), fat * thick + bump * np.minimum(1, 4 * fat), z], -1))
                low.append(np.stack([np.full(across, side * x), -fat * thick * 0.5 - 0.3 * np.exp(-(x / 1.6) ** 2) * fat, z], -1))
            shape.sheet(np.array(top), flip=side < 0)
            shape.sheet(np.array(low), flip=side > 0)
        # A wingman on each side, a little behind.
        for tip in (away + 1.75, away - 1.75):
            shape.wing([(away, 0.05, -1.5, -6.0, 0.55), ((away * 2 + tip) / 3, 0.03, -3.4, -6.0, 0.24), (tip, 0, -5.0, -6.1, 0.05)], across)
        for side in (1, -1):
            shape.body([(-1.3, side * away, 0.02, 0.05, 0.04, 0), (-2.5, side * away, 0.06, 0.30, 0.22, 0.3), (-4.4, side * away, 0.10, 0.36, 0.30, 0.3), (-6.1, side * away, 0.06, 0.24, 0.18, 0.3)], 12 if level < 2 else 7)
            for lean in (0.34, -0.34):
                shape.fin((side * away + lean, 0.15), (side * away + lean * 2.4, 0.95), -4.9, -6.0, -5.6, -6.3, 0.07)
        return shape.mesh()

    p = Paint(13, (84, 91, 100), seed=5)
    edge = [(x, front(x)) for x in np.linspace(0, half, 20)]
    p.area(edge + [(x, front(x) - 0.40) for x in np.linspace(half, 0, 20)], (58, 64, 72), rough=170)
    p.area([(x, back(x)) for x in np.linspace(0, half, 40)] + [(x, back(x) + 0.36) for x in np.linspace(half, 0, 40)], (58, 64, 72))
    p.area([(6.5, front(6.5) - 0.42), (7.8, front(7.8) - 0.42), (7.8, back(7.8) + 0.40), (6.5, back(6.5) + 0.40)], BLUE)
    p.area([(0, 3.55), (0.66, 3.05), (0.84, 2.35), (0.42, 2.2), (0, 2.5)], (16, 24, 32), rough=40, metal=120)
    p.area([(1.75, 2.0), (2.85, 1.15), (2.8, 0.7), (1.75, 1.5)], (18, 20, 24), height=60)
    p.area([(1.95, -1.75), (2.65, -1.85), (2.6, -2.3), (1.95, -2.2)], (120, 150, 210), glow=70)
    p.area([(away - 0.16, -1.9), (away + 0.16, -1.9), (away + 0.2, -2.5), (away - 0.2, -2.5)], (16, 24, 32), rough=40)
    p.area([(away + 0.75, -4.0), (away + 1.3, -4.6), (away + 1.3, -5.85), (away + 0.75, -5.85)], BLUE)
    p.area([(away - 0.75, -4.0), (away - 1.3, -4.6), (away - 1.3, -5.85), (away - 0.75, -5.85)], BLUE)
    for line in ([(0, 2.1), (0, -4.6)], [(1.25, 4.1), (1.25, -3.3)], [(3.3, 2.1), (3.3, -3.0)], [(4.4, 1.0), (4.4, -3.8)], [(6.4, -0.9), (6.4, -2.5)], [(0, -1.2), (3.3, -1.0), (6.4, -1.7)], [(0.3, 0.9), (1.1, 0.6), (1.1, -1.0), (0.3, -1.0)]):
        p.line(line)
    return make, p


MODELS = {"nightjar": nightjar, "ghost": ghost}


def main():
    wanted = sys.argv[1:] or MODELS
    for name in wanted:
        make, paint = MODELS[name]()
        out = pack.OUT / "units" / name
        levels = [(level + 1, make(level)) for level in range(3)]
        pack.write_glb(out.with_suffix(".glb"), levels, True)
        paint.save(out)
        print(f"{name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels))
    pack.write_import_settings()


if __name__ == "__main__":
    main()
