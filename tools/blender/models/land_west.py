"""Houses of the western coasts (Storm Coast, Bay of the Mount): walls of granite and lime, roofs of slate and reed, harbour houses in colour.
Each stands in for a house of the maps with the same ground: norman-a 8 x 8 m, norman-b 12 x 8, farmhouse 16 x 8, fishing-hut 8 x 6. See docs/rich-land.md."""
import numpy as np

import land as l
from land import BACK, FRONT, LEFT, RIGHT, Land


def harbour(m, wall, shutters, door_, roof_, gable_front=True, board=None, dormers=1):
    """A narrow, high house at the water, its gable to the street."""
    turn_ = np.pi / 2 if gable_front else 0
    wide, deep, eave, ridge = 6.4, 7.2, 5.8, 9.0
    with m.moved(angle=turn_):
        l.hull(m, deep if gable_front else wide, wide if gable_front else deep, eave, ridge, wall)
        l.roof(m, deep if gable_front else wide, wide if gable_front else deep, eave, ridge, roof_)
    half = deep / 2
    for x in (-1.9, 0.0, 1.9):
        l.window(m, FRONT, half, x, 3.5, 0.95, 1.35, "pane_small", shutters=shutters if x else None, box="leaves" if x == 0 else None)
    l.window(m, FRONT, half, 0, 6.35, 0.9, 1.1, "pane_white")
    l.door(m, FRONT, half, -1.7, door_, steps=2)
    l.window(m, FRONT, half, 0.95, 0.9, 2.5, 1.5, "pane_small", box=None)
    if board:
        with m.only(0, 2):
            m.box([0.95, 2.82, half + 0.12], [3.0, 0.46, 0.14], board)
            m.solid([[[-0.5, 2.3, half + 1.35], [2.4, 2.3, half + 1.35], [2.4, 2.75, half + 0.1], [-0.5, 2.75, half + 0.1]]], "cloth_red")
    for x in (-1.8, 1.4):
        l.window(m, BACK, half, x, 3.6, 0.9, 1.2)
        l.window(m, BACK, half, x, 1.0, 0.9, 1.2)
    for side in (LEFT, RIGHT):
        l.window(m, side, wide / 2, 0.8, 3.5, 0.85, 1.2)
        l.window(m, side, wide / 2, -1.9, 1.1, 0.85, 1.2)
    l.chimney(m, 0.0, -half + 0.6, ridge - 1.4, ridge + 1.3, 1.3, 0.8)


def a1(m):
    harbour(m, "lime_pink", "plank_white", "door_blue", "slate", board="paint_blue")
    l.barrel(m, 3.0, 4.2), l.crate(m, 2.1, 4.35, 0.8, 0.3)


def a2(m):
    """A low house under reed, white, with a small garden wall and roses."""
    l.hull(m, 7.4, 5.8, 2.9, 6.9, "lime_white")
    l.roof(m, 7.4, 5.8, 2.9, 6.9, "reed", 0.55, 0.42, rim="reed", cap=None)
    m.tube([-4.2, 7.18, 0], [4.2, 7.18, 0], 0.30, "reed_new", 6)
    for x in (-2.3, 2.3):
        l.window(m, FRONT, 2.9, x, 0.95, 1.0, 1.1, "pane_green", shutters="plank_green")
    l.door(m, FRONT, 2.9, 0.1, "door_green", hood="reed")
    l.window(m, BACK, 2.9, -1.4, 1.0, 0.8, 1.0), l.window(m, RIGHT, 3.7, 0.4, 3.5, 0.8, 0.9), l.window(m, LEFT, 3.7, -0.5, 3.5, 0.8, 0.9)
    l.chimney(m, -3.1, 0, 5.9, 8.6, 0.8, 1.0, "lime_white"), l.chimney(m, 3.1, 0, 5.9, 8.4, 0.8, 0.9, "lime_white", 1)
    for a, b in (((-4.6, 5.2), (-0.7, 5.2)), ((0.9, 5.2), (4.6, 5.2))):
        m.box([(a[0] + b[0]) / 2, 0.05, 5.2], [b[0] - a[0], 1.5, 0.42], "drywall")
    for x in (-4.6, 4.6):
        m.box([x, 0.05, 3.6], [0.42, 1.5, 3.4], "drywall")
    with m.only(0, 2):
        for x, z, r in ((-3.6, 4.3, 0.55), (-2.2, 4.5, 0.42), (2.4, 4.4, 0.5), (3.6, 4.2, 0.62)):
            m.lathe([x, 0, z], [(r * 0.7, 0), (r, r * 0.7), (r * 0.55, r * 1.5), (0.02, r * 1.75)], "blossom" if x < -3 or x > 3 else "leaves", 7)


def a3(m):
    """Granite, two floors, a roof to all sides, and a kitchen that was built on later."""
    l.hull(m, 7.2, 6.6, 5.0, 5.0, "granite")
    l.hip(m, 7.2, 6.6, 5.0, 8.0, "slate_warm", share=0.7)
    for x in (-2.3, 0, 2.3):
        l.window(m, FRONT, 3.3, x, 3.2, 0.95, 1.35, shutters="plank_blue" if x else None)
        if x:
            l.window(m, FRONT, 3.3, x, 0.9, 1.0, 1.35, shutters="plank_blue")
    l.door(m, FRONT, 3.3, 0, "door_blue", hood="slate_warm", steps=2)
    for x in (-2.0, 2.0):
        l.window(m, BACK, 3.3, x, 3.2, 0.9, 1.2)
    l.window(m, LEFT, 3.6, 0.4, 3.2, 0.9, 1.2), l.window(m, RIGHT, 3.6, 0.8, 3.3, 0.9, 1.2)
    l.chimney(m, -2.9, 0.4, 5.2, 9.3), l.chimney(m, 2.6, -0.9, 5.2, 9.0, pots=1)
    with m.moved(3.6, -0.9, RIGHT):
        l.leanto(m, 3.4, 1.7, 3.0, 2.2, "lime_cream", "slate")
    l.barrel(m, 4.3, 1.6, paint="tar")
    with m.moved(-4.3, -0.6, LEFT):
        l.woodpile(m, 0, 0, 3.0, 1.2, cover="iron_grey")


def a4(m):
    """Brick and red tiles, a gable with steps, a bay window."""
    l.hull(m, 6.8, 7.0, 4.9, 8.5, "brick")
    l.roof(m, 6.8, 7.0, 4.9, 8.5, "tile_red", 0.3)
    for s in (-1, 1):
        for k in range(5):
            y = 4.9 + (8.5 - 4.9) * k / 4.6
            m.box([s * 3.42, y + 0.32, 0], [0.42, 0.9, 7.0 * (1 - k / 5) + 0.35], "brick", top="quoin")
    m.box([1.5, 1.4, 3.75], [2.3, 3.2, 1.0], "plank_white", top="lead", taper=(0.92, 0.9))
    m.face([[0.5, 1.0, 4.27], [2.5, 1.0, 4.27], [2.46, 2.5, 4.23], [0.54, 2.5, 4.23]], "pane_small")
    l.door(m, FRONT, 3.5, -1.8, "door_green", steps=2)
    for x in (-1.8, 1.5):
        l.window(m, FRONT, 3.5, x, 3.35, 1.0, 1.2, "pane_small")
        l.window(m, BACK, 3.5, x, 3.2, 0.9, 1.2), l.window(m, BACK, 3.5, x, 0.9, 0.9, 1.2)
    l.dormer(m, -0.1, 5.75, 2.75, 2.0, 0, 1.5, 1.2, "plank_white", "tile_red")
    l.window(m, LEFT, 3.4, 1.4, 1.0), l.window(m, RIGHT, 3.4, -1.0, 1.0)
    l.chimney(m, 1.9, -0.8, 6.6, 9.9, 0.9, 0.9, "brick")
    with m.only(0, 2):
        l.fence(m, (-3.4, 5.4), (0.6, 5.4), 0.9, "plank_white"), l.fence(m, (-3.4, 3.7), (-3.4, 5.4), 0.9, "plank_white")
    m.lathe([-2.7, 0, 4.7], [(0.4, 0), (0.62, 0.6), (0.2, 1.3)], "leaves", 7)


def h1(m):
    """The loft for nets: tarred boards, a wide gate, a beam to lift things."""
    with m.moved(angle=np.pi / 2):
        l.hull(m, 5.6, 6.6, 3.4, 6.6, "tar")
        l.roof(m, 5.6, 6.6, 3.4, 6.6, "iron_grey", 0.3, 0.14)
    l.door(m, FRONT, 2.8, -0.9, "plank_blue", 2.4, 2.7, None, 0)
    l.window(m, FRONT, 2.8, 2.0, 1.1, 0.9, 1.0, "pane_white", None)
    with m.moved(angle=FRONT):
        m.face([[-0.7, 3.9, 2.84], [0.7, 3.9, 2.84], [0.7, 5.5, 2.84], [-0.7, 5.5, 2.84]], "plank_white")
        m.box([0, 6.15, 3.5], [0.2, 0.22, 1.9], "timber")
        with m.only(0, 1):
            m.tube([0, 6.05, 4.2], [0, 3.4, 4.2], 0.03, "rope", 4)
    l.window(m, LEFT, 3.3, 1.0, 1.4, 0.9, 0.9, trim=None), l.window(m, RIGHT, 3.3, -1.0, 1.4, 0.9, 0.9, trim=None)
    m.box([2.6, 0.45, 3.5], [1.8, 1.0, 1.0], "net_green", taper=(0.7, 0.6), bevel=0.05)
    for n in range(3):
        l.crate(m, -3.0 + 0.1 * n, 3.3 + 0.1 * n, 0.8, 0.1 * n, 0.64 * n, "plank_blue" if n == 1 else "plank")


def h2(m):
    """A small house in colour, with a bench at its door and pots for lobsters."""
    l.hull(m, 6.6, 4.8, 2.9, 5.4, "lime_blue")
    l.roof(m, 6.6, 4.8, 2.9, 5.4, "slate", 0.3)
    l.door(m, FRONT, 2.4, 0.9, "door_red")
    l.window(m, FRONT, 2.4, -1.5, 1.0, 1.1, 1.15, shutters="plank_white", box="blossom")
    l.window(m, BACK, 2.4, 1.2, 1.1, 0.9, 1.0), l.window(m, LEFT, 3.3, 0, 1.1, 0.8, 1.0), l.window(m, RIGHT, 3.3, 0.4, 1.1, 0.8, 1.0)
    l.chimney(m, 2.7, 0, 4.4, 6.7, 0.7, 0.9, "lime_blue", 1)
    with m.only(0, 2):
        m.box([-1.5, 0.45, 2.85], [1.8, 0.1, 0.42], "grey_wood")
        for n, (x, y) in enumerate(((2.6, 0), (3.4, 0), (3.0, 0.52))):
            m.tube([x, 0.28 + y, 2.6], [x, 0.28 + y, 3.5], 0.33, "wicker", 7)
    with m.moved(-3.3, -0.4, LEFT):
        l.leanto(m, 3.0, 1.2, 2.4, 1.8, "tar", "iron_grey")


def h3(m):
    """An old hull, turned over and tarred: a shed of the fishermen."""
    ribs = []
    for t in np.linspace(-1, 1, 7):
        w = 2.55 * (1 - 0.42 * max(0, t) ** 2 * 1.6 - 0.28 * max(0, -t) ** 3)
        top = 3.5 + 0.35 * t * t
        ribs.append([[w * np.sin(a), top * np.cos(a) ** 0.8 if np.cos(a) > 0 else 0.0, 3.9 * t] for a in np.linspace(-np.pi / 2, np.pi / 2, 9)])
    ribs = np.array(ribs)
    ribs[:, [0, -1], 1] = -0.8
    m.sheet(ribs[:, ::-1], "tar", crease=50)
    for k, z in ((-1, 1), (0, -1)):
        ring = ribs[k]
        m.face(ring[::-1] if z > 0 else ring, "plank_green" if z > 0 else "plank")
    m.tube([0, 3.72, -4.0], [0, 3.95, 4.0], 0.12, "timber", 5)
    with m.moved(z=0.2):
        l.door(m, FRONT, 3.75, 0, "door_wood", 1.1, 1.9, "timber", 0)
    with m.only(0, 2):
        m.box([1.9, 0.35, 4.1], [1.0, 0.8, 0.8], "net_rust", taper=(0.6, 0.6))
        m.tube([-1.7, 0, 4.3], [-1.2, 2.4, 3.6], 0.05, "grey_wood", 4)
        m.tube([-2.0, 0, 4.3], [-1.4, 2.3, 3.6], 0.05, "grey_wood", 4)
    m.tube([0.9, 2.6, -2.0], [0.9, 4.6, -2.0], 0.13, "iron_dark", 6)


def b1(m):
    """The long house: people at one end, cows at the other."""
    l.hull(m, 11.4, 6.4, 3.0, 6.6, "granite_warm")
    l.roof(m, 11.4, 6.4, 3.0, 6.6, "slate", 0.32)
    for x, k in ((-4.6, 1), (-1.6, 1), (0.6, 0)):
        l.window(m, FRONT, 3.2, x, 1.0, 0.95, 1.15, shutters="plank_blue" if k else None)
    l.door(m, FRONT, 3.2, -3.1, "door_blue"), l.door(m, FRONT, 3.2, 3.4, "door_wood", 2.0, 2.3, "quoin", 0)
    for x in (-3.6, -0.6):
        l.dormer(m, x, 3.3, 2.75, 2.2, 0, 1.4, 1.1, "granite_warm", "slate")
    for x in (-3.5, 0.5, 3.5):
        l.window(m, BACK, 3.2, x, 1.2, 0.8, 0.9)
    l.window(m, RIGHT, 5.7, 0, 3.6, 0.8, 0.9, "door_wood"), l.window(m, LEFT, 5.7, 0, 3.4, 0.8, 1.0)
    l.chimney(m, -5.2, 0, 5.4, 8.2, 0.8, 1.2), l.chimney(m, 1.4, 0, 6.0, 8.0, 0.8, 0.9, pots=1)
    with m.moved(5.7, -0.3, RIGHT):
        l.leanto(m, 4.8, 1.6, 2.7, 1.9, "tar", "iron_red")
    l.woodpile(m, 1.9, 3.7, 1.7, 0.9)
    m.box([5.0, 0.2, 4.2], [1.6, 0.7, 1.3], "dung", taper=(0.6, 0.6), bevel=0.05)


def b2(m):
    """The inn: white, three windows in the roof, a sign, tables before the door."""
    l.hull(m, 11.0, 6.8, 4.9, 8.4, "lime_white")
    l.roof(m, 11.0, 6.8, 4.9, 8.4, "slate_dark", 0.35)
    for x in (-4.2, -1.6, 1.4, 4.2):
        l.window(m, FRONT, 3.4, x, 3.15, 0.95, 1.25, shutters="plank_red")
        if x != 1.4:
            l.window(m, FRONT, 3.4, x, 0.9, 1.15, 1.35, "pane_small", box="blossom")
        l.window(m, BACK, 3.4, x, 3.1, 0.85, 1.15), l.window(m, BACK, 3.4, x + 0.3, 1.0, 0.85, 1.1)
    l.door(m, FRONT, 3.4, 1.4, "door_red", 1.2, steps=2)
    for x in (-3.4, 0, 3.4):
        l.dormer(m, x, 5.5, 2.9, 2.2, 0, 1.35, 1.1, "lime_white", "slate_dark")
    l.window(m, LEFT, 5.5, -0.6, 5.6, 0.8, 1.0), l.window(m, RIGHT, 5.5, 0.6, 5.6, 0.8, 1.0), l.window(m, RIGHT, 5.5, -1.2, 1.0)
    for x in (-5.0, 5.0):
        l.chimney(m, x, 0, 7.0, 9.9, 0.8, 1.4, "lime_white", 3)
    m.box([5.75, 4.0, 3.5], [1.4, 0.1, 0.1], "iron_dark")
    m.box([5.95, 3.4, 3.5], [0.95, 0.95, 0.08], "paint_yellow", bottom=True)
    with m.only(0, 2):
        for x in (-3.9, -1.7):
            m.box([x, 0.72, 4.9], [1.5, 0.1, 0.8], "grey_wood"), m.box([x, 0.42, 4.3], [1.5, 0.08, 0.3], "grey_wood"), m.box([x, 0.42, 5.5], [1.5, 0.08, 0.3], "grey_wood")
            m.box([x, 0.36, 4.9], [0.2, 0.7, 0.9], "grey_wood")
    l.barrel(m, 4.6, 4.0), l.barrel(m, 5.4, 4.1, paint="tar")


def b3(m):
    """Two houses under one roof, one of each family's colour."""
    with m.moved(-2.85):
        l.hull(m, 5.7, 6.4, 4.8, 8.0, "lime_ochre")
        l.roof(m, 5.7, 6.4, 4.8, 8.0, "slate_warm", 0.05)
    with m.moved(2.85):
        l.hull(m, 5.7, 6.4, 5.2, 8.7, "lime_green")
        l.roof(m, 5.7, 6.4, 5.2, 8.7, "slate", 0.05)
    for x, paint, shut in ((-4.3, "door_green", "plank_green"), (1.5, "door_red", "plank_white")):
        l.door(m, FRONT, 3.2, x, paint)
        l.window(m, FRONT, 3.2, x + 2.4, 0.95, 1.25, 1.3, shutters=shut)
        for k in (0.1, 2.4):
            l.window(m, FRONT, 3.2, x + k, 3.25, 0.9, 1.2, shutters=shut)
            l.window(m, BACK, 3.2, -x - k, 3.2, 0.85, 1.1)
        l.window(m, BACK, 3.2, -x - 1.2, 1.0, 0.9, 1.1)
    l.chimney(m, -5.3, 0, 6.8, 9.4, 0.8, 1.1, "brick"), l.chimney(m, 0.0, 0, 7.0, 10.0, 1.0, 1.3, "brick", 2), l.chimney(m, 5.3, 0, 7.4, 9.9, 0.7, 1.0, "brick", 1)
    l.dormer(m, 2.9, 5.9, 2.7, 2.0, 0, 1.4, 1.1, "lime_green", "slate")
    with m.moved(-2.4, -3.2, BACK):
        l.leanto(m, 3.6, 1.7, 2.7, 2.0, "granite", "slate")
    with m.only(0, 2):
        for x in (-3.0, 3.6):
            m.box([x, 0.2, 3.7], [1.7, 0.5, 0.6], "leaves", taper=(0.85, 0.6))
        l.fence(m, (-0.05, 3.3), (-0.05, 5.4), 0.9, "plank_white")


def church(m):
    """Nave, tower with a pointed roof, porch, and a yard with old stones."""
    with m.moved(1.4, 0):
        l.hull(m, 9.2, 6.0, 4.6, 8.4, "granite")
        l.roof(m, 9.2, 6.0, 4.6, 8.4, "slate_dark", 0.25, 0.2)
        for x in (-2.0, 0.9, 3.2):
            for side in (FRONT, BACK):
                l.window(m, side, 3.0, x if side == FRONT else -x, 1.5, 0.75, 2.4, "pane_tall")
        with m.only(0, 2):
            for x in (-3.4, -0.5, 2.1, 4.4):
                for z in (3.2, -3.2):
                    m.box([x, 1.7, z], [0.55, 4.6, 0.7], "quoin", taper=(1, 0.5), shift=(0, -0.12 * np.sign(z)))
        l.window(m, RIGHT, 4.6, 0, 1.8, 1.8, 3.6, "pane_tall")
    x = -4.6
    m.box([x, 5.0, 0], [3.8, 12.8, 3.8], "granite", bevel=0.05)
    m.box([x, 11.3, 0], [4.2, 0.4, 4.2], "quoin")
    m.box([x, 7.6, 0], [4.0, 0.25, 4.0], "quoin")
    p = [[x - 2.0, 11.5, 2.0], [x + 2.0, 11.5, 2.0], [x + 2.0, 11.5, -2.0], [x - 2.0, 11.5, -2.0]]
    top = [x, 18.6, 0]
    m.solid([[p[0], p[1], top], [p[1], p[2], top], [p[2], p[3], top], [p[3], p[0], top]], "slate_dark")
    m.tube([x, 18.3, 0], [x, 19.9, 0], 0.07, "iron_dark", 4)
    with m.moved(x, 0):
        for side in (FRONT, BACK, LEFT, RIGHT):
            l.window(m, side, 1.9, 0, 8.6, 1.3, 2.0, "tar", None, sill=False)
        l.door(m, FRONT, 1.9, 0, "door_wood", 1.5, 2.7, "quoin", 2)
        l.window(m, FRONT, 1.9, 0, 5.0, 1.1, 1.1, "paint_white", None, sill=False)
    with m.only(0, 2):
        for k, (a, b, t) in enumerate(((5.4, 4.7, 0.1), (4.2, 5.2, -0.1), (2.9, 4.8, 0.05), (1.6, 5.3, 0.0), (5.6, -4.6, 0.1), (3.6, -4.9, -0.05))):
            with m.moved(a, b, t):
                m.box([0, 0.4, 0], [0.62, 1.1, 0.16], "drywall", taper=(0.8, 1))


def f1(m):
    """The farm: a house, and a barn at right angles."""
    with m.moved(-3.7, 0):
        l.hull(m, 7.6, 6.2, 4.4, 7.6, "lime_cream")
        l.roof(m, 7.6, 6.2, 4.4, 7.6, "slate", 0.35)
        l.door(m, FRONT, 3.1, 0.2, "door_green", steps=2)
        for x in (-2.4, 2.5):
            l.window(m, FRONT, 3.1, x, 0.95, 1.05, 1.25, shutters="plank_green"), l.window(m, FRONT, 3.1, x, 3.0, 0.9, 1.05, shutters="plank_green"), l.window(m, BACK, 3.1, x, 1.0, 0.9, 1.1), l.window(m, BACK, 3.1, x, 3.0, 0.8, 1.0)
        l.window(m, LEFT, 3.8, 0, 3.4, 0.9, 1.1)
        l.chimney(m, -3.3, 0, 6.4, 9.0, 0.8, 1.2, "lime_cream"), l.chimney(m, 3.0, 0, 6.6, 8.8, 0.8, 0.9, "lime_cream", 1)
    with m.moved(4.0, 0.3, np.pi / 2):
        l.hull(m, 7.2, 6.6, 3.8, 7.6, "drywall", "plank_red")
        l.roof(m, 7.2, 6.6, 3.8, 7.6, "iron_red", 0.35, 0.16)
        l.window(m, LEFT, 3.6, 0, 0, 3.0, 3.1, "plank_white", "timber", sill=False)
        l.window(m, LEFT, 3.6, 0, 4.3, 1.4, 1.5, "tar", "timber", sill=False)
        l.window(m, RIGHT, 3.6, 0, 0, 2.6, 2.8, "plank_white", "timber", sill=False)
    with m.only(0, 2):
        m.tube([6.4, 0.75, 4.8], [7.6, 0.75, 4.8], 0.75, "hay", 9)
    m.box([-7.0, 0.25, 4.0], [1.6, 0.9, 1.4], "dung", taper=(0.6, 0.6), bevel=0.05)
    l.barrel(m, 0.2, 3.5, paint="tar")


def f2(m):
    """A great open barn with a round roof, full of hay, and stables of stone beside it."""
    w, z, eave = 5.0, 3.4, 4.6
    arc = [[z * 1.06 * np.cos(a), eave + 1.7 * np.sin(a)] for a in np.linspace(0, np.pi, 9)]
    x0 = 2.6
    m.sheet([[[x0 + x, y + 0.12, b] for b, y in arc[::-1]] for x in (w, -w)][::-1], "iron_red", crease=50)
    with m.only(0, 2):
        m.sheet([[[x0 + x, y, b] for b, y in arc] for x in (w, -w)][::-1], "timber", crease=50)
    for x in (-4.7, 0, 4.7):
        for b in (-z, z):
            m.box([x0 + x, 1.9, b], [0.24, 5.4, 0.24], "timber")
    for s in (-1, 1):
        m.face([[x0 + s * 4.9, y, b * 0.98] for b, y in (arc if s > 0 else arc[::-1])][::-1], "iron_red")
    for n, (a, b, h) in enumerate(((-2.4, 4.6, 3.6), (2.3, 4.4, 2.5))):
        m.box([x0 + a, h / 2 - 0.2, 0], [b, h, 5.8], "hay", bevel=0.1)
    m.box([x0 + 2.8, 2.6, -1.0], [2.6, 1.0, 2.6], "hay", bevel=0.1)
    with m.moved(-5.2, 0, np.pi / 2):
        l.hull(m, 6.8, 5.0, 2.7, 5.0, "drywall")
        l.roof(m, 6.8, 5.0, 2.7, 5.0, "slate_warm", 0.3)
        for x in (-2.0, 1.6):
            l.door(m, BACK, 2.5, x, "door_wood", 1.1, 2.0, "quoin", 0)
        l.window(m, LEFT, 3.4, 0, 1.0, 1.6, 1.4, "door_wood")
    with m.only(0, 2):
        for k in (0, 1):
            m.tube([x0 + 1.4 + 1.5 * k, 0.72, 4.4], [x0 + 2.6 + 1.5 * k, 0.72, 4.4], 0.72, "hay", 9)


def small():
    m = Land(2048, 401)
    for name, how in (("a1", a1), ("a2", a2), ("a3", a3), ("a4", a4), ("h1", h1), ("h2", h2), ("h3", h3)):
        m.next(name)
        how(m)
    return m


def large():
    m = Land(2048, 402)
    for name, how in (("b1", b1), ("b2", b2), ("b3", b3), ("church", church), ("f1", f1), ("f2", f2)):
        m.next(name)
        how(m)
    return m


MODELS = {"land-west-small": (small, "scenery"), "land-west-large": (large, "scenery")}
