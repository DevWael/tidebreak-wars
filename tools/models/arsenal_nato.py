"""The big arsenal of NATO and its partners: eight buildings that defend a base, three for all and one for each country."""
import sys
from contextlib import contextmanager
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
import model_parts as parts  # noqa: E402
from make_models import lattice, lines, noise, smooth, turn, unit  # noqa: E402
from national import ball, insulator, torus  # noqa: E402
from model_parts import ring  # noqa: E402
from shapes import Fine, Finish  # noqa: E402


# ---- Paint that only these buildings need ----

def optic(s):
    """The great lens: rings of cut glass, nearly white in the middle and deep blue at the rim."""
    far = np.hypot(s.P[..., 0], s.P[..., 1] - 9.3) / 1.5
    cut = 0.5 + 0.5 * np.cos(far * 1.5 / 0.21 * 2 * np.pi)
    core = smooth(0.80, 0.10, far)
    colour = np.array([0.13, 0.46, 0.88]) * (0.62 + 0.5 * cut)[..., None] * (1 - core[..., None]) + np.array([0.72, 0.93, 1.0]) * core[..., None]
    return colour, 0.08, 0.2, 0.24 + 0.42 * core + 0.14 * cut, 0.02 * cut


def prism(s):
    """Cut glass that glows blue-white, brighter towards its edges."""
    edge = smooth(0.10, 0.0, s.edge)
    return np.array([0.16, 0.52, 0.95]) * (0.62 + 0.4 * noise(s.P, 0.5, 21))[..., None] * (1 - 0.6 * edge[..., None]) + np.array([0.75, 0.93, 1.0]) * 0.6 * edge[..., None], 0.1, 0.1, 0.26 + 0.30 * edge, 0


def field(s):
    """The half ball of the shield: a web of light over a blue depth. a goes around."""
    turnv, up = np.arctan2(s.P[..., 0], s.P[..., 2]) / np.pi * 9, s.b / 0.34
    web = np.maximum(1 - smooth(0.05, 0.13, np.abs((turnv + up * 0.5) % 1 - 0.5)), 1 - smooth(0.05, 0.13, np.abs((turnv - up * 0.5) % 1 - 0.5)))
    colour = np.array([0.10, 0.42, 0.85]) * (0.75 + 0.5 * noise(s.P, 0.9, 22))[..., None] * (1 - web[..., None]) + np.array([0.75, 0.95, 1.0]) * web[..., None]
    return colour, 0.15, 0.1, 0.26 + 0.40 * web, 0.01 * web


def cell(s):
    """One cell of the array: blue light behind six fins that meet in the middle."""
    x, y = s.a, s.b - s.high / 2
    far, way = np.hypot(x, y), np.arctan2(y, x)
    fin = smooth(0.035, 0.018, np.abs(np.sin(3 * way)) * far / 3) * (far > 0.10)
    core = smooth(0.17, 0.08, far)
    light = (0.55 + 0.45 * np.cos(far / 0.13 * 2 * np.pi)) * (1 - fin)
    colour = np.array([0.06, 0.30, 0.72]) * (0.35 + 0.75 * light)[..., None] * (1 - core[..., None]) + np.array([0.7, 0.93, 1.0]) * core[..., None]
    return colour, 0.25, 0.3, 0.10 + 0.24 * light + 0.40 * core, 0.01 * fin


def salt(s, light=(0.97, 0.42, 0.24), dark=(0.86, 0.22, 0.07)):
    """Rock salt: pink and orange in uneven bands, cloudy, with a warm light inside that is strongest near its root."""
    along = s.b / max(s.high, 0.1)
    band = noise(np.stack([s.b * 0.8 + 0.25 * s.a, s.b * 0 + 7, s.b * 0], -1) + s.P * 0.12, 0.8, 23)
    cloud = noise(s.P, 0.55, 24, 4)
    deep = smooth(0.32, 0.68, 0.6 * band + 0.4 * cloud)
    colour = np.array(light) * (1 - deep[..., None]) + np.array(dark) * deep[..., None]
    vein = 1 - smooth(0.006, 0.03, np.abs(noise(s.P * [1, 0.6, 1], 0.9, 26, 3) - 0.5))
    edge = smooth(0.09, 0.0, s.edge)
    # Each face catches the light in its own way.
    face = 0.62 + 0.38 * abs(float(np.mean(s.N[0])) * 0.8 + float(np.mean(s.N[2])) * 0.6) + 0.12 * float(np.mean(s.N[2]))
    colour = colour * ((0.72 + 0.35 * cloud) * face * (1.08 - 0.40 * along))[..., None]
    white = np.clip(0.55 * edge + 0.25 * vein, 0, 1)[..., None]
    return colour * (1 - white) + np.array([1.0, 0.72, 0.52]) * white, 0.22, 0.0, 0.13 + 0.20 * (1 - along) * (0.5 + cloud) + 0.10 * edge, 0.02 * vein + 0.01 * cloud


def rose(s):
    return salt(s, (0.98, 0.44, 0.42), (0.90, 0.25, 0.27))


def brine(s):
    """Salt water in the basin, lit from the crystals."""
    wave = noise(s.P, 0.5, 27)
    return np.array([0.55, 0.20, 0.13]) * (0.5 + 0.9 * wave)[..., None], 0.12, 0.0, 0.16, 0.02 * wave


def carved(s):
    """Sandstone with a frieze of cut flowers."""
    colour, rough, metal, glow, height = Finish.stone(s)
    x, y = (s.a / 0.62 + 0.5) % 1 - 0.5, (s.b - s.high / 2) / 0.62
    far = np.hypot(x, y)
    petal = far - 0.23 - 0.12 * np.abs(np.cos(3 * np.arctan2(y, x)))    # six round petals around a dot
    cut = smooth(0.030, 0.012, np.abs(petal)) + smooth(0.030, 0.012, np.abs(petal + 0.10)) + (far < 0.07)
    cut = np.clip(cut, 0, 1) * (s.high > 0.62) + smooth(0.030, 0.012, np.abs(np.abs(s.b - s.high / 2) - 0.36)) * (s.high > 0.8)
    plain = np.array([0.66, 0.50, 0.34]) * (0.80 + 0.35 * noise(s.P, 0.5, 28))[..., None]
    return plain * (1 - 0.55 * np.clip(cut, 0, 1))[..., None], 0.95, 0.0, 0, -0.05 * cut + 0.01 * noise(s.P, 0.2, 29)


def planks(s, base=(0.40, 0.265, 0.155), wide=0.23):
    """Upright boards, weathered, each a little different."""
    board = np.floor(s.a / wide)
    tone = 0.72 + 0.50 * lattice(np.stack([board, board * 0 + round(s.wide * 7), board * 0], -1), 31)
    grain = noise(np.stack([s.a, s.b * 0.07, board * 3.1], -1), 0.055, 32)
    gap = lines(s.a, wide, 0.030)
    grey = smooth(0.45, 0.75, noise(s.P * [1, 0.4, 1], 0.9, 33))[..., None] * 0.35
    colour = np.array(base) * (tone * (0.66 + 0.6 * grain))[..., None]
    colour = colour * (1 - grey) + np.array([0.33, 0.29, 0.25]) * grey
    nail = (np.abs((s.b % 1.4) - 0.7) < 0.014) * (np.abs(((s.a / wide) % 1) - 0.5) < 0.09)
    return colour * (1 - 0.75 * gap - 0.5 * nail)[..., None], 0.92, 0.0, 0, -0.025 * gap + 0.006 * grain


def timber(s):
    """Squared beams of old oak."""
    grain = noise(np.stack([s.a * 1.0, s.b * 1.0, s.P[..., 1] * 0.2], -1), 0.09, 34)
    colour = np.array([0.34, 0.215, 0.12]) * (0.55 + 0.85 * grain)[..., None]
    return colour * (1 - 0.3 * smooth(0.03, 0.0, s.edge))[..., None], 0.92, 0.0, 0, 0.008 * grain


def shingle(s, base=(0.30, 0.225, 0.165)):
    """Rows of split wood on a roof."""
    row = np.floor(s.b / 0.26)
    a = s.a / 0.19 + (row % 2) * 0.5
    tone = 0.70 + 0.55 * lattice(np.stack([np.floor(a), row, row * 0 + 5], -1), 35)
    low = (s.b / 0.26) % 1
    gap = np.maximum(smooth(0.06, 0.02, np.abs(a % 1 - 0.5) * -1 + 0.5), smooth(0.14, 0.0, low))
    return np.array(base) * (tone * (0.85 + 0.3 * noise(s.P, 0.4, 36)))[..., None] * (1 - 0.6 * gap)[..., None], 0.93, 0.0, 0, 0.03 * (1 - low) - 0.02 * gap


def shingle_team(s):
    colour, rough, metal, glow, height = shingle(s, (0.88, 0.88, 0.88))
    return np.clip(colour * 1.02, 0, 0.9), rough, metal, glow, height


def cloth_team(s):
    """Sailcloth, dyed, with seams across it."""
    fold = noise(s.P, 0.5, 37)
    seam = lines(s.b, 0.62, 0.02)
    return np.array([1.0, 1.0, 1.0]) * (0.84 + 0.20 * fold)[..., None] * (1 - 0.3 * seam)[..., None], 0.95, 0.0, 0, 0.02 * fold


def rust_wire(s):
    """Steel cable on a drum: its turns lie side by side along a."""
    wire = np.sqrt(np.clip(1 - ((s.b / 0.13) % 1 * 2 - 1) ** 2, 0, 1))
    return np.array([0.36, 0.34, 0.31]) * (0.25 + 0.85 * wire)[..., None] * (0.8 + 0.4 * noise(s.P, 0.5, 38))[..., None], 0.5, 0.5, 0, 0.04 * wire


for paint in (optic, prism, field, cell, salt, rose, brine, carved, planks, timber, shingle, shingle_team, cloth_team, rust_wire):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Shapes that several of them have ----

@contextmanager
def at(m, x=0.0, y=0.0, z=0.0, angle=0.0, tilt=0.0, roll=0.0):
    """What is made inside stands here: rolled around z, then leaning forward by tilt, then turned by angle. Places may lie inside each other."""
    before = m.at, m.way
    c, s, p, q = np.cos(tilt), np.sin(tilt), np.cos(roll), np.sin(roll)
    m.at = m.way @ np.array([x, y, z], float) + m.at
    m.way = m.way @ turn(angle) @ np.array([[1, 0, 0], [0, c, -s], [0, s, c]]) @ np.array([[p, -q, 0], [q, p, 0], [0, 0, 1]])
    yield m
    m.at, m.way = before


def around(m, count, start=0.0):
    """Runs its inside count times, each time turned a little further around y."""
    for n in range(count):
        with at(m, angle=start + n * 2 * np.pi / count):
            yield n


def bent(m, points, side, wide, deep, material, crease=30, coarse=None, ends=True):
    """A bar with a square section along a bent path. wide: its width along side, deep: across it. Both may be lists, one for each point."""
    points, side = np.asarray(points, float), unit(side)
    wide, deep = np.broadcast_to(wide, len(points)), np.broadcast_to(deep, len(points))
    rows = []
    for n, p in enumerate(points):
        way = unit(points[min(n + 1, len(points) - 1)] - points[max(n - 1, 0)])
        u = unit(side - way * (side @ way))
        v = np.cross(way, u)
        rows.append([p + u * a * wide[n] / 2 + v * b * deep[n] / 2 for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))])
    keep = coarse or sorted({*range(0, len(points), 2), len(points) - 1})
    m.sheet(rows, material, True, crease, coarse=(keep, range(5)))
    if ends:
        m.face(rows[-1], material)
        m.face(rows[0][::-1], material)


def soft(points, count):
    """More points on a smooth line through these ones."""
    p = np.asarray(points, float)
    p = np.concatenate([2 * p[:1] - p[1:2], p, 2 * p[-1:] - p[-2:-1]])
    made = []
    for t in np.linspace(0, len(p) - 3, count):
        n = min(int(t), len(p) - 4)
        u, (a, b, c, d) = t - n, p[n:n + 4]
        made.append(0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(made)


def crystal(m, radius, high, tip, material, sides=6, foot=0.8, seed=0, lean=0.0):
    """A crystal that stands on y = 0: uneven sides, a point that is cut on a slant."""
    r = np.random.default_rng(seed)
    angles = np.linspace(0, 2 * np.pi, sides, endpoint=False) + r.uniform(-0.16, 0.16, sides)
    far = r.uniform(0.86, 1.10, sides)
    level = lambda k, y, slant: [[np.sin(a) * radius * f * k, y + slant * np.cos(a - 0.7) * radius, np.cos(a) * radius * f * k] for a, f in zip(angles, far)]
    low, high_ring = level(foot, 0, 0), level(1.0, high - tip, 0.45)
    top = [lean * radius, high, 0.25 * radius]
    for n in range(sides):
        k = (n + 1) % sides
        m.face([low[n], low[k], high_ring[k], high_ring[n]], material)
        m.face([high_ring[n], high_ring[k], top], material)


def orb(m, x, y, z, radius, material):
    """A ball that is still round from far away."""
    for first, last, sides, steps in ((0, 1, 16, 9), (2, 2, 14, 6), (3, 3, 12, 5)):
        with m.only(first, last):
            m.lathe([x, y, z], [(radius * np.cos(t), radius * np.sin(t)) for t in np.linspace(-np.pi / 2, np.pi / 2, steps)], material, sides)


def lampposts(m, spots, y, name, material="white_lamp"):
    for x, z in spots:
        with m.only(0, 1), m.same(name):
            m.lathe([x, y, z], [(0.10, 0), (0.08, 0.32), (0.14, 0.36), (0.12, 0.56)], ["gun", "gun", material], 8, cap="gun")


def bolts(m, count, radius, y, name, size=0.06, start=0.0):
    for x, z in ring(count, radius, start):
        with m.only(0), m.same(name):
            m.lathe([x, y, z], [(size, 0), (size * 0.8, size)], "gun", 6, cap="gun")


# ---- For all of NATO ----

def lens_tower():
    """A slender white tower. A great lens stands in a ring on top of it, with prisms like the points of a crown. The head turns."""
    m = Fine(1024, 31)
    m.slab(ring(8, 3.2, np.pi / 8), 0, 0.4, "concrete", bevel=0.05)
    m.lathe([0, 0, 0], [(2.05, 0.4), (2.05, 0.78), (1.88, 0.86)], ["gun", "team"], 24)
    shaft = [(1.88, 0.86), (1.42, 1.25), (1.12, 1.9), (0.88, 2.9), (0.76, 4.2), (0.72, 5.3)]
    m.lathe([0, 0, 0], shaft, "enamel", 24)
    m.lathe([0, 0, 0], [(0.72, 5.3), (0.72, 5.85)], "team", 24)
    m.lathe([0, 0, 0], [(0.72, 5.85), (1.00, 6.15), (1.75, 6.5), (1.95, 6.6), (1.95, 6.85), (1.88, 6.92)], ["enamel", "enamel", "team", "team", "team"], 24, cap="antiskid")
    wide = lambda y: np.interp(y, [p[1] for p in shaft], [p[0] for p in shaft])
    for n in around(m, 4, np.pi / 4):
        with m.same("buttress"):
            bent(m, [[0, 0.4, 2.40], [0, 1.3, 1.90], [0, 2.4, 1.32], [0, 4.3, 0.80]], [1, 0, 0], [0.34, 0.30, 0.24, 0.16], [0.75, 0.62, 0.48, 0.20], "pale")
            with m.only(0, 2):
                m.box([0, 0.5, 2.40], [0.6, 0.22, 0.85], "gun", bevel=0.03)
    for n in around(m, 4):
        with m.same("light line"), m.only(0, 2):
            # Light runs up the shaft to the lens.
            heights = np.linspace(2.3, 5.15, 5)
            for x, out, paint in ((0.13, 0.015, "gun"), (0.065, 0.035, "blue_glow")):
                m.sheet([[[-x, y, wide(y) + out], [x, y, wide(y) + out]] for y in heights], paint, coarse=(range(5), range(2)))
    with m.only(0, 2):
        m.box([0, 1.15, 1.95], [0.95, 1.5, 1.0], "enamel", "team", bevel=0.05, taper=(0.9, 0.75), shift=(0, -0.1))
        m.box([0, 1.02, 2.43], [0.56, 1.05, 0.10], "gun", bevel=0.02, shift=(0, -0.06))
        m.box([0, 0.48, 2.68], [0.8, 0.16, 0.4], "hazard")
    # Condensers on the pad, with cables to the foot.
    for n in around(m, 3, np.pi / 2):
        with m.same("condenser"), m.only(0, 2):
            for x in (-0.36, 0.36):
                m.lathe([x, 0.4, 2.62], [(0.26, 0), (0.26, 0.14), (0.22, 0.17), (0.22, 0.72), (0.26, 0.75), (0.26, 0.90), (0.12, 0.98)], ["gun", "gun", "coil", "gun", "team", "team"], 10, cap="gun")
            with m.only(0, 1):
                m.tube([-0.36, 1.41, 2.62], [0.36, 1.41, 2.62], 0.045, "copper", 6)
                m.hose([[0, 1.41, 2.62], [0, 1.50, 2.35], [0, 1.35, 1.95], [0, 1.15, 1.55]], 0.06, "rubber", 6)
    parts.ladder(m, [0, 0.4, -2.2], [0, 6.6, -1.98], 0.42)
    with m.only(0):
        for y in np.linspace(2.4, 5.8, 5):
            z = -2.2 + 0.22 * (y - 0.9) / 5.7
            m.beam([0, y, z], [0, y, -wide(min(y, 5.3)) + 0.03], 0.04, "gun")
        for h in (0.42, 0.80):
            parts.handrail(m, [[x, 6.92, z] for x, z in ring(20, 1.82) + ring(20, 1.82)[:1]], h, 0.02, "gallery" + str(h), h > 0.5)
    lampposts(m, ring(4, 2.75, np.pi / 8 + 0.1), 0.4, "pad lamp")
    # The head.
    m.part = 1
    m.lathe([0, 6.92, 0], [(1.32, 0), (1.32, 0.10), (1.40, 0.12), (1.40, 0.24), (1.25, 0.28), (1.10, 0.45)], ["gun", "gun", "blue_glow", "gun", "enamel"], 24, cap="gun")
    y = 9.3
    under = [[np.cos(t) * 2.05, y + np.sin(t) * 2.05, 0] for t in np.linspace(np.pi, 2 * np.pi, 17)]
    bent(m, under, [0, 0, 1], [0.55 + 0.35 * np.sin(t) for t in np.linspace(0, np.pi, 17)], 0.24, "enamel", coarse=range(0, 17, 4))
    with m.only(0, 2):
        for x in (-0.55, 0.55):
            with m.same("knee"):
                m.box([x, 7.45, 0], [0.30, 0.55, 1.0], "shadow", bevel=0.04, taper=(1, 0.7))
        for side in (-1, 1):
            with m.same("trunnion" + str(side)):
                m.tube([side * 1.72, y, 0], [side * 2.35, y, 0], 0.30, "gun", 12)
                m.disc([side * 2.36, y, 0], [side, 0, 0], 0.2, "yellow", 10)
    with at(m, 0, y, 0, 0, np.pi / 2):
        for first, last, sides in ((0, 0, 40), (1, 1, 28), (2, 3, 24)):
            with m.only(first, last), m.same("rim"):
                m.lathe([0, 0, 0], [(1.48, -0.24), (1.62, -0.30), (1.82, -0.24), (1.82, 0.24), (1.62, 0.30), (1.48, 0.24)], ["gun", "enamel", "team", "enamel", "gun"], sides)
            with m.only(first, last), m.same("glass"):
                bulge = [(1.50, 0.02), (1.36, 0.16), (1.05, 0.34), (0.60, 0.48), (0, 0.55)] if last < 2 else [(1.50, 0.02), (1.0, 0.36), (0, 0.55)]
                m.lathe([0, 0, 0], [(r, -h) for r, h in bulge[::-1]], "optic", sides)
                m.lathe([0, 0, 0], bulge, "optic", sides)
        for t in range(12):
            with m.only(0), m.same("rim clamp"), at(m, angle=t * np.pi / 6 + 0.13):
                m.box([0, 0, 1.72], [0.16, 0.66, 0.16], "gun", bottom=True, bevel=0.02)
    for t in np.radians([12, 43, 74, 106, 137, 168]):
        with at(m, 0, y, 0, roll=t - np.pi / 2), m.same("crown prism"):
            with m.only(0, 2):
                m.box([0, 1.90, 0], [0.34, 0.24, 0.34], "gun", bevel=0.03, taper=(0.7, 0.7))
            foot, belly, tip = [[0, 1.98, 0]], [[a * 0.25, 2.36, b * 0.25] for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0))], [0, 3.05, 0]
            for n in range(4):
                a, b = belly[n], belly[(n + 1) % 4]
                m.face([a, b, tip], "prism")
                m.face([b, a, foot[0]], "prism")
    # Behind the lens the lamp that shines through it.
    m.box([0, 7.72, -1.05], [0.42, 0.34, 1.7], "shadow", bottom=True, bevel=0.04)
    bent(m, [[0, 7.7, -1.75], [0, 8.4, -1.95], [0, 9.1, -1.75]], [1, 0, 0], 0.36, [0.4, 0.3, 0.3], "enamel")
    with at(m, 0, y, -1.95, 0, np.pi / 2):
        m.lathe([0, 0, 0], [(0.30, -0.25), (0.48, 0), (0.48, 0.55), (0.34, 0.80)], ["gun", "enamel", "team"], 14, cap="white_lamp")
        m.disc([0, -0.25, 0], [0, -1, 0], 0.3, "grille", 14)
    m.part = 0
    return m


def shield_dome():
    """A half ball of light in a ring of white fins that lean over it like a turbine. A crown on a spindle turns above it."""
    m = Fine(1024, 32)
    m.slab(ring(8, 4.28, np.pi / 8), 0, 0.4, "concrete", bevel=0.06)
    m.lathe([0, 0.4, 0], [(3.55, 0), (3.5, 0.42), (3.42, 0.46), (3.42, 0.62), (3.5, 0.66), (3.4, 0.95), (2.75, 1.25), (2.2, 1.3), (2.1, 1.12)], ["enamel", "gun", "blue_glow", "gun", "enamel", "team", "enamel", "gun"], 32)
    m.lathe([0, 1.5, 0], [(2.12, 0.0), (1.9, 0.05)], "gun", 24)
    for first, last, steps, sides in ((0, 0, 9, 32), (1, 2, 6, 24), (3, 3, 4, 16)):
        with m.only(first, last), m.same("half ball"):
            m.lathe([0, 1.5, 0], [(1.9 * np.cos(t), 1.9 * np.sin(t)) for t in np.linspace(0, np.pi / 2, steps)], "field", sides)
    for n in around(m, 8, np.pi / 8):
        path = [[0.55 * (y - 1.2) / 4.4 * 1.5, y, r] for y, r in ((1.2, 2.95), (2.0, 3.30), (3.0, 3.42), (4.0, 3.22), (4.9, 2.78), (5.65, 2.15))]
        with m.same("fin"):
            bent(m, soft(path, 12), [1, 0, -0.25], soft([0.26, 0.26, 0.24, 0.22, 0.18, 0.10], 12), soft([1.05, 1.0, 0.92, 0.80, 0.62, 0.25], 12), "enamel", coarse=(0, 4, 8, 11))
            with m.only(0, 2):
                # Its inner edge glows, and its back is painted.
                shift = lambda d: [[p[0], p[1], p[2] + d * k] for p, k in zip(path, (1.05, 1.0, 0.92, 0.80, 0.62, 0.25))]
                bent(m, shift(-0.53)[1:5], [1, 0, -0.25], 0.10, 0.08, "blue_glow", coarse=(0, 1, 2, 3))
                bent(m, shift(0.52)[2:5], [1, 0, -0.25], [0.30, 0.28, 0.24], 0.14, "team", coarse=(0, 1, 2))
                m.box([0, 1.45, 2.98], [0.62, 0.5, 1.25], "shadow", bevel=0.05, taper=(0.8, 0.85))
    for n in around(m, 8):
        with m.same("vent"), m.only(0, 1):
            m.box([0, 0.65, 3.50], [1.1, 0.34, 0.12], "grille", bottom=True)
    # Boxes with the machines on the four slanting corners, each with a pipe to the drum.
    for n in around(m, 4, np.pi / 4):
        with m.same("machine"), m.only(0, 2):
            m.box([0, 0.72, 3.68], [1.5, 0.64, 0.5], "pale", bevel=0.04)
            m.box([0, 1.08, 3.66], [1.2, 0.10, 0.34], "team", bevel=0.02)
            with m.only(0, 1):
                for x in (-0.5, 0.5):
                    m.hose([[x, 0.95, 3.6], [x, 1.25, 3.55], [x, 1.42, 3.3], [x, 1.45, 3.0]], 0.07, "copper", 6)
    with m.only(0, 2):
        m.box([0, 0.86, 3.55], [1.15, 0.92, 0.55], "enamel", "team", bevel=0.05, taper=(0.92, 0.8))
        m.box([0, 0.80, 3.80], [0.62, 0.74, 0.08], "gun", bevel=0.02)
    lampposts(m, ring(8, 3.82, 0.24), 0.4, "pad lamp")
    # The spindle and the crown.
    with m.only(0, 2):
        m.lathe([0, 3.25, 0], [(0.62, 0), (0.55, 0.22), (0.24, 0.40), (0.20, 1.6)], ["gun", "pale", "steel"], 14)
    with m.only(3):
        m.tube([0, 3.3, 0], [0, 5.0, 0], 0.25, "steel", 4, False, ends=False)
    m.part = 3
    y = 5.35
    m.lathe([0, y, 0], [(0.24, -0.55), (0.52, -0.40), (0.52, 0.30), (0.30, 0.55), (0.18, 0.75)], ["gun", "enamel", "team", "gun"], 14)
    torus(m, 0, y, 0, 1.45, 0.17, "enamel", "crown", 32, 8, 1.3)
    with m.only(0, 2):
        m.lathe([0, y, 0], [(1.60, -0.10), (1.66, -0.07), (1.66, 0.07), (1.60, 0.10)], ["gun", "blue_glow", "gun"], 28)
    for n in around(m, 3):
        with m.same("spoke"):
            bent(m, [[0, y, 0.4], [0, y + 0.06, 0.9], [0, y, 1.4]], [1, 0, 0], [0.34, 0.2, 0.3], [0.30, 0.18, 0.2], "pale", coarse=(0, 2), ends=False)
    for n in around(m, 6, np.pi / 6):
        with m.same("point of the crown"):
            bent(m, [[0, y + 0.1, 1.45], [0, y + 0.75, 1.68], [0, y + 1.30, 1.50]], [1, 0, 0], [0.34, 0.24, 0.10], [0.22, 0.18, 0.08], "team")
            with m.only(0, 2):
                ball(m, 0, y + 1.42, 1.47, 0.13, "blue_glow", 8)
    with m.only(0, 2):
        m.tube([0, y + 0.7, 0], [0, y + 1.75, 0], 0.09, "steel", 8, thin=0.05, ends=False)
    with m.only(3):
        m.tube([0, y + 0.7, 0], [0, y + 1.8, 0], 0.12, "steel", 4, False)
    orb(m, 0, y + 1.98, 0, 0.30, "blue_glow")
    m.part = 0
    return m


def harpoon_pier():
    """A steel platform on four legs in deep water. A launcher throws a barbed harpoon on a cable that it can wind in again."""
    m = Fine(1024, 33)
    e, c = 4.8, 3.7
    deck = [(-c, e), (c, e), (e, c), (e, -c), (c, -e), (-c, -e), (-e, -c), (-e, c)]
    m.slab(deck, 1.08, 1.6, "enamel", "antiskid", bevel=0.05, bottom=True)
    with m.only(0, 2):
        for k in (-2.6, 2.6):
            m.box([k, 0.82, 0], [0.35, 0.52, 9.0], "gun", bottom=True)
            m.box([0, 0.78, k], [9.0, 0.45, 0.35], "gun", bottom=True)
    # A broad painted ring on the deck, which shows the side from above.
    m.lathe([0, 1.6, 0], [(3.45, 0), (3.45, 0.025), (2.55, 0.025)], ["team"], 32)
    with m.only(0, 2):
        for x, z, w, d in ((0, e - 0.12, 7.2, 0.22), (0, 0.12 - e, 7.2, 0.22), (e - 0.12, 0, 0.22, 7.2), (0.12 - e, 0, 0.22, 7.2)):
            m.box([x, 1.66, z], [w, 0.14, d], "hazard")
    for n in around(m, 4, np.pi / 4):
        with m.same("leg"):
            m.tube([0, -4.0, 5.25], [0, 2.4, 5.25], 0.40, "steel", 14, ends=False)
            m.tube([0, 2.4, 5.25], [0, 3.7, 5.25], 0.40, "yellow", 14, ends=False)
            with m.only(0, 1):
                for x in (-0.36, 0.36):
                    m.box([x, 0.9, 5.25], [0.16, 5.2, 0.14], "gun")
            with m.only(0, 3):
                m.lathe([0, 1.6, 5.25], [(0.66, 0), (0.66, 0.16), (0.56, 0.20), (0.56, 0.78), (0.44, 0.88)], ["gun", "gun", "yellow", "yellow"], 14)
                m.lathe([0, 3.7, 5.25], [(0.44, -0.12), (0.44, 0.06), (0.2, 0.16)], "yellow", 14, cap="lamp")
                with m.only(0, 2):
                    m.lathe([0, 0.55, 5.25], [(0.42, -0.2), (0.62, 0.3), (0.62, 0.55)], "gun", 14)
            with m.only(0):
                for y in np.linspace(-0.9, 0.3, 4):
                    m.lathe([0, y, 5.25], [(0.40, 0), (0.44, 0.03), (0.44, 0.10), (0.40, 0.13)], "rust", 12)
    for n in around(m, 4):
        with m.same("brace"):
            m.beam([-3.7, 0.7, 3.7], [3.7, -3.2, 3.7], 0.20, "steel")
            with m.only(0, 2):
                m.beam([3.7, 0.7, 3.7], [-3.7, -3.2, 3.7], 0.20, "steel")
        # Buoys hang along the edge, a float ring between them.
        with m.same("buoys"), m.only(0, 2):
            for x in (-2.3, 2.3):
                ball(m, x, 0.62, 4.62, 0.36, "yellow", 12)
                with m.only(0, 1):
                    m.lathe([x, 0.62, 4.62], [(0.37, -0.06), (0.385, 0), (0.37, 0.06)], "dark", 12)
                    m.tube([x, 0.9, 4.62], [x, 1.25, 4.84], 0.03, "gun", 5, ends=False)
    for n in around(m, 4):
        if n != 0:
            parts.handrail(m, [[x, 1.6, 4.55] for x in np.linspace(-3.3, 3.3, 6)], 0.85, 0.028, "deck rail", material="yellow")
            parts.handrail(m, [[x, 1.6, 4.55] for x in np.linspace(-3.3, 3.3, 6)], 0.45, 0.022, "deck rail low", False, "yellow")
    parts.ladder(m, [0, -1.6, 4.92], [0, 2.4, 4.92], 0.5, name="sea ladder")
    # The cabin of the crew.
    with at(m, 3.05, 1.6, -3.05, np.pi / 4):
        m.box([0, 0.78, 0], [2.0, 1.56, 1.6], "enamel", bevel=0.05)
        m.box([0, 1.66, 0], [2.25, 0.20, 1.85], "team", bevel=0.04, bottom=True)
        with m.only(0, 2):
            m.box([0.25, 1.05, 0.82], [1.2, 0.5, 0.06], "glass", bottom=True)
            m.box([-0.68, 0.68, 0.82], [0.48, 1.2, 0.06], "gun", bevel=0.02)
            for x in (-1.02, 1.02):
                m.box([x, 1.05, 0.1], [0.06, 0.5, 0.9], "glass", bottom=True)
        with m.only(0, 1):
            m.lathe([0.5, 1.76, -0.3], [(0.10, 0), (0.10, 0.15), (0.28, 0.2), (0.28, 0.45), (0, 0.62)], ["gun", "gun", "enamel", "enamel"], 12)
        parts.aerial(m, -0.8, 1.76, -0.6, 1.3)
    # A small crane that lifts new harpoons out of a boat.
    with at(m, -3.2, 1.6, -3.0, -0.35):
        m.lathe([0, 0, 0], [(0.55, 0), (0.55, 0.22), (0.36, 0.30), (0.32, 1.15)], ["gun", "gun", "yellow"], 12, cap="gun")
        m.box([0, 1.45, 0], [0.75, 0.60, 0.9], "yellow", bottom=True, bevel=0.05)
        m.box([0, 1.50, -0.62], [0.65, 0.5, 0.4], "gun", bottom=True, bevel=0.04)
        bent(m, [[0, 1.65, 0.2], [0, 2.75, 1.0], [0, 2.95, 1.6], [0, 2.55, 3.1]], [1, 0, 0], [0.34, 0.30, 0.28, 0.18], [0.40, 0.34, 0.32, 0.2], "yellow")
        with m.only(0, 2):
            m.tube([0, 1.35, 0.42], [0, 2.35, 1.15], 0.08, "steel", 8)
            m.tube([0, 2.5, 3.05], [0, 1.25, 3.05], 0.025, "gun", 4, ends=False)
            m.box([0, 1.15, 3.05], [0.18, 0.26, 0.18], "hazard", bottom=True)
            with m.only(0, 1):
                m.hose([[0, 0.95, 3.05], [0.10, 0.85, 3.05], [0.08, 0.72, 3.05], [-0.04, 0.72, 3.05]], 0.03, "gun", 5)
    # Harpoons in store, and boxes.
    with at(m, 3.65, 1.6, 2.2):
        with m.only(0, 2):
            for z in (-1.3, 0.9):
                m.box([0, 0.16, z], [1.0, 0.32, 0.16], "gun")
            for x in (-0.3, 0.05, 0.4):
                with m.same("spare harpoon"):
                    m.tube([x, 0.40, -1.7], [x, 0.40, 1.2], 0.08, "steel", 8)
                    m.tube([x, 0.40, 1.2], [x, 0.40, 1.8], 0.15, "yellow", 6, thin=0.02)
    with m.only(0, 2):
        m.box([-3.8, 1.92, 1.6], [0.9, 0.64, 1.5], "pale", "grille", bevel=0.04)
        m.box([-3.75, 1.86, 3.05], [0.7, 0.52, 0.8], "yellow", bevel=0.04)
    # The foot of the launcher.
    m.lathe([0, 1.6, 0], [(1.75, 0), (1.75, 0.14), (1.45, 0.20), (1.35, 0.72)], ["gun", "gun", "enamel"], 24, cap="gun")
    with m.only(0, 2):
        m.lathe([0, 1.6, 0], [(1.44, 0.40), (1.46, 0.42), (1.44, 0.60), (1.37, 0.62)], "hazard", 24)
    bolts(m, 16, 1.62, 1.74, "bolt")
    m.part = 1
    m.lathe([0, 2.36, 0], [(1.42, 0), (1.42, 0.20), (1.25, 0.28)], ["steel", "gun"], 24, cap="antiskid")
    cheek = [(-1.05, 2.6), (1.05, 2.6), (0.75, 3.45), (0.38, 4.12), (-0.38, 4.12), (-0.8, 3.45)]
    for side in (-1, 1):
        a, b = sorted((side * 0.50, side * 0.80))
        with m.same("cheek" + str(side)):
            left, right = [(a, y, z) for z, y in cheek][::-1], [(b, y, z) for z, y in cheek][::-1]
            m.solid([right, left[::-1]] + [[left[n], left[(n + 1) % 6], right[(n + 1) % 6], right[n]] for n in range(6)], ["enamel", "enamel"] + ["team"] * 6, bevel=0.04)
        with m.only(0, 2), m.same("trunnion" + str(side)):
            m.tube([side * 0.45, 3.85, 0], [side * 0.92, 3.85, 0], 0.26, "gun", 12)
            m.tube([side * 0.62, 2.85, 0.95], [side * 0.62, 3.75, 1.55], 0.08, "steel", 8)
    # The drum with its cable, held by two arms behind the launcher.
    x = 0.92
    m.tube([-x, 3.45, -1.75], [x, 3.45, -1.75], 0.98, "rust_wire", 24, ends=False)
    for side in (-1, 1):
        with m.same("flange" + str(side)):
            m.tube([side * x, 3.45, -1.75], [side * (x + 0.12), 3.45, -1.75], 1.22, "yellow", 24)
            with m.only(0, 2):
                m.tube([side * (x + 0.1), 3.45, -1.75], [side * (x + 0.42), 3.45, -1.75], 0.34, "gun", 12)
            with m.only(0):
                for t in np.arange(6) * np.pi / 3:
                    m.disc([side * (x + 0.13), 3.45 + 0.78 * np.cos(t), -1.75 + 0.78 * np.sin(t)], [side, 0, 0], 0.17, "dark", 10)
            bent(m, [[side * (x + 0.28), 2.62, 0.2], [side * (x + 0.28), 2.75, -0.7], [side * (x + 0.28), 3.45, -1.85]], [1, 0, 0], 0.16, [0.4, 0.5, 0.42], "gun")
        m.box([side * 0.85, 2.62, 0.1], [0.9, 0.24, 0.7], "gun", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.box([x + 0.62, 3.45, -1.75], [0.34, 0.7, 0.8], "shadow", bottom=True, bevel=0.05)
    tilt = -0.14
    with at(m, 0, 3.85, 0, 0, tilt):
        # A cradle with two rails under the harpoon and hoops around it.
        m.box([0, -0.26, 0.75], [0.46, 0.26, 4.1], "enamel", bottom=True, bevel=0.04)
        for side in (-1, 1):
            with m.same("guide"):
                m.box([side * 0.31, -0.12, 0.9], [0.12, 0.34, 3.8], "gun", bottom=True, bevel=0.02)
        for z in (-0.9, 0.5, 1.6, 2.7):
            with m.only(0, 2), m.same("hoop"):
                bent(m, [[0.38 * np.cos(t), -0.02 + 0.38 * np.sin(t), z] for t in np.linspace(-0.6, np.pi + 0.6, 9)], [0, 0, 1], 0.22, 0.09, "yellow", crease=50)
        with m.only(0, 1):
            m.box([0.52, 0.28, -0.2], [0.2, 0.26, 0.6], "gun", bottom=True, bevel=0.03)
            m.disc([0.52, 0.28, 0.11], [0, 0, 1], 0.08, "white_lamp", 8)
    m.hose([[0, 4.43, -1.65], [0, 4.30, -1.45], [0, 3.95, -1.28], [0, 3.72, -1.15]], 0.06, "rust_wire", 6)
    m.part = 2
    with at(m, 0, 3.85, 0, 0, tilt):
        m.tube([0, 0, -1.2], [0, 0, 4.1], 0.15, "steel", 12)
        with m.only(0, 2):
            m.tube([0, 0, -1.25], [0, 0, -0.95], 0.22, "yellow", 10)
            for z in (3.3, 3.75):
                m.tube([0, 0, z], [0, 0, z + 0.16], 0.22, "yellow", 12)
        # The head: a point with four edges, and four barbs that sweep back.
        with at(m, 0, 0, 4.05, 0, np.pi / 2):
            m.lathe([0, 0, 0], [(0.20, 0), (0.33, 0.45), (0.0, 1.95)], ["gun", "steel"], 4, smooth=False)
        for t in np.arange(4) * np.pi / 2 + np.pi / 4:
            with at(m, 0, 0, 0, roll=t), m.same("barb"):
                out = [(0.16, 5.05), (0.92, 3.55), (0.80, 3.62), (0.34, 4.20), (0.16, 4.15)]
                p = lambda x, f: [[x * (0.4 if k in (1,) else 1), r, z] for k, (r, z) in enumerate(f)]
                a, b = p(0.055, out), p(-0.055, out)
                m.solid([a[::-1], b] + [[b[n], a[n], a[(n + 1) % 5], b[(n + 1) % 5]] for n in range(5)], ["yellow"] * 2 + ["steel"] * 5)
    m.part = 0
    return m


# ---- One for each country ----

def pulse_array():
    """United States: a turning wall of six-sided cells with a horn in its middle. Behind it stand the condensers that feed it."""
    m = Fine(1024, 34)
    m.slab(ring(8, 4.28, np.pi / 8), 0, 0.4, "concrete", bevel=0.06)
    m.slab(ring(6, 3.45, np.pi / 6), 0.4, 0.95, "enamel", bevel=0.05, high=ring(6, 3.3, np.pi / 6))
    m.slab(ring(6, 3.05, np.pi / 6), 0.95, 2.25, "enamel", "team", bevel=0.06, high=ring(6, 2.35, np.pi / 6))
    for n in around(m, 6, np.pi / 6):
        with m.same("corner"):
            bent(m, [[0, 0.4, 3.45], [0, 0.98, 3.30], [0, 2.32, 2.36]], [1, 0, 0], [0.5, 0.46, 0.34], 0.34, "shadow", coarse=(0, 1, 2))
    for n in around(m, 6):
        slope = np.arctan2(0.7 * np.cos(np.pi / 6), 1.3)
        with at(m, 0, 1.58, 2.36, 0, -slope):
            if n == 0:
                m.box([0, -0.05, 0.05], [0.85, 1.05, 0.16], "gun", bottom=True, bevel=0.03)
                m.box([0, 0.55, 0.12], [1.1, 0.12, 0.34], "team", bottom=True, bevel=0.03)
            else:
                with m.same("wall vent"):
                    m.box([0, 0, 0.02], [1.35, 0.72, 0.12], "grille", bottom=True)
                    m.box([0, 0.47, 0.03], [1.35, 0.09, 0.10], "blue_glow", bottom=True)
    with m.only(0, 2):
        for t in (np.pi / 4, 3 * np.pi / 4, -np.pi / 4, -3 * np.pi / 4):
            with at(m, angle=t), m.same("feed box"):
                m.box([0, 0.72, 3.62], [1.1, 0.64, 0.6], "pale", "grille", bevel=0.04)
                with m.only(0, 1):
                    m.hose([[0.3, 0.85, 3.4], [0.3, 1.25, 3.3], [0.3, 1.5, 2.95], [0.3, 1.5, 2.5]], 0.07, "rubber", 6)
    lampposts(m, ring(8, 3.80, 0.12), 0.4, "pad lamp")
    m.lathe([0, 2.2, 0], [(1.85, 0), (1.85, 0.16), (1.72, 0.18), (1.72, 0.32)], ["gun", "gun", "blue_glow"], 28)
    m.part = 1
    m.lathe([0, 2.52, 0], [(1.95, 0), (1.95, 0.28), (1.80, 0.36)], ["enamel", "gun"], 28, cap="antiskid")
    # Two arms carry the wall.
    for side in (-1, 1):
        with m.same("arm"):
            bent(m, [[side * 1.0, 2.8, -0.75], [side * 1.0, 3.9, -0.55], [side * 1.0, 5.3, -0.12], [side * 1.0, 6.6, -0.18]], [1, 0, 0], 0.30, [1.3, 0.9, 0.55, 0.3], "enamel", coarse=(0, 1, 2, 3))
            with m.only(0, 2):
                m.tube([side * 1.0, 3.0, 0.85], [side * 1.0, 4.25, 0.45], 0.10, "steel", 8)
                m.tube([side * 1.0, 3.0, 0.85], [side * 1.0, 3.6, 0.66], 0.16, "gun", 8)
    tilt = -0.13
    with at(m, 0, 5.35, 0.35, 0, tilt):
        frame = [(2.98 * np.cos(t), 2.98 * np.sin(t)) for t in np.arange(6) * np.pi / 3]
        rim, back = [[x, y, 0.12] for x, y in frame], [[x, y, -0.22] for x, y in frame]
        m.solid([rim, back[::-1]] + [[back[n], back[(n + 1) % 6], rim[(n + 1) % 6], rim[n]] for n in range(6)], ["shadow", "enamel"] + ["team"] * 6, bevel=0.04)
        s = 0.60
        hexagon = lambda x, y, r, z: [[x + r * np.sin(t), y + r * np.cos(t), z] for t in -np.arange(6) * np.pi / 3]
        for i in range(-2, 3):
            for j in range(-2, 3):
                if abs(i + j) > 2 or i == j == 0:
                    continue
                x, y = s * np.sqrt(3) * (i + j / 2), s * 1.5 * j
                with m.same("cell"):
                    with m.only(0, 2):
                        m.sheet([hexagon(x, y, 0.57, 0.10), hexagon(x, y, 0.57, 0.42)], "enamel", True, 20, coarse=((0, 1), range(7)))
                        m.sheet([hexagon(x, y, 0.57, 0.42), hexagon(x, y, 0.47, 0.42)], "enamel", True, 20, coarse=((0, 1), range(7)))
                        with m.only(0, 1):
                            m.sheet([hexagon(x, y, 0.47, 0.42), hexagon(x, y, 0.42, 0.28)], "gun", True, 20, coarse=((0, 1), range(7)))
                    with m.only(0, 1):
                        m.face(hexagon(x, y, 0.43, 0.28), "cell")
                    with m.only(2, 3):
                        m.face(hexagon(x, y, 0.47, 0.40), "cell")
                    with m.only(3):
                        m.sheet([hexagon(x, y, 0.57, 0.12), hexagon(x, y, 0.50, 0.40)], "enamel", True, 20, coarse=((0, 1), range(7)))
        # The horn.
        with at(m, 0, 0, 0, 0, np.pi / 2):
            m.lathe([0, 0, 0], [(0.52, 0.1), (0.52, 0.45), (0.34, 0.60), (0.36, 0.95), (0.80, 1.85), (0.80, 1.95), (0.72, 1.95), (0.30, 0.95)], ["gun", "gun", "enamel", "enamel", "team", "team", "blue_glow"], 12, smooth=False)
            m.lathe([0, 0, 0], [(0.31, 0.96), (0, 1.0)], "white_lamp", 12)
            with m.only(0, 1):
                m.lathe([0, 0, 0], [(0.12, 0.98), (0.05, 1.7), (0, 1.75)], "copper", 8)
                for h, r in ((1.12, 0.45), (1.38, 0.58)):
                    m.lathe([0, h, 0], [(r - 0.03, -0.04), (r + 0.06, -0.04), (r + 0.06, 0.05), (r + 0.03, 0.05)], "gun", 12)
        # Ribs and pipes on the back.
        with m.only(0, 2):
            for h, wide in ((1.55, 3.6), (-1.55, 3.6)):
                m.box([0, h, -0.31], [wide, 0.20, 0.20], "team", bottom=True, bevel=0.03)
        with m.only(0, 1):
            for x in (-1.9, 1.9):
                for h, k in ((0.35, 1.45), (-0.35, -1.45)):
                    m.hose([[x, h, -0.55], [x, h * 1.8, -0.62], [x * 0.92, k * 0.8, -0.55], [x * 0.75, k, -0.42]], 0.06, "copper", 6)
        with m.only(0, 2):
            for t in np.arange(3) * np.pi / 3:
                with at(m, roll=t), m.same("back rib"):
                    m.box([0, 0, -0.30], [4.9, 0.22, 0.18], "shadow", bottom=True, bevel=0.03)
            m.tube([0, 0, -0.55], [0, 0, -0.2], 0.62, "gun", 12)
        with m.only(0, 1):
            for x in (-1.9, 1.9):
                m.box([x, 0, -0.42], [0.62, 1.1, 0.34], "pale", bottom=True, bevel=0.04)
                m.box([x, 0, -0.60], [0.46, 0.8, 0.05], "grille", bottom=True)
    # The condensers.
    m.box([0, 2.98, -1.85], [3.5, 0.34, 1.6], "gun", bottom=True, bevel=0.05)
    for x in (-1.25, -0.42, 0.42, 1.25):
        for z in (-1.48, -2.25):
            with m.same("can"):
                with m.only(0, 2):
                    m.lathe([x, 3.15, z], [(0.36, 0), (0.36, 0.2), (0.32, 0.24), (0.32, 1.25), (0.36, 1.29), (0.36, 1.62), (0.22, 1.74)], ["gun", "gun", "coil", "gun", "team", "team"], 12, cap="gun")
                with m.only(3):
                    m.lathe([x, 3.15, z], [(0.36, 0), (0.36, 1.3), (0.30, 1.70)], ["coil", "team"], 8, cap="team")
            insulator(m, x, 4.88, z, 0.12, 0.34, 2, "can insulator", far=False, small=True)
    with m.only(0, 2):
        for z in (-1.48, -2.25):
            m.box([0, 5.26, z], [2.9, 0.09, 0.16], "copper", bottom=True)
        for x in (-0.3, 0.3):
            with m.same("main cable"):
                m.hose([[x, 5.3, -1.48], [x, 5.62, -1.2], [x, 5.6, -0.8], [x, 5.4, -0.25]], 0.09, "rubber", 8)
    m.part = 0
    return m


def vanishing_gun():
    """France: a round pit with a split lid of armour. A long gun on a carriage with a counterweight swings up out of it and sinks back after its shot."""
    m = Fine(1024, 35)
    slab = [(-3.6, 4.95), (3.6, 4.95), (4.95, 3.6), (4.95, -3.6), (3.6, -4.95), (-3.6, -4.95), (-4.95, -3.6), (-4.95, 3.6)]
    m.slab(slab, 0, 0.16, "concrete", bevel=0.04)
    # The rim, and the dark pit in it. The ground lies at 0, so the pit is only as deep as the rim is high.
    m.lathe([0, 0, 0], [(4.75, 0.14), (4.05, 0.78), (3.75, 0.88), (3.35, 0.88)], ["concrete", "concrete", "hazard"], 40)
    m.lathe([0, 0, 0], [(3.35, 0.88), (3.35, 0.55), (3.05, 0.55), (3.05, 0.17)], ["steel", "gun", "dark"], 32)
    m.lathe([0, 0, 0], [(3.1, 0.17), (0.0, 0.17)], "black", 16)
    with m.only(0, 1):
        for n in around(m, 12, 0.13):
            with m.same("rib of the pit"):
                m.box([0, 0.48, 3.0], [0.16, 0.6, 0.14], "gun")
                m.box([0.4, 0.42, 3.03], [0.34, 0.08, 0.06], "white_lamp", bottom=True)
    # The lid: two half moons, drawn apart on rails.
    for way in (-1, 1):
        with m.same("lid"):
            half = lambda r, y: [(way * (1.42 + np.sin(a) * r), way * np.cos(a) * r) for a in np.linspace(0, np.pi, 13)]
            m.slab(half(3.40, 0), 0.92, 1.16, "gun", "gun", bevel=0.04, bottom=True)
            m.slab(half(3.22, 0), 1.16, 1.36, "enamel", "team", bevel=0.05)
        with m.same("lid parts"), m.only(0, 2):
            m.box([way * 1.40, 1.12, 0], [0.10, 0.44, 6.6], "hazard", bottom=True)
            for z in (-1.7, 1.7):
                m.box([way * 2.65, 1.41, z], [2.1, 0.12, 0.34], "gun", bevel=0.03)
            m.box([way * 2.9, 1.42, 0], [0.9, 0.16, 1.1], "pale", bevel=0.04)
            with m.only(0):
                for a in np.linspace(0.3, np.pi - 0.3, 8):
                    m.lathe([way * (1.42 + np.sin(a) * 3.03), 1.36, way * np.cos(a) * 3.03], [(0.07, 0), (0.055, 0.05)], "gun", 6, cap="gun")
        for z in (-2.9, 2.9):
            with m.same("lid rail"), m.only(0, 2):
                m.box([way * 3.05, 0.90, z], [3.3, 0.10, 0.26], "steel")
    # What the crew needs, in the corners of the ground: a stair with a hood, shells, a range finder.
    with at(m, 3.75, 0.16, 3.75, np.pi / 4):
        m.box([0, 0.55, 0.0], [1.5, 1.1, 1.0], "concrete", bevel=0.06, taper=(0.92, 0.7), shift=(0, -0.12))
        with m.only(0, 2):
            m.box([0, 1.14, -0.14], [1.6, 0.12, 0.9], "team", bevel=0.03, bottom=True)
            m.box([0, 0.48, 0.46], [0.8, 0.9, 0.12], "gun", bevel=0.03)
    with at(m, -3.8, 0.16, 3.8, -np.pi / 4), m.only(0, 2):
        m.box([0, 0.14, 0], [1.9, 0.28, 0.9], "gun", bevel=0.03)
        for x in (-0.66, -0.22, 0.22, 0.66):
            with m.same("shell"):
                m.lathe([x, 0.28, 0], [(0.17, 0), (0.17, 0.62), (0.15, 0.80), (0.08, 1.0), (0, 1.1)], ["brass", "shadow", "red", "red"], 10)
    with at(m, -3.8, 0.16, -3.8, -3 * np.pi / 4), m.only(0, 2):
        m.lathe([0, 0, 0], [(0.42, 0), (0.42, 0.25), (0.20, 0.35), (0.16, 1.05)], ["concrete", "gun", "gun"], 12)
        m.tube([-0.85, 1.2, 0], [0.85, 1.2, 0], 0.15, "enamel", 10)
        for x in (-0.72, 0.72):
            m.disc([x, 1.2, 0.155], [0, 0, 1], 0.11, "lens", 8)
    with at(m, 3.8, 0.16, -3.8, 3 * np.pi / 4), m.only(0, 2):
        m.box([0, 0.42, 0], [1.6, 0.84, 0.9], "enamel", "grille", bevel=0.05)
        with m.only(0, 1):
            m.hose([[0.4, 0.5, -0.4], [0.4, 0.75, -0.75], [0.4, 0.8, -1.1], [0.4, 0.6, -1.4]], 0.09, "rubber", 6)
    m.part = 1
    # The carriage: it stands on a column, narrow enough for the gap of the lid.
    m.lathe([0, 0.2, 0], [(1.22, 0), (1.22, 1.0), (1.05, 1.15)], ["gun", "steel"], 20, cap="gun")
    with m.only(0, 2):
        m.lathe([0, 0.2, 0], [(1.23, 0.55), (1.27, 0.57), (1.27, 0.85), (1.23, 0.87)], "hazard", 20)
    for side in (-1, 1):
        with m.same("lever"):
            # Arms that swing: the gun at one end, the weight at the other.
            bent(m, [[side * 0.62, 1.30, 0.75], [side * 0.62, 2.0, 0.50], [side * 0.62, 2.66, 0.05]], [1, 0, 0], 0.22, [0.62, 0.55, 0.50], "enamel", coarse=(0, 1, 2))
            bent(m, [[side * 0.62, 2.55, 0.15], [side * 0.62, 2.35, -0.9], [side * 0.62, 2.15, -1.7]], [1, 0, 0], 0.22, [0.45, 0.55, 0.7], "enamel", coarse=(0, 2))
            with m.only(0, 2):
                m.tube([side * 0.45, 2.66, 0.05], [side * 0.86, 2.66, 0.05], 0.27, "gun", 12)
                m.tube([side * 0.45, 1.42, 0.72], [side * 0.84, 1.42, 0.72], 0.22, "gun", 12)
                m.tube([side * 0.36, 1.35, -0.55], [side * 0.36, 2.2, -1.25], 0.10, "steel", 8)
                m.tube([side * 0.36, 1.30, -0.50], [side * 0.36, 1.78, -0.90], 0.16, "yellow", 8)
    m.box([0, 2.20, -2.05], [2.0, 1.25, 1.05], "shadow", "team", bottom=True, bevel=0.08)
    with m.only(0, 2):
        for x in (-0.65, 0, 0.65):
            m.box([x, 2.20, -2.05], [0.14, 1.32, 1.14], "gun", bottom=True, bevel=0.03)
    tilt = -0.055
    with at(m, 0, 2.66, 0.05, 0, tilt):
        m.box([0, 0, 0.1], [0.84, 0.72, 1.7], "enamel", bottom=True, bevel=0.07)
        m.box([0, 0.38, 0.1], [0.56, 0.10, 1.4], "team", bevel=0.03)
        m.part = 2
        with at(m, 0, 0, 0, 0, np.pi / 2):
            m.lathe([0, 0, 0], [(0.36, -1.55), (0.43, -1.45), (0.43, -0.7), (0.38, -0.6), (0.38, 1.7), (0.30, 1.85), (0.29, 3.4), (0.24, 3.5), (0.21, 5.3)], ["gun", "gun", "gun", "steel", "steel", "gun", "gun", "gun"], 18)
            m.disc([0, -1.55, 0], [0, -1, 0], 0.36, "steel", 16)
            m.lathe([0, 5.25, 0], [(0.21, 0), (0.33, 0.06), (0.33, 0.85), (0.27, 0.92), (0.15, 0.92)], ["gun", "gun", "steel", "steel"], 14)
            m.lathe([0, 5.25, 0], [(0.15, 0.92), (0.14, 0.5)], "black", 12)
            m.lathe([0, 5.25, 0], [(0.14, 0.5), (0, 0.5)], "black", 8)
            with m.only(0, 2):
                m.lathe([0, 0, 0], [(0.38, 1.05), (0.42, 1.08), (0.42, 1.28), (0.38, 1.31)], "team", 16)
                m.lathe([0, 0, 0], [(0.29, 2.6), (0.33, 2.63), (0.33, 2.8), (0.29, 2.83)], "steel", 14)
        with m.only(0, 1):
            for side in (-1, 1):
                for z in (5.42, 5.68, 5.92):
                    with m.same("slot of the brake"):
                        m.box([side * 0.32, 0, z], [0.05, 0.34, 0.12], "black", bottom=True)
        with m.only(0, 2):
            m.tube([0, -0.34, -0.4], [0, -0.34, 1.75], 0.13, "steel", 10)
            m.box([0.45, 0.06, -1.2], [0.16, 0.36, 0.42], "steel", bottom=True, bevel=0.03)
        m.part = 1
    with m.only(0, 1):
        m.box([-0.95, 2.5, 0.0], [0.32, 0.36, 0.5], "pale", bottom=True, bevel=0.04)
        m.disc([-0.95, 2.52, 0.26], [0, 0, 1], 0.11, "lens", 10)
    m.part = 0
    return m


def iron_watch():
    """Germany: a bunker of slanting armour. Its turret has two long guns on each side, one above the other, and an eye with a laser on a mast."""
    m = Fine(1024, 36)
    m.slab(ring(8, 4.28, np.pi / 8), 0, 0.35, "concrete", bevel=0.06)
    m.slab(ring(8, 4.0, np.pi / 8), 0.35, 1.35, "concrete", bevel=0.06, high=ring(8, 3.75, np.pi / 8))
    m.slab(ring(8, 3.72, np.pi / 8), 1.35, 2.35, "enamel", "team", bevel=0.07, high=ring(8, 2.75, np.pi / 8))
    for n in around(m, 8):
        slope = np.arctan2(0.97 * np.cos(np.pi / 8), 1.0)
        with at(m, 0, 1.85, 3.0, 0, -slope), m.same("plate"):
            # Plates of armour, bolted on with a gap between them.
            m.slab([(-1.12, 0.10), (1.12, 0.10), (1.12, -0.05), (-1.12, -0.05)], -0.62, 0.42, "pale", bevel=0.04, high=[(-0.88, 0.10), (0.88, 0.10), (0.88, -0.05), (-0.88, -0.05)], bottom=True)
            with m.only(0):
                for x in (-0.75, 0.75):
                    for y in (-0.42, 0.26):
                        m.tube([x, y, 0.09], [x, y, 0.15], 0.06, "gun", 6)
        if n in (1, 3, 5, 7):
            with at(m, 0, 0.88, 3.60), m.only(0, 2), m.same("slit"):
                m.box([0, 0.12, 0.02], [1.3, 0.34, 0.24], "gun", bottom=True, bevel=0.03)
                m.box([0, 0.12, 0.13], [1.0, 0.12, 0.06], "glass", bottom=True)
        if n in (2, 6):
            with at(m, 0, 0.85, 3.60), m.only(0, 2), m.same("air"):
                m.box([0, 0, 0.05], [1.7, 0.72, 0.24], "gun", "gun", bottom=True, bevel=0.03)
                m.box([0, 0, 0.18], [1.5, 0.55, 0.05], "grille", bottom=True)
    with at(m, 0, 0, 0, np.pi), m.only(0, 2):
        m.box([0, 0.90, 3.62], [1.5, 1.1, 0.5], "concrete", bevel=0.05)
        m.box([0, 0.86, 3.88], [0.9, 0.95, 0.08], "gun", bevel=0.02)
        m.box([0, 1.50, 3.66], [1.7, 0.12, 0.6], "team", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.box([0, 0.95, 3.68], [1.4, 0.75, 0.16], "pale", bottom=True, bevel=0.04)
    lampposts(m, ring(8, 4.05, np.pi / 8), 0.35, "pad lamp")
    m.lathe([0, 2.35, 0], [(2.35, 0), (2.35, 0.12), (2.15, 0.14), (2.15, 0.26)], ["steel", "steel", "gun"], 28)
    m.part = 1
    plan = lambda k, z=0.0, n=1.0: [(x * k, y * k * n + z) for x, y in ((0.75, 2.75), (2.15, 1.35), (2.25, -1.7), (1.45, -2.75), (-1.45, -2.75), (-2.25, -1.7), (-2.15, 1.35), (-0.75, 2.75))]
    m.slab(plan(0.93), 2.6, 3.2, "shadow", bevel=0.05, high=plan(1.0), bottom=True)
    m.slab(plan(1.0), 3.2, 4.45, "enamel", "enamel", bevel=0.07, high=plan(0.66, -0.35))
    m.slab(plan(0.56, -0.35), 4.45, 4.58, "team", bevel=0.04)
    # Wedges of extra armour in front, with a gap behind them.
    for side in (-1, 1):
        with m.same("wedge" + str(side)), m.only(0, 2):
            a, b, c, d = [side * 0.25, 2.85, 3.02], [side * 1.75, 2.85, 1.86], [side * 1.42, 3.95, 1.05], [side * 0.25, 3.95, 1.98]
            back = lambda p: [p[0], p[1], p[2] - 0.25]
            face = [a, b, c, d]
            rear = [back(p) for p in face]
            quads = [face, rear[::-1]] + [[rear[n], rear[(n + 1) % 4], face[(n + 1) % 4], face[n]] for n in range(4)]
            m.solid(quads if side > 0 else [q[::-1] for q in quads], "pale", bevel=0.04)
    for side in (-1, 1):
        # A block on each side holds two guns.
        with m.same("gun block" + str(side)):
            m.box([side * 2.62, 3.72, 0.0], [0.95, 1.75, 3.0], "enamel", "team", bottom=True, bevel=0.09)
            m.box([side * 2.62, 3.72, 1.62], [0.78, 1.55, 0.34], "gun", bottom=True, bevel=0.05)
            with m.only(0, 2):
                m.box([side * 3.11, 3.72, -0.35], [0.06, 1.1, 1.5], "pale", bottom=True, bevel=0.02)
                m.box([side * 2.62, 3.72, -1.58], [0.7, 1.2, 0.2], "grille", bottom=True)
            with m.only(0):
                for y in (3.35, 3.72, 4.09):
                    m.box([side * 3.15, y, -0.35], [0.05, 0.10, 1.1], "gun", bottom=True)
        parts.smoke_launchers(m, side * 1.9, 4.25, -0.9, side, 6)
    m.part = 2
    for side in (-1, 1):
        for y in (3.30, 4.14):
            with at(m, side * 2.62, y, 1.6, 0, np.pi / 2), m.same("long gun"):
                with m.only(0, 2):
                    m.lathe([0, 0, 0], [(0.29, 0), (0.29, 0.35), (0.22, 0.45), (0.21, 1.5), (0.15, 1.6), (0.13, 3.35), (0.21, 3.42), (0.21, 3.95), (0.16, 4.0), (0.09, 4.0)], ["steel", "steel", "enamel", "gun", "gun", "gun", "steel", "steel", "steel"], 12)
                    m.lathe([0, 0, 0], [(0.09, 4.0), (0.085, 3.7)], "black", 8)
                    m.lathe([0, 0, 0], [(0.085, 3.7), (0, 3.7)], "black", 6)
                with m.only(3):
                    m.lathe([0, 0, 0], [(0.24, 0), (0.22, 1.5), (0.15, 1.6), (0.15, 3.4), (0.22, 3.45), (0.22, 4.0)], ["enamel", "gun", "gun", "gun", "steel"], 6, cap="black")
                with m.only(0, 1):
                    m.lathe([0, 0, 0], [(0.21, 0.95), (0.25, 0.97), (0.25, 1.12), (0.21, 1.14)], "team", 12)
    m.part = 1
    # The mast with its eye.
    m.slab(ring(6, 0.62), 4.58, 4.85, "gun", bevel=0.04, high=ring(6, 0.5))
    x, z = 0.0, -0.85
    for p in m.faces[-1:]:
        pass
    m.tube([0, 4.8, 0], [0, 6.1, 0], 0.20, "shadow", 12, thin=0.16)
    with m.only(0, 2):
        for t in np.arange(3) * 2 * np.pi / 3 + np.pi:
            m.beam([np.sin(t) * 0.75, 4.55, np.cos(t) * 0.75 - 0.0], [np.sin(t) * 0.14, 5.55, np.cos(t) * 0.14], 0.07, "gun")
    m.box([0, 6.45, 0.0], [1.15, 0.86, 1.1], "enamel", "team", bottom=True, bevel=0.09)
    with at(m, 0.0, 6.45, 0.5, 0, np.pi / 2):
        m.lathe([0, 0, 0], [(0.40, 0), (0.40, 0.28), (0.33, 0.30), (0.31, 0.18)], ["gun", "gun", "gun"], 16)
        m.lathe([0, 0, 0], [(0.315, 0.18), (0.18, 0.26), (0, 0.29)], "blue_glow", 14)
    with m.only(0, 2):
        for side in (-1, 1):
            with m.same("ear"):
                m.box([side * 0.74, 6.45, 0.05], [0.34, 0.5, 0.75], "gun", bottom=True, bevel=0.04)
                m.disc([side * 0.74, 6.45, 0.435], [0, 0, 1], 0.14, "lens", 10)
        m.box([0, 6.45, -0.60], [0.8, 0.6, 0.12], "grille", bottom=True)
        m.lathe([0, 6.88, -0.15], [(0.10, 0), (0.10, 0.2), (0.30, 0.24), (0.30, 0.36), (0.10, 0.42)], ["gun", "gun", "enamel", "enamel"], 12, cap="gun")
    parts.hatch(m, -0.75, 4.58, 0.75, 0.32)
    parts.hatch(m, 0.75, 4.58, 0.75, 0.32)
    parts.lid(m, 0, 4.58, -1.35, 1.1, 0.7, material="grille")
    parts.aerial(m, 1.0, 4.45, -1.95, 2.2)
    parts.aerial(m, -1.0, 4.45, -1.95, 1.6)
    with m.only(0, 1):
        for x in (-0.95, 0.95):
            m.box([x, 3.4, -2.72], [0.9, 0.7, 0.3], "pale", bottom=True, bevel=0.04)
    m.part = 0
    return m


def crystal_spire():
    """Pakistan: rock salt from deep mines, pink and orange, grown into great crystals in a basin of carved stone. They glow from inside."""
    m = Fine(1024, 37)
    m.slab(ring(8, 3.2, np.pi / 8), 0, 0.3, "carved", bevel=0.05)
    m.slab(ring(8, 2.95, np.pi / 8), 0.3, 1.25, "carved", bevel=0.05, high=ring(8, 2.75, np.pi / 8))
    m.slab(ring(8, 2.98, np.pi / 8), 1.25, 1.5, "carved", "team", bevel=0.05, bottom=True)
    # A step in the middle of the slab: the copper ring, and the salt water inside it.
    torus(m, 0, 1.58, 0, 2.22, 0.17, "copper", "copper ring", 32, 8)
    m.lathe([0, 1.5, 0], [(2.2, 0.05), (0, 0.06)], "brine", 20)
    for n in around(m, 8, np.pi / 8):
        with m.same("pillar"), m.only(0, 2):
            m.box([0, 0.78, 2.84], [0.36, 0.98, 0.30], "carved", bevel=0.04)
            m.box([0, 1.34, 2.86], [0.46, 0.22, 0.38], "carved", bevel=0.04)
            with m.only(0, 1):
                m.lathe([0, 1.5, 2.72], [(0.15, 0), (0.11, 0.05), (0.15, 0.14), (0.10, 0.24), (0, 0.28)], "copper", 10)
        with m.same("clip"), m.only(0, 1):
            m.box([0, 1.62, 2.22], [0.16, 0.44, 0.48], "gun", bevel=0.03)
    # Pipes bring the brine from the four sides, through a valve each.
    for n in around(m, 4):
        with m.same("brine pipe"), m.only(0, 2):
            m.hose([[0, 0.55, 2.86], [0, 0.72, 2.86], [0, 1.45, 2.86], [0, 1.85, 2.78], [0, 1.95, 2.55], [0, 1.85, 2.28], [0, 1.6, 2.1]], 0.12, "copper", 8)
            m.tube([0, 0.42, 2.72], [0, 0.42, 2.95], 0.22, "gun", 10)
            with m.only(0, 1):
                m.lathe([0, 1.0, 2.86], [(0.12, 0), (0.17, 0.02), (0.17, 0.10), (0.12, 0.12)], "gun", 10)
                m.tube([0, 1.95, 2.55], [0, 2.20, 2.55], 0.03, "gun", 6, ends=False)
                with at(m, 0, 2.2, 2.55):
                    for t in np.arange(8) * np.pi / 4:
                        m.beam([np.sin(t) * 0.16, 0, np.cos(t) * 0.16], [np.sin(t + np.pi / 4) * 0.16, 0, np.cos(t + np.pi / 4) * 0.16], 0.035, "red")
                    m.beam([-0.16, 0, 0], [0.16, 0, 0], 0.03, "red")
    # The crystals. (x, z, way, lean, radius, length, point)
    grown = [(0.0, -0.05, 0.6, 0.05, 1.02, 7.6, 1.9), (0.75, 0.55, 0.9, 0.24, 0.66, 5.0, 1.3), (-0.85, 0.35, -1.15, 0.27, 0.62, 4.4, 1.2), (0.05, -0.95, 3.0, 0.23, 0.70, 5.6, 1.4),
             (-0.25, 1.15, -0.2, 0.36, 0.48, 3.0, 0.95), (1.25, -0.35, 1.9, 0.42, 0.46, 3.1, 0.9), (-1.15, -0.65, -2.1, 0.42, 0.50, 3.3, 1.0), (0.75, -1.2, 2.5, 0.50, 0.36, 2.3, 0.7),
             (0.85, 1.25, 0.5, 0.48, 0.34, 2.0, 0.65), (-1.35, 0.95, -0.95, 0.52, 0.34, 1.9, 0.6), (-0.6, -1.5, -2.7, 0.55, 0.30, 1.7, 0.55), (1.65, 0.45, 1.3, 0.55, 0.28, 1.4, 0.5)]
    for n, (x, z, way, lean, radius, high, tip) in enumerate(grown):
        with at(m, x, 1.45, z, way, lean), m.only(0, 3 if n < 8 else 2):
            crystal(m, radius, high, tip, "salt" if n in (0, 4, 6, 8, 11) else "rose", 6 if n < 4 else 5, 0.92, n + 3, 0.2)
    r = np.random.default_rng(8)
    for n in range(16):
        t, far = r.uniform(0, 2 * np.pi), r.uniform(1.45, 1.95)
        with at(m, np.sin(t) * far, 1.48, np.cos(t) * far, t, r.uniform(0.2, 0.7)), m.only(0, 1):
            crystal(m, r.uniform(0.10, 0.19), r.uniform(0.35, 0.8), 0.2, "salt", 5, 0.95, n + 40)
    # Smaller ones have grown on the sides of the tall one.
    for y, t, size in ((3.0, 2.2, 0.34), (4.2, 5.0, 0.28), (5.2, 0.9, 0.22)):
        with at(m, 0.04 * y + np.sin(t) * 0.55, 1.45 + y, np.cos(t) * 0.55, t, 0.65), m.only(0, 2):
            crystal(m, size, size * 5, size * 2, "salt", 5, 0.9, int(y * 10), 0.1)
    return m


def windmill_coil():
    """Ukraine: a wooden mill on a post, as they stood on the steppe. A coil of copper on its roof throws lightning, and the sails make the charge."""
    m = Fine(1024, 38)
    m.slab(ring(12, 3.9, np.pi / 12), 0, 0.22, "stone", bevel=0.05)
    # The trestle: a post on crossed beams, four slanting bars, and piers of stone.
    m.tube([0, 0.3, 0], [0, 3.0, 0], 0.36, "timber", 10)
    for n in around(m, 4, np.pi / 4):
        with m.same("trestle"):
            m.box([0, 0.42, 2.55], [0.95, 0.5, 0.95], "stone", bevel=0.06, taper=(0.85, 0.85))
            bent(m, [[0, 0.84, 0.0], [0, 0.84, 3.0]], [1, 0, 0], 0.32, 0.34, "timber")
            bent(m, [[0, 0.95, 2.55], [0, 2.35, 0.55]], [1, 0, 0], 0.26, 0.28, "timber")
    y0, y1, w, d = 2.3, 7.35, 1.3, 1.5
    for z in (-0.95, 0.95):
        with m.same("sole"):
            m.box([0, y0 - 0.12, z], [2.9, 0.34, 0.36], "timber", bottom=True, bevel=0.03)
    # The body.
    m.box([0, (y0 + y1) / 2, 0], [2 * w, y1 - y0, 2 * d], "planks", bottom=True)
    ridge = 9.0
    for way in (1, -1):
        m.face([[-w * way, y1, d * way], [w * way, y1, d * way], [0, ridge - 0.1, d * way]], "planks")
        with m.only(0, 2):
            for y in (y0 + 0.12, 4.75, y1):
                with m.same("belt" + str(way)):
                    m.box([0, y, way * (d + 0.03)], [2 * w + 0.24, 0.22, 0.12], "timber", bottom=True, bevel=0.02)
        for x in (-w, w):
            with m.same("corner post"), m.only(0, 2):
                m.box([x, (y0 + y1) / 2, way * d], [0.24, y1 - y0, 0.24], "timber", bevel=0.02)
    for side in (-1, 1):
        with m.only(0, 2):
            for y in (y0 + 0.12, 4.75):
                with m.same("side belt"):
                    m.box([side * (w + 0.03), y, 0], [0.12, 0.22, 2 * d], "timber", bottom=True)
            with m.same("side brace"):
                m.beam([side * (w + 0.04), y0 + 0.2, -d + 0.1], [side * (w + 0.04), 4.7, d - 0.1], 0.13, "timber")
        # The roof, of split wood, with a broad painted band.
        eave, slope = np.array([side * (w + 0.35), y1 - 0.30]), np.array([0.0, ridge])
        at_ = lambda t: eave + (slope - eave) * t
        long = d + 0.38
        for t0, t1, paint in ((0, 0.26, "shingle"), (0.26, 0.78, "shingle_team"), (0.78, 1.0, "shingle")):
            a, b = at_(t0), at_(t1)
            quad = [[a[0], a[1], long * side], [a[0], a[1], -long * side], [b[0], b[1], -long * side], [b[0], b[1], long * side]]
            with m.same("roof" + str(t0) + str(side)):
                m.face(quad, paint)
        under = [[eave[0], eave[1] - 0.08, -long * side], [eave[0], eave[1] - 0.08, long * side], [0, ridge - 0.08, long * side], [0, ridge - 0.08, -long * side]]
        m.face(under, "timber")
        with m.only(0, 2):
            for z in (-long, long):
                with m.same("gable board" + str(side)):
                    bent(m, [[eave[0], eave[1] - 0.04, z], [0, ridge - 0.02, z]], [0, 0, 1], 0.10, 0.26, "team")
            with m.same("eave board" + str(side)):
                m.box([eave[0], eave[1] - 0.04, 0], [0.10, 0.14, 2 * long], "timber", bottom=True)
    m.box([0, ridge + 0.02, 0], [0.34, 0.20, 2 * long + 0.1], "timber", bottom=True, bevel=0.03)
    # Behind: the door, a stair, and the long pole by which people turned the mill to the wind.
    with m.only(0, 2):
        m.box([0, 3.35, -d - 0.05], [0.95, 1.75, 0.12], "timber", bevel=0.02)
        m.box([0, 3.32, -d - 0.12], [0.78, 1.55, 0.06], "planks", bottom=True)
        m.box([0, 2.28, -d - 0.45], [1.5, 0.12, 0.9], "timber", bottom=True)
        m.box([0, 4.45, -d - 0.35], [1.5, 0.10, 0.75], "shingle", bottom=True, shift=(0, 0.0))
        for x in (-0.45, 0.45):
            with m.same("stair side"):
                m.beam([x, 2.2, -d - 0.85], [x, 0.3, -3.72], 0.12, "timber")
        with m.only(0, 1):
            for t in np.linspace(0.06, 0.94, 8):
                with m.same("step"):
                    m.box([0, 2.24 - 1.9 * t, -2.5 - 1.22 * t], [0.95, 0.06, 0.24], "timber", bottom=True)
            for x in (-0.7, 0.7):
                m.beam([x, 2.3, -d - 0.85], [x, 3.15, -d - 0.85], 0.07, "timber")
                m.beam([x, 3.1, -d - 0.05], [x, 3.1, -d - 0.88], 0.06, "timber")
    m.beam([1.05, 2.35, -1.2], [1.05, 0.62, -3.75], 0.20, "timber")
    # Windows with warm light and white shutters.
    for side in (-1, 1):
        with m.same("window" + str(side)), m.only(0, 2):
            m.box([side * (w + 0.03), 5.75, 0.1], [0.10, 0.85, 0.7], "timber", bottom=True)
            m.box([side * (w + 0.06), 5.75, 0.1], [0.10, 0.65, 0.5], "window", bottom=True)
            for z in (-0.52, 0.72):
                m.box([side * (w + 0.05), 5.75, z], [0.07, 0.8, 0.42], "pale", bottom=True, bevel=0.015)
    with m.only(0, 2):
        m.box([0, 8.2, d + 0.03], [0.5, 0.5, 0.08], "window", bottom=True)
        m.box([-0.85, 4.0, d + 0.04], [0.55, 0.7, 0.10], "timber", bottom=True)
        m.box([-0.85, 4.0, d + 0.07], [0.38, 0.52, 0.10], "window", bottom=True)
    # The coil on the roof.
    m.box([0, ridge + 0.1, 0], [1.5, 0.36, 1.5], "timber", bottom=True, bevel=0.04)
    with m.only(0, 2):
        for x in (-0.6, 0.6):
            for z in (-0.6, 0.6):
                with m.same("leg of the coil"):
                    m.box([x, ridge - 0.35, z], [0.2, 0.9, 0.2], "timber")
    base = ridge + 0.28
    m.lathe([0, base, 0], [(0.78, 0), (0.78, 0.12), (0.58, 0.16), (0.42, 2.5), (0.54, 2.54), (0.54, 2.70), (0.22, 2.82), (0.18, 3.2)], ["gun", "gun", "coil", "gun", "gun", "gun", "gun"], 18)
    for h, r, t in ((0.32, 0.92, 0.15), (0.70, 0.80, 0.13), (1.05, 0.70, 0.11)):
        torus(m, 0, base + h, 0, r, t, "winding", "turn" + str(h), 24, 8, far=h < 0.5)
    torus(m, 0, base + 2.95, 0, 0.74, 0.20, "copper", "crown", 24, 8, 0.9)
    orb(m, 0, base + 3.80, 0, 0.62, "blue_glow")
    # Wires on glass knobs lead the charge down from the coil, and copper bands hold the body.
    for side in (-1, 1):
        with m.only(0, 1), m.same("wire" + str(side)):
            m.hose([[side * 0.7, base + 0.25, 0.9], [side * 1.2, 8.35, 1.0], [side * 1.84, 7.2, 1.0], [side * 1.52, 6.6, 1.0], [side * 1.50, 3.4, 1.0], [side * 1.50, 2.3, 1.0]], 0.045, "copper", 6)
            for y in (6.6, 5.2, 3.4):
                m.tube([side * 1.32, y, 1.0], [side * 1.54, y, 1.0], 0.09, "pale", 8)
    # The shaft and the sails. They turn in the plane z = 2.15.
    ax, az = 6.75, 2.15
    with m.only(0, 2):
        m.box([0, ax, d + 0.12], [0.9, 0.9, 0.24], "timber", bottom=True, bevel=0.03)
    m.tube([0, ax, d], [0, ax, az - 0.1], 0.24, "gun", 12, ends=False)
    m.part = 3
    m.tube([0, ax, az - 0.22], [0, ax, az + 0.22], 0.36, "timber", 12)
    with m.only(0, 2):
        with at(m, 0, ax, az + 0.2, 0, np.pi / 2):
            m.lathe([0, 0, 0], [(0.26, 0), (0.22, 0.1), (0, 0.2)], "copper", 12)
    for n in range(4):
        with at(m, 0, ax, az, 0, 0, n * np.pi / 2 + 0.35), m.same("sail"):
            m.beam([0, 0.2, 0.0], [0, 3.88, 0.0], 0.17, "timber")
            with at(m, 0, 0, 0, 0.20):
                a, b, low, high = -0.16, 0.92, 1.30, 3.76
                for z, turned in ((0.03, False), (0.015, True)):
                    quad = [[a, low, z], [b, low, z], [b, high, z], [a, high, z]]
                    m.face(quad[::-1] if turned else quad, "cloth_team")
                with m.only(0, 2):
                    for x in (-0.46, 0.38, 0.92):
                        m.beam([x, 0.85, 0.05], [x, 3.80, 0.05], 0.05, "timber")
                    for y in np.linspace(0.85, 3.80, 9):
                        with m.only(0, 1 if round((y - 0.85) / 0.36875) % 2 else 2):
                            m.beam([-0.48, y, 0.06], [0.94, y, 0.06], 0.055, "timber")
                with m.only(3):
                    m.beam([-0.46, 0.85, 0.0], [-0.46, 3.8, 0.0], 0.09, "timber")
                    m.beam([-0.46, 0.9, 0.0], [0.92, 0.9, 0.0], 0.09, "timber")
    m.part = 0
    # On the ground: sacks of grain, a millstone, jars that store the charge.
    with m.only(0, 2):
        with at(m, 2.75, 0.22, 1.2, 0.4):
            m.lathe([0, 0, 0], [(0.55, 0), (0.55, 0.22), (0.12, 0.22)], "concrete", 16)
        for x, z, t in ((-2.7, 1.5, 0.2), (-2.95, 0.95, 1.1), (-2.35, 1.05, 2.0)):
            with at(m, x, 0.22, z, t), m.same("sack"):
                m.lathe([0, 0, 0], [(0.22, 0), (0.29, 0.15), (0.27, 0.42), (0.12, 0.60), (0.14, 0.70)], "canvas", 10, cap="canvas")
        for x, z in ((2.55, -1.6), (2.95, -1.05), (2.95, -0.35)):
            with m.same("jar"):
                m.lathe([x, 0.22, z], [(0.26, 0), (0.26, 0.55), (0.20, 0.65), (0.20, 0.70)], ["copper", "gun", "gun"], 12, cap="pale")
                ball(m, x, 1.05, z, 0.10, "blue_glow", 8)
                with m.only(0, 1):
                    m.tube([x, 0.9, z], [x, 1.0, z], 0.03, "copper", 6)
    return m


MODELS = {"lens-tower": (lens_tower, "buildings"), "shield-dome": (shield_dome, "buildings"), "harpoon-pier": (harpoon_pier, "buildings"), "pulse-array": (pulse_array, "buildings"),
          "vanishing-gun": (vanishing_gun, "buildings"), "iron-watch": (iron_watch, "buildings"), "crystal-spire": (crystal_spire, "buildings"), "windmill-coil": (windmill_coil, "buildings")}
