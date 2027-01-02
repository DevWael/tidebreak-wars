"""What only Amber Estuary has: the church of logs under grey shingles with its bell in a tower beside it, a row of smoke houses black with tar, the house of those
who cut amber, and the place on the beach where sand is washed for it. No sign of a faith (docs/countries.md, Respect): on the tower turns a ship.
See docs/wind-and-leaves.md."""
import numpy as np

import land as l
from land import BACK, FRONT, LEFT, RIGHT, Land
from models import land_own  # noqa: F401  its paints
from models.land_homes import dormer, plain, pyramid

l.teach(amber=l.heap(((0.86, 0.50, 0.10), (0.98, 0.76, 0.28)), 0.09), log_silver=l.boards((0.56, 0.54, 0.50), 0.34, False, 0.5), shingle_silver=l.slates((0.50, 0.49, 0.46), (0.26, 0.34), 0.45, 0.1), tarred=l.slates((0.235, 0.215, 0.20), (0.30, 0.40), 0.12, 0.15), reed_gold=l.thatch((0.66, 0.54, 0.32), 0.22), wet_sand=l.even((0.42, 0.36, 0.27), 0.5, 0.3, 0.3),
        frame_amber=l.boards((0.80, 0.52, 0.16), 0.3, True, 0.35), frame_sea=l.boards((0.26, 0.42, 0.46), 0.3, True, 0.35), smoke_wood=l.boards((0.15, 0.125, 0.11), 0.26, True, 0.5), trough_water=l.even((0.20, 0.27, 0.27), 0.10))


def church(m):
    """Three roofs over each other, and a tower that stands on spread legs and leans to nobody."""
    with m.moved(2.2):
        l.hull(m, 9.4, 6.0, 3.6, 7.4, "log_silver"), l.roof(m, 9.4, 6.0, 3.6, 7.4, "shingle_silver", 0.7, 0.2, rim="timber", cap=None)
        # A lower roof goes around it like a skirt.
        for z, s in ((3.9, 1), (-3.9, -1)):
            m.solid([[[-5.3, 1.75, z + 0.9 * s], [5.3, 1.75, z + 0.9 * s], [5.3, 3.1, z - 0.9 * s], [-5.3, 3.1, z - 0.9 * s]][::s], [[-5.3, 1.6, z + 0.9 * s], [5.3, 1.6, z + 0.9 * s], [5.3, 1.75, z + 0.9 * s], [-5.3, 1.75, z + 0.9 * s]][::s]], ["shingle_silver", "timber"])
            for x in (-5.1, -2.6, 0, 2.6, 5.1):
                m.box([x, 0.8, z + 0.75 * s], [0.16, 1.7, 0.16], "timber")
        for x in (-2.9, 2.9):
            for s in (FRONT, BACK):
                l.window(m, s, 3.0, x, 1.0, 0.8, 1.3, "pane_small", "frame_amber")
        l.door(m, FRONT, 3.0, 0, "door_red", 1.5, 2.1, "frame_amber", 2)
        # A small turret over the ridge.
        m.box([1.6, 8.2, 0], [1.5, 2.2, 1.5], "log_silver")
        with m.moved(1.6):
            pyramid(m, 1.5, 1.5, 9.2, 11.6, "shingle_silver", 0.35)
    with m.moved(-5.6, 1.2):
        r = [[(-2.3, -0.8), (2.3, -0.8)], [(-1.5, 4.4), (1.5, 4.4)], [(-1.35, 7.2), (1.35, 7.2)]]
        rings = [[[a[0][0], a[0][1], -a[0][0]], [a[1][0], a[0][1], -a[0][0]], [a[1][0], a[0][1], a[0][0]], [a[0][0], a[0][1], a[0][0]]] for a in r]
        for low, high, paint in ((rings[0], rings[1], "shingle_silver"), (rings[1], rings[2], "log_silver")):
            m.solid([[low[(k + 1) % 4], high[(k + 1) % 4], high[k], low[k]] for k in range(4)], paint)
        m.box([0, 7.3, 0], [3.5, 0.18, 3.5], "timber", bottom=True)
        for x in (-1.45, 1.45):
            for z in (-1.45, 1.45):
                m.box([x, 8.3, z], [0.2, 2.0, 0.2], "timber")
        m.box([0, 7.75, 0], [3.1, 0.7, 3.1], "frame_sea"), m.lathe([0, 8.3, 0], [(0.5, 0), (0.42, 0.3), (0.24, 0.7), (0.05, 0.85)], "brass_tray", 10)
        pyramid(m, 3.0, 3.0, 9.3, 14.6, "shingle_silver", 0.55)
        m.tube([0, 14.3, 0], [0, 15.9, 0], 0.05, "timber", 4), m.box([0, 15.5, 0], [0.9, 0.16, 0.14], "frame_amber"), m.face([[-0.3, 15.6, 0], [0.35, 15.6, 0], [0.02, 16.3, 0]], "sail"), m.face([[0.35, 15.6, -0.01], [-0.3, 15.6, -0.01], [0.02, 16.3, -0.01]], "sail")
        l.door(m, FRONT, 1.95, 0, "door_wood", 1.0, 1.8, "frame_amber", 0)


def smoke(m):
    """Three smoke houses wall to wall, black with tar, each with an open ridge, and fish that hang before them."""
    for x, h, w in ((-3.9, 4.9, 3.6), (0, 5.6, 3.8), (3.9, 4.6, 3.6)):
        with m.moved(x):
            s = h - 2.3
            m.box([0, 1.0, 0], [w, 4.0, 5.2], "smoke_wood")
            p = lambda z, y, e=0.0: [[-w / 2 - 0.25, y, z], [w / 2 + 0.25, y, z]]
            for z in (1, -1):
                a, b = p(z * 3.0, 2.75), p(z * 0.35, h)
                m.solid([[a[0], a[1], b[1], b[0]][::z], [[a[0][0], a[0][1] - 0.16, a[0][2]], [a[1][0], a[1][1] - 0.16, a[1][2]], a[1], a[0]][::z]], ["tarred", "timber"])
            for e in (-1, 1):
                m.face([[e * w / 2, 2.9, 2.6], [e * w / 2, h - 0.1, 0.3], [e * w / 2, h - 0.1, -0.3], [e * w / 2, 2.9, -2.6]][::-e], "smoke_wood")
            m.box([0, h + 0.1, 0], [w - 0.7, 0.34, 0.5], "soot"), m.box([0, h + 0.42, 0], [w + 0.3, 0.10, 1.1], "tarred", bottom=True), m.note("flue", [0, h + 0.6, 0])
            l.door(m, FRONT, 2.6, -0.5, "door_wood", 0.9, 1.75, "frame_amber", 0), m.box([1.05, 1.9, 2.64], [0.6, 0.5, 0.08], "soot")
    for x in (-4.6, 0.3, 5.0):
        m.tube([x, -0.2, 4.9], [x, 2.3, 4.9], 0.07, "timber", 4)
    for y in (1.45, 2.2):
        m.tube([-4.8, y, 4.9], [5.2, y, 4.9], 0.04, "timber", 3)
        for x in np.arange(-4.3, 4.9, 0.95):
            m.box([x, y - 0.27, 4.9], [0.62, 0.46, 0.07], "fish")
    l.woodpile(m, -6.6, 0.4, 3.0, 1.3, np.pi / 2), l.barrel(m, 5.4, 3.6), l.barrel(m, 6.2, 3.1), l.crate(m, 6.3, 1.6, 0.8, 0.2)


def cutter(m):
    """Logs grey with age, frames and shutters in the yellow of amber, a loft with a balcony, and before the window what was cut."""
    plain(m, 8.6, 5.8, 3.2, 6.6, "log_silver", "reed_gold", over=0.75, thick=0.34, cap=None)
    for x in (-2.7, 0.2):
        l.window(m, FRONT, 2.9, x, 1.0, 1.0, 1.25, "pane_small", "frame_amber", "frame_sea")
    l.door(m, FRONT, 2.9, 2.6, "door_green", 1.05, 2.05, "frame_amber", 2)
    dormer(m, -1.2, 3.5, 3.0, 1.7, 0, 1.7, 1.3, "frame_amber", "reed_gold")
    for s in (LEFT, RIGHT):
        l.window(m, s, 4.3, 0, 1.0, 1.0, 1.2, "pane_small", "frame_amber", "frame_sea"), l.window(m, s, 4.3, 0, 3.7, 0.9, 1.0, "pane_small", "frame_amber")
        with m.moved(angle=s):
            m.solid([[[-0.9, 5.15, 4.42], [0.9, 5.15, 4.42], [0, 6.0, 4.42]]], "frame_amber")
    m.box([1.9, 5.9, -0.8], [0.8, 2.6, 0.8], "granite", top="soot"), m.note("flue", [1.9, 7.3, -0.8])
    m.box([-1.3, 0.78, 4.1], [2.6, 0.1, 0.9], "grey_wood", bottom=True)
    for x in (-2.4, -0.2):
        m.box([x, 0.35, 4.1], [0.1, 0.8, 0.7], "grey_wood")
    for x, r in ((-2.1, 0.30), (-1.3, 0.34), (-0.5, 0.26)):
        m.lathe([x, 0.84, 4.1], [(r, 0), (r * 0.8, 0.14), (0.03, 0.24)], "amber", 7)
    l.fence(m, (-4.6, 5.2), (1.2, 5.2), 0.9, "grey_wood")


def washers(m):
    """A pump and a trough on legs in which the sand runs, sieves, heaps of grey sand, and baskets with what was found."""
    for z in (-3.0, -1.0, 1.0, 3.0):
        y = 1.35 - 0.10 * z
        for x in (-0.55, 0.55):
            m.tube([x * 1.5, -0.6, z], [x, y, z], 0.06, "timber", 4)
    for x in (-0.5, 0.5):
        m.solid([[[x - 0.06, 1.95, -3.8], [x + 0.06, 1.95, -3.8], [x + 0.06, 1.15, 3.9], [x - 0.06, 1.15, 3.9]], [[x - 0.06, 1.95, -3.8], [x - 0.06, 1.15, 3.9], [x - 0.06, 0.75, 3.9], [x - 0.06, 1.55, -3.8]], [[x + 0.06, 1.15, 3.9], [x + 0.06, 1.95, -3.8], [x + 0.06, 1.55, -3.8], [x + 0.06, 0.75, 3.9]]], "log_silver")
    m.face([[-0.45, 1.72, -3.8], [-0.45, 0.92, 3.9], [0.45, 0.92, 3.9], [0.45, 1.72, -3.8]], "trough_water"), m.face([[-0.5, 1.5, -3.8], [0.5, 1.5, -3.8], [0.5, 0.72, 3.9], [-0.5, 0.72, 3.9]], "timber")
    m.box([0, 1.2, -4.6], [1.1, 2.6, 1.1], "log_silver"), m.tube([0, 2.5, -4.6], [0, 3.3, -4.6], 0.12, "iron_grey", 6), m.hose([[0, 3.2, -4.6], [0, 3.4, -5.3], [0, 2.7, -6.3]], 0.05, "timber", 4)
    for x, z, r, h in ((-3.0, -0.8, 1.9, 1.05), (-2.3, 2.1, 1.3, 0.7), (2.9, 2.6, 1.5, 0.6)):
        m.lathe([x, -0.15, z], [(r, 0), (r * 0.72, h * 0.55), (r * 0.25, h * 0.95), (0.03, h)], "wet_sand", 9)
    for x, z, a in ((2.3, -1.6, 0.3), (2.6, 0.4, -0.4), (-1.6, 4.3, 1.0)):
        with m.moved(x, z, a):
            m.box([0, 0.85, 0], [1.5, 0.22, 1.1], "frame_amber"), m.box([0, 0.97, 0], [1.3, 0.04, 0.9], "wet_sand")
            for u in (-0.65, 0.65):
                for v in (-0.45, 0.45):
                    m.tube([u, -0.2, v], [u, 0.8, v], 0.04, "timber", 3)
    for x, z in ((1.5, 4.0), (0.6, 4.9), (3.7, -0.9), (3.5, 0.9), (2.2, 4.8)):
        m.lathe([x, 0, z], [(0.30, 0), (0.40, 0.42)], "cane", 8), m.lathe([x, 0.36, z], [(0.36, 0), (0.25, 0.14), (0.02, 0.22)], "amber", 7)
    # Nets with a long handle, for what the surf brings, lean against a rail.
    for x in (-4.9, -2.2):
        m.tube([x, -0.2, -3.6], [x, 1.5, -3.6], 0.06, "timber", 4)
    m.tube([-5.2, 1.4, -3.6], [-1.9, 1.4, -3.6], 0.05, "timber", 4)
    for x in (-4.6, -3.7, -2.8):
        m.tube([x, 0, -2.7], [x, 3.3, -4.2], 0.035, "timber", 3), m.lathe([x, 3.1, -4.2], [(0.42, 0), (0.30, 0.25), (0.05, 0.5)], "net_green", 7)


AMBER = [("amber-church", church), ("amber-smoke", smoke), ("amber-house", cutter), ("amber-wash", washers)]


def amber():
    m = Land(1024, 733)
    m.cell, m.row = 24.0, 2
    for name, how in AMBER:
        m.next(name), how(m)
    return m


MODELS = {"land-amber": (amber, "scenery")}
