"""The great weapons of NATO's countries, the largest things in a base. Each has one idea: a bowl that holds a spear up to the sky, a
submarine like a whale in its harbour, a tuning fork as long as a house, and the horns of a markhor with a storm between them.
Their light is low while they charge, bright when they are ready, and it beats while they strike: see Surge in game/BuildingModels.cs."""
import numpy as np

import details as d
import paints
import gear
import yard as y_
from kit import Forge
from make_models import lattice, noise, smooth
from nato import big, cut, fan, inset, rim
from nato_defences import around, at, ball, bar, studs
from model_parts import ring

PI, UP = np.pi, [0, 1, 0]


# ---- Paints of their own ----

def ray(s):
    """Light that is ready to go: blue at its edge, white in the middle."""
    core = smooth(0.5, 0.0, np.abs(s.a) / max(s.wide, 0.01))[..., None]
    return np.array([0.10, 0.46, 1.0]) * (1 - core) + np.array([0.66, 0.92, 1.0]) * core, 0.2, 0.0, 0.62, 0


def deep_light(s):
    return np.array([0.05, 0.40, 1.0]) * (0.80 + 0.35 * noise(s.P, 0.8, 401))[..., None], 0.2, 0.0, 0.55, 0


def lightning(s):
    """Light between the rails: white hot threads in blue."""
    n = smooth(0.16, 0.0, np.abs(noise(s.P, 0.85, 402) - 0.5))[..., None]
    return np.array([0.08, 0.36, 1.0]) * (1 - n) + np.array([0.80, 0.95, 1.0]) * n, 0.2, 0.0, 0.62 + 0.15 * n[..., 0], 0


def whale(s):
    """The skin of a submarine: nearly black, with a cool shine and seams far apart. No country paints over it."""
    seam = smooth(0.06, 0.02, np.abs((s.P[..., 2] / 2.6) % 1 - 0.5) * 2.6)
    return np.array([0.13, 0.15, 0.17]) * (0.86 + 0.26 * noise(s.P, 1.2, 403))[..., None] * (1 - 0.35 * seam)[..., None], 0.42, 0.25, 0, -0.01 * seam


def furnace_light(s):
    """What is seen in an open tube: hot light from below."""
    return np.array([1.0, 0.56, 0.16]) * (0.75 + 0.4 * noise(s.P, 0.5, 404))[..., None], 0.4, 0.0, 0.75, 0


def scarlet(s):
    return np.broadcast_to(np.array([0.85, 0.06, 0.03]), s.P.shape), 0.45, 0.0, 0.04, 0


def monsoon(s):
    """Water that turns under a storm, with bright foam in spirals."""
    x, z = s.P[..., 0], s.P[..., 2]
    far, t = np.hypot(x, z), np.arctan2(x, z)
    arm = 0.5 + 0.5 * np.sin(4 * t + 1.7 * far + 1.6 * noise(s.P, 1.3, 405))
    foam = (smooth(0.72, 0.98, arm) * (0.5 + 0.5 * noise(s.P, 0.35, 406)))[..., None]
    return np.array([0.02, 0.23, 0.46]) * (0.7 + 0.6 * arm)[..., None] * (1 - foam) + np.array([0.45, 0.88, 1.0]) * foam, 0.15, 0.1, 0.18 + 0.42 * foam[..., 0], 0


def horn_team(s):
    """Horn in the colour of the side, with rings across it as it has grown."""
    ring_ = smooth(0.30, 0.0, np.abs((s.b / 0.72) % 1 - 0.5))
    return np.array([0.88, 0.88, 0.88]) * (0.92 + 0.10 * noise(s.P, 0.6, 407) - 0.20 * ring_)[..., None], 0.5, 0.0, 0, -0.03 * ring_


for _paint in (ray, deep_light, lightning, whale, furnace_light, scarlet, monsoon, horn_team):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"horn_team"}
paints.SOFT |= {"ray", "deep_light", "lightning", "whale", "furnace_light", "scarlet", "monsoon"}


# ---- United States: Orbital Uplink ----

def orbital_uplink():
    """A bowl as wide as its ground lies open to the sky, and in it stands a white spear. A ray of light goes round in the bowl; when the hammer is called down from orbit, the spear rises."""
    m = Forge(1024, 401)
    m.lighter = True
    m.slab(ring(8, 8.55, PI / 8), 0, 0.55, "apron", "apron", inset=0.012, bevel=0.06)
    big(m, [0, 0.5, 0], [(5.6, 0), (5.3, 1.25), (4.7, 1.40), (4.7, 1.75), (3.2, 2.3), (3.0, 3.2)], ["enamel", "enamel", "ray", "enamel", "enamel"], 32, None, (0, 1, 2, 3, 4, 5), (0, 1, 5))
    bowl = lambda r: 3.55 + 4.75 * (r / 7.7) ** 2
    # The bowl from below, and eight broad fins that carry it.
    big(m, [0, 0, 0], [(2.8, 3.1), (4.6, bowl(4.6) - 0.55), (6.6, bowl(6.6) - 0.65), (7.95, 7.75), (8.12, 8.10), (8.12, 8.70), (7.70, 8.78), (7.55, 8.05)], ["enamel", "enamel", "enamel", "team", "team", "team", "team"], 40, None, (0, 1, 2, 3, 4, 5, 6, 7), (0, 2, 4, 5, 6, 7))
    for n in around(m, 8):
        with m.same("fin"):
            bar(m, [[0, 0.5, 6.75], [0, 2.6, 6.15], [0, 4.6, 6.25], [0, 6.95, 7.45]], [1, 0, 0], [1.15, 0.92, 0.74, 0.90], [1.5, 1.25, 0.95, 0.8], "team" if n % 2 else "enamel", coarse=(0, 1, 2, 3))
    # Inside: rings in the colour of the side and white, with lines of light between them.
    rings = [7.62, 6.05, 5.72, 3.80, 3.50, 1.95]
    big(m, [0, 0, 0], [(r, bowl(r) + 0.02) for r in rings], ["team", "ray", "enamel", "ray", "team"], 40, None, None, None)
    big(m, [0, 0, 0], [(1.95, bowl(1.95) + 0.02), (1.95, bowl(1.95) + 0.65), (1.55, bowl(1.95) + 0.75), (1.45, 3.3)], ["enamel", "enamel", "gun"], 20, "deep_light", (0, 1, 2, 3), (0, 1, 2))
    # Three arms hold a ring around the spear.
    for n in around(m, 3, PI):
        with m.same("arm"):
            bar(m, [[0, 8.55, 7.70], [0, 10.2, 4.6], [0, 10.9, 1.15]], [1, 0, 0], [0.62, 0.50, 0.42], [0.55, 0.46, 0.40], "enamel", coarse=(0, 1, 2))
    big(m, [0, 10.45, 0], [(1.12, 0), (1.55, 0.12), (1.55, 0.78), (1.12, 0.90), (1.12, 0)], "team", 20, None, (0, 1, 2, 3), (1, 2))
    m.part = 1
    big(m, [0, 0, 0], [(1.00, 2.9), (1.00, 5.6), (1.05, 5.65), (1.05, 6.35), (1.00, 6.4), (1.00, 8.6), (1.05, 8.65), (1.05, 9.35), (1.00, 9.4), (0.95, 11.7), (0.95, 12.1), (0.0, 15.7)],
        ["enamel", "enamel", "ray", "ray", "enamel", "ray", "ray", "ray", "enamel", "gun", "ray"], 16, None, (0, 1, 3, 5, 7, 9, 10, 11), (0, 9, 10, 11))
    m.part = 3
    # The ray that goes round.
    for n, (a, b) in enumerate(((2.1, 7.45), (3.9, 7.45))):
        with at(m, angle=n * PI):
            bar(m, [[0, bowl(r) + 0.16, r] for r in np.linspace(a, b, 6)], [1, 0, 0], np.linspace(0.30, 0.62, 6), 0.20, "beam", coarse=(0, 2, 5))
    m.part = 0
    _uplink_works(m, bowl)
    return m


def _uplink_works(m, bowl):
    """What a dish of this size needs: ribs and plates below it, a walk around its edge with the horns that hold the ray, pipes up the fins, and at its foot tanks and boxes for the cold."""
    below = lambda r: bowl(r) - 0.60
    spin = lambda t, r, y: [r * np.sin(t), y, r * np.cos(t)]
    # Ribs below the bowl, and two rings that tie them.
    for n in range(16):
        t = (n + 0.5) * PI / 8
        with m.only(0, 3 if n % 4 == 0 else 2), at(m, angle=t), m.same("bowl rib"):
            bar(m, [[0, below(r) - 0.16, r] for r in (3.0, 4.6, 6.2, 7.75)], [1, 0, 0], [0.20, 0.24, 0.26, 0.30], [0.55, 0.50, 0.42, 0.30], "pale", coarse=(0, 2, 3))
        for r in (4.0, 5.3, 6.6, 7.5): m.bolts([spin(t + s * 0.16 / r, r, below(r) - 0.36) for s in (-1, 1)], [0, -1, 0.0], 0.05, "gun")
        m.gap([spin(t + PI / 16, r, below(r) - 0.04) for r in (3.2, 4.6, 6.0, 7.6)], [0, -1, 0.3], 0.07, "seam")
    with m.only(0, 2):
        for r in (4.9, 6.9): m.lathe([0, 0, 0], [(r - 0.16, below(r) - 0.30), (r + 0.16, below(r) - 0.22), (r + 0.16, below(r) + 0.05)], "shadow", 32)
    # Plates in the bowl: joints with a few bolts.
    for n in range(24):
        t = n * PI / 12
        for a, b in ((2.1, 3.4), (3.95, 5.6), (6.15, 7.5)): m.gap([spin(t, r, bowl(r) + 0.03) for r in (a, b)], [-0.3 * np.sin(t), 1, -0.3 * np.cos(t)], 0.06, "seam")
        m.bolts([spin(t + 0.03, r, bowl(r) + 0.03) for r in (4.1, 5.5, 6.3, 7.3)], [0, 1, 0], 0.028, "bolt")
    # The edge: twelve horns, with a walk and a rail between them.
    for n in range(12):
        t = (n + 0.5) * PI / 6
        with at(m, angle=t), m.same("horn"):
            with m.only(0, 3 if n % 2 else 2): bar(m, [[0, 8.35, 8.06], [0, 9.20, 8.22], [0, 10.05, 7.92]], [1, 0, 0], [0.52, 0.40, 0.20], [0.46, 0.34, 0.16], "team", coarse=(0, 1, 2))
            with m.only(0, 2): m.box([0, 9.28, 7.99], [0.24, 0.50, 0.10], "beam", bottom=True)
        for s in (-1, 1): m.stain("rust", spin(t + s * 0.035, 8.15, 8.35), 0.9, 0.3)
        y_.railing(m, [spin(t + u, 7.98, 8.74) for u in np.linspace(0.07, PI / 6 - 0.07, 3)], 0.72, "gun", 1.9, 1)
    # Up the fins: cables in a channel on each second one, a ladder on another, and plates on all.
    for n in range(8):
        t = n * PI / 4
        with at(m, angle=t), m.only(0, 2), m.same(f"fin shield {n % 2}"):
            bar(m, [[0, 0.62, 7.60], [0, 2.55, 6.86], [0, 4.3, 6.80]], [1, 0, 0], [0.74, 0.60, 0.48], [0.14, 0.14, 0.12], "pale" if n % 2 else "team", coarse=(0, 1, 2))
        if n % 2 == 0:
            for s in (-0.66, 0.66):
                with m.only(0, 1): m.hose([spin(t + s * 0.5 / r, r, y) for r, y in ((6.9, 0.6), (6.25, 2.6), (6.25, 4.6), (6.9, 6.3))], 0.07, "black" if s < 0 else "orange", 5)
    gear.ladder(m, spin(0.0, 7.72, 0.7), spin(0.0, 7.10, 3.4), [0, 0.2, 1], 0.5, 9, 0.14)
    # At the foot, between the fins: two balls of cold gas, boxes for the current, pumps. Pipes go into the base.
    for k, t in enumerate(np.arange(8) * PI / 4 + PI / 8):
        x, _, z = spin(t, 7.15, 0)
        if k in (0, 3, 5):
            with m.only(0, 3):
                m.lathe([x, 1.62, z], [(0.02, -0.92), (0.55, -0.74), (0.88, -0.25), (0.88, 0.25), (0.55, 0.74), (0.02, 0.92)], "enamel", 14)
            with m.only(0, 2):
                m.lathe([x, 1.62, z], [(0.90, -0.10), (0.96, -0.08), (0.96, 0.08), (0.90, 0.10)], "team", 14)
                for a in np.arange(4) * PI / 2 + t: m.tube([x + 0.82 * np.sin(a), 0.55, z + 0.82 * np.cos(a)], [x + 0.70 * np.sin(a), 1.55, z + 0.70 * np.cos(a)], 0.06, "gun", 5)
                m.hose([[x, 2.5, z], [x * 0.96, 2.75, z * 0.96], [x * 0.78, 2.7, z * 0.78], [x * 0.70, 1.8, z * 0.70]], 0.10, "steel", 7)
            m.stain("wet", [x, 0.56, z], 1.2), m.stain("water", [x, 1.5, z], 1.0, 1.4)
        else:
            m.place(x, 0.55, z, t)
            with m.only(0, 3 if k % 2 else 2), m.same("cabinet"):
                m.box([0, 0.72, 0], [1.9, 1.44, 1.0], "pale", "team", bevel=0.05)
            with m.only(0, 2), m.same("cabinet front"):
                d.louvres(m, [[-0.85, 0.15, 0.50], [0.10, 0.15, 0.50], [0.10, 1.30, 0.50], [-0.85, 1.30, 0.50]], count=7, deep=0.08, material="pale", frame=0.06)
                m.box([0.50, 0.70, 0.52], [0.62, 1.1, 0.08], "shadow", bottom=True, bevel=0.015)
                for a in (-0.55, 0.0, 0.55): m.lathe([a, 1.44, -0.1], [(0.15, 0), (0.11, 0.35), (0.15, 0.40), (0.05, 0.52)], "orange", 8)
            m.place()
            m.stain("rust", [x, 1.9, z], 1.2, 1.2)
            y_.pipe_run(m, [[x * 0.90, 0.95, z * 0.90], [x * 0.74, 0.95, z * 0.74]], 0.12, "steel")
    # Cables along the three arms to the ring that holds the spear, and lamps at their ends.
    for n in range(3):
        with at(m, angle=PI + n * 2 * PI / 3), m.only(0, 2), m.same("arm cable"):
            m.hose([[0.36, 8.9, 7.5], [0.33, 10.45, 4.6], [0.26, 11.2, 1.5]], 0.06, "black", 5)
            m.hose([[0, 8.6, 6.6], [0, 9.3, 4.4], [0, 10.4, 1.6]], 0.09, "pale", 6)
            for z, y0, y1 in ((5.7, 8.9, 9.6), (4.2, 9.35, 10.25), (2.8, 9.9, 10.5)): m.tube([0, y0, z], [0, y1, z + 0.25], 0.06, "pale", 5)
            m.box([0, 9.05, 7.7], [0.3, 0.22, 0.3], "lantern", bevel=0.03)


# ---- France: Submarine Pen ----

TUBES = (2.55, -0.65, -3.85)    # where the three missiles come out: see game/MissileStrike.cs


def submarine_pen():
    """A submarine like a whale lies in its harbour, under a gate of white arches. Two long lids on its back slide apart, and three missiles look out."""
    m = Forge(2048, 402)
    m.lighter = True
    # The harbour: two quays, and a wall behind.
    for s in (-1, 1):
        q = cut(5.6, 14.9, -12.0, 12.0, 0.6, 0.3, 0.3, 1.6)
        q = q if s > 0 else [(-x, z) for x, z in q[::-1]]
        with m.same(f"quay {s}"):
            m.slab(q, -2.5, 1.55, "enamel", "quay", bevel=0.10)
        rim(m, q, 0.55, 1.4, 1.95, 1.5, "enamel", "enamel", "enamel", 0.05)
        with m.only(0, 2):
            m.box([s * 6.45, 1.60, 1.5], [0.55, 0.10, 19.0], "stripes")
            for z in (-3.5, 2.5, 8.5):
                with m.same("fender"):
                    m.tube([s * 5.35, 0.3, z - 1.1], [s * 5.35, 0.3, z + 1.1], 0.36, "rubber", 8)
    m.box([0, 0.2, -11.2], [12.0, 5.4, 1.6], "enamel", bevel=0.08)
    # The gate: four arches one behind the other, each a little higher, with roofs in the colour of the side between them.
    def arch(reach, high, z, wide, deep, material):
        t = np.linspace(0, PI, 11)
        path = [[reach * np.cos(a), 1.5 + (high - 1.5) * np.sin(a) ** 0.85, z] for a in t]
        bar(m, path, [0, 0, 1], wide, deep, material, 30, coarse=(0, 2, 4, 5, 6, 8, 10))
    def roof(r0, h0, z0, r1, h1, z1, material):
        t = np.linspace(0, PI, 11)
        line = lambda r, h, z: [[r * np.cos(a), 1.5 + (h - 1.5) * np.sin(a) ** 0.85, z] for a in t]
        m.sheet([line(r0, h0, z0), line(r1, h1, z1)], material, False, 40, coarse=(range(2), (0, 2, 4, 5, 6, 8, 10)))
    with m.whole():
        roof(7.6, 11.6, -11.6, 7.3, 9.9, -8.3, "team")
        roof(7.3, 9.9, -8.3, 7.0, 8.3, -5.4, "team")
    arch(7.75, 12.0, -11.6, 1.0, 1.0, "enamel")
    arch(7.45, 10.2, -8.35, 0.8, 0.8, "enamel")
    arch(7.15, 8.75, -5.3, 1.1, 1.15, "enamel")
    with m.only(0, 2):
        arch(6.52, 8.05, -4.88, 0.22, 0.30, "beam")
    m.face([[-7.2, 1.5, -11.0], [7.2, 1.5, -11.0], [6.4, 7.2, -11.0], [3.4, 10.4, -11.0], [0, 11.2, -11.0], [-3.4, 10.4, -11.0], [-6.4, 7.2, -11.0]], "aqua")
    with m.whole():      # the same wall from outside
        m.face([[7.4, 1.5, -11.65], [-7.4, 1.5, -11.65], [-6.6, 7.4, -11.65], [-3.5, 10.7, -11.65], [0, 11.6, -11.65], [3.5, 10.7, -11.65], [6.6, 7.4, -11.65]], "enamel")
    # The submarine.
    hull = [(-10.4, 1.9, 1.5, -0.7), (-8.0, 3.0, 2.5, -0.6), (-5.2, 3.75, 3.15, -0.5), (0.0, 4.05, 3.4, -0.5), (6.0, 4.0, 3.35, -0.5), (9.0, 3.45, 2.9, -0.5), (10.9, 2.35, 1.95, -0.5), (11.75, 1.05, 0.9, -0.5), (11.95, 0.15, 0.15, -0.5)]
    m.loft([[[wide * np.sin(a) * abs(np.sin(a)) ** -0.12 if abs(np.sin(a)) > 1e-6 else 0, y + high * np.cos(a), z] for a in np.linspace(0, 2 * PI, 16, endpoint=False)] for z, wide, high, y in hull][::-1], "whale", True, 50, coarse=(range(9), range(0, 16, 1)))
    # Its back with the three tubes.
    back = [(-2.95, -6.0), (-2.95, 4.7), (-1.9, 5.4), (1.9, 5.4), (2.95, 4.7), (2.95, -6.0), (2.2, -7.2), (-2.2, -7.2)]
    m.slab(back, 1.6, 3.05, "whale", "tar_black", inset=0.05, bevel=0.06)
    for z in TUBES:
        with m.same("tube"):
            big(m, [0, 3.0, z], [(1.42, 0), (1.42, 0.24), (1.12, 0.26), (1.10, 0.02)], ["enamel", "ray", "furnace_light"], 20, "furnace_light", (0, 1, 2, 3), (1, 2, 3))
            m.lathe([0, 3.02, z], [(0.80, 0), (0.74, 0.10), (0.42, 0.36), (0.0, 0.52)], ["enamel", "scarlet", "scarlet"], 12)
    # The lids: they slide apart. Their colour is that of the side.
    m.part = 1
    for s in (-1, 1):
        for z in TUBES:
            with m.same(f"lid {s}"):
                q = cut(0.05, 2.62, z - 1.50, z + 1.50, 0.5, 0.5, 0.05, 0.05)
                q = q if s > 0 else [(-x, zz) for x, zz in q[::-1]]
                m.slab(q, 3.56, 3.92, "team", "team", inset=0.0, bevel=0.07, bottom=True)
    m.part = 0
    # The tower of the submarine: long and low, like the fin of a whale. Its wings are black, swept back and low on the hull, or tower and wings would make a cross.
    fin = lambda k, y, z0, z1: [[x * k, y, (z0 + z1) / 2 + z * (z1 - z0) / 2] for x, z in ((0, 1), (0.80, 0.62), (1.0, 0.1), (0.78, -0.55), (0, -1), (-0.78, -0.55), (-1.0, 0.1), (-0.80, 0.62))]
    m.loft([fin(1.75, 2.2, 4.75, 10.6), fin(1.42, 3.2, 4.95, 9.9), fin(1.12, 6.3, 5.2, 8.9), fin(0.95, 6.75, 5.45, 8.55)], "team", "whale", 40, coarse=(range(4), range(8)))
    for s in (-1, 1):
        q = [(s * 1.6, 11.0), (s * 5.0, 8.9), (s * 5.0, 8.1), (s * 2.6, 8.9)]
        with m.same(f"wing {s}"):
            m.slab(q if s > 0 else q[::-1], 0.75, 1.0, "whale", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.tube([0, 6.6, 7.4], [0, 9.6, 7.4], 0.13, "gun", 6)
        m.tube([0, 6.6, 6.4], [0, 8.4, 6.4], 0.17, "gun", 6)
        for s in (-1, 1):
            with m.same("eye of the whale"):
                m.lathe([s * 1.5, 1.95, 9.3], [(0.32, 0), (0.26, 0.35)], "beam", 8, cap="beam")
    # The tower of the harbour on the right quay: a round head of glass.
    big(m, [10.9, 1.5, -7.6], [(2.6, 0), (2.2, 1.0), (1.7, 3.0), (1.6, 7.3)], "enamel", 24, None, (0, 1, 2, 3), (0, 2, 3))
    big(m, [10.9, 8.6, -7.6], [(1.6, 0), (2.7, 0.8), (3.05, 2.6), (3.35, 2.75), (3.35, 3.20), (2.9, 3.5), (1.0, 4.1)], ["enamel", "aqua", "enamel", "enamel", "team", "team"], 24, "enamel", (0, 1, 2, 3, 4, 5, 6), (0, 1, 2, 4, 5, 6))
    m.lathe([10.9, 12.6, -7.6], [(0.5, 0), (0.35, 0.5), (0.12, 0.7), (0.10, 2.1)], ["enamel", "enamel", "gun"], 8, cap="beam")
    # Low houses along both quays.
    def house(x0, x1, z0, z1, name):
        q = cut(x0, x1, z0, z1, 0.6)
        m.slab(q, 1.5, 4.0, "enamel", "team", inset=0.0, bevel=0.06)
        rim(m, q, 0.45, 3.7, 4.45, 4.0, "enamel", "enamel", "enamel", 0.05)
        with m.only(0, 2):
            side = x0 if x0 > 0 else x1
            out = -0.03 if x0 > 0 else 0.03
            p = [[side + out, 2.3, z0 + 1.0], [side + out, 2.3, z1 - 1.0], [side + out, 3.3, z1 - 1.0], [side + out, 3.3, z0 + 1.0]]
            m.face(p if x0 > 0 else p[::-1], "homely")
    house(9.0, 13.9, -2.6, 4.2, "right")
    house(-13.9, -9.0, -10.6, -1.0, "left")
    # Two more missiles lie on their wagon.
    m.box([-11.2, 1.95, 5.0], [4.0, 0.55, 7.0], "gun", bottom=True, bevel=0.06)
    for x in (-12.2, -10.2):
        with m.same("missile that waits"):
            m.loft([[[x + r * np.sin(a), 3.1 + r * np.cos(a), z] for a in np.linspace(0, 2 * PI, 12, endpoint=False)] for z, r in ((1.3, 0.62), (1.5, 0.86), (6.6, 0.86))][::-1], "enamel", True, 50)
            m.loft([[[x + r * np.sin(a), 3.1 + r * np.cos(a), z] for a in np.linspace(0, 2 * PI, 12, endpoint=False)] for z, r in ((6.6, 0.86), (7.6, 0.62), (8.5, 0.05))][::-1], "scarlet", True, 50)
    with m.only(0, 2):
        for x, z in ((11.4, 8.2), (12.9, 6.6)):
            with m.same("crate"):
                m.box([x, 2.2, z], [1.6, 1.4, 1.6], "orange", bevel=0.05)
        for x, z in ((-7.4, 11.0), (7.4, 11.0)):
            with m.same("lamp of the harbour"):
                m.lathe([x, 1.5, z], [(0.62, 0), (0.42, 0.5), (0.36, 2.0), (0.62, 2.15), (0.62, 2.9), (0.2, 3.3)], ["enamel", "enamel", "enamel", "beam", "team"], 10)
    _pen_works(m, hull)
    return m


def weedline(s):
    """Weed and shells on a hull, where the water stands."""
    spots = noise(s.P, 0.22, 417)[..., None]
    colour = np.array([0.13, 0.17, 0.05]) * (0.6 + 0.9 * spots)
    shell = smooth(0.62, 0.72, spots)
    return colour * (1 - shell) + np.array([0.50, 0.50, 0.42]) * shell, 0.4, 0.0, 0, 0.02 * spots[..., 0]


setattr(paints.Paint, "weedline", staticmethod(weedline))


def _pen_works(m, hull):
    """The submarine has been at sea: plates, hatches, holes where water runs out, rust, weed where the water stands. And on the quays is what one needs to let it go again."""
    z_, wide, high, mid = [np.array([row[k] for row in hull]) for k in range(4)]
    def skin(z, a, out=0.0):
        """A place on the hull. a: the angle from its top."""
        w, h, y = (np.interp(z, z_, q) for q in (wide, high, mid))
        way = np.array([np.sin(a) / w, np.cos(a) / h, 0])
        return np.array([w * np.sign(np.sin(a)) * abs(np.sin(a)) ** 0.88, y + h * np.cos(a), z]) + way / np.linalg.norm(way) * out
    ways = lambda a: [np.sin(a), np.cos(a), 0]
    for z in np.arange(-9.6, 11.0, 1.55):    # the joints of its plates, with bolts
        for s in (-1, 1):
            angles = np.linspace(0.25, 1.75, 7) * s
            for a, b in zip(angles[:-1], angles[1:]): m.gap([skin(z, a, 0.01), skin(z, b, 0.01)], ways((a + b) / 2), 0.055)
            for a in np.linspace(0.3, 1.6, 9) * s: m.bolts([skin(z + 0.12, a), skin(z - 0.12, a)], ways(a), 0.045, "gun")
            m.stain("rust", skin(z, 0.95 * s), 1.5, 0.5)
    for s in (-1, 1):
        for a in (0.72, 1.22): m.gap([skin(z, a * s, 0.01) for z in np.arange(-9.5, 10.6, 1.5)], ways(a * s), 0.05)
        # Holes in a row, and a rail of steel below them that is scratched by the quay.
        with m.only(0, 2):
            m.hose([skin(z, 1.20 * s, 0.03) for z in np.linspace(-9.4, 10.9, 12)], 0.07, "enamel", 5)    # the line to which she may be loaded
            with m.whole(): m.sheet([[skin(z, a * s, 0.035) for a in ((1.30, 1.55, 1.85) if s > 0 else (1.85, 1.55, 1.30))] for z in np.linspace(-9.8, 11.2, 12)][::-1], "weedline", crease=60)
        for z in np.arange(-7.6, 9.2, 0.85):
            p = skin(z, 1.02 * s, 0.012)
            with m.only(0, 1): m.face([p + [0, dy, dz] for dy, dz in (((-0.13, 0.22), (-0.13, -0.22), (0.13, -0.22), (0.13, 0.22)) if s > 0 else ((-0.13, -0.22), (-0.13, 0.22), (0.13, 0.22), (0.13, -0.22)))], "black")
            m.stain("water", p, 0.9, 0.4)
    # On its back: hatches, cleats, a rail, ropes to the quays.
    d.hatch(m, 0, 3.04, -6.25, 0.40, 0.0, "deck hatch", 0, "pale")
    for s in (-1, 1):
        for z in (-5.9, -2.2, 1.0, 4.4):
            with m.only(0, 1):
                for q in (-0.16, 0.16): m.lathe([s * 2.62, 3.0, z + q], [(0.09, 0), (0.08, 0.20), (0.12, 0.26)], "steel", 7, cap="steel")
        y_.railing(m, [[s * 2.78, 3.03, -6.6], [s * 2.78, 3.03, -5.5]], 0.8, "gun", 0.9, 2), y_.railing(m, [[s * 2.1, 3.03, 5.0], [s * 1.2, 3.03, 5.3]], 0.8, "gun", 0.9, 2)
        for a, b in (((2.62, 3.15, 1.0), (6.2, 2.1, 3.0)), ((2.62, 3.15, -5.9), (6.2, 2.1, -7.5))):
            pts = [np.array(a) + (np.array(b) - np.array(a)) * u - [0, 0.9 * 4 * u * (1 - u) * 0.5, 0] for u in np.linspace(0, 1, 6)]
            with m.only(0, 2): m.hose([[s * p[0], p[1], p[2]] for p in pts], 0.07, "rope", 5)
            with m.only(0, 2): m.lathe([s * b[0], 1.52, b[2]], [(0.30, 0), (0.22, 0.12), (0.20, 0.50), (0.32, 0.60), (0.30, 0.74)], "gun", 9, cap="gun")
    # The tower: windows for the one who steers, more masts, a platform with a rail, and steps.
    with m.only(0, 2):
        m.sheet([[[x, y, z] for x, z in ((1.02, 8.05), (0.66, 8.62), (0, 8.92), (-0.66, 8.62), (-1.02, 8.05))] for y in (5.55, 5.98)], "homely", crease=60)
        for z, h, r in ((7.9, 1.6, 0.10), (6.9, 2.9, 0.08), (6.1, 1.3, 0.14)): m.tube([0.34 if z > 7 else -0.30, 6.6, z], [0.34 if z > 7 else -0.30, 6.7 + h, z], r, "steel", 7)
        m.box([-0.30, 9.55, 6.9], [1.5, 0.14, 0.22], "gun", bottom=True, bevel=0.03)
    for s in (-1, 1):
        for y in np.arange(3.5, 6.2, 0.42): gear.rung(m, [s * (1.40 - 0.10 * (y - 3.2)), y, 6.4], [s, 0.1, 0], (0, 0, 1), 0.42, 0.14)
        for z in (5.9, 7.0, 8.0): m.stain("rust", [s * 1.1, 5.9, z], 2.4, 0.45), m.stain("water", [s * 1.2, 6.2, z + 0.4], 3.0, 0.5)
    # What was one white plate behind: pillars, a great fan, a ladder, a door to the quay. And things on the flat roofs.
    for x, h in ((-4.3, 9.3), (-1.45, 11.1), (1.45, 11.1), (4.3, 9.3)):
        m.box([x, (1.5 + h) / 2, -11.78], [0.55, h - 1.5, 0.34], "enamel", bottom=True, bevel=0.06)
        m.stain("water", [x + 0.4, h - 0.3, -11.7], 4.0, 0.9)
    with m.only(0, 2):
        m.tube([0, 7.6, -11.6], [0, 7.6, -12.0], 1.05, "pale", 20), m.disc([0, 7.6, -12.01], [0, 0, -1], 0.88, "black", 20)
        for u in np.arange(6) * PI / 3: m.solid([[[0.12 * np.sin(u), 7.6 + 0.12 * np.cos(u), -12.05], [0.84 * np.sin(u - 0.18), 7.6 + 0.84 * np.cos(u - 0.18), -12.05], [0.84 * np.sin(u + 0.3), 7.6 + 0.84 * np.cos(u + 0.3), -12.02]]], "steel")
        m.box([0, 4.6, -11.74], [8.2, 0.34, 0.30], "team", bottom=True, bevel=0.04)
    y_.ladder(m, (2.9, -11.66), (0, 0, -1), 1.6, 9.6, 0.55, True), y_.cooler(m, [-2.9, 3.3, -11.68], [0, 0, -1], 1.3, 0.9), y_.vent_box(m, [-3.1, 6.0, -11.68], [0, 0, -1], 1.2, 0.8)
    for x, z in ((11.4, 2.6), (-11.4, -3.2), (-11.4, -8.2)):
        fan(m, x, 4.0, z, 0.55, 0.34, "roof fan")
        with m.only(0, 2): m.box([x + 1.2, 4.3, z - 1.6], [0.9, 0.6, 1.1], "pale", bevel=0.04), m.hose([[x + 1.2, 4.3, z - 2.1], [x + 1.2, 4.16, z - 2.6], [x - 1.2, 4.16, z - 2.6], [x - 1.2, 3.9, z - 2.6]], 0.11, "steel", 6)
    # A bridge from the left quay to its back.
    with m.only(0, 2):
        m.solid(y_.outwards([[[-6.3, 2.05, 5.3], [-2.4, 3.18, 5.3], [-2.4, 3.18, 4.2], [-6.3, 2.05, 4.2]], [[-6.3, 1.88, 5.3], [-2.4, 3.02, 5.3], [-2.4, 3.18, 5.3], [-6.3, 2.05, 5.3]], [[-6.3, 1.88, 4.2], [-2.4, 3.02, 4.2], [-2.4, 3.18, 4.2], [-6.3, 2.05, 4.2]]]), ["plank", "gun", "gun"], 0.02)
    for z in (4.25, 5.25): y_.railing(m, [[-6.2, 2.05, z], [-2.5, 3.15, z]], 0.85, "orange", 1.3, 2)
    # On the quays: a crane that turns over the boat, nets, cable, crates, cans, hoses, a hut for the watch.
    import naval as n_
    n_.crane(m, 8.6, 1.5, 7.9, -2.0, 5.2, 0.55, 2.6, "enamel", "orange", "team", 1.8, 0.42, "pen crane")
    gear.net(m, -7.4, 1.5, -3.2, 1.9, 0.9, 0.45, 0.2, "pen net"), gear.net(m, 7.5, 1.5, -4.6, 1.6, 0.8, 0.4, -0.3, "pen net two")
    for x, z in ((-7.3, 8.3), (7.3, -1.2), (-7.2, 1.2)): gear.coil(m, x, 1.5, z, 0.42, 4, 0.06, f"quay rope {x}")
    y_.drum(m, -8.3, 1.5, 9.8, 0.75, 0.8, 0.5), y_.drum(m, 12.6, 1.5, 9.9, 0.7, 0.7, -0.4)
    y_.barrels(m, -13.0, 1.5, 9.9, "drum_blue", 0.3, 5), y_.barrels(m, 13.6, 1.5, -4.2, "drum_ochre", 0.1, 4)
    y_.pipe_run(m, [[7.9, 1.66, -8.8], [7.9, 1.66, 1.6], [6.5, 1.66, 2.4], [6.1, 1.3, 2.4]], 0.14, "steel"), y_.pipe_run(m, [[8.25, 1.66, -8.8], [8.25, 1.66, 0.6], [6.5, 1.66, 1.4], [6.1, 1.3, 1.4]], 0.11, "orange")
    for s in (-1, 1):
        for z in (-9.5, -4.5, 0.2, 5.6): m.stain("rust", [s * 5.58, 1.5, z], 1.7, 0.6), m.stain("tar", [s * 5.58, 0.5, z + 1.4], 1.0, 1.0)
    for z in (4.5, 10.0): y_.gear.ladder(m, [5.58, -0.8, z], [5.58, 1.6, z], [-1, 0, 0], 0.5, 6, 0.14)


def tar_black(s):
    return np.array([0.075, 0.08, 0.09]) * (0.85 + 0.3 * noise(s.P, 0.5, 408))[..., None], 0.8, 0.0, 0, 0


# ---- Germany: Thunder Gun ----

def thunder_gun():
    """A tuning fork as long as a house: two rails of steel with lightning between them, that comes from a drum of copper behind. It turns to its target, and the fork kicks back at each shot."""
    m = Forge(1024, 403)
    base = cut(-9.15, 9.15, -10.9, 10.9, 3.2, 1.6, 1.6, 3.2)
    m.slab(base, 0, 0.70, "apron", "apron", bevel=0.08)
    big(m, [0, 0.68, 0], [(8.0, 0), (7.9, 0.42), (7.45, 0.52), (7.1, 0.52), (7.0, 0.12)], ["enamel", "enamel", "stripes", "dark"], 40, None, (0, 1, 2, 3, 4), (0, 1, 3, 4))
    big(m, [0, 0.76, 0], [(7.05, 0), (5.0, 0.01)], "tar_black", 28)
    # Four jars that hold the charge stand on the corners at the back, two on each side.
    for s in (-1, 1):
        for z in (-8.9, -5.9):
            with m.same("jar"):
                m.lathe([s * 7.75, 0.68, z], [(1.28, 0), (1.28, 0.55), (1.05, 0.58), (1.05, 3.0), (1.28, 3.03), (1.28, 3.55), (0.85, 3.95), (0.0, 4.10)], ["enamel", "gun", "deep_light", "gun", "team", "team", "enamel"], 16)
                with m.only(0, 1):    # an insulator on its head, and straps over the glass
                    m.lathe([s * 7.75, 4.74, z], [(0.42, 0), (0.24, 0.10), (0.40, 0.22), (0.22, 0.34), (0.34, 0.46), (0.12, 0.66)], ["plaster", "plaster", "plaster", "plaster", "bright_copper"], 10)
                for t in (0.6, 2.7, 4.8):
                    with m.only(0, 1):
                        m.box([s * 7.75 + 1.10 * np.sin(t), 2.47, z + 1.10 * np.cos(t)], [0.16, 2.5, 0.16], "gun")
                with at(m, s * 7.75, 0, z):
                    studs(m, 0.98, 1.285, 20, 0.05)
                    studs(m, 3.98, 1.285, 20, 0.05)
        with m.only(0, 2), m.same(f"cable {s}"):
            m.hose([[s * 6.9, 1.25, -8.6], [s * 5.6, 1.35, -8.9], [s * 4.2, 1.15, -8.6], [s * 3.5, 1.05, -7.2]], 0.42, "copper_skin", 8)
    m.part = 1
    # The carriage: a round floor in the colour of the side, and two broad legs.
    big(m, [0, 1.0, 0], [(6.75, 0), (6.75, 0.75), (6.35, 1.0), (4.2, 1.45), (4.0, 1.9)], ["enamel", "enamel", "team", "enamel"], 36, "lead", (0, 1, 2, 3, 4), (0, 1, 2, 4))
    with m.baked():
        for n in around(m, 16, PI / 16):    # plates of the floor and of its wall
            m.gap([[0, 2.03, 6.25], [0, 2.44, 4.25]], [0, 1, 0.2], 0.07)
            m.gap([[0, 1.05, 6.76], [0, 1.70, 6.76]], [0, 0, 1], 0.07)
        studs(m, 2.02, 6.12, 64, 0.055, up=True)
        studs(m, 2.40, 4.42, 40, 0.055, up=True)
        studs(m, 1.38, 6.76, 64, 0.055)
        studs(m, 1.21, 7.65, 72, 0.055, up=True)
    with at(m, 0, 0, 0, PI), m.only(0, 1):    # steps up to the floor
        for y, z in ((0.85, 8.30), (1.20, 7.75), (1.55, 7.2)):
            m.box([1.6, y, z], [1.5, 0.14, 0.55], "gun", bottom=True)
        m.box([0, 2.62, 3.2], [2.2, 0.9, 1.0], "enamel", bevel=0.06)
        m.box([0, 3.10, 3.2], [1.9, 0.10, 0.8], "gun", bevel=0.03)
    leg = [(-4.4, 2.0), (-2.6, 4.6), (-1.5, 7.3), (-0.6, 8.3), (0.9, 8.3), (1.9, 7.3), (2.9, 4.6), (4.2, 2.0)]
    for s in (-1, 1):
        a, b = sorted((s * 2.75, s * 4.05))
        low, high = [[a, y, z] for z, y in leg], [[b, y, z] for z, y in leg]
        with m.same(f"leg {s}"):
            m.solid([high, low[::-1]] + [[low[n], low[(n + 1) % 8], high[(n + 1) % 8], high[n]] for n in range(8)], ["team"] * 2 + ["enamel"] * 8, 0.10)
        # Its side is a plate on ribs: a joint along the edge, bolts, two ribs, a lid; steps climb the back edge.
        inner = [(z * 0.86, 4.6 + (y - 4.6) * 0.88) for z, y in leg]
        m.gap([[s * 4.055, y, z] for z, y in inner], [s, 0, 0], 0.075, closed=True)
        for (za, ya), (zb, yb) in zip(leg, leg[1:] + leg[:1]):
            f = lambda z, y: [s * 4.05, 4.6 + (y - 4.6) * 0.94, z * 0.93]
            m.row(f(za, ya), f(zb, yb), [s, 0, 0], 0.42, 0.055)
        with m.only(0, 1):
            for z in (-1, 1):
                bar(m, [[s * 4.12, 2.35, z * 2.75], [s * 4.12, 5.35, z * 1.15]], [0, 0, 1], 0.34, 0.24, "enamel", ends=True)
            m.box([s * 4.08, 3.35, 0], [0.16, 1.35, 1.5], "gun", bottom=True, bevel=0.03)
            m.box([s * 4.14, 3.35, 0], [0.14, 1.10, 1.24], "enamel", bottom=True, bevel=0.03)
            m.box([s * 4.24, 3.35, 0.42], [0.08, 0.30, 0.10], "gun", bottom=True)
            for t in (0.12, 0.30, 0.48, 0.66, 0.84):
                y, z = 2.0 + 5.3 * t, -4.4 + 2.9 * t - 0.12
                m.box([s * 3.4, y, z], [0.95, 0.12, 0.34], "gun", bottom=True)
        with at(m, s * 4.0, 6.6, 0, s * PI / 2, PI / 2):
            studs(m, 0.555, 1.12, 14, 0.075, up=True)
        with m.same(f"hub {s}"):
            m.tube([s * 4.0, 6.6, 0], [s * 4.55, 6.6, 0], 1.45, "gun", 18, bevel=0.05)
            m.tube([s * 4.5, 6.6, 0], [s * 4.78, 6.6, 0], 0.80, "deep_light", 14)
    lean = 0.3007    # the shot leaves 13.5 m in front of the axle: see game/GunStrike.cs
    with at(m, 0, 6.6, 0, 0, -lean):
        with at(m, 0, 0, 0, 0, PI / 2):
            # The drum of copper, between two caps, and its light behind.
            big(m, [0, -7.2, 0], [(1.3, 0), (2.15, 0.25), (2.70, 0.95), (2.70, 1.35), (2.35, 1.40)], ["enamel", "team", "team", "gun"], 28, None, (0, 1, 2, 3, 4), (0, 2, 3, 4))
            m.disc([0, -7.21, 0], [0, -1, 0], 1.30, "deep_light", 16)
            big(m, [0, -5.85, 0], [(2.40, 0), (2.52, 1.4), (2.40, 2.85)], "copper_skin", 28, None, (0, 1, 2), (0, 2))
            big(m, [0, -3.02, 0], [(2.35, 0), (2.72, 0.05), (2.72, 0.75), (2.45, 1.3), (2.35, 3.2), (1.9, 4.4)], ["gun", "enamel", "enamel", "enamel", "enamel"], 28, "gun", (0, 1, 2, 3, 4, 5), (1, 2, 4, 5))
            studs(m, -5.98, 2.70, 36, 0.06)
            studs(m, -2.62, 2.72, 36, 0.06)
            studs(m, -0.9, 2.43, 30, 0.05)
            for n in around(m, 8, PI / 8):
                m.gap([[0, -6.90, 2.20], [0, -6.30, 2.68]], [0, -0.6, 0.7], 0.07)
                m.gap([[0, -1.65, 2.46], [0, 0.10, 2.36]], [0, 0, 1], 0.07)
            with m.only(0, 1):    # clamps over the wire, and handles behind
                for n in around(m, 4, PI / 4):
                    m.box([0, -4.42, 2.56], [0.42, 3.0, 0.24], "gun", bottom=True, bevel=0.04)
                for x in (-1.75, 1.75):
                    m.hose([[x, -7.0, -0.45], [x * 1.05, -7.42, -0.40], [x * 1.05, -7.42, 0.40], [x, -7.0, 0.45]], 0.075, "gun", 5)
        for z in (-6.0, -3.0):
            with m.only(0, 2):
                m.box([0, 2.62, z + 0.35], [1.5, 0.34, 1.0], "enamel", bevel=0.05)
    m.part = 2
    with at(m, 0, 6.6, 0, 0, -lean):
        spots = [0.4, 2.2, 5.0, 9.5, 11.6, 13.45]
        for s in (-1, 1):
            path = [[s * x, 0, z] for x, z in zip((1.05, 1.95, 2.25, 2.12, 2.12, 2.40), spots)]
            with m.same(f"rail {s}"):
                bar(m, path, UP, [1.9, 2.5, 2.7, 2.35, 2.3, 2.55], [1.0, 1.15, 1.20, 1.05, 1.05, 1.15], "team", 25, coarse=(0, 1, 2, 3, 5))
            # Joints across the rail, bolts along both edges, a pipe with the current and its clips on the outside.
            side = lambda z: float(np.interp(z, spots, (1.05, 1.95, 2.25, 2.12, 2.12, 2.40))) + float(np.interp(z, spots, [0.5, 0.575, 0.60, 0.525, 0.525, 0.575]))
            tall = lambda z: float(np.interp(z, spots, [0.95, 1.25, 1.35, 1.175, 1.15, 1.275]))
            for z in (2.4, 5.0, 6.2, 8.7, 10.0, 11.4):
                m.gap([[s * (side(z) + 0.004), -tall(z), z], [s * (side(z) + 0.004), tall(z), z]], [s, 0, 0], 0.075)
                m.gap([[s * (side(z) - 1.0), tall(z) + 0.004, z], [s * side(z), tall(z) + 0.004, z]], [0, 1, 0], 0.075)
            for z in np.arange(2.0, 11.7, 0.36):
                for y in (-1, 1):
                    m.bolts([[s * side(z), y * (tall(z) - 0.17), z]], [s, 0, 0], 0.050)
                m.bolts([[s * (side(z) - 0.16), tall(z), z]], [0, 1, 0], 0.050)
            with m.only(0, 1):
                m.hose([[s * (side(z) + 0.13), 0.42, z] for z in (1.6, 3.4, 5.0, 7.4, 9.5, 11.7)], 0.11, "bright_copper", 6)
                for z in (2.6, 5.6, 9.0, 11.0):
                    m.box([s * (side(z) + 0.10), 0.42, z], [0.30, 0.40, 0.26], "gun", bottom=True)
                for z in (4.4, 6.4, 8.4, 10.4):    # fins that cool the rail
                    m.box([s * (side(z) + 0.04), -0.42, z], [0.16, 0.86, 0.9], "gun", bottom=True)
            # A white keel on the outside, a head of white steel at the end, and light along the inside.
            with m.same(f"head {s}"):
                m.box([s * 2.33, 0, 12.55], [1.50, 2.95, 1.45], "enamel", bottom=True, bevel=0.10)
            with m.only(0, 2), m.same(f"light of the rail {s}"):
                m.box([s * 1.55, 0, 7.8], [0.16, 1.5, 9.8], "ray", bottom=True)
        # The lightning, in bends.
        r = np.random.default_rng(6)
        path = [[r.uniform(-0.36, 0.36), r.uniform(-0.30, 0.30), z] for z in np.linspace(1.2, 12.9, 9)]
        bar(m, path, UP, [0.9, 0.8, 1.0, 0.7, 0.95, 0.7, 0.9, 0.65, 0.35], [0.95, 0.85, 1.1, 0.8, 1.05, 0.8, 1.0, 0.75, 0.4], "lightning", 20, coarse=(0, 2, 3, 5, 6, 8))
        # Two clasps hold the rails together from below.
        for z in (3.6, 7.4):
            with m.same("clasp"):
                bar(m, [[-3.15, 0.75, z], [-2.9, -1.35, z], [-1.5, -1.95, z], [1.5, -1.95, z], [2.9, -1.35, z], [3.15, 0.75, z]], [0, 0, 1], 1.05, 0.5, "enamel", 25, coarse=(0, 1, 2, 3, 4, 5))
    m.part = 0
    return m


def copper_skin(s):
    """Thick wire of copper, turn beside turn, on a drum."""
    wire = np.sqrt(np.clip(1 - ((s.b / 0.36) % 1 * 2 - 1) ** 2, 0, 1))
    return np.array([0.94, 0.42, 0.11]) * (0.30 + 0.80 * wire)[..., None] * (0.9 + 0.2 * noise(s.P, 0.6, 409))[..., None], 0.35, 0.45, 0.04, 0.06 * wire


# ---- Pakistan: Monsoon Tower ----

def horn(m, s, grown, turns, material):
    """One horn: a bar with a sharp edge that is wound around itself. grown: (x, y, z, thick) from its root to its point."""
    grown = np.asarray(grown, float)
    fine = np.linspace(0, len(grown) - 1, 25)
    path = np.stack([np.interp(fine, np.arange(len(grown)), grown[:, k]) for k in range(4)], 1)
    for _ in range(3):    # softer bends
        path[1:-1] = (path[:-2] + 2 * path[1:-1] + path[2:]) / 4
    rows = []
    for n, (x, y, z, thick) in enumerate(path):
        way = path[min(n + 1, 24), :3] - path[max(n - 1, 0), :3]
        way /= np.linalg.norm(way)
        side = np.cross([0, 0, 1.0], way)
        side /= np.linalg.norm(side)
        front = np.cross(way, side)
        t0 = turns * 2 * PI * n / 24
        row = []
        for k in range(8):
            t = t0 + k * PI / 4
            far = thick / 2 * (1.22 if k % 4 == 0 else 0.80 if k % 2 else 0.86)
            row.append(np.array([x, y, z]) + (side * np.cos(t) + front * np.sin(t)) * far)
        rows.append([p * [s, 1, 1] for p in (row if s > 0 else row[::-1])])
    m.loft(rows, material, True, 38, coarse=(range(0, 25, 2), range(8)))


def monsoon_tower():
    """The two great wound horns of a markhor rise out of a pool of rain, and between them hangs a ball of storm."""
    m = Forge(1024, 404)
    eight = lambda r: ring(8, r, PI / 8)
    m.slab(eight(8.55), 0, 0.55, "sandstone", "sandstone", inset=0.012, bevel=0.06)
    rim(m, eight(8.0), 0.95, 0.5, 1.75, 0.6, "sandstone", "tile_team", "sandstone", 0.06)
    for n in around(m, 8, PI / 8):
        with m.same("post of the pool"):
            m.box([0, 1.25, 7.55], [1.15, 1.55, 1.15], "sandstone", bevel=0.06)
            m.lathe([0, 2.02, 7.55], [(0.42, 0), (0.50, 0.25), (0.32, 0.65), (0.02, 0.95)], "bright_copper", 8)
    m.part = 3
    big(m, [0, 0, 0], [(7.1, 1.12), (4.6, 1.02), (2.2, 0.92)], "monsoon", 32, None, (0, 1, 2), (0, 2))
    m.part = 0
    # The house in the pool: screens of cut stone with light behind them, and a roof of glazed tiles.
    m.slab(eight(3.75), 0.5, 1.6, "sandstone", "sandstone", bevel=0.05)
    m.slab(eight(3.25), 1.5, 4.4, "sandstone", "sandstone", high=eight(3.0), bevel=0.05)
    for n in around(m, 8):
        flat = np.cos(PI / 8)
        with m.same("screen"), m.only(0, 2):
            m.solid([[[-0.86, 1.95, 3.24 * flat + 0.02], [0.86, 1.95, 3.24 * flat + 0.02], [0.82, 3.95, 3.05 * flat + 0.03], [-0.82, 3.95, 3.05 * flat + 0.03]]], "jali")
    outer, inner = eight(4.05), eight(1.7)
    m.slab(eight(4.05), 4.25, 4.6, "sandstone", "sandstone", bevel=0.05, bottom=True)
    for n in range(8):
        k = (n + 1) % 8
        with m.same("tiles"), m.whole():
            m.face([[outer[n][0], 4.61, outer[n][1]], [outer[k][0], 4.61, outer[k][1]], [inner[k][0], 6.3, inner[k][1]], [inner[n][0], 6.3, inner[n][1]]], "tile_team")
    big(m, [0, 6.2, 0], [(1.75, 0), (1.55, 0.5), (0.72, 1.2), (0.48, 2.6), (0.42, 4.3), (1.05, 4.7), (1.25, 5.15)], ["bright_copper", "bright_copper", "bright_copper", "copper", "bright_copper", "bright_copper"], 16, "gun", (0, 1, 2, 4, 5, 6), (0, 2, 4, 6))
    # The horns.
    grown = [(1.75, 4.9, 0.1, 2.75), (3.3, 6.6, 0.3, 2.75), (5.0, 8.9, 0.6, 2.55), (6.05, 11.6, 0.75, 2.25), (6.15, 14.4, 0.55, 1.95), (5.45, 17.2, 0.15, 1.55), (4.55, 19.8, -0.35, 1.05), (4.35, 22.7, -0.75, 0.14)]
    for s in (-1, 1):
        horn(m, s, grown, 2.0, "horn_team")
        with at(m, s * 2.35, 5.45, 0.18, 0, 0, -s * 0.80), m.same("collar of the horn"):
            m.lathe([0, 0, 0], [(1.50, 0), (1.66, 0.12), (1.66, 0.55), (1.45, 0.68)], "bright_copper", 14)
    # The storm between them.
    ball(m, 0, 13.4, 0, 2.35, "storm_ball")
    r = np.random.default_rng(9)
    for s in (-1, 1):
        for k, (y0, y1, x1) in enumerate(((14.4, 16.4, 5.3), (13.1, 12.1, 5.2))):
            a, b = np.array([s * 2.0, y0, 0]), np.array([s * x1, y1, 0.5 if k else 0.2])
            path = [a + (b - a) * t + [0, 0 if t in (0, 1) else r.uniform(-0.6, 0.6), 0 if t in (0, 1) else r.uniform(-0.6, 0.6)] for t in (0, 0.33, 0.66, 1)]
            bar(m, path, [0, 0, 1], [0.42, 0.34, 0.28, 0.16], [0.42, 0.34, 0.28, 0.16], "ray_white")
    return m


def storm_ball(s):
    """A ball full of lightning: white threads in dark blue cloud."""
    n = smooth(0.13, 0.0, np.abs(noise(s.P, 1.1, 410) - 0.5))[..., None]
    cloud = noise(s.P, 1.6, 411)[..., None]
    return np.array([0.10, 0.34, 0.95]) * (0.55 + 0.75 * cloud) * (1 - n) + np.array([0.86, 0.96, 1.0]) * n, 0.5, 0.0, 0.50 + 0.30 * n[..., 0], 0


def ray_white(s):
    return np.broadcast_to(np.array([0.72, 0.92, 1.0]), s.P.shape), 0.3, 0.0, 0.85, 0


for _paint in (tar_black, copper_skin, storm_ball, ray_white):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"tar_black", "storm_ball", "ray_white"}

MODELS = {"orbital-uplink": (orbital_uplink, "buildings"), "submarine-pen": (submarine_pen, "buildings"), "thunder-gun": (thunder_gun, "buildings"), "monsoon-tower": (monsoon_tower, "buildings")}
