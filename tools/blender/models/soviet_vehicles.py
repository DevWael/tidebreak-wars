"""More vehicles of the Soviet Union, in the style of soviet_units.py: low, round, heavy and riveted, dark warm steel with large fields in the colour of
the side, brass, and fire in the exhausts. Each one shows from above what it is for: a heap of gold, crossed rings, a tower of coils, a ship, a magnet, a fort."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gear as g
import details as d  # noqa: E402
import paints
import model_parts as parts
import soviet as so
from kit import Forge
from make_models import UP, lines, noise, smooth, unit
from soviet_units import TURN, bed_edge, body, boiler_fittings, cab_fittings, exhaust, rivets, rubber, star
from soviet_units import cast as cast_
from tanks import running_gear
from trucks import drum, prism
from ships import rail
from economy import lumps, nugget


# ---- Paint ----

def goldheap(s):
    """Lumps of gold with dark gaps between them, as large as one can still see from the height of play. It holds enough green to stay gold under every side."""
    inside, own = lumps(s, 0.36, 171)
    share = np.clip(0.75 * smooth(0.0, 0.40, inside) + 0.30 * own, 0, 1)[..., None]
    colour = np.array([0.46, 0.375, 0.05]) * (1 - share) + np.array([0.98, 0.79, 0.13]) * share
    return colour, 0.5, 0.15, 0.035, 0.07 * smooth(0.0, 0.5, inside)


def winding(s):
    """Coils of bronze wire. Redder, and they would take the colour of the side."""
    turn = np.abs((s.b / 0.13) % 1 - 0.5) * 2
    return np.array([0.68, 0.545, 0.20]) * (0.72 + 0.34 * turn)[..., None] * (0.92 + 0.16 * noise(s.P, 0.5, 172))[..., None], 0.40, 0.4, 0, 0.02 * turn


def craneyellow(s):
    """The yellow of building machines, worn."""
    colour, *rest = paints.enamel(s, (0.86, 0.70, 0.13))
    colour = np.array(colour)
    colour[..., 2] = np.minimum(colour[..., 2], 0.19)    # brighter there, and a country would paint it
    return colour, *rest


def redcore(s):
    """What jams the radio: a red-hot ball with bright veins. What glows is no paint."""
    vein = smooth(0.10, 0.0, np.abs(noise(s.P, 0.55, 173) - 0.5))[..., None]
    return np.array([0.95, 0.20, 0.07]) * (1 - vein) + np.array([1.0, 0.68, 0.30]) * vein, 0.4, 0.0, 0.60 + 0.25 * vein[..., 0], 0


for _paint in (goldheap, winding, craneyellow, redcore):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.BARE |= dict(craneyellow=0.3, winding=0.4)
paints.SOFT |= {"goldheap", "redcore"}


# ---- Shapes ----

def cast(m, z, rows, material, n=16, cap=None, crease=30, square=2.3):
    """A round body, with half as many sides on the coarsest level."""
    with m.only(0, 2):
        grid = cast_(m, z, rows, material, n, cap, crease, square)
    with m.only(3):
        cast_(m, z, rows, material, n, cap, crease, square, range(0, n, 2))
    return grid


def ball(m, x, y, z, radius, material, name="ball"):
    for first, last, sides, steps in ((0, 2, 16, 6), (3, 3, 12, 3)):
        with m.only(first, last), m.same(f"{name} {first}"):
            m.lathe([x, y, z], [(max(radius * np.cos(a), 1e-3), radius * np.sin(a)) for a in np.linspace(-np.pi / 2, np.pi / 2, steps + 1)], material, sides)


def torus(m, radius, thick, material, name, start=0.0, end=TURN, sides=24, last=3, twist=0.0):
    """A ring that lies flat around the middle of what m.place() has set. twist: turns each row a little. A piece of a ring that is made more than
    once needs it: without it both ways to cut a face are the same length, each copy is cut in another way, and the picture they share is torn."""
    def rows(count, around):
        return [[[(radius + thick * np.cos(p)) * np.cos(t), thick * np.sin(p), (radius + thick * np.cos(p)) * np.sin(t)] for p in np.arange(around) * TURN / around + twist * k] for k, t in enumerate(np.linspace(start, end, count + 1))]
    with m.only(0, 2), m.same(name):
        m.sheet(rows(sides, 10), material, True, 60, coarse=(range(0, sides + 1, 2 if sides > 3 else 1), range(0, 10, 2)))
    if last == 3:
        with m.only(3), m.same(name + " far"):
            count = max(1, sides // 3)
            m.sheet(rows(count, 4), material, True, 60, coarse=(range(count + 1), range(4)))


def collar(m, radius, inner, outer, t, wide, name):
    """A band of iron around a torus. From near it is a thick one with walls, so that nobody looks into it."""
    at = lambda q, r: [[(radius + r * np.cos(p)) * np.cos(q), r * np.sin(p), (radius + r * np.cos(p)) * np.sin(q)] for p in np.arange(8) * TURN / 8]
    with m.only(0), m.same(name):
        m.sheet([at(t - wide, inner), at(t - wide, outer), at(t + wide, outer), at(t + wide, inner)], "iron", True, 30)
    with m.only(1, 2):
        torus(m, radius, outer, "iron", name + " far", t - wide, t + wide, 1, last=2)


def insulator(m, x, y, z, radius, high, tip, name="insulator"):
    """A post of glazed discs with a light on top."""
    r = radius
    with m.only(0, 2), m.same(name):
        m.lathe([x, y, z], [(r * 0.8, 0), (r, high * 0.14), (r * 0.5, high * 0.42), (r * 0.86, high * 0.54), (r * 0.42, high * 0.80), (r * 0.62, high * 0.90), (r * 0.62, high + r * 0.3), (0.01, high + r * 0.9)], ["bone"] * 5 + [tip, tip], 12)
    with m.only(3), m.same(name + " 3"):
        m.lathe([x, y, z], [(radius * 0.9, 0), (0.02, high + radius)], tip, 8)


def gear(m, x, y, z, inner, outer, tooth, count, thick):
    with m.only(0, 1), m.whole():    # the ring lies as high as its teeth: without this, holes open beside them
        so.gear(m, x, y, z, inner, outer, tooth, count, thick, "gilt")
    with m.only(2):
        so.gear(m, x, y, z, inner, outer, tooth, count, thick, "gilt")
    with m.only(3):
        m.lathe([x, y, z], [(outer + tooth * 0.5, 0), (outer + tooth * 0.5, thick), (inner, thick)], "gilt", 14)


def housing(m, x0, x1, long, y0, y1, side="lowsteel", roof="team", name="housing"):
    """A house of armour over a track, its roof bent down at both ends. long: half its length. Around the place, for x > 0."""
    h = y1 - y0
    line = [(long, y0), (-long, y0), (-long, y0 + h * 0.42), (-long + h * 0.75, y1), (long - h * 0.75, y1), (long, y0 + h * 0.42)]
    n = len(line)
    out, inner = [[x1, y, z] for z, y in line], [[x0, y, z] for z, y in line]
    with m.same(name):
        m.solid([out, inner[::-1]] + [[inner[k], inner[(k + 1) % n], out[(k + 1) % n], out[k]] for k in range(n)], [side, side, "dark", side, roof, roof, roof, side], 0.05)
    a, b = [x0 + 0.08, y1, long - h * 0.80], [x1 - 0.08, y1, long - h * 0.80]
    c, e = [x1 - 0.08, y1, -long + h * 0.80], [x0 + 0.08, y1, -long + h * 0.80]
    rivets(m, [a, b, c, e], UP, 0.36, 0.045, 0.10)
    m.row([x1, y0 + h * 0.36, long - 0.2], [x1, y0 + h * 0.36, -long + 0.2], [1, 0, 0], 0.36, 0.045, "forged")
    m.row([x1, y1 - 0.12, long - h * 0.9], [x1, y1 - 0.12, -long + h * 0.9], [1, 0, 0], 0.36, 0.045, "forged")


def chassis(m, x, wide, wheels, radius, front, back, ends, guard, deck, z0, z1, rear="forged"):
    """A hull on tracks like that of the Bulwark: broad guards bent down in front, skirts with rivets, a deck and a nose like a plough in the colour of the side."""
    inner, outer = x - wide / 2, x + wide / 2
    for _ in m.both("chassis"):
        running_gear(m, x, wheels, radius, wide, front, back, ends)
        end = front[0] - 0.75
        m.box([x + 0.02, guard, (end + z0 + 0.25) / 2], [wide + 0.12, 0.15, end - z0 - 0.25], "forged", bottom=True, bevel=0.03)
        bend = [(end, guard + 0.076), (end + 0.42, guard + 0.02), (end + 0.80, guard - 0.13), (end + 1.02, guard - 0.34)]
        a, b = inner - 0.04, outer + 0.08
        m.sheet([[[a, y, z] for z, y in bend], [[b, y, z] for z, y in bend]], "team", crease=60, coarse=(range(2), (0, 2, 3)))
        m.sheet([[[b, y, z] for z, y in bend], [[b, y - 0.15, z - 0.05] for z, y in bend]], "lowsteel", crease=60, coarse=(range(2), (0, 2, 3)))
        m.row([b - 0.09, guard + 0.075, end - 0.1], [b - 0.09, guard + 0.075, z0 + 0.4], UP, 0.27, 0.028, "forged")
        long = (end - z0 - 0.5) / 4
        for n in range(4):
            c = end - 0.12 - long * (n + 0.5)
            with m.same("skirt"):
                m.box([outer + 0.07, guard - 0.36, c], [0.10, 0.64, long - 0.10], "lowsteel", bottom=True, bevel=0.03)
            rivets(m, [[outer + 0.12, guard - 0.66, c + long * 0.44], [outer + 0.12, guard - 0.66, c - long * 0.44], [outer + 0.12, guard - 0.06, c - long * 0.44], [outer + 0.12, guard - 0.06, c + long * 0.44]], [1, 0, 0], 0.26, 0.030, material="forged")
            m.gap([[inner, guard + 0.077, c + long / 2], [outer, guard + 0.077, c + long / 2]], UP, 0.04)
        d.lamp(m, x - 0.1, guard + 0.16, end + 0.28, 0.28, 0.20)
        parts.lamp(m, x, guard - 0.05, z0 + 0.20, 0.08, "tail", -1, "red")
    low = guard - 0.55
    m.box([0, low - 0.05, (z0 + z1) / 2 - 0.5], [inner * 2, 0.66, z1 - z0 - 1.6], "dark", bottom=True)
    prism(m, [(z1 - 1.0, low + 0.2, inner), (z0 + 0.15, low + 0.2, inner), (z0 + 0.22, deck, inner - 0.05), (z1 - 2.6, deck, inner - 0.05)], "lowsteel", 0.05)
    m.box([0, deck + 0.02, (z0 + z1) / 2 - 1.2], [inner * 1.9, 0.06, z1 - z0 - 3.4], rear, bevel=0.02)
    n0, s0, t0, u0 = np.array([0, guard - 0.36, z1]), np.array([inner, guard - 0.30, z1 - 0.75]), np.array([0, deck + 0.05, z1 - 2.25]), np.array([inner, deck + 0.05, z1 - 2.75])
    flip, drop = lambda p: p * [-1, 1, 1], np.array([0, -0.48, -0.60])
    m.solid([[n0, s0, u0, t0], [flip(s0), n0, t0, flip(u0)]], "team", 0.04)
    m.solid([[n0 + drop, s0 + drop, s0, n0], [flip(s0) + drop, n0 + drop, n0, flip(s0)]], "lowsteel", 0.03)
    for _ in m.both("nose"):
        rivets(m, [n0, s0, u0, t0], np.cross(s0 - n0, t0 - n0), 0.28, 0.032, 0.14)
        m.weld([n0 + [0.02, 0.03, 0], s0 + [-0.05, 0.03, 0]], 0.035, "lowsteel")


def tracked_gear(m, x, wide, front, guard, deck, z0, z1, wood="chassis log", left="net"):
    """What a crew hangs on a hull of chassis(): handles and signs on the skirts, tools on the guards, links on the nose, rings at both ends."""
    outer, end = x + wide / 2, front[0] - 0.75
    face, top, long = outer + 0.122, guard + 0.076, (end - z0 - 0.5) / 4
    middles = [end - 0.12 - long * (n + 0.5) for n in range(4)]
    for s in (1, -1):
        out = [s, 0, 0]
        for n, z in enumerate(middles):
            g.grab(m, [s * face, guard - 0.17, z - 0.16], [s * face, guard - 0.17, z + 0.16], 0.055, 0.015, out)
            for q in (-0.32, 0.32):
                g.hinge(m, [s * (face - 0.01), guard - 0.05, z + q * long], [0, 0, 1], [s, 0.4, 0], 0.18)
            m.tread([s * face, guard - 0.62, z], 0.55, 0.55)
        m.sign("number", [s * (face + 0.002), guard - 0.37, middles[0]], out, 0.46), m.sign("habit" if s > 0 else "joke", [s * (face + 0.002), guard - 0.37, middles[1]], out, 0.44)
        m.sign("tally" if s > 0 else "chalk", [s * (face + 0.002), guard - 0.36, middles[2]], out, 0.38), m.sign("patch", [s * (face + 0.002), guard - 0.35, middles[3]], out, 0.40, turned=0.05 * s)
        g.rung(m, [s * face, guard - 0.40, (middles[1] + middles[2]) / 2], out)
        m.tread([s * x, top, end - 0.3], 0.6, 0.6), m.tread([s * x, top, middles[2]], 0.6, 0.45), m.tread([s * x * 0.5, deck + 0.05, end - 1.2], 0.6, 0.45)
        g.eye(m, [s * (x - 0.10), top, end - 0.02], UP, (0, 0, 1), 0.09, 0.03)
        g.mudflap(m, s * x, guard - 0.80, guard - 0.08, z0 + 0.22, wide * 0.94)
    tool = lambda x_, a, b, kind: g.shovel(m, [x_, top, middles[a] + 0.55], [x_, top, middles[b] - 0.35], UP, kind)
    tool(x + 0.24, 0, 0, "shovel"), tool(x - 0.05, 0, 0, "bar"), tool(-x - 0.22, 1, 1, "axe")
    g.jerry(m, -x, top, middles[0] + 0.34, np.pi / 2, "iron"), g.jerry(m, -x, top, middles[0] + 0.10, np.pi / 2, "bone")
    g.beam(m, [x + 0.14, top + 0.17, middles[1] + 0.5], [x + 0.14, top + 0.17, middles[2] + 0.3], 0.13, 2, wood)
    if left == "net":
        g.net(m, -x - 0.05, top, middles[2], 1.0, 0.44, 0.24, np.pi / 2, wood + " net", 5)
    else:
        g.coil(m, -x, top, middles[2], 0.20, 3, 0.026, wood + " coil")


def nose(m, x, wide, guard, deck, z1, front, across=3, up=2, board=True, links=(3, 2), z0=None):
    """What a hull from chassis() shows from near, with the same numbers: blocks of armour or large plates on the plough in the colour of the side, a board
    against spray, hooks and spare links of the track below it, ribs on the guards, flaps of rubber, tools, and lids in the skirts. front: the front wheel's place."""
    inner, outer, end = x - wide / 2, x + wide / 2, front - 0.75
    n0, s0, t0, u0 = np.array([0, guard - 0.36, z1]), np.array([inner, guard - 0.30, z1 - 0.75]), np.array([0, deck + 0.05, z1 - 2.25]), np.array([inner, deck + 0.05, z1 - 2.75])
    drop = np.array([0, -0.48, -0.60])
    bend = [(end, guard + 0.076), (end + 0.42, guard + 0.02), (end + 0.80, guard - 0.13), (end + 1.02, guard - 0.34)]
    a, b = inner - 0.04, outer + 0.08
    for _ in m.both("nose from near"):
        slope = [n0, s0, u0, t0]
        m.weld([d.on(slope, 0, q, 0.005) for q in np.linspace(0, 0.75, 12)], 0.040, "lowsteel")
        blocks = [d.on(slope, *q) for q in ((0.045, 0.06), (0.93, 0.06), (0.93, 0.62), (0.045, 0.62))]
        with m.only(0, 1):
            m.face([d.on(blocks, *q, 0.010) for q in ((0.02, 0.02), (0.98, 0.02), (0.98, 0.98), (0.02, 0.98))], "dark")
            d.tiles(m, blocks, across, up, 0.050, 0.11, "team", 0, 0.01, bolts=False, slope=0.03)
        with m.baked(), m.thin():    # a handle and bolts on each, too small to be seen from far away
            for q in range(across):
                for r in range(up):
                    m.hose([d.on(blocks, (q + 0.5 + e / across * 1.6) / across, (r + 0.5) / up, h) for e, h in ((-0.3, 0.10), (-0.3, 0.135), (0.3, 0.135), (0.3, 0.10))], 0.021 + 0.0013 * across, "iron", 6)
                    m.bolts([d.on(blocks, (q + 0.5 + e * (0.5 - 0.085 * across)) / across, (r + 0.5 + f * 0.36) / up, 0.11) for e in (-1, 1) for f in (-1, 1)], unit(np.cross(s0 - n0, t0 - n0)), 0.024)
        if board:
            with m.only(0, 1):
                foot, high = ([d.on(slope, q, r, h) for q, r in ((0.02, p), (0.97, p), (0.97, p + e), (0.02, p + e))] for p, e, h in ((0.675, 0.025, -0.02), (0.655, 0.015, 0.13)))
                m.solid([high, [foot[0], foot[1], high[1], high[0]], [foot[1], foot[2], high[2], high[1]], [foot[2], foot[3], high[3], high[2]]], ["iron", "team", "team", "team"])
        under = [n0 + drop, s0 + drop, s0, n0]
        with m.only(0, 1):
            for p, q, count in ((0.05, 0.42, links[0]), (0.72, 0.96, links[1])):
                if count:
                    d.tiles(m, [d.on(under, *r) for r in ((p, 0.16), (q, 0.16), (q, 0.90), (p, 0.90))], count, 1, 0.05, 0.08, "track", 0, 0, bolts=False, slope=0.02)
            way = unit(np.cross(s0 - n0, -drop))
            eye = d.on(under, 0.57, 0.55)
            m.hose([eye + way * o + [0, h, 0] for o, h in ((0.0, 0.14), (0.22, 0.14), (0.29, 0.0), (0.20, -0.15), (0.06, -0.14))], 0.055, "gilt", 5)
        # The guards: pressed ribs, and a flap of rubber on the end.
        for q in (0.25, 0.5, 0.75):
            m.gap([[a + (b - a) * q, y + 0.004, z] for z, y in bend], [0, 0.9, 0.4], 0.028, "seam")
        with m.only(0, 1):
            (z, y) = bend[-1]
            m.solid([[[a + 0.05, y - 0.22, z - 0.05], [b - 0.05, y - 0.22, z - 0.05], [b, y, z + 0.005], [a, y, z + 0.005]]], "rubber")
        with m.thin():
            d.tools(m, x - 0.08, guard + 0.045, end - 1.15, 1.25)
        if z0 is not None:    # lids in the skirts
            long = (end - z0 - 0.5) / 4
            for n in range(4):
                c, h = end - 0.12 - long * (n + 0.5), outer + 0.12
                face = [[h, guard - 0.68, c + long / 2 - 0.05], [h, guard - 0.68, c - long / 2 + 0.05], [h, guard - 0.04, c - long / 2 + 0.05], [h, guard - 0.04, c + long / 2 - 0.05]]
                if n < 2:
                    with m.only(0, 1):
                        d.tiles(m, face, 2, 1, 0.08, 0.06, "forged", 0, 0.11, slope=0.025)
                else:
                    m.outline([[q[0] + 0.002, q[1], q[2]] for q in face], 0.15, 0, 0.028)
                with m.baked():
                    for q in (-0.28, 0.28):
                        m.box([h, guard - 0.075, c + q * long], [0.05, 0.08, 0.22], "iron")


# ---- The gold truck ----

def gold_crawler():
    """The gold truck: a drum with brass teeth eats the ground in front, a belt carries the gold up beside a round cab, and behind it lies an open iron tub with a great heap of gold, held down by three hoops."""
    m = Forge(1024, 154)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        running_gear(m, 1.50, [1.55, 0.35, -0.90, -2.15, -3.40], 0.43, 0.80, (2.14, 0.86), (-4.12, 0.84), 0.40)
        m.box([1.52, 1.42, -1.05], [0.96, 0.15, 6.90], "forged", bottom=True, bevel=0.03)
        m.row([1.90, 1.497, 2.3], [1.90, 1.497, -4.4], UP, 0.27, 0.030, "forged")
        for n, z in enumerate((1.45, -0.15, -1.75, -3.35)):
            with m.same("skirt"):
                m.box([1.96, 1.07, z], [0.10, 0.62, 1.50], "lowsteel", bottom=True, bevel=0.03)
            rivets(m, [[2.01, 0.78, z + 0.70], [2.01, 0.78, z - 0.70], [2.01, 1.34, z - 0.70], [2.01, 1.34, z + 0.70]], [1, 0, 0], 0.26, 0.032, material="forged")
        parts.lamp(m, 1.55, 1.30, -4.56, 0.09, "tail", -1, "red")
        # The arm of the drum.
        y, z = 1.00, 3.68
        line = [(z + 0.34, y - 0.24), (z - 0.30, y - 0.34), (2.10, 1.10), (2.10, 1.66), (z - 0.05, y + 0.44), (z + 0.34, y + 0.24)]
        a, b = [[1.94, q, p] for p, q in line], [[1.76, q, p] for p, q in line]
        m.solid([a, b[::-1]] + [[a[k], b[k], b[(k + 1) % 6], a[(k + 1) % 6]] for k in range(6)], "team", 0.03)
        with m.only(0, 2):
            m.tube([1.94, y, z], [2.03, y, z], 0.26, "gilt", 12)
        d.lamp(m, 1.18, 1.72, 2.92, 0.30, 0.22)
    m.box([0, 0.94, -0.95], [2.2, 0.86, 6.7], "dark", bottom=True)
    # The drum: dark, with teeth of brass in rows that wind around it.
    y, z = 1.00, 3.68
    m.tube([-1.74, y, z], [1.74, y, z], 0.64, "iron", 16)
    with m.baked():
        for x in (-1.2, -0.6, 0, 0.6, 1.2):
            m.tube([x - 0.04, y, z], [x + 0.04, y, z], 0.67, "gun", 24)
    for row in range(8):
        for n in range(5 if row % 2 else 6):
            m.place(-1.45 + 0.58 * n + (0.29 if row % 2 else 0), y, z, 0, row * TURN / 8 + 0.12 * (n - 2.5))
            with m.only(0, 2), m.same("tooth"):
                m.box([0, 0.76, 0.02], [0.30, 0.34, 0.30], "gilt", taper=(0.35, 0.25), shift=(0, 0.10))
    for row in range(8):
        m.place(0, y, z, 0, row * TURN / 8)
        with m.only(3), m.same("row of teeth"):
            m.box([0, 0.72, 0], [3.2, 0.30, 0.20], "gilt", taper=(1, 0.3), skip="xX")
    m.place()
    arc = lambda r: [(y + r * np.cos(t), z + r * np.sin(t)) for t in np.linspace(-1.15, -0.10, 6)]
    m.sheet([[[x, h, q] for h, q in line] for x, line in ((-1.76, arc(1.02)), (1.76, arc(1.02)))], "team", crease=30, coarse=(range(2), (0, 2, 5)))
    m.sheet([[[1.76, h, q] for h, q in arc(1.02)], [[1.76, h, q] for h, q in arc(0.94)], [[-1.76, h, q] for h, q in arc(0.94)]], "iron", crease=30, coarse=(range(3), (0, 2, 5)))
    # The deck and the cab: round, cast, in the colour of the side, with a lit slit in front.
    m.slab([(1.06, 2.72), (1.06, -4.5), (-1.06, -4.5), (-1.06, 2.72)], 1.30, 1.60, "lowsteel", bevel=0.04)
    cast(m, 1.52, [(1.56, 1.12, 1.18, 1.02), (2.10, 1.18, 1.26, 1.04)], "lowsteel", 16, square=3)
    cast(m, 1.52, [(2.10, 1.18, 1.26, 1.04), (2.42, 1.12, 1.16, 1.02), (2.60, 0.98, 0.98, 0.94), (2.68, 0.84, 0.82, 0.84)], "team", 16, cap="team", square=3)
    m.box([0, 2.22, 2.66], [1.56, 0.34, 0.26], "iron", bottom=True, bevel=0.04)
    for x in (-0.38, 0.38):
        with m.same("slit"):
            m.face([[x - 0.30, 2.13, 2.795], [x + 0.30, 2.13, 2.795], [x + 0.30, 2.31, 2.795], [x - 0.30, 2.31, 2.795]], "lantern")
    # The belt beside it, full of gold.
    m.place(1.55, 2.14, 1.52, 0, np.arctan2(1.18, 2.80))
    m.box([0, -0.05, 0], [0.60, 0.26, 3.10], "iron", bottom=True, bevel=0.03)
    m.box([0, 0.11, 0], [0.38, 0.08, 3.04], "goldheap")
    for x in (-0.26, 0.26):
        with m.only(0, 2), m.same("wall of the belt"):
            m.box([x, 0.12, 0], [0.09, 0.18, 3.12], "forged", bottom=True)
    m.place()
    exhaust(m, -1.52, 1.45, 3.32, 0.92, 0.27)
    with m.only(0, 2):
        drum(m, -1.52, 1.76, [(1.42, 0.20), (1.48, 0.27), (2.30, 0.27), (2.36, 0.20)], "lowsteel", 12, "lowsteel", "lowsteel")
    # The tub: walls that lean out, a brass rim, and the heap.
    c = -1.58
    cast(m, c, [(1.50, 1.48, 1.58, 1.58), (2.02, 1.72, 1.80, 1.80)], "lowsteel", 16, square=4)
    cast(m, c, [(2.02, 1.72, 1.80, 1.80), (2.62, 1.96, 2.02, 2.02)], "team", 16, square=4)
    cast(m, c, [(2.60, 2.00, 2.06, 2.06), (2.76, 2.00, 2.06, 2.06), (2.78, 1.74, 1.80, 1.80), (2.56, 1.70, 1.76, 1.76)], "team", 16, square=4)
    cast(m, c, [(2.755, 1.80, 1.86, 1.86), (2.84, 1.78, 1.84, 1.84), (2.84, 1.66, 1.72, 1.72), (2.6, 1.64, 1.70, 1.70)], "gilt", 16, square=4)
    cast(m, c, [(2.60, 1.68, 1.74, 1.74), (2.88, 1.34, 1.40, 1.44), (3.12, 0.86, 0.80, 0.95), (3.26, 0.30, 0.35, 0.30)], "goldheap", 16, cap="goldheap", square=3, crease=70)
    r = np.random.default_rng(4)
    for n in range(22):
        t, far = r.uniform(0, TURN), np.sqrt(r.uniform(0.02, 0.85))
        with m.only(0, 2 if n < 9 else 1):
            nugget(m, 1.45 * far * np.sin(t), 3.22 - 0.55 * far ** 1.6, c + 1.45 * far * np.cos(t), 0.20 + 0.09 * (n % 3), n, "goldheap")
    for q in (-1.0, 0.0, 1.0):
        with m.same("hoop"):
            m.place(0, 0, c + q)
            hoop = [(-1.88, 2.74), (-1.30, 3.20), (-0.60, 3.40), (0.60, 3.40), (1.30, 3.20), (1.88, 2.74)]
            top, low = [[[x, h, s] for x, h in hoop] for s in (0.075, -0.075)], [[[x * 0.96, h - 0.16, s] for x, h in hoop] for s in (0.075, -0.075)]
            m.sheet([low[0], top[0], top[1], low[1]], "iron", crease=25, coarse=(range(4), (0, 1, 2, 3, 4, 5)))
            m.place()
    for q in (-1.5, -0.5, 0.5, 1.5):
        for side in (-1, 1):
            with m.only(0, 2), m.same(f"rib {side}"):
                m.beam([side * 1.60, 1.60, c + q], [side * 1.99, 2.62, c + q], 0.13, "iron")
    # Behind: a low engine with louvres.
    m.box([0, 1.96, -4.12], [3.84, 0.86, 1.00], "team", bottom=True, bevel=0.10, taper=(0.94, 0.90))
    d.louvres(m, [[-0.62, 2.415, -3.80], [0.62, 2.415, -3.80], [0.62, 2.415, -4.38], [-0.62, 2.415, -4.38]], count=4, deep=0.05, frame=0.05, material="lowsteel")
    # What turns: a low round turret with two thick guns.
    m.lathe([0, 2.62, 1.42], [(0.70, 0), (0.70, 0.09)], "iron", 16, cap="iron")
    m.part = 1
    cast(m, 1.42, [(2.71, 0.60, 0.60, 0.60), (2.88, 0.62, 0.62, 0.62)], "lowsteel", 14, square=2)
    cast(m, 1.42, [(2.88, 0.62, 0.62, 0.62), (3.10, 0.54, 0.54, 0.54), (3.22, 0.38, 0.38, 0.38)], "forged", 14, cap="forged", square=2)
    m.box([0, 2.97, 1.98], [0.50, 0.30, 0.34], "iron", bottom=True, bevel=0.03)
    for x in (-0.12, 0.12):
        with m.same("barrel"):
            m.tube([x, 2.96, 2.05], [x, 2.96, 2.95], 0.075, "iron", 8)
        with m.only(0, 2), m.same("collar"):
            m.tube([x, 2.96, 2.66], [x, 2.96, 2.96], 0.105, "gilt", 8)
    with m.only(0, 2):
        m.lathe([0, 3.20, 1.36], [(0.24, 0), (0.24, 0.08), (0.16, 0.14)], "gilt", 12, cap="iron")
    m.part = 0
    crawler_gear(m, c)
    return m


def crawler_gear(m, c):
    """A mine on tracks: lamps, chains, picks, a bird in its cage, and links for the day when one breaks."""
    for s in (1, -1):
        side = unit([s, -0.40, 0])
        tub = lambda q, y=2.32: [s * (1.72 + 0.24 * (y - 2.02) / 0.60) * (1 - (abs(q) / 1.9) ** 4) ** 0.25, y, c + q]
        m.sign("number", tub(0.0), side, 0.74, on="team")
        m.sign("habit" if s < 0 else "joke", tub(-1.0), side, 0.56, on="team"), m.sign("tally" if s < 0 else "chalk", tub(1.0), side, 0.46, on="team")
        for q in (-1.0, 0.0, 1.0):
            g.eye(m, [s * 1.99, 2.70, c + q * 0.98], [s, 0, 0], (0, 0, 1), 0.07, 0.024)
        for n, z in enumerate((1.45, -0.15, -1.75, -3.35)):    # the skirts: handles, signs, and one of them from another machine
            g.grab(m, [s * 2.012, 1.20, z - 0.18], [s * 2.012, 1.20, z + 0.18], 0.06, 0.015, [s, 0, 0])
            for q in (-0.5, 0.5):
                g.hinge(m, [s * 2.0, 1.37, z + q], [0, 0, 1], [s, 0.4, 0], 0.20)
            m.tread([s * 2.01, 0.80, z], 0.6, 0.5)
        m.sign("bar", [s * 2.013, 1.00, 1.45], [s, 0, 0], 0.30), m.sign("patch", [s * 2.013, 1.03, -1.75 * s - 0.8 + 0.8 * s], [s, 0, 0], 0.42, turned=0.04)
        m.tread([s * 1.55, 1.50, 1.9], 0.6, 0.6), m.tread([s * 1.80, 1.50, -1.6], 0.9, 0.35)
        with m.only(0, 1), m.thin():    # a rail around the front of the deck
            m.hose([[s * 1.94, 1.50, 2.30], [s * 1.94, 1.94, 2.30], [s * 1.94, 1.94, 1.10], [s * 1.94, 1.50, 1.10]], 0.020, "gun", 5)
            m.tube([s * 1.94, 1.72, 2.30], [s * 1.94, 1.72, 1.10], 0.014, "gun", 5)
        g.rung(m, [s * 2.01, 0.96, 0.65], [s, 0, 0]), g.rung(m, [s * 1.98, 1.42, 0.65], [s, 0, 0])
    # On the deck in front: a box, cans, picks, and a cage with a small bird of brass.
    d.crate(m, -1.50, 1.50, 1.98, (0.52, 0.34, 0.42), "bone", "crawler box")
    with g.near(m):
        m.lathe([-1.50, 1.84, 1.98], [(0.13, 0), (0.13, 0.025), (0.12, 0.03)], "gilt", 10, cap="black")
        m.lathe([-1.50, 1.90, 1.98], [(0.02, 0), (0.05, 0.03), (0.035, 0.09), (0.02, 0.12)], "gilt", 6, cap="gilt")
    with m.only(0, 0), m.thin():
        for t in np.arange(8) * TURN / 8:
            m.hose([[-1.50 + 0.12 * np.cos(t), 1.86, 1.98 + 0.12 * np.sin(t)], [-1.50 + 0.12 * np.cos(t), 2.04, 1.98 + 0.12 * np.sin(t)], [-1.50 + 0.05 * np.cos(t), 2.13, 1.98 + 0.05 * np.sin(t)], [-1.50, 2.15, 1.98]], 0.006, "gilt", 3)
    # The cab: a visor over its slit, a rope, a flask, a joke.
    with m.only(0, 1):
        m.solid([[[-0.80, 2.46, 2.86], [0.80, 2.46, 2.86], [0.80, 2.52, 2.62], [-0.80, 2.52, 2.62]], [[-0.80, 2.43, 2.86], [0.80, 2.43, 2.86], [0.80, 2.46, 2.86], [-0.80, 2.46, 2.86]], [[-0.80, 2.49, 2.62], [0.80, 2.49, 2.62], [0.80, 2.43, 2.86], [-0.80, 2.43, 2.86]]], "forged")
    m.sign("weight", [0.0, 1.86, 2.765], [0, 0.0, 1], 0.36), m.sign("chalk", [-0.62, 1.84, 2.70], unit([-0.25, 0, 1]), 0.32)
    for x in (-0.58, 0.58):
        g.flask(m, [x, 1.66, 2.76], [x, 2.02, 2.76], 0.07, "red" if x > 0 else "forged")
    # The belt: rollers under it, and lumps that lie on it.
    for q in np.linspace(-1.3, 1.3, 6):
        m.place(1.55, 2.14, 1.52, 0, np.arctan2(1.18, 2.80))
        with m.only(0, 1), m.same("roller"):
            m.tube([-0.36, -0.16, q], [0.36, -0.16, q], 0.055, "gun", 8)
        with m.only(0, 1):
            nugget(m, 0.10 * np.sin(q * 9), 0.19, q + 0.1, 0.13, int(q * 10) + 20, "goldheap")
    m.place()
    # Behind: two doors to the engine, spare links, a ladder up to the heap, and what does not fit anywhere else.
    rear = [[1.80, 1.55, -4.62], [-1.80, 1.55, -4.62], [-1.74, 2.34, -4.585], [1.74, 2.34, -4.585]]
    way = unit([0, 0.05, -1])
    for a, edge in (((0.06, 0.30), "a0"), ((0.70, 0.94), "a1")):
        g.flap(m, rear, a, (0.12, 0.90), "team", 0.04, edge, 0.20)
    g.spare_links(m, d.on(rear, 0.33, 0.12), d.on(rear, 0.52, 0.12), way, 0.42, 4)
    g.ladder(m, d.on(rear, 0.61, -0.05), d.on(rear, 0.61, 1.0) + [0, 0.1, 0], way, 0.36, 5, 0.09)
    m.sign("number", d.on(rear, 0.18, 0.52, 0.042), way, 0.56, on="team"), m.sign("hands", d.on(rear, 0.82, 0.52, 0.042), way, 0.40, on="team"), m.sign("hot", d.on(rear, 0.425, 0.84), way, 0.24, on="team")
    for x in (1.42, 1.18, 0.94):
        g.jerry(m, x, 2.36, -4.22, np.pi / 2, "plain" if x != 1.18 else "bone")
    g.net(m, -1.24, 2.35, -4.16, 0.92, 0.50, 0.28, 0, "crawler net", 11)
    m.part = 1
    for t in (1.9, 3.1, 4.4):
        g.eye(m, [0.60 * np.sin(t), 2.98, 1.42 + 0.60 * np.cos(t)], unit([np.sin(t), 0.4, np.cos(t)]), (np.cos(t), 0, -np.sin(t)), 0.05, 0.016)
    m.part = 0


# ---- The jammer ----

def static():
    """The jammer: a small truck with a round boiler for a bonnet. Over its bed two thick crossed rings turn around a red-hot core."""
    m = Forge(1024, 9)
    m.told = True
    m.lighter = True
    c, core = -2.26, 3.50
    for _ in m.both("side"):
        for z in (2.40, -1.42, -2.80):
            d.wheel(m, 1.13, z, 0.62, 0.52, hub="lowsteel", lugs=16, bolts=8)
        path = [(2.40 + 0.80 * np.sin(t), 0.62 + 0.80 * np.cos(t)) for t in np.linspace(1.35, -1.35, 8)] + [(1.45, 0.72), (0.55, 0.72)]
        keep = (0, 2, 3, 4, 5, 7, 9)
        m.sheet([[[1.42, y, z] for z, y in path], [[0.70, y, z] for z, y in path]], "team", crease=50, coarse=(range(2), keep))
        m.sheet([[[1.42, y - 0.10, z] for z, y in path], [[1.42, y, z] for z, y in path]], "iron", crease=50, coarse=(range(2), keep))
        for q in (-0.95, -0.45, 0.10, 0.62, 1.08):    # joints and rivets of the mudguard
            w = np.array([0, np.cos(q), np.sin(q)])
            m.gap([np.array([e, 0.62, 2.40]) + w * 0.803 for e in (0.74, 1.40)], w, 0.028)
        for q in np.linspace(-1.2, 1.2, 15):
            w = np.array([0, np.cos(q), np.sin(q)])
            m.bolts([np.array([1.365, 0.62, 2.40]) + w * 0.80], w, 0.022)
        for z in (0.80, 1.10, 1.40):
            m.gap([[1.05, 0.723, z], [1.39, 0.723, z]], UP, 0.03)
        exhaust(m, 1.18, 1.10, 3.02, 0.24, 0.17, 12)
        d.lamp(m, 1.02, 1.42, 3.16, 0.26, 0.24)
        parts.lamp(m, 1.05, 1.10, -3.86, 0.08, "tail", -1, "red")
        for z in (-0.98, -3.56):
            insulator(m, 1.10, 1.47, z, 0.24, 0.62, "ember")
        with m.only(0, 2):
            m.box([1.10, 0.98, -0.15], [0.50, 0.50, 1.10], "lowsteel", bottom=True, bevel=0.04)
        m.outline([[1.352, 0.80, 0.33], [1.352, 0.80, -0.63], [1.352, 1.18, -0.63], [1.352, 1.18, 0.33]], 0.03, 0.18, 0.028, 0.02)
        with m.baked():
            m.box([1.36, 1.07, -0.15], [0.05, 0.06, 0.20], "iron")
            for q in (-0.48, 0.18):
                m.box([1.36, 0.79, q], [0.05, 0.10, 0.09], "iron")
    m.box([0, 0.92, -0.1], [0.96, 0.40, 7.2], "dark", bottom=True)
    # The bonnet is a boiler with a brass hoop and a round grille.
    drum(m, 0, 1.26, [(1.70, 0.76), (3.18, 0.76)], "team", 18)
    drum(m, 0, 1.26, [(3.16, 0.80), (3.18, 0.86), (3.38, 0.86), (3.42, 0.80), (3.42, 0.64), (3.34, 0.62)], "gilt", 18, front="black")
    with m.baked():
        for x in np.linspace(-0.5, 0.5, 5):
            h = np.sqrt(0.62 ** 2 - x * x)
            m.tube([x, 1.26 - h, 3.38], [x, 1.26 + h, 3.38], 0.05, "iron", 8)
        for t in np.linspace(0.3, np.pi - 0.3, 9):
            m.bolts([[0.76 * np.cos(t), 1.26 + 0.76 * np.sin(t), z] for z in (1.95, 3.05)], [np.cos(t), np.sin(t), 0], 0.032)
    boiler_fittings(m, 1.26, 0.76, 1.88, 3.16)
    m.bolts([[x, y, 3.642] for x in (-1.10, -0.86, 0.86, 1.10) for y in (0.67, 0.81)], [0, 0, 1], 0.030, "forged")
    m.box([0, 0.74, 3.52], [2.50, 0.32, 0.24], "caution", bottom=True, bevel=0.04)
    # The cab.
    cab = ([(1.06, 0.90, 0.48), (1.16, 1.40, 0.46), (1.14, 1.80, 0.46), (0.98, 2.56, 0.54)], [(1.06, 0.90, 1.84), (1.16, 1.40, 1.86), (1.14, 1.80, 1.84), (0.98, 2.56, 1.52)], 1.88, 2.46, 2.72)
    body(m, cab[:2], "team", bevel=0.06)
    m.slab([(1.06, 1.76), (1.06, 0.44), (-1.06, 0.44), (-1.06, 1.76)], 2.54, 2.72, "team", inset=0.03, bevel=0.05, bottom=True)
    rivets(m, [[-1.02, 2.72, 1.70], [1.02, 2.72, 1.70], [1.02, 2.72, 0.46], [-1.02, 2.72, 0.46]], UP, 0.26, 0.03)
    for x in (-0.50, 0.50):
        with m.same("pane"):
            m.face([[x - 0.42, 1.90, 1.815], [x + 0.42, 1.90, 1.815], [x + 0.40, 2.46, 1.578], [x - 0.40, 2.46, 1.578]], "glass")
    for _ in m.both("cab"):
        m.face([[1.135, 1.88, 1.66], [1.135, 1.88, 0.76], [1.015, 2.46, 0.80], [1.015, 2.46, 1.44]], "glass")
    cab_fittings(m, *cab, [[[x - 0.42, 1.90, 1.817], [x + 0.42, 1.90, 1.817], [x + 0.40, 2.46, 1.580], [x - 0.40, 2.46, 1.580]] for x in (-0.50, 0.50)],
                 [[1.135, 1.88, 1.66], [1.135, 1.88, 0.76], [1.015, 2.46, 0.80], [1.015, 2.46, 1.44]], lamps=(-0.76, 0.76))
    for side in (-1, 1):
        with m.only(0):    # a step that hangs from the running board
            m.box([side * 1.27, 0.36, 1.10], [0.30, 0.05, 0.50], "iron", bottom=True)
            for z in (0.88, 1.32):
                m.box([side * 1.27, 0.53, z], [0.06, 0.36, 0.05], "iron", bottom=True)
    d.hatch(m, 0.0, 2.71, 1.06, 0.30, scopes=0, material="forged")
    # The bed and a generator that lies across it.
    m.box([0, 1.38, -1.72], [2.72, 0.18, 4.20], "lowsteel", bottom=True, bevel=0.03)
    for x in (1.28, -1.28):
        m.row([x, 1.47, 0.3], [x, 1.47, -3.7], UP, 0.28, 0.028, "forged")
    bed_edge(m, 1.36, 1.38, -3.82, 0.2)
    for z in (-0.95, -3.55):
        m.gap([[-1.3, 1.472, z], [1.3, 1.472, z]], UP, 0.035)
    # Two thick cables run from the generator under the gear, and its ends have a lid with bolts.
    for x in (-0.36, 0.36):
        with m.only(0, 1), m.same("cable"):
            m.hose([[x, 1.62, -0.66], [x, 1.53, -0.98], [x * 1.25, 1.52, -1.25], [x * 1.2, 1.56, -1.60]], 0.070, "rubber", 6)
    for _ in m.both("lid of the generator"):
        with m.baked():
            m.tube([0.97, 1.92, -0.26], [1.005, 1.92, -0.26], 0.30, "lowsteel", 28)
            for q in np.arange(8) * TURN / 8:
                m.bolts([[0.98, 1.92 + 0.41 * np.sin(q), -0.26 + 0.41 * np.cos(q)]], [1, 0, 0], 0.032, "forged")
    m.tube([-0.98, 1.92, -0.26], [0.98, 1.92, -0.26], 0.52, "iron", 16, bevel=0.05)
    for x in (-0.62, 0.62):
        with m.only(0, 2), m.same("band"):
            m.tube([x - 0.10, 1.92, -0.26], [x + 0.10, 1.92, -0.26], 0.555, "gilt", 16)
    # The foot of the rings: a round step in the colour of the side in a brass gear.
    gear(m, 0, 1.46, c, 0.90, 1.12, 0.14, 14, 0.16)
    m.lathe([0, 1.47, c], [(1.00, 0), (1.00, 0.24), (0.74, 0.36), (0.62, 0.50)], ["lowsteel", "team", "lowsteel"], 18, cap="iron")
    with m.baked():
        for q in np.arange(10) * TURN / 10:
            w = np.array([np.sin(q), 0, np.cos(q)])
            m.bolts([np.array([0, 1.775, c]) + w * 0.865], [w[0] * 0.4, 0.9, w[2] * 0.4], 0.034, "bolt")
            q += TURN / 20
            w = np.array([np.sin(q), 0, np.cos(q)])
            m.hose([np.array([0, h, c]) + w * r for r, h in ((1.0, 1.53), (1.0, 1.71), (0.74, 1.832))], 0.020, "seam", 6)
    # What turns.
    m.part = 3
    with m.only(0, 2):
        m.lathe([0, 1.94, c], [(0.46, 0), (0.46, 0.12), (0.22, 0.18), (0.40, 0.32), (0.22, 0.46), (0.36, 0.60), (0.20, 0.74), (0.20, 1.20)], ["iron", "iron", "bone", "bone", "bone", "bone", "iron"], 14)
    with m.only(3):
        m.lathe([0, 1.94, c], [(0.40, 0), (0.22, 1.2)], "bone", 8)
    ball(m, 0, core, c, 0.56, "redcore")
    for name, radius, thick, tilt in (("large", 1.40, 0.19, 0.40), ("small", 0.94, 0.15, -0.66)):
        m.place(0, core, c, 0, tilt)
        torus(m, radius, thick, "team", name)
        for n in range(4):
            t = n * TURN / 4 + TURN / 8
            torus(m, radius, thick * 1.42, "winding", name + " coil", t - 0.30, t + 0.30, 4, twist=0.10)
            for q in (-0.32, 0.32):
                collar(m, radius, thick * 0.96, thick * 1.62, t + q, 0.05, name + " collar")
            for q in (TURN / 8 - 0.10, TURN / 8 + 0.10):    # a joint in the ring between two coils, with rivets
                with m.baked():
                    m.hose([[(radius + thick * np.cos(p)) * np.cos(t + q), thick * np.sin(p), (radius + thick * np.cos(p)) * np.sin(t + q)] for p in np.linspace(0, TURN, 17)], 0.016, "seam", 6)
                    beside = t + q * 1.4 - TURN / 8 * 0.4
                    for p in np.arange(8) * TURN / 8:
                        w = np.array([np.cos(p) * np.cos(beside), np.sin(p), np.cos(p) * np.sin(beside)])
                        m.bolts([np.array([radius * np.cos(beside), 0, radius * np.sin(beside)]) + w * thick], w, 0.024)
        for side in (-1, 1):
            with m.only(0, 2), m.same(name + " arm"):
                m.tube([side * 0.5, 0, 0], [side * radius, 0, 0], 0.09, "iron", 8, ends=False)
    m.place()
    m.part = 0
    static_gear(m, c)
    return m


def static_gear(m, c):
    """Everything on it that is not iron is there against the lightning: rubber gloves, glass, dry wood, a rod, and an umbrella."""
    for s in (1, -1):
        door = [[s * 1.075, 1.00, 1.78], [s * 1.075, 1.00, 0.54], [s * 1.150, 1.44, 0.54], [s * 1.150, 1.44, 1.78]]
        door = door if s > 0 else [door[1], door[0], door[3], door[2]]
        n = unit(np.cross(np.subtract(door[1], door[0]), np.subtract(door[3], door[0])))
        a = (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.gap([d.on(door, p, q, 0.012) for p, q in ((0.05, -0.1), (0.05, 0.98), (0.95, 0.98), (0.95, -0.1))], n, 0.026)
        m.sign("number", d.on(door, a(0.30), 0.50, 0.012), n, 0.36, on="team"), m.sign("joke" if s > 0 else "chalk", d.on(door, a(0.68), 0.50, 0.012), n, 0.34, on="team")
        g.grab(m, d.on(door, a(0.86), 0.80, 0.0), d.on(door, a(0.70), 0.80, 0.0), 0.06, 0.016, n)
        for q in (0.15, 0.85):
            g.hinge(m, d.on(door, a(0.07), q, 0.0), UP, n, 0.12)
        m.tread(d.on(door, 0.5, 0.1), 0.35, 0.6), m.tread([s * 1.1, 0.72, 1.0], 0.5, 0.7), m.tread([s * 1.1, 1.42, 2.4], 0.6, 0.35), m.tread([s * 1.2, 1.47, -2.0], 0.8, 0.4)
        # Along the bed: sockets, hooks with rope, a sign that says it bites, glass on hooks.
        for z in (-0.55, -1.55, -2.45, -3.30):
            with m.only(0, 1):
                m.box([s * 1.385, 1.36, z], [0.06, 0.14, 0.10], "iron")
        g.rope(m, [[s * 1.42, 1.40, -0.55], [s * 1.44, 1.24, -1.05], [s * 1.42, 1.40, -1.55], [s * 1.44, 1.22, -2.0], [s * 1.42, 1.40, -2.45]], 0.024)
        m.sign("power", [s * 1.352, 1.02, -0.15], [s, 0, 0], 0.30) if s > 0 else m.sign("hands", [-1.352, 1.02, -0.15], [-1, 0, 0], 0.30)
        g.mudflap(m, s * 1.13, 0.34, 1.12, -3.52, 0.50)
        g.eye(m, [s * 0.80, 1.38, -3.83], [0, 0, -1], (1, 0, 0), 0.08, 0.028), g.eye(m, [s * 0.86, 0.72, 3.645], [0, 0, 1], (1, 0, 0), 0.08, 0.028)
        with m.only(0, 1), m.thin():    # rails before the rings, with gloves of rubber on them
            m.hose([[s * 0.70, 1.47, -1.02], [s * 0.70, 2.05, -1.02], [s * 1.24, 2.05, -1.02], [s * 1.24, 1.47, -1.02]], 0.018, "iron", 5)
        with g.near(m):
            m.box([s * 0.90, 1.95, -1.05], [0.11, 0.24, 0.05], "rubber", bevel=0.01), m.box([s * 1.06, 1.94, -1.05], [0.11, 0.26, 0.05], "rubber", bevel=0.01)
    # On the roof: a mat, a rod against lightning with a ball of brass, a coil of wire; on the boiler a badge and a pot of tea.
    d.roll(m, [-0.80, 2.82, 0.66], [0.10, 2.82, 0.66], 0.10, "mat")
    with m.only(0, 1), m.thin():
        m.tube([0.86, 2.70, 0.60], [0.86, 4.10, 0.60], 0.020, "gilt", 5)
    with g.near(m):
        m.lathe([0.86, 4.08, 0.60], [(0.02, 0), (0.07, 0.05), (0.07, 0.10), (0.02, 0.15), (0.001, 0.34)], "gilt", 8)
    g.coil(m, -0.62, 2.72, 1.24, 0.17, 4, 0.018, "static coil")
    with g.near(m), m.same("umbrella"):    # rolled up behind the cab: nobody is allowed to open it under the rings
        m.lathe([-0.86, 1.52, 0.30], [(0.012, 0), (0.05, 0.10), (0.065, 0.55), (0.02, 0.80), (0.012, 0.95)], "canvas", 7)
    with m.only(0, 0):
        m.hose([[-0.86, 2.46, 0.30], [-0.86, 2.54, 0.30], [-0.80, 2.58, 0.30], [-0.74, 2.54, 0.30]], 0.013, "wood", 4)
    m.sign("number", [0.0, 0.74, 3.645], [0, 0, 1], 0.26)
    g.jerry(m, 1.08, 1.47, -0.72, np.pi / 2, "bone"), g.jerry(m, -1.08, 1.47, -0.72, np.pi / 2, "iron")
    d.crate(m, 0.0, 1.47, -3.52, (0.80, 0.26, 0.34), "bone", "static box")
    g.shovel(m, [-0.60, 1.21, -3.84], [0.60, 1.21, -3.84], [0, 0, -1])
    m.sign("bar", [0.0, 1.38, -3.845], [0, 0, -1], 0.13)


# ---- On tracks ----

def coil_crawler():
    """The lightning tank: on a round turret stands a tower of three thick coils with a ball of light on top, and an arm with a second ball reaches to the front."""
    m = Forge(1024, 104)
    m.told = True
    m.lighter = True
    chassis(m, 1.64, 0.84, [2.95, 1.80, 0.62, -0.58, -1.78, -2.95], 0.44, (3.92, 0.84), (-4.06, 0.80), 0.42, 1.40, 1.76, -4.55, 4.66)
    nose(m, 1.64, 0.84, 1.40, 1.76, 4.66, 3.92, z0=-4.55)
    c = -0.4
    # Behind: an engine with louvres between four insulators.
    m.box([0, 1.90, -3.42], [2.44, 0.28, 1.96], "team", bevel=0.05)
    d.louvres(m, [[-0.50, 2.045, -3.05], [0.50, 2.045, -3.05], [0.50, 2.045, -3.95], [-0.50, 2.045, -3.95]], count=5, deep=0.06, frame=0.06, material="lowsteel")
    top = [[-1.22, 2.04, -2.44], [1.22, 2.04, -2.44], [1.22, 2.04, -4.40], [-1.22, 2.04, -4.40]]
    rivets(m, top, UP, 0.26, 0.030, 0.10)
    for z in (-2.86, -4.12):
        m.gap([[-1.18, 2.043, z], [1.18, 2.043, z]], UP, 0.034)
    for _ in m.both("poles"):
        # Lids beside the louvres, and slits in the side of the engine.
        with m.only(0, 1):
            d.plate(m, [[0.68, 2.04, -2.96], [1.12, 2.04, -2.96], [1.12, 2.04, -4.02], [0.68, 2.04, -4.02]], thick=0.045, material="team", bevel=0, slope=0.025)
        with m.baked(), m.thin():
            for z in np.arange(-3.0, -4.05, -0.16):
                m.box([0.90, 2.088, z], [0.30, 0.02, 0.05], "black")
            for z in (-2.80, -3.20, -3.60, -4.00):
                m.box([1.222, 1.90, z], [0.03, 0.10, 0.26], "black")
        for z in (-2.75, -3.95):
            insulator(m, 1.66, 1.47, z, 0.30, 0.82, "blue_glow")
        with m.only(0, 1):
            m.hose([[1.66, 2.36, -2.75], [1.52, 2.75, -2.1], [1.10, 2.70, -1.3]], 0.05, "iron", 6)
    m.part = 1
    cast(m, c, [(1.80, 1.62, 1.62, 1.62), (1.94, 1.78, 1.78, 1.78)], "iron", 18, square=2)
    cast(m, c, [(1.94, 1.86, 1.86, 1.86), (2.20, 1.90, 1.90, 1.90)], "team", 18, square=2)
    lid = cast(m, c, [(2.20, 1.90, 1.90, 1.90), (2.46, 1.74, 1.74, 1.74), (2.62, 1.36, 1.36, 1.36)], "team", 18, cap="team", square=2)
    rivets(m, lid[0], UP, 0.30, 0.036, 0.10)
    # Shields on its rim, joints and rivets on its slope, and a brass lead from the foot of each stay.
    for q in np.arange(8) * TURN / 8:
        if abs(np.sin(q)) > 0.1 or np.cos(q) < 0:    # not under the arm
            m.place(0, 0, c, q)
            with m.only(0, 1), m.same("shield"):
                m.box([0, 2.07, 1.89], [1.02, 0.25, 0.09], "team", bottom=True, taper=(0.94, 1))
            m.bolts([[e, 2.07 + h, 1.937] for e in (-0.42, 0.42) for h in (-0.07, 0.07)], [0, 0, 1], 0.026)
    for q in np.arange(16) * TURN / 16 + TURN / 32:
        w = np.array([np.sin(q), 0, np.cos(q)])
        m.place()
        m.gap([w * r + [0, h + 0.004, c] for r, h in ((1.88, 2.215), (1.74, 2.46), (1.36, 2.62), (1.16, 2.62))], UP + w * 0.5, 0.034)
        for e in (-0.07, 0.07):
            v = np.array([np.sin(q + e), 0, np.cos(q + e)])
            m.bolts([v * 1.80 + [0, 2.35, c], v * 1.54 + [0, 2.545, c]], UP + v * 0.6, 0.028)
    with m.only(0, 2):
        m.lathe([0, 2.55, c], [(0.86, 0), (0.60, 0.2), (0.46, 1.7)], "iron", 14)
    for n, (y, radius, thick) in enumerate(((2.92, 1.10, 0.25), (3.44, 0.88, 0.23), (3.90, 0.66, 0.20))):
        m.place(0, y, c)
        torus(m, radius, thick, "winding", f"coil {n}")
        if n:
            with m.only(0, 2):
                m.lathe([0, -0.30, 0], [(radius + 0.10, 0), (radius + 0.10, 0.08)], "iron", 18, cap="iron")
    m.place()
    m.lathe([0, 3.98, c], [(0.56, 0), (0.50, 0.24), (0.36, 0.34)], "iron", 14)
    ball(m, 0, 4.62, c, 0.52, "blue_glow")
    for t in np.arange(4) * TURN / 4 + TURN / 8:
        m.place(0, 0, c, t)
        with m.only(0, 2), m.same("stay"):
            m.beam([0, 2.40, 1.62], [0, 3.02, 1.30], 0.20, "iron")
    m.place()
    m.part = 2
    m.tube([0, 2.36, 1.0], [0, 2.64, 3.3], 0.30, "iron", 12, thin=0.22)
    for n in range(3):
        z = 1.62 + n * 0.58
        m.place(0, 2.36 + (z - 1.0) * 0.122, z, 0, np.pi / 2)
        torus(m, 0.46 - n * 0.05, 0.15, "winding", f"arm coil {n}", sides=16)
    m.place()
    # A brass collar with bolts holds the ball, and four claws reach around it.
    with m.only(0, 1):
        drum(m, 0, 2.625, [(3.17, 0.22), (3.19, 0.33), (3.31, 0.33), (3.33, 0.22)], "gilt", 12)
        for q in np.arange(4) * TURN / 4 + TURN / 8:
            v = np.array([np.cos(q), np.sin(q), 0])
            with m.same("claw"):
                m.hose([np.array([0, 2.66, 3.66]) + v * r + [0, 0, h] for r, h in ((0.28, -0.40), (0.44, -0.24), (0.50, 0.02), (0.44, 0.24))], 0.040, "iron", 4)
    ball(m, 0, 2.68, 3.66, 0.46, "blue_glow", "ball in front")
    m.part = 0
    tracked_gear(m, 1.64, 0.84, (3.92, 0.84), 1.40, 1.76, -4.55, 4.66, "crawler oak", "coil")
    m.part = 1
    lip = lambda q, r, h: np.array([r * np.sign(np.sin(q)) * abs(np.sin(q)), h, c + r * np.sign(np.cos(q)) * abs(np.cos(q))])
    for q, name, high in ((1.18, "number", 0.24), (-1.18, "number", 0.24), (1.96, "tally", 0.22), (-1.96, "chalk", 0.22), (np.pi, "power", 0.22)):
        q = round(q / (TURN / 8)) * TURN / 8    # in the middle of a shield
        w = np.array([np.sin(q), 0, np.cos(q)])
        m.sign(name, w * 1.942 + [0, 2.07, c], w, high, on="team")
    for q in np.arange(4) * TURN / 4 + TURN / 8:
        w = np.array([np.sin(q), 0, np.cos(q)])
        g.eye(m, w * 1.52 + [0, 2.56, c], UP + w * 0.5, (np.cos(q), 0, -np.sin(q)), 0.09, 0.03), m.tread(w * 1.6 + [0, 2.5, c], 0.45, 0.4)
    d.hatch(m, 0.80, 2.60, c - 0.90, 0.26, scopes=0, material="forged")
    # Two pairs of rubber gloves on the stays: nobody climbs this turret without them.
    for x_ in (-0.88, 0.88):
        with g.near(m):
            m.box([x_ * 1.36, 2.74, c + 1.22], [0.10, 0.24, 0.06], "rubber", bevel=0.012)
    m.part = 0
    m.sign("power", [1.223, 1.88, -2.60], [1, 0, 0], 0.20, on="team"), m.sign("power", [-1.223, 1.88, -2.60], [-1, 0, 0], 0.20, on="team"), m.sign("habit", [0.0, 2.045, -2.65], UP, 0.34, (0, 0, 1), on="team")
    g.spare_links(m, [-0.90, 1.66, -4.405], [0.0, 1.66, -4.405], [0, 0, -1], 0.30, 5), m.sign("number", [0.55, 1.90, -4.402], [0, 0, -1], 0.24, on="team")
    return m


def magnet_crane():
    """The magnet crane: a yellow boom of girders over a round house, and at its end a great round magnet on chains, as wide as the tracks are apart."""
    m = Forge(1024, 106)
    m.told = True
    m.lighter = True
    chassis(m, 1.66, 0.84, [2.85, 1.72, 0.58, -0.58, -1.72, -2.85], 0.44, (3.80, 0.84), (-3.98, 0.80), 0.42, 1.36, 1.58, -4.46, 4.55)
    nose(m, 1.66, 0.84, 1.36, 1.58, 4.55, 3.80, across=2, up=2, board=False, z0=-4.46)
    m.part = 1
    c = -1.0
    m.lathe([0, 1.62, c], [(1.62, 0), (1.62, 0.20)], "iron", 20, cap="iron")
    # The house: round behind, with a heavy counterweight.
    hz = -2.35
    cast(m, hz, [(1.86, 1.62, 1.75, 1.90), (2.62, 1.66, 1.78, 1.95)], "lowsteel", 16, square=3.4)
    roof = cast(m, hz, [(2.62, 1.66, 1.78, 1.95), (2.86, 1.52, 1.62, 1.80), (2.94, 1.36, 1.46, 1.64)], "team", 16, cap="team", square=3.4)
    rivets(m, roof[-1], UP, 0.30, 0.034, 0.10)
    d.louvres(m, [[-0.30, 2.955, -2.55], [1.00, 2.955, -2.55], [1.00, 2.955, -3.35], [-0.30, 2.955, -3.35]], count=5, deep=0.06, frame=0.06, material="lowsteel")
    m.box([0, 2.30, -4.18], [2.90, 0.96, 0.60], "caution", bottom=True, bevel=0.10)
    m.bolts([[p, y, -4.482] for p in (-1.25, -0.42, 0.42, 1.25) for y in (1.98, 2.62)], [0, 0, -1], 0.055, "forged")
    # The house: joints and lids on its roof, eyes to lift it, doors with slits in its walls.
    for z in (-1.35, -2.35, -3.52):
        m.gap([[-1.34, 2.944, z], [1.34, 2.944, z]], UP, 0.034)
    m.outline([[-1.18, 2.943, -2.50], [-0.52, 2.943, -2.50], [-0.52, 2.943, -3.36], [-1.18, 2.943, -3.36]], 0.04, 0.2, 0.034, 0.026)
    with m.baked():
        m.box([-0.85, 2.955, -3.22], [0.24, 0.05, 0.06], "iron")
    for _ in m.both("house"):
        wall = lambda z, h: [1.62 + (h - 1.86) * 0.053 - 0.074 * abs(z - hz), h, z]
        for za, zb in ((hz + 1.02, hz + 0.08), (hz - 0.08, hz - 1.02)):
            quad = [wall(za, 1.95), wall(zb, 1.95), wall(zb, 2.55), wall(za, 2.55)]
            with m.only(0, 1):
                d.plate(m, quad, thick=0.055, material="lowsteel", bevel=0, slope=0.03)
            m.outline([d.on(quad, p, r, 0.057) for p, r in ((0, 0), (1, 0), (1, 1), (0, 1))], 0.08, 0.2, 0.026, 0.024)
            with m.baked():
                for r in np.linspace(0.30, 0.78, 6):
                    m.solid([[d.on(quad, p, r + e, 0.062) for p, e in ((0.18, -0.025), (0.82, -0.025), (0.82, 0.025), (0.18, 0.025))]], "black")
    for side in (-1, 1):
        exhaust(m, side * 1.18, 2.80, 3.86, -3.55, 0.22, 12)
    # The cab on the left.
    x = -1.16
    m.solid([[[x - 0.60, 1.86, 1.02], [x + 0.60, 1.86, 1.02], [x + 0.60, 2.66, 1.10], [x - 0.60, 2.66, 1.10]], [[x - 0.60, 2.66, 1.10], [x + 0.60, 2.66, 1.10], [x + 0.52, 3.50, 0.72], [x - 0.52, 3.50, 0.72]],
             [[x + 0.60, 1.86, -0.70], [x - 0.60, 1.86, -0.70], [x - 0.52, 3.50, -0.62], [x + 0.52, 3.50, -0.62]],
             [[x + 0.60, 1.86, 1.02], [x + 0.60, 1.86, -0.70], [x + 0.52, 3.50, -0.62], [x + 0.52, 3.50, 0.72], [x + 0.60, 2.66, 1.10]],
             [[x - 0.60, 1.86, -0.70], [x - 0.60, 1.86, 1.02], [x - 0.60, 2.66, 1.10], [x - 0.52, 3.50, 0.72], [x - 0.52, 3.50, -0.62]],
             [[x - 0.52, 3.50, 0.72], [x + 0.52, 3.50, 0.72], [x + 0.52, 3.50, -0.62], [x - 0.52, 3.50, -0.62]]], "team", 0.05)
    m.box([x, 3.56, 0.08], [1.22, 0.12, 1.62], "team", bottom=True, bevel=0.03)
    m.face([[x - 0.50, 2.72, 1.095], [x + 0.50, 2.72, 1.095], [x + 0.45, 3.42, 0.775], [x - 0.45, 3.42, 0.775]], "glass")
    m.face([[x - 0.61, 2.62, 0.90], [x - 0.545, 3.36, 0.62], [x - 0.545, 3.36, -0.40], [x - 0.61, 2.62, -0.40]], "glass")
    # What the driver touches: a door with a handle and hinges, seals around the glass, a wiper, a rail, steps, two lamps, and lids in front.
    left = [[x - 0.60, 1.86, -0.70], [x - 0.60, 1.86, 1.02], [x - 0.60, 2.66, 1.10], [x - 0.565, 2.66, -0.66]]
    ahead = [[x - 0.60, 1.86, 1.02], [x + 0.60, 1.86, 1.02], [x + 0.60, 2.66, 1.10], [x - 0.60, 2.66, 1.10]]
    pane = [[x - 0.50, 2.72, 1.097], [x + 0.50, 2.72, 1.097], [x + 0.45, 3.42, 0.777], [x - 0.45, 3.42, 0.777]]
    rubber(m, pane, 0.045)
    rubber(m, [[x - 0.61, 2.62, -0.40], [x - 0.61, 2.62, 0.90], [x - 0.545, 3.36, 0.62], [x - 0.545, 3.36, -0.40]], 0.045)
    m.gap([[x - 0.603, 1.94, 0.93], [x - 0.603, 1.94, -0.52], [x - 0.603, 2.52, -0.52]], [-1, 0, 0], 0.032)
    m.gap([[x - 0.603, 1.94, 0.93], [x - 0.603, 2.54, 0.98]], [-1, 0, 0], 0.032)
    with m.baked():
        m.tube(d.on(pane, 0.5, 0.02, 0.022), d.on(pane, 0.74, 0.66, 0.022), 0.0175, "steel", 6)
        d.plate(m, [[x - 0.60, 2.02, -0.40], [x - 0.60, 2.02, 0.80], [x - 0.60, 2.44, 0.84], [x - 0.60, 2.44, -0.40]], thick=0.022, material="team", slope=0.03)
        for y in (2.08, 2.40):
            m.box([x - 0.60, y, 0.94], [0.05, 0.10, 0.12], "iron")
    for p in (0.08, 0.92):
        m.row(d.on(ahead, p, 0.10), d.on(ahead, p, 0.92), [0, 0, 1], 0.16, 0.022)
    for y in (2.00, 2.75):
        m.gap([[x + 0.57, y, -0.70 + (y - 1.86) * 0.05], [x - 0.57, y, -0.70 + (y - 1.86) * 0.05]], [0, 0, -1], 0.03)
    m.row([x - 0.52, 3.62, 0.80], [x - 0.52, 3.62, -0.64], UP, 0.18, 0.024)
    m.row([x + 0.52, 3.62, 0.80], [x + 0.52, 3.62, -0.64], UP, 0.18, 0.024)
    m.outline([[x - 0.32, 3.622, 0.36], [x + 0.32, 3.622, 0.36], [x + 0.32, 3.622, -0.28], [x - 0.32, 3.622, -0.28]], 0.0, 0.2, 0.034, 0.024)
    with m.only(0, 1):
        d.plate(m, ahead, (0.16, 0.84), (0.14, 0.80), 0.05, "team", 0, slope=0.03)
        m.box([x - 0.63, 2.50, -0.36], [0.05, 0.05, 0.20], "gun", bottom=True)
        m.hose([[x - 0.60, 2.10, -0.62], [x - 0.72, 2.14, -0.62], [x - 0.68, 3.10, -0.60], [x - 0.55, 3.14, -0.60]], 0.024, "gun", 4)
        for z in (-0.02, 0.42):
            m.box([x - 0.70, 1.80, z], [0.22, 0.05, 0.36], "iron", bottom=True)
    with m.baked():
        for r in np.linspace(0.30, 0.64, 5):
            m.solid([[d.on(ahead, p, r + e, 0.056) for p, e in ((0.28, -0.022), (0.72, -0.022), (0.72, 0.022), (0.28, 0.022))]], "black")
    with m.only(0, 1), m.thin():
        for e in (-0.34, 0.34):
            with m.same("lamp of the cab"):
                m.tube([x + e, 3.72, 0.66], [x + e, 3.72, 0.84], 0.115, "gun", 8)
                m.disc([x + e, 3.72, 0.844], [0, 0, 1], 0.09, "lantern", 8)
    # The boom.
    foot, head = np.array([0.55, 2.35, -0.55]), np.array([0.55, 6.30, 4.90])
    along = unit(head - foot)
    over = np.cross([1.0, 0, 0], along)
    over = over if over[1] > 0 else -over
    at = lambda t, a, b: foot + (head - foot) * t + np.array([a * 0.50, 0, 0]) * (1 - 0.45 * t) + over * b * 0.40 * (1 - 0.45 * t)
    for a in (-1, 1):
        for b in (-1, 1):
            with m.only(0, 3 if a * b > 0 else 2):
                m.beam(at(0, a, b), at(1, a, b), 0.17, "craneyellow")
    bays = 5
    for n in range(bays):
        t, u = n / bays, (n + 1) / bays
        with m.only(0, 2):
            for a in (-1, 1):
                m.beam(at(t, a, -1), at(u, a, 1), 0.10, "craneyellow")
            m.beam(at(t, -1, 1), at(u, 1, 1), 0.10, "craneyellow")
            m.beam(at(u, -1, 1), at(u, 1, 1), 0.12, "iron")
    for side in (-1, 1):
        with m.same("cheek"):
            m.box([0.55 + side * 0.62, 2.42, -0.45], [0.16, 1.0, 1.1], "iron", bottom=True, bevel=0.03, taper=(1, 0.6))
    # Two rams lift it.
    for side in (-0.34, 0.34):
        end = at(0.46, 0, -1) + [side, 0, 0]
        start = np.array([0.55 + side, 2.0, 1.05])
        with m.only(0, 2), m.same("ram"):
            m.tube(start, start + (end - start) * 0.60, 0.15, "iron", 10)
            m.tube(start + (end - start) * 0.55, end, 0.085, "gilt", 8, ends=False)
    # The wheel at its head, and the rope back to the house.
    m.tube(head - [0.20, 0, 0], head + [0.20, 0, 0], 0.52, "iron", 16)
    with m.only(0, 2):
        for side in (-1, 1):
            m.tube(head + [side * 0.18, 0, 0], head + [side * 0.27, 0, 0], 0.36, "gilt", 12)
        m.tube([0.55, 2.90, -1.7], head + [0, 0.50, -0.1], 0.05, "iron", 5, ends=False)
        m.tube([0.15, 3.0, -1.7], [0.95, 3.0, -1.7], 0.32, "rope", 12)
    # The magnet: bronze coils in a shell with a brass edge, its back in the colour of the side.
    x, y, z = 0.55, 2.84, 5.05
    m.lathe([x, y, z], [(1.20, 0), (1.52, 0.10), (1.56, 0.42)], "winding", 24)
    m.lathe([x, y, z], [(1.58, 0.40), (1.60, 0.56), (1.38, 0.66), (1.30, 0.66)], "gilt", 24)
    m.lathe([x, y, z], [(1.32, 0.64), (1.10, 0.80), (0.62, 0.92)], "team", 24, cap="team")
    m.lathe([x, y + 0.88, z], [(0.46, 0), (0.46, 0.24), (0.30, 0.34)], "iron", 14, cap="iron")
    m.disc([x, y + 0.01, z], [0, -1, 0], 1.22, "iron", 20)
    with m.baked():
        for t in np.arange(16) * TURN / 16:
            m.bolts([[x + 1.20 * np.sin(t), y + 0.745, z + 1.20 * np.cos(t)]], UP, 0.05)
            if int(round(t / TURN * 16)) % 2:
                q = t + TURN / 32
                m.gap([[x + r * np.sin(q), y + h + 0.004, z + r * np.cos(q)] for r, h in ((1.31, 0.647), (1.10, 0.80), (0.62, 0.92))], UP + np.array([np.sin(q), 0, np.cos(q)]) * 0.5, 0.036)
    for t in np.arange(24) * TURN / 24:
        m.bolts([[x + 1.59 * np.sin(t), y + 0.49, z + 1.59 * np.cos(t)]], [np.sin(t), 0, np.cos(t)], 0.035, "forged")
    # It hangs on three chains from a block with a hook, and the block on ropes from the wheel at the head.
    block = np.array([x, 4.62, z])
    with m.only(0, 2):
        for side in (-1, 1):
            m.tube(head + [side * 0.10, -0.30, 0.42], block + [side * 0.10, 0.40, 0.02], 0.030, "iron", 5, ends=False)
        m.box(block + [0, 0.12, 0], [0.42, 0.62, 0.50], "craneyellow", bottom=True, bevel=0.06, taper=(0.8, 0.7))
        m.tube(block + [-0.26, 0.16, 0], block + [0.26, 0.16, 0], 0.17, "iron", 12)
        m.sign("bar", block + [0, 0.06, 0.262], [0, 0.1, 1], 0.14)
        m.hose([block + p for p in ([0, -0.18, 0], [0, -0.32, 0.02], [0, -0.44, 0.13], [0, -0.58, 0.08], [0, -0.60, -0.06], [0, -0.50, -0.14])], 0.065, "gilt", 7)
        m.lathe([x, y + 1.20, z], [(0.08, 0), (0.16, 0.02), (0.16, 0.08), (0.08, 0.10)], "iron", 12, cap="iron")
    for t in np.arange(3) * TURN / 3 + np.pi / 3:
        foot_ = np.array([x + 1.06 * np.sin(t), y + 0.86, z + 1.06 * np.cos(t)])
        g.chain(m, foot_, block + [0.05 * np.sin(t), -0.56, 0.05 * np.cos(t)], 0.30, 0.044, "iron")
        g.eye(m, foot_ - [0, 0.06, 0], UP, unit([np.cos(t), 0, -np.sin(t)]), 0.12, 0.045, "iron")
    # The cable that feeds it hangs in a wide bow from the boom, and ends in a plug as large as a head.
    with m.only(0, 2):
        m.hose(g.curve([at(0.30, 0.9, 0), at(0.50, 1.5, -1.4), [x + 1.30, 3.45, 3.75], [x + 0.95, 3.42, 4.70], [x + 0.42, y + 1.10, z - 0.1]], 19), 0.062, "black", 7)
        m.lathe([x + 0.42, y + 0.86, z - 0.1], [(0.17, 0), (0.17, 0.16), (0.10, 0.28)], "gilt", 10, cap="iron")
    with m.only(3):
        m.tube(head - [0, 0.4, 0], [x, y + 1.1, z], 0.12, "iron", 6, ends=False), m.box(block, [0.42, 0.7, 0.5], "craneyellow", bottom=True)
    m.part = 0
    tracked_gear(m, 1.66, 0.84, (3.80, 0.84), 1.36, 1.58, -4.46, 4.55, "crane log")
    m.part = 1
    # The house: numbers, a ladder, a bell, a lunch box, a bird that has built its nest on the boom.
    for s in (1, -1):
        at_ = lambda z, h, o=0.075: [s * (1.62 + (h - 1.86) * 0.053 - 0.074 * abs(z - hz) + o), h, z]
        m.sign("number", at_(hz + 1.32, 2.28, 0.06), unit([s, 0, 0.28]), 0.40), m.sign("weight" if s > 0 else "tally", at_(hz - 1.28, 2.28, 0.05), unit([s, 0, -0.28]), 0.34)
        m.sign("habit" if s < 0 else "hands", [s * 0.88, 2.32, -4.482], [0, 0, -1], 0.34)
        for z in (-1.60, -3.10):
            g.eye(m, [s * 1.30, 2.945, z], UP, (0, 0, 1), 0.09, 0.03), m.tread([s * 0.9, 2.94, z], 0.6, 0.5)
    m.sign("number", [0.0, 2.32, -4.482], [0, 0, -1], 0.50)
    m.sign("joke", [-1.783, 2.23, 0.55], [-1, 0, 0], 0.30, on="team"), m.sign("weight", [-0.545, 2.24, 0.30], [1, 0, 0], 0.34, on="team")
    g.flask(m, [-0.50, 2.02, -0.52], [-0.50, 2.40, -0.52], 0.075, "red"), d.roll(m, [-1.62, 3.74, -0.42], [-0.70, 3.74, -0.42], 0.11, "mat")
    d.crate(m, 1.10, 2.94, -1.75, (0.46, 0.26, 0.34), "bone", "crane box"), g.bucket(m, 0.72, 2.94, -3.75, 0.14, 0.24, "iron"), g.coil(m, -0.85, 2.96, -1.85, 0.24, 3, 0.028, "crane coil")
    for t, a_ in ((0.16, 1), (0.36, -1), (0.56, 1), (0.76, -1)):    # plates that warn on the boom
        p, q = at(t, a_, 0), at(t + 0.03, a_, 0)
        m.sign("bar", p + [a_ * 0.09, 0, 0], [a_, 0, 0], 0.16, over)
    nest = at(0.62, 0.55, 1) + over * 0.09
    with g.near(m):
        m.lathe(nest, [(0.10, 0), (0.20, 0.06), (0.21, 0.13), (0.16, 0.13), (0.06, 0.07)], "wood", 9, cap="wood")
        for k in range(3):
            m.lathe(nest + [0.06 * np.cos(k * 2.1), 0.075, 0.06 * np.sin(k * 2.1)], [(0.02, 0), (0.042, 0.035), (0.03, 0.08), (0.001, 0.10)], "bone", 6)
    for k in range(5):    # what the magnet did not let go of
        t = k * 1.31 + 0.4
        p = np.array([0.55 + 1.05 * np.sin(t), 2.80, 5.05 + 1.05 * np.cos(t)])
        with m.only(0, 1):
            m.tube(p, p + [0.16 * np.cos(t * 3), -0.26 - 0.05 * k, 0.12 * np.sin(t * 5)], 0.035 + 0.01 * (k % 3), "rusty", 6)
    m.sign("lift", [0.55, 3.62, 4.42], unit([0, 0.8, -0.6]), 0.26, on="team"), m.sign("hands", [1.45, 3.52, 5.05], unit([0.45, 0.9, 0]), 0.26, on="team")
    m.part = 0
    return m


# ---- The great ones ----

def dome(m, x, y, z, radius, guns, long, turn, tilt, name, paint="lowsteel", top="forged", thick=0.11):
    """A round turret that looks to one side and does not turn."""
    m.place(x, y, z, turn)
    with m.same(name + " dome"):
        form = [(radius * 0.92, 0), (radius, radius * 0.30), (radius * 0.86, radius * 0.62), (radius * 0.50, radius * 0.84)]
        with m.only(0, 1):    # flat plates with a weld between each two. A smooth one would be rounder than its light shape, and its picture torn
            m.lathe([0, 0, 0], form, [paint, top, top], 14, cap=top, smooth=False)
        with m.only(2, 3):
            m.lathe([0, 0, 0], form, [paint, top, top], 14, cap=top)
        with m.baked(), m.thin():    # thin: from far away the bright edges would look like the coat of a country
            for t in np.arange(14) * TURN / 14:
                m.hose([[r * np.sin(t), y, r * np.cos(t)] for r, y in form], 0.022, "gun", 6)
                w = t + TURN / 28
                for r, h in ((0.945, 0.36), (0.875, 0.56)):
                    m.bolts([[radius * r * 0.975 * np.sin(w + e), radius * h, radius * r * 0.975 * np.cos(w + e)] for e in (-0.10, 0.10)], [np.sin(w), 0.45, np.cos(w)], 0.035, "forged")
            for k in (1, 2):
                m.hose([[form[k][0] * np.sin(t), form[k][1], form[k][0] * np.cos(t)] for t in np.arange(15) * TURN / 14], 0.022, "gun", 6)
            m.lathe([0, radius * 0.84, 0], [(radius * 0.34, 0), (radius * 0.34, 0.025), (radius * 0.28, 0.032)], "iron", 24, cap="lowsteel")
            m.box([0, radius * 0.84 + 0.03, -radius * 0.36], [0.24, 0.05, 0.08], "gun")
    m.place(x, y + radius * 0.42, z, turn, tilt)
    for gun in guns:
        with m.same(name + " gun"):
            m.tube([gun, 0, radius * 0.6], [gun, 0, long], thick, "iron", 8)
        with m.only(0, 1), m.same(name + " muzzle"):
            m.tube([gun, 0, long - 0.42], [gun, 0, long + 0.02], thick * 1.45, "iron", 8)
    m.place()


def colossus():
    """The land battleship: a hull with the bow of a ship hangs between four huge tracks under roofs in the colour of the side. Three guns in front, a bridge in steps, two funnels with fire, small turrets on every corner and flak at the stern."""
    m = Forge(1024, 105)
    m.told = True
    m.lighter = True
    for _ in m.both("tracks"):
        for z in (5.0, -5.0):
            m.place(0, 0, z)
            running_gear(m, 3.36, [3.0, 1.5, 0, -1.5, -3.0], 0.62, 1.50, (4.0, 1.25), (-4.0, 1.20), 0.62)
            housing(m, 2.45, 4.26, 4.30, 1.62, 2.72)
            for q in (-2.0, 0, 2.0):
                m.gap([[4.268, 1.66, q], [4.268, 2.66, q]], [1, 0, 0], 0.05)
            for q in (-1.9, 1.9):
                m.gap([[2.5, 2.722, q], [4.2, 2.722, q]], UP, 0.05)
            # Doors to the wheels, with hinges, a handle and a step below each.
            for q in (-3.0, -1.0, 1.0, 3.0):
                wide = 0.62 if abs(q) < 2 else 0.44
                door = [[4.262, 1.76, q + wide], [4.262, 1.76, q - wide], [4.262, 2.42 if abs(q) < 2 else 2.24, q - wide], [4.262, 2.42 if abs(q) < 2 else 2.24, q + wide]]
                with m.only(0, 1):
                    d.plate(m, door, thick=0.055, material="lowsteel", bevel=0, slope=0.04)
                m.outline([[p[0] + 0.056, p[1], p[2]] for p in door], 0.10, 0.22, 0.03, 0.028)
                with m.baked():
                    m.box([4.325, 2.0, q - wide * 0.55], [0.05, 0.09, 0.26], "iron")
            # A lid and a rough path on the roof.
            m.outline([[2.75, 2.724, 1.62], [3.95, 2.724, 1.62], [3.95, 2.724, 1.02], [2.75, 2.724, 1.02]], 0.05, 0.25, 0.04, 0.035)
            m.outline([[2.75, 2.724, -1.02], [3.95, 2.724, -1.02], [3.95, 2.724, -1.62], [2.75, 2.724, -1.62]], 0.05, 0.25, 0.04, 0.035)
            m.place()
        for z in (4.6, -4.6):
            dome(m, 3.36, 2.70, z, 0.98, (-0.24, 0.24), 2.24, np.pi / 2, 0.0, "corner")
        # Between the tracks: a drum of fuel, and lamps in front.
        with m.only(0, 2):
            m.tube([3.25, 1.95, -0.52], [3.25, 1.95, 0.52], 0.62, "iron", 14)
        d.lamp(m, 3.30, 2.02, 9.32, 0.50, 0.30)
        parts.lamp(m, 3.30, 1.95, -9.36, 0.14, "tail", -1, "red")
    # The hull. Its bow is a blade, with a deck in the colour of the side.
    deck = [(0.30, 10.72), (2.62, 7.10), (2.70, -8.6), (2.10, -10.05), (-2.10, -10.05), (-2.70, -8.6), (-2.62, 7.10), (-0.30, 10.72)]
    keel = [(0.12, 9.40), (2.05, 6.5), (2.20, -8.4), (1.8, -9.4), (-1.8, -9.4), (-2.20, -8.4), (-2.05, 6.5), (-0.12, 9.40)]
    m.slab(keel, 0.85, 1.95, "dark", high=[(x * 1.08, z * 1.05) for x, z in keel], bottom=True)
    m.slab([(x * 1.08, z * 1.05) for x, z in keel], 1.95, 3.20, "lowsteel", "forged", high=deck, bevel=0.07)
    m.slab([(0.24, 10.45), (2.46, 7.00), (2.46, 6.2), (-2.46, 6.2), (-2.46, 7.00), (-0.24, 10.45)], 3.18, 3.34, "team", bevel=0.04)
    m.slab([(2.48, -6.3), (2.50, -8.5), (1.98, -9.80), (-1.98, -9.80), (-2.50, -8.5), (-2.48, -6.3)], 3.18, 3.32, "lowsteel", bevel=0.04)
    # The deck: plates, hatches over the engine, a railing like that of a ship, and an anchor that has never seen the sea.
    for z in (6.0, 3.6, 2.0, -5.35):
        m.gap([[-2.5, 3.204, z], [2.5, 3.204, z]], UP, 0.045)
    for _ in m.both("deck"):
        edge = lambda z: float(np.interp(z, [-10.05, -8.6, 7.10, 10.72], [2.10, 2.70, 2.62, 0.30]))
        m.row([2.50, 3.204, 6.0], [2.58, 3.204, -6.1], UP, 0.34, 0.042, "forged")
        rail(m, [[edge(z) - 0.10, 3.19, z] for z in (6.6, 2.6, -1.4, -5.4, -8.6)] + [[2.02, 3.30, -9.92]], 0.66, step=2.9)
        with m.only(0, 1), m.thin():
            d.louvres(m, [[0.10, 3.21, -5.45], [1.72, 3.21, -5.45], [1.72, 3.21, -6.12], [0.10, 3.21, -6.12]], count=7, deep=0.07, material="lowsteel", frame=0.06)
            # Plates of armour on the side of the hull, above the tracks.
        for z in (5.6, 3.8, 2.0, 0.2, -1.6, -3.4, -5.2, -7.0):
            a, b = np.array([2.27, 2.05, z]), np.array([edge(z), 3.10, z])
            m.gap([a + (b - a) * 0.05 + [0.012, 0, 0], b + [0.004, 0, 0]], [1, -0.4, 0], 0.04)
            m.row(a + (b - a) * 0.3 + [0, 0, 0.13], b + [-0.02, 0, 0.13], [1, -0.4, 0], 0.2, 0.035, "forged")
        # The house below the bridge: lit portholes, a door, a ladder, a locker beside it.
        with m.only(0, 1):
            for z in (0.05, -0.55, -2.62, -3.22):
                with m.same("porthole"):
                    m.tube([1.93, 4.12, z], [2.075 - 0.03 * abs(z + 1.6), 4.12, z], 0.19, "gilt", 8)
                    m.disc([2.08 - 0.03 * abs(z + 1.6), 4.12, z], [1, 0, 0], 0.135, "lantern", 8)
            parts.ladder(m, [2.17, 3.22, -4.02], [2.17, 4.95, -4.02], 0.46, (0, 0, 1), 0.34)
            m.box([2.22, 3.40, 0.55], [0.44, 0.40, 1.10], "lowsteel")
        for z in (0.55, -0.95, -2.25, -3.65):
            m.gap([[2.075, 3.24, z], [2.0, 4.56, z]], [1, 0, 0], 0.04)
        with m.baked():
            m.box([2.22, 3.605, 0.55], [0.34, 0.02, 0.98], "iron")
        # The bow: an anchor below its brass block, and rivets down to the keel.
        a, b = np.array([1.36, 2.02, 8.18]), np.array([1.62, 3.14, 8.42])
        way = unit([0.80, -0.32, 0.50])
        along, up = unit(np.cross(UP, way)), unit(b - a)
        with m.only(0, 1):
            p = np.array([2.16, 2.42, 7.62])
            m.tube(p + up * 0.62 + way * 0.10, p - up * 0.42 + way * 0.10, 0.065, "iron", 6)
            m.hose([p + along * q * 0.46 + up * h + way * 0.12 for q, h in ((-1, -0.02), (-0.6, -0.36), (0, -0.50), (0.6, -0.36), (1, -0.02))], 0.075, "iron", 6)
            m.tube(p + up * 0.40 - along * 0.26 + way * 0.10, p + up * 0.40 + along * 0.26 + way * 0.10, 0.05, "iron", 5)
    # The stern: a hatch with a ring to tow, rivets, a stripe that warns.
    stern = [[1.78, 2.10, -9.93], [-1.78, 2.10, -9.93], [-2.02, 3.08, -10.045], [2.02, 3.08, -10.045]]
    m.outline(stern, 0.10, 0.30, 0.04, 0.04)
    with m.only(0, 1):
        d.plate(m, stern, (0.36, 0.64), (0.14, 0.84), 0.07, "lowsteel", 0, 0.24)
        m.hose([d.on(stern, a, b, h) for a, b, h in ((0.46, 0.40, 0.05), (0.46, 0.30, 0.26), (0.54, 0.30, 0.26), (0.54, 0.40, 0.05))], 0.05, "gilt", 6)
    with m.baked():
        for a in (0.12, 0.72):
            d.plate(m, stern, (a, a + 0.16), (0.30, 0.52), 0.02, "caution")
    for _ in m.both("bow"):
        m.row([0.50, 3.345, 10.0], [2.34, 3.345, 7.15], UP, 0.36, 0.05)
        with m.only(0, 2):    # the edge of the bow is worn brass
            m.beam([0.10, 1.10, 9.62], [0.14, 3.24, 10.70], 0.22, "gilt")
            m.box([1.52, 2.55, 8.80], [0.30, 0.62, 0.30], "gilt", bottom=True, bevel=0.03)
    # The bridge in round steps.
    cast(m, -1.55, [(3.18, 2.08, 3.00, 3.55), (4.62, 1.98, 2.86, 3.45)], "lowsteel", 16, square=3.2)
    low = cast(m, -1.55, [(4.60, 2.16, 3.04, 3.62), (4.84, 2.16, 3.04, 3.62)], "team", 16, cap="team", square=3.2)
    rivets(m, low[-1], UP, 0.38, 0.05, 0.12)
    cast(m, -0.35, [(4.84, 1.50, 1.60, 1.35), (5.50, 1.46, 1.56, 1.31)], "forged", 14, square=2.8)
    cast(m, -0.35, [(5.50, 1.40, 1.50, 1.25), (5.92, 1.40, 1.50, 1.25)], "lantern", 14, square=2.8)
    cast(m, -0.35, [(5.92, 1.66, 1.76, 1.50), (6.14, 1.66, 1.76, 1.50), (6.22, 1.54, 1.64, 1.40)], "team", 14, cap="team", square=2.8)
    with m.only(0, 1):
        for t in np.arange(14) * TURN / 14:
            a, b = np.sin(t), np.cos(t)
            p = [1.44 * np.sign(a) * abs(a) ** (2 / 2.8), 5.71, -0.35 + (1.54 if b > 0 else 1.29) * np.sign(b) * abs(b) ** (2 / 2.8)]
            m.box(p, [0.14, 0.46, 0.14], "iron")
    m.lathe([0, 6.18, -0.35], [(0.86, 0), (0.78, 1.25), (0.98, 1.35), (0.98, 1.75), (0.66, 1.98)], ["lowsteel", "gilt", "iron", "forged"], 14, cap="iron")
    m.lathe([0, 8.1, -0.35], [(0.34, 0), (0.26, 1.10), (0.46, 1.16), (0.46, 1.50), (0.2, 1.62)], "iron", 10, cap="iron")
    m.box([0, 9.32, -0.35], [3.10, 0.30, 0.34], "iron", bottom=True, bevel=0.04)
    for side in (-1, 1):
        with m.only(0, 2), m.same("eye of the bridge"):
            m.box([side * 1.50, 9.32, -0.30], [0.34, 0.44, 0.52], "gilt", bottom=True, bevel=0.04)
    parts.aerial(m, 0, 9.7, -0.35, 1.75)
    for z in (-2.70, -4.10):
        exhaust(m, 0, 4.80, 7.30, z, 0.60, 16, "funnel")
        with m.only(0, 2), m.same("funnel band"):
            m.lathe([0, 6.10, z], [(0.60, -0.02), (0.66, 0), (0.66, 0.34), (0.60, 0.36)], "gilt", 16)
    with m.baked():    # hoops around them, plates on the roof of the house and on the tower
        for z in (-2.70, -4.10):
            for y in (5.55, 6.80):
                m.lathe([0, y, z], [(0.595, -0.045), (0.628, -0.03), (0.628, 0.03), (0.595, 0.045)], "steel", 32)
        for t in np.arange(9) * TURN / 9:
            m.hose([[r * np.sin(t), 6.18 + y, -0.35 + r * np.cos(t)] for r, y in ((0.86, 0.02), (0.78, 1.24))], 0.022, "seam", 6)
        for y in (0.12, 1.12):
            r = 0.86 - 0.08 * y / 1.25
            for t in np.arange(27) * TURN / 27:
                m.bolts([[r * np.sin(t), 6.18 + y, -0.35 + r * np.cos(t)]], [np.sin(t), 0, np.cos(t)], 0.035, "forged")
    for z in (-1.75, -3.35, -4.75):
        for s in (-1, 1):
            m.gap([[s * 0.70, 4.846, z], [s * 2.0, 4.846, z]], UP, 0.045, "seam")
    with m.only(0, 1):
        for _ in m.both("signal"):    # a lamp on each wing of the bridge
            m.tube([1.42, 6.42, 0.35], [1.42, 6.42, 0.68], 0.17, "iron", 9)
            m.disc([1.42, 6.42, 0.685], [0, 0, 1], 0.14, "lantern", 9)
    for x in (-1.12, 1.12):
        dome(m, x, 3.30, -7.70, 0.92, (-0.26, 0.26), 2.9, np.pi, -0.72, "flak", thick=0.09)
    m.part = 1
    # The main turret: cast and round, with a broad roof.
    z = 4.9
    m.lathe([0, 3.2, 5.0], [(2.20, 0), (2.20, 0.22)], "iron", 20, cap="iron")
    cast(m, z, [(3.40, 2.16, 2.50, 2.10), (3.80, 2.40, 2.74, 2.24)], "lowsteel", 16, square=2.6)
    cast(m, z, [(3.80, 2.40, 2.74, 2.24), (4.24, 2.36, 2.64, 2.22), (4.66, 2.12, 2.24, 2.02)], "bone", 16, square=2.6)
    lid = cast(m, z, [(4.66, 2.12, 2.24, 2.02), (4.92, 1.96, 2.06, 1.88), (5.00, 1.82, 1.92, 1.76)], "team", 16, cap="team", square=2.6)
    rivets(m, lid[-1], UP, 0.38, 0.05, 0.14)
    star(m, 0, 5.0, 4.35, 0.92, 0.05)
    with m.only(0, 2):
        for x in (-1.25, 1.25):
            with m.same("sight"):
                m.box([x, 5.08, 5.55], [0.46, 0.30, 0.60], "iron", bevel=0.05)
    # The drum of the guns lies between two cheeks, low enough that it does not cut into the roof: there its ends and its shade made a stain with corners.
    m.tube([-1.50, 4.15, 7.36], [1.50, 4.15, 7.36], 0.47, "iron", 14, bevel=0.06)
    for _ in m.both("cheek"):
        with m.only(0, 1):
            face = [(3.72, 7.05), (3.66, 7.66), (4.02, 7.92), (4.36, 7.86), (4.66, 7.42), (4.60, 6.85)]
            a, b = [np.array([1.62, y, z]) for y, z in face], [np.array([1.44, y, z]) for y, z in face]
            m.solid([a[::-1], b] + [[b[k], b[(k + 1) % 6], a[(k + 1) % 6], a[k]][::-1] for k in range(6)], "lowsteel")
        m.bolts([[1.62, 4.15 + 0.24 * np.sin(t), 7.42 + 0.24 * np.cos(t)] for t in np.arange(8) * TURN / 8], [1, 0, 0], 0.04, "gilt")
    with m.baked():
        for x in (-1.30, -0.43, 0.43, 1.30):
            m.tube([x - 0.05, 4.15, 7.36], [x + 0.05, 4.15, 7.36], 0.495, "gun", 32)
            for t in np.arange(-0.6, 1.6, 0.36):
                w = np.array([0, np.sin(t), np.cos(t)])
                m.bolts([[x, 4.15, 7.36] + w * 0.49], w, 0.032, "steel")
    # On the turret: a weld where the casting is joined, eyes to lift it, two hatches, plates of the roof.
    m.weld([[2.40 * np.sign(np.sin(t)) * abs(np.sin(t)) ** (2 / 2.6), 3.83, z + (2.74 if np.cos(t) > 0 else 2.24) * np.sign(np.cos(t)) * abs(np.cos(t)) ** (2 / 2.6)] for t in np.linspace(0, TURN, 65)], 0.035, "lowsteel")
    with m.only(0, 1):
        for x, zz in ((2.02, 6.0), (-2.02, 6.0), (2.05, 3.9), (-2.05, 3.9)):
            m.hose([[x * 1.02, 4.56, zz - 0.18], [x * 1.06, 4.84, zz - 0.11], [x * 1.06, 4.84, zz + 0.11], [x * 1.02, 4.56, zz + 0.18]], 0.045, "gun", 5)
        for x in (-1.12, 1.12):
            with m.same("lid of the turret"):
                m.lathe([x, 4.98, 3.72], [(0.42, 0), (0.40, 0.10), (0.30, 0.15)], "iron", 12, cap="lowsteel")
    m.gap([[-1.7, 5.003, 5.10], [-0.95, 5.003, 5.10]], UP, 0.045, "seam")
    m.gap([[0.95, 5.003, 5.10], [1.7, 5.003, 5.10]], UP, 0.045, "seam")
    m.part = 2
    for x in (-0.86, 0, 0.86):
        with m.same("great gun"):
            m.place(x, 4.25, 0)
            with m.only(0, 2):
                drum(m, 0, 0, [(7.30, 0.36), (8.90, 0.34), (8.94, 0.30)], "iron", 12)
                drum(m, 0, 0, [(8.92, 0.37), (9.24, 0.37), (9.26, 0.28)], "gilt", 12)
                drum(m, 0, 0, [(9.24, 0.27), (12.0, 0.23), (12.02, 0.34), (13.02, 0.34), (13.06, 0.20)], "iron", 12, front="black")
            with m.only(3):
                drum(m, 0, 0, [(7.30, 0.36), (13.06, 0.30)], "iron", 6, front="black")
            with m.baked():
                drum(m, 0, 0, [(13.055, 0.29), (13.085, 0.28), (13.085, 0.205), (13.055, 0.20)], "steel", 28)
                for q, r in ((7.95, 0.354), (8.50, 0.347), (9.9, 0.262), (10.6, 0.253), (11.3, 0.244)):
                    drum(m, 0, 0, [(q - 0.07, r - 0.01), (q - 0.06, r + 0.025), (q + 0.06, r + 0.025), (q + 0.07, r - 0.01)], "gun", 28)
                for q in (12.30, 12.68):
                    for r, long, paint in ((0.105, 0.345, "steel"), (0.075, 0.354, "black")):
                        m.tube([-long, 0, q], [long, 0, q], r, paint, 12)
            m.place()
    m.part = 0
    for side in (-1, 1):
        so.number(m, "1", [side * 2.05, 3.95, -1.6], [side, 0.05, 0], [0, 1, 0], 1.0, colour=(0.62, 0.55, 0.40))
    colossus_gear(m)
    return m


def colossus_gear(m):
    """A town of steel. Its people have a rowing boat, although there has never been water, a samovar with a bench, a chess board, and a cat."""
    for s in (1, -1):
        out = [s, 0, 0]
        for z in (5.0, -5.0):
            for q, name, high in ((-1.0, "number", 0.52), (1.0, "habit" if z * s > 0 else "joke", 0.54), (3.0, "tally", 0.40), (-3.0, "chalk", 0.40)):
                m.sign(name, [s * 4.322, 2.08 if abs(q) < 2 else 2.0, z + q], out, high)
            for q in (-2.05, 0.0, 2.05):
                m.sign("drips", [s * 4.266, 2.20, z + q], out, 0.50), g.grab(m, [s * 4.262, 2.50, z + q - 0.16], [s * 4.262, 2.50, z + q + 0.16], 0.08, 0.02, out), g.rung(m, [s * 4.262, 1.78, z + q], out, wide=0.40, out=0.16)
                m.tread([s * 4.26, 1.7, z + q], 0.7, 0.5)
            for q in (-3.4, 2.4):
                g.eye(m, [s * 3.95, 2.722, z + q], UP, (0, 0, 1), 0.13, 0.044)
            m.tread([s * 3.4, 2.72, z + 1.3], 0.9, 0.6), m.tread([s * 3.4, 2.72, z - 1.3], 0.9, 0.6)
            with m.only(0, 1), m.thin():    # rails on the roofs of the tracks
                for q0, q1 in ((-3.4, -1.7), (1.7, 3.4)):
                    m.hose([[s * 4.12, 2.70, z + q0], [s * 4.12, 3.30, z + q0], [s * 4.12, 3.30, z + q1], [s * 4.12, 2.70, z + q1]], 0.026, "gun", 5), m.tube([s * 4.12, 3.0, z + q0], [s * 4.12, 3.0, z + q1], 0.018, "gun", 5)
        # The side of the house below the bridge carries the great sign of its country, and the turret its number.
        m.sign("habit", [s * 2.052, 3.92, -1.58], unit([s, 0.07, 0]), 1.05)
        m.sign("bar", [s * 2.09, 3.42, -1.58], unit([s, 0.07, 0]), 0.28)
        for z in (0.55, -2.25):
            m.sign("drips", [s * 2.055, 4.10, z], unit([s, 0.07, 0]), 0.62)
        m.part = 1
        m.sign("number", [s * 2.405, 4.18, 4.95], unit([s, 0.08, 0]), 0.86), m.sign("tally", [s * 2.33, 4.20, 3.98], unit([s, 0.08, -0.22]), 0.62), m.sign("chalk", [s * 2.33, 4.10, 5.92], unit([s, 0.08, 0.22]), 0.50)
        m.tread([s * 1.1, 5.0, 4.0], 0.6, 0.6), m.tread([s * 1.5, 5.0, 5.4], 0.6, 0.45)
        m.part = 0
        m.tread([s * 2.2, 3.2, 1.5], 0.8, 0.6), m.tread([s * 2.3, 3.2, -4.6], 0.8, 0.6), m.tread([s * 1.6, 3.34, 7.2], 0.9, 0.55), m.tread([s * 1.6, 4.84, -3.6], 0.8, 0.5)
        g.rope(m, [[s * 2.44, 3.50, 5.9], [s * 2.50, 3.30, 5.2], [s * 2.52, 3.50, 4.5], [s * 2.54, 3.30, 3.8], [s * 2.56, 3.50, 3.1]], 0.034)
        for z in (6.05, -6.05):
            g.eye(m, [s * 2.2, 3.345 if z > 0 else 3.325, z + (0.3 if z > 0 else -0.6)], UP, (0, 0, 1), 0.12, 0.04)
        m.sign("oil", [s * 1.25, 3.206, -5.0], UP, 0.62, (0, 0, 1)), m.sign("hot", [s * 1.72, 4.847, -4.35], UP, 0.44, (0, 0, 1), on="team"), m.sign("bare", [s * 1.45, 4.847, -2.5], UP, 0.70, (0, 0, 1), on="team")
    # On the roofs of the tracks: trunks and links on the right, the boat and cans on the left.
    g.beam(m, [3.20, 2.92, 3.30], [3.20, 2.92, 1.10], 0.20, 3, "colossus log"), g.beam(m, [3.62, 2.92, 3.20], [3.62, 2.92, 1.00], 0.19, 3, "colossus log 2")
    for x in (2.86, 3.24, 3.62):
        g.net(m, x, 2.72, -2.10, 1.5, 0.40, 0.30, np.pi / 2, f"colossus net {x}", int(x * 10))
    for k in range(6):
        g.jerry(m, -2.72, 2.72, 8.65 - 0.21 * k, 0, "iron" if k % 3 else "bone"), g.jerry(m, 2.72, 2.72, -6.25 - 0.21 * k, 0, "iron" if k % 3 != 1 else "bone")
    g.spare_wheel(m, [3.30, 2.73, 7.55], UP, 0.58, 0.24, "forged", "colossus spare", 16), g.spare_wheel(m, [3.30, 2.98, 7.55], UP, 0.58, 0.24, "forged", "colossus spare", 16)
    g.sandbags(m, [-4.0, 2.72, -6.9], [-4.0, 2.72, -8.7], 4, 0.20, "colossus bag", 2)
    m.place(-3.35, 2.80, 2.15)
    with m.only(0, 2):    # the boat
        form = [(z, w, h) for z, w, h in ((-1.05, 0.26, 0.40), (-0.6, 0.38, 0.38), (0.1, 0.42, 0.38), (0.7, 0.30, 0.42), (1.15, 0.03, 0.50))]
        m.sheet([[(-w, h, z), (-w * 0.72, 0.10, z), (0, 0.02, z), (w * 0.72, 0.10, z), (w, h, z)][::-1] for z, w, h in form], "bone", crease=50)
        m.sheet([[(-w * 0.93, h, z), (-w * 0.66, 0.13, z), (0, 0.06, z), (w * 0.66, 0.13, z), (w * 0.93, h, z)] for z, w, h in form], "wood", crease=50)
    with m.only(0, 1):
        for z in (-0.55, 0.15):
            m.box([0, 0.28, z], [0.70, 0.035, 0.18], "wood", bottom=True)
        for x in (-0.16, 0.16):
            m.tube([x, 0.42, -0.95], [x * 0.6, 0.44, 0.85], 0.022, "wood", 5), m.box([x * 1.05, 0.42, -1.05], [0.11, 0.02, 0.30], "wood", bottom=True)
        for z in (-0.7, 0.6):
            m.box([0, 0.02, z], [0.80, 0.10, 0.12], "wood", bottom=True)
    m.place()
    # The stern: a bench, a samovar on a crate, glasses. On the lid of a hatch a cat sleeps, on another a game waits.
    g.bench(m, [-0.65, 3.32, -9.30], [0.65, 3.32, -9.30], 0.36, 0.40, 3), d.crate(m, 1.20, 3.32, -9.20, (0.44, 0.40, 0.40), "bone", "samovar box")
    with g.near(m):
        m.lathe([1.20, 3.72, -9.20], [(0.09, 0), (0.07, 0.04), (0.15, 0.14), (0.16, 0.30), (0.09, 0.38), (0.10, 0.42), (0.05, 0.46), (0.05, 0.54)], "gilt", 12, cap="iron")
        m.box([1.20, 3.86, -9.38], [0.03, 0.03, 0.08], "gilt")
        m.lathe([-1.35, 3.34, -9.1], [(0.13, 0), (0.17, 0.05), (0.14, 0.12), (0.04, 0.15)], "bone", 8, cap="bone"), m.lathe([-1.22, 3.36, -8.98], [(0.05, 0), (0.07, 0.05), (0.02, 0.11)], "bone", 7), m.box([-1.18, 3.47, -8.96], [0.02, 0.03, 0.02], "bone"), m.box([-1.25, 3.47, -8.94], [0.02, 0.03, 0.02], "bone")
    m.part = 1
    with g.near(m):
        m.box([1.12, 5.145, 3.72], [0.36, 0.02, 0.36], "wood", bottom=True)
        for a in range(4):
            for b in range(4):
                if (a + b) % 2:
                    m.box([1.12 - 0.135 + 0.09 * a, 5.158, 3.72 - 0.135 + 0.09 * b], [0.088, 0.008, 0.088], "black")
        for k, (a, b) in enumerate(((0, 1), (2, 0), (3, 3), (1, 2), (2, 3))):
            m.lathe([1.12 - 0.135 + 0.09 * a, 5.16, 3.72 - 0.135 + 0.09 * b], [(0.028, 0), (0.014, 0.03), (0.022, 0.07), (0.001, 0.09)], "bone" if k % 2 else "red", 6)
    m.part = 0
    stern = [[1.78, 2.10, -9.93], [-1.78, 2.10, -9.93], [-2.02, 3.08, -10.045], [2.02, 3.08, -10.045]]
    m.sign("number", d.on(stern, 0.20, 0.76, 0.006), unit([0, 0.1, -1]), 0.44), m.sign("tow", d.on(stern, 0.80, 0.76, 0.006), unit([0, 0.1, -1]), 0.36)


def crawling_bastion():
    """The base on tracks: a round fort of brick in front, folded walls with battlements on both sides of a great brass gear that turns over a furnace, and a boiler between two chimneys behind."""
    m = Forge(1024, 152)
    m.told = True
    m.lighter = True
    for _ in m.both("tracks"):
        for z in (4.75, -4.75):
            m.place(0, 0, z)
            running_gear(m, 2.72, [1.30, 0.0, -1.30], 0.50, 1.46, (2.02, 1.12), (-2.02, 1.12), 0.46)
            housing(m, 1.95, 3.60, 2.56, 1.50, 2.86)
            m.gap([[2.0, 2.862, 0], [3.55, 2.862, 0]], UP, 0.05)
            # Doors to the wheels, lids on the roof.
            for q, half, high in ((0.0, 0.62, 2.50), (1.42, 0.52, 2.22), (-1.42, 0.52, 2.22)):
                door = [[3.602, 1.66, q + half], [3.602, 1.66, q - half], [3.602, high, q - half], [3.602, high, q + half]]
                with m.only(0, 1):
                    d.plate(m, door, thick=0.055, material="lowsteel", bevel=0, slope=0.04)
                m.outline([[p[0] + 0.056, p[1], p[2]] for p in door], 0.10, 0.22, 0.03, 0.028)
                with m.baked():
                    m.box([3.665, 2.0, q - half * 0.6], [0.05, 0.09, 0.24], "iron")
            for q in (0.72, -0.72):
                m.outline([[2.20, 2.864, q + 0.42], [3.34, 2.864, q + 0.42], [3.34, 2.864, q - 0.42], [2.20, 2.864, q - 0.42]], 0.04, 0.24, 0.036, 0.030)
            m.place()
        d.lamp(m, 2.75, 1.90, 7.32, 0.46, 0.28)
        parts.lamp(m, 2.75, 1.85, -7.34, 0.12, "tail", -1, "red")
        # Between them a drum of fuel and a pipe.
        with m.only(0, 2):
            drum(m, 2.70, 1.50, [(-1.55, 0.50), (-1.40, 0.62), (1.40, 0.62), (1.55, 0.50)], "iron", 14, "iron", "iron")
            for q in (-0.8, 0.8):
                with m.same("band"):
                    drum(m, 2.70, 1.50, [(q - 0.12, 0.655), (q + 0.12, 0.655)], "gilt", 14)
    m.box([0, 1.45, 0], [3.7, 1.5, 12.8], "dark", bottom=True)
    m.slab([(1.9, 6.75), (2.55, 6.2), (2.95, 1.9), (2.95, -1.9), (2.55, -6.6), (2.0, -7.2), (-2.0, -7.2), (-2.55, -6.6), (-2.95, -1.9), (-2.95, 1.9), (-2.55, 6.2), (-1.9, 6.75)][::1], 2.05, 3.30, "lowsteel", "forged", bevel=0.07)
    # The hull: plates with rivets, lit portholes, a ladder up to the fort, a rail behind, a hatch with a ring to tow.
    for _ in m.both("hull"):
        edge = lambda z: float(np.interp(z, [-7.2, -6.6, -1.9, 1.9, 6.2, 6.75], [2.0, 2.55, 2.95, 2.95, 2.55, 1.9]))
        for z in (5.4, 4.0, 2.6, 0.62, -0.62, -2.6, -4.0, -5.4):
            m.gap([[edge(z) + 0.004, 2.14, z], [edge(z) + 0.004, 3.22, z]], [1, 0, 0], 0.045)
            for e in (-0.12, 0.12):
                m.row([edge(z + e), 2.20, z + e], [edge(z + e), 3.16, z + e], [1, 0, 0], 0.2, 0.034, "forged")
        m.gap([[edge(z) + 0.004, 2.48, z] for z in (6.1, 1.9, -1.9, -6.5)], [1, 0, 0], 0.04)
        with m.only(0, 1):
            for z in (1.35, 0.0, -1.35):
                with m.same("porthole"):
                    m.tube([2.90, 2.86, z], [3.03, 2.86, z], 0.19, "gilt", 8)
                    m.disc([3.034, 2.86, z], [1, 0, 0], 0.135, "lantern", 8)
            parts.ladder(m, [2.30, 3.34, 3.62], [2.24, 4.96, 3.62], 0.46, (0, 0, 1), 0.36)
        m.row([edge(1.4) - 0.12, 3.302, 1.4], [edge(6.0) - 0.12, 3.302, 6.0], UP, 0.3, 0.04, "forged")
    stern = [[1.92, 2.12, -7.2], [-1.92, 2.12, -7.2], [-1.92, 3.22, -7.2], [1.92, 3.22, -7.2]]
    m.outline(stern, 0.08, 0.30, 0.04, 0.038)
    with m.only(0, 1):
        d.plate(m, stern, (0.36, 0.64), (0.14, 0.80), 0.07, "lowsteel", 0, 0.24)
        m.hose([d.on(stern, a, b, h) for a, b, h in ((0.46, 0.50, 0.05), (0.46, 0.38, 0.26), (0.54, 0.38, 0.26), (0.54, 0.50, 0.05))], 0.05, "gilt", 5)
    with m.baked():
        for a in (0.08, 0.72):
            d.plate(m, stern, (a, a + 0.20), (0.16, 0.36), 0.02, "caution")
    # The ram: two plates that meet in a brass edge.
    n0, s0, t0, u0 = np.array([0, 0.75, 6.98]), np.array([1.92, 0.80, 6.35]), np.array([0, 2.90, 7.42]), np.array([1.92, 2.90, 6.86])
    flip, back = lambda p: p * [-1, 1, 1], np.array([0, 0, -0.6])
    m.solid([[n0, s0, u0, t0], [flip(s0), n0, t0, flip(u0)], [t0, u0, u0 + back, flip(u0) + back, flip(u0)], [s0, s0 + back, u0 + back, u0], [flip(s0) + back, flip(s0), flip(u0), flip(u0) + back]], ["team", "team", "iron", "iron", "iron"], 0.05)
    with m.only(0, 2):
        m.beam(n0 + [0, 0.05, 0], t0 + [0, -0.03, 0], 0.22, "gilt")
    for _ in m.both("ram"):
        rivets(m, [n0, s0, u0, t0], np.cross(s0 - n0, t0 - n0), 0.32, 0.045, 0.09)
        face = [d.on([n0, s0, u0, t0], *q) for q in ((0.09, 0.07), (0.95, 0.07), (0.95, 0.93), (0.09, 0.93))]
        with m.only(0, 1):    # thick blocks take the blows
            m.face([d.on(face, *q, 0.010) for q in ((0.01, 0.01), (0.99, 0.01), (0.99, 0.99), (0.01, 0.99))], "dark")
            d.tiles(m, face, 2, 3, 0.055, 0.10, "team", 0, 0.0, slope=0.035)
    # The fort: brick with lit slits, a brass band, battlements and a stepped roof in the colour of the side.
    z = 3.62
    ring = lambda r0, r1, y0, y1, paint, cap=None, sides=16: m.lathe([0, 0, z], [(r0, y0), (r1, y1)], paint, sides, cap=cap)
    m.lathe([0, 0, z], [(2.26, 3.28), (2.26, 3.62), (2.08, 3.70), (2.02, 4.80), (2.28, 4.92), (2.28, 5.14), (1.98, 5.14)], ["lowsteel", "lowsteel", "brick", "gilt", "gilt", "forged"], 20)
    for n in range(8):
        m.place(0, 0, z, (n + 0.5) * TURN / 8)
        with m.only(0, 2), m.same("battlement"):
            m.box([0, 5.32, 2.10], [0.82, 0.40, 0.32], "lowsteel", bevel=0.04)
        with m.only(0, 2), m.same("window"):
            m.box([0, 4.28, 2.02], [0.80, 0.60, 0.20], "iron", bottom=True, bevel=0.03)
            m.face([[-0.28, 4.08, 2.125], [0.28, 4.08, 2.125], [0.28, 4.48, 2.125], [-0.28, 4.48, 2.125]], "lantern")
    m.place()
    m.lathe([0, 0, z], [(1.86, 5.10), (1.86, 5.46), (1.56, 5.66), (1.12, 5.74)], "team", 20, cap="team")
    m.lathe([0, 5.70, z], [(0.74, 0), (0.70, 0.36), (0.80, 0.42), (0.50, 0.62)], ["iron", "gilt", "forged"], 12, cap="forged")
    with m.baked():
        for t in np.arange(20) * TURN / 20:
            m.bolts([[1.70 * np.sin(t), 5.565, z + 1.70 * np.cos(t)]], [0.55 * np.sin(t), 0.8, 0.55 * np.cos(t)], 0.05)
        for t in np.arange(8) * TURN / 8:
            m.hose([[r * np.sin(t), h, z + r * np.cos(t)] for r, h in ((1.86, 5.47), (1.56, 5.67), (0.8, 5.75))], 0.04, "seam", 6)
    # Walls with battlements lie folded, one on the other, leaning inwards.
    for _ in m.both("walls"):
        for n, (x, high, z0, z1, paint) in enumerate(((2.02, 1.95, -3.55, 1.20, "forged"), (2.62, 1.45, -3.25, 0.95, "team"))):
            m.place(x, 3.30, 0)
            c, s = np.cos(0.16), np.sin(0.16)
            m.way = m.way @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
            m.box([0, high / 2, (z0 + z1) / 2], [0.36, high, z1 - z0], paint, bevel=0.04)
            wide = (z1 - z0) / 7
            for k in range(4):
                with m.only(0, 3 if k % 3 == 0 else 2), m.same(f"merlon {n}"):
                    m.box([0, high + 0.20, z0 + wide * (0.5 + 2 * k)], [0.36, 0.44, wide], paint, bevel=0.03)
            if n:
                for k in range(3):
                    with m.only(0, 2), m.same("strap"):
                        m.box([0.20, high / 2, z0 + 0.75 + k * (z1 - z0 - 1.5) / 2], [0.10, high * 0.98, 0.26], "iron", bottom=True)
                rivets(m, [[0.18, 0.1, z1 - 0.1], [0.18, 0.1, z0 + 0.1], [0.18, high - 0.1, z0 + 0.1], [0.18, high - 0.1, z1 - 0.1]], [1, 0, 0], 0.32, 0.045)
            m.place()
    # The furnace under the gear, and the gear.
    c = -1.2
    m.lathe([0, 3.28, c], [(1.42, 0), (1.42, 0.62), (1.30, 0.70), (1.12, 0.70)], ["lowsteel", "iron", "iron"], 18)
    so.fire(m, 0, 3.94, c, 1.13, 18)
    m.tube([0, 3.3, c], [0, 4.64, c], 0.34, "iron", 10)
    m.part = 3
    y = 4.86
    gear(m, 0, y - 0.18, c, 1.06, 1.46, 0.28, 12, 0.36)
    for n in range(6):
        m.place(0, y, c, n * TURN / 6)
        with m.only(0, 3 if n % 2 == 0 else 2), m.same("spoke"):
            m.box([0, 0, 0.74], [0.24, 0.24, 0.80], "iron", bottom=True)
    m.place()
    m.lathe([0, y - 0.22, c], [(0.44, 0), (0.44, 0.44), (0.28, 0.54)], "gilt", 12, cap="iron")
    m.part = 0
    # Behind: a boiler across a house of brick, and two chimneys with fire.
    m.box([0, 3.75, -5.45], [3.9, 0.96, 2.8], "brick", "lowsteel", bevel=0.05)
    m.tube([-1.86, 4.62, -4.85], [1.86, 4.62, -4.85], 0.84, "team", 18, bevel=0.06)
    for x in (-0.65, 0.65):
        with m.baked():
            m.tube([x - 0.02, 4.62, -4.85], [x + 0.02, 4.62, -4.85], 0.852, "seam", 40)
        for q in np.linspace(-1.5, 1.5, 15):
            w = np.array([0, np.cos(q), np.sin(q)])
            m.bolts([[x + e, 4.62, -4.85] + w * 0.84 for e in (-0.10, 0.10)], w, 0.032)
    for _ in m.both("end of the boiler"):
        for q in np.arange(12) * TURN / 12:
            m.bolts([[1.86, 4.62 + 0.70 * np.sin(q), -4.85 + 0.70 * np.cos(q)]], [1, 0, 0], 0.036)
        with m.baked():
            m.tube([1.855, 4.62, -4.85], [1.885, 4.62, -4.85], 0.40, "iron", 32)
        with m.only(0, 1):    # a gauge, and a pipe down to the house
            m.tube([1.84, 4.62, -4.85], [1.94, 4.62, -4.85], 0.20, "gilt", 9)
            m.disc([1.945, 4.62, -4.85], [1, 0, 0], 0.15, "lantern", 9)
    for x in (-1.30, 0, 1.30):
        with m.only(0, 2), m.same("hoop"):
            m.tube([x - 0.12, 4.62, -4.85], [x + 0.12, 4.62, -4.85], 0.885, "gilt", 18)
    m.box([0, 3.75, -6.88], [1.9, 0.76, 0.14], "iron", bottom=True, bevel=0.03)
    for x in (-0.46, 0.46):
        with m.same("furnace door"):
            m.face([[x + 0.36, 3.50, -6.96], [x - 0.36, 3.50, -6.96], [x - 0.36, 4.02, -6.96], [x + 0.36, 4.02, -6.96]], "ember")
    for side in (-1, 1):
        x, zz = side * 1.15, -6.15
        with m.only(0, 2), m.same("chimney"):
            m.lathe([x, 0, zz], [(0.68, 4.20), (0.68, 4.50), (0.54, 4.56), (0.50, 5.80), (0.68, 5.88), (0.68, 6.42), (0.50, 6.42)], ["lowsteel", "lowsteel", "brick", "iron", "iron", "iron"], 14)
            so.fire(m, x, 6.40, zz, 0.51, 14)
        with m.only(3):
            m.lathe([x, 0, zz], [(0.60, 4.20), (0.62, 6.42)], "brick", 8)
            so.fire(m, x, 6.40, zz, 0.60, 8)
    parts.aerial(m, 1.35, 5.1, 2.5, 1.2)
    bastion_gear(m)
    return m


def bastion_gear(m):
    """A castle that travels: flowers in its windows, a cock of brass that shows the wind, wood for the furnace, washing between the chimneys."""
    fort = 3.62
    for s in (1, -1):
        out = [s, 0, 0]
        for z in (4.75, -4.75):
            m.sign("number", [s * 3.660, 2.12, z], out, 0.58), m.sign("tally" if z > 0 else "chalk", [s * 3.660, 1.96, z + 1.42], out, 0.38), m.sign("joke" if z * s > 0 else "hands", [s * 3.660, 1.96, z - 1.42], out, 0.40)
            for q in (-0.78, 0.78):
                g.rung(m, [s * 3.602, 1.80, z + q], out, wide=0.24, out=0.15), m.sign("drips", [s * 3.605, 2.36, z + q], out, 0.36)
            m.tread([s * 3.6, 1.7, z], 0.9, 0.55), m.tread([s * 2.75, 2.86, z + 0.7], 0.7, 0.6), m.tread([s * 2.75, 2.86, z - 0.7], 0.7, 0.6)
            for q in (-1.5, 1.5):
                g.eye(m, [s * 3.38, 2.862, z + q], UP, (0, 0, 1), 0.12, 0.04)
        # The great sign of the country beside the portholes, the number on the folded wall.
        for z, name in ((2.05, "habit"), (-2.05, "habit"), (0.68, "patch")):
            m.sign(name, [s * 2.957, 2.80, z], out, 0.56 if name == "habit" else 0.40)
        m.sign("bar", [s * 2.957, 2.28, 0.0], out, 0.26)
        for z in (1.35, 0.0, -1.35):
            m.sign("drips", [s * 2.957, 2.56, z], out, 0.36)
        m.place(s * 2.62, 3.30, 0)
        c, k = np.cos(0.16), np.sin(0.16) * s
        m.way = m.way @ np.array([[c, -k, 0], [k, c, 0], [0, 0, 1]])
        m.sign("number", [s * 0.183, 0.74, -1.82], out, 0.90, on="team"), m.sign("joke" if s > 0 else "tally", [s * 0.183, 0.74, -0.48], out, 0.80, on="team"), m.tread([s * 0.18, 1.3, -1.2], 0.8, 0.4)
        m.place()
        # Boxes of flowers below two windows, a lantern on a hook.
        for n in (0, 1, 2):
            t = (n + 0.5) * TURN / 8 * s
            m.place(0, 0, fort, t)
            with g.near(m):
                m.box([0, 3.90, 2.17], [0.62, 0.13, 0.17], "wood", bottom=True, bevel=0.012)
                for k in range(6):
                    m.lathe([-0.25 + 0.10 * k, 3.97 + 0.02 * (k % 2), 2.17 + 0.025 * (-1) ** k], [(0.02, 0), (0.055, 0.03), (0.03, 0.08)], ("green", "red", "green", "hazard", "green", "red")[k], 6, cap="red" if k % 2 else "green")
            m.place()
        # Along the edge of the deck behind: a rail, with loops of rope.
        with m.only(0, 1), m.thin():
            m.hose([[s * 2.72, 3.30, -3.9], [s * 2.72, 3.92, -3.9], [s * 2.46, 3.92, -6.4], [s * 2.46, 3.30, -6.4]], 0.028, "gun", 5), m.tube([s * 2.72, 3.62, -3.9], [s * 2.46, 3.62, -6.4], 0.018, "gun", 5)
        m.tread([s * 1.9, 3.3, -4.6], 0.7, 0.6), m.tread([s * 2.4, 3.3, 2.2], 0.6, 0.6)
    # On the roofs of the tracks: firewood in stacks, coal in a box, cans, a spare wheel, a net.
    for r in range(3):
        for k in range(4 - r):
            g.beam(m, [2.36 + 0.29 * k + 0.145 * r, 3.0 + 0.25 * r, -3.20], [2.36 + 0.29 * k + 0.145 * r, 3.0 + 0.25 * r, -4.32], 0.14, 0, "firewood")
    with m.only(0, 2):
        m.box([-2.80, 3.02, -3.78], [1.10, 0.32, 1.00], "iron", bevel=0.03)
    with g.near(m):
        rng = np.random.default_rng(5)
        for k in range(26):
            m.box([-2.80 + rng.uniform(-0.45, 0.45), 3.20 + rng.uniform(0, 0.09), -3.78 + rng.uniform(-0.42, 0.42)], [0.18, 0.15, 0.17], "black", bevel=0.03)
    g.shovel(m, [-2.10, 2.865, -4.30], [-2.10, 2.865, -3.10], UP), g.shovel(m, [-3.46, 2.865, -4.30], [-3.46, 2.865, -3.20], UP, "bar")
    for k in range(5):
        g.jerry(m, 2.35 + 0.21 * k, 2.862, 5.95, np.pi / 2, "iron" if k % 2 else "bone")
    g.spare_wheel(m, [-2.75, 2.87, 5.60], UP, 0.48, 0.24, "forged", "bastion spare", 14), g.net(m, 2.78, 2.862, 3.60, 1.3, 0.50, 0.30, 0, "bastion net", 17), g.net(m, -2.78, 2.862, 3.55, 1.1, 0.46, 0.28, 0, "bastion net 2", 18)
    # The cock on the top of the fort, and washing between the chimneys.
    with m.only(0, 1):
        m.tube([0, 6.28, fort], [0, 6.80, fort], 0.028, "gilt", 6), m.lathe([0, 6.52, fort], [(0.03, 0), (0.09, 0.07), (0.03, 0.14)], "gilt", 8)    # no arms on the pole: with them it is a cross
        bird = [[-0.03, 6.78, fort + 0.16], [-0.03, 6.80, fort - 0.20], [-0.03, 7.24, fort - 0.52], [-0.03, 7.06, fort - 0.17], [-0.03, 7.10, fort + 0.13], [-0.03, 7.42, fort + 0.27], [-0.03, 7.20, fort + 0.46], [-0.03, 6.98, fort + 0.34]]
        other = [[0.03, y, z] for _, y, z in bird]
        m.solid([bird, other[::-1]] + [[bird[(k + 1) % 8], bird[k], other[k], other[(k + 1) % 8]] for k in range(8)], "gilt")
    with m.only(0, 0):
        m.hose([[-0.62, 5.52, -6.15], [0.0, 5.40, -6.15], [0.62, 5.52, -6.15]], 0.010, "rope", 4)
    with g.near(m):
        for x, wide, high, stuff in ((-0.38, 0.30, 0.36, "bone"), (0.0, 0.26, 0.46, "team"), (0.36, 0.28, 0.30, "canvas")):
            q = [[x - wide / 2, 5.42 - high, -6.16], [x + wide / 2, 5.42 - high, -6.16], [x + wide / 2, 5.42, -6.16], [x - wide / 2, 5.42, -6.16]]
            g.cloth(m, q, stuff)
    stern = [[1.92, 2.12, -7.2], [-1.92, 2.12, -7.2], [-1.92, 3.22, -7.2], [1.92, 3.22, -7.2]]
    m.sign("number", d.on(stern, 0.20, 0.68, 0.006), [0, 0, -1], 0.56), m.sign("tow", d.on(stern, 0.80, 0.68, 0.006), [0, 0, -1], 0.42)
    m.sign("oil", [1.5, 3.305, 0.6], UP, 0.56, (0, 0, 1))


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(gold_crawler=gold_crawler, static=static, coil_crawler=coil_crawler, colossus=colossus, magnet_crane=magnet_crane, crawling_bastion=crawling_bastion).items()}
