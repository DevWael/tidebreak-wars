"""The great weapons of the countries of the Soviet Union, the largest things in a base. Each has one idea that is seen from above at once: a lake
behind one blue gate, a bomber as wide as its base, a dragon whose spines are rockets, a fan over a volcano, a honeycomb full of drones.

All five move when they fire (Moves = 1 in game/BuildingModels.cs: part 1 goes up 3.4 m). What comes out then lies inside or under the ground before,
where the oven finds no light: its paint glows a little, and it is made in "with m.whole()", or it would be left out."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import paints  # noqa: E402
import soviet as so
from kit import Forge
from make_models import UP, noise, smooth
from soviet import TURN, around, block, spun
from soviet_defences import niche  # its paints come with it

LIFT = 3.4      # how far part 1 goes up


# ---- Paint ----

def lake(s):
    """Deep water, quite still. It holds little red, or it would take the sand of Egypt."""
    ripple = smooth(0.50, 0.72, noise(s.P * [0.45, 1, 1.5], 0.9, 501))[..., None]
    return np.array([0.03, 0.40, 0.50]) * (1 - ripple) + np.array([0.12, 0.70, 0.76]) * ripple, 0.10, 0.0, 0.06 + 0.10 * ripple[..., 0], 0.02 * ripple[..., 0]


def torrent(s):
    """Water that falls: white streaks along its way."""
    streak = np.clip(0.85 * noise(s.P * [1.0, 0.16, 0.16], 0.55, 502) + 0.45 * noise(s.P * [1, 0.4, 0.4], 0.35, 503) - 0.12, 0, 1)
    white = smooth(0.38, 0.62, streak)[..., None]
    return np.array([0.10, 0.58, 0.72]) * (1 - white) + np.array([0.80, 0.97, 1.0]) * white, 0.4, 0.0, 0.13 + 0.19 * white[..., 0], 0.03 * white[..., 0]


def foam(s):
    """The basin, where the water comes down."""
    white = smooth(0.44, 0.60, noise(s.P * [0.8, 1, 0.8], 0.8, 504))[..., None]
    return np.array([0.08, 0.54, 0.66]) * (1 - white) + np.array([0.80, 0.97, 1.0]) * white, 0.6, 0.0, 0.12 + 0.12 * white[..., 0], 0.03 * white[..., 0]


def runway(s):
    """Dark ground on which aircraft stand, in large slabs."""
    joint = np.maximum(np.abs(s.P[..., 0] / 4.3 % 1 - 0.5) > 0.485, np.abs(s.P[..., 2] / 4.0 % 1 - 0.5) > 0.485)
    return np.array([0.235, 0.232, 0.225]) * ((0.85 + 0.3 * noise(s.P, 1.6, 505)) * (1 - 0.35 * joint))[..., None], 0.95, 0.0, 0, 0


def scaleteam(s):
    """The scales of the dragon, in the colour of the side."""
    long, wide = 1.05, 0.95
    row = np.floor(s.b / long)
    a, b = (s.a / wide + 0.5 * (row % 2)) % 1 - 0.5, s.b / long % 1
    far = np.hypot(a * 1.25, b * 0.85)
    line = smooth(0.60, 0.70, far) * smooth(0.95, 0.78, far)
    return np.array([0.86, 0.86, 0.86]) * (1.02 - 0.30 * b - 0.34 * line)[..., None], 0.40, 0.10, 0, 0.05 * (1 - b)


def bellygold(s):
    rib = np.abs(s.b / 0.7 % 1 - 0.5) * 2
    return np.array([0.94, 0.70, 0.17]) * (0.72 + 0.32 * rib)[..., None], 0.42, 0.12, 0.02, 0.03 * rib


def rocketred(s):
    """The rockets lie in the dark until they fire."""
    return np.array([0.86, 0.10, 0.05]) * (0.90 + 0.2 * noise(s.P, 0.5, 506))[..., None], 0.35, 0.0, 0.11, 0


def rocketgold(s):
    return np.array([1.0, 0.74, 0.12]) * (0.92 + 0.14 * noise(s.P, 0.5, 507))[..., None], 0.35, 0.0, 0.15, 0


def lavastone(s):
    """Black rock with cracks through which one sees the fire."""
    crack = np.abs(noise(s.P * [1, 0.62, 1], 2.1, 508) - 0.5)
    low = smooth(14.5, 3.0, s.P[..., 1])
    hot = (smooth(0.034, 0.012, crack) * smooth(0.40, 0.56, noise(s.P, 3.0, 509) + 0.16 * low))[..., None]
    rock = np.array([0.215, 0.195, 0.180]) * (0.62 + 0.75 * noise(s.P * [1, 1.6, 1], 0.8, 510))[..., None]
    return rock * (1 - hot) + np.array([1.0, 0.36, 0.04]) * hot, 0.9, 0.0, 0.62 * hot[..., 0], 0.06 * (1 - hot[..., 0]) * noise(s.P, 0.8, 511)


def shaftiron(s):
    """Iron that comes out of the ground."""
    band = np.abs(s.P[..., 1] / 0.85 % 1 - 0.5) > 0.40
    return np.array([0.30, 0.29, 0.27]) * (1 - 0.45 * band)[..., None], 0.6, 0.2, 0.11, 0


def honey(s):
    """Light at the bottom of a cell."""
    return np.array([1.0, 0.56, 0.06]) * (0.80 + 0.3 * noise(s.P, 0.7, 512))[..., None], 0.7, 0.0, 0.34, 0


def honeywall(s):
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)[..., None]
    return np.array([1.0, 0.50, 0.05]) * (1.0 - 0.45 * up), 0.7, 0.0, 0.24 * (1 - 0.6 * up[..., 0]), 0


def comb(s):
    """Walls of fired clay with a band of turquoise under their edge."""
    colour, rough, metal, glow, lift = paints.Paint.claybrick(s)
    band = (s.high - s.b < 0.42) & (s.high - s.b > 0.02)
    return np.where(band[..., None], np.array([0.05, 0.52, 0.55]), colour), rough, metal, glow, lift


def wingblack(s):
    return np.array([0.130, 0.122, 0.115]) * (0.8 + 0.4 * noise(s.P, 0.5, 513))[..., None], 0.5, 0.1, 0.0, 0


_new = dict(lake=lake, torrent=torrent, foam=foam, runway=runway, scaleteam=scaleteam, bellygold=bellygold, rocketred=rocketred, rocketgold=rocketgold, lavastone=lavastone,
            shaftiron=shaftiron, honey=honey, honeywall=honeywall, comb=comb, wingblack=wingblack)
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"lake", "torrent", "foam", "rocketred", "rocketgold", "lavastone", "shaftiron", "honey", "honeywall"}


# ---- Shapes ----

def side_plate(m, line, x0, x1, material, edge=None, bevel=0.07):
    """A plate that stands along z between x0 and x1. line: (z, y), against the clock as seen from +x."""
    a, b = [[x0, y, z] for z, y in line], [[x1, y, z] for z, y in line]
    n = len(line)
    m.solid([a, b[::-1]] + [[a[(k + 1) % n], a[k], b[k], b[(k + 1) % n]] for k in range(n)], [material, material] + [edge or material] * n, bevel)


def petal(m, line, wide, outer="team", inner="cornice"):
    """A petal in the plane x = 0 of the place. line: (z, y) from its foot to its tip."""
    left, right = [[-w, y, z] for (z, y), w in zip(line, wide)], [[w, y, z] for (z, y), w in zip(line, wide)]
    middle = [[0, y - 0.03, z + 0.22 * w] for (z, y), w in zip(line, wide)]
    m.sheet(np.array([left, middle, right]).transpose(1, 0, 2), outer, crease=60, coarse=(range(len(line)), range(3)))
    back = lambda p: [[x, y + 0.03, z - 0.10] for x, y, z in p]
    m.sheet(np.array([back(right), back(middle), back(left)]).transpose(1, 0, 2), inner, crease=60, coarse=(range(len(line)), range(3)))


# ---- Egypt ----

def high_dam():
    """A lake high above the ground, and one great gate that holds it, between two towers that open like flowers of the lotus. The gate goes up, and the
    lake comes out under it."""
    m = Forge(1024, 501)
    m.box([0, 0.3, 0], [24, 0.6, 16], "limestone", "slabs", bevel=0.06)
    w, top = 11.7, 10.2
    face_z = lambda y: 3.6 * (top - y) / (top - 0.6)
    m.solid([[[-w - 0.2, 0.6, 3.6], [w + 0.2, 0.6, 3.6], [w, top, 0], [-w, top, 0]], [[w + 0.2, 0.6, 3.6], [w + 0.2, 0.6, -8], [w, top, -7.5], [w, top, 0]],
             [[w + 0.2, 0.6, -8], [-w - 0.2, 0.6, -8], [-w, top, -7.5], [w, top, -7.5]], [[-w - 0.2, 0.6, -8], [-w - 0.2, 0.6, 3.6], [-w, top, 0], [-w, top, -7.5]]], "limestone")
    so.rim(m, -w - 0.15, w + 0.15, -7.65, 0.15, top - 0.1, top + 0.75, 1.6, "team", 0.08)
    m.face([[-10.4, top + 0.42, -1.2], [10.4, top + 0.42, -1.2], [10.4, top + 0.42, -6.2], [-10.4, top + 0.42, -6.2]], "lake")
    # Two falls that always run: the lake is full to the brim.
    for _ in m.both("fall"):
        line = [(-1.5, top + 0.50), (-1.2, top + 0.80), (0.15, top + 0.80), (0.62, top + 0.35), (0.95, 8.6), (1.95, 6.2), (3.0, 3.6), (4.3, 1.5)]
        m.sheet([[[x, y, z] for x in np.linspace(7.0, 8.35, 4)] for z, y in line[::-1]], "torrent", crease=60, coarse=(range(8), (0, 3)))
    # What the gate holds back.
    with m.whole():
        m.sheet([[[x, y, face_z(y) + 0.18] for x in (-5.2, 5.2)] for y in (0.7, 4.0, 7.6)], "torrent", coarse=(range(3), range(2)))
    m.sheet([[[x, 1.32 + 0.22 * np.sin(x * 1.7 + z), z] for x in np.linspace(-11.2, 11.2, 13)] for z in (7.3, 6.0, 4.6, 3.1)], "foam", crease=70, coarse=((0, 2, 3), range(0, 13, 2)))
    m.box([0, 1.15, 7.65], [24, 1.15, 0.7], "cornice", bevel=0.06)
    for _ in m.both("basin"):
        m.box([11.65, 1.15, 5.5], [0.7, 1.15, 4.0], "cornice", bevel=0.06)
    # The piers with their wheels of gold.
    for _ in m.both("pier"):
        side_plate(m, [(-1.0, 9.9), (-1.0, 13.0), (1.7, 13.0), (4.3, 5.6), (5.0, 0.6), (2.0, 0.6)][::-1], 5.25, 6.95, "limestone")
        m.box([6.1, 13.25, 0.35], [2.0, 0.55, 3.1], "team", bevel=0.06)
        so.cog(m, 6.1, 14.9, 0.4, 1.02, 1.42, 0.30, 12, 0.62, "goldleaf", 6, "goldleaf", "ironplate")
    # The gate: one curved plate, with ribs of gold.
    m.part = 1
    y0, y1, wide = 2.9, 10.3, 5.2
    line = [(face_z(y) + 0.55 + 1.75 * np.sin(np.pi * (y - y0) / (y1 - y0)) ** 0.8, y) for y in np.linspace(y0, y1, 9)]
    m.sheet([[[x, y, z] for x in np.linspace(-wide, wide, 7)] for z, y in line], "team", crease=60, coarse=(range(0, 9, 2), (0, 6)))
    m.sheet([[[x, y, z] for x in (-wide, wide)] for z, y in ((line[-1][0], y1), (line[-1][0] - 0.75, y1))], "goldleaf")
    with m.whole():
        m.sheet([[[x, y, z - 0.3] for x in (wide, -wide)] for z, y in line[::2]], "shaftiron", coarse=(range(5), range(2)))
    for x in (-4.95, -2.5, 0, 2.5, 4.95):
        with m.only(0, 3 if abs(x) in (0, 4.95) else 2), m.same("gate rib"):
            rows = [[[x - 0.2, y, z - 0.02], [x - 0.2, y, z + 0.28], [x + 0.2, y, z + 0.28], [x + 0.2, y, z - 0.02]] for z, y in line]
            m.sheet(rows, "goldleaf", crease=30, coarse=((0, 4, 8), range(4)))
    z, y = line[0]
    m.box([0, y + 0.05, z + 0.05], [2 * wide, 0.55, 0.85], "caution", bottom=True, bevel=0.05)
    # The water that shoots out. While the gate is down it lies under the basin.
    with m.whole():
        jet = [(2.4, 3.0), (3.2, 2.85), (4.6, 1.9), (5.9, 0.4), (7.2, -1.95)]
        bulge = lambda x: 0.35 * np.sin(x * 2.3) + 0.2 * np.sin(x * 5.1 + 1)
        m.sheet([[[x, y + 0.5 * bulge(x), z + (0.6 * bulge(x) if k else 0)] for x in np.linspace(-4.9, 4.9, 12)] for k, (z, y) in enumerate(jet[::-1])], "torrent", crease=70, coarse=(range(5), range(0, 12, 1)))
        for s in (-1, 1):
            m.face([[s * 4.9, y, z] for z, y in (jet + [(4.6, -1.9), (2.4, 0.2)])][::s], "torrent")
    m.part = 0
    # The lotus towers.
    for _ in m.both("lotus"):
        spun(m, [9.65, 0, 2.5], [(1.75, 0.6), (1.75, 1.7), (1.45, 2.0), (1.18, 12.2), (1.40, 12.4), (1.40, 13.1), (0.95, 13.4), (1.15, 14.6)], ["cornice", "cornice", "limestone", "goldleaf", "goldleaf", "goldleaf", "turquoise"], 14, (0, 1, 3, 5, 7), 8)
        for k in range(8):
            m.place(9.65, 0, 2.5, k * TURN / 8)
            with m.same("petal"):
                petal(m, [(0.80, 13.3), (1.50, 14.8), (1.86, 16.5), (2.08, 18.2), (2.42, 19.9)], [0.56, 0.84, 1.00, 0.78, 0.03])
        m.place()
        spun(m, [9.65, 0, 2.5], [(0.70, 14.2), (0.85, 16.0), (0.55, 17.6), (0.02, 18.6)], ["goldleaf", "tonguefire", "tonguefire"], 10, (0, 1, 3), 6)
    # Behind: the house of the turbines in the wall, with three warm gates.
    m.place(0, 0, 0, TURN / 2)
    for x in (-6.5, 0, 6.5):
        with m.only(0, 2), m.same("turbine gate"):
            m.at = np.array([-x, 0, 0.0])
            niche(m, 2.6, 4.2, 0.7, 7.75, deep=0.45)
    m.place()
    return m


# ---- Russia ----

def wing(m, stations, material, count=7, far=None):
    """A wing for x > 0. stations: (x, y, front edge, chord, thickness)."""
    share = 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, count))
    curve = lambda t: 1.48 * np.sqrt(t) - 1.9 * t + 0.42 * t ** 3
    rows = lambda up: [[[x, y + up * thick * curve(t) * (1.0 if up > 0 else 0.55), front - chord * t] for t in share] for x, y, front, chord, thick in stations]
    keep = (far or range(len(stations)), (0, 2, 4, count - 1))
    m.sheet([r[::-1] for r in rows(1)], material, crease=60, coarse=keep)
    m.sheet(rows(-1), material, crease=60, coarse=keep)
    x, y, front, chord, thick = stations[-1]
    m.face([[x, y + thick * curve(t), front - chord * t] for t in share][::-1] + [[x, y - 0.55 * thick * curve(t), front - chord * t] for t in share[1:-1]], material)


def airscrew(m, x, y, z, radius):
    """Two screws of three blades each, one behind the other, as they turn against each other."""
    m.tube([x, y, z - 0.4], [x, y, z + 0.75], 0.42, "goldleaf", 8, thin=0.10)
    for n in range(6):
        t = n * TURN / 6 + 0.26
        a, b = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0])
        at = np.array([x, y, z + (0.0 if n % 2 else 0.32)])
        blade = [at + a * 0.35 - b * 0.13, at + a * radius * 0.55 - b * 0.25, at + a * radius - b * 0.13, at + a * radius + b * 0.13, at + a * radius * 0.55 + b * 0.25, at + a * 0.35 + b * 0.13]
        with m.same("blade"):
            m.face(blade, "wingblack")
            m.face(blade[::-1], "wingblack")


def bomber_base():
    """The largest bomber in the world is as wide as its base. When it is called, a lift raises it into the wind."""
    m = Forge(1024, 502)
    m.box([0, 0.2, 0], [26, 0.4, 28], "rawcast", "runway", bevel=0.06)
    with m.only(0, 2):
        m.box([0, 0.42, 13.4], [25.0, 0.08, 0.8], "caution")
    # A wall against the blast around its tail.
    line = [(-13.0, -7.6), (-13.0, -14.0), (13.0, -14.0), (13.0, -7.6), (11.4, -7.6), (11.4, -12.4), (-11.4, -12.4), (-11.4, -7.6)]
    n = len(line)
    at = lambda k, y: [line[k % n][0], y, line[k % n][1]]
    m.solid([[at(k + 1, 0.4), at(k, 0.4), at(k, 2.9), at(k + 1, 2.9)] for k in range(n)]
            + [[[x, 2.9, z] for x, z in q] for q in ([line[0], line[7], line[6], line[1]], [line[1], line[6], line[5], line[2]], [line[2], line[5], line[4], line[3]])], ["rawcast"] * n + ["team"] * 3, 0.07)
    # The engine house and the fuel behind the wings.
    m.box([8.6, 2.0, -10.2], [4.6, 3.2, 3.6], "brick", bevel=0.05)
    m.solid([[[6.1, 3.5, -8.2], [11.1, 3.5, -8.2], [11.1, 4.9, -10.2], [6.1, 4.9, -10.2]], [[11.1, 3.5, -12.2], [6.1, 3.5, -12.2], [6.1, 4.9, -10.2], [11.1, 4.9, -10.2]],
             [[11.1, 3.5, -8.2], [11.1, 3.5, -12.2], [11.1, 4.9, -10.2]], [[6.1, 3.5, -12.2], [6.1, 3.5, -8.2], [6.1, 4.9, -10.2]]], ["sheetteam", "sheetteam", "brick", "brick"], 0.05)
    for x in (-10.0, -7.0):
        with m.same("fuel"):
            spun(m, [x, 0.4, -10.3], [(1.35, 0), (1.35, 2.9), (1.0, 3.5), (0.02, 3.7)], ["ironplate", "team", "team"], 14, (0, 1, 3), 8)
    # The bomb on its cradle.
    m.place(-8.7, 2.25, 8.0, 0, TURN / 4)
    spun(m, [0, 0, 0], [(0.45, -4.4), (0.85, -3.2), (1.42, -1.4), (1.42, 0.2), (1.42, 1.6), (1.12, 3.0), (0.55, 3.9), (0.02, 4.2)], ["ironplate", "ironplate", "ironplate", "ironplate", "redlacquer", "redlacquer", "redlacquer"], 16, (0, 2, 4, 5, 7), 9)
    with m.only(0, 2):
        for y in (-1.2, 1.45):
            m.lathe([0, y, 0], [(1.40, -0.16), (1.54, -0.12), (1.54, 0.12), (1.40, 0.16)], "goldleaf", 16)
    m.place()
    for t in np.arange(4) * TURN / 4 + TURN / 8:
        a, b = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0]) * 0.07
        at = np.array([-8.7, 2.25, 0])
        p = [at + a * r + [0, 0, z] for r, z in ((0.35, 3.5), (1.55, 3.4), (1.55, 4.6), (0.75, 5.9))]
        with m.same("bomb fin"):
            m.face([q + b for q in p], "yolk")
            m.face([q - b for q in p[::-1]], "yolk")
    for z in (6.4, 9.6):
        with m.same("cradle"):
            m.box([-8.7, 0.85, z], [3.0, 0.9, 0.8], "yolk", taper=(0.85, 1), bevel=0.05)
    # The tower.
    x, z = 9.9, 9.6
    around(m, [(2.2, 0.4), (2.1, 1.3), (1.75, 1.4), (1.45, 8.4), (2.35, 9.2), (2.35, 9.7)], ["rawcast", "rawcast", "brick", "ironplate", "ironplate"], "ironplate", 8, 0.04, x, z)
    around(m, [(1.75, 9.7), (2.05, 11.2)], "warmglass", None, 8, 0, x, z)
    around(m, [(2.05, 11.1), (2.75, 11.25), (2.75, 11.7), (1.2, 12.3)], ["ironplate", "team", "team"], "team", 8, 0.04, x, z)
    m.part = 3
    m.tube([x, 12.2, z], [x, 13.2, z], 0.22, "ironplate", 6)
    m.place(x, 13.55, z, 0, TURN / 4 - 0.35)
    m.sheet([[[a, 0.10 * a * a, b] for a in (-2.2, -1.1, 0, 1.1, 2.2)] for b in (0.62, -0.62)], "ironplate", crease=60, coarse=(range(2), (0, 2, 4)))
    m.sheet([[[a, 0.10 * a * a - 0.06, b] for a in (-2.2, -1.1, 0, 1.1, 2.2)] for b in (-0.62, 0.62)], "yolk", crease=60, coarse=(range(2), (0, 2, 4)))
    m.place()
    # The lift, and all that stands on it.
    m.part = 1
    m.box([0, 0.55, -0.3], [6.4, 0.5, 24.0], "ironplate", "ironplate", bottom=True, bevel=0.06)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([s * 2.95, 0.84, -0.3], [0.42, 0.10, 23.4], "caution")
    with m.whole():
        m.box([0, -1.35, -0.3], [5.2, LIFT, 21.0], "shaftiron")
    y = 3.75
    ring = lambda r, z, up, n=14: [[r * np.cos(t), y + up + r * 1.04 * np.sin(t), z] for t in np.arange(n) * TURN / n]
    body = [(-13.6, 0.25, 0.75), (-11.5, 0.72, 0.5), (-7.5, 1.28, 0.15), (-2.5, 1.55, 0), (6.0, 1.55, 0), (9.6, 1.48, 0), (11.2, 1.22, -0.1)]
    m.loft([ring(r, z, up) for z, r, up in body], "enamel", crease=60, coarse=((0, 2, 3, 5, 6), range(0, 14, 2)))
    m.loft([ring(r, z, up) for z, r, up in ((11.2, 1.22, -0.1), (12.5, 0.90, -0.2), (13.4, 0.42, -0.3), (13.6, 0.05, -0.32))], "warmglass", crease=60, coarse=((0, 1, 3), range(0, 14, 2)))
    m.solid([[[-0.85, y + 1.1, 10.4], [0.85, y + 1.1, 10.4], [0.7, y + 1.95, 9.2], [-0.7, y + 1.95, 9.2]], [[0.85, y + 1.1, 10.4], [1.0, y + 1.1, 7.4], [0.75, y + 1.95, 7.8], [0.7, y + 1.95, 9.2]],
             [[-1.0, y + 1.1, 7.4], [-0.85, y + 1.1, 10.4], [-0.7, y + 1.95, 9.2], [-0.75, y + 1.95, 7.8]], [[-0.7, y + 1.95, 9.2], [0.7, y + 1.95, 9.2], [0.75, y + 1.95, 7.8], [-0.75, y + 1.95, 7.8]],
             [[-0.75, y + 1.95, 7.8], [0.75, y + 1.95, 7.8], [0.6, y + 1.3, 5.4], [-0.6, y + 1.3, 5.4]]], ["warmglass", "warmglass", "warmglass", "enamel", "enamel"], 0.04)
    edge = lambda x: 6.6 - (x - 1.2) * 0.80
    for _ in m.both("wings"):
        wing(m, [(1.1, y + 0.25, edge(1.1), 8.2, 0.95), (4.8, y + 0.42, edge(4.8), 6.6, 0.75), (9.2, y + 0.62, edge(9.2), 4.9, 0.52), (12.1, y + 0.75, edge(12.1), 3.8, 0.34), (12.8, y + 0.78, edge(12.8) - 0.7, 2.5, 0.16)], "team", 7, (0, 2, 4))
        for x in (4.7, 8.9):
            with m.same("nacelle"):
                front, h = edge(x) + 1.9, y + 0.42
                m.loft([[[x + r * np.cos(t), h + r * 1.1 * np.sin(t), front + d] for t in np.arange(10) * TURN / 10] for d, r in ((-6.4, 0.10), (-3.6, 0.62), (-1.0, 0.76), (0.0, 0.60))], "ironplate", crease=60, coarse=((0, 1, 3), range(0, 10, 2)))
                airscrew(m, x, h, front + 0.35, 1.75)
        wing(m, [(0.4, y + 0.9, -8.6, 4.2, 0.36), (5.3, y + 1.15, -11.0, 2.2, 0.16)], "team", 5, (0, 1))
        with m.only(0, 2), m.same("leg"):
            m.tube([2.5, 1.2, 2.2], [2.5, y + 0.2, 2.2], 0.24, "ironplate", 6)
            m.tube([2.05, 1.42, 2.2], [2.95, 1.42, 2.2], 0.66, "wingblack", 10)
    with m.only(0, 2):
        m.tube([0, 1.2, 8.6], [0, y - 1.0, 8.6], 0.22, "ironplate", 6)
        m.tube([-0.5, 1.3, 8.6], [0.5, 1.3, 8.6], 0.52, "wingblack", 10)
    fin = [(-8.2, y + 1.0), (-11.6, y + 5.6), (-13.4, y + 5.6), (-13.3, y + 0.9)]
    side_plate(m, fin, -0.14, 0.14, "team", bevel=0.05)
    # No badge on its wings, only a number.
    so.number(m, "07", [-6.8, y + 0.8, -1.4], UP, [0, 0, 1], 2.9)
    m.marks[-1]["depth"] = 1.0
    m.part = 0
    return m


# ---- China ----

COIL, ROWS, FIRST, STEP = 6.85, 20, np.radians(84), np.radians(280 / 19)      # where the rockets stand: game/RocketStrike.cs has the same numbers


def dragon_battery():
    """A dragon has coiled itself up on the pad. The spines on its back are sixty rockets, as many as it fires, and they rise before they fly."""
    m = Forge(1024, 503)
    m.slab(block(9, 9, 1.6), 0, 0.45, "slabs", "slabs", bevel=0.06)
    m.slab(block(8.75, 8.75, 1.75), 0.45, 0.8, "redlacquer", "slabs", bevel=0.05)
    for x in (-7.75, 7.75):
        for z in (-7.75, 7.75):
            with m.same("lantern"):
                with m.only(0, 2):
                    m.box([x, 1.2, z], [0.7, 0.9, 0.7], "redlacquer", bevel=0.05)
                m.lathe([x, 1.6, z], [(0.25, 0), (0.70, 0.30), (0.76, 0.62), (0.60, 1.0), (0.22, 1.2)], "redlamp", 10, cap="goldleaf")
    # Its way: from the tail at the front once around, then inwards and up, and over its own back to the front.
    keys = [(28, 7.9, 1.25, 0.12), (45, 7.3, 1.5, 0.75), (62, COIL, 2.0, 1.45), (80, COIL, 2.25, 1.80), (120, COIL, 2.3, 1.95), (250, COIL, 2.35, 2.02), (362, COIL, 2.35, 2.04), (400, 6.0, 2.8, 2.0), (440, 4.4, 3.8, 1.9), (480, 3.4, 4.9, 1.75), (515, 3.1, 6.0, 1.6), (540, 3.0, 7.0, 1.5)]
    degrees = np.concatenate([np.arange(28, 62, 8.5), np.arange(62, 540, 14)])
    r, y, q = (np.interp(degrees, [k[0] for k in keys], [k[n] for k in keys]) for n in (1, 2, 3))
    a = np.radians(degrees)
    path = np.stack([r * np.sin(a), y, r * np.cos(a)], 1)
    path = np.concatenate([path, [[0.25, 7.35, -2.35], [0.05, 7.9, -1.3], [0, 8.0, -0.4]]])
    q = np.concatenate([q, [1.42, 1.36, 1.3]])
    way = np.gradient(path, axis=0)
    way /= np.linalg.norm(way, axis=1)[:, None]
    across = np.cross(way, UP)
    across /= np.linalg.norm(across, axis=1)[:, None]
    high = np.cross(across, way)
    ring = lambda n, turns: [path[n] + q[n] * (across[n] * np.cos(t) + high[n] * np.sin(t)) for t in turns]
    count = len(path)
    keep = sorted({*range(0, count, 3), count - 1})
    for first, last, use in ((0, 1, range(count)), (2, 2, range(0, count, 2)), (3, 3, keep)):
        with m.only(first, last):
            few = last == 3
            m.sheet([ring(n, np.linspace(np.pi + 0.35, -0.35, 5 if few else 9)) for n in use], "scaleteam", crease=70, coarse=(range(len(use)), range(5 if few else 9)))
            if not few:
                m.sheet([ring(n, np.linspace(TURN - 0.35, np.pi + 0.35, 4)) for n in use], "bellygold", crease=70, coarse=(range(len(use)), range(4)))
    # Its spines.
    for n in range(ROWS):
        t = FIRST + n * STEP
        body = np.interp(np.degrees(t), degrees, q[:len(degrees)]) + np.interp(np.degrees(t), degrees, y)
        m.place(COIL * np.sin(t), 0, COIL * np.cos(t), t)
        with m.only(0, 2), m.same("saddle"):
            m.box([0, body - 0.02, 0], [1.0, 0.5, 2.2], "goldleaf", bevel=0.04)
        m.part = 1
        with m.whole():
            for k in (-1, 0, 1):
                with m.only(0, 2), m.same("rocket"):
                    m.lathe([0, body - 3.1, 0.68 * k], [(0.30, 0), (0.30, 3.25), (0.40, 3.30), (0.02, 4.5)], ["rocketred", "rocketgold", "rocketgold"], 6)
            with m.only(3), m.same("rockets"):
                m.box([0, body - 1.0, 0], [0.5, 3.6, 1.6], "rocketred")
                m.solid([[[-0.3, body + 0.7, 1.0], [0.3, body + 0.7, 1.0], [0, body + 1.4, 0]], [[0.3, body + 0.7, 1.0], [0.3, body + 0.7, -1.0], [0, body + 1.4, 0]], [[0.3, body + 0.7, -1.0], [-0.3, body + 0.7, -1.0], [0, body + 1.4, 0]], [[-0.3, body + 0.7, -1.0], [-0.3, body + 0.7, 1.0], [0, body + 1.4, 0]]], "rocketgold")
        m.part = 0
    # Its head: it looks to the front with its mouth wide open, and there is fire in its throat.
    m.place(0, 7.95, -0.9)
    m.way = m.way * 1.28
    part = lambda rows, top, low: [m.sheet([[[-w, a, z], [-w, b - 0.25, z], [-w * 0.55, b, z], [0, b + 0.22, z], [w * 0.55, b, z], [w, b - 0.25, z], [w, a, z]][::1] for z, w, a, b in rows][::-1], top, crease=48, coarse=(range(len(rows)), range(7))),
                                   m.sheet([[[w, a, z], [-w, a, z]] for z, w, a, b in rows][::-1], low, crease=30, coarse=(range(len(rows)), range(2)))]
    part([(-0.8, 1.15, -0.5, 1.10), (0.4, 1.80, 0.0, 1.70), (1.3, 1.55, 0.30, 1.45), (2.4, 0.92, 0.50, 0.95), (3.2, 0.98, 0.58, 1.00), (3.9, 1.22, 0.60, 1.40), (4.6, 0.85, 0.60, 1.10)], "redlacquer", "coals")
    m.face([[-0.85, 0.60, 4.6], [0.85, 0.60, 4.6], [0.85, 0.90, 4.6], [0.47, 1.10, 4.6], [0, 1.32, 4.6], [-0.47, 1.10, 4.6], [-0.85, 0.90, 4.6]], "goldleaf")
    jaw = [(-0.4, 1.25, -1.45, -0.75), (1.2, 1.15, -1.75, -1.05), (2.8, 0.85, -1.85, -1.30), (3.7, 0.60, -1.75, -1.35)]
    m.sheet([[[w, b, z], [-w, b, z]][::-1] for z, w, a, b in jaw][::-1], "coals", crease=30, coarse=(range(4), range(2)))
    m.sheet([[[w, b, z], [w * 0.7, a, z], [-w * 0.7, a, z], [-w, b, z]] for z, w, a, b in jaw][::-1], "goldleaf", crease=30, coarse=(range(4), range(4)))
    m.face([[-0.42, -1.75, 3.7], [0.42, -1.75, 3.7], [0.60, -1.35, 3.7], [-0.60, -1.35, 3.7]], "goldleaf")
    m.face([[-1.2, -0.95, 0.35], [1.2, -0.95, 0.35], [1.5, 0.35, 0.35], [-1.5, 0.35, 0.35]], "tonguefire")
    for _ in m.both("face"):
        horn = [[0.75, 1.35, 0.4], [1.15, 1.95, -0.6], [1.55, 2.15, -1.9], [1.75, 2.45, -3.2]]
        for (p, s), (o, e) in zip(zip(horn[:-1], (0.36, 0.28, 0.18)), zip(horn[1:], (0.28, 0.18, 0.02))):
            m.tube(p, o, s, "goldleaf", 6, thin=e, ends=False)
        with m.only(0, 2):
            m.tube([0.95, 1.55, 1.15], [1.45, 1.62, 1.55], 0.50, "goldleaf", 8, thin=0.44)
            m.disc([1.47, 1.63, 1.57], [0.70, 0.35, 0.62], 0.42, "amber", 8)
            for z, w, h in ((4.35, 0.75, 0.75), (3.3, 0.98, 0.45), (2.3, 1.15, 0.45)):
                m.tube([w, 0.62, z], [w * 0.95, 0.62 - h, z], 0.15, "cornice", 4, thin=0.01, ends=False)
            m.tube([0.55, -1.38, 3.45], [0.55, -0.80, 3.55], 0.14, "cornice", 4, thin=0.01, ends=False)
            m.hose([[0.8, 1.0, 4.3], [1.7, 1.25, 4.5], [2.4, 0.9, 3.8], [2.8, 1.2, 2.6], [3.3, 1.0, 1.6]], 0.13, "goldleaf", 4)
        m.tube([0.55, 1.25, 4.05], [0.62, 1.68, 4.15], 0.40, "goldleaf", 8, thin=0.26)
        # The mane.
        for k, (t, long) in enumerate(((-0.1, 2.1), (0.4, 2.5), (0.9, 2.6), (1.4, 2.2))):
            root = np.array([1.35 * np.cos(t - 0.3), 0.35 + 1.0 * np.sin(t - 0.3), -0.2])
            m.tube(root, root + [np.cos(t - 0.5) * long * 0.62, np.sin(t - 0.5) * long * 0.40, -long], 0.52, "goldleaf", 5, thin=0.02, ends=False)
    m.place()
    return m


# ---- North Korea ----

def ash_mast():
    """A volcano made by people: a stack of black rock with fire in its cracks, and over its mouth a fan as wide as the whole building. A collar around it goes
    up when it works, and one sees how hot it is."""
    m = Forge(1024, 504)
    m.slab(block(7.95, 7.95, 2.6), 0, 0.6, "rawcast", "granite", inset=0.012, bevel=0.07)
    wall = [(7.1, 0.6), (6.3, 2.4), (5.2, 6.2), (4.7, 9.5), (4.65, 12.0), (5.2, 13.8), (6.2, 15.0)]
    m.lathe([0, 0, 0], wall, "lavastone", 16)
    m.lathe([0, 0, 0], [(6.15, 14.75), (6.75, 15.0), (6.75, 15.75), (5.95, 15.75), (5.7, 15.2)], ["ironplate", "team", "team", "ironplate"], 20)
    with m.whole():
        m.lathe([0, 0, 0], [(5.75, 15.3), (3.4, 13.9), (0.02, 13.2)], "coals", 16)
    # The fire behind the collar.
    with m.whole():
        m.lathe([0, 0, 0], [(5.02, 7.2), (4.90, 10.9)], "coals", 16)
    m.part = 1
    m.lathe([0, 0, 0], [(5.45, 7.55), (5.80, 7.55), (5.80, 8.1), (5.62, 8.2), (5.62, 10.3), (5.80, 10.4), (5.80, 10.95), (5.15, 11.05)], ["ironplate", "ironplate", "ironplate", "team", "ironplate", "ironplate", "ironplate"], 16)
    with m.whole():
        m.lathe([0, 0, 0], [(5.40, 10.9), (5.40, 7.55)], "shaftiron", 16)
    m.part = 0
    # Eight ribs of iron hold the mouth.
    for n in range(8):
        m.place(0, 0, 0, (n + 0.5) * TURN / 8)
        with m.only(0, 3 if n % 2 == 0 else 2), m.same("rib"):
            side_plate(m, [(6.3, 0.6), (7.75, 0.6), (7.3, 3.0), (6.45, 7.5), (6.35, 11.5), (6.95, 14.8), (6.2, 15.1), (5.95, 11.6), (5.85, 7.4), (5.6, 3.8)], -0.36, 0.36, "ironplate", "ironplate", 0.05)
    # Two mouths of the furnace.
    for t in (0, TURN / 2):
        m.place(0, 0, 0, t)
        with m.same("mouth"):
            m.box([0, 2.0, 6.55], [3.8, 2.9, 2.0], "ironplate", taper=(0.84, 0.7), shift=(0, -0.2), bevel=0.08)
            m.box([0, 3.6, 6.35], [3.7, 0.36, 1.9], "team", bevel=0.06)
            so.prism(m, [(a, 0.75 + b) for a, b in so.arch(2.3, 2.2)], 7.2, 7.62, "goldleaf", bevel=0.04)
            m.face([[a, 0.8 + b, 7.635] for a, b in so.arch(1.8, 1.9)], "coals")
    m.place()
    # The fan. Broad blades, bent like those of a ship's screw.
    m.part = 3
    spun(m, [0, 0, 0], [(1.75, 15.9), (1.85, 16.3), (1.85, 17.1), (1.3, 17.7), (0.5, 18.2), (0.34, 19.9), (0.02, 20.6)], ["ironplate", "goldleaf", "goldleaf", "goldleaf", "ironplate", "amber"], 14, (0, 2, 4, 6), 8)
    count = 7
    for n in range(count):
        m.place(0, 0, 0, n * TURN / count)
        with m.same("blade"):
            rows = []
            for k, r in enumerate(np.linspace(1.6, 7.35, 5)):
                half, bend = np.interp(k, range(5), (0.95, 1.0, 1.02, 1.02, 0.94)) * TURN / count * np.interp(k, range(5), (0.42, 0.36, 0.33, 0.31, 0.26)), 0.13 * k
                rows.append([[r * np.sin(bend + u * half), 16.55 + 0.5 * u - 0.10 * u * u + 0.05 * k, r * np.cos(bend + u * half)] for u in (-1, -0.33, 0.33, 1)])
            m.sheet([row for row in rows[::-1]], "team", crease=60, coarse=((0, 2, 4), (0, 3)))
            m.sheet([[[p[0], p[1] - 0.14, p[2]] for p in row] for row in rows], "ironplate", crease=60, coarse=((0, 2, 4), (0, 3)))
            m.sheet([[[p[0], p[1] - 0.14, p[2]] for p in rows[-1]], rows[-1]], "goldleaf", coarse=(range(2), (0, 3)))
    m.part = 0
    m.place()
    return m


# ---- Iran ----

def small_wing(m, x, y, z, angle, size):
    """A drone: a broad arrow with wings in the colour of the side, a pale edge in front and a black back."""
    m.place(x, y, z, angle)
    p = lambda a, b, c: [a * size, b * size, c * size]
    nose, back = p(0, 0.10, 1.15), p(0, 0.10, -0.40)
    with m.whole(), m.same("drone"):
        for s in (-1, 1):
            tip, end, near, far = p(s * 1.18, 0.10, -0.62), p(s * 1.18, 0.10, -0.98), p(0, 0.16, 0.72), p(s * 0.98, 0.16, -0.66)
            for q, paint in (([nose, tip, far, near], "cornice"), ([near, far, end, back], "team"), ([tip, end, far], "cornice")):
                m.face(q if s > 0 else q[::-1], paint)
            under = [nose, back, end, tip]
            m.face(under if s > 0 else under[::-1], "wingblack")
        a, b, c, d, e = p(0, 0.13, 1.02), p(-0.20, 0.13, 0.05), p(0.20, 0.13, 0.05), p(0, 0.44, -0.10), p(0, 0.20, -0.62)
        m.solid([[a, c, d], [a, d, b], [d, c, e], [b, d, e]], "wingblack")
    m.place()


def drone_hive():
    """A hill of honeycomb: nineteen large cells full of warm light, and in each of them a drone. All of them rise at once."""
    m = Forge(1024, 505)
    m.box([0, 0.25, 0], [18, 0.5, 18], "limestone", "slabs", bevel=0.06)
    pitch = 3.5
    heights = (10.6, 8.2, 5.0)
    for a in range(-2, 3):
        for b in range(-2, 3):
            c = -a - b
            level = max(abs(a), abs(b), abs(c))
            if level > 2:
                continue
            x, z = pitch * (a + b / 2), pitch * b * np.sqrt(3) / 2
            h = heights[level]
            low = 0.4 if level == 2 else heights[level + 1] - 1.4
            m.place(x, 0, z, TURN / 12)
            R = pitch / np.sqrt(3) - 0.01
            with m.same(f"cell {level}"):
                m.lathe([0, 0, 0], [(R, low), (R, h - 1.0)], "comb", 6, smooth=False)
                m.lathe([0, 0, 0], [(R, h - 1.0), (R * 0.80, h + 0.2), (R * 0.73, h + 0.2)], "team", 6, smooth=False)
                m.lathe([0, 0, 0], [(R * 0.73, h + 0.2), (R * 0.66, h - 1.1)], "honeywall", 6, smooth=False)
                m.lathe([0, 0, 0], [(R * 0.67, h - 1.05), (0.02, h - 3.1)], "honey", 6, smooth=False)     # a funnel: the paint of the country lies on all that is level
            m.place()
            m.part = 1
            small_wing(m, x, h - 0.2, z, 0, 1.0)
            m.part = 0
    # In the corners of the pad: the gate, and lamps.
    for x, z in ((-7.6, 7.6), (7.6, 7.6), (-7.6, -7.6), (7.6, -7.6)):
        with m.same("corner lamp"):
            around(m, [(0.85, 0.4), (0.70, 1.5)], "cornice", "team", 6, 0.05, x, z)
            m.lathe([x, 1.45, z], [(0.42, 0), (0.42, 0.55), (0.02, 1.1)], "honey", 6)
    return m


MODELS = {"high-dam": (high_dam, "buildings"), "bomber-base": (bomber_base, "buildings"), "dragon-battery": (dragon_battery, "buildings"), "ash-mast": (ash_mast, "buildings"), "drone-hive": (drone_hive, "buildings")}
