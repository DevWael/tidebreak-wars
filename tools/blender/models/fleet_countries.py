"""The ten great ships that one country has for itself, and the small things that they leave behind or send out. Each has one idea that is as large as the ship:
Beeline is an arrow around a line of light, Seawall a rampart of shields around a ball, Black Ice a crown of crystals, Ninelink a dragon, Noonday a mirror on a barque,
Lenj a dhow under a great sail, Saltkeep a castle of salt that glows, Hearthlight a fire between two hands, Night Net a bat with nets for wings, Ricochet a dart on foils."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import details as d  # noqa: E402
import naval as n  # noqa: E402
import paints  # noqa: E402
import soviet as so  # noqa: E402, F401  its paints: ember, melt, brick
from kit import Forge  # noqa: E402
from make_models import UP, lattice, lines, noise, smooth, unit  # noqa: E402

TURN = 2 * np.pi
V = lambda *p: np.array(p, float)


# ---- Paint. What keeps its own colour under every coat has one channel below 0.235, or is far more red than blue. ----

def ice(s):
    """Old ice: deep green-blue at the root, white where the light comes through. Every face of a crystal has a tone of its own."""
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)
    face = 0.5 + 0.5 * np.sin(s.N[0] * 9.1 + s.N[2] * 6.7 + s.N[1] * 3.3)
    vein = smooth(0.07, 0.0, np.abs(noise(s.P, 0.9, 401) - 0.5))
    light = np.clip(0.05 + 0.75 * up * (0.35 + 0.65 * face) + 0.30 * face + 0.22 * vein, 0, 1)[..., None]
    deep, clear, white = V(0.02, 0.27, 0.35), V(0.20, 0.76, 0.82), V(0.80, 0.97, 1.0)
    colour = np.where(light < 0.55, deep + (clear - deep) * light / 0.55, clear + (white - clear) * (light - 0.55) / 0.45)
    return colour, 0.14, 0.0, 0.02 + 0.13 * light[..., 0] ** 2, 0


def coldpit(s):
    """What lies under the ice: dark water with light far below."""
    swirl = noise(s.P * [1, 1, 1], 0.7, 417)
    hot = smooth(0.50, 0.72, swirl)[..., None]
    return V(0.02, 0.20, 0.27) * (1 - hot) + V(0.16, 0.82, 0.86) * hot, 0.3, 0.0, 0.08 + 0.26 * hot[..., 0], 0


def rime(s):
    """Snow and frost, white with a breath of blue."""
    return np.array([0.86, 0.93, 0.96]) * (0.86 + 0.18 * noise(s.P, 0.35, 402))[..., None], 0.75, 0.0, 0.03, 0.02 * noise(s.P, 0.2, 403)


def blackhull(s):
    """Dark plates with frost in the seams."""
    seam = np.maximum(lines(s.P[..., 1], 0.72, 0.035), lines(s.P[..., 2], 2.2, 0.035))
    return V(0.115, 0.135, 0.150) * (0.80 + 0.45 * noise(s.P, 1.1, 404) - 0.35 * seam)[..., None], 0.55, 0.3, 0, -0.01 * seam


def night(s):
    """Black paint that swallows light."""
    return V(0.075, 0.088, 0.085) * (0.80 + 0.45 * noise(s.P, 1.4, 405))[..., None], 0.85, 0.1, 0, 0


def netting(s):
    """A net of green cord over black water: seen from far above it is a grey-green veil."""
    a, b, size = s.a + s.b, s.a - s.b, 0.46
    cord = np.maximum(lines(a, size, 0.075), lines(b, size, 0.075))
    knot = smooth(0.14, 0.05, np.hypot((a / size + 0.5) % 1 - 0.5, (b / size + 0.5) % 1 - 0.5) * size)
    return V(0.045, 0.060, 0.055) + np.maximum(cord, knot)[..., None] * V(0.17, 0.46, 0.27), 0.9, 0.0, 0, 0.02 * cord


def salt(s):
    """Blocks of rose salt. A lamp stands behind the wall, and the thin places let it through."""
    row = np.floor(s.P[..., 1] / 0.62)
    wide = 1.35
    along = np.where(np.abs(s.N[0]) > np.abs(s.N[2]), s.P[..., 2], s.P[..., 0]) + (row % 2) * wide / 2
    tone = lattice(np.stack([row, np.floor(along / wide), np.sign(s.N[0] + 0.3 * s.N[2])], -1), 406)
    seam = np.maximum(lines(s.P[..., 1], 0.62, 0.04), lines(along, wide, 0.04)) * (np.abs(s.N[1]) < 0.7)
    vein = noise(s.P * [1, 1.6, 1], 0.8, 407)
    warm = np.clip(1.5 * tone * vein - 0.18, 0, 1) * (1 - seam)
    colour = V(0.99, 0.735, 0.585) * (0.76 + 0.20 * tone + 0.26 * vein)[..., None]
    colour = colour * (1 - 0.5 * warm[..., None]) + V(1.0, 0.56, 0.36) * 0.5 * warm[..., None]
    return colour * (1 - 0.34 * seam)[..., None], 0.55, 0.0, 0.08 + 0.17 * warm, -0.02 * seam


def saltcap(s):
    """Salt seen from above: dry, nearly white, and warm enough to stay salt under the coat of Pakistan."""
    return V(0.99, 0.82, 0.62) * (0.86 + 0.22 * noise(s.P, 0.9, 408))[..., None], 0.8, 0.0, 0.03, 0


def gold(s):
    """Sheets of gold, a little darker in their joints."""
    return V(0.93, 0.69, 0.16) * (0.78 + 0.34 * noise(s.P, 0.5, 409))[..., None], 0.30, 0.7, 0.03, 0


def sunglass(s):
    """Mirrors of gold in six-sided tiles, each turned a little differently to the sky."""
    size = 0.62
    x, y = s.P[..., 0] / size, s.P[..., 1] / size / 0.866
    row = np.floor(y)
    cell = np.floor(x + (row % 2) * 0.5)
    shine = lattice(np.stack([cell, row, row * 0], -1), 410)
    edge = np.maximum(smooth(0.42, 0.47, np.abs((x + (row % 2) * 0.5) % 1 - 0.5)), smooth(0.42, 0.47, np.abs(y % 1 - 0.5)))
    colour = V(0.95, 0.62, 0.10) * (1 - shine[..., None]) + V(1.0, 0.94, 0.52) * shine[..., None]
    return colour * (1 - 0.55 * edge)[..., None], 0.12, 0.8, (0.10 + 0.22 * shine ** 2) * (1 - edge), 0


def reed(s):
    """Bundles of reed, bound every few steps."""
    stem = 0.5 + 0.5 * np.cos(s.P[..., 1] * TURN / 0.17)
    band = lines(s.P[..., 2], 1.9, 0.16)
    colour = V(0.82, 0.62, 0.23) * (0.66 + 0.34 * stem + 0.16 * noise(s.P * [1, 1, 0.3], 0.6, 411))[..., None]
    return colour * (1 - band)[..., None] + V(0.13, 0.36, 0.34) * band[..., None], 0.85, 0.05, 0, 0.012 * stem


def oldwood(s):
    """Oiled planks of a dhow, with black seams."""
    seam = np.maximum(lines(s.P[..., 1], 0.30, 0.028), lines(s.P[..., 2] + 1.3 * np.floor(s.P[..., 1] / 0.30), 3.9, 0.03))
    tone = lattice(np.stack([np.floor(s.P[..., 1] / 0.30), np.floor((s.P[..., 2] + 1.3 * np.floor(s.P[..., 1] / 0.30)) / 3.9), np.sign(s.P[..., 0])], -1), 412)
    return V(0.56, 0.335, 0.155) * (0.74 + 0.34 * tone + 0.22 * (noise(s.P * [1, 1, 0.2], 0.5, 413) - 0.5))[..., None] * (1 - 0.45 * seam)[..., None], 0.7, 0.0, 0, -0.012 * seam


def turquoise(s):
    """Glazed tiles: stars of eight points, white on turquoise. A pattern of craftsmen, no sign."""
    size = 0.62
    a, b = (s.a / size) % 1 - 0.5, (s.b / size) % 1 - 0.5
    star = np.minimum(np.maximum(np.abs(a), np.abs(b)), (np.abs(a) + np.abs(b)) * 0.7071)
    line = smooth(0.05, 0.02, np.abs(star - 0.30))[..., None]
    fill = smooth(0.17, 0.14, star)[..., None]
    colour = V(0.06, 0.56, 0.50) * (0.85 + 0.25 * noise(s.P, 0.4, 414))[..., None]
    return colour * (1 - line) * (1 - fill) + V(0.95, 0.86, 0.58) * line + V(0.90, 0.66, 0.16) * fill * (1 - line), 0.25, 0.1, 0, 0


def firebrick(s):
    """The bricks around a fire."""
    row = np.floor(s.P[..., 1] / 0.24)
    turn = np.arctan2(s.P[..., 0], s.P[..., 2]) * 3.0 + (row % 2) * 0.28
    seam = np.maximum(lines(s.P[..., 1], 0.24, 0.028), lines(turn, 0.56, 0.028))
    tone = lattice(np.stack([row, np.floor(turn / 0.56), row * 0], -1), 415)
    return V(0.70, 0.40, 0.215) * (0.72 + 0.42 * tone)[..., None] * (1 - 0.35 * seam)[..., None], 0.9, 0.0, 0, -0.012 * seam


def hearth(s):
    """A bed of coals, white in the middle."""
    far = np.hypot(s.a, s.b - s.high / 2) / max(0.05, min(s.wide, s.high) / 2)
    crack = smooth(0.10, 0.0, np.abs(noise(s.P, 0.55, 416) - 0.5))
    hot = np.clip(1.25 - far + 0.4 * crack, 0, 1)[..., None]
    return V(0.84, 0.13, 0.01) * (1 - hot) + V(1.0, 0.58, 0.10) * hot, 0.9, 0.0, 0.32 + 0.12 * hot[..., 0], 0


def dragonscale(s):
    """The colour of the side in rows of scales."""
    size = 0.62
    row = np.floor(s.b / (size * 0.62))
    a, b = ((s.a / size + (row % 2) * 0.5) % 1 - 0.5) * 2, (s.b / (size * 0.62)) % 1
    edge = smooth(0.72, 1.02, np.hypot(a, b))
    colour, rough, *_ = paints.enamel(s, (0.90, 0.90, 0.90))
    return colour * (1 - 0.46 * edge)[..., None], rough, 0.1, 0, 0.03 * (1 - edge)


def cordage(s):
    """Thick hemp with tar on it, that the sun has bleached on top."""
    twist = 0.5 + 0.5 * np.cos((s.P[..., 0] + s.P[..., 1] * 1.3 + s.P[..., 2]) * TURN / 0.11)
    return V(0.44, 0.34, 0.20) * (0.55 + 0.35 * twist + 0.35 * noise(s.P, 0.5, 419))[..., None], 0.9, 0.0, 0, 0.008 * twist


def weed(s):
    """Wet brown and green weed."""
    return V(0.13, 0.17, 0.05) * (0.6 + 0.9 * noise(s.P, 0.18, 417))[..., None], 0.35, 0.0, 0, 0


def bottle(s):
    """Thick green glass of a float, with the light that stands in it."""
    return V(0.10, 0.42, 0.32) * (0.8 + 0.4 * noise(s.P, 0.25, 418))[..., None], 0.12, 0.0, 0.06, 0


_new = dict(cordage=cordage, weed=weed, bottle=bottle, ice=ice, coldpit=coldpit, rime=rime, blackhull=blackhull, night=night, netting=netting, salt=salt, saltcap=saltcap, gold=gold, sunglass=sunglass, reed=reed, oldwood=oldwood, turquoise=turquoise,
            firebrick=firebrick, hearthglow=hearth, scaleteam=dragonscale, amberlamp=n.lit((1.0, 0.44, 0.04), 0.42), netlamp=n.lit((0.02, 0.84, 0.20), 0.40), whitelamp=n.lit((0.70, 0.96, 1.0), 0.40), coldlight=n.lit((0.07, 0.72, 0.78), 0.40),
            jetglow=n.lit((0.14, 0.80, 0.86), 0.42))
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"cordage", "weed", "bottle", "ice", "coldpit", "rime", "netting", "sunglass", "hearthglow", "amberlamp", "netlamp", "whitelamp", "coldlight", "jetglow", "turquoise"}
paints.PAINTED |= {"rime"}
paints.BARE |= dict(gold=0.3, night=0.9, blackhull=0.7, salt=0.12, saltcap=0.12)


# ---- Shapes ----

def ship(size, seed):
    m = Forge(size, seed)
    m.lighter, m.dusty = True, False
    return m


def plate(m, front, back, paint, bevel=0.0, edge=None, rear=None):
    """A thick piece. front: its corners in either order around. back: a step to the other side, or the corners there."""
    p = [V(*c) for c in front]
    q = [c + V(*back) for c in p] if np.ndim(back) == 1 else [V(*c) for c in back]
    k = len(p)
    if sum(np.cross(p[i] - p[0], p[i + 1] - p[0]) for i in range(1, k - 1)) @ (np.mean(q, 0) - np.mean(p, 0)) > 0:
        p, q = p[::-1], q[::-1]
    m.solid([p, q[::-1]] + [[p[i], q[i], q[(i + 1) % k], p[(i + 1) % k]] for i in range(k)], [paint, rear or paint] + [edge or paint] * k, bevel)


def bar(m, a, b, wide, high, paint, bevel=0.0, thin=1.0, up=UP):
    """A beam from a to b. thin: how much is left of it at b."""
    a, b = V(*a), V(*b)
    way = unit(b - a)
    side = unit(np.cross(up if abs(way @ V(*up)) < 0.95 else V(0, 0, 1), way))
    top = np.cross(way, side)
    ring = lambda c, k: [c + side * x * wide * k / 2 + top * y * high * k / 2 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    plate(m, ring(b, thin), ring(a, 1), paint, bevel)


def around(way):
    way = unit(way)
    a = unit(np.cross(UP if abs(way[1]) < 0.9 else V(0, 0, 1), way))
    return way, a, np.cross(way, a)


def spindle(m, centre, way, profile, paint, sides=10, crease=40, cap=None, start=None, closed=False, keep=True):
    """Rings around a line. profile: (how far along the line, radius). closed: the last ring is the first one again, as with a hoop."""
    way, a, b = around(way)
    centre = V(*centre)
    ring = lambda t, r: [centre + way * t + max(r, 1e-4) * (a * np.cos(u) + b * np.sin(u)) for u in np.arange(sides) * TURN / sides]
    rows = [ring(*p) for p in profile]
    m.sheet(rows, paint, True, crease, coarse=(range(len(rows)), range(sides)) if keep else None)
    if cap:
        m.face(rows[-1], cap)
    if start:
        m.face(rows[0][::-1], start)


def hoop(m, centre, way, inside, outside, half, paint, sides=12, keep=True):
    """A flat ring with four faces."""
    spindle(m, centre, way, [(-half, outside), (half, outside), (half, inside), (-half, inside), (-half, outside)], paint, sides, 30, keep=keep)


def ball(m, centre, radius, paint, sides=14, rows=7, flat=1.0):
    m.lathe(centre, [(radius * np.sin(t), -radius * flat * np.cos(t)) for t in np.linspace(0.02, np.pi - 0.02, rows)], paint, sides)


def crystal(m, foot, way, high, radius, sides=6, paint="ice", turned=0.0, tip=0.62):
    """Ice with six faces: it grows a little wider and ends in a slanting point."""
    way, a, b = around(way)
    foot = V(*foot)
    ring = lambda t, r: [foot + way * t + r * (a * np.cos(u + turned) + b * np.sin(u + turned)) for u in np.arange(sides) * TURN / sides]
    lean = a * radius * 0.35
    top = [p + way * (0.10 * high * np.cos(k * 1.7 + turned)) for k, p in enumerate(ring(high * tip, radius))]
    m.sheet([ring(0, radius * 0.78), top, [foot + way * high + lean + (p - foot - way * high) * 0.02 for p in ring(high, radius)]], paint, True, 1)


def curve(points, count):
    """More places on a smooth line through these."""
    from kit import finer
    p = finer(np.array(points, float)[:, None], 0, False, 170, 8)[:, 0]
    return p[np.linspace(0, len(p) - 1, count).round().astype(int)]


def horn(m, points, radius, paint, sides=6, count=6, end=0.06, crease=60, last=3):
    """A curved line that ends in a point."""
    path = curve(points, count)
    ways = [unit(path[min(k + 1, count - 1)] - path[max(k - 1, 0)]) for k in range(count)]
    side, rows = around(ways[0])[1], []
    for k, (p, way) in enumerate(zip(path, ways)):
        side = unit(side - way * (side @ way))
        other = np.cross(way, side)
        r = radius * (1 - k / (count - 1)) + end * radius
        rows.append([p + r * (side * np.cos(u) + other * np.sin(u)) for u in np.arange(sides) * TURN / sides])
    with m.only(0, last):
        m.sheet(rows, paint, True, crease, coarse=(range(0, count) if count < 5 else sorted({*range(0, count, 2), count - 1}), range(sides)))


# ---- United States ----

def beeline():
    """An arrow. A gun as long as the ship: a line of cold light in twelve hoops, each with a head that points forward, a feathered tail, and a fork at the end. The ship below it kneels."""
    m = ship(1024, 296)
    hull = n.Hull(m, [(-14.6, 2.50, 2.75, 2.95, 2.20, 0.40), (-12.5, 2.85, 2.75, 3.35, 2.60, 0.12), (-7.0, 3.20, 2.75, 3.65, 2.80, 0.0), (0.0, 3.30, 2.80, 3.70, 2.80, 0.0), (4.5, 3.05, 2.88, 3.45, 2.50, 0.0),
                      (8.0, 2.35, 3.00, 2.70, 1.70, 0.02), (10.6, 1.45, 3.10, 1.72, 0.95, 0.10), (12.2, 0.72, 3.16, 0.92, 0.45, 0.20), (13.2, 0.06, 3.20, 0.10, 0.06, 0.30)],
                  side="enamel", low="keelred", upper="team", split=0.62, deck="slate", lip="pale", rake=-0.62, bow=4.0)
    hull.ports((-12.0, -10.4, -8.8, -7.2), 0.32, 0.17, "coollamp")
    hull.anchor(9.6, 0.50, 0.8)
    hull.rail(-14.3, -13.0, -11.6, high=0.65)
    hull.rail(7.0, 9.0, 11.0, 12.2, high=0.6)
    n.bollards(m, hull, (-13.4, 9.6))
    n.field(m, hull, 7.9, 12.3, "team", 0.26)
    n.field(m, hull, -14.3, -12.9, "team", 0.30, columns=2)
    n.capstan(m, 0, 3.12, 11.3, 0.8, "pale")
    # The wall that throws the water aside.
    for _ in m.both("breaker"):
        with m.only(0, 2):
            plate(m, [(2.55, 2.95, 6.75), (2.55, 3.65, 6.60), (0.0, 3.70, 8.00), (0.0, 2.95, 8.15)][::-1], (0, 0, -0.16), "pale", 0.02)
    # Lids over the rockets, in two rows on both sides.
    for _ in m.both("lids"):
        with m.only(0, 2):
            m.box([1.85, 2.98, 5.35], [1.30, 0.22, 1.9], "pale", bevel=0.04)
            for z in (4.72, 5.35, 5.98):
                with m.same("lid"):
                    m.box([1.54, 3.11, z], [0.50, 0.08, 0.50], "enamel", bevel=0.02)
                    m.box([2.16, 3.11, z], [0.50, 0.08, 0.50], "enamel", bevel=0.02)

    # What kneels beside the line: stores of power, lower towards the ends, all bowed to the middle.
    for _ in m.both("stores"):
        for k, (z, high) in enumerate(((-3.35, 1.45), (-4.95, 1.15))):
            m.solid([[(1.05, 2.8, z + 0.66), (3.05, 2.8, z + 0.66), (2.85, 2.8 + high, z + 0.56), (1.75, 2.8 + high * 0.62, z + 0.56)], [(3.05, 2.8, z - 0.66), (1.05, 2.8, z - 0.66), (1.75, 2.8 + high * 0.62, z - 0.56), (2.85, 2.8 + high, z - 0.56)],
                     [(3.05, 2.8, z + 0.66), (3.05, 2.8, z - 0.66), (2.85, 2.8 + high, z - 0.56), (2.85, 2.8 + high, z + 0.56)], [(1.05, 2.8, z - 0.66), (1.05, 2.8, z + 0.66), (1.75, 2.8 + high * 0.62, z + 0.56), (1.75, 2.8 + high * 0.62, z - 0.56)],
                     [(1.75, 2.8 + high * 0.62, z + 0.56), (2.85, 2.8 + high, z + 0.56), (2.85, 2.8 + high, z - 0.56), (1.75, 2.8 + high * 0.62, z - 0.56)]], ["enamel", "enamel", "enamel", "enamel", "team"], 0.05)
            way = unit([-0.45 * high, 1.1, 0])
            spindle(m, V(2.30, 2.82 + high * 0.80, z), way, [(0, 0.40), (0.14, 0.40), (0.14, 0.27)], "gun", 10, cap="coilglow")
        # Cables that bring it to the turntable.
        with m.only(0, 1):
            m.hose([(2.0, 2.92, -2.7), (2.2, 3.0, -2.2), (1.9, 3.05, -1.9)], 0.10, "gun", 5)

    # The bridge lies flat under the tail.
    a, b = n.plan(2.95, -5.9, -12.4, 1.3, 0.62, 0.9, 0.75), n.plan(2.80, -6.1, -12.2, 1.2, 0.62, 0.9, 0.75)
    walls = n.house(m, a, 2.75, 3.62, b, "enamel", "slate", lip="pale", over=0.05)
    n.lights(m, walls, (1, 5), 7, 0.52, 0.15, "coollamp")
    c, e = n.plan(2.55, -6.5, -11.4, 1.1), n.plan(2.25, -6.9, -11.1, 1.0)
    walls = n.house(m, c, 3.70, 4.44, e, "enamel", "team", lip="pale", over=0.12, thick=0.10)
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.05, 0.95), (0.28, 0.84), 0.7)
    n.navlamps(m, 2.62, 4.10, -7.0, 0.24)
    for _ in m.both("roof"):
        with m.only(0, 2):
            m.box([1.62, 4.60, -9.9], [0.62, 0.16, 1.3], "gun", bevel=0.03)
            n.raft(m, 2.62, 3.72, -12.0 + 0.3, 0.0)
            m.tube([2.1, 4.5, -8.0], [2.1, 4.78, -8.0], 0.30, "plain", 10, bevel=0.03)

    # Around the turntable runs a ring of lights: how much power is in the line.
    m.lathe([0, 2.80, 1.0], [(2.62, 0), (2.62, 0.55), (2.40, 0.72)], "shadow", 22, cap="gun")
    m.part = 3
    hoop(m, (0, 3.02, 1.0), UP, 2.72, 3.12, 0.16, "gun", 20)
    with m.only(0, 2):
        for t in np.arange(10) * TURN / 10:
            m.place(np.sin(t) * 2.93, 3.17, 1.0 + np.cos(t) * 2.93, t)
            with m.same("spark"):
                m.box([0, 0.05, 0], [0.80, 0.10, 0.24], "coilglow")
            m.place()

    # The line.
    m.part = 1
    y = 6.15
    m.slab([(1.30, 3.3), (2.05, 1.9), (2.05, -0.6), (1.30, -1.9), (-1.30, -1.9), (-2.05, -0.6), (-2.05, 1.9), (-1.30, 3.3)], 3.45, 4.15, "enamel", "team", inset=0.0, bevel=0.07)
    for _ in m.both("cheek"):
        plate(m, [(1.78, 4.10, 2.9), (1.78, 4.10, -1.6), (1.62, 6.55, -0.4), (1.62, 6.55, 1.7)], (-0.42, 0, 0), "enamel", 0.05, "pale")
        with m.only(0, 2):
            m.tube([1.60, 5.75, 0.65], [1.98, 5.75, 0.65], 0.52, "gun", 12, bevel=0.03)
            m.disc([1.985, 5.75, 0.65], [1, 0, 0], 0.30, "coilglow", 10)
    bar(m, (0, y - 0.95, -10.6), (0, y - 0.72, 10.6), 0.72, 0.50, "gun", 0.03, 0.75)
    m.tube([0, y, -11.2], [0, y, 11.4], 0.46, "coilglow", 10, thin=0.30)
    for _ in m.both("rail"):
        bar(m, (0.66, y - 0.12, -11.4), (0.47, y, 11.0), 0.20, 0.52, "gun", 0.02, 0.85)
    m.part = 2
    for _ in m.both("fork"):
        plate(m, [(0.60, y - 0.34, 10.9), (0.60, y + 0.34, 10.9), (0.44, y + 0.13, 13.0), (0.44, y - 0.13, 13.0)][::-1], (-0.26, 0, 0), "gun", 0.02)
        with m.only(0, 2):
            m.face([(0.335, y - 0.2, 11.0), (0.335, y + 0.2, 11.0), (0.178, y + 0.08, 12.9), (0.178, y - 0.08, 12.9)][::-1], "coilglow")
    m.part = 1
    for k, z in enumerate(np.linspace(-9.9, 10.3, 12)):
        t = k / 11
        r = 1.28 - 0.42 * t
        with m.only(0, 2):
            spindle(m, (0, y, z), (0, 0, 1), [(-0.22, r), (0.22, r), (0.22, r * 0.70), (-0.22, r * 0.70), (-0.22, r)], "enamel" if k < 11 else "coilglow", 8, 30)
        with m.only(0, 1):
            hoop(m, (0, y, z), (0, 0, 1), r * 0.9, r + 0.05, 0.05, "gun", 8)
        if k < 11:
            for _ in m.both(f"head {k}"):
                w, h, top = r * 0.98, 0.17, y + r * 0.92
                plate(m, [(0, top + 0.10, z + 1.05), (w, top - 0.42, z - 0.10), (w, top - 0.42, z - 0.68), (0, top + 0.10, z + 0.10)], (0, -h, 0), "team", 0.03)
    # Its tail: a drum with fire for the start, and feathers that keep it straight.
    spindle(m, (0, y, -13.5), (0, 0, 1), [(0, 0.80), (0.25, 1.15), (2.6, 1.15), (3.0, 0.80)], "enamel", 12, start="gun")
    with m.only(0, 2):
        for x in (-0.36, 0.36):
            m.disc([x, y, -13.52], [0, 0, -1], 0.28, "coilglow", 10)
        for z in (-12.9, -12.1, -11.3):
            hoop(m, (0, y, z), (0, 0, 1), 1.0, 1.24, 0.09, "gun", 12, keep=False)
    for _ in m.both("feather"):
        plate(m, [(1.05, y + 0.18, -9.9), (2.75, y + 0.95, -12.6), (2.75, y + 0.95, -14.3), (1.05, y + 0.18, -13.2)], (0.03, -0.18, 0), "team", 0.03)
    plate(m, [(0.09, y + 1.05, -10.2), (0.09, y + 1.05, -13.2), (0.09, y + 1.75, -14.3), (0.09, y + 1.75, -13.1)], (-0.18, 0, 0), "team", 0.03)
    m.part = 0
    return m


# ---- Germany ----

def orb(s):
    """A ball of light, with a finer net of light on it."""
    cell = np.abs(np.sin(s.P[..., 1] * 3.4) * np.cos(np.arctan2(s.P[..., 0], s.P[..., 2] + 2.6) * 5))
    line = smooth(0.16, 0.0, cell)[..., None]
    return V(0.07, 0.68, 0.76) * (1 - line) + V(0.60, 0.98, 1.0) * line, 0.2, 0.0, 0.32 + 0.12 * line[..., 0], 0


paints.Paint.orbglow = staticmethod(orb)
paints.SOFT |= {"orbglow"}


def shield(m, foot, out, wide, high, lean, name, slot=True):
    """One leaning shield of the rampart. Its inside looks up, so it wears the colour of the side. out: where it leans to."""
    foot, out = V(*foot), unit(V(out[0], 0, out[1]))
    up, along = unit(UP + out * lean), np.cross(UP, out)
    face = np.cross(along, up)    # looks out and down
    at = lambda u, h, t=0.0: foot + along * u * wide + up * h * high + face * t
    form = [(-0.70, 0), (0.70, 0), (0.98, 0.26), (0.98, 0.93), (0.86, 1.0), (-0.86, 1.0), (-0.98, 0.93), (-0.98, 0.26)]
    plate(m, [at(u, h) for u, h in form], face * -0.36, "enamel", 0.05, "pale", "enamel")
    small = [(u * 0.80, 0.11 + h * 0.80) for u, h in form]
    # Outside: a broad field in the colour of the side, a seam of light around it, a bar of steel across, and teeth of steel at the foot.
    with m.only(0, 2):
        plate(m, [at(u, h, 0.07) for u, h in small], face * -0.10, "coldlight")
        for low, top in ((0.16, 0.50), (0.60, 0.86)):
            half = 0.70 if low > 0.3 else 0.68
            cut = 0.46 if low < 0.3 else half
            plate(m, [at(u, h, 0.20) for u, h in ((-cut, low), (cut, low), (half, low + 0.12), (half, top), (-half, top), (-half, low + 0.12))], face * -0.16, "team", 0.04, "pale")
        bar(m, at(-0.98, 0.55, 0.14), at(0.98, 0.55, 0.14), 0.22, 0.26, "gun", 0.03, up=face)
    with m.only(0, 0):
        for u in (-0.82, 0.82):
            bar(m, at(u, 0.42, 0.10), at(u, 0.70, 0.10), 0.30, 0.26, "pale", 0.03, up=face)
    with m.only(3):
        m.face([at(u, h, 0.02) for u, h in small], "team")
    with m.only(0, 2):
        plate(m, [at(u * 1.03, 0.01 + h * 1.02, -0.50) for u, h in small], face * 0.18, "team", 0.03, "team")
    with m.only(3):
        m.face([at(u, h, -0.42) for u, h in small][::-1], "team")
    with m.only(0, 2):
        # A line of light in the middle, a rib to each side of it.
        bar(m, at(0, 0.26, -0.50), at(0, 0.86, -0.50), 0.26, 0.10, "gun", up=face)
        bar(m, at(0, 0.29, -0.55), at(0, 0.83, -0.55), 0.12, 0.10, "coldlight", up=face)
        for s in (-1, 1):
            # The arms that push it out.
            m.tube(at(s * 0.42, 0.50, -0.50), foot - out * 1.15 + along * s * wide * 0.42 + [0, 0.12, 0], 0.13, "gun", 7)
    with m.only(0, 1):
        for s in (-1, 1):
            m.tube(at(s * 0.42, 0.50, -0.50) * 0.45 + (foot - out * 1.15 + along * s * wide * 0.42 + [0, 0.12, 0]) * 0.55, foot - out * 1.15 + along * s * wide * 0.42 + [0, 0.12, 0], 0.19, "pale", 8)
            m.box(foot - out * 1.15 + along * s * wide * 0.42 + [0, 0.12, 0], [0.5, 0.26, 0.5], "gun", bevel=0.03)
    m.bolts([at(u * 0.90, 0.03 + h * 0.94, 0.0) for u, h in form], face, 0.06)
    m.bolts([at(u * 0.97, 0.04 + h * 0.98, -0.52) for u, h in small], -face, 0.05)


def seawall():
    """A rampart that swims. Eleven great shields lean out around the ship like the petals of an iron flower, and a ball of light in three turning hoops stands in the middle of them."""
    m = ship(1024, 298)
    hull = n.Hull(m, [(-13.3, 2.75, 2.75, 2.40, 1.70, 0.35), (-12.0, 3.55, 2.75, 3.25, 2.30, 0.12), (-8.0, 3.95, 2.75, 3.75, 2.90, 0.0), (0.0, 4.00, 2.78, 3.80, 3.00, 0.0), (6.0, 3.90, 2.90, 3.60, 2.60, 0.0),
                      (9.6, 3.45, 3.08, 2.90, 1.80, 0.04), (11.8, 2.60, 3.26, 1.90, 1.00, 0.15), (13.1, 1.45, 3.40, 0.85, 0.45, 0.35), (13.8, 0.06, 3.50, 0.06, 0.05, 0.60)],
                  side="enamel", low="keelred", upper="enamel", split=0.55, deck="slate", lip="pale", rake=0.35, bulwark=(10.4, 0.50), inner="pale")
    hull.ports((-9.6, -8.2, -6.8, -5.4, -4.0, -2.6, -1.2, 0.2, 1.6, 3.0), 0.40, 0.17, "coollamp")
    hull.anchor(11.4, 0.56, 0.95)
    n.bollards(m, hull, (-12.2, 9.4))
    n.field(m, hull, 9.9, 13.0, "team", 0.34)
    n.capstan(m, 0, 3.36, 11.6, 0.9, "pale")
    for x in (-0.4, 0.4):
        n.chain(m, [x, 3.34, 11.5], [x * 0.7, 3.46, 12.9], 0.12, "gun")
    # A belt of blocks against the waves.
    for _ in m.both("belt"):
        with m.only(0, 2):
            for a, b in ((-10.6, -7.3), (-7.1, -3.8), (-3.6, -0.3), (-0.1, 3.2), (3.4, 6.7)):
                m.sheet([[V(*hull.side(z, s)) + [o, 0, 0] for z in (b, a)] for s, o in ((-0.20, 0.02), (-0.10, 0.20), (0.18, 0.22), (0.26, 0.02))], "gun", crease=20, coarse=(range(4), range(2)))
    # The rampart.
    for _ in m.both("rampart"):
        for k, (z, high) in enumerate(((-8.55, 4.0), (-5.10, 4.5), (-1.65, 4.5), (1.80, 4.0))):
            shield(m, (3.12, 2.72, z), (1, 0), 1.66, high, 0.36, f"shield {k}")
        shield(m, (3.02, 2.80, 5.05), (1, 0.42), 1.50, 3.3, 0.34, "gate")
        shield(m, (2.55, 2.72, -11.35), (0.72, -0.70), 1.45, 3.5, 0.34, "corner")
    shield(m, (0, 2.72, -12.35), (0, -1), 1.42, 3.0, 0.34, "stern")

    # The ball, in the hand that holds it.
    z = -2.6
    m.lathe([0, 2.78, z], [(1.95, 0), (1.95, 0.35), (1.62, 0.62), (0.95, 1.05), (0.80, 1.95), (1.10, 2.35)], ["shadow", "pale", "enamel", "gun", "gun"], 16, cap="gun")
    with m.only(0, 2):
        hoop(m, (0, 3.40, z), UP, 1.4, 1.72, 0.07, "coldlight", 16)
        for t in np.arange(4) * TURN / 4 + TURN / 8:
            m.place(0, 0, z, t)
            with m.same("finger"):
                horn(m, [(0, 4.55, 0.7), (0, 5.0, 1.75), (0, 6.2, 2.32), (0, 7.4, 2.12)], 0.30, "enamel", 6, 6, 0.35)
                m.box([0, 3.6, 1.35], [0.34, 1.5, 0.5], "enamel", bevel=0.05, shift=(0, -0.55))
            m.place()
    ball(m, (0, 6.95, z), 1.52, "orbglow", 16, 9)
    m.part = 3
    for way in ((0.75, 1.0, 0), (-0.75, 1.0, 0.35), (0, 0.55, 1.0)):
        hoop(m, (0, 6.95, z), way, 1.72, 1.92, 0.11, "gun", 18, keep=False)
    m.part = 0

    # A bridge that looks over the wall.
    a, b = n.plan(1.95, -5.9, -10.2, 0.9), n.plan(1.80, -6.0, -10.0, 0.9)
    walls = n.house(m, a, 2.75, 5.35, b, "enamel", "slate", over=0.12)
    n.lights(m, walls, (1, 3), 4, 0.66, 0.16, "coollamp")
    n.door(m, walls[1], (0.42, 0.56), (0.03, 0.78 * 0.55))
    c, e = n.plan(1.70, -6.2, -9.4, 0.9), n.plan(2.05, -5.8, -9.6, 1.0)
    m.slab(c, 5.47, 6.45, "enamel", high=e, bevel=0.04, bottom=True)
    walls = [n.quad(c, e, k, 5.47, 6.45) for k in range(6)]
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.04, 0.96), (0.28, 0.88), 0.62)
    m.slab(n.plan(2.22, -5.6, -9.8, 1.05), 6.45, 6.72, "team", inset=0.04, bottom=True, bevel=0.06)
    n.navlamps(m, 2.20, 6.05, -8.9, 0.24)
    n.mast(m, 0, 6.7, -8.7, 1.9, 0.7, -0.3, (0.55, 0.9), 1.3)
    for _ in m.both("roof"):
        n.searchlight(m, 1.45, 6.72, -6.6, 0.3, 0.24)
        n.raft(m, 1.35, 5.47, -9.85)
    # Light runs from the ball to the foot of every shield, past the drums where it waits.
    with m.only(0, 2):
        for _ in m.both("veins"):
            for z1 in (-5.10, -1.65, 1.80):
                bar(m, (0.9, 2.84, z), (2.75, 2.84, z1), 0.42, 0.10, "gun")
                bar(m, (0.9, 2.90, z), (2.65, 2.90, z1), 0.13, 0.10, "coldlight")
            for z1 in (1.15, 2.75, 4.35):
                with m.same("drum"):
                    m.lathe([0.78, 2.80, z1], [(0.66, 0), (0.66, 0.30), (0.50, 0.36), (0.50, 0.80), (0.62, 0.86), (0.62, 1.10)], ["gun", "pale", "coldlight", "pale", "pale"], 12, cap="team")
        m.box([0, 3.0, 2.75], [0.5, 0.4, 4.4], "gun", bevel=0.04)

    # The gun at the gate.
    n.barbette(m, 0, 2.92, 7.6, 1.75, 0.42, "shadow")
    m.part = 1
    low = [(1.02, 9.55), (1.62, 8.55), (1.62, 6.60), (0.95, 5.75), (-0.95, 5.75), (-1.62, 6.60), (-1.62, 8.55), (-1.02, 9.55)]
    high = [(0.72, 8.75), (1.18, 8.15), (1.18, 6.85), (0.70, 6.25), (-0.70, 6.25), (-1.18, 6.85), (-1.18, 8.15), (-0.72, 8.75)]
    m.slab(low, 3.36, 3.66, "gun", bevel=0.03)
    m.slab(low, 3.66, 4.62, "enamel", "team", high=high, bevel=0.07)
    with m.only(0, 2):
        d.hatch(m, 0.55, 4.62, 6.95, 0.28, scopes=3)
        for _ in m.both("cheeks"):
            m.box([0.62, 4.12, 9.1], [0.34, 0.95, 1.1], "pale", bevel=0.05, taper=(0.8, 0.6))
            m.tube([1.45, 4.1, 7.0], [1.45, 4.1, 8.4], 0.24, "gun", 8, bevel=0.03)
            m.disc([1.45, 4.1, 8.41], [0, 0, 1], 0.17, "coldlight", 8)
    m.part = 2
    n.barrel(m, 0, 4.0, 8.9, 3.05, 0.21, 0.0, "gun", "pale", "pale")
    m.part = 0
    return m


# ---- Russia ----

def shards(m, foot, count, high, radius, spread, seed, sides=5):
    """A bunch of crystals from one root."""
    rng = np.random.default_rng(seed)
    for k in range(count):
        t = k * 2.4 + rng.uniform(0, 1)
        crystal(m, V(*foot) + [np.sin(t) * radius * 0.9, -0.1, np.cos(t) * radius * 0.9], V(np.sin(t) * spread, 1, np.cos(t) * spread), high * rng.uniform(0.6, 1.0), radius * rng.uniform(0.7, 1.05), sides, turned=t)


def black_ice():
    """A breaker of ice that brings the winter with it: black, blunt, with a crown of crystals around one great spear of ice, splinters that hover around it, and snow on everything that is not warm."""
    m = ship(1024, 301)
    hull = n.Hull(m, [(-13.8, 2.90, 3.00, 2.50, 1.60, 0.40), (-12.4, 3.65, 2.95, 3.30, 2.20, 0.14), (-8.5, 4.10, 2.92, 3.85, 2.80, 0.0), (-1.0, 4.25, 2.95, 4.00, 3.00, 0.0), (4.0, 4.15, 3.05, 3.80, 2.60, 0.0),
                      (8.0, 3.70, 3.25, 2.95, 1.60, 0.10), (10.6, 2.80, 3.50, 1.75, 0.75, 0.45), (12.5, 1.60, 3.80, 0.75, 0.30, 1.00), (13.8, 0.08, 4.05, 0.06, 0.04, 1.90)],
                  side="blackhull", low="blackhull", upper="team", split=0.60, deck="slate", lip="rime", rake=0.75, bow=5.0, bulwark=(9.6, 0.70), inner="iron", boot="rime", seam="iron")
    hull.ports((-12.4, -11.2, -10.0, -8.8, -7.6, -6.4), 0.30, 0.18, "ember")
    hull.anchor(10.9, 0.62, 1.05)
    n.bollards(m, hull, (-12.8, 8.6))
    # Ribs of iron at the bow break the ice, and it stays on them.
    for _ in m.both("ribs"):
        with m.only(0, 2):
            for z in (6.2, 7.8, 9.4, 11.0, 12.4):
                m.hose([hull.side(z, s, 0.04) for s in (-0.12, 0.25, 0.58)], 0.15, "iron", 6)
            m.sheet([[V(*hull.side(z, s)) + [o, 0, 0.05] for z in (13.7, 12.6, 11.0, 9.0, 7.0, 5.0, 3.0)] for s, o in ((-0.15, 0.10), (0.02, 0.24), (0.14, 0.10))], "rime", crease=60)
            for z, s in ((12.9, 0.30), (11.7, 0.34), (10.2, 0.26), (8.6, 0.30)):
                crystal(m, hull.side(z, 0.05, -0.15), unit(hull.out(z, 0.3) + V(0, 0.9, 0.1)), 1.75, 0.36, 5, turned=z)
    n.field(m, hull, 9.6, 12.6, "team", 0.40)
    # Snow lies where nobody walks.
    for k, (x, z, w, l) in enumerate(((2.9, -5.9, 1.1, 1.2), (-3.0, -7.6, 0.8, 1.9), (3.2, 6.9, 0.8, 1.6), (-3.1, 5.9, 0.9, 1.4), (-2.0, -12.7, 1.5, 0.8), (1.6, 10.2, 0.8, 0.7))):
        y = hull.deck(z)
        with m.only(0, 2):
            ring = lambda g, h: [(x + g * w * np.sin(t) * (1 + 0.16 * np.sin(3 * t + k)), y + h, z + g * l * np.cos(t) * (1 + 0.14 * np.cos(2 * t + k))) for t in np.arange(8) * TURN / 8]
            m.sheet([ring(1, 0.02), ring(0.78, 0.20), ring(0.36, 0.33), ring(0.02, 0.36)], "rime", True, 60, coarse=(range(4), range(8)))

    # The crown. A collar in the colour of the side holds it, and cold light stands in the gap.
    z0 = -0.6
    oval = lambda r, h: [(r * np.sin(t), h, z0 + r * 1.22 * np.cos(t)) for t in np.arange(16) * TURN / 16]
    m.sheet([oval(3.62, 2.95), oval(3.50, 3.45), oval(2.72, 3.62), oval(2.55, 3.30)], "team", True, 30, coarse=(range(4), range(16)))
    m.face(oval(2.60, 3.34), "coldpit")
    with m.only(0, 2):
        for t in np.arange(8) * TURN / 8 + TURN / 16:
            bar(m, (3.0 * np.sin(t), 3.55, z0 + 3.66 * np.cos(t)), (0.9 * np.sin(t), 3.55, z0 + 1.1 * np.cos(t)), 0.34, 0.34, "iron", 0.03)
    rng = np.random.default_rng(7)
    for k, t in enumerate(np.arange(12) * TURN / 12 + 0.13):
        tall = k % 2 == 0
        with m.only(0, 3 if tall else 2):
            high = (4.3 if tall else 2.8) * rng.uniform(0.92, 1.08)
            crystal(m, (2.70 * np.sin(t), 3.0, z0 + 3.3 * np.cos(t)), V(0.30 * np.sin(t), 1, 0.42 * np.cos(t)), high, 0.60 if tall else 0.44, 6 if tall else 5, turned=t * 3)
        with m.only(0, 1):
            for s in (-0.20, 0.17):
                crystal(m, (2.95 * np.sin(t + s), 3.2, z0 + 3.55 * np.cos(t + s)), V(0.65 * np.sin(t + s), 1, 0.65 * np.cos(t + s)), rng.uniform(0.9, 1.5), 0.20, 5, turned=s * 9 + t)
    crystal(m, (0, 3.0, z0), V(0.03, 1, -0.05), 6.0, 1.22, 6, turned=0.3, tip=0.55)
    shards(m, (0, 3.2, z0), 5, 2.6, 0.50, 0.42, 3)
    m.part = 3
    for k, t in enumerate(np.arange(7) * TURN / 7):
        y = 7.5 + 0.35 * np.sin(k * 2.2)
        with m.only(0, 3 if k % 2 else 2):
            p, way = V(1.95 * np.sin(t), y, z0 + 1.95 * np.cos(t)), unit(V(0.25 * np.cos(k), 1, 0.3 * np.sin(k * 3)))
            spindle(m, p, way, [(-0.62, 0.0), (0.05, 0.23), (0.75, 0.0)], "ice", 5, 1)
    m.part = 0

    # The bridge is warm, and the snow slides from its roof.
    a, b = n.plan(2.95, -6.2, -11.9, 1.2, 0.6, 1.0, 0.7), n.plan(2.75, -6.4, -11.7, 1.2, 0.6, 1.0, 0.7)
    walls = n.house(m, a, 2.92, 4.70, b, "blackhull", "slate", lip="rime", over=0.14)
    n.lights(m, walls, (1, 5), 5, 0.58, 0.19, "ember")
    n.lights(m, walls, (0, 6), 2, 0.58, 0.19, "ember", (0.3, 0.7))
    n.door(m, walls[1], (0.44, 0.55), (0.04, 0.84))
    c, e = n.plan(2.35, -6.7, -10.4, 1.1), n.plan(2.15, -6.9, -10.2, 1.05)
    walls = n.house(m, c, 4.82, 6.05, e, "blackhull", "slate", lip=None)
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.05, 0.95), (0.34, 0.86), 0.7)
    m.slab(n.plan(2.75, -6.3, -10.7, 1.25), 6.05, 6.32, "team", inset=0.03, bottom=True, bevel=0.06)
    with m.only(0, 2):
        m.slab([(2.55, -8.1), (2.60, -10.5), (-2.60, -10.5), (-2.45, -9.4), (-0.6, -8.6), (0.9, -7.7)], 6.30, 6.52, "rime", inset=0.02, bevel=0.07)
    with m.only(0, 1):
        for _ in m.both("icicles"):
            for k, z in enumerate(np.linspace(-7.7, -10.5, 9)):
                m.tube([2.68, 6.08, z], [2.68, 5.72 - 0.22 * (k % 3), z], 0.075, "ice", 5, False, ends=False, thin=0.005)
            for k, x in enumerate(np.linspace(0.2, 1.5, 4)):
                m.tube([x, 6.08, -6.38], [x, 5.80 - 0.2 * (k % 2), -6.38], 0.075, "ice", 5, False, ends=False, thin=0.005)
    n.navlamps(m, 2.80, 6.18, -7.9, 0.24)
    with m.same("funnel"):
        n.funnel(m, 0, -10.5, 4.80, 8.55, 1.15, 0.95, 0.7, "blackhull", "team", "iron", "ember")
    n.mast(m, 0, 6.3, -7.9, 2.2, 0.8, -0.2, (0.5, 0.85), 1.5)
    for _ in m.both("lamps"):
        n.searchlight(m, 1.75, 6.32, -6.9, 0.25, 0.30, "iron", "warmlamp")
        n.lifeboat(m, 3.55, 3.10, -8.9, 3.0, 0.52, "orange", "canvas", "iron")
        n.cowl(m, 3.35, 2.98, -4.9, 1.1, 0.26, 0.2, "blackhull", "ember")
    n.crane(m, 0.0, 2.98, -12.9, 1.2, 3.2, 0.5, 0.7, "iron", "yellow", "team", 0.9, 0.26)

    # The lance.
    n.barbette(m, 0, 3.10, 6.2, 1.85, 0.46, "iron", 22, "iron")
    m.part = 1
    low = [(1.10, 8.35), (1.72, 7.2), (1.72, 5.2), (1.05, 4.3), (-1.05, 4.3), (-1.72, 5.2), (-1.72, 7.2), (-1.10, 8.35)]
    high = [(0.80, 7.5), (1.25, 6.95), (1.25, 5.5), (0.78, 4.85), (-0.78, 4.85), (-1.25, 5.5), (-1.25, 6.95), (-0.80, 7.5)]
    m.slab(low, 3.58, 4.35, "blackhull", bevel=0.06)
    m.slab(low, 4.35, 5.50, "blackhull", "team", high=high, bevel=0.07)
    for _ in m.both("tanks"):
        with m.only(0, 2):
            m.tube([1.55, 4.75, 4.7], [1.55, 4.75, 6.9], 0.42, "iron", 10, bevel=0.05)
            m.tube([1.55, 4.75, 5.5], [1.55, 4.75, 6.1], 0.45, "coldlight", 10, ends=False)
            crystal(m, (1.15, 5.0, 5.0), V(0.7, 1, -0.5), 1.25, 0.24, 5, turned=1)
    m.part = 2
    y = 4.9
    m.tube([0, y, 7.4], [0, y, 9.0], 0.46, "blackhull", 10, thin=0.38)
    m.tube([0, y, 8.9], [0, y, 11.4], 0.25, "iron", 10, thin=0.22)
    for z, r in ((9.15, 0.50), (9.85, 0.45), (10.55, 0.41)):
        with m.only(0, 2):
            hoop(m, (0, y, z), (0, 0, 1), 0.2, r, 0.13, "coldlight", 10)
    with m.only(0, 2):
        spindle(m, (0, y, 10.95), (0, 0, 1), [(0, 0.24), (0.12, 0.44), (0.45, 0.36), (0.45, 0.18)], "iron", 10)
        for t in np.arange(5) * TURN / 5 + 0.3:
            crystal(m, (0.26 * np.sin(t), y + 0.26 * np.cos(t), 10.75), V(0.75 * np.sin(t), 0.75 * np.cos(t), -1), 0.95, 0.13, 4)
        m.disc([0, y, 11.405], [0, 0, 1], 0.17, "whitelamp", 10)
    m.part = 0
    return m


# ---- China ----

def pagoda(m, z, y, wide, high, name, lift=0.22, lip="gold", roof="team"):
    """A roof with eight corners that turn up, and golden ridges."""
    with m.same(name):
        k = np.arange(8) * TURN / 8 + TURN / 16
        ring = lambda r, h, corner=0.0: [(r * np.sin(t), y + h, z + r * np.cos(t)) for t in k]
        m.sheet([ring(wide * 1.10, 0.02), ring(wide * 1.12, 0.14), ring(wide * 0.72, high * 0.34), ring(wide * 0.36, high * 0.74), ring(wide * 0.20, high)], roof, True, 20, coarse=(range(5), range(8)))
        with m.only(0, 2):
            m.face(ring(wide * 1.10, 0.02)[::-1], "gun")
            hoop(m, (0, y + 0.08, z), UP, wide * 1.02, wide * 1.16, 0.07, lip, 8)
        with m.only(0, 1):
            for t in k:
                m.hose([(r * np.sin(t), y + h, z + r * np.cos(t)) for r, h in ((wide * 1.30, lift + 0.10), (wide * 1.08, 0.16), (wide * 0.72, high * 0.38), (wide * 0.24, high * 1.0))], 0.055, lip, 5)
        with m.only(0, 2):
            m.lathe([0, y + high * 0.98, z], [(wide * 0.24, 0), (wide * 0.24, 0.07), (0.10, 0.12), (0.20, 0.28), (0.13, 0.42), (0.01, 0.62)], lip, 8)


def twin_guns(m, z, house, name="twin"):
    """The turret of a link: a drum with warm windows under a roof with eight corners, and two guns."""
    m.part = house
    m.at = V(0, 0, z)
    with m.same(name + " drum"):
        m.lathe([0, 3.02, 0], [(1.36, 0), (1.36, 0.22), (1.18, 0.30), (1.18, 1.02)], ["gold", "gold", "enamel"], 16)
        for t in (0.9, 1.8, 2.7, 3.6, 4.5, 5.4):
            p, way = V(1.185 * np.sin(t), 3.80, 1.185 * np.cos(t)), V(np.sin(t), 0, np.cos(t))
            with m.only(0, 1):
                m.disc(p + way * 0.02, way, 0.17, "amberlamp", 8)
        with m.only(0, 2):
            m.box([0, 3.68, 1.05], [1.20, 0.58, 0.55], "gun", bevel=0.05)
    pagoda(m, 0, 4.02, 1.36, 0.72, name + " roof")
    m.part = house and 2
    for x in (-0.36, 0.36):
        n.barrel(m, x, 3.70, 1.1, 2.7, 0.125, 0.0, "gun", "gold", "gold", name + " gun")
    m.part, m.at = 0, np.zeros(3)


def scales(m, z, rows, name):
    """The back of the dragon: arched plates that lie over each other like tiles, with a fin of gold on each. rows: where, half the width, how high, how long."""
    m.at = V(0, 0, z)
    with m.same(name):
        for at, wide, high, long in rows:
            arc = lambda g, h, dz: [(-wide * g * np.cos(u), 2.66 + (high * h) * np.sin(u) ** 0.8, at + dz) for u in np.linspace(0, np.pi, 7)[::-1]]
            ways = [arc(0.90, 0.62, long * 0.5), arc(1.0, 1.0, -long * 0.42), arc(0.96, 0.86, -long * 0.5)]
            m.sheet([w[::-1] for w in ways], "scaleteam", crease=50, coarse=(range(2), range(0, 7, 2)))
            m.face([V(*p) + [0, 0, 0.03] for p in ways[2][::-1]], "scaleteam", coarse=list(range(0, 7, 2)))
            with m.only(0, 1):
                m.hose([(x * 1.01, y + 0.02, zz) for x, y, zz in arc(1.0, 1.0, -long * 0.42)], 0.055, "gold", 5)
            with m.only(0, 2):
                m.solid([[(-0.09, 2.66 + high * 0.62, at + long * 0.42), (0.09, 2.66 + high * 0.62, at + long * 0.42), (0.02, 2.66 + high * 1.0 + 0.62, at - long * 0.62), (-0.02, 2.66 + high * 1.0 + 0.62, at - long * 0.62)],
                         [(0.09, 2.66 + high * 0.62, at + long * 0.42), (0.09, 2.66 + high * 0.86, at - long * 0.5), (0.02, 2.66 + high + 0.62, at - long * 0.62)], [(-0.09, 2.66 + high * 0.86, at - long * 0.5), (-0.09, 2.66 + high * 0.62, at + long * 0.42), (-0.02, 2.66 + high + 0.62, at - long * 0.62)],
                         [(0.09, 2.66 + high * 0.86, at - long * 0.5), (-0.09, 2.66 + high * 0.86, at - long * 0.5), (-0.02, 2.66 + high + 0.62, at - long * 0.62), (0.02, 2.66 + high + 0.62, at - long * 0.62)]], "gold")
    m.at = np.zeros(3)


def claws(m, z, name):
    """A paw on the water line, three claws of gold."""
    m.at = V(0, 0, z)
    for _ in m.both(name):
        with m.only(0, 2):
            horn(m, [(2.35, 2.55, -1.15), (2.95, 2.35, -0.55), (3.02, 1.55, 0.15)], 0.42, "scaleteam", 7, 4, 0.55)
        with m.only(0, 1):
            for x, zz in ((3.12, 0.65), (2.88, 0.80), (3.30, 0.35)):
                horn(m, [(3.02, 1.62, 0.12), ((3.02 + x) / 2 + 0.10, 1.66, (0.1 + zz) / 2 + 0.1), (x, 1.14, zz + 0.12)], 0.14, "gold", 5, 3, 0.1)
    m.at = np.zeros(3)


LINK = [(-3.35, 1.85, 2.72, 1.55, 1.05, 0.45), (-2.5, 2.55, 2.68, 2.20, 1.55, 0.14), (-1.0, 2.84, 2.66, 2.55, 1.90, 0.0), (1.0, 2.80, 2.66, 2.50, 1.85, 0.0)]


def link_hull(m, z, nose, **more):
    m.at = V(0, 0, z)
    hull = n.Hull(m, LINK + nose, side="enamel", low="keelred", upper="team", split=0.45, deck="teak", lip="gold", rake=0.4, bow=2.2, **more)
    with m.only(0, 1):
        for _ in m.both("rivets"):
            m.hose([hull.side(at, 0.45, 0.06) for at in (-3.2, -2.5, -1.0, 1.0, nose[0][0])], 0.05, "gold", 5)
    m.at = np.zeros(3)
    return hull


def joint(m, z, half=0):
    """Three hoops of gold around an axle. half: only what hangs at the end of a torn link."""
    with m.same("joint"):
        m.tube([0, 2.05, z - (0.6 if half else 1.25)], [0, 2.05, z + 1.25], 0.46, "gun", 10)
        for at, r in ((-0.72, 0.86), (0.0, 1.06), (0.72, 0.86)):
            if half and at < 0:
                continue
            with m.only(0, 2 if at else 3):
                hoop(m, (0, 2.05, z + at), (0, 0, 1), r - 0.26, r, 0.20, "gold", 10, keep=False)
        with m.only(0, 2):
            hoop(m, (0, 2.05, z + 0.36), (0, 0, 1), 0.3, 0.68, 0.10, "amberlamp", 12)


def dragon_head(m):
    """The head at the bow. The guns of the first link are its breath: they come out between its jaws."""
    # The skull, seen from above: broad between the horns, narrow at the nose.
    form = [(8.05, 1.30, 4.55, 3.15), (9.0, 1.62, 5.15, 3.55), (10.0, 1.62, 5.28, 4.00), (10.9, 1.22, 4.92, 4.12), (11.8, 0.86, 4.52, 4.10), (12.6, 0.84, 4.52, 4.02), (13.05, 0.46, 4.26, 4.04)]
    rings = [[(w * a, low + (top - low) * b, z) for a, b in ((0.80, 0), (1.0, 0.30), (0.86, 0.72), (0.42, 1.0), (-0.42, 1.0), (-0.86, 0.72), (-1.0, 0.30), (-0.80, 0))] for z, w, top, low in form]
    m.loft(rings, "scaleteam", "gun", crease=35, coarse=(range(7), range(8)))
    # The lower jaw.
    jaw = [(8.6, 1.25, 3.30, 2.75), (10.2, 1.18, 3.26, 2.80), (11.6, 0.80, 3.30, 2.95), (12.75, 0.42, 3.50, 3.22)]
    with m.only(0, 2):
        m.loft([[(w * a, low + (top - low) * b, z) for a, b in ((0.6, 0), (1.0, 0.7), (0.9, 1.0), (-0.9, 1.0), (-1.0, 0.7), (-0.6, 0))] for z, w, top, low in jaw], "scaleteam", "gun", crease=35, coarse=(range(4), range(6)))
    with m.only(0, 2):
        m.box([0, 3.66, 9.1], [2.2, 0.75, 0.5], "ember", bottom=True)    # the fire in its throat
        m.sheet([[(-0.62, 3.32, 11.7), (0.62, 3.32, 11.7)], [(-0.80, 3.30, 9.4), (0.80, 3.30, 9.4)]], "red")
    for _ in m.both("face"):
        # Lips and teeth.
        with m.only(0, 2):
            m.hose([(1.62, 4.02, 9.5), (1.60, 4.12, 10.1), (1.22, 4.16, 10.95), (0.88, 4.14, 11.8), (0.80, 4.08, 12.6), (0.40, 4.10, 13.02)], 0.085, "gold", 5)
        with m.only(0, 1):
            for x, z, long in ((0.74, 12.45, 0.52), (0.80, 11.95, 0.34), (0.92, 11.45, 0.34), (1.06, 10.95, 0.30), (1.24, 10.5, 0.28)):
                m.tube([x, 4.12, z], [x * 0.97, 4.12 - long, z - 0.05], 0.10, "plain", 5, ends=False, thin=0.01)
            for x, z, long in ((0.46, 12.55, 0.42), (0.70, 11.75, 0.28), (0.90, 11.2, 0.26)):
                m.tube([x, 3.40, z], [x, 3.40 + long, z], 0.09, "plain", 5, ends=False, thin=0.01)
        # Eyes under heavy brows.
        ball(m, (1.24, 4.86, 10.55), 0.34, "amberlamp", 10, 6)
        with m.only(0, 2):
            horn(m, [(0.72, 4.98, 11.5), (1.28, 5.34, 10.6), (1.60, 5.50, 9.6), (1.95, 5.72, 8.9)], 0.24, "gold", 6, 5, 0.1)
            m.disc([1.50, 4.86, 10.70], unit([0.86, 0.1, 0.42]), 0.12, "black", 6)
            ball(m, (0.46, 4.56, 12.62), 0.24, "gold", 8, 5)
            # Whiskers.
            horn(m, [(0.70, 4.35, 12.5), (1.50, 4.10, 12.9), (2.35, 4.35, 12.1), (2.70, 4.95, 10.9), (3.0, 5.0, 9.9)], 0.10, "gold", 5, 8, 0.15)
        # Horns like those of a deer.
        horn(m, [(0.70, 5.10, 9.5), (1.00, 5.72, 8.6), (1.35, 5.75, 7.4), (1.75, 5.95, 6.2)], 0.25, "gold", 7, 6, 0.12)
        with m.only(0, 2):
            horn(m, [(1.08, 5.72, 8.3), (1.62, 5.85, 7.9), (2.05, 5.95, 7.2)], 0.16, "gold", 6, 4, 0.12)
        # The mane: flames that blow back from the cheeks.
        for k, (x, y, z, dx, dy, long, wide) in enumerate(((1.42, 3.45, 9.3, 1.55, -0.25, 2.5, 0.46), (1.52, 4.0, 9.0, 1.35, 0.15, 2.7, 0.50), (1.42, 4.5, 8.7, 1.05, 0.50, 2.6, 0.50), (1.0, 4.85, 8.4, 0.60, 0.62, 2.4, 0.46))):
            up = unit(V(-0.35, 1, 0)) if k > 1 else unit(V(0.45, 1, 0))
            a, b = V(x, y, z), V(x + dx, y + dy, z - long)
            mid = (a + b) / 2 + V(0.28, 0.10, 0)
            thick = np.cross(unit(b - a), up) * 0.16
            with m.only(0, 3 if k == 1 else 2):
                plate(m, [a - up * wide, mid - up * wide * 0.9, b, mid + up * wide * 0.8, a + up * wide], thick, "team" if k % 2 else "gold", 0.03, "gold")
    # A crest on the skull.
    with m.only(0, 2):
        for z, h in ((10.7, 0.34), (9.9, 0.48), (9.1, 0.60)):
            plate(m, [(0.07, 4.9 + (10.9 - z) * 0.14, z + 0.35), (0.07, 4.75, z - 0.5), (0.07, 5.10 + h + (10.9 - z) * 0.10, z - 0.72)], (-0.14, 0, 0), "gold")


def ninelink():
    """A dragon that swims: three links on golden joints, scales on their backs, a head with horns, whiskers and a mane whose breath is two guns, and a tail like the fin of a carp."""
    m = ship(1024, 302)
    round_nose = [(2.3, 2.30, 2.70, 1.90, 1.25, 0.15), (3.1, 1.30, 2.76, 0.90, 0.55, 0.50), (3.45, 0.06, 2.80, 0.05, 0.04, 0.90)]
    for z in (-9.0, 0.0):
        with m.same("link"):
            link_hull(m, z, round_nose)
        claws(m, z + 1.2, "paw")
    link_hull(m, 9.0, [(2.2, 2.05, 2.78, 1.55, 0.95, 0.20), (3.3, 1.10, 2.90, 0.62, 0.32, 0.65), (4.1, 0.06, 3.0, 0.05, 0.04, 1.30)])
    for _ in m.both("front ports"):
        with m.only(0, 1):
            for z in (-10.9, -9.7, -8.5, -1.9, -0.7, 0.5, 7.0, 8.2):
                x = 2.72 if abs(z % 9 - 4.5) > 3 else 2.55
                m.tube([x - 0.2, 1.95, z], [x + 0.03, 1.95, z], 0.20, "gold", 10)
                m.disc([x + 0.035, 1.95, z], [1, 0, 0], 0.14, "amberlamp", 10)
    for z in (-4.5, 4.5):
        joint(m, z)
    twin_guns(m, -9.0, 0)
    twin_guns(m, 0.0, 1)
    back = [(2.02, 2.05, 0.95, 0.95), (2.72, 1.45, 0.70, 0.85), (-1.98, 2.35, 1.05, 0.95), (-2.72, 1.95, 0.85, 0.85)]
    scales(m, 0.0, back, "back")
    scales(m, -9.0, back[:2], "rear")
    with m.only(0, 2):
        n.barbette(m, 0, 2.68, 0.0, 1.50, 0.36, "gun")
        n.barbette(m, 0, 2.68, -9.0, 1.50, 0.36, "gun")
    # The neck.
    scales(m, 9.0, [(-1.15, 1.75, 1.95, 0.95), (-1.95, 2.05, 1.45, 0.95), (-2.75, 1.90, 0.95, 0.85)], "neck")
    dragon_head(m)
    m.at = V(0, 0, 9.0)
    for x in (-0.36, 0.36):
        n.barrel(m, x, 3.70, 0.3, 3.5, 0.125, 0.0, "gun", "gun", "gold", "breath")
    m.at = np.zeros(3)
    claws(m, 8.3, "paw")
    # The house of the helmsman, and the tail behind it.
    a, b = n.plan(1.05, -10.75, -12.05, 0.35), n.plan(0.95, -10.8, -12.0, 0.35)
    walls = n.house(m, a, 2.70, 4.20, b, "enamel", "slate", lip="gold", over=0.08)
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.05, 0.95), (0.50, 0.90), 0.5, "litpane", "gold")
    pagoda(m, -11.4, 4.30, 1.15, 0.62, "helm roof")
    n.navlamps(m, 1.36, 3.95, -11.4, 0.22)
    for _ in m.both("tail"):
        for k, (x, y, z, w) in enumerate(((0.55, 4.15, -13.1, 0.34), (1.60, 3.80, -13.1, 0.42), (2.45, 3.25, -12.55, 0.38))):
            a, c = V(0.25 + k * 0.42, 2.78, -11.3), V(x, y, z)
            way = unit(c - a)
            side = unit(np.cross(way, V(0, 1, 0.2)))
            mid = a + (c - a) * 0.58
            with m.only(0, 3):
                plate(m, [a - side * 0.16, mid - side * w, c, mid + side * w, a + side * 0.16], (0, -0.13, 0), "gold" if k == 1 else "team", 0.02, "gold")
    # A fan of gold turns over the tail house and looks for ships.
    m.part = 3
    with m.only(0, 2):
        for u in np.linspace(-1.1, 1.1, 5):
            bar(m, (0, 5.32, -11.4), (0.80 * np.sin(u), 5.32 + 0.60 * np.cos(u), -11.4), 0.16, 0.07, "gold", up=(0, 0, 1))
        m.hose([(0.80 * np.sin(u), 5.32 + 0.60 * np.cos(u), -11.4) for u in np.linspace(-1.1, 1.1, 5)], 0.05, "gold", 5)
    m.part = 0
    return m


def ninelink_part():
    """One link that fights on alone, with half a joint at its end and two horns at its bow."""
    m = ship(512, 303)
    hull = link_hull(m, 0.0, [(2.2, 2.20, 2.76, 1.70, 1.05, 0.20), (3.3, 1.15, 2.92, 0.65, 0.35, 0.65), (4.1, 0.06, 3.10, 0.05, 0.04, 1.30)])
    hull.ports((-1.9, -0.7, 0.5), 0.45, 0.14, "amberlamp", "gold")
    claws(m, 1.2, "paw")
    n.barbette(m, 0, 2.68, 0.0, 1.50, 0.36, "gun")
    twin_guns(m, 0.0, 1)
    scales(m, 0.0, [(2.02, 1.90, 0.62, 0.95), (-1.98, 2.35, 1.05, 0.95), (-2.72, 1.95, 0.85, 0.85)], "back")
    joint(m, -3.75, 1)
    for _ in m.both("bow"):
        ball(m, (1.02, 2.86, 3.28), 0.24, "amberlamp", 8, 5)
        with m.only(0, 2):
            horn(m, [(0.95, 3.05, 3.1), (1.45, 3.45, 2.4), (1.95, 3.40, 1.5), (2.45, 3.60, 0.7)], 0.17, "gold", 6, 5, 0.12)
            horn(m, [(0.35, 2.85, 3.85), (1.1, 2.7, 4.1), (1.75, 2.9, 3.5), (2.2, 3.1, 2.7)], 0.075, "gold", 5, 6, 0.15)
    n.navlamps(m, 2.78, 2.95, -0.4, 0.18)
    m.part = 3
    with m.only(0, 2):
        for t in np.arange(3) * TURN / 3:
            bar(m, (0, 5.12, 0), (0.62 * np.sin(t), 5.12, 0.62 * np.cos(t)), 0.20, 0.06, "gold", thin=0.5)
    m.part = 0
    return m


# ---- Egypt ----

def noonday():
    """A barque for the sun: bow and stern rise like bundles of reed that open into golden flowers, and between two pavilions a mirror as high as a house gathers the light into one burning point."""
    m = ship(1024, 304)
    hull = n.Hull(m, [(-12.3, 0.55, 3.75, 0.40, 0.25, 1.05), (-11.0, 1.60, 3.30, 1.25, 0.80, 0.45), (-8.5, 2.95, 2.92, 2.60, 1.80, 0.10), (-5.0, 3.80, 2.72, 3.55, 2.60, 0.0), (-1.4, 4.02, 2.68, 3.80, 2.85, 0.0), (2.5, 3.80, 2.74, 3.50, 2.55, 0.0),
                      (6.0, 3.05, 2.92, 2.65, 1.80, 0.05), (9.0, 1.95, 3.26, 1.50, 0.90, 0.30), (11.2, 0.95, 3.65, 0.62, 0.35, 0.75), (12.5, 0.10, 3.95, 0.07, 0.05, 1.45)],
                  side="reed", low="coppered", upper="team", split=0.58, deck="teak", lip="gold", rake=0.5)
    n.field(m, hull, 6.4, 10.6, "team", 0.40)
    n.field(m, hull, -11.4, -9.7, "team", 0.40, columns=3)
    hull.rail(-9.6, -7.4, -5.0, -2.4, high=0.6)
    hull.rail(0.2, 2.6, 5.0, 7.4, high=0.6)
    # Bow and stern.
    def stalk(points, name):
        path = curve(points, 8)
        ways = [unit(path[min(k + 1, 7)] - path[max(k - 1, 0)]) for k in range(8)]
        rows = []
        for k, (p, way) in enumerate(zip(path, ways)):
            across = np.cross(V(1, 0, 0), way)
            r = 0.62 - 0.40 * k / 7
            rows.append([p + r * (V(1, 0, 0) * np.cos(u) * (0.75 if k < 3 else 1) + across * np.sin(u)) for u in np.arange(8)[::-1] * TURN / 8])
        m.sheet(rows, "reed", True, 60, coarse=(range(0, 8), range(0, 8, 2)))
        with m.only(0, 2):
            for k in (2, 4, 6):
                hoop(m, path[k], ways[k], 0.1, 0.70 - 0.40 * k / 7, 0.11, "gold", 10)
        # The flower at its end: a bell of twelve petals.
        end, way = path[-1], ways[-1]
        spindle(m, end, way, [(-0.10, 0.24), (0.30, 0.34), (0.72, 0.62), (1.02, 1.02)], "gold", 12, 30, keep=False)
        spindle(m, end, way, [(1.02, 1.02), (0.86, 0.60), (0.62, 0.16)], "team", 12, 30, cap="amberlamp", keep=False)
        with m.only(0, 2):
            _, a, b = around(way)
            for u in np.arange(12) * TURN / 12:
                o = a * np.cos(u) + b * np.sin(u)
                m.tube(end + way * 0.35 + o * 0.38, end + way * 1.10 + o * 1.10, 0.05, "gold", 4, ends=False)
    stalk([(0, 3.1, 11.0), (0, 4.4, 12.1), (0, 5.9, 12.35), (0, 7.1, 11.7), (0, 7.6, 10.9)], "bow")
    stalk([(0, 3.1, -10.8), (0, 4.5, -11.9), (0, 6.2, -12.3), (0, 7.7, -11.6), (0, 8.2, -10.7)], "stern")
    # Two oars to steer with, as on the old river ships.
    for _ in m.both("oar"):
        with m.only(0, 3):
            bar(m, (1.35, 5.3, -9.2), (3.05, 1.75, -11.4), 0.16, 0.16, "gold")
            plate(m, [(2.85, 2.35, -11.05), (3.25, 1.75, -10.95), (3.62, 0.55, -12.15), (3.36, 0.50, -12.55), (2.95, 1.55, -11.9)], (-0.10, -0.06, 0), "team", 0.02, "gold")
        with m.only(0, 2):
            m.tube([1.62, 3.05, -9.55], [1.62, 4.9, -9.55], 0.10, "gold", 6)
    # The pavilions: columns around a lit room, under a roof that is wider than they are.
    for name, z, w, l, high in (("aft", -7.55, 2.15, 1.60, 2.05), ("fore", 5.75, 1.75, 1.35, 1.45)):
        y = hull.deck(z)
        m.slab([(w + 0.25, z + l + 0.25), (w + 0.25, z - l - 0.25), (-w - 0.25, z - l - 0.25), (-w - 0.25, z + l + 0.25)], y, y + 0.26, "enamel", "saltcap", bevel=0.04)
        room = [(w * 0.72, z + l * 0.70), (w * 0.72, z - l * 0.70), (-w * 0.72, z - l * 0.70), (-w * 0.72, z + l * 0.70)]
        m.slab(room, y + 0.26, y + high, "enamel")
        walls = [n.quad(room, room, k, y + 0.26, y + high) for k in range(4)]
        n.glazing(m, walls, (0, 1, 2, 3), (0.08, 0.92), (0.22, 0.86), 0.5, "litpane", "gold")
        spots = [(x, zz) for x in (-w, w) for zz in np.linspace(z - l, z + l, 4)] + [(x, zz) for x in (-w / 3, w / 3) for zz in (z - l, z + l)]
        with m.only(0, 2):
            for x, zz in spots:
                with m.same("column " + name):
                    m.lathe([x, y + 0.26, zz], [(0.20, 0), (0.14, 0.16), (0.16, high - 0.80), (0.27, high - 0.42), (0.23, high - 0.26)], "gold", 8)
        roof = [(w + 0.42, z + l + 0.42), (w + 0.42, z - l - 0.42), (-w - 0.42, z - l - 0.42), (-w - 0.42, z + l + 0.42)]
        m.slab(roof, y + high, y + high + 0.20, "gold", bottom=True, bevel=0.03)
        m.slab([(x * 0.97, (zz - z) * 0.97 + z) for x, zz in roof], y + high + 0.20, y + high + 0.62, "team", "team", high=[(x * 0.80, (zz - z) * 0.80 + z) for x, zz in roof], bevel=0.04)
        with m.only(0, 2):
            m.slab([(x * 0.42, (zz - z) * 0.42 + z) for x, zz in roof], y + high + 0.60, y + high + 0.86, "gold", "enamel", bevel=0.03)
    n.navlamps(m, 2.62, 4.95, -7.0, 0.24)
    for _ in m.both("jars"):
        with m.only(0, 1):
            for x, z in ((2.55, 3.75), (2.95, 3.2), (2.7, -4.9), (3.1, -4.4)):
                with m.same("jar"):
                    m.lathe([x, 2.74, z], [(0.14, 0), (0.30, 0.32), (0.26, 0.58), (0.12, 0.70), (0.17, 0.80)], "oldwood", 8, cap="black")
    n.capstan(m, 0, 3.45, 9.6, 0.8, "gold")

    # The seat of the mirror: steps, and around them a wheel of small mirrors that never stops.
    m.lathe([0, 2.70, -1.4], [(2.62, 0), (2.62, 0.30), (2.10, 0.34), (2.10, 0.62), (1.55, 0.66), (1.40, 1.05)], ["gold", "enamel", "enamel", "gold", "enamel"], 20, cap="gun")
    m.part = 3
    hoop(m, (0, 2.86, -1.4), UP, 2.70, 3.05, 0.09, "gold", 20)
    with m.only(0, 2):
        for t in np.arange(10) * TURN / 10:
            m.place(3.10 * np.sin(t), 2.92, -1.4 + 3.10 * np.cos(t), t)
            with m.same("little mirror"):
                plate(m, [(-0.36, 0.05, 0.34), (0.36, 0.05, 0.34), (0.36, 0.52, -0.16), (-0.36, 0.52, -0.16)], (0, -0.05, -0.05), "sunglass", 0, "gold")
            m.place()
    # The mirror.
    m.part = 1
    way = unit([0, 0.42, 1.0])
    up = V(0, way[2], -way[1])
    c = V(0, 7.0, -1.4)
    at = lambda r, t, out: c + way * out + (V(1, 0, 0) * np.cos(t) + up * np.sin(t)) * r
    ring = lambda r, out, k=24, turned=0: [at(r, t + turned, out) for t in np.arange(k) * TURN / k]
    m.tube([0, 3.6, -1.4], [0, 4.35, -1.4], 1.05, "enamel", 14)
    for _ in m.both("fork"):
        m.sheet([[V(x, y, -1.4) + V(np.cos(b) * nx + 0, np.cos(b) * ny, np.sin(b) * 0.42) * 1.0 for b in np.arange(8) * TURN / 8] for x, y, nx, ny in ((0.7, 3.95, 0.05, 0.36), (2.3, 4.10, -0.12, 0.30), (3.55, 5.0, -0.26, 0.16), (3.95, 6.2, -0.28, 0.0), (3.95, 7.1, -0.24, 0.0))], "gold", True, 60, coarse=(range(5), range(8)))
        with m.only(0, 2):
            m.tube([3.62, 7.0, -1.4], [4.35, 7.0, -1.4], 0.42, "gun", 12, bevel=0.04)
            m.disc([4.36, 7.0, -1.4], [1, 0, 0], 0.26, "amberlamp", 10)
    m.sheet([ring(3.62, 0.62), ring(2.7, 0.18), ring(1.6, -0.12), ring(0.6, -0.25)], "sunglass", True, 60, coarse=(range(4), range(0, 24, 2)))
    m.face(ring(0.62, -0.24, 12), "amberlamp")
    m.sheet([ring(0.9, -0.62), ring(2.3, -0.36), ring(3.62, 0.30)], "team", True, 60, coarse=(range(3), range(0, 24, 2)))
    m.face(ring(0.9, -0.62, 12)[::-1], "gold")
    m.sheet([ring(r, o) for r, o in ((3.55, 0.28), (3.92, 0.34), (3.92, 0.64), (3.55, 0.66))], "gold", True, 30, coarse=(range(4), range(0, 24, 2)))
    with m.only(0, 2):
        for t in np.arange(8) * TURN / 8:
            bar(m, at(0.8, t, -0.66), at(3.7, t, 0.22), 0.16, 0.22, "gold", up=way)
    with m.only(0, 1):
        for t in np.arange(8) * TURN / 8 + TURN / 16:
            bar(m, at(0.5, t, -0.20), at(3.6, t, 0.66), 0.07, 0.10, "gold", up=way)
    # Rays: long ones of gold, short ones in the colour of the side.
    for k, t in enumerate(np.arange(24) * TURN / 24):
        long = k % 2 == 0
        with m.only(0, 3 if long else 2):
            r, half = (4.72, 0.115) if long else (4.38, 0.09)
            plate(m, [at(3.86, t - half, 0.58), at(r, t, 0.50), at(3.86, t + half, 0.58)], way * -0.20, "gold" if long else "team")
    # The point where the light meets, on three arms.
    m.part = 2
    focus = V(0, 8.40, 1.70)
    for t in (TURN / 4, TURN * 7 / 12, TURN * 11 / 12):
        with m.only(0, 2):
            m.hose([at(3.6, t, 0.6), at(2.6, t, 2.0), focus], 0.085, "gold", 5)
    ball(m, focus, 0.46, "melt", 12, 7)
    with m.only(0, 2):
        hoop(m, focus, way, 0.50, 0.66, 0.08, "gold", 12)
        hoop(m, focus, (1, 0, 0), 0.50, 0.62, 0.06, "gold", 12)
    m.part = 0
    return m


# ---- Iran ----

def sailteam(s):
    """Heavy cloth in the colour of the side, sewn from broad strips."""
    colour, *_ = paints.enamel(s, (0.88, 0.88, 0.88))
    seam = lines(s.a, 1.05, 0.05)
    fold = noise(s.P * [1, 0.5, 1], 1.3, 418) - 0.5
    return colour * (1 + 0.30 * fold - 0.22 * seam)[..., None], 0.95, 0.0, 0, 0.02 * fold


def rug(s):
    """A carpet with a border."""
    edge = smooth(0.28, 0.22, s.edge)[..., None]
    size = 0.42
    a, b = np.abs((s.a / size) % 1 - 0.5), np.abs((s.b / size) % 1 - 0.5)
    mark = smooth(0.40, 0.34, a + b)[..., None]
    field = V(0.50, 0.12, 0.09) * (1 - mark) + V(0.86, 0.62, 0.22) * mark
    return field * (1 - edge) + V(0.08, 0.34, 0.31) * edge, 0.95, 0.0, 0, 0


for _paint in (sailteam, rug):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"rug", "sailteam"}


def speedboat(m, name="boat"):
    """A small fast boat for two, with one rocket on its back. It fits on the davits of the dhow."""
    with m.same(name):
        rows = [(-1.75, 0.62, 0.62, 0.50, 0.12), (-0.6, 0.74, 0.62, 0.56, 0.05), (0.6, 0.66, 0.68, 0.42, 0.08), (1.5, 0.36, 0.78, 0.16, 0.30), (2.1, 0.03, 0.86, 0.02, 0.62)]
        for low, high, paint in ((0, 1, "enamel"), (1, 2, "team")):
            for s in (1, -1):
                cut = [[(s * k, b, z), (s * (k + (w - k) * 0.75), b + (h - b) * 0.55, z), (s * w, h, z)] for z, w, h, k, b in rows]
                grid = [[c[j] for c in cut[::-s]] for j in (low, high)]
                m.sheet(grid, paint, crease=50, coarse=(range(2), range(5)))
        z, w, h, k, b = rows[0]
        m.face([(-k, b, z), (-w, h, z), (w, h, z), (k, b, z)], "enamel")
        m.sheet([[(s * w * 0.99, h + 0.10 * (1 - abs(s)), z) for z, w, h, *_ in rows] for s in (-1, 0, 1)], "team", crease=50, coarse=(range(3), range(5)))
        m.box([0, 0.93, 0.15], [0.92, 0.46, 0.95], "glass", "enamel", taper=(0.72, 0.5), shift=(0, -0.12))
        with m.only(0, 2):
            for x in (-0.28, 0.28):
                m.box([x, 0.80, -1.72], [0.26, 0.62, 0.40], "gun", bevel=0.03)
            m.tube([0, 1.02, -1.35], [0, 1.24, 0.42], 0.20, "gun", 8)
            m.lathe([0, 0.6, -0.9], [(0.16, 0), (0.12, 0.42)], "gun", 6)
            m.tube([0, 1.24, 0.40], [0, 1.31, 0.86], 0.15, "orange", 8, thin=0.02)


def lateen(m, front, peak, clew, belly, name, thick=0.15):
    """A three-cornered sail under a slanting yard. It is full of wind, and from above one sees all of it."""
    f, p, c = V(*front), V(*peak), V(*clew)
    out = unit(np.cross(p - f, c - f))
    out = out * np.sign(out[1])
    us, vs = np.linspace(0.02, 1, 7), np.linspace(0, 1, 5)
    grid = np.array([[f + (p - f) * u * (1 - v) + (c - f) * u * v + out * belly * np.sin(np.pi * v) * np.sin(np.pi * u ** 0.9) for u in us] for v in vs])
    way = np.cross(grid[0, 3] - grid[0, 2], grid[1, 2] - grid[0, 2])
    if way @ out < 0:
        grid = grid[:, ::-1]
    rows, cols = [0, 2, 4], [0, 2, 4, 6]
    with m.whole():
        m.sheet(grid, "sailteam", crease=70, coarse=(rows, cols))
        m.sheet(grid[:, ::-1] - out * 0.12, "sailteam", crease=70, coarse=(rows, cols))
    a, b = f - (p - f) * 0.05, p + (p - f) * 0.06
    m.tube(a + UP * 0.05, (a + b) / 2 + UP * 0.12, thick * 0.8, "oldwood", 7, thin=thick * 1.25)
    m.tube((a + b) / 2 + UP * 0.12, b + UP * 0.05, thick * 1.25, "oldwood", 7, thin=thick * 0.5)
    with m.only(0, 1):
        for t in np.linspace(0.08, 0.96, 12):
            q = f + (p - f) * t
            spindle(m, q + UP * 0.06, p - f, [(-0.05, thick * 1.5), (0.05, thick * 1.5)], "rope", 7)
        m.hose([grid[k, -1] if way @ out >= 0 else grid[k, 0] for k in range(5)], 0.045, "rope", 4)
    return c


def lenj():
    """A dhow as large as a warship: oiled wood, bands of turquoise tiles, a carved stern full of light, a sail like a wing, four fast boats at her sides and rockets on the fore deck."""
    m = ship(1024, 307)
    hull = n.Hull(m, [(-11.5, 2.65, 4.45, 2.05, 1.30, 0.45), (-9.6, 3.10, 4.05, 2.60, 1.80, 0.16), (-7.0, 3.45, 3.45, 3.05, 2.30, 0.02), (-3.5, 3.60, 2.98, 3.25, 2.50, 0.0), (0.0, 3.58, 2.84, 3.20, 2.40, 0.0), (3.6, 3.30, 2.98, 2.75, 1.90, 0.02),
                      (6.6, 2.65, 3.35, 1.85, 1.05, 0.15), (9.0, 1.70, 3.95, 0.92, 0.45, 0.45), (11.0, 0.72, 4.75, 0.30, 0.15, 0.95), (12.2, 0.07, 5.45, 0.05, 0.04, 1.60)],
                  side="oldwood", low="coppered", upper="oldwood", split=0.62, deck="teak", lip="gold", rake=1.05, bow=5.6, inner="oldwood", bulwark=(6.0, 0.45))
    for _ in m.both("bands"):
        zs = [11.4, 10.2, 9.0, 7.6, 6.2, 4.0, 1.0, -2.0, -5.0, -7.6, -9.6, -11.4]
        with m.only(0, 3):
            m.sheet([[hull.side(z, s, 0.05) for z in zs] for s in (0.66, 0.92)], "turquoise", crease=60)
        with m.only(0, 2):
            for s in (0.62, 0.95):
                m.hose([hull.side(z, s, 0.07) for z in zs], 0.085, "gold", 5)
            m.hose([hull.side(z, 0.22, 0.04) for z in zs[1:]], 0.13, "oldwood", 5)
    hull.ports((-9.8, -8.6, -7.4, 5.4, 6.6, 7.8), 0.42, 0.16, "amberlamp", "gold")
    hull.anchor(9.7, 0.40, 0.8, "iron")
    # The stem ends in a carved head of a wave.
    with m.only(0, 3):
        horn(m, [(0, 4.9, 11.7), (0, 6.0, 12.1), (0, 6.7, 11.7), (0, 6.6, 11.1)], 0.30, "gold", 7, 6, 0.35)
    # The stern: a gallery with three lit arches, framed in gold.
    q = [V(2.02, 1.7, -11.52), V(-2.02, 1.7, -11.52), V(-2.60, 4.4, -11.52), V(2.60, 4.4, -11.52)]
    m.face([p + V(0, 0, -0.02) for p in q], "turquoise")
    with m.only(0, 2):
        for x in (-1.35, 0.0, 1.35):
            arch = [(x + 0.44, 2.25), (x - 0.44, 2.25), (x - 0.44, 3.20), (x - 0.28, 3.60), (x, 3.85), (x + 0.28, 3.60), (x + 0.44, 3.20)]
            m.face([(a, b, -11.60) for a, b in arch], "amberlamp")
            m.hose([(a, b, -11.60) for a, b in arch + arch[:1]], 0.075, "gold", 5)
        m.box([0, 2.05, -11.75], [4.3, 0.16, 0.5], "gold", bottom=True)
        m.box([0, 4.15, -11.62], [5.2, 0.22, 0.24], "gold", bottom=True)

    # The house on the high stern.
    low = [(2.35, -6.3), (2.20, -10.9), (-2.20, -10.9), (-2.35, -6.3)]
    y0 = 3.35
    m.slab(low, y0, 5.75, "oldwood", high=[(x * 0.97, z) for x, z in low], bevel=0.05)
    walls = [n.quad(low, [(x * 0.97, z) for x, z in low], k, y0, 5.75) for k in range(4)]
    n.glazing(m, walls, (3, 0, 2), (0.07, 0.93), (0.56, 0.86), 0.55, "litpane", "gold")
    for k in (3, 0, 2, 1):
        m.face([d.on(walls[k], x, y, 0.02) for x, y in ((0.03, 0.90), (0.97, 0.90), (0.97, 0.985), (0.03, 0.985))], "turquoise")
    with m.only(0, 2):
        d.plate(m, walls[3], (0.40, 0.60), (0.02, 0.50), 0.06, "gold", 0.02)
    m.slab([(2.75, -5.75), (2.62, -11.35), (-2.62, -11.35), (-2.75, -5.75)], 5.75, 6.00, "gold", "oldwood", bottom=True, bevel=0.04)
    m.slab([(2.60, -5.90), (2.48, -11.2), (-2.48, -11.2), (-2.60, -5.90)], 6.00, 6.10, "team", inset=0.0)
    with m.only(0, 2):
        m.face([(1.2, 6.13, -6.4), (1.2, 6.13, -8.9), (-1.2, 6.13, -8.9), (-1.2, 6.13, -6.4)], "rug")
    with m.only(0, 1):
        for _ in m.both("balusters"):
            m.hose([(2.52, 6.55, -5.95), (2.40, 6.55, -11.15)], 0.06, "gold", 5)
            for z in np.linspace(-5.95, -11.15, 10):
                m.tube([2.45, 6.1, z], [2.45, 6.55, z], 0.05, "oldwood", 5, ends=False)
        m.hose([(2.40, 6.55, -11.15), (-2.40, 6.55, -11.15)], 0.06, "gold", 5)
    n.navlamps(m, 2.72, 5.55, -6.2, 0.26)
    with m.only(0, 2):
        for _ in m.both("lanterns"):
            m.tube([2.2, 6.1, -11.1], [2.2, 7.0, -11.3], 0.05, "gold", 5)
            m.lathe([2.2, 6.95, -11.3], [(0.10, 0), (0.24, 0.12), (0.24, 0.42), (0.02, 0.66)], ["gold", "amberlamp", "gold"], 8)

    # The masts lean forward, and the sails hang across them.
    m.tube([0, 2.8, -0.4], [0, 10.4, 1.0], 0.27, "oldwood", 9, thin=0.17)
    with m.only(0, 2):
        for t in (0.2, 0.5, 0.9):
            spindle(m, (0, 2.8 + 7.6 * t, -0.4 + 1.4 * t), (0, 1, 0.18), [(-0.12, 0.31 - 0.08 * t), (0.12, 0.31 - 0.08 * t)], "gold", 9)
    c = lateen(m, (-1.75, 5.0, 4.9), (1.85, 12.2, -5.3), (-3.25, 6.7, -5.4), 1.45, "main")
    m.tube([0, 6.1, -8.6], [0, 9.6, -8.2], 0.18, "oldwood", 8, thin=0.12)
    e = lateen(m, (-1.05, 7.2, -6.6), (1.10, 10.9, -11.3), (-1.75, 7.4, -11.4), 0.55, "mizzen", 0.10)
    with m.only(0, 1), m.thin():
        for a, b in ((c, (-2.5, 6.1, -6.0)), (e, (-2.3, 6.5, -11.2)), ((0, 10.3, 1.0), (3.3, 3.0, -2.6)), ((0, 10.3, 1.0), (-3.3, 3.0, -2.6)), ((0, 10.3, 1.0), (3.2, 3.1, 2.6)), ((0, 10.3, 1.0), (-3.2, 3.1, 2.6)), ((-1.75, 5.0, 4.9), (-2.4, 3.4, 6.2)), ((0, 10.3, 1.0), (0, 5.4, 11.6))):
            m.tube(a, b, 0.030, "rope", 4, ends=False)

    # Two boats hang on each side.
    for s in (1, -1):
        for z in (-3.75, 1.35):
            m.at = V(s * 4.22, 2.55, z)
            speedboat(m, "hanging")
            m.at = np.zeros(3)
    for _ in m.both("davits"):
        with m.only(0, 2):
            for z in (-4.9, -2.7, 0.2, 2.4):
                m.hose([(3.35, 2.9, z), (3.45, 4.5, z), (3.85, 4.85, z), (4.22, 4.65, z), (4.22, 3.2, z)], 0.075, "gold", 5)
    # Life on deck: a carpet, jars, chests, coils.
    n.cargo_hatch(m, 0, 2.88, -3.6, 2.6, 2.4, "team", "oldwood", 4)
    with m.only(0, 2):
        m.face([(1.35, 2.96, 3.3), (1.35, 2.96, 0.7), (-1.35, 2.96, 0.7), (-1.35, 2.96, 3.3)], "rug")
    with m.only(0, 1):
        for x, z in ((1.6, -5.4), (2.2, -5.5), (-2.1, 3.4), (-2.6, 2.9)):
            with m.same("jar"):
                m.lathe([x, hull.deck(z), z], [(0.16, 0), (0.34, 0.34), (0.28, 0.62), (0.13, 0.74), (0.19, 0.84)], "turquoise", 8, cap="black")
        for x, z, t in ((-1.9, -5.4, 0.2), (2.0, 3.3, -0.3), (1.3, 3.7, 0.5)):
            m.place(x, hull.deck(z), z, t)
            with m.same("chest"):
                m.box([0, 0.28, 0], [0.85, 0.52, 0.55], "oldwood", bevel=0.04)
                m.box([0, 0.36, 0], [0.90, 0.09, 0.60], "gold")
            m.place()
        n.coil(m, 0.9, 2.86, 1.9)
        n.coil(m, -1.0, 2.86, 1.6, 0.44)
    m.slab([(x, z) for x, z in ((1.9, 4.6), (1.9, 3.95), (-1.9, 3.95), (-1.9, 4.6))], 2.95, 3.42, "oldwood", "team", bevel=0.03)

    # Four rockets on a turning rack.
    m.lathe([0, 3.18, 6.4], [(1.35, -0.1), (1.35, 0.30), (1.15, 0.38)], ["gold", "gun"], 14, cap="gun")
    m.part = 1
    m.lathe([0, 3.55, 6.4], [(0.80, 0), (0.62, 0.50)], "gun", 10, cap="gun")
    way = unit([0, 0.28, 1.0])
    up = V(0, way[2], -way[1])
    c = V(0, 4.90, 7.60)
    for _ in m.both("cheeks"):
        plate(m, [(1.10, 3.85, 5.6), (1.10, 3.85, 7.0), (1.10, 5.05, 6.9), (1.10, 5.05, 6.0)], (-0.16, 0, 0), "team", 0.03, "gold")
    m.part = 2
    bar(m, c - way * 2.2, c - way * 0.35, 0.40, 1.30, "gun", 0.03, up=up)
    for x in (-0.47, 0.47):
        for y in (-0.36, 0.36):
            tip = c + V(x, 0, 0) + up * y
            with m.same("rocket"):
                m.tube(tip - way * 2.45, tip, 0.33, "oldwood", 10)
                with m.only(0, 2):
                    for t in (-2.3, -1.2, -0.14):
                        spindle(m, tip + way * t, way, [(-0.09, 0.38), (0.09, 0.38)], "gold", 10)
                    m.disc(tip + way * 0.006, way, 0.27, "black", 10)
                with m.only(0, 1):
                    spindle(m, tip - way * 0.25, way, [(0, 0.22), (0.18, 0.17), (0.42, 0.02)], "orange", 8)
    bar(m, c + up * 0.80 - way * 2.1, c + up * 0.80 - way * 0.3, 1.55, 0.12, "team", 0.03, up=up)
    m.part = 0
    # A radar, for a dhow must see too.
    m.part = 3
    m.tube([1.75, 6.1, -6.6], [1.75, 7.0, -6.6], 0.09, "gun", 6)
    m.box([1.75, 7.10, -6.6], [1.5, 0.26, 0.16], "gold", bottom=True, bevel=0.03)
    m.part = 0
    return m


def side_lamp(m, x, y, z, paint, radius=0.075):
    """A lamp of a small boat: a round glass in a socket, with a cage of four thin bars and a cap. y: where it stands."""
    with m.only(0, 2):
        m.lathe([x, y, z], [(radius * 1.25, 0), (radius * 1.25, radius * 0.7), (radius, radius * 0.9)], "gun", 8)
        m.lathe([x, y + radius * 0.8, z], [(radius * 0.92, 0), (radius, radius * 0.8), (radius * 0.80, radius * 1.7), (radius * 0.2, radius * 2.1)], paint, 8, cap=paint)
    with m.only(0, 1):
        for t in np.arange(4) * TURN / 4 + 0.4:
            way = V(np.cos(t), 0, np.sin(t))
            m.hose([V(x, y + radius * 0.6, z) + way * radius * 1.22, V(x, y + radius * 2.0, z) + way * radius * 1.22, V(x, y + radius * 3.0, z) + way * radius * 0.3], radius * 0.13, "gun", 3)
        m.lathe([x, y + radius * 2.85, z], [(radius * 0.45, 0), (radius * 0.40, radius * 0.22)], "gun", 6, cap="gun")


def lenj_boat():
    """One of her boats, a little larger than those that hang on her."""
    m = ship(512, 308)
    m.way, m.at = np.eye(3) * 1.35, V(0, 0.72, 0)
    speedboat(m)
    # From near she is a real boat: planks and lids on the deck, a rail of rubber, a windscreen, a rocket on its cradle, two motors with their legs.
    top = lambda x, z: np.interp(z, (-1.75, -0.6, 0.6, 1.5, 2.1), (0.62, 0.62, 0.68, 0.78, 0.86)) + 0.10 * (1 - min(1, abs(x) / np.interp(z, (-1.75, -0.6, 0.6, 1.5, 2.1), (0.62, 0.74, 0.66, 0.36, 0.05)))) + 0.004
    line = lambda *points: [(x, top(x, z), z) for x, z in points]
    for z0, z1, x0, x1 in ((0.85, 1.42, 0.24, 0.13), (-1.42, -0.95, 0.50, 0.55)):
        m.gap(line((-x0, z0), (0, z0), (x0, z0), (x1, z1), (0, z1), (-x1, z1)), UP, 0.022, closed=True)
        m.bolts(line((-x0 * 0.8, z0 + 0.06), (x0 * 0.8, z0 + 0.06), (-x1 * 0.75, z1 - 0.06), (x1 * 0.75, z1 - 0.06)), UP, 0.022)
    with m.only(0, 1):
        m.lathe([0, top(0, 1.15) - 0.01, 1.12], [(0.10, 0), (0.10, 0.03), (0.06, 0.05)], "steel", 10, cap="steel")
    for _ in m.both("near"):
        with m.only(0, 1):
            m.hose([(0.66, 0.60, -1.72), (0.765, 0.60, -0.6), (0.69, 0.655, 0.6), (0.39, 0.755, 1.5), (0.07, 0.845, 2.08)], 0.034, "gun", 5)
            m.hose([(0.54, 0.30, -1.70), (0.675, 0.27, -0.6), (0.55, 0.33, 0.6), (0.29, 0.50, 1.45)], 0.018, "steel", 4)
            # Frames of the screen, a grab rail on the roof, a seat behind it.
            m.tube([0.46, 0.72, 0.62], [0.335, 1.155, 0.265], 0.022, "gun", 5)
            m.tube([0.025, 0.72, 0.63], [0.018, 1.155, 0.268], 0.016, "gun", 4)
            m.hose([(0.26, 1.15, 0.16), (0.26, 1.21, 0.12), (0.26, 1.21, -0.12), (0.26, 1.15, -0.16)], 0.014, "steel", 4)
            m.box([0.38, 0.76, -0.62], [0.24, 0.12, 0.26], "orange", bottom=True, bevel=0.03)
            m.box([0.38, 0.90, -0.74], [0.24, 0.22, 0.06], "orange", bottom=True, bevel=0.02)
            # A motor: a band on its hood, a vent, the leg and the screw.
            m.box([0.28, 0.93, -1.72], [0.275, 0.05, 0.415], "steel", bevel=0.01)
            m.box([0.28, 0.32, -1.78], [0.08, 0.50, 0.16], "gun", bottom=True, bevel=0.015)
            m.tube([0.28, 0.13, -1.66], [0.28, 0.13, -1.96], 0.055, "gun", 7)
            m.disc([0.28, 0.13, -1.965], [0, 0, -1], 0.13, "steel", 9)
            m.hose([(0.20, 0.98, -1.52), (0.16, 1.02, -1.30), (0.18, 0.80, -1.10)], 0.018, "gun", 4)
            # Fins and clamps of the rocket, a cleat on the bow.
            m.solid([[(0.13, 1.02, -1.32), (0.36, 1.10, -1.38), (0.36, 1.12, -1.20), (0.14, 1.06, -0.98)], [(0.13, 1.045, -1.32), (0.14, 1.085, -0.98), (0.36, 1.145, -1.20), (0.36, 1.125, -1.38)]], "orange")
            m.box([0.20, top(0.2, 1.3) + 0.03, 1.36], [0.03, 0.05, 0.14], "steel", bevel=0.008)
        with m.baked():
            for t in (0.18, 0.5, 0.82):
                m.box([0.28 + 0.133, 0.70 + 0.26 * t, -1.72], [0.012, 0.025, 0.24], "black", bottom=True)
            for z in np.linspace(-1.5, 1.2, 12):
                m.bolts([(np.interp(z, (-1.75, -0.6, 0.6, 1.5), (0.61, 0.735, 0.655, 0.36)), np.interp(z, (-1.75, -0.6, 0.6, 1.5), (0.53, 0.53, 0.59, 0.69)), z)], (1, 0.15, 0), 0.016)
    with m.only(0, 1):
        for z in (-0.95, -0.35, 0.12):
            m.tube([0, 1.02 + (z + 1.35) * 0.124, z - 0.03], [0, 1.02 + (z + 1.35) * 0.124 + 0.007, z + 0.03], 0.222, "steel", 10, ends=False)
        m.box([0, 0.86, -0.12], [0.30, 0.30, 0.10], "gun", bottom=True, bevel=0.015)
    m.way, m.at = np.eye(3), np.zeros(3)
    with m.only(0, 2):
        for x, paint in ((0.62, "portlamp"), (-0.62, "starlamp")): side_lamp(m, x, 1.86, -0.35, paint)
        for _ in m.both("jetglow"):
            m.disc([0.38, 1.62, -2.6], [0, 0, -1], 0.10, "jetglow", 8)
    with m.only(0, 1):
        for _ in m.both("rail"):
            m.hose([(0.88, 1.6, -1.6), (0.92, 1.95, -0.9), (0.84, 2.0, 0.6), (0.5, 1.95, 1.7)], 0.03, "steel", 4)
        with m.thin():
            m.tube([0.45, 1.9, -1.0], [0.55, 3.0, -1.35], 0.025, "gun", 4, thin=0.01)
    _boat_gear(m)
    return m


def _boat_gear(m):
    """What a boat carries that is out for days: tyres on its sides, an arch with a lamp and a small radar, cans, a net, a rope, an anchor. And weed where the water stands."""
    zs = (-1.75, -0.6, 0.6, 1.5, 2.1)
    side = lambda z, y: V(np.interp(z, zs, (0.62, 0.74, 0.66, 0.36, 0.03)) * np.interp(y, (0.05, 0.35, 0.62), (0.55, 0.88, 1.0)), y, z) * 1.35 + [0, 0.72, 0]
    for s in (-1, 1):
        flip = V(s, 1, 1)
        rows = [[side(z, y) * flip + [s * 0.02, 0, 0] for y in ((0.14, 0.34) if s > 0 else (0.34, 0.14))] for z in np.linspace(-1.72, 1.55, 7)]
        with m.whole(): m.sheet(rows[::-1], "weed", crease=60)
        for z in (-1.15, -0.15, 0.85):    # old tyres as fenders, each on its rope
            p = side(z, 0.58) * flip + [s * 0.11, 0, 0]
            with m.only(0, 2), m.same("fender"):
                m.hose([p + [s * 0.02 * np.cos(2 * u), 0.20 * np.cos(u), 0.20 * np.sin(u)] for u in np.linspace(0, TURN, 9)], 0.075, "rubber", 6)
            with m.only(0, 1): m.hose([p + [0, 0.18, 0], side(z, 0.62) * flip + [s * 0.03, 0.06, 0], side(z, 0.60) * flip + [-s * 0.14, 0.08, 0]], 0.018, "rope", 4)
    # The arch behind the cabin: lamps, radar, a whip.
    with m.only(0, 2):
        m.hose([(-0.86, 1.58, -1.15), (-0.80, 2.35, -1.28), (-0.52, 2.72, -1.34), (0.52, 2.72, -1.34), (0.80, 2.35, -1.28), (0.86, 1.58, -1.15)], 0.055, "steel", 6)
        m.box([0, 2.88, -1.34], [0.74, 0.11, 0.17], "plain", bottom=True, bevel=0.03)
        m.lathe([0, 2.72, -1.34], [(0.07, 0), (0.07, 0.12)], "gun", 7)
        for x in (-0.36, 0.36): m.tube([x, 2.60, -1.36], [x, 2.60, -1.18], 0.10, "gun", 8), m.disc([x, 2.60, -1.172], [0, 0, 1], 0.085, "coollamp", 8)
    with m.only(0, 1), m.thin(): m.tube([-0.5, 2.72, -1.34], [-0.62, 4.0, -1.66], 0.02, "gun", 4, thin=0.008)
    for k in range(3):    # cans on one side
        m.place(0.62, 1.62, -1.02 + 0.27 * k, 1.57 + 0.06 * k)
        with m.only(0, 2), m.same("can"): m.box([0, 0.20, 0], [0.22, 0.38, 0.34], "orange", bevel=0.03)
        with m.only(0, 1): m.hose([(0, 0.39, 0.11), (0, 0.46, 0.08), (0, 0.46, -0.08), (0, 0.39, -0.11)], 0.016, "gun", 4)
        m.place()
    with m.only(0, 2):    # a net on the other, with its floats
        rng = np.random.default_rng(31)
        grid = np.array([[V(-0.74 + 0.36 * u + 0.04 * np.sin(k * 2.1), 1.64 + 0.20 * np.sin(np.pi * u) * (0.8 + 0.3 * np.sin(k * 1.7)) + rng.uniform(-0.02, 0.02), -0.55 + 0.26 * k) for u in np.linspace(0, 1, 5)] for k in range(6)])
        m.sheet(grid[::-1], "netting", crease=60)
        for k in (0, 2, 4): ball(m, grid[k][1] + [0, 0.05, 0], 0.075, "orange", 7, 5)
    top = 0.72 + 1.35 * 0.86
    with m.only(0, 1):
        m.hose([(0.20 * np.cos(u), top + 0.03 + 0.012 * u, 1.18 + 0.20 * np.sin(u)) for u in np.linspace(0, TURN * 3, 25)], 0.026, "rope", 4)
        m.tube([0.0, top + 0.10, 1.95], [0.0, top + 0.07, 2.55], 0.025, "gun", 5), m.hose([(-0.16, top + 0.17, 2.42), (-0.10, top + 0.07, 2.56), (0.10, top + 0.07, 2.56), (0.16, top + 0.17, 2.42)], 0.03, "gun", 5)


# ---- Pakistan ----

def bastion(m, x, z, y0, y1, radius, name, roof="team", teeth=8):
    """A round tower of salt that grows wider at its foot, with teeth and a roof."""
    with m.same(name):
        m.lathe([x, y0, z], [(radius * 1.18, 0), (radius * 0.98, (y1 - y0) * 0.55), (radius * 0.94, y1 - y0)], "salt", 14)
        m.lathe([x, y1, z], [(radius * 1.00, -0.18), (radius * 1.22, 0.10), (radius * 1.22, 0.42), (radius * 0.94, 0.42), (radius * 0.94, 0.10)], ["saltcap", "saltcap", "saltcap", "saltcap"], 14, cap="saltcap")
        with m.only(0, 2):
            for t in np.arange(teeth) * TURN / teeth:
                m.place(x + np.sin(t) * radius * 1.08, y1 + 0.40, z + np.cos(t) * radius * 1.08, t)
                m.box([0, 0.19, 0], [radius * 0.46, 0.40, radius * 0.28], "saltcap", bevel=0.03)
                m.place()
        if roof:
            # A flat roof in the colour of the side, one step, and a lamp of raw salt on it.
            m.lathe([x, y1 + 0.10, z], [(radius * 0.93, 0), (radius * 0.93, 0.16)], roof, 8, smooth=False, cap=roof)
            with m.only(0, 2):
                m.lathe([x, y1 + 0.24, z], [(radius * 0.52, 0), (radius * 0.52, 0.20)], "saltcap", 8, smooth=False, cap="saltcap")
                crystal(m, (x, y1 + 0.40, z), V(0.12, 1, 0.08), radius * 0.95, radius * 0.24, 5, "saltlight", 0.4)
            with m.only(0, 1):
                crystal(m, (x + radius * 0.16, y1 + 0.40, z - radius * 0.10), V(0.55, 1, -0.4), radius * 0.62, radius * 0.17, 5, "saltlight", 1.1)


def teeth(m, a, b, y, name, size=(0.62, 0.55, 0.42), step=1.15):
    a, b = V(*a), V(*b)
    count = max(1, int(round(np.linalg.norm(b - a) / step)))
    turned = np.arctan2(-(b - a)[1], (b - a)[0])
    for k in range(count):
        x, z = a + (b - a) * (k + 0.5) / count
        m.place(x, y, z, turned)
        with m.only(0, 2), m.same("tooth " + name):
            m.box([0, size[1] / 2, 0], size, "saltcap", bevel=0.04)
        m.place()


def saltkeep():
    """A fortress of rose salt that swims. A lamp burns behind its walls and the salt glows, round towers stand along them, a gate opens at the bow, and two heavy guns look out from the keep."""
    m = ship(1024, 299)
    hull = n.Hull(m, [(-11.6, 3.20, 2.70, 3.00, 2.30, 0.30), (-10.2, 3.95, 2.70, 3.70, 2.90, 0.08), (-6.0, 4.30, 2.70, 4.10, 3.30, 0.0), (0.0, 4.35, 2.70, 4.15, 3.40, 0.0), (6.0, 4.30, 2.72, 4.05, 3.10, 0.0),
                      (8.8, 3.80, 2.80, 3.35, 2.20, 0.06), (10.4, 2.80, 2.90, 2.20, 1.20, 0.22), (11.3, 1.55, 2.96, 1.05, 0.50, 0.50), (11.6, 0.08, 3.00, 0.06, 0.05, 0.80)],
                  side="enamel", low="keelred", upper="enamel", split=0.5, deck="slate", lip="saltcap", rake=0.25)
    n.field(m, hull, 9.2, 11.1, "team", 0.40, columns=3)
    n.bollards(m, hull, (-10.6, 9.5))
    hull.anchor(9.9, 0.45, 0.8)
    # Four feet, folded at its sides, for the day when it stands.
    for _ in m.both("feet"):
        for z in (-7.3, 5.2):
            with m.only(0, 3):
                m.box([4.42, 1.55, z], [0.62, 2.1, 2.3], "gun", bottom=True, bevel=0.08, taper=(0.8, 0.7))
            with m.only(0, 2):
                m.tube([4.55, 0.7, z - 0.55], [4.55, 2.9, z - 0.55], 0.17, "polished", 7)
                m.tube([4.55, 0.7, z + 0.55], [4.55, 2.9, z + 0.55], 0.17, "polished", 7)
                m.box([4.45, 2.62, z], [0.80, 0.34, 2.0], "warnline", bottom=True, bevel=0.04)
    # The wall.
    ring = lambda w, l, cx=0.62, cz=0.74: [(w * cx, l), (w, l * cz), (w, -l * cz), (w * cx, -l), (-w * cx, -l), (-w, -l * cz), (-w, l * cz), (-w * cx, l)]
    low, top = ring(4.02, 8.9), ring(3.78, 8.6)
    m.slab(low, 2.70, 4.75, "salt", "saltcap", high=top, bevel=0.09)
    edge = ring(3.62, 8.42)
    for k in range(8):
        if k != 7:
            teeth(m, edge[k], edge[(k + 1) % 8], 4.72, "wall")
    # A yard inside the wall, one step lower and dark, so that the keep stands free.
    for z, l in ((5.35, 1.35), (-6.35, 0.0)):
        if l:
            m.box([0, 4.78, z], [4.6, 0.05, l * 2], "slate")
    for _ in m.both("towers"):
        for z in (6.35, -6.35):
            bastion(m, 3.18, z, 2.70, 5.75, 1.08, "tower")
        for z in (2.2, -2.2):
            with m.only(0, 2):
                bastion(m, 3.78, z, 2.70, 4.85, 0.66, "bastion", None, 6)
        with m.only(0, 1):
            for z in (4.3, 0.0, -4.3):
                m.box([3.93, 3.75, z], [0.16, 0.78, 0.30], "amberlamp", bottom=True)
                m.box([3.93, 4.22, z], [0.26, 0.14, 0.62], "saltcap", bottom=True)
    # The gate: a broad opening between two slim towers, light behind its grille, a bridge that comes down on the bow.
    z = 8.95
    m.box([0, 4.05, z - 0.1], [3.0, 2.7, 1.0], "salt", "saltcap", bevel=0.07)
    arch = [(-0.82, 2.86), (0.82, 2.86), (0.82, 4.45), (0.55, 4.72), (-0.55, 4.72), (-0.82, 4.45)]
    m.face([(x, y, z + 0.42) for x, y in arch], "amberlamp")
    with m.only(0, 2):
        m.hose([(x * 1.08, y + (0.05 if y > 4 else 0), z + 0.42) for x, y in arch[1:] + arch[:1]], 0.12, "turquoise", 6)
        teeth(m, (-1.4, z + 0.2), (1.4, z + 0.2), 5.38, "gate", (0.42, 0.42, 0.32), 0.7)
        m.slab([(0.95, 11.0), (0.95, 9.4), (-0.95, 9.4), (-0.95, 11.0)], 2.98, 3.12, "oldwood", bevel=0.03)
    with m.only(0, 1):
        for x in (-0.55, -0.27, 0.0, 0.27, 0.55):
            m.tube([x, 2.9, z + 0.47], [x, 4.68, z + 0.47], 0.05, "iron", 4, ends=False)
        for y in (3.3, 3.75, 4.2):
            m.tube([-0.8, y, z + 0.49], [0.8, y, z + 0.49], 0.045, "iron", 4, ends=False)
        for _ in m.both("chains"):
            m.tube([1.0, 4.6, z + 0.42], [0.9, 3.12, 10.9], 0.05, "iron", 4, ends=False)
    for _ in m.both("gate towers"):
        with m.only(0, 2):
            bastion(m, 1.62, 8.95, 2.80, 5.55, 0.52, "gate tower", "team", 5)

    # The keep.
    k0, k1 = ring(2.72, 3.65, 0.6, 0.62), ring(2.45, 3.40, 0.6, 0.62)
    m.slab(k0, 4.75, 6.62, "salt", "saltcap", high=k1, bevel=0.08)
    walls = [n.quad(k0, k1, k, 4.75, 6.62) for k in range(8)]
    for k in (0, 2, 4, 6, 1, 5, 7, 3):
        q = walls[k]
        for x in ((0.3, 0.7) if k in (1, 5) else (0.5,)):
            w = 0.07 if k in (1, 5) else 0.10
            shape = [(x - w, 0.34), (x + w, 0.34), (x + w, 0.72), (x - w, 0.72)]
            with m.only(0, 2):
                m.face([d.on(q, a, b, 0.02) for a, b in shape], "amberlamp")
            with m.only(0, 1):
                m.hose([d.on(q, a, b, 0.03) for a, b in shape + shape[:1]], 0.05, "turquoise", 5)
    m.slab([(x * 1.06, z * 1.05) for x, z in k1], 6.60, 6.86, "team", "team", bottom=True, bevel=0.05)
    # The lamp behind the keep: one great crystal of salt that turns.
    m.lathe([0, 4.75, -5.95], [(1.30, 0), (1.18, 0.70), (1.35, 0.80), (1.35, 1.00)], ["salt", "saltcap", "team"], 12, cap="gun")
    m.part = 3
    crystal(m, (0, 5.75, -5.95), UP, 2.75, 0.80, 7, "saltlight", 0.2, 0.60)
    with m.only(0, 2):
        for t in np.arange(3) * TURN / 3:
            crystal(m, (0.62 * np.sin(t), 5.70, -5.95 + 0.62 * np.cos(t)), V(0.45 * np.sin(t), 1, 0.45 * np.cos(t)), 1.45, 0.32, 5, "saltlight", t)
    m.part = 0
    n.navlamps(m, 3.95, 4.35, 7.0, 0.26)
    n.mast(m, 1.75, 4.75, -7.6, 3.0, 0.6, 0.0, (0.6, 0.9), 1.1)
    n.crane(m, -2.2, 2.75, -9.9, 2.4, 2.8, 0.5, 0.7, "pale", "yellow", "team", 0.9, 0.24)
    n.winch(m, 1.6, 2.75, -10.2, 0.3, 0.9, "rope", "pale")

    # The guns.
    m.lathe([0, 6.84, 0.2], [(2.05, 0), (2.05, 0.18), (1.90, 0.26)], "gun", 18, cap="gun")
    m.part = 1
    low = [(1.30, 2.55), (1.95, 1.35), (1.95, -1.15), (1.15, -2.15), (-1.15, -2.15), (-1.95, -1.15), (-1.95, 1.35), (-1.30, 2.55)]
    high = [(0.98, 1.70), (1.48, 0.95), (1.48, -0.85), (0.88, -1.55), (-0.88, -1.55), (-1.48, -0.85), (-1.48, 0.95), (-0.98, 1.70)]
    m.slab(low, 7.10, 7.42, "gun", bevel=0.03)
    m.slab(low, 7.42, 8.60, "enamel", "team", high=high, bevel=0.10)
    m.slab([(x * 0.62, z * 0.62) for x, z in high], 8.60, 8.80, "team", bevel=0.04)
    with m.only(0, 2):
        for _ in m.both("turret"):
            d.hatch(m, 1.0, 8.60, -0.35, 0.27, scopes=3, material="polished")
            m.box([1.86, 8.0, 0.1], [0.42, 0.62, 1.5], "gun", bevel=0.05)
            m.disc([1.9, 8.0, 0.87], [0, 0, 1], 0.22, "amberlamp", 8)
            m.box([0.62, 7.95, 2.15], [0.80, 0.86, 0.85], "pale", bevel=0.06, taper=(0.9, 0.7))
    m.part = 2
    for x in (-0.62, 0.62):
        n.barrel(m, x, 8.0, 2.2, 5.5, 0.27, 0.0364, "gun", "shadow", "polished")
    m.part = 0
    return m


def saltlight(s):
    """A lamp of rose salt."""
    vein = noise(s.P, 0.8, 419)
    face = 0.5 + 0.5 * np.sin(s.N[0] * 8.1 + s.N[2] * 5.7)
    hot = np.clip(0.25 + 0.5 * face + 0.7 * (vein - 0.4), 0, 1)[..., None]
    return V(0.92, 0.30, 0.13) * (1 - hot) + V(1.0, 0.66, 0.34) * hot, 0.3, 0.0, 0.20 + 0.18 * hot[..., 0], 0


paints.Paint.saltlight = staticmethod(saltlight)
paints.SOFT |= {"saltlight"}


# ---- Ukraine ----

def limb(m, a, b, thick, thin, paint="yellow", joint="gun"):
    """A piece of an arm between two joints, with a rod beside it."""
    a, b = V(*a), V(*b)
    bar(m, a, b, thick, thick * 1.25, paint, 0.05, thin / thick)
    way = unit(b - a)
    side = unit(np.cross(UP, way))
    top = np.cross(way, side)
    with m.only(0, 2):
        m.tube(a - side * thick * 0.75, a + side * thick * 0.75, thick * 0.92, joint, 10, bevel=0.03)
    with m.only(0, 1):
        m.tube(a + way * 0.3 - top * thick * 0.95, a + (b - a) * 0.52 - top * thick * 0.95, thick * 0.26, joint, 7)
        m.tube(a + (b - a) * 0.5 - top * thick * 0.95, a + (b - a) * 0.86 - top * thick * 0.60, thick * 0.15, "polished", 6)


def hearthlight():
    """A workshop that carries a fire over the sea. The fire burns open in a round hearth of brick between two great hands, two long arms at the bow reach out to help, and the chimneys behind feed cables on drums."""
    m = ship(1024, 300)
    hull = n.Hull(m, [(-12.4, 3.10, 2.55, 2.85, 2.10, 0.35), (-10.8, 3.60, 2.55, 3.40, 2.60, 0.10), (-6.0, 3.78, 2.58, 3.62, 2.90, 0.0), (0.0, 3.80, 2.66, 3.60, 2.90, 0.0), (4.0, 3.72, 2.86, 3.40, 2.50, 0.0),
                      (7.5, 3.25, 3.20, 2.60, 1.60, 0.06), (10.0, 2.25, 3.62, 1.45, 0.75, 0.30), (11.6, 1.15, 3.95, 0.55, 0.28, 0.70), (12.4, 0.07, 4.15, 0.05, 0.04, 1.15)],
                  side="enamel", low="keelred", upper="team", split=0.52, deck="teak", lip="pale", rake=0.5, bow=3.6, bulwark=(6.4, 0.62))
    hull.ports((-9.4, -8.0, -6.6, -5.2, -3.8, 5.4, 6.8, 8.2), 0.34, 0.18, "warmlamp", "polished")
    hull.anchor(9.6, 0.56, 0.95)
    hull.rail(-12.1, -10.8, -9.0, -6.0, high=0.7)
    n.bollards(m, hull, (-11.4, 7.0))
    n.field(m, hull, 7.0, 11.2, "team", 0.36)
    # Tyres along the side: it goes gently alongside others.
    for _ in m.both("tyres"):
        with m.only(0, 2):
            for z in (-10.4, -7.6, -1.4, 1.4, 4.2):
                x = hull.side(z, 0.45)[0]
                hoop(m, (x + 0.12, 2.05, z), (1, 0, 0), 0.24, 0.50, 0.16, "rubber", 10)

    # The hearth: a drum of brick with eight mouths, and coals in it that one sees from far above.
    z = -0.6
    m.lathe([0, 2.62, z], [(2.95, 0), (2.95, 0.34), (2.66, 0.44), (2.52, 1.85), (2.80, 2.00), (2.80, 2.34), (2.22, 2.44), (2.10, 1.70)], ["pale", "pale", "firebrick", "polished", "polished", "polished", "firebrick"], 24)
    m.lathe([0, 4.05, z], [(2.18, 0.0), (1.55, 0.36), (0.8, 0.62), (0.01, 0.72)], "hearthglow", 16)
    with m.only(0, 2):
        for t in np.arange(8) * TURN / 8 + TURN / 16:
            m.place(2.60 * np.sin(t), 3.10, z + 2.60 * np.cos(t), t)
            with m.same("mouth"):
                arch = [(-0.42, 0), (0.42, 0), (0.42, 0.52), (0.24, 0.84), (0, 0.95), (-0.24, 0.84), (-0.42, 0.52)]
                m.face([(x, y, 0.06 - y * 0.03) for x, y in arch], "ember")
                m.hose([(x * 1.1, y, 0.08 - y * 0.03) for x, y in arch[1:] + arch[:1]], 0.08, "polished", 5)
            m.place()
    # Two hands around the fire. Seen from above their fingers keep it.
    for _ in m.both("hand"):
        for k, (t, long) in enumerate(((0.62, 0.92), (1.08, 1.06), (1.57, 1.10), (2.06, 1.04), (2.52, 0.90))):
            o = V(np.sin(t), 0, np.cos(t))
            side = V(o[2], 0, -o[0])
            rows, path = [], [(2.98, 2.70, 0.40, 0.42), (3.42, 4.10, 0.40, 0.40), (3.38, 5.40, 0.37, 0.36), (2.82, 6.45 * (0.5 + 0.5 * long), 0.33, 0.30), (2.02, 7.05 * (0.5 + 0.5 * long), 0.24, 0.20)]
            c = V(0, 0, z)
            for i, (r, y, w, h) in enumerate(path):
                p = c + o * r + UP * y
                q = [c + o * path[j][0] + UP * path[j][1] for j in (max(i - 1, 0), min(i + 1, 4))]
                way = unit(q[1] - q[0])
                out = np.cross(side, way) * -1
                rows.append([p + side * w * a + out * h * b for a, b in ((-1, -0.6), (-0.7, 1), (0.7, 1), (1, -0.6))])
            grid = np.array(rows)
            if np.cross(grid[0, 1] - grid[0, 0], grid[1, 0] - grid[0, 0]) @ (grid[0, :].mean(0) - grid[0, 0]) > 0:
                grid = grid[:, ::-1]
            with m.only(0, 2 if k in (1, 3) else 3):
                m.sheet(grid[:4], "team", True, 30, coarse=(range(4), range(4)))
                m.sheet(grid[3:], "gold", True, 30, coarse=(range(2), range(4)))
                m.face(grid[4], "gold")
                m.face(grid[4][::-1], "gold")
            with m.only(0, 1):
                hoop(m, c + o * 3.42 + UP * 4.10, UP, 0.2, 0.56, 0.12, "gun", 8)
    # A damper of iron turns over the coals.
    m.part = 3
    m.lathe([0, 4.86, z], [(0.40, 0), (0.40, 0.20), (0.10, 0.34)], "iron", 10)
    for t in np.arange(6) * TURN / 6:
        a, b = V(np.sin(t), 0, np.cos(t)), V(np.cos(t), 0, -np.sin(t))
        c = V(0, 4.94, z)
        plate(m, [c + a * 0.3 - b * 0.10, c + a * 1.75 - b * 0.10, c + a * 1.75 + b * 0.42, c + a * 0.3 + b * 0.16], (0, -0.09, 0), "iron")
    with m.only(0, 2):
        hoop(m, (0, 4.92, z), UP, 1.72, 1.90, 0.08, "iron", 18)
    m.part = 0

    # The power house: two chimneys of brick, a boiler across, pipes to the hearth.
    for x in (-1.72, 1.72):
        with m.same("chimney"):
            m.lathe([x, 2.55, -7.6], [(1.42, 0), (1.36, 0.60), (1.12, 0.72), (0.98, 3.7), (1.00, 4.9), (1.22, 5.35), (1.22, 5.85), (0.92, 5.85), (0.86, 5.0)], ["pale", "pale", "firebrick", "team", "team", "gun", "gun", "black"], 16)
            m.disc([x, 7.75, -7.6], UP, 0.88, "ember", 12)
            with m.only(0, 2):
                for y, r in ((3.9, 1.16), (5.1, 1.08), (6.2, 1.04)):
                    hoop(m, (x, y, -7.6), UP, r - 0.12, r, 0.09, "polished", 14, keep=False)
    with m.only(0, 2):
        m.tube([-1.3, 3.6, -5.15], [1.3, 3.6, -5.15], 0.98, "enamel", 14, bevel=0.06)
    with m.only(0, 2):
        for x in (-0.8, 0.0, 0.8):
            hoop(m, (x, 3.6, -5.15), (1, 0, 0), 0.8, 1.05, 0.08, "polished", 14, keep=False)
        for _ in m.both("pipes"):
            m.hose([(0.7, 4.4, -5.15), (0.7, 5.0, -4.6), (0.9, 4.6, -3.6), (1.2, 4.2, -2.6)], 0.20, "gun", 7)
    # Drums with the cables that feed a base on land.
    for _ in m.both("drum"):
        with m.only(0, 2):
            m.tube([2.35, 3.72, -4.45], [3.35, 3.72, -4.45], 0.84, "yellow", 14)
        with m.only(0, 2):
            for x in (2.28, 3.42):
                m.tube([x - 0.07, 3.72, -4.45], [x + 0.07, 3.72, -4.45], 1.08, "gun", 14)
            m.box([2.85, 2.86, -4.45], [1.5, 0.5, 0.9], "gun", bevel=0.04)
            m.hose([(2.85, 3.05, -5.2), (2.9, 2.75, -6.2), (3.1, 2.74, -8.6), (2.6, 2.74, -10.6), (1.4, 2.74, -11.6)], 0.11, "orange", 6)
        with m.baked():
            for x in np.linspace(2.42, 3.28, 9):
                m.tube([x - 0.035, 3.72, -4.45], [x + 0.035, 3.72, -4.45], 0.87, "yellow", 24)
    # The yard at the stern: plates, wheels and a spare screw wait for those who need them.
    n.field(m, hull, -12.1, -9.9, "team", 0.5, columns=3)
    n.crane(m, 0, 2.60, -10.7, 0.6, 4.2, 0.6, 1.0, "pale", "yellow", "team", 1.3, 0.32)
    for _ in m.both("yard"):
        with m.only(0, 1):
            d.crate(m, 2.5, 2.62, -9.6, (0.9, 0.7, 0.7), "yellow", "crate")
            d.crate(m, 1.6, 2.62, -9.5, (0.7, 0.55, 0.6), "pale", "crate low")
    n.navlamps(m, 2.44, 5.30, 4.2, 0.24)

    # The bridge.
    a, b = n.plan(2.30, 6.5, 2.75, 1.1), n.plan(2.15, 6.3, 2.85, 1.05)
    walls = n.house(m, a, 2.80, 4.45, b, "enamel", "slate", lip="polished")
    n.lights(m, walls, (1, 3), 4, 0.55, 0.18, "warmlamp", (0.12, 0.88), "polished")
    n.door(m, walls[2], (0.42, 0.58), (0.04, 0.86))
    c, e = n.plan(1.95, 6.0, 3.05, 1.0), n.plan(2.20, 6.3, 2.95, 1.1)
    m.slab(c, 4.57, 5.55, "enamel", high=e, bevel=0.04, bottom=True)
    walls = [n.quad(c, e, k, 4.57, 5.55) for k in range(6)]
    n.glazing(m, walls, (5, 0, 4, 1, 3, 2), (0.04, 0.96), (0.26, 0.88), 0.62)
    m.slab(n.plan(2.42, 6.55, 2.75, 1.2), 5.55, 5.82, "team", inset=0.03, bottom=True, bevel=0.06)
    n.mast(m, 0, 5.8, 3.5, 2.2, 0.7, -0.3, (0.55, 0.9), 1.3)
    for _ in m.both("bridge roof"):
        n.searchlight(m, 1.35, 5.82, 5.5, 0.4, 0.32, "polished", "warmlamp")

    # The arms that help.
    for _ in m.both("arm"):
        m.lathe([2.35, 3.05, 7.35], [(0.70, -0.1), (0.70, 0.26), (0.46, 0.40), (0.42, 0.95)], ["gun", "gun", "enamel"], 12, cap="gun")
        a, b, c, e = V(2.35, 4.10, 7.35), V(3.75, 7.15, 8.0), V(3.10, 6.35, 11.0), V(2.15, 4.85, 12.1)
        limb(m, a, b, 0.52, 0.40)
        limb(m, b, c, 0.42, 0.30)
        with m.only(0, 2):
            m.tube(c - V(0.35, 0, 0), c + V(0.35, 0, 0), 0.30, "gun", 9, bevel=0.03)
            bar(m, c, e, 0.26, 0.26, "gun", 0.03)
            ball(m, e, 0.30, "gun", 9, 5)
            way = unit(e - c)
            for t in np.arange(3) * TURN / 3 + 0.5:
                _, u, v = around(way)
                o = u * np.cos(t) + v * np.sin(t)
                horn(m, [e + o * 0.15, e + o * 0.52 + way * 0.30, e + o * 0.42 + way * 0.85, e + o * 0.12 + way * 1.10], 0.15, "team", 5, 5, 0.3)
            m.disc(e + way * 0.31, way, 0.20, "warmlamp", 8)
    return m


# ---- North Korea ----

def night_net():
    """A trawler of the night. Black sides without an edge that shines, and over its back two folded wings of net on long bones, like those of a bat; on every tip hangs a small green lamp."""
    m = ship(1024, 305)
    hull = n.Hull(m, [(-9.6, 2.35, 2.35, 2.85, 2.00, 0.30), (-8.2, 2.60, 2.35, 3.20, 2.40, 0.08), (-4.0, 2.75, 2.38, 3.50, 2.60, 0.0), (0.0, 2.70, 2.44, 3.40, 2.30, 0.0), (3.6, 2.15, 2.56, 2.70, 1.60, 0.03),
                      (6.6, 1.30, 2.74, 1.65, 0.80, 0.18), (8.8, 0.52, 2.90, 0.70, 0.30, 0.45), (10.0, 0.05, 3.00, 0.06, 0.04, 0.80)],
                  side="night", low="coppered", upper="night", split=0.55, deck="slate", lip="iron", rake=-0.35, bow=4.0, boot="black", seam="iron")
    n.field(m, hull, 4.6, 8.4, "team", 0.26)
    n.bollards(m, hull, (5.0,))
    with m.only(0, 2):
        for _ in m.both("edge lights"):
            for z in (-8.6, -7.2, -5.8, -4.4, -3.0, -1.6, 4.6, 6.0, 7.4):
                p = V(*hull.side(z, 0.62, 0.02))
                m.box(p, [0.06, 0.09, 0.42], "netlamp", bottom=True)
    # The house: one long wedge with a slit of green light.
    low = [(0.30, 5.0), (1.55, 1.7), (1.75, -2.6), (1.15, -3.9), (-1.15, -3.9), (-1.75, -2.6), (-1.55, 1.7), (-0.30, 5.0)]
    mid = [(0.22, 3.7), (1.22, 1.15), (1.38, -2.4), (0.92, -3.5), (-0.92, -3.5), (-1.38, -2.4), (-1.22, 1.15), (-0.22, 3.7)]
    top = [(0.12, 1.6), (0.72, 0.35), (0.86, -2.1), (0.60, -2.9), (-0.60, -2.9), (-0.86, -2.1), (-0.72, 0.35), (-0.12, 1.6)]
    m.slab(low, 2.40, 3.25, "night", high=mid, bevel=0.04)
    m.slab(mid, 3.25, 3.95, "night", "team", high=top, bevel=0.04)
    walls = [n.quad(low, mid, k, 2.40, 3.25) for k in range(8)]
    for k in (0, 6, 1, 5):
        q = walls[k]
        a, b = (0.06, 0.985) if k in (0, 6) else (0.02, 0.60) if k == 1 else (0.40, 0.98)
        m.face([d.on(q, x, y, 0.02) for x, y in ((a, 0.62), (b, 0.62), (b, 0.86), (a, 0.86))], "netlamp")
    d.hatch(m, 0, 3.95, -1.0, 0.30, scopes=3, material="iron")

    # The wings. Three bones from one shoulder, net between them.
    for s in (1, -1):
        p = lambda x, y, z: V(s * x, y, z)
        root, front, heel = p(1.25, 3.55, 1.3), p(1.45, 2.95, 3.3), p(1.30, 3.10, -3.4)
        elbow = p(2.55, 4.95, 0.3)
        tips = [p(4.70, 4.10, -2.6), p(4.55, 4.25, -5.9), p(2.95, 4.50, -8.8)]
        with m.same("wing"):
            m.hose([front, elbow], 0.15, "iron", 6)
            m.hose([root, elbow], 0.11, "iron", 6)
        for t in tips:
            horn(m, [elbow, (elbow + t) / 2 + V(s * 0.25, 0.42, 0), t], 0.15, "iron", 6, 5, 0.35)
        with m.only(0, 2):
            ball(m, elbow, 0.24, "iron", 8, 5)
            for t in tips:
                ball(m, t + V(0, -0.22, 0), 0.21, "netlamp", 8, 5)
        # Skins between the bones, with a bay at their edge, as on the wing of a bat.
        pairs = [(front, tips[0], "team", 0.0), (tips[0], tips[1], "netting", 0.9), (tips[1], tips[2], "netting", 0.9), (tips[2], heel, "team", 0.6)]
        for a, b, paint, bay in pairs:
            edge = [a + (b - a) * u + (elbow - (a + b) / 2) * 0.22 * bay * np.sin(np.pi * u) + V(0, -0.14 * np.sin(np.pi * u), 0) for u in np.linspace(0, 1, 5)]
            inner = [elbow + (e - elbow) * 0.5 + V(0, 0.16, 0) for e in edge]
            start = [elbow + (e - elbow) * 0.02 for e in edge]
            grid = np.array([start, inner, edge])
            if np.cross(grid[1, 2] - grid[1, 1], grid[2, 1] - grid[1, 1])[1] < 0:
                grid = grid[:, ::-1]
            with m.whole():
                m.sheet(grid, paint, crease=60, coarse=(range(3), range(5)))
                m.sheet(grid[:, ::-1] - V(0, 0.13, 0), "netting" if paint == "netting" else "night", crease=60, coarse=(range(3), range(5)))
            with m.only(0, 1):
                m.hose(edge, 0.05, "rope", 5)

    # The stern: a great drum of net between two horns of iron, floats, the slide.
    m.box([0, 2.44, -7.1], [4.1, 0.10, 4.6], "black")
    m.tube([-1.45, 3.35, -6.3], [1.45, 3.35, -6.3], 0.88, "netting", 14)
    for _ in m.both("drum"):
        m.tube([1.45, 3.35, -6.3], [1.62, 3.35, -6.3], 1.18, "team", 14)
        with m.only(0, 2):
            m.box([1.85, 2.95, -6.3], [0.26, 1.2, 0.7], "iron", bevel=0.03)
            m.hose([(1.95, 2.4, -8.5), (1.95, 3.7, -9.1), (1.5, 4.15, -9.5), (0, 4.25, -9.6)], 0.15, "iron", 6)
            for x, z, r in ((0.5, -8.2, 0.34), (1.2, -8.0, 0.30), (0.95, -8.7, 0.32), (0.25, -8.9, 0.27)):
                ball(m, (x, 2.75, z), r, "orange", 8, 5)
    # One tube, on the port side; the starboard side has the spare floats.
    m.part = 2
    m.tube([3.2, 2.2, -1.6], [3.2, 2.2, 3.0], 0.36, "iron", 10)
    m.disc([3.2, 2.2, 3.005], [0, 0, 1], 0.28, "netlamp", 10)
    with m.only(0, 2):
        for z in (-1.4, 0.8, 2.85):
            hoop(m, (3.2, 2.2, z), (0, 0, 1), 0.3, 0.44, 0.12, "gun", 10)
    m.part = 0
    with m.only(0, 2):
        for z in (-0.6, 1.9):
            m.box([2.95, 1.95, z], [0.6, 0.35, 0.4], "iron", bottom=True)
        for z in (-1.2, -0.2, 0.8, 1.8):
            m.lathe([-3.12, 1.55, z], [(0.02, 0), (0.30, 0.16), (0.34, 0.42), (0.20, 0.72), (0.02, 0.80)], "orange", 8)
    n.navlamps(m, 1.80, 3.05, 0.2, 0.17)
    # A small ear turns above it all.
    m.tube([0, 3.9, -2.2], [0, 4.65, -2.35], 0.11, "iron", 6)
    m.part = 3
    plate(m, [(-0.72, 4.62, -2.30), (0.72, 4.62, -2.30), (0.52, 5.0, -2.38), (-0.52, 5.0, -2.38)], (0, 0, -0.10), "iron", 0.02, "gun")
    with m.only(0, 2):
        m.box([0, 4.80, -2.26], [0.5, 0.10, 0.05], "netlamp", bottom=True)
    m.part = 0
    return m


def snare():
    """What it leaves in the water: a heavy net of tarred rope between eight balls of green glass, sinkers of lead along its edge, weed that it has caught, and in the middle an iron buoy with a bell and a lamp."""
    m = ship(1024, 306)
    k = np.arange(8) * TURN / 8
    out = lambda r, t, y: V(r * np.sin(t), y, r * np.cos(t))
    far = [3.35, 3.55, 3.25, 3.45, 3.30, 3.60, 3.20, 3.50]    # made by hand: no two sides are as long
    for a in range(8):
        t, u, p, q = k[a], k[a] + TURN / 8, far[a], far[(a + 1) % 8]
        mid, low = (t + u) / 2, 1.20 + 0.07 * (a % 3)
        with m.whole():
            m.sheet([[out(0.7, t, 1.46), out(0.7, mid, 1.44), out(0.7, u, 1.46)], [out(2.0, t, 1.30), out(1.85, mid, low), out(2.0, u, 1.30)], [out(p, t, 1.46), out(2.75, mid, low + 0.06), out(q, u, 1.46)]][::-1], "netting", crease=70, coarse=(range(3), range(3)))
        with m.only(0, 2):
            m.hose([out(0.8, t, 1.52), out(2.0, t, 1.38), out(p, t, 1.54)], 0.10, "cordage", 6)
        with m.only(0, 2):
            m.hose([out(p, t, 1.52), out(2.75, mid, low + 0.12), out(q, u, 1.52)], 0.085, "cordage", 6)
        with m.only(0, 1):
            m.hose([out(1.95, t, 1.40), out(1.8, mid, low + 0.09), out(1.95, u, 1.40)], 0.055, "cordage", 5)
            m.hose([out(1.25, t, 1.46), out(1.18, mid, 1.38), out(1.25, u, 1.46)], 0.05, "cordage", 5)
            m.hose([out(1.25, mid, 1.40), out(2.0, mid, low + 0.09), out(2.75, mid, low + 0.12)], 0.05, "cordage", 5)
            # Sinkers of lead pull the edge down, each on a short end of rope.
            for s, w in ((0.30, 0.0), (0.70, 0.12)):
                x = out(p, t, 1.52) * (1 - s) + out(q, u, 1.52) * s
                x = x * [0.93, 1, 0.93]
                x[1] = low + 0.10
                m.lathe([x[0], x[1] - 0.18, x[2]], [(0.03, 0), (0.15, 0.05), (0.17, 0.20), (0.08, 0.30)], "gun", 7, cap="gun")
        # Weed that hangs over the ropes, and one fish of silver that is caught already.
        if a in (1, 4, 6):
            with m.only(0, 1):
                for n_, r in enumerate((1.5, 1.8, 2.15)):
                    c = out(r, t + 0.10, 1.36)
                    m.hose([c + [-0.35, 0.02, 0.1 * n_], c + [0, 0.13, 0], c + [0.38, 0.03, -0.12]], 0.045, "weed", 4)
        if a == 3:
            with m.only(0, 1):
                c = out(1.9, mid, low + 0.16)
                m.loft([[c + [w * np.cos(j), h * np.sin(j), z] for j in np.arange(6) * TURN / 6] for z, w, h in ((-0.42, 0.16, 0.02), (-0.28, 0.03, 0.03), (0.0, 0.09, 0.13), (0.28, 0.07, 0.09), (0.42, 0.01, 0.01))], "polished", ends=True, crease=50)
    for a, t in enumerate(k):
        p = out(far[a], t, 1.42)
        with m.same("float"):
            m.place(*p, t)
            # The ball itself is of real glass: see Dressing.cs. This one stands inside, for whoever sees it from far.
            m.lathe([0, 0, 0], [(0.02, -0.46), (0.33, -0.33), (0.46, 0.0), (0.33, 0.33), (0.02, 0.46)], "bottle", 8)
            m.lathe([0, 0, 0], [(0.30, 0.46), (0.33, 0.52), (0.20, 0.60)], "team", 10, cap="iron")
            with m.only(0, 1):
                for j in range(4):    # the ropes that hold it
                    w = j * TURN / 4 + 0.4
                    m.hose([[0.60 * np.cos(e) * np.sin(w), 0.60 * np.sin(e), 0.60 * np.cos(e) * np.cos(w)] for e in np.linspace(-1.45, 1.10, 6)], 0.045, "cordage", 5)
                m.hose([[0.61 * np.sin(e), 0.0, 0.61 * np.cos(e)] for e in np.linspace(0, TURN, 13)], 0.045, "cordage", 5)
            with m.only(0, 2):
                horn(m, [(0, -0.05, 0.50), (0, 0.24, 0.86), (0, 0.78, 0.84)], 0.12, "polished", 5, 4, 0.05)
            m.place()
    # The buoy: a riveted drum with a stripe in the colour of the side, four legs, a bell between them and a lamp on top.
    m.lathe([0, 0.62, 0], [(0.40, 0), (0.95, 0.40), (1.00, 0.74), (0.86, 1.10)], ["iron", "iron", "team"], 16, cap="iron")
    with m.only(0, 2):
        m.lathe([0, 1.34, 0], [(1.02, 0), (1.07, 0.05), (1.02, 0.12)], "rust", 16)
        for t in np.arange(4) * TURN / 4 + 0.4:
            m.tube(out(0.66, t, 1.70), out(0.30, t, 3.05), 0.065, "iron", 6, ends=False)
        m.hose([out(0.50, e, 2.35) for e in np.linspace(0, TURN, 13)], 0.045, "iron", 5)
        m.lathe([0, 2.98, 0], [(0.38, 0), (0.42, 0.06), (0.36, 0.12)], "team", 12, cap="iron")
        # The bell.
        m.lathe([0, 2.12, 0], [(0.35, 0), (0.29, 0.10), (0.22, 0.34), (0.14, 0.50), (0.05, 0.56)], "gold", 14)
        m.tube([0, 2.6, 0], [0, 3.0, 0], 0.04, "iron", 5)
        m.lathe([0, 1.96, 0], [(0.02, 0), (0.09, 0.07), (0.02, 0.18)], "iron", 6)
    m.lathe([0, 3.10, 0], [(0.20, 0), (0.24, 0.16), (0.18, 0.34), (0.02, 0.42)], "netlamp", 10)
    with m.only(0, 1):
        for t in np.arange(4) * TURN / 4:
            m.hose([out(0.28, t, 3.08), out(0.31, t, 3.34), out(0.02, t, 3.58)], 0.028, "iron", 4)
    m.part = 3    # a shade that goes around the lamp: it blinks to one side after the other
    with m.only(0, 2):
        m.sheet([[out(0.33, t, 3.12) for t in np.linspace(-0.8, 0.8, 5)], [out(0.33, t, 3.44) for t in np.linspace(-0.8, 0.8, 5)]], "gun", crease=60)
        m.sheet([[out(0.32, t, 3.44) for t in np.linspace(-0.8, 0.8, 5)], [out(0.32, t, 3.12) for t in np.linspace(-0.8, 0.8, 5)]], "gun", crease=60)
    m.part = 0
    return m


# ---- France ----

def ricochet():
    """A dart. A needle of a hull under one swept wing, floats at the tips, blades below that lift it out of the water, and behind it all a single great ring with a fan."""
    m = ship(1024, 297)
    hull = n.Hull(m, [(-8.4, 0.95, 2.20, 0.80, 0.55, 0.40), (-6.0, 1.30, 2.22, 1.08, 0.75, 0.10), (-2.0, 1.45, 2.26, 1.15, 0.80, 0.0), (2.0, 1.32, 2.36, 0.95, 0.60, 0.05), (5.0, 0.92, 2.46, 0.55, 0.32, 0.30), (7.4, 0.42, 2.56, 0.20, 0.12, 0.75), (9.0, 0.04, 2.62, 0.03, 0.02, 1.40)],
                  side="enamel", low="gun", upper="team", split=0.50, deck="enamel", lip="pale", rake=0.9, bow=4.6, boot="pale")
    # The back: a long drop, with glass over the crew.
    drop = [(-7.6, 0.62, 2.95), (-5.6, 0.92, 3.28), (-3.2, 1.12, 3.52), (-1.0, 1.14, 3.58), (0.9, 0.98, 3.40), (2.3, 0.66, 2.92), (3.1, 0.30, 2.50)]
    section = lambda w, top, z, y=2.22: [(w * a, y + (top - y) * b, z) for a, b in ((1, 0), (0.93, 0.50), (0.62, 0.88), (0, 1), (-0.62, 0.88), (-0.93, 0.50), (-1, 0))]
    m.sheet([section(w, top, z) for z, w, top in drop][::1], "enamel", crease=60, coarse=(range(7), range(0, 7)))
    m.sheet([section(w * 0.92, top + 0.09, z, 2.75) for z, w, top in ((-1.9, 0.80, 3.40), (-1.3, 1.08, 3.62), (-0.2, 1.06, 3.62), (0.9, 0.90, 3.40), (1.8, 0.62, 3.02), (2.3, 0.24, 2.78))], "pane", crease=60, coarse=(range(6), range(0, 7)))
    with m.only(0, 1):
        for z, w, top in ((-1.3, 1.08, 3.62), (-0.2, 1.06, 3.62), (0.9, 0.90, 3.40)):
            m.hose([V(*p) + [0, 0.02, 0] for p in section(w * 0.93, top + 0.10, z, 2.75)], 0.045, "gun", 5)
    # A stripe down the back.
    m.sheet([[(x, y, z) for x in (-w, w)] for z, y, w in ((-1.95, 3.62, 0.34), (-3.4, 3.60, 0.36), (-5.6, 3.38, 0.32), (-7.4, 3.06, 0.22))], "team", crease=60, coarse=(range(4), range(2)))
    # The wing.
    for _ in m.both("wing"):
        root, tip = [(0.95, 2.95, 2.6), (0.95, 2.95, -5.0)], [(4.05, 1.98, -2.7), (4.05, 1.98, -6.3)]
        m.solid([[root[0], tip[0], tip[1], root[1]], [V(*root[1]) - [0, 0.34, 0], V(*tip[1]) - [0, 0.14, 0], V(*tip[0]) - [0, 0.14, 0], V(*root[0]) - [0, 0.34, 0]],
                 [V(*root[0]) - [0, 0.34, 0], V(*tip[0]) - [0, 0.14, 0], tip[0], root[0]], [V(*tip[1]) - [0, 0.14, 0], V(*root[1]) - [0, 0.34, 0], root[1], tip[1]]], ["team", "pale", "pale", "pale"], 0.04)
        on = lambda x, share: V(x, 2.95 - (x - 0.95) * 0.313 + 0.025, (2.6 - (x - 0.95) * 1.71) * (1 - share) + (-5.0 - (x - 0.95) * 0.42) * share)
        with m.only(0, 2):
            # Two light chevrons, and a flap at the back edge.
            for a, b in ((0.16, 0.27), (0.36, 0.42)):
                m.face([on(1.3, a), on(3.85, a), on(3.85, b), on(1.3, b)], "enamel")
            m.face([on(1.7, 0.86), on(3.3, 0.86), on(3.3, 0.985), on(1.7, 0.985)], "gun")
        # A float at its end, with a lamp on its nose.
        m.loft([[(4.10 + r * np.cos(t), 1.72 + r * 0.95 * np.sin(t), z) for t in np.arange(8) * TURN / 8] for z, r in ((-7.4, 0.06), (-6.4, 0.32), (-4.0, 0.42), (-1.6, 0.36), (0.6, 0.04))], "enamel", crease=60, coarse=(range(5), range(0, 8, 2)))
        with m.only(0, 2):
            plate(m, [(4.13, 1.95, -5.4), (4.13, 1.95, -7.0), (4.33, 3.15, -7.7), (4.33, 3.15, -6.9)], (-0.10, 0, 0), "team", 0.02)
        # What lifts it: a blade under the float, a wing under water between that and the hull.
        plate(m, [(4.16, 1.5, -2.6), (4.16, 1.5, -4.4), (4.16, -0.55, -4.1), (4.16, -0.55, -3.2)], (-0.14, 0, 0), "gun")
        m.box([2.6, -0.55, -3.65], [3.2, 0.11, 0.95], "steel", bottom=True)
        # Small wings at the bow, on struts of their own.
        plate(m, [(0.60, 2.38, 6.2), (2.25, 1.95, 4.7), (2.25, 1.95, 4.05), (0.75, 2.38, 4.6)], (0, -0.13, 0), "team", 0.02)
        plate(m, [(2.20, 1.9, 4.7), (2.20, 1.9, 4.0), (1.95, -0.35, 4.2), (1.95, -0.35, 4.7)], (-0.10, 0, 0), "gun")
        m.box([1.35, -0.35, 4.45], [1.6, 0.09, 0.6], "steel", bottom=True)
        with m.only(0, 1):
            d.louvres(m, [(1.16, 2.75, -3.3), (0.98, 2.75, -5.4), (0.90, 3.05, -5.4), (1.06, 3.14, -3.3)], (0.05, 0.95), (0.05, 0.95), 7, 0.05, "gun")
            m.box([1.30, 2.32, 0.6], [0.10, 0.10, 0.5], "gun")
    with m.only(0, 3):
        for x, paint in ((4.10, "portlamp"), (-4.10, "starlamp")):
            m.box([x, 2.06, -1.9], [0.22, 0.20, 0.6], paint, bottom=True)
    # The ring with the fan.
    y, z = 4.05, -6.9
    spindle(m, (0, y, z), (0, 0, 1), [(-1.15, 1.32), (-0.2, 1.66), (0.65, 1.78), (0.95, 1.66), (0.80, 1.46), (-0.2, 1.42), (-1.15, 1.22), (-1.15, 1.32)], "team", 18, 40, keep=False)
    with m.only(0, 2):
        hoop(m, (0, y, z - 1.12), (0, 0, 1), 1.02, 1.24, 0.07, "jetglow", 18)
        spindle(m, (0, y, z), (0, 0, 1), [(-1.7, 0.02), (-0.9, 0.36), (0.3, 0.40)], "enamel", 10)
        for t in (TURN / 4, TURN * 7 / 12, TURN * 11 / 12):
            o = V(np.cos(t), np.sin(t), 0)
            bar(m, V(0, y, z - 0.75) + o * 0.3, V(0, y, z - 0.75) + o * 1.40, 0.10, 0.5, "gun", up=(0, 0, 1))
    plate(m, [(0.13, 2.9, -5.2), (0.13, 2.9, -7.6), (0.13, 2.75 + 0.1, -7.6), (0.13, 2.7, -5.2)], (-0.26, 0, 0), "enamel")
    m.part = 3
    spindle(m, (0, y, z), (0, 0, 1), [(0.25, 0.42), (0.62, 0.36), (0.98, 0.02)], "team", 10)
    for t in np.arange(7) * TURN / 7:
        o, side = V(np.cos(t), np.sin(t), 0), V(-np.sin(t), np.cos(t), 0)
        c = V(0, y, z + 0.38)
        plate(m, [c + o * 0.32 - side * 0.14, c + o * 1.40 - side * 0.24, c + o * 1.40 + side * 0.24, c + o * 0.32 + side * 0.14], V(0, 0, -0.05), "blade")
    m.part = 0

    # The guns that skip.
    m.lathe([0, 2.44, 4.3], [(0.80, -0.05), (0.80, 0.18), (0.70, 0.26)], "gun", 14, cap="gun")
    m.part = 1
    low = [(0.42, 5.45), (0.70, 4.6), (0.66, 3.75), (0.30, 3.35), (-0.30, 3.35), (-0.66, 3.75), (-0.70, 4.6), (-0.42, 5.45)]
    m.slab(low, 2.72, 3.52, "enamel", "team", high=[(x * 0.70, (z - 4.2) * 0.62 + 4.1) for x, z in low], bevel=0.05)
    with m.only(0, 2):
        m.box([0, 3.60, 3.95], [0.34, 0.18, 0.42], "gun", bevel=0.03)
        m.disc([0, 3.62, 4.165], [0, 0, 1], 0.07, "jetglow", 6)
        m.box([0, 3.20, 5.15], [1.05, 0.34, 0.55], "gun", bevel=0.04)
    m.part = 2
    for x in (-0.32, 0.0, 0.32):
        n.barrel(m, x, 3.24, 5.0, 2.1, 0.075, 0.028, "gun", "shadow", "pale")
    m.part = 0
    _dart_gear(m, hull)
    return m


def _dart_gear(m, hull):
    """Plates, hatches, lamps and what the crew needs. A dart is smooth from afar, but from near somebody built it."""
    on_wing = lambda x, share: V(x, 2.95 - (x - 0.95) * 0.313 + 0.025, (2.6 - (x - 0.95) * 1.71) * (1 - share) + (-5.0 - (x - 0.95) * 0.42) * share)
    # The wing: joints, rivets, hinges of the flaps, a dark grip to walk on, two fences along the wind, a tank below.
    for s in (-1, 1):
        at = lambda x, share, up=0.0: on_wing(x, share) * V(s, 1, 1) + [0, up, 0]
        for share in (0.10, 0.52, 0.84): m.gap([at(1.05, share), at(3.95, share)], [0.3 * s, 1, 0], 0.035)
        for x in (1.75, 2.55, 3.35):
            m.gap([at(x, 0.03), at(x, 0.97)], [0.3 * s, 1, 0], 0.03)
            m.bolts([at(x + q, u) for u in np.linspace(0.06, 0.94, 15) for q in (-0.07, 0.07)], [0.3 * s, 1, 0], 0.022)
        with m.only(0, 2):
            grip = [at(1.06, 0.50, 0.01), at(1.06, 0.80, 0.01), at(1.55, 0.80, 0.01), at(1.55, 0.50, 0.01)]
            m.face(grip[::-s], "rubber")    # it looks up on both sides
            for x in (2.15, 3.55):
                p, q = at(x, 0.04), at(x, 0.90)
                for o in (1, -1): m.face([p, q, q + [0, 0.30, 0.25], p + [0, 0.12, -0.55]][::o], "pale")
            for x in (1.9, 2.5, 3.1): m.box(at(x, 0.87, 0.03), [0.16, 0.08, 0.34], "gun", bevel=0.015)
            m.tube([s * 2.35, 2.12, 0.1], [s * 2.35, 2.12, -3.4], 0.23, "pale", 9), m.tube([s * 2.35, 2.12, 0.1], [s * 2.35, 2.12, 0.75], 0.23, "team", 9, thin=0.03), m.tube([s * 2.35, 2.12, -3.4], [s * 2.35, 2.12, -3.9], 0.23, "gun", 9, thin=0.10)
            m.box([s * 2.35, 2.36, -1.8], [0.10, 0.30, 1.5], "gun", bottom=True)
            for z in (-5.0, -3.6): m.box([s * 4.10, 2.12, z], [0.34, 0.06, 0.55], "pale", bevel=0.015)
        with m.only(0, 1), m.thin(): m.tube([s * 4.1, 1.75, -7.3], [s * 4.1, 1.95, -8.5], 0.018, "gun", 4)
    # The deck at the bow: a hatch, the anchor in its bed, a rail, cleats, a rope.
    with m.only(0, 2):
        m.box([0, hull.deck(6.35) + 0.04, 6.35], [0.56, 0.09, 0.70], "pale", bevel=0.03)
        m.box([0, hull.deck(7.5) + 0.06, 7.5], [0.20, 0.12, 0.62], "gun", bevel=0.02)
    with m.only(0, 1):
        for s in (-1, 1):
            m.hose([[s * hull.wide(z) * 0.86, hull.deck(z) + h, z] for z, h in ((5.9, 0.05), (6.05, 0.50), (6.9, 0.52), (8.0, 0.50), (8.5, 0.08))], 0.026, "steel", 5)
            for z in (6.5, 7.3): m.tube([s * hull.wide(z) * 0.86, hull.deck(z), z], [s * hull.wide(z) * 0.86, hull.deck(z) + 0.52, z], 0.02, "steel", 4)
            m.box([s * hull.wide(-7.3) * 0.66, hull.deck(-7.3) + 0.09, -7.3], [0.08, 0.07, 0.30], "gun", bevel=0.01)
    # Plates along the hull, and round windows.
    for s in (-1, 1):
        for z in np.arange(-7.2, 7.5, 1.3): m.gap([[s * (hull.wide(z) + 0.01), hull.deck(z) - 0.10, z], [s * (hull.wide(z) * 0.93 + 0.01), hull.deck(z) - 0.95, z]], [s, -0.1, 0], 0.03)
        with m.only(0, 2):
            for z in (-3.4, -2.2, -1.0, 3.2): m.tube([s * (hull.wide(z) - 0.10), hull.deck(z) - 0.34, z], [s * (hull.wide(z) + 0.03), hull.deck(z) - 0.34, z], 0.14, "gun", 9), m.disc([s * (hull.wide(z) + 0.036), hull.deck(z) - 0.34, z], [s, 0, 0], 0.10, "glass", 9)
    # Behind the glass: a small mast with a radar, two whips, rafts in their drums.
    with m.only(0, 2):
        m.box([0, 4.02, -3.0], [0.20, 1.15, 0.70], "enamel", taper=(0.6, 0.4), shift=(0, -0.14), bevel=0.02)
        m.box([0, 4.66, -3.15], [1.25, 0.13, 0.20], "plain", bottom=True, bevel=0.03)
        for s in (-1, 1): m.tube([s * 0.44, 3.58, -4.3], [s * 0.44, 3.58, -5.0], 0.20, "plain", 9)
    with m.only(0, 1), m.thin():
        for s, h in ((-1, 2.3), (1, 1.7)): m.tube([s * 0.5, 3.5, -3.5], [s * 0.72, 3.5 + h, -4.1], 0.018, "gun", 4, thin=0.008)


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(beeline=beeline, seawall=seawall, black_ice=black_ice, ninelink=ninelink, ninelink_part=ninelink_part, noonday=noonday,
    lenj=lenj, lenj_boat=lenj_boat, saltkeep=saltkeep, hearthlight=hearthlight, night_net=night_net, snare=snare, ricochet=ricochet).items()}
