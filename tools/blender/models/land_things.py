"""Small things of the fields, ways, yards and shores, for every coast. All of them share one pair of pictures. See docs/rich-land.md."""
import numpy as np

import land as l
from land import Land
from make_models import noise, smooth


def fence(m):
    l.fence(m, (-2, 0), (2, 0), 1.15)


def gate(m):
    for x in (-1.9, 1.9):
        m.box([x, 0.6, 0], [0.24, 1.7, 0.24], "grey_wood")
    with m.moved(-1.85, 0, -0.9):
        for k in range(4):
            m.box([1.7, 0.3 + 0.28 * k, 0], [3.3, 0.12, 0.07], "plank_white")
        with m.only(0, 2):
            m.solid([[[0.1, 0.25, 0.06], [0.3, 0.25, 0.06], [3.3, 1.12, 0.06], [3.1, 1.12, 0.06]]], "plank_white")


def wall(m):
    """Stones without mortar: a crooked back and a row of stones on edge."""
    rows = []
    for x, h, w in ((-2.05, 1.0, 0.36), (-1.0, 1.12, 0.40), (0.1, 1.02, 0.37), (1.1, 1.14, 0.41), (2.05, 1.0, 0.36)):
        rows.append([[x, -0.8, w + 0.1], [x, h * 0.9, w * 0.72], [x, h, 0], [x, h * 0.9, -w * 0.72], [x, -0.8, -w - 0.1]])
    m.sheet(np.array(rows)[::-1], "drywall", crease=20)
    for n in (0, -1):
        m.face(rows[n][::-1] if n else rows[n], "drywall")


def hedge(m, seed=1):
    """A hedge that nobody has cut for some years: humps, holes and a thin foot."""
    dice = np.random.default_rng(seed)
    xs = np.linspace(-2.25, 2.25, 9)
    rows = []
    for n, x in enumerate(xs):
        end = 0.72 if n in (0, 8) else 1.0
        h, w = dice.uniform(1.25, 2.05) * end, dice.uniform(0.62, 1.05) * end
        row = []
        for a, b in ((-0.62, -0.4), (-0.95, 0.30), (-0.86, 0.66), (-0.42, 0.93), (0, 1.0), (0.46, 0.90), (0.88, 0.62), (0.95, 0.28), (0.62, -0.4)):
            row.append([x + dice.uniform(-0.16, 0.16) * (0 < n < 8), h * b * (1 if b < 0.2 else dice.uniform(0.84, 1.12)), -w * a * dice.uniform(0.80, 1.16)])
        rows.append(row)
    m.sheet(np.array(rows)[::-1], "hedging", crease=80)
    for n in (0, -1):
        m.face(rows[n][::-1] if n else rows[n], "hedging")


def hedge_b(m):
    hedge(m, 5)


def bale(m, x=0.0, z=0.0, y=0.0, angle=0.0):
    with m.moved(x, z, angle, y), m.same("bale"):
        ring = lambda k: [[k, 0.74 + 0.74 * np.cos(a), 0.74 * np.sin(a)] for a in np.linspace(0, 2 * np.pi, 12, endpoint=False)]
        m.loft([ring(-0.66), ring(0.66)], "hay", ends="hay_end", crease=40)


def bales(m):
    bale(m, -0.2, -0.76), bale(m, 0.0, 0.76), bale(m, -0.05, 0, 1.26), bale(m, 1.9, 1.3, 0, 1.2)


def haycock(m):
    m.lathe([0, 0, 0], [(1.15, -0.1), (1.32, 0.35), (1.05, 1.0), (0.5, 1.6), (0.05, 1.85)], "hay", 10)


def haystack(m):
    m.lathe([0, 0, 0], [(1.7, -0.1), (2.0, 0.8), (2.15, 1.9), (1.5, 2.9), (0.55, 3.8), (0.1, 4.1)], "hay_green", 12)
    m.tube([0, 3.6, 0], [0.05, 4.9, 0], 0.07, "timber", 5)
    m.solid([[[-0.8, 0, 2.05], [-0.68, 0, 2.05], [-0.68, 3.2, 1.35], [-0.8, 3.2, 1.35]], [[-0.3, 0, 2.05], [-0.18, 0, 2.05], [-0.18, 3.2, 1.35], [-0.3, 3.2, 1.35]]], "grey_wood")


def stook(m):
    """Sheaves of corn that lean against each other."""
    for k in range(5):
        a = k * 2 * np.pi / 5
        with m.moved(0.34 * np.cos(a), 0.34 * np.sin(a)), m.same("sheaf"):
            m.lathe([0, 0, 0], [(0.26, -0.05), (0.15, 0.62), (0.32, 1.25), (0.05, 1.4)], "hay", 6)


def cart(m, load=True):
    m.box([0, 0.98, 0], [1.6, 0.14, 2.9], "plank")
    for x in (-0.82, 0.82):
        m.box([x, 1.3, 0], [0.08, 0.55, 2.9], "plank_green")
        with m.same("wheel"):
            m.tube([x * 1.22 - 0.05, 0.66, 0.2], [x * 1.22 + 0.05, 0.66, 0.2], 0.66, "timber", 12)
    for x in (-0.55, 0.55):
        m.solid([[[x - 0.05, 0.98, 1.4], [x + 0.05, 0.98, 1.4], [x + 0.05, 0.35, 3.6], [x - 0.05, 0.35, 3.6]], [[x - 0.05, 0.88, 1.4], [x - 0.05, 0.98, 1.4], [x - 0.05, 0.35, 3.6], [x - 0.05, 0.25, 3.6]], [[x + 0.05, 0.98, 1.4], [x + 0.05, 0.88, 1.4], [x + 0.05, 0.25, 3.6], [x + 0.05, 0.35, 3.6]]], "timber")
    if load:
        m.box([0, 1.75, 0], [1.75, 1.35, 3.0], "hay", taper=(0.75, 0.8), bevel=0.12)


def scarecrow(m):
    m.box([0, 1.0, 0], [0.1, 2.1, 0.1], "timber"), m.box([0, 1.55, 0], [1.7, 0.09, 0.09], "timber")
    m.box([0, 1.3, 0], [0.62, 0.85, 0.3], "sail", taper=(0.8, 0.8)), m.box([0, 1.55, 0], [1.4, 0.24, 0.2], "sail")
    m.lathe([0, 1.85, 0], [(0.16, 0), (0.19, 0.18), (0.42, 0.24), (0.2, 0.3), (0.14, 0.5)], ["hay", "wicker", "wicker", "wicker"], 8, cap="wicker")


def trough(m):
    m.box([0, 0.35, 0], [2.4, 0.75, 0.9], "drywall"), m.face([[-1.05, 0.74, 0.3], [1.05, 0.74, 0.3], [1.05, 0.74, -0.3], [-1.05, 0.74, -0.3]], "lead")
    m.box([1.4, 0.6, 0], [0.18, 1.7, 0.18], "iron_dark"), m.box([1.2, 1.3, 0], [0.5, 0.1, 0.1], "iron_dark")


def hives(m):
    for x in (-1.1, 0, 1.1):
        paint = "paint_white" if x else "paint_yellow"
        m.box([x, 0.65, 0], [0.7, 0.8, 0.7], paint), m.box([x, 1.1, 0], [0.86, 0.12, 0.86], "lead"), m.box([x, 0.12, 0], [0.8, 0.26, 0.8], "grey_wood")


def pole(m):
    m.tube([0, -0.5, 0], [0, 7.6, 0], 0.16, "timber", 6, thin=0.11)
    m.box([0, 7.0, 0], [2.3, 0.14, 0.14], "timber"), m.box([0, 6.4, 0], [1.6, 0.12, 0.12], "timber")
    with m.only(0, 1):
        for x in (-1.0, -0.6, 0.6, 1.0):
            m.tube([x, 7.06, 0], [x, 7.32, 0], 0.07, "paint_white", 5)


def signpost(m):
    m.box([0, 1.3, 0], [0.16, 2.8, 0.16], "paint_white")
    for y, a, s in ((2.45, 0.2, 1), (2.1, 1.7, -1), (1.75, -0.5, -1)):
        with m.moved(angle=a):
            m.solid([[[0.08 * s, y - 0.15, 0.06], [1.2 * s, y - 0.15, 0.06], [1.42 * s, y, 0.06], [1.2 * s, y + 0.15, 0.06], [0.08 * s, y + 0.15, 0.06]][::s], [[0.08 * s, y - 0.15, -0.02], [0.08 * s, y + 0.15, -0.02], [1.2 * s, y + 0.15, -0.02], [1.42 * s, y, -0.02], [1.2 * s, y - 0.15, -0.02]][::s]], "paint_white")


def milestone(m):
    m.box([0, 0.35, 0], [0.55, 1.2, 0.32], "quoin", taper=(0.8, 0.9), bevel=0.04)
    m.box([0, 1.0, 0], [0.44, 0.2, 0.29], "paint_white")


def cairn(m):
    for y, r in ((0, 0.95), (0.42, 0.72), (0.8, 0.52), (1.12, 0.36), (1.4, 0.2)):
        m.lathe([0.05 * np.sin(y * 9), y, 0.05 * np.cos(y * 7)], [(r * 0.8, -0.05), (r, 0.18), (r * 0.7, 0.42)], "pebble", 7, cap="pebble")


def bench(m):
    m.box([0, 0.46, 0], [1.9, 0.1, 0.5], "grey_wood"), m.box([0, 0.85, -0.25], [1.9, 0.45, 0.08], "grey_wood")
    for x in (-0.75, 0.75):
        m.box([x, 0.2, 0], [0.12, 0.5, 0.45], "iron_dark")


def crates(m):
    for x, z, y, s, p, a in ((-0.7, 0, 0, 0.95, "plank", 0.1), (0.45, 0.1, 0, 0.95, "plank_blue", -0.15), (-0.1, 0, 0.76, 0.8, "plank", 0.4), (0.3, 1.1, 0, 0.7, "plank", 0.7)):
        l.crate(m, x, z, s, a, y, p)
    l.barrel(m, -0.8, 1.05, paint="tar"), l.barrel(m, 1.35, -0.4)


def netrack(m):
    """Nets that hang to dry over a rail."""
    for x in (-2.4, 0, 2.4):
        m.box([x, 0.95, 0], [0.13, 2.2, 0.13], "grey_wood")
    m.tube([-2.7, 2.0, 0], [2.7, 2.0, 0], 0.07, "grey_wood", 5)
    for s in (1, -1):
        p = np.array([[[x, 0.25 + 0.2 * np.sin(x * 2.1), s * (0.55 + 0.12 * np.sin(x * 3))], [x, 1.2, s * 0.24], [x, 2.09, 0]] for x in np.linspace(-2.45, 2.45, 7)]).transpose(1, 0, 2)
        m.sheet(p if s > 0 else p[:, ::-1], "net_green" if s > 0 else "net_rust")


def nets(m):
    m.lathe([0, 0, 0], [(1.1, -0.1), (1.15, 0.25), (0.7, 0.62), (0.05, 0.78)], "net_green", 9)
    m.lathe([1.3, 0, 0.7], [(0.75, -0.1), (0.72, 0.25), (0.3, 0.5), (0.02, 0.52)], "net_rust", 8)
    for x, z in ((-0.2, 1.1), (0.4, 1.25), (1.0, -0.6), (-1.0, 0.7)):
        with m.same("float"):
            m.lathe([x, 0.05, z], [(0.02, 0), (0.19, 0.12), (0.19, 0.24), (0.02, 0.36)], "paint_yellow", 6)


def pots(m):
    for n, (x, y, z) in enumerate(((-0.8, 0, 0), (0, 0, 0.05), (0.8, 0, 0), (-0.4, 0.62, 0), (0.42, 0.62, 0.05), (1.6, 0, 0.6))):
        with m.moved(x, z, y=y), m.same("pot"):
            ring = lambda k: [[0.34 * np.cos(a), 0.62 * max(0.0, np.sin(a)) ** 0.8, k] for a in np.linspace(0, np.pi, 6)]
            m.sheet([ring(0.5)[::-1], ring(-0.5)[::-1]][::-1], "wicker")
            m.face(ring(0.5), "net_green"), m.face(ring(-0.5)[::-1], "net_green")


def shell(m, long, wide, high, out, inside, over=False):
    """An open boat, or one that lies on its face."""
    t = np.linspace(-1, 1, 8)
    rows = []
    for k in t:
        w = wide / 2 * (1 - 0.92 * max(0, k) ** 2.4) * (1 - 0.30 * max(0, -k) ** 3)
        top = high * (1 + 0.38 * max(0, k) ** 2 + 0.12 * k * k)
        rows.append([[w * a, top * b if b else 0.04 + 0.5 * high * max(0, k) ** 3, long / 2 * k] for a, b in ((-1, 1), (-0.86, 0.45), (-0.45, 0.10), (0, 0), (0.45, 0.10), (0.86, 0.45), (1, 1))])
    rows = np.array(rows)
    if over:
        rows[:, :, 1] = high * 1.05 - rows[:, :, 1] * 0.96
        m.sheet(rows[:, ::-1], out, crease=60)
        m.face(rows[0], out)
        m.tube([0, high * 1.05, -long / 2], [0, high * 0.9, long * 0.36], 0.06, "timber", 4)
        return
    m.sheet(rows, out, crease=60)
    m.face(rows[0][::-1], out)
    inner = rows * [0.90, 1, 0.96] + [0, 0.10, 0]
    m.sheet(inner[:, ::-1], inside, crease=60)
    m.face(inner[0], inside)
    for s in (0, -1):    # the rim
        a, b = rows[:, s], inner[:, s]
        m.sheet([b, a] if s else [a, b], "timber")
    for k in (-0.55, -0.05, 0.42):
        n = (k + 1) / 2 * 7
        w = np.interp(n, range(8), rows[:, -1, 0]) * 0.92
        m.box([0, high * 0.72, long / 2 * k], [2 * w, 0.07, 0.3], "grey_wood", bottom=True)


def boat(m):
    shell(m, 4.6, 1.75, 0.78, "clap_white", "boat_in")
    with m.only(0, 2):
        m.tube([-0.35, 0.72, -1.6], [-0.2, 0.86, 1.4], 0.04, "cut_wood", 4), m.tube([0.35, 0.72, -1.5], [0.25, 0.86, 1.5], 0.04, "cut_wood", 4)


def boat_blue(m):
    shell(m, 5.4, 2.0, 0.92, "plank_blue", "boat_in")
    m.box([0, 0.62, -1.7], [1.2, 0.5, 0.9], "net_rust", taper=(0.7, 0.7))


def boat_over(m):
    shell(m, 4.4, 1.7, 0.74, "hull_brown", "plank", True)
    m.box([0, 0.1, -1.3], [2.0, 0.22, 0.2], "timber"), m.box([0, 0.1, 1.0], [1.8, 0.22, 0.2], "timber")


def ribs(m):
    """What is left of an old ship: the keel and its ribs in the sand."""
    m.box([0, 0.1, 0], [0.32, 0.5, 7.2], "timber")
    for n, z in enumerate(np.linspace(-3.0, 3.0, 7)):
        for s in (-1, 1):
            tall = (1.5, 2.1, 1.0, 2.3, 1.8, 0.7, 1.6)[(n + (s > 0) * 3) % 7]
            w = 1.6 * (1 - 0.35 * abs(z / 3.4) ** 2)
            m.hose([[0.1 * s, 0.1, z], [s * w * 0.75, 0.35, z], [s * w, 0.35 + tall * 0.5, z], [s * w * 1.02, 0.3 + tall, z + 0.1]], 0.12, "timber", 4)
    m.solid([[[-1.64, 0.7, -2.6], [-1.64, 0.7, 0.4], [-1.64, 1.1, 0.4], [-1.64, 1.1, -2.6]][::-1], [[-1.5, 0.7, -2.6], [-1.5, 0.7, 0.4], [-1.5, 1.1, 0.4], [-1.5, 1.1, -2.6]]], "tar")


def stakes(m):
    for n, x in enumerate(np.linspace(-2.8, 2.8, 8)):
        h = (1.3, 1.6, 1.0, 1.5, 0.7, 1.7, 1.2, 1.4)[n]
        with m.moved(x, 0.12 * np.sin(n * 2.4)):
            m.tube([0, -0.7, 0], [0.06 * np.sin(n * 5), h, 0.05], 0.13, "timber", 5, thin=0.10)
    m.lathe([-1.2, 0, 0.1], [(0.5, -0.1), (0.42, 0.12), (0.05, 0.25)], "weed", 7), m.lathe([1.9, 0, 0.0], [(0.42, -0.1), (0.35, 0.12), (0.05, 0.22)], "weed", 7)


def drift(m):
    m.hose([[-2.2, 0.15, 0.2], [-0.8, 0.22, 0], [0.7, 0.2, 0.15], [2.1, 0.42, -0.2]], 0.2, "grey_wood", 6)
    m.tube([0.6, 0.2, 0.1], [1.3, 0.75, 0.9], 0.09, "grey_wood", 4), m.tube([-1.0, 0.2, 0], [-1.5, 0.6, -0.7], 0.08, "grey_wood", 4)
    m.lathe([-0.4, 0, 0.5], [(0.8, -0.1), (0.7, 0.1), (0.05, 0.2)], "weed", 8), m.lathe([1.2, 0, -0.5], [(0.6, -0.1), (0.5, 0.1), (0.05, 0.16)], "weed", 7)


def trunk(m):
    """A tree that a storm threw over, its roots in the air."""
    m.hose([[-3.0, 0.45, 0], [-1.0, 0.42, 0.1], [1.2, 0.34, 0], [3.2, 0.3, 0.3]], 0.34, "bark", 7)
    m.tube([0.4, 0.4, 0], [1.6, 1.1, 1.1], 0.13, "bark", 5, thin=0.05), m.tube([1.5, 0.35, 0], [2.6, 0.9, -1.0], 0.11, "bark", 5, thin=0.04)
    m.tube([-3.0, 0.45, 0], [-3.5, 0.5, 0], 1.0, "earth", 8, thin=0.75)
    for a in np.linspace(0, 5.3, 6):
        m.tube([-3.4, 0.5, 0], [-3.8, 0.5 + 1.25 * np.sin(a), 1.25 * np.cos(a)], 0.09, "bark", 4, thin=0.03)


def stump(m):
    m.lathe([0, 0, 0], [(0.62, -0.2), (0.42, 0.15), (0.38, 0.55)], "bark", 8, cap="cut_wood")
    m.lathe([1.1, 0, 0.6], [(0.45, -0.2), (0.30, 0.12), (0.27, 0.4)], "bark", 7, cap="cut_wood")


def logs(m):
    for y, xs in ((0.3, (-0.9, -0.3, 0.3, 0.9)), (0.82, (-0.6, 0.0, 0.6)), (1.34, (-0.3, 0.3))):
        for x in xs:
            with m.same("log"):
                ring = lambda k: [[x + 0.3 * np.cos(a), y + 0.3 * np.sin(a), k] for a in np.linspace(0, 2 * np.pi, 8, endpoint=False)]
                m.loft([ring(-2.2), ring(2.2)], "bark", ends="cut_wood", crease=60)


def coop(m):
    m.box([0, 0.35, 0], [1.6, 0.12, 1.4], "timber")
    with m.moved():
        l.hull(m, 1.6, 1.4, 1.3, 1.95, "plank_green", low=0.4)
        l.roof(m, 1.6, 1.4, 1.3, 1.95, "shingle", 0.15, 0.08, cap=None)
    m.solid([[[-0.25, 0.4, 0.72], [0.25, 0.4, 0.72], [0.25, 0.0, 1.7], [-0.25, 0.0, 1.7]][::-1]], "grey_wood")
    m.box([1.9, 0.5, 0], [1.9, 1.0, 1.4], "net_green")


def outhouse(m):
    m.box([0, 1.0, 0], [1.25, 2.4, 1.25], "tar"), m.box([0, 2.32, 0], [1.6, 0.12, 1.7], "iron_grey")
    m.face([[-0.4, 0.1, 0.65], [0.4, 0.1, 0.65], [0.4, 1.95, 0.65], [-0.4, 1.95, 0.65]], "door_wood")


def garden(m):
    """Beds of vegetables behind a low fence, and a butt for the rain."""
    for n, (x, paint, r, h) in enumerate(((-2.3, "leaves", 0.30, 0.34), (-1.2, "hay_green", 0.16, 0.7), (-0.1, "leaves", 0.34, 0.30), (1.0, "leaves", 0.2, 0.62), (2.1, "blossom", 0.26, 0.42))):
        m.box([x, 0.02, 0], [0.8, 0.26, 4.4], "earth", taper=(0.7, 0.97))
        for k in range(6):
            with m.same(f"plant {paint}{r}"):
                m.lathe([x, 0.12, -1.85 + 0.74 * k], [(r * 0.7, 0), (r, h * 0.5), (0.03, h)], paint, 5)


def beans(m):
    """Poles with beans, and rows of cabbage."""
    for x in (-1.4, 0.2):
        for k in range(5):
            z = -1.9 + 0.95 * k
            with m.same("bean"):
                m.lathe([x, 0, z], [(0.40, 0), (0.30, 1.0), (0.08, 2.0)], "leaves", 5)
        m.tube([x, 1.95, -2.1], [x, 1.95, 2.1], 0.04, "grey_wood", 4)
    for x in (1.5, 2.2):
        for k in range(6):
            with m.same("cabbage"):
                m.lathe([x, 0, -1.9 + 0.76 * k], [(0.20, 0), (0.32, 0.18), (0.05, 0.36)], "leaves", 6)


def glasshouse(m):
    l.hull(m, 4.4, 2.6, 1.5, 2.5, "drywall", low=-0.6)
    for s in (1, -1):
        m.face([[-s * 2.25, 1.45, s * 1.36], [s * 2.25, 1.45, s * 1.36], [s * 2.25, 2.56, 0], [-s * 2.25, 2.56, 0]], "pane_tall")


def footbridge(m):
    """Boards over a ditch."""
    rows = [[-2.6, 0.25], [-1.0, 0.62], [1.0, 0.62], [2.6, 0.25]]
    for (a, h), (b, k) in zip(rows[:-1], rows[1:]):
        m.solid([[[a, h, 0.8], [b, k, 0.8], [b, k, -0.8], [a, h, -0.8]], [[a, h - 0.22, 0.8], [b, k - 0.22, 0.8], [b, k, 0.8], [a, h, 0.8]], [[b, k - 0.22, -0.8], [a, h - 0.22, -0.8], [a, h, -0.8], [b, k, -0.8]]], "grey_wood")
        for z in (-0.78, 0.78):
            m.solid([[[a, h + 0.75, z + 0.04], [b, k + 0.75, z + 0.04], [b, k + 0.87, z + 0.04], [a, h + 0.87, z + 0.04]], [[b, k + 0.75, z - 0.04], [a, h + 0.75, z - 0.04], [a, h + 0.87, z - 0.04], [b, k + 0.87, z - 0.04]], [[a, h + 0.87, z + 0.04], [b, k + 0.87, z + 0.04], [b, k + 0.87, z - 0.04], [a, h + 0.87, z - 0.04]]], "grey_wood")
    for a, h in rows:
        for z in (-0.78, 0.78):
            m.box([a, h + 0.3, z], [0.12, 1.2, 0.12], "grey_wood")


def hedgehog(m):
    """An obstacle of an older war, red with rust."""
    for a, b in (((-1, 0, -0.75), (1, 1.75, 0.75)), ((1, 0, -0.75), (-1, 1.75, 0.75)), ((0, 0.05, 1.15), (0, 1.7, -1.15))):
        m.tube(a, b, 0.15, "rusted", 4, False)


def pillbox(m):
    """A small bunker that has sunk into the ground."""
    m.slab([(2.6, 1.6), (2.6, -1.6), (1.5, -2.4), (-1.5, -2.4), (-2.6, -1.6), (-2.6, 1.6), (-1.5, 2.4), (1.5, 2.4)], -1.2, 1.5, "drywall")
    m.slab([(2.95, 1.8), (2.95, -1.8), (1.7, -2.75), (-1.7, -2.75), (-2.95, -1.8), (-2.95, 1.8), (-1.7, 2.75), (1.7, 2.75)], 1.5, 2.0, "drywall", top="moss")
    m.face([[-1.2, 0.85, 2.42], [1.2, 0.85, 2.42], [1.2, 1.25, 2.42], [-1.2, 1.25, 2.42]], "soot")
    m.lathe([-1.0, 1.9, 0.6], [(0.75, 0), (0.6, 0.35), (0.05, 0.5)], "leaves", 7)


def oldgun(m):
    """A gun that nobody took home."""
    for x in (-0.95, 0.95):
        m.tube([x - 0.09, 0.55, 0], [x + 0.09, 0.55, 0], 0.66, "rusted", 10)
    m.solid([[[-1.15, 0.35, 0.35], [1.15, 0.35, 0.35], [1.0, 1.55, 0.15], [-1.0, 1.55, 0.15]], [[1.15, 0.35, 0.30], [-1.15, 0.35, 0.30], [-1.0, 1.55, 0.10], [1.0, 1.55, 0.10]]], "rusted")
    m.tube([0, 1.0, -0.7], [0, 1.25, 2.6], 0.12, "rusted", 6), m.box([0, 0.95, -0.4], [0.4, 0.4, 1.2], "rusted")
    for s in (-1, 1):
        m.tube([s * 0.3, 0.6, -0.3], [s * 0.9, 0.05, -2.6], 0.1, "rusted", 4)
    m.lathe([-1.2, 0, -0.9], [(0.7, 0), (0.5, 0.5), (0.05, 0.8)], "leaves", 7)


def chapel(m):
    """A small house at a crossing, open to the way, with a bench in it."""
    l.hull(m, 2.6, 3.0, 2.3, 3.6, "lime_white", low=-0.8)
    l.roof(m, 2.6, 3.0, 2.3, 3.6, "slate", 0.25, 0.14)
    m.face([[-0.75, 0.15, 1.53], [0.75, 0.15, 1.53], [0.75, 1.8, 1.53], [0, 2.25, 1.53], [-0.75, 1.8, 1.53]], "soot")
    m.box([0, 0.0, 1.9], [2.2, 0.3, 0.9], "quoin")
    m.box([-1.0, 4.0, 0], [0.5, 0.9, 0.5], "lime_white")


def stones(m):
    for x, z, r, h in ((0, 0, 0.75, 0.7), (1.1, 0.5, 0.45, 0.4), (-0.9, 0.7, 0.38, 0.32), (0.3, -1.0, 0.5, 0.38)):
        m.lathe([x, 0, z], [(r, -0.2), (r * 0.95, h * 0.45), (r * 0.5, h), (0.02, h * 1.05)], "pebble", 6)


def ferns(m):
    for x, z, s in ((0, 0, 1.0), (1.2, 0.6, 0.75), (-1.0, 0.8, 0.8), (0.2, -1.2, 0.65)):
        for k in range(7):
            a = k * 2 * np.pi / 7 + x
            d, e = np.array([np.cos(a), 0, np.sin(a)]), np.array([-np.sin(a), 0, np.cos(a)]) * 0.17 * s
            o = np.array([x, 0, z])
            p = [o, o + d * 0.55 * s + [0, 0.62 * s, 0], o + d * 1.05 * s + [0, 0.42 * s, 0]]
            m.solid([[p[0] - e * 0.3, p[1] - e, p[1] + e, p[0] + e * 0.3], [p[1] - e, p[2], p[1] + e]], "leaves")


def caps(m):
    """Mushrooms around a stone."""
    for k in range(8):
        a = k * 0.8
        with m.moved(0.9 * np.cos(a) + 0.1 * k, 0.8 * np.sin(a)), m.same("cap"):
            m.lathe([0, 0, 0], [(0.06, 0), (0.05, 0.22), (0.19, 0.20), (0.12, 0.33), (0.01, 0.37)], ["paint_white", "paint_white", "sail", "sail"], 6)
    m.lathe([0.2, 0, 0], [(0.5, -0.1), (0.42, 0.22), (0.05, 0.38)], "pebble", 6)


def stall(m):
    """A stall of the market, with its goods."""
    m.box([0, 0.5, 0], [2.6, 1.0, 1.2], "plank"), m.box([-0.65, 1.1, 0], [1.1, 0.25, 1.0], "apples"), m.box([0.65, 1.1, 0], [1.1, 0.25, 1.0], "leaves")
    for x in (-1.3, 1.3):
        m.box([x, 1.2, 0.75], [0.09, 2.5, 0.09], "timber"), m.box([x, 1.35, -0.75], [0.09, 2.8, 0.09], "timber")
    m.solid([[[-1.5, 2.35, 1.15], [1.5, 2.35, 1.15], [1.5, 2.95, -0.95], [-1.5, 2.95, -0.95]], [[-1.5, 2.1, 1.16], [1.5, 2.1, 1.16], [1.5, 2.35, 1.15], [-1.5, 2.35, 1.15]], [[1.5, 2.33, 1.15], [-1.5, 2.33, 1.15], [-1.5, 2.93, -0.95], [1.5, 2.93, -0.95]]], "cloth_red")


def stall_blue(m):
    m.box([0, 0.5, 0], [2.6, 1.0, 1.2], "plank_blue"), m.box([0, 1.08, 0], [2.4, 0.2, 1.0], "wicker")
    with m.only(0, 2):
        for k in range(4):
            m.box([-0.85 + 0.56 * k, 1.22, 0], [0.45, 0.14, 0.8], "hay" if k % 2 else "apples")
    for x in (-1.3, 1.3):
        m.box([x, 1.2, 0.75], [0.09, 2.5, 0.09], "timber"), m.box([x, 1.35, -0.75], [0.09, 2.8, 0.09], "timber")
    m.solid([[[-1.5, 2.35, 1.15], [1.5, 2.35, 1.15], [1.5, 2.95, -0.95], [-1.5, 2.95, -0.95]], [[-1.5, 2.1, 1.16], [1.5, 2.1, 1.16], [1.5, 2.35, 1.15], [-1.5, 2.35, 1.15]], [[1.5, 2.33, 1.15], [-1.5, 2.33, 1.15], [-1.5, 2.93, -0.95], [1.5, 2.93, -0.95]]], "cloth_blue")


def well(m):
    m.lathe([0, 0, 0], [(1.0, -0.4), (1.0, 0.95), (0.72, 0.95), (0.70, 0.5)], "drywall", 12, cap="soot")
    for x in (-0.95, 0.95):
        m.box([x, 1.3, 0], [0.14, 2.2, 0.14], "timber")
    m.tube([-0.95, 1.7, 0], [0.95, 1.7, 0], 0.09, "timber", 6)
    with m.moved():
        l.roof(m, 2.2, 1.2, 2.3, 3.1, "shingle", 0.2, 0.1, cap=None)


def washing(m):
    for x in (-2.4, 2.4):
        m.box([x, 1.0, 0], [0.12, 2.2, 0.12], "grey_wood")
    for n, (x, w, h, paint) in enumerate(((-1.6, 1.0, 1.2, "cloth_white"), (-0.5, 0.7, 0.8, "paint_blue"), (0.4, 0.8, 1.0, "cloth_white"), (1.4, 0.9, 1.15, "cloth_red"))):
        p = [[x - w / 2, 2.0 - h, 0.12], [x + w / 2, 2.0 - h, 0.06], [x + w / 2, 2.0, 0], [x - w / 2, 2.0, 0]]
        m.solid([p, [[a, b, c - 0.03] for a, b, c in p[::-1]]], paint)


def _moss(s):
    return l.heap(((0.30, 0.36, 0.17), (0.46, 0.45, 0.30)), 0.5)(s)


def _hedging(s):
    """Leaves in clumps, light on top and nearly black between."""
    clump, leaf = noise(s.P, 0.55, 51), noise(s.P, 0.11, 52)
    k = smooth(0.30, 0.68, 0.55 * clump + 0.45 * leaf)
    warm = noise(s.P, 1.3, 53)[..., None]
    tone = np.array([0.25, 0.37, 0.14]) * (1 - warm) + np.array([0.33, 0.42, 0.17]) * warm
    return tone * (0.34 + 0.95 * k)[..., None], 0.95, 0, 0, 0.09 * k


l.teach(hull_brown=l.boards((0.46, 0.38, 0.30), 0.2, False, 0.4), boat_in=l.boards((0.86, 0.72, 0.50), 0.3, False, 0.2), moss=_moss, hedging=_hedging)

ALL = [("fence", fence), ("gate", gate), ("wall", wall), ("hedge", hedge), ("bale", bale), ("bales", bales), ("haycock", haycock), ("haystack", haystack), ("stook", stook), ("cart", cart), ("scarecrow", scarecrow), ("trough", trough),
       ("hives", hives), ("pole", pole), ("signpost", signpost), ("milestone", milestone), ("cairn", cairn), ("bench", bench), ("crates", crates), ("netrack", netrack), ("nets", nets), ("pots", pots), ("boat", boat), ("boat-blue", boat_blue),
       ("boat-over", boat_over), ("ribs", ribs), ("stakes", stakes), ("drift", drift), ("trunk", trunk), ("stump", stump), ("logs", logs), ("coop", coop), ("outhouse", outhouse), ("garden", garden), ("beans", beans), ("glasshouse", glasshouse),
       ("footbridge", footbridge), ("hedgehog", hedgehog), ("pillbox", pillbox), ("oldgun", oldgun), ("chapel", chapel), ("stones", stones), ("ferns", ferns), ("caps", caps), ("stall", stall), ("stall-blue", stall_blue), ("well", well), ("washing", washing), ("hedge-b", hedge_b)]


def things():
    m = Land(2048, 403)
    m.cell, m.row = 9.0, 7
    for name, how in ALL:
        m.next(name)
        how(m)
    return m


MODELS = {"land-things": (things, "scenery")}
