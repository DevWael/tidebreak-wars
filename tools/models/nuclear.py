"""The missile silo and its missile."""
import numpy as np

import parts
from parts import ring
from shapes import Fine


def nose(m, high, first=0):
    """The upper stage of the missile: a ring, a white cone with a red band, and a red point. high: where its tail would stand."""
    m.lathe([0, high, 0], [(1.18, 7.4), (1.18, 7.9), (1.0, 8.5), (1.0, 11.4), (0.98, 12.0), (0.88, 12.8), (0.74, 13.4), (0.45, 14.0), (0.14, 14.33), (0, 14.4)][first:],
            ["dark", "missile", "missile", "red", "missile", "missile", "red", "red", "red"][first:], 18)


def silo():
    """A deep shaft with rings of light, the nose of the missile in it, and two thick doors that slide apart on rails."""
    m = Fine(2048, 1)
    # The ground lies at 0 and hides what is below, so the shaft stands 2.6 m above it, and gets narrower to look deeper.
    corners = ring(8, 8.65, np.pi / 8)
    middles = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for a, b in zip(corners, corners[1:] + corners[:1])]
    rim = np.array([p for pair in zip(corners, middles) for p in pair])
    edge = lambda k, y: np.insert(rim * k, 1, y, 1)
    m.sheet([edge(1, 0), edge(0.985, 0.62), edge(0.977, 0.7), [[x, 0.7, z] for x, z in ring(16, 5.7, np.pi / 8)]], "concrete", True, 30, coarse=([0, 2, 3], range(17)))
    top = 2.6
    m.lathe([0, 0, 0], [(5.75, 0.7), (5.55, 1.5), (5.0, top)], "concrete", 24)
    m.lathe([0, 0, 0], [(5.0, top), (3.35, top)], "hazard", 24)
    m.lathe([0, 0, 0], [(3.35, top), (3.35, 2.05)], "steel", 24)
    m.lathe([0, 0, 0], [(3.35, 2.05), (3.0, 2.05)], "yellow", 24)
    m.lathe([0, 0, 0], [(3.0, 2.05), (3.0, 1.5)], "steel", 24)
    m.lathe([0, 0, 0], [(3.0, 1.5), (2.65, 1.5)], "black", 24)
    m.lathe([0, 0, 0], [(2.65, 1.5), (2.65, 0.85)], "dark", 24)
    m.lathe([0, 0, 0], [(2.65, 0.85), (2.25, 0.85)], "black", 24)
    m.lathe([0, 0, 0], [(2.25, 0.85), (2.25, 0.10)], "dark", 24)
    m.lathe([0, 0, 0], [(2.25, 0.10), (0.6, 0.10)], "black", 12)
    # The missile rises from here: until then its point waits in the same place.
    with m.only(0, 2):
        nose(m, -12.3, 4)
    with m.only(3):
        m.lathe([0, 0, 0], [(0.88, 0.5), (0.45, 1.6), (0, 2.1)], ["missile", "red"], 12)
    with m.only(0, 2):
        for n in range(4):
            m.place(0, 0, 0, n * np.pi / 2 + np.pi / 4)
            with m.same("clamp"):
                m.box([0, 0.78, 1.72], [0.34, 0.22, 1.2], "yellow", bottom=True, bevel=0.03)
                m.box([0, 0.78, 1.06], [0.75, 0.42, 0.18], "gun", bottom=True, bevel=0.03)
        for n in range(8):
            m.place(0, 0, 0, n * np.pi / 4)
            with m.same("shaft lamp"):
                m.box([0, 1.80, 2.97], [0.62, 0.14, 0.10], "white_lamp", bottom=True)
            with m.only(0), m.same("rib"):
                m.box([0.72, 2.32, 3.30], [0.16, 0.56, 0.16], "gun")
                m.box([-0.60, 1.18, 2.61], [0.14, 0.62, 0.14], "gun")
        m.place()
    parts.ladder(m, [0, 1.0, -2.55], [0, top, -3.27], 0.5, (1, 0, 0))
    # Rails on each side that carry the open doors, on feet that stand on the platform.
    for side in (-1, 1):
        for z in (-2.3, 2.3):
            with m.same("rail"):
                m.box([side * 6.2, top - 0.17, z], [3.7, 0.30, 0.42], "gun", "steel", bottom=True, bevel=0.03)
                with m.only(0, 2):
                    m.box([side * 7.5, 1.5, z], [0.5, 1.7, 0.6], "concrete", bevel=0.05)
                    m.box([side * 8.0, top + 0.20, z], [0.16, 0.55, 0.6], "yellow", bottom=True, bevel=0.03)
        with m.only(0, 2), m.same("tray"):
            m.box([side * 6.6, 1.1, 0], [2.0, 0.9, 3.4], "pale", "grille", bevel=0.05)
    # The doors: thick plates with a stepped edge, wheels, and a rod each that goes into a cylinder on the platform.
    m.part = 1
    y0, y1 = top + 0.10, top + 0.86
    for way in (-1, 1):
        with m.same("door"):
            half = lambda r, x: [(way * max(x, np.sin(a) * r), way * np.cos(a) * r) for a in np.linspace(0, np.pi, 13)]
            m.slab(half(3.95, 0.02), y0, y1 - 0.26, "steel", "gun", bevel=0.05, bottom=True)
        m.slab(half(3.72, 0.02), y1 - 0.26, y1, "pale", "trefoil", bevel=0.05)
        with m.same("door parts"):
            m.box([way * 0.03, y0 + 0.32, 0], [0.03, 0.46, 7.2], "hazard", bottom=True)
            for z in (-2.9, 2.9):
                m.box([way * 1.35, y1 + 0.09, z], [1.8, 0.24, 0.55], "team", bevel=0.05)
            m.box([way * 3.05, y1 + 0.09, 0], [0.55, 0.24, 2.9], "team", bevel=0.05)
            with m.only(0):
                for a in np.linspace(0.25, np.pi - 0.25, 7):
                    m.lathe([way * np.sin(a) * 3.48, y1, way * np.cos(a) * 3.48], [(0.13, 0), (0.10, 0.09)], "gun", 6, cap="gun")
        with m.only(0, 2), m.same("rod"):
            z = way * 4.05
            m.box([way * 0.75, y0 + 0.30, z - way * 0.12], [0.75, 0.46, 0.62], "yellow", bottom=True, bevel=0.05)
            m.tube([way * 1.0, y0 + 0.30, z], [way * 4.28, y0 + 0.30, z], 0.13, "steel", 8)
    m.part = 0
    for way in (-1, 1):
        z = way * 4.05
        with m.only(0, 2), m.same("cylinder"):
            m.tube([way * 4.25, y0 + 0.30, z], [way * 7.9, y0 + 0.30, z], 0.27, "yellow", 12)
            m.tube([way * 4.2, y0 + 0.30, z], [way * 4.5, y0 + 0.30, z], 0.34, "gun", 12)
            for x in (4.9, 7.0):
                m.box([way * x, 1.65, z], [0.5, 1.95, 0.75], "concrete", bevel=0.05, taper=(1, 0.8))
        # Its pump, with pipes.
        m.place(way * 4.9, 0.7, way * 5.6, np.arctan2(way, way))
        with m.only(0, 2), m.same("pump"):
            m.box([0, 0.55, 0], [2.2, 1.1, 1.3], "enamel", "grille", bevel=0.05)
            m.box([0, 1.16, -0.45], [2.0, 0.14, 0.3], "team", bevel=0.03)
            with m.only(0):
                for x in (-0.6, 0.6):
                    m.hose([[x, 0.5, -0.6], [x, 0.9, -1.0], [x, 1.7, -1.05], [x, 2.1, -0.95]], 0.07, "gun", 6)
        m.place()
    # Openings in front and behind for the fire of the engine.
    for angle in (0, np.pi):
        m.place(0, 0.7, 0, angle)
        with m.same("flue"):
            m.box([0, 0.55, 6.75], [4.2, 1.1, 1.7], "concrete", "concrete", bevel=0.06, taper=(0.95, 0.85))
            m.box([0, 1.12, 6.75], [3.5, 0.12, 1.05], "gun", "grille", bevel=0.03)
            with m.only(0, 2):
                for x in (-1.95, 1.95):
                    m.box([x, 1.15, 6.75], [0.25, 0.12, 1.4], "hazard")
    # The bunker of the crew: low, thick, half round, with slits that watch the doors and a passage to the shaft.
    m.place(-4.75, 0.7, 4.75, -np.pi / 4)
    m.box([0, 0.75, 0], [4.6, 1.5, 2.6], "concrete", bevel=0.10, taper=(0.94, 0.90))
    m.box([0, 1.72, 0], [4.0, 0.5, 2.0], "glass")
    m.box([0, 2.12, 0], [4.7, 0.36, 2.7], "enamel", "team", bevel=0.08, bottom=True)
    with m.only(0, 2):
        for x in (-1.9, -0.65, 0.65, 1.9):
            m.box([x, 1.72, 0], [0.22, 0.5, 2.15], "concrete")
        m.box([0, 0.7, -1.5], [1.6, 1.4, 1.2], "concrete", bevel=0.06)
        m.box([1.1, 0.65, 1.28], [0.9, 1.3, 0.16], "gun", bevel=0.03)
        m.box([-1.2, 2.45, -0.2], [0.9, 0.34, 0.9], "pale", "grille", bevel=0.04)
        m.tube([1.5, 2.3, -0.5], [1.5, 5.6, -0.5], 0.06, "gun", 6)
        m.lathe([1.5, 5.6, -0.5], [(0.12, 0), (0.12, 0.18), (0, 0.26)], "lamp", 8)
        m.lathe([0.5, 2.3, 0.3], [(0.18, 0), (0.12, 0.35)], "gun", 8)
        m.place(-4.75 + 0.5 * 0.7071 - 0.3 * 0.7071, 3.25, 4.75 + 0.5 * 0.7071 + 0.3 * 0.7071, -0.4, -0.6)
        m.lathe([0, 0, 0], [(0.12, 0), (0.42, 0.10), (0.62, 0.28)], "pale", 14)
        m.lathe([0, 0, 0], [(0.60, 0.28), (0.40, 0.13), (0.02, 0.06)], "shadow", 14)
    m.place()
    with m.only(0):
        for a in (0.35, 1.25, 3.5, 4.4):
            way = np.array([np.sin(a), 0, np.cos(a)])
            parts.ladder(m, way * 5.85 + [0, 0.7, 0], way * 5.05 + [0, 2.65, 0], 0.5, (np.cos(a), 0, -np.sin(a)), 0.28, "steps")
        for x, z in ring(24, 5.2, 0.13):
            with m.same("bolt"):
                m.lathe([x, 2.22, z], [(0.11, 0), (0.09, 0.18)], "gun", 6, cap="gun")
    # Fuel in two tanks opposite, with pipes to the shaft.
    m.place()
    for x, z in ((3.75, -5.75), (5.75, -3.75 - 0.35)):
        with m.same("tank"):
            with m.only(0, 2):
                m.lathe([x, 0.7, z], [(0.98, 0), (0.98, 2.2), (0.75, 2.6), (0.35, 2.78), (0, 2.8)], ["enamel", "team", "team", "team"], 16)
            with m.only(3):
                m.lathe([x, 0.7, z], [(0.98, 0), (0.98, 2.2), (0, 2.75)], ["enamel", "team"], 12)
            with m.only(0, 2):
                m.lathe([x, 0.7, z], [(1.03, 0.55), (1.03, 0.72)], "gun", 16)
                m.lathe([x, 0.7, z], [(1.03, 1.55), (1.03, 1.72)], "gun", 16)
        with m.only(0, 1):
            m.hose([[x * 0.88, 1.1, z * 0.88], [x * 0.80, 1.1, z * 0.80], [x * 0.70, 1.5, z * 0.70]], 0.14, "yellow", 8)
    for x, z in ring(8, 8.1, 0):
        with m.only(0, 2), m.same("post"):
            with m.only(0, 1):
                m.tube([x, 0.7, z], [x, 1.5, z], 0.06, "gun", 5, ends=False)
            m.lathe([x, 1.5, z], [(0.13, 0), (0.13, 0.18), (0, 0.25)], ["lamp", "gun"], 8)
    return m


def missile():
    """It stands on its tail, with its middle axis at 0, and is 14.4 m long."""
    m = Fine(512, 2)
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(0.80, 0), (0.60, 0.35), (0.50, 0.55)], "dark", 16)
        m.lathe([0, 0, 0], [(0.50, 0.55), (0.74, 0.02)], "black", 16)
    m.lathe([0, 0, 0], [(1.02, 0.5), (1.18, 0.75), (1.18, 2.2), (1.18, 2.7), (1.18, 7.4)], ["dark", "missile", "dark", "missile"], 18)
    m.disc([0, 0.5, 0], [0, -1, 0], 1.02, "dark", 16)
    nose(m, 0)
    with m.only(0):
        for y in (2.2, 2.7, 7.4, 7.9):
            m.lathe([0, y, 0], [(1.18, -0.06), (1.22, -0.04), (1.22, 0.04), (1.18, 0.06)], "steel", 18)
    with m.only(0, 2):
        m.box([0, 4.9, 1.16], [0.30, 4.4, 0.16], "steel", bottom=True, bevel=0.03)
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2)
        with m.same("fin"):
            a, b, c, d = [0.07, 0.35, 1.0], [0.07, 0.35, 2.3], [0.07, 1.2, 2.3], [0.07, 3.0, 1.1]
            left = [[-p[0], p[1], p[2]] for p in (a, b, c, d)]
            m.solid([[a, d, c, b], left, [b, c, left[2], left[1]], [c, d, left[3], left[2]], [a, b, left[1], left[0]]], ["red", "red", "steel", "steel", "steel"])
    return m


MODELS = {"missile-silo": (silo, "buildings"), "missile": (missile, "powers")}
