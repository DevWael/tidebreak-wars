"""Everything on wheels, and the hovercraft."""
import sys
from pathlib import Path

import numpy as np

import details as d
import gear as g
import paints
import model_parts as parts
from kit import Forge
from make_models import UP, smooth, unit

sys.path.insert(0, str(Path(__file__).resolve().parent.parent.parent / "models"))
from trucks import drum, flank, prism, steps  # noqa: E402


def window(m, quad, a, b, rim=0.045, out=0.03, glass="glass"):
    """Thick glass in a frame that stands out from its plate."""
    p = [d.on(quad, x, y, 0.012) for x, y in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    m.face(p, glass)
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
    m.told = True
    m.lighter = True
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
    # Doors around the light, as on a lamp of the stage: they keep it off the crew, and one knows it by them from afar.
    for k, (t, wide, long) in enumerate(((np.pi / 2, 0.62, 0.86), (0.06, 0.52, 0.74), (np.pi - 0.06, 0.52, 0.74))):
        out, along = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0])
        root = np.array([0, y, middle + 1.02]) + out * 0.98
        way = unit(out * 0.62 + np.array([0, 0, 0.78]))
        thick = np.cross(along, way) * 0.03
        q = [root - along * wide, root + along * wide, root + way * long + along * wide * 1.22, root + way * long - along * wide * 1.22]
        a, b = [p + thick for p in q], [p - thick for p in q]
        inside = float(thick @ out) < 0
        m.solid([a, b[::-1]] + [[b[n], b[(n + 1) % 4], a[(n + 1) % 4], a[n]] for n in range(4)], ["gun" if inside else "team", "team" if inside else "gun"] + ["gun"] * 4, 0.012)
        with m.only(0, 1):
            m.tube(root - along * wide * 0.9, root + along * wide * 0.9, 0.045, "gun", 8)
            for e in (-0.6, 0.6):
                m.beam(root + along * wide * e - out * 0.02 + [0, 0, -0.16], root + along * wide * e + way * long * 0.62 + (thick if not inside else -thick) * 1.6, 0.05, "gun")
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
    keeper_gear(m, side, nose, roof, middle, y)
    return m


def keeper_gear(m, side, nose, roof, middle, y):
    """Whoever keeps a light has time: a chair, a kettle, a broom, and a bird that sits on the radar."""
    for s in (1, -1):
        wall = side if s > 0 else [[-x, h, z] for x, h, z in (side[1], side[0], side[3], side[2])]
        way, a = unit(np.cross(np.subtract(wall[1], wall[0]), np.subtract(wall[3], wall[0]))), (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(wall, a(0.735), 0.50, 0.071), way, 0.56), m.sign("habit" if s < 0 else "joke", d.on(wall, a(0.910), 0.50, 0.071), way, 0.52)
        m.sign("tally" if s > 0 else "chalk", d.on(wall, a(0.14), 0.36, 0.071), way, 0.34)
        g.rope(m, [d.on(wall, a(t), h, 0.06) for t, h in ((0.45, 0.06), (0.54, 0.02), (0.63, 0.08), (0.80, 0.02), (0.97, 0.06))], 0.024)
        for t in (0.03, 0.97):
            g.eye(m, d.on(wall, a(t), 0.72, 0.01), way, (0, 0, 1), 0.065, 0.022)
        g.hinge(m, d.on(wall, a(0.268), 0.22), np.subtract(wall[3], wall[0]), way, 0.14), g.hinge(m, d.on(wall, a(0.268), 0.80), np.subtract(wall[3], wall[0]), way, 0.14)
        # Below: a shelf with cans on one side, a box on the other, steps, flaps behind the wheels.
        m.sign("wrench", [s * 1.462, 1.06, 0.06], [s, 0, 0], 0.30), m.sign("arrows", [s * 1.395, 1.12, 3.16], [s, 0, 0], 0.18), m.sign("patch", [s * 1.40, 1.10, -2.08], [s, 0, 0], 0.32, turned=0.05)
        g.rung(m, [s * 1.40, 0.84, 1.76], [s, 0, 0]), g.mudflap(m, s * 1.10, 0.34, 0.92, -3.46, 0.46), g.mudflap(m, s * 1.10, 0.34, 0.90, 0.42, 0.46)
        m.tread([s * 1.4, 1.42, -0.15], 0.5, 0.6), m.tread([s * 1.0, roof, 0.9], 0.5, 0.5), m.tread(d.on(wall, a(0.35), 0.95), 0.4, 0.5)
        for z in (0.95, -3.40):
            g.eye(m, [s * 0.92, roof, z], UP, (0, 0, 1), 0.06, 0.02)
    ahead = unit(np.cross(np.subtract(nose[1], nose[0]), np.subtract(nose[3], nose[0])))
    m.sign("number", d.on(nose, 0.35, 0.27, 0.061), ahead, 0.44, on="team"), m.sign("weight", d.on(nose, 0.66, 0.27, 0.061), ahead, 0.26, on="team")
    g.eye(m, d.on(nose, 0.10, 0.28), ahead, (0, 1, 0), 0.07, 0.024)
    g.shovel(m, d.on(nose, 0.90, 0.10), d.on(nose, 0.88, 0.94), ahead), g.rope(m, [[-0.60, 0.92, 3.66], [-0.3, 0.76, 3.70], [0.3, 0.76, 3.70], [0.60, 0.92, 3.66]], 0.026)
    for x in (-0.62, 0.62):
        g.eye(m, [x, 0.80, 3.60], [0, 0, 1], (1, 0, 0), 0.08, 0.026)
    # On the roof between the hatches: a roll, a kettle; behind the light a wheel and a box.
    d.roll(m, [-0.92, roof + 0.12, 0.98], [-0.92, roof + 0.12, 0.50], 0.09, "keeper roll", 2)
    with g.near(m):
        m.lathe([0.90, roof, 1.02], [(0.09, 0), (0.11, 0.06), (0.09, 0.14), (0.05, 0.17), (0.012, 0.20)], "steel", 10, cap="gun")
        m.tube([0.90, roof + 0.08, 1.12], [0.90, roof + 0.16, 1.21], 0.022, "steel", 5, thin=0.014)
    m.sign("hot", [0.0, 1.00, -3.785], [0, 0, -1], 0.13)
    m.sign("number", [0.96, 1.02, -3.705], [0, 0, -1], 0.36)
    m.part = 3
    for x in (-0.52, 0.52):
        m.sign("chalk" if x > 0 else "hands", [x, 3.32, 1.215], [0, 0, -1], 0.24, on="team")
    with g.near(m):    # the bird
        m.tube([0.50, 3.62, 1.26], [0.50, 3.66, 1.42], 0.055, "plain", 8, thin=0.035), m.tube([0.50, 3.63, 1.26], [0.50, 3.62, 1.12], 0.045, "shadow", 6, thin=0.012)
        m.lathe([0.50, 3.66, 1.42], [(0.03, 0), (0.042, 0.03), (0.02, 0.07)], "plain", 8, cap="plain"), m.tube([0.50, 3.695, 1.45], [0.50, 3.69, 1.51], 0.012, "yellow", 4, thin=0.003)
    m.part = 1
    for s in (1, -1):
        m.sign("power", [s * 1.222, 2.95, middle - 0.36], [s, 0, 0], 0.24), m.sign("nostep", [s * 1.222, 3.36, middle + 0.02], [s, 0, 0], 0.18) if s > 0 else None
        m.sign("tally" if s < 0 else "number", np.array([s * 0.905, y, middle + 0.24]), [s, 0, 0], 0.34)
        for t in (0.5, -0.5):
            n = np.array([s * np.cos(t), np.sin(t), 0])
            g.grab(m, np.array([0, y, middle + 0.72]) + n * 0.95, np.array([0, y, middle + 0.90]) + n * 0.965, 0.05, 0.013, n)
        m.tread([s * 1.1, 2.4, middle], 0.5, 0.5)
    m.part = 0


def sky_glass(s):
    """Glass that mirrors the sky, lighter towards the top. The shader takes strong blue for the colour of the side and anything light for paint, so it is neither: its red stays well below what counts as paint."""
    up = smooth(0.1, 1.0, s.b / np.maximum(s.high, 0.01))[..., None]
    return np.array([0.014, 0.080, 0.100]) * (1 - up) + np.array([0.024, 0.170, 0.208]) * up, 0.16, 0.2, 0, 0


paints.Paint.sky_glass = staticmethod(sky_glass)
paints.SOFT.add("sky_glass")


def lance(m, x, y, start, end, thick, rings, sides=12):
    """The gun of NATO: a dark barrel with glowing rings and a pale block at its mouth. For any side."""
    drum(m, x, y, [(start, thick), (end - 0.1, thick * 0.92)], "gun", sides)
    for z in rings:
        with m.same(f"lance ring {thick}"):
            m.place(x, y, z)
            drum(m, 0, 0, [(-0.14, thick), (-0.13, thick * 1.42), (-0.065, thick * 1.46)], "gun", sides)
            drum(m, 0, 0, [(-0.065, thick * 1.42), (0.065, thick * 1.42)], "blue_glow", sides)
            drum(m, 0, 0, [(0.065, thick * 1.46), (0.13, thick * 1.42), (0.14, thick)], "gun", sides)
            m.place()
    m.box([x, y, end - 0.24], [thick * 2.7, thick * 2.3, 0.48], "enamel", bottom=True, bevel=0.025)
    m.disc([x, y, end + 0.006], [0, 0, 1], thick * 0.75, "black", 10)
    with m.baked():
        for z in (end - 0.34, end - 0.20):
            m.box([x, y, z], [thick * 2.85, thick * 1.1, 0.05], "black", bottom=True)
            m.box([x, y, z], [thick * 1.5, thick * 2.45, 0.05], "black", bottom=True)


def skiff_lancer():
    """NATO's hovercraft: a pointed white deck on a fat black cushion, a cabin of dark glass, a Lance on each side and one large fan in a ring."""
    m = Forge(1024, 43)
    m.told = True
    m.lighter = True
    m.dusty = False    # it hangs over the ground and blows the dust away
    half = [(0.62, 3.58), (1.40, 2.86), (1.90, 1.62), (1.92, -2.92), (1.48, -3.48)]
    outline = [*half, *[(-x, z) for x, z in half[::-1]]]
    ring = lambda inside, y: [[x * (1 - inside / 1.92), y, z * (1 - inside / 3.5)] for x, z in outline]
    # The cushion: it bulges, and has a fold between every two of its pockets.
    with m.only(2, 3):
        m.sheet([ring(0.20, 0.02), ring(0.02, 0.16), ring(0.0, 0.34), ring(0.10, 0.52), ring(0.26, 0.62)], "rubber", True, 60, coarse=([0, 2, 4], range(11)))
    # From near it is what it is: a bag above, and below it fingers of rubber side by side, each blown up on its own.
    corners = np.array(outline)
    steps, places = np.linalg.norm(np.roll(corners, -1, 0) - corners, axis=1), []
    for a, b, long in zip(corners, np.roll(corners, -1, 0), steps):
        count = max(2, int(round(long / 0.36)))
        places += [(a + (b - a) * (n + q) / count, unit(np.array([(b - a)[1], -(b - a)[0]])), h) for n in range(count) for q, h in ((0.0, 0.0), (0.25, 0.75), (0.5, 1.0), (0.75, 0.75))]
    way_out = 1 if places[0][1] @ places[0][0] > 0 else -1
    row = lambda y, back, blown: [[p[0] + n[0] * way_out * (blown * h - back), y, p[1] + n[1] * way_out * (blown * h - back)] for p, n, h in places]
    with m.only(0, 1):
        m.sheet([row(0.0, 0.16, 0.10), row(0.13, 0.08, 0.15), row(0.28, 0.05, 0.13), row(0.40, 0.09, 0.05)], "rubber", True, 50)
        m.sheet([row(0.38, 0.05, 0.0), row(0.42, 0.0, 0.0), row(0.54, 0.02, 0.0), row(0.62, 0.20, 0.0)], "rubber", True, 40)
        m.hose(row(0.40, 0.0, 0.0)[::2] + row(0.40, 0.0, 0.0)[:1], 0.026, "gun", 5)
    with m.baked():
        low, wide, high = (np.array(ring(*r)) for r in ((0.16, 0.0), (-0.05, 0.27), (0.14, 0.60)))
        for k in range(len(outline)):
            a, b = k, (k + 1) % len(outline)
            count = max(2, int(np.linalg.norm(wide[a] - wide[b]) / 0.30))
            for t in np.arange(count) / count:
                m.hose([r[a] * (1 - t) + r[b] * t for r in (low, wide, high)], 0.055, "rubber", 8)
    # The deck: a clean edge that slopes in, and a dark rubbing strake under it.
    rim = lambda inside: [(p[0], p[2]) for p in ring(inside, 0)]
    m.slab(rim(0.10), 0.58, 0.70, "gun", bevel=0.02)
    m.slab(rim(0.14), 0.70, 0.96, "enamel", high=rim(0.42), bevel=0.035)
    m.gap([[x, 0.965, z] for x, z in rim(0.56)], [0, 1, 0], 0.03, closed=True)
    m.row([1.50, 0.96, 1.2], [1.50, 0.96, -1.5], [0, 1, 0], 0.24, 0.02)
    m.row([-1.50, 0.96, 1.2], [-1.50, 0.96, -1.5], [0, 1, 0], 0.24, 0.02)
    # A dark floor around the fan, so that its ring stands out.
    m.slab([(1.40, -1.62), (1.40, -2.66), (1.10, -3.04), (-1.10, -3.04), (-1.40, -2.66), (-1.40, -1.62)], 0.95, 1.00, "gun")
    # The cabin: a wedge, nearly all of it glass.
    prism(m, [(2.44, 0.95, 0.52), (-1.30, 0.95, 0.67), (-1.12, 1.66, 0.58), (0.62, 1.74, 0.56)], "enamel", 0.04)
    front = [[-0.52, 0.95, 2.44], [0.52, 0.95, 2.44], [0.56, 1.74, 0.62], [-0.56, 1.74, 0.62]]
    for a in ((0.07, 0.475), (0.525, 0.93)):
        window(m, front, a, (0.10, 0.95), 0.045, 0.035, "sky_glass")
    for _ in m.both("side"):
        side = [[0.52, 0.95, 2.44], [0.67, 0.95, -1.30], [0.58, 1.66, -1.12], [0.56, 1.74, 0.62]]
        window(m, side, (0.22, 0.50), (0.38, 0.88), 0.04, 0.03, "sky_glass")
        # The guns in their long pods. Each pod stands free on two short feet, with a lid in team colour.
        x = 0.98
        with m.only(0, 2):
            for z in (0.75, -0.75):
                m.box([x, 1.05, z], [0.30, 0.24, 0.42], "gun")
        body = [(0.27, 1.15), (0.27, 1.52), (0.17, 1.72), (-0.17, 1.72), (-0.27, 1.52), (-0.27, 1.15)]
        rows = [[[x + a * w, 1.44 + (b - 1.44) * w, z] for a, b in body] for z, w in ((-1.36, 0.72), (-1.10, 1.0), (1.02, 1.0), (1.48, 0.70))]
        m.loft(rows, "enamel", crease=15, coarse=(range(4), range(6)))
        m.slab([(x + 0.21, 1.06), (x + 0.21, -1.12), (x - 0.21, -1.12), (x - 0.21, 1.06)], 1.70, 1.78, "team", bevel=0.025)
        m.gap([[x - 0.20, 1.783, -0.35], [x + 0.20, 1.783, -0.35]], [0, 1, 0], 0.03)
        m.row([x + 0.15, 1.78, 0.96], [x + 0.15, 1.78, -1.02], [0, 1, 0], 0.22, 0.017)
        lance(m, x - 0.06, 1.46, 1.40, 3.0, 0.125, (1.86, 2.26))
        # Lamps, bollards and a rail at the side of the deck.
        d.lamp(m, 0.62, 0.90, 3.10, 0.22, 0.10, bars=False)
        with m.only(0, 1):
            parts.handrail(m, [[1.60, 0.96, 1.30], [1.62, 0.96, 0.1], [1.62, 0.96, -1.2]], 0.26, 0.018, "rail")
        with m.only(0, 1), m.same("bollard"):
            m.tube([1.18, 0.95, 2.34], [1.18, 1.08, 2.34], 0.055, "gun", 8)
        d.crate(m, 1.45, 0.98, -1.86, (0.34, 0.30, 0.52), "canvas")
        # The rudders behind the fan.
        m.solid([[[0.46, 1.12, -3.06], [0.46, 1.12, -3.44], [0.46, 2.86, -3.44], [0.46, 2.86, -3.16]], [[0.38, 1.12, -3.44], [0.38, 1.12, -3.06], [0.38, 2.86, -3.16], [0.38, 2.86, -3.44]],
                 [[0.38, 1.12, -3.06], [0.46, 1.12, -3.06], [0.46, 2.86, -3.16], [0.38, 2.86, -3.16]], [[0.46, 1.12, -3.44], [0.38, 1.12, -3.44], [0.38, 2.86, -3.44], [0.46, 2.86, -3.44]],
                 [[0.38, 2.86, -3.16], [0.46, 2.86, -3.16], [0.46, 2.86, -3.44], [0.38, 2.86, -3.44]]], "enamel", 0.015)
        parts.aerial(m, 0.40, 1.66, -0.95, 1.1, (0.05, -0.2))
    # An arch over the cabin with the radar, four lamps and a wing.
    for side in (-1, 1):
        with m.only(0, 2):
            m.beam([side * 0.70, 0.95, -0.78], [side * 0.60, 2.52, -1.16], 0.10, "enamel"), m.beam([side * 0.70, 0.95, -1.30], [side * 0.62, 2.10, -1.12], 0.06, "gun")
        with m.only(0, 1):
            for x in (0.22, 0.46):
                m.tube([side * x, 2.70, -1.24], [side * x, 2.70, -1.02], 0.085, "gun", 9), m.disc([side * x, 2.70, -1.015], [0, 0, 1], 0.07, "white_lamp", 9)
    m.box([0, 2.56, -1.18], [1.62, 0.10, 0.46], "team", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.tube([0, 2.6, -1.22], [0, 2.86, -1.22], 0.07, "gun", 8), m.box([0, 2.92, -1.22], [0.98, 0.13, 0.15], "enamel", bottom=True, bevel=0.03)
    m.gap([[-0.50, 1.735, 0.10], [0.50, 1.735, 0.10]], [0, 1, 0], 0.03)
    d.hatch(m, 0, 1.70, -0.42, 0.25, scopes=0)
    # The engine behind the cabin, and its shaft.
    m.box([0, 1.36, -1.62], [0.96, 0.82, 0.62], "gun", bevel=0.05, taper=(0.8, 0.9))
    d.louvres(m, [[-0.32, 1.775, -1.40], [0.32, 1.775, -1.40], [0.32, 1.775, -1.84], [-0.32, 1.775, -1.84]], count=5, deep=0.05, frame=0.04, material="steel")
    # The ring of the fan, thick enough to be the first thing that one sees.
    y = 2.10
    with m.only(0, 2):
        drum(m, 0, y, [(-2.98, 0.97), (-2.94, 1.05), (-2.62, 1.15), (-2.02, 1.16), (-1.88, 1.10), (-1.86, 0.98)], "team", 28)
        drum(m, 0, y, [(-1.86, 0.98), (-2.0, 0.95), (-2.98, 0.97)], "gun", 28)
    with m.only(3):
        drum(m, 0, y, [(-2.96, 1.0), (-2.62, 1.15), (-2.02, 1.16), (-1.86, 0.98)], "team", 28)
        drum(m, 0, y, [(-1.86, 0.98), (-2.96, 1.0)], "gun", 28)
    # A cage in front of the blades, and pipes from the engine to the guns: only from very near.
    with m.only(0), m.thin():
        for r in (0.38, 0.68):
            m.hose([[r * np.cos(t), y + r * np.sin(t), -1.93] for t in np.linspace(0, 2 * np.pi, 17)], 0.014, "steel", 5)
        for side in (-1, 1):
            m.hose([[side * a, b, c] for a, b, c in ((0.40, 1.20, -1.60), (0.62, 1.10, -1.66), (0.86, 1.16, -1.58), (0.96, 1.36, -1.44), (0.98, 1.44, -1.30))], 0.05, "rubber", 8)
    for t in np.linspace(0, 2 * np.pi, 9)[:-1] + 0.2:
        m.gap([[1.163 * np.cos(t), y + 1.163 * np.sin(t), -2.02], [1.153 * np.cos(t), y + 1.153 * np.sin(t), -2.62]], [np.cos(t), np.sin(t), 0], 0.03)
    with m.only(0, 2):
        for t in np.pi * np.array([0.5, 7 / 6, 11 / 6]):
            m.tube([0.15 * np.cos(t), y + 0.15 * np.sin(t), -1.98], [0.97 * np.cos(t), y + 0.97 * np.sin(t), -1.98], 0.04, "enamel", 6, ends=False)
    m.box([0, 1.05, -2.42], [1.10, 0.24, 0.84], "enamel", bevel=0.03, taper=(0.7, 1))
    m.part = 3
    drum(m, 0, y, [(-2.52, 0.17), (-2.14, 0.17), (-2.05, 0.10), (-2.02, 0.001)], "enamel", 12, None, "gun")
    for t in np.linspace(0, 2 * np.pi, 6)[:-1]:
        c, s = np.cos(t), np.sin(t)
        at = lambda r, a, z: [r * c - a * s, y + r * s + a * c, z]
        with m.same("blade"):
            blade = [at(0.12, -0.08, -2.40), at(0.55, -0.20, -2.42), at(0.91, -0.14, -2.36), at(0.91, 0.12, -2.24), at(0.55, 0.15, -2.18), at(0.12, 0.08, -2.22)]
            m.face(blade, "steel")
            m.face(blade[::-1], "steel")
    m.part = 0
    skiff_gear(m, outline)
    return m


def skiff_gear(m, outline):
    """A boat and a tank at once: ropes, a hook, rings of cork, an anchor, a rod to fish with."""
    for s in (1, -1):
        # Straps of canvas that hold the cushion, a patch from the last reef, and tyres as fenders.
        for z in (1.30, 0.40, -0.50, -1.40, -2.30):
            with m.only(0, 1):
                m.hose([[s * 1.80, 0.60, z], [s * 1.935, 0.36, z], [s * 1.86, 0.14, z]], 0.026, "strap", 4)
        for z in (0.85, -1.85):
            at_, n = np.array([s * 1.90, 0.52, z]), np.array([s, 0, 0])
            with g.near(m):
                m.hose([at_ + n * 0.06 + np.array([0, np.cos(t), np.sin(t)]) * 0.17 for t in np.linspace(0, 2 * np.pi, 11)], 0.062, "tread", 6)
            with m.only(0, 0):
                m.hose([at_ + n * 0.06 + [0, 0.17, 0], [s * 1.66, 0.97, z]], 0.014, "rope", 4)
        pod = [[s * 1.25, 1.15, 1.02], [s * 1.25, 1.15, -1.10], [s * 1.25, 1.52, -1.10], [s * 1.25, 1.52, 1.02]]
        pod = pod if s > 0 else [pod[1], pod[0], pod[3], pod[2]]
        a = (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(pod, a(0.22), 0.48), [s, 0, 0], 0.42), m.sign("habit" if s < 0 else "joke", d.on(pod, a(0.52), 0.50), [s, 0, 0], 0.36), m.sign("tally" if s > 0 else "chalk", d.on(pod, a(0.82), 0.48), [s, 0, 0], 0.34)
        for t in (0.37, 0.68):
            m.gap([d.on(pod, t, 0.04), d.on(pod, t, 0.96)], [s, 0, 0], 0.025)
        for t in (0.06, 0.94):
            m.row(d.on(pod, t, 0.10), d.on(pod, t, 0.90), [s, 0, 0], 0.10, 0.014)
        for z in (0.80, -0.92):
            g.grab(m, [s * 1.255, 1.60, z - 0.10], [s * 1.255, 1.60, z + 0.10], 0.05, 0.012, unit([s, 0.6, 0]))
            g.hinge(m, [s * 1.20, 1.715, z * 0.55], [0, 0, 1], unit([s, 0.6, 0]), 0.16)
        m.sign("nostep", [s * 0.98, 1.785, -0.72], UP, 0.24, (0, 0, 1), on="team"), m.sign("hot", [s * 0.98, 1.785, 0.62], UP, 0.22, (0, 0, 1), on="team")
        # The deck: ropes on their bollards, plates against slipping, steps, a boat hook.
        g.coil(m, s * 1.18, 0.965, 2.02, 0.15, 3, 0.022, "skiff coil"), g.eye(m, [s * 1.60, 0.965, 1.72], UP, (0, 0, 1), 0.06, 0.02), g.eye(m, [s * 1.62, 0.965, -2.40], UP, (0, 0, 1), 0.06, 0.02)
        m.tread([s * 1.45, 0.96, 0.3], 0.5, 0.6), m.tread([s * 0.6, 0.96, 2.9], 0.5, 0.5), m.tread([s * 1.4, 0.96, -1.3], 0.5, 0.5)
        m.sign("step", [s * 1.44, 0.967, 0.62], UP, 0.24, (0, 0, 1))
        for z in np.arange(-0.9, 1.3, 0.16):
            with m.baked():
                m.box([s * 1.42, 0.965, z], [0.20, 0.022, 0.05], "enamel")
    g.shovel(m, [1.545, 0.965, -1.30], [1.545, 0.965, 0.90], UP, "bar"), g.flask(m, [-0.52, 1.06, -1.22], [-0.52, 1.06, -0.86], 0.06)
    # A ring of cork on each side of the cabin, a net, a can, and an anchor on the bow.
    for s in (1, -1):
        c, n = np.array([s * 0.655, 1.34, -0.72]), unit([s, 0.12, 0])
        with g.near(m):
            m.hose([c + n * 0.05 + np.array([0, np.cos(t), np.sin(t)]) * 0.155 for t in np.linspace(0, 2 * np.pi, 11)], 0.046, "red" if s > 0 else "yellow", 6)
        m.tread([s * 0.6, 1.66, -0.5], 0.3, 0.4)
    with m.only(0, 1):
        m.tube([0, 1.00, 2.62], [0, 1.00, 3.20], 0.028, "gun", 6)
        m.hose([[-0.20, 1.00, 3.02], [-0.15, 1.00, 3.17], [0, 1.00, 3.24], [0.15, 1.00, 3.17], [0.20, 1.00, 3.02]], 0.032, "gun", 5)
        m.tube([-0.13, 1.00, 2.70], [0.13, 1.00, 2.70], 0.020, "gun", 5)
    g.rope(m, [[0, 1.0, 2.62], [0.18, 0.99, 2.50], [0.42, 0.99, 2.64], [0.34, 0.99, 2.82], [0.55, 0.99, 2.94], [0.80, 1.0, 2.60], [1.18, 1.04, 2.34]], 0.018)
    m.sign("number", [-0.52, 0.968, 2.86], UP, 0.44, (0, 0, -1)), m.sign("lift", [0.60, 0.967, 3.18], UP, 0.22, (0, 0, 1))
    # The cabin: a rail and a lamp on its roof. The engine: a can, soot, oil.
    with m.only(0, 1), m.thin():
        m.hose([[-0.42, 1.73, 0.40], [-0.42, 1.84, 0.36], [0.42, 1.84, 0.36], [0.42, 1.73, 0.40]], 0.016, "gun", 5)
    with g.near(m):
        m.tube([0.22, 1.88, 0.34], [0.22, 1.88, 0.46], 0.075, "gun", 8), m.disc([0.22, 1.88, 0.462], [0, 0, 1], 0.06, "white_lamp", 8)
    g.jerry(m, 0.62, 0.98, -1.86, np.pi / 2, "pale"), g.jerry(m, -0.62, 0.98, -1.86, np.pi / 2, "plain")
    m.sign("oil", [0.86, 1.004, -2.40], UP, 0.34, (0, 0, 1))
    for t in (0.55, np.pi - 0.55):
        n = np.array([np.cos(t), np.sin(t), 0])
        m.sign("arrows", np.array([0, 2.10, -2.32]) + n * 1.168, n, 0.18, (0, 0, 1), on="team")


MODELS = {"lightkeeper": (lightkeeper, "units"), "skiff-lancer": (skiff_lancer, "units")}
