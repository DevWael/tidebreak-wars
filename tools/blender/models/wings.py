"""Aircraft with a smooth skin."""
import sys
from pathlib import Path

import numpy as np

import details as d
from kit import Forge
from wheels import drum  # the paint sky_glass comes with it too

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
def kestrel():
    """NATO's fighter: a slim body with a long dark canopy, two square intakes with dark gaps beside the body, a broad wing with a kink, two tails that lean out, and two engines."""
    m = Forge(1024, 47)
    m.lighter = True
    # The body: ovals with a sharp edge at the side, (z, half its width, middle, how high, how deep).
    body = [(6.0, 0.03, -0.02, 0.03, 0.03), (5.55, 0.16, -0.02, 0.13, 0.12), (4.8, 0.34, 0.0, 0.27, 0.22), (3.8, 0.50, 0.04, 0.38, 0.30), (2.6, 0.60, 0.08, 0.44, 0.36), (1.2, 0.62, 0.10, 0.52, 0.40), (-0.6, 0.62, 0.12, 0.54, 0.40), (-2.4, 0.56, 0.12, 0.44, 0.36), (-3.7, 0.34, 0.12, 0.26, 0.22), (-4.5, 0.10, 0.12, 0.07, 0.07)]
    angles = np.linspace(0, 2 * np.pi, 16, endpoint=False)
    shape = lambda z, w, y, up, low: [[w * np.sign(np.cos(t)) * abs(np.cos(t)) ** 0.85, y + (up if np.sin(t) > 0 else low) * np.sin(t), z] for t in angles]
    nose, rest = body[:3], body[2:]
    m.loft([shape(*b) for b in nose[::-1]], "shadow", ends=False, crease=65, coarse=(range(3), range(0, 16, 2)))
    m.loft([shape(*b) for b in rest[::-1]], "enamel", crease=65, coarse=([0, 1, 2, 4, 5, 6, 7], range(0, 16, 2)))
    m.tube([0, -0.02, 5.98], [0, -0.02, 6.0], 0.02, "gun", 6)
    # The wing: an edge that runs on along the body, then the kink. Seen from above it is one clear shape.
    lead = lambda x: float(np.interp(x, [0.5, 1.35, 5.15], [3.35, 1.75, -1.35]))
    trail = lambda x: float(np.interp(x, [0.5, 1.35, 5.15], [-2.75, -2.75, -2.55]))
    thick = lambda x, s: float(np.interp(x, [0.5, 1.4, 5.15], [0.15, 0.15, 0.05])) * float(np.interp(s, [0, 0.12, 0.42, 0.75, 1], [0, 0.62, 1.0, 0.62, 0.05]))
    top = lambda x, z: 0.10 + thick(x, (lead(x) - z) / (lead(x) - trail(x)))
    low = lambda x, z: 0.10 - thick(x, (lead(x) - z) / (lead(x) - trail(x))) * 0.6
    skin = Smooth(m, lead, trail, top, low)
    shares, far = [0.0, 0.04, 0.12, 0.25, 0.42, 0.60, 0.80, 1.0], [0, 0.12, 0.42, 1.0]
    for _ in m.both("wing"):
        for xs, few, paint in (([0.5, 0.9, 1.35, 2.2, 3.35], [0.5, 1.35, 3.35], "enamel"), ([3.35, 4.2, 5.15], [3.35, 5.15], "team")):
            for up, tone in ((1, paint), (0, "shadow")):
                for levels, along, across in (((0, 1), xs, shares if up else far), ((2, 3), few, far)):
                    across = across[::-1] if up else across
                    with m.only(*levels):
                        m.sheet([[skin.at(x, s, up) for s in across] for x in along], tone, crease=60, coarse=(range(len(along)), range(len(across))))
        # Flaps with dark joints, and seams between the panels.
        seams(m, top, [[(1.42, -1.98), (3.28, -1.98)], [(1.42, -1.98), (1.42, -2.72)], [(3.28, -1.98), (3.28, -2.66)], [(3.42, -2.02), (4.90, -2.10)], [(3.42, -2.02), (3.42, -2.64)]], 0.06)
        seams(m, top, [[(1.42, -1.15), (3.3, -1.35)], [(3.35, -0.1), (3.35, -1.95)]], 0.035)
        # The square intake beside the body: a light lip around a black hole, and a long box behind it that holds the engine.
        def box(z, x0, x1, y0, y1, cut=0.12):
            return [[x1, y0 + cut, z], [x1, y1 - cut, z], [x1 - cut, y1, z], [x0, y1, z], [x0, y0, z], [x1 - cut, y0, z]]
        duct = [box(2.55, 0.70, 1.30, -0.42, 0.34), box(1.4, 0.66, 1.34, -0.46, 0.44), box(-0.8, 0.40, 1.30, -0.46, 0.52, 0.18), box(-2.8, 0.16, 1.16, -0.44, 0.56, 0.22), box(-3.95, 0.14, 1.10, -0.40, 0.50, 0.26)]
        duct[0][1][2] = duct[0][2][2] = duct[0][3][2] = 2.90    # the roof reaches further forward
        m.loft(duct[::-1], "enamel", crease=30, coarse=(range(5), range(6)))
        mouth = np.array(duct[0])
        inner = mouth.mean(0) + (mouth - mouth.mean(0)) * [0.80, 0.80, 1.0] + [0, 0, 0.012]
        m.face(inner, "black")
        m.solid([[[0.60, y0, 2.45], [0.71, y0, 2.45], [0.71, y1, 2.45], [0.60, y1, 2.45]] for y0, y1 in ((-0.40, 0.32),)], "black")
        # Louvres on the back of the engine, and a lid.
        roof = [[0.36, 0.50, -0.55], [1.06, 0.50, -0.55], [0.92, 0.565, -1.55], [0.32, 0.565, -1.55]]
        with m.only(0, 2):
            d.louvres(m, roof, (0.08, 0.92), (0.15, 0.80), 6, 0.05, "gun", 0.035)
        # The nozzle: a dark ring of blades, hot inside.
        with m.only(0, 2):
            drum(m, 0.62, 0.05, [(-4.85, 0.34), (-4.42, 0.44), (-3.94, 0.47), (-3.80, 0.44)], ["steel", "gun", "gun"], 16)
            drum(m, 0.62, 0.05, [(-4.30, 0.30), (-4.85, 0.34)][::-1], "gun", 16)
            m.disc([0.62, 0.05, -4.40], [0, 0, -1], 0.33, "hot", 12)
        with m.only(3):
            drum(m, 0.62, 0.05, [(-4.82, 0.35), (-3.90, 0.47)], "gun", 14, None, "hot")
        with m.baked():
            for t in np.linspace(0, 2 * np.pi, 15)[:-1]:
                c, s = np.cos(t), np.sin(t)
                m.tube([0.62 + 0.35 * c, 0.05 + 0.35 * s, -4.84], [0.62 + 0.465 * c, 0.05 + 0.465 * s, -3.98], 0.022, "dark", 6)
        # Tails that lean out, and the flat ones beside the nozzles.
        fin(m, [(1.10, 0.44, -1.95), (1.10, 0.44, -3.98)], [(1.86, 2.12, -3.42), (1.86, 2.12, -4.42)], 0.07, "team")
        for out in (1, -1):
            at = lambda a, b: np.array([1.10 + 0.76 * b, 0.44 + 1.68 * b, (-1.95 - 2.03 * a) * (1 - b) + (-3.42 - 1.0 * a) * b]) + np.array([0.91, -0.41, 0]) * out * 0.065
            m.gap([at(0.72, 0.08), at(0.72, 0.90)], [0.91 * out, -0.41 * out, 0], 0.045)
        for side in (1, -1):
            flat = [[1.16, 0.02, -3.10], [3.02, -0.02, -4.12], [3.02, -0.02, -4.74], [1.16, 0.02, -4.52]]
            lift = np.array([0, 0.035 * side, 0])
            m.face([np.array(p) + lift for p in (flat[::1] if side > 0 else flat[::-1])], "enamel" if side > 0 else "shadow")
        with m.only(0, 1):
            m.tube([1.12, 0.02, -3.72], [1.30, 0.02, -3.76], 0.10, "gun", 8)
        # Little wings beside the canopy.
        for side in (1, -1):
            front = [[0.50, 0.16, 3.95], [1.52, 0.24, 3.05], [1.52, 0.24, 2.72], [0.54, 0.16, 3.02]]
            m.face([np.array(p) + [0, 0.025 * side, 0] for p in (front if side > 0 else front[::-1])], "enamel" if side > 0 else "shadow")
        # Missiles: one on the tip, two under the wing. Their noses stand out in front of it.
        for x, y, z, long, r in ((5.24, 0.10, -0.55, 2.1, 0.075), (2.60, -0.30, 1.55, 2.5, 0.10), (3.90, -0.24, 0.45, 2.2, 0.085)):
            with m.only(0, 2 if x == 3.90 else 3):
                drum(m, x, y, [(z - long, r * 0.8), (z - long + 0.12, r), (z - 0.62, r)], "pale", 8, None, "gun")
                drum(m, x, y, [(z - 0.62, r), (z - 0.22, r * 0.86), (z, 0.012)], "gun", 8)
            with m.only(0, 1):
                m.box([x, y + 0.14, z - long * 0.6], [0.07, 0.20, long * 0.42], "shadow")
                for t in (0.785, 2.356, 3.927, 5.498):
                    c, s = np.cos(t), np.sin(t)
                    for face in (1, -1):
                        blade = [[x + c * r, y + s * r, z - long + 0.52], [x + c * r * 3, y + s * r * 3, z - long + 0.18], [x + c * r * 3, y + s * r * 3, z - long + 0.02], [x + c * r, y + s * r, z - long + 0.02]]
                        m.face(blade[::face], "pale")
        with m.only(0, 1):
            m.disc([4.9, 0.18, -1.6], [0, 1, 0.2], 0.05, "white_lamp", 8)
    # The canopy: a long drop of dark glass, with its frame and a white bow.
    path = [(4.62, 0.05, 0.27), (4.30, 0.24, 0.44), (3.85, 0.34, 0.66), (3.30, 0.40, 0.84), (2.70, 0.41, 0.90), (2.10, 0.36, 0.82), (1.50, 0.26, 0.70), (1.05, 0.10, 0.62)]
    foot = lambda z: float(np.interp(z, [0.9, 2.6, 3.8, 4.8], [0.45, 0.36, 0.28, 0.14]))
    bow = lambda z, w, h, more=0.0: [[(w + more) * np.cos(t), foot(z) + max(0.02, h - foot(z) + more) * np.sin(t), z] for t in np.linspace(0, np.pi, 11)]
    m.sheet([bow(*p) for p in path][::-1], "sky_glass", crease=70, coarse=(range(8), range(0, 11, 2)))
    with m.only(0, 2):
        for z in (3.55,):
            w, h = (float(np.interp(z, [p[0] for p in path[::-1]], [p[n] for p in path[::-1]])) for n in (1, 2))
            m.hose(bow(z, w, h, 0.01), 0.04, "enamel", 6)
    with m.only(0, 1):
        m.hose([[p[1] + 0.02, foot(p[0]) + 0.01, p[0]] for p in path] + [[-p[1] - 0.02, foot(p[0]) + 0.01, p[0]] for p in path[::-1]], 0.04, "gun", 6)
    # The spine behind the canopy, dark, down to the engines.
    spine = [(1.55, 0.26, 0.70), (0.9, 0.28, 0.80), (-0.8, 0.24, 0.78), (-2.6, 0.17, 0.62), (-3.7, 0.08, 0.40)]
    m.loft([[[w, 0.45, z], [w * 0.62, h, z], [-w * 0.62, h, z], [-w, 0.45, z]] for z, w, h in spine[::-1]], "shadow", crease=30, coarse=(range(5), range(4)))
    m.gap([[0, 0.795, 0.2], [0.15, 0.795, 0.2]], [0, 1, 0], 0.03)
    for z in (4.75, 2.45, 0.85, -0.95):
        m.gap([[np.cos(t) * (float(np.interp(z, [b[0] for b in body[::-1]], [b[1] for b in body[::-1]])) + 0.004), float(np.interp(z, [b[0] for b in body[::-1]], [b[2] for b in body[::-1]])) + (float(np.interp(z, [b[0] for b in body[::-1]], [b[3] for b in body[::-1]])) + 0.004) * np.sin(t), z] for t in np.linspace(0.05, np.pi - 0.05, 12)], [0, 1, 0], 0.028)
    # Grey edges in front and grey flaps: so the wing keeps its outline over bright ground too.
    tones(m, top, [[(1.35, 1.95), (5.4, -1.35), (5.4, -1.66), (1.35, 1.47)], [(1.42, -1.98), (3.28, -1.98), (3.28, -2.9), (1.42, -2.9)]], 0.50)
    m.write("07", [2.45, 0.24, -0.35], [0, 1, 0], [0, 0, 1], 0.72, (0.20, 0.21, 0.23), depth=0.4)
    m.marks[-1]["whole"] = True
    return m


kestrel.ground = False
def gull():
    """NATO's scout: a white drone like a flat fish, one great eye under its nose, and four fans in thick rings that carry the colour of the side."""
    m = Forge(1024, 53)
    m.lighter = True
    # The body: flat, pointed behind, with a sharp edge all around.
    half = [(0.17, 0.90), (0.37, 0.52), (0.41, 0.02), (0.28, -0.60), (0.11, -0.95)]
    outline = [*half, *[(-x, z) for x, z in half[::-1]]]
    ring = lambda k, y, shift=0.0: [[x * k, y, z * (k * 0.35 + 0.65) + shift] for x, z in outline]
    m.sheet([ring(0.55, -0.12, 0.0), ring(0.92, -0.05), ring(1.0, 0.03)], "shadow", crease=20, closed=True, coarse=(range(3), range(11)))
    m.sheet([ring(1.0, 0.03), ring(0.98, 0.09), ring(0.74, 0.22, -0.02), ring(0.50, 0.27, -0.04)], "enamel", crease=20, closed=True, coarse=(range(4), range(11)))
    m.face(ring(0.50, 0.27, -0.04), "enamel")
    m.face(ring(0.55, -0.12)[::-1], "gun")
    # A lid in team colour over the battery, a dark cooler behind it.
    m.slab([(0.15, 0.34), (0.17, -0.22), (-0.17, -0.22), (-0.15, 0.34)], 0.26, 0.305, "team", bevel=0.012)
    d.louvres(m, [[-0.11, 0.272, -0.32], [0.11, 0.272, -0.32], [0.09, 0.272, -0.58], [-0.09, 0.272, -0.58]], count=5, deep=0.02, frame=0.02, material="gun")
    m.gap([[-0.17, 0.308, 0.06], [0.17, 0.308, 0.06]], [0, 1, 0], 0.012)
    # The eye: a dark ball in a ring at the front, large enough to be seen from above.
    with m.only(0, 2):
        drum(m, 0, 0.02, [(0.74, 0.15), (0.86, 0.17), (0.98, 0.16), (1.0, 0.13)], "gun", 14)
        drum(m, 0, 0.02, [(1.0, 0.13), (1.03, 0.08), (1.045, 0.001)], "lens", 14)
    with m.only(3):
        drum(m, 0, 0.02, [(0.74, 0.15), (1.0, 0.16), (1.04, 0.001)], "gun", 10)
    m.lathe([0, -0.10, 0.42], [(0.10, 0), (0.13, -0.05), (0.13, -0.11), (0.06, -0.16), (0.001, -0.16)][::-1], ["lens", "gun", "gun", "enamel"], 12)
    # What one sees from near: joints between the shells, air for the motors, a line of light along the edge, straps over the battery.
    skin = lambda x, z, k: [x * k, 0.03 + (0.09 - 0.03) * (1 - k) / 0.02 if k > 0.98 else np.interp(k, (0.50, 0.74, 0.98), (0.27, 0.22, 0.09)), z * (k * 0.35 + 0.65) - 0.03 * (1 - k)]
    around = lambda k, n: [skin(*p, k) for p in outline[n:] + outline[:n]]
    m.gap(around(0.90, 0), [0, 1, 0], 0.013, closed=True)
    m.gap(around(0.62, 0), [0, 1, 0], 0.011, closed=True)
    for n in (1, 3, 6, 8):
        m.gap([skin(*outline[n], 0.96), skin(*outline[n], 0.76), skin(*outline[n], 0.62)], [0, 1, 0], 0.011)
    for n in range(10):
        p, q = np.array(skin(*outline[n], 0.82)), np.array(skin(*outline[(n + 1) % 10], 0.82))
        m.bolts([p + (q - p) * t for t in (0.15, 0.5, 0.85)], [0, 1, 0], 0.011)
    with m.only(0, 1):
        m.sheet([[[x * 1.004, h, z * 1.002] for x, _, z in ring(1.0, 0)] for h in (0.034, 0.058)], "blue_glow", closed=True, crease=20)
        for side in (-1, 1):
            # An intake on each shoulder: a scoop with a dark mouth.
            m.box([side * 0.262, 0.215, 0.10], [0.13, 0.085, 0.30], "enamel", bevel=0.016, taper=(0.72, 0.72), shift=(-side * 0.012, -0.03))
            m.face([[side * 0.262 - 0.052, 0.187, 0.2535], [side * 0.262 + 0.052, 0.187, 0.2535], [side * 0.262 + 0.040, 0.244, 0.226], [side * 0.262 - 0.040, 0.244, 0.226]], "dark")
            # Two small eyes beside the great one, and a strap over the lid.
            drum(m, side * 0.235, 0.075, [(0.70, 0.050), (0.82, 0.050), (0.835, 0.040)], "gun", 9, front="lens")
        for z in (-0.12, 0.24):
            m.box([0, 0.3125, z], [0.355, 0.016, 0.034], "gun", bevel=0.004)
            m.box([0.10, 0.324, z], [0.05, 0.018, 0.050], "steel", bevel=0.005)
        # Below: a lid with fasteners, a flat aerial, and glass that looks down.
        m.box([0, -0.128, -0.16], [0.26, 0.030, 0.40], "pale", bottom=True, bevel=0.010)
        m.box([0, -0.150, -0.34], [0.09, 0.05, 0.05], "gun", bottom=True, bevel=0.008)
        m.box([0.0, -0.17, -0.60], [0.02, 0.11, 0.12], "enamel", bottom=True, taper=(1, 1.6))
        m.tube([0, 0.44, -0.79], [0, 0.66, -0.86], 0.007, "gun", 4)
        m.lathe([0.0, 0.27, -0.16 + 0.60], [(0.045, 0), (0.045, 0.025), (0.030, 0.045), (0.001, 0.05)], "gun", 10)
    m.bolts([[x, -0.144, z] for x in (-0.11, 0.11) for z in (-0.32, -0.16, 0.0)], [0, -1, 0], 0.012)
    m.write("G7", [0, 0.30, -0.05], [0, 1, 0], [0, 0, 1], 0.13)
    # The aerial and the skids.
    m.box([0, 0.36, -0.72], [0.035, 0.22, 0.20], "gun", taper=(1, 0.6), shift=(0, -0.05))
    for _ in m.both("side"):
        with m.only(0, 2):
            m.hose([[0.16, -0.10, 0.34], [0.26, -0.24, 0.36], [0.26, -0.245, -0.36], [0.16, -0.10, -0.34]], 0.018, "gun", 5)
        for z, name in ((-0.70, "back"), (0.70, "front")):
            # An arm, flat and wide, and the ring with its fan.
            a, b = np.array([0.24, 0.055, z * 0.52]), np.array([0.521, 0.075, z * 0.761])
            way = (b - a) / np.linalg.norm(b - a)
            side = np.array([-way[2], 0, way[0]]) * (1 if z > 0 else -1)
            side = side if np.cross(side, way)[1] < 0 else -side
            rows = [[p - side * w - [0, h, 0], p + side * w - [0, h, 0], p + side * w * 0.6 + [0, h, 0], p - side * w * 0.6 + [0, h, 0]] for p, w, h in ((a, 0.15, 0.05), (b, 0.10, 0.035))]
            m.loft(rows, "enamel", crease=15, coarse=(range(2), range(4)))
            x = 0.80
            for level, sides in ((0, 22), (1, 14), (2, 20), (3, 15)):
                with m.only(level), m.same(f"ring {level}"):
                    m.lathe([x, 0, z], [(0.33, -0.035), (0.348, 0.03), (0.348, 0.13), (0.325, 0.165), (0.285, 0.165)] if level < 3 else [(0.34, -0.03), (0.348, 0.14), (0.285, 0.165)], "team", sides)
                    m.lathe([x, 0, z], [(0.285, 0.165), (0.275, 0.12), (0.285, -0.035)] if level < 3 else [(0.285, 0.165), (0.285, -0.03)], "gun", sides)
            # Around each ring: a joint, bolts, slots for the air and a lip in white.
            circle = lambda r, y, n: [[x + r * np.sin(t), y, z + r * np.cos(t)] for t in np.linspace(0, 2 * np.pi, n)]
            with m.same("trim"):
                with m.baked():
                    m.hose(circle(0.349, 0.048, 33), 0.006, "gap", 5)
                    for t in np.linspace(0, 2 * np.pi, 13)[:-1]:
                        c, k = np.sin(t), np.cos(t)
                        m.bolts([[x + 0.349 * c, 0.018, z + 0.349 * k], [x + 0.349 * c, 0.112, z + 0.349 * k]], [c, 0, k], 0.011)
                        c, k = np.sin(t + 0.26), np.cos(t + 0.26)
                        m.tube([x + 0.335 * c, 0.082, z + 0.335 * k], [x + 0.352 * c, 0.082, z + 0.352 * k], 0.017, "black", 10)
            with m.only(0, 1), m.same("lip"):
                m.lathe([x, 0, z], [(0.327, 0.163), (0.318, 0.180), (0.292, 0.180), (0.284, 0.163)], "enamel", 22)
            with m.only(0, 1):
                m.hose([a + [0, 0.045, 0], (a + b) / 2 + [0, 0.062, 0], b + [0, 0.045, 0]], 0.012, "gun", 5)
            with m.only(0, 2), m.same("spider"):
                for t in (0.5, 2.6, 4.7):
                    m.tube([x, 0.035, z], [x + 0.29 * np.cos(t), 0.035, z + 0.29 * np.sin(t)], 0.013, "gun", 5, ends=False)
                m.lathe([x, 0.0, z], [(0.05, 0), (0.05, 0.075)], "gun", 10)
            with m.only(0):
                m.disc([x + 0.24, 0.17, z + 0.24], [0, 1, 0], 0.016, "white_lamp" if z > 0 else "red", 6)
    for part, x, z in ((8, 0.8, -0.7), (9, -0.8, -0.7), (10, 0.8, 0.7), (11, -0.8, 0.7)):
        m.part = part
        with m.same("fan"):
            m.place(x, 0, z)
            m.lathe([0, 0.075, 0], [(0.055, 0), (0.055, 0.04), (0.03, 0.065)], "enamel", 10, cap="enamel")
            for t in np.linspace(0, 2 * np.pi, 4)[:-1]:
                c, s = np.cos(t), np.sin(t)
                at = lambda r, w, y: [r * c - w * s, y, r * s + w * c]
                blade = [at(0.04, 0.03, 0.085), at(0.15, 0.062, 0.075), at(0.268, 0.045, 0.085), at(0.268, -0.02, 0.105), at(0.15, -0.045, 0.115), at(0.04, -0.03, 0.105)]
                m.face(blade, "pale")
                m.face(blade[::-1], "pale")
            m.place()
    m.part = 0
    return m


gull.ground = False
MODELS = {"nightjar": (nightjar, "units"), "kestrel": (kestrel, "units"), "gull": (gull, "units", 2.1)}
