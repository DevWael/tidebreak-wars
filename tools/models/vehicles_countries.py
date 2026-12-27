"""The ten vehicles of the big arsenal that one country has for itself, and the small gun that the Workshop Walker puts up. Their pieces are those of vehicles.py."""
import numpy as np

import shapes
from make_models import noise
from shapes import Finish, Fine
import parts
from trucks import arc, axles, drum, fan, frame, pane, prism, ram, stack, torus, tyre
from vehicles import ball, barrel, leg, plate_up, running_gear, tank_hull


def clay(s):
    """Fired clay with traces of old paint in the grooves."""
    return np.array([0.50, 0.33, 0.215]) * (0.68 + 0.5 * noise(s.P, 0.35, 61))[..., None] * (0.6 + 0.4 * np.clip(s.edge / 0.05, 0, 1))[..., None], 0.9, 0.0, 0, 0.01 * noise(s.P, 0.05, 62)


def gold(s):
    return np.array([0.62, 0.43, 0.13]) * (0.75 + 0.4 * noise(s.P, 0.2, 63))[..., None], 0.32, 0.9, 0, 0


def facets(s):
    """Mirror work: small pieces of mirror in triangles, each a little different."""
    size = 0.26
    x, y = s.a / size, s.b / size
    cell = np.floor(x) * 13.7 + np.floor(y) * 7.3 + ((x % 1) + (y % 1) > 1) * 3.1
    shine = (np.sin(cell * 12.9898) * 43758.5) % 1
    line = np.minimum(np.minimum(np.abs((x + 0.5) % 1 - 0.5), np.abs((y + 0.5) % 1 - 0.5)), np.abs((x + y + 0.5) % 1 - 0.5) * 0.7)
    seam = np.clip(line / 0.05, 0, 1)
    return (np.array([0.55, 0.70, 0.78]) * (0.35 + 0.9 * shine)[..., None]) * (0.25 + 0.75 * seam)[..., None], 0.10, 0.95, 0.10 * (shine > 0.86) * seam, 0


def frostwork(s):
    """Ice that has grown on iron."""
    grow = noise(s.P, 0.4, 64)
    return np.array([0.62, 0.82, 0.92]) * (0.65 + 0.5 * grow)[..., None], 0.25, 0.1, 0.10 * grow, 0.02 * grow


for _paint in (clay, gold, facets, frostwork):
    setattr(Finish, _paint.__name__, staticmethod(_paint))


def longhorn():
    """United States: two long rails that open like horns, with a blue gap between them, on a flat tank."""
    m = Fine(1024, 111)
    running_gear(m, 1.55, 8.0, 7, 0.37, 0.62)
    tank_hull(m, 1.96, 4.3, -4.1, 1.04, 1.56, nose=2.2, x=1.55)
    m.part = 1
    m.slab([(1.2, 1.5), (1.55, 0.2), (1.5, -2.6), (-1.5, -2.6), (-1.55, 0.2), (-1.2, 1.5)], 1.58, 2.42, "enamel", "enamel", inset=0.14, bevel=0.05)
    m.box([0, 2.46, -1.7], [1.8, 0.08, 1.2], "team", bevel=0.02)
    # Its stores of power: six cells at the back.
    for x in (-0.95, 0, 0.95):
        with m.same("cell"):
            m.tube([x, 2.1, -2.5], [x, 2.1, -3.6], 0.34, "shadow", 12)
            m.tube([x, 2.1, -2.95], [x, 2.1, -3.15], 0.37, "blue_glow", 12, ends=False)
    parts.hatch(m, 0.7, 2.42, -0.5, 0.3)
    parts.aerial(m, -1.1, 2.4, -2.2, 1.7)
    m.part = 2
    # The rails run close together and open at the end.
    for _ in m.both("rail"):
        path = [(0.24, 1.0), (0.24, 4.6), (0.34, 6.0), (0.72, 7.2), (1.18, 7.9)]
        for n, ((x, z), (u, w)) in enumerate(zip(path[:-1], path[1:])):
            thick = 0.17 - n * 0.018
            m.solid(bar((x, 2.0, z), (u, 2.0 + (0.16 if n == 3 else 0.0), w), thick, thick * 1.7), "team" if n == 3 else "enamel", 0.02)
        with m.only(0, 2):
            for z in np.linspace(1.6, 4.6, 5):
                m.box([0.30, 2.0, z], [0.36, 0.58, 0.20], "gun", bottom=True, bevel=0.02)
    m.box([0, 2.0, 2.9], [0.24, 0.16, 3.8], "blue_glow", bottom=True)
    m.part = 0
    return m


def bar(a, b, wide, high):
    """The six faces of a straight bar from one place to another."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    along = (b - a) / np.linalg.norm(b - a)
    side = np.cross([0, 1.0, 0], along)
    side /= np.linalg.norm(side)
    p = [side * wide * sx + np.array([0, high * sy, 0]) for sx, sy in ((1, -1), (-1, -1), (-1, 1), (1, 1))]
    low, far = [a + q for q in p], [b + q for q in p]
    return [low, far[::-1]] + [[low[(n + 1) % 4], low[n], far[n], far[(n + 1) % 4]] for n in range(4)]


def cuirassier():
    """France: six high wheels, a wedge in front, a long gun, a drum of shells behind the turret, and a crest like that on a helmet."""
    m = Fine(1024, 112)
    for z in (2.7, 0.15, -2.4):
        for side in (-1, 1):
            tyre(m, side * 1.35, z, 0.72, 0.52)
    prism(m, [(4.4, 0.95, 1.0), (-3.7, 0.8, 1.05), (-3.8, 1.75, 1.45), (1.4, 1.95, 1.45), (4.3, 1.15, 1.05)], "enamel", 0.06)
    m.box([0, 0.75, -0.3], [1.7, 0.5, 6.4], "dark", bottom=True)
    for _ in m.both("side"):
        with m.only(0, 2):
            for z in (2.7, 0.15, -2.4):
                m.sheet([[[1.05, y, a], [1.62, y - 0.03, a]] for a, y in arc(z, 0.74, 0.86, -1.0, 1.0, 6)], "enamel")
        m.box([1.47, 1.62, -1.2], [0.06, 0.16, 4.6], "team", bottom=True)
        parts.lamp(m, 0.8, 1.30, 3.98, 0.12)
    parts.lid(m, 0.0, 1.93, 1.0, 0.9, 0.6)
    m.box([0, 1.90, -2.9], [2.1, 0.12, 1.3], "pale", bevel=0.02)
    fan(m, 0, 1.96, -2.9, 0.48)
    m.part = 1
    m.slab([(0.6, 1.9), (1.2, 0.7), (1.25, -1.2), (0.8, -1.7), (-0.8, -1.7), (-1.25, -1.2), (-1.2, 0.7), (-0.6, 1.9)], 1.95, 2.72, "enamel", "enamel", inset=0.22, bevel=0.05)
    # The second magazine: a drum that everybody sees.
    m.tube([-0.85, 2.45, -2.15], [0.85, 2.45, -2.15], 0.62, "team", 16)
    with m.only(0, 2):
        for x in (-0.6, 0, 0.6):
            m.tube([x - 0.06, 2.45, -2.15], [x + 0.06, 2.45, -2.15], 0.66, "gun", 16, ends=False)
    # The crest.
    plate_up(m, 0, 2.7, -0.1, 1.5, 0.55, "gold", 0.10, -0.2)
    m.hose([[0, 3.22, 0.35], [0, 3.42, -0.2], [0, 3.30, -0.9], [0, 2.95, -1.5]], 0.17, "team", 8)
    m.part = 2
    barrel(m, 2.30, 1.6, 6.6, 0.10)
    m.part = 0
    return m


def workshop_walker():
    """Germany: a workshop with a saddle roof on four short legs, with a crane arm, a cog on its side and drawers full of tools."""
    m = Fine(1024, 113)
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        leg(m, 4 + n, [x * 1.25, 1.9, z * 1.5], [x * 2.45, 2.75, z * 2.15], [x * 2.75, 0, z * 2.6], 0.24)
    m.box([0, 1.95, 0], [2.5, 0.5, 4.6], "shadow", bottom=True, bevel=0.05)
    m.box([0, 2.95, -0.5], [2.6, 1.6, 3.5], "enamel", bottom=True, bevel=0.05)
    prism(m, [(1.45, 3.75, 1.45), (-2.45, 3.75, 1.45), (-2.35, 4.45, 0.35), (1.35, 4.45, 0.35)], "team", 0.04)
    prism(m, [(2.5, 2.1, 1.05), (1.25, 2.1, 1.05), (1.25, 3.5, 0.95), (1.9, 3.5, 0.92), (2.5, 2.8, 1.0)], "enamel", 0.05)
    screen = [[-1.0, 2.82, 2.48], [1.0, 2.82, 2.48], [0.92, 3.48, 1.92], [-0.92, 3.48, 1.92]]
    pane(m, screen)
    for _ in m.both("wall"):
        # The cog, and doors with light behind them.
        for t in np.linspace(0, 2 * np.pi, 8, endpoint=False):
            m.box([1.36, 3.0 + 0.58 * np.cos(t), -1.35 + 0.58 * np.sin(t)], [0.14, 0.26, 0.26], "gold", bottom=True)
        m.tube([1.28, 3.0, -1.35], [1.42, 3.0, -1.35], 0.55, "gold", 14)
        m.tube([1.30, 3.0, -1.35], [1.45, 3.0, -1.35], 0.22, "gun", 10)
        m.box([1.31, 2.95, 0.25], [0.05, 1.1, 1.0], "hazard", bottom=True)
        with m.only(0, 1):
            for y in (2.6, 2.95, 3.3):
                m.box([1.35, y, 0.25], [0.05, 0.04, 0.8], "gun", bottom=True)
        parts.lamp(m, 0.75, 2.35, 2.52, 0.13)
    stack(m, 0.8, 4.0, -1.9, 5.2, 0.13)
    m.part = 1
    m.lathe([0, 4.4, -0.3], [(0.55, 0), (0.55, 0.35), (0.4, 0.45)], "gun", 14, cap="gun")
    m.tube([0, 4.75, -0.3], [0, 6.0, 1.3], 0.19, "hazard", 8, thin=0.15)
    ball(m, [0, 6.0, 1.3], 0.26, "gun", 10)
    m.tube([0, 6.0, 1.3], [0, 5.2, 3.3], 0.14, "enamel", 8, thin=0.10)
    ram(m, [0, 4.9, 0.3], [0, 5.7, 0.95], 0.10)
    for x in (-0.16, 0.16):
        m.hose([[x * 0.6, 5.2, 3.3], [x * 2.2, 4.95, 3.55], [x * 0.9, 4.6, 3.72]], 0.07, "gun", 5)
    m.part = 0
    return m


def indus():
    """Pakistan: a tank in the hull of a boat, with a high bow, long floats at its sides and two screws at the stern."""
    m = Fine(1024, 114)
    running_gear(m, 1.45, 7.6, 7, 0.33, 0.55, 0.95, 0.32, 0.66)
    m.loft([parts.section([(w, 2.05), (-w, 2.05), (-w * 1.02, 1.45), (-w * 0.55, low), (w * 0.55, low), (w * 1.02, 1.45)][::1], z, 0, 0) for z, w, low in ((-4.4, 1.75, 0.95), (-2.5, 1.95, 0.75), (1.0, 1.95, 0.75), (3.4, 1.55, 1.0), (4.9, 0.85, 1.45), (5.5, 0.18, 1.9))], "enamel", crease=20)
    for _ in m.both("float"):
        drum(m, 2.2, 1.32, [(-4.2, 0.12), (-3.8, 0.42), (2.6, 0.42), (3.5, 0.10)], "team", 12)
        with m.only(0, 2):
            for z in (-3.0, -1.0, 1.0):
                m.box([2.1, 1.72, z], [0.5, 0.10, 0.34], "gun", bottom=True)
        # A screw in its ring.
        m.place(0.95, 1.05, -4.6, 0, np.pi / 2)
        torus(m, 0.46, 0.09, "gun", sides=16, around=6)
        m.place()
        with m.only(0, 2):
            for t in np.linspace(0, 2 * np.pi, 3, endpoint=False):
                m.box([0.95 + 0.22 * np.sin(t), 1.05 + 0.22 * np.cos(t), -4.6], [0.16 + 0.2 * abs(np.sin(t)), 0.16 + 0.2 * abs(np.cos(t)), 0.05], "gold", bottom=True)
        parts.lamp(m, 0.7, 2.12, 3.6, 0.12)
    # The board that keeps the waves out.
    m.solid(bar((0, 2.45, 3.55), (0, 2.45, 3.68), 1.15, 0.42), "team", 0.02)
    with m.only(0, 1):
        parts.handrail(m, [[-1.5, 2.05, -4.2], [1.5, 2.05, -4.2]], 0.5, 0.025)
    m.tube([1.1, 2.0, -3.3], [1.1, 4.3, -3.3], 0.15, "enamel", 10)
    m.tube([1.1, 4.25, -3.3], [1.1, 4.45, -3.05], 0.17, "gun", 10)
    m.part = 1
    m.lathe([0, 2.05, -0.5], [(1.45, 0), (1.55, 0.25), (1.2, 0.8), (0.5, 0.98)], "enamel", 16, cap="enamel")
    m.lathe([0, 2.38, -0.5], [(1.54, 0), (1.42, 0.17)], "team", 16)
    parts.hatch(m, 0.5, 2.95, -0.8, 0.28)
    m.box([0, 2.5, 0.9], [0.8, 0.5, 0.6], "enamel", bottom=True, bevel=0.05)
    m.part = 2
    barrel(m, 2.52, 1.1, 5.6, 0.10)
    m.part = 0
    return m


def spoked(m, x, z, radius, wide=0.26, spokes=10, rim="team", y=None):
    """A large wheel with spokes."""
    y = radius if y is None else y
    side = np.sign(x)
    with m.same(f"spoked {radius}"):
        circle = lambda at, r, n: [[at, y + r * np.cos(t), z + side * r * np.sin(t)] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
        for first, last, n in ((0, 1, 22), (2, 3, 12)):
            with m.only(first, last):
                a, b = x + side * wide / 2, x - side * wide / 2
                m.sheet([circle(b, radius, n), circle(a, radius, n)], "gun", True, 60)
                m.sheet([circle(a, radius, n), circle(a, radius * 0.84, n)], rim, True, 60)
                m.sheet([circle(b, radius * 0.84, n), circle(b, radius, n)], rim, True, 60)
                m.sheet([circle(a, radius * 0.84, n), circle(b, radius * 0.84, n)], "gun", True, 60)
        for t in np.linspace(0, 2 * np.pi, spokes, endpoint=False):
            m.tube([x, y, z], [x, y + radius * 0.86 * np.cos(t), z + radius * 0.86 * np.sin(t)], 0.055, "pale", 5, ends=False)
        m.tube([x - side * wide * 0.8, y, z], [x + side * wide * 0.9, y, z], radius * 0.18, "gold", 10)


def wagon_fort():
    """Ukraine: a covered wagon of armour on four spoked wheels. High walls with loopholes, a round roof, and a small gun on top."""
    m = Fine(1024, 115)
    for z in (2.35, -2.35):
        for side in (-1, 1):
            spoked(m, side * 1.72, z, 0.98)
        with m.only(0, 2):
            m.tube([-1.6, 0.98, z], [1.6, 0.98, z], 0.11, "dark", 8, ends=False)
    m.box([0, 1.05, 0], [1.5, 0.5, 7.4], "dark", bottom=True)
    # The body gets wider towards the top.
    prism(m, [(3.9, 1.2, 1.3), (-3.9, 1.2, 1.3), (-4.1, 2.75, 1.62), (4.1, 2.75, 1.62)], "enamel", 0.05)
    for _ in m.both("wall"):
        with m.only(0, 2):
            for z in np.linspace(-3.1, 3.1, 5):
                m.place(1.50, 2.15, z, 0, 0)
                m.box([0.02, 0, 0], [0.12, 0.13, 0.62], "black", bottom=True)
                m.place()
        m.box([1.66, 2.68, 0], [0.10, 0.20, 8.0], "team", bottom=True, bevel=0.02)
        for z in (3.7, -3.7):
            m.box([1.62, 2.1, z], [0.16, 1.35, 0.28], "gun", bottom=True)    # what joins it to the next one
        parts.lamp(m, 0.8, 1.7, 3.98, 0.13)
    # The round cover on hoops.
    hoop = lambda z, r=1.0: [[1.52 * r * np.cos(t), 2.75 + 1.25 * r * np.sin(t), z] for t in np.linspace(0, np.pi, 11)]
    m.sheet([hoop(3.6, 0.97), hoop(-3.6, 0.97)], "canvas", False, 60)
    m.face(hoop(3.6, 0.97), "canvas")
    m.face(hoop(-3.6, 0.97)[::-1], "canvas")
    for z in (3.6, 1.8, 0, -1.8, -3.6):
        with m.same("hoop"):
            m.hose(hoop(z, 1.01), 0.07, "team" if z in (3.6, -3.6) else "pale", 5)
    m.part = 1
    m.lathe([0, 3.9, 0.4], [(0.85, 0), (0.85, 0.45), (0.65, 0.75)], "enamel", 14, cap="enamel")
    m.part = 2
    for x in (-0.22, 0.22):
        barrel(m, 4.25, 1.0, 3.1, 0.065, x=x)
    m.part = 0
    return m


def icebreaker():
    """Russia: the bow of an icebreaker on broad tracks, a wheelhouse, and at the back two great drums of cold with frost on them."""
    m = Fine(1024, 116)
    running_gear(m, 1.85, 9.0, 6, 0.48, 0.95, 1.3, 0.46, 0.9)
    m.box([0, 1.1, -0.4], [2.9, 0.9, 8.2], "dark", bottom=True)
    # The hull, higher and sharper to the front.
    m.loft([parts.section([(w, top), (-w, top), (-w * 1.0, 1.75), (-w * 0.35, low), (w * 0.35, low), (w * 1.0, 1.75)], z) for z, w, top, low in ((-5.0, 2.1, 2.2, 1.25), (0.5, 2.3, 2.2, 1.25), (3.2, 1.9, 2.55, 1.1), (5.3, 0.95, 3.0, 1.3), (6.4, 0.16, 3.35, 2.2))], "enamel", crease=20)
    m.solid(bar((0, 1.75, 5.2), (0, 3.2, 6.55), 0.14, 0.3), "gun", 0.03)
    for _ in m.both("side"):
        m.hose([[2.12, 2.0, -4.9], [2.32, 2.0, 0.5], [1.93, 2.3, 3.2], [1.0, 2.75, 5.3], [0.2, 3.15, 6.35]], 0.10, "team", 6)
        parts.lamp(m, 0.75, 2.75, 5.0, 0.15)
        # A drum of cold, with pipes to the bow.
        m.lathe([1.05, 2.2, -3.4], [(0.92, 0), (0.98, 0.2), (0.98, 1.9), (0.7, 2.35), (0.25, 2.5)], ["gun", "frostwork", "frostwork", "team"], 16, cap="gun")
        with m.only(0, 2):
            for y in (2.75, 3.6):
                m.tube([1.05, y, -3.4], [1.05, y + 0.1, -3.4], 1.03, "gun", 16, ends=False)
        m.hose([[1.05, 4.6, -3.4], [1.6, 4.3, -2.2], [1.95, 2.9, -0.8], [2.25, 2.5, 1.8], [1.6, 1.4, 4.2]], 0.11, "frostwork", 6)
    m.box([0, 3.0, -1.2], [2.3, 1.6, 1.7], "enamel", bevel=0.06, taper=(0.9, 0.9))
    m.box([0, 3.35, -0.36], [1.9, 0.45, 0.10], "glass", bottom=True)
    m.box([0, 3.84, -1.2], [2.3, 0.12, 1.8], "team", bottom=True, bevel=0.02)
    m.tube([0, 3.9, -1.9], [0, 5.2, -2.1], 0.30, "team", 12, thin=0.26)
    parts.aerial(m, 0.7, 3.9, -1.0, 1.8)
    m.part = 1
    m.lathe([0, 2.25, 1.6], [(1.05, 0), (1.05, 0.4), (0.7, 0.85)], "enamel", 14, cap="enamel")
    m.part = 2
    m.tube([0, 2.8, 2.2], [0, 2.8, 4.8], 0.22, "frostwork", 12, thin=0.17)
    m.tube([0, 2.8, 4.7], [0, 2.8, 5.0], 0.32, "gun", 12)
    m.disc([0, 2.8, 5.01], [0, 0, 1], 0.24, "blue_glow", 12)
    m.part = 0
    return m


def clay_guard():
    """China: a walking robot of fired clay, broad and square, with plates of armour, a knot of hair and a heavy crossbow."""
    m = Fine(1024, 117)
    for flip, first in zip(m.both("leg"), (4, 6)):
        m.part = first
        ball(m, [0.20, 0.92, 0], 0.14, "clay", 10)
        m.tube([0.20, 0.92, 0], [0.21, 0.50, 0.02], 0.145, "clay", 9, thin=0.12)
        m.part = first + 1
        m.tube([0.21, 0.52, 0.02], [0.21, 0.10, 0], 0.115, "clay", 9, thin=0.13)
        m.box([0.21, 0.30, 0.10], [0.17, 0.30, 0.08], "team", bottom=True, bevel=0.015)
        m.box([0.21, 0.055, 0.06], [0.23, 0.11, 0.40], "clay", bottom=True, bevel=0.03)
    m.part = 0
    # A skirt of plates, the chest, and shoulders.
    m.lathe([0, 0.72, 0], [(0.43, 0), (0.33, 0.36)], "clay", 14, cap="clay")
    m.box([0, 1.32, 0], [0.66, 0.60, 0.42], "clay", bottom=True, bevel=0.06, taper=(1.12, 1.0))
    for row in range(4):
        with m.only(0, 2):
            for col in range(4):
                m.box([-0.225 + col * 0.15, 1.12 + row * 0.135, 0.225], [0.13, 0.12, 0.03], "team" if row in (1, 2) else "gold", bottom=True)
    for side in m.both("arm"):
        m.box([0.47, 1.52, 0], [0.26, 0.24, 0.36], "team", bottom=True, bevel=0.05)
        m.tube([0.47, 1.44, 0.02], [0.50, 1.10, 0.10], 0.095, "clay", 8)
        m.tube([0.50, 1.12, 0.08], [0.26, 1.10, 0.52], 0.085, "clay", 8)
    m.tube([0, 1.62, 0], [0, 1.74, 0], 0.12, "clay", 10)
    ball(m, [0, 1.88, 0.01], 0.185, "clay", 12)
    m.box([0, 1.90, 0.165], [0.22, 0.045, 0.05], "hot", bottom=True)     # its eyes glow
    m.lathe([0.06, 2.02, -0.03], [(0.11, 0), (0.13, 0.08), (0.07, 0.17), (0.0, 0.2)], "dark", 8)
    m.box([0, 1.35, -0.28], [0.44, 0.44, 0.16], "gun", bottom=True, bevel=0.03)
    m.disc([0, 1.35, -0.365], [0, 0, -1], 0.12, "hot", 10)
    # The crossbow.
    m.box([0, 1.12, 0.72], [0.10, 0.12, 1.0], "wood", bottom=True, bevel=0.015)
    m.hose([[-0.62, 1.14, 0.80], [-0.35, 1.14, 1.08], [0, 1.14, 1.16], [0.35, 1.14, 1.08], [0.62, 1.14, 0.80]], 0.042, "gold", 6)
    with m.only(0, 2):
        m.hose([[-0.62, 1.14, 0.80], [0, 1.17, 0.42], [0.62, 1.14, 0.80]], 0.012, "pale", 4)
    m.tube([0, 1.20, 0.5], [0, 1.20, 1.35], 0.025, "blue_glow", 5)
    return m


def sun_chariot():
    """Egypt: two high wheels with golden spokes, a slim body between them, and over it a disc of mirrors with rays like a sun."""
    m = Fine(1024, 118)
    for side in (-1, 1):
        spoked(m, side * 1.42, -0.5, 1.22, 0.24, 8, "gold")
        spoked(m, side * 0.62, 2.55, 0.48, 0.20, 6, "gold")
    m.tube([-1.3, 1.22, -0.5], [1.3, 1.22, -0.5], 0.12, "gun", 8, ends=False)
    m.loft([parts.section(parts.oval(w, h, 12, 2.6), z, 0, y) for z, w, h, y in ((-2.2, 0.35, 0.25, 1.55), (-1.4, 0.85, 0.48, 1.45), (0.4, 0.90, 0.45, 1.30), (2.2, 0.55, 0.32, 1.0), (3.4, 0.14, 0.12, 0.85))], "enamel")
    pane(m, [[-0.55, 1.70, 1.25], [0.55, 1.70, 1.25], [0.50, 2.05, 0.35], [-0.50, 2.05, 0.35]], (0, 1), (0, 1), out=0.02)
    m.box([0, 1.82, -0.2], [1.1, 0.42, 1.1], "enamel", bottom=True, bevel=0.06, taper=(0.9, 0.85))
    for _ in m.both("wing"):
        m.sheet([[[0.80, 1.62, 0.6], [0.80, 1.62, -1.9]], [[1.75, 2.62, 0.45], [1.75, 2.62, -1.7]]], "team")
        m.sheet([[[0.80, 1.60, -1.9], [0.80, 1.60, 0.6]], [[1.75, 2.60, -1.7], [1.75, 2.60, 0.45]]], "team")
    m.part = 1
    m.tube([0, 1.95, -0.9], [0, 2.75, -0.9], 0.13, "gun", 8)
    m.place(0, 3.55, -0.9, 0, np.pi / 2 - 0.12)
    m.lathe([0, -0.06, 0], [(0.2, -0.12), (0.92, 0), (0.95, 0.10), (0.80, 0.12), (0.3, 0.02)], ["gold", "gold", "gold", "facets"], 20, cap="hot")
    with m.only(0, 2):
        for t in np.linspace(0, 2 * np.pi, 12, endpoint=False):
            m.tube([0.93 * np.sin(t), 0, 0.93 * np.cos(t)], [1.38 * np.sin(t), 0, 1.38 * np.cos(t)], 0.085, "gold", 5, thin=0.012)
    m.place()
    m.part = 2
    m.tube([0, 3.55, -0.85], [0, 3.55, 0.35], 0.09, "gold", 8, thin=0.05)
    ball(m, [0, 3.55, 0.42], 0.15, "hot", 10)
    m.part = 0
    return m


def turtle():
    """North Korea: a shell of heavy plates on four flippers with tracks, and a head. Part 2, the shell, rises when it opens and shows the flames."""
    m = Fine(1024, 119)
    running_gear(m, 1.75, 6.6, 5, 0.42, 0.8, 1.0, 0.4, 0.75)
    m.lathe([0, 0.7, 0], [(2.0, 0), (2.9, 0.35), (2.9, 0.7), (2.5, 0.85)], ["dark", "enamel", "gun"], 22, cap="gun")
    # Nozzles on all sides under the shell.
    m.lathe([0, 1.5, 0], [(2.35, 0), (2.35, 0.62), (1.6, 0.95)], ["hot", "gun"], 22, cap="gun")
    for n, t in enumerate(np.linspace(0, 2 * np.pi, 10, endpoint=False) + 0.3):
        with m.same("nozzle"):
            way = np.array([np.sin(t), 0, np.cos(t)])
            m.tube(way * 2.2 + [0, 1.72, 0], way * 3.0 + [0, 1.66, 0], 0.13, "gun", 7, thin=0.19)
            with m.only(0, 1):
                m.disc(way * 3.01 + [0, 1.66, 0], way, 0.13, "hot", 7)
    for x, z in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        m.slab([(x * 2.2 + d * 1.0, z * 2.1 + e * 1.0) for d, e in ((-0.55, -0.55), (0.25 + x * 0.6, -0.5), (0.35 + x * 0.55, 0.5), (-0.55, 0.55))][::-1], 0.62, 0.86, "team", bevel=0.03, bottom=True)
    # The head and the tail.
    m.loft([parts.section(parts.oval(w, h, 12, 2.4), z, 0, 1.25) for z, w, h in ((2.6, 0.5, 0.38), (3.6, 0.52, 0.42), (4.6, 0.66, 0.50), (5.2, 0.42, 0.32))], "enamel")
    for _ in m.both("eye"):
        m.disc([0.56, 1.46, 4.85], [0.8, 0.25, 0.55], 0.13, "hot", 10)
        ball(m, [0.50, 1.44, 4.78], 0.16, "gun", 10)
    m.tube([0, 1.2, -2.7], [0, 1.05, -4.2], 0.24, "enamel", 8, thin=0.05)
    m.part = 2
    # The shell: rings of plates that lean on each other.
    rings = [(3.15, 1.62, 6), (2.95, 2.05, 6), (2.15, 2.85, 6), (1.05, 3.35, 6)]
    m.lathe([0, 0, 0], [(2.9, 1.52), (3.2, 1.62), (3.15, 1.85)], ["dark", "team"], 24)
    for level, ((r, y, _), (s, h, _)) in enumerate(zip(rings[:-1], rings[1:])):
        count = (12, 10, 6)[level]
        turn = np.pi / count * (level % 2)
        for n in range(count):
            with m.same(f"plate {level}"):
                a, b = turn + 2 * np.pi * n / count + 0.03, turn + 2 * np.pi * (n + 1) / count - 0.03
                p = lambda t, q, k: np.array([q * np.sin(t), k, q * np.cos(t)])
                low, high = [p(a, r, y), p(b, r, y), p(b, s * 1.04, h - 0.03), p(a, s * 1.04, h - 0.03)], None
                out = np.array([np.sin((a + b) / 2), 0.7, np.cos((a + b) / 2)]) * 0.10
                top = [q * [0.985, 1, 0.985] + out for q in low]
                m.solid([top] + [[low[k], low[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], "enamel", 0.03)
                with m.only(0, 2):
                    m.tube((low[0] + low[2]) / 2 + out, (low[0] + low[2]) / 2 + out * 4.5, 0.12, "gun", 6, thin=0.01)    # a spike
    m.lathe([0, 3.28, 0], [(1.08, 0), (0.9, 0.18), (0.3, 0.3)], "team", 12, cap="team")
    m.lathe([0, 1.7, 0], [(2.85, 0), (2.0, 1.0), (1.0, 1.55)], "dark", 16)
    m.part = 0
    return m


def mirror_tank():
    """Iran: a tank whose turret is a cut stone of mirror work, with mirrors on its flanks and pointed arches of blue on its skirts."""
    m = Fine(1024, 120)
    running_gear(m, 1.5, 7.8, 7, 0.36, 0.6)
    tank_hull(m, 1.92, 4.2, -4.0, 1.04, 1.54, nose=2.1, skirt=False)
    for _ in m.both("flank"):
        long = 7.0 / 5
        for n in range(5):
            z = -3.5 + long * (n + 0.5)
            m.box([1.97, 1.0, z], [0.10, 0.80, long - 0.07], "team", bottom=True, bevel=0.02)
            m.face([[2.03, 0.68, z - 0.42], [2.03, 1.05, z - 0.46], [2.03, 1.33, z], [2.03, 1.05, z + 0.46], [2.03, 0.68, z + 0.42]][::1], "facets")
    m.face([[-1.5, 1.14, 4.06], [1.5, 1.14, 4.06], [1.42, 1.56, 2.35], [-1.42, 1.56, 2.35]], "facets")
    m.part = 1
    # The stone: eight sides below, turned against eight above.
    count = 8
    low = [(1.7 * np.sin(t), 1.7 * np.cos(t) - 0.4) for t in np.linspace(0, 2 * np.pi, count, endpoint=False)]
    p = lambda r, y, turned=0.0: [np.array([r * np.sin(t + turned), y, r * np.cos(t + turned) - 0.4]) for t in np.linspace(0, 2 * np.pi, count, endpoint=False)]
    m.slab(low, 1.56, 1.76, "gun")
    a, b, c, d = p(1.62, 1.76), p(1.92, 2.30, np.pi / count), p(1.28, 2.95), p(0.55, 3.20, np.pi / count)
    for n in range(count):
        k = (n + 1) % count
        m.face([a[n], a[k], b[n]], "facets")
        m.face([a[n], b[n], b[n - 1]], "facets")
        m.face([b[n - 1], b[n], c[n]], "facets")
        m.face([c[n], b[n], c[k]], "facets")
        m.face([c[n], c[k], d[n]], "facets")
        m.face([c[n], d[n], d[n - 1]], "facets")
        with m.only(0, 1):
            m.tube(b[n - 1], b[n], 0.04, "gold", 4, False, ends=False)
    m.face(d, "team")
    m.lathe([0, 3.2, -0.4], [(0.3, 0), (0.22, 0.25), (0.05, 0.75), (0.0, 0.85)], "gold", 8)
    m.box([0, 2.2, 1.45], [0.76, 0.52, 0.6], "team", bottom=True, bevel=0.05)
    m.part = 2
    barrel(m, 2.2, 1.7, 6.1, 0.095, paint="gold")
    m.part = 0
    return m


def field_turret():
    """A small gun on three legs with a shield, a box of shells and a lamp: a machine has put it up in a hurry."""
    m = Fine(512, 121)
    for t in (0, 2 * np.pi / 3, 4 * np.pi / 3):
        with m.same("leg"):
            m.tube([0, 0.95, 0], [1.55 * np.sin(t), 0.08, 1.55 * np.cos(t)], 0.13, "enamel", 7, thin=0.09)
            m.lathe([1.55 * np.sin(t), 0, 1.55 * np.cos(t)], [(0.32, 0), (0.24, 0.12)], "gun", 8, cap="gun")
    m.box([0.95, 0.30, -0.9], [0.8, 0.6, 0.55], "hazard", bevel=0.03)
    m.lathe([0, 0.85, 0], [(0.42, 0), (0.42, 0.32), (0.3, 0.4)], "gun", 12, cap="gun")
    m.part = 1
    m.box([0, 1.62, -0.1], [0.85, 0.75, 1.1], "enamel", bottom=True, bevel=0.05)
    for _ in m.both("shield"):
        m.solid([[[0.18, 1.15, 0.72], [1.10, 1.2, 0.45], [1.05, 2.15, 0.38], [0.18, 2.3, 0.62]], [[0.18, 2.3, 0.56], [1.05, 2.15, 0.32], [1.10, 1.2, 0.39], [0.18, 1.15, 0.66]]], "team")
    m.lathe([0.25, 2.0, -0.35], [(0.12, 0), (0.12, 0.2)], "hot", 8, cap="hot")
    m.part = 2
    barrel(m, 1.68, 0.4, 2.7, 0.075)
    m.part = 0
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    longhorn=longhorn, cuirassier=cuirassier, workshop_walker=workshop_walker, indus=indus, wagon_fort=wagon_fort, icebreaker=icebreaker,
    clay_guard=clay_guard, sun_chariot=sun_chariot, turtle=turtle, mirror_tank=mirror_tank).items()} | {"field-turret": (field_turret, "buildings")}
