"""The defences of NATO and its countries. Each has one idea that is seen at once: a burning glass, an umbrella, a crossbow on the sea,
a loudspeaker as large as a house, a gun under a lid, a giant with one eye, a toy with a key, a mountain of salt, a mill with a hat of copper."""
from contextlib import contextmanager

import numpy as np

import details as d
import paints
from kit import Forge
from make_models import lattice, lines, noise, smooth, turn, unit
from nato import big, buttress, cut, inset, level, rim    # brings the paints apron, lead and beam with it
from nato_countries import cog
from parts import ring

UP = [0, 1, 0]
LENS = np.array([0, 9.30, 0.15])    # the middle of the great lens, and how far it looks up
LOOK = 0.55


# ---- Paints of their own ----

def optic(s):
    """Cut glass in rings: white hot in the middle, deep blue at the rim. Its red stays low, so that no country paints over it."""
    from_, way = s.P - LENS, np.array([0, np.sin(LOOK), np.cos(LOOK)])
    far = np.linalg.norm(from_ - way * (from_ @ way)[..., None], axis=-1) / 2.2
    core, warm = smooth(0.60, 0.20, far)[..., None], smooth(0.42, 0.16, far)[..., None]
    ring_ = (0.5 + 0.5 * np.cos(far * 2.2 / 0.47 * 2 * np.pi))[..., None] ** 2 * (1 - core)    # each ring is bright at its edge
    colour = (np.array([0.03, 0.26, 0.70]) + np.array([0.10, 0.44, 0.30]) * ring_) * (1 - core) + np.array([0.40, 0.88, 1.0]) * core
    return colour * (1 - warm) + np.array([1.0, 0.96, 0.78]) * warm, 0.08, 0.2, 0.20 + 0.46 * core[..., 0] + 0.30 * ring_[..., 0], 0


def veil(s):
    """Light between the ribs of the shield: a web of six-sided cells."""
    a, b = s.P[..., 0] / 0.80, s.P[..., 2] / 0.80
    # The two nearest middles of a net of hexagons: where they are equally far away there is an edge.
    far = []
    for u, v in ((0.0, 0.0), (0.5, 0.866)):
        far.append(np.stack([(a - u) - np.round(a - u), (b - v) - np.round((b - v) / 1.732) * 1.732], -1))
    first = (far[0] ** 2).sum(-1) < (far[1] ** 2).sum(-1)
    x, y = (np.abs(np.where(first, far[0][..., n], far[1][..., n])) for n in (0, 1))
    web = smooth(0.34, 0.47, np.maximum(x, x * 0.5 + y * 0.866))[..., None]
    tone = noise(s.P, 1.1, 203)[..., None]
    return np.array([0.06, 0.46, 0.80]) * (0.62 + 0.42 * tone) * (1 - web) + np.array([0.50, 0.94, 1.0]) * web, 0.12, 0.1, 0.24 + 0.34 * web[..., 0], 0


def glow_under(s):
    return np.broadcast_to(np.array([0.10, 0.50, 0.78]), s.P.shape), 0.3, 0.0, 0.34, 0


def volt(s):
    """Light on the steps of the loudspeaker, blue with a touch of violet, brighter at the inner edge."""
    up = smooth(1.0, 0.0, s.b / np.maximum(s.high, 0.01))[..., None]
    return np.array([0.16, 0.32, 1.0]) * (0.75 + 0.25 * up) + np.array([0.24, 0.42, 0.0]) * up, 0.2, 0.0, 0.50 + 0.25 * up[..., 0], 0


def copper(s):
    """Wire of copper, turn beside turn, along the height of the piece."""
    wire = np.sqrt(np.clip(1 - ((s.b / 0.20) % 1 * 2 - 1) ** 2, 0, 1))
    return np.array([0.80, 0.36, 0.10]) * (0.36 + 0.72 * wire)[..., None] * (0.9 + 0.2 * noise(s.P, 0.5, 38))[..., None], 0.38, 0.45, 0.03, 0.03 * wire


def bright_copper(s):
    return np.array([0.90, 0.43, 0.13]) * (0.86 + 0.22 * noise(s.P, 0.6, 39))[..., None], 0.28, 0.5, 0.04, 0


def iris(s):
    """The eye of the Iron Watch: amber, with rays, around a black pupil."""
    a = np.arctan2(s.P[..., 0] - EYE[0], (s.P[..., 1] - EYE[1]) * np.cos(EYE_UP) - (s.P[..., 2] - EYE[2]) * np.sin(EYE_UP))
    far = np.linalg.norm(s.P - EYE - EYE_WAY * ((s.P - EYE) @ EYE_WAY)[..., None], axis=-1) / 1.22
    ray = 0.5 + 0.5 * np.sin(a * 24 + 2.5 * noise(s.P, 0.5, 205))
    rim_ = smooth(0.80, 0.98, far)[..., None]
    light = (0.68 + 0.20 * ray + 0.24 * smooth(0.75, 0.42, far))[..., None]
    return np.array([1.0, 0.58, 0.05]) * light * (1 - 0.62 * rim_), 0.15, 0.1, 0.62 * (1 - 0.6 * rim_[..., 0]), 0


def pupil(s):
    return np.broadcast_to(np.array([0.010, 0.014, 0.018]), s.P.shape), 0.95, 0.0, 0, 0


def salt(s, light=(1.0, 0.50, 0.17), dark=(0.86, 0.20, 0.05)):
    """Rock salt: orange and red in uneven bands, with a warm light inside that is strongest near its root. Its blue stays low, so that no country paints over it."""
    along = s.b / max(s.high, 0.1)
    band = noise(np.stack([s.b * 0.8 + 0.25 * s.a, s.b * 0 + 7, s.b * 0], -1) + s.P * 0.12, 0.8, 23)
    cloud = noise(s.P, 0.55, 24, 4)
    deep = smooth(0.32, 0.68, 0.6 * band + 0.4 * cloud)[..., None]
    colour = np.array(light) * (1 - deep) + np.array(dark) * deep
    edge = smooth(0.11, 0.0, s.edge)
    way = np.array([float(np.mean(s.N[n])) for n in range(3)])
    side = 0.62 + 0.42 * max(0.0, float(way @ np.array([-0.45, 0.45, 0.77]))) + 0.14 * (way[0] > 0.3)    # each face catches the light in its own way
    colour = colour * ((0.76 + 0.34 * cloud) * side * (1.12 - 0.26 * along))[..., None]
    white = (0.62 * edge)[..., None]
    return colour * (1 - white) + np.array([1.0, 0.70, 0.24]) * white, 0.20, 0.0, 0.15 + 0.24 * np.clip(1 - along, 0, 1) * (0.5 + cloud) + 0.14 * edge, 0.01 * cloud


def coral(s):
    return salt(s, (1.0, 0.36, 0.20), (0.80, 0.13, 0.10))


def crust(s):
    """The bed the crystals grow from: salt in lumps, lit from below."""
    n = noise(s.P, 0.45, 206)
    return np.array([1.0, 0.36, 0.10]) * (0.35 + 0.80 * n)[..., None], 0.6, 0.0, 0.10 + 0.30 * smooth(0.4, 0.7, n), 0.05 * n


def sandstone(s):
    base = np.array([0.74, 0.55, 0.35]) * (0.86 + 0.24 * noise(s.P, 0.5, 28))[..., None]
    return base * (1 - 0.25 * lines(s.b, 0.42, 0.03))[..., None], 0.95, 0.0, 0, 0.01 * noise(s.P, 0.2, 29)


def jali(s):
    """A screen of cut stone with round and pointed holes, and the light of the salt behind it."""
    x, y = (s.a / 0.42) % 1 - 0.5, (s.b / 0.42) % 1 - 0.5
    hole = np.maximum(smooth(0.36, 0.30, np.hypot(x, y)), smooth(0.16, 0.11, np.hypot(np.abs(x) - 0.5, np.abs(y) - 0.5))) * smooth(0.05, 0.09, s.edge)
    stone = np.array([0.70, 0.52, 0.33]) * (0.9 + 0.2 * noise(s.P, 0.4, 28))[..., None]
    return stone * (1 - hole[..., None]) + np.array([1.0, 0.48, 0.10]) * hole[..., None], 0.8, 0.0, 0.55 * hole, -0.03 * hole


def tile_team(s):
    """Glazed tiles in the colour of the side, each a little different, with white joints."""
    a, b = s.a / 0.46, s.b / 0.46
    tone = lattice(np.stack([np.floor(a), np.floor(b), np.floor(b) * 0 + round(s.wide * 3)], -1), 207)
    joint = np.maximum(lines(s.a, 0.46, 0.035), lines(s.b, 0.46, 0.035))
    dot = smooth(0.17, 0.12, np.hypot(a % 1 - 0.5, b % 1 - 0.5))
    return np.array([0.86, 0.86, 0.86]) * (0.80 + 0.24 * tone + 0.12 * dot)[..., None] * (1 - 0.28 * joint)[..., None], 0.55, 0.0, 0, -0.01 * joint


def planks(s, base=(0.46, 0.29, 0.135), wide=0.30):
    """Upright boards, weathered, each a little different."""
    board = np.floor(s.a / wide)
    tone = 0.74 + 0.48 * lattice(np.stack([board, board * 0 + round(s.wide * 7), board * 0], -1), 31)
    grain = noise(np.stack([s.a, s.b * 0.07, board * 3.1], -1), 0.055, 32)
    gap = lines(s.a, wide, 0.035)
    return np.array(base) * (tone * (0.70 + 0.55 * grain))[..., None] * (1 - 0.72 * gap)[..., None], 0.92, 0.0, 0, -0.025 * gap + 0.006 * grain


def timber(s):
    grain = noise(np.stack([s.a, s.b, s.P[..., 1] * 0.2], -1), 0.09, 34)
    return np.array([0.40, 0.245, 0.11]) * (0.60 + 0.80 * grain)[..., None], 0.92, 0.0, 0, 0.008 * grain


def shingle_team(s):
    """Rows of split wood on a roof, painted in the colour of the side."""
    row = np.floor(s.b / 0.40)
    a = s.a / 0.34 + (row % 2) * 0.5
    tone = 0.80 + 0.36 * lattice(np.stack([np.floor(a), row, row * 0 + 5], -1), 35)
    low = (s.b / 0.40) % 1
    gap = np.maximum(smooth(0.44, 0.49, np.abs(a % 1 - 0.5)), smooth(0.16, 0.0, low))
    return np.array([0.86, 0.86, 0.86]) * tone[..., None] * (1 - 0.42 * gap)[..., None], 0.93, 0.0, 0, 0.03 * (1 - low) - 0.02 * gap


def sunny(s):
    """Sailcloth as yellow as sunflowers, with seams across it."""
    fold, seam = noise(s.P, 0.5, 37), lines(s.b, 0.62, 0.05)
    return np.array([1.0, 0.68, 0.03]) * (0.84 + 0.24 * fold)[..., None] * (1 - 0.32 * seam)[..., None], 0.95, 0.0, 0.16, 0.02 * fold


def plaster(s):
    """Clay walls, painted white, with a dark foot."""
    return np.array([0.90, 0.88, 0.82]) * (0.92 + 0.14 * noise(s.P, 0.9, 208))[..., None], 0.95, 0.0, 0, 0.01 * noise(s.P, 0.3, 209)


def spark(s):
    """A ball full of lightning."""
    n = smooth(0.10, 0.0, np.abs(noise(s.P, 0.55, 211) - 0.5))[..., None]
    return np.array([0.20, 0.50, 1.0]) * (1 - n) + np.array([0.80, 0.94, 1.0]) * n, 0.6, 0.0, 0.62, 0


def signal(s):
    """The orange of buoys and life jackets."""
    return np.array([1.0, 0.42, 0.03]) * (0.90 + 0.18 * noise(s.P, 0.5, 212))[..., None], 0.75, 0.0, 0.05, 0


def key(s):
    return np.array([0.94, 0.64, 0.05]) * (0.88 + 0.20 * noise(s.P, 0.4, 210))[..., None], 0.35, 0.35, 0.06, 0


for _paint in (optic, veil, glow_under, volt, copper, bright_copper, iris, pupil, salt, coral, crust, sandstone, jali, tile_team, spark, signal, planks, timber, shingle_team, sunny, plaster, key):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"tile_team", "shingle_team", "plaster"}
paints.SOFT |= {"optic", "veil", "glow_under", "volt", "iris", "pupil", "spark", "signal", "salt", "coral", "crust", "jali", "sunny"}


# ---- Shapes that come again ----

@contextmanager
def at(m, x=0.0, y=0.0, z=0.0, angle=0.0, tilt=0.0, roll=0.0):
    """What is made inside stands here: rolled around z, then leaning forward by tilt, then turned by angle. Places may lie inside each other."""
    before = m.at, m.way
    c, s, p, q = np.cos(tilt), np.sin(tilt), np.cos(roll), np.sin(roll)
    m.at = m.way @ np.array([x, y, z], float) + m.at
    m.way = m.way @ turn(angle) @ np.array([[1, 0, 0], [0, c, -s], [0, s, c]]) @ np.array([[p, -q, 0], [q, p, 0], [0, 0, 1]])
    yield m
    m.at, m.way = before


def around(m, count, start=0.0):
    """Runs its inside count times, each time turned a little further around y."""
    for n in range(count):
        with at(m, angle=start + n * 2 * np.pi / count):
            yield n


def bar(m, points, side, wide, deep, material, crease=30, coarse=None, ends=True):
    """A bar with a square section along a bent path. wide: its width along side, deep: across it. Both may be lists, one for each point."""
    points, side = np.asarray(points, float), unit(side)
    wide, deep = np.broadcast_to(wide, len(points)), np.broadcast_to(deep, len(points))
    rows = []
    for n, p in enumerate(points):
        way = unit(points[min(n + 1, len(points) - 1)] - points[max(n - 1, 0)])
        u = unit(side - way * (side @ way))
        v = np.cross(way, u)
        rows.append([p + u * a * wide[n] / 2 + v * b * deep[n] / 2 for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))])
    m.loft(rows, material, ends, crease, coarse=(coarse, range(4)) if coarse else None)


def ball(m, x, y, z, radius, material, last=3):
    """A ball that is still round from far away. last: the last level it is on."""
    for one, sides, steps in ((0, 14, 8), (2, 18, 6), (3, 14, 5)):
        if one <= last:
            with m.only(one, 1 if one == 0 else one), m.whole():
                m.lathe([x, y, z], [(max(radius * np.cos(t), 0.0), radius * np.sin(t)) for t in np.linspace(-np.pi / 2, np.pi / 2, steps)], material, sides)


def hexagon(m, profile, material, start=0.0):
    """A shape with six sides around y, with flat faces, on all levels."""
    paints_ = material if isinstance(material, list) else [material] * (len(profile) - 1)
    for n in range(6):
        a, b = start + n * np.pi / 3, start + (n + 1) * np.pi / 3
        for k in range(len(profile) - 1):
            (r, y), (r2, y2) = profile[k], profile[k + 1]
            q = [[np.sin(a) * r, y, np.cos(a) * r], [np.sin(b) * r, y, np.cos(b) * r], [np.sin(b) * r2, y2, np.cos(b) * r2], [np.sin(a) * r2, y2, np.cos(a) * r2]]
            if r2 < 1e-3:
                q = q[:3]
            elif r < 1e-3:
                q = q[1:]
            with m.same(f"six {k} {profile[0]} {len(profile)}"):
                m.face(q, paints_[k])


# ---- Lens Tower ----

def lens_tower():
    """NATO's Lens Tower: a burning glass, as wide as the ground it stands on. It lies in a fork on a slender white tower and looks up to the sun."""
    m = Forge(1024, 201)
    m.slab(ring(8, 3.18, np.pi / 8), 0, 0.40, "apron", "apron", inset=0.015, bevel=0.05)
    big(m, [0, 0.38, 0], [(2.10, 0), (1.45, 1.1), (1.08, 2.4), (0.92, 3.9), (0.92, 4.75)], "enamel", 24, None, (0, 1, 2, 4), (0, 1, 4))
    big(m, [0, 5.05, 0], [(0.92, 0), (1.30, 0.55), (2.02, 1.10), (2.18, 1.20), (2.18, 1.62), (1.95, 1.84)], ["enamel", "enamel", "team", "team", "team"], 24, "lead", (0, 2, 3, 4, 5), (0, 2, 4, 5))
    for n in around(m, 4, np.pi / 4):
        with m.same("fin"):
            bar(m, [[0, 0.36, 2.28], [0, 1.5, 1.78], [0, 3.0, 1.28], [0, 5.9, 0.98]], [1, 0, 0], [0.66, 0.60, 0.52, 0.40], [1.10, 0.95, 0.70, 0.34], "team", coarse=(0, 1, 2, 3))
    # Light runs up to the glass.
    for n in around(m, 4):
        with m.same("light line"), m.only(0, 2):
            m.solid([[[-0.17, y0, r0], [0.17, y0, r0], [0.17, y1, r1], [-0.17, y1, r1]] for y0, r0, y1, r1 in ((1.60, 1.50, 2.75, 1.13), (2.75, 1.13, 5.00, 0.97))], "beam")
    with m.only(0, 2):
        m.box([0, 0.95, 2.05], [1.05, 1.25, 1.05], "enamel", "team", bevel=0.05)
        m.box([0, 0.86, 2.58], [0.60, 0.95, 0.06], "gun")
    m.part = 1
    big(m, [0, 6.90, 0], [(1.50, 0), (1.50, 0.12), (1.36, 0.14), (1.36, 0.30), (1.20, 0.32), (0.95, 0.50)], ["enamel", "enamel", "beam", "gun", "gun"], 24, "gun", (0, 1, 3, 5), (0, 5))
    # The fork: a crescent under the glass that holds it at both sides.
    bow = [[2.80 * np.cos(t), LENS[1] + 2.12 * np.sin(t), LENS[2] - 0.35 * np.sin(-t) - 0.05] for t in np.linspace(np.pi, 2 * np.pi, 13)]
    bar(m, bow, [0, 0, 1], [0.50 + 0.55 * np.sin(t) for t in np.linspace(0, np.pi, 13)], 0.34, "enamel", coarse=(0, 2, 4, 6, 8, 10, 12))
    for s in (-1, 1):
        m.tube([s * 2.55, *LENS[1:]], [s * 2.97, *LENS[1:]], 0.42, "gun", 12)
    with at(m, *LENS, 0, np.pi / 2 - LOOK):
        big(m, [0, 0, 0], [(2.14, -0.18), (2.22, -0.46), (2.46, -0.46), (2.66, -0.42), (2.76, -0.28), (2.76, 0.28), (2.66, 0.42), (2.46, 0.46), (2.22, 0.46), (2.14, 0.18)],
            ["gun", "enamel", "team", "team", "team", "team", "team", "enamel", "gun"], 32, None, (1, 2, 3, 6, 7, 8), (1, 2, 3, 6, 7, 8))
        cuts = [(2.18, 0.06), (1.72, 0.36), (1.70, 0.14), (1.24, 0.46), (1.22, 0.24), (0.76, 0.58), (0.50, 0.72), (0.0, 0.80)]
        big(m, [0, 0, 0], cuts, "optic", 32, None, (0, 1, 2, 3, 4, 5, 7), (0, 1, 3, 5, 7))
        big(m, [0, 0, 0], [(r, -h) for r, h in cuts[::-1]], "optic", 32, None, (0, 2, 3, 4, 5, 6, 7), (0, 2, 4, 7))
        for n in around(m, 8, np.pi / 8):
            with m.only(0, 2), m.same("clamp"):
                m.box([0, 0, 2.52], [0.40, 1.06, 0.62], "enamel", bottom=True, bevel=0.05)
    m.part = 0
    return m


# ---- Shield Dome ----

def shield_dome():
    """NATO's Shield Dome: a great umbrella over the base. Between its white ribs there is cloth in the colour of the side and light in turn, and it twirls slowly on its stick."""
    m = Forge(1024, 202)
    m.slab(ring(8, 4.26, np.pi / 8), 0, 0.40, "apron", "apron", inset=0.012, bevel=0.05)
    big(m, [0, 0.38, 0], [(3.30, 0), (3.10, 0.62), (2.95, 0.72), (2.95, 0.98), (2.70, 1.10), (1.30, 1.45)], ["enamel", "enamel", "beam", "enamel", "team"], 28, None, (0, 2, 3, 4, 5), (0, 3, 5))
    big(m, [0, 1.70, 0], [(1.42, 0), (1.42, 0.45), (0.80, 0.75), (0.46, 1.5), (0.40, 4.3)], ["enamel", "enamel", "enamel", "enamel"], 20, None, (0, 1, 2, 3, 4), (0, 1, 3, 4))
    for y in (3.05, 3.65, 4.25):
        with m.only(0, 2), m.same("ring of the stick"):
            m.lathe([0, y, 0], [(0.42, 0), (0.72, 0.06), (0.72, 0.26), (0.42, 0.32)], ["gun", "beam", "gun"], 14)
    for n in around(m, 4, np.pi / 4):
        with m.same("foot of the shield"):
            bar(m, [[0, 0.36, 3.55], [0, 1.25, 3.0], [0, 2.1, 1.3]], [1, 0, 0], [0.80, 0.66, 0.5], [0.95, 0.75, 0.45], "enamel", coarse=(0, 1, 2))
    m.part = 3
    edge, high, step = 3.92, 7.18, np.pi / 4
    drop = lambda r: high - 2.62 * (r / edge) ** 1.75
    for n in around(m, 8):
        ways = np.linspace(-step / 2, step / 2, 5)
        spread = [0.30, 1.2, 2.1, 3.0, edge]
        rows = []
        for r in spread:
            t = (r - 0.3) / (edge - 0.3)
            rows.append([[np.sin(a) * (r - 0.50 * t ** 3 * np.cos(2 * a / step * np.pi / 2)), drop(r) + 0.10 * t * np.cos(2 * a / step * np.pi / 2), np.cos(a) * (r - 0.50 * t ** 3 * np.cos(2 * a / step * np.pi / 2))] for a in ways])
        with m.same(f"cloth {n % 2}"), m.whole():
            m.sheet([row[::-1] for row in rows], "team" if n % 2 else "veil", False, 50, coarse=((0, 2, 4), (0, 2, 4)))
        with m.same("inside of the cloth"), m.only(0, 2):
            m.sheet([[np.array(p) - [0, 0.20, 0] for p in row] for row in rows], "glow_under", False, 50, coarse=((0, 2, 4), (0, 2, 4)))
    for n in around(m, 8, step / 2):
        path = [[0, drop(r) + 0.05, r] for r in (0.25, 1.2, 2.1, 3.0, edge - 0.10)]
        with m.same("rib"):
            bar(m, path, [1, 0, 0], [0.26, 0.28, 0.30, 0.32, 0.34], 0.20, "enamel", coarse=(0, 2, 4))
        with m.same("tip"), m.only(0, 2):
            m.lathe([0, drop(edge) - 0.22, edge - 0.17], [(0.10, 0), (0.17, 0.12), (0.17, 0.32), (0.05, 0.44)], "beam", 7)
    big(m, [0, high - 0.06, 0], [(0.72, 0), (0.62, 0.18), (0.30, 0.26)], "enamel", 16, "enamel", (0, 1, 2), (0, 2))
    ball(m, 0, high + 0.36, 0, 0.32, "beam")
    m.part = 0
    return m


# ---- Harpoon Pier ----

def harpoon_pier():
    """NATO's Harpoon Pier: a giant crossbow on four legs in the sea. Its bow is as wide as the deck, and the rope of the harpoon is wound around its foot."""
    m = Forge(1024, 203)
    deck = cut(-4.85, 4.85, -4.85, 4.85, 1.55)
    m.slab(deck, 1.02, 1.60, "enamel", "apron", bevel=0.06, bottom=True)
    rim(m, deck, 0.72, 1.5, 1.90, 1.60, "team", "team", "team", 0.05)
    with m.only(0, 2):
        for k in (-2.7, 2.7):
            m.box([k, 0.78, 0], [0.40, 0.52, 9.0], "gun", bottom=True)
            m.box([0, 0.74, k], [9.0, 0.45, 0.40], "gun", bottom=True)
    big(m, [0, 1.60, 0], [(3.00, 0), (3.00, 0.10), (2.05, 0.10)], "lead", 28, None, (0, 1, 2), (1, 2))
    for n in around(m, 4, np.pi / 4):
        with m.same("leg"):
            m.tube([0, -4.0, 5.05], [0, 1.5, 5.05], 0.44, "steel", 12, ends=False)
            m.lathe([0, 1.5, 5.05], [(0.74, 0), (0.74, 0.62), (0.56, 0.80), (0.50, 1.35)], ["yellow", "yellow", "enamel"], 12, cap="enamel")
            m.lathe([0, 2.85, 5.05], [(0.30, 0), (0.30, 0.26), (0.10, 0.38)], "beam", 14)
    for n in around(m, 4):
        with m.same("brace"), m.only(0, 2):
            m.tube([-3.55, 0.7, 3.55], [3.55, -3.2, 3.55], 0.13, "steel", 6, ends=False)
            m.tube([3.55, 0.7, 3.55], [-3.55, -3.2, 3.55], 0.13, "steel", 6, ends=False)
        with m.same("fender"), m.only(0, 2):
            m.tube([-2.2, 1.18, 4.90], [2.2, 1.18, 4.90], 0.16, "rubber", 6)
    m.part = 1
    # The rope lies around the foot, turn beside turn.
    big(m, [0, 1.70, 0], [(2.05, 0), (2.05, 0.22), (1.55, 0.26)], ["enamel", "enamel"], 24, None, (0, 1, 2), (0, 1, 2))
    big(m, [0, 1.96, 0], [(1.62, 0), (1.62, 0.98)], "bright_rope", 24)
    big(m, [0, 2.92, 0], [(1.55, 0), (1.95, 0.02), (1.95, 0.22), (1.55, 0.34)], "enamel", 24, "pale", (1, 2, 3), (1, 2, 3))
    for s in (-1, 1):
        m.box([s * 0.62, 3.48, 0.1], [0.34, 0.72, 1.9], "enamel", taper=(1, 0.7), bevel=0.05)
    with at(m, 0, 3.85, 0, 0, -0.14):
        # The stock, and the bow across it.
        m.box([0, -0.30, 0.30], [0.78, 0.40, 6.3], "enamel", bottom=True, bevel=0.06)
        for s in (-1, 1):
            with m.only(0, 2), m.same("rail of the stock"):
                m.box([s * 0.34, 0.0, 0.7], [0.14, 0.28, 5.0], "gun", bevel=0.02)
        limb = np.array([[0.30, 2.62], [1.45, 2.50], [2.65, 1.78], [3.55, 0.62], [3.98, -0.52], [4.30, -0.98]])
        fat = [1.35, 1.30, 1.12, 0.86, 0.58, 0.32]
        for s in (-1, 1):
            path = [[s * x, -0.16, z] for x, z in limb]
            with m.same(f"limb {s}"):
                bar(m, path, UP, [0.52, 0.52, 0.46, 0.40, 0.34, 0.26], fat, "team", 34, coarse=(0, 1, 2, 3, 5))
            with m.same(f"horn of the bow {s}"):
                m.tube([s * 4.02, -0.16, -0.50], [s * 4.44, -0.16, -1.10], 0.27, "enamel", 8, thin=0.16)
            m.tube([s * 4.16, -0.10, -0.72], [s * 0.16, 0.02, -2.40], 0.075, "bright_rope", 5, ends=False)
        m.box([0, -0.14, 2.62], [1.25, 0.70, 1.35], "enamel", bottom=True, bevel=0.07)
        with m.only(0, 2):
            m.box([0, -0.10, -2.75], [1.05, 0.62, 0.80], "gun", bottom=True, bevel=0.05)
    m.part = 2
    with at(m, 0, 3.85, 0, 0, -0.14):
        m.tube([0, 0.12, -2.5], [0, 0.10, 4.5], 0.23, "enamel", 12)
        # The head: a broad point with two barbs that sweep back, and a fin above and below.
        flat = [(0.0, 5.98), (0.60, 4.70), (1.32, 3.10), (0.55, 3.86), (0.24, 3.70)]
        points = flat + [(-x, z) for x, z in flat[:0:-1]]
        top, low = [[x * 0.30, 0.34, 4.25 + (z - 4.25) * 0.80] for x, z in points], [[x, 0.10, z] for x, z in points]
        under = [[x * 0.30, -0.14, 4.25 + (z - 4.25) * 0.80] for x, z in points]
        count = len(points)
        m.solid([[low[a], low[(a + 1) % count], top[(a + 1) % count], top[a]] for a in range(count)] + [top], ["signal"] * (count + 1), 0.0)
        with m.only(0, 2):
            m.solid([[under[a], under[(a + 1) % count], low[(a + 1) % count], low[a]] for a in range(count)] + [under[::-1]], ["signal"] * (count + 1), 0.0)
        with m.only(0, 2):
            m.tube([0, 0.12, 3.05], [0, 0.12, 3.35], 0.30, "enamel", 10)
            m.hose([[0, 0.05, -2.45], [0.35, -0.10, -2.55], [0.9, -0.55, -2.1], [1.35, -1.15, -1.0]], 0.09, "bright_rope", 6)
    m.part = 0
    return m


def bright_rope(s):
    """A thick yellow rope, its turns side by side."""
    turn_ = np.sqrt(np.clip(1 - ((s.b / 0.24) % 1 * 2 - 1) ** 2, 0, 1))
    twist = 0.85 + 0.15 * np.sin(s.a * 22 + s.b * 14)
    return np.array([0.98, 0.66, 0.08]) * (0.30 + 0.75 * turn_ * twist)[..., None], 0.9, 0.0, 0, 0.04 * turn_


# ---- Pulse Array ----

def pulse_array():
    """United States: a loudspeaker with six sides, as large as a house, that shouts all machines down. Its steps glow, and copper is wound around its throat."""
    m = Forge(1024, 204)
    m.slab(ring(8, 4.26, np.pi / 8), 0, 0.40, "apron", "apron", inset=0.012, bevel=0.05)
    six = lambda r: ring(6, r, np.pi / 6)
    m.slab(six(3.55), 0.38, 2.10, "team", "enamel", high=six(2.62), bevel=0.06)
    m.slab(six(2.78), 1.98, 2.36, "team", "lead", bevel=0.05, bottom=True)
    for n in around(m, 6, np.pi / 6):
        with m.same("edge of the foot"):
            bar(m, [[0, 0.38, 3.52], [0, 2.02, 2.66]], [1, 0, 0], [0.62, 0.42], 0.42, "enamel")
    for n in around(m, 6):
        with at(m, 0, 1.22, 2.70, 0, -0.44), m.same("window of the foot"), m.only(0, 2):
            m.box([0, 0, 0], [1.55, 0.62, 0.16], "gun", bottom=True, bevel=0.03)
            m.face([[-0.64, -0.20, 0.09], [0.64, -0.20, 0.09], [0.64, 0.20, 0.09], [-0.64, 0.20, 0.09]], "volt")
    # Four condensers stand on the corners.
    for n in around(m, 4, np.pi / 4):
        with m.same("condenser"):
            m.lathe([0, 0.38, 3.62], [(0.56, 0), (0.56, 0.22), (0.46, 0.24), (0.46, 1.24), (0.56, 1.26), (0.56, 1.48)], ["gun", "gun", "copper", "enamel", "enamel"], 16, cap="enamel")
    m.part = 1
    big(m, [0, 2.36, 0], [(2.10, 0), (2.10, 0.32), (1.70, 0.46)], "enamel", 24, "gun", (0, 1, 2), (0, 1, 2))
    for s in (-1, 1):
        with m.same(f"arm {s}"):
            bar(m, [[s * 1.45, 2.6, -0.55], [s * 1.62, 3.7, -0.70], [s * 1.45, 4.95, -0.55]], [0, 0, 1], [1.9, 1.35, 0.8], [0.42, 0.40, 0.34], "enamel", coarse=(0, 1, 2))
    with at(m, 0, 4.72, -1.30, 0, np.pi / 2 - 0.30):
        half = np.pi / 6
        hexagon(m, [(0.95, 0.75), (1.75, 1.55), (3.02, 2.62)], ["team", "team"], half)
        hexagon(m, [(3.02, 2.62), (3.22, 2.72), (3.22, 3.10), (3.12, 3.18), (2.66, 3.14), (2.56, 2.72)], ["team", "team", "team", "team", "volt"], half)
        hexagon(m, [(2.56, 2.72), (2.14, 2.66), (2.06, 2.20), (1.58, 2.14), (1.44, 1.64), (1.00, 1.58), (0.84, 1.00), (0.0, 1.0)], ["enamel", "volt", "enamel", "volt", "enamel", "volt", "volt"], half)
        for n in around(m, 6, half):
            with m.same("edge of the horn"):
                bar(m, [[0, 0.72, 0.98], [0, 1.55, 1.80], [0, 2.66, 3.10]], [1, 0, 0], [0.26, 0.34, 0.44], 0.22, "enamel", coarse=(0, 1, 2))
        # Its throat, and the needle in the middle.
        big(m, [0, -1.35, 0], [(0.80, 0), (1.05, 0.12), (1.05, 0.40)], "team", 18, None, (0, 1, 2), (0, 2))
        big(m, [0, -0.95, 0], [(1.00, 0), (1.00, 1.55)], "copper", 18)
        big(m, [0, 0.55, 0], [(1.02, 0), (1.18, 0.05), (1.18, 0.32), (0.95, 0.40)], "enamel", 18, None, (0, 1, 2, 3), (1, 2))
        m.disc([0, -1.35, 0], [0, -1, 0], 0.80, "dark", 14)
        m.lathe([0, 1.0, 0], [(0.46, 0), (0.30, 0.9), (0.20, 2.05)], ["bright_copper"], 10)
        with m.only(0, 2):
            for h, r in ((0.35, 0.58), (0.80, 0.50), (1.25, 0.42)):
                m.lathe([0, 1.0 + h, 0], [(0.30, -0.02), (r, 0.0), (r, 0.16), (0.28, 0.18)], "bright_copper", 10)
        ball(m, 0, 3.22, 0, 0.36, "beam")
    m.part = 0
    return m


# ---- Vanishing Gun ----

def vanishing_gun():
    """France: a gun under a lid. A round roof of armour closes the pit in the middle of a small star fort; when somebody comes near it rises like a mushroom, with a long gun below it."""
    m = Forge(1024, 205)
    corner = [(1.55, 3.42), (1.95, 4.05), (4.92, 4.92), (4.05, 1.95), (3.42, 1.55)]
    star = []
    for n in range(4):
        star += corner
        corner = [(z, -x) for x, z in corner]
    wall, top = star, inset(star, 0.34)
    m.slab(wall, 0.0, 0.92, "enamel", "team", high=top, bevel=0.05)
    rim(m, top, 0.36, 0.86, 1.18, 0.92, "enamel", "enamel", "enamel", 0.04)
    big(m, [0, 0.90, 0], [(3.24, 0), (3.20, 0.36), (3.02, 0.42), (2.78, 0.42), (2.74, 0.04)], ["enamel", "enamel", "stripes", "dark"], 32, None, (0, 1, 3, 4), (0, 1, 3, 4))
    big(m, [0, 0.94, 0], [(2.76, 0), (1.80, 0.005)], "black", 24, "black", None, None)
    for n in around(m, 4, np.pi / 4):
        with m.same("lamp of the bastion"), m.only(0, 2):
            m.lathe([0, 0.92, 5.35], [(0.34, 0), (0.34, 0.34), (0.26, 0.38), (0.26, 0.60), (0.10, 0.74)], ["enamel", "enamel", "beam", "gun"], 10)
        if n == 1:
            with m.only(0, 2):
                for x in (-0.54, -0.18, 0.18, 0.54):
                    with m.same("shell"):
                        m.lathe([x, 0.92, 4.25], [(0.15, 0), (0.15, 0.72), (0.02, 1.18)], ["brass", "orange"], 8)
        else:
            with m.only(0, 2), m.same("hatch of the bastion"):
                m.box([0, 1.02, 4.28], [1.15, 0.22, 0.80], "pale", bevel=0.05)
    m.part = 1
    # What comes up: a drum with the gun in it, and its roof.
    big(m, [0, 0.55, 0], [(2.02, 0), (1.92, 2.0), (1.92, 3.25)], "enamel", 24, None, (0, 1, 2), (0, 2))
    with m.only(0, 2):
        big(m, [0, 1.25, 0], [(2.02, 0), (2.02, 0.34)], "stripes", 24)
    big(m, [0, 3.62, 0], [(1.90, 0), (2.58, 0.10), (2.70, 0.24), (2.70, 0.62), (2.52, 0.80)], ["dark", "enamel", "team", "team"], 32, None, (0, 1, 3, 4), (1, 3, 4))
    big(m, [0, 4.40, 0], [(2.52, 0), (2.10, 0.26), (1.45, 0.46), (0.72, 0.57), (0.0, 0.60)], "team", 32, None, (0, 1, 2, 4), (0, 1, 2, 4))
    # A crest runs over it from back to front, as on the helmet of a cuirassier.
    crest = [[0, 4.52, -2.42], [0, 4.86, -1.75], [0, 5.06, -0.9], [0, 5.12, 0.0], [0, 5.06, 0.9], [0, 4.86, 1.75], [0, 4.46, 2.55]]
    bar(m, crest, [1, 0, 0], [0.50, 0.54, 0.58, 0.60, 0.62, 0.64, 0.60], 0.30, "enamel", coarse=(0, 1, 3, 5, 6))
    m.box([0, 4.12, 2.60], [1.45, 0.34, 0.40], "gun", bottom=True, bevel=0.04)
    m.face([[-0.60, 4.02, 2.81], [0.60, 4.02, 2.81], [0.60, 4.23, 2.81], [-0.60, 4.23, 2.81]], "beam")
    m.box([0, 3.0, 1.85], [1.75, 1.10, 0.75], "gun", bottom=True, taper=(0.9, 0.8), bevel=0.07)
    m.part = 2
    m.tube([0, 3.0, 1.8], [0, 3.0, 3.75], 0.56, "enamel", 14, bevel=0.04)
    m.tube([0, 3.0, 3.7], [0, 3.0, 5.35], 0.36, "gun", 12, ends=False)
    m.tube([0, 3.0, 3.85], [0, 3.0, 4.10], 0.50, "beam", 12)
    m.tube([0, 3.0, 5.25], [0, 3.0, 6.22], 0.42, "enamel", 12, bevel=0.04)
    m.disc([0, 3.0, 6.225], [0, 0, 1], 0.34, "black", 10)
    with m.only(0, 2):
        for z in (5.52, 5.86):
            m.box([0, 3.0, z], [1.02, 0.40, 0.15], "black", bottom=True)
    m.part = 0
    return m


# ---- Iron Watch ----

EYE, EYE_UP = np.array([0, 5.42, 0.10]), 0.62
EYE_WAY = np.array([0, np.sin(EYE_UP), np.cos(EYE_UP)])


def iron_watch():
    """Germany: a giant of armour with one great amber eye that never sleeps, and two long guns at each shoulder."""
    m = Forge(1024, 206)
    m.slab(ring(8, 4.26, np.pi / 8), 0, 0.40, "apron", "apron", inset=0.012, bevel=0.05)
    m.slab(ring(8, 3.95, np.pi / 8), 0.38, 1.95, "enamel", "enamel", high=ring(8, 3.05, np.pi / 8), bevel=0.07)
    m.slab(ring(8, 3.42, np.pi / 8), 1.80, 2.38, "team", "team", high=ring(8, 3.10, np.pi / 8), bevel=0.06, bottom=True)
    for n in around(m, 8, np.pi / 8):
        with m.same("rib of the foot"):
            bar(m, [[0, 0.38, 3.95], [0, 1.98, 3.10]], [1, 0, 0], [0.70, 0.46], 0.40, "enamel")
    for n in around(m, 8):
        with at(m, 0, 1.12, 3.28, 0, -0.49), m.same("slit"), m.only(0, 2):
            m.box([0, 0, 0], [1.35, 0.44, 0.14], "black", bottom=True, bevel=0.02)
    big(m, [0, 2.36, 0], [(2.35, 0), (2.35, 0.26)], "beam", 24, "gun", (0, 1), ())
    m.part = 1
    m.slab(ring(8, 2.55, np.pi / 8), 2.60, 3.30, "enamel", "enamel", high=ring(8, 2.70, np.pi / 8), bevel=0.06, bottom=True)
    m.slab(ring(8, 2.70, np.pi / 8), 3.28, 4.35, "enamel", "enamel", high=ring(8, 1.75, np.pi / 8), bevel=0.06)
    # The shoulders with the guns.
    for s in (-1, 1):
        with m.same(f"shoulder {s}"):
            m.box([s * 2.52, 3.62, -0.10], [1.36, 1.42, 3.30], "team", bottom=True, bevel=0.10)
            m.box([s * 2.52, 4.36, -0.18], [0.62, 0.22, 2.70], "enamel", bevel=0.05, taper=(0.86, 0.94))
            m.box([s * 2.52, 3.68, 1.62], [1.30, 0.86, 0.35], "gun", bottom=True, bevel=0.04)
            with m.only(0, 2):
                m.box([s * 2.52, 3.62, -1.82], [1.02, 0.96, 0.22], "gun", bottom=True, bevel=0.04)
    # The eye.
    with at(m, *EYE, 0, np.pi / 2 - EYE_UP):
        bow = lambda r, a, b, n: [(max(r * np.sin(t), 0.0), r * np.cos(t)) for t in np.linspace(a, b, n)]
        big(m, [0, 0, 0], bow(1.80, np.pi, 0.94, 9), "team", 28, None, (0, 2, 4, 6, 8), (0, 3, 6, 8))
        big(m, [0, 0, 0], [(1.45, 0.86), (1.72, 0.96), (1.72, 1.30), (1.50, 1.46), (1.24, 1.34), (1.22, 1.02)], ["enamel", "enamel", "enamel", "enamel", "gun"], 28, None, (0, 1, 2, 3, 5), (1, 2, 3, 5))
        big(m, [0, 0, 0], [(1.23, 1.04), (0.90, 1.24), (0.52, 1.36)], "iris", 28, None, (0, 1, 2), (0, 2))
        big(m, [0, 0, 0], [(0.52, 1.36), (0.30, 1.41), (0.0, 1.43)], "pupil", 20, None, (0, 2), (0, 2))
        m.disc([0.34, 1.50, -0.38], [0, 1, 0], 0.20, "beam", 10)
        # A heavy brow of armour hangs over it.
        brow = [[1.92 * np.sin(t), 1.42 - 0.16 * abs(np.sin(t)), -1.50 * np.cos(t) - 0.10] for t in np.linspace(-1.35, 1.35, 9)]
        bar(m, brow, UP, 1.05, [0.30, 0.38, 0.46, 0.50, 0.52, 0.50, 0.46, 0.38, 0.30], "enamel", 34, coarse=(0, 2, 4, 6, 8))
    with m.only(0, 2):
        m.tube([-1.15, 5.9, -1.25], [-1.25, 7.25, -1.45], 0.05, "gun", 4)
    m.part = 2
    for s in (-1, 1):
        for x in (2.22, 2.84):
            with m.same("watch gun"):
                m.tube([s * x, 3.70, 1.6], [s * x, 3.70, 3.05], 0.29, "enamel", 12, bevel=0.03)
                m.tube([s * x, 3.70, 3.0], [s * x, 3.70, 4.85], 0.19, "gun", 10, ends=False)
                m.tube([s * x, 3.70, 4.75], [s * x, 3.70, 5.58], 0.28, "gun", 12, bevel=0.03)
                m.disc([s * x, 3.70, 5.585], [0, 0, 1], 0.17, "black", 10)
                with m.only(0, 2):
                    m.tube([s * x, 3.70, 3.25], [s * x, 3.70, 3.50], 0.27, "amber", 10)
    m.part = 0
    return m


# ---- Field Turret ----

def field_turret():
    """Germany: a small gun like a toy that is wound up. The key on top of it turns, and when it has run down, the gun is gone."""
    m = Forge(512, 207)
    m.small = True
    with at(m, 0, 0, 0, 0):
        cog(m, 0, 0, 0.42, 0.86, 0.98, 1.22, 10, "gun", "steel")
        for n in around(m, 3):
            with m.same("foot of the toy"):
                bar(m, [[0, 0.52, 0.70], [0, 0.46, 1.25], [0, 0.12, 1.50]], [1, 0, 0], [0.50, 0.46, 0.42], [0.30, 0.28, 0.20], "enamel", coarse=(0, 1, 2))
                m.lathe([0, 0, 1.42], [(0.42, 0), (0.34, 0.18)], "enamel", 8, cap="enamel")
        m.lathe([0, 0.80, 0], [(0.72, 0), (0.62, 0.30)], "enamel", 12, cap="gun")
    m.part = 1
    m.box([0, 1.55, -0.30], [1.15, 0.98, 1.10], "enamel", bottom=True, bevel=0.08)
    m.box([0, 2.06, -0.33], [1.24, 0.16, 1.20], "team", bevel=0.03)
    # The shield: a bow of armour with wings that lean back.
    for s in (-1, 1):
        front = [[s * 0.20, 1.06, 0.92], [s * 1.36, 1.12, 0.36], [s * 1.18, 2.12, -0.02], [s * 0.20, 2.30, 0.52]]
        back = [np.array(p) - [0, 0, 0.16] for p in front]
        faces = [front, back[::-1]] + [[back[k], back[(k + 1) % 4], front[(k + 1) % 4], front[k]] for k in range(4)]
        m.solid([f if s > 0 else f[::-1] for f in faces], "team", 0.03)
        with m.only(0, 2):
            m.box([s * 0.74, 1.42, -0.42], [0.42, 0.56, 0.62], "enamel", bottom=True, bevel=0.05)
    m.box([0, 1.68, 0.55], [0.62, 0.62, 0.90], "gun", bottom=True, bevel=0.05)
    m.part = 2
    m.tube([0, 1.68, 0.8], [0, 1.68, 1.55], 0.23, "enamel", 10)
    m.tube([0, 1.68, 1.5], [0, 1.68, 2.35], 0.145, "gun", 10, ends=False)
    m.tube([0, 1.68, 1.62], [0, 1.68, 1.80], 0.20, "amber", 10)
    m.tube([0, 1.68, 2.28], [0, 1.68, 2.74], 0.23, "enamel", 10)
    m.disc([0, 1.68, 2.745], [0, 0, 1], 0.13, "black", 8)
    # The key: it turns on the middle of the turret.
    m.part = 3
    m.lathe([0, 2.12, 0], [(0.20, 0), (0.20, 0.10), (0.10, 0.12), (0.10, 0.42)], "key", 8)
    for s in (-1, 1):
        for one, sides in ((0, 12), (2, 8), (3, 6)):
            with m.only(one, 1 if one == 0 else one), m.whole():
                turns = np.linspace(0, 2 * np.pi, sides, endpoint=False)
                out = lambda r, z: [[s * 0.44 + r * np.cos(t) * 1.08, 2.80 + r * np.sin(t), z] for t in turns]
                m.sheet([out(0.18, 0.09), out(0.42, 0.09), out(0.42, -0.09), out(0.18, -0.09), out(0.18, 0.09)][::-1], "key", True, 30, coarse=(range(5), range(sides)))
    m.part = 0
    return m


# ---- Crystal Spire ----

def spike(m, radius, high, tip, material, sides=6, foot=0.8, seed=0, lean=0.0):
    """A crystal that stands on y = 0: uneven sides, a point that is cut on a slant."""
    r = np.random.default_rng(seed)
    angles = np.linspace(0, 2 * np.pi, sides, endpoint=False) + r.uniform(-0.16, 0.16, sides)
    far = r.uniform(0.88, 1.10, sides)
    ring_ = lambda k, y, slant: [[np.sin(a) * radius * f * k, y + slant * np.cos(a - 0.7) * radius, np.cos(a) * radius * f * k] for a, f in zip(angles, far)]
    low, belly = ring_(foot, 0, 0), ring_(1.0, high - tip, 0.40)
    top = [lean * radius, high, 0.25 * radius]
    for n in range(sides):
        k = (n + 1) % sides
        m.face([low[n], low[k], belly[k], belly[n]], material)
        m.face([belly[n], belly[k], top], material)


def crystal_spire():
    """Pakistan: a mountain of rock salt. One great crystal glows over a burst of others, in a basin of sandstone with a roof of tile_team tiles, and its light shines through screens of cut stone."""
    m = Forge(1024, 208)
    eight = lambda r: ring(8, r, np.pi / 8)
    m.slab(eight(3.24), 0, 0.34, "sandstone", "sandstone", inset=0.015, bevel=0.05)
    m.slab(eight(2.92), 0.32, 1.32, "sandstone", "sandstone", high=eight(2.80), bevel=0.04)
    for n in around(m, 8):
        flat = np.cos(np.pi / 8)
        with m.same("screen"), m.only(0, 2):
            m.solid([[[-0.78, 0.50, 2.92 * flat + 0.01], [0.78, 0.50, 2.92 * flat + 0.01], [0.78, 1.18, 2.82 * flat + 0.03], [-0.78, 1.18, 2.82 * flat + 0.03]]], "jali")
    for n in around(m, 8, np.pi / 8):
        with m.same("pillar"):
            m.box([0, 0.86, 2.90], [0.46, 1.12, 0.40], "sandstone", bevel=0.04)
            with m.only(0, 2):
                m.lathe([0, 1.62, 2.86], [(0.17, 0), (0.24, 0.12), (0.17, 0.30), (0.02, 0.46)], "bright_copper", 8)
    m.slab(eight(3.18), 1.28, 1.52, "sandstone", "sandstone", bevel=0.04, bottom=True)
    outer, inner = eight(3.10), eight(1.98)
    for n in range(8):
        a, b = n, (n + 1) % 8
        with m.same("tiles"), m.whole():
            m.face([[outer[a][0], 1.53, outer[a][1]], [outer[b][0], 1.53, outer[b][1]], [inner[b][0], 2.02, inner[b][1]], [inner[a][0], 2.02, inner[a][1]]], "tile_team")
    big(m, [0, 1.90, 0], [(1.98, 0.10), (1.86, 0.20), (1.70, 0.02)], "bright_copper", 16, None, (0, 1, 2), (0, 1))
    m.lathe([0, 1.90, 0], [(1.90, 0.02), (1.10, 0.42), (0.6, 0.5)], "crust", 12)
    # The crystals. (x, z, way, lean, radius, length, point)
    grown = [(0.0, -0.10, 0.6, 0.04, 1.30, 7.02, 2.7), (0.62, 0.72, 0.72, 0.42, 0.72, 4.3, 1.5), (-0.85, 0.42, -1.10, 0.50, 0.66, 3.9, 1.4), (0.10, -0.95, 3.05, 0.40, 0.74, 4.6, 1.6),
             (-0.25, 1.10, -0.28, 0.62, 0.52, 2.9, 1.1), (1.05, -0.25, 1.85, 0.62, 0.55, 3.0, 1.1), (-0.95, -0.55, -2.05, 0.60, 0.58, 3.2, 1.2),
             (0.85, -1.15, 2.5, 0.72, 0.38, 2.1, 0.8), (1.15, 1.0, 0.95, 0.80, 0.34, 1.8, 0.7), (-1.05, 1.15, -0.75, 0.80, 0.36, 1.9, 0.7), (-0.6, -1.35, -2.7, 0.78, 0.34, 1.8, 0.7)]
    for n, (x, z, way, lean, radius, high, tip) in enumerate(grown):
        with at(m, x, 2.0, z, way, lean), m.only(0, 3 if n < 7 else 2):
            spike(m, radius, high, tip, "salt" if n in (0, 4, 5, 6, 8, 10) else "coral", 6 if n < 4 else 5, 0.86, n + 3, 0.15)
    # Smaller ones have grown on the sides of the great one.
    for y, t, size in ((1.9, 2.2, 0.40), (3.0, 5.0, 0.34), (3.6, 0.9, 0.28)):
        with at(m, np.sin(t) * 0.85, 2.0 + y, np.cos(t) * 0.85, t, 0.62), m.only(0, 2):
            spike(m, size, size * 4.6, size * 2, "salt", 5, 0.9, int(y * 10), 0.1)
    return m


# ---- Windmill Coil ----

AXLE = (0, 6.75, 2.15)


def windmill_coil():
    """Ukraine: a mill of the steppe with six sails as yellow as sunflowers. They charge a coil of copper that sits on its roof like a hat, and from its ball the lightning comes."""
    m = Forge(1024, 209)
    big(m, [0, 0, 0], [(3.86, 0), (3.82, 0.26)], "apron", 20, "apron")
    big(m, [0, 0.24, 0], [(2.66, 0), (2.58, 0.45), (2.52, 0.46), (1.78, 2.75)], ["shadow", "shadow", "plaster"], 20, None, (0, 1, 3), (0, 3))
    big(m, [0, 2.92, 0], [(1.78, 0), (2.02, 0.10), (2.02, 0.32), (1.6, 0.36)], "timber", 20, None, (0, 1, 2, 3), (1, 2))
    with m.only(0, 2):
        for t, high in ((0.62, 1.5), (-0.62, 1.5)):
            with at(m, 2.28 * np.sin(t), high, 2.28 * np.cos(t), t, -0.31), m.same("round window"):
                m.box([0, 0, 0], [0.82, 0.86, 0.16], "timber", bottom=True, bevel=0.03)
                m.face([[-0.28, -0.30, 0.09], [0.28, -0.30, 0.09], [0.28, 0.30, 0.09], [-0.28, 0.30, 0.09]], "homely")
        with at(m, 0, 1.25, -2.42, np.pi, -0.31):
            m.box([0, 0, 0], [1.15, 1.95, 0.20], "timber", bottom=True, bevel=0.03)
            m.box([0, -0.05, 0.08], [0.86, 1.65, 0.14], "team", bottom=True, bevel=0.02)
    # The wooden house, and its roof.
    y0, y1, w, z0, ridge = 3.15, 7.05, 1.42, 1.66, 9.15
    m.box([0, (y0 + y1) / 2, 0], [2 * w, y1 - y0, 2 * z0], "planks", bottom=True, bevel=0.03)
    for s in (-1, 1):
        m.face([[-w * s, y1, z0 * s], [w * s, y1, z0 * s], [0, ridge - 0.15, z0 * s]], "planks")
        for x in (-w, w):
            with m.same("post"):
                m.box([x, (y0 + y1) / 2, s * z0], [0.30, y1 - y0, 0.30], "timber", bevel=0.03)
        with m.only(0, 2):
            with m.same("belt"):
                m.box([0, y1 - 0.05, s * (z0 + 0.03)], [2 * w + 0.3, 0.28, 0.16], "timber", bottom=True)
            with m.same(f"window of the house {s}"):
                m.box([s * (w + 0.04), 5.15, 0], [0.12, 1.15, 1.05], "timber", bottom=True)
                x = s * (w + 0.11)
                m.face([[x, 4.70, 0.38 * s], [x, 4.70, -0.38 * s], [x, 5.60, -0.38 * s], [x, 5.60, 0.38 * s]], "homely")
        # The roof comes down far, with a kink at the eaves.
        long = z0 + 0.36 if s else 0
        line = [(0.0, ridge), (1.10, 7.95), (2.08, 6.55)]
        for (xa, ya), (xb, yb), name in ((line[1], line[2], "low roof"), (line[0], line[1], "high roof")):
            q = [[s * xb, yb, long * s], [s * xb, yb, -long * s], [s * xa, ya, -long * s], [s * xa, ya, long * s]]
            with m.same(f"{name} {s}"), m.whole():
                m.face(q, "shingle_team")
            with m.same(f"under the {name} {s}"), m.only(0, 2):
                m.face([np.array(p) - [0, 0.14, 0] for p in q[::-1]], "timber")
        for z in (-long, long):
            with m.same(f"board {s}"), m.only(0, 2):
                bar(m, [[s * x, y - 0.03, z] for x, y in line[::-1]], [0, 0, 1], 0.16, 0.30, "plaster", coarse=(0, 1, 2))
    m.box([0, ridge + 0.02, 0], [0.42, 0.24, 4.2], "timber", bottom=True, bevel=0.03)
    # The coil.
    base = 9.05
    m.slab(ring(8, 1.15, np.pi / 8), 8.45, base + 0.25, "timber", "gun", bevel=0.05)
    big(m, [0, base + 0.24, 0], [(0.98, 0), (0.98, 0.18), (0.74, 0.20), (0.62, 2.35)], ["gun", "gun", "copper"], 18, "gun", (0, 1, 2, 3), (0, 2, 3))
    with m.only(0, 2):
        for h, r in ((0.55, 1.10), (1.05, 1.00), (1.55, 0.90)):
            with m.same("turn of the coil"):
                m.lathe([0, base + h, 0], [(r - 0.18, 0), (r, 0.03), (r + 0.06, 0.12), (r, 0.21), (r - 0.18, 0.24)], "bright_copper", 18)
    hat = [(1.10 + 0.52 * np.cos(t), 11.98 + 0.40 * np.sin(t)) for t in np.linspace(-np.pi, np.pi, 9)]
    big(m, [0, 0, 0], hat, "bright_copper", 24, None, (0, 1, 2, 3, 4, 5, 6, 7, 8), (0, 2, 4, 6, 8))
    big(m, [0, 11.50, 0], [(0.62, 0), (0.80, 0.42), (0.42, 0.95), (0.30, 1.30)], "gun", 14, None, (0, 1, 2, 3), (1, 3))
    ball(m, 0, 13.02, 0, 0.66, "spark")
    # The sails.
    ax, az = AXLE[1], AXLE[2]
    m.tube([0, ax, z0], [0, ax, az - 0.1], 0.30, "gun", 10, ends=False)
    m.part = 3
    m.tube([0, ax, az - 0.24], [0, ax, az + 0.26], 0.52, "timber", 12)
    with at(m, 0, ax, az + 0.24, 0, np.pi / 2):
        m.lathe([0, 0, 0], [(0.40, 0), (0.32, 0.14), (0.0, 0.26)], "bright_copper", 10)
    for n in range(6):
        with at(m, 0, ax, az, 0, 0, n * np.pi / 3 + 0.2), m.same("sail"):
            m.box([0, 2.05, -0.02], [0.20, 3.55, 0.20], "timber", bottom=True, bevel=0.02)
            with at(m, 0, 0, 0, 0.16):
                q = [[-0.24, 0.95, 0.05], [0.52, 0.95, 0.05], [1.30, 3.62, 0.05], [-0.72, 3.62, 0.05]]
                with m.whole():
                    m.face(q, "sunny")
                    m.face([np.array(p) - [0, 0, 0.05] for p in q[::-1]], "sunny")
                with m.only(0, 2):
                    for a, b in ((0, 3), (1, 2), (3, 2)):
                        p, r = np.array(q[a]) + [0, 0, 0.02], np.array(q[b]) + [0, 0, 0.02]
                        m.tube(p, r, 0.055, "timber", 4, False)
                with m.only(0, 1):
                    for t in (0.0, 0.33, 0.66):
                        p, r = np.array(q[0]) * (1 - t) + np.array(q[3]) * t, np.array(q[1]) * (1 - t) + np.array(q[2]) * t
                        m.tube(p + [0, 0, 0.04], r + [0, 0, 0.04], 0.045, "timber", 4, False)
    m.part = 0
    # On the ground: jars that keep the charge, and a millstone.
    with m.only(0, 2):
        for x, z in ((2.75, -1.35), (3.10, -0.55), (-2.75, -1.35), (-3.10, -0.55)):
            with m.same("jar"):
                m.lathe([x, 0.26, z], [(0.36, 0), (0.36, 0.72), (0.24, 0.86), (0.20, 1.0)], ["copper", "gun", "gun"], 10, cap="gun")
                ball(m, x, 1.36, z, 0.19, "spark", 2)
    return m


setattr(paints.Paint, "bright_rope", staticmethod(bright_rope))
paints.SOFT |= {"bright_rope"}

MODELS = {"lens-tower": (lens_tower, "buildings"), "shield-dome": (shield_dome, "buildings"), "harpoon-pier": (harpoon_pier, "buildings"), "pulse-array": (pulse_array, "buildings"),
          "vanishing-gun": (vanishing_gun, "buildings"), "iron-watch": (iron_watch, "buildings"), "field-turret": (field_turret, "buildings"), "crystal-spire": (crystal_spire, "buildings"), "windmill-coil": (windmill_coil, "buildings")}
