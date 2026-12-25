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


def seams(m, height, lines, wide=0.026, up=1):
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
            m.gap([a, b], slope, wide, "seam")


def doors(m, height, outline, up=1):
    """A lid in the skin, with fasteners inside of its joint."""
    outline = np.asarray(outline, float)
    seams(m, height, [np.concatenate([outline, outline[:1]])], 0.028, up)
    middle = outline.mean(0)
    for a, b in zip(outline, np.roll(outline, -1, 0)):
        for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / 0.22))):
            x, z = a + (b - a) * t
            x, z = np.array([x, z]) + (middle - [x, z]) / np.linalg.norm(middle - [x, z]) * 0.08
            m.bolts([[x, height(x, z), z]], [0, up, 0], 0.017, high=0.35)


def tones(m, height, shapes, tone, up=1, reach=9.0, strong=0.9):
    """Panels in another tone of paint, on both sides, seen from above: lists of corners (x, z)."""
    from PIL import Image, ImageDraw
    size = 2048
    picture = Image.new("L", (size, size))
    for points in shapes:
        for side in (-1, 1):
            ImageDraw.Draw(picture).polygon([((side * x / reach + 1) / 2 * size, (1 - z * up / reach) / 2 * size) for x, z in points], fill=255)
    m.write(np.asarray(picture, float) / 255, [0, 0, 0], [0, up, 0], [0, 0, up], 2 * reach, (tone, tone * 1.01, tone * 1.02), strong, 1.8)
    m.marks[-1]["whole"] = True


def nightjar():
    """NATO's bomber: a cranked arrow, all in one smooth skin. The engines swell out of the wing, their slots are on top, and two tails lean in over them. 17 m across."""
    m = Forge(1024, 31)
    tip = 8.55
    front = lambda x: float(np.interp(x, [0, 0.5, 3.1, tip], [5.35, 4.45, 0.35, -2.55]))
    back = lambda x: float(np.interp(x, [0, 1.5, 3.1, tip], [-3.05, -3.95, -2.35, -3.35]))
    ease = lambda t: (lambda c: c * c * (3 - 2 * c))(min(1.0, max(0.0, t)))

    def swell(x, z, middle, wide, begin, full, fade, end, high):
        """A smooth hump along z."""
        return high * ease(1 - abs(x - middle) / wide) * ease((begin - z) / (begin - full)) * ease((z - end) / (fade - end))

    def wing(x, z, most):
        f, b = front(x), back(x)
        s = min(1.0, max(0.0, (f - z) / (f - b)))
        return most * float(np.interp(x, [0, 3.1, tip], [1, 0.46, 0.13])) * (np.sin(min(1, s / 0.36) * np.pi / 2) if s < 0.36 else 1 - ease((s - 0.36) / 0.64) * 0.98)
    top = lambda x, z: wing(x, z, 0.46) + swell(x, z, 0, 1.25, 5.0, 2.2, -0.6, -3.3, 0.66) + swell(x, z, 1.74, 0.86, 2.3, 0.7, -1.2, -3.2, 0.46)
    low = lambda x, z: -wing(x, z, 0.36) - swell(x, z, 0, 2.3, 4.2, 1.5, -1.0, -3.2, 0.20)
    skin = Smooth(m, front, back, top, low)

    def spread(xs, shares, material, up=1, far=None):
        with m.only(0, 1):
            across = shares[::-1] if up else shares
            m.sheet([[skin.at(x, s, up) for s in across] for x in xs], material, crease=60)
        with m.only(2, 3):
            fx, fs = far
            across = fs[::-1] if up else fs
            m.sheet([[skin.at(x, s, up) for s in across] for x in fx], material, crease=60, coarse=(range(len(fx)), range(len(fs))))
    inside, chord = [0, 0.15, 0.3, 0.5, 0.7, 0.9, 1.1, 1.3, 1.5, 1.7, 1.9, 2.1, 2.3, 2.5, 2.7, 2.9, 3.1], [0.0, 0.025, 0.06, 0.11, 0.17, 0.24, 0.31, 0.38, 0.45, 0.52, 0.59, 0.66, 0.73, 0.80, 0.86, 0.92, 0.96, 1.0]
    for _ in m.both("wing"):
        with m.whole():
            spread(inside, chord, "enamel", far=([0, 0.5, 0.95, 1.4, 1.74, 2.1, 2.6, 3.1], [0, 0.06, 0.2, 0.36, 0.55, 0.72, 0.88, 1]))
        spread([3.1, 3.9, 4.75, 5.6, 6.4], chord[::2] + [1.0], "enamel", far=([3.1, 4.75, 6.4], [0, 0.12, 0.40, 0.75, 1]))
        spread([6.4, 7.1, 7.8], chord[::2] + [1.0], "team", far=([6.4, 7.8], [0, 0.12, 0.40, 0.75, 1]))
        spread([7.8, 8.2, tip], chord[::2] + [1.0], "enamel", far=([7.8, tip], [0, 0.12, 0.40, 0.75, 1]))
        spread([0, 0.5, 1.0, 1.5, 2.3, 3.1, 5.0, tip], [0, 0.08, 0.2, 0.36, 0.6, 0.8, 1], "shadow", 0, ([0, 0.5, 1.5, 3.1, tip], [0, 0.2, 0.6, 1]))
        # The mouth of the engine: a lip with a dark hole that looks forward.
        lip = lambda z, w, h, y: [[1.74 + w * np.cos(t), y + h * (np.sin(t) if np.sin(t) > 0 else np.sin(t) * 0.35), z] for t in np.linspace(0, 2 * np.pi, 14, endpoint=False)]
        y = top(1.74, 1.05)
        m.loft([lip(0.10, 0.62, 0.10, y - 0.04), lip(0.75, 0.62, 0.20, y - 0.02), lip(1.42, 0.56, 0.25, y - 0.10)], "enamel", ends=False, crease=60, coarse=(range(3), range(0, 15, 2)))
        m.sheet([lip(1.42, 0.56, 0.25, y - 0.10), lip(1.47, 0.52, 0.215, y - 0.10), lip(1.36, 0.49, 0.19, y - 0.10)], "gun", True, 60, coarse=(range(3), range(0, 15, 2)))
        m.face(lip(1.34, 0.50, 0.20, y - 0.10), "black", coarse=list(range(0, 14, 2)))
        # The slot where it blows out, and bare metal behind it.
        over = lambda x, z, h: [x, top(x, z) + h, z]
        m.sheet([[over(x, z, 0.035) for x in (1.30, 1.41, 1.52, 1.63, 1.74, 1.85, 1.96, 2.07, 2.18)] for z in (-2.10, -1.98, -1.86)][::1], "hot", crease=60, coarse=(range(0, 3, 2), range(0, 9, 2)))
        m.sheet([[over(x, z, 0.03) for x in (1.22, 1.35, 1.48, 1.61, 1.74, 1.87, 2.0, 2.13, 2.26)] for z in (-3.12, -2.95, -2.78, -2.6, -2.42, -2.25, -2.10)], "scorched", crease=60, coarse=(range(0, 7, 2), range(0, 9, 2)))
        with m.only(0, 2):
            hood = [(1.26, -1.86), (1.50, -2.02), (1.74, -1.88), (1.98, -2.02), (2.22, -1.86)]
            m.sheet([[over(x, z, 0.10) for x, z in hood], [over(x, -1.55, 0.02) for x, _ in hood]], "gun", crease=60, coarse=(range(2), range(5)))
        # The tails.
        foot = [(2.78, top(2.78, -1.0) - 0.08, -0.65), (2.78, top(2.78, -2.2) - 0.08, -2.62)]
        head = [(1.92, 1.72, -2.30), (1.92, 1.72, -3.12)]
        fin(m, foot, head, 0.10, "team")
        at = lambda a, b, out: np.array(foot[0]) * (1 - a) * (1 - b) + np.array(foot[1]) * a * (1 - b) + np.array(head[0]) * (1 - a) * b + np.array(head[1]) * a * b + out * np.array([0.90, 0.43, 0]) * 0.055
        for out in (1, -1):
            m.gap([at(0.70, 0.10, out), at(0.70, 0.92, out)], [out * 0.9, out * 0.43, 0], 0.035)
            m.gap([at(0.70, 0.10, out), at(0.98, 0.10, out)], [out * 0.9, out * 0.43, 0], 0.03)
        # Doors over the bombs, lids for the ground crew, joints and flaps.
        seams(m, top, [[(0.0, 0.95), (0.28, 0.72), (0.56, 0.95), (0.84, 0.72), (0.84, -1.7), (0.56, -1.95), (0.28, -1.7), (0.0, -1.95)]], 0.045)
        doors(m, top, [(0.98, 2.75), (1.42, 2.15), (1.42, 1.75), (0.98, 2.05)][::-1])
        doors(m, top, [(2.62, 0.35), (3.0, -0.05), (3.0, -0.60), (2.62, -0.40)][::-1])
        doors(m, top, [(3.65, -0.72), (4.45, -1.10), (4.45, -1.65), (3.65, -1.45)][::-1])
        seams(m, top, [[(0.55, 3.9), (0.55, 1.6), (0.98, 1.2)], [(3.1, 0.1), (3.1, -2.2)], [(4.75, -0.85), (4.75, -2.5)], [(5.65, -1.35), (5.65, -2.6)], [(0, 4.35), (0.32, 4.15), (0.55, 4.0)],
                       [(3.1, -1.05), (4.75, -1.75), (6.35, -2.20)]], 0.028)
        seams(m, top, [[(3.22, -1.82), (4.70, -2.10), (6.30, -2.47)], [(3.22, -1.82), (3.22, -2.30)], [(6.30, -2.47), (6.30, -2.88)], [(2.36, -2.0), (3.0, -1.8), (3.0, -2.35)]], 0.045)
        for x0, z0, x1, z1 in ((3.2, -0.10, 6.3, -1.62), (3.2, -1.68, 6.3, -2.33)):
            m.bolts([[x0 + (x1 - x0) * t, top(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t), z0 + (z1 - z0) * t] for t in np.linspace(0, 1, 21)], [0, 1, 0], 0.017, "seam", 0.3)
        with m.only(0, 1):
            m.disc([tip - 0.12, 0.09, -2.85], [0.4, 0.9, 0], 0.06, "white_lamp", 8)
    # The canopy: a long drop of dark glass in a frame.
    path = [(4.02, 0.05, 0.02), (3.75, 0.24, 0.12), (3.35, 0.38, 0.25), (2.85, 0.47, 0.36), (2.30, 0.48, 0.38), (1.75, 0.41, 0.28), (1.25, 0.24, 0.10), (0.95, 0.06, 0.0)]
    bow = lambda z, w, h, grow=1.0: [[w * grow * np.cos(t), top(w * abs(np.cos(t)), z) - 0.05 + (h * grow + 0.05) * np.sin(t), z] for t in np.linspace(0, np.pi, 11)]
    m.sheet([bow(*p) for p in path][::-1], "glass", crease=70, coarse=(range(0, 8), range(0, 11, 2)))
    with m.only(0, 1):
        for z in (3.05, 1.98):
            w, h = np.interp(z, [p[0] for p in path[::-1]], [p[1] for p in path[::-1]]), np.interp(z, [p[0] for p in path[::-1]], [p[2] for p in path[::-1]])
            m.hose(bow(z, w, h, 1.01), 0.03, "gun", 5)
    for _ in m.both("frame"):
        with m.only(0, 1):
            m.hose([[p[1] + 0.015, top(p[1], p[0]) + 0.005, p[0]] for p in path], 0.05, "gun", 6)
    # Tones of paint: a grey nose and edges, darker walks, and lids that have been painted again.
    edge = lambda share: [(x, front(x) - share * (front(x) - back(x))) for x in (0.0, 0.5, 1.6, 3.1, 4.8, 6.4)]
    rim = [(x, front(x) + 0.1) for x in (0.0, 0.5, 1.6, 3.1, 4.8, 6.4)]
    tones(m, top, [rim + edge(0.055)[::-1], [(0, 5.6), (0.6, 4.6), (0.55, 4.0), (0.32, 4.15), (0, 4.35)]], 0.36)
    tones(m, top, [[(3.22, -1.82), (4.70, -2.10), (6.30, -2.47), (6.30, -3.2), (3.22, -3.0)], [(2.62, 0.35), (3.0, -0.05), (3.0, -0.60), (2.62, -0.40)], [(0, 0.95), (0.28, 0.72), (0.56, 0.95), (0.84, 0.72), (0.84, -1.7), (0.56, -1.95), (0.28, -1.7), (0, -1.95)],
                   [(3.1, 0.1), (4.75, -0.75), (4.75, -1.75), (3.1, -1.05)]], 0.60)
    tones(m, top, [[(0, -2.1), (0.8, -2.1), (1.1, -3.4), (1.5, -4.0), (0, -3.2)]], 0.48)
    m.write("31", [4.05, 0.2, -1.95], [0, 1, 0], [0, 0, 1], 0.5, (0.22, 0.23, 0.25), depth=0.6)
    m.write("NATO", [-4.05, 0.2, -1.95], [0, 1, 0], [0, 0, 1], 0.42, (0.22, 0.23, 0.25), depth=0.6)
    return m


nightjar.ground = False
MODELS = {"nightjar": (nightjar, "units")}
