"""Everything on wheels."""
import sys
from pathlib import Path

import numpy as np

import details as d
import parts
from kit import Forge

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
from trucks import drum, flank, prism, steps  # noqa: E402


def window(m, quad, a, b, rim=0.045, out=0.03):
    """Thick glass in a frame that stands out from its plate."""
    p = [d.on(quad, x, y, 0.012) for x, y in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    m.face(p, "glass")
    normal = np.cross(p[1] - p[0], p[3] - p[0])
    normal /= np.linalg.norm(normal)
    with m.only(0, 1):
        for k in range(4):
            s, t = p[k], p[(k + 1) % 4]
            side, along = np.cross(normal, t - s) / np.linalg.norm(t - s) * -rim, (t - s) / np.linalg.norm(t - s) * rim
            top = [s - along + side + normal * out, t + along + side + normal * out, t + normal * out, s + normal * out]
            low = [s - along + side - normal * 0.02, t + along + side - normal * 0.02, t, s]
            m.solid([top] + [[low[n], low[(n + 1) % 4], top[(n + 1) % 4], top[n]] for n in range(4)], "gun")
    m.bolts([(p[k] + p[(k + 1) % 4]) / 2 + (p[k] + p[(k + 1) % 4] - p[k - 1] - p[k - 2]) / np.linalg.norm(p[k] + p[(k + 1) % 4] - p[k - 1] - p[k - 2]) * rim * 0.5 + normal * out for k in range(4)], normal, 0.014)


def lightkeeper():
    """NATO's laser: an armoured hull on eight wheels, clad in blocks. A deep lens in a thick housing turns to whatever flies, and a flat radar turns over the crew."""
    m = Forge(1024, 6)
    rows = (2.42, 1.12, -1.42, -2.72)
    edge, roof = 1.42, 2.12
    m.box([0, 0.86, -0.15], [1.70, 0.66, 6.6], "dark", bottom=True)
    side = [[1.42, edge, 3.42], [1.42, edge, -3.70], [1.06, roof, -3.50], [1.06, roof, 1.92]]
    for _ in m.both("side"):
        for z in rows:
            d.wheel(m, 1.10, z)
            with m.only(0, 1), m.same("arm"):
                m.tube([0.7, 0.58, z], [0.95, 0.58, z], 0.13, "dark", 8, ends=False)
        flank(m, 3.42, -3.70, 0.76, edge, (1.32, 1.38, 1.42), [(z, 0.58, 0.665) for z in rows], "enamel", 0.55, 0.26)
        m.box([1.42, edge, -0.14], [0.09, 0.12, 7.02], "team", bottom=True, bevel=0.025)
        # Lower side: doors for tools between the wheels.
        for z, long in ((-0.15, 0.86),):
            low = [[1.40, 0.80, z + long / 2], [1.40, 0.80, z - long / 2], [1.42, 1.33, z - long / 2], [1.42, 1.33, z + long / 2]]
            with m.only(0, 1):
                top = d.plate(m, low, thick=0.045, material="pale", bevel=0.018, bolts=0.24)
            with m.baked():
                m.box([1.48, 1.08, z - 0.28], [0.05, 0.05, 0.16], "gun")
        steps(m, 1.36, (0.44, 0.66), -0.15, 0.6)
        # Upper side: a window for the crew, blocks, louvres of the cooler, and a locker behind.
        window(m, side, (0.285, 0.40), (0.42, 0.84))
        with m.only(0, 1):
            d.plate(m, side, (0.02, 0.262), (0.10, 0.62), 0.07, "enamel", 0.022, 0.26)
            for a in ((0.655, 0.815), (0.835, 0.985)):
                d.plate(m, side, a, (0.12, 0.88), 0.07, "enamel" if a[0] < 0.7 else "pale", 0.022, 0.26)
        m.outline([d.on(side, a, b) for a, b in ((0.265, 0.05), (0.43, 0.05), (0.43, 0.97), (0.265, 0.97))], 0.02, 0, 0.03)
        with m.baked():
            p = d.on(side, 0.41, 0.24, 0.03)
            m.box(p, [0.05, 0.05, 0.17], "gun")
        d.louvres(m, side, (0.47, 0.625), (0.18, 0.84), 7, 0.06)
        d.lamp(m, 1.02, 1.24, 3.42)
        with m.only(0, 1):
            m.hose([[0.60, 0.84, 3.50], [0.60, 0.78, 3.64], [0.60, 0.92, 3.68], [0.60, 0.98, 3.50]], 0.045, "gun", 7)
        # Smoke throwers at the corners of the roof.
        parts.smoke_launchers(m, 1.12, 2.10, 1.45, 1, 4)
        parts.aerial(m, 0.94, roof, -3.30, 1.5)
        with m.only(0, 1):
            parts.handrail(m, [[0.98, roof, -0.55], [0.98, roof, 0.75]], 0.10, 0.018, "grab")
    prism(m, [(3.42, edge, 1.42), (-3.70, edge, 1.42), (-3.50, roof, 1.06), (1.92, roof, 1.06)], "enamel", 0.05)
    m.face([[-1.32, 0.76, 3.42], [1.32, 0.76, 3.42], [1.42, edge, 3.42], [-1.42, edge, 3.42]], "enamel")
    m.face([[1.32, 0.76, -3.70], [-1.32, 0.76, -3.70], [-1.42, edge, -3.70], [1.42, edge, -3.70]], "enamel")
    nose = [[-1.42, edge, 3.42], [1.42, edge, 3.42], [1.06, roof, 1.92], [-1.06, roof, 1.92]]
    for a in ((0.13, 0.46), (0.54, 0.87)):
        window(m, nose, a, (0.56, 0.86), 0.055, 0.04)
    with m.only(0, 3):
        d.plate(m, nose, (0.20, 0.80), (0.08, 0.45), 0.06, "team", 0.022, 0.24)
    with m.baked():
        for x in (-0.55, 0.55):
            m.tube([x, 1.66, 2.98], [x + 0.30, 1.87, 2.56], 0.014, "gun", 6)    # wipers
    with m.only(0, 2):
        d.louvres(m, [[-0.62, 0.98, 3.44], [0.62, 0.98, 3.44], [0.62, 1.26, 3.44], [-0.62, 1.26, 3.44]], count=5, deep=0.05, material="gun")
    m.box([0, 0.80, 3.49], [2.5, 0.20, 0.22], "gun", bottom=True, bevel=0.045)
    m.weld([[-1.40, edge + 0.02, 3.42], [1.40, edge + 0.02, 3.42]], 0.02)
    # The roof: two hatches, seams, and a hump for the cooler at the back.
    for x in (-0.56, 0.56):
        d.hatch(m, x, roof, 1.40, 0.29, scopes=3)
    m.gap([[-1.03, roof + 0.002, 0.95], [1.03, roof + 0.002, 0.95]], [0, 1, 0], 0.035)
    m.gap([[-1.03, roof + 0.002, -0.55], [1.03, roof + 0.002, -0.55]], [0, 1, 0], 0.035)
    # Capacitors in a cradle behind the crew.
    m.box([0, roof + 0.10, 0.22], [1.90, 0.20, 1.22], "gun", bevel=0.03)
    for x in (-0.60, 0, 0.60):
        with m.same("capacitor"), m.only(0, 2):
            drum(m, x, roof + 0.36, [(-0.34, 0.14), (-0.30, 0.22), (-0.14, 0.22), (-0.14, 0.26), (0.58, 0.26), (0.58, 0.22), (0.74, 0.22), (0.78, 0.14)], ["gun", "gun", "copper", "copper", "copper", "gun", "gun"], 14, "gun", "gun")
            with m.baked():
                for z in np.linspace(-0.08, 0.52, 9):
                    drum(m, x, roof + 0.36, [(z - 0.022, 0.255), (z - 0.012, 0.285), (z + 0.012, 0.285), (z + 0.022, 0.255)], "copper", 24)
        with m.only(3):
            m.tube([x, roof + 0.36, -0.30], [x, roof + 0.36, 0.76], 0.25, "copper", 10)
    with m.only(0, 1):
        for x in (-0.60, 0.60):
            m.hose([[x, roof + 0.36, -0.30], [x, roof + 0.32, -0.46], [x * 0.9, roof + 0.05, -0.56]], 0.055, "rubber", 7)
    # Behind.
    with m.only(0, 2):
        m.box([0, 1.02, -3.72], [2.2, 0.16, 0.12], "gun", bottom=True, bevel=0.02)
        d.louvres(m, [[0.75, 1.17, -3.71], [-0.75, 1.17, -3.71], [-0.75, 1.40, -3.71], [0.75, 1.40, -3.71]], count=4, deep=0.05, material="gun")
    for x in (-1.05, 1.05):
        d.lamp(m, x, 1.24, -3.70, 0.20, 0.09, "red", -1, False)
    # The radar that finds the targets, on its mast in front.
    with m.only(0, 2):
        m.lathe([0, roof, 1.32], [(0.26, 0), (0.24, 0.14), (0.13, 0.20), (0.12, 0.72)], ["enamel", "enamel", "gun"], 14, cap="gun")
    with m.only(3):
        m.tube([0, roof, 1.32], [0, 2.8, 1.32], 0.12, "gun", 4, False, ends=False)
    m.part = 3
    m.box([0, 3.17, 1.32], [1.50, 0.76, 0.20], "team", bottom=True, bevel=0.045)
    m.box([0, 3.17, 1.44], [1.32, 0.60, 0.05], "gun", bottom=True, bevel=0.015)
    with m.baked():
        for x in np.linspace(-0.56, 0.56, 9):
            for y in np.linspace(2.96, 3.38, 4):
                m.box([x, y, 1.475], [0.09, 0.09, 0.03], "pale", bottom=True)
    m.bolts([[x, y, 1.425] for x in (-0.70, 0, 0.70) for y in (2.84, 3.50)], [0, 0, 1], 0.02)
    with m.only(0, 1):
        for y in (2.92, 3.08, 3.24, 3.40):
            with m.same("fin"):
                m.box([0, y, 1.17], [1.20, 0.05, 0.14], "gun", bottom=True)
    # What turns: a fork with thick arms.
    m.part = 1
    middle, y = -1.78, 3.18
    with m.only(0, 2):
        m.lathe([0, roof, middle], [(1.12, 0), (1.12, 0.08), (1.02, 0.12), (0.92, 0.30)], ["gun", "gun", "enamel"], 24, cap="shadow")
    m.bolts([[1.07 * np.cos(t), roof + 0.10, middle + 1.07 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 25)[:-1]], [0, 1, 0], 0.024)
    with m.only(3):
        m.lathe([0, roof, middle], [(1.10, 0), (0.92, 0.30)], "enamel", 16)
    for _ in m.both("arm"):
        arm = [(0.62, 2.40), (-0.66, 2.40), (-0.40, 3.52), (0.30, 3.52)]
        a = [[1.22, v, middle + z] for z, v in arm]
        b = [[0.92, v, middle + z] for z, v in arm]
        m.solid([a, b[::-1]] + [[b[(n + 1) % 4], a[(n + 1) % 4], a[n], b[n]] for n in range(4)], "enamel", 0.05)
        m.outline(a, 0.07, 0.24, 0.022)
        with m.only(0, 2):
            m.tube([1.18, y, middle - 0.03], [1.32, y, middle - 0.03], 0.25, "gun", 16, bevel=0.02)
            m.box([1.23, 2.70, middle], [0.06, 0.28, 0.84], "team", bottom=True, bevel=0.02)
        m.bolts([[1.32, y + 0.18 * np.cos(t), middle - 0.03 + 0.18 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 9)[:-1]], [1, 0, 0], 0.024)
        with m.only(0, 1):
            m.hose([[1.05, 2.46, middle - 0.60], [1.10, 2.80, middle - 0.78], [0.80, 3.05, middle - 0.72]], 0.05, "rubber", 7)
    # The housing: rings, cooling fins at the back, and the lens deep inside.
    at = lambda *profile: [(middle + z, r) for z, r in profile]
    with m.only(0, 2):
        drum(m, 0, y, at((-0.92, 0.30), (-0.86, 0.50), (-0.72, 0.60), (-0.10, 0.62)), "gun", 24, None, "gun")
        drum(m, 0, y, at((-0.10, 0.62), (-0.07, 0.84), (-0.02, 0.88), (0.42, 0.91), (0.46, 0.86), (0.60, 0.86), (0.64, 0.94), (0.96, 0.97), (1.04, 0.93), (1.04, 0.82)), ["enamel", "enamel", "enamel", "gun", "gun", "gun", "team", "enamel", "gun"], 24)
        drum(m, 0, y, at((1.04, 0.82), (0.88, 0.76), (0.88, 0.70), (0.66, 0.66), (0.66, 0.60), (0.46, 0.58)), ["gun", "steel", "dark", "steel", "dark"], 24)
        drum(m, 0, y, at((0.46, 0.58), (0.54, 0.36), (0.57, 0.0)), "blue_glow", 24)
    with m.only(3):
        drum(m, 0, y, at((-0.86, 0.45), (-0.10, 0.72)), "gun", 16, None, "gun")
        drum(m, 0, y, at((-0.10, 0.80), (0.42, 0.90), (0.64, 0.90), (1.04, 0.94), (1.04, 0.82)), ["enamel", "gun", "team", "gun"], 16)
        drum(m, 0, y, at((1.04, 0.82), (0.50, 0.58)), "dark", 16)
        m.disc([0, y, middle + 0.5], [0, 0, 1], 0.60, "blue_glow", 16)
    for z in (-0.74, -0.61, -0.48, -0.35, -0.22):
        with m.only(0, 1), m.same("cooling fin"):
            drum(m, 0, y, at((z, 0.60), (z, 0.80), (z + 0.045, 0.80), (z + 0.045, 0.60)), "steel", 24)
    for t in np.linspace(0, 2 * np.pi, 13)[:-1]:
        m.bolts([[0.875 * np.cos(t), y + 0.875 * np.sin(t), middle + 1.04]], [0, 0, 1], 0.022)
        m.gap([[0.895 * np.cos(t), y + 0.895 * np.sin(t), middle + 0.02], [0.91 * np.cos(t), y + 0.91 * np.sin(t), middle + 0.38]], [np.cos(t), np.sin(t), 0], 0.03) if t % 1.0 < 0.55 else None
    for x in (-0.34, 0.34):
        with m.only(0, 2), m.same("eye"):
            m.box([x, y + 0.94, middle + 0.20], [0.28, 0.24, 0.60], "gun", bevel=0.03)
            m.disc([x, y + 0.94, middle + 0.505], [0, 0, 1], 0.09, "lens", 12)
    m.part = 0
    return m


MODELS = {"lightkeeper": (lightkeeper, "units")}
