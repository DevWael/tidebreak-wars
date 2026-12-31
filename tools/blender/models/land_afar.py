"""Houses of the other coasts, and the small things that only they have. North: boards in red, ochre and white, turf on the roofs. South: houses on stilts,
palm leaves, tin and tiles with lifted corners. Sun: earth and lime, flat roofs that people live on, domes and vaults. None carries a sign of a faith:
docs/countries.md, Respect. The grounds are those of the maps: fishing-hut 8 x 6 m, farmhouse 16 x 8, house-a 10 x 10, house-b 14 x 10, house-c 12 x 12."""
import numpy as np

import land as l
from land import BACK, FRONT, LEFT, RIGHT, Land
from make_models import noise, smooth

SIDES = (FRONT, BACK, LEFT, RIGHT)


def _turf(s):
    k, dry = noise(s.P, 0.35, 61), smooth(0.4, 0.7, noise(s.P, 1.6, 62))[..., None]
    return (np.array([0.32, 0.40, 0.17]) * (1 - dry) + np.array([0.50, 0.46, 0.26]) * dry) * (0.62 + 0.7 * k)[..., None], 0.98, 0, 0, 0.09 * k


def _earth(base):
    """Walls of clay and straw, smoothed by hand."""
    def paint(s):
        c = np.array(base) * (0.86 + 0.26 * noise(s.P, 1.1, 71) + 0.10 * (noise(s.P, 0.15, 72) - 0.5))[..., None] * l._run(s, 0.22)[..., None]
        fallen = smooth(0.68, 0.72, noise(s.P, 0.9, 73))[..., None]
        return l._foot(s, c * (1 - fallen) + np.array([0.50, 0.38, 0.27]) * fallen, (0.50, 0.41, 0.30), 0.4), 0.96, 0, 0, 0.03 * noise(s.P, 0.4, 74)
    return paint


def _palm(base):
    """Palm leaves in layers."""
    def paint(s):
        layer = (s.b / 0.55) % 1
        k = noise(s.P * [4, 1, 4], 0.24, 81)
        return np.array(base) * (0.56 + 0.62 * k)[..., None] * (1 - 0.42 * smooth(0.25, 0.0, layer))[..., None] * (0.86 + 0.28 * noise(s.P, 1.4, 82))[..., None], 0.97, 0, 0, 0.06 * k - 0.05 * layer
    return paint


def _mat(s):
    k = 0.5 + 0.5 * np.sign(np.sin(s.a * 22) * np.sin(s.b * 22))
    return np.array([0.66, 0.54, 0.36]) * (0.76 + 0.24 * k)[..., None] * (0.85 + 0.3 * noise(s.P, 0.8, 83))[..., None], 0.95, 0, 0, 0.01 * k


l.teach(turf=_turf, clay=_earth((0.70, 0.56, 0.41)), clay_pale=_earth((0.80, 0.70, 0.55)), limed=_earth((0.88, 0.85, 0.77)), limed_blue=_earth((0.66, 0.74, 0.76)), limed_pink=_earth((0.80, 0.64, 0.54)), palm=_palm((0.58, 0.47, 0.30)), palm_new=_palm((0.64, 0.56, 0.38)), mat=_mat,
        tile_brown=l.pantiles((0.52, 0.36, 0.27)), tile_green=l.pantiles((0.34, 0.44, 0.36)), tin=l.iron((0.62, 0.64, 0.64), rusty=0.6), tin_blue=l.iron((0.44, 0.54, 0.60)), tin_green=l.iron((0.44, 0.55, 0.47)), teak=l.boards((0.42, 0.29, 0.19), worn=0.2), wood_blue=l.boards((0.40, 0.56, 0.60)), wood_green=l.boards((0.44, 0.56, 0.42)), wood_pink=l.boards((0.76, 0.56, 0.48)),
        silver=l.boards((0.58, 0.56, 0.52), worn=0.5), lattice=l.pane((0.42, 0.30, 0.20), (4, 5)), carpet=l.stripes((0.62, 0.28, 0.22), (0.80, 0.68, 0.46), 0.5), tent=l.stripes((0.30, 0.25, 0.20), (0.44, 0.38, 0.30), 0.9), water=l.even((0.16, 0.24, 0.24), 0.15), jar=l.even((0.62, 0.40, 0.28)), white_heap=l.heap(((0.80, 0.80, 0.78), (0.90, 0.90, 0.88)), 0.3), hide=l.even((0.66, 0.58, 0.46), 0.95), fish=l.heap(((0.62, 0.60, 0.54), (0.80, 0.77, 0.68)), 0.16))


# ---- North ----

def cabin(m, wall, roof_, wide=6.8, deep=5.0, eave=3.0, ridge=5.7, door_="door_green", trim="plank_white"):
    l.hull(m, wide, deep, eave, ridge, wall)
    l.roof(m, wide, deep, eave, ridge, roof_, 0.4, 0.26 if roof_ == "turf" else 0.16, rim="plank_white" if roof_ != "turf" else "timber", cap=None if roof_ == "turf" else "lead")
    for x in (-wide / 2, wide / 2):
        for z in (-deep / 2, deep / 2):
            m.box([x, eave / 2 - 0.4, z], [0.24, eave + 0.8, 0.24], trim)
    l.window(m, LEFT, wide / 2, 0, 1.1, 0.9, 1.1, trim=trim), l.window(m, RIGHT, wide / 2, 0.5, 1.1, 0.9, 1.1, trim=trim)
    l.window(m, BACK, deep / 2, 1.2, 1.1, 0.9, 1.1, trim=trim), l.window(m, BACK, deep / 2, -1.4, 1.1, 0.9, 1.1, trim=trim)


def n1(m):
    cabin(m, "clap_red", "slate_dark")
    l.door(m, FRONT, 2.5, 0.3, "door_green", trim="plank_white"), l.window(m, FRONT, 2.5, -1.9, 1.1, 1.2, 1.2, trim="plank_white"), l.window(m, FRONT, 2.5, 2.2, 1.1, 1.0, 1.2, trim="plank_white")
    l.porch(m, 2.4, 1.5, 2.5, "slate_dark", x=0.3, z=2.5)
    l.chimney(m, -1.0, 0, 5.0, 7.0, 0.7, 0.7, "brick", 1)
    l.woodpile(m, 3.95, -0.4, 3.0, 1.3, np.pi / 2, "iron_grey")


def n2(m):
    cabin(m, "clap_ochre", "tile_brown", 6.4, 5.2, 3.4, 6.4, "door_red")
    l.door(m, FRONT, 2.6, -1.6, "door_red", trim="plank_white", steps=2), l.window(m, FRONT, 2.6, 0.4, 1.2, 1.1, 1.3, trim="plank_white"), l.window(m, FRONT, 2.6, 2.2, 1.2, 1.1, 1.3, trim="plank_white")
    l.dormer(m, 0.4, 3.6, 2.3, 1.8, 0, 1.5, 1.2, "clap_ochre", "tile_brown")
    l.chimney(m, 1.8, -0.5, 5.4, 7.6, 0.7, 0.7, "brick", 1)
    with m.only(0, 2):
        l.fence(m, (-3.4, 4.6), (3.2, 4.6), 0.9, "plank_white")


def n3(m):
    """A shed for boats: grey boards, open to the water, a slip of logs."""
    with m.moved(angle=np.pi / 2):
        l.hull(m, 5.6, 5.4, 2.5, 5.2, "silver")
        l.roof(m, 5.6, 5.4, 2.5, 5.2, "turf", 0.4, 0.26, cap=None)
    m.face([[-1.7, 0, 2.86], [1.7, 0, 2.86], [1.7, 2.7, 2.86], [-1.7, 2.7, 2.86]], "soot")
    m.box([-2.0, 1.35, 3.6], [0.12, 2.6, 1.6], "plank_red"), m.box([2.3, 1.35, 3.3], [1.1, 2.6, 0.12], "plank_red")
    for z in (3.4, 4.2, 5.0):
        m.tube([-1.5, 0.05, z], [1.5, 0.05, z], 0.12, "timber", 5)
    l.barrel(m, 3.2, 1.2), l.crate(m, -3.3, 0.6, 0.8), l.crate(m, -3.3, -0.4, 0.8, 0.2)


def n4(m):
    """A house of logs under turf."""
    l.hull(m, 6.6, 4.8, 2.5, 4.6, "teak")
    for y in np.arange(0.2, 2.5, 0.36):
        with m.only(0, 1):
            for z in (-2.42, 2.42):
                m.tube([-3.6, y, z], [3.6, y, z], 0.17, "log", 5)
    l.roof(m, 6.6, 4.8, 2.5, 4.6, "turf", 0.55, 0.36, cap=None)
    l.door(m, FRONT, 2.5, 0, "door_blue", trim="timber"), l.window(m, FRONT, 2.5, -2.0, 1.0, 0.9, 0.9, trim="plank_white"), l.window(m, FRONT, 2.5, 2.0, 1.0, 0.9, 0.9, trim="plank_white")
    l.chimney(m, 1.6, 0, 4.0, 5.7, 0.9, 0.9, "granite", 0)
    with m.only(0, 2):
        m.lathe([-1.7, 3.7, 1.0], [(0.5, 0), (0.4, 0.7), (0.05, 1.3)], "leaves", 6)
    l.woodpile(m, -3.0, 3.4, 2.4, 1.0)


def n5(m):
    """A fisher's house on posts, with a landing around it."""
    m.box([0, 0.55, 0.4], [7.6, 0.22, 6.6], "silver", bottom=True)
    for x in (-3.5, -1.2, 1.2, 3.5):
        for z in (-2.6, 0.5, 3.5):
            m.tube([x, -1.4, z], [x, 0.5, z], 0.15, "timber", 5)
    with m.moved(0, -0.4, y=0.6):
        cabin(m, "clap_white", "iron_red", 6.0, 4.4, 2.8, 5.0)
        l.door(m, FRONT, 2.2, 0.9, "door_blue", trim="plank_white"), l.window(m, FRONT, 2.2, -1.2, 1.0, 1.3, 1.2, trim="plank_blue")
        l.chimney(m, 1.8, 0, 4.2, 6.0, 0.6, 0.6, "brick", 1)
    with m.only(0, 2):
        l.crate(m, -2.8, 2.8, 0.7, 0.2, 0.66), l.barrel(m, 2.9, 3.0, 0.66)
        l.fence(m, (-3.7, 3.6), (0.5, 3.6), 1.5, "silver")


def n6(m):
    """The large white house of a farm, with a glass porch."""
    l.hull(m, 11.0, 6.2, 5.0, 8.0, "clap_white")
    l.roof(m, 11.0, 6.2, 5.0, 8.0, "slate_dark", 0.45, 0.2, rim="plank_white")
    for x in (-4.2, -2.1, 2.1, 4.2):
        for y in (1.0, 3.3):
            l.window(m, FRONT, 3.1, x, y, 0.95, 1.35, trim="plank_green"), l.window(m, BACK, 3.1, x, y, 0.95, 1.3, trim="plank_green")
    for side in (LEFT, RIGHT):
        for x in (-1.4, 1.4):
            l.window(m, side, 5.5, x, 1.0, 0.95, 1.35, trim="plank_green"), l.window(m, side, 5.5, x, 3.3, 0.95, 1.35, trim="plank_green")
    m.box([0, 1.3, 3.8], [2.8, 3.2, 1.5], "plank_white", top="lead")
    m.face([[-1.3, 0.9, 4.57], [1.3, 0.9, 4.57], [1.3, 2.7, 4.57], [-1.3, 2.7, 4.57]], "pane_tall")
    l.dormer(m, 0, 5.2, 3.0, 2.4, 0, 2.4, 1.6, "clap_white", "slate_dark")
    l.chimney(m, -2.8, 0, 7.2, 9.2, 0.8, 0.8, "brick"), l.chimney(m, 2.8, 0, 7.2, 9.2, 0.8, 0.8, "brick")
    m.tube([6.9, 0, 3.0], [6.9, 8.0, 3.0], 0.08, "paint_white", 5)


def n7(m):
    """A red barn with a bridge of earth to its upper floor."""
    l.hull(m, 13.0, 7.0, 4.6, 8.8, "plank_red")
    l.roof(m, 13.0, 7.0, 4.6, 8.8, "iron_grey", 0.4, 0.18, rim="plank_white")
    m.box([0, 0.0, 0], [13.2, 1.7, 7.2], "drywall")
    l.window(m, FRONT, 3.5, -4.0, 0.0, 2.2, 2.4, "plank_white", "plank_white", sill=False)
    m.solid([[[-1.8, 2.5, 3.5], [-1.8, -0.2, 8.0], [1.8, -0.2, 8.0], [1.8, 2.5, 3.5]], [[1.8, 2.5, 3.5], [1.8, -0.2, 8.0], [1.8, -0.2, 3.5]], [[-1.8, -0.2, 3.5], [-1.8, -0.2, 8.0], [-1.8, 2.5, 3.5]]], ["turf", "drywall", "drywall"])
    l.window(m, FRONT, 3.5, 0, 2.5, 3.0, 2.9, "tar", "plank_white", sill=False)
    for x in (3.0, 4.8):
        l.window(m, FRONT, 3.5, x, 1.3, 0.9, 0.9, trim="plank_white")
    for x in (-4.5, -1.5, 1.5, 4.5):
        l.window(m, BACK, 3.5, x, 1.3, 0.9, 0.9, trim="plank_white")
    for s in (LEFT, RIGHT):
        l.window(m, s, 6.5, 0, 5.4, 1.6, 1.7, "plank_white", "plank_white", sill=False)
    m.box([-3.0, 9.3, 0], [1.3, 1.4, 1.3], "plank_white", top="iron_grey")


def n8(m):
    """The white hall of the village, with its bell tower."""
    with m.moved(1.6):
        l.hull(m, 9.0, 6.2, 4.4, 8.4, "clap_white")
        l.roof(m, 9.0, 6.2, 4.4, 8.4, "slate_dark", 0.35, 0.18, rim="plank_white")
        for x in (-2.6, 0, 2.6):
            for s in (FRONT, BACK):
                l.window(m, s, 3.1, x, 1.2, 0.9, 2.3, "pane_tall", "plank_green")
    x = -4.4
    m.box([x, 4.0, 0], [3.4, 10.8, 3.4], "clap_white"), m.box([x, 9.5, 0], [3.8, 0.3, 3.8], "plank_white")
    m.box([x, 10.6, 0], [2.6, 2.2, 2.6], "clap_white"), m.box([x, 11.75, 0], [3.0, 0.25, 3.0], "plank_white")
    p, top = [[x - 1.5, 11.85, 1.5], [x + 1.5, 11.85, 1.5], [x + 1.5, 11.85, -1.5], [x - 1.5, 11.85, -1.5]], [x, 17.0, 0]
    m.solid([[p[k], p[(k + 1) % 4], top] for k in range(4)], "slate_dark")
    with m.moved(x):
        for s in SIDES:
            l.window(m, s, 1.3, 0, 9.9, 1.1, 1.3, "soot", None, sill=False)
        l.door(m, FRONT, 1.7, 0, "door_green", 1.4, 2.6, "plank_white", 2), l.window(m, FRONT, 1.7, 0, 4.4, 1.0, 1.5, "pane_small", "plank_green")


def north():
    m = Land(2048, 411)
    for name, how in (("n1", n1), ("n2", n2), ("n3", n3), ("n4", n4), ("n5", n5), ("n6", n6), ("n7", n7), ("n8", n8)):
        m.next(name), how(m)
    return m


# ---- South ----

def stilts(m, wide, deep, high, wall, roof_, eave=2.5, ridge=4.9, over=0.8, rail="teak"):
    """A house on posts with a floor that reaches out before it."""
    m.box([0, high, 0.5], [wide + 0.5, 0.2, deep + 1.8], "teak", bottom=True)
    for x in np.linspace(-wide / 2, wide / 2, 3):
        for z in (-deep / 2, 0, deep / 2 + 1.1):
            m.tube([x, -1.2, z], [x, high, z], 0.15, "timber", 5)
    with m.moved(y=high + 0.1):
        l.hull(m, wide, deep, eave, ridge, wall, low=0)
        l.roof(m, wide, deep, eave, ridge, roof_, over, 0.24 if "palm" in roof_ else 0.10, rim=roof_ if "palm" in roof_ else "timber", cap=None if "palm" in roof_ else "lead")
        l.door(m, FRONT, deep / 2, 0.6, "door_wood", 1.0, 2.0, None, 0)
        l.window(m, FRONT, deep / 2, -1.5, 0.8, 1.1, 1.1, "lattice", "timber")
        for s, off in ((BACK, deep / 2), (LEFT, wide / 2), (RIGHT, wide / 2)):
            l.window(m, s, off, 0, 0.8, 1.0, 1.0, "lattice", "timber")
        with m.only(0, 2):
            l.fence(m, (-wide / 2, deep / 2 + 1.2), (0.0, deep / 2 + 1.2), 0.9, rail)
    n = 4
    for k in range(n):
        with m.only(0, 2):
            m.box([wide / 2 - 0.8, high * (k + 0.5) / n, deep / 2 + 2.6 - 1.1 * k / n * 1.2], [1.0, 0.1, 0.34], "teak", bottom=True)


def s1(m):
    stilts(m, 5.6, 4.0, 1.5, "mat", "palm")
    with m.only(0, 2):
        for x, z in ((-2.6, 3.4), (-1.9, 3.7), (-2.4, 4.2)):
            m.lathe([x, 0, z], [(0.2, 0), (0.42, 0.35), (0.40, 0.65), (0.2, 0.85)], "jar", 8, cap="soot")
    m.box([0.4, 0.5, -0.4], [2.2, 0.9, 1.2], "plank")


def s2(m):
    stilts(m, 6.0, 4.4, 1.2, "wood_blue", "tin", 2.6, 4.4, 0.6, "plank_white")
    with m.moved(-3.1, -0.4, LEFT):
        l.leanto(m, 3.2, 1.3, 2.6, 2.0, "wood_blue", "tin")
    l.barrel(m, 3.7, -1.0, paint="paint_blue")


def s3(m):
    stilts(m, 5.6, 4.2, 1.8, "teak", "palm_new", 2.3, 5.4, 0.9)
    with m.only(0, 2):
        m.tube([-0.6, 0.62, -1.6], [-0.6, 0.62, 1.6], 0.34, "teak", 6)


def lifted(m, wide, deep, eave, ridge, paint, over=1.1, lift=0.55):
    """A roof of tiles whose corners rise."""
    x, z = wide / 2 + over, deep / 2 + over
    r = wide / 2 - deep / 4
    xs = np.linspace(-1, 1, 7)
    for s in (1, -1):
        low = [[k * x, eave - 0.35 + lift * abs(k) ** 3, s * (z - 0.25 * (1 - abs(k) ** 3))] for k in xs]
        mid = [[k * (x + r) / 2 * 0.98, (eave + ridge) / 2 - 0.42 + 0.3 * lift * abs(k) ** 3, s * z * 0.46] for k in xs]
        top = [[k * r, ridge, 0] for k in xs]
        rows = np.array([low, mid, top])
        m.sheet(rows if s > 0 else rows[:, ::-1], paint, crease=50)
        with m.only(0, 2):
            m.sheet((rows - [0, 0.14, 0])[:2] if s < 0 else (rows - [0, 0.14, 0])[:2, ::-1], "timber", crease=50)
        end = np.array([[[s * x, eave - 0.35 + lift, -z], [s * (x - 0.2), eave - 0.35, 0], [s * x, eave - 0.35 + lift, z]], [[s * r * 1.02, ridge * 0.98, 0]] * 3])
        m.sheet(end[:, ::-1] if s > 0 else end, paint, crease=50)
    m.box([0, ridge + 0.12, 0], [2 * r + 0.3, 0.3, 0.3], "tile_brown" if paint != "tile_brown" else "quoin")
    for s in (-1, 1):
        m.solid([[[s * r, ridge, 0.14], [s * (r + 0.6), ridge + 0.75, 0], [s * r, ridge + 0.4, 0.14]], [[s * r, ridge + 0.4, -0.14], [s * (r + 0.6), ridge + 0.75, 0], [s * r, ridge, -0.14]]][::1], "quoin")


def s4(m):
    """A town house with a roof of brown tiles and a gallery."""
    m.box([0, -0.4, 0], [9.0, 1.4, 8.4], "quoin")
    with m.moved(y=0.3):
        m.box([0, 1.6, -0.6], [7.8, 3.2, 6.2], "lime_cream"), lifted(m, 7.8, 6.6, 3.5, 6.2, "tile_brown")
        for x in (-3.7, -1.25, 1.25, 3.7):
            m.box([x, 1.6, 3.2], [0.26, 3.2, 0.26], "teak")
        l.door(m, FRONT, 2.5, 0, "door_red", 1.8, 2.4, "teak", 0)
        for x in (-2.5, 2.5):
            l.window(m, FRONT, 2.5, x, 0.8, 1.5, 1.6, "lattice", "teak"), l.window(m, BACK, 3.7, x, 0.9, 1.2, 1.2, "lattice", "teak")
        for s in (LEFT, RIGHT):
            l.window(m, s, 3.9, 0.6, 0.9, 1.2, 1.2, "lattice", "teak")
    with m.only(0, 2):
        for x in (-3.4, 3.4):
            m.lathe([x, 0, 4.7], [(0.3, 0), (0.45, 0.4), (0.35, 0.7)], "jar", 8, cap="earth"), m.lathe([x, 0.65, 4.7], [(0.2, 0), (0.6, 0.5), (0.05, 1.2)], "leaves", 6)


def s5(m):
    """Two shops side by side, two floors, awnings and washing on the balcony."""
    for x, wall, shut in ((-3.0, "lime_ochre", "plank_green"), (3.0, "lime_blue", "plank_white")):
        with m.moved(x):
            m.box([0, 2.6, -0.4], [5.8, 7.0, 7.6], wall)
            l.window(m, FRONT, 3.4, 0, 0.1, 4.2, 2.4, "door_wood", None, sill=False)
            for k in (-1.6, 0, 1.6):
                l.window(m, FRONT, 3.4, k, 3.5, 1.0, 1.8, "pane_green", None, shut if k else None, False)
                l.window(m, BACK, 4.2, k, 3.6, 0.9, 1.2)
            m.box([0, 3.25, 4.0], [5.4, 0.14, 1.2], "quoin", bottom=True)
            with m.only(0, 2):
                l.fence(m, (-2.7, 4.5), (2.7, 4.5), 0.9, "plank_white") if False else m.box([0, 3.75, 4.55], [5.4, 0.8, 0.07], "lattice", bottom=True)
            m.solid([[[-2.7, 2.35, 5.2], [2.7, 2.35, 5.2], [2.7, 2.95, 3.5], [-2.7, 2.95, 3.5]]], "cloth_red" if x < 0 else "cloth_blue")
    with m.moved(-3.0, -0.4, np.pi / 2):
        l.roof(m, 7.8, 5.8, 6.0, 7.8, "tile_red", 0.15, 0.14)
    with m.moved(3.0, -0.4):
        m.box([0, 6.25, 0], [5.9, 0.4, 7.7], "lime_blue", top="quoin"), m.lathe([1.4, 6.4, -1.5], [(0.8, 0), (0.8, 1.3)], "lead", 10, cap="lead")
        m.box([-1.2, 6.9, -1.0], [2.2, 1.3, 2.6], "lime_blue", top="tin")
    for x in (-3.0, 3.0):
        with m.moved(x, -0.4):
            m.face([[-2.9, 6.1, 3.81], [2.9, 6.1, 3.81], [0, 7.8, 3.81]], "lime_ochre") if x < 0 else None


def s6(m):
    """A house around a yard."""
    for a, wide in ((0, 9.6), (np.pi / 2, 4.6), (-np.pi / 2, 4.6)):
        with m.moved(angle=a):
            with m.moved(0 if a == 0 else -0.7 * np.sign(a) * -1, -3.0 if a == 0 else -3.2):
                l.hull(m, wide, 3.4, 2.9, 4.5, "lime_white")
                l.roof(m, wide, 3.4, 2.9, 4.5, "tile_brown" if a == 0 else "tile_red", 0.5, 0.14)
    for x in (-2.6, 0, 2.6):
        with m.moved(0, -3.0):
            l.window(m, FRONT, 1.7, x, 0.6, 1.3, 1.6, "lattice" if x else "door_red", "teak"), l.window(m, BACK, 1.7, x, 0.9, 1.0, 1.1, "lattice", "teak")
    for s in (LEFT, RIGHT):
        l.window(m, s, 4.92, -0.5, 0.9, 1.0, 1.1, "lattice", "teak")
    for x in (-3.4, 3.4):
        m.box([x, 0.4, 4.6], [3.0, 2.2, 0.35], "lime_white", top="tile_brown")
    m.box([-1.7, 1.2, 4.6], [0.5, 3.2, 0.5], "quoin"), m.box([1.7, 1.2, 4.6], [0.5, 3.2, 0.5], "quoin"), m.box([0, 2.95, 4.6], [4.6, 0.3, 1.0], "tile_brown")
    m.lathe([0.8, 0, 1.6], [(1.0, -0.2), (1.0, 0.5), (0.8, 0.5), (0.78, 0.35)], "quoin", 12, cap="water")
    m.lathe([-1.6, 0, 1.2], [(0.15, 0), (0.12, 1.4), (1.1, 1.6), (0.9, 2.4), (0.05, 3.0)], ["bark", "bark", "leaves", "leaves"], 7)


def s7(m):
    """The hall where the village meets: two roofs one over the other, red posts, steps between two jars."""
    m.box([0, -0.2, 0], [11.4, 1.8, 7.8], "quoin")
    with m.only(0, 2):
        for k in range(4):
            m.box([0, 0.6 - 0.2 * k, 4.1 + 0.32 * k], [3.0, 0.24, 0.5], "quoin")
    with m.moved(y=0.7):
        m.box([0, 1.6, -0.2], [8.6, 3.2, 4.6], "lime_ochre"), lifted(m, 9.4, 6.0, 3.4, 5.2, "tile_brown", 1.1, 0.8)
        m.box([0, 5.0, 0], [5.6, 1.6, 2.6], "teak"), lifted(m, 5.8, 3.0, 5.9, 7.7, "tile_green", 0.9, 0.7)
        for x in (-4.5, -2.7, -0.95, 0.95, 2.7, 4.5):
            m.tube([x, 0, 3.0], [x, 3.3, 3.0], 0.17, "paint_red", 7)
        l.door(m, FRONT, 2.1, 0, "door_red", 1.6, 2.5, "teak", 0)
        for x in (-2.8, 2.8):
            l.window(m, FRONT, 2.1, x, 0.7, 1.5, 1.7, "lattice", "teak"), l.window(m, BACK, 2.5, x, 0.9, 1.2, 1.2, "lattice", "teak")
    for x in (-2.3, 2.3):
        m.lathe([x, 0.0, 5.2], [(0.35, 0), (0.6, 0.5), (0.5, 0.95), (0.3, 1.15)], "jar", 9, cap="soot")


def s8(m):
    """A farm: a long low house of clay under palm leaves, and a barn for rice on posts."""
    with m.moved(-2.4, 0):
        l.hull(m, 9.6, 5.2, 2.5, 5.2, "clay_pale"), l.roof(m, 9.6, 5.2, 2.5, 5.2, "palm", 0.9, 0.3, rim="palm", cap=None)
        l.door(m, FRONT, 2.6, 0, "door_wood", 1.2, 2.1, None, 0)
        for x in (-3.2, 3.2):
            l.window(m, FRONT, 2.6, x, 0.8, 1.2, 1.1, "lattice", "timber"), l.window(m, BACK, 2.6, x, 0.8, 1.0, 1.0, "lattice", "timber")
    with m.moved(5.4, 0):
        for x in (-1.3, 1.3):
            for z in (-1.5, 1.5):
                m.tube([x, -0.8, z], [x, 1.3, z], 0.14, "timber", 5)
        with m.moved(y=1.3, angle=np.pi / 2):
            m.box([0, 0, 0], [3.8, 0.16, 3.2], "teak", bottom=True), l.hull(m, 3.6, 2.9, 1.8, 3.4, "mat", low=0), l.roof(m, 3.6, 2.9, 1.8, 3.4, "palm_new", 0.6, 0.24, rim="palm_new", cap=None)
    m.box([1.6, 0.05, 4.4], [3.2, 0.16, 2.0], "mat"), m.box([1.6, 0.16, 4.4], [2.6, 0.12, 1.5], "hay")


def s9(m):
    """Green boards under a green roof, with a kitchen on posts of its own."""
    stilts(m, 5.4, 4.6, 1.4, "wood_green", "tin_green", 2.7, 4.5, 0.6, "plank_white")
    with m.moved(-0.2, -3.0, y=1.5):
        l.hull(m, 3.0, 2.0, 1.9, 2.8, "mat", low=0), l.roof(m, 3.0, 2.0, 1.9, 2.8, "palm", 0.4, 0.2, rim="palm", cap=None)
    for x in (-1.5, 1.1):
        m.tube([x, -1.2, -3.8], [x, 1.5, -3.8], 0.13, "timber", 5)


def south():
    m = Land(2048, 412)
    for name, how in (("s1", s1), ("s2", s2), ("s3", s3), ("s4", s4), ("s5", s5), ("s6", s6), ("s7", s7), ("s8", s8), ("s9", s9)):
        m.next(name), how(m)
    return m


# ---- Sun ----

def block(m, x, z, wide, deep, high, wall, rim=0.55, roof_="clay"):
    """A house with a flat roof and a low wall around it."""
    with m.moved(x, z):
        m.box([0, high / 2 - 0.7, 0], [wide, high + 1.4, deep], wall, taper=(0.97, 0.97), top=roof_)
        w, d, t = wide * 0.485, deep * 0.485, 0.24
        for a, b, c, e in ((0, d - t / 2, 2 * w, t), (0, -d + t / 2, 2 * w, t), (w - t / 2, 0, t, 2 * d - 2 * t), (-w + t / 2, 0, t, 2 * d - 2 * t)):
            m.box([a, high + rim / 2 - 0.02, b], [c, rim, e], wall)


def slits(m, side, off, xs, y, paint="lattice", wide=0.8, high=1.2):
    for x in xs:
        l.window(m, side, off, x, y, wide, high, paint, None, sill=False)


def dome(m, x, y, z, r, paint="limed", tall=1.0):
    m.lathe([x, y, z], [(r, 0), (r * 0.97, r * 0.30 * tall), (r * 0.80, r * 0.66 * tall), (r * 0.48, r * 0.92 * tall), (r * 0.12, r * 1.06 * tall), (0.02, r * 1.14 * tall)], paint, 14)


def awning(m, x, z, wide, deep, y, paint="mat"):
    with m.only(0, 2):
        for a in (-1, 1):
            for b in (-1, 1):
                m.tube([x + a * wide / 2, y - 2.2, z + b * deep / 2], [x + a * wide / 2, y, z + b * deep / 2], 0.06, "timber", 4)
    m.box([x, y, z], [wide + 0.3, 0.08, deep + 0.3], paint, bottom=True)


def d1(m):
    """Clay, two floors at different heights, a stair outside, an awning on the roof."""
    block(m, -1.4, -0.6, 5.4, 6.6, 5.6, "clay"), block(m, 2.7, 0.2, 3.4, 5.6, 3.0, "clay")
    for k in range(7):
        m.box([1.35 + 0.42 * k, 2.8 - 0.42 * k - 1.0, 3.4], [0.44, 2.4, 0.9], "clay")
    with m.moved(-1.4, -0.6):
        slits(m, FRONT, 3.24, (-1.5, 1.5), 3.6), l.door(m, FRONT, 3.27, 0.2, "door_blue", trim=None, steps=0), slits(m, LEFT, 2.66, (-1.6, 1.4), 3.5), slits(m, BACK, 3.24, (-1.2, 1.3), 3.5)
    awning(m, 2.7, 0.2, 2.6, 3.8, 5.2)
    m.box([-1.4, 5.75, -2.2], [1.6, 0.3, 0.9], "carpet")
    with m.only(0, 2):
        for x in (-0.6, 0.2):
            m.lathe([x, 5.6, 1.6], [(0.2, 0), (0.36, 0.3), (0.2, 0.65)], "jar", 7, cap="soot")


def d2(m):
    """White, with a dome over the best room and blue doors."""
    block(m, 0, 0, 8.2, 7.4, 3.4, "limed", roof_="limed"), block(m, -2.0, -1.6, 3.8, 3.8, 5.6, "limed", 0.35, "limed")
    dome(m, 2.0, 3.4, -1.4, 1.75), m.lathe([2.0, 3.3, -1.4], [(1.95, 0), (1.95, 0.35), (1.7, 0.42)], "limed", 14)
    l.door(m, FRONT, 3.66, -0.4, "door_blue", trim="limed_blue", steps=1), slits(m, FRONT, 3.62, (-2.7, 1.6, 3.0), 1.2, "pane_green"), slits(m, RIGHT, 4.02, (-1.8, 1.4), 1.2, "pane_green"), slits(m, LEFT, 4.02, (-1.6, 1.8), 1.2, "pane_green"), slits(m, BACK, 3.62, (-2.2, 2.2), 1.2)
    awning(m, 1.6, 2.0, 3.2, 2.4, 5.3, "cloth_white")
    m.box([-3.0, 0.3, 4.2], [2.2, 0.6, 0.7], "limed")


def d3(m):
    """Vaults of clay, one behind the other, and a painted front."""
    for x, h in ((-2.9, 4.3), (0, 4.9), (2.9, 4.3)):
        arc = [[x + 1.42 * np.cos(a), h - 1.5 + 1.5 * np.sin(a)] for a in np.linspace(0, np.pi, 8)]
        ring = [[x + 1.42, -1.2]] + arc + [[x - 1.42, -1.2]]
        m.sheet([[[a, b, 3.2] for a, b in ring[::-1]], [[a, b, -3.6] for a, b in ring[::-1]]], "clay_pale", crease=50)
        m.face([[a, b, 3.2] for a, b in ring], "limed_pink" if x else "limed"), m.face([[a, b, -3.6] for a, b in ring[::-1]], "clay_pale")
        with m.moved(x):
            (l.door(m, FRONT, 3.2, 0, "door_green", trim="limed_blue", steps=0) if x == 0 else slits(m, FRONT, 3.22, (0,), 1.1, "pane_green")), slits(m, BACK, 3.62, (0,), 1.2)
    m.box([0, 0.2, 4.4], [9.0, 1.4, 0.4], "clay_pale"), m.box([0, 1.4, 4.4], [2.2, 0.3, 0.6], "limed_blue")


def d4(m):
    """The large house of the street: three floors, bays of wood, an arcade."""
    block(m, 0, -0.6, 12.0, 7.6, 7.2, "limed_pink", 0.7, "quoin")
    for x in (-4.4, -1.5, 1.5, 4.4):
        l.window(m, FRONT, 3.16, x, 0.1, 1.9, 2.6, "soot" if abs(x) < 2 else "door_wood", "quoin", sill=False)
        l.window(m, FRONT, 3.10, x, 5.2, 0.9, 1.4, "pane_green", "quoin", "plank_green")
        l.window(m, BACK, 4.3, x, 3.6, 0.9, 1.4, "pane_green"), l.window(m, BACK, 4.3, x, 0.9, 0.9, 1.4, "pane_green")
    for x in (-3.0, 3.0):
        m.box([x, 4.2, 3.5], [2.4, 1.9, 1.1], "teak", bottom=True), m.face([[x - 1.05, 3.6, 4.07], [x + 1.05, 3.6, 4.07], [x + 1.05, 4.95, 4.07], [x - 1.05, 4.95, 4.07]], "lattice")
    for s in (LEFT, RIGHT):
        for x in (-1.8, 1.8):
            l.window(m, s, 5.92, x, 3.6, 0.9, 1.4, "pane_green")
    awning(m, -3.0, -1.4, 4.0, 3.2, 9.6), m.lathe([3.6, 7.2, -2.0], [(0.8, 0), (0.8, 1.4)], "lead", 10, cap="lead"), m.box([1.4, 7.9, 0.2], [2.2, 1.6, 2.2], "limed_pink")


def d5(m):
    """A yard with a wall, rooms at two sides, a palm in the middle and a kitchen with smoke."""
    block(m, 0, -3.4, 10.4, 3.6, 3.4, "clay_pale"), block(m, -3.7, 1.2, 3.0, 5.6, 3.0, "clay"), block(m, 3.0, -3.4, 3.6, 3.2, 5.8, "clay_pale", 0.4)
    for x, z, w, d in ((2.8, 4.6, 5.0, 0.4), (-3.7, 4.2, 3.0, 0.4), (5.1, 1.4, 0.4, 6.0)):
        m.box([x, 0.4, z], [w, 3.2, d], "clay")
    m.box([-1.0, 1.4, 4.6], [2.6, 0.4, 0.5], "timber"), m.face([[-2.1, -0.1, 4.5], [0.2, -0.1, 4.5], [0.2, 1.4, 4.5], [-2.1, 1.4, 4.5]], "door_green")
    with m.moved(0, -3.4):
        l.door(m, FRONT, 1.8, -0.6, "door_blue", trim=None, steps=0), slits(m, FRONT, 1.78, (-2.4, 1.2), 1.2), slits(m, BACK, 1.78, (-3.5, 0), 1.4)
    slits(m, LEFT, 5.15, (1.0,), 1.4)
    awning(m, 2.6, 0.4, 3.6, 2.8, 2.6, "palm_new"), m.box([2.4, 0.2, 0.4], [2.2, 0.5, 1.6], "carpet")
    m.lathe([-0.8, 0, 1.4], [(0.9, -0.2), (0.9, 0.6), (0.7, 0.6), (0.68, 0.45)], "quoin", 12, cap="water")


def d6(m):
    """The great hall: a dome, small ones around it, and a slender tower."""
    block(m, 1.0, 0, 9.6, 9.0, 4.6, "limed", 0.5, "quoin")
    m.lathe([1.0, 4.5, 0], [(3.2, 0), (3.2, 1.1), (2.9, 1.2)], "limed", 16), dome(m, 1.0, 5.6, 0, 2.95, "limed_blue", 1.05)
    for a in (-1, 1):
        for b in (-1, 1):
            dome(m, 1.0 + a * 3.7, 4.6, b * 3.4, 0.85)
    for x in (-2.2, 0, 2.2):
        with m.moved(1.0):
            l.window(m, FRONT, 4.42, x, 0.0 if x == 0 else 1.0, 1.5 if x == 0 else 1.0, 3.4 if x == 0 else 2.2, "door_wood" if x == 0 else "lattice", "quoin", sill=False), l.window(m, BACK, 4.42, x, 1.2, 1.0, 2.0, "lattice", "quoin", sill=False), l.window(m, RIGHT, 4.72, x, 1.2, 1.0, 2.0, "lattice", "quoin", sill=False)
    x, z = -4.7, 3.0
    m.box([x, 4.0, z], [2.0, 10.4, 2.0], "limed", taper=(0.88, 0.88)), m.box([x, 9.35, z], [2.4, 0.3, 2.4], "quoin")
    m.lathe([x, 9.4, z], [(0.72, 0), (0.66, 3.4), (1.05, 3.6), (1.05, 3.9), (0.55, 3.95), (0.5, 5.6)], ["limed", "quoin", "quoin", "quoin", "limed"], 10), dome(m, x, 15.0, z, 0.62, "limed_blue", 1.5)


def sun():
    m = Land(2048, 413)
    for name, how in (("d1", d1), ("d2", d2), ("d3", d3), ("d4", d4), ("d5", d5), ("d6", d6)):
        m.next(name), how(m)
    return m


# ---- Small things ----

def hayrack(m):
    """Grass that dries on wires between posts, as in the fjords."""
    for x in (-2.2, 0, 2.2):
        m.tube([x, -0.3, 0], [x, 1.9, 0], 0.08, "timber", 5)
    rows = np.array([[[x, 0.25 + 0.1 * np.sin(3 * x), 0.42], [x, 1.1, 0.50], [x, 1.62 + 0.06 * np.sin(5 * x), 0.16], [x, 1.62 + 0.06 * np.sin(5 * x), -0.16], [x, 1.1, -0.50], [x, 0.25, -0.42]] for x in np.linspace(-2.3, 2.3, 6)])
    m.sheet(rows[::-1], "hay_green", crease=60)
    for n in (0, -1):
        m.face(rows[n][::-1] if n else rows[n], "hay_green")


def fishrack(m):
    for z in (-1.4, 1.4):
        for x in (-2.4, 0, 2.4):
            m.tube([x - 0.5, 0, z], [x, 2.7, z], 0.07, "grey_wood", 4), m.tube([x + 0.5, 0, z], [x, 2.7, z], 0.07, "grey_wood", 4)
        m.tube([-2.8, 2.6, z], [2.8, 2.6, z], 0.07, "grey_wood", 4)
    for x in np.linspace(-2.4, 2.4, 6):
        m.box([x, 2.25, 0], [0.16, 0.72, 2.8], "fish", bottom=True)


def tent(m):
    """A round tent of poles and hides."""
    m.lathe([0, 0, 0], [(2.2, -0.1), (0.35, 3.3)], "hide", 9)
    for a in np.linspace(0, 2 * np.pi, 9)[:-1]:
        with m.only(0, 2):
            m.tube([0.36 * np.cos(a), 3.2, 0.36 * np.sin(a)], [-0.3 * np.cos(a), 4.2, -0.3 * np.sin(a)], 0.05, "timber", 4)
    m.solid([[[-0.55, 0, 2.05], [0.55, 0, 2.05], [0, 1.9, 1.25]]], "soot")


def sledge(m):
    for x in (-0.45, 0.45):
        m.hose([[x, 0.05, -1.3], [x, 0.05, 0.9], [x, 0.25, 1.4], [x, 0.6, 1.6]], 0.06, "timber", 4)
    m.box([0, 0.38, -0.2], [1.05, 0.08, 2.2], "grey_wood"), m.box([0, 0.62, -0.4], [0.8, 0.42, 1.3], "canvas_green")


def long_boat(m):
    """A slim boat with high ends."""
    rows = []
    for k in np.linspace(-1, 1, 9):
        w, top = 0.72 * (1 - abs(k) ** 2.6), 0.55 + 0.75 * abs(k) ** 3
        rows.append([[w * a, top * b + 0.6 * abs(k) ** 3 * (1 - b), 3.6 * k] for a, b in ((-1, 1), (-0.8, 0.3), (0, 0), (0.8, 0.3), (1, 1))])
    rows = np.array(rows)
    m.sheet(rows, "teak", crease=60), m.sheet((rows * [0.88, 1, 0.97] + [0, 0.08, 0])[:, ::-1], "boat_warm", crease=60)
    arc = [[0.75 * np.cos(a), 0.62 + 0.75 * np.sin(a)] for a in np.linspace(0, np.pi, 6)]
    m.sheet([[[x, y, 0.9] for x, y in arc[::-1]], [[x, y, -1.1] for x, y in arc[::-1]]][::-1], "mat", crease=60)
    m.sheet([[[x * 0.96, y - 0.04, 0.9] for x, y in arc], [[x * 0.96, y - 0.04, -1.1] for x, y in arc]][::-1], "mat", crease=60)


def wheel(m):
    """A wheel that lifts water into a channel."""
    ring = lambda x, r: [[x, 1.7 + r * np.cos(a), r * np.sin(a)] for a in np.linspace(0, 2 * np.pi, 14, endpoint=False)]
    for x in (-0.35, 0.35):
        m.sheet([ring(x, 1.9), ring(x, 1.65)] if x > 0 else [ring(x, 1.65), ring(x, 1.9)], "timber", closed=True)
        m.sheet([ring(x, 1.65), ring(x, 1.9)] if x > 0 else [ring(x, 1.9), ring(x, 1.65)], "timber", closed=True)
    for a in np.linspace(0, 2 * np.pi, 10, endpoint=False):
        d = np.array([0, np.cos(a), np.sin(a)])
        m.tube(np.array([-0.35, 1.7, 0]) + d * 0.1, np.array([-0.35, 1.7, 0]) + d * 1.7, 0.05, "timber", 4), m.tube(np.array([-0.4, 1.7, 0]) + d * 1.78, np.array([0.4, 1.7, 0]) + d * 1.78, 0.12, "jar", 5)
    for x in (-0.9, 0.9):
        m.box([x, 0.8, 0], [0.3, 2.2, 0.8], "clay")
    m.tube([-0.9, 1.7, 0], [0.9, 1.7, 0], 0.1, "timber", 6)
    m.box([2.6, 1.0, -0.6], [3.4, 0.35, 0.6], "clay", top="water")


def jars(m):
    for x, z, r in ((0, 0, 0.42), (0.85, 0.2, 0.36), (0.35, 0.8, 0.3), (-0.6, 0.6, 0.34)):
        m.lathe([x, 0, z], [(r * 0.55, 0), (r, r * 1.1), (r * 0.8, r * 1.9), (r * 0.4, r * 2.2), (r * 0.5, r * 2.4)], "jar", 9, cap="soot")


def shade(m):
    """A cloth on poles, with mats under it."""
    for x, z, h in ((-2.2, -1.6, 2.3), (2.2, -1.6, 2.5), (-2.2, 1.6, 1.8), (2.2, 1.6, 2.0), (0, 0, 2.9)):
        m.tube([x, -0.2, z], [x, h, z], 0.06, "timber", 4)
    top = np.array([[[-2.4, 2.3, -1.8], [0, 2.55, -1.8], [2.4, 2.5, -1.8]], [[-2.4, 2.2, 0], [0, 2.95, 0], [2.4, 2.4, 0]], [[-2.4, 1.8, 1.8], [0, 2.1, 1.8], [2.4, 2.0, 1.8]]])
    m.sheet(top[::-1], "tent", crease=70), m.sheet(top - [0, 0.05, 0], "tent", crease=70)
    m.box([0, 0.02, 0], [3.4, 0.14, 2.2], "carpet"), m.box([-1.2, 0.25, -0.7], [1.0, 0.4, 0.6], "sail")


def salt(m):
    for x, z, r in ((0, 0, 1.2), (2.2, 0.4, 1.0), (1.0, 1.9, 0.9)):
        m.lathe([x, 0, z], [(r, -0.05), (r * 0.55, r * 0.55), (0.03, r)], "white_heap", 9)


def pigeons(m):
    """A tower for doves, full of holes."""
    m.lathe([0, 0, 0], [(1.7, -0.8), (1.35, 3.4), (1.45, 3.5), (0.95, 5.6), (0.1, 6.6)], "clay_pale", 10)
    for y in (3.9, 4.6, 5.2):
        for a in np.linspace(0, 2 * np.pi, 6, endpoint=False):
            r = 1.45 - (y - 3.5) * 0.24
            with m.only(0, 2):
                m.box([r * np.cos(a + y), y, r * np.sin(a + y)], [0.3, 0.26, 0.3], "soot")
    l.door(m, FRONT, 1.55, 0, "door_wood", 0.8, 1.6, None, 0)


def bamboo(m):
    """A fence of canes."""
    for n, x in enumerate(np.linspace(-1.95, 1.95, 10)):
        m.tube([x, -0.2, 0], [x + 0.06 * np.sin(n * 3), 1.15 + 0.18 * np.sin(n * 5), 0.04 * np.sin(n * 7)], 0.05, "cane", 4)
    for y in (0.35, 0.9):
        m.tube([-2.05, y, 0.06], [2.05, y, 0.06], 0.045, "cane", 4)


def mudwall(m):
    m.box([0, 0.35, 0], [4.15, 1.9, 0.44], "clay", taper=(1, 0.7))


def shelter(m):
    """A roof of palm leaves on four posts, with a bed under it."""
    for x in (-1.6, 1.6):
        for z in (-1.2, 1.2):
            m.tube([x, -0.3, z], [x, 2.2, z], 0.09, "timber", 5)
    l.roof(m, 3.6, 2.8, 2.1, 3.3, "palm", 0.5, 0.2, rim="palm", cap=None), m.box([0, 0.5, 0], [2.4, 0.12, 1.4], "mat", bottom=True)


def drying(m):
    """Fish and peppers on mats."""
    for x, z, p in ((-1.3, -0.8, "fish"), (1.2, -0.7, "apples"), (-1.2, 1.0, "hay"), (1.3, 1.1, "fish")):
        m.box([x, 0.05, z], [2.1, 0.1, 1.4], "mat"), m.box([x, 0.12, z], [1.7, 0.08, 1.05], p)


l.teach(cane=l.even((0.66, 0.58, 0.34), 0.7, 0.4, 0.4), boat_warm=l.boards((0.66, 0.50, 0.32), 0.3, False, 0.2))

FEW = [("hayrack", hayrack), ("fishrack", fishrack), ("tent", tent), ("sledge", sledge), ("long-boat", long_boat), ("wheel", wheel), ("jars", jars), ("shade", shade), ("salt", salt), ("pigeons", pigeons), ("bamboo", bamboo), ("mudwall", mudwall), ("shelter", shelter), ("drying", drying)]


def few():
    m = Land(1024, 414)
    m.cell, m.row = 10.0, 4
    for name, how in FEW:
        m.next(name), how(m)
    return m


MODELS = {"land-north": (north, "scenery"), "land-south": (south, "scenery"), "land-sun": (sun, "scenery"), "land-few": (few, "scenery")}
