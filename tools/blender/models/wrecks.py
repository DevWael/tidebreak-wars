"""Large wrecks that belong to nobody. They are scenery: nothing on them takes the colour of a side.

The ghost ship, an old freighter full of containers. Nobody is on board: a storm has thrown it about, and it runs aground. What one knows it by from
the height of play: stacks of containers in faded colours with gaps between them, two yellow cranes, one of them broken, a white house with
sick green light in a few windows, and rust that runs down everywhere.

It is written in real metres, 112 m from stern to bow, and made at a QUARTER of that, 28 m, which is the size the kit is made for: Quarter does this.
So the game makes it four times larger. The keel is flat and lies at y = 0, the water stood at 5.5, the bow looks along z, x > 0 is port."""
from contextlib import contextmanager

import numpy as np

import paints
from kit import Forge, finer
from make_models import UP, lines, noise, smooth, unit
from nato_defences import at

TURN, SCALE, WATER = 2 * np.pi, 0.25, 5.5


class Quarter(Forge):
    """A Forge for things as long as a street: everything is said in real metres and comes out at a quarter of it."""

    def _keep(self, make, bevel=0.0, crease=40):
        super()._keep(make, bevel * SCALE, crease)
        shape = (self._carving.carved if self._carving else self.shapes)[-1]
        placed = shape.make

        def small(quality):
            sizes = {}    # faces of one skin share their size, and must go on sharing it
            faces = placed(quality)
            return [(points * SCALE, material, np.asarray(spots) * SCALE, sizes.setdefault(id(size), np.asarray(size) * SCALE)) for points, material, spots, size in faces]
        shape.make = small

    @contextmanager
    def one(self):
        """Small parts made inside are kept as one shape where they are alike. The kit lays shapes out side by side, 100 m apart, and with more than about
        five hundred of them the last ones stand so far away that thin parts lose their form there."""
        start = len(self.shapes)
        yield self
        mine, self.shapes[start:] = self.shapes[start:], []
        groups = {}
        for shape in mine:
            groups.setdefault((shape.bevel, shape.crease, shape.part, shape.levels, shape.baked, shape.thin, shape.keep), []).append(shape)
        for alike in groups.values():
            alike[0].make = lambda quality, makes=[shape.make for shape in alike]: [face for make in makes for face in make(quality)]
            self.shapes.append(alike[0])

    def write(self, *words, **more):
        super().write(*words, **more)
        for what in ("at", "height", "wide", "depth"):
            self.marks[-1][what] = self.marks[-1][what] * SCALE


# ---- Paint. All of it counts in real metres. ----

def over(colour, other, share):
    return colour * (1 - share[..., None]) + np.asarray(other) * share[..., None]


def iron(P):
    """The colours of rust: orange where it is fresh, brown where it is old."""
    n = smooth(0.34, 0.66, noise(P, 1.3, 401))
    return np.array([0.52, 0.245, 0.095]) * (1 - n)[..., None] + np.array([0.275, 0.135, 0.075]) * n[..., None]


def weathered(s, colour, rust=1.0, runs=1.0, edges=1.0, bleach=0.16):
    """What salt, sun and rain have made of a coat of paint. Returns the colour and how much of it is rust."""
    P, wall = s.P / SCALE, 1 - np.abs(s.N[1])
    colour = np.array(np.broadcast_to(np.asarray(colour, float), P.shape))
    colour = colour * (1 + 0.26 * (noise(P, 6.5, 402) - 0.5) + 0.14 * (noise(P, 1.1, 403) - 0.5))[..., None]
    colour = over(colour, (0.80, 0.78, 0.70), bleach * smooth(0.35, 0.65, noise(P, 4.0, 404)) * (1 - 0.6 * wall))
    high = np.clip(s.b / max(s.high, 1e-3), 0, 1)
    run = smooth(0.52, 0.70, noise(P * [1, 0.045, 1], 0.85, 405)) * smooth(0.34, 0.60, noise(P * [1, 0.4, 1], 7.0, 406)) * (0.30 + 0.70 * high) * wall
    spots = smooth(0.575, 0.625, 0.62 * noise(P, 3.4, 407, 4) + 0.38 * noise(P, 0.8, 409, 3))
    edge = smooth(0.06, 0.42, s.rim) * smooth(0.40, 0.56, noise(P, 1.5, 408))
    red = np.clip(np.maximum(np.maximum(run * 0.85 * runs, spots * rust), edge * edges), 0, 1)
    colour = colour * (1 + 0.30 * smooth(0.10, 0.50, s.rim) * (1 - red))[..., None]
    return over(colour, iron(P), red), red


def coat(base, rough=0.75, seams=0.0, **how):
    """A plain coat of paint. seams: plates so many metres long."""
    def paint(s):
        colour, red = weathered(s, base, **how)
        lift = -0.006 * red
        if seams:
            seam = np.maximum(lines(s.a / SCALE, seams, 0.14), lines(s.b / SCALE, seams * 0.6, 0.14))
            colour, lift = colour * (1 - 0.20 * seam)[..., None], lift - 0.006 * seam
        return colour, rough + 0.2 * red, 0.04, 0, lift
    return paint


def hullside(s):
    """The skin of the hull: petrol blue with a pale line, below it dead red, and between them the weed and the shells of many years."""
    P = s.P / SCALE
    high = P[..., 1]
    band = smooth(9.35, 9.45, high) * smooth(10.05, 9.95, high)
    colour = over(np.broadcast_to(np.array([0.19, 0.345, 0.385]), P.shape), (0.80, 0.76, 0.64), band)
    seam = np.maximum(lines(P[..., 2], 4.2, 0.16), lines(high, 1.85, 0.12))
    colour, red = weathered(s, colour, 0.9, 1.35, 0.8, 0)
    wave = 0.55 * (noise(P, 3.2, 411) - 0.5) + 0.35 * (noise(P, 0.8, 412) - 0.5)
    under = smooth(WATER + 0.12, WATER - 0.02, high + 0.3 * wave)
    dead = np.array([0.40, 0.105, 0.08]) * (0.74 + 0.50 * noise(P * [1, 0.5, 1], 1.8, 413))[..., None]
    dead = over(dead, iron(P), 0.75 * smooth(0.54, 0.64, noise(P, 2.4, 414, 4)))
    colour, red = over(colour, dead, under), red * (1 - under)
    # The weed hangs down from the line of the water, and below it sit the shells.
    long = WATER - 0.5 - 2.6 * smooth(0.30, 0.72, noise(P * [1, 0.05, 1], 1.0, 415))
    weed = smooth(WATER + 0.55, WATER + 0.10, high + wave) * smooth(long - 0.5, long + 0.4, high)
    colour = over(colour, np.array([0.17, 0.215, 0.075]) * (0.55 + 0.95 * noise(P, 0.45, 416))[..., None], 0.92 * weed)
    shells = smooth(0.60, 0.68, noise(P, 0.42, 417, 2)) * smooth(0.40, 0.58, noise(P, 3.0, 418)) * smooth(WATER + 0.1, WATER - 0.6, high)
    colour = over(colour, (0.68, 0.65, 0.54), 0.85 * shells)
    return colour * (1 - 0.22 * seam)[..., None], 0.80, 0.05, 0, 0.012 * shells - 0.006 * seam


def deckplate(s):
    """The deck: grey green, walked bare, with red puddles of rust."""
    P = s.P / SCALE
    colour, red = weathered(s, (0.345, 0.405, 0.355), 1.0, 0, 0.6, 0.20)
    seam = np.maximum(lines(P[..., 0], 2.4, 0.13), lines(P[..., 2], 4.8, 0.13))
    puddle = smooth(0.60, 0.68, noise(P, 5.0, 421)) * 0.30
    return colour * (1 - 0.24 * seam - puddle)[..., None], 0.92, 0.03, 0, -0.006 * seam


def corrugated(base, part):
    """A container: part is its side, its top or the end with the doors."""
    def paint(s):
        a, b, wide, high = s.a / SCALE, s.b / SCALE, s.wide / SCALE, s.high / SCALE
        frame = smooth(0.24, 0.17, s.edge / SCALE)
        luck = noise(np.round(np.array([s.P[..., 0].mean(), s.P[..., 1].mean(), s.P[..., 2].mean()])[None] * 2) + 0.31, 0.7, 431)[0]
        colour, red = weathered(s, np.array(base) * (0.84 + 0.32 * luck), 0.75 + 0.5 * luck, 1.0, 0.9, 0.34 if part == "top" else 0.12)
        if part == "door":
            bars = sum(smooth(0.12, 0.07, np.abs(np.abs(a) - x)) for x in (wide * 0.13, wide * 0.36))
            gap = smooth(0.09, 0.04, np.abs(a)) + 0.6 * smooth(0.08, 0.04, np.abs(b - high * 0.5)) * (np.abs(a) < wide * 0.42)
            label = (np.abs(a - wide * 0.25) < 0.33) * (np.abs(b - high * 0.70) < 0.20)
            colour = over(colour * (1 - 0.65 * np.clip(gap, 0, 1))[..., None], (0.72, 0.70, 0.62), np.clip(0.5 * bars + 0.7 * label, 0, 1))
            return colour, 0.7, 0.05, 0, 0.012 * bars
        # The top of a long container is one piece: its waves run across it, as they do on the sides.
        along = a if wide > high else b
        wave = smooth(-0.45, 0.45, np.cos(along * TURN / 0.62)) * (1 - frame)
        colour = colour * ((0.80 if part == "side" else 0.87) + (0.26 if part == "side" else 0.18) * np.maximum(wave, frame))[..., None]
        corner = (np.abs(np.abs(a) - wide / 2) < 0.26) * (np.minimum(b, high - b) < 0.24)
        return over(colour, (0.16, 0.13, 0.11), 0.6 * corner), 0.78, 0.04, 0, 0.012 * wave
    return paint


def cabin(s):
    """The white house: plates, and from every edge a red beard."""
    colour, red = weathered(s, (1.04, 1.02, 0.94), 0.75, 1.45, 1.0, 0)
    seam = np.maximum(lines(s.a / SCALE, 3.4, 0.13), lines(s.b / SCALE, 3.0, 0.13))
    grey = smooth(0.46, 0.72, noise(s.P / SCALE * [1, 0.08, 1], 1.9, 441)) * (1 - np.abs(s.N[1])) * 0.20
    return colour * (1 - 0.13 * seam - grey)[..., None], 0.70, 0.03, 0, -0.005 * seam


def deadpane(s):
    """Dark glass, blind with salt."""
    sky = smooth(0.2, 1.0, s.b / max(s.high, 1e-3))
    return np.array([0.035, 0.050, 0.058]) + (0.11 * sky * (0.5 + noise(s.P / SCALE, 0.9, 442)))[..., None] * np.array([0.7, 0.95, 1.0]), 0.28, 0.15, 0, 0


def sickglow(s):
    """Behind a few panes there is still light, and it has the wrong colour."""
    low = smooth(1.15, 0.05, s.b / max(s.high, 1e-3))
    n = 0.70 + 0.45 * noise(s.P / SCALE, 0.8, 443)
    return np.array([0.60, 0.88, 0.30]) * (n * (0.55 + 0.50 * low))[..., None], 0.4, 0.0, 0.16 + 0.20 * low, 0


def hold(s):
    """What one sees in the open hold: nothing, and in the depth a breath of the same light."""
    P = s.P / SCALE
    n = smooth(0.46, 0.74, noise(P, 2.6, 444)) * smooth(0.2, 2.2, s.edge / SCALE)
    return np.array([0.020, 0.026, 0.024]) + n[..., None] * np.array([0.13, 0.30, 0.06]), 0.95, 0.0, 0.09 * n, 0


def pit(s):
    """A hole in the side: nothing is behind it, only the ribs of the ship."""
    P = s.P / SCALE
    rib = np.maximum(lines(P[..., 2], 1.7, 0.34), lines(P[..., 1], 1.6, 0.22))
    return np.array([0.014, 0.013, 0.013]) + rib[..., None] * np.array([0.12, 0.062, 0.035]), 0.95, 0.0, 0, 0


def seaweed(s):
    P = s.P / SCALE
    return np.array([0.215, 0.255, 0.085]) * (0.45 + 1.1 * noise(P * [1, 0.3, 1], 0.5, 445))[..., None], 0.7, 0.0, 0, 0.01 * noise(P, 0.4, 446)


COLOURS = dict(red=(0.60, 0.205, 0.13), ochre=(0.83, 0.55, 0.15), sea=(0.23, 0.53, 0.43), blue=(0.21, 0.385, 0.54), cream=(0.84, 0.785, 0.62))
_new = dict(hullside=hullside, deckplate=deckplate, cabin=cabin, deadpane=deadpane, sickglow=sickglow, hold=hold, pit=pit, seaweed=seaweed,
            craneyellow=coat((0.90, 0.63, 0.08), rust=0.85, runs=1.0, edges=1.0), roofgreen=coat((0.37, 0.475, 0.42), seams=2.6, runs=0, edges=0.7, bleach=0.25),
            lidpaint=coat((0.62, 0.60, 0.50), seams=3.1, runs=0.8, edges=0.9, bleach=0.2), oldwhite=coat((0.86, 0.84, 0.76), runs=1.2), boat=coat((0.90, 0.40, 0.09), rust=0.35, runs=0.6, edges=0.4),
            stackblue=coat((0.165, 0.295, 0.335), runs=1.3), stackband=coat((0.86, 0.80, 0.64), runs=1.2), soot=coat((0.085, 0.080, 0.078), rust=0.6, runs=0.8, edges=0.5, bleach=0),
            ironwork=coat((0.27, 0.215, 0.18), rust=1.0, edges=0.8, bleach=0), redlead=coat((0.50, 0.17, 0.11), rust=0.8, runs=0.9))
for _colour, _base in COLOURS.items():
    _new |= {f"can_{_colour}_{_part}": corrugated(_base, _part) for _part in ("side", "top", "door")}
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= set(_new)    # their edges rust and do not shine


# ---- The hull ----

#        z of the rail, half as wide at: the keel, the water, the deck, the high deck of the bow, its bulwark; and how high the bottom is
RIBS = np.array([(-56, 1.2, 6.6, 8.6, 8.6, 8.6, 5.2), (-52, 1.8, 8.2, 9.4, 9.4, 9.4, 4.4), (-47, 3.2, 9.4, 9.8, 9.8, 9.8, 1.6), (-42, 5.8, 9.9, 10, 10, 10, 0), (-32, 8.4, 10, 10, 10, 10, 0),
                 (-10, 8.8, 10, 10, 10, 10, 0), (10, 8.8, 10, 10, 10, 10, 0), (24, 8.0, 9.8, 10, 10, 10, 0), (32, 6.6, 8.9, 9.95, 10, 10.05, 0), (39, 4.7, 7.5, 9.7, 9.95, 10.1, 0),
                 (44, 3.0, 5.6, 8.5, 9.2, 9.6, 0), (48.5, 1.6, 3.4, 6.4, 7.6, 8.2, 0), (52, 0.7, 1.7, 4.0, 5.3, 6.0, 0), (54.4, 0.3, 0.7, 2.0, 3.0, 3.6, 0), (55.6, 0.12, 0.3, 0.8, 1.35, 1.8, 0), (56, 0, 0, 0, 0, 0, 0)], float)
RIBS = np.concatenate([RIBS[:9], finer(RIBS[9:], 0, False, 180, 2)])    # the bow is round
DECK, FORE, RAIL = 11.0, 13.6, 14.95


def lean(y, z):
    """The stem is raked: what stands at z on the rail stands further back below it."""
    return z - (RAIL - y) * 0.5 * np.clip((z - 38.5) / 16.5, 0, 1)


def skin(y, z, out=0.0):
    """A place on the port side."""
    keel, water, deck, fore, rail, low = (float(np.interp(z, RIBS[:, 0], RIBS[:, k])) for k in range(1, 7))
    if y > DECK:
        wide = np.interp(y, [DECK, FORE, RAIL], [deck, fore, rail])
    elif y > WATER:
        wide = water + (deck - water) * ((y - WATER) / (DECK - WATER)) ** 1.5    # the flare of the bow
    else:
        t = np.clip((y - low) / max(WATER - low, 0.1), 0, 1)
        wide = keel + (water - keel) * (1 - (1 - t) ** 2.6)
    return np.array([wide + out, y, lean(y, z)])


def outside(y, z):
    a, b, c = skin(y, z), skin(y, z + 0.4), skin(y + 0.3, z)
    return unit(np.cross(c - a, b - a))


wide_at = lambda z: float(np.interp(z, RIBS[:, 0], RIBS[:, 3]))


def hull(m):
    zs = RIBS[:, 0]
    fore = [38.8, *zs[zs > 38.8]]
    low = lambda z: float(np.interp(z, zs, RIBS[:, 6]))
    for side in (1, -1):    # each side has its own picture: they rust in their own way, and letters are not mirrored
        flip = np.array([side, 1, 1])
        run = lambda places: list(places)[::-side]
        rows = [[skin(low(z) + (WATER - low(z)) * t, z) * flip for z in run(zs)] for t in (0, 0.25, 0.6, 1)] + [[skin(y, z) * flip for z in run(zs)] for y in (7.4, 9.2, DECK)]
        with m.whole():
            m.sheet(rows, "hullside", crease=60, coarse=([0, 1, 3, 5, 6], range(len(zs))))
            m.sheet([[skin(y, z) * flip for z in run(fore)] for y in (DECK, FORE, RAIL)], "hullside", crease=60, coarse=(range(3), range(len(fore))))
        # The bulwark of the bow has an inside and a lip.
        inner = lambda y, z: (skin(y, z) * [max(0, 1 - 0.45 / max(skin(y, z)[0], 0.46)), 1, 1] - [0, 0, 0.35 * (z > 52)]) * flip
        m.sheet([[skin(RAIL, z, 0.05) * flip + [0, 0.12, 0] for z in run(fore)], [inner(RAIL, z) + [0, 0.12, 0] for z in run(fore)]], "oldwhite", crease=60, coarse=(range(2), range(len(fore))))
        m.sheet([[inner(RAIL, z) + [0, 0.12, 0] for z in run(fore)], [inner(FORE, z) for z in run(fore)]], "oldwhite", crease=60, coarse=(range(2), range(len(fore))))
        # The edge of the deck.
        rim = [z for z in zs if z < 39]
        rim = run([*rim, 38.9])
        m.sheet([[[side * (wide_at(z) + a), y, z] for z in rim] for a, y in ((0.02, 10.45), (0.24, 10.6), (0.24, 11.32), (-0.18, 11.32), (-0.18, 10.98))], "ironwork", crease=30, coarse=(range(5), range(len(rim))))
        with m.baked():
            for z in np.arange(-52, 50, 5.1):    # holes through which the deck runs dry
                p, n = skin(10.2, z) * flip, outside(10.2, z) * flip
                m.box(p + n * 0.02, [0.12, 0.34, 0.9], "soot", bottom=True)
            for z in np.arange(-50, 52, 4.2):
                m.weld([skin(y, z, 0.02) * flip for y in (6.0, 7.4, 9.0, 10.4)], 0.07, "hullside")
    # The stern.
    edge = [skin(y, -56) for y in (5.2, 5.5, 7.4, 9.2, DECK)]
    m.face([*edge, *[p * [-1, 1, 1] for p in edge[::-1]]][::-1], "hullside")
    m.box([0, DECK + 0.1, -55.9], [17.4, 0.5, 0.5], "ironwork")
    m.box([0, 3.6, -52.6], [0.7, 5.6, 3.2], "redlead", bottom=True, bevel=0.15)
    m.tube([0, 2.9, -50.9], [0, 2.9, -47.5], 0.55, "ironwork", 8)
    for t in np.arange(4) * TURN / 4 + 0.4:
        with at(m, 0, 2.9, -50.4, roll=t), m.same("blade of the screw"):
            m.solid([[[-0.2, 0.3, 0.16], [0.3, 0.3, -0.16], [0.95, 2.1, -0.35], [-0.55, 2.4, 0.3]], [[-0.55, 2.4, 0.26], [0.95, 2.1, -0.39], [0.3, 0.3, -0.20], [-0.2, 0.3, 0.12]]], "brass")
    # The nose below the water.
    with m.only(0, 3):
        ring = lambda z, r: [[r * 0.86 * np.cos(t), 2.35 + r * np.sin(t), z] for t in np.arange(12) * TURN / 12]
        m.sheet([ring(z, r) for z, r in ((42, 1.7), (47, 2.15), (50.5, 2.1), (52.6, 1.6), (53.7, 0.85), (54.0, 0.01))], "hullside", True, 50)
    # The decks.
    own = [z for z in zs if z < 39]
    m.sheet([[[s * (wide_at(z) - 0.1), DECK, z] for z in [*own, 39]] for s in (-1, 0, 1)], "deckplate", crease=60, coarse=(range(3), range(len(own) + 1)))
    m.sheet([[[s * inside(z), FORE, lean(FORE, z)] for z in fore] for s in (-1, 0, 1)], "deckplate", crease=60, coarse=(range(3), range(len(fore))))
    w = inside(38.8)
    m.face([[w, DECK, 38.8], [-w, DECK, 38.8], [-w, FORE, 38.8], [w, FORE, 38.8]], "cabin")
    m.tube([-w, FORE + 0.05, 38.8], [w, FORE + 0.05, 38.8], 0.16, "ironwork", 6)
    for x in (-5.5, 4.2):
        m.box([x, 12.1, 38.75], [1.3, 2.1, 0.2], "ironwork")


inside = lambda z: max(0.0, float(skin(FORE, z)[0]) - 0.4)


def tear(m, y, z, wide, high, seed=5):
    """A hole that a rock has torn into the port side, with plates bent outwards."""
    with m.one():
        luck = np.random.default_rng(seed)
        angles = np.arange(11) * TURN / 11
        reach = luck.uniform(0.72, 1.15, 11)
        spot = lambda t, r, out: skin(y + np.sin(t) * high * r, z - np.cos(t) * wide * r, 0) + outside(y, z) * out
        m.face([spot(t, r, 0.10) for t, r in zip(angles, reach)], "pit")
        for k in range(11):
            a, b = angles[k], angles[(k + 1) % 11]
            foot = [spot(a, reach[k], 0.02), spot(b, reach[(k + 1) % 11], 0.02)]
            tip = spot((a + (b if b > a else b + TURN)) / 2, luck.uniform(0.95, 1.5), luck.uniform(0.5, 1.4))
            m.face([foot[1], foot[0], tip], "ironwork")


def anchors(m):
    with m.one():
        for side in (1, -1):
            p, n = skin(10.4, 46.5), outside(10.4, 46.5)
            flip = np.array([side, 1, 1])
            m.tube((p - n * 0.3) * flip, (p + n * 0.35) * flip, 1.15, "ironwork", 10)
            down = 0 if side > 0 else 6.4    # the one to starboard hangs on its chain
            top = p + n * 0.75 - [0, down, 0]
            if down:
                top = top + [0.4, 0, 0]
                m.hose([(p + n * 0.3) * flip, (p + n * 0.7 - [0, 1.0, 0]) * flip, (top + [0, 0.8, 0]) * flip], 0.22, "ironwork", 5)
            m.tube((top + [0, 1.2, 0]) * flip, (top - [0, 1.7, 0]) * flip, 0.24, "ironwork", 6)
            arc = [(-1.6, -0.5), (-1.05, -1.45), (0, -1.9), (1.05, -1.45), (1.6, -0.5)]
            m.hose([(top + [0, y, z] + n * 0.1) * flip for z, y in arc], 0.26, "ironwork", 6)
            m.tube((top + [0, 0.8, -0.9]) * flip, (top + [0, 0.8, 0.9]) * flip, 0.18, "ironwork", 5)
            for z, y in (arc[0], arc[-1]):
                m.box((top + [0, y + 0.1, z]) * flip, [0.7, 0.8, 0.6], "ironwork", bottom=True, taper=(0.4, 0.4))


# ---- Cargo ----

WIDE, HIGH, LONG, PITCH, LID = 2.9, 2.65, 12.4, 3.06, 12.0


def container(m, colour, long=LONG, open_=False):
    """It stands on its own floor, with its length along z. Its doors look aft."""
    x, y, z = WIDE / 2, HIGH, long / 2
    p = f"can_{colour}_"
    faces = [[[x, 0, z], [x, 0, -z], [x, y, -z], [x, y, z]], [[-x, 0, -z], [-x, 0, z], [-x, y, z], [-x, y, -z]], [[-x, 0, z], [x, 0, z], [x, y, z], [-x, y, z]],
             [[-x, y, z], [x, y, z], [x, y, -z], [-x, y, -z]], [[-x, 0, -z], [x, 0, -z], [x, 0, z], [-x, 0, z]]]
    m.solid(faces + ([] if open_ else [[[x, 0, -z], [-x, 0, -z], [-x, y, -z], [x, y, -z]]]), [p + "side", p + "side", p + "side", p + "top", "ironwork"] + ([] if open_ else [p + "door"]))
    if open_:
        m.face([[x, 0.05, -z + 0.5], [-x, 0.05, -z + 0.5], [-x, y - 0.05, -z + 0.5], [x, y - 0.05, -z + 0.5]], "hold")
        for s, turned in ((1, 0.7), (-1, 2.0)):
            with at(m, s * x, 0, -z, angle=s * turned):
                m.box([-s * x / 2, y / 2, -0.06], [x, y - 0.1, 0.12], p + "door", bottom=True)


# How high the stacks are, from starboard to port, bay by bay from the house to the bow. None: the hatch is open.
BAYS = [(-21.9, (3, 3, 2, 3, 1, 2)), (-3.8, (1, 2, 3, 3, 2, 3)), (9.5, (1, 2, 3, 3, 1, 1)), (27.2, (2, 1, None, None, 1, 0))]


def cargo(m):
    luck = np.random.default_rng(11)
    names, deal, before = list(COLOURS), ["red", "red", "ochre", "sea", "sea", "blue", "blue", "cream", "cream"], {}
    for bay, (z, stacks) in enumerate(BAYS):
        for x0, x1 in ((-9.25, -3.1), (-3.0, 3.0), (3.1, 9.25)):
            if stacks[2] is None and x0 == -3.0:
                continue
            m.box([(x0 + x1) / 2, (DECK + LID) / 2, z], [x1 - x0, LID - DECK, LONG + 0.5], "lidpaint", bevel=0.12)
        for column, count in enumerate(stacks):
            x = (column - 2.5) * PITCH
            for level in range(count or 0):
                near = {before.get((bay, column - 1, level)), before.get((bay, column, level - 1)), before.get((bay, column - 1, level + 1)), before.get((bay - 1, column, level))}
                colour = str(luck.choice([n for n in deal if n not in near]))
                before[bay, column, level] = colour
                leans = (0, 0.10, 0.24)[level] if (bay, column) == (0, 0) else 0    # this stack is about to go over the side
                move = (0, -0.35, -1.15)[level] if leans else luck.normal(0, 0.05 + 0.07 * level)
                turned = luck.normal(0, 0.006 + 0.012 * level) if level < 2 or luck.random() < 0.7 else luck.choice([-1, 1]) * luck.uniform(0.05, 0.10)
                with at(m, x + move, LID + level * (HIGH + 0.05) + (0.25 if leans else 0) * level, z + luck.normal(0, 0.10), turned, 0, leans):
                    if luck.random() < 0.24 and not leans:    # two short ones
                        for s, one in ((-1, colour), (1, str(luck.choice([n for n in names if n != colour])))):
                            with at(m, 0, 0, s * LONG / 4):
                                container(m, one, LONG / 2 - 0.1)
                    else:
                        container(m, colour)
    # Three that have left their places: one looks far out over the port side, one has fallen in front of the hatches, one hangs in the crane.
    with at(m, 9.4, 14.5, 9.9, 1.40, 0.36):
        container(m, "red")
    with at(m, -0.6, DECK + 0.05, 36.0, 1.72, 0, 0):
        container(m, "blue", LONG, True)
    # The open hatch: a high frame, darkness, and the lid that slid away.
    z = BAYS[-1][0]
    for x, wide, at_, long in ((-3.2, 0.4, z, 13.3), (3.2, 0.4, z, 13.3), (0, 6.0, z - 6.45, 0.4), (0, 6.0, z + 6.45, 0.4)):
        m.box([x, 11.75, at_], [wide, 1.5, long], "ironwork")
    m.face([[-3, 11.1, z + 6.3], [3, 11.1, z + 6.3], [3, 11.1, z - 6.3], [-3, 11.1, z - 6.3]], "hold")
    with at(m, -1.7, 12.75, z - 3.7, 0.22, 0.0, 0.10):
        m.box([0, 0, 0], [6.2, 0.55, 5.8], "lidpaint", bottom=True)


def lattice_arm(m, a, b, thick0, thick1, bays, paint="craneyellow", name="arm"):
    """Four chords and what crosses between them. From far the chords are thicker and only the top is crossed."""
    with m.one():
        a, b = np.asarray(a, float), np.asarray(b, float)
        way = unit(b - a)
        side = unit(np.cross(UP, way))
        top = np.cross(way, side)
        corner = lambda t, s, h: a + (b - a) * t + (side * s + top * h) * (thick0 + (thick1 - thick0) * t)
        for first, last, grow, bays in ((0, 1, 1.0, bays), (2, 2, 1.3, bays), (3, 3, 1.5, bays // 2)):
            with m.only(first, last):
                for s, h in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    m.tube(corner(0, s, h), corner(1, s, h), 0.17 * grow, paint, 5 if first == 0 else 4, ends=False)
                for n in range(bays):
                    t, u, w = n / bays, (n + 1) / bays, 1 if n % 2 else -1
                    m.tube(corner(t, -w, 1), corner(u, w, 1), 0.11 * grow, paint, 4, False, ends=False)
                    m.tube(corner(u, -1, 1), corner(u, 1, 1), 0.11 * grow, paint, 4, False, ends=False)
                    if first == 0:
                        m.tube(corner(t, -w, -1), corner(u, w, -1), 0.09, paint, 4, False, ends=False)
                        for s in (-1, 1):
                            m.tube(corner(t, s, -w), corner(u, s, w), 0.09, paint, 4, False, ends=False)


def crane(m, z, turned):
    """The post of a crane and its house. Returns the places where the arm and the ropes begin."""
    m.lathe([0, DECK, z], [(2.1, 0), (2.1, 0.7), (1.45, 1.3), (1.35, 9.6), (1.9, 10.4), (1.9, 10.9)], "craneyellow", 12, cap="ironwork")
    with m.only(0, 1):
        m.tube([1.5, DECK + 0.6, z - 0.9], [1.5, 21.3, z - 0.9], 0.10, "ironwork", 4)
        m.tube([0.8, DECK + 0.6, z - 1.3], [0.8, 21.3, z - 1.3], 0.10, "ironwork", 4)
    with at(m, 0, 21.9, z, turned):
        m.box([0, 1.75, -0.9], [3.5, 3.5, 4.6], "craneyellow", bottom=True, taper=(0.9, 0.86), bevel=0.14)
        m.box([0, 3.65, -1.6], [2.2, 0.5, 2.0], "ironwork")
        m.box([1.25, 1.7, 2.0], [1.5, 2.2, 1.5], "oldwhite", bottom=True, bevel=0.1)
        m.face([[0.65, 1.4, 2.77], [1.85, 1.4, 2.77], [1.85, 2.5, 2.77], [0.65, 2.5, 2.77]], "deadpane")
        m.face([[2.02, 1.4, 2.6], [2.02, 1.4, 1.4], [2.02, 2.5, 1.4], [2.02, 2.5, 2.6]], "deadpane")
        for s in (-1, 1):
            m.tube([s * 1.3, 3.3, 0.6], [s * 0.45, 6.6, -1.3], 0.20, "craneyellow", 5)
            m.tube([s * 1.3, 3.3, -2.6], [s * 0.45, 6.6, -1.3], 0.20, "craneyellow", 5)
        m.box([0, 6.65, -1.3], [1.5, 0.5, 0.6], "craneyellow", bottom=True)
        place = lambda *p: m.way @ np.array(p, float) + m.at
        return place(-0.3, 1.1, 1.6), place(0, 6.7, -1.3)


def cranes(m):
    # The one behind still carries its load, and nobody lets it down.
    foot, head = crane(m, -12.9, -0.58)
    tip = np.array([-12.7, 26.6, 6.2])
    lattice_arm(m, foot, tip, 0.85, 0.42, 9)
    m.lathe(tip - [0, 0.5, 0], [(0.6, 0), (0.6, 1.0)], "ironwork", 8, cap="ironwork")
    with m.only(0, 2):
        for s in (-0.4, 0.4):
            m.tube(head + [s, 0, 0], tip + [s, 0.4, 0], 0.07, "ironwork", 4, ends=False)
    hook = tip - [0, 5.4, 0]
    m.tube(tip, hook, 0.09, "ironwork", 4, ends=False)
    m.box(hook, [0.9, 1.1, 0.9], "craneyellow", bottom=True, bevel=0.12)
    with at(m, *(hook - [0.2, 6.2, 0.2]), 0.25, 0.42, 0.06):
        container(m, "sea")
        corners = [m.way @ np.array([x, HIGH, z]) + m.at for x in (-1.3, 1.3) for z in (-5.9, 5.9)]
    for c in corners:
        m.tube(hook - [0, 0.4, 0], c, 0.08, "ironwork", 4, ends=False)
    # The arm of the other one is broken. It lies over the port side, and its hook looks for the ground.
    foot, head = crane(m, 18.4, 0.72)
    knee, end = np.array([5.6, 19.8, 25.2]), np.array([12.9, 8.6, 33.0])
    lattice_arm(m, foot, knee, 0.85, 0.70, 4)
    lattice_arm(m, knee + [0.1, 0.35, 0], end, 0.70, 0.42, 6)
    m.lathe(end - [0, 0.5, 0], [(0.6, 0), (0.6, 1.0)], "ironwork", 8, cap="ironwork")
    m.tube(end, end - [0, 4.6, 0], 0.09, "ironwork", 4, ends=False)
    m.box(end - [0, 4.8, 0], [0.9, 1.2, 0.9], "craneyellow", bottom=True, bevel=0.12)
    with m.only(0, 2):    # the torn ropes
        m.hose([head, head + [1.2, -1.6, 1.5], head + [1.8, -4.6, 2.2], head + [2.3, -7.4, 2.4]], 0.09, "ironwork", 4)
        m.hose([knee + [0, 0.7, 0], knee + [-1.4, -1.0, 0.6], knee + [-2.2, -4.2, 0.4], knee + [-2.6, -5.6, 1.4]], 0.09, "ironwork", 4)


# ---- The house ----

def windows(m, a, b, count, y, size=(1.15, 1.25), lit=(), out=0.05):
    """A row of windows in a wall from a to b (x, z), seen from outside from left to right."""
    with m.one():
        a, b = np.array([a[0], y, a[1]], float), np.array([b[0], y, b[1]], float)
        along = unit(b - a)
        way = np.cross(along, UP)
        with m.only(3):    # from far they are one dark band
            m.face([p + UP * h * size[1] * 0.36 + way * out * 0.5 for p, h in ((a + along * 0.5, -1), (b - along * 0.5, -1), (b - along * 0.5, 1), (a + along * 0.5, 1))], "deadpane")
        for n in range(count):
            p = a + (b - a) * (n + 0.5) / count + way * out
            quad = lambda w, h, o: [p + along * i * w / 2 + UP * j * h / 2 + way * o for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            with m.only(0, 3 if n in lit else 2):
                m.face(quad(*size, 0), "sickglow" if n in lit else "deadpane")
            with m.only(0, 1):
                m.solid([[*(p + along * i * (size[0] / 2 + 0.12) + UP * (size[1] / 2 + e) + way * o for i, e, o in q)] for q in
                         (((-1, 0.0, 0.32), (1, 0.0, 0.32), (1, 0.16, -0.05), (-1, 0.16, -0.05)),)], "ironwork")    # a small eyebrow against the rain


def railing(m, points, high=1.15):
    with m.one():
        points = np.asarray(points, float)
        with m.only(0, 1), m.thin():
            for a, b in zip(points[:-1], points[1:]):
                for h in (0.55, 1.0):
                    with m.only(0, 1 if h == 1 else 0):
                        m.tube(a + [0, high * h, 0], b + [0, high * h, 0], 0.07, "oldwhite", 4, False, ends=False)
                count = max(1, int(np.linalg.norm(b - a) / 2.0))
                for t in np.arange(count + 1) / count:
                    m.tube(a + (b - a) * t, a + (b - a) * t + [0, high, 0], 0.07, "oldwhite", 4, False, ends=False)


STOREYS = [(9.0, -47.0, -31.4, 11.0, 14.0), (8.3, -45.2, -31.8, 14.0, 17.0), (8.3, -43.6, -31.8, 17.0, 20.0), (7.4, -41.8, -31.8, 20.0, 23.0)]
LIT = {(1, "front"): (5,), (2, "front"): (1,), (3, "front"): (4,), (1, "port"): (2,), (2, "star"): (3,), (3, "port"): (0,), (2, "aft"): (0,), (3, "aft"): (3,)}


def house(m):
    for n, (w, z0, z1, y0, y1) in enumerate(STOREYS):
        m.box([0, (y0 + y1) / 2, (z0 + z1) / 2], [2 * w, y1 - y0, z1 - z0], "cabin", "roofgreen")
        m.box([0, y1 - 0.02, (z0 + z1) / 2 - 0.1], [2 * w + 0.6, 0.30, z1 - z0 + 0.6], "oldwhite", "roofgreen", bottom=True)
        y = (y0 + y1) / 2 + 0.12
        windows(m, (-w, z1), (w, z1), 7, y, lit=LIT.get((n, "front"), ()))
        windows(m, (w, z1), (w, z0), 6 - (n > 1), y, lit=LIT.get((n, "port"), ()))
        windows(m, (-w, z0), (-w, z1), 6 - (n > 1), y, lit=LIT.get((n, "star"), ()))
        windows(m, (w, z0), (-w, z0), 5, y, lit=LIT.get((n, "aft"), ()))
        back = STOREYS[n + 1][1] if n < 3 else -38.6
        railing(m, [[w, y1 + 0.1, back], [w, y1 + 0.1, z0], [-w, y1 + 0.1, z0], [-w, y1 + 0.1, back]])
    # The bridge: a wide glass front that leans forward, and two wings that reach as far as the ship is wide.
    front, back, y0, y1 = -31.2, -38.6, 23.0, 26.4
    m.box([0, y0 + 0.05, -34.0], [21.4, 0.45, 5.0], "oldwhite", "roofgreen", bottom=True)
    for s in (-1, 1):
        for centre, size in (((s * 10.5, 23.8, -34.0), (0.3, 1.25, 5.0)), ((s * 8.9, 23.8, -31.6), (3.4, 1.25, 0.3)), ((s * 8.9, 23.8, -36.4), (3.4, 1.25, 0.3))):
            m.box(centre, size, "cabin")
        m.tube([s * 9.9, 22.9, -34], [s * 8.2, 20.2, -34], 0.2, "oldwhite", 5)
    m.slab([(7.2, front), (7.2, back), (-7.2, back), (-7.2, front)], y0, y1, "cabin", "roofgreen", high=[(7.5, front + 0.5), (7.2, back), (-7.2, back), (-7.5, front + 0.5)])
    lean_ = lambda y: front + 0.5 * (y - y0) / (y1 - y0) + 0.07
    for n in range(9):    # some of the panes are broken: these are black
        x = -6.5 + 13.0 * n / 9
        m.face([[x + 0.10, 24.15, lean_(24.15)], [x + 1.34, 24.15, lean_(24.15)], [x + 1.34, 25.75, lean_(25.75)], [x + 0.10, 25.75, lean_(25.75)]], "sickglow" if n in (2, 3) else "soot" if n == 7 else "deadpane")
    windows(m, (7.3, front), (7.2, back), 4, 24.95, (1.3, 1.5), (0,), 0.18)
    windows(m, (-7.2, back), (-7.3, front), 4, 24.95, (1.3, 1.5), (3,), 0.18)
    windows(m, (7.2, back), (-7.2, back), 5, 24.9, (1.2, 1.2), (2,))
    m.slab([(8.0, front + 1.2), (8.0, back - 0.5), (-8.0, back - 0.5), (-8.0, front + 1.2)], y1, y1 + 0.4, "oldwhite", "roofgreen", bottom=True)
    top = y1 + 0.4
    railing(m, [[7.6, top, front + 0.8], [7.6, top, back], [-7.6, top, back], [-7.6, top, front + 0.8]], 1.0)
    # On its roof: a mast that leans, two bars of radar, a ball, a hatch.
    m.box([0, top + 0.7, -35.4], [2.6, 1.4, 2.6], "cabin", bevel=0.1)
    m.tube([0, top + 1.3, -35.4], [0.7, 33.2, -36.6], 0.32, "oldwhite", 6, thin=0.14)
    for y, w, turned in ((30.0, 2.7, 0.5), (31.6, 1.7, -0.3)):
        t = (y - top - 1.3) / (33.2 - top - 1.3)
        with at(m, 0.7 * t, y, -35.4 - 1.2 * t, turned, 0, 0.10):
            m.box([0, 0, 0.5], [2 * w, 0.45, 0.5], "craneyellow" if w > 2 else "oldwhite", bottom=True)
            m.tube([0, -0.1, 0], [0, -0.1, 0.6], 0.16, "ironwork", 5)
    m.lathe([4.9, top, -36.0], [(0.55, 0), (0.55, 0.6), (1.1, 1.1), (1.25, 1.8), (0.9, 2.6), (0.01, 2.95)], "oldwhite", 10)
    m.lathe([-4.6, top, -36.6], [(0.4, 0), (0.4, 0.8), (0.7, 1.0)], "ironwork", 8, cap="ironwork")
    with m.only(0, 2):
        with at(m, -4.6, top + 1.5, -36.4, 0.7, -0.6):    # a dish that has lost its star
            m.lathe([0, 0, 0], [(0.12, 0), (0.9, 0.28), (1.35, 0.75), (1.28, 0.76), (0.85, 0.36), (0.02, 0.16)], "oldwhite", 10)
    with m.only(0, 2):
        for x, z, high, a in ((-7.2, -31.4, 3.4, 0.5), (7.2, -38.2, 4.2, 0.1), (-6.8, -38.2, 3.8, -0.8)):
            m.tube([x, top, z], [x + a, top + high, z], 0.13, "ironwork", 4, thin=0.10)
    # The funnel, on the house of the engines.
    m.box([0, 13.3, -50.2], [8.6, 4.6, 6.4], "cabin", "roofgreen")
    ring = lambda y, grow: [[2.25 * grow * np.cos(t), y, -50.2 - 0.13 * (y - 15.6) + 2.75 * grow * np.sin(t)] for t in np.arange(14)[::-1] * TURN / 14]
    m.sheet([ring(15.5, 1.08), ring(16.2, 1.02), ring(19.4, 1.0)], "stackblue", True, coarse=(range(3), range(0, 14)))
    m.sheet([ring(19.4, 1.0), ring(22.2, 0.99)], "stackband", True, coarse=(range(2), range(0, 14)))
    m.sheet([ring(22.2, 0.99), ring(24.6, 0.98), ring(24.6, 1.09), ring(25.3, 1.09), ring(25.3, 0.88), ring(24.0, 0.86)], "soot", True, 30, coarse=(range(6), range(0, 14)))
    m.face(ring(24.0, 0.86), "hold")
    with m.only(0, 2):
        for x, z in ((-0.8, -50.6), (0.7, -51.6), (0.6, -49.9)):
            m.tube([x, 23.8, z - 0.9], [x, 26.3, z - 1.3], 0.42, "ironwork", 7)
            m.disc([x, 26.31, z - 1.3], UP, 0.32, "soot", 7)
    # Pipes that bring air below: two still stand.
    with m.only(0, 2):
        for x, z, y in ((3.3, -48.2, 15.6), (-3.3, -52.0, 15.6), (6.6, -45.9, 14.1), (-6.6, -46.0, 14.1)):
            m.lathe([x, y, z], [(0.42, 0), (0.42, 1.2), (0.85, 1.35), (0.85, 1.75), (0.3, 2.05)], "oldwhite", 8, cap="oldwhite")


def boat(m):
    """A boat of 8 m with its cover torn away at one end."""
    form = [(-4.0, 0.55, 0.50), (-2.9, 0.86, 0.80), (0.0, 1.0, 1.0), (2.4, 0.82, 0.85), (3.75, 0.25, 0.55), (4.0, 0.06, 0.40)]
    m.loft([[(1.45 * w * a, 0.90 * (1.4 + b * (0.9 + 0.5 * h)) - 1.3, z) for a, b in ((0, -1), (0.72, -0.62), (1, 0.25), (1, 0.6), (-1, 0.6), (-1, 0.25), (-0.72, -0.62))] for z, w, h in form], "boat", crease=50, coarse=(range(6), range(8)))
    m.loft([[(1.36 * w * a, 0.90 * (1.4 + 0.6 * (0.9 + 0.5 * h)) - 1.3 + b * 0.75, z) for a, b in ((1, 0), (0.5, 0.8), (0, 1), (-0.5, 0.8), (-1, 0))] for z, w, h in ((-3.9, 0.58, 0.5), (-2.9, 0.86, 0.80), (0.0, 1.0, 1.0), (1.4, 0.9, 0.9))], "oldwhite", crease=60, closed=False, coarse=(range(4), range(5)))


def boats(m):
    with m.one():
        for side in (1, -1):
            with m.only(0, 2):
                for z in (-42.6, -35.4):    # the arms that hold them
                    m.hose([[side * 8.0, 17.0, z], [side * 9.3, 19.6, z], [side * 10.2, 21.3, z], [side * 11.6, 21.6, z]], 0.24, "craneyellow", 5)
        with at(m, -10.9, 18.4, -39.0, 0, 0, 0.04):
            boat(m)
        for z in (-42.2, -35.8):
            m.tube([-11.3, 21.5, z], [-11.0, 19.0, z], 0.08, "ironwork", 4, ends=False)
        # The one to port hangs by one rope and beats against the side.
        m.tube([11.5, 21.5, -35.4], [11.8, 18.2, -35.7], 0.10, "ironwork", 4, ends=False)
        with at(m, 11.9, 15.1, -37.6, 0.10, -0.62, 0.22):
            boat(m)
        m.hose([[11.5, 21.5, -42.6], [11.7, 19.0, -42.5], [11.4, 17.0, -42.9]], 0.08, "ironwork", 4)


# ---- What else lies on the decks ----

def winch(m, x, y, z, turned=0.0):
    with m.one():
        with at(m, x, y, z, turned):
            with m.only(0, 2):
                m.box([0, 0.25, 0], [3.4, 0.5, 2.0], "ironwork")
                m.tube([-1.1, 1.1, 0], [1.0, 1.1, 0], 0.62, "seaweed", 9)
                for s in (-1.15, 1.05):
                    m.tube([s - 0.10, 1.1, 0], [s + 0.10, 1.1, 0], 0.98, "ironwork", 10)
                m.box([1.6, 1.0, 0], [0.8, 1.4, 1.3], "lidpaint")


def bitts(m, x, y, z):
    with m.one():
        with m.only(0, 2):
            for s in (-0.6, 0.6):
                m.lathe([x, y, z + s], [(0.34, 0), (0.30, 0.8), (0.42, 0.95)], "ironwork", 7, cap="ironwork")


def decks(m):
    # The bow: windlass with its chains, a mast with its lamp, hatch, bitts.
    for s in (-1, 1):
        winch(m, s * 3.2, FORE, 45.2, 0 if s > 0 else np.pi)
        m.hose([[s * 3.2, FORE + 1.5, 45.6], [s * 3.6, FORE + 0.5, 47.0], [s * 4.6, FORE + 0.1, 47.4]], 0.24, "ironwork", 5)
        bitts(m, s * 7.2, FORE, 41.5)
        bitts(m, s * 3.0, FORE, 50.5)
        bitts(m, s * 7.6, DECK, -53.2)
        bitts(m, s * 8.9, DECK, 35.6)
    m.lathe([0, FORE, 42.2], [(0.95, 0), (0.75, 0.9)], "oldwhite", 8, cap="ironwork")
    m.tube([0, FORE + 0.8, 42.2], [-0.9, 26.6, 41.0], 0.42, "oldwhite", 7, thin=0.18)
    m.box([-0.5, 21.6, 41.45], [5.6, 0.4, 0.4], "oldwhite", bottom=True)
    m.lathe([-0.45, 22.0, 41.5], [(0.4, 0), (1.05, 0.25), (1.05, 1.1)], "craneyellow", 8, cap="ironwork")
    with m.only(0, 2):
        m.tube([-0.85, 26.2, 41.0], [0, RAIL + 0.1, 55.3], 0.07, "ironwork", 4, ends=False)
        m.hose([[-2.9, 21.6, 41.4], [-3.4, 18.5, 41.2], [-3.0, 15.6, 41.8], [-4.2, 13.8, 42.4]], 0.08, "ironwork", 4)
    m.box([0, FORE + 0.35, 49.2], [1.9, 0.7, 1.9], "lidpaint")
    # The stern: winches, a heap of net, a bent staff without a flag.
    winch(m, -5.6, DECK, -53.0, np.pi / 2)
    winch(m, 5.4, DECK, -52.2, -np.pi / 2)
    railing(m, [[8.7, 11.3, -48], [8.5, 11.3, -55.7], [-8.5, 11.3, -55.7], [-8.7, 11.3, -48]], 1.2)
    m.tube([0, DECK, -55.3], [0.8, 15.4, -57.0], 0.13, "oldwhite", 5, thin=0.07)
    luck = np.random.default_rng(3)
    ring = lambda r, y: [[1.6 + np.cos(t) * r * k, DECK + y, -54.4 + np.sin(t) * r * 0.55 * k] for t, k in zip(np.arange(9)[::-1] * TURN / 9, luck.uniform(0.8, 1.2, 9))]
    m.sheet([ring(1.9, 0), ring(1.5, 0.6), ring(0.7, 0.95), ring(0.02, 1.0)], "seaweed", True, 40, coarse=(range(4), range(0, 9)))
    # Between the house and the first bay, and along the sides: drums and boxes that the sea has pushed together.
    with m.only(0, 2):
        for x, z, lying in ((7.2, -29.8, 0), (8.0, -30.4, 0), (6.1, -30.2, 1), (-8.2, 35.4, 0), (-7.6, 37.3, 1), (7.4, 37.4, 1), (6.6, 37.9, 0)):
            with at(m, x, DECK + (0.42 if lying else 0), z, x * 3.1, np.pi / 2 if lying else 0):
                m.lathe([0, -0.7 if lying else 0, 0], [(0.42, 0), (0.42, 1.25)], "redlead" if (x + z) % 2 > 1 else "stackblue", 8, cap="ironwork")
    m.box([-6.0, DECK + 0.9, -29.9], [3.2, 1.8, 1.9], "lidpaint", bevel=0.1)
    # Weed that the storm has hung over everything.
    with m.only(0, 2):
        for side, z, y, wide, long in ((1, 52.6, RAIL, 1.5, 3.6), (-1, 52.0, RAIL, 1.3, 3.2), (1, -18.0, 11.3, 1.5, 4.4), (1, -8.0, 11.3, 2.0, 3.6), (-1, 22.5, 11.3, 2.6, 4.2), (1, 2.5, 11.3, 1.3, 2.6), (-1, -29.6, 11.3, 1.8, 3.8)):
            flip = np.array([side, 1, 1])
            cols = [k * wide / 4 for k in range(-2, 3)][::-side]
            ends = luck.uniform(0.45, 1.0, 5)
            rows = [[(skin(max(y - long * t * e, 2), z + c * (1 - 0.35 * t)) + outside(9, z) * (0.34 - 0.18 * t)) * flip for c, e in zip(cols, ends)] for t in (1, 0.5, 0.05)]
            rows.append([(skin(y, z + c) + [-0.6, 0.32, 0]) * flip for c in cols])
            m.sheet(rows, "seaweed", crease=60, coarse=(range(4), range(5)))


def names(m):
    """An old name, on both sides of the bow and across the stern."""
    old, high = (0.86, 0.82, 0.68), 2.3
    for side in (1, -1):
        flip = np.array([side, 1, 1])
        a, b = skin(12.3, 41.0) * flip, skin(12.3, 49.5) * flip
        along = unit((a - b) * side)
        way = np.cross(along, UP)
        m.write("MARIGOLD", (a + b) / 2 + [0, 0.35, 0.4], way, [0, 1, 0], high, old, 0.88, depth=1.8)
        m.marks[-1] |= dict(on="hullside", whole=True)
    m.write("MARIGOLD", [0, 8.1, -56], [0, 0, -1], [0, 1, 0], 2.1, old, 0.88, depth=0.5)
    m.marks[-1] |= dict(on="hullside", whole=True)


def ghost_ship():
    """An old freighter that nobody steers: 28 m here, 112 m in the game."""
    m = Quarter(2048, 401)
    m.dusty = False
    hull(m)
    tear(m, 5.6, 27.5, 3.6, 1.7)
    with m.one(), m.only(0, 2):
        anchors(m)
    for part in (cargo, cranes, house, boats, decks):
        with m.one():
            part(m)
    names(m)
    return m


MODELS = {"ghost-ship": (ghost_ship, "scenery")}
