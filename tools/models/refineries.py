"""The refineries of both unions: gold comes in by truck, oil comes in by pipe."""
from contextlib import contextmanager

import numpy as np

import parts
from make_models import UP, lines, noise, smooth, unit
from models.arsenal_soviet import arched, barrel, caution, lit, ochre  # noqa: F401  some of these names are kinds of paint
from models.economy import gold, heap, nugget, nugget_paint, tipped, tub  # noqa: F401
from models.ironward import brick, brine, bronze, flange, iron  # noqa: F401
from models.places import at, gable
from parts import ring
from shapes import Fine, Finish

PI = np.pi


# ---- Paint ----

def golden_glass(s):
    """A high front of panes with golden light behind them, brightest near the ground where the furnaces are."""
    bar = np.maximum(np.maximum(lines(s.a, 0.95, 0.09), lines(s.b, 1.30, 0.09)), 1 - smooth(0.05, 0.11, s.edge))
    light = 0.55 + 0.45 * smooth(1.0, 0.0, s.b / max(s.high, 0.1)) + 0.5 * (noise(s.P, 1.2, 161) - 0.5)
    colour = np.array([1.0, 0.70, 0.18]) * np.clip(light, 0.3, 1.1)[..., None]
    return colour * (1 - bar[..., None]) + 0.16 * bar[..., None], 0.22 + 0.4 * bar, 0.1, 0.58 * light * (1 - bar), 0.02 * bar


def sieve(s):
    """The wall of the drum: a plate full of holes with gold behind them."""
    row = np.floor(s.b / 0.30)
    hole = smooth(0.105, 0.085, np.hypot((s.a + (row % 2) * 0.16) % 0.32 - 0.16, s.b % 0.30 - 0.15))
    plate, rough, metal, _, _ = Finish.pale(s)
    return plate * (1 - hole[..., None]) + np.array([0.95, 0.72, 0.12]) * hole[..., None], rough, metal, 0.30 * hole, -0.03 * hole


def ore(s):
    """Gold that lies about in a yard. It shines by itself, because the paint of a country also covers what looks up on a building."""
    colour, rough, metal, _, bump = gold(s)
    return colour * np.array([0.92, 0.90, 0.6]), rough, metal, 0.24, bump


def ore_lump(s):
    colour, rough, metal, _, bump = nugget_paint(s)
    return colour * np.array([0.92, 0.90, 0.6]), rough, metal, 0.24, bump


def still_copper(s):
    """The belly of the still: copper that has seen many years, with green where the rain runs. Redder, and it would take the paint of the side."""
    green = smooth(0.50, 0.70, noise(s.P * [1, 0.35, 1], 0.7, 166))[..., None] * 0.6
    seam = lines(s.b, 1.1, 0.04)
    colour = np.array([0.56, 0.44, 0.22]) * (0.8 + 0.4 * noise(s.P, 0.5, 167))[..., None]
    return (colour * (1 - green) + np.array([0.24, 0.46, 0.38]) * green) * (1 - 0.4 * seam)[..., None], 0.40 + 0.3 * green[..., 0], 0.5 - 0.4 * green[..., 0], 0, -0.02 * seam


def melt(s):
    """Molten gold, with a skin that breaks. It holds enough green to stay gold in the paint of every side."""
    crack = smooth(0.07, 0.0, np.abs(noise(s.P, 0.8, 162) - 0.5))[..., None]
    return np.array([0.80, 0.635, 0.05]) * (1 - crack) + np.array([1.0, 0.86, 0.32]) * crack, 0.6, 0.0, 0.36 + 0.25 * crack[..., 0], 0


def ingot(s):
    return np.array([0.93, 0.735, 0.16]) * (0.85 + 0.25 * noise(s.P, 0.4, 163))[..., None] * (1 - 0.35 * smooth(0.04, 0.0, s.edge))[..., None], 0.40, 0.2, 0.09, 0


def flare(s):
    """Burning gas."""
    up = np.clip(s.b / max(s.high, 0.01), 0, 1)[..., None]
    return np.array([1.0, 0.86, 0.34]) * (1 - up) + np.array([0.95, 0.75, 0.04]) * up, 0.8, 0.0, 0.50, 0


def yard(s):
    """The floor of a bay: dark concrete with the marks of tyres and a little gold dust."""
    colour, rough, metal, glow, bump = Finish.concrete(s, (0.30, 0.30, 0.295))
    dust = smooth(0.60, 0.80, noise(s.P, 0.35, 164))[..., None] * 0.45
    return colour * (1 - dust) + np.array([0.70, 0.555, 0.12]) * dust, rough, metal, glow, bump


for paint in (golden_glass, sieve, ore, ore_lump, still_copper, melt, ingot, flare, yard):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Shapes that several of them have ----

@contextmanager
def along(m, a, b):
    """What is made inside lies on a line: z runs from a towards b, x to the side, y up."""
    a, b, before = np.asarray(a, float), np.asarray(b, float), (m.at, m.way)
    z = unit(b - a)
    x = unit(np.cross(UP, z))
    m.at, m.way = m.way @ a + m.at, m.way @ np.stack([x, np.cross(z, x), z], 1)
    yield float(np.linalg.norm(b - a))
    m.at, m.way = before


def gleam(m, x0, x1, z0, z1, y, material):
    """A level piece of gold, solid or molten."""
    m.face([[x0, y, z1], [x1, y, z1], [x1, y, z0], [x0, y, z0]], material, tipped(m, 4))


def pool(m, x, y, z, radius, material, sides=16):
    """The same, round."""
    m.face([[x + p, y, z + q] for p, q in ring(sides, radius)], material, tipped(m, sides), coarse=m._half(sides))


def ground_with_bay(m, wide, deep, x, half, back, cut=1.2, edge="hazard", line="yellow"):
    """A floor of concrete with a bay for a truck, open to the front. x: its middle, half: half its width, back: where it ends."""
    a, b = wide / 2, deep / 2
    m.slab([(-a, b - cut), (-a + cut, b), (x - half, b), (x - half, -b), (-a + cut, -b), (-a, -b + cut)], 0, 0.4, "concrete", bevel=0.05)
    m.slab([(x + half, b), (a - cut, b), (a, b - cut), (a, -b + cut), (a - cut, -b), (x + half, -b)], 0, 0.4, "concrete", bevel=0.05)
    m.box([x, 0.2, (back - b) / 2], [half * 2, 0.4, back + b], "concrete", skip="xXz")
    m.box([x, 0.04, (back + b) / 2], [half * 2, 0.08, b - back], "yard", skip="xXz")
    with m.only(0, 2):
        for side in (-1, 1):
            with m.same("edge of the bay"):
                m.box([x + side * (half + 0.17), 0.43, (back + b) / 2], [0.34, 0.07, b - back], edge)
        for side in (-1, 1):
            with m.same("line in the bay"):
                m.box([x + side * 1.55, 0.085, (back + b) / 2 + 0.6], [0.16, 0.02, b - back - 2.2], line)


def conveyor(m, a, b, half, side, frame, belt_lumps=10, name="conveyor", ribs=8):
    """An open belt with gold on it, from a up to b."""
    with along(m, a, b) as long:
        m.box([0, 0, long / 2], [half * 2 - 0.1, 0.30, long], "dark", bottom=True)
        gleam(m, -half * 0.8, half * 0.8, 0.1, long - 0.1, 0.24, "ore")
        for x in (-1, 1):
            with m.same(name + " side"):
                m.box([x * half, 0.10, long / 2], [0.13, 0.62, long], side, bottom=True, bevel=0.02)
        with m.only(0, 2):
            for n in range(belt_lumps):
                nugget(m, 0.35 * half * np.sin(n * 2.4), 0.28, (n + 0.5) * long / belt_lumps, 0.24, n, "ore_lump")
        with m.only(0, 1):
            for n in range(ribs):
                for x in (-1, 1):
                    with m.same(name + " rib"):
                        m.box([x * (half + 0.09), 0.10, (n + 0.5) * long / ribs], [0.08, 0.66, 0.12], frame, bottom=True)
        with m.only(0, 2):
            m.tube([-half, 0, 0.05], [half, 0, 0.05], 0.30, frame, 10)
            m.tube([-half, 0, long - 0.05], [half, 0, long - 0.05], 0.30, frame, 10)


def ingots(m, x, y, z, angle=0.0, rows=(4, 3, 2), name="ingots"):
    """Bars of gold on a pallet."""
    with at(m, x, y, z, angle):
        with m.only(0, 2), m.same(name + " pallet"):
            m.box([0, 0.09, 0], [2.0, 0.18, 1.3], "wood")
        for level, count in enumerate(rows):
            with m.only(0, 1):
                for n in range(count):
                    with m.same("bar of gold"):
                        m.box([(n - (count - 1) / 2) * 0.46, 0.31 + level * 0.25, 0], [0.42, 0.24, 1.05], "ingot", taper=(0.78, 0.90), skip="Y")
                        x_ = (n - (count - 1) / 2) * 0.46
                        gleam(m, x_ - 0.164, x_ + 0.164, -0.4725, 0.4725, 0.43 + level * 0.25, "ingot")
        with m.only(2, 3):
            m.box([0, 0.18 + 0.125 * len(rows), 0], [0.46 * rows[0], 0.25 * len(rows), 1.05], "ingot", taper=(0.55, 0.9), skip="Y")
            gleam(m, -0.1265 * rows[0], 0.1265 * rows[0], -0.4725, 0.4725, 0.18 + 0.25 * len(rows), "ingot")


def fire(m, x, y, z, radius, high):
    """The flame on top of a flare stack."""
    with m.only(0, 2), m.same("fire"):
        m.lathe([x, y, z], [(radius * 0.45, 0), (radius, high * 0.24), (radius * 0.72, high * 0.55), (0, high)], "flare", 8)
    with m.only(3):
        m.lathe([x, y, z], [(radius, high * 0.1), (0, high)], "flare", 5)


def flare_stack(m, x, z, high, material, brace, name="flare"):
    """A thin pipe that stands by itself, held by three stays, with a flame on top."""
    with m.only(0, 2):
        m.lathe([x, 0.4, z], [(0.55, 0), (0.55, 0.35), (0.20, 0.55), (0.17, high - 1.1), (0.30, high - 0.95), (0.34, high - 0.4)], ["gun", "gun", material, "gun", "gun"], 10, cap="black")
        for t in (0.5, 2.6, 4.7):
            m.tube([x, high * 0.62, z], [x + np.sin(t) * 1.0, 0.4, z + np.cos(t) * 1.0], 0.05, brace, 4, False, ends=False)
    with m.only(3):
        m.tube([x, 0.4, z], [x, high, z], 0.24, material, 4, False)
    fire(m, x, high - 0.05, z, 0.50, 1.9)


def lamppost(m, x, z, y=0.4, high=1.5):
    with m.only(0, 1), m.same("lamppost"):
        m.lathe([x, y, z], [(0.13, 0), (0.07, 0.15), (0.06, high), (0.16, high + 0.05), (0.14, high + 0.30), (0.04, high + 0.38)], ["gun", "gun", "gun", "white_lamp", "gun"], 8)


# ---- NATO ----

def concord_goldworks():
    """Trucks tip their gold into a pit at the back of the bay. A belt lifts it to the top of a tower of golden glass, and in front of that turns the drum that sorts it."""
    m = Fine(1536, 161)
    bay = 5.5
    ground_with_bay(m, 22, 18, bay, 2.6, -0.4)
    # The bay: low walls, a gate of two posts with a beam, lamps in the floor.
    for side in (-1, 1):
        with m.same("wall of the bay"):
            m.box([bay + side * 2.88, 0.95, 2.6], [0.40, 1.10, 6.0], "enamel", bevel=0.04)
            m.box([bay + side * 2.88, 1.55, 2.6], [0.52, 0.14, 6.1], "team", bevel=0.03)
        with m.same("post of the gate"):
            m.box([bay + side * 2.95, 2.75, 6.5], [0.62, 4.70, 0.80], "enamel", bevel=0.05, taper=(0.8, 0.8))
            with m.only(0, 2):
                m.box([bay + side * 2.62, 2.4, 6.5], [0.06, 2.6, 0.26], "blue_glow", bottom=True)
        with m.only(0, 1):
            for z in (1.0, 3.5, 6.0, 8.3):
                with m.same("lamp of the edge"):
                    m.lathe([bay + side * 2.78, 0.46, z], [(0.13, 0), (0.10, 0.10)], "white_lamp", 8, cap="white_lamp")
    m.box([bay, 5.25, 6.5], [6.9, 0.70, 0.95], "team", bottom=True, bevel=0.06)
    with m.only(0, 2):
        for x in (-1.3, 1.3):
            with m.same("light of the gate"):
                m.box([bay + x, 5.25, 7.0], [1.3, 0.24, 0.08], "white_lamp", bottom=True)
        m.box([bay, 5.25, 7.0], [0.7, 0.30, 0.10], "beacon_light", bottom=True)
    # The pit with its heap, and a grating of rails over it.
    tub(m, [(bay - 2.0, -0.75), (bay + 2.0, -0.75), (bay + 2.0, -3.3), (bay - 2.0, -3.3)], [(bay - 2.5, -0.45), (bay + 2.5, -0.45), (bay + 2.5, -3.6), (bay - 2.5, -3.6)], 0.4, 1.75, 0.16, "enamel", "shadow", "team")
    for z in (-0.6, -2.0, -3.4):
        with m.only(0, 1), m.same("rail of the pit"):
            m.box([bay, 1.72, z], [4.9, 0.12, 0.10], "gun", bottom=True)
    heap(m, bay - 2.25, bay + 2.25, -3.45, -0.62, 1.42, 0.75, 22, 5, (0.16, 0.30), 0.7, ("ore", "ore_lump"))
    # The hall behind: roofs in the paint of the side at two heights, with fans.
    m.box([5.5, 2.30, -6.35], [9.6, 3.80, 4.5], "enamel", bevel=0.07)
    m.box([5.5, 4.32, -6.35], [10.0, 0.30, 4.9], "team", bevel=0.06)
    m.box([7.9, 5.15, -6.5], [4.0, 1.4, 3.6], "enamel", "team", bevel=0.06)
    with m.only(0, 2):
        for x in (2.0, 3.9):
            with m.same("fan of the hall"):
                m.lathe([x, 4.47, -6.6], [(0.85, 0), (0.85, 0.40), (0.72, 0.42), (0.70, 0.20)], ["pale", "pale", "dark"], 16, cap="mesh")
        for x in (1.7, 9.1):
            with m.same("window of the hall"):
                m.box([x, 2.6, -4.08], [1.5, 1.3, 0.08], "golden_glass", bottom=True, bevel=0.02)
        m.box([7.9, 5.25, -4.68], [3.0, 0.55, 0.08], "golden_glass", bottom=True)
        for z in (-7.6, -5.2):
            m.box([10.32, 2.4, z], [0.08, 1.3, 1.5], "grille", bottom=True)
        m.hose([[9.6, 5.3, -5.2], [10.3, 5.3, -4.9], [10.45, 5.0, -4.2], [10.45, 1.2, -3.6], [10.45, 0.3, -3.6]], 0.24, "steel", 8)
    # The tower: white corners, a front of golden glass, and a roof that rises to the front.
    tx, tz, w = -6.4, -4.3, 3.1
    low, high = 0.4, 10.6
    a, b, c, d = [tx - w, low, tz + w], [tx + w, low, tz + w], [tx + w * 0.86, high, tz + w * 0.80], [tx - w * 0.86, high, tz + w * 0.80]
    e, f, g, h = [tx - w, low, tz - w], [tx + w, low, tz - w], [tx + w * 0.86, high - 1.0, tz - w * 0.90], [tx - w * 0.86, high - 1.0, tz - w * 0.90]
    m.solid([[a, b, c, d], [f, e, h, g], [b, f, g, c], [e, a, d, h], [d, c, g, h]], "enamel", 0.09)
    front = lambda s, t, out=0.0: (np.array(a) * (1 - s) + np.array(b) * s) * (1 - t) + (np.array(d) * (1 - s) + np.array(c) * s) * t + np.array([0, 0.06, 1.0]) * out
    m.face([front(0.13, 0.05, 0.05), front(0.87, 0.05, 0.05), front(0.87, 0.93, 0.05), front(0.13, 0.93, 0.05)], "golden_glass")
    side = lambda s, t, out=0.0: (np.array(b) * (1 - s) + np.array(f) * s) * (1 - t) + (np.array(c) * (1 - s) + np.array(g) * s) * t + np.array([1.0, 0.04, 0]) * out
    m.face([side(0.14, 0.42, 0.05), side(0.50, 0.42, 0.05), side(0.50, 0.88, 0.05), side(0.14, 0.88, 0.05)], "golden_glass")
    with m.only(0, 2):
        for t in (0.35, 0.66):
            m.beam(front(0.10, t, 0.10), front(0.90, t, 0.10), 0.26, "team")
        for s in (0.10, 0.90):
            m.beam(front(s, 0.0, 0.10), front(s, 0.97, 0.10), 0.34, "pale")
    with m.only(0, 2):
        for y in (2.2, 4.6, 7.0):
            with m.same("vent of the tower"):
                m.box([tx - 0.8, y, tz - w + 0.065 * (y - 0.4) * 0.5], [2.6, 1.0, 0.24], "grille", bottom=True, bevel=0.03)
        m.hose([[tx + 1.6, 0.4, tz - w - 0.35], [tx + 1.6, 7.6, tz - w - 0.1], [tx + 1.6, 8.2, tz - w + 0.1], [tx + 1.6, 8.4, tz - w + 0.7]], 0.26, "steel", 8)
    m.box([tx, 1.0, tz - w + 0.02], [5.4, 0.5, 0.12], "team", bottom=True)
    # Its roof, with a house for the motor of the belt.
    m.solid([[[tx - 3.0, high - 0.05, tz + 2.85], [tx + 3.0, high - 0.05, tz + 2.85], [tx + 3.0, high + 0.32, tz + 2.85], [tx - 3.0, high + 0.32, tz + 2.85]], [[tx + 3.0, high - 1.15, tz - 3.0], [tx - 3.0, high - 1.15, tz - 3.0], [tx - 3.0, high - 0.78, tz - 3.0], [tx + 3.0, high - 0.78, tz - 3.0]],
             [[tx + 3.0, high - 0.05, tz + 2.85], [tx + 3.0, high - 1.15, tz - 3.0], [tx + 3.0, high - 0.78, tz - 3.0], [tx + 3.0, high + 0.32, tz + 2.85]], [[tx - 3.0, high - 1.15, tz - 3.0], [tx - 3.0, high - 0.05, tz + 2.85], [tx - 3.0, high + 0.32, tz + 2.85], [tx - 3.0, high - 0.78, tz - 3.0]],
             [[tx - 3.0, high + 0.32, tz + 2.85], [tx + 3.0, high + 0.32, tz + 2.85], [tx + 3.0, high - 0.78, tz - 3.0], [tx - 3.0, high - 0.78, tz - 3.0]], [[tx - 3.0, high - 1.15, tz - 3.0], [tx + 3.0, high - 1.15, tz - 3.0], [tx + 3.0, high - 0.05, tz + 2.85], [tx - 3.0, high - 0.05, tz + 2.85]]], "team", 0.06)
    m.box([tx + 0.5, high + 0.45, tz - 0.2], [3.4, 1.9, 2.6], "enamel", "pale", bevel=0.07)
    with m.only(0, 2):
        m.box([tx - 1.6, high + 0.8, tz + 1.4], [0.9, 1.1, 0.9], "shadow", "grille", bevel=0.04)
        m.lathe([tx - 2.0, high - 0.6, tz - 1.9], [(0.34, 0), (0.34, 2.3), (0.44, 2.35), (0.44, 2.65), (0.28, 2.65)], ["steel", "gun", "gun", "black"], 12, cap="black")
        m.lathe([tx + 1.8, high + 1.4, tz - 1.1], [(0.06, 0), (0.05, 1.5), (0.17, 1.55), (0.0, 1.85)], ["gun", "gun", "lamp"], 7)
    # The belt from the pit to the top of the tower.
    foot, top = [3.9, 1.95, -2.3], [tx + 2.5, high + 0.25, tz + 0.3]
    conveyor(m, foot, top, 0.72, "enamel", "team", 11, "belt", 9)
    with m.only(0, 2):
        for t, spread in ((0.33, 0.75), (0.68, 1.1)):
            p = np.array(foot) * (1 - t) + np.array(top) * t
            for s in (-1, 1):
                m.beam([p[0], p[1] - 0.2, p[2] + s * 0.55], [p[0], 0.4, p[2] + s * (0.55 + spread)], 0.26, "enamel")
            m.beam([p[0], p[1] * 0.5, p[2] - 0.55 - spread * 0.55], [p[0], p[1] * 0.5, p[2] + 0.55 + spread * 0.55], 0.16, "pale")
    with m.only(3):
        for t in (0.33, 0.68):
            p = np.array(foot) * (1 - t) + np.array(top) * t
            m.box([p[0], p[1] / 2, p[2]], [0.3, p[1], 1.2], "enamel", bottom=False)
    # The drum. It turns over rollers in a cradle, and gold falls out of it into a bin.
    dx, dy = -6.4, 2.75
    m.box([dx, 0.75, 3.1], [3.6, 0.70, 6.2], "pale", bevel=0.05)
    with m.only(0, 2):
        for z in (1.2, 4.9):
            for side_ in (-1, 1):
                with m.same("cradle"):
                    m.box([dx + side_ * 1.45, 1.42, z], [0.55, 1.0, 0.75], "gun", bottom=True, bevel=0.05)
        m.box([dx, 4.0, 0.15], [1.9, 1.6, 2.2], "enamel", "team", bottom=True, bevel=0.06, shift=(0, -0.2))     # the chute from the tower
    m.part = 3
    circle = lambda z, r, sides: [[dx + r * np.cos(t), dy + r * np.sin(t), z] for t in np.linspace(0, 2 * PI, sides, endpoint=False)]
    for first, last, sides in ((0, 1, 20), (2, 3, 12)):
        with m.only(first, last):
            with m.same("drum"):
                m.sheet([circle(z, 1.60, sides) for z in (0.7, 5.7)], "sieve", True, 60, coarse=([0, 1], range(sides + 1)))
                m.sheet([circle(z, r, sides) for z, r in ((5.7, 1.60), (5.72, 1.30), (4.9, 1.15))], "gun", True, 60, coarse=(range(3), range(sides + 1)))
                m.disc([dx, dy, 4.95], [0, 0, 1], 1.2, "ore", sides)
            for n, z in enumerate((1.2, 3.05, 4.9)):
                with m.same("hoop"):
                    m.sheet([circle(z + s, r, sides) for s, r in ((-0.26, 1.60), (-0.26, 1.80), (0.26, 1.80), (0.26, 1.60))], "team" if n == 1 else "enamel", True, 30, coarse=(range(4), range(sides + 1)))
    for n in range(6):
        t = n * PI / 3
        with m.only(0, 2), m.same("rib of the drum"):
            m.beam([dx + 1.64 * np.cos(t), dy + 1.64 * np.sin(t), 0.8], [dx + 1.64 * np.cos(t), dy + 1.64 * np.sin(t), 5.65], 0.18, "enamel")
    m.part = 0
    tub(m, [(dx - 1.7, 8.3), (dx + 1.7, 8.3), (dx + 1.7, 6.4), (dx - 1.7, 6.4)], [(dx - 2.0, 8.5), (dx + 2.0, 8.5), (dx + 2.0, 6.2), (dx - 2.0, 6.2)], 0.4, 1.25, 0.12, "enamel", "shadow", "team")
    heap(m, dx - 1.80, dx + 1.80, 6.35, 8.35, 1.02, 0.62, 14, 7, (0.13, 0.24), 0.7, ("ore", "ore_lump"))
    # Between drum and bay: a small room for the one who watches, and gold that is ready to go.
    m.box([-1.2, 1.55, 1.9], [2.8, 2.3, 2.6], "enamel", bevel=0.06)
    m.box([-1.2, 2.80, 1.9], [3.1, 0.24, 2.9], "team", bevel=0.05)
    with m.only(0, 2):
        m.box([-1.55, 1.85, 3.22], [1.7, 0.95, 0.08], "glass", bottom=True)
        m.box([-0.15, 1.35, 3.22], [0.72, 1.75, 0.07], "pale", bottom=True, bevel=0.02)
        m.box([0.22, 1.85, 1.9], [0.08, 0.95, 1.8], "glass", bottom=True)
        m.box([-1.6, 3.15, 1.6], [1.0, 0.5, 0.9], "shadow", "grille", bevel=0.03)
    ingots(m, -2.3, 0.4, 5.4)
    ingots(m, 0.4, 0.4, 5.6, 0.12, (4, 3))
    ingots(m, -0.9, 0.4, 7.5, 0.0, (4, 3, 2))
    for x, z in ((-10.2, 8.2), (1.9, 8.2), (10.2, 7.4), (10.2, -1.5)):
        lamppost(m, x, z)
    with m.only(0, 2):
        m.box([9.8, 0.95, 2.4], [1.5, 1.1, 2.6], "pale", "grille", bevel=0.05)
        for z in (5.2, 6.3):
            m.lathe([9.7, 0.4, z], [(0.45, 0), (0.45, 1.2), (0.2, 1.4)], ["team", "pale"], 12, cap="gun")
    parts.ladder(m, [tx - 3.15, 0.4, tz + 0.5], [tx - 2.75, high - 0.6, tz + 0.5], 0.6, (0, 0, 1), name="tower ladder")
    return m


def concord_oilworks():
    """Three slim white columns, two balls full of gas on their legs, a cooler with a great fan, and pipes between all of them. A small flare burns behind."""
    m = Fine(1536, 162)
    m.slab([(-9, 5.9), (-7.9, 7), (7.9, 7), (9, 5.9), (9, -5.9), (7.9, -7), (-7.9, -7), (-9, -5.9)], 0, 0.4, "concrete", bevel=0.05)
    # The columns, each with rings of blue, platforms and a cap.
    columns = ((-6.4, -3.7, 1.10, 13.6), (-3.2, -4.0, 0.85, 10.8), (-0.6, -3.8, 0.68, 8.2))
    for k, (x, z, r, high) in enumerate(columns):
        with m.only(0, 2), m.same(f"column {k}"):
            m.lathe([x, 0.4, z], [(r * 1.45, 0), (r * 1.40, 0.35), (r * 1.08, 1.5), (r, 1.6), (r, high - 1.0), (r * 0.80, high - 0.55), (r * 0.36, high - 0.3)], ["gun", "pale", "pale", "enamel", "enamel", "team"], 16, cap="gun")
        with m.only(3), m.same(f"column {k}"):
            m.lathe([x, 0.4, z], [(r * 1.45, 0), (r * 1.4, 0.35), (r, 1.6), (r, high - 1.0), (r * 0.36, high - 0.3)], ["gun", "pale", "enamel", "team"], 8, cap="gun")
        count = 4 - k
        for n in range(count):
            y = 0.4 + 1.6 + (high - 3.0) * (n + 1) / (count + 0.35)
            for first, last, sides in ((0, 1, 16), (2, 3, 8)):
                with m.only(first, last), m.same(f"platform {k}"):
                    m.lathe([x, y, z], [(r * 1.02, -0.45), (r + 0.62, -0.10), (r + 0.62, 0.10), (r * 1.02, 0.10)], ["pale", "team", "antiskid"], sides)
            with m.only(0, 1), m.same(f"rail of a platform {k}"):
                points = ring(9, r + 0.56)
                for h in (0.45, 0.85):
                    m.hose([[x + p, y + h, z + q] for p, q in points + points[:1]], 0.03, "yellow", 4)
            with m.only(0, 2), m.same(f"light of a column {k}"):
                m.lathe([x, y + 1.2, z], [(r + 0.03, 0), (r + 0.03, 0.16)], "blue_glow", 12)
        parts.ladder(m, [x, 1.6, z + r + 0.22], [x, high - 0.7, z + r + 0.22], 0.45, name=f"ladder of a column {k}")
    # Pipes come down from their heads, and join them.
    with m.only(0, 2):
        for n, ((x, z, r, high), (x2, z2, r2, high2)) in enumerate(zip(columns[:-1], columns[1:])):
            y, y2 = high + 0.15, high2 - 1.8
            m.hose([[x, y - 0.1, z], [x, y + 0.45, z], [x + 0.35, y + 0.75, z], [(x + x2) / 2 - 0.25, y + 0.75, z], [(x + x2) / 2 + 0.05, y + 0.4, z], [(x + x2) / 2 + 0.05, y2 + 0.4, z2], [(x + x2) / 2 + 0.3, y2, z2], [x2 - r2, y2, z2]], 0.24, "steel", 8)
        x, z, r, high = columns[2]
        m.hose([[x, high, z], [x, high + 0.5, z], [x + 0.4, high + 0.8, z], [1.1, high + 0.8, z], [1.5, high + 0.4, z], [1.5, 3.3, z], [1.5, 2.95, z + 0.4], [1.5, 2.95, -0.9]], 0.20, "steel", 8)
    with m.only(3):
        m.beam([-6.4, 14.1, -3.7], [-4.7, 14.1, -3.7], 0.4, "steel")
        m.beam([-4.7, 14.1, -3.7], [-4.7, 9.0, -3.9], 0.4, "steel")
        m.beam([1.5, 9.0, -3.8], [1.5, 2.95, -3.4], 0.36, "steel")
    # Two white balls of gas on legs.
    for k, (x, z) in enumerate(((5.7, -3.7), (5.7, 2.6))):
        y, r = 3.35, 2.35
        for first, last, sides, steps in ((0, 1, 24, 12), (2, 2, 16, 8), (3, 3, 10, 6)):
            with m.only(first, last), m.same("ball"):
                m.lathe([x, y, z], [(max(r * np.cos(t), 0), r * np.sin(t)) for t in np.linspace(-PI / 2, PI / 2, steps)], "enamel", sides)
        for first, last, sides in ((0, 1, 24), (2, 3, 12)):
            with m.only(first, last), m.same("belt of the ball"):
                m.lathe([x, y, z], [(r * 0.985, -0.30), (r + 0.10, -0.26), (r + 0.10, 0.26), (r * 0.985, 0.30)], "team", sides)
        for n in range(6):
            t = (n + 0.5) * PI / 3
            with m.only(0, 2), m.same("leg of the ball"), at(m, x, 0, z, t):
                m.tube([0, 0.4, r + 0.12], [0, y + 0.1, r + 0.02], 0.15, "pale", 7)
                m.box([0, 0.50, r + 0.12], [0.6, 0.2, 0.6], "gun")
                with m.only(0, 1):
                    m.tube([0, 0.7, r + 0.1], [np.sin(PI / 3) * r, y - 0.4, np.cos(PI / 3) * r], 0.05, "gun", 4, False, ends=False)
        with m.only(3):
            m.lathe([x, 0.4, z], [(r * 0.95, 0), (r * 0.95, 1.4)], "shadow", 6)
        with m.only(0, 2), m.same("top of the ball"):
            m.lathe([x, y + r - 0.10, z], [(0.75, 0), (0.75, 0.22)], "team", 12, cap="antiskid")
            m.lathe([x, y + r + 0.12, z], [(0.22, 0), (0.22, 0.45), (0.32, 0.48), (0.32, 0.62)], ["steel", "gun", "gun"], 8, cap="gun")
        with m.only(0, 1), m.same("stair of the ball"):
            for n in range(12):
                t, u = PI * (0.50 + 0.055 * n), -0.15 + 1.35 * n / 11
                m.box([x + np.sin(t) * np.cos(u) * (r + 0.28), y + np.sin(u) * (r + 0.28), z + np.cos(t) * np.cos(u) * (r + 0.28)], [0.42, 0.05, 0.42], "gun", bottom=True)
    with m.only(0, 2):
        m.box([5.7, 5.95, -0.55], [0.75, 0.10, 5.2], "antiskid", bottom=True)
        for x in (5.34, 6.06):
            parts.handrail(m, [[x, 6.0, z] for z in (-3.1, -1.4, 0.3, 2.0)], 0.8, 0.03, "rail of the bridge", material="yellow")
    # The rack: pipes of several colours run over frames through the whole works.
    for n, (z, paint, r) in enumerate(((-1.20, "steel", 0.21), (-0.72, "team", 0.17), (-0.30, "yellow", 0.13), (0.12, "enamel", 0.19))):
        with m.only(0, 2):
            m.tube([-8.0, 2.85 + r, z], [3.0, 2.85 + r, z], r, paint, 8)
    with m.only(3):
        m.box([-2.5, 2.95, -0.55], [11.0, 0.26, 1.6], "pale", "team", bottom=True)
    for x in (-7.6, -4.2, -0.8, 2.6):
        with m.same("frame of the rack"):
            with m.only(0, 2):
                m.box([x, 2.74, -0.55], [0.24, 0.24, 2.1], "pale", bottom=True)
                for z in (-1.45, 0.35):
                    m.box([x, 1.5, z], [0.22, 2.4, 0.22], "pale")
    with m.only(0, 2):
        for z, x in ((-1.20, 3.0), (0.12, 3.0)):
            m.hose([[x, 3.05, z], [x + 0.3, 3.0, z], [x + 0.5, 2.6, z * 1.2], [x + 0.55, 1.0, z * 1.6], [x + 0.9, 0.75, z * 2.0], [x + 2.6, 0.75, z * 2.0 + (0.8 if z > 0 else -0.8)]], 0.18, "steel", 7)
        for x, z in ((-6.4, -2.6), (-3.2, -3.1), (-0.6, -3.1)):
            m.hose([[x + 0.5, 2.0, z], [x + 0.5, 2.0, -1.9], [x + 0.5, 2.3, -1.45], [x + 0.5, 2.9, -1.2]], 0.16, "steel", 7)
    # The cooler: a box on legs, and one great fan in its roof that turns.
    cx, cz = -5.9, 3.8
    m.box([cx, 2.35, cz], [4.2, 1.10, 4.0], "enamel", bottom=True, bevel=0.06)
    with m.only(0, 2):
        for x in (-1.85, 1.85):
            for z in (-1.75, 1.75):
                with m.same("leg of the cooler"):
                    m.box([cx + x, 1.15, cz + z], [0.28, 1.6, 0.28], "pale")
        m.box([cx, 2.35, cz + 2.02], [3.7, 0.70, 0.07], "grille", bottom=True)
        m.box([cx + 2.12, 2.35, cz], [0.07, 0.70, 3.5], "grille", bottom=True)
        m.box([cx, 1.0, cz], [2.4, 1.2, 2.4], "shadow", bevel=0.05)
    for first, last, sides in ((0, 1, 24), (2, 3, 12)):
        with m.only(first, last):
            m.lathe([cx, 2.9, cz], [(1.92, 0), (1.80, 0.70), (1.62, 0.70), (1.66, 0.06)], ["team", "team", "dark"], sides, cap="dark")
    m.part = 3
    for n in range(5):
        with at(m, cx, 3.40, cz, n * 2 * PI / 5), m.same("blade"):
            m.solid([[[-0.20, -0.02, 0.25], [0.20, 0.10, 0.25], [0.34, 0.12, 1.54], [-0.34, -0.06, 1.54]], [[0.20, 0.05, 0.25], [-0.20, -0.07, 0.25], [-0.34, -0.11, 1.54], [0.34, 0.07, 1.54]]], "pale")
    with m.only(0, 2):
        m.lathe([cx, 3.28, cz], [(0.32, 0), (0.32, 0.22), (0.18, 0.32)], "yellow", 10, cap="yellow")
    m.part = 0
    # The room of the engineers, with glass to the front.
    m.box([0.2, 1.65, 4.3], [4.2, 2.5, 2.8], "enamel", bevel=0.06)
    m.box([0.2, 3.0, 4.4], [4.6, 0.26, 3.3], "team", bottom=True, bevel=0.05)
    m.box([-0.35, 1.95, 5.72], [2.7, 1.1, 0.08], "glass", bottom=True)
    with m.only(0, 2):
        m.box([1.65, 1.4, 5.72], [0.8, 1.9, 0.07], "pale", bottom=True, bevel=0.02)
        m.box([2.32, 1.95, 4.3], [0.08, 1.0, 1.8], "glass", bottom=True)
        m.box([1.1, 3.4, 4.0], [1.3, 0.6, 1.1], "shadow", "grille", bevel=0.04)
        m.lathe([-1.3, 3.1, 3.6], [(0.06, 0), (0.05, 1.7), (0.15, 1.75), (0.0, 2.0)], ["gun", "gun", "lamp"], 7)
    flare_stack(m, 2.6, -5.9, 11.0, "steel", "pale")
    for n, (x, z) in enumerate(((-8.3, 0.9), (-8.3, 1.6), (8.2, 0.0))):
        barrel(m, x, 0.4, z, "team" if n else "yellow", name="barrel")
    for x, z in ((-8.4, 6.2), (3.0, 6.4), (8.3, 5.9), (8.3, -6.0)):
        lamppost(m, x, z)
    with m.only(0, 2):       # valves in front of the balls
        m.tube([3.1, 0.75, 4.2], [3.1, 0.75, -2.0], 0.16, "steel", 7)
        for z in (3.4, 1.6):
            with m.same("valve"):
                m.tube([3.1, 0.7, z], [3.1, 1.35, z], 0.06, "gun", 5)
                m.lathe([3.1, 1.3, z], [(0.06, 0), (0.30, 0.02), (0.30, 0.09), (0.06, 0.11)], "red", 10)
    return m


# ---- The Soviet Union ----

def ironward_goldworks():
    """A bottle of brick, as high as a house, in which gold melts. An iron belt feeds it from the pit behind the bay, a thin chimney stands beside it, and in front hangs the crucible."""
    m = Fine(1536, 163)
    bay = -5.7
    ground_with_bay(m, 24, 18, bay, 2.7, -0.8, edge="caution", line="ochre")
    # The bay: walls of brick, and a gate of iron with a red beam.
    for side in (-1, 1):
        with m.same("wall of the bay"):
            m.box([bay + side * 3.02, 1.10, 2.6], [0.52, 1.40, 6.6], "brick", bevel=0.04)
            m.box([bay + side * 3.02, 1.87, 2.6], [0.70, 0.16, 6.8], "iron", bevel=0.03)
        with m.same("post of the gate"):
            m.box([bay + side * 3.05, 3.0, 6.6], [0.85, 5.20, 0.95], "brick", bevel=0.05)
            m.box([bay + side * 3.05, 5.72, 6.6], [1.10, 0.28, 1.20], "iron", bevel=0.04)
            with m.only(0, 2):
                m.box([bay + side * 3.05, 0.75, 6.6], [1.0, 0.7, 1.10], "iron", bevel=0.04)
                m.lathe([bay + side * 3.05, 5.86, 6.6], [(0.16, 0), (0.12, 0.25), (0.26, 0.32), (0.22, 0.75), (0.0, 0.95)], ["gun", "gun", "brine", "gun"], 8)
    m.box([bay, 5.15, 6.6], [6.2, 0.75, 0.60], "team", "team", bottom=True, bevel=0.05)
    with m.only(0, 2):
        for y in (4.82, 5.48):
            m.box([bay, y, 6.6], [5.4, 0.12, 0.74], "iron", bottom=True)
        for x in (-1.5, 0, 1.5):
            with m.same("lamp of the gate"):
                m.lathe([bay + x, 4.35, 6.6], [(0.30, 0), (0.10, 0.26), (0.04, 0.45)], "gun", 10)
                m.disc([bay + x, 4.36, 6.6], [0, -1, 0], 0.26, "brine", 10)
    # The pit, with a heap of gold in a box of iron.
    tub(m, [(bay - 2.1, -1.15), (bay + 2.1, -1.15), (bay + 2.1, -3.7), (bay - 2.1, -3.7)], [(bay - 2.6, -0.85), (bay + 2.6, -0.85), (bay + 2.6, -4.0), (bay - 2.6, -4.0)], 0.4, 1.85, 0.18, "iron", "iron", "iron")
    heap(m, bay - 2.3, bay + 2.3, -3.85, -1.02, 1.50, 0.80, 22, 6, (0.17, 0.32), 0.7, ("ore", "ore_lump"))
    # The engine house behind it, and the wheel that drives the belt.
    gable(m, bay - 0.2, -6.5, 8.8, 3.9, 0.4, 4.0, 5.7, "brick", "red", "engine house", 0.35)
    with m.only(0, 2):
        for x in (-3.4, -1.7, 0.0, 1.7, 3.4):
            with m.same("pillar"):
                m.box([bay - 0.2 + x + (0.45 if x == 0 else 0), 2.2, -4.5], [0.42, 3.6, 0.26], "iron", bottom=True, bevel=0.03)
        for x in (-2.55, 2.55):
            with at(m, bay - 0.2 + x, 0, 0):
                arched(m, 0.95, 1.9, 1.5, -4.52, "lit", "gun", name="window of the engine house")
        m.box([bay + 1.6, 5.9, -6.5], [1.5, 0.7, 1.2], "iron", "red", bevel=0.04)
    wx, wy, wz = bay - 1.9, 4.7, -4.05
    with m.only(0, 2):
        m.tube([wx, wy, -5.8], [wx, wy, wz + 0.35], 0.28, "gun", 10)
        m.box([wx, 3.0, -4.35], [0.9, 3.4, 0.30], "iron", bottom=True)
    m.part = 3
    circle = lambda z, r, sides: [[wx + r * np.cos(t), wy + r * np.sin(t), wz + z] for t in np.linspace(0, 2 * PI, sides, endpoint=False)]
    for first, last, sides in ((0, 1, 28), (2, 3, 14)):
        with m.only(first, last), m.same("wheel"):
            m.sheet([circle(z, r, sides) for z, r in ((-0.22, 1.42), (-0.22, 1.80), (0.22, 1.80), (0.22, 1.42), (-0.22, 1.42))], "bronze", True, 30, coarse=(range(5), range(sides + 1)))
            m.sheet([circle(z, r, sides) for z, r in ((-0.26, 0.42), (0.34, 0.42), (0.34, 0.0001))], "gun", True, 30, coarse=(range(3), range(sides + 1)))
    for n in range(14):
        t = n * PI / 7
        with m.only(0, 2), m.same("tooth of the wheel"):
            m.tube([wx + 1.76 * np.cos(t), wy + 1.76 * np.sin(t), wz], [wx + 2.08 * np.cos(t), wy + 2.08 * np.sin(t), wz], 0.20, "bronze", 4, False)
    for n in range(6):
        t = n * PI / 3
        with m.same("spoke of the wheel"):
            m.beam([wx + 0.35 * np.cos(t), wy + 0.35 * np.sin(t), wz], [wx + 1.50 * np.cos(t), wy + 1.50 * np.sin(t), wz], 0.24, "iron")
    m.part = 0
    # The smelter: a bottle of brick with hoops of iron, and mouths of fire around its foot.
    kx, kz = 4.6, -3.2
    body = [(4.15, 0.4), (4.15, 1.0), (4.0, 1.1), (4.05, 3.0), (3.75, 4.4), (3.05, 5.9), (2.25, 7.3), (1.72, 8.7), (1.55, 10.2), (1.60, 11.4)]
    m.lathe([kx, 0, kz], body, ["iron", "iron"] + ["brick"] * 7, 24)
    m.lathe([kx, 0, kz], [(1.60, 11.4), (1.95, 11.55), (1.95, 12.15), (1.45, 12.15), (1.35, 11.7)], ["iron", "red", "iron", "gun"], 16)
    pool(m, kx, 11.72, kz, 1.38, "melt")
    width = lambda y: np.interp(y, [p[1] for p in body], [p[0] for p in body])
    for y in (3.15, 5.2, 7.0, 8.9, 10.3):
        for first, last, sides in ((0, 1, 24), (2, 2, 12)):
            with m.only(first, last):
                m.lathe([kx, 0, kz], [(width(y) + 0.07, y - 0.14), (width(y + 0.28) + 0.09, y + 0.14)], "iron", sides)
    for n in range(8):
        t = (n - 0.0) * PI / 4
        with m.only(0, 2), at(m, kx, 0, kz, t):
            with m.same("rib of the smelter"), at(m, angle=PI / 8):
                m.box([0, 2.0, 4.05], [0.55, 3.2, 0.50], "iron", bevel=0.04, taper=(0.8, 0.7))
            if n in (0, 1, 2, 7, 6):
                arched(m, 1.35, 1.55, 1.15, 3.98, "melt", "iron", 0.20, 0.30, name="mouth of fire")
    with m.only(3):
        for t in (0, PI / 4, -PI / 4):
            with at(m, kx, 0, kz, t):
                m.box([0, 1.85, 4.05], [1.3, 1.5, 0.2], "melt")
    # Charging floor around the neck, where the belt arrives.
    for first, last, sides in ((0, 1, 20), (2, 3, 10)):
        with m.only(first, last):
            m.lathe([kx, 0, kz], [(1.7, 8.75), (2.75, 9.15), (2.75, 9.38), (1.6, 9.38)], ["iron", "red", "antiskid"], sides)
    parts.handrail(m, [[kx + p, 9.38, kz + q] for p, q in ring(14, 2.65) + ring(14, 2.65)[:1]], 0.8, 0.035, "rail of the smelter")
    # The belt of iron.
    foot, top = [bay + 1.4, 2.0, -2.4], [kx - 1.35, 10.15, -3.1]
    conveyor(m, foot, top, 0.78, "iron", "gun", 12, "belt", 10)
    with m.only(0, 2):
        for t in (0.34, 0.66):
            p = np.array(foot) * (1 - t) + np.array(top) * t
            for s in (-1, 1):
                m.beam([p[0], p[1] - 0.2, p[2] + s * 0.62], [p[0], 0.4, p[2] + s * 1.2], 0.28, "iron")
            with m.only(0, 1):
                for u, v in ((0.0, 0.5), (0.5, 0.92)):
                    y0, y1 = 0.4 + (p[1] - 0.6) * u, 0.4 + (p[1] - 0.6) * v
                    m.beam([p[0], y0, p[2] - 1.2 + 0.58 * u], [p[0], y1, p[2] + 1.2 - 0.58 * v], 0.14, "gun")
    with m.only(3):
        p = (np.array(foot) + np.array(top)) / 2
        m.box([p[0], p[1] / 2, p[2]], [0.35, p[1], 1.6], "iron")
    # The tall chimney, and the flue to it.
    x, z, high = 10.0, -6.9, 18.0
    m.box([x, 1.5, z], [2.6, 2.2, 2.6], "brick", "iron", bevel=0.05)
    with m.only(0, 2):
        m.lathe([x, 0, z], [(1.10, 2.6), (1.10, 3.0), (0.98, 3.1), (0.72, high - 1.3), (0.98, high - 1.1), (0.98, high - 0.5), (0.66, high - 0.5)], ["iron", "iron", "brick", "iron", "red", "gun"], 14, cap="black")
        for y in (6.0, 9.5, 13.0):
            m.lathe([x, 0, z], [(0.98 - (y - 3) * 0.0195 + 0.06, y), (0.98 - (y - 3) * 0.0195 + 0.05, y + 0.22)], "iron", 14)
        m.hose([[kx + 2.9, 5.2, kz - 1.8], [kx + 4.2, 5.2, kz - 2.8], [x - 0.8, 5.0, z + 0.5]], 0.55, "iron", 10)
    with m.only(3):
        m.lathe([x, 0, z], [(1.05, 2.6), (0.74, high - 1.0), (0.9, high - 0.5)], ["brick", "iron"], 7, cap="black")
    parts.ladder(m, [x, 2.6, z + 1.2], [x, high - 1.0, z + 0.85], 0.5, name="chimney ladder")
    # The crucible hangs in front between two frames. Liquid gold runs to it from the smelter, and bars cool below.
    px, pz = 5.6, 5.2
    for side in (-1, 1):
        with m.same("frame of the crucible"):
            for d in (-1, 1):
                m.beam([px + side * 3.0, 0.4, pz + d * 1.5], [px + side * 2.7, 5.5, pz + d * 0.15], 0.34, "iron")
            m.box([px + side * 2.95, 0.55, pz], [0.9, 0.35, 3.8], "iron", bevel=0.03)
            with m.only(0, 2):
                m.beam([px + side * 2.85, 2.9, pz - 0.85], [px + side * 2.85, 2.9, pz + 0.85], 0.22, "gun")
    m.box([px, 5.65, pz], [6.9, 0.60, 0.75], "team", "team", bottom=True, bevel=0.05)
    with m.only(0, 2):
        m.box([px, 6.15, pz], [1.5, 0.6, 1.1], "iron", bevel=0.05)
        for side in (-1, 1):
            m.tube([px + side * 1.65, 3.35, pz], [px + side * 1.65, 5.5, pz], 0.09, "gun", 6, ends=False)
            m.tube([px + side * 1.30, 3.35, pz], [px + side * 1.85, 3.35, pz], 0.22, "bronze", 10)
    m.lathe([px, 0, pz], [(0.75, 1.75), (1.10, 1.95), (1.42, 3.0), (1.50, 4.05), (1.66, 4.10), (1.66, 4.38), (1.38, 4.38), (1.34, 4.12)], ["iron", "iron", "iron", "bronze", "bronze", "gun", "gun"], 18)
    pool(m, px, 4.14, pz, 1.36, "melt")
    with m.only(0, 2):
        m.lathe([px, 0, pz], [(1.36, 2.65), (1.43, 2.85)], "bronze", 18)
        with along(m, [px - 0.3, 4.75, pz - 1.2], [kx + 0.2, 5.4, kz + 2.9]) as long:
            m.box([0, 0, long / 2], [0.70, 0.22, long], "iron", bottom=True)
            gleam(m, -0.24, 0.24, 0, long, 0.15, "melt")
            for s in (-0.32, 0.32):
                m.box([s, 0.18, long / 2], [0.10, 0.28, long], "iron", bottom=True)
    m.box([px, 0.62, pz + 0.3], [4.2, 0.44, 2.5], "iron", bevel=0.04)
    for n in range(6):
        with m.only(0, 2), m.same("mould"):
            gleam(m, px - 1.87 + n * 0.66, px - 1.43 + n * 0.66, pz - 0.30, pz + 1.40, 0.87, "melt")
    with m.only(3):
        gleam(m, px - 1.87, px + 1.87, pz - 0.30, pz + 1.40, 0.88, "melt")
    ingots(m, 0.2, 0.4, 6.4, 0.1)
    ingots(m, 0.4, 0.4, 3.9, -0.08, (4, 3))
    ingots(m, 10.3, 0.4, 5.2, PI / 2, (4, 3, 2))
    with m.only(0, 2):       # coal beside the smelter
        for n, (x, z, r) in enumerate(((10.2, 0.6, 1.1), (10.6, -0.6, 0.8), (9.9, -1.3, 0.7))):
            m.lathe([x, 0.4, z], [(r, 0), (r * 0.75, r * 0.45), (r * 0.25, r * 0.75), (0, r * 0.8)], "coal", 9)
    for x, z in ((-11.2, 7.4), (-11.2, 6.6), (-10.4, 7.5)):
        barrel(m, x, 0.4, z, "red" if z > 7 else "rust", name="barrel")
    for x, z in ((-11.3, 1.0), (-1.6, 8.3), (11.3, 7.6)):
        lamppost(m, x, z, high=2.0)
    return m


def coal(s):
    return np.array([0.075, 0.072, 0.070]) * (0.4 + 1.3 * noise(s.P, 0.22, 165))[..., None], 0.7, 0.1, 0, 0.12 * noise(s.P, 0.22, 165)


Finish.coal = staticmethod(coal)


def ironward_oilworks():
    """A pump nods in front of a boiler house of brick. Its oil goes to a copper still and to two dark tanks with rivets. A flare burns behind."""
    m = Fine(1536, 164)
    m.slab([(-10, 5.9), (-8.9, 7), (8.9, 7), (10, 5.9), (10, -5.9), (8.9, -7), (-8.9, -7), (-10, -5.9)], 0, 0.4, "concrete", bevel=0.05)
    # The pump: a frame like an A, a long beam with a round head over the well, and a flywheel at its other end.
    z, pivot = 2.9, np.array([-4.3, 6.3, 2.9])
    m.box([-3.6, 0.62, z], [8.6, 0.46, 3.0], "iron", bevel=0.04)
    for d in (-1, 1):
        with m.same("leg of the pump"):
            for x in (-1.5, 1.3):
                m.beam([pivot[0] + x, 0.8, z + d * 1.15], [pivot[0] + 0.12 * x, pivot[1] - 0.2, z + d * 0.38], 0.32, "iron")
            with m.only(0, 2):
                m.beam([pivot[0] - 0.92, 2.8, z + d * 0.86], [pivot[0] + 0.82, 2.8, z + d * 0.86], 0.20, "gun")
                m.beam([pivot[0] - 0.55, 4.5, z + d * 0.62], [pivot[0] + 0.50, 4.5, z + d * 0.62], 0.18, "gun")
    with m.only(0, 2):
        m.tube(pivot + [0, 0, -0.75], pivot + [0, 0, 0.75], 0.36, "bronze", 12)
        parts.ladder(m, [pivot[0] + 1.45, 0.8, z + 1.3], [pivot[0] + 0.25, 6.0, z + 0.55], 0.5, (0, 0.0, 1), name="pump ladder")
    front, rear = pivot + [-3.7, 0.95, 0], pivot + [3.7, -0.55, 0]
    with along(m, rear, front) as long:
        m.box([0, 0.12, long / 2], [0.52, 0.80, long], "team", bottom=True, bevel=0.05)
        with m.only(0, 2):
            for y in (-0.32, 0.56):
                m.box([0, y, long / 2], [0.80, 0.12, long], "iron", bottom=True)
            for n in range(5):
                with m.same("rib of the beam"):
                    m.box([0, 0.12, long * (n + 0.5) / 5], [0.66, 0.76, 0.12], "gun", bottom=True)
    # The head is a piece of a wheel whose middle is the pivot, so that the rod always hangs straight.
    reach = np.hypot(3.7, 0.95) + 0.65
    outer = [pivot + [-reach * np.cos(t), reach * np.sin(t), 0] for t in np.linspace(-0.34, 0.66, 6)]
    inner = [pivot + [-(reach - 1.05) * np.cos(t), (reach - 1.05) * np.sin(t), 0] for t in np.linspace(0.44, 0.06, 2)]
    shape = outer + inner
    lo, hi = [p + [0, 0, -0.36] for p in shape], [p + [0, 0, 0.36] for p in shape]
    count = len(shape)
    m.solid([hi[::-1], lo] + [[hi[n], hi[(n + 1) % count], lo[(n + 1) % count], lo[n]] for n in range(count)], "team", 0.04)
    wellx = pivot[0] - reach + 0.05
    with m.only(0, 2):
        for d in (-0.16, 0.16):
            m.tube([wellx, pivot[1] - 0.2, z + d], [wellx, 3.3, z + d], 0.045, "gun", 5, ends=False)
        m.box([wellx, 3.25, z], [0.30, 0.18, 0.62], "bronze", bottom=True)
        m.tube([wellx, 1.6, z], [wellx, 3.2, z], 0.08, "steel", 6, ends=False)
    m.lathe([wellx, 0.4, z], [(0.55, 0), (0.55, 0.45), (0.30, 0.55), (0.30, 1.25), (0.42, 1.3), (0.42, 1.5), (0.16, 1.75)], ["gun", "gun", "red", "gun", "gun", "bronze"], 12, cap="gun")
    # The crank with its rod, and the flywheel that turns before it.
    cx, cy = rear[0] - 0.1, 2.55
    m.box([cx + 0.2, 1.65, z - 0.55], [2.0, 1.8, 1.5], "red", "iron", bevel=0.06)
    with m.only(0, 2):
        m.tube([cx, cy, z - 0.9], [cx, cy, z + 1.25], 0.22, "gun", 10)
        for d in (-0.30, 0.34):
            m.beam([cx + 0.25, cy + 0.5, z + d], [rear[0], rear[1] - 0.1, z + d * 0.9], 0.18, "steel")
        m.tube([rear[0], rear[1] - 0.1, z - 0.5], [rear[0], rear[1] - 0.1, z + 0.5], 0.17, "bronze", 8)
    m.part = 3
    wz = z + 0.95
    circle = lambda s, r, sides: [[cx + r * np.cos(t), cy + r * np.sin(t), wz + s] for t in np.linspace(0, 2 * PI, sides, endpoint=False)]
    for first, last, sides in ((0, 1, 28), (2, 3, 14)):
        with m.only(first, last), m.same("flywheel"):
            m.sheet([circle(s, r, sides) for s, r in ((-0.16, 1.42), (-0.16, 1.74), (0.16, 1.74), (0.16, 1.42), (-0.16, 1.42))], "bronze", True, 30, coarse=(range(5), range(sides + 1)))
            m.sheet([circle(s, r, sides) for s, r in ((-0.2, 0.36), (0.26, 0.36), (0.26, 0.0001))], "gun", True, 30, coarse=(range(3), range(sides + 1)))
    for n in range(6):
        t = n * PI / 3
        with m.same("spoke of the flywheel"):
            m.beam([cx + 0.3 * np.cos(t), cy + 0.3 * np.sin(t), wz], [cx + 1.48 * np.cos(t), cy + 1.48 * np.sin(t), wz], 0.18, "iron")
    with m.only(0, 2):
        m.box([cx, cy + 1.22, wz], [1.0, 0.42, 0.26], "red", bottom=True, bevel=0.03)
    m.part = 0

    # The boiler house: brick, arches with light, a roof of red plates, and its chimney.
    hx, hz = -5.3, -4.0
    gable(m, hx, hz, 7.6, 4.4, 0.4, 3.9, 5.7, "brick", "red", "boiler house", 0.35)
    with m.only(0, 2):
        for x in (-3.6, -1.2, 1.2, 3.6):
            with m.same("pillar"):
                m.box([hx + x, 2.1, hz + 2.28], [0.42, 3.4, 0.24], "iron", bottom=True, bevel=0.03)
        for x in (-2.4, 0.0, 2.4):
            with at(m, hx + x, 0, 0):
                arched(m, 1.15, 2.0, 1.2, hz + 2.22, "brine" if x == 0 else "lit", "gun", name="window" + ("" if x else " of fire"))
        m.box([hx + 3.84, 1.6, hz], [0.12, 2.3, 1.5], "iron", bottom=True, bevel=0.03)
    x, high = -8.6, 14.5
    with m.only(0, 2):
        m.lathe([x, 0, -5.9], [(1.0, 0.4), (1.0, 1.4), (0.84, 1.5), (0.60, high - 1.0), (0.80, high - 0.85), (0.80, high - 0.35), (0.54, high - 0.35)], ["iron", "iron", "brick", "iron", "red", "gun"], 14, cap="black")
        for y in (5.0, 8.0, 11.0):
            m.lathe([x, 0, -5.9], [(0.84 - (y - 1.5) * 0.0209 + 0.06, y), (0.84 - (y - 1.5) * 0.0209 + 0.05, y + 0.2)], "iron", 14)
    with m.only(3):
        m.lathe([x, 0, -5.9], [(0.9, 0.4), (0.64, high - 0.9), (0.76, high - 0.35)], ["brick", "iron"], 7, cap="black")
    # The still: a belly of copper with a long neck that bends down.
    sx, sz = 1.6, -2.6
    m.lathe([sx, 0, sz], [(1.55, 0.4), (1.55, 1.5), (1.38, 1.6)], ["brick", "iron"], 16)
    m.lathe([sx, 0, sz], [(1.35, 1.6), (1.55, 2.6), (1.50, 3.7), (1.15, 4.7), (0.62, 5.4), (0.40, 6.3), (0.36, 7.2)], "still_copper", 16)
    with m.only(0, 2):
        for y, r in ((2.6, 1.58), (3.75, 1.53)):
            m.lathe([sx, 0, sz], [(r + 0.03, y - 0.10), (r + 0.03, y + 0.10)], "gun", 16)
        m.face([[sx - 0.5, 0.65, sz + 1.58], [sx + 0.5, 0.65, sz + 1.58], [sx + 0.5, 1.25, sz + 1.58], [sx - 0.5, 1.25, sz + 1.58]], "brine")
        m.hose([[sx, 7.1, sz], [sx + 0.05, 7.7, sz], [sx + 0.45, 8.05, sz - 0.05], [sx + 0.95, 7.8, sz - 0.1], [sx + 2.6, 6.2, sz - 0.4], [sx + 3.6, 5.9, sz - 0.6]], 0.30, "still_copper", 9)
    with m.only(3):
        m.beam([sx, 7.4, sz], [sx + 3.6, 5.9, sz - 0.6], 0.5, "still_copper")
    # Two tanks of iron plates, with roofs of red.
    for k, (x, z_, r, high) in enumerate(((6.6, -3.5, 3.0, 5.6), (6.9, 3.4, 2.4, 3.9))):
        for first, last, sides in ((0, 1, 24), (2, 3, 14)):
            with m.only(first, last), m.same(f"tank {k}"):
                m.lathe([x, 0.4, z_], [(r, 0), (r, high / 3), (r, high * 2 / 3), (r, high)], ["iron", "iron_", "iron"], sides)
                m.lathe([x, 0.4, z_], [(r + 0.12, high), (r + 0.12, high + 0.22), (0.5, high + 1.15)], ["gun", "red"], sides, cap="gun")
        with m.only(0, 2):
            for t in (1 / 3, 2 / 3):
                m.lathe([x, 0.4, z_], [(r + 0.07, high * t - 0.09), (r + 0.07, high * t + 0.09)], "gun", 24)
            m.lathe([x, 0.4, z_], [(0.32, high + 1.1), (0.32, high + 1.4), (0.50, high + 1.45), (0.0, high + 1.75)], ["gun", "red", "red"], 10)
        with m.only(0, 1):
            for n in range(12):
                with at(m, x, 0.4, z_, n * PI / 6), m.same(f"stay of tank {k}"):
                    m.box([0, high / 2, r + 0.04], [0.16, high, 0.12], "gun")
        parts.ladder(m, [x - 0.8, 0.4, z_ + r + 0.12], [x - 0.8, high + 0.6, z_ + r + 0.05], 0.5, name=f"ladder of tank {k}")
        with m.only(0, 2), m.same(f"gauge {k}"):
            m.box([x + 0.5, 0.4 + high * 0.55, z_ + r + 0.06], [0.42, high * 0.6, 0.16], "gun", bottom=True, bevel=0.03)
            m.box([x + 0.5, 0.4 + high * 0.48, z_ + r + 0.15], [0.20, high * 0.40, 0.03], "brine", bottom=True)
    # Thick pipes on the ground, from the well to the still, and from the still to the tanks.
    with m.only(0, 2):
        for path, r, paint in (([[wellx + 0.3, 1.2, z], [wellx + 0.6, 1.2, z - 0.9], [wellx + 0.7, 1.0, z - 2.2], [wellx + 1.1, 0.95, z - 2.7], [-0.6, 0.95, z - 2.7], [0.1, 0.95, -0.4], [0.5, 1.1, -1.6]], 0.22, "steel"),
                               ([[sx + 1.4, 2.1, sz + 0.6], [sx + 2.0, 2.1, sz + 1.2], [sx + 2.3, 1.7, sz + 1.6], [sx + 2.3, 1.1, sz + 2.2], [sx + 2.3, 0.95, sz + 3.2], [sx + 2.3, 0.95, 3.2], [4.6, 0.95, 3.4]], 0.26, "bronze"),
                               ([[sx + 1.45, 3.1, sz], [sx + 2.2, 3.1, sz - 0.4], [3.7, 3.1, -3.4]], 0.24, "steel"),
                               ([[6.8, 0.9, -0.55], [6.8, 0.9, 1.1]], 0.26, "steel")):
            m.hose(path, r, paint, 8)
        flange(m, [-4.2, 0.95, z - 2.7], [1, 0, 0], 0.22)
        flange(m, [sx + 2.3, 0.95, 1.6], [0, 0, 1], 0.26)
        flange(m, [6.8, 0.9, 0.3], [0, 0, 1], 0.26)
        for x, z_ in ((-2.4, z - 2.7), (sx + 2.3, 2.4)):
            with m.same("valve"):
                m.tube([x, 0.9, z_], [x, 1.65, z_], 0.07, "gun", 6)
                m.lathe([x, 1.6, z_], [(0.07, 0), (0.36, 0.02), (0.36, 0.10), (0.07, 0.12)], "red", 12)
    flare_stack(m, 2.3, -6.0, 11.5, "rust", "gun")
    for n, (x, z_) in enumerate(((1.6, 5.7), (2.3, 6.0), (2.2, 5.2), (3.0, 5.6), (-9.2, -0.4), (-9.1, 0.4))):
        barrel(m, x, 0.4, z_, "red" if n % 2 else "rust", name="barrel")
    for x, z_ in ((-9.3, 6.1), (3.4, 6.5), (9.4, 0.0)):
        lamppost(m, x, z_, high=2.0)
    return m


def iron_(s):
    """The middle row of plates is a little lighter."""
    return iron(s, (0.175, 0.166, 0.160))


Finish.iron_ = staticmethod(iron_)

MODELS = {"concord-goldworks": (concord_goldworks, "buildings"), "ironward-goldworks": (ironward_goldworks, "buildings"),
          "concord-oilworks": (concord_oilworks, "buildings"), "ironward-oilworks": (ironward_oilworks, "buildings")}
