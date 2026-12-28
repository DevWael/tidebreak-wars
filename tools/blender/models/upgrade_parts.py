"""What upgrades put on units (game/UpgradeModels.cs): all of it is one model with one picture, so an army with every upgrade needs one material.

Each part has a number (m.part) and stands 8 m from the next one, so that none throws a shade on another; the game cuts the model into its parts and moves each
one back by that. Lengths are those of a usual tank: the game makes a part larger or smaller with its vehicle. What soldiers wear is made twice as large
as it is, or the bolts would be too small to measure.

What is painted with a name that ends in "team" takes the colour that the game gives to the part: the tip of a shell, a light, a leaf."""
import numpy as np

import details as d
import paints
from kit import Forge
from make_models import UP, lines, noise, smooth, unit
from trucks import drum

TURN = 2 * np.pi
APART = 8.0
BIG = 2.0    # how much larger the things of soldiers are made


# ---- Paint ----

def copper(s):
    """Wound wire, bright on its turns."""
    colour, rough, metal, glow, lift = paints.Paint.gun(s, (0.60, 0.265, 0.105))
    return colour, 0.38, 0.55, glow, lift


def bronze(s):
    green = smooth(0.58, 0.80, noise(s.P, 0.35, 501))[..., None] * 0.35
    return np.array([0.56, 0.385, 0.18]) * (0.85 + 0.3 * noise(s.P, 0.5, 502))[..., None] * (1 - green) + np.array([0.24, 0.44, 0.37]) * green, 0.5, 0.5, 0, 0


def sunmirror(s):
    """Polished gold: each petal mirrors another piece of the sky."""
    turn = np.arctan2(s.P[..., 0] - np.round(s.P[..., 0] / APART) * APART, s.P[..., 2])
    far = np.hypot(s.P[..., 0] - np.round(s.P[..., 0] / APART) * APART, s.P[..., 2])
    petal = np.floor((turn / TURN + 1 + 1 / 24) * 12) % 12
    tone = np.array([0.94, 1.10, 0.84, 1.04, 0.90, 1.12, 0.98, 0.82, 1.08, 0.92, 1.06, 0.88])[petal.astype(int)]
    band = 0.80 + 0.30 * smooth(0.2, 1.2, far) + 0.10 * np.sin(far * 9 + petal * 1.7)
    gold = np.array([0.93, 0.62, 0.155]) * (tone * band)[..., None]
    white = smooth(0.80, 0.97, tone * band - 0.08)[..., None] * 0.30
    return np.clip(gold * (1 - white) + np.array([1.0, 0.93, 0.66]) * white, 0, 1), 0.24, 0.35, 0, 0


def turquoise(s):
    return np.array([0.07, 0.44, 0.43]) * (0.85 + 0.3 * noise(s.P, 0.12, 503))[..., None], 0.3, 0.1, 0, 0


def flat(colour, rough=0.5, metal=0.05):
    """A coat of paint with a little life in it."""
    def made(s):
        run = smooth(0.50, 0.78, noise(s.P * [1, 0.15, 1], 0.22, 9)) * (1 - np.abs(s.N[1]))
        return np.array(colour) * (1 + 0.16 * (noise(s.P, 0.6, 3) - 0.5) - 0.13 * run)[..., None], rough + 0.2 * (noise(s.P, 0.3, 27) - 0.5), metal, 0, 0
    return made


def padded(colour):
    """Strong cloth over foam."""
    def made(s):
        fold = noise(s.P * [1, 0.5, 1], 0.30, 33) - 0.5
        weave = noise(s.P, 0.035, 34, 1) - 0.5
        return np.array(colour) * (1 + 0.30 * fold + 0.12 * weave)[..., None], 0.93, 0.0, 0, 0.012 * fold
    return made


def light(glow, ribs=0.0):
    """Shines in the colour that the game gives to it: bright in the middle."""
    def made(s):
        bar = 1 - (0.35 * smooth(0.35, 0.48, np.abs((s.b / ribs) % 1 - 0.5)) if ribs else 0)
        return np.array([0.96, 0.96, 0.96]) * np.broadcast_to(bar, s.a.shape)[..., None], 0.2, 0.0, glow, 0
    return made


def leaf(s):
    """A leaf from its stalk to its tip, with its rib and veins."""
    rib = smooth(0.05, 0.02, np.abs(s.a) / np.maximum(s.wide, 0.01))
    vein = smooth(0.35, 0.48, np.abs(((s.b + np.abs(s.a) * -0.9) / 0.055) % 1 - 0.5))
    tone = 0.74 + 0.34 * smooth(0.0, 1.0, s.b / np.maximum(s.high, 0.01)) + 0.24 * (noise(s.P, 0.16, 504) - 0.5)
    return np.array([0.74, 0.77, 0.70]) * (tone * (1 - 0.16 * vein) + 0.22 * rib)[..., None], 0.85, 0.0, 0, 0


COLOURS = dict(copper=copper, bronze=bronze, sunmirror=sunmirror, turquoise=turquoise, ceramic=flat((0.80, 0.78, 0.72), 0.3), fuel=flat((0.56, 0.075, 0.045), 0.42), platered=flat((0.45, 0.165, 0.115), 0.7),
               signal=flat((0.80, 0.51, 0.06)), shellsteel=flat((0.40, 0.42, 0.44), 0.35, 0.6), casing=flat((0.62, 0.44, 0.15), 0.3, 0.6), teal=flat((0.10, 0.31, 0.38), 0.4), skinwhite=flat((0.76, 0.785, 0.80)),
               slate=flat((0.20, 0.22, 0.24)), plank=paints.Paint.wood, vest=padded((0.95, 0.42, 0.08)), vestlow=padded((0.74, 0.28, 0.05)), webbing=padded((0.10, 0.10, 0.095)), stripe=padded((0.84, 0.86, 0.84)),
               tubelampteam=light(0.55, 0.30), glowteam=light(0.60), tiplampteam=light(0.30), leafteam=leaf)
for _name, _paint in COLOURS.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"sunmirror", "vest", "vestlow", "webbing", "stripe", "tubelampteam", "glowteam", "tiplampteam", "leafteam", "ceramic"}
paints.BARE |= dict(copper=0.45, bronze=0.4, casing=0.4, shellsteel=0.45)


# ---- Shapes ----

def near(m):
    """Only when one stands before it. From the normal height a part may have about 200 triangles."""
    return m.only(0, 1)


def lathe(m, base, profile, material, sides, far, cap=None, count=8):
    """A round body that has fewer rings from far: those with the numbers in far."""
    with m.only(0, 1):
        m.lathe(base, profile, material, sides, cap=cap)
    with m.only(2, 3):
        m.lathe(base, [profile[n] for n in far], material if isinstance(material, str) else material[0], count * 2, cap=cap)


def along(m, x, y, profile, material, sides, far, count=8, **ends):
    """The same along z."""
    with m.only(0, 1):
        drum(m, x, y, profile, material, sides, **ends)
    with m.only(2, 3):
        drum(m, x, y, [profile[n] for n in far], material, count, **ends)


def ring(m, at, radius, thick, material, sides=16, high=None):
    """A round ring that lies flat, with a round cross-section."""
    high = high or thick
    rows = [(radius + thick * np.cos(t), high * np.sin(t)) for t in np.linspace(-np.pi, np.pi, 5 if thick < 0.03 else 7)]
    m.lathe(at, rows, material, sides)


def ring_z(m, z, radius, thick, long, material, sides=18, count=8):
    """A broad band around the z axis with cut edges, seen from outside, in front and behind."""
    c, h = min(thick, long) * 0.3, long / 2
    along(m, 0, 0, [(z - h, radius - thick), (z - h, radius - c), (z - h + c, radius), (z + h - c, radius), (z + h, radius - c), (z + h, radius - thick)], material, sides, (0, 2, 3, 5), count)


def around(m, count, make, start=0.0):
    """The same thing so many times around the y axis of the part."""
    at, way = m.at.copy(), m.way.copy()
    for n in range(count):
        t = start + TURN * n / count
        m.way = way @ np.array([[np.cos(t), 0, np.sin(t)], [0, 1, 0], [-np.sin(t), 0, np.cos(t)]])
        make(n)
    m.at, m.way = at, way


def tower(m):
    """Arc Rounds: windings of copper between plates of clay, and three claws that hold the light."""
    lathe(m, [0, 0, 0], [(0.40, -0.12), (0.40, 0.05), (0.34, 0.10), (0.20, 0.13)], "gun", 12, (0, 1, 3), count=6)
    m.bolts([[0.36 * np.sin(t), 0.075, 0.36 * np.cos(t)] for t in np.linspace(0, TURN, 9)[:-1]], UP, 0.03)
    m.lathe([0, 0.1, 0], [(0.15, 0), (0.13, 1.25)], "ceramic", 10)
    for n in range(3):
        y, r = 0.45 + n * 0.36, 0.475 - 0.065 * n
        with near(m):
            m.lathe([0, y, 0], [(0.13, -0.155), (r * 0.72, -0.15), (r * 0.76, -0.12), (r * 0.72, -0.10)], "ceramic", 14)
        lathe(m, [0, y, 0], [(r * 0.62, -0.11), (r * 0.95, -0.095), (r, 0), (r * 0.95, 0.095), (r * 0.62, 0.115), (0.13, 0.115)], "copper", 16, (0, 2, 5))
        with m.baked():
            for k in np.linspace(-0.085, 0.085, 5):
                ring(m, [0, y + k, 0], r * (0.985 - abs(k) * 0.5), 0.022, "copper", 24)
    lathe(m, [0, 1.30, 0], [(0.24, -0.03), (0.24, 0.04), (0.10, 0.10)], "gun", 12, (0, 1, 2), count=6)
    # The claws bend around the ball at 1.65.
    with near(m):
        around(m, 3, lambda n: _claw(m), 0.5)
        m.hose([[0.33, 0.05, 0.14], [0.44, 0.25, 0.20], [0.36, 0.66, 0.16], [0.42, 0.95, 0.14], [0.20, 1.27, 0.08]], 0.03, "slate", 5)


def _claw(m):
    with m.same("claw"):
        m.hose([[0, 1.31, 0.18], [0, 1.42, 0.37], [0, 1.64, 0.41], [0, 1.82, 0.33]], 0.042, "bronze", 5)


def mast(m):
    """Sun Dishes: the post, with the motor and the toothed wheel that turn the dish after the sun."""
    m.lathe([0, 0, 0], [(0.40, -0.10), (0.40, 0.07), (0.30, 0.11), (0.17, 0.16)], "gun", 12)
    m.bolts([[0.35 * np.sin(t), 0.09, 0.35 * np.cos(t)] for t in np.linspace(0, TURN, 9)[:-1]], UP, 0.03)
    m.lathe([0, 0.1, 0], [(0.135, 0), (0.12, 0.92)], "bronze", 12)
    with near(m):
        for y in (0.36, 0.86):
            ring(m, [0, y, 0], 0.135, 0.04, "sunmirror", 12, 0.05)
    with m.only(0, 1):
        for t in np.linspace(0, TURN, 13)[:-1]:
            with m.same("tooth"):
                m.at, was = m.at.copy(), m.at
                turn = np.array([[np.cos(t), 0, np.sin(t)], [0, 1, 0], [-np.sin(t), 0, np.cos(t)]])
                m.way, old = m.way @ turn, m.way
                m.box([0, 0.99, 0.315], [0.09, 0.11, 0.09], "bronze", bottom=True, taper=(0.7, 1))
                m.way, m.at = old, was
    m.lathe([0, 0.99, 0], [(0.12, -0.06), (0.28, -0.055), (0.28, 0.055), (0.10, 0.06)], "bronze", 14)
    m.box([0.25, 0.70, 0.02], [0.24, 0.34, 0.26], "slate", bottom=True, bevel=0.03)
    with near(m):
        m.lathe([0.25, 0.86, 0.02], [(0.10, 0), (0.10, 0.06), (0.05, 0.09)], "gun", 10, cap="gun")
    # The fork in which the dish hangs.
    for side in (-1, 1):
        m.solid([[[side * 0.20 + a * 0.045, y, z] for a, y, z in f] for f in (
            [(1, 1.02, 0.12), (1, 1.02, -0.12), (1, 1.52, -0.07), (1, 1.52, 0.07)], [(-1, 1.02, -0.12), (-1, 1.02, 0.12), (-1, 1.52, 0.07), (-1, 1.52, -0.07)],
            [(-1, 1.02, 0.12), (1, 1.02, 0.12), (1, 1.52, 0.07), (-1, 1.52, 0.07)], [(1, 1.02, -0.12), (-1, 1.02, -0.12), (-1, 1.52, -0.07), (1, 1.52, -0.07)], [(-1, 1.52, 0.07), (1, 1.52, 0.07), (1, 1.52, -0.07), (-1, 1.52, -0.07)])], "bronze", 0.015)
        with near(m):
            m.tube([side * 0.15, 1.45, 0], [side * 0.29, 1.45, 0], 0.075, "gun", 10)
    with near(m):
        m.hose([[0.30, 0.55, 0.08], [0.36, 0.40, 0.16], [0.26, 0.18, 0.26]], 0.025, "slate", 5)


def dish(m):
    """Twelve petals of polished gold around a hub, ribs behind them, and an eye on three legs that catches the light. It looks along y from the place where it hangs."""
    rim, deep = 1.25, 0.44
    y = lambda r: 0.02 + deep * (r / rim) ** 2
    def petal(rows, columns, half, out, up):
        grid = []
        for r in rows:
            wide = half * (1.0 if r < rim * 0.97 else 0.80)
            line = [[np.sin(t) * r, y(r) + out + (0.022 * (abs(t) / half) ** 2 * r), np.cos(t) * r] for t in np.linspace(-wide, wide, columns)]
            grid.append(line[::-1] if up else line)
        return grid
    half = TURN / 24
    with m.only(0, 1):
        around(m, 12, lambda n: m.sheet(petal((0.20, 0.55, 0.88, 1.12, rim * 0.99, rim * 1.045), 4, half - 0.012, 0.0, True), "sunmirror", crease=60))
        def behind(n):
            with m.same("behind"):
                m.sheet(petal((0.20, 0.62, 1.12, rim * 0.99, rim * 1.045), 3, half - 0.012, -0.035, False), "bronze", crease=60)
                # A rib along the middle of each petal.
                a, b, c = ([0, y(r) - 0.035, r] for r in (0.24, 0.72, 1.20))
                low = lambda p, h: [p[0], p[1] - h, p[2]]
                w = np.array([0.022, 0, 0])
                left = [np.array(p) - w for p in (a, b, c)], [np.array(low(p, h)) - w for p, h in ((a, 0.17), (b, 0.11), (c, 0.03))]
                right = [[p + 2 * w for p in line] for line in left]
                for k in (0, 1):
                    m.solid([[left[1][k], left[1][k + 1], left[0][k + 1], left[0][k]], [right[1][k + 1], right[1][k], right[0][k], right[0][k + 1]], [right[1][k], right[1][k + 1], left[1][k + 1], left[1][k]]], "gun")
        around(m, 12, behind)
        ring(m, [0, y(0.72) - 0.07, 0], 0.72, 0.035, "gun", 24)
        ring(m, [0, y(1.10) - 0.045, 0], 1.10, 0.028, "turquoise", 24)
    with m.only(2, 3):
        circle = lambda r, up, count=12: [[np.sin(t) * r, y(r) - (0 if up else 0.04), np.cos(t) * r] for t in (np.linspace(TURN, 0, count, endpoint=False) if up else np.linspace(0, TURN, count, endpoint=False))]
        for up, paint in ((True, "sunmirror"), (False, "bronze")):
            m.sheet([circle(r, up) for r in (0.20, 0.72, rim * 1.02)], paint, True, 60, coarse=(range(3), range(12)))
    # The hub, with a ring of turquoise around it.
    lathe(m, [0, 0, 0], [(0.15, 0.03), (0.22, 0.04), (0.24, 0.075), (0.19, 0.10)], "turquoise", 14, (0, 2, 3), count=6)
    with near(m):
        m.lathe([0, 0, 0], [(0.19, 0.09), (0.13, 0.14), (0.06, 0.16)], "bronze", 12, cap="bronze")
    lathe(m, [0, 0, 0], [(0.12, -0.24), (0.22, -0.20), (0.25, -0.05), (0.22, 0.02)], "gun", 12, (0, 2), count=6)
    m.disc([0, -0.24, 0], [0, -1, 0], 0.12, "gun", 10)
    # Three legs and the eye.
    with near(m):
        def leg(n):
            with m.same("leg"):
                m.tube([0, y(0.80), 0.80], [0, 0.79, 0.20], 0.022, "bronze", 5, ends=False)
        around(m, 3, leg, 0.26)
    lathe(m, [0, 0.80, 0], [(0.17, -0.055), (0.225, -0.045), (0.225, 0.045), (0.17, 0.055)], "bronze", 14, (0, 1, 2, 3), count=6)
    lathe(m, [0, 0.80, 0], [(0.001, -0.20), (0.11, -0.17), (0.19, -0.06), (0.19, 0.06), (0.11, 0.17), (0.001, 0.20)], "glowteam", 14, (0, 2, 3, 5), count=6)


def jet(m):
    """Water Jets: a pump with a glowing ring, a steering nozzle, and its bracket. The water leaves it along -z."""
    along(m, 0, 0, [(-0.52, 0.47), (-0.30, 0.51), (0.35, 0.51), (0.66, 0.45), (0.86, 0.32), (0.95, 0.14)], "skinwhite", 18, (0, 2, 5), front="gun")
    with near(m):
        ring_z(m, 0.36, 0.545, 0.06, 0.12, "gun")
        ring_z(m, -0.18, 0.545, 0.06, 0.12, "gun")
    # The glowing ring, and behind it the collar that steers.
    along(m, 0, 0, [(-0.64, 0.50), (-0.62, 0.56), (-0.52, 0.56), (-0.50, 0.46)], "glowteam", 18, (0, 1, 3))
    along(m, 0, 0, [(-0.98, 0.36), (-1.0, 0.41), (-0.96, 0.46), (-0.64, 0.52), (-0.62, 0.46)], "skinwhite", 18, (0, 2, 3))
    inside = lambda r, z: [[r * np.cos(t), r * np.sin(t), z] for t in np.linspace(TURN, 0, 18, endpoint=False)]
    with near(m):
        m.sheet([inside(0.37, -0.98), inside(0.30, -0.55)], "dark", True, 35)
        m.disc([0, 0, -0.56], [0, 0, -1], 0.31, "black", 14)
    with m.only(2, 3):
        m.disc([0, 0, -0.95], [0, 0, -1], 0.36, "black", 12)
    with near(m):
        for k in range(5):
            t = k * TURN / 5 + 0.3
            a, side = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0]) * 0.02
            quad = [a * 0.05 - side, a * 0.33 - side, a * 0.33 + side, a * 0.05 + side]
            z = np.array([0, 0, 1])
            m.solid([[p - z * 0.86 for p in quad][::-1], [quad[1] - z * 0.86, quad[0] - z * 0.86, quad[0] - z * 0.57, quad[1] - z * 0.57], [quad[3] - z * 0.86, quad[2] - z * 0.86, quad[2] - z * 0.57, quad[3] - z * 0.57]], "steel")
        drum(m, 0, 0, [(-0.93, 0.02), (-0.86, 0.075), (-0.58, 0.085)], "bronze", 10)
    # Slots through which it drinks, on both sides, and a rib with the piston of the collar.
    for side in (-1, 1):
        for k in range(3):
            t = (0.0 if side > 0 else np.pi) + (k - 1) * 0.30
            with m.baked():
                m.box([0.505 * np.cos(t), 0.505 * np.sin(t), 0.08], [0.05, 0.05, 0.34], "black", bottom=True)
        with near(m):
            m.tube([side * 0.36, 0.42, -0.22], [side * 0.36, 0.40, -0.72], 0.045, "gun", 6)
            m.tube([side * 0.36, 0.42, 0.24], [side * 0.36, 0.42, -0.24], 0.065, "signal", 8)
    m.box([0, 0.60, 0.28], [0.26, 0.26, 0.84], "gun", bottom=True, bevel=0.03, taper=(1.3, 1))
    m.row([-0.14, 0.735, -0.05], [-0.14, 0.735, 0.62], UP, 0.16, 0.025)
    m.row([0.14, 0.735, -0.05], [0.14, 0.735, 0.62], UP, 0.16, 0.025)


def firedrum(m):
    """Fire Shells: a drum of fuel in its cradle, with hoops, a valve in front and a burner behind."""
    along(m, 0, 0, [(-0.74, 0.28), (-0.80, 0.36), (-0.76, 0.42), (-0.28, 0.43), (-0.25, 0.455), (-0.19, 0.455), (-0.16, 0.43), (0.16, 0.43), (0.19, 0.455), (0.25, 0.455), (0.28, 0.43), (0.76, 0.42), (0.80, 0.36), (0.74, 0.28)], "fuel", 18, (1, 3, 10, 12), 9, front="fuel", back="fuel")
    for z in (-0.52, 0.52):
        ring_z(m, z, 0.475, 0.06, 0.15, "signal")
        with near(m):
            m.box([0.0, 0.49, z], [0.14, 0.06, 0.10], "gun", bevel=0.012)
        m.box([0, -0.40, z], [0.80, 0.22, 0.20], "gun", bottom=True, bevel=0.03, taper=(0.86, 1))
    # The valve, with a wheel to turn it.
    with near(m):
        m.tube([0, 0.12, 0.72], [0, 0.12, 0.90], 0.075, "casing", 8)
        m.tube([0, 0.12, 0.88], [0, 0.12, 0.91], 0.14, "slate", 10)
        m.tube([-0.17, -0.12, 0.72], [-0.17, -0.12, 0.86], 0.08, "casing", 8)
        m.hose([[0.0, 0.12, 0.86], [0.16, 0.36, 0.86], [0.24, 0.50, 0.66], [0.25, 0.50, 0.0], [0.24, 0.50, -0.60], [0.18, 0.34, -0.82], [0.08, 0.20, -0.84]], 0.035, "slate", 6)
    # The burner: a ring of iron around the flame, black from the heat.
    along(m, 0, 0.05, [(-1.02, 0.25), (-1.05, 0.30), (-1.0, 0.34), (-0.82, 0.31), (-0.76, 0.24)], "rust", 14, (0, 2, 4))
    with near(m):
        m.sheet([[[0.26 * np.cos(t), 0.05 + 0.26 * np.sin(t), -1.03] for t in np.linspace(TURN, 0, 14, endpoint=False)], [[0.20 * np.cos(t), 0.05 + 0.20 * np.sin(t), -0.80] for t in np.linspace(TURN, 0, 14, endpoint=False)]], "dark", True, 35)
    m.weld([[0.425 * np.cos(t), 0.425 * np.sin(t), 0.0] for t in np.linspace(0, TURN, 20)], 0.012)
    with m.baked():
        m.box([0.425, 0.06, 0.0], [0.03, 0.26, 0.20], "signal", bottom=True)
        m.box([-0.425, 0.06, 0.0], [0.03, 0.26, 0.20], "signal", bottom=True)


def brick(m, at, size, paint="platered", top="shellsteel"):
    """One block of armour that blows up when it is hit: a sloped box with a lid."""
    x, y, z = at
    w, h, l = size
    m.box([x, y, z], [w, h, l], paint, bevel=0.028, taper=(0.92, 0.92))
    m.box([x, y + h / 2 + 0.02, z], [w * 0.68, 0.05, l * 0.66], top, bevel=0.012)
    m.bolts([[x + a * w * 0.27, y + h / 2 + 0.045, z + b * l * 0.26] for a in (-1, 1) for b in (-1, 1)], UP, 0.024)


def plate_front(m):
    """Blast Plates on the nose: six bricks on a frame."""
    m.box([0, -0.14, 0], [1.30, 0.14, 1.10], "gun", bevel=0.02)
    for x in (-0.44, 0, 0.44):
        for z in (-0.285, 0.285):
            with m.same("brick"):
                m.place(m.home[0] + x, m.home[1], m.home[2] + z)
                brick(m, [0, 0.055, 0], [0.42, 0.25, 0.54])
    m.place(*m.home)
    for x in (-0.22, 0.22):
        with near(m):
            m.box([x, -0.06, 0.575], [0.10, 0.16, 0.08], "steel", bottom=True, bevel=0.012)


def plate_side(m):
    """Blast Plates on the flank: two bricks, one over the other. They look along x."""
    m.box([-0.12, 0, 0], [0.12, 1.02, 1.14], "gun", bottom=True, bevel=0.02)
    turn = np.array([[0, 1.0, 0], [0, 0, 1.0], [1.0, 0, 0]])
    for y in (-0.27, 0.27):
        for z in (-0.295, 0.295):
            with m.same("side brick"):
                m.place(m.home[0], m.home[1] + y, m.home[2] + z)
                m.way = turn
                brick(m, [0, 0.05, 0], [0.56, 0.22, 0.50])
    m.place(*m.home)
    m.way = np.eye(3)
    for z in (-0.44, 0.44):
        with near(m):
            m.box([-0.10, 0.56, z], [0.18, 0.12, 0.10], "steel", bottom=True, bevel=0.012)


def flares(m):
    """Sky Flares: a white pod with six cartridges that glow in their cells."""
    outline = lambda z, w, h, y=0.0: [[x * w, y + b * h, z] for x, b in ((0.31, -0.10), (0.31, 0.10), (0.22, 0.18), (-0.22, 0.18), (-0.31, 0.10), (-0.31, -0.10), (-0.20, -0.18), (0.20, -0.18))]
    m.loft([outline(-0.82, 0.55, 0.45, -0.03), outline(-0.66, 1, 1), outline(0.62, 1, 1), outline(0.88, 0.45, 0.35, -0.05)], "skinwhite", True, 30, coarse=(range(4), range(8)))
    m.box([0, 0.17, -0.02], [0.50, 0.07, 1.26], "gun", bevel=0.015)
    for z in (-0.42, 0, 0.42):
        for x in (-0.115, 0.115):
            with m.same("cell"):
                m.place(m.home[0] + x, m.home[1] + 0.20, m.home[2] + z)
                with near(m):
                    m.lathe([0, 0, 0], [(0.115, 0), (0.115, 0.05), (0.09, 0.05)], "steel", 10)
                lathe(m, [0, 0, 0], [(0.092, 0.03), (0.085, 0.10), (0.05, 0.145), (0.001, 0.155)], "tiplampteam", 10, (0, 1, 3), count=5)
    m.place(*m.home)
    for z in (-0.21, 0.21):
        m.gap([[-0.25, 0.207, z], [0.25, 0.207, z]], UP, 0.02)
    for x in (-1, 1):
        m.outline([[x * 0.311, -0.08, x * 0.5], [x * 0.311, -0.08, -x * 0.5], [x * 0.311, 0.08, -x * 0.5], [x * 0.311, 0.08, x * 0.5]], 0.012, 0, 0.016)
        m.box([x * 0.20, -0.21, 0.1], [0.07, 0.12, 0.5], "gun", bottom=True, bevel=0.012)


def rack(m):
    """Marker Shells and Salt Shells: four shells in a rack. Their tips have the colour of the shots."""
    m.box([0, 0.05, 0], [1.16, 0.12, 1.20], "gun", bottom=True, bevel=0.02)
    with near(m):    # brackets below: they show where the rack reaches over the edge of a hull
        for z in (-0.36, 0.36):
            m.box([0, -0.13, z], [0.40, 0.26, 0.09], "slate", bottom=True, bevel=0.012, taper=(2.2, 1))
    for x in (-0.55, 0, 0.55):
        m.box([x, 0.27, 0], [0.05, 0.36, 1.16], "slate", bottom=True, bevel=0.012)
    for z in (-0.57, 0, 0.57):
        m.box([0, 0.36, z], [1.12, 0.12, 0.05], "slate", bottom=True, bevel=0.012)
    for x in (-1, 1):
        for z in (-0.4, 0.4):
            m.bolts([[x * 0.578, 0.30, z]], [x, 0, 0], 0.03)
    for x in (-0.275, 0.275):
        for z in (-0.29, 0.29):
            with m.same("shell"):
                m.place(m.home[0] + x, m.home[1], m.home[2] + z)
                lathe(m, [0, 0, 0], [(0.20, 0.10), (0.20, 0.16), (0.18, 0.18), (0.18, 0.60)], "casing", 14, (2, 3), count=6)
                lathe(m, [0, 0, 0], [(0.17, 0.60), (0.175, 0.80), (0.19, 0.81), (0.19, 0.86), (0.175, 0.87)], ["shellsteel", "copper", "copper", "copper"], 14, (0, 4), count=6)
                lathe(m, [0, 0, 0], [(0.172, 0.87), (0.158, 1.02), (0.12, 1.15), (0.065, 1.25), (0.001, 1.27)], "tiplampteam", 14, (0, 2, 4), count=6)
                with near(m):
                    m.lathe([0, 0, 0], [(0.066, 1.245), (0.05, 1.30), (0.001, 1.315)], "shellsteel", 10)
    m.place(*m.home)
    with near(m):
        for z in (-0.29, 0.29):    # a belt around each pair
            m.box([0, 0.50, z + 0.19], [0.92, 0.07, 0.03], "webbing", bottom=True)
            m.box([0, 0.50, z - 0.19], [0.92, 0.07, 0.03], "webbing", bottom=True)
            for x in (-1, 1):
                m.box([x * 0.465, 0.50, z], [0.03, 0.07, 0.40], "webbing", bottom=True)


def arm_foot(m):
    """Repair Arms: the turning foot, with a toothed ring and its motor."""
    m.lathe([0, 0, 0], [(0.50, -0.12), (0.50, 0.06), (0.44, 0.09)], "gun", 16)
    m.lathe([0, 0, 0], [(0.44, 0.08), (0.42, 0.24), (0.34, 0.30), (0.10, 0.32)], "signal", 16, cap="signal")
    with m.baked():
        for t in np.linspace(0, TURN, 25)[:-1]:
            m.tube([0.50 * np.sin(t), -0.04, 0.50 * np.cos(t)], [0.50 * np.sin(t), 0.05, 0.50 * np.cos(t)], 0.032, "steel", 6)
    m.bolts([[0.38 * np.sin(t), 0.27, 0.38 * np.cos(t)] for t in np.linspace(0, TURN, 9)[:-1]], UP, 0.028)
    for side in (-1, 1):
        m.box([side * 0.25, 0.38, 0], [0.09, 0.34, 0.38], "gun", bottom=True, bevel=0.02, taper=(1, 0.6))
    m.tube([-0.33, 0.46, 0], [0.33, 0.46, 0], 0.085, "steel", 10)
    m.box([-0.02, 0.16, -0.50], [0.34, 0.30, 0.22], "slate", bottom=True, bevel=0.03)


def beam(m, a, b, wide, deep, deep_end, paint, holes=0):
    """A beam along y with a waist, and holes that make it light."""
    m.box([0, (a + b) / 2, 0], [wide, b - a, deep], paint, bottom=True, bevel=0.025, taper=(1, deep_end / deep))
    for k in range(holes):
        y = a + (b - a) * (k + 0.8) / (holes + 0.6)
        for side in (-1, 1):
            with m.baked():
                m.tube([side * (wide / 2 - 0.03), y, 0], [side * (wide / 2 + 0.004), y, 0], deep * 0.24, "black", 12)
                for t in np.linspace(0, TURN, 13)[:-1]:
                    m.bolts([[side * wide / 2, y + deep * 0.29 * np.cos(t), deep * 0.29 * np.sin(t)]], [side, 0, 0], 0.012)


def arm_upper(m):
    """From the foot to the elbow, 1.9 m along y. The piston lies on its back."""
    beam(m, 0.16, 1.66, 0.30, 0.42, 0.30, "signal", 3)
    m.tube([-0.19, 0, 0], [0.19, 0, 0], 0.20, "gun", 12)
    m.box([0, 0.14, 0], [0.32, 0.24, 0.36], "signal", bottom=True, bevel=0.03)
    for y in (1.44, 1.56):
        m.box([0, y, 0], [0.315, 0.055, 0.335], "slate", bottom=True)
    for side in (-1, 1):
        m.box([side * 0.17, 1.78, 0], [0.07, 0.44, 0.30], "slate", bottom=True, bevel=0.02)
    m.tube([-0.25, 1.9, 0], [0.25, 1.9, 0], 0.17, "gun", 12)
    m.bolts([[s * 0.25, 1.9 + 0.11 * np.cos(t), 0.11 * np.sin(t)] for s in (1,) for t in np.linspace(0, TURN, 7)[:-1]], [1, 0, 0], 0.022)
    m.bolts([[-0.25, 1.9 + 0.11 * np.cos(t), 0.11 * np.sin(t)] for t in np.linspace(0, TURN, 7)[:-1]], [-1, 0, 0], 0.022)
    m.tube([0, 0.30, -0.29], [0, 1.02, -0.27], 0.085, "gun", 10)
    m.tube([0, 1.0, -0.27], [0, 1.52, -0.23], 0.042, "steel", 8)
    for y, z in ((0.32, -0.24), (1.50, -0.18)):
        m.box([0, y, z], [0.16, 0.12, 0.16], "slate", bottom=True, bevel=0.015)
    m.hose([[0.10, 0.36, -0.24], [0.19, 0.62, -0.26], [0.19, 1.20, -0.22], [0.12, 1.62, -0.20], [0.10, 1.86, -0.22]], 0.026, "rubber", 5)


def arm_lower(m):
    """From the elbow to the hand, 1.6 m along y: a slim beam, and a hand with three fingers and a torch."""
    beam(m, 0.10, 1.22, 0.22, 0.30, 0.20, "signal", 2)
    m.tube([-0.12, 0, 0], [0.12, 0, 0], 0.15, "slate", 10)
    m.tube([0, 1.18, 0], [0, 1.40, 0], 0.12, "gun", 10)
    m.tube([0, 1.38, 0], [0, 1.50, 0], 0.20, "steel", 12)
    m.tube([0, 1.28, 0], [0, 1.32, 0], 0.145, "copper", 12)
    with near(m):
        for t in (0.0, TURN / 3, 2 * TURN / 3):
            with m.same("finger"):
                m.way, old = m.way @ np.array([[np.cos(t), 0, np.sin(t)], [0, 1, 0], [-np.sin(t), 0, np.cos(t)]]), m.way
                m.hose([[0, 1.47, 0.13], [0, 1.60, 0.24], [0, 1.74, 0.22], [0, 1.85, 0.12]], 0.045, "steel", 5)
                m.way = old
    m.tube([0, 1.48, 0], [0, 1.64, 0], 0.055, "casing", 8)
    m.lathe([0, 1.64, 0], [(0.050, 0), (0.035, 0.09), (0.001, 0.11)], "glowteam", 8)
    m.hose([[0.08, 0.12, -0.18], [0.13, 0.50, -0.22], [0.12, 0.95, -0.19], [0.07, 1.36, -0.13]], 0.024, "rubber", 5)


def dustwheel(m):
    """Dust Wheels: a wheel with six scoops. It turns around x."""
    m.way = np.array([[0, 1.0, 0], [1.0, 0, 0], [0, 0, -1.0]])    # built around y
    m.lathe([0, 0, 0], [(0.50, -0.40), (0.58, -0.36), (0.58, 0.36), (0.50, 0.40)], "rubber", 18)
    for side in (-1, 1):
        rows = [(0.50, side * 0.40), (0.42, side * 0.41), (0.36, side * 0.30), (0.16, side * 0.28), (0.13, side * 0.43), (0.001, side * 0.44)]
        with near(m):
            m.lathe([0, 0, 0], rows if side > 0 else rows[::-1], ["signal", "slate", "slate", "signal", "gun"] if side > 0 else ["gun", "signal", "slate", "slate", "signal"], 16)
        with m.only(2, 3):
            m.disc([0, side * 0.36, 0], [0, side, 0], 0.50, "signal", 12)
        m.bolts([[0.26 * np.sin(t), side * 0.295, 0.26 * np.cos(t)] for t in np.linspace(0, TURN, 9)[:-1]], [0, side, 0], 0.03)
    def scoop(n):
        with m.same("scoop"):
            # A bent blade: its foot on the rim, its lip forward, with a rib behind it.
            line = [(0.54, 0.0), (0.70, 0.02), (0.82, 0.12)]
            for low, up in (((-1), 1),):
                front = [[[x, y, z + 0.02] for x in (-0.38, 0.38)] for y, z in line]
                rows = lambda out, back: [[[r_z[1] + out, x, r_z[0]] for x in ((-0.37, 0.37) if back else (0.37, -0.37))] for r_z in line]
                m.sheet(rows(0.022, True), "signal", crease=60)
                m.sheet(rows(-0.022, False), "signal", crease=60)
                with near(m):
                    m.sheet([[[line[-1][1] - 0.022, 0.37, line[-1][0]], [line[-1][1] - 0.022, -0.37, line[-1][0]]], [[line[-1][1] + 0.022, 0.37, line[-1][0]], [line[-1][1] + 0.022, -0.37, line[-1][0]]]][::-1], "steel", crease=60)
    around(m, 6, scoop)
    m.way = np.eye(3)


def dustfork(m):
    """What holds a dust wheel: an axle and an arm on each side of it to the vehicle, one with a spring. The wheel stands at its origin."""
    m.tube([-0.60, 0, 0], [0.60, 0, 0], 0.09, "gun", 10)
    for x in (-0.54, 0.54):
        with m.same("arm"):
            m.place(m.home[0] + x, m.home[1], m.home[2])
            m.solid(_bar((0, 0.0, -0.12), (0, 0.42, 1.10), 0.10, 0.20), "slate", 0.02)
    m.place(*m.home)
    with near(m):
        m.tube([-0.54, 0.22, 0.10], [-0.54, 0.66, 0.70], 0.05, "steel", 6)
        m.tube([-0.54, 0.34, 0.26], [-0.54, 0.60, 0.62], 0.095, "signal", 8)
    m.box([0, 0.52, 1.02], [1.24, 0.30, 0.16], "gun", bottom=True, bevel=0.02)


def _bar(a, b, wide, high):
    a, b = np.array(a, float), np.array(b, float)
    along = unit(b - a)
    side = unit(np.cross(UP, along)) * wide / 2
    up = np.cross(along, unit(side)) * high / 2
    p = [[c - side - up, c + side - up, c + side + up, c - side + up] for c in (a, b)]
    return [p[1], p[0][::-1]] + [[p[0][k], p[0][(k + 1) % 4], p[1][(k + 1) % 4], p[1][k]] for k in range(4)]


def shockdrum(m):
    """Shock Shells: a cage of steel and copper around a core that glows. It lies along z, 0.95 m over the deck."""
    for z, paint in ((-0.66, "shellsteel"), (0, "copper"), (0.66, "shellsteel")):
        with m.same(f"hoop {paint}"):
            m.place(m.home[0], m.home[1], m.home[2] + z)
            ring_z(m, 0, 0.86, 0.20, 0.30, paint, 20)
            for face, way in ((0.15, 1), (-0.15, -1)):
                angles = np.linspace(0, TURN, 20, endpoint=False)[::way]
                rows = [[[r * np.cos(t), r * np.sin(t), face] for t in angles] for r in ((0.80, 0.56) if way > 0 else (0.80, 0.56))]
                m.sheet(rows, paint, True, 35)
            m.bolts([[0.70 * np.cos(t), 0.70 * np.sin(t), 0.15] for t in np.linspace(0, TURN, 13)[:-1]], [0, 0, 1], 0.035)
            m.bolts([[0.70 * np.cos(t), 0.70 * np.sin(t), -0.15] for t in np.linspace(0, TURN, 13)[:-1]], [0, 0, -1], 0.035)
    m.place(*m.home)
    for n in range(8):
        t = TURN * (n + 0.5) / 8
        with m.same("bar"), near(m):
            m.tube([0.66 * np.cos(t), 0.66 * np.sin(t), -0.92], [0.66 * np.cos(t), 0.66 * np.sin(t), 0.92], 0.055, "gun", 6)
    along(m, 0, 0, [(-1.02, 0.36), (-0.95, 0.44), (0.95, 0.44), (1.02, 0.36)], "tubelampteam", 16, (1, 2))
    for z, way in ((1.0, 1), (-1.0, -1)):
        along(m, 0, 0, [(z - way * 0.10, 0.50), (z + way * 0.08, 0.50), (z + way * 0.16, 0.40), (z + way * 0.18, 0.18)][::way], "gun", 16, (1, 3) if way > 0 else (0, 2), **({"front": "copper"} if way > 0 else {"back": "copper"}))
    for z in (-0.66, 0.66):
        m.box([0, -0.86, z], [1.24, 0.34, 0.24], "gun", bottom=True, bevel=0.03, taper=(0.80, 1))
    m.box([0, -0.98, 0], [1.30, 0.12, 1.7], "slate", bottom=True, bevel=0.02)


def crate(m, w, h, l, lid=True):
    """A strong box with corners of steel, handles and a lock. Its middle is the origin."""
    m.box([0, 0, 0], [w * 0.95, h * 0.95, l * 0.95], "signal", bottom=True, bevel=0.015)
    e = 0.09
    for x in (-1, 1):
        for z in (-1, 1):
            with m.same("post"):
                m.box([x * (w - e) / 2, 0, z * (l - e) / 2], [e, h, e], "slate", bottom=True, bevel=0.012)
    for y in (-1, 1):
        for z in (-1, 1):
            with near(m) if y < 0 else m.only(0, 3):
                m.box([0, y * (h - e) / 2, z * (l - e) / 2], [w - 2 * e, e, e], "slate", bottom=True, bevel=0.012)
                m.box([z * (w - e) / 2, y * (h - e) / 2, 0], [e, e, l - 2 * e], "slate", bottom=True, bevel=0.012)
    for z in (-1, 1):
        face = [[-w * 0.36 * z, -h * 0.36, z * l * 0.476], [w * 0.36 * z, -h * 0.36, z * l * 0.476], [w * 0.36 * z, h * 0.36, z * l * 0.476], [-w * 0.36 * z, h * 0.36, z * l * 0.476]]
        m.outline(face, 0.02, 0, 0.02)
        with near(m):
            m.box([0, h * 0.08, z * l * 0.50], [0.16, 0.12, 0.05], "gun", bottom=True, bevel=0.01)
        side = [[z * w * 0.476, -h * 0.36, l * 0.36 * z], [z * w * 0.476, -h * 0.36, -l * 0.36 * z], [z * w * 0.476, h * 0.36, -l * 0.36 * z], [z * w * 0.476, h * 0.36, l * 0.36 * z]]
        m.outline(side, 0.02, 0, 0.02)
        with m.only(0, 1):
            m.hose([[z * w * 0.475, 0.0, 0.12], [z * w * 0.53, 0.02, 0.10], [z * w * 0.53, 0.02, -0.10], [z * w * 0.475, 0.0, -0.12]], 0.018, "gun", 5)


def crate_shut(m):
    crate(m, 0.86, 0.80, 0.86)
    for a, b in (((-0.27, -0.27), (0.27, 0.27)), ((-0.27, 0.27), (0.27, -0.27))):
        m.gap([[a[0], 0.382, a[1]], [b[0], 0.382, b[1]]], UP, 0.035)


def crate_open(m):
    """The small one on top is open: a toothed wheel, a spring and a pipe look out."""
    crate(m, 0.70, 0.62, 0.70)
    m.box([0, 0.33, 0], [0.50, 0.03, 0.50], "black")
    m.way, old = np.array([[1, 0, 0], [0, np.cos(1.1), -np.sin(1.1)], [0, np.sin(1.1), np.cos(1.1)]]) @ m.way, m.way
    m.at = m.home + np.array([0.02, 0.43, 0.02])
    m.lathe([0, 0, 0], [(0.05, -0.045), (0.22, -0.045), (0.22, 0.045), (0.05, 0.045)], "steel", 14)
    for t in np.linspace(0, TURN, 11)[:-1]:
        with m.same("cog"), near(m):
            m.way, was = m.way @ np.array([[np.cos(t), 0, np.sin(t)], [0, 1, 0], [-np.sin(t), 0, np.cos(t)]]), m.way
            m.box([0, 0, 0.245], [0.07, 0.085, 0.08], "steel", bottom=True, taper=(1, 1))
            m.way = was
    m.way = old
    m.place(*m.home)
    m.tube([-0.20, 0.26, -0.18], [-0.27, 0.66, -0.12], 0.055, "copper", 8)
    m.tube([0.18, 0.26, -0.20], [0.22, 0.52, -0.22], 0.075, "gun", 8)
    with m.baked():
        for k in np.linspace(0.30, 0.50, 6):
            ring(m, [0.205, k, -0.21], 0.078, 0.014, "steel", 14)


def tuft(m):
    """Leaf Nets: a twig with leaves that spread from one place, 1 m wide. Each leaf is folded along its rib and bends down at its tip. They are drawn from both sides."""
    def one(turn, rise, long, wide, bend=True):
        way, side = np.array([np.sin(turn), 0, np.cos(turn)]), np.array([np.cos(turn), 0, -np.sin(turn)])
        foot, middle, tip = way * 0.03, way * long * 0.52 + UP * (rise * long * 0.62), way * long + UP * (rise * long * 0.62 - 0.05)
        drop = UP * wide * 0.28
        rows = [[foot + side * 0.012, foot, foot - side * 0.012], [middle + side * wide - drop, middle, middle - side * wide - drop], [tip + side * 0.004, tip, tip - side * 0.004]]
        m.sheet(rows, "leafteam", crease=85, coarse=(range(3), [0, 2]))
    with m.whole():
        with m.only(0, 1):
            for n in range(11):
                one(n * 2.4, 0.15 + 0.75 * (n % 3) / 2, 0.60 - 0.05 * (n % 4), 0.095 + 0.02 * (n % 2))
        with m.only(2, 3):
            for n in range(5):
                one(n * TURN / 5 * 2, 0.2 + 0.5 * (n % 2), 0.60, 0.17)


def drone(m):
    """Wing Drones: a small flyer with four rings and a gun. Its rotors are a part of their own."""
    oval = lambda z, w, h, y: [[w * np.cos(t), y + h * np.sin(t), z] for t in np.linspace(0, TURN, 12, endpoint=False)]
    m.loft([oval(-0.60, 0.06, 0.05, 0.05), oval(-0.44, 0.17, 0.12, 0.03), oval(-0.12, 0.29, 0.19, 0.01), oval(0.22, 0.30, 0.20, 0), oval(0.46, 0.21, 0.15, -0.02), oval(0.58, 0.10, 0.08, -0.04)], "skinwhite", True, 40)
    m.box([0, 0.17, -0.06], [0.24, 0.08, 0.46], "teal", bevel=0.02, taper=(0.7, 0.8))
    with near(m):
        m.lathe([0, 0.20, -0.10], [(0.05, 0), (0.05, 0.05), (0.001, 0.07)], "gun", 8)
    # The eye under the nose, and the gun.
    lathe(m, [0, -0.17, 0.36], [(0.001, -0.10), (0.08, -0.07), (0.115, 0.0), (0.10, 0.08)], "gun", 10, (0, 2, 3), count=5)
    drum(m, 0, -0.16, [(0.42, 0.075), (0.485, 0.065), (0.51, 0.001)], "glowteam", 10)
    along(m, 0, -0.27, [(-0.10, 0.055), (0.20, 0.055), (0.22, 0.032), (0.74, 0.030), (0.75, 0.045), (0.82, 0.045)], "gun", 8, (0, 5), 4, front="black")
    m.box([0, -0.21, 0.02], [0.12, 0.12, 0.26], "slate", bottom=True, bevel=0.015)
    for x in (-1, 1):
        for z in (-1, 1):
            with m.same("duct" if x * z > 0 else "duct other"):
                m.place(m.home[0] + x * 0.78, m.home[1] + 0.12, m.home[2] + z * 0.62)
                with near(m):
                    m.lathe([0, 0, 0], [(0.41, 0.07), (0.39, -0.06), (0.43, -0.085), (0.475, -0.03), (0.475, 0.05), (0.44, 0.085), (0.41, 0.07)], ["slate", "teal", "teal", "skinwhite", "teal", "teal"], 16)
                with m.only(2, 3):
                    m.lathe([0, 0, 0], [(0.40, 0.05), (0.40, -0.06), (0.475, -0.03), (0.475, 0.05), (0.40, 0.07)], "teal", 16)
                with near(m):
                    m.tube([0, -0.05, 0], [0, 0.03, 0], 0.06, "gun", 8)
                    m.box([0, -0.055, 0], [0.80, 0.025, 0.05], "gun", bottom=True)
                    m.way, old = np.array([[0.5, 0, 0.866], [0, 1, 0], [-0.866, 0, 0.5]]), m.way
                    m.box([0, -0.055, 0], [0.80, 0.025, 0.05], "gun", bottom=True)
                    m.way = old
            m.place(*m.home)
            m.solid(_bar((x * 0.16, 0.06, z * 0.16), (x * 0.52, 0.09, z * 0.42), 0.12, 0.07), "slate", 0.012)
        with near(m):
            m.hose([[x * 0.16, -0.10, 0.20], [x * 0.24, -0.36, 0.26], [x * 0.24, -0.38, 0.40]], 0.018, "gun", 4)
            m.hose([[x * 0.16, -0.10, -0.22], [x * 0.24, -0.36, -0.28], [x * 0.24, -0.38, -0.42]], 0.018, "gun", 4)
            m.tube([x * 0.24, -0.38, -0.46], [x * 0.24, -0.38, 0.46], 0.022, "gun", 5)
        fin = [[x * 0.05, 0.08, -0.36], [x * 0.05, 0.08, -0.58], [x * 0.20, 0.34, -0.66], [x * 0.18, 0.34, -0.52]]
        m.solid([[[a + 0.012, b, c] for a, b, c in fin], [[a - 0.012, b, c] for a, b, c in fin[::-1]]], "teal")


def rotor(m):
    """Three blades that turn around y."""
    m.tube([0, 0.0, 0], [0, 0.07, 0], 0.055, "teal", 8)
    def blade(n):
        with m.same("blade"):
            top = [[-0.045, 0.055, 0.04], [0.045, 0.03, 0.04], [0.035, 0.035, 0.38], [-0.035, 0.055, 0.38]]
            m.solid([top[::-1], [[x, y - 0.012, z] for x, y, z in top]] if np.cross(np.subtract(top[1], top[0]), np.subtract(top[3], top[0]))[1] > 0 else [top, [[x, y - 0.012, z] for x, y, z in top[::-1]]], "blade")
    around(m, 3, blade)


def vest(m):
    """Swim Vests: thick cloth in four rolls around the chest, belts with buckles, a collar. From the feet, twice as large."""
    b = BIG
    def oval(y, w, front, back):
        out = []
        for t in np.linspace(0, TURN, 14, endpoint=False):
            c, s = np.cos(t), np.sin(t)
            # Rounder than an ellipse, with a groove between the two halves in front.
            x = np.sign(c) * abs(c) ** 0.75 * w
            z = np.sign(s) * abs(s) ** 0.80 * (front if s > 0 else back)
            out.append([x * b, y * b, z * b])
        return out[::-1]
    rows = []
    for n in range(4):
        y = 0.985 + n * 0.115
        w, f, k = 0.215 + 0.012 * (n == 1) + 0.012 * (n == 2), 0.195 + 0.022 * (n in (1, 2)), 0.195 + 0.012 * (n in (1, 2))
        rows += [oval(y + 0.012, w * 0.92, f * 0.90, k * 0.90), oval(y + 0.0575, w * 1.06, f * 1.06, k * 1.06)]
    rows.append(oval(1.445, 0.185, 0.165, 0.17))
    rows.append(oval(1.462, 0.12, 0.10, 0.11))
    m.sheet(rows, "vest", True, 75, coarse=([0, 3, 5, 8, 9], range(0, 14, 2)))
    m.sheet([oval(0.985, 0.13, 0.11, 0.11), oval(0.997, 0.198, 0.176, 0.176)], "vestlow", True, 60, coarse=(range(2), range(0, 14, 2)))
    # The collar, higher behind the head.
    neck = lambda r, y, up: [[np.cos(t) * r * b, (y + up * max(0, -np.sin(t))) * b, (np.sin(t) * r * 0.95 - 0.005) * b] for t in np.linspace(TURN, 0, 12, endpoint=False)]
    m.sheet([neck(0.125, 1.43, 0), neck(0.175, 1.455, 0.02), neck(0.185, 1.49, 0.045), neck(0.155, 1.525, 0.05), neck(0.115, 1.505, 0.04)], "vest", True, 75, coarse=([0, 2, 4], range(0, 12, 2)))
    # A white band that is seen in the water, and two belts.
    band = lambda y, h, out, paint: m.sheet([oval(y - h, 0.232 * out, 0.224 * out, 0.216 * out), oval(y + h, 0.232 * out, 0.224 * out, 0.216 * out)], paint, True, 60, coarse=(range(2), range(0, 14, 2)))
    band(1.215, 0.020, 1.07, "stripe")
    with m.only(0, 1):
        band(1.10, 0.012, 1.07, "webbing")
        band(1.33, 0.012, 1.07, "webbing")
        for y in (1.10, 1.33):
            m.box([0, y * b, 0.240 * b], [0.055 * b, 0.036 * b, 0.018 * b], "gun", bottom=True, bevel=0.01)
        m.box([0.12 * b, 1.40 * b, 0.180 * b], [0.036 * b, 0.05 * b, 0.03 * b], "signal", bottom=True, bevel=0.02)
    with m.baked():
        m.tube([0, 1.0 * b, 0.222 * b], [0, 1.43 * b, 0.205 * b], 0.010 * b, "webbing", 8)


def pack(m):
    """Shield Packs: a frame on the back with two tubes of light and a small mast. From the feet, twice as large."""
    b = BIG
    p = lambda x, y, z: [x * b, y * b, z * b]
    m.box(p(0, 1.22, -0.205), p(0.34, 0.50, 0.10), "skinwhite", bottom=True, bevel=0.05)
    m.box(p(0, 1.22, -0.265), p(0.09, 0.46, 0.07), "slate", bottom=True, bevel=0.03)
    for y in (0.975, 1.465):
        m.box(p(0, y, -0.275), p(0.37, 0.065, 0.17), "gun", bottom=True, bevel=0.03)
    for x in (-0.105, 0.105):
        with m.same("tube"):
            m.place(m.home[0] + x * b, m.home[1], m.home[2])
            lathe(m, p(0, 1.0, -0.325), [(0.062 * b, 0), (0.066 * b, 0.05 * b), (0.066 * b, 0.39 * b), (0.062 * b, 0.44 * b)], "tubelampteam", 12, (1, 2), count=5)
            for y in (1.08, 1.36):
                with near(m):
                    m.lathe(p(0, y, -0.325), [(0.066 * b, -0.016 * b), (0.075 * b, -0.012 * b), (0.075 * b, 0.012 * b), (0.066 * b, 0.016 * b)], "gun", 12)
    m.place(*m.home)
    with near(m):
        m.lathe(p(0, 1.495, -0.265), [(0.040 * b, 0), (0.030 * b, 0.03 * b), (0.022 * b, 0.05 * b)], "copper", 8)
    lathe(m, p(0, 1.545, -0.265), [(0.030 * b, 0), (0.058 * b, 0.022 * b), (0.058 * b, 0.050 * b), (0.030 * b, 0.075 * b), (0.001, 0.080 * b)], "glowteam", 10, (0, 2, 4), count=5)
    for x in (-1, 1):
        m.outline([p(x * 0.171, 1.05, -0.17), p(x * 0.171, 1.05, -0.24), p(x * 0.171, 1.39, -0.24), p(x * 0.171, 1.39, -0.17)][::x], 0.02, 0, 0.02)
        with near(m):
            m.hose([p(x * 0.15, 1.47, -0.22), p(x * 0.17, 1.50, -0.10), p(x * 0.16, 1.44, 0.10)], 0.016 * b, "webbing", 5)


PARTS = [tower, mast, dish, jet, firedrum, plate_front, plate_side, flares, rack, arm_foot, arm_upper, arm_lower, dustwheel, dustfork, shockdrum, crate_shut, crate_open, tuft, drone, rotor, vest, pack]    # as in UpgradeModels.Part


def upgrade_parts():
    m = Forge(1536, 77)
    m.kept = (0, 2)    # one shape from near and one from far
    m.dusty = False
    for n, make in enumerate(PARTS):
        m.home = np.array([(n % 6 - 2.5) * APART, 0, (n // 6) * APART])
        m.part = n
        m.place(*m.home)
        make(m)
        m.way = np.eye(3)
    return m


upgrade_parts.ground = False
MODELS = {"upgrade-parts": (upgrade_parts, "units")}
