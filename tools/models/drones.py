"""The machines of the drone war: attack drone and quiet jammer of NATO, one-way drones of the Soviet Union."""
import numpy as np

from make_models import unit
from shapes import Fine
import parts


def turned(m, base, profile, material, sides, name, last=3):
    """A lathe() with twice as many sides in the nearest level. From level 2 on it has half as many by itself."""
    for first, end, count in ((0, 0, sides * 2), (1, last, sides)):
        with m.only(first, end), m.same(name):
            m.lathe(base, profile, material, count)


def foil(m, stations, material, end=True):
    """A wing, an arm or a fin with sharp edges. stations, from the root to the tip: front point, back point, half the thickness."""
    first, last = stations[0], stations[-1]
    out = np.cross(np.subtract(last[0], first[0]) + np.subtract(last[1], first[1]), np.subtract(first[1], first[0]))
    rows = []
    for front, back, thick in stations:
        front, back = np.asarray(front, float), np.asarray(back, float)
        rows.append([front + (back - front) * s + unit(out) * thick * h for s, h in ((1, 0), (0.62, 1), (0.25, 1), (0, 0), (0.25, -1), (0.62, -1))])
    with m.only(0, 2):
        m.sheet(rows, material, True, 20, coarse=(range(len(rows)), range(7)))
        if end:
            m.face(rows[-1], material)
    with m.only(3):
        m.sheet([row[:4:3] for row in rows], material)
        m.sheet([row[3::-3] for row in rows], material)


def propeller(m, middle, axis, radius, blades, wide, name, way=1, material="blade", root=0.12):
    """Twisted blades around an axis. way: 1 or -1, for those that turn against each other."""
    axis = unit(axis)
    side = unit(np.cross(axis, [0, 0, 1.0] if abs(axis[1]) > 0.9 else [0, 1.0, 0]))
    for n in range(blades):
        a = n * 2 * np.pi / blades
        out = side * np.cos(a) + np.cross(axis, side) * np.sin(a)
        along = np.cross(axis, out) * way
        rows = []
        for s, chord, pitch in ((root, 0.60, 0.95), (0.40, 1.0, 0.62), (0.75, 0.86, 0.38), (1.0, 0.45, 0.26)):
            half = (along * np.cos(pitch) + axis * np.sin(pitch)) * chord * wide / 2
            spot = np.asarray(middle, float) + out * radius * s
            rows.append([spot - half, spot + half])
        with m.same(name):
            for seen in (rows, [row[::-1] for row in rows]):
                with m.only(0, 2):
                    m.sheet(seen, material, coarse=([0, 1, 3], [0, 1]), crease=60)
                with m.only(3):
                    m.sheet([seen[1], seen[3]], material)


def shrike():
    """A small hunter: a sharp body with an eye under its chin, four fans in thin dark rings, and two large missiles that dive on the roof of a tank."""
    m = Fine(512, 5)
    # The body: a dart with a hard edge on each side.
    def ring(z, wide, low, high, y):
        half = [(wide * 0.42, -low), (wide, -0.02), (wide * 0.46, high)]
        return parts.section(half + [(-a, b) for a, b in half[::-1]], z, 0, y)
    m.loft([ring(-1.28, 0.10, 0.04, 0.05, 0.28), ring(-0.80, 0.25, 0.12, 0.13, 0.26), ring(-0.10, 0.31, 0.17, 0.20, 0.24), ring(0.50, 0.26, 0.15, 0.17, 0.22), ring(0.98, 0.17, 0.10, 0.10, 0.18)], "enamel", crease=12, coarse=(range(5), range(7)))
    m.loft([ring(0.98, 0.17, 0.10, 0.10, 0.18), ring(1.22, 0.10, 0.06, 0.06, 0.16), ring(1.50, 0.012, 0.01, 0.01, 0.13)], "gun", ends=False, crease=12, coarse=([0, 2], range(7)))
    m.slab([(0.02, 0.62), (0.13, 0.10), (0.12, -0.72), (0.04, -1.05), (-0.04, -1.05), (-0.12, -0.72), (-0.13, 0.10), (-0.02, 0.62)], 0.36, 0.475, "team", inset=0.10, bevel=0.015)
    with m.only(0, 1):
        m.box([0, 0.485, -0.42], [0.10, 0.05, 0.26], "gun", "grille", bevel=0.01)
        m.box([0, 0.485, 0.02], [0.09, 0.04, 0.16], "lens", taper=(0.7, 0.8))
    # The eye under the chin.
    with m.only(0, 2):
        m.lathe([0, -0.10, 0.80], [(0.0, 0.0), (0.09, 0.03), (0.13, 0.10), (0.12, 0.17), (0.10, 0.22)], "gun", 12)
        m.disc([0, 0.0, 0.932], [0, 0, 1], 0.075, "lens", 10)
    for n, (sx, sz) in enumerate([(-1, -1), (1, -1), (-1, 1), (1, 1)]):
        x, z = 1.06 * sx, 0.68 * sz - 0.02
        for first, last, sides in ((0, 0, 32), (1, 2, 20)):
            with m.only(first, last), m.same("fan ring"):
                m.lathe([x, 0.20, z], [(0.425, 0.015), (0.455, 0.0), (0.485, 0.05), (0.465, 0.115), (0.43, 0.125), (0.425, 0.015)], "gun", sides)
        with m.only(3), m.same("far ring"):
            m.lathe([x, 0.20, z], [(0.485, 0.03), (0.445, 0.125), (0.425, 0.0)], "gun", 16, smooth=False)
        with m.only(0, 2):
            m.lathe([x, 0.16, z], [(0.07, 0), (0.085, 0.10), (0.06, 0.17), (0.0, 0.20)], "gun", 8)
        with m.only(0, 1):
            m.box([x, 0.215, z], [0.05, 0.03, 0.88], "gun", bottom=True)
        m.part = 8 + n
        propeller(m, [x, 0.29, z], [0, 1, 0], 0.41, 3, 0.12, f"fan {n % 2}", 1 if n % 2 else -1, "blade")
        m.part = 0
    for side in m.both("arms"):
        # Swept arms from the body to the hubs.
        foil(m, [([0.20, 0.27, 0.42], [0.20, 0.27, 0.06], 0.045), ([0.62, 0.25, 0.64], [0.62, 0.25, 0.42], 0.035), ([1.06, 0.22, 0.74], [1.06, 0.22, 0.62], 0.022)], "enamel")
        foil(m, [([0.20, 0.27, -0.16], [0.20, 0.27, -0.62], 0.045), ([0.62, 0.25, -0.44], [0.62, 0.25, -0.70], 0.035), ([1.06, 0.22, -0.62], [1.06, 0.22, -0.76], 0.022)], "enamel")
        # Two sharp fins at the back carry the colours.
        foil(m, [([0.10, 0.34, -0.72], [0.10, 0.34, -1.16], 0.022), ([0.30, 0.76, -1.14], [0.30, 0.76, -1.36], 0.010)], "team")
        # The missile: longer than half of the drone, with a red nose and four fins.
        ring = lambda z, r, n=12: [(0.43 + r * np.cos(t), 0.08 + r * np.sin(t), z) for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
        with m.only(0, 2):
            m.loft([ring(-0.70, 0.085), ring(-0.64, 0.108), ring(0.54, 0.108)], "plain", coarse=([1, 2], range(0, 13, 2)))
            m.sheet([ring(0.54, 0.11), ring(0.63, 0.11)], "yellow", True)
            m.sheet([ring(0.63, 0.107), ring(0.82, 0.097), ring(0.95, 0.062), ring(1.00, 0.01)], "red", True, coarse=([0, 1, 3], range(0, 13, 2)))
        with m.only(3):
            m.sheet([ring(-0.68, 0.108, 6), ring(0.62, 0.108, 6)], "plain", True, 60)
            m.sheet([ring(0.62, 0.108, 6), ring(1.00, 0.02, 6)], "red", True, 60)
        with m.only(0, 2):
            for z in (0.24, -0.43):
                m.box([0.43, 0.215, z], [0.06, 0.08, 0.20], "gun", bottom=True)
        with m.only(0, 1):
            m.disc([0.43, 0.08, -0.705], [0, 0, -1], 0.055, "black", 8)
            for a in np.pi / 4 + np.arange(4) * np.pi / 2:
                for z, long, high in ((-0.66, 0.24, 0.13), (0.00, 0.17, 0.09)):
                    at = lambda r: (0.43 + r * np.cos(a), 0.08 + r * np.sin(a))
                    root, tip = at(0.09), at(0.105 + high)
                    fin = [[*root, z], [*tip, z], [*tip, z + long * 0.5], [*root, z + long]]
                    m.face(fin, "gun")
                    m.face(fin[::-1], "gun")
        with m.only(0):
            m.hose([[0.16, 0.12, 0.30], [0.27, -0.20, 0.34], [0.27, -0.24, -0.40], [0.16, 0.14, -0.40]], 0.018, "gun", 4)
    return m


def hush():
    """A quiet aircraft with a crew of two between two large fans. A flat radar dome turns on its back, and long aerial blades sweep back from its sides."""
    m = Fine(1024, 7)
    # A smooth body like a drop, and the cockpit as one bubble.
    body = [(-3.60, 1.02, 0.08, 0.10), (-3.00, 0.97, 0.21, 0.23), (-2.10, 0.84, 0.42, 0.44), (-1.10, 0.70, 0.72, 0.66), (0.10, 0.62, 0.84, 0.74), (1.20, 0.56, 0.76, 0.64), (2.05, 0.47, 0.54, 0.47), (2.65, 0.39, 0.30, 0.27), (2.96, 0.35, 0.05, 0.05)]
    for first, last, count, rows in ((0, 0, 28, range(9)), (1, 2, 16, [0, 2, 3, 4, 5, 6, 7, 8]), (3, 3, 8, [0, 2, 3, 5, 6, 8])):
        with m.only(first, last), m.same("body"):
            m.loft([parts.section(parts.oval(w, h, count, 2.3), z, 0, y) for z, y, w, h in body], "enamel", crease=60, coarse=(rows, range(0, count + 1, 1 if first == 3 else 2)))
    bubble = [(0.42, 1.12, 0.16, 0.08), (0.75, 1.10, 0.42, 0.26), (1.20, 0.99, 0.53, 0.40), (1.70, 0.80, 0.48, 0.42), (2.15, 0.60, 0.35, 0.33), (2.48, 0.48, 0.17, 0.16)]
    for first, last, count in ((0, 0, 24), (1, 2, 14), (3, 3, 6)):
        with m.only(first, last), m.same("cockpit"):
            m.loft([parts.section(parts.oval(w, h, count, 2.4), z, 0, y) for z, y, w, h in bubble], "glass", crease=60)
    with m.only(0, 1):
        for z, y, w, h in ((1.20, 0.99, 0.53, 0.40), (0.76, 1.10, 0.425, 0.265)):
            half = [(p[0] * 1.02, p[1] * 1.03) for p in parts.oval(w, h, 14, 2.4)[:8]]
            m.sheet([parts.section(half, z - 0.03, 0, y), parts.section(half, z + 0.03, 0, y)], "shadow")
        spine = [(z, y + h * 1.03) for z, y, w, h in bubble[1:5]]
        m.sheet([[(0.03, y, z), (-0.03, y, z)] for z, y in spine], "shadow")
    for n, side in enumerate(m.both("side")):
        x = 2.35
        # The wing carries the fan. A pod at its end tilts it.
        foil(m, [([0.60, 0.92, 0.85], [0.60, 0.92, -0.65], 0.13), ([1.25, 0.90, 0.60], [1.25, 0.90, -0.42], 0.10)], "team", end=False)
        m.tube([0.86, 0.88, 0.09], [1.10, 0.88, 0.09], 0.24, "gun", 12)
        # The duct: a thick lip on top that gets thinner downwards.
        turned(m, [x, 0.60, 0.10], [(1.14, 0.04), (1.18, 0.0), (1.29, 0.18), (1.32, 0.34), (1.27, 0.46), (1.18, 0.48), (1.12, 0.40)], "enamel", 24, "duct", 2)
        turned(m, [x, 0.60, 0.10], [(1.12, 0.40), (1.11, 0.22), (1.14, 0.04)], "gun", 24, "inside of the duct", 2)
        with m.only(3):
            m.lathe([x, 0.60, 0.10], [(1.22, 0.02), (1.32, 0.34), (1.18, 0.48)], "enamel", 20)
            m.lathe([x, 0.60, 0.10], [(1.18, 0.48), (1.14, 0.04)], "gun", 20)
        with m.only(0, 2):
            for a in (0.0, 1.05, 2.09):
                m.place(x, 0.68, 0.10, a)
                m.box([0, 0, 0], [0.045, 0.12, 2.24], "gun", bottom=True)
            m.place()
        turned(m, [x, 0.60, 0.10], [(0.10, 0), (0.21, 0.08), (0.22, 0.28), (0.15, 0.40), (0.0, 0.46)], "gun", 12, "hub", 2)
        m.part = 9 if n == 0 else 8
        propeller(m, [x, 0.90, 0.10], [0, 1, 0], 1.08, 6, 0.32, "blade", 1, "blade", 0.18)
        m.part = 0
        # Aerials: two long blades that sweep back from the side.
        foil(m, [([0.62, 0.52, 1.62], [0.62, 0.52, 1.22], 0.045), ([1.72, 0.60, 1.44], [1.72, 0.60, 1.26], 0.02)], "pale")
        foil(m, [([0.50, 0.72, -1.10], [0.50, 0.72, -1.62], 0.05), ([1.95, 0.86, -1.98], [1.95, 0.86, -2.22], 0.02)], "pale")
        with m.only(0, 2):
            m.box([1.75, 0.60, 1.34], [0.12, 0.09, 0.34], "yellow", bottom=True, bevel=0.02)
            m.box([1.98, 0.86, -2.12], [0.12, 0.09, 0.40], "yellow", bottom=True, bevel=0.02)
        # The tail.
        foil(m, [([0.10, 1.06, -2.86], [0.10, 1.06, -3.52], 0.05), ([1.16, 1.12, -3.10], [1.16, 1.12, -3.56], 0.03)], "enamel")
        foil(m, [([1.18, 0.82, -3.12], [1.18, 0.82, -3.50], 0.03), ([1.18, 1.12, -2.96], [1.18, 1.12, -3.60], 0.045), ([1.24, 1.84, -3.42], [1.24, 1.84, -3.74], 0.02)], "team")
        # Skids.
        with m.only(0, 2):
            m.hose([[0.66, -0.34, 1.55], [0.66, -0.44, 1.35], [0.66, -0.44, -1.15], [0.66, -0.38, -1.30]], 0.05, "gun", 6)
        with m.only(0, 1):
            for z in (0.85, -0.70):
                m.hose([[0.40, 0.10, z], [0.60, -0.10, z], [0.66, -0.42, z]], 0.045, "gun", 6)
            m.box([0.83, 0.58, -0.30], [0.06, 0.26, 0.60], "gun", "grille", bottom=True, bevel=0.015)
            m.disc([1.24, 1.60, -3.44], [0, 0, 1], 0.03, "white_lamp", 6)
    # Three sword aerials on the boom of the tail, a chin with an eye.
    with m.only(0, 2):
        for z, high in ((-1.75, 0.46), (-2.20, 0.40), (-2.62, 0.34)):
            top = 0.84 + 0.42 * (z + 3.4) / 1.4
            foil(m, [([0, top - 0.06, z + 0.13], [0, top - 0.06, z - 0.13], 0.02), ([0, top + high, z - 0.10], [0, top + high, z - 0.20], 0.01)], "gun")
        m.lathe([0, -0.22, 1.70], [(0.0, 0.0), (0.12, 0.04), (0.18, 0.15), (0.18, 0.24), (0.15, 0.34)], "gun", 12)
        m.disc([0, -0.06, 1.885], [0, 0, 1], 0.10, "lens", 8)
    # The dome grows out of the back on a smooth foot, and a band of paint shows that it turns.
    m.loft([[(a * w, y, -0.55 + b * l) for a, b in parts.ring(12, 1.0)][::1] for y, w, l in ((1.20, 0.42, 0.95), (1.40, 0.26, 0.62), (1.56, 0.34, 0.50))], "enamel", ends=False, crease=60)
    m.part = 3
    dome = [(0.30, 0.0), (0.92, 0.08), (1.06, 0.16), (1.03, 0.23), (0.80, 0.31), (0.45, 0.36), (0.0, 0.375)]
    turned(m, [0, 1.54, -0.55], dome, ["shadow", "shadow", "pale"], 24, "dome")
    outer = dome[3:]
    edge = [(-r, h) for r, h in outer[:-1]] + [(0.0, 0.375)] + [(r, h) for r, h in outer[:-1]][::-1]
    m.sheet([[(x, 1.552 + h, -0.55 + 0.20), (x, 1.552 + h, -0.55 - 0.20)] for x, h in edge[::-1]], "team", crease=60, coarse=(range(7), [0, 1]))
    m.part = 0
    return m


def hornets():
    """A one-way drone of the Soviet Union: a thick triangle with an explosive nose and a noisy little propeller. Cheap, and never alone."""
    m = Fine(512, 8)
    # The body tapers to both ends and melts into the wing.
    body = [(-0.94, 0.12, 0.13), (-0.70, 0.17, 0.17), (-0.10, 0.20, 0.17), (0.45, 0.19, 0.155), (0.80, 0.165, 0.145)]
    for first, last, count in ((0, 0, 20), (1, 3, 12)):
        with m.only(first, last), m.same("body"):
            m.loft([parts.section(parts.oval(w, h, count), z, 0, 0.24) for z, w, h in body], "pale", crease=60)
    m.sheet([parts.section(parts.oval(r, r * 0.9, 12), z, 0, 0.24) for z, r in ((0.80, 0.168), (0.90, 0.162))], "yellow", True)
    m.loft([parts.section(parts.oval(r, r * 0.92, 16), z, 0, 0.24) for z, r in ((0.90, 0.155), (1.08, 0.135), (1.24, 0.085), (1.34, 0.02))], "steel", ends=False, crease=60)
    for side in m.both("wing"):
        foil(m, [([0.0, 0.23, 0.92], [0.0, 0.23, -0.86], 0.10), ([0.30, 0.23, 0.38], [0.30, 0.23, -0.87], 0.065), ([0.64, 0.23, -0.10], [0.64, 0.23, -0.88], 0.045)], "plain", end=False)
        foil(m, [([0.64, 0.23, -0.10], [0.64, 0.23, -0.88], 0.045), ([1.02, 0.23, -0.62], [1.02, 0.23, -0.89], 0.018)], "team")
        foil(m, [([1.03, 0.08, -0.62], [1.03, 0.08, -0.86], 0.010), ([1.03, 0.23, -0.50], [1.03, 0.23, -0.93], 0.018), ([1.05, 0.55, -0.76], [1.05, 0.55, -0.97], 0.008)], "team")
        with m.only(0, 1):
            # The flap with its hinges, and an exhaust.
            m.box([0.42, 0.262, -0.80], [0.36, 0.02, 0.13], "gun", taper=(0.95, 0.8))
            m.hose([[0.10, 0.36, -0.72], [0.22, 0.42, -0.74], [0.24, 0.41, -0.96]], 0.028, "gun", 6)
        with m.only(0):
            m.tube([0.30, 0.285, -0.60], [0.30, 0.285, -0.74], 0.012, "gun", 4, False)
    # The engine with its two cylinders.
    m.box([0, 0.36, -0.76], [0.20, 0.17, 0.26], "gun", bevel=0.02, taper=(0.8, 0.8))
    with m.only(0, 2):
        for side in (-1, 1):
            with m.same("cylinder"):
                m.tube([side * 0.06, 0.35, -0.78], [side * 0.20, 0.44, -0.78], 0.065, "steel", 8)
        m.box([0, 0.415, 0.12], [0.10, 0.04, 0.22], "gun", taper=(0.8, 0.8))
    m.part = 3
    m.tube([0, 0.24, -0.93], [0, 0.24, -1.13], 0.075, "gun", 8, thin=0.03)
    propeller(m, [0, 0.24, -1.05], [0, 0, -1], 0.50, 2, 0.15, "propeller", 1, "blade", 0.08)
    m.part = 0
    return m


# Painted as if they were larger: the panels and the dirt of buildings would be too coarse for them.
MODELS = {"shrike": (shrike, "units", 6), "hush": (hush, "units", 3.5), "hornets": (hornets, "units", 6)}
