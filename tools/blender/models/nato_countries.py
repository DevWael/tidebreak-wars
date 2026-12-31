"""The vehicles that one country of NATO has for itself: United States, France, Germany, Pakistan and Ukraine."""
import numpy as np

import details as d
import gear as g
import paints
import model_parts as parts
from kit import Forge
from make_models import UP, unit
from tanks import running_gear
from wheels import lance, window
from nato_vehicles import at, beam, half, rings, standing    # brings the paints amber and crystal with it
from trucks import drum, flank, outside_mirror, prism, steps


def horn(m, path, sizes, material, twist=0.0, crease=15, coarse=None):
    """A bar with four sides that bends and gets thinner. sizes: (width, height) at each point. twist: how far it is wound, in turns."""
    path, rows = np.asarray(path, float), []
    for n, (p, (wide, high)) in enumerate(zip(path, sizes)):
        along = path[min(n + 1, len(path) - 1)] - path[max(n - 1, 0)]
        along = along / np.linalg.norm(along)
        side = np.cross(UP, along)
        side /= np.linalg.norm(side)
        up, t = np.cross(along, side), twist * 2 * np.pi * n / (len(path) - 1)
        side, up = side * np.cos(t) + up * np.sin(t), up * np.cos(t) - side * np.sin(t)
        rows.append([p + side * wide / 2 * a + up * high / 2 * b for a, b in ((1, -1), (1, 1), (-1, 1), (-1, -1))])
    m.loft(rows, material, crease=crease, coarse=coarse and (coarse, range(4)))


def fender(m, x0, x1, z, low, top, reach, flat, material, thick=0.09, bevel=0.03):
    """Three plates over a wheel: one that lies level and one that falls at each end."""
    out = [(z + reach, low), (z + flat, top), (z - flat, top), (z - reach, low)]
    inner = [(z + reach - thick, low), (z + flat - thick * 0.4, top - thick), (z - flat + thick * 0.4, top - thick), (z - reach + thick, low)]
    p = lambda x, q: [x, q[1], q[0]]
    faces = []
    for a, b, c, e in zip(out, out[1:], inner, inner[1:]):
        faces += [[p(x1, a), p(x1, b), p(x0, b), p(x0, a)], [p(x0, c), p(x0, e), p(x1, e), p(x1, c)], [p(x1, a), p(x1, c), p(x1, e), p(x1, b)], [p(x0, b), p(x0, e), p(x0, c), p(x0, a)]]
    a, b, c, e = out[0], out[-1], inner[0], inner[-1]
    faces += [[p(x1, a), p(x0, a), p(x0, c), p(x1, c)], [p(x0, b), p(x1, b), p(x1, e), p(x0, e)]]
    m.solid(faces, material, bevel)


def big_fan(m, x, y, z, radius, name="big fan"):
    """A sunken fan behind a thick ring."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y, z], [(radius * 1.22, 0), (radius * 1.22, 0.09), (radius, 0.10), (radius * 0.98, 0.02)], ["enamel", "enamel", "dark"], 16, cap="black")
        with m.baked():
            for t in np.linspace(0, 2 * np.pi, 8)[:-1]:
                p, q, c = np.array([np.cos(t), 0, np.sin(t)]), np.array([np.cos(t + 0.55), 0, np.sin(t + 0.55)]), np.array([x, y + 0.04, z])
                m.face([c + q * radius * 0.2, c + q * radius * 0.95, c + p * radius * 0.95 + [0, 0.04, 0], c + p * radius * 0.2 + [0, 0.04, 0]], "steel")
            m.lathe([x, y + 0.03, z], [(radius * 0.24, 0), (radius * 0.24, 0.07)], "enamel", 12, cap="enamel")


def wheel(m, x, z, radius, wide):
    """A wheel as in details.py, with a lighter one for the last level."""
    with m.only(0, 2):
        d.wheel(m, x, z, radius, wide)
    with m.only(3):
        circle = [[radius + radius * np.cos(t), z + radius * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 8)[:-1]]
        m.sheet([[[x + s * wide / 2, *p] for p in circle] for s in (-1, 1)], "rubber", True, 60, coarse=(range(2), range(7)))
        m.face([[x + wide / 2, *p] for p in circle], "rubber")


def tracks(m, x, wheels, radius, wide, front, back, ends):
    """Tracks whose whole side is one dark wall from far away, seen from outside, so that no ground shows between the belt and the skirt."""
    running_gear(m, x, wheels, radius, wide, front, back, ends)
    r, side = ends + 0.05, x + wide / 2 + 0.006
    line = [(z + r * np.cos(t), y + r * np.sin(t)) for (z, y), a, b in ((front, -0.75, np.pi / 2), (back, np.pi / 2, np.pi + 0.75)) for t in np.linspace(a, b, 4)] + [(min(wheels), 0.02), (max(wheels), 0.02)]
    with m.only(2, 3):
        m.face([[side, y, z] for z, y in line[::-1]], "rubber")


def gun(m, y, start, end, thick, lights, x=0.0, sides=12):
    """The gun of NATO, without its rings of light on the last level."""
    with m.only(0, 2):
        lance(m, x, y, start, end, thick, lights, sides)
    with m.only(3):
        m.tube([x, y, start], [x, y, end - 0.4], thick * 1.15, "gun", 8, ends=False)
        m.box([x, y, end - 0.24], [thick * 2.7, thick * 2.3, 0.48], "enamel", bottom=True)


def longhorn():
    """United States: two rails with blue light between them, which open like the horns of a bull, as wide as the tank itself."""
    m = Forge(1024, 111)
    m.told = True
    m.weary = 1.5
    m.lighter = True
    for _ in m.both("side"):
        tracks(m, 1.64, [2.95, 1.77, 0.59, -0.59, -1.77, -2.95], 0.40, 0.74, (3.86, 0.76), (-3.84, 0.74), 0.38)
        # Shoulders over the tracks: one long field with cut corners, a white plate before and behind it.
        m.slab([(1.12, 3.42), (1.72, 3.42), (2.07, 2.98), (2.07, 2.02), (1.12, 2.02)], 1.32, 1.52, "enamel", bevel=0.035)
        m.slab([(1.12, 1.92), (2.07, 1.92), (2.07, -2.42), (1.12, -2.42)], 1.30, 1.60, "team", bevel=0.045)
        m.slab([(1.12, -2.52), (2.07, -2.52), (2.07, -3.30), (1.80, -3.66), (1.12, -3.66)], 1.32, 1.52, "enamel", bevel=0.035)
        for z in (0.48, -0.98):
            m.gap([[1.14, 1.603, z], [2.05, 1.603, z]], [0, 1, 0], 0.035)
        m.row([1.98, 1.60, 1.80], [1.98, 1.60, -2.30], [0, 1, 0], 0.27, 0.022)
        face = [[2.07, 0.86, 2.70], [2.07, 0.86, -3.0], [2.07, 1.34, -3.25], [2.07, 1.34, 2.95]]
        standing(m, 1.98, 2.07, [(p[2], p[1]) for p in face], "enamel", 0.025)
        for a in (0.2, 0.4, 0.6, 0.8):
            m.gap([d.on(face, a, 0.02), d.on(face, a, 0.98)], [1, 0, 0], 0.03)
        d.lamp(m, 0.98, 1.10, 4.16, 0.34, 0.13)
        d.lamp(m, 1.00, 1.16, -4.02, 0.26, 0.10, "red", -1, False)
    m.box([0, 0.76, 0], [2.4, 0.66, 7.4], "dark", bottom=True)
    prism(m, [(4.42, 0.92, 0.98), (-4.10, 0.92, 1.10), (-4.02, 1.52, 1.10), (2.10, 1.56, 1.10), (3.95, 1.14, 1.04)], "enamel", 0.05)
    m.face([[-0.90, 0.48, 3.75], [0.90, 0.48, 3.75], [0.98, 0.92, 4.42], [-0.98, 0.92, 4.42]], "shadow")
    nose = [[-1.02, 1.17, 3.85], [1.02, 1.17, 3.85], [1.08, 1.545, 2.20], [-1.08, 1.545, 2.20]]
    for a in ((0.03, 0.34), (0.66, 0.97)):
        d.plate(m, nose, a, (0.05, 0.95), 0.08, "enamel", 0.03, 0.26)
    # The deck at the stern, between the shoulders.
    d.louvres(m, [[-0.92, 1.545, -2.55], [0.92, 1.545, -2.55], [0.92, 1.525, -3.90], [-0.92, 1.525, -3.90]], count=9, deep=0.06, frame=0.07, material="gun")

    m.part = 1
    # The turret is the head of the bull: broad behind, with cheeks that run together towards the rails.
    waist, roof = half((0.62, 1.78), (1.30, 0.62), (1.56, -0.60), (1.40, -2.30)), half((0.50, 1.10), (0.92, 0.30), (1.20, -0.66), (1.08, -2.14))
    with m.only(0, 2):
        m.slab([(x * 0.84, z * 0.84) for x, z in waist], 1.56, 1.72, "gun")
    m.slab([(x * 0.92, z * 0.92) for x, z in waist], 1.70, 1.92, "shadow", high=waist)
    m.slab(waist, 1.92, 2.44, "enamel", high=roof, bevel=0.05)
    m.slab(half((0.92, -0.34), (1.02, -0.70), (0.94, -1.98)), 2.42, 2.52, "team", bevel=0.03)
    m.slab(half((0.38, 0.92), (0.74, 0.22), (0.86, -0.18)), 2.42, 2.49, "enamel", bevel=0.03)
    d.hatch(m, 0.46, 2.52, -1.30, 0.27, scopes=0)
    for _ in m.both("cheek"):
        V = lambda p, y: np.array([p[0], y, p[1]])
        cheek = [V(waist[0], 1.92), V(waist[1], 1.92), V(roof[1], 2.44), V(roof[0], 2.44)]
        with m.only(0, 2):
            d.plate(m, cheek, (0.08, 0.94), (0.06, 0.88), 0.09, "enamel", 0.03, 0.24)
        parts.smoke_launchers(m, 1.44, 2.14, -1.40, 1)
    # Its stores of power: three thick cells at the back, with light in them.
    m.box([0, 2.02, -2.42], [2.5, 0.50, 0.30], "gun", bottom=True, bevel=0.04)
    for x in (-0.86, 0, 0.86):
        with m.same("cell"):
            m.place(x, 2.10, 0)
            with m.only(3):
                m.box([0, 0, -3.05], [0.66, 0.60, 1.0], "enamel")
            with m.only(0, 2):
                drum(m, 0, 0, [(-3.60, 0.26), (-3.52, 0.37), (-3.20, 0.38)], "enamel", 14, back="gun")
                drum(m, 0, 0, [(-3.20, 0.35), (-2.88, 0.35)], "blue_glow", 14)
                drum(m, 0, 0, [(-2.88, 0.38), (-2.55, 0.38)], "enamel", 14)
            m.place()
    parts.aerial(m, -0.96, 2.44, -1.95, 1.65)

    m.part = 2
    y = 2.05
    m.box([0, y, 1.62], [1.05, 0.66, 0.70], "gun", bottom=True, bevel=0.05)
    for _ in m.both("rail"):
        m.box([0.36, y, 3.40], [0.30, 0.50, 3.10], "enamel", bottom=True, bevel=0.04)
        # The horn: outwards, and then forward again to a point.
        way = [[0.34, y, 4.86], [0.52, y, 5.40], [1.12, y + 0.02, 5.98], [1.74, y + 0.08, 6.40], [2.02, y + 0.22, 6.98], [1.92, y + 0.46, 7.98]]
        g.horn(m, way, [0.30, 0.31, 0.29, 0.25, 0.18, 0.09], "team", 11, 0.14, 14, last=0.90)
        g.horn(m, way, [0.30, 0.31, 0.29, 0.25, 0.18, 0.035], "blue_glow", 0, sides=8, first=0.885)
        with m.only(0, 1):    # three windings at the root, as on a coil
            for t in (0.10, 0.17, 0.24):
                g.horn(m, way, [0.385, 0.385, 0.36, 0.3, 0.2, 0.1], "brass", 0, sides=14, first=t - 0.022, last=t + 0.022)
        with m.only(0, 2):
            m.box([0.36, y, 4.84], [0.42, 0.64, 0.24], "gun", bottom=True, bevel=0.03)
            for z in (2.35, 3.60):
                with m.same("clamp"):
                    m.box([0.34, y, z], [0.46, 0.60, 0.26], "gun", bottom=True, bevel=0.03)
    m.box([0, y + 0.04, 3.45], [0.44, 0.36, 3.2], "blue_glow", bottom=True)
    m.box([0, y, 5.12], [0.34, 0.34, 0.36], "crystal", bottom=True, taper=(0.8, 0.8))
    m.part = 0
    longhorn_gear(m, waist, roof)
    return m


def longhorn_gear(m, waist, roof):
    """Boys from cattle country: a rope for catching, a saddle on the engine, a cooler, a hat on the hatch."""
    V = lambda p, y, s=1: np.array([p[0] * s, y, p[1]])
    for s in (1, -1):
        m.sign("step", [s * 1.60, 1.523, 2.66], UP, 0.28, (0, 0, 1)), m.sign("number", [s * 2.072, 1.10, 0.0], [s, 0, 0], 0.42), m.sign("arrows", [s * 2.072, 1.10, 1.25], [s, 0, 0], 0.20), m.sign("chalk" if s > 0 else "hands", [s * 2.072, 1.10, -1.26], [s, 0, 0], 0.38), m.sign("patch", [s * 2.072, 1.10, 2.30 * s], [s, 0, 0], 0.36, turned=0.05)
        for z in (2.36, 1.20, 0.05, -1.20, -2.45):
            g.grab(m, [s * 2.073, 1.26, z - 0.14], [s * 2.073, 1.26, z + 0.14], 0.05, 0.014, [s, 0, 0])
            m.tread([s * 2.07, 0.86, z], 0.5, 0.55)
        m.tread([s * 1.6, 1.52, 2.5], 0.7, 0.65), m.tread([s * 1.7, 1.60, 0.6], 0.7, 0.5), m.tread([s * 1.6, 1.52, -3.1], 0.5, 0.5)
        for z in (3.10, 1.60, -2.20, -3.30):
            g.eye(m, [s * 1.86, 1.52 if abs(z) > 2.6 else 1.60, z], UP, (0, 0, 1), 0.065, 0.022)
        if s > 0:
            g.shovel(m, [1.92, 1.605, 1.30], [1.92, 1.605, 0.10], UP), g.shovel(m, [1.78, 1.605, 0.05], [1.78, 1.605, 1.25], UP, "axe"), d.crate(m, 1.56, 1.52, -3.02, (0.60, 0.36, 0.44), "pale", "cooler"), m.sign("water", [1.56, 1.883, -3.02], UP, 0.28, (0, 0, 1))
        else:
            g.coil(m, -1.76, 1.602, 0.55, 0.26, 4, 0.022, "lasso"), g.jerry(m, -1.40, 1.52, -2.86, 0, "pale"), g.jerry(m, -1.40, 1.52, -3.08, 0, "plain"), g.jerry(m, -1.40, 1.52, -3.30, 0, "pale")
            g.net(m, -1.72, 1.60, -1.60, 1.00, 0.46, 0.22, np.pi / 2, "longhorn net", 17)
        g.eye(m, [s * 0.66, 0.90, 4.42], [0, 0, 1], (1, 0, 0), 0.095, 0.032)
    nose = [[-1.02, 1.17, 3.85], [1.02, 1.17, 3.85], [1.08, 1.545, 2.20], [-1.08, 1.545, 2.20]]
    ahead = unit(np.cross(np.subtract(nose[1], nose[0]), np.subtract(nose[3], nose[0])))
    for a in ((0.06, 0.31), (0.69, 0.94)):
        g.flap(m, [d.on(nose, x, y, 0.082) for x, y in ((a[0], 0.50), (a[1], 0.50), (a[1], 0.88), (a[0], 0.88))], material="plain", thick=0.04, hinges="b1")
    g.spare_links(m, d.on(nose, 0.05, 0.08, 0.08), d.on(nose, 0.32, 0.08, 0.08), ahead, 0.36, 4), m.sign("number", d.on(nose, 0.815, 0.26, 0.082), ahead, 0.46), m.sign("weight", d.on(nose, 0.50, 0.24, 0.004), ahead, 0.30)
    m.tread(d.on(nose, 0.5, 0.9), 0.7, 0.6)
    # The saddle on the engine deck, of leather, with a horn and a blanket.
    with g.near(m):
        m.box([0, 1.60, -2.36], [0.56, 0.05, 0.40], "strap", bottom=True)
        m.loft([[[x, 1.62 + h, -2.36 + z] for z, h in ((-0.12, 0.0), (-0.12, 0.12 + q), (0.0, 0.07 + q), (0.12, 0.16 + q), (0.12, 0.0))][::-1] for x, q in ((-0.26, -0.04), (0.0, 0.04), (0.26, -0.04))], "wood", crease=50)
    m.part = 1
    for s in (1, -1):
        side = [V(waist[1], 1.92, s), V(waist[2], 1.92, s), V(roof[2], 2.44, s), V(roof[1], 2.44, s)]
        side = side if s > 0 else [side[1], side[0], side[3], side[2]]
        way, a = unit(np.cross(np.subtract(side[1], side[0]), np.subtract(side[3], side[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        d.plate(m, side, (0.05, 0.95), (0.06, 0.90), 0.05, "enamel", 0.02, 0.22)
        m.sign("number" if s > 0 else "habit", d.on(side, a(0.30), 0.48, 0.051), way, 0.50), m.sign("tally" if s > 0 else "joke", d.on(side, a(0.72), 0.48, 0.051), way, 0.44)
        rear = [V(waist[2], 1.92, s), V(waist[3], 1.92, s), V(roof[3], 2.44, s), V(roof[2], 2.44, s)]
        rear = rear if s > 0 else [rear[1], rear[0], rear[3], rear[2]]
        away, b = unit(np.cross(np.subtract(rear[1], rear[0]), np.subtract(rear[3], rear[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(rear, b(0.74), 0.50), away, 0.44)
        g.eye(m, d.on(rear, b(0.92), 0.90), away, (0, 0, 1), 0.06, 0.02)
        m.tread([s * 0.8, 2.5, -0.9], 0.5, 0.5)
        with g.near(m):
            m.box([s * 0.36, 2.56, 0.34], [0.24, 0.15, 0.20], "gun", bevel=0.02), m.face([[s * 0.36 + x, y, 0.442] for x, y in ((-0.09, 2.51), (0.09, 2.51), (0.09, 2.61), (-0.09, 2.61))], "lens")
    g.flap(m, [[-0.80, 2.522, -0.86], [-0.24, 2.522, -0.86], [-0.24, 2.522, -1.60], [-0.80, 2.522, -1.60]], material="team", thick=0.04, hinges="a0")
    with g.near(m), m.same("hat"):    # somebody has left it here
        m.lathe([0.02, 2.52, -1.72], [(0.24, 0.03), (0.23, 0.02), (0.12, 0.02), (0.11, 0.12), (0.07, 0.15)], "strap", 12, cap="strap")
    d.roll(m, [-0.9, 2.42, -2.42], [0.9, 2.42, -2.42], 0.13, "longhorn roll", 4)
    m.sign("nostep", [0.0, 2.523, -0.62], UP, 0.24, (0, 0, 1), on="team")
    m.part = 2
    for s in (1, -1):
        m.sign("tally", [s * 0.512, 2.05, 2.95], [s, 0, 0], 0.40), m.sign("bar", [s * 0.512, 2.05, 4.32], [s, 0, 0], 0.26), m.sign("power", [s * 0.512, 2.06, 4.00], [s, 0, 0], 0.24)
    m.part = 0


def gun_truck():
    """France: a thick howitzer on six wheels. A shield like two wings in the colour of the side, large shells standing ready, and a spade over the whole width."""
    m = Forge(1024, 23)
    m.told = True
    m.lighter = True
    rows = (3.02, -1.20, -2.65)
    m.box([0, 0.98, -0.1], [1.3, 0.44, 8.4], "dark", bottom=True)
    low, high = 1.56, 2.80
    for _ in m.both("side"):
        for z in rows:
            wheel(m, 1.12, z, 0.63, 0.52)
        # The lower half of the cab, with a broad mudguard on top.
        flank(m, 4.42, 1.92, 0.78, low, (1.32, 1.38, 1.38), [(3.02, 0.63, 0.76)], "enamel")
        m.slab([(0.94, 4.44), (1.18, 4.44), (1.42, 4.10), (1.42, 1.92), (0.94, 1.92)], 1.54, 1.70, "team", bevel=0.035)
        cab = [[1.02, 1.62, 4.22], [1.08, 1.62, 1.96], [0.86, high, 2.02], [0.82, high, 3.10]]
        window(m, cab, (0.30, 0.88), (0.20, 0.86), 0.045, 0.03, "sky_glass")
        d.lamp(m, 1.02, 1.20, 4.44, 0.42, 0.16)
        outside_mirror(m, 1.24, 2.05, 3.55)
        steps(m, 1.32, (0.44, 0.70), 2.08, 0.34)
    m.face([[-1.32, 0.78, 4.42], [1.32, 0.78, 4.42], [1.38, low, 4.42], [-1.38, low, 4.42]], "enamel")
    m.face([[1.32, 0.78, 1.92], [-1.32, 0.78, 1.92], [-1.38, low, 1.92], [1.38, low, 1.92]], "shadow")
    with m.only(0, 2):
        d.louvres(m, [[-0.62, 1.0, 4.44], [0.62, 1.0, 4.44], [0.62, 1.44, 4.44], [-0.62, 1.44, 4.44]], count=5, deep=0.05, material="gun")
        m.box([0, 0.76, 4.48], [2.5, 0.24, 0.26], "gun", bottom=True, bevel=0.04)
    prism(m, [(4.30, low, 1.04), (1.96, low, 1.09), (2.02, high, 0.86), (3.10, high, 0.82)], "enamel", 0.05)
    screen = [[-1.03, 1.64, 4.24], [1.03, 1.64, 4.24], [0.82, high, 3.10], [-0.82, high, 3.10]]
    window(m, screen, (0.07, 0.93), (0.10, 0.94), 0.05, 0.04, "sky_glass")
    m.slab(half((0.66, 2.96), (0.70, 2.12)), high - 0.02, high + 0.08, "team", bevel=0.03)
    parts.aerial(m, -0.72, high, 2.16, 0.55)
    # The bed: a dark floor, and on each side a rack like a parapet, with four large shells.
    m.box([0, 1.36, -1.25], [2.60, 0.16, 6.1], "gun", bottom=True, bevel=0.03)
    for _ in m.both("rack"):
        standing(m, 1.16, 1.42, [(1.76, 1.36), (-0.62, 1.36), (-0.62, 1.86), (-0.30, 2.16), (1.44, 2.16), (1.76, 1.86)], "team", 0.04)
        standing(m, 0.34, 0.46, [(1.70, 1.40), (-0.56, 1.40), (-0.56, 1.98), (1.70, 1.98)], "enamel", 0.03)
        m.box([0.81, 1.52, 0.57], [0.74, 0.20, 2.24], "dark")
        for z in (-0.28, 0.29, 0.86, 1.43):
            with m.only(0, 2), m.same("shell"):
                m.lathe([0.81, 1.60, z], [(0.25, 0), (0.25, 0.46), (0.19, 0.74), (0.02, 1.02)], ["pale", "yellow"], 10)
        with m.only(3):
            m.box([0.81, 1.95, 0.57], [0.44, 0.66, 2.0], "yellow", taper=(0.6, 0.9))
        # Lockers under the bed and mudguards behind.
        with m.only(0, 2):
            m.box([1.12, 1.02, 0.62], [0.52, 0.58, 1.60], "enamel", bottom=True, bevel=0.035)
        m.slab([(0.92, -0.72), (1.42, -0.72), (1.42, -3.10), (1.20, -3.42), (0.92, -3.42)], 1.38, 1.56, "team", bevel=0.035)
        # The arms of the spade.
        beam(m, [0.86, 1.36, -3.90], [0.98, 0.70, -4.66], (0.26, 0.24), (0.30, 0.24), "enamel", bevel=0.03)
        with m.only(0, 2):
            m.tube([0.40, 1.42, -3.9], [0.46, 0.72, -4.62], 0.10, "steel", 8)
        d.lamp(m, 0.62, 1.16, -4.26, 0.26, 0.10, "red", -1, False)
    m.solid([[[-1.42, 0.20, -4.66], [1.42, 0.20, -4.66], [1.42, 1.14, -4.46], [-1.42, 1.14, -4.46]], [[1.42, 0.12, -4.92], [-1.42, 0.12, -4.92], [-1.42, 1.14, -4.66], [1.42, 1.14, -4.66]],
             [[1.42, 0.20, -4.66], [1.42, 0.12, -4.92], [1.42, 1.14, -4.66], [1.42, 1.14, -4.46]], [[-1.42, 0.12, -4.92], [-1.42, 0.20, -4.66], [-1.42, 1.14, -4.46], [-1.42, 1.14, -4.66]],
             [[-1.42, 1.14, -4.46], [1.42, 1.14, -4.46], [1.42, 1.14, -4.66], [-1.42, 1.14, -4.66]], [[-1.42, 0.12, -4.92], [1.42, 0.12, -4.92], [1.42, 0.20, -4.66], [-1.42, 0.20, -4.66]]], "hazard", 0.025)

    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 1.42, -2.70], [(1.10, 0), (1.10, 0.14), (0.96, 0.18), (0.90, 0.36)], ["gun", "gun", "enamel"], 18, cap="gun")
    for _ in m.both("cheek"):
        standing(m, 0.44, 0.72, [(-1.80, 1.76), (-3.55, 1.76), (-3.35, 2.60), (-3.00, 3.10), (-2.45, 3.10), (-2.05, 2.60)], "enamel", 0.05)
        with m.only(0, 2):
            m.tube([0.70, 2.76, -2.70], [0.82, 2.76, -2.70], 0.24, "gun", 12)
        # The wings of the shield lean far back and sweep back too.
        a, b, c, e = map(np.array, ([0.38, 1.80, -1.20], [1.40, 1.80, -1.86], [1.30, 3.06, -2.78], [0.38, 3.36, -2.18]))
        thick = np.array([-0.04, -0.09, -0.11])
        m.solid([[a, b, c, e], [b + thick, a + thick, e + thick, c + thick], [b, b + thick, c + thick, c], [a + thick, a, e, e + thick], [e, c, c + thick, e + thick], [a + thick, b + thick, b, a]], ["team", "enamel"] + ["enamel"] * 4, 0.03)
        m.outline([a, b, c, e], 0.13, 0.28, 0.03)
        with m.only(0, 2):
            m.box([0.98, 2.04, -3.12], [0.50, 0.66, 1.0], "team", bevel=0.05, taper=(0.85, 0.85))
    m.place(0, 2.76, -2.70, 0, -0.17)
    m.box([0, -0.36, 0.75], [0.66, 0.30, 3.0], "enamel", bottom=True, bevel=0.04)
    m.box([0, 0.08, 0.60], [0.86, 0.80, 1.10], "enamel", bottom=True, bevel=0.06)
    m.part = 2
    m.box([0, 0.02, -1.10], [0.76, 0.74, 0.90], "gun", bottom=True, bevel=0.06)
    drum(m, 0, 0.02, [(-0.75, 0.34), (2.70, 0.34), (2.76, 0.28)], ["enamel", "enamel"], 14)
    drum(m, 0, 0.02, [(2.70, 0.25), (6.60, 0.225)], "gun", 14)
    for z in (3.40, 4.60):
        with m.only(0, 2), m.same("ring"):
            m.place(0, 2.76, -2.70, 0, -0.17)
            drum(m, 0, 0.02, [(z - 0.16, 0.25), (z - 0.15, 0.335), (z - 0.07, 0.34)], "gun", 12)
            drum(m, 0, 0.02, [(z - 0.07, 0.33), (z + 0.07, 0.33)], "blue_glow", 12)
            drum(m, 0, 0.02, [(z + 0.07, 0.34), (z + 0.15, 0.335), (z + 0.16, 0.25)], "gun", 12)
    # The muzzle brake: two broad blocks with a gap for the gas.
    for z in (6.52, 7.12):
        with m.same("brake"):
            m.box([0, 0.02, z], [0.92, 0.60, 0.36], "enamel", bottom=True, bevel=0.06)
    m.box([0, 0.02, 6.82], [0.52, 0.42, 0.40], "gun", bottom=True)
    m.disc([0, 0.02, 7.306], [0, 0, 1], 0.17, "black", 10)
    m.place()
    m.part = 0
    howitzer_gear(m, rows)
    return m


def howitzer_gear(m, rows):
    """Six people serve this gun: a rammer, a seat, a table for the map, wine, and what they write on the shells."""
    for s in (1, -1):
        # The doors and the guards of the cab.
        m.sign("number", [s * 1.392, 1.34, 2.16], [s, 0, 0], 0.34), m.sign("arrows", [s * 1.385, 1.24, 4.10], [s, 0, 0], 0.18)
        cab = [[1.02, 1.62, 4.22], [1.08, 1.62, 1.96], [0.86, 2.80, 2.02], [0.82, 2.80, 3.10]]
        cab = cab if s > 0 else [[-x, y, z] for x, y, z in (cab[1], cab[0], cab[3], cab[2])]
        way, a = unit(np.cross(np.subtract(cab[1], cab[0]), np.subtract(cab[3], cab[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        g.grab(m, d.on(cab, a(0.94), 0.28), d.on(cab, a(0.94), 0.72), 0.06, 0.015, way)
        for h in (0.10, 0.94):
            g.hinge(m, d.on(cab, a(0.27), h), [0, 1, 0], way, 0.10)
        m.tread([s * 1.2, 1.70, 2.6], 0.5, 0.6), m.tread([s * 1.3, 1.6, 2.0], 0.3, 0.6)
        g.jerry(m, s * 1.20, 1.70, 2.16, np.pi / 2, "pale") if s > 0 else g.coil(m, -1.18, 1.70, 2.30, 0.16, 3, 0.022, "howitzer coil")
        m.sign("bare", [s * 1.18, 1.704, 3.3], UP, 0.34, (0, 0, 1), on="team")
        # The rack: signs on its wall, writing on the shells, straps, a net over the edge.
        m.sign("habit" if s < 0 else "joke", [s * 1.422, 1.76, 1.10], [s, 0, 0], 0.60, on="team"), m.sign("number", [s * 1.422, 1.76, 0.36], [s, 0, 0], 0.60, on="team"), m.sign("tally", [s * 1.422, 1.72, -0.28], [s, 0, 0], 0.44, on="team")
        for z in (-0.28, 0.29, 0.86, 1.43):
            m.sign("chalk", [s * 0.81 + s * 0.246, 1.92, z], [s, 0, 0], 0.26)
        for z in (0.0, 0.57, 1.14):
            m.gap([[s * 1.424, 1.42, z], [s * 1.424, 2.12, z]], [s, 0, 0], 0.02)
        with m.only(0, 1):
            m.hose([[s * 0.56, 2.08, -0.40], [s * 0.54, 2.10, 0.57], [s * 0.56, 2.08, 1.60]], 0.018, "strap", 4), m.hose([[s * 1.06, 2.08, -0.40], [s * 1.08, 2.10, 0.57], [s * 1.06, 2.08, 1.60]], 0.018, "strap", 4)
        # Lockers under the bed: lids; flaps behind the wheels; a step.
        low = [[s * 1.384, 0.78, 1.36], [s * 1.384, 0.78, -0.12], [s * 1.384, 1.28, -0.12], [s * 1.384, 1.28, 1.36]]
        low = low if s > 0 else [low[1], low[0], low[3], low[2]]
        g.flap(m, low, (0.05, 0.46), (0.08, 0.92), "plain", 0.03, "b1"), g.flap(m, low, (0.54, 0.95), (0.08, 0.92), "plain", 0.03, "b1")
        m.sign("wrench", d.on(low, 0.25, 0.30, 0.031), [s, 0, 0], 0.24), m.sign("fuel", d.on(low, 0.75, 0.30, 0.031), [s, 0, 0], 0.24)
        g.mudflap(m, s * 1.12, 0.40, 1.10, 2.02, 0.50), g.mudflap(m, s * 1.12, 0.40, 1.36, -3.40, 0.50)
        m.tread([s * 1.2, 1.56, -1.6], 0.6, 0.6), m.tread([s * 1.2, 1.56, -3.0], 0.5, 0.5)
        m.sign("step", [s * 1.18, 1.563, -1.05], UP, 0.24, (0, 0, 1), on="team")
    # Between the racks the rammer and its brush; on the cab a map in its tube and a roll.
    with m.only(0, 1):
        m.tube([0.0, 1.50, -0.50], [0.0, 1.50, 1.62], 0.030, "wood", 6), m.tube([0.0, 1.50, 1.44], [0.0, 1.50, 1.72], 0.085, "rope", 8)
    g.bucket(m, 0.0, 1.44, -0.72, 0.13, 0.24), d.roll(m, [-0.48, 2.98, 2.42], [0.48, 2.98, 2.42], 0.11, "howitzer roll", 2)
    m.tread([0, 0.3, -4.9], 1.4, 0.7)
    for x in (-0.9, 0.9):
        g.eye(m, [x, 0.74, 4.61], [0, 0, 1], (1, 0, 0), 0.08, 0.026)
    g.rope(m, [[-0.9, 0.80, 4.70], [-0.4, 0.58, 4.72], [0.4, 0.58, 4.72], [0.9, 0.80, 4.70]], 0.026)
    m.part = 1
    for s in (1, -1):
        a, b, c, e = (np.array(q) * [s, 1, 1] for q in ([0.38, 1.80, -1.20], [1.40, 1.80, -1.86], [1.30, 3.06, -2.78], [0.38, 3.36, -2.18]))
        wing = [a, b, c, e] if s > 0 else [b, a, e, c]
        way = unit(np.cross(np.subtract(wing[1], wing[0]), np.subtract(wing[3], wing[0])))
        way = way if way[1] + way[2] > 0 else -way
        m.sign("number" if s > 0 else "habit", d.on(wing, 0.5, 0.62) + way * 0.004, way, 0.70, on="team"), m.sign("bar", d.on(wing, 0.5, 0.10) + way * 0.004, way, 0.24, on="team")
        with g.near(m):    # a small window with a lid in each wing
            p = d.on(wing, 0.5, 0.34) + way * 0.02
            m.box(p, [0.30, 0.10, 0.12], "gun")
        # A seat for the one who aims, and a wheel to turn.
        with m.only(0, 1):
            m.box([s * 1.02, 1.86, -3.86], [0.36, 0.07, 0.32], "strap", bottom=True), m.beam([s * 0.70, 1.80, -3.40], [s * 1.02, 1.82, -3.86], 0.06, "gun")
            m.hose([[s * 0.80, 2.24 + 0.15 * np.cos(t), -3.40 + 0.15 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 10)], 0.016, "gun", 4), m.tube([s * 0.70, 2.24, -3.40], [s * 0.82, 2.24, -3.40], 0.03, "gun", 6)
        m.sign("tally" if s > 0 else "chalk", [s * 0.722, 2.30, -2.9], [s, 0, 0], 0.40)
        g.eye(m, [s * 0.58, 3.10, -2.72], UP, (0, 0, 1), 0.07, 0.024)
    m.place(0, 2.76, -2.70, 0, -0.17)
    m.part = 2
    for s in (1, -1):    # the barrel tells what it did
        m.sign("tally", [s * 0.342, 0.02, 1.30], [s, 0, 0], 0.36), m.sign("tally", [s * 0.342, 0.02, 1.85], [s, 0, 0], 0.36)
        m.sign("soot", [s * 0.462, 0.02, 6.52], [s, 0, 0], 0.36), m.sign("soot", [s * 0.462, 0.02, 7.12], [s, 0, 0], 0.36)
    m.part = 1
    d.roll(m, [0.0, 0.62, 0.20], [0.0, 0.62, 1.00], 0.12, "gun cover", 2)
    m.place()
    m.part = 0


def cuirassier():
    """France: six high wheels, each under a guard of its own, a sharp prow, a long gun, a drum of shells and the high plume of a helmet."""
    m = Forge(1024, 112)
    m.told = True
    m.lighter = True
    rows = (2.66, 0.12, -2.42)
    for _ in m.both("side"):
        for z in rows:
            wheel(m, 1.33, z, 0.76, 0.54)
            with m.same("guard"):
                fender(m, 0.92, 1.62, z, 1.26, 1.74, 1.10, 0.62, "team")
                m.row([1.54, 1.74, z + 0.52], [1.54, 1.74, z - 0.52], UP, 0.26, 0.022)
        d.lamp(m, 0.62, 1.12, 3.86, 0.26, 0.13)
        d.lamp(m, 0.70, 1.20, -3.72, 0.26, 0.10, "red", -1, False)
    m.box([0, 0.78, -0.3], [1.5, 0.5, 6.0], "dark", bottom=True)
    # The hull: a blade from above, with a ridge along its prow.
    belt, deck = half((0.10, 4.37), (0.98, 2.70), (1.06, -3.10), (0.78, -3.78)), half((0.08, 3.30), (0.80, 1.90), (0.94, -3.00), (0.70, -3.56))
    m.slab(half((0.10, 3.80), (0.80, 2.50), (0.86, -3.0), (0.66, -3.5)), 0.74, 1.24, "shadow", high=belt)
    m.slab(belt, 1.24, 1.92, "enamel", high=deck, bevel=0.05)
    big_fan(m, 0, 1.91, -3.0, 0.40)
    d.hatch(m, 0, 1.92, 1.98, 0.27, scopes=0)

    m.part = 1
    # The turret: two breastplates that meet in front in an edge.
    waist, roof = half((0.12, 2.10), (1.12, 0.82), (1.23, -0.90), (0.92, -1.62)), half((0.10, 1.05), (0.74, 0.36), (0.86, -0.90), (0.66, -1.50))
    with m.only(0, 2):
        m.slab([(x * 0.84, z * 0.84) for x, z in waist], 1.90, 2.04, "gun")
    m.slab([(x * 0.92, z * 0.92) for x, z in waist], 2.02, 2.20, "shadow", high=waist)
    m.slab(waist, 2.20, 2.74, "enamel", high=roof, bevel=0.05)
    V = lambda p, y: np.array([p[0], y, p[1]])
    for _ in m.both("breast"):
        plate = [V(waist[0], 2.20), V(waist[1], 2.20), V(roof[1], 2.74), V(roof[0], 2.74)]
        with m.only(0, 2):
            d.plate(m, plate, (0.16, 0.95), (0.05, 0.90), 0.10, "enamel", 0.04, 0.24)
        parts.smoke_launchers(m, 1.16, 2.38, -0.85, 1)
    # The second magazine: a thick drum across the back.
    m.tube([-1.10, 2.44, -2.18], [1.10, 2.44, -2.18], 0.60, "enamel", 16, bevel=0.03)
    for x in (-0.86, 0.86):
        with m.same("band"):
            m.tube([x - 0.11, 2.44, -2.18], [x + 0.11, 2.44, -2.18], 0.63, "gun", 16)
    # The plume: a comb of brass with a thick brush on it that falls to the back.
    standing(m, -0.10, 0.10, [(0.78, 2.70), (-1.50, 2.70), (-1.62, 3.10), (-0.70, 3.36), (0.10, 3.34), (0.62, 3.02)], "brass", 0.03)
    horn(m, [[0, 2.98, 0.84], [0, 3.30, 0.42], [0, 3.42, -0.20], [0, 3.40, -0.90], [0, 3.22, -1.60], [0, 3.06, -2.20], [0, 2.86, -2.86]],
         [(0.16, 0.16), (0.36, 0.28), (0.46, 0.32), (0.50, 0.34), (0.50, 0.30), (0.44, 0.22), (0.24, 0.10)], "team", crease=30)
    m.part = 2
    drum(m, 0, 2.30, [(1.50, 0.27), (2.30, 0.25), (2.36, 0.18)], "enamel", 12)
    gun(m, 2.30, 2.30, 6.64, 0.165, (3.40, 4.60))
    m.part = 0
    cuirassier_gear(m, belt, deck, waist, roof)
    return m


def cuirassier_gear(m, belt, deck, waist, roof):
    """An armoured car of people who like to eat well: a basket with loaves, a pot, wine, and all the tools for a wheel."""
    V = lambda p, y, s=1: np.array([p[0] * s, y, p[1]])
    turn_ = lambda q, s: q if s > 0 else [q[1], q[0], q[3], q[2]]
    normal = lambda q: unit(np.cross(np.subtract(q[1], q[0]), np.subtract(q[3], q[0])))
    for s in (1, -1):
        # The prow: a thick plate on each side of the edge, links and lids, lamps behind bars.
        prow = turn_([V(belt[0], 1.24, s), V(belt[1], 1.24, s), V(deck[1], 1.92, s), V(deck[0], 1.92, s)], s)
        way, a = normal(prow), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        two = lambda p, q: (min(a(p), a(q)), max(a(p), a(q)))
        d.plate(m, prow, two(0.10, 0.96), (0.06, 0.94), 0.055, "enamel", 0.02, 0.24)
        g.flap(m, prow, two(0.55, 0.90), (0.44, 0.88), "plain", 0.095, "b1")
        g.spare_links(m, d.on(prow, min(a(0.16), a(0.48)), 0.14, 0.055), d.on(prow, max(a(0.16), a(0.48)), 0.14, 0.055), way, 0.32, 4)
        m.sign("number", d.on(prow, a(0.33), 0.68, 0.056), way, 0.44), m.sign("chalk" if s > 0 else "weight", d.on(prow, a(0.80), 0.24, 0.056), way, 0.28)
        g.eye(m, d.on(prow, a(0.13), 0.30, 0.05), way, (0, 1, 0), 0.075, 0.026)
        m.tread(d.on(prow, a(0.5), 0.9), 0.7, 0.4)
        # On the guards: a rope, a jack, a lid, steps between the wheels.
        for z in (2.66, 0.12, -2.42):
            m.tread([s * 1.4, 1.74, z], 0.45, 0.5)
            for e in (-0.55, 0.55):
                g.hinge(m, [s * 1.30, 1.745, z + e], [1, 0, 0], UP, 0.30, 0.020)
            g.mudflap(m, s * 1.33, 0.62, 1.24, z - 1.06, 0.52)
        if s > 0:
            g.rope(m, [[1.20, 1.77, 0.55], [1.44, 1.77, 0.40], [1.22, 1.77, 0.12], [1.46, 1.77, -0.10], [1.22, 1.77, -0.36]], 0.026)
        else:
            g.shovel(m, [-1.26, 1.745, -0.40], [-1.26, 1.745, 0.62], UP), g.shovel(m, [-1.46, 1.745, 0.60], [-1.46, 1.745, -0.38], UP, "axe")
        m.sign("step", [s * 1.40, 1.744, 2.94], UP, 0.24, (0, 0, 1), on="team")
        d.crate(m, s * 1.30, 0.86, 1.40, (0.40, 0.36, 0.60), "pale", "cuirassier box"), d.crate(m, s * 1.30, 0.86, -1.15, (0.40, 0.36, 0.60), "pale", "cuirassier box")
        g.rung(m, [s * 1.50, 0.80, 1.40], [s, 0, 0]), g.rung(m, [s * 1.50, 0.80, -1.15], [s, 0, 0])
        for z in (1.40, -1.15):
            with m.only(0, 1):
                m.box([s * 1.20, 0.84, z], [0.62, 0.05, 0.70], "gun", bottom=True)
    # Behind: a wheel, a bottle of air, a ladder.
    rear = [[0.78, 1.24, -3.78], [-0.78, 1.24, -3.78], [-0.70, 1.92, -3.56], [0.70, 1.92, -3.56]]
    way = normal(rear)
    g.spare_wheel(m, d.on(rear, 0.74, 0.42), way, 0.42, 0.22, "pale", "cuirassier spare", 14)
    m.sign("number", d.on(rear, 0.28, 0.66), way, 0.50), g.flask(m, d.on(rear, 0.10, 0.20, 0.08), d.on(rear, 0.46, 0.20, 0.08), 0.07)
    for x in (-0.5, 0.5):
        g.eye(m, [x, 1.08, -3.62], [0, 0, -1], (1, 0, 0), 0.08, 0.028)

    m.part = 1
    for s in (1, -1):
        side = turn_([V(waist[1], 2.20, s), V(waist[2], 2.20, s), V(roof[2], 2.74, s), V(roof[1], 2.74, s)], s)
        way, a = normal(side), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        two = lambda p, q: (min(a(p), a(q)), max(a(p), a(q)))
        d.plate(m, side, two(0.04, 0.44), (0.06, 0.92), 0.06, "enamel", 0.02, 0.22), d.plate(m, side, two(0.50, 0.96), (0.06, 0.92), 0.06, "enamel", 0.02, 0.22)
        m.sign("habit" if s < 0 else "number", d.on(side, a(0.24), 0.50, 0.061), way, 0.52), m.sign("tally" if s > 0 else "joke", d.on(side, a(0.72), 0.52, 0.061), way, 0.46)
        plate = turn_([V(waist[0], 2.20, s), V(waist[1], 2.20, s), V(roof[1], 2.74, s), V(roof[0], 2.74, s)], s)
        m.tread(d.on(plate, 0.5, 0.95), 0.4, 0.5)
        # The roof: a round lid on one side, a long one on the other, eyes of glass in front.
        for z in (0.05, -1.36):
            g.eye(m, [s * 0.70, 2.745, z], UP, (0, 0, 1), 0.055, 0.018)
        with g.near(m):
            m.box([s * 0.40, 2.80, 0.42], [0.22, 0.14, 0.18], "gun", bevel=0.02)
            m.face([[s * 0.40 + x, y, 0.512] for x, y in ((-0.08, 2.76), (0.08, 2.76), (0.08, 2.85), (-0.08, 2.85))], "lens")
    d.hatch(m, 0.46, 2.74, -0.34, 0.24, scopes=0)
    g.flap(m, [[-0.72, 2.742, 0.06], [-0.24, 2.742, 0.06], [-0.24, 2.742, -0.72], [-0.72, 2.742, -0.72]], material="plain", thick=0.045, hinges="a0")
    m.sign("nostep", [0.46, 2.744, -1.10], UP, 0.26, (0, 0, 1))
    # On the drum of shells: straps, and a basket with two loaves, a pot and bottles.
    for s in (-1, 1):
        m.sign("bar", [s * 0.42, 2.44, -2.783], [0, 0, -1], 0.24)
    for x in (0.44, 0.70):
        with m.only(0, 0):
            m.tube([x - 0.02, 2.44, -2.18], [x + 0.02, 2.44, -2.18], 0.612, "strap", 16)
    m.place(-0.52, 3.00, -2.18)
    with m.only(0, 1):
        m.slab([(-0.26, 0.20), (0.26, 0.20), (0.26, -0.20), (-0.26, -0.20)], 0.0, 0.20, "rope", top="dark", inset=-0.12, bevel=0.01)
        for z, y in ((-0.06, 0.25), (0.08, 0.27)):
            m.tube([-0.30, y, z], [0.32, y + 0.05, z + 0.03], 0.055, "wood", 8)
        m.lathe([0.12, 0.14, -0.13], [(0.045, 0), (0.045, 0.16), (0.018, 0.22), (0.018, 0.29)], "green", 8, cap="wood")
    m.place()
    d.roll(m, [0.30, 3.13, -2.18], [0.96, 3.13, -2.18], 0.12, "cuirassier roll", 2)
    m.part = 0


def cog(m, y, z, low, high, inner, outer, teeth, material, top=None):
    """A toothed wheel that lies level."""
    points = []
    for n in range(teeth):
        t = 2 * np.pi * n / teeth
        step = 2 * np.pi / teeth
        for a, r in ((-0.27, inner), (-0.17, outer), (0.17, outer), (0.27, inner)):
            points.append((r * np.sin(t + a * step), z + r * np.cos(t + a * step)))
    m.slab(points, low, high, material, top, bevel=0.025, bottom=False)


def workshop_walker():
    """Germany: a workshop under a broad saddle roof, on four strong legs. On the roof a crane stands on a large toothed wheel, and there is light behind its windows."""
    m = Forge(1024, 113)
    m.told = True
    m.lighter = True
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        m.part = 4 + n
        way = lambda a, b, c: np.array([x * a, b, z * c])
        hip, knee, ankle = way(1.25, 1.90, 1.50), way(2.52, 2.92, 2.28), way(2.74, 0.44, 2.58)
        side = np.array([z, 0, -x]) / np.sqrt(2)
        with m.only(0, 2):
            m.tube(hip - side * 0.30, hip + side * 0.30, 0.36, "gun", 12, bevel=0.03)
        beam(m, hip, knee, (0.40, 0.36), (0.36, 0.32), "gun")
        beam(m, hip + (knee - hip) * 0.22 + [0, 0.24, 0], hip + (knee - hip) * 0.90 + [0, 0.20, 0], (0.74, 0.60), (0.18, 0.16), "team", bevel=0.035)
        out, to = unit(np.array([x, 0, z])), ankle - knee
        with m.only(0, 2):
            for s in (1, -1):
                beam(m, knee + side * s * 0.25 + [0, -0.06, 0], ankle + side * s * 0.19, (0.15, 0.40), (0.13, 0.24), "enamel", bevel=0.03)
            beam(m, knee + to * 0.26 + out * 0.10, knee + to * 0.58 + out * 0.10, (0.42, 0.12), (0.40, 0.12), "enamel", bevel=0.025)
        with m.only(3):
            beam(m, knee + [0, -0.06, 0], ankle, (0.60, 0.32), (0.50, 0.30), "enamel")
        g.ram(m, knee + to * 0.08 - out * 0.02, knee + to * 0.93 - out * 0.02, 0.085, 0.60)
        for s in (1, -1):    # and two short ones that hold the foot level
            g.ram(m, knee + to * 0.70 + side * s * 0.23 + out * 0.10, way(2.72, 0.22, 2.60) + side * s * 0.34 + out * 0.36, 0.05, 0.5)
        g.joint(m, ankle, side, 0.20, 0.58, "enamel")
        with m.only(0):    # rams along the thigh and the shin
            q = hip * 0.95 + [0, -0.42, 0]
            m.tube(q, q * 0.45 + (knee + [0, -0.34, 0]) * 0.55, 0.10, "gun", 8)
            m.tube(q * 0.5 + (knee + [0, -0.34, 0]) * 0.5, knee + [0, -0.34, 0], 0.06, "steel", 8)
        m.tube(knee - side * 0.36, knee + side * 0.36, 0.31, "gun", 12, bevel=0.03)
        with m.only(0, 2):
            m.tube(knee - side * 0.39, knee + side * 0.39, 0.17, "enamel", 10)
        m.tube(ankle - [0, 0.22, 0], ankle + [0, 0.12, 0], 0.20, "gun", 8)
        with m.only(3):
            m.box(way(2.72, 0.12, 2.60), [0.90, 0.24, 0.90], "enamel", taper=(0.6, 0.6))
        with m.only(0, 2):
            m.lathe(way(2.72, 0, 2.60), [(0.64, 0.0), (0.64, 0.09), (0.50, 0.15), (0.24, 0.32)], ["gun", "gun", "enamel"], 10, cap="gun", smooth=False)
        with m.only(0, 1):
            for t in np.arange(5) * 2 * np.pi / 5 + 0.3:
                c = np.array([np.cos(t), 0, np.sin(t)])
                m.solid([[way(2.72, 0.13, 2.60) + c * 0.50 + np.cross(UP, c) * 0.10, way(2.72, 0.13, 2.60) + c * 0.50 - np.cross(UP, c) * 0.10, way(2.72, 0.01, 2.60) + c * 0.84][::k] for k in (1, -1)], "gun")
    m.part = 0
    # The floor, the walls, and the driver's room in front.
    m.slab(half((0.95, 2.10), (1.30, 1.55), (1.30, -2.05), (1.05, -2.40)), 1.70, 2.14, "shadow", bottom=True, bevel=0.05)
    m.box([0, 2.92, -0.50], [2.50, 1.60, 3.40], "enamel", bevel=0.05)
    prism(m, [(2.50, 2.14, 1.00), (1.15, 2.14, 1.10), (1.15, 3.42, 1.0), (1.72, 3.42, 0.92)], "enamel", 0.05)
    screen = [[-1.0, 2.16, 2.50], [1.0, 2.16, 2.50], [0.92, 3.42, 1.72], [-0.92, 3.42, 1.72]]
    window(m, screen, (0.07, 0.93), (0.24, 0.93), 0.05, 0.04, "sky_glass")
    for _ in m.both("wall"):
        wall = [[1.25, 2.14, 1.10], [1.25, 2.14, -2.10], [1.25, 3.66, -2.10], [1.25, 3.66, 1.10]]
        # A wide gate with light behind it, and strong ribs.
        with m.only(0, 2):
            m.face([d.on(wall, a, b, 0.012) for a, b in ((0.24, 0.10), (0.76, 0.10), (0.76, 0.70), (0.24, 0.70))], "amber")
            for z in (0.42, -0.50, -1.42):
                with m.same("post"):
                    m.box([1.28, 2.75, z], [0.14, 1.16, 0.14], "gun", bottom=True)
        for z in (0.92, -1.92):
            with m.only(0, 2), m.same("rib"):
                m.box([1.32, 2.88, z], [0.22, 1.46, 0.32], "enamel", bottom=True, bevel=0.04)
        d.lamp(m, 0.70, 1.94, 2.12, 0.30, 0.13)
        # The roof stands out over the walls. White edges, a large field, and a window in it.
        a, b, c, e = [1.86, 3.40, 1.94], [1.86, 3.40, -2.50], [0.34, 4.40, -2.50], [0.34, 4.40, 1.94]
        slope = np.array([a, b, c, e], float)
        low_ = slope - [0.0, 0.16, 0]
        m.solid([slope, low_[::-1]] + [[low_[k], low_[(k + 1) % 4], slope[(k + 1) % 4], slope[k]] for k in range(4)], "enamel", 0.04)
        for u in ((0.03, 0.49), (0.51, 0.97)):
            d.plate(m, slope, u, (0.06, 0.98), 0.05, "team", 0.025, 0.26)
        for u in (0.25,):
            with m.only(0, 2), m.same("roof light"):
                quad = [d.on(slope, u + p * 0.13, v, 0.055) for p, v in ((-1, 0.26), (1, 0.26), (1, 0.64), (-1, 0.64))]
                d.plate(m, quad, thick=0.06, material="gun", bevel=0.02)
                m.face([d.on(quad, p, v, 0.07) for p, v in ((0.12, 0.12), (0.88, 0.12), (0.88, 0.88), (0.12, 0.88))], "amber")
    prism(m, [(1.94, 4.24, 0.42), (-2.50, 4.24, 0.42), (-2.50, 4.45, 0.34), (1.94, 4.45, 0.34)], "enamel", 0.04)
    for z, turned in ((1.60, False), (-2.30, True)):    # the gables
        gable = [[-1.30, 3.42, z], [1.30, 3.42, z], [0.34, 4.28, z], [-0.34, 4.28, z]]
        m.face(gable[::-1] if turned else gable, "enamel")
    with m.only(0):    # rails along the ridge, and a ladder at the back
        for x in (-0.30, 0.30):
            for z0, z1 in ((0.86, 1.86), (-2.42, -1.46)):
                m.hose([[x, 4.44, z0], [x, 4.70, z0], [x, 4.70, (z0 + z1) / 2], [x, 4.70, z1], [x, 4.44, z1]], 0.03, "gun", 5)
            m.tube([x * 0.9, 1.9, -2.42], [x * 0.9, 4.3, -2.42], 0.035, "gun", 6)
        for y in np.linspace(2.1, 4.1, 7):
            m.tube([-0.27, y, -2.42], [0.27, y, -2.42], 0.028, "steel", 5, ends=False)
    for _ in m.both("chain"):    # cables under the eaves, and tools hanging on the wall
        with m.only(0):
            m.hose([[1.42, 3.42, z] for z in np.linspace(1.4, -2.2, 6)], 0.035, "gun", 6)
            for z in (0.62, -1.66):
                parts.can(m, 1.40, 2.16, z)
    # A chimney on the slope.
    with m.only(0, 2):
        m.box([0.98, 4.30, -1.90], [0.52, 0.90, 0.52], "enamel", bevel=0.04)
    m.tube([0.98, 4.6, -1.90], [0.98, 5.20, -1.90], 0.21, "gun", 10)

    m.part = 1
    with m.only(0, 2):
        cog(m, 0, -0.30, 4.46, 4.68, 0.80, 1.02, 12, "steel")
    with m.only(3):
        m.slab([(x, z - 0.30) for x, z in parts.ring(8, 0.82)], 4.46, 4.70, "gun")
    with m.only(0, 2):
        m.lathe([0, 4.68, -0.30], [(0.62, 0), (0.58, 0.16), (0.40, 0.24)], ["gun", "yellow"], 14, cap="gun")
    m.box([0, 5.0, -0.34], [0.62, 0.52, 0.86], "yellow", bottom=True, bevel=0.06, taper=(0.9, 0.75))
    m.box([0, 5.0, -0.92], [0.56, 0.42, 0.34], "gun", bottom=True, bevel=0.04)
    beam(m, [0, 5.05, -0.20], [0, 6.02, 1.36], (0.40, 0.44), (0.34, 0.36), "yellow", bevel=0.04)
    beam(m, [0, 6.02, 1.22], [0, 5.26, 3.34], (0.34, 0.38), (0.24, 0.24), "yellow", bevel=0.04)
    m.tube([-0.26, 6.0, 1.34], [0.26, 6.0, 1.34], 0.25, "gun", 10)
    with m.only(0, 2):
        m.tube([0, 5.62, 0.02], [0, 6.02, 0.78], 0.08, "steel", 6)
        m.tube([-0.20, 5.24, 3.34], [0.20, 5.24, 3.34], 0.19, "gun", 10)
    for x in (-1, 1):    # the claw
        beam(m, [x * 0.10, 5.20, 3.36], [x * 0.36, 4.92, 3.52], (0.17, 0.15), (0.17, 0.15), "gun")
        beam(m, [x * 0.36, 4.96, 3.50], [x * 0.10, 4.56, 3.68], (0.17, 0.10), (0.17, 0.10), "gun")
    m.part = 0
    walker_gear(m)
    return m


def walker_gear(m):
    """The workshop: every tool has its hook. A clock that is never right hangs on the gable, geraniums below the window, and a gnome keeps watch."""
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        m.part = 4 + n
        knee, ankle = np.array([x * 2.52, 2.92, z * 2.28]), np.array([x * 2.74, 0.44, z * 2.58])
        along = unit(ankle - knee)
        out = unit(np.array([x, 0, z]) - along * (np.array([x, 0, z]) @ along))
        side = unit(np.array([z, 0, -x]))
        shin = lambda t, o=0.0, a=0.0: knee * (1 - t) + ankle * t + out * o + side * a
        m.sign("number" if n % 2 == 0 else "arrows", shin(0.42) + out * 0.166, out, 0.34 if n % 2 == 0 else 0.20)
        with m.only(0, 1):
            m.hose([shin(0.04, 0.0, 0.32), shin(0.2, 0.02, 0.36), shin(0.6, 0.02, 0.32), shin(0.95, 0.0, 0.26)], 0.030, "black", 5)
            for t in (0.20, 0.64):
                m.box(shin(t), [0.60 - 0.12 * t, 0.08, 0.36], "gun", bottom=True)
        for t in (0.15, 0.55, 0.9):
            m.tread(shin(t, 0.16), 0.4, 0.4 + 0.3 * t)
        m.tread([x * 2.72, 0.12, z * 2.60], 0.6, 0.8)
        g.eye(m, [x * 1.98, 2.78, z * 1.94], UP, side, 0.07, 0.024)
    m.part = 0
    for s in (1, -1):
        slope = [[s * 1.86, 3.40, 1.94], [s * 1.86, 3.40, -2.50], [s * 0.34, 4.40, -2.50], [s * 0.34, 4.40, 1.94]]
        slope = slope if s > 0 else [slope[1], slope[0], slope[3], slope[2]]
        way, a = unit(np.cross(np.subtract(slope[1], slope[0]), np.subtract(slope[3], slope[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(slope, a(0.66), 0.52, 0.054), way, 0.86, on="team"), m.sign("habit" if s > 0 else "joke", d.on(slope, a(0.86), 0.52, 0.054), way, 0.74, on="team")
        for u, v in ((0.06, 0.90), (0.94, 0.90)):
            g.eye(m, d.on(slope, u, v, 0.05), way, (0, 0, 1), 0.08, 0.026)
        m.tread(d.on(slope, a(0.48), 0.5), 0.5, 0.6), m.tread(d.on(slope, a(0.96), 0.2), 0.4, 0.6)
        out = [s, 0, 0]
        m.sign("wrench", [s * 1.432, 3.18, 0.92], out, 0.30), m.sign("power", [s * 1.432, 3.18, -1.92], out, 0.28), m.sign("weight", [s * 1.432, 2.70, 0.92], out, 0.26)
        # Tools on the ribs and between them: a saw, a hammer, spanners in a row by size.
        with g.near(m):
            m.tube([s * 1.40, 3.50, 0.70], [s * 1.40, 3.50, -1.72], 0.018, "gun", 5)
        g.grab(m, [s * 1.25, 2.30, 1.16], [s * 1.25, 2.62, 1.16], 0.07, 0.016, out), g.rung(m, [s * 1.28, 1.92, 0.0], out, wide=0.5)
        # A box of flowers below the driver's window.
        with g.near(m):
            m.box([s * 0.56, 2.16, 2.56], [0.72, 0.14, 0.16], "wood", bottom=True, bevel=0.012)
            for k in range(7):
                p = np.array([s * 0.56 - 0.30 + 0.10 * k, 2.25 + 0.025 * (k % 3), 2.56 + 0.03 * (-1) ** k])
                m.lathe(p, [(0.02, 0), (0.055, 0.03), (0.03, 0.075)], ("green", "red", "green", "bone", "green", "red", "green")[k], 6, cap="red" if k % 2 else "green")
    # The clock on the gable: a small house of wood with a face of brass, two cones on chains.
    with g.near(m):
        m.box([0, 3.88, 1.70], [0.30, 0.32, 0.18], "wood", bottom=True, bevel=0.012)
        m.solid([[[-0.24, 4.00, 1.62], [0.0, 4.22, 1.62], [0.0, 4.22, 1.86], [-0.24, 4.00, 1.86]][::-1], [[0.24, 4.00, 1.62], [0.0, 4.22, 1.62], [0.0, 4.22, 1.86], [0.24, 4.00, 1.86]]], "red")
        m.tube([0, 3.88, 1.785], [0, 3.88, 1.80], 0.095, "bone", 12)
        m.box([0, 3.91, 1.806], [0.014, 0.075, 0.008], "black"), m.box([0.022, 3.88, 1.806], [0.055, 0.014, 0.008], "black")
        for x, y in ((-0.06, 3.46), (0.07, 3.36)):
            m.tube([x, 3.72, 1.74], [x, y + 0.10, 1.74], 0.006, "gilt", 4), m.lathe([x, y, 1.74], [(0.012, 0), (0.035, 0.03), (0.02, 0.10)], "brass", 6)
    # The gnome on the crane's great wheel does not turn with it: it stands on the ridge.
    with g.near(m):
        x, y, z = 0.0, 4.45, 1.74
        m.lathe([x, y, z], [(0.07, 0), (0.085, 0.10), (0.06, 0.19)], "green", 8), m.lathe([x, y + 0.18, z], [(0.05, 0), (0.06, 0.05), (0.04, 0.10)], "bone", 8), m.lathe([x, y + 0.26, z], [(0.065, 0), (0.035, 0.10), (0.001, 0.20)], "red", 8)
    # Behind: a spare wheel for others, a vice, a barrel; a number beside the ladder.
    g.spare_wheel(m, [0.82, 2.86, -2.20], [0, 0, -1], 0.34, 0.16, "pale", "walker spare", 12), m.sign("number", [-0.80, 3.05, -2.203], [0, 0, -1], 0.56), m.sign("hands", [-0.80, 2.50, -2.203], [0, 0, -1], 0.30)
    m.part = 1
    for s in (1, -1):
        m.sign("weight", [s * 0.302, 5.0, -0.34], [s, 0.1, 0], 0.32), m.sign("bar", [s * 0.196, 5.64, 0.75], [s, 0, 0], 0.13, unit([0, 1.56, -0.97]))
    m.part = 0


def markhor():
    """Pakistan: eight wheels, a cab with two wound horns like the goat it is named after, a radar that turns, and one large box with eight missiles that looks up."""
    m = Forge(1024, 24)
    m.told = True
    m.lighter = True
    rows = (3.45, 1.98, -1.75, -3.20)
    m.box([0, 0.94, -0.1], [1.4, 0.44, 8.8], "dark", bottom=True)
    low, high = 1.60, 2.90
    for _ in m.both("side"):
        for z in rows:
            wheel(m, 1.18, z, 0.61, 0.50)
        flank(m, 4.72, 1.20, 0.78, low, (1.36, 1.42, 1.42), [(3.45, 0.60, 0.72), (1.98, 0.60, 0.72)], "enamel")
        cab = [[1.24, low, 4.60], [1.26, low, 2.70], [1.02, high, 2.76], [0.98, high, 4.02]]
        window(m, cab, (0.18, 0.86), (0.20, 0.86), 0.045, 0.03, "sky_glass")
        d.lamp(m, 1.02, 1.16, 4.76, 0.46, 0.17)
        outside_mirror(m, 1.27, 2.10, 4.20)
        steps(m, 1.34, (0.44, 0.70), 2.70, 0.36)
        # A horn, wound twice, from the brow to the back and outwards.
        way = np.array([[0.34, 2.86, 3.92], [0.46, 3.38, 3.98], [0.74, 3.92, 3.74], [1.10, 4.34, 3.22], [1.52, 4.72, 2.62], [1.82, 5.22, 2.24]])
        g.horn(m, way, [0.27, 0.27, 0.235, 0.18, 0.115, 0.03], "team", 0, sides=12, flat=0.70, wound=2.4, keel=0.36)
        with m.only(0, 2):    # the root sits in a ring of brass
            m.lathe([0.34, 2.84, 3.90], [(0.36, 0), (0.36, 0.07), (0.30, 0.13)], ["gun", "brass"], 14)
        m.slab([(1.22, 4.74), (1.36, 4.74), (1.52, 4.46), (1.52, 1.20), (1.22, 1.20)], low - 0.05, low + 0.11, "team", bevel=0.035)
        # Long shoulders over the bed.
        m.slab([(0.98, 1.10), (1.46, 1.10), (1.46, -4.10), (1.20, -4.50), (0.98, -4.50)], 1.40, 1.60, "team", bevel=0.04)
        for z in (-0.20, -1.50, -2.80):
            m.gap([[1.0, 1.603, z], [1.44, 1.603, z]], UP, 0.035)
        with m.only(0, 2):
            m.box([1.16, 1.04, 0.10], [0.50, 0.60, 1.70], "enamel", bottom=True, bevel=0.035)
        # Legs that keep it still while it fires.
        for z in (-4.36,):
            with m.only(0, 2):
                m.box([1.34, 1.06, z], [0.34, 1.10, 0.36], "enamel", bottom=True, bevel=0.04)
                m.box([1.30, 0.36, z], [0.50, 0.12, 0.54], "gun", bottom=True, bevel=0.02)
        d.lamp(m, 0.70, 1.10, -4.52, 0.28, 0.11, "red", -1, False)
    m.face([[-1.36, 0.78, 4.72], [1.36, 0.78, 4.72], [1.42, low, 4.72], [-1.42, low, 4.72]], "enamel")
    m.slab([(1.42, 4.72), (1.42, 1.20), (-1.42, 1.20), (-1.42, 4.72)], low - 0.06, low, "enamel")
    prism(m, [(4.66, low, 1.26), (2.66, low, 1.28), (2.76, high, 1.02), (4.02, high, 0.98)], "enamel", 0.05)
    screen = [[-1.26, low, 4.66], [1.26, low, 4.66], [0.98, high, 4.02], [-0.98, high, 4.02]]
    window(m, screen, (0.06, 0.94), (0.10, 0.90), 0.05, 0.04, "sky_glass")
    m.slab(half((0.84, 3.90), (0.90, 2.84)), high - 0.02, high + 0.07, "enamel", bevel=0.03)
    with m.only(0, 2):
        m.box([0, 0.90, 4.80], [2.70, 0.26, 0.20], "gun", bottom=True, bevel=0.04)
        d.louvres(m, [[-0.62, 1.10, 4.735], [0.62, 1.10, 4.735], [0.62, 1.50, 4.735], [-0.62, 1.50, 4.735]], count=5, deep=0.05, material="gun")
    # The bed, and the engine room under the radar.
    m.box([0, 1.38, -1.65], [2.10, 0.16, 5.8], "gun", bottom=True)
    prism(m, [(2.60, low, 1.26), (0.20, low, 1.26), (0.30, 2.50, 1.02), (2.60, 2.50, 1.02)], "enamel", 0.05)
    for _ in m.both("grille"):
        for z0, z1 in ((2.56, 1.98), (1.02, 0.36)):
            m.slab([(0.99, z0), (0.99, z1), (0.04, z1), (0.04, z0)], 2.48, 2.57, "team", bevel=0.025)
        m.slab([(0.99, 1.94), (0.99, 1.06), (0.62, 1.06), (0.62, 1.94)], 2.48, 2.57, "team", bevel=0.025)
        with m.only(0, 2):
            d.louvres(m, [[1.26, 1.62, 2.40], [1.26, 1.62, 0.40], [1.04, 2.42, 0.44], [1.04, 2.42, 2.40]], (0.06, 0.94), (0.14, 0.86), 6, 0.05, "gun")
    with m.only(0, 2):
        m.lathe([0, 2.48, 1.50], [(0.56, 0), (0.50, 0.24), (0.30, 0.30), (0.26, 0.46)], ["enamel", "enamel", "gun"], 14, cap="gun")

    # The radar: a broad bent shield that leans back. In front it is dark, with lines of light, behind it wears the colour of the side.
    m.part = 3
    face = lambda a, v, k=0.0: [(1.30 + k) * np.sin(a) , 3.02 + 1.18 * v, 1.50 + 0.92 - (1.10 + k) * np.cos(a) - 0.34 * v]
    ways = np.linspace(-1.0, 1.0, 7)
    inside, outside = [[face(-a, v) for a in -ways] for v in (0.0, 1.0)], [[face(a, v, 0.13) for a in -ways] for v in (0.0, 1.0)]
    m.sheet(inside, "gun", coarse=([0, 1], range(7)))
    m.sheet(outside, "team", coarse=([0, 1], range(7)))
    m.sheet([[face(a, 1.0) for a in ways], [face(a, 1.0, 0.13) for a in ways]], "enamel", coarse=([0, 1], range(7)))
    for a in (ways[0], ways[-1]):
        with m.same("radar end"):
            beam(m, face(a, -0.03, 0.06), face(a, 1.03, 0.06), (0.20, 0.20), (0.20, 0.20), "enamel", bevel=0.02)
    with m.only(0, 2):
        for v in (0.30, 0.68):
            m.sheet([[np.array(face(a, v + u, -0.02)) for a in ways] for u in (-0.05, 0.05)], "blue_glow", coarse=([0, 1], range(7)))
    beam(m, [0, 2.96, 1.50], [0, 3.50, 1.06], (0.44, 0.34), (0.44, 0.34), "gun", bevel=0.03)
    with m.only(0, 2):
        m.tube([0, 3.02, 1.50], [0, 3.52, 2.14], 0.06, "gun", 6)
        m.box([0, 3.58, 2.16], [0.40, 0.24, 0.20], "enamel", bottom=True, bevel=0.03)

    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 1.44, -2.15], [(1.10, 0), (1.10, 0.14), (0.98, 0.18), (0.94, 0.36)], ["gun", "gun", "enamel"], 18, cap="gun")
    # The box. Its front leans far back, so the missiles look up at who looks down.
    foot, head = np.array([-0.77, 1.78]), np.array([-1.72, 3.48])
    prism(m, [(*foot, 1.24), (-3.05, 1.78, 1.10), (-3.55, 2.50, 1.24), (-3.10, 3.48, 1.24), (*head, 1.24)], "enamel", 0.06)
    for _ in m.both("roof"):
        m.slab([(1.16, -1.84), (1.16, -3.02), (0.05, -3.02), (0.05, -1.84)], 3.47, 3.56, "team", bevel=0.03)
        with m.only(0, 2):
            side = [[1.24, 1.95, -1.05], [1.24, 1.95, -3.10], [1.24, 3.30, -3.05], [1.24, 3.30, -1.80]]
            d.plate(m, side, (0.12, 0.88), (0.10, 0.90), 0.05, "team", 0.025, 0.28)
    with m.only(0, 2):
        d.louvres(m, [[0.95, 2.62, -3.52], [-0.95, 2.62, -3.52], [-0.95, 3.32, -3.20], [0.95, 3.32, -3.20]], count=6, deep=0.05, material="gun")
    middle = (foot + head) / 2
    m.place(0, middle[1], middle[0], 0, -np.arctan2(foot[0] - head[0], head[1] - foot[1]))
    m.box([0, 0, 0.02], [2.36, 1.80, 0.12], "gun", bevel=0.03)
    for x in (-0.87, -0.29, 0.29, 0.87):
        for y in (-0.43, 0.43):
            with m.same("tube"):
                with m.only(0, 2):
                    drum(m, x, y, [(0.06, 0.275), (0.20, 0.275), (0.21, 0.225)], "gun", 12)
                    m.disc([x, y, 0.15], [0, 0, 1], 0.27, "black", 12)
                with m.only(3):
                    m.face([[x + a * 0.18, y + b * 0.18, 0.12] for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], "yellow")
                with m.only(0, 2):
                    drum(m, x, y, [(0.14, 0.19), (0.22, 0.17), (0.38, 0.01)], "yellow", 8)
    m.place()
    # The laser on the roof: an eye of blue glass in a fork.
    with m.only(0, 2):
        m.lathe([0, 3.54, -2.42], [(0.42, 0), (0.38, 0.12)], "gun", 12, cap="gun")
    for x in (-0.36, 0.36):
        with m.only(0, 2), m.same("fork"):
            m.box([x, 3.88, -2.42], [0.14, 0.58, 0.44], "enamel", bottom=True, bevel=0.03, taper=(1, 0.6))
    drum(m, 0, 3.94, [(-2.80, 0.18), (-2.70, 0.28), (-2.06, 0.28), (-2.04, 0.22)], "enamel", 12, "crystal", "gun")
    m.part = 0
    markhor_gear(m)
    return m


def markhor_gear(m):
    """The pride of its drivers: flowers on the doors, chains with bells along the bumper, tassels at the mirrors, and a teapot that never gets cold."""
    for s in (1, -1):
        cab = [[1.24, 1.60, 4.60], [1.26, 1.60, 2.70], [1.02, 2.90, 2.76], [0.98, 2.90, 4.02]]
        cab = cab if s > 0 else [[-x, y, z] for x, y, z in (cab[1], cab[0], cab[3], cab[2])]
        way, a = unit(np.cross(np.subtract(cab[1], cab[0]), np.subtract(cab[3], cab[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        g.grab(m, d.on(cab, a(0.93), 0.25), d.on(cab, a(0.93), 0.72), 0.06, 0.016, way)
        m.sign("habit", [s * 1.425, 1.375, 2.72], [s, 0, 0], 0.30), m.sign("number", [s * 1.425, 1.36, 1.38], [s, 0, 0], 0.30)
        # A chain with bells under the bumper, and a fringe over the glass.
        for k, x in enumerate(np.linspace(0.12, 1.22, 7)):
            with m.only(0, 1), m.same("bell"):
                m.lathe([s * x, 0.60, 4.86], [(0.045, 0), (0.035, 0.05), (0.01, 0.08)], "brass", 6, cap="brass")
            with m.only(0, 1):
                m.tube([s * x, 0.67, 4.86], [s * x, 0.78, 4.86], 0.016, "gun", 4, ends=False)
        for k, x in enumerate(np.linspace(0.07, 0.94, 7)):
            with m.only(0, 1):
                m.solid([[[s * x - 0.06, 2.92, 4.06], [s * x + 0.06, 2.92, 4.06], [s * x, 2.79, 4.12]][::q] for q in (1, -1)], ("red", "yellow", "plain")[k % 3])
        # The guard, the locker with its lids, the shoulders.
        m.tread([s * 1.45, 1.70, 2.6], 0.5, 0.6), m.tread([s * 1.4, 1.60, -0.6], 0.6, 0.5), m.tread([s * 1.4, 1.60, -3.6], 0.6, 0.45), m.tread([s * 1.3, 0.4, -4.36], 0.4, 0.7)
        low = [[s * 1.414, 0.80, 0.90], [s * 1.414, 0.80, -0.70], [s * 1.414, 1.30, -0.70], [s * 1.414, 1.30, 0.90]]
        low = low if s > 0 else [low[1], low[0], low[3], low[2]]
        g.flap(m, low, (0.04, 0.47), (0.08, 0.92), "plain", 0.03, "b1"), g.flap(m, low, (0.53, 0.96), (0.08, 0.92), "plain", 0.03, "b1")
        m.sign("joke", d.on(low, 0.25, 0.42, 0.031), [s, 0, 0], 0.34), m.sign("number", d.on(low, 0.75, 0.42, 0.031), [s, 0, 0], 0.38)
        g.mudflap(m, s * 1.18, 0.36, 1.06, 1.24, 0.48), g.mudflap(m, s * 1.18, 0.36, 1.20, -3.92, 0.48)
        for z in (0.80, -0.90, -3.90):
            g.eye(m, [s * 1.34, 1.60, z], UP, (0, 0, 1), 0.065, 0.022)
        m.sign("bar", [s * 1.512, 1.26, -4.36], [s, 0, 0], 0.18), m.sign("hot", [s * 0.52, 2.573, 2.26], UP, 0.26, (0, 0, 1), on="team")
        if s > 0:
            g.shovel(m, [1.30, 1.60, 0.60], [1.30, 1.60, -0.60], UP), g.rope(m, [[1.36, 1.63, -1.2], [1.26, 1.63, -1.6], [1.38, 1.63, -2.1], [1.28, 1.63, -2.7]], 0.024)
        else:
            g.jerry(m, -1.24, 1.60, 0.50, 0, "plain"), g.jerry(m, -1.24, 1.60, 0.28, 0, "pale"), g.shovel(m, [-1.30, 1.60, -1.70], [-1.30, 1.60, -0.60], UP, "pick")
    m.sign("number", [0.0, 1.02, 4.905], [0, 0, 1], 0.24), m.sign("habit", [0.0, 2.972, 3.36], UP, 0.60, (0, 0, 1))
    g.bucket(m, 0.44, 1.46, -4.30, 0.14, 0.24)
    m.part = 1
    for s in (1, -1):
        side = [[s * 1.24, 1.95, -1.05], [s * 1.24, 1.95, -3.10], [s * 1.24, 3.30, -3.05], [s * 1.24, 3.30, -1.80]]
        side = side if s > 0 else [side[1], side[0], side[3], side[2]]
        a = (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("habit", d.on(side, a(0.58), 0.62, 0.052), [s, 0, 0], 0.80, on="team"), m.sign("number", d.on(side, a(0.36), 0.28, 0.052), [s, 0, 0], 0.56, on="team"), m.sign("tally", d.on(side, a(0.72), 0.24, 0.052), [s, 0, 0], 0.40, on="team")
        with m.only(0, 1):
            m.hose([[s * 1.25, 2.0, -3.20], [s * 1.42, 2.2, -3.24], [s * 1.42, 3.2, -3.04], [s * 1.25, 3.4, -3.0]], 0.020, "gun", 5)
        m.sign("soot", [s * 1.244, 2.2, -1.30], [s, 0, 0], 0.60)
        g.eye(m, [s * 1.10, 3.56, -2.90], UP, (0, 0, 1), 0.07, 0.024), g.eye(m, [s * 1.10, 3.56, -1.95], UP, (0, 0, 1), 0.07, 0.024)
    m.part = 0


def indus():
    """Pakistan: a tank in the hull of a boat between two long floats, joined by arms, with a high sharp bow and two screws."""
    m = Forge(1024, 114)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        tracks(m, 1.40, [2.40, 1.44, 0.48, -0.48, -1.44, -2.40], 0.36, 0.62, (3.18, 0.76), (-3.24, 0.70), 0.34)
        # The float: a slim boat of its own, with a white nose.
        def ring_(z, w, y0, y1, x=2.20):
            return [[x + w * 0.45, y0, z], [x + w, (y0 + y1) / 2, z], [x + w * 0.62, y1, z], [x - w * 0.62, y1, z], [x - w, (y0 + y1) / 2, z], [x - w * 0.45, y0, z]]
        m.loft([ring_(z, w, a, b) for z, w, a, b in ((-4.68, 0.06, 1.22, 1.40), (-4.60, 0.17, 1.10, 1.52), (-4.42, 0.28, 1.02, 1.62), (-3.90, 0.42, 0.86, 1.74), (2.50, 0.42, 0.86, 1.74))], "team", crease=15)
        m.loft([ring_(z, w, a, b) for z, w, a, b in ((2.50, 0.42, 0.86, 1.74), (3.40, 0.34, 1.00, 1.84), (4.30, 0.05, 1.62, 2.02))], "enamel", crease=15)
        for z in (-3.86, -2.65, -1.29, 0.05, 1.40, 2.48):
            with m.only(0, 2), m.same("band"):
                m.place(0, 0, z)
                m.loft([ring_(-0.055, 0.445, 0.835, 1.765), ring_(0.055, 0.445, 0.835, 1.765)], "gun", crease=15)
                m.place()
            m.bolts([[2.20 + q, 1.768, z] for q in (-0.2, 0, 0.2)], UP, 0.022)
        with m.only(0, 2):    # the runner on which it is pulled over a bank, and how high the water stands
            m.box([2.20, 0.82, -0.60], [0.16, 0.16, 6.4], "gun", bottom=True, bevel=0.03)
        with m.only(0, 1):
            m.tube([2.625, 1.27, -3.8], [2.625, 1.27, 2.42], 0.022, "bone", 5)
        # The prow curls up, with a ball of brass at its end.
        prow = [[2.20, 1.62, 3.55], [2.20, 1.92, 4.30], [2.20, 2.42, 4.86], [2.20, 2.98, 4.92], [2.20, 3.30, 4.58], [2.20, 3.20, 4.26]]
        g.horn(m, prow, [0.26, 0.21, 0.165, 0.135, 0.10, 0.075], "enamel", 0, sides=10)
        with m.only(0, 2):
            m.lathe([2.20, 3.06, 4.22], [(0.02, 0), (0.10, 0.04), (0.13, 0.12), (0.10, 0.20), (0.02, 0.24)], "brass", 10)
            for t in (0.30, 0.52, 0.74):
                g.horn(m, prow, [0.29, 0.24, 0.195, 0.165, 0.13, 0.1], "team", 0, sides=10, first=t - 0.03, last=t + 0.03)
        for z in (-2.60, -0.40, 1.80):
            with m.same("arm"):
                m.box([1.72, 1.72, z], [1.00, 0.20, 0.42], "gun", bottom=True, bevel=0.03)
        # A screw in its ring.
        m.place(0.72, 1.12, -4.40, 0, -np.pi / 2)
        with m.only(3):
            m.box([0, 0.1, 0], [0.8, 0.26, 0.8], "enamel")
        with m.only(0, 2):
            m.lathe([0, 0, 0], [(0.50, 0), (0.50, 0.26), (0.42, 0.27), (0.40, 0.04)], ["enamel", "enamel", "dark"], 14, cap="black")
        with m.only(0, 2):
            for t in np.linspace(0, 2 * np.pi, 5)[:-1] + 0.4:
                p, q = np.array([np.cos(t), 0, np.sin(t)]), np.array([np.cos(t + 0.8), 0, np.sin(t + 0.8)])
                m.face([q * 0.06 + [0, 0.10, 0], q * 0.38 + [0, 0.10, 0], p * 0.38 + [0, 0.18, 0], p * 0.06 + [0, 0.18, 0]], "brass")
        m.place()
        d.lamp(m, 0.62, 1.74, 3.92, 0.26, 0.13)
    # The hull: from above the shape of a boat, with a rim around the deck.
    def frame_(z, w, low, top):
        return [[w * 0.55, low, z], [w, (low + top) * 0.55, z], [w * 0.96, top, z], [-w * 0.96, top, z], [-w, (low + top) * 0.55, z], [-w * 0.55, low, z]]
    m.loft([frame_(*row) for row in ((-4.40, 1.18, 0.80, 1.96), (-2.4, 1.36, 0.62, 1.98), (1.6, 1.36, 0.62, 2.0), (3.3, 1.02, 0.84, 2.10), (4.6, 0.46, 1.30, 2.30), (5.50, 0.04, 1.96, 2.46))], "enamel", crease=12)
    # The board that breaks the waves lies on the bow like an arrow.
    for _ in m.both("board"):
        a, b, c, e = map(np.array, ([0.0, 2.24, 4.55], [1.02, 2.06, 3.20], [0.98, 2.44, 2.92], [0.0, 2.52, 4.25]))
        k = np.array([0, -0.03, -0.12])
        m.solid([[a, b, c, e], [b + k, a + k, e + k, c + k], [b, b + k, c + k, c], [e, c, c + k, e + k], [a + k, b + k, b, a]], "team", 0.025)
    big_fan(m, 0, 1.97, -3.36, 0.50)
    for _ in m.both("deck"):
        with m.only(0, 2):
            m.box([1.00, 2.06, -3.20], [0.40, 0.24, 1.30], "gun", bevel=0.03)
    # The pipe that lets it breathe under water.
    m.lathe([1.0, 2.10, -2.60], [(0.27, 0), (0.24, 0.24), (0.16, 0.28), (0.16, 1.92)], ["gun", "gun", "enamel"], 10)
    m.box([1.0, 4.30, -2.54], [0.42, 0.50, 0.56], "team", bottom=True, bevel=0.05)
    with m.only(0, 2):
        m.face([[0.86, 4.12, -2.255], [1.14, 4.12, -2.255], [1.14, 4.46, -2.255], [0.86, 4.46, -2.255]], "black")
    m.part = 1
    waist, roof = half((0.60, 1.28), (1.34, 0.20), (1.40, -1.00), (0.86, -2.05)), half((0.42, 0.56), (0.92, -0.06), (0.98, -0.98), (0.60, -1.80))
    with m.only(0, 2):
        m.slab([(x * 0.86, z * 0.86 - 0.05) for x, z in waist], 1.98, 2.14, "gun")
    m.slab([(x * 0.93, z * 0.93 - 0.03) for x, z in waist], 2.12, 2.32, "shadow", high=waist)
    m.slab(waist, 2.32, 2.86, "enamel", high=roof, bevel=0.05)
    m.slab(half((0.34, 0.42), (0.78, -0.12), (0.84, -0.96), (0.50, -1.64)), 2.84, 2.93, "team", bevel=0.03)
    d.hatch(m, 0.30, 2.93, -0.86, 0.27, scopes=0)
    for _ in m.both("smoke"):
        parts.smoke_launchers(m, 1.24, 2.46, -1.20, 1)
    m.box([0, 2.52, 1.02], [0.80, 0.52, 0.60], "gun", bottom=True, bevel=0.05)
    m.part = 2
    drum(m, 0, 2.52, [(1.10, 0.26), (2.10, 0.25), (2.16, 0.18)], "enamel", 12)
    gun(m, 2.52, 2.10, 5.64, 0.165, (2.80, 3.70))
    m.part = 0
    indus_gear(m)
    return m


def indus_gear(m):
    """Painted like the boats of the river: garlands along the floats, an eye at the bow, bells, ropes and a pole."""
    for s in (1, -1):
        # The floats: garlands, numbers, ropes, tyres as fenders, cleats.
        for k, z in enumerate((-3.35, -1.95, -0.62, 0.72, 2.05)):
            m.sign("habit" if k % 2 == 0 else "number", [s * 2.545, 1.46, z], unit([s, 0.36, 0]), 0.46, on="team")
        m.sign("joke" if s > 0 else "tally", [s * 2.46, 1.62, 3.0], unit([s, 0.3, 0.16]), 0.34)
        line = [[s * 2.50, 1.62 - 0.08 * (k % 2), z] for k, z in enumerate(np.linspace(-3.7, 2.4, 15))]
        g.rope(m, line, 0.018)
        for z in (-2.65, 1.40):
            with g.near(m):
                m.hose([np.array([s * 2.66, 1.20, z]) + np.array([0, np.cos(t), np.sin(t)]) * 0.20 for t in np.linspace(0, 2 * np.pi, 11)], 0.07, "tread", 6)
            with m.only(0, 0):
                m.hose([[s * 2.66, 1.40, z], [s * 2.46, 1.76, z]], 0.014, "rope", 4)
        for z in (-3.6, 0.0, 2.3):
            g.eye(m, [s * 2.20, 1.742, z], UP, (0, 0, 1), 0.06, 0.02)
        m.tread([s * 2.2, 1.74, 1.0], 0.6, 0.6), m.tread([s * 2.2, 1.74, -2.0], 0.6, 0.45), m.tread([s * 1.8, 1.82, 1.8], 0.4, 0.7), m.tread([s * 2.3, 1.0, 3.4], 0.6, 0.5)
        for z in (-2.60, -0.40, 1.80):
            m.bolts([[s * x, 1.822, z + q] for x in (1.36, 2.06) for q in (-0.14, 0.14)], UP, 0.026)
        # Between hull and float: a pole, nets, cans on the arms.
        if s > 0:
            with m.only(0, 1):
                m.tube([1.62, 1.86, -2.8], [1.62, 1.86, 2.3], 0.032, "wood", 6)
        else:
            g.net(m, -1.72, 1.82, -0.40, 0.80, 0.40, 0.26, np.pi / 2, "indus net", 15), g.jerry(m, -1.66, 1.82, 1.70, 0, "plain"), g.jerry(m, -1.66, 1.82, 1.92, 0, "pale")
        # The hull: a painted eye at the bow, the height of the water, chalk.
        n = unit([s, -0.1, 0.42])
        m.sign("hands" if s > 0 else "chalk", [s * 0.60, 1.82, 4.36], n, 0.30), m.sign("water", [s * 1.375, 1.36, 2.4], [s, 0.05, 0], 0.30)
        with g.near(m):
            m.disc(np.array([s * 0.44, 2.02, 4.62]) + n * 0.03, n, 0.15, "plain", 12), m.disc(np.array([s * 0.44, 2.02, 4.62]) + n * 0.036, n, 0.07, "black", 10)
        m.tread([s * 0.7, 2.05, 2.6], 0.6, 0.6)
        g.flap(m, [[s * 1.00 - 0.18, 2.182, -2.62], [s * 1.00 + 0.18, 2.182, -2.62], [s * 1.00 + 0.18, 2.182, -3.80], [s * 1.00 - 0.18, 2.182, -3.80]], material="gun", thick=0.02, hinges="b0") if s < 0 else None
    with m.only(0, 1):    # small bells on the board at the bow
        for t in np.linspace(-0.85, 0.85, 7):
            m.lathe([t, 2.06 + 0.10 * (1 - abs(t)), 3.42 + 1.12 * (1 - abs(t))], [(0.045, 0), (0.035, 0.05), (0.012, 0.075)], "brass", 6, cap="brass")
    g.coil(m, 0.0, 2.14, 3.55, 0.17, 3, 0.024, "indus coil"), g.eye(m, [0, 2.46, 5.10], UP, (0, 0, 1), 0.08, 0.026)
    m.sign("nostep", [0.0, 1.985, -2.62], UP, 0.26, (0, 0, 1)), m.sign("oil", [0.62, 1.98, -4.05], UP, 0.30, (0, 0, 1)), m.sign("number", [0.0, 1.50, -4.41], [0, 0, -1], 0.52)
    for y in (3.0, 3.5):
        with m.only(0, 1):
            m.lathe([1.0, y, -2.60], [(0.165, 0), (0.185, 0.02), (0.185, 0.07), (0.165, 0.09)], "rusty", 10)
    m.sign("bar", [1.215, 4.32, -2.54], [1, 0, 0], 0.20, on="team"), m.sign("bar", [0.785, 4.32, -2.54], [-1, 0, 0], 0.20, on="team")
    m.part = 1
    V = lambda p, y, s=1: np.array([p[0] * s, y, p[1]])
    for s in (1, -1):
        side = [V((1.34, 0.20), 2.32, s), V((1.40, -1.00), 2.32, s), V((0.98, -0.98), 2.86, s), V((0.92, -0.06), 2.86, s)]
        side = side if s > 0 else [side[1], side[0], side[3], side[2]]
        way, a = unit(np.cross(np.subtract(side[1], side[0]), np.subtract(side[3], side[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        d.plate(m, side, (0.05, 0.95), (0.06, 0.90), 0.05, "enamel", 0.02, 0.22)
        m.sign("number" if s > 0 else "habit", d.on(side, a(0.34), 0.48, 0.051), way, 0.50), m.sign("tally" if s > 0 else "number", d.on(side, a(0.74), 0.48, 0.051), way, 0.44)
        m.tread([s * 0.8, 2.92, -0.4], 0.5, 0.5)
        with g.near(m):
            m.box([s * 0.42, 2.98, 0.10], [0.22, 0.14, 0.18], "gun", bevel=0.02), m.face([[s * 0.42 + x, y, 0.192] for x, y in ((-0.08, 2.94), (0.08, 2.94), (0.08, 3.03), (-0.08, 3.03))], "lens")
    d.roll(m, [-0.70, 2.52, -2.02], [0.70, 2.52, -2.02], 0.13, "indus roll")
    g.flap(m, [[-0.62, 2.932, -0.50], [-0.10, 2.932, -0.50], [-0.10, 2.932, -1.20], [-0.62, 2.932, -1.20]], material="team", thick=0.04, hinges="a0")
    m.part = 0


def steppe_raider():
    """Ukraine: a fast pickup with wide wheels. Two thick missiles lie on a turntable in its bed, and a small drone sits on the roof."""
    m = Forge(1024, 22)
    m.told = True
    m.lighter = True
    front, back = 1.66, -1.62
    m.box([0, 0.66, -0.05], [1.30, 0.34, 5.0], "dark", bottom=True)
    for _ in m.both("side"):
        for z in (front, back):
            wheel(m, 0.93, z, 0.52, 0.42)
            with m.same("flare"):
                fender(m, 0.66, 1.16, z, 0.74, 1.16, 0.80, 0.42, "team", 0.07, 0.025)
        # The doors, between the wheels.
        standing(m, 0.60, 0.98, [(0.92, 0.56), (-0.90, 0.56), (-0.90, 1.22), (0.92, 1.22)], "enamel", 0.03)
        for z in (0.20, -0.52):
            m.gap([[0.983, 0.60, z], [0.983, 1.20, z]], [1, 0, 0], 0.025)
        with m.only(0, 2):
            m.box([1.02, 0.52, 0.02], [0.22, 0.12, 1.50], "gun", bottom=True, bevel=0.02)
        d.lamp(m, 0.66, 0.92, 2.56, 0.30, 0.15)
        outside_mirror(m, 0.96, 1.40, 0.78)
        # The sides of the bed.
        standing(m, 0.78, 0.92, [(-0.60, 0.72), (-2.60, 0.72), (-2.60, 1.30), (-0.60, 1.30)], "enamel", 0.025)
        d.lamp(m, 0.78, 0.98, -2.64, 0.14, 0.26, "red", -1, False)
        parts.aerial(m, 0.80, 1.24, 0.98, 1.5)
    # The bonnet: a wedge, one field, with a dark scoop on it.
    prism(m, [(2.60, 0.62, 0.86), (0.88, 0.62, 0.86), (0.88, 1.26, 0.84), (2.32, 1.14, 0.80), (2.60, 0.98, 0.78)], ["enamel", "enamel", "dark", "dark", "team", "team", "enamel"], 0.035)
    with m.only(0, 2):
        m.box([0, 1.26, 1.62], [0.60, 0.12, 0.76], "gun", bevel=0.03, taper=(0.85, 0.85), shift=(0, -0.05))
        d.louvres(m, [[-0.44, 0.78, 2.61], [0.44, 0.78, 2.61], [0.44, 0.96, 2.61], [-0.44, 0.96, 2.61]], count=4, deep=0.04, material="gun")
    m.box([0, 0.62, 2.70], [2.0, 0.24, 0.28], "gun", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.hose([[-0.50, 0.66, 2.78], [-0.44, 1.16, 2.76], [0.44, 1.16, 2.76], [0.50, 0.66, 2.78]], 0.05, "gun", 6)
    # The cabin.
    low, high = 1.21, 1.90
    prism(m, [(1.20, low, 0.92), (-0.60, low, 0.94), (-0.50, high, 0.72), (0.36, high, 0.70)], "enamel", 0.045)
    window(m, [[-0.92, low, 1.20], [0.92, low, 1.20], [0.70, high, 0.36], [-0.70, high, 0.36]], (0.06, 0.94), (0.10, 0.94), 0.04, 0.03, "sky_glass")
    for _ in m.both("cabin side"):
        window(m, [[0.92, low, 1.20], [0.94, low, -0.60], [0.72, high, -0.50], [0.70, high, 0.36]], (0.22, 0.90), (0.14, 0.86), 0.035, 0.025, "sky_glass")
    with m.only(0, 2):
        m.box([0, 1.95, 0.30], [1.24, 0.12, 0.14], "gun", bottom=True, bevel=0.02)
        for x in (-0.42, 0.42):
            with m.same("roof lamp"):
                m.box([x, 1.96, 0.37], [0.30, 0.10, 0.06], "amber", bottom=True)
    with m.only(0, 1):
        # The drone: four fans around a small body.
        m.box([0, 2.00, -0.10], [0.24, 0.12, 0.38], "enamel", bevel=0.03)
        for x in (-0.36, 0.36):
            for z in (-0.38, 0.12):
                with m.same("fan"):
                    m.lathe([x, 1.94, z], [(0.22, 0), (0.22, 0.09), (0.17, 0.09), (0.17, 0.04)], ["gun", "gun", "dark"], 10, cap="black")
    # The bed: dark, with a tailgate, boxes and a rolled cover.
    m.box([0, 0.72, -1.60], [1.60, 0.12, 2.0], "gun")
    m.box([0, 1.00, -2.62], [1.84, 0.58, 0.10], "enamel", bottom=True, bevel=0.025)
    with m.only(0, 2):
        m.box([0, 0.58, -2.70], [2.0, 0.20, 0.16], "gun", bottom=True, bevel=0.03)
        m.hose([[-0.80, 1.25, -0.68], [-0.70, 1.88, -0.68], [0.70, 1.88, -0.68], [0.80, 1.25, -0.68]], 0.06, "gun", 6)

    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 0.80, -1.65], [(0.52, 0), (0.50, 0.12), (0.26, 0.18), (0.24, 1.20)], ["gun", "gun", "enamel"], 12, cap="gun")
    m.box([0, 2.10, -1.65], [0.90, 0.24, 0.66], "gun", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.box([0, 2.52, -1.55], [0.22, 0.34, 0.60], "enamel", bevel=0.03)
        m.disc([0, 2.54, -1.245], [0, 0, 1], 0.09, "crystal", 8)
    for x in (-0.444, 0.444):
        with m.same("missile"):
            m.place(x, 2.378, 0, 0, 0)
            ring_ = lambda z, k: [[k * a, k * b, z] for a, b in ((1, -0.42), (1, 0.42), (0.42, 1), (-0.42, 1), (-1, 0.42), (-1, -0.42), (-0.42, -1), (0.42, -1))]
            whole = lambda rows: (range(rows), range(8))
            m.loft([ring_(-2.78, 0.20), ring_(-2.60, 0.25), ring_(-2.52, 0.33)], "gun", crease=15, coarse=((0, 2), range(8)))
            m.loft([ring_(-2.52, 0.33), ring_(-1.18, 0.33)], "enamel", crease=15, coarse=whole(2))
            m.loft([ring_(-1.18, 0.34), ring_(-1.02, 0.34)], "gun", crease=15, coarse=whole(2))
            m.loft([ring_(-1.02, 0.33), ring_(-0.70, 0.25), ring_(-0.50, 0.12)], "yellow", crease=15, coarse=whole(3))
            with m.only(0, 2):
                drum(m, 0, 0, [(-0.52, 0.12), (-0.44, 0.10), (-0.41, 0.05)], "amber", 8, "amber")
            # Fins: broad ones behind, small ones before them.
            for t in np.pi * np.array([0.25, 0.75, 1.25, 1.75]):
                for z0, z1, long, last in ((-1.95, -2.70, 0.66, 3), (-1.22, -1.55, 0.50, 2)):
                    with m.only(0, last), m.same(f"fin {long}"):
                        before = m.at, m.way
                        c, s = np.cos(t), np.sin(t)
                        m.way = m.way @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.0]])
                        m.solid([[[x, 0.045 * k, z] for x, z in ((0.26, z0), (long, z0 - 0.30), (long, z1), (0.26, z1))][::k] for k in (1, -1)]
                                + [[[0.26, -0.045, z0], [long, -0.045, z0 - 0.30], [long, 0.045, z0 - 0.30], [0.26, 0.045, z0]], [[long, -0.045, z0 - 0.30], [long, -0.045, z1], [long, 0.045, z1], [long, 0.045, z0 - 0.30]], [[long, -0.045, z1], [0.26, -0.045, z1], [0.26, 0.045, z1], [long, 0.045, z1]]], "team", 0.015)
                        m.at, m.way = before
            m.place()
    m.part = 0
    raider_gear(m)
    return m


def raider_gear(m):
    """Four friends, a car from the village and two rockets: melons in a crate, a football, tape on the door, a tyre too many."""
    for s in (1, -1):
        m.sign("number", [s * 0.984, 0.88, 0.56], [s, 0, 0], 0.44), m.sign("habit" if s < 0 else "joke", [s * 0.984, 0.88, -0.16], [s, 0, 0], 0.46), m.sign("patch", [s * 0.984, 0.92, -0.71], [s, 0, 0], 0.26, turned=0.12)
        m.sign("tally" if s > 0 else "chalk", [s * 0.924, 1.03, -1.62], [s, 0, 0], 0.34)
        for z in (0.10, -0.60):
            g.grab(m, [s * 0.985, 1.10, z], [s * 0.985, 1.10, z - 0.12], 0.04, 0.011, [s, 0, 0])
        for z in (0.80, -2.50, -0.72):
            m.row([s * (0.984 if z > 0 or z > -0.8 else 0.924), 0.64, z], [s * (0.984 if z > 0 or z > -0.8 else 0.924), 1.14, z], [s, 0, 0], 0.12, 0.014)
        g.mudflap(m, s * 0.93, 0.28, 0.78, -2.42, 0.40), g.mudflap(m, s * 0.93, 0.28, 0.72, 0.90, 0.36)
        m.tread([s * 0.98, 0.62, 0.1], 0.6, 0.55), m.tread([s * 0.9, 1.26, 1.7], 0.5, 0.45), m.tread([s * 0.85, 1.30, -1.6], 0.7, 0.45)
        m.sign("bare", [s * 0.91, 1.166, 1.62], UP, 0.30, (0, 0, 1), on="team")
        g.eye(m, [s * 0.62, 0.62, 2.84], [0, 0, 1], (1, 0, 0), 0.06, 0.020)
        for z in (-0.86, -1.60, -2.34):    # stakes along the bed with a rope
            with m.only(0, 1):
                m.box([s * 0.85, 1.36, z], [0.05, 0.16, 0.05], "gun")
        g.rope(m, [[s * 0.88, 1.42, -0.84], [s * 0.88, 1.36, -1.2], [s * 0.88, 1.42, -1.6], [s * 0.88, 1.36, -2.0], [s * 0.88, 1.42, -2.36]], 0.012)
    # The bonnet: clips of leather, a net half over it; on the roof a spade; at the bars in front a winch and a number.
    for x in (-0.55, 0.55):
        with m.only(0, 1):
            m.box([x, 1.150, 2.30], [0.05, 0.03, 0.18], "strap")
    g.net(m, -0.50, 1.195, 1.30, 0.62, 0.42, 0.12, np.pi / 2, "raider net", 13), g.coil(m, 0.56, 1.225, 1.40, 0.13, 3, 0.017, "raider coil")
    with g.near(m):
        m.tube([-0.20, 0.80, 2.80], [0.20, 0.80, 2.80], 0.07, "rope", 10), m.box([0.24, 0.80, 2.80], [0.06, 0.18, 0.16], "gun"), m.box([-0.24, 0.80, 2.80], [0.06, 0.18, 0.16], "gun")
    m.sign("number", [0.0, 0.63, 2.843], [0, 0, 1], 0.22)
    g.shovel(m, [0.62, 1.905, -0.44], [0.62, 1.905, 0.22], UP)
    # In the bed: melons, a football, cans, a tyre on the tailgate.
    d.crate(m, 0.46, 0.78, -2.32, (0.50, 0.26, 0.36), "wood", "melons")
    with g.near(m):
        for k, (x, z) in enumerate(((0.34, -2.36), (0.56, -2.28), (0.46, -2.42))):
            m.lathe([x, 1.02, z], [(0.03, 0), (0.09, 0.03), (0.105, 0.09), (0.08, 0.16), (0.02, 0.19)], "green", 8, cap="green")
        m.lathe([-0.56, 0.78, -0.92], [(0.03, 0), (0.09, 0.03), (0.105, 0.10), (0.08, 0.17), (0.02, 0.20)], "plain", 8, cap="black")
    g.jerry(m, -0.62, 0.78, -2.10, np.pi / 2, "pale"), g.jerry(m, -0.62, 0.78, -2.32, np.pi / 2, "plain")
    g.spare_wheel(m, [-0.42, 1.02, -2.675], [0, 0, -1], 0.36, 0.18, "pale", "raider spare", 12), m.sign("number", [0.42, 1.06, -2.675], [0, 0, -1], 0.46), m.sign("bar", [0.42, 0.80, -2.675], [0, 0, -1], 0.13)
    m.part = 1
    for x in (-0.444, 0.444):    # greetings on the rockets
        s = np.sign(x)
        m.sign("chalk", [x + s * 0.333, 2.378, -1.62], [s, 0, 0], 0.24), m.sign("joke", [x + s * 0.333, 2.378, -2.05], [s, 0, 0], 0.24), m.sign("arrows", [x, 2.712, -1.50], UP, 0.16, (s, 0, 0))
    with m.only(0, 1):    # a seat and a wheel for whoever aims
        m.box([0.0, 1.30, -2.18], [0.36, 0.06, 0.32], "strap", bottom=True), m.tube([0.0, 0.95, -2.10], [0.0, 1.30, -2.18], 0.03, "gun", 6)
        m.hose([[0.0 + 0.12 * np.cos(t), 1.78 + 0.12 * np.sin(t), -1.99] for t in np.linspace(0, 2 * np.pi, 9)], 0.013, "gun", 4), m.tube([0.0, 1.78, -1.99], [0.0, 1.78, -1.60], 0.022, "gun", 5), m.tube([-0.12, 1.78, -1.99], [0.12, 1.78, -1.99], 0.012, "gun", 4)
    m.part = 0


def spoked(m, x, z, radius, wide=0.26, spokes=8):
    """A large wheel with a thick rim and flat spokes. For the side with x > 0, inside of m.both()."""
    c, h = (radius, z), wide / 2
    with m.same("spoked wheel"):
        m.sheet(d.round_z(x, c, [(-h, radius * 0.80), (-h, radius), (h, radius)], 20), "gun", True, 34, coarse=((0, 2), range(0, 20, 2)))
        with m.only(3):
            m.face(d.round_z(x, c, [(h, radius)], 10)[0], "team")
        with m.only(0, 2):
            m.sheet(d.round_z(x, c, [(-h * 1.01, radius * 0.80), (-h * 1.01, radius * 0.99)], 20), "team", True, 34)
            m.sheet(d.round_z(x, c, [(h, radius), (h * 1.1, radius * 0.97), (h * 1.1, radius * 0.80), (-h, radius * 0.80)], 20), "team", True, 34, coarse=((0, 2, 3), range(0, 20, 2)))
        with m.only(0, 2):
            for t in np.linspace(0, 2 * np.pi, spokes, endpoint=False):
                way = np.array([0, np.cos(t), np.sin(t)])
                m.tube(np.array([x, radius, z]) + way * radius * 0.1, np.array([x, radius, z]) + way * radius * 0.84, 0.075, "enamel", 4, False, ends=False)
        m.tube([x - h, radius, z], [x + h * 1.5, radius, z], radius * 0.22, "brass", 10)


def wagon_fort():
    """Ukraine: a covered wagon of armour on four high wheels. Its round cover is made of broad plates like the back of an armadillo, open at both ends like the hood of a wagon."""
    m = Forge(1024, 115)
    m.told = True
    m.lighter = True
    m.box([0, 1.10, 0], [1.5, 0.44, 7.3], "dark", bottom=True)
    for _ in m.both("side"):
        for z in (2.42, -2.42):
            spoked(m, 1.74, z, 0.98)
        # High walls that lean out, with light behind the loopholes.
        wall = [[1.42, 1.98, 3.90], [1.42, 1.98, -3.90], [1.66, 2.74, -4.06], [1.66, 2.74, 4.06]]
        with m.only(0, 2):
            for a in (0.14, 0.38, 0.62, 0.86):
                with m.same("loophole"):
                    d.plate(m, wall, (a - 0.075, a + 0.075), (0.26, 0.78), 0.05, "gun", 0.015)
                    m.face([d.on(wall, a + p * 0.055, 0.52 + q * 0.13, 0.056) for p, q in ((-0.86, -0.55), (0.86, -0.55), (0.86, 0.55), (-0.86, 0.55))], "amber")
        for z in (3.96, -3.96):    # what joins it to the next one
            m.box([1.36, 1.86, z], [0.34, 1.10, 0.24], "gun", bottom=True, bevel=0.03)
        with m.only(0):    # springs over the axles
            for z in (2.42, -2.42):
                m.hose([[1.24, 1.20, z - 0.7], [1.24, 1.08, z - 0.35], [1.24, 1.03, z], [1.24, 1.08, z + 0.35], [1.24, 1.20, z + 0.7]], 0.05, "gun", 6)
        d.lamp(m, 0.66, 1.62, 3.86, 0.32, 0.15)
        d.lamp(m, 0.66, 1.62, -3.86, 0.28, 0.12, "red", -1, False)
    for z in (2.42, -2.42):
        with m.only(0, 2):
            m.tube([-1.6, 0.98, z], [1.6, 0.98, z], 0.13, "gun", 8, ends=False)
    prism(m, [(3.72, 1.20, 1.18), (-3.72, 1.20, 1.18), (-3.84, 1.98, 1.30), (3.84, 1.98, 1.30)], "shadow", 0.04)
    prism(m, [(3.90, 1.96, 1.42), (-3.90, 1.96, 1.42), (-4.06, 2.74, 1.66), (4.06, 2.74, 1.66)], "enamel", 0.05)
    # The cover: seven sides, five plates with dark steps between them. The hoods at both ends are wider, and lean out at the top like those of a wagon.
    turns = np.linspace(0, np.pi, 8)
    hoop = lambda z, w, h, lean=0.0: [[w * np.cos(t), 2.72 + h * np.sin(t) ** 0.85, z + lean * np.sin(t)] for t in turns]
    keep = (range(2), range(8))
    m.sheet([hoop(-3.4, 1.34, 1.06), hoop(3.4, 1.34, 1.06)], "dark", crease=12, coarse=keep)
    for z0, w0, lean0, z1, w1, lean1, paint in ((0.86, 1.41, 0, -0.86, 1.41, 0, "enamel"), (2.72, 1.52, 0, 0.96, 1.46, 0, "team"), (-0.96, 1.46, 0, -2.72, 1.52, 0, "team"), (3.62, 1.68, 0.46, 2.82, 1.58, 0, "enamel"), (-2.82, 1.58, 0, -3.62, 1.68, -0.46, "enamel")):
        front, back = hoop(z0, w0, w0 * 0.80, lean0), hoop(z1, w1, w1 * 0.80, lean1)
        front_in, back_in = hoop(z0, w0 - 0.13, (w0 - 0.13) * 0.79, lean0), hoop(z1, w1 - 0.13, (w1 - 0.13) * 0.79, lean1)
        m.sheet([back, front], paint, crease=12, coarse=keep)
        with m.only(0, 2):
            m.sheet([front, front_in], "enamel", crease=12, coarse=keep)
            m.sheet([back_in, back], "enamel", crease=12, coarse=keep)
        if lean0 or lean1:
            m.sheet([front_in, back_in], "dark", crease=12, coarse=keep)
        with m.only(0):
            for line in (front, back):
                m.hose(np.array(line) * [0.995, 1, 1], 0.035, paint, 6)
        with m.baked():
            for line, other in ((front, back), (back, front)):
                line = np.array(line) * 0.88 + np.array(other) * 0.12
                for p, q in zip(line, line[1:]):
                    m.row(p + (q - p) * 0.2, q - (q - p) * 0.2, np.cross(q - p, [0, 0, 1.0]), 0.26, 0.026)
    for z, way in ((3.42, 1), (-3.42, -1)):    # inside of the hoods it is dark, with a lit slit
        ring_ = hoop(z, 1.50, 1.18, way * 0.36)
        m.face(ring_ if way > 0 else ring_[::-1], "dark")
        with m.only(0, 2):
            m.box([0, 3.10, z + way * 0.22], [1.30, 0.11, 0.10], "amber", bottom=True)
    m.part = 1
    waist = [(0.83 * np.sin(t), 0.40 + 0.83 * np.cos(t)) for t in np.linspace(0, 2 * np.pi, 8, endpoint=False) + np.pi / 8]
    with m.only(0, 2):
        m.slab([(x * 0.9, 0.4 + (z - 0.4) * 0.9) for x, z in waist], 3.80, 4.00, "gun")
    m.slab(waist, 3.98, 4.26, "enamel", bevel=0.03)
    m.slab(waist, 4.26, 4.60, "enamel", high=[(x * 0.66, 0.34 + (z - 0.4) * 0.66) for x, z in waist], bevel=0.04)
    m.slab([(x * 0.56, 0.34 + (z - 0.4) * 0.56) for x, z in waist], 4.58, 4.66, "team", bevel=0.02)
    m.box([0, 4.25, 1.12], [0.86, 0.36, 0.50], "gun", bottom=True, bevel=0.04)
    m.part = 2
    for x in (-0.24, 0.24):
        with m.same("gun"):
            gun(m, 4.25, 1.0, 3.13, 0.10, (1.90,), x, 10)
    m.part = 0
    wagon_gear(m, hoop)
    return m


def wagon_gear(m, hoop):
    """People live in it for weeks: planks where the armour ran out, a stove with its pipe, a ladder, a bench, pots, a net and a trunk for the mud."""
    for s in (1, -1):
        out = lambda p: [[s * x, y, z] for x, y, z in (p if s > 0 else (p[1], p[0], p[3], p[2]))]
        way = lambda q: unit(np.cross(np.subtract(q[1], q[0]), np.subtract(q[3], q[0])))
        wall = out([[1.42, 1.98, 3.90], [1.42, 1.98, -3.90], [1.66, 2.74, -4.06], [1.66, 2.74, 4.06]])
        low = out([[1.18, 1.20, 1.36], [1.18, 1.20, -1.36], [1.30, 1.98, -1.36], [1.30, 1.98, 1.36]])
        face, under = way(wall), way(low)
        # Planks on the low wall, each with its nails, one of them newer than the others.
        for k in range(5):
            with m.only(0, 1):
                d.plate(m, low, (0.02 + 0.015 * (k % 2), 0.98 - 0.02 * (k % 3)), (0.02 + 0.195 * k, 0.195 * (k + 1)), 0.05, "wood", 0.008)
            m.row(d.on(low, 0.06, 0.02 + 0.195 * k + 0.09, 0.052), d.on(low, 0.94, 0.02 + 0.195 * k + 0.09, 0.052), under, 0.60, 0.018, "gun")
        for a in (0.10, 0.90):
            with m.only(0, 1):
                d.plate(m, low, (a - 0.03, a + 0.03), (0.0, 0.99), 0.075, "rusty", 0.008)
        # The high wall: a lip above, ribs, and a plate from another machine.
        with m.only(0, 1):
            d.plate(m, wall, (0.0, 1.0), (0.90, 0.985), 0.045, "pale", 0.012)
        m.row(d.on(wall, 0.02, 0.05), d.on(wall, 0.98, 0.05), face, 0.24, 0.022)
        m.row(d.on(wall, 0.02, 0.94, 0.045), d.on(wall, 0.98, 0.94, 0.045), face, 0.24, 0.022)
        for a in (0.26, 0.50, 0.74):
            m.gap([d.on(wall, a - 0.035, 0.08), d.on(wall, a - 0.035, 0.90)], face, 0.03), m.gap([d.on(wall, a + 0.035, 0.08), d.on(wall, a + 0.035, 0.90)], face, 0.03)
        for a in (0.035, 0.965):
            g.eye(m, d.on(wall, a, 0.80), face, (0, 0, 1), 0.075, 0.024)
        with m.only(0, 1):    # a lid of steel over each loophole, held up by a rod
            for a in (0.14, 0.38, 0.62, 0.86):
                p, q = d.on(wall, a - 0.075, 0.80, 0.04), d.on(wall, a + 0.075, 0.80, 0.04)
                tip = face * 0.22 + [0, -0.02, 0]
                m.solid([[p + tip, q + tip, q + [0, 0.02, 0], p + [0, 0.02, 0]], [p + tip - [0, 0.03, 0], p - [0, 0.01, 0], q - [0, 0.01, 0], q + tip - [0, 0.03, 0]], [p + tip - [0, 0.03, 0], q + tip - [0, 0.03, 0], q + tip, p + tip]], "plain")
        for a in (0.14, 0.38, 0.62, 0.86):
            g.hinge(m, d.on(wall, a, 0.83, 0.045), [0, 0, 1], face, 0.34, 0.020)
        # A step along the foot of it, with what hangs there.
        if s > 0:
            g.ladder(m, [1.36, 1.24, 0], [1.72, 2.80, 0], unit([1, -0.22, 0]), 0.44, 6, 0.10)
            g.shovel(m, d.on(low, 0.14, 0.62, 0.06), d.on(low, 0.42, 0.62, 0.06), under), g.shovel(m, d.on(low, 0.14, 0.36, 0.06), d.on(low, 0.42, 0.36, 0.06), under, "pick"), g.shovel(m, d.on(low, 0.88, 0.70, 0.06), d.on(low, 0.62, 0.70, 0.06), under, "axe")
            g.bucket(m, 1.42, 1.02, -0.62, 0.16, 0.28), g.bucket(m, 1.44, 1.10, -1.02, 0.11, 0.18, "gilt")
            for z in (-0.62, -1.02):
                with m.only(0, 0):
                    m.hose([[1.24, 1.52, z], [1.46, 1.54, z], [1.45, 1.30, z]], 0.012, "gun", 4)
            m.sign("number", d.on(wall, 0.26, 0.48), face, 0.60), m.sign("tally", d.on(wall, 0.74, 0.46), face, 0.52), m.sign("chalk", d.on(low, 0.76, 0.28, 0.056), under, 0.40)
        else:
            g.beam(m, [-1.66, 1.86, 1.30], [-1.66, 1.86, -1.30], 0.13, 2, "trunk")
            for z in (0.9, -0.9):
                with m.only(0, 0):
                    m.hose([[-1.28, 1.60, z], [-1.72, 1.66, z], [-1.84, 1.80, z], [-1.80, 1.94, z]], 0.024, "gun", 5)
            m.box([-1.44, 1.13, 0.0], [0.46, 0.05, 2.3], "gun", bottom=True, bevel=0.01)
            for z in (0.86, 0.60, 0.34):
                g.jerry(m, -1.44, 1.15, z, np.pi / 2, "plain" if z != 0.60 else "pale")
            d.crate(m, -1.44, 1.155, -0.36, (0.38, 0.36, 0.72), "wood", "wagon box"), g.net(m, -1.44, 1.15, -0.96, 0.55, 0.36, 0.26, np.pi / 2, "wagon net", 7)
            m.sign("number", d.on(wall, 0.74, 0.48), face, 0.60), m.sign("habit", d.on(wall, 0.50, 0.47), face, 0.62), m.sign("joke", d.on(wall, 0.26, 0.47), face, 0.52)
        m.sign("drips", d.on(wall, 0.50 if s > 0 else 0.97, 0.18), face, 0.30), m.sign("patch", d.on(wall, 0.50, 0.44) if s > 0 else d.on(wall, 0.045, 0.40), face, 0.42, turned=0.05 * s)
        m.tread(d.on(wall, 0.5, 0.9), 0.5, 0.6 if s > 0 else 0.2)
        # The roof plates: handles, eyes, and straps that hold them down.
        for z in (1.84, -1.84):
            for t in (0.22, 0.78):
                p = np.array([1.49 * np.cos(np.pi * t), 2.72 + 1.19 * np.sin(np.pi * t) ** 0.85, z])
                if p[0] * s > 0:
                    g.eye(m, p * [0.985, 0.985, 1], unit([p[0], p[1] - 2.72, 0]), (0, 0, 1), 0.075, 0.024)
        for z in (3.52, -3.52):    # a lantern hangs from each corner of the hoods
            k = np.sign(z)
            with m.only(0, 1), m.same("wagon lantern"):
                m.lathe([s * 1.10, 3.02, z + k * 0.62], [(0.07, 0), (0.07, 0.03), (0.055, 0.05), (0.055, 0.16), (0.075, 0.18), (0.02, 0.23)], ["gun", "gun", "amber", "gun", "gun"], 8, cap="gun")
            with m.only(0, 0):
                m.hose([[s * 1.10, 3.24, z + k * 0.62], [s * 1.12, 3.40, z + k * 0.55], [s * 1.20, 3.46, z + k * 0.24]], 0.010, "gun", 4)
    # Two lids in the roof, the pipe of the stove, a roll of canvas, a spare wheel, and a net over the back hood.
    for z in (1.84, -1.84):
        lid = [[-0.29, 3.880, z + 0.46], [0.29, 3.880, z + 0.46], [0.29, 3.880, z - 0.46], [-0.29, 3.880, z - 0.46]]
        g.flap(m, lid, material="team", thick=0.055, hinges="a0")
        m.sign("nostep" if z > 0 else "step", [0.02, 3.938, z - 0.24], UP, 0.22, (0, 0, 1), on="team")
    with m.only(0, 1):
        m.lathe([0.98, 3.42, -1.30], [(0.13, 0), (0.09, 0.05), (0.075, 0.08), (0.075, 0.74), (0.12, 0.76), (0.16, 0.80), (0.02, 0.90)], "rusty", 10)
    m.sign("soot", [0.86, 3.70, -1.30], unit([0.7, 0.72, 0]), 0.42, (0, 1, 0))
    rows = []
    for k, z in enumerate(np.linspace(-2.72, -3.55, 5)):
        line = np.array(hoop(z, 1.60 + 0.12 * max(0, k - 1) / 3 + 0.08 + 0.03 * np.sin(k * 2.1), (1.60 + 0.12 * max(0, k - 1) / 3) * 0.80 + 0.08 + 0.03 * np.cos(k * 1.7), -0.14 * max(0, k - 2)))
        t = np.linspace(0.6, 4.6 + 0.5 * np.sin(k * 1.3), 9)
        rows.append([[np.interp(v, range(8), line[:, c]) for c in range(3)] for v in t])
    with m.only(0, 1):
        m.sheet(np.array(rows)[::-1], "net", crease=60)
    d.roll(m, [-1.16, 3.52, 1.10], [-1.16, 3.52, 2.60], 0.13, "wagon roll")
    g.rope(m, [[1.08, 3.52, 1.2], [1.16, 3.44, 1.5], [1.06, 3.58, 1.9], [1.18, 3.42, 2.3], [1.06, 3.56, 2.6]], 0.026)
    for z, k in ((3.96, 1), (-3.96, -1)):    # at both ends: a bench, a chain between the couplings, a wheel or a box
        g.rope(m, [[1.36 * k, 1.74, z + k * 0.13], [0.8 * k, 1.42, z + k * 0.16], [0, 1.32, z + k * 0.16], [-0.8 * k, 1.42, z + k * 0.16], [-1.36 * k, 1.74, z + k * 0.13]], 0.026)
        end = [[-1.30 * k, 2.02, z + k * 0.0], [1.30 * k, 2.02, z + k * 0.0], [1.52 * k, 2.66, z + k * 0.09], [-1.52 * k, 2.66, z + k * 0.09]]
        n = unit([0, -0.12, k])
        for a, b in ((0.06, 0.36), (0.64, 0.94)):
            g.flap(m, end, (a, b), (0.10, 0.90), "plain", 0.045, "a0" if a < 0.5 else "a1", 0.22)
        m.sign("bar", d.on(end, 0.5, 0.86), n, 0.26)
        if k > 0:
            m.sign("number", d.on(end, 0.5, 0.42), n, 0.60), m.sign("weight", d.on(end, 0.22, 0.45, 0.046), n, 0.32), m.sign("lift", d.on(end, 0.80, 0.42, 0.046), n, 0.28)
        else:
            g.spare_wheel(m, d.on(end, 0.5, 0.40), n, 0.46, 0.22, "pale", "wagon spare", 14)
            m.sign("hands", d.on(end, 0.22, 0.45, 0.046), n, 0.36), m.sign("fuel", d.on(end, 0.84, 0.45, 0.046), n, 0.26)
    m.part = 1
    with m.only(0, 1):
        m.lathe([0.16, 4.655, 0.20], [(0.23, 0), (0.23, 0.05), (0.19, 0.08)], "plain", 14, cap="plain")
    g.hinge(m, [0.16, 4.69, -0.02], [1, 0, 0], UP, 0.16, 0.024), g.grab(m, [0.08, 4.735, 0.30], [0.24, 4.735, 0.30], 0.05, 0.012)
    with g.near(m):
        m.box([-0.22, 4.74, 0.56], [0.24, 0.16, 0.18], "gun", bevel=0.02)
        m.face([[-0.32, 4.69, 0.652], [-0.12, 4.69, 0.652], [-0.12, 4.79, 0.652], [-0.32, 4.79, 0.652]], "lens")
    for t in np.linspace(0, 2 * np.pi, 8, endpoint=False):
        side = np.array([np.sin(t), 0, np.cos(t)])
        m.row(side * 0.772 + np.array([0, 4.05, 0.40]) + np.cross(UP, side) * 0.24, side * 0.772 + np.array([0, 4.05, 0.40]) - np.cross(UP, side) * 0.24, side, 0.16, 0.022)
    m.sign("number", [0.775, 4.12, 0.40], [1, 0, 0], 0.30), m.sign("number", [-0.775, 4.12, 0.40], [-1, 0, 0], 0.30)
    parts.aerial(m, -0.30, 4.64, 0.02, 1.5)
    m.part = 0
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    longhorn=longhorn, gun_truck=gun_truck, cuirassier=cuirassier, workshop_walker=workshop_walker, markhor=markhor, indus=indus, steppe_raider=steppe_raider, wagon_fort=wagon_fort).items()}
