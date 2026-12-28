"""Neutral places that players capture: an oil rig, a lighthouse, a field hospital, a radio mast and a gun of an old fort."""
from contextlib import contextmanager

import numpy as np

import model_parts as parts
from make_models import lattice, lines, noise, smooth, turn
from model_parts import ring
from shapes import Fine, Finish

PI = np.pi


# ---- Paint that only these places need ----

def pile(s):
    """The leg of a rig: yellow above, then rust, then weed and barnacles where the sea stands."""
    colour, rough, metal, glow, bump = Finish.yellow(s)
    high = s.P[..., 1] + (noise(s.P, 0.5, 141) - 0.5) * 1.1
    rust = smooth(4.2, 3.2, high)[..., None]
    weed = smooth(2.9, 2.2, high)[..., None]
    spots = noise(s.P, 0.18, 142)[..., None]
    colour = colour * (1 - rust) + np.array([0.27, 0.13, 0.065]) * (0.6 + 0.8 * spots) * rust
    colour = colour * (1 - weed) + np.array([0.065, 0.085, 0.045]) * (0.5 + 1.1 * spots) * weed
    shell = (smooth(0.70, 0.76, spots[..., 0]) * weed[..., 0])[..., None]
    return colour * (1 - shell) + 0.34 * shell, 0.9, 0.1, 0, 0.01 * spots[..., 0]


def whitewash(s):
    """Old plaster under white paint: rain has run down, and grey stone looks through."""
    grain, wall = noise(s.P, 0.9, 143, 4), 1 - abs(s.N[1])
    bare = smooth(0.66, 0.71, noise(s.P, 0.8, 144, 4)) * 0.55
    run = smooth(0.52, 0.78, noise(s.P * [1, 0.07, 1], 0.45, 145)) * wall * 0.24
    colour = np.array([0.86, 0.85, 0.80]) * (0.88 + 0.20 * grain)[..., None] * (1 - run)[..., None]
    return colour * (1 - bare[..., None]) + np.array([0.46, 0.43, 0.38]) * bare[..., None], 0.9, 0.0, 0, -0.012 * bare


def slate(s):
    """Dark blue-grey shingles, each row laid over the one below."""
    row = np.floor(s.b / 0.26)
    a = s.a + (row % 2) * 0.17
    one = lattice(np.stack([np.floor(a / 0.34 + 0.5), row, row * 0 + 6], -1), 146)
    joint = np.maximum(lines(a, 0.34, 0.03), lines(s.b, 0.26, 0.05))
    moss = smooth(0.60, 0.80, noise(s.P, 0.7, 147))[..., None] * 0.5
    colour = np.array([0.20, 0.235, 0.285]) * (0.75 + 0.6 * one)[..., None] * (1 - 0.5 * joint)[..., None]
    return colour * (1 - moss) + np.array([0.13, 0.15, 0.07]) * moss, 0.7, 0.0, 0, -0.02 * joint + 0.012 * (s.b / 0.26 % 1)


def beacon(s):
    """The lens of a lighthouse: rings of glass around a warm light."""
    far = np.hypot(s.a, s.b - s.high / 2) / max(0.01, min(s.wide, s.high) / 2)
    glass = 0.5 + 0.5 * np.cos(far * 16)
    return np.array([1.0, 0.86, 0.52]) * (0.75 + 0.25 * glass)[..., None], 0.2, 0.1, 0.62 + 0.38 * (1 - smooth(0.0, 0.9, far)), 0


def tentcloth(s, base=(0.60, 0.565, 0.45)):
    """Thick light cloth over a frame: seams, soft folds, and dirt at the foot."""
    fold = noise(s.P * [1, 0.45, 1], 0.55, 148)
    seam = lines(s.P[..., 2], 1.15, 0.045)
    foot = smooth(0.9, 0.1, s.P[..., 1] + noise(s.P, 0.5, 149) * 0.5) * 0.45
    colour = np.array(base) * (0.76 + 0.42 * fold)[..., None] * (1 - 0.30 * seam)[..., None]
    return colour * (1 - foot[..., None]) + np.array([0.27, 0.21, 0.14]) * foot[..., None], 0.95, 0.0, 0, 0.05 * fold + 0.01 * seam


def tentteam(s):
    """The same cloth in the paint of the side."""
    return tentcloth(s, (0.86, 0.86, 0.86))


def heart(s):
    """The sign of the hospital: a white heart on a green field. It shines a little, so that no coat covers it."""
    k = 0.33 * min(s.wide, s.high)
    x, y = np.abs(s.a / k), (s.b - s.high * 0.49) / k
    # A square on its corner with half a circle on each of its upper sides.
    inside = np.maximum(smooth(0.98, 0.94, x + np.abs(y)), smooth(0.70, 0.66, np.hypot(x - 0.48, y - 0.48)))
    edge = smooth(0.035, 0.050, s.edge) * smooth(0.125, 0.110, s.edge)
    white = np.maximum(inside, edge)[..., None]
    dirt = (0.82 + 0.3 * noise(s.P * [1, 0.3, 1], 0.6, 150))[..., None]
    colour = (np.array([0.020, 0.270, 0.115]) * (1 - white) + np.array([0.80, 0.84, 0.80]) * white) * dirt
    return colour, 0.6, 0.0, 0.30, 0


def warm(s):
    """An opening with a lamp behind it."""
    light = smooth(0.0, 0.9, s.b / max(s.high, 0.1)) * (0.7 + 0.3 * noise(s.P, 0.6, 151))
    return np.array([0.95, 0.62, 0.28]) * (0.10 + 0.60 * light)[..., None], 0.9, 0.0, 0.12 + 0.30 * light, 0


def flame(s):
    fire = noise(s.P, 0.35, 152)
    return np.array([1.0, 0.36, 0.06]) * (0.65 + 0.7 * fire)[..., None], 0.9, 0.0, 0.7 + 0.3 * fire, 0


def boxwall(s):
    """The side of a sea container: upright folds of steel."""
    colour, rough, metal, glow, bump = Finish.enamel(s, (0.60, 0.63, 0.62), (1e6, 1e6))
    wave = smooth(-0.35, 0.35, np.sin(s.a * 2 * PI / 0.36))
    return colour * (0.70 + 0.32 * wave)[..., None], rough, metal, glow, bump + 0.03 * wave


def granite(s):
    """Grey blocks of an old fort."""
    row = np.floor(s.b / 0.42)
    a = s.a + (row % 2) * 0.45
    joint = np.maximum(lines(a, 0.90, 0.045), lines(s.b, 0.42, 0.045)) * (s.high > 0.3)
    block = lattice(np.stack([np.floor(a / 0.90 + 0.5), row, row * 0 + 8], -1), 153)
    moss = smooth(0.58, 0.80, noise(s.P, 0.9, 154))[..., None] * 0.35
    colour = np.array([0.50, 0.475, 0.425]) * (0.78 + 0.36 * block)[..., None] * (0.80 + 0.36 * noise(s.P, 0.35, 155))[..., None]
    colour = colour * (1 - moss) + np.array([0.20, 0.21, 0.12]) * moss
    return colour * (1 - 0.5 * joint)[..., None], 0.95, 0.0, 0, -0.03 * joint + 0.012 * noise(s.P, 0.12, 156)


def coping(s):
    """Worn slabs on top of a wall."""
    return Finish.concrete(s, (0.47, 0.45, 0.405), 1.5)


def seagrey(s):
    """Thick plates in the grey of ships."""
    return Finish.enamel(s, (0.50, 0.53, 0.54), (1.1, 1.2))


for paint in (coping, seagrey, pile, whitewash, slate, beacon, tentcloth, tentteam, heart, warm, flame, boxwall, granite):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Parts that several of them have ----

@contextmanager
def at(m, x=0.0, y=0.0, z=0.0, angle=0.0, tilt=0.0):
    """What is made inside stands here, turned and tilted, on top of any place that is set already."""
    before = m.at, m.way
    c, s = np.cos(tilt), np.sin(tilt)
    m.at, m.way = before[1] @ np.array([x, y, z], float) + before[0], before[1] @ turn(angle) @ np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    yield
    m.at, m.way = before


def lattice_tower(m, y0, y1, half0, half1, bays, material, thick, name):
    """Four legs with crossed braces. half: half its width at the foot and at the top. From far it has fewer and thicker braces."""
    half = lambda y: half0 + (half1 - half0) * (y - y0) / (y1 - y0)
    for first, last, count, fat in ((0, 1, bays, 1.0), (2, 2, max(1, bays * 2 // 3), 1.15), (3, 3, max(1, bays // 2), 1.4)):
        steps = np.linspace(y0, y1, count + 1)
        with m.only(first, last):
            for side in range(4):
                with at(m, angle=side * PI / 2):
                    with m.same(f"{name} leg {first}"):
                        m.beam([half0, y0, half0], [half1, y1, half1], thick * fat * 1.5, material)
                    for n, (a, b) in enumerate(zip(steps[:-1], steps[1:])):
                        p, q = half(a), half(b)
                        with m.same(f"{name} brace {first}"):
                            m.tube([-p, a, p], [q, b, q], thick * fat * 0.45, material, 4, False, ends=False)
                            if last < 3:
                                m.tube([p, a, p], [-q, b, q], thick * fat * 0.45, material, 4, False, ends=False)
                                m.tube([-q, b, q], [q, b, q], thick * fat * 0.50, material, 4, False, ends=False)


def gable(m, x, z, wide, deep, y0, eave, ridge, wall, roof, name, over=0.25):
    """A small house with its ridge along x."""
    a, b = wide / 2, deep / 2
    with at(m, x, 0, z):
        for turned in (0, PI):
            with at(m, angle=turned):
                m.face([[-a, y0, b], [a, y0, b], [a, eave, b], [-a, eave, b]], wall)
                m.face([[a, y0, b], [a, y0, -b], [a, eave, -b], [a, ridge, 0], [a, eave, b]], wall)
                drop = (ridge - eave) / b * over
                p, q = a + over, b + over
                with m.same(name + " roof"):
                    m.face([[-p, eave - drop + 0.10, q], [p, eave - drop + 0.10, q], [p, ridge + 0.10, 0], [-p, ridge + 0.10, 0]], roof)
                    with m.only(0, 2):
                        m.face([[-p, eave - drop, q], [p, eave - drop, q], [p, eave - drop + 0.10, q], [-p, eave - drop + 0.10, q]], "pale")
                        m.face([[p, eave - drop, q], [p, ridge, 0], [p, ridge + 0.10, 0], [p, eave - drop + 0.10, q]], "pale")
                        m.face([[p, eave - drop, -q], [p, eave - drop + 0.10, -q], [p, ridge + 0.10, 0], [p, ridge, 0]], "pale")


def drum_dish(m, y, reach, radius, angle, name):
    """A closed dish for a radio link, on an arm that comes out of a mast."""
    with at(m, 0, y, 0, angle), m.same(name):
        with m.only(0, 2):
            m.tube([0, 0, reach - 0.9], [0, 0, reach - 0.1], 0.09, "gun", 6)
            m.sheet([[[r * np.cos(t), r * np.sin(t), reach + d] for t in np.linspace(0, 2 * PI, 14, endpoint=False)] for r, d in ((radius * 0.35, -0.16), (radius, 0.0), (radius, 0.38))], "pale", True)
            m.disc([0, 0, reach + 0.38], [0, 0, 1], radius, "plain", 14)
            m.disc([0, 0, reach - 0.16], [0, 0, -1], radius * 0.35, "gun", 14)
        with m.only(3):
            m.disc([0, 0, reach + 0.40], [0, 0, 1], radius, "plain", 6)
            m.disc([0, 0, reach - 0.18], [0, 0, -1], radius, "pale", 6)


def crate(m, x, y, z, size, angle=0.0, material="wood", name="crate"):
    with at(m, x, y, z, angle), m.only(0, 2), m.same(name):
        w, h, d = size
        m.box([0, h / 2, 0], size, material, bevel=0.02)
        with m.only(0):
            for a in (-0.32, 0.32):
                m.box([a * w, h / 2, 0], [0.09, h + 0.04, d + 0.04], "shadow", bottom=False)


def barrel(m, x, y, z, material="rust", name="barrel"):
    with m.only(0, 2), m.same(name + material):
        m.lathe([x, y, z], [(0.29, 0), (0.29, 0.30), (0.31, 0.32), (0.29, 0.34), (0.29, 0.86)], material, 10, cap="gun")


# ---- The oil rig ----

def oil_rig():
    """A derrick on a deck above the sea. Its legs go down to the ground, so it can stand on the flats and in the flood."""
    m = Fine(1024, 141)
    deck = 5.0
    # Legs with a wide foot, and braces between them that stay above the ground.
    for n in range(4):
        with at(m, angle=n * PI / 2):
            with m.same("pile"):
                with m.only(0, 2):
                    m.lathe([3.85, 0, 3.85], [(0.95, 0), (0.95, 0.28), (0.62, 0.50), (0.46, 0.75)], "pile", 12)
                m.lathe([3.85, 0, 3.85], [(0.46, 0), (0.46, deck - 0.5)], "pile", 12)
                with m.only(0, 2):
                    m.lathe([3.85, deck - 1.05, 3.85], [(0.46, 0), (0.80, 0.5)], "yellow", 12)
            with m.same("brace of the legs"):
                m.tube([-3.7, 0.9, 3.85], [3.7, 4.2, 3.85], 0.17, "pile", 6, ends=False)
                with m.only(0, 2):
                    m.tube([3.7, 0.9, 3.85], [-3.7, 4.2, 3.85], 0.17, "pile", 6, ends=False)
    # The deck, with a stripe of team paint around it.
    m.box([0, deck - 0.27, 0], [9.7, 0.50, 9.7], "team", "antiskid", bottom=True, bevel=0.05)
    with m.only(0, 2):
        for x in (-2.4, 2.4):
            m.box([x, deck - 0.70, 0], [0.32, 0.40, 9.2], "gun", bottom=True)
    # The well: a string of pipes from the derrick to the ground.
    x0, z0 = -1.75, -1.75
    m.lathe([x0, 0, z0], [(0.42, 0), (0.42, deck - 0.5)], "pile", 10)
    with m.only(0, 2):
        for x, z in ((x0 + 0.75, z0 + 0.2), (x0 - 0.5, z0 + 0.7)):
            m.tube([x, 0, z], [x, deck - 0.5, z], 0.13, "pile", 6, ends=False)

    # The derrick stands on a floor of its own.
    base, top = deck + 1.35, 18.4
    with at(m, x0, 0, z0):
        with m.only(0, 2):
            for n in range(4):
                with at(m, angle=n * PI / 2), m.same("foot of the derrick"):
                    m.box([1.62, deck + 0.62, 1.62], [0.42, 1.25, 0.42], "gun", bevel=0.03)
        m.box([0, base - 0.08, 0], [4.3, 0.24, 4.3], "yellow", "antiskid", bottom=True, bevel=0.03)
        lattice_tower(m, base, top, 1.72, 0.52, 6, "yellow", 0.20, "derrick")
        # Boards of team paint high up, one on each side.
        for n in range(4):
            with at(m, 0, 12.15, 0, n * PI / 2), m.same("board"):
                with at(m, 0, 0, 1.20, 0, -0.10):
                    m.box([0, 0, 0], [2.0, 1.75, 0.10], "team", bottom=True)
                    with m.only(0):
                        for y in (-0.6, 0.6):
                            m.box([0, y, -0.08], [2.1, 0.10, 0.08], "gun", bottom=True)
        # The crown with its wheels, a lamp, and the block that hangs in the middle.
        with m.only(0, 2):
            m.box([0, top + 0.06, 0], [1.75, 0.16, 1.75], "gun", bottom=True, bevel=0.03)
            m.box([0, top + 0.50, 0], [0.62, 0.72, 0.95], "yellow", bevel=0.05)
            m.tube([-0.42, top + 0.55, 0], [0.42, top + 0.55, 0], 0.36, "gun", 10)
        with m.only(3):
            m.box([0, top + 0.45, 0], [1.3, 0.95, 1.3], "yellow")
        m.lathe([0, top + 0.86, 0], [(0.05, 0), (0.05, 0.55), (0.17, 0.60), (0.15, 0.85), (0.0, 0.95)], ["gun", "gun", "lamp"], 6)
        with m.only(0, 2):
            m.tube([0, 9.6, 0], [0, top, 0], 0.05, "gun", 4, False, ends=False)
            m.box([0, 10.2, 0], [0.55, 1.1, 0.40], "red", bottom=True, bevel=0.06, taper=(0.75, 0.75))
            m.tube([0, base, 0], [0, 9.7, 0], 0.11, "steel", 6, ends=False)
            m.lathe([0, base, 0], [(0.62, 0), (0.62, 0.16), (0.30, 0.20), (0.26, 0.42)], ["gun", "red", "red"], 10)
        # The board on which a man stands who stacks the pipes, and those pipes.
        with m.only(0, 1):
            m.box([0, 14.2, 1.30], [1.9, 0.08, 0.95], "antiskid", bottom=True)
            parts.handrail(m, [[-0.95, 14.24, 0.95], [-0.95, 14.24, 1.75], [0.95, 14.24, 1.75], [0.95, 14.24, 0.95]], 0.8, 0.025, "rail of the board")
        with m.only(0, 2):
            for n, x in enumerate((-0.95, -0.72, -0.49)):
                with m.same("stacked pipe"):
                    m.tube([x, base, -0.95], [x * 0.75, 13.6, -0.55], 0.075, "rust", 5, ends=False)
        with m.only(0, 1):
            parts.ladder(m, [1.35, deck, 2.35], [1.35, base, 2.35], 0.6, name="derrick ladder")

    # The hut at the back, its roof in team paint, a window to the front and a mast.
    with at(m, 2.75, deck, -2.75):
        m.box([0, 1.25, 0], [3.4, 2.5, 3.3], "pale", bevel=0.05)
        m.box([0, 2.60, 0], [3.7, 0.24, 3.6], "team", bottom=True, bevel=0.05)
        m.box([-0.55, 1.55, 1.66], [1.75, 0.85, 0.10], "window", bevel=0.02)
        m.box([1.05, 1.02, 1.67], [0.85, 1.95, 0.08], "red", bevel=0.02)
        with m.only(0, 2):
            m.box([1.71, 1.5, 0], [0.08, 0.85, 1.9], "window", bevel=0.02)
            m.box([-0.75, 2.98, -0.7], [1.1, 0.55, 0.9], "shadow", "grille", bevel=0.04)
            m.tube([1.2, 2.7, -1.2], [1.2, 5.2, -1.2], 0.045, "gun", 4, False)
        with m.only(0, 1):
            m.tube([0.8, 4.5, -1.2], [1.6, 4.5, -1.2], 0.03, "gun", 4, False)
            m.lathe([0.7, 2.7, 0.8], [(0.38, 0), (0.38, 0.25), (0.22, 0.42), (0, 0.47)], "plain", 10)

    # The tank in front of it, with a roof in team paint.
    with at(m, 3.0, deck, 2.75):
        with m.only(0, 2):
            m.lathe([0, 0, 0], [(1.58, 0), (1.58, 0.16), (1.45, 0.20), (1.45, 1.05), (1.49, 1.07), (1.49, 1.17), (1.45, 1.19), (1.45, 2.15), (1.49, 2.17), (1.49, 2.30), (1.42, 2.36), (0.35, 2.72)],
                    ["gun", "gun", "pale", "gun", "gun", "gun", "pale", "gun", "gun", "gun", "team"], 20, cap="gun")
        with m.only(3):
            m.lathe([0, 0, 0], [(1.52, 0), (1.52, 2.38), (0.1, 2.80)], ["pale", "team"], 16)
        parts.ladder(m, [0, 0, 1.55], [0, 2.4, 1.55], 0.5, name="tank ladder")
        with m.only(0, 1):
            m.lathe([0, 2.7, 0], [(0.2, 0), (0.2, 0.25), (0.34, 0.28), (0.0, 0.45)], ["gun", "red"], 8)

    # The pump: a motor, a wheel in its guard, and three cylinders that press into one pipe.
    with at(m, -2.55, deck, 3.05):
        m.box([0, 0.16, 0], [3.7, 0.32, 2.1], "gun", bevel=0.03)
        m.box([-1.0, 0.85, 0], [1.3, 1.1, 1.45], "red", bevel=0.10)
        with m.only(0, 2):
            m.tube([-0.25, 0.95, 0.0], [0.05, 0.95, 0.0], 0.78, "yellow", 14)
            m.box([-1.0, 1.44, 0], [0.8, 0.12, 1.0], "grille")
            m.tube([-1.35, 1.4, -0.4], [-1.35, 2.35, -0.4], 0.09, "rust", 6)
            for z in (-0.55, 0, 0.55):
                with m.same("cylinder"):
                    m.tube([0.05, 0.75, z], [1.35, 0.75, z], 0.22, "steel", 8)
                    m.lathe([1.1, 0.75, z], [(0.17, 0), (0.17, 0.55), (0.24, 0.57), (0.24, 0.70)], ["steel", "gun", "gun"], 8, cap="gun")
            m.tube([1.1, 1.42, -0.8], [1.1, 1.42, 0.8], 0.14, "rust", 8)
        with m.only(3):
            m.box([0.75, 0.75, 0], [1.4, 0.9, 1.5], "steel")
    # Pipes over the deck: from the well to the pump, to the tank, and to the flare.
    with m.only(0, 2):
        m.hose([[-1.45, deck + 1.42, 2.2], [-1.45, deck + 1.42, 1.5], [-1.45, deck + 1.2, 1.2], [-1.45, deck + 0.4, 1.1], [-1.2, deck + 0.22, 1.05], [0.6, deck + 0.22, 1.05], [0.95, deck + 0.22, 1.3], [1.0, deck + 0.22, 2.6], [1.7, deck + 0.22, 2.75]], 0.15, "rust", 7)
        m.hose([[-0.4, deck + 0.7, -0.6], [0.35, deck + 0.7, -0.3], [0.6, deck + 0.5, 0.0], [0.7, deck + 0.22, 0.35], [2.0, deck + 0.22, 0.45], [4.3, deck + 0.22, 0.45]], 0.13, "yellow", 7)
        with m.only(0, 1):
            for x, z in ((0.2, 1.05), (-0.6, 1.05), (2.2, 0.45)):
                with m.same("valve"):
                    m.tube([x, deck + 0.2, z], [x, deck + 0.65, z], 0.045, "gun", 5)
                    m.lathe([x, deck + 0.62, z], [(0.05, 0), (0.24, 0.02), (0.24, 0.07), (0.05, 0.09)], "red", 8)
    # The flare burns what the well does not need.
    with at(m, 4.45, deck, 0.45):
        with m.only(0, 2):
            m.lathe([0, 0, 0], [(0.26, 0), (0.26, 0.4), (0.13, 0.5), (0.13, 6.6), (0.24, 6.7), (0.28, 7.1)], ["gun", "gun", "steel", "rust", "rust"], 8, cap="dark")
            m.beam([0, 3.6, 0], [-0.9, 0.1, 0.9], 0.09, "steel")
            m.beam([0, 3.6, 0], [-0.9, 0.1, -0.9], 0.09, "steel")
        with m.only(3):
            m.beam([0, 0, 0], [0, 7.1, 0], 0.32, "steel")
        with m.only(0, 2):
            m.lathe([0, 7.05, 0], [(0.16, 0), (0.33, 0.35), (0.25, 0.85), (0.0, 1.65)], "flame", 7)
        with m.only(3):
            m.lathe([0, 7.05, 0], [(0.32, 0.2), (0.0, 1.6)], "flame", 4)
    # Rails around the deck, stairs down to a landing for boats, lamps, and what lies about.
    for n in range(4):
        with at(m, 0, deck, 0, n * PI / 2):
            parts.handrail(m, [[x, 0, 4.72] for x in np.linspace(-4.72, 4.72, 7)], 1.0, 0.035, "deck rail", material="yellow")
            with m.only(0), m.same("knee rail"):
                m.tube([-4.72, 0.5, 4.72], [4.72, 0.5, 4.72], 0.025, "yellow", 4, False, ends=False)
    with m.only(0, 2):
        m.box([-1.6, 1.55, 4.55], [2.6, 0.18, 0.9], "steel", "antiskid", bottom=True, bevel=0.02)
        for x in (-2.6, -0.6):
            with m.same("post of the landing"):
                m.tube([x, 0, 4.85], [x, 2.3, 4.85], 0.12, "pile", 6)
        with m.only(0, 1):
            parts.ladder(m, [-1.6, 1.6, 4.80], [-1.6, deck, 4.80], 0.6, name="landing ladder")
    for x, z in ((-4.2, 1.0), (-4.35, 0.35), (-3.8, 0.55)):
        barrel(m, x, deck, z, "red" if z == 1.0 else "rust")
    crate(m, 0.55, deck, 3.95, (0.9, 0.75, 0.8), 0.2)
    return m


# ---- The lighthouse ----

def lighthouse():
    """A slim white tower with bands of team paint. The house of its keeper leans on it, and a lens turns in the lamp room."""
    m = Fine(1024, 142)
    # A foot of old stone, with a few steps.
    m.slab(ring(10, 3.95, PI / 10), 0, 0.55, "granite", "concrete", inset=0.03, bevel=0.06)
    with m.only(0, 2):
        m.box([2.0, 0.17, 3.5], [1.5, 0.34, 0.8], "granite", bevel=0.03)
    tx, tz = -0.95, -0.95
    wall = lambda y: np.interp(y, [0.5, 1.6, 4.0, 8.0, 13.6], [2.10, 1.86, 1.62, 1.38, 1.16])
    # The tower: white and team paint in turns.
    cuts = [(0.5, "granite"), (1.45, "whitewash"), (4.6, "team"), (7.4, "whitewash"), (10.2, "team"), (12.6, "whitewash"), (13.6, None)]
    with at(m, tx, 0, tz):
        for (y0, paint), (y1, _) in zip(cuts[:-1], cuts[1:]):
            m.lathe([0, 0, 0], [(wall(y0), y0), (wall(y1), y1)], paint, 20)
        with m.only(0, 2):
            m.lathe([0, 1.40, 0], [(1.90, 0), (2.02, 0.05), (2.02, 0.20), (1.86, 0.28)], "granite", 20)
        # Windows that climb around it.
        for y, a in ((3.4, 2.3), (6.0, 0.35), (6.0, 3.6), (8.8, 1.5), (8.8, 4.7), (11.4, 0.35), (11.4, 3.2)):
            with at(m, 0, y, 0, a), m.only(0, 2), m.same("tower window"):
                r = wall(y)
                m.box([0, 0, r - 0.02], [0.62, 1.05, 0.22], "granite", bottom=True, bevel=0.03)
                m.face([[-0.19, -0.38, r + 0.10], [0.19, -0.38, r + 0.10], [0.19, 0.38, r + 0.10], [-0.19, 0.38, r + 0.10]], "warm")
        # The gallery on its brackets.
        top = 13.6
        m.lathe([0, top, 0], [(1.16, -0.25), (1.35, 0.10), (1.85, 0.45), (2.02, 0.48), (2.02, 0.70)], ["whitewash", "whitewash", "gun", "gun"], 20, cap="antiskid")
        with m.only(0):
            for n in range(10):
                with at(m, angle=n * PI / 5), m.same("bracket"):
                    m.solid([[[-0.08, top - 0.75, 1.17], [0.08, top - 0.75, 1.17], [0.08, top + 0.42, 1.92], [-0.08, top + 0.42, 1.92]],
                             [[0.08, top - 0.75, 1.17], [0.08, top + 0.42, 1.17], [0.08, top + 0.42, 1.92]], [[-0.08, top - 0.75, 1.17], [-0.08, top + 0.42, 1.92], [-0.08, top + 0.42, 1.17]]], "gun")
        floor = top + 0.70
        with m.only(0, 2):
            count = 14
            spot = lambda n, y: [1.94 * np.sin(n * 2 * PI / count), y, 1.94 * np.cos(n * 2 * PI / count)]
            for n in range(count):
                with m.same("gallery rail"):
                    m.tube(spot(n, floor + 0.95), spot(n + 1, floor + 0.95), 0.035, "gun", 4, False, ends=False)
                    with m.only(0, 1):
                        m.tube(spot(n, floor + 0.48), spot(n + 1, floor + 0.48), 0.022, "gun", 4, False, ends=False)
                        m.tube(spot(n, floor), spot(n, floor + 0.95), 0.028, "gun", 4, False, ends=False)
        # The lamp room: a low wall, bars, and a dome in team paint. There are no panes, so that the lens is seen.
        m.lathe([0, floor, 0], [(1.12, 0), (1.12, 0.45), (1.18, 0.47), (1.18, 0.55)], ["whitewash", "gun", "gun"], 16, cap="gun")
        with m.only(0, 2):
            for n in range(8):
                with at(m, angle=(n + 0.5) * PI / 4), m.same("bar of the lamp room"):
                    m.box([0, floor + 1.40, 1.09], [0.09, 1.75, 0.09], "gun")
            m.lathe([0, floor + 1.38, 0], [(1.10, 0), (1.10, 0.06)], "gun", 16)
        roof = floor + 2.25
        m.lathe([0, roof, 0], [(1.05, 0.02), (1.45, 0.0), (1.45, 0.14), (1.28, 0.42), (0.92, 0.80), (0.48, 1.05), (0.20, 1.14)], ["gun", "gun", "team"], 16, cap="team")
        with m.only(0, 2):
            m.lathe([0, roof + 1.10, 0], [(0.21, 0), (0.21, 0.22), (0.32, 0.30), (0.26, 0.50), (0.05, 0.60), (0.035, 1.55), (0.0, 1.6)], "gun", 8)
            with m.only(0, 1):
                m.tube([-0.45, roof + 2.2, 0], [0.45, roof + 2.2, 0], 0.028, "gun", 4, False)
                m.box([0.36, roof + 2.2, 0], [0.30, 0.26, 0.03], "gun", bottom=True)
        # The lens turns: two bright eyes, and a dimmer body of glass between them.
        m.part = 3
        with m.only(3):
            m.lathe([0, floor + 0.5, 0], [(0.95, 0), (0.95, 1.75)], "beacon", 14)
        with m.only(0, 2):
            m.lathe([0, floor + 0.5, 0], [(0.42, 0.0), (0.42, 0.20), (0.66, 0.30), (0.66, 1.42), (0.40, 1.62)], ["gun", "gun", "beacon", "gun"], 12, cap="gun")
            for a in (0, PI):
                with at(m, 0, floor + 1.36, 0, a), m.same("eye"):
                    m.sheet([[[r * np.cos(t), r * np.sin(t), d] for t in np.linspace(0, 2 * PI, 14, endpoint=False)] for r, d in ((0.60, 0.50), (0.60, 0.68))], "brass", True)
                    m.disc([0, 0, 0.68], [0, 0, 1], 0.60, "beacon", 14)
        m.part = 0

    # The house of the keeper.
    hx, hz = 1.35, 1.35
    gable(m, hx, hz, 3.5, 2.7, 0.5, 2.75, 4.15, "whitewash", "slate", "house")
    m.box([2.0, 1.52, 2.74], [0.85, 1.90, 0.12], "team", bevel=0.03)
    for x in (0.15, 1.10):
        with m.same("house window"):
            m.box([x, 1.85, 2.72], [0.60, 0.80, 0.10], "window", bevel=0.02)
    with m.only(0, 2):
        m.box([hx, 0.66, hz], [3.62, 0.34, 2.82], "granite")
        m.box([hx + 1.78, 1.85, hz], [0.10, 0.80, 0.8], "window", bevel=0.02)
        m.box([2.45, 4.15, 0.9], [0.55, 1.3, 0.55], "granite", bevel=0.03)
        with m.only(0, 1):
            m.lathe([2.45, 4.8, 0.9], [(0.17, 0), (0.14, 0.35)], "rust", 8, cap="dark")
            m.box([1.62, 2.32, 2.80], [0.18, 0.24, 0.14], "warm", bottom=True)
    # A buoy, a boat hook of ropes and barrels wait for repair.
    with m.only(0, 2):
        with at(m, -2.35, 0.55, 2.05, 0.4):
            m.lathe([0, 0, 0], [(0.45, 0), (0.62, 0.22), (0.62, 0.50), (0.36, 0.72), (0.14, 1.45)], ["red", "red", "red", "red"], 10, cap="gun")
            m.lathe([0, 1.4, 0], [(0.12, 0), (0.12, 0.2), (0, 0.28)], "gun", 6)
    barrel(m, 2.75, 0.55, -0.75)
    barrel(m, 3.05, 0.55, -0.15, "rust")
    crate(m, -3.05, 0.55, 0.95, (0.8, 0.6, 0.7), 0.5)
    crate(m, 1.65, 0.55, -1.75, (0.95, 0.8, 0.8), 0.7)
    return m


# ---- The field hospital ----

def tent(m, x, z0, z1, wide, name):
    """A tent over a frame. Its cloth sinks a little between the ribs. A broad band of it is in team paint."""
    a, wall, ridge = wide / 2, 1.75, 3.25
    outline = [(-a - 0.12, 0), (-a, wall), (-a * 0.52, wall + 0.86), (0, ridge), (a * 0.52, wall + 0.86), (a, wall), (a + 0.12, 0)]
    long = z1 - z0
    cuts = [z1, z1 - long * 0.36, z1 - long * 0.62, z0]
    with at(m, x, 0.2, 0), m.same(name):
        for (p, q), cloth in zip(zip(cuts[:-1], cuts[1:]), ("tentcloth", "tentteam", "tentcloth")):
            count = 4 if cloth == "tentcloth" else 4
            rows = []
            for n, t in enumerate(np.linspace(0, 1, count + 1)):
                sink = 0.10 if n % 2 else 0.0
                rows.append([[u * (1 - sink * 0.35), v - sink * (0.3 < v), p + (q - p) * t] for u, v in outline])
            m.sheet(rows, cloth, crease=30, coarse=((0, count), (0, 1, 3, 5, 6)))
        for z, way in ((z1, 1), (z0, -1)):
            front = [[u * way, v, z] for u, v in outline]
            m.face(front[::-1], "tentcloth", coarse=[0, 1, 3, 5, 6])
        # Poles at the gable, and the open door with light behind it.
        m.face([[-0.75, 0.02, z1 + 0.03], [0.75, 0.02, z1 + 0.03], [0.75, 2.0, z1 + 0.03], [0, 2.35, z1 + 0.03], [-0.75, 2.0, z1 + 0.03]], "warm")
        with m.only(0, 2):
            for s in (-1, 1):
                m.solid([[[s * 0.72, 0.02, z1 + 0.05], [s * 0.72 + 0.42, 0.02, z1 + 0.30], [s * 0.72 + 0.42, 1.9, z1 + 0.22], [s * 0.72, 2.05, z1 + 0.05]]] if s > 0 else
                        [[[-1.14, 0.02, z1 + 0.30], [-0.72, 0.02, z1 + 0.05], [-0.72, 2.05, z1 + 0.05], [-1.14, 1.9, z1 + 0.22]]], "canvas")
            # A small roof over the door.
            m.box([0, 2.52, z1 + 0.65], [2.3, 0.08, 1.35], "tentcloth", bottom=True)
        with m.only(0, 1):
            for s in (-1.05, 1.05):
                m.tube([s, 0, z1 + 1.22], [s, 2.5, z1 + 1.22], 0.035, "gun", 5, ends=False)
        with m.only(0):
            # Ropes to pegs on both sides, and rolled window flaps.
            for s in (-1, 1):
                for z in np.linspace(z0 + 0.4, z1 - 0.4, 5):
                    m.tube([s * a, wall, z], [s * (a + 0.42), 0.0, z], 0.018, "rope", 4, False, ends=False)
        with m.only(0, 1):
            for s in (-1, 1):
                for z in (z0 + long * 0.19, z1 - long * 0.18):
                    m.box([s * (a + 0.03), 1.15, z], [0.10, 0.55, 1.0], "shadow", bottom=True)
                    m.tube([s * (a + 0.09), 1.48, z - 0.55], [s * (a + 0.09), 1.48, z + 0.55], 0.07, "canvas", 6)


def field_hospital():
    """Two long tents and a container in which doctors operate, below a large sign that can be seen from far away."""
    m = Fine(2048, 143)
    m.box([0, 0.10, 0], [15.6, 0.20, 11.6], "concrete", bevel=0.04)
    tent(m, -5.15, -5.2, 3.4, 4.5, "west tent")
    tent(m, 0.15, -5.2, 3.4, 4.5, "east tent")
    # A covered way joins them.
    with m.only(0, 2):
        m.box([-2.5, 1.15, -1.2], [1.3, 1.9, 1.7], "tentcloth", taper=(1, 0.75))
    # The sign lies on the roofs of the tents, on the slopes that look outwards: aircraft have to see it.
    slope = np.arctan2(1.5 - 0.0, 2.25)
    for x, way in ((-5.15, -1), (0.15, 1)):
        with at(m, x + way * 1.10, 2.90, -3.75, way * PI / 2, slope - PI / 2 + 0.03), m.same("sign on a roof"):
            m.box([0, 0, 0], [1.9, 1.9, 0.08], "heart")

    # The container: steel walls, a door, a cooler, and a stripe of team paint.
    with at(m, 5.45, 0.2, -1.55):
        m.box([0, 1.45, 0], [2.7, 2.6, 7.0], "boxwall", "pale", bevel=0.05)
        with m.only(0, 2):
            for x in (-1.3, 1.3):
                for z in (-3.45, 3.45):
                    with m.same("corner"):
                        m.box([x, 1.45, z], [0.20, 2.72, 0.20], "gun")
            for x in (-1, 1):
                for y in (0.17, 2.72):
                    with m.same("long edge"):
                        m.box([x * 1.33, y, 0], [0.12, 0.16, 7.0], "gun", bottom=True)
        m.box([0, 1.25, 3.54], [1.1, 2.0, 0.10], "plain", bevel=0.02)
        # The stripe goes over the roof and down both sides.
        m.box([0, 1.48, -1.75], [2.80, 2.68, 1.6], "team", bevel=0.03)
        with m.only(0, 2):
            m.box([-1.37, 1.2, 1.9], [0.08, 2.0, 0.95], "plain", bevel=0.02)
            m.box([-1.37, 1.75, 0.35], [0.08, 0.7, 1.3], "window", bevel=0.02)
            m.box([-1.75, 0.12, 1.9], [0.8, 0.24, 1.2], "steel", "antiskid", bevel=0.02)
            m.box([0.35, 3.05, -2.95], [1.4, 0.55, 0.8], "shadow", "grille", bevel=0.04)
            m.lathe([-0.75, 2.78, -2.95], [(0.22, 0), (0.22, 0.40), (0.36, 0.45), (0.0, 0.66)], ["gun", "pale"], 8)
        # The large sign leans back on struts, so that it is read from the front and from above.
        with at(m, 0, 4.18, 1.55, 0, -0.62):
            m.box([0, 0, 0], [3.7, 3.0, 0.14], "shadow", bottom=True)
            m.face([[-1.80, -1.45, 0.09], [1.80, -1.45, 0.09], [1.80, 1.45, 0.09], [-1.80, 1.45, 0.09]], "heart")
        with m.only(0, 2):
            for x in (-1.15, 1.15):
                m.beam([x, 2.75, 2.35], [x, 3.4, 2.05], 0.12, "gun")
                m.beam([x, 2.75, -0.2], [x, 4.9, 0.95], 0.12, "gun")
                m.beam([x, 2.80, -0.2], [x, 2.80, 2.4], 0.12, "gun")
        with m.only(0, 1):
            for x in (-1.2, 0, 1.2):
                with m.same("lamp of the sign"):
                    m.tube([x, 2.75, 3.3], [x, 3.05, 3.42], 0.035, "gun", 4, False)
                    m.box([x, 3.08, 3.38], [0.36, 0.16, 0.22], "gun", "white_lamp", bottom=True)
    # A generator, a water tank, and goods that have just come.
    with at(m, 6.6, 0.2, 3.7):
        with m.only(0, 2):
            m.box([0, 0.72, 0], [1.3, 1.2, 1.9], "pale", bevel=0.06)
            m.box([0, 0.72, 0.97], [0.95, 0.75, 0.06], "grille")
            m.box([0, 1.34, -0.3], [0.7, 0.08, 0.8], "grille")
            m.tube([0.4, 1.3, 0.65], [0.4, 1.85, 0.65], 0.07, "rust", 6)
    with m.only(0, 2):
        m.hose([[6.6, 0.45, 2.75], [6.6, 0.26, 2.5], [6.2, 0.26, 2.2], [5.9, 0.4, 2.02]], 0.05, "rubber", 5)
    for s in (0, 1):
        crate(m, 3.2 + s * 1.05, 0.2, 4.7 - s * 0.2, (0.9, 0.7, 0.8), 0.15 - s * 0.4)
    crate(m, 3.65, 0.9, 4.6, (0.9, 0.7, 0.8), 0.5)
    crate(m, -2.55, 0.2, 2.6, (0.8, 0.9, 1.1), 0.0, "pale", "steel box")
    # Stretchers in front of the tents.
    for x, z, a in ((-3.0, 4.75, 0.15), (-1.95, 4.85, -0.1), (1.7, 4.95, 1.4)):
        with at(m, x, 0.2, z, a), m.only(0, 2), m.same("stretcher"):
            m.box([0, 0.48, 0], [0.62, 0.05, 1.75], "canvas", bottom=True)
            m.box([0, 0.55, -0.65], [0.45, 0.10, 0.32], "plain", bevel=0.02)
            with m.only(0, 1):
                for s in (-0.32, 0.32):
                    m.tube([s, 0.48, -1.05], [s, 0.48, 1.05], 0.028, "wood", 5)
                    for w in (-0.6, 0.6):
                        m.tube([s, 0, w], [s, 0.48, w], 0.022, "gun", 4, False, ends=False)
    # A flag of the side and a mast with lamps.
    with at(m, -7.45, 0.2, -5.5):
        m.beam([0, 0, 0], [0, 6.4, 0], 0.11, "steel")
        rows = [[[0.06 + t * 2.2, 6.25 - 1.45 * v, 0.13 * np.sin(t * 6.5) * (0.4 + t)] for t in np.linspace(0, 1, 7)] for v in (1, 0)]
        m.sheet(rows, "tentteam", coarse=((0, 1), (0, 2, 4, 6)))
        m.sheet([r[::-1] for r in rows], "tentteam", coarse=((0, 1), (0, 2, 4, 6)))
    with at(m, 2.95, 0.2, -5.3):
        with m.only(0, 2):
            m.beam([0, 0, 0], [0, 5.8, 0], 0.13, "steel")
            for a in (PI, PI / 4, -PI / 4):
                with at(m, 0, 5.75, 0, a, 0.5), m.same("lamp of the mast"):
                    m.box([0, 0, 0.30], [0.55, 0.36, 0.18], "gun", bottom=True)
                    m.face([[-0.24, -0.15, 0.40], [0.24, -0.15, 0.40], [0.24, 0.15, 0.40], [-0.24, 0.15, 0.40]], "white_lamp")
    return m


# ---- The radio mast ----

def radio_mast():
    """A high mast in white and team paint, with dishes on all sides and one on top that turns."""
    m = Fine(1024, 144)
    m.box([0, 0.2, 0], [7.7, 0.4, 7.7], "concrete", bevel=0.05)
    mx, mz = -1.35, -1.35
    half = lambda y: np.interp(y, [0.9, 16.2], [1.45, 0.48])
    with at(m, mx, 0, mz):
        for n in range(4):
            with at(m, angle=n * PI / 2), m.same("foot of the mast"):
                m.box([1.45, 0.62, 1.45], [0.85, 0.62, 0.85], "concrete", bevel=0.04, taper=(0.8, 0.8))
        cuts = [0.9, 4.2, 7.3, 10.3, 13.3, 16.2]
        for n, (a, b) in enumerate(zip(cuts[:-1], cuts[1:])):
            lattice_tower(m, a, b, half(a), half(b), 2 if n < 3 else 3, "plain" if n % 2 else "team", 0.17, "mast " + "ab"[n % 2])
            with m.only(0, 2), m.same("joint"):
                m.box([0, b, 0], [2 * half(b) + 0.36, 0.12, 2 * half(b) + 0.36], "gun", bottom=True)
        with m.only(0, 2):
            m.tube([0, 0.4, 0], [0, 16.0, 0], 0.13, "gun", 5, ends=False)
        with m.only(0):
            parts.ladder(m, [0.45, 0.6, 0.55], [0.12, 16.0, 0.30], 0.4, name="mast ladder")
        # Closed dishes for the links to other places.
        drum_dish(m, 12.0, 1.35, 0.80, 0.9, "dish of a link")
        drum_dish(m, 9.6, 1.55, 0.95, -0.7, "large dish of a link")
        drum_dish(m, 13.9, 1.20, 0.80, PI + 0.5, "dish of a link")
        drum_dish(m, 7.8, 1.65, 0.95, PI - 0.6, "large dish of a link")
        # Long flat aerials on the three sides of the top.
        for a in (PI / 6, PI * 5 / 6, PI * 3 / 2):
            with at(m, 0, 15.2, 0, a), m.only(0, 2), m.same("flat aerial"):
                m.box([0, 0, 1.02], [0.34, 1.7, 0.16], "plain", bottom=True, bevel=0.03)
                m.tube([0, 0.5, 0.45], [0, 0.5, 0.96], 0.04, "gun", 4, False, ends=False)
        # The platform, and on it the head that turns.
        m.lathe([0, 16.2, 0], [(0.85, 0), (1.15, 0.12), (1.15, 0.26)], "gun", 12, cap="antiskid")
        with m.only(0, 1):
            for n in range(8):
                p, q = ([1.10 * np.sin(t), 16.46, 1.10 * np.cos(t)] for t in (n * PI / 4, (n + 1) * PI / 4))
                parts.handrail(m, [p, q], 0.75, 0.024, "rail of the platform")
        m.part = 3
        with m.only(0, 2):
            m.lathe([0, 16.46, 0], [(0.50, 0), (0.50, 0.22), (0.30, 0.34), (0.26, 1.05)], ["gun", "team", "team"], 10, cap="gun")
            m.box([0, 17.75, -0.10], [0.62, 0.95, 0.80], "pale", bottom=True, bevel=0.06)
            m.box([0, 17.75, -0.75], [0.42, 0.60, 0.55], "gun", bottom=True, bevel=0.05)
        with m.only(3):
            m.box([0, 17.35, -0.2], [0.68, 1.85, 0.9], "pale")
        # The bowl looks along +z and a little up.
        with at(m, 0, 17.85, 0.42, 0, -0.22):
            bowl = lambda shares, r: [[[r * t * np.cos(w), r * t * np.sin(w), 0.62 * t * t + d] for w in np.linspace(0, 2 * PI, 20, endpoint=False)] for t, d in shares]
            for first, last, shares in ((0, 2, (0.001, 0.35, 0.7, 1.0)), (3, 3, (0.001, 1.0))):
                with m.only(first, last), m.same(f"bowl {first}"):
                    # The front is seen from inside: from its rim to its middle.
                    m.sheet(bowl([(t, 0.0) for t in shares[::-1]], 1.75), "enamel", True, 60)
                    m.sheet(bowl([(t, -0.10) for t in shares], 1.75), "team", True, 60)
            with m.only(0, 2):
                m.sheet([[[1.75 * k * np.cos(w), 1.75 * k * np.sin(w), 0.62 + d] for w in np.linspace(0, 2 * PI, 20, endpoint=False)] for k, d in ((1.0, -0.10), (1.03, -0.06), (1.03, 0.03), (1.0, 0.0))], "gun", True)
                for w in (PI / 2, PI * 7 / 6, PI * 11 / 6):
                    with m.same("arm of the feed"):
                        m.tube([1.5 * np.cos(w), 1.5 * np.sin(w), 0.48], [0, 0, 1.45], 0.035, "gun", 4, False, ends=False)
                m.tube([0, 0, 1.25], [0, 0, 1.65], 0.15, "red", 8)
        # A thin aerial with a red lamp is the highest point.
        m.beam([0, 18.0, -0.25], [0, 20.4, -0.25], 0.08, "gun")
        m.lathe([0, 20.35, -0.25], [(0.0, 0), (0.14, 0.08), (0.14, 0.26), (0.0, 0.34)], "lamp", 6)
        m.part = 0

    # The hut with the transmitters. Its roof wears team paint, and a small dish looks up to the sky.
    with at(m, 1.75, 0.4, 1.75):
        m.box([0, 1.25, 0], [3.3, 2.5, 2.9], "boxwall", bevel=0.05)
        m.box([0, 2.60, 0], [3.65, 0.24, 3.25], "team", bottom=True, bevel=0.05)
        m.box([-0.85, 1.05, 1.47], [0.95, 2.0, 0.09], "pale", bevel=0.02)
        m.box([0.70, 1.55, 1.47], [1.25, 0.75, 0.09], "window", bevel=0.02)
        with m.only(0, 2):
            m.box([1.68, 1.30, 0.3], [0.09, 1.0, 1.3], "grille")
            m.box([-0.85, 0.08, 1.85], [1.3, 0.16, 0.7], "steel", "antiskid", bevel=0.02)
            m.box([1.0, 2.98, -0.85], [1.0, 0.52, 0.85], "shadow", "grille", bevel=0.04)
            m.tube([-0.7, 2.7, -0.3], [-0.7, 3.35, -0.3], 0.09, "gun", 6)
            with at(m, -0.7, 3.40, -0.3, 0.7, -0.75):
                disc = lambda shares, d: [[[0.72 * t * np.cos(w), 0.72 * t * np.sin(w), 0.24 * t * t + d] for w in np.linspace(0, 2 * PI, 14, endpoint=False)] for t in shares]
                m.sheet(disc((1.0, 0.6, 0.001), 0.0), "plain", True, 60)
                m.sheet(disc((0.001, 0.6, 1.0), -0.06), "pale", True, 60)
                m.tube([0, -0.6, 0.18], [0, 0, 0.72], 0.022, "gun", 4, False)
                m.tube([0, 0, 0.62], [0, 0, 0.80], 0.07, "gun", 6)
    # A bridge for the cables, a generator, and barrels with its fuel.
    with m.only(0, 2):
        m.box([0.15, 2.55, -0.30], [0.42, 0.14, 2.1], "gun", bottom=True)
        m.box([-0.75, 2.55, -1.15], [1.6, 0.14, 0.42], "gun", bottom=True)
        m.box([0.15, 1.45, -1.15], [0.12, 2.1, 0.12], "gun")
        with at(m, 2.55, 0.4, -1.75):
            m.box([0, 0.70, 0], [1.3, 1.25, 2.0], "yellow", bevel=0.06)
            m.box([0, 0.70, 1.02], [0.95, 0.75, 0.05], "grille")
            m.box([0, 1.35, 0.2], [0.75, 0.08, 0.9], "grille")
            m.tube([0.35, 1.3, -0.65], [0.35, 1.95, -0.65], 0.07, "rust", 6)
    barrel(m, -2.6, 0.4, 2.2)
    barrel(m, -3.2, 0.4, 2.45)
    barrel(m, -2.85, 0.4, 2.85, "red")
    crate(m, -1.3, 0.4, 3.0, (0.95, 0.7, 0.8), 0.3)
    return m


# ---- The gun of the fort ----

def fort_gun():
    """A heavy gun that guards the coast, on a round foot of old stone. Everything above the stone turns."""
    m = Fine(1024, 145)
    m.lathe([0, 0, 0], [(2.96, 0), (2.90, 0.95)], "granite", 24)
    m.lathe([0, 0, 0], [(2.90, 0.95), (2.98, 0.98), (2.98, 1.20), (2.90, 1.24), (2.42, 1.24), (2.42, 1.00)], ["coping", "coping", "coping", "coping", "coping"], 24, cap="coping")
    with m.only(0, 2):
        # The rail on which it turns, and bolts around it.
        m.lathe([0, 1.0, 0], [(2.05, 0), (2.05, 0.09), (1.80, 0.09), (1.80, 0)], "steel", 24)
        with m.only(0):
            for n in range(16):
                with at(m, angle=n * PI / 8), m.same("bolt"):
                    m.lathe([0, 1.0, 2.23], [(0.05, 0), (0.05, 0.08)], "gun", 5, cap="gun")
        # Iron rungs at the back.
        for y in (0.30, 0.62):
            with m.same("rung"):
                m.hose([[-0.30, y, -2.85], [-0.30, y, -3.02], [0.30, y, -3.02], [0.30, y, -2.85]], 0.03, "rust", 4)
    base = 1.0
    m.part = 1
    # The mount: a turntable, two cheeks and a floor for the crew.
    m.lathe([0, base, 0], [(1.75, 0.07), (1.75, 0.26), (1.65, 0.32)], "gun", 20, cap="antiskid")
    with m.only(0, 2):
        m.box([0, base + 0.42, -1.55], [1.9, 0.10, 1.2], "steel", "antiskid", bottom=True, bevel=0.02)
    axis = base + 1.62
    for _ in m.both("cheek"):
        with m.only(0, 2):
            side = [(-1.25, base + 0.32), (1.15, base + 0.32), (0.55, axis + 0.28), (0.0, axis + 0.42), (-0.55, axis + 0.10)]
            p, q = [[0.78, y, z] for z, y in side], [[0.52, y, z] for z, y in side]
            m.solid([p[::-1], q] + [[p[n], p[(n + 1) % 5], q[(n + 1) % 5], q[n]] for n in range(5)], "pale", bevel=0.03)
            m.tube([0.76, axis, 0.05], [0.92, axis, 0.05], 0.27, "gun", 12)
            # The wheel for aiming.
            m.tube([0.80, base + 1.0, -0.85], [1.10, base + 1.0, -0.85], 0.035, "gun", 5)
            with m.only(0, 1):
                m.sheet([[[1.08 + d, base + 1.0 + r * np.cos(t), -0.85 + r * np.sin(t)] for t in np.linspace(0, 2 * PI, 12, endpoint=False)] for r, d in ((0.30, 0), (0.34, 0.03), (0.30, 0.06), (0.26, 0.03), (0.30, 0))], "brass", True, 80)
                for t in (0, PI / 2):
                    m.tube([1.11, base + 1.0 - 0.3 * np.cos(t), -0.85 - 0.3 * np.sin(t)], [1.11, base + 1.0 + 0.3 * np.cos(t), -0.85 + 0.3 * np.sin(t)], 0.02, "brass", 4, False, ends=False)
    # The shield: thick plates that lean back, with a roof in team paint and a slot for the gun.
    low, high, front, roof = base + 0.36, base + 2.62, 1.42, 0.62
    lean = lambda y: front + (roof - front) * (y - low) / (high - low)
    slot, top = 0.44, axis + 0.52
    plate = []
    for s in (1, -1):
        q = [[s * slot, low, lean(low)], [s * 1.45, low, lean(low)], [s * 1.30, high, lean(high)], [s * slot, high, lean(high)]]
        plate.append(q if s > 0 else q[::-1])
    for q in plate:
        with m.same("shield " + str(q[0][0] > 0)):
            m.face(q, "seagrey")
    m.face([[-slot, top, lean(top)], [slot, top, lean(top)], [slot, high, lean(high)], [-slot, high, lean(high)]], "seagrey")
    m.face([[-slot, low, lean(low)], [slot, low, lean(low)], [slot, axis - 0.50, lean(axis - 0.50)], [-slot, axis - 0.50, lean(axis - 0.50)]], "seagrey")
    for _ in m.both("wing of the shield"):
        # Its wings go back beside the crew. They are plates that are seen from both sides.
        a, b, c, d = [1.45, low, front], [1.95, low + 0.10, -0.55], [1.72, high, -0.85], [1.30, high, roof]
        m.face([a, b, c, d], "team")
        inner = [[v[0] - 0.09, v[1], v[2]] for v in (a, d, c, b)]
        m.face(inner, "shadow")
        with m.only(0, 2):
            m.face([b, [b[0] - 0.09, *b[1:]], [c[0] - 0.09, *c[1:]], c], "gun")
            m.face([[a[0] - 0.09, *a[1:]], [b[0] - 0.09, *b[1:]], b, a], "gun")
    m.solid([[[-1.36, high, roof + 0.06], [1.36, high, roof + 0.06], [1.36, high + 0.12, roof + 0.02], [-1.36, high + 0.12, roof + 0.02]], [[1.36, high, roof + 0.06], [1.80, high, -0.95], [1.80, high + 0.12, -0.95], [1.36, high + 0.12, roof + 0.02]],
             [[-1.80, high, -0.95], [-1.36, high, roof + 0.06], [-1.36, high + 0.12, roof + 0.02], [-1.80, high + 0.12, -0.95]], [[1.80, high, -0.95], [-1.80, high, -0.95], [-1.80, high + 0.12, -0.95], [1.80, high + 0.12, -0.95]],
             [[-1.36, high + 0.12, roof + 0.02], [1.36, high + 0.12, roof + 0.02], [1.80, high + 0.12, -0.95], [-1.80, high + 0.12, -0.95]], [[1.36, high, roof + 0.06], [-1.36, high, roof + 0.06], [-1.80, high, -0.95], [1.80, high, -0.95]]], "team")
    with m.only(0, 2):
        # The back of the front plates, a slit for the aim, and the long ears of the range finder on the roof.
        for s in (1, -1):
            q = [[s * slot, low, lean(low) - 0.10], [s * 1.38, low, lean(low) - 0.10], [s * 1.24, high, lean(high) - 0.10], [s * slot, high, lean(high) - 0.10]]
            with m.same("back of the shield" + str(s)):
                m.face(q[::-1] if s > 0 else q, "shadow")
        y = axis + 0.55
        m.box([-0.92, y, lean(y) + 0.02], [0.42, 0.20, 0.12], "gun", bottom=True, bevel=0.02)
        m.tube([-1.15, high + 0.34, -0.25], [1.15, high + 0.34, -0.25], 0.13, "gun", 8)
        m.box([0, high + 0.24, -0.25], [0.55, 0.28, 0.45], "pale", bevel=0.03)
        with m.only(0, 1):
            for x in (-1.0, 1.0):
                m.box([x, high + 0.36, -0.13], [0.20, 0.16, 0.10], "lens")
    # A rack with shells behind the gun.
    with m.only(0, 2):
        for x in (-1.10, -0.86):
            with m.same("shell"):
                m.lathe([x, base + 0.45, -1.72], [(0.10, 0), (0.10, 0.50), (0.07, 0.66), (0.0, 0.80)], ["brass", "red", "red"], 8)
    # The gun slides back when it fires: a breech block, a thick jacket, rings, and a long barrel.
    m.part = 2
    with at(m, 0, axis, 0.05, 0, -0.07):
        long = 4.75
        circle = lambda r, z, n=14: [[r * np.cos(t), r * np.sin(t), z] for t in np.linspace(0, 2 * PI, n, endpoint=False)]
        body = [(0.40, -0.95), (0.42, -0.45), (0.42, 1.15), (0.36, 1.22), (0.36, 2.10), (0.29, 2.18), (0.24, long - 0.42)]
        muzzle = [(0.24, long - 0.42), (0.31, long - 0.34), (0.31, long - 0.04), (0.28, long), (0.155, long), (0.15, long - 0.25)]
        with m.only(0, 2):
            m.sheet([circle(r, z) for r, z in body], "gun", True)
            m.sheet([circle(r, z) for r, z in muzzle], "gun", True)
            m.disc([0, 0, long - 0.25], [0, 0, 1], 0.15, "dark", 14)
        with m.only(3):
            m.sheet([circle(r, z, 6) for r, z in ((0.44, -0.95), (0.40, 1.6), (0.28, 2.2), (0.28, long))], "gun", True)
            m.disc([0, 0, long], [0, 0, 1], 0.28, "dark", 6)
        m.box([0, 0, -1.20], [0.95, 0.90, 0.62], "steel", bottom=True, bevel=0.07)
        with m.only(0, 2):
            # Two bands of team paint near the muzzle, and the cylinders that catch the kick.
            for z in (3.20, 3.55):
                with m.same("band"):
                    m.sheet([circle(0.275, z), circle(0.268, z + 0.20)], "team", True)
            for x in (-0.24, 0.24):
                with m.same("cylinder of the kick"):
                    m.tube([x, 0.47, -0.70], [x, 0.47, 1.55], 0.13, "pale", 8)
                    m.tube([x, 0.47, 1.55], [x, 0.44, 1.95], 0.06, "steel", 6)
            m.tube([0.34, 0.02, -1.51], [0.34, -0.12, -1.72], 0.04, "brass", 5)
            m.disc([0, 0, -1.52], [0, 0, -1], 0.27, "dark", 12)
    m.part = 0
    return m


MODELS = {"oil-rig": (oil_rig, "buildings"), "lighthouse": (lighthouse, "buildings"), "field-hospital": (field_hospital, "buildings"), "radio-mast": (radio_mast, "buildings"), "fort-gun": (fort_gun, "buildings")}
