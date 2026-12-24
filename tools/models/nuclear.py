"""The missile silo and its missile."""
import numpy as np

from make_models import Model


def ring(sides, radius, start=0.0):
    return [(np.sin(a) * radius, np.cos(a) * radius) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False) + start]


def silo():
    m = Model(1024)
    # The ground lies at 0, so the shaft is not deep. It is black, and nobody sees the bottom.
    corners = ring(8, 8.65, np.pi / 8)
    middles = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for a, b in zip(corners, corners[1:] + corners[:1])]
    rim, collar = [p for pair in zip(corners, middles) for p in pair], ring(16, 5.3, np.pi / 8)
    for n in range(16):
        (a, b), (c, d) = (rim[n], rim[(n + 1) % 16]), (collar[n], collar[(n + 1) % 16])
        m.face([[a[0], 0, a[1]], [b[0], 0, b[1]], [b[0] * 0.98, 0.7, b[1] * 0.98], [a[0] * 0.98, 0.7, a[1] * 0.98]], "concrete")
        m.face([[a[0] * 0.98, 0.7, a[1] * 0.98], [b[0] * 0.98, 0.7, b[1] * 0.98], [d[0], 0.7, d[1]], [c[0], 0.7, c[1]]], "concrete")
    # The collar around the shaft, striped where nobody should stand.
    m.lathe([0, 0, 0], [(5.3, 0.7), (4.9, 1.9)], "concrete", 16, smooth=False)
    for a, b in zip(ring(16, 4.9), ring(16, 4.9)[1:] + ring(16, 4.9)[:1]):
        inner = 3.3 / 4.9
        m.face([[a[0], 1.9, a[1]], [b[0], 1.9, b[1]], [b[0] * inner, 1.9, b[1] * inner], [a[0] * inner, 1.9, a[1] * inner]], "hazard")
    # The shaft, looked at from above: its inside faces the middle.
    inside = ring(16, 3.3)
    for a, b in zip(inside, inside[1:] + inside[:1]):
        m.face([[b[0], 0.1, b[1]], [a[0], 0.1, a[1]], [a[0], 1.9, a[1]], [b[0], 1.9, b[1]]], "dark")
    m.face([[x, 0.1, z] for x, z in inside], "black")
    # Two half doors that slide apart.
    m.part = 1
    for way in (-1, 1):
        half = [((np.sin(a) * 3.7 + 0.03) * way, np.cos(a) * 3.7 * way) for a in np.linspace(0, np.pi, 9)]
        m.slab(half, 1.95, 2.55, "steel", "trefoil")
        for z in (-2.75, 2.75):
            m.box([way * 1.5, 2.66, z], [1.9, 0.22, 0.5], "team")
    m.part = 0
    for z in (-3.6, 3.6):
        m.box([0, 2.0, z * 1.05], [15.4, 0.35, 0.5], "dark")      # the rails of the doors
    # Openings for the fire of the engine.
    for x, z, angle in ((0, 6.6, 0), (0, -6.6, np.pi)):
        m.place(x, 0, z, angle)
        m.box([0, 1.25, 0], [4.4, 1.1, 1.7], "concrete", "grille", taper=(0.94, 0.8))
    # The bunker of the crew.
    m.place(-6.0, 0.7, 4.6, 0.6)
    m.box([0, 1.35, 0], [3.6, 2.7, 3.0], "enamel", "team", taper=(0.88, 0.88))
    m.box([0, 1.75, 1.36], [2.3, 0.6, 0.2], "window", taper=(1, 1))
    m.fine = 1
    m.box([0.9, 2.95, -0.5], [0.8, 0.5, 0.8], "steel", "grille")
    m.tube([-1.0, 2.7, -0.8], [-1.0, 6.4, -0.8], 0.06, "steel", 6)
    m.box([-1.0, 6.5, -0.8], [0.22, 0.22, 0.22], "lamp")
    m.fine = 0
    # Fuel, and the pipes to the shaft.
    m.place()
    for x, z in ((5.7, 4.6), (6.6, 2.5)):
        m.lathe([x, 0.7, z], [(0.95, 0), (0.95, 2.9), (0.6, 3.35), (0, 3.5)], ["enamel", "team", "team"], 12)
        m.fine = 1
        m.pipe([[x, 1.3, z], [x * 0.78, 1.3, z * 0.78]], 0.14, "yellow", 6)
        m.fine = 0
    m.place(6.0, 0.7, -4.7, -0.7)
    m.box([0, 0.9, 0], [2.6, 1.8, 2.0], "enamel", "grille")
    m.place()
    # Lamps on posts around it.
    m.fine = 1
    for x, z in ring(8, 8.1, 0):
        m.tube([x, 0.6, z], [x, 2.2, z], 0.07, "steel", 5)
        m.box([x, 2.3, z], [0.26, 0.26, 0.26], "lamp")
    for x in (-3.0, 3.0):
        m.box([x, 1.0, -7.2], [0.5, 0.6, 0.5], "yellow")
    return m


def missile():
    m = Model(512, 2)
    # It stands on its tail, with its middle axis at 0.
    m.lathe([0, 0, 0], [(0.75, 0), (0.62, 0.5)], "dark", 14)
    m.face([[x, 0.02, z] for x, z in ring(14, 0.7)][::-1], "black")
    m.lathe([0, 0, 0], [(1.18, 0.5), (1.18, 2.2), (1.18, 2.7), (1.18, 7.4), (1.18, 7.9), (1.0, 8.6), (1.0, 11.4), (0.78, 12.8), (0.42, 13.9), (0, 14.4)],
            ["missile", "dark", "missile", "dark", "missile", "missile", "red", "dark", "dark"], 18)
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2)
        for flip in (1, -1):
            fin = [[flip * 0.05, 0.4, 1.1], [flip * 0.05, 0.4, 2.3], [flip * 0.05, 1.3, 2.3], [flip * 0.05, 3.0, 1.1]]
            m.face(fin if flip < 0 else fin[::-1], "steel")
    return m


MODELS = {"missile-silo": (silo, "buildings"), "missile": (missile, "powers")}
