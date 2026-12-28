"""Everything heavy on wheels: the trucks of the countries, the pickup, the jammer and the laser. They share chassis and small parts, never a cab."""
import numpy as np

import model_parts as parts


# ---- What they share. Sides are written for x > 0, inside "with m.both(...)" ----

def arc(z, y, radius, start, end, count=6):
    """Points (z, y) on a circle seen from the side. 0 is on top, positive angles are to the front."""
    return [(z + radius * np.sin(t), y + radius * np.cos(t)) for t in np.linspace(start, end, count + 1)]


def prism(m, side, material, bevel=0.04):
    """A body as wide as given at each corner of its side view: [(z, y, half its width), ...], front below, back below, back above, front above."""
    right, left = [[w, y, z] for z, y, w in side], [[-w, y, z] for z, y, w in side]
    count = len(side)
    m.solid([right, left[::-1]] + [[left[(n + 1) % count], right[(n + 1) % count], right[n], left[n]] for n in range(count)], material, bevel)


def drum(m, x, y, profile, material, sides=16, front=None, back=None):
    """A round body that lies along z: [(z, radius), ...] from the back to the front, and into it again for a hole. material: one, or one for each piece."""
    circle = lambda z, r: [[x + r * np.cos(t), y + r * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
    paints = [material] * (len(profile) - 1) if isinstance(material, str) else material
    start = 0
    for n in range(1, len(profile)):
        if n == len(profile) - 1 or paints[n] != paints[start]:
            m.sheet([circle(z, max(r, 1e-4)) for z, r in profile[start:n + 1]], paints[start], True, 35)
            start = n
    if front:
        m.disc([x, y, profile[-1][0]], [0, 0, 1], profile[-1][1], front, sides)
    if back:
        m.disc([x, y, profile[0][0]], [0, 0, -1], profile[0][1], back, sides)


def flank(m, front, back, low, high, wide, arches, material, belly=0.5, well=0.30):
    """
    The side of a body with openings for its wheels. wide: how far out it is below, at its belly and on top. arches: [(z, y, radius), ...] from
    the front to the back. high: a height, or (at the front, at the back). belly: how high the widest place is, from 0 to 1.
    """
    path, kept = [(front, low)], [0]
    for z, y, radius in arches:
        reach = np.arccos((low - y) / radius)
        kept += [len(path) + n for n in (0, 2, 4, 6)]
        path += arc(z, y, radius, reach, -reach)
    path.append((back, low))
    kept.append(len(path) - 1)
    top = np.interp([z for z, _ in path], [back, front], high[::-1] if isinstance(high, tuple) else (high, high))
    middle = [max(y + 0.04, low + (t - low) * belly) for (_, y), t in zip(path, top)]
    m.sheet([[[wide[0], y, z] for z, y in path], [[wide[1], y, z] for (z, _), y in zip(path, middle)], [[wide[2], y, z] for (z, _), y in zip(path, top)]], material, crease=50, coarse=([0, 1, 2], kept))
    with m.only(0, 1):
        m.sheet([[[wide[0] - well, y, z] for z, y in path], [[wide[0], y, z] for z, y in path]], "dark", crease=50)


def outside_mirror(m, x, y, z):
    """On a bracket at the corner of a cab."""
    with m.only(0, 1), m.same("mirror"):
        m.hose([[x - 0.14, y + 0.34, z - 0.06], [x + 0.08, y + 0.32, z], [x + 0.08, y - 0.08, z], [x - 0.12, y - 0.12, z - 0.06]], 0.016, "gun", 4)
        m.box([x + 0.10, y + 0.12, z], [0.17, 0.32, 0.06], "gun", bottom=True, bevel=0.015)


def steps(m, x, high, z, wide=0.5, count=2):
    """Under a door. high: the height of the lowest and the highest one."""
    with m.only(0, 1), m.same("steps"):
        for y in np.linspace(*high, count):
            m.box([x, y, z], [0.20, 0.035, wide], "steel", bottom=True)
        for d in (-0.46, 0.46):
            m.box([x - 0.02, sum(high) / 2 + 0.06, z + d * wide], [0.05, high[1] - high[0] + 0.14, 0.03], "gun", bottom=True)


def stack(m, x, y, z, high, radius=0.09, material="rust", name="stack"):
    """An exhaust that stands up, with a shield full of holes and a bent end."""
    with m.only(0, 2), m.same(name):
        m.hose([[x, y, z], [x, y + high - 0.16, z], [x, y + high - 0.04, z - 0.05], [x, y + high, z - 0.18]], radius, material, 8)
        m.disc([x, y + high, z - 0.18], [0, 0.3, -1], radius, "black", 8)
        m.tube([x, y + high * 0.15, z], [x, y + high * 0.72, z], radius * 1.55, "gun", 10)


def ram(m, a, b, radius=0.10, name="ram"):
    """A hydraulic cylinder: its bright rod comes out at b."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    with m.only(3):
        m.tube(a, b, radius, "gun", 4, False, ends=False)
    with m.only(0, 2), m.same(name):
        m.tube(a, a + (b - a) * 0.58, radius, "gun", 10)
        m.tube(a + (b - a) * 0.55, b, radius * 0.6, "steel", 8, ends=False)
        with m.only(0, 1):
            m.tube(a + (b - a) * 0.54, a + (b - a) * 0.60, radius * 1.2, "gun", 10)


# ---- The trucks ----

MODELS = {}    # the trucks themselves are in tools/blender/models now; other models still use the pieces from here
