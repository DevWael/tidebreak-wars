"""The buildings of the national weapons that the asset pack does not have."""
import numpy as np

import parts
from make_models import Model, noise
from parts import ring
from shapes import Fine, Finish


# ---- Paint that only these buildings need ----

def winding(s, along=None):
    """Bright copper wire, wound closely around a ring."""
    along = s.a if along is None else along
    wire = np.sqrt(np.clip(1 - ((along / 0.26) % 1 * 2 - 1) ** 2, 0, 1))
    colour = np.array([0.66, 0.33, 0.14]) * (0.30 + 0.80 * wire)[..., None] * (0.86 + 0.28 * noise(s.P, 0.8, 97))[..., None]
    return colour, 0.34, 0.55, 0, 0.09 * wire


def coil(s):
    """The same wire on a post: its turns lie level."""
    return winding(s, s.b)


for paint in (winding, coil):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Parts that several of them have ----

def torus(m, x, y, z, radius, thick, material, name, sides=32, around=10, flat=1.0, far=True):
    """A ring that lies level. thick: the radius of what it is bent from, flat: how high that is for its width. far: also in the last level of detail."""
    for level, p, q in ((0, sides, around), (1, sides * 3 // 4, max(6, around * 3 // 4)), (2, sides // 2, 5), (3, sides // 3, 4))[:4 if far else 3]:
        with m.only(level), m.same(name):
            rows = [[[x + (radius + thick * np.cos(t)) * np.sin(a), y + thick * flat * np.sin(t), z + (radius + thick * np.cos(t)) * np.cos(a)] for a in np.linspace(0, 2 * np.pi, p, endpoint=False)] for t in np.linspace(-np.pi, np.pi, q + 1)]
            m.sheet(rows, material, True, 75, coarse=(range(q + 1), range(p + 1)))


def insulator(m, x, y, z, radius, high, ribs, name, material="plain", far=True, small=False):
    """A post of glazed discs. From far away it is a plain post, and a small one is that from near as well."""
    step, core = high / ribs, radius * 0.55
    discs = [(core, 0)] + [p for n in range(ribs) for p in ((radius, step * (n + 0.35)), (radius * 0.94, step * (n + 0.55)), (core, step * (n + 0.70)))] + [(core, high)]
    edges = [(core, 0)] + [p for n in range(ribs) for p in ((radius, step * (n + 0.45)), (core, step * (n + 0.75)))] + [(core, high)]
    with m.only(0), m.same(name):
        m.lathe([x, y, z], discs, material, 12)
    if not small:
        with m.only(1), m.same(name):
            m.lathe([x, y, z], edges, material, 8)
    with m.only(1 if small else 2, 3 if far else 2), m.same(name + " far"):
        m.lathe([x, y, z], [(radius * 0.8, 0), (radius * 0.8, high)], material, 8)


def ball(m, x, y, z, radius, material, sides=14):
    with m.only(0, 1):
        m.lathe([x, y, z], [(radius * np.cos(t), radius * np.sin(t)) for t in np.linspace(-np.pi / 2, np.pi / 2, 8)], material, sides)
    with m.only(2):
        m.lathe([x, y, z], [(0, -radius), (radius * 0.9, -radius * 0.42), (radius * 0.9, radius * 0.42), (0, radius)], material, sides)
    with m.only(3):
        m.lathe([x, y, z], [(0, -radius), (radius * 1.1, 0), (0, radius)], material, 4)


def dish(m, radius, deep, inside="enamel", outside="team", sides=32, ribs=0):
    """A bowl that looks up: its lowest point lies at 0. ribs: how many stand on its back."""
    for first, last, shares in ((0, 2, (0.0, 0.25, 0.5, 0.75, 1.0)), (3, 3, (0.0, 0.55, 1.0))):
        with m.only(first, last), m.same(f"bowl {radius}"):
            m.lathe([0, -0.22, 0], [(radius * t, deep * t * t) for t in shares], outside, sides)
            m.lathe([0, 0, 0], [(radius * t, deep * t * t) for t in shares[::-1]], inside, sides)
    with m.only(0, 2):
        m.lathe([0, deep, 0], [(radius, -0.24), (radius * 1.03, -0.16), (radius * 1.03, 0.06), (radius * 0.985, 0.06), (radius * 0.98, -0.05)], "gun", sides)
    for n in range(ribs):
        with m.same("dish rib"), m.only(0, 2):
            t = n * 2 * np.pi / ribs
            at = lambda r, y, a: [np.sin(t) * r + np.cos(t) * a, y, np.cos(t) * r - np.sin(t) * a]
            low = lambda s: deep * s * s - 0.22
            for a, b in ((0.18, 0.55), (0.55, 0.97)):
                p, q, drop, drop2 = radius * a, radius * b, 0.75 * (1.05 - a), 0.75 * (1.05 - b)
                m.face([at(p, low(a) - drop, 0.09), at(q, low(b) - drop2, 0.09), at(q, low(b), 0.09), at(p, low(a), 0.09)], "shadow")
                m.face([at(q, low(b) - drop2, -0.09), at(p, low(a) - drop, -0.09), at(p, low(a), -0.09), at(q, low(b), -0.09)], "shadow")
                m.face([at(p, low(a) - drop, -0.09), at(q, low(b) - drop2, -0.09), at(q, low(b) - drop2, 0.09), at(p, low(a) - drop, 0.09)], "shadow")


def orbital_uplink():
    """A great dish that looks up at what waits in orbit, in a fork on a round house with a ring of light. The dish turns."""
    m = Fine(1024, 4)
    m.slab(ring(8, 8.6, np.pi / 8), 0, 0.7, "concrete", bevel=0.07)
    with m.only(3):
        m.lathe([0, 0.7, 0], [(5.6, 0), (5.5, 3.0), (3.2, 3.95)], ["enamel", "team"], 20, cap="gun")
        m.lathe([0, 0.7, 0], [(5.65, 1.3), (5.65, 1.9)], "blue_glow", 20)
    with m.only(0, 2):
        m.lathe([0, 0.7, 0], [(6.0, 0), (6.0, 0.45), (5.55, 0.5)], ["concrete", "gun"], 28)
        m.lathe([0, 0.7, 0], [(5.55, 0.4), (5.5, 1.35), (5.38, 1.4), (5.38, 1.8), (5.5, 1.85), (5.35, 3.0), (4.75, 3.6), (3.2, 3.95)], ["enamel", "gun", "blue_glow", "gun", "enamel", "team", "enamel"], 28, cap="gun")
    for n in range(8):
        # Buttresses, and between them vents.
        m.place(0, 0, 0, n * np.pi / 4)
        with m.same("buttress"), m.only(0, 2):
            m.solid([[(a, y, z) for a, y, z in f] for f in (
                [(0.32, 1.1, 6.55), (0.32, 1.1, 5.2), (0.32, 3.9, 5.1), (0.32, 3.9, 5.5)], [(-0.32, 1.1, 5.2), (-0.32, 1.1, 6.55), (-0.32, 3.9, 5.5), (-0.32, 3.9, 5.1)],
                [(-0.32, 1.1, 6.55), (0.32, 1.1, 6.55), (0.32, 3.9, 5.5), (-0.32, 3.9, 5.5)], [(-0.32, 3.9, 5.5), (0.32, 3.9, 5.5), (0.32, 3.9, 5.1), (-0.32, 3.9, 5.1)])], "shadow", bevel=0.05)
        m.place(0, 0, 0, (n + 0.5) * np.pi / 4)
        with m.same("vent of the house"), m.only(0, 2):
            m.box([0, 3.12, 5.38], [1.5, 0.65, 0.16], "grille", bottom=True)
        with m.only(0), m.same("lamp of the pad"):
            m.lathe([0, 0.7, 7.5], [(0.13, 0), (0.10, 0.4), (0.18, 0.45), (0.15, 0.7)], ["gun", "gun", "white_lamp"], 8, cap="gun")
    m.place()
    with m.only(0):
        parts.ladder(m, [2.6, 0.7, 5.35], [2.6, 3.9, 4.9], 0.5, name="house ladder")
        turned = np.linspace(-2.6, 2.6, 15)
        parts.handrail(m, [[np.sin(t) * 4.5, 4.35, np.cos(t) * 4.5] for t in turned], 0.8, 0.035, "house rail")
        parts.handrail(m, [[np.sin(t) * 4.5, 4.35, np.cos(t) * 4.5] for t in turned], 0.4, 0.025, "house rail", False)
    # The door and its steps.
    with m.only(0, 2):
        m.box([0, 1.95, 6.3], [2.3, 2.5, 1.5], "enamel", "team", bevel=0.07, taper=(0.94, 0.85))
        m.box([0, 1.75, 7.02], [1.5, 1.8, 0.12], "gun", bevel=0.03)
        m.box([0, 0.80, 7.45], [1.9, 0.22, 0.8], "hazard")
    # The turning part: a heavy fork, and the dish between its arms.
    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 4.6, 0], [(2.9, 0), (2.9, 0.45), (2.6, 0.6)], ["steel", "gun"], 24, cap="gun")
    m.box([0, 5.65, -0.5], [6.6, 1.1, 2.6], "enamel", bottom=True, bevel=0.09)
    arm = [(-1.8, 5.2), (0.8, 5.2), (0.75, 6.2), (0.35, 7.9), (-0.2, 8.45), (-0.8, 8.45), (-1.3, 7.9), (-1.75, 6.2)]
    for side in (-1, 1):
        a, b = sorted((side * 2.75, side * 3.65))
        with m.same("arm" + str(side)):
            left, right = [(a, y, z) for z, y in arm][::-1], [(b, y, z) for z, y in arm][::-1]
            m.solid([right, left[::-1]] + [[left[n], left[(n + 1) % 8], right[(n + 1) % 8], right[n]] for n in range(8)], ["enamel", "enamel", "enamel", "team", "team", "team", "enamel", "enamel", "enamel", "enamel"], bevel=0.06)
        with m.same("pivot"), m.only(0, 2):
            m.tube([side * 2.3, 7.6, -0.45], [side * 3.85, 7.6, -0.45], 0.72, "gun", 14)
            m.disc([side * 3.86, 7.6, -0.45], [side, 0, 0], 0.5, "hazard", 12)
            m.box([side * 3.8, 5.9, -0.5], [0.5, 1.5, 1.2], "shadow", bevel=0.05)
    # The bowl stands far enough in front of its pivots to clear the arms.
    m.place(0, 9.0, 0.55, 0, 0.62)
    dish(m, 7.0, 2.5, ribs=12)
    m.lathe([0, -1.9, 0], [(1.5, 0), (1.7, 0.6), (2.4, 1.75), (2.4, 2.05)], ["shadow"], 16)
    m.box([0, -1.75, 0], [5.2, 0.9, 1.5], "shadow", bottom=True, bevel=0.06)
    # In its middle the horn with rings of light, and high above it the small mirror on four legs.
    m.lathe([0, 0.05, 0], [(1.75, 0.1), (1.7, 0.3), (1.35, 0.35)], ["gun", "blue_glow"], 20)
    with m.only(0, 2):
        m.lathe([0, 0.05, 0], [(1.0, 0), (0.75, 0.9), (0.42, 1.5), (0.42, 2.5), (0.62, 3.0), (0.50, 3.0), (0.1, 2.6)], ["gun", "gun", "gun", "gun", "gun", "blue_glow"], 14)
    for n in range(4):
        t = n * np.pi / 2 + np.pi / 4
        with m.same("strut"):
            m.beam([np.sin(t) * 4.9, 1.2, np.cos(t) * 4.9], [np.sin(t) * 0.6, 6.0, np.cos(t) * 0.6], 0.22, "steel")
    m.lathe([0, 5.7, 0], [(0.2, 0), (1.15, 0.35), (1.15, 0.55), (0.75, 0.95), (0.55, 1.6)], ["mirror", "gun", "team", "team"], 16, cap="team")
    with m.only(0, 2):
        ball(m, 0, 7.45, 0, 0.2, "lamp", 6)
    m.place()
    m.part = 0
    # Two smaller dishes, tanks with coolant and their pipes, a mast, and the machines that feed it.
    for x, z, a in ((-6.5, 5.0, -0.7), (6.5, 5.0, 0.7)):
        with m.same("small dish"):
            m.place(x, 0.7, z, a)
            with m.only(0, 2):
                m.lathe([0, 0, 0], [(0.75, 0), (0.75, 0.3), (0.42, 0.4), (0.34, 1.9)], ["gun", "gun", "shadow"], 10)
            with m.only(3):
                m.beam([0, 0, 0], [0, 2.1, 0], 0.7, "shadow")
            with m.only(0, 2):
                m.box([0, 2.0, -0.05], [0.7, 0.7, 0.7], "shadow", bevel=0.05)
            m.place(x, 2.75, z, a, 0.8)
            dish(m, 1.65, 0.6, sides=16)
            with m.only(0, 2):
                m.tube([0, 0, 0], [0, 1.25, 0], 0.07, "gun", 6)
                m.lathe([0, 1.2, 0], [(0.05, 0), (0.22, 0.1), (0.16, 0.35)], "team", 8, cap="gun")
    m.place()
    for x in (-6.9, -5.35):
        with m.same("tank"):
            m.lathe([x, 0.7, -5.4], [(0.72, 0), (0.72, 2.9), (0.62, 3.25), (0.36, 3.5), (0, 3.6)], ["enamel", "team", "team", "team"], 14)
            with m.only(0):
                for y in (0.5, 1.5, 2.5):
                    m.lathe([x, 0.7 + y, -5.4], [(0.72, 0), (0.77, 0.03), (0.77, 0.14), (0.72, 0.17)], "gun", 14)
            with m.only(0, 2):
                m.hose([[x, 1.2, -4.7], [x + 0.1, 1.2, -4.1], [x + 0.7, 1.2, -3.6], [x + 1.6, 1.3, -3.0]], 0.17, "steel", 8)
    with m.same("machine"):
        m.box([5.7, 1.65, -5.3], [2.8, 1.9, 2.0], "enamel", bevel=0.07)
        m.box([5.7, 1.65, -6.33], [2.2, 1.2, 0.08], "grille")
        with m.only(0, 2):
            for x in (5.0, 6.4):
                m.lathe([x, 2.6, -5.3], [(0.55, 0), (0.55, 0.22), (0.46, 0.24), (0.44, 0.05)], ["pale", "pale", "dark"], 14, cap="mesh")
    with m.only(0, 2):
        m.tube([3.4, 0.7, -6.9], [3.4, 11.0, -6.9], 0.16, "gun", 6, thin=0.06)
        for h, w in ((6.5, 0.9), (8.0, 0.7), (9.4, 0.5)):
            m.beam([3.4 - w, h, -6.9], [3.4 + w, h, -6.9], 0.08, "gun")
        ball(m, 3.4, 11.15, -6.9, 0.18, "lamp", 6)
    return m


def coil_ring(m, z, wide, high, long):
    """A heavy coil around the barrel, which lies along z: copper between two dark cheeks."""
    outline = parts.oval(wide, high, 16, 5)
    for a, b, grow, paint in ((-long / 2, long / 2, 1.0, "winding"), (-long / 2 - 0.16, -long / 2, 1.10, "gun"), (long / 2, long / 2 + 0.16, 1.10, "gun")):
        with m.only(0, 3 if paint == "winding" else 2):
            m.loft([parts.section([(x * grow, y * grow) for x, y in outline], z + a), parts.section([(x * grow, y * grow) for x, y in outline], z + b)], paint, ends="winding" if paint == "winding" else True)


def bank(m, x, z, name):
    """A bank of capacitors: six fat cans on a plinth, joined by bars of copper."""
    with m.same(name):
        m.box([x, 1.05, z], [5.0, 0.7, 3.0], "concrete", bevel=0.05)
        for a in (-1.6, 0, 1.6):
            for b in (-0.72, 0.72):
                with m.same("can of a bank"), m.only(0, 2):
                    m.lathe([x + a, 1.4, z + b], [(0.66, 0), (0.66, 0.35), (0.58, 0.40), (0.58, 2.7), (0.66, 2.75), (0.66, 3.15), (0.45, 3.35)], ["shadow", "gun", "coil", "gun", "team", "team"], 14, cap="team")
                insulator(m, x + a, 4.7, z + b, 0.20, 0.55, 3, "small insulator", far=False, small=True)
        with m.only(3):
            m.box([x, 2.9, z], [4.3, 3.0, 2.5], "coil", "team")
            m.box([x, 4.55, z], [4.0, 0.4, 2.3], "team")
        for b in (-0.72, 0.72):
            with m.only(0, 2):
                m.box([x, 5.32, z + b], [4.1, 0.16, 0.30], "winding", bottom=True, bevel=0.02)
        with m.only(0, 2):
            m.box([x, 5.32, z], [0.30, 0.16, 1.5], "winding", bottom=True)


def thunder_gun():
    """A railgun as long as a ship: two unbroken rails with light between them, held by copper coils. Its carriage turns, the barrel kicks back."""
    m = Fine(1024, 5)
    corner = [(-9, -11), (9, -11), (9, 7.6), (5.6, 11), (-5.6, 11), (-9, 7.6)][::-1]
    m.slab(corner, 0, 0.7, "concrete", bevel=0.07)
    # The track it turns on.
    with m.only(3):
        m.lathe([0, 0.7, 0], [(7.6, 0), (7.6, 0.1)], "gun", 24, cap="gun")
    with m.only(0, 2):
        m.lathe([0, 0.7, 0], [(7.7, 0), (7.7, 0.22), (7.35, 0.30), (7.15, 0.30), (7.0, 0.05), (5.9, 0.05)], ["hazard", "steel", "steel", "gun", "asphalt"], 32)
    for t in np.linspace(0, 2 * np.pi, 16, endpoint=False):
        with m.only(0), m.same("clamp"):
            m.place(0, 0, 0, t)
            m.box([0, 0.86, 7.85], [0.5, 0.32, 0.35], "gun", bevel=0.03)
    m.place()
    # Banks that store the charge, and the thick cables that take it to the middle.
    for x in (-5.9, 5.9):
        bank(m, x, -9.3, "bank")
        side = np.sign(x)
        for k, a in enumerate((-0.45, 0.45)):
            with m.same("feed"), m.only(0, 2):
                m.hose([[x - side * 2.4, 1.2, -9.3 + a], [x - side * 2.9, 1.25, -9.3 + a], [x - side * 3.4, 1.05, -9.25 + a], [side * (1.6 - 0.8 * k), 1.05, -9.0 + a * 0.6], [side * (1.4 - 0.8 * k), 1.05, -8.4], [side * (1.4 - 0.8 * k), 1.05, -7.9]], 0.36, "rubber", 8)
    with m.only(0, 2):
        m.box([0, 1.15, -7.95], [4.2, 0.9, 0.9], "shadow", bevel=0.06, taper=(0.92, 0.6))
    # Coolers in the front corners: three fans in a row, and a pipe down to the middle.
    for x in (-7.0, 7.0):
        with m.same("cooler" + str(x)):
            m.place(x, 0.7, 7.9, np.sign(x) * np.pi / 4)
            m.box([0, 0.2, 0], [4.2, 0.4, 2.3], "gun", bevel=0.04)
            m.box([0, 1.05, 0], [4.0, 1.3, 2.1], "enamel", bevel=0.07)
            m.box([0, 1.0, 1.07], [3.6, 0.95, 0.06], "grille")
            for a in (-1.25, 0, 1.25):
                with m.only(0, 2):
                    m.lathe([a, 1.7, 0], [(0.58, 0), (0.58, 0.28), (0.48, 0.30), (0.46, 0.05)], ["pale", "pale", "dark"], 14, cap="mesh")
            for a in (-0.8, 0.8):
                with m.only(0, 1):
                    m.hose([[a, 0.9, -1.0], [a, 0.9, -1.5], [a, 0.55, -1.85], [a, -0.1, -1.9]], 0.24, "steel", 8)
    m.place()
    m.part = 1
    # The carriage: a drum on rollers, two cheeks with the trunnions, and toothed wheels that lift the gun.
    m.lathe([0, 0.9, 0], [(6.45, 0), (6.45, 0.75), (5.5, 1.35)], ["team", "enamel"], 32, cap="enamel")
    for t in np.linspace(0, 2 * np.pi, 12, endpoint=False) + 0.26:
        with m.only(0, 1), m.same("roller"):
            m.place(0, 0, 0, t)
            m.box([0, 1.32, 6.75], [1.1, 0.55, 0.8], "shadow", bottom=True, bevel=0.04)
            with m.only(0):
                m.tube([0, 1.18, 6.75], [0, 1.18, 7.30], 0.26, "steel", 10)
    m.place()
    cheek = [(-4.6, 2.2), (-4.3, 4.2), (-1.9, 7.0), (-0.9, 7.9), (0.9, 7.9), (1.7, 7.0), (4.0, 3.2), (4.3, 2.2)]
    for side in (-1, 1):
        a, b = sorted((side * 2.05, side * 3.35))
        with m.same("cheek" + str(side)):
            left, right = [(a, y, z) for z, y in cheek], [(b, y, z) for z, y in cheek]
            faces = [right, left[::-1]] + [[left[n], left[(n + 1) % 8], right[(n + 1) % 8], right[n]] for n in range(8)]
            m.solid(faces, ["enamel", "enamel", "enamel", "enamel", "team", "team", "team", "enamel", "enamel", "enamel"], bevel=0.07)
        with m.same("gear"):
            # The wheel on the trunnion with its teeth, and the motor below that drives it.
            m.tube([side * 3.35, 6.6, 0], [side * 3.75, 6.6, 0], 1.55, "steel", 24)
            with m.only(0):
                m.tube([side * 3.75, 6.6, 0], [side * 3.95, 6.6, 0], 1.05, "gun", 16)
                m.tube([side * 3.95, 6.6, 0], [side * 4.10, 6.6, 0], 0.55, "hazard", 12)
            with m.only(1, 3):
                m.disc([side * 3.76, 6.6, 0], [side, 0, 0], 1.0, "gun", 12)
            with m.only(0):
                for t in np.linspace(0, 2 * np.pi, 24, endpoint=False):
                    spot = np.array([0, np.cos(t), np.sin(t)])
                    m.tube(np.array([side * 3.55, 6.6, 0]) + spot * 1.45, np.array([side * 3.55, 6.6, 0]) + spot * 1.78, 0.17, "steel", 4, False, thin=0.10)
            with m.only(0, 1):
                m.tube([side * 3.35, 4.62, 0.75], [side * 3.8, 4.62, 0.75], 0.52, "gun", 12)
            with m.only(0, 2):
                m.box([side * 3.95, 3.55, 1.0], [1.0, 2.6, 1.7], "shadow", bevel=0.06, taper=(0.9, 0.7))
        with m.same("vent"), m.only(0, 2):
            m.box([side * 3.40, 3.5, -2.4], [0.12, 1.7, 2.4], "grille")
    # On the drum: the cabin of the crew, hatches and rails.
    with m.only(0, 2):
        m.box([0, 3.0, 4.0], [2.5, 1.5, 1.6], "enamel", bevel=0.08, taper=(0.85, 0.7), shift=(0, -0.15))
        m.face([[-0.95, 3.05, 4.66], [0.95, 3.05, 4.66], [0.90, 3.55, 4.50], [-0.90, 3.55, 4.50]], "glass")
        for x in (-4.6, 4.6):
            with m.same("locker"):
                m.box([x, 2.6, 0.9], [0.9, 0.75, 2.2], "shadow", bevel=0.05)
    for x in (-3.4, 3.4):
        parts.hatch(m, x, 2.25, 3.6, 0.42)
    for side in (-1, 1):
        turned = np.linspace(0.55, 2.4, 9) * side
        parts.handrail(m, [[np.sin(t) * 5.75, 2.05, np.cos(t) * 5.75] for t in turned], 0.85, 0.045, "drum rail" + str(side))
    # What follows lies along the barrel: 0 is the trunnion, and the shot leaves 13.5 m in front of it.
    m.place(0, 6.6, 0, 0, -0.3007)
    cradle = lambda grow, z: parts.section([(x * grow, y * grow) for x, y in parts.oval(1.95, 1.65, 16, 5)], z)
    m.loft([cradle(1.0, -2.6), cradle(1.0, 1.3), cradle(0.84, 2.3)], "enamel", ends="gun", crease=25)
    # The breech: a great block with a band of light, ribs, and a door at its end.
    m.loft([cradle(0.86, -7.0), cradle(1.12, -6.4), cradle(1.12, -3.3), cradle(0.96, -2.6)], "enamel", ends="gun", crease=25)
    m.box([0, 1.90, -4.85], [2.6, 0.16, 2.7], "team", bevel=0.05)
    for z in (-6.05, -3.6):
        with m.same("rib"):
            m.loft([cradle(1.20, z - 0.2), cradle(1.20, z + 0.2)], "gun")
    with m.only(0, 2):
        m.tube([0, 0, -7.0], [0, 0, -7.35], 1.0, "steel", 18)
    m.tube([0, 0, -7.35], [0, 0, -7.45], 0.62, "blue_glow", 14)
    for side in (-1, 1):
        with m.same("breech cable"), m.only(0, 1):
            m.hose([[side * 1.9, -0.7, -5.4], [side * 2.7, -1.0, -5.3], [side * 3.0, -2.0, -5.0], [side * 2.6, -3.6, -4.2], [side * 2.2, -3.6, -3.4]], 0.27, "rubber", 8)
    m.part = 2
    for side in (-1, 1):
        with m.same("great rail"):
            m.box([side * 0.86, 0, 6.6], [0.92, 1.50, 13.2], "steel", bottom=True, bevel=0.05)
            with m.only(0, 2):
                m.box([side * 0.86, 0.79, 6.9], [0.62, 0.14, 12.4], "enamel", bevel=0.03)
        with m.same("prong"):
            m.box([side * 1.0, 0, 12.35], [1.25, 2.1, 2.3], "team", bottom=True, bevel=0.09)
            m.box([side * 0.62, 0, 12.62], [0.50, 1.3, 1.5], "gun", bottom=True)
    m.box([0, 0, 6.9], [0.86, 0.9, 12.9], "blue_glow", bottom=True)
    m.box([0, -0.95, 6.3], [1.3, 0.55, 11.2], "gun", bottom=True, bevel=0.04)
    for n, z in enumerate((4.35, 6.75, 9.0)):
        grow = 1 - 0.06 * n
        coil_ring(m, z, 1.78 * grow, 1.48 * grow, 0.95 - 0.10 * n)
    m.part = 1
    m.place()
    m.part = 0
    return m


def wing(m, root, tip, chord0, chord1, sweep, thick, y, material, rise=0.0):
    """Half a wing on each side. root and tip: distance from the middle; sweep: how far its tip lies back. The nose looks along +z."""
    for side in (1, -1):
        p = lambda x, z, h: [side * x, y + h + (rise * (x - root) / (tip - root)), z]
        a, b = (root, chord0 / 2), (tip, -sweep + chord1 / 2)
        c, d = (tip, -sweep - chord1 / 2), (root, -chord0 / 2)
        up = [p(*a, thick / 2), p(*b, thick / 5), p(*c, thick / 5), p(*d, thick / 2)]
        low = [p(*a, -thick / 2), p(*b, -thick / 5), p(*c, -thick / 5), p(*d, -thick / 2)]
        m.face(up if side > 0 else up[::-1], material)
        m.face(low[::-1] if side > 0 else low, material)
        for n in range(3):
            q = [low[n], low[n + 1], up[n + 1], up[n]]
            m.face(q if side > 0 else q[::-1], material)


def bomber():
    """Four pairs of propellers, wings swept back, and a belly for one bomb. The propellers are the part that spins."""
    m = Model(1024, 7)
    m.place(0, 0, 0, 0, np.pi / 2)
    m.lathe([0, 0, 0], [(0.15, -23), (0.9, -19), (1.75, -9), (1.9, 0), (1.9, 13), (1.6, 17.5), (0.95, 20.4), (0, 21.6)], ["enamel", "enamel", "enamel", "enamel", "enamel", "window", "enamel"], 16)
    m.place()
    wing(m, 1.2, 25, 7.2, 2.8, 12.5, 0.9, 0.5, "enamel", 0.8)
    wing(m, 0.4, 8.2, 3.8, 1.8, 3.6, 0.4, 1.1, "team")
    for part in m.faces[-10:]:
        part["points"] = part["points"] + [0, 0, -19.0]
    m.face([[0.16, 1.2, -15.5], [0.16, 1.2, -21.5], [0.16, 7.6, -23.0], [0.16, 7.6, -20.4]], "team")
    m.face([[-0.16, 1.2, -21.5], [-0.16, 1.2, -15.5], [-0.16, 7.6, -20.4], [-0.16, 7.6, -23.0]], "team")
    for x, z in ((8.0, 0.8), (-8.0, 0.8), (15.5, -3.2), (-15.5, -3.2)):
        m.tube([x, 0.6, z - 2.5], [x, 0.6, z + 3.2], 0.85, "steel", 12)
    # Under its belly: the bay for the bomb.
    m.box([0, -1.7, 2.0], [2.6, 0.7, 11.0], "steel", bottom=True)
    return m


def great_bomb():
    m = Model(512, 8)
    m.lathe([0, 0, 0], [(0, -4.2), (0.9, -3.4), (1.25, -1.8), (1.25, 1.6), (0.75, 3.2), (0.5, 4.0)], ["red", "missile", "missile", "missile", "dark"], 16, cap="dark")
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2)
        for flip in (1, -1):
            fin = [[flip * 0.05, 2.4, 0.7], [flip * 0.05, 2.9, 1.9], [flip * 0.05, 4.3, 1.9], [flip * 0.05, 4.2, 0.5]]
            m.face(fin if flip < 0 else fin[::-1], "steel")
    return m


def monsoon_tower():
    """A coil as high as a lighthouse: a cone of thick copper around its foot, a wound column, two rings that turn, and a great smooth ring on top."""
    m = Fine(1024, 10)
    m.slab(ring(8, 8.6, np.pi / 8), 0, 0.6, "concrete", bevel=0.07)
    m.lathe([0, 0.6, 0], [(6.0, 0), (5.9, 0.75), (5.5, 1.0)], ["enamel", "team"], 28, cap="enamel")
    # The first coil: four turns as thick as a man, each narrower and higher than the one below, on combs of insulators.
    for n in range(4):
        torus(m, 0, 2.35 + 0.78 * n, 0, 4.75 - 0.72 * n, 0.40, "winding", "turn " + str(n), 32, 8, far=False)
    with m.only(3):
        m.lathe([0, 1.6, 0], [(5.1, 0), (5.1, 0.9), (2.4, 3.9)], "coil", 20)
    for t in np.arange(6) * np.pi / 3:
        m.place(0, 0, 0, t)
        with m.same("comb"), m.only(0, 2):
            m.solid([[(a, 1.6, 5.35), (b, 1.6, 5.35), (b, 2.5, 5.35), (a, 2.5, 5.35)] for a, b in ((-0.22, 0.22),)] +
                    [[(-0.22, 2.5, 5.35), (0.22, 2.5, 5.35), (0.22, 5.1, 2.95), (-0.22, 5.1, 2.95)]] +
                    [[(0.22, 1.6, 5.35), (0.22, 1.6, 2.0), (0.22, 5.1, 2.0), (0.22, 5.1, 2.95), (0.22, 2.5, 5.35)], [(-0.22, 1.6, 2.0), (-0.22, 1.6, 5.35), (-0.22, 2.5, 5.35), (-0.22, 5.1, 2.95), (-0.22, 5.1, 2.0)], [(-0.22, 5.1, 2.95), (0.22, 5.1, 2.95), (0.22, 5.1, 2.0), (-0.22, 5.1, 2.0)]], "shadow")
    m.place()
    # The second coil: a column wound with thin wire, with collars of dark metal.
    m.lathe([0, 1.6, 0], [(2.3, 0), (2.3, 3.7), (1.95, 4.0), (1.62, 4.0), (1.42, 10.4), (1.75, 10.5), (1.75, 11.1), (1.2, 11.3), (1.2, 12.2)], ["gun", "gun", "gun", "coil", "gun", "gun", "gun", "gun"], 20)
    # The ring on top: smooth and thick, so that the charge gathers there.
    torus(m, 0, 14.3, 0, 2.75, 1.0, "team", "crown", 32, 12, 0.85)
    m.lathe([0, 14.3, 0], [(2.1, 0.35), (1.0, 0.65)], "pale", 20, cap="gun")
    with m.only(3):
        m.beam([0, 19.1, 0], [0, 22.6, 0], 0.22, "gun")
    insulator(m, 0, 14.9, 0, 0.85, 2.3, 5, "crown insulator")
    ball(m, 0, 18.1, 0, 1.15, "blue_glow")
    with m.only(0, 2):
        m.lathe([0, 17.05, 0], [(0.5, 0), (0.95, 0.25), (0.95, 0.4)], "gun", 14)
    with m.only(0, 2):
        m.lathe([0, 19.1, 0], [(0.42, 0), (0.30, 0.25), (0.16, 0.5), (0.03, 3.6)], ["gun", "gun", "steel"], 8)
    # Two rings that turn around the column, each on three arms with balls of light.
    m.part = 3
    for h, r, thick, name in ((8.0, 4.5, 0.52, "wide"), (11.2, 3.35, 0.38, "narrow")):
        torus(m, 0, h, 0, r, thick, "winding", name, 32, 8)
        with m.only(0, 2):
            m.lathe([0, h, 0], [(1.7, -0.4), (2.0, -0.3), (2.0, 0.3), (1.7, 0.4)], "gun", 16)
        for t in np.arange(3) * 2 * np.pi / 3 + h:
            m.place(0, h, 0, t)
            with m.same("arm" + name):
                with m.only(0, 2):
                    m.tube([0, 0, 1.9], [0, 0, r - thick], 0.17, "plain", 8, ends=False)
                with m.only(0, 1):
                    for k in np.linspace(2.2, r - thick - 0.2, 5 if r > 4 else 3):
                        m.tube([0, 0, k - 0.06], [0, 0, k + 0.06], 0.34, "plain", 10)
                with m.only(0, 2):
                    m.lathe([0, thick * 0.8, r], [(0.36, 0), (0.30, 0.35)], "gun", 8)
                ball(m, 0, thick * 0.8 + 0.72, r, 0.60 if r > 4 else 0.50, "blue_glow", 12)
        m.place()
    m.part = 0
    # Around it: two transformers and two posts where the first sparks jump, all tied to the foot with thick cables.
    for t in (np.pi / 4, np.pi * 5 / 4):
        m.place(0, 0, 0, t)
        with m.same("transformer"):
            m.box([0, 1.75, 7.0], [3.0, 2.1, 1.5], "enamel", bevel=0.07)
            m.box([0, 2.88, 7.0], [2.5, 0.2, 1.2], "team", bevel=0.05)
            with m.only(0, 2):
                m.box([0, 1.7, 7.83], [2.5, 1.5, 0.2], "grille")
                for side in (-1, 1):
                    m.box([side * 1.62, 1.7, 7.0], [0.26, 1.6, 1.2], "grille")
            for x in (-0.75, 0.75):
                insulator(m, x, 2.95, 7.0, 0.30, 1.3, 5, "bushing", far=False, small=True)
                with m.only(0, 2):
                    ball(m, x, 4.38, 7.0, 0.22, "winding", 8)
            with m.only(0, 2):
                m.hose([[-0.75, 4.4, 7.0], [-0.72, 4.5, 6.4], [-0.6, 3.7, 5.6], [-0.5, 2.6, 5.1]], 0.10, "winding", 6)
                m.hose([[0.75, 4.4, 7.0], [0.72, 4.5, 6.4], [0.6, 3.7, 5.6], [0.5, 2.6, 5.1]], 0.10, "winding", 6)
    for t in (np.pi * 3 / 4, np.pi * 7 / 4):
        m.place(0, 0, 0, t)
        with m.same("spark post"):
            with m.only(3):
                m.tube([0, 0.6, 7.05], [0, 4.6, 7.05], 0.5, "plain", 4, False)
            with m.only(0, 2):
                m.lathe([0, 0.6, 7.05], [(0.95, 0), (0.90, 0.5), (0.6, 0.65)], ["gun", "team"], 14, cap="gun")
            insulator(m, 0, 1.25, 7.05, 0.52, 3.2, 7, "post", far=False)
            with m.only(0, 2):
                m.lathe([0, 4.4, 7.05], [(0.30, 0), (0.55, 0.12), (0.55, 0.3)], "gun", 12)
            ball(m, 0, 5.25, 7.05, 0.68, "blue_glow", 12)
        for x in (-0.55, 0.55):
            with m.same("earth cable"), m.only(0, 2):
                m.hose([[x, 1.0, 6.9], [x * 1.6, 0.78, 6.6], [x * 1.9, 0.78, 6.2], [x * 1.6, 1.0, 5.7]], 0.17, "rubber", 6)
    m.place()
    # The house of the crew, low against the foot.
    m.box([0, 1.45, 6.75], [2.6, 1.7, 1.6], "concrete", bevel=0.06, taper=(0.94, 0.85))
    with m.only(0, 2):
        m.box([0, 2.38, 6.7], [2.8, 0.18, 1.7], "shadow", bevel=0.04)
        m.box([-0.45, 1.75, 7.52], [1.2, 0.5, 0.08], "window")
        m.box([0.75, 1.3, 7.55], [0.6, 1.2, 0.06], "gun")
    m.place()
    return m


MODELS = {"orbital-uplink": (orbital_uplink, "buildings"), "thunder-gun": (thunder_gun, "buildings"), "monsoon-tower": (monsoon_tower, "buildings"),
          "bomber": (bomber, "powers"), "great-bomb": (great_bomb, "powers")}
