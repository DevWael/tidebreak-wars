"""Buildings of NATO."""
import numpy as np

import details as d
import model_parts as parts
from kit import Forge
from wheels import window


def aircon(m, x, y, z, wide=1.5, deep=1.2, high=0.85, name="cooler"):
    """A cooler on a flat roof: a fan on top, louvres in its sides, feet and a pipe."""
    m.place(x, y, z)
    with m.only(0, 2), m.same(f"{name} {wide}"):
        m.box([0, 0.12 + high / 2, 0], [wide, high, deep], "pale", bevel=0.035)
        w, h, t = wide / 2, 0.12 + high, deep / 2
        m.lathe([0, h, 0], [(t * 0.84, 0), (t * 0.84, 0.10), (t * 0.74, 0.11), (t * 0.73, 0.03)], ["gun", "gun", "dark"], 18, cap="black")
        with m.baked():
            for a in np.linspace(0, 2 * np.pi, 8)[:-1]:
                p, q = np.array([np.cos(a), 0, np.sin(a)]), np.array([np.cos(a + 0.55), 0, np.sin(a + 0.55)])
                m.face([q * 0.08 + [0, h + 0.04, 0], q * t * 0.70 + [0, h + 0.04, 0], p * t * 0.70 + [0, h + 0.08, 0], p * 0.08 + [0, h + 0.08, 0]], "steel")
            for r in (0.25, 0.5, 0.75):
                m.hose([[r * t * np.cos(a), h + 0.11, r * t * np.sin(a)] for a in np.linspace(0, 2 * np.pi, 17)], 0.014, "gun")
        d.louvres(m, [[-w, 0.12, t], [w, 0.12, t], [w, h, t], [-w, h, t]], (0.08, 0.92), (0.15, 0.85), 6, 0.04, "pale", 0)
        d.louvres(m, [[w, 0.12, t], [w, 0.12, -t], [w, h, -t], [w, h, t]], (0.10, 0.90), (0.15, 0.85), 6, 0.04, "pale", 0)
        with m.baked():
            for a in (-0.8, 0.8):
                m.box([a * w, 0.06, 0], [0.12, 0.12, deep], "gun")
    m.place()


def bags(m, a, b, rows=3, name="bags"):
    """A wall of sandbags from a to b."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    along = (b - a) / np.linalg.norm(b - a)
    side = np.array([along[2], 0, -along[0]])
    long = np.linalg.norm(b - a)
    for row in range(rows):
        count = int(long / 0.55) - row % 2
        with m.only(0, 1):
            for n in range(count):
                p = a + along * (0.275 + 0.55 * n + 0.275 * (row % 2)) + [0, 0.11 + 0.20 * row, 0]
                with m.same(name):
                    rings = [[p + along * z + side * r * 0.19 * np.cos(t) + np.array([0, 1, 0]) * r * 0.115 * np.sin(t) for t in np.linspace(0, 2 * np.pi, 8, endpoint=False)] for z, r in ((-0.27, 0.55), (-0.20, 0.98), (0.0, 1.08), (0.20, 0.98), (0.27, 0.55))]
                    m.loft(rings, "sack", crease=60)
    with m.only(2, 3):
        h = 0.2 * rows
        p, q, s = a, b, side * 0.18
        m.solid([[p + s, q + s, q + s + [0, h, 0], p + s + [0, h, 0]][::-1], [q - s, p - s, p - s + [0, h, 0], q - s + [0, h, 0]][::-1], [p - s + [0, h, 0], p + s + [0, h, 0], q + s + [0, h, 0], q - s + [0, h, 0]]], "sack")


def barracks():
    """NATO's barracks: a white house of cast concrete with a blue dome over the hall, a wide gate, and everything on its roof that a garrison needs."""
    m = Forge(1024, 81)
    # The base, with worn steps and a drain.
    plan = lambda x, z, c: [(x, z - c), (x, -z + c), (x - c, -z), (-x + c, -z), (-x, -z + c), (-x, z - c), (-x + c, z), (x - c, z)]
    # The base is a frame: what lies under the house needs no picture.
    out, top = plan(7.95, 5.95, 1.0), plan(7.86, 5.86, 0.98)
    inner = [(6.9, 3.5), (6.9, -4.9), (6.9, -4.9), (-6.9, -4.9), (-6.9, -4.9), (-6.9, 3.5), (-6.9, 3.5), (6.9, 3.5)]
    walls, plates = [], []
    for k in range(8):
        a, b = k, (k + 1) % 8
        walls.append([[out[a][0], 0, out[a][1]], [out[b][0], 0, out[b][1]], [top[b][0], 0.42, top[b][1]], [top[a][0], 0.42, top[a][1]]])
        plates.append([[top[a][0], 0.42, top[a][1]], [top[b][0], 0.42, top[b][1]], [inner[b][0], 0.42, inner[b][1]]] + ([[inner[a][0], 0.42, inner[a][1]]] if inner[a] != inner[b] else []))
    m.solid(walls + plates, "concrete", 0.05)
    m.box([2.4, 0.21, 5.95], [3.6, 0.30, 0.6], "concrete", bevel=0.04)
    # The body: walls in slabs, a plinth, and a parapet around the roof.
    x0, x1, z0, z1, y0, y1 = -7.0, 7.0, -5.0, 3.62, 0.42, 4.62
    m.solid([[[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], [[x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0]], [[x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1]], [[x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0]]], "enamel", 0.05)
    m.face([[x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0]], "roofing")
    front, back = [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], [[x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0]]
    right, left = [[x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1]], [[x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0]]
    with m.only(0, 2):
        for c, s in (([0, 0.62, z1 + 0.07], [14.3, 0.42, 0.16]), ([0, 0.62, z0 - 0.07], [14.3, 0.42, 0.16]), ([x1 + 0.07, 0.62, -0.69], [0.16, 0.42, 8.6]), ([x0 - 0.07, 0.62, -0.69], [0.16, 0.42, 8.6])):
            m.box(c, s, "shadow", bevel=0.03)
    # A band in the colour of the side, and the parapet above it.
    for c, s in (([0, 4.44, z1 + 0.09], [14.5, 0.46, 0.26]), ([0, 4.44, z0 - 0.09], [14.5, 0.46, 0.26]), ([x1 + 0.09, 4.44, -0.69], [0.26, 0.46, 8.62]), ([x0 - 0.09, 4.44, -0.69], [0.26, 0.46, 8.62])):
        m.box(c, s, "team", bottom=True, bevel=0.04)
    for c, s in (([0, 4.92, z1 - 0.02], [14.35, 0.62, 0.34]), ([0, 4.92, z0 + 0.02], [14.35, 0.62, 0.34]), ([x1 - 0.02, 4.92, -0.69], [0.34, 0.62, 8.3]), ([x0 + 0.02, 4.92, -0.69], [0.34, 0.62, 8.3])):
        m.box(c, s, "enamel", bevel=0.05)
    with m.only(0, 1):
        for x in np.arange(-6, 6.1, 2.4):
            for z in (z1 - 0.02, z0 + 0.02):
                with m.same("cap"):
                    m.box([x, 5.25, z], [2.36, 0.07, 0.44], "pale", bevel=0.02)
        for z in (-3.6, -1.7, 0.2, 2.1):
            for x in (x1 - 0.02, x0 + 0.02):
                with m.same("cap side"):
                    m.box([x, 5.25, z], [0.44, 0.07, 1.86], "pale", bevel=0.02)
    # Buttresses at the corners and between the slabs.
    for x in (-6.75, -3.75, 0.55, 4.35, 6.75):
        m.box([x, 2.32, z1 + 0.20], [0.46, 3.8, 0.42], "enamel", taper=(0.92, 0.55), shift=(0, -0.10), bevel=0.05)
        m.row([x, 1.0, z1 + 0.40], [x, 3.9, z1 + 0.25], [0, 0.05, 1], 0.7, 0.05)
    for x in (-6.75, -2.3, 2.3, 6.75):
        m.box([x, 2.32, z0 - 0.20], [0.46, 3.8, 0.42], "enamel", taper=(0.92, 0.55), shift=(0, 0.10), bevel=0.05)
    for z in (3.1, 0.35, -2.1, -4.6):
        for s in (-1, 1):
            m.box([s * 7.20, 2.32, z], [0.42, 3.8, 0.46], "enamel", taper=(0.55, 0.92), shift=(-s * 0.10, 0), bevel=0.05)
    # Joints of the slabs with their holes, and rain pipes.
    for wall, spots in ((front, (0.12, 0.39, 0.66)), (back, (0.18, 0.5, 0.82)), (right, (0.45, 0.74)), (left, (0.3, 0.6))):
        normal = np.cross(np.subtract(wall[1], wall[0]), np.subtract(wall[3], wall[0]))
        m.gap([d.on(wall, 0.01, 0.52, 0.0), d.on(wall, 0.99, 0.52, 0.0)], normal, 0.05, "seam")
        for a in spots:
            m.gap([d.on(wall, a, 0.12, 0.0), d.on(wall, a, 0.86, 0.0)], normal, 0.05, "seam")
    with m.only(0, 1):
        for x, z in ((-3.35, z1 + 0.10), (3.0, z0 - 0.10), (-3.0, z0 - 0.10)):
            m.tube([x, 0.5, z], [x, 4.3, z], 0.075, "gun", 8, ends=False)
    # Windows with frames, hoods and light behind them.
    def bay(wall, a, b=(0.42, 0.76)):
        with m.only(0, 2):
            p = [d.on(wall, u, v, 0.03) for u, v in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
            m.face(p, "panes")
            normal = np.cross(np.subtract(p[1], p[0]), np.subtract(p[3], p[0]))
            normal = normal / np.linalg.norm(normal)
            with m.only(0, 1):
                for k in range(4):
                    m.tube(p[k] + normal * 0.03, p[(k + 1) % 4] + normal * 0.03, 0.075, "gun", 4, False, ends=True)
                for t in (1 / 3, 2 / 3):
                    m.tube(p[0] * (1 - t) + p[1] * t + normal * 0.03, p[3] * (1 - t) + p[2] * t + normal * 0.03, 0.04, "gun", 4, False, ends=False)
            across = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]) * 0.18
            u, v = p[3] - across + [0, 0.10, 0], p[2] + across + [0, 0.10, 0]
            m.solid([[u + normal * 0.42 - [0, 0.12, 0], v + normal * 0.42 - [0, 0.12, 0], v + [0, 0.04, 0], u + [0, 0.04, 0]], [u + normal * 0.42 - [0, 0.20, 0], v + normal * 0.42 - [0, 0.20, 0], v + normal * 0.42 - [0, 0.12, 0], u + normal * 0.42 - [0, 0.12, 0]]], "team")
            with m.only(0, 1):
                m.box(np.mean(p[:2], 0) + normal * 0.08 - [0, 0.12, 0], np.abs(p[1] - p[0]) + np.abs(normal) * 0.26 + [0.2, 0.09, 0.2] * (1 - np.abs(normal)), "concrete", bevel=0.02)
    for a in ((0.055, 0.150), (0.262, 0.352), (0.365, 0.455)):
        bay(front, a)
    for wall in (right, left):
        for a in ((0.10, 0.30), (0.42, 0.62), (0.72, 0.90)):
            bay(wall, a)
    for a in ((0.06, 0.16), (0.24, 0.32), (0.36, 0.44)):
        d.louvres(m, back, a, (0.45, 0.72), 7, 0.10, "pale", 0.08)
    bay(back, (0.70, 0.78)), bay(back, (0.84, 0.93))
    # The gate: a deep frame, a shutter that goes up, hazard marks, and a roof over it.
    for x in (0.86, 4.0):
        m.box([x, 1.98, z1 + 0.28], [0.34, 3.10, 0.62], "concrete", bevel=0.045)
        m.face([[x - 0.17, 0.46, z1 + 0.596], [x + 0.17, 0.46, z1 + 0.596], [x + 0.17, 1.7, z1 + 0.596], [x - 0.17, 1.7, z1 + 0.596]], "hazard")
    m.box([2.43, 3.36, z1 + 0.28], [3.48, 0.36, 0.62], "concrete", bevel=0.045)
    m.face([[1.03, 0.44, z1 + 0.02], [3.83, 0.44, z1 + 0.02], [3.83, 3.2, z1 + 0.02], [1.03, 3.2, z1 + 0.02]], "black")
    m.part = 1
    gate = [[1.04, 0.46, z1 + 0.10], [3.82, 0.46, z1 + 0.10], [3.82, 3.19, z1 + 0.10], [1.04, 3.19, z1 + 0.10]]
    m.face(gate, "shadow")
    with m.baked():
        for y in np.arange(0.52, 3.15, 0.19):
            m.tube([1.05, y + 0.08, z1 + 0.09], [3.81, y + 0.08, z1 + 0.09], 0.085, "pale", 10)
    m.write("1", [2.43, 1.95, z1 + 0.15], [0, 0, 1], [0, 1, 0], 1.3, depth=0.3)
    m.part = 0
    with m.only(0, 3):
        m.solid([[[0.55, 3.62, z1 + 2.05], [4.35, 3.62, z1 + 2.05], [4.35, 3.95, z1 + 0.1], [0.55, 3.95, z1 + 0.1]], [[0.55, 3.46, z1 + 2.05], [4.35, 3.46, z1 + 2.05], [4.35, 3.62, z1 + 2.05], [0.55, 3.62, z1 + 2.05]],
                 [[4.35, 3.46, z1 + 2.05], [4.35, 3.79, z1 + 0.1], [4.35, 3.95, z1 + 0.1], [4.35, 3.62, z1 + 2.05]], [[0.55, 3.79, z1 + 0.1], [0.55, 3.46, z1 + 2.05], [0.55, 3.62, z1 + 2.05], [0.55, 3.95, z1 + 0.1]]], "team", 0.03)
    with m.baked():
        for x in np.arange(0.7, 4.3, 0.24):
            m.tube([x, 3.965, z1 + 0.12], [x, 3.635, z1 + 2.04], 0.045, "team", 8)
    for x in (0.80, 4.10):
        with m.only(0, 2), m.same("post"):
            m.tube([x, 0.42, z1 + 1.85], [x, 3.50, z1 + 1.85], 0.09, "gun", 8, ends=False)
            with m.only(0, 1):
                m.tube([x, 2.7, z1 + 1.85], [x, 3.60, z1 + 1.0], 0.05, "gun", 6, ends=False)
                m.box([x, 0.46, z1 + 1.85], [0.34, 0.08, 0.34], "gun", bevel=0.015)
    # The dome over the hall: panels between ribs, on a drum with windows.
    dx, dz = -3.7, -0.35
    m.lathe([dx, y1, dz], [(2.55, 0), (2.55, 0.62), (2.42, 0.72)], ["enamel", "pale"], 28)
    bow = [(2.38 * np.cos(t), 0.66 + 2.25 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.10, 8)]
    m.lathe([dx, y1, dz], bow, "team", 28, cap="team")
    for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
        c, s = np.cos(t), np.sin(t)
        with m.only(0, 1), m.same("rib"):
            m.hose([[dx + r * c * 1.005, y1 + y, dz + r * s * 1.005] for r, y in bow], 0.075, "enamel", 5)
        u = t + np.pi / 8
        n = np.array([np.cos(u), 0, np.sin(u)])
        with m.baked():
            m.box([dx + 2.52 * n[0], y1 + 0.34, dz + 2.52 * n[2]], [0.12 + 0.62 * abs(n[2]), 0.32, 0.12 + 0.62 * abs(n[0])], "pane")
            for r, y in (bow[2], bow[4]):
                m.hose([[dx + r * 1.004 * np.cos(v), y1 + y, dz + r * 1.004 * np.sin(v)] for v in np.linspace(t, t + np.pi / 4, 7)], 0.018, "seam")
    with m.only(0, 2):
        m.lathe([dx, y1 + 2.86, dz], [(0.46, 0), (0.46, 0.14), (0.26, 0.20), (0.24, 0.42), (0.34, 0.46), (0.10, 0.62)], ["enamel", "enamel", "pane", "enamel"], 14, cap="enamel")
    # The roof: coolers, light wells, pipes, a hatch, a dish, a tank and an aerial.
    aircon(m, 2.1, y1, -3.4), aircon(m, 4.2, y1, -3.4), aircon(m, 0.4, y1, -3.7, 1.0, 0.9, 0.7)
    for x, z in ((1.2, -0.9), (3.0, -0.9)):
        with m.only(0, 2), m.same("light well"):
            m.box([x, y1 + 0.16, z], [1.35, 0.32, 1.7], "pale", bevel=0.03)
            m.face([[x - 0.56, y1 + 0.335, z + 0.74], [x + 0.56, y1 + 0.335, z + 0.74], [x + 0.56, y1 + 0.335, z - 0.74], [x - 0.56, y1 + 0.335, z - 0.74]], "pane")
            with m.baked():
                for k in (-0.28, 0, 0.28):
                    m.tube([x - 0.58, y1 + 0.35, z + k * 1.6], [x + 0.58, y1 + 0.35, z + k * 1.6], 0.025, "enamel")
                m.tube([x, y1 + 0.35, z - 0.76], [x, y1 + 0.35, z + 0.76], 0.03, "enamel")
    with m.only(0, 2):
        m.box([1.9, y1 + 0.17, 1.55], [1.1, 0.34, 1.1], "enamel", bevel=0.03)
        m.box([1.9, y1 + 0.38, 1.55], [1.2, 0.09, 1.2], "team", bevel=0.025)
    for x in (4.3, 5.0, 5.7):
        with m.only(0, 2), m.same("vent"):
            m.lathe([x, y1, 0.3], [(0.15, 0), (0.15, 0.55), (0.30, 0.58), (0.30, 0.72), (0.05, 0.90)], ["steel", "gun", "gun", "gun"], 10)
    with m.only(0, 1):
        m.hose([[5.1, y1 + 0.14, -3.4], [6.3, y1 + 0.14, -3.4], [6.5, y1 + 0.14, -3.2], [6.5, y1 + 0.14, 1.4], [6.3, y1 + 0.14, 1.6], [2.5, y1 + 0.14, 1.6]], 0.09, "steel", 7)
        m.hose([[-0.9, y1 + 0.10, -0.9], [0.5, y1 + 0.10, -0.9]], 0.07, "steel", 6)
    with m.only(0, 2):
        m.lathe([5.2, y1, 2.45], [(0.34, 0), (0.30, 0.12), (0.12, 0.16), (0.11, 0.95)], "gun", 10, cap="gun")
        m.place(5.2, y1 + 1.15, 2.45, 0.7, 0.75)
        bowl = [[[r * np.cos(t), r * r * 0.32 + e, r * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 20, endpoint=False)] for r, e in ((1.0, 0), (0.7, 0), (0.35, 0), (0.02, 0))]
        m.sheet(bowl, "enamel", True, 60)
        m.sheet([[[p[0], p[1] - 0.05, p[2]] for p in ring] for ring in bowl[::-1]], "pale", True, 60)
        with m.only(0, 1):
            for t in (0.3, 2.4, 4.5):
                m.tube([0.8 * np.cos(t), 0.22, 0.8 * np.sin(t)], [0, 0.80, 0], 0.022, "gun", 4, ends=False)
            m.lathe([0, 0.76, 0], [(0.08, 0), (0.08, 0.16)], "gun", 8, cap="gun")
        m.place()
        m.lathe([-6.1, y1 + 0.35, 2.55], [(0.62, 0), (0.62, 1.15), (0.10, 1.48)], ["enamel", "team"], 16)
    with m.only(0, 1):
        for a in np.linspace(0, 2 * np.pi, 5)[:-1] + 0.78:
            m.tube([-6.1 + 0.5 * np.cos(a), y1, 2.55 + 0.5 * np.sin(a)], [-6.1 + 0.5 * np.cos(a), y1 + 0.4, 2.55 + 0.5 * np.sin(a)], 0.05, "gun", 5, ends=False)
    with m.baked():
        for y in (0.55, 0.95, 1.35):
            m.lathe([-6.1, y1 + y, 2.55], [(0.62, 0), (0.655, 0.02), (0.655, 0.06), (0.62, 0.08)], "gun", 24)
    with m.only(0, 2):
        for x, z in ((-0.55, -4.1), (-0.25, -4.1), (-0.4, -3.85)):
            m.tube([x, y1, z], [-0.4 + (x + 0.4) * 0.3, 7.4, -4.02 + (z + 4.02) * 0.3], 0.035, "gun", 4, ends=False)
    with m.only(0, 1):
        for y in np.arange(5.0, 7.4, 0.35):
            m.hose([[-0.58 + (y - 4.6) * 0.04, y, -4.12], [-0.22 - (y - 4.6) * 0.04, y + 0.17, -4.12], [-0.4, y + 0.1, -3.85]], 0.016, "gun", 3)
        m.lathe([-0.4, 7.4, -4.02], [(0.10, 0), (0.10, 0.2)], "red", 6, cap="red")
    for x in (-5.55, -2.7, -1.3, 0.2, 4.7):
        with m.only(0, 2), m.same("wall lamp"):
            m.tube([x, 3.98, z1], [x, 3.98, z1 + 0.30], 0.035, "gun", 6, ends=False)
            m.lathe([x, 3.80, z1 + 0.30], [(0.07, 0), (0.12, 0.06), (0.12, 0.16), (0.17, 0.18), (0.05, 0.26)], ["white_lamp", "white_lamp", "gun", "gun"], 10)
    for x in (-6.75, 6.75):
        with m.only(0, 2), m.same("flood light"):
            m.tube([x, 5.2, 3.45], [x, 5.65, 3.45], 0.04, "gun", 6)
            m.tube([x, 5.78, 3.28], [x, 5.74, 3.62], 0.25, "gun", 14, bevel=0.03)
            m.disc([x, 5.739, 3.63], [0, -0.1, 1], 0.21, "white_lamp", 14)
    # In front: sandbags, boxes, lamps, a board, and a flag.
    bags(m, [-3.4, 0.42, 5.1], [0.15, 0.42, 5.1], 4)
    d.crate(m, -4.6, 0.42, 4.85, (1.0, 0.7, 0.8), "green", "ammo", 0.12)
    d.crate(m, -5.5, 0.42, 4.75, (0.8, 0.6, 0.7), "green", "ammo 2", -0.2)
    d.crate(m, -4.95, 1.12, 4.85, (0.8, 0.5, 0.6), "green", "ammo 3", 0.35)
    d.crate(m, 5.4, 0.42, 4.5, (0.9, 0.9, 0.8), "pale", "power")
    with m.only(0, 1):
        m.box([-1.5, 1.95, z1 + 0.10], [1.0, 0.7, 0.08], "wood", bevel=0.015)
    with m.baked():
        for k, (x, y) in enumerate(((-1.75, 2.05), (-1.45, 1.95), (-1.2, 2.08), (-1.5, 1.75))):
            m.box([x, y, z1 + 0.15], [0.2, 0.26, 0.01], "plain")
    for x in (-7.2, 7.2):
        with m.only(0, 2), m.same("lamp post"):
            m.lathe([x, 0.42, 5.1], [(0.20, 0), (0.13, 0.10), (0.11, 0.75), (0.17, 0.80)], "gun", 10)
            m.lathe([x, 1.22, 5.1], [(0.15, 0), (0.15, 0.24), (0.02, 0.32)], ["white_lamp", "gun"], 10)
    with m.only(0, 2):
        m.tube([6.3, 0.42, 4.9], [6.3, 7.4, 4.9], 0.06, "steel", 6)
        m.sheet([[[6.36 + 0.36 * n, y + 0.05 * np.sin(n * 1.3), 4.9 + 0.13 * np.sin(n * 1.7)] for n in range(5)] for y in (6.2, 7.2)], "team", crease=80, coarse=(range(2), range(5)))
        m.sheet([[[6.36 + 0.36 * n, y + 0.05 * np.sin(n * 1.3), 4.895 + 0.13 * np.sin(n * 1.7)] for n in range(4, -1, -1)] for y in (6.2, 7.2)], "team", crease=80, coarse=(range(2), range(5)))
    return m


MODELS = {"concord-barracks": (barracks, "buildings")}
