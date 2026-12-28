"""National weapons that are a place where something is kept: aircraft, submarines, drones."""
import numpy as np

import model_parts as parts
from make_models import noise, smooth
from model_parts import oval, ring, section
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


def wing(m, stations, material, count=10):
    """A wing to the side with x > 0. stations: (x, y, z of its front edge, depth, thickness)."""
    rows = []
    for x, y, front, chord, thick in stations:
        turned = np.linspace(-np.pi, np.pi, count, endpoint=False)
        # From the back edge over the top to the front, and back below.
        rows.append([[x, y - np.sin(t) * thick / 2 * (0.35 + 0.65 * (np.cos(t) * 0.5 + 0.5)), front - chord * (0.5 - 0.5 * np.cos(t))] for t in turned])
    m.sheet(rows, material, True, 50, coarse=(range(len(rows)), [0, 2, 5, 8, 10]))
    m.face(rows[-1], material, coarse=[0, 3, 5, 8])


def airscrew(m, x, y, z, radius):
    """Two airscrews that turn against each other, at rest."""
    with m.only(0, 2), m.same("airscrew"):
        for z1, start, count in ((0.0, 0.3, 4), (0.32, 0.9, 4)):
            with m.only(0, 2 if start < 0.5 else 0):
                for t in np.arange(count) * 2 * np.pi / count + start:
                    d, w = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0]) * 0.15
                    p, at = np.array([x, y, z + z1]), np.array([0, 0, 0.07])
                    for a, b, paint in ((0.15, 0.82, "dark"), (0.82, 1.0, "yellow")):
                        a, b = p + d * radius * a, p + d * radius * b
                        m.face([a - w - at, b - w - at, b + w + at, a + w + at], paint)
                        with m.only(0):
                            m.face([a + w + at, b + w + at, b - w - at, a - w - at], paint)
    with m.same("spinner"):
        m.loft([section(oval(r, r, 10), z + d, x, y) for d, r in ((-0.15, 0.30), (0.4, 0.26), (0.85, 0.03))], "team", False, coarse=([0, 2], [0, 2, 5, 8, 10]))


def aircraft(m, y=3.0, z=0.0):
    """A heavy bomber with swept wings, 22 m from tip to tip, on its wheels. y: the height of its middle."""
    body = [(-9.4, 0.22, 0.5), (-7.5, 0.55, 0.3), (-4.5, 0.95, 0.1), (-1, 1.15, 0), (6.5, 1.15, 0), (9.0, 1.08, 0), (10.6, 0.84, -0.12)]
    m.loft([section(oval(r, r * 1.05, 16), z + d, 0, y + up) for d, r, up in body], "enamel", coarse=([0, 2, 4, 6], range(0, 17, 2)))
    # The glass nose, and the cockpit on top.
    m.loft([section(oval(r, r * 1.05, 16), z + d, 0, y + up) for d, r, up in ((10.6, 0.84, -0.12), (11.4, 0.60, -0.20), (11.9, 0.12, -0.26))], "glass")
    with m.same("cockpit"):
        m.solid([[[-0.72, y + 0.75, z + 9.7], [0.72, y + 0.75, z + 9.7], [0.55, y + 1.45, z + 8.7], [-0.55, y + 1.45, z + 8.7]],
                 [[0.72, y + 0.75, z + 9.7], [0.80, y + 0.75, z + 7.4], [0.60, y + 1.45, z + 7.6], [0.55, y + 1.45, z + 8.7]],
                 [[-0.80, y + 0.75, z + 7.4], [-0.72, y + 0.75, z + 9.7], [-0.55, y + 1.45, z + 8.7], [-0.60, y + 1.45, z + 7.6]],
                 [[-0.55, y + 1.45, z + 8.7], [0.55, y + 1.45, z + 8.7], [0.60, y + 1.45, z + 7.6], [-0.60, y + 1.45, z + 7.6]],
                 [[-0.60, y + 1.45, z + 7.6], [0.60, y + 1.45, z + 7.6], [0.5, y + 1.0, z + 5.6], [-0.5, y + 1.0, z + 5.6]]], ["glass", "glass", "glass", "enamel", "enamel"])
    for _ in m.both("bomber wing"):
        edge = lambda x: z + 5.4 - (x - 0.9) * 0.70      # the front edge sweeps back
        wing(m, [(0.7, y + 0.35, edge(0.7), 4.4, 0.62), (4.0, y + 0.42, edge(4.0), 3.5, 0.48), (8.6, y + 0.5, edge(8.6), 2.5, 0.34)], "enamel")
        wing(m, [(8.6, y + 0.5, edge(8.6), 2.5, 0.34), (11.0, y + 0.55, edge(11.0), 1.9, 0.18)], "team")
        with m.only(0, 1):
            m.box([6.2, y + 0.60, edge(6.2) - 2.35], [2.6, 0.05, 0.10], "gun")
        with m.only(0):
            for x in (1.6, 2.4, 5.6, 8.0):      # lids of the fuel tanks in the wing
                parts.hatch(m, x, y + 0.66 - (x - 1.6) * 0.012, edge(x) - 1.5, 0.17, "fuel lid")
            for x in (9.4, 10.0, 10.6):
                m.tube([x, y + 0.52, edge(x) - 2.2], [x, y + 0.52, edge(x) - 2.7], 0.02, "gun", 4)
        for x in (3.9, 7.3):
            with m.same("nacelle"):
                front = edge(x) + 1.3
                m.loft([section(oval(r, r * 1.1, 10), front + d, x, y + 0.30) for d, r in ((-4.0, 0.12), (-2.4, 0.42), (-0.5, 0.50), (-0.1, 0.42))], "pale", crease=60, coarse=([0, 1, 3], [0, 2, 5, 8, 10]))
                with m.only(0, 1):
                    m.box([x, y - 0.12, front - 0.5], [0.42, 0.3, 0.7], "gun", bottom=True, bevel=0.05)
            airscrew(m, x, y + 0.30, front + 0.05, 1.55)
        # The tail, and the wheels in their bogies.
        wing(m, [(0.3, y + 0.6, z - 6.2, 2.0, 0.24), (3.9, y + 0.75, z - 7.9, 1.2, 0.12)], "enamel", 8 + 2)
        with m.only(0, 2):
            m.tube([3.6, y - 0.1, edge(3.9) - 1.7], [3.6, 1.0, edge(3.9) - 1.7], 0.14, "steel", 6)
            for d in (-0.45, 0.45):
                m.tube([3.2, 0.92, edge(3.9) - 1.7 + d], [4.0, 0.92, edge(3.9) - 1.7 + d], 0.46, "rubber", 12)
    with m.only(0, 2):
        m.tube([0, y - 0.9, z + 7.6], [0, 0.9, z + 7.6], 0.12, "steel", 6)
        m.tube([-0.42, 0.85, z + 7.6], [0.42, 0.85, z + 7.6], 0.40, "rubber", 12)
    # The fin stands in the hall.
    m.solid([[[0.10, y + 0.7, z - 5.4], [0.10, y + 0.6, z - 9.0], [0.05, y + 4.4, z - 9.7], [0.05, y + 4.4, z - 8.2]],
             [[-0.10, y + 0.6, z - 9.0], [-0.10, y + 0.7, z - 5.4], [-0.05, y + 4.4, z - 8.2], [-0.05, y + 4.4, z - 9.7]],
             [[-0.10, y + 0.7, z - 5.4], [0.10, y + 0.7, z - 5.4], [0.05, y + 4.4, z - 8.2], [-0.05, y + 4.4, z - 8.2]],
             [[0.10, y + 0.6, z - 9.0], [-0.10, y + 0.6, z - 9.0], [-0.05, y + 4.4, z - 9.7], [0.05, y + 4.4, z - 9.7]]], "team")
    # A turret with two guns on its back, and an aerial.
    with m.only(0, 1):
        m.lathe([0, y + 1.0, z - 1.6], [(0.55, 0), (0.50, 0.35), (0.25, 0.55), (0, 0.58)], ["pale", "glass", "glass"], 12)
        with m.only(0):
            m.tube([0, y + 1.4, z + 7.2], [0, y + 2.1, z + 7.0], 0.04, "gun", 5)
            m.tube([0, y + 2.05, z + 7.0], [0, y + 4.3, z - 8.3], 0.012, "gun", 3, ends=False)
            for d in (4.6, 2.6, -3.4):
                parts.hatch(m, 0, y + 1.16 - (0.17 if d < 0 else 0), z + d, 0.26, "body hatch")
        for x in (-0.15, 0.15):
            m.tube([x, y + 1.35, z - 1.9], [x, y + 1.55, z - 3.0], 0.05, "gun", 5)


def bomber_base():
    """An arch of corrugated steel with the largest aircraft in the world half out of it, its bomb on a wagon, and a tower."""
    m = Fine(2048, 6)
    m.box([0, 0.2, 0], [26, 0.4, 28], "concrete", "asphalt", bevel=0.06)
    front, back, radius, tall = -4.6, -13.4, 10.7, 9.4
    at = lambda t, z, more=0.0: [np.cos(t) * (radius + more), 0.4 + np.sin(t) * (tall + more), z]
    # The skin of the hall: the ridge in the paint of the side. Below it a wall of concrete.
    for _ in m.both("arch"):
        m.sheet([[at(t, z) for t in np.linspace(0, np.pi * 0.36, 9)] for z in (back, front)], "corrugated")
        m.sheet([[at(t, z, -0.35) for t in np.linspace(np.pi / 2, 0, 9)] for z in (back, front)], "shadow")
        m.box([11.3, 1.1, (front + back) / 2], [1.6, 1.5, front - back + 0.6], "concrete", bevel=0.06, taper=(0.8, 0.98))
        with m.only(0, 2):
            m.box([11.35, 2.0, -7.0], [0.9, 0.5, 1.5], "pale", "grille", bevel=0.04)
    m.sheet([[at(t, z) for t in np.linspace(np.pi * 0.36, np.pi * 0.64, 9)] for z in (back, front)], "team")
    for n, z in enumerate((back + 0.15, back + 3.0, back + 5.9, front - 0.2)):
        w = 0.32 if n in (0, 3) else 0.16
        with m.only(0, 3 if n == 3 else 2), m.same("rib" + str(w)):
            m.sheet([[at(t, z + d, h) for t in np.linspace(0, np.pi, 25)] for d, h in ((-w, 0), (-w, 0.22), (w, 0.22), (w, 0))], "gun", coarse=(range(4), range(0, 25, 3)))
    m.sheet([[at(t, front + 0.1, h) for t in np.linspace(np.pi, 0, 25)] for h in (-0.6, 0.24)], "hazard", coarse=(range(2), range(0, 25, 3)))
    half = [0, 3, 6, 9, 12, 15, 18, 21, 24]
    m.face([at(t, back) for t in np.linspace(np.pi, 0, 25)], "corrugated", coarse=half)
    m.face([at(t, back + 0.1, -0.35) for t in np.linspace(0, np.pi, 25)], "dark", coarse=half)
    # Behind: a gate for the crew, a window for smoke, and pipes.
    with m.only(0, 2):
        m.box([0, 2.2, back - 0.1], [4.6, 3.6, 0.3], "pale", bevel=0.05)
        m.box([0, 6.2, back - 0.1], [3.4, 1.2, 0.25], "gun", "gun", bevel=0.04)
        m.face([[1.5, 5.75, back - 0.25], [-1.5, 5.75, back - 0.25], [-1.5, 6.65, back - 0.25], [1.5, 6.65, back - 0.25]], "grille")
        for z in (-11.9, -8.9, -6.1):
            vent(m, 0, tall + 0.35, z, 0.75, 1.0)
        for x in (-7.0, 7.0):       # lights on the front of the arch
            with m.same("flood"):
                m.box([x, 7.75, front + 0.35], [0.8, 0.5, 0.5], "gun", bottom=True, bevel=0.04)
                m.face([[x - 0.3, 7.58, front + 0.61], [x + 0.3, 7.58, front + 0.61], [x + 0.3, 7.92, front + 0.61], [x - 0.3, 7.92, front + 0.61]], "white_lamp")
    # Lines on the apron.
    for _ in m.both("lines"):
        m.box([2.0, 0.405, 4.6], [0.22, 0.03, 17.6], "yellow")
        with m.only(0, 2):
            m.box([10.9, 0.405, 4.4], [0.22, 0.03, 16.0], "pale")
    m.box([0, 0.41, 13.2], [20, 0.05, 0.9], "hazard")
    aircraft(m, 2.95, 1.0)
    # The bomb on its wagon.
    with m.only(0, 2):
        m.box([8.6, 1.05, 8.8], [2.0, 0.35, 4.8], "yellow", bottom=True, bevel=0.05)
        for x in (7.6, 9.6):
            for z in (7.3, 10.3):
                m.tube([x - 0.2, 0.82, z], [x + 0.2, 0.82, z], 0.42, "rubber", 12)
        for z in (7.6, 9.9):
            m.box([8.6, 1.35, z], [1.7, 0.5, 0.35], "gun", bevel=0.03)
    bomb = lambda rows, paint, ends=False: m.loft([section(oval(r, r, 14), z, 8.6, 2.35) for z, r in rows], paint, ends)
    bomb([(5.7, 0.35), (6.6, 0.75), (7.6, 0.98), (9.7, 1.0)], "missile", True)
    bomb([(9.7, 1.0), (10.6, 0.90), (11.3, 0.60), (11.6, 0.12)], "red", True)
    for t in np.arange(4) * np.pi / 2 + np.pi / 4:
        d, w = np.array([np.cos(t), np.sin(t), 0]), np.array([np.sin(t), -np.cos(t), 0]) * 0.05
        with m.only(0, 2), m.same("bomb fin"):
            a, b, c, e = ([8.6, 2.35, 0] + d * r + [0, 0, z] for r, z in ((0.25, 5.5), (1.15, 5.4), (1.15, 6.3), (0.75, 7.1)))
            m.solid([[a + w, b + w, c + w, e + w], [b - w, a - w, e - w, c - w], [b + w, b - w, c - w, c + w]], "steel")
    # The tower: a shaft, a walk around it, and a cab with slanted panes under a flat roof.
    x, z = -10.2, 8.6
    eight = lambda r: [(x + a, z + b) for a, b in ring(8, r, np.pi / 8)]
    m.slab(eight(1.9), 0.4, 1.4, "concrete", bevel=0.05)
    m.slab(eight(1.45), 1.4, 8.4, "concrete", high=eight(1.2))
    with m.only(0, 2):
        m.box([x, 1.5, z + 1.5], [1.1, 2.2, 0.5], "gun", bevel=0.04)
        for y in (3.6, 5.6):
            m.box([x, y, z + 1.33], [0.55, 0.8, 0.2], "window", "gun")
    m.slab(eight(1.3), 8.4, 9.0, "pale", high=eight(2.3))
    m.slab(eight(2.3), 9.0, 9.2, "pale", "antiskid", bevel=0.03)
    m.slab(eight(1.75), 9.2, 9.9, "enamel")
    m.slab(eight(1.75), 9.9, 11.3, "glass", high=eight(2.15))
    m.slab(eight(2.45), 11.3, 11.65, "team", bevel=0.05, bottom=True)
    with m.only(0, 1):
        corners = [[a, 9.2, b] for a, b in eight(2.22)]
        parts.handrail(m, corners + corners[:1], 0.8)
        for (a, b), (c, d) in zip(eight(1.77), eight(2.17)):
            m.tube([a, 9.9, b], [c, 11.3, d], 0.07, "pale", 5, ends=False)
    fan(m, x - 0.5, 11.65, z - 0.4, 0.45, "tower fan")
    with m.only(0, 2):
        m.tube([x + 0.9, 11.6, z], [x + 0.9, 14.4, z], 0.06, "gun", 6)
        m.lathe([x + 0.9, 14.4, z], [(0.12, 0), (0.12, 0.2), (0, 0.28)], "lamp", 8)
        m.box([x + 0.3, 12.5, z + 0.9], [1.5, 0.45, 0.18], "gun", bottom=True, bevel=0.03)
    # What stands about: fuel, a cart that starts engines, steps, and lamps along the edge.
    with m.only(0, 2):
        for z in (2.3, 4.6):
            with m.same("drum"):
                m.lathe([-11.6, 0.4, z], [(0.95, 0), (0.95, 1.7), (0.6, 2.05), (0, 2.1)], ["pale", "team", "team"], 14)
        m.box([-4.6, 1.15, 9.6], [1.5, 1.0, 2.3], "yellow", bevel=0.08)
        m.box([-4.6, 1.72, 9.2], [1.0, 0.2, 1.1], "gun", "grille", bevel=0.03)
        for a in (-5.35, -3.85):
            for b in (8.9, 10.3):
                m.tube([a - 0.12, 0.72, b], [a + 0.12, 0.72, b], 0.32, "rubber", 10)
    parts.cable(m, [[-3.9, 1.1, 9.6], [-2.8, 0.5, 9.5], [-1.6, 0.6, 9.0], [-0.9, 2.2, 8.8]], 0.05, "power cable")
    with m.only(0):
        for x, z in ((-2.9, 12.2), (2.9, 12.2), (-6.6, 2.4), (5.6, 7.0), (5.6, 10.6), (10.9, 6.2)):
            with m.same("cone"):
                m.lathe([x, 0.4, z], [(0.24, 0), (0.24, 0.05), (0.15, 0.06), (0.03, 0.6)], ["gun", "gun", "red"], 8)
        parts.ladder(m, [1.35, 0.4, 8.4], [1.0, 3.3, 8.2], 0.55, (0, 0, 1), name="crew ladder")
        parts.ladder(m, [-9.75, 1.4, 6.95], [-9.75, 8.6, 7.2], 0.5, name="tower ladder")
        parts.handrail(m, [[-12.4, 1.85, -13.4], [-12.4, 1.85, -4.6]], 0.9, name="wall rail")
        for x in (3.9, 3.3):
            m.box([x, 0.52, 3.6], [0.5, 0.24, 0.3], "yellow", bevel=0.03)
    for z in (-2.5, 1.9, 6.3, 11.0):
        for x in (-12.5, 12.5):
            post(m, x, 0.4, z, 0.5, "white_lamp" if z < 10 else "lamp")
    return m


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


def drone(m, size=1.0, far=2):
    """A flying triangle with two fins, as those that rise from here: 2 m long at size 1, nose along +z, standing at the place of m."""
    p = lambda x, y, z: [x * size, y * size, z * size]
    nose, left, right = p(0, 0.02, 1.2), p(-1.15, 0.05, -0.75), p(1.15, 0.05, -0.75)
    top, back, below = p(0, 0.34, -0.2), p(0, 0.10, -0.60), p(0, -0.16, -0.1)
    with m.only(0, far), m.same(f"drone {size}"):
        for f in ([nose, top, left], [nose, right, top]):
            m.face(f, "enamel")
        with m.only(0, min(far, 2)):
            m.face([left, top, back], "gun")
            m.face([right, back, top], "gun")
        with m.only(0, 1 if size > 0.7 else 0):
            m.face([nose, left, below], "shadow")
            m.face([nose, below, right], "shadow")
            for x in (-1.12, 1.12):
                a, b, c, d = p(x, 0.04, -0.80), p(x, 0.04, -0.1), p(x, 0.50, -0.62), p(x, 0.50, -0.90)
                m.face([a, b, c, d], "team")
                m.face([d, c, b, a], "team")
            m.tube(p(0, 0.12, -0.5), p(0, 0.12, -0.85), 0.11 * size, "gun", 6)


def drone_hive():
    """A hive with six walls full of cells, a drone in most of them. Its roof is open like a flower, and a lift brings drones up."""
    m = Fine(2048, 13)
    m.box([0, 0.2, 0], [18, 0.4, 18], "concrete", "asphalt", bevel=0.06)
    hexagon = lambda r: ring(6, r, np.pi / 6)
    low, high, wide, thin = 1.3, 8.6, 7.1, 4.9
    m.slab(hexagon(7.5), 0.4, low, "concrete", bevel=0.08)
    m.slab(hexagon(wide), low, high, "shadow", high=hexagon(thin))
    flat = np.cos(np.pi / 6)
    lean = np.arctan2((wide - thin) * flat, high - low)
    for side in range(6):
        t = side * np.pi / 3
        out = np.array([np.sin(t), 0, np.cos(t)])
        stand = lambda x, y, z: m.place(*(out * (wide * flat - y * np.sin(lean)) + np.array([np.cos(t), 0, -np.sin(t)]) * x + [0, low + y * np.cos(lean), 0] + out * z * np.cos(lean) + [0, z * np.sin(lean), 0]), t, -lean)
        for row in range(4):
            for column in range(3 - row % 2):
                x, y = (column - (2 - row % 2) / 2) * 1.76, 1.2 + row * 1.56
                stand(x, y, 0)
                corner = lambda r, z: [[np.cos(a) * r, np.sin(a) * r, z] for a in np.arange(6) * np.pi / 3 + np.pi / 6]
                home = (row * 2 + column + side) % 4 == 0
                with m.same("cell" + str(home)):
                    m.face(corner(0.84, 0.03), "window" if home else "black")
                    with m.only(0, 1):
                        m.sheet([corner(1.0, 0), corner(0.98, 0.34)], "gun", True, 20)
                        with m.only(0):
                            m.sheet([corner(0.84, 0.34), corner(0.84, 0.03)], "gun", True, 20)
                    with m.only(0, 2):
                        m.sheet([corner(0.98, 0.34), corner(0.84, 0.34)], "pale", True, 20)
                if not home:
                    stand(x, y - 0.2, 0.15)
                    drone(m, 0.62)
        # A beam of the side's colour along each corner.
        m.place()
        a, b = np.array(hexagon(wide + 0.1)[side]), np.array(hexagon(thin + 0.1)[side])
        with m.same("corner"):
            m.tube([a[0], low - 0.1, a[1]], [b[0], high + 0.1, b[1]], 0.36, "pale", 6, ends=False)
    # The collar, and the shaft with sleeves for the columns of the lift.
    edges = lambda r, y: [[a, y, b] for a, b in hexagon(r)]
    m.sheet([edges(thin + 0.35, high - 0.1), edges(thin + 0.35, high + 0.5)], "enamel", True, 20)
    m.sheet([edges(thin + 0.35, high + 0.5), edges(4.2, high + 0.5)], "hazard", True, 20)
    m.sheet([edges(4.2, high + 0.5), edges(4.2, high - 2.6)], "dark", True, 20)
    m.face(edges(4.2, high + 0.02), "black")
    lift = high + 0.45
    columns = [(np.sin(a) * 2.7, np.cos(a) * 2.7) for a in np.arange(3) * 2 * np.pi / 3 + np.pi / 6]
    with m.only(0, 2):
        for x, z in columns:
            with m.same("sleeve"):
                m.lathe([x, high, z], [(0.50, 0), (0.50, 0.30), (0.30, 0.30)], "yellow", 10)
    m.part = 1
    for x, z in columns:
        with m.same("column"):
            m.tube([x, lift - 3.8, z], [x, lift, z], 0.28, "steel", 8)
    m.tube([0, lift - 3.8, 0], [0, lift, 0], 0.8, "steel", 10)
    m.slab(hexagon(3.95), lift, lift + 0.35, "hazard", "antiskid", bevel=0.05, bottom=True)
    m.lathe([0, lift + 0.35, 0], [(0.95, 0), (0.85, 0.45), (0.5, 0.65)], ["team", "team"], 12, cap="blue_glow")
    for n in range(6):
        t = n * np.pi / 3 + np.pi / 6
        m.place(np.sin(t) * 2.35, lift + 0.62, np.cos(t) * 2.35, t)
        with m.only(0, 1), m.same("cradle"):
            m.box([0, -0.16, 0], [0.5, 0.24, 1.2], "gun", bevel=0.03)
        drone(m, 0.82, 3)
    m.place()
    m.part = 0
    # Six leaves of the roof, each on two arms.
    for n in range(6):
        t, tilt, foot = n * np.pi / 3, 0.72, (thin + 0.30) * flat
        m.place(np.sin(t) * foot, high + 0.55, np.cos(t) * foot, t, tilt)
        with m.same("leaf"):
            shape = [(-2.35, 0.15), (2.35, 0.15), (2.35, 0.8), (0.75, 3.75), (-0.75, 3.75), (-2.35, 0.8)]
            face = lambda z, k=1.0, up=0.0: [[a * k, (b - 1.8) * k + 1.8 + up, z] for a, b in shape]
            sides = [[face(-0.16)[i], face(-0.16)[i - 1], face(0.16)[i - 1], face(0.16)[i]][::-1] for i in range(6)]
            m.solid(sides, "gun")
            for z, k, way in ((-0.16, 0.80, -1), (0.16, 0.70, 1)):
                with m.only(0, 2):
                    m.sheet([face(z)[::way], face(z, k)[::way]], "pale", True)
                    m.face(face(z, k)[::way], "team")
                with m.only(3):
                    m.face(face(z)[::way], "team")
            with m.only(0):
                for a, b in ((-1.9, 0.4), (1.9, 0.4), (-1.9, 0.9), (1.9, 0.9), (-0.85, 3.4), (0.85, 3.4), (-1.4, 2.0), (1.4, 2.0)):
                    m.tube([a, b, -0.17], [a, b, -0.21], 0.07, "gun", 6)
            with m.only(0, 2):
                for x in (-1.7, 1.7):
                    m.box([x * 0.55, 1.95, 0.30], [0.42, 0.42, 0.34], "gun", bottom=True, bevel=0.04)
                    m.box([x, 0.0, 0.05], [0.5, 0.5, 0.55], "gun", bottom=True, bevel=0.04)
                    m.tube([x * 0.85, -1.25, 0.95 - 0.35], [x * 0.55, 1.9, 0.36], 0.13, "steel", 6)
                    m.tube([x * 0.85, -1.25, 0.60], [x * 0.70, 0.35, 0.45], 0.21, "yellow", 8)
    m.place()
    # Two pads in front with a drone on its catapult.
    for x in (-6.8, 6.8):
        with m.same("pad"):
            m.lathe([x, 0.4, 6.8], [(1.95, 0), (1.85, 0.25), (1.55, 0.25)], ["concrete", "hazard"], 14, cap="antiskid")
        before = np.sign(x) * 0.35
        m.place(x, 1.35, 6.8, before, -0.30)
        with m.same("rail"):
            m.box([0, -0.05, 0], [0.5, 0.24, 3.6], "gun", bottom=True, bevel=0.03)
        m.place(x, 1.72, 6.85, before, -0.30)
        drone(m, 1.35, 3)
        m.place(x, 0.6, 6.8, before)
        with m.only(0, 2), m.same("prop"):
            m.box([0, 0.55, 1.1], [0.35, 1.3, 0.3], "steel")
            m.box([0, 0.15, -1.2], [0.35, 0.6, 0.3], "steel")
        m.place()
    # The hut of the crew, crates with drones, and the mast that talks to the swarm.
    m.box([-6.9, 1.6, -7.0], [3.2, 2.4, 3.0], "enamel", "team", bevel=0.07, taper=(0.94, 0.94))
    with m.only(0, 2):
        m.box([-6.9, 2.0, -5.52], [2.0, 0.6, 0.12], "window")
        m.box([-7.4, 3.0, -7.4], [1.0, 0.5, 1.0], "pale", "grille", bevel=0.04)
        for a, b in ((-0.4, -0.4), (0.4, -0.4), (0, 0.45)):
            m.tube([7.0 + a * 1.4, 0.4, -7.0 + b * 1.4], [7.0 + a * 0.3, 11.6, -7.0 + b * 0.3], 0.08, "gun", 5, ends=False)
        for y in (3.0, 5.6, 8.2):
            m.lathe([7.0, y, -7.0], [(0.55 - y * 0.035, 0), (0.55 - y * 0.035, 0.12)], "gun", 6, cap="gun")
        m.lathe([7.0, 11.5, -7.0], [(0.45, 0), (0.45, 1.3), (0.2, 1.5)], ["pale", "gun"], 10, cap="lamp")
        for t in (0.3, 2.4, 4.5):
            m.place(7.0, 10.2, -7.0, t)
            with m.same("panel"):
                m.box([0, 0, 0.55], [0.55, 1.5, 0.16], "pale", bottom=True, bevel=0.03)
        m.place()
        m.box([7.0, 0.75, -7.0], [2.2, 0.7, 2.2], "concrete", bevel=0.06)
        for x, y, z in ((-7.6, 0.85, -3.9), (7.7, 0.85, -4.2)):
            m.box([x, y, z], [1.5, 0.9, 1.1], "canvas", bevel=0.05)
    with m.only(0):
        for points in ([[-8.7, 0.4, 3.0], [-8.7, 0.4, -5.0]], [[8.7, 0.4, 3.0], [8.7, 0.4, -5.6]], [[-3.6, 0.4, -8.7], [0, 0.4, -8.7], [5.2, 0.4, -8.7]]):
            parts.handrail(m, points, 0.9, 0.025, name=f"rail {len(points)} {points[0][0]}")
    for x, z in ((-8.6, 4.2), (8.6, 4.2), (-4.2, 8.6), (4.2, 8.6), (8.6, -8.6), (-8.6, -8.6)):
        post(m, x, 0.4, z, 0.6, "lamp")
    return m


MODELS = {"bomber-base": (bomber_base, "buildings"), "submarine-pen": (submarine_pen, "buildings"), "drone-hive": (drone_hive, "buildings")}
