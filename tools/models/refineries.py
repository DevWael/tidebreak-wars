"""The refineries of both unions: gold comes in by truck, oil comes in by pipe."""
from contextlib import contextmanager

import numpy as np

from make_models import UP, lines, noise, smooth, turn, unit
from models.arsenal_soviet import arched, barrel, caution, lit, ochre  # noqa: F401  some of these names are kinds of paint
from models.economy import gold, heap, nugget, nugget_paint, tipped, tub  # noqa: F401
from models.ironward import brick, brine, bronze, flange, iron  # noqa: F401
from shapes import Finish


@contextmanager
def at(m, x=0.0, y=0.0, z=0.0, angle=0.0, tilt=0.0):
    """What is made inside stands here, turned and tilted, on top of any place that is set already."""
    before = m.at, m.way
    c, s = np.cos(tilt), np.sin(tilt)
    m.at, m.way = before[1] @ np.array([x, y, z], float) + before[0], before[1] @ turn(angle) @ np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    yield
    m.at, m.way = before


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


def lamppost(m, x, z, y=0.4, high=1.5):
    with m.only(0, 1), m.same("lamppost"):
        m.lathe([x, y, z], [(0.13, 0), (0.07, 0.15), (0.06, high), (0.16, high + 0.05), (0.14, high + 0.30), (0.04, high + 0.38)], ["gun", "gun", "gun", "white_lamp", "gun"], 8)


# ---- NATO ----

# ---- The Soviet Union ----

def coal(s):
    return np.array([0.075, 0.072, 0.070]) * (0.4 + 1.3 * noise(s.P, 0.22, 165))[..., None], 0.7, 0.1, 0, 0.12 * noise(s.P, 0.22, 165)


Finish.coal = staticmethod(coal)


def iron_(s):
    """The middle row of plates is a little lighter."""
    return iron(s, (0.175, 0.166, 0.160))


Finish.iron_ = staticmethod(iron_)

MODELS = {}    # the refineries themselves are in tools/blender/models now; other models still use these paints
