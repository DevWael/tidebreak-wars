"""Vehicles of NATO that all its countries share: the gold truck, the Chameleon, the Refractor, the Strider and the base that drives."""
import sys
from pathlib import Path

import numpy as np

import details as d
import paints
import parts
from kit import Forge
from make_models import lattice, noise, smooth
from models.economy import letters, parcel    # what the gold truck carries in the missions
from tanks import running_gear
from wheels import lance, window    # brings the paint sky_glass with it
from nato import rod

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
from trucks import drum, flank, outside_mirror, prism, steps  # noqa: E402


def nuggets(s):
    """Gold in lumps, lit by itself. It has no blue at all, so no coat of a country lies on it."""
    fine, large = noise(s.P, 0.26, 143, 2), noise(s.P, 0.9, 144)
    return np.array([0.80, 0.46, 0.01]) * (0.30 + 0.50 * fine + 0.30 * large)[..., None], 0.5, 0.2, 0.12 + 0.08 * fine, 0.05 * fine


def ingot(s):
    return np.array([1.0, 0.75, 0.13]) * (0.86 + 0.22 * noise(s.P, 0.5, 163))[..., None], 0.35, 0.2, 0.22, 0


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


def gold_runner(cargo=("nuggets", "ingot")):
    """NATO's gold truck: a wedge of glass between two broad mudguards, a deep hopper with wide shoulders in the colour of the side, full of gold, and a yellow scoop."""
    m = Forge(1024, 153)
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
        k = r.uniform(0.27, 0.40)
        with m.only(0, 3), m.same("lump"):
            m.place(*(pile(u, v) + [0, 0.12 if n == 0 else 0, 0]), n * 1.7, 0.4 * np.sin(n * 2.3))
            m.box([0, 0.08 * k, 0], [1.9 * k, 1.1 * k, 1.3 * k], cargo[1], taper=(0.66, 0.6))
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
            m.box([0, 0.08 * k, 0], [1.9 * k, 1.1 * k, 1.3 * k], cargo[1], taper=(0.66, 0.6))
        m.place()
    for _ in m.both("arm"):
        for x0, x1, line in ((1.54, 1.64, [(4.10, 0.15), (3.58, 0.15), (3.50, 1.02), (3.72, 1.02)]), (1.58, 1.74, [(3.86, 0.40), (3.52, 0.40), (0.86, 1.30), (0.86, 1.74), (1.10, 1.74), (3.36, 1.10), (3.86, 0.78)])):
            a, b = [[x1, y, z] for z, y in line], [[x0, y, z] for z, y in line]
            count = len(line)
            m.solid([a, b[::-1]] + [[b[(n + 1) % count], a[(n + 1) % count], a[n], b[n]] for n in range(count)], "yellow", 0.02)
        with m.only(0, 1):
            for z, y in ((0.98, 1.52), (3.66, 0.58)):
                m.tube([1.56, y, z], [1.77, y, z], 0.11, "gun", 10)
    return m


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
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 1.72, [2.62, 1.57, 0.52, -0.52, -1.57, -2.62], 0.38, 0.80, (3.60, 0.76), (-3.52, 0.74), 0.38, dark=True)
        # Four scales lie over each track, each one on the one behind it. Each ends in a point.
        for n, (z, paint) in enumerate(((2.35, "enamel"), (0.80, "team"), (-0.75, "team"), (-2.30, "enamel"))):
            slope = lambda x, y_: 1.60 - 0.36 * (x - 1.2) + 0.10 * (y_ - z)
            top = scale(m, [(1.18, z + 0.98), (1.86, z + 0.98), (2.36, z + 0.36), (2.36, z - 0.40), (1.94, z - 0.98), (1.18, z - 0.98)], slope, 0.13, paint)
            m.outline(top, 0.11, 0.30, 0.026)
        with m.only(0, 2):
            m.box([1.98, 1.00, -0.1], [0.10, 0.40, 5.6], "gun", bottom=True, bevel=0.02)
        d.lamp(m, 1.02, 1.10, 3.86, 0.30, 0.12)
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
    return m


def refractor():
    """NATO: eight wheels, and on its back a large prism of glowing glass between two rings in the colour of the side. A lens in front of it throws the beam."""
    m = Forge(1024, 102)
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
    return m


# The post truck is the gold truck with other goods. The game only needs its two pictures, so its .glb is deleted again.
MODELS = {"gold-runner": (gold_runner, "units"), "chameleon": (chameleon, "units"), "refractor": (refractor, "units"), "post-truck": (lambda: gold_runner(("letters", "parcel")), "units")}
