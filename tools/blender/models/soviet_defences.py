"""Defences of the Soviet Union and of its countries. Each has one large idea that is seen from above at once: a claw that holds a ball of lightning,
a mortar in a ring of shells, two bowls of fire with a mouth between them, a mane of ice, a fan of rockets, a burning mirror, a door in a mountain,
a falcon with open wings. All else is calm.

Storm Coil, Siege Mortar and Fire Gate have the red paint of the Soviet Union in the shader (see RedPaint in game/BuildingModels.cs): what must keep its
own colour there holds enough green. The others know only "team"."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import paints  # noqa: E402
import soviet as so
from kit import Forge
from make_models import UP, noise, smooth, unit
from soviet import TURN, around, block, spun
from soviet_vehicles import ball


# ---- Paint ----

def storm(s):
    """A ball of lightning: violet, with white veins that branch."""
    vein = np.maximum(smooth(0.052, 0.0, np.abs(noise(s.P, 1.15, 301) - 0.5)), 0.7 * smooth(0.022, 0.0, np.abs(noise(s.P, 0.6, 302) - 0.5)))[..., None]
    cloud = noise(s.P, 1.1, 303)[..., None]
    return np.array([0.34, 0.20, 0.98]) * (0.50 + 0.7 * cloud) * (1 - vein) + np.array([0.86, 0.84, 1.0]) * vein, 0.4, 0.0, 0.42 + 0.40 * vein[..., 0], 0


def spark(s):
    return np.broadcast_to(np.array([0.78, 0.76, 1.0]), s.P.shape), 0.5, 0.0, 0.85, 0


def stormpane(s):
    """A window of iron bars with violet light behind it."""
    bar = np.maximum(np.abs(s.a / 0.31 % 1 - 0.5) > 0.36, s.edge < 0.05) * 1.0
    light = np.array([0.46, 0.38, 1.0]) * (0.7 + 0.5 * noise(s.P, 0.6, 304))[..., None]
    return light * (1 - bar[..., None]) + 0.05 * bar[..., None], 0.4, 0.1, 0.42 * (1 - bar), 0


def copper(s):
    """Thick turns of copper. Redder, and they would take the colour of the side."""
    return np.array([0.84, 0.68, 0.225]) * (0.80 + 0.30 * noise(s.P * [1, 3, 1], 0.7, 305))[..., None], 0.50, 0.08, 0.07, 0


def brassy(s):
    return np.array([0.71, 0.580, 0.20]) * (0.84 + 0.28 * noise(s.P, 0.6, 306))[..., None], 0.45, 0.15, 0, 0


def yolk(s):
    """The noses of shells: strong yellow that no country paints over."""
    colour, *rest = paints.enamel(s, (0.92, 0.755, 0.10))
    colour = np.array(colour)
    colour[..., 2] = np.minimum(colour[..., 2], 0.17)
    return colour, *rest


def coldlight(s):
    """The mouth of the snow cannon: white and blue light in a spiral. It holds little red, so that no country paints it."""
    way = np.arctan2(s.P[..., 0], s.P[..., 1] - 9.3) + 2.2 * np.hypot(s.P[..., 0], s.P[..., 1] - 9.3)
    arm = smooth(-0.3, 0.7, np.sin(5 * way))[..., None]
    return np.array([0.04, 0.34, 0.62]) * (1 - arm) + np.array([0.20, 0.90, 1.0]) * arm, 0.5, 0.0, 0.22 + 0.36 * arm[..., 0], 0


def icefall(s):
    """Hanging ice: light at its edges, deep blue within, with a faint light. That stays above 0.1 everywhere: what is below gets shade and dirt, and then the ice has black specks."""
    streak = np.clip(0.75 * noise(s.P * [1, 0.22, 1], 0.55, 311) + 0.35 * noise(s.P, 0.3, 312), 0, 1)[..., None]
    return np.array([0.10, 0.36, 0.66]) * (1 - streak) + np.array([0.225, 0.88, 1.0]) * streak, 0.25, 0.0, 0.115 + 0.075 * streak[..., 0], 0.03 * streak[..., 0]


def snowfield(s):
    return np.array([0.93, 0.96, 1.0]) * (0.90 + 0.12 * noise(s.P, 0.7, 313))[..., None], 0.9, 0.0, 0.03, 0


def redlacquer(s):
    """Red lacquer. The buildings of the countries keep their red."""
    return np.array([0.70, 0.085, 0.055]) * (0.85 + 0.25 * noise(s.P, 0.7, 314))[..., None], 0.30, 0.05, 0, 0


def goldleaf(s):
    return np.array([0.96, 0.72, 0.17]) * (0.84 + 0.26 * noise(s.P, 0.5, 315))[..., None], 0.40, 0.15, 0.02, 0


def redlamp(s):
    """A round lantern of paper."""
    rib = np.abs((s.a / 0.24) % 1 - 0.5) * 2
    return np.array([1.0, 0.30, 0.09]) * (0.75 + 0.30 * rib)[..., None], 0.6, 0.0, 0.42, 0


def _nose(colour):
    return lambda s: (np.array(colour) * (0.90 + 0.14 * noise(s.P, 0.4, 316))[..., None], 0.35, 0.0, 0.16, 0)


NOSES = dict(nose0=(1.0, 0.78, 0.10), nose1=(0.20, 0.86, 0.36), nose2=(0.95, 0.20, 0.55), nose3=(0.16, 0.72, 1.0), nose4=(1.0, 0.45, 0.06))


def slabs(s):
    """Grey slabs of granite."""
    colour, *rest = so.granite(s)
    return colour * 1.12, *rest


def _blocks(s, base, wide, high, seed):
    row = np.floor(s.P[..., 1] / high)
    a = s.a + (row % 2) * wide / 2
    joint = np.maximum(np.abs(a / wide % 1 - 0.5) > 0.5 - 0.05 / wide, np.abs(s.P[..., 1] / high % 1 - 0.5) > 0.5 - 0.05 / high) * (abs(np.mean(s.N[1])) < 0.7)
    tone = noise(np.stack([np.floor(a / wide) * 3.1, row * 3.7, row * 0 + round(s.wide * 7)], -1), 1.0, seed, 1)
    return np.array(base) * ((0.80 + 0.36 * tone) * (0.90 + 0.18 * noise(s.P, 1.4, seed + 1)) * (1 - 0.34 * joint))[..., None], 0.95, 0.0, 0, -0.02 * joint


def limestone(s):
    return _blocks(s, (0.90, 0.80, 0.60), 1.5, 0.75, 321)


def claybrick(s):
    return _blocks(s, (0.86, 0.70, 0.48), 0.62, 0.30, 323)


def cornice(s):
    """A smooth band of light stone."""
    return np.array([0.97, 0.90, 0.72]) * (0.90 + 0.16 * noise(s.P, 0.9, 325))[..., None], 0.9, 0.0, 0, 0


def turquoise(s):
    """Glazed tiles."""
    return np.array([0.06, 0.56, 0.58]) * (0.80 + 0.4 * noise(s.P, 0.35, 326))[..., None], 0.25, 0.1, 0.03, 0


def homelight(s):
    """Warm light in a niche."""
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)[..., None]
    return np.array([1.0, 0.60, 0.19]) * (1.0 - 0.72 * up) * (0.85 + 0.3 * noise(s.P, 0.5, 327))[..., None], 0.7, 0.0, 0.30 * (1 - 0.5 * up[..., 0]), 0


def burningglass(s):
    """The mirror of the Pharos: plates of polished gold that carry the fire, brightest in the middle."""
    near = smooth(1.0, 0.0, s.b / np.maximum(s.high, 0.01))[..., None]
    plate = np.maximum(np.abs(s.a / (s.wide / 12) % 1 - 0.5) > 0.475, np.abs(s.b / (s.high / 3) % 1 - 0.5) > 0.475)[..., None]
    colour = np.array([0.95, 0.54, 0.08]) * (1 - near) + np.array([1.0, 0.86, 0.38]) * near
    return colour * (1 - 0.26 * plate), 0.35, 0.1, (0.10 + 0.34 * near)[..., 0] * (1 - 0.5 * plate[..., 0]), 0


def crag(s):
    """Rock in layers, with grass where it is not too steep."""
    layer = noise(s.P * [0.35, 1.6, 0.35], 0.8, 331)
    rock = np.array([0.47, 0.44, 0.39]) * (0.66 + 0.62 * layer)[..., None]
    grass = np.array([0.235, 0.33, 0.12]) * (0.75 + 0.5 * noise(s.P, 0.5, 332))[..., None]
    share = (smooth(0.62, 0.80, s.N[1] + 0.25 * (noise(s.P, 0.7, 333) - 0.5)))[..., None]
    return rock * (1 - share) + grass * share, 0.95, 0.0, 0, 0.05 * layer


def shaft(s):
    """The wall of the tunnel: dark, with rings of warm light."""
    lit = smooth(0.17, 0.12, np.abs((s.P[..., 2] - 0.35) / 1.15 % 1 - 0.5))[..., None]
    return np.array([0.16, 0.145, 0.12]) * (1 - lit) + np.array([1.0, 0.66, 0.25]) * lit, 0.8, 0.0, 0.42 * lit[..., 0], 0


def plumage(s):
    """Feathers of a falcon: light, and dark at their tips."""
    return np.array([0.86, 0.79, 0.64]) * (0.90 + 0.16 * noise(s.P, 0.5, 334))[..., None], 0.6, 0.05, 0, 0


def quill(s):
    """The dark end of a feather."""
    return np.array([0.36, 0.30, 0.235]) * (0.90 + 0.2 * noise(s.P, 0.5, 335))[..., None], 0.6, 0.05, 0, 0


def plumagehead(s):
    """The back of the falcon: dark, its cheeks and its breast light."""
    dark = smooth(-0.15, 0.25, s.N[1])[..., None]
    return np.array([0.86, 0.80, 0.68]) * (1 - dark) + np.array([0.23, 0.205, 0.18]) * dark, 0.6, 0.05, 0, 0


def tunnelmouth(s):
    """What one sees in the tunnel: dark walls, one ring of lamps, and warm light at its end."""
    far = np.hypot(s.P[..., 0], s.P[..., 1] - 2.08)
    light = np.clip(smooth(1.15, 0.25, far) + 0.75 * smooth(0.09, 0.05, np.abs(far - 1.36)), 0, 1)[..., None]
    return np.array([0.10, 0.075, 0.05]) * (1 - light) + np.array([1.0, 0.64, 0.24]) * light, 0.9, 0.0, 0.02 + 0.42 * light[..., 0], 0


def amber(s):
    return np.broadcast_to(np.array([1.0, 0.60, 0.06]), s.P.shape), 0.2, 0.0, 0.7, 0


def ironplate(s):
    """Dark warm steel."""
    return so.steelwork(s, (0.185, 0.180, 0.172))


def coals(s):
    """A bowl full of coals: hot, orange, with dark lumps that one can still see from far away."""
    lump = smooth(0.40, 0.56, noise(s.P, 0.52, 307))[..., None]
    heart = smooth(0.56, 0.74, noise(s.P, 0.8, 308))[..., None]
    fire = np.array([0.98, 0.33, 0.04]) * (1 - heart) + np.array([1.0, 0.58, 0.10]) * heart
    return np.array([0.34, 0.075, 0.02]) * (1 - lump) + fire * lump, 0.9, 0.0, 0.22 + 0.40 * lump[..., 0], 0.03 * lump[..., 0]


def tonguefire(s):
    """A flame: yellow at its foot, orange at its tip."""
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)[..., None]
    return np.array([1.0, 0.72, 0.16]) * (1 - up) + np.array([1.0, 0.27, 0.04]) * up, 0.9, 0.0, 0.62, 0


_new = dict(storm=storm, spark=spark, stormpane=stormpane, copper=copper, brassy=brassy, yolk=yolk, ironplate=ironplate, coals=coals, tonguefire=tonguefire,
            coldlight=coldlight, icefall=icefall, snowfield=snowfield, redlacquer=redlacquer, goldleaf=goldleaf, redlamp=redlamp, slabs=slabs, limestone=limestone,
            claybrick=claybrick, cornice=cornice, turquoise=turquoise, homelight=homelight, burningglass=burningglass, crag=crag, plumage=plumage, shaft=shaft, quill=quill, plumagehead=plumagehead, tunnelmouth=tunnelmouth, amber=amber,
            **{name: _nose(colour) for name, colour in NOSES.items()})
for _name, _paint in _new.items():
    setattr(paints.Paint, _name, staticmethod(_paint))
paints.SOFT |= {"storm", "spark", "stormpane", "coals", "tonguefire", "coldlight", "icefall", "snowfield", "redlamp", "homelight", "burningglass", "crag", "amber", "shaft", "tunnelmouth", *NOSES}
paints.BARE |= dict(copper=0.5, brassy=0.45, ironplate=0.6, yolk=0.25)


# ---- Shapes ----

def horn(m, path, wide, thick, outer="team", inner="ironplate", far=(0, 2, 4)):
    """A bent horn in the plane x = 0 of the place. path: (z, y) of its back, from foot to tip. wide and thick: at each of these."""
    path = np.asarray(path, float)
    way = np.gradient(path, axis=0)
    out = np.stack([way[:, 1], -way[:, 0]], 1) / np.linalg.norm(way, axis=1)[:, None]
    back, belly = path, path - out * np.asarray(thick, float)[:, None]
    left, right = lambda p, share: [[-w * share, y, z] for (z, y), w in zip(p, wide)], lambda p, share: [[w * share, y, z] for (z, y), w in zip(p, wide)]
    grid = lambda *rows: np.array(rows).transpose(1, 0, 2)
    m.sheet(grid(left(back, 1), right(back, 1)), outer, crease=60, coarse=(far, range(2)))
    m.sheet(grid(right(back, 1), right(belly, 0.72), left(belly, 0.72), left(back, 1)), inner, crease=35, coarse=(far, range(4)))


def tongue(m, x, y, z, high, wide, lean=0.0, sides=7, name="tongue"):
    """A flame that licks upwards, bent a little."""
    with m.same(f"{name} {high} {wide}"):
        rows = [[[x + np.sin(t) * wide * r + b * high, y + h * high, z + np.cos(t) * wide * r + lean * h * high] for t in np.linspace(0, TURN, sides, endpoint=False)] for h, r, b in ((0, 0.75, 0), (0.28, 1.0, 0.03), (0.62, 0.55, 0.10), (1.0, 0.02, 0.02))]
        m.sheet(rows, "tonguefire", True, 80)


def trunk(m, rows, roof="team", side="ironplate", belly=None, crease=30, coarse=None):
    """A body along z with a roof bent at both edges. rows: (z, half its width, bottom, top, cut of its upper edges)."""
    line = [[(-w, y0 + (y1 - y0) * 0.45, z), (-w, y1 - c, z), (-w + c, y1, z), (w - c, y1, z), (w, y1 - c, z), (w, y0 + (y1 - y0) * 0.45, z)] for z, w, y0, y1, c in rows][::-1]
    keep = coarse or range(len(rows))
    m.sheet([r[1:5] for r in line], roof, crease=crease, coarse=(keep, range(4)))
    m.sheet([[r[4], (w, y0 + c * 0.6, z), (w - c * 0.6, y0, z), (-w + c * 0.6, y0, z), (-w, y0 + c * 0.6, z), r[1]] for r, (z, w, y0, y1, c) in zip(line, rows[::-1])], side, crease=crease, coarse=(keep, range(6)))
    z, w, y0, y1, c = rows[0]
    m.face([(w, y0 + c * 0.6, z), (w - c * 0.6, y0, z), (-w + c * 0.6, y0, z), (-w, y0 + c * 0.6, z), (-w, y1 - c, z), (-w + c, y1, z), (w - c, y1, z), (w, y1 - c, z)], belly or side)


# ---- The Soviet Union ----

def storm_coil():
    """A claw of five horns holds a ball of lightning over a coil of five fat turns. The ball turns, and its bolts lick at the horns."""
    m = Forge(1024, 401)
    m.slab(block(3.92, 3.92, 1.55), 0, 0.5, "rawcast", "granite", inset=0.015, bevel=0.06)
    around(m, [(3.25, 0.45), (3.2, 0.95), (3.05, 1.0)], "steelwork")
    around(m, [(3.0, 0.95), (2.8, 3.0)], "brick")
    around(m, [(2.85, 2.9), (3.45, 3.15), (3.45, 3.5)], ["steelwork", "steelwork"], bevel=0.04)
    around(m, [(3.45, 3.5), (2.2, 4.15)], ["team"], "ironplate")
    for k in range(8):
        t = (k + 0.5) * TURN / 8
        m.place(3.32 * np.sin(t), 0, 3.32 * np.cos(t), t)
        with m.only(0, 2), m.same("rib"):
            m.box([0, 1.85, -0.08], [0.62, 2.75, 0.75], "rawcast", taper=(0.85, 0.75), shift=(0, -0.1), bevel=0.06)
        t = k * TURN / 8
        m.place(3.06 * np.sin(t), 0, 3.06 * np.cos(t), t, -0.08)
        so.window(m, 0, 1.3, 0.95, 1.5, "stormpane")
    m.place()
    # The coil. Its turns are so thick that one can count them from far above.
    turns = 5
    m.lathe([0, 0, 0], [(1.86, 4.1), (1.05, 8.4)], "blackwork", 12)
    far = []
    for n in range(turns):
        r, y, q = 2.12 - 0.19 * n, 4.58 + 0.79 * n, 0.44 - 0.02 * n
        ring = [(r + q * np.cos(t), y + q * np.sin(t)) for t in np.linspace(-1.6, 1.6, 5)]
        with m.only(0, 2), m.same(f"turn {n}"):
            m.lathe([0, 0, 0], ring, "copper", 28)
        far += [(r - 0.1, y - q), (r + q, y), (r - 0.1, y + q)] if n == 0 else [(r + q, y), (r - 0.1, y + q)]
    with m.only(3):
        m.lathe([0, 0, 0], far, "copper", 10)
    # The collar that carries the claw.
    m.lathe([0, 0, 0], [(1.2, 8.05), (1.95, 8.2), (2.0, 8.75), (1.6, 8.95), (0.9, 8.95)], "ironplate", 15)
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(1.99, 8.36), (2.12, 8.40), (2.12, 8.60), (1.99, 8.64)], "brassy", 20)
    path = [(1.55, 8.35), (2.75, 8.62), (3.52, 9.45), (3.55, 10.55), (2.95, 11.55), (1.95, 12.35)]
    for k in range(5):
        m.place(0, 0, 0, (k + 0.5) * TURN / 5)
        with m.same("horn"):
            horn(m, path, [0.66, 0.78, 0.66, 0.50, 0.33, 0.08], [0.35, 0.72, 0.74, 0.62, 0.44, 0.10], far=(0, 1, 2, 3, 5))
        with m.only(0, 1), m.same("horn joint"):
            m.box([0, 8.62, 1.95], [1.45, 0.42, 0.55], "brassy", bevel=0.06)
    # The ball and its bolts.
    m.part = 3
    m.place()
    ball(m, 0, 10.45, 0, 1.62, "storm", "storm")
    for k in range(5):
        m.place(0, 10.3 + 0.35 * np.sin(k * 2.4), 0, (k + 0.3 * np.sin(k * 5)) * TURN / 5)
        m.hose([[0, 0, 1.45], [0.28, 0.22, 1.85], [-0.18, 0.02, 2.12], [0.12, 0.30, 2.62]], 0.10, "spark", 4)
    m.place()
    m.part = 0
    return m


def great_shell(m, x, y, z):
    """A shell taller than a man, on its foot."""
    with m.same("great shell"):
        spun(m, [x, y, z], [(0.68, 0), (0.68, 0.98), (0.68, 1.22), (0.62, 1.42), (0.43, 1.86), (0.18, 2.22), (0.02, 2.28)], ["brassy", "ironplate", "yolk", "yolk", "yolk", "yolk"], 12, (0, 2, 6), 5)


def siege_mortar():
    """A mortar as fat as a house in a ring of ten great shells, like the drum of a revolver. Fire glows deep in its mouth."""
    m = Forge(1024, 402)
    m.slab(block(4.95, 4.95, 1.75), 0, 0.5, "rawcast", "granite", inset=0.012, bevel=0.06)
    m.lathe([0, 0, 0], [(4.72, 0.45), (4.62, 1.35), (4.50, 1.45), (3.45, 1.45), (3.32, 1.35), (3.30, 0.30)], ["rawcast", "rawcast", "team", "ironplate", "blackwork"], 24)
    for k in range(10):
        t = (k + 0.5) * TURN / 10
        great_shell(m, 3.98 * np.sin(t), 1.42, 3.98 * np.cos(t))
        m.place(0, 0, 0, k * TURN / 10)
        with m.only(0, 1), m.same("post"):
            m.box([0, 1.75, 4.0], [0.55, 0.7, 0.95], "ironplate", taper=(0.7, 0.8), bevel=0.05)
    m.place()
    # The turntable with its two cheeks.
    m.part = 1
    m.lathe([0, 0, 0], [(3.24, 0.35), (3.24, 0.75), (3.10, 0.85), (0.2, 0.85)], ["ironplate", "ironplate", "tin"], 24)
    plate = [(-2.35, 0.8), (1.75, 0.8), (1.55, 1.4), (0.75, 3.35), (0.15, 3.75), (-0.75, 3.75), (-1.35, 3.3), (-2.45, 1.4)]
    for side in m.both("cheek"):
        a, b = [[1.78, y, z] for z, y in plate], [[2.45, y, z] for z, y in plate]
        n = len(plate)
        m.solid([a, b[::-1]] + [[a[(k + 1) % n], a[k], b[k], b[(k + 1) % n]] for k in range(n)], ["ironplate", "ironplate"] + ["team"] * n, 0.07)
        with m.only(0, 2):
            m.tube([2.40, 2.65, -0.30], [2.66, 2.65, -0.30], 0.68, "brassy", 12, bevel=0.04)
            m.tube([2.60, 2.65, -0.30], [2.74, 2.65, -0.30], 0.32, "ironplate", 8)
    with m.only(0, 2):
        m.box([0, 1.15, -2.0], [3.6, 0.7, 0.7], "ironplate", bevel=0.05)
    # The barrel.
    m.part = 2
    m.place(0, 2.65, -0.30, 0, 0.50)
    body = [(0.5, -1.62), (1.25, -1.42), (1.66, -0.85), (1.70, 0.35), (1.46, 0.85), (1.42, 2.35), (1.90, 2.72), (1.96, 3.92), (1.86, 4.05)]
    spun(m, [0, 0, 0], body, ["ironplate"] * 6 + ["team", "team"], 20, (0, 2, 4, 5, 6, 8), 12)
    m.lathe([0, 0, 0], [(1.86, 4.05), (1.40, 4.05)], "team", 20)
    m.lathe([0, 0, 0], [(1.40, 4.05), (1.26, 3.85), (1.26, 1.9)], "sootblack", 16)
    m.lathe([0, 0, 0], [(1.27, 1.95), (0.02, -0.40)], "coals", 14)
    with m.only(0, 2):
        for y, r in ((1.12, 1.45), (1.98, 1.43)):
            m.lathe([0, y, 0], [(r - 0.02, -0.16), (r + 0.15, -0.12), (r + 0.15, 0.12), (r - 0.02, 0.16)], "brassy", 20)
        m.lathe([0, 3.32, 0], [(1.90, -0.13), (2.03, -0.09), (2.03, 0.09), (1.90, 0.13)], "brassy", 20)
    for x in (-1, 1):
        for z in (-0.95, 0.95):
            with m.only(0, 2), m.same("recoil"):
                m.tube([x * 1.32, 0.3, z * 1.1], [x * 1.32, 2.1, z * 1.1], 0.26, "ironplate", 8)
    m.place()
    m.part = 0
    return m


def fire_gate():
    """Two great bowls of fire on towers of brick, and between them a wide mouth of iron that turns and spits flames."""
    m = Forge(1024, 403)
    m.slab(block(3.95, 1.95, 0.5), 0, 0.3, "rawcast", "granite", inset=0.01, bevel=0.05)
    for x in (-2.48, 2.48):
        m.place(x, 0, 0, TURN / 16)
        with m.same("tower"):
            m.lathe([0, 0.25, 0], [(1.45, 0), (1.42, 0.45), (1.30, 0.55), (1.12, 2.15)], ["steelwork", "steelwork", "brick"], 8, smooth=False)
        m.place(x, 0, 0)
        with m.same("bowl"):
            spun(m, [0, 0, 0], [(1.02, 2.3), (1.10, 2.6), (1.40, 3.08), (1.46, 3.14), (1.46, 3.52), (1.20, 3.52), (1.12, 3.30)], ["ironplate", "ironplate", "team", "team", "team", "ironplate"], 16, (0, 2, 4, 5), 10)
            m.lathe([0, 0, 0], [(1.20, 3.44), (0.02, 1.25)], "coals", 12)
        for k, (r, high, wide) in enumerate(((0.0, 1.45, 0.42), (0.62, 0.95, 0.30), (0.66, 1.10, 0.32), (0.60, 0.80, 0.28), (0.64, 1.0, 0.30))):
            t = k * TURN / 4 + 0.5
            with m.only(0, 3 if k < 4 else 2):
                tongue(m, r * np.sin(t), 3.38, r * np.cos(t), high, wide, name=f"tongue {k}")
        with m.only(0, 2), m.same("stoke hole"):
            so.prism(m, [(a, 0.75 + b) for a, b in so.arch(1.15, 1.25)], 0.9, 1.38, "ironplate", bevel=0.04)
            m.face([[a, 0.9 + b, 1.395] for a, b in so.arch(0.78, 0.92)], "coals")
    m.place()
    # The bridge between them, with a grate that stops everybody.
    m.box([0, 2.95, 0], [3.1, 0.95, 1.7], "ironplate", "ironplate", bottom=True, bevel=0.06)
    with m.only(0, 2):
        for z in (-0.88, 0.88):
            m.box([0, 2.98, z], [2.5, 0.42, 0.12], "caution", bevel=0.02)
    for x in np.linspace(-1.05, 1.05, 4):
        with m.same("spike"):
            m.box([x, 1.35, 0], [0.30, 2.3, 0.34], "ironplate", bevel=0.04)
    with m.only(0, 2):
        m.box([0, 1.55, 0], [2.7, 0.26, 0.26], "ironplate", bottom=True, bevel=0.03)
    # The mouth.
    m.part = 1
    m.lathe([0, 3.42, -0.1], [(1.08, 0), (1.08, 0.24), (0.9, 0.30)], "brassy", 14, cap="ironplate")
    trunk(m, [(-1.55, 0.62, 3.80, 4.62, 0.22), (-1.05, 0.88, 3.68, 4.98, 0.30), (0.45, 0.92, 3.68, 4.98, 0.30), (1.30, 0.66, 3.86, 4.68, 0.22), (2.48, 1.30, 3.60, 4.90, 0.24)], coarse=(0, 1, 3, 4))
    frame = lambda w, h, z: [(-w, 4.25 - h, z), (w, 4.25 - h, z), (w, 4.25 + h, z), (-w, 4.25 + h, z)]
    m.sheet([frame(1.30, 0.65, 2.46), frame(1.36, 0.71, 2.50), frame(1.36, 0.71, 2.64), frame(1.12, 0.48, 2.64)], "brassy", True, 20)
    m.sheet([frame(1.12, 0.48, 2.64), frame(0.70, 0.06, 2.34)], "coals", True, 20)
    m.face(frame(0.70, 0.06, 2.34), "tonguefire")
    with m.only(0, 2):
        for x in (-0.84, -0.28, 0.28, 0.84):
            for s in (-1, 1):
                with m.same(f"fang {s}"):
                    m.solid([[(x - 0.14, 4.25 + s * 0.50, 2.66), (x, 4.25 + s * 0.16, 2.60), (x + 0.14, 4.25 + s * 0.50, 2.66)][::s], [(x - 0.14, 4.25 + s * 0.50, 2.50), (x, 4.25 + s * 0.16, 2.60), (x - 0.14, 4.25 + s * 0.50, 2.66)][::s],
                             [(x + 0.14, 4.25 + s * 0.50, 2.66), (x, 4.25 + s * 0.16, 2.60), (x + 0.14, 4.25 + s * 0.50, 2.50)][::s]], "brassy")
        for x in (-0.42, 0.42):
            with m.same("chimney"):
                m.lathe([x, 4.9, -1.0], [(0.20, 0), (0.17, 0.12), (0.17, 0.20), (0.10, 0.20)], "ironplate", 8, cap="coals")
    m.part = 0
    return m


# ---- Russia ----

def icicle(m, x, y, z, long, radius, sides=6, lean=0.0, angle=0.0):
    """Ice that hangs down."""
    m.place(x, y, z, angle, lean)
    m.lathe([0, 0, 0], [(0.02, -long), (radius * 0.42, -long * 0.62), (radius * 0.85, -long * 0.20), (radius, 0)], "icefall", sides)
    m.place()


def winter_tower():
    """A snow cannon with a wide mouth full of cold light and a mane of ice, on a tower from which a waterfall of ice hangs."""
    m = Forge(1024, 404)
    m.slab(block(3.95, 3.95, 1.4), 0, 0.5, "rawcast", "snowfield", inset=0.015, bevel=0.06)
    m.lathe([0, 0, 0], [(3.0, 0.5), (2.75, 0.95), (2.05, 1.1), (1.95, 1.5), (1.95, 6.2)], ["snowfield", "snowfield", "ironplate", "ironplate"], 14)
    with m.only(0, 2):
        for y in (2.4, 4.0):
            m.lathe([0, y, 0], [(1.94, -0.22), (2.1, -0.18), (2.1, 0.18), (1.94, 0.22)], "team", 16)
    # The frozen waterfall.
    for n in range(12):
        t = (n + 0.5) * TURN / 12
        long, r = (5.0, 3.6, 5.5, 4.2)[n % 4], (0.80, 0.70, 0.86, 0.74)[n % 4]
        with m.same(f"ice {n % 4}"):
            icicle(m, 2.48 * np.sin(t), 6.45, 2.48 * np.cos(t), long, r, 6)
    for n in range(8):
        t = n * TURN / 8 + 0.2
        with m.same(f"foot of ice {n % 2}"):
            m.place(2.95 * np.sin(t), 0.45, 2.95 * np.cos(t), t, 0.22)
            m.lathe([0, 0, 0], [(0.50, 0), (0.36, 0.75 + 0.4 * (n % 2)), (0.02, 1.7 + 0.8 * (n % 2))], "icefall", 5)
    m.place()
    m.lathe([0, 0, 0], [(2.0, 6.05), (3.15, 6.25), (3.22, 6.72), (3.05, 6.88), (2.55, 6.90), (0.5, 6.95)], ["ironplate", "team", "team", "team", "snowfield"], 18)
    # The cannon.
    m.part = 1
    m.lathe([0, 6.86, 0], [(1.55, 0), (1.55, 0.35), (1.35, 0.42)], "ironplate", 14, cap="ironplate")
    for side in m.both("fork"):
        plate = [(-0.95, 7.1), (0.95, 7.1), (0.55, 9.15), (0.2, 9.5), (-0.3, 9.5), (-0.6, 9.15)]
        a, b = [[1.52, y, z] for z, y in plate], [[1.95, y, z] for z, y in plate]
        m.solid([a, b[::-1]] + [[a[(k + 1) % 6], a[k], b[k], b[(k + 1) % 6]] for k in range(6)], "ironplate", 0.05)
        with m.only(0, 2):
            m.tube([1.90, 9.0, -0.05], [2.08, 9.0, -0.05], 0.34, "brassy", 10)
    m.place(0, 9.02, 0, 0, TURN / 4 - 0.12)
    spun(m, [0, 0, 0], [(0.45, -2.35), (1.10, -2.15), (1.46, -1.55), (1.50, -1.3), (1.50, 0.75), (1.50, 0.95), (1.60, 1.25), (1.92, 2.45), (1.92, 2.70), (1.72, 2.70)], ["ironplate", "team", "team", "team", "ironplate", "ironplate", "team", "team", "snowfield"], 18, (0, 2, 4, 5, 7, 9), 12)
    m.lathe([0, 0, 0], [(0.02, -2.52), (0.26, -2.48), (0.47, -2.33)], "ironplate", 18)    # it is closed behind
    m.lathe([0, 0, 0], [(1.72, 2.70), (1.15, 1.75), (0.62, 1.2)], "coldlight", 18)
    m.lathe([0, 0, 0], [(0.62, 1.2), (0.5, 1.75), (0.02, 2.25)], "ironplate", 10)
    with m.only(0, 2):
        for y in (-1.42, -0.45, 0.52):
            m.lathe([0, y, 0], [(1.48, -0.11), (1.64, -0.08), (1.64, 0.08), (1.48, 0.11)], "ironplate", 18)
    # The mane: spikes of ice that the wind has blown back.
    for n in range(11):
        t = (n - 5) * TURN / 13
        up = np.cos(t)      # those above lie flatter, so that the tower does not get higher
        out = 2.95 - 1.05 * max(0, up) ** 1.5 + 0.25 * (n % 2)
        root, tip = np.array([np.sin(t) * 1.45, 1.75, -np.cos(t) * 1.45]), np.array([np.sin(t) * out, -0.15 - 0.85 * max(0, up) - 0.3 * (n % 2), -np.cos(t) * out])
        m.tube(root, tip, 0.44, "icefall", 5, thin=0.02, ends=False)
    m.place()
    m.part = 0
    return m


# ---- China ----

def rocket(m, r0, r1, radius, nose, body="redlacquer"):
    """A fat rocket that lies along y of the place."""
    h = r1 - r0
    with m.same(f"rocket {h:.2f} {nose}"):
        spun(m, [0, 0, 0], [(radius * 0.7, r0), (radius, r0 + 0.12), (radius, r1 - 0.92), (radius * 1.12, r1 - 0.90), (radius * 1.12, r1 - 0.72), (radius * 1.22, r1 - 0.70), (radius * 0.80, r1 - 0.30), (0.02, r1)], [body, body, "goldleaf", "goldleaf", nose, nose, nose], 9, (1, 2, 5, 7), 5)


def fan_of(m, z, spread, inner, web, lean, shift=0.0):
    """An open fan of folded cloth, seen from both sides, with a rim of gold."""
    fine = np.linspace(-spread, spread, 21)
    m.place(0, 1.55, z, 0, -lean)
    for back in (0, 1):
        rows = [[[np.sin(a) * r, np.cos(a) * r, (0.08 if k % 2 else -0.02) * r / web - 0.14 * back] for k, a in enumerate(fine)] for r in (inner, web)]
        m.sheet(rows[::-1] if back else rows, "team", crease=8, coarse=(range(2), range(len(fine))))
    with m.only(0, 1):
        m.hose([[np.sin(a) * web, np.cos(a) * web, 0.0] for a in np.linspace(-spread, spread, 11)], 0.13, "goldleaf", 5)
        for a in np.linspace(-spread, spread, 7):
            m.tube([np.sin(a) * 0.3, np.cos(a) * 0.3, 0.05], [np.sin(a) * web, np.cos(a) * web, 0.12], 0.075, "goldleaf", 4, ends=False)
    m.place()


def rockets_of(m, z, angles, tail, reach, radius, lean, first):
    for k, a in enumerate(angles):
        m.place(0, 1.55, z, 0, -lean)
        c, s = np.cos(-a), np.sin(-a)
        m.way = m.way @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
        rocket(m, tail, reach, radius, f"nose{(k * 2 + first) % 5}")
    m.place()


def upturned(m, x, y, z, wide, deep, high, material="team"):
    """A roof with a ridge, its eaves bent and its corners turned up."""
    w, q = wide / 2, deep / 2
    for s in (1, -1):
        rows = []
        for share, up in ((0.0, 1.0), (0.35, 0.52), (0.72, 0.17), (1.0, 0.0)):
            rows.append([[x + a * w * 0.97, y + high * up + 0.40 * share ** 2 * abs(a) ** 3, z + s * q * share] for a in (-1, -0.75, 0, 0.75, 1)])
        m.sheet(rows[::-1] if s > 0 else [r[::-1] for r in rows[::-1]], material, crease=50, coarse=((0, 1, 2, 3), (0, 1, 2, 3, 4)))
        m.sheet([[[p[0], p[1] - 0.16, p[2]] for p in rows[-1]], rows[-1]] if s > 0 else [[[p[0], p[1] - 0.16, p[2]] for p in rows[-1]][::-1], rows[-1][::-1]], "goldleaf", crease=50, coarse=(range(2), range(5)))
    for s in (-1, 1):
        ends = [[x + s * w * 0.97, y + high * u + 0.40 * t ** 2, z + k * q * t] for k in (1, -1) for t, u in (((1.0, 0.0), (0.72, 0.17), (0.35, 0.52), (0.0, 1.0)) if k == 1 else ((0.35, 0.52), (0.72, 0.17), (1.0, 0.0)))]
        m.face((ends if s > 0 else ends[::-1]), "redlacquer")
    m.box([x, y + high + 0.04, z], [wide * 0.90, 0.20, 0.24], "goldleaf", bevel=0.04)


def firework_battery():
    """An open fan of sixteen fat rockets, as many as it fires, on a stage of red lacquer between lanterns."""
    m = Forge(1024, 405)
    m.slab(block(3.95, 3.95, 0.7), 0, 0.42, "slabs", "slabs", bevel=0.05)
    m.slab(block(3.62, 3.62, 0.65), 0.42, 0.85, "slabs", "slabs", bevel=0.05)
    m.lathe([0, 0.83, 0.45], [(2.9, 0), (2.9, 0.14), (2.75, 0.17), (1.6, 0.18)], ["goldleaf", "goldleaf", "team"], 20)
    for x, z in ((-3.12, 3.12), (3.12, 3.12), (-3.12, -1.75), (3.12, -1.75)):
        with m.same("lantern post"):
            with m.only(0, 2):
                m.box([x, 1.15, z], [0.42, 0.7, 0.42], "redlacquer", bevel=0.04)
            m.lathe([x, 1.45, z], [(0.18, 0), (0.46, 0.20), (0.50, 0.42), (0.40, 0.66), (0.16, 0.80)], "redlamp", 10, cap="goldleaf")
    # The house of the crew behind.
    m.box([0, 1.4, -3.02], [4.9, 1.3, 0.95], "redlacquer", bevel=0.04)
    for z, s in ((-2.54, 1), (-3.50, -1)):
        for x in (-1.55, 0, 1.55):
            with m.only(0, 2), m.same(f"window {s}"):
                q = [[x - 0.52 * s, 1.05, z], [x + 0.52 * s, 1.05, z], [x + 0.52 * s, 1.8, z], [x - 0.52 * s, 1.8, z]]
                m.face([[a, b, c + 0.03 * s] for a, b, c in q], "homelight")
    upturned(m, 0, 2.02, -3.05, 6.6, 1.75, 0.85)
    # The fan.
    m.part = 1
    m.lathe([0, 0.85, 0.45], [(1.7, 0.10), (1.7, 0.42), (1.5, 0.50)], ["goldleaf", "redlacquer"], 16, cap="redlacquer")
    for side in m.both("cheek"):
        m.box([0.62, 1.45, 0.65], [0.26, 0.9, 1.9], "redlacquer", taper=(1, 0.55), bevel=0.05)
    m.tube([0, 1.55, -0.10], [0, 1.55, 1.42], 0.40, "goldleaf", 12, bevel=0.05)
    lean, step = 0.92, 2.28 / 15    # far back, so that the fan is broad from above in whatever direction it turns
    rockets_of(m, -0.32, np.arange(8) * 2 * step - 1.14, 0.9, 3.72, 0.29, lean, 0)
    rockets_of(m, 0.42, np.arange(8) * 2 * step - 1.14 + step, 0.9, 3.60, 0.29, lean, 1)
    fan_of(m, 1.17, 1.24, 0.40, 2.52, lean)
    m.part = 0
    return m


# ---- Egypt ----

def storey(m, x0, x1, y0, y1, material, sides=4, bevel=0.0, cap=None):
    """A storey with 4 or 8 sides. x0 and x1: from the middle to a wall, below and above."""
    around(m, [(x0, y0), (x1, y1)], material, cap, sides, bevel)


def niche(m, wide, high, y, z, pane="homelight", frame="cornice", deep=0.14):
    """An opening with a round top on a wall that looks to z of the place."""
    so.prism(m, [(a, y - 0.10 + b) for a, b in so.arch(wide + 0.30, high + 0.24)], z - 0.06, z + deep, frame, bevel=0.03)
    m.face([[a, y + b, z + deep + 0.012] for a, b in so.arch(wide, high)], pane)


def pharos():
    """A lighthouse in three steps. On its flower of stone turns a burning mirror as wide as the tower, with a fire in its focus."""
    m = Forge(1024, 406)
    storey(m, 4.95, 4.80, 0, 0.6, "limestone", bevel=0.06, cap="cornice")
    storey(m, 4.35, 4.22, 0.6, 1.2, "limestone", bevel=0.06, cap="team")
    storey(m, 3.65, 3.02, 1.2, 7.0, "limestone")
    around(m, [(3.00, 6.8), (3.12, 7.0), (3.55, 7.45), (3.55, 8.05), (3.20, 8.05), (3.20, 7.72)], ["turquoise", "cornice", "team", "cornice", "cornice"], "team", 4, 0.04)
    for n in range(4):
        m.place(0, 0, 0, n * TURN / 4, -0.108)
        for x in (-1.45, 0, 1.45):
            if n or x:
                with m.only(0, 2), m.same("slit"):
                    m.at = m.way @ np.array([x, 0, 0])
                    niche(m, 0.62, 2.7, 2.9, 3.70)
        m.place(0, 0, 0, (n + 0.5) * TURN / 4)
        with m.same("corner"):
            m.box([0, 8.1, 4.62], [0.85, 0.75, 0.85], "cornice", taper=(0.8, 0.8), bevel=0.05)
            m.lathe([0, 8.45, 4.62], [(0.34, 0), (0.02, 0.85)], "tonguefire", 6)
    m.place()
    storey(m, 2.45, 2.0, 7.7, 11.3, "limestone", 8)
    around(m, [(1.98, 11.1), (2.06, 11.3), (2.42, 11.7), (2.42, 12.15), (2.15, 12.15), (2.15, 11.9)], ["turquoise", "cornice", "team", "cornice", "cornice"], "team", 8, 0.04)
    for n in range(8):
        m.place(0, 0, 0, n * TURN / 8, -0.124)
        with m.only(0, 2), m.same("tall slit"):
            niche(m, 0.55, 1.7, 8.65, 3.40)
    # The gate.
    m.place()
    m.box([0, 2.35, 3.55], [2.2, 2.5, 0.8], "cornice", taper=(0.86, 0.8), bevel=0.05)
    m.box([0, 3.72, 3.52], [2.35, 0.36, 1.1], "team", bottom=True, bevel=0.04)
    with m.only(0, 2):
        so.prism(m, [(a, 1.2 + b) for a, b in so.arch(1.05, 1.85)], 3.8, 3.99, "homelight")
        m.box([0, 0.62, 4.62], [1.9, 1.1, 0.62], "cornice", taper=(1, 0.3), shift=(0, -0.18), bevel=0.04)
    # The flower that carries the mirror.
    spun(m, [0, 0, 0], [(1.30, 11.9), (1.22, 12.4), (1.35, 12.75), (1.95, 13.25), (2.30, 13.42), (2.20, 13.56)], ["limestone", "limestone", "turquoise", "goldleaf", "goldleaf"], 16, (0, 2, 4, 5), 10)
    m.disc([0, 13.55, 0], UP, 2.2, "cornice", 16)
    # The mirror. It looks up a little, so that one sees its fire from above.
    m.part = 1
    m.lathe([0, 13.5, 0], [(1.25, 0.05), (1.25, 0.32), (1.1, 0.38)], "ironplate", 14, cap="ironplate")
    centre, tilt, size, deep = [0, 16.45, -0.35], TURN / 4 - 0.52, 2.72, 0.95
    m.place(*centre, 0, tilt)
    share = (1.0, 0.72, 0.42, 0.0)
    m.lathe([0, 0, 0], [(max(size * t, 0.01), deep * t * t - 0.55) for t in share], "burningglass", 20)
    m.lathe([0, 0, 0], [(max((size + 0.02) * t, 0.01), deep * t * t - 0.72) for t in share[::-1]], "team", 20)
    m.lathe([0, 0, 0], [(size - 0.10, deep - 0.55), (size - 0.06, deep - 0.38), (size + 0.16, deep - 0.38), (size + 0.16, deep - 0.74), (size - 0.02, deep - 0.76)], "goldleaf", 20)
    with m.only(0, 2):
        for k in range(3):
            t = (k + 0.5) * TURN / 3
            m.tube([np.sin(t) * 1.9, -0.1, np.cos(t) * 1.9], [np.sin(t) * 0.35, 1.05, np.cos(t) * 0.35], 0.09, "goldleaf", 5, ends=False)
    m.lathe([0, 0, 0], [(0.12, 0.72), (0.46, 0.95), (0.52, 1.22), (0.40, 1.22)], "goldleaf", 10, cap="tonguefire")
    m.place()
    focus = np.array(centre) + [0, np.cos(tilt) * 1.15, np.sin(tilt) * 1.15]
    tongue(m, focus[0], focus[1], focus[2], 1.15, 0.40, sides=8)
    for side in m.both("arm"):
        m.sheet([[[1.05, 13.8, -0.5], [1.05, 13.8, 0.35]], [[2.30, 14.6, -0.55], [2.30, 14.6, 0.2]], [[2.98, 16.2, -0.6], [2.98, 16.2, -0.1]]], "goldleaf", crease=60, coarse=(range(3), range(2)))
        m.sheet([[[0.85, 14.1, 0.35], [0.85, 14.1, -0.5]], [[2.02, 14.85, 0.2], [2.02, 14.85, -0.55]], [[2.80, 16.4, -0.1], [2.80, 16.4, -0.6]]], "goldleaf", crease=60, coarse=(range(3), range(2)))
        m.sheet([[[1.05, 13.8, 0.35], [0.85, 14.1, 0.35]], [[2.30, 14.6, 0.2], [2.02, 14.85, 0.2]], [[2.98, 16.2, -0.1], [2.80, 16.4, -0.1]]], "goldleaf", crease=60, coarse=(range(3), range(2)))
        m.sheet([[[0.85, 14.1, -0.5], [1.05, 13.8, -0.5]], [[2.02, 14.85, -0.55], [2.30, 14.6, -0.55]], [[2.80, 16.4, -0.6], [2.98, 16.2, -0.6]]], "goldleaf", crease=60, coarse=(range(3), range(2)))
    m.part = 0
    return m


# ---- North Korea ----

def cliff(m, half_x, half_z, open_, steps, count=30, seed=341):
    """A mountain in steps of broken rock, open in front. steps: (share of the way out, height)."""
    angles = np.linspace(open_, TURN - open_, count + 1)
    grid = []
    for n, (share, y) in enumerate(steps):
        row = []
        for k, a in enumerate(angles):
            s, c = np.sin(a), np.cos(a)
            foot = (abs(s / half_x) ** 3.4 + abs(c / half_z) ** 3.4) ** (-1 / 3.4)
            level = n // 2
            rough = noise(np.array([[k // 2 * 1.7 + level * 9.1, level * 3.3, (k % 2) * 0.4]]), 1.0, seed, 1)[0] - 0.5
            far = foot * min(1.0, share * (1 - (0.16 * (rough + 0.45)) * (n > 0)))
            row.append([s * far, y + (0.55 * rough if 0 < n < len(steps) - 1 else 0), c * far])
        grid.append(row)
    with m.whole():
        m.sheet(grid, "crag", False, 14, coarse=(range(len(steps)), range(0, count + 1, 2)))


def pine(m, x, y, z, high):
    m.place(x, y, z, x * 2.3)
    with m.same(f"pine {high}"):
        spun(m, [0, 0, 0], [(0.12 * high, 0), (0.30 * high, 0.10 * high), (0.13 * high, 0.45 * high), (0.23 * high, 0.45 * high), (0.10 * high, 0.75 * high), (0.16 * high, 0.75 * high), (0.01, 1.05 * high)], "needles", 7, (1, 6), 5)
    m.place()


def needles(s):
    return np.array([0.13, 0.27, 0.15]) * (0.65 + 0.7 * noise(s.P, 0.35, 342))[..., None], 0.95, 0.0, 0, 0


paints.Paint.needles = staticmethod(needles)
paints.SOFT |= {"needles"}


def tunnel_gun():
    """A round door like that of a vault stands open in a mountain, and light falls out of the tunnel. On top turns a low dome of armour with a thick gun."""
    m = Forge(1024, 407)
    cliff(m, 5.78, 4.75, 0.46, [(1.0, 0), (0.97, 1.7), (0.80, 1.95), (0.76, 3.3), (0.58, 3.55), (0.54, 4.45), (0.28, 4.7), (0.02, 4.7)])
    # The front of concrete, and the round mouth in it.
    m.solid([[[-2.95, 0, 4.05], [2.95, 0, 4.05], [2.6, 4.72, 3.75], [-2.6, 4.72, 3.75]], [[2.95, 0, 4.05], [3.25, 0, 1.6], [2.8, 4.72, 1.6], [2.6, 4.72, 3.75]], [[-3.25, 0, 1.6], [-2.95, 0, 4.05], [-2.6, 4.72, 3.75], [-2.8, 4.72, 1.6]],
             [[-2.6, 4.72, 3.75], [2.6, 4.72, 3.75], [2.8, 4.72, 1.6], [-2.8, 4.72, 1.6]]], "rawcast", 0.08)
    m.place(0, 2.08, 4.62, 0, TURN / 4)
    m.lathe([0, 0, 0], [(2.42, -0.85), (2.42, -0.08), (2.34, 0), (1.80, 0), (1.74, -0.08)], ["rawcast", "team", "team", "ironplate"], 22)
    with m.whole():
        m.lathe([0, 0, 0], [(1.74, -0.06), (1.74, -0.50)], "shaft", 18)
    m.place()
    with m.whole():      # the tunnel is only painted on a hollow in front of the wall
        m.place(0, 2.08, 4.12, 0, TURN / 4)
        m.lathe([0, 0, 0], [(1.75, 0.02), (0.02, 0.0)], "tunnelmouth", 18)
        m.place()
    with m.only(0, 2):
        for t in np.arange(12) * TURN / 12 + 0.26:
            with m.same("stud"):
                m.tube([2.08 * np.sin(t), 2.08 + 2.08 * np.cos(t), 4.58], [2.08 * np.sin(t), 2.08 + 2.08 * np.cos(t), 4.72], 0.13, "brassy", 6)
    m.box([0, 0.16, 4.72], [2.9, 0.34, 0.5], "caution", "caution", bevel=0.04)
    # The door.
    m.place(4.08, 1.86, 4.42, 0.10, TURN / 4)
    spun(m, [0, 0, 0], [(1.62, -0.30), (1.70, -0.26), (1.70, 0.20), (1.60, 0.26), (1.30, 0.26), (1.22, 0.36), (0.02, 0.40)], ["ironplate", "ironplate", "ironplate", "ironplate", "team", "team"], 20, (0, 2, 3, 5, 6), 12)
    with m.whole():
        m.lathe([0, 0, 0], [(0.02, -0.30), (1.62, -0.30)], "ironplate", 14)      # its back
    with m.only(0, 2):
        m.hose([[0.62 * np.sin(t), 0.62, 0.62 * np.cos(t)] for t in np.linspace(0, TURN, 11)], 0.10, "brassy", 5)
        for t in np.arange(3) * TURN / 3:
            m.tube([0, 0.5, 0], [0.62 * np.sin(t), 0.62, 0.62 * np.cos(t)], 0.08, "brassy", 5)
        for t in np.arange(8) * TURN / 8 + 0.2:
            with m.same("lock"):
                m.tube([1.45 * np.sin(t), 0.2, 1.45 * np.cos(t)], [1.45 * np.sin(t), 0.42, 1.45 * np.cos(t)], 0.15, "brassy", 6)
    m.place()
    m.box([2.42, 1.9, 4.35], [0.45, 1.7, 0.5], "ironplate", bevel=0.05)
    for x, y, z, high in ((-4.3, 1.75, 2.1, 1.9), (-4.4, 1.75, -1.3, 2.1), (-3.1, 3.2, -2.2, 1.6), (-1.0, 1.75, -4.0, 2.0), (2.0, 1.75, -3.9, 1.8), (4.5, 1.75, -2.2, 2.1), (3.6, 3.2, -0.3, 1.6), (4.5, 1.75, 1.2, 1.7)):
        pine(m, x, y, z, high)
    # The dome of armour.
    m.lathe([0, 0, 1.55], [(2.85, 4.45), (2.75, 4.78), (2.62, 4.86)], "rawcast", 18, cap="blackwork")
    m.part = 1
    m.lathe([0, 0, 1.55], [(2.45, 4.88), (2.52, 5.10), (2.40, 5.14)], "ironplate", 16)
    m.place(0, 0, 1.55, TURN / 16)
    m.lathe([0, 0, 0], [(2.52, 5.10), (2.42, 5.50), (1.20, 6.66)], ["ironplate", "team"], 8, cap="team", smooth=False, bevel=0.06)
    m.place()
    m.box([0, 5.72, 3.25], [1.45, 1.0, 1.5], "ironplate", "ironplate", bottom=True, taper=(0.8, 0.75), bevel=0.08)
    with m.only(0, 2):
        m.lathe([0, 6.64, 1.55], [(0.62, 0), (0.62, 0.18), (0.45, 0.26)], "ironplate", 12, cap="ironplate")
        m.box([0.95, 6.32, 2.3], [0.42, 0.5, 0.6], "ironplate", bevel=0.05)
        m.face([[0.79, 6.30, 2.61], [1.11, 6.30, 2.61], [1.11, 6.48, 2.61], [0.79, 6.48, 2.61]], "homelight")
    m.part = 2
    m.place(0, 5.72, 0, 0, TURN / 4)
    spun(m, [0, 0, 0], [(0.50, 3.3), (0.50, 4.5), (0.36, 4.7), (0.32, 6.75), (0.50, 6.80), (0.50, 7.65), (0.42, 7.75), (0.22, 7.75)], ["ironplate"] * 7, 12, (0, 1, 3, 4, 5, 7), 6)
    m.disc([0, 7.7, 0], UP, 0.24, "sootblack", 8)
    with m.only(0, 2):
        for y, q in ((4.5, 0.55), (5.75, 0.40), (6.78, 0.55)):
            m.lathe([0, y, 0], [(q - 0.1, -0.12), (q, -0.09), (q, 0.09), (q - 0.1, 0.12)], "brassy", 12)
    m.place()
    m.part = 0
    return m


# ---- Iran ----

def plank(m, a, b, wide, thick, material, tip=0.55):
    """A feather: a flat plate from a to b, narrower and round at its tip."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = unit(b - a)
    side = unit(np.cross(way, UP)) * wide / 2
    up = np.array([0, thick / 2, 0])
    long = np.linalg.norm(b - a)
    line = [a + side * 0.8, a + way * long * 0.80 + side, b + side * tip * 0.7, b - side * tip * 0.7, a + way * long * 0.80 - side, a - side * 0.8]
    n = len(line)
    m.solid([[p + up for p in line], [p - up for p in line[::-1]]] + [[line[(k + 1) % n] + up, line[k] + up, line[k] - up, line[(k + 1) % n] - up] for k in range(n)], material, 0.03)
    # Its dark end lies on it.
    lift, s0 = up * 1.0 + [0, 0.012, 0], 0.76
    m.face([a + way * long * s0 + side * 0.97 + lift, a + way * long * 0.80 + side * 0.98 + lift, b + side * tip * 0.68 + lift, b - side * tip * 0.68 + lift, a + way * long * 0.80 - side * 0.98 + lift, a + way * long * s0 - side * 0.97 + lift], "quill")


def small_falcon(m, x, y, z, angle):
    """One of the drones that sit on the tower, ready to fly."""
    m.place(x, y, z, angle, -0.10)
    with m.same("small falcon"):
        m.solid([[(-0.22, 0.34, -0.1), (0, 0.16, 0.2), (0, 0.42, 0.95), (0, 0.66, 0.25)], [(0.22, 0.34, -0.1), (0, 0.66, 0.25), (0, 0.42, 0.95), (0, 0.16, 0.2)], [(-0.22, 0.34, -0.1), (0, 0.66, 0.25), (0.22, 0.34, -0.1), (0, 0.36, -0.7)]], "quill")
        m.face([(0.12, 0.40, -0.4), (0.34, 0.38, -1.1), (-0.34, 0.38, -1.1), (-0.12, 0.40, -0.4)], "plumage")
        for s in (-1, 1):
            m.face([(s * a, b, c) for a, b, c in ((0.08, 0.50, 0.55), (0.70, 0.66, 0.62), (1.10, 0.74, 0.25), (1.38, 0.78, -0.55), (0.75, 0.62, -0.30), (0.08, 0.46, -0.42))][::s], "plumage")
    m.place()


def falcon_loft():
    """A falcon with open wings as wide as the tower sits on its top. Five small ones, as many as fly at once, wait on the gallery below."""
    m = Forge(1024, 408)
    m.lathe([0, 0, 0], [(3.92, 0), (3.85, 0.45), (3.1, 0.5)], ["cornice", "cornice"], 16)
    m.lathe([0, 0, 0], [(3.05, 0.45), (2.62, 5.6)], "claybrick", 18)
    m.lathe([0, 0, 0], [(2.62, 5.45), (2.68, 5.6), (3.45, 6.15), (3.45, 6.75), (3.15, 6.75), (3.15, 6.45)], ["turquoise", "cornice", "team", "team", "cornice"], 18)
    m.lathe([0, 0, 0], [(3.2, 6.45), (1.5, 6.5)], "team", 18)
    m.lathe([0, 0, 0], [(1.95, 6.45), (1.80, 9.5)], "claybrick", 14)
    m.lathe([0, 0, 0], [(1.80, 9.35), (1.86, 9.5), (2.30, 9.95), (2.30, 10.3), (0.3, 10.5)], ["turquoise", "cornice", "cornice", "cornice"], 14)
    for row, (y, count, first, wall) in enumerate(((1.15, 9, 0.0, 2.93), (3.35, 9, 0.5, 2.75))):
        for n in range(count):
            m.place(0, 0, 0, (n + first) * TURN / count, -0.083)
            with m.only(0, 2), m.same("niche"):
                m.at = m.at + m.way @ np.array([0, y - 1.15, 0.0])
                niche(m, 0.85, 1.45, 1.15, 3.06)
    for n in range(6):
        m.place(0, 0, 0, n * TURN / 6)
        with m.only(0, 2), m.same("high niche"):
            niche(m, 0.75, 1.6, 7.2, 1.86, frame="turquoise")
    for n in range(5):
        t = (n + 0.5) * TURN / 5
        small_falcon(m, 3.25 * np.sin(t), 6.72, 3.25 * np.cos(t), t)
    # The great falcon. x goes out along the wing, z to its head.
    m.place()
    for side in m.both("wing"):
        h = lambda x: 11.15 + 0.30 * x - 0.02 * x * x
        for k, (x, z, long) in enumerate(((0.72, -0.35, 1.75), (1.22, -0.35, 1.85), (1.72, -0.30, 1.95), (2.22, -0.20, 2.05))):
            plank(m, [x, h(x) - 0.10, z + 0.5], [x + 0.14, h(x) - 0.24, z - long], 0.66, 0.11, "plumage")
        for k, (x, z, tx, tz) in enumerate(((2.45, 0.35, 2.80, -2.75), (2.70, 0.55, 3.35, -2.20), (2.90, 0.80, 3.70, -1.40), (3.0, 1.05, 3.86, -0.50), (3.05, 1.25, 3.88, 0.45))):
            plank(m, [x, h(x) - 0.06 - 0.02 * k, z], [tx, h(tx) + 0.10, tz], 0.76, 0.11, "team", 0.42)
        line = [(0.35, 1.25), (1.30, 1.80), (2.35, 2.00), (3.10, 1.60), (3.22, 0.85), (2.75, -0.25), (1.75, -0.95), (0.35, -1.05)]
        top, low = [[x, h(x) + 0.20 - 0.06 * (k in (3, 4, 5)), z] for k, (x, z) in enumerate(line)], [[x, h(x) - 0.12, z] for x, z in line]
        n = len(line)
        m.solid([top, low[::-1]] + [[top[(k + 1) % n], top[k], low[k], low[(k + 1) % n]] for k in range(n)], "team", 0.05)
        with m.only(0, 2):
            m.tube([0.42, 10.4, 0.35], [0.36, 11.1, 0.1], 0.20, "goldleaf", 6)
            m.box([0.45, 10.48, 0.55], [0.42, 0.22, 0.8], "goldleaf", bevel=0.05)
    for a in (-0.42, -0.21, 0.0, 0.21, 0.42):
        plank(m, [0.5 * a, 11.0 - 0.04 * abs(a), -1.1], [np.sin(a) * 3.0, 10.95 - 0.2 * abs(a), -0.75 - np.cos(a) * 2.75], 0.72, 0.11, "plumage", 0.7)
    body = [(-1.75, 0.30, 0.22, 11.05), (-0.9, 0.62, 0.48, 11.12), (0.2, 0.82, 0.62, 11.22), (1.15, 0.72, 0.58, 11.42), (1.75, 0.56, 0.50, 11.72), (2.25, 0.60, 0.50, 11.90), (2.75, 0.50, 0.42, 11.88), (3.05, 0.28, 0.27, 11.80)]
    m.loft([[(w * np.cos(t), y + hh * np.sin(t), z) for t in np.arange(10) * TURN / 10] for z, w, hh, y in body], "plumagehead", crease=60, coarse=(range(len(body)), range(0, 10, 2)))
    m.loft([[(w * np.cos(t), y + hh * np.sin(t), z) for t in np.arange(6) * TURN / 6] for z, w, hh, y in ((2.95, 0.27, 0.25, 11.82), (3.35, 0.20, 0.22, 11.72), (3.62, 0.09, 0.14, 11.48), (3.60, 0.02, 0.03, 11.18))], "goldleaf", crease=60, coarse=(range(4), range(0, 6)))
    for s in (-1, 1):
        with m.only(0, 2):
            m.tube([s * 0.42, 12.02, 2.62], [s * 0.60, 12.06, 2.70], 0.17, "amber", 8)
    return m


MODELS = {"storm-coil": (storm_coil, "buildings"), "siege-mortar": (siege_mortar, "buildings"), "fire-gate": (fire_gate, "buildings"), "winter-tower": (winter_tower, "buildings"),
          "firework-battery": (firework_battery, "buildings"), "pharos": (pharos, "buildings"), "tunnel-gun": (tunnel_gun, "buildings"), "falcon-loft": (falcon_loft, "buildings")}
