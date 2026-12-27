"""The missile silo and its missile."""
import numpy as np

from shapes import Fine


def nose(m, high, first=0):
    """The upper stage of the missile: a ring, a white cone with a red band, and a red point. high: where its tail would stand."""
    m.lathe([0, high, 0], [(1.18, 7.4), (1.18, 7.9), (1.0, 8.5), (1.0, 11.4), (0.98, 12.0), (0.88, 12.8), (0.74, 13.4), (0.45, 14.0), (0.14, 14.33), (0, 14.4)][first:],
            ["dark", "missile", "missile", "red", "missile", "missile", "red", "red", "red"][first:], 18)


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


MODELS = {"missile": (missile, "powers")}
