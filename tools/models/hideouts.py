"""National weapons that are a place where something is kept: aircraft, submarines, drones."""
import numpy as np

import parts
from make_models import noise, smooth
from parts import oval, section
from shapes import Fine, Finish


def corrugated(s):
    """Thin steel in waves that run around a hall, with a seam where two sheets meet."""
    colour, rough, metal, glow, bump = Finish.enamel(s, (0.80, 0.81, 0.82), (1e6, 2.1))
    wave = np.sin(s.b * 2 * np.pi / 0.42)
    stain = smooth(0.55, 0.8, noise(s.P * [1, 0.3, 1], 0.9, 57)) * 0.12
    return colour * (0.86 + 0.13 * wave - stain)[..., None], rough, metal, glow, bump + 0.035 * wave


def tiled(s):
    """The dark rubber tiles on the hull of a submarine."""
    colour = np.array([0.075, 0.082, 0.092]) * (0.8 + 0.5 * noise(s.P, 0.9, 58))[..., None]
    joint = np.maximum(np.abs(s.a / 0.9 % 1 - 0.5) > 0.475, np.abs(s.b / 0.9 % 1 - 0.5) > 0.475)
    return colour * (1 - 0.4 * joint)[..., None], 0.62, 0.2, 0, -0.008 * joint


Finish.corrugated, Finish.tiled = staticmethod(corrugated), staticmethod(tiled)


def post(m, x, y, z, high=1.4, material="white_lamp", name="post"):
    """A low lamp on a post, with a cap."""
    with m.only(0, 2), m.same(name + material):
        with m.only(0, 1):
            m.tube([x, y, z], [x, y + high, z], 0.06, "gun", 6, ends=False)
        m.lathe([x, y + high, z], [(0.14, 0), (0.14, 0.20), (0.0, 0.26)], [material, "gun"], 8)


def flak(m, x, y, z, angle=0.0, tilt=-0.55):
    """An anti-aircraft post: a round wall, and in it two barrels on a mount."""
    with m.same("flak"):
        m.lathe([x, y, z], [(1.45, 0), (1.35, 0.85)], "concrete", 14)
        with m.only(3):
            m.disc([x, y + 0.85, z], [0, 1, 0], 1.35, "dark", 7)
        with m.only(0, 2):
            m.lathe([x, y, z], [(1.35, 0.85), (1.10, 0.85), (1.10, 0.12)], ["pale", "shadow"], 14, cap="antiskid")
            m.lathe([x, y + 0.1, z], [(0.5, 0), (0.35, 0.65)], "gun", 10, cap="gun")
            before = m.at, m.way
            m.place(x, y + 1.05, z, angle, tilt)
            m.box([0, 0, -0.1], [0.85, 0.5, 0.9], "team", bottom=True, bevel=0.05)
            for side in (-1, 1):
                m.tube([side * 0.25, 0.08, 0.3], [side * 0.25, 0.08, 2.3], 0.085, "gun", 6)
                with m.only(0, 1):
                    m.tube([side * 0.25, 0.08, 1.95], [side * 0.25, 0.08, 2.35], 0.13, "dark", 6)
                    m.box([side * 0.6, 0.05, -0.1], [0.3, 0.45, 0.6], "pale", bottom=True, bevel=0.03)
            m.at, m.way = before


def vent(m, x, y, z, radius=0.55, high=0.9, name="vent"):
    """A mushroom of steel that lets the air out."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y, z], [(radius * 0.6, 0), (radius * 0.6, high * 0.6)], "gun", 10)
        m.lathe([x, y, z], [(radius, high * 0.5), (radius, high * 0.7), (radius * 0.55, high), (0, high * 1.05)], "pale", 10)


def fan(m, x, y, z, radius=0.8, name="fan"):
    """A round blower on a roof, under wire."""
    with m.only(0, 2), m.same(name):
        m.box([x, y + 0.2, z], [radius * 2.4, 0.4, radius * 2.4], "pale", bevel=0.04)
        m.lathe([x, y + 0.4, z], [(radius, 0), (radius, 0.16), (radius * 0.86, 0.16), (radius * 0.84, 0.03)], ["gun", "gun", "dark"], 14, cap="mesh")


def submarine(m, x, y):
    """A submarine with its bow to the front: tiles, a deck, a tower, and eight tubes, two of them open."""
    rows = [(-10.8, 0.5), (-9.0, 1.3), (-6.5, 2.05), (-3.0, 2.4), (6.5, 2.4), (9.0, 2.15), (10.7, 1.55), (11.6, 0.85), (11.95, 0.2)]
    m.loft([section(oval(r, r, 18), z, x, y) for z, r in rows], "tiled", coarse=([0, 2, 3, 4, 6, 8], range(0, 19, 2)))
    top = y + 2.4
    deck = [(1.15, -6.0), (1.35, -3.5), (1.35, 7.0), (0.9, 8.9), (0.35, 10.0)]
    m.slab([(x - a, z) for a, z in deck] + [(x + a, z) for a, z in deck[::-1]], top - 0.6, top + 0.16, "gun", "antiskid", bevel=0.05)
    # The tower, with small wings and masts.
    leaf = lambda wide, first, last: [(x + a * wide, first + (last - first) * b) for a, b in ((0.25, 0), (0.75, 0.25), (1, 0.6), (0.7, 0.9), (0.2, 1), (-0.2, 1), (-0.7, 0.9), (-1, 0.6), (-0.75, 0.25), (-0.25, 0))][::-1]
    m.slab(leaf(0.95, 3.0, 7.0), top, top + 2.9, "tiled", high=leaf(0.75, 3.25, 6.75), bevel=0.06)
    m.slab(leaf(0.70, 3.35, 6.6), top + 2.9, top + 3.0, "team")
    for side in (-1, 1):
        m.box([x + side * 1.6, top + 1.7, 5.3], [2.0, 0.16, 1.15], "gun", "pale", bottom=True)
    with m.only(0, 2):
        for d, z, high, r in ((0, 5.2, 2.4, 0.09), (0.25, 4.7, 1.7, 0.12), (-0.2, 5.7, 1.3, 0.15)):
            m.tube([x + d, top + 2.8, z], [x + d, top + 2.9 + high, z], r, "steel", 6)
    # The tubes behind the tower.
    for n in range(8):
        a, z = x + (-0.62 if n % 2 else 0.62), 1.9 - (n // 2) * 1.55
        opened = n in (2, 5)
        with m.same("tube" + str(opened)):
            if opened:
                m.lathe([a, top + 0.16, z], [(0.56, 0), (0.56, 0.12), (0.46, 0.12), (0.45, 0.02)], ["pale", "yellow", "dark"], 12, cap="black")
                with m.only(0, 2):
                    m.lathe([a, top + 0.17, z], [(0.33, 0), (0.24, 0.24), (0, 0.42)], ["missile", "red"], 10)
        if opened:
            side = np.sign(a - x)
            with m.same("open lid"):
                with m.only(0, 2):
                    m.tube([a + side * 0.62, top + 0.62, z], [a + side * 0.74, top + 0.66, z], 0.52, "pale", 12)
        else:
            with m.same("shut lid"):
                with m.only(0, 2):
                    m.lathe([a, top + 0.16, z], [(0.54, 0), (0.50, 0.10)], "pale", 12, cap="pale")
                with m.only(3):
                    m.disc([a, top + 0.24, z], [0, 1, 0], 0.54, "pale", 8)


def submarine_pen():
    """A dock in the water: the stern of the submarine lies under a vault of concrete, the rest is open, below a crane."""
    m = Fine(2048, 9)
    x0 = -5.4            # the middle of the berth, 10 m wide
    # The left wall, and the quay to the right with its yellow edge.
    m.box([-12.7, 0.4, 0.2], [4.4, 5.0, 23.6], "concrete", "concrete", bevel=0.08)
    m.box([7.4, -0.3, 0.2], [15.2, 3.6, 23.6], "concrete", "asphalt", bevel=0.08)
    m.box([-10.75, 2.93, 3.9], [0.45, 0.08, 15.4], "hazard")
    m.box([0.05, 1.53, 3.9], [0.45, 0.08, 15.4], "hazard")
    # The vault over the stern: walls down into the water, a thick roof in two layers, and an open gate of two leaves.
    m.box([-12.7, 5.0, -7.6], [4.0, 4.6, 8.4], "concrete", taper=(0.95, 1))
    m.box([0.9, 4.2, -7.6], [2.6, 6.2, 8.4], "concrete")
    m.box([x0, 2.6, -11.3], [12.0, 9.6, 1.2], "concrete")
    m.box([-6.4, 8.1, -7.7], [17.2, 1.7, 8.8], "concrete", "concrete", bevel=0.12)
    m.box([-6.4, 8.1, -3.22], [16.6, 1.1, 0.2], "team", bevel=0.05)
    for x in np.arange(-13.6, 1.0, 2.05):
        with m.only(0, 2), m.same("roof beam"):
            m.box([x, 9.2, -7.8], [0.7, 0.6, 7.4], "shadow")
    for x, wide in ((-11.0, 5.6), (-4.6, 5.6)):
        m.box([x, 9.8, -7.8], [wide, 0.7, 6.8], "concrete", "pale", bevel=0.10)
    m.box([-0.4, 9.6, -7.8], [1.6, 0.4, 6.8], "pale", bevel=0.05)
    with m.only(0, 2):
        for z in (-9.6, -7.6, -5.6):
            vent(m, -0.4, 9.8, z, 0.6, 1.0)
    fan(m, -4.6, 10.15, -9.3, 0.95)
    fan(m, -4.6, 10.15, -6.3, 0.95)
    m.box([-11.0, 10.2, -7.8], [3.4, 0.14, 4.6], "team", bevel=0.04)
    for side, x, turned in ((-1, -10.4, 0.10), (1, -0.4, -0.10)):
        with m.same("leaf"):
            m.place(x, 3.6, -3.3, turned)
            m.box([0, 0, 1.9], [0.7, 6.6, 3.7], "steel", "hazard", bevel=0.06)
            with m.only(0, 2):
                for y in (-1.9, 0.2, 2.2):
                    m.box([0, y, 1.9], [0.95, 0.45, 3.5], "gun", bottom=True, bevel=0.04)
            with m.only(0):
                for y in (-2.6, -1.2, 0.9, 2.8):
                    for d in (0.4, 1.4, 2.4, 3.4):
                        for side in (-1, 1):
                            m.tube([side * 0.35, y, d], [side * 0.40, y, d], 0.08, "gun", 6)
            m.place()
    # Inside it is dark.
    m.face([[-10.68, -0.5, -10.66], [-0.42, -0.5, -10.66], [-0.42, 7.24, -10.66], [-10.68, 7.24, -10.66]], "black")
    m.face([[-10.66, -0.5, -3.6], [-10.66, -0.5, -10.6], [-10.66, 7.24, -10.6], [-10.66, 7.24, -3.6]], "dark")
    m.face([[-0.44, -0.5, -10.6], [-0.44, -0.5, -3.6], [-0.44, 7.24, -3.6], [-0.44, 7.24, -10.6]], "dark")
    with m.only(0, 2):
        for z in (-4.6, -7.4):
            m.box([-0.5, 5.6, z], [0.14, 0.2, 1.0], "white_lamp", bottom=True)
    submarine(m, x0, -0.45)
    # The portal crane carries a missile to the open tubes.
    z = -0.9
    for x, foot in ((-12.7, 2.9), (2.0, 1.5)):
        for d in (-1.1, 1.1):
            m.tube([x, foot + 0.4, z + d * 1.35], [x, 11.0, z + d * 0.6], 0.24, "yellow", 4, False)
            with m.only(0, 2):
                m.box([x, foot + 0.3, z + d * 1.35], [0.8, 0.6, 0.9], "gun", bevel=0.05)
        with m.only(0, 2):
            m.box([x, foot + 0.05, 4.0], [0.22, 0.12, 15.0], "steel")
            m.tube([x, foot + 3.0, z - 1.25], [x, foot + 3.0, z + 1.25], 0.12, "yellow", 4, False)
            m.tube([x, foot + 3.0, z - 1.25], [x, 9.5, z + 0.8], 0.09, "yellow", 4, False)
    for d in (-0.75, 0.75):
        m.box([-5.35, 11.2, z + d], [16.4, 0.75, 0.35], "yellow", bottom=True, bevel=0.04)
    with m.only(0, 1):
        for x in np.arange(-12.4, 2.5, 1.9):
            m.box([x, 11.2, z], [0.18, 0.4, 1.2], "gun", bottom=True)
    m.box([x0 + 0.62, 11.9, z - 0.3], [2.4, 0.9, 2.0], "team", bevel=0.08)
    with m.only(0, 2):
        for d in (-0.2, 0.2):
            m.tube([x0 + 0.62 + d, 11.4, z - 0.3], [x0 + 0.62 + d, 8.6, z - 0.3], 0.04, "gun", 4, False)
        m.box([1.4, 10.1, z + 1.5], [1.5, 1.6, 1.3], "pale", bevel=0.06)
        m.face([[0.75, 9.9, z + 2.16], [2.05, 9.9, z + 2.16], [2.05, 10.7, z + 2.16], [0.75, 10.7, z + 2.16]], "glass")
    m.lathe([x0 + 0.62, 4.7, z - 0.3], [(0.40, 0), (0.40, 2.9), (0.28, 3.5), (0, 3.9)], ["missile", "red", "red"], 12)
    with m.only(0, 2):
        m.disc([x0 + 0.62, 4.7, z - 0.3], [0, -1, 0], 0.40, "dark", 12)
        m.lathe([x0 + 0.62, 6.9, z - 0.3], [(0.47, 0), (0.47, 0.25)], "gun", 12)
    # The bunker on the quay, lower than the vault, with the control room on it.
    m.box([8.55, 3.5, -7.4], [12.9, 4.2, 8.6], "concrete", "concrete", bevel=0.10, taper=(1, 0.96))
    m.box([8.55, 5.75, -7.4], [12.9, 0.5, 8.9], "concrete", "pale", bevel=0.08)
    m.box([10.6, 7.6, -8.6], [6.4, 3.3, 4.6], "enamel", bevel=0.08)
    m.box([10.6, 8.2, -8.6], [6.6, 1.1, 4.8], "glass")
    m.box([10.6, 9.45, -8.6], [7.2, 0.4, 5.4], "team", bevel=0.08, bottom=True)
    with m.only(0, 1):
        for x in np.arange(7.4, 14, 1.6):
            m.box([x, 8.2, -6.17], [0.14, 1.1, 0.10], "pale")
        parts.handrail(m, [[3.0, 6.0, -3.2], [14.7, 6.0, -3.2], [14.7, 6.0, -11.5]], 0.9)
    with m.only(0, 2):
        for x in (5.0, 9.0):
            with m.same("gate"):
                m.box([x, 2.9, -3.05], [2.6, 2.8, 0.3], "gun", "hazard", bevel=0.05)
                m.box([x, 4.6, -2.8], [3.0, 0.25, 0.9], "team", bottom=True, bevel=0.04)
        m.box([12.6, 3.6, -3.02], [1.7, 0.8, 0.12], "window")
        m.tube([12.6, 9.6, -9.6], [12.6, 14.6, -9.6], 0.10, "gun", 6)
        m.tube([11.4, 13.0, -9.6], [13.8, 13.0, -9.6], 0.06, "gun", 5)
        m.lathe([12.6, 14.6, -9.6], [(0.14, 0), (0.14, 0.22), (0, 0.32)], "lamp", 8)
        m.lathe([9.4, 9.65, -8.6], [(1.0, 0), (0.95, 0.9), (0.55, 1.45), (0, 1.6)], "pale", 12)
    flak(m, 4.8, 6.0, -5.6, 0.4)
    flak(m, -12.7, 2.9, 9.9, -0.3)
    # On the quay: two missiles on their wagon, crates, a hut, bollards and lamps.
    for x in (5.4, 6.7):
        with m.same("waiting"):
            m.loft([section(oval(r, r, 10), z, x, 2.75) for z, r in ((1.0, 0.48), (5.6, 0.48))], "missile", True)
            m.loft([section(oval(r, r, 10), z, x, 2.75) for z, r in ((5.6, 0.48), (6.2, 0.36), (6.7, 0.06))], "red", False)
    with m.only(0, 2):
        m.box([6.05, 2.05, 3.4], [2.8, 0.35, 5.0], "yellow", bottom=True, bevel=0.05)
        for x in (4.8, 7.3):
            for z in (2.0, 4.8):
                m.tube([x - 0.18, 1.88, z], [x + 0.18, 1.88, z], 0.38, "rubber", 10)
        m.box([11.8, 2.3, 8.6], [3.4, 1.6, 3.4], "enamel", "team", bevel=0.06, taper=(0.95, 0.95))
        m.box([10.05, 2.5, 8.6], [0.12, 0.6, 2.0], "glass")
        for x, y, z, w in ((11.6, 2.0, 3.6, 1.0), (12.9, 2.1, 3.4, 1.2), (12.2, 1.9, 2.1, 0.8), (11.7, 2.8, 3.6, 0.7)):
            m.box([x, y, z], [w, w, w], "wood", bevel=0.03)
        for x, y in ((-10.9, 2.9), (0.6, 1.5)):
            for z in (3.6, 7.0, 10.4):
                with m.same("bollard"):
                    m.lathe([x, y, z], [(0.2, 0), (0.2, 0.4), (0.32, 0.45), (0.28, 0.6)], "yellow", 8, cap="yellow")
    parts.cable(m, [[-10.9, 3.2, 7.0], [-9.4, 2.4, 7.3], [-6.5, 2.08, 7.8]], 0.06, "mooring")
    parts.cable(m, [[0.6, 1.8, 7.0], [-1.6, 1.9, 7.3], [-4.3, 2.08, 7.8]], 0.06, "mooring right")
    post(m, -12.0, 2.9, 11.6, 2.0, "lamp")
    for x, z in ((1.0, 11.5), (7.5, 11.5), (14.3, 11.5), (14.3, 5.0)):
        post(m, x, 1.5, z, 2.0)
    # Lines and stacked boxes on the quay, tyres along its edge, a rail behind.
    m.box([3.6, 1.51, 4.6], [0.22, 0.03, 13.0], "yellow")
    for z, paint in ((-0.4, "pale"), (1.0, "enamel")):
        with m.only(0, 2):
            m.box([12.4, 2.15, z], [3.6, 1.3, 1.2], paint, bevel=0.05)
    m.box([8.9, 1.51, 9.4], [3.0, 0.03, 3.6], "hazard")
    with m.only(0, 1):
        for z in (0.6, 3.2, 5.8, 8.4, 10.8):
            for x, way in ((-0.30, -1), (-10.42, 1)):
                with m.same("tyre"):
                    m.tube([x, 0.9, z], [x + 0.26 * way, 0.9, z], 0.52, "rubber", 10)
    with m.only(0):
        parts.handrail(m, [[14.8, 1.5, z] for z in np.linspace(-2.6, 11.4, 8)], 1.0, name="quay rail")
        parts.handrail(m, [[-14.7, 2.9, z] for z in np.linspace(-3.0, 11.4, 8)], 1.0, name="wall rail")
        parts.handrail(m, [[x0 - 1.26, 2.1, z] for z in np.linspace(-2.6, 2.6, 5)], 0.5, 0.02, name="deck rail")
        parts.ladder(m, [2.32, 1.9, -2.2], [2.32, 10.4, -1.6], 0.5, (0, 0, 1), name="crane ladder")
        for y in np.arange(0.4, 2.6, 0.45):
            m.box([x0 - 0.93, 2.1 + y, 5.4], [0.06, 0.05, 0.4], "steel")
        for x in np.arange(-14.0, 2.0, 1.45):
            m.box([x, 8.1, -3.10], [0.12, 0.9, 0.06], "gun")
    parts.ladder(m, [-0.22, -1.0, 9.0], [-0.22, 1.6, 9.0], 0.5, (0, 0, 1))
    return m


MODELS = {"submarine-pen": (submarine_pen, "buildings")}
