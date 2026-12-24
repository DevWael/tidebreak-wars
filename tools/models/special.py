"""The special units of the countries."""
import numpy as np

from make_models import Model


def wheel(m, x, y, z, radius, wide, material="rubber"):
    m.tube([x - wide / 2, y, z], [x + wide / 2, y, z], radius, material, 14, smooth=False)
    side = np.sign(x) if x else 1
    m.tube([x + side * (wide / 2 - 0.02), y, z], [x + side * (wide / 2 + 0.05), y, z], radius * 0.55, "steel", 10)


def panther():
    """Germany's tank: low and angular, a long 130 mm gun, and small launchers around the turret that shoot down missiles."""
    m = Model(1024, 21)
    for side in (-1, 1):
        x = side * 1.48
        # The track: a flat band around the wheels, higher at the front.
        band = [(3.75, 0.62), (3.35, 0.10), (-3.3, 0.0), (-3.85, 0.62), (-3.45, 1.05), (3.3, 1.08)]
        for (z0, y0), (z1, y1) in zip(band, band[1:] + band[:1]):
            q = [[x + 0.31, y0, z0], [x - 0.31, y0, z0], [x - 0.31, y1, z1], [x + 0.31, y1, z1]]
            m.face(q[::-1], "rubber")
        m.face([[x + side * 0.31, y, z] for z, y in (band if side < 0 else band[::-1])], "dark")
        for n in range(7):
            wheel(m, x + side * 0.06, 0.40, 2.75 - n * 0.93, 0.36, 0.5)
        # Skirts with slanted ends, the upper half in the paint of the side.
        m.box([side * 1.86, 0.98, 0.1], [0.09, 0.62, 7.0], "enamel", bottom=True, taper=(1, 0.97))
        m.box([side * 1.86, 1.38, -0.2], [0.10, 0.20, 5.6], "team", bottom=True)
    m.box([0, 0.72, 0], [2.4, 0.7, 7.0], "dark", bottom=True)
    m.box([0, 1.33, -0.55], [3.66, 0.52, 6.3], "enamel", bottom=True, taper=(0.93, 1))
    # The front plate, long and flat, and the nose below it.
    m.face([[-1.83, 1.07, 3.95], [1.83, 1.07, 3.95], [1.70, 1.59, 2.55], [-1.70, 1.59, 2.55]], "enamel")
    m.face([[-1.4, 0.45, 3.55], [1.4, 0.45, 3.55], [1.83, 1.07, 3.95], [-1.83, 1.07, 3.95]], "enamel")
    for side in (-1, 1):
        q = [[side * 1.83, 1.07, 3.95], [side * 1.83, 1.07, 2.55], [side * 1.70, 1.59, 2.55]]
        m.face(q if side > 0 else q[::-1], "enamel")
        m.box([side * 1.25, 1.30, 3.42], [0.34, 0.16, 0.14], "white_lamp")
    m.box([0, 1.64, -2.6], [2.7, 0.12, 1.9], "grille")
    m.box([0.62, 1.66, 2.1], [0.6, 0.10, 0.6], "steel")
    m.part = 1
    m.slab([(0.85, 2.15), (1.62, 0.55), (1.72, -1.2), (1.45, -2.5), (-1.45, -2.5), (-1.72, -1.2), (-1.62, 0.55), (-0.85, 2.15)], 1.66, 2.42, "enamel", "enamel", inset=0.13)
    m.slab([(0.62, 0.6), (1.05, -0.4), (1.05, -1.9), (-1.05, -1.9), (-1.05, -0.4), (-0.62, 0.6)], 2.40, 2.62, "enamel", "team", inset=0.08)
    m.box([0, 2.02, -2.72], [2.3, 0.55, 0.55], "steel", "grille")
    # Its protection: four launchers and four flat eyes.
    for x, z, a in ((1.28, 1.05, 0.7), (-1.28, 1.05, -0.7), (1.42, -1.75, 2.3), (-1.42, -1.75, -2.3)):
        m.place(x, 2.42, z, a, 0)
        m.box([0, 0.13, 0], [0.42, 0.26, 0.34], "dark")
        for dx in (-0.11, 0.11):
            m.place(x, 2.42, z, a, 1.15)
            m.tube([dx, 0.05, -0.16], [dx, 0.42, -0.16], 0.075, "steel", 7)
            m.place(x, 2.42, z, a, 0)
        m.box([0, 0.02, 0.24], [0.34, 0.20, 0.06], "blue_glow")
        m.place()
    m.fine = 1
    m.lathe([0.52, 2.62, -0.75], [(0.33, 0), (0.33, 0.10), (0.22, 0.16)], "steel", 10, cap="steel")
    m.box([-0.52, 2.80, -0.35], [0.34, 0.36, 0.40], "enamel")
    m.box([-0.52, 2.82, -0.14], [0.22, 0.18, 0.03], "window")
    m.tube([0.52, 2.98, -0.6], [0.52, 2.98, 0.75], 0.04, "dark", 6)
    m.box([0.52, 2.90, -0.70], [0.24, 0.26, 0.5], "steel")
    for x in (-1.1, 1.1):
        m.tube([x, 2.5, -2.3], [x * 1.05, 4.0, -2.6], 0.018, "dark", 4)
    m.fine = 0
    m.box([0, 2.02, 2.05], [0.86, 0.50, 0.75], "steel", bottom=True, taper=(0.9, 0.8))
    m.part = 2
    m.tube([0, 2.04, 2.2], [0, 2.04, 7.1], 0.125, "steel", 12)
    m.tube([0, 2.04, 3.2], [0, 2.04, 4.6], 0.185, "enamel", 12)
    m.tube([0, 2.04, 6.55], [0, 2.04, 7.15], 0.19, "dark", 12)
    m.part = 0
    return m


def desert_raider():
    """Libya's pickup: an open bed with two guided missiles on a turntable, cans, a spare wheel and a small drone on the roof."""
    m = Model(1024, 22)
    for side in (-1, 1):
        for z in (1.65, -1.55):
            wheel(m, side * 0.95, 0.48, z, 0.48, 0.34)
            m.box([side * 0.93, 1.02, z], [0.44, 0.12, 1.20], "dark", bottom=True, taper=(1, 0.7))
    m.box([0, 0.72, 0], [1.72, 0.40, 5.0], "enamel", bottom=True)
    # Bonnet, cabin with its glass, and the open bed.
    m.box([0, 1.10, 1.85], [1.74, 0.42, 1.45], "enamel", "team", taper=(0.94, 0.96))
    m.box([0, 1.02, 0.35], [1.84, 0.62, 1.65], "enamel", bottom=True)
    m.box([0, 1.60, 0.28], [1.74, 0.62, 1.55], "window", "enamel", taper=(0.84, 0.72))
    for x in (-0.8, 0.8):
        for z in (0.98, -0.42):
            m.beam([x, 1.3, z], [x * 0.86, 1.92, z * 0.72 + 0.08], 0.10, "enamel")
    for side in (-1, 1):
        m.box([side * 0.87, 1.14, -1.55], [0.09, 0.50, 2.15], "enamel", bottom=True)
        m.box([side * 0.925, 1.22, -1.55], [0.03, 0.20, 1.9], "team", bottom=True)
    m.box([0, 1.14, -2.60], [1.8, 0.50, 0.09], "enamel", bottom=True)
    m.face([[-0.84, 0.94, -0.48], [0.84, 0.94, -0.48], [0.84, 0.94, -2.56], [-0.84, 0.94, -2.56]], "dark")
    # The bar against stones in front, lamps on it and on the roof.
    m.beam([-0.8, 1.05, 2.72], [0.8, 1.05, 2.72], 0.10, "steel")
    m.box([0, 0.72, 2.62], [1.5, 0.30, 0.18], "steel", bottom=True)
    for x in (-0.58, 0.58):
        m.box([x, 1.06, 2.60], [0.28, 0.20, 0.08], "white_lamp", bottom=True)
    m.box([0, 2.00, 0.72], [1.1, 0.12, 0.12], "white_lamp", bottom=True)
    m.fine = 1
    # The scout drone on the roof, cans and the spare wheel.
    m.box([0, 2.02, 0.12], [0.34, 0.12, 0.44], "dark")
    for x in (-0.36, 0.36):
        for z in (-0.12, 0.36):
            m.lathe([x, 2.02, z], [(0.17, 0), (0.17, 0.04)], "steel", 8, cap="dark")
    for x in (-0.55, -0.2):
        m.box([x, 1.22, -0.70], [0.28, 0.50, 0.22], "yellow")
    m.tube([0.50, 1.25, -0.62], [0.50, 1.25, -0.84], 0.40, "rubber", 12)
    m.tube([0.86, 1.4, -2.45], [0.90, 3.4, -2.6], 0.018, "dark", 4)
    m.fine = 0
    m.part = 1
    m.lathe([0, 0.95, -1.65], [(0.52, 0), (0.46, 0.12), (0.16, 0.16), (0.16, 0.95)], ["steel", "steel", "dark"], 12)
    m.box([0, 1.98, -1.55], [1.02, 0.20, 0.7], "steel", bottom=True)
    m.box([0, 2.26, -1.62], [0.26, 0.40, 0.42], "enamel")
    m.box([0, 2.30, -1.39], [0.18, 0.16, 0.03], "blue_glow")
    for x in (-0.38, 0.38):
        m.tube([x, 2.18, -2.55], [x, 2.18, -0.45], 0.19, "enamel", 12)
        m.tube([x, 2.18, -0.62], [x, 2.18, -0.42], 0.205, "team", 12)
        m.tube([x, 2.18, -2.60], [x, 2.18, -2.40], 0.205, "dark", 12)
    m.part = 0
    return m


def cab(m, z, wide=2.5, high=1.5, base=1.0, long=2.0):
    """The cabin of a heavy truck, flat in front, with its lamps. z: its front."""
    m.box([0, base + high * 0.30, z - long / 2], [wide, high * 0.60, long], "enamel", bottom=True, taper=(0.99, 0.98))
    m.box([0, base + high * 0.79, z - long / 2 - 0.03], [wide * 0.97, high * 0.40, long * 0.94], "window", "enamel", taper=(0.92, 0.84))
    m.box([0, base + high * 1.01, z - long * 0.62], [wide * 0.86, 0.09, long * 0.55], "team")
    for side in (-1, 1):
        m.box([side * wide * 0.38, base + 0.18, z + 0.03], [0.36, 0.22, 0.10], "white_lamp", bottom=True)
        m.box([side * wide * 0.505, base + high * 0.28, z - long * 0.5], [0.03, high * 0.30, long * 0.55], "team")
    m.box([0, base - 0.08, z + 0.02], [wide * 0.98, 0.26, 0.22], "steel", bottom=True)
    m.box([0, base + 0.22, z + 0.02], [wide * 0.44, 0.34, 0.05], "grille")


def truck(m, length=8.4, wide=2.5, axles=4, radius=0.56, front=None):
    """A frame on wheels with a cabin. Returns the height of its frame and where the load begins and ends."""
    front = length / 2 if front is None else front
    rows = {3: [0.34, -0.14, -0.32], 4: [0.36, 0.20, -0.17, -0.33]}[axles]
    for part in rows:
        for side in (-1, 1):
            wheel(m, side * (wide / 2 - 0.22), radius, part * length, radius, 0.42)
    m.box([0, radius + 0.36, -0.1], [wide * 0.46, 0.34, length * 0.94], "dark", bottom=True)
    for side in (-1, 1):
        m.box([side * (wide / 2 - 0.20), radius * 2 + 0.12, part_middle(rows[:-2]) * length], [0.52, 0.10, 1.5 if axles == 3 else 2.9], "dark", bottom=True)
        m.box([side * (wide / 2 - 0.20), radius * 2 + 0.12, part_middle(rows[-2:]) * length], [0.52, 0.10, 2.9], "dark", bottom=True)
        m.box([side * (wide / 2 - 0.24), radius + 0.32, 0.03 * length], [0.44, 0.46, 1.1], "steel", bottom=True)
    cab(m, front, wide, 1.6, radius + 0.55, 2.1)
    return radius * 2 + 0.16


def part_middle(rows):
    return sum(rows) / len(rows)


def gun_truck():
    """France: a long howitzer on a six-wheeled truck. It drives up, fires three shells and is gone."""
    m = Model(1024, 23)
    top = truck(m, 9.0, 2.5, 3, 0.58)
    m.box([0, top + 0.10, -1.6], [2.3, 0.18, 5.2], "enamel", "steel", bottom=True)
    for side in (-1, 1):
        m.box([side * 0.95, top + 0.55, 0.55], [0.55, 0.75, 1.3], "enamel", "team")
        # Spades at the back that dig in when it fires.
        m.beam([side * 0.8, top, -4.1], [side * 0.95, 0.35, -4.75], 0.16, "steel")
        m.box([side * 0.95, 0.32, -4.80], [0.62, 0.55, 0.12], "yellow", bottom=True)
    m.part = 1
    m.lathe([0, top + 0.18, -2.7], [(0.85, 0), (0.80, 0.22), (0.55, 0.30)], ["steel", "steel"], 14, cap="steel")
    for side in (-1, 1):
        m.box([side * 0.50, top + 0.95, -2.7], [0.20, 1.2, 1.5], "enamel", "team", taper=(1, 0.6))
    m.box([0.95, top + 0.70, -2.9], [0.5, 0.7, 0.9], "enamel")
    m.place(0, top + 1.25, -2.7, 0, -0.17)
    m.box([0, 0, -0.75], [0.62, 0.62, 1.3], "steel", bottom=True)
    m.box([0, -0.25, 1.1], [0.42, 0.26, 3.0], "enamel", bottom=True)
    m.part = 2
    m.tube([0, 0.02, -0.1], [0, 0.02, 6.6], 0.135, "steel", 12)
    m.tube([0, 0.02, 0.3], [0, 0.02, 2.2], 0.20, "enamel", 12)
    m.box([0, 0.02, 6.7], [0.46, 0.34, 0.55], "dark", bottom=True)
    m.place()
    m.part = 0
    m.fine = 1
    m.tube([1.1, top + 0.2, 0.9], [1.15, top + 3.0, 0.8], 0.02, "dark", 4)
    m.fine = 0
    return m


def desert_shield():
    """Saudi Arabia: eight wheels, a radar that turns, eight missiles in two boxes and a laser between them."""
    m = Model(1024, 24)
    top = truck(m, 9.4, 2.6, 4, 0.56)
    m.box([0, top + 0.10, -1.7], [2.4, 0.18, 5.6], "enamel", "steel", bottom=True)
    m.box([0, top + 0.75, 0.75], [2.3, 1.15, 1.2], "enamel", "grille")
    # The radar on its mast.
    m.tube([0, top + 1.3, 0.75], [0, top + 2.1, 0.75], 0.13, "steel", 8)
    m.part = 3
    m.box([0, top + 2.5, 0.75], [1.7, 0.85, 0.16], "enamel", bottom=True)
    m.box([0, top + 2.5, 0.85], [1.5, 0.68, 0.05], "mirror", bottom=True)
    m.part = 1
    m.lathe([0, top + 0.18, -2.3], [(0.95, 0), (0.90, 0.25), (0.60, 0.32)], "steel", 16, cap="steel")
    m.box([0, top + 0.85, -2.3], [0.9, 0.85, 1.2], "enamel", "team", taper=(0.8, 0.8))
    m.lathe([0, top + 1.28, -2.3], [(0.34, 0), (0.36, 0.28), (0.22, 0.45)], ["steel", "enamel"], 12, cap="steel")
    m.tube([0, top + 1.52, -2.2], [0, top + 1.52, -1.70], 0.17, "dark", 10)
    m.tube([0, top + 1.52, -1.72], [0, top + 1.52, -1.66], 0.13, "blue_glow", 10)
    for side in (-1, 1):
        m.place(side * 0.98, top + 1.05, -2.4, 0, -0.42)
        m.box([0, 0, 0], [0.86, 0.92, 2.7], "enamel", "team", bottom=True)
        for i in (-0.2, 0.2):
            for j in (-0.22, 0.22):
                m.face([[i + 0.16 * np.cos(t), j + 0.16 * np.sin(t), 1.37] for t in np.linspace(0, 2 * np.pi, 9)[:-1]], "red")
        m.box([0, 0, -1.36], [0.8, 0.86, 0.05], "dark", bottom=True)
        m.place()
    m.part = 0
    return m


def carrier_hunter():
    """China: two long tubes with hypersonic missiles, lying on an eight-wheeled truck and lifted to fire."""
    m = Model(1024, 25)
    top = truck(m, 10.2, 2.7, 4, 0.60)
    m.box([0, top + 0.10, -1.9], [2.5, 0.18, 6.0], "enamel", "steel", bottom=True)
    m.box([0, top + 0.55, 1.35], [2.4, 0.85, 1.0], "enamel", "grille")
    for side in (-1, 1):
        m.box([side * 1.1, top + 0.45, -2.2], [0.34, 0.55, 4.4], "enamel", "team")
        m.beam([side * 0.9, top + 0.3, -0.8], [side * 0.75, top + 1.25, -1.9], 0.18, "steel")
    m.place(0, top + 1.05, -2.2, 0, -0.24)
    for x in (-0.58, 0.58):
        m.tube([x, 0, -3.0], [x, 0, 3.4], 0.50, "enamel", 16)
        for z in (-2.2, -0.4, 1.4, 2.9):
            m.tube([x, 0, z], [x, 0, z + 0.22], 0.555, "steel", 16)
        m.tube([x, 0, 3.3], [x, 0, 3.55], 0.54, "team", 16)
        m.tube([x, 0, -3.15], [x, 0, -2.95], 0.54, "dark", 16)
    m.box([0, -0.42, 0], [1.6, 0.22, 5.4], "steel", bottom=True)
    m.place()
    m.fine = 1
    for x in (-1.0, 1.0):
        m.tube([x, top + 2.0, 2.6], [x * 1.05, top + 3.6, 2.5], 0.02, "dark", 4)
    m.fine = 0
    return m


def drone_truck():
    """Iran: a light truck with a rack of folded drones that leave one after the other."""
    m = Model(1024, 26)
    top = truck(m, 7.4, 2.3, 3, 0.52)
    m.box([0, top + 0.10, -1.25], [2.2, 0.18, 4.6], "enamel", "steel", bottom=True)
    m.place(0, top + 0.35, -1.4, 0, -0.30)
    for level in range(3):
        y = 0.25 + level * 0.52
        m.box([0, y - 0.18, 0], [2.0, 0.06, 4.0], "steel", bottom=True)
        for x in (-0.52, 0.52):
            # A drone: a flat triangle with a nose, and a small fin at each wing tip.
            nose, left, right, back = [x, y, 1.9], [x - 0.44, y, -0.4], [x + 0.44, y, -0.4], [x, y + 0.10, -0.1]
            m.face([nose, back, left], "enamel")
            m.face([nose, right, back], "enamel")
            m.face([left, back, right], "team")
            m.face([nose, left, right], "dark")
            for tip in (left, right):
                fin = [[tip[0], y, tip[2]], [tip[0], y, tip[2] + 0.42], [tip[0], y + 0.24, tip[2]]]
                m.face(fin, "team")
                m.face(fin[::-1], "team")
    for x in (-1.02, 1.02):
        for z in (-1.9, 0, 1.9):
            m.beam([x, -0.2, z], [x, 1.75, z], 0.10, "steel")
        m.box([x * 1.03, 1.66, 0], [0.06, 0.26, 4.0], "team", bottom=True)
    for z in (-1.9, 1.9):
        m.beam([-1.02, 1.75, z], [1.02, 1.75, z], 0.10, "steel")
    m.place()
    m.fine = 1
    m.tube([0.9, top + 1.9, 1.6], [0.95, top + 4.0, 1.5], 0.025, "dark", 4)
    m.beam([0.6, top + 3.4, 1.53], [1.25, top + 3.4, 1.53], 0.05, "dark")
    m.fine = 0
    return m


def tracks(m, x, wide=0.62, length=7.4, high=1.08, wheels=7):
    """One track with its wheels. x: its middle, on the left or the right."""
    side, half = np.sign(x), length / 2
    band = [(half + 0.05, 0.60), (half - 0.35, 0.10), (-half + 0.4, 0.0), (-half - 0.15, 0.60), (-half + 0.25, high - 0.03), (half - 0.4, high)]
    for (z0, y0), (z1, y1) in zip(band, band[1:] + band[:1]):
        m.face([[x + wide / 2, y0, z0], [x - wide / 2, y0, z0], [x - wide / 2, y1, z1], [x + wide / 2, y1, z1]][::-1], "rubber")
    m.face([[x + side * wide / 2, y, z] for z, y in (band if side < 0 else band[::-1])], "dark")
    for n in range(wheels):
        wheel(m, x + side * 0.06, 0.40, (0.5 - (n + 0.5) / wheels) * (length - 1.0), 0.36, 0.5)


def furnace():
    """Russia: a rack of 24 short tubes on the hull of an old tank. It has to come close, and then nothing in cover is safe."""
    m = Model(1024, 27)
    for side in (-1, 1):
        tracks(m, side * 1.42)
        m.box([side * 1.72, 1.08, 0], [0.12, 0.42, 6.9], "enamel", bottom=True)
        m.box([side * 1.79, 1.16, -0.4], [0.03, 0.20, 4.4], "team", bottom=True)
        m.lathe([side * 1.35, 1.22, -3.0], [(0.34, 0), (0.34, 0.75)], "copper", 12, cap="steel")
    m.box([0, 0.75, 0], [2.3, 0.7, 6.8], "dark", bottom=True)
    m.box([0, 1.26, -0.35], [3.4, 0.42, 6.2], "enamel", bottom=True, taper=(0.96, 0.98))
    m.face([[-1.7, 1.05, 3.65], [1.7, 1.05, 3.65], [1.62, 1.47, 2.68], [-1.62, 1.47, 2.68]], "enamel")
    m.face([[-1.3, 0.45, 3.3], [1.3, 0.45, 3.3], [1.7, 1.05, 3.65], [-1.7, 1.05, 3.65]], "enamel")
    for x in (-1.2, 1.2):
        m.box([x, 1.34, 3.12], [0.32, 0.18, 0.16], "white_lamp")
    m.box([0, 1.62, 1.9], [1.5, 0.34, 1.0], "enamel", "steel", taper=(0.85, 0.75))
    m.part = 1
    m.lathe([0, 1.47, -0.9], [(1.25, 0), (1.2, 0.28)], "steel", 18, cap="steel")
    for side in (-1, 1):
        m.box([side * 1.42, 2.35, -1.0], [0.22, 1.5, 1.7], "enamel", "team", taper=(1, 0.55))
    m.place(0, 2.62, -0.9, 0, -0.22)
    m.box([0, 0, 0], [2.6, 1.42, 3.7], "enamel", "team", bottom=True)
    m.box([0, 0, 1.86], [2.5, 1.32, 0.06], "dark", bottom=True)
    for i in range(8):
        for j in range(3):
            c = np.array([(i - 3.5) * 0.305, (j - 1) * 0.42, 1.90])
            m.face([c + [0.135 * np.cos(t), 0.135 * np.sin(t), 0] for t in np.linspace(0, 2 * np.pi, 9)[:-1]], "red")
    m.box([0, 0, -1.87], [2.5, 1.32, 0.06], "grille", bottom=True)
    m.place()
    m.part = 0
    return m


def sea_tigers():
    """Malaysia: a flat boat with slanted sides that no radar sees, a gun in the bow, and commandos behind their shields."""
    m = Model(1024, 28)
    # The hull: a long knife, wide at the back. It rides on the water, so it is flat below.
    low, edge = [(0.0, 5.0), (1.05, 1.2), (1.2, -4.2), (-1.2, -4.2), (-1.05, 1.2)], [(0.0, 5.9), (1.75, 1.4), (1.75, -4.6), (-1.75, -4.6), (-1.75, 1.4)]
    deck = [(0.0, 5.2), (1.35, 1.2), (1.4, -4.4), (-1.4, -4.4), (-1.35, 1.2)]
    for outline, y0, other, y1, paint in ((low, 0.05, edge, 0.75, "dark"), (edge, 0.75, deck, 1.30, "enamel")):
        for n in range(5):
            a, b = n, (n + 1) % 5
            m.face([[outline[a][0], y0, outline[a][1]], [outline[b][0], y0, outline[b][1]], [other[b][0], y1, other[b][1]], [other[a][0], y1, other[a][1]]], paint)
    m.face([[x, 1.30, z] for x, z in deck], "steel")
    m.face([[-0.5, 1.33, 3.6], [0.5, 1.33, 3.6], [0.95, 1.33, 1.6], [-0.95, 1.33, 1.6]], "team")
    m.box([0, 1.85, -0.5], [1.9, 1.1, 2.5], "enamel", "team", taper=(0.62, 0.55))
    m.box([0, 1.98, 0.42], [1.3, 0.34, 0.5], "window", taper=(0.8, 0.5))
    m.fine = 1
    # Four of the crew behind the cabin, under their helmets.
    for x in (-0.75, 0.75):
        for z in (-2.3, -3.2):
            m.box([x, 1.62, z], [0.42, 0.62, 0.36], "dark", taper=(0.8, 0.8))
            m.lathe([x, 1.92, z], [(0.17, 0), (0.18, 0.14), (0.10, 0.26), (0, 0.29)], "dark", 8)
            m.beam([x + 0.16, 1.70, z + 0.1], [x + 0.2, 1.86, z + 0.75], 0.07, "steel")
    m.tube([0, 2.4, -1.1], [0, 3.5, -1.3], 0.03, "dark", 5)
    m.fine = 0
    for x in (-0.7, 0.7):
        m.box([x, 0.95, -4.85], [0.62, 0.7, 0.55], "dark", bottom=True)
        m.box([x * 1.9, 1.52, -2.7], [0.08, 0.46, 2.6], "enamel", bottom=True)
    m.part = 1
    m.lathe([0, 1.30, 2.6], [(0.46, 0), (0.42, 0.22), (0.30, 0.52)], ["steel", "enamel"], 10, cap="team")
    m.box([0, 1.66, 2.85], [0.34, 0.28, 0.6], "enamel", bottom=True)
    m.part = 2
    for x in (-0.09, 0.09):
        m.tube([x, 1.68, 3.0], [x, 1.68, 4.4], 0.05, "dark", 8)
    m.part = 0
    return m


def crossing_rig():
    """Egypt: a truck that floats, with folded ramps on its sides. Tanks beside it ride out the Flood on what it lays on the water."""
    m = Model(1024, 29)
    for z in (2.9, -2.9):
        for side in (-1, 1):
            wheel(m, side * 1.25, 0.62, z, 0.62, 0.5)
    m.box([0, 1.05, 0], [2.4, 0.9, 10.2], "enamel", bottom=True, taper=(1.05, 0.98))
    m.face([[-1.2, 0.62, 5.1], [1.2, 0.62, 5.1], [1.26, 1.50, 5.75], [-1.26, 1.50, 5.75]], "enamel")
    m.face([[-1.26, 1.50, 5.75], [1.26, 1.50, 5.75], [1.26, 1.50, 4.9], [-1.26, 1.50, 4.9]], "steel")
    m.box([0, 2.05, 3.2], [2.3, 1.05, 2.1], "window", "enamel", taper=(0.92, 0.8))
    m.box([0, 2.64, 3.1], [1.7, 0.10, 1.2], "team")
    # Two folded floats on each side, and the road plates between them on the top.
    for side in (-1, 1):
        m.box([side * 1.62, 1.55, -0.9], [0.62, 1.15, 6.6], "enamel", "team", bottom=True, taper=(0.8, 0.97))
        for z in (-3.6, -1.8, 0, 1.8):
            m.box([side * 1.95, 1.55, z], [0.06, 0.9, 0.24], "yellow", bottom=True)
        m.tube([side * 0.75, 1.75, -4.95], [side * 0.75, 1.75, -5.35], 0.34, "dark", 12)
    for z in (-3.7, -2.3, -0.9, 0.5):
        m.box([0, 1.72, z], [2.3, 0.26, 1.25], "steel", "hazard" if z in (-3.7, 0.5) else "steel")
    m.beam([0, 1.9, 1.5], [0, 3.3, 0.6], 0.24, "yellow")
    m.beam([0, 3.3, 0.6], [0, 3.05, -2.0], 0.20, "yellow")
    m.fine = 1
    m.beam([0, 3.05, -1.9], [0, 2.2, -1.95], 0.06, "dark")
    # The water cannon that washes ramps into sand, as at the canal in 1973.
    m.tube([0.7, 2.65, 3.6], [0.7, 2.95, 4.7], 0.09, "copper", 8)
    m.lathe([0.7, 2.6, 3.5], [(0.2, 0), (0.16, 0.2)], "steel", 8, cap="steel")
    m.box([-0.7, 2.76, 3.6], [0.24, 0.16, 0.24], "lamp")
    m.fine = 0
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    panther=panther, desert_raider=desert_raider, gun_truck=gun_truck, desert_shield=desert_shield, carrier_hunter=carrier_hunter, drone_truck=drone_truck,
    furnace=furnace, sea_tigers=sea_tigers, crossing_rig=crossing_rig).items()}
