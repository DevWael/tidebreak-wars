#!/usr/bin/env python3
"""
Builds the pieces of the fortresses on the big maps, into game/assets/scenery. Seven styles, and none is a copy of a real place:

    north-      a cold coast: low sloped walls of grey stone with turf on top, angular bastions, a white round citadel with a copper roof
    delta-      the walled city of a great river: brick on a stone foot, towers with tiled roofs in tiers, a citadel with a flag tower
    desert-     mud brick: walls and round towers that taper, a big gate, a keep with a courtyard and wind towers
    storm-      a granite coast: a sea battery with arched casemates, and what the old pieces of the Mount do not have
    coral-      a warm sea: the bastions of the north in white lime over coral stone, with green turf and tiled roofs
    ash-        a volcano: the same bastions in black lava with moss and roofs of rusty iron
    yard-       an old shipyard: the same bastions in brick with dry grass and slate, and a crane, a hull on its slipway and a boat shed

    forts.py                                    all models
    forts.py north-wall delta-gate              only these
    forts.py [names] --sheet picture.png        also draws them, from the game's angle and from the side
    forts.py [names] --measure                  what the finished files say about themselves

Painter, model maker, light and sheet renderer come from tools/maps/houses.py and mount.py; the rules are the same (metres, y up,
front at +z, y = 0 is the court). Soldiers stand 6.5 m above the court on every wall and house, so every place for them is level there.
tools/maps/forts.py puts the pieces together and knows how much ground each covers (FOOT).
"""
import argparse
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "maps"))
from forts import BASTION, hump  # noqa: E402  the one in tools/maps
from houses import boards, one, sheet  # noqa: E402
from houses import measure  # noqa: E402
from mount import GRANITE, LICHEN, MOSS, PALE, PI, WARM, WET, Model, around, cap_paint, chance, chimney, corbels, crenels, damp, flag, flags, granite, house_skins, slates, slit, span, tide  # noqa: E402
from pack_models import write_import_settings  # noqa: E402

FLOOR = 6.5         # where soldiers stand
DEEP = -1.5         # how far pieces reach into the ground
BOX = lambda x0, x1, z0, z1: [(x0, z1), (x1, z1), (x1, z0), (x0, z0)]          # corners in the order in which one walks around with the wall on the left


# ---------------------------------------------------------------- shapes

def quad(m, p, panel, l="0123", u=0.0, v=0.0, low=False):
    """A face with four corners (from the lower left on, against the clock) that shows its panel in metres. v: where on the panel its
    upper edge is; low: its lower edge is that of the panel. Larger than the panel: the picture is stretched."""
    p = np.array(p, float)
    along = p[1] - p[0] if np.linalg.norm(p[1] - p[0]) > np.linalg.norm(p[2] - p[3]) else p[2] - p[3]
    along /= np.linalg.norm(along)
    down = (p[0] + p[1] - p[2] - p[3]) / 2
    down -= along * (down @ along)
    down /= np.linalg.norm(down)
    a, b = (p - p[0]) @ along, (p - p[3]) @ down
    a, b = a - a.min(), b - b.min()
    w, h = m.panels[panel][:2]
    a, b = a * min(1, w / a.max()), b * min(1, h / b.max())
    m.face(p, panel, np.stack([a + min(u, w - a.max()), b + (h - b.max() if low else min(v, h - b.max()))], 1), l)


def grow(line, far, closed=True):
    """The same line, moved outwards."""
    p = np.array(line, float)
    way = np.roll(p, -1, 0) - p
    if not closed:
        way[-1] = way[-2]
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    out = np.stack([-way[:, 1], way[:, 0]], 1)
    last = np.roll(out, 1, 0)
    if not closed:
        last[0] = out[0]
    both = out + last
    return p + both * (2 * far / (both ** 2).sum(1, keepdims=True).clip(0.3))


def walls(m, lower, upper, y0, y1, panel, l="0123", closed=True, v=0.0, low=False, without=()):
    """Faces between two lines of corners; the panel runs on around the corners as far as it reaches."""
    lower, upper, u = np.array(lower, float), np.array(upper, float), 0.0
    w = m.panels[panel][0]
    for n in range(len(lower) - (0 if closed else 1)):
        k = (n + 1) % len(lower)
        far = np.hypot(*(lower[k] - lower[n]))
        if n not in without and far > 0.02:
            if u + far > w + 0.02:
                u = 0.0
            quad(m, [(lower[n][0], y0, lower[n][1]), (lower[k][0], y0, lower[k][1]), (upper[k][0], y1, upper[k][1]), (upper[n][0], y1, upper[n][1])], panel, l, u, v, low)
            u += far


def level(m, outline, y, panel, l="0123"):
    """A flat floor. The panel shows each place by itself, from the upper left corner on."""
    p, (w, h) = np.array(outline, float), m.panels[panel][:2]
    q = p - p.min(0)
    q = q * np.minimum(1, np.array([w, h]) / q.max(0))
    for n in range(1, len(p) - 1):
        m.face([(p[k][0], y, p[k][1]) for k in (0, n, n + 1)], panel, [q[k] for k in (0, n, n + 1)], l)


def breastwork(m, line, notch, section, sill, panels, l, closed=False):
    """A thick parapet along a line of corners. section: how far (inwards) and how high its four edges are, from the outer foot over the
    crest to the inner foot. notch: for each piece whether it is a gap for a gun, only as high as sill."""
    rows = [grow(line, -far, closed) for far, _ in section]
    high = [y for _, y in section]
    count, u = len(notch), 0.0
    for n in range(count):
        k = (n + 1) % len(line)
        y = [min(h, sill) if notch[n] else h for h in high]
        at = lambda e, c, yy=None: (rows[e][c][0], y[e] if yy is None else yy, rows[e][c][1])
        far = np.hypot(*(rows[0][k] - rows[0][n]))
        u = 0.0 if u + far > m.panels[panels[0]][0] else u
        for e, panel in enumerate(panels):
            quad(m, [at(e, n), at(e, k), at(e + 1, k), at(e + 1, n)], panel, l, u)
        u += far
        for side, c in ((-1, n), (1, k)):
            other = n + side
            if closed:
                other %= count
            if not notch[n] and 0 <= other < count and notch[other]:
                q = [at(0, c, min(high[0], sill)), at(3, c, min(high[3], sill)), at(2, c), at(1, c)]
                q = q if side > 0 else [q[1], q[0], q[3], q[2]]
                quad(m, q, panels[0], l)


def roof4(m, hx, hz, y, rise, panel, l, ridge=0.0, neck=0.0, lift=0.0, sag=0.0, steps=1, parts=1):
    """A roof with four sides, middle at x = z = 0. ridge: half its length. neck: half the depth of the hole on top, for a second storey.
    sag: how hollow it is, lift: how far its corners rise, as on the great rivers of the east."""
    w, h = m.panels[panel][:2]
    tx, tz = max(ridge, neck), neck
    s, t = np.linspace(-1, 1, parts + 1), np.linspace(0, 1, steps + 1)
    for side in range(4):
        ax, az, bx, bz = (hx, hz, tx, tz) if side % 2 == 0 else (hz, hx, tz, tx)
        long = np.hypot(az - bz, rise)
        point = lambda i, j: (s[i] * (ax + (bx - ax) * t[j]), y + rise * ((1 - sag) * t[j] + sag * t[j] ** 2) + lift * abs(s[i]) ** 3 * (1 - t[j]) ** 2, az + (bz - az) * t[j])
        shows = lambda i, j: (np.clip(w / 2 + point(i, j)[0], 0, w), max(0, h - t[j] * long))
        with m.at(turn=side * PI / 2):
            for i in range(parts):
                for j in range(steps):
                    q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                    m.face([point(*c) for c in q], panel, [shows(*c) for c in q], l)


def ridges(m, hx, hz, y, rise, panel, l, ridge=0.0, neck=0.0, lift=0.0, sag=0.0, thick=0.3):
    """Rolls of tiles over the four corners of roof4, and over its ridge."""
    tx, tz = max(ridge, neck), neck
    for a, b in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        spot = lambda t: np.array([a * (hx + (tx - hx) * t), y + rise * ((1 - sag) * t + sag * t * t) + lift * (1 - t) ** 2 + 0.06, b * (hz + (tz - hz) * t)])
        for t0, t1 in ((-0.04, 0.5), (0.5, 1.0)) if sag else ((0, 1),):
            m.bar(spot(t0), spot(t1), thick, panel, l, 3)
    if ridge > neck:
        m.bar((-ridge - 0.2, y + rise + 0.08, 0), (ridge + 0.2, y + rise + 0.08, 0), thick * 1.3, panel, l, 4)


def saddle(m, x0, x1, half, eave, ridge, roof, gable, l="0123", over=0.4, z=0.0, floor=None):
    """A roof with two sides along x, and the two walls under its ends."""
    k = (ridge - eave) / half
    a = half + over
    for s in (1, -1):
        q = [(x0 - over, eave - over * k, z + s * a), (x1 + over, eave - over * k, z + s * a), (x1 + over, ridge, z), (x0 - over, ridge, z)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], roof, l)
    if gable:
        w, h = m.panels[gable][:2]
        for x, s in ((x1, 1), (x0, -1)):
            low = eave if floor is None else floor
            for q in ([(x, low, z + s * half), (x, low, z - s * half), (x, eave, z - s * half), (x, eave, z + s * half)], [(x, eave, z + s * half), (x, eave, z - s * half), (x, ridge, z)]):
                if len(q) == 3 or eave > low:
                    m.face(q, gable, [(w / 2 - s * (c[2] - z) * w / 2 / half, min(h, ridge - c[1])) for c in q], l)


def disc_floor(m, r, y, sides, panel, l):
    a = np.arange(sides) * 2 * PI / sides
    level(m, np.stack([np.sin(a) * r, np.cos(a) * r], 1), y, panel, l)


def ngon(sides, r, start=0.0):
    """Corners in the order in which one walks around with the wall on the left."""
    a = start + np.arange(sides) * 2 * PI / sides
    return np.stack([np.sin(a) * r, np.cos(a) * r], 1)


def gun(m, x, y, z, turn, l="01", size=1.0):
    """An old gun on its carriage. It points along z."""
    with m.at(x, y, z, turn):
        m.bar((0, 0.85 * size, -1.0 * size), (0, 0.98 * size, 1.5 * size), 0.52 * size, "iron", l, 5, 0.32 * size)
        m.box(-0.38 * size, 0.38 * size, 0.12, 0.72 * size, -1.15 * size, 0.55 * size, "wood", l=l, without="b", taper=0.06)


def gun_skins(m):
    m.skin("iron", 1.0, 1.0, lambda s: (s.fill((62, 64, 64), 0.12, 0.3), s.put(np.clip(s.rough(0.3, 3) - 0.2, 0, 1), (104, 74, 54), 0.5)), 0.4)
    m.skin("wood", 1.2, 1.2, boards((112, 88, 64), 0.2), 0.5)


def vault(m, half, spring, rise, front, back, top, panels, l, steps, shape=2.0):
    """The arch of a gate and the wall above it up to top. The way is clear between -half and half; panels: outside, inside, below.
    The outside shows x from -half on, and its upper edge."""
    x = -half * np.cos(np.linspace(0, PI, steps + 1))
    y = spring + rise * (1 - np.abs(x / half) ** shape).clip(0) ** (1 / shape)
    w = m.panels[panels[2]][0]
    far = np.concatenate([[0], np.cumsum(np.hypot(np.diff(x), np.diff(y)))])
    far *= min(1, w / far[-1])
    deep = m.panels[panels[2]][1]
    for n in range(steps):
        a, b = n, n + 1
        for z, s, panel in ((front, 1, panels[0]), (back, -1, panels[1])):
            q = [(x[a], y[a], z), (x[b], y[b], z), (x[b], top, z), (x[a], top, z)]
            uv = [(half + s * c[0], top - c[1]) for c in q]
            m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], panel, uv if s > 0 else [uv[1], uv[0], uv[3], uv[2]], l)
        m.face([(x[a], y[a], back), (x[b], y[b], back), (x[b], y[b], front), (x[a], y[a], front)], panels[2], [(far[a], 0), (far[b], 0), (far[b], deep), (far[a], deep)], l)


def wedge_stones(s, half, spring, rise, top, tone=PALE, wide=0.8, shape=2.0):
    """The ring of cut stones around the arch that vault() makes, on the panel of the wall above it."""
    far = (np.abs((s.x - half) / half) ** shape + np.clip((top - s.y - spring) / rise, 0, 9) ** shape) ** (1 / shape)
    more = 1 + wide / min(half, rise + 1)
    ring = np.clip((more - far) * 12, 0, 1) * (top - s.y > spring - 0.02)
    part = np.floor(np.arctan2(s.x - half, (top - s.y - spring) * half / rise) / 0.13)
    c = np.array(tone) * (0.80 + 0.28 * chance(part, 4))[..., None]
    s.c += (c - s.c) * (ring * 0.9)[..., None]
    s.times(1 - 0.35 * np.clip(1 - np.abs(far - more) * 14, 0, 1))


# ---------------------------------------------------------------- what the walls are made of

COLD, COLDER = (122, 124, 122), (94, 99, 102)
CHALK, FALU, OCHRE_N = (212, 210, 200), (132, 58, 44), (190, 144, 74)
TURF, HAY = (92, 104, 58), (136, 130, 82)
CLAY, FIRED = (142, 88, 68), (166, 106, 80)
TILE, GLAZE = (158, 92, 62), (74, 98, 84)
MUD, STRAWY, PLASTER, EARTH = (166, 112, 80), (188, 138, 102), (226, 212, 184), (148, 100, 72)      # red earth, so that the walls stand out from the sand


def foot(s, y, high=1.0, colour=(66, 70, 46)):
    """Moss and wet earth at the foot of a wall that stands on y. The same as in mount.py, but it never climbs up to the top."""
    climb = np.clip(1 - (y - s.y) / (high * (1 + 0.45 * s.noise(0.9, 50) + 0.25 * s.noise(0.25, 50)).clip(0.4, 1.8)), 0, 1)
    s.put(climb ** 0.7, colour, 0.7)


def rubble_wall(s, high=0.55, dirt=1.0):
    """Grey stone of a cold coast, in rough courses."""
    granite(s, (COLD, COLDER), high, 1.05, dirt)
    s.put(np.clip(s.rough(1.4, 5) - 0.30, 0, 1), (158, 158, 150), 0.6)
    s.put(np.clip(s.rough(0.7, 4) - 0.55, 0, 1), (166, 130, 66), 0.5)          # orange lichen of the sea


def turf(s, path=None):
    """Grass that sheep keep short. path: (y, half its width) of a trodden way."""
    s.fill(TURF, 0.10, 1.6)
    s.put(np.clip(s.rough(1.6, 5) * 0.9, 0, 1), HAY, 0.65)
    s.put(np.clip(s.rough(0.9, 4) - 0.35, 0, 1), (66, 82, 44), 0.7)
    s.times(1 + 0.10 * s.noise(0.18) + 0.05 * s.grain())
    if path is not None:
        s.put(np.clip(1.4 - np.abs(s.y - path[0] + 0.18 * s.noise(2.2)) / path[1], 0, 1), (146, 134, 108), 0.8)
    s.up += 0.03 * s.rough(0.3, 3)
    s.r[:] = 0.95


def lime(s, bare=0.0):
    """Whitewash over stone; rain and salt have taken some of it."""
    granite(s, (COLD, WARM), 0.5, 0.9)
    left = np.clip((0.75 - s.rough(1.2, 5) - bare) * 4, 0, 1)
    white = np.array(CHALK) * (1 + 0.05 * s.rough(0.8, 4))[..., None]
    s.c += (white - s.c) * (0.93 * left)[..., None]
    s.streaks(0, 99, 0, 5, 0.30, (120, 120, 110), 0.2)
    s.put(np.clip(s.rough(2.0, 4) - 0.4, 0, 1), (176, 168, 146), 0.6)


def planks(colour, wide=0.24):
    """Upright boards, painted long ago."""
    def paint(s):
        s.fill(colour, 0.06, 1.0)
        n = np.floor(s.x / wide)
        s.times(0.88 + 0.20 * chance(n, 3))
        s.times(1 - 0.35 * np.clip(1.3 - np.minimum(s.x % wide, wide - s.x % wide) * s.px, 0, 1))
        s.put(np.clip(s.noise(0.12, 1.4) * 0.8 - 0.1, 0, 1), tuple(0.6 * c + 70 for c in colour), 0.45)
        s.up += 0.02 * (np.minimum(s.x % wide, wide - s.x % wide) < 0.03)
    return paint


def copper(s):
    """A roof of copper sheets that the sea has turned green."""
    s.fill((104, 148, 130), 0.06, 1.2)
    s.put(np.clip(s.noise(0.5, 3) * 0.8, 0, 1), (140, 176, 156), 0.6)
    s.put(np.clip(s.rough(1.2, 4) - 0.35, 0, 1), (84, 92, 76), 0.6)
    seam = np.abs(s.x / 0.7 % 1 - 0.5) > 0.44
    s.times(1 - 0.22 * seam - 0.18 * (np.abs(s.y / 1.8 % 1 - 0.5) > 0.47))
    s.up += 0.05 * seam
    s.r[:], s.m[:] = 0.6, 0.25


def bricks(s, base=None, mould=0.6):
    """Old brick, bleached and blackened by the rains. base: from this y on it is a foot of cut stone."""
    s.fill(CLAY, 0.05, 2)
    s.bricks(tone=CLAY, long=0.46, high=0.19, joint=(150, 130, 112))
    s.put(np.clip(s.rough(1.8, 5) * 0.7, 0, 1), FIRED, 0.5)
    s.put(np.clip(s.rough(1.0, 5) - 0.35, 0, 1), (176, 150, 122), 0.6)
    s.streaks(0, 99, 0, 4.5, mould, (54, 50, 46), 0.18)
    s.put(np.clip(s.rough(2.4, 5) - 0.35, 0, 1), (70, 66, 58), mould)
    if base is not None:
        old = s.c.copy()
        s.blocks(1.3, 0.62, [(158, 148, 128)], 0.72)
        s.put(np.clip(s.rough(1.0, 5) - 0.1, 0, 1), (96, 96, 74), 0.6)
        k = np.clip((s.y - base) * s.px, 0, 1)[..., None] * np.ones_like(old)
        s.c = old + (s.c - old) * k
        s.put(s.area(-1, base - 0.14, 999, base + 0.10), (186, 176, 154), 0.9)
        s.times(1 - 0.3 * s.area(-1, base + 0.1, 999, base + 0.3, 0.1))
    foot(s, s.h - 1.4, 0.9, (74, 76, 52))
    s.r[:] = 0.9


def tiles(s, colour=TILE, trim=GLAZE, old=0.5):
    """Hollow tiles in rows seen from outside; the lowest ones are glazed."""
    wide, high = 0.42, 0.46
    col, row = np.floor(s.x / wide), np.floor(s.y / high)
    round_ = np.cos((s.x / wide - col - 0.5) * 2 * PI)
    s.c[:] = np.array(colour, float) * (0.82 + 0.30 * chance(col, row))[..., None]
    s.times(0.86 + 0.26 * round_ - 0.22 * ((s.y / high) % 1 > 0.88))
    s.times(1 + 0.08 * s.rough(1.8, 4))
    s.put(np.clip(s.rough(1.4, 5) - 0.75 + old, 0, 1), (84, 78, 64), 0.6)
    s.put(np.clip(s.rough(0.7, 4) - 0.45, 0, 1), (120, 116, 78), 0.55)
    s.put(np.clip((s.y - s.h + 0.5) * s.px, 0, 1) * np.ones_like(s.up), tuple(1.0 * c for c in trim), 0.7)
    s.up += 0.05 * round_
    s.r[:] = 0.65


def mud(s, colour=MUD, holes=(), smooth=0.0):
    """Mud brick under a coat of clay and straw that is laid on anew after each rain. holes: heights with the ends of palm beams."""
    s.fill(colour, 0.06, 2.0)
    s.put(np.clip(s.rough(2.2, 5) * 0.8, 0, 1), tuple(min(235, 1.12 * c) for c in colour), 0.6)
    s.put(np.clip(s.rough(1.1, 5) - 0.35, 0, 1), tuple(0.86 * c for c in colour), 0.7)
    s.streaks(0, 99, 0, 3.5, 0.38 * (1 - smooth), (118, 84, 62), 0.25)
    bare = np.clip((s.rough(1.2, 5) - 0.72 + 0.2 * smooth) * 6, 0, 1)          # the coat has fallen off and shows the bricks
    old = s.c.copy()
    s.bricks(tone=(158, 110, 80), long=0.5, high=0.2, joint=(182, 140, 104))
    s.c = old + (s.c - old) * bare[..., None]
    s.times(1 + 0.025 * s.grain())
    for y in holes:
        a = (np.abs(s.x / 1.0 % 1 - 0.5) < 0.09) * s.area(-1, y, 999, y + 0.17)
        s.put(a, (70, 52, 38), 0.9)
        s.times(1 - 0.22 * (np.abs(s.x / 1.0 % 1 - 0.5) < 0.09) * s.area(-1, y + 0.17, 999, y + 0.8, 0.3))
    foot(s, s.h - 1.4, 0.9, (140, 102, 76))
    s.up += 0.03 * s.rough(0.6, 3)
    s.r[:] = 0.95


def mud_cap(s):
    """Panel "cap": to 0.55 the top, below it the inner side."""
    mud(s, STRAWY)
    s.put(s.area(-1, -1, 99, 0.55), PLASTER, 0.8)


def brick_cap(s):
    bricks(s)
    s.put(s.area(-1, -1, 99, 0.55), (168, 156, 134), 0.75)
    s.put(s.area(-1, -1, 99, 0.6) * np.clip(s.rough(0.5, 4), 0, 1), (84, 80, 68), 0.7)


def packed(s, tone=(168, 142, 108)):
    """A floor of clay, trodden hard."""
    s.fill(tone, 0.07, 1.4)
    s.put(np.clip(s.rough(1.6, 5) * 0.8, 0, 1), (196, 170, 132), 0.6)
    s.put(np.clip(s.rough(0.8, 4) - 0.4, 0, 1), (128, 104, 78), 0.6)
    s.r[:] = 0.95


def lattice(s, x, y, w, h, colour, light=(206, 190, 150)):
    """A window of wooden bars with paper or a shutter behind."""
    s.hole(x, y, w, h, colour, 0.06)
    a = s.area(x - w / 2 + 0.08, y + 0.08, x + w / 2 - 0.08, y + h - 0.08)
    bars = ((s.x - x) / 0.24 % 1 < 0.35) | ((s.y - y) / 0.24 % 1 < 0.35)
    s.put(a * ~bars, light, 0.7)


# ---------------------------------------------------------------- broken walls

def breach(name, seed, paints, stones, thick=(-2.2, 2.3), heights=(2.4, 4.6, 6.6), lean=0.35):
    """16 m of wall that has fallen. Both ends still stand in steps; between them lies a heap of stones, as high as hump() says, and
    tools/maps/forts.py makes the ground under it just as high. Nothing on the way of a tank sticks out more than 0.35 m."""
    m = Model(name, 512, seed)
    m.deep = 0.5
    wall, top_, heap = paints
    m.skin("wall", 6, 8.2, wall, 1.0)
    m.skin("inside", 5, 5, wall, 0.6)
    m.skin("top", 5, 5, top_, 0.8)
    m.skin("heap", 14, 13, lambda s: (heap(s), s.times(1.25)), 0.75)
    m.skin("stone", 1.6, 1.6, stones, 0.6)
    dice = np.random.default_rng(seed)
    z0, z1 = thick
    for s in (-1, 1):
        inner = [5.7, 6.35 + dice.uniform(0, 0.3), 7.0 + dice.uniform(0, 0.4)]
        y = DEEP
        for n, high in enumerate(heights):
            a, b, high = inner[n], inner[n] + dice.uniform(0.1, 0.5), high + dice.uniform(-0.3, 0.3)
            k = lambda yy: lean * (6.5 - yy) / 6.5                          # the outer face leans back
            low, up = [(s * a, z1 + k(y)), (s * 8, z1 + k(y)), (s * 8, z0), (s * (a + dice.uniform(-0.3, 0.3)), z0)], [(s * b, z1 + k(high)), (s * 8, z1 + k(high)), (s * 8, z0), (s * (b + dice.uniform(-0.2, 0.4)), z0)]
            if s < 0:
                low, up = [low[1], low[0], low[3], low[2]], [up[1], up[0], up[3], up[2]]
            for e in range(4):
                f = (e + 1) % 4
                end = e == (3 if s > 0 else 1)
                if (e == (1 if s > 0 else 3)) and n < 2:
                    continue
                quad(m, [(low[e][0], y, low[e][1]), (low[f][0], y, low[f][1]), (up[f][0], high, up[f][1]), (up[e][0], high, up[e][1])], "inside" if end else "wall", "0123" if e != (1 if s > 0 else 3) else "012", 0.4 * n, max(0, 6.6 - high))
            level(m, up, high, "top", "0123")
            y = high
    for l, nx, nz in (("0", 12, 10), ("1", 9, 8), ("2", 6, 6), ("3", 3, 4)):    # the heap
        u, v = np.meshgrid(np.linspace(-6.4, 6.4, nx + 1), np.linspace(6.2, -6.2, nz + 1), indexing="ij")
        wave = 0.16 * np.sin(u * 1.7 + v * 0.8) * np.cos(v * 1.9 - u * 0.5)
        edge = np.minimum((6.2 - np.abs(v)) / 1.6, 1)
        y = hump(u, v) + 0.15 + 0.5 * wave - 0.45 * (1 - edge) + 1.5 * np.clip((np.abs(u) - 4.8) / 1.6, 0, 1) ** 1.4 * np.exp(-(v / 3.2) ** 2)
        p = np.stack([u, y, v], 2)
        m.grid(p, "heap", l)
    spots = [(dice.uniform(-6, 6), dice.normal(0, 2.8)) for _ in range(34)]
    for n, (x, z) in enumerate(spots):
        size = dice.uniform(0.35, 0.8) * (1.5 if abs(x) > 4.9 else 1.0)
        z = float(np.clip(z, -5.2, 5.2))
        out = float(hump(x, z)) + (0.32 if abs(x) < 4.6 else 0.7 + 0.5 * dice.random()) * min(1, size)
        with m.at(x, out, z, dice.uniform(0, 6), dice.uniform(-0.2, 0.2), dice.uniform(-0.2, 0.2)):
            m.box(-size * 0.8, size * 0.8, -0.9 * size, 0, -size * 0.55, size * 0.55, "stone", l="012" if n < 12 else "01" if n < 24 else "0", without="b", taper=0.12 * size)
    return m


# ---------------------------------------------------------------- the north

BANK = [(-0.1, 5.7), (0.7, 7.35), (1.9, 7.6), (2.05, FLOOR)]       # the turf parapet: how far inwards, how high


def north_skins(m, wide=8.0, wrap=False, slits=True):
    def scarp(s):
        rubble_wall(s)
        if slits:
            for x in np.arange(2.0, s.w, 4.0):
                slit(s, x, 3.0, 0.9)
        s.put(s.area(-1, -1, 999, 0.32), (170, 168, 158), 0.8)             # the cordon
        s.times(1 - 0.4 * s.area(-1, 0.32, 999, 0.6, 0.15))
        damp(s, 0.3, 5, 0.5)
        s.put(np.clip(s.noise(3, 6) - 0.4, 0, 1), (150, 146, 130), 0.4)
        foot(s, s.h - 1.5, 1.4)
    m.skin("scarp", wide, 7.6, scarp, 1.0, wrap)
    m.skin("turf", wide, 4.2, lambda s: turf(s), 0.8, wrap)
    m.skin("inner", wide, 1.6, lambda s: (rubble_wall(s, 0.4), s.put(np.clip(1 - s.y / 0.3, 0, 1) * np.ones_like(s.up), TURF, 0.8)), 0.5, wrap)


def north_wall():
    m = Model("north-wall", 512, 61)
    m.repeats, m.deep = True, 0.5
    north_skins(m, 8.0, True)
    m.skin("walk", 8, 4.4, lambda s: turf(s, (2.0, 0.75)), 0.8, True)
    m.skin("back", 8, 8.2, lambda s: (rubble_wall(s, 0.5), damp(s, 0, 4, 0.5), s.put(np.clip(1 - s.y / (0.5 + 0.2 * s.noise(0.5)), 0, 1), TURF, 0.9), foot(s, 6.6, 1.0)), 0.55, True)
    front, inner = 2.6, -3.0
    line = [(-4, front), (-1.1, front), (-0.55, front), (0.55, front), (1.1, front), (4, front)]
    for l, pts, notch in (("01", line, [0, 0, 1, 0, 0]), ("2", [line[0], line[2], line[3], line[5]], [0, 1, 0]), ("3", [line[0], line[-1]], [0])):
        breastwork(m, pts, notch, BANK, 6.95, ("turf", "turf", "inner"), l)
    quad(m, [(-4, DEEP, front + 1.75), (4, DEEP, front + 1.75), (4, 5.72, front + 0.12), (-4, 5.72, front + 0.12)], "scarp")
    m.box(-4, 4, 5.42, 5.74, front, front + 0.30, "inner", l="01", without="blrk")
    m.flat(-4, 4, inner + 0.4, front - 2.0, FLOOR, "walk")
    quad(m, [(-4, FLOOR, inner + 0.4), (4, FLOOR, inner + 0.4), (4, FLOOR - 0.35, inner), (-4, FLOOR - 0.35, inner)][::-1], "turf", "012")
    quad(m, [(4, DEEP, inner - 0.3), (-4, DEEP, inner - 0.3), (-4, FLOOR - 0.35, inner), (4, FLOOR - 0.35, inner)], "back", "012")
    quad(m, [(4, DEEP, inner - 0.3), (-4, DEEP, inner - 0.3), (-4, FLOOR, inner + 0.4), (4, FLOOR, inner + 0.4)], "back", "3")
    for s in (-1, 1):                                                       # both ends are closed, in case a piece stands alone
        q = [(s * 4, DEEP, front + 1.75), (s * 4, DEEP, inner - 0.3), (s * 4, FLOOR, inner + 0.3), (s * 4, FLOOR, front - 0.1)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "back", "012")
        q = [(s * 4, FLOOR - 0.6, front), (s * 4, FLOOR - 0.6, front - 2.05), (s * 4, 7.6, front - 1.9), (s * 4, 7.35, front - 0.7)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "back", "012")
    return m


def north_bastion():
    m = Model("north-bastion", 512, 62)
    m.deep = 0.5
    north_skins(m, 12.5)
    gun_skins(m)
    m.skin("walk", 17, 18.5, lambda s: (turf(s), s.put(s.spot(8.3, 8.5, 5.2, 0.7), (150, 140, 114), 0.75), s.put(np.clip(1.3 - np.abs(s.y - 15.5 + 0.3 * s.noise(3)) / 1.1, 0, 1), (146, 134, 108), 0.7)), 0.7)
    m.skin("lime", 3.6, 2.4, lambda s: (lime(s, 0.1), [slit(s, x, 0.7, 0.8) for x in (0.6, 1.8, 3.0)], corbels(s, 2.0, 0.4, 0.4)), 0.7)
    m.skin("copper", 3.6, 1.6, copper, 0.6)
    order = [BASTION[0], *BASTION[:0:-1]]                                      # from left to right, as somebody sees it who stands in front
    base = grow(order, 1.7)
    walls(m, base, grow(order, 0.12), DEEP, 5.72, "scarp")
    walls(m, grow(order, 0.32), grow(order, 0.32), 5.42, 5.74, "inner", "01")
    walls(m, grow(order, 0.32), grow(order, -0.05), 5.74, 5.75, "inner", "0")
    edge = lambda a, b, t: tuple(np.array(a, float) + (np.array(b, float) - a) * t)
    a, b, c, d, e = (-8, -1.5), (-8, 3), (0, 12), (8, 3), (8, -1.5)
    line = [a, b, edge(b, c, 0.42), edge(b, c, 0.54), c, edge(c, d, 0.46), edge(c, d, 0.58), d, e]
    breastwork(m, line, [0, 0, 1, 0, 0, 1, 0, 0], BANK, 6.95, ("turf", "turf", "inner"), "012")
    breastwork(m, [a, b, c, d, e], [0] * 4, BANK, 6.95, ("turf", "turf", "inner"), "3")
    for s in (-1, 1):                                                       # the ends of the parapet
        q = [(s * 8.05, 5.7, -1.5), (s * 5.95, FLOOR, -1.5), (s * 6.1, 7.6, -1.5), (s * 7.3, 7.35, -1.5)]
        quad(m, q[::-1] if s < 0 else [q[1], q[0], q[3], q[2]][::-1], "inner", "012")
    walls(m, [(8, -1.5), (8, -6), (-8, -6), (-8, -1.5)], [(7.9, -1.5), (7.9, -5.9), (-7.9, -5.9), (-7.9, -1.5)], 5.72, FLOOR, "turf", "0123", closed=False)
    level(m, [(-7.9, -5.9), (-7.9, 3.0), (0, 11.9), (7.9, 3.0), (7.9, -5.9)][::1], FLOOR, "walk")
    for x in (-1, 1):                                                       # guns in the gaps
        gun(m, x * 3.0, FLOOR, 6.0, x * 0.844, "01")
    with m.at(0, 0, 11.7):                                                  # the box of the sentry at the point
        for l, n in (("0", 10), ("1", 7), ("2", 5), ("3", 4)):
            around(m, [(0.35, 4.6), (1.05, 5.9), (1.05, 8.9)][0 if l in "01" else 1:], n, "lime", l)
            around(m, [(1.3, 8.8), (0.12, 10.5)], n, "copper", l)
        m.bar((0, 10.4, 0), (0, 11.2, 0), 0.12, "iron", "01", 3)
    return m


def door(s, x, y, w, h, colour):
    s.put(s.area(x - w / 2 - 0.3, y - 0.3, x + w / 2 + 0.3, 99), (176, 174, 164), 0.8)
    s.window(x, y, w, h, "door", colour)


def north_gate():
    """20 m wide; the way is clear between x = -5 and 5 up to y = 5.1, and up to 6.1 in the middle."""
    m = Model("north-gate", 1024, 63)
    m.deep = 0.5
    north_skins(m, 10.0)
    zf, zb, top = 3.4, -4.6, 7.2
    def face(s):
        rubble_wall(s)
        s.put(s.area(-1, -1, 99, 0.35), (178, 176, 166), 0.85)
        s.times(1 - 0.4 * s.area(-1, 0.35, 99, 0.6, 0.12))
        wedge_stones(s, 5.0, 5.1, 1.0, top, (184, 182, 172), 0.6)
        damp(s, 0.3, 2, 0.4)
    m.skin("face", 10, 2.4, face, 1.1)
    m.skin("arch", 11, 8, lambda s: (rubble_wall(s, 0.5), s.put(np.clip(s.rough(1.5, 4), 0, 1), (58, 58, 56), 0.7)), 0.4)
    m.skin("jamb", 8.6, 8.8, lambda s: (rubble_wall(s, 0.6), damp(s, 0, 4, 0.5), foot(s, 7.2, 1.0)), 0.5)
    m.skin("roof", 14.4, 6.6, lambda s: slates(s, new=3, north=0.15), 1.0)
    glass = (208, 206, 194)
    def storey(windows, w):
        def paint(s):
            planks(FALU)(s)
            for x in windows:
                s.window(x, 0.75, 0.95, 1.25, "glass", glass, glass)
            for x in (0.12, s.w - 0.12):
                s.put(s.area(x - 0.14, -1, x + 0.14, 99), glass, 0.95)
            s.put(s.area(-1, -1, 99, 0.22), glass, 0.95)
            s.put(np.clip((s.y - s.h + 0.5) * 2, 0, 1) * np.ones_like(s.up), (74, 50, 42), 0.5)
        return paint
    m.skin("long", 12.4, 3.4, storey((1.6, 3.9, 6.2, 8.5, 10.8), 12.4), 1.0)
    m.skin("short", 6.0, 3.4, storey((1.5, 4.5), 6.0), 0.9)
    m.skin("lantern", 6.4, 1.7, lambda s: (s.fill(CHALK, 0.05, 0.5), [s.window(x, 0.35, 0.8, 1.0, "glass", glass) for x in (0.8, 2.4, 4.0, 5.6)]), 0.8)
    m.skin("copper", 6.4, 2.6, copper, 0.6)
    m.skin("iron", 0.5, 0.5, one((70, 70, 70)), 0.3)
    m.skin("walk", 10, 4.4, lambda s: turf(s, (2.2, 0.7)), 0.6)
    m.skin("stone", 1.6, 0.8, one((170, 168, 158), 0.08, 0.4), 0.5)
    for l, n in (("0", 12), ("1", 8), ("2", 5), ("3", 3)):
        vault(m, 5.0, 5.1, 1.0, zf, zb, top, ("face", "face", "arch"), l, n)
    for s in (-1, 1):                                                       # the two blocks beside the way
        x0, x1 = (5, 10) if s > 0 else (-10, -5)
        up = BOX(x0, x1, zb, zf)
        low = [(x0, zf + 1.3), (x1, zf + 1.3), (x1, zb - 0.2), (x0, zb - 0.2)]
        for n, panel in ((0, "scarp"), (2, "scarp"), (3 if s > 0 else 1, "jamb"), (1 if s > 0 else 3, "jamb")):
            k = (n + 1) % 4
            quad(m, [(low[n][0], DEEP, low[n][1]), (low[k][0], DEEP, low[k][1]), (up[k][0], FLOOR, up[k][1]), (up[n][0], FLOOR, up[n][1])], panel, "0123", 0 if s > 0 else 4)
        level(m, BOX(x0, x1, zb, zf), FLOOR, "walk")
        line = [(x0, zf), (s * 7.2, zf), (s * 8.0, zf), (x1, zf)] if s > 0 else [(x0, zf), (-8.0, zf), (-7.2, zf), (x1, zf)]
        breastwork(m, line, [0, 1, 0], BANK, 6.95, ("turf", "turf", "inner"), "012")
        breastwork(m, [line[0], line[-1]], [0], BANK, 6.95, ("turf", "turf", "inner"), "3")
        q = [(s * 10, 5.7, zf + 0.1), (s * 10, FLOOR - 0.1, zf - 2.05), (s * 10, 7.6, zf - 1.9), (s * 10, 7.35, zf - 0.7)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "inner", "012")
        with m.at(s * 5.6, 0, zf + 0.05):                                    # a pillar of cut stone on each side
            m.box(-0.55, 0.55, DEEP, 7.4, -0.3, 0.75, "jamb", "stone", "01", without="bk")
            m.box(-0.7, 0.7, 7.4, 7.7, -0.4, 0.95, "stone", l="01", without="bk")
    house = BOX(-6.2, 6.2, -3.3, 2.6)
    walls(m, house, house, top - 0.8, 10.4, "long", "0123", without=(1, 3))
    for s in (-1, 1):
        q = [(s * 6.2, top - 0.6, s * 2.95 - 0.35), (s * 6.2, top - 0.6, -s * 2.95 - 0.35), (s * 6.2, 10.4, -s * 2.95 - 0.35), (s * 6.2, 10.4, s * 2.95 - 0.35)]
        quad(m, q, "short")
    level(m, BOX(-6.4, 6.4, zb, zf), top, "stone", "0123")
    with m.at(0, 0, -0.35):
        roof4(m, 6.9, 3.65, 10.2, 5.0, "roof", "0123", ridge=2.6)
        ridges(m, 6.9, 3.65, 10.2, 5.0, "stone", "01", ridge=2.6, thick=0.22)
        m.box(-0.8, 0.8, 14.6, 16.5, -0.8, 0.8, "stone", l="3", without="b")
        walls(m, BOX(-0.8, 0.8, -0.8, 0.8), BOX(-0.8, 0.8, -0.8, 0.8), 14.6, 16.3, "lantern", "012")
        roof4(m, 1.2, 1.2, 16.2, 1.0, "copper", "012", neck=0.25)
        with m.at(0, 0, 0):
            roof4(m, 0.32, 0.32, 17.1, 1.5, "copper", "012")
        m.bar((0, 18.3, 0), (0, 19.6, 0), 0.1, "iron", "01", 3)
        for x in (-3.4, 3.4):
            with m.at(x, 0, 0):
                chimney_plain(m, 0, 12.6, 15.2, 0.6, "jamb", "stone")
    return m


def chimney_plain(m, x, y0, y1, z, side, top, l="012", w=0.9):
    m.box(x - w / 2, x + w / 2, y0, y1, z - w / 2, z + w / 2, side, l=l, without="bt")
    m.box(x - w / 2 - 0.1, x + w / 2 + 0.1, y1, y1 + 0.2, z - w / 2 - 0.1, z + w / 2 + 0.1, top, l=l, without="b")


def north_breach():
    return breach("north-breach", 64, (lambda s: (rubble_wall(s), damp(s, 0, 5, 0.5)), lambda s: turf(s), lambda s: (rubble_wall(s, 0.5), s.put(np.clip(s.rough(1.6, 5) * 0.9 + 0.1, 0, 1), (128, 118, 92), 0.8), s.put(np.clip(s.rough(1.1, 4) - 0.2, 0, 1), TURF, 0.8))),
                  lambda s: rubble_wall(s, 0.8), (-3.0, 2.6), (2.6, 4.7, 6.7), 1.7)


def north_citadel():
    """A white round tower with a green roof in a ring of stone; soldiers hold the ring."""
    m = Model("north-citadel", 1024, 65)
    m.deep = 0.48
    north_skins(m, 14.8)
    gun_skins(m)
    glass = (120, 128, 128)
    around_ = 2 * PI * 8.8
    def tower_paint(s):
        lime(s)
        for k, y in enumerate((1.6, 5.2, 8.6)):
            for x in np.arange(1.15, s.w, 4.6):
                s.window(x, y, 0.95, 1.5 if k < 2 else 1.1, "glass", (92, 100, 96), (150, 148, 138))
        s.put(s.area(-1, 10.6, 99, 10.9), (156, 154, 144), 0.8)
        corbels(s, 0.1, 0.77, 0.6)
    m.skin("tower", around_ / 4, 12.0, tower_paint, 0.95, True)
    m.skin("copper", 14.8, 10.5, copper, 0.75, True)
    m.skin("lantern", 9.0, 2.6, lambda s: (s.fill(CHALK, 0.05, 0.5), [s.window(x, 0.5, 0.75, 1.5, "glass", glass) for x in np.arange(0.56, 9, 1.125)]), 0.7, True)
    m.skin("walk", 28.4, 28.4, lambda s: (flags(s, 0.9, (134, 134, 128)), s.put(np.clip(s.rough(2.5, 5) - 0.3, 0, 1), TURF, 0.7)), 0.42)
    m.skin("dormer", 1.8, 2.0, lambda s: (s.fill(CHALK, 0.05, 0.5), s.window(0.9, 0.7, 0.9, 1.05, "glass", glass)), 0.6)
    m.skin("stone", 1.6, 0.8, one((160, 158, 148), 0.08, 0.4), 0.4)
    m.skin("steps", 4, 8, lambda s: (rubble_wall(s, 0.5), s.times(1 - 0.35 * (s.y / 0.42 % 1 > 0.7))), 0.5)
    m.skin("door", 2.6, 3.6, lambda s: (lime(s), door(s, 1.3, 0.5, 1.7, 3.1, (88, 62, 48))), 0.8)
    R = 13.9
    for l, n in (("0", 24), ("1", 16), ("2", 12), ("3", 8)):
        ring, low = ngon(n, R), ngon(n, R + 1.5)
        walls(m, low, ring, DEEP, 5.74, "scarp", l)
        breastwork(m, [*ring], [k % 4 == 1 for k in range(n)] if l != "3" else [0] * n, [(0, 5.7), (0.3, 7.35), (1.3, 7.45), (1.35, FLOOR)], 6.95, ("scarp", "inner", "inner"), l, True)
        disc_floor(m, R - 0.9, FLOOR, n, "walk", l)
    for l, n in (("0", 32), ("1", 24), ("2", 12), ("3", 8)):
        around(m, [(9.0, FLOOR - 0.2), (8.45, 17.2), (8.9, 17.6), (8.9, 18.2)] if l in "01" else [(8.9, FLOOR), (8.6, 18.2)], n, "tower", l, 4)
        around(m, [(9.5, 18.0), (5.4, 22.3), (1.9, 27.0)] if l != "3" else [(9.5, 18.0), (1.9, 27.0)], n, "copper", l, 4)
        around(m, [(1.75, 26.4), (1.75, 29.2)], max(6, n // 2 - n // 2 % 2), "lantern", l)
        around(m, [(2.2, 29.0), (1.2, 30.3), (0.1, 32.6)] if l in "01" else [(2.2, 29.0), (0.1, 32.6)], max(6, n // 2 - n // 2 % 2), "copper", l)
    m.bar((0, 32.4, 0), (0, 35.6, 0), 0.16, "iron", "012", 3, 0.08)
    m.skin("flag", 3.0, 1.0, lambda s: (s.fill((196, 150, 62), 0.08, 0.5), s.put(s.area(-1, -1, 0.7, 9), (70, 78, 84), 0.9)), 0.5)
    flag(m, 0, 35.4, 0, 2.8, 0.9, "flag", "01", 0.5), flag(m, 0, 35.4, 0, 2.8, 0.9, "flag", "2", 0.5, 1)
    for k in range(8):                                                      # windows in the roof
        with m.at(turn=k * PI / 4 + PI / 8):
            y, z, w = 19.4, 7.75, 0.85
            m.face([(-w, y, z), (w, y, z), (w, y + 1.4, z), (-w, y + 1.4, z)], "dormer", [(0.05, 1.9), (1.75, 1.9), (1.75, 0.5), (0.05, 0.5)], "01")
            m.face([(-w, y + 1.4, z), (w, y + 1.4, z), (0, y + 2.0, z)], "dormer", [(0.05, 0.5), (1.75, 0.5), (0.9, 0)], "01")
            for s in (-1, 1):
                q = [(s * (w + 0.15), y + 1.3, z + 0.2), (s * (w + 0.15), y + 1.3, z - 1.8), (0, y + 2.05, z - 2.6), (0, y + 2.05, z + 0.2)]
                quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "copper", "01")
                q = [(s * w, y, z), (s * w, y + 1.35, z - 1.5), (s * w, y + 1.35, z)]
                m.face(q if s > 0 else [q[0], q[2], q[1]], "dormer", [(0, 0.4), (0.1, 0), (0, 0)] if s > 0 else [(0, 0.4), (0, 0), (0.1, 0)], "01")
    for a in (0.7, 1.75, 2.9, 3.95, 5.2):
        gun(m, np.sin(a) * 11.6, FLOOR, np.cos(a) * 11.6, a, "01")
    with m.at(0, FLOOR, 8.6):                                               # the porch
        m.box(-1.3, 1.3, 0, 3.5, 0, 0.55, "door", "stone", "01", without="bk")
        m.box(-1.6, 1.6, 3.5, 3.8, 0, 1.0, "stone", l="01", without="bk")
    m.box(-2.0, 2.0, DEEP, FLOOR + 0.02, 12.8, 15.4, "scarp", "stone", "0123", without="bk")
    quad(m, [(-2.0, -0.2, 21.5), (2.0, -0.2, 21.5), (2.0, FLOOR, 15.4), (-2.0, FLOOR, 15.4)], "steps", "0123")
    for s in (-1, 1):
        q = [(s * 2.0, DEEP, 21.8), (s * 2.0, DEEP, 15.4), (s * 2.0, FLOOR, 15.4)]
        m.face(q if s > 0 else [q[1], q[0], q[2]], "scarp", [(0, 7.6), (6.4, 7.6), (6.4, 0)] if s > 0 else [(0, 7.6), (6.4, 7.6), (0, 0)], "0123")
    return m


def north_watch():
    m = Model("north-watch", 512, 66)
    m.deep = 0.5
    def body(s):
        lime(s, 0.12)
        for x, y in ((1.7, 1.6), (4.3, 4.6), (7.0, 1.6), (9.6, 4.6), (12.3, 1.6)):
            s.window(x, y, 0.7, 1.1, "glass", (120, 128, 128), (150, 148, 138))
        door(s, 13.6 - 6.6, 8.0, 1.5, 2.5, (96, 60, 46))
        foot(s, 10.6, 1.2)
    m.skin("body", 27.2, 12.2, body, 0.8, True)
    glass = (208, 206, 194)
    m.skin("room", 3.95, 3.2, lambda s: (planks(FALU)(s), s.window(1.97, 0.7, 1.7, 1.3, "glass", glass, glass), s.put(s.area(-1, -1, 99, 0.2), glass, 0.95), s.put(s.area(-1, 0, 0.14, 99) + s.area(3.8, 0, 99, 99), glass, 0.95)), 1.0)
    m.skin("roof", 4.6, 6.6, lambda s: slates(s, new=2, north=0.2), 0.9)
    m.skin("stone", 1.6, 0.8, one((150, 148, 140), 0.08, 0.4), 0.4)
    m.skin("iron", 0.5, 0.5, one((70, 70, 70)), 0.3)
    for l, n in (("0", 20), ("1", 14), ("2", 8), ("3", 6)):
        around(m, [(4.7, DEEP), (4.1, 3.0), (3.9, 10.6)] if l in "01" else [(4.6, DEEP), (3.9, 10.6)], n, "body", l)
    room = ngon(8, 4.7, PI / 8)
    walls(m, ngon(8, 3.85, PI / 8), room, 9.7, 10.6, "stone", "012")
    walls(m, room, room, 10.6, 13.8, "room", "0123")
    eave = ngon(8, 5.4, PI / 8)
    walls(m, eave, ngon(8, 0.35, PI / 8), 13.5, 19.4, "roof", "0123")
    m.bar((0, 19.0, 0), (0, 21.4, 0), 0.16, "iron", "012", 3, 0.06)
    m.box(-0.35, 0.35, 19.2, 19.7, -0.35, 0.35, "iron", l="01")
    with m.at(0, 0, 4.0):
        m.box(-1.0, 1.0, DEEP, 0.25, 0, 0.9, "stone", l="01", without="bk")
    return m


def north_barracks():
    """Planks painted red or ochre under a steep roof, and next to it a vaulted room with turf on top, where soldiers stand."""
    m = Model("north-barracks", 512, 67)
    m.deep = 0.48
    glass = (210, 208, 196)
    eave, ridge = 4.9, 10.6
    def long(colour, openings):
        def paint(s):
            planks(colour)(s)
            for x, kind in openings:
                s.window(x, 1.5 if kind != "door" else 1.35, 1.0 if kind != "door" else 1.3, 1.5 if kind != "door" else 2.5, kind, glass if kind != "door" else (74, 84, 80), glass)
            for x in (0.13, s.w - 0.13):
                s.put(s.area(x - 0.15, -1, x + 0.15, 4.4), glass, 0.95)
            s.put(s.area(-1, 4.0, 99, 99), (128, 128, 124), 0.95)
            s.times(1 - 0.25 * (s.y > 4.0) * (np.abs(s.x / 0.9 % 1 - 0.5) > 0.46))
        return paint
    m.skin("front", 12, 6.4, long(FALU, [(1.4, "glass"), (3.6, "glass"), (6.0, "door"), (8.4, "glass"), (10.6, "glass")]), 1.0)
    m.skin("back", 12, 6.4, long(FALU, [(2, "glass"), (6, "glass"), (10, "glass")]), 0.6)
    m.skin("gable", 7.6, 12.2, lambda s: (planks(OCHRE_N)(s), [s.window(x, y, 0.95, 1.3, "glass", glass, glass) for x, y in ((3.8, 3.3), (2.1, 6.9), (5.5, 6.9))], s.put(s.area(-1, 9.7, 99, 99), (128, 128, 124), 0.95)), 0.7)
    m.skin("roof", 13, 7.6, lambda s: slates(s, new=4, north=0.35), 0.95)
    m.skin("turf", 6.2, 8.4, lambda s: (turf(s), s.put(s.spot(3, 4.2, 2.2, 0.8), (146, 134, 108), 0.7)), 0.8)
    m.skin("stone", 8.2, 8.0, lambda s: (rubble_wall(s, 0.5), damp(s, 0, 4, 0.4), foot(s, 6.5, 1.0)), 0.7)
    m.skin("doors", 6.0, 8.0, lambda s: (rubble_wall(s, 0.5), door(s, 3.0, 3.4, 2.0, 3.1, (84, 92, 84)), foot(s, 6.5, 0.8)), 0.8)
    m.skin("cap", 1.6, 0.8, one((160, 158, 148), 0.08, 0.4), 0.4)
    m.skin("wood", 1.2, 1.2, boards((150, 140, 124), 0.2), 0.4)
    m.wall(-9, 3, DEEP, eave, 3.8, "front")
    span(m, (3, -3.8), (-9, -3.8), DEEP, eave, "back")
    saddle(m, -9, 3, 3.8, eave, ridge, "roof", "gable", over=0.45, floor=DEEP)
    m.bar((-9.4, ridge + 0.04, 0), (3.4, ridge + 0.04, 0), 0.24, "cap", "01", 4)
    for x in (-6, 0.2):
        chimney_plain(m, x, 9.2, 12.0, 0, "stone", "cap", "012", 1.0)
    for x in (-7.0, -3.0, 1.0):                                             # small dormers
        with m.at(x, 0, 0):
            y, z = 6.6, 2.75
            m.face([(-0.6, y, z), (0.6, y, z), (0.6, y + 1.0, z), (0, y + 1.6, z)], "gable", [(3.3, 4.7), (4.3, 4.7), (4.3, 3.5), (3.8, 3.1)], "01")
            m.face([(-0.6, y, z), (0, y + 1.6, z), (-0.6, y + 1.0, z)], "gable", [(3.3, 4.7), (3.8, 3.1), (3.3, 3.5)], "01")
            for s in (-1, 1):
                q = [(s * 0.8, y + 0.85, z + 0.2), (s * 0.8, y + 0.85, z - 0.9), (0, y + 1.68, z - 1.5), (0, y + 1.68, z + 0.2)]
                quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "roof", "01", 1, 0.5)
    up, low = BOX(3, 9, -4, 4), BOX(3, 9.4, -4.4, 4.4)
    for n, panel in ((0, "doors"), (1, "stone"), (2, "doors")):
        k = n + 1
        quad(m, [(low[n][0], DEEP, low[n][1]), (low[k][0], DEEP, low[k][1]), (up[k][0], FLOOR, up[k][1]), (up[n][0], FLOOR, up[n][1])], panel)
    level(m, BOX(3, 9, -4, 4), FLOOR, "turf")
    for a, b in (((3.2, 3.8), (8.8, 3.8)), ((8.8, 3.8), (8.8, -3.8)), ((8.8, -3.8), (3.2, -3.8))):
        for y in (0.55, 1.05):
            m.bar((a[0], FLOOR + y, a[1]), (b[0], FLOOR + y, b[1]), 0.12, "wood", "01", 2 if y < 1 else 3)
        for t in np.linspace(0, 1, 4)[:-1]:
            p = np.array(a) + (np.array(b) - a) * t
            m.bar((p[0], FLOOR, p[1]), (p[0], FLOOR + 1.15, p[1]), 0.16, "wood", "01", 3)
    m.box(-4.0, -2.0, DEEP, 0.2, 3.8, 4.8, "cap", l="01", without="bk")
    return m


# ---------------------------------------------------------------- the great river

def eaves(m, hx, hz, y, rise, l="012", under="beam", **more):
    """A tiled roof with hollow sides and corners that rise, its ridges, and the dark underside of its eaves."""
    fine = dict(lift=0.5, sag=0.55)
    flat = {k: v for k, v in more.items()}
    for level_, steps, parts in (("0", 4, 6), ("1", 3, 4), ("2", 2, 2)):
        if level_ in l:
            roof4(m, hx, hz, y, rise, "tiles", level_, steps=steps, parts=parts, **fine, **flat)
            if level_ in "01":
                ridges(m, hx, hz, y, rise, "ridge", level_, **fine, **flat)
    roof4(m, hx, hz, y, rise, "tiles", "3", **flat)
    m.face([(-hx, y - 0.05, -hz), (hx, y - 0.05, -hz), (hx, y - 0.05, hz), (-hx, y - 0.05, hz)], under, m.all_of(under), "012")


def delta_skins(m, wide=8.0, high=8.0, wrap=False, base=5.0, roof=(12, 7)):
    def wall(s):
        bricks(s, base)
        s.put(s.area(-1, 0.9, 999, 1.12), (176, 164, 140), 0.8)
        s.times(1 - 0.3 * s.area(-1, 1.12, 999, 1.4, 0.1))
    m.skin("brick", wide, high, wall, 1.0, wrap)
    m.skin("cap", 4, 2.2, brick_cap, 0.6, wrap)
    if roof:
        m.skin("tiles", *roof, tiles, 0.95)
        m.skin("ridge", 0.9, 3.0, lambda s: (s.fill(GLAZE, 0.10, 0.4), s.put(np.clip(s.rough(0.5, 4) - 0.1, 0, 1), (150, 146, 122), 0.6)), 0.4)
        m.skin("beam", 3, 3, lambda s: (boards((74, 48, 38), 0.4)(s), s.times(0.8)), 0.3)


def merlons(m, a, b, l, count, y0=6.3, sill=7.15, top=8.0, thick=0.6, plain=False):
    """Battlements of brick from a to b (x, z), looked at from left to right. They begin and end with half a gap. From far away there are fewer."""
    if "2" in l and count > 1 and not plain and not m.repeats:
        merlons(m, a, b, "2", (count + 1) // 2, y0, sill, top, thick, True) if count == 2 else merlons_far(m, a, b, (count + 1) // 2, y0, sill, top, thick)
        l = l.replace("2", "")
    a, b = np.array(a, float), np.array(b, float)
    way = (b - a) / np.hypot(*(b - a))
    back = np.array([way[1], -way[0]]) * thick
    t = [0.0] + [x for n in range(count) for x in ((n + 0.2) / count, (n + 0.8) / count)] + [1.0]
    solid = [0] + [1, 0] * count
    if plain:
        t, solid, sill = [0.0, 1.0], [0], (sill + top) / 2
    crenels(m, [a + (b - a) * x for x in t], [a + (b - a) * x + back for x in t], solid, y0, FLOOR if y0 < 7 else y0 + 0.2, sill, top, "brick", "cap", l, slope=0.08)


def merlons_far(m, a, b, count, y0, sill, top, thick):
    m.repeats = True
    merlons(m, a, b, "2", count, y0, sill, top, thick)
    m.repeats = False


def delta_wall():
    m = Model("delta-wall", 512, 71)
    m.repeats, m.deep = True, 0.5
    delta_skins(m, 8.0, 9.5, True, 6.4, None)
    m.skin("back", 8, 8.2, lambda s: (bricks(s, None, 0.8), s.put(np.clip(s.rough(1.6, 5) - 0.3, 0, 1), (74, 82, 50), 0.7)), 0.55, True)
    m.skin("walk", 8, 4.2, lambda s: (flags(s, 0.7, (152, 132, 112)), s.put(np.clip(s.rough(1.3, 5) - 0.3, 0, 1), (98, 100, 66), 0.6)), 0.8, True)
    f, b = 2.1, -2.4
    merlons(m, (-4, f), (4, f), "012", 5), merlons(m, (-4, f), (4, f), "3", 5, plain=True)
    m.face([(-4, 1.6, f + 0.42), (4, 1.6, f + 0.42), (4, 6.3, f), (-4, 6.3, f)], "brick", [(0, 6.4), (8, 6.4), (8, 1.7), (0, 1.7)], "012")
    m.face([(-4, DEEP, f + 0.85), (4, DEEP, f + 0.85), (4, 1.6, f + 0.42), (-4, 1.6, f + 0.42)], "brick", [(0, 9.5), (8, 9.5), (8, 6.4), (0, 6.4)], "012")
    m.face([(-4, DEEP, f + 0.85), (4, DEEP, f + 0.85), (4, 6.3, f), (-4, 6.3, f)], "brick", [(0, 9.5), (8, 9.5), (8, 1.7), (0, 1.7)], "3")
    m.box(-4, 4, 5.95, 6.2, f, f + 0.22, "cap", l="01", without="blrk")
    m.box(-4, 4, 1.5, 1.72, f + 0.2, f + 0.62, "cap", l="01", without="blrk")
    m.flat(-4, 4, b, f - 0.6, FLOOR, "walk")
    quad(m, [(4, DEEP, b - 0.3), (-4, DEEP, b - 0.3), (-4, FLOOR + 0.25, b), (4, FLOOR + 0.25, b)], "back")
    m.box(-4, 4, FLOOR, FLOOR + 0.25, b, b + 0.4, "cap", l="012", without="blrf")
    quad(m, [(-4, FLOOR, b + 0.4), (4, FLOOR, b + 0.4), (4, FLOOR + 0.25, b + 0.4), (-4, FLOOR + 0.25, b + 0.4)], "cap", "012", 0, 0.7)
    for x in (-2, 2):                                                       # spouts for the rain
        m.box(x - 0.12, x + 0.12, 5.6, 5.8, f, f + 0.75, "cap", l="0", without="kb")
    for s in (-1, 1):
        q = [(s * 4, DEEP, f + 0.85), (s * 4, DEEP, b - 0.3), (s * 4, FLOOR, b), (s * 4, FLOOR, f)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "back", "012")
    return m


def pavilion(m, w, d, y, high, panel="room", posts=(), l="0123"):
    """A storey with windows, and posts around it."""
    walls(m, BOX(-w, w, -d, d), BOX(-w, w, -d, d), y, y + high, panel, l)
    for x, z in posts:
        m.bar((x, y, z), (x, y + high, z), 0.34, "post", "01", 5), m.bar((x, y, z), (x, y + high, z), 0.36, "post", "2", 3)


def room_skin(m, w, h, bays, name="room", wall=(178, 152, 118)):
    def paint(s):
        s.fill(wall, 0.05, 1)
        s.streaks(0, 99, 0, 1.5, 0.3)
        step_ = s.w / bays
        for n in range(bays):
            lattice(s, (n + 0.5) * step_, 0.55, step_ * 0.66, s.h - 1.5, (104, 48, 36))
        for n in range(bays + 1):
            s.put(s.area(n * step_ - 0.14, -1, n * step_ + 0.14, 99), (124, 54, 40), 0.95)
        for y in (0.22, s.h - 0.7):
            s.put(s.area(-1, y - 0.12, 99, y + 0.12), (124, 54, 40), 0.95)
        s.put(s.area(-1, s.h - 0.5, 99, 99), (150, 138, 116), 0.9)
    m.skin(name, w, h, paint, 0.9)


def delta_tower():
    m = Model("delta-tower", 512, 72)
    m.deep = 0.48
    delta_skins(m, 11.6, 9.5, base=6.2, roof=(9.6, 4.6))
    m.skin("walk", 11, 11, lambda s: (flags(s, 0.8, (152, 134, 114)), s.put(np.clip(s.rough(1.3, 5) - 0.3, 0, 1), (98, 100, 66), 0.6)), 0.6)
    room_skin(m, 5.0, 3.0, 3)
    room_skin(m, 3.2, 2.0, 2, "small")
    m.skin("post", 1.0, 3.2, one((132, 58, 42), 0.08, 0.5), 0.4)
    h = 5.5
    square, base, mid = BOX(-h, h, -h, h), BOX(-h - 0.7, h + 0.7, -h - 0.7, h + 0.7), BOX(-h - 0.32, h + 0.32, -h - 0.32, h + 0.32)
    walls(m, mid, square, 1.6, 6.3, "brick", "012", v=1.5), walls(m, base, mid, DEEP, 1.6, "brick", "012", low=True)
    walls(m, base, square, DEEP, 6.3, "brick", "3", low=True)
    walls(m, BOX(-h - 0.55, h + 0.55, -h - 0.55, h + 0.55), BOX(-h - 0.4, h + 0.4, -h - 0.4, h + 0.4), 1.45, 1.75, "cap", "01")
    walls(m, BOX(-h - 0.24, h + 0.24, -h - 0.24, h + 0.24), BOX(-h - 0.24, h + 0.24, -h - 0.24, h + 0.24), 5.95, 6.25, "cap", "01")
    level(m, square, FLOOR, "walk")
    for k in range(4):                                                      # in front all along; where walls may join, only near the corners
        with m.at(turn=k * PI / 2):
            if k == 0:
                merlons(m, (-h, h), (h, h), "012", 7), merlons(m, (-h, h), (h, h), "3", 1, plain=True)
            else:
                for a, b in ((-h, -2.6), (2.6, h)):
                    merlons(m, (a, h), (b, h), "012", 2), merlons(m, (a, h), (b, h), "3", 1, plain=True)
                quad(m, [(-2.6, 6.3, h), (2.6, 6.3, h), (2.6, FLOOR, h), (-2.6, FLOOR, h)], "cap", "012", 0, 1)
    posts = [(a * 3.1, b * 3.1) for a in (-1, 1) for b in (-1, 1)]
    pavilion(m, 2.4, 2.4, FLOOR, 3.0, "room", posts)
    eaves(m, 4.5, 4.5, 9.4, 1.5, neck=1.6)
    pavilion(m, 1.6, 1.6, 10.6, 1.9, "small")
    eaves(m, 3.3, 3.3, 12.3, 2.7)
    m.bar((0, 14.7, 0), (0, 15.9, 0), 0.34, "ridge", "012", 4, 0.06)
    return m


def delta_gate():
    """22 m wide; the way is clear between x = -5 and 5 up to y = 5.1, and up to 6.7 in the middle. Above it a hall with two roofs."""
    m = Model("delta-gate", 1024, 73)
    m.deep = 0.48
    top, d = 8.3, 5.6
    delta_skins(m, 12.4, 11.0, base=8.0, roof=(19.5, 6.4))
    def face(s):
        bricks(s)
        wedge_stones(s, 5.0, 5.05, 1.65, top, (190, 178, 152), 0.75)
        s.put(s.area(3.4, 0.15, 6.6, 0.75), (176, 164, 140), 0.9)
        s.put(s.area(3.6, 0.28, 6.4, 0.62), (108, 60, 46), 0.9)               # a plate, long since without writing
    m.skin("face", 10, 3.6, face, 1.0)
    m.skin("arch", 11, 12, lambda s: (bricks(s, None, 0.8), s.times(0.8)), 0.35)
    m.skin("walk", 22, 11.4, lambda s: (flags(s, 0.8, (152, 134, 114)), s.put(np.clip(s.rough(1.3, 5) - 0.3, 0, 1), (98, 100, 66), 0.6)), 0.45)
    room_skin(m, 15.0, 3.4, 7)
    room_skin(m, 7.4, 3.4, 3, "side")
    room_skin(m, 10.4, 2.4, 5, "small")
    m.skin("post", 1.0, 3.6, one((132, 58, 42), 0.08, 0.5), 0.4)
    m.skin("banner", 0.9, 3.4, lambda s: (s.fill((176, 120, 48), 0.06, 0.5), s.put(s.area(0.15, 0.2, 0.75, 3.2) - s.area(0.22, 0.27, 0.68, 3.13), (110, 48, 36), 0.9), s.streaks(0, 9, 0, 2, 0.3)), 0.6)
    for l, n in (("0", 14), ("1", 10), ("2", 6), ("3", 4)):
        vault(m, 5.0, 5.05, 1.65, d, -d, top, ("face", "face", "arch"), l, n)
    for s in (-1, 1):
        x0, x1 = (5, 11) if s > 0 else (-11, -5)
        o = lambda e: [(x0 - (e if s < 0 else 0), d + e), (x1 + (e if s > 0 else 0), d + e), (x1 + (e if s > 0 else 0), -d - e), (x0 - (e if s < 0 else 0), -d - e)]
        walls(m, o(0.3), o(0), 1.6, top, "brick", "012", v=1.2), walls(m, o(0.75), o(0.3), DEEP, 1.6, "brick", "012", low=True)
        walls(m, o(0.75), o(0), DEEP, top, "brick", "3", low=True)
        walls(m, o(0.55), o(0.38), 1.45, 1.75, "cap", "01")
        m.face([(s * 8 - 0.45, 3.9, d + 0.42), (s * 8 + 0.45, 3.9, d + 0.42), (s * 8 + 0.45, 7.2, d + 0.3), (s * 8 - 0.45, 7.2, d + 0.3)], "banner", m.all_of("banner"), "012")
        merlons(m, (s * 11, s * d), (s * 11, -s * d), "012", 6, top - 0.2, top + 0.65, top + 1.4), merlons(m, (s * 11, s * d), (s * 11, -s * d), "3", 6, top - 0.2, top + 0.65, top + 1.4, plain=True)
    for s in (-1, 1):
        a, b = (-11 * s, s * d), (11 * s, s * d)
        merlons(m, a, b, "012", 12, top - 0.2, top + 0.65, top + 1.4), merlons(m, a, b, "3", 12, top - 0.2, top + 0.65, top + 1.4, plain=True)
        m.box(-11, 11, top - 0.55, top - 0.25, (d if s > 0 else -d - 0.25), (d + 0.25 if s > 0 else -d), "cap", l="01", without="blr" + ("k" if s > 0 else "f"))
    level(m, BOX(-10.9, 10.9, -d + 0.1, d - 0.1), top, "walk")
    posts = [(x, z) for x in (-8.3, -4.2, 0, 4.2, 8.3) for z in (-4.3, 4.3)]
    pavilion(m, 7.2, 3.3, top, 3.4, "room", posts)
    eaves(m, 9.6, 5.5, 11.6, 2.0, ridge=5.6, neck=2.1)
    pavilion(m, 5.1, 2.0, 13.4, 2.2, "small")
    eaves(m, 7.2, 4.1, 15.4, 3.3, ridge=4.0)
    for s in (-1, 1):
        m.box(s * 4.2 - 0.18, s * 4.2 + 0.18, 18.6, 19.9, -0.25, 0.25, "ridge", l="012", without="b", taper=0.1)
    return m


def delta_breach():
    return breach("delta-breach", 74, (lambda s: bricks(s, 5.0), brick_cap, lambda s: (bricks(s), s.put(np.clip(s.rough(1.5, 5) + 0.35, 0, 1), (146, 116, 90), 0.75), s.put(np.clip(s.rough(1.0, 4) - 0.35, 0, 1), (92, 98, 60), 0.7))),
                  lambda s: bricks(s, None, 0.4), (-2.4, 2.1), (2.2, 4.4, 6.8), 0.85)


def delta_citadel():
    """Two steps of brick, soldiers on the first one, two halls and between them a tall flag tower."""
    m = Model("delta-citadel", 1024, 75)
    m.deep = 0.48
    delta_skins(m, 27.5, 9.5, base=6.2, roof=(13.2, 5.6))
    m.skin("upper", 16.4, 6.6, lambda s: (bricks(s), s.put(s.area(-1, 0.1, 99, 0.4), (176, 164, 140), 0.9), s.put(s.area(-1, 5.9, 99, 99), (166, 154, 130), 0.85), [(s.put(s.area(x - 0.55, 1.6, x + 0.55, 4.6), (166, 154, 130), 0.9), s.hole(x, 1.8, 0.7, 2.6, (52, 40, 36))) for x in (3.2, 13.2)]), 0.7)
    m.skin("walk", 26, 26, lambda s: (flags(s, 1.0, (156, 138, 116)), s.put(np.clip(s.rough(2, 5) - 0.35, 0, 1), (98, 100, 66), 0.6)), 0.4)
    m.skin("steps", 6, 8.8, lambda s: (s.fill((168, 156, 134), 0.06, 0.6), s.times(1 - 0.38 * (s.y / 0.42 % 1 > 0.72))), 0.5)
    room_skin(m, 8.9, 2.8, 5)
    room_skin(m, 3.6, 2.7, 2, "top")
    m.skin("shaft", 7.9, 13.2, lambda s: (bricks(s), [s.put(s.area(-1, y - 0.12, 99, y + 0.12), (176, 164, 140), 0.85) for y in (0.5, 4.4, 8.6)], [(s.put(s.area(3.95 - 0.55, y, 3.95 + 0.55, y + 1.9), (176, 164, 140), 0.9), s.hole(3.95, y + 0.2, 0.7, 1.5, (52, 40, 36))) for y in (1.4, 5.4, 9.7)]), 0.7)
    gun_skins(m)
    m.skin("post", 1.0, 3.6, one((132, 58, 42), 0.08, 0.5), 0.3)
    m.skin("mast", 0.8, 9, one((196, 186, 164), 0.05, 0.5), 0.2)
    m.skin("flag", 6.5, 1.6, lambda s: (s.fill((188, 132, 50), 0.06, 0.5), s.put(s.area(-1, 0.55, 99, 1.05), (72, 88, 104), 0.95), s.times(1 + 0.1 * s.noise(0.3, 2))), 0.5)
    H = 13.0
    one_, base, mid = (np.roll(BOX(-H - e, H + e, -H - e, H + e), -1, 0) for e in (0, 0.8, 0.35))      # a side without stairs first: the first one gives all of them its light
    walls(m, mid, one_, 1.6, 6.3, "brick", "012", v=1.5), walls(m, base, mid, DEEP, 1.6, "brick", "012", low=True), walls(m, base, one_, DEEP, 6.3, "brick", "3", low=True)
    walls(m, BOX(-H - 0.62, H + 0.62, -H - 0.62, H + 0.62), BOX(-H - 0.45, H + 0.45, -H - 0.45, H + 0.45), 1.45, 1.78, "cap", "01")
    level(m, one_, FLOOR, "walk")
    for k in (1, 2, 3, 0):
        with m.at(turn=k * PI / 2):
            parts = [(-H, H, 14)] if k else [(-H, -3, 5), (3, H, 5)]
            for a, b, n in parts:
                merlons(m, (a, H), (b, H), "01", n), merlons(m, (a, H), (b, H), "2", n // 2), merlons(m, (a, H), (b, H), "3", n, plain=True)
    for y0, y1, z0, z1, w in ((-0.3, FLOOR, H + 6.0, H, 3.0), (FLOOR, 11.9, 11.6, 7.9, 1.8)):    # stairs
        quad(m, [(-w, y0, z0), (w, y0, z0), (w, y1, z1), (-w, y1, z1)], "steps")
        for s in (-1, 1):
            a, b, c = (s * w, y0 - (1.2 if y0 < 0 else 0), z0), (s * w, y0 - (1.2 if y0 < 0 else 0), z1), (s * w, y1, z1)
            m.face([a, b, c] if s > 0 else [b, a, c], "brick", [(0, 8), (z0 - z1, 8), (z0 - z1, 1)] if s > 0 else [(0, 8), (z0 - z1, 8), (0, 1)], "0123")
            m.box(s * w - 0.25, s * w + 0.25, y0, y0 + 1.2, z0 - 0.4, z0 + 0.4, "cap", l="01", without="b")
    U, second = 8.0, 12.0
    walls(m, BOX(-U - 0.4, U + 0.4, -U - 0.4, U + 0.4), BOX(-U, U, -U, U), FLOOR, second, "upper")
    level(m, BOX(-U, U, -U, U), second, "walk")
    for k in range(4):                                                      # a low wall of stone posts
        with m.at(turn=k * PI / 2):
            for a, b in ((-U, -1.9), (1.9, U)) if k == 0 else ((-U, U),):
                m.box(a, b, second, second + 0.8, U - 0.35, U, "cap", l="012", without="blr")
    for x in (-5.6, 5.6):                                                   # two halls with the rooms of the staff
        with m.at(x, 0, -1.2, PI / 2):
            pavilion(m, 4.4, 1.5, second, 2.6, "room")
            eaves(m, 5.4, 2.3, second + 2.5, 2.3, ridge=3.4)
    # The flag tower: a tall shaft of brick with a room for the watch on top.
    shaft, y1 = 3.0, 25.0
    low, up = BOX(-3.9, 3.9, -4.4, 3.4), BOX(-shaft, shaft, -0.5 - shaft, -0.5 + shaft)
    walls(m, low, up, second, y1, "shaft")
    walls(m, grow(up, 0.5), grow(up, 0.5), y1, y1 + 0.5, "cap", "01"), walls(m, up, grow(up, 0.5), y1 - 0.5, y1, "cap", "01")
    level(m, grow(up, 0.5), y1 + 0.5, "walk")
    with m.at(0, 0, -0.5):
        for k in range(4):
            with m.at(turn=k * PI / 2):
                merlons(m, (-3.5, 3.5), (3.5, 3.5), "012", 4, y1 + 0.4, y1 + 1.1, y1 + 1.8), merlons(m, (-3.5, 3.5), (3.5, 3.5), "3", 4, y1 + 0.4, y1 + 1.1, y1 + 1.8, plain=True)
        pavilion(m, 1.7, 1.7, y1 + 0.5, 2.6, "top")
        eaves(m, 3.1, 3.1, y1 + 2.9, 2.3)
        m.bar((0, y1 + 4.8, 0), (0, 39.0, 0), 0.40, "mast", "0123", 4, 0.16)
        m.box(-0.22, 0.22, 39.0, 39.4, -0.22, 0.22, "ridge", l="01")
        flag(m, 0, 38.7, 0, 6.2, 1.5, "flag", "01", 0.45, 5), flag(m, 0, 38.7, 0, 6.2, 1.5, "flag", "23", 0.45, 1)
    for x, z, a in ((-9.8, 10.2, 0), (9.8, 10.2, 0), (10.4, -3, PI / 2), (-10.4, -3, -PI / 2)):
        gun(m, x, FLOOR, z, a, "01", 1.1)
    return m


def delta_watch():
    m = Model("delta-watch", 512, 76)
    m.deep = 0.48
    delta_skins(m, 10.6, 9.5, base=6.4, roof=(10.6, 4.8))
    room_skin(m, 6.6, 3.0, 3)
    room_skin(m, 4.2, 2.6, 2, "small")
    m.skin("walk", 9.2, 9.2, lambda s: flags(s, 0.8, (152, 134, 114)), 0.4)
    m.skin("post", 1.0, 3.2, one((132, 58, 42), 0.08, 0.5), 0.4)
    m.skin("door", 1.8, 3.2, lambda s: (bricks(s), s.window(0.9, 0.4, 1.3, 2.6, "door", (112, 56, 42), (176, 164, 140))), 0.7)
    h, top = 4.4, 8.0
    up, mid, low = BOX(-h, h, -h, h), BOX(-h - 0.3, h + 0.3, -h - 0.3, h + 0.3), BOX(-h - 0.6, h + 0.6, -h - 0.6, h + 0.6)
    walls(m, mid, up, 1.6, top, "brick", "012"), walls(m, low, mid, DEEP, 1.6, "brick", "012", low=True), walls(m, low, up, DEEP, top, "brick", "3", low=True)
    walls(m, BOX(-h - 0.5, h + 0.5, -h - 0.5, h + 0.5), BOX(-h - 0.36, h + 0.36, -h - 0.36, h + 0.36), 1.45, 1.75, "cap", "01")
    level(m, up, top, "walk")
    for k in range(4):
        with m.at(turn=k * PI / 2):
            merlons(m, (-h, h), (h, h), "012", 5, top - 0.1, top + 0.6, top + 1.2), merlons(m, (-h, h), (h, h), "3", 5, top - 0.1, top + 0.6, top + 1.2, plain=True)
    pavilion(m, 2.7, 2.7, top, 3.0, "room", [(a * 3.4, b * 3.4) for a in (-1, 1) for b in (-1, 1)])
    eaves(m, 5.0, 5.0, 10.9, 1.8, neck=1.9)
    pavilion(m, 1.9, 1.9, 12.4, 2.4, "small")
    eaves(m, 3.9, 3.9, 14.6, 3.2)
    m.bar((0, 17.4, 0), (0, 19.6, 0), 0.4, "ridge", "012", 4, 0.06)
    m.face([(-0.9, 0, h + 0.5), (0.9, 0, h + 0.5), (0.9, 3.2, h + 0.36), (-0.9, 3.2, h + 0.36)], "door", m.all_of("door"), "012")
    m.box(-1.3, 1.3, DEEP, 0.2, h + 0.3, h + 1.3, "cap", l="01", without="bk")
    return m


def delta_barracks():
    """A hall of wood and plaster under a tiled roof, and a block of brick with a terrace, where soldiers stand."""
    m = Model("delta-barracks", 512, 77)
    m.deep = 0.48
    delta_skins(m, 8.6, 9.0, base=6.6, roof=(13.6, 6.2))
    room_skin(m, 11.6, 4.6, 5, "hall", (196, 180, 148))
    room_skin(m, 5.4, 4.6, 2, "end", (196, 180, 148))
    m.skin("post", 1.0, 4.2, one((132, 58, 42), 0.08, 0.5), 0.4)
    m.skin("walk", 6, 8, lambda s: flags(s, 0.7, (166, 122, 96)), 0.7)
    m.skin("stone", 12.8, 1.0, lambda s: s.blocks(1.2, 0.5, [(160, 150, 130)], 0.75), 0.5)
    m.skin("doors", 6.6, 8.0, lambda s: (bricks(s, 5.4), s.window(3.3, 3.2, 1.7, 3.2, "door", (112, 56, 42), (176, 164, 140))), 0.8)
    m.box(-9, 3, DEEP, 0.35, -4, 4, "stone", "walk", "0123", without="br")
    with m.at(-3, 0, 0):
        walls(m, BOX(-5.5, 6, -2.9, 2.6), BOX(-5.5, 6, -2.9, 2.6), 0.3, 4.6, "hall", without=(1, 3))
        walls(m, BOX(-5.5, 6, -2.9, 2.6), BOX(-5.5, 6, -2.9, 2.6), 0.3, 4.6, "end", without=(0, 1, 2))
        for x in np.linspace(-5.6, 5.6, 6):
            m.bar((x, 0.3, 3.6), (x, 4.0, 3.6), 0.3, "post", "01", 4)
        eaves(m, 6.4, 4.5, 4.2, 4.6, ridge=3.9)
        for s in (-1, 1):
            m.box(s * 4.1 - 0.16, s * 4.1 + 0.16, 8.7, 9.6, -0.2, 0.2, "ridge", l="01", without="b", taper=0.08)
    up, low = BOX(3.2, 9, -4, 4), BOX(3.2, 9.3, -4.3, 4.3)
    for n, panel in ((0, "doors"), (1, "brick"), (2, "doors"), (3, "brick")):
        k = (n + 1) % 4
        quad(m, [(low[n][0], DEEP, low[n][1]), (low[k][0], DEEP, low[k][1]), (up[k][0], FLOOR, up[k][1]), (up[n][0], FLOOR, up[n][1])], panel, low=True)
    level(m, up, FLOOR, "walk")
    for a, b, n in (((3.2, 4), (9, 4), 4), ((9, 4), (9, -4), 5), ((9, -4), (3.2, -4), 4)):
        merlons(m, a, b, "01", n, 6.4, 6.95, 7.5, 0.4), merlons(m, a, b, "23", n, 6.4, 6.95, 7.5, 0.4, plain=True)
    return m


# ---------------------------------------------------------------- the desert

def teeth(m, a, b, l, count, y0=6.2, sill=7.15, top=7.75, tip=8.35, thick=0.55, share=0.62, plain=False, y_in=None):
    """Pointed battlements from a to b (x, z), looked at from left to right."""
    a, b = np.array(a, float), np.array(b, float)
    long = np.hypot(*(b - a))
    way = (b - a) / long
    back = np.array([way[1], -way[0]]) * thick
    if "2" in l and len(l) > 1 and count > 2 and not plain and not m.repeats:
        teeth(m, a, b, "2", (count + 1) // 2, y0, sill, top, tip, thick, share, plain, y_in)
        l = l.replace("2", "")
    w, h = m.panels["wall"][:2]
    put = lambda t, y, inner=0: (*(lambda p: (p[0], y, p[1]))(a + (b - a) * t + back * inner),)
    if plain:
        sill = (sill + top) / 2
    floor = y_in if y_in is not None else (FLOOR if y0 < 7 else y0)
    fit = min(1, w / long)
    seen = lambda t, y: (t * long * fit, min(h, max(0, tip - y)))
    m.face([put(0, y0), put(1, y0), put(1, sill), put(0, sill)], "wall", [seen(0, y0), seen(1, y0), seen(1, sill), seen(0, sill)], l)
    quad(m, [put(1, floor, 1), put(0, floor, 1), put(0, sill, 1), put(1, sill, 1)], "cap", l, 0, 0.6)
    quad(m, [put(0, sill), put(1, sill), put(1, sill, 1), put(0, sill, 1)], "cap", l)
    for n in range(0 if plain else count):
        t0, t1 = (n + 0.5 - share / 2) / count, (n + 0.5 + share / 2) / count
        mid = (t0 + t1) / 2
        outline = [(t0, sill), (t1, sill), (t1, top), (mid, tip), (t0, top)]
        for tri in ((0, 1, 2), (0, 2, 4), (4, 2, 3)):
            m.face([put(*outline[k]) for k in tri], "wall", [seen(*outline[k]) for k in tri], l)
            m.face([put(*outline[k], 1) for k in tri[::-1]], "cap", [((outline[k][0] - t0) * long, 0.6 + max(0, tip - outline[k][1])) for k in tri[::-1]], l)
        for (ta, ya), (tb, yb) in (((t1, sill), (t1, top)), ((t1, top), (mid, tip)), ((mid, tip), (t0, top)), ((t0, top), (t0, sill))):
            m.face([put(ta, ya), put(ta, ya, 1), put(tb, yb, 1), put(tb, yb)], "cap", [(0, 0.5), (0.5, 0.5), (0.5, 0), (0, 0)], l)


def ring_teeth(m, r, count, l, sides=None, **more):
    """Pointed battlements around a tower."""
    n = sides or count
    p = ngon(n, r)
    for k in range(n):
        teeth(m, p[k], p[(k + 1) % n], l, count // n, **more)


def beams(m, y, spots, l, long=0.7):
    """Ends of palm trunks that stick out of the wall; masons climb on them. spots: (x, z, way x, way z)."""
    for x, z, a, b in spots:
        m.bar((x, y, z), (x + a * long, y + 0.05, z + b * long), 0.2, "wood", l, 3)


def desert_skins(m, wide=8.0, high=10.0, wrap=False, holes=(2.6,), more=None, colour=MUD):
    def wall(s):
        mud(s, colour, holes)
        if more:
            more(s)
    m.skin("wall", wide, high, wall, 1.0, wrap)
    m.skin("cap", 2.4, 2.4, mud_cap, 0.6)
    m.skin("wood", 0.7, 1.4, boards((112, 86, 60), 0.2), 0.3)


def desert_wall():
    m = Model("desert-wall", 512, 81)
    m.repeats, m.deep = True, 0.52
    desert_skins(m, 8.0, 10.1, True, (2.7,), lambda s: [slit(s, x, 3.6, 0.8, 0.16) for x in (2.0, 6.0)])
    m.skin("back", 8, 8.2, lambda s: mud(s, MUD, (1.2,)), 0.55, True)
    m.skin("walk", 8, 4.2, lambda s: (packed(s), s.put(np.clip(1.3 - np.abs(s.y - 1.7 + 0.2 * s.noise(2)) / 0.8, 0, 1), (200, 176, 138), 0.5)), 0.7, True)
    f, b, tip = 1.75, -2.0, 8.35
    teeth(m, (-4, f), (4, f), "012", 5), teeth(m, (-4, f), (4, f), "3", 5, plain=True)
    m.face([(-4, DEEP, f + 0.95), (4, DEEP, f + 0.95), (4, 6.2, f), (-4, 6.2, f)], "wall", [(0, 10), (8, 10), (8, tip - 6.2), (0, tip - 6.2)])
    m.flat(-4, 4, b, f - 0.55, FLOOR, "walk")
    quad(m, [(4, DEEP, b - 0.6), (-4, DEEP, b - 0.6), (-4, FLOOR + 0.3, b), (4, FLOOR + 0.3, b)], "back")
    quad(m, [(-4, FLOOR, b + 0.45), (4, FLOOR, b + 0.45), (4, FLOOR + 0.3, b + 0.4), (-4, FLOOR + 0.3, b + 0.4)], "cap", "012", 0, 0.7)
    quad(m, [(-4, FLOOR + 0.3, b + 0.4), (4, FLOOR + 0.3, b + 0.4), (4, FLOOR + 0.3, b), (-4, FLOOR + 0.3, b)], "cap", "012")
    beams(m, 5.5, [(x, f + 0.05, 0, 1) for x in np.arange(-3.5, 4, 1.0)], "0"), beams(m, 5.5, [(x, f + 0.05, 0, 1) for x in (-3.5, -1.5, 0.5, 2.5)], "1")
    for s in (-1, 1):
        q = [(s * 4, DEEP, f + 0.95), (s * 4, DEEP, b - 0.6), (s * 4, FLOOR, b), (s * 4, FLOOR, f)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "back", "012")
    return m


def desert_tower():
    m = Model("desert-tower", 512, 82)
    m.deep = 0.52
    desert_skins(m, 16.0, 11.5, holes=(3.4,), more=lambda s: [slit(s, x, y, 0.9, 0.2) for x, y in ((2, 4.6), (6, 6.0), (10, 4.6), (14, 6.0))])
    m.skin("body", 15.4, 8.4, lambda s: (mud(s, MUD, (1.0,)), [slit(s, x, y, 0.9, 0.2) for x, y in ((2, 2.4), (5.8, 4.0), (9.7, 2.4), (13.5, 4.0))]), 0.9, True)
    m.skin("walk", 9.4, 9.4, lambda s: (packed(s), s.put(s.spot(6.8, 3, 0.7, 0.6), (70, 60, 52), 0.5)), 0.6)
    m.skin("door", 1.2, 2.2, lambda s: (mud(s, STRAWY), s.window(0.6, 0.3, 0.9, 1.8, "door", (104, 80, 58))), 0.5)
    for l, n in (("0", 24), ("1", 16), ("2", 10), ("3", 8)):
        around(m, [(5.5, DEEP), (4.75, 3.0), (4.45, 5.4), (4.75, 6.25)] if l in "01" else [(5.4, DEEP), (4.7, 6.25)], n, "body", l, 2)
        disc_floor(m, 4.35, FLOOR, n, "walk", l)
    ring_teeth(m, 4.8, 12, "01", y0=6.2, sill=7.2, top=8.0, tip=8.75), ring_teeth(m, 4.8, 10, "2", y0=6.2, sill=7.2, top=8.0, tip=8.75), ring_teeth(m, 4.8, 8, "3", plain=True)
    a = np.arange(16) * PI / 8 + 0.2
    spots = [(np.sin(t) * 4.5, np.cos(t) * 4.5, np.sin(t), np.cos(t)) for t in a]
    beams(m, 4.9, spots, "0"), beams(m, 4.9, spots[::2], "1")
    with m.at(-1.5, FLOOR, -1.2):                                           # the head of the stairs
        m.box(-1.2, 1.2, 0, 2.5, -1.2, 1.2, "cap", "walk", "012", without="b", taper=0.15)
        m.face([(-0.5, 0, 1.21), (0.5, 0, 1.21), (0.5, 1.9, 1.11), (-0.5, 1.9, 1.11)], "door", m.all_of("door"), "01")
    return m


def desert_gate():
    """22 m wide; the way is clear between x = -5 and 5 up to y = 4.4, and up to 5.9 where a tank of 6 m has its corners."""
    m = Model("desert-gate", 1024, 83)
    m.deep = 0.5
    top, spring, rise = 9.6, 4.4, 2.7
    desert_skins(m, 10.4, 14.5, holes=(3.0, 6.6), more=lambda s: [slit(s, x, y, 1.0, 0.22) for x, y in ((3.0, 4.4), (3.0, 8.0), (8.0, 4.4))])
    def face(s):
        mud(s, PLASTER, (), 0.6)
        wedge_stones(s, 5.0, spring, rise, top, (226, 206, 170), 0.8)
        a = s.area(-1, 0.45, 99, 1.45)                                       # a band of cut plaster: diamonds
        diamond = (np.abs(s.x / 1.0 % 1 - 0.5) + np.abs((s.y - 0.95) / 1.0)) < 0.36
        s.times(1 - 0.30 * a * diamond)
        s.up -= 0.05 * a * diamond
        for y in (0.4, 1.5):
            s.put(s.area(-1, y - 0.06, 99, y + 0.06), (228, 208, 174), 0.9)
    m.skin("face", 10, 5.4, face, 1.0)
    m.skin("arch", 13, 10, lambda s: (mud(s, STRAWY), s.times(0.85)), 0.35)
    m.skin("walk", 12, 10, packed, 0.5)
    for l, n in (("0", 14), ("1", 10), ("2", 6), ("3", 4)):
        vault(m, 5.0, spring, rise, 3.9, -3.9, top - 0.2, ("face", "face", "arch"), l, n)
    level(m, BOX(-5.5, 5.5, -3.8, 3.8), top - 0.3, "walk")
    for s in (-1, 1):
        with m.at(turn=0 if s > 0 else PI):
            teeth(m, (-5.4, 3.9), (5.4, 3.9), "012", 6, top - 0.25, top + 0.35, top + 0.95, top + 1.5), teeth(m, (-5.4, 3.9), (5.4, 3.9), "3", 6, top - 0.25, top + 0.35, top + 0.95, top + 1.5, plain=True)
    for s in (-1, 1):                                                       # the two towers; their inner side is upright as far as the way goes
        (x0, x1), h = (5, 11) if s > 0 else (-11, -5), 11.4
        t = 0.75
        up = [(x0 + (0 if s > 0 else t), 5 - t), (x1 - (t if s > 0 else 0), 5 - t), (x1 - (t if s > 0 else 0), -5 + t), (x0 + (0 if s > 0 else t), -5 + t)]
        walls(m, BOX(x0, x1, -5, 5), up, DEEP, h, "wall")
        level(m, up, h - 0.05, "walk")
        for k in range(4):
            a, b = up[k], up[(k + 1) % 4]
            n = 3 if k % 2 == 0 else 5
            more = dict(y0=h - 0.05, sill=h + 0.6, top=h + 1.25, tip=h + 1.9)
            teeth(m, a, b, "012", n, **more), teeth(m, a, b, "3", n, plain=True, **more)
        for y, k in ((9.8, 0.68), (6.2, 0.45)):
            spots = [(x0 + (x1 - x0) * q, 5 - k, 0, 1) for q in (0.2, 0.4, 0.6, 0.8)] + [(x0 + (x1 - x0) * q, -5 + k, 0, -1) for q in (0.2, 0.4, 0.6, 0.8)]
            beams(m, y, spots, "01")
    return m


def desert_breach():
    return breach("desert-breach", 84, (lambda s: mud(s, MUD, (2.0,)), mud_cap, lambda s: (mud(s, (176, 142, 104)), s.put(np.clip(s.rough(1.0, 4) - 0.1, 0, 1), (204, 174, 132), 0.7))),
                  lambda s: mud(s, STRAWY), (-2.2, 1.8), (2.4, 4.5, 6.6), 0.9)


def wind_tower(m, x, z, y0, y1, w=1.6):
    """A tower that catches the wind and leads it down into the rooms."""
    with m.at(x, 0, z):
        walls(m, BOX(-w, w, -w, w), BOX(-w, w, -w, w), y0, y1 - 3.4, "plain")
        walls(m, BOX(-w, w, -w, w), BOX(-w, w, -w, w), y1 - 3.4, y1, "slots")
        m.box(-w - 0.2, w + 0.2, y1, y1 + 0.35, -w - 0.2, w + 0.2, "cap", l="012", without="b")
        level(m, BOX(-w, w, -w, w), y1, "cap", "3")
        for a in (-1, 1):
            for b in (-1, 1):
                m.box(a * (w - 0.05) - 0.22, a * (w - 0.05) + 0.22, y1 + 0.35, y1 + 1.2, b * (w - 0.05) - 0.22, b * (w - 0.05) + 0.22, "cap", l="01", without="b", taper=0.12)
        beams(m, y1 - 4.1, [(-w, 0.6 * q, -1, 0) for q in (-1, 1)] + [(w, 0.6 * q, 1, 0) for q in (-1, 1)], "01", 0.9)


def desert_keep():
    """A tall house around a courtyard with a great round tower and two wind towers; soldiers hold the terrace in front and on the right."""
    m = Model("desert-keep", 1024, 85)
    m.deep = 0.5
    def openings(s):
        for x in np.arange(2.2, s.w - 1, 3.1):
            s.hole(x, 5.6, 0.55, 1.3, (60, 46, 36))
            s.put(s.area(x - 0.45, 5.35, x + 0.45, 5.55), PLASTER, 0.8)
        for x in np.arange(3.7, s.w - 1, 6.2):
            slit(s, x, 8.4, 1.0, 0.2)
    desert_skins(m, 24.5, 15.5, holes=(3.2,), more=openings, colour=PLASTER)
    m.skin("low", 30.8, 8.4, lambda s: (mud(s, MUD, (1.0,)), [slit(s, x, 2.8, 0.9, 0.2) for x in np.arange(2.5, 30, 3.5)]), 0.75)
    m.skin("round", 19.2, 24.0, lambda s: (mud(s, PLASTER, (2.2, 9.4)), [s.hole(x, y, 0.6, 1.3, (60, 46, 36)) for x, y in ((3, 4.4), (9.6, 4.4), (16, 4.4), (6, 12), (13, 12))]), 0.7, True)
    m.skin("walk", 30, 24, packed, 0.35)
    m.skin("yard", 10, 8.4, lambda s: (packed(s, (196, 178, 146)), s.put(s.spot(5, 4.2, 1.5, 0.05, 0), (84, 122, 116), 0.9), s.put(s.spot(5, 4.2, 1.8, 0.05, 0) - s.spot(5, 4.2, 1.5, 0.05, 0), (222, 206, 176), 0.9), [s.put(s.spot(x, y, 0.8, 0.5), (74, 96, 54), 0.9) for x, y in ((1.5, 1.4), (8.4, 1.6), (1.5, 7), (8.6, 7))]), 0.6)
    def arcade(s):
        mud(s, PLASTER, (), 0.7)
        for x in np.arange(1.25, s.w, 2.5):
            for y0, h in ((1.5, 2.0), (4.6, 2.2)):
                far = np.hypot(s.x - x, np.minimum(0, s.y - y0 - 0.85)) < 0.85
                a = far * (s.y < y0 + h + 0.6)
                s.put(a, (72, 56, 44), 0.95)
                s.up -= 0.1 * a
    m.skin("arcade", 10, 7.6, arcade, 0.7)
    m.skin("plain", 3.2, 9, lambda s: mud(s, STRAWY), 0.6)
    m.skin("slots", 3.2, 3.4, lambda s: (mud(s, PLASTER, (), 0.8), [s.hole(x, 0.45, 0.42, 2.5, (54, 42, 34)) for x in (0.6, 1.27, 1.93, 2.6)]), 0.8)
    m.skin("steps", 5, 9, lambda s: (s.fill(STRAWY, 0.06, 0.6), s.times(1 - 0.35 * (s.y / 0.42 % 1 > 0.72))), 0.45)
    m.skin("door", 3.0, 4.2, lambda s: (mud(s, PLASTER, (), 0.7), s.window(1.5, 0.7, 1.9, 3.5, "door", (112, 82, 56), (226, 206, 170))), 0.7)
    m.skin("cloth", 5.4, 3.0, lambda s: (s.fill((188, 176, 150), 0.05, 0.6), s.put((s.x / 0.9 % 1 < 0.45) * 1.0, (150, 72, 48), 0.85)), 0.5)
    # The terrace.
    low, up = (np.roll(q, -1, 0) for q in (BOX(-15.6, 15.6, -12.6, 12.6), BOX(-15, 15, -12, 12)))     # a side without stairs first: the first one gives all of them its light
    walls(m, low, up, DEEP, 6.3, "low", low=True)
    level(m, BOX(-15, 15, -12, 12), FLOOR, "walk")
    for a, b, n in (((-15, 12), (-2.4, 12), 9), ((2.4, 12), (15, 12), 9), ((15, 12), (15, -12), 17), ((15, -12), (9, -12), 4), ((-15, 3), (-15, 12), 6)):
        more = dict(y0=6.2, sill=7.05, top=7.55, tip=8.1)
        teeth(m, a, b, "0", n, **more), teeth(m, a, b, "1", n, **more), teeth(m, a, b, "2", max(2, n // 2), **more), teeth(m, a, b, "3", n, plain=True, **more)
    quad(m, [(-2.4, -0.3, 17.8), (2.4, -0.3, 17.8), (2.4, FLOOR, 12), (-2.4, FLOOR, 12)], "steps")
    for s in (-1, 1):
        a, b, c = (s * 2.4, DEEP, 18.0), (s * 2.4, DEEP, 12.0), (s * 2.4, FLOOR, 12.0)
        m.face([a, b, c] if s > 0 else [b, a, c], "low", [(0, 8.3), (6, 8.3), (6, 0.3)] if s > 0 else [(0, 8.3), (6, 8.3), (0, 0.3)])
    # The house, with its yard open to the sky.
    top = 14.0
    low, up = BOX(-14.8, 9, -11.8, 4), BOX(-14.3, 8.5, -11.3, 3.5)
    walls(m, low, up, FLOOR, top, "wall")
    yard = BOX(-6.5, 3.5, -8.2, 0.2)
    outer = np.array(up)
    for k in range(4):                                                      # the roof around the yard
        a, b, c, d = outer[k], outer[(k + 1) % 4], yard[(k + 1) % 4], yard[k]
        quad(m, [(a[0], top, a[1]), (b[0], top, b[1]), (c[0], top, c[1]), (d[0], top, d[1])], "walk")
        n = 13 if k % 2 == 0 else 9
        more = dict(y0=top - 0.05, sill=top + 0.6, top=top + 1.1, tip=top + 1.7)
        teeth(m, a, b, "01", n, **more), teeth(m, a, b, "2", n // 2, **more), teeth(m, a, b, "3", n, plain=True, **more)
        c, d = yard[k], yard[(k + 1) % 4]
        span(m, d, c, FLOOR + 0.2, top, "arcade")
    level(m, yard, FLOOR + 0.2, "yard")
    # The great tower.
    with m.at(-9.5, 0, -6.5):
        for l, n in (("0", 28), ("1", 20), ("2", 12), ("3", 8)):
            around(m, [(6.1, FLOOR), (5.4, 14.0), (5.0, 21.6), (5.35, 22.8)] if l in "01" else [(6.1, FLOOR), (5.2, 22.8)], n, "round", l, 2)
            disc_floor(m, 5.0, 22.7, n, "walk", l)
        more = dict(y0=22.75, sill=23.6, top=24.5, tip=25.4)
        ring_teeth(m, 5.4, 14, "01", **more), ring_teeth(m, 5.4, 10, "2", **more), ring_teeth(m, 5.4, 8, "3", plain=True, **more)
        for y, r in ((21.0, 5.0), (13.6, 5.35)):
            spots = [(np.sin(t) * r, np.cos(t) * r, np.sin(t), np.cos(t)) for t in np.arange(16) * PI / 8]
            beams(m, y, spots, "0"), beams(m, y, spots[::2], "1")
        m.bar((0, 22.7, 0), (0, 31.0, 0), 0.26, "wood", "012", 3, 0.12)
        m.skin("flag", 4.2, 1.6, lambda s: (s.fill((206, 178, 120), 0.06, 0.5), s.put(s.area(-1, 0.5, 9, 1.1), (62, 104, 104), 0.95)), 0.5)
        flag(m, 0, 30.8, 0, 4.0, 1.5, "flag", "01", 0.5, 4), flag(m, 0, 30.8, 0, 4.0, 1.5, "flag", "2", 0.5, 1)
    wind_tower(m, 5.9, -8.6, top - 0.1, 22.0), wind_tower(m, 5.6, 1.2, top - 0.1, 19.4, 1.4)
    with m.at(0, FLOOR, 3.95):
        m.box(-1.5, 1.5, 0, 4.2, 0, 0.7, "door", "cap", "012", without="bk")
    for x in (-9.5,):                                                       # an awning
        m.face([(x - 2.7, 9.0, 7.2), (x + 2.7, 9.0, 7.2), (x + 2.7, 10.0, 3.8), (x - 2.7, 10.0, 3.8)], "cloth", m.all_of("cloth"), "012")
        for s in (-1, 1):
            m.bar((x + s * 2.6, FLOOR, 7.1), (x + s * 2.6, 9.0, 7.1), 0.14, "wood", "01", 3)
    return m


def desert_watch():
    m = Model("desert-watch", 512, 86)
    m.deep = 0.5
    desert_skins(m, 13, 9, holes=(), colour=PLASTER)
    def body(s):
        mud(s, PLASTER, (1.7, 6.6))
        for x, y in ((3, 3.4), (9, 3.4), (6, 8.2), (12, 8.2)):
            s.hole(x, y, 0.5, 1.2, (60, 46, 36))
        s.window(6.5, 12.6, 1.3, 2.3, "door", (112, 82, 56), (226, 206, 170))
    m.skin("body", 13.0, 16.6, body, 0.9, True)
    m.skin("walk", 7, 7, packed, 0.4)
    m.skin("flag", 3.2, 1.3, lambda s: (s.fill((206, 178, 120), 0.06, 0.5), s.put(s.area(-1, 0.4, 9, 0.9), (62, 104, 104), 0.95)), 0.5)
    for l, n in (("0", 22), ("1", 16), ("2", 10), ("3", 6)):
        around(m, [(4.7, DEEP), (3.9, 5.0), (3.2, 13.4), (3.6, 14.6)] if l in "01" else [(4.6, DEEP), (3.4, 14.6)], n, "body", l, 2)
        disc_floor(m, 3.3, 14.5, n, "walk", l)
    more = dict(y0=14.55, sill=15.3, top=16.1, tip=16.9)
    ring_teeth(m, 3.65, 9, "01", **more), ring_teeth(m, 3.65, 8, "2", **more), ring_teeth(m, 3.65, 6, "3", plain=True, **more)
    spots = [(np.sin(t) * 3.2, np.cos(t) * 3.2, np.sin(t), np.cos(t)) for t in np.arange(12) * PI / 6]
    beams(m, 12.9, spots, "0"), beams(m, 12.9, spots[::2], "1")
    m.bar((0, 14.5, 0), (0, 21.0, 0), 0.2, "wood", "012", 3, 0.1)
    flag(m, 0, 20.8, 0, 3.0, 1.2, "flag", "01", 0.5), flag(m, 0, 20.8, 0, 3.0, 1.2, "flag", "2", 0.5, 1)
    return m


def desert_barracks():
    """A long low house with a flat roof, where soldiers stand."""
    m = Model("desert-barracks", 512, 87)
    m.deep = 0.5
    def front(s):
        mud(s, MUD, (1.7,))
        for x in (2.2, 5.0, 11.0, 13.8):
            s.window(x, 4.6, 0.9, 1.3, "half", (96, 116, 112), PLASTER)
            s.hole(x, 2.5, 0.7, 0.7, (60, 46, 36))
        s.window(8.0, 4.0, 1.5, 2.9, "door", (104, 78, 54), PLASTER)
    desert_skins(m, 16.4, 9.0, holes=(1.7,))
    m.skin("front", 16.4, 9.0, front, 1.0)
    m.skin("walk", 16, 8, lambda s: (packed(s, (190, 162, 122)), s.cloth(3.4, 2.6, 2.2, 1.3, [(150, 72, 48), (206, 184, 140), (86, 96, 98)]), s.heap(11.5, 5.6, 1.6, 1.2, (176, 128, 58))), 0.8)
    m.skin("cloth", 3.4, 2.4, lambda s: (s.fill((188, 176, 150), 0.05, 0.6), s.put((s.x / 0.85 % 1 < 0.45) * 1.0, (84, 112, 112), 0.8)), 0.6)
    tip = 7.55
    low, up = BOX(-8.3, 8.3, -4.3, 4.3), BOX(-7.9, 7.9, -3.9, 3.9)
    walls(m, low, up, DEEP, 6.4, "front", without=(1, 3), v=tip - 6.4), walls(m, low, up, DEEP, 6.4, "wall", without=(0, 2), v=tip - 6.4)
    level(m, up, FLOOR, "walk")
    for k, n in ((0, 8), (1, 4), (2, 8), (3, 4)):
        more = dict(y0=6.4, sill=6.9, top=7.15, tip=tip, thick=0.4, share=0.5)
        teeth(m, up[k], up[(k + 1) % 4], "01", n, **more), teeth(m, up[k], up[(k + 1) % 4], "23", n, plain=True, **more)
    for s in (-1, 1):
        beams(m, 5.7, [(x, s * 3.95, 0, s) for x in np.arange(-7, 8, 2.0 if s < 0 else 1.0)], "0"), beams(m, 5.7, [(x, s * 3.95, 0, s) for x in np.arange(-7, 8, 2.0)], "1")
    m.box(5.0, 7.4, FLOOR, 8.7, -3.4, -1.2, "cap", "walk", "012", without="b", taper=0.1)
    m.face([(-4.7, 2.9, 6.4), (-1.3, 2.9, 6.4), (-1.3, 3.7, 4.05), (-4.7, 3.7, 4.05)], "cloth", m.all_of("cloth"), "012")
    for x in (-4.6, -1.4):
        m.bar((x, DEEP, 6.3), (x, 2.9, 6.3), 0.14, "wood", "01", 3)
    return m


# ---------------------------------------------------------------- the coast of storms

def storm_breach():
    return breach("storm-breach", 91, (lambda s: (granite(s, (GRANITE, WARM), 0.44, 0.8), damp(s, 0, 5, 0.7)), lambda s: flags(s), lambda s: (granite(s, (GRANITE, PALE), 0.5, 0.8), s.put(np.clip(s.rough(1.5, 5) + 0.1, 0, 1), (118, 108, 88), 0.75), s.put(np.clip(s.rough(1.0, 4) - 0.3, 0, 1), MOSS, 0.7))),
                  lambda s: granite(s, (GRANITE, WARM), 0.8, 1.6), (-2.0, 1.72), (2.4, 4.5, 6.6), 0.35)


def storm_battery():
    """32 m of sea front with seven arched casemates, guns below and on the deck. It takes the place of four pieces of wall."""
    m = Model("storm-battery", 1024, 92)
    m.deep = 0.45
    front = [(-16, 1.9), (-10.5, 6.6), (10.5, 6.6), (16, 1.9)]
    back, top, sill, thick = -4.8, 7.8, 7.05, 1.3
    def stone(s):
        granite(s, (GRANITE, WARM), 0.5, 1.0)
        corbels(s, 1.35, 0.9, 0.5)
        s.put(s.area(-1, 6.0, 999, 6.25), PALE, 0.5)
        damp(s, 1.4, 5, 0.75)
        tide(s, top + 1.0, 1.9)
    m.skin("stone", 21, top + 1.5, stone, 1.0)
    m.skin("inner", 15, 0.8, lambda s: (granite(s, (GRANITE, PALE), 0.4, 0.8), s.times(0.6)), 0.5)
    m.skin("dark", 3, 4, lambda s: (granite(s, (GRANITE, WARM), 0.5, 0.9), s.times(0.30)), 0.3)
    m.skin("deck", 32, 11.4, lambda s: (flags(s, 0.95), damp(s, 0, 2, 0.4), [s.put(np.clip(1 - np.abs(np.hypot(s.x - 16 - x, (s.y - 10.5)) - 2.6) * 5, 0, 1), (96, 84, 72), 0.6) for x in (-7.5, -2.5, 2.5, 7.5)]), 0.5)
    m.skin("cap", 4, 2.0, cap_paint, 0.7)
    def rear(s):
        granite(s, (GRANITE, WARM), 0.45, 0.9)
        for x in np.arange(2.9, 32, 4.37):
            far = np.hypot(s.x - x, np.minimum(0, s.y - 3.7)) < 1.25
            ring = (np.hypot(s.x - x, np.minimum(0, s.y - 3.7)) < 1.6) & ~far
            s.put(ring * (s.y < 6.6), PALE, 0.8)
            s.put(far * (s.y < 6.6), (74, 82, 80), 0.95)
            s.times(1 - 0.4 * far * (np.abs((s.x - x) / 0.3 % 1 - 0.5) > 0.42))
        damp(s, 0, 4, 0.6)
        foot(s, 6.5, 0.9)
    m.skin("rear", 32, 8.2, rear, 0.7)
    m.skin("end", 6.8, 8.2, lambda s: (granite(s, (GRANITE, WARM)), damp(s, 0, 4, 0.5)), 0.5)
    m.skin("slate", 9.6, 2.6, lambda s: slates(s, ridge=False, new=1), 0.6, True)
    m.skin("turret", 9.6, 5.0, lambda s: (granite(s, (GRANITE, PALE), 0.4, 0.8), corbels(s, 0.2, 0.6, 0.4), [slit(s, x, 1.2, 0.9) for x in (1.2, 3.6, 6.0, 8.4)]), 0.6, True)
    gun_skins(m)
    spring, wide = 3.0, 2.5
    for k in range(3):
        a, b = np.array(front[k]), np.array(front[k + 1])
        long = np.hypot(*(b - a))
        count = 5 if k == 1 else 1
        way = (b - a) / long
        turn = np.arctan2(-way[1], way[0])
        with m.at(a[0], 0, a[1], turn):
            y1 = FLOOR - 0.1
            for l, steps in (("0", 8), ("1", 6), ("2", 3)):
                bay = long / count
                for n in range(count):                                      # like arches(), but the panel begins above the wall, at the battlements
                    c, r = (n + 0.5) * bay, wide / 2
                    t = np.linspace(-1, 1, steps + 1)
                    arch = np.stack([c + r * np.sin(t * PI / 2), spring + r * np.cos(t * PI / 2)], 1)
                    uv = lambda *p: [(min(21, x), top - y) for x, y in p]
                    show = lambda q, panel="stone": m.face([(x, y, 0) for x, y in q], panel, uv(*q), l)
                    show([(n * bay, 0.8), (c - r, 0.8), (c - r, y1), (n * bay, y1)]), show([(c + r, 0.8), ((n + 1) * bay, 0.8), ((n + 1) * bay, y1), (c + r, y1)])
                    for (xa, ya), (xb, yb) in zip(arch[:-1], arch[1:]):
                        show([(xa, ya), (xb, yb), (xb, y1), (xa, y1)])
                    ring = np.concatenate([[(c - r, 0.8)], arch, [(c + r, 0.8)], [(c - r, 0.8)]])
                    far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(ring, axis=0).T))])
                    for i in range(len(ring) - 1):
                        (xa, ya), (xb, yb) = ring[i], ring[i + 1]
                        m.face([(xa, ya, 0), (xa, ya, -1.6), (xb, yb, -1.6), (xb, yb, 0)], "inner", [(far[i], 0.8), (far[i], 0), (far[i + 1], 0), (far[i + 1], 0.8)], l)
                    m.face([(c - r - 0.1, 0.7, -1.6), (c + r + 0.1, 0.7, -1.6), (c + r + 0.1, spring + r + 0.1, -1.6), (c - r - 0.1, spring + r + 0.1, -1.6)], "dark", m.all_of("dark"), l)
                    if l in "01":
                        m.bar((c, 1.75, -1.7), (c, 1.95, 1.0), 0.75, "iron", l, 5, 0.46)
            quad(m, [(0, 0.8, 0), (long, 0.8, 0), (long, y1, 0), (0, y1, 0)], "stone", "3", 0, 1.4)
            quad(m, [(0, DEEP, 0.5), (long, DEEP, 0.5), (long, 0.8, 0.0), (0, 0.8, 0.0)], "stone", "0123", low=True)
            # Broad battlements with gaps for the guns on the deck.
            parts = 9 if k == 1 else 3
            for l, solid, xs in (("012", [n % 2 == 0 for n in range(parts)], [0.0] + [x for n in range(parts // 2) for x in ((n + 0.5) * 2 * long / parts + long / parts * 0.15 + long / parts * 0.5 - 0.0, (n + 0.5) * 2 * long / parts + long / parts * 1.35)] + [long]), ("3", [False], [0.0, long])):
                crenels(m, [(x, 0.32) for x in xs], [(x, 0.32 - thick) for x in xs], solid, FLOOR - 0.12, FLOOR, sill if l != "3" else 7.5, top, "stone", "cap", l, slope=0.15)
            m.face([(0, FLOOR - 0.6, 0), (long, FLOOR - 0.6, 0), (long, FLOOR - 0.1, 0.32), (0, FLOOR - 0.1, 0.32)], "cap", [(0, 0.9), (4, 0.9), (4, 0.4), (0, 0.4)], "012")
    level(m, [*front, (16, back), (-16, back)], FLOOR, "deck")
    quad(m, [(16, DEEP, back - 0.2), (-16, DEEP, back - 0.2), (-16, FLOOR, back), (16, FLOOR, back)], "rear")
    m.box(-16, 16, FLOOR, FLOOR + 0.35, back, back + 0.4, "cap", l="012", without="blr")
    for s in (-1, 1):
        q = [(s * 16, DEEP, 1.9), (s * 16, DEEP, back), (s * 16, FLOOR, back), (s * 16, FLOOR, 1.9)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "end")
        with m.at(s * 13.4, 0, -2.4):                                        # round turrets with the stairs
            for l, n in (("0", 14), ("1", 10), ("2", 7), ("3", 5)):
                around(m, [(1.5, FLOOR), (1.5, 11.2)], n, "turret", l), around(m, [(1.9, 11.0), (0.1, 13.6)], n, "slate", l)
    for x in (-7.0, -2.35, 2.35, 7.0):
        gun(m, x, FLOOR, 4.6, 0, "01", 1.15)
    return m


def storm_watch():
    m = Model("storm-watch", 512, 93)
    m.deep = 0.48
    def body(s):
        granite(s, (GRANITE, WARM), 0.44, 0.9)
        for y in (3.0, 7.0):
            s.window(1.72, y, 0.7, 1.3, "glass", (110, 116, 112), PALE)
        for x in (0.2, s.w - 0.2):
            s.put(s.area(x - 0.35, -1, x + 0.35, 99) * (np.floor(s.y / 0.45) % 2 * 0.5 + 0.5), PALE, 0.8)
        damp(s, 0, 6, 0.6)
        foot(s, s.h - 1.5, 1.4)
    m.skin("body", 3.6, 14.2, body, 1.0)
    m.skin("crown", 4.0, 2.6, lambda s: (granite(s, (GRANITE, PALE), 0.42, 0.8), corbels(s, 1.5, 0.66, 0.7), [slit(s, x, 0.4, 0.8) for x in (1.0, 3.0)]), 1.0)
    m.skin("slate", 3.6, 6.4, lambda s: slates(s, new=2, north=0.2), 0.9)
    m.skin("cap", 3, 2.0, cap_paint, 0.6)
    m.skin("walk", 9, 9, lambda s: flags(s), 0.5)
    m.skin("lamp", 1.9, 2.4, lambda s: (s.fill((186, 182, 168), 0.05, 0.5), s.window(0.95, 0.4, 1.3, 1.5, "glass", (92, 98, 96))), 0.7)
    m.skin("iron", 0.5, 0.5, one((70, 70, 70)), 0.3)
    m.skin("door", 1.8, 3.0, lambda s: (granite(s), s.window(0.9, 0.5, 1.2, 2.5, "door", (74, 86, 84), PALE)), 0.6)
    o = PI / 8
    walls(m, ngon(8, 4.6, o), ngon(8, 3.95, o), DEEP, 12.4, "body", low=True)
    walls(m, ngon(8, 3.95, o), ngon(8, 4.75, o), 12.0, 12.9, "crown", "012", v=1.7)
    p, q = ngon(8, 4.75, o), ngon(8, 4.2, o)
    for l, plain in (("012", False), ("3", True)):
        line, inner, solid = [], [], []
        for k in range(8):
            for t, up in ((0, 1), (0.28, 0), (0.72, 1)) if not plain else ((0, 0),):
                line.append(p[k] + (p[(k + 1) % 8] - p[k]) * t), inner.append(q[k] + (q[(k + 1) % 8] - q[k]) * t), solid.append(up)
        crenels(m, [*line, line[0]], [*inner, inner[0]], solid, 12.8, 12.9, 13.7, 14.4, "crown", "cap", l, True, 0.08)
    level(m, ngon(8, 4.3, o), 12.95, "walk")
    a = ngon(8, 2.3, o)
    walls(m, a, a, 12.9, 15.3, "lamp")
    walls(m, ngon(8, 2.9, o), ngon(8, 0.15, o), 15.1, 19.6, "slate")
    m.bar((0, 19.2, 0), (0, 21.6, 0), 0.14, "iron", "012", 3, 0.06)
    with m.at(0, 0, 4.25):
        m.box(-0.9, 0.9, DEEP, 3.0, -0.6, 0.12, "door", l="012", without="bkt")
        m.box(-1.3, 1.3, DEEP, 0.2, 0, 1.0, "cap", l="01", without="bk")
    return m


def storm_barracks():
    """Vaulted rooms of granite with a roof of slabs that no shell breaks; soldiers stand on it."""
    m = Model("storm-barracks", 512, 94)
    m.deep = 0.48
    def front(openings, w):
        def paint(s):
            granite(s, (GRANITE, WARM), 0.42, 0.8)
            for x, y, kind in openings:
                s.window(x, y, 1.05 if kind != "door" else 1.4, 1.4 if kind != "door" else 2.7, kind, (186, 184, 172) if kind != "door" else (82, 94, 94), PALE)
            s.put(s.area(-1, 0.85, 99, 1.1), PALE, 0.6)
            s.put(s.area(-1, 4.35, 99, 4.55), PALE, 0.35)
            damp(s, 1.0, 4, 0.55)
            foot(s, s.h - 1.5, 1.0)
        return paint
    H = 7.2
    m.skin("front", 16.2, H + 1.5, front([(x, 2.1, "glass") for x in (1.7, 4.2, 6.7, 9.5, 12.0, 14.5)] + [(x, 5.0, "glass") for x in (1.7, 4.2, 12.0, 14.5)] + [(8.1, 4.45, "door")], 16), 1.0)
    m.skin("side", 8.2, H + 1.5, front([(2.4, 2.1, "glass"), (5.8, 2.1, "glass"), (4.1, 5.0, "glass")], 8), 0.7)
    m.skin("walk", 16, 8, flags, 0.75)
    m.skin("cap", 4, 1.9, cap_paint, 0.6)
    house_skins(m)
    low, up = BOX(-8.1, 8.1, -4.1, 4.1), BOX(-7.9, 7.9, -3.9, 3.9)
    walls(m, low, up, DEEP, H, "front", without=(1, 3)), walls(m, low, up, DEEP, H, "side", without=(0, 2))
    level(m, up, FLOOR, "walk")
    inner = grow(up, -0.45)
    for k in range(4):
        a, b, c, d = np.array(up[k]), np.array(up[(k + 1) % 4]), inner[(k + 1) % 4], inner[k]
        quad(m, [(a[0], H, a[1]), (b[0], H, b[1]), (c[0], H, c[1]), (d[0], H, d[1])], "cap", "0123")
        quad(m, [(c[0], FLOOR, c[1]), (d[0], FLOOR, d[1]), (d[0], H, d[1]), (c[0], H, c[1])], "cap", "012", 0, 0.7)
    walls(m, grow(up, 0.22), grow(up, 0.22), 6.1, 6.35, "cap", "01"), walls(m, grow(up, 0.22), grow(up, 0.0), 6.35, 6.37, "cap", "01")
    for x in (-7.2, 7.2):
        chimney(m, x, FLOOR, 9.6, 0, 0.8, 1.6, "012")
    for x in (-5.4, 0.0, 5.4):                                              # skylights over the vaults
        m.box(x - 0.6, x + 0.6, FLOOR, FLOOR + 0.5, -0.6, 0.6, "coping", l="01", without="b", taper=0.15)
    m.box(-1.3, 1.5, DEEP, 0.2, 4.0, 5.0, "step", l="01", without="bk")
    return m


# ---------------------------------------------------------------- pieces that every style has: posts, gun towers, earth walls, ruins

def dress(m, style, wide=8.0, high=8.2, more=None):
    """The skins of one style: wall, cap (top and inner side of battlements), floor, rough (broken stone), roof."""
    wall = {"north": rubble_wall, "delta": bricks, "desert": mud, "storm": lambda s: (granite(s, (GRANITE, WARM), 0.44, 0.8), damp(s, 0.2, 4, 0.6), foot(s, s.h - 1.4, 1.0))}[style]
    m.skin("wall", wide, high, lambda s: (wall(s), more(s) if more else None), 1.0)
    m.skin("cap", 3, 2.1, {"north": cap_paint, "delta": brick_cap, "desert": mud_cap, "storm": cap_paint}[style], 0.7)
    m.skin("floor", 8, 8, {"north": turf, "delta": lambda s: flags(s, 0.8, (152, 134, 114)), "desert": packed, "storm": flags}[style], 0.7)
    m.skin("rough", 4, 3, {"north": lambda s: rubble_wall(s, 0.7), "delta": lambda s: bricks(s, None, 0.3), "desert": lambda s: mud(s, STRAWY), "storm": lambda s: granite(s, (GRANITE, PALE), 0.7, 1.2)}[style], 0.6)
    m.skin("wood", 1.2, 1.2, boards((112, 88, 64), 0.2), 0.4)
    m.skin("iron", 1.0, 1.0, one((62, 64, 64), 0.12, 0.3), 0.3)


def rim(m, style, r, count, y, l, inner=0.55):
    """Battlements around a tower whose floor is at y."""
    if style == "desert":
        ring_teeth(m, r, count, l.replace("3", ""), y0=y - 0.3, sill=y + 0.65, top=y + 1.25, tip=y + 1.9), ring_teeth(m, r, 8, "3", plain=True, y0=y - 0.3, sill=y + 0.65, top=y + 1.25, tip=y + 1.9)
        return
    for level_, n in (("0", count), ("1", count), ("2", max(5, count // 2)), ("3", 0)):
        turns, solid = ([x for k in range(n) for x in (k / n, (k + 0.62) / n)] + [1.0], [1, 0] * n) if n else ([k / 6 for k in range(7)], [0] * 6)
        ring = lambda far: [(far * np.sin(t * 2 * PI), far * np.cos(t * 2 * PI)) for t in turns]
        crenels(m, ring(r), ring(r - inner), solid, y - 0.3, y, y + (0.6 if n else 1.0), y + 1.3, "wall", "cap", level_, True, 0.1)


def post(style):
    """A small round tower for the corners of small forts; soldiers stand on it."""
    m = Model(f"{style}-post", 256, 101)
    m.deep, r = 0.5, 4.0 if style == "north" else 3.1
    dress(m, style, 2 * PI * r / 2 + 0.6, 8.2, lambda s: [slit(s, x, 3.0, 0.9) for x in (1.6, 1.6 + PI * r / 2)])
    if style == "north":
        m.skin("roof", 3.6, 1.6, copper, 0.6)
        m.skin("lime", 3.6, 2.4, lambda s: (lime(s, 0.1), [slit(s, x, 0.7, 0.8) for x in (0.6, 1.8, 3.0)]), 0.7)
    for l, n in (("0", 18), ("1", 12), ("2", 8), ("3", 6)):
        around(m, [(r + 0.7, DEEP), (r + 0.1, 3.5), (r - 0.1, FLOOR - 0.2)] if l in "01" else [(r + 0.6, DEEP), (r, FLOOR - 0.2)], n, "wall", l, 2)
        disc_floor(m, r - 0.2, FLOOR, n, "floor", l)
    rim(m, style, r + 0.12, 9 if style == "north" else 7, FLOOR, "0123")
    if style == "north":
        with m.at(0, 0, 2.4):
            around(m, [(0.85, FLOOR), (0.85, 8.9)], 6, "lime", "012"), around(m, [(1.15, 8.8), (0.1, 10.4)], 6, "roof", "0123")
    else:
        m.bar((0, FLOOR, 0), (0, 11.0, 0), 0.14, "wood", "012", 3, 0.07)
        m.skin("flag", 1.9, 1.0, one({"delta": (196, 150, 60), "desert": (62, 104, 104), "storm": (92, 104, 118)}[style], 0.08, 0.5), 0.3)
        flag(m, 0, 10.9, 0, 1.7, 0.9, "flag", "01", 0.4), flag(m, 0, 10.9, 0, 1.7, 0.9, "flag", "2", 0.4, 1)
    return m


def drum(style):
    """A great round gun tower with a smaller one on top. Soldiers and old guns stand on the ring. Its door is at the back, towards the yard."""
    m = Model(f"{style}-drum", 512, 102)
    m.deep = 0.5
    white = {"north": lambda s: lime(s), "delta": bricks, "desert": lambda s: mud(s, PLASTER), "storm": lambda s: granite(s, (GRANITE, PALE), 0.42, 0.8)}[style]
    def ports(s):
        for x in np.arange(2.6, s.w, 5.0):
            far = np.hypot(s.x - x, np.minimum(0, s.y - 2.6))
            s.put((far < 1.15) * (s.y < 4.4), PALE if style != "desert" else PLASTER, 0.8)
            a = (far < 0.8) * (s.y < 4.0)
            s.put(a, (38, 34, 32), 0.97)
            s.up -= 0.1 * a
        s.put(s.area(-1, 0.75, 999, 1.0), PALE if style != "desert" else PLASTER, 0.6)
    dress(m, style, PI * 9.7, 8.4, ports)
    m.skin("upper", PI * 4.8, 6.4, lambda s: (white(s), [s.window(x, 1.6, 0.8, 1.3, "glass", (92, 98, 96), PALE) for x in np.arange(1.9, s.w, 3.7)]), 0.9)
    m.skin("plate", 19.2, 19.2, {"north": lambda s: flags(s, 0.9, (134, 134, 128)), "delta": lambda s: flags(s, 0.9, (152, 134, 114)), "desert": packed, "storm": lambda s: flags(s, 0.9)}[style], 0.4)
    m.skin("door", 2.4, 3.4, lambda s: (white(s), s.window(1.2, 0.5, 1.6, 2.9, "door", (96, 66, 50), PALE)), 0.7)
    for l, n in (("0", 32), ("1", 22), ("2", 14), ("3", 8)):
        around(m, [(10.6, DEEP), (9.8, 3.0), (9.45, FLOOR - 0.2)] if l in "01" else [(10.5, DEEP), (9.5, FLOOR - 0.2)], n, "wall", l, 2)
        disc_floor(m, 9.0, FLOOR, n, "plate", l)
        around(m, [(4.9, FLOOR), (4.5, 12.4)], n // 2 - n // 2 % 2, "upper", l, 2)
    rim(m, style, 9.6, 16, FLOOR, "0123", 0.9)
    for k in range(6):
        a = (k + 0.5) * PI / 3
        gun(m, np.sin(a) * 7.4, FLOOR, np.cos(a) * 7.4, a, "01")
    with m.at(turn=PI):
        m.box(-1.2, 1.2, FLOOR, FLOOR + 3.3, 4.3, 5.1, "door", "cap", "01", without="bk"), m.box(-1.2, 1.2, DEEP, 3.3, 9.3, 10.2, "door", "cap", "012", without="bk")
    if style == "north":
        m.skin("roof", PI * 5.4, 6.6, copper, 0.7)
        for l, n in (("0", 20), ("1", 14), ("2", 8), ("3", 6)):
            around(m, [(5.4, 12.2), (3.0, 14.6), (0.15, 18.4)] if l in "01" else [(5.4, 12.2), (0.15, 18.4)], n, "roof", l, 2)
        m.bar((0, 18.2, 0), (0, 20.6, 0), 0.14, "iron", "012", 3, 0.06)
    elif style == "delta":
        m.skin("tiles", 12, 5.6, tiles, 0.9)
        m.skin("ridge", 0.9, 3.0, one(GLAZE, 0.1, 0.4), 0.3), m.skin("beam", 3, 3, boards((74, 48, 38), 0.4), 0.3)
        eaves(m, 5.7, 5.7, 12.2, 4.2)
        m.bar((0, 16.2, 0), (0, 18.4, 0), 0.4, "ridge", "012", 4, 0.06)
    else:
        for l, n in (("0", 16), ("1", 12), ("2", 8), ("3", 6)):
            disc_floor(m, 4.3, 12.4, n, "floor", l)
        rim(m, style, 4.75, 10, 12.4, "0123")
        m.bar((0, 12.4, 0), (0, 19.5, 0), 0.2, "wood", "012", 3, 0.1)
        m.skin("flag", 3.2, 1.3, one((206, 178, 120) if style == "desert" else (92, 104, 118), 0.08, 0.5), 0.4)
        flag(m, 0, 19.3, 0, 3.0, 1.2, "flag", "01", 0.5), flag(m, 0, 19.3, 0, 3.0, 1.2, "flag", "2", 0.5, 1)
        if style == "storm":
            gun(m, 0.6, 12.4, 1.4, 0.5, "01", 1.3)
    return m


def bank(style):
    """The face of an earth wall: 3.4 m of stone, wood or brick, and a low breastwork of earth on it. The earth behind it is the ground itself (tools/maps/forts.py)."""
    m = Model(f"{style}-bank", 256, 103)
    m.repeats, m.deep, top = True, 0.55, 3.5
    dress(m, style, 8.0, 7.0)
    green = style in ("north", "storm")
    m.skin("earth", 8, 1.6, turf if green else lambda s: packed(s, EARTH if style == "desert" else (150, 116, 90)), 0.8, True)
    section = [(0.0, top), (0.6, top + 0.8), (1.5, top + 0.85), (1.7, top - 0.4)]
    line = [(-4.3, 0.7), (-0.9, 0.7), (-0.4, 0.7), (0.4, 0.7), (0.9, 0.7), (4.3, 0.7)]
    breastwork(m, line, [0, 0, 1, 0, 0], section, top + 0.2, ("earth", "earth", "earth"), "01"), breastwork(m, [line[0], line[-1]], [0], section, top + 0.2, ("earth", "earth", "earth"), "23")
    m.face([(-4.3, top - 0.4, -1.0), (4.3, top - 0.4, -1.0), (4.3, top - 0.4, -2.7), (-4.3, top - 0.4, -2.7)], "earth", [(0, 1.6), (8, 1.6), (8, 0), (0, 0)])
    quad(m, [(4.3, -0.5, -2.7), (-4.3, -0.5, -2.7), (-4.3, top - 0.4, -2.7), (4.3, top - 0.4, -2.7)], "wall", "012")     # seen only beside a gap, where the earth is lower
    quad(m, [(-4.3, -3.4, 1.7), (4.3, -3.4, 1.7), (4.3, top, 0.8), (-4.3, top, 0.8)], "wall")
    m.box(-4.3, 4.3, top - 0.25, top + 0.05, 0.7, 1.0, "cap", l="01", without="blrk")
    for s in (-1, 1):
        q = [(s * 4.3, -3.4, 1.7), (s * 4.3, -3.4, -2.4), (s * 4.3, top - 0.2, -2.4), (s * 4.3, top + 0.5, 0.3)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "rough", "012")
    for x in (-3.0, -1.6, 1.6, 3.0):                                        # baskets of earth
        with m.at(x, top - 0.4, -1.4):
            around(m, [(0.42, 0), (0.45, 1.0)], 6, "wood", "01"), disc_floor(m, 0.44, 0.98, 6, "earth", "01")
    return m


def ruin(style):
    """8 m of wall that has come down to the height of a man in the middle. Nobody stands on it."""
    m = Model(f"{style}-ruin", 256, 104)
    m.deep = 0.5
    dress(m, style, 8.2, 8.0)
    front, back = (2.6, -3.0) if style == "north" else (1.9, -2.1)
    slope_ = 1.5 if style == "north" else 0.6
    for l, xs, ys in (("01", [-4, -3.2, -3.2, -2.1, -1.9, -1.0, -0.4, 0.9, 1.0, 2.0, 2.1, 3.0, 3.0, 4], [6.0, 5.7, 4.5, 4.2, 3.0, 2.6, 1.5, 1.2, 2.1, 2.5, 3.9, 4.1, 5.0, 5.3]), ("2", [-4, -2.2, 0.4, 2.8, 4], [6.0, 4.1, 1.7, 4.0, 5.2]), ("3", [-4, 0.4, 4], [6.0, 1.7, 5.2])):
        f = lambda y: front + slope_ * (FLOOR - y) / 8
        for (xa, ya), (xb, yb) in zip(zip(xs, ys), zip(xs[1:], ys[1:])):
            m.face([(xa, DEEP, f(DEEP)), (xb, DEEP, f(DEEP)), (xb, yb, f(yb)), (xa, ya, f(ya))], "wall", [(xa + 4, 8.0), (xb + 4, 8.0), (xb + 4, 6.5 - yb), (xa + 4, 6.5 - ya)], l)
            m.face([(xb, DEEP, back), (xa, DEEP, back), (xa, ya - 0.5, back), (xb, yb - 0.5, back)], "wall", [(4 - xb, 8.0), (4 - xa, 8.0), (4 - xa, 7.0 - ya), (4 - xb, 7.0 - yb)], l)
            m.face([(xa, ya, f(ya)), (xb, yb, f(yb)), (xb, yb - 0.5, back), (xa, ya - 0.5, back)], "rough", [(0, 3), (np.hypot(xb - xa, yb - ya), 3), (np.hypot(xb - xa, yb - ya), 0), (0, 0)] if l != "3" else [(0, 3), (3, 3), (3, 0), (0, 0)], l)
        for s, y in ((-1, ys[0]), (1, ys[-1])):
            q = [(s * 4, DEEP, f(DEEP)), (s * 4, DEEP, back), (s * 4, y - 0.5, back), (s * 4, y, f(y))]
            quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "rough", l)
    dice = np.random.default_rng(5)
    for n in range(14):                                                     # what came down lies at its feet
        size, x = dice.uniform(0.5, 1.1), dice.normal(0.5, 1.7)
        z = (front + 0.8 + dice.uniform(0, 1.6)) if n % 2 else back - 0.4 - dice.uniform(0, 1.6)
        with m.at(float(np.clip(x, -3.8, 3.8)), 0.45 * size, z, dice.uniform(0, 6), dice.uniform(-0.4, 0.4), dice.uniform(-0.4, 0.4)):
            m.box(-size * 0.8, size * 0.8, -0.8 * size, 0.1, -size * 0.55, size * 0.55, "rough", l="012" if n < 5 else "01", without="b", taper=0.1 * size)
    return m


def fall(style):
    """A great piece of wall that lies where it has fallen, its face still whole."""
    m = Model(f"{style}-fall", 256, 105)
    m.deep = 0.5
    dress(m, style, 4.6, 3.2)
    dice = np.random.default_rng(9)
    with m.at(0, 0.7, 0, 0, 0.30, 0.16):
        ring = [(-2.2, 1.2), (-0.6, 1.5), (1.3, 1.25), (2.3, 0.7), (1.8, -1.0), (0.2, -1.5), (-1.7, -1.1)]
        for l, pts in (("01", ring), ("2", ring[::2]), ("3", ring[::2])):
            low = [(x * 1.06 + dice.uniform(-0.15, 0.15), z * 1.06) for x, z in pts]
            walls(m, low, pts, -1.5, 0.75, "rough", l), level(m, pts, 0.75, "wall", l)
        m.box(-1.5, 0.3, 0.7, 1.35, -0.9, 0.5, "cap", l="01", without="b", taper=0.1)
    for n in range(9):
        size, a = dice.uniform(0.3, 0.65), dice.uniform(0, 6.28)
        with m.at(np.sin(a) * 2.6, 0.3 * size, np.cos(a) * 2.1, a, dice.uniform(-0.4, 0.4), 0.2):
            m.box(-size, size, -size, 0.3 * size, -size * 0.7, size * 0.7, "rough", l="01" if n > 3 else "012", without="b", taper=0.12 * size)
    return m


# ---------------------------------------------------------------- what stands in the courts

def fort_gun():
    m = Model("fort-gun", 256, 111)
    gun_skins(m)
    gun(m, 0, 0, 0, 0, "01", 1.15)
    m.bar((0, 0.98, -1.1), (0, 1.12, 1.7), 0.58, "iron", "23", 3, 0.36), m.box(-0.45, 0.45, 0.1, 0.8, -1.3, 0.6, "wood", l="23", without="b")
    for x in (-0.55, 0.55):
        for z in (-0.95, 0.35):
            with m.at(x, 0.36, z, PI / 2):
                m.face([(0.36 * np.cos(a), 0.36 * np.sin(a), 0.1 * np.sign(x)) for a in np.arange(4) * PI / 2], "wood", m.all_of("wood"), "01")
                m.face([(0.36 * np.cos(a), 0.36 * np.sin(a), 0.1 * np.sign(x)) for a in np.arange(4) * PI / 2 + PI / 4], "wood", m.all_of("wood"), "0")
    return m


def fort_well():
    """A round well under a little roof."""
    m = Model("fort-well", 256, 112)
    m.skin("ring", 5.6, 1.4, lambda s: (granite(s, (PALE, WARM), 0.35, 0.6), foot(s, 1.1, 0.4)), 1.0)
    m.skin("water", 1.4, 1.4, one((38, 52, 54), 0.05, 0.5, 0.2), 0.5)
    m.skin("wood", 1.2, 1.2, boards((112, 88, 64), 0.2), 0.5)
    m.skin("roof", 3.4, 1.8, boards((104, 88, 72), 0.3), 0.8)
    for l, n in (("0", 14), ("1", 10), ("2", 7), ("3", 5)):
        around(m, [(1.5, -0.4), (1.45, 0.95)], n, "ring", l), around(m, [(1.45, 0.95), (1.05, 0.98)], n, "ring", l), around(m, [(1.05, 0.98), (1.05, 0.4)][::1], n, "ring", l) if l in "01" else None
        disc_floor(m, 1.1, 0.5 if l in "01" else 0.97, n, "water", l)
    for s in (-1, 1):
        m.bar((s * 1.3, 0.8, 0), (s * 1.3, 3.0, 0), 0.18, "wood", "012", 3)
        q = [(-1.7, 2.5, s * 1.3), (1.7, 2.5, s * 1.3), (1.7, 3.4, 0), (-1.7, 3.4, 0)]
        quad(m, q if s > 0 else [q[1], q[0], q[3], q[2]], "roof")
    m.bar((-1.3, 2.2, 0), (1.3, 2.2, 0), 0.22, "wood", "01", 5), m.bar((0.1, 2.2, 0), (0.1, 1.0, 0), 0.05, "wood", "01", 2)
    return m


def fort_stores():
    """Boxes and barrels under a cloth."""
    m = Model("fort-stores", 256, 113)
    m.skin("cloth", 5.2, 4.6, lambda s: (s.fill((122, 118, 86), 0.08, 0.8), s.times(1 + 0.12 * s.noise(0.6)), s.streaks(0, 9, 0.5, 3, 0.4), [s.put(s.area(x, -1, x + 0.06, 9), (92, 84, 66), 0.8) for x in (1.2, 2.6, 4.0)]), 0.8)
    m.skin("box", 1.6, 1.2, lambda s: (boards((150, 120, 82), 0.2, True)(s), s.put(np.maximum(s.area(-1, -1, 0.12, 9), s.area(1.48, -1, 9, 9)), (112, 88, 60), 0.8)), 0.7)
    m.skin("barrel", 2.4, 1.0, lambda s: (boards((120, 88, 60), 0.18)(s), [s.put(s.area(-1, y, 9, y + 0.08), (66, 62, 58), 0.9) for y in (0.12, 0.45, 0.8)]), 0.6)
    a, b, c = np.linspace(-2.6, 2.4, 6), np.linspace(-1.4, 1.4, 6), [0.1, 1.45, 1.75, 1.6, 1.35, 0.1]
    for l, k in (("01", 1), ("23", 5)):
        xs = a[::k]
        zs, hs = (b, c) if k == 1 else (b[[0, 1, 4, 5]], [0.1, 1.5, 1.4, 0.1])
        p = np.stack([np.stack([np.full(len(zs), x + 0.06 * np.sin(n * 2.1)), np.array(hs) * (1 + 0.10 * np.sin(n * 1.7)), zs], 1) for n, x in enumerate(xs)])
        m.grid(p, "cloth", l)
    m.box(-2.5, 2.3, 0, 1.25, -1.1, 1.1, "box", l="012", without="bt")
    for x, z, y, t in ((2.0, 1.75, 0, 0.3), (-1.0, 1.95, 0, -0.2), (-1.0, 1.95, 1.0, 0.25)):
        with m.at(x, y, z, t):
            m.box(-0.6, 0.6, 0, 1.0, -0.5, 0.5, "box", l="01" if y else "012", without="b")
    for x, z in ((0.6, 1.8), (2.95, 0.3), (2.9, -0.7)):
        with m.at(x, 0, z):
            around(m, [(0.36, 0), (0.44, 0.5), (0.36, 1.0)], 7, "barrel", "01"), disc_floor(m, 0.36, 0.98, 7, "box", "01")
    return m


def fort_mast():
    """A signal mast with a yard, plain flags and a small platform."""
    m = Model("fort-mast", 256, 114)
    m.skin("pole", 0.9, 9, one((214, 206, 188), 0.05, 0.6), 0.6)
    m.skin("stone", 2.4, 2.4, lambda s: granite(s, (PALE, WARM), 0.4, 0.8), 0.6)
    m.skin("red", 1.6, 1.0, one((176, 74, 52), 0.08, 0.4), 0.6), m.skin("pale", 1.6, 1.0, one((224, 214, 186), 0.08, 0.4), 0.6)
    m.box(-1.1, 1.1, -0.8, 0.8, -1.1, 1.1, "stone", l="0123", taper=0.12)
    m.bar((0, 0.8, 0), (0, 18.5, 0), 0.42, "pole", "012", 5, 0.16), m.bar((0, 0.8, 0), (0, 18.5, 0), 0.5, "pole", "3", 3, 0.24)
    m.bar((-3.2, 13.5, 0), (3.2, 13.5, 0), 0.2, "pole", "012", 3)
    for s in (-1, 1):
        m.bar((s * 3.1, 13.5, 0), (0, 17.6, 0), 0.05, "pole", "01", 2)
        for t in (0, PI / 2):
            m.bar((s * np.cos(t) * 2.6, 0, s * np.sin(t) * 2.6), (0, 12.6, 0), 0.05, "pole", "01", 2)
    for x, y, panel in ((-2.8, 13.3, "red"), (-2.8, 11.9, "pale"), (2.0, 13.3, "pale")):
        flag(m, x, y, 0, 1.5, 1.0, panel, "01", 0.3), flag(m, x, y, 0, 1.5, 1.0, panel, "2", 0.3, 1)
    return m


def delta_house():
    """A house of the walled city: whitewashed walls under grey tiles."""
    m = Model("delta-house", 256, 121)
    m.deep = 0.48
    W, D, eave, ridge = 4.2, 3.1, 4.0, 6.6
    def wall(openings):
        return lambda s: (s.fill((198, 188, 164), 0.06, 1.2), s.put(np.clip(s.rough(1.0, 5) - 0.3, 0, 1), (150, 132, 108), 0.6), s.streaks(0, 99, 0, 2.5, 0.4), foot(s, s.h - 0.8, 0.9, (110, 104, 80)), [s.window(x, 1.2, 1.0 if k != "door" else 1.5, 1.2 if k != "door" else 2.6, k, (104, 56, 42)) for x, k in openings])
    m.skin("front", 2 * W, eave + 0.8, wall([(1.5, "half"), (4.2, "door"), (6.9, "half")]), 1.0)
    m.skin("side", 2 * D, ridge + 0.8, wall([(3.1, "shut")]), 0.8)
    m.skin("tiles", 9.6, 4.8, lambda s: tiles(s, (108, 108, 104), (86, 84, 78), 0.7), 1.0)
    m.skin("ridge", 0.9, 3.0, one((84, 82, 78), 0.1, 0.4), 0.3)
    m.wall(-W, W, -0.8, eave, D, "front")
    quad(m, [(W, -0.8, -D), (-W, -0.8, -D), (-W, eave, -D), (W, eave, -D)], "front")
    saddle(m, -W, W, D, eave, ridge, "tiles", "side", over=0.55, floor=-0.8)
    m.bar((-W - 0.6, ridge + 0.08, 0), (W + 0.6, ridge + 0.08, 0), 0.4, "ridge", "012", 4)
    quad(m, [(-W, 2.7, D + 1.7), (W, 2.7, D + 1.7), (W, 3.5, D), (-W, 3.5, D)], "tiles", "012")
    for x in (-W + 0.2, -1.3, 1.3, W - 0.2):
        m.bar((x, -0.5, D + 1.55), (x, 2.75, D + 1.55), 0.18, "ridge", "01", 3)
    return m


def delta_store():
    """A long store for rice and powder: few windows, a roof of old brown tiles with a vent on top."""
    m = Model("delta-store", 256, 122)
    m.deep = 0.48
    delta_skins(m, 15.4, 5.6, base=4.4, roof=None)
    m.skin("front", 15.4, 5.6, lambda s: (bricks(s, 4.4), [s.window(x, 1.5, 1.9, 3.2, "door", (96, 62, 46), (166, 154, 130)) for x in (3.4, 7.7, 12.0)]), 1.0)
    m.skin("tiles", 16.4, 5.0, lambda s: tiles(s, (126, 98, 74), (96, 82, 66), 0.75), 1.0)
    m.skin("ridge", 0.9, 3.0, one((92, 80, 66), 0.1, 0.4), 0.3)
    m.wall(-7.7, 7.7, -0.9, 4.7, 3.1, "front")
    quad(m, [(7.7, -0.9, -3.1), (-7.7, -0.9, -3.1), (-7.7, 4.7, -3.1), (7.7, 4.7, -3.1)], "brick")
    saddle(m, -7.7, 7.7, 3.1, 4.7, 7.4, "tiles", "brick", over=0.45, floor=-0.9)
    m.bar((-8.1, 7.46, 0), (8.1, 7.46, 0), 0.36, "ridge", "012", 4)
    for x in (-4.0, 4.0):
        m.box(x - 0.8, x + 0.8, 7.0, 8.0, -0.6, 0.6, "cap", l="01", without="b"), m.box(x - 1.1, x + 1.1, 8.0, 8.2, -0.9, 0.9, "ridge", l="01")
    return m


MODELS = {f.__name__.replace("_", "-"): f for f in (north_wall, north_bastion, north_gate, north_breach, north_citadel, north_watch, north_barracks, delta_wall, delta_tower, delta_gate, delta_breach, delta_citadel, delta_watch, delta_barracks,
                                                    desert_wall, desert_tower, desert_gate, desert_breach, desert_keep, desert_watch, desert_barracks, storm_breach, storm_battery, storm_watch, storm_barracks, fort_gun, fort_well, fort_stores, fort_mast, delta_house, delta_store)}


# ---------------------------------------------------------------- the old shipyard

def lattice(m, a, b, wide, panel, steps, l="01", thick=0.16):
    """A beam of four rails with slanting bars between them, from a to b. From far away it is one bar for each rail."""
    a, b = np.array(a, float), np.array(b, float)
    ahead = (b - a) / np.linalg.norm(b - a)
    side = np.cross(ahead, [0, 1, 0] if abs(ahead[1]) < 0.9 else [1, 0, 0])
    side /= np.linalg.norm(side)
    up = np.cross(side, ahead)
    ends = [side * i * wide / 2 + up * j * wide / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for q in ends:
        m.bar(tuple(a + q), tuple(b + q), thick, panel, "0123", 3)
    for n in range(steps):
        p, q = a + (b - a) * n / steps, a + (b - a) * (n + 1) / steps
        for k in range(4):
            one_, two = ends[k], ends[(k + 1) % 4]
            m.bar(tuple(p + (one_ if n % 2 else two)), tuple(q + (two if n % 2 else one_)), thick * 0.6, panel, l, 2)


def yard_crane():
    """A slewing crane on a riveted tower, rusty, with its hut, a counterweight and the hook still hanging."""
    m = Model("yard-crane", 256, 141)
    m.skin("rust", 1.2, 6, one((128, 74, 48), 0.20, 0.5), 0.8), m.skin("hut", 3.0, 2.6, lambda s: (boards((92, 104, 104), 0.3)(s), s.window(1.5, 1.1, 1.5, 0.9, "glass", (60, 62, 60), (60, 62, 60))), 0.8)
    m.skin("stone", 4, 3, lambda s: granite(s, (PALE, WARM), 0.6, 1.0), 0.6), m.skin("weight", 3, 2, one((104, 100, 94), 0.12, 0.6), 0.6), m.skin("tin", 3, 3, one((82, 66, 56), 0.16, 0.5), 0.6)
    m.box(-3.4, 3.4, DEEP, 1.0, -3.4, 3.4, "stone", l="0123", taper=0.3)
    for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        m.bar((x * 2.7, 1.0, z * 2.7), (x * 1.5, 17, z * 1.5), 0.42, "rust", "0123", 4)
    for n in range(4):
        y0, y1 = 1 + 4 * n, 5 + 4 * n
        w0, w1 = 2.7 - 1.2 * n / 4, 2.7 - 1.2 * (n + 1) / 4
        for t in range(4):
            c, k = np.cos(t * PI / 2), np.sin(t * PI / 2)
            spin = lambda u, v: (u * c - v * k, u * k + v * c)
            for sign in (-1, 1):
                (ax, az), (bx, bz) = spin(sign * w0, w0), spin(-sign * w1, w1)
                m.bar((ax, y0, az), (bx, y1, bz), 0.18, "rust", "012" if sign > 0 else "01", 2)
            (ax, az), (bx, bz) = spin(-w1, w1), spin(w1, w1)
            m.bar((ax, y1, az), (bx, y1, bz), 0.24, "rust", "01", 3)
    m.turned([(2.3, 17.0), (2.3, 17.8)], 10, "tin", "0123"), m.lid(2.3, 17.8, 10, "tin", "0123")
    m.box(-1.6, 1.6, 17.8, 20.6, -2.2, 1.6, "hut", "tin", l="0123")
    lattice(m, (0, 20.0, 1.4), (0, 23.5, 19.0), 1.5, "rust", 9)
    lattice(m, (0, 20.0, -2.0), (0, 20.6, -8.0), 1.7, "rust", 3)
    m.box(-1.5, 1.5, 18.6, 21.0, -9.4, -6.8, "weight", l="0123", without="")
    lattice(m, (0, 20.6, -0.4), (0, 25.4, -0.4), 1.2, "rust", 2)
    for x in (-0.6, 0.6):
        m.bar((x, 25.4, -0.4), (x, 24.2, 18.6), 0.10, "rust", "012", 2), m.bar((x, 25.4, -0.4), (x, 21.3, -8.0), 0.10, "rust", "012", 2)
    m.bar((0, 23.0, 18.2), (0, 9.0, 18.2), 0.10, "rust", "012", 2), m.box(-0.4, 0.4, 8.0, 9.0, 17.8, 18.6, "tin", l="012", without="")
    return m


def yard_hull():
    """A wooden ship that was never finished: keel and ribs on the slipway, planks as far as somebody got, and the staging beside it."""
    m = Model("yard-hull", 512, 142)
    m.skin("rib", 1.0, 5, one((158, 124, 84), 0.16, 0.5), 0.7), m.skin("plank", 30, 6, lambda s: (boards((150, 112, 74), 0.34, True)(s), s.streaks(0, 30, 0.4, 4, 0.25)), 0.55), m.skin("deck", 24, 7, boards((176, 154, 118), 0.3, True), 0.5)
    m.skin("beam", 1.2, 6, one((116, 96, 74), 0.14, 0.5), 0.6), m.skin("stone", 8, 3, lambda s: granite(s, (PALE, WARM), 0.6, 1.2), 0.5)
    long, wide, deep = 19.0, 4.6, 5.6
    half = lambda t: wide * (1 - abs(t) ** 2.6) ** 0.62                           # t from -1 at the stern to 1 at the bow
    keel = lambda t: 1.5 + 0.9 * max(0, abs(t) - 0.72) / 0.28 * (2.6 if t > 0 else 1.4)
    rail = lambda t: 1.5 + deep + 1.3 * t * t
    def rib(t, s):
        """Points from the keel up to the rail on side s."""
        return [(s * half(t) * np.sin(a) ** 0.72, keel(t) + (rail(t) - keel(t)) * (1 - np.cos(a)) ** 0.85, t * long) for a in np.linspace(0.06, PI / 2, 6)]
    for n, t in enumerate(np.linspace(-0.94, 0.94, 23)):
        for s in (-1, 1):
            line = rib(t, s)
            for a, b in zip(line, line[1:]):
                m.bar(a, b, 0.34, "rib", "0123" if n % 3 == 0 else "012" if n % 3 == 1 else "01", 3)
        if n % 3 == 1 and t < 0.6:
            m.bar((-half(t), rail(t) - 0.8, t * long), (half(t), rail(t) - 0.8, t * long), 0.3, "beam", "012", 3)
    ts = np.linspace(-0.97, 0.97, 24)
    for a, b in zip(ts, ts[1:]):
        m.bar((0, keel(a), a * long), (0, keel(b), b * long), 0.5, "beam", "0123", 4)
    m.bar((0, keel(0.97), 0.97 * long), (0, rail(1) + 1.6, long * 1.10), 0.44, "beam", "0123", 4), m.bar((0, keel(-0.97), -0.97 * long), (0, rail(-1) + 0.4, -long * 1.03), 0.44, "beam", "0123", 4)
    for s, upto, till in ((-1, 5, 14), (1, 3, 20)):                             # planks from below, and further on one side
        t = np.linspace(-0.94, 0.94, 23)[1:till]
        p = np.array([rib(q, s)[:upto] for q in t]) * [1.03, 1, 1]
        for flip in (False, True):
            q = p[:, ::-1] if (s > 0) == flip else p
            m.grid(q if not flip else q, "plank", "0123")
    p = [(-half(q) * 0.94, half(q) * 0.94, rail(q) - 0.6, q * long) for q in np.linspace(-0.9, -0.2, 6)]
    for (a0, a1, ay, az), (b0, b1, by, bz) in zip(p, p[1:]):                     # a piece of the deck, at the stern
        m.face([(b0, by, bz), (b1, by, bz), (a1, ay, az), (a0, ay, az)], "deck", [(3, 3), (3 + b1 - b0 if b1 - b0 < 20 else 20, 3), (3 + a1 - a0, 0.2), (3, 0.2)], "0123")
    for n, z in enumerate(np.linspace(-15, 15, 7)):                              # blocks under the keel, and props
        m.box(-0.7, 0.7, DEEP, 1.4, z - 0.4, z + 0.4, "beam", l="012")
        for s in (-1, 1):
            t = z / long
            m.bar((s * 7.4, 0, z), (s * half(t) * 0.97, keel(t) + 3.6, z), 0.26, "beam", "012", 3)
    for s in (-1, 1):                                                           # staging
        for z in np.linspace(-14, 14, 6):
            m.bar((s * 6.2, 0, z), (s * 6.2, 6.6, z), 0.2, "beam", "012", 3)
        for y in (2.9, 5.6):
            m.box(s * 6.2 - 0.7, s * 6.2 + 0.7, y, y + 0.14, -14.6, 14.6, "deck", l="0123", without="")
    for s in (-1, 1):
        m.box(s * 2.2 - 0.35, s * 2.2 + 0.35, DEEP, 0.35, -20.5, 20.5, "beam", l="0123")
    return m


def yard_shed():
    """The long hall of the boat builders: red planks on a brick foot, big doors at the end, a roof of slates with a row of skylights."""
    m = Model("yard-shed", 512, 143)
    brick = lambda s: s.bricks(s.area(-1, s.h - 1.6, 99, 99), (138, 80, 62))
    def long(s):
        planks((122, 52, 40))(s), brick(s)
        for x in np.arange(2.0, 23, 3.4):
            s.window(x, 1.6, 1.7, 1.5, "glass", (212, 206, 190), (212, 206, 190))
    def gable(s):
        planks((122, 52, 40))(s), brick(s)
        s.put(s.area(3.2, 5.2, 10.8, 99), (66, 58, 50), 0.96), s.put(s.area(6.9, 5.2, 7.1, 99), (30, 28, 26), 0.8)
        s.window(7, 2.6, 2.4, 1.4, "glass", (212, 206, 190), (212, 206, 190))
    m.skin("long", 24, 6.4, long, 0.9), m.skin("gable", 14, 11.6, gable, 0.8)
    m.skin("roof", 25, 9.0, lambda s: (slates(s, new=5, north=0.3), [s.window(x, 3.4, 2.2, 1.6, "glass", (70, 72, 74), (70, 72, 74)) for x in np.arange(3, 24, 4.6)]), 0.8)
    m.skin("cap", 1.6, 0.8, one((92, 92, 92), 0.1, 0.4), 0.4)
    m.wall(-12, 12, DEEP, 4.9, 7, "long")
    span(m, (12, -7), (-12, -7), DEEP, 4.9, "long")
    saddle(m, -12, 12, 7, 4.9, 10.1, "roof", "gable", over=0.5, floor=DEEP)
    m.bar((-12.5, 10.15, 0), (12.5, 10.15, 0), 0.3, "cap", "012", 4)
    return m


def ash_columns():
    """Lava that cooled into six-sided columns: a group of them, highest at the back, broken off like steps towards the front."""
    m, dice = Model("ash-columns", 256, 71), np.random.default_rng(71)
    def side(s):
        s.put(s.area(-1, -1, 99, 99), (70, 66, 64), 1.0)
        for x in np.arange(0.0, s.w, 0.92):                             # one column after the other, with cracks across
            s.put(s.area(x, -1, x + 0.10, 99), (30, 28, 28), 0.9), s.put(s.area(x + 0.12, -1, x + 0.36, 99), (104, 98, 92), 0.55)
            for y in np.arange(dice.uniform(0.3, 1.2), s.h, 1.7):
                s.put(s.area(x, y, x + 0.92, y + 0.07), (38, 36, 35), 0.8)
        s.put(s.area(-1, -1, 99, 0.35), (112, 116, 58), 0.55)
    def top(s):
        s.put(s.area(-1, -1, 99, 99), (84, 79, 75), 1.0), s.put(s.area(-1, 0.9, 99, 99), (100, 96, 72), 0.4)
    m.skin("side", 5.6, 12.0, side, 0.9), m.skin("top", 2.0, 2.0, top, 0.9)
    size = 0.96
    for row in range(-3, 4):
        for n in range(-5, 6):
            x, z = (n + 0.5 * (row % 2)) * size * np.sqrt(3), row * size * 1.5
            if (x / 8.2) ** 2 + (z / 4.6) ** 2 > dice.uniform(0.75, 1.1):
                continue
            high = max(0.4, 8.6 - 1.25 * (row + 3) - 0.075 * (x - 1.5) ** 2 + dice.uniform(-1.3, 1.3))
            for l, sides in (("01", 6), ("2", 4)):
                if l == "2" and (n + row) % 2:
                    continue
                line = ngon(sides, size * (1.0 if sides == 6 else 1.35)) + (x, z)
                walls(m, line, line, DEEP, high, "side", l)
                level(m, line, high, "top", l)
    for x0, x1, high in ((-6.5, -2.2, 4.2), (-2.2, 3.4, 7.0), (3.4, 7.0, 4.4)):
        line = [(x0, 2.6), (x1, 2.6), (x1, -4.2), (x0, -4.2)]
        walls(m, line, line, DEEP, high, "side", "3"), level(m, line, high, "top", "3")
    return m


# ---------------------------------------------------------------- the pieces of the north in other paint

# wood: what was red wood, when it is not a roof; then glass stays glass, because the game lights at night what is dark and bluish on a wall.
# glass: the pieces with windows, where "wood" is not given.
# wall: the light parts of stone. bare: its dark parts, and how much. grass: the turf. tile: roofs of copper and red wood.
LIME = dict(glass=("barracks", "citadel", "gate"), wall=(0.93, 0.89, 0.79), low=0.30, bare=(0.60, 0.50, 0.37), much=0.45, grass=(0.44, 0.53, 0.26), tile=(0.70, 0.38, 0.25))
BRICKS = dict(wall=(0.50, 0.29, 0.215), low=0.20, bare=(0.36, 0.24, 0.20), much=0.60, grass=(0.54, 0.43, 0.24), tile=(0.30, 0.33, 0.36), wood=(0.33, 0.26, 0.22))

ASH = dict(wall=(0.36, 0.33, 0.30), low=0.16, bare=(0.24, 0.21, 0.19), much=0.60, grass=(0.45, 0.53, 0.18), tile=(0.50, 0.21, 0.13), wood=(0.52, 0.42, 0.30))


def dyed(name, old, look=LIME):
    """
    The same piece of the north elsewhere. Only the painting changes. LIME, for a warm sea: grey stone becomes lime wash that peels off coral
    stone, the turf is green, and copper and red wood become fired tiles. BRICKS, for the old shipyard: brick, dry grass and slate. ASH, for a volcano: black lava stone, bright moss and rusty iron roofs.
    """
    def make():
        m = (old() if callable(old) else old)
        m.name, plain = name, m.paint
        def paint():
            colour, detail, where = plain()
            c = np.asarray(colour, float) / 255
            light = c @ [0.30, 0.59, 0.11]
            r, g, b = c[..., 0], c[..., 1], c[..., 2]
            strong = (c.max(-1) - c.min(-1)) / np.maximum(c.max(-1), 0.02)
            clip = lambda x: np.clip(x, 0, 1)[..., None]
            grass, copper, red = clip((g - np.maximum(r, b * 1.12)) * 22) * clip((strong - 0.16) * 9), clip((np.minimum(g, b * 1.06) - r * 1.12) * 14) * clip((strong - 0.16) * 9), clip((r - g * 1.32) * 14)
            white = np.array(look["wall"]) * (look["low"] + 1.02 * np.clip(light * 1.35, 0, 1) ** 0.62)[..., None]
            bare = clip((0.36 - light) * 5)                                 # what was dark is the stone below, sand coloured with holes
            wall = white * (1 - look["much"] * bare) + np.array(look["bare"]) * (0.45 + 1.1 * light)[..., None] * look["much"] * bare
            out = wall * (1 - grass) + np.array(look["grass"]) * (0.35 + 1.30 * light)[..., None] * grass
            tile = np.array(look["tile"]) * (0.45 + 1.05 * light)[..., None]
            fired = np.maximum(copper, 0.55 * red)
            for panel in {"roof", "copper"} & set(where):
                x, y, wide, high = (int(v) for v in where[panel])
                fired[max(0, y - 3):y + high + 3, max(0, x - 3):x + wide + 3] = 1.0
            if "wood" in look:
                timber = clip((r - g * 1.32) * 14) * (1 - fired)
                fired = np.maximum(copper, fired * (fired > 0.99))
                out = out * (1 - timber) + np.array(look["wood"]) * (0.45 + 1.05 * light)[..., None] * timber
            out = out * (1 - fired) + tile * fired
            if "wood" in look or name.endswith(look.get("glass", ("-",))):  # the same test as in scenery.gdshader
                q = c ** 2.2
                pane = ((q[..., 2] / np.maximum(q[..., 0], 0.004) > 0.84) & (q @ [0.3, 0.6, 0.1] < 0.20) & (q @ [0.3, 0.6, 0.1] > 0.016) & (strong < 0.4))[..., None] & (fired < 0.5)
                there = np.zeros(pane.shape, bool)
                for panel in {"front", "back", "gable", "long", "short", "tower", "dormer", "lantern", "room", "upper"} & set(where):
                    x, y, wide, high = (int(v) for v in where[panel])
                    there[y:y + high, x:x + wide] = True
                pane &= there
                out = np.where(pane, c, out)
            return np.clip(out, 0, 1) * 255, detail, where
        m.paint = paint
        return m
    return make


def painted(style, look):
    out = {f"{style}-{f.__name__[6:]}": dyed(f"{style}-{f.__name__[6:]}", f, look) for f in (north_wall, north_bastion, north_gate, north_breach, north_citadel, north_watch, north_barracks)}
    return out | {f"{style}-{f.__name__}": dyed(f"{style}-{f.__name__}", lambda f=f: f("north"), look) for f in (post, drum, bank, ruin, fall)}


MODELS |= {f"{style}-{f.__name__}": (lambda f=f, style=style: f(style)) for style in ("north", "delta", "desert", "storm") for f in (post, drum, bank, ruin, fall)} | painted("coral", LIME) | painted("yard", BRICKS) | painted("ash", ASH) | {"ash-columns": ash_columns, "yard-crane": yard_crane, "yard-hull": yard_hull, "yard-shed": yard_shed}

if __name__ == "__main__":
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument("names", nargs="*", default=list(MODELS))
    ask.add_argument("--sheet"), ask.add_argument("--level", type=int, default=1), ask.add_argument("--only-sheet", action="store_true"), ask.add_argument("--measure", action="store_true")
    asked = ask.parse_args()
    if not asked.only_sheet and not asked.measure:
        for one_name in asked.names:
            MODELS[one_name]().write()
        write_import_settings()
    if asked.measure:
        for one_name in asked.names:
            measure(one_name)
    if asked.sheet:
        sheet(asked.names, asked.sheet, asked.level)
