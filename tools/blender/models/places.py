"""The places that everybody can take: they belong to the coast and to nobody. Each is one thing from a harbour, very large: a derrick
over the sea, a lighthouse with a turning stripe, a heart, the sign of the radio, a cannon from the days of sails. Rust, lime and old
stone. The colour of the holder lies in large fields on them; without a holder these are pale."""
import numpy as np

import paints
from kit import Forge
from make_models import lattice, lines, noise, smooth, unit
from nato import big, cut, rim
from nato_defences import around, at, ball, bar
from model_parts import ring
import details as d
import gear
import kit
import yard as y_

PI = np.pi


# ---- Paints of their own ----

def lime(s):
    """White lime on old walls: rain has run down over it, and the stone looks through."""
    wall = 1 - np.abs(s.N[1])
    run = smooth(0.50, 0.78, noise(s.P * [1, 0.07, 1], 0.45, 301)) * wall * 0.26
    bare = (smooth(0.62, 0.70, noise(s.P, 0.9, 302, 4)) * 0.5)[..., None]
    colour = np.array([0.90, 0.88, 0.81]) * (0.92 + 0.14 * noise(s.P, 0.9, 303))[..., None] * (1 - run)[..., None]
    return colour * (1 - bare) + np.array([0.58, 0.52, 0.42]) * bare, 0.93, 0.0, 0, -0.012 * bare[..., 0]


def rusty(s):
    """The orange of buoys on old steel, with rust where the paint has gone."""
    n = smooth(0.52, 0.64, noise(s.P, 0.7, 304, 4))[..., None]
    return np.array([0.88, 0.40, 0.075]) * (0.86 + 0.24 * noise(s.P, 0.4, 305))[..., None] * (1 - n) + np.array([0.42, 0.17, 0.05]) * n, 0.85, 0.05, 0.03 * (1 - n[..., 0]), 0


def pile(s):
    """A leg in the sea: orange above, rust, then weed and shells where the water stands."""
    colour, rough, metal, glow, _ = rusty(s)
    high = s.P[..., 1] + (noise(s.P, 0.5, 306) - 0.5) * 1.2
    weed, spots = smooth(2.7, 1.9, high)[..., None], noise(s.P, 0.18, 307)[..., None]
    colour = colour * (1 - weed) + np.array([0.12, 0.17, 0.045]) * (0.5 + 1.1 * spots) * weed
    shell = (smooth(0.66, 0.74, spots[..., 0]) * weed[..., 0])[..., None]
    return colour * (1 - shell) + 0.45 * shell, 0.9, 0.05, glow * (1 - weed[..., 0]), 0


def fortstone(s):
    """Blocks of an old fort, grey and brown, so that they stand well beside every kind of wall."""
    row = np.floor(s.b / 0.50)
    a = s.a + (row % 2) * 0.55
    joint = np.maximum(lines(a, 1.10, 0.06), lines(s.b, 0.50, 0.06)) * (s.high > 0.35)
    block = lattice(np.stack([np.floor(a / 1.10 + 0.5), row, row * 0 + 8], -1), 308)
    moss = smooth(0.58, 0.80, noise(s.P, 0.9, 309))[..., None] * 0.4
    colour = np.array([0.60, 0.565, 0.49]) * (0.80 + 0.30 * block)[..., None] * (0.86 + 0.26 * noise(s.P, 0.35, 310))[..., None]
    colour = colour * (1 - moss) + np.array([0.32, 0.36, 0.20]) * moss
    return colour * (1 - 0.45 * joint)[..., None], 0.95, 0.0, 0, -0.03 * joint


def searock(s):
    """Wet rock, dark at the foot and dry above."""
    dry = smooth(0.1, 1.1, s.P[..., 1])[..., None]
    n = noise(s.P, 0.6, 311, 4)[..., None]
    return (np.array([0.20, 0.21, 0.20]) * (1 - dry) + np.array([0.52, 0.49, 0.43]) * dry) * (0.66 + 0.60 * n), 0.9, 0.0, 0, 0.05 * n[..., 0]


def verdigris(s):
    """Bronze that has stood in the wind of the sea: green, with bare metal where hands and rain have rubbed it."""
    n = smooth(0.26, 0.50, noise(s.P, 0.55, 312, 4))[..., None]
    return np.array([0.10, 0.50, 0.38]) * (0.85 + 0.35 * noise(s.P, 0.3, 313))[..., None] * n + np.array([0.60, 0.35, 0.09]) * (1 - n), 0.55, 0.30, 0.02, 0


def canvas_team(s):
    """Thick cloth in the colour of the side, with seams and soft folds."""
    seam = lines(s.a, 1.6, 0.06)
    return np.array([0.86, 0.86, 0.86]) * (0.86 + 0.20 * noise(s.P, 0.9, 314))[..., None] * (1 - 0.22 * seam)[..., None], 0.95, 0.0, 0, 0.01 * noise(s.P, 0.4, 315)


def fresnel(s):
    """The lens of a lighthouse: rings of glass around a warm light."""
    ring_ = 0.5 + 0.5 * np.cos(s.b / 0.36 * 2 * PI)
    return np.array([1.0, 0.66, 0.22]) * (0.62 + 0.38 * ring_)[..., None] + np.array([0.0, 0.16, 0.22]) * ring_[..., None], 0.15, 0.1, 0.55 + 0.15 * ring_, 0


def bull(s):
    """The middle of the lens, through which the beam goes."""
    return np.broadcast_to(np.array([1.0, 0.95, 0.76]), s.P.shape), 0.1, 0.0, 0.95, 0


def fire(s):
    up = (s.b / np.maximum(s.high, 0.01))[..., None]
    n = noise(s.P * [1, 0.5, 1], 0.5, 316)[..., None]
    return np.array([1.0, 0.62, 0.10]) * (1 - up) + np.array([1.0, 0.26, 0.02]) * up * (0.8 + 0.4 * n), 0.9, 0.0, 0.85, 0


def lit_heart(s):
    """The line of lamps around the heart."""
    lamp = smooth(0.30, 0.16, np.abs((s.a / 0.62) % 1 - 0.5))
    return np.array([1.0, 0.86, 0.66]) * (0.70 + 0.30 * lamp)[..., None], 0.4, 0.0, 0.20 + 0.45 * lamp, 0


def meadow(s):
    """The green of the sign of the hospital, as a painted ground."""
    return np.array([0.035, 0.36, 0.16]) * (0.84 + 0.30 * noise(s.P, 0.9, 317))[..., None], 0.95, 0.0, 0.04, 0


def tar(s):
    return np.array([0.045, 0.042, 0.040]) * (0.8 + 0.5 * noise(s.P, 0.5, 318))[..., None], 0.35, 0.1, 0, 0


def buoy(s):
    """The same orange, for plates that the game takes for paint."""
    return rusty(s)


def cabinwhite(s):
    """White of cabins and barrels, yellow from salt and sun."""
    return np.array([0.86, 0.84, 0.77]) * (0.92 + 0.14 * noise(s.P, 0.9, 303))[..., None], 0.6, 0.0, 0, 0


kit.MADE |= dict(fire=5)
for _paint in (buoy, cabinwhite, lime, rusty, pile, fortstone, searock, verdigris, canvas_team, fresnel, bull, fire, lit_heart, meadow, tar):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"lime", "fortstone", "canvas_team"}
paints.SOFT |= {"fresnel", "bull", "fire", "lit_heart", "meadow", "tar"}


# ---- Shapes that come again ----

def tower(m, y0, y1, half0, half1, bays, material, thick, name, second=None):
    """Four legs that lean inwards, and crossed braces. From far it has fewer and thicker ones. second: every other bay has this paint."""
    at_ = lambda y: half0 + (half1 - half0) * (y - y0) / (y1 - y0)
    for first, last, count, grow in ((0, 1, bays, 1.0), (2, 2, bays, 1.25), (3, 3, max(2, bays // 2), 1.5)):
        steps = np.linspace(y0, y1, count + 1)
        with m.only(first, last):
            for k, (a, b) in enumerate(zip(steps, steps[1:])):
                paint = second if second and k * bays // count % 2 else material
                for n in around(m, 4):
                    with m.same(f"{name} {first} {k}"):
                        m.tube([at_(a), a, at_(a)], [at_(b), b, at_(b)], thick * grow, paint, 4, False, ends=False)
                        m.tube([-at_(a), a, at_(a)], [at_(b), b, at_(b)], thick * 0.55 * grow, paint, 4, False, ends=False)
                        if first < 3:
                            m.tube([at_(a), a, at_(a)], [-at_(b), b, at_(b)], thick * 0.55 * grow, paint, 4, False, ends=False)
                            m.tube([-at_(b), b, at_(b)], [at_(b), b, at_(b)], thick * 0.55 * grow, paint, 4, False, ends=False)


def cottage(m, wide, deep, eave, ridge, wall, roof, name):
    """A small house with its ridge along x. It stands on y = 0."""
    w, d = wide / 2, deep / 2
    m.box([0, eave / 2, 0], [wide, eave, deep], wall)
    for s in (-1, 1):
        with m.same(f"{name} gable {s}"):
            m.face([[s * w, eave, s * d], [s * w, eave, -s * d], [s * w, ridge, 0]], wall)
        o, y = 0.28, eave - 0.28 * (ridge - eave) / d
        with m.same(f"{name} roof"):
            m.solid([[[-s * (w + o), y + h, s * (d + o)], [s * (w + o), y + h, s * (d + o)], [s * (w + o), ridge + h, 0], [-s * (w + o), ridge + h, 0]][::1 if h else -1] for h in (0.14, 0)], roof)
            m.face([[-s * (w + o), y, s * (d + o)], [s * (w + o), y, s * (d + o)], [s * (w + o), y + 0.14, s * (d + o)], [-s * (w + o), y + 0.14, s * (d + o)]], roof)


# ---- Oil Rig ----

def drop():
    """The picture of a drop of oil."""
    y, x = np.mgrid[1:-1:128j, -1:1:128j]
    round_ = np.hypot(x, y + 0.35) < 0.60
    return (round_ | ((y > -0.05) & (np.abs(x) < 0.56 * (0.95 - y).clip(0) ** 1.25))).astype(float)[::-1]


def oil_rig():
    """A derrick as high as a house of eight floors, on a deck in the colour of its holder over the sea. The gas burns on a long arm, one barrel says what it is all
    for, and around them is what a crew out at sea lives with: a cabin of two floors, a crane, a boat to get away, pipes, valves."""
    m = Forge(1024, 301)
    m.lighter = True
    m.told, m.stood, m.foot, m.sea, m.clean, m.gain = True, True, 0.0, True, 0.45, 1.06
    for n in around(m, 4):
        with m.same("leg"):
            m.tube([3.72, 0, 3.72], [3.35, 4.7, 3.35], 0.60, "pile", 10, ends=False)
            m.lathe([3.72, 0, 3.72], [(1.05, 0), (0.95, 0.45), (0.62, 0.60)], "pile", 10)
            with m.only(0, 2):    # sleeves where the braces are welded on, and a wide one below the deck
                m.tube([3.61, 1.35, 3.61], [3.58, 1.75, 3.58], 0.69, "pile", 10), m.tube([3.40, 4.05, 3.40], [3.36, 4.56, 3.36], 0.80, "buoy", 10)
        with m.only(0, 2), m.same("brace"):
            m.tube([-3.6, 0.9, 3.6], [3.4, 4.3, 3.4], 0.17, "pile", 5, ends=False)
            m.tube([3.6, 0.9, 3.6], [-3.4, 4.3, 3.4], 0.17, "pile", 5, ends=False)
        with m.only(0, 2), m.same("girder"):    # the beams that carry the deck
            m.box([0, 4.34, 3.55], [6.4, 0.42, 0.34], "buoy", bottom=True, bevel=0.03)
            for x in np.linspace(-2.7, 2.7, 5): m.box([x, 4.50, 4.14], [0.16, 0.42, 1.0], "gun", bottom=True, bevel=0.02)
    # The deck.
    deck = cut(-4.72, 4.72, -4.72, 4.72, 1.1)
    m.slab(deck, 4.55, 5.35, "buoy", "team", bottom=True, bevel=0.06)
    rim(m, deck, 0.26, 5.20, 5.80, 5.35, "buoy", "buoy", "buoy", 0.04)
    # The derrick: its feet stand apart, and high up it is narrow.
    x, z = DERRICK
    with at(m, x, 0, z):
        tower(m, 5.3, 23.4, 1.95, 0.55, 6, "buoy", 0.27, "derrick")
        m.box([0, 23.55, 0], [2.1, 0.55, 2.1], "cabinwhite", "team", bottom=True, bevel=0.05)
        m.box([0, 24.40, 0], [1.05, 1.2, 1.05], "buoy", bottom=True, taper=(0.6, 0.6), bevel=0.05)
        # The house of the drillers hangs between its legs.
        m.box([0, 11.0, 0], [2.95, 1.7, 2.95], "cabinwhite", "team", bottom=True, taper=(0.93, 0.93), bevel=0.05)
        with m.only(0, 2):
            m.tube([0, 5.7, 0], [0, 23.4, 0], 0.20, "tar", 5, ends=False)
        _derrick_gear(m)
    # The barrel, with its two rolled rings and the lid inside a rim.
    big(m, [2.75, 5.35, 2.75], [(1.42, 0), (1.42, 1.05), (1.56, 1.12), (1.56, 1.30), (1.42, 1.37), (1.42, 2.15), (1.56, 2.22), (1.56, 2.40), (1.42, 2.47), (1.42, 3.30), (1.56, 3.36), (1.56, 3.56), (1.36, 3.58), (1.34, 3.42), (0, 3.42)],
        ["cabinwhite", "buoy", "buoy", "buoy", "team", "buoy", "buoy", "buoy", "cabinwhite", "buoy", "buoy", "buoy", "shadow", "team"], 22, None, (0, 1, 3, 4, 5, 7, 8, 9, 11, 13, 14), (0, 4, 5, 11, 14))
    for t in (0.0, PI / 2, PI, 1.5 * PI):
        m.write(drop(), [2.75 + 1.43 * np.sin(t), 7.11, 2.75 + 1.43 * np.cos(t)], [np.sin(t), 0, np.cos(t)], [0, 1, 0], 0.72, (0.04, 0.038, 0.036), 1.0, 0.3)
    _flare(m)
    _rig_deck(m)
    _rig_below(m)
    # What turns: the table of the drill.
    m.part = 3
    m.lathe([x, 5.35, z], [(1.25, 0), (1.35, 0.12), (1.35, 0.40), (0.5, 0.46)], ["tar", "cabinwhite", "cabinwhite"], 12, cap="tar")
    with m.only(0, 2):
        for t in np.arange(4) * PI / 2: m.box([x + 0.8 * np.sin(t), 5.86, z + 0.8 * np.cos(t)], [0.34, 0.16, 0.34], "buoy", bevel=0.02)
    m.part = 0
    return m


def _flare(m):
    """The arm of the flame: three tubes with struts between them lean out over the sea, and at the end of them is a burner that has seen much fire."""
    foot, top = np.array([3.4, 5.3, -2.4]), np.array([4.05, 14.0, -2.6])
    legs = [np.array([np.sin(t), 0, np.cos(t)]) for t in np.arange(3) * 2 * PI / 3 + 0.3]
    at_ = lambda k, u: foot + (top - foot) * u + legs[k % 3] * (0.58 - 0.36 * u)
    for k in range(3):
        m.tube(at_(k, 0), at_(k, 1), 0.11, "buoy", 6, ends=False)
        with m.only(0, 2), m.thin():
            for j in range(6):
                m.tube(at_(k, j / 6), at_(k + 1, (j + 1) / 6), 0.05, "buoy", 4, ends=False)
                if j: m.tube(at_(k, j / 6), at_(k + 1, j / 6), 0.05, "buoy", 4, ends=False)
    m.tube(foot, top, 0.15, "tar", 6, ends=False)
    m.tube([0.4, 13.0, -1.2], [3.85, 13.0, -2.5], 0.10, "tar", 5, ends=False)
    with m.only(0, 2):
        m.hose([[0.55, 8.1, -1.2], [2.2, 7.5, -1.9], [3.5, 8.4, -2.45]], 0.05, "tar", 5)
        m.lathe([4.05, 13.35, -2.6], [(0.95, 0), (1.05, 0.10), (0.35, 0.16)], "scorched", 10)
    m.lathe([4.05, 13.8, -2.6], [(0.30, 0), (0.62, 0.35), (0.62, 0.75)], "scorched", 9, cap="fire")
    with m.only(0, 1):
        for t in np.arange(6) * PI / 3: m.tube([4.05 + 0.62 * np.sin(t), 14.3, -2.6 + 0.62 * np.cos(t)], [4.05 + 0.80 * np.sin(t), 14.9, -2.6 + 0.80 * np.cos(t)], 0.05, "scorched", 4)
    # One great tongue and four small ones that lean away from it. The game lets them lick: building_life.gdshaderinc.
    for one, last, sides, more in ((0, 1, 10, 4), (2, 3, 7, 2)):
        with m.only(one, last), m.whole():
            m.lathe([4.05, 14.5, -2.6], [(0.50, 0), (0.98, 0.75), (0.90, 1.6), (0.56, 2.9), (0.24, 4.1), (0.0, 5.1)], "fire", sides)
            for k in range(more):
                t = k * 2 * PI / more + 0.5
                way, high = np.array([np.sin(t), 0, np.cos(t)]), (2.5, 3.3, 2.1, 2.9)[k]
                rows = [[np.array([4.05, 14.45, -2.6]) + way * (0.42 + out * 0.62) + [r * np.cos(a), high * up, r * np.sin(a)] for a in np.linspace(2 * PI, 0, 6)[:-1]] for up, r, out in ((0, 0.34, 0), (0.25, 0.50, 0.28), (0.55, 0.36, 0.62), (0.8, 0.16, 0.72), (1.0, 0.02, 0.60))]
                m.sheet(rows, "fire", True, 80, coarse=(range(5), range(5)))


def _derrick_gear(m):
    """In the derrick, whose middle is the middle of the place: a balcony high up, the ladder to it, windows for the house, wheels at the top."""
    half = lambda y: 1.95 - 1.40 * (y - 5.3) / 18.1
    # The balcony of the one who stands the pipes up.
    y = 17.7
    m.box([0, y, 0.55], [2.9, 0.16, 3.1], "buoy", "cabinwhite", bottom=True, bevel=0.03)
    y_.railing(m, [[1.40, y + 0.08, -0.90], [1.40, y + 0.08, 2.04], [-1.40, y + 0.08, 2.04], [-1.40, y + 0.08, -0.90]], 1.05, "buoy", 0.95, 2)
    with m.only(0, 2):
        for s in (-1, 1): m.tube([s * 0.95, y - 0.05, 1.95], [s * 0.95, y - 1.5, half(y - 1.5)], 0.07, "buoy", 5)
        m.box([-0.75, y + 0.55, 1.35], [0.9, 0.95, 0.9], "cabinwhite", "team", bevel=0.03)    # a hut against the wind
    for s in (-1, 1): m.stain("rust", [s * 1.0, y - 0.2, 1.9], 1.4, 0.5)
    # The ladder on the back, in its cage.
    with m.only(0, 1), m.thin():
        foot, top = np.array([0.9, 5.4, -half(5.4) - 0.34]), np.array([0.25, 23.3, -half(23.3) - 0.34])
        side = np.array([0.24, 0, 0])
        for s in (-1, 1): m.tube(foot + side * s, top + side * s, 0.035, "gun", 4)
        for t in np.linspace(0.02, 0.98, 34): m.tube(foot + (top - foot) * t - side, foot + (top - foot) * t + side, 0.022, "gun", 3, ends=False)
    with m.only(0, 0), m.thin():
        for t in np.linspace(0.14, 0.97, 15): m.hose([foot + (top - foot) * t + [0.36 * np.cos(a), 0, -0.55 * np.sin(a)] for a in np.linspace(0, PI, 6)], 0.022, "gun", 4)
    # The house that goes up and down: windows on three sides, a rail on its roof, hooks.
    with m.only(0, 2):
        for t in (0, PI / 2, PI, 1.5 * PI):
            c, s = np.cos(t), np.sin(t)
            p = lambda a, b, o: [a * c + o * s, b, -a * s + o * c]
            m.face([p(-0.95, 10.72, 1.475), p(0.95, 10.72, 1.475), p(0.95, 11.16, 1.450), p(-0.95, 11.16, 1.450)], "homely")
            for a in (-1.02, -0.34, 0.34, 1.02): m.tube(p(a, 10.66, 1.49), p(a, 11.2, 1.47), 0.04, "gun", 4, False)
    # The great wheels at the top, over which the ropes run, and a lamp against aircraft.
    with m.only(0, 2):
        for s in (-0.22, 0.22): m.tube([s - 0.07, 23.05, 0], [s + 0.07, 23.05, 0], 0.42, "gun", 12)
        m.tube([0, 25.0, 0], [0, 25.55, 0], 0.05, "gun", 4), m.lathe([0, 25.5, 0], [(0.14, 0), (0.14, 0.22), (0.04, 0.30)], "lantern", 7)
    with m.only(0, 1), m.thin():
        for a in (-0.30, -0.12, 0.12, 0.30): m.tube([a, 11.85, 0.0], [a * 0.9, 23.0, 0.35], 0.018, "gun", 3, ends=False)
    for n in range(4):
        t = n * PI / 2
        for h in (8.3, 11.3, 14.3): m.stain("rust", [half(h) * (1 if n % 2 else -1), h, half(h) * (1 if n > 1 else -1)], 2.0, 0.4)


def _rig_deck(m):
    """Cabin, crane, boat, pipes and valves. The crew walks along x = 2.4 and x = -3.6: LifeView.Decks.cs."""
    g = 5.35
    # The cabin: two floors with windows, a stair outside, and on its roof what talks to the land.
    x, z = -2.85, 2.95
    m.box([x, g + 1.05, z], [2.5, 2.1, 2.2], "cabinwhite", bevel=0.05)
    m.box([x, g + 2.17, z], [2.72, 0.16, 2.42], "buoy", bottom=True, bevel=0.03)
    m.box([x - 0.12, g + 3.20, z], [2.2, 1.9, 2.1], "cabinwhite", bevel=0.05)
    m.box([x - 0.12, g + 4.24, z], [2.56, 0.20, 2.42], "buoy", "team", bottom=True, bevel=0.03)
    for y in (g + 0.85, g + 2.75):
        for a in (-0.62, 0.42):
            y_.deep_window(m, [x + a, y, z + (1.10 if y < 8 else 1.05)], [0, 0, 1], 0.62, 0.66, "gun", "homely", "buoy", (1, 0), False)
        y_.deep_window(m, [x - (1.25 if y < 8 else 1.22), y, z - 0.1], [-1, 0, 0], 0.95, 0.66, "gun", "homely", "buoy", (2, 0), False)
    y_.door(m, [x + 0.55, g, z - 1.10], [0, 0, -1], 0.75, 1.7, "buoy", "gun")
    y_.door(m, [x + 0.98, g + 2.25, z - 0.35], [1, 0, 0], 0.66, 1.6, "buoy", "gun", False)
    y_.stair(m, [x + 1.62, g, z + 1.05], [x + 1.62, g + 2.2, z - 0.55], [1, 0, 0], 0.62, "buoy", "gun")
    y_.cooler(m, [x - 0.1, g + 3.5, z - 1.05], [0, 0, -1], 0.7, 0.55)
    y_.railing(m, [[x - 1.3, g + 4.34, z + 1.1], [x + 1.05, g + 4.34, z + 1.1], [x + 1.05, g + 4.34, z - 1.1], [x - 1.3, g + 4.34, z - 1.1], [x - 1.3, g + 4.34, z + 1.1]], 0.7, "buoy", 1.2, 1)
    y_.lattice_mast(m, x - 0.9, g + 4.34, z + 0.7, 3.4, 0.55, "buoy", 2)
    y_.dish(m, x + 0.5, g + 4.34, z + 0.45, 0.62, 0.6)
    with m.only(0, 2): m.hose([[x - 0.55, g + 4.3, z - 0.55], [x - 0.55, g + 4.95, z - 0.55], [x - 0.55, g + 5.05, z - 0.85]], 0.13, "scorched", 7)
    for a in (-1.1, 0.1, 1.0): m.stain("rust", [x + a, g + 2.1, z + 1.12], 1.6, 0.4), m.stain("rust", [x + a, g + 4.1, z + 1.07], 1.5, 0.35)
    for a in (-0.8, 0.7): m.stain("rust", [x - 1.25, g + 2.1, z + a], 1.7, 0.4)
    # The crane: a column with a glass cab, and an arm that holds a crate over the sea.
    x, z = 4.0, -0.35
    m.lathe([x, g, z], [(0.62, 0), (0.52, 0.16), (0.42, 0.28), (0.42, 2.6), (0.66, 2.75), (0.66, 3.0)], ["gun", "gun", "buoy", "gun", "gun"], 12, cap="gun")
    m.box([x - 0.05, g + 3.62, z - 0.35], [1.15, 1.25, 1.5], "buoy", "team", bottom=True, bevel=0.05)
    with m.only(0, 2):
        m.face([[x - 0.52, g + 3.45, z + 0.41], [x + 0.42, g + 3.45, z + 0.41], [x + 0.42, g + 4.10, z + 0.41], [x - 0.52, g + 4.10, z + 0.41]], "homely")
        m.face([[x - 0.635, g + 3.45, z - 0.5], [x - 0.635, g + 3.45, z + 0.3], [x - 0.635, g + 4.10, z + 0.3], [x - 0.635, g + 4.10, z - 0.5]], "homely")
        m.box([x - 0.05, g + 3.55, z - 1.30], [0.95, 0.85, 0.5], "gun", bevel=0.04, bottom=True)
    a, b = np.array([x, g + 3.5, z + 0.5]), np.array([x - 0.15, g + 7.4, z + 5.0])
    along = unit(b - a)
    across, over = np.array([1.0, 0, 0]), unit(np.cross(along, [1.0, 0, 0]))
    corner = lambda k, u: a + (b - a) * u + (across * (1, -1, -1, 1)[k % 4] + over * (1, 1, -1, -1)[k % 4]) * 0.30 * (1 - 0.55 * abs(u - 0.35) / 0.65)
    for k in range(4):
        m.tube(corner(k, 0), corner(k, 0.35), 0.07, "buoy", 4, False, ends=False), m.tube(corner(k, 0.35), corner(k, 1), 0.07, "buoy", 4, False, ends=False)
        with m.only(0, 2), m.thin():
            for j in range(7): m.tube(corner(k, j / 7), corner(k + 1, (j + 1) / 7), 0.032, "buoy", 3, ends=False)
    m.box(b, [0.34, 0.34, 0.5], "gun", bottom=True)
    with m.only(0, 2), m.thin():
        m.tube([x - 0.3, g + 4.2, z - 1.0], b + [0, 0.15, 0], 0.024, "gun", 3, ends=False), m.tube([x + 0.2, g + 4.2, z - 1.0], b + [0, 0.15, 0], 0.024, "gun", 3, ends=False)
    hook = b - [0, 2.55, 0]
    with m.only(0, 2):
        m.tube(b, hook, 0.03, "gun", 4, ends=False), m.box(hook, [0.22, 0.34, 0.22], "yellow", bottom=True, bevel=0.03)
        for s in (-1, 1):
            for q in (-1, 1): m.tube(hook, hook + [s * 0.55, -1.0, q * 0.38], 0.016, "rope", 3, ends=False)
    y_.crate(m, hook[0], hook[1] - 1.72, hook[2], (1.15, 0.75, 0.8), 0.0)
    m.stain("rust", [x, g + 2.6, z], 2.2, 0.8), m.stain("oil", [x - 0.5, g, z + 0.5], 0.8)
    # The boat to get away with, closed like an egg, in its two irons.
    rows = [[[-4.45 + r * 0.56 * np.cos(t), 6.55 + 0.05 + r * 0.58 * np.sin(t), -0.9 + q] for t in np.linspace(0, 2 * PI, 11)[:-1]] for q, r in ((-1.55, 0.05), (-1.35, 0.55), (-0.85, 0.92), (0, 1.0), (0.85, 0.92), (1.35, 0.55), (1.55, 0.05))]
    m.loft(rows, "orange", crease=60)
    with m.only(0, 2):
        m.box([-4.45, 7.15, -0.55], [0.62, 0.34, 0.7], "orange", bevel=0.06), m.box([-4.45, 7.18, -0.55], [0.64, 0.16, 0.5], "glass", bottom=True)
        m.tube([-4.45, 6.5, -2.3], [-4.45, 6.5, 0.5], 0.06, "cabinwhite", 5)
        for z_ in (-1.95, 0.15):
            m.hose([[-4.45 + 0.35, g, z_], [-4.45 + 0.55, 6.5, z_], [-4.45 + 0.35, 7.55, z_], [-4.45 - 0.05, 7.75, z_]], 0.085, "buoy", 6)
            m.tube([-4.5, 7.72, z_], [-4.45, 7.0, z_], 0.025, "gun", 3, ends=False)
    # Pipes for the drill lie ready at the back.
    for row, count in enumerate((7, 6, 4)):
        for k in range(count):
            with m.only(0, 2 if row == 2 or k in (0, count - 1) else 1), m.same("drill pipe"):
                m.tube([-2.95 + 0.06 * ((k * 7 + row) % 3), g + 0.20 + 0.22 * row, -4.38 + 0.125 * row + 0.25 * k * 0.55], [1.75 + 0.06 * ((k * 7 + row) % 3), g + 0.20 + 0.22 * row, -4.38 + 0.125 * row + 0.25 * k * 0.55], 0.085, "shadow", 6)
    with m.only(0, 2):
        for x_ in (-2.5, -0.6, 1.3):
            m.box([x_, g + 0.06, -3.95], [0.14, 0.12, 1.1], "gun")
            for z_ in (-4.48, -3.42): m.box([x_, g + 0.42, z_], [0.10, 0.84, 0.10], "yellow", bevel=0.01)
    m.stain("rust", [-0.5, g + 0.5, -3.9], 0.7, 2.5), m.stain("oil", [0.4, g, -3.3], 0.9)
    # Valves at the front: all of the oil goes through here, from the drill to the barrel.
    with m.only(0, 2):
        for k, z_ in enumerate((3.25, 3.85)):
            m.hose([[-0.85, g + 0.35, 1.2], [-0.85 + 0.25 * k, g + 0.35, 2.4], [-0.7 + 0.25 * k, g + 0.35, z_], [1.5, g + 0.35, z_ - 0.2]], 0.15, "tar", 7)
        m.box([0.2, g + 0.14, 3.5], [1.5, 0.28, 1.25], "gun", bevel=0.03)
    with m.only(0, 1):
        for x_, z_ in ((-0.15, 3.21), (0.65, 3.12), (-0.15, 3.80), (0.65, 3.73)):
            m.tube([x_, g + 0.3, z_], [x_, g + 0.92, z_], 0.055, "gun", 6)
            m.hose([[x_ + 0.21 * np.cos(t), g + 0.92, z_ + 0.21 * np.sin(t)] for t in np.linspace(0, 2 * PI, 11)], 0.03, "red", 5)
            m.tube([x_ - 0.21, g + 0.92, z_], [x_ + 0.21, g + 0.92, z_], 0.022, "red", 4), m.tube([x_ - 0.10, g + 0.35, z_], [x_ + 0.10, g + 0.35, z_], 0.22, "gun", 9)
    m.stain("oil", [0.3, g, 2.6], 1.1), m.stain("oil", [0.9, g, 3.9], 0.7)
    # The lid of the barrel: a small one in it, a gauge, and what ran over.
    x, z, top = 2.75, 2.75, g + 3.42
    with m.only(0, 2):
        m.lathe([x - 0.45, top, z - 0.35], [(0.36, 0), (0.36, 0.14), (0.28, 0.20)], "gun", 10, cap="buoy")
        m.hose([[x + 0.55, top, z - 0.5], [x + 0.55, top + 0.45, z - 0.5], [x + 0.95, top + 0.5, z - 1.1], [x + 1.0, top - 0.4, z - 1.50], [x + 1.0, g, z - 1.52]], 0.12, "tar", 7)
    y_.gear.ladder(m, [x - 1.60, g + 0.05, z + 0.0], [x - 1.60, g + 3.5, z + 0.0], [-1, 0, 0], 0.42, 9, 0.16)
    for t in (0.5, 1.9, 2.6, 4.2, 5.3): m.stain("tar", [x + 1.45 * np.sin(t), g + 3.25, z + 1.45 * np.cos(t)], 1.0 + 0.5 * np.sin(t * 5), 0.24), m.stain("rust", [x + 1.5 * np.sin(t + 0.5), g + 2.2, z + 1.5 * np.cos(t + 0.5)], 1.6, 0.4)
    # A rail all around, but where the crane and the boat go out.
    y_.railing(m, [[-1.3, 5.8, 4.58], [3.6, 5.8, 4.58], [4.58, 5.8, 3.6], [4.58, 5.8, 0.9]], 0.75, "buoy", 1.2, 2)
    y_.railing(m, [[4.58, 5.8, -3.3], [4.58, 5.8, -3.6], [3.6, 5.8, -4.58], [-3.6, 5.8, -4.58], [-4.58, 5.8, -3.6], [-4.58, 5.8, -2.8]], 0.75, "buoy", 1.2, 2)
    for x_, z_, paint in ((3.0, -4.0, "drum_blue"), (3.55, -3.75, "drum_ochre"), (-4.2, 1.35, "drum_green")): y_.barrel(m, x_, g, z_, paint)
    y_.manhole(m, 1.5, g, 0.6), m.stain("rust", [1.5, g, 0.6], 0.5, 0.6)
    for t in np.linspace(-3.4, 3.4, 6):
        for s in (-1, 1): m.stain("rust", [t, 5.2, s * 4.72], 0.7, 0.5), m.stain("rust", [s * 4.72, 5.2, t], 0.7, 0.5)
    y_.poster(m, "hot", [2.35, 5.05, -4.73], [0, 0, -1], 0.55, False), y_.poster(m, "lift", [4.73, 5.05, 1.2], [1, 0, 0], 0.55, False), y_.poster(m, "fuel", [0.9, 5.05, 4.73], [0, 0, 1], 0.55, False)


def _rig_below(m):
    """Between the deck and the sea: the pipes of the well, a landing for boats with its stair, and two cans that hang there."""
    x, z = DERRICK
    with m.only(0, 2):
        for a, b, r in ((0, 0, 0.34), (-0.75, 0.3, 0.17), (0.7, 0.45, 0.17), (0.1, -0.8, 0.17)): m.tube([x + a, 0, z + b], [x + a, 4.6, z + b], r, "pile", 7, ends=False)
        m.tube([x, 3.0, z], [x, 3.5, z], 0.62, "gun", 10)
    m.box([0.3, 1.78, 4.05], [4.4, 0.14, 1.15], "gun", "shadow", bottom=True, bevel=0.02)
    with m.only(0, 2):
        for a in (-1.7, 2.3): m.tube([a, 0, 4.55], [a, 1.8, 4.55], 0.15, "pile", 6, ends=False), m.tube([a, 1.75, 3.6], [a, 4.4, 3.6], 0.06, "pile", 5, ends=False)
        for a in (-1.2, 0.3, 1.8): m.tube([a, 0.5, 4.68], [a, 1.75, 4.68], 0.15, "rubber", 7)
    y_.railing(m, [[-1.85, 1.85, 4.55], [-0.6, 1.85, 4.55]], 0.9, "buoy", 1.2, 2)
    y_.stair(m, [2.2, 1.85, 3.85], [-0.9, 4.55, 3.85], [0, 0, 1], 0.6, "buoy", "gun")
    gear.coil(m, 1.5, 1.86, 4.2, 0.24)


DERRICK = (-0.85, -0.75)    # its middle: Axle in game/BuildingModels.cs


# ---- Lighthouse ----

def lighthouse():
    """A white tower, wide at its foot and narrow at its neck, with two broad stripes that wind around it. On top of it a gallery like a plate and a lamp as large as a house, whose lens turns."""
    m = Forge(1024, 302)
    r = np.random.default_rng(4)
    rows = []
    for far, y in ((3.90, 0), (3.72, 0.55), (3.15, 1.05), (2.4, 1.30)):
        rows.append([[np.sin(t) * far * k, y * (0.75 + 0.5 * h), np.cos(t) * far * k] for t, k, h in zip(np.linspace(0, 2 * PI, 14, endpoint=False), r.uniform(0.88, 1.0, 14), r.uniform(0, 1, 14))])
    m.sheet(rows, "searock", True, 20)
    big(m, [0, 1.0, 0], [(3.62, 0), (3.50, 0.95), (3.10, 1.05)], "fortstone", 24, None, (0, 1, 2), (0, 1, 2))
    # The tower: two stripes and two white ones, all wound around it.
    foot, neck = 2.0, 14.3
    wide = lambda y: 3.12 - 1.72 * ((y - foot) / (neck - foot)) ** 0.62
    for one, last, steps in ((0, 1, 12), (2, 2, 8), (3, 3, 6)):
        with m.only(one, last), m.whole():
            for n in around(m, 4):
                name = "team" if n % 2 else "lime"
                grid = [[[wide(y) * np.sin(t), y, wide(y) * np.cos(t)] for t in np.linspace(0, PI / 2, 6 if one == 0 else 4) + (y - foot) / (neck - foot) * 1.15 * PI] for y in np.linspace(foot, neck, steps + 1)]
                with m.same(f"stripe {name} {one}"):
                    m.sheet(grid, name, False, 60, coarse=(range(steps + 1), range(4)))
    with m.only(0, 2):
        for t, y in ((0.5, 4.6), (2.6, 7.6), (0.1, 10.6), (3.9, 5.6)):
            with at(m, np.sin(t) * wide(y), y, np.cos(t) * wide(y), t), m.same("window of the tower"):
                m.box([0, 0, 0.02], [0.72, 1.15, 0.28], "tar", bottom=True, bevel=0.03)
                m.face([[-0.24, -0.45, 0.17], [0.24, -0.45, 0.17], [0.24, 0.45, 0.17], [-0.24, 0.45, 0.17]], "fresnel")
    # The gallery and the room of the lamp.
    big(m, [0, neck - 0.05, 0], [(1.42, 0), (1.90, 0.45), (3.62, 1.25), (3.62, 1.72), (2.30, 1.74)], ["lime", "lime", "rusty", "shadow"], 28, None, (0, 1, 2, 3, 4), (0, 2, 3, 4))
    with m.only(0, 2):
        big(m, [0, neck + 2.55, 0], [(3.44, 0), (3.54, 0.10), (3.44, 0.20), (3.34, 0.10), (3.44, 0)], "rusty", 24, None, (0, 1, 2, 3, 4))
        for n in around(m, 10):
            with m.same("post of the rail"):
                m.tube([0, neck + 1.6, 3.44], [0, neck + 2.6, 3.44], 0.08, "rusty", 4, ends=False)
    big(m, [0, neck + 1.65, 0], [(2.42, 0), (2.42, 0.45), (2.0, 0.50)], "lime", 20, "shadow", (0, 1, 2), (0, 1))
    top = 20.65
    for n in around(m, 6, PI / 6):
        with m.only(0, 2), m.same("post of the lamp"):
            m.tube([0, neck + 2.1, 2.34], [0, top, 2.34], 0.12, "tar", 4, False, ends=False)
    big(m, [0, top - 0.05, 0], [(2.1, 0), (2.62, 0.05), (2.62, 0.42), (2.05, 1.10), (1.10, 1.68), (0.36, 1.92)], ["tar", "rusty", "team", "team", "team"], 28, None, (0, 1, 2, 3, 4, 5), (1, 2, 3, 5))
    ball(m, 0, top + 2.10, 0, 0.42, "rusty")
    # The house of the keeper leans on it.
    with at(m, 2.42, 1.05, 2.36, PI / 4 - 0.1):
        cottage(m, 1.75, 2.2, 1.75, 2.95, "lime", "team", "house")
        with m.only(0, 2):
            for x in (-0.42, 0.42):
                with m.same("window of the house"):
                    m.face([[x - 0.26, 0.65, 1.12], [x + 0.26, 0.65, 1.12], [x + 0.26, 1.35, 1.12], [x - 0.26, 1.35, 1.12]], "fresnel")
    # The lens: it turns, and its two eyes throw the beam.
    m.part = 3
    for one, last, sides in ((0, 1, 16), (2, 3, 10)):
        with m.only(one, last), m.whole():
            m.lathe([0, 16.42, 0], [(1.75, 0), (2.02, 0.70), (2.08, 2.40), (2.00, 3.55), (1.45, 4.22)], "fresnel", sides, cap="tar")
    for n in around(m, 2):
        with m.same("eye of the lamp"):
            m.tube([0, 18.7, 1.6], [0, 18.7, 2.20], 1.25, "bull", 14)
    m.part = 0
    return m


# ---- Field Hospital ----

def heart_of(wide, count=30):
    """The outline of a heart whose point looks to +z, wound like a circle from +z over +x. Its middle is at 0. wide: from side to side."""
    t = np.linspace(0, 2 * PI, 721)[:-1]
    x, y = 16 * np.sin(t) ** 3, 13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)
    line = np.stack([x, -y], 1)[::-1]    # the point is at t = pi
    line = np.roll(line, 361, axis=0)
    if line[30, 0] < 0:
        line = np.concatenate([line[:1], line[:0:-1]])
    line = np.concatenate([line, line[:1]])
    long = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))])
    spots = np.linspace(0, long[-1], count + 1)[:-1]
    out = np.stack([np.interp(spots, long, line[:, k]) for k in (0, 1)], 1) * wide / 32
    return out + np.array([0, -0.6 * wide / 32])


def field_hospital():
    """A tent in the shape of a heart, as large as its ground. One sees from far away that somebody helps here."""
    m = Forge(1024, 303)
    m.slab(cut(-7.8, 7.8, -5.85, 5.85, 1.5), 0, 0.30, "fortstone", "meadow", bevel=0.05)
    with m.only(0, 2):    # a light path leads to the door
        m.box([0, 0.31, 5.2], [2.5, 0.06, 1.25], "lime")
    shape = heart_of(12.9)
    z0 = -0.05
    row = lambda k, y: [[x * k, y, z * k + z0] for x, z in shape]
    m.sheet([row(0.93, 0.28), row(0.93, 2.35)], "lime", True, 40)
    m.sheet([row(0.92, 2.30), row(1.0, 2.25), row(1.0, 2.75)], "lime", True, 30)
    # The roof swells like a cushion. A line of lamps runs around it.
    m.sheet([row(1.0, 2.75), row(0.955, 3.45), row(0.87, 4.15)], "canvas_team", True, 60)
    m.sheet([row(0.87, 4.15), row(0.865, 4.30), row(0.79, 4.62), row(0.78, 4.50)], "lit_heart", True, 60)
    m.sheet([row(0.78, 4.50), row(0.62, 5.20), row(0.40, 5.72), row(0.18, 5.98), row(0.001, 6.05)], "canvas_team", True, 60)
    # Doors and windows with warm light.
    with m.only(0, 2):
        for k in (4, 8, 12, 18, 22, 26):
            a, b = np.array(shape[k]) * 0.935, np.array(shape[(k + 1) % 30]) * 0.935
            with m.same("window of the tent"):
                p, q = a * 0.82 + b * 0.18, a * 0.18 + b * 0.82
                m.face([[p[0], 1.0, p[1] + z0], [q[0], 1.0, q[1] + z0], [q[0], 1.85, q[1] + z0], [p[0], 1.85, p[1] + z0]], "fresnel")
    m.box([0, 1.25, 4.75], [2.3, 2.0, 1.5], "lime", bevel=0.05)
    m.face([[-0.75, 0.32, 5.51], [0.75, 0.32, 5.51], [0.75, 1.95, 5.51], [-0.75, 1.95, 5.51]], "fresnel")
    m.box([0, 2.35, 5.0], [2.8, 0.22, 1.7], "canvas_team", bottom=True, bevel=0.04)
    # A drum for water and a box with stores in the corners, and two lamps at the path.
    m.lathe([6.55, 0.28, -4.65], [(0.85, 0), (0.85, 1.7), (0.5, 2.0)], "rusty", 12, cap="lime")
    m.box([-6.35, 0.95, -4.75], [1.9, 1.35, 1.5], "rusty", "lime", bevel=0.05)
    with m.only(0, 2):
        for x in (-6.6, 6.6):
            with m.same("lamp"):
                m.tube([x, 0.28, 4.5], [x, 3.3, 4.5], 0.10, "tar", 5, ends=False)
                m.lathe([x, 3.2, 4.5], [(0.20, 0), (0.42, 0.18), (0.30, 0.55)], "bull", 8, cap="tar")
    return m


# ---- Radio Mast ----

MIDST = 16.2


def radio_mast():
    """The sign of the radio, as large as a house, on a mast: waves that go out from a shining ball to both sides. It turns slowly."""
    m = Forge(1024, 304)
    m.slab(ring(8, 4.12, PI / 8), 0, 0.42, "fortstone", "fortstone", inset=0.02, bevel=0.05)
    for n in around(m, 4):
        with m.same("block under the mast"):
            m.box([1.95, 0.75, 1.95], [1.05, 0.75, 1.05], "lime", taper=(0.8, 0.8), bevel=0.04)
    tower(m, 0.9, 13.6, 1.90, 0.55, 4, "rusty", 0.27, "mast", "lime")
    m.lathe([0, 13.5, 0], [(0.80, 0), (1.10, 0.25), (1.10, 0.60), (0.40, 0.75)], "rusty", 12, cap="tar")
    # The hut with its green eye. Steps of cable lead into it.
    with at(m, 2.20, 0.40, 2.05, PI / 4):
        cottage(m, 2.3, 2.1, 1.75, 2.75, "lime", "team", "hut")
        with m.only(0, 2):
            m.face([[-0.75, 0.70, 1.06], [0.75, 0.70, 1.06], [0.75, 1.40, 1.06], [-0.75, 1.40, 1.06]], "fresnel")
    m.lathe([-2.55, 0.40, -2.2], [(0.72, 0), (0.72, 1.25), (0.45, 1.5)], "rusty", 10, cap="lime")
    m.part = 3
    m.lathe([0, 14.2, 0], [(0.42, 0), (0.34, 1.6)], "tar", 8)
    with at(m, 0, MIDST, 0, PI / 2, -0.30):
        ball(m, 0, 0, 0, 0.88, "bull")
        for far, reach, thick in ((1.72, 0.84, 0.40), (2.78, 0.88, 0.46), (3.84, 0.90, 0.54)):
            for s in (-1, 1):
                angles = np.linspace(-reach, reach, 9) * s
                with m.same(f"wave {far}"):
                    bar(m, [[s * far * np.cos(t), far * np.sin(t), 0] for t in angles], [0, 0, 1], 0.95, thick, "team", 40, coarse=(0, 2, 4, 6, 8))
        # One beam carries them.
        m.box([0, 0, 0], [7.5, 0.26, 0.42], "lime", bottom=True)
    m.part = 0
    return m


# ---- Fort Gun ----

def fort_gun():
    """A cannon from the days of sails, as fat as a barrel, of bronze that has turned green. It turns on a floor of oak behind a wall of old stone. Its carriage is oak with
    iron bands, ropes hold it, and round it lies what its crew needs: balls, a keg, a bucket, the ramrod."""
    m = Forge(1024, 305)
    m.small = True
    big(m, [0, 0, 0], [(2.98, 0), (2.86, 0.92)], "fortstone", 24, None, (0, 1), (0, 1))
    big(m, [0, 0.90, 0], [(2.86, 0), (3.00, 0.06), (3.00, 0.30), (2.90, 0.36), (2.52, 0.36), (2.48, 0.08)], "fortstone", 24, "tar", (0, 1, 3, 4, 5), (1, 3, 4, 5))
    # Rings of iron in the wall, a stone that has slipped, weeds in the joints.
    with m.only(0, 2):
        for t in np.arange(6) * PI / 3 + 0.4:
            m.box([3.02 * np.sin(t), 0.55, 3.02 * np.cos(t)], [0.16, 0.16, 0.16], "bandiron", bottom=True, bevel=0.03)
        for t, w in ((0.9, 0.5), (2.6, 0.62), (4.1, 0.44), (5.4, 0.55)):
            m.box([2.74 * np.sin(t), 1.33, 2.74 * np.cos(t)], [w, 0.20, w * 0.8], "fortstone", bevel=0.05)
    m.part = 1
    big(m, [0, 1.00, 0], [(2.40, 0), (2.40, 0.22), (2.30, 0.30), (1.74, 0.305)], ["team", "team", "team"], 24, "oakfloor", (0, 1, 2), (0, 2))
    m.bolts([[2.30 * np.sin(t), 1.265, 2.30 * np.cos(t)] for t in np.arange(24) * PI / 12], [0, 1, 0], 0.045, "bandiron")
    # The carriage: two thick cheeks in steps on four small wheels.
    with_iron = lambda x, y, z, w, h, d: m.box([x, y, z], [w, h, d], "bandiron", bottom=True, bevel=0.012)
    for s in (-1, 1):
        a, b = sorted((s * 0.72, s * 1.14))
        with m.same(f"cheek {s}"):
            for z0, z1, y1 in ((-2.05, -1.10, 2.08), (-1.15, -0.30, 2.46), (-0.35, 1.45, 2.84)):
                m.box([(a + b) / 2, (1.55 + y1) / 2, (z0 + z1) / 2], [b - a, y1 - 1.55, z1 - z0], "oak", bottom=True, bevel=0.035)
        for z, y1 in ((-1.62, 2.08), (-0.72, 2.46), (0.42, 2.84), (1.12, 2.84)):    # straps of iron over the wood
            with m.only(0, 2):
                with_iron((a + b) / 2, (1.55 + y1) / 2, z, b - a + 0.05, y1 - 1.53, 0.13)
            m.bolts([[s * 1.17, y, z] for y in (1.68, (1.6 + y1) / 2, y1 - 0.14)], [s, 0, 0], 0.040, "bandiron")
        with m.only(0, 2):
            m.box([(a + b) / 2, 2.87, 0.02], [0.40, 0.10, 0.70], "bandiron", bottom=True, bevel=0.03)    # it holds the axle of the barrel
        for z in (-1.45, 0.95):
            with m.same("wheel of the cannon"):
                m.tube([s * 1.12, 1.68, z], [s * 1.50, 1.68, z], 0.40, "oak", 14, bevel=0.02)
            with m.only(0, 2), m.same("tyre"):
                m.tube([s * 1.16, 1.68, z], [s * 1.26, 1.68, z], 0.425, "bandiron", 14)
                m.tube([s * 1.36, 1.68, z], [s * 1.46, 1.68, z], 0.425, "bandiron", 14)
                m.tube([s * 1.48, 1.68, z], [s * 1.60, 1.68, z], 0.13, "bandiron", 8)
        # The thick rope that stops it when it jumps back, and the tackle beside it.
        with m.only(0, 2):
            m.hose([[s * 0.30, 2.36, -1.95], [s * 0.95, 2.05, -2.10], [s * 1.55, 1.62, -1.25], [s * 1.90, 1.52, 0.10], [s * 2.05, 1.42, 1.00]], 0.075, "hemp", 7)
            m.tube([s * 2.05, 1.28, 1.02], [s * 2.05, 1.50, 1.02], 0.13, "bandiron", 8)
        with m.only(0, 1):
            t = np.linspace(0, 6 * PI, 38)
            m.hose([[s * 1.72 + (0.30 - 0.0085 * k) * np.cos(v), 1.335 + 0.002 * k, 1.55 + (0.30 - 0.0085 * k) * np.sin(v)] for k, v in enumerate(t)], 0.035, "hemp", 5)
    with m.only(0, 2):
        m.box([0, 1.85, 1.05], [1.5, 0.45, 0.45], "oak", bottom=True, bevel=0.03)
        m.box([0, 1.95, -0.9], [1.5, 0.45, 0.9], "oak", bottom=True, bevel=0.03)
        m.box([0, 2.24, -1.25], [0.42, 0.30, 0.70], "oak", bottom=True, bevel=0.03, taper=(0.8, 0.4))    # the wedge below the breech
        # Balls in a frame of wood, in a heap.
        m.box([1.72, 1.36, -0.72], [0.66, 0.14, 1.02], "oak", bevel=0.02)
        for x, y, z in ((1.56, 1.60, -0.98), (1.56, 1.60, -0.50), (1.90, 1.60, -0.98), (1.90, 1.60, -0.50), (1.73, 1.86, -0.74)):
            with m.same("ball of iron"):
                m.lathe([x, y, z], [(0.001, -0.22), (0.155, -0.155), (0.22, 0.0), (0.155, 0.155), (0.001, 0.22)], "ironball", 10)
        # A keg with hoops, a bucket of water.
        m.lathe([-1.80, 1.30, -0.35], [(0.24, 0), (0.31, 0.28), (0.30, 0.42), (0.24, 0.62)], "oak", 12, cap="oak")
        m.lathe([-1.72, 1.30, 0.52], [(0.18, 0), (0.24, 0.36)], "oak", 10, cap="seawater")
        # The ramrod leans on its rest.
        m.tube([-1.38, 1.42, 1.75], [-1.62, 2.30, -1.55], 0.040, "oak", 6)
        m.tube([-1.62, 2.30, -1.55], [-1.645, 2.40, -1.92], 0.13, "hemp", 8)
    with m.only(0, 1):
        for y, r in ((0.10, 0.285), (0.50, 0.29)):
            m.tube([-1.80, 1.30 + y, -0.35], [-1.80, 1.36 + y, -0.35], r, "bandiron", 12)
        for y in (0.06, 0.28):
            m.tube([-1.72, 1.30 + y, 0.52], [-1.72, 1.335 + y, 0.52], 0.20 + 0.16 * y, "bandiron", 10)
        m.hose([[-1.94, 1.66, 0.52], [-1.90, 1.90, 0.52], [-1.72, 1.98, 0.52], [-1.54, 1.90, 0.52], [-1.50, 1.66, 0.52]], 0.022, "hemp", 5)
    m.part = 2
    lean = np.arctan2(0.33, 4.75)
    with at(m, 0, 2.62, 0.02, 0, PI / 2 - lean):
        body = [(0.001, -2.15), (0.20, -2.09), (0.25, -1.95), (0.20, -1.82), (0.80, -1.62), (0.88, -1.40), (0.88, -1.12), (0.76, -1.06), (0.72, 0.35), (0.80, 0.42), (0.80, 0.72), (0.66, 0.80), (0.56, 2.55), (0.64, 2.62), (0.64, 2.84), (0.53, 2.92), (0.50, 3.95), (0.60, 4.25), (0.73, 4.50), (0.74, 4.68), (0.62, 4.76), (0.42, 4.76), (0.40, 4.30)]
        named = ["gunbronze"] * 22
        for k in (5, 9, 13, 18):
            named[k] = "team" if k in (9, 13) else "brassy"
        named[20] = named[21] = "tar"
        big(m, [0, 0, 0], body, named, 22, "tar", (0, 2, 4, 6, 7, 8, 10, 11, 12, 14, 16, 18, 19, 20, 21, 22), (1, 5, 7, 8, 10, 12, 16, 19, 21))
        for s in (-1, 1):
            m.tube([s * 0.60, 0, 0], [s * 1.22, 0, 0], 0.27, "brassy", 10)
            with m.only(0, 1):    # two dolphins, by which it was lifted
                m.hose([[s * 0.26, 0.55, -0.62], [s * 0.30, 0.55, -0.90], [s * 0.30, 0.95, -0.86], [s * 0.26, 0.95, -0.60]], 0.055, "brassy", 6)
        with m.baked():
            for y in (-0.55, 1.35, 2.2, 3.4):
                r = float(np.interp(y, [b[1] for b in body[8:]], [b[0] for b in body[8:]])) if y > 0.35 else 0.74
                m.hose([[(r + 0.012) * np.sin(t), y, (r + 0.012) * np.cos(t)] for t in np.linspace(0, 2 * PI, 25)], 0.028, "gunbronze")
    m.part = 0
    return m


def oak(s):
    """Old oak: the grain runs along the piece, dark cracks, grey where the sun was, pale where boots and hands rub."""
    long = s.wide > s.high
    u, v = (s.a, s.b) if long else (s.b, s.a)
    grain = noise(np.stack([u * 0.10, v, s.P[..., 1] * 0.15 + s.P[..., 0] * 0.1], -1), 0.050, 330)
    rings = 0.5 + 0.5 * np.sin(60 * (v + 0.12 * noise(np.stack([u * 0.3, v, u * 0], -1), 0.5, 331)))
    crack = smooth(0.70, 0.76, noise(np.stack([u * 0.06, v, v * 0 + 3], -1), 0.045, 332))
    grey = smooth(0.35, 0.65, noise(s.P, 0.7, 333))[..., None] * 0.45 * np.clip(s.N[1], 0.25, 1)[..., None]
    colour = np.array([0.41, 0.245, 0.115]) * (0.55 + 0.75 * grain + 0.14 * rings)[..., None]
    colour = colour * (1 - grey) + np.array([0.44, 0.40, 0.34]) * (0.7 + 0.5 * grain)[..., None] * grey
    rub = (0.6 * s.rim * smooth(0.35, 0.7, noise(s.P, 0.35, 334)))[..., None]
    return (colour * (1 - rub) + np.array([0.66, 0.47, 0.27]) * rub) * (1 - 0.75 * crack)[..., None], 0.90, 0.0, 0, 0.010 * grain - 0.03 * crack


def oakfloor(s):
    """Planks side by side, worn pale where the wheels run and the crew stands, with tar in the seams and nails."""
    x, z = s.P[..., 0], s.P[..., 2]
    row = np.floor(x / 0.34)
    tone = lattice(np.stack([row, np.floor(z / 1.7 + row * 0.37), row * 0], -1), 335)
    grain = noise(np.stack([x, z * 0.07, row * 2.7], -1), 0.05, 336)
    seam = np.maximum(lines(x, 0.34, 0.030), lines(z + row * 0.63, 1.7, 0.025))
    path = np.exp(-((np.abs(x) - 1.3) / 0.26) ** 2)[..., None] * 0.4
    colour = np.array([0.69, 0.47, 0.25]) * (0.62 + 0.30 * tone + 0.50 * grain)[..., None]
    colour = colour * (1 - path) + np.array([0.80, 0.66, 0.47]) * (0.7 + 0.5 * grain)[..., None] * path
    wet = smooth(0.62, 0.72, noise(s.P, 0.8, 337))[..., None] * 0.35
    return colour * (1 - 0.80 * seam)[..., None] * (1 - wet), 0.92 - 0.4 * wet[..., 0], 0.0, 0, -0.02 * seam + 0.006 * grain


def bandiron(s):
    """Iron from a smith: black, rusty where water stands, bright where it is rubbed."""
    rust = smooth(0.42, 0.66, noise(s.P, 0.28, 338, 4))[..., None] * 0.8
    colour = np.array([0.075, 0.072, 0.072]) * (0.8 + 0.5 * noise(s.P, 0.1, 339))[..., None] * (1 - rust) + np.array([0.29, 0.115, 0.040]) * (0.7 + 0.6 * noise(s.P, 0.07, 340))[..., None] * rust
    edge = (0.55 * s.rim)[..., None]
    return colour * (1 - edge) + np.array([0.42, 0.40, 0.38]) * edge, 0.60 + 0.3 * rust[..., 0], 0.55 * (1 - rust[..., 0]), 0, 0.004 * noise(s.P, 0.06, 341)


def ironball(s):
    rust = smooth(0.40, 0.70, noise(s.P, 0.22, 342, 4))[..., None] * 0.7
    return np.array([0.060, 0.060, 0.064]) * (1 - rust) + np.array([0.24, 0.10, 0.045]) * rust, 0.5 + 0.3 * rust[..., 0], 0.4, 0, 0.006 * noise(s.P, 0.05, 343)


def hemp(s):
    """A thick rope: its strands run around it."""
    strand = 0.5 + 0.5 * np.sin(2 * PI * (s.b / 0.085 + s.a / 0.16))
    return np.array([0.56, 0.44, 0.27]) * (0.55 + 0.5 * strand)[..., None] * (0.85 + 0.3 * noise(s.P, 0.2, 344))[..., None], 0.97, 0.0, 0, 0.02 * strand


def seawater(s):
    return np.array([0.05, 0.10, 0.12]) + 0.05 * noise(s.P, 0.1, 345)[..., None], 0.08, 0.1, 0, 0


def gunbronze(s):
    """Bronze from the sea: green in runs and hollows, brown where it is dry, gold where hands rub it, and black at the mouth."""
    z, up = s.P[..., 2], s.N[1]
    old = smooth(0.30, 0.60, noise(s.P * [1, 0.6, 0.6], 0.42, 346, 4) + 0.22 * s.deep - 0.12 * up)[..., None]
    run = smooth(0.52, 0.74, noise(s.P * [1.0, 0.12, 1.0], 0.13, 347))[..., None] * np.clip(1 - np.abs(up), 0, 1)[..., None]
    brown, green = np.array([0.30, 0.185, 0.085]), np.array([0.13, 0.43, 0.34])
    colour = brown * (0.8 + 0.5 * noise(s.P, 0.18, 348))[..., None] * (1 - old) + green * (0.7 + 0.6 * noise(s.P, 0.12, 349))[..., None] * old
    colour = colour * (1 - 0.35 * run) + np.array([0.24, 0.56, 0.46]) * 0.35 * run
    rub = np.clip(0.85 * s.rim + 0.5 * np.exp(-((z + 1.5) / 0.5) ** 2) * (up > 0.3) * smooth(0.4, 0.6, noise(s.P, 0.3, 350)), 0, 0.9)[..., None]
    rub = np.maximum(rub, 0.62 * smooth(0.25, 0.85, up)[..., None] * (0.75 + 0.5 * noise(s.P, 0.35, 351))[..., None]).clip(0, 0.92)    # its back is rubbed bright: from above it was one dark spot
    colour = colour * (1 - rub) + np.array([0.90, 0.64, 0.27]) * rub
    soot = (smooth(3.2, 4.9, z + 0.7 * (noise(s.P, 0.35, 351) - 0.5)) * 0.88)[..., None]
    return colour * (1 - soot) + np.array([0.022, 0.020, 0.018]) * soot, 0.62 - 0.28 * rub[..., 0] + 0.25 * soot[..., 0], 0.35 + 0.35 * rub[..., 0] * (1 - soot[..., 0]), 0, 0.004 * noise(s.P, 0.06, 352)


for _paint in (oak, oakfloor, bandiron, ironball, hemp, seawater, gunbronze):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"hemp", "seawater", "oak", "oakfloor"}


def brassy(s):
    return np.array([0.90, 0.60, 0.13]) * (0.80 + 0.32 * noise(s.P, 0.4, 319))[..., None], 0.4, 0.35, 0.03, 0


paints.Paint.brassy = staticmethod(brassy)

MODELS = {"oil-rig": (oil_rig, "buildings"), "lighthouse": (lighthouse, "buildings"), "field-hospital": (field_hospital, "buildings"), "radio-mast": (radio_mast, "buildings"), "fort-gun": (fort_gun, "buildings")}
