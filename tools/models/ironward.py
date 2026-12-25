"""Buildings of the Soviet Union that are made here: brick, iron and rivets. Red paint on them takes the colour of the side."""
import numpy as np

import parts
from make_models import lattice, noise, smooth
from parts import ring
from shapes import Fine, Finish


def brick(s):
    """Courses of brown brick, each set off against the one below, with soot."""
    row = np.floor(s.b / 0.19)
    a = s.a + (row % 2) * 0.23
    joint = np.maximum(np.abs(a / 0.46 % 1 - 0.5) > 0.465, np.abs(s.b / 0.19 % 1 - 0.5) > 0.42)
    tone = lattice(np.stack([np.floor(a / 0.46), row, row * 0 + round(s.wide * 7)], -1), 83)
    colour = np.array([0.315, 0.252, 0.212]) * (0.62 + 0.75 * tone)[..., None] * (0.8 + 0.4 * noise(s.P, 1.4, 84))[..., None]
    colour = np.where(joint[..., None], np.array([0.19, 0.175, 0.16]), colour)
    foot = 0.75 + 0.25 * smooth(0.0, 1.0, s.b)
    return colour * foot[..., None], 0.93, 0.0, 0, -0.018 * joint


def iron(s, base=(0.135, 0.130, 0.128)):
    """Dark plates with a row of rivets along each edge."""
    colour, rough, metal, glow, bump = Finish.gun(s, base)
    side = np.minimum(np.abs(s.b), np.abs(s.high - s.b))
    rivet = (np.hypot((s.a + 0.14) % 0.28 - 0.14, side - 0.11) < 0.045) * (s.high > 0.35)
    rust = smooth(0.58, 0.82, noise(s.P, 0.7, 86)) * 0.45
    colour = colour * (1 - rust[..., None]) + np.array([0.20, 0.155, 0.11]) * rust[..., None]
    return colour * (1 + 0.9 * rivet)[..., None], 0.6, 0.45, glow, bump + 0.02 * rivet


def bronze(s):
    """Yellow metal, not so red that it would take the side's colour."""
    return Finish.gun(s, (0.37, 0.305, 0.13))


def brine(s):
    """Burning brine: amber, so that the side's colour does not change it."""
    fire = noise(s.P, 0.7, 88)
    return np.array([1.0, 0.80, 0.26]) * (0.35 + 0.8 * fire)[..., None], 0.7, 0.0, 0.10 + 0.40 * fire, 0


Finish.brick, Finish.iron, Finish.bronze, Finish.brine = map(staticmethod, (brick, iron, bronze, brine))


def flange(m, centre, way, radius):
    """A thick ring with bolts where two pipes meet."""
    centre, way = np.asarray(centre, float), np.asarray(way, float)
    with m.only(0, 2), m.same(f"flange {radius}"):
        m.tube(centre - way * 0.09, centre + way * 0.09, radius * 1.35, "gun", 12)


def extractor():
    """A round bunker over a vent. A drill goes down through its middle, and a flywheel on top of it turns the drill."""
    m = Fine(1024, 31)
    m.slab(ring(8, 6.4, np.pi / 8), 0, 0.5, "concrete", inset=0.02, bevel=0.07)
    # The drum: a foot of iron, brick, a belt of armour with slits, and a roof of plates.
    m.lathe([0, 0.5, 0], [(3.75, 0), (3.75, 0.45), (3.5, 0.6)], "iron", 24)
    m.lathe([0, 0.5, 0], [(3.4, 0.6), (3.4, 2.3)], "brick", 24)
    m.lathe([0, 0.5, 0], [(3.4, 2.3), (3.72, 2.4), (3.72, 3.3)], "iron", 24)
    m.lathe([0, 0.5, 0], [(3.72, 3.3), (3.86, 3.36), (3.86, 3.62), (3.6, 3.72)], "red", 24)
    m.lathe([0, 0.5, 0], [(3.6, 3.72), (1.9, 4.25)], "iron", 24)
    for n in range(8):
        m.place(0, 0.5, 0, (n + 0.5) * np.pi / 4)
        with m.same("rib"):
            m.box([0, 1.1, 3.62], [0.62, 2.2, 0.75], "brick", "iron", bevel=0.05, taper=(1, 0.75))
        with m.only(0, 2), m.same("roof rib"):
            m.tube([0, 3.80, 3.5], [0, 4.33, 1.9], 0.09, "gun", 4, False)
        m.place(0, 0.5, 0, n * np.pi / 4)
        if n:
            with m.only(0, 2), m.same("slit"):
                m.box([0, 2.86, 3.75], [1.25, 0.58, 0.42], "gun", "red", bevel=0.05)
                m.face([[-0.48, 2.74, 3.97], [0.48, 2.74, 3.97], [0.48, 2.94, 3.97], [-0.48, 2.94, 3.97]], "black")
    # The gate in front, with a roof over it.
    m.place()
    m.box([0, 1.55, 3.7], [1.9, 2.1, 0.8], "iron", bevel=0.05)
    m.box([0, 2.78, 3.95], [2.3, 0.22, 1.5], "red", bottom=True, bevel=0.05)
    with m.only(0, 2):
        m.box([0, 1.45, 4.12], [1.3, 1.75, 0.12], "steel", bevel=0.03)
        for x in (-0.95, 0.95):
            m.tube([x, 0.5, 4.5], [x, 2.7, 4.5], 0.07, "gun", 6, ends=False)
        m.box([0, 0.58, 5.0], [1.7, 0.16, 1.1], "iron", "grille")
        with m.only(0):
            m.tube([-0.16, 1.0, 4.2], [-0.16, 1.9, 4.2], 0.03, "steel", 5)
            for y in (0.95, 1.95):
                m.box([0.5, y, 4.2], [0.35, 0.14, 0.08], "gun")
    # The head of the drill: brine glows in the well below it, and four legs of iron hold the bearing.
    m.lathe([0, 0, 0], [(2.05, 4.55), (2.05, 5.0), (1.76, 5.0)], ["gun", "red"], 20)
    m.lathe([0, 0, 0], [(1.76, 4.82), (0.8, 4.86)], "brine", 16)
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(0.80, 4.8), (0.80, 5.6), (0.95, 5.7), (0.95, 6.15)], ["steel", "gun"], 14)
    for n in range(4):
        m.place(0, 0, 0, (n + 0.5) * np.pi / 2)
        with m.only(0, 2), m.same("leg"):
            m.tube([0, 4.75, 2.4], [0, 6.0, 0.85], 0.17, "iron", 4, False)
    m.place()
    # The flywheel turns around the drill.
    m.part = 3
    y = 6.5
    with m.only(0, 2):
        m.lathe([0, y, 0], [(2.45, -0.28), (3.02, -0.28), (3.10, -0.2), (3.10, 0.2), (3.02, 0.28), (2.45, 0.28), (2.45, -0.28)], ["gun", "red", "gun", "red", "red", "gun"], 28)
    with m.only(3):
        m.lathe([0, y, 0], [(3.10, -0.28), (3.10, 0.28), (2.45, 0.28)], ["gun", "red"], 24)
    with m.only(0):
        for t in np.arange(40) * np.pi / 20:
            m.place(0, y, 0, t)
            with m.same("tooth"):
                m.box([0, 0, 3.15], [0.22, 0.34, 0.16], "gun", bottom=True)
        m.place()
    for n in range(6):
        m.place(0, y, 0, n * np.pi / 3)
        with m.same("spoke"):
            with m.only(0, 2):
                m.box([0, 0, 1.55], [0.42, 0.26, 2.0], "steel", bottom=True, taper=(0.7, 1))
            with m.only(3):
                m.face([[-0.2, 0.13, 2.5], [0.2, 0.13, 2.5], [0.2, 0.13, 0.6], [-0.2, 0.13, 0.6]], "steel")
        with m.only(0, 1), m.same("weight"):
            m.box([0, 0.33, 2.75], [0.5, 0.14, 0.36], "bronze", bevel=0.03)
    m.place()
    m.lathe([0, y, 0], [(0.85, -0.34), (0.85, 0.34), (0.60, 0.45)], ["gun", "bronze"], 16)
    m.tube([0, y + 0.4, 0], [0, 8.4, 0], 0.30, "steel", 10)
    with m.only(0, 2):       # the thread of the drill
        turns = np.linspace(0, 4 * 2 * np.pi, 33)
        rows = [[[np.sin(t) * r, y + 0.5 + t * 0.055 + d, np.cos(t) * r] for t in turns] for r, d in ((0.28, -0.05), (0.52, 0), (0.28, 0.05))]
        m.sheet(rows, "gun", False, 60, coarse=(range(3), range(0, 33, 2)))
    m.part = 0
    # A portal over the wheel presses the drill down: two legs, a beam, and a cylinder of steam in the middle.
    for side in (-1, 1):
        with m.same("portal"):
            m.tube([side * 3.42, 4.1, 0.55], [side * 3.42, 8.4, 0.22], 0.17, "iron", 4, False)
            m.tube([side * 3.42, 4.1, -0.55], [side * 3.42, 8.4, -0.22], 0.17, "iron", 4, False)
            with m.only(0, 2):
                m.box([side * 3.42, 4.2, 0], [0.7, 0.4, 1.7], "gun", bevel=0.04)
                m.box([side * 3.42, 6.1, 0], [0.16, 0.16, 0.8], "iron", bottom=True)
                m.tube([side * 3.3, 7.4, 0], [side * 2.3, 8.35, 0], 0.11, "iron", 4, False)
    m.box([0, 8.6, 0], [7.5, 0.5, 0.75], "iron", "red", bottom=True, bevel=0.05)
    m.lathe([0, 0, 0], [(0.62, 8.25), (0.78, 8.35), (0.78, 9.9), (0.25, 10.3)], ["gun", "red", "bronze"], 16, cap="gun")
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(0.84, 9.0), (0.84, 9.2)], "gun", 16)
        m.tube([0, 10.3, 0], [0, 11.0, 0], 0.05, "gun", 5)
        m.lathe([0, 11.0, 0], [(0.12, 0), (0.12, 0.18), (0, 0.26)], "lamp", 8)
    # The boiler behind, with its chimney of brick. Steam goes up to the cylinder.
    m.box([0, 1.05, -4.85], [3.6, 1.1, 1.7], "brick", "iron", bevel=0.05)
    m.tube([-1.75, 2.35, -4.75], [1.75, 2.35, -4.75], 0.85, "red", 16)
    with m.only(0, 2):
        for x in (-1.3, 0, 1.3):
            with m.same("strap"):
                m.tube([x - 0.08, 2.35, -4.75], [x + 0.08, 2.35, -4.75], 0.90, "gun", 16)
        m.box([-1.05, 1.0, -5.72], [0.9, 0.6, 0.1], "gun", bevel=0.03)
        m.face([[-0.75, 0.8, -5.78], [-1.35, 0.8, -5.78], [-1.35, 1.15, -5.78], [-0.75, 1.15, -5.78]], "brine")
    m.lathe([1.05, 0, -5.0], [(0.62, 3.05), (0.62, 3.35), (0.50, 3.4), (0.42, 8.4)], ["iron", "iron", "brick"], 12, cap="brine")
    with m.only(0, 2):
        m.lathe([1.05, 0, -5.0], [(0.42, 8.4), (0.58, 8.5), (0.58, 8.9), (0.36, 8.9)], "iron", 12, cap="brine")
    with m.only(0, 2):
        for y in (4.9, 6.5):
            m.lathe([1.05, 0, -5.0], [(0.53, y), (0.52, y + 0.16)], "gun", 12)
        m.hose([[-1.0, 3.1, -4.75], [-1.0, 4.4, -4.65], [-1.0, 7.9, -4.3], [-0.9, 8.9, -3.7], [-0.6, 9.3, -1.6], [-0.3, 9.4, -0.6]], 0.17, "bronze", 8)
    # The tank for the brine in front, with a pane that shows how full it is, and thick pipes from the drum.
    for x, z, high in ((4.0, 3.15, 3.1), (-4.0, 3.15, 2.4)):
        m.lathe([x, 0.5, z], [(1.05, 0), (1.05, high)], "iron", 16)
        with m.only(3):
            m.lathe([x, 0.5, z], [(1.12, high), (0, high + 0.55)], "red", 16)
        with m.only(0, 2):
            m.lathe([x, 0.5, z], [(1.12, high), (1.12, high + 0.18), (0.7, high + 0.45), (0, high + 0.55)], "red", 16)
            for y in (0.0, high * 0.5):
                m.lathe([x, 0.5 + y, z], [(1.12, 0), (1.12, 0.16)], "gun", 16)
            m.box([x, 0.5 + high * 0.75, z + 1.02], [0.36, 0.85, 0.16], "gun", bevel=0.03)
            m.face([[x - 0.1, 0.2 + high * 0.75, z + 1.105], [x + 0.1, 0.2 + high * 0.75, z + 1.105], [x + 0.1, 0.8 + high * 0.75, z + 1.105], [x - 0.1, 0.8 + high * 0.75, z + 1.105]], "brine")
            m.lathe([x, high + 1.0, z], [(0.2, 0), (0.2, 0.25)], "gun", 8, cap="gun")
        with m.only(0, 2):
            m.hose([[x * 1.0, high + 1.1, z], [x * 0.98, high + 1.55, z * 0.95], [x * 0.85, high + 1.7, z * 0.8], [x * 0.72, 4.25, z * 0.62], [x * 0.62, 3.9, z * 0.52]], 0.2, "steel", 8)
    for _ in m.both("pipe"):
        # Large pipes out of the walls and into the ground.
        with m.only(0, 2):
            m.hose([[3.4, 2.0, -1.45], [4.4, 2.0, -1.9], [4.95, 1.85, -2.1], [5.15, 1.4, -2.2], [5.15, 0.45, -2.2]], 0.42, "steel", 12)
        with m.only(3):
            m.hose([[3.4, 2.0, -1.45], [4.8, 2.0, -2.05], [5.15, 0.45, -2.2]], 0.42, "steel", 8)
        flange(m, [3.95, 2.0, -1.7], [0.914, 0, -0.406], 0.42)
        flange(m, [5.15, 0.75, -2.2], [0, 1, 0], 0.42)
        with m.only(0, 1):
            m.hose([[5.15, 1.45, -1.75], [5.15, 1.45, -1.35]], 0.05, "gun", 5)
            circle = [[5.15 + np.cos(t) * 0.34, 1.45 + np.sin(t) * 0.34, -1.35] for t in np.linspace(0, 2 * np.pi, 11)]
            m.hose(circle, 0.05, "red", 5)
    with m.only(0):
        parts.ladder(m, [-2.45, 0.5, 3.0], [-2.45, 4.1, 2.95], 0.45, (0.77, 0, 0.63), name="roof ladder")
        for n in range(16):
            m.place(0, 0, 0, (n + 0.25) * np.pi / 8)
            with m.same("roof bolt"):
                m.lathe([0, 4.2, 3.72], [(0.09, 0), (0.07, 0.07)], "gun", 6, cap="gun")
        m.place()
        for t in np.arange(12) * np.pi / 6:
            m.lathe([np.sin(t) * 1.92, 5.0, np.cos(t) * 1.92], [(0.08, 0), (0.07, 0.07)], "gun", 5, cap="gun")
    # Sacks of sand beside the gate, barrels, and lamps.
    with m.only(0, 1):
        for x, z in ((-2.4, -5.0), (-3.05, -4.7)):
            with m.same("barrel"):
                m.lathe([x, 0.5, z], [(0.3, 0), (0.3, 0.9)], "red", 10, cap="gun")
    with m.only(0):
        for x in (-2.0, 2.0):
            for n, (dx, y, dz) in enumerate(((-0.4, 0.66, 0), (0.4, 0.66, 0.05), (0, 0.95, 0))):
                with m.same("sack"):
                    m.box([x + dx, y, 5.15 + dz], [0.78, 0.30, 0.46], "canvas", bevel=0.10)
    with m.only(0, 2):
        for x in (-1.25, 1.25):
            with m.same("gate lamp"):
                m.lathe([x, 2.2, 4.15], [(0.13, 0), (0.13, 0.22), (0.0, 0.3)], ["white_lamp", "gun"], 8)
    return m


MODELS = {"ironward-extractor": (extractor, "buildings")}
