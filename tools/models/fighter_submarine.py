"""The Soviet fighter Comet with the aprons it parks on beside the Airship Mast, and the hunter submarine Moray of NATO.

Both are smooth bodies: rings of points with a skin over them (Model.skin), a finer one from near and coarser ones from far.
What is painted on them goes by the place on the model, so seams and stripes run on from one face to the next.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from make_models import Model, Paint, lattice, lines, noise, smooth

FONT = Path(__file__).resolve().parents[2] / "game" / "fonts" / "BarlowCondensed-Bold.ttf"


# ---- Painting ----

def sheet(s, colour, rough=0.45, metal=0.1):
    """What a material starts with: one colour, no bumps."""
    shape = s.P.shape[:2]
    return [np.broadcast_to(np.array(colour, float), s.P.shape).copy(), np.full(shape, rough), np.full(shape, metal), np.zeros(shape), np.zeros(shape)]


def lay(look, where, colour=None, rough=None, metal=None, glow=None, bump=None):
    """Paints over a part. where: 0 to 1."""
    where = np.clip(where, 0, 1)
    if colour is not None:
        look[0] = look[0] * (1 - where[..., None]) + np.array(colour) * where[..., None]
    for n, value in ((1, rough), (2, metal), (3, glow)):
        if value is not None:
            look[n] = look[n] * (1 - where) + value * where
    if bump is not None:
        look[4] = look[4] + bump * where


def inside(x, low, high, soft=0.012):
    return smooth(low - soft, low + soft, x) * (1 - smooth(high - soft, high + soft, x))


def seam(look, away, wide=0.022, deep=0.02, dark=0.5):
    """A gap between two plates. away: how far it is, in m."""
    gap = 1 - smooth(wide * 0.5, wide * 1.3, np.abs(away))
    look[0] *= (1 - dark * gap)[..., None]
    look[4] -= deep * gap


def rivets(look, away, along, step=0.17, size=0.026):
    """A row of round heads beside a seam."""
    off = np.hypot(away, ((along / step) % 1 - 0.5) * step)
    head = 1 - smooth(size * 0.6, size * 1.3, off)
    look[0] *= (1 - 0.30 * head)[..., None]
    look[4] += 0.014 * head


def chips(look, s, edge, amount=1.0, reach=0.14, bare=(0.44, 0.45, 0.46), seed=5):
    """Bare metal where hands, boots and wind have worn the paint. edge: how far the next edge is."""
    worn = (1 - smooth(0.01, reach, np.abs(edge))) * smooth(0.52, 0.66, noise(s.P, 0.24, seed)) * amount
    lay(look, worn, bare, 0.5, 0.6, bump=-0.004)


def weather(look, s, along=0.45, amount=0.22, seed=9):
    """Stains, and streaks along the way it moves."""
    streak = smooth(0.48, 0.80, noise(s.P * [1, 1, 0.16], along, seed)) * amount
    cloud = (noise(s.P, 1.9, seed + 4) - 0.5) * 0.16
    look[0] *= ((1 - streak) * (1 + cloud))[..., None]
    look[1] = np.clip(look[1] + streak * 0.5, 0, 1)


_words = {}


def words(text, across, up, high):
    """1 where the letters are. across and up count from their middle, high is their height, all in m."""
    if text not in _words:
        font = ImageFont.truetype(str(FONT), 150)
        x0, y0, x1, y1 = font.getbbox(text)
        picture = Image.new("L", (x1 - x0 + 24, y1 - y0 + 24), 0)
        ImageDraw.Draw(picture).text((12 - x0, 12 - y0), text, 255, font)
        _words[text] = np.asarray(picture).astype(float) / 255
    mask = _words[text]
    tall, wide = mask.shape
    scale = (tall - 24) / high
    column, row = np.round(across * scale + wide / 2).astype(int), np.round(tall / 2 - up * scale).astype(int)
    there = (column >= 0) & (column < wide) & (row >= 0) & (row < tall)
    return np.where(there, mask[row.clip(0, tall - 1), column.clip(0, wide - 1)], 0)


# ---- Shapes ----

def oval(z, y, wide, high, square, angles, x=0.0):
    """Points around a body, from the top over the right side. square: 0 round, 1 nearly a box."""
    power = 1 - 0.55 * square
    s, c = np.sin(angles), np.cos(angles)
    angles = np.asarray(angles)
    return np.stack([x + wide * np.sign(s) * np.abs(s) ** power, y + high * np.sign(c) * np.abs(c) ** power, np.full(angles.shape, float(z))], -1)


def body(rings, sides):
    """Rings of points from [(z, middle y, half width, half height, how square), ...]."""
    return [oval(*ring, np.linspace(0, 2 * np.pi, sides, endpoint=False)) for ring in rings]


def resample(rings, places):
    """The same body with rings at other places."""
    rings = np.array(sorted(rings))
    return [(z, *(np.interp(z, rings[:, 0], rings[:, n]) for n in range(1, rings.shape[1]))) for z in places]


def rounder(rings, times=2):
    """More rings between the given ones, on a curve through them."""
    rings = np.array(rings, float)
    z = np.linspace(0, 1, times, endpoint=False)[:, None]
    out = []
    for n in range(len(rings) - 1):
        a, b, c, d = rings[max(n - 1, 0)], rings[n], rings[n + 1], rings[min(n + 2, len(rings) - 1)]
        out.extend(0.5 * (2 * b + (c - a) * z + (2 * a - 5 * b + 4 * c - d) * z ** 2 + (3 * b - a - 3 * c + d) * z ** 3))
    return [tuple(np.maximum(ring, [-99, -99, 0, 0, 0])) for ring in out] + [tuple(rings[-1])]


def blade(stations, across):
    """A wing or fin around its whole edge. stations: the front and back point, half its thickness as a vector."""
    t = (1 - np.cos(np.linspace(0, np.pi, across))) / 2
    fat = 2.6 * (0.55 * np.sqrt(t) - 0.35 * t - 0.2 * t ** 3)
    rows = []
    for front, back, thick in stations:
        front, back, thick = (np.asarray(v, float) for v in (front, back, thick))
        line = front + (back - front) * t[:, None]
        # From the back edge over the top to the front, and below back again.
        rows.append(np.concatenate([(line + thick * fat[:, None])[::-1], (line - thick * fat[:, None])[1:-1]]))
    return rows


def wing(m, stations, across, material, tip=None):
    grid = blade(stations, across)
    m.skin(grid, material)
    # The end is flat.
    end, out = grid[-1], np.asarray(stations[-1][0], float) - np.asarray(stations[-2][0], float)
    out = out - out @ np.array([0, 0, 1]) * np.array([0, 0, 1])
    # A long thin shape: strips from the upper to the lower side.
    for n in range(across - 1):
        ring = [end[n], end[n + 1], end[-(n + 1)], end[-n] if n else end[0]]
        ring = [p for k, p in enumerate(ring) if np.linalg.norm(p - ring[k - 1]) > 1e-6]
        if len(ring) > 2:
            m.face(ring if np.cross(ring[1] - ring[0], ring[2] - ring[0]) @ out > 0 else ring[::-1], tip or material)


# ---- The fighter ----

CREAM, IRON, RED, SLATE = (0.87, 0.82, 0.70), (0.52, 0.52, 0.51), (0.66, 0.085, 0.055), (0.20, 0.25, 0.24)

# z, middle, half width, half height, how square. The barrel with its intake in front.
MIDDLE = 0.26
BARREL = [(5.45, MIDDLE, 0.86, 0.84, 0), (5.34, MIDDLE, 0.96, 0.94, 0), (5.0, MIDDLE, 1.04, 1.01, 0), (4.2, MIDDLE, 1.15, 1.10, 0.05), (3.2, MIDDLE, 1.25, 1.17, 0.1), (1.8, MIDDLE, 1.32, 1.21, 0.14),
          (0.2, MIDDLE, 1.35, 1.22, 0.18), (-1.4, MIDDLE, 1.32, 1.20, 0.16), (-2.8, MIDDLE, 1.24, 1.16, 0.08), (-4.0, MIDDLE, 1.12, 1.08, 0), (-4.9, MIDDLE, 1.00, 0.98, 0)]
SPINE = [(3.35, 1.22, 0.32, 0.16, 0.2), (2.75, 1.30, 0.50, 0.46, 0.2), (2.0, 1.34, 0.53, 0.60, 0.3), (0.9, 1.32, 0.52, 0.55, 0.4), (-0.8, 1.28, 0.47, 0.47, 0.4), (-2.4, 1.24, 0.38, 0.38, 0.4), (-4.7, 1.12, 0.24, 0.18, 0.3)]
# The front edge of the wing has a kink: a long narrow root, then the wing itself.
EDGE = [1.2, 1.72, 3.84]
FRONT, BACK = lambda x: np.interp(x, EDGE, [3.35, 1.62, -0.75]), lambda x: np.interp(x, [1.2, 3.84], [-3.05, -2.55])
LOW = lambda x: np.interp(x, [1.2, 3.84], [-0.28, -0.36])


def barrel_paint(s):
    z, x, y = s.P[..., 2], s.P[..., 0], s.P[..., 1] - MIDDLE
    way = np.arctan2(x, y)
    arc = way * 1.26
    look = sheet(s, CREAM, 0.40, 0.15)
    # The belly is bare metal, and so is everything around the engine, blued by its heat.
    lay(look, smooth(1.98, 2.02, np.abs(way)), (0.60, 0.60, 0.59), 0.38, 0.55)
    hot = 1 - smooth(-3.32, -3.29, z)
    lay(look, hot, IRON, 0.34, 0.75)
    lay(look, hot * smooth(-3.7, -4.9, z) * (0.35 + 0.5 * noise(s.P, 0.7, 31)), (0.30, 0.25, 0.30), 0.36, 0.8)
    lay(look, hot * inside(z, -4.45, -4.15, 0.10) * 0.45, (0.45, 0.34, 0.20))
    # Red: the lip of the intake, and a broad band before the engine.
    lay(look, smooth(4.86, 4.89, z), RED, 0.42, 0.1)
    lay(look, inside(z, -3.16, -2.38), RED, 0.42, 0.1)
    # The number, above the wing.
    across, up = -np.sign(x + 1e-9) * (z - 0.45), (np.pi / 2 - np.abs(way)) * 1.26 - 0.34
    lay(look, words("31", across, up, 1.0), RED, 0.45, 0.1)
    # Doors for more air when it stands, and small service hatches with their screws.
    for low, high, a0, a1 in ((3.95, 4.42, 1.25, 1.62), (3.95, 4.42, 1.70, 2.02)):
        slot = inside(z, low, high) * inside(np.abs(way), a0, a1)
        lay(look, slot, (0.06, 0.065, 0.07), 0.8, 0.2, bump=-0.03)
        lay(look, slot * lines(z, 0.115, 0.05), (0.42, 0.42, 0.42), 0.5, 0.6)
    for middle, a, long, wide in ((-0.9, 1.05, 0.34, 0.24), (-1.9, 0.98, 0.26, 0.22), (1.3, 2.35, 0.55, 0.30), (-2.0, 2.5, 0.6, 0.34), (-0.4, 2.6, 0.7, 0.3), (2.6, 2.45, 0.45, 0.32)):
        off = np.maximum(np.abs(z - middle) - long, np.abs(np.abs(way) - a) * 1.26 - wide)
        seam(look, off, 0.018, 0.012, 0.42)
        rivets(look, off + 0.06, z + arc, 0.15, 0.020)
    for place in (4.88, 3.62, 2.3, 1.0, -0.25, -1.45, -2.36, -3.30, -4.05):
        seam(look, z - place)
        rivets(look, np.abs(z - place) - 0.075, arc)
    for a in (0.62, 1.32, 2.0, np.pi):
        seam(look, (np.abs(way) - a) * 1.26)
        rivets(look, np.abs((np.abs(way) - a) * 1.26) - 0.075, z)
    edge = np.min([np.abs(z - place) for place in (4.88, 5.44, 2.3, -0.25, -2.36, -3.3)], 0)
    chips(look, s, edge, 0.9)
    weather(look, s)
    # Soot behind the vents and around the nozzle.
    look[0] *= (1 - 0.45 * smooth(-4.45, -4.95, z) - 0.25 * inside(z, -3.0, -1.2, 0.5) * inside(np.abs(way), 1.75, 2.1, 0.12))[..., None]
    return look


def spine_paint(s):
    z, x = s.P[..., 2], s.P[..., 0]
    look = sheet(s, CREAM, 0.40, 0.15)
    lay(look, 1 - smooth(0.21, 0.23, np.abs(x)), RED, 0.42, 0.1)
    for place in (1.55, 0.3, -0.9, -2.1, -3.3):
        seam(look, z - place)
        rivets(look, np.abs(z - place) - 0.07, x)
    seam(look, np.abs(x) - 0.22, 0.016, 0.008, 0.3)
    for place in (0.95, -1.5):
        slot = inside(z, place - 0.26, place + 0.26) * inside(np.abs(x), 0.26, 0.44)
        lay(look, slot, (0.07, 0.07, 0.075), 0.8, 0.3, bump=-0.03)
        lay(look, slot * lines(z, 0.10, 0.045), (0.45, 0.45, 0.45), 0.5, 0.6)
    chips(look, s, np.minimum(np.abs(z - 1.55), np.abs(np.abs(x) - 0.22)), 0.8)
    weather(look, s)
    return look


def glass(s):
    """A bubble: dark blue, with the light of the sky on its upper side and three frames."""
    z, x, y = s.P[..., 2], s.P[..., 0], s.P[..., 1]
    look = sheet(s, (0.035, 0.075, 0.115), 0.07, 0.35)
    shine = smooth(0.0, 0.42, np.abs(x) - 0.05) * inside(y, 1.66, 1.92, 0.10)
    lay(look, 0.75 * shine, (0.36, 0.52, 0.62))
    lay(look, 0.5 * inside(z, 3.08, 3.32, 0.05), (0.40, 0.56, 0.64))
    frame = np.maximum(inside(z, 2.93, 3.03), inside(z, 1.92, 2.02))
    frame = np.maximum(frame, 1 - smooth(1.42, 1.45, y))
    lay(look, frame, (0.80, 0.75, 0.63), 0.45, 0.2, bump=0.02)
    return look


def wing_paint(s):
    x, z = np.abs(s.P[..., 0]), s.P[..., 2]
    above = s.N[1] > -0.2
    look = sheet(s, CREAM if above else (0.62, 0.62, 0.61), 0.40, 0.15 if above else 0.5)
    front, back = FRONT(x), BACK(x)
    straight = np.interp(x, [1.2, 3.84], [2.20, -0.75])                  # the seams do not follow the kink
    part = (straight - z) / np.maximum(straight - back, 0.1)
    # The end and a slanting stripe carry the colour, and a thin line of cream between them.
    slant = x + 0.32 * (z + 1.7)
    lay(look, smooth(2.86, 2.875, slant), RED, 0.42, 0.1)
    lay(look, inside(slant, 2.62, 2.74), RED, 0.42, 0.1)
    # Bare metal on the front edge, flaps behind.
    lay(look, 1 - smooth(0.13, 0.15, front - z), IRON, 0.35, 0.7)
    flap = back + 0.62
    seam(look, z - flap, 0.032, 0.03, 0.62)
    seam(look, np.where(z < flap, x - 2.62, 9), 0.032, 0.03, 0.6)
    for place in (1.90, 2.56, 3.18):
        seam(look, np.where(z > flap, x - place, 9))
        rivets(look, np.where(z > flap, np.abs(x - place) - 0.07, 9), z)
    for share in (0.30, 0.56):
        away = (part - share) * (straight - back)
        seam(look, away)
        rivets(look, np.abs(away) - 0.07, x)
    off = np.maximum(np.abs(x - 2.22) - 0.20, np.abs(z + 0.95) - 0.34)
    seam(look, off, 0.018, 0.012, 0.42)
    rivets(look, off + 0.055, x + z, 0.14, 0.02)
    chips(look, s, np.minimum(front - z, np.minimum(z - back, 3.84 - x)), 1.0, 0.22)
    chips(look, s, np.where(x < 1.85, 0.03, 9), 0.55, 0.05, seed=17)     # boots
    weather(look, s, 0.40)
    return look


def fin_paint(s):
    y, z = s.P[..., 1], s.P[..., 2]
    look = sheet(s, RED, 0.42, 0.1)
    slant = y + 0.42 * (z + 4.6) - 0.16
    lay(look, inside(slant, 2.52, 2.98), CREAM, 0.42, 0.15)
    lay(look, inside(slant, 2.68, 2.82), RED, 0.42, 0.1)
    front, back = np.interp(y, [1.1, 3.55], [-1.95, -4.15]), np.interp(y, [1.1, 3.55], [-5.35, -5.72])
    lay(look, smooth(front - 0.13, front - 0.11, z), IRON, 0.35, 0.7)
    rudder = back + 0.55
    seam(look, np.where((y > 1.6) & (y < 3.15), z - rudder, 9), 0.034, 0.03, 0.62)
    for place in (1.6, 2.25, 3.15):
        seam(look, np.where((z < rudder) | (place < 3), y - place, 9))
        rivets(look, np.where(z > rudder, np.abs(y - place) - 0.07, 9), z)
    chips(look, s, np.minimum(np.abs(front - z), np.minimum(np.abs(z - back), 3.55 - y)), 1.0, 0.18)
    weather(look, s)
    return look


def tail_paint(s):
    x, z = np.abs(s.P[..., 0]), s.P[..., 2]
    look = sheet(s, CREAM if s.N[1] > -0.2 else (0.62, 0.62, 0.61), 0.40, 0.2)
    lay(look, smooth(2.0, 2.015, x), RED, 0.42, 0.1)
    front = np.interp(x, [0.95, 2.72], [-3.65, -4.9])
    lay(look, smooth(front - 0.11, front - 0.09, z), IRON, 0.35, 0.7)
    seam(look, x - 1.5)
    rivets(look, np.abs(x - 1.5) - 0.07, z)
    seam(look, z + 5.05, 0.028, 0.02, 0.5)
    chips(look, s, np.minimum(np.abs(front - z), 2.72 - x), 1.0, 0.18)
    weather(look, s)
    return look


def nozzle_paint(s):
    way = np.arctan2(s.P[..., 0], s.P[..., 1] - MIDDLE)
    z = s.P[..., 2]
    look = sheet(s, (0.27, 0.26, 0.26), 0.42, 0.8)
    lay(look, smooth(-5.2, -5.95, z) * 0.7, (0.34, 0.24, 0.17))
    leaf = np.abs(((way / (2 * np.pi) * 18) % 1) - 0.5) * 2
    look[0] *= (1 - 0.65 * smooth(0.80, 0.95, leaf))[..., None]
    look[4] -= 0.03 * smooth(0.80, 0.95, leaf)
    lay(look, inside(z, -5.05, -4.93), (0.50, 0.49, 0.47), 0.35, 0.8, bump=0.02)
    weather(look, s, 0.3)
    return look


def fire(s):
    far = np.hypot(s.P[..., 0], s.P[..., 1] - MIDDLE)
    ring = 0.5 + 0.5 * np.cos(far * 28)
    look = sheet(s, (0.95, 0.40, 0.12), 0.8, 0)
    look[0] *= (0.35 + 0.65 * ring * (1 - smooth(0.4, 0.78, far)))[..., None]
    look[3] += 0.25 + 0.55 * ring
    return look


def cone_paint(s):
    z = s.P[..., 2]
    look = sheet(s, SLATE, 0.32, 0.1)
    lay(look, inside(z, 5.44, 5.58), CREAM, 0.4, 0.1)
    lay(look, smooth(6.02, 6.04, z), IRON, 0.3, 0.8)
    weather(look, s, 0.3, 0.15)
    return look


def throat(s):
    look = sheet(s, (0.13, 0.135, 0.14), 0.7, 0.5)
    lay(look, smooth(5.15, 5.45, s.P[..., 2]), (0.36, 0.36, 0.36), 0.4, 0.7)
    return look


def armour_paint(z0, z1, a0, a1):
    """A plate that is bolted on over the hull."""
    def paint(s):
        z, way = s.P[..., 2], np.abs(np.arctan2(s.P[..., 0], s.P[..., 1] - MIDDLE))
        look = sheet(s, (0.66, 0.635, 0.56), 0.5, 0.35)
        edge = np.minimum(np.minimum(z - z0, z1 - z), np.minimum(way - a0, a1 - way) * 1.05)
        along = np.where(np.minimum(z - z0, z1 - z) < np.minimum(way - a0, a1 - way) * 1.05, way * 1.05, z)
        off = np.hypot(edge - 0.10, ((along / 0.21) % 1 - 0.5) * 0.21)
        bolt = 1 - smooth(0.028, 0.050, off)
        look[0] *= (1 - 0.55 * (smooth(0.026, 0.044, off) * (1 - smooth(0.044, 0.066, off))) + 0.12 * bolt)[..., None]
        look[4] += 0.03 * bolt
        chips(look, s, edge, 1.3, 0.13)
        weather(look, s, 0.35, 0.28)
        return look
    return paint


def missile_paint(s):
    z, x = s.P[..., 2], np.abs(s.P[..., 0])
    z = z - np.where(x > 2.7, 0.98, 2.02)                                # from its tip backwards
    look = sheet(s, (0.90, 0.89, 0.86), 0.36, 0.1)
    lay(look, smooth(-0.44, -0.42, z), (0.10, 0.11, 0.12), 0.2, 0.3)     # the eye
    lay(look, inside(z, -0.80, -0.60), RED, 0.4, 0.1)
    lay(look, inside(z, -1.86, -1.74), RED, 0.4, 0.1)
    lay(look, 1 - smooth(-2.52, -2.50, z), (0.22, 0.22, 0.23), 0.5, 0.6)
    for place in (-0.42, -1.25, -2.0):
        seam(look, z - place, 0.02)
    weather(look, s, 0.3, 0.16)
    return look


def pod_paint(s):
    """The bullet on top of the fin: it listens for radar."""
    z = s.P[..., 2]
    look = sheet(s, RED, 0.42, 0.1)
    lay(look, smooth(-4.08, -4.06, z), SLATE, 0.4, 0.1)
    lay(look, inside(z, -4.16, -4.07), CREAM, 0.42, 0.1)
    lay(look, 1 - smooth(-5.92, -5.90, z), SLATE, 0.4, 0.1)
    seam(look, z + 5.0)
    weather(look, s, 0.3)
    return look


def barrel_at(z, angles, out=0.0):
    ring = resample(BARREL, [z])[0]
    return oval(ring[0], ring[1], ring[2] + out, ring[3] + out, ring[4], angles)


def comet_shape(m, fine):
    """fine: 2 from near, 1 and 0 from far."""
    sides = (32, 16, 6)[2 - fine]
    circle = lambda z, r: (z, MIDDLE, r, r, 0)
    ring_of = lambda z, r, count: [oval(z, MIDDLE, r, r, 0, [a])[0] for a in np.linspace(0, 2 * np.pi, count, endpoint=False)]
    if fine == 2:
        rings = BARREL[:2] + rounder(BARREL[2:])
    else:
        rings = resample(BARREL, ([5.45, 5.25, 4.2, 2.4, 0.2, -2.0, -3.6, -4.9], [5.45, 1.8, -4.9])[1 - fine])
    m.skin(body(rings, sides), barrel_paint)
    # The intake: a dark funnel with the cone in it.
    if fine:
        lip = BARREL[0]
        m.skin(body([lip, circle(5.34, 0.77), circle(4.6, 0.70)] if fine == 2 else [lip, circle(4.6, 0.72)], sides), throat, inside=True)
        m.skin(body([circle(6.22, 0.0), circle(6.10, 0.06), circle(5.46, 0.33), circle(5.04, 0.49), circle(4.62, 0.54)] if fine == 2 else [circle(6.22, 0.0), circle(5.04, 0.49), circle(4.62, 0.54)], 18 if fine == 2 else 8), cone_paint)
        m.face(ring_of(4.65, 0.74, 10)[::-1], "black")
    else:
        m.skin(body([circle(6.22, 0.0), BARREL[0]], sides), cone_paint)
    # The canopy, and the spine behind it down to the fin.
    half = np.linspace(-np.pi / 2, np.pi / 2, (15, 7, 4)[2 - fine])
    spine = rounder([(1.94, 1.33, 0.54, 0.62, 0.3)] + SPINE[3:]) if fine == 2 else resample(SPINE, ([1.94, -0.8, -4.7], [1.9, -4.7])[1 - fine])
    m.skin([oval(*r, half) for r in spine], spine_paint, closed=False)
    bubble = [(4.02, 1.12, 0.03, 0.03, 0.1), (3.75, 1.20, 0.29, 0.22, 0.1), (3.35, 1.26, 0.47, 0.46, 0.1), (2.85, 1.29, 0.57, 0.67, 0.12), (2.35, 1.32, 0.60, 0.73, 0.18), (1.92, 1.33, 0.56, 0.65, 0.3)]
    m.skin([oval(*r, half) for r in (rounder(bubble) if fine == 2 else [bubble[n] for n in ((0, 1, 2, 4, 5), (0, 3, 5))[1 - fine]])], glass, closed=False)
    # Wings, tail and fin.
    across = (10, 5, 3)[2 - fine]
    places = ([1.2, 1.46, 1.72, 2.25, 2.78, 3.31, 3.84], EDGE, EDGE)[2 - fine]
    thick = lambda x: np.interp(x, [1.2, 3.84], [0.31, 0.11])
    for side in (-1, 1):
        wing(m, [((side * x, LOW(x), FRONT(x)), (side * x, LOW(x), BACK(x)), (0, thick(x), 0)) for x in places], across, wing_paint)
        tail = [(0.95, 0.24, -3.65, -5.30, 0.15), (1.83, 0.19, -4.275, -5.55, 0.10), (2.72, 0.14, -4.9, -5.80, 0.06)]
        wing(m, [((side * x, y, f), (side * x, y, b), (0, t, 0)) for x, y, f, b, t in (tail if fine == 2 else tail[::2])], max(3, across - 2), tail_paint)
    fin = [(1.1, -1.95, -5.35, 0.18), (1.9, -2.67, -5.47, 0.15), (2.7, -3.39, -5.59, 0.11), (3.55, -4.15, -5.72, 0.07)]
    wing(m, [((0, y, f), (0, y, b), (t, 0, 0)) for y, f, b, t in (fin if fine == 2 else fin[::3])], across, fin_paint)
    pod = [(-3.62, 0.0), (-3.74, 0.09), (-4.05, 0.17), (-4.6, 0.20), (-5.5, 0.18), (-6.0, 0.08), (-6.02, 0.0)]
    m.skin([oval(z, 3.57, r, r, 0, np.linspace(0, 2 * np.pi, (12, 6, 4)[2 - fine], endpoint=False)) for z, r in (pod if fine == 2 else [pod[n] for n in ((0, 2, 4, 6), (0, 3, 6))[1 - fine]])], pod_paint)
    # The nozzle, with fire in it.
    m.skin(body([circle(-4.86, 0.90), circle(-5.0, 0.94), circle(-5.45, 0.91), circle(-5.98, 0.78)] if fine == 2 else [circle(-4.86, 0.93), circle(-5.98, 0.78)], (24, 12, 6)[2 - fine]), nozzle_paint)
    if fine:
        m.skin(body([circle(-5.98, 0.78), circle(-5.3, 0.69)], 24 if fine == 2 else 12), throat, inside=True)
    m.face(ring_of(-5.32 if fine else -5.98, 0.71 if fine else 0.78, 12 if fine else 6), fire)
    # Four fat missiles.
    for x, tip in ((-3.16, 0.98), (-2.16, 2.02), (2.16, 2.02), (3.16, 0.98)):
        y = LOW(abs(x)) - 0.36
        if fine == 0:
            m.beam([x, y, tip - 2.5], [x, y, tip - 0.1], 0.36, missile_paint)
            continue
        shape = ((0, 0.0), (-0.05, 0.08), (-0.22, 0.175), (-0.45, 0.225), (-2.5, 0.225), (-2.62, 0.15), (-2.62, 0.0)) if fine == 2 else ((0, 0.0), (-0.4, 0.22), (-2.6, 0.22), (-2.6, 0.0))
        m.skin([oval(tip + z, y, r, r, 0, np.linspace(0, 2 * np.pi, 12 if fine == 2 else 6, endpoint=False), x) for z, r in shape], missile_paint)
        for n in range(4):
            a = np.pi / 4 + n * np.pi / 2
            for back, front, reach in ((-2.55, -2.02, 0.37), (-1.28, -0.90, 0.33))[:fine]:
                out = np.array([np.sin(a), np.cos(a), 0])
                fin = [np.array([x, y, tip + front]) + out * 0.18, np.array([x, y, tip + back]) + out * 0.18, np.array([x, y, tip + back]) + out * reach, np.array([x, y, tip + back * 0.55 + front * 0.45]) + out * reach]
                m.face(fin, "steel")
                m.face(fin[::-1], "steel")
        if fine == 2:
            m.box([x, y + 0.24, tip - 1.65], [0.12, 0.20, 1.5], "enamel", taper=(1.0, 0.85))


def comet_armour(m, fine):
    """Plates that are bolted on around the cockpit."""
    for side in (-1, 1):
        for z0, z1 in ((1.98, 3.02), (3.09, 3.92)):
            a0, a1 = 0.56, 1.26
            angles, places = np.linspace(a0, a1, 7 if fine == 2 else 3) * side, np.linspace(z0, z1, 3 if fine == 2 else 2)
            rows, low = [barrel_at(z, angles, 0.07) for z in places], [barrel_at(z, angles, -0.03) for z in places]
            m.skin(rows, armour_paint(z0, z1, a0, a1), closed=False)
            # Its four edges.
            for a, b in ((rows[0], low[0]), (low[-1], rows[-1]), ([r[-1] for r in rows], [r[-1] for r in low]), ([r[0] for r in low], [r[0] for r in rows])):
                for n in range(len(a) - 1):
                    q = np.array([a[n], a[n + 1], b[n + 1], b[n]])
                    out = np.cross(q[1] - q[0], q[2] - q[0]) @ (q.mean(0) - np.mean([r.mean(0) for r in rows], 0))
                    m.face(q if out > 0 else q[::-1], "steel")


def comet_extras(m):
    """Fences on the wings, scoops on the back, the box of the brake parachute under the fin."""
    for side in (-1, 1):
        x = side * 2.60
        m.box([x, LOW(2.6) + 0.30, FRONT(2.6) - 0.85], [0.05, 0.32, 1.75], "steel", taper=(1, 0.86))
        m.box([side * 0.74, 1.33, -1.75], [0.34, 0.28, 0.66], "steel", taper=(0.7, 0.55))
        m.box([side * 3.85, LOW(3.84), -1.55], [0.07, 0.10, 0.34], "light" if side > 0 else "white_lamp")
    m.tube([0, 1.20, -5.95], [0, 1.20, -5.0], 0.20, "steel", 10)


def comet():
    """A barrel of a jet: an intake with a cone for a nose, short thick wings, one tall fin and four fat missiles. It is built to be hit."""
    m = Model(1536, 31)
    m.levels = (0, 1)
    comet_shape(m, 2)
    comet_armour(m, 2)
    comet_extras(m)
    m.tube([0, 1.20, -6.02], [0, 1.20, -5.93], 0.155, "yellow", 10)
    m.tube([0, -0.66, 5.2], [0, -0.70, 6.40], 0.036, "steel", 6)
    m.fine = 2
    m.tube([0.20, 1.80, 1.55], [0.20, 2.34, 1.42], 0.018, "dark", 4)
    m.box([0, 1.42, 3.98], [0.12, 0.18, 0.18], "steel", taper=(0.6, 0.5))
    for x in (-0.46, 0.46):
        m.box([x, -0.86, -2.4], [0.05, 0.22, 1.3], "steel", bottom=True)
    m.fine = 0
    m.levels, m.finer = (2,), 0.6
    comet_shape(m, 1)
    comet_armour(m, 1)
    comet_extras(m)
    m.levels, m.finer = (3,), 0.25
    comet_shape(m, 0)
    return m


# ---- The submarine ----

TILE, ENAMEL, BLUE = (0.268, 0.309, 0.348), (0.88, 0.89, 0.90), (0.07, 0.29, 0.69)
HULL = [(11.30, 1.92, 0.0, 0.0, 0), (11.22, 1.92, 0.34, 0.32, 0), (10.95, 1.92, 0.76, 0.72, 0), (10.45, 1.94, 1.17, 1.12, 0), (9.7, 1.97, 1.55, 1.50, 0), (8.6, 2.0, 1.86, 1.80, 0), (7.0, 2.02, 2.06, 1.97, 0), (4.8, 2.03, 2.14, 2.03, 0), (1.6, 2.03, 2.15, 2.03, 0),
        (-1.6, 2.03, 2.12, 2.03, 0), (-4.0, 2.05, 1.96, 1.90, 0), (-6.0, 2.09, 1.69, 1.65, 0), (-7.6, 2.13, 1.37, 1.35, 0), (-8.9, 2.16, 1.06, 1.05, 0), (-9.8, 2.17, 0.84, 0.84, 0)]
AXIS = 2.17


def tiles(look, s, along, around):
    """Soft tiles that swallow sound: each a little different, some new and dark, some bleached by the sun."""
    row = np.floor(along / 0.62)
    shift = around + (row % 2) * 0.31
    own = lattice(np.stack([np.floor(shift / 0.62), row, row * 0 + round(float(np.sign(s.N[0])) + 2)], -1), 41)
    look[0] *= (0.93 + 0.14 * own + 0.16 * (own > 0.93) - 0.14 * (own < 0.05))[..., None]
    for away in (np.abs((shift / 0.62) % 1 - 0.5) * 0.62 - 0.31, np.abs((along / 0.62) % 1 - 0.5) * 0.62 - 0.31):
        seam(look, away, 0.026, 0.022, 0.36)


def hull_paint(s):
    z, x, y = s.P[..., 2], s.P[..., 0], s.P[..., 1]
    way = np.arctan2(x, y - 2.03)
    arc = way * 2.1
    look = sheet(s, TILE, 0.62, 0.05)
    tiles(look, s, z, arc)
    # The dome of the sonar: smooth and darker, with the colour of the side behind it.
    lay(look, smooth(9.72, 9.74, z), (0.155, 0.170, 0.185), 0.30, 0.05)
    lay(look, inside(z, 9.12, 9.72), BLUE, 0.42, 0.05)
    lay(look, inside(z, 9.04, 9.12) + inside(z, 9.72, 9.80), ENAMEL, 0.42, 0.05)
    # A walkway on the back, without tiles, between white lines.
    deck = inside(z, -7.4, 8.35) * inside(np.abs(x), -1, 0.60)
    lay(look, deck, (0.215, 0.232, 0.250), 0.9, 0.0)
    look[0] *= (1 + 0.16 * deck * (noise(s.P, 0.07, 3, 1) - 0.5))[..., None]
    up = y > 2.4
    lay(look, inside(z, -7.4, 8.35) * inside(np.abs(x), 0.60, 0.68) * up, ENAMEL, 0.5, 0.0)
    for middle, wide in ((7.1, 0.40), (-3.1, 0.44), (-5.3, 0.36)):
        far = np.hypot(x, z - middle)
        lay(look, up * (1 - smooth(wide - 0.012, wide + 0.012, far)), (0.30, 0.32, 0.34), 0.5, 0.3)
        lay(look, up * inside(far, wide, wide + 0.10), ENAMEL, 0.5, 0.0)
        seam(look, np.where(up, far - wide, 9), 0.03, 0.03, 0.6)
        lay(look, up * inside(np.abs(x), -1, 0.05) * inside(np.abs(z - middle), -1, wide * 0.62), (0.13, 0.14, 0.15), 0.6, 0.3)
    # Four doors for torpedoes in the bow, two on each side, one above the other.
    for middle, high in ((8.05, 2.62), (8.05, 1.72)):
        off = np.maximum(np.abs(z - middle) - 0.52, np.abs(y - high) - 0.24)
        lay(look, 1 - smooth(-0.012, 0.012, off), (0.165, 0.180, 0.195), 0.45, 0.2)
        lay(look, inside(off, 0.0, 0.075), ENAMEL, 0.5, 0.0)
        seam(look, off, 0.03, 0.03, 0.6)
        lay(look, inside(np.abs(z - middle), -1, 0.30) * inside(np.abs(y - high), -1, 0.035), (0.42, 0.45, 0.48), 0.5, 0.2)
    # A band around the stern and marks for the depth.
    lay(look, inside(z, -7.95, -7.45), BLUE, 0.42, 0.05)
    lay(look, inside(z, -7.45, -7.37) + inside(z, -8.03, -7.95), ENAMEL, 0.45, 0.05)
    for n in range(4):
        lay(look, inside(z, -6.72, -6.42) * inside(y, 1.42 + n * 0.32, 1.52 + n * 0.32), ENAMEL, 0.5, 0.0)
    for place in (3.9, -1.1, -4.4, -8.75):
        seam(look, z - place, 0.035, 0.025, 0.5)
    # What the sea leaves: weed along the waterline, salt that runs down.
    weed = inside(y + 0.25 * noise(s.P, 0.9, 12), 1.05, 1.32, 0.08) * smooth(0.40, 0.62, noise(s.P, 0.5, 15))
    lay(look, 0.45 * weed, (0.20, 0.23, 0.17), 0.8)
    salt = smooth(0.56, 0.80, noise(s.P * [1, 0.18, 1], 0.42, 19)) * inside(y, 1.2, 3.5, 0.3)
    lay(look, 0.22 * salt, (0.55, 0.58, 0.60), 0.8)
    look[0] *= (1 + (noise(s.P, 2.6, 21) - 0.5) * 0.20)[..., None]
    return look


def sail_paint(s):
    y, z, x = s.P[..., 1], s.P[..., 2], s.P[..., 0]
    look = sheet(s, ENAMEL, 0.42, 0.05)
    lay(look, 1 - smooth(4.32, 4.34, y), TILE, 0.62, 0.05)
    lay(look, inside(y, 5.62, 6.02), BLUE, 0.42, 0.05)
    lay(look, inside(y, 4.34, 4.52), BLUE, 0.42, 0.05)
    lay(look, smooth(6.30, 6.32, y), BLUE, 0.45, 0.05)
    lay(look, words("M-27", -np.sign(x + 1e-9) * (z - 0.52), y - 5.07, 0.72), (0.10, 0.12, 0.14), 0.5, 0.0)
    for place in (1.55, 3.6):
        seam(look, z - place)
        rivets(look, np.abs(z - place) - 0.07, y, 0.19)
    seam(look, y - 5.60, 0.02)
    chips(look, s, np.minimum(np.abs(y - 6.32), np.abs(z - 4.62)), 0.7, 0.18)
    streak = smooth(0.50, 0.76, noise(s.P * [1, 0.14, 1], 0.36, 29)) * 0.30
    look[0] *= ((1 - streak) * (1 + (noise(s.P, 1.7, 33) - 0.5) * 0.14))[..., None]
    return look


def plane_paint(tip, axis=0):
    """Planes: tiles, the end in the colour of the side with a white line before it. tip: where the paint begins, from the middle."""
    def paint(s):
        far = np.abs(s.P[..., 0]) if axis == 0 else np.hypot(s.P[..., 0], s.P[..., 1] - AXIS)
        z = s.P[..., 2]
        look = sheet(s, TILE, 0.60, 0.05)
        lay(look, smooth(tip - 0.01, tip + 0.01, far), BLUE, 0.42, 0.05)
        lay(look, inside(far, tip - 0.10, tip), ENAMEL, 0.45, 0.05)
        seam(look, z - (2.24 if axis == 0 else -9.05), 0.03, 0.025, 0.55)
        weather(look, s, 0.4, 0.2)
        return look
    return paint


def shroud_paint(s):
    z = s.P[..., 2]
    look = sheet(s, (0.235, 0.258, 0.280), 0.5, 0.1)
    lay(look, inside(z, -9.92, -9.62), BLUE, 0.42, 0.05)
    lay(look, inside(z, -10.0, -9.92), ENAMEL, 0.45, 0.05)
    lay(look, 1 - smooth(-11.32, -11.28, z), (0.50, 0.50, 0.49), 0.35, 0.7)
    seam(look, z + 10.65, 0.025)
    weather(look, s, 0.4, 0.2)
    return look


def array_paint(s):
    """The flank array: a long flat ear for quiet sounds."""
    z = s.P[..., 2]
    look = sheet(s, (0.40, 0.435, 0.465), 0.42, 0.1)
    seam(look, np.abs((z / 1.42) % 1 - 0.5) * 1.42 - 0.71, 0.05, 0.03, 0.55)
    lay(look, inside(z, 4.42, 4.72) + inside(z, -4.12, -3.82), BLUE, 0.42, 0.05)
    weather(look, s, 0.4, 0.2)
    return look


def bronze(s):
    look = sheet(s, (0.52, 0.38, 0.20), 0.35, 0.85)
    weather(look, s, 0.2, 0.3)
    return look


def foil(y, front, back, half, count):
    """A drop seen from above, blunt in front: the plan of the sail."""
    t = (1 - np.cos(np.linspace(0, np.pi, count))) / 2
    fat = 2.95 * (0.5 * np.sqrt(t) - 0.24 * t - 0.26 * t ** 2.4)
    z = front + (back - front) * t
    return np.concatenate([np.stack([half * fat, np.full(count, y), z], -1), np.stack([-half * fat, np.full(count, y), z], -1)[1:-1][::-1]])


def hull_at(z, angles, out=0.0):
    ring = resample(HULL, [z])[0]
    return oval(ring[0], ring[1], ring[2] + out, ring[3] + out, ring[4], angles)


def moray_shape(m, fine):
    sides = (36, 16, 6)[2 - fine]
    m.skin(body(HULL[:1] + rounder(HULL[1:]) if fine == 2 else [HULL[n] for n in ((0, 1, 2, 4, 6, 9, 11, 14), (0, 4, 9, 14))[1 - fine]], sides), hull_paint)
    # The sail grows out of the hull with a soft foot.
    count = (17, 7, 4)[2 - fine]
    plan = [(3.55, 5.75, -1.75, 0.98), (4.02, 5.30, -1.30, 0.80), (4.34, 5.02, -1.05, 0.71), (5.3, 4.78, -0.85, 0.66), (6.12, 4.60, -0.72, 0.62), (6.36, 4.44, -0.62, 0.54), (6.44, 4.22, -0.48, 0.42)]
    plan = plan if fine == 2 else [plan[n] for n in ((0, 2, 5), (0, 5))[1 - fine]]
    rows = [foil(*p, count) for p in plan]
    m.skin(rows, sail_paint)
    top, last = rows[-1], len(rows[-1])
    for n in range(count - 1):
        q = [top[n], top[(last - n) % last], top[(last - n - 1) % last], top[n + 1]]
        q = [p for k, p in enumerate(q) if np.linalg.norm(p - q[k - 1]) > 1e-6]
        if len(q) > 2:
            m.face(q if np.cross(q[1] - q[0], q[2] - q[0])[1] > 0 else q[::-1], sail_top)
    across = (10, 5, 3)[2 - fine]
    for side in (-1, 1):
        wing(m, [((side * x, 5.30, f), (side * x, 5.30, b), (0, t, 0)) for x, f, b, t in ((0.45, 3.55, 1.75, 0.14), (2.50, 2.95, 1.85, 0.08))], across, plane_paint(1.80))
    # The planes at the stern stand like an X.
    for n in range(4):
        a = np.pi / 4 + n * np.pi / 2
        out, flat = np.array([np.sin(a), np.cos(a), 0]), np.array([np.cos(a), -np.sin(a), 0])
        at = lambda r, z: np.array([0, AXIS, z]) + out * r
        wing(m, [(at(r, f), at(r, b), flat * t) for r, f, b, t in ((0.80, -7.95, -9.75, 0.13), (2.62, -8.75, -9.85, 0.07))], across, plane_paint(2.05, 1))
    # The pump-jet: a ring around the screw.
    ring = (28, 14, 6)[2 - fine]
    outer = [(-9.55, AXIS, 1.06, 1.06, 0), (-9.75, AXIS, 1.16, 1.16, 0), (-10.4, AXIS, 1.13, 1.13, 0), (-11.35, AXIS, 0.90, 0.90, 0)]
    m.skin(body(outer if fine == 2 else [outer[0], outer[3]] if fine == 0 else [outer[1], outer[3]], ring), shroud_paint)
    if fine:
        m.skin(body([(-9.55, AXIS, 1.06, 1.06, 0), (-10.3, AXIS, 0.98, 0.98, 0), (-11.35, AXIS, 0.84, 0.84, 0)] if fine == 2 else [(-9.75, AXIS, 1.06, 1.06, 0), (-11.35, AXIS, 0.86, 0.86, 0)], ring), "dark", inside=True)
        for z, r0, r1, back in ((-11.35, 0.84, 0.90, True),):
            for a, b in zip(np.linspace(0, 2 * np.pi, ring + 1)[:-1], np.linspace(0, 2 * np.pi, ring + 1)[1:]):
                p = lambda r, t: oval(z, AXIS, r, r, 0, [t])[0]
                m.face([p(r0, a), p(r1, a), p(r1, b), p(r0, b)], "steel")
        m.skin(body([(-9.75, AXIS, 0.84, 0.84, 0), (-10.6, AXIS, 0.52, 0.52, 0), (-11.3, AXIS, 0.26, 0.26, 0), (-11.55, AXIS, 0.0, 0.0, 0)] if fine == 2 else [(-9.75, AXIS, 0.84, 0.84, 0), (-11.55, AXIS, 0.0, 0.0, 0)], 14 if fine == 2 else 6), "steel")
    else:
        m.face([oval(-11.35, AXIS, 0.9, 0.9, 0, [a])[0] for a in np.linspace(0, 2 * np.pi, 6, endpoint=False)], "dark")


def sail_top(s):
    look = sheet(s, BLUE, 0.6, 0.05)
    lay(look, inside(np.abs(s.P[..., 0]), -1, 0.24) * inside(s.P[..., 2], 3.0, 3.75), (0.09, 0.10, 0.11), 0.7, 0.1, bump=-0.03)
    return look


def moray_ears(m, count):
    """The flank arrays lie on the hull like long plates with slanted ends."""
    a0, a1 = np.pi / 2 - 0.40, np.pi / 2 - 0.10
    for side in (-1, 1):
        places = [5.15, 4.95, 3.0, 0.4, -2.2, -4.35, -4.55]
        rows = [hull_at(z, side * np.linspace(a0 - 0.06, a1 + 0.06, count), out) for z, out in zip(places, (-0.02, 0.10, 0.10, 0.10, 0.10, 0.10, -0.02))]
        for z, row in zip(places, rows):
            row[[0, -1]] = hull_at(z, side * np.array([a0 - 0.10, a1 + 0.10]), -0.02)
        m.skin(rows, array_paint, closed=False)


def moray():
    """NATO's hunter: a smooth dark drop without a gun. It hears first, and shows as little as it can."""
    m = Model(1536, 32)
    m.levels = (0, 1)
    moray_shape(m, 2)
    moray_ears(m, 5)
    # The screw turns in its ring: many crooked blades, which make little noise.
    m.part = 3
    for n in range(9):
        a = n * 2 * np.pi / 9
        p = lambda r, t, z: oval(z, AXIS, r, r, 0, [t])[0]
        q = [p(0.30, a, -10.62), p(0.30, a + 0.34, -10.95), p(0.82, a + 0.62, -11.0), p(0.82, a + 0.22, -10.66)]
        m.face(q, bronze)
        m.face(q[::-1], bronze)
    m.part = 0
    # Masts, small and few.
    m.tube([0, 6.35, 2.55], [0, 7.55, 2.55], 0.10, "steel", 8)
    m.box([0, 7.62, 2.57], [0.25, 0.30, 0.34], "dark", taper=(0.9, 0.8))
    m.tube([0.0, 6.35, 1.75], [0.0, 7.15, 1.75], 0.13, "enamel", 8)
    m.lathe([0, 7.15, 1.75], [(0.20, 0), (0.20, 0.18), (0.12, 0.31), (0, 0.35)], ["enamel", "enamel", "enamel"], 8)
    m.tube([0, 6.35, 1.05], [0, 7.75, 1.05], 0.05, "dark", 6)
    m.fine = 2
    m.box([0, 7.63, 2.75], [0.14, 0.13, 0.03], "blue_glow")
    m.box([0, 6.52, 4.02], [0.10, 0.12, 0.10], "white_lamp")
    for side in (-1, 1):
        for z in (6.1, -6.2):       # cleats
            m.box([side * 0.46, 3.92 if z > 0 else 3.62, z], [0.10, 0.16, 0.34], "steel", taper=(0.7, 0.8))
    for z in (5.9, -2.0, -4.2):     # the small ears of a second sonar
        m.lathe([0, 3.90 if z > -3 else 3.74, z], [(0.13, 0), (0.12, 0.17), (0.0, 0.22)], "dark", 8)
    m.fine = 0
    m.levels, m.finer = (2,), 0.6
    moray_shape(m, 1)
    moray_ears(m, 3)
    m.beam([0, 6.3, 2.55], [0, 7.75, 2.55], 0.20, "steel")
    m.beam([0, 6.3, 1.75], [0, 7.45, 1.75], 0.24, "enamel")
    m.beam([0, 6.3, 1.05], [0, 7.75, 1.05], 0.09, "dark")
    m.levels, m.finer = (3,), 0.25
    moray_shape(m, 0)
    return m


# ---- The aprons beside the Airship Mast ----

def apron_top(s):
    """Concrete with a place painted on it for one jet, and what its engine has done to the ground."""
    x, z = np.abs(s.P[..., 0]) - 13, s.P[..., 2]
    look = [np.broadcast_to(np.asarray(v, float), s.P.shape if n == 0 else s.P.shape[:2]).copy() for n, v in enumerate(Paint.concrete(s, (0.60, 0.585, 0.56), 2.0))]
    worn = 1 - 0.75 * smooth(0.50, 0.66, noise(s.P, 0.5, 45))
    white, yellow = (0.84, 0.82, 0.76), (0.80, 0.56, 0.08)
    # A frame in the colour of the side, a line to steer along, marks for nose and wheels.
    frame = np.maximum(np.abs(x) - 3.52, np.abs(z + 0.1) - 7.6)
    lay(look, inside(frame, -0.28, 0.0) * worn, RED, 0.6)
    lay(look, inside(frame, -0.40, -0.31) * worn, white, 0.6)
    lay(look, inside(np.abs(x), -1, 0.09) * inside(z, -4.6, 7.0) * worn, yellow, 0.6)
    lay(look, inside(np.abs(x), -1, 1.15) * inside(z, 5.75, 5.97) * worn, yellow, 0.6)
    lay(look, inside(np.abs(np.hypot(x, z - 0.3) - 1.75), -1, 0.07) * worn, white, 0.6)
    # Black marks where the flame hits the ground, wet spots of oil.
    way = np.hypot(x * 1.15, (z + 7.1) * 0.75)
    burnt = (1 - smooth(0.4, 2.7, way + 1.3 * (noise(s.P, 0.9, 48) - 0.5)))
    lay(look, burnt * 0.86, (0.075, 0.068, 0.062), 0.95)
    lay(look, 0.55 * inside(np.abs(np.abs(x) - 0.95), -1, 0.13, 0.05) * inside(z, -5.5, 2.5, 1.2) * smooth(0.35, 0.6, noise(s.P, 0.8, 52)), (0.16, 0.155, 0.15), 0.8)
    oil = smooth(0.62, 0.70, noise(s.P, 1.1, 57)) * inside(np.abs(x), -1, 2.4, 0.6)
    lay(look, 0.6 * oil, (0.12, 0.115, 0.12), 0.25)
    return look


def drum(m, x, z, material, y, fine):
    m.lathe([x, y, z], [(0.33, 0), (0.33, 0.30), (0.355, 0.32), (0.33, 0.34), (0.33, 0.62), (0.355, 0.64), (0.33, 0.66), (0.33, 0.96)] if fine else [(0.34, 0), (0.34, 0.96)], material, 12 if fine else 7, cap="steel")


def mast_apron():
    """A place for a jet on each side of the mast: concrete, lamps, a wall against the blast, and a pump that feeds it."""
    m = Model(1024, 33)
    high = 0.15
    for side in (-1, 1):
        x = 13 * side
        m.box([x, (high - 0.35) / 2, 0], [8.0, high + 0.35, 18.0], "concrete", apron_top)
        # The wall behind the jet leans back and throws the blast upwards.
        m.face([[x - 3.3, high, -7.75], [x + 3.3, high, -7.75], [x + 3.3, 1.55, -8.45], [x - 3.3, 1.55, -8.45]], blast_paint)
        m.face([[x + 3.3, high, -8.75], [x - 3.3, high, -8.75], [x - 3.3, 1.55, -8.45], [x + 3.3, 1.55, -8.45]], "steel")
        for end in (-1, 1):
            q = [[x + end * 3.3, high, -7.75], [x + end * 3.3, high, -8.75], [x + end * 3.3, 1.55, -8.45]]
            m.face(q if end > 0 else q[::-1], "hazard")
        # The pump beside the nose. Its hose lies on the ground, and a cable runs to the mast.
        px, pz = side * 10.0, 7.0
        m.box([px, high + 0.52, pz], [1.0, 1.04, 1.5], pump_paint, "team", taper=(0.92, 0.94))
        for levels, fine in (((0, 1), True), ((2,), False)):
            m.levels, m.finer = levels, 1.0 if fine else 0.6
            # The cradle that a landed jet rests in, between its missiles.
            for z in (2.2, -2.1):
                m.box([x, high + 0.03, z], [1.8, 0.06, 0.62], "steel")
                for dx in (-0.68, 0.68):
                    m.box([x + dx, high + 0.15, z], [0.30, 0.20, 0.56], "yellow", "rubber", taper=(0.6, 0.9))
            m.tube([px + side * 0.45, high + 0.52, pz - 0.36], [px + side * 0.72, high + 0.52, pz - 0.36], 0.36, "yellow", 12 if fine else 7)
            hose = [[px + side * 0.62, high + 0.20, pz - 0.55], [px + side * 0.95, high + 0.05, pz - 1.1], [px + side * 1.5, high + 0.05, pz - 1.5], [px + side * 1.75, high + 0.05, pz - 2.3], [px + side * 1.45, high + 0.05, pz - 3.0], [px + side * 1.8, high + 0.05, pz - 3.7]]
            m.pipe(hose if fine else hose[::2], 0.065, "dark", 6 if fine else 3)
            m.pipe([[px - side * 0.45, high + 0.16, pz], [side * 9.1, high + 0.16, pz - 0.2], [side * 8.3, 0.70, pz - 1.8], [side * 6.2, 0.75, pz - 2.6]], 0.085, "dark", 6 if fine else 3)
            # Drums in the outer corner behind the wing.
            for dx, dz, paint in ((15.9, -6.5, "team"), (16.5, -7.05, "copper"), (15.75, -7.3, "copper"), (16.55, -6.25, "team")):
                drum(m, side * dx, dz, paint, high, fine)
            # Lamps along the edges.
            for lx in (9.35, 16.65):
                for lz in (8.65, 3.6, -4.4) if lx > 10 else (8.65, 3.6):
                    if fine:
                        m.box([side * lx, high + 0.08, lz], [0.26, 0.16, 0.26], "steel", taper=(0.8, 0.8))
                    m.box([side * lx, high + (0.21 if fine else 0.13), lz], [0.17, 0.10 if fine else 0.26, 0.17], amber)
            for lx in (-2.9, 2.9):
                m.box([x + lx, 1.62, -8.45], [0.18, 0.14, 0.18], "light")
        m.levels, m.finer = None, 1.0
        m.fine = 2
        for lx in np.linspace(-2.7, 2.7, 5):
            m.beam([x + lx, high, -8.95], [x + lx, 1.2, -8.55], 0.10, "steel")
        m.fine = 0
    return m


def pump_paint(s):
    return Paint.enamel(s, (0.74, 0.70, 0.60))


def amber(s):
    return Paint.light(s, (1.0, 0.72, 0.30))


def blast_paint(s):
    """Steel plates, black with soot in the middle, hazard paint on top."""
    look = [np.broadcast_to(np.asarray(v, float), s.P.shape if n == 0 else s.P.shape[:2]).copy() for n, v in enumerate(Paint.steel(s, (0.40, 0.41, 0.42)))]
    top = smooth(1.24, 1.26, s.P[..., 1])
    look[0] = look[0] * (1 - top[..., None]) + np.asarray(Paint.hazard(s)[0]) * top[..., None]
    x = np.abs(s.P[..., 0]) - 13
    seam(look, np.abs((x / 1.1) % 1 - 0.5) * 1.1 - 0.55, 0.05, 0.03, 0.6)
    soot = (1 - smooth(0.3, 2.4, np.abs(x) + 0.9 * (noise(s.P, 0.6, 61) - 0.5))) * 0.8
    lay(look, soot, (0.06, 0.056, 0.052), 0.95, 0.1)
    return look


MODELS = {"comet": (comet, "units"), "moray": (moray, "units"), "mast-apron": (mast_apron, "buildings")}
