"""The special units of the countries."""
import numpy as np

from shapes import Fine
import parts


def panther():
    """Germany's tank: low and angular, a long 130 mm gun, and small launchers around the turret that shoot down missiles."""
    m = Fine(1024, 21)
    for side in (-1, 1):
        parts.tracks(m, side * 1.50, [2.55, 1.70, 0.85, 0.0, -0.85, -1.70, -2.55], 0.36, 0.58, front=(3.36, 0.70), back=(-3.42, 0.66), ends=0.33, returns=0)
    for side in m.both("skirt"):
        # Heavy plates in front, thin ones behind, each with its own gap.
        for n, (z, long, high) in enumerate([(2.86, 1.20, 0.74), (1.64, 1.14, 0.74), (0.46, 1.10, 0.66), (-0.68, 1.10, 0.60), (-1.82, 1.10, 0.60), (-2.94, 1.04, 0.60)]):
            thick = 0.12 if n < 2 else 0.05
            m.box([side * (1.82 + thick / 2), 1.36 - high / 2, z], [thick, high, long], "enamel", bottom=True, bevel=0.022)
        m.box([side * 1.86, 1.42, -0.30], [0.10, 0.13, 6.3], "team", bottom=True, bevel=0.02)
    # The hull: a belly between the tracks, sponsons over them, and a long flat front.
    m.box([0, 0.74, -0.1], [2.36, 0.66, 6.7], "dark", bottom=True)
    a, b, c, d = [(-1.80, 1.02, -3.72), (1.80, 1.02, -3.72), (1.70, 1.58, -3.66), (-1.70, 1.58, -3.66)]
    e, f, g, h = [(-1.80, 1.02, 3.98), (1.80, 1.02, 3.98), (1.70, 1.58, 2.30), (-1.70, 1.58, 2.30)]
    m.solid([[e, f, g, h], [b, a, d, c], [f, b, c, g], [a, e, h, d], [h, g, c, d]], "enamel", bevel=0.05)
    m.face([[-1.18, 0.46, 3.48], [1.18, 0.46, 3.48], [1.80, 1.02, 3.98], [-1.80, 1.02, 3.98]], "enamel")
    for side in (-1, 1):
        with m.only(0, 2), m.same("fender"):
            m.box([side * 1.50, 1.06, 3.86], [0.60, 0.05, 0.42], "shadow", bottom=True)
            m.box([side * 1.50, 0.86, 4.05], [0.58, 0.40, 0.04], "rubber", bottom=True)
        parts.lamp(m, side * 1.30, 1.31, 3.52, 0.10)
        parts.guard(m, side * 1.30, 1.31, 3.55)
        # Hooks and spare links on the front plate.
        with m.only(0, 1), m.same("hook"):
            m.hose([[side * 0.82, 0.86, 3.84], [side * 0.82, 0.80, 4.02], [side * 0.82, 0.92, 4.05], [side * 0.82, 0.99, 3.95]], 0.035, "gun", 6)
        with m.only(0, 1), m.same("links"):
            for n in range(3):
                m.place(side * 0.62 - 0.32 + n * 0.32, 1.36, 3.02, 0, 0.33)
                m.box([0, 0, 0], [0.28, 0.07, 0.24], "gun", bevel=0.015)
            m.place()
    # The driver's hatch with its periscopes, the engine deck with fans and grilles, and the exhausts.
    parts.hatch(m, 0.62, 1.58, 1.98, 0.29)
    with m.only(0, 1), m.same("periscopes"):
        for x in (0.42, 0.62, 0.82):
            m.box([x, 1.63, 2.30], [0.15, 0.09, 0.10], "gun", bevel=0.012)
    with m.only(0, 2):
        m.box([0, 1.60, -2.75], [2.9, 0.07, 1.62], "pale", bevel=0.02)
    for side in (-1, 1):
        with m.same("fan"):
            with m.only(0, 2):
                m.lathe([side * 0.72, 1.62, -2.78], [(0.56, 0), (0.56, 0.055), (0.47, 0.06), (0.46, 0.02)], ["pale", "pale", "dark"], 18, cap="mesh")
            with m.only(0):
                m.tube([side * 0.72 - 0.45, 1.68, -2.78], [side * 0.72 + 0.45, 1.68, -2.78], 0.018, "gun", 4, ends=False)
                m.tube([side * 0.72, 1.68, -3.23], [side * 0.72, 1.68, -2.33], 0.018, "gun", 4, ends=False)
        m.box([side * 1.10, 1.32, -3.74], [0.62, 0.28, 0.08], "grille", bottom=True)
        parts.lamp(m, side * 1.55, 1.36, -3.72, 0.06, "tail", -1, "red")
        parts.cable(m, [[side * 1.42, 1.60, -1.55], [side * 1.50, 1.62, -0.4], [side * 1.46, 1.61, 0.9], [side * 1.40, 1.60, 1.75]], 0.025)
    m.part = 1
    # The turret: a wedge in front, a long back, everything flat and slanted.
    low = [(0.62, 2.10), (1.50, 0.75), (1.66, -0.9), (1.44, -2.35), (-1.44, -2.35), (-1.66, -0.9), (-1.50, 0.75), (-0.62, 2.10)]
    waist = [(0.66, 2.46), (1.66, 0.72), (1.82, -0.95), (1.58, -2.50), (-1.58, -2.50), (-1.82, -0.95), (-1.66, 0.72), (-0.66, 2.46)]
    roof = [(0.44, 1.10), (1.16, 0.28), (1.34, -0.95), (1.24, -2.36), (-1.24, -2.36), (-1.34, -0.95), (-1.16, 0.28), (-0.44, 1.10)]
    m.slab(low, 1.62, 1.90, "shadow", high=waist)
    m.slab(waist, 1.90, 2.46, "enamel", "enamel", high=roof, bevel=0.045)
    m.box([0, 2.49, -1.55], [1.7, 0.06, 1.0], "team", bevel=0.02)
    # The basket at the back with rolls and boxes.
    with m.only(0, 1):
        for y in (1.80, 2.08, 2.34):
            parts.handrail(m, [[-1.42, y, -2.50], [-1.42, y, -3.02], [1.42, y, -3.02], [1.42, y, -2.50]], 0, 0.018, "basket", False)
        for x in (-1.42, -0.7, 0, 0.7, 1.42):
            m.tube([x, 1.80, -3.02], [x, 2.34, -3.02], 0.016, "gun", 4, False, ends=False)
    m.box([0, 1.95, -2.75], [2.7, 0.26, 0.44], "dark", "mesh", bottom=True)
    parts.roll(m, [-1.25, 2.20, -2.74], [0.05, 2.20, -2.74], 0.14)
    m.box([0.74, 2.17, -2.74], [0.95, 0.24, 0.36], "pale", bevel=0.03)
    # Its protection: four launchers and four flat eyes.
    for x, z, a in ((1.12, 0.62, 0.7), (-1.12, 0.62, -0.7), (1.24, -2.02, 2.3), (-1.24, -2.02, -2.3)):
        with m.same("shield"):
            m.place(x, 2.42, z, a, 0)
            m.box([0, 0.11, 0], [0.46, 0.20, 0.34], "gun", bevel=0.025)
            m.box([0, 0.07, 0.20], [0.30, 0.14, 0.05], "blue_glow")
            m.place(x, 2.42, z, a, 0.85)
            for dx in (-0.12, 0.12):
                m.tube([dx, 0.05, -0.06], [dx, 0.42, -0.06], 0.082, "gun", 10)
                with m.only(0, 1):
                    m.disc([dx, 0.425, -0.06], [0, 1, 0], 0.06, "black", 8)
        m.place()
    for side in (-1, 1):
        parts.smoke_launchers(m, side * 1.62, 2.02, 0.10, side)
        parts.aerial(m, side * 1.10, 2.46, -2.15, 1.9, (side * 0.06, -0.16))
    # Two hatches, the gunner's eye, the commander's eye on its mast, and a gun that is worked from inside.
    parts.hatch(m, 0.52, 2.46, -0.72, 0.31, "roof hatch")
    parts.hatch(m, -0.58, 2.46, -0.86, 0.27, "loader")
    with m.only(0, 2):
        m.box([0.62, 2.58, 0.34], [0.36, 0.26, 0.44], "enamel", bevel=0.03)
        m.box([0.62, 2.59, 0.57], [0.24, 0.15, 0.02], "lens")
        m.lathe([-0.55, 2.46, -0.18], [(0.17, 0), (0.17, 0.10), (0.13, 0.14), (0.13, 0.34), (0.15, 0.36), (0.13, 0.52)], ["gun", "gun", "enamel"], 12, cap="enamel")
        m.box([-0.55, 2.84, -0.05], [0.16, 0.14, 0.04], "lens")
    m.place(0.52, 2.80, -0.36)
    parts.machine_gun(m, 0, 0, 0, 1.1)
    m.place()
    # The mantlet and the gun.
    m.box([0, 2.03, 2.22], [0.92, 0.46, 0.62], "enamel", bottom=True, taper=(0.86, 0.72), bevel=0.05)
    m.part = 2
    m.tube([0, 2.04, 2.4], [0, 2.04, 7.02], 0.105, "gun", 14, thin=0.092, ends=False)
    m.tube([0, 2.04, 2.45], [0, 2.04, 3.25], 0.19, "enamel", 14, thin=0.155)
    m.tube([0, 2.04, 3.25], [0, 2.04, 4.55], 0.135, "plain", 14)
    m.tube([0, 2.04, 4.55], [0, 2.04, 5.05], 0.175, "plain", 14)
    m.tube([0, 2.04, 5.05], [0, 2.04, 6.45], 0.122, "plain", 14)
    m.tube([0, 2.04, 6.72], [0, 2.04, 7.16], 0.135, "gun", 14)
    m.disc([0, 2.04, 7.166], [0, 0, 1], 0.075, "black", 10)
    with m.only(0, 1):
        m.box([0, 2.20, 6.92], [0.10, 0.08, 0.12], "gun", bevel=0.015)
    m.part = 0
    for side in (-1, 1):
        m.write("214", [side * 1.7, 2.17, -1.3], [side, 0.5, 0], [0, 1, 0], 0.34)
    return m


def plate(m, x0, x1, outline, material, bevel=0.0):
    """A standing plate from x0 to x1 (x1 is larger). outline: its corners [(z, y), ...], against the clock as seen from the left side of the model."""
    low, high = [[x0, y, z] for z, y in outline], [[x1, y, z] for z, y in outline]
    count = len(outline)
    m.solid([low, high[::-1]] + [[low[n], high[n], high[(n + 1) % count], low[(n + 1) % count]] for n in range(count)], material, bevel)


def furnace():
    """Russia: a big armoured box with 24 short tubes, lifted by a frame on the hull of an old tank. It has to come close, and then nothing in cover is safe."""
    m = Fine(1024, 27)
    for side in (-1, 1):
        parts.tracks(m, side * 1.46, [2.50, 1.67, 0.84, 0.0, -0.83, -1.66, -2.48], 0.37, 0.58, front=(3.24, 0.72), back=(-3.24, 0.68), ends=0.33)
    for side in m.both("skirt"):
        for n, z in enumerate((2.72, 1.62, 0.52, -0.58, -1.68, -2.78)):
            m.box([1.80, 1.02, z], [0.06, 0.56 if n else 0.44, 1.05], "enamel", bottom=True)
        # Blocks that burst outwards against the tanks' shells, on the front half, and stowage on the rear half.
        with m.only(0, 1):
            for n in range(5):
                with m.same("side block"):
                    m.box([1.87, 1.05, 2.78 - n * 0.56], [0.10, 0.34, 0.48], "pale", bottom=True)
        m.box([1.80, 1.36, -0.05], [0.12, 0.12, 6.5], "team", bottom=True, bevel=0.02)
        m.box([1.56, 1.59, -2.05], [0.44, 0.24, 1.10], "pale", bevel=0.03)
        with m.only(0, 1):
            for z in (-2.35, -1.75):
                m.box([1.79, 1.60, z], [0.03, 0.10, 0.07], "gun", bottom=True)
        # The exhaust with its rusty guard comes out over the track.
        m.box([1.66, 1.58, -2.98], [0.30, 0.22, 0.62], "rust", bevel=0.03)
        with m.only(0, 2):
            m.box([1.82, 1.58, -2.98], [0.04, 0.15, 0.50], "black", bottom=True)
    # The hull: a belly between the tracks, sponsons over them, and a sloping front.
    m.box([0, 0.74, -0.1], [2.34, 0.66, 6.4], "dark", bottom=True)
    a, b, c, d = [(-1.77, 1.02, -3.55), (1.77, 1.02, -3.55), (1.70, 1.48, -3.48), (-1.70, 1.48, -3.48)]
    e, f, g, h = [(-1.77, 1.02, 3.72), (1.77, 1.02, 3.72), (1.70, 1.48, 2.30), (-1.70, 1.48, 2.30)]
    m.solid([[e, f, g, h], [b, a, d, c], [f, b, c, g], [a, e, h, d], [h, g, c, d]], "enamel", bevel=0.045)
    m.face([[-1.17, 0.46, 3.30], [1.17, 0.46, 3.30], [1.77, 1.02, 3.72], [-1.77, 1.02, 3.72]], "enamel")
    slope = np.arctan2(0.46, 1.42)
    with m.only(0, 1):
        for row, z in enumerate((3.02, 2.56)):
            for n in range(5):
                with m.same("front block"):
                    m.place((n - 2) * 0.47, 1.48 - (z - 2.30) * 0.324, z, 0, slope)
                    m.box([0, 0.05, 0], [0.43, 0.10, 0.42], "pale", taper=(0.92, 0.92))
        m.place()
    with m.only(2, 3):
        m.place(0, 1.48 - 0.49 * 0.324, 2.79, 0, slope)
        m.box([0, 0.05, 0], [2.30, 0.10, 0.88], "pale")
        m.place()
    for side in (-1, 1):
        parts.lamp(m, side * 1.42, 1.36, 3.18, 0.12)
        parts.guard(m, side * 1.42, 1.36, 3.21, 0.34, 0.32)
        with m.only(0, 2), m.same("mudguard"):
            m.box([side * 1.46, 1.06, 3.70], [0.60, 0.05, 0.36], "shadow", bottom=True)
            m.box([side * 1.46, 0.88, 3.88], [0.58, 0.36, 0.04], "rubber", bottom=True)
        with m.only(0, 1), m.same("hook"):
            m.hose([[side * 0.80, 0.84, 3.58], [side * 0.80, 0.78, 3.76], [side * 0.80, 0.90, 3.79], [side * 0.80, 0.97, 3.69]], 0.035, "gun", 6)
        parts.lamp(m, side * 1.55, 1.28, -3.56, 0.06, "tail", -1, "red")
        parts.cable(m, [[side * 1.40, 1.50, 2.1], [side * 1.50, 1.51, 1.4], [side * 1.50, 1.51, 0.5], [side * 1.42, 1.50, -0.3]], 0.03)
    # The crew of three sits in front of the turntable.
    parts.hatch(m, -0.62, 1.48, 1.72, 0.31)
    parts.hatch(m, 0.62, 1.48, 1.72, 0.31)
    with m.only(0, 1), m.same("periscopes"):
        for x in (-0.82, -0.62, -0.42, 0.42, 0.62, 0.82):
            m.box([x, 1.53, 2.12], [0.15, 0.10, 0.10], "gun")
    # The engine deck, and two drums of fuel across the back.
    with m.only(0, 2):
        m.box([0, 1.50, -2.86], [2.5, 0.07, 1.10], "pale", bevel=0.02)
    for side in (-1, 1):
        with m.only(0, 2), m.same("vent"):
            m.box([side * 0.62, 1.55, -2.86], [1.02, 0.05, 0.86], "gun", "grille")
        with m.only(0), m.same("vent bars"):
            for x in (0.34, 0.62, 0.90):
                m.box([side * x, 1.59, -2.86], [0.05, 0.04, 0.88], "pale")
        with m.same("drum"):
            m.tube([side * 0.80 - 0.70, 1.18, -3.86], [side * 0.80 + 0.70, 1.18, -3.86], 0.31, "plain", 14)
            with m.only(0, 1):
                for x in (-0.36, 0.36):
                    m.tube([side * 0.80 + x - 0.04, 1.18, -3.86], [side * 0.80 + x + 0.04, 1.18, -3.86], 0.335, "gun", 14, ends=False)
    m.part = 1
    # The turntable and the frame that lifts the box: two cheeks with a trunnion, and two rams.
    m.lathe([0, 1.46, -0.9], [(1.36, 0), (1.36, 0.10), (1.24, 0.12), (1.24, 0.24)], ["gun", "shadow"], 20, cap="shadow")
    m.box([0, 1.76, -0.9], [3.26, 0.16, 1.70], "shadow", bottom=True, bevel=0.03)
    y, z, tilt = 2.98, -0.95, -0.24
    up = lambda x, h, l: np.array([x, y + h * np.cos(tilt) - l * np.sin(tilt), z + h * np.sin(tilt) + l * np.cos(tilt)])
    for side in m.both("cheek"):
        plate(m, 1.52, 1.64, [(-0.10, 1.84), (-0.70, 3.24), (-1.20, 3.24), (-1.62, 1.84)], "enamel", 0.03)
        with m.only(0, 1):
            plate(m, 1.635, 1.65, [(-0.54, 2.00), (-0.80, 2.52), (-1.10, 2.52), (-1.28, 2.00)], "black")
        with m.only(0, 2):
            m.tube([1.46, y, z], [1.74, y, z], 0.20, "gun", 12)
            m.tube([1.18, 1.84, 0.02], np.array([1.18, 1.84, 0.02]) * 0.42 + up(1.18, -0.74, 1.30) * 0.58, 0.10, "gun", 8)
            m.tube([1.18, 1.84, 0.02], up(1.18, -0.74, 1.30), 0.055, "steel", 8, ends=False)
    # The box: thick walls, hoops around it, and the tubes look out in front and at the back.
    m.place(0, y, z, 0, tilt)
    m.box([0, 0, -0.10], [2.84, 1.46, 2.90], "enamel", bottom=True, bevel=0.05)
    m.box([0, 0.75, -0.10], [2.30, 0.07, 1.90], "team", bevel=0.02)
    for l in (-1.42, 1.22):
        m.box([0, 0, l], [3.00, 1.62, 0.26], "enamel", bottom=True, bevel=0.04)
    with m.only(0, 1):
        for x in (-0.76, 0, 0.76):
            m.box([x, 0.79, -0.10], [0.09, 0.05, 2.30], "pale", bevel=0.015)
        for side in m.both("box side"):
            for l in (-0.72, -0.10, 0.52):
                m.box([1.45, 0, l], [0.07, 1.34, 0.09], "pale")
            m.hose([[1.44, 0.30, 0.72], [1.52, 0.30, 0.72], [1.52, 0.30, 0.98], [1.44, 0.30, 0.98]], 0.02, "gun", 4)
    for face, high in ((1.351, 1), (-1.551, -1)):
        m.box([0, 0, face - high * 0.02], [2.74, 1.38, 0.05], "black", bottom=True)
    tubes = [((i - 3.5) * 0.342, (j - 1) * 0.450) for j in range(3) for i in range(8)]
    circle = lambda x, h, l, r, n=10: [[x + r * np.cos(t), h + r * np.sin(t), l] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    for x, h in tubes:
        with m.same("tube"):
            with m.only(0):
                m.sheet([circle(x, h, 1.35, 0.160), circle(x, h, 1.74, 0.160), circle(x, h, 1.76, 0.150), circle(x, h, 1.76, 0.128), circle(x, h, 1.46, 0.122)], "steel", True, 40)
                m.disc([x, h, 1.47], [0, 0, 1], 0.125, "black", 10)
                # The blunt nose of the rocket, deep inside.
                m.sheet([circle(x, h, 1.48, 0.095, 8), circle(x, h, 1.58, 0.075, 8), circle(x, h, 1.62, 0.02, 8)], "brass", True, 60)
            with m.only(1):
                m.sheet([circle(x, h, 1.35, 0.160, 7), circle(x, h, 1.76, 0.160, 7), circle(x, h, 1.76, 0.125, 7), circle(x, h, 1.56, 0.120, 7)], "steel", True, 40)
                m.disc([x, h, 1.56], [0, 0, 1], 0.12, "black", 7)
            with m.only(2):
                m.sheet([circle(x, h, 1.35, 0.160, 5), circle(x, h, 1.76, 0.160, 5)], "steel", True, 60)
                m.disc([x, h, 1.76], [0, 0, 1], 0.12, "black", 5)
            with m.only(0, 2):
                m.disc([x, h, -1.59], [0, 0, -1], 0.165, "shadow", 8)
    with m.only(3):
        m.box([0, 0, 1.55], [2.70, 1.36, 0.42], "gun", bottom=True, skip="zZ")
        m.face([[-1.35, -0.68, 1.76], [1.35, -0.68, 1.76], [1.35, 0.68, 1.76], [-1.35, 0.68, 1.76]], "black")
    # The eye that aims it sits on the left side of the box.
    with m.only(0, 2):
        m.box([-1.10, 0.92, 0.80], [0.42, 0.34, 0.56], "pale", bevel=0.04)
        m.box([-1.10, 0.93, 1.09], [0.30, 0.20, 0.03], "lens")
    m.place()
    for side in (-1, 1):
        parts.smoke_launchers(m, side * 1.52, 1.90, -0.30, side)
    parts.aerial(m, 1.42, 1.84, -1.62, 2.7, (0.05, -0.12))
    m.part = 0
    return m


def pane(m, corners, material, left=0.08, right=0.08, low=0.15, high=0.12, out=0.012):
    """A window on a flat wall. corners: of the wall, against the clock from outside, from its lower left. The rest: how much wall stays around it."""
    a, b, c, d = np.asarray(corners, float)
    normal = np.cross(b - a, d - a)
    at = lambda u, v: (a * (1 - u) + b * u) * (1 - v) + (d * (1 - u) + c * u) * v + normal / np.linalg.norm(normal) * out
    m.face([at(left, low), at(1 - right, low), at(1 - right, 1 - high), at(left, 1 - high)], material)


def commando(m, x, y, z, turned=0.0):
    """A soldier with helmet and rifle astride a seat with springs. y: the floor. He looks along +z."""
    m.place(x, y, z, turned)
    round_ = lambda h, a, b, d=0.0, n=8: [[a * np.sin(t), h, d + b * np.cos(t)] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    with m.same("commando"):
        with m.only(0, 2):
            m.box([0, 0.26, -0.04], [0.30, 0.52, 0.56], "gun", taper=(0.8, 0.9))
        with m.only(0, 1):
            m.box([0, 0.82, -0.34], [0.36, 0.52, 0.08], "gun", bottom=True)
        # Hips, vest and shoulders in one skin, then the neck and the helmet with its rim.
        with m.only(0, 2):
            m.sheet([round_(0.50, 0.19, 0.17), round_(0.74, 0.18, 0.14, 0.01), round_(1.02, 0.28, 0.18, 0.03), round_(1.12, 0.22, 0.14, 0.03), round_(1.17, 0.07, 0.07, 0.04)], "shadow", True, 60, coarse=([0, 2, 4], [0, 2, 4, 6, 8]))
        with m.only(0, 1):
            m.sheet([round_(1.14, 0.10, 0.11, 0.06, 7), round_(1.32, 0.12, 0.13, 0.06, 7)], "dark", True, 60)
            m.box([0, 1.31, 0.175], [0.17, 0.07, 0.05], "lens")
            m.box([0, 0.88, 0.19], [0.30, 0.24, 0.10], "canvas", bottom=True)
        with m.only(0, 2):
            m.sheet([round_(1.29, 0.175, 0.20, 0.05), round_(1.36, 0.165, 0.185, 0.04), round_(1.46, 0.11, 0.12, 0.03), round_(1.49, 0.01, 0.01, 0.03)], "pale", True, 60, coarse=([0, 2, 3], [0, 2, 4, 6, 8]))
        with m.only(3):
            m.box([0, 0.72, 0.06], [0.54, 0.90, 0.44], "shadow", taper=(0.7, 0.6))
            m.box([0, 1.36, 0.05], [0.34, 0.26, 0.38], "pale", taper=(0.6, 0.6))
        with m.only(0, 1):
            for side in (-1, 1):
                m.hose([[side * 0.12, 0.56, 0.04], [side * 0.24, 0.60, 0.42], [side * 0.25, 0.08, 0.40]], 0.085, "shadow", 5)
            with m.only(0):
                for side in (-1, 1):
                    m.box([side * 0.25, 0.05, 0.46], [0.12, 0.10, 0.28], "dark")
            with m.only(0):
                m.hose([[-0.25, 1.04, 0.03], [-0.30, 0.80, 0.14], [-0.06, 0.86, 0.42]], 0.06, "shadow", 5)
                m.hose([[0.25, 1.04, 0.03], [0.31, 0.78, 0.06], [0.13, 0.82, 0.26]], 0.06, "shadow", 5)
        with m.only(2):
            m.box([0, 0.60, 0.26], [0.60, 0.16, 0.40], "shadow", bottom=True)
        with m.only(1, 2):
            m.box([0, 0.90, 0.16], [0.66, 0.14, 0.30], "shadow", bottom=True)
        # The rifle lies across his chest.
        with m.only(0, 2):
            m.tube([0.20, 0.76, 0.12], [-0.22, 0.98, 0.62], 0.038, "gun", 5)
        with m.only(0):
            m.tube([0.22, 0.75, 0.10], [0.08, 0.83, 0.27], 0.06, "gun", 5)
            m.box([0.02, 0.76, 0.32], [0.05, 0.17, 0.06], "gun", bottom=True)
    m.place()


def outboard(m, x, y, z):
    """A big outboard engine: a rounded cowling, its leg, and the propeller."""
    with m.same("outboard"):
        ring = lambda d, wide, high, up: parts.section(parts.oval(wide, high, 10, 3.0), z + d, x, y + up)
        with m.only(0, 2):
            m.loft([ring(-0.42, 0.10, 0.12, 0.42), ring(-0.36, 0.21, 0.27, 0.44), ring(-0.05, 0.25, 0.33, 0.44), ring(0.22, 0.23, 0.28, 0.38), ring(0.30, 0.14, 0.16, 0.34)], "dark", crease=50)
        with m.only(3):
            m.box([x, y + 0.42, z - 0.06], [0.48, 0.66, 0.66], "dark", taper=(0.8, 0.9))
        m.box([x, y + 0.80, z - 0.10], [0.26, 0.05, 0.42], "pale", bevel=0.015)
        m.box([x, y - 0.22, z - 0.06], [0.20, 0.74, 0.34], "gun", bottom=True, taper=(1.3, 1.2))
        with m.only(0, 1):
            m.box([x, y - 0.32, z - 0.14], [0.36, 0.03, 0.56], "gun", bottom=True)
            with m.only(0):
                m.sheet([ring(-0.36, 0.215, 0.05, 0.30), ring(0.22, 0.235, 0.05, 0.28)], "steel", True)
            m.box([x, y + 0.12, z + 0.26], [0.32, 0.34, 0.20], "gun", bottom=True)


def sea_tigers():
    """North Korea: a flat fast boat with a rubber collar, three big engines, a gun in the bow, and six commandos on their seats."""
    m = Fine(1024, 28)
    # Along the hull: z, half the width of the deck and its height, the same for the chine, the keel, and the floor.
    rows = np.array([(-4.55, 1.50, 1.05, 1.34, 0.40, -0.16, 0.56), (-1.45, 1.56, 1.08, 1.40, 0.42, -0.24, 0.56), (-1.44, 1.56, 1.08, 1.40, 0.42, -0.24, 1.06),
                     (0.60, 1.55, 1.12, 1.32, 0.48, -0.25, 1.10), (1.90, 1.40, 1.20, 1.08, 0.60, -0.22, 1.18), (3.10, 1.12, 1.31, 0.74, 0.76, -0.10, 1.29),
                     (4.20, 0.74, 1.44, 0.40, 1.00, 0.16, 1.42), (5.10, 0.34, 1.56, 0.14, 1.27, 0.62, 1.54), (5.55, 0.10, 1.62, 0.04, 1.42, 1.05, 1.60)])
    skin = lambda pick, material, coarse=None, crease=30: m.sheet([pick(*row) for row in rows], material, False, crease, coarse=coarse or ([0, 1, 2, 3, 5, 6, 7, 8], range(len(pick(*rows[0])))))
    skin(lambda z, w, h, c, e, k, f: [(-c, e, z), (0, k, z), (c, e, z)], "shadow")
    for side in m.both("hull side"):
        skin(lambda z, w, h, c, e, k, f: [(c, e, z), (c + 0.10, e + 0.05, z), (c + 0.03 + (w - c) * 0.3, e + 0.13, z), (w, h, z)], "enamel", crease=20)
        skin(lambda z, w, h, c, e, k, f: [(w, h, z), (max(w - 0.22, w * 0.3), h, z), (max(w - 0.24, w * 0.3), f, z)], "enamel", crease=20)
        # The collar: a thick rubber tube around the deck, with a band in the colours of the side.
        way = lambda *places: [(np.interp(z, rows[:, 0], rows[:, 1]) + 0.05, np.interp(z, rows[:, 0], rows[:, 2]) + 0.02, z) for z in places]
        m.hose(way(-4.94, -0.20), 0.21, "shadow", 8)
        m.hose(way(-0.20, 0.60, 1.30), 0.215, "team", 8)
        m.hose(way(1.30, 1.90, 2.50, 3.10, 4.20, 5.10) + [(0.06, 1.66, 5.72)], 0.21, "shadow", 8)
        with m.only(0, 2):
            m.loft([parts.section(parts.oval(r, r, 8), z, *way(-4.94)[0][:2]) for z, r in ((-5.22, 0.06), (-5.12, 0.16), (-4.94, 0.21))], "shadow")
        with m.only(0, 1):
            for a, b in ((-4.3, -4.2), (-2.2, -2.1)):
                m.hose([(1.55, 1.08, a), (1.55, 1.08, b)], 0.225, "gun", 8)
    with m.only(0, 2):
        m.lathe([0, 1.34, 5.66], [(0.05, -0.10), (0.18, 0.10), (0.225, 0.32), (0.18, 0.48), (0.0, 0.54)], "shadow", 12)
    m.face([(-1.32, 0.575, -1.46), (1.32, 0.575, -1.46), (1.28, 0.575, -4.50), (-1.28, 0.575, -4.50)], "antiskid")
    skin(lambda z, w, h, c, e, k, f: [(max(w - 0.2, w * 0.4), f + 0.01, z), (min(0.2 - w, -w * 0.4), f + 0.01, z)], "antiskid", (range(2, 9), range(2)))
    m.face([(-1.34, 0.57, -1.445), (-1.34, 1.07, -1.445), (1.34, 1.07, -1.445), (1.34, 0.57, -1.445)], "enamel")
    m.box([0, 0.72, -4.56], [2.80, 0.66, 0.12], "enamel", bottom=True)
    # The fore deck is clean and carries the colours of the side.
    fore = [(1.10, 1.95), (0.86, 3.10), (0.50, 4.20), (0.14, 5.05)]
    height = lambda z: np.interp(z, rows[:, 0], rows[:, 6]) + 0.03
    m.sheet([[(x, height(z), z), (-x, height(z), z)] for x, z in fore], "team", coarse=(range(4), range(2)))
    # The wheelhouse: a low wedge, a wide raked windscreen, and a roof on posts.
    low = [(0.84, 1.78), (1.16, 1.20), (1.16, -1.10), (-1.16, -1.10), (-1.16, 1.20), (-0.84, 1.78)]
    waist = [(0.74, 1.42), (1.06, 0.94), (1.10, -1.10), (-1.10, -1.10), (-1.06, 0.94), (-0.74, 1.42)]
    high = [(0.58, 0.62), (0.86, 0.34), (0.92, -0.72), (-0.92, -0.72), (-0.86, 0.34), (-0.58, 0.62)]
    m.slab(low, 1.08, 1.62, "enamel", high=waist, bevel=0.04)
    m.slab(waist, 1.62, 2.16, "enamel", high=high)
    for n in range(6):
        (a, b), (c, d) = (waist[n], waist[(n + 1) % 6]), (high[n], high[(n + 1) % 6])
        pane(m, [[a[0], 1.62, a[1]], [b[0], 1.62, b[1]], [d[0], 2.16, d[1]], [c[0], 2.16, c[1]]], "black" if n == 2 else "glass", 0.05, 0.05, 0.08, 0.08)
    roof = [(0.68, 0.84), (0.98, 0.48), (1.02, -1.00), (-1.02, -1.00), (-0.98, 0.48), (-0.68, 0.84)]
    m.slab(roof, 2.15, 2.25, "enamel", bottom=True, bevel=0.03)
    m.box([0, 2.27, -0.30], [1.36, 0.05, 1.10], "team", bevel=0.015)
    # A flat radar, an eye and lamps on the roof.
    with m.only(0, 2):
        m.lathe([0, 2.29, -0.55], [(0.32, 0), (0.33, 0.10), (0.24, 0.18), (0.0, 0.21)], "pale", 12)
        m.lathe([0.55, 2.25, 0.30], [(0.12, 0), (0.12, 0.06), (0.15, 0.10), (0.15, 0.22), (0.0, 0.32)], "gun", 10)
        m.box([-0.50, 2.32, 0.46], [0.46, 0.12, 0.10], "white_lamp", "gun")
    for side in (-1, 1):
        parts.aerial(m, side * 0.90, 2.22, -0.88, 1.7)
    # The men: two at each step of the cockpit.
    for z in (-1.98, -2.86, -3.74):
        for side in (-1, 1):
            commando(m, side * 0.62, 0.57, z)
    for x in (-0.84, 0, 0.84):
        outboard(m, x, 0.98, -4.98)
    with m.only(0):
        for x in (-0.84, 0, 0.84):
            m.hose([[x, 1.10, -4.70], [x * 0.8, 1.02, -4.45], [x * 0.6, 0.62, -4.40]], 0.035, "rubber", 5)
        parts.handrail(m, [[-0.50, 1.44, 4.15], [-0.20, 1.55, 4.90], [0.20, 1.55, 4.90], [0.50, 1.44, 4.15]], 0.26, 0.02, "bow rail")
    with m.only(0, 1):
        m.box([0, 0.72, -3.0], [0.34, 0.28, 0.70], "pale", bevel=0.03)
        m.box([0, 0.72, -2.1], [0.34, 0.28, 0.50], "canvas", bevel=0.03)
    # The bow gun: a pedestal, two slanted shields, and two barrels.
    m.part = 1
    m.lathe([0, 1.18, 2.60], [(0.46, 0), (0.46, 0.12), (0.30, 0.20), (0.24, 0.42)], ["gun", "pale"], 12, cap="gun")
    m.box([0, 1.78, 2.56], [0.46, 0.34, 0.80], "enamel", bottom=True, bevel=0.04)
    for side in m.both("shield"):
        m.solid([[(0.20, 1.46, 3.10), (0.62, 1.46, 2.86), (0.56, 2.18, 2.66), (0.20, 2.18, 2.88)], [(0.62, 1.46, 2.80), (0.20, 1.46, 3.04), (0.20, 2.18, 2.82), (0.56, 2.18, 2.60)],
                 [(0.62, 1.46, 2.86), (0.62, 1.46, 2.80), (0.56, 2.18, 2.60), (0.56, 2.18, 2.66)], [(0.56, 2.18, 2.66), (0.56, 2.18, 2.60), (0.20, 2.18, 2.82), (0.20, 2.18, 2.88)],
                 [(0.20, 1.46, 3.04), (0.20, 1.46, 3.10), (0.20, 2.18, 2.88), (0.20, 2.18, 2.82)]], "enamel")
        with m.only(0, 1):
            m.box([0.34, 1.74, 2.44], [0.22, 0.28, 0.44], "pale", bottom=True, bevel=0.025)
    with m.only(0, 2):
        m.box([0, 2.03, 2.62], [0.20, 0.16, 0.30], "gun", bevel=0.02)
        m.box([0, 2.03, 2.775], [0.13, 0.09, 0.01], "lens")
    m.part = 2
    for x in (-0.10, 0.10):
        m.tube([x, 1.80, 2.90], [x, 1.80, 4.60], 0.045, "gun", 8, thin=0.038)
        with m.only(0, 1):
            m.tube([x, 1.80, 2.92], [x, 1.80, 3.60], 0.075, "dark", 8)
            m.tube([x, 1.80, 4.46], [x, 1.80, 4.68], 0.065, "gun", 8)
            m.disc([x, 1.80, 4.683], [0, 0, 1], 0.035, "black", 6)
    m.part = 0
    return m


def crossing_rig():
    """Egypt: a boat on four large wheels that carries folded road sections. Tanks beside it ride out the Flood on what it lays on the water."""
    m = Fine(1024, 29)
    wells = (2.75, -2.75)
    for z in wells:
        for side in (-1, 1):
            parts.wheel(m, side * 1.44, z, 0.80, 0.58)
    # The hull: flat below, with a bow that rises out of the water, and a notch for each wheel.
    rows = [(-5.10, 1.50, 1.56, 1.10, 1.96), (-4.40, 1.70, 1.72, 0.64, 2.02), (-3.74, 1.70, 1.72, 0.56, 2.02), (-3.73, 1.08, 1.72, 0.56, 2.02), (-1.77, 1.08, 1.72, 0.56, 2.02),
            (-1.76, 1.70, 1.72, 0.56, 2.02), (1.76, 1.70, 1.72, 0.56, 2.02), (1.77, 1.08, 1.72, 0.56, 2.02), (3.73, 1.08, 1.72, 0.58, 2.02), (3.74, 1.70, 1.72, 0.58, 2.02),
            (4.45, 1.58, 1.68, 0.80, 2.08), (5.10, 1.22, 1.46, 1.16, 2.18), (5.55, 0.78, 1.08, 1.56, 2.27), (5.80, 0.42, 0.66, 1.90, 2.32)]
    hull = []
    for z, tub, wide, keel, top in rows:
        half = [(tub * 0.72, keel), (tub, keel + 0.20), (tub, top - 0.24), (wide, top - 0.22), (wide, top)]
        hull.append([(x, y, z) for x, y in half] + [(-x, y, z) for x, y in half[::-1]])
    m.loft(hull, "enamel", crease=30, coarse=(range(len(rows)), range(11)))
    for side in m.both("hull side"):
        for z in wells:
            # The wall around each wheel, with its arch and a rubber lip.
            steps = np.linspace(-0.98, 0.98, 11)
            arch = [0.80 + np.sqrt(max(0, 0.93 ** 2 - min(abs(d), 0.93) ** 2)) for d in steps]
            m.sheet([[[1.705, y if abs(d) < 0.93 else 0.70, z - d] for d, y in zip(steps, arch)], [[1.705, 1.80, z - d] for d in steps]], "enamel", coarse=([0, 1], [0, 2, 4, 5, 6, 8, 10]))
            with m.only(0, 1):
                m.hose([[1.72, y, z - d] for d, y in zip(steps[1:-1], arch[1:-1])], 0.045, "rubber", 5)
        # A rubbing strake along the edge of the deck, and a second one that throws the spray aside.
        edge = [(1.60, 1.90, -5.10), (1.76, 1.95, -4.4), (1.76, 1.95, 3.74), (1.72, 2.01, 4.45), (1.50, 2.11, 5.10), (1.12, 2.20, 5.55), (0.68, 2.25, 5.83)]
        with m.only(0, 2):
            m.hose(edge, 0.075, "rubber", 5)
        with m.only(0, 1):
            m.hose([(1.72, 1.14, 3.76), (1.62, 1.24, 4.45), (1.30, 1.50, 5.06)], 0.05, "shadow", 5)
        # The side float: a long air chamber in straps.
        ring = lambda z, r: [(1.93 + 0.8 * r * x, 1.62 + r * y, z) for x, y in parts.oval(1, 1, 10)]
        with m.only(0, 2):
            m.loft([ring(-1.72, 0.10), ring(-1.60, 0.27), ring(-1.30, 0.32), ring(-0.75, 0.32)], "plain")
            m.loft([ring(0.75, 0.32), ring(1.30, 0.32), ring(1.60, 0.27), ring(1.72, 0.10)], "plain")
        m.loft([ring(-0.75, 0.32), ring(0.75, 0.32)], "team", ends=False)
        with m.only(3):
            m.tube([1.93, 1.62, -1.66], [1.93, 1.62, 1.66], 0.27, "plain", 6)
        with m.only(0):
            for z in (-1.20, -0.75, 0.75, 1.20):
                m.sheet([ring(z - 0.04, 0.335), ring(z + 0.04, 0.335)], "gun", True, 60)
        # Two ducts with propellers under the stern.
        circle = lambda z, r, n=16: [(0.88 + r * np.cos(t), 1.06 + r * np.sin(t), z) for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
        with m.only(0, 2):
            m.sheet([circle(-5.62, 0.50), circle(-5.10, 0.56), circle(-5.06, 0.51), circle(-5.10, 0.47), circle(-5.62, 0.46), circle(-5.62, 0.50)], "plain", True, 45)
        with m.only(3):
            m.sheet([circle(-5.62, 0.50, 8), circle(-5.08, 0.54, 8)], "plain", True, 60)
        m.disc([0.88, 1.06, -5.14], [0, 0, -1], 0.48, "black", 12)
        with m.only(0, 2):
            m.tube([0.88, 1.06, -5.10], [0.88, 1.06, -5.55], 0.11, "steel", 8, thin=0.06)
            for n in range(4):
                t = n * np.pi / 2 + 0.4
                c, s = np.cos(t), np.sin(t)
                at = lambda r, w, d: [0.88 + r * c - w * s, 1.06 + r * s + w * c, -5.38 + d]
                blade = [at(0.09, -0.06, 0.07), at(0.44, -0.16, 0.04), at(0.44, 0.16, -0.04), at(0.09, 0.06, -0.07)]
                m.face(blade, "brass")
                m.face(blade[::-1], "brass")
        with m.only(0, 1):
            m.box([0.88, 1.06, -5.68], [0.04, 0.86, 0.22], "gun", bottom=True)
            m.box([0.88, 1.68, -5.32], [0.20, 0.36, 0.46], "shadow", bottom=True, bevel=0.02)
    # The wheelhouse, with slanted panes all around.
    low = [(0.92, 4.42), (1.50, 3.72), (1.50, 2.18), (-1.50, 2.18), (-1.50, 3.72), (-0.92, 4.42)]
    high = [(0.72, 3.72), (1.22, 3.30), (1.28, 2.30), (-1.28, 2.30), (-1.22, 3.30), (-0.72, 3.72)]
    m.slab(low, 2.03, 2.42, "enamel", high=[(x * 0.99, z) for x, z in low], bevel=0.03)
    m.slab(low, 2.42, 3.22, "enamel", high=high, bevel=0.04)
    for n in range(6):
        (a, b), (c, d) = (low[n], low[(n + 1) % 6]), (high[n], high[(n + 1) % 6])
        if n != 2:
            pane(m, [[a[0], 2.42, a[1]], [b[0], 2.42, b[1]], [d[0], 3.22, d[1]], [c[0], 3.22, c[1]]], "glass", 0.07, 0.07, 0.12, 0.16)
    m.slab([(0.66, 3.66), (1.16, 3.26), (1.20, 2.40), (-1.20, 2.40), (-1.16, 3.26), (-0.66, 3.66)], 3.22, 3.30, "team", bevel=0.02)
    # The water cannon that washes ramps into sand, and lamps.
    with m.only(0, 1):
        m.lathe([0.62, 3.28, 2.85], [(0.17, 0), (0.17, 0.08), (0.10, 0.12), (0.10, 0.26)], "gun", 10, cap="gun")
    with m.only(0, 2):
        m.tube([0.62, 3.56, 2.62], [0.62, 3.70, 3.60], 0.085, "brass", 8, thin=0.055)
    with m.only(0, 1):
        m.hose([[0.62, 3.40, 2.85], [0.62, 3.50, 2.62], [0.62, 3.56, 2.64]], 0.07, "gun", 6)
        for side in (-1, 1):
            with m.same("roof lamp"):
                m.box([side * 0.42 - 0.2, 3.36, 3.42], [0.26, 0.13, 0.12], "gun", bevel=0.015)
                m.box([side * 0.42 - 0.2, 3.36, 3.485], [0.21, 0.09, 0.01], "white_lamp")
    for side in (-1, 1):
        parts.lamp(m, side * 1.02, 2.30, 4.80, 0.13)
        parts.aerial(m, side * 1.12, 3.22, 2.42, 1.7)
    # The bow: a folded splash board, a winch, an anchor.
    with m.only(0, 2):
        m.box([0, 2.33, 4.82], [1.70, 0.06, 0.50], "pale", bevel=0.02)
    with m.only(0, 1):
        m.tube([-0.26, 2.42, 5.34], [0.26, 2.42, 5.34], 0.12, "rope", 10)
        for side in (-1, 1):
            m.box([side * 0.31, 2.38, 5.34], [0.06, 0.28, 0.32], "gun", bevel=0.015)
        parts.handrail(m, [[-1.52, 2.03, 4.30], [-1.34, 2.14, 5.05], [-0.92, 2.24, 5.55]], 0.42, 0.02, "bow rail")
        parts.handrail(m, [[1.52, 2.03, 4.30], [1.34, 2.14, 5.05], [0.92, 2.24, 5.55]], 0.42, 0.02, "bow rail")
    # Two packs of folded road: thick leaves on top of each other, with two rails for the wheels of tanks.
    for z in (-3.12, -0.16):
        with m.same("pack"):
            for n, y in enumerate((2.24, 2.70)):
                m.box([0, y, z], [3.36, 0.36, 2.72], "pale", bottom=True, bevel=0.04)
                with m.only(0, 2):
                    for side in (-1, 1):
                        for d in (-0.85, 0, 0.85):
                            m.face([[side * 1.686, y - 0.11, z + d + side * 0.28], [side * 1.686, y - 0.11, z + d - side * 0.28], [side * 1.686, y + 0.11, z + d - side * 0.28], [side * 1.686, y + 0.11, z + d + side * 0.28]], "shadow")
            for side in (-1, 1):
                m.box([side * 0.96, 2.91, z], [0.86, 0.06, 2.62], "antiskid", bevel=0.015)
                m.box([side * 1.55, 2.92, z], [0.16, 0.09, 2.70], "hazard")
                with m.only(0):
                    for d in np.linspace(-1.1, 1.1, 8):
                        m.box([side * 0.96, 2.955, z + d], [0.80, 0.03, 0.06], "gun")
                with m.only(0, 1):
                    for d in (-1.0, 1.0):
                        m.tube([side * 1.72, 2.47, z + d - 0.16], [side * 1.72, 2.47, z + d + 0.16], 0.10, "gun", 8)
    # The crane stands behind the wheelhouse and lies folded over the road.
    m.lathe([0, 2.02, 1.72], [(0.40, 0), (0.40, 0.14), (0.27, 0.20), (0.24, 1.36)], ["gun", "yellow"], 12, cap="gun")
    m.place(0, 0, 1.72, 0.20)
    joint, elbow, tip = np.array([0, 3.52, 0]), np.array([0, 4.02, -3.30]), np.array([0, 3.72, -5.10])
    m.box([0, 3.40, 0.02], [0.50, 0.46, 0.50], "yellow", bottom=True, bevel=0.04)
    m.tube(joint + [0, 0, 0.1], elbow, 0.25, "yellow", 4, smooth=False, thin=0.18)
    m.tube(elbow, tip, 0.17, "yellow", 4, smooth=False, thin=0.12)
    with m.only(0, 2):
        m.tube([-0.20, 4.02, -3.30], [0.20, 4.02, -3.30], 0.16, "gun", 10)
        m.tube([0, 3.16, -0.20], [0, 3.42, -1.10], 0.09, "gun", 8)
        m.tube([0, 3.42, -1.10], [0, 3.66, -1.95], 0.05, "steel", 6)
        m.tube(tip + [0, 0, 0.06], [0, 3.30, -5.04], 0.03, "gun", 5)
        m.box([0, 3.24, -5.04], [0.20, 0.24, 0.16], "yellow", bottom=True, bevel=0.02)
    with m.only(0, 1):
        m.hose([[0, 3.14, -5.04], [0, 3.02, -5.04], [0, 2.98, -4.97], [0, 3.03, -4.91]], 0.03, "steel", 5)
        m.hose([[0.16, 3.30, 0.1], [0.24, 3.62, -0.3], [0.22, 3.76, -1.4], [0.20, 4.0, -3.1]], 0.025, "rubber", 4)
    m.place()
    # Gear on the stern.
    parts.roll(m, [-1.2, 2.16, -4.80], [-0.2, 2.16, -4.80], 0.14)
    for side in (-1, 1):
        parts.lamp(m, side * 1.30, 1.80, -5.12, 0.07, "tail", -1, "red")
    parts.can(m, 0.60, 2.0, -4.82, np.pi / 2)
    parts.can(m, 1.05, 2.0, -4.82, np.pi / 2)
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    panther=panther, furnace=furnace, sea_tigers=sea_tigers, crossing_rig=crossing_rig).items()}
