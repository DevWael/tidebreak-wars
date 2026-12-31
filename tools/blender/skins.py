#!/usr/bin/env python3
"""The two pictures that all vehicles share: what their skin is like from near, and the signs that crews paint. docs/vehicle-skins.md.

    python3 tools/blender/skins.py [skin] [signs] [--look=FOLDER]     needs numpy and Pillow. Afterwards import the project once

skin.webp   four squares of 2.4 m that repeat: paint on plates, bare metal, cloth, wood. R and G: how it slopes. B: where it wears off first. A: light and dark
signs.webp  8 x 8 cells. A: where there is colour. Row 0: numbers. 1: jokes. 2: tallies. 3: chalk. Each has eight, and a machine picks one by itself.
            4 and 5: the habits of the ten countries, and six more. 6 and 7: small stencils. SIGNS has the names; game/unit_skin.gdshaderinc reads them
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parent.parent.parent / "game/assets/units"
SIDE, METRES, CELL = 1024, 2.4, 256
COUNTRIES = ("usa", "france", "germany", "pakistan", "ukraine", "russia", "china", "egypt", "north-korea", "iran")    # the order of countries.csv
# name: column, row, columns, rows. What comes in eight kinds starts at the first of them.
SIGNS = {"number": (0, 0, 1, 1), "joke": (0, 1, 1, 1), "tally": (0, 2, 1, 1), "chalk": (0, 3, 1, 1), "habit": (0, 4, 1, 1),
         "patch": (2, 5, 1, 1), "bare": (3, 5, 1, 1), "hands": (4, 5, 1, 1), "soot": (5, 5, 1, 1), "oil": (6, 5, 1, 1), "drips": (7, 5, 1, 1),
         "fuel": (0, 6, 1, 1), "lift": (1, 6, 1, 1), "step": (2, 6, 1, 1), "nostep": (3, 6, 1, 1), "hot": (4, 6, 1, 1), "tow": (5, 6, 1, 1), "power": (6, 6, 1, 1), "water": (7, 6, 1, 1),
         "bar": (0, 7, 2, 1), "arrows": (2, 7, 2, 1), "weight": (4, 7, 1, 1), "wrench": (5, 7, 1, 1), "first": (6, 7, 1, 1), "hammer": (7, 7, 1, 1)}


# ---- Skin ----

def spectrum(seed, low, high, stretch=(1, 1), side=SIDE):
    """Noise that repeats, with lumps between low and high m. 0 on average, and 1 far."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(side) * side / METRES
    fy, fx = np.meshgrid(f * stretch[1], f * stretch[0], indexing="ij")
    r = np.hypot(fx, fy)
    r[0, 0] = 1e9
    keep = np.exp(-(np.log(r * np.sqrt(low * high)) / (np.log(high / low) / 2 + 0.2)) ** 2) / r
    out = np.fft.ifft2(np.fft.fft2(rng.standard_normal((side, side))) * keep).real
    return (out - out.mean()) / out.std()


def scratches(seed, count, long, wide=1.0, way=None, spread=3.2):
    """Thin lines that run over the edges to the other side. 0 to 1."""
    rng, over = np.random.default_rng(seed), 2
    page = Image.new("L", (SIDE * over,) * 2)
    pen = ImageDraw.Draw(page)
    for _ in range(count):
        x, y = rng.uniform(0, SIDE * over, 2)
        a = (rng.uniform(0, np.pi) if way is None else way) + rng.normal(0, spread if way is not None else 0.0)
        far, bend = rng.uniform(*long) / METRES * SIDE * over, rng.normal(0, 0.25)
        points = [(x + far * t * np.cos(a + bend * t), y + far * t * np.sin(a + bend * t)) for t in np.linspace(0, 1, 7)]
        light = int(rng.uniform(70, 255))
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                pen.line([(p + i * SIDE * over, q + j * SIDE * over) for p, q in points], fill=light, width=max(1, int(rng.uniform(1, 2.6) * wide)))
    return np.asarray(page.resize((SIDE,) * 2, Image.BOX), float) / 255


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def layer(height, wear, tone):
    """height in mm."""
    unit = METRES / SIDE * 1000
    slope = [(np.roll(height, -1, k) - np.roll(height, 1, k)) / (2 * unit) for k in (1, 0)]
    return np.stack([0.5 + 0.5 * np.clip(s * 1.6, -1, 1) for s in slope] + [np.clip(wear, 0, 1), np.clip(tone, 0, 1)], 2)


def skin():
    n = spectrum
    dents, waves, grain, fine = n(1, 0.16, 0.5), n(2, 0.03, 0.09), n(3, 0.008, 0.02), n(4, 0.004, 0.009)
    # Paint: sprayed on by hand over plates that are not quite flat, with scratches down to the metal.
    lines = scratches(5, 90, (0.04, 0.42), 1.5)
    long_ = scratches(6, 26, (0.3, 0.9), 2.2)
    knocks = step(1.75, 2.35, n(7, 0.012, 0.035) + 0.35 * n(8, 0.1, 0.4))
    wear = 0.42 + 0.115 * (0.75 * n(9, 0.012, 0.05) + 0.65 * n(10, 0.05, 0.22) + 0.25 * fine) + 0.42 * np.maximum(lines, long_) + 0.30 * knocks
    tone = 0.5 + 0.055 * n(11, 0.2, 0.8) + 0.035 * waves + 0.022 * grain + 0.02 * fine - 0.10 * step(0.9, 2.0, n(12, 0.04, 0.14))
    paint = layer(3.2 * dents + 0.55 * waves + 0.10 * grain + 0.04 * fine - 0.35 * lines - 0.5 * long_ - 0.8 * knocks, wear, tone)
    # Bare metal: cast and hammered, polished where something rubs, with pits.
    rubbed, pits = scratches(13, 900, (0.03, 0.25), 1.0, 0.25, 0.22), step(1.5, 2.2, n(14, 0.008, 0.02))
    cast = n(15, 0.012, 0.035)
    metal = layer(1.6 * n(16, 0.10, 0.3) + 0.42 * cast + 0.12 * grain - 1.0 * pits - 0.12 * rubbed, 0.42 + 0.12 * (n(17, 0.012, 0.06) + 0.6 * n(18, 0.08, 0.3)) + 0.25 * rubbed, 0.5 + 0.06 * n(19, 0.05, 0.3) + 0.05 * cast + 0.16 * (rubbed - 0.25) - 0.2 * pits)
    # Cloth: threads that cross, folds, and a darn here and there.
    y, x = np.mgrid[:SIDE, :SIDE] * METRES / SIDE
    turn = 2 * np.pi / 0.012 * (0.012 * round(METRES / 0.012) / METRES)
    weave = np.sin(x * turn) * (np.sin(y * turn / 2) > 0) + np.sin(y * turn) * (np.sin(y * turn / 2) <= 0)
    folds = n(20, 0.05, 0.22, (1, 0.45))
    cloth = layer(1.7 * folds + 0.35 * weave + 0.3 * grain, 0.42 + 0.13 * n(21, 0.03, 0.2), 0.5 + 0.06 * n(22, 0.15, 0.6) + 0.05 * weave + 0.05 * folds + 0.02 * fine)
    # Wood: planks of 0.2 m along y, with cracks and knots.
    plank = np.minimum(x % 0.2, 0.2 - x % 0.2)
    which = np.floor(x / 0.2).astype(int)
    shift = np.random.default_rng(23).integers(0, SIDE, 12)
    along = np.stack([np.roll(n(24, 0.006, 0.03, (1, 0.05)), s, 0) for s in shift[:3]])
    fibre = np.take_along_axis(along, (which % 3)[None], 0)[0]
    cracks, seam = step(1.6, 2.3, n(25, 0.006, 0.02, (1, 0.03))), step(0.006, 0.002, plank)
    light = np.random.default_rng(26).normal(0, 0.07, 13)[which]
    wood = layer(0.30 * fibre + 1.0 * n(27, 0.1, 0.4) - 2.0 * cracks - 5.0 * seam, 0.42 + 0.12 * n(28, 0.02, 0.1, (1, 0.3)) + 0.2 * step(0.03, 0.0, plank), 0.5 + light + 0.09 * fibre - 0.28 * cracks - 0.38 * seam)
    page = np.concatenate([np.concatenate([paint, metal], 1), np.concatenate([cloth, wood], 1)], 0)
    return Image.fromarray((page * 255 + 0.5).astype("u1"), "RGBA")


# ---- Signs ----

WHITE, SAND, RED, BLACK, YELLOW, BLUE, GREEN = (226, 224, 212), (214, 196, 150), (186, 44, 30), (22, 22, 24), (232, 176, 34), (38, 92, 158), (52, 122, 62)
PINK, ORANGE, BROWN, SKY, PALE = (222, 108, 132), (226, 110, 32), (104, 62, 34), (120, 178, 214), (244, 238, 220)
BIG = 4    # drawn so many times larger


class Pen:
    """One cell, in numbers from 0 to 100, y down."""

    def __init__(self, wide=1):
        self.page = Image.new("RGBA", (CELL * BIG * wide, CELL * BIG))
        self.pen, self.k = ImageDraw.Draw(self.page), CELL * BIG / 100

    def _p(self, points): return [(x * self.k, y * self.k) for x, y in points]
    def shape(self, points, colour): self.pen.polygon(self._p(points), fill=colour)
    def line(self, points, colour, wide=4):
        self.pen.line(self._p(points), fill=colour, width=int(wide * self.k), joint="curve")
        for x, y in (points[0], points[-1]): self.dot(x, y, wide / 2, colour)
    def dot(self, x, y, r, colour, high=None):
        h = high or r
        self.pen.ellipse([(x - r) * self.k, (y - h) * self.k, (x + r) * self.k, (y + h) * self.k], fill=colour)
    def ring(self, x, y, r, colour, wide=4): self.pen.ellipse([(x - r) * self.k, (y - r) * self.k, (x + r) * self.k, (y + r) * self.k], outline=colour, width=int(wide * self.k))
    def box(self, x0, y0, x1, y1, colour): self.pen.rectangle([x0 * self.k, y0 * self.k, x1 * self.k, y1 * self.k], fill=colour)
    def arc(self, x, y, r, a, b, colour, wide=4): self.pen.arc([(x - r) * self.k, (y - r) * self.k, (x + r) * self.k, (y + r) * self.k], a, b, fill=colour, width=int(wide * self.k))

    def petals(self, x, y, count, near, far, wide, colour, turn=0.0):
        """Drops round a middle: flowers of every kind."""
        for t in np.arange(count) * 2 * np.pi / count + turn:
            c, s = np.cos(t), np.sin(t)
            at = lambda a, b: (x + a * c - b * s, y + a * s + b * c)
            self.shape([at(near + (far - near) * u, wide * np.sin(np.pi * u ** 0.75) * side) for side in (1, -1) for u in (np.linspace(0, 1, 14) if side > 0 else np.linspace(1, 0, 14))], colour)

    def done(self, rough=0.0, seed=1, soft=0.0, stencil=False):
        """rough: how much of it has gone. stencil: with the bridges of a sheet of tin."""
        page = self.page.resize((self.page.width // BIG, self.page.height // BIG), Image.BOX)
        if soft: page = page.filter(ImageFilter.GaussianBlur(soft))
        out = np.asarray(page, float).copy()
        if rough:
            rng = np.random.default_rng(seed)
            grain = spectrum(seed + 50, 0.01, 0.06, side=CELL * 2)[:out.shape[0], :out.shape[1]]
            out[..., 3] *= 1 - step(1.3 - rough, 1.6 - rough, grain)
            out[..., :3] *= (1 + 0.05 * spectrum(seed + 51, 0.05, 0.3, side=CELL * 2)[:out.shape[0], :out.shape[1]])[..., None]
        return Image.fromarray(np.clip(out, 0, 255).astype("u1"), "RGBA")


# Digits of a stencil, on a board of 4 x 7: lines with cut corners, and a gap where the tin holds.
STROKES = {"0": [[(1, 0), (0, 1), (0, 6), (1, 7)], [(3, 0), (4, 1), (4, 6), (3, 7)]], "1": [[(0.8, 1.2), (2, 0), (2, 7)]], "2": [[(0, 1.3), (1, 0), (3, 0), (4, 1), (4, 2.6), (0, 7)], [(1, 7), (4, 7)]],
           "3": [[(0, 0), (4, 0), (2, 3), (3.2, 3), (4, 4), (4, 6), (3, 7), (1, 7), (0, 6)]], "4": [[(3, 7), (3, 0), (0, 4.8)], [(1, 4.8), (4.2, 4.8)]], "5": [[(4, 0), (0.4, 0), (0.2, 3)], [(1, 2.7), (3, 2.7), (4, 3.7), (4, 6), (3, 7), (0, 7)]],
           "6": [[(3.6, 0), (1.6, 0.4), (0, 3), (0, 6), (1, 7)], [(2, 7), (3, 7), (4, 6), (4, 4), (3, 3.2), (1, 3.2)]], "7": [[(0, 0), (4, 0), (1.4, 7)]], "8": [[(1, 3.2), (0, 2.4), (0, 1), (1, 0), (3, 0), (4, 1), (4, 2.4), (3, 3.2)], [(1, 3.6), (0, 4.6), (0, 6), (1, 7), (3, 7), (4, 6), (4, 4.6), (3, 3.6)]],
           "9": [[(3, 3.8), (1, 3.8), (0, 3), (0, 1), (1, 0)], [(2, 0), (3, 0), (4, 1), (4, 4), (2.4, 6.6), (0.4, 7)]]}


def digits(p, text, colour, x, y, high, wide):
    k = high / 7
    for n, letter in enumerate(text):
        for line in STROKES[letter]:
            p.line([(x + n * k * 6.0 + a * k, y + b * k) for a, b in line], colour, wide)


def signs():
    cells = {}
    for n, text in enumerate(("17", "23", "38", "42", "56", "61", "79", "84")):
        p = Pen()
        digits(p, text, WHITE, 11 if "1" not in text else 14, 24, 50, 8.0)
        cells[n, 0] = p.done(0.35, n)

    # What a crew paints when nothing happens: a duck in a ring, a teapot, a snail with a rocket, a cat, a dice, a fish skeleton, a cactus, a cloud with an umbrella.
    p = Pen()
    p.dot(50, 62, 31, YELLOW, 22); p.dot(66, 34, 17, YELLOW); p.shape([(80, 32), (97, 38), (80, 43)], ORANGE); p.dot(71, 30, 3.4, BLACK); p.shape([(20, 58), (6, 40), (34, 48)], YELLOW)
    p.line([(36, 62), (46, 70), (58, 62)], ORANGE, 3); p.line([(8, 88), (22, 82), (36, 88), (50, 82), (64, 88), (78, 82), (92, 88)], SKY, 5)
    cells[0, 1] = p.done(0.25, 11)
    p = Pen()
    p.dot(48, 58, 27, BLUE, 25); p.line([(72, 62), (84, 52), (90, 38)], BLUE, 8); p.arc(22, 56, 15, 90, 280, BLUE, 6); p.box(34, 29, 62, 35, BLUE); p.dot(48, 25, 5, BLUE); p.petals(48, 58, 6, 3, 15, 5, PALE); p.dot(48, 58, 4, YELLOW)
    for x in (84, 93): p.line([(x, 30), (x - 4, 22), (x + 2, 14), (x - 3, 6)], PALE, 2.6)
    cells[1, 1] = p.done(0.25, 12)
    p = Pen()
    p.shape([(8, 82), (72, 82), (90, 66), (92, 44), (82, 46), (74, 66), (20, 70)], SAND); p.dot(46, 52, 25, BROWN); p.ring(46, 52, 17, SAND, 4); p.ring(46, 52, 8, SAND, 4)
    p.line([(84, 46), (78, 30)], SAND, 3); p.line([(90, 46), (94, 30)], SAND, 3); p.dot(78, 29, 3.5, BLACK); p.dot(94, 29, 3.5, BLACK)
    p.shape([(18, 40), (4, 26), (0, 36), (0, 56), (4, 62), (20, 56)], ORANGE); p.shape([(18, 44), (8, 38), (8, 54), (20, 52)], YELLOW); p.box(18, 38, 30, 60, RED)
    cells[2, 1] = p.done(0.25, 13)
    p = Pen()
    p.dot(50, 60, 30, BLACK, 27); p.shape([(22, 52), (24, 16), (46, 38)], BLACK); p.shape([(78, 52), (76, 16), (54, 38)], BLACK); p.dot(38, 56, 8, YELLOW, 9); p.dot(62, 56, 8, YELLOW, 9); p.dot(38, 56, 2.6, BLACK, 8); p.dot(62, 56, 2.6, BLACK, 8)
    p.shape([(46, 68), (54, 68), (50, 73)], PINK); p.line([(38, 76), (50, 74), (62, 76)], PALE, 2)
    for s in (-1, 1):
        for d in (-5, 0, 5): p.line([(50 + s * 18, 70 + d * 0.4), (50 + s * 44, 68 + d * 1.6)], PALE, 1.6)
    cells[3, 1] = p.done(0.25, 14)
    p = Pen()
    p.shape([(26, 26), (72, 18), (84, 64), (36, 74)], PALE); p.shape([(26, 26), (36, 74), (22, 82), (12, 38)], SAND)
    for x, y in ((40, 34), (66, 30), (54, 46), (47, 62), (72, 56)): p.dot(x, y, 5, RED)
    for x, y in ((20, 48), (26, 70)): p.dot(x, y, 3, RED, 5)
    cells[4, 1] = p.done(0.3, 15)
    p = Pen()
    p.line([(26, 52), (76, 52)], PALE, 4); p.dot(18, 52, 15, PALE, 14); p.dot(14, 48, 4, BLACK); p.line([(6, 60), (16, 60)], BLACK, 2); p.shape([(74, 52), (94, 32), (90, 52), (94, 72)], PALE)
    for x, h in ((40, 17), (50, 15), (60, 11), (68, 8)): p.line([(x + 3, 52 - h), (x, 52), (x + 3, 52 + h)], PALE, 3.4)
    cells[5, 1] = p.done(0.3, 16)
    p = Pen()
    p.line([(50, 80), (50, 24)], GREEN, 19); p.line([(50, 58), (26, 58), (26, 38)], GREEN, 12); p.line([(50, 50), (76, 50), (76, 28)], GREEN, 12); p.shape([(28, 78), (72, 78), (66, 98), (34, 98)], ORANGE)
    p.box(38, 32, 48, 38, BLACK); p.box(52, 32, 62, 38, BLACK); p.line([(48, 34), (52, 34)], BLACK, 2); p.petals(50, 13, 5, 0, 9, 4, PINK); p.line([(44, 50), (50, 53), (56, 50)], BLACK, 2)
    cells[6, 1] = p.done(0.25, 17)
    p = Pen()
    p.dot(34, 34, 17, PALE); p.dot(54, 26, 20, PALE); p.dot(72, 36, 15, PALE); p.box(26, 34, 80, 48, PALE); p.dot(46, 34, 3, BLACK); p.dot(62, 34, 3, BLACK); p.arc(54, 38, 7, 20, 160, BLACK, 2.4)
    for x, y in ((30, 58), (46, 62), (62, 58), (78, 62), (38, 76), (54, 80), (70, 76)): p.line([(x, y), (x - 4, y + 11)], SKY, 4)
    cells[7, 1] = p.done(0.25, 18)

    # Tallies: rings, small ships, tanks and birds in rows. Some have a lot to tell.
    def fish(p, x, y, c): p.shape([(x - 7, y), (x, y - 4), (x + 5, y), (x, y + 4)], c); p.shape([(x + 4, y), (x + 9, y - 4), (x + 9, y + 4)], c)
    def tank(p, x, y, c): p.box(x - 7, y - 1, x + 7, y + 4, c); p.box(x - 4, y - 5, x + 3, y - 1, c); p.line([(x + 2, y - 3), (x + 10, y - 3)], c, 1.6)
    def ship(p, x, y, c): p.shape([(x - 9, y), (x + 9, y), (x + 6, y + 5), (x - 7, y + 5)], c); p.box(x - 3, y - 5, x + 3, y, c); p.line([(x, y - 5), (x, y - 9)], c, 1.6)
    def bird(p, x, y, c): p.shape([(x, y - 7), (x + 2, y - 1), (x + 9, y + 3), (x + 2, y + 3), (x, y + 7), (x - 2, y + 3), (x - 9, y + 3), (x - 2, y - 1)], c)
    for n, (kind, count) in enumerate(((tank, 7), (ship, 4), (tank, 11), (bird, 5), (tank, 3), (ship, 9), (tank, 14), (bird, 8))):
        p = Pen()
        for k in range(count): kind(p, 13 + k % 4 * 24.5, 16 + k // 4 * 22, WHITE if (k + n) % 5 else RED)
        cells[n, 2] = p.done(0.35, 20 + n)

    # Chalk: strokes in fives, a sum, a game of three in a row, a smile, a sun, a boat, a heart with an arrow, waves with the height of the water.
    chalk = (232, 232, 224)
    def strokes(p, x, y, n):
        for k in range(min(n, 4)): p.line([(x + k * 7, y), (x + k * 7 + 1.5, y + 22)], chalk, 2)
        if n > 4: p.line([(x - 4, y + 17), (x + 27, y + 4)], chalk, 2)
    for n in range(8):
        p, r = Pen(), np.random.default_rng(40 + n)
        if n == 0: strokes(p, 12, 16, 5), strokes(p, 50, 18, 5), strokes(p, 13, 52, 5), strokes(p, 52, 54, 3)
        if n == 1:
            for a, b in (((36, 12), (34, 86)), ((64, 10), (63, 88)), ((10, 36), (88, 38)), ((12, 64), (90, 62))): p.line([a, b], chalk, 2.2)
            for x, y in ((22, 22), (50, 50), (76, 76)): p.line([(x - 8, y - 8), (x + 8, y + 8)], chalk, 2.4); p.line([(x + 8, y - 8), (x - 8, y + 8)], chalk, 2.4)
            for x, y in ((50, 22), (22, 76)): p.ring(x, y, 9, chalk, 2.4)
        if n == 2: p.ring(50, 50, 34, chalk, 2.6), p.dot(38, 42, 3, chalk), p.dot(62, 42, 3, chalk), p.arc(50, 50, 20, 20, 160, chalk, 2.6), p.line([(66, 60), (74, 74), (80, 60)], chalk, 2)
        if n == 3: p.ring(50, 48, 16, chalk, 2.6), [p.line([(50 + 22 * np.cos(t), 48 + 22 * np.sin(t)), (50 + 34 * np.cos(t), 48 + 34 * np.sin(t))], chalk, 2.4) for t in np.arange(10) * 0.628]
        if n == 4: p.line([(14, 64), (84, 62), (72, 80), (28, 80), (14, 64)], chalk, 2.4), p.line([(48, 62), (47, 14), (78, 54), (48, 55)], chalk, 2.4), p.line([(6, 90), (24, 86), (44, 91), (64, 86), (90, 90)], chalk, 2)
        if n == 5: p.line([(50, 82), (18, 48), (18, 32), (32, 22), (50, 36), (68, 22), (82, 32), (82, 48), (50, 82)], chalk, 2.6), p.line([(4, 72), (34, 56)], chalk, 2.4), p.line([(66, 40), (94, 26), (84, 24), (94, 26), (90, 36)], chalk, 2.4)
        if n == 6: [p.line([(10 + k * 0.5, 84 - k * 17), (90, 82 - k * 17)], chalk, 1.8) for k in range(5)], strokes(p, 30, 20, 4), p.line([(74, 88), (74, 22), (66, 34), (74, 22), (82, 34)], chalk, 2.6)
        if n == 7: p.line([(12, 40), (30, 16), (30, 78)], chalk, 2.6), p.line([(44, 48), (62, 48)], chalk, 2.4), p.line([(53, 39), (53, 57)], chalk, 2.4), p.line([(74, 28), (88, 28), (76, 50), (90, 62), (76, 74)], chalk, 2.6), p.line([(8, 90), (92, 86)], chalk, 2.4)
        cells[n, 3] = p.done(0.95, 60 + n, 0.5)

    # A habit of each country, things that people there really paint, weave or cook. No flags, no arms of a state, nothing of a faith.
    p = Pen()    # United States: the grin of a shark
    p.shape([(2, 30), (50, 18), (96, 34), (88, 74), (50, 86), (6, 72)], RED); p.shape([(12, 42), (50, 34), (86, 44), (80, 62), (50, 70), (14, 62)], BLACK)
    for k in range(8):
        x = 10 + k * 10; p.shape([(x, 40 - 5 * np.sin(k / 7 * 3.1)), (x + 10, 40 - 5 * np.sin((k + 1) / 7 * 3.1)), (x + 5, 53)], PALE); p.shape([(x + 2, 66 + 4 * np.sin(k / 7 * 3.1)), (x + 11, 66 + 4 * np.sin((k + 1) / 7 * 3.1)), (x + 6, 55)], PALE)
    cells[0, 4] = p.done(0.25, 80)
    p = Pen()    # France: a rooster with a loaf under its wing
    p.shape([(20, 66), (30, 44), (52, 46), (62, 22), (74, 22), (76, 44), (68, 70), (46, 80), (28, 78)], PALE); p.shape([(60, 24), (60, 10), (67, 16), (70, 7), (75, 15), (81, 11), (77, 25)], RED); p.shape([(76, 28), (87, 32), (76, 36)], YELLOW); p.dot(71, 28, 2.6, BLACK); p.dot(76, 42, 4, RED, 7)
    for k, c in enumerate((BLUE, RED, BLUE)): p.line([(28, 60 - 4 * k), (14, 46 - 9 * k), (10 + 5 * k, 28 - 5 * k)], c, 6)
    p.line([(26, 72), (76, 52)], BROWN, 10); p.line([(28, 71), (74, 53)], SAND, 6); [p.line([(36 + 11 * k, 71 - 4.4 * k), (41 + 11 * k, 63 - 4.4 * k)], BROWN, 1.8) for k in range(4)]; p.line([(44, 80), (42, 94)], YELLOW, 3); p.line([(56, 78), (57, 94)], YELLOW, 3)
    cells[1, 4] = p.done(0.25, 81)
    p = Pen()    # Germany: a boar with a pretzel on its tusk
    p.shape([(4, 62), (12, 36), (34, 24), (60, 28), (78, 42), (96, 56), (92, 66), (74, 68), (66, 80), (58, 80), (56, 70), (30, 70), (26, 82), (18, 82), (14, 70)], BROWN); p.shape([(20, 30), (28, 14), (36, 24), (46, 14), (52, 27)], BLACK); p.dot(74, 49, 2.6, PALE); p.shape([(80, 66), (90, 52), (86, 67)], PALE); p.shape([(60, 32), (64, 20), (70, 36)], BROWN)
    p.ring(76, 80, 8, YELLOW, 3.4); p.ring(88, 80, 8, YELLOW, 3.4); p.arc(82, 76, 11, 20, 160, YELLOW, 3.4)
    cells[2, 4] = p.done(0.25, 82)
    p = Pen()    # Pakistan: a flower in a frame, as on its trucks
    p.dot(50, 50, 46, RED); p.petals(50, 50, 16, 34, 46, 5, YELLOW); p.dot(50, 50, 35, BLUE); p.petals(50, 50, 8, 8, 33, 9, PINK); p.petals(50, 50, 8, 8, 27, 4.5, PALE, 0.39); p.dot(50, 50, 10, YELLOW); p.dot(50, 50, 5, GREEN); [p.dot(50 + 31 * np.cos(t), 50 + 31 * np.sin(t), 2.4, GREEN) for t in np.arange(8) * 0.785 + 0.39]
    cells[3, 4] = p.done(0.15, 83)
    p = Pen()    # Ukraine: a sunflower in the strokes of painted houses
    p.line([(50, 56), (47, 78), (52, 98)], GREEN, 4); p.petals(50, 44, 15, 13, 40, 6, YELLOW); p.petals(50, 44, 15, 13, 30, 3, ORANGE, 0.2); p.dot(50, 44, 15, BROWN); [p.dot(50 + r * np.cos(t), 44 + r * np.sin(t), 1.5, SAND) for r, m in ((5, 5), (10, 10)) for t in np.arange(m) * 2 * np.pi / m]
    p.petals(49, 80, 2, 2, 30, 7, GREEN, -0.5); p.petals(84, 84, 5, 0, 9, 4, RED); p.petals(14, 88, 5, 0, 8, 3.4, RED)
    cells[4, 4] = p.done(0.2, 84)
    p = Pen()    # Russia: a wooden doll
    p.dot(50, 30, 22, RED); p.dot(50, 66, 30, RED, 30); p.dot(50, 32, 15, PALE); p.shape([(36, 28), (50, 17), (64, 28), (50, 24)], BROWN); p.dot(44, 32, 2.2, BLACK); p.dot(56, 32, 2.2, BLACK); p.arc(50, 34, 6, 25, 155, RED, 2); p.dot(40, 38, 3, PINK); p.dot(60, 38, 3, PINK)
    p.dot(50, 70, 19, YELLOW, 21); p.petals(50, 70, 6, 3, 15, 5.5, BLUE); p.dot(50, 70, 4, RED); p.line([(38, 50), (50, 54), (62, 50)], GREEN, 4)
    cells[5, 4] = p.done(0.2, 85)
    p = Pen()    # China: a panda with bamboo
    p.dot(28, 24, 12, BLACK); p.dot(72, 24, 12, BLACK); p.dot(50, 46, 34, PALE, 31); p.dot(36, 46, 9, BLACK, 11); p.dot(64, 46, 9, BLACK, 11); p.dot(38, 44, 3, PALE); p.dot(62, 44, 3, PALE); p.dot(50, 58, 5, BLACK, 3.6); p.arc(50, 60, 9, 25, 155, BLACK, 2.2)
    p.line([(10, 92), (90, 74)], GREEN, 6); [p.line([(10 + 20 * k - 1, 89 - 4.5 * k), (10 + 20 * k + 1, 96 - 4.5 * k)], BLACK, 1.8) for k in range(1, 4)]; p.petals(78, 74, 3, 0, 20, 4, GREEN, -1.7)
    cells[6, 4] = p.done(0.2, 86)
    p = Pen()    # Egypt: a boat on the river under the sun, with an eye at its bow
    p.dot(66, 28, 16, ORANGE); p.shape([(46, 12), (48, 60), (12, 60)], PALE); p.line([(47, 8), (49, 66)], BROWN, 3); p.shape([(4, 62), (96, 56), (82, 80), (18, 80)], BLUE); p.line([(6, 66), (92, 61)], YELLOW, 3); p.dot(78, 69, 6, PALE, 4); p.dot(78, 69, 2.6, BLACK); [p.line([(6 + s, 90 + 5 * (s % 2)), (24 + s, 86), (42 + s, 90), (60 + s, 86)], SKY, 3) for s in (0, 32)]
    cells[7, 4] = p.done(0.2, 87)
    p = Pen()    # North Korea: a magpie on a branch
    p.line([(2, 76), (40, 70), (96, 82)], BROWN, 5); p.shape([(30, 66), (26, 44), (40, 28), (56, 24), (62, 34), (56, 52), (44, 66)], BLACK); p.dot(56, 27, 10, BLACK); p.shape([(64, 24), (78, 28), (64, 31)], BLACK); p.dot(59, 25, 2, PALE); p.shape([(44, 62), (54, 48), (57, 38), (50, 36), (42, 46)], PALE); p.shape([(32, 54), (26, 62), (4, 96), (12, 97), (36, 68)], BLUE); p.shape([(30, 48), (40, 40), (38, 60), (28, 66)], PALE)
    [p.petals(x, y, 5, 0, 8, 3.6, PINK) or p.dot(x, y, 2, YELLOW) for x, y in ((76, 68), (90, 74), (62, 84))]
    cells[0, 5] = p.done(0.2, 88)
    p = Pen()    # Iran: a tile with eight points
    for k in (0, 1): p.shape([(50 + 47 * np.cos(t + k * 0.785), 50 + 47 * np.sin(t + k * 0.785)) for t in np.arange(4) * 1.571], BLUE)
    for k in (0, 1): p.shape([(50 + 38 * np.cos(t + k * 0.785), 50 + 38 * np.sin(t + k * 0.785)) for t in np.arange(4) * 1.571], PALE)
    for k in (0, 1): p.shape([(50 + 33 * np.cos(t + k * 0.785), 50 + 33 * np.sin(t + k * 0.785)) for t in np.arange(4) * 1.571], (24, 140, 150))
    p.petals(50, 50, 8, 5, 27, 7, YELLOW, 0.39); p.petals(50, 50, 8, 5, 20, 4, BLUE); p.dot(50, 50, 7, PALE); p.dot(50, 50, 3.4, RED)
    cells[1, 5] = p.done(0.15, 89)

    # What happened to it: a plate from somewhere else, a spot rubbed bare, hands, soot, oil, paint that ran.
    p = Pen(); p.box(5, 5, 95, 95, (112, 104, 88)); [p.dot(x, y, 2.6, (54, 48, 42)) for x in (12, 37, 63, 88) for y in (12, 88)]; [p.dot(x, y, 2.6, (54, 48, 42)) for y in (37, 63) for x in (12, 88)]
    cells[2, 5] = p.done(0.1, 90)
    y, x = np.mgrid[:CELL, :CELL] / CELL - 0.5
    lumps = spectrum(91, 0.05, 0.35, side=CELL)
    def soft(shape, colour, most=1.0):
        out = np.zeros((CELL, CELL, 4)); out[..., :3] = colour; out[..., 3] = 255 * most * shape * step(0.5, 0.40, np.maximum(abs(x), abs(y)))
        return Image.fromarray(out.astype("u1"), "RGBA")
    cells[3, 5] = soft(step(0.05, 0.14, 0.33 - np.hypot(x, y) + 0.05 * lumps), (118, 112, 104), 0.9)
    p = Pen()
    for hx, hy, turn in ((30, 40, -0.3), (66, 58, 0.25)):
        c, s = np.cos(turn), np.sin(turn); at = lambda a, b: (hx + a * c - b * s, hy + a * s + b * c)
        p.shape([at(-8, 14), at(8, 14), at(10, 0), at(-9, 0)], (34, 30, 28)); [p.line([at(-8 + 5.6 * k, 0), at(-10 + 6.6 * k, -17 + 2.4 * abs(k - 1.4))], (34, 30, 28), 4.4) for k in range(4)]; p.line([at(9, 8), at(18, 0)], (34, 30, 28), 4.6)
    cells[4, 5] = p.done(0.6, 92, 0.8)
    cells[5, 5] = soft(step(0.0, 0.42, 0.42 - np.hypot(x * 1.3, y) + 0.05 * lumps) ** 1.3, (16, 14, 13), 0.92)
    drop = np.maximum(step(0.0, 0.03, 0.19 - np.hypot(x, (y + 0.22) * 1.2) + 0.03 * lumps), step(0.35, 0.6, spectrum(93, 0.02, 0.08, (1, 0.02), CELL)) * step(0.17, 0.10, abs(x)) * step(-0.25, -0.15, y) * step(0.42, -0.1, y))
    cells[6, 5] = soft(drop, (20, 16, 12), 0.85)
    cells[7, 5] = soft(step(0.7, 1.0, spectrum(94, 0.02, 0.10, (1, 0.03), CELL) + 0.6 * (0.3 - y)) * step(0.44, 0.0, y), (108, 58, 28), 0.75)

    # Small stencils that need no words.
    p = Pen(); p.shape([(50, 8), (74, 48), (74, 66), (62, 82), (38, 82), (26, 66), (26, 48)], YELLOW); p.box(47, 4, 53, 90, (0, 0, 0, 0)); cells[0, 6] = p.done(0.3, 100)    # fuel
    p = Pen(); p.arc(50, 60, 20, 330, 200, WHITE, 8); p.line([(50, 40), (50, 24)], WHITE, 8); p.ring(50, 14, 9, WHITE, 5); cells[1, 6] = p.done(0.3, 101)    # a hook
    p = Pen(); p.dot(44, 34, 17, WHITE, 24); p.dot(48, 76, 12, WHITE, 14); p.box(20, 55, 80, 60, (0, 0, 0, 0)); cells[2, 6] = p.done(0.35, 102)    # a sole
    p = Pen(); p.dot(46, 36, 14, WHITE, 21); p.dot(50, 72, 10, WHITE, 12); p.ring(50, 50, 44, RED, 8); p.line([(20, 20), (80, 80)], RED, 8); cells[3, 6] = p.done(0.3, 103)
    p = Pen(); p.shape([(50, 8), (96, 88), (4, 88)], YELLOW); [p.line([(32 + 18 * k, 78), (27 + 18 * k, 68), (37 + 18 * k, 58), (32 + 18 * k, 46 if k != 1 else 34)], BLACK, 5) for k in range(3)]; cells[4, 6] = p.done(0.25, 104)    # hot
    p = Pen(); p.ring(28, 50, 16, YELLOW, 8); p.ring(72, 50, 16, YELLOW, 8); p.line([(38, 50), (62, 50)], YELLOW, 9); cells[5, 6] = p.done(0.3, 105)    # a chain
    p = Pen(); p.shape([(50, 8), (96, 88), (4, 88)], YELLOW); p.shape([(56, 26), (36, 58), (49, 58), (42, 82), (66, 50), (53, 50)], BLACK); cells[6, 6] = p.done(0.25, 106)
    p = Pen(); [p.line([(8, y), (24, y - 8), (40, y), (56, y - 8), (72, y), (92, y - 8)], WHITE, 6) for y in (52, 70, 88)]; p.line([(50, 8), (50, 34), (40, 24), (50, 34), (60, 24)], WHITE, 6); cells[7, 6] = p.done(0.3, 107)    # how deep it may go
    p = Pen(2); [p.shape([(k * 25, 65), (k * 25 + 12.5, 65), (k * 25 + 25, 35), (k * 25 + 12.5, 35)], YELLOW if k % 2 == 0 else BLACK) for k in range(8)]; [p.shape([(k * 25 + 12.5, 65), (k * 25 + 25, 65), (k * 25 + 37.5, 35), (k * 25 + 25, 35)], BLACK if k % 2 == 0 else BLACK) for k in range(7)]; cells[0, 7] = p.done(0.4, 108)
    p = Pen(2); [p.shape([(x, 25), (x + 22, 25), (x + 44, 50), (x + 22, 75), (x, 75), (x + 22, 50)], WHITE) for x in (10, 60, 110)]; cells[2, 7] = p.done(0.4, 109)
    p = Pen(); p.ring(50, 50, 40, WHITE, 6); digits(p, "30", WHITE, 28, 34, 30, 5.5); cells[4, 7] = p.done(0.35, 110)    # what a bridge must carry
    p = Pen(); p.line([(28, 78), (66, 36)], WHITE, 11); p.arc(74, 26, 13, 330, 240, WHITE, 9); p.ring(24, 82, 10, WHITE, 7); cells[5, 7] = p.done(0.35, 111)
    p = Pen(); p.box(12, 20, 88, 80, PALE); p.box(42, 28, 58, 72, GREEN); p.box(28, 42, 72, 58, GREEN); cells[6, 7] = p.done(0.3, 112)    # the box for wounds, in green: the red one belongs to others
    p = Pen(); p.box(18, 18, 62, 38, SAND); p.line([(40, 36), (70, 88)], SAND, 8); cells[7, 7] = p.done(0.35, 113)

    page = np.zeros((CELL * 8, CELL * 8, 4), "u1")
    for (i, j), cell in cells.items():
        page[j * CELL:j * CELL + cell.height, i * CELL:i * CELL + cell.width] = np.asarray(cell)
    # The colour goes on where nothing is, so that small versions have no dark edge.
    known = page[..., 3] > 0
    for k in range(6):
        for axis in (0, 1):
            for way in (-1, 1):
                near, there = np.roll(page, way * 2 ** k, axis), np.roll(known, way * 2 ** k, axis)
                new = there & ~known
                page[new, :3] = near[new, :3]
                known |= new
    return Image.fromarray(page, "RGBA")


def main():
    what = [a for a in sys.argv[1:] if not a.startswith("--")] or ["skin", "signs"]
    look = next((Path(a[7:]) for a in sys.argv if a.startswith("--look=")), None)
    for name in what:
        page = {"skin": skin, "signs": signs}[name]()
        page.save(OUT / f"{name}.webp", quality=80, method=6, exact=True)
        print(name, page.size, (OUT / f"{name}.webp").stat().st_size // 1024, "KB")
        if look:
            under = Image.new("RGBA", page.size, (86, 98, 70, 255))
            (Image.alpha_composite(under, page) if name == "signs" else Image.merge("RGB", page.split()[:3])).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(look / f"{name}.jpg")
            if name == "skin":
                page.split()[3].resize((1024, 1024)).save(look / "skin-tone.jpg")


if __name__ == "__main__":
    main()
