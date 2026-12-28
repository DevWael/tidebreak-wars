"""Gold, letters and the pieces of the vehicles that carry an economy. The vehicles themselves are in tools/blender/models/{nato,soviet}_vehicles.py."""
import numpy as np

import parts
from make_models import lattice, lines, noise, smooth, turn
from models.arsenal_soviet import lit, warm_copper  # noqa: F401  their names are kinds of paint
from models.ironward import brick, iron  # noqa: F401
from models.trucks import arc, axles, drum, fan, flank, frame, handle, mudguard, outside_mirror, pane, prism, ram, square_lamp, stack, steps, tail
from parts import ring
from shapes import Fine, Finish

PI = np.pi


# ---- Paint ----

def lumps(s, size, seed):
    """Uneven stones that lie side by side: how far each place is from the edge of its stone, from 0 to 1, and a number for each stone."""
    a, b = s.a / size, s.b / size
    i, j = np.floor(a), np.floor(b)
    first, second, own = np.full(a.shape, 9.0), np.full(a.shape, 9.0), np.zeros(a.shape)
    for di in (-1, 0, 1):
        for dj in (-1, 0, 1):
            cell = np.stack([i + di, j + dj, i * 0 + 1], -1)
            x, y, tone = (lattice(cell, seed + n) for n in range(3))
            far = np.hypot(i + di + 0.15 + 0.7 * x - a, j + dj + 0.15 + 0.7 * y - b)
            nearer = far < first
            second = np.where(nearer, first, np.minimum(second, far))
            own = np.where(nearer, tone, own)
            first = np.where(nearer, far, first)
    return np.clip((second - first) / 0.6, 0, 1), own


def gold(s):
    """Lumps of gold. They hold just enough green, or the red paint of a side would swallow them: see the shaders."""
    inside, own = lumps(s, 0.30, 141)
    share = np.clip(0.55 * smooth(0.0, 0.55, inside) + 0.45 * own + 0.35 * (noise(s.P, 0.10, 142, 2) - 0.5), 0, 1)[..., None]
    colour = np.array([0.34, 0.272, 0.03]) * (1 - share) + np.array([0.95, 0.75, 0.10]) * share
    return colour, 0.62, 0.15, 0.08, 0.05 * smooth(0.0, 0.6, inside)


def nugget_paint(s):
    fine = noise(s.P, 0.20, 143, 2)[..., None]
    face = 0.80 + 0.25 * float(np.mean(s.N[1])) + 0.10 * float(np.mean(s.N[0]))
    return (np.array([0.90, 0.713, 0.10]) * (1 - fine) + np.array([1.0, 0.80, 0.24]) * fine) * face, 0.45, 0.15, 0.09, 0


def beacon_light(s):
    return np.broadcast_to(np.array([1.0, 0.72, 0.16]), s.P.shape), 0.4, 0.0, 0.8, 0


def oxide(s):
    """Armour in the red-brown of old brick, with rivets along its edges. Dark enough to keep its colour beside the paint of the side."""
    colour, rough, metal, glow, bump = iron(s, (0.345, 0.236, 0.190))
    colour = np.stack([colour[..., 0], np.maximum(colour[..., 1], 0.78 * colour[..., 0] * smooth(0.38, 0.46, colour[..., 0])), colour[..., 2]], -1)     # bright rivets would take the paint of the side
    seam = np.maximum(lines(s.a, 1.7, 0.03), lines(s.b, 1.3, 0.03)) * (min(s.wide, s.high) > 1.0)
    return colour * (1 - 0.55 * seam)[..., None], 0.7, 0.2, glow, bump - 0.015 * seam


def riveted_team(s):
    """The same plates in the paint of the side."""
    side = np.minimum(np.abs(s.b), np.abs(s.high - s.b))
    rivet = (np.hypot((s.a + 0.14) % 0.28 - 0.14, side - 0.11) < 0.04) * (s.high > 0.35)
    colour, rough, metal, glow, bump = Finish.team(s)
    return colour * (1 - 0.25 * rivet)[..., None], rough, metal, glow, bump + 0.02 * rivet


def letters(s):
    """Envelopes that lie across each other, with a stamp on many. For the truck that carries the post of a mission. The glow keeps paper white under the coat of a country."""
    a, b = s.a / 0.62, s.b / 0.42
    i, j = np.floor(a), np.floor(b)
    x, y = a - i, b - j
    own = lattice(np.stack([i, j, i * 0 + 2], -1), 151)
    kind = lattice(np.stack([i, j, i * 0 + 3], -1), 152)
    edge = np.minimum(np.minimum(x, 1 - x) * 0.62, np.minimum(y, 1 - y) * 0.42)
    paper = np.array([0.86, 0.84, 0.77]) * (1 - own[..., None]) + np.array([0.97, 0.96, 0.93]) * own[..., None]
    paper = np.where((kind > 0.80)[..., None], np.array([0.80, 0.66, 0.46]), paper)                                   # some are brown
    stamp = (np.abs(x - 0.80) < 0.10) & (np.abs(y - 0.70) < 0.15) & (kind > 0.25)
    paper = np.where(stamp[..., None], np.array([0.20, 0.45, 0.38]), paper)
    return paper * (0.42 + 0.58 * smooth(0.0, 0.035, edge))[..., None], 0.85, 0.0, 0.20, 0.03 * smooth(0.0, 0.05, edge)


def parcel(s):
    string = np.maximum(np.abs(s.a % 0.24 - 0.12) < 0.015, np.abs(s.b % 0.24 - 0.12) < 0.015)[..., None]
    return np.where(string, np.array([0.90, 0.88, 0.80]), np.array([0.70, 0.53, 0.34])), 0.9, 0.0, 0.16, 0


for paint in (gold, nugget_paint, beacon_light, oxide, riveted_team, letters, parcel):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Shapes that several of them have ----

def tipped(m, *shape):
    """Normals that lean to the front. The paint of a country lies on all that looks up on a building, and gold must stay free of it."""
    return np.broadcast_to(m.way.T @ np.array([0, 0.56, 0.8285]), (*shape, 3))


def nugget(m, x, y, z, radius, kind=0, material="nugget_paint"):
    """A lump with flat sides. There are three shapes of it."""
    r = np.random.default_rng(kind % 3 + 5)
    turned, before = r.uniform(-0.2, 0.2, 5) + np.arange(5) * 2 * PI / 5, (m.at, m.way)
    far = r.uniform(0.75, 1.15, (2, 5))
    m.at = m.way @ np.array([x, y, z], float) + m.at
    c, t = np.cos(0.35 * np.sin(kind * 2.3)), np.sin(0.35 * np.sin(kind * 2.3))
    m.way = m.way @ turn(kind * 1.7) @ np.array([[1, 0, 0], [0, c, -t], [0, t, c]])
    row = lambda n, y, k: [[np.sin(t) * k * f * radius, y * radius, np.cos(t) * k * f * radius] for t, f in zip(turned, far[n])]
    with m.same(f"nugget {kind % 3}"):
        low, high = row(0, -0.25, 1.0), row(1, 0.45, 0.62)
        m.sheet([low, high], material, True, 1, coarse=([0, 1], range(6)))
        m.face(high, material, tipped(m, 5) if material.startswith("ore") else None)
    m.at, m.way = before


def heap(m, x0, x1, z0, z1, y, high, count, seed=1, size=(0.13, 0.26), sharp=1.0, materials=("gold", "nugget_paint")):
    """Gold that lies heaped between walls: y at the walls, high above that in the middle. count: how many single lumps lie on it."""
    r = np.random.default_rng(seed)
    bump = lambda u, v: high * ((1 - abs(u) ** 2.2) * (1 - abs(v) ** 2.6)) ** sharp * (0.90 + 0.16 * np.sin(5.1 * u + seed) * np.cos(4.3 * v + seed))
    at = lambda u, v: [x0 + (x1 - x0) * (u + 1) / 2, y + bump(u, v), z0 + (z1 - z0) * (v + 1) / 2]
    for first, last, across, along in ((0, 1, 9, 11), (2, 2, 7, 7), (3, 3, 4, 4)):
        with m.only(first, last), m.same(f"heap {seed} {x0}"):
            m.sheet([[at(u, v) for u in np.linspace(-1, 1, across)] for v in np.linspace(1, -1, along)], materials[0], crease=80, normals=tipped(m, along, across) if materials[0] == "ore" else None, coarse=(range(along), range(across)))
    for n in range(count):
        u, v = r.uniform(-0.80, 0.80), r.uniform(-0.85, 0.85)
        with m.only(0, 2 if n < count * 0.35 else 1 if n < count * 0.75 else 0):
            nugget(m, *at(u, v), r.uniform(*size), n, materials[1])


def tub(m, low, high, y0, y1, thick, material, inner="shadow", rim="pale", floor=None):
    """A hopper that is open on top. low and high: its outline below and on top, [(x, z), ...] against the clock as seen from above."""
    count = len(low)
    a, b = [np.array([x, y0, z]) for x, z in low], [np.array([x, y1, z]) for x, z in high]
    middle = np.mean(high, 0)
    c, d = ([np.array([x - np.sign(x - middle[0]) * thick, y, z - np.sign(z - middle[1]) * thick]) for x, z in line] for line, y in ((high, y1), (low, y0 + 0.1)))
    paints = material if isinstance(material, (list, tuple)) else [material] * count
    for n in range(count):
        k = (n + 1) % count
        m.face([a[n], a[k], b[k], b[n]], paints[n])
        m.face([b[n], b[k], c[k], c[n]], rim)
        m.face([d[k], d[n], c[n], c[k]], inner)
    if floor:
        m.face(d, floor)


def plank(m, x0, x1, outline, material, bevel=0.03):
    """A plate that stands along the vehicle. outline: [(z, y), ...], first the lower front corner, then the lower back one."""
    a, b = [[x1, y, z] for z, y in outline], [[x0, y, z] for z, y in outline]
    count = len(outline)
    m.solid([a, b[::-1]] + [[b[(n + 1) % count], a[(n + 1) % count], a[n], b[n]] for n in range(count)], material, bevel)


def lattice_arm(m, a, b, half, material, bays, name, thick=0.05):
    """A square arm of rods from a to b, along the length of the vehicle."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    spots = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    at = lambda t, n: a + (b - a) * t + half * np.array([spots[n % 4][0], spots[n % 4][1], 0])
    with m.only(0, 2):
        for n in range(4):
            with m.same(name + " rod"):
                m.beam(at(0, n), at(1, n), thick * 1.5, material)
    with m.only(0, 1):
        for k in range(bays):
            for n in range(4):
                with m.same(name + " brace"):
                    p, q = (k / bays, (k + 1) / bays)[::1 if (k + n) % 2 else -1]
                    m.tube(at(p, n), at(q, n + 1), thick * 0.7, material, 4, False, ends=False)
    with m.only(2):
        for n in range(4):
            m.face([at(0, n + 1), at(0, n), at(1, n), at(1, n + 1)][::-1], "mesh")
    with m.only(3):
        m.tube(a, b, half * 1.2, material, 4, False)


# ---- NATO ----

# ---- The Soviet Union ----

MODELS = {}    # the models themselves are in tools/blender/models now; other models still use the pieces and paints from here
