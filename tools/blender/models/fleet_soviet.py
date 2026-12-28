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
    m = ship(2048, 293)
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


MODELS = {"groundswell": (groundswell, "units")}
