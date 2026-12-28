"""Soldiers. Their legs walk: 4 and 5 are the left thigh and shin, 6 and 7 the right ones, with the hips at 0.9 m and the knees
at 0.5 m. The left side is at x > 0. They are drawn larger than life, and small on the screen: so helmets, shoulders, packs and
weapons are a little too big, and their colours stand apart. Everything is made from tubes with changing thickness."""
import numpy as np

from kit import Forge
from make_models import UP, unit


def limb(m, points, sizes, material, sides=10, flat=1.0, square=2.0, ends=True):
    """A body along a line: at each point its half width, and its depth as a share of it (flat). square: 2 round, 4 almost a box."""
    points = np.asarray(points, float)
    sizes = [(s, s * flat) if np.isscalar(s) else s for s in sizes]
    rows, side = [], None
    for n, p in enumerate(points):
        way = unit(points[min(n + 1, len(points) - 1)] - points[max(n - 1, 0)])
        side = unit(np.cross(way, [0, 0, 1.0]) if side is None and abs(way[2]) < 0.9 else np.cross(way, UP) if side is None else side - way * (side @ way))
        other = np.cross(way, side)
        ring = []
        for t in np.linspace(0, 2 * np.pi, sides, endpoint=False):
            c, s = np.cos(t), np.sin(t)
            ring.append(p + side * sizes[n][0] * np.sign(c) * abs(c) ** (2 / square) + other * sizes[n][1] * np.sign(s) * abs(s) ** (2 / square))
        rows.append(ring)
    m.loft(rows, material, ends=ends, crease=75)


def pouch(m, at, size, material, turned=0.0, tilt=0.0, name=None):
    """A bag with a lid and a button."""
    m.place(*at, turned, tilt)
    w, h, d = np.array(size) / 2
    with m.same(name or f"pouch {size} {material}"):
        m.box([0, 0, 0], size, material, bottom=True, bevel=min(size) * 0.16)
        with m.baked():
            m.box([0, h * 0.62, d * 0.55], [w * 2.12, h * 0.85, d * 1.15], material)
            m.tube([0, h * 0.30, d * 1.1], [0, h * 0.30, d * 1.24], min(w, h) * 0.13, "gun", 8)
    m.place()


def leg(m, side, cloth, pad, boot, thigh_part, bag=True):
    """A leg that stands straight. side: 1 left, -1 right."""
    x = 0.128 * side
    m.part = thigh_part
    limb(m, [[x * 0.92, 0.99, -0.01], [x, 0.90, 0.0], [x, 0.74, 0.005], [x, 0.60, 0.01], [x, 0.49, 0.01]], [(0.105, 0.120), (0.108, 0.118), (0.096, 0.104), (0.080, 0.088), (0.074, 0.080)], cloth, 12)
    with m.baked():
        for y in (0.83, 0.70, 0.62):
            m.hose([[x + 0.10 * np.cos(t), y + 0.012 * np.sin(2 * t + y * 9), 0.105 * np.sin(t)] for t in np.linspace(0.3, 2.8, 7)], 0.012, cloth)
    if bag:
        pouch(m, [x + side * 0.105, 0.74, 0.0], (0.055, 0.17, 0.15), "strap", 0, 0, "thigh bag")
        limb(m, [[x, 0.795, 0.005], [x, 0.775, 0.005]], [(0.105, 0.112)] * 2, "strap", 12, ends=False)
    m.part = thigh_part + 1
    limb(m, [[x, 0.55, 0.01], [x, 0.44, 0.0], [x, 0.34, -0.012], [x, 0.24, -0.005]], [(0.073, 0.080), (0.074, 0.084), (0.072, 0.080), (0.060, 0.066)], cloth, 12)
    # The knee, a guard over the shin, and a boot with a thick sole.
    m.place(x, 0.52, 0.075)
    with m.same(f"knee {pad}"):
        limb(m, [[0, -0.085, -0.012], [0, -0.045, 0.008], [0, 0.0, 0.018], [0, 0.05, 0.008], [0, 0.085, -0.014]], [(0.045, 0.022), (0.066, 0.034), (0.072, 0.040), (0.064, 0.034), (0.040, 0.020)], pad, 10, square=2.8)
        with m.baked():
            m.hose([[-0.05, 0.03, 0.043], [0, 0.036, 0.062], [0.05, 0.03, 0.043]], 0.007, "gap")
    m.place(x, 0.35, 0.055)
    with m.same(f"shin {pad}"):
        limb(m, [[0, -0.09, 0.006], [0, 0.0, 0.016], [0, 0.085, 0.012]], [(0.046, 0.026), (0.056, 0.032), (0.058, 0.032)], pad, 10, square=3)
    m.place()
    limb(m, [[x, 0.27, -0.005], [x, 0.20, -0.005], [x, 0.13, -0.002]], [(0.070, 0.076), (0.066, 0.074), (0.062, 0.076)], boot, 12)
    foot = lambda z, w, h, y: [[x + side * 0.008 + w * np.sign(np.cos(t)) * abs(np.cos(t)) ** 0.75, y + h * np.sign(np.sin(t)) * abs(np.sin(t)) ** 0.75, z] for t in np.linspace(0, 2 * np.pi, 12, endpoint=False)]
    m.loft([foot(-0.095, 0.045, 0.060, 0.085), foot(-0.070, 0.058, 0.075, 0.095), foot(0.0, 0.060, 0.072, 0.095), foot(0.08, 0.062, 0.052, 0.078), foot(0.15, 0.058, 0.040, 0.066), foot(0.190, 0.036, 0.026, 0.056)], boot, crease=75)
    m.box([x + side * 0.008, 0.018, 0.045], [0.108, 0.026, 0.262], "rubber", bevel=0.012)
    with m.baked():
        for k in range(5):
            m.tube([x - 0.030, 0.115 + k * 0.028, 0.066 - k * 0.002 + (0.02 if k == 0 else 0)], [x + 0.030, 0.121 + k * 0.028, 0.066 - k * 0.002 + (0.02 if k == 0 else 0)], 0.007, "strap", 6)
    m.part = 0


def arm(m, shoulder, elbow, wrist, hand, cloth, glove, guard=None):
    """An arm with its glove. hand: where the fingers are."""
    a, b, c, h = (np.asarray(p, float) for p in (shoulder, elbow, wrist, hand))
    bend = b + unit(b - (a + c) / 2) * 0.012
    limb(m, [a, a * 0.5 + b * 0.5, a * 0.12 + b * 0.88, bend, b * 0.85 + c * 0.15, b * 0.45 + c * 0.55, c], [0.074, 0.066, 0.058, 0.060, 0.058, 0.052, 0.040], cloth, 10)
    limb(m, [b * 0.10 + c * 0.90, c, c * 0.45 + h * 0.55, h], [0.046, 0.047, (0.050, 0.036), (0.040, 0.030)], glove, 10)
    with m.baked():
        side = unit(np.cross(h - c, UP))
        for k in (-0.6, -0.2, 0.2, 0.6):
            p = h + side * k * 0.055
            m.hose([p - unit(h - c) * 0.03, p + unit(h - c) * 0.02, p + unit(h - c) * 0.032 - UP * 0.022], 0.012, glove, 8)
        for t in (0.35, 0.65):
            p = a * (1 - t) + b * t
            m.hose([p + 0.066 * (unit(np.cross(b - a, UP)) * np.cos(u) + unit(np.cross(b - a, np.cross(b - a, UP))) * np.sin(u)) for u in np.linspace(0, 4.5, 8)], 0.010, cloth)
    if guard:
        limb(m, [b * 0.75 + c * 0.25, b * 0.5 + c * 0.5, b * 0.22 + c * 0.78], [0.064, 0.066, 0.056], guard, 10, ends=False)
        limb(m, [bend + unit(bend - (a + c) / 2) * -0.03, bend + unit(bend - (a + c) / 2) * 0.035], [0.055, 0.035], guard, 8)


def rifle(m, at, way, roll=0.0):
    """A short rifle of today. at: its grip; way: where it points."""
    way = unit(way)
    m.at, before = np.asarray(at, float), (m.at, m.way)
    side = unit(np.cross(UP, way))
    m.way = np.stack([side, np.cross(way, side), way], 1)
    m.box([0, 0.055, 0.03], [0.052, 0.085, 0.30], "gun", bottom=True, bevel=0.010)
    m.box([0, 0.062, 0.31], [0.056, 0.074, 0.30], "gunmetal", bottom=True, bevel=0.014)
    m.tube([0, 0.07, 0.44], [0, 0.07, 0.70], 0.014, "gun", 8)
    m.tube([0, 0.07, 0.66], [0, 0.07, 0.75], 0.022, "gun", 8)
    m.box([0, -0.02, 0.0], [0.042, 0.11, 0.055], "gun", bottom=True, bevel=0.010, shift=(0, 0.02))
    m.box([0, -0.045, 0.125], [0.040, 0.17, 0.075], "gunmetal", bottom=True, bevel=0.010, shift=(0, -0.025))
    m.box([0, 0.045, -0.21], [0.046, 0.105, 0.19], "gunmetal", bottom=True, bevel=0.016)
    m.tube([0, 0.115, 0.0], [0, 0.115, 0.15], 0.030, "gun", 10)
    m.disc([0, 0.115, 0.152], [0, 0, 1], 0.024, "lens", 10)
    with m.baked():
        for z in np.arange(0.18, 0.45, 0.024):
            m.box([0, 0.102, z], [0.030, 0.012, 0.012], "gun")
            m.box([0.029, 0.062, z], [0.004, 0.035, 0.010], "gap")
            m.box([-0.029, 0.062, z], [0.004, 0.035, 0.010], "gap")
    m.at, m.way = before


def head(m, helmet, trim):
    """A face behind dark glasses under a helmet with its rail, lamp and microphone."""
    limb(m, [[0, 1.50, -0.005], [0, 1.60, 0.005]], [0.062, 0.058], "skin", 10)
    limb(m, [[0, 1.565, 0.022], [0, 1.60, 0.022], [0, 1.66, 0.012], [0, 1.74, 0.0], [0, 1.80, -0.005]], [(0.046, 0.056), (0.068, 0.082), (0.080, 0.096), (0.082, 0.098), (0.060, 0.075)], "skin", 14)
    with m.baked():
        limb(m, [[0, 1.655, 0.118], [0, 1.690, 0.100]], [(0.017, 0.015), (0.010, 0.010)], "skin", 8)
        m.box([0, 1.618, 0.100], [0.045, 0.006, 0.02], "lip")
    # The helmet is a dome that is cut higher over the face than at the back.
    rings = []
    for k, t in enumerate(np.linspace(0, 1, 7)):
        ring = []
        for u in np.linspace(0, 2 * np.pi, 16, endpoint=False):
            front = np.sin(u) * -1
            rim = 1.705 + 0.012 * front if front > 0 else 1.705 + 0.045 * front
            y = rim + (1.862 - rim) * np.sin(t * np.pi / 2)
            r = np.cos(t * np.pi / 2) ** 0.72 if t < 1 else 0.02
            ring.append([0.128 * r * np.cos(u), y, -0.008 - 0.150 * r * np.sin(u)])
        rings.append(ring)
    m.sheet(rings, helmet, True, 70)
    inner = [[[p[0] * 0.94, p[1] + 0.004, (p[2] + 0.008) * 0.94 - 0.008] for p in rings[0]], rings[0]]
    m.sheet(inner, "gun", True, 70)
    with m.baked():
        m.hose([[*p] for p in rings[0]] + [rings[0][0]], 0.008, trim)
        for side in (-1, 1):
            m.box([side * 0.126, 1.755, -0.01], [0.018, 0.024, 0.13], "gun")
        m.box([0, 1.80, 0.128], [0.045, 0.05, 0.03], "gun")
    for side in (-1, 1):
        with m.same("ear"):
            m.tube([side * 0.075, 1.675, -0.008], [side * 0.118, 1.675, -0.008], 0.042, "gun", 10, bevel=0.010)
    # Glasses from one side to the other.
    band = lambda y, r: [[r * 0.092 * np.sin(u), y, 0.006 + r * 0.108 * np.cos(u)] for u in np.linspace(-1.25, 1.25, 7)]
    m.sheet([band(1.655, 1.0), band(1.675, 1.10), band(1.735, 1.12)], "visor", crease=80, coarse=(range(3), range(0, 7, 2)))
    m.hose([[0.115, 1.66, 0.01], [0.105, 1.625, 0.06], [0.045, 1.60, 0.115]], 0.007, "gun", 5)


def riflemen():
    """NATO's riflemen: white armour over blue cloth, a helmet with dark glasses, a small pack with a radio, and a short rifle held across the chest."""
    m = Forge(1024, 91)
    for side, part in ((1, 4), (-1, 6)):
        leg(m, side, "uniform", "armour", "boots", part)
    # Hips, belly and chest.
    limb(m, [[0, 0.90, -0.005], [0, 0.97, -0.005], [0, 1.05, 0.0], [0, 1.16, 0.0], [0, 1.30, 0.0], [0, 1.42, -0.01], [0, 1.50, -0.02], [0, 1.54, -0.015]],
         [(0.170, 0.118), (0.182, 0.128), (0.165, 0.118), (0.168, 0.120), (0.198, 0.135), (0.205, 0.128), (0.130, 0.095), (0.075, 0.075)], "uniform", 14, square=2.4)
    limb(m, [[0, 0.995, -0.003], [0, 1.045, 0.0]], [(0.190, 0.136), (0.180, 0.130)], "strap", 14, square=2.4, ends=False)
    m.box([0, 1.02, 0.135], [0.06, 0.05, 0.02], "gun", bevel=0.006)
    # The vest: a plate in front and one behind, straps over the shoulders, a band around the belly.
    limb(m, [[0, 1.10, 0.0], [0, 1.18, 0.0], [0, 1.24, 0.0]], [(0.182, 0.136), (0.186, 0.140), (0.196, 0.144)], "strap", 14, square=2.6, ends=False)
    plate = lambda z, w, h, y: [[w * np.sign(np.cos(t)) * abs(np.cos(t)) ** 0.62, y + h * np.sign(np.sin(t)) * abs(np.sin(t)) ** 0.62 * (1.0 if np.sin(t) < 0 else 1.0 - 0.25 * abs(np.cos(t))), z - 0.12 * (w * np.cos(t)) ** 2 / 0.03] for t in np.linspace(0, 2 * np.pi, 14, endpoint=False)]
    m.loft([plate(0.120, 0.150, 0.145, 1.325), plate(0.160, 0.148, 0.143, 1.325), plate(0.178, 0.125, 0.118, 1.325)], "armour", crease=70)
    m.loft([[[-p[0], p[1], -p[2]] for p in plate(0.110, 0.160, 0.160, 1.33)], [[-p[0], p[1], -p[2]] for p in plate(0.150, 0.155, 0.155, 1.33)]][::1], "armour", crease=70)
    with m.baked():
        m.hose([[-0.115, 1.375, 0.158], [0, 1.385, 0.182], [0.115, 1.375, 0.158]], 0.006, "gap")
        m.hose([[0, 1.385, 0.182], [0, 1.44, 0.176]], 0.006, "gap")
    for side in (-1, 1):
        with m.same("shoulder strap"):
            limb(m, [[side * 0.105, 1.44, 0.140], [side * 0.112, 1.515, 0.075], [side * 0.112, 1.530, 0.0], [side * 0.112, 1.505, -0.085], [side * 0.105, 1.44, -0.140]], [(0.030, 0.012)] * 5, "strap", 6)
    for n, x in enumerate((-0.098, 0.0, 0.098)):
        pouch(m, [x, 1.155, 0.168 - 0.018 * (x != 0)], (0.082, 0.125, 0.055), "strap", x * 2.2, 0, "magazines")
    pouch(m, [-0.185, 1.06, 0.045], (0.055, 0.12, 0.09), "strap", 0, 0, "side bag")
    pouch(m, [0.185, 1.06, 0.045], (0.055, 0.12, 0.09), "strap", 0, 0, "side bag")
    m.box([0.09, 1.42, 0.165], [0.05, 0.075, 0.028], "gun", bevel=0.008)
    # Shoulder pads in the colour of the side: they are what one sees from above.
    for side in (-1, 1):
        rings = [[[side * (0.180 + r * 0.105 * np.sin(k)) + side * 0.0, 1.455 + 0.085 * np.cos(k) - 0.02 * r, 0.02 * side + z] for z in (-0.092 * w, -0.07 * w, 0.0, 0.07 * w, 0.092 * w)] for k, r, w in ((0.0, 1, 0.75), (0.5, 1, 0.95), (1.0, 1, 1.05), (1.6, 1, 1.05), (2.15, 1, 0.9))]
        rings = rings if side > 0 else [row[::-1] for row in rings]
        m.sheet(rings, "team", crease=80, coarse=(range(5), range(0, 5, 2)))
        m.sheet([[[p[0] - side * 0.012, p[1] - 0.012, p[2]] for p in row] for row in rings[::-1]], "gun", crease=80, coarse=(range(5), range(0, 5, 2)))
    head(m, "armour", "gun")
    # A stripe in the colour of the side over the helmet, and one around the arm.
    m.sheet([[[x, 1.866 - 0.158 * (1 - np.cos(k)) * 0.95 + 0.002, -0.008 - 0.152 * np.sin(k)] for x in (-0.028, 0.028)][::-1] for k in np.linspace(-1.05, 1.15, 8)], "team", crease=80, coarse=(range(0, 8), range(2)))
    # The pack: bag, bed roll, radio with its aerial, and a bottle.
    m.box([0, 1.305, -0.225], [0.30, 0.33, 0.145], "armour", bottom=True, bevel=0.035)
    m.box([0, 1.225, -0.310], [0.22, 0.15, 0.055], "strap", bottom=True, bevel=0.018)
    with m.baked():
        m.box([0, 1.40, -0.300], [0.28, 0.015, 0.02], "strap")
        for x in (-0.09, 0.09):
            m.box([x, 1.31, -0.302], [0.028, 0.32, 0.012], "strap")
            m.box([x, 1.36, -0.312], [0.036, 0.03, 0.014], "gun")
    limb(m, [[-0.165, 1.505, -0.225], [-0.155, 1.505, -0.225], [0.155, 1.505, -0.225], [0.165, 1.505, -0.225]], [0.045, 0.060, 0.060, 0.045], "team", 10)
    with m.baked():
        for x in (-0.09, 0.09):
            limb(m, [[x - 0.012, 1.505, -0.225], [x + 0.012, 1.505, -0.225]], [0.064, 0.064], "strap", 14)
    with m.thin():
        m.tube([0.135, 1.44, -0.27], [0.150, 1.96, -0.31], 0.006, "gun", 4, thin=0.004)
    # The rifle across the chest, and both hands on it.
    grip, way = np.array([-0.115, 1.165, 0.235]), np.array([0.13, -0.17, 0.83])
    arm(m, (-0.215, 1.44, -0.02), (-0.285, 1.17, 0.02), (-0.165, 1.150, 0.185), (-0.118, 1.155, 0.235), "uniform", "strap", "armour")
    front = grip + unit(way) * 0.30
    arm(m, (0.215, 1.43, 0.02), (0.235, 1.185, 0.215), (0.035, 1.125, 0.470), tuple(front + [0.004, -0.005, 0.0]), "uniform", "strap", "armour")
    rifle(m, grip, way)
    return m


MODELS = {"riflemen": (riflemen, "units", 1.65)}
