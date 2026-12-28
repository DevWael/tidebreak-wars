"""
Pieces for the vehicles of the big arsenal. The six that all countries of a union share are in tools/blender/models/{nato,soviet}_vehicles.py;
the ten of the countries are in vehicles_countries.py and use the pieces from here.
"""
import numpy as np

from shapes import Fine
import parts
from trucks import arc, axles, fan, frame, pane, prism, ram, torus, tyre


def barrel(m, y, start, end, thick, muzzle=True, x=0.0, sleeve=True, paint="enamel"):
    """A gun along z. It belongs to the part that is set."""
    m.tube([x, y, start], [x, y, end], thick, "gun", 12, thin=thick * 0.88)
    if sleeve:
        m.tube([x, y, start], [x, y, start + (end - start) * 0.34], thick * 1.7, paint, 12, thin=thick * 1.4)
    if muzzle:
        m.tube([x, y, end - thick * 4.5], [x, y, end + thick * 0.4], thick * 1.55, "gun", 10)
        m.disc([x, y, end + thick * 0.42], [0, 0, 1], thick * 0.8, "black", 8)


def running_gear(m, x, long, count=6, radius=0.38, wide=0.62, top=1.04, ends=0.36, y=0.74, z=0.0):
    """Both tracks of a tank."""
    reach = long / 2 - 0.9
    for side in (-1, 1):
        parts.tracks(m, side * x, [z + reach - n * 2 * reach / (count - 1) for n in range(count)], radius, wide, front=(z + long / 2, y), back=(z - long / 2, y - 0.04), ends=ends, top=top)


def tank_hull(m, wide, front, back, low, deck, paint="enamel", nose=1.5, skirt=True, x=1.5):
    """A belly between the tracks, a hull over them with a slanted front, skirts and an engine deck."""
    m.box([0, low - 0.12, (front + back) / 2 - 0.1], [x * 2 - 0.66, 0.66, front - back - 0.9], "dark", bottom=True)
    prism(m, [(front, low, wide), (back, low, wide), (back + 0.12, deck, wide - 0.12), (front - nose, deck, wide - 0.12)], paint, 0.05)
    m.face([[-wide * 0.7, low - 0.5, front - 0.5], [wide * 0.7, low - 0.5, front - 0.5], [wide, low, front], [-wide, low, front]], paint)
    if skirt:
        for _ in m.both("skirt"):
            long = (front - back - 0.8) / 4
            for n in range(4):
                m.box([wide + 0.03, low - 0.18, back + 0.4 + long * (n + 0.5)], [0.08, 0.60, long - 0.06], paint, bottom=True, bevel=0.02)
            m.box([wide + 0.07, low + 0.10, (front + back) / 2 - 0.2], [0.08, 0.14, front - back - 1.0], "team", bottom=True, bevel=0.015)
    for side in (-1, 1):
        parts.lamp(m, side * (wide - 0.42), (low + deck) / 2, front - nose * 0.52, 0.11)
        parts.lamp(m, side * (wide - 0.25), (low + deck) / 2, back + 0.02, 0.07, "tail", -1, "red")
    with m.only(0, 2):
        m.box([0, deck + 0.03, back + 1.05], [wide * 1.5, 0.07, 1.5], "pale", bevel=0.02)
        m.box([0, (low + deck) / 2, back + 0.02], [wide * 1.1, (deck - low) * 0.6, 0.10], "grille", bottom=True)
    with m.only(0, 1):
        for side in (-1, 1):
            fan(m, side * wide * 0.36, deck + 0.07, back + 1.05, 0.46)


def ball(m, at, radius, material, sides=14, flat=1.0):
    """A round body. flat below 1 makes it lower than wide."""
    for first, last, around, steps in ((0, 1, sides, 7), (2, 3, 8, 4)):
        with m.only(first, last):
            turned = np.linspace(-np.pi / 2, np.pi / 2, steps + 1)
            m.lathe(at, [(max(radius * np.cos(a), 1e-3), radius * flat * np.sin(a)) for a in turned], material, around)


def plate_up(m, x, y, z, wide, high, material, thick=0.07, lean=-0.35):
    """A standing plate with a point, that looks along x and leans back."""
    side = [(z + wide / 2, y), (z - wide / 2, y), (z - wide / 2 + lean * high, y + high * 0.75), (z + lean * high, y + high), (z + wide / 2 + lean * high * 0.6, y + high * 0.6)]
    right, left = [[x + thick / 2, b, a] for a, b in side], [[x - thick / 2, b, a] for a, b in side]
    count = len(side)
    m.solid([right[::1], left[::-1]] + [[left[(n + 1) % count], right[(n + 1) % count], right[n], left[n]] for n in range(count)], material, 0.012)


def leg(m, part, hip, knee, foot, thick=0.24, paint="enamel", claw=0.55):
    """One leg of a machine, in its own part so that it can step: thigh, knee and shin, with a ram along the thigh and a broad foot."""
    m.part = part
    hip, knee, foot = (np.asarray(p, float) for p in (hip, knee, foot))
    ball(m, hip, thick * 1.5, "gun", 10)
    m.tube(hip, knee, thick, paint, 8, thin=thick * 0.72)
    m.tube(knee, foot + [0, 0.3, 0], thick * 0.80, paint, 8, thin=thick * 0.45)
    ball(m, knee, thick * 1.15, "team", 10)
    with m.only(0, 1):
        ram(m, hip + [0, -0.55, 0], hip + (knee - hip) * 0.72 + [0, -0.22, 0], thick * 0.36)
        m.tube(foot + [0, 0.62, 0], foot + [0, 0.85, 0], thick * 0.72, "gun", 8)
    m.lathe(foot, [(claw, 0.0), (claw * 0.92, 0.12), (thick * 0.7, 0.34)], "gun", 10, cap="gun")
    m.part = 0


MODELS = {}    # the models themselves are in tools/blender/models now; other models still use the pieces and paints from here
