"""Ships and boats."""
import numpy as np

import details as d
import model_parts as parts
from kit import Forge
from wheels import window


def rail(m, points, high=0.75, name="rail", wires=2, step=1.2):
    """A railing along the edge of a deck. From far away nothing of it is left."""
    points, posts = np.asarray(points, float), []
    for a, b in zip(points[:-1], points[1:]):
        count = max(1, int(round(np.linalg.norm(b - a) / step)))
        posts += [a + (b - a) * t / count for t in range(count)]
    posts.append(points[-1])
    with m.only(0, 1), m.thin():
        for k in range(1, wires + 1):
            for a, b in zip(points[:-1], points[1:]):
                m.tube(a + [0, high * k / wires, 0], b + [0, high * k / wires, 0], 0.022, "steel", 4, ends=False)
        for p in posts:
            m.tube(p, p + [0, high, 0], 0.028, "steel", 4, ends=False)


def quad(outline, high, k, y0, y1):
    """One wall of a slab(outline, y0, y1, high=high): its corners low left, low right, high right, high left."""
    a, b = k, (k + 1) % len(outline)
    return [[outline[a][0], y0, outline[a][1]], [outline[b][0], y0, outline[b][1]], [high[b][0], y1, high[b][1]], [high[a][0], y1, high[a][1]]]


def porthole(m, at, way, radius=0.20, paint="glass"):
    at, way = np.asarray(at, float), np.asarray(way, float)
    with m.only(0, 1):
        m.tube(at - way * 0.02, at + way * 0.05, radius * 1.3, "gun", 12)
        m.disc(at + way * 0.052, way, radius, paint, 12)


def door(m, wall, a, b=(0.04, 0.80)):
    """A steel door with its wheel and six clamps."""
    with m.only(0, 1):
        top = d.plate(m, wall, a, b, 0.05, "pale", 0.02)
    normal = np.cross(top[1] - top[0], top[3] - top[0])
    normal /= np.linalg.norm(normal)
    middle = np.mean(top, 0)
    with m.baked():
        m.hose([middle + normal * 0.05 + 0.14 * (np.array([0, 1.0, 0]) * np.sin(t) + np.cross([0, 1.0, 0], normal) * np.cos(t)) for t in np.linspace(0, 2 * np.pi, 13)], 0.02, "gun")
        for k in (0.15, 0.5, 0.85):
            for p, q in ((top[0], top[3]), (top[1], top[2])):
                m.box(p + (q - p) * k, [0.09, 0.05, 0.09], "gun")


def lamplighter():
    """NATO's frigate: a high bow, a wheelhouse with a broad view, and a lantern like a lighthouse behind it. A gun in front, missiles beside the funnel, a landing deck behind."""
    import naval as sea    # the words of the newer ships: naval.py takes the rail and the doors from here
    m = Forge(1024, 71)
    m.lighter = True
    m.dusty = False
    zs = np.array([-12.4, -10.5, -7.5, -4, 0, 3.5, 6.5, 9.0, 10.9, 12.0, 12.7])
    at_deck = np.array([2.95, 3.20, 3.42, 3.52, 3.55, 3.45, 3.05, 2.25, 1.32, 0.62, 0.05])
    at_sea = np.array([2.55, 2.85, 3.10, 3.20, 3.20, 2.95, 2.25, 1.35, 0.60, 0.18, 0.02])
    sheer = np.interp(zs, [-12.4, -2, 4, 12.7], [2.45, 2.55, 2.85, 3.75])
    lean = lambda y, z: z if z < 11 else z - (3.75 - y) * 0.42 * (z - 11) / 1.7     # the bow leans forward
    deck = lambda z: float(np.interp(z, zs, sheer))
    wide = lambda z: float(np.interp(z, zs, at_deck))
    order = range(len(zs))[::-1]
    for _ in m.both("hull"):
        skin = lambda share, y: [[at_sea[k] * (1 - share) + at_deck[k] * share, y(k), lean(y(k), zs[k])] for k in order]
        m.sheet([[[at_sea[k] * 0.55, 0.0, lean(0.0, zs[k])] for k in order], skin(0, lambda k: 1.22)], "keelred", crease=60)
        m.sheet([skin(0, lambda k: 1.22), skin(0.06, lambda k: 1.42)], "gun", crease=60)
        m.sheet([skin(0.06, lambda k: 1.42), skin(0.55, lambda k: (1.42 + sheer[k]) / 2), skin(1, lambda k: sheer[k])], "enamel", crease=60)
        # A strake along the side, the bulwark of the bow, plates, scuppers and portholes.
        with m.only(0, 2):
            m.sheet([[[at_deck[k] + 0.09, sheer[k] - 0.18, zs[k]] for k in order if zs[k] < 11.5], [[at_deck[k] + 0.09, sheer[k] + 0.02, zs[k]] for k in order if zs[k] < 11.5]], "team", crease=60)
            m.sheet([[[at_deck[k] + 0.09, sheer[k] + 0.02, zs[k]] for k in order if zs[k] < 11.5], [[at_deck[k] - 0.14, sheer[k] + 0.02, zs[k]] for k in order if zs[k] < 11.5]], "team", crease=60)
        bow = [k for k in order if zs[k] >= 6.5]
        m.sheet([[[at_deck[k], sheer[k] + 0.02, zs[k]] for k in bow], [[at_deck[k] + 0.06, sheer[k] + 0.62, zs[k] + (0.10 if zs[k] > 12 else 0)] for k in bow]], "enamel", crease=60)
        m.sheet([[[at_deck[k] + 0.06, sheer[k] + 0.62, zs[k] + (0.10 if zs[k] > 12 else 0)] for k in bow], [[max(0.0, at_deck[k] - 0.10), sheer[k] + 0.62, zs[k]] for k in bow]], "gun", crease=60)
        m.sheet([[[max(0.0, at_deck[k] - 0.10), sheer[k] + 0.62, zs[k]] for k in bow], [[max(0.0, at_deck[k] - 0.10), sheer[k] + 0.02, zs[k]] for k in bow]], "pale", crease=60)
        for z in (-9.6, -6.4, -3.0, 0.6, 4.2, 7.4):
            w0, w1 = float(np.interp(z, zs, at_sea)), wide(z)
            m.gap([[w0 + (w1 - w0) * 0.06 + 0.01, 1.45, z], [w0 + (w1 - w0) * 0.55 + 0.01, (1.42 + deck(z)) / 2, z], [w1 + 0.01, deck(z) - 0.2, z]], [1, 0.1, 0], 0.03, "seam")
        for z in (-8.4, -5.2, -1.6, 2.2):
            w = float(np.interp(z, zs, at_sea)) * 0.45 + wide(z) * 0.55
            porthole(m, [w + 0.01, (1.42 + deck(z)) / 2 + 0.05, z], [0.98, -0.18, 0], 0.17, "warmlamp")
            sea.spot(m, np.array([w + 0.01, (1.42 + deck(z)) / 2 + 0.05, z]), np.array([0.98, -0.18, 0]), 0.17, "warmlamp")
        rail(m, [[wide(z) - 0.12, deck(z) + 0.02, z] for z in (6.3, 3.5, 0, -4, -7.5, -10.5, -12.25)])
        # The anchor in its pocket.
        with m.only(0, 2):
            m.box([1.52, 2.72, 10.15], [0.30, 0.62, 0.62], "gun", bevel=0.04)
        with m.baked():
            m.tube([1.70, 2.50, 10.2], [1.72, 3.0, 10.2], 0.06, "steel")
            m.box([1.72, 2.52, 10.2], [0.08, 0.12, 0.5], "steel")
    # The stern and the decks.
    m.face([[-2.55, 1.22, -12.4], [2.55, 1.22, -12.4], [2.95, 2.45, -12.4], [-2.95, 2.45, -12.4]][::-1], "enamel")
    m.face([[-1.4, 0, -12.4], [1.4, 0, -12.4], [2.55, 1.22, -12.4], [-2.55, 1.22, -12.4]][::-1], "red")
    m.write("LAMPLIGHTER", [0, 1.95, -12.42], [0, 0, -1], [0, 1, 0], 0.36)
    for side in (-1, 1):
        # Letters on a plate of their own: both sides of the hull share a picture, and one of them would be mirrored.
        along = [8.7, 7.75, 6.8, 6.5, 6.1][::side]
        spot = lambda z, f: [side * (float(np.interp(z, zs, at_sea)) * (1 - f) + wide(z) * f + 0.08), 1.42 + (deck(z) - 1.42) * f, z]
        p = [[spot(z, f) for z in along] for f in (0.10, 0.55, 0.62)]
        with m.only(0, 2):
            m.sheet(p, "signplate", crease=60, coarse=(range(3), range(5)))
        m.write("F31", np.mean(np.array(p).reshape(-1, 3), 0), [side * 0.9, -0.1, 0.4], [0, 1, 0], 0.72, depth=0.5)
        m.marks[-1]["on"] = "sign"
    rows = [k for k in range(len(zs))]
    m.sheet([[[a * (at_deck[k] - 0.02), sheer[k] + 0.05 * (1 - abs(a)), zs[k]] for k in rows] for a in (-1, -0.72, 0, 0.72, 1)], "slate", crease=60, coarse=(range(5), range(len(zs))))
    # The landing deck: a ring with its letter, nets at the sides, eyes to tie something down.
    pad = Image_ring()
    m.write(pad, [0, 2.6, -9.6], [0, 1, 0], [0, 0, 1], 4.6, (0.97, 0.97, 0.97), 1.0)
    m.marks[-1]["whole"] = True
    m.bolts([[x, deck(z) + 0.05, z] for x in (-2.2, -1.1, 0, 1.1, 2.2) for z in (-11.8, -10.7, -8.5, -7.4)], [0, 1, 0], 0.05, "steel")
    # The house: one long deck, the wheelhouse on it.
    low = [(1.10, 4.45), (2.55, 3.15), (2.70, -5.9), (-2.70, -5.9), (-2.55, 3.15), (-1.10, 4.45)]
    low_top = [(1.00, 4.10), (2.40, 2.95), (2.52, -5.8), (-2.52, -5.8), (-2.40, 2.95), (-1.00, 4.10)]
    m.slab(low, 2.45, 4.60, "enamel", "slate", high=low_top, bevel=0.06)
    up = [(1.15, 3.40), (2.35, 2.25), (2.35, -1.4), (-2.35, -1.4), (-2.35, 2.25), (-1.15, 3.40)]
    up_top = [(1.30, 3.72), (2.52, 2.45), (2.45, -1.5), (-2.45, -1.5), (-2.52, 2.45), (-1.30, 3.72)]
    m.slab(up, 4.60, 6.35, "enamel", high=up_top, bevel=0.05)
    walls = [quad(up, up_top, k, 4.60, 6.35) for k in range(6)]
    # Windows all around, as one dark band with frames between them.
    for k, count in ((5, 4), (0, 3), (4, 3), (1, 4), (3, 4)):
        span = (0.05, 0.95) if k in (5, 0, 4) else ((0.03, 0.62) if k == 1 else (0.38, 0.97))
        m.face([d.on(walls[k], x, y, 0.015) for x, y in ((span[0], 0.47), (span[1], 0.47), (span[1], 0.86), (span[0], 0.86))], "litpane")
        with m.only(0, 1):
            for n in range(count + 1):
                x = span[0] + (span[1] - span[0]) * n / count
                m.tube(d.on(walls[k], x, 0.45, 0.02), d.on(walls[k], x, 0.88, 0.02), 0.05, "enamel", 5, ends=False)
        with m.baked():
            for y in (0.46, 0.87):
                m.tube(d.on(walls[k], span[0], y, 0.02), d.on(walls[k], span[1], y, 0.02), 0.045, "enamel", 6)
    roof = [(1.42, 3.95), (2.72, 2.60), (2.65, -1.75), (-2.65, -1.75), (-2.72, 2.60), (-1.42, 3.95)]
    m.slab(roof, 6.35, 6.58, "team", inset=0.02, bevel=0.05, bottom=True)
    m.gap([[-2.5, 6.59, 0.4], [2.5, 6.59, 0.4]], [0, 1, 0], 0.05)
    m.gap([[0, 6.59, 3.7], [0, 6.59, -1.6]], [0, 1, 0], 0.05)
    lower = [quad(low, low_top, k, 2.45, 4.60) for k in range(6)]
    for _ in m.both("house"):
        for a in (0.16, 0.27, 0.38, 0.62, 0.73):
            window(m, lower[1], (a, a + 0.062), (0.50, 0.76), 0.06, glass="litpane")
        door(m, lower[1], (0.46, 0.545), (0.06, 0.86))
        door(m, walls[1], (0.70, 0.90), (0.03, 0.88))
        # The wings of the bridge with their lamps.
        with m.only(0, 2):
            m.box([2.86, 4.62, 1.2], [0.80, 0.10, 2.3], "pale", bottom=True, bevel=0.025)
            m.box([3.22, 5.05, 1.2], [0.08, 0.80, 2.3], "enamel", bottom=True, bevel=0.025)
        with m.only(0, 1):
            m.tube([2.45, 3.7, 1.2], [3.1, 4.58, 1.2], 0.06, "gun", 6)
            m.tube([3.12, 5.4, 2.1], [3.12, 5.78, 2.1], 0.05, "gun", 6)
        with m.only(0, 2):
            m.tube([3.12, 5.92, 1.94], [3.12, 5.92, 2.32], 0.20, "gun", 12, bevel=0.02)
            m.disc([3.12, 5.92, 2.325], [0, 0, 1], 0.17, "white_lamp", 12)
        rail(m, [[2.40, 4.62, -1.6], [2.40, 4.62, -5.7]], name="upper")
        # A boat in its cradle beside the funnel, and missiles behind it.
        with m.only(0, 2):
            boat = [[(2.05 + x * w, 5.02 + y * h, z) for x, y in ((0, -1), (0.75, -0.6), (1, 0.2), (1, 0.55), (-1, 0.55), (-1, 0.2), (-0.75, -0.6))] for z, w, h in ((-4.05, 0.36, 0.26), (-3.4, 0.42, 0.32), (-2.5, 0.40, 0.32), (-1.95, 0.20, 0.24), (-1.75, 0.03, 0.10))]
            m.loft(boat, "orange", ends=True, crease=50)
        with m.baked():
            m.box([2.05, 5.21, -3.2], [0.62, 0.05, 1.5], "canvas")
            for z in (-3.7, -2.3):
                m.box([2.05, 4.72, z], [0.9, 0.22, 0.10], "gun")
        # Life rafts in white drums.
        for z in (-0.35, -0.95):
            pass
        for z in (5.2, -6.6):
            with m.only(0, 2), m.same("raft"):
                m.tube([wide(z) - 0.62, deck(z) + 0.32, z - 0.42], [wide(z) - 0.62, deck(z) + 0.32, z + 0.42], 0.24, "plain", 12, bevel=0.05)
            with m.baked():
                for k in (-0.25, 0.25):
                    m.tube([wide(z) - 0.62, deck(z) + 0.32, z + k - 0.03], [wide(z) - 0.62, deck(z) + 0.32, z + k + 0.03], 0.26, "gun", 16)
        d.crate(m, 1.75, deck(5.4) + 0.02, 4.6, (0.7, 0.5, 0.5), "pale", "deck box")
        with m.only(0, 1):
            m.lathe([1.9, deck(6.6) + 0.03, 6.5], [(0.16, 0), (0.11, 0.08), (0.11, 0.26), (0.17, 0.30), (0.12, 0.36)], "gun", 10, cap="gun")
            m.lathe([2.35, deck(-11.6) + 0.03, -11.6], [(0.16, 0), (0.11, 0.08), (0.11, 0.26), (0.17, 0.30), (0.12, 0.36)], "gun", 10, cap="gun")
    # The funnel with its dark cap, and the launcher of the sea missiles behind it.
    stack, stack_top = [(0.62, -1.75), (0.95, -2.2), (0.95, -3.6), (0.62, -3.95), (-0.62, -3.95), (-0.95, -3.6), (-0.95, -2.2), (-0.62, -1.75)], [(0.50, -2.15), (0.80, -2.5), (0.80, -3.75), (0.50, -4.05), (-0.50, -4.05), (-0.80, -3.75), (-0.80, -2.5), (-0.50, -2.15)]
    m.slab(stack, 4.60, 6.30, "enamel", high=stack_top, bevel=0.05)
    m.slab([(x * 1.06, (z + 3.1) * 1.06 - 3.1) for x, z in stack_top], 6.28, 6.72, "gun", "black", bevel=0.04)
    with m.only(0, 1):
        for x in (-0.36, 0.36):
            m.tube([x, 6.6, -3.1], [x, 7.05, -3.25], 0.21, "rust", 12)
            m.disc([x, 7.055, -3.25], [0, 1, -0.3], 0.17, "black", 12)
    for k in (1, 5):
        d.louvres(m, quad(stack, stack_top, k, 4.60, 6.30), (0.16, 0.84), (0.42, 0.80), 6, 0.06, "enamel")
    m.box([0, 4.86, -5.05], [2.0, 0.52, 1.1], "pale", bevel=0.04)
    for x in (-0.72, -0.24, 0.24, 0.72):
        with m.only(0, 2), m.same("cell"):
            m.place(x, 5.35, -5.05, 0, -0.45)
            m.box([0, 0.12, 0], [0.42, 0.46, 1.35], "enamel", bottom=True, bevel=0.03)
            m.face([[-0.16, -0.05, 0.682], [0.16, -0.05, 0.682], [0.16, 0.29, 0.682], [-0.16, 0.29, 0.682]], "red")
            m.place()
    # The lantern: a small lighthouse on the roof, the pride of the ship.
    lx, lz = 0.0, -0.95
    m.lathe([lx, 6.55, lz], [(0.95, 0), (0.74, 0.35), (0.66, 1.05)], ["enamel"], 16)
    m.lathe([lx, 7.60, lz], [(0.66, 0), (0.98, 0.10), (0.98, 0.20)], "team", 16, cap="gun")
    m.lathe([lx, 7.80, lz], [(0.60, 0), (0.60, 0.86)], "lantern", 12)
    with m.only(0, 1):
        for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
            m.tube([lx + 0.63 * np.cos(t), 7.80, lz + 0.63 * np.sin(t)], [lx + 0.63 * np.cos(t), 8.66, lz + 0.63 * np.sin(t)], 0.035, "gun", 5, ends=False)
    m.lathe([lx, 8.64, lz], [(0.86, 0), (0.86, 0.08), (0.52, 0.44), (0.12, 0.62), (0.10, 0.80)], ["gun", "team", "team", "gun"], 16, cap="gun")
    # The mast stands behind it on four legs and carries the radar.
    legs = [(1.15, 0.65), (1.15, -2.55), (-1.15, -2.55), (-1.15, 0.65)]
    step = lambda k, t: np.array([legs[k][0] * (1 - t) + 0.12 * np.sign(legs[k][0]) * t, 6.55 + 3.85 * t, legs[k][1] * (1 - t) + (-0.9 + 0.12 * np.sign(legs[k][1] + 0.9)) * t])
    for k in range(4):
        with m.only(0, 2):
            m.tube(step(k, 0), step(k, 1), 0.055, "gun", 6, ends=False)
        with m.only(0, 1), m.thin():
            for a, b in ((0.0, 0.3), (0.3, 0.55), (0.55, 0.78)):
                m.tube(step(k, a), step((k + 1) % 4, b), 0.026, "gun", 4, ends=False)
                m.tube(step(k, b), step((k + 1) % 4, b), 0.026, "gun", 4, ends=False)
    m.lathe([0, 9.4, -0.9], [(0.10, 0), (0.09, 1.15)], "gun", 8, cap="gun")
    with m.only(0, 2):
        m.box([0, 10.42, -0.9], [1.9, 0.07, 0.10], "gun", bottom=True)
        m.tube([0, 10.5, -0.9], [0, 12.6, -0.9], 0.05, "gun", 5, thin=0.02)
    with m.only(0, 1), m.thin():
        for x in (-0.9, 0.9):
            m.tube([x, 10.42, -0.9], [x, 11.3, -0.9], 0.025, "gun", 4)
        for x in (-2.3, 2.3):
            m.tube([x, 6.58, -1.5], [x * 0.95, 9.4, -1.7], 0.028, "gun", 4, thin=0.012)
        m.lathe([0, 12.58, -0.9], [(0.07, 0), (0.07, 0.14)], "red", 6, cap="red")
    for x in (-1.55, 1.55):
        with m.only(0, 2), m.same("dome"):
            m.lathe([x, 6.58, 1.4], [(0.30, 0), (0.30, 0.22), (0.44, 0.28), (0.46, 0.52), (0.33, 0.80), (0.01, 0.92)], ["gun", "gun", "plain", "plain", "plain"], 14)
    with m.only(0, 1):
        d.crate(m, 0.0, 6.58, 2.5, (0.9, 0.34, 0.6), "pale", "roof box")
    # The front of the house: lids for the ammunition, louvres, a ladder and lamps.
    for k, a in ((5, (0.10, 0.90)), (0, (0.10, 0.62)), (4, (0.38, 0.90))):
        with m.only(0, 2):
            d.plate(m, lower[k], a, (0.16, 0.44), 0.05, "pale", 0.02, 0.3)
        d.louvres(m, lower[k], (a[0] + 0.05, a[1] - 0.05), (0.56, 0.84), 5, 0.05, "enamel", 0.05)
    # The deck between them: vents, hatches and coils of rope.
    for x, z in ((-1.5, -7.2), (1.5, -7.2)):
        d.crate(m, x, deck(z) + 0.04, z, (1.2, 0.55, 0.7), "green", "deck locker")
    for x, z in ((-1.2, 5.0), (0.7, 5.05)):
        d.hatch(m, x, deck(z) + 0.05, z, 0.30, scopes=0)
    with m.only(0, 1):
        for x in (-1.0, 1.0):
            m.lathe([x, deck(8.9) + 0.03, 8.9], [(0.30, 0), (0.34, 0.07), (0.30, 0.14), (0.14, 0.15), (0.14, 0.05)], "rope", 12)
    # What turns on the mast: the bar of the radar.
    m.part = 3
    m.box([0, 10.86, -0.9], [2.4, 0.36, 0.16], "enamel", bottom=True, bevel=0.03)
    m.box([0, 10.86, -0.80], [2.2, 0.24, 0.05], "gun", bottom=True)
    # The gun: a house with slanted sides.
    m.part = 0
    m.lathe([0, 2.95, 7], [(1.32, 0), (1.32, 0.33), (1.20, 0.38)], "pale", 20, cap="gun")
    m.bolts([[1.26 * np.cos(t), 3.33, 7 + 1.26 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 25)[:-1]], [0, 1, 0], 0.035)
    m.part = 1
    foot = [(0.62, 8.35), (1.06, 7.65), (1.06, 6.10), (0.72, 5.62), (-0.72, 5.62), (-1.06, 6.10), (-1.06, 7.65), (-0.62, 8.35)]
    head = [(0.46, 7.70), (0.72, 7.35), (0.72, 6.22), (0.50, 5.90), (-0.50, 5.90), (-0.72, 6.22), (-0.72, 7.35), (-0.46, 7.70)]
    m.slab(foot, 3.34, 4.52, "enamel", high=head, bevel=0.05)
    m.box([0, 4.55, 6.75], [0.80, 0.07, 0.72], "team", bevel=0.02)
    d.hatch(m, 0.0, 4.57, 6.62, 0.24, scopes=0)
    for k in (1, 5):
        m.outline(quad(foot, head, k, 3.34, 4.52), 0.10, 0.25)
    m.box([0, 3.95, 8.12], [0.86, 0.46, 0.42], "gun", bottom=True, bevel=0.05)
    with m.only(0, 1):
        m.box([0.62, 4.66, 7.1], [0.26, 0.26, 0.30], "gun", bevel=0.03)
        m.disc([0.62, 4.66, 7.255], [0, 0, 1], 0.09, "lens", 10)
    m.part = 2
    for x in (-0.3, 0.3):
        with m.same("barrel"):
            m.tube([x, 3.95, 8.1], [x, 3.95, 8.95], 0.15, "pale", 10)
            m.tube([x, 3.95, 8.9], [x, 3.95, 10.62], 0.085, "gun", 10, thin=0.075)
            m.tube([x, 3.95, 10.5], [x, 3.95, 10.9], 0.125, "gun", 10, bevel=0.015)
            with m.only(0, 1):
                m.disc([x, 3.95, 10.905], [0, 0, 1], 0.07, "black", 8)
    m.part = 0
    # The bow in the colour of the side, and the lamps.
    hull = type("Deck", (), {"wide": staticmethod(wide), "deck": staticmethod(deck), "z": zs})()
    sea.field(m, hull, 8.6, 11.6, "team", 0.22)
    sea.navlamps(m, 3.30, 5.62, 0.35, 0.24)
    # The capstan and the chains on the bow.
    with m.only(0, 2):
        m.lathe([0, deck(9.7) + 0.04, 9.7], [(0.40, 0), (0.40, 0.10), (0.22, 0.16), (0.22, 0.42), (0.34, 0.50)], "gun", 14, cap="steel")
    with m.baked():
        for x in (-0.28, 0.28):
            for z in np.arange(9.9, 11.4, 0.12):
                m.box([x * (12.4 - z) / 2.5 + x * 0.2, deck(z) + 0.09, z], [0.07, 0.06, 0.09], "rust")
    return m


def Image_ring():
    """The sign of the landing deck."""
    from PIL import Image, ImageDraw
    image = Image.new("L", (512, 512))
    pen = ImageDraw.Draw(image)
    pen.ellipse((14, 14, 498, 498), outline=255, width=26)
    for box in ((170, 130, 206, 382), (306, 130, 342, 382), (170, 238, 342, 274)):
        pen.rectangle(box, fill=255)
    return np.asarray(image, float) / 255


MODELS = {"lamplighter": (lamplighter, "units")}
