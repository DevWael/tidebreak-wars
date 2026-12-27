"""The ten warriors that belong to one country. See warriors.py, which has the paints and the shapes that they share."""
import importlib.util
from pathlib import Path

import numpy as np

from make_models import noise, unit
from shapes import Finish, Fine

_place = importlib.util.spec_from_file_location("shared_by_warriors", Path(__file__).with_name("warriors.py"))
shared = importlib.util.module_from_spec(_place)
_place.loader.exec_module(shared)
Arm, Warrior, RIFLEMAN, CONSCRIPT = shared.Arm, shared.Warrior, shared.RIFLEMAN, shared.CONSCRIPT
HELMET, GOGGLES, TALK, STEEL_HAT, POUCH, BELT = shared.HELMET, shared.GOGGLES, shared.TALK, shared.STEEL_HAT, shared.soldiers.POUCH, shared.soldiers.BELT
turned, dressed, rings, ball, tyre, cloth, around, legs, skirt, in_hands, suit, boots, plate, cloth_of, crest, vest, under_a_coat, pointing, sleeves = (
    getattr(shared, name) for name in "turned dressed rings ball tyre cloth around legs skirt in_hands suit boots plate cloth_of crest vest under_a_coat pointing sleeves".split())

Finish.field = staticmethod(cloth_of((0.170, 0.275, 0.268)))
Finish.straw = staticmethod(cloth_of((0.60, 0.47, 0.27), 0.9, 0.2))
Finish.gold = staticmethod(lambda s: (np.array([0.78, 0.56, 0.20]) * (0.8 + 0.4 * noise(s.P, 0.25, 66))[..., None], 0.35, 0.5, 0.12, 0))
Finish.glint = staticmethod(lambda s: (np.array([0.30, 0.72, 0.80]) * (0.75 + 0.35 * (s.b / max(s.high, 0.01)))[..., None], 0.15, 0.3, 0.22, 0))    # glass that catches the light


def strip(points, wide, side):
    """A long piece of cloth that blows in the wind: points along its middle, half its width at each, and the way across it."""
    points, side = np.array(points, float), unit(side)
    return [[p - side * w, p + side * w] for p, w in zip(points, wide)]


def exo_ranger():
    """A soldier in a walking frame: he stands on long bent legs of steel, and carries a cannon on his shoulder."""
    m = Fine(1024, 81)
    ground = -0.62
    for first in legs(m, "frame"):
        m.part = first
        ball(m, (0.265, 0.95, -0.02), 0.115, "team", 10, 6)
        m.tube([0.275, 0.95, -0.02], [0.300, 0.50, 0.26], 0.070, "pale", 8, thin=0.055, ends=False)
        with m.only(1):
            m.tube([0.275, 0.88, 0.10], [0.300, 0.62, 0.30], 0.024, "steel", 6)
            m.box([0.20, 0.70, 0.09], [0.16, 0.06, 0.10], "webbing", bottom=True)
        m.part = first + 1
        m.tube([0.24, 0.50, 0.26], [0.36, 0.50, 0.26], 0.095, "gun", 10)
        m.tube([0.300, 0.50, 0.26], [0.300, -0.14, -0.24], 0.062, "pale", 8, thin=0.050, ends=False)
        m.box([0.300, 0.24, 0.09], [0.10, 0.34, 0.13], "team", bottom=True, bevel=0.02, shift=(0, 0.14))
        m.tube([0.25, -0.14, -0.24], [0.35, -0.14, -0.24], 0.070, "gun", 8)
        m.tube([0.300, -0.14, -0.24], [0.300, ground + 0.08, 0.02], 0.050, "steel", 8, thin=0.040)
        m.box([0.300, ground + 0.045, 0.08], [0.20, 0.09, 0.56], "gun", bottom=True, bevel=0.02, taper=(0.75, 0.8))
        # The step that his own foot stands on.
        m.box([0.225, -0.035, 0.02], [0.24, 0.05, 0.36], "dark", bottom=True)
        with m.only(1):
            m.tube([0.300, 0.30, 0.00], [0.300, -0.10, -0.33], 0.022, "steel", 6)
            for x in (0.24, 0.36):
                m.box([x, ground + 0.03, 0.38], [0.05, 0.06, 0.12], "steel", bottom=True)
    tyre(m, (0, 0.99, -0.01), (0, 1, 0), 0.235, 0.040, "gun", 14, 6, 1.5)
    # The back of the frame, with its engine.
    m.box([0, 1.25, -0.27], [0.42, 0.50, 0.22], "pale", bottom=True, bevel=0.03)
    m.box([0, 1.32, -0.392], [0.24, 0.24, 0.03], "team", bottom=True)
    with m.only(1):
        m.box([0, 1.10, -0.392], [0.28, 0.10, 0.03], "grille", bottom=True)
        for _ in m.both("pipe"):
            m.tube([0.16, 1.48, -0.30], [0.16, 1.62, -0.33], 0.030, "rust", 8)
            m.hose([(0.17, 1.10, 0.13), (0.17, 1.35, 0.17), (0.15, 1.52, 0.05), (0.13, 1.47, -0.16)], 0.020, "webbing", 4)
    arms = [Arm("right", (-0.44, 1.08, 0.40), (0, -0.1, 1), 0, (-1, -0.4, -0.5)), Arm("left", (0.44, 1.08, 0.42), (0, -0.1, 1), 0, (1, -0.4, -0.5))]
    for _ in m.both("arm"):
        ball(m, (0.315, 1.44, 0.0), (0.135, 0.125, 0.145), "team", 10, 6)
        m.tube([0.34, 1.40, 0.0], [0.46, 1.16, 0.06], 0.045, "gun", 6, ends=False)
        m.tube([0.47, 1.13, 0.04], [0.455, 1.09, 0.40], 0.075, "pale", 8, thin=0.095)
        m.box([0.445, 1.08, 0.49], [0.17, 0.15, 0.18], "gun", bevel=0.02, bottom=True, skip="z")
        with m.only(1):
            for y in (1.03, 1.08, 1.13):
                m.box([0.445, y, 0.60], [0.15, 0.035, 0.08], "dark", bottom=True)
    # The cannon.
    m.tube([-0.24, 1.40, -0.26], [-0.32, 1.72, -0.16], 0.050, "gun", 6)
    m.place(-0.33, 1.84, 0, tilt=-0.03)
    m.box([0, 0, -0.18], [0.21, 0.22, 0.56], "pale", bottom=True, bevel=0.025)
    m.box([0, 0.115, -0.18], [0.12, 0.03, 0.40], "team", bottom=True)
    m.tube([-0.20, -0.02, -0.24], [-0.10, -0.02, -0.24], 0.15, "gun", 10)
    turned(m, [(0.08, 0.085), (0.45, 0.080), (0.48, 0.056), (1.34, 0.052)], "gun", 10, far=[0, 1, 3])
    turned(m, [(1.30, 0.056), (1.33, 0.086), (1.54, 0.086), (1.55, 0.05)], "dark", 10)
    with m.only(1):
        m.box([0.125, 0.06, 0.06], [0.07, 0.09, 0.14], "dark", bottom=True)
        m.disc([0.125, 0.06, 0.132], [0, 0, 1], 0.034, "lit_cyan", 8)
        turned(m, [(0.70, 0.060), (0.82, 0.060)], "team", 10)
    m.place()
    return Warrior(RIFLEMAN, m, arms, [*RIFLEMAN.pack, *RIFLEMAN.pads], raised=-ground)


def blade_dancer():
    """A fencer: the blade of light far before him, the other arm raised behind, and a half cape over one shoulder."""
    m = Fine(1024, 82)
    # The mask, with a plume that sweeps back.
    rings(m, [(1.50, 0.075, 0.085, 0, 0.035), (1.60, 0.118, 0.130, 0, 0.030), (1.72, 0.132, 0.150, 0, 0.015), (1.82, 0.108, 0.125, 0, 0.0), (1.875, 0.0, 0.0, 0, -0.01)], "white", 12, [0, 1, 2, 4])
    m.sheet([[(x * 1.03, y, 0.02 + (z - 0.02) * 1.03 + 0.004) for x, y, z in row] for row in around([(1.55, 0.098, 0.112, 0.033), (1.66, 0.126, 0.142, 0.023), (1.76, 0.123, 0.140, 0.008)], -1.05, 1.05, 7)], "mesh", False, 60, coarse=(range(3), range(0, 7, 2)))
    plume = [((0, 1.84, 0.06), 0.03), ((0, 1.97, -0.02), 0.075), ((0, 2.00, -0.18), 0.095), ((0, 1.90, -0.36), 0.085), ((0, 1.72, -0.47), 0.05), ((0, 1.60, -0.50), 0.01)]
    rows = [[(s * (0.030 if 0 < n < 5 else 0.012), p[1] + w * h * (1 if n < 4 else 0.4), p[2] - w * h * (0 if n < 2 else 0.5)) for s, h in ((1, 0), (0, 1), (-1, 0), (0, -1))] for n, (p, w) in enumerate(plume)]
    m.sheet(rows[::-1], "cloth_team", True, 60, coarse=(range(6), range(5)))
    # Hilt and blade.
    hand, way = np.array([-0.20, 1.42, 0.66]), unit([0.03, 0.36, 1])
    m.tube(hand - way * 0.14, hand + way * 0.08, 0.024, "ears", 6)
    rows = [(0.06, 0.085), (0.09, 0.105), (0.13, 0.085), (0.15, 0.03)]
    m.place(*hand, np.arctan2(way[0], way[2]), -np.arcsin(way[1]))
    turned(m, rows, "brass", 10)
    turned(m, [(0.14, 0.034), (0.30, 0.040), (1.40, 0.032), (1.66, 0.0)], "lit_blade", 6, far=[0, 1, 2, 3])
    with m.only(1):
        m.hose([(0, -0.10, 0.10), (0, -0.115, 0.0), (0, -0.03, -0.13)], 0.010, "brass", 5)
    m.place()
    # The half cape, from the left shoulder around his back.
    cape = [(0.50, 0.62, 0.62, -0.12), (0.85, 0.50, 0.46, -0.08), (1.20, 0.37, 0.30, -0.04), (1.44, 0.27, 0.18, -0.01), (1.54, 0.13, 0.11, 0.0)]
    cloth(m, around(cape, 0.95, 3.55, 11, 0.13, 8), "cloth_team", "night", (range(5), range(0, 11, 2)))
    with m.only(1):
        m.hose([(0.13, 1.50, 0.10), (0.0, 1.40, 0.165), (-0.17, 1.46, 0.02)], 0.012, "brass", 5)
        ball(m, (0.13, 1.50, 0.12), 0.030, "brass", 6, 4)
    # A sash.
    rings(m, [(0.985, 0.202, 0.160), (1.07, 0.196, 0.156)], "cloth_team", 12)
    arms = [Arm("right", hand - way * 0.02, way, 0, (-0.6, -1, 0)), pointing("left", (0.46, 1.76, -0.22), (-0.25, 1, 0.1), (1, -0.2, -0.5))]
    sleeves(m, arms, "night", 0.064)
    return Warrior(dressed(RIFLEMAN, "night"), m, arms, [*RIFLEMAN.pack, *HELMET, *GOGGLES, *TALK, *RIFLEMAN.pads], dye={"trunk": (0.125, 0.13, 0.165), "legs": (0.56, 0.55, 0.52)}, drop=vest)


def shield_bearer():
    """A heavy guard behind a tall bent shield. He sees through a slit, and his gun looks out of a hole."""
    m = Fine(1024, 83)
    back, far, half = -0.16, 0.80, 0.92
    turn = lambda r, y, a0=-half, a1=half, n=9: [(r * np.sin(t), y, back + r * np.cos(t)) for t in np.linspace(a0, a1, n)]
    def panel(y0, y1, material, a0=-half, a1=half, n=9, out=0.0, thick=0.045):
        r, few = far + out, (range(2), range(0, n, 2))
        m.sheet([turn(r, y0, a0, a1, n), turn(r, y1, a0, a1, n)], material, False, 60, coarse=few)
        m.sheet([turn(r - thick, y0, a0, a1, n)[::-1], turn(r - thick, y1, a0, a1, n)[::-1]], "shadow" if material != "team" else "team", False, 60, coarse=few)
        m.sheet([turn(r, y1, a0, a1, n), turn(r - thick, y1, a0, a1, n)], material, False, 60, coarse=few)
        m.sheet([turn(r - thick, y0, a0, a1, n), turn(r, y0, a0, a1, n)], material, False, 60, coarse=few)
    panel(0.26, 1.62, "pale")
    panel(1.72, 1.92, "team")
    for a in (-half, half - 0.16):
        panel(0.24, 1.94, "gun", a, a + 0.16, 3, 0.014, 0.075)
        m.face([turn(far + 0.014, 0.24, a + (0.16 if a > 0 else 0), a + 1, 2)[0], turn(far - 0.061, 0.24, a + (0.16 if a > 0 else 0), a + 1, 2)[0], turn(far - 0.061, 1.94, a + (0.16 if a > 0 else 0), a + 1, 2)[0], turn(far + 0.014, 1.94, a + (0.16 if a > 0 else 0), a + 1, 2)[0]][::1 if a > 0 else -1], "gun")
    panel(0.30, 0.44, "hazard", -half + 0.16, half - 0.16, 7, 0.012)
    panel(0.80, 1.16, "team", -half + 0.16, half - 0.16, 7, 0.022)
    with m.only(1):
        for y in (0.56, 1.24, 1.56):
            for t in np.linspace(-0.62, 0.62, 6):
                m.box([(far + 0.006) * np.sin(t), y, back + (far + 0.006) * np.cos(t)], [0.03, 0.03, 0.03], "gun", bottom=True)
        m.tube([0.05, 1.20, far + back - 0.08], [0.25, 1.20, far + back - 0.10], 0.018, "gun", 6)
    # The gun, with a round port around it.
    x, y = -0.24, 1.36
    tyre(m, (x, y, back + np.sqrt(far ** 2 - x ** 2) + 0.01), (x, 0, far), 0.085, 0.030, "gun", 10, 5)
    m.box([x, y - 0.01, 0.26], [0.08, 0.12, 0.44], "gun", bottom=True, bevel=0.012)
    m.tube([x, y, 0.46], [x, y, 1.00], 0.048, "dark", 8)
    m.tube([x, y, 0.96], [x, y, 1.08], 0.066, "gun", 8)
    # A padded suit, and a guard for the neck.
    rings(m, [(0.86, 0.235, 0.195), (0.95, 0.260, 0.225), (1.20, 0.262, 0.225), (1.42, 0.250, 0.205), (1.53, 0.165, 0.150)], "pale", 12, [0, 1, 3, 4])
    rings(m, [(1.49, 0.170, 0.155), (1.60, 0.185, 0.175)], "shadow", 12)
    for _ in m.both("shoulder"):
        ball(m, (0.275, 1.44, 0.0), (0.125, 0.115, 0.135), "team", 10, 6)
    boots(m, 0.098, "pale", "ears", "gun")
    arms = [Arm("right", (x, y - 0.11, 0.24), (0, 0, 1), 0, (-1, -0.7, 0)), Arm("left", (0.17, 1.20, 0.44), (-0.7, 0, 0.6), 0, (1, -0.5, -0.1))]
    return Warrior(RIFLEMAN, m, arms, [*RIFLEMAN.pack, *RIFLEMAN.pads, *TALK], drop=lambda low, high, part: part >= 4)


def summit_guard():
    """A mountain soldier: a tall pack with a bedroll across it, a coil of rope, an ice axe, and a rolled coat over his chest."""
    m = Fine(1024, 84)
    m.box([0, 1.32, -0.32], [0.42, 0.68, 0.28], "wool", bottom=True, bevel=0.04)
    m.tube([-0.46, 1.79, -0.31], [0.46, 1.79, -0.31], 0.125, "cloth_team", 10)
    with m.only(1):
        for x in (-0.25, 0.25):
            m.tube([x - 0.02, 1.79, -0.31], [x + 0.02, 1.79, -0.31], 0.131, "leather", 10, ends=False)
        for x in (-0.12, 0.12):
            m.box([x, 1.32, -0.466], [0.035, 0.66, 0.012], "leather")
        for _ in m.both("pocket"):
            m.box([0.24, 1.18, -0.32], [0.08, 0.30, 0.20], "dust", bottom=True, bevel=0.02)
            m.hose([(0.13, 1.10, -0.17), (0.18, 1.12, 0.08), (0.17, 1.35, 0.18), (0.14, 1.53, 0.05), (0.12, 1.48, -0.16)], 0.020, "leather", 4)
    # The rope.
    for n in range(2):
        with m.same("rope"):
            tyre(m, (0.0, 1.27 - 0.015 * n, -0.50 - 0.055 * n), (0, 0.05, 1), 0.205 - 0.012 * n, 0.042, "rope", 14, 5)
    # The ice axe stands up beside the pack.
    m.tube([0.33, 0.78, -0.40], [0.33, 2.10, -0.34], 0.020, "walnut", 6)
    plate(m, [(0.33, 2.17, -0.05), (0.33, 2.11, -0.28), (0.33, 2.05, -0.62), (0.33, 2.16, -0.42), (0.33, 2.19, -0.28)], 0.030, "steel")
    m.box([0.33, 2.12, -0.09], [0.10, 0.05, 0.10], "steel", bottom=True)
    # The rolled coat, from the left shoulder to the right hip.
    m.hose([(0.15, 1.535, -0.05), (0.16, 1.50, 0.12), (0.03, 1.30, 0.225), (-0.13, 1.08, 0.185), (-0.215, 1.00, 0.02), (-0.13, 1.08, -0.17)], 0.066, "sand", 8)
    with m.only(1):
        for a, b in (((0.085, 1.385, 0.195), (0.105, 1.415, 0.18)), ((-0.06, 1.175, 0.215), (-0.04, 1.205, 0.222))):
            m.tube(a, b, 0.073, "leather", 8, ends=False)
    # A cap of wool with a rolled rim.
    rings(m, [(1.72, 0.132, 0.148), (1.80, 0.138, 0.155), (1.845, 0.125, 0.140), (1.86, 0.0, 0.0)], "wool", 12, [0, 1, 3])
    tyre(m, (0, 1.765, 0.0), (0, 1, -0.06), 0.148, 0.034, "sand", 14, 6)
    m.box([0.0, 1.80, 0.165], [0.06, 0.07, 0.03], "team", bottom=True)
    # What marks the target, on top of the rifle.
    in_hands(m)
    m.box([0, 0.12, 0.10], [0.085, 0.085, 0.24], "dark", bottom=True, bevel=0.010)
    m.disc([0, 0.12, 0.222], [0, 0, 1], 0.036, "lit_fire", 8)
    m.place()
    return Warrior(dressed(RIFLEMAN, "wool", rifle=[]), m, [], [*RIFLEMAN.pack, *HELMET, *TALK])


def wind_rider():
    """A soldier on an electric bike, with a charge in his raised hand and a scarf that flies behind him."""
    m = Fine(1024, 85)
    rear, front = np.array([0, 0.37, -0.74]), np.array([0, 0.37, 0.86])
    for part, middle in ((8, rear), (10, front)):
        m.part = part
        with m.same("wheel"):
            m.place(*middle)
            tyre(m, (0, 0, 0), (1, 0, 0), 0.290, 0.080, "rubber", 18, 6)
            tyre(m, (0, 0, 0), (1, 0, 0), 0.205, 0.024, "team", 14, 4, 1.8)
            with m.only(1):
                m.tube([-0.055, 0, 0], [0.055, 0, 0], 0.060, "steel", 8)
            for t in np.linspace(0, 2 * np.pi, 5, endpoint=False):
                c, s = np.cos(t), np.sin(t)
                with m.only(1):
                    m.tube([0, 0.05 * c, 0.05 * s], [0, 0.20 * c, 0.20 * s], 0.020, "gun", 3, False, ends=False)
    m.place()
    m.part = 4    # it stays below him when he turns to throw
    m.solid([[(-0.10, 0.36, 0.42), (0.10, 0.36, 0.42), (0.10, 0.80, 0.50), (-0.10, 0.80, 0.50)], [(0.10, 0.36, -0.22), (-0.10, 0.36, -0.22), (-0.10, 0.82, -0.20), (0.10, 0.82, -0.20)],
             [(0.10, 0.36, 0.42), (0.10, 0.36, -0.22), (0.10, 0.82, -0.20), (0.10, 0.80, 0.50)], [(-0.10, 0.36, -0.22), (-0.10, 0.36, 0.42), (-0.10, 0.80, 0.50), (-0.10, 0.82, -0.20)],
             [(-0.10, 0.80, 0.50), (0.10, 0.80, 0.50), (0.10, 0.82, -0.20), (-0.10, 0.82, -0.20)], [(-0.10, 0.36, -0.22), (0.10, 0.36, -0.22), (0.10, 0.36, 0.42), (-0.10, 0.36, 0.42)]], "gun", bevel=0.02)
    m.tube([-0.14, 0.42, -0.20], [0.14, 0.42, -0.20], 0.125, "steel", 8)
    for _ in m.both("half"):
        m.solid([[(0.135, 0.46, 0.38), (0.135, 0.46, -0.14), (0.135, 0.76, -0.24), (0.135, 0.86, 0.46)], [(0.10, 0.46, 0.38), (0.135, 0.46, 0.38), (0.135, 0.86, 0.46), (0.10, 0.86, 0.46)],
                 [(0.10, 0.86, 0.46), (0.135, 0.86, 0.46), (0.135, 0.76, -0.24), (0.10, 0.76, -0.24)], [(0.135, 0.46, -0.14), (0.10, 0.46, -0.14), (0.10, 0.76, -0.24), (0.135, 0.76, -0.24)]], "team")
        m.tube([0.115, 0.42, -0.18], [0.115, 0.37, -0.74], 0.034, "steel", 6, ends=False)
        m.tube([0.115, 0.37, 0.86], [0.105, 1.06, 0.55], 0.036, "steel", 6, thin=0.044, ends=False)
        with m.only(1):
            m.tube([0.10, 0.25, 0.32], [0.26, 0.25, 0.32], 0.022, "gun", 6)
            m.tube([0.24, 1.17, 0.46], [0.40, 1.16, 0.43], 0.026, "rubber", 6)
        # A round charge on each side of the rear wheel.
        ball(m, (0.235, 0.74, -0.62), (0.115, 0.135, 0.135), "olive", 8, 5)
        with m.only(1):
            tyre(m, (0.235, 0.74, -0.62), (0, 1, 0), 0.115, 0.016, "brass", 10, 4)
    m.tube([-0.36, 1.165, 0.44], [0.36, 1.165, 0.44], 0.018, "gun", 4, ends=False)
    m.box([0, 1.08, 0.53], [0.24, 0.12, 0.10], "gun", bottom=True)
    m.box([0, 0.885, -0.24], [0.21, 0.09, 0.80], "ears", bottom=True, bevel=0.025, taper=(0.8, 1))
    plate(m, [(-0.10, 0.90, -0.58), (0.10, 0.90, -0.58), (0.06, 1.05, -1.02), (-0.06, 1.05, -1.02)], 0.035, "team")
    # The lamp behind a small shield, and the guard over the front wheel.
    m.solid([[(-0.13, 0.94, 0.66), (0.13, 0.94, 0.66), (0.10, 1.26, 0.58), (-0.10, 1.26, 0.58)], [(0.13, 0.94, 0.62), (-0.13, 0.94, 0.62), (-0.10, 1.26, 0.54), (0.10, 1.26, 0.54)],
             [(0.13, 0.94, 0.66), (0.13, 0.94, 0.62), (0.10, 1.26, 0.54), (0.10, 1.26, 0.58)], [(-0.13, 0.94, 0.62), (-0.13, 0.94, 0.66), (-0.10, 1.26, 0.58), (-0.10, 1.26, 0.54)],
             [(-0.10, 1.26, 0.58), (0.10, 1.26, 0.58), (0.10, 1.26, 0.54), (-0.10, 1.26, 0.54)]], "team")
    with m.only(1):
        m.tube([0, 1.04, 0.62], [0, 1.03, 0.69], 0.075, "gun", 10, ends=False)
    m.disc([0, 1.03, 0.693], [0, -0.1, 1], 0.065, "lit_cyan", 10)
    arc = [front + 0.43 * np.array([0, np.cos(t), np.sin(t)]) for t in np.linspace(0.75, -0.95, 6)]
    cloth(m, [[p - [0.085, 0, 0], p + [0.085, 0, 0]][::-1] for p in arc], "team", "dark", ((0, 2, 5), range(2)))
    m.part = 0
    # What flies behind him, and the charge that he throws.
    for y, x, name in ((1.52, -0.02, 0), (1.50, 0.05, 1)):
        with m.same("scarf"):
            cloth(m, strip([(x, y, -0.10), (x + 0.05, y + 0.07, -0.34), (x - 0.04, y + 0.05, -0.62), (x + 0.06 + 0.10 * name, y + 0.13 - 0.10 * name, -1.00)][::-1], (0.07, 0.10, 0.12, 0.10), (1, 0.75, 0)), "cloth_team", None, ((0, 1, 2, 3), range(2)))
    tyre(m, (0, 1.525, 0.0), (0, 1, 0.1), 0.095, 0.045, "cloth_team", 12, 6)
    at = np.array([-0.45, 1.83, 0.16])
    ball(m, at, 0.105, "olive", 8, 5)
    tyre(m, at, (0.2, 1, 0), 0.104, 0.020, "lit_fire", 10, 4)
    with m.only(1):
        m.tube(at + [0, 0.09, 0], at + [0, 0.15, 0], 0.030, "brass", 6)
    arms = [Arm("right", (-0.44, 1.72, 0.14), (0, 0.9, 0.4), 0, (-1, -0.2, -0.2)), Arm("left", (0.31, 1.19, 0.43), (-0.4, -0.3, 1), 0, (1, -0.3, -0.2))]
    return Warrior(RIFLEMAN, m, arms, [*RIFLEMAN.pack, *TALK], sits=(1.15, 0.98, 0.13))


def frost_walker():
    """A thick white suit with a fur collar and a round window, a tank full of frost across his back, and a gun of cold."""
    m = Fine(1024, 86)
    suit(m, 0.335, 0.295, "cloth", 0.02)
    boots(m, 0.118, "cloth", "ears", "fur")
    for first in legs(m, "ski"):
        m.part = first + 1
        m.box([0.205, 0.018, 0.06], [0.30, 0.036, 0.66], "gun", bottom=True)
        tyre(m, (0.185, 0.24, -0.02), (0, 1, 0), 0.110, 0.045, "fur", 10, 5)
    tyre(m, (0, 0.90, 0), (0, 1, 0), 0.265, 0.055, "fur", 14, 5)
    rings(m, [(1.02, 0.338, 0.300), (1.12, 0.345, 0.308)], "team", 14)
    # The hood, with fur around the window.
    ball(m, (0, 1.735, -0.03), (0.215, 0.215, 0.215), "cloth", 12, 6, -0.8, 1.0)
    tyre(m, (0, 1.735, 0.11), (0, 0.08, 1), 0.165, 0.062, "fur", 14, 6)
    m.disc([0, 1.735, 0.196], [0, 0.08, 1], 0.115, "lens", 12)
    tyre(m, (0, 1.735, 0.190), (0, 0.08, 1), 0.112, 0.018, "lit_ice", 12, 4)
    tyre(m, (0, 1.525, 0.0), (0, 1, 0), 0.225, 0.095, "fur", 16, 6)
    crest(m, (0, 1.735, -0.03), (0.221, 0.221), 0.045, start=0.15)
    # The tank lies across his back.
    m.box([0, 1.20, -0.33], [0.36, 0.44, 0.16], "gun", bottom=True, bevel=0.02)
    y, z = 1.40, -0.52
    for _ in m.both("tank"):
        m.tube([0.05, y, z], [0.42, y, z], 0.200, "frost", 12, ends=False)
        m.sheet([[(x, y + r * np.sin(t), z - r * np.cos(t)) for t in np.linspace(0, 2 * np.pi, 12, endpoint=False)] for x, r in ((0.42, 0.200), (0.50, 0.150), (0.53, 0.0))], "frost", True, 60)
        m.tube([0.24, y, z], [0.29, y, z], 0.210, "gun", 12, ends=False)
        with m.only(1):
            for x, long in ((0.12, 0.15), (0.20, 0.10), (0.36, 0.17), (0.44, 0.09)):
                m.tube([x, y - 0.18, z - 0.03], [x, y - 0.20 - long, z - 0.03], 0.022, "lit_ice", 5, thin=0.002)
        tyre(m, (0.345, 1.415, 0.0), (0.8, 1, 0), 0.115, 0.050, "team", 12, 6)
        m.tube([0.34, 1.40, 0.0], [0.40, 1.17, 0.12], 0.100, "cloth", 8)
    m.tube([-0.06, y, z], [0.06, y, z], 0.212, "team", 12, ends=False)
    # The gun.
    arms = [Arm("right", (-0.24, 1.10, 0.36), (0.2, -0.05, 1), 0, (-1, -0.5, -0.2)), Arm("left", (0.12, 1.10, 0.56), (-0.3, -0.05, 1), 0, (1, -0.6, -0.1))]
    m.tube([-0.40, 1.16, 0.10], [-0.24, 1.10, 0.36], 0.088, "cloth", 8, thin=0.075)
    m.tube([0.40, 1.16, 0.10], [0.15, 1.10, 0.52], 0.088, "cloth", 8, thin=0.075)
    ball(m, (-0.235, 1.10, 0.38), 0.080, "ears", 8, 5)
    ball(m, (0.12, 1.09, 0.56), 0.080, "ears", 8, 5)
    m.place(-0.07, 1.20, 0.50, tilt=0.05)
    turned(m, [(-0.36, 0.060), (-0.34, 0.095), (0.22, 0.095), (0.26, 0.065), (0.42, 0.060), (0.62, 0.160), (0.72, 0.175), (0.72, 0.150)], "gun", 12, far=[0, 1, 2, 4, 6, 7])
    turned(m, [(0.44, 0.075), (0.60, 0.164), (0.70, 0.181)], "frost", 12)
    m.disc([0, 0, 0.69], [0, 0, 1], 0.155, "lit_ice", 12)
    ball(m, (0, 0.17, -0.06), (0.125, 0.125, 0.165), "frost", 10, 6)
    m.place()
    with m.only(1):
        m.hose([(-0.07, 1.22, 0.16), (-0.30, 1.02, 0.12), (-0.44, 1.05, -0.12), (-0.40, 1.22, -0.44)], 0.030, "rubber", 6)
    return Warrior(dressed(CONSCRIPT, "cloth"), m, arms, [*CONSCRIPT.pack, *STEEL_HAT], drop=lambda low, high, part: True)


def drum(m, middle, way, radius, deep, name, sides=16):
    """A drum with two skins, and hoops of brass."""
    middle, way = np.array(middle, float), unit(way)
    side = unit(np.cross([0, 1, 0], way))
    up = np.cross(way, side)
    ring = lambda k, r: [middle + way * k * deep / 2 + r * (side * np.cos(t) + up * np.sin(t)) for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
    with m.same(name):
        m.sheet([ring(-1, radius), ring(-0.4, radius * 1.10), ring(0.4, radius * 1.10), ring(1, radius)], "team", True, 60)
        for k in (-1, 1):
            m.disc(middle + way * k * (deep / 2 + 0.004), way * k, radius, "drumhead", sides)
            with m.only(1, 3 if k > 0 else 1):
                tyre(m, middle + way * k * deep * 0.47, way, radius * 1.01, 0.026, "brass", sides, 4)


def thunder_drummer():
    """Three great drums on a wooden frame at his back, high over his head, and a stick in each raised hand."""
    m = Fine(1024, 87)
    drum(m, (0, 2.36, -0.36), (0, 0.55, 1), 0.47, 0.36, "large")
    for x in (-1, 1):
        drum(m, (0.66 * x, 1.80, -0.34), (0.45 * x, 0.75, 1), 0.265, 0.28, f"small{x}", 12)
    for _ in m.both("frame"):
        m.tube([0.20, 0.86, -0.30], [0.30, 2.10, -0.40], 0.034, "walnut", 4, ends=False)
        m.tube([0.0, 1.62, -0.36], [0.58, 1.66, -0.40], 0.030, "walnut", 4, ends=False)
        with m.only(1):
            m.hose([(0.15, 1.08, -0.24), (0.19, 1.10, 0.08), (0.16, 1.35, 0.17), (0.13, 1.54, 0.03), (0.13, 1.45, -0.22)], 0.022, "leather", 4)
            m.tube([0.32, 2.62, -0.44], [0.36, 2.88, -0.48], 0.012, "brass", 5)
    m.box([0, 1.20, -0.26], [0.38, 0.34, 0.10], "leather", bottom=True, bevel=0.02)
    m.box([0, 0.90, -0.31], [0.44, 0.07, 0.07], "walnut", bottom=True)
    # Sticks with round heads.
    arms = []
    for side, x, y, z, tip in (("right", -0.46, 1.70, 0.18, (-0.22, 2.24, 0.06)), ("left", 0.50, 1.62, 0.26, (0.40, 2.18, 0.20))):
        hand, tip = np.array([x, y, z]), np.array(tip)
        way = unit(tip - hand)
        with m.same("stick"):
            m.tube(hand - way * 0.14, tip, 0.021, "straw", 4, ends=False)
            ball(m, tip, 0.062, "white", 8, 5)
        with m.only(1):
            m.tube(hand - way * 0.13, hand - way * 0.30, 0.016, "cloth_team", 5, thin=0.045)
        arms.append(Arm(side, hand, way, 0, (np.sign(x), -0.4, -0.2)))
    # A broad sash.
    rings(m, [(1.00, 0.205, 0.170), (1.10, 0.196, 0.162)], "cloth_team", 12)
    return Warrior(CONSCRIPT, m, arms, [*CONSCRIPT.pack, POUCH, *BELT], drop=vest)


def sand_conjurer():
    """A desert magician: a pointed hat with a wide brim, a long coat, scarves that the wind carries away, and a staff with a turning fan of brass."""
    m = Fine(1024, 88)
    skirt(m, [(0.16, 0.42, 0.38, -0.04), (0.58, 0.31, 0.27, -0.03), (0.88, 0.250, 0.210, -0.01), (1.03, 0.205, 0.175, 0.0)], "sand", "dust", 7, 0.07)
    rings(m, [(0.97, 0.205, 0.172), (1.08, 0.190, 0.160), (1.25, 0.196, 0.174), (1.42, 0.207, 0.162), (1.52, 0.110, 0.100)], "sand", 12, [0, 1, 3, 4])
    rings(m, [(0.985, 0.240, 0.206), (1.12, 0.212, 0.182)], "cloth_team", 12)
    # The hat.
    rings(m, [(1.735, 0.135, 0.150), (1.725, 0.330, 0.340), (1.745, 0.338, 0.348), (1.775, 0.150, 0.165)], "sand", 16, [0, 1, 2, 3])
    rings(m, [(1.77, 0.150, 0.165), (1.84, 0.140, 0.152)], "cloth_team", 12)
    rings(m, [(1.84, 0.137, 0.150), (1.95, 0.105, 0.115, 0.005, -0.02), (2.08, 0.060, 0.070, 0.02, -0.07), (2.18, 0.030, 0.034, 0.03, -0.15), (2.21, 0.0, 0.0, 0.035, -0.20)], "sand", 12, [0, 2, 4])
    # Scarves: one around the neck and the mouth, two that blow away to his left.
    tyre(m, (0, 1.545, 0.015), (0, 1, 0.12), 0.115, 0.065, "cloth_team", 14, 6)
    for lift_, back, name in ((0.06, -0.10, 0), (-0.14, -0.34, 1)):
        with m.same("scarf"):
            points = [(0.08, 1.52, -0.08), (0.38, 1.60 + lift_, -0.16 + back * 0.5), (0.70, 1.53 + lift_ * 1.5, -0.14 + back), (1.02, 1.66 + lift_ * 2, -0.24 + back), (1.36, 1.60 + lift_ * 2.4, -0.22 + back)]
            grid = strip(points, (0.07, 0.13, 0.17, 0.18, 0.15), (0, 0.5, 0.9))
            cloth(m, grid[::-1], "cloth_team", None, (range(5), range(2)))
    # The staff.
    x, z = -0.48, 0.34
    middle, way = np.array([x, 2.62, z]), unit([0, 0.55, 1])
    m.tube([x, 0.05, z], [x, 2.20, z], 0.024, "walnut", 6)
    m.tube([x, 2.10, z], [x, 2.24, z], 0.042, "brass", 8)
    tyre(m, middle, way, 0.44, 0.026, "brass", 20, 5)
    tyre(m, middle, (1, 0.25, 0), 0.44, 0.018, "brass", 16, 4)
    side = unit(np.cross([0, 1, 0], way))
    up = np.cross(way, side)
    m.part = 9
    for n in range(7):
        t = n * 2 * np.pi / 7
        ray, across = side * np.cos(t) + up * np.sin(t), up * np.cos(t) - side * np.sin(t)
        with m.same("blade"):
            corners = [middle + ray * 0.06 - across * 0.015, middle + ray * 0.36 - across * 0.075 + way * 0.03, middle + ray * 0.39 + across * 0.02, middle + ray * 0.34 + across * 0.085 - way * 0.03, middle + ray * 0.06 + across * 0.015]
            m.face(corners, "gold")
            m.face(corners[::-1], "gold")
    m.part = 0
    ball(m, middle, 0.075, "lit_warm", 8, 6)
    arms = [Arm("right", (x + 0.005, 1.42, z - 0.01), (0.25, 0.9, 0.5), -90, (-0.6, -1, -0.2)), pointing("left", (0.56, 1.40, 0.36), (0.6, 0.3, 0.7), (0.6, -1, -0.2))]
    sleeves(m, arms, "sand")
    for arm in arms:
        _, joint, wrist = arm.joints
        way = unit(wrist - joint)
        m.tube(wrist - way * 0.18, wrist - way * 0.005, 0.055, "sand", 8, thin=0.110)
    return Warrior(dressed(CONSCRIPT, "sand"), m, arms, [*CONSCRIPT.pack, *STEEL_HAT, POUCH, *BELT], dye={"trunk": (0.60, 0.47, 0.30), "legs": (0.35, 0.27, 0.18)}, drop=under_a_coat)


def mole():
    """A digger: a great drill before him, a claw on the other hand, a helmet with a lamp, and an engine on his back. All of it brown with dust."""
    m = Fine(1024, 89)
    middle, tilt = (-0.14, 1.14, 0.44), 0.10
    m.place(*middle, tilt=tilt)
    turned(m, [(-0.42, 0.080), (-0.40, 0.150), (-0.04, 0.165), (0.02, 0.120)], "gun", 12)
    turned(m, [(-0.02, 0.200), (0.12, 0.200)], "hazard", 14)
    turned(m, [(-0.02, 0.10), (-0.02, 0.200)], "gun", 14)
    m.tube([0.0, 0.16, -0.22], [0.0, 0.24, -0.22], 0.030, "ears", 4, ends=False)
    m.tube([-0.09, 0.25, -0.22], [0.09, 0.25, -0.22], 0.026, "ears", 4)
    m.part = 9
    steps = [(0.10, 0.10), (0.12, 0.255), (0.34, 0.190), (0.35, 0.225), (0.58, 0.130), (0.59, 0.165), (0.82, 0.070), (0.83, 0.100), (1.12, 0.0)]
    turned(m, steps, "cut", 14, far=[1, 2, 3, 4, 5, 8])
    # Teeth, so that one sees it turn.
    for z, r in ((0.17, 0.245), (0.40, 0.215), (0.64, 0.155)):
        for k in range(3):
            t = k * 2 * np.pi / 3 + z * 6
            c, s = np.cos(t), np.sin(t)
            with m.only(1):
                m.box([r * c, r * s, z], [0.075, 0.075, 0.09], "steel", bottom=True, taper=(0.6, 0.6))
    m.part = 0
    m.place()
    # The claw.
    arms = [Arm("right", (-0.28, 1.14, 0.20), (0.1, -0.1, 1), 0, (-1, -0.5, -0.4)), Arm("left", (0.36, 1.02, 0.40), (0, -0.2, 1), 0, (1, -0.5, -0.4))]
    m.tube([0.40, 1.10, 0.14], [0.365, 1.03, 0.42], 0.075, "leather", 8, thin=0.105)
    for x in (-0.085, 0.0, 0.085):
        with m.same("claw"):
            m.solid(finger(np.array([0.365 + x, 1.03, 0.42]), x * 0.5), "steel")
    # The helmet with its lamp.
    ball(m, (0, 1.73, -0.01), (0.185, 0.185, 0.205), "dust", 12, 5, 0.0, 1.0)
    rings(m, [(1.725, 0.180, 0.200), (1.715, 0.240, 0.265, 0, 0.0), (1.735, 0.245, 0.270, 0, 0.0), (1.755, 0.180, 0.200)], "dust", 14)
    crest(m, (0, 1.73, -0.01), (0.192, 0.212), 0.042, start=0.55)
    m.tube([0, 1.83, 0.14], [0, 1.83, 0.25], 0.085, "gun", 10, thin=0.100)
    m.disc([0, 1.83, 0.253], [0, 0, 1], 0.088, "lit_warm", 10)
    # Round glasses and a cloth over the mouth.
    for _ in m.both("glass"):
        m.tube([0.052, 1.675, 0.10], [0.056, 1.675, 0.175], 0.046, "leather", 8, ends=False)
        m.disc([0.056, 1.675, 0.178], [0.1, 0, 1], 0.036, "lens", 8)
        ball(m, (0.265, 1.42, 0.0), (0.135, 0.115, 0.140), "team", 10, 6)
    rings(m, [(1.52, 0.10, 0.10, 0, 0.03), (1.58, 0.095, 0.105, 0, 0.05), (1.635, 0.085, 0.085, 0, 0.07)], "leather", 10)
    # The engine, with two exhausts and a wheel.
    m.box([0, 1.22, -0.34], [0.50, 0.54, 0.28], "dust", bottom=True, bevel=0.03)
    m.box([0, 1.36, -0.488], [0.34, 0.16, 0.03], "team", bottom=True)
    m.tube([0, 1.12, -0.47], [0, 1.12, -0.54], 0.125, "gun", 12)
    for _ in m.both("exhaust"):
        m.tube([0.17, 1.46, -0.38], [0.19, 1.80, -0.42], 0.048, "gun", 6)
        with m.only(1):
            m.hose([(0.13, 1.08, -0.19), (0.18, 1.12, 0.08), (0.16, 1.35, 0.17), (0.13, 1.53, 0.03), (0.12, 1.47, -0.18)], 0.022, "leather", 4)
    m.hose([(-0.23, 1.10, -0.32), (-0.42, 0.95, -0.10), (-0.36, 0.98, 0.10), (-0.16, 1.12, 0.10)], 0.034, "rubber", 4)
    return Warrior(dressed(CONSCRIPT, "dust"), m, arms, [*CONSCRIPT.pack, *STEEL_HAT, POUCH, *BELT], dye={"trunk": (0.42, 0.315, 0.20), "legs": (0.38, 0.285, 0.18)}, drop=vest)


def finger(at, spread):
    """One tooth of the claw: broad at the hand, bent down, and sharp."""
    rows = [(0.0, 0.05, 0.034, 0.05), (0.16, 0.03, 0.032, 0.04), (0.34, -0.09, 0.006, 0.008)]
    ring = [[at + [spread * z * 3 + sx * w, y + sy * h, z] for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for z, y, w, h in rows]
    faces = [ring[0][::-1], ring[2]]
    for a, b in zip(ring, ring[1:]):
        faces += [[a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]] for k in range(4)]
    return faces


def falconer():
    """A woman in a long field coat. On her raised arm sits a falcon of steel and glass with its wings spread."""
    m = Fine(1024, 90)
    skirt(m, [(0.26, 0.38, 0.35, -0.03), (0.62, 0.285, 0.255, -0.02), (0.88, 0.245, 0.205, -0.01), (1.03, 0.200, 0.170, 0.0)], "field", "sand", 7, 0.07)
    rings(m, [(0.97, 0.188, 0.160), (1.08, 0.172, 0.150), (1.25, 0.190, 0.182), (1.42, 0.200, 0.172), (1.52, 0.105, 0.095)], "field", 12, [0, 1, 3, 4])
    rings(m, [(0.995, 0.232, 0.200), (1.080, 0.202, 0.176)], "leather", 12)
    # Hair in a long braid, and a cap with a peak.
    ball(m, (0, 1.715, -0.025), (0.118, 0.120, 0.128), "hair", 12, 6, -0.75, 0.9)
    m.hose([(0.0, 1.66, -0.13), (0.02, 1.52, -0.19), (0.05, 1.32, -0.21), (0.07, 1.10, -0.23), (0.08, 0.94, -0.25)], 0.042, "hair", 6)
    with m.only(1):
        m.tube([0.078, 0.98, -0.245], [0.080, 0.94, -0.25], 0.050, "cloth_team", 6)
    rings(m, [(1.755, 0.124, 0.138), (1.82, 0.140, 0.152), (1.855, 0.125, 0.135, 0, -0.01), (1.875, 0.0, 0.0, 0, -0.01)], "field", 12, [0, 1, 3])
    rings(m, [(1.75, 0.127, 0.141), (1.785, 0.133, 0.147)], "cloth_team", 12)
    plate(m, [(-0.10, 1.765, 0.10), (0.10, 1.765, 0.10), (0.075, 1.745, 0.225), (-0.075, 1.745, 0.225)], 0.018, "leather")
    # A scarf in the colour of her side.
    tyre(m, (0, 1.53, 0.012), (0, 1, 0.12), 0.105, 0.052, "cloth_team", 12, 6)
    cloth(m, strip([(-0.06, 1.50, -0.10), (-0.16, 1.44, -0.30), (-0.22, 1.36, -0.46), (-0.34, 1.32, -0.62)][::-1], (0.10, 0.10, 0.08, 0.05), (0.5, 1, 0)), "cloth_team", None, (range(4), range(2)))
    with m.only(1):
        m.hose([(0.15, 1.50, 0.06), (0.05, 1.30, 0.175), (-0.14, 1.06, 0.13)], 0.018, "leather", 4)
        m.box([-0.17, 0.98, 0.10], [0.11, 0.13, 0.08], "leather", bottom=True, bevel=0.012)
    hand = np.array([0.56, 1.48, 0.34])
    arms = [Arm("right", (-0.30, 1.04, 0.16), (0.8, -0.2, 0.6), 0, (-1, -0.2, -0.5)), Arm("left", hand, (0.5, 0.25, 1), 0, (0.7, -1, 0))]
    sleeves(m, arms, "field", 0.066)
    _, joint, wrist = arms[1].joints
    m.tube(joint, wrist + (hand - wrist) * 0.6, 0.072, "leather", 8, thin=0.078)
    # The falcon. It looks ahead, and its wings are wider than she is.
    x, y, z = hand + [0.0, 0.20, 0.02]
    rows = [(-0.36, 0.035, -0.06), (-0.22, 0.060, -0.03), (0.0, 0.095, 0.02), (0.14, 0.080, 0.07), (0.22, 0.045, 0.10)]
    m.sheet([[(x + r * np.cos(t), y + h + r * np.sin(t), z + d) for t in np.linspace(0, 2 * np.pi, 8, endpoint=False)] for d, r, h in rows], "steel", True, 60)
    ball(m, (x, y + 0.155, z + 0.22), (0.066, 0.066, 0.080), "steel", 8, 5)
    m.tube([x, y + 0.145, z + 0.28], [x, y + 0.105, z + 0.37], 0.034, "brass", 5, thin=0.004)
    for s in (-1, 1):
        m.disc([x + s * 0.060, y + 0.170, z + 0.25], [s, 0.2, 0.5], 0.024, "lit_warm", 6)
        inner = [(x + s * 0.06, y + 0.07, z + 0.12), (x + s * 0.40, y + 0.30, z + 0.17), (x + s * 0.42, y + 0.27, z - 0.13), (x + s * 0.06, y + 0.03, z - 0.14)]
        plate(m, inner, 0.034, "team")
        for n, (long, back) in enumerate(((0.46, 0.02), (0.44, -0.11), (0.36, -0.22))):
            a = np.array([x + s * 0.40, y + 0.285 - 0.01 * n, z + 0.165 - 0.10 * n])
            b = a + [s * long, 0.10 - 0.05 * n, back - 0.05]
            plate(m, [a, b, b + [-s * 0.05, 0, -0.07], a + [0, 0, -0.115]], 0.022, "steel" if n != 1 else "glint")
        plate(m, [(x + s * 0.07, y + 0.04, z - 0.13), (x + s * 0.40, y + 0.262, z - 0.125), (x + s * 0.34, y + 0.20, z - 0.26), (x + s * 0.08, y + 0.01, z - 0.26)], 0.020, "glint")
        with m.only(1):
            m.hose([(x + s * 0.035, y - 0.05, z + 0.03), (x + s * 0.04, y - 0.12, z + 0.04), (x + s * 0.045, y - 0.13, z + 0.09)], 0.013, "brass", 4)
    plate(m, [(x - 0.05, y - 0.05, z - 0.30), (x + 0.05, y - 0.05, z - 0.30), (x + 0.12, y - 0.12, z - 0.58), (x - 0.12, y - 0.12, z - 0.58)], 0.022, "team")
    return Warrior(dressed(RIFLEMAN, "field"), m, arms, [*RIFLEMAN.pack, *HELMET, *TALK, *RIFLEMAN.pads], dye={"trunk": (0.170, 0.275, 0.268), "legs": (0.27, 0.22, 0.155)}, drop=vest)


MODELS = {"exo-ranger": (exo_ranger, "units"), "blade-dancer": (blade_dancer, "units"), "shield-bearer": (shield_bearer, "units"), "summit-guard": (summit_guard, "units"),
          "wind-rider": (wind_rider, "units"), "frost-walker": (frost_walker, "units"), "thunder-drummer": (thunder_drummer, "units"), "sand-conjurer": (sand_conjurer, "units"),
          "mole": (mole, "units"), "falconer": (falconer, "units")}
