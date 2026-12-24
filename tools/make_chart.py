#!/usr/bin/env python3
"""Draws the ink of the old sea chart that covers undiscovered ground.

    pip install numpy pillow scipy
    python3 tools/make_chart.py

The picture covers the whole world at 2 pixels per metre. It holds the distance to the nearest ink edge instead of
the ink itself (128 is the edge, higher is ink, 6 pixels up or down is the full range), so the shader can cut it at
one half and the lines stay sharp at any zoom. Paper, stains, rhumb lines and the border are made in the shader.

Every sketch is a function that draws around (0, 0) in metres, y downwards. PLACES says where it goes on the chart.
Later shapes hide earlier ones, as paper cut-outs would, so each sketch is drawn from back to front.
"""
import math
from contextlib import contextmanager
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps
from scipy.ndimage import distance_transform_edt, gaussian_filter, label

OUT = Path(__file__).resolve().parent.parent / "game" / "assets" / "terrain" / "chart.webp"
WEST, NORTH, WIDE, HIGH = -320, -320, 1280, 1216  # metres
PER_METRE, FINER, REACH = 2, 4, 6  # pixels per metre, size of the drawing over the picture, range of the field
S = PER_METRE * FINER
LIGHT = np.array([0.6, 0.8])  # away from the light, which falls from the upper left
# P052 Italic, the free Palatino of URW++ (AGPL with an exception for use in documents), package fonts-urw-base35.
FONT = "/usr/share/fonts/opentype/urw-base35/P052-Italic.otf"
rng = np.random.default_rng()


# ---- curves -------------------------------------------------------------------------------------------------------

def smooth(points, closed=False):
    """A soft curve through all points (centripetal Catmull-Rom)."""
    p = np.asarray(points, float)
    if len(p) < 3 and not closed:
        return p
    p = np.vstack([p[-1], p, p[:2]]) if closed else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    gap = np.sqrt(np.hypot(*np.diff(p, axis=0).T)).clip(1e-3)[:, None]
    slope = np.diff(p, axis=0) / gap
    bend = (slope[:-1] * gap[1:] + slope[1:] * gap[:-1]) / (gap[:-1] + gap[1:])
    t = np.linspace(0, 1, 14, endpoint=False)[:, None]
    out = [(2 * t**3 - 3 * t**2 + 1) * p[i + 1] + (t**3 - 2 * t**2 + t) * gap[i + 1] * bend[i]
           + (3 * t**2 - 2 * t**3) * p[i + 2] + (t**3 - t**2) * gap[i + 1] * bend[i + 1] for i in range(len(p) - 3)]
    return np.vstack(out + [p[-2]])


def path(text, closed=False):
    """Points as text, "x,y x,y"; a | makes the point before it a sharp corner."""
    pieces = [[tuple(map(float, q.split(","))) for q in piece.split()] for piece in text.split("|")]
    for i in range(1, len(pieces)):
        pieces[i].insert(0, pieces[i - 1][-1])
    if closed and len(pieces) == 1:
        return smooth(pieces[0], True)
    if closed:
        pieces[-1].append(pieces[0][0])
    return np.vstack([smooth(piece) for piece in pieces])


def even(points, count):
    """The same curve as evenly spaced points."""
    p = np.asarray(points, float)
    along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))])
    at = np.linspace(0, along[-1], count)
    return np.column_stack([np.interp(at, along, p[:, 0]), np.interp(at, along, p[:, 1])])


def length(points):
    return np.hypot(*np.diff(points, axis=0).T).sum()


def between(a, b, share):
    return even(a, 90) * (1 - share) + even(b, 90) * share


def across(points):
    """Unit vectors at right angles to a curve."""
    along = np.gradient(points, axis=0)
    return np.column_stack([-along[:, 1], along[:, 0]]) / np.hypot(*along.T).clip(1e-9)[:, None]


def arc(x, y, rx, ry=None, start=0, end=360, turn=0):
    a, c = np.radians(np.linspace(start, end, 73)), math.radians(turn)
    u, v = rx * np.cos(a), (ry or rx) * np.sin(a)
    return np.column_stack([x + u * math.cos(c) - v * math.sin(c), y + u * math.sin(c) + v * math.cos(c)])


def curl(x, y, heading, size, bend=0.0, coil=0.0, late=3):
    """An arm that starts at (x, y): it bends evenly (degrees over the whole length) and coils up towards its tip."""
    t = np.linspace(0, 1, 160)
    angle = np.radians(heading + bend * t + coil * t**late)
    step = size / len(t)
    return np.column_stack([x + np.cumsum(np.cos(angle)) * step, y + np.cumsum(np.sin(angle)) * step])


def moved(points, x=0, y=0, size=1.0, turn=0, flip=1):
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    p = np.asarray(points, float) * (size, size * flip)
    return p @ np.array([[c, s], [-s, c]]) + (x, y)


# ---- the pen ------------------------------------------------------------------------------------------------------

class Pen:
    """A sheet of paper with (0, 0) in the middle. White is ink. A larger scale makes the drawing larger but keeps
    the lines as fine as they were."""

    def __init__(self, wide, high, scale=1.0):
        self.half, self.scale = np.array([wide / 2, high / 2]), scale
        self.deepest = math.inf  # small marks end above this line, so that water never cuts one in half
        self.sheet = Image.new("L", (round(wide * scale * S), round(high * scale * S)))
        self.draw = ImageDraw.Draw(self.sheet)

    def pixels(self, points):
        return [tuple(q) for q in (np.asarray(points, float) + self.half) * self.scale * S]

    def fill(self, points, ink=255):
        self.draw.polygon(self.pixels(points), fill=ink)

    def line(self, points, wide=1.2, start=0.45, end=0.45, ink=255, out=0):
        """A pen stroke that swells in the middle; start and end are the share of the width left at the tips.
        With out (1 or -1, the side that faces away from the form) it is heavy in the shade and fine in the light."""
        size = length(points) * self.scale
        p = even(points, max(int(size / 0.22), 3))
        t = np.linspace(0, 1, len(p))
        ease = lambda tip, u: tip + (1 - tip) * np.sin(np.clip(u / 0.45, 0, 1) * math.pi / 2)
        phase = rng.uniform(0, 6.28, 2)
        hand = 1 + 0.07 * np.sin(t * size / 3.1 + phase[0]) + 0.05 * np.sin(t * size / 1.3 + phase[1])
        if out:
            away = across(p) * out @ LIGHT
            soft = np.pad(away, 8, mode="edge")
            hand = hand * (1 + 0.46 * np.convolve(soft, np.ones(17) / 17, "valid"))
        width = np.maximum(wide * ease(start, t) * ease(end, 1 - t) * hand, 1.0 if out else 0.6)
        for (x, y), r in zip(self.pixels(p), width * S / 2):
            self.draw.ellipse((x - r, y - r, x + r, y + r), fill=ink)

    def shape(self, points, wide=1.5):
        """A closed outline that hides what is behind it."""
        self.fill(points, 0)
        x, y = np.asarray(points, float).T
        turning = np.sign((x * np.roll(y, -1) - np.roll(x, -1) * y).sum())
        self.line(np.vstack([points, points[:1]]), wide, 0.9, 0.9, out=-turning)

    def body(self, back, belly, wide=1.7):
        """A form between two edges that both run to the right, open at both ends. Returns its outline."""
        outline = np.vstack([back, belly[::-1]])
        self.fill(outline, 0)
        self.line(back, wide, 0.8, 0.8, out=-1)
        self.line(belly, wide, 0.8, 0.8, out=1)
        return outline

    def dot(self, x, y, r, ink=255):
        self.fill(arc(x, y, r), ink)

    @contextmanager
    def inside(self, points):
        """Whatever is drawn in this block stays inside the outline."""
        before, mask = self.sheet.copy(), Image.new("L", self.sheet.size, 255)
        ImageDraw.Draw(mask).polygon(self.pixels(points), fill=0)
        yield
        self.sheet.paste(before, mask=mask)

    def contours(self, a, b, shares, wide=1.0, start=0.05, end=0.95, loose=0.08):
        """Engraver's shading: tapered lines that follow the form between two edges."""
        for share in shares:
            u, v = np.clip([start + rng.uniform(-loose, loose), end + rng.uniform(-loose, loose)], 0, 1)
            self.line(between(a, b, share)[int(u * 89):int(v * 89) + 1], wide, 0.3, 0.3)

    def shade(self, edge, long=5.0, gap=2.6, side=-1, lean=0.3):
        """Engraver's shading: short curved strokes that run inwards from an edge and fade, longest in the middle.
        With side -1 they stand on an edge that runs to the right."""
        p = even(edge, 200)
        inwards = across(p) * side
        along = np.gradient(p, axis=0) / np.hypot(*np.gradient(p, axis=0).T)[:, None]
        for i in np.linspace(5, 194, max(int(length(p) * self.scale / gap), 2)).astype(int):
            size = long * (0.45 + 0.55 * math.sin(math.pi * i / 199)) * rng.uniform(0.93, 1.07)
            u = np.linspace(0, 1, 8)[:, None]
            self.line(p[i] + (inwards[i] * u + along[i] * lean * u**2) * size, 1.05, 1, 0.35)

    def hatch(self, points, turn=35, gap=2.3, wide=1.0):
        """Straight parallel lines that fill an outline."""
        middle, far = np.mean(points, axis=0), np.ptp(points, axis=0).max()
        with self.inside(points):
            for d in np.arange(-far, far, gap / self.scale):
                self.line(moved([(-far, d), (far, d)], *middle, turn=turn), wide, 1, 1)

    def tube(self, spine, radii, wide=1.5, side=1, gap=2.7, cover=0.5, bulge=0.32, shade=1.0):
        """A round body along a spine, shaded by short curved lines from one side. Returns both edges."""
        p = even(spine, 200)
        r = np.interp(np.linspace(0, 1, 200), np.linspace(0, 1, len(radii)), radii)[:, None]
        normal = across(p)
        along = normal @ np.array([[0, -1], [1, 0]])
        left, right = p + normal * r, p - normal * r
        self.fill(np.vstack([left, right[::-1]]), 0)
        self.line(left, wide, 0.7, 0.7, out=1)
        self.line(right, wide, 0.7, 0.7, out=-1)
        if gap:
            for i in np.linspace(4, 195, max(int(length(p) * self.scale / gap), 2)).astype(int):
                if r[i] > 1.3 and p[i][1] < self.deepest:
                    u = np.linspace(1, 1 - 2 * cover, 12)[:, None]
                    self.line(p[i] + (normal[i] * u * side + along[i] * bulge * (1 - u**2)) * r[i], shade, 1, 0.3)
        return left, right

    def spikes(self, edge, high=3.0, gap=3.0, side=1, lean=0.6):
        """A row of solid thorns along an edge, larger in the middle."""
        p = even(edge, max(int(length(edge) / gap), 2) * 6 + 1)
        normal = across(p) * side
        along = normal @ np.array([[0, -1], [1, 0]]) * side
        for i in range(0, len(p) - 6, 6):
            if p[i + 3][1] > self.deepest:
                continue
            tall = high * (0.55 + 0.45 * math.sin(math.pi * (i + 3) / len(p)))
            tip = p[i + 3] + (normal[i + 3] - along[i + 3] * lean) * tall
            self.fill(np.vstack([smooth([p[i], (p[i] + tip) / 2 + along[i] * 0.4, tip]), p[i + 6]]))


def sea(pen, x0, x1, y, rows=3, gap=4.7, narrow=7):
    """Broken lines of little waves at the foot of a sketch, narrower with every row."""
    for row in range(rows):
        x, stop = x0 + row * narrow * rng.uniform(0.7, 1.3), x1 - row * narrow * rng.uniform(0.7, 1.3)
        while x < stop - 5:
            w, high = rng.uniform(6.5, 11.5), rng.uniform(0.8, 1.25)
            wave = [(0, 0.2), (0.24, high), (0.55, 0), (0.8, -high), (1.03, -0.5 * high)]
            pen.line(smooth([(x + u * w, y + row * gap + v) for u, v in wave]), 1.45, 0.25, 0.25)
            x += w * rng.choice([1.14, 1.14, 1.25, 1.7])


# ---- compass roses ------------------------------------------------------------------------------------------------

def ray(pen, angle, far, near, spread, wide=1.0):
    """One point of a compass star, needle sharp, split into a light and a dark half."""
    at = lambda a, r: np.array([r * math.sin(math.radians(a)), -r * math.cos(math.radians(a))])
    tip, left, right = at(angle, far), at(angle - spread, near), at(angle + spread, near)
    pen.fill([tip, left, (0, 0), right], 0)
    pen.fill([tip, (0, 0), right])
    inwards = at(angle + 90, wide)
    pen.fill([left, tip, left + (tip - left) * 0.7 + inwards, left + inwards])


def lily(pen, y, size=1.0):
    """The fleur that marks north, standing on y."""
    put = lambda text: moved(path(text, True), 0, y, size)
    mirror = lambda p: p * (-1, 1)
    side = put("1.2,-3.2 | 2.4,-6.6 5.2,-7.6 7.2,-5.6 6.6,-3 4.8,-3 | 5.2,-4.8 4,-5.2 3,-3 2.2,-1.6 |")
    for petal in (side, mirror(side)):
        pen.fill(petal)
    pen.shape(put("0,-13 | 2.6,-8.6 2.2,-5 1,-2.4 | -1,-2.4 -2.2,-5 -2.6,-8.6 |"), 1.2)
    pen.fill(put("0,-13 | 2.6,-8.6 2.2,-5 1,-2.4 | 0,-2.4 |"))
    pen.fill(put("-3.8,-2.6 | 3.8,-2.6 | 3.8,-1 | -3.8,-1 |"))
    pen.fill(put("-1,-1 | 1,-1 | 2.4,1.6 | -2.4,1.6 |"))


def great_rose(pen):
    for r, wide in ((29, 1.0), (26.5, 1.2), (22.2, 1.0)):
        pen.line(arc(0, 0, r), wide, 1, 1)
    for a in range(0, 360, 15):
        pen.fill(np.vstack([arc(0, 0, 26.4, start=a, end=a + 7.5), arc(0, 0, 22.4, start=a + 7.5, end=a)]))
    for i in range(16):
        pen.dot(*moved([(0, -19.6)], turn=i * 22.5 + 11.25)[0], 0.8)
    for i in range(8):
        ray(pen, i * 45 + 22.5, 20.4, 11.2, 17, 0.9)
    for i in range(4):
        ray(pen, i * 90 + 45, 21.4, 8.4, 19)
    for i in range(4):
        ray(pen, i * 90, 33, 9.4, 25, 0.9)
    pen.dot(0, 0, 6.4)
    pen.dot(0, 0, 5.4, 0)
    for i in range(8):
        pen.fill(moved(path("0,0 | 1,-2.6 0,-4.4 | -1,-2.6 |", True), turn=i * 45))
    lily(pen, -29, 1.25)


def small_rose(pen):
    """A plain sailor's rose: an open ring behind slender points."""
    pen.line(arc(0, 0, 14.6), 1.5, 1, 1)
    pen.line(arc(0, 0, 11.6), 1.0, 1, 1)
    for a in range(0, 360, 15):
        pen.line(moved([(0, -14.5), (0, -11.8)], turn=a), 1.0, 1, 1)
    for i in range(4):
        ray(pen, i * 90 + 45, 11, 4.8, 26)
    for i in range(4):
        ray(pen, i * 90, 20.6, 5.4, 26)
    pen.dot(0, 0, 2.6)
    pen.dot(0, 0, 1.4, 0)
    pen.fill(path("0,-30 | 2,-25 0,-20.6 | -2,-25 |", True))
    pen.line(path("-4.4,-22.6 -4.6,-25 -2.8,-25.6 0,-22 2.8,-25.6 4.6,-25 4.4,-22.6"), 1.2, 0.6, 0.6)


def sun_rose(pen):
    """A sun with straight and flaming rays in turn, inside a ring of dots."""
    for i in range(8):
        flame = path("-2.5,-6 -3.4,-9.4 -0.8,-12.4 -1.6,-16 | 1.6,-12.8 2.8,-9.8 1.8,-8 2.5,-6 |", True)
        light = path("-1.4,-6 -2.3,-9.2 0.1,-12 | 0.5,-9.8 -0.1,-8 0.5,-6 |", True)
        pen.fill(moved(flame, turn=i * 45 + 22.5))
        pen.fill(moved(light, turn=i * 45 + 22.5), 0)
    for i in range(8):
        ray(pen, i * 45, 15.8 if i % 2 else 21, 7.4, 21)
    pen.dot(0, 0, 7.8)
    pen.dot(0, 0, 6.7, 0)
    for flip in (-1, 1):
        pen.line(path("1.4,-1.4 2.8,-2.2 4.2,-1.2") * (flip, 1), 1.0, 0.8, 0.8)
    pen.line(path("0.4,-0.4 -0.6,1.2 0.8,1.6"), 1.0, 0.7, 0.7)
    pen.line(path("-2.4,2.8 0,4.1 2.4,2.8"), 1.1, 0.7, 0.7)
    for i in range(40):
        if i % 10:
            pen.dot(*moved([(0, -18.6)], turn=i * 9)[0], 0.8)
    pen.fill(path("0,-27.4 | 2.8,-21.4 | 0,-22.8 | -2.8,-21.4 |", True))


# ---- ships --------------------------------------------------------------------------------------------------------

def sail(pen, x, top, foot, head, base, belly):
    """A square sail full of wind from the left, its yard and its seams."""
    left = smooth([(x - head, top), (x - (head + base) / 2 + belly * 0.55, (top + foot) / 2), (x - base, foot)])
    right = smooth([(x + head, top), (x + (head + base) / 2 + belly, (top + foot) / 2 + 0.6), (x + base + 0.6, foot)])
    bottom = smooth([(x - base, foot), (x + belly * 0.4, foot - 2.4), (x + base + 0.6, foot)])
    outline = np.vstack([left, bottom, right[::-1]])
    pen.shape(outline, 1.3)
    with pen.inside(outline):
        pen.contours(left, right, [0.17, 0.33], 1.0, 0.12, 0.95)
        pen.contours(left, right, [0.52, 0.8], 1.0, 0.55, 0.97)
    pen.line([(x - head - 1.6, top), (x + head + 1.6, top)], 1.9, 0.5, 0.5)


def pennant(pen, x, y, size=1.0):
    pen.fill(moved(path("0,0 4,-1.6 8,0.4 12,-1.2 15,-0.4 | 11,1 8,2.6 4,0.8 0,2.6 |", True), x, y, size))


def ship(pen):
    for a, b in (((-2, -29), (-15, 9)), ((-2, -29), (10, 8)), ((11, -23), (28, -5)), ((11, -23), (3, 11.5)),
                 ((11, -12), (19, 7))):
        pen.line([a, b], 1.0, 1, 1)
    pen.line([(15, 8), (31, -7)], 2.0, 1, 0.5)
    for x, top in ((-15, -19), (-2, -32), (11, -26)):
        pen.line([(x, top), (x, 12)], 1.7, 0.7, 1)
        if x > -15:
            pennant(pen, x, top - 0.6, 0.72)
    lateen = path("-27,-17 -18,-8 -8,0.5 | -16,1 -24,4 | -23.4,-6 -27,-17 |", True)
    pen.shape(lateen, 1.2)
    pen.line(path("-21,-8 -19.4,-3 -20,1.6"), 1.0)
    pen.line(path("-15.6,-3.6 -15,-1 -15.4,0.6"), 1.0)
    pen.line([(-28.4, -18.4), (-7, 1.2)], 1.6, 0.5, 0.5)
    jib = path("13,-20 21,-13 30,-6 | 24,-3 19,2.6 | 19,-8 13,-20 |", True)
    pen.shape(jib, 1.2)
    pen.line(path("17.6,-14 22,-7 22.6,-2.4"), 1.0)
    sail(pen, 11, -21.4, -12, 4.2, 5.8, 3)
    sail(pen, 11, -8, 4, 6.2, 7.2, 3.6)
    sail(pen, -2, -27.4, -15.8, 5, 6.8, 3.4)
    sail(pen, -2, -11.6, 4, 7.4, 8.6, 4.2)
    rail = path("-27,2 | -22,5 -16.5,7 | -16,9.6 -6,11.6 6,11 | 7,8.4 14,7.4 20,5 | 27,5")
    keel = path("-24,24 -10,25 6,25 13,24 | 18,17 22,10 27,5")
    outline = np.vstack([rail, keel[::-1], path("-24,24 -26,16 -25,9 -27,2")])
    pen.shape(outline, 1.7)
    low = path("-25.6,8.6 -16,13.4 -4,15.8 8,15 17,11.6 24,8")
    with pen.inside(outline):
        pen.line(low, 1.7, 1, 0.5)
        pen.line(low + (0, 2.6), 1.0, 1, 0.4)
        pen.contours(low + (0, 4.4), keel, [0.15, 0.5], 1.1, 0.12, 0.62)
        pen.shade(path("12,24 | 18,17 22,10"), 4.4)
        pen.shade(path("-24,24 -26,16 -25.6,9"), 4.4, side=1)
        for x, y in between(rail, low, 0.44)[[10, 24, 33, 42, 51, 62, 71]]:
            pen.fill([(x - 0.8, y - 0.9), (x + 0.8, y - 0.8), (x + 0.8, y + 0.9), (x - 0.8, y + 0.8)])
    pen.line(path("-27,2 -28.6,-1 -26.6,-3.6 -25,-2"), 1.4, 1, 0.5)
    foam = path("-31,23 -26,20.4 -21,22.6 -16,20.8 -10,22.8 -4,21 2,22.8 8,20.8 13,22 17,18.6 22,20 24,23 "
                "| 24,30 | -31,30 |", True)
    pen.fill(foam, 0)
    pen.line(foam[:155], 1.4)
    sea(pen, -36, 33, 26.4)


def caravel(pen):
    """A small ship with two slanting triangular sails, going left."""
    pen.line([(-8, -24), (-8, 12)], 1.7, 0.7, 1)
    pen.line([(15.6, -16), (15.6, 8)], 1.6, 0.7, 1)
    for a, b in (((-8, -24), (-24, 5)), ((15.6, -16), (24, 0)), ((-6, -30), (6, 10))):
        pen.line([a, b], 1.0, 1, 1)
    for x, y, size, sheet in (
            (7.6, -3.6, 0.82, ("11,-23 15,-8 21,2", "21,2 12,1 2,5", "2,5 6,-9 11,-23")),
            (-1.4, 0, 1, ("-5,-31 2.4,-13 5.6,1", "5.6,1 -8,1 -23,5", "-23,5 -15,-14 -5,-31"))):
        leech, foot, luff = (moved(path(edge), x, y, size) for edge in sheet)
        outline = np.vstack([leech, foot, luff])
        pen.shape(outline, 1.3)
        with pen.inside(outline):
            pen.contours(luff[::-1], leech, [0.24, 0.5] if size == 1 else [0.4], 1.0, 0.36, 0.95)
            pen.shade(leech[::-1], 5.6 * size**2)
    pen.line(path("-26.6,9.4 -17.4,-13 -4.4,-35.6"), 2.0, 0.5, 0.4)
    pen.line(path("7.4,4 12,-11 18.4,-26.4"), 1.8, 0.5, 0.4)
    pen.fill(moved(path("0,0 4,-1.6 8,0.4 12,-0.8 | 8,2.4 4,0.8 0,2.4 |", True), -4, -36, 0.8))
    rail = path("-23,7 | -14,10 -4,11.6 6.4,10.8 | 6.8,6.4 | 14.6,5.2 | 15,0.4 | 25.6,-2.4")
    keel = path("-17,20 -4,22 10,22 21,20")
    outline = np.vstack([rail, path("25.6,-2.4 25.2,10 21,20"), keel[::-1], path("-17,20 -20.4,14 -23,7")])
    pen.shape(outline, 1.7)
    with pen.inside(outline):
        low = path("-22,10.4 -14,13 -3,14.8 10,13.6 24.6,9")
        pen.line(low, 1.6, 0.5, 1)
        pen.line(path("7,9.6 15,8.6 25,6"), 1.0, 1, 1)
        pen.shade(path("8,22 21,20 24.8,10"), 5)
        pen.shade(path("-17,20 -20,14 -22.4,9"), 3.4, side=1)
        pen.contours(low + (0, 2), keel, [0.3], 1.1, 0.16, 0.7)
        for x, y in ((18.4, 3.4), (22.4, 2.4)):
            pen.fill([(x - 0.8, y - 0.8), (x + 0.8, y - 1.1), (x + 0.8, y + 0.8), (x - 0.8, y + 1.1)])
    foam = path("-24,20 -19,16.6 -15,18.6 -9,17.4 -3,19.4 4,17.6 10,19.4 17,17.4 25,20 | 25,27 | -24,27 |", True)
    pen.fill(foam, 0)
    pen.line(foam[:113], 1.4)
    sea(pen, -29, 30, 23.4)


# ---- creatures ----------------------------------------------------------------------------------------------------

def ripples(pen, y, bodies):
    """The water line: hides what is under water and lays a ring around each body (middle, half width). The near side
    of the ring cuts the body, so its edges run down into the ring."""
    near = [arc(x, y, half + 2, 2.6, 180, 0) for x, half in bodies]
    far = pen.half
    pen.fill(np.vstack([[(-far[0], y)], *near, [(far[0], y), far, (-far[0], far[1])]]), 0)
    for x, half in bodies:
        pen.line(arc(x, y, half + 2, 2.6, 190, -10), 1.4, 0.3, 0.3)


def coil(pen, spine, radii, side, scales=False):
    """A length of serpent: belly plates on one side, a comb of thorns on the other, scales in between if wanted."""
    left, right = pen.tube(spine, radii, 1.5, side, 2.9 if scales else 4, 0.34)
    belly, comb = (left, right) if side > 0 else (right, left)
    pen.spikes(comb[12:188] if scales else comb[36:168], 3.2, 3.6, -side)
    pen.line(between(belly, comb, 0.4)[3:87], 1.0)
    row = even(between(belly, comb, 0.7), 200)
    if scales:
        step = 4.2 * 200 / length(row)
        for i in np.arange(24, 178, step).astype(int):
            if row[i][1] < pen.deepest:
                pen.line(moved(path("-1.2,-1.2 0.7,-0.9 0.7,0.9 -1.2,1.2"), *row[i],
                               turn=math.degrees(math.atan2(*(row[i + 1] - row[i])[::-1]))), 1.0, 0.8, 0.8)


def serpent(pen):
    pen.deepest = 18
    tail = curl(-57, 24, -70, 34, -30, -50, 2)
    pen.tube(tail, [3.4, 3.2, 2.4, 1.2], side=-1, cover=0.4)
    pen.shape(moved(path("-1,0 | 1,-5 7,-8 | 6.4,-3 9,0 | 5.4,1.6 7.6,7 | 1,5 |", True), *tail[-1], turn=-150), 1.3)
    pen.line(moved([(1, 0), (5.6, 0)], *tail[-1], turn=-150), 1.0, 1, 0.3)
    for x, half, top, r in ((-34.5, 8.5, 5, 3.8), (0, 9.4, -4, 5)):
        lean = 2.5
        spine = smooth([(x - half, 24), (x - half * 0.94 + lean * 0.3, top + 9), (x - half * 0.5 + lean, top + 1.6),
                        (x + lean, top), (x + half * 0.5 + lean, top + 1.6), (x + half * 0.94 + lean * 0.7, top + 9),
                        (x + half, 24)])
        coil(pen, spine, [r * 0.9, r, r, r, r * 0.9], 1)
    x, y = 32, -20
    put = lambda text, closed=False: moved(path(text, closed), x, y)
    pen.shape(put("-1,-3 | -5,-9 -12,-11 | -9.6,-6.6 -14,-4 | -9,-2 -11.4,2.6 | -5,2.4 0,4 |", True), 1.3)
    for a in ("-2,-3.4 -8.4,-8.4", "-2.4,-1.4 -10,-3.8", "-2.4,0.8 -8,1.2"):
        pen.line(put(a), 1.0, 1, 0.3)
    coil(pen, smooth([(27, 24), (30.5, 12), (27, 2), (23.5, -7), (25.5, -16), (32.4, -20)]), [6.8, 6.6, 6, 5.4, 4.8, 4.4], -1, True)
    pen.line(put("9,3.2 14,2 18,3.6 22.6,1.6 | 25,2.6"), 1.2, 1, 0.5)
    pen.line(put("22,1.8 24.4,-0.6"), 1.0, 1, 0.5)
    skull = put("-3,-3.6 1,-6.6 5,-7.6 8,-5.4 13,-4.6 17,-5.8 19.6,-3.6 18.6,-0.4 | 14,-1.2 9.6,0.4 7,2.4 "
                "| 11,4.6 15.6,4.4 16.6,6.4 12,8.2 5,7.4 0,5 -3,4")
    pen.fill(skull, 0)
    pen.line(skull, 1.5, 0.7, 0.7, out=-1)
    pen.dot(6.2 + x, -2.9 + y, 1.6)
    pen.dot(6.6 + x, -3.3 + y, 0.8, 0)
    pen.dot(16.8 + x, -3.5 + y, 0.6)
    for tooth in (12.6, 16.4):
        pen.fill(put(f"{tooth - 0.9},-0.7 | {tooth + 0.9},-0.7 | {tooth},1.6 |", True))
    pen.line(put("-3,-3.6 -0.4,0 -3,4"), 1.3, 0.8, 0.8)
    pen.line(put("14.6,7.4 15.6,10.4 13,13.4"), 1.1, 1, 0.3)
    pen.line(put("11,8 11,11 8.6,13"), 1.1, 1, 0.3)
    ripples(pen, 20.5, [(-56, 3.4), (-43, 3.8), (-26, 3.8), (-9.4, 5), (9.4, 5), (28.6, 6.8)])
    sea(pen, -58, 46, 27, 3, narrow=11)


def whale(pen):
    back = path("-28,-13 -25.5,-6 -18,-3 -8,-8.4 6,-12.6 18,-11.6 26.6,-6 30,2")
    belly = path("-32,-10.5 -30,-1 -23,6.5 -10,12.5 5,15 20,14 27.4,10.8 30.8,6.4 30,2")
    fluke = path("0,0 | -5,-1 -10,-5.6 -17,-5 | -12,-9.6 -4,-8.4 0.6,-5.4 | 3.4,-10.6 11,-13.4 15.4,-10.4 | "
                 "9.6,-8.4 7,-2.4 2.6,0 |", True)
    pen.shape(moved(fluke, -31, -11, turn=-6), 1.5)
    for a in ("-1.6,-3 -7,-6.4 -12,-6.4", "2.4,-3 6,-8 11,-10"):
        pen.line(moved(path(a), -31, -11, turn=-6), 1.0, 1, 0.3)
    outline = pen.body(back, belly, 1.8)
    with pen.inside(outline):
        pen.contours(back, belly, [0.11, 0.21, 0.31], 1.0, 0.28, 0.66)
        pen.contours(back, belly, [0.42], 1.0, 0.3, 0.55)
        pen.line(path("31,2.4 24,4.8 17,4.4 11.4,0.6"), 1.5, 1, 0.5)
        for share in (0.12, 0.45, 0.78):
            pen.line(between(path("27.4,7 21,8.6 12,8 3,5.8"), path("26,11.4 18,15 6,15.4 -6,12"), share)[:62], 1.0)
        pen.shade(path("-31.5,-9 -30,-1 -23,6.5 -10,12.5"), 5)
    pen.dot(9.4, -1.6, 1.1)
    flipper = path("3,5.4 | -1,8 -5,14.6 -10.6,17.4 | -11,11 -8,6 -3,4")
    pen.fill(flipper, 0)
    pen.line(flipper, 1.4, 0.4, 0.4, out=-1)
    pen.line(path("-4,6.6 -6.6,9.6"), 1.0, 1, 0.3)
    for flip in (1, -1):
        for spray in ("0,0 1,-8 5,-13 10,-12.6 12.4,-8.6", "0,-3 0.8,-12 4,-17.4 9.4,-18"):
            pen.line(moved(path(spray) * (flip, 1), 17.5, -14), 1.4, 0.7, 0.35)
        for x, y in ((13.4, -5), (8, -8.6), (13, -15.4)):
            pen.fill(moved(path("0,-2 | 1.2,0.5 0,1.4 -1.2,0.5 |", True) * (flip, 1), 17.5 + x * flip, -14 + y))
    foam = path("-33,11 -27,8 -21,11 -15,9.4 -9,12 -3,10.6 4,13 10,11.4 16,12.6 22,10 28,11 33,8 38,11 | 38,24 | -33,24 |",
                True)
    pen.fill(foam, 0)
    pen.line(foam[:169], 1.4)
    sea(pen, -38, 40, 16.8, 3)


def narwhal(pen):
    """A slim spotted whale with a twisted horn, rising to the left."""
    horn = np.array([(-22, -4.6), (-48, -16), (-23.6, 0.6)])
    pen.shape(horn, 1.2)
    with pen.inside(horn):
        for t in np.linspace(0.08, 0.7, 6):
            x, y = horn[0] * (1 - t) + horn[1] * t
            pen.line([(x + 0.6, y - 1.6), (x - 1.8, y + 4)], 1.0, 1, 1)
    back = path("-24.4,1 -23,-4 -19,-7.4 -12,-9 0,-7.4 12,-1.6 21,2 28,-1 32.6,-8")
    belly = path("-24.4,1 -22.6,4.4 -16,7 -4,9.6 10,9.4 22,8 31,2.4 36,-6.6")
    fluke = path("0,0 | -5.4,-3.6 -8.6,-9.4 -7.4,-14.6 | -3,-11.6 0.6,-9 2.4,-6.6 | 6,-8 11,-7.4 15.6,-3.4 | 9.6,-3 5,0 3.4,1.6 |",
                 True)
    pen.shape(moved(fluke, 32, -6), 1.4)
    pen.line(moved(path("0.6,-3 -2.6,-7 -4.6,-10.4"), 32, -6), 1.0, 1, 0.3)
    pen.line(moved(path("3.4,-3 7.4,-4.6 10.6,-4.4"), 32, -6), 1.0, 1, 0.3)
    outline = pen.body(back, belly, 1.7)
    with pen.inside(outline):
        pen.shade(between(back, belly, 0.94)[16:62], 4.6, 2.8)
        pen.shade(belly[94:], 3)
        for row, share in enumerate((0.25, 0.44)):
            line = between(back, belly, share)
            for i in range(20 + row * 3, 60, 7):
                x, y = line[i] + rng.uniform(-0.7, 0.7, 2)
                pen.fill(arc(x, y, rng.uniform(0.8, 1.25), 0.7, turn=20))
    pen.line(path("-24,1.6 -20.6,2.4 -18,0.8"), 1.2)
    pen.dot(-16.6, -2.6, 1.1)
    foam = path("-31,9 -26,6.4 -20,8.6 -14,7.2 -7,9 0,7.4 7,9 13,7.2 20,8.6 25,6 31,9 | 31,20 | -31,20 |", True)
    pen.fill(foam, 0)
    pen.line(foam[:141], 1.4)
    sea(pen, -36, 36, 13, 3, narrow=9)


def arm(pen, x, y, heading, size, bend, coil, thick, side=1, late=3):
    """One arm of the kraken: shaded outside, suckers inside."""
    spine = curl(x, y, heading, size, bend, coil, late)
    left, right = pen.tube(spine, [thick, thick * 0.85, thick * 0.66, thick * 0.42, 0.4], 1.5, side, 3.6, 0.22)
    row = even(between(right if side > 0 else left, spine, 0.66), 200)
    at = 6
    while at < 172:
        r = max(thick * (1 - at / 220) * 0.3, 0.9)
        if row[int(at)][1] < pen.deepest:
            pen.dot(*row[int(at)], r)
        at += (r * 2 + 1.8) * 200 / length(row)


def kraken(pen):
    pen.deepest = 19
    arm(pen, -16, 25, -108, 76, -12, -400, 3.9, -1, 4)
    arm(pen, 19, 25, -66, 45, -20, -170, 3.6, -1, 3)
    low = 6  # how deep the head sits in the water
    mantle = path("-10,6 -13.4,-4 -12.6,-18 -6,-29 1,-33 8,-28 13.6,-17 14,-4 11,6 | 13,23 | -12,23 |", True) + (0, low)
    pen.shape(mantle, 1.8)
    with pen.inside(mantle):
        pen.shade(path("14,-6 13.6,-17 8,-28 1,-33") + (0, low), 6)
        pen.shade(np.array([(-10.5, 22.4), (0, 23.4), (10, 22.4)]), 6, 3)
        for x, y, r in ((-7, -19, 1.7), (-3, -24.5, 1.4), (-8.4, -12.6, 1), (-3.4, -16.6, 1), (1, -20, 0.9)):
            pen.fill(arc(x, y + low, r, r * 0.8))
    for flip in (-1, 1):
        eye = lambda text, closed=False: path(text, closed) * (flip, 1) + (0, low)
        pen.shape(eye("2,1.4 4.4,-3.4 9,-4.8 12.4,-1.6 10.4,3 5.4,4.2", True), 1.3)
        pen.dot(7 * flip, low - 0.4, 2.5)
        pen.fill(arc(7 * flip + 0.8, low - 1.2, 0.85), 0)
        pen.line(eye("1.4,-4 4.6,-8 10.4,-8.2 14,-4.4"), 1.8, 0.4, 0.4)
        pen.line(eye("3,7 7,7.6 10.6,5.6"), 1.1)
    arm(pen, -34, 25, -96, 60, -30, -350, 4.2, -1, 3.4)
    arm(pen, 35, 25, -90, 84, 24, 350, 4.3, 1, 3.4)
    arm(pen, 52, 25, -110, 24, 60, 200, 2.4, 1, 2)
    ripples(pen, 21.5, [(-33.5, 5), (1, 22), (34.5, 5), (50.5, 2.6)])
    sea(pen, -46, 52, 28, 3, narrow=11)


def squid(pen):
    """The giant squid, swimming up to the left. Drawn upright and turned on the chart."""
    for x, heading, bend, coil in ((-5, 108, -30, 120), (5, 72, 30, -140)):
        spine = curl(x, 8, heading, 47, bend, coil, 2)
        pen.tube(spine, [1.3, 1.1, 1.0, 1.0], 1.1, gap=0)
        x1, y1 = spine[-1]
        dx, dy = spine[-1] - spine[-4]
        club = moved(path("-2,-1 3,-2.6 8,-1.6 10.6,0 | 8,1.8 3,2.6 -2,1 |", True), x1, y1,
                     turn=math.degrees(math.atan2(dy, dx)))
        pen.shape(club, 1.3)
        for d in (1.6, 4.4, 7):
            pen.dot(*moved([(d, 0)], x1, y1, turn=math.degrees(math.atan2(dy, dx)))[0], 0.7)
    for x, heading, bend, coil, size in ((-5.4, 132, -60, 230, 30), (5.4, 48, 60, -240, 31), (-3.2, 108, -25, 120, 31),
                                         (3.4, 72, 25, -120, 30), (0, 96, -40, 90, 26)):
        pen.tube(curl(x, 8, heading, size, bend, coil, 2), [2.5, 2.3, 1.7, 0.2], 1.3, 1, 2.6, 0.6)
    fin = path("0,-34 | 4,-28 13,-22 14.6,-17 | 9,-13.6 5,-13 | -5,-13 -9,-13.6 -14.6,-17 | -13,-22 -4,-28 |", True)
    pen.shape(fin, 1.6)
    for flip in (-1, 1):
        for a in ("6.4,-15.6 9,-19 8.4,-22", "9.8,-15.6 11.6,-18"):
            pen.line(path(a) * (flip, 1), 1.0, 1, 0.3)
    body = path("0,-34 | 4,-26 6.4,-16 7,-6 5.4,1 | 6.6,4 5,9.6 | 0,11 -5,9.6 | -6.6,4 -5.4,1 | -7,-6 -6.4,-16 -4,-26 |", True)
    pen.shape(body, 1.6)
    with pen.inside(body):
        side, middle = path("4,-26 6.4,-16 7,-6 5.4,1"), path("0,-27 0,-16 0,-6 0,1")
        pen.shade(side[::-1], 6)
        pen.contours(side, middle, [0.95], 1.0, 0.2, 0.6)
        pen.line(path("-5.6,1 0,3.4 5.6,1"), 1.4, 1, 1)
    for x in (-4.4, 4.4):
        pen.dot(x, 5.8, 1.9)
        pen.dot(x + 0.5, 5.3, 0.75, 0)


def fish(pen, x, y, size, turn=0, slim=False):
    """A fish, nose to the left, twenty metres long at size 1. A big one gets scales, a small one a few ribs."""
    put = lambda text, closed=False: moved(path(text, closed) * (1.1, 0.72) if slim else path(text, closed), x, y, size, turn)
    pen.shape(put("6,0.6 | 9.6,-3 13,-5 | 11.4,0 13.4,5.4 | 9,3.6 6,1.4 |", True), 1.3)
    for a in ("8,0 11,-2.4", "8,1.4 11,3"):
        pen.line(put(a), 1.0, 1, 0.4)
    if slim:
        pen.shape(put("-1,-4 | 1,-8.4 4,-8 | 4.4,-2 |", True), 1.1)
        pen.fill(put("0.4,3 | 3.4,9 5,8 | 4.6,2 |", True))
    else:
        pen.shape(put("-4.4,-3.6 | -2.6,-7.8 | -0.8,-6.6 | 1,-7.6 | 2.4,-5.8 | 4.6,-5.8 | 5,-2 |", True), 1.1)
        pen.fill(put("-3.4,4 | -1.4,8.8 | 0.4,7.6 | 1.8,4 |", True))
    body = put("-10,0.4 | -7,-3.4 -1.6,-5 4,-3 7.4,-0.4 | 7.4,1.6 3,4 -2.4,5 -7,3.6 |", True)
    pen.shape(body, 1.5)
    with pen.inside(body):
        pen.line(put("-3.6,-4.8 -2,0 -3.8,5"), 1.2, 1, 1)
        if size > 1:
            for row, sy in enumerate((-2.6, 0, 2.6)):
                for sx in np.arange(0.4 + row % 2 * 1.4, 7, 2.8):
                    pen.line(put(f"{sx - 0.9},{sy - 1.3} {sx + 0.5},{sy} {sx - 0.9},{sy + 1.3}"), 1.0, 0.7, 0.7)
        else:
            for sx in (0.4, 3.2, 6):
                pen.line(put(f"{sx},4.4 {sx + 1.4},1.8 {sx + 0.6},-0.6"), 1.1, 1, 0.3)
    eye = put("-6.6,-0.7 -6.6,-0.7")[0]
    pen.dot(*eye, 1.5, 0)
    pen.dot(*eye, 0.8)
    pen.line(put("-9.6,1.4 -7.6,1.9"), 1.0, 1, 0.5)


def shoal(pen):
    for x, y, size, turn, slim in ((15, -18, 0.85, 16, True), (-10, -8, 1.2, 4, False), (19, 0, 0.95, -9, True),
                                   (-11, 11, 0.9, -18, True), (9, 18, 0.8, 8, False)):
        fish(pen, x, y, size, turn, slim)
    for x, y in ((-27, -10), (-28, 3), (-30, -14.4)):
        pen.line(arc(x, y, 1.3), 1.0, 1, 1)


def dolphin(pen, x, y, size, turn=0):
    """A leaping dolphin, nose to the right, about forty metres along its back."""
    put = lambda text, closed=False: moved(path(text, closed), x, y, size, turn)
    pen.shape(put("-17.6,9 | -23,8.4 -28.4,11 -31.6,16 | -26.4,15 -22.6,16 | -21.6,20.6 -18,24.6 | -15.4,19 -15.4,12 |", True), 1.3)
    pen.line(put("-20.4,11.6 -25.4,12.6"), 1.0, 1, 0.3)
    pen.line(put("-18.6,14.4 -18.4,20"), 1.0, 1, 0.3)
    pen.shape(put("2,-8 | -4,-13.4 -11.4,-15 | -9,-10.8 -9,-6 |", True), 1.3)
    pen.line(put("-2.4,-10 -7,-12.6"), 1.0, 1, 0.4)
    back = put("-22,12.4 -17,0.6 -8,-7 3,-9 10.6,-6.6 14.4,-1.8 | 18,-0.8 22,2.6")
    belly = put("-17.4,14.6 -12,7.4 -4,3.4 4,3.6 11.6,5.6 | 17,6 21,4.8 22,2.6")
    with pen.inside(pen.body(back, belly, 1.6)):
        pen.contours(back, belly, [0.26], 1.0, 0.2, 0.62)
        pen.shade(belly[:46], 4.6 * size)
    pen.line(put("22,3 16.6,3.2 12.4,1.6"), 1.2)
    pen.dot(*put("10.4,-1.4 10.4,-1.4")[0], 1.1)
    flipper = put("5,2 | 3,8 -2.4,12.4 | -3,7 -0.6,2")
    pen.fill(flipper, 0)
    pen.line(flipper, 1.3, 0.4, 0.4, out=-1)
    pen.line(put("1.8,4 0,8.4"), 1.0, 1, 0.3)


def dolphins(pen):
    sea(pen, -40, 38, 33.4, 2)
    dolphin(pen, 22, -20, 0.8, 6)
    dolphin(pen, -14, 4, 0.95, -4)


def turtle(pen):
    """Seen from above, swimming up."""
    for flip in (-1, 1):
        put = lambda text, closed=False: path(text, closed) * (flip, 1)
        front = put("7,-10 | 13,-15.4 21,-15 26.6,-7 29,2.6 | 23.6,-0.6 18,-5.4 10,-4.6 |", True)
        pen.shape(front, 1.5)
        with pen.inside(front):
            pen.shade(put("10,-4.6 18,-5.4 23.6,-0.6 29,2.6") if flip > 0 else put("29,2.6 23.6,-0.6 18,-5.4 10,-4.6"), 5)
        pen.line(put("12,-11.4 17,-12 21.4,-9.6"), 1.1)
        pen.shape(put("7,12 | 13,13 17,19 16.4,24 | 11.6,21.6 6,19 |", True), 1.4)
        pen.line(put("10,16 13.6,19.4"), 1.1)
    pen.shape(path("0,18 | 1.8,22 0,25.6 | -1.8,22 |", True), 1.2)
    pen.shape(path("-3.6,-15 -4.6,-20 -3,-24.6 0,-26.4 3,-24.6 4.6,-20 3.6,-15"), 1.5)
    for x in (-2.6, 2.6):
        pen.dot(x, -21.6, 0.8)
    pen.line(path("0,-25 0,-22.4"), 1.0)
    shell = path("0,-17 7,-15.6 12,-9 13.4,-1 11.4,8 6,15.6 0,20 -6,15.6 -11.4,8 -13.4,-1 -12,-9 -7,-15.6", True)
    pen.shape(shell, 1.8)
    inner = shell * (0.79, 0.81) + (0, 0.2)
    pen.line(inner, 1.2, 1, 1)
    for i in np.linspace(0, len(shell) - 1, 23).astype(int)[:-1]:
        pen.line([shell[i], inner[i]], 1.0, 1, 1)
    with pen.inside(inner):
        ridge = [(4.4, -11), (5.6, -5.6), (4.4, -3), (5.8, 2.4), (4.2, 5), (4.4, 9.6), (2.6, 12.4)]
        for flip in (-1, 1):
            side = np.array(ridge) * (flip, 1)
            pen.line(side, 1.1, 1, 1)
            for i, x, y in ((1, 12, -8), (3, 13, 3.6), (5, 10, 13)):
                pen.line([side[i], (x * flip, y)], 1.1, 1, 1)
        for i in (0, 2, 4, 6):
            x, y = ridge[i]
            pen.line([(-x, y), (x, y)], 1.1, 1, 1)
        pen.contours(shell[:100], shell[:100] * 0.3, [0.42, 0.6], 1.0, 0.36, 0.8)


def seahorse(pen):
    spine = np.vstack([path("3,-15 7,-11 6.4,-5 2,0.6 0.4,6 3.4,12"), curl(3.4, 12, 62, 34, 25, 430, 1.6)])
    pen.shape(path("8,-3 | 14,-6 17,-1.6 15.6,4 | 10,5 6,4.4 |", True), 1.4)
    for a in ("8.4,-0.6 14,-2.6", "8,1.4 14.4,1", "7.6,3 13,3.8"):
        pen.line(path(a), 1.0, 1, 0.4)
    left, right = pen.tube(spine, [3.4, 4, 5, 6.4, 6, 4.4, 3.4, 2.8, 2.2, 1.6, 1.2, 0.8], 1.6, 1, 2.6, 0.95, 0.35)
    pen.line(between(left, right, 0.36)[8:60], 1.0)
    face = path("5,-11 8,-16 6,-21.6 1,-23.6 -3.4,-21 -6,-17.4 -13,-14.6 | -14.6,-11.6 -12.6,-10.6 | -6.4,-12.6 -3,-11 0,-9.4 |", True)
    pen.shape(face, 1.6)
    pen.fill(path("0,-23 | -1.6,-27.4 1,-26 | 1.6,-30 4,-26.6 | 7.6,-28.6 6.6,-24.4 | 10.4,-23.4 7,-20.4 |", True))
    pen.dot(-0.6, -18, 1.6)
    pen.dot(-0.9, -18.4, 0.65, 0)
    pen.line(path("4,-19.6 5.4,-16 3.4,-12.4"), 1.2)
    pen.line(path("-6,-14.8 -10.6,-13"), 1.0)


def wing(pen, front, rear):
    """A long wing from the shoulder to the tip: dark at the tip, with two rows of feathers that follow it."""
    a, b = even(front, 101), even(rear, 101)
    outline = np.vstack([a, b[::-1]])
    at = lambda along, share: a[int(along)] * (1 - share) + b[int(along)] * share
    pen.fill(outline, 0)
    pen.line(outline, 1.4, 0.9, 0.9, out=-1)
    with pen.inside(outline):
        pen.fill(np.vstack([a[86:], b[80:][::-1]]))
        for first, last, step, top, low, sweep in ((8, 74, 9.4, 0.6, 1, 11), (4, 56, 13, 0.22, 0.4, 13)):
            for i in np.arange(first, last, step):
                pen.line(smooth([at(i, top), at(i + sweep * 0.6, (top + low) / 2 + 0.05), at(i + sweep, low)]), 1.0, 0.5, 0.8)


def albatross(pen):
    """Gliding to the left, seen from above and a little from the side."""
    wing(pen, path("-6,-3 -5,-12 0,-21 | 11,-30 28,-38"), path("4,-3 5,-10 8.6,-17.4 16,-26 28,-38"))
    pen.shape(path("13,-1.4 | 18,-3 22.6,-3.8 24,0.8 22.6,5 18,4.4 | 13,3.4 |", True), 1.3)
    for a in ("17.6,-0.4 21.6,-1.4", "17.6,1.8 21.6,2.6"):
        pen.line(path(a), 1.0, 1, 0.4)
    body = path("-16.4,-1.6 -14.6,-4.4 -11,-4.8 -6,-4 2,-4.2 9,-2.8 16,0 | 16,2 9,4.8 1,5.4 -6,4 -11,1.8 -15,1 |", True)
    pen.shape(body, 1.5)
    with pen.inside(body):
        pen.shade(path("3,5.4 9,4.8 16,2"), 4)
    pen.shape(path("-15.8,-2.8 | -21,-2.4 -25,-2.4 -27,1.8 | -24.4,0.5 -15.6,0.6 |", True), 1.1)
    pen.dot(-12.8, -2, 0.95)
    wing(pen, path("-6.4,1 -7.4,11 -4,21 | 4,30 19,39"), path("4,2 3.4,10 5.6,18.4 10.4,27 19,39"))


def nautilus(pen):
    """A chambered shell, cut open: one spiral and its walls."""
    grow = 0.178
    at = lambda a: np.column_stack([np.cos(a), np.sin(a)]) * (0.62 * np.exp(grow * a))[:, None]
    end = 6 * math.pi + 0.35
    outer = at(np.linspace(end - 2 * math.pi, end, 200))
    pen.fill(outer, 0)
    pen.line(at(np.linspace(4.2, end, 700)), 1.9, 0.5, 1, out=-1)
    a = end - 2.1
    while a > 9.5:
        inside, outside = at(np.array([a - 2 * math.pi]))[0], at(np.array([a]))[0]
        back = at(np.array([a - 0.36 - math.pi * 0.96]))[0] * -1.03
        pen.line(smooth([inside, back * 0.98, outside]), 1.15, 0.7, 0.7)
        a -= 0.36 if a > 13 else 0.62
    lip = at(np.array([end]))[0]
    inner = at(np.array([end - 2 * math.pi]))[0]
    pen.line(smooth([lip, (lip + inner) / 2 + (0.4, 5), inner]), 1.5)
    for share in (0.3, 0.6):
        run = at(np.linspace(end - 1.7, end - 0.1, 60))
        low = at(np.linspace(end - 1.7 - 2 * math.pi, end - 0.1 - 2 * math.pi, 60))
        pen.line(run * (1 - share * 0.62) + low * share * 0.62, 1.0, 0.3, 0.3)


# ---- instruments --------------------------------------------------------------------------------------------------

def rope(pen, spine, r=1.65):
    pen.tube(spine, [r, r], 1.0, 1, 2.7, 1.0, 0.8)


def anchor(pen):
    rope(pen, path("3,-21 10,-24 15,-20 14,-12 10,-6.4 2,-4.6 -4,-5"))
    crown = path("-20,1 | -18,12 -9,20.6 0,24.6 | 9,20.6 18,12 20,1 | 16.6,4 13.5,11.5 3.5,19.8 | -3.5,19.8 -13.5,11.5 -16.6,4 |", True)
    pen.shape(crown, 1.5)
    with pen.inside(crown):
        pen.shade(path("0,24.6 9,20.6 18,12 20,1"), 2.6)
    for flip in (-1, 1):
        fluke = path("21.6,-9 | 24,-1 22,8.4 | 17,6 13.4,1.4 | 18,-2 |", True) * (flip, 1)
        pen.shape(fluke, 1.4)
        with pen.inside(fluke):
            pen.shade(path("22,8.4 24,-1 21.6,-9") if flip > 0 else path("-13.4,1.4 -18,-2 -21.6,-9"), 3.4, 2.3)
    shank = path("-1.7,-17 | 1.7,-17 | 2.2,0 3.2,18 | 0,21.6 | -3.2,18 -2.2,0 |", True)
    pen.shape(shank, 1.5)
    pen.contours(path("1.7,-9 2.2,0 3.2,17"), path("-1.7,-9 -2.2,0 -3.2,17"), [0.32], 1.1, 0, 1, 0)
    pen.shape(path("-19,-14 | -10,-15.4 0,-16 10,-15.4 19,-14 | 19,-11.4 | 10,-10.4 0,-10 -10,-10.4 -19,-11.4 |", True), 1.4)
    for x in (-13, -5, 5, 13):
        pen.line([(x, -15), (x, -10.8)], 1.5, 1, 1)
    pen.line(arc(0, -21.4, 4.1), 3.6, 1, 1)
    pen.line(arc(0, -21.4, 4.1), 1.3, 1, 1, 0)
    rope(pen, path("-0.4,-25 1.6,-25.6 3.6,-22 5.4,-22"))
    rope(pen, path("-4,-5 -8.6,-2.6 -5,1.6 4,1.8"))
    rope(pen, path("4,1.8 8,3 8.8,6.6 6.8,9.4 7.2,12"))
    pen.line(path("7,12 6.2,14.4"), 1.1)
    pen.line(path("7.6,12 8.8,14"), 1.1)


def spyglass(pen):
    """Three brass tubes and an eyepiece, lying level; turned on the chart."""
    def tube(x0, x1, r0, r1):
        outline = np.array([(x0, -r0), (x1, -r1), (x1, r1), (x0, r0)])
        pen.shape(outline, 1.5)
        pen.contours(outline[[3, 2]], outline[[0, 1]], [0.17, 0.33], 1.1, 0, 1, 0.02)
        pen.contours(outline[[3, 2]], outline[[0, 1]], [0.5], 1.0, 0.1, 0.6)

    def ring(x, r, wide=2.2):
        edge = np.vstack([arc(x, 0, 1.2, r, 90, 270), arc(x + wide, 0, 1.2, r, -90, 90)])
        pen.shape(edge, 1.3)
        pen.fill(np.vstack([arc(x, 0, 1.2, r, 160, 90), arc(x + wide, 0, 1.2, r, 90, 20)]))
    tube(11, 24, 3, 2.7)
    ring(23, 4, 2)
    ring(26, 3, 1.4)
    tube(-3, 11, 4.2, 4)
    ring(9.6, 4.8)
    outline = np.array([(-25, -6.6), (-3, -5.4), (-3, 5.4), (-25, 6.6)])
    pen.shape(outline, 1.6)
    with pen.inside(outline):
        for x in np.arange(-32, 4, 3.6):
            pen.line([(x, 7), (x + 8, -7)], 1.0, 1, 1)
            pen.line([(x + 8, 7), (x, -7)], 1.0, 1, 1)
    ring(-5, 6.2)
    ring(-26.6, 7.4, 3)
    pen.shape(arc(-26.8, 0, 2.6, 7.4), 1.5)
    pen.shape(arc(-26.8, 0, 1.2, 5), 1.0)


def sextant(pen):
    at = lambda a, r: (r * math.sin(math.radians(a)), -21 + r * math.cos(math.radians(a)))
    limb = lambda r, a=-33, b=33: np.array([at(t, r) for t in np.linspace(a, b, 60)])
    bar = lambda p, q, wide: (pen.line([p, q], wide + 2.2, 1, 1), pen.line([p, q], wide - 0.2, 1, 1, 0))
    bar(at(-31, 24), at(31, 24), 1.8)
    bar(at(0, 24), at(-14, 38), 1.8)
    bar(at(0, 24), at(14, 38), 1.8)
    for a in (-31, 31):
        bar(at(0, 0), at(a, 38), 2.2)
    band = np.vstack([limb(36), limb(42)[::-1]])
    pen.shape(band, 1.6)
    pen.line(limb(38.7), 1.0, 1, 1)
    for i, a in enumerate(np.linspace(-31, 31, 22)):
        pen.line([at(a, 38.7), at(a, 41.6 if i % 3 else 36)], 1.0, 1, 1)
    bar(at(0, 0), at(9, 36), 2.6)
    pen.shape(np.array([at(5, 33.6), at(13, 33.6), at(12.6, 43.6), at(5.4, 43.6)]), 1.5)
    pen.hatch(np.array([at(9, 34), at(12.4, 34), at(12, 43), at(9, 43)]), 80, 2.1)
    for x0, x1, r in ((-22, -5, 2.6), (-26, -21, 3.4), (-5, -1, 3.6)):
        glass = np.array([(x0, -5 - r), (x1, -5 - r), (x1, -5 + r), (x0, -5 + r)])
        pen.shape(glass, 1.5)
        pen.line([(x0 + 0.6, -5 + r * 0.4), (x1 - 0.6, -5 + r * 0.4)], 1.1, 1, 1)
    pen.shape(np.array([(12, -10), (17, -11), (18, -2), (13, -1)]), 1.5)
    pen.hatch(np.array([(12, -10), (17, -11), (18, -2), (13, -1)]), -35, 2)
    pen.dot(0, -21, 4.6)
    pen.dot(0, -21, 3.2, 0)
    pen.dot(0, -21, 1.3)
    pen.shape(np.array([(-5, -28), (2.2, -30), (3.2, -26), (-4, -24.4)]), 1.4)


def dividers(pen):
    """The brass compasses that measure a course."""
    for flip in (1, -1):
        leg = path("0.4,-14 | 4.4,-13 6.4,-6 6.6,2 | 8.6,12 11.6,26 | 6.4,14 2.6,3 | 1.6,-4 0.4,-9 |", True) * (flip, 1)
        pen.shape(leg, 1.4)
        if flip > 0:
            pen.fill(path("5,-10 6.4,-6 6.6,2 | 8.6,12 11.6,26 | 7.6,13 5,2 4.6,-5 |", True))
        else:
            pen.line(path("-3.2,-11 -4.4,-4 -4.4,3 -7.6,14"), 1.0)
        pen.shape(moved(path("-2.7,-1.1 | 2.7,-1.1 | 2.7,1.3 | -2.7,1.3 |", True), 4.7 * flip, 3, turn=-16 * flip), 1.2)
    pen.dot(0, -15, 5.2)
    pen.dot(0, -15, 3.8, 0)
    pen.dot(0, -15, 1.6)
    pen.shape(path("-1.6,-20 | 1.6,-20 | 1.2,-23.6 | -1.2,-23.6 |", True), 1.2)
    pen.line(arc(0, -27, 3), 1.5, 1, 1)
    for a in np.arange(-34, 35, 9.6):
        pen.line(arc(0, -15, 42.4, start=90 + a - 2.6, end=90 + a + 2.6), 1.1)


def armillary(pen):
    """A sphere of rings around a little globe, on a turned foot."""
    def hoop(rx, ry, y, turn, start, end, wide=2.0):
        a, b = arc(0, y, rx, ry, start, end, turn), arc(0, y, rx - wide * 0.4, ry - wide * 0.9, start, end, turn)
        pen.fill(np.vstack([a, b[::-1]]), 0)
        pen.line(a, 1.2, 1, 1)
        pen.line(b, 1.0, 1, 1)
        return a, b
    foot = path("-9,31 | -8,28 -2.4,26.6 -1.8,24 -3.4,22 -1.6,19 | 1.6,19 3.4,22 1.8,24 2.4,26.6 8,28 9,31 |", True)
    pen.shape(foot, 1.5)
    pen.hatch(path("0.6,19 3.4,22 1.8,24 2.4,26.6 8,28 9,31 | 1,31 |", True), 0, 2)
    tilt = -24
    hoop(17.6, 6.4, 0, tilt, 180, 360, 3)
    hoop(6.2, 17.6, 0, tilt + 12, 90, 270)
    pen.line(moved([(0, -24), (0, 23)], turn=20), 1.4, 1, 1)
    pen.shape(arc(0, 0, 4.4), 1.5)
    with pen.inside(arc(0, 0, 4.4)):
        for r in (1.4, 3.6):
            pen.line(arc(-2, -2, r + 2.6, start=0, end=90), 1.0)
    hoop(6.2, 17.6, 0, tilt + 12, -90, 90)
    a, b = hoop(17.6, 6.4, 0, tilt, 0, 180, 3.6)
    for i in range(3, 72, 6):
        pen.line([a[i], b[i]], 1.2, 1, 1)
    pen.line(arc(0, 0, 19.4), 4.2, 1, 1)
    pen.line(arc(0, 0, 19.4), 1.8, 1, 1, 0)
    for i in range(36):
        pen.line(moved([(0, -18.4), (0, -20.4)], turn=i * 10), 0.9, 1, 1)
    pen.fill(moved(path("0,-30 | 2.6,-23.4 | -2.6,-23.4 |", True), turn=20))
    pen.dot(*moved([(0, 24)], turn=20)[0], 1.6)


# ---- wind, water and words ----------------------------------------------------------------------------------------

def cloud(pen, lobes):
    """Heaped round puffs with one outline, and a curl in each."""
    for x, y, r, _ in lobes:
        pen.dot(x, y, r + 0.8)
    for x, y, r, _ in lobes:
        pen.dot(x, y, r - 0.8, 0)
    for x, y, r, start in lobes:
        t = np.linspace(0, 1, 60)
        a, d = np.radians(start + t * 330), r * (0.98 - 0.72 * t)
        pen.line(np.column_stack([x + d * np.cos(a), y + d * np.sin(a)]), 1.3, 0.3, 0.4)


def wind(pen):
    """The west wind: an old man of cloud who blows to the right."""
    cloud(pen, [(-22, -9, 6, 160), (-30, 0, 6.5, 130), (-25, 10, 6.6, 90), (-14, 15, 6, 70), (-4, 17, 5, 60),
                (-14, -16, 6.6, 190), (-4, -18, 5.6, 220), (-16, -1, 7.5, 150), (-12, 7, 6, 110), (-8, -9, 6, 180), (-17, -8.4, 5, 170)])
    face = path("-5,-15 0,-16.4 4,-14 5.6,-9.4 | 4.8,-7.4 6.6,-4 10.4,-0.6 9.6,1.4 6.6,1.6 | 7,3.4 10,3.6 10.4,5 | 9.8,6.4 "
                "10,7.8 7,8.4 | 7.4,11 6,14 1,15.4 -6,13 -10,6 -10,-6 |", True)
    pen.shape(face, 1.6)
    pen.line(arc(-0.4, 5.6, 5, 4.6, -50, 200), 1.3)
    pen.line(path("-2.4,-5.4 0.8,-7 3.8,-5"), 1.4)
    pen.dot(1.6, -4.7, 0.95)
    pen.fill(path("-4,-8.4 | -1,-12 3,-11 6.6,-8.6 | 3,-8.8 0,-8.8 |", True))
    pen.line(path("7,0.2 5,-1 5,1.2"), 1.0)
    cloud(pen, [(-9, -13.6, 5, 200), (-10.5, -3.4, 5, 150), (-1, -17.4, 4, 240)])
    cloud(pen, [(1.6, 16.6, 4.2, 40), (-6, 14.4, 4.6, 70)])
    for i, (end, bow, far) in enumerate(((-15, 2.6, 38), (-7, 1.6, 46), (0.6, 0.6, 40), (9, -1.4, 47), (17, -2.6, 37))):
        t, y = np.linspace(0, 1, 60), -0.6 + i * 2.4
        near = 13 + abs(i - 2) * 0.8
        stream = np.column_stack([near + (far - near) * t, y + (end - y) * t**1.3 + bow * np.sin(math.pi * t)])
        if i in (0, 4):
            heading = math.degrees(math.atan2(*(stream[-1] - stream[-2])[::-1]))
            stream = np.vstack([stream[:-1], curl(*stream[-1], heading, 21, 0, -400 if i == 0 else 400, 1.4)])
        pen.line(stream, 1.4, 0.3, 0.35)


def tilde(pen, x, y, wide, turn=0):
    wave = [(0, 0), (0.27, -1.8), (0.6, 0.2), (0.82, 0.9), (1, -0.6)]
    pen.line(moved(smooth([(u * wide, v) for u, v in wave]), x, y, turn=turn), 1.45, 0.3, 0.3)


def tildes(pen):
    """A few loose waves in two or three rows."""
    counts = [(2, 1), (3, 2), (2, 3), (1, 2, 1), (2, 3, 1)][rng.integers(5)]
    for row, count in enumerate(counts):
        x = -count * 6 + rng.uniform(-3, 3)
        for _ in range(count):
            wide = rng.uniform(8, 11)
            tilde(pen, x, (row - (len(counts) - 1) / 2) * 5.4, wide)
            x += wide + rng.uniform(1.5, 3)


def lone(pen):
    """One wave, or two."""
    tilde(pen, -8, 0, rng.uniform(9, 12))
    if rng.random() < 0.6:
        tilde(pen, rng.uniform(-3, 5), rng.choice([-5, 5]), rng.uniform(7, 9))


def drift(pen):
    """A long loose band of waves along a gentle curve."""
    bow = rng.choice([-1, 1]) * rng.uniform(0.004, 0.008)
    for row, count in ((-1, 4), (0, rng.integers(3, 5)), (1, rng.integers(1, 3))):
        for i in range(count):
            x = -29 + i * 13 + row * 5 + 5 + rng.uniform(-1.4, 1.4)
            tilde(pen, x, row * 5.6 + bow * (x + 5) ** 2, rng.uniform(8, 11), math.degrees(math.atan(2 * bow * (x + 5))))


def crests(pen):
    """Scallops that hang between sharp points, as on the scales of a fish, with a little shade in each."""
    count = rng.integers(2, 4)
    for row in range(2):
        for i in range(count - row):
            w = 10.5
            x, y = (i - (count - 1) / 2 + row / 2) * w, row * 5 - 2 + rng.uniform(-0.3, 0.3)
            pen.line(smooth([(x - w / 2, y - 1.6), (x - w * 0.25, y + 1), (x + w * 0.12, y + 1.7), (x + w * 0.38, y + 0.4),
                             (x + w / 2, y - 1.4)]), 1.5, 0.35, 0.35)
            pen.line(smooth([(x - w * 0.14, y - 1.3), (x + w * 0.04, y - 0.8), (x + w * 0.24, y - 1.5)]), 1.0)


def words(pen, text, high, spread, bow, y=0):
    """Letters along a gentle arch. high is the size of the type, spread the extra space, bow the rise in metres."""
    font = ImageFont.truetype(FONT, round(high * S))
    pace = [font.getlength(c) / S + spread for c in text]
    total = sum(pace) - spread
    x = -total / 2
    radius = (total / 2) ** 2 / (2 * bow) if bow else 1e9
    for letter, step in zip(text, pace):
        middle = x + (step - spread) / 2
        tile = Image.new("L", (round(high * S * 2),) * 2)
        ImageDraw.Draw(tile).text((tile.width / 2, tile.height / 2), letter, 255, font, "ms", stroke_width=2)
        tile = tile.rotate(-math.degrees(middle / radius), Image.Resampling.BICUBIC)
        px, py = pen.pixels([(middle, y + middle**2 / (2 * radius) - bow / 2)])[0]
        pen.sheet.paste(255, (round(px - tile.width / 2), round(py - tile.height / 2)), tile)
        x += step


def flourish(pen, x, y, flip=1, size=1.0):
    """A pen swash beside or below the lettering."""
    swash = np.vstack([path("0,0 7,-2.4 15,1.6 22,0"), curl(22, 0, -18, 17, -60, -300, 1.5)])
    pen.line(moved(swash * (flip, 1), x, y, size), 1.5, 0.3, 0.4)
    pen.fill(moved(path("0,-1.6 | 2,0 | 0,1.6 | -2,0 |", True), x - 4 * flip, y, size))


def uncharted(pen):
    words(pen, "UNCHARTED WATERS", 15.5, 3.4, 8)
    flourish(pen, 4, 15)
    flourish(pen, -4, 15, -1)


def counsel(pen):
    words(pen, "here the sea keeps", 12, 1.3, 4, -8)
    words(pen, "its own counsel", 12, 1.3, 4, 9)
    flourish(pen, 4, 21, 1, 0.8)
    flourish(pen, -4, 21, -1, 0.8)


def incognitum(pen):
    words(pen, "MARE INCOGNITUM", 14, 3.6, -9)


# ---- the chart ----------------------------------------------------------------------------------------------------

# Sketch, centre in world metres, sheet size, scale, turn in degrees to the right, mirrored.
PLACES = [
    # The middle of the battlefield, which goes from 0 to 640 and from 0 to 576.
    (great_rose, 250, 150, 70, 94, 1, 0, False),
    (wind, 34, 44, 108, 60, 1, 0, False),
    (ship, 160, 44, 80, 80, 1.2, 0, False),
    (whale, 388, 36, 104, 74, 0.92, 0, False),
    (serpent, 120, 156, 154, 84, 0.88, 0, False),
    (kraken, 402, 150, 142, 100, 0.88, 0, False),
    (uncharted, 236, 262, 240, 56, 1, 0, False),
    (shoal, 40, 256, 74, 64, 1.25, 0, False),
    (anchor, 410, 292, 76, 62, 1.1, 12, False),
    (spyglass, 218, 346, 72, 24, 1.2, -24, False),
    # North of it.
    (armillary, -238, -205, 50, 76, 1.15, 0, False),
    (albatross, -92, -236, 70, 88, 1.1, 28, False),
    (incognitum, 112, -205, 230, 44, 1, 0, False),
    (turtle, 292, -238, 66, 62, 1, 35, False),
    (dividers, 448, -200, 66, 70, 0.9, 0, False),
    (wind, 640, -222, 108, 60, 1.05, 0, True),
    (narwhal, -205, -62, 104, 58, 1, 0, False),
    (squid, -48, -108, 100, 100, 0.95, -25, False),
    (caravel, 108, -84, 70, 80, 1, 0, False),
    (dolphins, 268, -104, 100, 84, 1, 0, False),
    (sextant, 494, -72, 66, 70, 1, 0, False),
    (seahorse, 700, -84, 56, 76, 1.05, 0, False),
    # West and east.
    (small_rose, -130, 340, 60, 64, 1, 0, False),
    (sun_rose, 610, 40, 60, 62, 1, 0, False),
    (shoal, -238, 78, 74, 64, 1.1, 0, True),
    (nautilus, -92, 66, 44, 44, 1.2, -10, False),
    (whale, -190, 212, 104, 74, 0.92, 0, True),
    (nautilus, 540, 190, 44, 44, 1.45, 12, True),
    (ship, 676, 188, 80, 80, 1.15, 0, True),
    (dolphins, 558, 326, 100, 84, 0.9, 0, True),
    # Further out.
    (narwhal, 852, -170, 104, 58, 1.1, 0, True),
    (nautilus, 868, 24, 44, 44, 1.3, 20, False),
    (serpent, 852, 292, 154, 84, 0.9, 0, True),
    (ship, 846, 520, 80, 80, 1.2, 0, False),
    (whale, 836, 716, 104, 74, 1, 0, True),
    (dolphins, 640, 782, 100, 84, 1, 0, False),
    (turtle, 424, 792, 66, 62, 1.2, -30, False),
    (caravel, 180, 790, 70, 80, 1.15, 0, False),
    (squid, -170, 790, 100, 100, 0.9, 20, True),
    # South of it.
    (kraken, -218, 466, 142, 100, 0.88, 0, True),
    (seahorse, -56, 498, 56, 76, 1.15, 0, True),
    (counsel, 98, 462, 150, 60, 1, 0, False),
    (serpent, 282, 492, 154, 84, 0.88, 0, True),
    (caravel, 452, 446, 70, 80, 1.2, 0, True),
    (anchor, 588, 478, 76, 62, 1, -14, True),
    (armillary, 700, 392, 50, 76, 1, 0, True),
    (spyglass, -234, 622, 72, 24, 1.2, 18, True),
    (dividers, -102, 636, 66, 70, 1, 0, False),
    (albatross, 58, 606, 70, 88, 1, -28, True),
    (sextant, 206, 634, 66, 70, 1.05, 0, True),
    (squid, 374, 610, 100, 100, 0.85, 28, False),
    (turtle, 514, 628, 66, 62, 1.1, -40, False),
    (narwhal, 668, 588, 104, 58, 0.95, 0, True),
]
EMPTY = 41  # metres; a group of waves goes wherever the nearest ink is farther away than this


def clean(sheet):
    """Closes slits too narrow to print and removes specks of paper and of ink, as a careful engraver would."""
    solid = gaussian_filter(np.asarray(sheet, float), 1.2) > 127
    solid = distance_transform_edt(np.pad(distance_transform_edt(~solid) <= 2.6, 4, mode="edge"))[4:-4, 4:-4] > 2.6
    for ink, least in ((False, 1.2), (True, 0.8)):  # square metres
        parts, count = label(solid == ink)
        small = np.bincount(parts.ravel(), minlength=count + 1) < least * S * S
        small[0] = False
        solid[small[parts]] = not ink
    return Image.fromarray(solid.astype(np.uint8) * 255)


def sketch(draw, wide, high, scale=1.0, turn=0, mirror=False, seed=0):
    """A finished sketch as a picture, white ink on black. The same seed gives the same strokes."""
    global rng
    rng = np.random.default_rng(seed)
    pen = Pen(wide, high, scale)
    draw(pen)
    edge = np.concatenate([np.ravel(np.asarray(pen.sheet)[side]) for side in (0, -1, np.s_[:, 0], np.s_[:, -1])])
    assert not edge.any(), f"{draw.__name__} does not fit on its sheet"
    sheet = ImageOps.mirror(pen.sheet) if mirror else pen.sheet
    return clean(sheet.rotate(-turn, Image.Resampling.BICUBIC, expand=True) if turn else sheet)


def draw_chart():
    """All the ink as one large picture, FINER times the size of the result."""
    ink = np.zeros((HIGH * S, WIDE * S), np.uint8)

    def place(sheet, x, z):
        left, top = round((x - WEST) * S - sheet.width / 2), round((z - NORTH) * S - sheet.height / 2)
        part = ink[top:top + sheet.height, left:left + sheet.width]
        np.maximum(part, np.asarray(sheet), out=part)

    for i, (draw, x, z, *how) in enumerate(PLACES):
        place(sketch(draw, *how, seed=i), x, z)
    dice, cell = np.random.default_rng(7), 4  # metres
    for i in range(1000):
        taken = ink.reshape(HIGH // cell, cell * S, WIDE // cell, cell * S).max((1, 3)) > 0
        far = distance_transform_edt(np.pad(~taken, 1))[1:-1, 1:-1] * cell
        spots = np.argwhere(far > EMPTY)
        if not len(spots):
            return ink
        z, x = (dice.choice(spots) + 0.5) * cell + (NORTH, WEST)
        waves = dice.choice([lone, tildes, crests, drift], p=[0.33, 0.28, 0.27, 0.12])
        place(sketch(waves, 72, 40, dice.uniform(0.85, 1.1), seed=1000 + i), x, z)


def field(ink):
    """Turns ink into the distance to its edge, strip by strip to save memory."""
    border, strip = REACH * FINER, 1216
    rows = []
    for top in range(0, len(ink), strip):
        first = max(top - border, 0)
        solid = np.pad(ink[first:top + strip + border] > 127, 1)
        away = distance_transform_edt(solid) - distance_transform_edt(~solid)
        away = (away - np.sign(away) / 2)[1:-1, 1:-1][top - first:][:strip] / FINER
        rows.append(away.reshape(len(away) // FINER, FINER, -1, FINER).mean((1, 3)))
    return np.round(128 + 127 * np.clip(np.vstack(rows) / REACH, -1, 1)).astype(np.uint8)


if __name__ == "__main__":
    picture = Image.fromarray(field(draw_chart())).convert("RGB")
    picture.save(OUT, lossless=True, quality=100, method=6)
    print(f"{OUT}: {picture.width} x {picture.height}, {OUT.stat().st_size / 1e6:.2f} MB")
