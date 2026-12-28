"""Tanks and other things on tracks."""
import sys
from pathlib import Path

import numpy as np

import details as d
import model_parts as parts
from kit import Forge

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
from trucks import drum, prism  # noqa: E402


def running_gear(m, x, wheels, radius, wide, front, back, ends, name="track", returns=0, top=1.02, dark=False):
    """Tracks with links that are really there, and wheels with bolts. For the side with x > 0, inside of m.both().
    dark: from far away the whole side is one dark wall, so that no ground shows between belt and skirt."""
    parts.tracks(m, x, wheels, radius, wide, front=front, back=back, ends=ends, returns=returns, top=top, name=name)
    thick, points = 0.055, []
    f, b = np.array(front), np.array(back)
    for t in np.linspace(-0.75, np.pi / 2, 9):
        points.append((f[0] + (ends + thick) * np.cos(t), f[1] + (ends + thick) * np.sin(t)))
    for t in np.linspace(np.pi / 2, np.pi + 0.75, 9):
        points.append((b[0] + (ends + thick) * np.cos(t), b[1] + (ends + thick) * np.sin(t)))
    points += [(min(wheels) - radius * 0.35, 0.02), (min(wheels), 0.0), (max(wheels), 0.0), (max(wheels) + radius * 0.35, 0.02)]
    d.links(m, x, wide, points)
    if dark:
        with m.only(2, 3):
            m.face([[x + wide / 2 + 0.006, p[1], p[0]] for p in points[::2]], "rubber")
    out = x + wide * 0.43
    with m.baked():
        for z in wheels:
            for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
                m.tube([out - 0.10, radius + thick + np.cos(t) * radius * 0.5, z + np.sin(t) * radius * 0.5], [out - 0.05, radius + thick + np.cos(t) * radius * 0.5, z + np.sin(t) * radius * 0.5], 0.024, "gun", 6)
            m.tube([out - 0.04, radius + thick, z], [out + 0.03, radius + thick, z], radius * 0.17, "steel", 12)


def panther():
    """Germany's tank: low and angular, blocks of armour over everything, a long 130 mm gun, and launchers that shoot down missiles."""
    m = Forge(1024, 21)
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 1.50, [2.55, 1.70, 0.85, 0.0, -0.85, -1.70, -2.55], 0.36, 0.58, (3.36, 0.70), (-3.42, 0.66), 0.33, dark=True)
        # Heavy blocks in front, plates behind them, rubber below.
        for z, long, high, thick in ((2.64, 0.76, 0.74, 0.17), (1.66, 1.12, 0.74, 0.17), (0.48, 1.08, 0.66, 0.07), (-0.68, 1.08, 0.60, 0.07), (-1.82, 1.04, 0.60, 0.07), (-2.78, 0.76, 0.60, 0.07)):
            m.box([1.80 + thick / 2, 1.38 - high / 2, z], [thick, high, long], "enamel", bevel=0.028 if thick > 0.1 else 0.018)
            face = [[1.80 + thick, 1.38 - high, z + long / 2], [1.80 + thick, 1.38 - high, z - long / 2], [1.80 + thick, 1.38, z - long / 2], [1.80 + thick, 1.38, z + long / 2]]
            m.outline(face, 0.07, 0.30, 0.018)
            with m.baked():
                m.box([1.83 + thick, 1.30, z], [0.05, 0.07, 0.20], "gun")
            with m.only(0, 1), m.same(f"flap {long}"):
                m.box([1.81, 1.32 - high, z], [0.03, 0.20, long * 0.98], "rubber")
        # The guard over the track, with one long field in team colour. The track stands free at both ends.
        guard = [(2.62, 1.14, 1.90), (-3.12, 1.14, 1.90), (-3.12, 1.58, 1.84), (2.30, 1.58, 1.84)]
        low, high = [[1.14, y, z] for z, y, _ in guard], [[w, y, z] for z, y, w in guard]
        m.solid([high, low[::-1]] + [[low[(k + 1) % 4], high[(k + 1) % 4], high[k], low[k]] for k in range(4)], "enamel", 0.03)
        m.slab([(1.34, 2.16), (1.90, 2.16), (1.90, -1.80), (1.34, -1.80)], 1.57, 1.65, "team", bevel=0.025)
        m.gap([[1.36, 1.653, 0.18], [1.88, 1.653, 0.18]], [0, 1, 0], 0.03)
        # Boxes along the track guards, behind the turret's reach.
        with m.only(0, 2):
            m.box([1.62, 1.66, -2.55], [0.40, 0.22, 1.30], "pale", bevel=0.03)
        m.gap([[1.42, 1.774, -2.12], [1.82, 1.774, -2.12]], [0, 1, 0], 0.03)
        m.gap([[1.42, 1.774, -2.92], [1.82, 1.774, -2.92]], [0, 1, 0], 0.03)
        parts.lamp(m, 0.94, 1.30, 3.56, 0.10)
        parts.guard(m, 0.94, 1.30, 3.59)
        with m.only(0, 1):
            m.hose([[0.82, 0.86, 3.84], [0.82, 0.80, 4.02], [0.82, 0.92, 4.05], [0.82, 0.99, 3.95]], 0.045, "gun", 7)
        m.box([0.76, 1.32, -3.74], [0.66, 0.30, 0.10], "gun", bottom=True, bevel=0.02)
        d.louvres(m, [[1.06, 1.19, -3.79], [0.46, 1.19, -3.79], [0.46, 1.45, -3.79], [1.06, 1.45, -3.79]], count=5, frame=0, material="gun")
        parts.lamp(m, 1.12, 1.20, -3.74, 0.07, "tail", -1, "red")
    # The hull.
    m.box([0, 0.74, -0.1], [2.36, 0.66, 6.7], "dark", bottom=True)
    b0, b1, b2, b3 = [(-1.18, 1.02, -3.72), (1.18, 1.02, -3.72), (1.18, 1.58, -3.66), (-1.18, 1.58, -3.66)]
    f0, f1, f2, f3 = [(-1.18, 1.02, 3.98), (1.18, 1.02, 3.98), (1.18, 1.58, 2.30), (-1.18, 1.58, 2.30)]
    m.solid([[f0, f1, f2, f3], [b1, b0, b3, b2], [f1, b1, b2, f2], [b0, f0, f3, b3], [f3, f2, b2, b3]], "enamel", bevel=0.05)
    nose = [[-1.06, 0.46, 3.48], [1.06, 0.46, 3.48], [1.18, 1.02, 3.98], [-1.18, 1.02, 3.98]]
    m.face(nose, "enamel")
    m.weld([[-1.14, 1.05, 3.98], [1.14, 1.05, 3.98]], 0.022)
    # Blocks on the front plate, with room for the lamps at both ends.
    front = [[-0.78, 1.085, 3.80], [0.78, 1.085, 3.80], [1.10, 1.555, 2.38], [-1.10, 1.555, 2.38]]
    with m.only(0, 1):
        d.tiles(m, front, 4, 2, 0.05, 0.075, bevel=0.022, skip=((1, 1), (2, 1)))
    # The driver: hatch, windows, and a splash guard around it.
    d.hatch(m, 0.0, 1.60, 1.86, 0.29, scopes=3)
    m.weld([[-0.72, 1.60, 1.4], [-0.60, 1.60, 2.28], [0.60, 1.60, 2.28], [0.72, 1.60, 1.4]], 0.03, "enamel")
    # The engine deck.
    with m.only(0, 2):
        m.box([0, 1.61, -2.78], [2.50, 0.09, 1.66], "pale", bevel=0.025)
    deck = [[-1.25, 1.655, -1.95], [1.25, 1.655, -1.95], [1.25, 1.655, -3.61], [-1.25, 1.655, -3.61]]
    m.gap([d.on(deck, 0.5, 0), d.on(deck, 0.5, 1)], [0, 1, 0], 0.035)
    m.outline(deck, 0.06, 0.28)
    for x in (-0.70, 0.70):
        with m.same("fan"):
            with m.only(0, 2):
                m.lathe([x, 1.65, -3.00], [(0.52, 0), (0.52, 0.07), (0.44, 0.075), (0.43, 0.02)], ["gun", "gun", "dark"], 20, cap="black")
            with m.baked():
                for t in np.linspace(0, 2 * np.pi, 10)[:-1]:
                    p, q = np.array([np.cos(t), 0, np.sin(t)]), np.array([np.cos(t + 0.5), 0, np.sin(t + 0.5)])
                    c = np.array([x, 1.69, -3.0])
                    m.face([c + q * 0.10, c + q * 0.42, c + p * 0.42 + [0, 0.03, 0], c + p * 0.10 + [0, 0.03, 0]], "steel")
                for r in (0.16, 0.30):
                    m.hose([[x + r * np.cos(t), 1.735, -3.0 + r * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 17)], 0.012, "gun", 6)
                for t in (0.4, 1.97):
                    m.tube([x - 0.45 * np.cos(t), 1.735, -3.0 - 0.45 * np.sin(t)], [x + 0.45 * np.cos(t), 1.735, -3.0 + 0.45 * np.sin(t)], 0.018, "gun", 6)
                m.lathe([x, 1.69, -3.0], [(0.11, 0), (0.11, 0.05)], "gun", 14, cap="gun")
        with m.same("deck louvre"), m.only(0, 2):
            d.louvres(m, [[x - 0.42, 1.655, -2.05], [x + 0.42, 1.655, -2.05], [x + 0.42, 1.655, -2.38], [x - 0.42, 1.655, -2.38]], count=5, deep=0.05, frame=0.04)

    m.part = 1
    # The turret: a core, and blocks of armour that stand a little away from it.
    waist = [(0.62, 2.20), (1.52, 0.68), (1.68, -0.95), (1.50, -2.42), (-1.50, -2.42), (-1.68, -0.95), (-1.52, 0.68), (-0.62, 2.20)]
    low = [(x * 0.93, z * 0.93) for x, z in waist]
    roof = [(0.44, 1.10), (1.16, 0.28), (1.32, -0.95), (1.24, -2.34), (-1.24, -2.34), (-1.32, -0.95), (-1.16, 0.28), (-0.44, 1.10)]
    m.slab([(x * 0.86, z * 0.86 - 0.1) for x, z in waist], 1.56, 1.66, "gun")
    m.slab(low, 1.64, 1.90, "shadow", high=waist)
    m.slab(waist, 1.90, 2.46, "enamel", high=roof, bevel=0.04)
    V = lambda p, y: np.array([p[0], y, p[1]])
    for _ in m.both("cheek"):
        front_quad = [V(waist[0], 1.90), V(waist[1], 1.90), V(roof[1], 2.46), V(roof[0], 2.46)]
        side_quad = [V(waist[1], 1.90), V(waist[2], 1.90), V(roof[2], 2.46), V(roof[1], 2.46)]
        back_quad = [V(waist[2], 1.90), V(waist[3], 1.90), V(roof[3], 2.46), V(roof[2], 2.46)]
        # The wedge in front hangs lower than the core and gives the turret its face.
        with m.only(0, 3):
            a0, a1 = V(waist[0], 1.80) + [0.05, 0, 0.30], V(waist[1], 1.80) + [0.20, 0, 0.12]
            r0, r1 = V(roof[0], 2.44) + [0.02, 0.04, 0.16], V(roof[1], 2.44) + [0.05, 0.05, 0.06]
            i0, i1 = V(waist[0], 1.80), V(waist[1], 1.80)
            j0, j1 = V(roof[0], 2.47) + [0, 0, -0.10], V(roof[1], 2.47) + [-0.04, 0, -0.06]
            m.solid([[a0, a1, r1, r0], [r0, r1, j1, j0], [a1, i1, j1, r1], [i0, a0, r0, j0], [i0, i1, a1, a0]], "enamel", bevel=0.03)
            for t in (0.34, 0.67):
                m.gap([a0 * (1 - t) + a1 * t, r0 * (1 - t) + r1 * t, j0 * (1 - t) + j1 * t], np.cross(a1 - a0, r0 - a0), 0.04)
        with m.only(0, 1):
            d.tiles(m, side_quad, 3, 1, 0.05, 0.10, bevel=0.022, edge=0.03)
            d.plate(m, back_quad, (0.05, 0.95), (0.10, 0.90), 0.05, "enamel", 0.018, 0.22)
        parts.smoke_launchers(m, 1.62, 2.02, -1.10, 1)
        parts.aerial(m, 1.06, 2.46, -2.12, 1.7, (0.06, -0.16))
        with m.only(0, 1):
            parts.handrail(m, [[1.27, 2.47, -1.15], [1.23, 2.47, -2.0]], 0.09, 0.018, "grab")
    # The roof: team colours over the back, hatches, eyes, and a lid through which shells come in.
    m.slab([(1.30, -1.26), (1.24, -2.30), (-1.24, -2.30), (-1.30, -1.26)], 2.45, 2.54, "team", bevel=0.025)
    m.gap([[0, 2.544, -1.30], [0, 2.544, -2.26]], [0, 1, 0], 0.03)
    m.row([-0.95, 2.54, -1.36], [0.95, 2.54, -1.36], [0, 1, 0], 0.19)
    m.row([-0.95, 2.54, -2.20], [0.95, 2.54, -2.20], [0, 1, 0], 0.19)
    m.gap([[0.0, 2.462, -1.24], [0.0, 2.462, 0.95]], [0, 1, 0], 0.03)
    d.hatch(m, 0.56, 2.46, -0.76, 0.31, scopes=5)
    d.hatch(m, -0.60, 2.46, -0.90, 0.28, scopes=0)
    with m.only(3):
        for x, z, r in ((0.56, -0.76, 0.40), (-0.60, -0.90, 0.35)):
            m.slab([(x + r * np.sin(t), z + r * np.cos(t)) for t in np.linspace(0, 2 * np.pi, 9)[:-1]], 2.46, 2.59, "gun", "pale")
    with m.only(0, 3):
        m.box([0.62, 2.60, 0.22], [0.46, 0.30, 0.52], "enamel", bevel=0.035)
        m.face([[0.48, 2.52, 0.486], [0.76, 2.52, 0.486], [0.76, 2.69, 0.486], [0.48, 2.69, 0.486]], "lens")
        m.lathe([-0.55, 2.46, -0.10], [(0.21, 0), (0.21, 0.10), (0.15, 0.14), (0.15, 0.30), (0.20, 0.34), (0.20, 0.52), (0.15, 0.58)], ["gun", "gun", "enamel", "enamel", "enamel"], 14, cap="enamel")
        m.box([-0.55, 2.89, 0.09], [0.22, 0.16, 0.06], "lens")
    m.place(0.56, 2.72, -0.42)
    with m.thin():
        parts.machine_gun(m, 0, 0, 0, 1.2)
    m.place()
    # Four launchers and four flat eyes.
    for x, z, a in ((1.10, 0.10, 0.9), (-1.10, 0.10, -0.9), (1.16, -2.20, 2.3), (-1.16, -2.20, -2.3)):
        with m.same("shield"):
            m.place(x, 2.46, z, a, 0)
            m.box([0, 0.10, 0], [0.50, 0.20, 0.36], "gun", bevel=0.03)
            m.box([0, 0.09, 0.19], [0.30, 0.13, 0.05], "blue_glow")
            m.place(x, 2.46, z, a, 0.85)
            for dx in (-0.13, 0.13):
                m.tube([dx, 0.05, -0.06], [dx, 0.44, -0.06], 0.095, "gun", 10)
                with m.only(0, 1):
                    m.disc([dx, 0.445, -0.06], [0, 1, 0], 0.07, "black", 8)
        m.place()
    # The basket at the back, full of what a crew takes along.
    with m.only(0, 1), m.thin():
        for y in (1.80, 2.06, 2.32):
            parts.handrail(m, [[-1.46, y, -2.46], [-1.46, y, -3.06], [1.46, y, -3.06], [1.46, y, -2.46]], 0, 0.022, "basket", False)
        for x in (-1.46, -0.73, 0, 0.73, 1.46):
            m.tube([x, 1.78, -3.06], [x, 2.34, -3.06], 0.02, "gun", 5, ends=False)
    m.box([0, 1.90, -2.74], [2.80, 0.24, 0.56], "dark", "gun", bottom=True)
    d.roll(m, [-1.32, 2.15, -2.86], [0.20, 2.15, -2.86], 0.16)
    d.roll(m, [-1.20, 2.16, -2.58], [0.10, 2.16, -2.58], 0.13, "roll 2")
    d.crate(m, 0.58, 2.00, -2.74, (0.52, 0.30, 0.46))
    d.crate(m, 1.12, 2.00, -2.74, (0.44, 0.24, 0.42), "canvas")
    # The mantlet and the gun.
    m.box([0, 2.05, 2.12], [0.96, 0.54, 0.86], "enamel", bottom=True, taper=(0.84, 0.74), bevel=0.06)
    m.gap([[-0.40, 2.33, 1.95], [0.40, 2.33, 1.95]], [0, 1, 0], 0.03)
    m.bolts([[x, 2.05 + y, 2.56] for x in (-0.36, 0.36) for y in (-0.17, 0.12)], [0, 0, 1], 0.03)
    m.part = 2
    pipe = [(2.40, 0.25), (2.72, 0.25), (2.76, 0.205), (3.55, 0.195), (3.57, 0.21), (3.63, 0.21), (3.65, 0.185), (4.45, 0.180), (4.50, 0.25), (5.10, 0.25), (5.15, 0.175), (5.85, 0.168), (5.87, 0.185), (5.93, 0.185), (5.95, 0.162), (6.60, 0.155)]
    ring = lambda r, z, n: [[r * np.cos(t), 2.05 + r * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    with m.only(0, 1):
        m.loft([ring(r, z, 14) for z, r in pipe], "gun", coarse=None)
    with m.only(2, 3):
        m.loft([ring(r, z, 6) for z, r in ((2.40, 0.25), (3.60, 0.195), (4.45, 0.18), (4.50, 0.25), (5.10, 0.25), (5.15, 0.175), (6.60, 0.16))], "gun", coarse=(range(7), range(7)))
    m.tube([0, 2.05, 6.58], [0, 2.05, 7.16], 0.195, "gun", 14, bevel=0.02)
    m.disc([0, 2.05, 7.166], [0, 0, 1], 0.11, "black", 10)
    with m.baked():
        for z in (6.72, 6.86, 7.0):
            m.tube([-0.21, 2.05, z], [0.21, 2.05, z], 0.045, "black", 10)
    m.part = 0
    for side in (-1, 1):
        m.write("214", [side * 1.55, 2.2, -1.75], [side, 0.5, 0], [0, 1, 0], 0.36)
    return m


def halberd():
    """NATO's main tank: a white wedge between two broad tracks that stand free at all four corners, a wide flat turret with armour hung on it,
    and the Lance: a dark, thick gun with glowing rings."""
    m = Forge(1024, 41)
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 2.10, [2.60, 1.56, 0.52, -0.52, -1.56, -2.60], 0.40, 0.92, (3.62, 0.80), (-3.74, 0.78), 0.41, dark=True)
        # The guard over the track: a white corner in front, one long field in team colour, and a locker behind. The track shows at both ends.
        m.slab([(1.72, 3.10), (2.36, 3.10), (2.68, 2.72), (2.68, 1.52), (1.72, 1.52)], 1.30, 1.52, "enamel", bevel=0.035, bottom=True)
        m.slab([(1.72, 1.44), (2.68, 1.44), (2.68, -1.98), (1.72, -1.98)], 1.30, 1.55, "team", bevel=0.035, bottom=True)
        m.slab([(1.72, -2.06), (2.68, -2.06), (2.68, -3.10), (2.42, -3.42), (1.72, -3.42)], 1.30, 1.78, "enamel", bevel=0.045, bottom=True)
        m.gap([[1.76, 1.782, -2.72], [2.66, 1.782, -2.72]], [0, 1, 0], 0.035)
        m.gap([[1.76, 1.552, -0.28], [2.66, 1.552, -0.28]], [0, 1, 0], 0.03)
        for a, b in (((1.80, 1.36), (1.80, -1.90)), ((2.60, 1.36), (2.60, -1.90))):
            m.row([a[0], 1.55, a[1]], [b[0], 1.55, b[1]], [0, 1, 0], 0.30, 0.022)
        # Skirts: heavy blocks that hang down, each with a slanted foot.
        for z0, z1, low, thick in ((2.70, 1.52, 0.66, 0.15), (1.42, 0.20, 0.72, 0.11), (0.12, -1.10, 0.72, 0.11), (-1.18, -2.02, 0.72, 0.11), (-2.10, -3.10, 0.80, 0.11)):
            x = 2.57
            face = [[x + thick, low, z0 - 0.12], [x + thick, low, z1 + 0.12], [x + thick, 1.34, z1], [x + thick, 1.34, z0]]
            back = [[x, p[1], p[2]] for p in face]
            m.solid([face] + [[back[k], back[(k + 1) % 4], face[(k + 1) % 4], face[k]] for k in range(4)], "enamel", 0.028)
            m.outline(face, 0.08, 0.32, 0.018)
        # Lamps on the shoulders of the nose, a tow rope, exhaust boxes behind.
        d.lamp(m, 1.22, 1.24, 3.66, 0.36, 0.15)
        with m.only(0, 1):
            m.hose([[0.92, 0.62, 4.02], [0.92, 0.55, 4.16], [0.92, 0.68, 4.19], [0.92, 0.74, 4.06]], 0.05, "gun", 7)
        d.cable(m, [[1.46, 1.63, 1.55], [1.50, 1.64, 0.6], [1.52, 1.64, -0.6], [1.46, 1.64, -1.7]])
        m.box([1.02, 1.22, -4.24], [0.86, 0.40, 0.30], "gun", bottom=True, bevel=0.035)
        d.louvres(m, [[1.38, 1.07, -4.40], [0.66, 1.07, -4.40], [0.66, 1.37, -4.40], [1.38, 1.37, -4.40]], count=4, deep=0.03, frame=0, material="gun")
        parts.lamp(m, 1.50, 1.36, -4.12, 0.08, "tail", -1, "red")
    # The hull: a wedge in front, level behind.
    m.box([0, 0.78, -0.2], [3.10, 0.70, 7.2], "dark", bottom=True)
    prism(m, [(4.20, 0.98, 1.20), (-4.12, 0.98, 1.56), (-4.02, 1.60, 1.56), (1.85, 1.60, 1.56), (3.62, 1.20, 1.42)], "enamel", 0.05)
    m.face([[-1.05, 0.48, 3.55], [1.05, 0.48, 3.55], [1.20, 0.98, 4.20], [-1.20, 0.98, 4.20]], "enamel")
    # Two broad blocks on the front plate. A dark gap runs down between them, under the gun.
    slope = [[-1.38, 1.24, 3.50], [1.38, 1.24, 3.50], [1.44, 1.585, 1.95], [-1.44, 1.585, 1.95]]
    for a in ((0.03, 0.40), (0.60, 0.97)):
        d.plate(m, slope, a, (0.02, 0.96), 0.09, "enamel", 0.03, 0.26)
    d.louvres(m, slope, (0.44, 0.56), (0.05, 0.62), 6, 0.05, "gun", 0.03)
    m.weld([[-1.36, 1.215, 3.60], [1.36, 1.215, 3.60]], 0.022)
    d.hatch(m, -0.02, 1.60, 1.62, 0.27, scopes=3)
    # The engine deck: a raised plate with two dark wells for the coolers, and flat paint beside them.
    m.box([0, 1.64, -3.10], [2.96, 0.10, 1.76], "pale", bevel=0.03)
    for x in (-0.66, 0.66):
        with m.same("cooler"):
            d.louvres(m, [[x - 0.50, 1.69, -2.90], [x + 0.50, 1.69, -2.90], [x + 0.50, 1.69, -3.78], [x - 0.50, 1.69, -3.78]], count=8, deep=0.06, frame=0.06, material="dark")
    m.gap([[-1.44, 1.692, -2.66], [1.44, 1.692, -2.66]], [0, 1, 0], 0.035)
    m.row([-1.38, 1.69, -2.36], [1.38, 1.69, -2.36], [0, 1, 0], 0.23)
    m.gap([[0, 1.692, -2.70], [0, 1.692, -3.92]], [0, 1, 0], 0.03)
    d.louvres(m, [[0.46, 1.08, -4.10], [-0.46, 1.08, -4.10], [-0.46, 1.44, -4.10], [0.46, 1.44, -4.10]], count=5, deep=0.05, material="gun")

    m.part = 1
    # The turret: a flat core with undercut sides. Dark space all around under it.
    half = lambda *points: [*points, *[(-x, z) for x, z in points[::-1]]]
    waist = half((0.72, 2.02), (1.60, 0.80), (1.74, -0.80), (1.54, -2.52))
    roof = half((0.56, 1.36), (1.22, 0.42), (1.36, -0.80), (1.28, -2.40))
    m.slab([(x * 0.86, z * 0.86 - 0.05) for x, z in waist], 1.58, 1.74, "gun")
    m.slab([(x * 0.90, z * 0.90) for x, z in waist], 1.72, 2.00, "shadow", high=waist)
    m.slab(waist, 2.00, 2.60, "enamel", high=roof, bevel=0.045)
    V = lambda p, y: np.array([p[0], y, p[1]])
    for _ in m.both("cheek"):
        # Armour hung on the cheeks and flanks: thick plates, each one on its own, with a dark joint between them.
        cheek = [V(waist[0], 2.0), V(waist[1], 2.0), V(roof[1], 2.60), V(roof[0], 2.60)]
        flank = [V(waist[1], 2.0), V(waist[2], 2.0), V(roof[2], 2.60), V(roof[1], 2.60)]
        rear = [V(waist[2], 2.0), V(waist[3], 2.0), V(roof[3], 2.60), V(roof[2], 2.60)]
        for quad, a, b, thick in ((cheek, (0.03, 0.96), (-0.22, 0.97), 0.24), (flank, (0.05, 0.96), (-0.12, 0.92), 0.13), (rear, (0.05, 0.60), (-0.05, 0.90), 0.10)):
            top = d.plate(m, quad, a, b, thick, "enamel", 0.035, 0.26, slope=0.03)
            m.outline(top, 0.12, 0, 0.022)
        parts.smoke_launchers(m, 1.58, 2.20, -1.78, 1)
        parts.aerial(m, 1.14, 2.60, -2.30, 1.9, (0.06, -0.16))
    # The roof: one field in team colour from side to side behind the hatches.
    back = half((1.33, -1.02), (1.26, -2.34))
    m.slab(back, 2.58, 2.68, "team", bevel=0.03)
    m.gap([[0, 2.684, -1.06], [0, 2.684, -2.30]], [0, 1, 0], 0.03)
    for z in (-1.12, -2.24):
        m.row([-1.17, 2.68, z], [1.17, 2.68, z], [0, 1, 0], 0.21, 0.022)
    m.gap([[-0.62, 2.602, 1.30], [-0.10, 2.602, 0.42], [-0.10, 2.602, -0.95]], [0, 1, 0], 0.035)
    d.hatch(m, -0.70, 2.60, -0.36, 0.34, scopes=5)
    d.hatch(m, 0.50, 2.60, -0.52, 0.29, scopes=0)
    with m.only(3):
        for x, z, r in ((-0.70, -0.36, 0.44), (0.50, -0.52, 0.36)):
            m.slab([(x + r * np.sin(t), z + r * np.cos(t)) for t in np.linspace(0, 2 * np.pi, 9)[:-1]], 2.60, 2.74, "gun", "pale")
    # The gunner's eye: a large box with dark glass. The commander's is round and stands higher.
    with m.only(0, 3):
        m.box([0.72, 2.76, 0.40], [0.54, 0.34, 0.66], "enamel", bevel=0.04)
        m.face([[0.52, 2.65, 0.736], [0.92, 2.65, 0.736], [0.92, 2.88, 0.736], [0.52, 2.88, 0.736]], "lens")
        m.lathe([-0.42, 2.60, 0.52], [(0.22, 0), (0.22, 0.10), (0.15, 0.14), (0.15, 0.24), (0.21, 0.28), (0.21, 0.50), (0.15, 0.56)], ["gun", "gun", "gun", "enamel", "enamel"], 14, cap="enamel")
        m.box([-0.42, 2.99, 0.72], [0.24, 0.17, 0.06], "lens")
    m.place(-0.70, 2.90, -0.02)
    with m.thin():
        parts.machine_gun(m, 0, 0, 0, 1.2)
    m.place()
    # Behind: the magazine, dark, with what a crew takes along on top.
    m.box([0, 2.10, -2.76], [2.86, 0.44, 0.50], "gun", bottom=True, bevel=0.04, taper=(0.96, 0.9))
    d.louvres(m, [[1.20, 1.96, -3.012], [-1.20, 1.96, -3.012], [-1.18, 2.24, -2.99], [1.18, 2.24, -2.99]], count=4, deep=0.04, frame=0, material="gun")
    d.roll(m, [-1.24, 2.44, -2.72], [0.22, 2.44, -2.72], 0.16)
    d.crate(m, 0.62, 2.32, -2.74, (0.50, 0.30, 0.40), "canvas")
    d.crate(m, 1.12, 2.32, -2.74, (0.42, 0.24, 0.40))
    # The mantlet: a wedge as wide as the front of the turret.
    m.box([0, 2.10, 1.86], [1.20, 0.72, 1.00], "enamel", bottom=True, taper=(0.86, 0.72), bevel=0.06, shift=(0, -0.08))
    m.box([0, 2.10, 2.40], [0.78, 0.58, 0.16], "gun", bottom=True, bevel=0.04)
    m.bolts([[x, 2.10 + y, 2.485] for x in (-0.31, 0.31) for y in (-0.21, 0.21)], [0, 0, 1], 0.03)
    m.gap([[-0.50, 2.462, 1.62], [0.50, 2.462, 1.62]], [0, 1, 0], 0.03)
    # The Lance.
    m.part = 2
    y = 2.10
    drum(m, 0, y, [(1.70, 0.27), (3.16, 0.27), (3.22, 0.23)], "enamel", 14)
    drum(m, 0, y, [(3.22, 0.215), (5.0, 0.21)], "gun", 14)
    for z in (3.70, 4.50):
        with m.same("ring"):
            m.place(0, 0, z)
            drum(m, 0, y, [(-0.20, 0.20), (-0.19, 0.29), (-0.09, 0.30)], "gun", 14)
            drum(m, 0, y, [(-0.09, 0.285), (0.09, 0.285)], "blue_glow", 14)
            drum(m, 0, y, [(0.09, 0.30), (0.19, 0.29), (0.20, 0.20)], "gun", 14)
            m.place()
    m.box([0, y, 5.40], [0.60, 0.46, 0.80], "enamel", bottom=True, bevel=0.05)
    m.disc([0, y, 5.808], [0, 0, 1], 0.15, "black", 12)
    with m.baked():
        for z in (5.20, 5.40, 5.60):
            m.box([0, y, z], [0.63, 0.24, 0.09], "black", bottom=True)
            m.box([0, y, z], [0.34, 0.49, 0.09], "black", bottom=True)
    for z in (1.9, 2.7):
        m.gap([[0.271 * np.cos(t), y + 0.271 * np.sin(t), z + 0.4] for t in np.linspace(0, np.pi, 9)], [0, 1, 0], 0.03)
    m.part = 0
    for side in (-1, 1):
        m.write("08", [side * 1.72, 2.3, -0.02], [side, 0.5, 0], [0, 1, 0], 0.40)
    return m


MODELS = {"halberd": (halberd, "units"), "panther": (panther, "units")}
