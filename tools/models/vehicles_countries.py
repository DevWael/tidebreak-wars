"""Paints that others use. The Clay Guard is in tools/soldiers. The vehicles and buildings of the countries are in tools/blender/models."""
import numpy as np

import shapes
from make_models import noise
from shapes import Finish, Fine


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
