"""Words for aircraft, on top of kit.py and details.py. The nose looks along z, x > 0 is port, where the lamp is red.

From the normal height an aircraft is seen on level 2 and from above, so wings, backs, engines and rotors are on all levels; frames, legs and aerials are on 0 and 1;
rivets, seams and louvres are baked.

    b = Body(m, [(z, middle, half width, how high, how deep, square), ...])    a fuselage on smooth curves. b.skin() covers it or a part of it, and all that lies on it asks b.at()
    w = Wing(m, [(front, back, half its thickness), ...])                      a wing, a fin or an arm with the section of a real one. w.skin(), w.seam(), w.at()
    with twins(m, {8: 9}): for _ in m.both(): ...                              the mirrored side gets other parts: rotors that turn against each other, wings that beat"""
import sys
from contextlib import contextmanager
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent / "models"))
import naval as n  # noqa: E402, F401
import paints  # noqa: E402
from kit import Forge  # noqa: E402
from make_models import UP, lines, noise, smooth, unit  # noqa: E402
from naval import lathe_z, lit  # noqa: E402, F401

TURN = 2 * np.pi
SPREAD = [0.0, 0.015, 0.06, 0.14, 0.28, 0.45, 0.65, 0.85, 1.0]    # places on a wing from its front edge to its back edge


# ---- Paint. What must not wear the coat of a country keeps one colour below 0.235, or is far more red than blue. ----

def canopy(s):
    """Teal glass over a lit cockpit: the sky above, a breath of light from the instruments below."""
    up = smooth(0.0, 1.0, s.N[1])[..., None]
    low = smooth(0.55, 0.0, s.N[1]) * 0.22
    return np.array([0.015, 0.120, 0.140]) * (1 - up) + np.array([0.030, 0.265, 0.310]) * up, 0.12, 0.25, low, 0


def amberglass(s):
    """The same for the Soviet Union: smoked glass with a lamp behind it."""
    up = smooth(0.0, 1.0, s.N[1])[..., None]
    warm = smooth(0.75, 0.0, s.N[1])
    room = smooth(0.30, 0.75, noise(s.P, 3.0, 400, 1))[..., None] * up
    return np.array([0.72, 0.46, 0.13]) * (1 - up) + np.array([0.27, 0.19, 0.075]) * up + np.array([0.30, 0.19, 0.03]) * room, 0.14, 0.2, 0.16 + 0.30 * warm + 0.10 * room[..., 0], 0


def smokeglass(s):
    """Nearly black glass with a soft light in it, for those whose colour of the side is teal."""
    up = smooth(0.1, 1.0, s.N[1])[..., None]
    return np.array([0.030, 0.034, 0.040]) * (1 - up) + np.array([0.130, 0.142, 0.158]) * up, 0.12, 0.25, 0, 0


def hush_coat(s, base):
    """A dark coat that swallows radar: plates with a slightly different tone each."""
    colour = np.array(base) * (0.90 + 0.20 * noise(s.P, 1.6, 401) + 0.06 * (noise(s.P, 0.2, 402) - 0.5))[..., None]
    return colour, 0.62, 0.1, 0, 0


def flame(s):
    """What burns in an engine: white in the middle, orange at the rim."""
    far = np.hypot(s.a, s.b - s.high / 2) / np.maximum(min(s.wide, s.high) / 2, 0.01)
    hot = smooth(0.95, 0.15, far)[..., None]
    return np.array([0.92, 0.27, 0.03]) * (1 - hot) + np.array([1.0, 0.60, 0.16]) * hot, 0.6, 0.0, 0.28 + 0.14 * hot[..., 0], 0


def blueflame(s):
    far = np.hypot(s.a, s.b - s.high / 2) / np.maximum(min(s.wide, s.high) / 2, 0.01)
    hot = smooth(0.95, 0.15, far)[..., None]
    return np.array([0.02, 0.44, 0.52]) * (1 - hot) + np.array([0.16, 0.80, 0.86]) * hot, 0.6, 0.0, 0.28 + 0.12 * hot[..., 0], 0


def heated(s):
    """Steel around a flame: straw, brown and blue."""
    ring = noise(s.P * [0.6, 0.6, 1.4], 0.5, 403)[..., None]
    return (np.array([0.29, 0.24, 0.18]) * (1 - ring) + np.array([0.17, 0.17, 0.20]) * ring) * (0.85 + 0.3 * noise(s.P * [3, 3, 0.5], 0.2, 404))[..., None], 0.5, 0.5, 0, 0


def solar(s):
    """Cells for the sun: dark blue glass with silver lines, each cell a little different. Its model needs House = 1, or the blue becomes the colour of the side."""
    i, j = np.floor(s.P[..., 0] / 0.46), np.floor(s.P[..., 2] / 0.46)
    tone = (np.sin(i * 12.9898 + j * 78.233) * 43758.5453) % 1
    line = np.maximum(lines(s.P[..., 0], 0.46, 0.045), lines(s.P[..., 2], 0.46, 0.045))
    glint = smooth(0.62, 0.70, noise(s.P * [1, 1, 1], 2.4, 405)) * 0.35
    colour = np.array([0.050, 0.150, 0.370]) * (0.78 + 0.45 * tone + 1.6 * glint)[..., None]
    return colour * (1 - line[..., None]) + np.array([0.22, 0.50, 0.68]) * line[..., None], 0.12, 0.35, 0.05, 0.004 * line


def frost(s):
    """Cold that shines through ice: cyan, with white cracks."""
    crack = smooth(0.07, 0.0, np.abs(noise(s.P, 0.7, 406) - 0.5))
    soft = noise(s.P, 1.3, 407)
    return np.array([0.10, 0.58, 0.68]) * (0.66 + 0.50 * soft)[..., None] + np.array([0.08, 0.26, 0.24]) * crack[..., None], 0.18, 0.0, 0.14 + 0.20 * crack, 0.01 * crack


def ivory(s):
    ring = noise(s.P * [1, 1, 3], 0.4, 408)
    return np.array([0.90, 0.78, 0.47]) * (0.74 + 0.36 * ring)[..., None], 0.45, 0.0, 0, 0


def turquoise(s):
    """Enamel of a jeweller, deep and even."""
    return np.array([0.075, 0.560, 0.545]) * (0.80 + 0.35 * noise(s.P, 0.5, 409))[..., None], 0.22, 0.15, 0, 0


def jewel(s):
    far = np.hypot(s.a, s.b - s.high / 2) / np.maximum(min(s.wide, s.high) / 2, 0.01)
    return np.array([0.03, 0.76, 0.76]) * (1.05 - 0.45 * smooth(0.2, 1.0, far))[..., None], 0.1, 0.0, 0.34, 0


def copper(s):
    """Wire of a coil, warm from its own current: what glows a little keeps its colour."""
    turn = np.abs((s.P[..., 1] / 0.055) % 1 - 0.5) * 2
    return np.array([0.78, 0.42, 0.17]) * (0.62 + 0.42 * turn)[..., None], 0.32, 0.6, 0.12, 0.006 * turn


def lacquer(s):
    """Deep red lacquer. Only for those whose colour of the side is not red paint."""
    return np.array([0.60, 0.065, 0.045]) * (0.80 + 0.32 * noise(s.P, 0.9, 410))[..., None], 0.25, 0.1, 0, 0


def wasp(s):
    """Black and yellow rings around the body."""
    bar = smooth(-0.12, 0.12, np.sin(s.P[..., 2] * TURN / 1.9))[..., None]
    return np.array([0.90, 0.74, 0.08]) * bar + np.array([0.050, 0.048, 0.045]) * (1 - bar), 0.45, 0.0, 0, 0


def amber(s):
    """A yellow that no country paints over, with green enough that it is not red for unit.gdshader either."""
    return np.array([0.92, 0.75, 0.10]) * (0.86 + 0.2 * noise(s.P, 0.7, 411))[..., None], 0.5, 0.0, 0, 0


def flightdeck(s):
    """A runway in the sky: dark rough plates, rubber from wheels along the middle."""
    seam = np.maximum(lines(s.P[..., 0] - 0.7, 1.4, 0.035), lines(s.P[..., 2], 1.8, 0.035))
    wheels = smooth(1.5, 0.2, np.abs(np.abs(s.P[..., 0]) - 0.75)) * smooth(0.35, 0.65, noise(s.P * [1, 1, 0.12], 0.8, 412))
    return np.array([0.222, 0.232, 0.231]) * (0.92 + 0.22 * noise(s.P, 0.9, 413) - 0.30 * seam - 0.24 * wheels)[..., None], 0.95, 0.0, 0, -0.01 * seam


def lineyellow(s):
    return np.array([0.93, 0.70, 0.10]) * (0.80 + 0.28 * noise(s.P, 0.6, 414))[..., None], 0.8, 0.0, 0.0, 0


def russet(s):
    """Feathers the colour of rust, as the bearded vulture dyes its own."""
    return np.array([0.74, 0.50, 0.20]) * (0.72 + 0.42 * noise(s.P * [1, 1, 0.5], 0.5, 416))[..., None], 0.8, 0.0, 0, 0


def darkcloth(s):
    """Cloth over ribs, painted for the night."""
    rib = np.abs((s.P[..., 0] / 0.42) % 1 - 0.5) * 2
    return np.array([0.215, 0.205, 0.195]) * (0.78 + 0.22 * smooth(0.0, 0.5, rib) + 0.20 * (noise(s.P, 0.7, 417) - 0.5))[..., None], 0.9, 0.0, 0, -0.012 * smooth(0.0, 0.6, rib)


def chalk(s):
    """White lines that no country paints over: they are a breath warmer than white."""
    return np.array([0.98, 0.90, 0.60]) * (0.80 + 0.24 * noise(s.P, 0.5, 415))[..., None], 0.8, 0.0, 0.0, 0


_new = dict(canopy=canopy, amberglass=amberglass, smokeglass=smokeglass, flameglow=flame, blueglow=blueflame, heated=heated, solar=solar, frostglow=frost, ivory=ivory, turquoise=turquoise, jewelglow=jewel, copper=copper, lacquer=lacquer, wasp=wasp,
            amber=amber, flightdeck=flightdeck, lineyellow=lineyellow, chalk=chalk, russet=russet, darkcloth=darkcloth, stealth=lambda s: hush_coat(s, (0.200, 0.206, 0.222)), stealthdark=lambda s: hush_coat(s, (0.130, 0.135, 0.150)), greenlamp=lit((0.04, 0.80, 0.48), 0.40), amberlamp=lit((0.96, 0.46, 0.05), 0.40))
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"canopy", "amberglass", "smokeglass", "flameglow", "blueglow", "solar", "frostglow", "jewelglow", "greenlamp", "amberlamp", "blade"}
paints.BARE |= dict(stealth=0.35, stealthdark=0.45, turquoise=0.2, lacquer=0.2, ivory=0.1, copper=0.3)


# ---- How it is put together ----

def craft(size, seed, lighter=True):
    m = Forge(size, seed)
    m.lighter, m.dusty = lighter, False
    return m


@contextmanager
def twins(m, parts):
    """What is mirrored inside gets another part, such as {8: 9}."""
    start = len(m.shapes)
    yield m
    for shape in m.shapes[start:]:
        if shape.mirror is not None and shape.part in parts:
            shape.part = parts[shape.part]


@contextmanager
def swapped(m):
    """What is made inside is written for port and stands to starboard, or the other way round."""
    start = len(m.shapes)
    yield m

    def other(make):
        return lambda quality: [(np.asarray(points)[::-1] * [-1, 1, 1], paint, np.asarray(spots)[::-1] * [-1, 1], *rest) for points, paint, spots, *rest in make(quality)]
    for shape in m.shapes[start:]:
        for one in (shape, *shape.carved):
            one.make = other(one.make)


@contextmanager
def part(m, number):
    before, m.part = m.part, number
    yield m
    m.part = before


@contextmanager
def frame(m, at, ahead=(0, 0, 1), up=(0, 1, 0)):
    """What is made inside looks along ahead instead of z."""
    old = m.at, m.way
    z = unit(ahead)
    x = unit(np.cross(up, z))
    m.at, m.way = np.asarray(at, float), np.stack([x, np.cross(z, x), z], 1)
    yield m
    m.at, m.way = old


def curve(x, y, at):
    """A smooth curve through the points that never swings past them."""
    x, y, at = np.asarray(x, float), np.asarray(y, float), np.asarray(at, float)
    h, d = np.diff(x), np.diff(y) / np.diff(x)
    slope = np.empty(len(x))
    slope[0], slope[-1] = d[0], d[-1]
    for k in range(1, len(x) - 1):
        slope[k] = 0 if d[k - 1] * d[k] <= 0 else (h[k - 1] + h[k]) * 3 / ((2 * h[k] + h[k - 1]) / d[k - 1] + (h[k] + 2 * h[k - 1]) / d[k])
    k = np.clip(np.searchsorted(x, at) - 1, 0, len(x) - 2)
    t = np.clip((at - x[k]) / h[k], 0, 1)
    return (1 + 2 * t) * (1 - t) ** 2 * y[k] + t * (1 - t) ** 2 * h[k] * slope[k] + t * t * (3 - 2 * t) * y[k + 1] + t * t * (t - 1) * h[k] * slope[k + 1]


def between(places, low, high, sub=0):
    """The places from low to high with both ends, and so many more between each two."""
    own = sorted({low, high, *[p for p in places if low + 1e-3 < p < high - 1e-3]})
    return [a + (b - a) * k / (sub + 1) for a, b in zip(own[:-1], own[1:]) for k in range(sub + 1)] + [own[-1]]


class Body:
    """rows: z, the height of its middle, half its width, how high and how deep it is from there, and how square (2 is round). Angles are in degrees: 0 is port, 90 the back, 270 the belly."""

    def __init__(self, m, rows, around=24, x=0.0):
        self.m, self.around, self.x = m, around, x
        rows = sorted(tuple(r) + (r[3], 2.0)[len(r) - 4:] if len(r) < 6 else tuple(r) for r in rows)
        self.rows = np.array(rows, float)
        self.z = self.rows[:, 0]

    def form(self, z):
        return [curve(self.z, self.rows[:, k], z) for k in range(1, 6)]

    def at(self, z, a, out=0.0):
        y, w, up, low, square = self.form(z)
        t = np.radians(a)
        c, s = np.cos(t), np.sin(t)
        way = np.array([np.sign(c) * abs(c) ** (2 / square) * w, np.sign(s) * abs(s) ** (2 / square) * (up if s > 0 else low)])
        p = np.array([self.x + way[0], y + way[1], z])
        return p + self.normal(z, a) * out if out else p

    def normal(self, z, a):
        d, e = min(0.03, np.ptp(self.z) * 0.01), 1.5
        z = float(np.clip(z, self.z[0] + d, self.z[-1] - d))
        return unit(np.cross(self.at(z, a + e) - self.at(z, a - e), self.at(z + d, a) - self.at(z - d, a)))

    def top(self, z, out=0.0):
        return float(self.at(z, 90)[1]) + out

    def skin(self, paint, z0=None, z1=None, a0=0.0, a1=360.0, out=0.0, ends=None, sub=1, last=3, whole=False, crease=50):
        """Covers it from z0 to z1 and from the angle a0 to a1. What lies over another skin keeps a distance, or the baking finds both."""
        out = max(out, 0.05 * min(1, self.rows[:, 2].max())) if out else 0
        m, step = self.m, 360 / self.around
        z0, z1 = self.z[0] if z0 is None else z0, self.z[-1] if z1 is None else z1
        closed = a1 - a0 > 359
        turns = max(1, int(round((a1 - a0) / step)))
        zs = between(self.z, z0, z1)
        coarse = between(self.z[::2], z0, z1)

        def cover(rows, every):
            count = max(1 if not closed else 5, int(np.ceil(turns / every)))
            angles = np.linspace(a0, a1, count + 1)[:-1 if closed else None]
            return [[self.at(z, a, out) for a in angles] for z in rows], count
        for first, end, rows, every in ((0, 1, between(self.z, z0, z1, sub), 1), (2, 2, zs, 2), (3, 3, coarse, 3)):
            grid, _ = cover(rows, every)
            with m.only(first, min(end, last)):
                if first <= last:
                    make = lambda: m.sheet(grid, paint, closed, crease, coarse=(range(len(grid)), range(len(grid[0]) + 1)))
                    if whole:
                        with m.whole():
                            make()
                    else:
                        make()
                    for z, turned in ((rows[-1], False), (rows[0], True)) if ends else ():
                        ring = grid[-1] if not turned else grid[0][::-1]
                        if np.ptp(np.array(ring), 0).max() > 0.02:
                            m.face(ring, ends, coarse=list(range(len(ring))))
        return self

    def band(self, z, wide, thick, paint, a0=0.0, a1=360.0, last=2):
        """A hoop around it, as real iron."""
        m, closed = self.m, a1 - a0 > 359
        for first, end, every in ((0, 1, 1), (2, 3, 2)):
            count = max(4, int(np.ceil((a1 - a0) * self.around / 360 / every)))
            angles = np.linspace(a0, a1, count + 1)[:-1 if closed else None]
            with m.only(first, min(end, last)):
                m.sheet([[self.at(q, a, o) for a in angles] for q, o in ((z - wide / 2, -0.02), (z - wide / 2, thick), (z + wide / 2, thick), (z + wide / 2, -0.02))], paint, closed, 30, coarse=(range(4), range(len(angles) + 1)))

    def plate(self, z0, z1, a0, a1, thick, paint, cut=0.12, last=2, bolts=0.0):
        """A plate of armour that lies on it, with slanted edges."""
        m = self.m
        count = max(1, int(round((a1 - a0) / (360 / self.around))))
        ds = cut / max(z1 - z0, 0.01)
        zs = [z0, z0 + (z1 - z0) * ds, *between(self.z, z0, z1)[1:-1], z1 - (z1 - z0) * ds, z1]
        zs = sorted(set(zs))
        y, w, up, low, square = self.form((z0 + z1) / 2)
        da = np.degrees(cut / max(0.2, (w + up) / 2))
        angles = [a0, a0 + da, *np.linspace(a0, a1, count + 1)[1:-1], a1 - da, a1]
        angles = sorted(set(np.round(angles, 3)))
        grid = [[self.at(z, a, -0.03 if i in (0, len(zs) - 1) or k in (0, len(angles) - 1) else thick) for k, a in enumerate(angles)] for i, z in enumerate(zs)]
        with m.only(0, last):
            m.sheet(grid, paint, crease=28, coarse=(range(len(zs)), sorted({0, 1, *range(1, len(angles) - 1, 2), len(angles) - 2, len(angles) - 1})))
        if bolts:
            for a in (a0 + da * 1.8, a1 - da * 1.8):
                self.rivets([(z0 + cut * 1.8, a), (z1 - cut * 1.8, a)], bolts, out=thick)
            for z in (z0 + cut * 1.8, z1 - cut * 1.8):
                self.rivets([(z, a0 + da * 1.8), (z, a1 - da * 1.8)], bolts, out=thick)

    def path(self, points, step=0.3, out=0.0):
        """Places and normals along a line over it: points are (z, angle)."""
        places = []
        for (z0, a0), (z1, a1) in zip(points[:-1], points[1:]):
            long = np.linalg.norm(self.at(z0, a0) - self.at(z1, a1)) + abs(a1 - a0) * 0.004
            count = max(1, int(long / step))
            places += [(z0 + (z1 - z0) * k / count, a0 + (a1 - a0) * k / count) for k in range(count)]
        places.append(points[-1])
        return [self.at(z, a, out) for z, a in places], [self.normal(z, a) for z, a in places]

    def seam(self, points, wide=0.028, paint="seam", out=0.004):
        places, ways = self.path(points, 0.35, out)
        for a, b, w, v in zip(places[:-1], places[1:], ways[:-1], ways[1:]):
            self.m.gap([a, b], w + v, wide, paint)

    def rivets(self, points, step=0.2, radius=0.022, paint="bolt", out=0.0):
        places, ways = self.path(points, step, out)
        for p, w in zip(places, ways):
            self.m.bolts([p], w, radius, paint)

    def hoops(self, places, a0=0.0, a1=360.0, wide=0.028, rivets=0.0, radius=0.022):
        """Joints around it, with rivets beside them."""
        for z in places:
            self.seam([(z, a) for a in np.linspace(a0, a1, 9)], wide)
            if rivets:
                for side in (-0.08, 0.08):
                    self.rivets([(z + side, a) for a in np.linspace(a0, a1, 9)], rivets, radius)

    def lid(self, z0, z1, a0, a1, wide=0.03, bolts=0.2):
        """A lid in the skin, with fasteners inside of its joint."""
        self.seam([(z0, a0), (z1, a0), (z1, a1), (z0, a1), (z0, a0)], wide)
        dz, da = 0.07, (a1 - a0) * 0.10
        if bolts:
            self.rivets([(z0 + dz, a0 + da), (z1 - dz, a0 + da), (z1 - dz, a1 - da), (z0 + dz, a1 - da), (z0 + dz, a0 + da)], bolts, 0.018)

    def port(self, z, a, radius=0.16, paint="warmlamp", rim="gun", sides=12, last=1):
        """A round window in its rim."""
        at, way = self.at(z, a), self.normal(z, a)
        with self.m.only(0, last):
            self.m.tube(at - way * 0.06, at + way * 0.04, radius * 1.35, rim, sides)
            self.m.disc(at + way * 0.045, way, radius, paint, sides)


def frames(b, zs=(), angles=(), a0=0.0, a1=180.0, z0=None, z1=None, wide=0.035, paint="gun", out=0.015):
    """The bars of a canopy: hoops at zs, long ones at these angles. Baked: they are colour and light on every level."""
    z0, z1 = b.z[0] if z0 is None else z0, b.z[-1] if z1 is None else z1
    with b.m.baked():
        for z in zs:
            b.m.hose([b.at(z, v, out) for v in np.linspace(a0, a1, 14)], wide, paint, 6)
        for v in angles:
            b.m.hose([b.at(z, v, out) for z in np.linspace(z0, z1, 16)], wide, paint, 6)


def pane(b, z0, z1, a0, a1, paint="canopy", zs=(), angles=(), wide=0.035, frame_paint="gun", out=0.02):
    """Glass that lies in the skin of a body, with its frame."""
    b.skin(paint, z0, z1, a0, a1, out)
    if paint in ("canopy", "amberglass", "smokeglass") and a0 < 90 < a1:
        seated(b, z0, z1, a0, a1)
    frames(b, (z0, z1, *zs), (a0, a1, *angles), a0, a1, z0, z1, wide, frame_paint, max(out, 0.05 * min(1, b.rows[:, 2].max())) + 0.005)


def seated(b, z0, z1, a0=0, a1=180):
    """Remembers a canopy for tools/canopies.py, which turns it into real glass with somebody behind it."""
    if z1 - z0 > 0.9:
        b.m.canopies = [*getattr(b.m, "canopies", []), (b, z0, z1, a0, a1)]


def bubble(m, rows, paint="canopy", zs=(), angles=(90,), around=18, wide=0.035, frame_paint="gun", x=0.0, last=3, rim=True):
    """A canopy that stands on a back: the upper half of a body, with its frame."""
    b = Body(m, rows, around, x)
    b.skin(paint, a0=-10, a1=190, last=last)
    seated(b, b.z[0], b.z[-1])
    frames(b, zs, angles, 0, 180, b.z[0] + 0.02, b.z[-1] - 0.02, wide, frame_paint)
    if rim:
        for v in (2, 178):
            frames(b, (), (v,), wide=wide * 1.3, paint=frame_paint, z0=b.z[0] + 0.02, z1=b.z[-1] - 0.02)
    return b


class Wing:
    """stations from the root to the tip: its front point, its back point, half its thickness. A fin is a wing that stands. With curved=True it runs through them on smooth curves."""

    def __init__(self, m, stations, curved=False, camber=0.0):
        self.m, self.curved, self.camber = m, curved, camber
        self.front, self.back, self.thick = (np.array([np.asarray(s[k], float) for s in stations]) for k in range(3))
        self.u = np.arange(len(stations))
        span = (self.front[-1] - self.front[0]) + (self.back[-1] - self.back[0])
        self.out = unit(np.cross(span, self.back[0] - self.front[0]))

    @staticmethod
    def section(s):
        """The half of its thickness at this share of its depth: a round front edge, the thickest part at 0.3, a sharp back edge."""
        s = np.clip(s, 0, 1)
        return (0.2969 * np.sqrt(s) - 0.1260 * s - 0.3516 * s * s + 0.2843 * s ** 3 - 0.1036 * s ** 4) / 0.10

    def ends(self, u):
        if self.curved:
            get = lambda v: np.array([curve(self.u, v[:, k], u) for k in range(3)])
            return get(self.front), get(self.back), float(curve(self.u, self.thick, u))
        get = lambda v: np.array([np.interp(u, self.u, v[:, k]) for k in range(3)])
        return get(self.front), get(self.back), float(np.interp(u, self.u, self.thick))

    def at(self, u, s, side=1, out=0.0):
        """u: which station, or between two. s: from the front edge (0) to the back edge (1). side: 1 on top, -1 below."""
        front, back, thick = self.ends(u)
        high = side * thick * self.section(s) + self.camber * thick * np.sin(np.pi * np.clip(s, 0, 1))
        return front + (back - front) * s + self.out * (high + side * out)

    def skin(self, paint, u0=0, u1=None, s0=0.0, s1=1.0, low=None, sides=(1, -1), tip=True, sub=0, last=3, few=False):
        """Covers a part of it. low: the paint below."""
        m = self.m
        u1 = self.u[-1] if u1 is None else u1
        sub = 3 if self.curved and not sub else sub
        clip = lambda places: between(places, s0, s1)
        for first, end, us, chord in ((0, 1, between(self.u, u0, u1, sub), clip(SPREAD[::2] if few else SPREAD)), (2, 2, between(self.u, u0, u1, 1 if self.curved else 0), clip([0, 0.07, 0.32, 0.68, 1])), (3, 3, between(self.u, u0, u1), clip([0, 0.3, 1]))):
            if first > last:
                continue
            with m.only(first, min(end, last)):
                for side in sides:
                    places = chord if side > 0 or first else clip([0, 0.015, 0.08, 0.3, 0.65, 1])
                    places = places[::-1] if side > 0 else places
                    m.sheet([[self.at(u, s, side) for s in places] for u in us], (low or paint) if side < 0 else paint, crease=55, coarse=(range(len(us)), range(len(places))))
                if tip and u1 >= self.u[-1] - 1e-6 and self.thick[-1] > 0.012 and first < 3:
                    around = [self.at(u1, s, 1) for s in chord[::-1]] + [self.at(u1, s, -1) for s in chord[1:-1]]
                    m.face(around, paint, coarse=list(range(len(around))))
        return self

    def slab(self, u0, u1, s0, s1, thick, paint, sides=(1,), last=2, cut=0.05):
        """Something flat that lies on the wing: a field of cells, a plate, a walk. It has edges."""
        m = self.m
        s0, s1 = max(s0, 0.008), min(s1, 0.99)    # right on the edge its two sides would touch, and Blender breaks down
        thick = max(thick, 0.05 * min(1, self.thick.max() / 0.10))    # the baking must not find the wing below it
        us = between(self.u, u0, u1, 2 if self.curved else 0)
        ss = between([0.005, 0.02, 0.04, 0.07, 0.10, 0.14, 0.28, 0.45, 0.65, 0.85], s0, s1)
        for side in sides:
            row = lambda u, o, edge: [self.at(u, s0, side, -0.02), *[self.at(u, s, side, o) for s in ss], self.at(u, s1, side, -0.02)]
            grid = [[self.at(u0, s, side, -0.02) for s in (s0, *ss, s1)], *[row(u, thick, 0) for u in us], [self.at(u1, s, side, -0.02) for s in (s0, *ss, s1)]]
            grid = [r[::-1] for r in grid] if side > 0 else grid
            with m.only(0, last):
                m.sheet(grid, paint, crease=28, coarse=(range(len(grid)), sorted({0, 1, *range(1, len(grid[0]) - 1, 2), len(grid[0]) - 2, len(grid[0]) - 1})))

    def path(self, points, side=1, step=0.35, out=0.0):
        places = []
        for (u0, s0), (u1, s1) in zip(points[:-1], points[1:]):
            count = max(1, int(np.linalg.norm(self.at(u0, s0) - self.at(u1, s1)) / step))
            places += [self.at(u0 + (u1 - u0) * k / count, s0 + (s1 - s0) * k / count, side, out) for k in range(count)]
        return places + [self.at(*points[-1], side, out)]

    def seam(self, points, wide=0.03, sides=(1,), paint="seam"):
        for side in sides:
            places = self.path(points, side, out=0.006)
            for a, b in zip(places[:-1], places[1:]):
                self.m.gap([a, b], self.out * side, wide, paint)

    def rivets(self, points, step=0.22, radius=0.022, side=1, paint="bolt"):
        self.m.bolts(self.path(points, side, step), self.out * side, radius, paint)

    def flap(self, u0, u1, s0=0.74, wide=0.05, sides=(1,)):
        """A flap at the back edge with dark joints and its hinges."""
        self.seam([(u0, 0.99), (u0, s0), (u1, s0), (u1, 0.99)], wide, sides)
        with self.m.baked():
            for t in (0.2, 0.5, 0.8):
                at = self.at(u0 + (u1 - u0) * t, s0, 1, 0.02)
                self.m.box(at, [0.07, 0.05, 0.22], "seam")

    def panels(self, count=4, rivets=0.0):
        """Joints across and along, as a wing has them."""
        last = self.u[-1]
        for t in np.linspace(0, last, count + 2)[1:-1]:
            self.seam([(t, 0.06), (t, 0.98)], 0.026)
            if rivets:
                self.rivets([(t + 0.02 * last, 0.10), (t + 0.02 * last, 0.72)], rivets)
        self.seam([(0.02, 0.12), (last * 0.98, 0.12)], 0.026)
        self.seam([(0.02, 0.55), (last * 0.98, 0.55)], 0.022)


# ---- Engines ----

def nacelle(m, x, y, rows, paint, around=16, last=3, ends=None, sub=1, crease=50):
    """A round body along z. rows: (z, radius) or (z, radius, middle)."""
    b = Body(m, [(r[0], r[2] if len(r) > 2 else y, r[1], r[1], r[1], 2) for r in rows], around, x)
    b.skin(paint, ends=ends, sub=sub, last=last, crease=crease)
    return b


def nozzle(m, x, y, z, radius, long=0.9, petals=14, paint="heated", fire="flameglow", name=None, last=3, deep=0.45):
    """Leaves of steel around a flame. z: where it ends at the back."""
    with m.same(name or f"nozzle {radius} {long} {fire}"), m.only(0, last):
        ring = lambda r, at, count: [[x + r * np.cos(t), y + r * np.sin(t), at] for t in np.arange(count) * TURN / count]
        with m.only(3):
            m.sheet([ring(radius * 0.84, z, 6), ring(radius * 1.04, z + long, 6)], paint, True, 70, coarse=(range(2), range(7)))
            m.disc([x, y, z + 0.02], [0, 0, -1], radius * 0.8, fire, 12)
        for first, end, count in ((0, 1, petals), (2, 2, 8)):
            with m.only(first, end):
                m.sheet([ring(radius * 0.84, z, count), ring(radius, z + long * 0.55, count), ring(radius * 1.04, z + long, count)], paint, True, 60, coarse=((0, 2), range(count + 1)))
                m.sheet([ring(radius * 0.84, z, count), ring(radius * 0.76, z, count), ring(radius * 0.70, z + long * deep, count)][::-1], "dark", True, 60, coarse=((0, 2), range(count + 1)))
                m.disc([x, y, z + long * deep * 0.92], [0, 0, -1], radius * 0.74, fire, count)
        with m.baked():
            for t in (np.arange(petals) + 0.5) * TURN / petals:
                c, s = np.cos(t), np.sin(t)
                m.tube([x + c * radius * 0.85, y + s * radius * 0.85, z + 0.01], [x + c * radius * 1.03, y + s * radius * 1.03, z + long * 0.7], radius * 0.05, "dark", 6)


def intake(m, x, y, z, radius, lip="polished", deep=0.5, cone=0.0, blades=12, name=None, last=3):
    """A round mouth: a bright lip, a dark throat with the first row of blades, and a cone. z: the front of the lip."""
    with m.same(name or f"intake {radius} {cone}"), m.only(0, last):
        ring = lambda r, at, count: [[x + r * np.cos(t), y + r * np.sin(t), at] for t in np.arange(count) * TURN / count]
        with m.only(3):
            m.disc([x, y, z - radius * 0.05], [0, 0, 1], radius * 0.9, "black", 12)
        for first, end, count in ((0, 1, 18), (2, 2, 9)):
            with m.only(first, end):
                m.sheet([ring(radius * 1.02, z - radius * 0.22, count), ring(radius * 1.03, z - radius * 0.06, count), ring(radius * 0.95, z, count), ring(radius * 0.86, z - radius * 0.08, count)], lip, True, 70, coarse=((0, 2, 3), range(count + 1)))
                m.sheet([ring(radius * 0.86, z - radius * 0.08, count), ring(radius * 0.80, z - deep, count)], "dark", True, 60, coarse=(range(2), range(count + 1)))
                m.disc([x, y, z - deep * 0.9], [0, 0, 1], radius * 0.82, "black", count)
        with m.baked():
            for t in np.arange(blades) * TURN / blades:
                m.box([x + np.cos(t) * radius * 0.45, y + np.sin(t) * radius * 0.45, z - deep * 0.86], [0.03 + abs(np.cos(t)) * radius * 0.6, 0.03 + abs(np.sin(t)) * radius * 0.6, 0.03], "steel")
        if cone:
            lathe_z(m, x, y, z, [(-deep, radius * cone), (-deep * 0.35, radius * cone * 0.72), (deep * 0.25, 0.0)], "steel", 10)


def blades(m, at, axis, radius, count, chord, paint="blade", tip=None, root=0.12, pitch=0.95, name=None, way=1, thick=0.10, droop=0.0, sweep=0.0, start=0.0, last=3, share=0.84):
    """Twisted blades with a real section around an axis. way: 1 or -1, for those that turn the other way round."""
    axis = unit(axis)
    side = unit(np.cross(axis, [0, 0, 1.0] if abs(axis[1]) > 0.9 else [0, 1.0, 0]))
    form = [(root, 0.55, pitch), (0.34, 1.0, pitch * 0.68), (share, 0.90, pitch * 0.36), (1.0, 0.62, pitch * 0.26)]
    for k in range(count):
        a = start + k * TURN / count
        out = side * np.cos(a) + np.cross(axis, side) * np.sin(a)
        along = np.cross(axis, out) * way

        def row(s, wide, turned, flat):
            to = along * np.cos(turned) + axis * np.sin(turned)
            up = axis * np.cos(turned) - along * np.sin(turned)
            wide *= chord
            spot = np.asarray(at, float) + out * radius * s - axis * droop * s * s + along * sweep * chord * max(0, s - 0.5) * -2
            t = thick * wide * (1.4 - 0.9 * s)
            return [spot + to * wide * 0.5, spot + to * wide * 0.18 + up * t, spot - to * wide * 0.5] if flat > 0 else [spot - to * wide * 0.5, spot + to * wide * 0.18 - up * t * 0.6, spot + to * wide * 0.5]
        with m.same(name or f"blade {radius} {chord} {paint}"), m.only(0, last):
            for flat in (1, -1):
              with m.only(0, 3 if flat > 0 else 2):
                for rows, colour in ((form[:3] if tip else form, paint), (form[2:] if tip else [], tip)):
                    if len(rows) > 1:
                        grid = [row(*r, flat) for r in rows]
                        grid = grid if way > 0 else [g[::-1] for g in grid]
                        m.sheet(grid, colour, crease=60, coarse=([0, len(grid) - 1] if len(grid) < 4 else [0, 1, 3], range(3)))


def hub(m, x, y, z, radius, high, paint="gun", cap="polished", grips=0, reach=1.0, name=None):
    """The head of a rotor: a mast, a plate with the grips of its blades, a cap."""
    with m.same(name or f"hub {radius}"):
        with m.only(0, 1):
            m.lathe([x, y - high * 0.5, z], [(radius * 0.55, 0), (radius, high * 0.36), (radius, high * 0.62), (radius * 0.6, high * 0.8), (radius * 0.45, high)], paint, 12, cap=cap)
        with m.only(2, 3):
            m.lathe([x, y - high * 0.5, z], [(radius, high * 0.3), (radius * 0.6, high)], paint, 12, cap=cap)
        with m.only(0, 1):
            for t in np.arange(grips) * TURN / grips:
                c, s = np.cos(t), np.sin(t)
                m.tube([x + c * radius * 0.7, y, z + s * radius * 0.7], [x + c * reach, y, z + s * reach], radius * 0.24, paint, 6)


def duct(m, x, y, z, radius, high, thick, paint, lip="polished", inner="dark", sides=28, name=None, tail=0.75):
    """A ring around a fan that lies flat: a thick round lip above, thinner below. radius: of its inner side. y: its lower edge."""
    with m.same(name or f"duct {radius} {paint}"):
        r, t, h = radius, thick, high
        outer = [(r + t * 0.25, 0), (r + t * tail, h * 0.28), (r + t, h * 0.66), (r + t * 0.90, h * 0.86)]
        crown = [outer[-1], (r + t * 0.62, h), (r + t * 0.25, h * 0.97), (r, h * 0.80)]
        for first, last, count, skins in ((0, 1, sides, [(outer, paint), (crown, lip), ([(r, h * 0.80), (r, h * 0.25), outer[0]], inner)]),
                                          (2, 2, sides // 2 + 1, [([outer[0], outer[2], outer[3]], paint), ([outer[3], (r + t * 0.5, h), (r, h * 0.80)], lip), ([(r, h * 0.80), outer[0]], inner)]),
                                          (3, 3, 9, [([outer[0], (r + t * 0.95, h * 0.86)], paint), ([(r + t * 0.95, h * 0.86), (r, h * 0.80)], lip)])):
            with m.only(first, last):
                for profile, colour in skins:
                    m.sheet([[[x + np.sin(v) * q, y + up, z + np.cos(v) * q] for v in np.arange(count) * TURN / count] for q, up in profile], colour, True, 55, coarse=(range(len(profile)), range(count + 1)))


def bars(m, x, y, z, radius, count=3, wide=0.10, high=0.16, paint="gun", start=0.4, last=2, name=None):
    """Arms that carry the engine in the middle of a ring."""
    with m.only(0, last), m.same(name or f"bars {radius} {count}"):
        for t in start + np.arange(count) * TURN / count:
            c, s = np.cos(t), np.sin(t)
            a, b, q = np.array([x, y, z]), np.array([x + c * radius, y, z + s * radius]), np.array([-s, 0, c]) * wide / 2
            up = np.array([0, high, 0])
            m.solid([[a - q + up, a + q + up, b + q + up, b - q + up], [a + q, b + q, b + q + up, a + q + up], [b - q, a - q, a - q + up, b - q + up], [a + q, a - q, b - q, b + q]], paint)


# ---- What hangs under it ----

def missile(m, x, y, z, long, r, body="pale", nose="amber", fins="gun", name=None, last=3, sides=10, ring=True, fan=2.4):
    """z: its tip. It points along z."""
    with m.same(name or f"missile {long} {r} {nose}"), m.only(0, last):
        with m.only(0, 2):
            lathe_z(m, x, y, z - long, [(0, r * 0.70), (long * 0.04, r), (long * 0.70, r)], body, sides)
            lathe_z(m, x, y, z - long, [(long * 0.70, r), (long * 0.86, r * 0.86), (long * 0.96, r * 0.42), (long, 0.004)], nose, sides)
        with m.only(3):
            lathe_z(m, x, y, z - long, [(0, r), (long * 0.70, r)], body, 8)
            lathe_z(m, x, y, z - long, [(long * 0.70, r), (long, 0.004)], nose, 8)
        with m.only(0, 1):
            m.disc([x, y, z - long - 0.004], [0, 0, -1], r * 0.62, "black", 8)
            if ring:
                m.tube([x, y, z - long * 0.32], [x, y, z - long * 0.29], r * 1.06, "gun", sides, ends=False)
        with m.only(0, 2):
            for t in np.pi / 4 + np.arange(4) * TURN / 4:
                c, s = np.cos(t), np.sin(t)
                q = np.array([-s, c, 0]) * 0.012
                for z0, deep, reach in ((0.02, 0.16, fan), (0.52, 0.10, fan * 0.8)):
                    p = lambda k, d: np.array([x + c * r * k, y + s * r * k, z - long + long * d])
                    fin = [p(0.9, z0 + deep), p(0.9, z0), p(reach, z0), p(reach, z0 + deep * 0.35)]
                    m.solid([[v + q for v in fin][::-1], [v - q for v in fin]], fins)


def bomb(m, x, y, z, long, r, body="gun", nose="amber", fins="gun", band="polished", name=None, last=3):
    """A fat drop with a ring of fins. z: its tip."""
    with m.same(name or f"bomb {long} {r} {body}"), m.only(0, last):
        rows = [(0, r * 0.30), (long * 0.18, r * 0.52), (long * 0.46, r), (long * 0.70, r)]
        head = [(long * 0.70, r), (long * 0.88, r * 0.74), (long * 0.97, r * 0.32), (long, 0.004)]
        with m.only(0, 2):
            lathe_z(m, x, y, z - long, rows, body, 12)
            lathe_z(m, x, y, z - long, head, nose, 12)
            lathe_z(m, x, y, z - long, [(long * 0.02, r * 0.86), (long * 0.20, r * 0.92)], fins, 10)
            lathe_z(m, x, y, z - long, [(long * 0.20, r * 0.90), (long * 0.02, r * 0.84)], "dark", 10)
        with m.only(3):
            lathe_z(m, x, y, z - long, [(0, r * 0.7), (long * 0.5, r), (long, 0.004)], body, 6)
        with m.only(0, 1):
            m.tube([x, y, z - long * 0.52], [x, y, z - long * 0.47], r * 1.05, band, 12, ends=False)
            for t in np.pi / 4 + np.arange(4) * TURN / 4:
                c, s = np.cos(t), np.sin(t)
                m.box([x + c * r * 0.6, y + s * r * 0.6, z - long * 0.90], [0.03 + abs(c) * r * 0.55, 0.03 + abs(s) * r * 0.55, long * 0.16], fins)


def pylon(m, top, foot, long, wide=0.08, paint="shadow"):
    """A thin foot under a wing that holds something. top and foot: their middles."""
    top, foot = np.asarray(top, float), np.asarray(foot, float)
    p = lambda c, sx, sz, k=1: c + [sx * wide / 2, 0, sz * long / 2 * k]
    with m.only(0, 2):
        a, b = [p(top, x, z) for x, z in ((1, 1), (1, -1), (-1, -1), (-1, 1))], [p(foot, x, z, 0.8) for x, z in ((1, 1), (1, -1), (-1, -1), (-1, 1))]
        m.solid([[a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]][::-1] for k in range(4)], paint)


def wheel(m, x, y, z, radius=0.36, wide=0.24, hub_paint="steel", name=None):
    """A tyre with its hub. x, y, z: its middle."""
    with m.only(0, 2), m.same(name or f"tyre {radius}"):
        m.tube([x - wide / 2, y, z], [x + wide / 2, y, z], radius, "rubber", 14, bevel=min(0.05, wide * 0.25))
        m.tube([x - wide * 0.54, y, z], [x + wide * 0.54, y, z], radius * 0.52, hub_paint, 10)


def leg(m, points, radius=0.08, paint="steel"):
    with m.only(0, 1):
        m.hose(points, radius, paint, 6)


# ---- Lamps and signs ----

def tips(m, x, y, z, size=0.16, long=0.34, last=3):
    """The lamps on the tips of the wings: red to port, green to starboard."""
    for side, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, last):
            m.box([side * x, y, z], [size, size * 0.8, long], paint, bottom=True, taper=(0.6, 0.7))


def lamp(m, at, way, radius, paint="coollamp", rim="gun", last=1, sides=10, deep=0.05):
    at, way = np.asarray(at, float), unit(way)
    with m.only(0, last):
        m.tube(at - way * deep, at + way * deep, radius * 1.25, rim, sides)
        m.disc(at + way * (deep + 0.005), way, radius, paint, sides)


def quadline(m, points, wide, y, paint, last=2):
    """A flat line of paint on a deck, y above it. points: (x, z)."""
    for (x0, z0), (x1, z1) in zip(points[:-1], points[1:]):
        a, b = np.array([x0, y, z0]), np.array([x1, y, z1])
        q = unit(np.cross(UP, b - a)) * wide / 2
        with m.only(0, last):
            m.face([a - q, b - q, b + q, a + q], paint)


def gatling(m, at, way, long, radius, barrels=6, paint="gun", housing="shadow", name=None, last=2):
    """A bundle of barrels in rings."""
    at, way = np.asarray(at, float), unit(way)
    side = unit(np.cross(way, UP))
    up = np.cross(side, way)
    with m.only(0, last), m.same(name or f"gatling {long} {radius}"):
        m.tube(at - way * long * 0.12, at + way * long * 0.30, radius * 1.7, housing, 10)
        with m.only(0, 1):
            for t in np.arange(barrels) * TURN / barrels:
                p = at + (side * np.cos(t) + up * np.sin(t)) * radius * 0.72
                m.tube(p + way * long * 0.25, p + way * long, radius * 0.30, paint, 5)
            for t in (0.62, 0.96):
                m.tube(at + way * long * (t - 0.03), at + way * long * t, radius * 1.15, paint, 10)
        with m.only(2):
            m.tube(at + way * long * 0.25, at + way * long, radius, paint, 6)


def cannon(m, at, way, long, radius, paint="gun", sleeve="shadow", band="polished", name=None, last=3):
    """A gun: a thick sleeve, a band, a muzzle with a brake."""
    at, way = np.asarray(at, float), unit(way)
    p = lambda t: at + way * long * t
    with m.only(0, last), m.same(name or f"cannon {long} {radius}"):
        with m.only(3):
            m.tube(p(0), p(1), radius * 1.3, paint, 6, ends=False)
        with m.only(0, 2):
            m.tube(p(-0.08), p(0.40), radius * 1.7, sleeve, 10, thin=radius * 1.45, ends=False)
            m.tube(p(0.38), p(1), radius, paint, 10)
        with m.only(0, 1):
            m.tube(p(0.34), p(0.42), radius * 1.9, band, 10)
            m.tube(p(0.86), p(1.02), radius * 1.5, paint, 10)
        with m.only(0, 1):
            m.disc(p(1.02) + way * 0.006, way, radius * 0.8, "black", 10)


def feather(m, root, tip, wide, up=(0, 1, 0), paint="team", thick=0.03, edge=None, last=3, point=0.55, keep=0.22):
    """A long blade like a feather: a ridge along its middle, narrow at the root, broad near the end, then a point."""
    root, tip = np.asarray(root, float), np.asarray(tip, float)
    along = unit(tip - root)
    side = unit(np.cross(up, along))
    high = np.cross(along, side)
    rows = [(0.0, 0.55), (0.35, 0.90), (0.78, 1.0), (0.92, point), (1.0, 0.04)]
    grid = lambda k, rows=rows: [[root + (tip - root) * t - side * w * wide / 2 * s + high * (thick * k if s == 0 else 0) for s in ((-1, 0, 1) if k > 0 else (1, 0, -1))] for t, w in rows]
    with m.only(0, min(2, last)):
        for k in (1, -1):
            m.sheet(grid(k), paint, crease=70, coarse=([0, 2, 4], range(3)))
    if last > 2:
        with m.only(3):
            m.sheet([[r[0], r[2]] for r in grid(1, [(0.0, 0.7), (0.80, 1.0), (1.0, 0.1)])], paint, crease=70, coarse=(range(3), range(2)))
    if edge:
        with m.only(0, min(2, last)):
            a, b = root + high * thick * 1.02, root + (tip - root) * 0.90 + high * thick * 1.02
            m.face([a - side * wide * 0.055, a + side * wide * 0.055, b + side * wide * 0.035, b - side * wide * 0.035][::-1], edge)
