"""Tanks and other things on tracks."""
import numpy as np

import details as d
import parts


def running_gear(m, x, wheels, radius, wide, front, back, ends, name="track", returns=0, top=1.02):
    """Tracks with links that are really there, and wheels with bolts. For the side with x > 0, inside of m.both()."""
    parts.tracks(m, x, wheels, radius, wide, front=front, back=back, ends=ends, returns=returns, top=top, name=name)
    thick, points = 0.055, []
    f, b = np.array(front), np.array(back)
    for t in np.linspace(-0.75, np.pi / 2, 9):
        points.append((f[0] + (ends + thick) * np.cos(t), f[1] + (ends + thick) * np.sin(t)))
    for t in np.linspace(np.pi / 2, np.pi + 0.75, 9):
        points.append((b[0] + (ends + thick) * np.cos(t), b[1] + (ends + thick) * np.sin(t)))
    points += [(min(wheels) - radius * 0.35, 0.02), (min(wheels), 0.0), (max(wheels), 0.0), (max(wheels) + radius * 0.35, 0.02)]
    d.links(m, x, wide, points)
    out = x + wide * 0.43
    with m.baked():
        for z in wheels:
            for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
                m.tube([out - 0.10, radius + thick + np.cos(t) * radius * 0.5, z + np.sin(t) * radius * 0.5], [out - 0.05, radius + thick + np.cos(t) * radius * 0.5, z + np.sin(t) * radius * 0.5], 0.024, "gun", 6)
            m.tube([out - 0.04, radius + thick, z], [out + 0.03, radius + thick, z], radius * 0.17, "steel", 12)


def panther():
    """Germany's tank: low and angular, blocks of armour over everything, a long 130 mm gun, and launchers that shoot down missiles."""
    from kit import Forge
    m = Forge(1024, 21)
    for _ in m.both("side"):
        running_gear(m, 1.50, [2.55, 1.70, 0.85, 0.0, -0.85, -1.70, -2.55], 0.36, 0.58, (3.36, 0.70), (-3.42, 0.66), 0.33)
        # Heavy blocks in front, plates behind them, rubber below.
        for z, long, high, thick in ((2.88, 1.16, 0.74, 0.17), (1.66, 1.12, 0.74, 0.17), (0.48, 1.08, 0.66, 0.07), (-0.68, 1.08, 0.60, 0.07), (-1.82, 1.04, 0.60, 0.07), (-2.94, 1.04, 0.60, 0.07)):
            m.box([1.80 + thick / 2, 1.38 - high / 2, z], [thick, high, long], "enamel", bevel=0.028 if thick > 0.1 else 0.018)
            face = [[1.80 + thick, 1.38 - high, z + long / 2], [1.80 + thick, 1.38 - high, z - long / 2], [1.80 + thick, 1.38, z - long / 2], [1.80 + thick, 1.38, z + long / 2]]
            m.outline(face, 0.07, 0.30, 0.018)
            with m.baked():
                m.box([1.83 + thick, 1.30, z], [0.05, 0.07, 0.20], "gun")
            with m.only(0, 1), m.same(f"flap {long}"):
                m.box([1.81, 1.32 - high, z], [0.03, 0.20, long * 0.98], "rubber")
        m.box([1.87, 1.43, -0.30], [0.12, 0.12, 6.4], "team", bevel=0.02)
        # Boxes along the track guards, behind the turret's reach.
        with m.only(0, 2):
            m.box([1.62, 1.66, -2.55], [0.40, 0.22, 1.30], "pale", bevel=0.03)
        m.gap([[1.42, 1.774, -2.12], [1.82, 1.774, -2.12]], [0, 1, 0], 0.03)
        m.gap([[1.42, 1.774, -2.92], [1.82, 1.774, -2.92]], [0, 1, 0], 0.03)
        with m.only(0, 1):
            m.box([1.50, 1.06, 3.88], [0.62, 0.05, 0.46], "shadow", bottom=True, bevel=0.015)
            m.box([1.50, 0.86, 4.08], [0.60, 0.40, 0.04], "rubber", bottom=True)
        parts.lamp(m, 1.36, 1.35, 3.40, 0.10)
        parts.guard(m, 1.36, 1.35, 3.43)
        with m.only(0, 1):
            m.hose([[0.82, 0.86, 3.84], [0.82, 0.80, 4.02], [0.82, 0.92, 4.05], [0.82, 0.99, 3.95]], 0.045, "gun", 7)
        m.box([1.10, 1.32, -3.74], [0.66, 0.30, 0.10], "gun", bottom=True, bevel=0.02)
        d.louvres(m, [[1.40, 1.19, -3.79], [0.80, 1.19, -3.79], [0.80, 1.45, -3.79], [1.40, 1.45, -3.79]], count=5, frame=0, material="gun")
        parts.lamp(m, 1.55, 1.36, -3.74, 0.07, "tail", -1, "red")
        d.cable(m, [[1.42, 1.62, -1.62], [1.52, 1.63, -0.9], [1.54, 1.63, 0.2], [1.50, 1.63, 1.1], [1.40, 1.61, 1.75]])
    # The hull.
    m.box([0, 0.74, -0.1], [2.36, 0.66, 6.7], "dark", bottom=True)
    b0, b1, b2, b3 = [(-1.80, 1.02, -3.72), (1.80, 1.02, -3.72), (1.70, 1.58, -3.66), (-1.70, 1.58, -3.66)]
    f0, f1, f2, f3 = [(-1.80, 1.02, 3.98), (1.80, 1.02, 3.98), (1.70, 1.58, 2.30), (-1.70, 1.58, 2.30)]
    m.solid([[f0, f1, f2, f3], [b1, b0, b3, b2], [f1, b1, b2, f2], [b0, f0, f3, b3], [f3, f2, b2, b3]], "enamel", bevel=0.05)
    nose = [[-1.18, 0.46, 3.48], [1.18, 0.46, 3.48], [1.80, 1.02, 3.98], [-1.80, 1.02, 3.98]]
    m.face(nose, "enamel")
    m.weld([[-1.72, 1.05, 3.98], [1.72, 1.05, 3.98]], 0.022)
    # Blocks on the front plate, with room for the lamps at both ends.
    front = [[-1.10, 1.085, 3.80], [1.10, 1.085, 3.80], [1.22, 1.555, 2.38], [-1.22, 1.555, 2.38]]
    with m.only(0, 1):
        d.tiles(m, front, 4, 2, 0.05, 0.075, bevel=0.022, skip=((1, 1), (2, 1)))
    # The driver: hatch, windows, and a splash guard around it.
    d.hatch(m, 0.0, 1.60, 1.86, 0.29, scopes=3)
    m.weld([[-0.72, 1.60, 1.4], [-0.60, 1.60, 2.28], [0.60, 1.60, 2.28], [0.72, 1.60, 1.4]], 0.03, "enamel")
    # The engine deck.
    with m.only(0, 2):
        m.box([0, 1.61, -2.78], [2.64, 0.09, 1.66], "pale", bevel=0.025)
    deck = [[-1.32, 1.655, -1.95], [1.32, 1.655, -1.95], [1.32, 1.655, -3.61], [-1.32, 1.655, -3.61]]
    m.gap([d.on(deck, 0.5, 0), d.on(deck, 0.5, 1)], [0, 1, 0], 0.035)
    m.outline(deck, 0.06, 0.28)
    for x in (-0.70, 0.70):
        with m.same("fan"):
            with m.only(0, 2):
                m.lathe([x, 1.65, -3.00], [(0.52, 0), (0.52, 0.07), (0.44, 0.075), (0.43, 0.02)], ["enamel", "gun", "dark"], 20, cap="black")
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
    m.box([0, 2.49, -1.92], [2.06, 0.08, 0.74], "team", bevel=0.025)
    m.gap([[0, 2.54, -1.56], [0, 2.54, -2.28]], [0, 1, 0], 0.03)
    m.row([-0.95, 2.53, -1.62], [0.95, 2.53, -1.62], [0, 1, 0], 0.19)
    m.row([-0.95, 2.53, -2.22], [0.95, 2.53, -2.22], [0, 1, 0], 0.19)
    m.gap([[-0.98, 2.462, -1.38], [0.98, 2.462, -1.38]], [0, 1, 0], 0.035)
    m.gap([[0.0, 2.462, -1.38], [0.0, 2.462, 0.95]], [0, 1, 0], 0.03)
    d.hatch(m, 0.56, 2.46, -0.76, 0.31, scopes=5)
    d.hatch(m, -0.60, 2.46, -0.90, 0.28, scopes=0)
    with m.only(0, 2):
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
    pipe = [(2.40, 0.23), (2.62, 0.23), (2.66, 0.185), (3.55, 0.165), (3.57, 0.18), (3.63, 0.18), (3.65, 0.155), (4.45, 0.150), (4.50, 0.20), (5.10, 0.20), (5.15, 0.145), (5.85, 0.138), (5.87, 0.155), (5.93, 0.155), (5.95, 0.132), (6.60, 0.125)]
    ring = lambda r, z, n: [[r * np.cos(t), 2.05 + r * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    with m.only(0, 1):
        m.loft([ring(r, z, 14) for z, r in pipe], "plain", coarse=None)
    with m.only(2, 3):
        m.loft([ring(r, z, 6) for z, r in ((2.40, 0.23), (3.60, 0.17), (4.45, 0.15), (4.50, 0.20), (5.10, 0.20), (5.15, 0.14), (6.60, 0.125))], "plain", coarse=(range(7), range(7)))
    m.tube([0, 2.05, 6.58], [0, 2.05, 7.16], 0.150, "gun", 14, bevel=0.02)
    m.disc([0, 2.05, 7.166], [0, 0, 1], 0.085, "black", 10)
    with m.baked():
        for z in (6.72, 6.86, 7.0):
            m.tube([-0.17, 2.05, z], [0.17, 2.05, z], 0.045, "black", 10)
    m.part = 0
    for side in (-1, 1):
        m.write("214", [side * 1.45, 2.2, -1.75], [side, 0.5, 0], [0, 1, 0], 0.36)
    return m


MODELS = {"panther": (panther, "units")}
