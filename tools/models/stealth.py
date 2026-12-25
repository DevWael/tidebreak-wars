"""The aircraft that no radar sees: the Nightjar of NATO, and the Ghost of the United States with its two escorts."""
import numpy as np
from PIL import Image, ImageDraw

from make_models import unit
from shapes import Fine


class Skin:
    """
    A flat aircraft in one piece, sharp along all its edges. front(x) and back(x) are the places of its edges along z, top(x, z)
    and low(x, z) its height. All pieces of it lie on the same surface, so they fit together, and its shine runs on across the joints.
    """

    def __init__(self, m, front, back, top, low):
        self.m, self.front, self.back, self.height = m, front, back, (low, top)

    def at(self, x, s, up):
        """A place on the skin. s: 0 at the front edge, 1 at the back edge."""
        z = self.front(x) + (self.back(x) - self.front(x)) * s
        return np.array([x, self.height[up](x, z), z])

    def normal(self, x, s, up):
        d = 0.04
        x, s = np.clip(x, d, None), np.clip(s, d, 1 - d)
        way = np.cross(self.at(x, s - d, up) - self.at(x, s + d, up), self.at(x + d, s, up) - self.at(x - d, s, up))
        return unit(way) if up else -unit(way)

    def piece(self, xs, shares, material, up=1, far=None):
        """A part of the skin for x > 0. xs: from the middle outwards, shares: from the front (0) to the back (1). far: which of both are left in the last level."""
        far = far or (range(len(xs)), range(len(shares)))
        finer = lambda values, step: np.interp(np.arange((len(values) - 1) * step + 1) / step, np.arange(len(values)), values)
        rows = {1: (finer(xs, 2), finer(shares, 2)), 0: (finer(xs, 4), finer(shares, 3)), 2: (xs, shares), 3: ([xs[n] for n in far[0]], [shares[n] for n in far[1]])}
        # The shade is measured on level 1, so that one is made first.
        for level, (along, across) in rows.items():
            across = across[::-1] if up else across
            with self.m.only(level), self.m.same(f"skin {xs} {shares} {up}"):
                self.m.sheet([[self.at(x, s, up) for s in across] for x in along], material, normals=[[self.normal(x, s, up) for s in across] for x in along],
                             coarse=(range(len(along)), range(len(across))))


def bump(x, z, middle, wide, front, back, high):
    """A raised part with straight sides and a flat top: middle and wide along x, from front to back along z."""
    across = np.clip(1.6 * (1 - abs(x - middle) / wide), 0, 1)
    along = np.clip(min((front - z) / 1.3, (z - back) / 2.2), 0, 1)
    return high * across * along


def fin(m, foot, tip, thick, material):
    """A sharp fin. foot and tip: its front and back point."""
    (a, b), (c, d) = np.asarray(foot, float), np.asarray(tip, float)
    out = unit(np.cross(c - a, b - a)) * thick
    waist = lambda front, back, k: (front + (back - front) * 0.4) + out * k
    for side in (1, -1):
        rows = [[b, waist(a, b, side), a], [d, waist(c, d, side * 0.4), c]]
        m.sheet(rows if side > 0 else [row[::-1] for row in rows], material, crease=5, coarse=([0, 1], [0, 1, 2]))


def canopy(m, front, back, wide, low, high):
    """Dark panes in a thin frame: a nose, two sides and a roof, all flat. low and high: the heights at its foot and roof."""
    length = front - back
    foot = [(0.0, front), (wide * 0.72, front - length * 0.34), (wide, front - length * 0.62), (wide * 0.55, back)]
    roof = [(0.0, front - length * 0.44), (wide * 0.32, front - length * 0.48), (wide * 0.44, front - length * 0.64), (wide * 0.30, back + length * 0.14)]
    base = lambda n: np.array([foot[n][0], low, foot[n][1]])
    top = lambda n, x=1: np.array([roof[n][0] * x, high - 0.10 * (n == 3), roof[n][1]])
    for side in m.both("canopy"):
        for n in range(3):
            pane = [base(n + 1), base(n), top(n), top(n + 1)]
            pane = pane[::-1] if np.cross(pane[1] - pane[0], pane[2] - pane[0])[1] < 0 else pane
            m.face(pane, "glass")
    m.face([top(0), top(1), top(2), top(3), top(3, -1), top(2, -1), top(1, -1)], "glass")
    m.face([base(3), top(3), top(3, -1), base(3) * [-1, 1, 1]][::-1], "shadow")


def engine(m, skin, x, wide, front, back, high, material):
    """An intake with a sharp lip, a long hump behind it, and a flat exhaust on the back of the wing that glows inside."""
    ground = lambda px, z: skin.height[1](px, z)
    def row(z, w, h, sink=0.05):
        floor = min(ground(x - w, z), ground(x + w, z)) - sink
        roof = max(ground(x, z), floor) + h
        return [(x + w, floor, z), (x + w * 0.62, roof, z), (x - w * 0.62, roof, z), (x - w, floor, z)]
    middle = (front + back) / 2
    rows = [row(back, wide * 0.92, high * 0.42), row(back + (middle - back) * 0.5, wide * 0.98, high * 0.72), row(middle, wide, high * 0.95), row(front - 0.55, wide, high), row(front, wide * 0.98, high * 0.86)]
    # The lip is swept: its roof reaches further forward than its floor.
    rows[-1] = [rows[-1][0], tuple(np.add(rows[-1][1], (0, 0, 0.40))), tuple(np.add(rows[-1][2], (0, 0, 0.40))), rows[-1][3]]
    m.sheet(rows, material, crease=12, coarse=([0, 2, 3, 4], range(4)))
    a, b, c, d = np.array(rows[-1])
    e, f, g, h = [p + [0, 0, -0.9] for p in (a, b, c, d)]
    e, f, g, h = [p * 0.75 + np.mean([a, b, c, d], 0) * [0.25, 0.25, 0] + [0, 0, 0.25 * p[2]] for p in (e, f, g, h)]
    with m.only(0, 2):
        for pane in ([b, f, e, a], [c, g, f, b], [d, h, g, c], [a, e, h, d]):
            m.face(pane, "shadow")
    m.face([f, g, h, e], "black")
    with m.only(3):
        m.face([a, b, c, d], "black")
    # The exhaust: a trench with dark walls behind the hump.
    a, b, c, d = np.array(rows[0])
    m.face([d, c, b, a], "black")
    with m.only(0, 2):
        glow = lambda px, py: [x + (px * 0.55) * wide, a[1] + 0.05 + py * (b[1] - a[1] - 0.05) * 0.72, back - 0.012]
        m.face([glow(1, 0), glow(-1, 0), glow(-0.8, 1), glow(0.8, 1)], "hot")
    # Hot gas runs over bare metal down to the edge of the wing.
    path = [[(px, back + (skin.back(px) + 0.10 - back) * t) for px in np.linspace(x + wide * 0.85, x - wide * 0.85, 5)] for t in np.linspace(1, 0, 5)]
    m.sheet([[(px, ground(px, z) + 0.02, z) for px, z in row] for row in path], "steel", crease=60, coarse=([0, 2, 4], [0, 2, 4]))


def panel_lines(m, doors, seams, up=1, reach=9.0):
    """Paints thin dark lines on both sides, seen from above or from below: doors with saw teeth, and the joints of the panels."""
    size = 2400
    picture = Image.new("L", (size, size))
    for points, wide in [(d, 0.055) for d in doors] + [(s, 0.032) for s in seams]:
        for side in (-1, 1):
            place = [((side * x / reach + 1) / 2 * size, (1 - z * up / reach) / 2 * size) for x, z in points]
            ImageDraw.Draw(picture).line(place, 255, round(wide / reach / 2 * size), "curve")
    m.write(np.asarray(picture, float) / 255, [0, 0, 0], [0, up, 0], [0, 0, up], 2 * reach, depth=0.9, strong=0.75)


def nightjar():
    """NATO's bomber: a cranked arrow. A long sharp middle with a steep edge, thinner wings with less sweep, and two tails that lean inwards. 17 m across."""
    m = Fine(1024, 31)
    tip = 8.55
    front = lambda x: float(np.interp(x, [0, 3.1, tip], [5.35, 0.35, -2.55]))
    back = lambda x: float(np.interp(x, [0, 1.5, 3.1, tip], [-3.05, -3.95, -2.35, -3.35]))
    def thick(x, z, most):
        f, b = front(x), back(x)
        s = np.clip((f - z) / (f - b), 0, 1)
        return most * np.interp(x, [0, 3.1, tip], [1, 0.42, 0.10]) * min(1, s / 0.38, (1 - s) / 0.55)
    top = lambda x, z: thick(x, z, 0.50) + bump(x, z, 0, 1.25, 4.6, -3.4, 0.42)
    low = lambda x, z: -thick(x, z, 0.38) - bump(x, z, 0, 1.6, 3.4, -3.2, 0.12)
    skin = Skin(m, front, back, top, low)
    inner, outer = [0, 0.42, 0.85, 1.30, 1.9, 2.5, 3.1], [3.1, 4.2, 5.3, 6.4]
    chord = [0.09, 0.2, 0.32, 0.44, 0.58, 0.72, 0.84, 0.93]
    every = ([0, 1, 3, 6], [0, 2, 3, 5, 7])
    for side in m.both("wing"):
        skin.piece(inner, chord, "enamel", far=every)
        skin.piece(inner, [0, 0.09], "shadow", far=([0, 1, 3, 6], [0, 1]))
        skin.piece(inner, [0.93, 1], "shadow", far=([0, 1, 3, 4, 6], [0, 1]))
        skin.piece(outer, [0.13, 0.38, 0.62, 0.86], "enamel", far=([0, 3], range(4)))
        skin.piece([6.4, 7.8], [0.13, 0.38, 0.62, 0.86], "team")
        skin.piece([7.8, tip], [0.13, 0.38, 0.62, 0.86], "enamel")
        for a, b in ((0, 0.13), (0.86, 1)):
            skin.piece([3.1, 6.4, tip], [a, b], "shadow", far=([0, 2], [0, 1]))
        skin.piece([0, 0.85, 1.6, 3.1, tip], [0, 0.38, 0.62, 1], "shadow", 0)
        engine(m, skin, 1.72, 0.50, 1.45, -2.1, 0.34, "enamel")
        # The tails lean inwards over the exhausts and hide them.
        fin(m, [(2.72, top(2.72, -1.2) - 0.05, -0.75), (2.72, top(2.72, -2.2) - 0.05, -2.45)], [(1.82, 1.62, -2.35), (1.82, 1.62, -3.15)], 0.07, "team")
        with m.only(0, 1):
            m.disc([tip - 0.12, 0.05, -2.80], [0.5, 0.8, 0], 0.05, "white_lamp", 6)
    canopy(m, 4.05, 1.25, 0.56, top(0.40, 2.9) - 0.12, top(0, 2.4) + 0.27)
    panel_lines(m, [[(0.0, 0.75), (0.28, 0.55), (0.56, 0.75), (0.84, 0.55), (0.84, -2.0), (0.56, -2.2), (0.28, -2.0), (0.0, -2.2)]],
                [[(1.1, 2.9), (1.1, 0.8)], [(2.35, 0.9), (3.1, -0.3), (3.1, -2.2)], [(4.75, -0.9), (4.75, -2.5)], [(3.3, -1.9), (4.75, -2.0), (6.35, -2.4)]])
    panel_lines(m, [[(0.0, 1.4), (0.4, 1.1), (0.8, 1.4), (0.8, -1.8), (0.4, -2.1), (0.0, -1.8)]], [], 0)
    return m


def ghost():
    """The bomber of the United States: one broad wing without tails, its back edge a deep saw, and two small drones that fly beside it. 17 m across, 24 m with them."""
    m = Fine(1024, 33)
    tip = 8.6
    front = lambda x: float(np.interp(x, [0, tip], [4.9, -1.35]))
    back = lambda x: float(np.interp(x, [0, 1.75, 3.7, 5.5, tip], [-5.0, -2.35, -4.7, -2.15, -2.9]))
    def thick(x, z, most):
        f, b = front(x), back(x)
        s = np.clip((f - z) / (f - b), 0, 1)
        return most * np.interp(x, [0, 3.7, tip], [1, 0.62, 0.12]) * min(1, s / 0.32, (1 - s) / 0.60)
    top = lambda x, z: thick(x, z, 0.52) + bump(x, z, 0, 1.55, 4.2, -4.6, 0.50)
    low = lambda x, z: -thick(x, z, 0.40) - bump(x, z, 0, 1.9, 3.0, -3.6, 0.14)
    skin = Skin(m, front, back, top, low)
    xs = [0, 0.5, 1.0, 1.4, 1.75, 2.3, 3.0, 3.7, 4.6, 5.5]
    few = [0, 2, 4, 7, 9]
    chord = [0.07, 0.19, 0.32, 0.46, 0.60, 0.74, 0.86, 0.92]
    for side in m.both("wing"):
        skin.piece(xs, chord, "pale", far=(few, [0, 2, 4, 5, 7]))
        skin.piece(xs, [0, 0.07], "shadow", far=(few, [0, 1]))
        skin.piece(xs, [0.92, 1], "shadow", far=(few, [0, 1]))
        skin.piece([5.5, 6.5], [0.12, 0.32, 0.60, 0.86], "pale")
        skin.piece([6.5, 7.9], [0.12, 0.32, 0.60, 0.86], "team")
        skin.piece([7.9, tip], [0.12, 0.32, 0.60, 0.86], "pale")
        for a, b in ((0, 0.12), (0.86, 1)):
            skin.piece([5.5, 7.0, tip], [a, b], "shadow", far=([0, 2], [0, 1]))
        skin.piece([0, 1.0, 1.75, 3.7, 5.5, tip], [0, 0.32, 0.60, 1], "shadow", 0)
        engine(m, skin, 2.35, 0.72, 1.75, -1.55, 0.36, "pale")
        with m.only(0, 1):
            m.disc([tip - 0.12, 0.05, -1.95], [0.5, 0.8, 0], 0.05, "white_lamp", 6)
    canopy(m, 3.85, 1.15, 0.72, top(0.50, 2.7) - 0.12, top(0, 2.2) + 0.27)
    # A stripe of the side along the spine.
    m.sheet([[[x, top(abs(x), z) + 0.02, z] for x in (w, 0, -w)] for z, w in ((-3.6, 0.10), (-2.9, 0.22), (-2.2, 0.34), (-1.4, 0.34), (-0.6, 0.34), (0.0, 0.24), (0.7, 0.10))], "team", coarse=(range(7), range(3)))
    panel_lines(m, [[(0.55, 0.6), (0.80, 0.4), (1.05, 0.6), (1.30, 0.4), (1.30, -2.2), (1.05, -2.4), (0.80, -2.2), (0.55, -2.4), (0.55, 0.6)]],
                [[(1.5, 3.2), (1.5, 2.0)], [(3.4, 1.9), (3.4, -3.6)], [(4.5, 1.1), (4.5, -3.0)], [(5.5, 0.4), (5.5, -1.7)], [(3.4, -0.6), (4.5, -0.9), (5.5, -0.9)]])
    panel_lines(m, [[(0.0, 1.6), (0.5, 1.3), (1.0, 1.6), (1.0, -2.4), (0.5, -2.7), (0.0, -2.4)]], [], 0)
    # The escorts: little arrows with two tails, and a dark eye on the back.
    away = 10.3
    for side in m.both("escort"):
        for flip in (1, -1):
            p = lambda x, y, z: [away + flip * x, y, z]
            nose, shoulder, wing, end, notch, spine, belly = p(0, 0.02, -1.35), p(0.34, 0.06, -3.10), p(1.72, 0.03, -5.15), p(1.72, 0.03, -5.62), p(0.42, 0.05, -5.35), p(0, 0.36, -3.30), p(0, -0.26, -3.60)
            tail, mark, cut = p(0, 0.26, -5.95), p(1.05, 0.09, -4.55), p(1.05, 0.09, -5.45)
            turned = lambda *points: list(points)[::flip]
            m.face(turned(nose, shoulder, spine), "pale")
            m.face(turned(spine, shoulder, notch, tail), "pale")
            m.face(turned(shoulder, p(1.03, 0.045, -4.12), cut, notch), "pale")
            m.face(turned(p(1.03, 0.045, -4.12), wing, end, cut), "team")
            m.face(turned(nose, belly, shoulder), "shadow")
            m.face(turned(shoulder, belly, notch), "shadow")
            m.face(turned(notch, belly, tail), "black")
            m.face(turned(shoulder, notch, end, wing), "shadow")
        for lean in (0.36, -0.36):
            fin(m, [(away + lean, 0.12, -4.75), (away + lean, 0.12, -5.60)], [(away + lean * 2.1, 0.86, -5.55), (away + lean * 2.1, 0.86, -5.95)], 0.03, "team")
        with m.only(0, 2):
            eye = [(away + 0.12, 0.215, -2.62), (away, 0.17, -2.10), (away - 0.12, 0.215, -2.62), (away, 0.335, -2.95)]
            m.face(eye[::-1], "glass")
    return m


MODELS = {"nightjar": (nightjar, "units"), "ghost": (ghost, "units")}
