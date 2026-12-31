"""Vehicles of NATO that all its countries share: the gold truck, the Chameleon, the Refractor, the Strider and the base that drives."""
import sys
from pathlib import Path

import numpy as np

import details as d
import gear as g
import paints
import model_parts as parts
from kit import Forge
from make_models import UP, lattice, noise, smooth, unit
from models.economy import letters, parcel    # what the gold truck carries in the missions
from tanks import running_gear
from wheels import lance, window    # brings the paint sky_glass with it
from nato import rod

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
from trucks import drum, flank, outside_mirror, prism, steps  # noqa: E402


def nuggets(s):
    """Gold in lumps, lit by itself. It has no blue at all, so no coat of a country lies on it."""
    fine, large = noise(s.P, 0.26, 143, 2), noise(s.P, 0.9, 144)
    return np.array([0.86, 0.60, 0.02]) * (0.22 + 0.62 * fine + 0.30 * large)[..., None], 0.5, 0.2, 0.045 + 0.02 * fine, 0.07 * fine


def ingot(s):
    return np.array([1.0, 0.75, 0.13]) * (0.80 + 0.30 * noise(s.P, 0.35, 163))[..., None], 0.35, 0.2, 0.05, 0.012 * noise(s.P, 0.12, 164)


def amber(s):
    """The warm lamps of a vehicle that works."""
    return np.broadcast_to(np.array([1.0, 0.66, 0.16]), s.P.shape), 0.3, 0.0, 0.85, 0


def shimmer(s):
    """Screens that show what stands behind them: six-sided cells in changing greens. Green and blue are nearly the same and red is low, so it is no paint for the shader, neither coat nor side."""
    size = 0.30
    a, b = s.a / size, s.b / size / 0.866
    row = np.floor(b)
    column = np.floor(a + 0.5 * (row % 2))
    x, y = np.abs((a + 0.5 * (row % 2)) % 1 - 0.5), np.abs(b % 1 - 0.5)
    tone = lattice(np.stack([column, row, row * 0 + 4], -1), 171)[..., None]
    joint = np.maximum(smooth(0.42, 0.48, x), smooth(0.40, 0.48, y))[..., None]
    wave = smooth(0.35, 0.65, noise(s.P, 1.3, 172))[..., None]
    colour = (np.array([0.05, 0.42, 0.44]) * (1 - wave) + np.array([0.18, 0.76, 0.62]) * wave) * (0.62 + 0.55 * tone)
    return colour * (1 - 0.7 * joint), 0.22, 0.3, 0.12 + 0.22 * tone[..., 0] * (1 - joint[..., 0]), 0


def crystal(s):
    """Thick glass with light in it, brighter towards its edge on top. It glows, and it is no paint for the shader."""
    up = smooth(0.0, 1.0, s.b / np.maximum(s.high, 0.01))
    beam = smooth(0.10, 0.04, np.abs((s.a * 0.9 + s.b * 0.55) % 0.8 - 0.4)) * 0.35
    light = np.clip(0.42 + 0.50 * up + beam, 0, 1)[..., None]
    return np.array([0.20, 0.955, 0.985]) * light, 0.10, 0.1, 0.16 + 0.34 * light[..., 0], 0


for _paint in (nuggets, ingot, amber, shimmer, crystal, letters, parcel):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"nuggets", "ingot", "amber", "shimmer", "crystal", "letters", "parcel"}


def half(*points):
    """An outline from its right half, front to back."""
    return [*points, *[(-x, z) for x, z in points[::-1]]]


def at(outline, y):
    return [np.array([x, y, z]) for x, z in outline]


def rings(m, *rows, bevel=0.03):
    """Walls between outlines of the same number of corners: (outline, height), then paint, outline and height, and so on. A list of paints gives each side its own."""
    points, paint = at(*rows[0]), []
    faces, last = [], points
    for material, outline, y in zip(rows[1::3], rows[2::3], rows[3::3]):
        now, count = at(outline, y), len(outline)
        for n in range(count):
            faces.append([last[n], last[(n + 1) % count], now[(n + 1) % count], now[n]])
            paint.append(material if isinstance(material, str) else material[n])
        last = now
    m.solid(faces, paint, bevel)


def standing(m, x0, x1, line, material, bevel=0.03):
    """A plate that stands along the vehicle. line: [(z, y), ...], first the lower front corner, then the lower back one."""
    a, b = [[x1, y, z] for z, y in line], [[x0, y, z] for z, y in line]
    count = len(line)
    m.solid([a, b[::-1]] + [[b[(n + 1) % count], a[(n + 1) % count], a[n], b[n]] for n in range(count)], material, bevel)


def gold_runner(cargo=("nuggets", "ingot")):
    """NATO's gold truck: a wedge of glass between two broad mudguards, a deep hopper with wide shoulders in the colour of the side, full of gold, and a yellow scoop."""
    m = Forge(1024, 153)
    m.told = True
    m.lighter = True
    rows = (2.30, -1.05, -2.55)
    m.box([0, 0.92, -0.2], [1.5, 0.46, 6.9], "dark", bottom=True)
    low, high = 1.42, 2.72
    for _ in m.both("side"):
        for z in rows:
            d.wheel(m, 1.28, z, 0.63, 0.52)
        # The lower half of the cab, with the wheel in it, and a broad mudguard on top.
        flank(m, 3.42, 0.98, 0.72, low, (1.46, 1.52, 1.50), [(2.30, 0.63, 0.76)], "enamel")
        m.slab([(0.98, 3.44), (1.36, 3.44), (1.55, 3.16), (1.55, 0.98), (0.98, 0.98)], 1.40, 1.58, "team", bevel=0.035)
        m.gap([[1.0, 1.583, 1.70], [1.53, 1.583, 1.70]], [0, 1, 0], 0.03)
        cab = [[1.04, 1.50, 3.30], [1.10, 1.50, 0.98], [0.86, high, 1.02], [0.82, high, 1.86]]
        window(m, cab, (0.30, 0.90), (0.20, 0.88), 0.045, 0.03, "sky_glass")
        d.lamp(m, 1.10, 1.14, 3.40, 0.46, 0.17)
        outside_mirror(m, 1.30, 1.90, 2.30)
        steps(m, 1.44, (0.40, 0.64), 0.60, 0.42)
        with m.only(0, 2):
            m.box([1.12, 0.92, 0.42], [0.62, 0.52, 0.80], "gun", bottom=True, bevel=0.03)
    m.face([[-1.46, 0.72, 3.42], [1.46, 0.72, 3.42], [1.50, low, 3.42], [-1.50, low, 3.42]], "enamel")
    with m.only(0, 2):
        d.louvres(m, [[-0.62, 0.96, 3.44], [0.62, 0.96, 3.44], [0.62, 1.32, 3.44], [-0.62, 1.32, 3.44]], count=5, deep=0.05, material="gun")
    prism(m, [(3.36, low, 1.05), (0.98, low, 1.10), (1.02, high, 0.86), (1.86, high, 0.82)], "enamel", 0.05)
    screen = [[-1.04, 1.56, 3.20], [1.04, 1.56, 3.20], [0.82, high, 1.86], [-0.82, high, 1.86]]
    window(m, screen, (0.07, 0.93), (0.10, 0.95), 0.05, 0.04, "sky_glass")
    # Lamps on the roof.
    with m.only(0, 2):
        m.box([0, high + 0.08, 1.70], [1.40, 0.16, 0.22], "gun", bevel=0.03)
        for x in (-0.5, 0.5):
            with m.same("roof lamp"):
                m.box([x, high + 0.10, 1.80], [0.34, 0.13, 0.10], "amber", bottom=True)
    parts.aerial(m, 0.70, high, 1.10, 1.0)
    # The hopper: walls that lean out, shoulders that lean in again, and a dark inside.
    oct_ = lambda w, front, back, a, b: half((w - a, front), (w, front - a), (w, back + b), (w - b, back))
    foot, belt, brim = oct_(1.16, 0.70, -3.15, 0.14, 0.25), oct_(1.72, 0.84, -3.84, 0.26, 0.50), oct_(1.17, 0.46, -3.30, 0.16, 0.30)
    ends = ["team", "team", "enamel", "enamel", "enamel", "team", "team", "enamel"]
    rings(m, (foot, 1.22), "enamel", belt, 1.98, "gun", oct_(1.67, 0.79, -3.79, 0.26, 0.50), 2.04, "enamel", oct_(1.70, 0.82, -3.82, 0.26, 0.50), 2.10, ends, brim, 2.44, "shadow", oct_(1.10, 0.38, -3.20, 0.16, 0.30), 1.95, bevel=0.03)
    m.box([0, 1.20, -1.25], [1.9, 0.14, 3.7], "gun", bottom=True)
    # A wall that keeps the gold off the cab.
    prism(m, [(0.92, 2.05, 1.18), (0.58, 2.05, 1.18), (0.50, 2.96, 0.92), (0.76, 2.96, 0.92)], "enamel", 0.05)
    for _ in m.both("hopper side"):
        shoulder = [[1.70, 2.10, 0.56], [1.70, 2.10, -3.32], [1.17, 2.44, -3.0], [1.17, 2.44, 0.30]]
        for a in (0.27, 0.51, 0.75):
            m.gap([d.on(shoulder, a, 0.02), d.on(shoulder, a, 0.98)], np.cross([0, 0, -1], [-0.53, 0.34, 0]), 0.035)
        m.row(d.on(shoulder, 0.03, 0.12), d.on(shoulder, 0.97, 0.12), np.cross([0, 0, -1], [-0.53, 0.34, 0]), 0.26, 0.022)
        wall = [[1.16, 1.22, 0.56], [1.16, 1.22, -2.90], [1.72, 1.98, -3.34], [1.72, 1.98, 0.58]]
        with m.only(0, 2):
            for a in (0.06, 0.36, 0.66, 0.94):
                p, q = d.on(wall, a, 0.04, 0.02), d.on(wall, a, 0.98, 0.02)
                with m.same("rib" if 0.1 < a < 0.9 else f"rib {a}"):
                    rod(m, p, q, 0.16, 0.12, "gun")
    # The gold: a high heap with bars and lumps on it.
    bump = lambda u, v: 0.86 * ((1 - abs(u) ** 2.2) * (1 - abs(v) ** 2.6)) * (0.90 + 0.16 * np.sin(5.1 * u + 3) * np.cos(4.3 * v + 3))
    pile = lambda u, v: np.array([1.13 * u, 2.26 + bump(u, v), -1.42 + 1.84 * v])
    m.sheet([[pile(u, v) for u in np.linspace(-1, 1, 9)] for v in np.linspace(1, -1, 9)], cargo[0], crease=80, coarse=(range(0, 9, 2), range(0, 9, 2)))
    r = np.random.default_rng(11)
    spots = sorted((((n * 0.618) % 1 * 1.6 - 0.80, n / 25 * 1.76 - 0.88) for n in range(26)), key=lambda p: -pile(*p)[1])
    for n, (u, v) in enumerate(spots):    # the highest one comes first and lies free, because all wear its piece of the texture
        k = r.uniform(0.27, 0.36)
        with m.only(0, 3), m.same("lump"):
            m.place(*(pile(u, v) + [0, 0.12 if n == 0 else 0, 0]), n * 1.7, 0.4 * np.sin(n * 2.3))
            bar(m, k, cargo[1])
        m.place()
    for n in range(16):    # smaller ones between them
        u, v = 1.7 * ((n * 0.381 + 0.2) % 1) - 0.85, 1.7 * ((n * 0.729 + 0.1) % 1) - 0.85
        with m.only(0, 1), m.same("lump"):
            m.place(*(pile(u, v) + [0, 0.02, 0]), n * 2.6, 0.5 * np.sin(n * 1.9))
            bar(m, 0.22, cargo[1])
        m.place()
    # Behind: a bumper with stripes and red lamps.
    m.box([0, 0.98, -3.68], [2.5, 0.24, 0.20], "gun", bottom=True, bevel=0.03)
    for x in (-1.0, 1.0):
        d.lamp(m, x, 1.0, -3.72, 0.26, 0.11, "red", -1, False)
    # The scoop, as wide as the truck, with teeth and what it has just picked up.
    curve = [(4.12, 0.18), (3.84, 0.15), (3.64, 0.28), (3.56, 0.58), (3.62, 0.98)]
    m.sheet([[[x, y, z] for x in (-1.56, 1.56)] for z, y in curve], "steel", coarse=(range(5), range(2)))
    m.sheet([[[x, y - 0.03, z - 0.07] for x in (1.56, -1.56)] for z, y in curve], "yellow", coarse=(range(5), range(2)))
    m.box([0, 1.0, 3.62], [3.16, 0.16, 0.24], "yellow", bottom=True, bevel=0.03)
    with m.only(0, 2):
        for x in np.linspace(-1.35, 1.35, 6):
            with m.same("tooth"):
                m.box([x, 0.19, 4.17], [0.20, 0.09, 0.24], "gun", bottom=True, bevel=0.015)
    for n, x in enumerate((-1.0, -0.38, 0.22, 0.92)):
        with m.only(0, 3), m.same("lump"):
            k = 0.30
            m.place(x, 0.30, 3.86, n * 1.7, 0)
            bar(m, k, cargo[1])
        m.place()
    for _ in m.both("arm"):
        for x0, x1, line in ((1.54, 1.64, [(4.10, 0.15), (3.58, 0.15), (3.50, 1.02), (3.72, 1.02)]), (1.58, 1.74, [(3.86, 0.40), (3.52, 0.40), (0.86, 1.30), (0.86, 1.74), (1.10, 1.74), (3.36, 1.10), (3.86, 0.78)])):
            standing(m, x0, x1, line, "yellow", 0.02)
        with m.only(0, 1):
            for z, y in ((0.98, 1.52), (3.66, 0.58)):
                m.tube([1.56, y, z], [1.77, y, z], 0.11, "gun", 10)
    runner_gear(m, brim)
    return m


def bar(m, k, material):
    """A bar of gold as it comes out of the mould, with a mark pressed into it."""
    m.box([0, 0.08 * k, 0], [2.1 * k, 0.80 * k, 0.95 * k], material, taper=(0.86, 0.66), bevel=0.05 * k)
    with m.baked():
        m.box([0, 0.485 * k, 0], [0.9 * k, 0.02, 0.30 * k], material)


def runner_gear(m, brim):
    """Gold diggers: pans, picks, a sieve, a bench for two, and a rope for whoever climbs up to look."""
    for s in (1, -1):
        wall = [[1.16, 1.22, 0.56], [1.16, 1.22, -2.90], [1.72, 1.98, -3.34], [1.72, 1.98, 0.58]]
        wall = wall if s > 0 else [[-x, y, z] for x, y, z in (wall[1], wall[0], wall[3], wall[2])]
        way = unit(np.cross(np.subtract(wall[1], wall[0]), np.subtract(wall[3], wall[0])))
        a = (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(wall, a(0.21), 0.55), way, 0.68), m.sign("habit" if s < 0 else "joke", d.on(wall, a(0.51), 0.52), way, 0.70)
        for t in (0.36, 0.66):
            g.weld_ring(m, [d.on(wall, t + e, f, 0.004) for e, f in ((-0.05, 0.03), (0.05, 0.03), (0.05, 0.97), (-0.05, 0.97))])
        if s > 0:    # two pans of brass and a pick hang behind
            for t, h, r in ((0.77, 0.40, 0.22), (0.86, 0.66, 0.17)):
                c = d.on(wall, t, h, 0.02)
                x = unit(np.cross(UP, way))
                y = np.cross(way, x)
                ring = lambda k, o: [c + way * o + (x * np.cos(q) + y * np.sin(q)) * k for q in np.linspace(0, 2 * np.pi, 12, endpoint=False)]
                with g.near(m):
                    m.sheet([ring(r, 0.0), ring(r * 1.02, 0.07), ring(r * 0.94, 0.075), ring(r * 0.66, 0.025), ring(0.001, 0.02)], "brass", True, 30)
            g.shovel(m, d.on(wall, 0.71, 0.12), d.on(wall, 0.71, 0.92), way, "pick")
        else:
            g.shovel(m, d.on(wall, a(0.74), 0.12), d.on(wall, a(0.74), 0.94), way), g.shovel(m, d.on(wall, a(0.80), 0.12), d.on(wall, a(0.80), 0.92), way, "pick"), g.coil(m, -1.30, 1.585, 1.36, 0.17, 3, 0.022, "runner coil")
            m.sign("tally", d.on(wall, a(0.88), 0.55), way, 0.44)
        # On the guard beside the cab: a can or a box; under the door a tank with its lid.
        if s > 0:
            g.jerry(m, 1.28, 1.58, 1.26, 0, "plain"), g.jerry(m, 1.28, 1.58, 1.46, 0, "pale")
        else:
            g.shovel(m, [-1.40, 1.585, 1.75], [-1.40, 1.585, 2.95], UP, "axe")
        with m.only(0, 1):
            m.lathe([s * 1.30, 1.18, 0.62], [(0.08, 0), (0.08, 0.04), (0.05, 0.06)], "brass", 10, cap="brass")
        for z in (0.22, 0.62):
            with m.only(0, 0):
                m.box([s * 1.12, 0.92, z], [0.635, 0.535, 0.05], "rusty")
        m.sign("fuel", [s * 1.431, 0.94, 0.42], [s, 0, 0], 0.24), m.sign("step", [s * 1.30, 1.584, 3.02], UP, 0.24, (0, 0, 1), on="team")
        m.tread([s * 1.3, 1.58, 2.3], 0.5, 0.6), m.tread([s * 1.45, 1.42, 1.3], 0.5, 0.5)
        g.mudflap(m, s * 1.28, 0.36, 1.10, -3.36, 0.54), g.mudflap(m, s * 1.28, 0.36, 1.00, 1.50, 0.54)
        for z in (0.36, -1.40, -3.10):
            g.eye(m, [s * 1.26, 2.40, z * 0.93], unit([s * 0.6, 1, 0]), (0, 0, 1), 0.07, 0.024)
        m.tread([s * 1.6, 0.6, 3.7], 0.6, 0.6)
        m.sign("bar", [s * 1.0, 1.0, 3.741], [0, 0, 1], 0.17), m.sign("arrows", [s * 1.541, 1.12, 1.16], [s, 0, 0], 0.18)
        cab = [[1.04, 1.50, 3.30], [1.10, 1.50, 0.98], [0.86, 2.72, 1.02], [0.82, 2.72, 1.86]]
        cab = cab if s > 0 else [[-x, y, z] for x, y, z in (cab[1], cab[0], cab[3], cab[2])]
        side = unit(np.cross(np.subtract(cab[1], cab[0]), np.subtract(cab[3], cab[0])))
        g.grab(m, d.on(cab, a(0.95), 0.30), d.on(cab, a(0.95), 0.75), 0.06, 0.015, side), g.hinge(m, d.on(cab, a(0.27), 0.10), [0, 1, 0], side, 0.12)
    # In front of the grille a chain, behind the hopper a ladder; on the cab a roll and a lamp for the night.
    for x in (-0.95, 0.95):
        g.eye(m, [x * 0.8, 0.86, 3.43], [0, 0, 1], (1, 0, 0), 0.08, 0.026)
    away = unit([0, -0.67, -0.74])
    g.ladder(m, [0.0, 1.20, -3.62], [0.0, 2.08, -3.90], unit([0, 0.0, -1]), 0.42, 4, 0.10)
    g.spare_wheel(m, [-0.74, 1.62, -3.53], away, 0.40, 0.18, "pale", "runner spare", 12)
    m.sign("number", [0.70, 1.62, -3.525], away, 0.56)
    d.roll(m, [-0.62, 2.84, 1.30], [0.10, 2.84, 1.30], 0.105, "runner roll", 2)
    g.bucket(m, 0.62, 2.72, 1.36, 0.10, 0.18, "brass")


def scale(m, outline, height, thick, material, bevel=0.03):
    """A flat plate that leans. outline: [(x, z), ...] against the clock from above, height(x, z): its upper side."""
    top = [np.array([x, height(x, z), z]) for x, z in outline]
    low = [p - [0, thick, 0] for p in top]
    count = len(top)
    m.solid([top] + [[low[n], low[(n + 1) % count], top[(n + 1) % count], top[n]] for n in range(count)] + [low[::-1]], material, bevel)
    return top


def chameleon():
    """NATO: a low tank under scales, with a high crest of screens on its turret, two eyes on cones, and a tail that lies curled up behind."""
    m = Forge(1024, 101)
    m.told = True
    m.weary = 1.7
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 1.72, [2.62, 1.57, 0.52, -0.52, -1.57, -2.62], 0.38, 0.80, (3.60, 0.76), (-3.52, 0.74), 0.38)
        # Four scales lie over each track, each one on the one behind it. Each ends in a point.
        for n, (z, paint) in enumerate(((2.35, "enamel"), (0.80, "team"), (-0.75, "team"), (-2.30, "enamel"))):
            slope = lambda x, y_: 1.60 - 0.36 * (x - 1.2) + 0.10 * (y_ - z)
            top = scale(m, [(1.18, z + 0.98), (1.86, z + 0.98), (2.36, z + 0.36), (2.36, z - 0.40), (1.94, z - 0.98), (1.18, z - 0.98)], slope, 0.13, paint)
            m.outline(top, 0.11, 0.30, 0.026)
        with m.only(2):
            m.box([1.98, 1.00, -0.1], [0.10, 0.40, 5.6], "gun", bottom=True, bevel=0.02)
        for n, z in enumerate((2.14, 1.02, -0.10, -1.22, -2.34)):    # five skirts, each on two hinges
            wall = [[2.03, 0.78, z + 0.54], [2.03, 0.78, z - 0.54], [2.03, 1.22, z - 0.54], [2.03, 1.22, z + 0.54]]
            with m.only(0, 1), m.same("skirt"):
                m.box([1.99, 1.00, z], [0.06, 0.44, 1.08], "shadow", bottom=True, bevel=0.015)
            m.outline(wall, 0.05, 0.26, 0.012, 0.016)
            for t in (0.2, 0.8):
                g.hinge(m, d.on(wall, t, 0.78), [0, 0, 1], [1, 0, 0], 0.15)
            m.tread(d.on(wall, 0.5, 0.05), 0.45, 0.45)
            if n % 2 == 0:
                g.grab(m, d.on(wall, 0.38, 0.45), d.on(wall, 0.62, 0.45), 0.05, 0.013, [1, 0, 0])
        d.lamp(m, 1.02, 1.10, 3.86, 0.30, 0.12)
        with m.only(0, 0), m.thin():    # bars around the lamps
            for a in (-0.16, 0.0, 0.16):
                m.hose([[1.02 + a, 1.20, 3.88], [1.02 + a, 1.18, 4.05], [1.02 + a, 1.02, 4.05], [1.02 + a, 1.00, 3.88]], 0.012, "gun", 4)
        g.eye(m, [0.62, 0.84, 4.02], [0, -0.1, 1], (1, 0, 0), 0.085, 0.028)
        g.eye(m, [0.62, 1.00, -3.82], [0, 0, -1], (1, 0, 0), 0.085, 0.028)
        m.box([0.80, 1.18, -3.82], [0.62, 0.30, 0.16], "gun", bottom=True, bevel=0.03)
        parts.lamp(m, 1.22, 1.20, -3.80, 0.07, "tail", -1, "red")
    m.box([0, 0.74, 0], [2.5, 0.66, 6.9], "dark", bottom=True)
    prism(m, [(4.05, 0.88, 1.02), (-3.80, 0.88, 1.24), (-3.72, 1.46, 1.24), (1.50, 1.50, 1.24), (3.62, 1.12, 1.16)], "enamel", 0.05)
    m.face([[-0.95, 0.46, 3.50], [0.95, 0.46, 3.50], [1.02, 0.88, 4.05], [-1.02, 0.88, 4.05]], "enamel")
    nose = [[-1.14, 1.13, 3.60], [1.14, 1.13, 3.60], [1.20, 1.50, 1.60], [-1.20, 1.50, 1.60]]
    for a in ((0.04, 0.36), (0.64, 0.96)):
        d.plate(m, nose, a, (0.04, 0.96), 0.08, "enamel", 0.03, 0.26)
    d.louvres(m, nose, (0.41, 0.59), (0.06, 0.62), 6, 0.05, "gun", 0.03)
    # The engine deck, with two coolers.
    m.box([0, 1.50, -2.98], [2.30, 0.12, 1.30], "pale", bevel=0.03)
    for x in (-0.55, 0.55):
        with m.same("cooler"):
            d.louvres(m, [[x - 0.40, 1.56, -2.66], [x + 0.40, 1.56, -2.66], [x + 0.40, 1.56, -3.48], [x - 0.40, 1.56, -3.48]], count=7, deep=0.05, frame=0.05, material="dark")
    # The tail: an aerial, curled up flat, so that it is seen from above.
    turns = np.linspace(0, 1, 17)
    m.hose([[0, 1.42, -3.6]] + [[-np.sin(t * 9.6) * (0.92 - 0.74 * t), 1.52 + 0.34 * t, -4.34 + np.cos(t * 9.6) * (0.92 - 0.74 * t) * 0.92] for t in turns[1:]], 0.10, "team", 8)

    m.part = 1
    waist, roof = half((0.66, 1.78), (1.28, 0.86), (1.42, -0.70), (1.06, -2.36)), half((0.44, 1.26), (0.92, 0.54), (1.00, -0.70), (0.74, -2.10))
    m.slab([(x * 0.88, z * 0.88) for x, z in waist], 1.48, 1.64, "gun")
    m.slab([(x * 0.93, z * 0.93) for x, z in waist], 1.62, 1.80, "shadow", high=waist)
    m.slab(waist, 1.80, 2.20, "enamel", high=roof, bevel=0.045)
    # The crest: three pairs of large screens, each one over the one behind it, like the helmet of the animal.
    for front, back, wide, low, high, tip, paint in ((-1.30, -2.52, 0.86, 2.12, 2.76, 2.62, "team"), (-0.28, -1.80, 0.92, 2.20, 3.12, 3.20, "shimmer"), (0.78, -0.86, 0.80, 2.22, 2.74, 3.30, "team")):
        for _ in m.both(f"crest {front}"):
            a, b, c, e = [0.0, low + 0.10, front], [wide, low - 0.02, front - 0.52], [wide * 0.92, low + 0.10, back + 0.22], [0.0, tip, back]
            top = [np.array(p) for p in (a, b, c, e)]
            under = [p - [0.10 if p[0] else 0, 0.10, 0] for p in top]
            m.solid([[top[0], top[1], top[2]], [top[0], top[2], top[3]], [under[0], under[1], top[1], top[0]], [under[1], under[2], top[2], top[1]], [under[2], under[3], top[3], top[2]]], paint, 0.02)
        with m.only(0, 3):    # the edge that both lean on
            rod(m, [0, low + 0.12, front + 0.02], [0, tip + 0.03, back - 0.02], 0.13, 0.14, "enamel", bevel=0.03)
    for _ in m.both("eye"):
        # Eyes on cones that look to both sides.
        at_, way = np.array([0.96, 2.08, 0.72]), np.array([0.62, 0.24, 0.72])
        way = way / np.linalg.norm(way)
        m.tube(at_ - way * 0.25, at_ + way * 0.18, 0.46, "enamel", 14, thin=0.42, bevel=0.03)
        m.tube(at_ + way * 0.18, at_ + way * 0.44, 0.40, "enamel", 14, thin=0.27, bevel=0.02)
        m.tube(at_ + way * 0.44, at_ + way * 0.52, 0.28, "gun", 12)
        m.disc(at_ + way * 0.526, way, 0.21, "amber", 12)
        m.disc(at_ + way * 0.532, way, 0.09, "black", 8)
        parts.smoke_launchers(m, 1.20, 1.98, -1.50, 1)
    m.box([0, 1.92, 1.62], [0.86, 0.56, 0.80], "enamel", bottom=True, taper=(0.82, 0.75), bevel=0.05)
    m.part = 2
    drum(m, 0, 1.90, [(1.70, 0.22), (2.90, 0.21), (2.96, 0.16)], "enamel", 12)
    lance(m, 0, 1.90, 2.9, 5.93, 0.15, (3.55, 4.45))
    m.part = 0
    chameleon_gear(m, nose)
    return m


def chameleon_gear(m, nose):
    """A crew that hides for days: nets, food, water, a chair for whoever has the watch."""
    ahead = unit(np.cross(np.subtract(nose[1], nose[0]), np.subtract(nose[3], nose[0])))
    lift = 0.085
    for a in ((0.07, 0.33), (0.67, 0.93)):    # the lids of the driver and his mate, each with two eyes of glass
        g.flap(m, [d.on(nose, x, y, lift) for x, y in ((a[0], 0.52), (a[1], 0.52), (a[1], 0.88), (a[0], 0.88))], material="plain", thick=0.045, hinges="b1")
        with g.near(m):
            for t in (0.28, 0.72):
                p = d.on(nose, a[0] + (a[1] - a[0]) * t, 0.42, lift)
                m.box(p + [0, 0.045, 0], [0.20, 0.12, 0.15], "gun", bevel=0.016)
                m.face([p + [x, y, 0.078] for x, y in ((-0.08, 0.02), (0.08, 0.02), (0.08, 0.09), (-0.08, 0.09))], "lens")
    g.spare_links(m, d.on(nose, 0.06, 0.07, lift), d.on(nose, 0.34, 0.07, lift), ahead, 0.36, 4)
    g.rope(m, [d.on(nose, a, b, lift + 0.03) for a, b in ((0.66, 0.06), (0.74, 0.20), (0.86, 0.24), (0.95, 0.10), (0.93, 0.34))], 0.028)
    m.sign("weight", d.on(nose, 0.50, 0.80, 0.004), ahead, 0.28)
    # On the scales over the tracks: cans, a box, tools, canvas, a wheel to turn the sprocket.
    high = lambda x, z, middle: 1.60 - 0.36 * (x - 1.2) + 0.10 * (z - middle)
    lean = unit([0.36, 1.0, -0.10])
    left, right = lean, lean * [-1, 1, 1]
    for z in (-1.92, -2.14, -2.36):
        g.jerry(m, 1.50, high(1.50, z, -2.30) - 0.03, z, 0, "plain" if z != -2.14 else "pale")
    g.rope(m, [[1.30, 1.98, -1.80], [1.30, 1.99, -2.50], [1.70, 1.97, -2.50], [1.70, 1.97, -1.80], [1.30, 1.98, -1.80]], 0.012)
    d.crate(m, -1.52, high(1.52, -2.2, -2.30) - 0.05, -2.18, (0.46, 0.34, 0.80), "pale", "chameleon box")
    with m.only(0, 0):
        for z in (-1.95, -2.42):
            m.box([-1.52, 1.655, z], [0.475, 0.345, 0.04], "strap")
    g.shovel(m, [1.52, high(1.52, 1.45, 0.80) + 0.01, 1.45], [1.60, high(1.60, 0.25, 0.80) + 0.01, 0.25], left)
    g.shovel(m, [1.84, high(1.84, 0.25, 0.80) + 0.01, 0.25], [1.84, high(1.84, 1.35, 0.80) + 0.01, 1.35], left, "pick")
    g.shovel(m, [-1.62, high(1.62, 0.30, 0.80) + 0.01, 0.30], [-1.62, high(1.62, 1.20, 0.80) + 0.01, 1.20], right, "axe")
    g.net(m, -1.62, high(1.62, -0.75, -0.75) - 0.06, -0.78, 1.25, 0.50, 0.30, np.pi / 2, "net side", 5)
    d.roll(m, [1.52, high(1.52, -0.75, -0.75) + 0.13, -0.15], [1.52, high(1.52, -0.75, -0.75) + 0.10, -1.40], 0.145, "tarp")
    for s, way in ((1, left), (-1, right)):
        for z, middle in ((2.95, 2.35), (1.20, 0.80), (-0.35, -0.75), (-1.95, -2.30)):
            g.eye(m, [s * 2.16, high(2.16, z, middle), z], way, (0, 0, 1), 0.055, 0.018)
        m.tread([s * 1.75, high(1.75, 2.4, 2.35), 2.4], 0.6, 0.55), m.tread([s * 2.1, 1.3, -0.1], 0.5, 0.35)
        m.sign("step", [s * 1.62, high(1.62, 2.62, 2.35), 2.62], way, 0.26, (s, 0, 0))
    m.sign("chalk", [-2.031, 1.00, -1.22], [-1, 0, 0], 0.36), m.sign("arrows", [-2.031, 1.00, 1.02], [-1, 0, 0], 0.22), m.sign("arrows", [2.031, 1.02, -1.22], [1, 0, 0], 0.22)
    m.sign("joke", [2.031, 1.00, 1.02], [1, 0, 0], 0.37), m.sign("patch", [2.031, 1.02, -2.34], [1, 0, 0], 0.34, turned=0.06)
    # Behind: a flask, a box with a lid, coolers one can lift.
    for x in (-0.55, 0.55):
        g.grab(m, [x - 0.12, 1.60, -2.62], [x + 0.12, 1.60, -2.62], 0.06, 0.013)
    g.bucket(m, 0.0, 1.565, -2.62, 0.13, 0.22, "steel")
    m.sign("hot", [0.0, 1.564, -3.14], UP, 0.22, (0, 0, 1)), m.sign("oil", [-1.02, 1.564, -3.2], UP, 0.26, (0, 0, 1))
    g.flask(m, [-0.38, 1.36, -3.96], [0.28, 1.36, -3.96], 0.075)
    m.part = 1
    rear = [[1.06, 1.80, -2.36], [-1.06, 1.80, -2.36], [-0.74, 2.20, -2.10], [0.74, 2.20, -2.10]]
    away = unit(np.cross(np.subtract(rear[1], rear[0]), np.subtract(rear[3], rear[0])))
    for a, edge in (((0.10, 0.46), "a0"), ((0.54, 0.90), "a1")):
        g.flap(m, rear, a, (0.12, 0.90), "plain", 0.04, edge)
    m.sign("number", d.on(rear, 0.29, 0.52, 0.042), away, 0.44), m.sign("hands", d.on(rear, 0.72, 0.52, 0.042), away, 0.32)
    for s in (-1, 1):
        cheek = [[1.28, 1.80, 0.86], [1.42, 1.80, -0.70], [1.00, 2.20, -0.70], [0.92, 2.20, 0.54]]
        cheek = cheek if s > 0 else [[-x, y, z] for x, y, z in (cheek[1], cheek[0], cheek[3], cheek[2])]
        way = unit(np.cross(np.subtract(cheek[1], cheek[0]), np.subtract(cheek[3], cheek[0])))
        m.outline(cheek, 0.045, 0.28, 0.02)
        with g.near(m):
            d.plate(m, cheek, (0.03, 0.97) if s > 0 else (0.03, 0.97), (0.04, 0.14), 0.035, "shadow", 0.01, 0.2)
        m.sign("number", d.on(cheek, 0.44 if s > 0 else 0.72, 0.50), way, 0.36)
        if s < 0:
            m.sign("habit", d.on(cheek, 0.36, 0.50), way, 0.42)
        else:
            m.sign("tally", d.on(cheek, 0.80, 0.42), way, 0.36)
        tail = [[1.42, 1.80, -0.70], [1.06, 1.80, -2.36], [0.74, 2.20, -2.10], [1.00, 2.20, -0.70]]
        tail = tail if s > 0 else [[-x, y, z] for x, y, z in (tail[1], tail[0], tail[3], tail[2])]
        away = unit(np.cross(np.subtract(tail[1], tail[0]), np.subtract(tail[3], tail[0])))
        # A basket of bars behind the turret, full of rolled things.
        with m.only(0, 1), m.thin():
            for y in (1.86, 2.10):
                m.tube(d.on(tail, 0.30 if s > 0 else 0.04, 0, 0.34) + [0, y - 1.80, 0], d.on(tail, 0.96 if s > 0 else 0.70, 0, 0.34) + [0, y - 1.80, 0], 0.018, "gun", 5)
            for t in (0.0, 0.33, 0.66, 1.0):
                a = (0.30 if s > 0 else 0.04) + 0.66 * t
                m.hose([d.on(tail, a, 0.05), d.on(tail, a, 0, 0.34) + [0, 0.05, 0], d.on(tail, a, 0, 0.34) + [0, 0.31, 0]], 0.016, "gun", 4)
        a, b = (d.on(tail, t if s > 0 else 1 - t, 0, 0.17) + [0, 0.20, 0] for t in (0.36, 0.90))
        d.roll(m, a, b, 0.125, f"bed {s}") if s > 0 else g.net(m, *((a + b) / 2 - [0, 0.14, 0]), 0.95, 0.30, 0.30, np.arctan2(*(b - a)[[0, 2]]) - np.pi / 2, "net turret", 8)
        g.eye(m, d.on(cheek, 0.90 if s > 0 else 0.10, 0.90), way, (0, 0, 1), 0.06)
    m.part = 0


def refractor():
    """NATO: eight wheels, and on its back a large prism of glowing glass between two rings in the colour of the side. A lens in front of it throws the beam."""
    m = Forge(1024, 102)
    m.told = True
    m.lighter = True
    rows = (2.95, 1.62, -1.62, -2.95)
    m.box([0, 0.90, -0.05], [1.6, 0.60, 7.3], "dark", bottom=True)
    for _ in m.both("side"):
        for z in rows:
            d.wheel(m, 1.24, z, 0.58, 0.46)
        flank(m, 3.86, -3.88, 0.78, 1.36, (1.38, 1.46, 1.48), [(z, 0.58, 0.69) for z in rows], "enamel", 0.55, 0.26)
        # Broad shoulders: white in front, one long field behind.
        m.slab([(0.90, 3.90), (1.22, 3.90), (1.54, 3.50), (1.54, 1.42), (0.90, 1.42)], 1.34, 1.52, "enamel", bevel=0.035)
        m.slab([(0.98, 1.34), (1.56, 1.34), (1.56, -3.50), (1.26, -3.88), (0.98, -3.88)], 1.34, 1.56, "team", bevel=0.035)
        for z in (0.06, -1.30, -2.66):
            m.gap([[1.0, 1.563, z], [1.54, 1.563, z]], [0, 1, 0], 0.035)
        m.row([1.47, 1.56, 1.2], [1.47, 1.56, -3.4], [0, 1, 0], 0.27, 0.022)
        with m.only(0, 2):
            low = [[1.44, 0.84, 0.72], [1.44, 0.84, -0.72], [1.47, 1.28, -0.72], [1.47, 1.28, 0.72]]
            d.plate(m, low, thick=0.05, material="pale", bevel=0.02, bolts=0.24)
        cab = [[1.12, 1.50, 3.70], [1.14, 1.50, 1.56], [0.90, 2.32, 1.62], [0.86, 2.32, 2.66]]
        window(m, cab, (0.36, 0.90), (0.24, 0.86), 0.045, 0.03, "sky_glass")
        d.lamp(m, 1.02, 1.12, 3.86, 0.40, 0.15)
        d.lamp(m, 1.02, 1.16, -3.90, 0.26, 0.10, "red", -1, False)
        parts.aerial(m, 0.76, 2.32, 1.72, 1.1)
    m.face([[-1.38, 0.78, 3.86], [1.38, 0.78, 3.86], [1.48, 1.36, 3.86], [-1.48, 1.36, 3.86]], "enamel")
    m.face([[1.38, 0.78, -3.88], [-1.38, 0.78, -3.88], [-1.48, 1.36, -3.88], [1.48, 1.36, -3.88]], "enamel")
    m.box([0, 0.86, 3.90], [2.3, 0.18, 0.20], "gun", bottom=True, bevel=0.03)
    prism(m, [(3.76, 1.36, 1.12), (1.56, 1.36, 1.16), (1.62, 2.32, 0.90), (2.66, 2.32, 0.86)], "enamel", 0.05)
    screen = [[-1.12, 1.42, 3.70], [1.12, 1.42, 3.70], [0.86, 2.32, 2.66], [-0.86, 2.32, 2.66]]
    window(m, screen, (0.08, 0.92), (0.14, 0.92), 0.05, 0.04, "sky_glass")
    d.hatch(m, 0.36, 2.32, 2.10, 0.27, scopes=0)
    # The deck between the shoulders is dark, so that the glass shines over it. Behind lie the cells that feed it.
    m.box([0, 1.40, -1.2], [2.0, 0.16, 5.3], "gun")
    with m.only(0, 2):
        m.box([0, 1.66, 1.10], [1.80, 0.50, 0.62], "enamel", bevel=0.05, taper=(0.9, 0.8))
    m.box([0, 1.62, -3.20], [1.86, 0.30, 1.16], "enamel", bevel=0.05, taper=(0.94, 0.9))
    for z in (-2.90, -3.20, -3.50):
        with m.only(0, 2), m.same("cell"):
            m.box([0, 1.80, z], [1.40, 0.12, 0.17], "crystal", bevel=0.02)

    m.part = 1
    y, z = 3.02, -1.1
    m.lathe([0, 1.48, z], [(1.12, 0), (1.12, 0.12), (0.98, 0.18), (0.80, 0.46)], ["gun", "gun", "enamel"], 20, cap="gun")
    m.box([0, 2.05, z], [2.10, 0.26, 1.10], "enamel", bottom=True, bevel=0.05)
    # The prism lies across, its edge up.
    a, b, c = (1.00, 2.24), (-1.00, 2.24), (0.0, 4.04)
    points = [[[x, h, z + k] for k, h in (a, b, c)] for x in (0.98, -0.98)]
    right, left = points
    m.solid([right, left[::-1], [left[0], right[0], right[2], left[2]], [right[1], left[1], left[2], right[2]], [left[1], right[1], right[0], left[0]]], ["crystal", "crystal", "crystal", "crystal", "gun"], 0.04)
    m.box([0, 4.05, z], [2.0, 0.14, 0.24], "enamel", bottom=True, bevel=0.03)
    for _ in m.both("ring"):
        profile = [(-0.15, 1.02), (-0.15, 1.33), (-0.10, 1.38), (0.10, 1.38), (0.15, 1.33), (0.15, 1.02), (-0.15, 1.02)]
        m.sheet(d.round_z(1.10, (y, z), profile, 24), "team", True, 34, coarse=((0, 2, 3, 5, 6), range(0, 24, 2)))
        with m.only(0, 2):
            m.box([1.10, 2.05, z], [0.36, 0.62, 1.24], "gun", bottom=True, bevel=0.04)
        for t in (0.0, 1.05, -1.05, 2.1, -2.1):
            q = [[1.10 + s_ * 0.13, y + 1.386 * np.cos(t), z + 1.386 * np.sin(t)] for s_ in (-1, 1)]
            m.gap(q, [0, np.cos(t), np.sin(t)], 0.04)
        m.bolts([[1.255, y + 1.20 * np.cos(t), z + 1.20 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 13)[:-1]], [1, 0, 0], 0.035)
    m.part = 2
    drum(m, 0, 2.85, [(-0.62, 0.30), (-0.30, 0.42), (0.62, 0.42), (0.70, 0.36)], "enamel", 16)
    drum(m, 0, 2.85, [(0.70, 0.36), (0.74, 0.50), (1.24, 0.52), (1.25, 0.42), (1.10, 0.38)], ["gun", "enamel", "gun", "gun"], 16)
    m.disc([0, 2.85, 1.12], [0, 0, 1], 0.39, "crystal", 16)
    m.part = 0
    refractor_gear(m, rows)
    return m


def refractor_gear(m, rows):
    """Whoever drives glass over rough ground packs well: blankets, ropes, a brush, a spare lens in its box."""
    for s in (1, -1):
        # On the shoulders in front a box for a lens and a can, behind straps, cables and lids.
        if s > 0:
            d.crate(m, 1.24, 1.52, 1.98, (0.46, 0.34, 0.66), "wood", "lens box"), m.sign("lift", [1.474, 1.68, 1.98], [1, 0, 0], 0.22)
            with g.near(m):
                for z in (1.76, 2.20):
                    m.box([1.24, 1.685, z], [0.475, 0.352, 0.035], "strap")
        else:
            g.jerry(m, -1.26, 1.52, 1.80, 0, "pale"), g.jerry(m, -1.26, 1.52, 2.00, 0, "plain"), g.jerry(m, -1.26, 1.52, 2.20, 0, "pale")
        g.eye(m, [s * 1.38, 1.52, 3.30], UP, (0, 0, 1), 0.07, 0.024)
        m.tread([s * 1.3, 1.52, 2.9], 0.5, 0.6), m.tread([s * 1.4, 1.56, -0.4], 0.6, 0.55), m.tread([s * 1.4, 1.56, -3.2], 0.5, 0.4)
        m.sign("step", [s * 1.32, 1.523, 2.72], UP, 0.24, (0, 0, 1)), m.sign("nostep", [s * 1.30, 1.564, -1.9], UP, 0.26, (0, 0, 1), on="team")
        g.rope(m, [[s * 1.42, 1.585, 0.9], [s * 1.36, 1.585, 0.3], [s * 1.44, 1.585, -0.5], [s * 1.38, 1.585, -1.2]], 0.024) if s > 0 else g.shovel(m, [-1.42, 1.56, -1.15], [-1.42, 1.56, 0.0], UP)
        if s < 0:
            g.shovel(m, [-1.26, 1.56, 0.05], [-1.26, 1.56, -1.05], UP, "pick")
        else:
            d.roll(m, [1.30, 1.69, -2.10], [1.30, 1.69, -3.10], 0.125, "blanket")
        low = [[s * 1.47, 0.86, 0.68], [s * 1.47, 0.86, -0.68], [s * 1.50, 1.30, -0.68], [s * 1.50, 1.30, 0.68]]
        low = low if s > 0 else [low[1], low[0], low[3], low[2]]
        m.sign("number", d.on(low, 0.5, 0.5, 0.055), [s, 0.0, 0], 0.62)
        g.rung(m, [s * 1.46, 0.84, 2.28], [s, 0, 0]), g.rung(m, [s * 1.46, 0.84, -2.28], [s, 0, 0])
        g.mudflap(m, s * 1.24, 0.36, 1.00, -3.72, 0.48), g.mudflap(m, s * 1.24, 0.36, 0.90, 0.90, 0.48)
        cab = [[1.12, 1.50, 3.70], [1.14, 1.50, 1.56], [0.90, 2.32, 1.62], [0.86, 2.32, 2.66]]
        cab = cab if s > 0 else [[-x, y, z] for x, y, z in (cab[1], cab[0], cab[3], cab[2])]
        way, a = unit(np.cross(np.subtract(cab[1], cab[0]), np.subtract(cab[3], cab[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        g.grab(m, d.on(cab, a(0.94), 0.28), d.on(cab, a(0.94), 0.72), 0.06, 0.015, way)
        m.sign("arrows", [s * 1.46, 1.16, 3.35], [s, 0, 0], 0.20)
    m.sign("number", [0.0, 1.14, 3.863], [0, 0, 1], 0.42), m.sign("weight", [-0.62, 1.12, 3.863], [0, 0, 1], 0.26)
    g.rope(m, [[-0.9, 0.98, 4.02], [-0.5, 0.80, 4.05], [0, 0.72, 4.05], [0.5, 0.80, 4.05], [0.9, 0.98, 4.02]], 0.026)
    # Behind: a ladder, a wheel, a flask.
    g.spare_wheel(m, [0.0, 1.10, -3.885], [0, 0, -1], 0.42, 0.20, "pale", "refractor spare", 14), m.sign("number", [0.68, 1.10, -3.885], [0, 0, -1], 0.40)
    g.flask(m, [-0.98, 0.94, -3.96], [-0.56, 0.94, -3.96], 0.065), m.sign("power", [0.0, 1.62, -3.79], [0, 0, -1], 0.24)
    d.roll(m, [-0.42, 2.44, 1.78], [-0.42, 2.44, 2.44], 0.10, "cab roll", 2)
    m.part = 1
    for s in (1, -1):    # the ring: signs of what is inside, cables that feed it, handles to turn it by hand
        c = np.array([s * 1.256, 3.02, -1.1])
        for t, name, high in ((0.9, "power", 0.28), (-0.9, "hot", 0.28), (2.3, "hands", 0.28), (-2.3, "joke", 0.30)):
            m.sign(name, c + np.array([0, np.cos(t), np.sin(t)]) * 1.20, [s, 0, 0], high, on="team")
        for t in (0.35, -0.35, 1.7, -1.7):
            p = np.array([s * 1.10, 3.02, -1.1]) + np.array([0, np.cos(t), np.sin(t)]) * 1.385
            g.eye(m, p, (0, np.cos(t), np.sin(t)), (1, 0, 0), 0.06, 0.02)
        with m.only(0, 1):
            m.hose([[s * 0.62, 1.70, -1.90], [s * 0.86, 1.60, -2.10], [s * 1.04, 1.80, -1.95], [s * 1.10, 2.10, -1.74]], 0.045, "black", 6), m.hose([[s * 0.62, 1.70, -0.30], [s * 0.86, 1.60, -0.10], [s * 1.04, 1.80, -0.25], [s * 1.10, 2.10, -0.46]], 0.045, "black", 6)
        m.sign("habit", [s * 1.284, 2.05, -1.1], [s, 0, 0], 0.50)
    for x in (-0.60, 0.0, 0.60):    # clamps on the edge of the glass, with felt under them
        with m.only(0, 1):
            m.box([x, 4.07, -1.1], [0.14, 0.17, 0.34], "gun", bevel=0.015)
    m.part = 0


def beam(m, a, b, wide, high, material, top=None, cap="Zz", bevel=0.03, name=None):
    """A beam with four sides that gets thinner. a, b: its ends, wide and high: at both of them. top: the paint of what looks up or out."""
    a, b, before = np.asarray(a, float), np.asarray(b, float), (m.at, m.way)
    z = (b - a) / np.linalg.norm(b - a)
    out = np.array([a[0] + b[0], 0, a[2] + b[2]]) if abs(z[1]) > 0.8 else np.array([0, 1.0, 0])
    x = np.cross(out, z)
    x /= np.linalg.norm(x)
    y = np.cross(z, x)
    m.at, m.way = m.way @ a + m.at, m.way @ np.stack([x, y, z], 1)
    long = float(np.linalg.norm(b - a))
    near, far = ([[s * w / 2, t * h / 2, l] for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, h, l in ((wide[0], high[0], 0), (wide[1], high[1], long)))
    m.solid([near[::-1], far] + [[near[n], near[(n + 1) % 4], far[(n + 1) % 4], far[n]] for n in range(4)], [material, material, material, material, top or material, material], bevel)
    m.at, m.way = before


def strider():
    """NATO: a flat cabin with a face of glass, high up on four long legs with broad thighs, and two Lances under its chin."""
    m = Forge(1024, 103)
    m.told = True
    m.lighter = True
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        m.part = 4 + n
        way = lambda a, b, c: np.array([x * a, b, z * c])
        hip, knee, ankle = way(1.0, 5.0, 0.95), way(2.72, 6.25, 2.62), way(3.30, 0.62, 3.28)
        with m.only(0, 2):
            m.tube(hip - way(0.22, 0, 0.22), hip + way(0.22, 0, 0.22), 0.44, "gun", 12, bevel=0.03)
        # The thigh: dark inside, with a broad shield on top. The shin: a white blade that gets thin.
        beam(m, hip, knee, (0.44, 0.34), (0.40, 0.34), "gun")
        beam(m, hip + (knee - hip) * 0.20 + [0, 0.24, 0], hip + (knee - hip) * 0.93 + [0, 0.20, 0], (0.86, 0.62), (0.20, 0.18), "team", bevel=0.035)
        beam(m, knee + way(0, -0.10, 0), ankle, (0.62, 0.26), (0.50, 0.26), "enamel", bevel=0.04)
        side = np.array([z, 0, -x]) / np.sqrt(2)
        m.tube(knee - side * 0.36, knee + side * 0.36, 0.34, "gun", 12, bevel=0.03)
        with m.only(0, 2):
            m.tube(knee - side * 0.39, knee + side * 0.39, 0.19, "enamel", 10)
            band = knee * 0.42 + ankle * 0.58
            beam(m, band + (knee - ankle) * 0.035, band - (knee - ankle) * 0.035, (0.52, 0.49), (0.46, 0.44), "blue_glow", bevel=0)
        with m.only(0, 1):
            q = hip + [0, -0.42, 0]
            m.tube(q, hip * 0.35 + knee * 0.65 + [0, -0.20, 0], 0.11, "gun", 8)
            m.tube(q * 0.4 + (hip * 0.35 + knee * 0.65 + [0, -0.20, 0]) * 0.6, hip * 0.2 + knee * 0.8 + [0, -0.18, 0], 0.07, "steel", 8)
        # The foot: a dark ankle and a broad plate that does not sink in.
        m.tube(ankle - [0, 0.30, 0], ankle + [0, 0.16, 0], 0.21, "gun", 10)
        foot = way(3.36, 0, 3.36)
        out, to = unit(np.array([x, 0, z])), ankle - knee
        with m.only(0, 2):
            m.lathe(foot, [(0.34, 0.06), (0.36, 0.20), (0.24, 0.42)], ["gun", "enamel"], 9, cap="gun", smooth=False)
            for t in (0.0, 2 * np.pi / 3, -2 * np.pi / 3):    # three toes, each with a pad and a claw
                c = out * np.cos(t) + side * np.sin(t)
                beam(m, foot + c * 0.16 + [0, 0.27, 0], foot + c * 0.74 + [0, 0.13, 0], (0.34, 0.26), (0.30, 0.16), "enamel", bevel=0.03)
                beam(m, foot + c * 0.52 + [0, 0.05, 0], foot + c * 1.02 + [0, 0.045, 0], (0.42, 0.10), (0.24, 0.07), "gun", bevel=0.02)
        with m.only(3):
            m.lathe(foot, [(0.80, 0.0), (0.74, 0.12), (0.26, 0.36)], ["gun", "enamel"], 6, cap="gun", smooth=False)
        for s in (1, -1):    # what holds the plates of the calf
            m.bolts([knee + to * t + side * s * 0.352 + out * q for t in (0.13, 0.22, 0.31) for q in (-0.10, 0.10)], side * s, 0.026)
        g.joint(m, ankle + [0, 0.02, 0], side, 0.23, 0.50, "enamel")
        for s in (1, -1):
            g.ram(m, knee + to * 0.76 + side * s * 0.20, foot + side * s * 0.36 + out * 0.30 + [0, 0.20, 0], 0.05, 0.55)
        # The guard over the knee rises to a point, and the calf is broad.
        beam(m, knee + out * 0.24 + [0, -0.62, 0], knee + out * 0.40 + [0, 0.10, 0], (0.34, 0.60), (0.12, 0.16), "team", bevel=0.03)
        beam(m, knee + out * 0.40 + [0, 0.07, 0], knee + out * 0.34 + [0, 0.56, 0], (0.60, 0.13), (0.42, 0.09), "team", bevel=0.03)
        with m.only(0, 2):
            for s in (1, -1):
                beam(m, knee + to * 0.09 + side * s * 0.305, knee + to * 0.40 + side * s * 0.275, (0.08, 0.40), (0.06, 0.20), "enamel", bevel=0.025)
    m.part = 0
    # The cabin: flat and angular, wide in the middle.
    y = 5.32
    low, belt, roof = half((0.52, 1.70), (0.98, 0.70), (0.98, -1.20), (0.52, -2.06)), half((0.62, 2.06), (1.26, 0.86), (1.26, -1.34), (0.72, -2.34)), half((0.40, 0.84), (0.80, 0.40), (0.86, -1.16), (0.52, -2.00))
    m.slab(low, y - 0.86, y - 0.16, "shadow", high=belt, bottom=True, bevel=0.03)
    m.slab(belt, y - 0.16, y + 0.10, "enamel", bevel=0.03)
    m.slab(belt, y + 0.10, y + 0.98, "enamel", high=roof, bevel=0.045)
    V = lambda p, h: np.array([p[0], h, p[1]])
    face = [V(belt[-1], y + 0.12), V(belt[0], y + 0.12), V(roof[0], y + 0.96), V(roof[-1], y + 0.96)]
    window(m, face, (0.06, 0.94), (0.08, 0.95), 0.05, 0.04, "sky_glass")
    for _ in m.both("cheek"):
        cheek = [V(belt[0], y + 0.12), V(belt[1], y + 0.12), V(roof[1], y + 0.96), V(roof[0], y + 0.96)]
        window(m, cheek, (0.12, 0.86), (0.14, 0.90), 0.05, 0.04, "sky_glass")
        flank_ = [V(belt[1], y + 0.12), V(belt[2], y + 0.12), V(roof[2], y + 0.96), V(roof[1], y + 0.96)]
        with m.only(0, 1):
            d.plate(m, flank_, (0.06, 0.94), (0.10, 0.88), 0.06, "enamel", 0.025, 0.26)
        # Engines at both sides of the stern.
        drum(m, 0.86, y + 0.40, [(-2.46, 0.24), (-2.40, 0.33), (-1.40, 0.35), (-1.10, 0.24)], ["gun", "enamel", "enamel"], 12)
        m.disc([0.86, y + 0.40, -2.44], [0, 0, -1], 0.23, "amber", 10)
        d.lamp(m, 0.52, y - 0.04, 2.08, 0.22, 0.10, bars=False)
    parts.aerial(m, 0.36, y + 0.98, -1.70, 1.8)
    m.slab(half((0.66, 0.24), (0.72, -1.10), (0.46, -1.80)), y + 0.96, y + 1.06, "team", bevel=0.03)
    m.gap([[0, y + 1.063, 0.2], [0, y + 1.063, -1.76]], [0, 1, 0], 0.03)
    # The chin with both guns turns.
    m.part = 1
    m.lathe([0, 4.10, 1.0], [(0.30, 0), (0.52, 0.16), (0.52, 0.52)], "gun", 14, cap="gun")
    m.box([0, 4.42, 1.05], [1.30, 0.34, 0.60], "gun", bottom=True, bevel=0.04)
    m.part = 2
    for x in (-0.82, 0.82):
        with m.same("gun box"):
            m.box([x, 4.42, 0.98], [0.46, 0.50, 1.16], "enamel", bottom=True, bevel=0.05)
        with m.only(0, 2):
            lance(m, x, 4.42, 1.5, 3.72, 0.125, (2.10, 2.70))
        with m.only(3):
            m.tube([x, 4.42, 1.5], [x, 4.42, 3.3], 0.15, "gun", 8, ends=False)
            m.box([x, 4.42, 3.48], [0.34, 0.29, 0.48], "enamel", bottom=True)
    m.part = 0
    strider_gear(m, y, belt, roof)
    return m


def strider_gear(m, y, belt, roof):
    """High legs: pistons, cables, steps up to the door, and scratches as high as the last wood it went through."""
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        m.part = 4 + n
        way = lambda a, b, c: np.array([x * a, b, z * c])
        hip, knee, ankle = way(1.0, 5.0, 0.95), way(2.72, 6.25, 2.62), way(3.30, 0.62, 3.28)
        out, side = unit(np.array([x, 0, z])), unit(np.array([z, 0, -x]))
        shin = lambda t, o=0.0, a=0.0: knee * (1 - t) + ankle * t + out * o + side * a
        along = unit(ankle - knee)
        front = unit(out - along * (out @ along))
        # A piston behind the shin, a cable along it, steps on one leg, clamps, a plate with the number.
        with m.only(0, 1):
            m.tube(shin(0.10) - front * 0.36, shin(0.46) - front * 0.34, 0.075, "gun", 8), m.tube(shin(0.46) - front * 0.34, shin(0.82) - front * 0.22, 0.042, "steel", 6)
            m.box(shin(0.09) - front * 0.32, [0.22, 0.16, 0.22], "gun"), m.box(shin(0.83) - front * 0.18, [0.20, 0.14, 0.20], "gun")
        for t in (0.20, 0.42, 0.72):
            with m.only(0, 1):
                m.box(shin(t), [0.50 - 0.16 * t, 0.09, 0.50 - 0.16 * t], "gun", bottom=True)
        with m.only(0, 1):
            m.hose([shin(0.02) + side * 0.26, shin(0.10) + side * 0.34, shin(0.34) + side * 0.29, shin(0.60) + side * 0.25, shin(0.88) + side * 0.20, shin(1.0) + side * 0.22], 0.030, "black", 5)
        m.sign("number", shin(0.31) + front * 0.272 - side * 0.0, front, 0.40), m.sign("tally" if n == 0 else "chalk" if n == 1 else "arrows", shin(0.66) + front * 0.215, front, 0.24)
        for t in (0.12, 0.5, 0.86):
            m.tread(shin(t) + front * 0.25, 0.45, 0.6 if t > 0.4 else 0.35)
        m.sign("drips", shin(0.10) + front * 0.29, front, 0.30)
        foot = way(3.36, 0, 3.36)
        m.tread(foot + [0, 0.12, 0], 0.7, 0.8)
        if n == 0:
            for t in np.linspace(0.12, 0.90, 9):
                g.rung(m, shin(t) + side * 0.20, side, front, 0.24, 0.12)
        mid = hip * 0.45 + knee * 0.55 + [0, 0.27, 0]
        g.eye(m, mid, UP, side, 0.08, 0.026)
    m.part = 0
    V = lambda p, h, s=1: np.array([p[0] * s, h, p[1]])
    for s in (1, -1):
        flank_ = [V(belt[1], y + 0.12, s), V(belt[2], y + 0.12, s), V(roof[2], y + 0.96, s), V(roof[1], y + 0.96, s)]
        flank_ = flank_ if s > 0 else [flank_[1], flank_[0], flank_[3], flank_[2]]
        way, a = unit(np.cross(np.subtract(flank_[1], flank_[0]), np.subtract(flank_[3], flank_[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(flank_, a(0.30), 0.48, 0.061), way, 0.60), m.sign("habit" if s < 0 else "joke", d.on(flank_, a(0.70), 0.48, 0.061), way, 0.56)
        g.grab(m, d.on(flank_, a(0.52), 0.28, 0.06), d.on(flank_, a(0.52), 0.62, 0.06), 0.06, 0.016, way)
        # Under the belt: a shelf with a can, a rope, a net; a roll at the stern.
        with m.only(0, 1):
            m.box([s * 1.30, y - 0.18, -0.30], [0.36, 0.04, 1.00], "gun", bottom=True)
        if s > 0:
            g.jerry(m, 1.36, y - 0.16, -0.10, np.pi / 2, "pale"), g.jerry(m, 1.36, y - 0.16, -0.52, np.pi / 2, "plain")
        else:
            g.net(m, -1.36, y - 0.16, -0.30, 0.86, 0.32, 0.24, np.pi / 2, "strider net", 12)
        with m.only(0, 0), m.thin():
            m.hose([[s * 1.28, y - 0.16, 0.18], [s * 1.50, y - 0.10, 0.18], [s * 1.50, y - 0.10, -0.78], [s * 1.28, y - 0.16, -0.78]], 0.014, "gun", 4)
        m.sign("hot", [s * 1.212, y + 0.40, -1.9], [s, 0, 0], 0.24), m.sign("nostep", [s * 0.36, y + 1.063, -0.9], UP, 0.24, (0, 0, 1), on="team")
        m.tread([s * 1.1, y + 0.1, 0.3], 0.6, 0.5)
    g.rope(m, [[1.0, 4.78, -1.0], [0.8, 4.40, -1.3], [0.2, 4.30, -1.5], [-0.5, 4.36, -1.4], [-1.0, 4.78, -1.0]], 0.026)
    d.roll(m, [-0.40, y + 1.06, -1.98], [0.40, y + 1.06, -1.98], 0.10, "strider roll", 2)
    m.part = 0


def base_carrier():
    """A headquarters on two broad tracks. In front the bridge, a room of glass under a wide roof. Behind it stand the folded walls, and between them the dome,
    closed like a bud. At the stern lie the engines with their fans, a dish and a yellow crane."""
    m = Forge(1536, 151)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 2.55, [4.65, 3.10, 1.55, 0.0, -1.55, -3.10, -4.65], 0.56, 1.36, (5.85, 1.06), (-5.85, 1.02), 0.52)
        # Skirts: five heavy plates, two of them in the colour of the side.
        for n, (z, long) in enumerate(((5.05, 2.2), (2.72, 2.3), (0.36, 2.3), (-2.0, 2.3), (-4.45, 2.4))):
            a, b, y = z + long / 2, z - long / 2, 1.02 if n % 2 else 0.90
            face = [[3.38, y, a - (0.60 if n == 0 else 0.14)], [3.38, y, b + (0.60 if n == 4 else 0.14)], [3.38, y + 0.45, b + 0.03], [3.38, 1.94, b + 0.03], [3.38, 1.94, a - 0.03], [3.38, y + 0.45, a - 0.03]]
            standing(m, 3.22, 3.38, [(p[2], p[1]) for p in face], "team" if n in (1, 3) else "enamel", 0.035)
            m.outline(face, 0.13, 0.40, 0.03)
        d.lamp(m, 2.30, 2.02, 6.72, 0.62, 0.22)
        d.lamp(m, 2.55, 2.05, -6.90, 0.46, 0.18, "red", -1, False)
        steps(m, 3.24, (0.50, 0.78), 3.9, 0.9)
    m.box([0, 1.20, 0], [3.7, 1.10, 12.4], "dark", bottom=True)
    # The deck over the tracks: a white edge around a dark floor.
    low, high = half((3.0, 6.95), (3.32, 6.2), (3.32, -6.6), (2.95, -6.95)), half((2.70, 6.30), (3.22, 5.65), (3.22, -6.45), (2.88, -6.78))
    m.slab(low, 1.72, 2.36, "enamel", high=high, bevel=0.05)
    m.slab(half((2.98, 2.50), (2.98, -6.35), (2.75, -6.56)), 2.34, 2.42, "gun")
    m.face([[-1.8, 0.75, 6.2], [1.8, 0.75, 6.2], [3.0, 1.72, 6.95], [-3.0, 1.72, 6.95]], "enamel")
    m.face([[1.8, 0.75, -6.2], [-1.8, 0.75, -6.2], [-2.95, 1.72, -6.95], [2.95, 1.72, -6.95]], "shadow")
    m.box([0, 1.60, 6.98], [4.2, 0.34, 0.20], "hazard", bottom=True, bevel=0.04)
    d.louvres(m, [[1.6, 1.86, -6.93], [-1.6, 1.86, -6.93], [-1.6, 2.24, -6.88], [1.6, 2.24, -6.88]], count=5, deep=0.05, material="gun")
    # The bridge. Its glass leans out all around, like that of a ship, and the roof stands out over it.
    foot = half((1.95, 6.10), (2.70, 5.30), (2.70, 2.62))
    waist = half((1.80, 5.72), (2.44, 5.02), (2.44, 2.70))
    brow = half((2.00, 6.16), (2.78, 5.32), (2.78, 2.56))
    m.slab(foot, 2.34, 3.42, "enamel", high=waist, bevel=0.05)
    m.slab([(x * 1.02, 0.08 + z) for x, z in waist], 3.40, 3.56, "blue_glow", bevel=0.02)
    V = lambda p, y: np.array([p[0], y, p[1]])
    m.slab(waist, 3.54, 4.62, "enamel", high=brow, bevel=0.04)
    front = [V(waist[-1], 3.54), V(waist[0], 3.54), V(brow[0], 4.62), V(brow[-1], 4.62)]
    for a in ((0.03, 0.34), (0.36, 0.64), (0.66, 0.97)):
        window(m, front, a, (0.16, 0.94), 0.05, 0.035, "sky_glass")
    d.louvres(m, [V(foot[-1], 2.34), V(foot[0], 2.34), V(waist[0], 3.42), V(waist[-1], 3.42)], (0.24, 0.76), (0.20, 0.82), 7, 0.07, "gun", 0.06)
    for _ in m.both("pane"):
        for n in (0, 1):
            wall = [V(waist[n], 3.54), V(waist[n + 1], 3.54), V(brow[n + 1], 4.62), V(brow[n], 4.62)]
            for a in ((0.08, 0.92),) if n == 0 else ((0.04, 0.48), (0.52, 0.96)):
                window(m, wall, a, (0.16, 0.94), 0.05, 0.035, "sky_glass")
        plate_ = [V(foot[1], 2.34), V(foot[2], 2.34), V(waist[2], 3.42), V(waist[1], 3.42)]
        with m.only(0, 2):
            d.plate(m, plate_, (0.08, 0.60), (0.18, 0.84), 0.07, "team", 0.025, 0.30)
        with m.only(0, 1):
            d.plate(m, plate_, (0.66, 0.92), (0.04, 0.92), 0.05, "pale", 0.025, 0.30)
    m.slab([(x * 1.03, 4.2 + (z - 4.2) * 1.03) for x, z in brow], 4.60, 4.86, "enamel", bevel=0.05)
    m.slab(half((1.72, 5.72), (2.46, 4.94), (2.46, 2.86)), 4.84, 4.97, "team", bevel=0.03)
    for x in (-0.82, 0.82):
        m.gap([[x, 4.975, 5.68], [x, 4.975, 2.9]], [0, 1, 0], 0.04)
    m.gap([[-2.44, 4.975, 4.30], [2.44, 4.975, 4.30]], [0, 1, 0], 0.04)
    with m.only(0, 2):
        m.box([1.45, 5.08, 3.55], [1.30, 0.26, 0.96], "enamel", bevel=0.05)
        d.louvres(m, [[0.95, 5.215, 3.92], [1.95, 5.215, 3.92], [1.95, 5.215, 3.18], [0.95, 5.215, 3.18]], count=6, deep=0.05, material="gun")
        m.lathe([-1.35, 4.96, 4.2], [(0.44, 0), (0.38, 0.14), (0.16, 0.20), (0.14, 0.48)], ["enamel", "enamel", "gun"], 14, cap="gun")
        for x in (-2.15, 2.15):
            with m.same("beacon"):
                m.lathe([x, 4.96, 5.02], [(0.16, 0), (0.15, 0.18), (0.0, 0.28)], ["amber", "amber"], 8)
    parts.aerial(m, 2.25, 4.97, 3.0, 1.0)
    d.hatch(m, 0.25, 4.97, 5.02, 0.36, scopes=0)
    # The radar of the bridge turns.
    m.part = 3
    m.box([-1.35, 5.64, 4.2], [1.9, 0.44, 0.22], "enamel", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.box([-1.35, 5.64, 4.33], [1.7, 0.30, 0.06], "gun", bottom=True)
    m.part = 0

    # Folded walls: on each side three leaves, the middle one thick, lower towards the outside. The outer one shows its windows, which are lit.
    for _ in m.both("walls"):
        for x0, x1, top, back, front_, paint in ((1.70, 2.02, 4.56, -3.10, 2.20, "enamel"), (2.10, 2.74, 4.20, -2.90, 2.08, "team"), (2.82, 3.00, 3.84, -2.60, 1.90, "enamel")):
            x = (x0 + x1) / 2
            standing(m, x0, x1, [(front_, 2.40), (back, 2.40), (back, top - 0.80), (back + 0.70, top), (front_ - 0.70, top), (front_, top - 0.80)], paint, 0.05)
            m.gap([[x, top + 0.003, back + 0.8], [x, top + 0.003, front_ - 0.8]], [0, 1, 0], 0.05)
        out = [[3.0, 2.44, 1.88], [3.0, 2.44, -2.58], [3.0, 3.84, -2.58], [3.0, 3.84, 1.88]]
        with m.only(0, 2):
            for a in ((0.17, 0.35), (0.41, 0.59), (0.65, 0.83)):
                m.face([d.on(out, u, v, 0.02) for u, v in ((a[0], 0.22), (a[1], 0.22), (a[1], 0.56), (a[0], 0.56))], "pane")
            d.plate(m, out, (0.18, 0.82), (0.68, 0.92), 0.05, "team", 0.02)
        with m.only(0, 1):
            for a in (0.13, 0.38, 0.62, 0.87):
                p = d.on(out, a, 0.5)
                with m.same("rib"):
                    m.box(p + [0.03, -0.1, 0], [0.12, 1.10, 0.16], "enamel", bottom=True, bevel=0.03)
        # Legs that will carry it, folded up at the corners.
        for z in (-6.02,):
            with m.same("jack"):
                m.box([2.78, 2.62, z], [0.70, 0.44, 0.76], "gun", bevel=0.04)
                m.box([2.78, 3.34, z], [0.40, 1.10, 0.46], "yellow", bevel=0.04)
                m.box([2.78, 3.94, z], [0.66, 0.14, 0.78], "hazard", bottom=True, bevel=0.03)
    # The dome, closed like a bud: broad folds in the colour of the side between white ribs, and a light on top.
    middle, count = -0.55, 8
    m.lathe([0, 2.40, middle], [(1.56, 0), (1.56, 0.34), (1.40, 0.42)], ["enamel", "enamel"], 20, cap="gun")
    rows = ((1.34, 2.78), (1.56, 3.40), (1.54, 4.15), (1.28, 4.90), (0.80, 5.50), (0.20, 5.80))
    fold = lambda r, y, deep: [[np.sin(t) * r * k, y, middle + np.cos(t) * r * k] for n in range(count) for t, k in ((n * 2 * np.pi / count, 1), ((n + 0.5) * 2 * np.pi / count, deep))]
    m.sheet([fold(r, y, 0.88) for r, y in rows], "team", True, 20, coarse=((0, 2, 3, 4, 5), range(count * 2 + 1)))
    with m.only(0, 2):
        for n in range(count):
            t = n * 2 * np.pi / count
            with m.same("rib of the dome"):
                m.place(0, 0, middle, t)
                m.hose([[0, y, r + 0.03] for r, y in rows], 0.11, "enamel", 6)
                m.place()
    m.lathe([0, 5.66, middle], [(0.36, 0), (0.36, 0.20), (0.24, 0.26), (0.20, 0.42)], ["enamel", "enamel", "crystal"], 10, cap="crystal")

    # The stern: the engines under two large fans, the dish on the left and the crane on the right.
    prism(m, [(-3.30, 2.40, 0.98), (-6.55, 2.40, 0.98), (-6.40, 3.50, 0.86), (-3.30, 3.50, 0.86)], "enamel", 0.06)
    for z in (-4.12, -5.62):
        with m.same("large fan"):
            m.lathe([0, 3.49, z], [(0.74, 0), (0.74, 0.14), (0.62, 0.15), (0.60, 0.03)], ["enamel", "enamel", "dark"], 18, cap="black")
            with m.only(0, 2):
                for t in np.linspace(0, 2 * np.pi, 6)[:-1]:
                    p, q, c = np.array([np.cos(t), 0, np.sin(t)]), np.array([np.cos(t + 0.6), 0, np.sin(t + 0.6)]), np.array([0, 3.57, z])
                    m.face([c + q * 0.10, c + q * 0.58, c + p * 0.58 + [0, 0.05, 0], c + p * 0.10 + [0, 0.05, 0]], "steel")
                m.lathe([0, 3.54, z], [(0.15, 0), (0.15, 0.09)], "enamel", 8, cap="enamel")
    with m.only(0, 2):
        m.lathe([-1.86, 2.40, -4.55], [(0.62, 0), (0.56, 0.30), (0.34, 0.40), (0.30, 1.75)], ["enamel", "enamel", "gun"], 14, cap="gun")
    m.lathe([-1.86, 4.02, -4.55], [(0.34, 0), (0.80, 0.14), (1.22, 0.46), (1.26, 0.56), (1.16, 0.56), (0.72, 0.26), (0.0, 0.16)], ["shadow", "shadow", "team", "team", "enamel", "enamel"], 20)
    with m.only(0, 2):
        for t in (0.5, 2.6, 4.7):
            with m.only(0, 1), m.same("strut of the dish"):
                m.tube([-1.86 + np.sin(t) * 0.9, 4.36, -4.55 + np.cos(t) * 0.9], [-1.86, 4.90, -4.55], 0.035, "gun", 5, ends=False)
        m.lathe([-1.86, 4.84, -4.55], [(0.17, 0), (0.17, 0.18)], "crystal", 8, cap="crystal")
    with m.only(0, 2):
        m.lathe([1.90, 2.40, -4.70], [(0.84, 0), (0.84, 0.26), (0.64, 0.34), (0.58, 1.40)], ["gun", "yellow", "yellow"], 14, cap="gun")
    m.box([1.90, 4.30, -4.80], [1.00, 1.15, 1.40], "yellow", bevel=0.07, taper=(0.85, 0.8))
    m.box([1.90, 4.36, -5.72], [0.96, 0.86, 0.50], "gun", bottom=True, bevel=0.05)
    beam(m, [1.90, 5.10, -5.05], [1.90, 5.02, 1.50], (0.56, 0.44), (0.56, 0.40), "yellow", bevel=0.05)
    with m.only(0, 2):
        for z in (-3.2, -1.9, -0.6, 0.7):
            with m.same("stripe of the crane"):
                m.box([1.90, 5.075, z], [0.60, 0.50, 0.26], "gun", bottom=True)
        m.tube([1.58, 5.02, 1.60], [2.22, 5.02, 1.60], 0.30, "gun", 12)
        m.tube([1.90, 3.95, -3.95], [1.90, 4.86, -2.5], 0.13, "steel", 8)
        for x in (-1.12, 1.12):
            with m.same("exhaust"):
                m.lathe([x, 2.40, -6.28], [(0.17, 0), (0.17, 1.50), (0.23, 1.52), (0.23, 1.75), (0.13, 1.75)], ["steel", "steel", "gun", "black"], 10, cap="black")
    base_carrier_gear(m, foot, waist, brow)
    return m


def base_carrier_gear(m, foot, waist, brow):
    """Forty people live here: a deck chair under a parasol on the roof, washing on a line, a flower in a pot, and tools for everything."""
    V = lambda p, y, s=1: np.array([p[0] * s, y, p[1]])
    for s in (1, -1):
        out, face = [s, 0, 0], s * 3.382
        for n, (z, name, high) in enumerate(((5.05, "tally", 0.52), (2.72, "habit" if s > 0 else "joke", 0.70), (0.36, "number", 0.80), (-2.0, "joke" if s > 0 else "habit", 0.70), (-4.45, "chalk", 0.50))):
            team = n in (1, 3)
            m.sign(name, [face, 1.46, z], out, high, on="team" if team else "plain")
            for q in (-0.62, 0.62):
                g.hinge(m, [s * 3.37, 1.93, z + q], [0, 0, 1], [s, 0.4, 0], 0.24, 0.03)
                g.grab(m, [face, 1.72, z + q - 0.12], [face, 1.72, z + q + 0.12], 0.06, 0.016, out)
            m.tread([face, 1.0, z], 0.7, 0.55), m.tread([s * 3.1, 2.36, z], 0.5, 0.5)
        m.sign("patch", [face, 1.36, -3.80], out, 0.44, turned=0.05), m.sign("arrows", [face, 1.42, 5.72], out, 0.26), m.sign("weight", [face, 1.50, -5.15], out, 0.34)
        for z in (1.54, -0.82):
            g.rung(m, [s * 3.36, 1.10, z], out, wide=0.36), g.rung(m, [s * 3.36, 1.52, z], out, wide=0.36)
        # A rail along the deck and around the bow, rope in the corners.
        for z0, z1 in ((5.35, 2.70), (-3.10, -5.45)):
            with m.only(0, 1), m.thin():
                m.hose([[s * 3.10, 2.38, z0], [s * 3.10, 3.06, z0], [s * 3.10, 3.06, z1], [s * 3.10, 2.38, z1]], 0.026, "gun", 5)
                m.tube([s * 3.10, 2.72, z0], [s * 3.10, 2.72, z1], 0.018, "gun", 5)
        g.coil(m, s * 2.55, 2.37, 5.95, 0.17, 3, 0.03, "carrier coil"), g.eye(m, [s * 1.9, 1.24, 6.60], unit([0, -0.6, 0.8]), (1, 0, 0), 0.13, 0.045), g.eye(m, [s * 1.9, 1.24, -6.60], unit([0, -0.6, -0.8]), (1, 0, 0), 0.13, 0.045)
        # The bridge: a ladder to its roof, wipers, a number on its shoulder.
        side = [V(foot[1], 2.34, s), V(foot[2], 2.34, s), V(waist[2], 3.42, s), V(waist[1], 3.42, s)]
        side = side if s > 0 else [side[1], side[0], side[3], side[2]]
        way, a = unit(np.cross(np.subtract(side[1], side[0]), np.subtract(side[3], side[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(side, a(0.34), 0.52, 0.074), way, 0.62, on="team")
        g.ladder(m, d.on(side, a(0.80), 0.02, 0.05), d.on(side, a(0.80), 1.0, 0.05), way, 0.40, 5, 0.12)
        with m.only(0, 1), m.thin():
            m.hose([[s * 2.76, 4.70, 2.95], [s * 2.92, 4.86, 2.95], [s * 2.92, 5.30, 2.95], [s * 2.70, 5.36, 2.95]], 0.022, "gun", 5), m.hose([[s * 2.76, 4.70, 3.35], [s * 2.92, 4.86, 3.35], [s * 2.92, 5.30, 3.35], [s * 2.70, 5.36, 3.35]], 0.022, "gun", 5)
        # The outer wall: rings, tie-downs, what must not be forgotten.
        for z in (1.2, -1.9):
            g.eye(m, [s * 2.42, 4.205, z], UP, (0, 0, 1), 0.11, 0.036)
        for z in (-0.35, -1.45, 0.75):
            m.sign("drips", [s * 3.024, 3.10, z], out, 0.50)
        m.sign("hands", [s * 3.024, 2.70, 1.52], out, 0.36), m.sign("lift", [s * 3.024, 2.70, -2.28], out, 0.36)
    # The bow: spare links across it, and a number that one reads from ahead.
    bow = [[-1.8, 0.75, 6.2], [1.8, 0.75, 6.2], [3.0, 1.72, 6.95], [-3.0, 1.72, 6.95]]
    ahead = unit(np.cross(np.subtract(bow[1], bow[0]), np.subtract(bow[3], bow[0])))
    g.spare_links(m, d.on(bow, 0.26, 0.20, 0.01), d.on(bow, 0.74, 0.20, 0.01), ahead, 0.46, 7)
    m.sign("number", [0.0, 2.04, 6.915], unit([0, 0.35, 1]), 0.44), m.sign("bar", [1.4, 2.04, 6.915], unit([0, 0.35, 1]), 0.26), m.sign("bar", [-1.4, 2.04, 6.915], unit([0, 0.35, 1]), 0.26)
    aft = [[1.8, 0.75, -6.2], [-1.8, 0.75, -6.2], [-2.95, 1.72, -6.95], [2.95, 1.72, -6.95]]
    m.sign("number", d.on(aft, 0.24, 0.58, 0.004), unit([0, -0.6, -0.8]), 0.60), m.sign("tow", d.on(aft, 0.76, 0.58, 0.004), unit([0, -0.6, -0.8]), 0.40)
    # The roof of the bridge: who has no watch lies in the sun.
    m.place(-0.10, 4.97, 3.40, 2.6)
    with m.only(0, 1):
        for x in (-0.27, 0.27):
            m.hose([[x, 0.0, -0.42], [x, 0.30, 0.30], [x, 0.72, 0.62]], 0.022, "wood", 5), m.tube([x, 0.0, 0.46], [x, 0.34, -0.36], 0.022, "wood", 5)
        cloth = [[-0.25, 0.32, -0.40], [0.25, 0.32, -0.40], [0.25, 0.22, 0.10], [-0.25, 0.22, 0.10]], [[-0.25, 0.22, 0.10], [0.25, 0.22, 0.10], [0.25, 0.72, 0.62], [-0.25, 0.72, 0.62]]
        for q in cloth:
            m.solid([q[::-1], q], "team")
    m.place(0.55, 4.97, 3.95)
    with m.only(0, 1):
        m.tube([0, 0, 0], [0, 1.42, 0], 0.024, "wood", 6)
        m.lathe([0, 1.10, 0], [(0.78, 0), (0.42, 0.24), (0.001, 0.36)], ["canvas", "team"], 10)
        m.lathe([0, 1.07, 0], [(0.001, 0.36), (0.42, 0.24), (0.78, 0)], "canvas", 10)
    m.place()
    with g.near(m):
        m.lathe([-1.95, 4.97, 3.30], [(0.09, 0), (0.13, 0.20), (0.15, 0.22), (0.12, 0.20)], "clay", 9, cap="dark"), m.tube([-1.95, 5.15, 3.30], [-1.93, 5.52, 3.31], 0.013, "green", 4), m.lathe([-1.93, 5.50, 3.31], [(0.02, 0), (0.09, 0.03), (0.03, 0.05)], "hazard", 8, cap="brass")
    with m.only(0, 0):    # washing between the bridge and the dome
        m.hose([[-0.9, 5.42, 2.80], [-0.9, 5.30, 1.9], [-0.7, 5.62, 0.35]], 0.010, "rope", 4), m.tube([-0.9, 4.95, 2.80], [-0.9, 5.44, 2.80], 0.022, "wood", 5)
    with g.near(m):
        for z, wide, high, stuff in ((2.42, 0.36, 0.42, "bone"), (1.98, 0.26, 0.52, "team"), (1.52, 0.40, 0.34, "canvas")):
            y = np.interp(z, [0.35, 1.9, 2.8], [5.62, 5.30, 5.42]) - 0.02
            q = [[-0.88, y - high, z + wide / 2], [-0.88, y - high, z - wide / 2], [-0.88, y, z - wide / 2], [-0.88, y, z + wide / 2]]
            g.cloth(m, q, stuff)
    m.sign("bare", [0.0, 4.976, 5.05], UP, 0.60, (0, 0, -1), on="team")
    # Behind: cans, a net, a crate, shovels, fire bottles by the engine; the crane has its load written on it.
    for k in range(4):
        g.jerry(m, -2.82, 2.42, -3.40 - 0.20 * k, np.pi / 2 * 0, "pale" if k % 2 else "plain")
    g.net(m, -2.78, 2.42, -5.25, 1.1, 0.52, 0.30, np.pi / 2, "carrier net", 21), d.crate(m, 2.70, 2.42, -3.42, (0.46, 0.34, 0.40), "canvas", "carrier box")
    for z in (-3.62, -3.90):
        g.flask(m, [1.06, 2.46, z], [1.06, 3.00, z], 0.09, "red")
    m.sign("hot", [0.94, 3.10, -5.0], unit([1, 0.1, 0]), 0.40), m.sign("oil", [0.55, 2.426, -3.05], UP, 0.50, (0, 0, 1))
    m.sign("weight", [2.372, 4.34, -4.80], unit([1, 0.13, 0]), 0.56), m.sign("tally", [2.39, 4.22, -5.30], unit([1, 0.13, 0]), 0.36), m.sign("bar", [2.186, 5.04, 1.16], [1, 0, 0], 0.20), m.sign("bar", [1.614, 5.04, 1.16], [-1, 0, 0], 0.20)


# The post truck is the gold truck with other goods. The game only needs its two pictures, so its .glb is deleted again.
MODELS = {"gold-runner": (gold_runner, "units"), "chameleon": (chameleon, "units"), "refractor": (refractor, "units"), "strider": (strider, "units"), "base-carrier": (base_carrier, "units"), "post-truck": (lambda: gold_runner(("letters", "parcel")), "units")}
