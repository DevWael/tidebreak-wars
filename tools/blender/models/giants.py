"""The two giants, piece by piece, and the docks in which they are built. Measures and joints: docs/giants.md.

Every piece has its origin at the joint by which it hangs. A leg or an arm lies along +z, with +y on the outside of its bend: the knee points to +y.

Longlight, a walking lighthouse: white cast walls, buttresses, brass lines, sea-blue glass. Domna, a walking blast furnace: riveted plates, brick, soot, fire.
A giant is painted as if it were half as large (SCALE), so that edges, wear and shade fit its size; the paints below count in real metres again."""
from contextlib import contextmanager

import numpy as np

import paints
from kit import Forge
from make_models import UP, lattice, lines, noise, smooth, unit
from nato import buttress

TURN, SCALE = 2 * np.pi, 0.5
X, Y, Z = np.eye(3)


# ---- Paint ----

class Real:
    """What a paint knows of a point, in real metres."""

    def __init__(self, s):
        self.P, self.a, self.b, self.wide, self.high, self.edge = s.P / SCALE, s.a / SCALE, s.b / SCALE, s.wide / SCALE, s.high / SCALE, s.edge / SCALE
        self.wall = 1 - np.abs(s.N[1])
        self.up = np.clip(s.N[1], 0, 1)


def over(colour, other, share):
    return colour * (1 - share[..., None]) + np.asarray(other) * share[..., None]


def flat(s, colour):
    return np.broadcast_to(np.array(colour, float), s.P.shape).copy()


def cast_of(s, base, step=(2.7, 3.3), streaks=0.11):
    """Smooth walls cast in large pieces, with thin joints, and streaks where the rain runs down."""
    r = Real(s)
    big = min(r.wide, r.high) > 1.6
    joint = np.maximum(lines(r.a, step[0], 0.07), lines(r.b, step[1], 0.07)) * big
    piece = lattice(np.stack([np.floor(r.a / step[0] + 0.5), s.b * 0 + round(r.wide * 7), np.floor(r.b / step[1] + 0.5)], -1), 301) if big else 0.5
    run = smooth(0.50, 0.80, noise(r.P * [1, 0.07, 1], 0.7, 302)) * r.wall * streaks
    colour = flat(s, base) * (0.97 + 0.07 * (np.asarray(piece) - 0.5) + 0.08 * (noise(r.P, 3.5, 303) - 0.5) - 0.24 * joint - run)[..., None]
    return colour, 0.55 + 0.2 * noise(r.P, 1.0, 304), 0.03, 0, -0.02 * joint


def cast(s):
    return cast_of(s, (1.10, 1.10, 1.08))


def castteam(s):
    return cast_of(s, (0.94, 0.94, 0.94), streaks=0.06)


def slate(s):
    """The underside of the hull, a darker grey."""
    return cast_of(s, (0.76, 0.785, 0.81))


def deckgrey(s):
    r = Real(s)
    joint = np.maximum(lines(r.P[..., 0], 1.8, 0.07), lines(r.P[..., 2], 1.8, 0.07))
    return flat(s, (0.56, 0.58, 0.60)) * (1 - 0.25 * joint + 0.2 * (noise(r.P, 1.4, 305) - 0.5))[..., None], 0.9, 0.0, 0, 0


def tidal(s):
    """The lower legs, z from the knee down: white above, then salt, the line of the tide, and weed near the foot."""
    r = Real(s)
    colour, rough, metal, glow, lift = cast_of(s, (1.10, 1.10, 1.08), (1e6, 3.1))
    down = r.P[..., 2] if s.P[..., 2].max() > 1 or s.P[..., 2].min() > -0.2 else 19
    return tide_over(colour, r, down + 1.5 * (noise(r.P * [1, 1, 0.12], 0.9, 306) - 0.5) + 1.2 * (noise(r.P, 2.2, 307) - 0.5)), rough, metal, glow, lift


def tide_over(colour, r, down):
    salt = smooth(8.0, 10.5, down) * smooth(0.42, 0.62, noise(r.P * [1, 1, 0.10], 0.45, 308))
    colour = over(colour, (0.70, 0.71, 0.68), 0.55 * salt)
    colour = over(colour, (0.50, 0.49, 0.38), 0.80 * smooth(11.6, 13.6, down))
    colour = over(colour, (0.36, 0.40, 0.24), 0.85 * smooth(14.4, 16.6, down))
    shells = smooth(0.70, 0.76, noise(r.P, 0.35, 309, 1)) * smooth(13.0, 15.0, down)
    return over(colour, (0.72, 0.70, 0.62), 0.8 * shells)


def weedy(s):
    """The feet: always wet, with weed in the corners and scoured edges."""
    r = Real(s)
    colour = flat(s, (0.92, 0.92, 0.87))
    colour = over(colour, (0.42, 0.45, 0.28), 0.70 * smooth(0.38, 0.62, noise(r.P, 1.3, 310)))
    colour = over(colour, (0.42, 0.36, 0.25), smooth(-1.2, -1.9, r.P[..., 1]) * 0.8)
    return colour, 0.55, 0.0, 0, 0


def brassy(s):
    r = Real(s)
    return flat(s, (0.80, 0.60, 0.24)) * (0.80 + 0.32 * noise(r.P, 0.7, 311))[..., None], 0.30, 0.65, 0, 0


def chrome(s):
    """The polished rod of a piston, with a film of oil."""
    r = Real(s)
    return flat(s, (0.66, 0.68, 0.69)) * (0.72 + 0.45 * np.abs(((r.a / max(r.wide, 0.1)) * 3) % 1 - 0.5))[..., None], 0.22, 0.75, 0, 0


def darkline(s):
    return flat(s, (0.17, 0.175, 0.185)), 0.6, 0.2, 0, 0


def seaglass(s):
    """Tall panes of sea-blue glass between white bars, with light behind them."""
    r = Real(s)
    bar = np.maximum(np.maximum(lines(r.a, 0.75, 0.10), lines(r.b, 1.25, 0.11)), 1 - smooth(0.05, 0.12, r.edge))
    tone = lattice(np.stack([np.floor(r.a / 0.75 + 0.5), s.b * 0, np.floor(r.b / 1.25 + 0.5)], -1), 312)
    rise = r.b / max(r.high, 0.01)
    glass = np.array([0.22, 0.60, 0.70]) * (0.55 + 0.35 * tone + 0.35 * (1 - rise))[..., None]
    return over(glass, (0.80, 0.81, 0.80), bar), 0.2 + 0.4 * bar, 0.1, (0.30 + 0.28 * (1 - rise)) * (1 - bar), 0.02 * bar


def cabins(s):
    """Rows of small windows. Somebody is behind most of them."""
    r = Real(s)
    cell = np.floor(r.a / 0.85 + 0.5)
    luck = lattice(np.stack([cell, np.floor(r.P[..., 1] / 1.5), np.floor((r.P[..., 0] * 1.7 + r.P[..., 2]) / 3)], -1), 313)
    bar = np.maximum(lines(r.a + 0.425, 0.85, 0.16), 1 - smooth(0.05, 0.10, r.edge))
    warm, cool, off = np.array([1.0, 0.80, 0.46]), np.array([0.80, 0.93, 0.97]), np.array([0.13, 0.27, 0.32])
    colour = np.where((luck > 0.62)[..., None], warm, np.where((luck > 0.30)[..., None], cool, off))
    return over(colour, (0.74, 0.75, 0.76), bar), 0.25, 0.1, np.where(luck > 0.30, 0.42, 0.0) * (1 - bar), 0


def lensglass(s):
    """The great lens: rings of prisms around a bright heart. It looks to +z, its middle lies at height 3.7."""
    r = Real(s)
    x, y = r.P[..., 0], r.P[..., 1] - 3.7
    far = np.hypot(x, y)
    ring = np.abs((far / 0.27) % 1 - 0.5) * 2
    heart = smooth(1.5, 0.2, far)
    rays = 0.5 + 0.5 * np.cos(16 * np.arctan2(y, x))
    colour = (np.array([0.46, 0.80, 0.95]) - smooth(1.6, 3.4, far)[..., None] * np.array([0.22, 0.16, 0.06])) * (0.55 + 0.45 * ring + 0.10 * rays)[..., None]
    return np.minimum(over(colour, (0.95, 1.0, 1.0), heart * 0.9), 1), 0.12, 0.0, 0.42 + 0.20 * ring + 0.38 * heart, 0.03 * ring


def prism_(s):
    r = Real(s)
    return np.array([0.52, 0.82, 0.94]) * (0.70 + 0.30 * r.b / max(r.high, 0.01))[..., None], 0.12, 0.0, 0.40, 0


def crystal(s):
    """The glass of the lantern room, in slanting brass bars, with the lamp behind it."""
    r = Real(s)
    across = np.maximum(lines(r.a + r.b * 0.62, 1.16, 0.09), lines(r.a - r.b * 0.62, 1.16, 0.09))
    colour = np.array([0.62, 0.88, 0.97]) * (0.72 + 0.35 * smooth(3.0, 0.4, np.abs(r.P[..., 1] - 3.6)))[..., None]
    return over(np.minimum(colour, 1), (0.62, 0.45, 0.17), across), 0.2, 0.1, 0.50 * (1 - across), 0.02 * across


def beamline(s):
    """A thin line of white-blue light."""
    return flat(s, (0.62, 0.90, 1.0)), 0.3, 0.0, 0.75, 0


def cell(s):
    """The inside of a cell for drones: light that grows towards its floor."""
    r = Real(s)
    line = lines(r.b, 0.8, 0.12)
    return np.array([0.30, 0.62, 0.74]) * (0.35 + 0.5 * line)[..., None], 0.5, 0.0, 0.14 + 0.45 * line, 0


def cellfloor(s):
    r = Real(s)
    far = np.hypot(r.a, r.b - r.high / 2)
    ring = np.maximum(smooth(0.14, 0.08, np.abs(far - 0.85)), smooth(0.30, 0.20, far))
    return over(flat(s, (0.18, 0.36, 0.42)), (0.80, 0.97, 1.0), ring), 0.5, 0.0, 0.10 + 0.32 * ring, 0


def boat(s):
    return flat(s, (0.90, 0.46, 0.10)), 0.5, 0.0, 0, 0


# ---- Paint of Domna. Bare steel stays warm and holds little blue, or the shader takes it for paint of the country; its rust holds enough green, or it takes the colour of the side ----

def plate_of(s, base, rust=0.6, rivets=True, step=(2.5, 1.9)):
    """Plates riveted over each other. Rust runs down from their seams."""
    r = Real(s)
    big = min(r.wide, r.high) > 1.0
    a, b = r.a + (np.floor(r.b / step[1]) % 2) * step[0] / 2, r.b
    seam = np.maximum(lines(a, step[0], 0.09), lines(b, step[1], 0.09)) * big
    near_a, near_b = np.abs((a / step[0] + 0.5) % 1 - 0.5) * step[0], np.abs((b / step[1] + 0.5) % 1 - 0.5) * step[1]
    dot = lambda along, away: np.hypot((along + 0.21) % 0.42 - 0.21, away - 0.20) < 0.085
    rivet = (dot(b, near_a) | dot(a, near_b)) * big * rivets
    piece = lattice(np.stack([np.floor(a / step[0] + 0.5), s.b * 0 + round(r.wide * 7), np.floor(b / step[1] + 0.5)], -1), 321) if big else 0.5
    colour = np.array(base) * (0.80 + 0.30 * np.asarray(piece) + 0.22 * (noise(r.P, 2.6, 322) - 0.5))[..., None]
    old = smooth(0.50, 0.74, noise(r.P * [1, 0.30, 1], 1.5, 323)) * rust
    colour = over(colour, (0.70, 0.555, 0.285), old)
    colour = over(colour, (0.13, 0.112, 0.09), smooth(0.52, 0.80, noise(r.P * [1, 0.16, 1], 2.2, 324)) * 0.55)
    return colour * (1 + 0.35 * rivet - 0.40 * seam)[..., None], 0.62, 0.3, 0, 0.035 * rivet - 0.02 * seam


def plated(s):
    return plate_of(s, (0.640, 0.518, 0.380))


def darkplate(s):
    return plate_of(s, (0.385, 0.312, 0.232), 0.45)


def castiron(s):
    r = Real(s)
    return flat(s, (0.255, 0.238, 0.200)) * (0.75 + 0.5 * noise(r.P, 1.1, 325))[..., None], 0.6, 0.45, 0, 0


def rivetteam(s):
    """The colour of the side on plates that have seen a lot of soot."""
    colour, rough, _, _, lift = plate_of(s, (0.86, 0.86, 0.86), 0.0)
    r = Real(s)
    soot = smooth(0.55, 0.80, noise(r.P * [1, 0.5, 1], 1.8, 326)) * 0.35
    return np.maximum(colour * (1.06 - soot)[..., None], 0.34), 0.7, 0.05, 0, lift


def bonework(s):
    """The few plates that wear the coat of the country."""
    colour, rough, _, _, lift = plate_of(s, (0.62, 0.59, 0.52), 0.25)
    return colour, 0.7, 0.05, 0, lift


def brickwork(s):
    """Courses of fire brick, some burnt black."""
    r = Real(s)
    high, long = 0.42, 1.0
    row = np.floor(r.b / high)
    a = r.a + (row % 2) * long / 2
    joint = np.maximum(np.abs(a / long % 1 - 0.5) > 0.455, np.abs(r.b / high % 1 - 0.5) > 0.40)
    tone = lattice(np.stack([np.floor(a / long), row, row * 0 + round(r.wide * 7)], -1), 327)
    colour = np.array([0.800, 0.640, 0.445]) * (0.66 + 0.50 * tone)[..., None] * (0.82 + 0.36 * noise(r.P, 2.6, 328))[..., None]
    colour = over(colour, (0.38, 0.325, 0.235), joint * 0.7)
    return over(colour, (0.12, 0.11, 0.095), smooth(0.52, 0.78, noise(r.P * [1, 0.25, 1], 1.7, 329)) * 0.45), 0.93, 0.0, 0, -0.03 * joint


def sooty(s):
    r = Real(s)
    return flat(s, (0.085, 0.080, 0.072)) * (0.6 + 0.8 * noise(r.P, 0.9, 330))[..., None], 0.96, 0.05, 0, 0


FIRE = np.array([[0.22, 0.060, 0.022], [0.85, 0.20, 0.03], [1.0, 0.41, 0.05], [1.0, 0.66, 0.17]])


def fire_of(heat):
    """A colour and a glow for a heat of 0 to 1."""
    heat = np.clip(heat, 0, 1)
    at = heat * 3
    k = np.minimum(np.floor(at).astype(int), 2)
    f = (at - k)[..., None]
    return FIRE[k] * (1 - f) + FIRE[k + 1] * f, 0.9, 0.0, 0.12 + 0.78 * heat ** 1.2, 0


def slag(s):
    """Molten slag: a skin of dark floes, and cracks between them that shine."""
    r = Real(s)
    crack = np.abs(noise(r.P, 2.0, 331) - 0.5) * 2
    fine_ = np.abs(noise(r.P, 0.8, 332) - 0.5) * 2
    colour, rough, metal, glow, lift = fire_of(0.95 * smooth(0.34, 0.04, crack) + 0.35 * smooth(0.25, 0.0, fine_) + 0.20)
    return colour, rough, metal, glow * 0.62, lift


def blaze(s):
    """The fire behind the bars: white-hot below, red smoke above."""
    r = Real(s)
    rise = r.b / max(r.high, 0.01)
    tongue = noise(r.P * [1, 0.35, 1], 1.3, 333)
    return fire_of(1.12 - 0.85 * rise + 0.75 * (tongue - 0.5))


def eyefire(s):
    """Fire seen through a slit."""
    r = Real(s)
    return fire_of(0.75 + 0.30 * noise(r.P, 0.6, 345))


def embers(s):
    r = Real(s)
    return fire_of(smooth(0.30, 0.78, noise(r.P, 1.1, 334)) * 0.95)


def hotseam(s):
    """A gap through which the fire shows."""
    r = Real(s)
    return fire_of(0.10 + 1.15 * smooth(0.30, 0.72, noise(r.P, 1.7, 335)))


def scale(s):
    """Iron that is red-hot at times: blue and brown scale."""
    r = Real(s)
    return over(flat(s, (0.30, 0.235, 0.155)), (0.13, 0.12, 0.11), smooth(0.35, 0.65, noise(r.P, 0.8, 336))), 0.7, 0.4, 0, 0


def wornsteel(s):
    """The face of the hammer: bright, dented, scratched."""
    r = Real(s)
    dent = smooth(0.62, 0.78, noise(r.P, 0.9, 337))
    scratch = smooth(0.70, 0.80, noise(r.P * [1, 0.12, 1], 0.25, 338)) + smooth(0.70, 0.80, noise(r.P * [0.12, 1, 1], 0.25, 339))
    colour = flat(s, (0.80, 0.70, 0.51)) * (0.80 + 0.25 * noise(r.P, 1.6, 340) - 0.30 * dent + 0.18 * scratch)[..., None]
    return colour, 0.32 + 0.2 * dent, 0.55, 0, -0.04 * dent


def oiled(s):
    """The bright rod of a heavy piston."""
    r = Real(s)
    band = np.abs(((r.a / max(r.wide, 0.1)) * 3) % 1 - 0.5)
    return flat(s, (0.66, 0.60, 0.42)) * (0.62 + 0.60 * band - 0.2 * noise(r.P, 0.8, 341))[..., None], 0.28, 0.6, 0, 0


def gildwork(s):
    r = Real(s)
    return flat(s, (0.60, 0.485, 0.19)) * (0.72 + 0.4 * noise(r.P, 0.8, 342))[..., None], 0.4, 0.45, 0, 0


def portholes(s):
    """Small windows with bars, warm light behind most of them."""
    r = Real(s)
    step = 0.95
    luck = lattice(np.stack([np.floor(r.a / step + 0.5), np.floor(r.P[..., 1] / 1.5), np.floor((r.P[..., 0] * 1.7 + r.P[..., 2]) / 3)], -1), 343)
    bar = np.maximum(np.maximum(lines(r.a + step / 2, step, 0.26), 1 - smooth(0.06, 0.12, r.edge)), lines(r.a, step, 0.07))
    lit = luck > 0.25
    colour = np.where(lit[..., None], np.array([1.0, 0.74, 0.30]), np.array([0.11, 0.12, 0.10]))
    return over(colour, (0.10, 0.092, 0.08), bar), 0.4, 0.1, np.where(lit, 0.45, 0.0) * (1 - bar), 0


def furnaceglass(s):
    """Tall windows of the boiler house: iron bars, and fire behind them."""
    r = Real(s)
    bar = np.maximum(np.maximum(lines(r.a, 0.62, 0.13), lines(r.b, 1.0, 0.13)), 1 - smooth(0.05, 0.12, r.edge))
    heat, *_ = fire_of(0.95 - 0.35 * r.b / max(r.high, 0.01) + 0.35 * (noise(r.P, 1.4, 344) - 0.5))
    return over(heat, (0.075, 0.07, 0.06), bar), 0.4, 0.1, 0.50 * (1 - bar), 0.02 * bar


def walkway(s):
    """Gratings to walk on."""
    r = Real(s)
    net = np.maximum(lines(r.P[..., 0], 0.5, 0.12), lines(r.P[..., 2], 0.5, 0.12))
    return np.array([0.40, 0.345, 0.225]) * (0.45 + 0.6 * net)[..., None], 0.7, 0.3, 0, 0.02 * net


def warning(s):
    """Yellow and black."""
    r = Real(s)
    bar = smooth(0.46, 0.54, np.abs(((r.P[..., 0] + r.P[..., 1] + r.P[..., 2]) / 1.5) % 1 - 0.5) * 2)
    return over(flat(s, (0.075, 0.07, 0.06)), (0.76, 0.64, 0.14), bar), 0.7, 0.0, 0, 0


# ---- Paint of the docks ----

def basin(s):
    """Clear water over the lights on the floor of the basin."""
    r = Real(s)
    far = np.hypot(r.P[..., 0], r.P[..., 2])
    net = np.abs(noise(r.P, 2.1, 351) - 0.5) * 2
    shine = smooth(0.16, 0.0, net) * 0.5
    ring = np.maximum(smooth(0.35, 0.12, np.abs(far - 4.2)), smooth(0.35, 0.12, np.abs(far - 7.6)))
    colour = flat(s, (0.07, 0.31, 0.36)) * (0.8 + 0.4 * noise(r.P, 3.0, 352))[..., None]
    colour = over(colour, (0.42, 0.80, 0.88), shine)
    return over(colour, (0.70, 0.95, 1.0), ring), 0.12, 0.0, 0.10 + 0.25 * shine + 0.55 * ring, 0


def pavement(s):
    """Light concrete in large slabs."""
    r = Real(s)
    step = 2.5
    joint = np.maximum(lines(r.P[..., 0] + 1.25, step, 0.08), lines(r.P[..., 2] + 1.25, step, 0.08))
    slab = lattice(np.stack([np.floor(r.P[..., 0] / step), s.b * 0, np.floor(r.P[..., 2] / step)], -1), 353)
    stain = smooth(0.54, 0.74, noise(r.P, 2.7, 354)) * 0.20
    return flat(s, (0.69, 0.685, 0.665)) * (0.94 + 0.12 * slab - 0.35 * joint - stain)[..., None], 0.92, 0.0, 0, -0.02 * joint


def ashfloor(s):
    """Slabs of dark stone, trodden and burnt."""
    r = Real(s)
    step = 2.5
    joint = np.maximum(lines(r.P[..., 0] + 1.25, step, 0.10), lines(r.P[..., 2] + 1.25, step, 0.10))
    slab = lattice(np.stack([np.floor(r.P[..., 0] / step), s.b * 0, np.floor(r.P[..., 2] / step)], -1), 355)
    far = np.hypot(r.P[..., 0], r.P[..., 2])
    burnt = np.clip(smooth(13.0, 9.5, far) * 0.45 + smooth(0.50, 0.72, noise(r.P, 2.5, 356)) * 0.35, 0, 0.8)
    colour = flat(s, (0.62, 0.585, 0.52)) * (0.85 + 0.25 * slab - 0.45 * joint)[..., None]
    return over(colour, (0.12, 0.11, 0.095), burnt), 0.95, 0.0, 0, -0.02 * joint


def coals(s):
    """The floor of the pit: glowing coals under a dark crust, hotter towards the middle."""
    r = Real(s)
    far = np.hypot(r.P[..., 0], r.P[..., 2])
    crack = np.abs(noise(r.P, 1.7, 357) - 0.5) * 2
    return fire_of(0.85 * smooth(0.24, 0.02, crack) + 0.55 * smooth(0.45, 0.75, noise(r.P, 2.6, 358)) + 0.10 - 0.020 * far)


NATO = (cast, castteam, slate, deckgrey, tidal, weedy, brassy, chrome, darkline, seaglass, cabins, lensglass, prism_, crystal, beamline, cell, cellfloor, boat, basin, pavement)
SOVIET = (plated, darkplate, castiron, rivetteam, bonework, brickwork, sooty, slag, blaze, eyefire, embers, hotseam, scale, wornsteel, oiled, gildwork, portholes, furnaceglass, walkway, warning, ashfloor, coals)
for _paint in NATO + SOVIET:
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"cast", "castteam", "slate", "rivetteam", "bonework", "pavement"}
paints.SOFT |= {"seaglass", "cabins", "lensglass", "prism_", "crystal", "beamline", "cell", "cellfloor", "slag", "blaze", "eyefire", "embers", "hotseam", "portholes", "furnaceglass", "basin", "coals", "darkline", "sooty"}
paints.BARE |= dict(plated=0.5, darkplate=0.7, castiron=0.9, brassy=0.3, scale=0.6, wornsteel=0.25, gildwork=0.3)


# ---- Shapes ----

def frugal(m):
    """Level 2 is the same as level 3. For what a giant has many times, such as legs."""
    for shape in m.shapes:
        first, last = shape.levels
        shape.levels = (2 if first == 3 else first, 3) if last == 3 else (first, 1) if first < 2 else (3, 2)    # (3, 2): on no level
    return m


@contextmanager
def frame(m, at=(0, 0, 0), x=X, y=Y, z=Z):
    """What is made inside stands at this place, with these directions. Frames can stand in frames."""
    way, old = m.way.copy(), m.at.copy()
    m.at = way @ np.asarray(at, float) + old
    m.way = way @ np.stack([unit(x), unit(y), unit(z)], 1)
    yield m
    m.way, m.at = way, old


@contextmanager
def leaning(m, by, y):
    """What is made inside leans back by so many m for each m above the height y."""
    way, old = m.way.copy(), m.at.copy()
    m.way = way @ np.array([[1, 0, 0], [0, 1, 0], [0, -by, 1.0]])
    m.at = old + way @ np.array([0, 0, by * y])
    yield m
    m.way, m.at = way, old


def turned(m, angle, at=(0, 0, 0)):
    """Turned around a mast: 0 looks to +z, a quarter turn to +x."""
    c, s = np.cos(angle), np.sin(angle)
    return frame(m, at, (c, 0, -s), Y, (s, 0, c))


def along(m, at, axis):
    """For round shapes: what is up inside goes along x or z."""
    return frame(m, at, X, Z, -Y) if axis == "z" else frame(m, at, Z, X, Y)


def bar(m, a, b, first, last, material, top=None, up=Y, bevel=0.0, ends=True, bottom=None):
    """A beam from a to b. first and last: how wide and how high it is there."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = unit(b - a)
    side = unit(np.cross(up, way))
    high = np.cross(way, side)
    ring = lambda p, w, h: [p - side * w / 2 - high * h / 2, p + side * w / 2 - high * h / 2, p + side * w / 2 + high * h / 2, p - side * w / 2 + high * h / 2]
    p, q = ring(a, *first), ring(b, *last)
    faces = [[p[k], q[k], q[(k + 1) % 4], p[(k + 1) % 4]][::-1] for k in range(4)]
    m.solid(faces + ([p[::-1], q] if ends else []), [bottom or material, material, top or material, material] + ([material] * 2 if ends else []), bevel)


def hull(m, faces, material, bevel=0.0):
    """A closed shape out of flat faces. The order of their corners does not matter: every face looks away from the middle."""
    faces = [np.asarray(f, float) for f in faces]
    middle = np.concatenate(faces).mean(0)
    way = lambda f: sum(np.cross(f[k] - f[0], f[k + 1] - f[0]) for k in range(1, len(f) - 1))
    m.solid([f if way(f) @ (f.mean(0) - middle) > 0 else f[::-1] for f in faces], material, bevel)


def round_(m, base, profile, material, sides, cap=None, keep=None, last=None, smooth_=True, half=1.0):
    """A round thing. keep: which rows of its outline the far levels have, last: the coarsest one."""
    each = material if isinstance(material, (list, tuple)) else [material] * (len(profile) - 1)
    keep = range(len(profile)) if keep is None else [k % len(profile) for k in keep]
    last = keep if last is None else [k % len(profile) for k in last]
    with m.only(0, 1):
        m.lathe(base, profile, list(each), sides, cap, smooth_, half)
    for level, rows, share in ((2, list(keep), 0.95), (3, list(last), 0.70)):
        if len(rows) > 1:
            with m.only(level), m.whole():
                m.lathe(base, [profile[k] for k in rows], [each[min(k, len(each)) - 1] for k in rows[1:]], max(6, int(sides * share)), cap, smooth_, half)


def railing(m, points, high=1.25, step=2.2, material="castiron", closed=False, wires=2, thick=0.075):
    """A railing. Thicker than a real one, or nobody would see it."""
    points = [np.asarray(p, float) for p in points]
    pairs = list(zip(points[:-1], points[1:])) + ([(points[-1], points[0])] if closed else [])
    with m.only(0, 1), m.thin():
        for a, b in pairs:
            for k in range(wires):
                h = np.array([0, high * (1 - 0.48 * k), 0])
                m.tube(a + h, b + h, thick * (1 if k == 0 else 0.7), material, 3, ends=False)
        done = set()
        for a, b in pairs:
            count = max(1, int(round(np.linalg.norm(b - a) / step)))
            for t in range(count + 1):
                p = a + (b - a) * t / count
                key = tuple(np.round(p, 2))
                if key not in done:
                    done.add(key)
                    m.tube(p, p + [0, high, 0], thick, material, 3, ends=False)


def circle(r, y, count, start=0.0, end=TURN, at=(0, 0)):
    """Points on a circle, 0 at +z."""
    return [[at[0] + r * np.sin(t), y, at[1] + r * np.cos(t)] for t in np.linspace(start, end, count, endpoint=end - start < TURN - 1e-6)]


def ladder(m, a, b, out, wide=0.7, material="castiron"):
    """A ladder from a up to b. out: away from its wall."""
    a, b, out = np.asarray(a, float), np.asarray(b, float), unit(out)
    side = unit(np.cross(b - a, out)) * wide / 2
    with m.only(0, 1), m.thin():
        for s in (-1, 1):
            m.tube(a + side * s + out * 0.11, b + side * s + out * 0.11, 0.06, material, 3, ends=False)
    with m.baked():
        for t in np.linspace(0, 1, int(np.linalg.norm(b - a) / 0.42)):
            m.tube(a + (b - a) * t - side + out * 0.10, a + (b - a) * t + side + out * 0.10, 0.05, material, 5, ends=False)


def prism(m, outline, z0, z1, material, front=None, bevel=0.0):
    """A plate that stands and looks to +z: its outline in x and y, against the clock."""
    n = len(outline)
    m.solid([[[*outline[k], z0], [*outline[(k + 1) % n], z0], [*outline[(k + 1) % n], z1], [*outline[k], z1]] for k in range(n)] + [[[x, y, z1] for x, y in outline]], [material] * n + [front or material], bevel)


def pointed(x, y, w, h, bend=3):
    """A window with a pointed top."""
    r = w * 0.95
    rise = np.sqrt(r * r - (r - w / 2) ** 2)
    right = [(x + w / 2 - r + r * np.cos(t), y + h - rise + r * np.sin(t)) for t in np.linspace(0, np.arcsin(rise / r), bend + 1)]
    return [(x - w / 2, y), (x + w / 2, y)] + right[:-1] + [(x, y + h)] + [(2 * x - p, q) for p, q in right[:-1]][::-1]


def arched(x, y, w, h, bend=5):
    """A window with a round top."""
    return [(x - w / 2, y), (x + w / 2, y)] + [(x + w / 2 * np.cos(t), y + h - w / 2 + w / 2 * np.sin(t)) for t in np.linspace(0, np.pi, bend + 2)]


def pane(m, outline, glass, frame_="cast", thick=0.22, rim=0.24, out=0.06, last=2):
    """A window in the wall at z = 0 of the frame: its glass, and the frame around it."""
    middle = np.mean(outline, 0)
    with m.only(0, last):
        m.face([[x, y, out] for x, y in outline], glass)
    with m.only(0, 1):
        o = np.asarray(outline, float)
        n = len(o)
        grown = np.array([o[k] + (unit([*(o[k] - o[k - 1])[::-1] * [1, -1], 0])[:2] + unit([*(o[(k + 1) % n] - o[k])[::-1] * [1, -1], 0])[:2]) * rim * 0.62 for k in range(n)])
        at = lambda p, z: [p[0], p[1], z]
        faces = []
        for k in range(n):
            a, b, p, q = o[k], o[(k + 1) % n], grown[k], grown[(k + 1) % n]
            faces += [[at(p, thick), at(q, thick), at(b, thick), at(a, thick)], [at(p, -0.05), at(q, -0.05), at(q, thick), at(p, thick)], [at(b, out - 0.03), at(a, out - 0.03), at(a, thick), at(b, thick)]]
        m.solid(faces, frame_)
    return middle


def small(m, x, y, w, h, glass, frame_="slate", out=0.05):
    """A row of small windows: one flat piece, its frame only as light and shade."""
    with m.only(0, 2):
        m.face([[x - w / 2, y - h / 2, out], [x + w / 2, y - h / 2, out], [x + w / 2, y + h / 2, out], [x - w / 2, y + h / 2, out]], glass)
    with m.baked():
        for s in (-1, 1):
            m.box([x, y + s * (h / 2 + 0.05), 0.05], [w + 0.2, 0.10, 0.16], frame_, bottom=True)


def wall_of(n, k, low, high):
    """One wall of a building with n sides, low and high: its distance from the middle and its height. Gives the place and the directions for frame()."""
    t = k * TURN / n
    out = np.array([np.sin(t), 0, np.cos(t)])
    a, b = out * low[0] + Y * low[1], out * high[0] + Y * high[1]
    up = unit(b - a)
    side = np.array([np.cos(t), 0, -np.sin(t)])
    return a, side, up, np.cross(side, up)


def eight(m, rows, materials, cap=None, bevel=0.0, n=8):
    """A building with n sides. rows: how far its walls are from the middle, and their height."""
    with turned(m, np.pi / n):
        m.lathe([0, 0, 0], [(a / np.cos(np.pi / n), y) for a, y in rows], materials, n, cap=cap, smooth=False, bevel=bevel)


def limb(m, rows, material, crease=32, corners=8, coarse=None, square=1.0):
    """A limb along z. rows: z, half its width, half its height, height of its middle."""
    angles = (np.arange(corners) + 0.5) * TURN / corners
    grow = 1 / np.cos(np.pi / corners)
    sections = [[[w * grow * np.cos(t), y + h * grow * np.sin(t), z] for t in angles] for z, w, h, y in rows]
    m.loft(sections, material, crease=crease, coarse=coarse or (range(len(rows)), range(corners)))


# ---- Longlight ----

def longlight_body():
    """The keep of the lighthouse on its hull: eight walls with buttresses, tall windows, a bridge in front, a terrace, and the slender tower."""
    m = Forge(2048, 401)
    m.lighter = True
    # The hull: a skirt with a line of light, and a keel like that of a ship with the pipes that drink the sea.
    eight(m, [(7.35, -1.0), (7.75, -0.5), (7.75, 0.9), (7.35, 1.3), (6.9, 1.35)], ["cast", "cast", "cast", "deckgrey"], bevel=0.10)
    eight(m, [(2.1, -3.7), (4.2, -2.9), (6.3, -1.75), (7.3, -1.0)], "slate", bevel=0.08)
    m.lathe([0, -3.75, 0], [(0.02, 0), (2.25, 0.0), (2.3, 0.5)], ["darkline", "brassy"], 12)
    with turned(m, np.pi / 8):
        with m.only(0, 2):
            m.lathe([0, -1.32, 0], [(7.15 / np.cos(np.pi / 8), -0.02), (7.36 / np.cos(np.pi / 8), 0.22)], "beamline", 8, smooth=False)
    for k in range(4):
        with turned(m, k * TURN / 4), m.same("intake"):
            round_(m, [0, -4.0, 4.7], [(0.55, 0.02), (1.05, 0.0), (0.95, 0.45), (0.55, 1.0), (0.55, 2.6)], ["darkline", "brassy", "cast", "cast"], 12, None, (1, 2, 4), (1, 4))
            with m.only(0, 1):
                m.lathe([0, -2.35, 4.7], [(0.55, -0.12), (0.72, -0.10), (0.72, 0.10), (0.55, 0.12)], "brassy", 12)
            with m.baked():
                for x in (-0.5, 0, 0.5):
                    m.box([x, -4.02, 4.7], [0.10, 0.10, 1.9], "cast", bottom=True)
    # The shoulders that carry the legs: a dome in the colour of the side over each hip.
    for k in range(4):
        with turned(m, (k + 0.5) * TURN / 4), m.same("shoulder"):
            far = 7 * np.sqrt(2)
            bar(m, [0, 0.25, 5.8], [0, 0.35, far - 0.4], (4.4, 2.5), (3.3, 2.2), "cast", bevel=0.12)
            round_(m, [0, 0, far], [(1.5, 0.95), (2.55, 1.0), (2.85, 1.25), (2.85, 1.95), (2.62, 2.15), (2.35, 2.75), (1.55, 3.45), (0.75, 3.75), (0.02, 3.82)],
                   ["darkline", "cast", "cast", "brassy", "castteam", "castteam", "castteam", "castteam"], 22, None, (1, 3, 5, 6, 7, 8), (1, 3, 6, 7, 8))
            with m.whole():
                m.lathe([0, 3.65, far], [(0.40, 0), (0.40, 0.35), (0.02, 0.60)], ["brassy", "beamline"], 8)
            with m.baked():
                for t in np.arange(12) * TURN / 12:
                    with turned(m, t, (0, 0, far)):
                        m.bolts([[0, 1.6, 2.86]], Z, 0.12, "brassy")
                        m.gap([[0, 2.2, 2.64], [0, 2.78, 2.36], [0, 3.48, 1.56]], [0, 0.6, 0.8], 0.07, "seam")
    # The walls.
    low, high = (6.75, 1.3), (5.35, 11.3)
    eight(m, [low, high], "cast")
    eight(m, [(5.35, 11.1), (6.15, 12.05), (6.55, 12.25), (6.55, 13.95), (6.20, 13.95), (6.20, 13.25)], ["cast", "cast", "cast", "cast", "slate"], bevel=0.08)
    eight(m, [(6.22, 13.27), (3.6, 13.30)], "castteam")
    with m.only(0, 2):
        eight(m, [(5.42, 10.95), (5.62, 11.25)], "beamline")
    for k in range(8):
        # A buttress on each corner, with a lantern on its top.
        t = (k + 0.5) * TURN / 8
        s = 1 / np.cos(np.pi / 8)
        out = np.array([np.sin(t), np.cos(t)])
        buttress(m, out * 5.65 * s, out, 0.85, 1.3, 12.1, 1.95, 0.50, "cast", "buttress", 0.07)
        with turned(m, t), m.same("pinnacle"):
            c = 6.42 * s
            m.box([0, 13.1, c], [1.05, 2.3, 1.05], "cast", taper=(0.86, 0.86), bevel=0.07)
            m.lathe([0, 14.2, c], [(0.62, 0), (0.55, 0.16), (0.42, 0.22), (0.42, 0.75), (0.56, 0.80), (0.02, 1.75)], ["brassy", "brassy", "beamline", "brassy", "cast"], 8)
            with m.only(0, 2):
                bar(m, [0, 14.0, c - 0.4], [0, 15.6, 3.5], (0.36, 0.5), (0.30, 0.42), "cast", bevel=0.04)
    for k in range(8):
        at, x, y, z = wall_of(8, k, low, high)
        with frame(m, at, x, y, z):
            if k in (0, 2, 6):
                # Three tall windows with pointed tops.
                with m.same("tall windows"):
                    pane(m, pointed(0, 1.0, 1.35, 8.2), "seaglass")
                    for s in (-1, 1):
                        pane(m, pointed(1.65 * s, 1.0, 1.05, 6.4), "seaglass")
                    with m.only(0, 1):
                        m.box([0, 0.72, 0.25], [5.0, 0.26, 0.7], "cast", bevel=0.05)
                        m.hose([[-1.05, 9.0, 0.12], [0, 9.55, 0.12], [1.05, 9.0, 0.12]], 0.08, "brassy", 4)
            if k in (1, 3, 5, 7):
                with m.same("rooms"):
                    for n, h in enumerate((4.6, 6.4, 8.2)):
                        w = 3.4 - n * 0.2
                        small(m, 0, h, w, 0.75, "cabins")
                        with m.only(0, 2):
                            m.box([0, h - 0.62, 0.42], [w + 0.5, 0.16, 0.95], "cast", bottom=True, bevel=0.03)
                        railing(m, [[-w / 2 - 0.15, h - 0.54, 0.82], [w / 2 + 0.15, h - 0.54, 0.82]], 0.55, 1.2, "brassy", wires=1, thick=0.06)
                    with m.baked():
                        for h in (3.7, 5.5, 7.3, 9.1):
                            m.gap([[-2.2, h, 0.0], [2.2, h, 0.0]], Z, 0.09, "seam")
    for k in range(8):    # small windows along the skirt
        with turned(m, k * TURN / 8), frame(m, (0, 0, 7.75)), m.same("skirt windows"):
            small(m, 0, 0.25, 4.6, 0.42, "cabins", out=0.03)
    # Boats hang on the sides, orange, to show how large it is.
    for _ in m.both():
        for z in (-1.35, 1.35):
            with m.only(0, 1), m.same("boat"):
                rows = [[[7.65 + 0.55 * w * np.cos(t), 2.95 + 0.62 * h * np.sin(t) - (0.25 if np.sin(t) < 0 else 0) * h, z + l] for t in np.arange(8) * TURN / 8] for l, w, h in ((-1.15, 0.15, 0.5), (-0.8, 0.8, 0.9), (0, 1, 1), (0.8, 0.8, 0.9), (1.15, 0.15, 0.5))]
                m.loft(rows, "boat", crease=60)
                for l in (-0.7, 0.7):
                    m.hose([[6.6, 2.4, z + l], [6.9, 4.1, z + l], [7.7, 4.3, z + l], [7.75, 3.4, z + l]], 0.07, "darkline", 4)
    # The bridge in front: a bow with two rows of windows, a roof in the colour of the side.
    bow = [(2.9, 5.0), (2.9, 6.3), (1.75, 8.3), (-1.75, 8.3), (-2.9, 6.3), (-2.9, 5.0)]
    shrink = lambda by: [(x * (1 - by), 5 + (z - 5) * (1 - by * 1.5)) for x, z in bow]
    order = lambda o: o[::-1] if sum(a[0] * b[1] - a[1] * b[0] for a, b in zip(o, o[1:] + o[:1])) > 0 else o
    flip = lambda o: order(o)
    m.slab(flip(shrink(0.30)), 9.1, 10.1, "slate", high=flip(bow), bottom=True)
    m.slab(flip(bow), 10.1, 12.75, "cast", bevel=0.06)
    m.slab(flip(shrink(-0.09)), 12.75, 13.05, "cast", "castteam", bevel=0.05)
    pts = np.array(bow[1:5], float)
    for a, b in zip(pts[:-1], pts[1:]):
        a, b = (np.array([p[0], 10.1, p[1]]) for p in (a, b))
        side = unit(b - a)
        out = unit([-side[2], 0, side[0]])
        if out[2] < 0 or abs(out[2]) < 1e-6:
            out = -out
        side = np.cross(Y, out)
        with frame(m, (a + b) / 2, side, Y, out):
            w = np.linalg.norm(b - a) - 0.35
            small(m, 0, 0.75, w, 0.62, "cabins"), small(m, 0, 1.75, w, 0.80, "cabins")
    # The gate at the back, where the drone bay hangs.
    m.box([0, 6.4, -7.0], [6.2, 8.6, 2.1], "cast", taper=(0.9, 1), bottom=True, bevel=0.12)
    m.box([0, 6.6, -7.75], [4.6, 7.0, 0.55], "brassy", taper=(0.9, 1), bottom=True, bevel=0.06)
    # Walks with rails: on the skirt, and on the parapet.
    for k in (0, 2, 4, 6):
        with turned(m, k * TURN / 8), m.same("walk"):
            railing(m, [[-2.9, 1.3, 7.5], [2.9, 1.3, 7.5]], step=1.45, material="brassy")
    with m.only(0, 1):
        for k in range(8):
            with turned(m, k * TURN / 8), m.same("parapet rail"):
                m.tube([-2.2, 14.35, 6.38], [2.2, 14.35, 6.38], 0.09, "brassy", 3, ends=False)
                with m.baked():
                    for x in np.linspace(-2.1, 2.1, 7):
                        m.box([x, 13.15, 6.56], [0.30, 1.1, 0.06], "slate")
    # On the terrace: vents, hatches, a boiler for the brass whistle.
    for t in (0.55, 2.2, 3.7, 5.3):
        with turned(m, t), m.only(0, 2), m.same("vent"):
            m.lathe([0, 13.3, 5.2], [(0.55, 0), (0.55, 0.55), (0.72, 0.60), (0.02, 1.05)], ["cast", "cast", "brassy"], 9)
    for t in (1.35, 4.5):
        with turned(m, t), m.only(0, 2), m.same("house on the terrace"):
            m.box([0, 13.95, 5.1], [1.7, 1.4, 1.2], "cast", bevel=0.05)
            m.box([0, 14.72, 5.1], [2.0, 0.16, 1.5], "slate", bevel=0.03)
    # The tower.
    tower = [(4.55, 13.2), (4.35, 13.9), (3.85, 15.0), (3.45, 16.1), (3.62, 16.15), (3.62, 17.85), (2.86, 17.9), (2.62, 18.9), (2.22, 21.6), (2.12, 23.2), (2.20, 23.9), (2.55, 24.6), (3.30, 25.2), (4.22, 25.6), (4.35, 25.98)]
    round_(m, [0, 0, 0], tower, ["cast", "cast", "cast", "brassy", "brassy", "brassy", "cast", "castteam", "cast", "cast", "cast", "cast", "cast", "cast"], 28, "deckgrey", (0, 2, 3, 6, 7, 8, 10, 12, 14), (0, 3, 7, 8, 10, 14))
    radius = lambda y: np.interp(y, [p[1] for p in tower], [p[0] for p in tower])
    for y in (18.9, 21.6, 23.3):
        with m.only(0, 1):
            m.lathe([0, y, 0], [(radius(y) - 0.05, -0.16), (radius(y) + 0.14, -0.10), (radius(y) + 0.14, 0.10), (radius(y) - 0.05, 0.16)], "brassy" if y < 23 else "beamline", 24)
    for n in range(16):
        y, t = 14.3 + n * 0.62, 0.35 + n * 0.62
        if 15.3 < y < 18.5 or y > 23.4:
            continue
        with turned(m, t, (0, y, 0)):
            with frame(m, (0, 0, radius(y) - 0.02)), m.same("window of the stairs"):
                pane(m, pointed(0, -0.45, 0.62, 1.15, 2), "cabins", rim=0.20, thick=0.20)
    with m.only(0, 1):
        for k in range(8):
            with turned(m, (k + 0.5) * TURN / 8), m.same("bracket"):
                m.solid([[[-0.12, 23.8, 2.15], [0.12, 23.8, 2.15], [0.12, 25.55, 4.15], [-0.12, 25.55, 4.15]], [[0.12, 23.8, 2.15], [0.12, 25.55, 2.5], [0.12, 25.55, 4.15]], [[-0.12, 23.8, 2.15], [-0.12, 25.55, 4.15], [-0.12, 25.55, 2.5]]], "cast")
    ladder(m, [0, 18.2, -2.80], [0, 24.4, -2.45], -Z, material="brassy")
    # Brass lines from the keel to the lens: the nerves of the giant.
    for k in range(4):
        with turned(m, (k + 0.5) * TURN / 4 + 0.33), m.only(0, 1), m.same("nerve"):
            m.hose([[0, y, radius(y) + 0.10] for y in (13.4, 14.4, 15.6)], 0.11, "brassy", 4)
            m.hose([[0, y, radius(y) + 0.10] for y in (17.95, 19.5, 21.5, 23.5, 24.6)], 0.11, "brassy", 4)
    return m


def longlight_lantern():
    """The lantern room: a drum of crystal under a small dome, and in front the great lens with wings of prisms."""
    m = Forge(1024, 402)
    m.lighter = True
    round_(m, [0, 0, 0], [(4.0, -0.10), (4.45, 0.12), (4.45, 0.48), (4.2, 0.55), (3.1, 0.60)], ["cast", "cast", "brassy", "deckgrey"], 28, None, (0, 2, 4), (1, 2, 4))
    railing(m, circle(4.25, 0.5, 20), step=3, material="brassy", closed=True)
    round_(m, [0, 0, 0], [(3.15, 0.55), (3.15, 1.35), (2.98, 1.45), (2.98, 5.30), (3.12, 5.38), (3.05, 5.52), (1.95, 6.42), (2.18, 6.40), (2.18, 6.62), (1.85, 7.05), (1.15, 7.42), (0.42, 7.55)],
           ["cast", "brassy", "crystal", "brassy", "brassy", "crystal", "brassy", "brassy", "castteam", "castteam", "castteam"], 24, None, (0, 1, 3, 5, 6, 8, 9, 11), (0, 3, 6, 8, 11))
    m.lathe([0, 7.5, 0], [(0.42, 0), (0.42, 0.12), (0.30, 0.30), (0.02, 0.50)], "brassy", 9)
    with m.only(0, 1):
        for k in range(8):
            with turned(m, (k + 0.5) * TURN / 8), m.same("rib of the lantern"):
                m.solid([[[-0.10, 1.4, 3.08], [0.10, 1.4, 3.08], [0.10, 5.45, 3.14], [-0.10, 5.45, 3.14]], [[-0.10, 5.45, 3.14], [0.10, 5.45, 3.14], [0.10, 6.5, 2.0], [-0.10, 6.5, 2.0]],
                         [[0.10, 1.4, 3.08], [0.10, 1.4, 2.9], [0.10, 5.45, 2.95], [0.10, 5.45, 3.14]], [[-0.10, 1.4, 2.9], [-0.10, 1.4, 3.08], [-0.10, 5.45, 3.14], [-0.10, 5.45, 2.95]]], "brassy")
    # The great lens. It stands in a deep ring, and every ring of glass stands out further than the last one.
    with along(m, (0, 3.7, 0), "z"):
        round_(m, [0, 0, 0], [(2.3, 0.4), (2.9, 1.6), (3.38, 2.2), (3.50, 2.35), (3.50, 3.15), (3.38, 3.28), (3.12, 3.25), (3.08, 2.95)], ["cast", "cast", "cast", "castteam", "brassy", "brassy", "brassy"], 30, None, (0, 2, 4, 6), (0, 3, 4, 6))
        rings, z = [], 2.95
        for n, r in enumerate((3.08, 2.52, 1.98, 1.45)):
            inner = (2.52, 1.98, 1.45, 0.92)[n]
            rings += [(r, z), (inner, z + 0.42)]
            z += 0.17
            if n < 3:
                rings.append((inner, z + 0.0))
        rings += [(0.92, z + 0.10), (0.62, z + 0.42), (0.02, z + 0.62)]
        round_(m, [0, 0, 0], rings, "lensglass", 30, None, (0, 1, 4, 7, 10, 12, 13), (0, 7, 13))
        with m.only(0, 1):
            for t in np.arange(12) * TURN / 12:
                with turned(m, t), m.same("claw of the lens"):
                    m.box([0, 2.95, 3.32], [0.34, 0.75, 0.42], "brassy", bottom=True, bevel=0.04)
    # Wings of prisms: they catch the light that would go astray.
    for _ in m.both("wing"):
        for k in range(6):
            y = 1.35 + k * 0.82
            r = 3.62 - 0.05 * (k - 2.5) ** 2
            arc = np.linspace(0.98, 2.35, 7)
            row = lambda q, h: [[q * np.sin(t), h, q * np.cos(t)] for t in arc]
            with m.only(0, 2):
                m.sheet([row(r - 0.36, y - 0.26), row(r, y - 0.20), row(r + 0.05, y + 0.10), row(r - 0.30, y + 0.26)], "prism_", crease=25, coarse=((1, 3), (0, 3, 6)))
        with m.only(0, 2):
            for t in (0.98, 2.35):
                m.hose([[(3.45 - 0.045 * (k - 2.5) ** 2) * np.sin(t), 0.95 + k * 0.82, (3.45 - 0.045 * (k - 2.5) ** 2) * np.cos(t)] for k in (0, 1.6, 3.2, 4.8, 6.2)], 0.13, "brassy", 5)
    # Behind: the counterweight, with the door of the keeper.
    m.box([0, 2.4, -3.35], [2.5, 3.7, 0.9], "cast", taper=(0.82, 0.8), bevel=0.10)
    with frame(m, (0, 0, -3.75), -X, Y, -Z), m.only(0, 1):
        m.face([[-0.42, 0.65, 0.09], [0.42, 0.65, 0.09], [0.42, 2.1, 0.06], [-0.42, 2.1, 0.06]], "darkline")
        small(m, 0, 2.9, 1.5, 0.45, "cabins", out=0.06)
    return m


def longlight_ring():
    """The ring of the shield: a white band on eight thin spokes, with crystals that carry it."""
    m = Forge(1024, 403)
    m.lighter = True
    round_(m, [0, 0, 0], [(3.72, -0.62), (4.25, -0.62), (4.45, -0.35), (4.45, 0.35), (4.25, 0.62), (3.72, 0.62)], ["slate", "cast", "brassy", "cast", "castteam"], 28, None, (1, 3, 4, 5), (1, 4, 5))
    section = [(8.95, -0.30), (9.45, -0.52), (9.95, -0.30), (10.0, 0.05), (9.90, 0.34), (9.72, 0.46), (9.32, 0.46), (9.10, 0.40), (8.95, 0.20), (8.95, -0.30)]
    names = ["slate", "slate", "cast", "cast", "cast", "beamline", "cast", "cast", "cast"]
    round_(m, [0, 0, 0], section, names, 56, None, (0, 1, 3, 5, 6, 8, 9), (0, 2, 5, 6, 8))
    for k in range(8):
        with turned(m, (k + 0.5) * TURN / 8), m.same("spoke"):
            # Bent arms, like the blades of an iris.
            bow = [(4.2 + 5.0 * u, 1.05 * u ** 1.5, 0.42 - 0.22 * u, 0.50 - 0.24 * u) for u in np.linspace(0, 1, 6)]
            rows = []
            for r, t, w, h in bow:
                c, q = np.array([r * np.sin(t), 0.02, r * np.cos(t)]), t + 0.75 * min(1, (r - 4.2) / 2.5)
                side = np.array([np.cos(q), 0, -np.sin(q)])
                rows.append([c - side * w - Y * h * 0.4, c + side * w - Y * h * 0.4, c + side * w * 0.8 + Y * h * 0.6, c - side * w * 0.8 + Y * h * 0.6])
            m.loft(rows, "cast", ends=False, crease=35, coarse=((0, 2, 4, 5), range(4)))
        with turned(m, k * TURN / 8), m.same("emitter"):
            c = 9.55
            m.box([0, 0, c], [1.5, 1.15, 1.35], "cast", bottom=True, bevel=0.14, taper=(0.86, 0.86))
            m.box([0, 0.60, c], [1.05, 0.14, 0.95], "castteam", bevel=0.04)
            m.lathe([0, 0.62, c], [(0.36, 0), (0.42, 0.35), (0.02, 1.15)], "beamline", 6, smooth=False)
            m.lathe([0, -1.75, c], [(0.02, 0), (0.46, 0.85), (0.38, 1.25)], "beamline", 6, smooth=False)
            with m.only(0, 1):
                m.lathe([0, 0.60, c], [(0.60, 0), (0.60, 0.18), (0.40, 0.26)], "brassy", 8)
                m.lathe([0, -0.86, c], [(0.42, 0), (0.62, 0.10), (0.62, 0.32)], "brassy", 8)
    return frugal(m)


CELLS = [(x, u) for u in (1.95, 5.05) for x in (-3.05, 0, 3.05)]    # of the drone bay: across, and down its slope
SLOPE = (np.array([0, 4.55, -1.55]), unit([0, -0.60, -0.80]))    # where the slope of the bay begins, and which way it goes down


def longlight_bay():
    """The loft of the drones: a white house that hangs on the back of the keep. Six cells like those of bees look up out of its slope."""
    m = Forge(1024, 404)
    m.lighter = True
    start, down = SLOPE
    out = np.cross(down, X)
    out = out if out[1] > 0 else -out
    end = start + down * 7.2
    side = [(0.0, -2.6), (-6.3, -2.2), (-8.3, -1.0), (end[2] - 0.15, end[1] - 0.1), (start[2], start[1]), (0.0, 4.75)]    # z, y
    walls = [[[s * 5.0, y, z] for z, y in side] for s in (-1, 1)]
    walls += [[[-5.0, ya, za], [5.0, ya, za], [5.0, yb, zb], [-5.0, yb, zb]] for (za, ya), (zb, yb) in zip(side[:-1], side[1:])]
    hull(m, walls, ["cast", "cast", "slate", "slate", "cast", "slate", "castteam"])
    # Its frame: ribs on the edges, brass at the ends.
    for _ in m.both():
        line = [np.array([4.95, y, z]) for z, y in side[1:]]
        with m.same("frame of the bay"):
            for a, b in zip(line[:-1], line[1:]):
                bar(m, a, b, (0.55, 0.55), (0.55, 0.55), "cast", bevel=0.08, up=X)
        with m.only(0, 2):
            bar(m, [5.12, 1.9, -0.4], [5.12, -0.3, -7.6], (0.10, 0.95), (0.10, 0.60), "castteam", up=Y)
            with frame(m, (5.0, 0, 0), -Z, Y, X):
                small(m, 2.6, 0.0, 3.4, 0.62, "cabins", out=0.10), small(m, 1.9, -1.3, 2.6, 0.55, "cabins", out=0.10)
    # The cells.
    for x, u in CELLS:
        c = start + down * u + X * x
        with frame(m, c, X, out, np.cross(X, out)), m.same("cell"):
            r = 1.42
            m.lathe([0, 0, 0], [(r + 0.26, -0.05), (r + 0.16, 1.15), (r - 0.06, 1.15), (r - 0.10, 0.08)], ["cast", "castteam", "cell"], 6, cap="cellfloor", smooth=False)
            with m.only(0, 1):
                m.lathe([0, 1.13, 0], [(r + 0.06, 0.04), (r - 0.10, 0.04)], "beamline", 6, smooth=False)
                for t in (0, TURN / 3, 2 * TURN / 3):
                    with turned(m, t + np.pi / 6):
                        m.box([0, 0.55, r + 0.12], [0.5, 0.9, 0.34], "brassy", bevel=0.04)
    # A walk below the lowest cells, struts to the keep, and masts for the wind.
    m.box([0, end[1] - 0.35, end[2] - 0.25], [9.6, 0.30, 1.0], "slate", bottom=True, bevel=0.06)
    railing(m, [[-4.7, end[1] - 0.2, end[2] - 0.7], [4.7, end[1] - 0.2, end[2] - 0.7]], step=1.9, material="brassy")
    railing(m, [[4.7, 4.75, -0.2], [4.7, 4.65, -1.4]], material="brassy"), railing(m, [[-4.7, 4.75, -0.2], [-4.7, 4.65, -1.4]], material="brassy")
    for x in (-3, 3):
        with m.same("strut"):
            bar(m, [x, -4.6, 1.2], [x, -2.4, -4.6], (0.6, 0.8), (0.5, 0.6), "cast", bevel=0.06)
    with m.only(0, 1), m.thin():
        m.tube([4.0, 4.7, -0.7], [4.0, 7.2, -0.7], 0.07, "brassy", 4), m.tube([-4.0, 4.7, -0.7], [-4.0, 6.4, -0.7], 0.07, "brassy", 4)
        m.box([4.0, 7.2, -0.7], [0.9, 0.12, 0.12], "brassy", bottom=True)
    return m


def longlight_thigh():
    """The upper leg: a slender white spar with a plate in the colour of the side on its back, two long pistons below it and cables on its flanks."""
    m = Forge(512, 405)
    m.lighter = True
    with along(m, (-1.55, 0, 0), "x"):
        round_(m, [0, 0, 0], [(0.02, 0), (1.15, 0.0), (1.25, 0.12), (1.72, 0.30), (1.92, 0.75), (1.92, 2.35), (1.72, 2.80), (1.25, 2.98), (1.15, 3.10), (0.02, 3.10)], ["brassy", "brassy", "cast", "cast", "cast", "cast", "cast", "brassy", "brassy"], 18, None, (0, 1, 4, 5, 8, 9), (0, 4, 5, 9))
    limb(m, [(1.2, 0.95, 1.35, -0.05), (2.8, 1.10, 1.45, 0.10), (9.0, 0.86, 1.12, 0.38), (14.4, 0.66, 0.86, 0.22), (16.0, 0.56, 0.82, 0.02)], "cast", 30)
    top = [(2.4, 1.45, 1.16), (6.0, 1.58, 1.00), (10.5, 1.52, 0.84), (14.6, 1.05, 0.66)]
    for (z0, y0, w0), (z1, y1, w1) in zip(top[:-1], top[1:]):
        bar(m, [0, y0 + 0.06, z0 + 0.06], [0, y1 + 0.06, z1 - 0.06], (w0, 0.34), (w1, 0.34), "castteam", bevel=0.06)
    # The pistons.
    for _ in m.both("piston"):
        m.tube([0.52, -1.50, 2.4], [0.52, -1.18, 9.4], 0.36, "cast", 10)
        m.tube([0.52, -1.18, 9.2], [0.50, -0.78, 15.6], 0.20, "chrome", 8, ends=False)
        with m.only(0, 1):
            for z, y in ((3.0, -1.47), (6.0, -1.335), (9.2, -1.19)):
                m.tube([0.52, y, z - 0.18], [0.52, y, z + 0.18], 0.44, "brassy", 10)
        # Cables, held by brass clips.
        with m.only(0, 1):
            m.hose([[1.15, 0.5, 1.6], [1.22, 0.1, 3.6], [1.08, 0.05, 6.5], [0.98, 0.15, 9.5], [0.86, 0.05, 12.5], [0.80, 0.25, 15.4], [0.95, 0.1, 16.6]], 0.13, "darkline", 5)
            m.hose([[1.12, 0.75, 1.8], [1.20, 0.42, 4.4], [1.05, 0.52, 8.4], [0.90, 0.42, 12.0], [0.74, 0.55, 15.2]], 0.08, "brassy", 4)
            for z, x in ((4.6, 1.12), (8.2, 1.0), (11.8, 0.86)):
                m.box([x, 0.25, z], [0.22, 0.75, 0.30], "cast", bottom=True)
    m.box([0, -1.35, 2.5], [1.9, 0.75, 1.0], "cast", bottom=True, bevel=0.10)
    m.box([0, -0.62, 15.5], [1.5, 0.6, 0.8], "cast", bottom=True, bevel=0.08)
    # The fork that holds the knee.
    for _ in m.both("fork"):
        with along(m, (0.80, 0, 17.0), "x"):
            round_(m, [0, 0, 0], [(1.32, 0), (1.32, 0.30), (1.10, 0.42), (0.62, 0.46), (0.02, 0.46)], ["cast", "cast", "brassy", "brassy"], 16, None, (0, 1, 4), (0, 1, 4))
        bar(m, [0.86, 0.05, 14.4], [0.95, 0, 16.9], (0.42, 1.3), (0.30, 2.2), "cast", bevel=0.05)
    return frugal(m)


def longlight_shin():
    """The lower leg: slim as the leg of a heron, with a piston at its calf, rungs on its front and the marks of the tides."""
    m = Forge(512, 406)
    m.lighter = True
    with along(m, (-0.78, 0, 0), "x"):
        round_(m, [0, 0, 0], [(1.18, 0), (1.18, 1.56)], "cast", 16, None)
    with along(m, (-0.5, 0, 0), "x"):
        for y in (0.12, 0.72):
            m.lathe([0, y, 0], [(1.18, 0), (1.23, 0.02), (1.23, 0.14), (1.18, 0.16)], "beamline", 16)
    limb(m, [(0.5, 0.62, 0.95, 0.0), (2.2, 0.78, 1.05, 0.02), (4.5, 0.74, 0.96, 0.0), (10.0, 0.56, 0.72, 0.0), (15.5, 0.44, 0.56, 0.0), (18.4, 0.42, 0.52, 0.0)], "tidal", 30)
    # A guard over the knee.
    bar(m, [0, 1.13, 0.9], [0, 0.99, 4.6], (1.24, 0.34), (0.88, 0.30), "castteam", bevel=0.05)
    m.tube([0, -1.45, 1.2], [0, -1.22, 8.6], 0.33, "cast", 10)
    m.tube([0, -1.22, 8.4], [0, -0.75, 14.6], 0.18, "chrome", 7, ends=False)
    with m.only(0, 1):
        for z, y in ((1.8, -1.43), (5.0, -1.335), (8.4, -1.225)):
            m.tube([0, y, z - 0.16], [0, y, z + 0.16], 0.41, "brassy", 10)
    m.box([0, -0.62, 14.7], [0.7, 0.75, 0.7], "tidal", bottom=True, bevel=0.06)
    m.box([0, -1.05, 1.4], [0.95, 0.9, 0.9], "cast", bottom=True, bevel=0.08)
    for z, w, h in ((11.2, 0.55, 0.70), (15.6, 0.46, 0.58)):    # collars that keep the sea out
        limb(m, [(z - 0.22, w + 0.02, h + 0.02, 0), (z - 0.16, w + 0.16, h + 0.16, 0), (z + 0.16, w + 0.16, h + 0.16, 0), (z + 0.22, w + 0.02, h + 0.02, 0)], "brassy", 30)
    for _ in m.both("cable"):
        with m.only(0, 1):
            m.hose([[0.85, -0.2, 0.7], [0.92, -0.25, 3.0], [0.74, -0.15, 7.0], [0.62, -0.25, 11.0], [0.53, -0.12, 15.0], [0.55, 0, 18.0]], 0.10, "darkline", 4)
    ladder(m, [0, 0.97, 5.0], [0, 0.55, 17.0], Y, 0.55, "darkline")
    with along(m, (-0.72, 0, 19.0), "x"):
        round_(m, [0, 0, 0], [(0.02, 0), (0.62, 0), (0.80, 0.16), (0.80, 1.28), (0.62, 1.44), (0.02, 1.44)], ["brassy", "tidal", "tidal", "tidal", "brassy"], 12, None, (0, 2, 3, 5), (0, 2, 3, 5))
    return frugal(m)


def longlight_foot():
    """A foot like that of a wading bird: three long toes to the front and one to the back, with a web between them."""
    m = Forge(512, 407)
    m.lighter = True
    round_(m, [0, 0, 0], [(1.28, -1.75), (1.15, -1.05), (0.72, -0.55), (0.60, -0.25)], "weedy", 12, "darkline", None, (0, 1, 3))
    for _ in m.both("cheek"):
        with along(m, (0.74, 0, 0), "x"):
            m.lathe([0, 0, 0], [(0.80, 0), (0.80, 0.22), (0.55, 0.30)], "weedy", 12, cap="brassy")
        bar(m, [0.86, -1.3, 0], [0.86, 0, 0], (0.30, 1.6), (0.24, 1.2), "weedy", up=Z, bevel=0.05)
    toes = ((0.0, 3.75), (1.0, 3.55), (-1.0, 3.55), (np.pi, 2.7))
    for t, long in toes:
        with turned(m, t):
            rows = [(0.6, 0.50, 0.42, -1.05), (1.6, 0.46, 0.44, -0.98), (0.62 * long, 0.40, 0.36, -1.35), (0.84 * long, 0.46, 0.26, -1.72), (long, 0.20, 0.14, -1.86)]
            limb(m, rows, "weedy", 40, coarse=((0, 2, 4), (0, 2, 3, 4, 6, 7)))
            with m.only(0, 2):
                m.lathe([0, -2.0, 0.80 * long], [(0.72, 0), (0.66, 0.24), (0.40, 0.32)], "darkline", 9, cap="darkline")
            with m.only(0, 1):
                m.tube([0, -0.45, 0.7], [0, -0.95, 0.62 * long], 0.10, "chrome", 5, ends=False)
    for a, b in ((0.0, 1.0), (-1.0, 0.0)):
        p, q = ([2.5 * np.sin(t), -1.45, 2.5 * np.cos(t)] for t in (a, b))
        p0, q0, mid = ([r * np.sin(t), y, r * np.cos(t)] for t, r, y in ((a, 0.9, -1.15), (b, 0.9, -1.15), ((a + b) / 2, 2.05, -1.62)))
        m.face([p0, p, mid, q, q0], "weedy")
        m.face([[v[0], v[1] - 0.12, v[2]] for v in (p0, p, mid, q, q0)][::-1], "darkline")
    return frugal(m)


# ---- Domna ----

def girder(m, z0, z1, first, last, material, top, holes=3):
    """A crane girder along z: two side plates with openings, plates above and below, and a dark inside."""
    (w0, h0), (w1, h1) = first, last
    at = lambda t: (z0 + (z1 - z0) * t, (w0 + (w1 - w0) * t) / 2, (h0 + (h1 - h0) * t) / 2)
    for t0, t1, name in ((0, 1, "chords"),):
        (za, wa, ha), (zb, wb, hb) = at(t0), at(t1)
        for s in (-1, 1):
            bar(m, [0, s * (ha - 0.22), za], [0, s * (hb - 0.22), zb], (2 * wa, 0.44), (2 * wb, 0.44), material, top if s > 0 else None, bevel=0.06)
    bar(m, [0, 0, z0], [0, 0, z1], (w0 * 0.55, h0 - 0.6), (w1 * 0.55, h1 - 0.6), "sooty", ends=False)
    for _ in m.both():
        for k in range(holes):
            for a, b in ((k / holes, (k + 0.5) / holes), ((k + 1) / holes, (k + 0.5) / holes)):
                (za, wa, ha), (zb, wb, hb) = at(a), at(b)
                p, q = np.array([wa - 0.20, -(ha - 0.35), za]), np.array([wb - 0.20, hb - 0.35, zb])
                with m.only(0, 2):
                    bar(m, p, q, (0.52, 0.34), (0.52, 0.34), material, up=X, ends=False)


def drum(m, x0, x1, r, material="plated", hub="castiron", at=(0, 0), sides=16, far=3):
    """A round joint across, with a hub and bolts on both ends."""
    y, z = at
    w = x1 - x0
    with m.only(0, far), along(m, (x0, y, z), "x"):
        round_(m, [0, 0, 0], [(0.02, -0.14), (r * 0.42, -0.14), (r * 0.46, 0.0), (r * 0.92, 0.0), (r, 0.12), (r, w - 0.12), (r * 0.92, w), (r * 0.46, w), (r * 0.42, w + 0.14), (0.02, w + 0.14)],
               ["gildwork", hub, hub, material, material, material, hub, hub, "gildwork"], sides, None, (0, 1, 4, 5, 8, 9), (0, 4, 5, 9))
        with m.baked():
            for t in np.arange(10) * TURN / 10:
                for y0, n in ((0.0, -Y), (w, Y)):
                    m.bolts([[r * 0.72 * np.sin(t), y0, r * 0.72 * np.cos(t)]], n, 0.13, hub)


def domna_body():
    """The furnace on its hull. The vessel stands in the middle with its pipes, the mouth is in the chest, the boiler house behind carries the chimneys."""
    m = Forge(2048, 411)
    m.lighter = True
    cut = lambda x, z, c: [(x, z - c), (x, -z + c), (x - c, -z), (-x + c, -z), (-x, -z + c), (-x, z - c), (-x + c, z), (x - c, z)]
    # The hull.
    m.slab(cut(4.4, 11.4, 1.5), -3.0, -1.4, "darkplate", high=cut(6.2, 12.8, 1.8), bottom=True, bevel=0.10)
    m.slab(cut(6.2, 12.8, 1.8), -1.4, 4.6, "plated", bevel=0.12)
    m.slab(cut(6.6, 13.1, 1.9), 4.6, 5.4, "darkplate", "walkway", bevel=0.10)
    for _ in m.both():
        with m.only(0, 2):    # only on the flanks: with the gutter in front it would look like a sign
            for z in (-5, 5):
                m.box([6.2, -0.2, z], [0.24, 0.36, 4.0], "hotseam", bottom=True)
        # Six hoods over the hips, in the colour of the side.
        for z in (-10, 0, 10):
            with m.same("hood"):
                p = lambda x, y, s: [x, y, z + s]
                w, w2 = 2.75, 2.15
                outer, top = 10.6, 7.0
                m.solid([[p(outer, 1.55, w), p(outer, 1.55, -w), p(outer - 0.5, 2.75, -w + 0.35), p(outer - 0.5, 2.75, w - 0.35)],
                         [p(outer - 0.5, 2.75, w - 0.35), p(outer - 0.5, 2.75, -w + 0.35), p(top - 0.8, 4.75, -w2), p(top - 0.8, 4.75, w2)],
                         [p(6.0, 1.55, w), p(outer, 1.55, w), p(outer - 0.5, 2.75, w - 0.35), p(top - 0.8, 4.75, w2), p(6.0, 4.75, w2)],
                         [p(outer, 1.55, -w), p(6.0, 1.55, -w), p(6.0, 4.75, -w2), p(top - 0.8, 4.75, -w2), p(outer - 0.5, 2.75, -w + 0.35)],
                         [p(6.0, 1.55, -w), p(outer, 1.55, -w), p(outer, 1.55, w), p(6.0, 1.55, w)]], ["darkplate", "rivetteam", "plated", "plated", "sooty"], 0.10)
                with along(m, (5.9, 0, z), "x"):
                    round_(m, [0, 0, 0], [(2.35, 0), (2.35, 0.9), (2.05, 1.1)], "castiron", 16, "sooty", (0, 1, 2), (0, 1))
        for z in (-5, 5):
            with frame(m, (6.2, 0, z), -Z, Y, X), m.same("side of the hull"):
                small(m, 0, 3.4, 3.8, 0.75, "portholes", "castiron", out=0.08)
                small(m, 0, 1.9, 2.8, 0.65, "portholes", "castiron", out=0.08)
                with m.only(0, 1):
                    m.box([0, 0.9, 0.25], [4.4, 0.35, 0.7], "castiron", bevel=0.05)
        ladder(m, [6.25, -1.2, 6.6], [6.25, 4.6, 6.6], X)
        railing(m, [[6.4, 5.4, -11.2], [6.4, 5.4, -4.2]]), railing(m, [[6.4, 5.4, 6.8], [6.4, 5.4, 11.0], [4.9, 5.4, 12.8]])
    # Below: ash hoppers with a glow in them, and chains.
    for z in (-7.5, 0, 7.5):
        with m.only(0, 2), m.same("hopper"):
            m.lathe([0, -3.75, z], [(1.0, 0), (2.4, 1.0)], "castiron", 8, smooth=False)
            m.disc([0, -3.72, z], [0, -1, 0], 0.95, "embers", 8)
    for x, z in ((-3, 4), (3, 4), (-3, -4), (3, -4)):
        with m.only(0, 1), m.same("chain"):
            m.tube([x, -4.8, z], [x, -2.9, z], 0.10, "castiron", 4)
            m.box([x, -4.9, z], [0.5, 0.4, 0.3], "castiron", bottom=True)
    # The vessel.
    cz = 1.5
    vessel = [(5.1, 5.2), (5.2, 6.3), (6.9, 9.3), (7.05, 9.6), (7.05, 11.2), (6.75, 11.5), (6.35, 13.3), (6.2, 13.6), (5.55, 16.9), (5.65, 17.0), (5.65, 17.5), (5.35, 17.6), (4.9, 19.4), (5.35, 19.6), (5.35, 20.5), (4.4, 20.9), (3.5, 21.5), (3.5, 22.0), (2.7, 22.0), (2.5, 21.2)]
    names = ["castiron", "scale", "castiron", "plated", "castiron", "plated", "castiron", "brickwork", "castiron", "castiron", "castiron", "darkplate", "castiron", "rivetteam", "rivetteam", "darkplate", "castiron", "castiron", "sooty"]
    round_(m, [0, 0, cz], vessel, names, 28, None, (0, 1, 3, 4, 5, 7, 8, 10, 12, 13, 14, 15, 16, 17, 18, 19), (0, 1, 3, 4, 7, 8, 12, 13, 15, 16, 17, 19))
    m.lathe([0, 21.2, cz], [(2.55, 0), (1.2, 0.35), (0.02, 0.5)], "slag", 14)
    radius = lambda y: np.interp(y, [p[1] for p in vessel[:18]], [p[0] for p in vessel[:18]])
    with m.only(0, 1):
        for t in (np.arange(16) + 0.5) * TURN / 16:    # staves that hold the vessel together
            with turned(m, t, (0, 0, cz)), m.same("stave"):
                bar(m, [0, 13.65, 6.25], [0, 16.85, 5.62], (0.34, 0.30), (0.30, 0.26), "castiron", up=Z, ends=False)
        for t in np.arange(12) * TURN / 12 + 0.26:
            with turned(m, t, (0, 0, cz)), m.same("seam of fire"):
                m.face([[-0.16, 6.6, 5.44], [0.16, 6.6, 5.44], [0.22, 8.9, 6.74], [-0.22, 8.9, 6.74]], "hotseam")
    # The pipe that blows air into it lies around it like a collar, and bends down to the nozzles.
    arc = [0.85 + k * (TURN - 1.7) / 16 for k in range(17)]
    ring = [[8.15 * np.sin(t), 8.9, cz + 8.15 * np.cos(t)] for t in arc]
    m.hose(ring, 0.82, "plated", 9)
    for t in arc[1::3]:
        with turned(m, t, (0, 0, cz)), m.same("nozzle"):
            m.hose([[0, 8.6, 8.1], [0, 7.4, 8.0], [0, 6.6, 7.2], [0, 6.3, 5.4]], 0.42, "castiron", 7)
            with m.only(0, 1):
                m.tube([0, 8.0, 8.1], [0, 7.6, 8.05], 0.56, "gildwork", 8)
    # Pipes from its throat hug it.
    for t in (0.95, -0.95, 1.95, -1.95):
        with turned(m, t, (0, 0, cz)), m.same("throat pipe"):
            m.hose([[0, 20.1, 4.9], [0, 20.4, 6.3], [0, 19.2, 7.0], [0, 16.0, 7.15], [0, 12.6, 7.9], [0, 10.2, 8.4], [0, 9.2, 8.3]], 0.62, "darkplate", 8)
            with m.only(0, 1):
                for y, r in ((18.4, 7.03), (14.6, 7.45), (11.4, 8.15)):
                    m.lathe([0, y, r], [(0.55, -0.18), (0.80, -0.16), (0.80, 0.16), (0.55, 0.18)], "gildwork", 8)
    # Gangways around it, with rails.
    for y, r0, r1, start, end in ((13.1, 6.3, 8.6, 0.0, TURN), (18.2, 5.2, 6.75, 0.0, TURN)):
        with m.only(0, 2):
            m.lathe([0, y, cz], [(r0, -0.22), (r1, -0.22), (r1, 0.02), (r0, 0.02)], ["sooty", "castiron", "walkway"], 24)
        railing(m, circle(r1 - 0.1, y, 20, start, end, (0, cz)), step=3, closed=True)
    railing(m, circle(5.2, 20.5, 14, at=(0, cz)), step=3, closed=True, high=1.1)
    ladder(m, [1.6, 13.1, cz + 6.2], [1.45, 18.0, cz + 5.25], [0.2, 0.2, 1])
    with m.only(0, 1):
        steps = [(8.0 - 0.115 * k, 13.1 + 0.51 * k, 2.35 + 0.075 * k) for k in range(11)]
        for (r0, y0, t0), (r1, y1, t1) in zip(steps[:-1:2], steps[2::2]):
            a, b = ([r * np.sin(t), y, cz + r * np.cos(t)] for r, y, t in ((r0, y0, t0), (r1, y1, t1)))
            bar(m, a, b, (1.1, 0.16), (1.1, 0.16), "walkway", ends=False)
            railing(m, [np.array(a) * [1.05, 1, 1], np.array(b) * [1.05, 1, 1]], step=3, wires=1)
        for t in (0.62, -0.62, 2.7, -2.7, 1.45, -1.45):
            with turned(m, t, (0, 0, cz)), m.same("line"):
                m.hose([[0, y, radius(y) + 0.32] for y in (9.8, 11.3, 13.0, 15.2, 17.3, 19.4)], 0.17, "gildwork", 5)
    # The chest and the mouth in it. Two sight holes above look like eyes.
    outer, mouth = arched(0, 1.0, 9.4, 10.0, 7), arched(0, 2.6, 6.2, 6.9, 7)
    n = len(outer)
    at = lambda p, z: [p[0], p[1], z]
    faces, names = [], []
    for k in range(n):
        a, b, p, q = outer[k], outer[(k + 1) % n], mouth[k], mouth[(k + 1) % n]
        faces += [[at(a, 5.0), at(b, 5.0), at(b, 11.3), at(a, 11.3)], [at(a, 11.3), at(b, 11.3), at(q, 11.75), at(p, 11.75)], [at(q, 9.6), at(p, 9.6), at(p, 11.75), at(q, 11.75)]]
        names += ["plated", "castiron", "hotseam"]
    with leaning(m, 0.30, 6.0):
        m.solid(faces, names, 0.0)
        m.face([at(p, 9.7) for p in mouth], "blaze")
        with m.only(0, 2):
            for x in (-2.2, -1.1, 0, 1.1, 2.2):
                top = 2.6 + 6.9 - 3.1 + np.sqrt(max(0, 3.1 ** 2 - x * x))
                m.tube([x, 2.5, 11.75], [x, top + 0.1, 11.75], 0.24, "castiron", 6, ends=False)
            for y in (4.4, 6.9):
                m.box([0, y, 11.9], [6.4 if y < 6.5 else 6.0, 0.42, 0.34], "castiron", bottom=True, bevel=0.05)
        with m.only(3):
            for x in (-1.6, 0, 1.6):
                m.box([x, 5.8, 11.75], [0.5, 6.4, 0.2], "castiron")
        for k in range(n - 1):    # the stones of the arch
            if k:
                a, b = np.array(outer[k]), np.array(mouth[k])
                with m.only(0, 1):
                    bar(m, [*a, 11.45], [*b, 11.95], (0.62, 0.6), (0.5, 0.5), "darkplate", up=Z, bevel=0.05)
        hood = lambda r, z: [[r * np.cos(t) * 1.0, 6.4 + r * np.sin(t), z] for t in np.linspace(0.55, np.pi - 0.55, 7)]
        m.sheet([hood(5.1, 10.4), hood(5.35, 12.5)], "rivetteam", crease=40, coarse=(range(2), range(0, 7, 2)))
        m.sheet([hood(5.35, 12.5), hood(4.95, 12.5)], "castiron", crease=40, coarse=(range(2), range(0, 7, 2)))
        m.sheet([hood(4.95, 12.5), hood(4.7, 11.4)], "scale", crease=40, coarse=(range(2), range(0, 7, 2)))
    # A lip and a gutter, from which slag drips.
    m.box([0, 2.0, 12.7], [6.8, 1.1, 1.7], "castiron", bottom=True, bevel=0.12)
    m.box([0, 2.58, 12.85], [5.6, 0.10, 1.0], "slag")
    for _ in m.both("spout"):
        m.box([2.1, 0.9, 13.2], [1.2, 1.7, 0.9], "castiron", bottom=True, taper=(1.25, 1), bevel=0.08)
        m.face([[1.80, 0.10, 13.68], [2.40, 0.10, 13.68], [2.50, 2.0, 13.68], [1.70, 2.0, 13.68]], "hotseam")
        with m.only(0, 2):
            m.lathe([2.1, -1.5, 13.35], [(0.02, 0), (0.20, 0.35), (0.12, 1.6)], "slag", 6)
    for _ in m.both("eye"):
        with turned(m, 0.42, (0, 15.2, cz)), frame(m, (0, 0, radius(15.2) - 0.25)):
            # A slit under a heavy brow that leans to the middle.
            hull(m, [[[-1.15, -0.62, 0.55], [1.05, -0.75, 0.55], [1.05, 0.30, 0.55], [-1.15, 0.62, 0.55]], [[-1.45, -0.95, 0], [1.35, -1.05, 0], [1.05, -0.75, 0.55], [-1.15, -0.62, 0.55]],
                     [[1.35, -1.05, 0], [1.35, 0.5, 0], [1.05, 0.30, 0.55], [1.05, -0.75, 0.55]], [[-1.45, 0.9, 0], [-1.45, -0.95, 0], [-1.15, -0.62, 0.55], [-1.15, 0.62, 0.55]]], ["castiron", "castiron", "castiron", "castiron"])
            m.face([[-0.98, -0.42, 0.60], [0.86, -0.52, 0.60], [0.86, 0.12, 0.60], [-0.98, 0.42, 0.60]], "eyefire")
            hull(m, [[[-1.55, 0.58, 0], [1.45, 0.14, 0], [1.40, 0.10, 1.20], [-1.50, 0.50, 1.20]], [[-1.55, 1.10, 0], [1.45, 0.66, 0], [1.40, 0.44, 1.20], [-1.50, 0.84, 1.20]], [[-1.50, 0.50, 1.20], [1.40, 0.10, 1.20], [1.40, 0.44, 1.20], [-1.50, 0.84, 1.20]],
                     [[1.45, 0.14, 0], [1.45, 0.66, 0], [1.40, 0.44, 1.20], [1.40, 0.10, 1.20]], [[-1.55, 0.58, 0], [-1.55, 1.10, 0], [-1.50, 0.84, 1.20], [-1.50, 0.50, 1.20]]], "darkplate", 0.05)
    # The shoulders: a beam to each side, a guard over the joint in the colour of the side, and a strut to the hull.
    for _ in m.both("shoulder"):
        bar(m, [5.0, 14.0, 5.0], [11.2, 14.0, 5.0], (3.6, 3.6), (3.2, 3.0), "bonework", bevel=0.12)
        bar(m, [10.2, 12.7, 5.0], [6.3, 5.4, 6.4], (1.4, 1.4), (1.8, 1.8), "darkplate", up=Z, bevel=0.10)
        with along(m, (10.7, 14, 5), "x"):
            round_(m, [0, 0, 0], [(2.75, 0), (2.75, 0.55), (2.35, 0.75)], "castiron", 18, "sooty", None, (0, 1))
        guard = lambda r, x: [[x, 14 + r * np.sin(t), 5 + r * np.cos(t)] for t in np.linspace(1.15, 3.3, 7)]
        m.sheet([guard(3.05, 14.9), guard(3.05, 11.0)], "rivetteam", crease=50, coarse=(range(2), (0, 2, 4, 6)))
        m.sheet([guard(2.72, 14.9), guard(3.05, 14.9)], "castiron", crease=50, coarse=(range(2), (0, 2, 4, 6)))
        m.sheet([guard(2.72, 11.0), guard(2.72, 14.9)], "sooty", crease=50, coarse=(range(2), (0, 2, 4, 6)))
        m.face([guard(3.05, 14.9)[0], guard(3.05, 11.0)[0], guard(2.72, 11.0)[0], guard(2.72, 14.9)[0]], "castiron")
    # The boiler house: brick between iron ribs, tall windows with fire behind them.
    x0, z0, z1 = 4.5, -12.4, -4.2
    middle = (z0 + z1) / 2
    m.box([0, 11.5, middle], [2 * x0, 12.4, z1 - z0], "brickwork", bevel=0.05)
    m.box([0, 17.55, middle], [2 * x0 + 1.0, 0.9, z1 - z0 + 1.0], "castiron", "rivetteam", bottom=True, bevel=0.10)
    for sx in (-1, 1):
        for z in (z0, z1 - 0.3):
            with m.same("post"):
                m.box([sx * x0, 11.4, z], [1.3, 12.6, 1.3], "darkplate", taper=(0.85, 0.85), bevel=0.08)
    walls = [((x0, 5.4, middle), -Z, X), ((-x0, 5.4, middle), Z, -X), ((0, 5.4, z0), -X, -Z)]
    for place, side, out in walls:
        with frame(m, place, side, Y, out), m.same("wall of the boiler house"):
            for x in (-1.75, 0, 1.75):
                pane(m, arched(x, 3.6, 1.15, 5.6), "furnaceglass", "castiron", 0.30, 0.26)
            small(m, 0, 10.4, 5.6, 0.7, "portholes", "castiron", out=0.07)
            m.box([0, 2.6, 0.2], [6.6, 0.6, 0.7], "castiron", bottom=True, bevel=0.06)
            with m.only(0, 1):
                for x in (-2.65, -0.88, 0.88, 2.65):
                    m.box([x, 6.6, 0.18], [0.45, 7.6, 0.5], "darkplate", bevel=0.04)
    # On its left a bottle that catches the dust, on its right the hoist that feeds the furnace.
    round_(m, [-7.2, 5.3, -7.2], [(0.9, 0), (2.1, 1.8), (2.1, 6.6), (2.25, 6.7), (2.25, 7.3), (1.7, 8.2), (0.8, 8.8)], ["castiron", "plated", "castiron", "castiron", "rivetteam", "rivetteam"], 16, None, None, (0, 1, 2, 4, 6))
    m.hose([[-3.0, 20.2, -1.6], [-4.6, 20.6, -3.4], [-6.6, 19.6, -5.4], [-7.2, 17.4, -6.9], [-7.2, 13.6, -7.2]], 0.95, "darkplate", 9)
    with m.only(0, 1):
        for y, p in ((10.0, 2.1), (7.6, 2.1)):
            m.lathe([-7.2, y, -7.2], [(p - 0.05, -0.16), (p + 0.14, -0.14), (p + 0.14, 0.14), (p - 0.05, 0.16)], "castiron", 16)
        ladder(m, [-9.35, 6.8, -7.2], [-9.35, 12.4, -7.2], -X)
    low, high = np.array([7.6, 5.6, -11.6]), np.array([3.0, 21.4, -0.6])
    for s in (-1, 1):
        side = unit(np.cross(high - low, Y)) * 0.95 * s
        bar(m, low + side, high + side, (0.40, 0.70), (0.40, 0.70), "darkplate", bevel=0.05)
    with m.only(0, 2):
        for t in np.linspace(0.04, 0.96, 11):
            p = low + (high - low) * t
            side = unit(np.cross(high - low, Y)) * 0.95
            bar(m, p - side, p + side, (0.26, 0.26), (0.26, 0.26), "castiron", ends=False)
    p = low + (high - low) * 0.60
    across = unit(np.cross(high - low, Y))
    with frame(m, p, across, np.cross(across, unit(high - low)), unit(low - high)):
        m.box([0, 0.95, 0], [1.6, 1.3, 2.2], "bonework", "sooty", bottom=True, taper=(1.15, 1.1), bevel=0.06)
    m.box([7.4, 6.6, -11.2], [2.6, 2.6, 2.4], "bonework", "rivetteam", bevel=0.10)
    for a, b in (((5.9, 11.4, -7.5), (4.6, 9.0, -7.5)), ((4.5, 16.3, -4.2), (4.3, 14.6, -5.0))):
        bar(m, a, b, (0.5, 0.5), (0.5, 0.5), "darkplate", ends=False)
    # A flywheel on the side of the hoist, with a belt cover.
    with along(m, (5.35, 9.6, middle - 0.6), "x"):
        round_(m, [0, 0, 0], [(2.05, 0), (2.55, 0), (2.55, 0.62), (2.05, 0.62), (2.05, 0)], ["castiron", "gildwork", "castiron", "castiron"], 22)
        m.lathe([0, -0.6, 0], [(0.55, 0), (0.55, 1.35)], "castiron", 10, cap="gildwork")
        with m.only(0, 2):
            for t in np.arange(7) * TURN / 7:
                with turned(m, t), m.same("spoke of the flywheel"):
                    m.box([0, 0.31, 1.3], [0.34, 0.34, 1.7], "castiron", bottom=True)
    # The back of the hull: fire doors and pipes.
    with frame(m, (0, 0, -12.8), -X, Y, -Z):
        for x in (-2.4, 0, 2.4):
            with m.only(0, 2), m.same("fire door"):
                pane(m, arched(x, 0.6, 1.5, 2.6, 3), "blaze", "castiron", 0.35, 0.3)
        small(m, 0, 3.95, 6.6, 0.6, "portholes", "castiron", out=0.08)
    railing(m, [[-4.9, 5.4, -12.9], [4.9, 5.4, -12.9]])
    return m


def domna_stack():
    """Three chimneys of unequal height on one foot, brick with iron hoops, burnt black at their mouths."""
    m = Forge(1024, 412)
    m.lighter = True
    m.box([0, 0.9, -0.2], [8.4, 2.0, 5.2], "brickwork", "castiron", taper=(0.94, 0.92), bevel=0.12)
    m.box([0, 2.0, -0.2], [8.6, 0.5, 5.4], "castiron", "darkplate", bevel=0.10)
    for x, z, r, h, turn in ((0, -1.2, 1.85, 18.0, 0.0), (-2.75, 0.75, 1.55, 14.2, 0.8), (2.75, 0.85, 1.50, 11.2, 2.0)):
        q = r * 0.72
        at = lambda y: r + (q - r) * (y - 2.0) / (h - 4.2)
        rows = [(r * 1.22, 1.9), (r * 1.22, 2.9), (at(3.0), 3.0), (at(h - 6.4), h - 6.4), (at(h - 6.4) + 0.10, h - 6.35), (at(h - 4.0) + 0.10, h - 4.0), (at(h - 4.0), h - 3.95), (q, h - 2.2), (q * 1.32, h - 1.5), (q * 1.38, h - 0.35), (q * 1.24, h), (q * 0.98, h), (q * 0.80, h - 2.2)]
        round_(m, [x, 0, z], rows, ["castiron", "castiron", "brickwork", "castiron", "rivetteam", "castiron", "sooty", "sooty", "castiron", "sooty", "sooty", "sooty"], 16, "embers", (0, 1, 3, 5, 7, 8, 9, 10, 11, 12), (0, 3, 5, 7, 9, 11, 12))
        with m.only(0, 1):
            for y in np.arange(4.6, h - 6.8, 1.9):
                m.lathe([x, y, z], [(at(y) - 0.05, -0.15), (at(y) + 0.13, -0.12), (at(y) + 0.13, 0.12), (at(y) - 0.05, 0.15)], "castiron", 14)
            with m.baked():
                for t in np.arange(14) * TURN / 14:
                    m.bolts([[x + q * 1.38 * np.sin(t), h - 0.8, z + q * 1.38 * np.cos(t)]], [np.sin(t), 0, np.cos(t)], 0.11, "castiron")
        out = np.array([np.sin(turn + np.pi), 0, np.cos(turn + np.pi)])
        ladder(m, np.array([x, 3.0, z]) + out * at(3.0), np.array([x, h - 2.4, z]) + out * at(h - 2.4), out)
    y, r = 11.6, 1.85 + (1.85 * 0.72 - 1.85) * 9.6 / 13.8    # a small walk around the tallest
    with m.only(0, 2):
        m.lathe([0, y, -1.2], [(r, -0.2), (r + 1.1, -0.2), (r + 1.1, 0), (r, 0)], ["sooty", "castiron", "walkway"], 14)
    railing(m, circle(r + 1.0, y, 10, at=(0, -1.2)), closed=True, step=3)
    for s, z in ((-1, 0.75), (1, 0.85)):
        with m.only(0, 2):
            m.hose([[s * 2.75, 6.4, z], [s * 1.9, 7.4, z - 0.6], [s * 1.0, 7.8, -0.9]], 0.42, "darkplate", 7)
    return m


def domna_arm():
    """The upper arm: the girder of a crane, with a thick piston below it and a plate in the colour of the side on top."""
    m = Forge(1024, 413)
    m.lighter = True
    drum(m, -1.55, 1.55, 2.25, sides=18)
    girder(m, 1.2, 9.6, (2.9, 3.3), (2.3, 2.5), "plated", "rivetteam", 3)
    m.tube([0, -2.35, 1.6], [0, -1.95, 6.6], 0.62, "darkplate", 12)
    m.tube([0, -1.95, 6.4], [0, -1.50, 10.0], 0.36, "oiled", 9, ends=False)
    with m.only(0, 1):
        for z, y in ((2.2, -2.30), (4.4, -2.12), (6.4, -1.97)):
            m.tube([0, y, z - 0.2], [0, y, z + 0.2], 0.76, "castiron", 12)
    m.box([0, -1.9, 1.7], [1.7, 1.5, 1.3], "castiron", bottom=True, bevel=0.10)
    m.box([0, -1.35, 9.9], [1.4, 0.9, 1.0], "castiron", bottom=True, bevel=0.08)
    for _ in m.both("elbow"):
        with along(m, (1.02, 0, 11.0), "x"):
            round_(m, [0, 0, 0], [(1.72, 0), (1.72, 0.42), (1.45, 0.55), (0.7, 0.55), (0.66, 0.70), (0.02, 0.70)], ["plated", "castiron", "castiron", "gildwork", "gildwork"], 16, None, (0, 1, 3, 5), (0, 1, 5))
        bar(m, [1.0, 0, 8.6], [1.22, 0, 10.9], (0.5, 2.2), (0.42, 3.0), "plated", bevel=0.08)
        with m.only(0, 1):
            m.hose([[1.5, 1.2, 0.8], [1.75, 1.0, 3.0], [1.62, 0.5, 5.5], [1.45, 0.7, 8.0], [1.5, 1.3, 10.4]], 0.17, "sooty", 5)
            m.hose([[1.5, 0.7, 0.9], [1.72, 0.3, 3.4], [1.5, 0.1, 6.4], [1.42, 0.3, 9.0]], 0.12, "gildwork", 5)
    ladder(m, [0.6, 1.72, 2.2], [0.5, 1.35, 9.2], Y, 0.6)
    return m


def domna_hammer():
    """The forearm with the steam hammer: a block of steel of 6 m on two rails and a rod, its face beaten bright."""
    m = Forge(1024, 414)
    m.lighter = True
    drum(m, -0.98, 0.98, 1.62)
    m.box([0, 0, 2.3], [2.6, 2.6, 2.4], "plated", "darkplate", bottom=True, bevel=0.16)
    with along(m, (0, 0, 0), "z"):
        round_(m, [0, 0, 0], [(1.15, 3.4), (1.45, 3.6), (1.45, 4.9), (1.15, 5.1)], ["castiron", "darkplate", "castiron"], 14, "castiron", None, (1, 2))
        m.lathe([0, 0, 0], [(0.78, 5.0), (0.78, 7.2)], "oiled", 12)
    for sx in (-1, 1):
        for sy in (-1, 1):
            with m.same("rail of the hammer"):
                m.tube([sx * 1.55, sy * 1.55, 2.6], [sx * 1.9, sy * 1.9, 7.3], 0.30, "oiled", 7, ends=False)
                with m.only(0, 1):
                    m.tube([sx * 1.55, sy * 1.55, 2.4], [sx * 1.6, sy * 1.6, 3.2], 0.50, "castiron", 8)
    # The head: 6 x 6 m, 5 m long.
    ring = lambda w, z: [[a * w, b * w, z] for a, b in ((-1, -0.78), (-0.78, -1), (0.78, -1), (1, -0.78), (1, 0.78), (0.78, 1), (-0.78, 1), (-1, 0.78))]
    rows = [(2.1, 7.0), (2.75, 7.5), (2.75, 8.35), (2.98, 8.5), (2.98, 9.5), (2.75, 9.65), (2.75, 10.6), (3.0, 10.8), (3.0, 11.7), (2.75, 12.0)]
    names = ["castiron", "darkplate", "castiron", "rivetteam", "castiron", "darkplate", "castiron", "wornsteel", "wornsteel"]
    for a, b, name in zip(rows[:-1], rows[1:], names):
        far = name in ("castiron",) and b is not rows[1]
        with m.only(0, 1 if far else 3):
            p, q = ring(*a), ring(*b)
            m.solid([[p[k], p[(k + 1) % 8], q[(k + 1) % 8], q[k]] for k in range(8)], name)
    m.face(ring(*rows[0])[::-1], "castiron")
    m.face(ring(*rows[-1]), "wornsteel")
    with m.baked():
        for x in (-1.3, 0, 1.3):
            m.gap([[x, -2.5, 12.0], [x, 2.5, 12.0]], Z, 0.16, "gap"), m.gap([[-2.5, x, 12.0], [2.5, x, 12.0]], Z, 0.16, "gap")
        for a in np.linspace(-2.0, 2.0, 5):
            for s in (-1, 1):
                for z in (7.9, 10.1):
                    m.bolts([[a, s * 2.75, z]], [0, s, 0], 0.17, "castiron"), m.bolts([[s * 2.75, a, z]], [s, 0, 0], 0.17, "castiron")
    for _ in m.both("clamp"):
        m.box([2.95, 0, 9.0], [0.5, 2.2, 3.4], "castiron", bottom=True, bevel=0.10)
        with m.only(0, 1):
            m.hose([[1.0, 1.35, 1.2], [1.6, 2.2, 3.0], [1.9, 2.5, 5.2], [1.7, 2.6, 7.6]], 0.20, "sooty", 5)
    m.box([0, 2.95, 9.0], [2.2, 0.5, 3.4], "castiron", bottom=True, bevel=0.10)
    return m


def domna_ladle():
    """The forearm with the ladle: a fork that carries a bowl of glowing slag. It pours over its front."""
    m = Forge(1024, 415)
    m.lighter = True
    drum(m, -0.98, 0.98, 1.62)
    m.box([0, 0, 2.2], [2.8, 2.4, 2.4], "plated", "darkplate", bottom=True, bevel=0.16)
    c = 8.85
    for _ in m.both("fork of the ladle"):
        path = [[0.9, 0, 3.0], [2.6, 0.1, 4.2], [3.55, 0.2, 6.0], [3.62, 0.3, c]]
        for a, b, w in zip(path[:-1], path[1:], (1.5, 1.35, 1.2)):
            bar(m, a, b, (0.75, w), (0.70, w * 0.92), "plated", "rivetteam", bevel=0.08)
        with along(m, (3.1, 0.3, c), "x"):
            round_(m, [0, 0, 0], [(1.05, 0), (1.05, 0.98), (0.55, 1.05), (0.50, 1.22), (0.02, 1.22)], ["castiron", "castiron", "gildwork", "gildwork"], 12, None, (0, 1, 4), (0, 1, 4))
        with m.only(0, 1):
            m.tube([1.0, 1.3, 2.2], [2.9, 1.5, 6.6], 0.26, "darkplate", 8)
            m.tube([2.9, 1.5, 6.6], [3.3, 1.35, 8.2], 0.16, "oiled", 6, ends=False)
    # The bowl.
    bowl = [(0.6, -3.55), (1.7, -3.35), (2.45, -2.5), (2.85, -1.0), (2.95, 0.6), (3.15, 0.75), (3.15, 1.55), (2.72, 1.60), (2.65, 1.05)]
    round_(m, [0, 0, c], bowl, ["scale", "scale", "darkplate", "darkplate", "castiron", "castiron", "scale", "hotseam"], 22, None, (0, 1, 3, 4, 6, 7, 8), (0, 2, 4, 6, 7, 8))
    m.lathe([0, 0, c], [(2.72, 1.08), (1.5, 1.22), (0.02, 1.28)], "slag", 16)
    with m.only(0, 1):
        for y, r in ((-1.6, 2.72), (-0.3, 2.90)):
            m.lathe([0, y, c], [(r - 0.05, -0.18), (r + 0.16, -0.15), (r + 0.16, 0.15), (r - 0.05, 0.18)], "castiron", 20)
        for t in np.arange(9) * TURN / 9 + 0.2:
            with turned(m, t, (0, 0, c)), m.same("crack of the bowl"):
                m.face([[-0.10, -2.4, 2.52], [0.10, -2.4, 2.52], [0.08, -1.0, 2.91], [-0.08, -1.0, 2.91]], "hotseam")
    m.solid([[[-0.95, 1.55, c + 2.7], [0.95, 1.55, c + 2.7], [0.55, 1.75, 12.0], [-0.55, 1.75, 12.0]][::-1], [[-0.95, 0.6, c + 2.8], [0.95, 0.6, c + 2.8], [0.55, 1.35, 12.0], [-0.55, 1.35, 12.0]], [[-0.55, 1.35, 12.0], [0.55, 1.35, 12.0], [0.55, 1.75, 12.0], [-0.55, 1.75, 12.0]],
             [[0.95, 0.6, c + 2.8], [0.95, 1.55, c + 2.7], [0.55, 1.75, 12.0], [0.55, 1.35, 12.0]], [[-0.95, 1.55, c + 2.7], [-0.95, 0.6, c + 2.8], [-0.55, 1.35, 12.0], [-0.55, 1.75, 12.0]]][1:], "castiron")
    m.face([[-0.85, 1.42, c + 2.4], [-0.48, 1.62, 12.0], [0.48, 1.62, 12.0], [0.85, 1.42, c + 2.4]], "slag")
    return m


def domna_thigh():
    """The upper leg: short and thick, under a plate in the colour of the side."""
    m = Forge(512, 416)
    m.lighter = True
    drum(m, -1.75, 1.75, 2.0, sides=16)
    bar(m, [0, -0.1, 1.0], [0, -0.05, 7.6], (3.0, 3.1), (2.3, 2.5), "plated", bevel=0.14)
    bar(m, [0, 1.70, 0.9], [0, 1.62, 4.4], (3.7, 0.42), (3.5, 0.42), "rivetteam", bevel=0.08)
    bar(m, [0, 1.55, 4.6], [0, 1.25, 8.0], (2.9, 0.40), (2.3, 0.40), "plated", bevel=0.08)
    for _ in m.both("side of the thigh"):
        m.tube([1.72, -0.55, 1.6], [1.55, -0.55, 5.4], 0.52, "darkplate", 10)
        m.tube([1.55, -0.55, 5.2], [1.42, -0.35, 8.2], 0.28, "oiled", 7, ends=False)
        with m.only(0, 1):
            for z in (2.0, 5.1):
                m.tube([1.72 - (z - 1.6) * 0.045, -0.55, z - 0.2], [1.72 - (z - 1.6) * 0.045, -0.55, z + 0.2], 0.66, "castiron", 10)
            m.hose([[1.5, 1.2, 1.5], [1.72, 0.7, 3.2], [1.5, 0.55, 5.6], [1.55, 0.6, 7.8]], 0.16, "sooty", 5)
        with along(m, (1.02, 0, 9.0), "x"):
            round_(m, [0, 0, 0], [(1.80, 0), (1.80, 0.48), (1.50, 0.62), (0.75, 0.62), (0.70, 0.80), (0.02, 0.80)], ["plated", "castiron", "castiron", "gildwork", "gildwork"], 14, None, (0, 1, 3, 5), (0, 1, 5))
        bar(m, [1.05, 0, 6.8], [1.25, 0, 8.9], (0.6, 2.2), (0.46, 3.0), "plated", bevel=0.08)
    m.box([0, -1.75, 3.2], [1.6, 0.7, 3.2], "castiron", bottom=True, bevel=0.10)
    return frugal(m)


def domna_shin():
    """The lower leg: a bright piston in a sleeve, with a shield in front."""
    m = Forge(512, 417)
    m.lighter = True
    drum(m, -0.98, 0.98, 1.55, sides=14)
    with along(m, (0, 0, 0), "z"):
        round_(m, [0, 0, 0], [(1.25, 0.8), (1.62, 1.3), (1.62, 5.3), (1.92, 5.45), (1.92, 6.1), (1.55, 6.25), (1.30, 6.2)], ["castiron", "plated", "castiron", "castiron", "castiron", "sooty"], 16, "sooty", (0, 1, 2, 4, 5), (1, 2, 4))
        round_(m, [0, 0, 0], [(1.12, 6.0), (1.12, 8.9), (1.45, 9.0), (1.45, 9.5)], ["oiled", "castiron", "castiron"], 14, "castiron", None, (0, 1, 3))
        with m.only(0, 1):
            for z in (2.2, 3.3, 4.4):
                m.lathe([0, z, 0], [(1.58, -0.14), (1.78, -0.12), (1.78, 0.12), (1.58, 0.14)], "castiron", 16)
    # The shield.
    p = lambda x, y, z: [x, y, z]
    m.solid([[p(-1.35, 1.75, 0.9), p(-1.15, 1.95, 5.9), p(1.15, 1.95, 5.9), p(1.35, 1.75, 0.9)], [p(1.35, 1.75, 0.9), p(1.15, 1.95, 5.9), p(1.75, 1.15, 5.7), p(1.95, 0.95, 1.1)], [p(-1.95, 0.95, 1.1), p(-1.75, 1.15, 5.7), p(-1.15, 1.95, 5.9), p(-1.35, 1.75, 0.9)],
             [p(-1.15, 1.95, 5.9), p(-1.75, 1.15, 5.7), p(1.75, 1.15, 5.7), p(1.15, 1.95, 5.9)], [p(-1.95, 0.95, 1.1), p(-1.35, 1.75, 0.9), p(1.35, 1.75, 0.9), p(1.95, 0.95, 1.1)]], ["bonework", "plated", "plated", "castiron", "castiron"], 0.08)
    for _ in m.both("guide"):
        m.tube([1.62, -0.75, 4.2], [1.32, -0.70, 9.2], 0.22, "oiled", 6, ends=False)
        with m.only(0, 1):
            m.tube([1.66, -0.76, 3.4], [1.58, -0.74, 5.4], 0.40, "castiron", 8)
            m.hose([[1.2, -1.2, 0.8], [1.5, -1.6, 2.6], [1.0, -1.75, 5.0], [0.9, -1.7, 7.4], [0.8, -1.2, 9.0]], 0.15, "sooty", 5)
    drum(m, -1.15, 1.15, 0.95, "castiron", at=(0, 10.0), sides=12)
    return frugal(m)


def domna_foot():
    """A round slab of iron with teeth, that bites into the ground."""
    m = Forge(512, 418)
    m.lighter = True
    round_(m, [0, 0, 0], [(3.25, -2.0), (3.35, -1.75), (3.35, -1.15), (3.0, -0.95), (2.3, -0.80), (1.9, -0.35), (1.7, -0.30)], ["castiron", "darkplate", "castiron", "plated", "castiron", "castiron"], 22, "sooty", (0, 2, 3, 4, 6), (0, 2, 6))
    m.disc([0, -1.99, 0], [0, -1, 0], 3.2, "castiron", 16)
    for t in np.arange(12) * TURN / 12:
        with turned(m, t), m.only(0, 2), m.same("tooth"):
            m.solid([[[-0.42, -2.0, 3.50], [0.42, -2.0, 3.50], [0.34, -1.1, 3.42], [-0.34, -1.1, 3.42]], [[-0.34, -1.1, 3.42], [0.34, -1.1, 3.42], [0.34, -0.85, 2.9], [-0.34, -0.85, 2.9]], [[0.42, -2.0, 3.50], [0.42, -2.0, 3.0], [0.34, -0.85, 2.9], [0.34, -1.1, 3.42]], [[-0.42, -2.0, 3.0], [-0.42, -2.0, 3.50], [-0.34, -1.1, 3.42], [-0.34, -0.85, 2.9]]], "scale")
    for _ in m.both("cheek"):
        with along(m, (1.22, 0, 0), "x"):
            m.lathe([0, 0, 0], [(1.05, 0), (1.05, 0.40), (0.55, 0.46)], ["castiron", "castiron"], 12, cap="gildwork")
        bar(m, [1.42, -1.0, 0], [1.42, 0, 0], (0.46, 2.6), (0.40, 1.9), "castiron", up=Z, bevel=0.06)
    with m.only(0, 1):
        for t in np.arange(4) * TURN / 4 + TURN / 8:
            with turned(m, t), m.same("spring"):
                m.tube([0, -0.9, 2.4], [0, -0.15, 1.5], 0.26, "gildwork", 7)
    return frugal(m)


# ---- The docks ----

def deep_cradle():
    """The dock of Longlight: a round basin of lit water in a white rim, and four thin gantries that bend over it like the ribs of a whale. A crane turns on a mast beside them."""
    m = Forge(1536, 421)
    m.lighter = True
    out = [(15, 10.5), (15, -10.5), (10.5, -15), (-10.5, -15), (-15, -10.5), (-15, 10.5), (-10.5, 15), (10.5, 15)]
    m.slab(out, -1.0, 0.45, "cast", "pavement", inset=0.012, bevel=0.10)
    round_(m, [0, 0.4, 0], [(11.0, 0), (10.8, 0.75), (10.45, 0.85), (9.75, 0.85), (9.55, 0.75), (9.45, 0.18)], ["cast", "cast", "castteam", "cast", "beamline"], 40, None, (0, 1, 3, 5), (0, 1, 3, 5))
    m.lathe([0, 0.58, 0], [(9.5, 0), (5.0, 0.0), (0.02, 0.01)], "basin", 32)
    # Blocks on the rim that hold the hull while it grows.
    for k in range(8):
        with turned(m, (k + 0.5) * TURN / 8), m.same("keel block"):
            m.solid([[[-0.7, 0.6, 9.9], [-0.55, 1.2, 8.7], [-0.55, 1.5, 9.4], [-0.7, 1.2, 10.9]][::-1], [[0.7, 0.6, 9.9], [0.55, 1.2, 8.7], [0.55, 1.5, 9.4], [0.7, 1.2, 10.9]], [[-0.55, 1.2, 8.7], [0.55, 1.2, 8.7], [0.55, 1.5, 9.4], [-0.55, 1.5, 9.4]][::-1], [[-0.7, 1.2, 10.9], [-0.55, 1.5, 9.4], [0.55, 1.5, 9.4], [0.7, 1.2, 10.9]][::-1], [[-0.7, 0.6, 9.9], [0.7, 0.6, 9.9], [0.55, 1.2, 8.7], [-0.55, 1.2, 8.7]][::-1]], ["cast", "cast", "brassy", "castteam", "slate"], 0.05)
    # The gantries.
    spine = [(13.45, 0.4), (14.1, 4.0), (14.25, 8.5), (13.9, 12.5), (12.9, 15.8), (11.4, 18.4), (9.9, 19.8)]
    for side, z in ((1, 8.6), (1, -8.6), (-1, 8.6), (-1, -8.6)):    # the corners stay free for the feet
        with turned(m, side * TURN / 4, (0, 0, z)), m.same("gantry"):
            half = (1.05, 0.85, 0.72, 0.62, 0.54, 0.44, 0.26)
            deep = (2.0, 1.6, 1.35, 1.15, 1.0, 0.8, 0.45)
            rows = []
            for n, (r, y) in enumerate(spine):
                a, b = np.array(spine[max(n - 1, 0)]), np.array(spine[min(n + 1, len(spine) - 1)])
                t = unit([*(b - a), 0])[:2]
                o = np.array([t[1], -t[0]])
                at = lambda x, d: [x, y + o[1] * d, r + o[0] * d]
                w, d_ = half[n], deep[n]
                rows.append([at(-w, -d_ / 2), at(-w * 0.55, d_ / 2), at(w * 0.55, d_ / 2), at(w, -d_ / 2)])
            m.loft(np.array(rows), "cast", crease=30, coarse=((0, 1, 2, 3, 4, 5, 6), range(4)))
            back = [[[-half[n] * 0.5, y + 0.05, r + deep[n] * 0.62 * (1 if y < 9 else 0.75)] for n, (r, y) in enumerate(spine)]]
            with m.only(0, 2):
                for n in range(1, 6):    # a line of light inside, plates in the colour of the side outside
                    p, q = np.array(rows[n]), np.array(rows[n + 1])
                    low0, low1, high0, high1 = p[0], p[3], q[0], q[3]
                    nrm = unit(np.cross(low1 - low0, high0 - low0))
                    nrm = nrm if nrm[2] < 0 or nrm[1] < 0 else -nrm
                    mid = lambda a, b, t: a * (1 - t) + b * t
                    quad = [mid(low0, low1, 0.36), mid(low0, low1, 0.64), mid(high0, high1, 0.64), mid(high0, high1, 0.36)]
                    quad = [v + nrm * 0.10 for v in quad]
                    c = np.cross(quad[1] - quad[0], quad[3] - quad[0])
                    m.face(quad if c @ nrm > 0 else quad[::-1], "beamline")
            for n in (2, 3, 4):
                p, q = np.array(rows[n]), np.array(rows[n + 1])
                quad = [p[1], p[2], q[2], q[1]]
                nrm = unit(np.cross(quad[1] - quad[0], quad[3] - quad[0]))
                nrm = nrm if nrm[2] > 0 else -nrm
                quad = [np.mean(quad, 0) + (v - np.mean(quad, 0)) * [1.35, 0.92, 0.92] + nrm * 0.20 for v in quad]
                low = [v - nrm * 0.3 for v in quad]
                c = np.cross(quad[1] - quad[0], quad[3] - quad[0])
                if c @ nrm < 0:
                    quad, low = quad[::-1], low[::-1]
                m.solid([quad] + [[low[j], low[(j + 1) % 4], quad[(j + 1) % 4], quad[j]] for j in range(4)], "castteam", 0.04)
            # Its foot, with a door, and its lamp.
            r = spine[0][0]
            m.box([0, 1.1, r + 0.05], [3.0, 1.6, 2.7], "cast", taper=(0.78, 0.82), bevel=0.12)
            with m.only(0, 1):
                m.face([[0.4, 0.5, r - 1.34], [-0.4, 0.5, r - 1.34], [-0.4, 1.6, r - 1.14], [0.4, 1.6, r - 1.14]], "cabins")
            r, y = spine[-1]
            m.lathe([0, y - 1.35, r - 0.1], [(0.02, 0), (0.55, 0.45), (0.62, 0.95), (0.40, 1.35)], ["beamline", "beamline", "brassy"], 10)
            ladder(m, [0.75, 1.8, spine[1][0] - 0.2], [0.62, 12.0, spine[3][0] - 0.1], X)
            with m.only(0, 1):
                for s in (-1, 1):
                    m.hose([[s * 0.9, 0.5, spine[0][0] + 0.8], [s * 0.88, 4.0, spine[1][0] + 0.5], [s * 0.75, 8.5, spine[2][0] + 0.4], [s * 0.6, 12.5, spine[3][0] + 0.35], [s * 0.5, 15.8, spine[4][0] + 0.2]], 0.10, "brassy", 4)
    # Between them: pump houses, tanks and the control room with its windows to the basin.
    for k in range(4):
        with turned(m, k * TURN / 4):
            if k in (1, 3):
                with m.same("pump house"):
                    m.box([0, 1.45, 13.4], [6.4, 2.2, 2.3], "cast", bevel=0.10)
                    m.box([0, 2.7, 13.4], [6.9, 0.35, 2.7], "cast", "castteam", bevel=0.06)
                    with frame(m, (0, 0.4, 14.55)):
                        small(m, 0, 1.35, 5.2, 0.65, "cabins")
                    with frame(m, (0, 0.4, 12.25), -X, Y, -Z):
                        small(m, 0, 1.35, 5.2, 0.65, "cabins")
                    for x in (-4.6, 4.6):
                        round_(m, [x, 0.4, 13.4], [(0.95, 0), (0.95, 1.9), (0.7, 2.4), (0.02, 2.6)], ["cast", "castteam", "castteam"], 12, None, (0, 1, 3), (0, 1, 3))
                    with m.only(0, 1):
                        m.hose([[-3.2, 0.9, 12.0], [-3.2, 0.9, 11.4], [-2.6, 1.3, 10.8], [-2.6, 1.0, 9.8]], 0.26, "brassy", 7), m.hose([[3.2, 0.9, 12.0], [3.2, 0.9, 11.4], [2.6, 1.3, 10.8], [2.6, 1.0, 9.8]], 0.26, "brassy", 7)
            else:
                with m.same("quay"):
                    m.box([0, 0.75, 13.45], [9.6, 0.65, 2.7], "cast", "deckgrey", bevel=0.06)
                    railing(m, [[-4.6, 1.05, 12.25], [4.6, 1.05, 12.25]], material="brassy")
                    for x in (-3.4, 3.4):
                        m.lathe([x, 1.0, 13.4], [(0.9, 0), (0.9, 0.55), (0.55, 0.75)], ["cast", "castteam"], 10, cap="brassy")
    m.box([0, 2.3, -13.2], [4.4, 2.6, 2.4], "cast", bevel=0.10)
    m.box([0, 3.75, -13.2], [4.9, 0.35, 2.9], "cast", "castteam", bevel=0.06)
    with frame(m, (0, 1.0, -12.0)):
        small(m, 0, 1.6, 3.8, 1.0, "seaglass")
    # The crane. It turns on a mast over the pump house on the left.
    cx, cz = CRANE_NATO[0], CRANE_NATO[2]
    m.lathe([cx, 0.4, cz], [(1.0, 0), (0.75, 1.2), (0.735, 2.2), (0.65, 8.3), (0.565, 14.4), (0.55, 15.4), (0.95, 16.2), (0.95, 16.7)], ["cast"] * 6 + ["brassy"], 12, cap="darkline")
    m.part = 3
    with frame(m, (cx, 16.75, cz)):
        round_(m, [0, 0, 0], [(0.9, 0), (0.9, 0.7), (1.15, 0.8), (1.15, 2.2), (0.6, 2.7)], ["brassy", "cast", "cast", "castteam"], 12, "castteam", None, (1, 3, 4))
        bar(m, [0, 1.7, -3.2], [0, 1.9, 8.2], (0.9, 1.0), (0.35, 0.45), "cast", "castteam", bevel=0.06)
        m.box([0, 1.4, -3.4], [1.7, 1.6, 1.4], "slate", bottom=True, bevel=0.10)
        with m.only(0, 2):
            m.box([0, 1.35, 6.4], [0.7, 0.5, 0.9], "brassy", bottom=True, bevel=0.04)
            m.tube([0, 1.2, 6.4], [0, -4.4, 6.4], 0.06, "darkline", 4, ends=False)
            m.lathe([0, -5.4, 6.4], [(0.02, 0), (0.4, 0.4), (0.4, 0.9), (0.15, 1.1)], ["beamline", "brassy", "brassy"], 8)
            m.tube([0, 2.7, 0], [0, 4.0, 0], 0.10, "cast", 5, ends=False)
            for z in (-3.2, 7.4):
                m.tube([0, 3.9, 0], [0, 2.1, z], 0.06, "brassy", 4, ends=False)
        with frame(m, (0, 0.8, 1.12)):
            small(m, 0, 0.75, 1.3, 0.6, "cabins", out=0.08)
    m.part = 0
    return m


CRANE_NATO, CRANE_SOVIET = (-13.6, 0, 0.0), (-11.2, 0, -13.2)    # where the cranes turn


def casting_pit():
    """The dock of Domna: a pit of glowing coals with rails across it, brick kilns on two sides and four heavy gantries. A crane turns on one of them."""
    m = Forge(1536, 422)
    m.lighter = True
    # The floor steps back where the six feet stand.
    right = [(12.6, 15), (13.3, 14.3), (13.3, 11.3), (15, 10.7), (15, 4.4), (13.3, 3.8), (13.3, -3.8), (15, -4.4), (15, -10.7), (13.3, -11.3), (13.3, -14.3), (12.6, -15)]
    out = right + [(-x, z) for x, z in right[::-1]]
    m.slab(out, -1.0, 0.5, "brickwork", "ashfloor", inset=0.012, bevel=0.10)
    # The pit: a rim of iron with eight sides.
    eight(m, [(10.2, 0.4), (10.0, 1.15), (9.1, 1.25), (8.9, 0.55)], ["darkplate", "rivetteam", "hotseam"], bevel=0.06)
    eight(m, [(9.0, 0.62), (0.02, 0.66)], "coals")
    for s in (-1, 1):    # rails across it, and a girder that carries the first plates
        with m.same("rail"):
            m.box([s * 3.3, 1.35, 0], [0.75, 0.55, 29.0], "plated", bottom=True, bevel=0.06)
            m.box([s * 3.3, 1.72, 0], [0.34, 0.22, 29.0], "oiled", bevel=0.03)
    with m.only(0, 2):
        for z in np.arange(-8.4, 8.5, 2.8):
            with m.same("sleeper"):
                m.box([0, 1.15, z], [7.6, 0.35, 0.7], "castiron", bottom=True)
    for z in (-13.4, 13.4):    # stops with stripes
        with m.same("stop"):
            m.box([0, 1.9, z], [8.0, 1.3, 0.9], "warning", bottom=True, bevel=0.06)
    # Kilns: low vaults of brick with fire in their mouths.
    for _ in m.both():
        for z in (-7.1, 7.1):
            with m.same("kiln"):
                w, high = 2.6, 4.5
                bow = [(z + w * np.cos(t), 1.7 + (high - 1.7) * np.sin(t)) for t in np.linspace(0, np.pi, 8)]
                bow = [(z + w, 0.5)] + bow + [(z - w, 0.5)]
                m.sheet([[[12.15, y, q] for q, y in bow], [[14.8, y, q] for q, y in bow]][::-1], "brickwork", crease=35, coarse=(range(2), (0, 1, 3, 5, 6, 8, 9)))
                m.face([[12.15, y, q] for q, y in bow], "brickwork"), m.face([[14.8, y, q] for q, y in bow][::-1], "brickwork")
                with frame(m, (12.15, 0, z), Z, Y, -X):
                    pane(m, arched(0, 0.7, 2.6, 2.5, 4), "blaze", "castiron", 0.40, 0.35, last=3)
                with m.only(0, 2):
                    for x in (12.55, 13.5, 14.45):
                        rib = [(z + (q - z) * 1.05, 0.5 + (y - 0.5) * 1.05) for q, y in bow]
                        m.sheet([[[x - 0.22, y, q] for q, y in rib], [[x + 0.22, y, q] for q, y in rib]][::-1], "castiron", crease=35, coarse=(range(2), (0, 1, 3, 5, 6, 8, 9)))
                m.box([13.5, high + 0.10, z], [2.3, 0.5, 2.3], "castiron", "rivetteam", bevel=0.06)
        for z in (-3.75, 3.75):
            with m.same("chimney of the kilns"):
                round_(m, [12.55, 0.4, z], [(0.80, 0), (0.60, 7.3), (0.82, 7.6), (0.82, 8.4), (0.58, 8.4), (0.48, 7.4)], ["brickwork", "castiron", "castiron", "sooty", "sooty"], 10, "embers", None, (0, 1, 3, 5))
    # Four gantries: legs of plates, crossed bars, and heavy heads with hooks over the pit.
    for x, end in ((11.2, 1), (-11.2, 1), (11.2, -1), (-11.2, -1)):    # beside the places of the feet
        with turned(m, 0 if end > 0 else np.pi, (x, 0, 0)), m.same("gantry"):
            c, foot = 13.45, 1.2
            m.box([0, 1.4, c], [3.3, 2.0, 3.0], "brickwork", "castiron", taper=(0.9, 0.9), bevel=0.12)
            corner = lambda a, b, y: np.array([a * np.interp(y, (2, 17), (foot, 1.0)), y, c + b * np.interp(y, (2, 17), (foot, 1.0)) - np.interp(y, (2, 17), (0, 0.3))])
            for a in (-1, 1):
                for b in (-1, 1):
                    bar(m, corner(a, b, 2.2), corner(a, b, 17.0), (0.55, 0.55), (0.48, 0.48), "plated", up=Z, ends=False)
            with m.only(0, 2):
                for y0, y1 in ((2.6, 7.2), (7.8, 12.0), (12.6, 16.6)):
                    for u, v in (((-1, 1), (1, 1)), ((1, -1), (-1, -1)), ((1, 1), (1, -1)), ((-1, -1), (-1, 1))):
                        bar(m, corner(*u, y0), corner(*v, y1), (0.26, 0.26), (0.26, 0.26), "darkplate", up=Z if u[1] == v[1] else X, ends=False)
            for y in (7.5, 12.3):
                m.box([0, y, c - np.interp(y, (2, 17), (0, 0.3))], [2.6 if y < 10 else 2.4, 0.7, 2.6 if y < 10 else 2.4], "rivetteam", bottom=True, bevel=0.06)
            m.box([0, 17.7, c - 0.5], [3.2, 1.5, 3.9], "plated", "rivetteam", bottom=True, bevel=0.12)
            bar(m, [0, 17.9, c - 2.2], [0, 18.6, c - 5.2], (1.7, 1.5), (1.0, 0.9), "plated", "rivetteam", bevel=0.10)
            with m.only(0, 2):
                m.tube([0, 18.2, c - 4.8], [0, 14.6, c - 4.8], 0.10, "castiron", 4, ends=False)
                m.box([0, 14.3, c - 4.8], [0.8, 0.9, 0.5], "castiron", bottom=True, bevel=0.05)
                m.hose([[0, 14.0, c - 4.8], [0, 13.3, c - 5.2], [0, 12.9, c - 4.8], [0, 13.2, c - 4.35]], 0.16, "gildwork", 5)
                m.box([0, 19.0, c + 0.55], [1.5, 1.2, 1.2], "bonework", bevel=0.08)
            with frame(m, (0, 17.0, c - 2.47), -X, Y, -Z):
                small(m, 0, 0.75, 2.6, 0.6, "portholes", "castiron", out=0.06)
            ladder(m, corner(1, 0, 2.4) + [0.2, 0, 0], corner(1, 0, 16.8) + [0.2, 0, 0], X)
            railing(m, [[-1.5, 18.45, c - 2.3], [-1.5, 18.45, c + 1.35], [1.5, 18.45, c + 1.35], [1.5, 18.45, c - 2.3]], step=1.9)
    # Moulds, and a small house for the foreman.
    for x in (6.7, -6.7):    # moulds with bars that cool
        with m.same("moulds"):
            m.box([x, 0.85, 13.4], [4.4, 0.8, 2.4], "castiron", bevel=0.08)
            for k in (-1.5, -0.5, 0.5, 1.5):
                m.box([x + k, 1.27, 13.4], [0.62, 0.14, 1.9], "hotseam")
    m.box([-6.7, 1.9, -13.5], [3.8, 2.8, 2.4], "brickwork", bevel=0.08), m.box([-6.7, 3.45, -13.5], [4.3, 0.4, 2.9], "castiron", "rivetteam", bevel=0.06)
    with frame(m, (-6.7, 0.5, -12.3)):
        small(m, 0, 1.6, 2.9, 0.7, "portholes", "castiron")
    # The crane on the gantry behind on the left.
    m.part = 3
    with frame(m, (CRANE_SOVIET[0], 19.0, CRANE_SOVIET[2])):
        round_(m, [0, 0, 0], [(1.5, -0.6), (1.5, 0.3), (1.1, 0.5)], ["castiron", "gildwork"], 14, "castiron", None, (0, 1))
        m.box([0, 1.5, 0.2], [2.5, 2.1, 3.0], "plated", "rivetteam", bottom=True, bevel=0.10)
        with frame(m, (0, 0.5, 1.72)):
            small(m, 0, 1.2, 2.0, 0.8, "portholes", "castiron")
        for s in (-1, 1):
            bar(m, [s * 0.95, 1.6, 1.0], [s * 0.30, 3.4, 9.4], (0.36, 0.55), (0.28, 0.40), "plated", bevel=0.04)
        with m.only(0, 2):
            for t in np.linspace(0.12, 0.9, 6):
                w = 0.95 - 0.65 * t
                bar(m, [-w, 1.6 + 1.8 * t, 1.0 + 8.4 * t], [w, 1.6 + 1.8 * t, 1.0 + 8.4 * t], (0.22, 0.22), (0.22, 0.22), "castiron", ends=False)
            m.tube([0, 3.2, 9.2], [0, -3.8, 9.2], 0.09, "castiron", 4, ends=False)
            m.box([0, -4.1, 9.2], [0.8, 0.8, 0.5], "warning", bottom=True, bevel=0.05)
            m.hose([[0, -4.4, 9.2], [0, -5.1, 9.6], [0, -5.6, 9.2], [0, -5.2, 8.75]], 0.17, "gildwork", 5)
            m.tube([0, 2.5, -0.8], [0, 4.6, -1.2], 0.14, "castiron", 5), m.tube([0, 4.5, -1.2], [0, 3.4, 9.0], 0.07, "castiron", 4, ends=False)
        m.box([0, 1.3, -2.4], [2.9, 2.0, 1.7], "darkplate", bottom=True, bevel=0.12)
    m.part = 0
    return m


for _make in (longlight_body, longlight_lantern, longlight_ring, longlight_bay, longlight_thigh, longlight_shin, longlight_foot, domna_body, domna_stack, domna_arm, domna_hammer, domna_ladle, domna_thigh, domna_shin, domna_foot):
    _make.ground = False    # its lowest point is not the ground
MODELS = {_make.__name__.replace("_", "-"): (_make, "units", SCALE) for _make in (longlight_body, longlight_lantern, longlight_ring, longlight_bay, longlight_thigh, longlight_shin, longlight_foot,
                                                                              domna_body, domna_stack, domna_arm, domna_hammer, domna_ladle, domna_thigh, domna_shin, domna_foot)}
MODELS |= {"deep-cradle": (deep_cradle, "buildings", SCALE), "casting-pit": (casting_pit, "buildings", SCALE)}
