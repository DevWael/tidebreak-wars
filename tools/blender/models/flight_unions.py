"""The aircraft that a whole union flies. NATO: white and smooth, teal glass, light in every slot. The Soviet Union: dark riveted steel, brass, embers, bold noses."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import aero as a  # noqa: E402
import details as d  # noqa: E402, F401
import naval as n  # noqa: E402
from aero import TURN, Body, Wing, craft, part, swapped, twins  # noqa: E402
from make_models import UP, unit  # noqa: E402
from soviet_units import star  # noqa: E402, F401


# ---- NATO ----

def cloudbreaker():
    """A ship of the line in the sky: a fat white hull that carries its whole broadside to starboard, on a black gallery: two bundles of barrels, a howitzer and a long gun. Four engines on a wide wing, two fins behind."""
    m = craft(1024, 421)
    b = Body(m, [(-8.7, 1.05, 0.22, 0.20, 0.20, 2), (-6.8, 0.80, 0.70, 0.62, 0.70, 2.3), (-4.4, 0.32, 1.12, 1.05, 1.18, 2.6), (-1.0, 0.0, 1.32, 1.42, 1.42, 2.8), (3.2, 0.0, 1.30, 1.40, 1.40, 2.8), (5.2, -0.05, 1.10, 1.14, 1.15, 2.5), (6.5, -0.18, 0.72, 0.74, 0.74, 2.2), (7.2, -0.26, 0.24, 0.24, 0.26, 2)], 26)
    b.skin("enamel", z1=6.0, whole=True)
    b.skin("canopy", 6.0, 7.2)    # the nose is all glass
    a.frames(b, (6.02, 6.55, 6.95), np.arange(0, 360, 45), 0, 360, 6.0, 7.15, 0.035)
    b.skin("team", -6.6, 3.6, 62, 118, 0.03)
    a.pane(b, 4.35, 5.55, 22, 158, "canopy", (4.95,), (55, 90, 125), 0.045)
    b.hoops((-5.6, -3.2, -1.2, 1.1, 3.4), -40, 220, 0.03, 0.22, 0.025)
    b.lid(-5.2, -3.6, 5, 45)
    b.lid(1.4, 3.0, 125, 160)
    for z in (3.9, 3.2, 2.5):
        b.port(z, 18, 0.15, "warmlamp")
    # On its back: a dome that listens, louvres, a red light.
    with m.only(0, 3):
        m.lathe([0, 1.28, -3.0], [(0.50, 0), (0.56, 0.20), (0.40, 0.44), (0.0, 0.56)], "pale", 14)
    with m.only(0, 2):
        m.box([0, 1.45, 0.6], [0.62, 0.20, 2.0], "gun", bevel=0.05, taper=(0.8, 0.9))
        for z in (0.0, 0.6, 1.2):
            m.box([0, 1.57, z], [0.36, 0.06, 0.34], "amberlamp")

    with swapped(m):    # it flies its round to starboard, and all its guns look at the middle
        # The broadside: a gallery that stands far out, its roof in the colour of the side, drums of shells on it, and the guns.
        m.slab([(1.0, 3.0), (2.35, 2.55), (2.35, -4.35), (0.9, -5.0)], -0.90, 0.34, "gun", bottom=True, bevel=0.05)
        m.slab([(0.95, 3.35), (2.66, 2.80), (2.66, -4.60), (0.75, -5.5)], 0.34, 0.52, "team", bevel=0.04, bottom=True)
        m.slab([(0.95, 3.30), (2.60, 2.75), (2.60, -4.55), (0.75, -5.4)], -1.08, -0.88, "enamel", bevel=0.04, bottom=True)
        for z in (1.85, -0.7, -2.25, -3.75):
            with m.only(0, 2), m.same("port of a gun"):
                m.box([2.38, -0.28, z], [0.10, 0.90, 1.02], "dark", bevel=0.03)
                m.lathe([1.95, 0.52, z], [(0.40, 0), (0.40, 0.26), (0.28, 0.36)], "amber", 10, cap="gun")
        for z in (0.6, -1.48, -3.0, -4.42):
            with m.only(0, 2), m.same("rib"):
                m.box([2.45, -0.28, z], [0.20, 1.16, 0.22], "enamel", bevel=0.03)
        for z in (1.85, -3.75):
            a.gatling(m, [2.35, -0.30, z], [1, -0.14, 0], 1.75, 0.24, 6, "gun", "polished")
        a.cannon(m, [2.35, -0.30, -0.7], [1, -0.14, 0], 2.75, 0.21, "gun", "shadow")
        a.cannon(m, [2.35, -0.30, -2.25], [1, -0.14, 0], 2.25, 0.16, "gun", "shadow")
        a.lamp(m, [2.0, -0.98, 2.95], [0.9, -0.35, 0.25], 0.32, "coollamp", deep=0.22, last=2)
        # The other side: a blister of armour that balances it.
        b.plate(-3.0, 3.4, 160, 205, 0.12, "pale", 0.2, bolts=0.3)

    with twins(m, {8: 9, 10: 11}):
        for _ in m.both("side"):
            w = Wing(m, [([0.6, 1.24, 2.75], [0.6, 1.24, -0.85], 0.34), ([5.0, 1.42, 2.35], [5.0, 1.42, -0.60], 0.23), ([8.7, 1.58, 1.85], [8.7, 1.58, -0.30], 0.13), ([9.6, 1.63, 1.15], [9.6, 1.63, -0.05], 0.05)], camber=0.3)
            w.skin("enamel", 0, 1, low="shadow", tip=False)
            w.skin("team", 1, 3, low="team")
            w.slab(0.06, 0.96, 0.10, 0.17, 0.03, "gun")
            w.seam([(1, 0.02), (1, 0.98)], 0.05)
            w.panels(5, 0.3)
            w.flap(0.15, 0.95)
            w.flap(1.05, 2.0)
            for k, x in enumerate((3.0, 6.0)):
                y = 1.30
                e = a.nacelle(m, x, y, [(-1.25, 0.10, y + 0.12), (-0.4, 0.34, y + 0.08), (1.0, 0.50), (2.7, 0.53), (3.42, 0.42)], "pale", 16)
                e.skin("team", 1.5, 2.3, out=0.025, last=2)
                e.hoops((0.6, 2.55), wide=0.03, rivets=0.2)
                with m.only(0, 2):
                    m.box([x, y - 0.42, 3.05], [0.44, 0.30, 0.62], "gun", bottom=True, bevel=0.06)
                    m.box([x + 0.46, y + 0.20, 0.7], [0.16, 0.16, 0.9], "heated", bottom=True)
                with part(m, 8 + 2 * k):
                    a.blades(m, [x, y, 3.60], [0, 0, 1], 1.45, 6, 0.40, "blade", "amber", 0.15, 0.95, "propeller", way=-1, sweep=0.35, share=0.86)
                    with m.same("spinner"):
                        a.lathe_z(m, x, y, 3.40, [(0, 0.40), (0.12, 0.38), (0.48, 0.20), (0.66, 0.0)], "amber", 12)
            # The tail: a flat wing and a tall fin on each end.
            t = Wing(m, [([0.15, 1.12, -6.7], [0.15, 1.12, -8.65], 0.14), ([3.1, 1.30, -7.1], [3.1, 1.30, -8.65], 0.09)])
            t.skin("enamel", low="shadow", tip=False)
            t.flap(0.1, 0.95, 0.68)
            f = Wing(m, [([3.1, 0.45, -7.0], [3.1, 0.45, -8.55], 0.06), ([3.1, 1.3, -6.75], [3.1, 1.3, -8.75], 0.11), ([3.12, 2.6, -7.35], [3.12, 2.6, -8.85], 0.08), ([3.12, 3.15, -7.9], [3.12, 3.15, -8.85], 0.04)])
            f.skin("team", tip=True)
            f.seam([(0.1, 0.70), (2.8, 0.70)], 0.05, (1, -1))
    a.tips(m, 9.64, 1.64, 0.75, 0.18, 0.5)
    # Wheels in their houses, and the lamp under its chin.
    for _ in m.both("belly"):
        c = Body(m, [(-2.6, -1.12, 0.10, 0.10, 0.10), (-1.6, -1.12, 0.40, 0.40, 0.34), (0.6, -1.12, 0.42, 0.42, 0.36), (1.8, -1.10, 0.12, 0.12, 0.12)], 12, x=-1.05)
        c.skin("enamel")
        break
    a.lamp(m, [0, -0.95, 6.2], [0, -0.7, 0.7], 0.22, "coollamp", deep=0.12)
    m.write("NATO", [-5.6, 1.7, 0.8], UP, [0, 0, 1], 0.8, (0.20, 0.21, 0.23), 1.0, depth=0.6)
    m.marks[-1]["whole"] = True
    return m


def hammerhead():
    """The shark: a hammer across its nose with an eye and two great missiles on each end, gills, a fin on its back that holds the rotor, and a fan in its tail."""
    m = craft(512, 411)
    b = Body(m, [(-5.6, 0.62, 0.06, 0.10, 0.12, 2), (-4.2, 0.56, 0.20, 0.26, 0.26, 2), (-2.4, 0.36, 0.42, 0.52, 0.52, 2.1), (-0.8, 0.14, 0.78, 0.84, 0.84, 2.3), (1.0, 0.05, 0.86, 0.90, 0.92, 2.4), (2.6, -0.04, 0.74, 0.72, 0.74, 2.4), (3.8, -0.10, 0.62, 0.46, 0.50, 2.4), (4.6, -0.12, 0.40, 0.22, 0.30, 2.2)], 24)
    b.skin("enamel", a0=-20, a1=200, whole=True)
    b.skin("pale", a0=200, a1=340)
    b.skin("team", -3.6, -0.6, 40, 140, 0.02)
    b.hoops((-3.4, -1.9, -0.5), -30, 210, 0.026, 0.18)
    b.hoops((0.55,), -30, 40, 0.03, 0.18)
    b.lid(-0.3, 0.45, 5, 38)
    b.lid(-0.3, 0.45, 142, 175)
    for z in (0.95, 1.30, 1.65):    # gills, with light in them
        for v in (-2, 182):
            with m.only(0, 1):
                m.hose([b.at(z - 0.16 * t * t, v + 24 * t, 0.0) for t in (-1, -0.5, 0, 0.5, 1)], 0.055, "coilglow", 4)
    c = a.bubble(m, [(0.70, 0.62, 0.20, 0.12, 0.1), (1.15, 0.60, 0.50, 0.44, 0.1, 2.2), (2.0, 0.46, 0.58, 0.54, 0.1, 2.3), (2.9, 0.20, 0.50, 0.40, 0.1, 2.2), (3.6, 0.05, 0.28, 0.20, 0.1), (3.9, 0.0, 0.05, 0.04, 0.05)], "canopy", (1.2, 2.05, 2.9), (90,), 20)
    # A grin: teeth along the edge of the hammer.
    with twins(m, {}):
        for _ in m.both("hammer"):
            w = Wing(m, [([0.0, -0.08, 5.05], [0.0, -0.08, 3.10], 0.30), ([1.4, -0.05, 4.92], [1.4, -0.05, 3.25], 0.27), ([2.55, 0.0, 4.70], [2.55, 0.0, 3.35], 0.24)])
            w.skin("team", low="team", tip=False)
            w.seam([(0.05, 0.22), (1.95, 0.22)], 0.04)
            w.seam([(1, 0.05), (1, 0.95)], 0.035)
            w.rivets([(0.1, 0.28), (1.9, 0.28)], 0.22)
            for x in np.arange(0.30, 2.3, 0.34):
                with m.only(0, 2):
                    z = 5.05 - 0.13 * x
                    m.solid([[(x - 0.15, -0.10, z - 0.10), (x, -0.34, z + 0.02), (x + 0.15, -0.10, z - 0.12)], [(x + 0.15, -0.10, z - 0.30), (x, -0.34, z + 0.0), (x - 0.15, -0.10, z - 0.28)]], "ivory")
            # The pod on its end: two tubes, an eye outside.
            m.box([2.96, 0.0, 3.95], [0.66, 0.74, 2.30], "enamel", bevel=0.10, bottom=True, taper=(0.86, 0.94))
            m.box([2.96, 0.385, 3.75], [0.36, 0.05, 1.3], "team", bevel=0.02)
            for y in (0.17, -0.17):
                with m.only(0, 3), m.same("tube"):
                    m.tube([2.96, y, 4.9], [2.96, y, 5.14], 0.175, "gun", 12)
                    m.tube([2.96, y, 5.12], [2.96, y, 5.30], 0.125, "amber", 10, thin=0.03)
            with m.only(0, 3):
                m.tube([3.22, 0.02, 4.25], [3.34, 0.02, 4.25], 0.26, "gun", 12)
                m.disc([3.345, 0.02, 4.25], [1, 0, 0], 0.19, "coilglow", 12)
            with m.only(0, 2):
                m.disc([2.96, 0.0, 2.79], [0, 0, -1], 0.26, "black", 10)
            # Engines beside the mast.
            a.nacelle(m, 0.66, 0.92, [(-1.7, 0.20), (-1.2, 0.33), (0.2, 0.38), (0.75, 0.33)], "pale", 14)
            a.intake(m, 0.66, 0.92, 0.80, 0.33, "steel", 0.4)
            a.nozzle(m, 0.66, 0.92, -2.0, 0.24, 0.5, 10, "heated")
            # Fins of a shark, low and swept, with a rail for more.
            f = Wing(m, [([0.70, -0.20, 0.5], [0.70, -0.20, -0.9], 0.10), ([1.95, -0.42, -0.35], [1.95, -0.42, -1.05], 0.05), ([2.15, -0.44, -0.62], [2.15, -0.44, -1.05], 0.02)])
            f.skin("enamel", low="shadow")
            t = Wing(m, [([0.10, 0.66, -3.7], [0.10, 0.66, -4.55], 0.06), ([1.40, 0.74, -4.2], [1.40, 0.74, -4.75], 0.03)])
            t.skin("enamel", low="shadow")
            a.leg(m, [[0.62, -1.18, 2.5], [0.84, -1.36, 2.1], [0.86, -1.38, -1.2], [0.80, -1.30, -1.5]], 0.07, "gun")
            for z in (1.4, -0.7):
                a.leg(m, [[0.45, -0.60, z], [0.78, -0.95, z], [0.86, -1.38, z]], 0.06, "gun")
    # The tail fin of a shark with a fan in it.
    f = Wing(m, [([0, 0.05, -4.5], [0, 0.05, -5.7], 0.06), ([0, 0.62, -4.0], [0, 0.62, -6.05], 0.17), ([0, 1.45, -4.55], [0, 1.45, -6.35], 0.15), ([0, 2.2, -5.55], [0, 2.2, -6.55], 0.06), ([0, 2.45, -6.0], [0, 2.45, -6.6], 0.02)])
    f.skin("team")
    for s in (1, -1):
        with m.only(0, 2):
            m.tube([s * 0.10, 1.02, -5.15], [s * 0.21, 1.02, -5.15], 0.58, "enamel", 18)
            m.disc([s * 0.215, 1.02, -5.15], [s, 0, 0], 0.47, "black", 18)
        with m.baked():
            for t in np.arange(9) * TURN / 9:
                m.tube([s * 0.225, 1.02 + 0.08 * np.cos(t), -5.15 + 0.08 * np.sin(t)], [s * 0.225, 1.02 + 0.46 * np.cos(t + 0.3), -5.15 + 0.46 * np.sin(t + 0.3)], 0.03, "steel", 6)
    # The fin on its back carries the mast.
    f = Wing(m, [([0, 0.70, 0.75], [0, 0.70, -1.75], 0.34), ([0, 1.25, 0.30], [0, 1.25, -1.40], 0.24), ([0, 1.55, 0.05], [0, 1.55, -0.95], 0.16)])
    f.skin("team")
    m.tube([0, 1.4, -0.2], [0, 1.78, -0.2], 0.13, "gun", 8)
    with part(m, 8):
        a.blades(m, [0, 1.80, -0.2], UP, 4.7, 5, 0.46, "blade", "amber", 0.09, 0.32, "main rotor", sweep=0.4, share=0.93, droop=0.02)
        a.hub(m, 0, 1.80, -0.2, 0.30, 0.30, "gun", "polished", 5, 0.55)
    a.tips(m, 3.0, 0.42, 3.0, 0.16, 0.24)
    with m.only(0, 2):
        m.box([0, 2.5, -6.4], [0.12, 0.12, 0.2], "white_lamp")
        m.lathe([0, -1.02, 3.3], [(0.0, 0), (0.20, 0.06), (0.26, 0.20), (0.24, 0.42)], "gun", 12)
        m.disc([0, -0.82, 3.56], [0, -0.2, 1], 0.14, "coilglow", 10)
    return m


def haversack():
    """A rucksack with two rotors: a white frame of a helicopter that has buckled on a huge pack of canvas, with pockets, brass buckles and a rolled blanket in the colour of the side across its back."""
    m = craft(512, 6131)
    b = Body(m, [(-7.0, 0.80, 0.30, 0.42, 0.46, 2.4), (-6.0, 0.60, 0.70, 0.82, 0.88, 2.8), (-4.0, 0.42, 0.88, 0.98, 0.98, 3.0), (3.6, 0.38, 0.90, 0.98, 0.98, 3.0), (5.4, 0.20, 0.84, 0.86, 0.84, 2.7), (6.5, -0.02, 0.58, 0.56, 0.56, 2.4), (7.0, -0.14, 0.24, 0.22, 0.24, 2.2)], 24)
    b.skin("enamel", z1=5.0, whole=True)
    b.skin("canopy", 5.0, 7.0, -25, 205)
    b.skin("pale", 5.0, 7.0, 205, 335)
    a.frames(b, (5.0, 5.75, 6.4), (-25, 20, 55, 90, 125, 160, 205), -25, 205, 5.0, 6.9, 0.045)
    b.skin("team", -6.6, -3.9, -25, 205, 0.02)
    b.skin("team", 3.55, 4.8, -25, 35, 0.02)
    b.skin("team", 3.55, 4.8, 145, 205, 0.02)
    b.hoops((-5.2, -3.7, 3.45, 4.9), -40, 220, 0.03, 0.2, 0.025)
    # The pack: soft and full, pinched by its straps.
    pack = [(-3.45, 1.05, 0.60), (-3.2, 1.55, 0.95), (-2.55, 1.70, 1.06), (-1.72, 1.98, 1.24), (-0.9, 1.72, 1.08), (0.0, 2.02, 1.26), (0.9, 1.72, 1.08), (1.72, 1.98, 1.24), (2.55, 1.70, 1.06), (3.2, 1.55, 0.95), (3.45, 1.05, 0.60)]
    p = Body(m, [(z, -0.42, w, h, h, 3.0) for z, w, h in pack], 24)
    p.skin("sack", ends="sack")
    for z in (-2.55, -0.9, 0.9, 2.55):
        # Straps over everything, with buckles of brass.
        path = [(-1.74, -0.60), (-1.72, 0.10), (-1.50, 0.62), (-0.90, 1.28), (-0.48, 1.46), (0.48, 1.46), (0.90, 1.28), (1.50, 0.62), (1.72, 0.10), (1.74, -0.60)]
        with m.only(0, 3), m.same("strap"):
            m.sheet([[(x, y, z - 0.17), (x, y, z + 0.17)] for x, y in path], "gun", crease=60, coarse=((0, 2, 3, 6, 7, 9), range(2)))
        with m.only(0, 2):
            for s in (1, -1):
                with m.same("buckle"):
                    m.box([s * 1.22, 1.00, z], [0.30, 0.30, 0.50], "polished", bevel=0.05)
    for _ in m.both("pockets"):
        for z in (-1.75, 0.0, 1.75):
            with m.same("pocket"):
                m.box([2.06, -0.62, z], [0.62, 1.05, 1.22], "sack", bevel=0.14, bottom=True)
                m.box([2.10, 0.00, z], [0.80, 0.24, 1.36], "canvas", bevel=0.09, bottom=True)
                with m.only(0, 2):
                    m.box([2.42, -0.36, z], [0.07, 0.66, 0.20], "gun")
                    m.box([2.47, -0.50, z], [0.05, 0.22, 0.30], "polished", bevel=0.02)
    # The blanket: a thick roll across its back, spirals at its ends.
    for z, r, paint in ((-1.75, 0.42, "team"), (0.0, 0.36, "team")):
        rows = [[[x, 1.50 + k * r * np.cos(t), z + k * r * np.sin(t)] for t in np.arange(14) * TURN / 14] for x, k in ((-1.75, 0.80), (-1.62, 1.0), (-0.9, 0.94), (0, 1.0), (0.9, 0.94), (1.62, 1.0), (1.75, 0.80))]
        m.loft(rows, paint, ends="sack", crease=50, coarse=((1, 3, 5), range(0, 15, 2)))
        with m.only(0, 2):
            for x in (-0.9, 0.9):
                m.tube([x - 0.10, 1.50, z], [x + 0.10, 1.50, z], r * 1.06, "gun", 12)
        for s in (1, -1):
            with m.baked():
                m.hose([[s * 1.76, 1.50 + 0.40 * r / 0.42 * t * np.cos(t * 14), z + 0.40 * r / 0.42 * t * np.sin(t * 14)] for t in np.linspace(0.1, 0.8, 24)], 0.03, "canvas", 5)
    # What hangs on every good rucksack: a kettle, a coil of rope, a spade.
    with m.only(0, 2):
        m.lathe([-1.52, 0.62, 3.0], [(0.22, 0), (0.24, 0.20), (0.12, 0.34)], "polished", 10, cap="gun")
        n.coil(m, 1.05, 1.02, -3.0, 0.34)
        m.box([-1.62, 0.70, -0.9], [0.10, 0.10, 1.5], "wood")
        m.box([-1.62, 0.72, -1.85], [0.36, 0.08, 0.5], "steel", taper=(0.8, 1))
    # The front mast, and the tall pylon behind with its engines.
    f = Wing(m, [([0, 0.95, 5.75], [0, 0.95, 3.35], 0.46), ([0, 1.55, 5.30], [0, 1.55, 3.75], 0.36), ([0, 1.92, 5.0], [0, 1.92, 4.0], 0.24)])
    f.skin("team")
    t = Wing(m, [([0, 0.8, -3.3], [0, 0.8, -7.15], 0.52), ([0, 2.0, -3.9], [0, 2.0, -7.15], 0.42), ([0, 3.05, -4.45], [0, 3.05, -6.85], 0.30)])
    t.skin("team")
    t.seam([(0.3, 0.70), (1.95, 0.70)], 0.045, (1, -1))
    t.seam([(0.9, 0.06), (0.9, 0.96)], 0.035, (1, -1))
    for _ in m.both("engine"):
        a.nacelle(m, 0.90, 1.42, [(-6.4, 0.26), (-5.8, 0.40), (-4.4, 0.44), (-3.9, 0.38)], "enamel", 14)
        a.intake(m, 0.90, 1.42, -3.86, 0.38, "steel", 0.4)
        a.nozzle(m, 0.90, 1.42, -6.85, 0.28, 0.6, 10, "heated")
        with m.only(0, 2):
            for z in (3.9, -4.5):
                a.leg(m, [[0.70, -0.40, z], [1.12, -1.35, z]], 0.10, "steel")
                a.wheel(m, 1.20, -1.40, z, 0.38, 0.34)
        for z in (4.55, 3.85):
            b.port(z, 14, 0.18, "warmlamp")
    for y, z, r_part, start in ((2.12, 4.55, 8, 0.0), (3.32, -5.4, 9, 0.5)):
        m.tube([0, y - 0.30, z], [0, y, z], 0.15, "gun", 8)
        with part(m, r_part):
            with m.same("rotor"):
                a.blades(m, [0, y, z], UP, 5.1, 3, 0.62, "blade", "amber", 0.08, 0.30, "blade", way=1 if r_part == 8 else 1, start=start, share=0.92, droop=0.03) if r_part == 8 else a.blades(m, [0, y, z], UP, 5.1, 3, 0.62, "blade", "amber", 0.08, 0.30, "blade of the back", way=-1, start=start, share=0.92, droop=0.03)
            a.hub(m, 0, y, z, 0.34, 0.32, "gun", "polished", 3, 0.62)
    a.tips(m, 2.48, 0.06, 2.55, 0.14, 0.24)
    a.lamp(m, [0, -0.72, 6.1], [0, -0.6, 0.8], 0.22, "coollamp", deep=0.12)
    return m


def shrike():
    """The butcher bird: a hooked black beak, a black mask with two eyes that glow, wings on which four fans sit, a long tail, and two missiles like thorns below."""
    m = craft(512, 51)
    b = Body(m, [(-1.30, 0.29, 0.06, 0.05, 0.05), (-0.85, 0.26, 0.19, 0.15, 0.15), (-0.15, 0.24, 0.30, 0.23, 0.21, 2.2), (0.45, 0.22, 0.27, 0.22, 0.18, 2.2), (0.86, 0.21, 0.21, 0.19, 0.16), (1.12, 0.19, 0.14, 0.13, 0.11), (1.26, 0.17, 0.08, 0.07, 0.07)], 18)
    b.skin("enamel", z1=0.62, whole=True)
    b.skin("gun", 0.62, 1.26)    # the mask
    b.skin("team", -1.0, 0.42, 55, 125, 0.012)
    b.hoops((-0.55, 0.02), -20, 200, 0.014)
    b.hoops((0.60,), 0, 360, 0.02)
    a.lathe_z(m, 0, 0.16, 1.2, [(0, 0.085), (0.12, 0.066), (0.26, 0.036)], "amber", 8)
    m.hose([[0, 0.165, 1.44], [0, 0.13, 1.51], [0, 0.07, 1.525]], 0.032, "amber", 5)
    with m.only(0, 1):
        m.box([0, 0.475, -0.35], [0.12, 0.05, 0.30], "gun", bevel=0.015)
    for _ in m.both("side"):
        with m.only(0, 2):
            m.tube(b.at(0.90, 38, -0.03), b.at(0.90, 38, 0.02), 0.062, "coilglow", 8)
        # Swept arms like wings, from the body to the hubs.
        for z0, z1, z in ((0.50, -0.02, 0.66), (-0.14, -0.72, -0.70)):
            w = Wing(m, [([0.16, 0.27, z0], [0.16, 0.27, z1], 0.055), ([0.60, 0.26, (z0 + z) / 2 + 0.05], [0.60, 0.26, (z1 + z) / 2 - 0.03], 0.040), ([1.06, 0.22, z + 0.08], [1.06, 0.22, z - 0.08], 0.024)])
            w.skin("enamel", low="shadow", tip=False)
            w.seam([(0.6, 0.02), (0.6, 0.98)], 0.014)
        f = Wing(m, [([0.05, 0.32, -0.80], [0.05, 0.32, -1.34], 0.028), ([0.42, 0.62, -1.20], [0.42, 0.62, -1.52], 0.012)])
        f.skin("team")
        a.missile(m, 0.43, 0.06, 1.02, 1.74, 0.108, "gun", "amber", "gun", fan=2.0)
        a.pylon(m, [0.43, 0.27, 0.0], [0.43, 0.14, 0.0], 0.42, 0.05, "gun")
        with m.only(0, 1):
            m.hose([[0.15, 0.10, 0.34], [0.24, -0.20, 0.36], [0.24, -0.23, -0.42], [0.15, 0.12, -0.40]], 0.018, "gun", 5)
    for k, (sx, sz) in enumerate([(-1, -1), (1, -1), (-1, 1), (1, 1)]):
        x, z = 1.06 * sx, 0.68 * sz - 0.02
        a.duct(m, x, 0.185, z, 0.425, 0.15, 0.075, "team", "team", "gun", 20)
        a.bars(m, x, 0.19, z, 0.43, 3, 0.03, 0.03, "gun", 0.5, last=1)
        with m.same("motor"):
            m.lathe([x, 0.17, z], [(0.07, 0), (0.08, 0.10)], "gun", 8)
        with part(m, 8 + k):
            a.blades(m, [x, 0.295, z], UP, 0.415, 4, 0.13, "blade", "chalk" if sz > 0 else "amber", 0.12, 0.8, f"fan {k % 2} {sz}", way=-1 if k % 2 else 1, share=0.82)
            a.hub(m, x, 0.30, z, 0.065, 0.08, "gun", "amber")
    a.tips(m, 1.56, 0.26, 0.66, 0.05, 0.12)
    return m


def hush():
    """It listens and drowns out: a white drop between two large fans, with a great dish on its back whose rim glows as it turns, and long aerials that end in cold light."""
    m = craft(512, 71)
    b = Body(m, [(-3.65, 1.04, 0.06, 0.07, 0.07), (-3.0, 0.98, 0.20, 0.22, 0.22), (-2.1, 0.84, 0.42, 0.42, 0.44), (-1.0, 0.70, 0.76, 0.68, 0.70, 2.2), (0.2, 0.62, 0.88, 0.76, 0.78, 2.3), (1.3, 0.55, 0.78, 0.64, 0.68, 2.2), (2.1, 0.47, 0.56, 0.48, 0.50), (2.65, 0.39, 0.32, 0.29, 0.29), (2.98, 0.34, 0.06, 0.05, 0.05)], 24)
    b.skin("enamel", whole=True)
    a.pane(b, 1.15, 2.86, 8, 172, "canopy", (1.75, 2.3), (52, 90, 128), 0.03)
    b.skin("team", -3.3, -1.55, 30, 150, 0.015)
    b.hoops((-2.6, -1.5, -0.6, 0.95), -50, 230, 0.022, 0.16, 0.018)
    b.lid(-0.35, 0.45, 10, 40)
    b.lid(-0.35, 0.45, 140, 170)
    with twins(m, {9: 8}):    # its first rotor is the one at starboard
        for _ in m.both("side"):
            x = 2.35
            w = Wing(m, [([0.55, 0.90, 1.05], [0.55, 0.90, -0.80], 0.17), ([1.25, 0.90, 0.72], [1.25, 0.90, -0.50], 0.12)])
            w.skin("enamel", low="shadow", tip=False)
            a.duct(m, x, 0.58, 0.10, 1.12, 0.54, 0.24, "team", "enamel", "dark", 28)
            with m.only(0, 2):
                m.lathe([x, 0.58, 0.10], [(1.10, 0.10), (1.10, 0.18)][::-1], "coilglow", 24)
            a.bars(m, x, 0.66, 0.10, 1.12, 5, 0.06, 0.12, "gun", 0.3)
            with m.only(0, 2):
                m.lathe([x, 0.58, 0.10], [(0.10, 0), (0.24, 0.10), (0.24, 0.28)], "gun", 12)
            with part(m, 9):
                a.blades(m, [x, 0.92, 0.10], UP, 1.08, 9, 0.30, "blade", "chalk", 0.18, 0.75, "fan", way=-1, sweep=0.5, share=0.90)
                a.hub(m, x, 0.92, 0.10, 0.22, 0.20, "gun", "polished")
            with m.only(0, 1):
                for t in (0.4, 1.2, 2.0, 2.8):
                    m.box([x + 1.37 * np.sin(t), 0.90, 0.10 + 1.37 * np.cos(t)], [0.10, 0.10, 0.10], "coilglow")
            # Aerials: long blades that sweep back, each with a cold light at its end.
            for front, back, tip, high in ((1.55, 1.15, [1.78, 0.62, 1.70], 0.52), (-1.05, -1.60, [2.15, 0.94, -2.45], 0.74)):
                tip = np.array(tip)
                f = Wing(m, [([0.5, high, front], [0.5, high, back], 0.05), (tip + [0, 0, 0.10], tip - [0, 0, 0.14], 0.022)])
                f.skin("pale", low="shadow")
                with m.only(0, 3):
                    m.box(tip + [0.05, 0, -0.02], [0.12, 0.11, 0.46], "coilglow", bottom=True)
            # The tail.
            t = Wing(m, [([0.06, 1.05, -2.85], [0.06, 1.05, -3.60], 0.06), ([1.18, 1.14, -3.10], [1.18, 1.14, -3.66], 0.035)])
            t.skin("enamel", low="shadow", tip=False)
            f = Wing(m, [([1.18, 0.80, -3.12], [1.18, 0.80, -3.56], 0.03), ([1.18, 1.14, -2.96], [1.18, 1.14, -3.68], 0.05), ([1.26, 1.92, -3.50], [1.26, 1.92, -3.84], 0.02)])
            f.skin("team")
            f.seam([(0.2, 0.66), (1.9, 0.66)], 0.03, (1, -1))
            a.leg(m, [[0.66, -0.34, 1.6], [0.70, -0.46, 1.35], [0.70, -0.46, -1.15], [0.66, -0.38, -1.35]], 0.05, "gun")
            for z in (0.85, -0.70):
                a.leg(m, [[0.42, 0.06, z], [0.62, -0.15, z], [0.70, -0.45, z]], 0.045, "gun")
    # Three swords on the boom, an ear under the chin.
    for z, high in ((-1.72, 0.50), (-2.15, 0.44), (-2.55, 0.38)):
        f = Wing(m, [([0, b.top(z) - 0.05, z + 0.16], [0, b.top(z) - 0.05, z - 0.16], 0.025), ([0, b.top(z) + high, z - 0.12], [0, b.top(z) + high, z - 0.24], 0.012)])
        f.skin("gun", last=2)
    with m.only(0, 2):
        m.lathe([0, -0.30, 1.75], [(0.0, 0.0), (0.16, 0.04), (0.24, 0.16), (0.22, 0.34)], "gun", 12)
        m.disc([0, -0.10, 1.99], [0, 0, 1], 0.12, "coilglow", 8)
    # The dish on its smooth foot.
    m.loft([[(k * w, y, -0.55 + v * l) for k, v in [(np.sin(t), np.cos(t)) for t in np.arange(12) * TURN / 12]] for y, w, l in ((1.18, 0.46, 1.0), (1.38, 0.24, 0.60), (1.58, 0.36, 0.50))], "enamel", ends=False, crease=60)
    with part(m, 3):
        for first, last, sides in ((0, 1, 28), (2, 2, 18), (3, 3, 12)):
            spin = lambda profile: [[[np.sin(t) * r, 1.54 + y, -0.55 + np.cos(t) * r] for t in np.arange(sides) * TURN / sides] for r, y in profile]
            every = lambda k: (range(k), range(sides + 1))
            with m.only(first, last):
                m.sheet(spin([(0.30, 0.0), (0.92, 0.05), (1.16, 0.13)]), "shadow", True, 50, coarse=every(3))
                m.sheet(spin([(1.16, 0.13), (1.19, 0.18), (1.14, 0.235)]), "coilglow", True, 60, coarse=((0, 2), range(sides + 1)))
                m.sheet(spin([(1.14, 0.235), (0.98, 0.29)]), "enamel", True, 50, coarse=every(2))
                m.sheet(spin([(0.98, 0.29), (0.66, 0.355)]), "team", True, 50, coarse=every(2))
                m.sheet(spin([(0.66, 0.355), (0.34, 0.395), (0.0, 0.41)]), "enamel", True, 50, coarse=every(3))
        with m.only(0, 3):    # a bar across it shows that it turns
            m.box([0, 1.92, -0.55], [0.22, 0.10, 1.9], "gun", taper=(0.7, 0.96))
            for s in (1, -1):
                m.box([0, 1.96, -0.55 + s * 0.78], [0.24, 0.07, 0.22], "coilglow")
    a.tips(m, 3.72, 0.98, 0.1, 0.10, 0.30)
    return m


# ---- The Soviet Union ----

def humpback():
    """A whale of iron: a riveted back, a pale belly in folds, a mouth of brass whalebone with fire behind it, an eye on each side, a hump that breathes smoke, and flippers and flukes in the colour of the side."""
    m = craft(1024, 6141)
    b = Body(m, [(-8.6, 1.50, 0.14, 0.20, 0.18), (-7.0, 1.36, 0.30, 0.40, 0.36), (-5.2, 0.98, 0.72, 0.82, 0.86), (-3.6, 0.42, 1.46, 1.34, 1.50, 2.3), (-1.6, 0.06, 1.98, 1.76, 2.00, 2.5), (1.2, -0.06, 2.14, 1.86, 2.10, 2.6), (4.0, -0.10, 2.08, 1.78, 2.04, 2.6), (6.0, -0.22, 1.82, 1.44, 1.72, 2.5), (7.5, -0.44, 1.26, 0.90, 1.12, 2.4), (8.4, -0.60, 0.66, 0.44, 0.56, 2.2), (8.8, -0.66, 0.16, 0.10, 0.14)], 28)
    b.skin("forged", a0=-13, a1=193, whole=True)
    b.skin("ivory", a0=193, a1=347, z0=-3.6, whole=True)
    b.skin("lowsteel", a0=193, a1=347, z1=-3.6)
    # The coat of the country: two broad plates on each flank.
    for v in ((16, 52), (128, 164)):
        for z0, z1 in ((-2.9, 0.4), (0.7, 3.6)):
            b.plate(z0, z1, *v, 0.06, "bone", 0.12, bolts=0.34)
    b.hoops((-6.2, -4.6, -3.1, 0.55, 3.9), -13, 193, 0.05, 0.30, 0.05)
    # Folds along the throat.
    for v in np.arange(203, 340, 13.4):
        with m.baked():
            m.hose([b.at(z, v + (270 - v) * 0.0, 0.01) for z in np.linspace(-2.2, 7.9, 22)], 0.075, "rust", 6)
    # The mouth: a long line that smiles, with whalebone of brass and fire behind it.
    for s in (1, -1):
        v = lambda z: (-6 + 11 * ((z - 3.6) / 4.6) ** 2 * (1 if z < 3.6 else -0.35)) if s > 0 else 180 - (-6 + 11 * ((z - 3.6) / 4.6) ** 2 * (1 if z < 3.6 else -0.35))
        zs = np.linspace(3.5, 8.25, 9)
        with m.only(0, 3):
            grid = [[b.at(z, v(z) - s * k, 0.03) for k in (9, 0)] for z in zs]
            m.sheet([g[::1] if s > 0 else g[::-1] for g in grid], "ember", crease=70, coarse=(range(0, 9, 2), range(2)))
        with m.only(0, 2):
            m.hose([b.at(z, v(z) + s * 1, 0.05) for z in zs], 0.085, "polished", 5)
            m.hose([b.at(z, v(z) - s * 10, 0.05) for z in zs], 0.085, "polished", 5)
        with m.baked():
            for z in np.linspace(3.7, 8.1, 24):
                m.tube(b.at(z, v(z), 0.05), b.at(z, v(z) - s * 9, 0.05), 0.045, "polished", 6)
        # The eye.
        at, way = b.at(3.0, v(3.5) + s * 5), b.normal(3.0, 5 if s > 0 else 175)
        with m.only(0, 2):
            m.tube(at - way * 0.1, at + way * 0.14, 0.50, "polished", 16)
            m.disc(at + way * 0.145, way, 0.37, "warmlamp", 16)
            m.tube(at + way * 0.10, at + way * 0.20, 0.15, "iron", 10)
    # The windows of the pilots are its brow.
    a.pane(b, 5.75, 7.35, 38, 142, "amberglass", (6.5,), (64, 90, 116), 0.06, "iron", 0.03)
    # Barnacles on its brow, a blowhole with a brass rim, a plate over the nose.
    b.band(7.55, 0.20, 0.05, "polished", 10, 170)
    b.plate(7.68, 8.45, 25, 155, 0.05, "lowsteel", 0.10, bolts=0.22)
    with m.only(0, 2):
        at, way = b.at(5.1, 90), b.normal(5.1, 90)
        m.tube(at - way * 0.1, at + way * 0.10, 0.34, "polished", 14)
        m.disc(at + way * 0.105, way, 0.24, "ember", 12)
        for k, (z, v, r) in enumerate(((4.7, 62, 0.17), (4.35, 70, 0.12), (4.55, 48, 0.12), (4.75, 118, 0.15), (4.4, 128, 0.11), (6.0, 24, 0.14), (6.35, 28, 0.10), (6.1, 156, 0.13))):
            at, way = b.at(z, v), b.normal(z, v)
            m.tube(at - way * 0.05, at + way * r * 0.9, r * 1.25, "ivory", 8, thin=r * 0.7)
    # The hump: engines under a hood in the colour of the side, two chimneys, the mast.
    h = Body(m, [(-3.6, 1.55, 0.30, 0.26, 0.4), (-2.5, 1.72, 0.92, 0.72, 0.5, 2.4), (-0.4, 1.78, 1.22, 1.06, 0.5, 2.6), (1.4, 1.72, 1.12, 0.92, 0.5, 2.6), (2.9, 1.52, 0.72, 0.54, 0.4, 2.4), (3.6, 1.40, 0.24, 0.20, 0.3)], 22)
    h.skin("team", a0=-12, a1=192)
    h.hoops((-1.7, 0.9), 0, 180, 0.05, 0.28, 0.045)
    h.band(-2.55, 0.22, 0.05, "polished", 0, 180)
    h.band(2.2, 0.22, 0.05, "polished", 0, 180)
    for _ in m.both("hump"):
        a.intake(m, 0.66, 2.05, 3.05, 0.40, "polished", 0.5, 0.45)
        a.nacelle(m, 0.66, 2.05, [(1.8, 0.36), (2.95, 0.40)], "iron", 14)
        with m.only(0, 3), m.same("chimney"):
            m.tube([0.72, 2.2, -2.5], [0.86, 3.05, -3.05], 0.26, "iron", 10, thin=0.30)
            m.disc([0.864, 3.075, -3.066], [0.14, 0.85, -0.55], 0.235, "ember", 10)
            with m.only(0, 2):
                m.tube([0.83, 2.88, -2.94], [0.855, 3.02, -3.03], 0.35, "polished", 10)
    star(m, 0, h.top(1.35) - 0.02, 1.35, 0.62, 0.06, 1.2)
    # Flippers and flukes.
    for _ in m.both("fins"):
        w = Wing(m, [([1.75, -0.55, 3.2], [1.75, -0.55, 0.7], 0.26), ([3.0, -0.72, 2.75], [3.0, -0.72, 0.55], 0.22), ([4.2, -0.95, 1.55], [4.2, -0.95, -0.15], 0.14), ([4.95, -1.15, 0.15], [4.95, -1.15, -0.65], 0.06), ([5.1, -1.2, -0.45], [5.1, -1.2, -0.75], 0.02)], curved=True)
        w.skin("team", low="lowsteel")
        w.slab(0.4, 2.6, 0.02, 0.10, 0.02, "polished")
        w.seam([(0.3, 0.5), (3.2, 0.5)], 0.05)
        w.rivets([(0.3, 0.58), (3.0, 0.58)], 0.3, 0.045)
        w.rivets([(0.3, 0.20), (3.0, 0.20)], 0.3, 0.045)
        f = Wing(m, [([0.05, 1.52, -6.7], [0.05, 1.52, -8.35], 0.17), ([1.2, 1.62, -7.0], [1.2, 1.62, -8.75], 0.14), ([2.4, 1.80, -7.8], [2.4, 1.80, -9.0], 0.08), ([3.15, 1.98, -8.7], [3.15, 1.98, -9.1], 0.03)], curved=True)
        f.skin("team", low="lowsteel")
        f.rivets([(0.3, 0.18), (2.6, 0.18)], 0.28, 0.04)
        f.seam([(0.2, 0.62), (2.5, 0.62)], 0.045)
        for z in (2.0, 1.1, -0.9, -1.8):
            b.port(z, 6, 0.21, "ember", "polished", last=2)
        # The shells at the back, and wheels.
        with m.only(0, 2):
            for y in (0.5, -0.6):
                m.box([1.72, y, -3.1], [0.26, 0.30, 0.55], "iron", bevel=0.05)
            for z in (-1.7, -0.6):
                a.wheel(m, 1.72, -2.10, z, 0.48, 0.44)
            m.box([1.66, -1.72, -1.15], [0.30, 0.6, 1.3], "iron", bevel=0.05)
            a.wheel(m, 0.26, -2.18, 5.4, 0.42, 0.3)
        b.seam([(-5.4, 272), (-2.7, 272)], 0.07)
    b.seam([(-2.9, v) for v in np.linspace(196, 344, 12)], 0.07)
    with m.only(0, 1):
        m.tube([0, -1.6, 5.3], [0, -2.18, 5.4], 0.15, "iron", 6)
    # The fin with a small rotor in a ring.
    f = Wing(m, [([0, 1.55, -6.4], [0, 1.55, -8.3], 0.16), ([0, 2.6, -7.2], [0, 2.6, -8.75], 0.12), ([0, 3.45, -7.95], [0, 3.45, -8.95], 0.06)])
    f.skin("forged")
    f.slab(1.2, 1.95, 0.05, 0.95, 0.03, "team", (1, -1))
    m.tube([-0.38, 2.72, -8.2], [0.12, 2.72, -8.2], 0.16, "iron", 8)
    a.blades(m, [-0.40, 2.72, -8.2], [-1, 0, 0], 1.2, 5, 0.34, "blade", "amber", 0.10, 0.6, "tail rotor", last=2)
    # One huge rotor.
    m.tube([0, 2.6, -0.2], [0, 3.5, -0.2], 0.30, "iron", 10)
    with part(m, 8):
        a.blades(m, [0, 3.52, -0.2], UP, 7.6, 7, 0.64, "blade", "amber", 0.09, 0.30, "great rotor", share=0.93, droop=0.05)
        a.hub(m, 0, 3.52, -0.2, 0.62, 0.52, "iron", "polished", 7, 0.95)
    a.tips(m, 5.08, -1.14, -0.30, 0.18, 0.5)
    return m


def boar():
    """A wild boar: a snout with two nostrils that glow, four tusks of ivory, bristles of iron along its back, small angry eyes, shoulders full of rockets, and two rotors one above the other."""
    m = craft(512, 431)
    b = Body(m, [(-5.7, 1.00, 0.10, 0.14, 0.14), (-4.4, 0.86, 0.28, 0.32, 0.34), (-3.0, 0.48, 0.78, 0.74, 0.80, 2.4), (-1.4, 0.08, 1.38, 1.18, 1.22, 2.8), (0.6, 0.0, 1.54, 1.30, 1.28, 3.0), (2.2, -0.08, 1.36, 1.14, 1.12, 2.8), (3.3, -0.26, 1.00, 0.80, 0.82, 2.6), (4.2, -0.42, 0.70, 0.54, 0.54, 2.5), (4.85, -0.46, 0.56, 0.44, 0.44, 2.4)], 24)
    b.skin("forged", whole=True)
    b.skin("lowsteel", -4.4, 4.2, 215, 325, 0.03)
    b.hoops((-3.6, -1.7, 1.45, 3.3), -40, 220, 0.05, 0.24, 0.045)
    # The snout: a disc of worn leather in a brass ring, two hot nostrils.
    b.band(4.78, 0.24, 0.07, "polished")
    for s in (1, -1):
        with m.only(0, 3):
            m.tube([s * 0.23, -0.40, 4.80], [s * 0.23, -0.40, 4.93], 0.20, "iron", 10)
            m.disc([s * 0.23, -0.40, 4.935], [0, 0, 1], 0.14, "ember", 10)
    with m.only(0, 2):
        m.face([[0.55 * np.cos(t), -0.46 + 0.43 * np.sin(t), 4.86] for t in np.arange(14) * TURN / 14], "rust")
    # Plates on the brow and the cheeks: the coat of the country.
    b.plate(2.35, 3.95, 66, 114, 0.07, "bone", 0.12, bolts=0.24)
    for v in ((4, 40), (140, 176)):
        b.plate(-0.9, 1.25, *v, 0.07, "bone", 0.12, bolts=0.24)
    # Two cabins behind each other, with angry brows.
    for z, h in ((1.55, 0.98), (0.15, 1.18)):
        with m.same("cabin"):
            a.bubble(m, [(z - 0.75, h, 0.30, 0.12, 0.2), (z - 0.30, h, 0.60, 0.50, 0.2, 2.3), (z + 0.30, h - 0.08, 0.60, 0.44, 0.2, 2.3), (z + 0.80, h - 0.26, 0.40, 0.20, 0.2)], "amberglass", (z - 0.28, z + 0.32), (55, 90, 125), 14, 0.05, "iron")
    # Bristles: exhausts and iron spines along the back.
    with m.only(0, 3):
        for k, z in enumerate((-1.75, -2.25, -2.75, -3.25, -3.75)):
            y, w = b.top(z), 0.34 - 0.04 * k
            for s in (1, -1):
                m.solid([[(s * w * 0.4, y - 0.12, z + 0.22), (s * w * 1.5, y + 0.52 - 0.05 * k, z - 0.42), (s * w * 1.1, y - 0.16, z - 0.12)][::s], [(s * w * 1.1, y - 0.16, z - 0.12), (s * w * 1.5, y + 0.52 - 0.05 * k, z - 0.42), (s * w * 0.4, y - 0.12, z + 0.22)][::s]], "polished" if k % 2 else "iron")
    with twins(m, {}):
        for _ in m.both("side"):
            # Tusks: guns inside of ivory.
            with m.only(0, 2):
                m.hose([[0.74, -0.80, 3.4], [1.12, -0.98, 4.1], [1.36, -0.80, 4.85], [1.36, -0.32, 5.45]], 0.20, "ivory", 8)
                m.tube([1.36, -0.34, 5.42], [1.26, 0.20, 5.90], 0.195, "ivory", 8, thin=0.03)
                m.tube([1.00, -0.92, 3.86], [1.13, -0.97, 4.12], 0.25, "polished", 10)
                m.tube([0.86, -0.20, 4.0], [1.20, 0.05, 4.75], 0.13, "ivory", 7, thin=0.02)
                m.tube([0.62, -0.95, 3.2], [0.62, -1.0, 5.2], 0.09, "iron", 8)
            with m.only(3):
                m.tube([0.8, -0.8, 3.4], [1.36, -0.5, 5.2], 0.22, "ivory", 6)
                m.tube([1.36, -0.5, 5.2], [1.26, 0.20, 5.90], 0.2, "ivory", 6, thin=0.03)
            # The eye under its brow.
            at, way = b.at(3.45, 33), b.normal(3.45, 33)
            m.disc(at + way * 0.03, way, 0.15, "warmlamp", 8)
            with m.only(0, 2):
                m.box(at + way * 0.06 + UP * 0.16, [0.34, 0.09, 0.5], "iron", bottom=True)
            # Shoulders: thick short wings.
            w = Wing(m, [([1.2, 0.16, 1.25], [1.2, 0.16, -1.15], 0.30), ([3.3, -0.06, 0.95], [3.3, -0.06, -1.05], 0.20), ([3.75, -0.10, 0.45], [3.75, -0.10, -0.85], 0.12)])
            w.skin("team", low="lowsteel")
            w.slab(0.05, 1.0, 0.03, 0.10, 0.02, "polished")
            w.rivets([(0.1, 0.18), (1.0, 0.18)], 0.24, 0.045)
            w.rivets([(0.1, 0.80), (1.0, 0.80)], 0.24, 0.045)
            w.seam([(0.5, 0.12), (0.5, 0.95)], 0.05)
            for x in (2.05, 3.15):    # two boxes with two rockets each: eight in all
                with m.same("rocket box"):
                    m.box([x, -0.56, 0.0], [0.92, 0.56, 2.0], "iron", bottom=True, bevel=0.08)
                    m.box([x, -0.56, 0.62], [0.98, 0.62, 0.20], "polished", bottom=True, bevel=0.03)
                    for q in (-0.22, 0.22):
                        with m.only(0, 2):
                            m.tube([x + q, -0.56, 0.98], [x + q, -0.56, 1.10], 0.185, "dark", 10)
                        m.tube([x + q, -0.56, 1.05], [x + q, -0.56, 1.42], 0.13, "amber", 8, thin=0.02)
            # Engines like clenched muscles.
            a.nacelle(m, 0.86, 1.24, [(-2.3, 0.30), (-1.6, 0.46), (-0.2, 0.48), (0.25, 0.42)], "lowsteel", 14)
            a.intake(m, 0.86, 1.24, 0.34, 0.42, "polished", 0.4, 0.4)
            a.nozzle(m, 0.86, 1.24, -2.75, 0.32, 0.6, 10, "iron", "flameglow")
            with m.only(0, 2):
                m.box([1.38, -1.05, -1.4], [0.24, 0.6, 0.5], "iron", bevel=0.05)
                a.wheel(m, 1.56, -1.36, -1.4, 0.50, 0.44)
                a.wheel(m, 0.26, -1.42, 2.6, 0.42, 0.26)
            t = Wing(m, [([0.12, 0.98, -4.5], [0.12, 0.98, -5.6], 0.10), ([1.75, 1.06, -4.8], [1.75, 1.06, -5.7], 0.07)])
            t.skin("forged", low="lowsteel", tip=False)
            f = Wing(m, [([1.75, 0.35, -4.75], [1.75, 0.35, -5.6], 0.06), ([1.75, 1.06, -4.6], [1.75, 1.06, -5.8], 0.09), ([1.80, 2.05, -5.2], [1.80, 2.05, -5.95], 0.05)])
            f.skin("team")
            f.rivets([(0.2, 0.2), (1.8, 0.2)], 0.2, 0.035, -1)
    # The mast with both rotors: one turns left, one right.
    m.lathe([0, 1.15, -0.6], [(0.66, 0), (0.60, 0.40), (0.32, 0.62)], "iron", 12)
    m.tube([0, 1.6, -0.6], [0, 2.8, -0.6], 0.17, "steel", 8)
    for k, y in enumerate((2.05, 2.80)):
        with part(m, 8 + k):
            a.blades(m, [0, y, -0.6], UP, 4.3, 3, 0.58, "blade", "amber", 0.10, 0.34, f"rotor {k}", way=-1 if k else 1, start=k * 0.5, share=0.91, droop=0.03)
            a.hub(m, 0, y, -0.6, 0.42, 0.34, "iron", "polished", 3, 0.7, f"head {k}")
    star(m, 0, b.top(-1.05) + 0.02, -1.2, 0.34, 0.03, 1.3)
    a.tips(m, 3.80, -0.08, -0.2, 0.16, 0.42)
    return m


def underside(m, w):
    """What the Storm Glider shows to those below: ribs, plates, a glowing coil under each fan, and copper wire from there to the tips."""
    under = lambda u, s, out=0.0: w.at(u, s, -1, out)
    whole = (0.05, 0.22, 0.45, 0.70, 0.95)
    with m.only(0):
        for u, wide, chord in ((1.02, 0.045, (0.05, 0.18, 0.31)), (1.02, 0.045, (0.74, 0.84, 0.95)), (2.0, 0.05, whole), (3.0, 0.055, whole)):
            # Its walls and its back, from the front edge to the rear.
            m.sheet([[under(u + e * wide, s, o * (1 - abs(s - 0.5) * 0.9)) for s in chord] for e, o in ((-1.5, -0.02), (-1, 0.075), (1, 0.075), (1.5, -0.02))], "lowsteel", crease=30)
    for u in (0.55, 1.5, 2.5, 3.5):
        w.seam([(u, 0.06), (u, 0.97)], 0.05, (-1,))
    for u in (0.90, 1.14, 1.87, 2.13, 2.86, 3.14):
        w.rivets([(u, 0.10), (u, 0.92)], 0.17, 0.034, -1)
    w.seam([(0.3, 0.80), (4.2, 0.80)], 0.045, (-1,))
    # A lid with bolts, and slits for air.
    w.seam([(2.22, 0.30), (2.75, 0.30), (2.75, 0.66), (2.22, 0.66), (2.22, 0.30)], 0.045, (-1,))
    with m.baked():
        for k in range(5):
            m.hose([under(q, 0.86 + 0.02 * k, 0.012) for q in (1.25, 1.75)], 0.022, "black", 6)
    # The coil: a ring of copper around a dark mouth, light in it, and iron bars across.
    c, x, z = 0.72, 2.02, -0.6
    ring = lambda r, out: [below_(w, x + r * np.sin(t), z + r * np.cos(t), out) for t in np.arange(16) * TURN / 16]
    with m.only(0, 1):
        m.sheet([ring(c + 0.13, -0.01), ring(c + 0.09, 0.10), ring(c - 0.06, 0.10), ring(c - 0.10, 0.02)][::-1], "copper", True, 40)
        m.sheet([ring(c - 0.09, 0.025), ring(c - 0.24, 0.03)][::-1], "coilglow", True, 60)
        m.sheet([ring(c - 0.23, 0.032), ring(0.20, 0.036)][::-1], "black", True, 60)
    with m.only(0):
        m.sheet([ring(0.22, 0.02), ring(0.18, 0.11), ring(0.02, 0.13)][::-1], "polished", True, 40)
        for t in (0.5, 2.6, 4.7):
            p, q = (below_(w, x + r * np.sin(t), z + r * np.cos(t), 0.075) for r in (0.16, c - 0.04))
            m.tube(p, q, 0.040, "iron", 5, ends=False)
    with m.only(0, 1):
        # Two wires along the wing: copper, and the light in the other.
        m.hose([under(u, s, 0.03) for u, s in ((0.25, 0.16), (1.0, 0.13), (1.9, 0.12), (2.7, 0.15), (3.5, 0.22), (4.3, 0.36))], 0.042, "copper", 4)
        m.hose([under(u, s, 0.03) for u, s in ((2.18, 0.36), (2.7, 0.24), (3.5, 0.31), (4.4, 0.45))], 0.034, "coilglow", 4)


def below_(w, x, z, out):
    """The place on the lower side of a wing above this point of the ground."""
    u, s = 1.1, 0.5
    for _ in range(12):
        front, back, _thick = w.ends(u)
        s = float(np.clip((front[2] - z) / (front[2] - back[2]), 0, 1))
        here = w.at(u, s, -1)
        near = w.at(u + 0.02, s, -1)
        u += float(np.clip((x - here[0]) / max((near[0] - here[0]) / 0.02, 0.2), -0.5, 0.5))
        u = float(np.clip(u, 0, 4))
    return w.at(u, s, -1, out)


def storm_glider():
    """A manta of iron that carries a thunderstorm: a tower of copper coils with a glowing crown between two great fans, wings like a cape, and two horns between which the lightning waits."""
    m = craft(512, 441)
    b = Body(m, [(-3.5, 0.14, 0.12, 0.08, 0.08), (-2.5, 0.16, 0.62, 0.32, 0.30), (-0.8, 0.18, 1.00, 0.56, 0.46, 2.3), (1.0, 0.13, 0.98, 0.54, 0.46, 2.3), (2.3, 0.04, 0.72, 0.36, 0.36, 2.2), (3.2, -0.04, 0.34, 0.16, 0.20), (3.6, -0.07, 0.08, 0.04, 0.05)], 22)
    b.skin("forged", whole=True)
    b.hoops((-1.9, 0.75, 2.2), 0, 180, 0.04, 0.18, 0.035)
    b.plate(0.85, 1.55, 40, 140, 0.05, "bone", 0.10, bolts=0.18)
    a.bubble(m, [(1.25, 0.46, 0.20, 0.10, 0.1), (1.65, 0.42, 0.46, 0.34, 0.1), (2.25, 0.26, 0.44, 0.32, 0.1), (2.8, 0.10, 0.24, 0.16, 0.1), (3.0, 0.04, 0.08, 0.05, 0.05)], "amberglass", (1.7, 2.3), (58, 90, 122), 14, 0.045, "iron")
    with twins(m, {8: 9}):
        for _ in m.both("wing"):
            # A cape: broad at the body, drooping, its tip turned up.
            w = Wing(m, [([0.5, 0.16, 2.35], [0.5, 0.16, -2.85], 0.32), ([1.9, 0.12, 1.55], [1.9, 0.12, -2.55], 0.26), ([3.4, -0.10, 0.25], [3.4, -0.10, -2.35], 0.17), ([4.6, -0.12, -1.05], [4.6, -0.12, -2.55], 0.09), ([5.15, 0.32, -1.90], [5.15, 0.32, -2.85], 0.05), ([5.3, 0.85, -2.45], [5.3, 0.85, -2.95], 0.02)], curved=True)
            w.skin("forged", 0, 2, tip=False)
            w.skin("team", 2, 5)
            underside(m, w)
            w.slab(0.2, 3.6, 0.015, 0.07, 0.025, "polished")
            w.rivets([(2.05, 0.14), (3.8, 0.14)], 0.24, 0.04)
            w.rivets([(2.05, 0.84), (3.6, 0.84)], 0.24, 0.04)
            w.seam([(2, 0.03), (2, 0.98)], 0.06)
            w.seam([(3, 0.08), (3, 0.98)], 0.04)
            # Veins in which the current runs to the horns and the tips.
            with m.only(0, 2):
                m.hose([w.at(u, s, 1, 0.06) for u, s in ((0.35, 0.24), (0.8, 0.13), (1.3, 0.12), (1.8, 0.14), (2.3, 0.20), (2.8, 0.26), (3.3, 0.32), (4.0, 0.42))], 0.06, "coilglow", 4)
            a.duct(m, 2.02, 0.08, -0.6, 1.02, 0.42, 0.24, "team", "polished", "dark", 26, tail=0.9)
            a.bars(m, 2.02, 0.10, -0.6, 1.02, 4, 0.08, 0.10, "iron", 0.4)
            with m.only(0, 2):
                m.lathe([2.02, 0.02, -0.6], [(0.10, 0), (0.24, 0.10), (0.24, 0.26)], "iron", 10)
            with part(m, 8):
                a.blades(m, [2.02, 0.38, -0.6], UP, 0.98, 6, 0.36, "blade", "amber", 0.16, 0.8, "fan", share=0.86)
                a.hub(m, 2.02, 0.38, -0.6, 0.20, 0.20, "iron", "polished")
            # The horns: iron rods with rings of copper, and a ball where the spark jumps.
            with m.only(0, 2):
                m.hose([[0.62, 0.05, 2.3], [1.10, 0.06, 3.3], [1.05, 0.12, 4.1], [0.74, 0.18, 4.6]], 0.11, "iron", 7)
                for z, x in ((2.85, 0.92), (3.2, 1.08), (3.55, 1.11), (3.9, 1.09)):
                    with m.same("coil of a horn"):
                        m.tube([x, 0.08, z - 0.09], [x, 0.08, z + 0.09], 0.22, "copper", 10)
            with m.only(3):
                m.tube([0.7, 0.05, 2.4], [1.0, 0.15, 4.4], 0.20, "copper", 6)
            with m.only(0, 3):
                m.lathe([0.72, 0.02, 4.64], [(0.0, 0), (0.15, 0.06), (0.19, 0.18), (0.13, 0.31), (0.0, 0.36)], "coilglow", 10)
            f = Wing(m, [([0.62, 0.32, -1.9], [0.62, 0.32, -3.0], 0.07), ([1.05, 1.30, -2.85], [1.05, 1.30, -3.5], 0.03)])
            f.skin("signteam")    # the same paint, under a name that level 1 never leaves out
            c = a.nacelle(m, 1.0, -0.66, [(-2.0, 0.06), (-1.2, 0.26), (0.9, 0.30), (2.1, 0.05)], "iron", 12)
            c.band(0.3, 0.16, 0.03, "polished", last=1)
    # The belly: hoops, two lids with bolts, a lamp, and the skids it lands on, folded in.
    b.hoops((-1.9, -0.55, 0.75, 2.2), 190, 350, 0.055, 0.17, 0.034)
    b.lid(-0.40, 0.60, 236, 304, 0.05, 0.16)
    b.lid(-1.75, -0.70, 240, 300, 0.05, 0.16)
    b.seam([(0.75, 270), (3.1, 270)], 0.05)
    a.lamp(m, b.at(1.45, 270), b.normal(1.45, 270), 0.15, "warmlamp", "polished", 1, 9, 0.04)
    for _ in m.both("skid"):
        with m.only(0):
            m.hose([b.at(z, v, o) for z, v, o in ((2.75, 296, -0.02), (2.35, 298, 0.10), (0.9, 304, 0.11), (-1.6, 306, 0.11), (-2.0, 306, -0.02))], 0.060, "steel", 6)
            for z, v in ((1.75, 301), (-1.05, 305)):
                with m.same("clamp of a skid"):
                    m.box(b.at(z, v, 0.03), [0.26, 0.14, 0.20], "iron", bottom=True)
    # The tower: three coils, porcelain between them, and the crown.
    m.lathe([0, 0.60, -0.7], [(0.88, 0), (0.84, 0.16), (0.70, 0.20)], "polished", 18, cap="iron")
    for k, (y, r) in enumerate(((0.80, 0.74), (1.06, 0.61), (1.30, 0.49))):
        with m.only(0, 2):
            m.lathe([0, y, -0.7], [(r * 0.82, 0), (r, 0.05), (r, 0.14), (r * 0.82, 0.19)], "copper", 18)
            m.lathe([0, y - 0.07, -0.7], [(r * 0.70, 0), (r * 0.70, 0.10)], "iron", 12)
    with m.only(3):
        m.lathe([0, 0.8, -0.7], [(0.76, 0), (0.48, 0.70)], "copper", 14)
    m.lathe([0, 1.48, -0.7], [(0.30, 0), (0.24, 0.10)], "iron", 10)
    m.lathe([0, 1.58, -0.7], [(0.26, 0), (0.46, 0.06), (0.52, 0.16), (0.46, 0.27), (0.26, 0.33)], "coilglow", 16, cap="polished")
    with m.only(0, 2):
        m.lathe([0, 1.88, -0.7], [(0.10, 0), (0.03, 0.30), (0.0, 0.34)], "polished", 8)
        for t in (0.7, 2.44, 3.84, 5.58):    # struts that hold it
            m.tube([0.95 * np.sin(t), 0.45, -0.7 + 0.95 * np.cos(t)], [0.30 * np.sin(t), 1.52, -0.7 + 0.30 * np.cos(t)], 0.045, "iron", 5)
    with m.only(0, 2):
        a.nozzle(m, 0, 0.16, -3.75, 0.22, 0.5, 10, "iron", "blueglow")
    a.tips(m, 5.30, 0.84, -2.6, 0.12, 0.36)
    return m


def comet():
    """A barrel with a fire in it: a huge brass mouth with a cone, slits along its sides through which it glows, bands of iron that hold it together, stubby wings and four fat missiles."""
    m = craft(512, 311)
    y = 0.26
    b = Body(m, [(-4.95, y, 1.02, 1.00), (-4.0, y, 1.18, 1.14, 1.12), (-2.6, y, 1.32, 1.26, 1.22), (-0.6, y, 1.40, 1.32, 1.28), (1.6, y, 1.38, 1.30, 1.26), (3.4, y, 1.28, 1.22, 1.20), (4.6, y, 1.14, 1.10, 1.10), (5.25, y, 1.04, 1.02, 1.02)], 26)
    b.skin("forged", whole=True)
    for z in (4.75, 2.15, -1.05, -3.55):
        b.band(z, 0.26, 0.07, "polished" if z in (4.75, -3.55) else "iron")
        with m.baked():
            for v in np.arange(0, 360, 15):
                m.bolts([b.at(z, v, 0.075)], b.normal(z, v), 0.05)
    # Slits: the fire shows.
    for v in (14, 38, 142, 166):
        for z0, z1 in ((2.45, 3.25), (-2.35, -1.45)):
            b.skin("ember", z0, z1, v - 4.5, v + 4.5, 0.035)
            with m.baked():
                m.hose([b.at(q, u, 0.04) for q, u in ((z0, v - 5), (z1, v - 5), (z1, v + 5), (z0, v + 5), (z0, v - 5))], 0.05, "iron", 6)
    for v in ((22, 60), (120, 158)):
        b.plate(-0.80, 1.85, *v, 0.06, "bone", 0.12, bolts=0.24)
    b.hoops((3.65, 0.5, -2.9), -30, 210, 0.035, 0.20, 0.035)
    # The mouth with its cone.
    ring = lambda r, z, k: [[r * np.cos(t), y + r * np.sin(t), z] for t in np.arange(k) * TURN / k]
    for first, last, k in ((0, 1, 24), (2, 2, 12), (3, 3, 8)):
        with m.only(first, last):
            m.sheet([ring(1.07, 5.10, k), ring(1.12, 5.35, k), ring(1.04, 5.58, k), ring(0.92, 5.50, k)], "polished", True, 60, coarse=((0, 2, 3) if first < 3 else (0, 2), range(k + 1)))
            if first < 3:
                m.sheet([ring(0.92, 5.50, k), ring(0.84, 4.55, k)], "ember", True, 60, coarse=(range(2), range(k + 1)))
            m.face(ring(0.86 if first < 3 else 0.98, 4.60 if first < 3 else 5.50, k), "black", coarse=list(range(k)))
    a.lathe_z(m, 0, y, 4.6, [(0, 0.56), (0.55, 0.50), (1.05, 0.30), (1.72, 0.0)], "lowsteel", 14)
    with m.only(0, 2):
        a.lathe_z(m, 0, y, 4.6, [(0.52, 0.52), (0.52, 0.56), (0.70, 0.50), (0.70, 0.46)], "polished", 14)
        for t in np.arange(6) * TURN / 6 + 0.3:
            m.box([0.70 * np.cos(t), y + 0.70 * np.sin(t), 4.85], [0.07 + 0.34 * abs(np.cos(t)), 0.07 + 0.34 * abs(np.sin(t)), 0.5], "iron", bottom=True)
    # The pilot sits in a turret of glass on top, his spine runs back to the fin.
    c = a.bubble(m, [(1.75, 1.36, 0.50, 0.50, 0.2, 2.3), (2.35, 1.34, 0.60, 0.72, 0.2, 2.2), (3.05, 1.28, 0.54, 0.62, 0.2), (3.65, 1.20, 0.38, 0.34, 0.2), (4.05, 1.12, 0.10, 0.07, 0.1)], "amberglass", (1.80, 2.4, 3.1), (50, 90, 130), 16, 0.05, "iron")
    s = Body(m, [(-5.0, 1.10, 0.18, 0.14, 0.2), (-3.0, 1.26, 0.34, 0.36, 0.2, 2.4), (-0.8, 1.32, 0.46, 0.48, 0.2, 2.6), (0.9, 1.36, 0.52, 0.56, 0.2, 2.6), (1.85, 1.36, 0.54, 0.58, 0.2, 2.4)], 16)
    s.skin("team", a0=-10, a1=190, ends="iron")
    s.hoops((0.3, -1.6, -3.2), 0, 180, 0.04, 0.2, 0.035)
    # The furnace door at the back.
    a.nozzle(m, 0, y, -6.02, 0.92, 1.15, 16, "iron", "flameglow", deep=0.35)
    with m.only(0, 2):
        for t in np.arange(8) * TURN / 8 + 0.2:    # pipes of fuel
            m.hose([[1.10 * np.cos(t), y + 1.08 * np.sin(t), -4.3], [1.12 * np.cos(t), y + 1.10 * np.sin(t), -4.9], [0.98 * np.cos(t), y + 0.96 * np.sin(t), -5.3]], 0.055, "polished", 5)
    lead = lambda x: float(np.interp(x, [1.2, 1.72, 3.84], [3.35, 1.62, -0.75]))
    for _ in m.both("wing"):
        w = Wing(m, [([1.1, -0.28, 3.45], [1.1, -0.28, -3.05], 0.20), ([1.72, -0.29, 1.75], [1.72, -0.29, -2.95], 0.26), ([3.5, -0.34, -0.25], [3.5, -0.34, -2.65], 0.15), ([3.86, -0.35, -1.0], [3.86, -0.35, -2.55], 0.08)])
        w.skin("forged", 0, 1.0, low="lowsteel", tip=False)
        w.skin("team", 1.0, 3, low="lowsteel")
        w.slab(0.2, 1.95, 0.02, 0.08, 0.02, "polished")
        w.flap(1.1, 1.95, 0.72, 0.06)
        for q in (0.16, 0.66):
            w.rivets([(1.08, q), (1.95, q)], 0.24, 0.04)
        w.seam([(1.5, 0.08), (1.5, 0.70)], 0.045)
        with m.only(0, 2):
            m.box([2.62, 0.0, -0.4], [0.07, 0.34, 1.9], "iron", taper=(1, 0.8))
        t = Wing(m, [([0.90, 0.24, -3.55], [0.90, 0.24, -5.25], 0.15), ([2.72, 0.14, -4.85], [2.72, 0.14, -5.85], 0.07)])
        t.skin("team", low="lowsteel")
        t.rivets([(0.1, 0.18), (0.95, 0.18)], 0.22, 0.035)
        for x, tip in ((2.16, 2.05), (3.16, 1.0)):
            yy = -0.70 - 0.02 * x
            a.missile(m, x, yy, tip, 2.75, 0.235, "iron", "amber", "polished", fan=1.75, sides=12)
            a.pylon(m, [x, -0.38, tip - 1.6], [x, yy + 0.18, tip - 1.6], 1.2, 0.12, "iron")
    f = Wing(m, [([0, 1.1, -1.9], [0, 1.1, -5.35], 0.20), ([0, 2.6, -3.25], [0, 2.6, -5.60], 0.13), ([0, 3.55, -4.2], [0, 3.55, -5.80], 0.07)])
    f.skin("team")
    f.slab(0.35, 0.62, 0.04, 0.97, 0.025, "polished", (1, -1))
    f.seam([(0.15, 0.72), (1.95, 0.72)], 0.05, (1, -1))
    a.lathe_z(m, 0, 3.58, -6.05, [(0, 0.05), (0.10, 0.15), (1.2, 0.19), (2.1, 0.10), (2.45, 0.0)], "iron", 10)
    m.disc([0, 3.58, -6.06], [0, 0, -1], 0.09, "warmlamp", 6)
    a.tips(m, 3.92, -0.34, -1.7, 0.16, 0.44)
    star(m, 0, s.top(-0.45) + 0.01, -0.45, 0.36, 0.04, 0.6)
    return m


def hornets():
    """Four wasps with one sting each: a black and yellow body, a long steel sting in front, great eyes that glow, two pairs of wings in the colour of the side, and a propeller for a tail."""
    m = craft(512, 81)
    y = 0.24
    b = Body(m, [(-0.96, y, 0.07, 0.07, 0.07), (-0.78, y, 0.15, 0.15, 0.15), (-0.42, y, 0.21, 0.21, 0.20), (-0.02, y, 0.16, 0.15, 0.15), (0.10, y, 0.10, 0.10, 0.10), (0.24, y, 0.17, 0.17, 0.17), (0.50, y, 0.205, 0.21, 0.20), (0.76, y, 0.155, 0.15, 0.15), (0.84, y, 0.13, 0.12, 0.12)], 14)
    b.skin("wasp", z1=0.12, sub=0)
    b.skin("iron", 0.12, 0.62, sub=0)
    b.skin("wasp", 0.62, 0.84, sub=0)
    b.hoops((-0.62, -0.36, -0.12), 0, 180, 0.016)
    # The sting.
    a.lathe_z(m, 0, y, 0.82, [(0, 0.12), (0.10, 0.10), (0.16, 0.045), (0.54, 0.004)], "polished", 8)
    for _ in m.both("wing"):
        at, way = b.at(0.66, 30), b.normal(0.66, 30)
        with m.only(0, 3):
            m.lathe(at - UP * 0.075, [(0.0, 0), (0.075, 0.03), (0.09, 0.08), (0.06, 0.14), (0.0, 0.16)], "ember", 8)
        with m.only(0, 1):
            m.hose([b.at(0.76, 65), b.at(0.76, 65) + [0.06, 0.16, 0.10], b.at(0.76, 65) + [0.10, 0.18, 0.28]], 0.014, "iron", 4)
        front = [([0.10, 0.34, 0.42], [0.10, 0.34, 0.10], 0.022), ([0.62, 0.42, 0.34], [0.62, 0.42, -0.14], 0.020), ([1.02, 0.46, -0.02], [1.02, 0.46, -0.34], 0.010), ([1.10, 0.47, -0.22], [1.10, 0.47, -0.36], 0.004)]
        behind = [([0.08, 0.32, 0.10], [0.08, 0.32, -0.16], 0.020), ([0.46, 0.38, -0.20], [0.46, 0.38, -0.56], 0.016), ([0.80, 0.40, -0.62], [0.80, 0.40, -0.84], 0.006)]
        for stations in (front, behind):
            w = Wing(m, stations)
            w.skin("team", few=True, low="shadow", tip=False)
            with m.baked():
                for s in (0.25, 0.55):
                    m.hose(w.path([(0.1, s), (len(stations) - 1.2, s)], 1, 0.15, 0.004), 0.010, "iron", 5)
        with m.only(0, 1):
            m.hose([[0.10, 0.10, 0.36], [0.24, -0.06, 0.30], [0.22, -0.16, 0.10]], 0.018, "iron", 4)
            m.hose([[0.10, 0.10, -0.10], [0.24, -0.04, -0.20], [0.20, -0.14, -0.42]], 0.018, "iron", 4)
    # The little engine.
    with m.only(0, 2):
        m.box([0, 0.42, -0.62], [0.14, 0.10, 0.24], "iron", bevel=0.02)
    with part(m, 3):
        m.tube([0, y, -0.94], [0, y, -1.14], 0.07, "iron", 7, thin=0.02)
        a.blades(m, [0, y, -1.05], [0, 0, 1], 0.50, 3, 0.15, "blade", "amber", 0.10, 0.9, "propeller", way=-1, share=0.82)
    a.tips(m, 1.10, 0.47, -0.28, 0.05, 0.12)
    return m


FLYING = {"cloudbreaker": cloudbreaker, "hammerhead": hammerhead, "haversack": haversack, "shrike": (shrike, 6), "hush": (hush, 3), "humpback": humpback, "boar": boar, "storm-glider": storm_glider, "comet": comet, "hornets": (hornets, 5)}
MODELS = {}
for _name, _make in FLYING.items():
    _make = _make if isinstance(_make, tuple) else (_make,)
    _make[0].ground = False
    MODELS[_name] = (_make[0], "units", *_make[1:])
