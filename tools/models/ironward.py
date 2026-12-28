"""Buildings of the Soviet Union that are made here: brick, iron and rivets. Red paint on them takes the colour of the side."""
import numpy as np

from make_models import lattice, noise, smooth
from shapes import Finish


def brick(s):
    """Courses of brown brick, each set off against the one below, with soot."""
    row = np.floor(s.b / 0.19)
    a = s.a + (row % 2) * 0.23
    joint = np.maximum(np.abs(a / 0.46 % 1 - 0.5) > 0.465, np.abs(s.b / 0.19 % 1 - 0.5) > 0.42)
    tone = lattice(np.stack([np.floor(a / 0.46), row, row * 0 + round(s.wide * 7)], -1), 83)
    colour = np.array([0.315, 0.252, 0.212]) * (0.62 + 0.75 * tone)[..., None] * (0.8 + 0.4 * noise(s.P, 1.4, 84))[..., None]
    colour = np.where(joint[..., None], np.array([0.19, 0.175, 0.16]), colour)
    foot = 0.75 + 0.25 * smooth(0.0, 1.0, s.b)
    return colour * foot[..., None], 0.93, 0.0, 0, -0.018 * joint


def iron(s, base=(0.135, 0.130, 0.128)):
    """Dark plates with a row of rivets along each edge."""
    colour, _, _, glow, bump = Finish.gun(s, base)
    side = np.minimum(np.abs(s.b), np.abs(s.high - s.b))
    rivet = (np.hypot((s.a + 0.14) % 0.28 - 0.14, side - 0.11) < 0.045) * (s.high > 0.35)
    rust = smooth(0.58, 0.82, noise(s.P, 0.7, 86)) * 0.45
    colour = colour * (1 - rust[..., None]) + np.array([0.20, 0.155, 0.11]) * rust[..., None]
    return colour * (1 + 0.9 * rivet)[..., None], 0.6, 0.45, glow, bump + 0.02 * rivet


def bronze(s):
    """Yellow metal, not so red that it would take the side's colour."""
    return Finish.gun(s, (0.37, 0.305, 0.13))


def brine(s):
    """Burning brine: amber, so that the side's colour does not change it."""
    fire = noise(s.P, 0.7, 88)
    return np.array([1.0, 0.80, 0.26]) * (0.35 + 0.8 * fire)[..., None], 0.7, 0.0, 0.10 + 0.40 * fire, 0


Finish.brick, Finish.iron, Finish.bronze, Finish.brine = map(staticmethod, (brick, iron, bronze, brine))


def flange(m, centre, way, radius):
    """A thick ring with bolts where two pipes meet."""
    centre, way = np.asarray(centre, float), np.asarray(way, float)
    with m.only(0, 2), m.same(f"flange {radius}"):
        m.tube(centre - way * 0.09, centre + way * 0.09, radius * 1.35, "gun", 12)


MODELS = {}    # the extractor itself is in tools/blender/models/soviet.py now; other models still use these paints
