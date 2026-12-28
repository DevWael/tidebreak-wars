"""The aircraft that one country alone has. Each has one idea that is seen from far above: a runway on six fans, a bird of gold, wings of glass for the sun, a tank of cold under a bomber."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import aero as a  # noqa: E402
import details as d  # noqa: E402
import naval as n  # noqa: E402
from wings import Smooth, doors, seams  # noqa: E402
from aero import TURN, Body, Wing, craft, part, twins  # noqa: E402
from make_models import UP, unit  # noqa: E402
import soviet_units  # noqa: E402, F401  its paints: iron, lowsteel, forged


def sky_carrier():
    """A runway that flies: a long dark deck with lit edges and a ramp, six great fans in white rings on short wings, a tower of glass, and the colour of the side along both edges."""
    m = craft(1024, 451)
    half = [(3.5, -9.6), (4.2, -8.5), (4.2, 5.4), (3.15, 9.3), (2.0, 10.6)]
    deck = (half + [(-x, z) for x, z in half[::-1]])[::-1]
    out = lambda k: [(x * (1 + k / 4.4), z * (1 + k / 10)) for x, z in deck]
    # The deck: a thick plate with a gallery of windows under its edge.
    m.slab(out(0.0), 0.62, 1.0, "enamel", "flightdeck", bevel=0.05)
    m.slab(out(-0.9), -0.10, 0.62, "enamel", "shadow", high=out(-0.12), bottom=True, bevel=0.04)
    walls = [n.quad(out(-0.9), out(-0.12), k, -0.10, 0.62) for k in range(len(deck))]
    for k in (1, 7):
        n.glazing(m, walls, (k,), (0.03, 0.97), (0.34, 0.84), 0.9)
    # The hull below: a white whale back to front.
    hull = Body(m, [(-9.0, 0.0, 1.3, 0.3, 0.45, 3.4), (-7.0, 0.0, 2.7, 0.3, 1.15, 3.4), (-2.0, 0.0, 3.0, 0.3, 1.6, 3.4), (4.0, 0.0, 2.7, 0.3, 1.45, 3.2), (7.6, 0.1, 1.6, 0.3, 0.85, 2.8), (9.6, 0.3, 0.5, 0.2, 0.3, 2.4)], 24)
    hull.skin("enamel", a0=180, a1=360)
    hull.skin("team", z0=2.0, z1=6.0, a0=180, a1=360, out=0.03, last=2)
    hull.hoops((-6, -3, 0, 7.4), 185, 355, 0.05, 0.4, 0.04)
    for _ in m.both("belly"):
        for z in (-5.0, -1.6):
            a.lamp(m, hull.at(z, 250, 0.02), hull.normal(z, 250), 0.26, "coollamp")

    # The deck from above: the colour of the side along both edges, lit rims, a runway, two lifts.
    up = 1.012
    for _ in m.both("edges"):
        with m.only(0, 3):
            m.slab([(4.13, -8.3), (4.13, 5.3), (3.42, 5.3), (3.42, -8.3)][::-1], 1.0, 1.045, "team", bevel=0.015)
            m.slab([(3.42, 5.42), (4.10, 5.42), (3.02, 9.20), (2.40, 9.20)][::-1], 1.0, 1.045, "team", bevel=0.015)
        a.quadline(m, [(3.26, -8.7), (3.26, 5.3)], 0.13, up, "lineyellow")
        with m.only(0, 2):
            for z in np.arange(-8.0, 5.4, 1.65):
                m.box([4.18, 1.06, z], [0.15, 0.13, 0.30], "greenlamp", bottom=True)
        with m.only(0, 1), m.thin():
            for z in np.arange(-5.0, 6.0, 5.0):
                m.box([4.42, 0.72, z], [0.55, 0.05, 1.6], "gun", bottom=True)
        for z in np.arange(-7.9, 5.0, 1.6):
            m.gap([[3.44, 1.05, z], [4.11, 1.05, z]], UP, 0.04)
    # A round field in the colour of the side in a white ring, where they come down.
    with m.only(0, 3):
        m.lathe([0, 1.0, -5.35], [(1.42, 0.0), (1.42, 0.03), (1.20, 0.034)], "chalk", 24, cap="team")
        m.face([(-2.9, 1.02, -9.42), (-2.9, 1.02, -8.72), (-1.95, 1.02, -8.72), (-1.95, 1.02, -9.42)], "team")
        m.face([(1.95, 1.02, -9.42), (1.95, 1.02, -8.72), (2.9, 1.02, -8.72), (2.9, 1.02, -9.42)], "team")
    for z in (-3.55, -1.8, -0.05, 1.7, 3.45, 5.2):
        a.quadline(m, [(0, z), (0, z + 1.05)], 0.24, up, "chalk")
    for x in (-1.75, 1.75):
        a.quadline(m, [(x, -8.9), (x, 7.0)], 0.13, up, "chalk")
    with m.only(0, 2):    # the threshold: bars like those of an airfield
        for x in np.arange(-1.45, 1.5, 0.41):
            m.face([(x - 0.12, up, -9.35), (x - 0.12, up, -8.65), (x + 0.12, up, -8.65), (x + 0.12, up, -9.35)], "chalk")
    # Two lifts with striped rims.
    for x, z in ((2.52, 2.9), (2.52, -4.6)):
        with m.only(0, 2), m.same("lift"):
            m.box([x, 1.005, z], [1.36, 0.03, 2.3], "warnline")
            m.box([x, 1.012, z], [1.12, 0.03, 2.06], "gun")
        m.gap([[x - 0.5, 1.03, z], [x + 0.5, 1.03, z]], UP, 0.05)
    # The ramp that throws them into the air, with arrows on it.
    ramp = [(z, 1.0 + 0.80 * ((z - 7.4) / 3.2) ** 2) for z in (7.4, 8.2, 9.0, 9.8, 10.6)]
    wide = lambda z: 1.95 - 0.03 * (z - 7.4)
    m.sheet([[(-wide(z), y + 0.015, z), (0, y + 0.015, z), (wide(z), y + 0.015, z)] for z, y in ramp][::-1], "flightdeck", crease=60, coarse=(range(5), (0, 2)))
    for s in (1, -1):
        m.face([(s * wide(z), y + 0.015, z) for z, y in ramp][::s] + [(s * wide(10.6), 0.9, 10.6)] if s > 0 else [(s * wide(10.6), 0.9, 10.6)] + [(s * wide(z), y + 0.015, z) for z, y in ramp][::-1], "enamel")
    m.face([(-1.85, 0.7, 10.61), (1.85, 0.7, 10.61), (1.85, 1.815, 10.61), (-1.85, 1.815, 10.61)], "warnline")
    high = lambda z: 1.0 + 0.80 * (max(0, z - 7.4) / 3.2) ** 2 + 0.05
    for z in (7.7, 8.7, 9.7):
        with m.only(0, 3):
            for s in (1, -1):
                q = [(0, high(z + 0.75), z + 0.75), (0, high(z + 0.3), z + 0.3), (s * 1.35, high(z - 0.35), z - 0.35), (s * 1.35, high(z + 0.1), z + 0.1)]
                m.face(q[::-s], "lineyellow")
    for _ in m.both("ramp lamps"):
        with m.only(0, 2):
            m.box([1.98, 1.55, 10.2], [0.16, 0.2, 0.5], "amberlamp", bottom=True)

    # The tower leans out over the starboard edge.
    m.place(-4.42, 0, -1.3)
    base = [(0.62, 1.5), (0.62, -1.6), (-0.62, -1.6), (-0.62, 1.5)]
    m.slab([(0.75, 2.0), (0.75, -2.1), (-0.95, -2.1), (-0.95, 2.0)], 0.75, 1.30, "enamel", bevel=0.05, bottom=True)
    walls = n.house(m, base, 1.30, 2.45, [(x * 0.94, z * 0.94) for x, z in base], "enamel", "slate", lip="pale", over=0.06, thick=0.08)
    n.lights(m, walls, (0, 2), 4, 0.55, 0.11, "warmlamp", (0.14, 0.86))
    low, top = [(0.60, 1.15), (0.60, -1.15), (-0.66, -1.15), (-0.66, 1.15)], [(0.82, 1.52), (0.82, -1.25), (-0.86, -1.25), (-0.86, 1.52)]
    m.slab(low, 2.52, 3.12, "enamel", high=top, bottom=True, bevel=0.03)
    walls = [n.quad(low, top, k, 2.52, 3.12) for k in range(4)]
    n.glazing(m, walls, (3, 0, 2), (0.03, 0.97), (0.18, 0.90), 0.55)
    m.slab([(x * 1.08, z * 1.06) for x, z in top], 3.12, 3.30, "team", bottom=True, bevel=0.04, inset=0.05)
    m.place()
    with m.only(0, 2):
        m.lathe([-4.40, 2.5, -2.95], [(0.20, 0), (0.20, 0.10), (0.36, 0.30), (0.34, 0.52), (0.18, 0.70), (0.0, 0.75)], "plain", 12)
    n.mast(m, -4.42, 3.3, -2.15, 1.55, 0.44, 0.0, (0.5, 0.85), 0.85, bays=3)
    with m.only(0, 2):
        m.tube([-4.3, 3.28, -0.8], [-4.3, 3.55, -0.8], 0.10, "gun", 8)
        m.box([-4.3, 3.72, -0.74], [1.7, 0.46, 0.12], "gun", bottom=True, bevel=0.03)
        m.box([-4.3, 3.72, -0.66], [1.5, 0.30, 0.06], "polished", bottom=True)
    # What stands about: a tug with a cart of missiles, drums, a fire engine.
    with m.only(0, 2):
        m.box([-2.75, 1.22, -4.3], [0.55, 0.30, 0.85], "amber", bevel=0.05)
        m.box([-2.75, 1.44, -4.5], [0.44, 0.24, 0.32], "gun", bevel=0.03)
        m.box([-2.75, 1.14, -5.4], [0.50, 0.12, 1.0], "gun")
        for x in (-2.88, -2.62):
            a.missile(m, x, 1.28, -4.85, 1.1, 0.085, "gun", "amber", last=2)
        for k, z in enumerate((-6.6, -7.1, -7.6)):
            m.lathe([-2.95, 1.0, z], [(0.19, 0), (0.19, 0.46)], "orange" if k != 1 else "amber", 9, cap="gun")

    # Six fans in rings, on short wings. They hold it all up.
    with twins(m, {8: 9, 10: 11, 12: 13}):
        for _ in m.both("fans"):
            for k, z in enumerate((-6.6, 0.0, 6.4)):
                x = 6.35 if k == 1 else 6.0
                root = 3.3 if k < 2 else 2.5
                w = Wing(m, [([root, 0.36, z + 1.35], [root, 0.36, z - 1.45], 0.30), ([x - 1.75, 0.38, z + 0.80], [x - 1.75, 0.38, z - 0.95], 0.17)])
                w.skin("team" if k == 1 else "enamel", low="shadow", tip=False)
                w.panels(2)
                a.duct(m, x, -0.12, z, 1.60, 0.98, 0.34, "team" if k == 1 else "enamel", "pale", "dark", 26)
                with m.only(0, 2), m.same("glow ring"):
                    m.lathe([x, -0.12, z], [(1.575, 0.10), (1.575, 0.20)][::-1], "coilglow", 22)
                a.bars(m, x, 0.02, z, 1.60, 3, 0.13, 0.16, "gun", 0.5)
                with m.only(0, 2), m.same("motor"):
                    m.lathe([x, -0.16, z], [(0.12, 0), (0.40, 0.14), (0.40, 0.46)], "gun", 12)
                with part(m, 8 + 2 * k):
                    a.blades(m, [x, 0.50, z], UP, 1.54, 7, 0.62, "blade", "chalk", 0.16, 0.85, "fan", share=0.88)
                    a.hub(m, x, 0.50, z, 0.36, 0.34, "gun", "polished")
                with m.baked():
                    for t in np.arange(12) * TURN / 12:
                        m.bolts([[x + 1.93 * np.cos(t), 0.78, z + 1.93 * np.sin(t)]], [np.cos(t) * 0.4, 1, np.sin(t) * 0.4], 0.035)
                with m.only(0, 2):
                    m.box([x + 2.0, 0.42, z], [0.18, 0.20, 0.46], "amberlamp", bottom=True)
            # Guns on shelves between the fans: one for each shot.
            for z in (3.3, -3.4):
                with m.same("flak"):
                    with m.only(0, 2):
                        m.lathe([4.75, 0.30, z], [(0.52, 0), (0.50, 0.14), (0.22, 0.46)], "shadow", 12, cap="gun")
                    a.cannon(m, [4.80, 0.66, z + 0.15], [0.35, 0.30, 1.0], 1.45, 0.10)
                with m.only(0, 2):
                    m.box([4.55, 0.18, z], [1.0, 0.18, 1.2], "enamel", bottom=True, bevel=0.03)
            # The engines at the stern.
            a.nacelle(m, 1.75, -0.25, [(-9.4, 0.62), (-8.6, 0.70), (-6.8, 0.62), (-5.2, 0.12)], "shadow", 14)
            a.nozzle(m, 1.75, -0.25, -10.0, 0.64, 0.9, 14, "gun", "flameglow")
            with m.only(0, 3):
                m.box([4.40, 0.95, -8.7], [0.18, 0.18, 0.3], "white_lamp", bottom=True)
    for s, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, 3):
            m.box([s * 8.38, 0.46, 0.0], [0.16, 0.26, 0.62], paint, bottom=True)
            m.box([s * 3.1, 0.80, 9.35], [0.2, 0.2, 0.4], paint, bottom=True)
    return m


def simurgh():
    """The great bird of the old tales, made by a goldsmith: a golden body with a breast of turquoise scales, a crown of jewels, wings of long blades that beat, and a tail that opens like a fan with a light in each feather."""
    m = craft(1024, 611, False)
    b = Body(m, [(-3.9, 0.12, 0.34, 0.14, 0.18), (-2.6, 0.08, 0.92, 0.62, 0.66), (-0.8, 0.02, 1.30, 0.90, 0.98, 2.3), (0.9, 0.0, 1.32, 0.94, 1.02, 2.3), (2.3, 0.10, 1.02, 0.86, 0.88, 2.1), (3.3, 0.40, 0.66, 0.62, 0.60)], 24)
    b.skin("polished", whole=True)
    b.skin("turquoise", 0.6, 3.3, 190, 350, 0.02)
    b.skin("turquoise", -3.2, 0.4, 200, 340, 0.02)
    # Scales on the breast: rows of small golden arcs.
    with m.baked():
        for k, z in enumerate(np.arange(-2.6, 3.1, 0.36)):
            for v in np.arange(196 + 6 * (k % 2), 344, 12):
                m.hose([b.at(z + 0.17 - 0.17 * t * t, v + 6 * t, 0.03) for t in (-1, -0.5, 0, 0.5, 1)], 0.022, "gilt", 5)
    # The neck rises in a curve, with a collar and a head like a jewel.
    neck = [(3.1, 0.42, 0.66), (3.9, 0.82, 0.50), (4.7, 1.22, 0.40), (5.3, 1.40, 0.42)]
    c = Body(m, [(z, y, r, r, r) for z, y, r in neck], 18)
    c.skin("turquoise")
    for z, w in ((3.35, 0.26), (3.75, 0.12), (4.95, 0.12)):
        c.band(z, w, 0.06, "gilt", last=3)
    with m.only(0, 2):
        for v in (30, 60, 90, 120, 150):
            at, way = c.at(3.35, v, 0.07), c.normal(3.35, v)
            m.disc(at + way * 0.01, way, 0.09, "jewelglow", 8)
    h = Body(m, [(4.9, 1.38, 0.34, 0.36, 0.34), (5.4, 1.46, 0.44, 0.42, 0.40), (5.9, 1.38, 0.38, 0.34, 0.36), (6.25, 1.24, 0.24, 0.22, 0.24)], 18)
    h.skin("polished")
    h.skin("turquoise", 5.0, 6.05, 45, 135, 0.02)
    k = Body(m, [(6.1, 1.22, 0.25, 0.23, 0.24), (6.7, 1.10, 0.17, 0.18, 0.16), (7.05, 0.86, 0.09, 0.14, 0.10), (7.22, 0.60, 0.02, 0.06, 0.04)], 10)
    k.skin("ivory")
    for s, w in enumerate((-0.62, -0.31, 0.0, 0.31, 0.62)):    # the crown
        tip = np.array([w * 1.35, 3.0 - 0.55 * abs(w) / 0.62, 3.9 - 0.2 * abs(w)])
        with m.only(0, 2):
            m.hose([[w * 0.3, 1.80, 5.35], [w * 0.8, 2.35 - 0.1 * abs(w), 5.0], tip], 0.045, "gilt", 5)
        with m.only(0, 3), m.same("jewel of the crown"):
            m.lathe(tip - UP * 0.12, [(0.0, 0), (0.15, 0.12), (0.10, 0.26), (0.0, 0.40)], "jewelglow", 7)
    # The saddle: a flat place for its five young, with a golden rim and lit nests.
    with m.only(0, 3):
        m.slab([(1.30, 1.25), (1.42, -0.4), (1.15, -2.05), (-1.15, -2.05), (-1.42, -0.4), (-1.30, 1.25)][::1], 0.60, 1.04, "polished", "gun", bevel=0.05)
    with m.only(0, 2):
        for x, z in ((0, 0.75), (0.68, -0.05), (-0.68, -0.05), (0.50, -1.30), (-0.50, -1.30)):
            with m.same("nest"):
                m.lathe([x, 1.03, z], [(0.40, 0), (0.40, 0.05), (0.32, 0.05), (0.32, 0.01)], "gilt", 12)
                m.lathe([x, 1.045, z], [(0.13, 0), (0.0, 0.012)], "jewelglow", 8)
    # Wings. Parts 4 and 5 are the one at port, 6 and 7 the other; they bend at the hinge and at the wrist.
    with twins(m, {4: 6, 5: 7}):
        for _ in m.both("wing"):
            with part(m, 4):
                w = Wing(m, [([0.7, 0.45, 2.15], [0.7, 0.45, 0.05], 0.30), ([1.9, 0.62, 2.45], [1.9, 0.62, 0.45], 0.26), ([3.3, 0.76, 2.65], [3.3, 0.76, 1.05], 0.21), ([4.62, 0.80, 2.35], [4.62, 0.80, 0.95], 0.17)], curved=True)
                w.skin("polished", tip=False)
                w.slab(0.1, 2.95, 0.02, 0.09, 0.03, "gilt")
                with m.only(0, 2):
                    for u in (0.55, 1.15, 1.75, 2.35):
                        at = w.at(u, 0.34, 1)
                        m.lathe(at - UP * 0.03, [(0.19, 0), (0.17, 0.06)], "gilt", 9)
                        m.lathe(at, [(0.12, 0.03), (0.0, 0.10)], "jewelglow", 8)
                for i in range(7):    # long blades
                    t = (i + 0.5) / 7
                    x = 0.95 + 3.65 * t
                    z = 0.35 + 0.65 * t
                    a.feather(m, [x, 0.42 + 0.34 * t - 0.012 * (i % 2), z], [x + 0.10 + 0.55 * t, 0.36 + 0.30 * t, z - 2.75 - 0.85 * t], 0.66, paint="team", thick=0.05, edge="gilt")
                for i in range(6):    # short ones over them
                    t = (i + 0.5) / 6
                    x = 0.95 + 3.65 * t
                    z = 0.75 + 0.62 * t
                    a.feather(m, [x, 0.60 + 0.26 * t, z], [x + 0.06 + 0.3 * t, 0.52 + 0.28 * t, z - 1.35 - 0.25 * t], 0.70, paint="turquoise", thick=0.05, last=2, edge="gilt")
            with part(m, 5):
                w = Wing(m, [([4.5, 0.80, 2.38], [4.5, 0.80, 0.95], 0.17), ([5.6, 0.80, 1.95], [5.6, 0.80, 0.80], 0.14), ([6.8, 0.74, 1.05], [6.8, 0.74, 0.25], 0.10), ([7.6, 0.68, 0.15], [7.6, 0.68, -0.30], 0.05)], curved=True)
                w.skin("polished")
                w.slab(0.1, 2.8, 0.03, 0.14, 0.025, "gilt")
                with m.only(0, 2):
                    m.lathe([4.62, 0.90, 1.75], [(0.30, 0), (0.26, 0.10)], "gilt", 10)
                    m.lathe([4.62, 0.98, 1.75], [(0.20, 0), (0.0, 0.12)], "jewelglow", 8)
                for i in range(8):    # the hand: blades that spread like fingers
                    t = i / 7
                    root = np.array([4.75 + 2.75 * t, 0.74 - 0.05 * t - 0.012 * (i % 2), 1.05 - 0.95 * t])
                    way = np.array([np.sin(0.10 + 1.02 * t), 0.0, -np.cos(0.10 + 1.02 * t)])
                    a.feather(m, root, root + way * (3.55 - 2.35 * t ** 1.6) - UP * 0.05, 0.60 - 0.12 * t, paint="team", thick=0.05, edge="gilt")
                for i in range(5):
                    t = (i + 0.5) / 5
                    root = np.array([4.75 + 2.1 * t, 0.86 - 0.06 * t, 1.35 - 0.75 * t])
                    way = np.array([np.sin(0.1 + 0.6 * t), 0, -np.cos(0.1 + 0.6 * t)])
                    a.feather(m, root, root + way * 1.25, 0.58, paint="turquoise", thick=0.05, last=2, edge="gilt")
            # Its feet are drawn up.
            with m.only(0, 1):
                m.hose([[0.45, -0.75, 0.3], [0.62, -1.20, -0.3], [0.60, -1.28, -1.3]], 0.12, "gilt", 6)
                for x in (-0.14, 0, 0.14):
                    m.tube([0.60 + x * 0.5, -1.28, -1.2], [0.60 + x * 1.6, -1.34, -1.8], 0.055, "ivory", 5, thin=0.01)
            # Eyes.
            m.disc(h.at(5.62, 12, 0.02), h.normal(5.62, 12), 0.13, "jewelglow", 9)
    # The tail: a fan of nine blades, each with an eye of light, and golden ones between.
    for i in range(9):
        v = (i - 4) / 4 * 0.86
        root = np.array([np.sin(v) * 0.45, 0.16 + 0.02 * (i % 2), -3.3 - np.cos(v) * 0.2])
        long = 4.75 - 0.55 * abs(i - 4) / 4 * 2
        way = np.array([np.sin(v), 0.05, -np.cos(v)])
        a.feather(m, root, root + way * long, 0.92, paint="team", thick=0.06, edge="gilt")
        eye = root + way * long * 0.80 + UP * 0.05
        with m.only(0, 3), m.same("eye of the tail"):
            m.place(*eye, v)
            m.lathe([0, 0, 0], [(0.31, 0), (0.29, 0.05)], "gilt", 9, cap="gilt")
            m.place()
        with m.only(0, 3), m.same("light of the tail"):
            m.lathe(eye + UP * 0.05, [(0.20, 0.0), (0.17, 0.04)], "turquoise", 8, cap="jewelglow")
    for i in range(8):
        v = (i - 3.5) / 4 * 0.86
        way = np.array([np.sin(v), 0.05, -np.cos(v)])
        root = np.array([np.sin(v) * 0.4, 0.24, -3.2])
        a.feather(m, root, root + way * 2.3, 0.52, paint="polished", thick=0.05, last=2)
    b.band(-3.35, 0.4, 0.05, "gilt", 0, 180, last=2)
    # Lamps on the shoulders: the wings move, these do not.
    a.tips(m, 1.30, 0.92, 1.55, 0.14, 0.3)
    return m


def solar_ibis():
    """An ibis that lives on light: very long wings of dark glass in golden frames, cut like feathers at the back, a black head with a bent beak, legs that trail behind, and below it the round mirror that lights the ground."""
    m = craft(1024, 591, False)
    b = Body(m, [(-5.7, 0.34, 0.05, 0.05, 0.05), (-4.2, 0.28, 0.14, 0.14, 0.14), (-2.2, 0.18, 0.34, 0.32, 0.32), (-0.2, 0.10, 0.54, 0.50, 0.46), (1.3, 0.12, 0.50, 0.46, 0.42), (2.3, 0.26, 0.28, 0.28, 0.27)], 18)
    b.skin("enamel", whole=True)
    b.skin("team", -4.0, -1.25, 20, 160, 0.015)
    b.hoops((-1.2, 1.15), -30, 210, 0.026, 0.16, 0.02)
    with m.only(0, 3):    # what the sun has filled: cells that glow on its back
        for z in (0.75, 0.30, -0.15, -0.60):
            m.box([0, b.top(z) + 0.01, z], [0.36, 0.10, 0.28], "amberlamp", taper=(0.8, 0.8))
    b.band(1.75, 0.22, 0.04, "gilt")
    neck = Body(m, [(2.1, 0.22, 0.29, 0.29, 0.28), (2.9, 0.42, 0.18, 0.18, 0.18), (3.6, 0.50, 0.17, 0.17, 0.17), (4.1, 0.50, 0.24, 0.22, 0.22), (4.5, 0.44, 0.17, 0.15, 0.16)], 12)
    neck.skin("enamel", z1=2.9)
    neck.skin("gun", 2.9, 4.5)
    neck.band(2.9, 0.10, 0.03, "gilt")
    with m.only(0, 3):
        m.hose([[0, 0.44, 4.42], [0, 0.42, 5.0], [0, 0.22, 5.65], [0, -0.16, 6.12]], 0.075, "gun", 6)
    for s in (1, -1):
        m.disc(neck.at(4.12, 90 - s * 62, 0.02), neck.normal(4.12, 90 - s * 62), 0.075, "coilglow", 7)
    with twins(m, {8: 9, 10: 11}):
        for _ in m.both("wing"):
            # The arm in front carries everything.
            w = Wing(m, [([0.35, 0.44, 1.45], [0.35, 0.44, 0.55], 0.15), ([4.5, 0.60, 1.30], [4.5, 0.60, 0.50], 0.12), ([8.6, 0.92, 0.85], [8.6, 0.92, 0.25], 0.08), ([10.9, 1.24, 0.10], [10.9, 1.24, -0.22], 0.04)])
            w.skin("enamel", 0, 2, low="shadow", tip=False, few=True)
            w.skin("team", 2, 3, low="team", few=True)
            w.slab(0.02, 2.0, 0.0, 0.12, 0.015, "gilt")
            # Sheets of glass behind it, each in its frame, each a little longer than the last until the wing grows thin.
            edges = [0.45, 1.75, 3.05, 4.35, 5.65, 6.95, 8.25, 9.45]
            deep = [2.45, 2.95, 3.15, 3.05, 2.75, 2.30, 1.75]
            for i, (x0, x1, long) in enumerate(zip(edges[:-1], edges[1:], deep)):
                y = lambda x: float(np.interp(x, [0.35, 4.5, 8.6, 10.9], [0.47, 0.63, 0.95, 1.26]))
                z = lambda x: float(np.interp(x, [0.35, 4.5, 8.6, 10.9], [0.62, 0.58, 0.32, -0.15]))
                x0, x1 = x0 + 0.03, x1 - 0.03
                push = lambda x: 0.085 * x
                out = [(x0, z(x0)), (x1, z(x1)), (x1 + push(x1), z(x1) - long * 0.84), ((x0 + x1) / 2 + push(x1), z(x0) - long), (x0 + push(x0), z(x0) - long * 0.86)]
                at = lambda x, zz, h=0.0: (x, y(min(x, 10.9)) + h, zz)
                middle = np.mean(out, 0)
                inner = [tuple(middle + (np.array(p) - middle) * [0.90, 0.92]) for p in out]
                with m.only(0, 3):
                    m.solid([[at(*p, 0.02) for p in out], [at(*p, -0.04) for p in out][::-1], *[[at(*out[(k + 1) % 5], 0.02), at(*out[k], 0.02), at(*out[k], -0.04), at(*out[(k + 1) % 5], -0.04)] for k in range(5)]], ["team" if i > 5 else "gilt"] * 7)
                    m.face([at(*p, 0.032) for p in inner], "solar")
                with m.only(0, 2):
                    m.face([at(*p, -0.052) for p in inner][::-1], "solar")
            # The last feathers at the tip.
            for i, (x, long, v) in enumerate(((9.55, 1.7, 0.42), (10.0, 1.65, 0.72), (10.45, 1.35, 1.0))):
                root = np.array([x, 1.08 + 0.12 * i, 0.05 - 0.12 * i])
                a.feather(m, root, root + np.array([np.sin(v), 0.10, -np.cos(v)]) * long, 0.42, paint="team", thick=0.04)
            # Four quiet motors.
            for k, x in enumerate((3.0, 6.6)):
                y = 0.50 + 0.04 * x
                a.nacelle(m, x, y, [(0.2, 0.06), (0.9, 0.17), (1.6, 0.18), (1.95, 0.12)], "gilt", 10)
                with part(m, 8 + 2 * k):
                    a.blades(m, [x, y, 1.98], [0, 0, 1], 0.95, 2, 0.20, "blade", "chalk", 0.08, 0.7, "propeller", way=-1, share=0.86, start=0.6)
                    a.lathe_z(m, x, y, 1.90, [(0, 0.12), (0.26, 0.0)], "gun", 8)
            # Legs and the fan of the tail.
            with m.only(0, 2):
                m.hose([[0.16, -0.18, -0.9], [0.26, -0.30, -2.6], [0.24, -0.16, -4.8]], 0.05, "gun", 5)
                m.tube([0.24, -0.16, -4.8], [0.30, -0.14, -5.35], 0.035, "gun", 4)
            for v, long in ((0.16, 1.55), (0.50, 1.75), (0.85, 1.55)):
                root = np.array([0.06, 0.34, -4.35])
                a.feather(m, root, root + np.array([np.sin(v), 0.06, -np.cos(v)]) * long, 0.50, paint="team", thick=0.03)
    # The mirror looks down; its rim of gold is seen from above between the wings.
    m.tube([0, -0.25, 0.2], [0, -0.80, 0.2], 0.12, "gun", 8)
    m.lathe([0, -1.05, 0.2], [(1.42, 0.0), (1.52, 0.05), (1.52, 0.13), (1.40, 0.17), (0.3, 0.34)], ["gilt", "gilt", "gilt", "polished"], 24)
    m.disc([0, -1.04, 0.2], [0, -1, 0], 1.42, "coollamp", 20)
    with m.only(0, 2):
        for t in np.arange(4) * TURN / 4 + 0.785:
            m.tube([1.1 * np.sin(t), -0.88, 0.2 + 1.1 * np.cos(t)], [0.32 * np.sin(t), -0.2, 0.2 + 0.32 * np.cos(t)], 0.045, "gilt", 5)
    a.tips(m, 11.05, 1.30, -0.35, 0.16, 0.4)
    return m


def ghost():
    """A black blade of a wing whose back edge is a saw. Nothing on it is round, a thin light runs behind its cockpit, and two small ones of its kind fly beside it."""
    m = craft(512, 331)
    tip = 8.6
    front = lambda x: float(np.interp(x, [0, tip], [4.95, -1.35]))
    back = lambda x: float(np.interp(x, [0, 1.75, 3.7, 5.5, tip], [-5.0, -2.35, -4.7, -2.15, -2.95]))

    def ridge(x, z, middle, wide, z0, z1, high):
        across = np.clip(1.5 * (1 - abs(x - middle) / wide), 0, 1)
        return high * across * np.clip(min((z0 - z) / 1.5, (z - z1) / 2.4), 0, 1)

    def thick(x, z, most):
        f, b = front(x), back(x)
        s = np.clip((f - z) / (f - b), 0, 1)
        return most * float(np.interp(x, [0, 3.7, tip], [1, 0.60, 0.14])) * min(1, s / 0.30, (1 - s) / 0.62)
    top = lambda x, z: thick(x, z, 0.50) + ridge(x, z, 0, 1.35, 4.5, -4.8, 0.62) + ridge(x, z, 2.35, 0.95, 2.2, -2.2, 0.40)
    low = lambda x, z: -thick(x, z, 0.40) - ridge(x, z, 0, 1.9, 3.0, -3.6, 0.16)
    skin = Smooth(m, front, back, top, low)
    xs = [0, 0.45, 0.9, 1.35, 1.75, 2.1, 2.6, 3.05, 3.7, 4.6, 5.5]
    few = [0, 2, 4, 6, 8, 10]
    chord = [0.06, 0.15, 0.27, 0.40, 0.54, 0.68, 0.82, 0.93]
    for _ in m.both("wing"):
        with m.whole():
            skin.piece(xs, chord, "stealth", far=(few, [0, 2, 4, 6, 7]))
            skin.piece(xs, [0, 0.06], "pale", far=(few, [0, 1]))
            skin.piece(xs, [0.93, 1], "stealthdark", far=(few, [0, 1]))
        skin.piece([5.5, 6.3], [0.10, 0.30, 0.60, 0.90], "stealth", far=([0, 1], [0, 1, 3]))
        skin.piece([6.3, 8.0], [0.10, 0.30, 0.60, 0.90], "team", far=([0, 1], [0, 1, 3]))
        skin.piece([8.0, tip], [0.10, 0.30, 0.60, 0.90], "stealth", far=([0, 1], [0, 1, 3]))
        skin.piece([5.5, 7.0, tip], [0, 0.10], "pale", far=([0, 2], [0, 1]))
        skin.piece([5.5, 7.0, tip], [0.90, 1], "stealthdark", far=([0, 2], [0, 1]))
        # Below: a pale front edge, the colour of the side near the tips, bays with teeth, doors for its wheels, joints.
        skin.piece([0, 1.75, 3.7, 5.5], [0, 0.07], "pale", 0, far=([0, 3], [0, 1]))
        skin.piece([0, 1.0, 1.75, 3.7, 5.5], [0.07, 0.32, 0.60, 1], "shadow", 0, far=(range(5), [0, 1, 3]))
        skin.piece([5.5, 6.3], [0, 0.45, 1], "shadow", 0, far=([0, 1], [0, 2]))
        skin.piece([6.3, 8.0], [0, 0.45, 1], "team", 0, far=([0, 1], [0, 2]))
        skin.piece([8.0, tip], [0, 0.45, 1], "shadow", 0, far=([0, 1], [0, 2]))
        for points, wide in (([(0.02, 1.7), (0.25, 1.35), (0.48, 1.7), (0.72, 1.35), (0.95, 1.7)], 0.055), ([(0.95, 1.7), (0.95, -2.0)], 0.055), ([(0.02, -2.0), (0.25, -2.35), (0.48, -2.0), (0.72, -2.35), (0.95, -2.0)], 0.055),
                             ([(0.03, 1.55), (0.03, -2.2)], 0.05), ([(3.4, 1.9), (3.4, -3.9)], 0.04), ([(4.6, 1.0), (4.6, -3.1)], 0.04), ([(5.5, 0.3), (5.5, -1.9)], 0.04), ([(1.2, -1.2), (3.4, -1.5), (5.5, -1.0)], 0.04), ([(0.95, 2.3), (3.4, 0.6), (5.5, -0.2)], 0.04)):
            seams(m, low, [points], wide, -1)
        doors(m, low, [(1.75, 0.9), (2.55, 0.5), (2.55, -1.3), (1.75, -1.3)], -1)
        doors(m, low, [(0.12, 3.6), (0.42, 3.4), (0.42, 2.3), (0.12, 2.3)], -1)
        with m.only(0, 1):    # an eye that looks down, and two slits
            m.lathe([0.68, low(0.68, 2.55) - 0.10, 2.55], [(0.0, 0.0), (0.12, 0.02), (0.17, 0.13)], ["coilglow", "gun"], 10)
            m.box([1.35, low(1.35, -0.2) - 0.02, -0.2], [0.10, 0.10, 0.9], "gun", bottom=True)
        over = lambda x, z, h=0.03: [x, top(x, z) + h, z]
        # The intake: a wedge that stands on the wing, its mouth black, its lip a saw. The hot slot is behind it.
        high = top(2.35, 0.4) + 0.24
        q = {k: v for k, v in zip("abcdefgh", ([1.62, high - 0.62, 1.05], [3.08, high - 0.70, 0.75], [2.86, high, 0.98], [1.84, high, 1.28], [1.70, top(1.70, -1.5) - 0.03, -1.5], [3.00, top(3.00, -1.5) - 0.03, -1.5], [2.35, high + 0.02, 1.62], [2.35, top(2.35, -1.5) + 0.03, -1.5]))}
        with m.only(0, 3):
            m.solid([[q[k] for k in face] for face in ("abcgd", "dgh", "gch", "dhe", "cfh", "ead", "bfc")], ["black", "stealth", "stealth", "stealthdark", "stealthdark", "stealthdark", "stealthdark"])
        with m.baked():
            for u, v in ("dg", "gc"):
                m.tube(q[u], q[v], 0.05, "pale", 6)
        with m.only(0, 3):
            m.face([over(1.72, -1.72, 0.05), over(2.98, -1.72, 0.05), over(3.06, -1.98, 0.05), over(1.64, -1.98, 0.05)], "flameglow")
            m.sheet([[over(x, z, 0.035) for x in (1.60, 2.35, 3.10)] for z in (-2.0, -2.5, -3.0)], "heated", crease=60, coarse=((0, 2), range(3)))
        # Doors with teeth, painted joints.
        line = lambda points, wide=0.05: seams(m, top, [points], wide)
        line([(0.62, 1.2), (0.85, 0.9), (1.08, 1.2), (1.30, 0.9)], 0.05)
        line([(1.32, 0.9), (1.32, -2.5)], 0.05)
        line([(3.4, 2.0), (3.4, -3.9)], 0.035)
        line([(4.6, 1.1), (4.6, -3.2)], 0.035)
        line([(5.5, 0.4), (5.5, -1.9)], 0.05)
        line([(3.4, -0.9), (4.0, -0.7), (4.6, -1.1), (5.5, -0.9)], 0.04)
        with m.only(0, 2):
            m.sheet([[over(x, z, 0.04) for x in (w0, w1)] for z, w0, w1 in ((1.25, 0.66, 0.74), (0.3, 0.60, 0.68), (-0.9, 0.44, 0.52))], "coilglow", crease=60, coarse=(range(3), range(2)))
    # The cockpit: four flat panes that grow out of the ridge.
    y0, y1 = top(0, 2.6), top(0, 2.3) + 0.34
    p = dict(nose=(0, top(0, 4.1) + 0.0, 4.15), a=(0.62, top(0.62, 2.85) - 0.02, 2.95), b=(0.66, top(0.66, 1.7) - 0.02, 1.7), roof=(0.22, y1, 2.75), back=(0.24, y1 - 0.02, 1.9), tail=(0, top(0, 0.7) + 0.02, 0.6))
    f = lambda k, s: np.array(p[k]) * [s, 1, 1]
    for s in (1, -1):
        turned = lambda *q: [list(q), list(q)[::-1]][s < 0]
        for q in (turned(f("nose", s), f("a", s), f("roof", s)), turned(f("a", s), f("b", s), f("back", s), f("roof", s)), turned(f("b", s), f("tail", s), f("back", s))):
            m.face(q, "amberglass")
            with m.baked():
                for u, v in zip(q, q[1:] + q[:1]):
                    m.tube(u, v, 0.035, "stealthdark", 5)
    m.face([f("nose", 1), f("roof", 1), f("roof", -1)], "amberglass")
    m.face([f("roof", 1), f("back", 1), f("back", -1), f("roof", -1)], "amberglass")
    m.face([f("back", 1), f("tail", 1), f("back", -1)], "stealthdark")
    # The spine in the colour of the side.
    m.sheet([[[x * w, top(abs(x * w), z) + 0.055, z] for x in (1, 0.72, 0.36, 0, -0.36, -0.72, -1)] for z, w in ((-4.4, 0.06), (-4.0, 0.21), (-3.6, 0.36), (-3.0, 0.49), (-2.4, 0.62), (-1.8, 0.62), (-1.2, 0.62), (-0.6, 0.51), (0.0, 0.40), (0.55, 0.08))], "team", crease=60, coarse=(range(0, 10), range(7)))
    # The escorts: arrows with two fins and one eye.
    away = 10.3
    for _ in m.both("escort"):
        for flip in (1, -1):
            p2 = lambda x, y, z: [away + flip * x, y, z]
            nose, shoulder, end, wing, notch, spine, belly, tail = p2(0, 0.02, -1.25), p2(0.38, 0.06, -3.10), p2(1.78, 0.03, -5.70), p2(1.78, 0.03, -5.20), p2(0.44, 0.06, -5.30), p2(0, 0.42, -3.30), p2(0, -0.28, -3.60), p2(0, 0.28, -6.0)
            kink, cut = p2(1.03, 0.045, -4.10), p2(1.05, 0.05, -5.48)
            turned = lambda *q: list(q)[::flip]
            m.face(turned(nose, shoulder, spine), "stealth")
            m.face(turned(spine, shoulder, notch, tail), "stealth")
            m.face(turned(shoulder, kink, cut, notch), "stealth")
            m.face(turned(kink, wing, end, cut), "team")
            m.face(turned(nose, belly, shoulder), "shadow")
            m.face(turned(shoulder, belly, notch), "shadow")
            m.face(turned(notch, belly, tail), "flameglow")
            m.face([q - np.array([0, 0.06, 0]) for q in map(np.array, turned(shoulder, notch, end, wing))], "stealthdark")
        for lean in (0.36, -0.36):
            way = 1 if lean > 0 else -1    # or the fin that leans the other way would be inside out
            w = Wing(m, [(*([away + lean, 0.12, -4.70], [away + lean, 0.12, -5.62])[::way], 0.035), (*([away + lean * 2.2, 0.92, -5.50], [away + lean * 2.2, 0.92, -5.98])[::way], 0.015)])
            w.skin("team", few=True, tip=False)
        with m.only(0, 3):
            m.face([[away + 0.15, 0.24, -2.62], [away, 0.18, -2.02], [away - 0.15, 0.24, -2.62], [away, 0.385, -2.98]][::-1], "coilglow")
    a.tips(m, 8.52, 0.04, -2.2, 0.12, 0.5)
    return m


def blizzard():
    """A bomber that carries winter: two great balls of cold sit in iron rings right through its wings, seen from above and from below, and ice grows out of them over steel, pipes and glass."""
    m = craft(512, 561)
    b = Body(m, [(-6.7, 0.62, 0.18, 0.16, 0.16), (-5.0, 0.44, 0.60, 0.56, 0.58), (-2.4, 0.18, 1.00, 0.94, 0.96, 2.2), (1.2, 0.05, 1.08, 1.02, 1.04, 2.3), (3.4, 0.0, 0.94, 0.90, 0.92, 2.2), (4.7, -0.08, 0.62, 0.60, 0.62), (5.5, -0.13, 0.26, 0.26, 0.26), (5.75, -0.14, 0.08, 0.08, 0.08)], 24)
    b.skin("forged", z1=4.3, whole=True)
    b.skin("amberglass", 4.3, 5.75)
    a.frames(b, (4.32, 4.85, 5.3), np.arange(0, 360, 45), 0, 360, 4.3, 5.7, 0.045, "iron")
    b.band(4.25, 0.24, 0.06, "polished")
    b.hoops((-5.0, -3.5, -2.0, 2.3), -40, 220, 0.045, 0.24, 0.04)
    for v in ((28, 78), (102, 152)):
        for z0, z1 in ((-4.6, -2.3), (1.9, 3.5)):
            b.plate(z0, z1, *v, 0.05, "bone", 0.12, bolts=0.28)
    a.bubble(m, [(2.35, 0.80, 0.36, 0.22, 0.2), (2.8, 0.76, 0.56, 0.46, 0.2), (3.5, 0.60, 0.50, 0.44, 0.2), (4.1, 0.38, 0.24, 0.22, 0.2)], "amberglass", (2.85, 3.5), (55, 90, 125), 14, 0.05, "iron")
    # The spine: a pipe of frost in brass hoops.
    s = Body(m, [(-4.9, 0.98, 0.16, 0.14, 0.2), (-4.2, 1.08, 0.24, 0.24, 0.2), (1.4, 1.10, 0.26, 0.26, 0.2), (2.1, 1.02, 0.18, 0.16, 0.2)], 12)
    s.skin("frostglow", sub=0)
    for z in (-4.2, -2.9, -1.6, -0.3, 1.2):
        s.band(z, 0.20, 0.04, "polished", -10, 190)
    crystal = lambda at, way, long, r: m.tube(np.asarray(at, float), np.asarray(at, float) + unit(way) * long, r, "frostglow", 5, False, ends=False, thin=0.012)
    for _ in m.both("wing"):
        w = Wing(m, [([0.75, 0.42, 2.35], [0.75, 0.42, -2.15], 0.30), ([4.75, 0.55, 1.45], [4.75, 0.55, -1.85], 0.24), ([6.7, 0.66, 0.15], [6.7, 0.66, -1.80], 0.12), ([7.4, 0.72, -0.70], [7.4, 0.72, -1.80], 0.05)])
        w.skin("bone", 0, 1, low="lowsteel", tip=False)
        w.skin("team", 1, 3, low="lowsteel")
        w.slab(0.05, 0.97, 0.02, 0.09, 0.025, "polished")
        w.flap(1.05, 2.0, 0.72, 0.06)
        w.flap(0.08, 0.26, 0.76, 0.06)
        for q in (0.16, 0.66):
            w.rivets([(1.05, q), (2.2, q)], 0.26, 0.04)
            w.rivets([(0.05, q), (0.95, q)], 0.26, 0.04)
        w.seam([(1.0, 0.03), (1.0, 0.98)], 0.06)
        # The ball in its ring.
        x, z = 3.05, -0.05
        for first, last, k in ((0, 1, 20), (2, 2, 12), (3, 3, 8)):
            with m.only(first, last):
                r = 1.10
                arc = np.linspace(-np.pi / 2, np.pi / 2, 10 if first == 0 else 6 if first == 2 else 5)
                m.sheet([[[x + r * np.cos(e) * np.sin(t), 0.30 + r * np.sin(e), z + r * np.cos(e) * np.cos(t)] for t in np.arange(k) * TURN / k] for e in arc], "frostglow", True, 70, coarse=(range(len(arc)), range(k + 1)))
        for y0 in (0.72, -0.02):
            with m.only(0, 3 if y0 > 0.5 else 2):
                m.lathe([x, y0, z], [(1.06, 0), (1.34, 0.0), (1.34, 0.16), (1.02, 0.22)], "iron", 20)
        with m.only(0, 2):
            for t in np.arange(6) * TURN / 6 + 0.26:    # claws of brass that hold it
                m.hose([[x + 1.30 * np.sin(t), 0.80, z + 1.30 * np.cos(t)], [x + 1.08 * np.sin(t), 1.12, z + 1.08 * np.cos(t)], [x + 0.62 * np.sin(t), 1.32, z + 0.62 * np.cos(t)]], 0.075, "polished", 5)
            m.lathe([x, 1.36, z], [(0.34, 0), (0.30, 0.10), (0.12, 0.16)], "polished", 10, cap="iron")
            m.hose([[x - 1.2, 0.86, z - 0.3], [1.35, 1.02, z - 0.5], [0.2, 1.12, z - 0.6]], 0.13, "frostglow", 6)
        # Ice that grows out of the ring over the wing.
        with m.only(0, 2):
            for t, long, r in ((0.4, 0.75, 0.13), (1.0, 0.95, 0.15), (1.9, 0.70, 0.13), (2.6, 1.05, 0.16), (3.5, 0.80, 0.14), (4.3, 0.95, 0.15), (5.2, 0.70, 0.12), (5.9, 0.85, 0.14)):
                crystal([x + 1.26 * np.sin(t), 0.76, z + 1.26 * np.cos(t)], [np.sin(t), 0.32, np.cos(t)], long, r)
        # Icicles at the back edge.
        with m.only(0, 3):
            for u, long in ((0.62, 0.8), (0.86, 1.05), (1.25, 0.95), (1.6, 1.15), (2.0, 0.8), (2.4, 0.95)):
                crystal(w.at(u, 0.97), [0, -0.12, -1], long, 0.12)
        for x in (1.7, 4.4):
            y = 0.95
            a.nacelle(m, x, y, [(-1.35, 0.36), (-0.6, 0.46), (0.9, 0.48), (1.55, 0.42)], "lowsteel", 14).band(0.2, 0.2, 0.04, "iron")
            a.intake(m, x, y, 1.66, 0.42, "polished", 0.45, 0.4)
            a.nozzle(m, x, y, -1.95, 0.36, 0.7, 12, "iron", "flameglow")
        t = Wing(m, [([0.15, 0.66, -4.75], [0.15, 0.66, -6.55], 0.13), ([2.6, 0.86, -5.75], [2.6, 0.86, -6.95], 0.07)])
        t.skin("team", low="lowsteel")
        t.rivets([(0.1, 0.18), (0.95, 0.18)], 0.24, 0.035)
        with m.only(0, 2):
            for u, long in ((0.5, 0.5), (0.8, 0.65)):
                crystal(t.at(u, 0.97), [0, -0.15, -1], long, 0.08)
    f = Wing(m, [([0, 0.75, -4.2], [0, 0.75, -6.5], 0.17), ([0, 2.3, -5.4], [0, 2.3, -6.85], 0.11), ([0, 3.05, -6.05], [0, 3.05, -7.0], 0.05)])
    f.skin("team")
    f.seam([(0.1, 0.68), (1.9, 0.68)], 0.05, (1, -1))
    a.tips(m, 7.44, 0.72, -1.2, 0.16, 0.5)
    return m


def night_owl():
    """An owl of the size of a house: a round face of feathers with two huge lit eyes, ears, wings as broad as a barn door with soft fingers, and no engine to be heard."""
    m = craft(512, 531, False)
    b = Body(m, [(-3.1, 0.14, 0.30, 0.10, 0.12), (-2.3, 0.20, 0.95, 0.40, 0.42), (-0.6, 0.26, 1.42, 0.74, 0.76, 2.2), (0.9, 0.28, 1.50, 0.86, 0.84, 2.2), (2.1, 0.28, 1.40, 0.90, 0.80), (2.75, 0.24, 1.10, 0.72, 0.66)], 26)
    b.skin("stealth", whole=True)
    b.skin("team", -2.4, 0.4, 50, 130, 0.02)
    b.hoops((-1.4, -0.3), -30, 210, 0.03, 0.2, 0.022)
    # Rows of feathers on its shoulders and back.
    for r, (z, spread) in enumerate(((1.45, 5), (0.75, 5))):
        for i in range(spread):
            v = 90 + (i - (spread - 1) / 2) * 30 + (0 if r % 2 else 0)
            with m.only(0, 2):
                p, q = b.at(z, v, 0.03), b.at(z - 0.95, v, 0.06)
                a.feather(m, p, q, 0.62, b.normal(z - 0.4, v), "pale" if r == 0 else "shadow", 0.05, last=2)
    # The face: two discs of feathers that meet over the beak, tilted up a little so that it looks at whoever looks down.
    way = unit([0.16, 0.40, 1.0])
    for s in (1, -1):
        w = way * [s, 1, 1]
        at = np.array([s * 0.60, 0.42, 2.62])
        for first, last, k in ((0, 1, 22), (2, 2, 14), (3, 3, 8)):
            u = unit(np.cross(UP, w))
            v = np.cross(w, u)
            ring = lambda r, h: [at + w * h + (u * np.cos(t) + v * np.sin(t)) * r for t in np.arange(k) * TURN / k]
            with m.only(first, last):
                m.sheet([ring(0.70, -0.45), ring(0.86, 0.08), ring(0.80, 0.16)], "stealthdark", True, 50, coarse=((0, 1, 2) if first < 3 else (1, 2), range(k + 1)))
                m.sheet([ring(0.80, 0.16), ring(0.42, 0.10)], "ivory", True, 50, coarse=(range(2), range(k + 1)))
                if first < 3:
                    m.sheet([ring(0.44, 0.08), ring(0.44, 0.24), ring(0.34, 0.24)], "gilt", True, 40, coarse=(range(3), range(k + 1)))
        with m.baked():
            for t in np.arange(26) * TURN / 26:
                m.hose([at + w * (0.16 - 0.06 * q) + (np.cos(t) * unit(np.cross(UP, w)) + np.sin(t) * np.cross(w, unit(np.cross(UP, w)))) * (0.78 - 0.34 * q) for q in (0, 0.5, 1)], 0.022, "rust", 5)
        m.disc(at + w * 0.20, w, 0.36, "amberlamp", 16)
        with m.only(0, 2):
            m.disc(at + w * 0.215, w, 0.17, "black", 14)
            m.disc(at + w * 0.225 + UP * 0.07 + np.array([0.06, 0, 0]), w, 0.045, "coollamp", 6)
        # An ear.
        a.feather(m, [s * 0.72, 0.98, 2.35], [s * 1.30, 1.78, 1.65], 0.52, [s * 0.4, 0.5, 0.8], "team", 0.05)
        a.feather(m, [s * 0.60, 1.00, 2.42], [s * 0.98, 1.50, 1.95], 0.34, [s * 0.4, 0.5, 0.8], "ivory", 0.05, last=2)
    with m.only(0, 3):    # the beak
        m.solid([[(0.17, 0.50, 2.86), (0, 0.62, 2.86), (0, 0.10, 3.42)], [(0, 0.62, 2.86), (-0.17, 0.50, 2.86), (0, 0.10, 3.42)], [(0.17, 0.50, 2.86), (0, 0.10, 3.42), (0, -0.05, 2.86)], [(0, 0.10, 3.42), (-0.17, 0.50, 2.86), (0, -0.05, 2.86)]], "gilt")
    for _ in m.both("wing"):
        w = Wing(m, [([1.0, 0.24, 2.05], [1.0, 0.24, -2.1], 0.36), ([2.4, 0.38, 2.15], [2.4, 0.38, -2.0], 0.30), ([3.8, 0.42, 1.85], [3.8, 0.42, -1.75], 0.22), ([4.9, 0.38, 1.25], [4.9, 0.38, -1.35], 0.13)], curved=True)
        w.skin("stealth", 0, 3, low="shadow", tip=False)
        # Below: the colour of the side again, joints, and two rows of soft feathers as an owl has them.
        w.slab(1.25, 2.85, 0.16, 0.44, 0.02, "team", (-1,))
        w.seam([(0.1, 0.10), (2.9, 0.10)], 0.04, (-1,))
        w.seam([(0.3, 0.50), (2.9, 0.50)], 0.04, (-1,))
        w.rivets([(0.3, 0.53), (2.9, 0.53)], 0.24, 0.024, -1)
        for i in range(7):
            u = 0.30 + 2.45 * i / 6
            with m.only(0, 1):
                a.feather(m, w.at(u, 0.56, -1, 0.03), w.at(u + 0.03, 0.80, -1, 0.10), 0.58, [0, -1, 0], "stealth" if i % 2 else "pale", 0.04, last=1)
        w.slab(1.15, 2.95, 0.14, 0.62, 0.02, "team")
        w.slab(0.1, 2.95, 0.015, 0.09, 0.02, "ivory")
        w.seam([(0.2, 0.72), (2.9, 0.72)], 0.04)
        w.rivets([(0.2, 0.78), (2.9, 0.78)], 0.3, 0.022)
        for i in range(8):    # a soft edge behind: one feather beside the other
            t = (i + 0.5) / 8
            x = 1.15 + 3.7 * t
            back = float(np.interp(x, [1.0, 2.4, 3.8, 4.9], [-2.1, -2.0, -1.75, -1.35]))
            a.feather(m, [x, 0.33 + 0.08 * t + 0.012 * (i % 2), back + 0.9], [x + 0.12, 0.28 + 0.08 * t, back - 0.75], 0.62, paint="stealthdark" if i % 2 else "pale", thick=0.05)
        for i in range(6):    # fingers
            t = i / 5
            root = np.array([4.62, 0.40 - 0.01 * (i % 2), 0.95 - 1.95 * t])
            v = 1.25 + 0.95 * t
            a.feather(m, root, root + np.array([np.sin(v), 0.06, np.cos(v)]) * (2.42 - 0.75 * t), 0.56, paint="team" if i < 2 else "stealth" if i % 2 else "pale", thick=0.05, point=0.75)
        # Slits through which the cooled air leaves without a sound.
        with m.only(0, 2):
            m.box([1.05, 0.86, -0.7], [0.42, 0.12, 1.3], "dark", bevel=0.03, taper=(0.8, 0.9))
        for i, v in enumerate((0.10, 0.34, 0.60)):
            a.feather(m, [0.12, 0.16 + 0.02 * i, -2.6], np.array([0.12, 0.10, -2.6]) + np.array([np.sin(v), 0, -np.cos(v)]) * (1.05 - 0.04 * i), 0.44, paint="team", thick=0.04)
    # Its breast: rows of barred feathers, and the joints of the doors.
    for r, z in enumerate((2.15, 1.55)):
        for i in range(4 - r):
            v = 270 + (i - (3 - r) / 2) * 27
            with m.only(0, 1):
                a.feather(m, b.at(z, v, 0.02), b.at(z - 0.78, v, 0.06), 0.62, b.normal(z - 0.3, v), "ivory" if r == 0 else "pale", 0.05, last=1)
    b.hoops((-1.4, -0.75, 0.55), 205, 335, 0.034, 0.2, 0.024)
    b.lid(-1.30, 0.45, 232, 308, 0.04, 0.2)
    b.skin("team", -2.6, -1.55, 235, 305, 0.02, last=2)
    with m.only(0, 2):    # doors over its bombs
        for z in (0.95, -0.15):
            a.bomb(m, 0, -0.62, z + 0.5, 1.05, 0.24, "gun", "amber")
    a.tips(m, 6.96, 0.52, 1.60, 0.12, 0.3)
    return m


def lammergeier():
    """The bearded vulture: a bare head with a red ring around its eye and a black beard, a breast the colour of rust, wings that hang on two great rotors and tilt, and claws that close around whatever it wants."""
    m = craft(512, 541, False)
    b = Body(m, [(-4.6, 0.62, 0.10, 0.10, 0.10), (-3.4, 0.55, 0.34, 0.30, 0.32), (-1.6, 0.42, 0.78, 0.68, 0.74), (0.4, 0.34, 0.98, 0.88, 0.92, 2.2), (1.7, 0.32, 0.84, 0.80, 0.80, 2.1), (2.7, 0.40, 0.50, 0.50, 0.48)], 22)
    b.skin("enamel", whole=True)
    b.skin("russet", -1.8, 2.7, 175, 365, 0.025)
    b.skin("team", -3.3, -0.4, 45, 135, 0.02)
    b.hoops((-2.6, -1.2, 0.1), -20, 200, 0.03, 0.18, 0.02)
    # A ruff of feathers, the neck, the head.
    for i in range(9):
        v = -10 + 200 * i / 8
        a.feather(m, b.at(2.75, v, -0.05), b.at(1.75, v, 0.22), 0.52, b.normal(2.2, v), "russet" if i % 2 else "ivory", 0.05, last=2)
    h = Body(m, [(2.5, 0.42, 0.46, 0.44, 0.44), (3.2, 0.56, 0.36, 0.36, 0.36), (3.9, 0.60, 0.40, 0.38, 0.38), (4.5, 0.46, 0.38, 0.34, 0.36), (4.9, 0.28, 0.26, 0.22, 0.24)], 18)
    h.skin("ivory")
    a.pane(h, 3.55, 4.55, 38, 142, "canopy", (4.05,), (90,), 0.035, "gun", 0.03)
    k = Body(m, [(4.75, 0.26, 0.27, 0.23, 0.22), (5.2, 0.16, 0.19, 0.19, 0.14), (5.5, -0.04, 0.12, 0.17, 0.09), (5.68, -0.34, 0.03, 0.09, 0.05)], 12)
    k.skin("gun")
    with m.only(0, 2):
        for s in (-1, 0, 1):    # the beard
            m.tube([s * 0.12, 0.04, 4.72], [s * 0.17, -0.62, 4.92 - abs(s) * 0.1], 0.09, "dark", 5, thin=0.01)
    for s in (1, -1):
        at, way = h.at(4.45, 90 - s * 68), h.normal(4.45, 90 - s * 68)
        with m.only(0, 2):
            m.tube(at - way * 0.05, at + way * 0.04, 0.16, "lacquer", 12)
            m.disc(at + way * 0.045, way, 0.105, "amberlamp", 10)
            m.disc(at + way * 0.055, way, 0.05, "black", 8)
    with twins(m, {8: 9}):
        for _ in m.both("wing"):
            # Shoulders that rise, then the hand that hangs from its rotor.
            w = Wing(m, [([0.6, 0.70, 1.55], [0.6, 0.70, -1.25], 0.27), ([1.9, 1.38, 1.50], [1.9, 1.38, -1.0], 0.23), ([3.1, 1.46, 1.15], [3.1, 1.46, -0.85], 0.18), ([4.35, 1.12, 0.75], [4.35, 1.12, -0.70], 0.14)], curved=True)
            w.skin("enamel", 0, 1, low="shadow", tip=False)
            w.skin("team", 1, 3, low="shadow")
            w.slab(0.05, 2.9, 0.02, 0.09, 0.02, "russet")
            w.seam([(1, 0.05), (1, 0.98)], 0.045)
            w.rivets([(1.1, 0.20), (2.9, 0.20)], 0.24, 0.022)
            # Long black feathers behind it, spread like a hand.
            for i in range(7):
                t = i / 6
                u = 0.35 + 2.55 * t
                p = w.at(u, 0.80, 1, 0.02)
                v = 0.05 + 0.62 * t
                a.feather(m, p, p + np.array([np.sin(v), -0.10, -np.cos(v)]) * (1.55 + 0.75 * np.sin(np.pi * min(1, t * 1.1)) * 0.8), 0.50, paint="stealthdark" if i % 2 else "stealth", thick=0.04)
            # The engine at the bend, its rotor tilted by a sleeve of brass.
            x, z = 4.35, 0.05
            with m.only(0, 3), m.same("engine"):
                m.lathe([x, 0.35, z], [(0.24, 0), (0.36, 0.22), (0.42, 0.75), (0.36, 1.20), (0.22, 1.44)], "shadow", 14)
            with m.only(0, 2):
                m.lathe([x, 0.80, z], [(0.44, 0), (0.44, 0.14)], "gilt", 14)
                m.disc([x, 0.34, z], [0, -1, 0], 0.22, "flameglow", 10)
                m.tube([x + 0.30, 0.62, z + 0.32], [x + 0.36, 0.62, z + 0.44], 0.15, "black", 8)
            with part(m, 8):
                a.blades(m, [x, 1.92, z], UP, 2.75, 5, 0.40, "blade", "amber", 0.10, 0.45, "wing rotor", share=0.90, sweep=0.3)
                a.hub(m, x, 1.92, z, 0.28, 0.34, "gun", "polished", 5, 0.5)
            # The claws: three talons in front, one behind, half open.
            with m.only(0, 2):
                m.hose([[0.50, -0.42, 0.25], [0.88, -0.90, 0.35], [0.80, -1.30, 0.20]], 0.15, "ivory", 7)
                m.tube([0.86, -0.74, 0.33], [0.88, -0.96, 0.34], 0.21, "gilt", 9)
                for dx, dz in ((0.42, 0.72), (0.02, 0.98), (-0.36, 0.72), (0.05, -0.78)):
                    p = np.array([0.80, -1.30, 0.20])
                    q = p + np.array([dx * 0.8, -0.16, dz * 0.8])
                    m.hose([p, q, q + np.array([dx * 0.12, -0.30, dz * 0.12])], 0.095, "ivory", 6)
                    m.tube(q + np.array([dx * 0.12, -0.30, dz * 0.12]), q + np.array([-dx * 0.30, -0.62, -dz * 0.22]), 0.085, "gun", 6, thin=0.01)
            with m.only(3):
                m.tube([0.8, -0.5, 0.3], [0.8, -1.8, 0.4], 0.2, "ivory", 6)
            for i, (v, long) in enumerate(((0.12, 1.65), (0.42, 1.60), (0.74, 1.35))):    # the tail: a wedge
                p = np.array([0.08, 0.66 + 0.02 * i, -3.6])
                a.feather(m, p, p + np.array([np.sin(v), 0.05, -np.cos(v)]) * long, 0.52, paint="team", thick=0.05)
            a.missile(m, 1.55, 0.62, 1.95, 2.0, 0.12, "gun", "amber")
            a.pylon(m, [1.55, 1.10, 0.6], [1.55, 0.70, 0.6], 0.9, 0.07, "shadow")
    a.tips(m, 4.80, 1.02, 0.1, 0.14, 0.34)
    return m


def swallow():
    """A swallow: wings bent like a bow, a dark shining back, a red throat, a white breast, and a tail like a fork as long as its body."""
    m = craft(512, 521, False)
    b = Body(m, [(-3.8, 0.12, 0.16, 0.14, 0.14), (-2.4, 0.13, 0.46, 0.40, 0.40), (-0.4, 0.12, 0.66, 0.56, 0.56, 2.2), (1.6, 0.08, 0.60, 0.52, 0.52, 2.2), (3.0, 0.02, 0.42, 0.38, 0.38), (4.1, -0.05, 0.22, 0.20, 0.20), (4.75, -0.09, 0.05, 0.05, 0.05)], 22)
    b.skin("stealthdark", a0=-10, a1=190, whole=True)
    b.skin("enamel", a0=190, a1=350)
    b.skin("lacquer", 2.2, 4.1, 188, 352, 0.02)
    b.skin("team", -3.3, 0.7, 60, 120, 0.02)
    a.lathe_z(m, 0, -0.10, 4.72, [(0, 0.055), (0.24, 0.0)], "amber", 6)
    a.bubble(m, [(0.9, 0.52, 0.18, 0.10, 0.1), (1.45, 0.50, 0.36, 0.34, 0.1), (2.2, 0.38, 0.36, 0.34, 0.1), (3.0, 0.22, 0.24, 0.18, 0.1), (3.45, 0.12, 0.05, 0.03, 0.05)], "canopy", (1.5, 2.6), (90,), 16, 0.03)
    b.hoops((-2.7, -1.3), -10, 190, 0.026, 0.16, 0.018)
    for _ in m.both("wing"):
        w = Wing(m, [([0.4, 0.14, 1.55], [0.4, 0.14, -1.75], 0.18), ([1.5, 0.30, 1.95], [1.5, 0.30, -0.95], 0.15), ([2.8, 0.40, 1.80], [2.8, 0.40, -0.45], 0.115), ([4.2, 0.34, 0.95], [4.2, 0.34, -0.55], 0.08), ([5.3, 0.20, -0.45], [5.3, 0.20, -1.25], 0.045), ([6.1, 0.06, -2.15], [6.1, 0.06, -2.45], 0.015)], curved=True)
        w.skin("stealthdark", 0, 2, low="enamel", tip=False)
        w.skin("team", 2, 5, low="team")
        w.slab(0.05, 4.4, 0.01, 0.07, 0.015, "enamel")
        w.seam([(2, 0.03), (2, 0.98)], 0.045)
        w.flap(0.4, 1.9, 0.74, 0.04)
        w.flap(2.2, 3.6, 0.76, 0.04)
        w.rivets([(0.2, 0.16), (3.8, 0.16)], 0.22, 0.02)
        # Engines close to the body, with bright lips.
        a.nacelle(m, 0.74, -0.02, [(-3.0, 0.24), (-2.2, 0.34), (0.4, 0.37), (1.15, 0.31)], "enamel", 14)
        a.intake(m, 0.74, -0.02, 1.25, 0.31, "polished", 0.5, 0.35)
        a.nozzle(m, 0.62, 0.0, -3.55, 0.26, 0.6, 12, "heated", "blueglow")
        # The fork: two long blades that begin as one.
        f = Wing(m, [([0.10, 0.18, -2.5], [0.10, 0.18, -4.0], 0.09), ([0.62, 0.24, -3.5], [0.62, 0.24, -4.6], 0.07), ([1.15, 0.30, -4.9], [1.15, 0.30, -5.55], 0.045), ([1.80, 0.36, -6.55], [1.80, 0.36, -6.75], 0.012)], curved=True)
        f.skin("team", low="team")
        f.slab(0.6, 1.5, 0.55, 0.96, 0.012, "enamel")
        for x, z in ((1.55, 1.35), (2.55, 1.25)):
            y = 0.30 + 0.06 * (x - 1.5)
            a.missile(m, x, y - 0.40, z + 0.65, 1.9, 0.10, "gun", "amber")
            a.pylon(m, [x, y - 0.06, z - 0.5], [x, y - 0.30, z - 0.5], 0.7, 0.06, "shadow")
    a.missile(m, 0, -0.62, 1.6, 2.1, 0.11, "gun", "amber")
    a.tips(m, 5.98, 0.08, -2.1, 0.09, 0.32)
    m.write("5", [0, 0.6, -0.2], UP, [0, 0, 1], 0.6, (0.10, 0.10, 0.12), 1.0, depth=0.5)
    m.marks[-1]["whole"] = True
    return m


def stork():
    """A stork that brings what everybody waits for: a bundle of cloth hangs from its long red beak, white wings end in black fingers, and tall legs stand in floats."""
    m = craft(512, 551, False)
    b = Body(m, [(-3.4, 0.86, 0.10, 0.10, 0.10), (-2.5, 0.76, 0.36, 0.32, 0.34), (-1.0, 0.50, 0.82, 0.76, 0.80, 2.3), (0.7, 0.42, 0.90, 0.84, 0.86, 2.4), (1.7, 0.52, 0.72, 0.70, 0.66, 2.2), (2.5, 0.72, 0.40, 0.40, 0.38)], 24)
    b.skin("enamel", whole=True)
    b.skin("team", -3.0, -0.9, 20, 160, 0.02)
    b.hoops((-2.0, -0.8, 0.9), -40, 220, 0.026, 0.18, 0.02)
    h = Body(m, [(2.2, 0.66, 0.44, 0.44, 0.42), (2.7, 0.84, 0.40, 0.42, 0.38), (3.1, 0.92, 0.28, 0.30, 0.28), (3.3, 0.92, 0.16, 0.17, 0.16)], 16)
    h.skin("enamel")
    a.pane(b, 0.95, 2.25, 30, 150, "canopy", (1.6,), (60, 90, 120), 0.035, "gun", 0.03)
    for s in (1, -1):
        v = 90 - s * 62
        with m.only(0, 2):
            m.disc(h.at(2.95, v, 0.015), h.normal(2.95, v), 0.13, "black", 10)
        m.disc(h.at(2.95, v, 0.025), h.normal(2.95, v), 0.07, "coilglow", 7)
    k = Body(m, [(3.2, 0.92, 0.17, 0.17, 0.15), (4.0, 0.84, 0.11, 0.11, 0.09), (5.15, 0.70, 0.02, 0.02, 0.02)], 10)
    k.skin("orange")
    # The bundle in its beak: a cloth knotted above.
    with m.only(0, 3):
        g = Body(m, [(3.98, -0.02, 0.05, 0.06, 0.06), (4.10, -0.06, 0.30, 0.26, 0.32), (4.45, -0.08, 0.42, 0.34, 0.44), (4.80, -0.06, 0.30, 0.26, 0.32), (4.92, -0.02, 0.05, 0.06, 0.06)], 12)
        g.skin("ivory", sub=0)
        m.tube([0, 0.18, 4.45], [0, 0.82, 4.42], 0.13, "ivory", 7, thin=0.05)
    with m.only(0, 2):
        for s in (1, -1):
            m.tube([0, 0.84, 4.42], [s * 0.24, 1.02, 4.50], 0.05, "ivory", 5, thin=0.10)
        m.tube([0, 0.30, 4.45], [0, 0.40, 4.45], 0.17, "team", 8)
    for _ in m.both("side"):
        w = Wing(m, [([0.7, 0.86, 1.15], [0.7, 0.86, -0.95], 0.20), ([2.4, 1.00, 0.95], [2.4, 1.00, -0.75], 0.14), ([3.45, 1.04, 0.70], [3.45, 1.04, -0.65], 0.09)])
        w.skin("enamel", 0, 1, low="shadow", tip=False)
        w.skin("team", 1, 2, low="team")
        w.seam([(1, 0.03), (1, 0.98)], 0.04)
        w.flap(0.1, 0.95, 0.72, 0.04)
        for i in range(5):
            root = np.array([3.30, 1.03 - 0.01 * (i % 2), 0.58 - 0.27 * i])
            v = 1.32 + 0.20 * i
            a.feather(m, root, root + np.array([np.sin(v), 0.06, np.cos(v)]) * (1.38 - 0.09 * i), 0.36, paint="gun", thick=0.04, point=0.75)
        for i, v in enumerate((0.12, 0.42, 0.72)):
            root = np.array([0.05, 0.84, -2.75])
            a.feather(m, root, root + np.array([np.sin(v), 0.05, -np.cos(v)]) * (1.10 - 0.06 * i), 0.40, paint="gun" if i == 1 else "enamel", thick=0.04)
        # Long red legs with knees, and floats.
        with m.only(0, 2):
            m.hose([[0.55, -0.20, 0.55], [1.10, -0.62, 0.05], [1.25, -1.35, 0.35]], 0.075, "orange", 7)
            m.tube([1.05, -0.60, 0.00], [1.16, -0.68, 0.10], 0.13, "orange", 8)
        f = Body(m, [(-1.6, -1.45, 0.07, 0.07, 0.07), (-0.9, -1.54, 0.26, 0.20, 0.22, 2.6), (1.0, -1.54, 0.29, 0.22, 0.25, 2.6), (1.7, -1.46, 0.16, 0.13, 0.14), (2.0, -1.38, 0.04, 0.04, 0.04)], 12, 1.25)
        f.skin("enamel", sub=0)
        f.skin("orange", 1.0, 2.0, out=0.012, sub=0)
        # Crates in the open door, a lamp over it.
        with m.only(0, 2):
            m.box([0.86, 0.18, -0.25], [0.20, 0.72, 1.15], "dark", bevel=0.03)
            m.box([0.92, 0.02, -0.46], [0.26, 0.38, 0.46], "wood", bevel=0.02, bottom=True)
            m.box([0.92, 0.00, 0.05], [0.26, 0.32, 0.38], "ivory", bevel=0.02, bottom=True)
            m.box([0.94, 0.66, -0.25], [0.14, 0.08, 0.6], "warmlamp", bottom=True)
        a.nacelle(m, 0.42, 1.36, [(-1.25, 0.16), (-0.8, 0.25), (0.5, 0.26), (0.85, 0.20)], "pale", 12)
        with m.only(0, 2):
            m.disc([0.42, 1.36, 0.86], [0, 0, 1], 0.17, "black", 10)
            m.disc([0.42, 1.36, -1.26], [0, 0, -1], 0.13, "flameglow", 8)
    m.lathe([0, 1.18, 0.0], [(0.42, 0), (0.36, 0.30), (0.16, 0.62)], "enamel", 12)
    with part(m, 8):
        a.blades(m, [0, 1.96, 0], UP, 3.9, 5, 0.38, "blade", "amber", 0.09, 0.34, "rotor", share=0.92, droop=0.03)
        a.hub(m, 0, 1.96, 0, 0.27, 0.30, "gun", "polished", 5, 0.5)
    a.tips(m, 3.50, 1.12, 0.55, 0.13, 0.26)
    return m


def arrow():
    """An arrow, nothing else: a head of dark metal that glows from the speed, a long shaft, and at its end feathers in the colour of the side between two engines."""
    m = craft(512, 511, False)
    b = Body(m, [(-7.3, 0.04, 0.55, 0.22, 0.22, 2.4), (-5.0, 0.08, 0.92, 0.42, 0.34, 2.3), (-1.0, 0.08, 0.72, 0.44, 0.36, 2.2), (3.0, 0.04, 0.46, 0.34, 0.28), (5.2, 0.0, 0.34, 0.24, 0.22)], 20)
    b.skin("stealth", whole=True)
    # The head: four edges, hot at the tip.
    head = lambda z, w, h: [[w, -0.02, z], [0, h, z], [-w, -0.02, z], [0, -h * 0.8, z]]
    rows = [head(4.55, 0.30, 0.22), head(4.75, 1.02, 0.30), head(6.4, 0.62, 0.22), head(8.2, 0.20, 0.09), head(9.4, 0.008, 0.006)]
    m.loft(rows[1:3], "stealthdark", ends=False, crease=12, coarse=(range(2), range(5)))
    m.loft(rows[:2], "stealthdark", ends=False, crease=12, coarse=(range(2), range(5)))
    m.loft(rows[2:4], "heated", ends=False, crease=12, coarse=(range(2), range(5)))
    m.loft(rows[3:], "flameglow", ends=False, crease=12, coarse=(range(2), range(5)))
    with m.only(0, 2):    # its glowing edges
        for s in (1, -1):
            m.hose([[s * 1.03, -0.02, 4.75], [s * 0.63, -0.02, 6.4], [s * 0.21, -0.02, 8.2]], 0.035, "amberlamp", 4)
    a.pane(b, 2.2, 4.4, 40, 140, "canopy", (2.9, 3.6), (90,), 0.03, "gun", 0.03)
    b.skin("team", -6.6, 1.6, 72, 108, 0.025)
    b.hoops((1.9, -0.2, -2.4, -4.4), -30, 210, 0.03, 0.18, 0.02)
    # Its belly: a bay with two doors, joints, and the stripe of the side.
    b.skin("shadow", -6.8, 1.0, 200, 340, 0.012, last=1)
    b.hoops((-0.4, -2.0, -3.6, -5.2), 205, 335, 0.034, 0.18, 0.022)
    b.lid(-3.4, -0.6, 236, 304, 0.04, 0.2)
    b.seam([(-3.4, 270), (-0.6, 270)], 0.04)
    b.skin("team", -6.6, -4.2, 246, 294, 0.03, last=2)
    for _ in m.both("wing"):
        # The shaft grows wider along its whole length.
        c = Wing(m, [([0.30, 0.0, 4.6], [0.30, 0.0, -6.9], 0.12), ([1.0, 0.0, 1.9], [1.0, 0.0, -6.9], 0.10), ([1.75, 0.0, -1.3], [1.75, 0.0, -6.85], 0.10)])
        c.skin("stealth", low="shadow", tip=False)
        # From below: panels, doors for its wheels, and the light edge of the shaft.
        for u in (0.5, 1.0, 1.5):
            c.seam([(u, 0.06), (u, 0.97)], 0.04, (-1,))
        for t in (0.30, 0.55, 0.80):
            c.seam([(0.1, t), (1.9, t)], 0.035, (-1,))
            c.rivets([(0.1, t + 0.02), (1.9, t + 0.02)], 0.2, 0.022, -1)
        c.slab(1.15, 1.85, 0.36, 0.60, 0.02, "stealth", (-1,), last=1)
        # Three feathers: one flat, one leaning up, both cut like those of an arrow.
        w = Wing(m, [([1.6, 0.0, -1.0], [1.6, 0.0, -6.8], 0.10), ([4.1, 0.02, -5.2], [4.1, 0.02, -7.35], 0.03)])
        w.skin("team")
        for t in (0.25, 0.5, 0.75):
            w.seam([(t, 0.10), (t, 0.96)], 0.04, (-1,))
        w.seam([(0.04, 0.70), (0.94, 0.70)], 0.04, (-1,))
        w.rivets([(0.04, 0.66), (0.94, 0.66)], 0.2, 0.022, -1)
        for t in (0.25, 0.5, 0.75):
            w.seam([(t, 0.10), (t, 0.96)], 0.04)
        w.slab(0.02, 0.90, 0.02, 0.07, 0.014, "amberlamp")
        f = Wing(m, [([1.35, 0.42, -4.4], [1.35, 0.42, -7.6], 0.08), ([0.98, 1.95, -6.6], [0.98, 1.95, -8.0], 0.03)])
        f.skin("team")
        f.seam([(0.1, 0.66), (0.9, 0.66)], 0.04, (1, -1))
        e = a.nacelle(m, 1.35, 0.05, [(-7.1, 0.48), (-5.6, 0.55), (-3.4, 0.52), (-2.4, 0.44)], "stealthdark", 16)
        e.band(-5.5, 0.22, 0.045, "heated")
        a.intake(m, 1.35, 0.05, -2.30, 0.44, "heated", 0.6)
        a.lathe_z(m, 1.35, 0.05, -2.75, [(0, 0.26), (0.8, 0.14), (1.45, 0.0)], "steel", 12)
        a.nozzle(m, 1.35, 0.05, -8.02, 0.44, 0.95, 14, "heated", "blueglow", deep=0.3)
    # The one bomb, half sunk in the belly, and the eye of the camera.
    a.bomb(m, 0, -0.42, 2.2, 2.6, 0.26, "gun", "amber")
    a.lamp(m, [0, -0.32, 3.3], [0, -1, 0.2], 0.16, "coilglow")
    a.tips(m, 4.08, 0.02, -6.4, 0.10, 0.5)
    return m


def scales(m, b, z0, z1, step, a0=20, a1=160, wide=14, paint="gilt", radius=0.022):
    """Rows of scales on a body: small arcs of gold wire, baked."""
    with m.baked():
        for k, z in enumerate(np.arange(z0, z1, step)):
            for v in np.arange(a0 + wide / 2 * (k % 2), a1 + 1, wide):
                m.hose([b.at(z + step * (0.55 - 0.9 * (1 - t * t)), v + wide * 0.5 * t, 0.012) for t in (-1, -0.6, 0, 0.6, 1)], radius, paint, 5)


def dragon_kite():
    """The head of the dragon: lacquer and gold, horns like antlers, brows that burn, whiskers in the wind, a mane in the colour of the side, and a fire in its throat behind the guns."""
    m = craft(512, 571, False)
    b = Body(m, [(-1.95, 0.05, 0.60, 0.58, 0.58), (-0.7, 0.14, 0.92, 0.84, 0.80, 2.2), (0.5, 0.18, 0.96, 0.80, 0.70, 2.4), (1.2, 0.12, 0.72, 0.60, 0.46, 2.4), (2.2, 0.08, 0.60, 0.42, 0.26, 2.6), (2.85, 0.14, 0.56, 0.38, 0.22, 2.4), (3.08, 0.14, 0.40, 0.26, 0.16), (3.18, 0.14, 0.12, 0.08, 0.05)], 22)
    b.skin("lacquer", ends="iron", whole=True)
    scales(m, b, -1.7, 0.6, 0.34, 0, 180, 15)
    b.band(-1.70, 0.24, 0.05, "gilt", last=3)
    # The lower jaw hangs open; fire burns between them.
    j = Body(m, [(0.4, -0.66, 0.66, 0.16, 0.24), (1.5, -0.74, 0.54, 0.12, 0.18, 2.4), (2.5, -0.68, 0.44, 0.11, 0.15, 2.4), (2.9, -0.60, 0.30, 0.10, 0.11)], 14)
    j.skin("lacquer", sub=0)
    j.band(0.75, 0.16, 0.03, "gilt", last=1)
    with m.only(0, 3):
        m.box([0, -0.36, 1.35], [0.86, 0.36, 1.7], "ember", bottom=True)
    for s in (1, -1):
        for z in (1.30, 1.65, 2.0, 2.35, 2.7):
            with m.only(0, 2):
                m.tube([s * 0.47, -0.10, z], [s * 0.46, -0.42 + 0.05 * (z < 2.6), z + 0.04], 0.075, "ivory", 5, thin=0.01)
                m.tube([s * 0.38, -0.60, z + 0.12], [s * 0.40, -0.34, z + 0.14], 0.065, "ivory", 5, thin=0.01)
    with m.only(0, 3):
        m.tube([0, -0.30, 1.6], [0, -0.30, 3.1], 0.12, "iron", 8)
    # The nose with two curls, the brow, the crest.
    with m.only(0, 2):
        for s in (1, -1):
            m.lathe([s * 0.24, 0.40, 2.78], [(0.0, -0.06), (0.17, 0.0), (0.19, 0.10), (0.10, 0.20)], "gilt", 9, cap="ember")
        m.hose([[0, 0.48, 2.4], [0, 0.72, 1.7], [0, 1.02, 0.9], [0, 1.08, 0.2]], 0.10, "gilt", 6)
    for z, y, r in ((0.35, 1.0, 0.34), (-0.35, 1.02, 0.42), (-1.05, 0.88, 0.38)):    # plates along the back
        with m.only(0, 3):
            m.solid([[(0.06, y - 0.2, z + 0.35), (0.06, y - 0.25, z - 0.40), (0, y + r, z - 0.45)], [(-0.06, y - 0.25, z - 0.40), (-0.06, y - 0.2, z + 0.35), (0, y + r, z - 0.45)], [(-0.06, y - 0.2, z + 0.35), (0.06, y - 0.2, z + 0.35), (0, y + r, z - 0.45)]], "gilt")
    for _ in m.both("face"):
        with m.only(0, 2):
            m.tube(b.at(1.05, 48, -0.05), b.at(1.05, 48, 0.10), 0.27, "gilt", 12)
        at, way = b.at(1.05, 48, 0.11), b.normal(1.05, 48)
        m.disc(at, way, 0.21, "amberlamp", 12)
        with m.only(0, 2):
            m.box(at + way * 0.01, [0.06, 0.25, 0.12], "black", bottom=True)
        # The brow burns backward.
        for k, (dx, dy, dz, w) in enumerate(((0.50, 0.55, -0.7, 0.42), (0.75, 0.22, -0.55, 0.34))):
            p = b.at(0.95, 60 - 26 * k, 0.05)
            a.feather(m, p, p + np.array([dx, dy, dz]), w, [0.6, 0.5, 0.6], "gilt", 0.05)
        # Horns like antlers.
        with m.only(0, 2):
            m.hose([[0.34, 0.88, 0.1], [0.62, 1.60, -0.6], [0.82, 2.10, -1.4], [0.80, 2.60, -2.35]], 0.12, "gilt", 7)
            m.tube([0.62, 1.60, -0.6], [1.08, 2.05, -0.5], 0.09, "gilt", 6, thin=0.015)
            m.tube([0.80, 2.05, -1.35], [1.25, 2.52, -1.5], 0.08, "gilt", 6, thin=0.015)
        with m.only(3):
            m.tube([0.34, 0.88, 0.1], [0.80, 2.50, -2.2], 0.14, "gilt", 6, thin=0.05)
        # Whiskers.
        with m.only(0, 2):
            m.hose([[0.48, 0.12, 2.75], [1.15, 0.36, 2.75], [1.75, 0.16, 1.9], [2.05, 0.36, 0.9], [2.45, 0.22, -0.2]], 0.05, "gilt", 5)
        # The mane: blades of the side's colour that stand around the neck.
        for i, v in enumerate((70, 38, 8, -24)):
            p = b.at(-0.25 - 0.10 * i, v, -0.05)
            out = b.normal(-0.3, v)
            a.feather(m, p, p + out * (1.05 + 0.25 * (i in (1, 2))) + np.array([0, 0.05, -1.55]), 0.66, out + np.array([0, 0.2, 0.9]), "team", 0.06, edge="gilt")
        # A pair of wings like those of a bat behind the ears.
        w = Wing(m, [([0.78, 0.35, -0.2], [0.78, 0.35, -1.65], 0.08), ([1.9, 0.72, -0.75], [1.9, 0.72, -1.95], 0.06), ([2.75, 0.66, -1.75], [2.75, 0.66, -2.45], 0.02)])
        w.skin("team", few=True)
        w.slab(0.05, 1.7, 0.02, 0.13, 0.02, "gilt")
        w.seam([(1, 0.1), (1, 0.98)], 0.04)
    a.tips(m, 2.76, 0.68, -2.1, 0.10, 0.3)
    return m


def dragon_link():
    """One body of the dragon: a drum of red lacquer with golden scales and a ring, a plate on its back, two short wings and a fire behind."""
    m = craft(512, 581)
    b = Body(m, [(-1.95, 0.0, 0.52, 0.52, 0.50), (-1.2, 0.0, 0.70, 0.68, 0.66), (0.3, 0.0, 0.82, 0.78, 0.76, 2.2), (1.3, 0.0, 0.74, 0.72, 0.70), (1.85, 0.0, 0.58, 0.58, 0.56)], 18)
    b.skin("lacquer", ends="iron", whole=True)
    b.skin("ivory", -1.7, 1.6, 225, 315, 0.02)
    scales(m, b, -1.35, 0.2, 0.34, 0, 180, 18)
    b.band(0.62, 0.34, 0.06, "gilt", last=3)
    b.band(-1.62, 0.16, 0.04, "gilt", last=1)
    b.skin("team", 0.85, 1.55, 20, 160, 0.03)
    for z, r in ((0.95, 0.36), (0.05, 0.52), (-0.85, 0.46)):
        y = b.top(z)
        with m.only(0, 3):
            m.solid([[(0.07, y - 0.10, z + 0.38), (0.07, y - 0.14, z - 0.40), (0, y + r, z - 0.46)], [(-0.07, y - 0.14, z - 0.40), (-0.07, y - 0.10, z + 0.38), (0, y + r, z - 0.46)], [(-0.07, y - 0.10, z + 0.38), (0.07, y - 0.10, z + 0.38), (0, y + r, z - 0.46)]], "gilt")
    for _ in m.both("wing"):
        w = Wing(m, [([0.70, 0.08, 0.85], [0.70, 0.08, -1.0], 0.10), ([1.8, 0.26, 0.25], [1.8, 0.26, -1.05], 0.06), ([2.6, 0.14, -0.60], [2.6, 0.14, -1.25], 0.02)])
        w.skin("team", few=True)
        w.slab(0.05, 1.7, 0.02, 0.13, 0.02, "gilt")
        w.seam([(1, 0.1), (1, 0.98)], 0.04)
        with m.only(0, 2):    # the gun of this one
            m.tube([0.98, -0.20, 0.3], [0.98, -0.20, 1.75], 0.085, "iron", 7)
            m.tube([0.98, -0.20, 1.05], [0.98, -0.20, 1.25], 0.13, "gilt", 8)
        b.port(-0.45, 12, 0.15, "warmlamp", "gilt")
    m.disc([0, 0, -1.965], [0, 0, -1], 0.36, "flameglow", 12)
    a.tips(m, 2.60, 0.16, -0.95, 0.09, 0.24)
    return m


def night_crane():
    """An old double-decker that flies when it is dark: cloth over ribs, struts of wood, wires that sing, a round engine with nine glowing pipes, a lantern under its chin and four small bombs."""
    m = craft(512, 601)
    b = Body(m, [(-4.2, 0.34, 0.07, 0.10, 0.10), (-2.6, 0.20, 0.28, 0.34, 0.34, 2.4), (-0.6, 0.06, 0.52, 0.58, 0.56, 2.8), (1.4, 0.0, 0.60, 0.62, 0.60, 2.4), (2.2, 0.0, 0.62, 0.62, 0.62)], 20)
    b.skin("darkcloth", z1=1.3, whole=True)
    b.skin("lowsteel", 1.3, 2.2)
    b.skin("team", -2.6, -1.45, -30, 210, 0.012)
    b.hoops((1.25, -1.5), -40, 220, 0.03, 0.16, 0.022)
    # The engine: nine cylinders in a ring, a hood of brass, hot pipes.
    a.lathe_z(m, 0, 0, 2.15, [(0, 0.64), (0.10, 0.76), (0.42, 0.76), (0.52, 0.66)], "polished", 18)
    m.disc([0, 0, 2.60], [0, 0, 1], 0.66, "iron", 16)
    with m.only(0, 2):
        for t in np.arange(9) * TURN / 9:
            c, s = np.cos(t), np.sin(t)
            m.tube([0.20 * c, 0.20 * s, 2.70], [0.60 * c, 0.60 * s, 2.70], 0.095, "steel", 6)
        a.lathe_z(m, 0, 0, 2.5, [(0, 0.24), (0.30, 0.20), (0.36, 0.10)], "iron", 10)
        for s in (1, -1):
            m.hose([[s * 0.62, -0.35, 2.1], [s * 0.72, -0.42, 1.5], [s * 0.72, -0.44, 0.6]], 0.075, "heated", 6)
            m.disc([s * 0.72, -0.44, 0.59], [0, 0, -1], 0.065, "flameglow", 6)
    with part(m, 3):
        a.blades(m, [0, 0, 2.98], [0, 0, 1], 1.35, 2, 0.32, "wood", "amber", 0.08, 0.75, "propeller", way=-1, share=0.84)
        a.lathe_z(m, 0, 0, 2.88, [(0, 0.14), (0.14, 0.12), (0.24, 0.0)], "polished", 8)
    # Two open seats with small panes and a red glow from the dials.
    for z in (0.45, -0.70):
        with m.only(0, 2), m.same("seat"):
            m.lathe([0, 0.56, z], [(0.36, 0), (0.36, 0.10), (0.28, 0.12), (0.26, 0.0)], "sack", 12, cap="black")
            m.solid([[(-0.24, 0.62, z + 0.38), (0.24, 0.62, z + 0.38), (0.18, 0.92, z + 0.28), (-0.18, 0.92, z + 0.28)]], "smokeglass")
            m.solid([[(-0.24, 0.62, z + 0.35), (0.24, 0.62, z + 0.35), (0.18, 0.92, z + 0.25), (-0.18, 0.92, z + 0.25)][::-1]], "smokeglass")
            m.box([0, 0.66, z + 0.27], [0.34, 0.07, 0.05], "amberlamp")
            m.tube([0, 0.60, z - 0.04], [0, 0.86, z - 0.04], 0.13, "wood", 8)
    # The upper wing in one piece, the lower one shorter.
    mid = Wing(m, [([-0.62, 1.56, 1.75], [-0.62, 1.56, 0.05], 0.10), ([0.62, 1.56, 1.75], [0.62, 1.56, 0.05], 0.10)])
    mid.skin("darkcloth", tip=False)
    for _ in m.both("wing"):
        for y, wide, z in ((1.56, 5.0, 0.0), (-0.34, 4.2, -0.3)):
            w = Wing(m, [([0.40 if y < 0 else 0.62, y, 1.75 + z], [0.40 if y < 0 else 0.62, y, 0.05 + z], 0.10), ([wide * 0.60, y + 0.06, 1.75 + z], [wide * 0.60, y + 0.06, 0.05 + z], 0.095), ([wide * 0.90, y + 0.10, 1.55 + z], [wide * 0.90, y + 0.10, 0.10 + z], 0.07), ([wide, y + 0.12, 1.15 + z], [wide, y + 0.12, 0.35 + z], 0.04)])
            w.skin("darkcloth", 0, 1, tip=False)
            w.skin("team", 1, 3)
            with m.baked():
                for u in np.arange(0.1, 2.9, 0.24):
                    m.hose(w.path([(u, 0.02), (u, 0.97)], 1, 0.12, 0.004), 0.018, "gun", 5)
            w.flap(1.1, 2.0, 0.76, 0.05)
        with m.only(0, 2):
            for z in (1.40, 0.30):
                m.tube([3.0, -0.28, z - 0.25], [3.08, 1.56, z], 0.055, "wood", 5)
                m.tube([0.34, 0.50, z], [0.55, 1.52, z], 0.055, "wood", 5)
        with m.only(0, 1), m.thin():
            for x0, y0, x1, y1 in ((0.55, 1.50, 3.0, -0.26), (0.45, -0.28, 3.05, 1.50)):
                for z in (1.2, 0.35):
                    m.tube([x0, y0, z], [x1, y1, z], 0.016, "steel", 3, ends=False)
        for x in (1.2, 2.0):
            a.bomb(m, x, -0.72, 1.25, 1.25, 0.17, "iron", "amber")
            a.pylon(m, [x, -0.42, 0.6], [x, -0.58, 0.6], 0.3, 0.05, "gun")
        with m.only(0, 2):
            m.hose([[0.34, -0.52, 1.55], [0.86, -1.24, 1.62]], 0.06, "wood", 5)
            m.hose([[0.34, -0.52, 0.85], [0.86, -1.24, 1.58]], 0.05, "wood", 5)
            a.wheel(m, 0.92, -1.26, 1.6, 0.38, 0.16, "polished")
        t = Wing(m, [([0.06, 0.38, -3.0], [0.06, 0.38, -4.25], 0.05), ([1.25, 0.42, -3.35], [1.25, 0.42, -4.3], 0.04), ([1.62, 0.43, -3.7], [1.62, 0.43, -4.2], 0.02)])
        t.skin("darkcloth", low="darkcloth")
        t.flap(0.1, 1.5, 0.55, 0.045)
    f = Wing(m, [([0, 0.42, -3.0], [0, 0.42, -4.5], 0.06), ([0, 1.10, -3.5], [0, 1.10, -4.62], 0.045), ([0, 1.48, -3.95], [0, 1.48, -4.5], 0.02)])
    f.skin("team")
    with m.only(0, 3):    # the lantern
        m.lathe([0, -0.98, 2.15], [(0.10, 0), (0.16, 0.06), (0.16, 0.26), (0.06, 0.34)], "warmlamp", 9)
    with m.only(0, 1):
        m.lathe([0, -1.02, 2.15], [(0.18, 0), (0.18, 0.05)], "gilt", 9)
        m.tube([0, -0.66, 2.1], [0, -0.55, 2.0], 0.04, "gun", 5)
    a.tips(m, 5.02, 1.68, 0.75, 0.10, 0.3)
    return m


def wren():
    """The small one that lives on the flying deck: plump, quick, wings that point forward and a tail that stands up as that of a wren does."""
    m = craft(512, 461, False)
    b = Body(m, [(-1.85, 0.05, 0.17, 0.15, 0.15), (-1.1, 0.06, 0.32, 0.28, 0.26), (-0.1, 0.06, 0.36, 0.32, 0.30, 2.2), (0.9, 0.02, 0.27, 0.24, 0.24), (1.7, -0.02, 0.13, 0.12, 0.12), (2.1, -0.03, 0.02, 0.02, 0.02)], 16)
    b.skin("enamel", sub=0, whole=True)
    b.skin("team", 0.95, 1.7, out=0.012, sub=0)
    a.bubble(m, [(-0.30, 0.32, 0.12, 0.06, 0.1), (0.15, 0.30, 0.22, 0.24, 0.1), (0.65, 0.20, 0.20, 0.20, 0.1), (1.15, 0.10, 0.05, 0.04, 0.05)], "canopy", (0.2,), (90,), 12, 0.02, rim=False)
    b.hoops((-0.9, 0.85), -20, 200, 0.02)
    a.nozzle(m, 0, 0.05, -2.10, 0.16, 0.34, 10, "heated", "blueglow")
    for _ in m.both("wing"):
        w = Wing(m, [([0.24, 0.04, -0.25], [0.24, 0.04, -1.45], 0.07), ([1.05, 0.05, 0.25], [1.05, 0.05, -0.55], 0.045), ([1.52, 0.06, 0.62], [1.52, 0.06, 0.12], 0.02)])
        w.skin("team", few=True, low="enamel")
        w.slab(0.05, 1.9, 0.0, 0.10, 0.01, "enamel")
        f = Wing(m, [([0.13, 0.18, -1.05], [0.13, 0.18, -1.80], 0.035), ([0.46, 0.92, -1.55], [0.46, 0.92, -2.02], 0.015)])
        f.skin("team", few=True)
        c = Wing(m, [([0.20, 0.06, 1.15], [0.20, 0.06, 0.78], 0.03), ([0.64, 0.08, 1.12], [0.64, 0.08, 0.92], 0.012)])
        c.skin("enamel", few=True)
        with m.only(0, 2):
            m.box([0.36, 0.02, -0.55], [0.18, 0.28, 0.95], "enamel", bevel=0.04, bottom=True)
            m.box([0.37, 0.02, -0.06], [0.13, 0.22, 0.04], "black", bottom=True)
        a.missile(m, 0.82, -0.10, 0.85, 1.25, 0.065, "gun", "amber", last=2, sides=8)
        with m.only(0, 1):
            a.wheel(m, 0.36, -0.40, -0.5, 0.09, 0.07)
    a.tips(m, 1.54, 0.06, 0.38, 0.06, 0.16)
    return m


def fledgling():
    """One of the young of the great bird: gold and turquoise, all wing and beak, with one jewel on its breast."""
    m = craft(512, 621, False)
    b = Body(m, [(-0.72, 0.05, 0.05, 0.05, 0.05), (-0.30, 0.03, 0.20, 0.17, 0.17), (0.15, 0.03, 0.22, 0.20, 0.20), (0.45, 0.08, 0.16, 0.16, 0.16), (0.66, 0.12, 0.17, 0.16, 0.15), (0.80, 0.11, 0.09, 0.08, 0.08)], 14)
    b.skin("polished", sub=0, whole=True)
    b.skin("turquoise", 0.40, 0.76, 0, 180, 0.012, sub=0)
    b.band(0.36, 0.06, 0.018, "gilt")
    a.lathe_z(m, 0, 0.10, 0.78, [(0, 0.075), (0.28, 0.0)], "ivory", 7)
    with m.only(0, 3):
        m.lathe([0, b.top(0.05) - 0.02, 0.05], [(0.10, 0), (0.0, 0.07)], "jewelglow", 7)
    for i in range(3):    # a small crown
        with m.only(0, 2):
            m.tube([0, 0.26, 0.62], [(i - 1) * 0.10, 0.46, 0.38], 0.022, "gilt", 4)
            m.lathe([(i - 1) * 0.10, 0.44, 0.38], [(0.0, 0), (0.035, 0.03), (0.0, 0.09)], "jewelglow", 5)
    for i in range(5):
        v = (i - 2) * 0.30
        a.feather(m, [0, 0.06 + 0.006 * (i % 2), -0.55], [0.72 * np.sin(v), 0.06, -0.55 - 0.72 * np.cos(v)], 0.20, paint="team", thick=0.02, edge="gilt")
    with twins(m, {4: 6, 5: 7}):
        for _ in m.both("wing"):
            m.disc(b.at(0.68, 18, 0.01), b.normal(0.68, 18), 0.045, "jewelglow", 7)
            with part(m, 4):
                w = Wing(m, [([0.14, 0.10, 0.42], [0.14, 0.10, 0.04], 0.05), ([0.75, 0.16, 0.50], [0.75, 0.16, 0.16], 0.035)])
                w.skin("polished", few=True, tip=False)
                for i in range(4):
                    t = (i + 0.5) / 4
                    a.feather(m, [0.16 + 0.60 * t, 0.10 + 0.05 * t, 0.12], [0.20 + 0.66 * t, 0.08 + 0.05 * t, -0.42 - 0.08 * t], 0.21, paint="team", thick=0.018, edge="gilt")
                with m.only(0, 2):
                    m.box([0.45, 0.165, 0.10], [0.58, 0.02, 0.16], "turquoise")
            with part(m, 5):
                w = Wing(m, [([0.73, 0.16, 0.50], [0.73, 0.16, 0.16], 0.035), ([1.20, 0.15, 0.30], [1.20, 0.15, 0.10], 0.018)])
                w.skin("polished", few=True)
                for i in range(4):
                    t = i / 3
                    p = np.array([0.80 + 0.38 * t, 0.155, 0.16 + 0.03 * t])
                    v = 0.15 + 1.15 * t
                    a.feather(m, p, p + np.array([np.sin(v), -0.02, -np.cos(v)]) * (0.66 - 0.22 * t), 0.20, paint="team", thick=0.018, edge="gilt")
    return m


FLYING = {"sky-carrier": sky_carrier, "simurgh": simurgh, "solar-ibis": solar_ibis, "ghost": ghost, "blizzard": blizzard, "arrow": arrow, "swallow": swallow, "night-owl": night_owl, "lammergeier": lammergeier, "stork": stork,
          "dragon-kite": dragon_kite, "dragon-link": dragon_link, "night-crane": night_crane, "wren": (wren, 3), "fledgling": (fledgling, 4)}
MODELS = {}
for _name, _make in FLYING.items():
    _make = _make if isinstance(_make, tuple) else (_make,)
    _make[0].ground = False
    MODELS[_name] = (_make[0], "units", *_make[1:])
