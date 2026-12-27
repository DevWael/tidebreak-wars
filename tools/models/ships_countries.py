"""The ten ships of the big arsenal that one country has for itself, and the small things that they leave behind or send out. They lie 1.2 m deep, like those of ships.py."""
import numpy as np

from make_models import unit
from shapes import Fine
from models.ships import anchor, bollards, door, hull, mast, plan, rails, windows
from models.special import pane
import models.vehicles_countries  # noqa: F401  its paints: gold, facets, frostwork
import parts


def long_hull(m, length, wide, deck=2.8, bow=3.7, blunt=0.0, near=(0, 2, 3, 4, 6), band=0.5, bottom="red"):
    """A usual hull: the stern is at -length, the bow at +length. blunt: how wide the bow stays, from 0 to 1."""
    w, l = wide, length
    b = lambda full, sharp: w * (sharp + (full - sharp) * blunt)
    return hull(m, [(-l, w * 0.80, deck, w * 0.72, 1.15, 0.30), (-l * 0.6, w * 0.97, deck, w * 0.86, 1.05, 0.03), (0.0, w, deck + 0.05, w * 0.87, 1.05, 0.0), (l * 0.45, b(0.99, 0.84), deck + 0.25, b(0.86, 0.62), 1.15, 0.05),
                    (l * 0.76, b(0.90, 0.48), deck + (bow - deck) * 0.65, b(0.66, 0.28), 1.45, 0.25), (l * 0.93, b(0.72, 0.18), bow - 0.15, b(0.42, 0.08), 1.95, 0.85), (l, b(0.52, 0.02), bow, b(0.28, 0.015), 2.45, 1.80)], band, bottom, near=near)


def ringed(m, centre, way, radius, thick, material, sides=16, tube=5):
    """A ring that stands across a direction."""
    n = unit(way)
    a = unit(np.cross([0, 1.0, 0] if abs(n[1]) < 0.9 else [0, 0, 1.0], n))
    b = np.cross(n, a)
    turns = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    rows = [[np.asarray(centre) + (a * np.cos(t) + b * np.sin(t)) * (radius + thick * np.cos(s)) + n * thick * np.sin(s) for t in turns] for s in np.linspace(0, 2 * np.pi, tube + 1)]
    m.sheet(rows, material, True, 70)


def turret(m, z, y, w, long, guns, barrel, radius, gap, top="team", house=1, high=1.15):
    """A flat turret with its guns. The turret is part house, the guns are the part after it."""
    m.part = house
    low = [(w * 0.62, z + long * 0.62), (w, z + long * 0.25), (w, z - long * 0.38), (w * 0.6, z - long * 0.55), (-w * 0.6, z - long * 0.55), (-w, z - long * 0.38), (-w, z + long * 0.25), (-w * 0.62, z + long * 0.62)]
    m.slab(low, y, y + high, "enamel", top, inset=0.0, bevel=0.06, high=[(x * 0.84, z + (d - z) * 0.80) for x, d in low])
    m.part = house and house + 1
    for n in range(guns):
        x = (n - (guns - 1) / 2) * gap
        with m.same("gun of %s" % barrel):
            m.tube([x, y + high * 0.52, z + long * 0.50], [x, y + high * 0.52 + barrel * 0.06, z + long * 0.5 + barrel], radius, "gun", 9, thin=radius * 0.8)
            with m.only(0, 1):
                m.tube([x, y + high * 0.52, z + long * 0.50], [x, y + high * 0.52 + barrel * 0.02, z + long * 0.5 + barrel * 0.35], radius * 1.6, "shadow", 9)
    m.part = 0


def beeline():
    """United States: one straight line. A rail as long as the ship lies in glowing hoops on a turntable, and the bridge stands far behind."""
    m = Fine(1024, 296)
    edge = long_hull(m, 14.6, 3.7, 2.8, 3.8)
    rails(m, edge, (6.4, 9.0, 11.5, 13.6))
    bollards(m, edge, (-12.6, 9.2))
    anchor(m, 1.75, 2.75, 11.4, 0.9)
    m.lathe([0, 2.84, 1.0], [(3.05, 0), (3.05, 0.45), (2.75, 0.62)], "shadow", 22, cap="gun")
    # The bridge on the stern, low enough for the rail to turn over it.
    a, b, c = plan(2.7, -7.4, -12.6, 1.0), plan(2.5, -7.6, -12.4, 1.0), plan(2.15, -8.0, -12.0, 0.9)
    m.slab(a, 2.8, 4.2, "enamel", high=b, bevel=0.07)
    m.slab(b, 4.2, 5.0, "enamel", high=c)
    windows(m, b, c, 4.2, 5.0)
    m.slab(plan(2.35, -7.9, -12.2, 0.9), 5.0, 5.18, "team", bottom=True, bevel=0.05)
    door(m, 2.66, 2.85, -11.6)
    for side in m.both("wing mast"):
        m.tube([1.7, 5.1, -11.6], [2.1, 7.3, -12.2], 0.10, "gun", 5)
        with m.only(0, 2):
            m.box([2.1, 7.3, -12.2], [0.95, 0.12, 0.5], "pale", bottom=True)
    # The rail turns: two beams, hoops around them, and its stores of power behind.
    m.part = 1
    m.slab([(1.45, 3.6), (2.1, 1.8), (2.1, -2.0), (1.4, -3.4), (-1.4, -3.4), (-2.1, -2.0), (-2.1, 1.8), (-1.45, 3.6)], 3.46, 4.75, "enamel", "team", inset=0.10, bevel=0.08)
    for side in m.both("store"):
        for z in (-1.7, -0.4, 0.9):
            m.tube([1.75, 5.15, z - 0.5], [1.75, 5.15, z + 0.5], 0.42, "shadow", 12)
            m.tube([1.75, 5.15, z - 0.14], [1.75, 5.15, z + 0.14], 0.45, "blue_glow", 12, ends=False)
    for side in m.both("beam"):
        m.solid(_bar([0.42, 5.65, -5.6], [0.42, 6.15, 13.0], 0.26, 0.42), "gun", bevel=0.03)
        m.face([(0.155, 5.45, -5.2), (0.155, 5.95, 12.9), (0.155, 6.35, 12.9), (0.155, 5.85, -5.2)][::-1], "blue_glow")
    for z in (-4.6, -2.0, 0.6, 3.2, 5.8, 8.4, 11.0):
        with m.same("hoop"):
            y = 5.65 + (z + 5.6) * 0.0269
            ringed(m, [0, y, z], [0, 0.027, 1], 0.98, 0.14, "enamel" if z < 11 else "blue_glow", 14)
    m.box([0, 5.6, -5.9], [1.9, 1.5, 0.9], "team", bottom=True, bevel=0.10)
    m.box([0, 4.95, 0], [1.7, 0.75, 3.4], "shadow")
    m.part = 0
    return m


def _bar(a, b, wide, high):
    """The faces of a straight beam from a to b."""
    p = lambda end, x, y: (end[0] + x * wide / 2, end[1] + y * high / 2, end[2])
    q = lambda s: [p(b if s[2] > 0 else a, s[0], s[1])]
    k = {s: q(s)[0] for s in ((x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1))}
    return [[k[-1, -1, 1], k[1, -1, 1], k[1, 1, 1], k[-1, 1, 1]], [k[1, -1, -1], k[-1, -1, -1], k[-1, 1, -1], k[1, 1, -1]], [k[1, -1, 1], k[1, -1, -1], k[1, 1, -1], k[1, 1, 1]],
            [k[-1, -1, -1], k[-1, -1, 1], k[-1, 1, 1], k[-1, 1, -1]], [k[-1, 1, 1], k[1, 1, 1], k[1, 1, -1], k[-1, 1, -1]], [k[-1, -1, -1], k[1, -1, -1], k[1, -1, 1], k[-1, -1, 1]]]


def ricochet():
    """France: a slim needle on wings. Two great struts spread to both sides, and at speed the whole hull is out of the water."""
    m = Fine(1024, 297)
    long_hull(m, 9.0, 1.45, 2.35, 2.75, band=0.62)
    # The wings: a strut to each side, a float at its end, a blade under water.
    for side in m.both("wing"):
        m.solid([[(1.2, 2.45, 2.7), (4.1, 1.75, 0.6), (4.1, 1.95, 0.6), (1.2, 2.75, 2.7)], [(4.1, 1.75, -1.0), (1.2, 2.45, -0.6), (1.2, 2.75, -0.6), (4.1, 1.95, -1.0)], [(1.2, 2.75, 2.7), (4.1, 1.95, 0.6), (4.1, 1.95, -1.0), (1.2, 2.75, -0.6)], [(1.2, 2.45, -0.6), (4.1, 1.75, -1.0), (4.1, 1.75, 0.6), (1.2, 2.45, 2.7)]], "team")
        m.loft([parts.section(parts.oval(r, r * 0.8, 8), z, 4.2, 1.75) for z, r in ((-2.4, 0.05), (-1.6, 0.38), (0.6, 0.42), (2.4, 0.04))], "enamel")
        m.solid([[(4.05, -0.5, 0.45), (4.35, -0.5, 0.45), (4.35, 1.6, 0.6), (4.05, 1.6, 0.6)], [(4.35, -0.5, -0.45), (4.05, -0.5, -0.45), (4.05, 1.6, -0.9), (4.35, 1.6, -0.9)], [(4.35, -0.5, 0.45), (4.35, -0.5, -0.45), (4.35, 1.6, -0.9), (4.35, 1.6, 0.6)], [(4.05, -0.5, -0.45), (4.05, -0.5, 0.45), (4.05, 1.6, 0.6), (4.05, 1.6, -0.9)]], "gun")
        m.box([2.7, -0.52, 0.0], [3.6, 0.12, 0.9], "steel", bottom=True)
        # The rudder wings at the stern.
        m.box([1.1, 0.4, -7.6], [0.16, 2.2, 0.7], "gun", bottom=True)
        m.box([1.1, -0.65, -7.6], [2.0, 0.12, 0.8], "steel", bottom=True)
    # A drop of glass for the crew.
    m.loft([parts.section(parts.oval(w, h, 14), z, 0, y) for z, w, h, y in ((-5.2, 0.15, 0.10, 2.9), (-3.6, 0.80, 0.70, 2.75), (-1.2, 1.05, 1.05, 2.75), (0.6, 0.75, 0.75, 2.75), (1.9, 0.10, 0.10, 2.75))], "enamel")
    m.loft([parts.section(parts.oval(w, h, 14), z, 0, y) for z, w, h, y in ((-1.5, 0.98, 0.98, 2.90), (-0.6, 0.98, 1.0, 2.92), (0.6, 0.72, 0.74, 2.88), (1.75, 0.10, 0.12, 2.85))], "glass")
    # Two engines on fins that stand back.
    for side in m.both("engine"):
        m.solid([[(0.5, 2.6, -4.6), (0.9, 2.6, -4.6), (1.35, 4.6, -6.4), (1.1, 4.6, -6.4)], [(0.9, 2.6, -6.6), (0.5, 2.6, -6.6), (1.1, 4.6, -7.8), (1.35, 4.6, -7.8)], [(0.9, 2.6, -4.6), (0.9, 2.6, -6.6), (1.35, 4.6, -7.8), (1.35, 4.6, -6.4)], [(0.5, 2.6, -6.6), (0.5, 2.6, -4.6), (1.1, 4.6, -6.4), (1.1, 4.6, -7.8)]], "team")
        m.tube([1.22, 4.75, -8.0], [1.22, 4.75, -5.7], 0.48, "enamel", 12, thin=0.40)
        m.disc([1.22, 4.75, -8.02], [0, 0, -1], 0.36, "hot", 10)
        m.disc([1.22, 4.75, -5.68], [0, 0, 1], 0.33, "black", 10)
    m.lathe([0, 2.55, 4.3], [(0.80, -0.1), (0.78, 0.22)], "shadow", 14, cap="gun")
    turret(m, 4.3, 2.78, 0.74, 1.7, 3, 1.9, 0.075, 0.30, high=0.72)
    return m


def seawall():
    """Germany: a wall that swims. Four tall plates on each side lean outwards, and between them a glowing ball makes the dome."""
    m = Fine(1024, 298)
    edge = long_hull(m, 13.8, 4.0, 2.8, 3.5, blunt=0.75)
    bollards(m, edge, (-12.4, 11.6))
    anchor(m, 3.0, 2.5, 10.8, 0.9)
    for side in m.both("wall"):
        for z in (-9.6, -5.0, -0.4, 4.2):
            a, b = z - 2.05, z + 2.05
            m.solid([[(3.45, 2.8, b), (3.95, 2.8, b), (4.75, 6.3, b - 0.5), (4.45, 6.3, b - 0.5)], [(3.95, 2.8, a), (3.45, 2.8, a), (4.45, 6.3, a + 0.5), (4.75, 6.3, a + 0.5)], [(3.95, 2.8, b), (3.95, 2.8, a), (4.75, 6.3, a + 0.5), (4.75, 6.3, b - 0.5)],
                     [(3.45, 2.8, a), (3.45, 2.8, b), (4.45, 6.3, b - 0.5), (4.45, 6.3, a + 0.5)], [(4.45, 6.3, b - 0.5), (4.75, 6.3, b - 0.5), (4.75, 6.3, a + 0.5), (4.45, 6.3, a + 0.5)]], ["enamel", "enamel", "team", "enamel", "team"], bevel=0.06)
            with m.only(0, 2):
                m.box([3.05, 3.7, z], [0.9, 0.22, 0.5], "gun", bottom=True, shift=(0.6, 0))
                m.box([4.35, 5.1, z], [0.10, 0.22, 2.3], "blue_glow", bottom=True, shift=(0.02, 0))
    # The ball on its stand, with three hoops.
    m.lathe([0, 2.8, -2.6], [(2.5, 0), (2.4, 0.5), (1.5, 1.0), (1.1, 2.3), (1.55, 2.7)], ["shadow", "enamel", "enamel", "gun"], 18, cap="gun")
    m.lathe([0, 7.2, -2.6], [(1.75 * np.sin(t), -1.75 * np.cos(t)) for t in np.linspace(0.05, np.pi - 0.01, 10)], "blue_glow", 18)
    for lean in (-0.9, 0.0, 0.9):
        ringed(m, [0, 7.2, -2.6], [np.sin(lean), 0.0 if lean else 1.0, np.cos(lean) if lean else 0.0], 1.86, 0.13, "gun", 18)
    # A bridge behind it.
    a, b, c = plan(2.3, -7.2, -11.6, 0.9), plan(2.1, -7.4, -11.4, 0.9), plan(1.8, -7.8, -11.0, 0.8)
    m.slab(a, 2.8, 4.6, "enamel", high=b, bevel=0.06)
    m.slab(b, 4.6, 5.5, "enamel", high=c)
    windows(m, b, c, 4.6, 5.5)
    m.slab(plan(2.0, -7.6, -11.2, 0.9), 5.5, 5.7, "team", bottom=True, bevel=0.05)
    mast(m, 0, 5.7, -10.0, 2.4, 0.7, -0.3)
    m.lathe([0, 3.0, 7.6], [(1.55, 0), (1.5, 0.3)], "shadow", 16, cap="gun")
    turret(m, 7.6, 3.3, 1.35, 2.9, 2, 3.0, 0.12, 0.7, high=0.95)
    return m


def saltkeep():
    """Pakistan: a fort with eight corners that can swim. Round towers on the corners, a high keep, and a pair of heavy guns on top."""
    m = Fine(1024, 299)
    edge = long_hull(m, 11.6, 4.35, 2.7, 3.2, blunt=1.0, band=0.4)
    # Four broad feet for the ground.
    with m.only(0, 2):
        for side in m.both("foot"):
            for z in (-7.0, 5.5):
                m.box([3.7, 1.2, z], [1.4, 2.2, 3.0], "gun", bottom=True, bevel=0.08)
    corners = lambda r, l: [(r * 0.55, l), (r, l * 0.55), (r, -l * 0.55), (r * 0.55, -l), (-r * 0.55, -l), (-r, -l * 0.55), (-r, l * 0.55), (-r * 0.55, l)]
    m.slab(corners(4.2, 8.9), 2.7, 4.7, "concrete", "antiskid", high=corners(3.9, 8.5), bevel=0.10)
    # Teeth along the wall.
    with m.only(0, 2):
        top = corners(3.75, 8.3)
        for n in range(8):
            a, b = np.array(top[n]), np.array(top[(n + 1) % 8])
            count = max(1, int(np.linalg.norm(b - a) / 1.7))
            for k in range(count):
                x, z = a + (b - a) * (k + 0.5) / count
                m.box([x, 5.0, z], [0.62, 0.62, 0.75], "concrete", "team")
    for x in (-1, 1):
        for z in (-5.6, 5.6):
            with m.same("tower"):
                m.lathe([x * 3.35, 2.7, z], [(1.12, 0), (1.02, 2.9), (1.30, 3.1), (1.30, 3.6), (0.0, 4.9)], ["concrete", "enamel", "enamel", "team"], 14)
    m.slab(corners(2.9, 4.2), 4.7, 6.7, "concrete", "antiskid", high=corners(2.6, 3.9), bevel=0.08)
    with m.only(0, 2):
        for side in m.both("slits"):
            for z in (-1.6, 0.0, 1.6):
                m.box([2.76, 5.8, z], [0.14, 0.30, 0.9], "black", bottom=True)
        m.box([0, 5.8, 4.02], [1.8, 0.34, 0.2], "black", bottom=True)
    door(m, 2.85, 4.7, -2.7, 1.3)
    parts.aerial(m, 1.7, 6.7, -3.2, 2.6)
    parts.aerial(m, -1.7, 6.7, -3.2, 2.2)
    m.lathe([0, 6.7, 0.2], [(2.15, 0), (2.1, 0.3)], "shadow", 18, cap="gun")
    turret(m, 0.2, 7.0, 1.95, 3.9, 2, 5.4, 0.25, 1.25, high=1.45)
    return m


def hearthlight():
    """Ukraine: a power plant that swims. A round boiler house full of warm light, two wide chimneys, and a crane with a lamp."""
    m = Fine(1024, 300)
    edge = long_hull(m, 12.4, 3.75, 2.75, 3.6, blunt=0.35)
    rails(m, edge, (5.6, 8.0, 10.0, 11.6))
    bollards(m, edge, (-11.0, 7.4))
    anchor(m, 2.05, 2.7, 9.9, 0.9)
    # The hearth: a drum with a belt of windows, and a dome over it.
    m.lathe([0, 2.75, -0.6], [(3.2, 0), (3.2, 1.1), (3.0, 1.2), (3.0, 2.2), (3.25, 2.3), (3.25, 2.8), (2.6, 3.9), (1.5, 4.6), (0.6, 4.8)], ["enamel", "enamel", "hot", "enamel", "team", "team", "team", "gun"], 22, cap="hot")
    with m.only(0, 1):
        for t in np.linspace(0, 2 * np.pi, 16, endpoint=False):
            m.box([3.05 * np.sin(t), 4.45, -0.6 + 3.05 * np.cos(t)], [0.24, 1.1, 0.24], "enamel")
    # Chimneys that are narrow in the middle.
    for side in m.both("chimney"):
        m.lathe([1.75, 2.75, -7.6], [(1.60, 0), (1.30, 1.6), (1.10, 3.3), (1.15, 4.8), (1.35, 5.8), (1.2, 5.8), (1.0, 4.6)], ["concrete", "concrete", "concrete", "team", "gun", "black"], 18, cap="black")
    # Thick cables on drums: with these it feeds a base.
    with m.only(0, 2):
        for side in m.both("drum"):
            m.tube([2.2, 3.7, -4.6], [3.4, 3.7, -4.6], 0.85, "yellow", 14)
            m.tube([2.05, 3.7, -4.6], [2.2, 3.7, -4.6], 1.0, "gun", 14)
            m.tube([3.4, 3.7, -4.6], [3.55, 3.7, -4.6], 1.0, "gun", 14)
    a, b, c = plan(2.2, 6.4, 3.0, 1.0), plan(2.1, 6.2, 3.0, 1.0), plan(1.85, 5.8, 3.0, 0.9)
    m.slab(a, 2.95, 4.5, "enamel", high=b, bevel=0.06)
    m.slab(b, 4.5, 5.35, "enamel", high=c)
    windows(m, b, c, 4.5, 5.35, (5, 0, 4))
    m.slab(plan(2.0, 6.1, 3.0, 0.95), 5.35, 5.54, "team", bottom=True, bevel=0.05)
    # The arm that repairs other ships.
    m.tube([0, 3.0, 8.0], [0, 5.0, 8.0], 0.34, "gun", 10)
    m.solid(_bar([0, 4.9, 7.6], [0, 7.6, 12.4], 0.34, 0.5), "yellow", bevel=0.03)
    m.tube([0, 7.5, 12.3], [0, 5.2, 12.3], 0.04, "steel", 4, ends=False)
    m.box([0, 5.1, 12.3], [0.35, 0.4, 0.35], "gun", bottom=True)
    return m


def black_ice():
    """Russia: a blunt breaker of ice, black and heavy, with crystals that grow out of its back and pipes full of cold."""
    m = Fine(1024, 301)
    edge = hull(m, [(-13.4, 3.1, 2.9, 2.7, 1.1, 0.3), (-8.0, 4.0, 2.9, 3.5, 1.0, 0.03), (0.0, 4.2, 3.1, 3.6, 1.0, 0.0), (6.0, 3.9, 3.7, 3.0, 1.1, 0.05), (10.0, 2.7, 4.6, 1.6, 1.1, 0.35), (12.6, 1.2, 5.3, 0.5, 1.5, 1.0), (13.8, 0.25, 5.6, 0.1, 2.4, 2.0)], 0.6, near=(0, 2, 3, 4, 6))
    bollards(m, edge, (-12.0,))
    with m.only(0, 2):
        for side in m.both("ice at the bow"):
            m.sheet([[(edge(z)[0] * k + 0.12, y, z) for z in (11.6, 9.0, 6.0, 3.0)] for k, y in ((0.66, 1.1), (0.80, 1.9))], "frostwork", crease=60, coarse=(range(2), range(4)))
    rng = np.random.default_rng(5)
    # Crystals stand along the back in a crown.
    for side in m.both("crystals"):
        for n, (x, z, high) in enumerate(((2.9, 3.4, 3.0), (3.2, 1.2, 4.2), (3.3, -1.2, 5.0), (3.2, -3.6, 4.4), (2.9, -5.8, 3.2), (2.0, 4.8, 2.4), (2.2, -0.2, 3.4), (2.1, -4.8, 3.6))):
            lean = 0.34 + rng.uniform(-0.08, 0.10)
            foot, head = np.array([x, 2.9, z]), np.array([x + high * lean, 2.9 + high, z + rng.uniform(-0.6, 0.6)])
            m.tube(foot, foot + (head - foot) * 0.62, 0.52, "frostwork", 6, smooth=False, ends=False, thin=0.62)
            m.tube(foot + (head - foot) * 0.62, head, 0.62, "frostwork", 6, smooth=False, ends=False, thin=0.02)
    # The cold machine: three tanks across.
    for z in (-4.2, -1.8, 0.6):
        with m.same("tank"):
            m.tube([-2.0, 3.9, z], [2.0, 3.9, z], 0.98, "team", 14)
            with m.only(0, 2):
                m.tube([-0.3, 3.9, z], [0.3, 3.9, z], 1.05, "blue_glow", 14, ends=False)
    a, b, c = plan(2.7, -6.6, -11.8, 0.9), plan(2.5, -6.8, -11.6, 0.9), plan(2.2, -7.2, -11.2, 0.8)
    m.slab(a, 2.9, 5.4, "enamel", high=b, bevel=0.07)
    m.slab(b, 5.4, 6.4, "enamel", high=c)
    windows(m, b, c, 5.4, 6.4)
    m.slab(plan(2.5, -6.9, -11.5, 0.9), 6.4, 6.65, "team", bottom=True, bevel=0.05)
    m.lathe([0, 6.6, -10.2], [(0.85, 0), (0.75, 1.9), (0.85, 2.0), (0.65, 2.1)], ["gun", "team", "black"], 14, cap="black")
    door(m, 2.66, 2.95, -10.6)
    m.lathe([0, 3.65, 6.2], [(1.6, -0.3), (1.55, 0.3)], "shadow", 16, cap="gun")
    turret(m, 6.2, 3.95, 1.4, 3.0, 1, 3.6, 0.26, 1, high=1.15)
    with m.only(0, 2):
        m.part = 2
        for z in (8.6, 9.6, 10.6):
            m.tube([0, 4.6 + (z - 7.7) * 0.06, z], [0, 4.61 + (z - 7.7) * 0.06, z + 0.22], 0.48, "blue_glow", 12)
        m.part = 0
    return m


def _link(m, z, bow, moves, name):
    """One part of the long ship, 6.4 m long, with a round turret. The first has a pointed bow with golden eyes."""
    with m.same(name):
        m.at = np.array([0, 0, z], float)
        nose = ((1.6, 2.65, 2.75, 1.9, 1.1, 0.1), (2.9, 1.7, 3.15, 0.9, 1.5, 0.5), (4.1, 0.15, 3.7, 0.08, 2.3, 1.7)) if bow else ((1.9, 2.75, 2.7, 2.1, 1.1, 0.1), (3.1, 2.25, 2.7, 1.7, 1.25, 0.45))
        hull(m, [(-3.1, 2.25, 2.7, 1.7, 1.25, 0.45), (-1.9, 2.85, 2.7, 2.3, 1.05, 0.05), *nose], 0.62, near=range(2 + len(nose)))
        # A row of scales along the back.
        for d, wide, high in ((-2.3, 1.7, 0.55), (-1.5, 2.1, 0.75), (1.5, 1.9, 0.6)):
            m.solid([[(-wide, 2.7, d + 0.45), (wide, 2.7, d + 0.45), (wide * 0.55, 2.7 + high, d - 0.1), (-wide * 0.55, 2.7 + high, d - 0.1)], [(wide, 2.7, d - 0.45), (-wide, 2.7, d - 0.45), (-wide * 0.55, 2.7 + high, d - 0.1), (wide * 0.55, 2.7 + high, d - 0.1)],
                     [(wide, 2.7, d + 0.45), (wide, 2.7, d - 0.45), (wide * 0.55, 2.7 + high, d - 0.1)], [(-wide, 2.7, d - 0.45), (-wide, 2.7, d + 0.45), (-wide * 0.55, 2.7 + high, d - 0.1)]], "team")
        m.lathe([0, 2.7, 0], [(1.55, 0), (1.5, 0.35)], "gold", 16, cap="gun")
    turret(m, 0.0, 3.05, 1.25, 2.5, 2, 2.5, 0.13, 0.75, house=1 if moves else 0, high=1.0)
    m.at = np.zeros(3)


def ninelink():
    """China: three ships in one line, joined like a chain, with golden joints and a turret on each."""
    m = Fine(1024, 302)
    _link(m, -9.0, False, False, "rear")
    _link(m, 0.0, False, True, "middle")
    _link(m, 9.0, True, False, "front")
    for z in (-4.5, 4.5):
        with m.same("joint"):
            m.tube([0, 2.0, z - 1.7], [0, 2.0, z + 1.7], 0.42, "gun", 10)
            for d in (-0.75, 0.0, 0.75):
                ringed(m, [0, 2.0, z + d], [0, 0, 1], 0.95 - abs(d) * 0.3, 0.20, "gold", 14)
    for side in m.both("eye"):
        with m.only(0, 2):
            m.disc([1.62, 2.65, 11.9], [0.75, 0.25, 0.62], 0.30, "yellow", 10)
    a, b, c = plan(1.5, -11.2, -13.0, 0.4), plan(1.4, -11.2, -12.9, 0.4), plan(1.6, -11.0, -12.9, 0.4)
    m.slab(a, 2.7, 4.8, "enamel", high=b)
    m.slab(b, 4.8, 5.6, "enamel", high=c)
    windows(m, b, c, 4.8, 5.6)
    m.slab(plan(1.95, -10.8, -13.1, 0.5), 5.6, 5.85, "team", bottom=True, bevel=0.05)
    return m


def ninelink_part():
    """What sails on when the long ship has broken: one part, with half a joint at its end."""
    m = Fine(512, 303)
    _link(m, 0.0, True, True, "one")
    ringed(m, [0, 2.0, -3.4], [0, 0, 1], 0.85, 0.20, "gold", 12)
    m.tube([0, 2.0, -4.0], [0, 2.0, -3.0], 0.42, "gun", 10)
    return m


def noonday():
    """Egypt: a great round mirror on a broad golden ship. It turns to the enemy like a flower to the sun."""
    m = Fine(1024, 304)
    edge = long_hull(m, 12.4, 4.0, 2.7, 4.3, blunt=0.15)
    bollards(m, edge, (-11.0, 7.4))
    # Bow and stern rise like those of an old river ship.
    m.hose([(0, 4.1, 12.1), (0, 5.4, 12.7), (0, 6.6, 12.3), (0, 7.0, 11.4)], 0.30, "gold", 8)
    m.hose([(0, 2.6, -12.2), (0, 4.4, -13.0), (0, 5.8, -12.6), (0, 6.2, -11.6)], 0.30, "gold", 8)
    for z in (7.4, -10.4):
        with m.same("steps"):
            for n, w in enumerate((2.3, 1.7, 1.1)):
                m.slab([(w, z + w * 0.7), (w, z - w * 0.7), (-w, z - w * 0.7), (-w, z + w * 0.7)], 2.85 + n * 0.75, 3.6 + n * 0.75, "enamel", "team", inset=0.0, bevel=0.05)
    for side in m.both("shields"):
        with m.only(0, 2):
            for z in (-7.2, -4.4, -1.6, 1.2, 4.0):
                m.disc([edge(z)[0] + 0.03, 2.35, z], [1, -0.1, 0], 0.62, "gold", 12)
    m.lathe([0, 2.75, -1.4], [(3.1, 0), (3.1, 0.35), (2.2, 0.5), (1.5, 1.0)], ["gold", "enamel", "enamel"], 20, cap="gun")
    m.part = 1
    # A fork holds the mirror, which leans back a little.
    for side in m.both("fork"):
        m.hose([(0.8, 3.7, -1.4), (3.2, 4.3, -1.4), (3.95, 5.8, -1.4), (3.95, 7.0, -1.4)], 0.26, "gun", 8)
    m.tube([0, 3.4, -1.4], [0, 4.1, -1.4], 1.1, "enamel", 14)
    way = unit([0, 0.42, 1.0])
    up = np.array([0, way[2], -way[1]])
    centre = np.array([0, 7.0, -1.4])
    ring = lambda r, d: [centre + way * d + (np.array([1.0, 0, 0]) * np.cos(t) + up * np.sin(t)) * r for t in np.linspace(0, 2 * np.pi, 24, endpoint=False)]
    m.sheet([ring(r, d) for r, d in ((3.75, 0.55), (2.6, 0.10), (1.3, -0.18), (0.02, -0.26))], "facets", True, 60)
    m.sheet([ring(r, d) for r, d in ((0.02, -0.62), (2.2, -0.42), (3.75, 0.25))], "team", True, 60)
    m.sheet([ring(r, d) for r, d in ((3.70, 0.22), (4.05, 0.38), (3.70, 0.58))], "gold", True, 60)
    with m.only(0, 2):
        for t in np.linspace(0, 2 * np.pi, 12, endpoint=False):
            out = np.array([1.0, 0, 0]) * np.cos(t) + up * np.sin(t)
            m.tube(centre + way * 0.4 + out * 3.95, centre + way * 0.4 + out * 4.75, 0.17, "gold", 5, thin=0.02)
    m.part = 2
    for turn in (0.5, 2.6, 4.7):
        out = np.array([1.0, 0, 0]) * np.cos(turn) + up * np.sin(turn)
        m.tube(centre + way * 0.5 + out * 3.6, centre + way * 3.3, 0.06, "gold", 5, ends=False)
    m.lathe(centre + way * 3.3, [(0.40 * np.sin(t), -0.40 * np.cos(t)) for t in np.linspace(0.05, np.pi - 0.01, 7)], "hot", 10)
    m.part = 0
    return m


def night_net():
    """North Korea: a flat black wedge with hardly anything above the water, and on its stern a great drum with a net of cable."""
    m = Fine(1024, 305)
    low = [(0.12, 9.9), (2.9, 2.0), (3.2, -8.3), (-3.2, -8.3), (-2.9, 2.0), (-0.12, 9.9)]
    mid = [(0.16, 10.4), (3.4, 2.2), (3.6, -8.6), (-3.6, -8.6), (-3.4, 2.2), (-0.16, 10.4)]
    top = [(0.10, 7.6), (1.5, 1.2), (1.9, -4.2), (-1.9, -4.2), (-1.5, 1.2), (-0.10, 7.6)]
    m.slab([(x * 0.6, z * 0.9) for x, z in low], 0.1, 1.2, "red", high=low, bottom=True)
    m.slab(low, 1.2, 1.9, "gun", high=mid)
    m.slab(mid, 1.9, 2.95, "enamel", "shadow", high=[(0.10, 9.2), (2.45, 1.8), (2.8, -8.2), (-2.8, -8.2), (-2.45, 1.8), (-0.10, 9.2)])
    m.slab(top, 2.95, 4.05, "enamel", "team", high=[(0.08, 4.2), (0.75, 0.4), (1.0, -3.6), (-1.0, -3.6), (-0.75, 0.4), (-0.08, 4.2)])
    with m.only(0, 2):
        for side in m.both("slit"):
            m.face([(0.55, 3.42, 4.30), (1.18, 3.42, 1.05), (1.02, 3.66, 0.90), (0.45, 3.66, 3.75)][::1], "blue_glow")
            for z in (-6.3, -4.9):
                # Doors for the torpedoes.
                m.face([(3.30, 2.25, z + 0.55), (3.32, 2.25, z - 0.55), (3.12, 2.62, z - 0.55), (3.10, 2.62, z + 0.55)], "black")
    # The drum with the cable, in the open stern.
    m.box([0, 3.0, -6.3], [5.0, 0.14, 3.6], "black")
    m.tube([-1.9, 4.0, -6.4], [1.9, 4.0, -6.4], 1.15, "rope", 16)
    for side in m.both("drum end"):
        m.tube([1.9, 4.0, -6.4], [2.15, 4.0, -6.4], 1.5, "team", 16)
        m.box([2.35, 3.5, -6.4], [0.3, 1.3, 0.7], "gun", bevel=0.03)
        # A frame at the end of the stern, over which the snare slides.
        m.hose([(2.3, 2.9, -7.9), (2.1, 4.2, -9.0), (0, 4.5, -9.3)], 0.14, "gun", 6)
    with m.only(0, 2):
        for x in (-1.1, 0.0, 1.1):
            m.lathe([x, 3.25, -8.0], [(0.40 * np.sin(t), -0.40 * np.cos(t)) for t in np.linspace(0.05, np.pi - 0.01, 7)], "yellow", 10)
    return m


def snare():
    """A ring of floats with a cable between them, and hooks below: what the net ship leaves in the water."""
    m = Fine(512, 306)
    turns = np.linspace(0, 2 * np.pi, 8, endpoint=False)
    for t in turns:
        x, z = 3.4 * np.sin(t), 3.4 * np.cos(t)
        with m.same("float"):
            m.lathe([x, 1.25, z], [(0.52 * np.sin(a), -0.52 * np.cos(a)) for a in np.linspace(0.05, np.pi - 0.01, 7)], ["gun", "gun", "gun", "team", "team", "team"], 10)
            m.tube([x, 0.9, z], [x * 0.82, -0.9, z * 0.82], 0.08, "steel", 5)
    ringed(m, [0, 1.25, 0], [0, 1, 0], 3.4, 0.10, "rope", 24)
    for t in turns[:4]:
        m.tube([3.3 * np.sin(t), 1.2, 3.3 * np.cos(t)], [-3.3 * np.sin(t), 1.2, -3.3 * np.cos(t)], 0.07, "rope", 5, ends=False)
    m.lathe([0, 0.7, 0], [(0.75, 0), (0.95, 0.45), (0.80, 0.85), (0.35, 1.05)], ["gun", "team", "gun"], 14, cap="hot")
    return m


def _boat(m, name="boat"):
    """A small open boat for two, with a rack of rockets."""
    with m.same(name):
        m.slab([(0.05, 1.7), (0.62, 0.5), (0.66, -1.7), (-0.66, -1.7), (-0.62, 0.5), (-0.05, 1.7)], 0.0, 0.62, "enamel", "team", high=[(0.05, 2.1), (0.82, 0.6), (0.84, -1.8), (-0.84, -1.8), (-0.82, 0.6), (-0.05, 2.1)], bottom=True)
        m.box([0, 0.82, 0.0], [1.0, 0.42, 0.7], "glass", "enamel", taper=(0.8, 0.5))
        m.box([0, 0.80, -1.55], [0.7, 0.62, 0.55], "gun", bevel=0.03)
        for x in (-0.3, 0.3):
            m.tube([x, 1.05, -1.2], [x, 1.35, 0.2], 0.17, "gun", 7)
            m.disc([x, 1.352, 0.21], [0, 0.2, 1], 0.12, "red", 7)


def lenj():
    """Iran: a wide wooden mother ship with a high stern, a long slanting yard, and boats on her sides and on her ramp."""
    m = Fine(1024, 307)
    edge = hull(m, [(-11.4, 2.7, 4.3, 2.1, 1.3, 0.5), (-7.6, 3.4, 3.4, 2.8, 1.05, 0.05), (-1.0, 3.6, 2.8, 3.0, 1.0, 0.0), (5.0, 3.0, 3.1, 2.1, 1.1, 0.05), (8.8, 1.6, 3.9, 0.8, 1.5, 0.4), (10.8, 0.5, 4.8, 0.2, 2.2, 1.3), (12.2, 0.08, 5.7, 0.05, 3.4, 2.8)], 0.7, deck="wood", near=(0, 2, 3, 4, 6))
    with m.only(0, 2):
        for side in m.both("wale"):
            m.hose([(edge(z)[0] + 0.05, edge(z)[1] - 0.85, z) for z in (-11.2, -7.6, -1.0, 5.0, 8.8)], 0.13, "wood", 5)
    # The house on the high stern.
    a, b, c = plan(2.2, -6.0, -10.8, 0.5), plan(2.1, -6.1, -10.7, 0.5), plan(2.2, -5.9, -10.7, 0.5)
    m.slab(a, 3.3, 5.6, "enamel", high=b, bevel=0.06)
    m.slab(b, 5.6, 6.5, "enamel", high=c)
    windows(m, b, c, 5.6, 6.5)
    m.slab(plan(2.55, -5.4, -11.2, 0.5), 6.5, 6.75, "team", bottom=True, bevel=0.06)
    # The mast leans forward, and the long yard hangs across it.
    m.tube([0, 2.9, 0.6], [0, 10.6, 2.0], 0.22, "wood", 8, thin=0.14)
    m.hose([(0, 4.6, 8.6), (0, 8.4, 3.6), (0, 11.4, -2.2), (0, 12.6, -5.4)], 0.15, "wood", 6)
    for x in (0.04, -0.04):
        sail = [(x, 4.9, 8.0), (x, 8.3, 3.5), (x, 11.2, -2.1), (x, 7.6, -1.4), (x, 5.6, 2.8)]
        m.face(sail if x < 0 else sail[::-1], "team")
    # Two boats hang on each side, one waits on the deck.
    for side in m.both("davit"):
        for z in (-3.6, 1.4):
            m.at = np.array([3.95, 3.3, z])
            _boat(m, "hanging")
            m.at = np.zeros(3)
            with m.only(0, 2):
                for d in (-1.2, 1.2):
                    m.hose([(3.1, 2.8, z + d), (3.3, 5.0, z + d), (3.95, 5.1, z + d), (3.95, 4.0, z + d)], 0.07, "gun", 5)
    m.lathe([0, 3.15, 6.4], [(1.1, -0.2), (1.05, 0.25)], "shadow", 14, cap="gun")
    # Two racks of rockets on the fore deck.
    m.part = 1
    m.tube([0, 3.4, 6.4], [0, 4.0, 6.4], 0.45, "gun", 10)
    way = unit([0, 0.35, 1.0])
    up = np.array([0, way[2], -way[1]])
    for side in m.both("rack"):
        for x in (0.45, 0.95):
            for y in (-0.25, 0.25):
                foot = np.array([x, 4.35, 6.3]) + up * y - way * 1.1
                m.tube(foot, foot + way * 2.3, 0.22, "gun", 8)
                m.disc(foot + way * 2.31, way, 0.15, "red", 8)
    m.box([0, 4.35, 6.2], [0.45, 0.9, 1.0], "team", bottom=True, bevel=0.05)
    m.part = 0
    return m


def lenj_boat():
    """One of her boats, a little larger than the ones that hang on her."""
    m = Fine(512, 308)
    m.way = np.eye(3) * 1.35
    m.at = np.array([0, 0.75, 0])
    _boat(m, "boat")
    m.way, m.at = np.eye(3), np.zeros(3)
    with m.only(0, 2):
        parts.aerial(m, 0.6, 1.6, -1.6, 1.5)
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    beeline=beeline, ricochet=ricochet, seawall=seawall, saltkeep=saltkeep, hearthlight=hearthlight, black_ice=black_ice, ninelink=ninelink, ninelink_part=ninelink_part,
    noonday=noonday, night_net=night_net, snare=snare, lenj=lenj, lenj_boat=lenj_boat).items()}
