"""Paints and small pieces that other models use. The eight defences that stood here are in tools/blender/models/soviet_defences.py now."""
import numpy as np

from make_models import lines, noise, smooth
from shapes import Finish

PI = np.pi


def mixed(low, high, share):
    share = np.asarray(share)[..., None]
    return np.array(low) * (1 - share) + np.array(high) * share


def warm_copper(s):
    """The wire of the great coil: copper with a golden shine."""
    return mixed((0.60, 0.475, 0.13), (0.80, 0.632, 0.20), noise(s.P, 0.5, 101)), 0.32, 0.5, 0, 0


def ochre(s):
    colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.70, 0.575, 0.13]), s.P.shape).copy())
    return colour, 0.5, 0.1, 0, 0


def caution(s):
    bar = smooth(0.46, 0.52, np.abs(((s.a + s.b) / 0.55) % 1 - 0.5) * 2)
    return Finish.worn(s, np.array([0.70, 0.575, 0.13]) * bar[..., None] + 0.045 * (1 - bar[..., None]), 1.2)[0], 0.6, 0.1, 0, 0


def lit(s):
    """A small window with warm light."""
    bar = np.maximum(np.maximum(lines(s.a, 0.34, 0.05), lines(s.b, 0.40, 0.05)), 1 - smooth(0.03, 0.06, s.edge))
    return np.array([1.0, 0.72, 0.34]) * (1 - bar[..., None]) + 0.08 * bar[..., None], 0.4, 0.0, 0.55 * (1 - bar), 0.01 * bar


def arch(wide, high, y, z, x=0.0, count=6):
    """The outline of an opening with a round top, seen from its front."""
    r = wide / 2
    return [[x - r, y, z], [x + r, y, z]] + [[x + r * np.cos(t), y + high - r + r * np.sin(t), z] for t in np.linspace(0, PI, count + 1)]


def arched(m, wide, high, y, z, pane, frame, thick=0.14, deep=0.16, name="arched"):
    """A window or a niche with a frame that stands out of the wall. The middle of the wall lies at z."""
    with m.same(name):
        inner, outer = arch(wide, high, y, z), arch(wide + 2 * thick, high + 2 * thick, y - thick, z)
        with m.only(0, 1):
            m.face(inner, pane)
        with m.only(2, 3):      # flat, and in front of the wall
            m.face([[p[0], p[1], z + deep * 0.8] for p in [arch(wide + 2 * thick + 0.16, high + 2 * thick + 0.16, y - thick - 0.08, z)[n] for n in (0, 1, 3, 5, 7)]], frame)
            m.face([[-wide / 2, y, z + deep], [wide / 2, y, z + deep], [wide / 2 * 0.9, y + high * 0.88, z + deep], [-wide / 2 * 0.9, y + high * 0.88, z + deep]], pane)
        with m.only(0, 1):
            close = lambda points, d: [[p[0], p[1], p[2] + d] for p in points + points[:1]]
            m.sheet([close(outer, -deep * 0.3), close(outer, deep), close(inner, deep), close(inner, -0.01)], frame, False, 30, coarse=(range(4), range(len(inner) + 1)))


def barrel(m, x, y, z, material="red", radius=0.34, high=0.98, name="drum"):
    """An oil drum that stands."""
    with m.same(name + material), m.only(0, 2):
        with m.only(0):
            m.lathe([x, y, z], [(radius, 0), (radius, high * 0.32), (radius * 1.06, high * 0.34), (radius, high * 0.37), (radius, high * 0.65), (radius * 1.06, high * 0.67), (radius, high * 0.70), (radius, high), (radius * 0.9, high), (radius * 0.9, high * 0.97)], material, 14, cap="gun")
        with m.only(1, 2):
            m.lathe([x, y, z], [(radius, 0), (radius, high)], material, 10, cap="gun")
    with m.only(3), m.same(name + material + " far"):
        m.lathe([x, y, z], [(radius, 0), (radius, high)], material, 5, cap="gun")


MODELS = {}    # other models still use the paints and pieces from here
