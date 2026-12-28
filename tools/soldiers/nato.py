"""The soldiers of NATO: smooth white plates over the cloth of their country, dark glass, blue light, and the colour of the side on
shoulders, helmet and pack."""
import numpy as np

import gear
from body import ARMS_L, ARMS_R, CLOAK, SKIRT, TORSO, Man
from rig import *  # noqa: F401,F403
from rig import CHEST, HEAD, HIPS, ITEM, PACK, UP, WEAPON, ARM_L, ARM_R, Bones, facing, pitch, roll, unit, yaw


def pads(m, material="team_plate", size=1.0, high=0.0, under="armour_dark"):
    """Plates over both shoulders: what one sees of a man from above."""
    b = m.bones
    for side, bone in ((1, ARM_L), (-1, ARM_R)):
        f = np.array([side, 1, 1.0])
        a, d = b.arm * f, b.down * f
        out = unit([side * 0.80, 0.60, 0])
        rows = []
        for along, lift, wide in ((-0.055, 0.082, 0.076), (0.005, 0.103 + high, 0.106), (0.065, 0.106 + high, 0.110), (0.125, 0.092, 0.092)):
            middle = a + d * along * size
            rows.append([middle + out * lift * size * np.cos(u) * (1 if abs(u) < 1.2 else 0.9) + np.array([0, 0, wide * size * np.sin(u)]) for u in np.linspace(-1.35, 1.35, 7)][::side])
        with m.of(bone):
            m.cloth(rows, material, 0, False, crease=70, far=(0, 1, 3), coarse=[0, 2, 4, 6])
            m.cloth([[p + (a - p) * 0.10 for p in row] for row in rows[::-1]], under, 0, False, crease=70, far=(0, 3), coarse=[0, 3, 6])
            with m.baked():
                m.hose([p * 1.0 for p in rows[3]], 0.006, under, 6)
                m.hose([rows[1][k] + out * 0.001 for k in range(7)], 0.004, "gap", 6)


def vest(m, plate="armour", cloth="webbing", radio=True, pouches=3):
    """Plates before chest and back, with bags below."""
    up = np.array([0, m.bones.stilts, 0])
    with m.of(TORSO):
        m.skin([up + [0, 1.10, 0], up + [0, 1.17, 0.001], up + [0, 1.30, -0.001], up + [0, 1.40, -0.008]], [(0.176, 0.136), (0.180, 0.140), (0.201, 0.150), (0.196, 0.142)], cloth, 14, 2.7, far=(0, 2, 3))
    with m.of(CHEST):
        m.plate(up + [0, 1.330, 0.150], [0.142, 0.115, 0.050], plate, (0, 0.10, 1), 3.2)
        m.plate(up + [0, 1.330, -0.150], [0.145, 0.135, 0.044], plate, (0, 0.05, -1), 3.2)
        with m.baked():
            m.hose([up + [x, 1.300 + 0.35 * abs(x), 0.181 - 1.0 * x * x] for x in np.linspace(-0.11, 0.11, 7)], 0.005, "gap", 6)
            m.hose([up + [0, 1.302, 0.182], up + [0, 1.42, 0.170]], 0.005, "gap", 6)
        if radio:
            m.box(up + [0.088, 1.395, 0.176], [0.052, 0.078, 0.032], "gun_black", bottom=True, bevel=0.008)
            m.disc(up + [0.088, 1.405, 0.1925], [0, 0, 1], 0.012, "glow_blue", 6)
    m.straps(cloth, x=0.104)
    with m.of(TORSO):
        for x in np.linspace(-0.098, 0.098, pouches) if pouches else ():
            m.bag(up + [x, 1.130, 0.158 - 1.3 * x * x], (0.080, 0.122, 0.054), cloth, yaw(x * 2.4))


def helmet_new(m, shell="armour", mark="team_plate", glass="visor", ears=True, lamp=True, wide=0.140):
    """A smooth white helmet with ears, a lamp, and a stripe of the side from front to back."""
    b = m.bones
    with m.of(HEAD), m.turned(b.neck, np.eye(3)):
        m.helmet(shell, wide, 0.160, 0.312, 0.190, 0.098, 0.112, flat=0.66, back_out=0.05)
        m.band(mark, 0.036, 0.318, 0.164, flat=0.66, low=0.150)
        if ears:
            for side in (-1, 1):
                with m.same("ear"):
                    m.tube([side * 0.088, 0.140, -0.010], [side * 0.146, 0.140, -0.010], 0.047, "armour_dark", 10, bevel=0.012)
                with m.baked():
                    m.tube([side * 0.140, 0.140, -0.010], [side * 0.150, 0.140, -0.010], 0.024, "armour", 12)
            m.hose([[0.130, 0.120, 0.020], [0.112, 0.070, 0.085], [0.050, 0.055, 0.130]], 0.008, "gun_black", 5)
        if lamp:
            m.box([-0.120, 0.232, 0.060], [0.036, 0.040, 0.085], "gun_black", bottom=True, bevel=0.008)
            m.disc([-0.120, 0.232, 0.1035], [0, 0, 1], 0.015, "glow_white", 8)
        if glass:
            m.goggles(glass, y=0.150, high=0.036)


def riflemen():
    """Three who fight together: the leader with his radio, one with a machine gun's belt pack, one with a bag for the wounded."""
    m = Man(91)
    m.trousers("coat", "boots", knee="armour", shin="armour", bags=-1)
    m.torso("coat")
    m.sleeves("coat", "glove", forearm="armour", elbow="armour_dark")
    vest(m)
    m.belt()
    m.face(glasses=None)
    helmet_new(m)
    pads(m)
    gear.pack(m, (0.31, 0.36, 0.145), "armour_grey", (0, 1.30, -0.245), roll_of="team", pockets=True)
    with m.just(1):
        gear.aerial(m, (0.13, 1.46, -0.27), 0.62, flag="glow_blue")
        with m.of(PACK):
            m.box([0.0, 1.33, -0.350], [0.20, 0.24, 0.070], "gun_black", bottom=True, bevel=0.016)
    with m.just(2):
        with m.of(PACK):
            m.box([-0.215, 1.235, -0.22], [0.115, 0.23, 0.16], "gunmetal", bottom=True, bevel=0.018)
    with m.just(3):
        with m.of(PACK):
            m.box([0, 1.29, -0.350], [0.24, 0.20, 0.080], "armour", bottom=True, bevel=0.022)
            m.box([0, 1.29, -0.392], [0.030, 0.100, 0.006], "glow_blue")
    gear.rifle_new(m)
    return m


MEN = {"riflemen": riflemen}
