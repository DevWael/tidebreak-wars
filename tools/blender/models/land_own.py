"""What each of the other coasts is known for: reindeer, horses with long manes, camels, sheep; platforms for fishing with a net, boats with an outrigger, racks
for oysters, a smokehouse. See docs/rich-land.md."""
import numpy as np

import land as l
from land import FRONT, Land
from models import land_afar  # noqa: F401  its paints
from models.land_nile import beast


def reindeer(m):
    for x, z, a, s in ((-1.6, 0.2, 0.4, 0.92), (1.3, -1.1, 1.3, 0.84), (1.2, 2.0, -0.5, 0.88)):
        with m.moved(x, z, a):
            beast(m, 0, 0, s, "deer")
            for side in (-1, 1):
                p = [np.array(q) * s for q in ([side * 0.08, 1.74, 1.02], [side * 0.36, 2.15, 0.70], [side * 0.40, 2.62, 0.98])]
                m.hose([list(q) for q in p], 0.035, "silver", 4), m.tube(p[1], p[1] + [0, 0.35, 0.28], 0.03, "silver", 3)


def horses(m):
    for x, z, a, c in ((-1.4, 0, 0.3, "bay_coat"), (1.5, 0.8, -0.9, "dun_coat")):
        with m.moved(x, z, a):
            beast(m, 0, 0, 1.0, c, ears=0.16)
            m.box([0, 1.58, 0.80], [0.12, 0.42, 0.7], "soot", taper=(1, 0.6)), m.tube([0, 1.2, -0.85], [0, 0.45, -1.1], 0.09, "soot", 4)


def camels(m):
    with m.moved(-1.6, 0, 0.2):
        beast(m, 0, 0, 1.35, "camel_coat"), m.lathe([0, 1.72, -0.1], [(0.42, 0), (0.30, 0.38), (0.05, 0.58)], "camel_coat", 8)
        m.box([0, 1.75, -0.05], [1.05, 0.12, 0.9], "carpet")
    with m.moved(1.7, 0.9, -1.2, y=-0.95):
        beast(m, 0, 0, 1.3, "camel_coat"), m.lathe([0, 1.66, -0.1], [(0.42, 0), (0.30, 0.38), (0.05, 0.58)], "camel_coat", 8)


def flock(m):
    for x, z, a in ((-1.5, -0.8, 0.3), (0.2, 0.6, 1.1), (1.7, -0.4, -0.6), (-0.7, 2.0, 2.4), (1.5, 1.9, 0.0)):
        with m.moved(x, z, a):
            m.lathe([0, 0.32, 0], [(0.12, 0), (0.33, 0.12), (0.36, 0.34), (0.22, 0.52), (0.02, 0.58)], "wool", 8), m.box([0, 0.70, 0.42], [0.18, 0.22, 0.34], "soot")
            for u in (-0.17, 0.17):
                for v in (-0.15, 0.17):
                    m.tube([u, 0.4, v], [u, 0, v], 0.04, "soot", 3)


def kelong(m):
    """A platform on stakes in the water, with a hut and a net that is let down."""
    for x in np.linspace(-3.4, 3.4, 4):
        for z in np.linspace(-3.4, 3.4, 4):
            m.tube([x, -3.4, z], [x + 0.1 * np.sin(x * 9 + z), 1.9 + 0.5 * (abs(x) > 3 and abs(z) > 3), z], 0.08, "timber", 4)
    m.box([0, 1.5, -2.2], [7.2, 0.12, 2.8], "grey_wood", bottom=True)
    for x in (-3.2, 3.2):
        m.box([x, 1.5, 1.3], [0.8, 0.10, 4.4], "grey_wood", bottom=True)
    m.box([0, 1.5, 3.3], [7.2, 0.10, 0.7], "grey_wood", bottom=True)
    with m.moved(-1.2, -2.3, y=1.55):
        l.hull(m, 3.0, 2.0, 1.7, 2.6, "mat", low=0), l.roof(m, 3.0, 2.0, 1.7, 2.6, "palm", 0.4, 0.18, rim="palm", cap=None)
    m.sheet([[[x, 1.15 - 0.6 * (1 - (x / 2.6) ** 2) * (1 - ((z - 1) / 1.9) ** 2), z] for x in np.linspace(-2.6, 2.6, 5)] for z in np.linspace(2.9, -0.8, 5)], "net_green", crease=80)


def outrigger(m):
    rows = []
    for k in np.linspace(-1, 1, 9):
        w, top = 0.42 * (1 - abs(k) ** 3), 0.62 + 0.40 * abs(k) ** 3
        rows.append([[w * a, top * b + 0.35 * abs(k) ** 3 * (1 - b), 3.4 * k] for a, b in ((-1, 1), (-0.8, 0.3), (0, 0), (0.8, 0.3), (1, 1))])
    rows = np.array(rows)
    m.sheet(rows, "hull_isle", crease=60), m.sheet((rows * [0.86, 1, 0.97] + [0, 0.08, 0])[:, ::-1], "boat_warm", crease=60)
    for s in (-1, 1):
        m.hose([[s * 2.3, 0.26, -2.4], [s * 2.35, 0.16, 0], [s * 2.3, 0.34, 2.5]], 0.10, "cane", 6)
    for z in (-1.3, 1.3):
        m.hose([[-2.32, 0.3, z], [-0.9, 0.84, z], [0.9, 0.84, z], [2.32, 0.3, z]], 0.05, "cane", 4)


def oysters(m):
    """Bags with oysters on iron racks, which lie dry at low water."""
    for z in (-2.2, 0, 2.2):
        for x in np.linspace(-3.6, 3.6, 6):
            m.box([x, 0.62, z], [1.15, 0.16, 0.95], "oyster_bag", bevel=0.04)
        for x in (-4.0, -1.4, 1.4, 4.0):
            m.tube([x, -0.2, z - 0.35], [x, 0.55, z - 0.35], 0.03, "tar", 3), m.tube([x, -0.2, z + 0.35], [x, 0.55, z + 0.35], 0.03, "tar", 3)


def smokehouse(m):
    """Boards black with smoke, and fish on a rack beside it."""
    l.hull(m, 3.0, 2.6, 2.1, 3.4, "tar"), l.roof(m, 3.0, 2.6, 2.1, 3.4, "shingle", 0.35, 0.16, rim="timber")
    m.box([0, 3.6, 0], [0.7, 0.6, 0.5], "tar", top="timber"), l.door(m, FRONT, 1.3, 0, "door_wood", 0.9, 1.7, None, 0)
    for z in (-1.4, 1.4):
        m.tube([2.9, 0, z], [2.9, 1.8, z], 0.05, "timber", 4)
    for y in (1.0, 1.7):
        m.tube([2.9, y, -1.5], [2.9, y, 1.5], 0.03, "timber", 3), m.box([2.9, y - 0.22, 0], [0.06, 0.38, 2.5], "fish")


def mill(m):
    """A mill with a cap that turns into the wind, as on every dyke of the North Sea."""
    m.lathe([0, 0, 0], [(2.7, -0.6), (2.6, 1.6), (1.65, 7.6), (1.75, 7.8)], ["brick", "shingle", "timber"], 8, smooth=False)
    m.lathe([0, 7.8, 0], [(1.75, 0), (1.5, 0.9), (0.7, 1.7), (0.05, 1.9)], "slate_dark", 8), l.door(m, FRONT, 2.35, 0, "door_green", 1.0, 1.9, "plank_white", 0)
    m.tube([0, 8.3, 0.4], [0, 8.45, 2.5], 0.16, "timber", 6)
    for k in range(4):
        a = 0.42 + k * np.pi / 2
        d, e = np.array([np.cos(a), np.sin(a), 0]), np.array([-np.sin(a), np.cos(a), 0])
        o = np.array([0, 8.42, 2.35])
        m.tube(o, o + d * 5.5, 0.07, "timber", 4)
        q = [o + d * 1.0 + e * 0.1, o + d * 5.4 + e * 0.1, o + d * 5.4 + e * 1.05, o + d * 1.0 + e * 0.95]
        m.face([list(p) for p in q], "sail"), m.face([list(p - np.array([0, 0, 0.04])) for p in q[::-1]], "sail")


def jetty(m):
    """Boards on posts, with bollards and a crate."""
    m.box([0, 1.55, 0], [1.9, 0.14, 11.0], "grey_wood", bottom=True)
    for z in np.linspace(-5.2, 5.2, 6):
        for x in (-0.95, 0.95):
            m.tube([x, -4.2, z], [x, 2.0 + 0.2 * np.sin(z * 3), z], 0.10, "timber", 5)
    l.crate(m, 0.3, 2.0, 0.7, 0.4, 1.62), l.crate(m, -0.3, 3.2, 0.6, 0.1, 1.62), l.barrel(m, 0.4, 4.2, 1.62)


l.teach(deer=l.even((0.46, 0.40, 0.33), 0.95, 0.35, 0.5), bay_coat=l.even((0.42, 0.26, 0.16), 0.8), dun_coat=l.even((0.66, 0.56, 0.42), 0.85), camel_coat=l.even((0.66, 0.51, 0.34), 0.95, 0.25), wool=l.even((0.76, 0.73, 0.65), 1.0, 0.35, 0.12),
        net_green=l.net((0.24, 0.36, 0.34)), hull_isle=l.boards((0.44, 0.52, 0.42), 0.25, False, 0.3), oyster_bag=l.even((0.20, 0.21, 0.19), 0.9, 0.4, 0.2))

OWN = [("reindeer", reindeer), ("horses", horses), ("camels", camels), ("flock", flock), ("kelong", kelong), ("outrigger", outrigger), ("oysters", oysters), ("smokehouse", smokehouse), ("mill", mill), ("jetty", jetty)]


def own():
    m = Land(1024, 611)
    m.cell, m.row = 12.0, 3
    for name, how in OWN:
        m.next(name), how(m)
    return m


MODELS = {"land-own": (own, "scenery")}
