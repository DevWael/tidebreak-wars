"""Units of the Soviet Union: low and round, heavy riveted plates in warm grey, dark thick guns with brass bands, engines and exhausts in the open.

Three tones are enough from the height of play: light upper plates ("bone"), a middle one below ("drab"), and dark for guns, tracks and engines.
The colour of the side lies in one or two large fields."""
import numpy as np

import details as d
import paints
import parts
import soviet as so
from kit import Forge
from make_models import UP, noise, smooth, unit
from tanks import running_gear
from trucks import drum, prism

TURN = 2 * np.pi


# ---- Paint ----

def plates(s, base):
    """Thick paint on iron, with rust that runs down from its seams."""
    colour, *rest = paints.enamel(s, base)
    rust = smooth(0.64, 0.84, noise(s.P * [1, 0.35, 1], 0.55, 131)) * 0.30
    return colour * (1 - rust[..., None]) + np.array([0.42, 0.33, 0.23]) * rust[..., None], *rest


def bone(s):
    return plates(s, (0.60, 0.575, 0.51))


def drab(s):
    return plates(s, (0.385, 0.365, 0.32))


def iron(s):
    """Dark cast iron, nearly black."""
    return np.array([0.100, 0.102, 0.108]) * (0.85 + 0.30 * noise(s.P, 0.8, 132))[..., None], 0.55, 0.5, 0, 0


for _paint in (bone, drab, iron):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"bone", "drab"}
paints.BARE["iron"] = 0.6


# ---- Shapes ----

def cast(m, z, rows, material, n=16, cap=None, crease=30, square=2.3, coarse=None):
    """A round body that stands, longer than wide. rows: height, half its width, how far it reaches to the front and to the back of z."""
    grid = []
    for y, wide, front, back in rows:
        row = []
        for t in np.arange(n) * TURN / n:
            a, b = np.sin(t), np.cos(t)
            row.append([wide * np.sign(a) * abs(a) ** (2 / square), y, z + (front if b > 0 else back) * np.sign(b) * abs(b) ** (2 / square)])
        grid.append(row)
    m.sheet(grid, material, True, crease, coarse=(range(len(rows)), coarse or range(n)))
    if cap:
        m.face(grid[-1], cap, coarse=coarse)
    return grid


def rivets(m, ring, normal=UP, step=0.30, radius=0.03, by=0.10):
    """Bolts along the edge of a flat piece, a little inside."""
    ring = np.asarray(ring, float)
    middle = ring.mean(0)
    ring = ring + np.array([unit(middle - p) for p in ring]) * by
    for a, b in zip(ring, np.roll(ring, -1, 0)):
        m.row(a, b, normal, step, radius)


def exhaust(m, x, y0, y1, z, r, sides=14, name="exhaust"):
    """A fat pipe that stands, with bands and fire in its mouth."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y0, z], [(r * 1.25, 0), (r * 1.25, 0.12), (r, 0.18), (r, y1 - y0 - 0.34), (r * 1.28, y1 - y0 - 0.26), (r * 1.28, y1 - y0), (r * 0.98, y1 - y0)], "iron", sides)
        so.fire(m, x, y1 - 0.02, z, r * 0.99, sides)
        with m.baked():
            for t in (0.35, 0.62):
                m.lathe([x, y0 + (y1 - y0) * t, z], [(r * 0.98, -0.06), (r * 1.10, -0.05), (r * 1.10, 0.05), (r * 0.98, 0.06)], "gilt", 24)
    with m.only(3):
        m.lathe([x, y0, z], [(r, 0), (r * 1.2, y1 - y0)], "iron", 6)
        so.fire(m, x, y1 - 0.02, z, r * 0.99, 6)


# ---- Tanks and trucks ----

def bulwark():
    """The heavy tank: a round cast turret on a hull as broad as a house, two thick guns, a nose like a plough, and an engine that stands in the open."""
    m = Forge(1024, 51)
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 2.64, [3.10, 1.86, 0.62, -0.62, -1.86, -3.10], 0.47, 1.12, (4.20, 0.86), (-4.52, 0.84), 0.42, dark=True)
        # The guard over the track: broad and light, and bent down in front. Both ends of the track stay free.
        m.box([2.55, 1.48, -0.55], [1.24, 0.17, 7.30], "bone", bottom=True, bevel=0.03)
        bend = [(3.10, 1.565), (3.52, 1.50), (3.86, 1.34), (4.04, 1.14)]
        m.sheet([[[3.17, y, z] for z, y in bend], [[1.93, y, z] for z, y in bend]], "bone", crease=60, coarse=(range(2), (0, 2, 3)))
        m.sheet([[[3.17, y, z] for z, y in bend], [[3.17, y - 0.17, z - 0.06] for z, y in bend]][::-1], "drab", crease=60, coarse=(range(2), (0, 2, 3)))
        for z in (2.95, 1.35, -0.25, -1.85, -3.45):
            m.gap([[1.98, 1.567, z], [3.14, 1.567, z]], UP, 0.045)
        m.row([3.08, 1.565, 3.0], [3.08, 1.565, -4.1], UP, 0.27, 0.030)
        # Skirts: heavy plates with rivets, in the middle tone.
        for z0, z1 in ((2.90, 1.42), (1.28, -0.18), (-0.32, -1.78), (-1.92, -3.40)):
            x = 3.13
            face = [[x + 0.12, 0.70, z0 - 0.14], [x + 0.12, 0.70, z1 + 0.14], [x + 0.12, 1.40, z1], [x + 0.12, 1.40, z0]]
            back = [[x, p[1], p[2]] for p in face]
            m.solid([face] + [[back[k], back[(k + 1) % 4], face[(k + 1) % 4], face[k]] for k in range(4)], "drab", 0.03)
            rivets(m, face, [1, 0, 0], 0.26, 0.032)
        # Lockers behind and a lamp in front.
        with m.only(0, 2):
            m.box([2.62, 1.72, -3.55], [0.86, 0.34, 1.10], "drab", bevel=0.04)
        m.gap([[2.20, 1.892, -3.55], [3.04, 1.892, -3.55]], UP, 0.035)
        d.lamp(m, 1.72, 1.52, 3.62, 0.30, 0.22)
        with m.only(0, 1):
            m.hose([[0.80, 0.70, 3.86], [0.80, 0.62, 4.16], [0.80, 0.78, 4.22], [0.80, 0.88, 4.06]], 0.06, "gun", 7)
        # The exhausts, and drums of fuel across the stern.
        exhaust(m, 1.12, 1.80, 3.10, -3.86, 0.29)
        with m.same("drum"):
            m.tube([0.14, 1.34, -4.58], [1.72, 1.34, -4.58], 0.42, "team", 14, bevel=0.05)
        with m.baked():
            for t in (0.42, 0.93, 1.44):
                m.tube([t - 0.05, 1.34, -4.58], [t + 0.05, 1.34, -4.58], 0.455, "iron", 24)
        parts.lamp(m, 1.95, 1.15, -4.36, 0.08, "tail", -1, "red")
    # The hull. Its nose is a plough: two plates in the colour of the side that meet in a ridge.
    m.box([0, 0.80, -0.2], [4.16, 0.74, 7.6], "dark", bottom=True)
    prism(m, [(3.70, 1.12, 2.02), (-4.20, 1.12, 2.02), (-4.12, 1.88, 1.96), (1.50, 1.88, 1.96)], "drab", 0.05)
    n0, s0, t0, u0 = np.array([0, 1.05, 4.62]), np.array([2.06, 1.15, 3.74]), np.array([0, 1.93, 2.0]), np.array([2.06, 1.93, 1.47])
    flip = lambda p: p * [-1, 1, 1]
    low = np.array([0, -0.62, -0.75])
    m.solid([[n0, s0, u0, t0], [flip(s0), n0, t0, flip(u0)]], "team", 0.045)
    m.solid([[n0 + low, s0 + low, s0, n0], [flip(s0) + low, n0 + low, n0, flip(s0)]], "drab", 0.03)
    for _ in m.both("nose"):
        rivets(m, [n0, s0, u0, t0], np.cross(s0 - n0, t0 - n0), 0.30, 0.036, 0.16)
        m.weld([n0 + [0.02, 0.03, 0], s0 + [-0.05, 0.03, 0]], 0.035, "drab")
    d.hatch(m, 0.0, 1.90, 1.98, 0.30, scopes=3)
    # The engine: louvres between the exhausts, dark over the whole width.
    m.box([0, 1.90, -3.72], [2.90, 0.10, 0.94], "iron", bevel=0.03)
    d.louvres(m, [[-0.66, 1.955, -3.36], [0.66, 1.955, -3.36], [0.66, 1.955, -4.10], [-0.66, 1.955, -4.10]], count=6, deep=0.07, frame=0.05, material="drab")
    d.cable(m, [[-1.80, 1.93, 1.2], [-1.86, 1.93, 0.2], [-1.86, 1.93, -1.4], [-1.76, 1.93, -3.0]], 0.045)

    m.part = 1
    # The turret: cast in one piece, round, its widest line low. The roof is one large field in the colour of the side.
    z = -0.45
    cast(m, z, [(1.92, 1.72, 1.85, 1.95), (2.04, 1.80, 1.94, 2.05)], "gun", 16)
    cast(m, z, [(2.02, 1.84, 2.00, 2.10), (2.26, 2.16, 2.34, 2.46)], "drab", 16)
    cast(m, z, [(2.26, 2.16, 2.34, 2.46), (2.48, 2.20, 2.38, 2.50), (2.74, 2.08, 2.18, 2.38), (2.98, 1.80, 1.80, 2.12), (3.06, 1.68, 1.66, 2.00)], "bone", 16, cap="bone")
    roof = cast(m, z, [(3.02, 1.56, 1.52, 1.88), (3.14, 1.56, 1.52, 1.88), (3.17, 1.52, 1.48, 1.84)], "team", 16, cap="team")
    rivets(m, roof[-1], UP, 0.32, 0.036, 0.13)
    # The seam where the two halves of the casting met, and lifting eyes.
    m.weld([[2.225 * np.sin(t), 2.44, z + (2.40 if np.cos(t) > 0 else 2.52) * np.cos(t)] for t in np.linspace(0, TURN, 41)], 0.028, "drab")
    for x, zz in ((1.62, 0.55), (-1.62, 0.55), (1.60, -1.75), (-1.60, -1.75)):
        with m.only(0, 1):
            m.hose([[x, 2.92, zz - 0.13], [x * 1.05, 3.10, zz - 0.08], [x * 1.05, 3.10, zz + 0.08], [x, 2.92, zz + 0.13]], 0.035, "gun", 6)
    so.star(m, 0, 3.165, -1.62, 0.56, thick=0.03)
    # The commander's tower on the left, a flat hatch on the right.
    with m.only(0, 2):
        m.lathe([-0.74, 3.14, -0.58], [(0.52, 0), (0.50, 0.30), (0.40, 0.38)], ["bone", "gun"], 14, cap="gun")
    with m.only(3):
        m.lathe([-0.74, 3.14, -0.58], [(0.52, 0), (0.44, 0.36)], "bone", 7, cap="gun")
    with m.baked():
        for t in np.arange(8) * TURN / 8:
            m.place(-0.74, 3.30, -0.58, t)
            m.box([0, 0, 0.50], [0.22, 0.13, 0.06], "lens")
        m.place()
    d.hatch(m, 0.72, 3.16, -0.42, 0.34, scopes=0)
    m.place(-0.74, 3.74, -0.20)
    with m.thin():
        parts.machine_gun(m, 0, 0, 0, 1.4)
    m.place()
    # The gunner's eye, and a searchlight on the right shoulder.
    with m.only(0, 2):
        m.box([0.62, 3.30, 0.52], [0.42, 0.30, 0.50], "gun", bevel=0.04)
        m.face([[0.46, 3.21, 0.776], [0.78, 3.21, 0.776], [0.78, 3.40, 0.776], [0.46, 3.40, 0.776]], "lens")
    with m.only(0, 2):
        drum(m, 1.62, 3.10, [(0.42, 0.16), (0.60, 0.27), (0.82, 0.29)], "gun", 12, front="lantern")
    for _ in m.both("flank"):
        parts.smoke_launchers(m, 2.02, 2.50, 0.55, 1)
        parts.aerial(m, 1.18, 3.06, -2.05, 1.9, (0.06, -0.16))
    # What the crew takes along, behind.
    m.box([0, 2.52, -2.94], [2.30, 0.62, 0.66], "gun", bottom=True, bevel=0.05, taper=(0.94, 0.90))
    d.roll(m, [-1.05, 2.98, -2.94], [0.12, 2.98, -2.94], 0.19)
    d.crate(m, 0.62, 2.83, -2.94, (0.74, 0.32, 0.46), "green")
    # The mantlet: a thick drum that lies across the front, with two dark collars.
    m.tube([-1.34, 2.66, 1.52], [1.34, 2.66, 1.52], 0.56, "bone", 16, bevel=0.06)
    with m.baked():
        for x in (-1.0, 0, 1.0):
            m.tube([x - 0.035, 2.66, 1.52], [x + 0.035, 2.66, 1.52], 0.575, "seam", 32)
    m.part = 2
    y = 2.68
    for x in (-0.5, 0.5):
        with m.same("gun"):
            m.place(x, 0, 0)
            with m.only(0, 2):
                drum(m, 0, y, [(1.84, 0.33), (2.72, 0.33), (2.80, 0.27)], "iron", 14)
                drum(m, 0, y, [(2.80, 0.30), (3.02, 0.30)], "gilt", 14)
                drum(m, 0, y, [(3.02, 0.26), (4.10, 0.245), (4.16, 0.30), (4.72, 0.30), (4.78, 0.24), (5.60, 0.23)], "iron", 14)
                drum(m, 0, y, [(5.52, 0.27), (5.60, 0.36), (6.62, 0.36), (6.70, 0.32)], "iron", 14, front="iron", back="iron")
            with m.only(3):
                drum(m, 0, y, [(1.84, 0.33), (2.80, 0.30)], "iron", 6)
                drum(m, 0, y, [(2.80, 0.26), (5.60, 0.25)], "iron", 6)
                drum(m, 0, y, [(5.60, 0.36), (6.70, 0.36)], "iron", 6, front="iron", back="iron")
            m.disc([0, y, 6.706], [0, 0, 1], 0.19, "black", 12)
            with m.baked():
                for z in (5.86, 6.12, 6.38):
                    m.tube([-0.40, y, z], [0.40, y, z], 0.085, "black", 12)
                    m.tube([0, y - 0.40, z], [0, y + 0.40, z], 0.085, "black", 12)
            m.place()
    m.part = 0
    for side in (-1, 1):
        so.number(m, "07", [side * 2.13, 2.62, -1.25], [side, 0.35, -0.2], [0, 1, 0], 0.46)
    return m


MODELS = {"bulwark": (bulwark, "units")}
