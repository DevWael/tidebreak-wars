"""What stands in the streets of a village: ovens, tables of the market, sacks, tubs of fish, rugs, tea, nets on a line. All of them share one small pair of
pictures. Each is as low and as plain as it can be, for a village is seen from far above. See docs/villages.md."""
import numpy as np

import land as l
from land import FRONT, Land
from models import land_afar, land_homes  # noqa: F401  their paints


def oven(m):
    """A dome of clay, its mouth black with soot, loaves on a board beside it."""
    m.box([0, 0.2, 0], [1.9, 0.9, 1.9], "clay"), m.lathe([0, 0.6, 0], [(0.86, 0), (0.80, 0.45), (0.50, 0.86), (0.04, 1.0)], "clay_pale", 10)
    m.face([[-0.3, 0.62, 0.90], [0.3, 0.62, 0.90], [0.26, 1.02, 0.80], [-0.26, 1.02, 0.80]], "soot")
    m.box([1.75, 0.5, 0.2], [0.8, 0.08, 1.5], "plank", bottom=True), m.box([1.75, 0.2, 0.2], [0.5, 0.6, 1.0], "clay"), m.box([1.75, 0.60, 0.2], [0.6, 0.12, 1.2], "bread", taper=(0.8, 0.9))


def bakehouse(m):
    """The oven of the north: a hut of stones with a flue and a roof, where the whole village bakes."""
    l.hull(m, 2.6, 2.8, 1.7, 2.7, "drywall"), l.roof(m, 2.6, 2.8, 1.7, 2.7, "slate_warm", 0.2, 0.14, cap=None)
    m.box([0, 2.7, -0.9], [0.7, 1.6, 0.7], "granite", top="soot"), m.face([[-0.45, 0.6, 1.43], [0.45, 0.6, 1.43], [0.45, 1.3, 1.43], [-0.45, 1.3, 1.43]], "soot")
    m.box([0, 0.5, 1.75], [1.5, 0.1, 0.6], "quoin", bottom=True), m.box([0.1, 0.6, 1.75], [1.1, 0.12, 0.4], "bread", taper=(0.9, 0.8))
    l.woodpile(m, 1.85, 0, 2.2, 1.0, np.pi / 2)


def board_(m, x=0.0, z=0.0, angle=0.0, long=2.2):
    """A board on two trestles."""
    with m.moved(x, z, angle):
        m.box([0, 0.76, 0], [long, 0.08, 1.0], "plank", bottom=True)
        for s in (-1, 1):
            m.box([s * long * 0.38, 0.37, 0], [0.1, 0.74, 0.8], "timber")


def greens(m):
    """Fruit and green things in flat baskets, and a melon heap on the ground."""
    board_(m)
    for x, p in ((-0.7, "apples"), (0, "leaves"), (0.7, "hay")):
        m.box([x, 0.88, 0], [0.62, 0.18, 0.8], "wicker", top=p)
    m.lathe([1.7, 0, 0.3], [(0.62, 0), (0.45, 0.3), (0.03, 0.46)], "leaves", 7), m.box([-1.6, 0.2, 0.3], [0.7, 0.4, 0.6], "wicker", top="apples")


def fishes(m):
    """Fish on a wet board, a tub, a pair of scales."""
    board_(m), m.box([0, 0.86, 0], [2.0, 0.12, 0.85], "fish"), m.lathe([-1.65, 0, 0.1], [(0.42, 0), (0.48, 0.55)], "plank_blue", 8, cap="fish"), m.lathe([1.65, 0, -0.1], [(0.42, 0), (0.48, 0.55)], "plank", 8, cap="water")


def cloths(m):
    """Bales of cloth, one unrolled over the edge."""
    board_(m)
    for x, p in ((-0.75, "cloth_white"), (-0.25, "carpet"), (0.25, "sail"), (0.75, "canvas_green")):
        m.box([x, 0.92, -0.1], [0.44, 0.24, 0.8], p)
    m.box([0.25, 0.55, 0.53], [0.44, 0.75, 0.05], "carpet", bottom=True)


def sacks(m):
    for x, z, y, a in ((0, 0, 0, 0.1), (0.85, 0.15, 0, -0.2), (0.4, 0.05, 0.46, 0.05), (-0.75, 0.5, 0, 0.5)):
        with m.moved(x, z, a, y):
            m.box([0, 0.24, 0], [0.84, 0.48, 0.56], "cloth_white" if y else "wicker", taper=(0.82, 0.7))


def tubs(m):
    for x, z, p in ((0, 0, "fish"), (1.0, 0.25, "water"), (0.35, 0.95, "fish")):
        m.lathe([x, 0, z], [(0.40, 0), (0.46, 0.5)], "plank", 8, cap=p)


def rugs(m):
    """Carpets that air over a pole."""
    for x in (-1.7, 1.7):
        m.tube([x, -0.2, 0], [x, 1.5, 0], 0.06, "timber", 4)
    m.tube([-1.8, 1.45, 0], [1.8, 1.45, 0], 0.05, "timber", 4)
    for x, p, h in ((-0.95, "carpet", 1.05), (0.1, "cloth_red", 0.9), (1.05, "tent", 1.0)):
        m.box([x, 1.5 - h / 2, 0], [0.9, h, 0.14], p, bottom=True)


def tea(m):
    """A low table with a tray, and three stools around it."""
    m.tube([0, 0, 0], [0, 0.66, 0], 0.07, "timber", 4), m.disc([0, 0.68, 0], [0, 1, 0], 0.5, "brass_tray", 9)
    for a in (0.4, 2.5, 4.5):
        m.box([1.0 * np.cos(a), 0.22, 1.0 * np.sin(a)], [0.44, 0.44, 0.44], "mat")


def netline(m):
    """Nets on a line between three poles, as long as a boat."""
    for x in (-3.2, 0, 3.2):
        m.tube([x, -0.3, 0], [x, 2.35, 0], 0.07, "grey_wood", 4)
    for x, p in ((-1.6, "net_green"), (1.6, "net_rust")):
        a = np.linspace(-1.5, 1.5, 5)
        rows = np.array([[[x + k, 2.25 - 0.22 * (1 - (k / 1.5) ** 2), 0.03] for k in a], [[x + k, 0.55 + 0.18 * np.sin(k * 3 + x), 0.30 + 0.1 * np.cos(k * 4)] for k in a]])
        m.sheet(rows[::-1], p, crease=70), m.sheet(rows - [0, 0, 0.05], p, crease=70)


def repair(m):
    """A small boat on two trestles, its bottom to the sky, half of it new paint."""
    for x in (-1.1, 1.1):
        m.box([x, 0.35, 0], [0.12, 0.7, 1.5], "timber")
    ks = np.linspace(-1, 1, 7)
    rows = np.array([[[2.1 * k, 0.7 + b * 0.75 - 0.25 * abs(k) ** 3, 0.8 * a * (1 - abs(k) ** 2.6 * 0.9)] for a, b in ((-1, 0), (-0.85, 0.6), (0, 1), (0.85, 0.6), (1, 0))] for k in ks])
    m.sheet(rows[:4], "plank_blue", crease=60), m.sheet(rows[3:], "plank", crease=60), m.lathe([1.7, 0, 1.3], [(0.18, 0), (0.18, 0.36)], "tar", 7, cap="paint_blue")


def handcart(m):
    m.box([0, 0.72, 0], [1.1, 0.12, 1.9], "plank", bottom=True), m.box([0, 0.98, -0.1], [1.0, 0.42, 1.5], "wicker", top="leaves")
    for x in (-0.66, 0.66):
        m.disc([x + 0.05 * np.sign(x), 0.46, 0], [np.sign(x), 0, 0], 0.46, "timber", 9), m.tube([x * 0.7, 0.72, 0.9], [x * 0.7, 0.55, 2.1], 0.05, "timber", 4)


def chopping(m):
    """Firewood: a round stack as they build it in the north, a block and what was split today."""
    m.lathe([0, 0, 0], [(1.15, -0.1), (1.2, 0.9), (0.95, 1.35), (0.05, 1.75)], ["ends", "bark", "bark"], 11), m.lathe([1.75, 0, 0.6], [(0.34, 0), (0.32, 0.5)], "bark", 8, cap="cut_wood")
    for x, z, a in ((1.5, 1.4, 0.4), (2.1, 1.2, -0.5), (1.2, 1.5, 1.2)):
        with m.moved(x, z, a):
            m.box([0, 0.09, 0], [0.62, 0.18, 0.2], "cut_wood")


def pots_(m):
    """Flowers and herbs in old tins and pots, as they stand beside a door."""
    for x, z, r, p in ((-0.6, 0, 0.26, "leaves"), (0, 0.1, 0.3, "blossom"), (0.62, 0, 0.24, "leaves")):
        m.lathe([x, 0, z], [(r * 0.7, 0), (r, r * 1.4)], "pot", 7), m.lathe([x, r * 1.3, z], [(r * 0.9, 0), (r * 1.3, r), (0.03, r * 2.1)], p, 6)


def grain(m):
    """Grain and peppers that dry on mats in the sun."""
    for x, p in ((-1.05, "hay"), (1.05, "apples")):
        m.box([x, 0.03, 0], [1.9, 0.12, 1.5], "mat"), m.box([x, 0.10, 0], [1.5, 0.08, 1.1], p)


def canopy(m, cloth="awning_nile", y=3.1):
    """A cloth over the market, tied to four poles of different height, so that it hangs like a sail."""
    top = np.array([[[-3.0, y + 0.3, -2.3], [0, y - 0.15, -2.1], [3.0, y, -2.4]], [[-2.8, y - 0.2, 0], [0, y - 0.45, 0], [2.9, y - 0.3, 0]], [[-3.1, y - 0.1, 2.3], [0, y - 0.4, 2.1], [3.0, y - 0.6, 2.4]]])
    m.sheet(top[::-1], cloth, crease=70), m.sheet(top - [0, 0.05, 0], cloth, crease=70)
    for x, z, h in ((-3.0, -2.3, 0.3), (3.0, -2.4, 0.0), (-3.1, 2.3, -0.1), (3.0, 2.4, -0.6)):
        m.tube([x * 1.03, -0.3, z * 1.03], [x, y + h + 0.15, z], 0.07, "timber", 4)


def canopy_b(m):
    canopy(m, "awning_clay", 3.5)



def channel(m):
    """Four metres of a ditch between banks of mud, as it brings water to the gardens of a village."""
    for s in (-1, 1):
        m.box([0, -0.25, s * 0.95], [4.2, 0.62, 0.75], "mud_bank", taper=(1.0, 0.45), bevel=0.05)
    m.face([[-2.1, 0.17, 0.72], [2.1, 0.17, 0.72], [2.1, 0.17, -0.72], [-2.1, 0.17, -0.72]], "ditch_water")
    for x, z in ((-1.5, 1.0), (0.4, -1.05), (1.6, 1.05)):
        for a in (0.3, 1.9):
            dx, dz = 0.34 * np.cos(a), 0.34 * np.sin(a)
            m.face([[x - dx, 0.2, z - dz], [x + dx, 0.2, z + dz], [x + dx * 1.5, 0.85, z + dz * 1.5], [x - dx * 1.5, 0.85, z - dz * 1.5]], "clover"), m.face([[x + dx, 0.2, z + dz], [x - dx, 0.2, z - dz], [x - dx * 1.5, 0.85, z - dz * 1.5], [x + dx * 1.5, 0.85, z + dz * 1.5]], "clover")


def plot(m):
    """A bed of clover and one of greens, each with a low rim of mud that holds the water."""
    m.box([0, -0.2, 0], [7.0, 0.42, 5.2], "mud_bank", taper=(0.97, 0.95))
    for x, w, p in ((-1.65, 3.1, "clover"), (1.75, 2.9, "clover_young")):
        m.box([x, 0.15, 0], [w, 0.34, 4.5], p, taper=(0.96, 0.96), bevel=0.05)


STREET = [("oven", oven), ("bakehouse", bakehouse), ("greens", greens), ("fishes", fishes), ("cloths", cloths), ("sacks", sacks), ("tubs", tubs), ("rugs", rugs), ("tea", tea), ("netline", netline), ("repair", repair), ("handcart", handcart), ("chopping", chopping), ("flowerpots", pots_), ("grain", grain), ("canopy", canopy), ("canopy-b", canopy_b), ("channel", channel), ("plot", plot)]
l.teach(mud_bank=l.even((0.40, 0.30, 0.20), 0.9), ditch_water=l.even((0.16, 0.36, 0.34), 0.12), clover=l.heap(((0.20, 0.38, 0.11), (0.34, 0.54, 0.18)), 0.2), clover_young=l.heap(((0.30, 0.44, 0.16), (0.46, 0.58, 0.24)), 0.3), awning_clay=l.stripes((0.64, 0.44, 0.32), (0.80, 0.72, 0.58), 0.8), brass_tray=l.even((0.70, 0.60, 0.36), 0.4))


def street():
    m = Land(1024, 561)
    m.cell, m.row = 8.0, 5
    for name, how in STREET:
        m.next(name), how(m)
    return m


MODELS = {"land-street": (street, "scenery")}
