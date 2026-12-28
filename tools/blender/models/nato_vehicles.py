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


for _paint in (nuggets, ingot, amber, letters, parcel):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"nuggets", "ingot", "amber", "letters", "parcel"}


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


# The post truck is the gold truck with other goods. The game only needs its two pictures, so its .glb is deleted again.
MODELS = {"gold-runner": (gold_runner, "units"), "post-truck": (lambda: gold_runner(("letters", "parcel")), "units")}
