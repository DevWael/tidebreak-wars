"""What only stands along the Nile: a dovecote of clay with its pegs, a sakia that an ox turns, a shaduf, a donkey with its cart, a coffee house, and a
felucca at the bank. See docs/rich-land.md."""
import numpy as np

import land as l
from land import BACK, FRONT, LEFT, RIGHT, Land
from models import land_afar  # noqa: F401  its paints: clay, limed, mat, palm
from models.land_things import cart

TURN = np.linspace(0, 2 * np.pi, 9)[:-1]


def beast(m, x, z, size, coat, ears=0.0, horns=False):
    """An animal on four legs that looks along z."""
    at = lambda a, b, c: [x + a * size, b * size, z + c * size]
    m.loft([[[x + size * (0.30 * w * np.cos(a)), size * (1.12 + up + 0.32 * w * np.sin(a)), z + size * c] for a in TURN] for c, w, up in ((-0.85, 0.55, 0.06), (-0.6, 1.0, 0.02), (0, 1.08, -0.04), (0.5, 0.95, 0.02), (0.8, 0.5, 0.12))], coat)
    m.tube(at(0, 1.2, 0.68), at(0, 1.62, 1.12), 0.15 * size, coat, 6), m.tube(at(0, 1.66, 1.02), at(0, 1.40, 1.52), 0.12 * size, coat, 6)
    for s in (-1, 1):
        for c in (-0.62, 0.55):
            m.tube(at(s * 0.17, 0.95, c), at(s * 0.17, 0, c), 0.065 * size, coat, 5)
        if ears:
            m.tube(at(s * 0.07, 1.72, 1.02), at(s * 0.14, 1.72 + ears, 0.98), 0.045 * size, coat, 4)
        if horns:
            m.tube(at(s * 0.08, 1.74, 1.08), at(s * 0.36, 1.80, 0.86), 0.04 * size, "soot", 4)


def dove(m):
    """Two towers on one house of clay. The pegs are perches, and one climbs on them."""
    m.box([0, 1.0, 0], [5.0, 3.6, 3.2], "clay", taper=(0.94, 0.92), bevel=0.05)
    l.door(m, FRONT, 1.62, 0, "door_wood", 0.9, 1.8, None, 0)
    for x, high in ((-1.2, 1.0), (1.25, 0.84)):
        row = lambda y: np.interp(y, [2.6, 4.4, 6.4, 8.0, 8.9], [1.12, 1.10, 0.86, 0.48, 0.12])
        m.lathe([x, 0, 0], [(row(y), 2.6 + (y - 2.6) * high) for y in (2.6, 4.4, 6.4, 8.0, 8.9)], "clay", 12)
        for k, y in enumerate((3.4, 4.5, 5.6, 6.7)):
            for a in np.linspace(0, 2 * np.pi, 7)[:-1] + k * 0.5:
                d, h = np.array([np.cos(a), 0, np.sin(a)]), 2.6 + (y - 2.6) * high
                m.tube(np.array([x, h, 0]) + d * (row(y) - 0.1), np.array([x, h, 0]) + d * (row(y) + 0.42), 0.045, "timber", 4)
                with m.only(0, 2):
                    e = np.array([np.cos(a + 0.5), 0, np.sin(a + 0.5)])
                    m.box(np.array([x, h + 0.35, 0]) + e * (row(y + 0.35) - 0.04), [0.24, 0.24, 0.24], "soot")


def sakia(m):
    """The ox goes round, the flat wheel turns the upright one, and its pots bring the water up."""
    m.lathe([0, 0, 0], [(3.3, -0.6), (3.2, 0.32), (0.02, 0.36)], ["clay", "clay"], 16)
    m.tube([0, 0.3, 0], [0, 2.5, 0], 0.13, "timber", 6), m.disc([0, 1.0, 0], [0, 1, 0], 1.25, "grey_wood", 14), m.disc([0, 0.9, 0], [0, -1, 0], 1.25, "grey_wood", 14)
    for a in np.linspace(0, 2 * np.pi, 15)[:-1]:
        m.box([1.25 * np.cos(a), 0.95, 1.25 * np.sin(a)], [0.16, 0.3, 0.16], "timber")
    m.tube([0, 1.9, 0], [2.3, 1.35, 0.4], 0.07, "timber", 5)
    with m.moved(y=0.33):
        beast(m, 2.35, 0.1, 0.95, "ox", horns=True)
    for x in (-3.4, -2.9):
        for a in np.linspace(0, 2 * np.pi, 13)[:-1]:
            b = a + np.pi / 6
            m.tube([x, 0.9 + 1.5 * np.cos(a), 1.5 * np.sin(a)], [x, 0.9 + 1.5 * np.cos(b), 1.5 * np.sin(b)], 0.07, "timber", 4)
    for a in np.linspace(0, 2 * np.pi, 13)[:-1]:
        m.tube([-3.45, 0.9 + 1.5 * np.cos(a), 1.5 * np.sin(a)], [-2.85, 0.9 + 1.5 * np.cos(a), 1.5 * np.sin(a)], 0.13, "jar", 6)
    m.tube([-3.6, 0.9, 0], [-1.2, 0.9, 0], 0.08, "timber", 5), m.box([-3.15, 0.2, -2.6], [0.7, 0.5, 3.0], "clay", top="water")
    for z in (-1.75, 1.75):
        m.box([-3.15, 0.7, z], [0.9, 2.4, 0.35], "clay")


def shaduf(m):
    """A beam with a stone at one end and a bucket at the other."""
    for x in (-0.6, 0.6):
        m.box([x, 0.9, 0], [0.36, 2.6, 0.42], "clay", taper=(0.7, 0.7))
    m.tube([-0.7, 2.1, 0], [0.7, 2.1, 0], 0.07, "timber", 5), m.tube([0, 1.35, -1.9], [0, 3.6, 3.4], 0.07, "timber", 5)
    m.lathe([0, 0.95, -1.95], [(0.2, 0), (0.46, 0.3), (0.32, 0.7)], "clay", 8, cap="clay"), m.tube([0, 3.6, 3.4], [0, 0.75, 3.4], 0.025, "timber", 3)
    m.lathe([0, 0.3, 3.4], [(0.2, 0), (0.32, 0.5)], "tar", 8, cap="water"), m.box([1.9, 0.12, 1.8], [2.6, 0.4, 0.6], "clay", top="water")


def donkey(m):
    with m.moved(z=-1.4):
        cart(m, False)
        m.box([0, 1.4, 0.1], [1.45, 0.7, 2.5], "clover_heap", taper=(0.8, 0.85), bevel=0.12)
    beast(m, 0, 1.95, 0.88, "donkey", ears=0.34)


def cafe(m):
    """A house with an awning over the street, and small tables with trays under it. 10 x 6 m."""
    m.box([0, 1.4, -1.6], [8.4, 5.6, 3.6], "limed", top="clay_pale"), m.box([0, 4.4, -1.6], [8.6, 0.5, 3.8], "limed", top="clay_pale")
    with m.moved(z=-1.6):
        for x in (-2.8, 0, 2.8):
            l.door(m, FRONT, 1.8, x, "door_blue", 1.5, 2.4, "plank_white", 0)
        for x in (-2.8, 2.8):
            l.window(m, LEFT if x < 0 else RIGHT, 4.2, 0, 1.0, 1.2, 1.3, trim="plank_blue")
    top = np.array([[[-4.2, 3.35, 0.2], [4.2, 3.35, 0.2]], [[-4.2, 2.55, 3.1], [4.2, 2.55, 3.1]]])
    m.sheet(top[::-1], "awning_nile", crease=70), m.sheet(top - [0, 0.06, 0], "awning_nile", crease=70)
    for x in (-4.1, 0, 4.1):
        m.tube([x, 0, 3.0], [x, 2.6, 3.0], 0.05, "timber", 4)
    for x, z in ((-2.9, 1.7), (-0.9, 2.2), (1.4, 1.6), (3.1, 2.3), (-1.9, 4.2), (2.1, 4.3)):
        m.tube([x, 0, z], [x, 0.72, z], 0.05, "timber", 4), m.disc([x, 0.74, z], [0, 1, 0], 0.42, "brass_tray", 10)
        for a in (0.4, 2.6, 4.4):
            m.box([x + 0.8 * np.cos(a), 0.24, z + 0.8 * np.sin(a)], [0.42, 0.46, 0.42], "mat")


def felucca(m):
    """At the bank with its high sail."""
    rows = []
    for k in np.linspace(-1, 1, 9):
        w, top = 1.25 * (1 - abs(k) ** 2.8 * (0.96 if k > 0 else 0.45)), 0.95 + 0.45 * max(k, 0) ** 2
        rows.append([[w * a, top * b + 0.30 * abs(k) ** 3 * (1 - b), 4.4 * k] for a, b in ((-1, 1), (-0.86, 0.35), (0, 0), (0.86, 0.35), (1, 1))])
    rows = np.array(rows)
    m.sheet(rows, "hull_nile", crease=60), m.sheet((rows * [0.9, 1, 0.97] + [0, 0.12, 0])[:, ::-1], "boat_warm", crease=60)
    m.face([[-1.1, 0.95, -4.3], [-0.0, 0.95, -4.4], [0.0, 0.1, -4.4]], "hull_nile")
    m.box([0, 0.75, -2.6], [2.0, 0.08, 1.4], "boat_warm"), m.box([0, 0.75, 0.4], [2.2, 0.08, 0.4], "boat_warm")
    m.tube([0, 0.2, 1.2], [0, 5.6, 1.0], 0.10, "timber", 6), m.tube([0.1, 1.6, 3.9], [0.1, 9.6, -2.2], 0.07, "timber", 5)
    lean = []
    for t in np.linspace(0, 1, 6):
        a, b = np.array([0.12, 1.7 + 7.8 * t, 3.8 - 5.9 * t]), np.array([0.12, 1.5 + 7.9 * t ** 1.25, 3.4 - 5.5 * t - 2.7 * np.sin(np.pi * t ** 0.62) ** 0.8])
        lean.append([a * (1 - s) + b * s + [0.55 * np.sin(np.pi * s) * np.sin(np.pi * min(1, t + 0.12)), 0, 0] for s in (0, 0.35, 0.7, 1)])
    lean = np.array(lean)
    m.sheet(lean, "sail_nile", crease=80), m.sheet(lean[::-1] - [0.02, 0, 0], "sail_nile", crease=80)


l.teach(ox=l.even((0.40, 0.29, 0.20), 0.9, 0.3, 0.5), donkey=l.even((0.50, 0.47, 0.43), 0.95, 0.25, 0.4), clover_heap=l.heap(((0.52, 0.46, 0.27), (0.64, 0.56, 0.34)), 0.2), awning_nile=l.stripes((0.66, 0.61, 0.48), (0.40, 0.47, 0.43), 0.55),
        brass_tray=l.even((0.70, 0.60, 0.36), 0.4), hull_nile=l.boards((0.42, 0.50, 0.50), 0.3, False, 0.3), sail_nile=l.even((0.80, 0.77, 0.68), 0.95, 0.14, 1.4))

NILE = [("dove", dove), ("sakia", sakia), ("shaduf", shaduf), ("donkey", donkey), ("cafe", cafe), ("felucca", felucca)]


def nile():
    m = Land(1024, 517)
    m.cell, m.row = 14.0, 3
    for name, how in NILE:
        m.next(name), how(m)
    return m


MODELS = {"land-nile": (nile, "scenery")}
