"""Units of the Soviet Union: low and round, dark at first sight: warm steel with rust and worn edges, thick guns with brass bands, engines and exhausts in the open.

Three tones are enough from the height of play: dark steel ("forged", and "lowsteel" below it), which the shader does not take for paint, so that no country
paints it white; the colour of the side in large whole fields, a third of what is seen from above; and one or two plates ("bone") that wear the coat of
the country, never more than a fifth."""
import sys
from contextlib import contextmanager
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))    # tools/models has a file ships.py too
import details as d  # noqa: E402
import gear as g  # noqa: E402
import paints
import wear
import model_parts as parts
import soviet as so
from kit import Forge
from make_models import UP, lines, noise, smooth, unit
from ships import rail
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


def steel_of(s, base):
    """Bare warm steel. Its blue stays below 0.235: what is brighter there is paint for unit.gdshader. The rust holds enough green, or it would take the colour of the side."""
    rust = smooth(0.56, 0.78, noise(s.P * [1, 0.5, 1], 0.75, 134)) * 0.55
    colour = np.array(base) * (0.90 + 0.20 * noise(s.P, 1.2, 135))[..., None]
    return colour * (1 - rust[..., None]) + np.array([0.345, 0.265, 0.165]) * rust[..., None], 0.62, 0.25, 0, 0


def forged(s):
    return steel_of(s, (0.340, 0.305, 0.232))


def lowsteel(s):
    return steel_of(s, (0.285, 0.255, 0.195))


def iron(s):
    """Dark cast iron, nearly black."""
    return np.array([0.100, 0.102, 0.108]) * (0.85 + 0.30 * noise(s.P, 0.8, 132))[..., None], 0.55, 0.5, 0, 0


def darksteel(s):
    """Bare plates with seams, so dark that they wear no coat of a country."""
    seam = np.maximum(lines(s.P[..., 2], 3.1, 0.12), lines(s.a, 2.4, 0.10))
    return np.array([0.222, 0.224, 0.232]) * ((0.86 + 0.26 * noise(s.P, 2.4, 133)) * (1 - 0.40 * seam))[..., None], 0.60, 0.3, 0, -0.01 * seam


for _paint in (bone, drab, forged, lowsteel, iron, darksteel):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"bone", "drab"}
paints.BARE |= dict(iron=0.6, forged=0.6, lowsteel=0.6)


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


def rivets(m, ring, normal=UP, step=0.30, radius=0.03, by=0.10, material="bolt"):
    """Bolts along the edge of a flat piece, a little inside."""
    ring = np.asarray(ring, float)
    middle = ring.mean(0)
    ring = ring + np.array([unit(middle - p) for p in ring]) * by
    for a, b in zip(ring, np.roll(ring, -1, 0)):
        m.row(a, b, normal, step, radius, material)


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


def star(m, x, y, z, radius, high=0.10, bend=0.0):
    """A plain gold star that lies on a roof, its point to the front. bend: the radius of a round back under it. The coarsest level keeps its upper side,
    because gold on a field in the colour of the side cannot come from the picture alone."""
    points = [(x + radius * r * np.sin(t), z + radius * r * np.cos(t)) for t, r in zip(np.arange(10) * TURN / 10, [1, 0.42] * 5)]
    drop = lambda px: y - (bend - np.sqrt(max(0.0, bend ** 2 - (px - x) ** 2)))
    for first, last in ((0, 2), (3, 3)):
        with m.only(first, last):
            for k in range(10):
                (ax, az), (bx, bz) = points[k], points[(k + 1) % 10]
                a, b, up = np.array([ax, drop(ax), az]), np.array([bx, drop(bx), bz]), np.array([0, high, 0])
                m.solid(([[a - up, b - up, b + up, a + up]] if first == 0 else []) + [[a + up, b + up, [x, y + high * 2.6, z]]], "gilt")


# ---- Tanks and trucks ----

def bulwark():
    """The heavy tank: a round cast turret on a hull as broad as a house, two thick guns, a nose like a plough, and an engine that stands in the open."""
    m = Forge(1024, 51)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 2.64, [3.10, 1.86, 0.62, -0.62, -1.86, -3.10], 0.47, 1.12, (4.20, 0.86), (-4.52, 0.84), 0.42)
        # The guard over the track: broad and light, and bent down in front. Both ends of the track stay free.
        m.box([2.55, 1.48, -0.55], [1.24, 0.17, 7.30], "forged", bottom=True, bevel=0.03)
        bend = [(3.10, 1.565), (3.52, 1.50), (3.86, 1.34), (4.04, 1.14)]
        m.sheet([[[1.93, y, z] for z, y in bend], [[3.17, y, z] for z, y in bend]], "team", crease=60, coarse=(range(2), (0, 2, 3)))
        m.sheet([[[3.17, y, z] for z, y in bend], [[3.17, y - 0.17, z - 0.06] for z, y in bend]], "lowsteel", crease=60, coarse=(range(2), (0, 2, 3)))
        for z in (2.95, 1.35, -0.25, -1.85, -3.45):
            m.gap([[1.98, 1.567, z], [3.14, 1.567, z]], UP, 0.045)
        m.row([3.08, 1.565, 3.0], [3.08, 1.565, -4.1], UP, 0.27, 0.030, "forged")
        # Skirts: heavy plates with rivets, in the middle tone.
        for z0, z1 in ((2.90, 1.42), (1.28, -0.18), (-0.32, -1.78), (-1.92, -3.40)):
            x = 3.13
            face = [[x + 0.12, 0.70, z0 - 0.14], [x + 0.12, 0.70, z1 + 0.14], [x + 0.12, 1.40, z1], [x + 0.12, 1.40, z0]]
            back = [[x, p[1], p[2]] for p in face]
            m.solid([face] + [[back[k], back[(k + 1) % 4], face[(k + 1) % 4], face[k]] for k in range(4)], "lowsteel", 0.03)
            rivets(m, face, [1, 0, 0], 0.26, 0.032, material="forged")
            if z0 > 0:    # blocks of extra armour on the two in front
                with m.only(0, 1):
                    d.tiles(m, face, 2, 1, 0.07, 0.09, "forged", 0, 0.10, slope=0.03)
            else:
                m.outline([[q[0] + 0.002, q[1], q[2]] for q in face], 0.17, 0, 0.03)
            with m.baked():
                for q in (0.25, 0.75):    # hinges
                    m.box([x + 0.12, 1.365, z0 + (z1 - z0) * q], [0.05, 0.09, 0.24], "iron")
        # Flaps of rubber hang from the ends of the guard.
        with m.only(0, 1), m.same("flap"):
            m.solid([[[1.98, 0.92, 4.00], [3.12, 0.92, 4.00], [3.17, 1.15, 4.045], [1.93, 1.15, 4.045]]], "rubber")
        for q in (2.24, 2.55, 2.86):
            m.gap([[q, y + 0.004, z] for z, y in bend], [0, 0.9, 0.4], 0.030, "seam")
        # What the crew needs to dig itself out.
        with m.thin():
            d.tools(m, 2.62, 1.543, 0.55, 1.35)
        with m.baked(), m.thin():
            m.box([2.62, 1.575, -1.05], [0.50, 0.05, 0.96], "lowsteel")
            for q in (-0.72, -1.38):
                m.box([2.62, 1.585, q], [0.56, 0.06, 0.06], "iron")
        # Lockers behind and a lamp in front.
        with m.only(0, 2):
            m.box([2.62, 1.72, -3.55], [0.86, 0.34, 1.10], "lowsteel", bevel=0.04)
        with m.baked():
            for q in (-3.26, -3.84):
                m.box([3.055, 1.76, q], [0.05, 0.16, 0.10], "iron")
        m.row([2.26, 1.892, -3.08], [2.98, 1.892, -3.08], UP, 0.18, 0.026, "forged")
        m.gap([[2.20, 1.892, -3.55], [3.04, 1.892, -3.55]], UP, 0.035)
        d.lamp(m, 1.72, 1.52, 3.62, 0.30, 0.22)
        # The exhausts, and drums of fuel across the stern.
        exhaust(m, 1.00, 1.80, 3.10, -3.86, 0.29)
        with m.same("drum"):
            m.tube([0.14, 1.34, -4.58], [1.72, 1.34, -4.58], 0.42, "team", 14, bevel=0.05)
        with m.baked():
            for t in (0.42, 0.93, 1.44):
                m.tube([t - 0.05, 1.34, -4.58], [t + 0.05, 1.34, -4.58], 0.455, "iron", 24)
        parts.lamp(m, 1.95, 1.15, -4.36, 0.08, "tail", -1, "red")
    # The hull. Its nose is a plough: two plates in the colour of the side that meet in a ridge.
    m.box([0, 0.80, -0.2], [4.16, 0.74, 7.6], "dark", bottom=True)
    prism(m, [(3.70, 1.12, 2.02), (-4.20, 1.12, 2.02), (-4.12, 1.88, 1.96), (1.50, 1.88, 1.96)], "lowsteel", 0.05)
    n0, s0, t0, u0 = np.array([0, 1.05, 4.62]), np.array([2.06, 1.15, 3.74]), np.array([0, 1.93, 2.0]), np.array([2.06, 1.93, 1.47])
    flip = lambda p: p * [-1, 1, 1]
    low = np.array([0, -0.62, -0.75])
    m.solid([[n0, s0, u0, t0], [flip(s0), n0, t0, flip(u0)]], "team", 0.045)
    m.solid([[n0 + low, s0 + low, s0, n0], [flip(s0) + low, n0 + low, n0, flip(s0)]], "lowsteel", 0.03)
    for _ in m.both("nose"):
        slope, flat = [n0, s0, u0, t0], unit(np.cross(s0 - n0, t0 - n0))
        rivets(m, slope, flat, 0.30, 0.036, 0.09)
        m.weld([n0 + [0.02, 0.03, 0], s0 + [-0.05, 0.03, 0]], 0.035, "lowsteel")
        m.weld([d.on(slope, 0, q, 0.005) for q in np.linspace(0, 0.72, 12)], 0.045, "lowsteel")    # where the two plates meet
        # Blocks of extra armour in two rows, with dark gaps between them.
        with m.only(0, 1):
            m.face([d.on(slope, *q, 0.010) for q in ((0.055, 0.065), (0.915, 0.065), (0.915, 0.60), (0.055, 0.60))], "dark")
            blocks = [d.on(slope, *q) for q in ((0.04, 0.055), (0.93, 0.055), (0.93, 0.61), (0.04, 0.61))]
            d.tiles(m, blocks, 3, 2, 0.055, 0.13, "team", 0, 0.01, slope=0.035)
        with m.baked():    # a handle on each
            for q in np.arange(3):
                for r in np.arange(2):
                    m.hose([d.on(blocks, (q + 0.5 + e) / 3, (r + 0.5) / 2, h) for e, h in ((-0.17, 0.12), (-0.17, 0.155), (0.17, 0.155), (0.17, 0.12))], 0.022, "iron", 6)
        # A board that keeps the spray from the crew.
        with m.only(0, 1):
            foot, high = [d.on(slope, q, r, -0.02) for q, r in ((0.02, 0.665), (0.97, 0.665), (0.97, 0.69), (0.02, 0.69))], [d.on(slope, q, r, 0.17) for q, r in ((0.02, 0.645), (0.97, 0.645), (0.97, 0.66), (0.02, 0.66))]
            m.solid([high, [foot[0], foot[1], high[1], high[0]], [foot[1], foot[2], high[2], high[1]], [foot[2], foot[3], high[3], high[2]]], ["iron", "team", "team", "team"])
        # Spare links of the track on the plate below, and a hook to tow it with.
        under = [n0 + low, s0 + low, s0, n0]
        with m.only(0, 1):
            d.tiles(m, [d.on(under, *q) for q in ((0.05, 0.16), (0.43, 0.16), (0.43, 0.90), (0.05, 0.90))], 3, 1, 0.05, 0.09, "track", 0, 0, slope=0.02)
            d.tiles(m, [d.on(under, *q) for q in ((0.70, 0.16), (0.96, 0.16), (0.96, 0.90), (0.70, 0.90))], 2, 1, 0.05, 0.09, "track", 0, 0, slope=0.02)
            with m.same("hook"):
                d.plate(m, under, (0.47, 0.66), (0.12, 0.96), 0.07, "iron", 0)
                way = unit(np.cross(s0 - n0, n0 - n0 - low))
                eye = d.on(under, 0.565, 0.55)
                m.hose([eye + way * o + [0, h, 0] for o, h in ((0.02, 0.17), (0.24, 0.17), (0.33, 0.04), (0.28, -0.12), (0.12, -0.16))], 0.065, "gilt", 6)
    # The driver looks out of a hood between the blocks and the turret.
    hood = [(0.30, 3.02), (0.52, 2.78), (0.52, 1.75), (-0.52, 1.75), (-0.52, 2.78), (-0.30, 3.02)]
    with m.only(0, 1):
        m.slab(hood, 1.60, 1.99, "team", inset=0, high=[(x * 0.90, 1.75 + (z - 1.75) * 0.90) for x, z in hood])
        for x, z, turned in ((0, 2.96, 0), (0.42, 2.82, 0.72), (-0.42, 2.82, -0.72)):
            m.place(x, 1.87, z, turned)
            with m.same("scope of the driver"):
                m.box([0, 0, 0], [0.26, 0.17, 0.16], "gun")
                m.face([[-0.10, -0.055, 0.083], [0.10, -0.055, 0.083], [0.10, 0.055, 0.083], [-0.10, 0.055, 0.083]], "lens")
            m.place()
    with m.baked():
        m.lathe([0, 1.985, 2.38], [(0.36, 0), (0.36, 0.02), (0.31, 0.03)], "iron", 24, cap="lowsteel")
        m.bolts([[0.335 * np.sin(t), 2.008, 2.38 + 0.335 * np.cos(t)] for t in np.arange(10) * TURN / 10], UP, 0.022, "forged")
        m.hose([[-0.12, 2.01, 2.52], [-0.10, 2.03, 2.56], [0.10, 2.03, 2.56], [0.12, 2.01, 2.52]], 0.018, "gun", 6)
    # A tow rope runs from the right hook up over the hull.
    d.cable(m, [d.on([n0, s0, u0, t0], *q, h) for *q, h in ((0.955, 0.03, 0.05), (0.965, 0.30, 0.05), (0.965, 0.62, 0.21), (0.955, 0.80, 0.08), (0.94, 0.97, 0.05))], 0.042, "rope in front")
    # The engine: louvres between the exhausts, dark over the whole width.
    m.box([0, 1.90, -3.72], [2.90, 0.10, 0.94], "iron", bevel=0.03)
    d.louvres(m, [[-0.56, 1.955, -3.36], [0.56, 1.955, -3.36], [0.56, 1.955, -4.10], [-0.56, 1.955, -4.10]], count=6, deep=0.07, frame=0.05, material="lowsteel")
    d.cable(m, [[-1.80, 1.93, 1.2], [-1.86, 1.93, 0.2], [-1.86, 1.93, -1.4], [-1.76, 1.93, -3.0]], 0.045)

    m.part = 1
    # The turret: cast in one piece, round, its widest line low. The roof is one large field in the colour of the side.
    z = -0.45
    cast(m, z, [(1.92, 1.72, 1.85, 1.95), (2.04, 1.80, 1.94, 2.05)], "gun", 16)
    cast(m, z, [(2.02, 1.84, 2.00, 2.10), (2.26, 2.16, 2.34, 2.46)], "lowsteel", 16)
    cast(m, z, [(2.26, 2.16, 2.34, 2.46), (2.48, 2.20, 2.38, 2.50), (2.74, 2.08, 2.18, 2.38), (2.98, 1.80, 1.80, 2.12)], "bone", 16)
    with m.whole():    # only a narrow edge of it shows around the lid
        cast(m, z, [(2.98, 1.80, 1.80, 2.12), (3.06, 1.68, 1.66, 2.00)], "team", 16, cap="team")
    roof = cast(m, z, [(3.02, 1.56, 1.52, 1.88), (3.14, 1.56, 1.52, 1.88), (3.17, 1.52, 1.48, 1.84)], "team", 16, cap="team")
    rivets(m, roof[-1], UP, 0.32, 0.036, 0.13)
    # The seam where the two halves of the casting met, and lifting eyes.
    m.weld([[2.225 * np.sin(t), 2.44, z + (2.40 if np.cos(t) > 0 else 2.52) * np.cos(t)] for t in np.linspace(0, TURN, 41)], 0.028, "lowsteel")
    for x, zz in ((1.62, 0.55), (-1.62, 0.55), (1.60, -1.75), (-1.60, -1.75)):
        with m.only(0, 1):
            m.hose([[x, 2.92, zz - 0.13], [x * 1.05, 3.10, zz - 0.08], [x * 1.05, 3.10, zz + 0.08], [x, 2.92, zz + 0.13]], 0.035, "gun", 6)
    star(m, 0, 3.17, -1.52, 0.68, 0.035)
    # The commander's tower on the left, a flat hatch on the right.
    with m.only(0, 2):
        m.lathe([-0.74, 3.14, -0.58], [(0.52, 0), (0.50, 0.30), (0.40, 0.38)], ["forged", "gun"], 14, cap="gun")
    with m.only(3):
        m.lathe([-0.74, 3.14, -0.58], [(0.52, 0), (0.44, 0.36)], "forged", 7, cap="gun")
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
        # A rail to hold on to, and plates screwed onto the casting.
        with m.only(0, 1):
            m.hose([[r * np.sin(t), h, z + (r + 0.24) * np.cos(t)] for t, r, h in ((1.29, 2.09, 2.70), (1.31, 2.20, 2.79), (1.48, 2.21, 2.79), (1.65, 2.20, 2.79), (1.67, 2.09, 2.70))], 0.026, "gun", 4)
    # What the crew takes along, behind.
    m.box([0, 2.52, -2.94], [2.30, 0.62, 0.66], "gun", bottom=True, bevel=0.05, taper=(0.94, 0.90))
    d.roll(m, [-1.05, 2.98, -2.94], [0.12, 2.98, -2.94], 0.19)
    d.crate(m, 0.62, 2.83, -2.94, (0.74, 0.32, 0.46), "green")
    # The mantlet: a thick drum that lies across the front, with two dark collars.
    m.tube([-1.34, 2.66, 1.52], [1.34, 2.66, 1.52], 0.56, "team", 16, bevel=0.06)
    with m.baked():
        for x in (-1.0, 0, 1.0):
            m.tube([x - 0.035, 2.66, 1.52], [x + 0.035, 2.66, 1.52], 0.575, "seam", 32)
        for x in (-0.90, -0.10, 0.10, 0.90):
            for t in np.arange(0.0, 2.4, 0.22):
                w = np.array([0, np.sin(t), np.cos(t)])
                m.bolts([[x, 2.66, 1.52] + w * 0.56], w, 0.030, "lowsteel")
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
                drum(m, 0, y, [(6.695, 0.265), (6.722, 0.255), (6.722, 0.20), (6.695, 0.19)], "steel", 28)
                for z in (5.86, 6.12, 6.38):    # slots of the brake: just higher than the metal, or the baking looks past them
                    for r, long, paint in ((0.100, 0.366, "steel"), (0.072, 0.374, "black")):
                        m.tube([-long, y, z], [long, y, z], r, paint, 12)
                        m.tube([0, y - long, z], [0, y + long, z], r, paint, 12)
                for z, r in ((1.98, 0.33), (2.56, 0.33), (3.30, 0.257), (3.72, 0.251), (4.98, 0.238), (5.30, 0.234)):    # clamps of the sleeve
                    drum(m, 0, y, [(z - 0.045, r - 0.01), (z - 0.04, r + 0.022), (z + 0.04, r + 0.022), (z + 0.045, r - 0.01)], "gun", 24)
                    m.box([0, y + r + 0.012, z], [0.07, 0.03, 0.12], "forged")
            m.place()
    m.part = 0
    bulwark_gear(m, z=-0.45)
    return m


def bulwark_gear(m, z):
    """A house on tracks: a samovar for the crew, a bench for those who ride along, and the trunk that every heavy tank needs."""
    for s in (1, -1):
        for k, q in enumerate((2.16, 0.55, -1.05, -2.66)):
            g.grab(m, [s * 3.252, 1.24, q - 0.18], [s * 3.252, 1.24, q + 0.18], 0.06, 0.018, [s, 0, 0])
            m.tread([s * 3.25, 0.75, q], 0.6, 0.6)
        m.sign("number", [s * 3.254, 1.04, -1.05], [s, 0, 0], 0.62), m.sign("joke" if s > 0 else "chalk", [s * 3.254, 1.04, -2.66], [s, 0, 0], 0.50)
        g.rung(m, [s * 3.25, 0.88, -0.25], [s, 0, 0], out=0.14)
        m.tread([s * 2.6, 1.565, 2.4], 0.9, 0.6), m.tread([s * 2.5, 1.565, -0.4], 0.8, 0.45)
        m.sign("step", [s * 2.55, 1.568, 1.90], UP, 0.34, (0, 0, 1)), m.sign("bar", [s * 2.55, 1.44, 3.72], unit([0, 0.8, 0.6]), 0.34, on="team")
        for q in (2.90, -4.05):
            g.eye(m, [s * 3.02, 1.565, q], UP, (0, 0, 1), 0.085, 0.030)
        if s > 0:    # a bench of planks on the guard, for the men who ride
            g.bench(m, [2.16, 1.56, -1.62], [2.16, 1.56, -2.86], 0.44, 0.32, 3)
            g.jerry(m, 2.44, 1.89, -3.36, 0, "bone"), g.jerry(m, 2.44, 1.89, -3.58, 0, "plain")
        else:
            g.net(m, -2.60, 1.56, -2.16, 1.30, 0.66, 0.34, np.pi / 2, "bulwark net", 9)
            g.coil(m, -2.62, 1.892, -3.55, 0.22, 4, 0.030, "bulwark coil")
    g.beam(m, [-1.70, 2.06, -4.40], [1.70, 2.06, -4.40], 0.19, 4, "bulwark log")
    for x in (-1.2, 1.2):
        with m.only(0, 1):
            m.hose([[x, 1.70, -4.24], [x, 1.76, -4.62], [x, 1.98, -4.66], [x, 2.10, -4.60]], 0.032, "gun", 5)
    for s in (1, -1):
        m.sign("fuel", [s * 0.62, 1.42, -4.998], [0, 0.0, -1], 0.24, on="team"), m.sign("number", [s * 1.22, 1.36, -5.001], [0, 0, -1], 0.40, on="team")
    m.part = 1
    for t, name, high in ((1.92, "number", 0.66), (-1.92, "number", 0.66), (2.45, "tally", 0.50), (-2.45, "habit", 0.62)):
        x, w = np.sin(t), np.cos(t)
        e = 2 / 2.3
        at_ = np.array([2.14 * np.sign(x) * abs(x) ** e, 2.61, z + 2.44 * np.sign(w) * abs(w) ** e])
        m.sign(name, at_ + unit([x, 0.3, w]) * 0.03, unit([x, 0.42, w]), high)
    m.tread([0.72, 3.15, -0.42], 0.6, 0.6), m.tread([-0.74, 3.15, 0.2], 0.6, 0.5), m.tread([1.9, 2.8, -0.5], 0.6, 0.5), m.tread([-1.9, 2.8, -0.5], 0.6, 0.5)
    m.sign("nostep", [0.62, 3.173, -1.55], UP, 0.30, (0, 0, 1), on="team"), m.sign("bare", [0.1, 3.173, 0.2], UP, 0.42, (0, 0, 1), on="team"), m.sign("oil", [-0.95, 3.173, -1.35], UP, 0.32, (0, 0, 1), on="team")
    # The samovar stands on the box behind, warm and polished.
    with g.near(m):
        m.lathe([0.24, 2.83, -2.94], [(0.09, 0), (0.05, 0.04), (0.07, 0.08), (0.13, 0.14), (0.15, 0.26), (0.13, 0.36), (0.09, 0.39), (0.10, 0.42), (0.03, 0.48)], "gilt", 12, cap="gilt")
        m.tube([0.24, 3.0, -3.06], [0.24, 2.98, -3.18], 0.018, "gilt", 5)
    with m.only(0, 0):
        for s in (-1, 1):
            m.hose([[0.24 + s * 0.13, 3.02, -2.94], [0.24 + s * 0.22, 3.05, -2.94], [0.24 + s * 0.22, 3.14, -2.94], [0.24 + s * 0.13, 3.16, -2.94]], 0.014, "gilt", 4)
    g.helmet(m, 1.02, 2.83, -2.94, 0.3)
    m.part = 2
    for s in (1, -1):
        m.sign("tally", [s * 0.832, 2.68, 2.28], [s, 0, 0], 0.34)
        m.sign("chalk", [s * 0.5 + s * 0.361, 2.68, 5.76], [s, 0, 0], 0.26)
    m.part = 0



def body(m, sections, material, roof=None, bevel=0.05):
    """A hull of flat plates. sections: from the back to the front, each a row of (x, y, z) with x > 0 from below to the edge of the roof."""
    right = [np.array(s, float) for s in sections]
    left = [s * [-1, 1, 1] for s in right]
    faces, inks, n = [], [], len(right[0])
    for a, b, c, e in zip(right[:-1], right[1:], left[:-1], left[1:]):
        for k in range(n - 1):
            faces += [[b[k], a[k], a[k + 1], b[k + 1]], [c[k], e[k], e[k + 1], c[k + 1]]]
            inks += [material] * 2
        faces.append([e[-1], b[-1], a[-1], c[-1]])
        inks.append(roof or material)
    for s, t, way in ((right[0], left[0], 1), (left[-1], right[-1], 1)):
        for k in range(n - 1):
            faces.append([s[k], t[k], t[k + 1], s[k + 1]])
            inks.append(material)
    m.solid(faces, inks, bevel)


def mule():
    """The carrier: a narrow dark hull on eight wheels that stand free, a ram on its sloped nose, a turret like a great pot, two fat exhausts, and roof and rear deck in the colour of the side."""
    m = Forge(1024, 52)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        for z in (2.80, 0.98, -1.06, -2.90):
            d.wheel(m, 1.63, z, 0.70, 0.62, hub="bone", lugs=16, bolts=8)
            with m.only(0, 2), m.same("arm"):
                m.box([1.10, 0.76, z], [0.60, 0.30, 0.44], "iron", bottom=True)
        side = [[1.32, 1.62, 1.2], [1.32, 1.62, -3.7], [1.09, 2.54, -3.7], [1.09, 2.54, 1.2]]
        for a in (0.12, 0.34, 0.56, 0.78):
            with m.only(0, 1):
                d.plate(m, side, (a, a + 0.10), (0.46, 0.80), 0.05, "iron", 0.012)
        for a in (0.27, 0.49, 0.71):
            m.gap([d.on(side, a, 0.02), d.on(side, a, 0.98)], [1, 0.25, 0], 0.035)
        m.row(d.on(side, 0.02, 0.90), d.on(side, 0.98, 0.90), [1, 0.25, 0], 0.24, 0.026, "forged")
        d.lamp(m, 0.74, 2.10, 3.05, 0.28, 0.20)
        parts.lamp(m, 1.12, 1.72, -4.02, 0.08, "tail", -1, "red")
        exhaust(m, 0.80, 2.50, 3.62, -3.38, 0.25, 12)
        # The ram: two thick blades that meet in front, with a worn golden edge.
        a, b = np.array([0, 0, 4.34]), np.array([1.42, 0, 3.72])
        back, low, high = np.array([0, 0, -0.24]), np.array([0, 0.62, 0]), np.array([0, 1.52, 0])
        m.solid([[a + low, b + low, b + high, a + high], [b + low, b + low + back, b + high + back, b + high], [b + low + back, a + low + back, a + high + back, b + high + back]], "iron", 0.02)
        m.solid([[a + high, b + high, b + high + back, a + high + back]], "gilt")
        with m.only(0, 2):
            m.tube([0.62, 1.10, 3.95], [0.62, 1.36, 3.20], 0.13, "gun", 8, ends=False)
    # The hull: a flat belly, sides that lean in, a long dark slope in front.
    m.box([0, 0.98, -0.1], [1.80, 0.56, 7.0], "dark", bottom=True)
    body(m, [[(1.10, 1.06, -3.95), (1.32, 1.62, -4.05), (1.08, 2.56, -3.80)], [(1.10, 1.06, 1.9), (1.32, 1.62, 1.9), (1.08, 2.56, 1.26)], [(0.84, 1.10, 3.60), (1.02, 1.46, 3.98), (0.96, 1.60, 3.90)]], "forged")
    slope = [[-0.97, 1.62, 3.86], [0.97, 1.62, 3.86], [1.07, 2.57, 1.32], [-1.07, 2.57, 1.32]]
    d.plate(m, slope, (0.05, 0.95), (0.06, 0.46), 0.07, "lowsteel", 0.03)
    d.plate(m, slope, (0.015, 0.985), (0.54, 1.0), 0.06, "team", 0.03)
    # The roof and the rear deck are one field in the colour of the side, with a dark well for the engine.
    m.box([0, 2.60, -1.24], [2.08, 0.12, 4.96], "team", bevel=0.035)
    rivets(m, [[-1.04, 2.66, 1.24], [1.04, 2.66, 1.24], [1.04, 2.66, -3.72], [-1.04, 2.66, -3.72]], UP, 0.30, 0.032)
    for z in (-1.62, -2.92):
        m.gap([[-1.0, 2.662, z], [1.0, 2.662, z]], UP, 0.045)
    d.louvres(m, [[-0.62, 2.665, -2.05], [0.62, 2.665, -2.05], [0.62, 2.665, -2.72], [-0.62, 2.665, -2.72]], count=5, deep=0.06, frame=0.05, material="lowsteel")
    d.hatch(m, -0.66, 2.66, 0.72, 0.29, scopes=3)
    parts.aerial(m, -0.92, 2.64, -1.45, 1.6, (-0.06, -0.12))
    back = [[1.24, 1.66, -4.045], [-1.24, 1.66, -4.045], [-1.07, 2.54, -3.81], [1.07, 2.54, -3.81]]
    for a in ((0.10, 0.48), (0.52, 0.90)):
        d.plate(m, back, a, (0.03, 0.92), 0.07, "team", 0.03, 0.24)

    m.part = 1
    # The turret: a great round pot, off the middle, so large that it hangs over the side.
    x, z = 0.60, -0.20
    m.place(x, 0, 0)
    cast(m, z, [(2.62, 0.86, 0.86, 0.86), (2.80, 0.92, 0.92, 0.92)], "gun", 16, square=2)
    cast(m, z, [(2.80, 0.98, 0.98, 0.98), (3.06, 1.04, 1.04, 1.04)], "bone", 16, square=2)
    lid = cast(m, z, [(3.06, 1.04, 1.04, 1.04), (3.30, 0.94, 0.94, 0.94), (3.48, 0.76, 0.76, 0.76), (3.54, 0.62, 0.62, 0.62)], "team", 16, cap="team", square=2)
    rivets(m, lid[-1], UP, 0.24, 0.028, 0.07)
    with m.only(0, 2):
        m.lathe([-0.16, 3.52, z - 0.18], [(0.30, 0), (0.30, 0.16), (0.22, 0.22)], "iron", 12, cap="iron")
    m.box([0, 3.14, 0.72], [0.88, 0.44, 0.40], "iron", bottom=True, bevel=0.05)
    with m.only(0, 1):
        m.box([-0.50, 3.46, 0.36], [0.22, 0.22, 0.28], "gun", bevel=0.02)
        m.face([[-0.58, 3.38, 0.503], [-0.42, 3.38, 0.503], [-0.42, 3.54, 0.503], [-0.58, 3.54, 0.503]], "lens")
    parts.smoke_launchers(m, 0.86, 3.06, 0.34, 1)
    m.part = 2
    for a in (-0.22, 0.22):
        with m.same("gun"):
            m.place(x + a, 0, 0)
            drum(m, 0, 3.20, [(0.80, 0.15), (1.16, 0.15), (1.18, 0.12), (1.78, 0.115)], "iron", 10)
            drum(m, 0, 3.20, [(1.74, 0.12), (1.78, 0.175), (2.14, 0.175), (2.17, 0.15)], "iron", 10, front="black", back="iron")
    m.place()
    m.part = 0
    mule_gear(m, slope, back)
    return m


def mule_gear(m, slope, back):
    """What eight people need on the way: water, a trunk for the mud, links of a tank that they found, and what the cook could not leave behind."""
    left = [[1.32, 1.62, 1.2], [1.32, 1.62, -3.7], [1.09, 2.54, -3.7], [1.09, 2.54, 1.2]]
    right = [[-1.32, 1.62, -3.7], [-1.32, 1.62, 1.2], [-1.09, 2.54, 1.2], [-1.09, 2.54, -3.7]]
    out = lambda s: np.array([s * 0.970, 0.243, 0])
    # Left: the trunk on its brackets, over it a spade, a pick and an axe, and a rope on hooks.
    for z in (-1.35, -2.35, -3.25):
        with m.only(0, 1):
            m.solid([[[1.30, 1.70, z + w], [1.66, 1.62, z + w], [1.66, 1.67, z + w], [1.28, 1.82, z + w]][::1 if w > 0 else -1] for w in (-0.03, 0.03)] + [[[1.28, 1.82, z + 0.03], [1.66, 1.67, z + 0.03], [1.66, 1.67, z - 0.03], [1.28, 1.82, z - 0.03]]], "gun")
    g.beam(m, [1.50, 1.86, -3.62], [1.50, 1.86, -0.92], 0.145, 3)
    g.shovel(m, d.on(left, 0.42, 0.90), d.on(left, 0.68, 0.90), out(1))
    g.shovel(m, d.on(left, 0.97, 0.90), d.on(left, 0.74, 0.90), out(1), "pick")
    g.shovel(m, d.on(left, 0.555, 0.52), d.on(left, 0.445, 0.72), out(1), "axe")
    g.rope(m, [d.on(left, a, b, 0.05) for a, b in ((0.03, 0.90), (0.05, 0.40), (0.10, 0.14), (0.16, 0.22), (0.20, 0.62), (0.22, 0.90))], 0.030)
    # Right: cans on a shelf, links of a track, a flask, boxes for tools with lids.
    m.box([-1.42, 1.65, -2.86], [0.34, 0.05, 1.42], "gun", bottom=True, bevel=0.01)
    for z in (-2.40, -2.80, -3.20):
        g.jerry(m, -1.44, 1.675, z, np.pi / 2, "plain" if z != -2.80 else "bone")
    g.rope(m, [[-1.24, 2.02, -2.12], [-1.54, 1.98, -2.20], [-1.55, 1.97, -3.42], [-1.22, 2.02, -3.52]], 0.013)
    g.spare_links(m, d.on(right, 0.42, 0.06), d.on(right, 0.70, 0.06), out(-1), 0.36, 6)
    d.crate(m, -1.40, 1.66, 0.34, (0.30, 0.34, 0.92), "bone", "mule box")
    with m.only(0, 0):
        m.box([-1.40, 1.80, 0.34], [0.312, 0.035, 0.05], "gun")
    g.flask(m, d.on(right, 0.97, 0.52, 0.09), d.on(right, 0.90, 0.52, 0.09))
    for wall, s in ((left, 1), (right, -1)):
        for a in (0.30, 0.52, 0.74) if s < 0 else (0.30,):
            g.eye(m, d.on(wall, a, 0.93), out(s))
        g.grab(m, d.on(wall, 0.02 if s < 0 else 0.985, 0.35), d.on(wall, 0.02 if s < 0 else 0.985, 0.75), 0.07, 0.016, out(s))
        g.weld_ring(m, [d.on(wall, a, b, 0.004) for a, b in ((0.0, 0.005), (1.0, 0.005), (1.0, 0.99), (0.0, 0.99))])
        g.rung(m, [s * 1.30, 1.44, 2.02], [s, 0, 0])
    # The slope: links of a track as armour, a flap for the driver with his window, a rope between its hooks.
    g.spare_links(m, d.on(slope, 0.10, 0.10, 0.07), d.on(slope, 0.62, 0.10, 0.07), unit(np.cross(np.subtract(slope[1], slope[0]), np.subtract(slope[3], slope[0]))), 0.42, 7)
    lid = g.flap(m, slope, (0.10, 0.40), (0.60, 0.92), "team", 0.10, "b1")
    m.gap([lid[0] * 0.8 + lid[3] * 0.2, lid[1] * 0.8 + lid[2] * 0.2], unit(np.cross(lid[1] - lid[0], lid[3] - lid[0])), 0.03)
    with g.near(m):
        for x in (0.30, 0.62):
            p = d.on(slope, x, 0.70, 0.06)
            m.box(p + [0, 0.06, 0], [0.26, 0.16, 0.20], "gun", bevel=0.02)
            m.face([p + [a, b, 0.103] for a, b in ((-0.10, 0.02), (0.10, 0.02), (0.10, 0.11), (-0.10, 0.11))], "lens")
    for s in (-1, 1):
        g.eye(m, d.on(slope, 0.5 + s * 0.44, 0.50, 0.06), (0, 0.9, 0.4), (1, 0, 0), 0.075)
        with m.only(0, 0), m.thin():    # bars around the lamps
            for b in (1.98, 2.10, 2.22):
                m.hose([[s * 0.74 - 0.22, b, 3.02], [s * 0.74 - 0.20, b, 3.20], [s * 0.74 + 0.20, b, 3.20], [s * 0.74 + 0.22, b, 3.02]], 0.013, "gun", 4)
    # The roof: a spare wheel over the engine, a bundle of nets, rolled canvas, a pot for soup and a helmet that dries.
    g.spare_wheel(m, [0.0, 2.665, -3.30], UP, 0.42, 0.26, "bone")
    d.roll(m, [-0.80, 2.80, 0.24], [-0.80, 2.80, -1.16], 0.135, "bedroll")
    g.net(m, 0.42, 2.66, -1.72, 1.15, 0.42, 0.24)
    g.bucket(m, -0.42, 2.665, -1.42, 0.14, 0.22)
    g.helmet(m, -0.44, 2.665, -0.98, 0.4)
    g.flap(m, [[-0.98, 2.662, -2.02], [-0.70, 2.662, -2.02], [-0.70, 2.662, -2.76], [-0.98, 2.662, -2.76]], material="team", thick=0.03, hinges="a0")
    g.flap(m, [[0.70, 2.662, -2.02], [0.98, 2.662, -2.02], [0.98, 2.662, -2.76], [0.70, 2.662, -2.76]], material="team", thick=0.03, hinges="a1")
    for x, z in ((-0.95, 1.12), (0.95, 1.12), (-0.95, -3.62), (0.95, -3.62)):
        g.eye(m, [x, 2.662, z])
    m.tread([-0.60, 2.66, 0.25], 0.55, 0.65), m.tread([-0.1, 2.66, -1.4], 0.5, 0.45), m.tread([0, 2.66, 1.1], 0.6, 0.4)
    # The back: two doors with hinges and handles, steps, a box, and a flap of rubber behind each wheel.
    rear = unit(np.cross(np.subtract(back[1], back[0]), np.subtract(back[3], back[0])))
    for a, b in ((0.10, 0.06), (0.90, 0.94)):
        for h in (0.22, 0.72):
            g.hinge(m, d.on(back, a, h, 0.05), np.subtract(back[3], back[0]), rear, 0.18, 0.03)
    g.grab(m, d.on(back, 0.44, 0.36, 0.07), d.on(back, 0.44, 0.62, 0.07), 0.06, 0.016, rear), g.grab(m, d.on(back, 0.56, 0.36, 0.07), d.on(back, 0.56, 0.62, 0.07), 0.06, 0.016, rear)
    m.tread(d.on(back, 0.5, 0.45), 0.42, 0.55)
    for x in (-0.55, 0.55):
        g.rung(m, [x, 1.30, -4.02], [0, 0, -1], (1, 0, 0), 0.44, 0.16)
        g.eye(m, [x * 1.7, 1.16, -3.98], [0, 0, -1], (1, 0, 0), 0.085, 0.028)
        g.mudflap(m, x * 2.95, 0.42, 1.16, -3.74, 0.56)
    # Signs.
    m.sign("number", d.on(left, 0.285, 0.66), out(1), 0.60), m.sign("number", d.on(right, 0.50, 0.70), out(-1), 0.60)
    m.sign("habit", d.on(right, 0.72, 0.68), out(-1), 0.56)
    m.sign("chalk", d.on(left, 0.94, 0.66), out(1), 0.40)
    m.sign("number", d.on(back, 0.27, 0.66, 0.071), rear, 0.66, on="team")
    m.sign("hands", d.on(back, 0.70, 0.52, 0.071), rear, 0.34, on="team")
    m.sign("weight", d.on(slope, 0.80, 0.22, 0.07), unit(np.cross(np.subtract(slope[1], slope[0]), np.subtract(slope[3], slope[0]))), 0.36)
    m.sign("fuel", [-0.84, 2.693, -2.38], UP, 0.17, (0, 0, -1), on="team"), m.sign("oil", [0.84, 2.693, -2.42], UP, 0.24, (0, 0, -1), on="team")
    m.sign("step", [0.22, 2.662, 0.98], UP, 0.24, (0, 0, -1), on="team")
    m.sign("hot", [0.36, 2.662, -2.88], UP, 0.20, (0, 0, -1), on="team"), m.sign("nostep", [-0.38, 2.662, -2.88], UP, 0.20, (0, 0, -1), on="team")
    a, b = np.array([0, 0.62, 4.34]), np.array([1.42, 0.62, 3.72])
    for s in (-1, 1):    # the ram: scraped bare, and somebody counts on it
        n = unit([s * 0.40, 0, 0.917])
        p = (a + b) / 2 * [s, 1, 1]
        m.sign("bar", p + [0, 0.16, 0], n, 0.34)
        with m.only(0, 1):    # teeth below, and two ribs that hold it
            for t in np.linspace(0.08, 0.92, 6):
                q, side = (a + (b - a) * t) * [s, 1, 1], unit(np.array([n[2], 0, -n[0]])) * 0.085
                m.solid([[q - side + n * 0.045 + [0, 0.05, 0], q + side + n * 0.045 + [0, 0.05, 0], q + side + n * 0.045 + [0, 0.26, 0], q - side + n * 0.045 + [0, 0.26, 0]], [q - side + [0, -0.12, 0], q + side + [0, -0.12, 0], q + side + n * 0.045 + [0, 0.05, 0], q - side + n * 0.045 + [0, 0.05, 0]],
                         [q - side + [0, -0.12, 0], q - side + n * 0.045 + [0, 0.05, 0], q - side + n * 0.045 + [0, 0.26, 0], q - side + [0, 0.26, 0]], [q + side + [0, 0.26, 0], q + side + n * 0.045 + [0, 0.26, 0], q + side + n * 0.045 + [0, 0.05, 0], q + side + [0, -0.12, 0]]], "rusty")
        with m.baked():
            for h in (0.34, 0.74):
                m.tube((a + (b - a) * 0.02) * [s, 1, 1] + [0, h, 0], (a + (b - a) * 0.98) * [s, 1, 1] + [0, h, 0], 0.028, "iron", 8)
        m.tread(p + [0, 0.1, 0], 0.9, 0.5)
        m.bolts([(a + (b - a) * t) * [s, 1, 1] + [0, 0.80, 0] for t in (0.12, 0.37, 0.62, 0.88)], n, 0.035)
    m.sign("tally", (a + (b - a) * 0.45) * [-1, 1, 1] + [0, 0.62, 0], unit([-0.40, 0, 0.917]), 0.34)
    m.part = 1
    for t in (2.2, 3.5, 4.8):
        c, s = np.cos(t), np.sin(t)
        g.eye(m, [0.60 + 0.99 * s, 3.18, -0.20 + 0.99 * c], [s, 0.4, c], [c, 0, -s], 0.06)
    g.coil(m, 0.98, 3.545, -0.52, 0.19, 3, 0.022)
    m.sign("joke", [0.60 - 1.015, 2.93, -0.20], [-1, 0.1, 0], 0.27)
    m.sign("number", [0.60 + 1.015, 2.93, -0.20], [1, 0.1, 0], 0.26)
    m.tread([0.44, 3.54, -0.38], 0.5, 0.5)
    m.part = 0


def rubber(m, quad, wide=0.05, material="gun"):
    """The seal around a pane of glass."""
    q = np.asarray(quad, float)
    normal = unit(np.cross(q[1] - q[0], q[3] - q[0]))
    with m.baked():
        for a, b in zip(q, np.roll(q, -1, 0)):
            along = unit(b - a)
            side = np.cross(normal, along) * wide
            m.solid([[p + normal * h for p, h in zip((a - along * wide - side, b + along * wide - side, b, a), (0.0, 0.0, 0.026, 0.026))], [p + normal * h for p, h in zip((a, b, b - along * wide * 0.3 + side * 0.3, a + along * wide * 0.3 + side * 0.3), (0.026, 0.026, 0.0, 0.0))]], material)


THUNDER = ([(1.12, 1.10, 1.36), (1.22, 1.70, 1.34), (1.20, 1.95, 1.34), (1.04, 2.78, 1.42)], [(1.12, 1.10, 2.86), (1.22, 1.70, 2.86), (1.20, 1.95, 2.80), (1.04, 2.78, 2.46)], 1.98, 2.66, 2.90)


@contextmanager
def fitted(m, cab):
    """What is made inside is written for the cab of the Thunderhead and lands on another one. cab: its back and its front as for body(), where its
    windows begin and end, and the height of its roof."""
    def rows(back, front, low, high, top):
        back, front = np.array(back), np.array(front)
        at = [back[0, 1] - 1, back[0, 1], back[1, 1], low, high, top, top + 1]
        return np.array([[y, np.interp(y, back[:, 1], back[:, 0]), np.interp(y, back[:, 1], back[:, 2]), np.interp(y, front[:, 1], front[:, 2])] for y in at])
    old, new, start = rows(*THUNDER), rows(*cab), len(m.shapes)
    yield m

    def moved(points):
        p = np.asarray(points, float)
        y = np.interp(p[:, 1], old[:, 0], new[:, 0])
        (x0, a0, b0), (x1, a1, b1) = ([np.interp(h, t[:, 0], t[:, k]) for k in (1, 2, 3)] for h, t in ((p[:, 1], old), (y, new)))
        return np.stack([p[:, 0] * x1 / x0, y, a1 + (p[:, 2] - a0) / (b0 - a0) * (b1 - a1)], 1)
    if cab != THUNDER:
        for shape in m.shapes[start:]:
            if shape.mirror is None:
                shape.make = lambda q, make=shape.make: [(moved(points), *more) for points, *more in make(q)]


def cab_fittings(m, back, front, low, high, top, screens, window, paint="team", lamps=(-0.72, -0.24, 0.24, 0.72), light="lantern"):
    """All that a cab has to touch: seals around the glass, wipers, a visor, lamps on the roof, doors with hinges and handles, rails and mirrors.
    back to top: see fitted(). screens: the panes in front. window: the one in the door at the side with x > 0."""
    for pane in screens:
        rubber(m, pane, 0.05)
    screen = [[-1.02, 2.02, 2.797], [1.02, 2.02, 2.797], [0.94, 2.68, 2.527], [-0.94, 2.68, 2.527]]
    with fitted(m, (back, front, low, high, top)):
        with m.baked():    # the wipers
            for a in (0.10, 0.60):
                m.tube(d.on(screen, a, 0.03, 0.022), d.on(screen, a + 0.24, 0.62, 0.022), 0.016, "steel", 6)
                m.lathe(d.on(screen, a, 0.03, -0.01), [(0.045, 0), (0.04, 0.05)], "gun", 10, cap="gun")
        # A visor over it, and a bar with four lamps on the roof.
        with m.only(0, 1):
            m.solid([[[-1.06, 2.72, 2.52], [1.06, 2.72, 2.52], [1.03, 2.60, 2.80], [-1.03, 2.60, 2.80]][::-1], [[-1.06, 2.755, 2.52], [1.06, 2.755, 2.52], [1.03, 2.635, 2.80], [-1.03, 2.635, 2.80]],
                     [[-1.03, 2.60, 2.80], [1.03, 2.60, 2.80], [1.03, 2.635, 2.80], [-1.03, 2.635, 2.80]]][1:], "iron")
            m.solid([[[-1.03, 2.60, 2.80], [1.03, 2.60, 2.80], [1.06, 2.72, 2.52], [-1.06, 2.72, 2.52]][::-1]], "iron")
        with m.only(0, 1), m.thin():
            if lamps:
                m.tube([min(lamps) - 0.20, 2.96, 2.34], [max(lamps) + 0.20, 2.96, 2.34], 0.028, "gun", 5)
            for x in lamps:
                with m.same("lamp of the roof"):
                    m.tube([x, 3.05, 2.25], [x, 3.05, 2.42], 0.125, "gun", 8)
                    m.disc([x, 3.05, 2.424], [0, 0, 1], 0.10, light, 8)
    for _ in m.both("cab"):
        rubber(m, window, 0.045)
        with fitted(m, (back, front, low, high, top)):
            # The door: its joint all around, a pressed field below the window, hinges, a handle, and a rail to climb in.
            panel, side = [[1.143, 1.16, 2.74], [1.143, 1.16, 1.60], [1.222, 1.70, 1.60], [1.222, 1.70, 2.76]], [[1.222, 1.70, 1.60], [1.202, 1.95, 1.60], [1.065, 2.70, 1.64]]
            m.gap(side[::-1] + panel[1::-1] + [panel[3], [1.202, 1.95, 2.72], [1.055, 2.70, 2.44], side[2]], [1, 0, 0.0], 0.032)
            with m.baked():
                d.plate(m, panel, (0.12, 0.88), (0.12, 0.86), 0.022, paint, slope=0.03)
                for y, x in ((1.30, 1.166), (1.62, 1.212)):
                    m.box([x, y, 2.76], [0.05, 0.11, 0.13], "iron")
                m.box([1.206, 1.88, 1.74], [0.05, 0.09, 0.24], "iron")
            with m.only(0, 1):
                m.box([1.245, 1.885, 1.75], [0.05, 0.05, 0.20], "gun", bottom=True)
                m.hose([[1.20, 1.60, 1.46], [1.31, 1.66, 1.46], [1.22, 2.42, 1.46], [1.10, 2.46, 1.46]], 0.024, "gun", 4)
                # A mirror on two arms.
                m.hose([[1.13, 2.52, 2.52], [1.52, 2.62, 2.78], [1.52, 2.02, 2.80], [1.20, 1.92, 2.78]], 0.020, "gun", 4)
                m.box([1.56, 2.32, 2.80], [0.27, 0.50, 0.08], "iron", bottom=True)
                m.face([[1.665, 2.11, 2.757], [1.455, 2.11, 2.757], [1.455, 2.53, 2.757], [1.665, 2.53, 2.757]], "lens")


def boiler_fittings(m, y, r, z0, z1, slits=6):
    """A round bonnet from near: plates with joints and rivets, slits for air on both sides, clamps, and a brass cap to fill it. y: its middle, r: its radius."""
    at = lambda t, z, o=0.0: np.array([(r + o) * np.sin(t), y + (r + o) * np.cos(t), z])
    way = lambda t: np.array([np.sin(t), np.cos(t), 0])
    middle = (z0 + z1) / 2
    for z in (z0 + 0.14, middle, z1 - 0.12):
        for a, b in zip(np.linspace(-1.9, 1.9, 13)[:-1], np.linspace(-1.9, 1.9, 13)[1:]):
            m.gap([at(a, z, 0.003), at(b, z, 0.003)], way((a + b) / 2), 0.030)
        for t in np.linspace(-1.8, 1.8, 15):
            m.bolts([at(t, z + 0.065)], way(t), 0.024)
    m.gap([at(0, z0, 0.003), at(0, z1, 0.003)], UP, 0.034)
    for _ in m.both("boiler"):
        m.gap([at(1.12, z0, 0.003), at(1.12, z1, 0.003)], way(1.12), 0.034)
        with m.baked():
            for z in np.linspace(middle + 0.10, z1 - 0.24, slits):
                m.hose([at(t, z, 0.004) for t in np.linspace(1.24, 1.66, 5)], 0.026, "black", 6)
            for z in (z0 + 0.32, z1 - 0.30):
                m.box(at(1.12, z, 0.004), [0.10, 0.07, 0.09], "iron", bottom=True)
    with m.only(0, 1), m.thin():
        m.lathe([0, y + r - 0.02, z1 - 0.26], [(0.105, 0), (0.105, 0.07), (0.075, 0.12)], "gilt", 8, cap="gilt")


def bed_edge(m, x, y, z0, z1, high=0.16, wide=1.0):
    """The edge of a flat bed on both sides: hooks for ropes, and behind a stripe that warns. x: half its width, y: the middle of its edge, z0: its end."""
    for _ in m.both("bed"):
        with m.baked():
            for z in np.arange(z0 + 0.35, z1 - 0.1, 0.58):
                m.box([x + 0.005, y, z], [0.04, high * 0.45, 0.18], "iron")
            m.box([x * 0.52, y, z0 - 0.005], [x * 0.88 * wide, high * 0.7, 0.03], "caution")


def thunderhead():
    """The rocket truck: six pipes as thick as barrels on its back, held by a saddle in the colour of the side, and a truck with a long bonnet."""
    m = Forge(1024, 53)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        for z in (2.80, -1.10, -2.62):
            d.wheel(m, 1.38, z, 0.66, 0.54, hub="lowsteel", lugs=16, bolts=8)
        # Round mudguards: one in front that runs into a step, one flat over both wheels behind.
        arch = lambda z0, r: [(z0 + r * np.sin(t), 0.66 + r * np.cos(t)) for t in np.linspace(1.35, -1.35, 8)]
        for name, z0, low, high in (("front", 2.80, 1.04, 1.70),):
            path = arch(z0, 0.80)
            m.sheet([[[high, y, z] for z, y in path], [[low, y, z] for z, y in path]], "lowsteel", crease=50, coarse=(range(2), (0, 2, 3, 4, 5, 7)))
            m.sheet([[[high, y - 0.09, z] for z, y in path], [[high, y, z] for z, y in path]], "iron", crease=50, coarse=(range(2), (0, 2, 3, 4, 5, 7)))
        m.box([1.36, 0.86, 0.95], [0.62, 0.10, 1.90], "iron", bottom=True, bevel=0.02)
        with m.only(0, 2), m.same("tank"):
            m.tube([1.30, 1.14, 0.28], [1.30, 1.14, 1.12], 0.29, "lowsteel", 12, bevel=0.03)
        with m.baked():
            for z in (0.46, 0.94):
                m.tube([1.30, 1.14, z - 0.03], [1.30, 1.14, z + 0.03], 0.312, "iron", 32)
            m.box([1.36, 0.915, 0.95], [0.50, 0.012, 1.80], "gun")
            for z in np.arange(0.12, 1.85, 0.12):
                m.box([1.36, 0.925, z], [0.48, 0.02, 0.03], "lowsteel")
        # Two steps up to the door.
        with m.only(0), m.same("step"):
            m.box([1.46, 0.50, 1.62], [0.34, 0.06, 0.46], "iron", bottom=True)
            for z in (1.41, 1.83):
                m.box([1.60, 0.68, z], [0.05, 0.32, 0.05], "iron")
        exhaust(m, 0.98, 1.20, 3.36, 1.10, 0.165, 10)
        d.lamp(m, 1.02, 1.36, 4.26, 0.26, 0.26)
        parts.lamp(m, 1.10, 1.20, -4.02, 0.08, "tail", -1, "red")
        # Feet that hold the truck while it fires.
        with m.only(0, 2):
            m.tube([1.40, 0.30, -3.72], [1.40, 1.30, -3.72], 0.11, "gun", 8)
            m.lathe([1.40, 0.16, -3.72], [(0.30, 0), (0.26, 0.10), (0.10, 0.16)], "gun", 10)
        with m.only(0):
            m.hose([[1.25, 0.94, 4.42], [1.25, 0.94, 4.62], [1.02, 0.94, 4.62], [1.02, 0.94, 4.42]][::-1], 0.045, "gilt", 6)
        # The edge of the deck: hooks for ropes, and a stripe that warns behind.
        with m.baked():
            for z in np.arange(-3.6, 0.7, 0.62):
                m.box([1.655, 1.39, z], [0.04, 0.07, 0.20], "iron")
            m.box([0.86, 1.40, -3.975], [1.45, 0.11, 0.03], "caution")
    # The frame and the deck behind.
    m.box([0, 0.92, 0.1], [0.96, 0.40, 8.0], "dark", bottom=True)
    m.box([0, 1.40, -1.62], [3.30, 0.16, 4.70], "lowsteel", bottom=True, bevel=0.03)
    m.row([1.56, 1.48, 0.55], [1.56, 1.48, -3.85], UP, 0.28, 0.028, "forged")
    m.row([-1.56, 1.48, 0.55], [-1.56, 1.48, -3.85], UP, 0.28, 0.028, "forged")
    for z in (-2.95, -3.40):
        m.gap([[-1.60, 1.482, z], [1.60, 1.482, z]], UP, 0.035)
    # The cab, high and square with round edges, its roof in the colour of the side.
    body(m, THUNDER[:2], "team", bevel=0.07)
    m.slab([(1.10, 2.62), (1.10, 1.36), (-1.10, 1.36), (-1.10, 2.62)], 2.74, 2.90, "team", inset=0.02, bevel=0.05, bottom=True)
    rivets(m, [[-1.08, 2.90, 2.55], [1.08, 2.90, 2.55], [1.08, 2.90, 1.38], [-1.08, 2.90, 1.38]], UP, 0.27, 0.03)
    m.face([[-1.02, 2.02, 2.795], [1.02, 2.02, 2.795], [0.94, 2.68, 2.525], [-0.94, 2.68, 2.525]], "glass")
    with m.only(0, 2):
        m.box([0, 2.34, 2.67], [0.09, 0.72, 0.10], "team", bottom=True)
    pane = [[-1.02, 2.02, 2.797], [1.02, 2.02, 2.797], [0.94, 2.68, 2.527], [-0.94, 2.68, 2.527]]
    for _ in m.both("cab"):
        m.face([[1.205, 1.98, 2.66], [1.205, 1.98, 1.72], [1.075, 2.66, 1.76], [1.075, 2.66, 2.40]], "glass")
    cab_fittings(m, *THUNDER, [pane], [[1.205, 1.98, 2.66], [1.205, 1.98, 1.72], [1.075, 2.66, 1.76], [1.075, 2.66, 2.40]])
    # The bonnet: long, with a round back and louvres, and a grille with thick bars.
    bow = [(0.98, 1.12), (0.98, 1.62), (0.84, 1.90), (0.44, 2.04), (-0.44, 2.04), (-0.84, 1.90), (-0.98, 1.62), (-0.98, 1.12)]
    m.loft([[(x * s, 1.12 + (y - 1.12) * h, z) for x, y in bow] for z, s, h in ((2.70, 1.0, 1.0), (4.05, 0.90, 0.90), (4.24, 0.84, 0.82))], "team", ends="iron", crease=28, coarse=(range(3), range(8)))
    d.louvres(m, [[-0.70, 1.18, 4.25], [0.70, 1.18, 4.25], [0.70, 1.74, 4.25], [-0.70, 1.74, 4.25]], count=5, deep=0.06, frame=0.07, material="lowsteel")
    for _ in m.both("bonnet"):
        with m.only(0, 2):
            m.box([0.42, 2.02, 3.38], [0.40, 0.14, 0.80], "iron", bevel=0.02)    # clear of the bonnet, or the baking finds that behind it
        with m.baked():
            for z in np.arange(3.08, 3.72, 0.10):
                m.box([0.42, 2.10, z], [0.32, 0.03, 0.045], "lowsteel")
        # Slits in its side, the joint where it opens, and a clamp.
        side = [[0.972, 1.18, 2.90], [0.972, 1.60, 2.90], [0.895, 1.55, 3.98], [0.895, 1.18, 3.98]]
        with m.baked():
            for q in np.linspace(0.30, 0.78, 7):
                m.solid([[d.on(side, r, q + w, h) for r, w, h in ((0.22, 0, -0.004), (0.22, 0.05, 0.018), (0.88, 0.05, 0.018), (0.88, 0, -0.004))][::-1]], "team")
                m.solid([[d.on(side, r, q + w, h) for r, w, h in ((0.22, 0.05, 0.019), (0.22, 0.066, -0.004), (0.88, 0.066, -0.004), (0.88, 0.05, 0.019))][::-1]], "black")
            m.box([0.955, 1.60, 3.10], [0.05, 0.16, 0.07], "iron")
        m.gap([[0.978, 1.62, 2.74], [0.882, 1.572, 4.03]], [1, 0.2, 0], 0.03)
    m.gap([[0, 2.045, 2.74], [0, 1.952, 4.04]], UP, 0.03)
    m.box([0, 0.98, 4.38], [2.60, 0.34, 0.26], "caution", bottom=True, bevel=0.04)
    m.bolts([[x, y, 4.512] for x in (-0.86, -0.62, 0.62, 0.86) for y in (0.90, 1.06)], [0, 0, 1], 0.035, "forged")

    m.part = 1
    # The turning ring, a plate on it, and two cheeks outside of the box that carry it on pins. Inside of the box they would leave a stain on its paint.
    c = -1.40
    m.lathe([0, 1.42, c], [(1.12, 0), (1.12, 0.17), (0.92, 0.23)], "iron", 18, cap="iron")
    with m.only(0, 1):
        m.box([0, 1.600, c - 0.58], [2.98, 0.07, 2.62], "lowsteel", bottom=True)
    for _ in m.both("cheek"):
        # It turns up around a pin behind, and two pistons push it: tools/blender/limbs.py.
        z = -3.05
        m.solid([[[1.54, 1.56, z + 0.42], [1.54, 1.56, z - 0.24], [1.54, 1.90, z - 0.12], [1.54, 1.90, z + 0.12]], [[1.425, 1.56, z + 0.42], [1.54, 1.56, z + 0.42], [1.54, 1.90, z + 0.12], [1.425, 1.90, z + 0.12]],
                 [[1.54, 1.56, z - 0.24], [1.425, 1.56, z - 0.24], [1.425, 1.90, z - 0.12], [1.54, 1.90, z - 0.12]], [[1.425, 1.90, z + 0.12], [1.54, 1.90, z + 0.12], [1.54, 1.90, z - 0.12], [1.425, 1.90, z - 0.12]]], "lowsteel", 0.02)
        m.tube([1.44, 1.74, z], [1.60, 1.74, z], 0.10, "gilt", 10)
        with m.only(0, 1):
            m.tube([1.49, 1.66, -1.90], [1.49, 1.90, -0.85], 0.085, "iron", 8)
            m.tube([1.49, 1.90, -0.85], [1.49, 2.18, 0.36], 0.045, "steel", 6)
            m.box([1.53, 1.66, -1.98], [0.22, 0.22, 0.20], "iron", bottom=True)
    # The pipes look up a little. Their mouths are wide and dark, with the head of a rocket deep inside.
    for y in (-0.42, 0.42):
        for x in (-0.84, 0.0, 0.84):
            with m.same("pipe"):
                m.place(0, 2.62, c + 0.45, 0, -0.12)
                with m.only(0, 2):
                    drum(m, x, y, [(-1.98, 0.375), (1.62, 0.375)], "bone", 14)
                    drum(m, x, y, [(1.62, 0.41), (2.02, 0.41), (2.02, 0.33)], "iron", 14)
                    drum(m, x, y, [(2.02, 0.33), (1.40, 0.31), (1.40, 0.02)], "sootblack", 14)
                    drum(m, x, y, [(-2.02, 0.28), (-1.98, 0.40), (-1.70, 0.40)], "iron", 14, back="sootblack")
                    drum(m, x, y, [(1.40, 0.22), (1.84, 0.02)], "team", 8)
                with m.only(3):
                    drum(m, x, y, [(-1.98, 0.38), (1.62, 0.38)], "bone", 6, back="sootblack")
                    drum(m, x, y, [(1.62, 0.41), (2.02, 0.41)], "iron", 6, front="sootblack")
    m.place(0, 2.62, c + 0.45, 0, -0.12)
    m.box([0, 0, -0.05], [2.68, 1.76, 2.10], "team", bottom=True, bevel=0.08)
    rivets(m, [[-1.25, 0.88, 0.95], [1.25, 0.88, 0.95], [1.25, 0.88, -1.05], [-1.25, 0.88, -1.05]], UP, 0.28, 0.034)
    m.gap([[-1.26, 0.882, 0], [1.26, 0.882, 0]], UP, 0.04)
    # Ribs around the box, two lids on its back and two on each side, with hinges and clamps.
    lid = lambda quad, a, b: (d.plate(m, quad, a, b, 0.045, "team", 0, slope=0.02), m.outline([d.on(quad, x, y, 0.0) for x, y in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))], -0.03, 0, 0.035))
    roof = [[-1.26, 0.88, 0.94], [1.26, 0.88, 0.94], [1.26, 0.88, -1.04], [-1.26, 0.88, -1.04]]
    with m.only(0, 1):
        for a in ((0.07, 0.47), (0.53, 0.93)):
            lid(roof, a, (0.57, 0.88))
        for x in (-1.13, 1.13):
            for z in (0.72, -0.84):
                with m.only(0), m.same("eye"):
                    m.hose([[x - 0.09, 0.86, z], [x - 0.07, 1.00, z], [x + 0.07, 1.00, z], [x + 0.09, 0.86, z]], 0.028, "gun", 3)
    with m.baked():
        for x in (-0.95, -0.40, 0.40, 0.95):
            m.box([x, 0.90, -0.17], [0.10, 0.035, 0.12], "iron")
            m.box([x, 0.90, -0.83], [0.07, 0.035, 0.14], "gun")
    for _ in m.both("box"):
        wall = [[1.34, -0.80, 0.92], [1.34, -0.80, -1.02], [1.34, 0.80, -1.02], [1.34, 0.80, 0.92]]
        with m.only(0, 1):
            for z in (0.84, -0.05, -0.94):
                m.solid([[[1.40, y0, z + e] for y0, e in ((-0.76, 0.05), (-0.76, -0.05), (0.80, -0.05), (0.80, 0.05))]] + [[[x0, y, z + e] for x0, y in ((1.335, -0.78), (1.40, -0.76), (1.40, 0.80), (1.335, 0.84))][::w] for e, w in ((0.05, 1), (-0.05, -1))] + [[[1.335, 0.84, z + 0.05], [1.40, 0.80, z + 0.05], [1.40, 0.80, z - 0.05], [1.335, 0.84, z - 0.05]]], "team")
            for a in ((0.09, 0.42), (0.58, 0.91)):
                lid(wall, a, (0.50, 0.90))
        with m.baked():
            for a in (0.16, 0.35, 0.65, 0.84):
                m.box(d.on(wall, a, 0.905, 0.02), [0.05, 0.10, 0.12], "iron")
                m.box(d.on(wall, a, 0.505, 0.02), [0.05, 0.12, 0.07], "gun")
        for a in (0.06, 0.94):
            m.row(d.on(wall, a, 0.03), d.on(wall, a, 0.46), [1, 0, 0], 0.2, 0.03)
    # The ends of the pipes: a lid with a grip, and the wire that lights the rocket.
    for y in (-0.42, 0.42):
        for x in (-0.84, 0.0, 0.84):
            with m.same("fuse"):
                m.place(0, 2.62, c + 0.45, 0, -0.12)
                with m.only(0, 0 if y > 0 else -1):
                    m.hose([[x, y, -2.01], [x + 0.05, y + 0.06, -2.14], [x + 0.15, y + 0.30, -2.10], [x + 0.17, y + 0.37, -1.86], [x + 0.17, y + 0.39, -1.05]], 0.030, "gun", 4)
                with m.baked():
                    drum(m, x, y, [(-2.022, 0.265), (-2.045, 0.255), (-2.045, 0.215), (-2.022, 0.205)][::-1], "lowsteel", 28)
                    drum(m, x, y, [(-2.022, 0.10), (-2.05, 0.09)][::-1], "iron", 16, back="iron")
    with m.baked():
        for y in (-0.42, 0.42):
            for x in (-0.84, 0.0, 0.84):
                m.place(0, 2.62, c + 0.45, 0, -0.12)
                for z in (-1.45, 1.38):
                    drum(m, x, y, [(z - 0.05, 0.37), (z - 0.045, 0.395), (z + 0.045, 0.395), (z + 0.05, 0.37)], "iron", 28)
    m.place()
    m.part = 0
    parts.aerial(m, -0.90, 2.88, 1.52, 1.75, (-0.05, -0.12))
    thunder_gear(m, c)
    return m


def thunder_gear(m, c):
    """Two drivers who live in their cab, and six pipes on which everybody writes something."""
    door = lambda s: ([s * 1.196, 1.45, 2.20], unit([s, -0.13, 0]))
    m.sign("number", *door(1), 0.56, on="team"), m.sign("habit", *door(-1), 0.52, on="team")
    # On the roof: a roll, a can, a flask; on the bonnet a rope and a bird of brass that somebody cast himself.
    d.roll(m, [0.12, 3.02, 1.56], [0.92, 3.02, 1.56], 0.115, "thunder roll", 2)
    g.jerry(m, 0.62, 2.905, 1.86, 0.1, "bone")
    for x in (-1.0, 1.0):
        for z in (1.46, 2.46):
            g.eye(m, [x, 2.905, z], UP, (0, 0, 1), 0.06, 0.02)
    g.rope(m, [[-0.55, 1.96, 3.92], [-0.30, 2.05, 3.60], [0.0, 2.08, 3.72], [0.26, 2.04, 3.90], [0.06, 2.01, 4.00], [-0.2, 2.02, 3.88], [-0.05, 2.08, 3.30], [-0.46, 2.08, 2.95]], 0.024)
    with m.only(0, 1):
        m.lathe([0, 1.93, 4.12], [(0.05, 0), (0.03, 0.03), (0.03, 0.06)], "gilt", 8, cap="gilt")
        m.tube([0, 2.02, 4.02], [0, 2.06, 4.22], 0.045, "gilt", 8, thin=0.02)
        for s in (-1, 1):
            m.solid([[[s * 0.02, 2.05, 4.16], [s * 0.20, 2.16, 4.02], [s * 0.02, 2.04, 4.04]][::s], [[s * 0.02, 2.05, 4.16], [s * 0.20, 2.16, 4.02], [s * 0.02, 2.04, 4.04]][::-s]], "gilt")
    # In front: hooks with a chain, a winch between the bars, a shovel on the guard.
    g.rope(m, [[-0.86, 1.02, 4.53], [-0.5, 0.80, 4.58], [0, 0.72, 4.60], [0.5, 0.80, 4.58], [0.86, 1.02, 4.53]], 0.030)
    for s in (-1, 1):
        g.mudflap(m, s * 1.38, 0.34, 1.02, 1.96, 0.62), g.mudflap(m, s * 1.38, 0.34, 1.30, -3.42, 0.62)
        arch = unit([s * 0.0, 1, 0.12])
        g.shovel(m, [s * 1.46, 1.468, 3.06], [s * 1.46, 1.468, 2.42], arch, "axe" if s > 0 else "pick")
        m.tread([s * 1.36, 0.92, 1.6], 0.45, 0.6), m.tread([s * 1.22, 1.62, 1.75], 0.28, 0.6)
        g.grab(m, [s * 0.985, 1.36, 3.30], [s * 0.965, 1.36, 3.56], 0.05, 0.013, [s, 0, 0])
    # At the edge of the deck: a shelf with cans, a box, ropes, and a ladder behind.
    m.box([-1.40, 0.90, -0.20], [0.46, 0.05, 0.42], "gun", bottom=True)
    for z in (-0.09, -0.30):
        g.jerry(m, -1.40, 0.92, z, 0, "plain")
    d.crate(m, 1.42, 0.88, -0.18, (0.44, 0.40, 0.44), "bone", "thunder tools")
    d.crate(m, 0.98, 1.48, -3.74, (0.86, 0.34, 0.34), "bone", "thunder box")
    for x in (-1.32, -1.08, -0.84):
        g.jerry(m, x, 1.48, -3.74, np.pi / 2, "plain" if x != -1.08 else "bone")
    g.coil(m, 0.08, 1.482, -3.70, 0.17, 4, 0.024, "thunder coil")
    g.ladder(m, [0.0, 0.62, -3.95], [0.0, 1.44, -3.99], [0, 0, -1], 0.44, 4, 0.08)
    m.sign("bar", [0.86, 1.02, -3.905], [0, 0, -1], 0.24), m.sign("bar", [-0.86, 1.02, -3.905], [0, 0, -1], 0.24)
    for s in (-1, 1):    # rails along the deck
        with m.only(0, 1), m.thin():
            m.tube([s * 1.60, 1.70, 0.60], [s * 1.60, 1.70, -0.40], 0.018, "gun", 5)
            for z in (0.60, 0.10, -0.40):
                m.tube([s * 1.60, 1.48, z], [s * 1.60, 1.70, z], 0.016, "gun", 5)
    # On the launcher, in the place of its box.
    m.part = 1
    for s in (-1, 1):
        m.place(0, 2.62, c + 0.45, 0, -0.12)
        m.sign("number" if s > 0 else "tally", [s * 1.342, -0.38, 0.40], [s, 0, 0], 0.60, on="team")
        m.sign("joke" if s > 0 else "hands", [s * 1.342, -0.40, -0.50], [s, 0, 0], 0.52, on="team")
        m.sign("hot", [s * 0.78, 0.884, -0.32], UP, 0.24, (0, 0, 1), on="team")
        for x, y in ((0.84, 0.42), (0.84, -0.42)):
            m.sign("soot", [s * (x + 0.376), y, 1.36], [s, 0, 0], 0.52), m.sign("chalk", [s * (x + 0.377), y, -1.52], [s, 0, 0], 0.30)
        m.sign("soot", [s * 0.84, 0.42 + 0.377, 1.34], UP, 0.52, (0, 0, 1)), m.sign("bare", [s * 0.42, 0.884, 0.70], UP, 0.34, (0, 0, 1), on="team")
        with m.only(0, 1), m.thin():    # a rail that one holds while loading
            m.hose([[s * 1.10, 0.86, 0.60], [s * 1.10, 1.02, 0.56], [s * 1.10, 1.02, -0.50], [s * 1.10, 0.86, -0.54]], 0.020, "gun", 5)
    m.sign("soot", [0, 0.42 + 0.377, 1.34], UP, 0.52, (0, 0, 1)), m.sign("chalk", [0, 0.42 + 0.378, -1.45], UP, 0.34, (0, 0, -1))
    m.tread([0, 0.88, 0.4], 0.8, 0.4)
    m.place()
    m.part = 0


# ---- At sea and in the air ----

def pike():
    """The submarine: a grey fish with a dark back, a saw on its long nose, tanks in the colour of the side beside a high tower, and a great screw."""
    m = Forge(1024, 54)
    m.lighter = True
    m.dusty = False
    m.worn = wear.ship(soot=[((0.46, 4.62, -3.55), 1.3), ((-0.46, 4.62, -3.55), 1.3), ((0, 4.5, 9.2), 0.8)])
    #      z     half width, top, bottom
    form = [(-10.60, 0.42, 2.50, 1.55), (-9.6, 0.80, 2.85, 1.15), (-8.0, 1.36, 3.28, 0.62), (-5.6, 1.86, 3.60, 0.18), (-2.4, 2.10, 3.72, 0.0), (1.4, 2.14, 3.74, 0.0), (4.6, 1.96, 3.68, 0.10),
            (7.2, 1.60, 3.48, 0.45), (9.0, 1.20, 3.20, 0.90), (10.3, 0.84, 2.92, 1.35), (11.0, 0.48, 2.66, 1.75), (11.2, 0.16, 2.42, 2.0)]
    n = 16
    def ring(z, wide, top, low, grow=0.0):
        points = []
        for t in np.arange(n) * TURN / n:
            a, b = np.cos(t), np.sin(t)
            points.append([(wide + grow) * np.sign(a) * abs(a) ** 0.88, (top + low) / 2 + ((top - low) / 2 + grow) * np.sign(b) * abs(b) ** 0.88, z])
        return points
    rings = np.array([ring(*f) for f in form])
    far = lambda count: (range(0, len(form)), range(count))
    # Below: dark. Above: light plates.
    m.sheet(rings[:, [8, 9, 10, 11, 12, 13, 14, 15, 0]], "iron", crease=50, coarse=far(9))
    m.sheet(rings[:, :9], "forged", crease=50, coarse=far(9))
    m.face(rings[-1], "forged")
    at = lambda z, k: np.array([np.interp(z, [f[0] for f in form], [f[k] for f in form])])[0]
    # The deck: a dark casing along the back.
    zs = [-8.6, -6.0, -2.0, 2.0, 5.0, 7.6, 9.6]
    half = [0.34, 0.74, 0.96, 0.98, 0.92, 0.72, 0.36]
    high = [at(z, 2) + 0.16 for z in zs]
    m.sheet([[[-w, y, z] for w, y, z in zip(half, high, zs)], [[w, y, z] for w, y, z in zip(half, high, zs)]], "iron", crease=50, coarse=(range(2), range(7)))
    for _ in m.both("hull"):
        m.sheet([[[w + 0.10, y - 0.42, z] for w, y, z in zip(half, high, zs)], [[w, y, z] for w, y, z in zip(half, high, zs)]][::-1], "lowsteel", crease=50, coarse=(range(2), range(7)))
        # The tanks: long bulges on the shoulders, in the colour of the side.
        tank = [(-7.0, 0.10, 0.10), (-6.4, 0.42, 0.40), (-4.8, 0.62, 0.66), (0.0, 0.70, 0.74), (3.6, 0.62, 0.66), (5.0, 0.40, 0.40), (5.6, 0.10, 0.10)]
        rows = []
        for z, a, b in tank:
            x, y = at(z, 1) * 0.86, 2.72
            rows.append([[x + a * 1.10 * np.cos(t), y + b * 1.15 * np.sin(t), z] for t in np.arange(20) * TURN / 20])
        m.loft(rows, "team", crease=40, coarse=(range(7), range(0, 20, 2)))
        for k in (2, 3, 4):
            m.weld([p for p in rows[k][:10]], 0.05, "seam")
        # Mouths of the torpedoes, an eye, and the teeth of the saw stand on the nose.
        for z, y in ((9.75, 2.62), (9.35, 1.98)):
            with m.only(0, 2), m.same("mouth"):
                m.place(at(z, 1) * 0.80, y, z, 0.20)
                drum(m, 0, 0, [(-0.5, 0.25), (0.42, 0.25), (0.42, 0.18), (0.30, 0.17)], "gilt", 12, front="black")
                m.place()
        # Planes in front, large ones behind.
        for z0, z1, x0, x1, y, long, paint in ((7.7, 6.2, 1.2, 2.62, 2.70, 0.55, "bone"), (-7.6, -9.7, 0.9, 2.62, 2.15, 0.45, "team")):
            m.solid([[[x0, y + 0.10, z0], [x1, y + 0.05, z0 - long], [x1, y + 0.05, z1 - 0.1], [x0, y + 0.10, z1]], [[x0, y - 0.10, z1], [x1, y - 0.05, z1 - 0.1], [x1, y - 0.05, z0 - long], [x0, y - 0.10, z0]],
                     [[x0, y - 0.10, z0], [x1, y - 0.05, z0 - long], [x1, y + 0.05, z0 - long], [x0, y + 0.10, z0]], [[x1, y - 0.05, z0 - long], [x1, y - 0.05, z1 - 0.1], [x1, y + 0.05, z1 - 0.1], [x1, y + 0.05, z0 - long]],
                     [[x1, y - 0.05, z1 - 0.1], [x0, y - 0.10, z1], [x0, y + 0.10, z1], [x1, y + 0.05, z1 - 0.1]]], paint, 0.02)
        for z in (-7.2, -4.0, 0.4, 6.4):
            w, t, l = at(z, 1), at(z, 2), at(z, 3)
            m.gap([p for p in ring(z, w, t, l, 0.012)[1:4]], [1, 0.6, 0], 0.05)
        exhaust(m, 0.46, 3.70, 4.62, -3.55, 0.19, 12)
        rail(m, [[np.interp(z, zs, half) - 0.05, np.interp(z, zs, high), z] for z in (8.6, 7.2, 5.0, 3.0)], 0.70)
        rail(m, [[np.interp(z, zs, half) - 0.05, np.interp(z, zs, high), z] for z in (-3.9, -6.0, -8.2)], 0.70)
        rail(m, [[0.40, 6.24, 1.9], [0.90, 6.24, 1.1], [0.90, 6.24, -1.6], [0.40, 6.24, -2.4]], 0.62, "bridge")
    # The saw on the nose cuts nets.
    for z, h in ((10.55, 0.50), (9.95, 0.62), (9.35, 0.70), (8.75, 0.70)):
        y = at(z, 2) - 0.06
        with m.only(0, 3):
            m.solid([[[0.09, y, z + 0.30], [0.09, y, z - 0.30], [0.03, y + h, z - 0.12]], [[-0.09, y, z - 0.30], [-0.09, y, z + 0.30], [-0.03, y + h, z - 0.12]],
                     [[-0.09, y, z + 0.30], [0.09, y, z + 0.30], [0.03, y + h, z - 0.12], [-0.03, y + h, z - 0.12]], [[0.09, y, z - 0.30], [-0.09, y, z - 0.30], [-0.03, y + h, z - 0.12], [0.03, y + h, z - 0.12]]], "gun")
    # The rudder.
    m.solid([[[0.10, 2.5, -7.9], [0.10, 2.5, -9.8], [0.05, 4.40, -9.9], [0.05, 4.40, -9.0]], [[-0.10, 2.5, -9.8], [-0.10, 2.5, -7.9], [-0.05, 4.40, -9.0], [-0.05, 4.40, -9.9]],
             [[-0.10, 2.5, -7.9], [0.10, 2.5, -7.9], [0.05, 4.40, -9.0], [-0.05, 4.40, -9.0]], [[0.10, 2.5, -9.8], [-0.10, 2.5, -9.8], [-0.05, 4.40, -9.9], [0.05, 4.40, -9.9]], [[-0.05, 4.40, -9.0], [0.05, 4.40, -9.0], [0.05, 4.40, -9.9], [-0.05, 4.40, -9.9]]], "team", 0.02)
    # The tower: light walls that lean in, a broad roof in the colour of the side, a dark bridge in front.
    z = -0.2
    foot = [(0.42, 2.7), (0.95, 1.7), (0.95, -1.9), (0.42, -2.9), (-0.42, -2.9), (-0.95, -1.9), (-0.95, 1.7), (-0.42, 2.7)]
    head = [(0.40, 1.95), (0.84, 1.15), (0.84, -1.5), (0.40, -2.3), (-0.40, -2.3), (-0.84, -1.5), (-0.84, 1.15), (-0.40, 1.95)]
    m.slab(foot, 3.70, 6.00, "team", high=head, bevel=0.06)
    wide = lambda points, s, dz=0.0: [(x * s, (zz + 0.2) * s - 0.2 + dz) for x, zz in points]
    m.slab(wide(head, 1.16), 5.96, 6.24, "team", inset=0.01, bevel=0.06, bottom=True)
    star(m, 0, 6.24, -0.35, 0.78, 0.04)
    with m.only(0, 2):
        m.box([0, 6.30, 1.30], [0.90, 0.16, 0.66], "iron", bevel=0.04)
    with m.only(0, 1):
        for _ in m.both("tower"):
            for zz in (0.9, 0.1, -0.7):
                m.tube([0.88, 5.42, zz], [0.94, 5.42, zz], 0.17, "gilt", 12)
                m.disc([0.945, 5.42, zz], [1, 0.05, 0], 0.12, "lantern", 12)
    with m.only(0, 2):
        for x, zz, top in ((0, -0.95, 8.80), (0.30, -1.35, 8.10), (-0.30, -1.45, 7.70)):
            m.tube([x, 6.2, zz], [x, top, zz], 0.13, "gun", 8)
        m.box([0, 8.78, -0.86], [0.30, 0.26, 0.40], "gun", bottom=True, bevel=0.03)
        m.box([-0.30, 7.72, -1.45], [1.10, 0.36, 0.12], "gun", bottom=True, bevel=0.02)
    for side in (-1, 1):
        so.number(m, "14", [side * 0.90, 4.60, -0.35], [side, 0.05, 0], [0, 1, 0], 0.95)
    # Lids of the missiles on the deck behind the tower.
    for zz in (-4.55, -5.75, -6.9):
        with m.only(0, 2), m.same("lid"):
            m.lathe([0, at(zz, 2) + 0.14, zz], [(0.50, 0), (0.50, 0.10), (0.42, 0.15)], ["gilt", "bone"], 14, cap="bone")
    d.hatch(m, 0, at(3.8, 2) + 0.16, 3.7, 0.30, scopes=0)
    # The gun on its ring in front of the tower.
    m.lathe([0, 3.72, 6], [(0.78, 0), (0.78, 0.18)], "lowsteel", 16, cap="iron")
    m.part = 1
    shield, crown = [(0.34, 6.70), (0.64, 6.36), (0.64, 5.40), (-0.64, 5.40), (-0.64, 6.36), (-0.34, 6.70)], [(0.28, 6.36), (0.48, 6.16), (0.48, 5.48), (-0.48, 5.48), (-0.48, 6.16), (-0.28, 6.36)]
    m.slab(shield, 3.92, 4.86, "bone", high=crown, bevel=0.05)
    m.slab(crown, 4.84, 4.96, "team", bevel=0.03)
    m.box([0, 4.48, 6.56], [0.44, 0.44, 0.40], "gun", bottom=True, bevel=0.04)
    m.part = 2
    drum(m, 0, 4.50, [(6.50, 0.19), (7.30, 0.19), (7.34, 0.14), (8.70, 0.13)], "iron", 10)
    drum(m, 0, 4.50, [(8.66, 0.14), (8.72, 0.20), (9.14, 0.20), (9.20, 0.17)], "iron", 10, front="black", back="iron")
    m.part = 3
    # The screw.
    drum(m, 0, 2.0, [(-11.65, 0.05), (-11.45, 0.26), (-10.62, 0.40)], "gilt", 12)
    for t in np.arange(5) * TURN / 5:
        p = lambda r, a, zz: [r * np.cos(t + a), 2.0 + r * np.sin(t + a), zz]
        with m.same("blade"):
            q = [p(0.30, -0.15, -11.25), p(0.95, -0.42, -11.42), p(1.30, 0.02, -11.12), p(1.18, 0.36, -10.86), p(0.30, 0.30, -10.80)]
            m.face(q, "gilt")
            m.face(q[::-1], "gilt")
    return m


def bomb_bay(m):
    """What hangs under the gondola of the airship, seen from below and from the side: doors for the bombs, ribs, lamps, a gunner behind glass, brackets, a ladder of rope."""
    y = -9.45
    for _ in m.both("bay"):
        # Three pairs of doors, each leaf a plate with a slanted edge, and stripes around them that warn.
        for n, z in enumerate((-3.02, -0.9, 1.22)):
            leaf = [[0.05, y, z + 0.98], [0.05, y, z - 0.98], [0.93, y, z - 0.98], [0.93, y, z + 0.98]]
            with m.only(0, 1), m.same("leaf"):
                d.plate(m, leaf, thick=0.09, material="forged", bevel=0, slope=0.06)
            m.outline([[q[0], y - 0.092, q[2]] for q in leaf], 0.17, 0.32, 0.08, 0.06)
            with m.baked():
                m.box([0.30, y - 0.10, z], [0.14, 0.05, 0.56], "iron", bottom=True)
            with m.only(0, 1):
                for e in (-0.62, 0.62):
                    with m.same("hinge"):
                        m.box([0.99, y + 0.02, z + e], [0.16, 0.18, 0.20], "gilt", bottom=True)
        with m.only(0, 1):
            m.face([[1.03, -9.056, -4.62], [1.21, -9.056, -4.62], [1.21, -9.056, 2.82], [1.03, -9.056, 2.82]], "caution")
            m.face([[1.257, -8.98, 2.86], [1.257, -8.98, -4.66], [1.257, -8.68, -4.66], [1.257, -8.68, 2.86]], "caution")
            # Ribs on the wall of the box, and lamps between them.
            for z in (-4.55, -2.75, -0.9, 0.95, 2.75):
                with m.same("rib of the bay"):
                    m.box([1.29, -7.92, z], [0.16, 2.16, 0.20], "lowsteel", bottom=True)
            for z in (-3.65, -1.82, 0.02, 1.85):
                with m.same("lamp of the bay"):
                    m.tube([1.22, -7.35, z], [1.34, -7.35, z], 0.25, "gilt", 8)
                    m.disc([1.345, -7.35, z], [1, 0, 0], 0.18, "lantern", 8)
            # Brackets up to the gondola.
            for z in (-4.2, 2.4):
                with m.same("bracket"):
                    m.tube([1.24, -8.3, z], [1.34, -6.60, z + (1.1 if z > 0 else -1.1)], 0.10, "gun", 5, ends=False)
        for z in (-3.65, -1.82, 0.02, 1.85):
            m.outline([[1.252, -8.92, z + 0.74], [1.252, -8.92, z - 0.74], [1.252, -7.80, z - 0.74], [1.252, -7.80, z + 0.74]], 0.12, 0.28, 0.08, 0.06)
            with m.baked():
                m.box([1.27, -8.36, z + 0.42], [0.06, 0.32, 0.09], "gilt")
        # The gondola itself: joints of its plates, and rivets.
        for z in np.arange(-8.0, 9.6, 1.65):
            m.gap([[1.32, -6.84, z * 0.95], [1.812, -5.60, z], [1.812, -5.05, z]], [1, -0.35, 0], 0.10)
            m.row([1.38, -6.72, z * 0.95 + 0.16], [1.80, -5.66, z + 0.16], [1, -0.4, 0], 0.30, 0.07, "forged")
        m.row([1.815, -5.45, 9.4], [1.815, -5.45, -8.4], [1, 0, 0], 0.40, 0.07, "forged")
        m.row([1.815, -3.75, 9.4], [1.815, -3.75, -8.4], [1, 0, 0], 0.40, 0.07, "forged")
    with m.only(0, 1):    # stripes between the doors
        for z in (-4.09, -1.96, 0.16, 2.29):
            m.face([[-0.96, y - 0.012, z + 0.10], [-0.96, y - 0.012, z - 0.10], [0.96, y - 0.012, z - 0.10], [0.96, y - 0.012, z + 0.10]], "caution")
    for z in (-6.9, 4.4, 5.9):
        m.gap([[-1.25, -6.904, z], [1.25, -6.904, z]], -UP, 0.10)
    # A lid behind, and from it a ladder of rope.
    lid = [[-0.62, -6.90, -5.35], [0.62, -6.90, -5.35], [0.62, -6.90, -6.65], [-0.62, -6.90, -6.65]][::-1]
    m.outline(lid, 0.02, 0.26, 0.10, 0.06)
    with m.only(0), m.thin():
        rope = lambda t: np.array([0.0, -6.88 - 2.45 * t, -6.35 - 0.35 * t * t])
        for x in (-0.32, 0.32):
            m.hose([rope(t) + [x, 0, 0] for t in (0, 0.5, 1)], 0.035, "rope", 3)
        for t in np.linspace(0.12, 0.98, 7):
            m.tube(rope(t) - [0.40, 0, 0], rope(t) + [0.40, 0, 0], 0.042, "wood", 4, ends=False)
    # Lamps for landing, and a plate with bolts between them.
    with m.only(0, 1):
        for x in (-0.55, 0.55):
            with m.same("lamp for landing"):
                m.tube([x, -6.80, 7.7], [x, -7.02, 7.76], 0.30, "gilt", 9)
                m.disc([x, -7.025, 7.762], [0, -1, 0.25], 0.23, "lantern", 9)
        d.plate(m, [[0.75, -6.90, 3.35], [-0.75, -6.90, 3.35], [-0.75, -6.90, 3.95], [0.75, -6.90, 3.95]][::-1], thick=0.08, material="forged", bevel=0, slope=0.05)
    # The gunner lies in a ball of glass under the bow.
    m.place(0, -6.86, 5.15)
    with m.only(0, 1):
        m.lathe([0, 0, 0], [(1.02, 0.10), (1.02, -0.16), (0.90, -0.20)][::-1], "gilt", 14)
        m.lathe([0, 0, 0], [(0.02, -0.98), (0.55, -0.82), (0.84, -0.50), (0.92, -0.10)], "lantern", 12)
        for x in (-0.18, 0.18):
            m.tube([x, -0.52, 0.55], [x, -0.72, 1.95], 0.075, "gun", 6)
    with m.only(0):    # the frame of his window
        for t in np.arange(6) * TURN / 6:
            with m.same("frame of the ball"):
                m.hose([[r * np.sin(t), h, r * np.cos(t)] for r, h in ((0.05, -0.985), (0.55, -0.83), (0.845, -0.505), (0.93, -0.10))], 0.050, "iron", 3)
        m.hose([[0.70 * np.sin(t), -0.68, 0.70 * np.cos(t)] for t in np.linspace(0, TURN, 13)], 0.045, "iron", 3)
    m.place()


def zeppelin():
    """The iron airship: a pointed ship of plates and hoops, with a broad belt and fins in the colour of the side, four engines out at its flanks and a long gondola for bombs."""
    m = Forge(1024, 55)
    m.lighter = True
    m.dusty = False
    cy = 3.0
    form = [(-22.0, 0.5), (-20.4, 1.9), (-17.4, 3.7), (-13.6, 5.35), (-9.0, 6.75), (-4.0, 7.5), (1.0, 7.7), (6.0, 7.45), (10.4, 6.6), (14.0, 5.35), (17.2, 3.75), (18.8, 2.75), (20.6, 1.5), (22.05, 0.25)]
    fz, fr = np.array(form).T
    slope = np.gradient(fr, fz)

    def where(z):
        """Its radius there, on a smooth curve. The light shape must lie within 3 cm of the dense one, or the baking finds nothing."""
        k = int(np.clip(np.searchsorted(fz, z) - 1, 0, len(fz) - 2))
        h = fz[k + 1] - fz[k]
        t = (z - fz[k]) / h
        return float((1 + 2 * t) * (1 - t) ** 2 * fr[k] + t * (1 - t) ** 2 * h * slope[k] + t * t * (3 - 2 * t) * fr[k + 1] + t * t * (t - 1) * h * slope[k + 1])
    n = 36
    ring = lambda z, r: [[r * np.cos(t), cy + r * np.sin(t), z] for t in np.arange(n) * TURN / n]

    def skin(z0, z1, paint, count):
        """count: how many rows of plates; the far levels have half and a quarter of them."""
        rows = [ring(z, where(z)) for z in np.linspace(z0, z1, count + 1)]
        with m.only(0, 2), m.whole():
            m.sheet(rows, paint, True, 30, coarse=(range(0, count + 1, 2), range(0, n, 2)))
        with m.only(3), m.whole():
            m.sheet(rows, paint, True, 40, coarse=(range(0, count + 1, 4), range(0, n, 4)))
    skin(-22.0, -13.6, "darksteel", 8)
    skin(-13.6, 10.4, "team", 12)
    skin(10.4, 22.05, "darksteel", 8)
    # Hoops and long girders, with rivets on both sides.
    for z, paint, wide in ((17.2, "gilt", 0.26), (10.4, "gilt", 0.30), (-13.6, "gilt", 0.30)):
        r = where(z) + 0.02
        with m.only(0, 2), m.whole():
            m.sheet([ring(z - wide, where(z - wide) - 0.05), ring(z - wide, r + 0.18), ring(z + wide, r + 0.18), ring(z + wide, where(z + wide) - 0.05)], paint, True, 30, coarse=(range(4), range(0, n, 2)))
    with m.baked():
        for z in (-9.0, -4.4, 1.0, 5.8):
            m.hose([*ring(z, where(z) + 0.02), ring(z, where(z) + 0.02)[0]], 0.07, "seam", 6)
        for t in np.arange(10) * TURN / 10:
            m.hose([[(where(z) + 0.02) * np.cos(t), cy + (where(z) + 0.02) * np.sin(t), z] for z in np.linspace(-13.4, 10.2, 16)], 0.09, "seam", 6)
        for z in (-12.8, -9.5, -8.5, 0.5, 1.5, 9.6):
            for t in np.linspace(0.1, np.pi - 0.1, 34):
                w = np.array([np.cos(t), np.sin(t), 0])
                m.bolts([w * (where(z) + 0.0) + [0, cy, z]], w, 0.10)
    # Two tubs with guns on the back, the sign of the union between them.
    for z in (13.2, -10.9):
        y = cy + where(z)
        with m.only(0, 2), m.same("tub"):
            m.lathe([0, y - 0.35, z], [(1.15, 0), (1.15, 0.95), (0.92, 0.95), (0.92, 0.55)], "lowsteel", 14, cap="dark")
        with m.only(3):
            m.lathe([0, y - 0.35, z], [(1.15, 0), (1.15, 0.95)], "lowsteel", 7, cap="dark")
        for x in (-0.22, 0.22):
            with m.only(0, 2), m.same("tub gun"):
                m.tube([x, y + 0.80, z - 0.5], [x, y + 1.15, z + 1.9], 0.13, "gun", 8)
    star(m, 0, cy + 7.64, 1.0, 2.7, 0.10, 7.7)
    # Fins like a cross of four broad blades, their rudders in the light tone.
    for k in range(4):
        out = np.array([[1, 0, 0], [0, 1, 0], [-1, 0, 0], [0, -1, 0]][k], float)
        flat = np.array([[0, 1, 0], [1, 0, 0], [0, 1, 0], [1, 0, 0]][k], float)
        reach = [8.75, 8.80, 8.75, 8.0][k]
        p = lambda r, z, s: np.array([0, cy, z]) + out * r + flat * s
        for outline, paint in (([(2.6, -12.8), (reach - 0.6, -17.6), (reach, -19.0), (reach, -20.0), (1.6, -20.0)], "team"), ([(1.2, -20.1), (reach, -20.1), (reach - 0.3, -22.1), (1.2, -21.7)], "darksteel")):
            a, b = [p(r, z, 0.24) for r, z in outline], [p(r, z, -0.24) for r, z in outline]
            if np.dot(np.cross(a[1] - a[0], a[2] - a[0]), flat) < 0:
                a, b = a[::-1], b[::-1]
            m.solid([a, b[::-1]] + [[b[i], b[(i + 1) % len(b)], a[(i + 1) % len(a)], a[i]] for i in range(len(a))], paint, 0.06)
            for q, w in ((a, flat), (b, -flat)):
                rivets(m, q, w, 0.6, 0.07, 0.35)
    # The gondola: a long boat of iron with a row of lit windows and a belly for the bombs.
    keel = [(1.1, 11.5), (1.8, 9.6), (1.8, -8.6), (1.1, -10.6), (-1.1, -10.6), (-1.8, -8.6), (-1.8, 9.6), (-1.1, 11.5)]
    m.slab([(x * 0.72, z * 0.94) for x, z in keel], -6.9, -5.6, "lowsteel", high=keel, bottom=True)
    m.slab(keel, -5.6, -3.4, "forged")
    m.box([0, -7.9, -0.9], [2.5, 2.3, 7.6], "iron", bottom=True, bevel=0.08)
    m.box([0, -9.2, -0.9], [2.0, 0.5, 6.6], "lowsteel", bottom=True, bevel=0.05)
    bomb_bay(m)
    for _ in m.both("gondola"):
        for z in np.arange(-7.4, 9.0, 1.65):
            with m.only(0, 1), m.same("window"):
                m.box([1.82, -4.55, z], [0.10, 0.80, 1.00], "iron", bottom=True)
                m.face([[1.875, -4.85, z + 0.4], [1.875, -4.85, z - 0.4], [1.875, -4.25, z - 0.4], [1.875, -4.25, z + 0.4]], "lantern")
        with m.only(2, 3):
            m.face([[1.81, -4.95, 9.4], [1.81, -4.95, -7.9], [1.81, -4.15, -7.9], [1.81, -4.15, 9.4]], "iron")
    # The engines stand far out on struts. Their screws turn: parts 8 to 11 around the joints of the Models table.
    for number, (x, z) in enumerate(((6.7, 9.2), (-6.7, 9.2), (6.7, -7.4), (-6.7, -7.4))):
        y = -2.6
        m.part = 0
        with m.same("engine"):
            m.place(x, y, z)
            drum(m, 0, 0, [(-2.0, 0.55), (-1.5, 0.98), (1.2, 1.08), (1.5, 0.98)], "iron", 12)
            drum(m, 0, 0, [(1.5, 1.14), (1.9, 1.10), (2.1, 0.80), (1.7, 0.70)], "gilt", 12, front="black")
        m.place()
        inward = -np.sign(x)
        with m.only(0, 2):
            for a, b in ((0.9, 1.2), (-0.9, -1.2)):
                m.tube([x + inward * 0.6, y + 0.5, z + a], [x + inward * 2.6, y + 2.2, z + b], 0.20, "gun", 6, ends=False)
        with m.only(0, 2), m.same("pipe"):
            m.place(x, y, z)
            m.tube([0, 0.8, -0.4], [0, 1.75, -0.9], 0.30, "iron", 10)
            m.disc([0, 1.76, -0.905], [0, 0.88, -0.46], 0.22, "ember", 10)
        m.place()
        m.part = 8 + number
        with m.same("screw"):
            m.place(x, y, z)
            drum(m, 0, 0, [(-2.75, 0.05), (-2.55, 0.32), (-2.02, 0.42)], "gilt", 10)
        for t in np.arange(3) * TURN / 3:
            with m.same("screw blade"):
                m.place(x, y, z)
                v = lambda r, a, zz: [r * np.cos(t) - a * np.sin(t), r * np.sin(t) + a * np.cos(t), zz]
                q = [v(0.3, -0.18, -2.20), v(1.2, -0.36, -2.22), v(2.05, -0.22, -2.26), v(2.05, 0.18, -2.44), v(1.2, 0.30, -2.48), v(0.3, 0.18, -2.42)]
                m.face(q, "wood")
                m.face(q[::-1], "wood")
        m.place()
    m.part = 0
    # A walk along the back from one tub to the other.
    for x in (-3.0, 3.0):
        rail(m, [[x, cy + np.sqrt(where(z) ** 2 - 9.0), z] for z in (9.6, 6.0, 1.0, -4.0, -9.0)], 1.1, step=1.8)
    # Ropes for mooring hang from the front ring to the gondola, and stays go from its sides up to the belly.
    with m.only(0, 1), m.thin():
        for a in (-0.55, -0.25, 0.25, 0.55):
            r0 = where(17.2) + 0.1
            start, end = np.array([r0 * np.sin(a), cy - r0 * np.cos(a), 17.2]), np.array([np.sign(a) * 0.9, -4.6, 11.2])
            m.hose([start * (1 - t) + end * t - [0, 1.5 * np.sin(np.pi * t), 0] for t in np.linspace(0, 1, 12)], 0.06, "rope", 6)
        for x in (-1.8, 1.8):
            for z in np.arange(-7.5, 10.0, 2.4):
                m.hose([[x, -3.8, z], [x * 1.5, -3.55, z], [x * 2.1, -3.15, z], [x * 2.6, -2.7, z]], 0.07, "gun", 6)
    # A nose like a lance.
    m.tube([0, cy, 21.8], [0, cy, 22.1], 0.32, "gilt", 10)
    return m


MODELS = {name: (make, "units") for name, make in dict(bulwark=bulwark, pike=pike, zeppelin=zeppelin, mule=mule, thunderhead=thunderhead).items()}
zeppelin.ground = False
