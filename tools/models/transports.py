"""The transports of the unions: a landing ship and a helicopter for each. From above one sees at once that they carry something:
an open deck with a ramp that stands up like a drawbridge, a wide cart with ribbed walls, a pack with straps under two rotors,
and a whale under one huge rotor. The ships lie as deep as those in ships.py."""
import numpy as np

import parts
from make_models import unit
from models.drones import foil, propeller
from models.flyers import disc_rotor, hull as body, pod
from models.ships import anchor, bollards, door, hull, mast, plan, rails, windows
from shapes import Fine


def walls(m, rows, name, bays, material="enamel", top="enamel", band=None):
    """A thick wall along each side. rows from the stern to the bow: z, x outside and inside at its foot, the same at its top, its foot and its top.
    bays: where the ribs inside stand. Each piece between them has a texture of its own, or the shade of a rib would lie on it in broad stains."""
    places = [row[0] for row in rows]
    inside = [[np.interp(z, places, [row[n] for row in rows]) for n in (0, 2, 4, 5, 6)] for z in sorted({places[0], *bays, places[-1]})]
    for side in m.both(name):
        skin = lambda pick, paint: m.sheet([pick(*row) for row in rows], paint, False, 30, coarse=(range(len(rows)), range(2)))
        if band:
            # A stripe in the colours of the side along its upper edge.
            low = lambda o, p, f, t: (p + (o - p) * band / (t - f), t - band)
            skin(lambda z, o, i, p, j, f, t: [(o, f, z), (*low(o, p, f, t), z)], material)
            skin(lambda z, o, i, p, j, f, t: [(*low(o, p, f, t), z), (p, t, z)], "team")
        else:
            skin(lambda z, o, i, p, j, f, t: [(o, f, z), (p, t, z)], material)
        skin(lambda z, o, i, p, j, f, t: [(p, t, z), (j, t, z)], top)
        for a, b in zip(inside[:-1], inside[1:]):
            m.sheet([[(j, t, z), (i, f, z)] for z, i, j, f, t in (a, b)], "shadow")
        for (z, o, i, p, j, f, t), back in ((rows[0], True), (rows[-1], False)):
            end = [(i, f, z), (o, f, z), (p, t, z), (j, t, z)]
            m.face(end[::-1] if back else end, material)


def leaf(m, foot, head, wide, thick, name):
    """One half of a ramp: a plate with ribs on the side that lies on the beach, and hazard paint along its edges. foot and head: y and z."""
    foot, head = np.array([0, *foot], float), np.array([0, *head], float)
    way = unit(head - foot)
    out = np.array([0, -way[2], way[1]])    # to the front
    long = np.linalg.norm(head - foot)
    at = lambda x, along, off: foot + np.array([x, 0, 0]) + way * along + out * off
    w = wide / 2
    p = {(i, j, k): at(i * w, j * long, k * thick / 2) for i in (-1, 1) for j in (0, 1) for k in (-1, 1)}
    m.solid([[p[-1, 0, 1], p[1, 0, 1], p[1, 1, 1], p[-1, 1, 1]], [p[1, 0, -1], p[-1, 0, -1], p[-1, 1, -1], p[1, 1, -1]], [p[1, 0, 1], p[1, 0, -1], p[1, 1, -1], p[1, 1, 1]],
             [p[-1, 0, -1], p[-1, 0, 1], p[-1, 1, 1], p[-1, 1, -1]], [p[-1, 1, 1], p[1, 1, 1], p[1, 1, -1], p[-1, 1, -1]], [p[-1, 0, -1], p[1, 0, -1], p[1, 0, 1], p[-1, 0, 1]]],
            ["enamel", "antiskid", "shadow", "shadow", "pale", "shadow"], bevel=0.04)
    with m.only(0, 2):
        for side in m.both(name + " edge"):
            for off in (-1, 1):
                # On both sides: the ramp leans back, so one sees more of its underside from above.
                q = [at(x, along, off * (thick / 2 + 0.012)) for x, along in ((w - 0.42, 0.1), (w - 0.04, 0.1), (w - 0.04, long - 0.1), (w - 0.42, long - 0.1))]
                m.face(q if off > 0 else q[::-1], "hazard")
    with m.only(0, 1):
        # Cleats, so that wheels hold on it, and ribs on the other side.
        for t in np.arange(0.45, long - 0.2, 0.48):
            m.beam(at(-w + 0.5, t, -thick / 2 - 0.02), at(w - 0.5, t, -thick / 2 - 0.02), 0.09, "gun")
        for x in np.linspace(-w + 0.75, w - 0.75, 4):
            m.beam(at(x, 0.1, thick / 2 + 0.05), at(x, long - 0.1, thick / 2 + 0.05), 0.15, "shadow")


def drawbridge():
    """A slim ship with two sharp bows. Between them the ramp stands up in two leaves, held by chains from two towers. The deck behind it is open."""
    m = Fine(1024, 611)
    edge = hull(m, [(-10.0, 3.00, 2.25, 2.75, 1.10, 0.40), (-6.0, 3.50, 2.25, 3.15, 1.00, 0.05), (0.0, 3.62, 2.25, 3.20, 1.00, 0.0), (5.0, 3.45, 2.30, 2.95, 1.05, 0.05), (8.4, 3.05, 2.35, 2.45, 1.20, 0.35)], 0.40, near=(0, 1, 2, 4))
    # The end of the hull under the ramp, and a bow on each side of it.
    m.face([(0, 0.35, 8.4), (2.45, 1.2, 8.4), (3.05, 2.35, 8.4), (-3.05, 2.35, 8.4), (-2.45, 1.2, 8.4)], "shadow")
    prow = [(4.6, 3.60, 3.20, 3.42, 3.00), (6.6, 3.52, 1.98, 3.30, 3.30), (8.4, 3.30, 2.00, 3.05, 3.42), (9.5, 2.98, 2.20, 2.80, 3.60), (10.25, 2.60, 2.50, 2.55, 3.75)]
    for side in m.both("prow"):
        # x outside and inside at the top, and where the two sides meet below.
        m.sheet([[(k, 0.40 + 0.18 * n, z - 0.10 * n), (o, h - 0.55, z), (o + 0.02, h, z)] for n, (z, o, i, k, h) in enumerate(prow)], "team", False, 30, coarse=(range(5), range(3)))
        m.sheet([[(i, h, z), (k, 0.40 + 0.18 * n, z - 0.10 * n)] for n, (z, o, i, k, h) in enumerate(prow)], "team", False, 30, coarse=(range(5), range(2)))
        m.sheet([[(o + 0.02, h, z), (i, h, z)] for z, o, i, k, h in prow], "antiskid", False, 30, coarse=(range(5), range(2)))
        z, o, i, k, h = prow[0]
        m.face([(o, h, z), (o, 2.2, z), (i, 2.2, z), (i, h, z)], "enamel")
    # The walls of the open deck are thin and lean outwards a little.
    walls(m, [(-5.6, 3.44, 3.02, 3.56, 3.10, 2.20, 3.30), (0.0, 3.60, 3.16, 3.72, 3.26, 2.20, 3.28), (3.4, 3.52, 3.08, 3.64, 3.16, 2.20, 3.28), (6.5, 3.30, 2.86, 3.42, 2.94, 2.20, 3.28)], "well wall", np.arange(-4.6, 6.0, 1.3))
    # What the deck says: here stands something. Two lanes, and rings to lash it down.
    with m.only(0, 2):
        for x in (-2.55, 0.0, 2.55):
            m.box([x, 2.315, 0.9], [0.13, 0.02, 11.6], "yellow")
        for z in (-3.4, 0.4, 4.2):
            m.box([0, 2.312, z], [4.7, 0.02, 0.10], "white_lamp")
    with m.only(0):
        for x in (-1.3, 1.3):
            for z in np.arange(-4.4, 6.6, 1.25):
                with m.same("lashing"):
                    m.lathe([x, 2.27, z], [(0.13, 0), (0.12, 0.05), (0.06, 0.05), (0.05, 0.03)], "gun", 8, cap="black")
    with m.only(0, 1):
        for side in m.both("well ribs"):
            for z in np.arange(-4.6, 6.0, 1.3):
                x = float(np.interp(z, (-5.6, 0, 6.5), (3.02, 3.16, 2.86)))
                m.box([x, 2.74, z], [0.12, 0.98, 0.12], "pale")
            # Fenders of rubber outside.
            for z in (-4.6, -2.3, 0.0, 2.3, 4.6):
                x = float(np.interp(z, (-5.6, 0, 6.5), (3.62, 3.76, 3.44)))
                m.tube([x, 2.35, z], [x + 0.03, 3.05, z], 0.13, "rubber", 8)
    # The ramp, its two towers and the chains.
    leaf(m, (2.30, 8.75), (5.05, 8.05), 3.90, 0.26, "lower leaf")
    leaf(m, (5.10, 8.00), (7.35, 6.55), 3.60, 0.22, "upper leaf")
    with m.only(0, 2):
        m.tube([-2.0, 5.06, 8.03], [2.0, 5.06, 8.03], 0.17, "gun", 8)
        m.tube([-2.1, 2.30, 8.72], [2.1, 2.30, 8.72], 0.20, "gun", 8)
    for side in m.both("tower"):
        m.box([2.62, 4.55, 7.05], [0.92, 4.60, 1.30], "enamel", taper=(0.82, 0.76), bevel=0.05)
        m.box([2.62, 7.02, 7.05], [1.06, 0.44, 1.30], "team", bevel=0.05, bottom=True)
        with m.only(0, 2):
            m.tube([2.40, 7.42, 7.05], [2.80, 7.42, 7.05], 0.34, "gun", 12)
            m.hose([(2.30, 7.52, 7.0), (1.88, 7.28, 6.62)], 0.055, "steel", 5)
            m.hose([(2.30, 7.30, 7.25), (2.02, 5.00, 8.15)], 0.055, "steel", 5)
        with m.only(0, 1):
            m.box([3.05, 4.2, 7.05], [0.10, 2.8, 0.34], "shadow", bevel=0.02)
            parts.lamp(m, 2.62, 6.50, 7.66, 0.15, "ramp lamp")
    # The raised stern with the engines, and the bridge on its right side.
    low = [(3.42, -5.5), (2.92, -9.9), (-2.92, -9.9), (-3.42, -5.5)]
    m.slab(low, 2.20, 3.35, "enamel", "antiskid", bevel=0.06)
    a, b, c = ([(x + 1.62, z) for x, z in plan(*size)] for size in ((1.42, -5.7, -9.1, 0.9), (1.32, -5.95, -8.9, 0.9), (1.16, -6.55, -8.6, 0.8)))
    m.slab(a, 3.35, 4.75, "enamel", high=b, bevel=0.05)
    m.slab(b, 4.75, 5.65, "enamel", high=c)
    windows(m, b, c, 4.75, 5.65)
    m.slab([(x + 1.62, z) for x, z in plan(1.28, -6.4, -8.75, 0.8)], 5.65, 5.85, "team", bottom=True, bevel=0.05)
    mast(m, 1.62, 5.85, -7.9, 2.1, 0.5, -0.5)
    with m.only(0, 2):
        m.lathe([1.62, 5.85, -7.0], [(0.36, 0), (0.40, 0.12), (0.28, 0.32), (0.0, 0.40)], "pale", 12)
    parts.aerial(m, 2.5, 5.82, -8.4, 1.7)
    # On the left: two flat outlets and a boat of rubber.
    for z in (-6.7, -8.3):
        with m.same("outlet"):
            m.box([-1.75, 3.62, z], [1.75, 0.54, 1.15], "shadow", "grille", bevel=0.05, taper=(0.86, 0.80), shift=(0, -0.10))
    with m.only(0, 2):
        for x in (-1.4, 1.4):
            m.tube([x, 1.35, -9.95], [x, 1.35, -10.30], 0.46, "gun", 12)
            m.disc([x, 1.35, -10.31], [0, 0, -1], 0.36, "black", 12)
    rails(m, edge, (-9.8, -8.4, -7.0, -5.7), 1.75)
    bollards(m, lambda z: (edge(z)[0], 3.35), (-9.4,))
    return m


def oxcart():
    """A cart for the sea: wide and flat, with ribbed walls as high as a house, two thick funnels, and a bow of two doors."""
    m = Fine(1024, 612)
    edge = hull(m, [(-11.3, 3.70, 2.15, 3.40, 1.00, 0.30), (-9.5, 4.10, 2.15, 3.85, 0.95, 0.0), (0.0, 4.15, 2.15, 3.90, 0.95, 0.0), (7.6, 4.10, 2.15, 3.80, 0.95, 0.05), (9.6, 3.40, 2.15, 3.00, 1.05, 0.30), (10.9, 1.80, 2.15, 1.50, 1.25, 0.70), (11.3, 0.60, 2.15, 0.45, 1.50, 1.05)], 0.40, near=(0, 1, 3, 4, 5, 6))
    m.face([(0.45, 1.5, 11.3), (0.60, 2.15, 11.3), (-0.60, 2.15, 11.3), (-0.45, 1.5, 11.3)], "enamel")
    # The walls lean outwards like those of a cart.
    rows = [(-6.4, 4.02, 3.30, 4.28, 3.62, 2.10, 4.85), (0.0, 4.02, 3.30, 4.28, 3.62, 2.10, 4.85), (7.6, 4.02, 3.30, 4.28, 3.62, 2.10, 4.85)]
    walls(m, rows, "cart wall", np.arange(-6.0, 7.4, 1.62), "enamel", "team", 0.62)
    for side in m.both("cart ribs"):
        for z in np.arange(-6.0, 7.4, 1.62):
            # Posts outside. They stand higher than the wall.
            foot, head = np.array([4.14, 1.75, z]), np.array([4.42, 5.35, z])
            q = {(i, j, k): (foot, head)[j] + np.array([i * 0.15, 0, k * 0.19]) for i in (-1, 1) for j in (0, 1) for k in (-1, 1)}
            m.solid([[q[1, 0, 1], q[1, 0, -1], q[1, 1, -1], q[1, 1, 1]], [q[-1, 0, 1], q[1, 0, 1], q[1, 1, 1], q[-1, 1, 1]], [q[1, 0, -1], q[-1, 0, -1], q[-1, 1, -1], q[1, 1, -1]],
                     [q[-1, 0, -1], q[-1, 0, 1], q[-1, 1, 1], q[-1, 1, -1]], [q[-1, 1, 1], q[1, 1, 1], q[1, 1, -1], q[-1, 1, -1]]], "shadow", bevel=0.03)
            with m.only(0, 1):
                m.box([3.42, 3.45, z], [0.16, 2.5, 0.22], "pale")
        with m.only(0, 1):
            for y in (2.75, 3.65):
                x = 4.05 + 0.26 * (y - 2.1) / 2.75
                m.box([x + 0.05, y, 0.6], [0.14, 0.14, 13.8], "pale", bottom=True)
    # The floor: planks between two iron tracks.
    with m.only(0, 2):
        for z in np.arange(-5.2, 9.0, 1.62):
            m.box([0, 2.17, z - 0.81], [6.3, 0.05, 1.62], "wood")
        for side in m.both("iron track"):
            for z in np.arange(-5.2, 9.0, 1.62):
                m.box([1.35, 2.21, z - 0.81], [0.62, 0.05, 1.62], "steel")
                m.box([3.02, 2.22, z - 0.81], [0.28, 0.05, 1.62], "hazard")
    with m.only(0, 1):
        for z in np.arange(-5.2, 9.0, 1.62):
            m.box([0, 2.235, z], [5.6, 0.05, 0.14], "gun")
    # The doors: thick shells that meet in the middle and leave a gap.
    for side in m.both("clam door"):
        outer = [(4.22, 7.7), (4.10, 8.9), (3.45, 10.1), (2.20, 11.1), (0.12, 11.65)]
        inner = [(3.62, 7.7), (3.50, 8.7), (2.98, 9.65), (1.95, 10.5), (0.12, 10.95)]
        lean = lambda p, h: (p[0] * (1 + 0.012 * h), p[1] + 0.05 * h * (p[1] - 7.7) / 4)
        put = lambda p, y: (lean(p, y - 2)[0], y, lean(p, y - 2)[1])
        for low, high, paint in ((1.55, 3.95, "enamel"), (3.95, 4.95, "team")):
            m.sheet([[put(p, y) for p in outer[::-1]] for y in (low, high)], paint, False, 30, coarse=(range(2), (0, 1, 2, 4)))
        m.sheet([[put(p, y) for p in inner] for y in (2.1, 4.95)], "shadow", False, 30, coarse=(range(2), (0, 2, 3, 4)))
        m.sheet([[put(o, 4.95), put(i, 4.95)] for o, i in zip(outer, inner)], "pale", False, 30, coarse=((0, 2, 3, 4), range(2)))
        m.face([put(outer[-1], 1.55), put(inner[-1], 1.55), put(inner[-1], 4.95), put(outer[-1], 4.95)][::-1], "hazard")
        # Thick ribs across, and the hinge.
        with m.only(0, 2):
            for y in (2.55, 3.80):
                m.hose([np.array(put(p, y)) + np.array([0.03, 0, 0.05]) for p in outer], 0.13, "shadow", 5)
            m.tube([4.28, 1.8, 7.75], [4.40, 5.15, 7.75], 0.26, "gun", 10)
    # The stern: a high deck, the armoured wheelhouse in the middle, and a funnel on each side.
    m.slab([(4.02, -6.4), (4.02, -9.5), (3.62, -11.2), (-3.62, -11.2), (-4.02, -9.5), (-4.02, -6.4)], 2.10, 3.75, "enamel", "antiskid", bevel=0.07)
    a, b, c = plan(1.75, -6.5, -10.4, 0.7, 0.7), plan(1.62, -6.7, -10.2, 0.7, 0.7), plan(1.36, -7.1, -9.9, 0.6, 0.7)
    m.slab(a, 3.75, 5.80, "enamel", high=b, bevel=0.08)
    m.slab(b, 5.80, 6.70, "enamel", high=c, bevel=0.05)
    windows(m, b, c, 5.93, 6.50, (5, 0, 4, 1, 3), "black", 0.14)
    m.slab(plan(1.55, -6.8, -10.05, 0.7, 0.7), 6.70, 6.95, "team", bottom=True, bevel=0.06)
    with m.only(0, 1):
        parts.hatch(m, 0.55, 6.95, -9.0, 0.38, "wheelhouse hatch")
        m.box([0, 7.08, -7.35], [1.1, 0.26, 0.22], "white_lamp", "gun", bevel=0.03)
    mast(m, -0.55, 6.95, -9.2, 2.2, 0.6, -0.2)
    door(m, 1.76, 3.8, -9.4, 1.6)
    for side in m.both("cart funnel"):
        ring = lambda y, r, n=14: [(2.92 + a, y, -8.9 - (y - 3.7) * 0.10 + b) for a, b in parts.ring(n, r)]
        m.sheet([ring(3.7, 1.02), ring(4.1, 0.92), ring(5.9, 0.86)], "enamel", True)
        m.sheet([ring(5.9, 0.88), ring(6.6, 0.88)], "team", True)
        m.sheet([ring(6.6, 0.88), ring(6.75, 1.00), ring(6.98, 1.00), ring(6.98, 0.74)], "pale", True, 30)
        m.face(ring(6.94, 0.80), "black", coarse=list(range(0, 14, 2)))
        with m.only(0, 1):
            m.box([2.92, 4.0, -10.45], [1.2, 0.5, 0.9], "pale", "grille", bevel=0.05)
    with m.only(0, 2):
        for side in m.both("screw house"):
            m.box([2.2, 1.6, -11.45], [1.5, 1.0, 0.5], "gun", bevel=0.05, bottom=True)
    rails(m, lambda z: (float(np.interp(z, (-11.2, -9.5), (3.62, 4.02))), 3.75), (-11.1, -9.5, -8.0, -6.6))
    anchor(m, 3.98, 2.9, 9.35, 0.9)
    return m


def haversack():
    """A slim helicopter with a rotor at each end. It carries a huge pack of canvas, lashed to its belly and sides with straps over its back."""
    m = Fine(1024, 613)
    body(m, [(-6.9, 0.72, 0.34, 0.52), (-6.0, 0.58, 0.68, 0.88), (-4.2, 0.42, 0.84, 0.98), (0.0, 0.40, 0.88, 0.98), (4.0, 0.36, 0.88, 0.98), (5.6, 0.18, 0.82, 0.84), (6.5, -0.02, 0.58, 0.56), (7.0, -0.14, 0.26, 0.24)], "enamel", 20, 2.9)
    body(m, [(4.95, 0.62, 0.60, 0.40), (5.5, 0.60, 0.78, 0.56), (6.1, 0.38, 0.66, 0.52), (6.65, 0.12, 0.40, 0.34), (6.9, 0.0, 0.18, 0.16)], "glass", 14)
    # The pack: soft and full, wider than the body, with a pocket on each side.
    for first, last, count in ((0, 0, 28), (1, 2, 18), (3, 3, 10)):
        with m.only(first, last), m.same("pack"):
            m.loft([parts.section(parts.oval(w, h, count, 3.2), z, 0, y) for z, y, w, h in ((-3.35, -0.45, 1.15, 0.55), (-3.05, -0.50, 1.62, 0.92), (-1.7, -0.52, 1.80, 1.06), (-0.9, -0.50, 1.70, 1.00), (0.0, -0.52, 1.84, 1.08), (0.9, -0.50, 1.70, 1.00), (1.7, -0.52, 1.80, 1.06), (3.05, -0.50, 1.62, 0.92), (3.35, -0.45, 1.15, 0.55))], "canvas", crease=60)
    for side in m.both("pockets"):
        for z in (-1.75, 1.75):
            m.box([1.92, -0.55, z], [0.62, 1.05, 1.30], "canvas", bevel=0.12, bottom=True)
            m.box([1.95, 0.02, z], [0.74, 0.22, 1.42], "canvas", bevel=0.09, bottom=True)
            with m.only(0, 2):
                m.box([2.27, -0.30, z], [0.06, 0.62, 0.20], "gun")
                m.box([2.31, -0.42, z], [0.04, 0.20, 0.28], "brass")
    # The straps go over the back.
    for z in (-2.55, -0.9, 0.9, 2.55):
        with m.only(0, 2):
            m.sheet([[(x, y, z - 0.15), (x, y, z + 0.15)] for x, y in ((-1.86, -0.60), (-1.80, 0.10), (-1.50, 0.62), (-0.86, 1.22), (-0.50, 1.44), (0.50, 1.44), (0.86, 1.22), (1.50, 0.62), (1.80, 0.10), (1.86, -0.60))], "yellow", False, 60, coarse=((0, 1, 3, 4, 5, 6, 8, 9), range(2)))
            m.box([0, 1.47, z], [0.34, 0.07, 0.42], "gun", bevel=0.02)
    # The front mast, and the tall pylon at the back with the two engines.
    m.box([0, 1.45, 4.55], [0.95, 0.75, 1.9], "team", bevel=0.10, taper=(0.55, 0.55))
    m.tube([0, 1.7, 4.55], [0, 2.12, 4.55], 0.15, "gun", 8)
    foil(m, [([0, 0.9, -3.4], [0, 0.9, -7.0], 0.48), ([0, 2.0, -4.0], [0, 2.0, -6.9], 0.40), ([0, 2.95, -4.5], [0, 2.95, -6.5], 0.30)], "team")
    m.tube([0, 2.9, -5.4], [0, 3.32, -5.4], 0.15, "gun", 8)
    for side in m.both("engine side"):
        pod(m, 0.92, 1.42, [(-6.5, 0.26), (-6.1, 0.38), (-4.6, 0.40), (-4.1, 0.30)], "shadow", 12, "engine")
        m.disc([0.92, 1.42, -6.52], [0, 0, -1], 0.22, "hot", 8)
        m.disc([0.92, 1.42, -4.08], [0, 0, 1], 0.25, "black", 8)
        with m.only(0, 2):
            # Four wheels, and round windows in front of the pack.
            for z in (3.9, -4.4):
                m.tube([0.70, -0.40, z], [1.15, -1.25, z], 0.10, "gun", 6)
                m.tube([1.02, -1.38, z], [1.38, -1.38, z], 0.38, "rubber", 12)
            for z in (4.15, 3.55):
                m.disc([0.885, 0.48, z], [1, 0, 0], 0.20, "glass", 10)
        m.box([0.90, 0.02, 0.5], [0.05, 0.34, 8.4], "team")
    m.face([(-0.55, 0.05, -6.62), (0.55, 0.05, -6.62), (0.34, 1.0, -6.93), (-0.34, 1.0, -6.93)][::-1], "shadow")
    # The blades mesh: the one at the back is higher.
    disc_rotor(m, [0, 2.12, 4.55], 5.1, 3, 0.62, 8, 1, "front rotor")
    disc_rotor(m, [0, 3.32, -5.4], 5.1, 3, 0.62, 9, -1, "back rotor")
    return m


def humpback():
    """A whale that flies: a fat body with a pale belly in folds, short fins, a hump, and on it one huge rotor. It takes its load in through two shells at the back."""
    m = Fine(1024, 614)
    shape = [(-4.6, 0.55, 0.55, 0.60), (-3.8, 0.22, 1.35, 1.35), (-2.4, 0.02, 1.90, 1.82), (0.2, -0.05, 2.08, 2.00), (3.2, -0.08, 2.04, 1.95), (5.6, -0.15, 1.86, 1.70), (7.2, -0.30, 1.42, 1.22), (8.1, -0.42, 0.88, 0.74), (8.5, -0.46, 0.40, 0.32), (8.62, -0.47, 0.06, 0.05)]
    body(m, shape, "enamel", 22, 2.5)
    # The boom, and a fluke at its end.
    body(m, [(-8.5, 1.55, 0.16, 0.22), (-6.6, 1.42, 0.30, 0.38), (-4.6, 1.20, 0.52, 0.60), (-2.6, 0.95, 0.90, 0.85), (-1.0, 0.85, 1.00, 0.80)], "enamel", 14, name="boom")
    # The lower jaw, paler than the back and a little longer, with folds along the throat.
    jaw = [(-0.8, -1.20, 1.30, 0.70), (0.6, -1.12, 1.82, 1.02), (3.2, -1.12, 1.98, 1.08), (5.6, -1.06, 1.88, 0.98), (7.2, -0.98, 1.52, 0.74), (8.2, -0.92, 1.02, 0.46), (8.72, -0.88, 0.46, 0.22), (8.86, -0.87, 0.08, 0.05)]
    body(m, jaw, "shadow", 20, 2.6, name="jaw")
    with m.only(0, 1):
        for side in m.both("folds"):
            for a in (0.12, 0.38, 0.66, 0.98):
                ways = [np.array([np.sin(a) ** 0.77, -np.cos(a) ** 0.77]) for _ in jaw]
                m.hose([(w * v[0], y + h * v[1], z) for v, (z, y, w, h) in zip(ways, jaw[1:-1])], 0.07, "pale", 5)
    # The windows of the cabin.
    body(m, [(5.7, 0.95, 0.90, 0.40), (6.3, 0.80, 1.22, 0.56), (7.0, 0.45, 1.12, 0.52), (7.65, 0.10, 0.80, 0.40), (8.05, -0.10, 0.45, 0.24)], "glass", 14, 2.8, name="cabin glass")
    # The hump with its engines.
    body(m, [(-3.2, 1.55, 0.40, 0.30), (-2.2, 1.95, 0.85, 0.62), (-0.4, 2.15, 1.10, 0.85), (1.2, 2.05, 1.05, 0.78), (2.4, 1.75, 0.80, 0.50), (3.1, 1.50, 0.45, 0.25)], "team", 16, name="hump")
    m.tube([0, 2.8, -0.2], [0, 3.50, -0.2], 0.26, "gun", 10)
    for side in m.both("whale side"):
        pod(m, 0.95, 2.05, [(-1.6, 0.26), (-1.1, 0.42), (1.6, 0.44), (2.25, 0.38)], "shadow", 12, "engine")
        m.disc([0.95, 2.05, 2.27], [0, 0, 1], 0.32, "black", 10)
        m.disc([0.95, 2.05, -1.62], [0, 0, -1], 0.22, "hot", 8)
        # Short wings like the fins of a whale.
        foil(m, [([1.8, -0.10, 2.3], [1.8, -0.10, 0.1], 0.26), ([3.1, -0.28, 1.7], [3.1, -0.28, -0.2], 0.20), ([4.3, -0.55, 0.6], [4.3, -0.55, -0.7], 0.08)], "team")
        # The fluke.
        foil(m, [([0.1, 1.55, -6.9], [0.1, 1.55, -8.3], 0.12), ([1.4, 1.68, -7.4], [1.4, 1.68, -8.6], 0.09), ([2.5, 1.80, -8.3], [2.5, 1.80, -8.9], 0.04)], "team")
        # The shells at the back, with a dark gap between them.
        with m.only(0, 2):
            m.hose([(0.0 + 0.05, 1.05, -4.55), (0.06, 0.0, -4.62), (0.06, -0.85, -4.0), (0.06, -1.62, -3.0)], 0.10, "black", 5)
            m.hose([(1.05, 1.35, -3.3), (1.72, 0.5, -3.05), (1.72, -0.4, -2.95), (1.15, -1.42, -2.85), (0.1, -1.80, -2.75)], 0.07, "gun", 5)
            for y in (0.55, -0.55):
                m.box([1.62, y, -3.05], [0.30, 0.26, 0.40], "gun", bevel=0.04)
            # Round windows and a door.
            for z in (4.4, 3.5, 2.6, -0.6, -1.5):
                m.disc([float(np.interp(z, [r[0] for r in shape], [r[2] for r in shape])) + 0.0, 0.42, z], [1, 0.12, 0], 0.22, "glass", 10)
            # Wheels on short legs.
            for z in (-1.6, -0.6):
                m.tube([1.62, -2.12, z], [2.10, -2.12, z], 0.46, "rubber", 12)
            m.tube([1.35, -1.35, -1.1], [1.85, -2.05, -1.1], 0.20, "gun", 6)
    with m.only(0, 2):
        for side in m.both("nose wheel"):
            m.tube([0.10, -2.18, 5.4], [0.42, -2.18, 5.4], 0.40, "rubber", 12)
        m.tube([0, -1.5, 5.3], [0, -2.18, 5.4], 0.15, "gun", 6)
    # The fin, and a small rotor in a ring on its left side.
    foil(m, [([0, 1.5, -6.6], [0, 1.5, -8.5], 0.14), ([0, 2.6, -7.5], [0, 2.6, -8.9], 0.11), ([0, 3.4, -8.1], [0, 3.4, -9.0], 0.06)], "team")
    m.tube([-0.35, 2.75, -8.25], [0.05, 2.75, -8.25], 0.14, "gun", 8)
    propeller(m, [-0.36, 2.75, -8.25], [-1, 0, 0], 1.25, 5, 0.34, "tail rotor", 1, "blade", 0.10)
    disc_rotor(m, [0, 3.50, -0.2], 7.6, 7, 0.62, 8, 1, "great rotor")
    with m.only(0, 2):
        m.lathe([0, 3.36, -0.2], [(0.62, 0), (0.70, 0.12), (0.50, 0.30), (0.0, 0.42)], "gun", 14)
    return m


MODELS = {"drawbridge": (drawbridge, "units"), "oxcart": (oxcart, "units"), "haversack": (haversack, "units"), "humpback": (humpback, "units")}
