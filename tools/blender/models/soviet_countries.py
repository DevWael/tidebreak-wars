"""The vehicles that one country of the Soviet Union has for itself, in the style of soviet_units.py and soviet_vehicles.py: dark warm steel, brass, fire,
and large fields in the colour of the side. Each one shows from above what it is: a furnace of rockets, a ship on tracks, two missiles, a sun, a road,
a tiger, a turtle, a stair of drones, a cut stone."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import details as d  # noqa: E402
import gear as g  # noqa: E402
import paints
import model_parts as parts
import soviet as so
from kit import Forge
from make_models import UP, noise, smooth, unit
from soviet_units import cast as cast_, TURN, bed_edge, body, boiler_fittings, cab_fittings, exhaust, rivets, star
from soviet_vehicles import ball, cast, chassis, gear, nose, torus
from tanks import running_gear
from trucks import drum, prism


# ---- Paint: what glows or holds little red is no paint of a country and no colour of the side ----

def clay(s):
    """Burnt clay, darker where water comes through."""
    wet = smooth(0.45, 0.65, noise(s.P, 0.12, 191))
    return np.array([0.52, 0.36, 0.24]) * (0.80 + 0.25 * noise(s.P, 0.06, 192) - 0.22 * wet)[..., None], 0.85, 0.0, 0, 0


paints.Paint.clay = staticmethod(clay)


def frost(s):
    """Ice on cold iron: deep and clear in places, white with rime at its edges and where needles have grown, and a cold light far inside."""
    needle = np.clip(0.55 * noise(s.P * [1, 0.35, 1], 0.42, 201) + 0.6 * noise(s.P, 0.9, 202), 0, 1)[..., None]
    fern = noise(s.P * [2.6, 0.7, 2.6], 0.16, 204) * 0.6 + noise(s.P, 0.05, 205) * 0.4
    rime = np.clip(smooth(0.50, 0.66, fern) * 0.85 + smooth(0.20, 0.0, s.edge + 0.16 * (fern - 0.5)), 0, 1)[..., None]
    ice = np.array([0.07, 0.25, 0.34]) * (1 - needle) + np.array([0.22, 0.62, 0.74]) * needle
    return ice * (1 - rime) + np.array([0.74, 0.86, 0.92]) * rime, 0.22 + 0.55 * rime[..., 0], 0.0, (0.02 + 0.10 * needle[..., 0]) * (1 - rime[..., 0]), 0.03 * needle[..., 0] + 0.02 * rime[..., 0]


def sunfire(s):
    """The heart of the sun: yellow-hot."""
    hot = noise(s.P, 0.35, 203)[..., None]
    return np.array([1.0, 0.56, 0.08]) * (1 - hot) + np.array([1.0, 0.80, 0.22]) * hot, 0.6, 0.0, 0.42, 0


def _mirror(colour, glow=0.0):
    def paint(s):
        streak = smooth(0.35, 0.75, noise(s.P * [1.0, 0.6, 1.0], 0.9, 204))[..., None]
        edge = np.clip(s.edge / 0.05, 0, 1)[..., None]
        return np.array(colour) * (0.80 + 0.35 * streak) * (0.45 + 0.55 * edge), 0.12, 0.7, glow * edge[..., 0], 0
    return paint


def road(s):
    """The top of a floating road: dark, with worn wheel tracks."""
    worn = smooth(0.34, 0.24, np.abs(np.abs(s.P[..., 0]) - 0.80))
    return np.array([0.200, 0.188, 0.170]) * (0.80 + 0.35 * noise(s.P, 0.5, 205) - 0.22 * worn)[..., None], 0.95, 0.0, 0, 0


def tigerskin(s):
    """The coat of a tiger: broad black stripes run in from both edges. Between them is a light red that the shader takes for the colour of the side,
    because paint whose name ends in "team" would turn the stripes into that colour too."""
    x, z = np.abs(s.P[..., 0]), s.P[..., 2]
    colour, *rest = np.array([1.0, 0.66, 0.62]) * (0.94 + 0.06 * noise(s.P, 0.8, 206))[..., None], 0.5, 0.05, 0, 0
    wave = ((z + 0.75 * x + 0.10 * np.sin(5 * x)) / 0.92) % 1
    wide = 0.12 + 0.24 * smooth(0.06, 0.75, x)
    bar = smooth(0.05, -0.02, np.abs(wave - 0.5) - wide / 2) * smooth(0.10, 0.20, x)
    return colour * (1 - bar[..., None]) + 0.05 * bar[..., None], *rest


MIRRORS = ("mirror_a", "mirror_b", "mirror_c", "mirror_d")
_new = dict(frost=frost, sunfire=sunfire, road=road, tigerskin=tigerskin,
            mirror_a=_mirror((0.10, 0.27, 0.42)), mirror_b=_mirror((0.15, 0.52, 0.62), 0.02), mirror_c=_mirror((0.205, 0.80, 0.90), 0.07), mirror_d=_mirror((0.06, 0.15, 0.24)),
            goldglass=_mirror((0.98, 0.80, 0.20), 0.10), goldshade=_mirror((0.76, 0.63, 0.12), 0.03))
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= set(_new)


# ---- Shapes ----

def tunnel(m, outline, z0, z1, materials, front, back=None, bevel=0.05):
    """A body along z with one paint for each of its sides. outline: x and y, against the clock as seen from the front."""
    n = len(outline)
    sides = [[[*outline[k], z0], [*outline[(k + 1) % n], z0], [*outline[(k + 1) % n], z1], [*outline[k], z1]] for k in range(n)]
    m.solid(sides + [[[x, y, z1] for x, y in outline], [[x, y, z0] for x, y in outline[::-1]]], list(materials) + [front, back or front], bevel)


def arc_guard(m, x0, x1, y, z, radius, start, end, count=7, material="team", thick=0.10):
    """A round mudguard over a wheel, for the side with x > 0. The angles go from above to the front."""
    path = [(z + radius * np.sin(t), y + radius * np.cos(t)) for t in np.linspace(end, start, count)]
    keep = tuple(range(0, count, 2)) if count % 2 else tuple(range(count))
    m.sheet([[[x1, q, p] for p, q in path], [[x0, q, p] for p, q in path]], material, crease=50, coarse=(range(2), keep))
    m.sheet([[[x1, y + (q - y) * (1 - thick / radius), z + (p - z) * (1 - thick / radius)] for p, q in path], [[x1, q, p] for p, q in path]], "iron", crease=50, coarse=(range(2), keep))


# ---- Russia ----

def furnace():
    """An oven on tracks: a vaulted box with eight great tubes, and fire glows in every one of them."""
    m = Forge(1024, 301)
    m.told = True
    m.lighter = True
    chassis(m, 1.42, 0.74, [2.42, 1.42, 0.42, -0.58, -1.58, -2.58], 0.42, (3.18, 0.80), (-3.48, 0.78), 0.40, 1.30, 1.52, -4.12, 3.92)
    nose(m, 1.42, 0.74, 1.30, 1.52, 3.92, 3.18, across=2, up=2, board=False, z0=-4.12)
    m.box([0, 1.62, -3.22], [2.10, 0.26, 1.30], "iron", bevel=0.05)
    d.louvres(m, [[-0.62, 1.755, -2.80], [0.62, 1.755, -2.80], [0.62, 1.755, -3.66], [-0.62, 1.755, -3.66]], count=5, deep=0.06, frame=0.06, material="lowsteel")
    for _ in m.both("rear"):
        exhaust(m, 1.30, 1.38, 2.62, -3.42, 0.27)
        with m.same("drum"):
            m.tube([0.10, 1.06, -3.90], [1.40, 1.06, -3.90], 0.30, "lowsteel", 12, bevel=0.04)
        with m.baked():
            for x in (0.40, 1.10):
                m.tube([x - 0.045, 1.06, -3.90], [x + 0.045, 1.06, -3.90], 0.322, "iron", 28)
    for x in (-0.55, 0.55):
        d.hatch(m, x, 1.55, 1.30, 0.27, scopes=3, material="forged")
    m.part = 1
    c = -0.9
    m.lathe([0, 1.52, c], [(1.40, 0), (1.40, 0.16), (1.24, 0.24)], "iron", 20, cap="iron")
    for _ in m.both("cheek"):
        prism_side = [(c + 0.75, 1.70), (c - 0.95, 1.70), (c - 0.45, 3.10), (c + 0.15, 3.10)]
        a, b = [[1.70, y, z] for z, y in prism_side], [[1.53, y, z] for z, y in prism_side]
        m.solid([a, b[::-1]] + [[a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]] for k in range(4)], "forged", 0.03)
        rivets(m, a, [1, 0, 0], 0.22, 0.032, 0.12, "forged")
        m.gap([[1.703, 2.10, c + 0.60], [1.703, 2.10, c - 0.83]], [1, 0, 0], 0.034)
        with m.baked():
            m.tube([1.75, 2.92, c - 0.12], [1.785, 2.92, c - 0.12], 0.13, "iron", 6)
        with m.only(0, 2):
            m.tube([1.60, 2.92, c - 0.12], [1.76, 2.92, c - 0.12], 0.26, "gilt", 12)
            m.tube([0.85, 1.76, c + 1.0], [0.85, 2.75, c + 1.25], 0.13, "iron", 8)
    # The oven. Its vault is one field in the colour of the side between hoops of iron.
    m.place(0, 3.0, c - 0.05, 0, -0.34)
    line = [(-1.50, -0.80), (1.50, -0.80), (1.50, 0.36), (1.28, 0.74), (0.74, 0.96), (-0.74, 0.96), (-1.28, 0.74), (-1.50, 0.36)]
    paint = ["dark", "lowsteel", "team", "team", "team", "team", "team", "lowsteel"]
    tunnel(m, line, -1.45, 1.48, paint, "iron", "lowsteel")
    for z, wide, high, stuff in ((-1.30, 0.22, 1.05, "iron"), (0.02, 0.20, 1.04, "iron"), (1.42, 0.34, 1.08, "iron")):
        with m.only(0, 3 if z != 0.02 else 2):
            tunnel(m, [(x * high, y * high) for x, y in line], z - wide / 2, z + wide / 2, [stuff] * 8, "iron", bevel=0.03)
    with m.only(0, 2):
        tunnel(m, [(x * 1.075, y * 1.075) for x, y in line], 1.12, 1.24, ["gilt"] * 8, "gilt", bevel=0.02)
    for x in (-1.04, -0.35, 0.35, 1.04):
        for y in (-0.38, 0.36):
            with m.same("tube"):
                with m.only(0, 2):
                    drum(m, x, y, [(1.55, 0.34), (1.82, 0.34), (1.84, 0.29), (1.80, 0.25)], ["gilt", "gilt", "lantern"], 12)    # hot at the lip: between brass and embers the picture would turn red, and red takes the colour of the side
                    drum(m, x, y, [(1.795, 0.249), (1.62, 0.02)], "ember", 12)    # a little smaller than the brass, or their pictures mix
                with m.only(3):
                    drum(m, x, y, [(1.55, 0.34), (1.82, 0.34)], "gilt", 6)
                    m.disc([x, y, 1.80], [0, 0, 1], 0.27, "ember", 8)
    # Plates of the vault with grips and hinges, slits in its walls through which the fire shows, and bolts around the tubes.
    roof = [[-0.74, 0.96, 1.10], [0.74, 0.96, 1.10], [0.74, 0.96, -1.18], [-0.74, 0.96, -1.18]]
    for b in ((0.045, 0.40), (0.53, 0.96)):
        for a in ((0.03, 0.485), (0.515, 0.97)):
            with m.only(0, 1):
                d.plate(m, roof, a, b, 0.055, "team", 0, slope=0.03)
            with m.baked(), m.thin():
                p = d.on(roof, (a[0] + a[1]) / 2, (b[0] + b[1]) / 2, 0.06)
                m.box(p, [0.24, 0.05, 0.05], "iron")
                for e in (-0.2, 0.2):
                    m.box(p + [e, 0, (b[1] - b[0]) * 1.06], [0.12, 0.05, 0.10], "iron")
    for _ in m.both("vault"):
        slant = [[1.28, 0.74, 1.10], [1.28, 0.74, -1.18], [0.74, 0.96, -1.18], [0.74, 0.96, 1.10]]
        for b in (0.24, 0.72):
            m.gap([d.on(slant, b, 0.03, 0.003), d.on(slant, b, 0.97, 0.003)], [0.4, 0.9, 0], 0.030)
        wall = [[1.50, -0.80, 1.10], [1.50, -0.80, -1.18], [1.50, 0.36, -1.18], [1.50, 0.36, 1.10]]
        for b in ((0.06, 0.38), (0.60, 0.94)):
            quad = [d.on(wall, p, r) for p, r in ((b[0], 0.30), (b[1], 0.30), (b[1], 0.84), (b[0], 0.84))]
            with m.only(0, 1):
                d.plate(m, quad, thick=0.045, material="lowsteel", bevel=0, slope=0.03)
            m.outline([d.on(quad, p, r, 0.047) for p, r in ((0, 0), (1, 0), (1, 1), (0, 1))], 0.075, 0.2, 0.026, 0.024)
            with m.baked(), m.thin():
                for r in (0.34, 0.50, 0.66):
                    m.solid([[d.on(quad, p, r + e, 0.052) for p, e in ((0.19, -0.055), (0.81, -0.055), (0.81, 0.055), (0.19, 0.055))]], "lantern")    # a hot rim, as on the tubes
                    m.solid([[d.on(quad, p, r + e, 0.058) for p, e in ((0.22, -0.035), (0.78, -0.035), (0.78, 0.035), (0.22, 0.035))]], "ember")
        m.row([1.503, -0.70, 1.02], [1.503, -0.70, -1.10], [1, 0, 0], 0.22, 0.028, "forged")
    front = 1.592
    with m.baked():
        for x in (-1.04, -0.35, 0.35, 1.04):
            for y in (-0.38, 0.36):
                m.bolts([[x + 0.385 * np.cos(q), y + 0.385 * np.sin(q), front] for q in np.arange(8) * TURN / 8 + TURN / 16], [0, 0, 1], 0.026, "steel")
    # The door of the oven, behind.
    with m.only(0, 2):
        for x in (-0.62, 0.62):
            with m.same("oven door"):
                m.box([x, 0, -1.50], [1.05, 1.10, 0.12], "iron", bottom=True, bevel=0.04)
                m.face([[x + 0.34, -0.10, -1.565], [x - 0.34, -0.10, -1.565], [x - 0.34, 0.12, -1.565], [x + 0.34, 0.12, -1.565]], "ember")
    for z in (-0.64, 0.72):
        rivets(m, [[1.22, 0.78, z - 0.40], [0.78, 0.965, z - 0.40], [0.78, 0.965, z + 0.40], [1.22, 0.78, z + 0.40]], [0.3, 0.9, 0], 0.26, 0.03, 0.03)
        rivets(m, [[-0.78, 0.965, z - 0.40], [-1.22, 0.78, z - 0.40], [-1.22, 0.78, z + 0.40], [-0.78, 0.965, z + 0.40]], [-0.3, 0.9, 0], 0.26, 0.03, 0.03)
    # On the vault: a number, a habit, scale of heat around the mouths, a kettle that always boils.
    for s in (1, -1):
        slant, n = [[s * 1.28, 0.74, 1.10], [s * 1.28, 0.74, -1.18], [s * 0.74, 0.96, -1.18], [s * 0.74, 0.96, 1.10]], unit([s * 0.4, 0.92, 0])
        upper = [[s * 1.50, 0.36, 1.10], [s * 1.50, 0.36, -1.18], [s * 1.28, 0.74, -1.18], [s * 1.28, 0.74, 1.10]]
        q = unit([s * 0.38, 0.22, 0])
        if s < 0:
            slant, upper = [[p[1], p[0], p[3], p[2]] for p in (slant, upper)]
        a = (lambda t: t) if s > 0 else (lambda t: 1 - t)
        m.sign("number", d.on(upper, a(0.26), 0.50, 0.006), q, 0.36, on="team"), m.sign("habit" if s > 0 else "joke", d.on(upper, a(0.72), 0.50, 0.006), q, 0.36, on="team")
        for t in (0.10, 0.90):
            g.eye(m, d.on(slant, t, 0.5, 0.0), n, (0, 0, 1), 0.10, 0.034)
        with m.only(0, 1), m.thin():
            m.hose([[s * 1.52, -0.62, -1.0], [s * 1.62, -0.62, -1.0], [s * 1.62, -0.62, 1.0], [s * 1.52, -0.62, 1.0]], 0.024, "gilt", 5)
        m.tread([s * 1.5, 0.0, 0.0], 0.7, 0.35)
    m.place()
    m.part = 0
    furnace_gear(m)
    return m


def furnace_gear(m):
    """The stokers live on it: coal, shovels, a bench at the warm end, felt boots that dry, bread."""
    for s in (1, -1):
        x = s * 1.912
        for n, z in enumerate((1.555, 0.04, -1.47, -2.98)):
            g.grab(m, [x, 1.14, z - 0.16], [x, 1.14, z + 0.16], 0.055, 0.015, [s, 0, 0])
            m.tread([x, 0.8, z], 0.55, 0.5)
        m.sign("number", [x + s * 0.002, 0.98, 1.20], [s, 0, 0], 0.46), m.sign("tally" if s > 0 else "chalk", [x + s * 0.002, 0.98, -0.30], [s, 0, 0], 0.38), m.sign("patch", [x + s * 0.002, 0.98, -1.80], [s, 0, 0], 0.40, turned=0.05)
        m.tread([s * 1.5, 1.38, 1.6], 0.7, 0.6), m.tread([s * 1.5, 1.38, -2.6], 0.6, 0.5), m.tread([s * 0.6, 1.60, 1.7], 0.5, 0.5)
        g.eye(m, [s * 1.62, 1.378, 2.55], UP, (0, 0, 1), 0.09, 0.03)
    # Coal in a box in front, shovels on the guards, a bucket, an iron to poke the fire.
    with m.only(0, 2):
        m.box([1.56, 1.50, 1.60], [0.52, 0.26, 1.10], "iron", bevel=0.02)
    with g.near(m):
        for k in range(16):
            so_ = np.random.default_rng(k + 40)
            m.box([1.56 + so_.uniform(-0.19, 0.19), 1.64 + so_.uniform(0, 0.05), 1.60 + so_.uniform(-0.46, 0.46)], [0.15, 0.12, 0.14], "black", bevel=0.03)
    g.bucket(m, 1.56, 1.378, 0.84, 0.14, 0.24, "iron")
    g.shovel(m, [-1.50, 1.378, 0.40], [-1.50, 1.378, 1.62], UP), g.shovel(m, [-1.72, 1.378, 1.80], [-1.72, 1.378, 0.62], UP, "bar")
    g.beam(m, [-1.55, 1.53, -3.10], [-1.55, 1.53, -1.60], 0.14, 2, "furnace log")
    g.jerry(m, -1.62, 1.378, 2.05, np.pi / 2, "iron"), g.jerry(m, -1.62, 1.378, 2.26, np.pi / 2, "bone")
    # On the engine: a bench across the warm lid, a pair of boots, a loaf on a cloth, a net.
    for x in (-0.86, 0.86):
        g.grab(m, [x, 1.752, -2.95], [x, 1.752, -3.35], 0.06, 0.016)
    m.sign("hot", [0.0, 1.756, -2.70], UP, 0.22, (0, 0, 1)), m.sign("oil", [0.84, 1.755, -3.66], UP, 0.34, (0, 0, 1))
    with g.near(m):
        for x in (-0.88, -0.74):
            m.box([x, 1.80, -3.60], [0.10, 0.09, 0.26], "sack", bevel=0.02), m.box([x, 1.92, -3.68], [0.10, 0.22, 0.11], "sack", bevel=0.02)
    g.net(m, 0.0, 1.62, 2.52, 1.10, 0.46, 0.24, 0, "furnace net", 14)


def icebreaker():
    """A ship on tracks: a tall bow with a blade of steel, a wheelhouse, a red-hot funnel, and at the stern two great drums under domes of ice."""
    m = Forge(1024, 302)
    m.told = True
    m.lighter = True
    # Along the ship: z, half the width of the deck and its height, half the width at the chine and its height, the keel, and the top of the bulwark.
    rows = np.array([(-4.95, 2.22, 2.10, 1.95, 1.58, 1.20, 2.30), (-1.0, 2.36, 2.10, 2.05, 1.58, 1.15, 2.32), (1.6, 2.36, 2.12, 2.00, 1.58, 1.10, 2.46), (3.3, 2.02, 2.20, 1.62, 1.56, 0.95, 2.78),
                     (4.7, 1.36, 2.34, 0.92, 1.50, 0.80, 3.10), (5.7, 0.70, 2.50, 0.40, 1.60, 0.95, 3.36), (6.32, 0.14, 2.62, 0.10, 1.90, 1.45, 3.54)])
    keep = (0, 2, 3, 4, 5, 6)
    for _ in m.both("side"):
        running_gear(m, 1.80, [3.05, 1.72, 0.39, -0.94, -2.27, -3.60], 0.50, 0.92, (3.82, 0.92), (-4.36, 0.88), 0.46)
        skin = lambda pick, material, crease=25: m.sheet([pick(*row) for row in rows], material, False, crease, coarse=(keep, range(len(pick(*rows[0])))))
        skin(lambda z, w, h, c, e, k, t: [(0, k, z), (c, e, z)], "dark")
        skin(lambda z, w, h, c, e, k, t: [(c, e, z), (w, h, z)], "lowsteel")
        skin(lambda z, w, h, c, e, k, t: [(w, h, z), (w + 0.03, t, z)], "team")
        skin(lambda z, w, h, c, e, k, t: [(w + 0.03, t, z), (max(w - 0.24, 0.0), t, z)], "team")
        skin(lambda z, w, h, c, e, k, t: [(max(w - 0.24, 0.0), t, z), (max(w - 0.26, 0.0), h, z)], "iron")
        skin(lambda z, w, h, c, e, k, t: [(max(w - 0.2, 0.0), h, z), (0, h + 0.02, z)], "forged")
        for a, b in zip(rows[:-1], rows[1:]):
            m.row([a[1] - 0.09, a[6] + 0.01, a[0]], [b[1] - 0.09, b[6] + 0.01, b[0]], UP, 0.34, 0.045, "forged")
            m.row([a[1] + 0.01, a[2] - 0.10, a[0]], [b[1] + 0.01, b[2] - 0.10, b[0]], [1, -0.3, 0.2], 0.30, 0.04, "forged")
        for z in (-3.6, -2.2, -0.8, 0.6):
            m.gap([[2.10, 1.62, z], [2.38, 2.10, z]], [1, -0.4, 0], 0.04)
        m.box([1.82, 1.50, -0.35], [1.02, 0.12, 8.5], "lowsteel", bottom=True)
        with m.only(0, 2):    # an anchor of brass
            m.box([1.12, 2.10, 4.82], [0.26, 0.55, 0.34], "gilt", bottom=True, bevel=0.05)
        d.lamp(m, 1.62, 2.98, 3.75, 0.34, 0.24)
        # A drum of cold under a dome of ice.
        x, z = 1.10, -3.62
        with m.same("cold"):
            m.lathe([x, 2.1, z], [(1.02, 0), (1.02, 0.36), (0.95, 0.42), (0.95, 1.42), (1.04, 1.48), (1.04, 1.74), (0.94, 1.78)], ["lowsteel", "lowsteel", "frost", "gilt", "gilt", "iron"], 18)
            m.lathe([x, 3.86, z], [(0.95, 0), (0.90, 0.34), (0.68, 0.70), (0.36, 0.90)], "frost", 18, cap="iron")
        with m.only(0, 2), m.same("stave"):
            for t in np.arange(6) * TURN / 6:
                m.place(x, 0, z, t)
                m.box([0, 3.02, 0.97], [0.16, 1.05, 0.12], "iron", bottom=True)
            m.place()
        # What makes it a vessel under pressure: bolts, a gauge, a valve, and ice that hangs from its rim.
        for t in np.arange(24) * TURN / 24:
            m.bolts([[x + 1.045 * np.sin(t), 3.71, z + 1.045 * np.cos(t)]], [np.sin(t), 0, np.cos(t)], 0.030, "forged")
        with m.only(0, 1):
            for k, t in enumerate(np.arange(15) * TURN / 15 + 0.12):
                p = np.array([x + 1.01 * np.sin(t), 3.60, z + 1.01 * np.cos(t)])
                m.tube(p, p - [0, 0.24 + 0.17 * ((k * 7) % 4) / 3, 0], 0.052, "frost", 5, thin=0.006)
            for t in np.arange(4) * TURN / 4 + 0.5:
                m.hose([[x + r * np.sin(t), h, z + r * np.cos(t)] for r, h in ((0.98, 3.86), (0.93, 4.22), (0.72, 4.58), (0.38, 4.78))], 0.042, "iron", 5)
            m.tube([x + 0.96, 2.95, z - 0.3], [x + 1.10, 2.95, z - 0.34], 0.15, "gilt", 12), m.disc([x + 1.105, 2.95, z - 0.342], [1, 0, -0.28], 0.12, "bone", 12)
            m.tube([x, 4.94, z], [x, 5.14, z], 0.045, "gun", 6)
            m.hose([[x + 0.20 * np.cos(t), 5.14, z + 0.20 * np.sin(t)] for t in np.linspace(0, TURN, 11)], 0.030, "red", 5)
            m.beam([x - 0.2, 5.14, z], [x + 0.2, 5.14, z], 0.032, "red"), m.beam([x, 5.14, z - 0.2], [x, 5.14, z + 0.2], 0.032, "red")
        with m.only(0, 2):
            m.lathe([x, 4.72, z], [(0.36, 0), (0.36, 0.16), (0.22, 0.24)], "gilt", 12, cap="iron")
            m.hose([[1.10, 4.86, -3.5], [1.20, 4.70, -2.5], [1.45, 3.3, -1.7], [1.66, 2.62, -0.6], [1.52, 2.50, 0.25], [1.36, 2.42, 0.62], [1.36, 2.14, 0.72]], 0.105, "iron", 9)
            m.lathe([1.36, 2.12, 0.72], [(0.22, 0), (0.22, 0.07), (0.13, 0.12), (0.13, 0.2)], ["gilt", "gilt", "iron"], 10)    # it goes down through the deck to the gun
            for p, q in (([1.215, 4.62, -2.42], [1.255, 4.48, -2.30]), ([1.44, 3.36, -1.74], [1.47, 3.22, -1.62]), ([1.60, 2.54, -0.10], [1.57, 2.52, 0.06])):
                m.tube(p, q, 0.155, "frost", 9)
        parts.lamp(m, 1.75, 1.9, -5.02, 0.10, "tail", -1, "red")
    m.face([[2.22, 2.30, -4.95], [-2.22, 2.30, -4.95], [-1.95, 1.58, -4.95], [1.95, 1.58, -4.95]][::-1], "lowsteel")
    m.box([0, 1.0, -0.6], [2.6, 0.9, 7.8], "dark", bottom=True)
    # The blade of the bow.
    stem = [(6.52, 3.66), (6.50, 2.60), (5.96, 1.20), (5.30, 0.62), (4.7, 0.62), (5.5, 1.6), (6.02, 2.60), (6.05, 3.66)]
    a, b = [[0.15, y, z] for z, y in stem], [[-0.15, y, z] for z, y in stem]
    for k in range(7):
        with m.only(0, 3 if k < 4 or k == 6 else 2):
            q = (k + 1) % 8
            m.face([a[k], a[q], b[q], b[k]][::-1], "gilt" if k < 3 else "iron")
    m.face([a[7], a[0], b[0], b[7]][::-1], "gilt")
    for i, j in ((0, 1), (1, 2), (2, 3)):
        m.face([a[i], a[7 - i], a[7 - j], a[j]][::-1], "iron")
        m.face([b[i], b[7 - i], b[7 - j], b[j]], "iron")
    # The wheelhouse with lit windows, and the funnel.
    z = -1.05
    cast(m, z, [(2.10, 1.30, 0.95, 0.95), (3.02, 1.26, 0.92, 0.92)], "lowsteel", 14, square=3.4)
    lit_house(m, z, [(3.02, 1.18, 0.86, 0.86), (3.46, 1.18, 0.86, 0.86)], 3.4, np.linspace(-2.75, 2.75, 10), [(0.42, -0.2, "black"), (-0.40, 0.25, "bone")])
    # A mast with a crow's nest: a barrel in which nobody is warm.
    m.tube([0, 3.72, z], [0, 6.35, z], 0.085, "iron", 8, thin=0.055)
    m.lathe([0, 4.95, z], [(0.26, 0), (0.36, 0.14), (0.38, 0.46), (0.36, 0.66)], "wood", 12, cap="dark")
    with m.only(0, 2):
        for h, r in ((5.08, 0.372), (5.44, 0.392)):
            m.lathe([0, h, z], [(r, 0), (r, 0.06)], "gilt", 12)
        m.beam([-0.62, 5.98, z], [0.62, 5.98, z], 0.055, "iron"), m.box([0, 6.40, z], [0.72, 0.12, 0.12], "bone", bottom=True, bevel=0.02)
    with m.only(0, 1):
        g.bust(m, 0, 5.46, z + 0.04, 0.4, "red")
        for side in (-1, 1):
            m.hose([[side * 0.60, 5.96, z], [side * 0.95, 4.8, z], [side * 1.22, 3.72, z]], 0.014, "rope", 4), m.tube([side * 0.58, 5.74, z], [side * 0.58, 5.92, z], 0.06, "lantern", 8)
        for h in np.arange(3.95, 4.9, 0.24):
            m.beam([-0.14, h, z + 0.09], [0.14, h, z + 0.09], 0.03, "gun")
    lid = cast(m, z, [(3.46, 1.44, 1.10, 1.02), (3.64, 1.44, 1.10, 1.02), (3.74, 1.30, 0.96, 0.90)], "team", 14, cap="team", square=3.4)
    rivets(m, lid[-1], UP, 0.30, 0.04, 0.10)
    exhaust(m, 0, 3.0, 5.42, -2.12, 0.46, 14, "funnel")
    parts.aerial(m, 0.95, 3.7, -0.9, 1.6)
    m.part = 1
    z = 1.6
    cast(m, z, [(2.12, 1.10, 1.10, 1.10), (2.36, 1.14, 1.14, 1.14)], "iron", 16, square=2)
    lid = cast(m, z, [(2.36, 1.14, 1.14, 1.14), (2.84, 1.04, 1.04, 1.04), (3.10, 0.80, 0.80, 0.80), (3.18, 0.60, 0.60, 0.60)], "team", 16, cap="team", square=2)
    rivets(m, lid[0], UP, 0.3, 0.035, 0.08)
    with m.only(0, 2):
        m.lathe([-0.30, 3.16, z - 0.2], [(0.28, 0), (0.28, 0.14), (0.18, 0.2)], "iron", 12, cap="iron")
    m.box([0, 2.80, 2.62], [0.80, 0.60, 0.44], "iron", bottom=True, bevel=0.06)
    m.part = 2
    m.tube([0, 2.82, 2.6], [0, 2.82, 4.75], 0.22, "iron", 10)
    for n in range(3):
        m.place(0, 2.82, 3.15 + n * 0.52, 0, np.pi / 2)
        torus(m, 0.32, 0.13, "frost", f"ring of ice {n}", sides=14)
    m.place()
    ball(m, 0, 2.82, 4.85, 0.36, "frost", "ice")
    m.part = 0
    icebreaker_gear(m, rows)
    return m


def icebreaker_gear(m, rows):
    """A ship that has forgotten the water: lifebelts, a sledge, ropes, frost scrapers, a bell, and a penguin that was no part of the crew when they left."""
    row = lambda z: [float(np.interp(z, rows[:, 0], rows[:, k])) for k in range(1, 7)]
    for s in (1, -1):
        def flank(z, q=0.5, o=0.012):    # on the side of the hull below the deck
            w, h, c_, e_, _, _ = row(z)
            n = unit([s * (h - e_), -(w - c_), 0.0])
            return np.array([s * (c_ + (w - c_) * q), e_ + (h - e_) * q, z]) + n * o, n
        for z, name, high in ((-4.35, "number", 0.42), (-2.9, "habit" if s > 0 else "joke", 0.42), (-1.5, "tally", 0.36), (-0.1, "chalk", 0.34), (1.2, "patch", 0.40), (2.4, "number", 0.38)):
            m.sign(name, *flank(z), high)
        for z in (-3.7, -1.9, 0.4, 2.0):
            m.sign("drips", *flank(z, 0.62), 0.34), m.tread(flank(z)[0], 0.5, 0.5)
        # Lifebelts on the rail, ropes in loops along it, steps up the side.
        for z in (-0.35, 1.95):
            w, h, _, _, _, t = row(z)
            with m.only(0, 1), m.same(f"lifebelt {z}"):
                m.hose([[s * (w + 0.09), h + 0.02 + 0.21 * np.sin(a), z + 0.21 * np.cos(a)] for a in np.linspace(0, TURN, 13)], 0.055, "bone", 6)
            with m.only(0, 0):
                for a in np.arange(4) * TURN / 4 + 0.4:
                    m.tube([s * (w + 0.09), h + 0.02 + 0.21 * np.sin(a - 0.12), z + 0.21 * np.cos(a - 0.12)], [s * (w + 0.09), h + 0.02 + 0.21 * np.sin(a + 0.12), z + 0.21 * np.cos(a + 0.12)], 0.062, "hazard", 6)
        g.rope(m, [[s * (row(z)[0] + 0.06), row(z)[5] - (0.05 if k % 2 == 0 else 0.20), z] for k, z in enumerate(np.linspace(-4.6, -0.9, 9))], 0.026)
        for q in (0.12, 0.62):
            g.rung(m, flank(-0.75, q, 0.0)[0], [s, 0, 0])
        for z in (-4.5, 3.0):
            g.eye(m, [s * (row(z)[0] - 0.42), row(z)[1], z], UP, (0, 0, 1), 0.09, 0.03)
        m.tread([s * 1.5, 2.12, -1.0], 0.9, 0.5), m.tread([s * 1.4, 2.12, 0.4], 0.7, 0.5)
        with m.only(0, 1), m.thin():    # rails around the wheelhouse
            m.hose([[s * 1.36, 3.06, -0.35], [s * 1.62, 3.06, -0.35], [s * 1.62, 3.06, -1.75], [s * 1.36, 3.06, -1.75]], 0.022, "gun", 5)
        m.sign("number", [s * 1.29, 2.62, -1.05], [s, 0.03, 0], 0.40)
        g.flask(m, [s * 1.33, 2.30, -1.55], [s * 1.33, 2.68, -1.55], 0.07, "red" if s > 0 else "iron")
    # A sledge on the deck behind the bow, with a crate and a fur; tools for the ice; a coil of rope; a bell of brass.
    with m.only(0, 1):
        for x in (-0.24, 0.24):
            m.hose([[x + 1.45, 2.20, -0.10], [x + 1.45, 2.20, -1.10], [x + 1.45, 2.20, -1.40], [x + 1.45, 2.42, -1.56]], 0.03, "wood", 5)
        m.box([1.45, 2.30, -0.72], [0.60, 0.05, 1.10], "wood", bottom=True)
    d.crate(m, 1.45, 2.32, -0.50, (0.48, 0.26, 0.42), "bone", "sledge box"), g.net(m, 1.45, 2.32, -1.00, 0.52, 0.42, 0.20, 0, "sledge fur", 9)
    g.coil(m, -1.50, 2.12, -0.20, 0.26, 4, 0.032, "ship rope"), g.jerry(m, -1.55, 2.12, -1.10, np.pi / 2, "iron"), g.jerry(m, -1.55, 2.12, -1.36, np.pi / 2, "bone")
    g.shovel(m, [-1.86, 2.13, 1.2], [-1.86, 2.13, 0.1], UP, "pick"), g.shovel(m, [1.86, 2.13, 0.1], [1.86, 2.13, 1.2], UP)
    with m.only(0, 1):
        m.lathe([0, 3.76, -0.42], [(0.13, 0), (0.12, 0.06), (0.08, 0.16), (0.02, 0.20)], "gilt", 9)
        m.tube([0, 3.72, -0.42], [0, 4.02, -0.42], 0.014, "gilt", 5)
    d.roll(m, [-0.95, 3.84, -1.45], [-0.10, 3.84, -1.45], 0.11, "mat"), m.sign("habit", [0.55, 3.745, -1.05], UP, 0.60, (0, 0, 1), on="team")
    with g.near(m):    # it stands where it is warm, beside the funnel
        x, y, z = 0.98, 2.12, -2.35
        m.lathe([x, y, z], [(0.07, 0), (0.12, 0.06), (0.13, 0.20), (0.09, 0.32), (0.075, 0.40), (0.04, 0.46), (0.001, 0.475)], "black", 9)
        m.lathe([x, y + 0.02, z + 0.035], [(0.05, 0), (0.095, 0.06), (0.10, 0.19), (0.05, 0.28), (0.001, 0.30)], "bone", 8)
        m.box([x, y + 0.40, z + 0.09], [0.035, 0.025, 0.08], "gilt")
    m.sign("number", [1.2, 1.95, -4.962], [0, 0, -1], 0.42), m.sign("bar", [-0.9, 1.95, -4.962], [0, 0, -1], 0.24)
    m.sign("weight", [0.0, 1.95, -4.962], [0, 0, -1], 0.26)


# ---- China ----

def carrier_hunter():
    """Two huge missiles look out of tubes as long as the truck, over ten wheels and two low round cabs."""
    m = Forge(1024, 303)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        for z in (2.92, 1.55, -1.05, -2.42, -3.79):
            d.wheel(m, 1.28, z, 0.58, 0.50, hub="forged", lugs=16, bolts=8)
        # A cab: low and round, with a lit slit.
        m.place(0.96)
        cast(m, 4.42, [(0.62, 0.52, 0.86, 0.80), (1.30, 0.58, 0.95, 0.84)], "lowsteel", 14, square=3.4)
        cast(m, 4.42, [(1.30, 0.58, 0.95, 0.84), (1.44, 0.58, 0.95, 0.84), (1.92, 0.50, 0.72, 0.76), (2.02, 0.40, 0.60, 0.66)], "team", 14, cap="team", square=3.4)
        m.face([[-0.36, 1.50, 5.375], [0.36, 1.50, 5.375], [0.32, 1.80, 5.235], [-0.32, 1.80, 5.235]], "lantern")
        # A door with its window, handle and step, a hatch, a mirror, wipers.
        x = 0.585
        m.face([[x - 0.02, 1.47, 4.80], [x - 0.02, 1.47, 4.18], [x - 0.075, 1.82, 4.22], [x - 0.075, 1.82, 4.74]], "glass")
        m.gap([[x + 0.004, 0.72, 4.92], [x + 0.004, 1.42, 4.92], [x - 0.06, 1.88, 4.82], [x - 0.06, 1.88, 4.12], [x + 0.004, 1.42, 4.06], [x + 0.004, 0.72, 4.06]], [1, 0.1, 0], 0.03, closed=True)
        with m.only(0, 1):
            m.box([x + 0.015, 1.34, 4.20], [0.04, 0.045, 0.16], "gun", bevel=0.01)
            m.box([x + 0.02, 0.60, 4.48], [0.20, 0.05, 0.46], "iron", bottom=True, bevel=0.012)
            m.hose([[0.50, 1.74, 5.02], [0.74, 1.72, 5.16], [0.74, 1.62, 5.16]], 0.018, "gun", 4)
            m.box([0.75, 1.52, 5.16], [0.05, 0.28, 0.17], "gun", bottom=True, bevel=0.012)
            m.lathe([0.02, 2.02, 4.36], [(0.24, 0), (0.24, 0.05), (0.19, 0.08)], "lowsteel", 12, cap="lowsteel")
            m.box([0.02, 1.93, 5.05], [0.62, 0.05, 0.14], "iron", bevel=0.012)
        with m.baked():
            for q in (-0.16, 0.16):
                m.tube([q, 1.50, 5.39], [q + 0.10, 1.74, 5.285], 0.012, "gun", 6)
        m.row([-0.40, 1.42, 5.36], [0.40, 1.42, 5.36], [0, 0, 1], 0.13, 0.018)
        d.lamp(m, 0.12, 0.98, 5.36, 0.30, 0.18)
        m.place()
        m.box([1.28, 1.26, -2.45], [0.60, 0.10, 3.9], "lowsteel", bottom=True, bevel=0.02)
        m.box([1.28, 1.26, 2.30], [0.60, 0.10, 2.5], "lowsteel", bottom=True, bevel=0.02)
        with m.only(0, 2):
            m.tube([1.10, 0.86, -0.36], [1.10, 0.86, 0.96], 0.34, "iron", 12)
            m.tube([0.74, 1.45, -0.6], [0.74, 2.15, 1.3], 0.17, "iron", 8)
        with m.only(0, 2):
            m.box([1.22, 0.95, -4.90], [0.50, 0.90, 0.36], "iron", bottom=True, bevel=0.04)
        exhaust(m, 1.36, 1.35, 2.62, 3.10, 0.15, 10)
        parts.lamp(m, 0.70, 1.05, -5.22, 0.08, "tail", -1, "red")
    m.box([0, 0.95, -0.1], [1.30, 0.50, 10.0], "dark", bottom=True)
    m.box([0, 1.30, -0.70], [2.30, 0.18, 8.8], "lowsteel", bottom=True, bevel=0.03)
    m.box([0, 1.20, 4.35], [0.74, 0.80, 1.20], "iron", bottom=True, bevel=0.04)
    m.box([0, 0.62, 5.26], [2.84, 0.26, 0.20], "caution", bottom=True, bevel=0.04)
    m.box([0, 1.62, 2.75], [2.30, 0.60, 1.40], "lowsteel", bottom=True, bevel=0.05)
    # The grille between the cabs, crates and a ladder on the bed.
    d.louvres(m, [[-0.30, 0.90, 4.955], [0.30, 0.90, 4.955], [0.30, 1.50, 4.955], [-0.30, 1.50, 4.955]], count=6, deep=0.05, frame=0.05, material="lowsteel")
    d.louvres(m, [[-0.80, 1.925, 3.30], [0.80, 1.925, 3.30], [0.80, 1.925, 2.86], [-0.80, 1.925, 2.86]], count=6, deep=0.05, frame=0.04, material="iron")
    for side in (-1, 1):
        for z in (-3.1, -1.75):
            d.crate(m, side * 1.30, 1.31, z, (0.42, 0.34, 1.05), "lowsteel", name="bed crate", far=1)
        m.row([side * 1.585, 1.26, -4.3], [side * 1.585, 1.26, 3.4], [side, 0, 0], 0.24, 0.022)
    with m.only(0, 1):
        for y in (0.72, 1.02, 1.32):
            m.tube([-0.26, y, -5.20], [0.26, y, -5.20], 0.026, "gun", 5)
        for q in (-0.26, 0.26):
            m.tube([q, 0.55, -5.20], [q, 1.45, -5.16], 0.03, "gun", 5)
    # The tubes lie on saddles of iron. Each has two fields in the colour of the side, a collar of brass, and the missile looks out of it.
    r, x = 0.68, 0.755
    m.place(0, 2.24, -4.62, 0, -0.118)
    for z in (0.75, 3.30, 5.60):
        with m.only(0, 2), m.same("saddle"):
            m.box([0, -0.50, z], [2.70, 0.40, 0.36], "iron", bottom=True, bevel=0.04)
    for side in (-x, x):
        with m.same("missile tube"):
            drum(m, side, 0, [(-0.45, r * 0.70), (-0.30, r), (0.10, r)], "iron", 16)
            drum(m, side, 0, [(-0.45, r * 0.70), (-0.10, 0.02)][::-1], "ember", 16)
            drum(m, side, 0, [(0.10, r), (3.05, r)], "team", 16)
            drum(m, side, 0, [(3.05, r), (4.40, r)], "lowsteel", 16)
            drum(m, side, 0, [(4.40, r), (7.20, r)], "team", 16)
            for z, wide, stuff in ((0.10, 0.16, "iron"), (3.05, 0.16, "gilt"), (4.40, 0.16, "gilt"), (5.80, 0.10, "iron"), (1.55, 0.10, "iron")):
                with m.only(0, 3 if stuff == "gilt" else 2):
                    drum(m, side, 0, [(z - wide, r), (z - wide * 0.8, r + 0.07), (z + wide * 0.8, r + 0.07), (z + wide, r)], stuff, 16)
            drum(m, side, 0, [(7.18, r), (7.22, r + 0.10), (7.66, r + 0.10), (7.70, r - 0.02), (7.68, r - 0.10), (7.2, r - 0.12)], ["iron", "gilt", "gilt", "iron", "black"], 16)
            # Seams, bolts, a lid with hinges and a number on the skin of the tube.
            with m.baked():
                for z0, z1 in ((0.10, 3.05), (4.40, 7.20)):
                    for t in np.linspace(0, TURN, 9)[:-1]:
                        c, k = np.cos(t + 0.39), np.sin(t + 0.39)
                        m.gap([[side + c * r, k * r, z0 + 0.2], [side + c * r, k * r, z1 - 0.2]], [c, k, 0], 0.022)
                    for z in (z0 + 0.26, (z0 + z1) / 2 - 0.16, (z0 + z1) / 2 + 0.16, z1 - 0.26):
                        for t in np.linspace(0, TURN, 25)[:-1]:
                            m.bolts([[side + np.cos(t) * r, np.sin(t) * r, z]], [np.cos(t), np.sin(t), 0], 0.020)
                for t in np.linspace(0, TURN, 13)[:-1]:
                    m.bolts([[side + np.cos(t) * (r + 0.10), np.sin(t) * (r + 0.10), 7.44]], [np.cos(t), np.sin(t), 0], 0.030)
            with m.only(0, 1):
                for z in (0.95, 6.45):    # eyes for the crane
                    m.hose([[side, r - 0.02, z - 0.13], [side, r + 0.13, z - 0.07], [side, r + 0.13, z + 0.07], [side, r - 0.02, z + 0.13]], 0.026, "gun", 5)
                out = 1 if side > 0 else -1
                m.hose([[side + out * (r + 0.03), -0.08, 0.2], [side + out * (r + 0.05), -0.08, 2.9], [side + out * (r + 0.13), -0.08, 3.05], [side + out * (r + 0.05), -0.08, 3.3], [side + out * (r + 0.05), -0.08, 6.9]], 0.040, "gilt", 6)
            # The missile: a long thin nose.
            drum(m, side, 0, [(7.10, 0.50), (7.95, 0.47), (8.60, 0.36)], "bone", 12)
            drum(m, side, 0, [(8.60, 0.36), (8.72, 0.335)], "gilt", 12)
            drum(m, side, 0, [(8.72, 0.335), (9.35, 0.18), (9.90, 0.015)], "iron", 12)
            for t in (np.pi / 2,):
                with m.only(0, 1):
                    m.box([side, r + 0.03, 3.72], [0.22, 0.12, 1.1], "iron", bevel=0.03)
    with m.only(0, 1):
        for q in (-0.09, 0.09):
            m.hose([[q, 0.42, 0.6], [q, 0.36, 2.4], [q, 0.38, 4.4], [q, 0.36, 6.4]], 0.06, "iron", 6)
    m.place()
    parts.aerial(m, 1.30, 1.85, 3.75, 1.7, (0.03, -0.10))
    hunter_gear(m, 0.68, 0.755)
    return m


def hunter_gear(m, r, x):
    """The crew calls itself fishermen: a rod, a landing net, a bucket with the catch, a small ship of tin with a cross through it."""
    m.place(0, 2.24, -4.62, 0, -0.118)
    for s in (1, -1):
        for t, z, name, high in ((0.42, 2.35, "number", 0.44), (0.42, 0.85, "habit" if s > 0 else "joke", 0.44), (0.42, 5.18, "tally", 0.38), (0.42, 6.42, "number", 0.42), (0.95, 5.20, "chalk", 0.34)):
            w = np.array([s * np.cos(t), np.sin(t), 0])
            m.sign(name, np.array([s * x, 0, z]) + w * (r + 0.026), w, high, on="team")
        w = np.array([s * np.cos(0.3), np.sin(0.3), 0])
        m.sign("bar", np.array([s * x, 0, 3.72]) + w * (r + 0.02), w, 0.20), m.sign("hands", np.array([s * x, 0, 4.05]) + np.array([s * 0.7, 0.714, 0]) * (r + 0.022), [s * 0.7, 0.714, 0], 0.24)
        m.tread([s * x, r, 1.6], 0.6, 0.4), m.tread([s * (x + r), 0, 5.9], 0.6, 0.35)
        m.sign("chalk" if s < 0 else "habit", [s * x, 0.462 + 0.004, 8.12], unit([0, 1, 0.08]), 0.22, (0, 0, 1))
    m.place()
    for s in (1, -1):
        out = [s, 0, 0]
        m.sign("number", [s * 1.552, 1.12, 4.52], unit([s, 0.03, 0]), 0.34), m.sign("arrows", [s * 1.592, 1.26, -4.25], out, 0.09), m.tread([s * 1.55, 0.8, 4.4], 0.4, 0.5), m.tread([s * 1.0, 2.0, 4.4], 0.4, 0.4)
        for z in (3.25, -0.62, -4.40):
            g.eye(m, [s * 1.50, 1.31, z], UP, (0, 0, 1), 0.07, 0.024)
        g.jerry(m, s * 1.32, 1.312, 1.22, 0, "iron"), g.jerry(m, s * 1.32, 1.312, 1.42, 0, "bone")
        g.mudflap(m, s * 1.28, 0.30, 1.15, -4.55, 0.50), g.mudflap(m, s * 1.28, 0.34, 1.18, 0.86, 0.50)
        g.flask(m, [s * 1.52, 0.70, 0.10], [s * 1.52, 1.08, 0.10], 0.07, "red" if s > 0 else "iron")
        m.sign("weight", [s * 0.9, 0.62, 5.366], [0, 0, 1], 0.20)
    g.net(m, -1.30, 1.312, 2.20, 1.05, 0.44, 0.26, np.pi / 2, "hunter net", 31), g.beam(m, [1.34, 1.46, 1.75], [1.34, 1.46, 2.85], 0.14, 2, "hunter log")
    m.sign("number", [0.0, 0.62, 5.366], [0, 0, 1], 0.24), g.rope(m, [[-0.72, 0.78, 5.38], [-0.40, 0.66, 5.46], [0.40, 0.66, 5.46], [0.72, 0.78, 5.38]], 0.028)
    # The fishing gear on the box behind the cabs.
    with m.only(0, 1):
        m.tube([1.60, 1.36, -4.30], [1.62, 1.62, 0.40], 0.018, "wood", 5), m.tube([1.60, 1.40, -3.90], [1.60, 1.40, -3.78], 0.055, "gilt", 8)
        m.tube([-1.60, 1.36, -4.1], [-1.60, 1.40, -2.5], 0.018, "wood", 5), m.hose([[-1.60, 1.40 + 0.16 * np.sin(t), -2.33 + 0.17 * np.cos(t)] for t in np.linspace(0, TURN, 10)], 0.014, "steel", 4)
    g.bucket(m, 0.0, 1.925, 2.45, 0.12, 0.20, "steel")
    with g.near(m):
        for a, k in ((0.3, 1), (-0.25, -1)):
            m.lathe([0.04 * k, 2.02, 2.45 + 0.03 * k], [(0.02, 0), (0.035, 0.08), (0.012, 0.15), (0.045, 0.21)], "steel", 6)
        # The tin ship.
        ship = [(-0.30, 0.05), (0.24, 0.05), (0.34, 0.12), (-0.30, 0.12)]
        for q, y0, y1, half, stuff in (((-0.30, 0.34), 1.925, 2.00, 0.07, "bone"), ((-0.16, 0.04), 2.00, 2.07, 0.035, "red")):
            m.box([0.55, (y0 + y1) / 2, 2.50 + (q[0] + q[1]) / 2], [half * 2, y1 - y0, q[1] - q[0]], stuff, bottom=True, bevel=0.01)


# ---- Egypt ----

def cartwheel(m, x, z, radius, wide, spokes, name, y=None):
    """A high wheel with an iron tyre, a golden rim and thick spokes. For the side with x > 0."""
    y = radius if y is None else y
    ring = lambda rows, n: d.round_z(x, (y, z), rows, n)
    h = wide / 2
    with m.same(name):
        for first, last, n in ((0, 1, 22), (2, 2, 12), (3, 3, 8)):
            with m.only(first, last):
                keep = (range(4), range(n))
                m.sheet(ring([(-h, radius * 0.80), (-h, radius), (h, radius), (h, radius * 0.92)], n), "iron", True, 40, coarse=keep)
                m.sheet(ring([(h, radius * 0.92), (h * 1.05, radius * 0.80)], n), "gilt", True, 40, coarse=(range(2), range(n)))
                m.sheet(ring([(h * 1.05, radius * 0.80), (-h, radius * 0.80)], n), "gilt", True, 40, coarse=(range(2), range(n)))
        for k in range(spokes):
            t = k * TURN / spokes
            with m.only(0, 2 if k % 2 or radius < 1 else 3):
                m.beam([x, y + radius * 0.12 * np.cos(t), z + radius * 0.12 * np.sin(t)], [x, y + radius * 0.84 * np.cos(t), z + radius * 0.84 * np.sin(t)], radius * 0.11, "gilt")
        with m.only(0, 2):
            m.tube([x - h, y, z], [x + h * 1.25, y, z], radius * 0.22, "iron", 12)
            m.tube([x + h * 1.2, y, z], [x + h * 1.5, y, z], radius * 0.12, "gilt", 10)


def sun_chariot():
    """A chariot with two high golden wheels and a curved shield, and over it a sun: a dish of golden mirrors with twelve thick rays that looks up to the sky."""
    m = Forge(1024, 304)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        cartwheel(m, 1.44, -0.5, 1.20, 0.28, 8, "high wheel")
        cartwheel(m, 0.60, 2.62, 0.50, 0.24, 6, "small wheel")
        arc_guard(m, 1.16, 1.74, 1.20, -0.5, 1.36, -1.25, 1.05, 9)
        with m.only(0, 2):
            m.beam([1.0, 1.55, -0.5], [1.30, 2.50, -0.5], 0.14, "iron")
        with m.only(0, 2):
            m.tube([0, 0.50, 2.62], [0.6, 0.50, 2.62], 0.09, "iron", 8, ends=False)
        exhaust(m, 0.52, 1.50, 2.36, -1.92, 0.17, 10)
        d.lamp(m, 0.36, 1.34, 2.36, 0.22, 0.18)
    m.tube([-1.4, 1.20, -0.5], [1.4, 1.20, -0.5], 0.15, "iron", 10, ends=False)
    # A low body of steel with a long nose of brass.
    oval = lambda z, w, h, y: parts.section(parts.oval(w, h, 12, 2.8), z, 0, y)
    m.loft([oval(-2.20, 0.62, 0.30, 1.40), oval(-1.9, 0.86, 0.44, 1.38), oval(0.5, 0.98, 0.48, 1.29)], "lowsteel", crease=35)
    m.loft([oval(0.45, 1.00, 0.50, 1.29), oval(1.7, 0.70, 0.40, 1.12), oval(2.75, 0.34, 0.25, 0.92)], "team", crease=35)
    m.loft([oval(2.70, 0.34, 0.26, 0.92), oval(3.0, 0.30, 0.22, 0.90), oval(3.38, 0.10, 0.10, 0.86)], "gilt", crease=35)
    with m.only(0, 2):
        d.louvres(m, [[-0.34, 1.86, -1.35], [0.34, 1.86, -1.35], [0.34, 1.84, -1.85], [-0.34, 1.84, -1.85]], count=4, deep=0.05, frame=0.05, material="iron")
    # The shield: a curved wall around the front, high in the middle, with a golden edge.
    count = 13
    turns = np.linspace(-1.95, 1.95, count)
    foot = lambda t, r, y: [r * np.sin(t), y, -0.35 + r * 1.15 * np.cos(t)]
    high = lambda t: 1.78 + 0.52 * (0.5 + 0.5 * np.cos(t * 1.5))
    keep = (range(2), range(0, count, 2))
    m.sheet([[foot(t, 0.98, 1.36) for t in turns], [foot(t, 1.14, high(t)) for t in turns]], "team", crease=60, coarse=keep)
    m.sheet([[foot(t, 1.14, high(t)) for t in turns], [foot(t, 0.98, high(t) + 0.04) for t in turns]], "gilt", crease=60, coarse=keep)
    m.sheet([[foot(t, 0.98, high(t) + 0.04) for t in turns], [foot(t, 0.88, 1.70) for t in turns]], "iron", crease=60, coarse=keep)
    m.slab([foot(t, 0.96, 0)[::2] for t in np.arange(12) * TURN / 12][::1], 1.60, 1.74, "forged")
    # Who drives it looks out of a round seat of steel, over a lit slit and the shield.
    g.bust(m, 0, 2.40, 0.10, 0.0, "team", 1.45)
    cast(m, 0.10, [(1.70, 0.46, 0.46, 0.46), (2.30, 0.44, 0.44, 0.44), (2.50, 0.28, 0.28, 0.28)], "forged", 12, cap="forged", square=2)
    with m.only(0, 2):
        m.box([0, 2.20, 0.50], [0.52, 0.16, 0.14], "lantern", bottom=True)
    # The sun. It looks half to the front and half to the sky, so that it is round from the height of play.
    m.part = 1
    c, y, tilt = -0.9, 3.42, 0.86
    m.lathe([0, 1.72, c], [(0.46, 0), (0.42, 0.24), (0.20, 0.34), (0.17, 1.30)], ["iron", "gilt", "iron"], 12)
    m.tube([-0.42, y - 0.42, c - 0.12], [0.42, y - 0.42, c - 0.12], 0.17, "iron", 10)
    m.place(0, y, c, 0, tilt)
    m.lathe([0, 0, 0], [(0.30, -0.36), (0.80, -0.20), (1.08, 0.02), (1.12, 0.14), (0.98, 0.18)], ["iron", "team", "gilt", "gilt"], 20)
    n = 12
    p = lambda r, h, k: [r * np.sin(k * TURN / n), h, r * np.cos(k * TURN / n)]
    # The dish is a bowl of polished leaves, each held by rivets, with a hub of steel around the fire.
    with m.only(0, 1):
        for k in range(24):
            q = lambda r, h, e: np.array([r * np.sin((k + e) * TURN / 24), h, r * np.cos((k + e) * TURN / 24)])
            for (r0, h0), (r1, h1) in (((0.40, -0.17), (0.62, -0.10)), ((0.62, -0.10), (0.82, 0.02)), ((0.82, 0.02), (0.99, 0.17))):
                m.face([q(r0, h0, 0.02), q(r1, h1, 0.02), q(r1, h1, 0.98), q(r0, h0, 0.98)], "goldglass" if k % 2 else "ingot")
            m.bolts([q(0.92, 0.12, 0.5), q(0.50, -0.13, 0.5)], [-np.sin((k + 0.5) * TURN / 24) * 0.5, 1, -np.cos((k + 0.5) * TURN / 24) * 0.5], 0.022, "steel")
        m.lathe([0, -0.16, 0], [(0.42, -0.02), (0.42, 0.08), (0.34, 0.12), (0.30, 0.10)], ["steel", "steel", "gun"], 18)
        for t in np.arange(3) * TURN / 3:    # three arms hold what gathers the light
            m.beam([0.40 * np.sin(t), -0.08, 0.40 * np.cos(t)], [0.10 * np.sin(t), 0.52, 0.10 * np.cos(t)], 0.035, "steel")
        m.lathe([0, 0.46, 0], [(0.05, 0), (0.15, 0.05), (0.15, 0.12), (0.05, 0.17)], ["steel", "gilt", "steel"], 12, cap="gilt")
    with m.only(2, 3):
        for k in range(n):
            m.face([p(0.42, -0.06, k), p(0.98, 0.17, k), p(0.98, 0.17, k + 1), p(0.42, -0.06, k + 1)], "goldglass" if k % 2 else "goldshade")
    m.lathe([0, -0.12, 0], [(0.31, 0), (0.27, 0.12), (0.14, 0.20)], "sunfire", 12, cap="sunfire")
    for k in range(n):
        m.place(0, y, c, 0, tilt)
        t, long = (k + 0.5) * TURN / n, 2.06 if k % 2 else 1.52    # long rays, and between them short ones that flicker like flames
        across, out = np.array([np.cos(t), 0, -np.sin(t)]), np.array([np.sin(t), 0, np.cos(t)])
        a, b, tip = out * 1.06 - across * 0.19, out * 1.06 + across * 0.19, out * long
        lift = np.array([0, 0.15, 0])
        if k % 2:
            m.solid([[b + lift, a + lift, tip + lift * 0.5], [a, b, tip], [tip, b, b + lift, tip + lift * 0.5], [a, tip, tip + lift * 0.5, a + lift]], "gilt")
        else:
            e, f = out * 1.30 - across * 0.02, out * 1.34 + across * 0.20
            tip = out * 1.62 - across * 0.02
            m.solid([[b + lift, a + lift, e + lift * 0.8, f + lift * 0.8], [a, b, f, e], [f + lift * 0.8, e + lift * 0.8, tip + lift * 0.4], [e, f, tip], [a, e, e + lift * 0.8, a + lift], [e, tip, tip + lift * 0.4, e + lift * 0.8], [f, b, b + lift, f + lift * 0.8], [tip, f, f + lift * 0.8, tip + lift * 0.4]], "gilt")
    m.place()
    m.part = 2
    m.tube([0, y + 0.04, c + 0.1], [0, 3.62, 0.22], 0.08, "iron", 8)
    ball(m, 0, 3.62, 0.30, 0.20, "sunfire", "focus")
    m.part = 0
    chariot_gear(m, foot, high)
    return m


def chariot_gear(m, foot, high):
    """Two people under a hot sky: jars of clay for water, a mat, a fan, a rope."""
    # The shield: rivets below its edge, straps, a number and the habit of its country in front of the wheels.
    for t in np.linspace(-1.8, 1.8, 15):
        n = unit([1.15 * np.sin(t), 0.25, np.cos(t)])
        y = high(t) - 0.09
        r = 0.98 + 0.16 * (y - 1.36) / (high(t) - 1.36)
        m.bolts([np.array(foot(t, r, y)) + n * 0.004], n, 0.034, "gilt")
    spot = lambda t, y: (np.array(foot(t, 0.98 + 0.16 * (y - 1.36) / (high(t) - 1.36), y)), unit([1.15 * np.sin(t), -0.22, np.cos(t)]))
    for t, name, size in ((0.62, "number", 0.52), (-0.62, "habit", 0.50), (1.25, "tally", 0.34), (-1.25, "joke", 0.36)):
        at_, n = spot(t, 1.86 if abs(t) < 1 else 1.68)
        m.sign(name, at_ + n * 0.012, n, size, on="team")
    for t in (0.0, 0.95, -0.95):
        a, n = spot(t, 1.46)
        b, _ = spot(t, high(t) - 0.06)
        with m.only(0, 1):
            m.beam(a + n * 0.02, b + n * 0.02, 0.07, "gilt")
    # Hooks inside of the shield, a rolled mat, jars in rings of iron, a box, a coil.
    for s in (1, -1):
        for z in (-1.05, -1.40):
            with g.near(m), m.same("jar"):
                m.lathe([s * 0.70, 1.70, z], [(0.07, 0), (0.13, 0.08), (0.145, 0.18), (0.11, 0.28), (0.06, 0.33), (0.075, 0.37)], "clay", 12, cap="black")
            with m.only(0, 0):
                m.lathe([s * 0.70, 1.86, z], [(0.150, 0), (0.158, 0.015), (0.150, 0.03)], "gun", 12)
        g.grab(m, [s * 0.95, 1.78, 0.42], [s * 1.02, 1.78, 0.02], 0.08, 0.018, UP, "gilt")
        with m.only(0, 1):    # a step before the wheel
            m.box([s * 1.10, 0.72, 0.86], [0.44, 0.05, 0.30], "gun", bottom=True)
            m.beam([s * 0.90, 1.05, 0.86], [s * 1.10, 0.72, 0.86], 0.05, "gun")
        m.tread([s * 1.1, 0.74, 0.86], 0.4, 0.7), m.tread([s * 1.45, 2.4, -0.5], 0.6, 0.35)
        m.sign("chalk" if s > 0 else "arrows", [s * 0.86, 1.32, 1.05], unit([s, 0.1, 0.28]), 0.26, on="team")
    d.roll(m, [-0.42, 1.86, -1.98], [0.42, 1.86, -1.98], 0.11, "mat")
    g.coil(m, 0.0, 1.745, 0.72, 0.13, 3, 0.02, "chariot coil"), g.jerry(m, -0.62, 1.70, -0.62, 0.3, "bone")
    g.rope(m, [[0.34, 1.12, 2.66], [0.52, 1.02, 2.30], [0.66, 1.24, 1.70], [0.78, 1.52, 1.10]], 0.024)
    m.weld([[0, 1.79, 0.55], [0, 1.52, 1.7], [0, 1.18, 2.7]], 0.022, "team")
    # Its tail: louvres with a guard, a plate with the number, a hook, a lamp of brass.
    m.sign("number", [0.0, 1.40, -2.205], [0, 0, -1], 0.42), g.eye(m, [0, 1.16, -2.20], [0, 0, -1], (1, 0, 0), 0.08, 0.028)
    m.sign("hot", [0.0, 1.812, -1.12], UP, 0.24, (0, 0, 1))
    m.part = 1
    c, y, tilt = -0.9, 3.42, 0.86
    m.place(0, y, c, 0, tilt)
    for k in range(12):    # the back of the sun: ribs, and handles to turn it
        t = k * TURN / 12
        out = np.array([np.sin(t), 0, np.cos(t)])
        with m.only(0, 1):
            m.beam(out * 0.40 + [0, -0.36, 0], out * 1.02 + [0, -0.06, 0], 0.055, "iron")
    m.sign("hands", [0.52, -0.33, 0.44], unit([0.3, -1, 0.25]), 0.30, (0, 0, 1), on="team")
    m.place()
    with m.only(0, 1):
        m.hose([[0.52, y - 0.42 + 0.19 * np.cos(q), c - 0.12 + 0.19 * np.sin(q)] for q in np.linspace(0, TURN, 11)], 0.022, "gilt", 5)    # the wheel by which it is turned
        for q in np.arange(4) * TURN / 4:
            m.tube([0.52, y - 0.42, c - 0.12], [0.52, y - 0.42 + 0.19 * np.cos(q), c - 0.12 + 0.19 * np.sin(q)], 0.014, "gilt", 4, ends=False)
        m.tube([0.40, y - 0.42, c - 0.12], [0.54, y - 0.42, c - 0.12], 0.04, "gun", 8)
    m.part = 0


def crossing_rig():
    """A boat on four wheels that carries its road folded on its back, with a dashed line and striped edges, a yellow crane beside it and a thick float on each side."""
    m = Forge(1024, 305)
    m.told = True
    m.lighter = True
    wells = (2.75, -2.75)
    rows = [(-5.10, 1.50, 1.56, 1.10, 1.96), (-4.40, 1.70, 1.72, 0.64, 2.02), (-3.74, 1.70, 1.72, 0.56, 2.02), (-3.73, 1.08, 1.72, 0.56, 2.02), (-1.77, 1.08, 1.72, 0.56, 2.02),
            (-1.76, 1.70, 1.72, 0.56, 2.02), (1.76, 1.70, 1.72, 0.56, 2.02), (1.77, 1.08, 1.72, 0.56, 2.02), (3.73, 1.08, 1.72, 0.58, 2.02), (3.74, 1.70, 1.72, 0.58, 2.02),
            (4.45, 1.62, 1.74, 0.80, 2.10), (5.10, 1.30, 1.52, 1.16, 2.22), (5.55, 0.86, 1.10, 1.56, 2.32), (5.80, 0.42, 0.62, 1.90, 2.38)]
    hull = []
    for z, tub, wide, keel, top in rows:
        half = [(tub * 0.72, keel), (tub, keel + 0.20), (tub, top - 0.24), (wide, top - 0.22), (wide, top)]
        hull.append([(x, y, z) for x, y in half] + [(-x, y, z) for x, y in half[::-1]])
    m.loft(hull, "lowsteel", crease=30, coarse=(range(len(rows)), range(11)))
    for _ in m.both("side"):
        for z in wells:
            d.wheel(m, 1.46, z, 0.80, 0.58, hub="forged", lugs=16, bolts=8)
            m.sheet([[[1.74, 0.80 + 0.96 * np.cos(t), z + 0.96 * np.sin(t)] for t in np.linspace(1.3, -1.3, 9)], [[1.74, 1.86, z + 0.98 * np.sin(t)] for t in np.linspace(1.3, -1.3, 9)]], "lowsteel", coarse=(range(2), (0, 2, 4, 6, 8)))
        # A thick float along the whole side, in its colour.
        with m.same("float"):
            drum(m, 1.83, 2.00, [(-4.95, 0.16), (-4.62, 0.37), (4.02, 0.37), (4.40, 0.16)], "team", 12, "iron", "iron")
        for z in (-4.0, -2.05, -0.1, 1.85, 3.6):
            with m.only(0, 2), m.same("strap"):
                drum(m, 1.83, 2.00, [(z - 0.10, 0.395), (z + 0.10, 0.395)], "gilt", 12)
        edge = [(1.60, 1.94, -5.10), (1.76, 1.98, -4.4), (1.76, 1.98, 3.74), (1.76, 2.05, 4.45), (1.54, 2.17, 5.10), (1.12, 2.27, 5.55), (0.64, 2.33, 5.83)]
        with m.only(0, 2):
            m.hose(edge, 0.09, "iron", 5)
        with m.only(0, 2), m.same("duct"):
            drum(m, 0.88, 1.06, [(-5.62, 0.50), (-5.10, 0.57)], "gilt", 14)
            m.disc([0.88, 1.06, -5.56], [0, 0, -1], 0.47, "black", 12)
        with m.only(0, 1):
            for t in np.arange(5) * TURN / 5:
                m.beam([0.88, 1.06, -5.58], [0.88 + 0.42 * np.cos(t), 1.06 + 0.42 * np.sin(t), -5.60], 0.14, "gilt")
        d.lamp(m, 1.12, 2.46, 4.62, 0.30, 0.22)
        parts.lamp(m, 1.40, 1.70, -5.16, 0.09, "tail", -1, "red")
    # The deck of the bow, in the colour of the side.
    bow = [(0.44, 5.72), (0.92, 5.46), (1.34, 5.02), (1.56, 4.40), (1.56, 1.95)]
    m.slab(bow + [(-x, z) for x, z in bow[::-1]], 2.02, 2.20, "team", high=[(x, z) for x, z in bow] + [(-x, z) for x, z in bow[::-1]], bevel=0.04)
    with m.only(0, 2):
        m.tube([-0.34, 2.38, 5.08], [0.34, 2.38, 5.08], 0.17, "rope", 10)
        for side in (-1, 1):
            m.box([side * 0.40, 2.34, 5.08], [0.10, 0.40, 0.44], "iron", bevel=0.03)
    # The wheelhouse.
    c = 3.12
    cast(m, c, [(2.18, 1.34, 1.16, 0.98), (2.62, 1.32, 1.12, 0.96)], "lowsteel", 14, square=3.2)
    lit_house(m, c, [(2.62, 1.28, 1.08, 0.92), (3.08, 1.16, 0.90, 0.86)], 3.2, np.linspace(-2.8, 2.8, 10), [(0.44, -0.15, "team"), (-0.42, 0.35, "bone")])
    # At the stern two ramps stand up, ribbed so that wheels hold, and rams let them down.
    for side in (-1, 1):
        foot, head, x = np.array([side * 0.86, 2.14, -5.16]), np.array([side * 0.86, 3.66, -5.92]), np.array([0.66, 0, 0])
        up = unit(head - foot)
        n_ = np.cross([1.0, 0, 0], up)
        with m.same("ramp"):
            m.place(side * 0.86, 0, 0)
            a, b = foot * [0, 1, 1], head * [0, 1, 1]
            m.solid([[a - x + n_ * 0.07, a + x + n_ * 0.07, b + x * 0.9 + n_ * 0.05, b - x * 0.9 + n_ * 0.05][::k] if k > 0 else [a - x - n_ * 0.07, a + x - n_ * 0.07, b + x * 0.9 - n_ * 0.05, b - x * 0.9 - n_ * 0.05][::k] for k in (1, -1)]
                    + [[a + x - n_ * 0.07, b + x * 0.9 - n_ * 0.05, b + x * 0.9 + n_ * 0.05, a + x + n_ * 0.07], [a - x + n_ * 0.07, b - x * 0.9 + n_ * 0.05, b - x * 0.9 - n_ * 0.05, a - x - n_ * 0.07], [b - x * 0.9 + n_ * 0.05, b + x * 0.9 + n_ * 0.05, b + x * 0.9 - n_ * 0.05, b - x * 0.9 - n_ * 0.05]], "lowsteel", 0.02)
            with m.only(0, 2):
                for k in (-1, 1):
                    m.beam(a + x * k * 0.94, b + x * k * 0.86, 0.17, "caution")
            with m.only(0, 1):
                for t in np.linspace(0.12, 0.92, 8):
                    m.beam(a + (b - a) * t - x * 0.86 + n_ * 0.08, a + (b - a) * t + x * 0.86 + n_ * 0.08, 0.05, "iron"), m.beam(a + (b - a) * t - x * 0.86 - n_ * 0.08, a + (b - a) * t + x * 0.86 - n_ * 0.08, 0.05, "iron")
            m.place()
        g.joint(m, foot, [1.0, 0, 0], 0.15, 1.20, "gilt")
        g.ram(m, [side * 1.60, 2.06, -4.70], foot + (head - foot) * 0.55 + [side * 0.66, 0, 0], 0.07, 0.6)
    lid = cast(m, c, [(3.06, 1.32, 1.12, 1.00), (3.24, 1.32, 1.12, 1.00), (3.36, 1.16, 0.96, 0.86)], "team", 14, cap="team", square=3.2)
    rivets(m, lid[-1], UP, 0.28, 0.034, 0.09)
    with m.only(0, 2):    # the water cannon that washes ramps into the sand
        m.lathe([0.55, 3.34, 3.0], [(0.24, 0), (0.24, 0.14), (0.14, 0.20), (0.14, 0.40)], "iron", 10, cap="iron")
        m.tube([0.55, 3.72, 2.85], [0.55, 3.84, 3.75], 0.11, "gilt", 8, thin=0.08)
    # The road in two packs, each three leaves high.
    for z in (-3.62, -0.42):
        with m.same("pack"):
            for n, (y, wide, long) in enumerate(((2.26, 3.20, 2.90), (2.62, 3.36, 3.04))):
                m.box([0, y, z], [wide, 0.32, long], ("iron", "lowsteel")[n], bottom=True, bevel=0.04)
            m.box([0, 2.87, z], [3.36, 0.18, 3.10], "iron", "road", bottom=True, bevel=0.03)
            for side in (-1, 1):
                m.box([side * 1.53, 2.95, z], [0.30, 0.16, 3.10], "caution", bottom=True, bevel=0.02)
            for q in (-0.98, 0.0, 0.98):
                m.box([0, 2.975, z + q], [0.20, 0.05, 0.60], "craneyellow")
        for side in (-1, 1):
            for q in (-0.9, 0.9):
                with m.only(0, 2), m.same("hinge"):
                    m.tube([side * 1.68, 2.62, z + q - 0.22], [side * 1.68, 2.62, z + q + 0.22], 0.15, "gilt", 8)
    # The crane on the left, over the road.
    x, z = -1.20, 1.62
    m.lathe([x, 2.02, z], [(0.44, 0), (0.44, 0.22), (0.32, 0.30), (0.28, 1.60)], ["iron", "iron", "craneyellow"], 12, cap="iron")
    a, b, e = np.array([x, 3.74, z + 0.25]), np.array([-0.95, 4.34, -2.3]), np.array([-0.55, 3.92, -4.7])
    m.box([x, 3.66, z], [0.62, 0.50, 0.70], "craneyellow", bottom=True, bevel=0.05)
    m.beam(a, b, 0.36, "craneyellow")
    m.beam(b + [0, 0, 0.15], e, 0.26, "craneyellow")
    with m.only(0, 2):
        m.tube(b - [0.26, 0, 0], b + [0.26, 0, 0], 0.26, "iron", 10)
        m.tube(e - [0.18, 0, 0], e + [0.18, 0, 0], 0.24, "iron", 10)
        for q in (-0.09, 0.09):
            m.tube(e + [q, 0, -0.16], e + [q, -0.52, -0.16], 0.024, "iron", 5, ends=False)
        m.box(e + [0, -0.58, -0.16], [0.34, 0.30, 0.24], "craneyellow", bottom=True, bevel=0.04)
        m.hose([e + p for p in ([0, -0.72, -0.16], [0, -0.84, -0.14], [0, -0.94, -0.04], [0, -1.06, -0.10], [0, -1.07, -0.22], [0, -0.98, -0.29])], 0.052, "gilt", 7)
        g.ram(m, a * 0.62 + b * 0.38 + [0, 0.24, 0], b * 0.78 + e * 0.22 + [0, 0.22, 0], 0.085, 0.6)
        m.tube([x, 2.75, z - 0.35], a * 0.62 + b * 0.38, 0.11, "iron", 8)
    for side in (-1, 1):
        parts.aerial(m, side * 1.05, 3.28, 2.42, 1.6)
    crossing_gear(m)
    return m


def crossing_gear(m):
    """The ferry people: lifebelts, tea on a tray, a palm in an oil tin, an ibis that rides on the crane for the fish."""
    for s in (1, -1):
        out = [s, 0, 0]
        for z, name, high in ((0.0, "number", 0.62), (-1.05, "habit", 0.62), (1.05, "joke" if s > 0 else "tally", 0.52), (4.02, "chalk", 0.40), (-4.05, "patch", 0.44)):
            m.sign(name, [s * 1.703, 1.16, z], out, high)
        for z in (-3.0, 0.90, 2.70):
            m.sign("number" if z == 0.90 else "tally" if z < 0 else "arrows", [s * 2.206, 2.03, z], unit([s, 0.08, 0]), 0.30 if z == 0.90 else 0.24, on="team")
        for z in (-0.6, 0.55, 4.1):
            m.sign("drips", [s * 1.703, 1.42, z], out, 0.40)
        for z in (-1.3, 1.35):    # tyres that keep the quay away
            with m.only(0, 1), m.same("tyre on the float"):
                m.hose([[s * 2.26, 1.86 + 0.25 * np.sin(t), z + 0.25 * np.cos(t)] for t in np.linspace(0, TURN, 13)], 0.075, "rubber", 6)
            with m.only(0, 0):
                m.tube([s * 2.24, 2.10, z], [s * 1.95, 2.40, z], 0.018, "rope", 5)
        with m.only(0, 1), m.same("lifebelt"):    # and belts beside the wheelhouse
            m.hose([[s * 1.42, 2.46 + 0.22 * np.sin(t), 2.55 + 0.22 * np.cos(t)] for t in np.linspace(0, TURN, 13)], 0.055, "bone", 6)
        with m.only(0, 0):
            for a in np.arange(4) * TURN / 4 + 0.4:
                m.tube([s * 1.42, 2.46 + 0.22 * np.sin(a - 0.12), 2.55 + 0.22 * np.cos(a - 0.12)], [s * 1.42, 2.46 + 0.22 * np.sin(a + 0.12), 2.55 + 0.22 * np.cos(a + 0.12)], 0.062, "hazard", 6)
        for z in (-0.42, -3.62):    # the packs: eyes, and how much may drive over them
            for q in (-1.25, 1.25):
                g.eye(m, [s * 1.10, 2.965, z + q], UP, (0, 0, 1), 0.08, 0.028)
            m.sign("weight", [s * 1.683, 2.62, z], out, 0.26), m.tread([s * 0.9, 2.96, z], 0.9, 0.7)
        g.rung(m, [s * 1.70, 0.90, 1.55], out, wide=0.26), g.rung(m, [s * 1.70, 1.35, 1.55], out, wide=0.26), m.tread([s * 1.1, 2.2, 4.4], 0.7, 0.6), m.tread([s * 1.7, 0.9, 0.0], 0.8, 0.5)
        g.eye(m, [s * 0.80, 2.20, 5.22], UP, (0, 0, 1), 0.10, 0.034)
        m.sign("bare", [s * 1.05, 2.204, 4.75], UP, 0.40, (0, 0, -1), on="team")
    m.sign("number", [0.0, 1.62, -5.105], [0, 0, -1], 0.40), m.sign("tow", [0.62, 1.74, -5.105], [0, 0, -1], 0.26)
    # The bow: a palm in a tin, tea, a coil; an anchor at the side.
    with g.near(m):
        m.lathe([0.95, 2.20, 4.10], [(0.15, 0), (0.15, 0.30), (0.14, 0.28)], "hazard", 10, cap="dark")
        m.hose([[0.95, 2.46, 4.10], [0.97, 2.78, 4.12], [0.95, 3.02, 4.14]], 0.035, "wood", 5)
    with m.only(0, 1):
        for t in np.arange(7) * TURN / 7:
            w, k = np.array([np.cos(t), 0, np.sin(t)]), np.array([-np.sin(t), 0, np.cos(t)]) * 0.085
            p = np.array([0.95, 3.02, 4.14])
            leaf = [p, p + w * 0.30 + [0, 0.12, 0] - k, p + w * 0.66 + [0, -0.08, 0], p + w * 0.30 + [0, 0.10, 0] + k]
            g.cloth(m, leaf, "green", 0.02)
    with g.near(m):
        m.lathe([-0.95, 2.20, 4.25], [(0.20, 0.02), (0.21, 0.035)], "gilt", 12, cap="gilt")
        for q in range(3):
            m.lathe([-0.95 + 0.09 * np.cos(q * 2.1), 2.235, 4.25 + 0.09 * np.sin(q * 2.1)], [(0.025, 0), (0.030, 0.07)], "rusty", 7, cap="rusty")
        m.lathe([-0.95, 2.235, 4.25], [(0.03, 0), (0.05, 0.03), (0.035, 0.09), (0.01, 0.12)], "steel", 8)
    g.coil(m, 0.0, 2.20, 4.42, 0.24, 4, 0.032, "rig coil"), g.jerry(m, 1.34, 2.03, 1.60, np.pi / 2, "iron"), g.jerry(m, 1.34, 2.03, 1.38, np.pi / 2, "bone")
    g.shovel(m, [0.95, 2.03, 1.32], [0.10, 2.03, 1.32], UP), g.net(m, 0.30, 2.03, 1.72, 0.9, 0.40, 0.26, 0, "rig net", 41)
    # The ibis on the elbow of the crane.
    b = np.array([-0.95, 4.34 + 0.26, -2.3])
    with g.near(m):
        for q in (-0.035, 0.035):
            m.tube(b + [q, 0, 0], b + [q, 0.24, 0.01], 0.009, "black", 4)
        m.loft([[b + [w * np.cos(t), 0.30 + h + w * 0.9 * np.sin(t), z] for t in np.linspace(0, TURN, 8, endpoint=False)] for z, w, h in ((-0.22, 0.012, 0.02), (-0.08, 0.075, 0.0), (0.08, 0.085, 0.01), (0.18, 0.03, 0.06))], "bone", crease=60)
        m.hose([b + p for p in ([0, 0.36, 0.17], [0, 0.48, 0.24], [0, 0.57, 0.20])], 0.022, "black", 5)
        m.hose([b + p for p in ([0, 0.58, 0.20], [0, 0.56, 0.30], [0, 0.48, 0.38])], 0.014, "black", 4)


# ---- North Korea ----

def lit_house(m, z, rows, square, pillars, people, posts=0.12):
    """A wheelhouse that one can look into: the light stands back behind thick posts, with a sill, a ceiling, and people before it. rows: foot and head of the window, as for cast()."""
    (y0, w0, f0, b0), (y1, w1, f1, b1) = rows
    with m.only(0, 1):
        k = 0.24
        cast_(m, z, [(y0, w0 - k, f0 - k, b0 - k), (y1, w1 - k, f1 - k, b1 - k)], "lantern", 14, square=square)
        cast_(m, z, [(y0 - 0.03, w0 + 0.02, f0 + 0.02, b0 + 0.02), (y0 + 0.02, w0 + 0.02, f0 + 0.02, b0 + 0.02)], "iron", 14, "iron", square=square)
        ceiling = cast_(m, z, [(y1 - 0.02, w1, f1, b1), (y1 + 0.02, w1, f1, b1)], "dark", 14, square=square)
        m.face(ceiling[0][::-1], "dark")
        point = lambda t, y, w, f, b: np.array([w * np.sign(np.sin(t)) * abs(np.sin(t)) ** (2 / square), y, z + (f if np.cos(t) > 0 else b) * np.sign(np.cos(t)) * abs(np.cos(t)) ** (2 / square)])
        for t in pillars:
            m.beam(point(t, y0, w0 - 0.03, f0 - 0.03, b0 - 0.03), point(t, y1, w1 - 0.03, f1 - 0.03, b1 - 0.03), posts, "iron")
        for x, turned, cap in people:
            g.bust(m, x, y0 - 0.08, z + f0 - 0.13 - 0.10 * abs(x), turned, cap)
    with m.only(2, 3):
        cast_(m, z, rows, "lantern", 14, square=square, coarse=range(0, 14, 2))


def sea_tigers():
    """A flat fast boat with the head of a tiger: striped back, burning eyes, fangs of brass at the bow. Three great engines spit fire behind six commandos."""
    m = Forge(1024, 306)
    m.told = True
    m.lighter = True
    m.dusty = False
    # Along the hull: z, half the width of the deck and its height, the same for the chine, the keel, and the floor.
    rows = np.array([(-4.55, 1.50, 1.05, 1.34, 0.40, -0.16, 0.56), (-1.45, 1.56, 1.08, 1.40, 0.42, -0.24, 0.56), (-1.44, 1.56, 1.08, 1.40, 0.42, -0.24, 1.06),
                     (0.60, 1.56, 1.12, 1.34, 0.48, -0.25, 1.10), (1.90, 1.50, 1.20, 1.16, 0.60, -0.22, 1.18), (3.10, 1.34, 1.31, 0.90, 0.76, -0.10, 1.29),
                     (4.20, 1.02, 1.44, 0.58, 1.00, 0.16, 1.42), (5.10, 0.56, 1.56, 0.26, 1.27, 0.62, 1.54), (5.55, 0.20, 1.62, 0.06, 1.42, 1.05, 1.60)])
    skin = lambda pick, material, crease=30: m.sheet([pick(*row) for row in rows], material, False, crease, coarse=((0, 1, 2, 3, 5, 6, 7, 8), range(len(pick(*rows[0])))))
    for _ in m.both("hull"):
        skin(lambda z, w, h, c, e, k, f: [(0, k, z), (c, e, z)], "dark")
        skin(lambda z, w, h, c, e, k, f: [(c, e, z), (c + 0.10, e + 0.05, z), (w, h, z)], "lowsteel", 20)
        way = lambda *places: [(np.interp(z, rows[:, 0], rows[:, 1]) + 0.03, np.interp(z, rows[:, 0], rows[:, 2]) + 0.02, z) for z in places]
        m.hose(way(-4.94, -3.2, -1.50), 0.24, "iron", 8)
        m.hose(way(-1.50, -0.20, 1.30, 2.50, 3.60, 4.60, 5.20) + [(0.06, 1.68, 5.70)], 0.24, "team", 8)
        for z in (-4.0, -2.4, -0.8, 0.8):
            with m.only(0, 1):
                m.hose(way(z - 0.10, z + 0.10), 0.265, "gilt" if z < -1.5 else "iron", 8)
        # The step beside the seats, in the colour of the side.
        m.box([1.28, 1.02, -3.0], [0.46, 0.16, 3.1], "tigerskin", bottom=True, bevel=0.02)
        m.face([(1.06, 0.55, -4.5), (1.06, 0.55, -1.45), (1.06, 1.0, -1.45), (1.06, 1.0, -4.5)], "iron")
        # A burning eye, and a fang.
        eye = [(0.24, 4.16), (0.74, 3.72), (0.84, 4.02), (0.52, 4.50)]
        m.slab(eye[::-1], 1.40, 1.60, "sunfire")
        brow = [(0.20, 3.96), (0.80, 3.40), (0.88, 3.66), (0.24, 4.18)]
        m.slab(brow[::-1], 1.40, 1.72, "iron", bevel=0.02)
        with m.only(0, 2):
            m.solid([[[0.24, 1.50, 5.78], [0.44, 0.80, 5.66], [0.58, 1.50, 5.50]], [[0.58, 1.50, 5.50], [0.44, 0.80, 5.66], [0.26, 1.50, 5.40]], [[0.26, 1.50, 5.40], [0.44, 0.80, 5.66], [0.24, 1.50, 5.78]]], "gilt")
    # Decks: the floor of the cockpit is dark; all in front of it is a tiger.
    m.face([(-1.08, 0.575, -1.46), (1.08, 0.575, -1.46), (1.08, 0.575, -4.50), (-1.08, 0.575, -4.50)], "dark")
    fore = [r for r in rows[2:]]
    m.sheet([[(max(w - 0.06, 0.05), f + 0.05, z), (min(0.06 - w, -0.05), f + 0.05, z)] for z, w, h, c, e, k, f in fore], "tigerskin", coarse=((0, 1, 3, 4, 5, 6), range(2)))
    m.face([(-1.34, 0.57, -1.445), (-1.34, 1.10, -1.445), (1.34, 1.10, -1.445), (1.34, 0.57, -1.445)], "iron")
    m.box([0, 0.80, -4.56], [2.80, 0.62, 0.16], "lowsteel", bottom=True)
    ball(m, 0, 1.70, 5.50, 0.22, "iron", "nose")
    # The wheelhouse.
    c = 0.05
    cast(m, c, [(1.10, 1.16, 1.30, 1.20), (1.56, 1.10, 1.14, 1.14)], "lowsteel", 14, square=2.8)
    lit_house(m, c, [(1.56, 1.06, 1.08, 1.08), (2.00, 0.90, 0.80, 0.96)], 2.8, np.linspace(-2.7, 2.7, 8), [(0.34, -0.2, "team"), (-0.36, 0.3, "black")], 0.10)
    # Over the engines an arch leans back, with the radar, lamps and a rolled flag of cloth.
    for side in (-1, 1):
        with m.only(0, 3 if side > 0 else 3):
            m.beam([side * 1.36, 1.05, -3.95], [side * 1.12, 2.62, -4.55], 0.13, "iron")
        with m.only(0, 2):
            m.beam([side * 1.34, 1.05, -4.45], [side * 1.18, 2.20, -4.42], 0.08, "iron")
        with m.only(0, 1):
            m.tube([side * 0.72, 2.76, -4.50], [side * 0.72, 2.76, -4.28], 0.11, "gun", 10), m.disc([side * 0.72, 2.76, -4.275], [0, 0, 1], 0.09, "lantern", 10)
    m.beam([-1.16, 2.62, -4.55], [1.16, 2.62, -4.55], 0.14, "team")
    m.lathe([0, 2.68, -4.55], [(0.13, 0), (0.13, 0.12), (0.34, 0.16), (0.36, 0.26), (0.30, 0.36), (0.12, 0.40)], ["iron", "gilt", "bone", "bone", "bone"], 14, cap="bone")
    cast(m, c, [(1.98, 1.06, 1.00, 1.10), (2.14, 1.06, 1.00, 1.10), (2.26, 0.90, 0.84, 0.94)], "team", 14, cap="team", square=2.8)
    with m.only(0, 2):
        m.lathe([0, 2.24, -0.25], [(0.30, 0), (0.30, 0.14), (0.40, 0.18), (0.40, 0.28), (0.2, 0.36)], ["iron", "iron", "gilt", "iron"], 12, cap="iron")
    for side in (-1, 1):
        parts.aerial(m, side * 0.80, 2.2, -0.80, 1.6)
    for side in (-1, 1):    # two benches. Who sits on them is drawn by the game: Dressing.Places.cs
        m.box([side * 0.66, 0.86, -2.90], [0.40, 0.58, 2.66], "iron", bottom=True, bevel=0.02, taper=(0.9, 1.0)), m.box([side * 0.66, 1.12, -2.90], [0.46, 0.08, 2.72], "black", bottom=True, bevel=0.02)
        with m.only(0, 1):
            for z in (-3.96, -3.08, -2.20):
                m.beam([side * 0.95, 0.60, z], [side * 0.95, 1.52, z], 0.05, "iron")
            m.hose([[side * 0.95, 1.50, -4.10], [side * 0.95, 1.54, -3.0], [side * 0.95, 1.50, -1.90]], 0.035, "gilt", 6)
    # The engines: thick drums with a brass ring and fire behind.
    for x in (-0.92, 0, 0.92):
        with m.same("engine"):
            drum(m, x, 1.36, [(-5.34, 0.32), (-5.18, 0.42), (-4.55, 0.42), (-4.34, 0.28)], "iron", 12, "iron")
            with m.only(0, 2):
                drum(m, x, 1.36, [(-4.90, 0.45), (-4.66, 0.45)], "gilt", 12)
            with m.only(0, 1):    # one looks deep into it: iron rings, vanes, and the fire far inside
                drum(m, x, 1.36, [(-4.86, 0.18), (-5.10, 0.24), (-5.36, 0.33)], ["ember", "black"], 14)
                m.disc([x, 1.36, -4.88], [0, 0, -1], 0.19, "ember", 12), m.tube([x, 1.36, -4.86], [x, 1.36, -5.22], 0.10, "iron", 9, thin=0.03)
                for t in np.arange(6) * TURN / 6:
                    m.beam([x, 1.36, -5.12], [x + 0.25 * np.cos(t), 1.36 + 0.25 * np.sin(t), -5.16], 0.035, "iron")
                drum(m, x, 1.36, [(-5.44, 0.31), (-5.42, 0.36), (-5.30, 0.36)], "gilt", 14)
            with m.only(2, 3):
                drum(m, x, 1.36, [(-5.05, 0.02), (-5.36, 0.32)], "ember", 12)
            m.box([x, 0.55, -4.95], [0.26, 1.15, 0.42], "iron", bottom=True, taper=(1.2, 1.2))
    m.part = 1
    m.lathe([0, 1.18, 2.60], [(0.60, 0), (0.60, 0.16), (0.50, 0.22)], "iron", 14, cap="iron")
    cast(m, 2.60, [(1.38, 0.52, 0.52, 0.56), (1.86, 0.56, 0.54, 0.60), (2.08, 0.42, 0.38, 0.46)], "lowsteel", 12, cap="forged", square=2.4)
    with m.only(0, 2):
        m.lathe([0, 2.06, 2.50], [(0.22, 0), (0.22, 0.1), (0.14, 0.15)], "gilt", 10, cap="iron")
    m.part = 2
    for x in (-0.14, 0.14):
        with m.same("gun"):
            m.tube([x, 1.80, 3.0], [x, 1.80, 4.62], 0.085, "iron", 8)
            with m.only(0, 2):
                m.tube([x, 1.80, 4.30], [x, 1.80, 4.68], 0.115, "iron", 8)
    m.part = 0
    tigers_gear(m, rows)
    return m


def tigers_gear(m, rows):
    """A boat that is dragged over beaches: scars below, ropes, fins, a net with something to eat in it, and marks for each beach."""
    side = lambda s, z, up=0.0, out=0.27: np.array([s * (np.interp(z, rows[:, 0], rows[:, 1]) + out), np.interp(z, rows[:, 0], rows[:, 2]) + 0.02 + up, z])
    for s in (1, -1):
        # A rope along the tube, in loops, and signs on the tube itself.
        line = [side(s, z, -0.10 * abs(np.sin(k * np.pi / 2)) + 0.03, 0.26) for k, z in enumerate(np.linspace(-4.3, 3.3, 17))]
        with m.only(0, 1):
            m.hose(line, 0.020, "rope", 4)
        for z in np.linspace(-4.3, 3.3, 9):
            with m.only(0, 0):
                m.box(side(s, z, 0.03, 0.245), [0.05, 0.07, 0.12], "gun")
        for z, name, high in ((-0.25, "number", 0.40), (1.85, "habit" if s > 0 else "joke", 0.34)):
            m.sign(name, side(s, z, 0.02, 0.272), unit([s, 0.12, 0.10 if z > 1 else 0]), high, on="team")
        for z, name in ((-3.5, "tally" if s > 0 else "chalk"), (-2.0, "tally")):
            m.sign(name, side(s, z, 0.0, 0.272), [s, 0.05, 0], 0.34)
        for z in (-3.0, 0.3, 2.2):
            m.tread([s * 1.3, 0.42, z], 0.7, 0.6)
        m.sign("drips", [s * 1.46, 0.74, 0.0], unit([s, -0.2, 0]), 0.34), m.sign("bare", [s * 1.20, 0.72, 2.3], unit([s, -0.6, 0.2]), 0.44)
        # On the fore deck: handles, cleats, plates to stand on.
        g.eye(m, [s * 1.00, 1.215, 1.60], UP, (0, 0, 1), 0.07, 0.024), g.eye(m, [s * 0.72, 1.40, 3.20], unit([0, 1, -0.12]), (0, 0, 1), 0.07, 0.024)
        m.tread([s * 1.1, 1.18, 1.2], 0.5, 0.6), m.tread([s * 1.28, 1.10, -2.9], 0.6, 0.5)
        # In the cockpit: cans, a box, fins and a paddle.
        with m.only(0, 1):
            m.tube([s * 1.30, 1.14, -4.10], [s * 1.30, 1.14, -2.55], 0.022, "wood", 6), m.box([s * 1.30, 1.14, -2.36], [0.17, 0.03, 0.42], "wood", bottom=True)
        g.flask(m, [s * 1.02, 0.72, -1.60], [s * 1.02, 1.10, -1.60], 0.07, "red" if s > 0 else "iron")
    g.jerry(m, -0.22, 0.575, -4.32, 0, "bone"), g.jerry(m, 0.22, 0.575, -4.32, 0, "drab")
    g.net(m, 0.0, 1.15, 1.42, 0.95, 0.44, 0.24, 0, "tigers net", 6), g.coil(m, 0.62, 1.255, 1.90, 0.15, 3, 0.022, "tigers coil")
    for k, x in enumerate((-0.55, -0.42)):    # a pair of fins drying in the wind
        with m.only(0, 1):
            m.solid([[[x - 0.05, 1.27, 1.72], [x + 0.05, 1.27, 1.72], [x + 0.10, 1.30, 2.10], [x - 0.10, 1.30, 2.10]][::-1], [[x - 0.05, 1.27, 1.72], [x + 0.05, 1.27, 1.72], [x + 0.10, 1.30, 2.10], [x - 0.10, 1.30, 2.10]]], "rubber")
    # The wheelhouse: a search light, a step, wipers, a horn.
    with g.near(m):
        m.tube([0.52, 2.42, 0.28], [0.52, 2.42, 0.50], 0.13, "gun", 10, thin=0.15), m.disc([0.52, 2.42, 0.503], [0, 0, 1], 0.125, "lantern", 10), m.tube([0.52, 2.24, 0.36], [0.52, 2.36, 0.36], 0.03, "gun", 6)
        m.tube([-0.50, 2.33, 0.20], [-0.50, 2.33, 0.52], 0.025, "gilt", 8, thin=0.075)
    m.sign("number", [0.0, 1.34, 1.36], unit([0, 0.1, 1]), 0.36), m.sign("nostep", [0.45, 2.266, -0.45], UP, 0.24, (0, 0, 1), on="team")
    for x in (-0.92, 0.0, 0.92):
        m.sign("soot", [x, 1.783, -5.02], UP, 0.42, (0, 0, 1)), g.grab(m, [x - 0.12, 1.78, -4.86], [x + 0.12, 1.78, -4.86], 0.06, 0.014)
        with m.only(0, 0):
            m.hose([[x + 0.10, 1.62, -4.44], [x + 0.16, 1.40, -4.20], [x * 0.9, 0.80, -4.16], [x * 0.6, 0.62, -4.10]], 0.028, "black", 5)
    m.sign("hot", [0.46, 1.02, -4.645], [0, 0, -1], 0.24), m.sign("bar", [-0.46, 0.98, -4.645], [0, 0, -1], 0.22)
    m.part = 1
    g.eye(m, [0.30, 2.05, 2.30], UP, (0, 0, 1), 0.05, 0.016)
    for s in (1, -1):
        m.sign("tally" if s > 0 else "hands", [s * 0.555, 1.66, 2.58], unit([s, 0.0, 0]), 0.30)
    m.part = 0


def turtle():
    """A turtle of iron: an oval shell of thick plates with brass spikes, four flippers over its tracks, a tail, and a head with burning eyes and fire in its mouth. The shell rises and lets the flames out."""
    m = Forge(1024, 307)
    m.told = True
    m.lighter = True
    wide, long = 3.12, 3.62
    e = lambda t, k, y: np.array([wide * k * np.sin(t), y, long * k * np.cos(t)])
    ring = lambda k, y, n: [e(t, k, y) for t in np.arange(n) * TURN / n]
    for _ in m.both("side"):
        running_gear(m, 1.72, [2.3, 1.15, 0.0, -1.15, -2.3], 0.44, 0.84, (2.95, 0.80), (-2.95, 0.80), 0.42)
        # The flippers: broad paddles of armour that reach out over the ground.
        for way, tip in ((1, 3.98), (-1, 3.66)):
            line = [(1.20, 1.9 * way), (2.55, 1.35 * way), (3.10, 2.15 * way), (3.06, 3.00 * way), (2.42, tip * way), (1.62, 3.72 * way), (1.20, 3.0 * way)]
            line = line[::-1] if way > 0 else line
            shrunk = [(2.1 + (x - 2.1) * 0.86, 2.75 * way + (z - 2.75 * way) * 0.88) for x, z in line]
            m.slab(line, 1.02, 1.24, "lowsteel", "team", high=line, bevel=0.03, bottom=True)
            m.slab(shrunk, 1.22, 1.38, "team", bevel=0.04)
            # The shoulder: a hinge as long as the root of the flipper, and two rams that row with it.
            g.joint(m, [1.27, 1.30, 2.52 * way], [0, 0, 1.0], 0.19, 1.16, "gilt")
            for q in (0.0, 0.55):
                g.ram(m, [1.30, 1.62, (2.36 + q) * way], [2.22 + 0.10 * q, 1.46, (2.62 + q) * way], 0.085, 0.55)
            for q in (0.32, 0.64):
                a, b = np.array([1.35, 1.39, (1.9 + 1.6 * q) * way]), np.array([2.85, 1.39, (1.6 + 1.9 * q) * way])
                m.gap([a, b], UP, 0.06)
            for x, z in ((1.86, 3.82), (2.42, tip), (2.88, 3.36)):
                with m.only(0, 2), m.same("claw"):
                    m.place(x, 1.12, (z - 0.06) * way, np.arctan2(x - 1.6, 1.6 * way))
                    m.box([0, 0, 0.10], [0.24, 0.20, 0.44], "gilt", bottom=True, taper=(0.6, 0.7))
                    m.place()
    # The belly, and the fire under the shell.
    m.sheet([ring(0.62, 0.66, 20), ring(0.90, 1.00, 20), ring(0.92, 1.44, 20)], "dark", True, 30)
    m.sheet([ring(0.92, 1.44, 20), ring(0.84, 1.50, 20)], "gilt", True, 30)
    m.sheet([ring(0.84, 1.46, 20), ring(0.80, 2.05, 20), ring(0.56, 2.44, 20)], "ember", True, 30)
    m.face(ring(0.56, 2.44, 20), "ember", coarse=list(range(0, 20, 2)))
    for t in (np.arange(10) + 0.5) * TURN / 10:
        with m.only(0, 2), m.same("nozzle"):
            m.place(*e(t, 0.84, 1.60), t)
            m.lathe([0, 0, 0], [(0.16, -0.1), (0.16, 0.1)], "iron", 6, cap="iron")
            m.place()
    # Neck, head and tail.
    oval = lambda z, w, h, y: parts.section(parts.oval(w, h, 12, 2.6), z, 0, y)
    m.loft([oval(2.7, 0.62, 0.42, 1.30), oval(3.75, 0.56, 0.40, 1.46)], "iron", crease=35)
    for z in (3.32, 3.60):
        with m.only(0, 1):
            m.loft([oval(z - 0.07, 0.66, 0.48, 1.42), oval(z + 0.07, 0.66, 0.48, 1.42)], "gilt", crease=35)
    # The head: a skull of flat plates, a brow in the colour of the side, lamps for eyes, a jaw on a hinge.
    def skull(z, w, low, top, brow=0.62):
        return [[w, low + 0.14, z], [w * 1.04, (low + top) / 2 + 0.04, z], [w * brow, top, z], [-w * brow, top, z], [-w * 1.04, (low + top) / 2 + 0.04, z], [-w, low + 0.14, z], [-w * 0.6, low, z], [w * 0.6, low, z]]
    keep_ = (range(5), range(8))
    m.loft([skull(3.62, 0.60, 1.34, 1.98), skull(3.92, 0.84, 1.32, 2.14), skull(4.46, 0.82, 1.32, 2.10), skull(4.96, 0.54, 1.34, 1.88), skull(5.24, 0.28, 1.40, 1.72)], "forged", crease=12, coarse=keep_)
    with m.only(0, 2):    # three plates lie over each other from the neck to the nose
        for z0, z1, w0, w1, y0, y1, paint in ((3.66, 4.18, 0.52, 0.60, 2.10, 2.25, "lowsteel"), (4.10, 4.64, 0.60, 0.50, 2.20, 2.14, "team"), (4.56, 5.10, 0.46, 0.30, 2.14, 1.90, "lowsteel")):
            top_ = [[-w0, y0, z0], [-w1, y1, z1], [w1, y1, z1], [w0, y0, z0]]
            low_ = [[p_[0] * 1.06, p_[1] - 0.11, p_[2]] for p_ in top_]
            m.solid([top_] + [[low_[k], low_[(k + 1) % 4], top_[(k + 1) % 4], top_[k]] for k in range(4)], paint, 0.02)
            rivets(m, top_, UP, 0.22, 0.026, 0.07)
    with m.only(0, 2):    # a beak of brass
        m.solid([[[-0.30, 1.70, 5.14], [0.30, 1.70, 5.14], [0, 1.24, 5.46]], [[0.30, 1.70, 5.14], [-0.30, 1.70, 5.14], [0, 1.90, 5.06]], [[-0.30, 1.70, 5.14], [0, 1.24, 5.46], [0, 1.90, 5.06]], [[0, 1.24, 5.46], [0.30, 1.70, 5.14], [0, 1.90, 5.06]]], "gilt")
    m.box([0, 1.02, 4.46], [1.12, 0.17, 1.30], "forged", bottom=True, bevel=0.05, taper=(1.06, 1))    # the jaw
    m.box([0, 1.18, 4.40], [0.90, 0.20, 1.14], "ember", bottom=True)
    for _ in m.both("eye"):
        g.joint(m, [0.62, 1.22, 3.86], [1.0, 0, 0], 0.20, 0.54, "gilt")
        g.ram(m, [0.70, 1.46, 3.62], [0.66, 1.04, 4.22], 0.055, 0.5)
        with m.only(0, 1):
            for k, z in enumerate(np.linspace(4.12, 4.98, 6)):    # teeth of brass, from above and from below
                m.solid([[[0.60, 1.11, z - 0.06], [0.60, 1.11, z + 0.06], [0.58, 1.30, z]], [[0.52, 1.11, z + 0.06], [0.52, 1.11, z - 0.06], [0.58, 1.30, z]], [[0.60, 1.11, z + 0.06], [0.52, 1.11, z + 0.06], [0.58, 1.30, z]], [[0.52, 1.11, z - 0.06], [0.60, 1.11, z - 0.06], [0.58, 1.30, z]]], "gilt")
        # A lamp of a ship as an eye: a housing with a rim, glass deep inside it, two bars, and a lid.
        way_ = unit([0.42, 0.10, 0.90])
        c_ = np.array([0.66, 1.92, 4.36])
        with m.only(0, 2):
            m.tube(c_ - way_ * 0.22, c_ + way_ * 0.16, 0.22, "iron", 14), m.disc(c_ + way_ * 0.162, way_, 0.175, "sunfire", 14)
        with m.only(3):
            m.tube(c_ - way_ * 0.22, c_ + way_ * 0.18, 0.21, "sunfire", 8)
        with m.only(0, 1):
            a_ = unit(np.cross(UP, way_))
            b_ = np.cross(way_, a_)
            m.hose([c_ + way_ * 0.17 + (a_ * np.cos(t) + b_ * np.sin(t)) * 0.205 for t in np.linspace(0, TURN, 15)], 0.034, "gilt", 6)
            for k in (-0.07, 0.07):
                m.beam(c_ + way_ * 0.20 + a_ * k - b_ * 0.19, c_ + way_ * 0.20 + a_ * k + b_ * 0.19, 0.022, "iron")
            lid_ = [c_ + b_ * 0.20 - a_ * 0.26 - way_ * 0.20, c_ + b_ * 0.20 + a_ * 0.26 - way_ * 0.20, c_ + b_ * 0.27 + a_ * 0.22 + way_ * 0.34, c_ + b_ * 0.27 - a_ * 0.22 + way_ * 0.34]
            m.solid([[p_ + b_ * 0.05 for p_ in lid_][::k] if k > 0 else lid_[::-1] for k in (1, -1)] + [[lid_[(k + 1) % 4], lid_[k], lid_[k] + b_ * 0.05, lid_[(k + 1) % 4] + b_ * 0.05] for k in range(4)], "team")
    m.tube([0, 1.36, -2.9], [0, 1.16, -4.18], 0.42, "forged", 10, thin=0.06)
    # ---- The shell, which rises ----
    m.part = 2
    m.sheet([ring(0.95, 1.52, 24), ring(1.05, 1.60, 24), ring(1.05, 1.84, 24), ring(0.98, 1.92, 24)], "lowsteel", True, 25, coarse=(range(4), range(0, 24, 2)))
    m.sheet([ring(1.0, 1.86, 24), ring(0.80, 2.46, 24), ring(0.50, 3.05, 24), ring(0.20, 3.30, 24)], "dark", True, 60, coarse=(range(4), range(0, 24, 2)))
    m.sheet([ring(0.20, 2.5, 12), ring(0.70, 2.1, 12), ring(0.95, 1.52, 12)], "dark", True, 60)
    high = lambda k: 1.90 + 1.44 * (1 - k ** 2) ** 0.80    # the dome
    at = lambda t, k, up=0.0: e(t, k, high(min(k, 0.999)) + up)

    def scale(t0, t1, k0, k1, material, name, bend=0.0):
        """A plate of the shell from one ring to the next, thick, its top smaller than its foot."""
        a, b, g = t0, t1, 0.018
        foot = [at(a + g / k0, k0), at(b - g / k0, k0), at(b - g / k1 - bend, k1), at(a + g / k1 + bend, k1)]
        middle = np.mean(foot, 0)
        out = unit(np.cross(foot[1] - foot[0], foot[3] - foot[0])) * 0.15
        top = [middle + (p - middle) * 0.88 + out for p in foot]
        m.solid([top] + [[foot[k], foot[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], material, 0.035)
        rivets(m, top, out, 0.40, 0.045, 0.12)
        return np.mean(top, 0), unit(out)
    spikes = []
    for n in range(12):
        t0, t1 = (n - 0.5) * TURN / 12, (n + 0.5) * TURN / 12
        spikes.append(scale(t0, t1, 0.985, 0.76, "forged" if n % 2 else "lowsteel", "rim"))
    for n in range(6):
        t0, t1 = (n - 0.5) * TURN / 6, (n + 0.5) * TURN / 6
        spikes.append(scale(t0, t1, 0.735, 0.33, "team", "large", 0.05))
    top = [at((n + 0.5) * TURN / 6, 0.31) for n in range(6)]
    over = [np.array([p[0] * 0.80, 3.44, p[2] * 0.80]) for p in top]
    m.solid([over] + [[top[k], top[(k + 1) % 6], over[(k + 1) % 6], over[k]] for k in range(6)], "gilt", 0.04)
    for n, (p, way) in enumerate(spikes):
        if n < 12 and n % 2 == 0:
            continue
        side = unit(np.cross(way, [0.3, 0, 1.0]))
        other = np.cross(way, side)
        r = 0.20 if n < 12 else 0.17
        foot = [p + (side * np.cos(t) + other * np.sin(t)) * r for t in np.arange(5) * TURN / 5]
        with m.only(0, 2), m.same("spike"):
            m.solid([[foot[k], foot[(k + 1) % 5], p + way * 0.52] for k in range(5)], "gilt")
    # Signs on the great plates of the shell, each beside its spike, and rings to lift it off for cleaning.
    for n in range(6):
        p, n_ = spikes[12 + n]
        t = n * TURN / 6
        side = unit(np.array([np.cos(t), 0, -np.sin(t)]))
        up_ = np.cross(n_, side)
        up_ = up_ if up_[1] > 0 else -up_
        for q, name in ((-1, ("number", "tally", "habit", "chalk", "number", "joke")[n]), (1, ("habit", "number", "chalk", "number", "joke", "number")[n])):
            m.sign(name, p + side * q * 0.52 - up_ * 0.12, n_, 0.50, up_, on="team")
        g.eye(m, p + up_ * 0.42, n_, side, 0.09, 0.03), m.tread(p - up_ * 0.3, 0.6, 0.35)
    m.part = 0
    turtle_gear(m)
    return m


def turtle_gear(m):
    """Lanterns, a scroll case, a kettle and a small turtle of brass that rides on the nose."""
    for s in (1, -1):
        for way in (1, -1):
            m.sign("number" if way > 0 else "arrows", [s * 2.35, 1.385, 2.55 * way], UP, 0.44 if way > 0 else 0.26, (0, 0, -1 if way > 0 else 1), on="team")
            m.tread([s * 2.3, 1.38, 3.1 * way], 0.6, 0.6), g.eye(m, [s * 1.55, 1.385, 3.2 * way], UP, (0, 0, 1), 0.08, 0.028)
            g.grab(m, [s * 2.75, 1.385, 2.3 * way], [s * 2.75, 1.385, 2.75 * way], 0.07, 0.017)
        # A lantern of brass and paper on a hook beside the neck.
        with m.only(0, 1):
            m.hose([[s * 0.58, 1.72, 3.44], [s * 0.86, 1.92, 3.44], [s * 0.96, 1.84, 3.44]], 0.022, "gilt", 5)
            m.lathe([s * 0.96, 1.52, 3.44], [(0.05, 0), (0.12, 0.05), (0.13, 0.17), (0.05, 0.25)], ["gilt", "lantern", "gilt"], 8, cap="gilt")
    with g.near(m):
        m.lathe([0, 2.20, 4.10], [(0.15, 0), (0.15, 0.03), (0.12, 0.09), (0.06, 0.13), (0.001, 0.14)], "gilt", 9)
        m.box([0, 2.235, 4.27], [0.07, 0.06, 0.10], "gilt", bevel=0.015)
        for x, z in ((-0.13, 4.20), (0.13, 4.20), (-0.13, 4.0), (0.13, 4.0)):
            m.box([x, 2.215, z], [0.09, 0.03, 0.06], "gilt")
    g.rope(m, [[-0.44, 1.18, 5.0], [-0.30, 1.04, 5.16], [0.10, 1.02, 5.18], [0.44, 1.18, 5.0]], 0.028)
    g.jerry(m, 0.62, 1.40, -3.05, 0.2, "iron"), g.jerry(m, -0.62, 1.40, -3.05, -0.2, "bone")


# ---- Iran ----

def drone_truck():
    """A truck with a round bonnet and a stair of two broad steps on its back. On each step lie two great drones like arrowheads, in the colour of the side."""
    m = Forge(1024, 308)
    m.told = True
    m.lighter = True
    for _ in m.both("side"):
        for z in (2.62, -1.52, -2.72):
            d.wheel(m, 1.03, z, 0.54, 0.46, hub="forged", lugs=16, bolts=8)
        arc_guard(m, 0.62, 1.28, 0.54, 2.62, 0.70, -1.35, 1.35, 7)
        for q in (-0.95, -0.45, 0.10, 0.62, 1.08):    # joints and rivets of the mudguard
            w = np.array([0, np.cos(q), np.sin(q)])
            m.gap([np.array([e, 0.54, 2.62]) + w * 0.703 for e in (0.66, 1.26)], w, 0.028)
        for q in np.linspace(-1.2, 1.2, 13):
            w = np.array([0, np.cos(q), np.sin(q)])
            m.bolts([np.array([1.23, 0.54, 2.62]) + w * 0.70], w, 0.022)
        for x, y0, y1, z0, z1 in ((1.262, 0.56, 0.88, 0.76, 1.64), (1.252, 0.60, 1.00, -0.76, 0.06)):    # the lockers have lids
            m.outline([[x, y0, z1], [x, y0, z0], [x, y1, z0], [x, y1, z1]], 0.03, 0.18, 0.026, 0.02)
            with m.baked():
                m.box([x + 0.005, y1 - 0.09, (z0 + z1) / 2], [0.05, 0.06, 0.18], "gun")
        with m.only(0, 2):
            m.box([1.04, 0.72, 1.20], [0.44, 0.40, 1.10], "lowsteel", bottom=True, bevel=0.04)
            m.box([1.02, 0.80, -0.35], [0.46, 0.50, 1.00], "iron", bottom=True, bevel=0.04)
        d.lamp(m, 0.94, 1.30, 3.20, 0.24, 0.22)
        exhaust(m, 1.10, 1.05, 2.86, 0.46, 0.15, 10)
        parts.lamp(m, 0.98, 1.0, -3.92, 0.08, "tail", -1, "red")
    m.box([0, 0.84, -0.1], [0.90, 0.36, 7.3], "dark", bottom=True)
    # The bonnet: a boiler with a ring of brass.
    drum(m, 0, 1.12, [(1.80, 0.66), (3.30, 0.66)], "team", 16)
    drum(m, 0, 1.12, [(3.28, 0.70), (3.30, 0.76), (3.50, 0.76), (3.54, 0.70), (3.54, 0.55), (3.46, 0.53)], "gilt", 16, front="black")
    with m.baked():
        for x in np.linspace(-0.42, 0.42, 5):
            h = np.sqrt(0.52 ** 2 - x * x)
            m.tube([x, 1.12 - h, 3.49], [x, 1.12 + h, 3.49], 0.045, "iron", 8)
    boiler_fittings(m, 1.12, 0.66, 1.96, 3.28)
    m.bolts([[x, y, 3.752] for x in (-1.02, -0.80, 0.80, 1.02) for y in (0.60, 0.72)], [0, 0, 1], 0.028, "forged")
    m.box([0, 0.66, 3.64], [2.30, 0.28, 0.22], "caution", bottom=True, bevel=0.04)
    cab = ([(0.98, 0.80, 0.70), (1.06, 1.24, 0.68), (1.04, 1.60, 0.68), (0.90, 2.28, 0.76)], [(0.98, 0.80, 1.90), (1.06, 1.24, 1.92), (1.04, 1.60, 1.90), (0.90, 2.28, 1.62)], 1.66, 2.18, 2.44)
    body(m, cab[:2], "lowsteel", bevel=0.06)
    m.slab([(1.02, 1.84), (1.02, 0.66), (-1.02, 0.66), (-1.02, 1.84)], 2.26, 2.44, "team", inset=0.03, bevel=0.05, bottom=True)
    rivets(m, [[-0.98, 2.44, 1.78], [0.98, 2.44, 1.78], [0.98, 2.44, 0.70], [-0.98, 2.44, 0.70]], UP, 0.24, 0.028)
    for x in (-0.46, 0.46):
        with m.same("pane"):
            m.face([[x - 0.38, 1.68, 1.875], [x + 0.38, 1.68, 1.875], [x + 0.36, 2.20, 1.665], [x - 0.36, 2.20, 1.665]], "lantern")
            with m.only(0, 1):    # a hood of iron all around it
                for p_, q_ in (([-0.40, 1.67, 1.95], [-0.38, 2.24, 1.74]), ([0.40, 1.67, 1.95], [0.38, 2.24, 1.74])):
                    m.beam([x + p_[0], p_[1], p_[2]], [x + q_[0], q_[1], q_[2]], 0.11, "iron")
                m.box([x, 1.665, 1.94], [0.86, 0.07, 0.20], "iron", bottom=True), m.box([x, 2.245, 1.76], [0.84, 0.08, 0.26], "iron", bottom=True)
    with m.only(0, 1):
        g.bust(m, 0.46, 1.66, 1.79, -0.1, "bone", 0.88), g.bust(m, -0.44, 1.64, 1.79, 0.4, "black", 0.88)
        m.hose([[0.46 + 0.15 * np.cos(t), 1.76 + 0.13 * np.sin(t), 1.965] for t in np.linspace(0, TURN, 11)], 0.016, "black", 4)
    for _ in m.both("cab"):
        m.face([[1.032, 1.66, 1.74], [1.032, 1.66, 0.94], [0.925, 2.18, 0.98], [0.925, 2.18, 1.56]], "glass")
    cab_fittings(m, *cab, [[[x - 0.38, 1.68, 1.877], [x + 0.38, 1.68, 1.877], [x + 0.36, 2.20, 1.667], [x - 0.36, 2.20, 1.667]] for x in (-0.46, 0.46)],
                 [[1.032, 1.66, 1.74], [1.032, 1.66, 0.94], [0.925, 2.18, 0.98], [0.925, 2.18, 1.56]], paint="lowsteel", lamps=(-0.30, 0.0, 0.30))
    # The bed.
    m.box([0, 1.20, -1.70], [2.46, 0.16, 4.40], "lowsteel", bottom=True, bevel=0.03)
    bed_edge(m, 1.23, 1.20, -3.90, 0.4)
    with m.only(0, 1):    # a crate and a coil of cable on the free part of the bed
        d.plate(m, [[0.901, 1.32, 0.30], [0.901, 1.32, -0.50], [0.901, 1.76, -0.50], [0.901, 1.76, 0.30]], thick=0.04, material="lowsteel", bevel=0, slope=0.03)
        d.plate(m, [[-0.901, 1.32, -0.50], [-0.901, 1.32, 0.30], [-0.901, 1.76, 0.30], [-0.901, 1.76, -0.50]], thick=0.04, material="lowsteel", bevel=0, slope=0.03)
    m.box([0, 1.54, -0.10], [1.80, 0.56, 0.90], "iron", bottom=True, bevel=0.04)
    for side in (-1, 1):
        with m.only(0, 2), m.same("ram"):
            m.tube([side * 0.80, 1.30, 0.20], [side * 0.80, 2.30, 0.42], 0.13, "gilt", 8)
    for side in (-1, 1):    # what lifts the stair: a hinge at the stern, long rams, and a prop
        g.ram(m, [side * 1.10, 1.32, -1.95], [side * 1.10, 2.10, -0.95], 0.10, 0.55)
        with m.only(0, 2):
            m.beam([side * 1.12, 1.30, -0.10], [side * 1.12, 2.02, -1.20], 0.10, "iron"), m.tube([side * 1.24, 1.34, -3.66], [side * 0.80, 1.34, -3.66], 0.15, "gilt", 10)
    # The stair leans back: two steps, each with two dark cells and two drones that lie in front of them.
    m.place(0, 1.36, -3.72, 0, -0.27)
    half, step, rise = 1.28, 2.25, 0.94
    for n in range(2):
        z0, z1, y = (1 - n) * step, (2 - n) * step, 0.74 + rise * n
        m.box([0, y / 2, (z0 + z1) / 2], [half * 2, y, step], "lowsteel", "iron", bottom=True, bevel=0.03)
        with m.only(0, 2):
            m.box([0, y - 0.06, z1 - 0.03], [half * 2 + 0.06, 0.18, 0.12], "lowsteel", bottom=True, bevel=0.02)
        for x in (-0.62, 0.62):
            if n:
                with m.only(0, 2), m.same("cell"):
                    m.face([[x - 0.46, y - 0.74, z1 + 0.012], [x + 0.46, y - 0.74, z1 + 0.012], [x + 0.46, y - 0.16, z1 + 0.012], [x - 0.46, y - 0.16, z1 + 0.012]], "black")
            with m.same("drone"):
                q = z0 + 0.98
                top, low = y + 0.27, y + 0.14
                wing = [(x, q + 1.24), (x - 0.17, q + 0.86), (x - 0.60, q - 0.62), (x - 0.60, q - 0.88), (x + 0.60, q - 0.88), (x + 0.60, q - 0.62), (x + 0.17, q + 0.86)]
                m.slab(wing[::-1], low, top, "iron", "team", high=[(x + (a - x) * 0.94, q + (b - q) * 0.95) for a, b in wing[::-1]], bottom=True, bevel=0.02)
                with m.thin():
                    for side in (-1, 1):    # joints of its wings, the flaps behind, and rivets
                        m.gap([[x + side * 0.15, top + 0.003, q + 0.30], [x + side * 0.36, top + 0.003, q + 0.02]], UP, 0.022)
                        m.gap([[x + side * 0.15, top + 0.003, q - 0.55], [x + side * 0.53, top + 0.003, q - 0.55]], UP, 0.026)
                        m.gap([[x + side * 0.34, top + 0.003, q - 0.55], [x + side * 0.34, top + 0.003, q - 0.80]], UP, 0.022)
                        m.row([x + side * 0.19, top, q + 0.62], [x + side * 0.51, top, q - 0.46], UP, 0.13, 0.017)
                with m.only(0, 1):
                    drum(m, x, top + 0.02, [(q - 0.94, 0.13), (q + 0.60, 0.13), (q + 0.95, 0.10), (q + 1.32, 0.02)], ["bone", "bone", "gilt"], 8, back="ember")
                with m.only(0, 2):
                    for w in (-0.54, 0.54):
                        m.box([x + w, top + 0.10, q - 0.70], [0.05, 0.26, 0.34], "iron", taper=(1, 0.6))
    for _ in m.both("stair"):
        for n in range(2):
            z0, z1, y = (1 - n) * step, (2 - n) * step, 0.74 + rise * n
            m.row([half + 0.005, y - 0.24, z0 + 0.12], [half + 0.005, y - 0.24, z1 - 0.12], [1, 0, 0], 0.24, 0.03, "forged")
            with m.only(0, 1):
                m.box([half + 0.02, y / 2, z0 + 0.10], [0.08, y, 0.12], "iron", bottom=True)
            # Its walls have lids and ribs. Behind the lids are the engines that push the drones out.
            wall = [[half, 0.0, z1], [half, 0.0, z0], [half, y, z0], [half, y, z1]]
            for a in ((0.07, 0.46), (0.52, 0.89)):
                b = (0.12, 0.52) if n == 0 else (0.30, 0.76)
                with m.only(0, 1):
                    d.plate(m, wall, a, b, 0.050, "lowsteel", 0, slope=0.03)
                m.outline([d.on(wall, p, r, 0.052) for p, r in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))], 0.09, 0.20, 0.028, 0.024)
                with m.baked():
                    m.box(d.on(wall, (a[0] + a[1]) / 2, b[1] - 0.05, 0.055), [0.05, 0.07, 0.22], "gun")
                    for p in (a[0] + 0.06, a[1] - 0.06):
                        m.box(d.on(wall, p, b[0] - 0.015, 0.02), [0.06, 0.09, 0.12], "iron")
            if n:
                with m.baked():
                    m.box(d.on(wall, 0.48, 0.11, 0.004), [0.03, 0.16, 1.70], "caution", bottom=True)
            with m.only(0, 1):
                m.box([half + 0.02, y / 2, z1 - 0.10], [0.08, y, 0.10], "iron", bottom=True)
    # The wall that looks over the cab: two lids, and a stripe that warns.
    wall = [[-half, 0, 2 * step], [half, 0, 2 * step], [half, 0.62, 2 * step], [-half, 0.62, 2 * step]]
    for a in ((0.06, 0.46), (0.54, 0.94)):
        with m.only(0, 1):
            d.plate(m, wall, a, (0.34, 0.90), 0.050, "lowsteel", 0, slope=0.03)
        m.outline([d.on(wall, p, r, 0.052) for p, r in ((a[0], 0.34), (a[1], 0.34), (a[1], 0.90), (a[0], 0.90))], 0.09, 0.20, 0.028, 0.024)
    with m.baked():
        m.box([0, 0.10, 2 * step + 0.004], [half * 1.84, 0.12, 0.03], "caution", bottom=True)
    # Behind: two doors with bars that lock them, hinges, and lamps.
    high = 0.74 + rise
    with m.only(0, 1):
        for _ in m.both("door"):
            d.plate(m, [[1.20, 0.10, 0], [0.04, 0.10, 0], [0.04, high - 0.14, 0], [1.20, high - 0.14, 0]], thick=0.05, material="lowsteel", bevel=0, slope=0.03)
            m.tube([0.20, 0.06, -0.085], [0.20, high - 0.10, -0.085], 0.032, "gun", 5, ends=False)
            m.box([0.31, 0.72, -0.09], [0.30, 0.07, 0.05], "gilt", bottom=True)
            for y in (0.34, high - 0.38):
                with m.same("hinge"):
                    m.box([1.19, y, -0.05], [0.20, 0.12, 0.10], "iron", bottom=True)
    for _ in m.both("door"):
        m.outline([[1.10, 0.18, -0.052], [0.34, 0.18, -0.052], [0.34, high - 0.22, -0.052], [1.10, high - 0.22, -0.052]], 0.0, 0.22, 0.028, 0.024)
        with m.baked():
            m.box([0.72, 0.34, -0.055], [0.70, 0.16, 0.03], "caution", bottom=True)
            for y in (0.95, 1.05, 1.15, 1.25):
                m.box([0.72, y, -0.055], [0.52, 0.05, 0.04], "black", bottom=True)
    m.place()
    # The mast that speaks to the drones.
    with m.only(0, 2):
        m.tube([1.18, 1.25, 0.02], [1.18, 4.40, 0.02], 0.06, "iron", 6)
        for y, long in ((4.30, 0.34), (3.92, 0.34)):
            m.tube([1.18 - long, y, 0.02], [1.18 + long, y, 0.02], 0.045, "gilt", 5)
    drone_gear(m, half, step, rise)
    return m


def drone_gear(m, half, step, rise):
    """They fly kites when nobody looks: one of paper leans at the stair, with its tail, and a starling has moved into a box on the mast."""
    for s in (1, -1):
        out = unit([s, -0.05, 0])
        m.sign("number", [s * 1.056, 1.06, 1.42], unit([s, -0.12, 0]), 0.34), m.sign("joke" if s > 0 else "chalk", [s * 1.052, 1.06, 0.98], unit([s, -0.12, 0]), 0.28)
        g.grab(m, [s * 1.055, 1.34, 0.94], [s * 1.055, 1.34, 1.14], 0.06, 0.016, [s, 0, 0]), m.tread([s * 1.05, 0.9, 1.2], 0.4, 0.55), m.tread([s * 1.0, 1.25, 2.6], 0.5, 0.45)
        m.sign("fuel", [s * 1.266, 0.72, 1.20], [s, 0, 0], 0.22), m.sign("wrench", [s * 1.254, 0.80, -0.35], [s, 0, 0], 0.24)
        g.mudflap(m, s * 1.03, 0.30, 1.05, -3.32, 0.46), g.eye(m, [s * 0.72, 1.20, -3.92], [0, 0, -1], (1, 0, 0), 0.08, 0.028), g.eye(m, [s * 0.62, 0.66, 3.755], [0, 0, 1], (1, 0, 0), 0.08, 0.028)
        g.rung(m, [s * 1.23, 1.10, -2.12], [s, 0, 0], wide=0.30)
    m.sign("number", [0.0, 0.66, 3.755], [0, 0, 1], 0.24)
    m.place(0, 1.36, -3.72, 0, -0.27)
    for s in (1, -1):
        m.sign("number", [s * (half + 0.056), 0.92, 0.70 * step], [s, 0, 0], 0.52), m.sign("habit" if s > 0 else "joke", [s * (half + 0.056), 0.92, 0.27 * step], [s, 0, 0], 0.52), m.sign("tally", [s * (half + 0.056), 0.24, 1.72 * step], [s, 0, 0], 0.24), m.sign("arrows", [s * (half + 0.056), 0.24, 1.28 * step], [s, 0, 0], 0.18)
        m.sign("drips", [s * (half + 0.006), 1.40, 0.5 * step], [s, 0, 0], 0.34), m.tread([s * half, 0.7, step], 0.6, 0.45)
        for n in range(2):    # marks on the wings of each drone
            y, q = 0.74 + rise * n + 0.273, (1 - n) * step + 0.98
            for x in (-0.62, 0.62):
                m.sign("habit" if n else "first", [x + s * 0.36, y + 0.004, q - 0.34], UP, 0.22, (0, 0, 1), on="team")
    # The kite: a cross of wood with cloth in two colours, and a tail with bows.
    with g.near(m):
        a, b, c, e = np.array([-0.62, 0.40, -0.62]), np.array([-0.26, 1.02, -0.32]), np.array([-0.62, 1.40, -0.14]), np.array([-0.98, 1.02, -0.32])
        o = np.array([-0.62, 1.02, -0.32])
        for p, q, stuff in ((a, b, "red"), (b, c, "bone"), (c, e, "red"), (e, a, "bone")):
            g.cloth(m, [o, p, q], stuff)
        m.tube(a + [0, 0, -0.01], c + [0, 0, -0.01], 0.010, "wood", 4), m.tube(e + [0, 0, -0.01], b + [0, 0, -0.01], 0.010, "wood", 4)
        m.hose([a, a + [0.10, -0.16, 0], a + [-0.04, -0.30, 0], a + [0.08, -0.44, 0]], 0.008, "rope", 4)
        for k in (0.12, 0.27, 0.40):
            m.box(a + [0.05, -k, 0], [0.12, 0.05, 0.02], "red" if k != 0.27 else "bone")
    m.place()
    with g.near(m):    # the starling's box
        m.box([1.18, 3.30, 0.10], [0.20, 0.24, 0.18], "wood", bottom=True, bevel=0.01), m.box([1.18, 3.44, 0.12], [0.27, 0.03, 0.27], "wood", bottom=True), m.disc([1.18, 3.33, 0.192], [0, 0, 1], 0.035, "black", 8), m.tube([1.18, 3.25, 0.19], [1.18, 3.25, 0.27], 0.010, "wood", 4)
    d.roll(m, [-0.62, 1.90, 0.10], [0.62, 1.90, 0.10], 0.10, "mat"), g.coil(m, 0.40, 1.825, -0.34, 0.16, 3, 0.022, "drone coil"), g.helmet(m, -0.40, 1.82, -0.32, 0.4, "iron")
    d.roll(m, [-0.70, 2.54, 0.84], [0.30, 2.54, 0.84], 0.09, "mat")


def mirror_tank():
    """A tank whose turret is a great cut stone: flat mirrors from night blue to the light of ice, held by gold. Pointed arches of gold stand on its skirts."""
    m = Forge(1024, 309)
    m.told = True
    m.lighter = True
    chassis(m, 1.50, 0.80, [2.80, 1.70, 0.60, -0.50, -1.60, -2.70], 0.44, (3.66, 0.82), (-3.70, 0.80), 0.42, 1.36, 1.56, -4.28, 4.28)
    for _ in m.both("flank"):
        # Arches of gold with mirrors in them, one on each skirt.
        for n in range(4):
            z = 2.91 - 0.12 - 1.66 * (n + 0.5)
            with m.only(0, 2), m.same("arch"):
                arch = [(-0.52, 0.66), (0.52, 0.66), (0.52, 0.98), (0.30, 1.18), (0, 1.32), (-0.30, 1.18), (-0.52, 0.98)]
                outer = [[2.05, y, z - a] for a, y in arch]
                m.solid([outer] + [[[1.98, p[1], p[2]], [1.98, q[1], q[2]], q, p] for p, q in zip(outer, outer[1:] + outer[:1])], "gilt")
                m.face([[2.056, 0.99 + (y - 0.99) * 0.74, z - a * 0.76] for a, y in arch], "mirror_c" if n % 2 else "mirror_b")
        exhaust(m, 1.44, 1.42, 2.46, -3.62, 0.25)
        with m.only(0, 2):
            m.box([1.50, 1.62, -2.35], [0.70, 0.34, 1.20], "lowsteel", bevel=0.04)
    m.box([0, 1.70, -3.30], [2.05, 0.26, 1.60], "team", bevel=0.05)
    d.louvres(m, [[-0.60, 1.835, -2.95], [0.60, 1.835, -2.95], [0.60, 1.835, -3.75], [-0.60, 1.835, -3.75]], count=5, deep=0.06, frame=0.06, material="lowsteel")
    # The stone: a foot of gold, then two rows of flat mirrors turned against each other, and a table on top in the colour of the side.
    m.part = 1
    c, n = -0.4, 8
    m.lathe([0, 1.56, c], [(1.55, 0), (1.66, 0.10), (1.66, 0.28), (1.50, 0.34)], ["iron", "gilt", "gilt"], 24)
    p = lambda r, y, half: [np.array([r * np.sin((k + half) * TURN / n), y, c + r * np.cos((k + half) * TURN / n)]) for k in range(n)]
    a, b, e, g = p(1.52, 1.86, 0.5), p(2.00, 2.34, 0.0), p(1.62, 2.92, 0.5), p(0.98, 3.34, 0.0)
    stone = lambda k, light: MIRRORS[(k * 3 + light) % 4]
    for k in range(n):
        q = (k + 1) % n
        m.face([a[k - 1], a[k], b[k]], stone(k, 3))
        m.face([a[k], b[q], b[k]], stone(k, 0))
        m.face([b[k], b[q], e[k]], stone(k, 1))
        m.face([b[k], e[k], e[k - 1]], stone(k, 2))
        m.face([e[k - 1], e[k], g[k]], stone(k, 0))
        m.face([e[k], g[q], g[k]], stone(k, 1))
        with m.only(0, 2):    # gold holds the widest edge
            m.beam(b[k], b[q], 0.13, "gilt")
        with m.only(0, 1):
            m.beam(b[k], e[k], 0.07, "gilt")
            m.beam(b[k], e[k - 1], 0.07, "gilt")
            m.beam(e[k], g[k], 0.06, "gilt")
            m.beam(e[k], g[q], 0.06, "gilt")
    table = [v + [0, 0.10, 0] for v in g]
    m.solid([table] + [[g[k], g[(k + 1) % n], table[(k + 1) % n], table[k]] for k in range(n)], ["team"] + ["gilt"] * n, 0.02)
    m.lathe([0, 3.42, c], [(0.36, 0), (0.30, 0.10), (0.12, 0.18), (0.20, 0.32), (0.03, 0.62)], "gilt", 10)
    # The gun: a thick rod of glass in rings of gold.
    m.box([0, 2.24, 1.55], [0.96, 0.62, 0.62], "team", bottom=True, bevel=0.08)
    m.part = 2
    m.tube([0, 2.20, 1.75], [0, 2.20, 5.75], 0.17, "iron", 10, thin=0.14)
    for z, r in ((2.30, 0.27), (3.45, 0.24), (4.60, 0.22)):
        with m.only(0, 2):
            m.tube([0, 2.20, z - 0.16], [0, 2.20, z + 0.16], r, "gilt", 10)
    m.tube([0, 2.20, 5.60], [0, 2.20, 6.14], 0.26, "gilt", 10)
    m.disc([0, 2.20, 6.15], [0, 0, 1], 0.19, "mirror_c", 10)
    m.part = 0
    mirror_gear(m)
    return m


def mirror_gear(m):
    """Glass has to be clean: a bucket, a brush, a box of cloths, and a carpet to sit on when the work is done."""
    for s in (1, -1):
        # On the guard: a rolled carpet or a bucket with a brush, a rope, eyes, a lid.
        if s > 0:
            d.roll(m, [1.52, 1.71, 1.90], [1.52, 1.71, 0.70], 0.145, "carpet"), g.shovel(m, [1.72, 1.565, 0.40], [1.72, 1.565, -0.80], UP)
        else:
            g.bucket(m, -1.52, 1.56, 1.70, 0.15, 0.26), g.shovel(m, [-1.46, 1.565, 1.42], [-1.60, 1.565, 0.30], UP, "bar"), g.jerry(m, -1.52, 1.56, -0.30, 0, "bone"), g.jerry(m, -1.52, 1.56, -0.52, 0, "plain")
        for z in (3.10, 2.30, -1.40):
            g.eye(m, [s * 1.78, 1.56, z], UP, (0, 0, 1), 0.07, 0.024)
        g.flap(m, [[s * 1.50 - 0.28, 1.792, -1.90], [s * 1.50 + 0.28, 1.792, -1.90], [s * 1.50 + 0.28, 1.792, -2.80], [s * 1.50 - 0.28, 1.792, -2.80]], material="plain", thick=0.035, hinges="a0" if s < 0 else "a1")
        m.tread([s * 1.5, 1.56, 2.7], 0.7, 0.65), m.tread([s * 1.5, 1.56, 0.0], 0.6, 0.45)
        m.sign("step", [s * 1.46, 1.565, 2.72], UP, 0.28, (0, 0, 1))
        for z in (2.08, 0.42, -1.24):    # between the arches: handles and signs
            g.grab(m, [s * 1.99, 1.18, z - 0.10], [s * 1.99, 1.18, z + 0.10], 0.05, 0.014, [s, 0, 0])
        m.sign("number", [s * 1.78, 1.62, -2.35], [s, 0, 0], 0.34) if s > 0 else m.sign("tally", [-1.86, 1.62, -2.35], [-1, 0, 0], 0.34)
        # The deck behind: lids, a habit, stains.
        m.sign("habit" if s > 0 else "number", [s * 0.80, 1.832, -2.80], UP, 0.44, (0, 0, 1), on="team"), m.sign("oil" if s > 0 else "hot", [s * 0.82, 1.832, -3.6], UP, 0.28, (0, 0, 1), on="team")
        g.eye(m, [s * 0.9, 1.83, -3.98], UP, (0, 0, 1), 0.06, 0.02)
    g.spare_links(m, [0.74, 1.10, -4.29], [-0.74, 1.10, -4.29], [0, 0, -1], 0.36, 6)
    g.rope(m, [[-1.1, 1.18, 4.32], [-0.6, 0.96, 4.36], [0, 0.88, 4.37], [0.6, 0.96, 4.36], [1.1, 1.18, 4.32]], 0.030)
    for x in (-1.1, 1.1):
        g.eye(m, [x, 1.06, 4.29], [0, 0, 1], (1, 0, 0), 0.09, 0.03)
    m.sign("number", [0.0, 1.32, 4.285], [0, 0, 1], 0.36), m.sign("weight", [0.62, 1.32, 4.285], [0, 0, 1], 0.24)
    m.part = 1
    for s in (1, -1):    # a joke that only friends see, and handles to climb over the gold
        m.sign("chalk" if s > 0 else "joke", [s * 0.482, 2.24, 1.58], [s, 0, 0], 0.34, on="team")
    m.part = 2
    m.sign("tally", [0.171, 2.20, 2.86], [1, 0, 0], 0.22), m.sign("tally", [-0.171, 2.20, 2.86], [-1, 0, 0], 0.22)
    m.part = 0


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    furnace=furnace, icebreaker=icebreaker, carrier_hunter=carrier_hunter, sun_chariot=sun_chariot, crossing_rig=crossing_rig,
    sea_tigers=sea_tigers, turtle=turtle, drone_truck=drone_truck, mirror_tank=mirror_tank).items()}
