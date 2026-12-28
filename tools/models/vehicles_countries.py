"""The small gun that the Workshop Walker puts up, and paints that others use. The Clay Guard is in tools/soldiers. The vehicles of the countries are in tools/blender/models/{nato,soviet}_countries.py."""
import numpy as np

import shapes
from make_models import noise
from shapes import Finish, Fine
from vehicles import ball, barrel, leg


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


for _paint in (gold, facets, frostwork):
    setattr(Finish, _paint.__name__, staticmethod(_paint))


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


MODELS = {"field-turret": (field_turret, "buildings")}
