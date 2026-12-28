"""
Pieces for the vehicles of the big arsenal. The six that all countries of a union share are in tools/blender/models/{nato,soviet}_vehicles.py;
those of the countries are in {nato,soviet}_countries.py there. Some units that are still made here use these pieces.
"""
import numpy as np

from trucks import ram


def barrel(m, y, start, end, thick, muzzle=True, x=0.0, sleeve=True, paint="enamel"):
    """A gun along z. It belongs to the part that is set."""
    m.tube([x, y, start], [x, y, end], thick, "gun", 12, thin=thick * 0.88)
    if sleeve:
        m.tube([x, y, start], [x, y, start + (end - start) * 0.34], thick * 1.7, paint, 12, thin=thick * 1.4)
    if muzzle:
        m.tube([x, y, end - thick * 4.5], [x, y, end + thick * 0.4], thick * 1.55, "gun", 10)
        m.disc([x, y, end + thick * 0.42], [0, 0, 1], thick * 0.8, "black", 8)


def ball(m, at, radius, material, sides=14, flat=1.0):
    """A round body. flat below 1 makes it lower than wide."""
    for first, last, around, steps in ((0, 1, sides, 7), (2, 3, 8, 4)):
        with m.only(first, last):
            turned = np.linspace(-np.pi / 2, np.pi / 2, steps + 1)
            m.lathe(at, [(max(radius * np.cos(a), 1e-3), radius * flat * np.sin(a)) for a in turned], material, around)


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
