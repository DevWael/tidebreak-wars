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
from model_parts import ring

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


CROOKED = (1.30, 0.20)    # the way the great crystal leans, and how far


def hotsalt(s):
    """The great crystal: red like the salt of the mountains, with a heart as bright as a lamp where the claws hold it. Each face has a light of its own,
    and there are no bright lines on the edges: where they met they looked like a star.
    Its blue stays below 0.23, so that no country paints over it."""
    cloud = noise(s.P, 0.9, 24, 4)
    band = noise(np.stack([s.b * 0.8 + 0.25 * s.a, s.b * 0 + 7, s.b * 0], -1) + s.P * 0.12, 0.8, 23)
    colour = np.array([1.0, 0.22, 0.225]) * (1 - band)[..., None] + np.array([1.0, 0.40, 0.225]) * band[..., None]
    way = np.array([float(np.mean(s.N[n])) for n in range(3)])
    face = 0.50 + 0.50 * max(0.0, float(way @ np.array([-0.45, 0.45, 0.77]))) + 0.30 * (np.sin(way[0] * 7 + way[2] * 11) > 0)
    hot = smooth(6.1, 3.6, s.P[..., 1] + 0.8 * (cloud - 0.5))
    colour = np.clip(colour * (0.84 + 0.30 * cloud)[..., None] * face, 0, 1)
    colour = colour * (1 - hot[..., None]) + np.array([1.0, 0.74, 0.22]) * hot[..., None] * (0.50 + 0.50 * face)
    # From near: steps of growth across each face, veins and cracks inside, and dust of salt.
    steps = noise(np.stack([s.b * 2.6 + 0.35 * s.a, s.b * 0 + way[0] * 9, s.b * 0], -1), 0.5, 25)
    vein = smooth(0.030, 0.0, np.abs(noise(s.P, 1.5, 26, 3) - 0.5))
    frost = smooth(0.60, 0.80, noise(s.P, 0.35, 29, 4))
    colour = colour * (0.80 + 0.36 * steps)[..., None]
    colour = colour * (1 - 0.24 * np.clip(vein, 0, 1) * (1 - 0.8 * hot))[..., None] + np.array([1.0, 0.62, 0.225]) * (0.20 * frost)[..., None]
    return np.clip(colour, 0, 1), 0.2 + 0.25 * frost, 0.0, np.clip(0.13 + 0.10 * face + 0.32 * hot - 0.08 * np.clip(vein, 0, 1), 0, 0.6), 0.02 * steps - 0.02 * np.clip(vein, 0, 1)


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


for _paint in (optic, veil, glow_under, volt, copper, bright_copper, iris, pupil, hotsalt, crust, sandstone, jali, tile_team, spark, signal, planks, timber, shingle_team, sunny, plaster, key):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"tile_team", "shingle_team", "plaster"}
paints.SOFT |= {"optic", "veil", "glow_under", "volt", "iris", "pupil", "spark", "signal", "hotsalt", "crust", "jali", "sunny"}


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


def dome(m, profile, count, start=0.0, wide=0.034, bolts=0.24, rings=(), skip=()):
    """Joints from the rim to the middle of a round roof, with bolts beside them, and rings of joints. profile: (radius, height) from outside to inside; rings: radii."""
    profile = np.asarray(profile, float)
    height = lambda r: float(np.interp(r, profile[::-1, 0], profile[::-1, 1]))
    spots = np.linspace(profile[0, 0], profile[-1, 0], 7)
    way = lambda r, t: unit([np.sin(t) * (height(r - 0.05) - height(r + 0.05)), 0.1, np.cos(t) * (height(r - 0.05) - height(r + 0.05))])
    for k in range(count):
        if k in skip:
            continue
        t = start + k * 2 * np.pi / count
        for a, b in zip(spots[:-1], spots[1:]):
            m.gap([[np.sin(t) * r, height(r) + 0.004, np.cos(t) * r] for r in (a, b)], way((a + b) / 2, t), wide)
        for r in np.arange(profile[-1, 0] + 0.12, profile[0, 0] - 0.06, bolts):
            for off in (-0.10, 0.10):
                m.bolts([[np.sin(t) * r + np.cos(t) * off, height(r), np.cos(t) * r - np.sin(t) * off]], way(r, t), 0.026)
    for r in rings:
        turns = np.linspace(0, 2 * np.pi, 33)
        for a, b in zip(turns[:-1], turns[1:]):
            m.gap([[np.sin(t) * r, height(r) + 0.004, np.cos(t) * r] for t in (a, b)], way(r, (a + b) / 2), wide)


def studs(m, y, r, count, radius=0.03, start=0.0, up=False):
    """Bolts around y: on a wall, or on a flat ring."""
    for t in start + np.arange(count) * 2 * np.pi / count:
        m.bolts([[np.sin(t) * r, y, np.cos(t) * r]], UP if up else [np.sin(t), 0, np.cos(t)], radius)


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
    """France: a gun under a lid. A round roof of armour closes the pit in the middle of a square fort with blunt corners; when somebody comes near it rises like a mushroom, with a long gun below it."""
    m = Forge(1024, 205)
    wall = cut(-4.9, 4.9, -4.9, 4.9, 1.75)
    top = inset(wall, 0.42)
    m.slab(wall, 0.0, 0.92, "enamel", "shadow", high=top, bevel=0.05)
    rim(m, top, 0.36, 0.86, 1.18, 0.92, "enamel", "enamel", "enamel", 0.04)
    big(m, [0, 0.90, 0], [(3.24, 0), (3.20, 0.36), (3.02, 0.42), (2.78, 0.42), (2.74, 0.04)], ["enamel", "enamel", "stripes", "dark"], 32, None, (0, 1, 3, 4), (0, 1, 3, 4))
    big(m, [0, 0.94, 0], [(2.76, 0), (1.80, 0.005)], "black", 24, "black", None, None)
    # The corners: magazines under lids in the colour of the side on both sides of the front, shells and a lamp behind. They differ, so that they make no star.
    for s in (-1, 1):
        q = [(s * 3.30, 3.98), (s * 3.98, 3.30), (s * 3.98, 1.70), (s * 1.70, 3.98)]
        with m.same(f"lid of the magazine {s}"):
            m.slab(q if s > 0 else q[::-1], 0.92, 1.30, "enamel", "team", inset=0.02, bevel=0.05)
    m.slab([(3.98, -1.70), (3.98, -3.30), (3.30, -3.98), (1.70, -3.98)], 0.92, 1.30, "enamel", "team", inset=0.02, bevel=0.05)
    with m.only(0, 2):
        for k in (-0.60, -0.20, 0.20, 0.60):
            with m.same("shell"):
                m.lathe([-3.10 + k * 0.72, 0.92, -3.10 - k * 0.72], [(0.17, 0), (0.17, 0.78), (0.02, 1.26)], ["brass", "orange"], 8)
    # The magazines have lids with hinges and handles, the walls joints, a door and gratings, the ring of the pit bolts.
    for x, z in ((3.24, 3.24), (-3.24, 3.24), (3.24, -3.24)):
        turned = np.arctan2(x, z)
        with at(m, x, 1.30, z, turned):
            m.gap([[-0.95, 0, 0.10], [0.95, 0, 0.10], [0.62, 0, 0.36], [-0.62, 0, 0.36]], UP, 0.036, closed=True)
            m.row([-1.10, 0, -0.30], [1.10, 0, -0.30], UP, 0.22, 0.030)
            m.gap([[-1.25, 0, -0.42], [1.25, 0, -0.42]], UP, 0.036)
            with m.only(0, 1):
                m.hose([[-0.20, -0.01, 0.22], [-0.20, 0.10, 0.22], [0.20, 0.10, 0.22], [0.20, -0.01, 0.22]], 0.026, "gun", 4)
                for h in (-0.7, 0.7):
                    m.box([h, 0.02, 0.0], [0.26, 0.07, 0.12], "gun")
    for n in around(m, 4):
        with m.baked():
            for x in (-2.4, -0.8, 0.8, 2.4):
                m.gap([[x, 0.06, 4.92], [x, 0.88, 4.52]], [0, 0.42, 0.9], 0.040)
            m.row([-3.0, 0.76, 4.60], [3.0, 0.76, 4.60], [0, 0.42, 0.9], 0.30, 0.032)
    with m.only(0, 1):
        with at(m, 0, 0.44, -4.72, np.pi, -0.43):    # a way in behind
            m.box([0, 0, 0], [1.05, 0.80, 0.12], "gun", bottom=True, bevel=0.03)
            m.box([0, -0.02, 0.05], [0.84, 0.66, 0.10], "enamel", bottom=True, bevel=0.03)
            m.box([0.28, 0.0, 0.12], [0.06, 0.22, 0.05], "gun", bottom=True)
        for s in (-1, 1):
            with at(m, s * 4.72, 0.47, 0, s * np.pi / 2, -0.43):
                m.box([0, 0, 0], [1.5, 0.56, 0.08], "gun", bottom=True, bevel=0.02)
                for h in (-0.16, 0, 0.16):
                    m.box([0, h, 0.05], [1.32, 0.07, 0.07], "enamel", bottom=True)
    studs(m, 1.32, 2.90, 32, 0.034, up=True)
    m.part = 1
    # What comes up: a drum with the gun in it, and its roof.
    big(m, [0, 0.55, 0], [(2.02, 0), (1.92, 2.0), (1.92, 3.25)], "enamel", 24, None, (0, 1, 2), (0, 2))
    with m.only(0, 2):
        big(m, [0, 1.25, 0], [(2.02, 0), (2.02, 0.34)], "stripes", 24)
    for n in around(m, 8, np.pi / 8):
        m.gap([[0, 1.68, 1.925], [0, 3.6, 1.925]], [0, 0, 1], 0.034)
    for y in (1.80, 2.66, 3.50):
        studs(m, y, 1.905, 40, 0.026)
    for a, b in zip(np.linspace(0, 2 * np.pi, 33)[:-1], np.linspace(0, 2 * np.pi, 33)[1:]):
        m.gap([[np.sin(t) * 1.93, 2.58, np.cos(t) * 1.93] for t in (a, b)], [np.sin((a + b) / 2), 0, np.cos((a + b) / 2)], 0.034)
    # It climbs on three toothed rails. Between them: a ladder behind, a grating and a door for shells at the sides.
    for t in (np.pi / 2 + 0.65, np.pi, -np.pi / 2 - 0.65):
        with at(m, angle=t), m.only(0, 1), m.same("rail of the lift"):
            m.box([0.52, 2.15, 1.86], [0.20, 3.0, 0.24], "gun", bottom=True, bevel=0.02)
            with m.baked():
                for y in np.arange(1.75, 3.6, 0.24):
                    m.box([0.52, y, 1.985], [0.14, 0.10, 0.04], "iron", bottom=True)
    with at(m, angle=np.pi), m.only(0, 1):
        for y in np.arange(1.85, 3.5, 0.32):
            m.tube([-0.62, y, 2.04], [-0.12, y, 2.04], 0.028, "gun", 4, ends=False)
        for x in (-0.62, -0.12):
            m.tube([x, 1.72, 2.04], [x, 3.62, 2.04], 0.034, "gun", 5)
    for s in (-1, 1):
        with at(m, angle=s * np.pi / 2), m.only(0, 1):
            m.box([0, 2.62, 1.90], [0.92, 1.05, 0.14], "gun", bottom=True, bevel=0.03)
            m.box([0, 2.62, 1.96], [0.74, 0.86, 0.12], "enamel", bottom=True, bevel=0.03)
            m.box([0.24, 2.62, 2.03], [0.07, 0.26, 0.06], "gun", bottom=True)
    big(m, [0, 3.62, 0], [(1.90, 0), (2.58, 0.10), (2.70, 0.24), (2.70, 0.62), (2.52, 0.80)], ["dark", "enamel", "team", "team"], 32, None, (0, 1, 3, 4), (1, 3, 4))
    big(m, [0, 4.40, 0], [(2.52, 0), (2.10, 0.26), (1.45, 0.46), (0.72, 0.57), (0.0, 0.60)], "team", 32, None, (0, 1, 2, 4), (0, 1, 2, 4))
    # A crest runs over it from back to front, as on the helmet of a cuirassier.
    crest = [[0, 4.52, -2.42], [0, 4.86, -1.75], [0, 5.06, -0.9], [0, 5.12, 0.0], [0, 5.06, 0.9], [0, 4.86, 1.75], [0, 4.46, 2.55]]
    bar(m, crest, [1, 0, 0], [0.50, 0.54, 0.58, 0.60, 0.62, 0.64, 0.60], 0.30, "enamel", coarse=(0, 1, 3, 5, 6))
    # The roof is made of plates: joints, bolts, a hatch, eyes for the crane and two periscopes.
    roof = [(2.50, 4.41), (2.10, 4.66), (1.45, 4.86), (0.72, 4.97), (0.40, 4.99)]
    dome(m, roof, 8, np.pi / 8, 0.040, 0.26, (1.62,))
    studs(m, 4.08, 2.705, 40, 0.032)
    for n in around(m, 8, np.pi / 8):
        m.gap([[0, 3.88, 2.705], [0, 4.22, 2.705]], [0, 0, 1], 0.040)
    with at(m, 1.22, 4.80, -0.72, np.arctan2(1.22, -0.72), 0.26):
        d.hatch(m, 0, 0, 0, 0.36, np.pi, "hatch of the roof", 0, "team")
    with m.only(0, 1):
        for t in (0.95, -0.95, np.pi - 0.75, np.pi + 0.75):
            with at(m, 2.05 * np.sin(t), 4.66, 2.05 * np.cos(t), t, 0.36):
                m.hose([[-0.13, -0.02, 0], [-0.10, 0.17, 0], [0.10, 0.17, 0], [0.13, -0.02, 0]], 0.034, "gun", 4)
        for x in (-0.82, 0.72):
            with at(m, x, 4.80, 1.25):
                m.box([0, 0.12, 0], [0.30, 0.34, 0.28], "gun", bevel=0.03)
                m.face([[-0.10, 0.10, 0.145], [0.10, 0.10, 0.145], [0.10, 0.24, 0.145], [-0.10, 0.24, 0.145]], "lens")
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
    # Collars, a rail of bolts and the pipes that cool it.
    with at(m, 0, 3.0, 0, 0, np.pi / 2):
        for z, r in ((2.35, 0.565), (3.45, 0.565), (5.38, 0.425), (6.08, 0.425)):
            studs(m, z, r, 16, 0.024)
        for z in (2.62, 3.20):
            for a, b in zip(np.linspace(0, 2 * np.pi, 17)[:-1], np.linspace(0, 2 * np.pi, 17)[1:]):
                m.gap([[np.sin(t) * 0.565, z, np.cos(t) * 0.565] for t in (a, b)], [np.sin((a + b) / 2), 0, np.cos((a + b) / 2)], 0.034)
    with m.only(0, 1):
        for s in (-1, 1):
            m.hose([[s * 0.72, 2.72, 2.1], [s * 0.66, 2.70, 2.7], [s * 0.60, 2.74, 3.5], [s * 0.46, 2.80, 3.95]], 0.06, "brass", 6)
            m.box([s * 0.72, 3.0, 2.24], [0.10, 0.62, 0.10], "gun", bottom=True)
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
    # The body: a round tin with a lid in the colour of the side.
    m.lathe([0, 1.04, -0.05], [(0.74, 0), (0.80, 0.10), (0.80, 0.86)], "enamel", 14, cap="enamel")
    m.lathe([0, 1.88, -0.05], [(0.90, 0), (0.90, 0.16), (0.72, 0.26)], "team", 14, cap="team")
    with at(m, 0, 0, -0.05):
        studs(m, 1.96, 0.905, 20, 0.022)
        studs(m, 2.145, 0.62, 14, 0.020, up=True)
        studs(m, 1.20, 0.805, 20, 0.020)
        for t in (np.pi - 1.1, np.pi + 1.1):
            m.gap([[np.sin(t) * 0.81, 1.10, np.cos(t) * 0.81], [np.sin(t) * 0.81, 1.86, np.cos(t) * 0.81]], [np.sin(t), 0, np.cos(t)], 0.026)
        with at(m, angle=np.pi), m.only(0, 1):    # the lid over its clockwork, and a tin for its shells
            m.box([0, 1.52, 0.80], [0.62, 0.50, 0.08], "gun", bottom=True, bevel=0.02)
            for y in (1.40, 1.52, 1.64):
                m.box([0, y, 0.84], [0.50, 0.055, 0.06], "enamel", bottom=True)
    # Two great shields, like an open book. Their pale edge parts them from everything behind them.
    for s in (-1, 1):
        def plate(grow, front, deep):
            a, b = np.array([s * (0.38 - grow), 0, 0.98]), np.array([s * (1.62 + grow), 0, 0.02])
            way = unit(b - a)
            out = np.array([-way[2], 0, way[0]]) * s
            lean = lambda p, y: p + out * (front - 0.16 * (y - 0.8)) + [0, y, 0]
            f = [lean(a, 0.78 - grow), lean(b, 0.92 - grow), lean(b, 2.22 + grow), lean(a, 2.50 + grow)]
            g = [p - out * deep for p in f]
            faces = [f, g[::-1]] + [[g[k], g[(k + 1) % 4], f[(k + 1) % 4], f[k]] for k in range(4)]
            return [q if s > 0 else q[::-1] for q in faces]
        m.solid(plate(0.0, 0.05, 0.12), "team", 0.03)
        with m.whole():
            m.solid(plate(0.10, -0.02, 0.12), "enamel")
        # Bolts along the edges, a rib, a slit to look through and a dent or two.
        front = np.array(plate(0.0, 0.05, 0.12)[0])
        front = front if s > 0 else front[::-1]
        way = unit(np.cross(front[1] - front[0], front[3] - front[0])) * s
        spot = lambda u, v: (front[0] * (1 - u) + front[1] * u) * (1 - v) + (front[3] * (1 - u) + front[2] * u) * v
        m.gap([spot(u, v) for u, v in ((0.12, 0.10), (0.88, 0.10), (0.88, 0.90), (0.12, 0.90))], way, 0.026, closed=True)
        for (u, v), (u2, v2) in (((0.06, 0.05), (0.94, 0.05)), ((0.94, 0.05), (0.94, 0.95)), ((0.94, 0.95), (0.06, 0.95)), ((0.06, 0.95), (0.06, 0.05))):
            m.row(spot(u, v), spot(u2, v2), way, 0.20, 0.026)
        with m.only(0, 1):
            for u in (0.32, 0.72):
                a, b, side = spot(u, 0.16), spot(u, 0.60), unit(front[1] - front[0]) * 0.05
                m.solid([[a - side + way * 0.06, a + side + way * 0.06, b + side + way * 0.06, b - side + way * 0.06][::s], [a - side, a - side + way * 0.06, b - side + way * 0.06, b - side][::s],
                         [a + side + way * 0.06, a + side, b + side, b + side + way * 0.06][::s], [b - side + way * 0.06, b + side + way * 0.06, b + side, b - side][::s], [a - side, a + side, a + side + way * 0.06, a - side + way * 0.06][::s]], "gun")
            q = [spot(0.30, 0.70), spot(0.74, 0.70), spot(0.74, 0.79), spot(0.30, 0.79)]
            m.face([c + way * 0.012 for c in q][::s], "black")
    m.box([0, 1.68, 0.72], [0.66, 0.70, 0.80], "gun", bottom=True, bevel=0.05)
    m.part = 2
    m.tube([0, 1.68, 0.9], [0, 1.68, 1.65], 0.33, "enamel", 12)
    m.tube([0, 1.68, 1.6], [0, 1.68, 2.35], 0.22, "gun", 10, ends=False)
    m.tube([0, 1.68, 2.25], [0, 1.68, 2.78], 0.34, "enamel", 12)
    with at(m, 0, 1.68, 0, 0, np.pi / 2):
        for z, r in ((1.22, 0.335), (1.54, 0.335), (2.36, 0.345), (2.66, 0.345)):
            studs(m, z, r, 12, 0.020)
    with m.only(0, 1):
        m.box([0, 2.06, 1.24], [0.10, 0.12, 0.34], "gun", bevel=0.015)
        for z in (1.72, 1.90, 2.08):
            m.tube([0, 1.68, z], [0, 1.68, z + 0.06], 0.255, "gun", 10)
        m.box([-0.46, 1.42, 0.95], [0.34, 0.36, 0.46], "enamel", bottom=True, bevel=0.03)    # shells in a tin
        for k in range(4):
            m.tube([-0.34 + 0.03 * k, 1.63 + 0.03 * k, 0.80 + 0.10 * k], [-0.12 + 0.03 * k, 1.68 + 0.03 * k, 0.80 + 0.10 * k], 0.035, "brass", 6)
    m.disc([0, 1.68, 2.785], [0, 0, 1], 0.22, "black", 8)
    # The key lies flat, so that it is seen from the height of play. (Upright, its two rings looked like the reels of a film camera.)
    m.part = 3
    m.lathe([0, 2.08, 0], [(0.30, 0), (0.30, 0.14), (0.15, 0.16), (0.15, 0.62)], "key", 8)
    m.box([0, 2.72, 0], [0.62, 0.28, 0.40], "key", bottom=True)
    for s in (-1, 1):
        for one, sides in ((0, 14), (2, 9), (3, 8)):
            with m.only(one, 1 if one == 0 else one), m.whole():
                turns = np.linspace(0, 2 * np.pi, sides, endpoint=False)
                out = lambda r, z: [[s * 0.94 + r * np.cos(t) * 1.35, 2.72 + z, r * np.sin(t)] for t in turns]
                m.sheet([out(0.22, 0.14), out(0.64, 0.14), out(0.64, -0.14), out(0.22, -0.14), out(0.22, 0.14)], "key", True, 30, coarse=(range(5), range(sides)))
        turns = np.linspace(0, 2 * np.pi, 25)
        for r in (0.30, 0.56):
            for a, b in zip(turns[:-1], turns[1:]):
                m.gap([[s * 0.94 + r * np.cos(t) * 1.35, 2.864, r * np.sin(t)] for t in (a, b)], UP, 0.024)
    m.part = 0
    return m


# ---- Crystal Spire ----

def crystal_spire():
    """Pakistan: one huge crystal of rock salt with a glowing heart. It leans, held by three claws of copper and a ring in the colour of the side, over a basin of sandstone and tiles."""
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
            m.face([[outer[a][0], 1.53, outer[a][1]], [outer[b][0], 1.53, outer[b][1]], [inner[b][0], 1.92, inner[b][1]], [inner[a][0], 1.92, inner[a][1]]], "tile_team")
    m.lathe([0, 1.80, 0], [(1.98, 0.10), (1.30, 0.32), (0.6, 0.40)], "crust", 12, cap="crust")
    # Young crystals grow around its foot.
    r = np.random.default_rng(11)
    with m.only(0, 1):
        for n in range(11):
            t = n * 2 * np.pi / 11 + r.uniform(-0.2, 0.2)
            far, high, thick = r.uniform(1.35, 1.80), r.uniform(0.40, 0.95), r.uniform(0.11, 0.20)
            with at(m, np.sin(t) * far, 1.92, np.cos(t) * far, t, r.uniform(0.15, 0.6), r.uniform(-0.3, 0.3)):
                hexagon(m, [(thick * 0.85, 0), (thick, high * 0.7), (0, high)], "hotsalt", t)
    # The great crystal: six faces, pointed at both ends. It leans, and nothing but three claws and a ring holds it.
    with at(m, -0.62, 1.75, -0.18, CROOKED[0], CROOKED[1]):
        r = np.random.default_rng(5)
        turns = np.linspace(0, 2 * np.pi, 6, endpoint=False) + r.uniform(-0.12, 0.12, 6)
        row = lambda radius, y, slant: [[np.sin(t) * radius, y + slant * np.cos(t - 1.0), np.cos(t) * radius] for t in turns]
        rows = [row(0.80, 0.0, 0.0), row(1.72, 2.2, 0.0), row(2.08, 4.85, 0.75)]
        for n in range(6):
            k = (n + 1) % 6
            with m.whole():
                for low, high in zip(rows, rows[1:]):
                    m.face([low[n], low[k], high[k], high[n]], "hotsalt")
                m.face([rows[2][n], rows[2][k], [0.18, 7.72, 0.10]], "hotsalt")
        for one, sides in ((0, 24), (2, 14), (3, 10)):
            with m.only(one, 1 if one == 0 else one), m.whole():
                band = [(1.25, 1.28), (2.22, 1.20), (2.42, 1.42), (2.42, 1.86), (2.22, 2.10), (1.55, 2.02)]
                m.lathe([0, 0, 0], band, ["dark", "team", "team", "team", "team"], sides)
        for n in around(m, 12, 0.55 + np.pi / 12):
            m.gap([[0, 1.42, 2.424], [0, 1.86, 2.424]], [0, 0, 1], 0.050)
            m.gap([[0, 1.88, 2.40], [0, 2.09, 2.24]], [0, 0.65, 0.75], 0.050)
        studs(m, 1.50, 2.425, 48, 0.034)
        studs(m, 1.78, 2.425, 48, 0.034)
        for n in around(m, 3, 0.55):
            path = [[0, -0.15, 2.05], [0, 1.0, 2.50], [0, 2.1, 2.62], [0, 3.05, 2.42], [0, 3.70, 1.86]]
            # A clasp of the ring under each claw, a rib and rivets on its back, and a pin at its root.
            with m.only(0, 1):
                m.box([0, 1.64, 2.36], [1.22, 0.98, 0.30], "copper", bottom=True, bevel=0.05)
                bar(m, [[0, 0.30, 2.50], [0, 1.0, 2.76], [0, 2.1, 2.88], [0, 2.95, 2.68]], [1, 0, 0], [0.20, 0.24, 0.22, 0.10], 0.14, "copper")
            for x in (-0.30, 0.30):
                for y, z in ((0.45, 2.52), (0.80, 2.66), (1.15, 2.75), (1.50, 2.79), (1.85, 2.83), (2.20, 2.84), (2.50, 2.77)):
                    m.bolts([[x, y, z]], [0, 0, 1], 0.045, "bolt")
            with m.same("claw"):
                bar(m, path, [1, 0, 0], [0.90, 0.94, 0.90, 0.66, 0.14], [0.50, 0.46, 0.44, 0.36, 0.12], "bright_copper", coarse=(0, 1, 2, 3, 4))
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
