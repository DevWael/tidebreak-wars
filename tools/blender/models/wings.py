"""Aircraft with a smooth skin."""
import sys
from pathlib import Path

import numpy as np

from kit import Forge

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
import stealth  # noqa: E402
from stealth import Skin, bump, canopy, engine, fin  # noqa: E402


class Smooth(Skin):
    """The skin of tools/models/stealth.py for a Forge: near it is fine, far away it has few pieces, and both are baked from the same surface."""

    def piece(self, xs, shares, material, up=1, far=None):
        far = far or (range(len(xs)), range(len(shares)))
        finer = lambda values, step: np.interp(np.arange((len(values) - 1) * step + 1) / step, np.arange(len(values)), values)
        for levels, along, across in (((0, 1), finer(xs, 2), finer(shares, 2)), ((2, 3), [xs[n] for n in far[0]], [shares[n] for n in far[1]])):
            across = across[::-1] if up else across
            with self.m.only(*levels):
                self.m.sheet([[self.at(x, s, up) for s in across] for x in along], material, crease=50, coarse=(range(len(along)), range(len(across))))


def seams(m, height, lines, wide=0.035, up=1):
    """Joints between panels: they follow the skin."""
    for line in lines:
        line, points = np.asarray(line, float), []
        for a, b in zip(line[:-1], line[1:]):
            count = max(1, int(np.linalg.norm(b - a) / 0.35))
            points += [a + (b - a) * t / count for t in range(count)]
        points = [np.array([x, height(x, z) + 0.004 * up, z]) for x, z in [*points, line[-1]]]
        for a, b in zip(points[:-1], points[1:]):
            x, z = (a[0] + b[0]) / 2, (a[2] + b[2]) / 2
            slope = np.array([height(x - 0.05, z) - height(x + 0.05, z), 0.1, height(x, z - 0.05) - height(x, z + 0.05)]) * up
            m.gap([a, b], slope, wide)


def doors(m, height, outline, up=1):
    """A lid in the skin, with fasteners inside of its joint."""
    outline = np.asarray(outline, float)
    seams(m, height, [np.concatenate([outline, outline[:1]])], 0.04, up)
    middle = outline.mean(0)
    for a, b in zip(outline, np.roll(outline, -1, 0)):
        for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / 0.22))):
            x, z = a + (b - a) * t
            x, z = np.array([x, z]) + (middle - [x, z]) / np.linalg.norm(middle - [x, z]) * 0.08
            m.bolts([[x, height(x, z), z]], [0, up, 0], 0.017, high=0.35)


def nightjar():
    """NATO's bomber: a cranked arrow with two tails that lean inwards. Its white skin is laid out in panels, with dark edges that swallow radar. 17 m across."""
    m = Forge(1024, 31)
    tip = 8.55
    front = lambda x: float(np.interp(x, [0, 3.1, tip], [5.35, 0.35, -2.55]))
    back = lambda x: float(np.interp(x, [0, 1.5, 3.1, tip], [-3.05, -3.95, -2.35, -3.35]))
    ease = lambda t: t * t * (3 - 2 * t)

    def thick(x, z, most):
        f, b = front(x), back(x)
        s = np.clip((f - z) / (f - b), 0, 1)
        return most * np.interp(x, [0, 3.1, tip], [1, 0.42, 0.10]) * min(1, np.sin(min(1, s / 0.40) * np.pi / 2), ease(min(1, (1 - s) / 0.62)) * 0.4 + 0.6 * min(1, (1 - s) / 0.62))
    top = lambda x, z: thick(x, z, 0.52) + bump(x, z, 0, 1.25, 4.6, -3.4, 0.46)
    low = lambda x, z: -thick(x, z, 0.38) - bump(x, z, 0, 1.6, 3.4, -3.2, 0.12)
    skin = Smooth(m, front, back, top, low)
    inner, outer = [0, 0.42, 0.85, 1.30, 1.9, 2.5, 3.1], [3.1, 4.2, 5.3, 6.4]
    chord = [0.09, 0.2, 0.32, 0.44, 0.58, 0.72, 0.84, 0.93]
    every = ([0, 1, 3, 6], [0, 2, 3, 5, 7])
    for _ in m.both("wing"):
        skin.piece(inner, chord, "enamel", far=every)
        skin.piece(inner, [0, 0.09], "gun", far=([0, 1, 3, 6], [0, 1]))
        skin.piece(inner, [0.93, 1], "gun", far=([0, 1, 3, 4, 6], [0, 1]))
        skin.piece(outer, [0.13, 0.38, 0.62, 0.86], "enamel", far=([0, 3], range(4)))
        skin.piece([6.4, 7.8], [0.13, 0.38, 0.62, 0.86], "team")
        skin.piece([7.8, tip], [0.13, 0.38, 0.62, 0.86], "enamel")
        for a, b in ((0, 0.13), (0.86, 1)):
            skin.piece([3.1, 6.4, tip], [a, b], "gun", far=([0, 2], [0, 1]))
        skin.piece([0, 0.85, 1.6, 3.1, tip], [0, 0.38, 0.62, 1], "shadow", 0)
        engine(m, skin, 1.72, 0.50, 1.45, -2.1, 0.34, "enamel")
        fin(m, [(2.72, top(2.72, -1.2) - 0.05, -0.75), (2.72, top(2.72, -2.2) - 0.05, -2.45)], [(1.82, 1.62, -2.35), (1.82, 1.62, -3.15)], 0.08, "team")
        with m.only(0, 1):
            m.disc([tip - 0.12, 0.05, -2.80], [0.5, 0.8, 0], 0.05, "white_lamp", 6)
            # A fairing at the foot of each tail, a small aerial and a scoop on the back.
            m.box([0.62, top(0.62, 1.1) + 0.02, 1.1], [0.16, 0.10, 0.34], "gun", taper=(0.7, 0.5), shift=(0, -0.05), bevel=0.015)
        # Doors over the bombs, with saw teeth, and lids for the ground crew.
        seams(m, top, [[(0.0, 0.75), (0.28, 0.55), (0.56, 0.75), (0.84, 0.55), (0.84, -2.0), (0.56, -2.2), (0.28, -2.0), (0.0, -2.2)]], 0.055)
        doors(m, top, [(1.35, 1.75), (2.00, 1.45), (2.00, 0.70), (1.35, 0.95)][::-1])
        doors(m, top, [(2.42, 0.55), (2.98, 0.05), (2.98, -0.65), (2.42, -0.45)][::-1])
        doors(m, top, [(3.65, -0.62), (4.45, -1.00), (4.45, -1.55), (3.65, -1.35)][::-1])
        # The joints from edge to edge, and the flaps at the back of the wing with their hinges.
        seams(m, top, [[(1.12, 3.25), (1.12, 1.75)], [(2.30, 1.50), (2.30, -2.6)], [(3.1, 0.0), (3.1, -2.1)], [(4.75, -0.95), (4.75, -2.5)], [(5.65, -1.45), (5.65, -2.7)],
                       [(2.30, -0.85), (3.1, -0.95), (4.75, -1.70), (6.35, -2.15)]], 0.035)
        seams(m, top, [[(3.22, -1.78), (4.70, -2.05), (6.30, -2.42)], [(3.22, -1.78), (3.22, -2.25)], [(6.30, -2.42), (6.30, -2.85)]], 0.06)
        with m.baked():
            for x in (3.6, 4.3, 5.1, 5.9):
                z = np.interp(x, [3.22, 4.70, 6.30], [-1.78, -2.05, -2.42])
                m.box([x, top(x, z) + 0.015, z], [0.10, 0.05, 0.34], "gun", bevel=0.012)
        for x0, z0, x1, z1 in ((3.2, -0.30, 6.3, -1.75), (3.2, -1.62, 6.3, -2.28)):
            m.bolts([[x0 + (x1 - x0) * t, top(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t), z0 + (z1 - z0) * t] for t in np.linspace(0, 1, 17)], [0, 1, 0], 0.016, high=0.3)
        seams(m, low, [[(0.0, 1.4), (0.4, 1.1), (0.8, 1.4), (0.8, -1.8), (0.4, -2.1), (0.0, -1.8)]], 0.05, -1)
        # A narrow band in the colour of the side along the shoulder.
        m.sheet([[[x + w, top(x + w, z) + 0.012, z] for w in (0.17, 0)] for x, z in ((1.05, -1.9), (1.05, -1.2), (1.05, -0.5), (1.05, 0.2), (1.00, 0.9), (0.84, 1.6), (0.66, 2.3))], "team", coarse=(range(7), range(2)))
    canopy(m, 4.05, 1.25, 0.56, top(0.40, 2.9) - 0.12, top(0, 2.4) + 0.27)
    m.write("31", [4.05, 0.2, -1.55], [0, 1, 0], [0, 0, 1], 0.62, depth=0.6)
    m.write("NIGHTJAR", [-4.15, 0.2, -1.55], [0, 1, 0], [0, 0, 1], 0.34, depth=0.6)
    return m


nightjar.ground = False
MODELS = {"nightjar": (nightjar, "units")}
