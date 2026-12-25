"""National weapons that are a place where something is kept: aircraft, submarines, drones."""
import numpy as np

from make_models import Model


def ring(sides, radius, start=0.0):
    return [(np.sin(a) * radius, np.cos(a) * radius) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False) + start]


def petals(m, x, y, z, count, profile, material, thick=0.35):
    """Tall leaves around a middle, as on the lotus tower beside the dam of Aswan. profile: (distance, height, half the width) from below."""
    for n in range(count):
        m.place(x, y, z, n * 2 * np.pi / count)
        for (r0, h0, w0), (r1, h1, w1) in zip(profile[:-1], profile[1:]):
            out = [[-w0, h0, r0], [w0, h0, r0], [w1, h1, r1], [-w1, h1, r1]]
            back = [[w0, h0, r0 - thick], [-w0, h0, r0 - thick], [-w1, h1, r1 - thick], [w1, h1, r1 - thick]]
            m.face(out, material)
            m.face(back, material)
            m.face([out[1], back[0], back[3], out[2]], material)
            m.face([back[1], out[0], out[3], back[2]], material)
    m.place()


def bomber_base():
    """A hall open at the front for the largest aircraft in the world, with a short runway and a tower."""
    m = Model(1024, 6)
    m.box([0, 0.2, 0], [26, 0.4, 28], "concrete", "asphalt", taper=(0.99, 0.99))
    m.fine = 1
    for z in np.arange(3.0, 13.5, 3.0):
        m.box([0, 0.42, z], [0.5, 0.06, 1.6], "white_lamp")
    m.fine = 0
    m.box([0, 0.42, 13.0], [16, 0.08, 1.0], "hazard")
    # Half a tube of iron ribs, open to the front.
    arc = [(np.cos(t) * 10.6, np.sin(t) * 9.6 + 0.4) for t in np.linspace(0, np.pi, 13)]
    for n, (a, b) in enumerate(zip(arc[:-1], arc[1:])):
        paint = "team" if n in (5, 6) else "enamel"
        out = [0.5 * (a[0] + b[0]) / 10.6, 0.5 * (a[1] + b[1]) / 9.6, 0]
        m.face([[a[0], a[1], 1.0], [a[0], a[1], -13.0], [b[0], b[1], -13.0], [b[0], b[1], 1.0]], paint)
        i = lambda p: (p[0] * 0.95, (p[1] - 0.4) * 0.95 + 0.4)
        c, d = i(a), i(b)
        m.face([[c[0], c[1], -12.8], [c[0], c[1], 1.0], [d[0], d[1], 1.0], [d[0], d[1], -12.8]], "dark")
        m.face([[c[0], c[1], 1.0], [a[0], a[1], 1.0], [b[0], b[1], 1.0], [d[0], d[1], 1.0]], "hazard")
    m.face([[p[0], p[1], -13.0] for p in arc[::-1]], "steel")
    m.face([[p[0] * 0.95, p[1] * 0.95, -12.7] for p in arc], "black")
    for z in (-10.5, -6.0, -1.5):
        for a, b in zip(arc[:-1], arc[1:]):
            m.beam([a[0] * 1.015, a[1] * 1.015, z], [b[0] * 1.015, b[1] * 1.015, z], 0.45, "steel")
    # The nose of the bomber looks out, with its eight propellers in the dark.
    m.tube([0, 3.6, -11.5], [0, 3.6, 1.6], 1.75, "enamel", 14)
    m.place(0, 3.6, 1.6, 0, np.pi / 2)
    m.lathe([0, 0, 0], [(1.75, 0), (1.5, 1.3), (0.9, 2.3), (0, 2.8)], ["window", "enamel", "red"], 14)
    m.place()
    m.box([0, 3.6, -5.2], [18.4, 0.5, 3.6], "enamel", "team", bottom=True)
    for x in (-7.0, -4.0, 4.0, 7.0):
        m.tube([x, 3.3, -6.0], [x, 3.3, -2.0], 0.6, "steel", 10)
        m.box([x, 3.3, -1.9], [0.22, 3.2, 0.12], "dark")
        m.box([x, 3.3, -1.7], [3.2, 0.22, 0.12], "dark")
    for x in (-2.2, 2.2):
        m.box([x, 1.4, -4.5], [0.8, 2.2, 1.6], "dark")
    # The bomb on its wagon, waiting beside the hall.
    m.box([8.6, 1.0, 7.0], [2.6, 0.6, 5.4], "yellow", "hazard")
    m.tube([8.6, 2.3, 4.6], [8.6, 2.3, 8.0], 1.15, "missile", 14)
    m.place(8.6, 2.3, 8.0, 0, np.pi / 2)
    m.lathe([0, 0, 0], [(1.15, 0), (0.9, 0.8), (0, 1.3)], ["red", "red"], 14)
    m.place(8.6, 2.3, 4.6, 0, -np.pi / 2)
    m.lathe([0, 0, 0], [(1.15, 0), (0.5, 1.1), (0, 1.2)], ["missile", "dark"], 14)
    m.place()
    for a in range(4):
        c, s = np.cos(a * np.pi / 2 + np.pi / 4), np.sin(a * np.pi / 2 + np.pi / 4)
        m.beam([8.6 + c * 0.6, 2.3 + s * 0.6, 3.9], [8.6 + c * 1.4, 2.3 + s * 1.4, 3.6], 0.3, "steel")
    # The tower.
    m.box([-10.2, 5.0, 6.2], [2.8, 9.2, 2.8], "concrete", taper=(0.85, 0.85))
    m.lathe([-10.2, 9.6, 6.2], [(1.6, 0), (2.3, 0.6), (2.5, 2.2), (2.3, 2.4)], ["team", "window", "team"], 8, cap="steel", smooth=False)
    m.fine = 1
    m.tube([-10.2, 12.0, 6.2], [-10.2, 15.2, 6.2], 0.08, "steel", 6)
    m.box([-10.2, 15.3, 6.2], [0.26, 0.26, 0.26], "lamp")
    for z in (3.0, 7.0, 11.0):
        for x in (-6.4, 6.4):
            m.box([x, 0.55, z], [0.3, 0.3, 0.3], "lamp" if z > 10 else "white_lamp")
    m.fine = 0
    return m


def submarine_pen():
    """A vault of concrete over two berths, with the bow of a submarine that looks out. It stands in the water."""
    m = Model(1024, 9)
    for x in (-13.8, 0, 13.8):
        m.box([x, 0.6, 0], [2.2, 5.2, 24], "concrete", "asphalt")
        m.box([x, 5.6, -1.6], [1.8, 5.0, 19.6], "concrete", taper=(0.9, 1))
    m.box([0, 2.0, -11.2], [27, 9.6, 1.4], "concrete")
    # The roof: thick, with a broken edge that throws bombs off, as the pens of the last war had.
    m.box([0, 8.9, -1.6], [30, 1.6, 20.6], "concrete", "concrete", taper=(0.97, 0.97))
    m.box([0, 10.3, -1.8], [25, 1.3, 17.0], "concrete", "enamel", taper=(0.94, 0.94))
    m.box([0, 8.9, 8.8], [30.2, 1.7, 0.5], "team")
    for x in np.arange(-10.5, 11, 3.5):
        m.box([x, 11.2, -1.8], [1.1, 0.6, 15.5], "concrete")
    for x in (-6.9, 6.9):
        m.face([[x - 5.7, 4.0, -10.4], [x + 5.7, 4.0, -10.4], [x + 5.7, 8.2, -10.4], [x - 5.7, 8.2, -10.4]], "black")
    # The submarine in the left berth, its tower with the paint of its side.
    m.place(-6.9, -0.4, 0, 0, np.pi / 2)
    m.lathe([0, 0, 0], [(1.9, -9), (2.2, -4), (2.2, 5), (1.9, 8.6), (1.2, 10.8), (0, 11.9)], "dark", 16)
    m.place()
    m.box([-6.9, 2.7, 1.2], [1.3, 2.7, 4.4], "steel", "team", taper=(0.75, 0.85))
    m.box([-6.9, 2.9, 2.4], [4.2, 0.22, 1.2], "steel", bottom=True)
    m.fine = 1
    m.tube([-6.9, 3.8, 0.6], [-6.9, 6.2, 0.6], 0.10, "steel", 6)
    m.tube([-6.7, 3.8, 1.4], [-6.7, 5.5, 1.4], 0.13, "enamel", 6)
    for n in range(4):
        m.box([-6.9, 1.86, -2.2 - n * 1.5], [2.0, 0.12, 1.0], "hazard" if n == 0 else "steel")
    m.fine = 0
    # A crane with a missile over the right berth, the control room on the roof, and lights that lead the boats in.
    m.box([6.9, 7.4, 3.6], [11.4, 0.7, 1.2], "yellow", bottom=True)
    m.tube([6.9, 1.2, 3.6], [6.9, 6.6, 3.6], 0.62, "missile", 12)
    m.lathe([6.9, 6.6, 3.6], [(0.62, 0), (0.4, 0.4)], "dark", 12, cap="steel")
    m.box([8.6, 12.4, -5.6], [6.4, 2.9, 4.8], "enamel", "team", taper=(0.94, 0.94))
    m.box([8.6, 12.8, -3.18], [5.4, 1.0, 0.14], "window")
    m.fine = 1
    m.tube([10.6, 13.8, -6.6], [10.6, 18.4, -6.6], 0.09, "steel", 6)
    m.beam([9.4, 16.8, -6.6], [11.8, 16.8, -6.6], 0.1, "steel")
    m.box([10.6, 18.5, -6.6], [0.26, 0.26, 0.26], "lamp")
    for x in (-13.8, 0, 13.8):
        m.tube([x, 3.2, 11.3], [x, 5.0, 11.3], 0.09, "steel", 6)
        m.box([x, 5.15, 11.3], [0.34, 0.34, 0.34], "lamp" if x < 0 else "white_lamp")
        m.box([x, 3.4, 9.8], [0.7, 0.5, 0.7], "yellow")
    m.fine = 0
    return m


def drone_hive():
    """A tower of cells like a honeycomb, with a drone in many of them, and a lid that opens. The lid goes up."""
    m = Model(1024, 13)
    m.box([0, 0.3, 0], [18, 0.6, 18], "concrete", "asphalt", taper=(0.98, 0.98))
    hexagon = lambda r: ring(6, r, np.pi / 6)
    m.slab(hexagon(6.4), 0.6, 2.0, "concrete", "concrete", inset=0.04)
    m.slab(hexagon(5.6), 2.0, 9.6, "enamel", "dark")
    for side in range(6):
        t = side * np.pi / 3
        m.place(0, 0, 0, t)
        for row in range(4):
            for column in range(3 - row % 2):
                x, y = (column - (2 - row % 2) / 2) * 1.75, 3.0 + row * 1.62
                cell = [[x + np.cos(a) * 0.88, y + np.sin(a) * 0.88, 4.93] for a in np.linspace(0, 2 * np.pi, 7)[:-1] + np.pi / 6]
                m.face(cell, "team" if (row + column + side) % 5 == 0 else "steel")
                m.face([[p[0] * 1 + (x - p[0]) * 0.18, p[1] + (y - p[1]) * 0.18, 4.97] for p in cell], "black")
                if (row * 2 + column + side) % 3:
                    m.fine = 1
                    m.face([[x - 0.52, y - 0.2, 5.0], [x + 0.52, y - 0.2, 5.0], [x, y + 0.12, 5.35]], "enamel")
                    m.face([[x + 0.52, y - 0.2, 5.0], [x - 0.52, y - 0.2, 5.0], [x, y - 0.24, 5.35]], "dark")
                    m.fine = 0
        m.box([3.02, 5.8, 5.2], [0.5, 7.6, 0.5], "team")
    m.place()
    m.part = 1
    m.slab(hexagon(6.0), 9.7, 10.5, "enamel", "team", inset=0.1)
    m.lathe([0, 10.5, 0], [(1.6, 0), (1.3, 0.6), (0, 0.9)], ["steel", "enamel"], 12)
    m.part = 0
    m.lathe([0, 9.6, 0], [(4.6, 0), (4.6, 0.05)], "blue_glow", 18, cap="blue_glow")
    # Two catapults, the hut of the crew, and an antenna that talks to the swarm.
    for x in (-7.0, 7.0):
        m.place(x, 1.7, 2.6, 0, -0.28)
        m.box([0, 0, 0], [0.9, 0.35, 8.0], "steel", "hazard", bottom=True)
        m.face([[-0.75, 0.5, 2.0], [0.75, 0.5, 2.0], [0, 0.6, 3.7]], "enamel")
        m.place(x, 0.6, 5.0)
        m.box([0, 0.9, 0], [0.5, 1.8, 0.5], "steel")
        m.place()
    m.box([-6.4, 1.7, -6.4], [3.6, 2.2, 3.4], "enamel", "team", taper=(0.93, 0.93))
    m.box([-6.4, 2.0, -4.66], [2.4, 0.6, 0.1], "window")
    m.fine = 1
    m.tube([6.8, 0.6, -6.8], [6.8, 12.6, -6.8], 0.11, "steel", 6)
    for h in (6.0, 8.0, 10.0):
        m.beam([5.7, h, -6.8], [7.9, h, -6.8], 0.10, "steel")
        m.beam([6.8, h + 0.6, -7.8], [6.8, h + 0.6, -5.8], 0.10, "steel")
    m.box([6.8, 12.8, -6.8], [0.26, 0.26, 0.26], "lamp")
    for x, z in ((-8.2, 8.2), (8.2, 8.2), (8.2, -8.2)):
        m.box([x, 0.85, z], [0.3, 0.5, 0.3], "lamp")
    m.fine = 0
    return m


MODELS = {"bomber-base": (bomber_base, "buildings"), "submarine-pen": (submarine_pen, "buildings"), "drone-hive": (drone_hive, "buildings")}
