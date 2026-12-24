"""The machines of the drone war: attack drone, laser truck and jammer of NATO, one-way drones and jammer of the Soviet Union."""
import numpy as np

from make_models import Model


def rotor(m, part, x, y, z, radius, blades=4, ring=True):
    """A fan in a round duct. The blades turn around their own mast: their parts count from 8 on."""
    if ring:
        # A duct is a thin wall: outside, lip, and inside.
        m.lathe([x, y - 0.14, z], [(radius + 0.05, 0), (radius + 0.12, 0.14), (radius + 0.05, 0.28), (radius, 0.26), (radius, 0.02)], ["enamel", "team", "dark", "dark"], 16)
    m.lathe([x, y - 0.12, z], [(0.12, 0), (0.14, 0.18), (0.0, 0.27)], "dark", 8)
    m.part = part
    for n in range(blades):
        m.place(x, y + 0.04, z, n * 2 * np.pi / blades)
        m.box([0, 0, radius * 0.52], [0.13, 0.025, radius * 0.86], "black", bottom=True)
    m.place()
    m.part = 0


def shrike():
    """A small hunter: four fans on crossed arms, a slim body with an eye, and two missiles that dive on the roof of a tank."""
    m = Model(512, 5)
    # The body: low and pointed, like the head of a bird.
    nose = [(-0.26, -0.75), (0.26, -0.75), (0.36, -0.1), (0.30, 0.55), (0.10, 1.02), (-0.10, 1.02), (-0.30, 0.55), (-0.36, -0.1)][::-1]
    m.slab(nose, 0.02, 0.24, "dark", inset=-0.10)
    m.slab([(x * 1.1, z * 1.1) for x, z in nose], 0.24, 0.42, "enamel", "enamel", inset=0.16)
    m.slab([(x * 0.62, z * 0.66 - 0.1) for x, z in nose], 0.42, 0.54, "team", "team", inset=0.25)
    m.lathe([0, -0.16, 0.62], [(0.0, -0.02), (0.13, 0.03), (0.17, 0.14), (0.13, 0.22)], "dark", 10)
    m.box([0, -0.03, 0.80], [0.13, 0.13, 0.06], "blue_glow")
    for n, (sx, sz) in enumerate([(-1, -1), (1, -1), (-1, 1), (1, 1)]):
        x, z = 0.92 * sx, 0.80 * sz
        m.tube([0.22 * sx, 0.24, 0.32 * sz], [x * 0.60, 0.26, z * 0.66], 0.065, "enamel", 6)
        rotor(m, 8 + n, x, 0.28, z, 0.52)
    for sx in (-1, 1):
        # A missile on its rail.
        m.box([0.33 * sx, -0.02, 0.05], [0.07, 0.10, 0.7], "dark")
        m.tube([0.33 * sx, -0.13, -0.42], [0.33 * sx, -0.13, 0.50], 0.075, "enamel", 8)
        m.tube([0.33 * sx, -0.13, 0.50], [0.33 * sx, -0.13, 0.64], 0.055, "red", 8)
        m.fine = 1
        m.box([0.33 * sx, -0.13, -0.36], [0.30, 0.02, 0.12], "dark", bottom=True)
        m.box([0.33 * sx, -0.13, -0.36], [0.02, 0.30, 0.12], "dark")
        m.fine = 0
        # The feet.
        m.beam([0.30 * sx, 0.05, -0.5], [0.46 * sx, -0.34, -0.62], 0.04, "dark")
    # Two small fins at the back carry the colours.
    for sx in (-1, 1):
        m.face([[0.20 * sx, 0.36, -0.55], [0.20 * sx, 0.36, -0.95], [0.34 * sx, 0.74, -1.02], [0.34 * sx, 0.74, -0.80]][::sx], "team")
        m.face([[0.18 * sx, 0.36, -0.55], [0.18 * sx, 0.36, -0.95], [0.32 * sx, 0.74, -1.02], [0.32 * sx, 0.74, -0.80]][::-sx], "team")
    return m


def wheel(m, x, z, radius=0.60, wide=0.42):
    side = 1 if x > 0 else -1
    a, b = [x - side * wide / 2, radius, z], [x + side * wide / 2, radius, z]
    m.tube(a, b, radius, "black", 14)
    m.tube([x + side * wide * 0.42, radius, z], [x + side * (wide / 2 + 0.04), radius, z], radius * 0.52, "steel", 10)


def lightkeeper():
    """A truck with eight wheels. On its back a ball with a large lens turns to whatever flies, and a flat radar turns above the cab."""
    m = Model(1024, 6)
    for z in (-2.9, -1.55, 1.15, 2.5):
        for x in (-1.12, 1.12):
            wheel(m, x, z)
    # The hull is a long armoured tub with sloping sides.
    m.box([0, 0.86, -0.2], [1.75, 0.6, 7.2], "dark", bottom=True)
    m.box([0, 1.42, -0.3], [2.72, 0.62, 7.0], "enamel", taper=(0.90, 0.98))
    for x in (-1.24, 1.24):
        m.box([x, 1.26, -2.22], [0.42, 0.16, 2.9], "team", taper=(0.9, 0.98))
        m.box([x, 1.26, 1.82], [0.42, 0.16, 2.9], "team", taper=(0.9, 0.98))
        m.box([x * 1.03, 1.45, -0.2], [0.30, 0.55, 1.0], "grille")
    # The cab: a wedge with narrow windows.
    front = [(-1.18, 1.60), (1.18, 1.60), (1.18, 3.05), (0.92, 3.42), (-0.92, 3.42), (-1.18, 3.05)][::-1]
    m.slab(front, 1.70, 2.42, "enamel", "enamel", inset=0.13)
    m.face([[-0.78, 1.95, 3.345], [0.78, 1.95, 3.345], [0.74, 2.30, 3.06], [-0.74, 2.30, 3.06]], "mirror")
    for x in (-1, 1):
        m.face([[1.135 * x, 1.98, 1.95], [1.135 * x, 1.98, 2.85], [1.06 * x, 2.30, 2.72], [1.06 * x, 2.30, 1.95]][::x], "mirror")
        m.box([0.80 * x, 1.42, 3.24], [0.34, 0.16, 0.10], "white_lamp")
    m.box([0, 1.05, 3.40], [2.3, 0.26, 0.26], "dark")
    m.box([0, 2.50, 2.05], [1.5, 0.10, 0.7], "team")
    # The power plant between the cab and the laser: capacitors with cooling ribs.
    m.box([0, 2.05, 0.62], [1.9, 0.68, 1.35], "enamel", "grille", taper=(0.94, 0.96))
    for x in (-0.55, 0, 0.55):
        m.tube([x, 2.52, 0.08], [x, 2.52, 1.15], 0.17, "copper", 10)
    m.lathe([0, 1.72, -1.75], [(1.28, 0), (1.28, 0.16), (1.10, 0.24)], ["dark", "steel"], 20, "steel")
    m.box([0, 1.95, -3.45], [2.0, 0.42, 0.55], "team", taper=(0.9, 0.8))
    m.fine = 1
    m.tube([-0.95, 2.1, -3.3], [-0.95, 3.7, -3.3], 0.025, "dark", 5)
    m.tube([0.95, 2.1, -3.3], [0.95, 3.4, -3.3], 0.025, "dark", 5)
    m.fine = 0
    # What turns: a fork that carries the ball with the lens.
    m.part = 1
    m.lathe([0, 1.96, -1.75], [(1.02, 0), (0.98, 0.22), (0.72, 0.34)], ["team", "enamel"], 20, "enamel")
    for x in (-0.92, 0.92):
        m.box([x, 2.86, -1.80], [0.26, 1.35, 0.95], "enamel", taper=(1, 0.62))
        m.box([x * 1.13, 3.02, -1.80], [0.06, 0.62, 0.55], "team")
    ball = [(0.0, -0.76)] + [(0.76 * np.cos(a), 0.76 * np.sin(a)) for a in np.linspace(-1.2, 1.2, 9)] + [(0.0, 0.76)]
    m.lathe([0, 3.02, -1.75], ball, "enamel", 18)
    m.tube([0, 3.02, -1.20], [0, 3.02, -0.78], 0.60, "dark", 18)
    m.tube([0, 3.02, -0.80], [0, 3.02, -0.755], 0.50, "blue_glow", 18)
    m.tube([0.44, 3.62, -1.55], [0.44, 3.62, -1.02], 0.13, "dark", 8)
    m.tube([-0.44, 3.62, -1.55], [-0.44, 3.62, -1.02], 0.13, "dark", 8)
    m.part = 0
    # The radar that finds the targets.
    m.tube([0, 2.40, 1.35], [0, 3.02, 1.35], 0.10, "steel", 8)
    m.part = 3
    m.box([0, 3.42, 1.35], [1.75, 0.78, 0.18], "team", taper=(0.94, 1))
    m.box([0, 3.42, 1.46], [1.60, 0.64, 0.05], "grille")
    m.part = 0
    return m


def hush():
    """A quiet aircraft with a crew of two between two large fans. Arms with antennas stand out like the whiskers of a cat, and a flat dish turns on its back."""
    m = Model(1024, 7)
    # The body along z: rings of eight corners.
    def ring(z, y, wide, high):
        corners = [(-0.5, -1), (0.5, -1), (1, -0.35), (1, 0.4), (0.55, 1), (-0.55, 1), (-1, 0.4), (-1, -0.35)]
        return [np.array([cx * wide, y + cy * high, z]) for cx, cy in corners]
    rings = [ring(2.95, 0.42, 0.10, 0.10), ring(2.45, 0.46, 0.42, 0.34), ring(1.35, 0.60, 0.74, 0.62), ring(-0.6, 0.64, 0.80, 0.70), ring(-2.0, 0.78, 0.46, 0.42), ring(-3.55, 1.02, 0.15, 0.15)]
    for n, (a, b) in enumerate(zip(rings[:-1], rings[1:])):
        for c in range(8):
            d = (c + 1) % 8
            paint = "mirror" if n in (0, 1) and c in (3, 4, 5) else "dark" if c == 0 else "team" if n == 3 and c in (2, 6) else "enamel"
            m.face([a[c], b[c], b[d], a[d]], paint)
    m.face(rings[0], "dark")
    m.face(rings[-1][::-1], "dark")
    # Short wings carry the fans.
    for sx in (-1, 1):
        x = 2.35 * sx
        m.box([1.18 * sx, 0.86, 0.1], [1.0, 0.16, 0.95], "enamel", bottom=True, taper=(1, 0.8))
        m.lathe([x, 0.62, 0.1], [(1.20, 0), (1.32, 0.16), (1.30, 0.40), (1.18, 0.50), (1.13, 0.44), (1.13, 0.03)], ["enamel", "team", "enamel", "dark", "dark"], 22)
        for z in (-0.52, 0, 0.52):
            m.box([x, 0.68, 0.1 + z], [2.2 * np.sqrt(1 - (z / 1.15) ** 2), 0.05, 0.05], "dark")
        m.lathe([x, 0.66, 0.1], [(0.20, 0), (0.22, 0.28), (0.0, 0.44)], "dark", 10)
        m.part = 8 if sx < 0 else 9
        for n in range(6):
            m.place(x, 0.92, 0.1, n * np.pi / 3)
            m.box([0, 0, 0.62], [0.20, 0.03, 0.96], "black", bottom=True)
        m.place()
        m.part = 0
        # The antennas.
        for z, long in ((1.85, 1.15), (-1.35, 1.5)):
            m.beam([0.5 * sx, 0.62, z], [(0.5 + long) * sx, 0.95, z + 0.1], 0.07, "steel")
            m.fine = 1
            for k in np.linspace(0.35, 1.0, 4):
                px = (0.5 + long * k) * sx
                m.beam([px, 0.62 + 0.33 * k - 0.30, z + 0.1 * k], [px, 0.62 + 0.33 * k + 0.30, z + 0.1 * k], 0.045, "yellow")
            m.fine = 0
        # The tail.
        m.box([0.62 * sx, 1.10, -3.25], [1.1, 0.07, 0.55], "enamel", bottom=True)
        m.box([1.16 * sx, 1.32, -3.30], [0.07, 0.86, 0.66], "team", taper=(1, 0.7))
        # Skids.
        m.beam([0.62 * sx, -0.42, 1.3], [0.62 * sx, -0.42, -1.3], 0.08, "dark")
        for z in (0.8, -0.8):
            m.beam([0.42 * sx, 0.10, z], [0.62 * sx, -0.42, z], 0.06, "dark")
    # The dish on its back.
    m.tube([0, 1.28, -0.55], [0, 1.62, -0.55], 0.12, "steel", 8)
    m.part = 3
    m.lathe([0, 1.60, -0.55], [(0.55, 0), (0.98, 0.09), (0.98, 0.18), (0.45, 0.28)], ["dark", "team", "enamel"], 20, "enamel")
    m.box([0, 1.90, -0.55], [1.5, 0.06, 0.12], "yellow")
    m.part = 0
    m.box([0, 0.02, 1.55], [0.34, 0.24, 0.34], "dark", taper=(1, 1), bottom=True)
    m.box([0, 0.02, 1.74], [0.20, 0.13, 0.04], "blue_glow")
    return m


def hornets():
    """A one-way drone of the Soviet Union: a triangle of sheet metal with an explosive nose and a noisy little propeller. Cheap, and never alone."""
    m = Model(512, 8)
    wing = [(0.0, 1.05), (-1.02, -0.62), (-1.02, -0.86), (1.02, -0.86), (1.02, -0.62)]
    m.slab(wing, 0.16, 0.27, "team", "team", inset=0.03)
    m.slab([(x, z) for x, z in wing][::-1], 0.16, 0.161, "dark")
    m.tube([0, 0.24, -0.98], [0, 0.24, 1.02], 0.19, "steel", 10)
    m.tube([0, 0.24, 1.02], [0, 0.24, 1.22], 0.13, "yellow", 10)
    m.tube([0, 0.24, 1.22], [0, 0.24, 1.34], 0.06, "dark", 8)
    for sx in (-1, 1):
        m.box([1.02 * sx, 0.30, -0.70], [0.05, 0.46, 0.46], "yellow", taper=(1, 0.7))
        m.box([0.52 * sx, 0.285, -0.30], [0.10, 0.02, 0.7], "yellow")
        m.tube([0.13 * sx, 0.42, -0.80], [0.13 * sx, 0.42, -0.56], 0.08, "dark", 8)
    m.lathe([0, 0.40, -0.7], [(0.13, 0), (0.12, 0.12), (0.0, 0.16)], "dark", 8)
    m.part = 3
    m.box([0, 0.24, -1.05], [0.98, 0.09, 0.035], "black", bottom=True)
    m.box([0, 0.24, -1.05], [0.09, 0.98, 0.035], "black", bottom=True)
    m.part = 0
    return m


def static():
    """The Soviet jammer: an iron truck with a mast full of antennas that turns, and a generator that glows with the effort."""
    m = Model(1024, 9)
    for z in (-2.9, -1.55, 1.15, 2.5):
        for x in (-1.12, 1.12):
            wheel(m, x, z, 0.62, 0.44)
    m.box([0, 0.86, -0.2], [1.75, 0.6, 7.2], "dark", bottom=True)
    m.box([0, 1.38, -0.9], [2.60, 0.44, 5.6], "steel")
    # A square cab with a bull bar.
    m.box([0, 2.02, 2.42], [2.44, 1.62, 1.75], "team", taper=(0.93, 0.84))
    m.box([0, 1.36, 3.38], [2.34, 0.62, 0.34], "yellow")
    m.box([0, 0.98, 3.60], [2.5, 0.22, 0.16], "dark")
    m.face([[-0.95, 2.16, 3.262], [0.95, 2.16, 3.262], [0.90, 2.66, 3.185], [-0.90, 2.66, 3.185]], "mirror")
    for x in (-1, 1):
        m.face([[1.165 * x, 2.12, 1.95], [1.165 * x, 2.12, 2.85], [1.13 * x, 2.64, 2.78], [1.13 * x, 2.64, 1.95]][::x], "mirror")
        m.box([0.82 * x, 1.42, 3.57], [0.32, 0.26, 0.06], "white_lamp")
        m.box([1.28 * x, 1.24, 2.0], [0.30, 0.14, 2.3], "dark")
        m.box([1.28 * x, 1.24, -2.2], [0.30, 0.14, 2.9], "dark")
        m.tube([1.05 * x, 1.6, 1.42], [1.05 * x, 3.35, 1.42], 0.12, "dark", 8)
    # The generator, hot behind its grille, and coils beside it.
    m.box([0, 2.10, 0.45], [2.2, 1.05, 1.45], "team", "grille", taper=(0.96, 0.96))
    for x in (-1, 1):
        m.box([1.09 * x, 2.05, 0.45], [0.05, 0.62, 1.0], "hot")
        m.lathe([0.72 * x, 1.60, -3.05], [(0.36, 0), (0.36, 1.05), (0.20, 1.2), (0.20, 1.4), (0.0, 1.5)], ["copper", "dark", "steel", "steel"], 14)
    m.box([0, 1.86, -1.72], [2.0, 0.55, 1.9], "steel", "steel", taper=(0.9, 0.9))
    for x in (-0.7, 0.7):
        m.box([x, 1.86, -0.72], [0.35, 0.4, 0.12], "yellow")
    # The mast.
    m.lathe([0, 2.10, -1.72], [(0.55, 0), (0.50, 0.3), (0.30, 0.42)], ["yellow", "dark"], 14, "dark")
    m.part = 3
    for x, z in ((-0.22, -0.22), (0.22, -0.22), (0.22, 0.22), (-0.22, 0.22)):
        m.beam([x, 2.45, -1.72 + z], [x * 0.45, 5.3, -1.72 + z * 0.45], 0.06, "team")
    for y in (3.1, 3.8, 4.5):
        m.box([0, y, -1.72], [0.42, 0.06, 0.42], "team", bottom=True)
    for n, (y, long) in enumerate(((3.25, 1.75), (4.05, 1.45), (4.85, 1.15))):
        for side in (0, 1, 2, 3):
            m.place(0, y, -1.72, side * np.pi / 2 + n * np.pi / 4)
            m.beam([0, 0, 0.2], [0, 0.12, long], 0.055, "steel")
            for k in (0.45, 0.7, 0.98):
                m.beam([-0.34 * (1.25 - 0.5 * k), 0.12 * k, long * k], [0.34 * (1.25 - 0.5 * k), 0.12 * k, long * k], 0.045, "yellow")
        m.place()
    m.lathe([0, 5.3, -1.72], [(0.26, 0), (0.34, 0.16), (0.0, 0.42)], ["dark", "red"], 12)
    m.part = 0
    return m


# Painted as if they were larger: the panels and the dirt of buildings would be too coarse for them.
MODELS = {"shrike": (shrike, "units", 6), "lightkeeper": (lightkeeper, "units", 3), "hush": (hush, "units", 3.5),
          "hornets": (hornets, "units", 6), "static": (static, "units", 3)}
