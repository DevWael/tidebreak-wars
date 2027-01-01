"""Words for houses and small things of the land, and their paint. Many things stand side by side in one Forge, each in a square of its own of
CELL m, so that they are baked together and wear one pair of pictures: game/LandShapes.cs cuts them apart again. Used by models/land_*.py."""
from contextlib import contextmanager

import numpy as np

import paints
from kit import Forge
from make_models import lattice, lines, noise, smooth, turn

CELL, ROW = 24.0, 4


class Land(Forge):
    """A Forge with squares. m.next(name) begins the next thing; m.at_(x, z, angle) moves inside of it."""

    def __init__(self, size, seed):
        super().__init__(size, seed)
        self.kept, self.names, self.spot, self.cell, self.row = (1, 2, 3), [], (0, 0), CELL, ROW

    def next(self, name):
        n = len(self.names)
        self.names.append(name)
        self.spot = ((n % self.row - (self.row - 1) / 2) * self.cell, (n // self.row - (self.row - 1) / 2) * self.cell)
        self.at_(0, 0)

    def at_(self, x=0.0, z=0.0, angle=0.0, y=0.0, tilt=0.0):
        self.place(self.spot[0] + x, y, self.spot[1] + z, angle, tilt)
        return self

    @contextmanager
    def moved(self, x=0.0, z=0.0, angle=0.0, y=0.0):
        """Inside of what is placed now."""
        at, way = self.at.copy(), self.way.copy()
        self.at, self.way = at + way @ np.array([x, y, z], float), way @ turn(angle)
        yield self
        self.at, self.way = at, way

    def note(self, what, place, angle=0.0, *more):
        """Remembers where a door or a flue of the thing is, in its own square: tools/blender/doors.py writes it down for the game."""
        x, y, z = self.way @ np.asarray(place, float) + self.at
        ahead = self.way @ np.array([np.sin(angle), 0, np.cos(angle)])
        self.__dict__.setdefault("noted", []).append((self.names[-1], what, x - self.spot[0], y, z - self.spot[1], np.arctan2(ahead[0], ahead[2]), *more))


# ---- Paint: s.a and s.b are m across and up a piece ----

def _run(s, much=0.2):
    wall = 1 - np.abs(s.N[1])
    return 1 - much * smooth(0.50, 0.80, noise(s.P * [1, 0.10, 1], 0.5, 9)) * wall


def _foot(s, colour, tone=(0.36, 0.33, 0.24), much=0.6, high=1.2):
    wall = 1 - np.abs(s.N[1])
    k = smooth(high, 0.0, s.P[..., 1] + 0.7 * (noise(s.P, 0.6, 19) - 0.5)) * wall * much
    return colour * (1 - k[..., None]) + np.array(tone) * k[..., None]


def lime(base, stone=0.0):
    """Rough plaster; stone: here and there the wall under it shows."""
    def paint(s):
        colour = np.broadcast_to(np.array(base, float), s.P.shape).copy()
        colour *= (0.93 + 0.14 * noise(s.P, 1.3, 3) + 0.05 * (noise(s.P, 0.12, 4) - 0.5))[..., None] * _run(s, 0.18)[..., None]
        if stone:
            bare = smooth(0.66, 0.70, noise(s.P, 1.1, 8)) * stone
            colour = colour * (1 - bare[..., None]) + np.asarray(rubble((0.50, 0.46, 0.40))(s)[0]) * bare[..., None]
        return _foot(s, colour), 0.92, 0, 0, 0.012 * noise(s.P, 0.25, 7)
    return paint


def rubble(base, size=(0.62, 0.34), moss=0.25):
    """A wall of field stones in rows, no two alike."""
    def paint(s):
        row = np.floor(s.b / size[1] + 0.15 * np.sin(s.a * 1.7))
        shift = lattice(np.stack([row, row * 0, row * 0], -1), 5) * 3
        x = s.a / size[0] + shift + 0.22 * np.sin(row * 7.1 + s.a * 2.1)
        luck = lattice(np.stack([np.floor(x), row, row * 0 + 3], -1), 6)
        fx, fy = np.abs((x % 1) - 0.5) * 2, np.abs(((s.b / size[1] + 0.15 * np.sin(s.a * 1.7)) % 1) - 0.5) * 2
        joint = np.maximum(smooth(0.86, 0.98, fx), smooth(0.78, 0.96, fy))
        colour = np.array(base) * (0.74 + 0.52 * luck)[..., None] * (1 + 0.10 * (luck[..., None] - 0.5) * np.array([2.0, 0.4, -1.6]))
        colour = colour * (0.90 + 0.2 * noise(s.P, 0.3, 11))[..., None] * (1 - 0.42 * joint)[..., None] * _run(s, 0.22)[..., None]
        green = smooth(0.58, 0.78, noise(s.P, 1.2, 21)) * moss
        colour = colour * (1 - green[..., None]) + np.array([0.33, 0.36, 0.20]) * green[..., None]
        return _foot(s, colour, much=0.45), 0.95, 0, 0, 0.03 * (1 - joint) * (0.6 + 0.4 * luck)
    return paint


def slates(base, size=(0.36, 0.30), lichen=0.35, warm=0.0):
    """Rows of slates or shingles that lie over each other, some newer than the others."""
    def paint(s):
        row = np.floor(s.b / size[1])
        x = s.a / size[0] + 0.5 * (row % 2) + 0.15 * lattice(np.stack([row, row * 0, row * 0], -1), 4)
        luck = lattice(np.stack([np.floor(x), row, row * 0], -1), 9)
        up = (s.b / size[1]) % 1
        gap = np.maximum(smooth(0.90, 0.99, np.abs((x % 1) - 0.5) * 2), smooth(0.14, 0.02, up))
        colour = np.array(base) * (0.80 + 0.40 * luck)[..., None] * (1 + warm * (luck[..., None] - 0.5) * np.array([1.0, 0.1, -0.8]))
        colour *= ((0.88 + 0.26 * noise(s.P, 1.6, 12)) * (1 - 0.40 * gap) * (0.94 + 0.10 * up))[..., None]
        grown = smooth(0.58, 0.74, noise(s.P, 0.8, 23)) * lichen
        colour = colour * (1 - grown[..., None]) + np.array([0.56, 0.52, 0.30]) * grown[..., None]
        return colour, 0.70 + 0.2 * luck, 0, 0, -0.018 * up - 0.02 * gap
    return paint


def pantiles(base, step=0.30):
    """Round tiles in columns."""
    def paint(s):
        wave = 0.5 + 0.5 * np.cos(2 * np.pi * s.a / step)
        row = np.floor(s.b / 0.42)
        up = (s.b / 0.42) % 1
        luck = lattice(np.stack([np.floor(s.a / step + 0.5), row, row * 0], -1), 9)
        colour = np.array(base) * (0.76 + 0.44 * luck)[..., None] * (0.62 + 0.5 * wave)[..., None] * (1 - 0.35 * smooth(0.16, 0.02, up))[..., None]
        old = smooth(0.52, 0.74, noise(s.P, 1.4, 23)) * 0.45
        colour = colour * (1 - old[..., None]) + np.array([0.40, 0.35, 0.27]) * old[..., None]
        return colour, 0.85, 0, 0, 0.05 * wave - 0.02 * up
    return paint


def thatch(base=(0.60, 0.52, 0.36), green=0.35):
    def paint(s):
        straw = noise(s.P * [3, 0.5, 3], 0.22, 31)
        layer = (s.b / 0.85 + 0.12 * np.sin(s.a * 1.9)) % 1
        colour = np.array(base) * (0.66 + 0.55 * straw)[..., None] * (1 - 0.32 * smooth(0.16, 0.0, layer))[..., None] * (0.86 + 0.28 * noise(s.P, 1.5, 12))[..., None]
        moss = smooth(0.52, 0.72, noise(s.P, 1.1, 24)) * green
        colour = colour * (1 - moss[..., None]) + np.array([0.36, 0.38, 0.18]) * moss[..., None]
        return colour, 0.98, 0, 0, 0.05 * straw
    return paint


def boards(base, step=0.24, up=True, worn=0.35):
    """Painted or tarred boards; where paint has gone there is grey wood."""
    def paint(s):
        x = s.a if up else s.b
        n = np.floor(x / step)
        luck = lattice(np.stack([n, n * 0, n * 0 + 2], -1), 8)
        gap = smooth(0.84, 0.97, np.abs((x / step) % 1 - 0.5) * 2)
        grain = noise(s.P * ([6, 0.6, 6] if up else [0.6, 6, 0.6]), 0.4, 35)
        colour = np.array(base) * (0.82 + 0.30 * luck)[..., None] * (0.90 + 0.2 * grain)[..., None]
        bare = smooth(0.52, 0.70, noise(s.P * ([2, 0.5, 2] if up else [0.5, 2, 0.5]), 0.6, 37)) * worn
        colour = colour * (1 - bare[..., None]) + np.array([0.52, 0.49, 0.43]) * (0.7 + 0.5 * grain)[..., None] * bare[..., None]
        return _foot(s, colour * (1 - 0.55 * gap)[..., None] * _run(s, 0.15)[..., None], much=0.4), 0.88, 0, 0, -0.02 * gap
    return paint


def iron(base, step=0.32, rusty=0.5):
    """Corrugated sheets."""
    def paint(s):
        wave = 0.5 + 0.5 * np.cos(2 * np.pi * s.a / step)
        sheet = lattice(np.stack([np.floor(s.a / 1.6), np.floor(s.b / 2.6), s.a * 0], -1), 4)
        colour = np.array(base) * (0.80 + 0.30 * sheet)[..., None] * (0.72 + 0.36 * wave)[..., None]
        rust = np.clip(smooth(0.46, 0.68, noise(s.P * [1, 0.5, 1], 0.9, 27)) + 0.4 * smooth(0.95, 1.0, np.abs((s.b / 2.6) % 1 - 0.5) * 2), 0, 1) * rusty
        colour = colour * (1 - rust[..., None]) + np.array([0.42, 0.23, 0.13]) * (0.7 + 0.6 * noise(s.P, 0.2, 28))[..., None] * rust[..., None]
        return colour, 0.65 + 0.25 * rust, 0.25 * (1 - rust), 0, 0.03 * wave
    return paint


def pane(frame, cross=(2, 2)):
    """A window with its frame and bars in one piece: grey glass that the lamps at night find."""
    def paint(s):
        a, b = s.a / max(s.wide, 0.1) + 0.5, s.b / max(s.high, 0.1)
        bar = np.zeros(a.shape)
        for x, n, wide in ((a, cross[0], s.wide), (b, cross[1], s.high)):
            for k in range(1, n):
                bar = np.maximum(bar, smooth(0.045, 0.025, np.abs(x - k / n) * wide))
        bar = np.maximum(bar, smooth(0.10, 0.07, s.edge))
        sky = 0.10 + 0.09 * smooth(0.2, 0.9, b + 0.2 * a)
        glass = sky[..., None] * np.array([0.80, 0.95, 1.05])
        return glass * (1 - bar[..., None]) + np.array(frame) * bar[..., None], 0.3 + 0.5 * bar, 0, 0, 0.02 * bar
    return paint


def even(base, rough=0.85, spot=0.25, grain=0.3):
    def paint(s):
        return np.array(base) * (1 - spot / 2 + spot * noise(s.P, grain, 13))[..., None], rough, 0, 0, 0
    return paint


def stripes(one, two, step=0.42):
    def paint(s):
        k = smooth(0.45, 0.55, np.abs((s.a / step) % 1 - 0.5) * 2)[..., None]
        return (np.array(one) * (1 - k) + np.array(two) * k) * (0.85 + 0.25 * noise(s.P, 0.5, 13))[..., None], 0.95, 0, 0, 0
    return paint


def heap(tones, size=0.22, rough=0.95):
    """Many small things in a heap: straw, stones, leaves, fish."""
    def paint(s):
        k = noise(s.P, size, 41)[..., None]
        luck = lattice(np.floor(s.P / size * 1.7), 7)[..., None]
        a, b = np.array(tones[0]), np.array(tones[1])
        return (a * (1 - luck) + b * luck) * (0.62 + 0.70 * k), rough, 0, 0, 0.05 * k[..., 0]
    return paint


def straw(base=(0.76, 0.66, 0.44), rings=False):
    def paint(s):
        k = noise(s.P * [1, 3, 1], 0.16, 43)
        colour = np.array(base) * (0.64 + 0.58 * k)[..., None]
        if rings:
            r = np.hypot(s.a, s.b - s.high / 2)
            colour = colour * (0.80 + 0.22 * np.cos(r * 32))[..., None]
        return colour, 0.97, 0, 0, 0.04 * k
    return paint


def net(base=(0.24, 0.36, 0.34)):
    def paint(s):
        k = np.maximum(lines(s.a + s.b, 0.20, 0.05), lines(s.a - s.b, 0.20, 0.05))
        fold = noise(s.P * [1, 0.4, 1], 0.5, 33)
        return np.array(base) * (0.45 + 0.6 * k + 0.4 * fold)[..., None], 0.95, 0, 0, 0.02 * k
    return paint


def teach(**all_):
    """Gives paints a name that a model can use."""
    for name, how in all_.items():
        setattr(paints.Paint, name, staticmethod(how))
        paints.SOFT.add(name)    # nothing here has chips of steel


teach(lime_white=lime((0.79, 0.765, 0.70), 0.5), lime_cream=lime((0.88, 0.80, 0.64)), lime_pink=lime((0.84, 0.69, 0.61)), lime_blue=lime((0.68, 0.75, 0.77)), lime_ochre=lime((0.80, 0.63, 0.36), 0.3), lime_green=lime((0.66, 0.74, 0.62)),
      granite=rubble((0.60, 0.56, 0.50)), granite_warm=rubble((0.66, 0.56, 0.44)), drywall=rubble((0.60, 0.60, 0.56), (0.42, 0.22), 0.4), brick=rubble((0.55, 0.42, 0.34), (0.30, 0.12), 0.1), quoin=even((0.74, 0.70, 0.62)),
      slate=slates((0.40, 0.41, 0.43)), slate_warm=slates((0.44, 0.42, 0.40), warm=0.4), slate_dark=slates((0.31, 0.32, 0.345), lichen=0.2), shingle=slates((0.46, 0.41, 0.35), (0.22, 0.34), 0.25, 0.3), tile_red=pantiles((0.57, 0.42, 0.32)), reed=thatch((0.56, 0.50, 0.38), 0.4), reed_new=thatch((0.66, 0.58, 0.42), 0.1),
      tar=boards((0.17, 0.165, 0.16), worn=0.25), plank=boards((0.50, 0.42, 0.32)), plank_red=boards((0.44, 0.30, 0.24)), plank_blue=boards((0.30, 0.44, 0.52)), plank_green=boards((0.30, 0.42, 0.34)), plank_white=boards((0.84, 0.83, 0.78)), plank_ochre=boards((0.76, 0.58, 0.28)), clap_white=boards((0.86, 0.85, 0.80), 0.2, False, 0.2), clap_red=boards((0.46, 0.28, 0.22), 0.2, False, 0.2), clap_ochre=boards((0.80, 0.62, 0.30), 0.2, False, 0.2),
      iron_grey=iron((0.60, 0.62, 0.63)), iron_red=iron((0.44, 0.34, 0.27), rusty=0.45), iron_green=iron((0.38, 0.48, 0.42)),
      pane_white=pane((0.88, 0.87, 0.82)), pane_small=pane((0.88, 0.87, 0.82), (2, 3)), pane_green=pane((0.26, 0.38, 0.32)), pane_dark=pane((0.22, 0.17, 0.12)), pane_tall=pane((0.60, 0.57, 0.50), (3, 7)),
      door_blue=boards((0.22, 0.38, 0.50), 0.2, True, 0.15), door_green=boards((0.20, 0.36, 0.27), 0.2, True, 0.15), door_red=boards((0.56, 0.18, 0.14), 0.2, True, 0.15), door_wood=boards((0.40, 0.29, 0.19), 0.2, True, 0.1),
      timber=even((0.34, 0.27, 0.20), 0.9), grey_wood=boards((0.56, 0.52, 0.45), 0.18, True, 0.6), log=even((0.44, 0.34, 0.25), 0.95, 0.5, 0.2), cut_wood=even((0.76, 0.62, 0.42), 0.95, 0.3, 0.1), bark=heap(((0.30, 0.24, 0.18), (0.42, 0.36, 0.28)), 0.14),
      lead=even((0.46, 0.48, 0.50), 0.6), iron_dark=even((0.15, 0.15, 0.16), 0.7), rusted=heap(((0.36, 0.19, 0.11), (0.50, 0.30, 0.18)), 0.2), pot=even((0.68, 0.40, 0.27)), paint_white=even((0.88, 0.87, 0.83)), paint_red=even((0.66, 0.20, 0.14)), paint_blue=even((0.24, 0.42, 0.58)), paint_yellow=even((0.84, 0.66, 0.24)), paint_green=even((0.26, 0.44, 0.34)), soot=even((0.08, 0.08, 0.08)),
      hay=straw(), hay_green=straw((0.62, 0.58, 0.38)), hay_end=straw((0.74, 0.64, 0.42), True), leaves=heap(((0.26, 0.36, 0.14), (0.40, 0.48, 0.20)), 0.35), blossom=heap(((0.34, 0.44, 0.18), (0.88, 0.60, 0.54)), 0.25), apples=heap(((0.72, 0.24, 0.14), (0.80, 0.58, 0.22)), 0.18), earth=heap(((0.36, 0.28, 0.19), (0.46, 0.37, 0.26)), 0.3), dung=heap(((0.28, 0.21, 0.13), (0.42, 0.33, 0.18)), 0.25), weed=heap(((0.20, 0.19, 0.09), (0.34, 0.29, 0.13)), 0.2), pebble=heap(((0.52, 0.50, 0.46), (0.68, 0.65, 0.58)), 0.4),
      net_green=net(), net_rust=net((0.50, 0.30, 0.20)), cloth_red=stripes((0.60, 0.42, 0.32), (0.88, 0.85, 0.77)), cloth_blue=stripes((0.28, 0.44, 0.58), (0.88, 0.86, 0.80)), cloth_white=even((0.88, 0.86, 0.80), 0.95, 0.15), sail=even((0.74, 0.40, 0.26), 0.95), canvas_green=even((0.42, 0.44, 0.30), 0.95), wicker=heap(((0.52, 0.40, 0.24), (0.68, 0.54, 0.34)), 0.12))


# ---- Houses ----

def hull(m, wide, deep, eave, ridge, wall, gable=None, low=-1.4, thick=None):
    """Walls with two gables; the ridge runs from left to right."""
    x, z = wide / 2, deep / 2
    gable = gable or wall
    m.solid([[[-x, low, z], [x, low, z], [x, eave, z], [-x, eave, z]], [[x, low, -z], [-x, low, -z], [-x, eave, -z], [x, eave, -z]],
             [[x, low, z], [x, low, -z], [x, eave, -z], [x, ridge, 0], [x, eave, z]], [[-x, low, -z], [-x, low, z], [-x, eave, z], [-x, ridge, 0], [-x, eave, -z]]], [wall, wall, gable, gable])


def roof(m, wide, deep, eave, ridge, paint, over=0.38, thick=0.22, rim="timber", cap="lead", swell=0.0):
    """Two sides, thick enough to throw a shadow. swell: the soft back of an old roof of reed."""
    x, z = wide / 2 + over, deep / 2 + over
    fall = (ridge - eave) / (deep / 2)
    low, t = eave - over * fall, thick
    for s in (1, -1):
        a, b, c, d = [-s * x, low + t, s * z], [s * x, low + t, s * z], [s * x, ridge + t, 0], [-s * x, ridge + t, 0]
        under = lambda p: [p[0], p[1] - t, p[2]]
        m.face([a, b, c, d], paint)
        m.solid([[under(a), under(b), b, a], [under(b), under(c), c, b], [under(d), under(a), a, d]], rim if rim != "same" else paint)
        with m.only(0, 2):
            m.face([under(d), under(c), under(b), under(a)], "timber")
    if cap:
        with m.only(0, 2):
            m.tube([-x, ridge + t + 0.02, 0], [x, ridge + t + 0.02, 0], 0.16, cap, 6)


def hip(m, wide, deep, eave, ridge, paint, over=0.38, share=0.5, cap="lead", rim="timber"):
    """A roof that falls to all four sides."""
    x, z = wide / 2 + over, deep / 2 + over
    low, r = eave - 0.1, max(0.05, wide / 2 - deep / 2 * share * 2 * 0.5)
    m.solid([[[-x, low + 0.2, z], [x, low + 0.2, z], [r, ridge, 0], [-r, ridge, 0]], [[x, low + 0.2, -z], [-x, low + 0.2, -z], [-r, ridge, 0], [r, ridge, 0]],
             [[x, low + 0.2, z], [x, low + 0.2, -z], [r, ridge, 0]], [[-x, low + 0.2, -z], [-x, low + 0.2, z], [-r, ridge, 0]]], paint)
    m.solid([[[-x, low, z], [x, low, z], [x, low + 0.2, z], [-x, low + 0.2, z]], [[x, low, z], [x, low, -z], [x, low + 0.2, -z], [x, low + 0.2, z]], [[x, low, -z], [-x, low, -z], [-x, low + 0.2, -z], [x, low + 0.2, -z]], [[-x, low, -z], [-x, low, z], [-x, low + 0.2, z], [-x, low + 0.2, -z]]], rim)
    if cap:
        with m.only(0, 2):
            m.tube([-r, ridge, 0], [r, ridge, 0], 0.15, cap, 6)
            for sx in (-1, 1):
                for sz in (-1, 1):
                    m.tube([sx * r, ridge, 0], [sx * x, low + 0.2, sz * z], 0.10, cap, 4)


FRONT, BACK, RIGHT, LEFT = 0.0, np.pi, np.pi / 2, -np.pi / 2


def window(m, side, off, x, y, wide=1.0, high=1.3, paint="pane_white", trim="quoin", shutters=None, sill=True, box=None):
    """side: where it looks. off: how far the wall is from the middle. y: its lower edge."""
    with m.moved(angle=side):
        z = off + 0.04
        if paint.startswith("door_") and wide < 1.6 and high > 1.4 and y < 2.6:
            m.note("door", [x, y, z], 0, wide, high, paint)
        m.face([[x - wide / 2, y, z], [x + wide / 2, y, z], [x + wide / 2, y + high, z], [x - wide / 2, y + high, z]], paint)
        with m.only(0, 1):
            if trim:
                m.box([x, y + high + 0.09, off + 0.05], [wide + 0.34, 0.20, 0.14], trim)
            if sill:
                m.box([x, y - 0.06, off + 0.10], [wide + 0.26, 0.12, 0.24], trim or "timber")
            if box:
                m.box([x, y + 0.02, off + 0.26], [wide + 0.05, 0.24, 0.26], "timber")
                m.box([x, y + 0.24, off + 0.26], [wide - 0.05, 0.26, 0.30], box, taper=(0.8, 0.7))
        if shutters:
            with m.only(0, 2):
                for s in (-1, 1):
                    m.box([x + s * (wide / 2 + 0.27), y + high / 2, off + 0.06], [0.46, high, 0.08], shutters)


def door(m, side, off, x, paint="door_blue", wide=1.05, high=2.2, trim="quoin", steps=1, hood=None):
    with m.moved(angle=side):
        z = off + 0.05
        if wide < 1.9:
            m.note("door", [x, 0, z], 0, wide, high, paint)
        m.face([[x - wide / 2, 0, z], [x + wide / 2, 0, z], [x + wide / 2, high, z], [x - wide / 2, high, z]], paint)
        with m.only(0, 1):
            if trim:
                m.box([x, high + 0.12, off + 0.06], [wide + 0.5, 0.24, 0.16], trim)
                for s in (-1, 1):
                    m.box([x + s * (wide / 2 + 0.11), high / 2, off + 0.05], [0.2, high, 0.14], trim)
            for n in range(steps):
                m.box([x, -0.5 + 0.16 * (steps - n) - 0.02, off + 0.25 + 0.3 * n], [wide + 0.6 + 0.2 * n, 1.0, 0.5 + 0.6 * n], "quoin", skip="z")
        if hood:
            with m.only(0, 2):
                m.solid([[[x - 0.95, high + 0.35, off + 1.0], [x + 0.95, high + 0.35, off + 1.0], [x + 0.95, high + 0.85, off], [x - 0.95, high + 0.85, off]], [[x + 0.95, high + 0.75, off], [x + 0.95, high + 0.25, off + 1.0], [x + 0.95, high + 0.35, off + 1.0], [x + 0.95, high + 0.85, off]],
                         [[x - 0.95, high + 0.25, off + 1.0], [x - 0.95, high + 0.75, off], [x - 0.95, high + 0.85, off], [x - 0.95, high + 0.35, off + 1.0]], [[x - 0.95, high + 0.25, off + 1.0], [x + 0.95, high + 0.25, off + 1.0], [x + 0.95, high + 0.35, off + 1.0], [x - 0.95, high + 0.35, off + 1.0]]], hood)


def chimney(m, x, z, y0, y1, wide=0.9, deep=0.7, paint="granite", pots=2):
    m.note("flue", [x, y1 + 0.3, z])
    m.box([x, (y0 + y1) / 2, z], [wide, y1 - y0, deep], paint)
    with m.only(0, 2):
        m.box([x, y1 + 0.06, z], [wide + 0.2, 0.16, deep + 0.2], "quoin")
    with m.only(0, 1):
        for n in range(pots):
            m.lathe([x + (n - (pots - 1) / 2) * 0.42, y1 + 0.1, z], [(0.15, 0), (0.12, 0.5)], "pot", 6, cap="soot")


def dormer(m, x, y, z0, deep, eave_z, wide=1.4, high=1.25, wall="lime_white", paint="slate", side=0.0, last=2):
    """A small window in the roof: its front stands at z0, and it runs back until the roof swallows it. last: the coarsest level that has it. Without it there is a dark stain."""
    with m.moved(angle=side), m.only(0, last):
        w = wide / 2
        m.solid([[[x - w, y, z0], [x + w, y, z0], [x + w, y + high, z0], [x, y + high + w * 0.85, z0], [x - w, y + high, z0]], [[x + w, y, z0], [x + w, y, z0 - deep], [x + w, y + high, z0 - deep], [x + w, y + high, z0]], [[x - w, y, z0 - deep], [x - w, y, z0], [x - w, y + high, z0], [x - w, y + high, z0 - deep]]], [wall] * 3)
        o = 0.18
        for s in (1, -1):
            p = [[x, y + high + w * 0.85 + 0.10, z0 + o], [x + s * (w + o), y + high - o * 0.85 + 0.10, z0 + o], [x + s * (w + o), y + high - o * 0.85 + 0.10, z0 - deep], [x, y + high + w * 0.85 + 0.10, z0 - deep]]
            m.face(p[::-1] if s < 0 else p, paint)
        m.face([[x - w + 0.18, y + 0.12, z0 + 0.03], [x + w - 0.18, y + 0.12, z0 + 0.03], [x + w - 0.18, y + high, z0 + 0.03], [x - w + 0.18, y + high, z0 + 0.03]], "pane_white")


def leanto(m, wide, deep, high, low, wall, paint, over=0.25):
    """A shed that leans against a wall at z = 0 and falls to the front."""
    x = wide / 2
    m.solid([[[-x, -1.4, deep], [x, -1.4, deep], [x, low, deep], [-x, low, deep]], [[x, -1.4, deep], [x, -1.4, 0], [x, high, 0], [x, low, deep]], [[-x, -1.4, 0], [-x, -1.4, deep], [-x, low, deep], [-x, high, 0]]], wall)
    f = (high - low) / deep * over
    a, b, c, d = [-x - over, low - f + 0.16, deep + over], [x + over, low - f + 0.16, deep + over], [x + over, high + 0.16, 0], [-x - over, high + 0.16, 0]
    u = lambda p: [p[0], p[1] - 0.15, p[2]]
    m.face([a, b, c, d], paint)
    m.solid([[u(a), u(b), b, a], [u(b), u(c), c, b], [u(d), u(a), a, d]], "timber")


def porch(m, wide, deep, high, paint="slate", post="plank_white", x=0.0, z=0.0, floor=True):
    """A roof on posts before a wall at z."""
    with m.moved(x, z):
        w = wide / 2
        a, b, c, d = [-w - 0.2, high, deep + 0.2], [w + 0.2, high, deep + 0.2], [w + 0.2, high + deep * 0.42, 0], [-w - 0.2, high + deep * 0.42, 0]
        u = lambda p: [p[0], p[1] - 0.14, p[2]]
        m.face([a, b, c, d], paint)
        m.solid([[u(a), u(b), b, a], [u(b), u(c), c, b], [u(d), u(a), a, d]], "timber")
        with m.only(0, 2):
            for k in np.linspace(-w, w, max(2, int(wide / 2.2) + 1)):
                m.box([k, high / 2 - 0.1, deep], [0.16, high, 0.16], post)
            if floor:
                m.box([0, -0.35, deep / 2], [wide, 0.9, deep], "quoin", skip="z")


def woodpile(m, x, z, long=2.4, high=1.1, angle=0.0, cover=None):
    with m.moved(x, z, angle):
        m.box([0, high / 2, 0], [long, high, 0.7], "log", skip="")
        with m.only(0, 1):
            m.face([[-long / 2, 0, 0.37], [long / 2, 0, 0.37], [long / 2, high, 0.37], [-long / 2, high, 0.37]], "ends")
        if cover:
            m.box([0, high + 0.06, 0.05], [long + 0.3, 0.08, 1.0], cover)


def _ends(s):
    """The round ends of cut logs."""
    x, row = s.a / 0.24, np.floor(s.b / 0.21)
    x = x + 0.5 * (row % 2)
    luck = lattice(np.stack([np.floor(x), row, row * 0], -1), 3)
    r = np.hypot((x % 1 - 0.5), ((s.b / 0.21) % 1 - 0.5)) * 2
    k = smooth(1.0, 0.82, r)
    return np.array([0.74, 0.58, 0.38]) * ((0.70 + 0.45 * luck) * k * (0.9 + 0.1 * np.cos(r * 14)) + 0.12)[..., None], 0.95, 0, 0, 0.04 * k


teach(ends=_ends)


def barrel(m, x, z, y=0.0, paint="plank", r=0.36, high=0.95):
    with m.moved(x, z, y=y), m.same(f"barrel {paint}{r}{high}"):
        m.lathe([0, 0, 0], [(r * 0.84, 0), (r, high * 0.5), (r * 0.84, high)], paint, 8, cap="timber")


def crate(m, x, z, size=0.8, angle=0.0, y=0.0, paint="plank"):
    with m.moved(x, z, angle, y), m.same(f"crate {paint}{size}"):
        m.box([0, size * 0.4, 0], [size, size * 0.8, size * 0.8], paint)


def fence(m, a, b, high=1.0, paint="grey_wood", rails=2):
    """Posts and rails in a straight line."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    long = np.linalg.norm(b - a)
    way = np.arctan2(b[0] - a[0], b[1] - a[1]) - np.pi / 2
    with m.moved((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, way):
        with m.only(0, 2):
            for x in np.linspace(-long / 2, long / 2, max(2, int(round(long / 1.6)) + 1)):
                m.box([x, high / 2 - 0.1, 0], [0.13, high + 0.2, 0.13], paint)
        for n in range(rails):
            m.box([0, high * (0.9 - 0.42 * n), 0.06], [long, 0.13, 0.07], paint)
