"""Ships of the Soviet Union: dark riveted steel, brass, fire behind round windows, planks on deck, and the colour of the side on roofs, belts and bows."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import details as d  # noqa: E402
import naval as n  # noqa: E402
import soviet as so  # noqa: E402
from kit import Forge  # noqa: E402
from make_models import UP, unit  # noqa: E402
from soviet_units import rivets, star  # noqa: E402

TURN = 2 * np.pi


def ship(size, seed):
    m = Forge(size, seed)
    m.lighter, m.dusty = True, False
    return m


def studs(m, hull, places, share=0.30, step=0.5):
    """Heads of rivets along the side, large enough to be seen."""
    for _ in m.both("studs"):
        for a, b in zip(places[:-1], places[1:]):
            for z in np.arange(a, b, step):
                m.bolts([hull.side(z, share, 0.01)], hull.out(z, share), 0.055, "bolt")


def groundswell():
    """A castle of guns: one huge turret that turns on a great brass gear, four long barrels over the bow, and behind them a tower of lit storeys between two burning funnels."""
    m = ship(1024, 293)
    hull = n.Hull(m, [(-15.2, 2.90, 3.00, 2.55, 1.70, 0.35), (-13.6, 3.55, 2.95, 3.25, 2.10, 0.12), (-10.5, 4.05, 2.92, 3.80, 2.70, 0.02), (-6.0, 4.25, 2.92, 4.05, 3.00, 0.0), (0.0, 4.28, 2.96, 4.08, 3.00, 0.0), (4.5, 4.25, 3.04, 3.95, 2.70, 0.0),
                      (8.5, 3.80, 3.22, 3.10, 1.90, 0.02), (11.4, 2.95, 3.48, 2.00, 1.00, 0.10), (13.6, 1.85, 3.76, 0.95, 0.42, 0.25), (15.0, 0.85, 3.98, 0.34, 0.16, 0.45), (15.9, 0.06, 4.14, 0.05, 0.04, 0.80)],
                  side="forged", low="coppered", upper="team", split=0.52, deck="teak", lip="polished", bulwark=(10.8, 0.62), inner="lowsteel", rake=0.25)
    # A belt of armour along the water, in blocks.
    for _ in m.both("belt"):
        zs = [-12.6, -9.4, -6.2, -3.0, 0.2, 3.4, 6.6, 9.2]
        with m.only(0, 2):
            for a, b in zip(zs[:-1], zs[1:]):
                p = [[np.array(hull.side(z, s)) + np.array([o, 0, 0]) for z in (b - 0.06, a + 0.06)] for s, o in ((-0.16, 0.05), (-0.06, 0.24), (0.38, 0.26), (0.46, 0.05))]
                m.sheet(p, "iron", crease=20, coarse=(range(4), range(2)))
        for a, b in zip(zs[:-1], zs[1:]):
            for z in np.linspace(a + 0.3, b - 0.3, 5):
                m.bolts([np.array(hull.side(z, s)) + [0.27, 0, 0] for s in (0.02, 0.32)], [1, 0, 0], 0.07, "bolt")
    hull.ports((-12.2, -10.9, -9.6, -8.3, -7.0, -5.7, -4.4, -3.1, -1.8, 9.9, 11.1), 0.74, 0.17, "ember", "polished")
    # A brass ram, with a brow over it.
    for _ in m.both("ram"):
        with m.only(0, 3):
            m.sheet([[[0.0, 0.55, 16.4], [0.46, 0.75, 14.2]], [[0.0, 1.35, 16.5], [0.78, 1.30, 13.9]], [[0.0, 2.75, 15.95], [0.80, 2.75, 13.9]]], "polished", crease=20)
        with m.only(0, 2):
            m.sheet([[hull.side(z, 0.62, 0.05) for z in (15.85, 15.0, 13.4)], [hull.side(z, 1.0, 0.07) for z in (15.85, 15.0, 13.4)]], "polished", crease=60)
    hull.anchor(12.5, 0.60, 1.0)
    hull.rail(-15.0, -13.4, -11.6, -9.6)
    hull.rail(-4.6, -2.0, 0.4, high=0.7)
    n.bollards(m, hull, (-13.9, -8.8, 9.6))
    n.field(m, hull, 9.1, 13.7, "team", 0.28)
    star(m, 0, hull.deck(11.5) + 0.05, 11.5, 0.95, 0.07)
    n.capstan(m, 0, 3.86, 13.9, 1.0)
    for x in (-0.42, 0.42):
        n.chain(m, [x, 3.86, 13.7], [x * 0.7, 4.02, 14.9], 0.13)
    # The wall that breaks the waves.
    for _ in m.both("breaker"):
        with m.only(0, 2):
            m.solid([[(0, 3.3, 10.10), (3.0, 3.25, 8.90), (3.0, 4.05, 9.15), (0, 4.15, 10.42)], [(3.0, 3.25, 8.75), (0, 3.3, 9.95), (0, 4.15, 10.27), (3.0, 4.05, 9.00)], [(0, 4.15, 10.42), (3.0, 4.05, 9.15), (3.0, 4.05, 9.00), (0, 4.15, 10.27)], [(3.0, 3.25, 8.90), (3.0, 3.25, 8.75), (3.0, 4.05, 9.00), (3.0, 4.05, 9.15)]], "lowsteel", 0.02)

    # The tower: four storeys, each smaller, each with fire behind its windows.
    a = n.plan(3.10, -1.9, -11.4, 1.5, 0.5, 1.6, 0.6)
    walls = n.house(m, a, 2.95, 4.70, [(x * 0.95, (z + 6.6) * 0.97 - 6.6) for x, z in a], "forged", "teak", lip="polished", bevel=0.07)
    n.lights(m, walls, (1, 5), 8, 0.60, 0.19, "ember", (0.08, 0.92), "polished")
    n.lights(m, walls, (0, 6), 2, 0.60, 0.19, "ember", (0.3, 0.7), "polished")
    for k in (1, 5):
        door(m, walls, k)
    b = n.plan(2.45, -2.5, -8.2, 1.3)
    walls = n.house(m, b, 4.70, 6.35, [(x * 0.94, (z + 5.2) * 0.96 - 5.2) for x, z in b], "bone", "team", lip="polished")
    n.glazing(m, walls, (5, 0, 4), (0.08, 0.92), (0.46, 0.82), 0.7)
    n.lights(m, walls, (1, 3), 5, 0.62, 0.17, "ember", (0.12, 0.88), "polished")
    c = n.plan(1.80, -3.0, -7.0, 1.1)
    walls = n.house(m, c, 6.35, 7.85, [(x * 0.94, (z + 5.0) * 0.96 - 5.0) for x, z in c], "forged", "team", lip="polished")
    n.lights(m, walls, (0, 1, 3, 4), 3, 0.60, 0.17, "ember", (0.2, 0.8), "polished")
    m.solid([[(-0.7, 6.55, -2.98), (0.7, 6.55, -2.98), (0.7, 7.55, -3.06), (-0.7, 7.55, -3.06)]], "iron")
    # The bridge itself leans out over everything.
    e, f = n.plan(1.75, -2.7, -6.2, 1.1), n.plan(2.10, -2.3, -6.5, 1.25)
    m.slab(e, 7.95, 8.95, "lowsteel", high=f, bevel=0.04, bottom=True)
    walls = [n.quad(e, f, k, 7.95, 8.95) for k in range(6)]
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.04, 0.96), (0.30, 0.90), 0.62)
    m.slab(n.plan(2.28, -2.1, -6.7, 1.3), 8.95, 9.24, "team", inset=0.04, bottom=True, bevel=0.06)
    n.navlamps(m, 2.22, 8.55, -5.6, 0.24)
    # The eye that measures how far the target is: a long tube with a brass cap at each end.
    m.lathe([0, 9.2, -4.2], [(0.72, 0), (0.66, 0.42)], "lowsteel", 12, cap="iron")
    with m.only(0, 3):
        m.tube([-2.75, 9.92, -4.2], [2.75, 9.92, -4.2], 0.32, "forged", 10)
        for _ in m.both("eye"):
            m.box([2.62, 9.92, -4.12], [0.50, 0.74, 0.86], "polished", bottom=True, bevel=0.06)
            m.disc([2.62, 9.92, -3.68], [0, 0, 1], 0.24, "warmlamp", 10)
    n.mast(m, 0, 9.2, -5.7, 2.5, 0.8, -0.5, (0.5, 0.82), 1.7)
    for _ in m.both("tower lamps"):
        n.searchlight(m, 2.15, 6.47, -3.4, 0.5, 0.30, "polished", "warmlamp")
    # Two funnels lean back beside it, tied together by a walk.
    for x in (-1.25, 1.25):
        with m.same("funnel"):
            n.funnel(m, x, -9.4, 4.70, 8.0, 0.74, 1.10, 1.0, "forged", "team", "iron", "ember")
        with m.only(0, 2), m.same("collar"):
            m.lathe([x, 4.70, -9.4], [(1.02, 0), (0.92, 0.22)], "polished", 12)
    with m.only(0, 2):
        m.box([0, 6.6, -9.8], [1.5, 0.12, 0.8], "iron", bottom=True)
    for _ in m.both("side deck"):
        n.lifeboat(m, 3.45, 3.30, -5.2, 3.1, 0.56, "bone", "canvas", "gun")
        n.lifeboat(m, 3.40, 3.30, -8.9, 3.1, 0.56, "bone", "canvas", "gun")
        n.cowl(m, 3.35, 2.98, -1.3, 1.25, 0.28, 0.3, "forged", "ember")
        n.cowl(m, 2.3, 4.82, -10.4, 1.0, 0.24, 2.6, "forged", "ember")
    # The stern: the mortar for the star shell on its own ring, a crane, a hatch.
    m.lathe([0, 2.96, -13.1], [(1.30, 0), (1.30, 0.24), (1.05, 0.40)], ["polished", "lowsteel"], 16, cap="iron")
    with m.only(0, 3):
        for x in (-0.48, 0.0, 0.48):
            with m.same("mortar"):
                m.tube([x, 3.20, -13.35], [x, 4.70, -12.55], 0.22, "forged", 10, thin=0.25)
                m.disc([x, 4.706, -12.547], [0, 0.88, 0.47], 0.19, "warmlamp", 10)
                with m.only(0, 2):
                    m.tube([x, 4.42, -12.70], [x, 4.66, -12.572], 0.28, "polished", 10)
    n.crane(m, -2.75, 2.95, -12.3, 2.7, 3.6, 0.55, 0.8, "lowsteel", "polished", "team", 1.0, 0.28)
    n.field(m, hull, -15.0, -14.35, "team", 0.35, columns=2)
    n.winch(m, 1.9, 2.98, -13.6, 0.4, 0.9, "rope", "bone")

    # The turret on its great gear.
    n.barbette(m, 0, 2.98, 3.6, 3.30, 0.66, "iron", 30)
    m.part = 1
    low = [(2.30, 7.05), (3.25, 5.10), (3.25, 1.9), (2.2, 0.15), (-2.2, 0.15), (-3.25, 1.9), (-3.25, 5.10), (-2.30, 7.05)]
    waist = [(2.20, 6.85), (3.12, 4.95), (3.12, 1.95), (2.1, 0.30), (-2.1, 0.30), (-3.12, 1.95), (-3.12, 4.95), (-2.20, 6.85)]
    high = [(1.95, 5.45), (2.60, 4.45), (2.60, 2.15), (1.75, 0.95), (-1.75, 0.95), (-2.60, 2.15), (-2.60, 4.45), (-1.95, 5.45)]
    m.slab(low, 3.66, 4.45, "forged", high=waist, bevel=0.08)
    m.slab(waist, 4.45, 5.55, "forged", "team", high=high, bevel=0.10)
    for k in (1, 5):
        rivets(m, n.quad(waist, high, k, 4.45, 5.55), [np.sign(3 - k), 0.5, 0], 0.32, 0.05, 0.16)
        q = n.quad(low, waist, k, 3.66, 4.45)
        rivets(m, q, [np.sign(3 - k), 0.1, 0], 0.32, 0.05, 0.14)
    roof = [(x * 0.74, (z - 3.2) * 0.72 + 3.2) for x, z in high]
    m.slab(roof, 5.55, 5.78, "team", inset=0.02, bevel=0.06)
    star(m, 0, 5.78, 3.0, 0.98, 0.07)
    with m.only(0, 2):
        for x in (-1.45, 1.45):
            d.hatch(m, x, 5.55, 1.75, 0.36, scopes=3, material="polished")
        for _ in m.both("ears"):
            m.tube([2.4, 5.0, 2.7], [3.45, 5.0, 2.7], 0.34, "forged", 10)
            m.box([3.45, 5.0, 2.78], [0.36, 0.80, 0.90], "polished", bottom=True, bevel=0.05)
            m.disc([3.45, 5.0, 3.24], [0, 0, 1], 0.26, "warmlamp", 10)
        # The shield from which the guns come out, with a brass brow.
        m.slab([(2.55, 6.15), (2.55, 5.5), (-2.55, 5.5), (-2.55, 6.15)], 5.18, 5.42, "polished", bottom=True, bevel=0.04)
    d.louvres(m, [[2.0, 3.8, 0.13], [-2.0, 3.8, 0.13], [-2.0, 4.4, 0.27], [2.0, 4.4, 0.27]], (0.1, 0.9), (0.12, 0.9), 5, 0.06, "lowsteel")
    m.part = 2
    for x in (-1.80, -0.62, 0.62, 1.80):
        n.barrel(m, x, 4.52, 5.9, 8.2, 0.235, 0.10, "iron", "forged", "polished", "long gun")
    m.part = 0
    # What turns on the mast.
    m.part = 3
    with m.only(0, 2):
        m.box([0, 11.55, -6.15], [2.3, 0.50, 0.16], "polished", bottom=True, bevel=0.03)
        m.box([0, 11.55, -6.04], [2.1, 0.34, 0.08], "iron", bottom=True)
    m.part = 0
    return m


def door(m, walls, k, a=(0.30, 0.38)):
    n.door(m, walls[k], a, (0.05, 0.86))


def ember_ring(m, x, y, z, radius, high=0.22):
    """A crack of fire around something round."""
    m.lathe([x, y, z], [(radius, 0), (radius, high)], "ember", 20)


def spines(m, centre, radius, rings, name, long=1.7, thick=0.075, tip="polished"):
    """Barrels that stand out of a dome like the spines of a hedgehog. rings: (how steep, how many)."""
    centre = np.asarray(centre, float)
    for number, (steep, count) in enumerate(rings):
        for k in range(count):
            a = (k + 0.5 * (number % 2)) * TURN / count
            way = np.array([np.sin(a) * np.cos(steep), np.sin(steep), np.cos(a) * np.cos(steep)])
            foot, end = centre + way * radius * 0.90, centre + way * (radius + long)
            with m.same(name):
                with m.only(0, 1):
                    m.tube(foot, foot + way * long * 0.40, thick * 1.7, "forged", 6, thin=thick * 1.4)
                    m.tube(foot + way * long * 0.36, end, thick, "iron", 6)
                    m.tube(end - way * 0.40, end + way * 0.02, thick * 1.55, tip, 6)
                with m.only(2):
                    m.tube(foot, end, thick * 1.3, "iron", 3, ends=False)
                    m.tube(end - way * 0.45, end, thick * 1.8, tip, 3)
                with m.only(3):
                    m.tube(foot, end, thick * 1.5, "iron", 3, ends=False)


def bristler():
    """A hedgehog of the sea: a great dome of plates with fire in its cracks, two small ones beside it, and forty barrels with brass tips that point at everything above."""
    m = ship(1024, 292)
    hull = n.Hull(m, [(-10.2, 2.85, 2.60, 2.50, 1.7, 0.30), (-8.4, 3.25, 2.56, 2.95, 2.1, 0.10), (-5.0, 3.52, 2.56, 3.20, 2.4, 0.0), (0.0, 3.62, 2.68, 3.25, 2.4, 0.0), (3.4, 3.38, 2.90, 2.85, 1.9, 0.0), (6.0, 2.62, 3.20, 1.95, 1.1, 0.08), (8.0, 1.72, 3.50, 1.05, 0.5, 0.3), (9.6, 0.76, 3.82, 0.34, 0.16, 0.7), (10.6, 0.06, 4.04, 0.04, 0.03, 1.1)],
                  side="forged", low="coppered", upper="team", split=0.50, deck="teak", lip="polished", bulwark=(7.4, 0.55), inner="lowsteel", rake=0.35)
    hull.ports((-9.0, -7.8, -6.6, -5.4, -4.2, -3.0, -1.8, -0.6, 0.6, 1.8, 3.0, 4.2), 0.30, 0.16, "ember", "polished")
    hull.anchor(7.7, 0.55, 0.8)
    hull.rail(-10.0, -8.4, -6.4)
    hull.rail(4.6, 6.0, 7.2)
    n.bollards(m, hull, (-9.6, 7.0))
    n.field(m, hull, 7.5, 9.7, "team", 0.24)
    n.capstan(m, 0, 3.66, 8.4, 0.7)
    studs(m, hull, (-9.4, 6.5), 0.10, 0.55)
    # The snout: a brass nose at the stem.
    with m.only(0, 3):
        for _ in m.both("snout"):
            m.sheet([[hull.side(z, 0.52, 0.05) for z in (10.55, 9.9, 9.0)], [hull.side(z, 1.0, 0.07) for z in (10.55, 9.9, 9.0)]], "polished", crease=60)
    # The small domes, before and behind.
    for z, y in ((5.9, 3.12), (-8.35, 2.55)):
        m.lathe([0, y, z], [(1.50, 0), (1.50, 0.22), (1.36, 0.34)], "lowsteel", 16, cap="iron")
        with m.same("small dome"):
            m.lathe([0, y + 0.30, z], [(1.20, 0), (1.22, 0.36), (1.02, 0.74)], "forged", 14)
            m.lathe([0, y + 0.30, z], [(1.04, 0.74), (0.62, 1.10), (0.0, 1.22)], "team", 14)
        with m.only(0, 2):
            m.lathe([0, y + 0.98, z], [(1.11, 0), (1.10, 0.10), (1.02, 0.12)], "polished", 14)
        spines(m, [0, y + 0.45, z], 1.05, ((0.42, 8), (0.98, 5)), "small spine", 1.15, 0.065)
    # The bridge behind the great dome: low, wide, all windows.
    a = n.plan(2.55, -2.75, -6.5, 0.8, 0.6)
    walls = n.house(m, a, 2.58, 4.05, n.plan(2.42, -2.85, -6.4, 0.8, 0.6), "forged", "teak", lip="polished")
    n.lights(m, walls, (1, 3), 4, 0.60, 0.18, "ember", (0.15, 0.85), "polished")
    door(m, walls, 2, (0.42, 0.58))
    b, c = n.plan(1.95, -3.1, -6.0, 0.7, 0.6), n.plan(2.20, -2.75, -6.15, 0.85, 0.6)
    m.slab(b, 4.17, 5.05, "bone", high=c, bevel=0.04)
    n.glazing(m, [n.quad(b, c, k, 4.17, 5.05) for k in range(6)], (5, 0, 4, 1, 3, 2), (0.04, 0.96), (0.26, 0.90), 0.6)
    m.slab(n.plan(2.36, -2.6, -6.3, 0.9, 0.6), 5.05, 5.32, "team", inset=0.02, bottom=True, bevel=0.06)
    n.navlamps(m, 2.36, 4.75, -5.5, 0.22)
    n.mast(m, 0, 5.32, -5.3, 2.1, 0.8, -0.3, (0.6, 0.86), 1.4)
    for _ in m.both("bridge things"):
        n.searchlight(m, 1.55, 5.30, -3.5, 0.3, 0.26, "polished", "warmlamp")
        with m.only(0, 2):
            m.tube([1.55, 4.05, -6.25], [1.55, 6.05, -6.45], 0.26, "iron", 10, thin=0.23)
            m.disc([1.55, 6.056, -6.45], [0, 1, 0], 0.18, "ember", 10)
            m.tube([1.55, 5.62, -6.41], [1.55, 5.86, -6.43], 0.30, "polished", 10)
        # Boxes of shells along the sides, and the slides that feed the dome.
        for z in (-1.5, 0.0, 1.5):
            with m.only(0, 2), m.same("shell box"):
                m.box([3.10, 3.00, z], [0.60, 0.66, 1.20], "lowsteel", "team", bevel=0.05)
                m.box([2.72, 2.90, z], [0.40, 0.34, 0.46], "polished", bevel=0.03)
        n.cowl(m, 2.75, 2.62, -7.2, 1.0, 0.22, 3.0, "forged", "ember")
        n.raft(m, 2.7, 2.62, -9.3, 0, "bone")
    # The great dome: three belts of plates like the scales of a cone, with fire between them. It turns.
    n.barbette(m, 0, 2.66, 1.2, 2.62, 0.44, "iron", 26)
    m.part = 1
    m.lathe([0, 3.02, 1.2], [(2.20, 0.0), (2.20, 1.0), (1.80, 1.7), (1.1, 2.15), (0.0, 2.38)], "ember", 20)
    belts = [([(2.34, 0.0), (2.42, 0.30), (2.34, 0.80), (2.22, 0.86)], "forged", 10), ([(2.32, 0.98), (2.26, 1.10), (1.86, 1.70), (1.74, 1.70)], "team", 10), ([(1.74, 1.82), (1.66, 1.92), (1.00, 2.34), (0.0, 2.52)], "team", 8)]
    for number, (profile, paint, count) in enumerate(belts):
        with m.only(0, 3):
            m.lathe([0, 3.02, 1.2], profile, paint, 20)
        for k in range(count):
            t = (k + 0.5 * (number % 2)) * TURN / count
            spot = lambda r, y: [np.sin(t) * r, 3.02 + y, 1.2 + np.cos(t) * r]
            m.gap([spot(r + 0.012, y + 0.012) for r, y in profile[:3]], [np.sin(t), 0.5, np.cos(t)], 0.07, "ember" if number else "gap")
            for r, y in profile[1:3]:
                for o in (-0.09, 0.09):
                    q = t + o
                    m.bolts([[np.sin(q) * (r * 0.99), 3.02 + y - 0.02, 1.2 + np.cos(q) * (r * 0.99)]], [np.sin(q), 0.6, np.cos(q)], 0.05)
    spines(m, [0, 3.45, 1.2], 2.05, ((0.26, 12), (0.64, 10), (1.02, 6)), "spine", 2.05, 0.085)
    # Its eye.
    with m.only(0, 2):
        m.lathe([0, 5.46, 1.2], [(0.42, 0), (0.40, 0.30), (0.26, 0.40)], "polished", 12, cap="warmlamp")
    m.part = 3
    with m.only(0, 2):
        m.box([0, 7.35, -5.62], [2.0, 0.42, 0.14], "polished", bottom=True, bevel=0.03)
        m.box([0, 7.35, -5.53], [1.8, 0.28, 0.06], "iron", bottom=True)
    m.part = 0
    return m


def knives(m, x, rows):
    """What sits on the outer sides of the two hulls of the Splinter: plates, a strake to rub against the quay, lit portholes, vents, fenders, an anchor, a number and a scale for its depth."""
    at = lambda z: [float(np.interp(z, [r[0] for r in rows], [r[k] for r in rows])) for k in (1, 2, 3)]

    def side(z, share, out=0.0, inner=False):
        """A place on the side: share 0 at the dark belt, 1 at the deck."""
        w, h, c = at(z)
        e = 0.05
        low, high = np.array([c * 0.8 + w * 0.2, 1.42, z]), np.array([w, h, z])
        (w2, h2, c2) = at(min(z + e, 7.3))
        way = unit(np.cross(high - low, np.array([c2 * 0.8 + w2 * 0.2, 1.42, z + e]) - low))
        p = low + (high - low) * share + way * out
        return p * ([-1, 1, 1] if inner else [1, 1, 1]) + [x, 0, 0], way * ([-1, 1, 1] if inner else [1, 1, 1])
    for _ in m.both("sides"):
        for inner in (False, True):
            for z in (-5.85, -4.55, -3.25, -1.95, -0.65, 0.65, 1.95, 3.25, 4.45, 5.55):    # the joints of the plates, with rivets on both sides
                (a, way), (b, _w) = side(z, 0.03, 0.004, inner), side(z, 0.93, 0.004, inner)
                m.gap([a, b], way, 0.035, "gap" if inner else "seam")
                for e in (-0.085, 0.085):
                    m.row(side(z + e, 0.08, 0, inner)[0], side(z + e, 0.88, 0, inner)[0], way, 0.15, 0.026)
            for a, b in zip(np.arange(-6.9, 5.6, 0.6), np.arange(-6.3, 6.2, 0.6)):
                m.gap([side(a, 0.40, 0.004, inner)[0], side(b, 0.40, 0.004, inner)[0]], side(a, 0.4, 0, inner)[1], 0.03, "gap" if inner else "seam")
        # The strake.
        with m.only(0, 1):
            zs = (6.0, 4.0, 1.0, -2.0, -5.0, -6.9)
            m.sheet([[side(z, 0.40 + e / 0.8, o)[0] for z in zs] for e, o in ((-0.075, -0.01), (-0.045, 0.085), (0.045, 0.085), (0.075, -0.01))], "iron", crease=30)
            for z in (-3.9, -2.6, -1.3):    # portholes
                p, way = side(z, 0.72)
                with m.same("porthole"):
                    m.tube(p - way * 0.04, p + way * 0.055, 0.155, "iron", 8)
                    m.disc(p + way * 0.072, way, 0.110, "warmlamp", 8)
        with m.only(0):
            for z in (0.15, 2.5):    # fenders on their ropes
                (p, way), (q, _w) = side(z, 0.86, 0.12), side(z, 0.20, 0.17)
                with m.same("fender"):
                    m.tube(p, q, 0.10, "rubber", 7)
                m.tube(side(z, 1.02, 0.02)[0], p, 0.022, "rope", 4, ends=False)
            # The anchor in its pocket.
            p, way = side(5.0, 0.72)
            up = unit(UP - way * way[1])
            along = np.cross(up, way)
            m.tube(p - way * 0.05, p + way * 0.03, 0.30, "iron", 8)
            m.tube(p + up * 0.26 + way * 0.09, p - up * 0.24 + way * 0.10, 0.038, "gilt", 5)
            m.hose([p + along * a * 0.26 + up * b + way * 0.10 for a, b in ((-1, -0.04), (-0.55, -0.22), (0, -0.28), (0.55, -0.22), (1, -0.04))], 0.040, "gilt", 5)
        with m.only(0, 1):
            d.louvres(m, [side(z, s)[0] for z, s in ((-5.05, 0.52), (-5.72, 0.52), (-5.72, 0.88), (-5.05, 0.88))], count=4, deep=0.05, material="iron", frame=0.04)
        with m.baked():    # the scale at bow and stern, dark: on the paint of a side a light one would take its colour
            for z, wide in ((5.95, 0.16), (-6.45, 0.18)):
                for k, share in enumerate(np.linspace(0.05, 0.92, 9)):
                    if abs(share - 0.40) > 0.10:
                        (a, way), (b, _w) = side(z, share, 0.012), side(z - wide * (1 if k % 2 == 0 else 0.55), share, 0.012)
                        e = np.array([0, 0.028, 0])
                        m.solid([[p + way * 0.008 for p in (a - e, b - e, b + e, a + e)]], "black")
        # On its deck: a hatch, a rough path, and two posts for ropes.
        m.outline([(x - 0.26, 2.165, -0.2), (x + 0.26, 2.165, -0.2), (x + 0.30, 2.13, -1.1), (x - 0.30, 2.13, -1.1)], 0.04, 0.2, 0.035)
        for z in np.arange(-6.4, 4.0, 1.3):
            w, h, c = at(z)
            m.gap([(x - w * 0.9, h + 0.006, z), (x + w * 0.9, h + 0.006, z)], UP, 0.03)
        with m.only(0):
            for z in (3.05, 2.72):
                with m.same("post"):
                    m.tube([x + 0.12, 2.36, z], [x + 0.12, 2.66, z], 0.085, "gilt", 7)
        m.bolts([(x + 0.165, 2.74 + h, z) for h in (-0.2, 0.2) for z in (6.55, 7.3)], [1, 0, 0], 0.04, "iron")
    # The number on both bows, on plates of their own, because both sides share a picture.
    for s in (-1, 1):
        places = np.linspace(3.95, 3.15, 3)[::s]
        grid = [[side(z, share, 0.045)[0] * [s, 1, 1] for z in places] for share in (0.55, 0.97)]
        with m.only(0, 1):
            m.sheet(grid, "signteam", crease=60, coarse=(range(2), range(3)))
        m.write("15", np.mean(np.array(grid).reshape(-1, 3), 0), side(3.55, 0.75)[1] * [s, 1, 1], [0, 1, 0], 0.34, (0.05, 0.05, 0.055), 1.0, depth=0.3)
        m.marks[-1]["on"] = "sign"


def splinter():
    """A splinter of steel on two knives: a burning slit for eyes, two sharp fins, and four missiles that show their noses in two slanted boxes."""
    m = ship(1024, 291)
    rows = [(-7.0, 0.72, 2.12, 0.58, 0.40, 0.30), (-5.0, 0.76, 2.12, 0.62, 0.42, 0.14), (-2.0, 0.76, 2.18, 0.62, 0.40, 0.10), (1.0, 0.70, 2.28, 0.54, 0.32, 0.12), (4.0, 0.48, 2.48, 0.30, 0.14, 0.30), (6.2, 0.22, 2.70, 0.12, 0.06, 0.8), (7.4, 0.03, 2.88, 0.02, 0.02, 1.5)]
    x = 1.58
    order = rows[::-1]
    for _ in m.both("float"):
        for s, paint in ((1, "team"), (-1, "forged")):
            f = lambda grid: grid if s > 0 else [r[::-1] for r in grid]
            m.sheet(f([[(x + s * k, y, z) for z, w, h, c, k, y in order], [(x + s * c, 1.2, z) for z, w, h, c, k, y in order]]), "coppered", crease=60)
            m.sheet(f([[(x + s * c, 1.2, z) for z, w, h, c, k, y in order], [(x + s * (c * 0.8 + w * 0.2), 1.42, z) for z, w, h, c, k, y in order]]), "iron", crease=60)
            m.sheet(f([[(x + s * (c * 0.8 + w * 0.2), 1.42, z) for z, w, h, c, k, y in order], [(x + s * w, h, z) for z, w, h, c, k, y in order]]), paint, crease=60)
        m.sheet([[(x + w, h, z) for z, w, h, c, k, y in order], [(x - w, h, z) for z, w, h, c, k, y in order]], "lowsteel", crease=60)
        with m.only(0, 2):
            m.hose([(x + w + 0.03, h, z) for z, w, h, c, k, y in order], 0.07, "polished", 5)
            # A brass knife on each bow.
            m.box([x, 2.74, 6.95], [0.32, 0.80, 1.25], "polished", bottom=True, taper=(0.55, 1.25), bevel=0.05)
        z, w, h, c, k, y = rows[0]
        m.face([(x - k, y, z), (x - c, 1.2, z), (x - w, h, z), (x + w, h, z), (x + c, 1.2, z), (x + k, y, z)], "forged")
        with m.only(0, 3):
            m.tube([x, 1.42, -6.9], [x, 1.42, -7.35], 0.44, "polished", 10)
            m.disc([x, 1.42, -7.36], [0, 0, -1], 0.33, "ember", 10)
        for z in np.arange(-6.2, 4.4, 0.75):
            w, c = (float(np.interp(z, [r[0] for r in rows], [r[k] for r in rows])) for k in (1, 3))
            m.bolts([(x + w * 0.9 + c * 0.1, 2.02, z)], [1, 0.1, 0], 0.045)
    knives(m, x, rows)
    # The wedge between them, all slanted plates.
    low = [(0.10, 5.6), (1.70, 1.6), (2.05, -6.8), (-2.05, -6.8), (-1.70, 1.6), (-0.10, 5.6)]
    deck = [(0.08, 4.9), (1.52, 1.2), (1.80, -6.7), (-1.80, -6.7), (-1.52, 1.2), (-0.08, 4.9)]
    m.slab(low, 1.75, 2.62, "forged", "slate", high=deck, bottom=True, bevel=0.06)
    with m.only(0, 3):
        m.sheet([[(-1.38, 2.66, 1.35), (-0.10, 2.66, 4.65)], [(0, 2.78, 1.35), (0, 2.70, 4.65)], [(1.38, 2.66, 1.35), (0.10, 2.66, 4.65)]], "team", crease=60)
    star(m, 0, 2.71, 2.75, 0.42, 0.05)
    # The cabin: a helmet with a slit of fire.
    a, b, c = n.plan(1.40, 2.35, -1.3, 1.4, 0.30), n.plan(1.24, 1.60, -1.15, 1.1, 0.34), n.plan(0.80, 0.55, -0.9, 0.7, 0.45)
    m.slab(a, 2.62, 3.06, "forged", high=b, bevel=0.04)
    m.slab(b, 3.06, 3.72, "bone", "team", high=c, bevel=0.04)
    n.glazing(m, [n.quad(b, c, k, 3.06, 3.72) for k in range(6)], (5, 0, 4, 1, 3), (0.04, 0.96), (0.14, 0.56), 0.6, "ember", "iron", 0.05)
    with m.only(0, 2):
        m.slab(n.plan(0.92, 1.15, -0.95, 0.8, 0.42), 3.66, 3.82, "team", inset=0.04, bevel=0.03, bottom=True)
        m.lathe([0, 3.80, -0.35], [(0.34, 0), (0.34, 0.12), (0.22, 0.30), (0.0, 0.36)], "polished", 12)
    parts_aerials(m)
    # Two fins that lean outwards, joined by a bar.
    for _ in m.both("fin"):
        inner, outer = (np.array([(foot, 2.50, -4.3), (foot, 2.50, -6.8), (head, 4.95, -7.55), (head, 4.95, -6.75)]) for foot, head in ((1.52, 2.12), (1.74, 2.22)))
        m.solid([outer, inner[::-1], [inner[3], inner[2], outer[2], outer[3]][::-1], [inner[0], inner[3], outer[3], outer[0]][::-1], [inner[2], inner[1], outer[1], outer[2]][::-1]], "team", 0.02)
        for a in (0.30, 0.62):    # plates of the fin
            m.gap([outer[0] * (1 - a) + outer[3] * a + [0.004, 0, 0], outer[1] * (1 - a) + outer[2] * a + [0.004, 0, 0]], [1, -0.2, 0], 0.035, "seam")
        for a, b in ((0.06, 0.26), (0.34, 0.58), (0.66, 0.92)):
            for q, (u, v) in enumerate(((0, 3), (1, 2))):
                shift = np.array([0, 0, -0.12 if q == 0 else 0.12])
                m.row(outer[u] * (1 - a) + outer[v] * a + shift, outer[u] * (1 - b) + outer[v] * b + shift, [1, -0.2, 0], 0.15, 0.028)
        with m.only(0, 2):
            m.box([2.17, 4.98, -7.15], [0.20, 0.14, 0.9], "polished", bottom=True, bevel=0.02)
    for s, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, 3):
            m.box([s * 2.17, 5.12, -7.1], [0.20, 0.18, 0.34], paint, bottom=True)
    with m.only(0, 2):
        m.box([0, 4.55, -6.98], [4.1, 0.12, 0.44], "iron", bottom=True)
    with m.only(0, 1), m.thin():
        for _ in m.both("grates"):
            d.louvres(m, [[0.66, 2.63, -5.0], [1.36, 2.63, -5.0], [1.36, 2.63, -6.4], [0.66, 2.63, -6.4]], count=6, deep=0.06, frame=0.05, material="lowsteel")
    # The launcher: a turntable, and two boxes with two tubes each.
    n.barbette(m, 0, 2.60, -3.3, 1.12, 0.24, "iron", 16)
    m.part = 1
    m.lathe([0, 2.80, -3.3], [(0.80, 0), (0.62, 0.50)], "forged", 12, cap="iron")
    rise = 0.33
    for _ in m.both("missile box"):
        m.place(0.80, 3.66, -3.30, 0, -rise)
        m.box([0, 0, 0], [1.18, 0.92, 3.9], "forged", "team", bottom=True, bevel=0.06)
        with m.baked():    # ribs, clamps and a stripe that warns, on both of its walls and on its back
            for s in (-1, 1):
                for z in (-0.95, -0.42, 0.62, 1.10):
                    m.box([s * 0.60, 0, z], [0.05, 0.78, 0.07], "lowsteel", bottom=True)
                m.box([s * 0.598, -0.02, -0.16], [0.03, 0.34, 0.26], "caution", bottom=True)
                for z in (-1.35, 0.1, 1.55):
                    m.box([s * 0.66, 0.02, z], [0.04, 0.26, 0.10], "gilt", bottom=True)
            for tx in (-0.28, 0.28):
                n.lathe_z(m, tx, 0, -1.95, [(0.0, 0.20), (-0.03, 0.19), (-0.03, 0.0)], "iron", 20, 3)
        for z in (-0.62, 0.82):
            m.gap([[-0.54, 0.463, z], [0.54, 0.463, z]], UP, 0.035, "seam")
        m.outline([[-0.52, 0.463, 1.36], [0.52, 0.463, 1.36], [0.52, 0.463, 0.90], [-0.52, 0.463, 0.90]], 0.04, 0.2, 0.03)
        with m.only(0, 3):
            for z in (-1.35, 0.1, 1.55):
                m.box([0, 0, z], [1.30, 1.04, 0.22], "iron", bottom=True, bevel=0.03)
        with m.only(0, 3):
            for tx in (-0.28, 0.28):
                with m.same("missile"):
                    n.lathe_z(m, tx, 0, 1.95, [(-0.02, 0.27), (0.14, 0.27), (0.14, 0.22), (0.0, 0.21)], "polished", 10, 2)
                    n.lathe_z(m, tx, 0, 1.95, [(-0.1, 0.20), (0.18, 0.19), (0.42, 0.11), (0.52, 0.0)], "bone", 8, 2)
                    n.lathe_z(m, tx, 0, 1.95, [(0.26, 0.17), (0.42, 0.12), (0.55, 0.0)], "ember", 8, 3)
        m.place()
        with m.only(0, 2):
            m.box([0.80, 3.16, -3.2], [0.24, 0.62, 1.0], "iron", bevel=0.03)
    with m.only(0, 2):
        m.box([0, 3.62, -3.4], [0.5, 0.46, 1.2], "lowsteel", bottom=True, bevel=0.04)
    m.part = 0
    return m


def parts_aerials(m):
    with m.only(0, 1), m.thin():
        for x, high in ((0.62, 1.7), (-0.62, 1.4)):
            m.tube([x, 3.6, -0.75], [x, 3.6 + high, -1.0], 0.025, "iron", 4, thin=0.012)


def horn(m, points, radii, paint="polished", sides=10, last=3):
    """A round horn along a bent line."""
    points = np.asarray(points, float)
    rows = []
    for k, (p, r) in enumerate(zip(points, radii)):
        way = unit(points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)])
        side = unit(np.cross(way, UP))
        up = np.cross(side, way)
        rows.append([p + r * (side * np.cos(t) - up * np.sin(t)) for t in np.arange(sides) * TURN / sides])
    with m.only(0, last):
        m.loft(rows, paint, crease=60, ends=False)


def oxcart():
    """An ox that pulls its own cart: two great brass horns on the doors of the bow, burning eyes, a ring in its nose, walls of ribs, and two fat funnels behind."""
    m = ship(1024, 612)
    hull = n.Hull(m, [(-11.3, 3.70, 2.15, 3.35, 2.4, 0.30), (-9.5, 4.10, 2.15, 3.82, 2.8, 0.05), (-5.0, 4.15, 2.15, 3.90, 3.0, 0.0), (0.0, 4.15, 2.15, 3.90, 3.0, 0.0), (4.0, 4.15, 2.15, 3.88, 2.9, 0.0), (7.6, 4.10, 2.15, 3.75, 2.4, 0.05), (9.6, 3.40, 2.15, 2.95, 1.6, 0.30), (10.9, 1.80, 2.15, 1.45, 0.7, 0.60), (11.3, 0.50, 2.15, 0.40, 0.2, 0.8)],
                  side="forged", low="coppered", upper="forged", split=0.4, deck=None, lip="iron", rake=0)
    m.sheet([[(s * w, 2.16, z) for z, w in ((-6.6, 3.5), (7.6, 3.4), (10.4, 1.7))] for s in (-1, 1)], "teak", crease=60)
    for _ in m.both("cart wall"):
        # The wall leans outwards. Its upper half is one long field.
        for y0, x0, y1, x1, paint in ((2.10, 4.10, 3.35, 4.22, "forged"), (3.35, 4.22, 4.85, 4.36, "team")):
            m.sheet([[(x0, y0, 7.8), (x0, y0, -6.5)], [(x1, y1, 7.8), (x1, y1, -6.5)]], paint)
        m.sheet([[(4.36, 4.85, 7.8), (4.36, 4.85, -6.5)], [(3.70, 4.85, 7.8), (3.70, 4.85, -6.5)]], "team")
        m.sheet([[(3.70, 4.85, 7.8), (3.70, 4.85, -6.5)], [(3.36, 2.14, 7.8), (3.36, 2.14, -6.5)]], "lowsteel")
        with m.only(0, 2):
            m.box([4.20, 3.36, 0.65], [0.16, 0.16, 14.2], "polished", bottom=True, bevel=0.03)
        for z in np.arange(-6.0, 7.6, 1.62):
            with m.only(0, 3), m.same("post"):
                m.place(0, 0, z)
                q = {(i, j, k): np.array([(4.24, 4.50)[j] + i * 0.17, (1.60, 5.35)[j], k * 0.21]) for i in (-1, 1) for j in (0, 1) for k in (-1, 1)}
                m.solid([[q[1, 0, 1], q[1, 0, -1], q[1, 1, -1], q[1, 1, 1]], [q[-1, 0, 1], q[1, 0, 1], q[1, 1, 1], q[-1, 1, 1]], [q[1, 0, -1], q[-1, 0, -1], q[-1, 1, -1], q[1, 1, -1]], [q[-1, 0, -1], q[-1, 0, 1], q[-1, 1, 1], q[-1, 1, -1]], [q[-1, 1, 1], q[1, 1, 1], q[1, 1, -1], q[-1, 1, -1]]], "iron", 0.03)
                with m.only(0, 2):
                    m.box([4.52, 5.40, 0], [0.42, 0.16, 0.50], "polished", bevel=0.03)
                    m.box([3.44, 3.45, 0], [0.20, 2.5, 0.26], "iron")
                m.bolts([[4.27 + 0.07 * y + 0.17, 1.9 + y, k] for y in (0.2, 1.0, 1.8, 2.6) for k in (-0.1, 0.1)], [1, 0, 0], 0.05)
                m.place()
        for z in np.arange(-5.2, 7.0, 1.62):
            with m.only(0, 1):
                m.disc([4.175, 2.75, z], [1, -0.1, 0], 0.20, "ember", 10)
                m.tube([4.10, 2.75, z], [4.16, 2.75, z], 0.27, "polished", 10)
            with m.only(0, 3):
                m.box([3.62, 4.93, z], [0.20, 0.14, 0.34], "warmlamp")
        # Iron tracks for the wheels.
        with m.only(0, 2):
            m.box([1.40, 2.19, 1.2], [0.70, 0.06, 14.4], "lowsteel")
            m.box([3.06, 2.19, 1.2], [0.30, 0.05, 14.4], "warnline")
    with m.only(0, 1):
        for z in np.arange(-5.2, 9.0, 1.62):
            m.box([0, 2.21, z], [5.6, 0.05, 0.12], "iron")
    # The head of the ox: two doors that meet in the middle.
    outer = [(4.24, 7.7), (4.12, 8.9), (3.45, 10.15), (2.20, 11.1), (0.10, 11.7)]
    inner = [(3.62, 7.7), (3.50, 8.7), (2.98, 9.65), (1.95, 10.5), (0.10, 10.95)]
    put = lambda p, y, o=0.0: np.array([p[0] * (1 + 0.012 * (y - 2)) + o * 0.6, y, p[1] + 0.05 * (y - 2) * (p[1] - 7.7) / 4 + o * (p[1] - 7.7) / 4])
    for _ in m.both("door"):
        for low, high, paint in ((1.50, 3.15, "forged"), (3.15, 4.95, "team")):
            m.sheet([[put(p, y) for p in outer[::-1]] for y in (low, high)], paint, crease=12)
        m.sheet([[put(p, y) for p in inner] for y in (2.1, 4.95)], "lowsteel", crease=12)
        m.sheet([[put(o, 4.95) for o in outer[::-1]], [put(i, 4.95) for i in inner[::-1]]], "team", crease=12)
        m.face([put(outer[-1], 1.5), put(inner[-1], 1.5), put(inner[-1], 4.95), put(outer[-1], 4.95)][::-1], "warnline")
        with m.only(0, 2):
            for y, r in ((3.15, 0.15), (1.95, 0.13)):
                m.hose([put(p, y, 0.04) for p in outer], r, "polished" if y > 3 else "iron", 5)
            m.tube([4.32, 1.8, 7.78], [4.44, 5.20, 7.78], 0.30, "iron", 10)
        # The eye below a heavy brow.
        eye = (put(outer[2], 3.95) + put(outer[3], 3.95)) / 2
        way = unit([0.60, 0.05, 0.80])
        with m.only(0, 3):
            m.tube(eye - way * 0.2, eye + way * 0.10, 0.42, "iron", 12)
            m.disc(eye + way * 0.11, way, 0.31, "ember", 12)
        with m.only(0, 2):
            along = unit(np.cross(UP, way))
            m.solid([[eye + way * 0.42 + UP * 0.32 + along * 0.62, eye + way * 0.42 + UP * 0.55 - along * 0.55, eye - way * 0.1 + UP * 0.70 - along * 0.55, eye - way * 0.1 + UP * 0.55 + along * 0.62][::-1], [eye + way * 0.42 + UP * 0.20 + along * 0.62, eye + way * 0.42 + UP * 0.40 - along * 0.55, eye + way * 0.42 + UP * 0.55 - along * 0.55, eye + way * 0.42 + UP * 0.32 + along * 0.62][::-1]], "iron")
        # The horn: out, forward and up.
        horn(m, [(2.35, 4.55, 9.75), (3.10, 5.10, 10.0), (3.95, 5.45, 10.35), (4.55, 5.85, 10.95), (4.70, 6.45, 11.7), (4.45, 7.10, 12.2)], (0.52, 0.48, 0.40, 0.30, 0.18, 0.03))
        with m.only(0, 2):
            horn(m, [(2.05, 4.40, 9.65), (2.45, 4.62, 9.77), (2.85, 4.92, 9.9)], (0.66, 0.66, 0.60), "iron", 10, 2)
        # Nostrils, and the ring that hangs there.
        with m.only(0, 2):
            m.disc(put((1.0, 11.45), 2.55, 0.03), [0.35, 0.05, 0.94], 0.26, "ember", 10)
    with m.only(0, 3):
        m.hose([[0.62 * np.sin(t), 1.95 - 0.62 * np.cos(t), 11.95 + 0.25 * np.cos(t)] for t in np.linspace(0.3, TURN - 0.3, 9)][::1], 0.12, "polished", 5)
    # The stern: a high deck, the wheelhouse like a smithy, a funnel on each side.
    m.slab([(4.10, -6.4), (4.05, -9.5), (3.66, -11.25), (-3.66, -11.25), (-4.05, -9.5), (-4.10, -6.4)], 2.10, 3.75, "forged", "teak", bevel=0.07)
    with m.only(0, 2):
        m.slab([(4.16, -6.3), (4.12, -9.5), (3.74, -11.32), (-3.74, -11.32), (-4.12, -9.5), (-4.16, -6.3)], 3.45, 3.80, "team", "teak", bevel=0.03, bottom=True)
    a = n.plan(1.72, -6.55, -10.5, 0.7, 0.7)
    walls = n.house(m, a, 3.78, 5.70, n.plan(1.60, -6.7, -10.3, 0.7, 0.7), "forged", "teak", lip="polished")
    n.lights(m, walls, (5,), 3, 0.40, 0.18, "ember", (0.2, 0.8), "polished")
    door(m, walls, 2, (0.34, 0.66))
    b, c = n.plan(1.45, -6.85, -10.0, 0.6, 0.7), n.plan(1.68, -6.5, -10.15, 0.75, 0.7)
    m.slab(b, 5.82, 6.75, "bone", high=c, bevel=0.05)
    n.glazing(m, [n.quad(b, c, k, 5.82, 6.75) for k in range(6)], (5, 0, 4, 1, 3), (0.05, 0.95), (0.24, 0.86), 0.6)
    m.slab(n.plan(1.84, -6.35, -10.3, 0.8, 0.7), 6.75, 7.02, "team", inset=0.02, bottom=True, bevel=0.06)
    star(m, 0, 7.02, -7.7, 0.62, 0.05)
    n.mast(m, 0, 7.02, -9.5, 1.9, 0.6, -0.2, (0.6,), 1.2, bays=3)
    for x in (-2.92, 2.92):
        with m.same("cart funnel"):
            n.funnel(m, x, -8.8, 3.78, 7.0, 0.88, 0.95, 0.35, "forged", "team", "iron", "ember")
        with m.only(0, 2), m.same("cart collar"):
            m.lathe([x, 3.78, -8.8], [(1.12, 0), (1.0, 0.24)], "polished", 12)
    for s, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, 3):
            m.box([s * 4.06, 3.98, -6.75], [0.24, 0.34, 0.44], paint, bottom=True)
    n.rail(m, [[4.0, 3.80, -7.0], [3.96, 3.80, -9.5], [3.58, 3.80, -11.15], [-3.58, 3.80, -11.15], [-3.96, 3.80, -9.5], [-4.0, 3.80, -7.0]], 0.75, "cart rail")
    with m.only(0, 2):
        for _ in m.both("screws"):
            m.box([2.2, 1.7, -11.45], [1.5, 1.1, 0.5], "iron", bevel=0.05, bottom=True)
        n.winch(m, 0, 3.80, -10.9, 0, 0.8, "rope", "lowsteel")
    m.part = 3
    with m.only(0, 2):
        m.box([0, 7.62, -8.75], [1.6, 0.30, 0.14], "polished", bottom=True, bevel=0.03)
        m.tube([0, 7.0, -8.75], [0, 7.55, -8.75], 0.08, "iron", 6)
    m.part = 0
    return m


MODELS = {"groundswell": (groundswell, "units"), "bristler": (bristler, "units"), "splinter": (splinter, "units"), "oxcart": (oxcart, "units")}
