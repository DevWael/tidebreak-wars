"""The special units of the countries."""
import numpy as np



def pane(m, corners, material, left=0.08, right=0.08, low=0.15, high=0.12, out=0.012):
    """A window on a flat wall. corners: of the wall, against the clock from outside, from its lower left. The rest: how much wall stays around it."""
    a, b, c, d = np.asarray(corners, float)
    normal = np.cross(b - a, d - a)
    at = lambda u, v: (a * (1 - u) + b * u) * (1 - v) + (d * (1 - u) + c * u) * v + normal / np.linalg.norm(normal) * out
    m.face([at(left, low), at(1 - right, low), at(1 - right, 1 - high), at(left, 1 - high)], material)


MODELS = {}    # Furnace, Sea Tigers and Crossing Rig are in tools/blender/models/soviet_countries.py now; other models still use the pieces from here
