"""The Clay Guard, and the small gun that the Workshop Walker puts up. The vehicles of the countries are in tools/blender/models/{nato,soviet}_countries.py."""
import numpy as np

import shapes
from make_models import noise
from shapes import Finish, Fine
from vehicles import ball, barrel, leg


def clay(s):
    """Fired clay with traces of old paint in the grooves."""
    return np.array([0.50, 0.33, 0.215]) * (0.68 + 0.5 * noise(s.P, 0.35, 61))[..., None] * (0.6 + 0.4 * np.clip(s.edge / 0.05, 0, 1))[..., None], 0.9, 0.0, 0, 0.01 * noise(s.P, 0.05, 62)


def gold(s):
    return np.array([0.62, 0.43, 0.13]) * (0.75 + 0.4 * noise(s.P, 0.2, 63))[..., None], 0.32, 0.9, 0, 0


def facets(s):
    """Mirror work: small pieces of mirror in triangles, each a little different."""
    size = 0.26
    x, y = s.a / size, s.b / size
    cell = np.floor(x) * 13.7 + np.floor(y) * 7.3 + ((x % 1) + (y % 1) > 1) * 3.1
    shine = (np.sin(cell * 12.9898) * 43758.5) % 1
    line = np.minimum(np.minimum(np.abs((x + 0.5) % 1 - 0.5), np.abs((y + 0.5) % 1 - 0.5)), np.abs((x + y + 0.5) % 1 - 0.5) * 0.7)
    seam = np.clip(line / 0.05, 0, 1)
    return (np.array([0.55, 0.70, 0.78]) * (0.35 + 0.9 * shine)[..., None]) * (0.25 + 0.75 * seam)[..., None], 0.10, 0.95, 0.10 * (shine > 0.86) * seam, 0


def frostwork(s):
    """Ice that has grown on iron."""
    grow = noise(s.P, 0.4, 64)
    return np.array([0.62, 0.82, 0.92]) * (0.65 + 0.5 * grow)[..., None], 0.25, 0.1, 0.10 * grow, 0.02 * grow


for _paint in (clay, gold, facets, frostwork):
    setattr(Finish, _paint.__name__, staticmethod(_paint))


def clay_guard():
    """China: a walking robot of fired clay, broad and square, with plates of armour, a knot of hair and a heavy crossbow."""
    m = Fine(1024, 117)
    for flip, first in zip(m.both("leg"), (4, 6)):
        m.part = first
        ball(m, [0.20, 0.92, 0], 0.14, "clay", 10)
        m.tube([0.20, 0.92, 0], [0.21, 0.50, 0.02], 0.145, "clay", 9, thin=0.12)
        m.part = first + 1
        m.tube([0.21, 0.52, 0.02], [0.21, 0.10, 0], 0.115, "clay", 9, thin=0.13)
        m.box([0.21, 0.30, 0.10], [0.17, 0.30, 0.08], "team", bottom=True, bevel=0.015)
        m.box([0.21, 0.055, 0.06], [0.23, 0.11, 0.40], "clay", bottom=True, bevel=0.03)
    m.part = 0
    # A skirt of plates, the chest, and shoulders.
    m.lathe([0, 0.72, 0], [(0.43, 0), (0.33, 0.36)], "clay", 14, cap="clay")
    m.box([0, 1.32, 0], [0.66, 0.60, 0.42], "clay", bottom=True, bevel=0.06, taper=(1.12, 1.0))
    for row in range(4):
        with m.only(0, 2):
            for col in range(4):
                m.box([-0.225 + col * 0.15, 1.12 + row * 0.135, 0.225], [0.13, 0.12, 0.03], "team" if row in (1, 2) else "gold", bottom=True)
    for side in m.both("arm"):
        m.box([0.47, 1.52, 0], [0.26, 0.24, 0.36], "team", bottom=True, bevel=0.05)
        m.tube([0.47, 1.44, 0.02], [0.50, 1.10, 0.10], 0.095, "clay", 8)
        m.tube([0.50, 1.12, 0.08], [0.26, 1.10, 0.52], 0.085, "clay", 8)
    m.tube([0, 1.62, 0], [0, 1.74, 0], 0.12, "clay", 10)
    ball(m, [0, 1.88, 0.01], 0.185, "clay", 12)
    m.box([0, 1.90, 0.165], [0.22, 0.045, 0.05], "hot", bottom=True)     # its eyes glow
    m.lathe([0.06, 2.02, -0.03], [(0.11, 0), (0.13, 0.08), (0.07, 0.17), (0.0, 0.2)], "dark", 8)
    m.box([0, 1.35, -0.28], [0.44, 0.44, 0.16], "gun", bottom=True, bevel=0.03)
    m.disc([0, 1.35, -0.365], [0, 0, -1], 0.12, "hot", 10)
    # The crossbow.
    m.box([0, 1.12, 0.72], [0.10, 0.12, 1.0], "wood", bottom=True, bevel=0.015)
    m.hose([[-0.62, 1.14, 0.80], [-0.35, 1.14, 1.08], [0, 1.14, 1.16], [0.35, 1.14, 1.08], [0.62, 1.14, 0.80]], 0.042, "gold", 6)
    with m.only(0, 2):
        m.hose([[-0.62, 1.14, 0.80], [0, 1.17, 0.42], [0.62, 1.14, 0.80]], 0.012, "pale", 4)
    m.tube([0, 1.20, 0.5], [0, 1.20, 1.35], 0.025, "blue_glow", 5)
    return m


def field_turret():
    """A small gun on three legs with a shield, a box of shells and a lamp: a machine has put it up in a hurry."""
    m = Fine(512, 121)
    for t in (0, 2 * np.pi / 3, 4 * np.pi / 3):
        with m.same("leg"):
            m.tube([0, 0.95, 0], [1.55 * np.sin(t), 0.08, 1.55 * np.cos(t)], 0.13, "enamel", 7, thin=0.09)
            m.lathe([1.55 * np.sin(t), 0, 1.55 * np.cos(t)], [(0.32, 0), (0.24, 0.12)], "gun", 8, cap="gun")
    m.box([0.95, 0.30, -0.9], [0.8, 0.6, 0.55], "hazard", bevel=0.03)
    m.lathe([0, 0.85, 0], [(0.42, 0), (0.42, 0.32), (0.3, 0.4)], "gun", 12, cap="gun")
    m.part = 1
    m.box([0, 1.62, -0.1], [0.85, 0.75, 1.1], "enamel", bottom=True, bevel=0.05)
    for _ in m.both("shield"):
        m.solid([[[0.18, 1.15, 0.72], [1.10, 1.2, 0.45], [1.05, 2.15, 0.38], [0.18, 2.3, 0.62]], [[0.18, 2.3, 0.56], [1.05, 2.15, 0.32], [1.10, 1.2, 0.39], [0.18, 1.15, 0.66]]], "team")
    m.lathe([0.25, 2.0, -0.35], [(0.12, 0), (0.12, 0.2)], "hot", 8, cap="hot")
    m.part = 2
    barrel(m, 1.68, 0.4, 2.7, 0.075)
    m.part = 0
    return m


MODELS = {"clay-guard": (clay_guard, "units"), "field-turret": (field_turret, "buildings")}
