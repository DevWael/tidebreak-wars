"""The ships of the big arsenal. They lie 1.2 m deep, so everything below that height is under water."""
import numpy as np

from make_models import unit
from shapes import Fine
from models.special import pane
import parts


def hull(m, rows, band=0.42, bottom="red", deck="antiskid", near=None):
    """
    A hull with a bend along each side. rows from the stern to the bow: z, half the width of the deck and its height, the
    same for the bend, and the height of the keel. band: how high the stripe in the colours of the side is.
    """
    rows = np.array(rows, float)
    count = len(rows)
    left = near or range(count)
    skin = lambda pick, material, crease=30: m.sheet([pick(*row) for row in rows], material, False, crease, coarse=(left, range(len(pick(*rows[0])))))
    skin(lambda z, w, h, c, e, k: [(-c, e, z), (0, k, z), (c, e, z)], bottom)
    for side in m.both("hull side"):
        low = lambda w, h, c, e: (c + (w - c) * (1 - band / (h - e)), h - band)
        skin(lambda z, w, h, c, e, k: [(c, e, z), (*low(w, h, c, e), z)], "enamel")
        skin(lambda z, w, h, c, e, k: [(*low(w, h, c, e), z), (w, h, z)], "team")
        with m.only(0, 1):
            # A rubber fender along the edge of the deck.
            m.hose([(w + 0.02, h - 0.03, z) for z, w, h, c, e, k in rows[:-1]], 0.07, "rubber", 5)
    skin(lambda z, w, h, c, e, k: [(w, h, z), (-w, h, z)], deck)
    z, w, h, c, e, k = rows[0]
    m.face([(0, k, z), (-c, e, z), (-w, h, z), (w, h, z), (c, e, z)], "enamel")
    return lambda z: (np.interp(z, rows[:, 0], rows[:, 1]), np.interp(z, rows[:, 0], rows[:, 2]))


def rails(m, edge, places, high=0.75, inside=0.12):
    for side in m.both("ship rail"):
        points = [(edge(z)[0] - inside, edge(z)[1], z) for z in places]
        parts.handrail(m, points, high, 0.025, "rail %s" % (places,))
        with m.only(0):
            m.hose([(x, y + high * 0.5, z) for x, y, z in points], 0.018, "gun", 4)


def bollards(m, edge, places):
    with m.only(0):
        for side in m.both("bollards"):
            for z in places:
                x, y = edge(z)
                for d in (-0.16, 0.16):
                    m.lathe([x - 0.32, y, z + d], [(0.09, 0), (0.07, 0.20), (0.10, 0.26)], "gun", 7, cap="gun")


def anchor(m, x, y, z, size=0.7):
    """It hangs on the bow, on both sides."""
    with m.only(0, 1):
        for side in m.both("anchor"):
            m.box([x + 0.05, y, z], [0.10, size, 0.12], "gun", bottom=True)
            m.hose([(x + 0.06, y - size * 0.25, z - size * 0.42), (x + 0.10, y - size * 0.52, z), (x + 0.06, y - size * 0.25, z + size * 0.42)], 0.06, "gun", 5)


def plan(w, front, back, nose, share=0.55):
    """The outline of a deckhouse with a pointed front."""
    return [(w * share, front), (w, front - nose), (w, back), (-w, back), (-w, front - nose), (-w * share, front)]


def windows(m, low, high, y0, y1, sides=(5, 0, 4, 1, 3), material="glass", post=0.08):
    """A row of glass in the walls between two outlines. Side 5 is the front."""
    for n in sides:
        (a, b), (c, d) = (low[n], low[(n + 1) % len(low)]), (high[n], high[(n + 1) % len(high)])
        pane(m, [[a[0], y0, a[1]], [b[0], y0, b[1]], [d[0], y1, d[1]], [c[0], y1, c[1]]], material, post, post, 0.10, 0.10)


def door(m, x, y, z, high=1.5):
    with m.only(0, 1):
        for side in m.both("door"):
            m.box([x, y + high / 2, z], [0.06, high, 0.72], "shadow", bevel=0.02)
            with m.only(0):
                m.disc([x + 0.035, y + high * 0.72, z], [1, 0, 0], 0.13, "glass", 10)


def mast(m, x, y, z, high, wide=0.5, lean=0.0):
    """Four legs that come together, with steps between them."""
    foot = [(x + a * wide / 2, y, z + b * wide / 2) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    head = [(x + a * wide / 6, y + high, z + lean + b * wide / 6) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    with m.only(0, 1):
        for a, b in zip(foot, head):
            m.tube(a, b, 0.045, "gun", 5, ends=False)
        with m.only(0):
            for t in np.arange(0.18, 0.95, 0.2):
                ring = [np.array(a) + (np.array(b) - a) * t for a, b in zip(foot, head)]
                for a, b in zip(ring, ring[1:] + ring[:1]):
                    m.tube(a, b, 0.025, "gun", 4, False, ends=False)
    with m.only(2, 3):
        m.tube([x, y, z], [x, y + high, z + lean], wide * 0.32, "gun", 4, False, ends=False, thin=wide * 0.12)


def splinter():
    """A dart on two narrow hulls: a black visor, two fins, and a pair of slanted boxes with ship missiles."""
    m = Fine(1024, 291)
    rows = [(-7.0, 0.70, 2.10, 0.62, 0.95, 0.30), (-3.0, 0.74, 2.15, 0.66, 0.92, 0.12), (1.0, 0.70, 2.25, 0.60, 1.00, 0.10), (4.0, 0.50, 2.45, 0.38, 1.20, 0.25), (6.2, 0.24, 2.68, 0.14, 1.60, 0.75), (7.4, 0.04, 2.85, 0.03, 2.10, 1.60)]
    # Each hull stands beside the middle. Its outer side wears the colours.
    x, near = 1.58, (0, 2, 3, 5)
    for side in m.both("float"):
        m.sheet([[(x - c, e, z), (x, k, z), (x + c, e, z)] for z, w, h, c, e, k in rows], "red", False, 30, coarse=(near, range(3)))
        m.sheet([[(x + c, e, z), (x + w, h, z)] for z, w, h, c, e, k in rows], "team", False, 30, coarse=(near, range(2)))
        m.sheet([[(x - w, h, z), (x - c, e, z)] for z, w, h, c, e, k in rows], "enamel", False, 30, coarse=(near, range(2)))
        m.sheet([[(x + w, h, z), (x - w, h, z)] for z, w, h, c, e, k in rows], "enamel", False, 30, coarse=(near, range(2)))
        z, w, h, c, e, k = rows[0]
        m.face([(x, k, z), (x - c, e, z), (x - w, h, z), (x + w, h, z), (x + c, e, z)], "enamel")
        with m.only(0, 2):
            m.tube([x, 1.25, -7.0], [x, 1.25, -7.35], 0.34, "gun", 10)
            m.disc([x, 1.25, -7.36], [0, 0, -1], 0.26, "black", 10)
    # The wedge between them.
    low = [(0.10, 5.2), (1.75, 1.6), (2.05, -6.8), (-2.05, -6.8), (-1.75, 1.6), (-0.10, 5.2)]
    deck = [(0.10, 4.9), (1.60, 1.3), (1.80, -6.7), (-1.80, -6.7), (-1.60, 1.3), (-0.10, 4.9)]
    m.slab(low, 1.75, 2.62, "enamel", "antiskid", high=deck, bottom=True, bevel=0.06)
    m.sheet([[(x, y, z), (-x, y, z)] for x, y, z in ((1.30, 2.65, 1.75), (0.10, 2.65, 4.70))], "team", coarse=(range(2), range(2)))
    # The cabin is as low as it can be.
    a, b, c = plan(1.30, 2.5, -1.2, 1.4, 0.30), plan(1.16, 1.7, -1.1, 1.1, 0.34), plan(0.78, 0.55, -0.9, 0.7, 0.45)
    m.slab(a, 2.62, 3.02, "enamel", high=b, bevel=0.04)
    m.slab(b, 3.02, 3.62, "enamel", "team", high=c, bevel=0.03)
    windows(m, b, c, 3.02, 3.62, (5, 0, 4, 1, 3), "black", 0.05)
    with m.only(0, 2):
        m.lathe([0, 3.62, -0.35], [(0.30, 0), (0.34, 0.12), (0.24, 0.30), (0.0, 0.36)], "pale", 12)
    parts.aerial(m, 0.62, 3.58, -0.70, 1.9)
    parts.aerial(m, -0.62, 3.58, -0.70, 1.5)
    # Two fins that lean outwards, with a bar between them.
    for side in m.both("fin"):
        inner, outer = ([(foot, 2.55, -4.9), (foot, 2.55, -6.75), (head, 4.75, -7.35), (head, 4.75, -6.45)] for foot, head in ((1.60, 2.12), (1.76, 2.20)))
        m.solid([outer, inner[::-1], [inner[3], inner[2], outer[2], outer[3]][::-1], [inner[0], inner[3], outer[3], outer[0]][::-1], [inner[2], inner[1], outer[1], outer[2]][::-1]], "team")
    with m.only(0, 2):
        m.box([0, 4.45, -6.75], [4.1, 0.10, 0.40], "shadow", bottom=True)
        m.box([0, 4.60, -6.75], [1.10, 0.22, 0.22], "gun", bevel=0.03)
    with m.only(0):
        for side in m.both("vents"):
            m.box([1.18, 2.66, -5.7], [0.62, 0.08, 1.2], "grille", bevel=0.02)
            parts.lamp(m, 0.42, 2.80, 2.32, 0.09, "splinter lamp")
    # The launcher: a turntable, and two boxes with two tubes each.
    m.part = 1
    m.lathe([0, 2.62, -3.3], [(1.05, 0), (1.05, 0.16), (0.62, 0.26), (0.55, 0.60)], ["gun", "shadow"], 14, cap="shadow")
    way = unit([0, np.sin(0.33), np.cos(0.33)])
    top = np.array([0, way[2], -way[1]])
    for side in m.both("missile box"):
        middle = np.array([0.76, 3.62, -3.35])
        corner = lambda x, y, z: middle + np.array([x, 0, 0]) + top * y + way * z
        p = {(i, j, k): corner(i * 0.56, j * 0.42, k * 2.05) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)}
        m.solid([[p[-1, -1, 1], p[1, -1, 1], p[1, 1, 1], p[-1, 1, 1]], [p[1, -1, -1], p[-1, -1, -1], p[-1, 1, -1], p[1, 1, -1]], [p[1, -1, 1], p[1, -1, -1], p[1, 1, -1], p[1, 1, 1]],
                 [p[-1, -1, -1], p[-1, -1, 1], p[-1, 1, 1], p[-1, 1, -1]], [p[-1, 1, 1], p[1, 1, 1], p[1, 1, -1], p[-1, 1, -1]], [p[-1, -1, -1], p[1, -1, -1], p[1, -1, 1], p[-1, -1, 1]]],
                ["shadow", "gun", "enamel", "enamel", "team", "shadow"], bevel=0.05)
        for x in (-0.27, 0.27):
            m.disc(corner(x, 0, 2.06), way, 0.23, "red", 10)
        with m.only(0, 1):
            for z in (-1.2, 0.1, 1.4):
                ring = [corner(x, y, z) for x, y in ((0.59, -0.45), (0.59, 0.45), (-0.59, 0.45), (-0.59, -0.45))]
                m.hose(ring, 0.05, "gun", 4)
    m.part = 0
    return m


def quills(m, centre, radius, rings, name, long=1.7):
    """Barrels that stand out of a round dome like the spines of a hedgehog. rings: (how steep, how many)."""
    centre = np.asarray(centre, float)
    for number, (steep, count) in enumerate(rings):
        for n in range(count):
            a = (n + 0.5 * (number % 2)) * 2 * np.pi / count
            way = np.array([np.sin(a) * np.cos(steep), np.sin(steep), np.cos(a) * np.cos(steep)])
            foot, end = centre + way * radius * 0.92, centre + way * (radius + long)
            with m.same(name):
                with m.only(0, 1):
                    m.tube(foot, end, 0.062, "gun", 6, ends=False)
                    m.tube(end - way * 0.34, end, 0.10, "dark", 6)
                    with m.only(0):
                        m.tube(foot, foot + way * 0.42, 0.12, "steel", 6)
                with m.only(2, 3):
                    m.tube(foot, end, 0.085, "gun", 3, ends=False)


def bristler():
    """A sea hedgehog: a round dome in the middle and two small ones, all full of thin barrels that point up."""
    m = Fine(1024, 292)
    edge = hull(m, [(-10.2, 2.85, 2.55, 2.55, 1.15, 0.25), (-6.0, 3.40, 2.55, 3.00, 1.05, 0.02), (0.0, 3.60, 2.70, 3.10, 1.05, 0.00), (4.5, 3.05, 3.00, 2.35, 1.20, 0.05), (7.8, 1.75, 3.45, 1.10, 1.50, 0.25), (9.7, 0.66, 3.85, 0.30, 1.95, 0.80), (10.6, 0.06, 4.05, 0.05, 2.50, 1.90)], 0.5, near=(0, 2, 3, 4, 6))
    rails(m, edge, (-10.0, -7.4, -4.8, -2.2))
    rails(m, edge, (5.2, 7.0, 8.6, 10.0))
    bollards(m, edge, (-9.2, 6.4))
    anchor(m, 1.40, 2.50, 7.9)
    # The fore dome stands low behind the bow, the after dome on the stern.
    for z, y in ((6.0, 3.12), (-8.2, 2.55)):
        with m.same("small dome"):
            m.lathe([0, y, z], [(1.22, 0), (1.22, 0.45), (1.06, 0.80), (0.66, 1.18), (0.0, 1.34)], ["enamel", "team"], 14)
        quills(m, [0, y + 0.25, z], 1.0, ((0.50, 8), (0.98, 6)), "small quill", 1.35)
    # The bridge: low and wide behind the great dome, with a mast.
    a, b, c = plan(2.35, -2.7, -6.3, 0.8), plan(2.20, -2.85, -6.1, 0.8), plan(1.95, -3.15, -5.7, 0.7)
    m.slab(a, 2.55, 4.10, "enamel", high=b, bevel=0.06)
    m.slab(b, 4.10, 4.95, "enamel", high=c)
    windows(m, b, c, 4.10, 4.95, (0, 4, 1, 3))
    m.slab(plan(2.10, -2.95, -5.9, 0.7), 4.95, 5.12, "team", bottom=True, bevel=0.04)
    door(m, 2.32, 2.62, -5.4)
    mast(m, 0, 5.12, -5.0, 2.6, 0.8, -0.4)
    with m.only(0, 2):
        for side in m.both("drums"):
            m.lathe([1.25, 5.12, -4.0], [(0.42, 0), (0.42, 0.55), (0.36, 0.78), (0.0, 0.92)], "pale", 12)
    # Boxes with shells along the sides.
    with m.only(0, 1):
        for side in m.both("shell boxes"):
            for z in (-1.6, 0.0, 1.6):
                m.box([3.05, 2.98, z], [0.62, 0.62, 1.30], "pale", bevel=0.04)
                with m.only(0):
                    m.box([3.05, 3.31, z], [0.50, 0.04, 0.9], "hazard")
    m.lathe([0, 2.62, 1.2], [(2.55, 0), (2.55, 0.30), (2.40, 0.42)], "shadow", 20, cap="gun")
    # The great dome turns.
    m.part = 1
    m.lathe([0, 3.0, 1.2], [(2.28, 0), (2.30, 0.75), (2.06, 1.45), (1.45, 2.05), (0.72, 2.36), (0.0, 2.44)], ["enamel", "team", "team", "enamel"], 20)
    quills(m, [0, 3.45, 1.2], 2.0, ((0.30, 12), (0.68, 11), (1.05, 7)), "quill", 2.1)
    with m.only(0, 2):
        m.box([0, 5.52, 1.2], [0.55, 0.30, 0.55], "gun", bevel=0.05)
        m.disc([0, 5.55, 1.49], [0, 0, 1], 0.15, "lens", 10)
    m.part = 0
    return m


def groundswell():
    """A floating battery: wide and blunt, one huge turret with four long guns over the fore deck, and a stepped tower."""
    m = Fine(1024, 293)
    edge = hull(m, [(-15.2, 2.90, 2.90, 2.60, 1.20, 0.35), (-12.5, 3.75, 2.90, 3.45, 1.05, 0.05), (-6.0, 4.25, 2.90, 4.00, 1.00, 0.0), (4.0, 4.28, 3.00, 4.00, 1.00, 0.0), (9.5, 3.70, 3.25, 3.05, 1.20, 0.02), (13.2, 2.20, 3.60, 1.45, 1.50, 0.20), (15.0, 0.90, 3.85, 0.45, 1.90, 0.80), (15.8, 0.10, 4.00, 0.08, 2.40, 1.70)], 0.55, near=(0, 1, 3, 4, 5, 7))
    # A thick belt of armour along the water.
    with m.only(0, 2):
        for side in m.both("belt"):
            m.sheet([[(x + 0.10, 1.15, z), (x + 0.24, 1.30, z), (x + 0.26, 1.95, z), (x + 0.06, 2.05, z)] for x, z in ((3.52, -12.0), (4.08, -6.0), (4.08, 4.0), (3.40, 9.0))], "shadow", False, 30, coarse=((0, 1, 2, 3), (0, 2, 3)))
    rails(m, edge, (-15.0, -12.5, -10.0, -7.5))
    rails(m, edge, (9.8, 12.0, 14.0, 15.3))
    bollards(m, edge, (-13.6, 11.6))
    anchor(m, 1.92, 2.65, 13.2, 1.0)
    with m.only(0, 1):
        m.lathe([0.0, 3.55, 12.6], [(0.45, 0), (0.30, 0.25), (0.44, 0.50)], "gun", 10, cap="steel")
        # A wall that keeps the waves off the turret.
        for side in m.both("breakwater"):
            m.solid([[(0, 3.30, 11.60), (2.6, 3.30, 10.3), (2.6, 4.0, 10.3), (0, 4.0, 11.60)], [(2.6, 3.30, 10.2), (0, 3.30, 11.5), (0, 4.0, 11.5), (2.6, 4.0, 10.2)], [(0, 4.0, 11.6), (2.6, 4.0, 10.3), (2.6, 4.0, 10.2), (0, 4.0, 11.5)]], "enamel")
    # The tower in three steps, each with its walk, and a wide head.
    steps = [(3.05, -2.2, -11.2, 2.90, 4.60), (2.35, -2.9, -9.0, 4.60, 6.30), (1.65, -3.6, -7.2, 6.30, 8.00)]
    for w, front, back, y0, y1 in steps:
        m.slab(plan(w, front, back, 1.0), y0, y1, "enamel", "antiskid", high=plan(w * 0.93, front - 0.2, back + 0.15, 1.0), bevel=0.07)
        with m.only(0, 1):
            m.slab(plan(w * 0.97, front - 0.08, back + 0.05, 1.0), y1 - 0.02, y1 + 0.12, "team", "antiskid", bottom=True)
    head, roof = plan(1.95, -3.4, -6.4, 0.9), plan(2.10, -3.2, -6.5, 0.9)
    m.slab(head, 8.0, 8.95, "enamel", high=roof, bottom=True)
    windows(m, head, roof, 8.0, 8.95)
    m.slab(plan(2.20, -3.1, -6.6, 0.9), 8.95, 9.20, "team", bottom=True, bevel=0.05)
    door(m, 3.0, 2.95, -8.6)
    # The long eye that measures how far away the target is.
    with m.only(0, 2):
        m.lathe([0, 9.20, -4.8], [(0.62, 0), (0.58, 0.45)], "pale", 12, cap="pale")
        m.tube([-2.7, 9.95, -4.8], [2.7, 9.95, -4.8], 0.30, "enamel", 10)
        for side in m.both("eye"):
            m.box([2.62, 9.95, -4.72], [0.42, 0.60, 0.70], "team", bottom=True, bevel=0.05)
            m.disc([2.62, 9.95, -4.36], [0, 0, 1], 0.17, "lens", 10)
    mast(m, 0, 9.2, -6.0, 3.0, 0.7, -0.5)
    # Two short funnels that lean back.
    for side in m.both("funnel"):
        ring = lambda y, z, r: [(1.05 + a, y, z + b * 1.35) for a, b in parts.ring(12, r)]
        m.sheet([ring(4.6, -9.9, 0.62), ring(6.4, -10.5, 0.55)], "enamel", True)
        m.sheet([ring(6.4, -10.5, 0.57), ring(7.0, -10.7, 0.55)], "team", True)
        m.face(ring(6.98, -10.7, 0.54), "black", coarse=list(range(0, 12, 2)))
    # The mortar that throws the star shell, on the stern.
    with m.only(0, 2):
        m.lathe([0, 2.90, -13.1], [(1.05, 0), (1.05, 0.22), (0.75, 0.34)], "shadow", 14, cap="gun")
        for x in (-0.42, 0.0, 0.42):
            m.tube([x, 3.10, -13.3], [x, 4.55, -12.5], 0.17, "gun", 8)
            m.disc([x, 4.556, -12.496], [0, 0.875, 0.483], 0.12, "white_lamp", 8)
    with m.only(0, 1):
        for side in m.both("boat"):
            # A small boat for the crew in its cradle.
            m.loft([parts.section(parts.oval(w, h, 8, 2.4), z, 3.45, 3.55) for z, w, h in ((-7.0, 0.30, 0.25), (-6.4, 0.48, 0.42), (-4.4, 0.48, 0.42), (-3.5, 0.10, 0.20))], "team")
    m.lathe([0, 2.98, 3.6], [(3.30, 0), (3.30, 0.55), (3.05, 0.70)], "shadow", 22, cap="gun")
    # The turret.
    m.part = 1
    low = [(2.55, 6.6), (3.10, 5.0), (3.10, 2.0), (2.0, 0.6), (-2.0, 0.6), (-3.10, 2.0), (-3.10, 5.0), (-2.55, 6.6)]
    high = [(2.30, 5.4), (2.72, 4.5), (2.72, 2.1), (1.75, 1.0), (-1.75, 1.0), (-2.72, 2.1), (-2.72, 4.5), (-2.30, 5.4)]
    m.slab(low, 3.66, 5.55, "enamel", "team", high=high, bevel=0.10)
    with m.only(0, 1):
        for x in (-1.2, 1.2):
            parts.hatch(m, x, 5.55, 2.4, 0.40, "turret hatch")
        for side in m.both("turret box"):
            m.box([3.0, 4.6, 3.2], [0.30, 0.75, 1.7], "pale", bottom=True, bevel=0.04)
        m.box([0, 5.66, 4.3], [1.0, 0.28, 0.6], "gun", bevel=0.05)
    m.part = 2
    for x in (-1.80, -0.62, 0.62, 1.80):
        with m.same("long gun"):
            a = lambda z: [x, 4.55 + (z - 6.0) * 0.10, z]
            m.tube(a(5.6), a(7.1), 0.40, "shadow", 10)
            m.tube(a(7.0), a(10.2), 0.27, "gun", 10, ends=False, thin=0.24)
            m.tube(a(10.1), a(14.0), 0.20, "gun", 10, thin=0.17)
            with m.only(0, 1):
                m.tube(a(13.55), a(14.05), 0.235, "dark", 10)
                m.disc(a(14.06), [0, 0.1, 1], 0.12, "black", 8)
    m.part = 0
    return m


def coxswain():
    """A stout little patrol boat: a high bow, a short wheelhouse, a gun in front, and a frame at the stern with a listening ball."""
    m = Fine(1024, 294)
    edge = hull(m, [(-6.6, 1.95, 1.95, 1.75, 1.00, 0.35), (-3.5, 2.20, 1.95, 1.95, 0.95, 0.15), (0.0, 2.28, 2.15, 1.90, 1.00, 0.05), (3.0, 1.95, 2.60, 1.30, 1.20, 0.10), (5.3, 1.15, 3.10, 0.55, 1.60, 0.45), (6.7, 0.42, 3.45, 0.16, 2.05, 1.10), (7.2, 0.08, 3.60, 0.05, 2.45, 1.90)], 0.62, near=(0, 2, 3, 4, 6))
    # A fat collar around the hull.
    with m.only(0, 2):
        for side in m.both("collar"):
            m.hose([(edge(z)[0] + 0.06, edge(z)[1] - 0.05, z) for z in (-6.5, -3.5, 0.0, 3.0, 5.3, 6.7)] + [(0.0, 3.60, 7.32)], 0.21, "canvas", 7)
    rails(m, edge, (3.2, 4.6, 5.8, 6.8), 0.7, 0.2)
    # The wheelhouse with its large windows leaning forward.
    a, b, c = plan(1.55, 2.0, -1.9, 0.8), plan(1.42, 1.75, -1.75, 0.8), plan(1.50, 2.0, -1.65, 0.85)
    m.slab(a, 2.10, 3.40, "enamel", high=b, bevel=0.05)
    m.slab(b, 3.40, 4.30, "enamel", high=c)
    windows(m, b, c, 3.40, 4.30)
    m.slab(plan(1.66, 2.25, -1.85, 0.9), 4.30, 4.48, "team", bottom=True, bevel=0.05)
    door(m, 1.56, 2.15, -1.2, 1.3)
    with m.only(0, 1):
        for side in m.both("ring"):
            # A life ring on each side of the house.
            m.hose([(1.60, 2.90 + 0.30 * np.cos(t), 0.2 + 0.30 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 11)], 0.075, "red", 5)
        m.box([0, 4.60, 1.6], [1.5, 0.20, 0.16], "white_lamp", "gun", bevel=0.02)
    with m.only(0, 2):
        m.lathe([0.0, 4.48, 0.1], [(0.40, 0), (0.44, 0.14), (0.32, 0.36), (0.0, 0.44)], "pale", 12)
    mast(m, 0, 4.48, -1.2, 1.9, 0.5, -0.2)
    parts.aerial(m, 1.35, 4.45, -1.5, 1.9)
    # Charges in two racks along the open stern.
    for side in m.both("charges"):
        for z in (-2.9, -3.75, -4.6, -5.45):
            m.tube([0.95, 2.36, z], [1.85, 2.36, z], 0.36, "gun", 10)
            with m.only(0, 1):
                m.tube([1.30, 2.36, z], [1.50, 2.36, z], 0.375, "yellow", 10, ends=False)
        with m.only(0, 1):
            m.hose([(1.92, 1.98, -2.4), (1.92, 2.80, -2.5), (1.92, 2.80, -5.9), (1.92, 1.98, -6.0)], 0.05, "steel", 5)
    # The frame over the stern, and the ball that listens under water.
    for side in m.both("frame"):
        m.hose([(1.55, 1.95, -5.95), (1.35, 4.10, -6.65), (0.0, 4.30, -6.75)], 0.13, "team", 6)
    m.tube([0, 4.25, -6.75], [0, 3.55, -6.75], 0.05, "steel", 5, ends=False)
    m.lathe([0, 2.62, -6.75], [(0.0, 0.0), (0.33, 0.12), (0.50, 0.42), (0.36, 0.80), (0.0, 0.96)], ["yellow", "yellow", "gun"], 12)
    with m.only(0, 1):
        m.lathe([0, 1.95, -5.0], [(0.40, 0), (0.40, 0.10), (0.26, 0.16), (0.26, 0.60), (0.40, 0.66), (0.40, 0.76)], "steel", 10, cap="steel")
        m.hose([(0, 2.5, -5.0), (0, 4.42, -6.55), (0, 4.30, -6.80)], 0.03, "rope", 4)
    # The gun on the fore deck.
    m.lathe([0, 2.66, 3.7], [(0.78, -0.2), (0.74, 0.18)], "shadow", 14, cap="gun")
    m.part = 1
    m.slab([(0.36, 4.55), (0.66, 4.0), (0.62, 3.1), (-0.62, 3.1), (-0.66, 4.0), (-0.36, 4.55)], 2.86, 3.56, "enamel", "team", high=[(0.26, 4.15), (0.50, 3.85), (0.50, 3.2), (-0.50, 3.2), (-0.50, 3.85), (-0.26, 4.15)], bevel=0.05)
    with m.only(0, 2):
        m.box([0.36, 3.68, 3.6], [0.22, 0.24, 0.34], "gun", bevel=0.03)
        m.box([0.36, 3.68, 3.775], [0.14, 0.14, 0.01], "lens")
    m.part = 2
    m.tube([0, 3.24, 4.2], [0, 3.38, 6.2], 0.085, "gun", 8, thin=0.07)
    with m.only(0, 1):
        m.tube([0, 3.24, 4.2], [0, 3.31, 5.1], 0.14, "dark", 8)
        m.tube([0, 3.36, 5.95], [0, 3.385, 6.25], 0.12, "gun", 8)
    m.part = 0
    return m


def drone_at_rest(m, x, y, z, angle=0.0):
    before = m.at, m.way
    c, s = np.cos(angle), np.sin(angle)
    m.at, m.way = np.array([x, y, z], float), np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    with m.same("resting drone"):
        m.slab([(0.0, 0.95), (1.25, -0.60), (-1.25, -0.60)], 0.18, 0.34, "gun", bottom=True)
        m.box([0, 0.36, -0.05], [0.34, 0.26, 1.35], "team", taper=(0.6, 0.8))
    m.at, m.way = before


def dovecote():
    """A barn at sea: a long steep roof full of round holes where the drones live, and a landing deck behind it."""
    m = Fine(1024, 295)
    edge = hull(m, [(-13.0, 3.95, 3.10, 3.35, 1.20, 0.40), (-8.0, 4.28, 3.10, 3.50, 1.05, 0.05), (0.0, 4.28, 3.10, 3.45, 1.05, 0.0), (6.0, 3.70, 3.30, 2.65, 1.20, 0.02), (10.2, 2.15, 3.70, 1.15, 1.55, 0.25), (12.4, 0.80, 4.05, 0.32, 2.00, 0.90), (13.4, 0.08, 4.25, 0.06, 2.60, 1.90)], 0.55, near=(0, 2, 3, 4, 6))
    rails(m, edge, (7.4, 9.4, 11.2, 12.7))
    bollards(m, edge, (8.4,))
    anchor(m, 1.60, 2.75, 10.3, 0.9)
    # The deck where they land.
    m.face([(3.85, 3.13, -8.0), (3.60, 3.13, -12.8), (-3.60, 3.13, -12.8), (-3.85, 3.13, -8.0)], "shadow")
    with m.only(0, 2):
        for r0, r1 in ((2.05, 1.75), (0.95, 0.70)):
            m.sheet([[(np.sin(t) * r, 3.16, -10.4 + np.cos(t) * r) for t in np.linspace(0, 2 * np.pi, 20, endpoint=False)] for r in (r0, r1)], "team", True)
    with m.only(0, 1):
        for side in m.both("net"):
            # Nets beside the deck catch what slips.
            m.face([(4.25, 3.05, -8.2), (4.85, 3.30, -8.4), (4.55, 3.30, -12.6), (3.98, 3.05, -12.8)][::-1], "mesh")
    drone_at_rest(m, 2.35, 3.14, -9.1, 0.35)
    drone_at_rest(m, -2.35, 3.14, -9.1, -0.35)
    # The house of the drones: low walls, a steep roof, a ridge.
    z0, z1, foot, ridge, wall, top = -7.6, 3.6, 3.35, 0.45, 4.15, 8.35
    ends = lambda z: [(-foot, 3.05, z), (foot, 3.05, z), (foot, wall, z), (ridge, top, z), (-ridge, top, z), (-foot, wall, z)]
    m.face(ends(z1), "enamel")
    m.face([ends(z0)[n] for n in (1, 0, 5, 4, 3, 2)], "enamel")
    slope = unit([top - wall, foot - ridge, 0])
    up = np.array([-slope[1], slope[0], 0])
    for side in m.both("roof"):
        m.face([(foot, 3.05, z1), (foot, 3.05, z0), (foot, wall, z0), (foot, wall, z1)], "enamel")
        m.face([(foot + 0.18, wall - 0.18, z1 + 0.25), (foot + 0.18, wall - 0.18, z0 - 0.25), (ridge, top + 0.06, z0 - 0.25), (ridge, top + 0.06, z1 + 0.25)], "team")
        with m.only(0, 1):
            m.face([(foot + 0.18, wall - 0.18, z0 - 0.25), (foot + 0.18, wall - 0.18, z1 + 0.25), (foot, wall - 0.1, z1), (foot, wall - 0.1, z0)], "shadow")
        # Two rows of holes with a shelf in front of each.
        base = np.array([foot + 0.18, wall - 0.18, 0])
        for row, count in ((1.35, 6), (3.30, 6)):
            for n in range(count):
                z = z0 + 1.05 + n * 1.82
                at = base + up * row + np.array([0, 0, z])
                m.disc(at + slope * 0.03, slope, 0.62, "black", 12)
                with m.only(0, 2):
                    ring = lambda r, d: [at + slope * d + r * (up * np.cos(t) + np.array([0, 0, 1.0]) * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 12, endpoint=False)]
                    m.sheet([ring(0.80, 0.0), ring(0.76, 0.14), ring(0.61, 0.14), ring(0.60, 0.02)], "pale", True, 50)
                with m.only(0, 1):
                    m.box(at - up * 0.86 + np.array([0.26, 0.10, 0]), [0.75, 0.07, 1.15], "wood", bottom=True)
    m.box([0, top + 0.12, (z0 + z1) / 2], [1.15, 0.24, z1 - z0 + 0.7], "shadow", bevel=0.05)
    with m.only(0, 1):
        # A gate at each end.
        m.box([0, 4.55, z0 - 0.03], [2.6, 2.6, 0.12], "hazard", bevel=0.03)
        with m.only(0):
            for x in (-0.65, 0.65):
                m.box([x, 4.5, z0 - 0.10], [1.15, 2.3, 0.06], "shadow")
    # A small bridge in front of the barn.
    a, b, c = plan(2.45, 7.0, 3.5, 1.1), plan(2.30, 6.7, 3.5, 1.1), plan(2.05, 6.25, 3.5, 1.0)
    m.slab(a, 3.15, 5.0, "enamel", high=b, bevel=0.06)
    m.slab(b, 5.0, 5.95, "enamel", high=c)
    windows(m, b, c, 5.0, 5.95, (5, 0, 4))
    m.slab(plan(2.25, 6.6, 3.5, 1.1), 5.95, 6.14, "team", bottom=True, bevel=0.05)
    door(m, 2.42, 3.25, 4.4)
    # Its flat antennas talk to the drones.
    mast(m, 0, 6.14, 5.0, 2.6, 0.7)
    with m.only(0, 2):
        for turn in (-0.6, 0.6):
            way = np.array([np.sin(turn), 0.25, np.cos(turn)])
            m.tube(np.array([np.sin(turn) * 0.2, 7.9, 5.1]), np.array([np.sin(turn) * 0.2, 7.9, 5.1]) + unit(way) * 0.30, 0.55, "pale", 12)
    with m.only(0):
        parts.lamp(m, 1.2, 6.32, 6.15, 0.14, "cote lamp")
        parts.lamp(m, -1.2, 6.32, 6.15, 0.14, "cote lamp")
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    splinter=splinter, bristler=bristler, groundswell=groundswell, coxswain=coxswain, dovecote=dovecote).items()}
