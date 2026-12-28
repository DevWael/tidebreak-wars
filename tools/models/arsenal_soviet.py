"""The big arsenal of the Soviet Union's side: eight defence buildings, each with an idea of its own."""
import numpy as np

import model_parts as parts
from make_models import UP, lattice, lines, noise, smooth, unit
from models.ironward import brick, flange
from models.national import ball, insulator, tiled_roof, torus
from model_parts import ring
from shapes import Fine, Finish

PI = np.pi


# ---- Paint ----
# Where red paint takes the colour of the side, copper, flames and yellow must hold enough green, or they would take it too.

def mixed(low, high, share):
    share = np.asarray(share)[..., None]
    return np.array(low) * (1 - share) + np.array(high) * share


def warm_copper(s):
    """The wire of the great coil: copper with a golden shine."""
    return mixed((0.60, 0.475, 0.13), (0.80, 0.632, 0.20), noise(s.P, 0.5, 101)), 0.32, 0.5, 0, 0


def warm_wire(s):
    """The same coil from far away: its turns lie level."""
    turn = np.abs(s.b / (s.high / 12) % 1 - 0.5) * 2
    return warm_copper(s)[0] * (1.05 - 0.75 * smooth(0.45, 1.0, turn))[..., None], 0.36, 0.5, 0, 0


def glaze(s):
    """Porcelain with a green glaze."""
    return np.array([0.13, 0.36, 0.31]) * (0.75 + 0.5 * noise(s.P, 0.4, 102))[..., None], 0.16, 0.0, 0, 0


def violet(s):
    """Lightning that waits."""
    fire = noise(s.P, 0.45, 103)
    return mixed((0.20, 0.17, 0.95), (0.62, 0.62, 1.0), smooth(0.50, 0.75, fire)), 0.3, 0.0, 0.55 + 0.45 * smooth(0.5, 0.75, fire), 0


def violet_pane(s):
    """A window of iron bars with violet light behind it."""
    bar = np.maximum(np.maximum(lines(s.a, 0.30, 0.06), lines(s.b, 0.36, 0.06)), 1 - smooth(0.04, 0.07, s.edge))
    light = np.array([0.30, 0.28, 0.95]) * (0.55 + 0.6 * noise(s.P, 0.7, 104))[..., None]
    return light * (1 - bar[..., None]) + 0.06 * bar[..., None], 0.4, 0.1, 0.6 * (1 - bar), 0.01 * bar


def ochre(s):
    colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.70, 0.575, 0.13]), s.P.shape).copy())
    return colour, 0.5, 0.1, 0, 0


def caution(s):
    bar = smooth(0.46, 0.52, np.abs(((s.a + s.b) / 0.55) % 1 - 0.5) * 2)
    return Finish.worn(s, np.array([0.70, 0.575, 0.13]) * bar[..., None] + 0.045 * (1 - bar[..., None]), 1.2)[0], 0.6, 0.1, 0, 0


def flame(s):
    """Burning oil: bright yellow, so that it stays fire under every colour."""
    up = np.clip(s.b / max(s.high, 0.01), 0, 1)
    return mixed((1.0, 0.86, 0.36), (0.95, 0.745, 0.06), smooth(0.0, 0.6, up + 0.5 * (noise(s.P, 0.25, 105) - 0.5))), 0.6, 0.0, 0.62 - 0.17 * up, 0


def soot(s, colour, most=0.86):
    """Black where the fire has licked the front."""
    burnt = smooth(-0.1, 0.75, s.P[..., 2] * 0.55 + 0.9 * (noise(s.P, 1.1, 106) - 0.36)) * (1.0 if s.N[2].max() > -0.5 else 0.2)
    return colour * (1 - most * burnt[..., None])


def soot_brick(s):
    colour, *rest = brick(s)
    return soot(s, colour * 1.15), *rest


def soot_ground(s):
    colour, _, *rest = Finish.concrete(s, slab=2.0)
    return soot(s, colour, 0.96), 1.0, *rest


def frosted(s, base=(0.36, 0.60, 0.78)):
    """A tank of cold gas: pale blue, with white frost that grows from below and in bands."""
    colour, rough, metal, _, bump = Finish.enamel(s, base, (1e6, 1e6))
    grain = noise(s.P, 0.35, 107)
    high = np.clip(s.b / max(s.high, 0.01), 0, 1)
    frost = smooth(0.50, 0.66, grain + 0.45 * (1 - smooth(0.0, 0.42, high)) + 0.25 * smooth(0.85, 1.0, high) - 0.05)
    return colour * (1 - frost[..., None]) + np.array([0.88, 0.94, 0.98]) * frost[..., None], 0.35 + 0.5 * frost, 0.05, 0.05 * frost, 0.012 * frost


def white_tank(s):
    return frosted(s, (0.84, 0.88, 0.91))


def snow(s):
    soft = noise(s.P, 0.9, 108)
    return mixed((0.74, 0.83, 0.92), (0.95, 0.97, 1.0), soft), 0.9, 0.0, 0.085, 0.03 * soft


def ice(s):
    return mixed((0.40, 0.70, 0.85), (0.42, 0.88, 0.98), noise(s.P * [3, 1, 3], 0.3, 109)), 0.12, 0.0, 0.07, 0


def wrap(s):
    """Thick wrapping around a cold pipe, held by straps: b goes along it."""
    strap = np.maximum(lines(s.b, 0.45, 0.05), lines(s.a, 0.45, 0.05))
    fold = noise(s.P, 0.2, 110)
    return np.array([0.42, 0.50, 0.56]) * (0.75 + 0.45 * fold)[..., None] * (1 - 0.6 * strap)[..., None], 0.7, 0.2, 0, 0.02 * fold - 0.02 * strap


def lacquer(s):
    """Red lacquer with a line of gold along its edges."""
    gold = smooth(0.045, 0.055, s.edge) * (1 - smooth(0.085, 0.095, s.edge)) * (min(s.wide, s.high) > 0.4)
    colour = np.array([0.56, 0.035, 0.03]) * (0.85 + 0.3 * noise(s.P, 0.6, 111))[..., None]
    return colour * (1 - gold[..., None]) + np.array([0.86, 0.62, 0.16]) * gold[..., None], 0.24 + 0.1 * gold, 0.5 * gold, 0, 0.004 * gold


def leaf_gold(s):
    return Finish.gun(s, (0.80, 0.58, 0.16))[0], 0.3, 0.6, 0, 0


def paper(s):
    """The tube of a rocket: red paper with bands of gold."""
    band = np.abs(np.clip(s.b / max(s.high, 0.01), 0, 1) - 0.72) < 0.13
    return np.where(band[..., None], np.array([0.86, 0.64, 0.18]), np.array([0.62, 0.05, 0.05])), 0.6, 0.0, 0, 0


TIPS = [(0.90, 0.68, 0.10), (0.10, 0.55, 0.30), (0.10, 0.34, 0.75), (0.80, 0.12, 0.10), (0.52, 0.16, 0.62), (0.90, 0.40, 0.08)]


def tip(n):
    return lambda s: (np.broadcast_to(np.array(TIPS[n]), s.P.shape), 0.45, 0.0, 0, 0)


def rocket_grid(s):
    """Nine rockets in their box, seen from far away."""
    i, j = np.floor(s.a / s.wide * 3 + 1.5).clip(0, 2), np.floor(s.b / s.high * 3).clip(0, 2)
    far = np.hypot((s.a / s.wide * 3 + 1.5) % 1 - 0.5, (s.b / s.high * 3) % 1 - 0.5)
    colour = np.array(TIPS)[(i * 2 + j * 3 + round(s.P.mean() * 7)).astype(int) % 6]
    return np.where((far < 0.26)[..., None], colour, np.where((far < 0.40)[..., None], np.array([0.80, 0.58, 0.16]), np.array([0.06, 0.02, 0.02]))), 0.6, 0.0, 0, 0


def lantern(s):
    rib = np.abs(s.a / 0.09 % 1 - 0.5) * 2
    return np.array([1.0, 0.20, 0.08]) * (0.7 + 0.3 * rib)[..., None], 0.7, 0.0, 0.55, 0


def paving(s):
    """Grey slabs of granite."""
    cell = np.stack([np.floor(s.a / 0.9), np.floor(s.b / 0.9), s.a * 0], -1)
    joint = np.maximum(np.abs(s.a / 0.9 % 1 - 0.5) > 0.475, np.abs(s.b / 0.9 % 1 - 0.5) > 0.475)
    colour = np.array([0.46, 0.45, 0.42]) * (0.82 + 0.3 * lattice(cell, 112))[..., None] * (0.85 + 0.3 * noise(s.P, 0.4, 113))[..., None]
    return colour * (1 - 0.5 * joint)[..., None], 0.85, 0.0, 0, -0.02 * joint


def blocks(s, base, wide, high, seed, joint=0.05):
    """Courses of blocks, each set off against the one below."""
    row = np.floor(s.b / high)
    a = s.a + (row % 2) * wide / 2
    seam = np.maximum(lines(a, wide, joint), lines(s.b, high, joint))
    tone = lattice(np.stack([np.floor(a / wide + 0.5), row, row * 0 + round(s.wide * 9)], -1), seed)
    colour = np.array(base) * (0.80 + 0.32 * tone)[..., None] * (0.86 + 0.28 * noise(s.P, 0.8, seed + 1))[..., None]
    colour, _ = Finish.worn(s, colour, 0.5, (0.86, 0.76, 0.50))
    return colour * (1 - 0.42 * seam)[..., None], 0.92, 0.0, 0, -0.03 * seam


def limestone(s):
    """Pale blocks, warm enough to keep their own colour under the paint of a country."""
    return blocks(s, (0.87, 0.735, 0.48), 1.1, 0.5, 115)


def carved(s):
    """A smooth band of the same stone."""
    colour, *rest = blocks(s, (0.92, 0.80, 0.51), 1.6, 5.0, 117, 0.03)
    return colour, *rest


def old_copper(s):
    """Copper that has turned green where the rain stays."""
    green = smooth(0.42, 0.66, noise(s.P, 0.7, 118) + 0.10 * abs(s.N[1]))
    colour = mixed((0.64, 0.345, 0.17), (0.25, 0.50, 0.42), 0.75 * green)
    return colour * (1 - 0.4 * lines(s.a, 0.8, 0.04))[..., None], 0.42 + 0.35 * green, 0.6 - 0.5 * green, 0, 0


def sun_mirror(s):
    """A mirror of polished plates that carries the fire of the lamp."""
    joint = np.maximum(lines(s.a, 0.42, 0.03), lines(s.b, 0.42, 0.03))
    return mixed((1.0, 0.62, 0.20), (1.0, 0.90, 0.60), smooth(0.35, 0.7, noise(s.P, 0.8, 119))) * (1 - 0.5 * joint)[..., None], 0.15, 0.3, 0.60 * (1 - 0.6 * joint), 0


def fire(s):
    return mixed((1.0, 0.80, 0.35), (1.0, 0.45, 0.10), np.clip(s.b / max(s.high, 0.01), 0, 1)), 0.6, 0.0, 0.95, 0


def lit(s):
    """A small window with warm light."""
    bar = np.maximum(np.maximum(lines(s.a, 0.34, 0.05), lines(s.b, 0.40, 0.05)), 1 - smooth(0.03, 0.06, s.edge))
    return np.array([1.0, 0.72, 0.34]) * (1 - bar[..., None]) + 0.08 * bar[..., None], 0.4, 0.0, 0.55 * (1 - bar), 0.01 * bar


def hillside(s):
    """Rock in layers, with grass and moss where it is not too steep."""
    level = smooth(0.62, 0.86, s.N[1] + 0.30 * (noise(s.P, 1.3, 120) - 0.5))
    layer = noise(s.P * [0.25, 1.6, 0.25], 0.9, 121)
    crack = 1 - smooth(0.0, 0.05, np.abs(noise(s.P * [1, 0.4, 1], 0.9, 122) - 0.36))
    rock = mixed((0.25, 0.24, 0.235), (0.43, 0.415, 0.385), smooth(0.25, 0.75, layer)) * (0.75 + 0.5 * noise(s.P, 0.22, 123))[..., None] * (1 - 0.35 * crack)[..., None]
    grass = mixed((0.16, 0.24, 0.07), (0.33, 0.40, 0.15), noise(s.P, 0.5, 124)) * (0.75 + 0.5 * noise(s.P, 0.10, 125))[..., None]
    return rock * (1 - level[..., None]) + grass * level[..., None], 0.95, 0.0, 0, 0.05 * noise(s.P, 0.3, 126)


def needles(s):
    return np.array([0.075, 0.17, 0.07]) * (0.5 + 1.0 * noise(s.P, 0.14, 127))[..., None], 0.95, 0.0, 0, 0.03 * noise(s.P, 0.12, 128)


def bark(s):
    return np.array([0.22, 0.15, 0.10]) * (0.6 + 0.8 * noise(s.P * [3, 1, 3], 0.2, 129))[..., None], 0.95, 0.0, 0, 0


def tunnel(s):
    """Concrete that gets lost in the dark, with pools of light under the lamps."""
    deep = np.clip((4.3 - s.P[..., 2]) / 3.8, 0, 1)
    pool = np.exp(-((s.P[..., 2] - 0.5) % 1.0 - 0.5) ** 2 * 18) * (1 - deep) * smooth(0.2, 2.4, s.P[..., 1])
    return np.array([0.30, 0.285, 0.26]) * (0.85 * (1 - deep) ** 1.5 + 0.06)[..., None] + pool[..., None] * np.array([0.30, 0.22, 0.12]), 0.95, 0.0, 0.09 * pool, 0


def pale_brick(s, plain=False):
    """Small bricks of pale clay. Some are laid darker, in bands of diamonds."""
    row = np.floor(s.b / 0.13)
    a = s.a + (row % 2) * 0.16
    joint = np.maximum(np.abs(a / 0.32 % 1 - 0.5) > 0.46, np.abs(s.b / 0.13 % 1 - 0.5) > 0.40)
    tone = lattice(np.stack([np.floor(a / 0.32), row, row * 0 + 5], -1), 131)
    colour = np.array([0.86, 0.70, 0.435]) * (0.78 + 0.34 * tone)[..., None] * (0.86 + 0.28 * noise(s.P, 1.1, 132))[..., None]
    if not plain and s.wide > 6:
        around = s.a / s.wide * max(1, round(s.wide / 0.96))
        zig = np.abs(around % 1 - 0.5) * 2
        for middle, high in BANDS:
            y = np.floor((s.P[..., 1] - middle) / 0.13) * 0.13 / high
            diamond = np.abs(np.abs(y) + zig - 0.62) < 0.17
            line = np.abs(np.abs(y) - 1.15) < 0.10
            colour = np.where((diamond & (np.abs(y) < 1))[..., None], colour * np.array([0.52, 0.43, 0.40]), colour)
            colour = np.where(line[..., None], np.array([0.09, 0.42, 0.44]) * (0.8 + 0.4 * tone)[..., None], colour)
    return colour * (1 - 0.30 * joint)[..., None], 0.93, 0.0, 0, -0.012 * joint


BANDS = [(2.75, 0.34), (4.45, 0.34), (6.15, 0.34), (9.0, 0.30)]


def turquoise(s):
    """Glazed tiles."""
    joint = np.maximum(lines(s.a, 0.14, 0.012), lines(s.b, 0.14, 0.012))
    return np.array([0.08, 0.43, 0.46]) * (0.75 + 0.45 * noise(s.P, 0.25, 134))[..., None] * (1 - 0.35 * joint)[..., None], 0.2, 0.0, 0, 0


def lit_lamp(s):
    return np.broadcast_to(np.array([1.0, 0.84, 0.55]), s.P.shape), 0.4, 0.0, 0.95, 0


def drone_grey(s):
    seam = lines(s.b, 0.35, 0.02)
    return np.array([0.41, 0.43, 0.46]) * (0.85 + 0.25 * noise(s.P, 0.4, 133))[..., None] * (1 - 0.35 * seam)[..., None], 0.45, 0.25, 0, 0


for paint in (warm_copper, warm_wire, glaze, violet, violet_pane, ochre, caution, flame, soot_brick, soot_ground, frosted, white_tank, snow, ice, wrap, lacquer, leaf_gold, paper, rocket_grid, lantern,
              paving, limestone, carved, old_copper, sun_mirror, fire, lit, hillside, needles, bark, tunnel, pale_brick, drone_grey, turquoise, lit_lamp):
    setattr(Finish, paint.__name__, staticmethod(paint))
for number in range(len(TIPS)):
    setattr(Finish, f"tip{number}", staticmethod(tip(number)))


# ---- Shapes that several of them need ----

def corners(a, b, cut):
    """A rectangle with cut corners, a and b are half its sides."""
    return [(-a + cut, b), (a - cut, b), (a, b - cut), (a, -b + cut), (a - cut, -b), (-a + cut, -b), (-a, -b + cut), (-a, b - cut)]


def cheek(m, outline, x0, x1, material, bevel=0.05):
    """A thick plate that stands along z. outline: [(z, y), ...] against the clock with z to the right."""
    left, right = [(x0, y, z) for z, y in outline], [(x1, y, z) for z, y in outline]
    count = len(outline)
    m.solid([right[::-1], left] + [[left[(n + 1) % count], left[n], right[n], right[(n + 1) % count]] for n in range(count)], material, bevel)


def arch(wide, high, y, z, x=0.0, count=6):
    """The outline of an opening with a round top, seen from its front."""
    r = wide / 2
    return [[x - r, y, z], [x + r, y, z]] + [[x + r * np.cos(t), y + high - r + r * np.sin(t), z] for t in np.linspace(0, PI, count + 1)]


def arched(m, wide, high, y, z, pane, frame, thick=0.14, deep=0.16, name="arched"):
    """A window or a niche with a frame that stands out of the wall. The middle of the wall lies at z."""
    with m.same(name):
        inner, outer = arch(wide, high, y, z), arch(wide + 2 * thick, high + 2 * thick, y - thick, z)
        with m.only(0, 1):
            m.face(inner, pane)
        with m.only(2, 3):      # flat, and in front of the wall
            m.face([[p[0], p[1], z + deep * 0.8] for p in [arch(wide + 2 * thick + 0.16, high + 2 * thick + 0.16, y - thick - 0.08, z)[n] for n in (0, 1, 3, 5, 7)]], frame)
            m.face([[-wide / 2, y, z + deep], [wide / 2, y, z + deep], [wide / 2 * 0.9, y + high * 0.88, z + deep], [-wide / 2 * 0.9, y + high * 0.88, z + deep]], pane)
        with m.only(0, 1):
            close = lambda points, d: [[p[0], p[1], p[2] + d] for p in points + points[:1]]
            m.sheet([close(outer, -deep * 0.3), close(outer, deep), close(inner, deep), close(inner, -0.01)], frame, False, 30, coarse=(range(4), range(len(inner) + 1)))


def stand(m, x, y, z, angle=0.0, lean=0.0, roll=0.0):
    """Like place, and leans to its side as well."""
    m.place(x, y, z, angle, lean)
    c, s = np.cos(roll), np.sin(roll)
    m.way = m.way @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def bolts(m, y, radius, count, size=0.07, name="bolt", first=0.0):
    with m.only(0):
        for x, z in ring(count, radius, first):
            with m.same(name):
                m.lathe([x, y, z], [(size, 0), (size * 0.8, size * 0.9)], "gun", 5, cap="gun")


def barrel(m, x, y, z, material="red", radius=0.34, high=0.98, name="drum"):
    """An oil drum that stands."""
    with m.same(name + material), m.only(0, 2):
        with m.only(0):
            m.lathe([x, y, z], [(radius, 0), (radius, high * 0.32), (radius * 1.06, high * 0.34), (radius, high * 0.37), (radius, high * 0.65), (radius * 1.06, high * 0.67), (radius, high * 0.70), (radius, high), (radius * 0.9, high), (radius * 0.9, high * 0.97)], material, 14, cap="gun")
        with m.only(1, 2):
            m.lathe([x, y, z], [(radius, 0), (radius, high)], material, 10, cap="gun")
    with m.only(3), m.same(name + material + " far"):
        m.lathe([x, y, z], [(radius, 0), (radius, high)], material, 5, cap="gun")


# ---- The Soviet Union ----

def globe(m, x, y, z, radius, material):
    """A ball that stays round from far away."""
    for level, sides, rows in ((0, 20, 11), (1, 14, 8), (2, 12, 6), (3, 12, 4)):
        with m.only(level):
            m.lathe([x, y, z], [(radius * np.cos(t), radius * np.sin(t)) for t in np.linspace(-PI / 2, PI / 2, rows)], material, sides)


def storm_coil():
    """A house of brick and iron, on it a fat coil on glazed posts, and at the top a ring with a ball full of lightning."""
    m = Fine(1024, 51)
    turned = PI / 8
    m.slab(ring(8, 4.2, turned), 0, 0.45, "concrete", bevel=0.06, inset=0.01)
    m.slab(ring(8, 3.42, turned), 0.45, 1.0, "iron", bevel=0.05, inset=0.02)
    m.slab(ring(8, 3.2, turned), 1.0, 3.4, "brick", inset=0.05)
    m.slab(ring(8, 3.38, turned), 3.35, 3.8, "iron", bevel=0.05, bottom=True)
    m.slab(ring(8, 3.55, turned), 3.8, 3.96, "red", bevel=0.04, bottom=True)
    m.slab(ring(8, 3.50, turned), 3.96, 4.5, "red", "iron", high=ring(8, 2.45, turned))
    for n in range(8):
        m.place(0, 0, 0, (n + 0.5) * PI / 4)
        with m.same("rib"):
            m.box([0, 2.15, 3.20], [0.40, 3.0, 0.46], "iron", bevel=0.05, taper=(1, 0.8))
        with m.only(0, 1), m.same("roof rib"):
            m.tube([0, 4.02, 3.50], [0, 4.56, 2.40], 0.07, "gun", 4, False)
        m.place(0, 0, 0, n * PI / 4)
        if n:
            arched(m, 0.95, 1.55, 1.35, 2.95, "violet_pane", "iron")
    # The door, with a step and a hood.
    m.place()
    with m.only(0, 2):
        m.box([0, 1.55, 2.98], [1.35, 2.2, 0.35], "iron", bevel=0.05)
        m.box([0, 1.42, 3.17], [0.95, 1.75, 0.08], "steel", bevel=0.03)
        m.box([0, 2.78, 3.25], [1.7, 0.16, 0.85], "red", bottom=True, bevel=0.04)
        m.box([0, 0.55, 3.45], [1.5, 0.2, 0.55], "gun", "grille")
        with m.only(0):
            m.tube([0.30, 1.2, 3.25], [0.30, 1.6, 3.25], 0.025, "gun", 5)
    # Four condensers at the corners lead their current up over the roof.
    for n in range(4):
        m.place(0, 0, 0, (n + 0.5) * PI / 2)
        with m.same("condenser"):
            with m.only(0, 2):
                m.lathe([0, 0.45, 3.62], [(0.44, 0), (0.44, 0.16), (0.37, 0.2), (0.37, 1.45), (0.44, 1.5), (0.44, 1.68), (0.22, 1.82)], ["gun", "gun", "plain", "gun", "red"], 14)
            with m.only(3):
                m.lathe([0, 0.45, 3.62], [(0.42, 0), (0.42, 1.65), (0.1, 1.8)], ["plain", "red"], 6)
        insulator(m, 0, 2.25, 3.62, 0.25, 0.85, 4, "small post", "glaze", far=False)
        with m.only(0, 2), m.same("lead"):
            m.lathe([0, 3.1, 3.62], [(0.16, 0), (0.16, 0.18), (0.0, 0.24)], "warm_copper", 8)
            m.hose([[0, 3.2, 3.62], [0, 4.3, 3.72], [0, 5.0, 3.45], [0, 5.42, 2.9], [0, 5.42, 2.3]], 0.085, "warm_copper", 7)
    # The posts of porcelain, and the plate that they carry.
    for n in range(8):
        m.place(0, 0, 0, (n + 0.5) * PI / 4)
        insulator(m, 0, 4.48, 1.92, 0.32, 0.84, 3, "post", "glaze")
    m.place()
    m.lathe([0, 4.48, 0], [(1.2, 0), (1.2, 0.84)], "shadow", 12)
    m.lathe([0, 5.3, 0], [(2.0, 0), (2.36, 0.04), (2.36, 0.26), (2.2, 0.34), (1.6, 0.36)], ["gun", "red", "red", "iron"], 24)
    bolts(m, 5.64, 2.12, 24, 0.055)
    # The coil: twelve thick turns that get narrower.
    turns, low, high = 12, 1.98, 1.0
    y0, y1 = 5.64, 9.9
    step = (y1 - y0) / turns
    for level, points, sides in ((0, 5, 26), (1, 3, 18)):
        with m.only(level):
            profile = []
            for n in range(turns):
                for t in np.linspace(-PI / 2, PI / 2, points, endpoint=False):
                    r = low + (high - low) * (n + (np.sin(t) + 1) / 2) / turns
                    profile.append((r - 0.14 + 0.16 * np.cos(t), step * (n + (np.sin(t) + 1) / 2)))
            m.lathe([0, y0, 0], profile + [(high - 0.14, y1 - y0)], "warm_copper", sides)
    with m.only(2, 3):
        m.lathe([0, y0, 0], [(low, 0), (high, y1 - y0)], "warm_wire", 24)
    with m.only(0, 2):      # three iron staves hold it together
        for n in range(3):
            m.place(0, 0, 0, n * PI * 2 / 3 + PI / 6)
            with m.same("stave"):
                m.tube([0, 5.6, 2.12], [0, 9.95, 1.10], 0.07, "gun", 4, False)
    m.place()
    m.lathe([0, 9.86, 0], [(0.95, 0), (1.14, 0.04), (1.14, 0.20), (0.62, 0.30)], ["gun", "red", "iron"], 18)
    insulator(m, 0, 10.1, 0, 0.56, 0.6, 2, "neck", "glaze")
    # The ring on its spokes, and the ball.
    torus(m, 0, 10.85, 0, 1.72, 0.40, "steel", "great ring", 32, 10)
    with m.only(0, 2):
        for n in range(6):
            m.place(0, 0, 0, n * PI / 3)
            with m.same("spoke"):
                m.tube([0, 10.75, 0.3], [0, 10.85, 1.5], 0.09, "warm_copper", 6, ends=False)
    m.place()
    m.lathe([0, 10.6, 0], [(0.46, 0), (0.52, 0.3), (0.36, 0.55), (0.42, 0.72)], ["warm_copper", "gun", "warm_copper"], 14)
    globe(m, 0, 11.72, 0, 0.72, "violet")
    with m.only(0, 1):
        parts.ladder(m, [1.23, 1.0, -2.93], [1.17, 3.95, -2.86 - 0.35], 0.45, (0.92, 0, 0.38), name="wall ladder")
        for n in range(8):
            m.place(0, 0, 0, (n + 0.5) * PI / 4)
            if n not in (0, 2, 4, 6):
                with m.same("lamp"):
                    m.lathe([0, 3.96, 3.6], [(0.09, -0.1), (0.09, 0.1), (0, 0.2)], ["gun", "violet"], 7)
    m.place()
    return m


def shell(m, x, y, z, name="shell"):
    """One of the great shells. It stands on its foot, 1.7 m high."""
    with m.same(name):
        with m.only(0, 2):
            m.lathe([x, y, z], [(0.30, 0), (0.38, 0.06), (0.38, 0.18), (0.36, 0.22), (0.36, 0.95), (0.31, 1.25), (0.17, 1.55), (0.08, 1.70)], ["bronze", "bronze", "bronze", "shadow", "ochre", "shadow", "bronze"], 12, cap="gun")
        with m.only(3):
            m.lathe([x, y, z], [(0.40, 0), (0.40, 0.98), (0, 1.78)], ["shadow", "ochre"], 5)


def siege_mortar():
    """A short fat barrel that looks at the sky, in a pit with thick walls. A crane feeds it with shells as tall as a man."""
    m = Fine(1024, 52)
    angles = np.linspace(0, 2 * PI, 32, endpoint=False)
    square = lambda a, half: min(half / max(abs(np.sin(a)), 1e-6), half / max(abs(np.cos(a)), 1e-6), half * 1.72 / (abs(np.sin(a)) + abs(np.cos(a))))
    edge = lambda half, y: [[np.sin(a) * square(a, half), y, np.cos(a) * square(a, half)] for a in angles]
    inner = [[np.sin(a) * 4.35, 0.85, np.cos(a) * 4.35] for a in angles]
    m.sheet([edge(4.95, 0), edge(4.90, 0.77), edge(4.82, 0.85), inner], "concrete", True, 30)
    m.lathe([0, 0, 0], [(4.42, 0.85), (4.25, 1.62), (4.12, 1.72), (3.62, 1.72), (3.52, 1.62), (3.42, 0.28)], "concrete", 32)
    m.lathe([0, 0, 0], [(4.02, 1.72), (4.02, 1.80), (3.74, 1.80), (3.74, 1.72)], "red", 32)
    m.lathe([0, 0, 0], [(3.42, 0.28), (2.9, 0.28)], "gun", 24)
    with m.only(0, 1):
        for n in range(12):
            m.place(0, 0, 0, (n + 0.5) * PI / 6)
            with m.same("buttress"):
                m.box([0, 1.15, 4.38], [0.42, 0.75, 0.42], "concrete", bevel=0.05, taper=(1, 0.4), shift=(0, -0.12))
            with m.only(0), m.same("pit lamp"):
                m.box([0, 1.15, 3.44], [0.34, 0.16, 0.10], "white_lamp", bottom=True)
        m.place()
    # The turntable with its two cheeks.
    m.part = 1
    m.lathe([0, 0, 0], [(3.28, 0.32), (3.28, 0.62), (3.18, 0.72), (2.62, 0.72), (0.2, 0.72)], ["iron", "iron", "red", "antiskid"], 32)
    bolts(m, 0.72, 2.9, 24, 0.07)
    plate = [(-2.55, 0.72), (2.05, 0.72), (1.95, 1.15), (0.55, 3.25), (-0.15, 3.55), (-0.85, 3.25), (-2.5, 1.35)]
    for side in (-1, 1):
        a, b = sorted((side * 1.42, side * 1.92))
        with m.same(f"cheek{side}"):
            cheek(m, plate, a, b, ["iron", "iron", "iron", "iron", "red", "red", "red", "red", "iron"], 0.06)
        with m.only(0, 2), m.same(f"trunnion{side}"):
            m.tube([side * 1.2, 2.75, -0.15], [side * 2.08, 2.75, -0.15], 0.52, "gun", 16)
            m.tube([side * 2.08, 2.75, -0.15], [side * 2.16, 2.75, -0.15], 0.30, "bronze", 12)
        with m.only(0, 1), m.same(f"cheek parts{side}"):
            for z, y in ((-1.6, 1.25), (-0.5, 1.25), (0.6, 1.25)):
                m.tube([side * 1.9, y, z], [side * 1.97, y, z], 0.26, "gun", 12)
            m.box([side * 2.35, 1.1, -0.9], [0.62, 0.75, 1.3], "plain", "red", bevel=0.05)
        with m.only(0), m.same(f"wheel{side}"):
            m.hose([[side * 2.2, 1.95 + 0.36 * np.sin(t), 0.55 + 0.36 * np.cos(t)] for t in np.linspace(0, 2 * PI, 15)], 0.035, "bronze", 5)
            m.tube([side * 1.9, 1.95, 0.55], [side * 2.24, 1.95, 0.55], 0.06, "gun", 6)
            for t in (0, PI / 2):
                m.tube([side * 2.2, 1.95 - 0.35 * np.sin(t), 0.55 - 0.35 * np.cos(t)], [side * 2.2, 1.95 + 0.35 * np.sin(t), 0.55 + 0.35 * np.cos(t)], 0.025, "bronze", 4)
    m.box([0, 1.05, -2.35], [2.85, 0.65, 0.35], "iron", bevel=0.04)
    with m.only(0, 2):
        m.box([0, 1.0, 1.85], [2.85, 0.55, 0.3], "iron", bevel=0.04)
        m.box([0, 0.86, -1.7], [2.4, 0.28, 0.9], "gun", "grille")
    # The cradle holds the recoil cylinders.
    lean = 0.50
    m.place(0, 2.75, -0.15, 0, lean)
    m.lathe([0, 0, 0], [(1.36, 0.55), (1.52, 0.60), (1.52, 1.02), (1.36, 1.07), (1.05, 1.07)], ["gun", "red", "gun"], 22)
    for x in (-1, 1):
        for z in (-1, 1):
            with m.same("recoil"):
                m.tube([x * 0.98, 0.35, z * 0.98], [x * 0.98, 2.35, z * 0.98], 0.27, "iron", 10)
                with m.only(0, 2):
                    m.tube([x * 0.98, 2.35, z * 0.98], [x * 0.98, 2.50, z * 0.98], 0.31, "bronze", 10)
    # The barrel.
    m.part = 2
    m.lathe([0, 0, 0], [(0.75, -1.45), (1.12, -1.30), (1.30, -0.95), (1.30, 0.45), (1.10, 0.62), (1.05, 2.95)], ["gun", "gun", "gun", "gun", "gun"], 24)
    m.lathe([0, 0, 0], [(1.05, 2.95), (1.38, 3.05), (1.42, 3.15), (1.42, 3.95), (1.34, 4.05), (0.90, 4.05)], ["gun", "red", "iron", "gun", "steel"], 24)
    m.lathe([0, 0, 0], [(0.90, 4.05), (0.84, 3.75), (0.84, 3.0), (0, 3.0)], ["steel", "dark", "black"], 20)
    m.disc([0, -1.45, 0], [0, -1, 0], 0.75, "bronze", 16)
    with m.only(0, 2):
        for y in (1.45, 2.05):
            with m.same("hoop"):
                m.lathe([0, y, 0], [(1.06, -0.1), (1.14, -0.06), (1.14, 0.06), (1.06, 0.1)], "steel", 24)
        for x in (-1, 1):
            for z in (-1, 1):
                with m.same("rod"):
                    m.tube([x * 0.98, 1.9, z * 0.98], [x * 0.98, 3.2, z * 0.98], 0.13, "steel", 8, ends=False)
    m.place()
    m.part = 0
    # The crane in the corner, with a shell on its hook.
    foot, top = np.array([-4.0, 0.85, -4.0]), np.array([-4.0, 4.6, -4.0])
    end = np.array([-1.35, 5.55, -4.1])
    m.lathe(foot, [(0.55, 0), (0.55, 0.25), (0.32, 0.4), (0.24, 0.5), (0.20, 3.75)], ["iron", "iron", "iron", "ochre"], 10, cap="gun")
    m.tube(foot + UP * 3.0, end, 0.15, "ochre", 4, False)
    with m.only(0, 2):
        m.tube(top, end, 0.045, "gun", 5, ends=False)
        m.tube(foot + UP * 2.2 + [0.1, 0, 0], foot + (end - foot) * 0.42 + UP * 1.75, 0.09, "ochre", 4, False)
        m.box(foot + [-0.05, 1.5, 0.34], [0.55, 0.55, 0.42], "plain", bevel=0.04)
        m.tube(foot + [-0.35, 2.05, 0.35], foot + [0.35, 2.05, 0.35], 0.20, "rope", 10)
        m.tube(end - UP * 0.1, end - UP * 0.95, 0.03, "gun", 5, ends=False)
        m.tube(end + [0, -0.05, -0.12], end + [0, -0.05, 0.12], 0.22, "gun", 10)
        m.box(end - UP * 1.0, [0.2, 0.26, 0.2], "bronze", bottom=True, bevel=0.03)
    shell(m, end[0], end[1] - 2.8, end[2], "hanging shell")
    # Shells on their rack in the other corners.
    for angle, count in ((PI * 0.75, 5), (-PI / 4, 3)):
        m.place(0, 0, 0, angle)
        for n in range(count):
            shell(m, (n - (count - 1) / 2) * 0.80 if n < 3 or count == 3 else (n - 3.5) * 0.80, 1.0, 4.88 if n < 3 else 5.5)
        if count == 5:      # the first three stand in front
            pass
        with m.same(f"rack{count}"):
            m.box([0, 0.93, 5.0], [2.6, 0.16, 0.95], "iron", bevel=0.03)
            with m.only(0, 1):
                for x in (-1.24, 1.24):
                    m.tube([x, 0.9, 5.36], [x, 1.85, 5.36], 0.05, "gun", 4, False)
                    m.tube([x, 0.9, 4.45], [x, 1.85, 4.45], 0.05, "gun", 4, False)
                m.tube([-1.24, 1.85, 5.36], [1.24, 1.85, 5.36], 0.05, "gun", 4, False)
                m.tube([-1.24, 1.85, 4.45], [1.24, 1.85, 4.45], 0.05, "gun", 4, False)
    m.place(0, 0, 0, PI / 4)
    m.box([0, 1.35, 5.0], [1.7, 1.0, 1.0], "brick", bevel=0.05)
    m.box([0, 1.92, 5.0], [2.0, 0.16, 1.3], "red", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.box([0, 1.32, 4.46], [0.7, 0.85, 0.12], "steel", bevel=0.03)
    m.place()
    with m.only(0):
        parts.ladder(m, [0, 0.0, 4.98], [0, 1.7, 4.25], 0.55, name="ladder")
        for n in range(3):
            with m.same("sack"):
                m.box([-1.9 + 0.65 * n, 1.0, 4.66], [0.64, 0.28, 0.40], "canvas", bevel=0.09)
    return m


def tongue(m, x, y, z, high, wide, name="tongue"):
    """A flame that licks upwards, bent a little."""
    with m.same(name):
        rows = [[[x + np.sin(t) * wide * r + b * high, y + h * high, z + np.cos(t) * wide * r] for t in np.linspace(0, 2 * PI, 8, endpoint=False)] for h, r, b in ((0, 0.55, 0), (0.25, 1.0, 0.02), (0.6, 0.55, 0.08), (1.0, 0.02, 0.02))]
        m.sheet(rows, "flame", True, 80)


LARGE = 1.32


def fire_gate():
    """Two squat pillars of brick with an iron beam between them. A double nozzle turns on the beam, and all in front of it is black."""
    m = Fine(1024, 53)
    m.slab(corners(3.95, 1.95, 0.35), 0, 0.22, "soot_ground", bevel=0.04)
    for side in (-1, 1):
        x = side * 2.85
        m.box([x, 0.50, -0.1], [2.1, 0.6, 2.7], "iron", bevel=0.05)
        m.box([x, 1.95, -0.1], [1.9, 2.4, 2.4], "soot_brick", taper=(0.90, 0.88))
        m.box([x, 3.25, -0.1], [2.0, 0.32, 2.4], "iron", bottom=True, bevel=0.05)
        m.box([x, 3.58, -0.1], [2.15, 0.36, 2.55], "red", bottom=True, bevel=0.05, taper=(0.82, 0.82))
        with m.only(0, 2):      # iron straps around the corners
            for a in (-0.9, 0.9):
                with m.same("strap"):
                    m.box([x + a, 1.95, 1.08], [0.24, 2.4, 0.22], "iron", bevel=0.03, taper=(1, 1), shift=(-a * 0.10, -0.14))
        # The bowl with the pilot flame.
        with m.same("bowl"):
            m.lathe([x, 3.74, -0.1], [(0.34, 0), (0.26, 0.12), (0.42, 0.30), (0.62, 0.52), (0.56, 0.52), (0.30, 0.36)], ["gun", "gun", "gun", "gun", "dark"], 12, cap="flame")
        tongue(m, x, 4.10, -0.1, 0.95, 0.30)
        with m.only(0, 2):
            tongue(m, x + 0.18, 4.10, 0.12, 0.58, 0.17, "small tongue")
        # A slit on the front, and a pipe that climbs up the side.
        with m.only(0, 2), m.same("slit"):
            m.box([x, 2.35, 1.10], [0.95, 0.42, 0.22], "gun", "red", bottom=True, bevel=0.04)
            m.face([[x - 0.36, 2.27, 1.215], [x + 0.36, 2.27, 1.215], [x + 0.36, 2.43, 1.215], [x - 0.36, 2.43, 1.215]], "flame")
    # The beam: two flanges, a web, and lattice below it.
    m.box([0, 3.05, -0.1], [4.0, 0.62, 0.55], "iron", bottom=True)
    m.box([0, 3.42, -0.1], [4.2, 0.16, 1.05], "red", bottom=True, bevel=0.03)
    m.box([0, 2.70, -0.1], [4.0, 0.14, 0.95], "iron", bottom=True, bevel=0.03)
    with m.only(0, 1):
        for a in np.linspace(-1.6, 1.6, 6):
            with m.same("web"):
                m.box([a, 3.05, -0.1], [0.10, 0.58, 0.86], "gun")
    # Below it a barrier of rails, and teeth of iron.
    with m.only(0, 2):
        for y in (0.75, 1.45):
            with m.same("rail"):
                m.box([0, y, -0.15], [3.9, 0.20, 0.20], "iron", bottom=True, bevel=0.03)
    for a in np.linspace(-1.5, 1.5, 6):
        with m.same("tooth"):
            m.box([a, 1.10, -0.15], [0.24, 1.85, 0.26], "gun", taper=(0.5, 0.15), bevel=0.02)
    m.at, m.way = np.array([0, 3.5, -0.1]) * (1 - LARGE), np.eye(3) * LARGE
    # The nozzle: a low turret, two barrels with a jacket, and a pilot flame at each mouth.
    m.part = 1
    m.lathe([0, 3.5, -0.1], [(0.82, 0), (0.82, 0.16), (0.70, 0.20), (0.66, 0.62), (0.50, 0.92), (0.2, 1.02)], ["gun", "gun", "iron", "red", "red"], 18, cap="gun")
    m.box([0, 4.06, 0.45], [1.05, 0.62, 0.55], "iron", "red", bottom=True, bevel=0.06)
    with m.only(0, 2):
        m.box([0, 4.10, -0.85], [0.75, 0.55, 0.55], "plain", bottom=True, bevel=0.05)
        m.tube([0, 4.4, -0.1], [0, 4.72, -0.1], 0.12, "gun", 8)
    for side in (-1, 1):
        x = side * 0.29
        with m.same("nozzle"):
            m.tube([x, 4.06, 0.6], [x, 4.06, 1.55], 0.17, "gun", 12)
            m.sheet([[[x + r * np.cos(t), 4.06 + r * np.sin(t), z] for t in np.linspace(0, 2 * PI, 12, endpoint=False)][::-1][::-1] for r, z in ((0.17, 1.5), (0.27, 1.85), (0.20, 1.85), (0.10, 1.55))], "gun", True, 40)
            m.disc([x, 4.06, 1.60], [0, 0, 1], 0.13, "flame", 8)
            with m.only(0, 1):
                for z in (0.85, 1.05, 1.25):
                    m.tube([x, 4.06, z], [x, 4.06, z + 0.07], 0.225, "bronze", 12)
            with m.only(0, 2):
                m.hose([[x, 3.82, 0.6], [x, 3.72, 0.9], [x, 3.74, 1.6], [x, 3.80, 1.9]], 0.035, "bronze", 5)
                tongue(m, x, 3.80, 1.92, 0.24, 0.05, "pilot")
        with m.only(0, 1), m.same("feed"):
            m.hose([[x, 4.05, -1.05], [x, 4.0, -1.35], [side * 0.55, 3.75, -1.25], [side * 0.66, 3.6, -0.75], [side * 0.6, 3.6, -0.4]], 0.08, "rubber", 7)
    m.place()
    m.part = 0
    # Behind the pillars: a tank of fuel that lies on feet, drums, and pipes up to the beam.
    for side in (-1, 1):
        x = side * 2.85
        with m.same("hopper pipe"), m.only(0, 2):
            m.hose([[side * 1.55, 0.95, -1.35], [side * 1.55, 2.4, -1.35], [side * 1.45, 2.75, -1.15], [side * 1.0, 2.95, -0.85], [side * 0.8, 2.95, -0.35]], 0.12, "bronze", 8)
        flange(m, [side * 1.55, 1.6, -1.35], [0, 1, 0], 0.12)
    m.tube([-0.95, 0.98, -1.35], [0.95, 0.98, -1.35], 0.50, "red", 14)
    with m.only(0, 2):
        for a in (-0.6, 0.6):
            with m.same("tank strap"):
                m.tube([a - 0.06, 0.98, -1.35], [a + 0.06, 0.98, -1.35], 0.54, "gun", 14)
                m.box([a, 0.42, -1.35], [0.2, 0.45, 0.9], "iron")
        m.lathe([0, 1.44, -1.35], [(0.16, 0), (0.16, 0.14)], "gun", 10, cap="bronze")
        for side in (-1, 1):
            m.hose([[side * 0.95, 0.98, -1.35], [side * 1.25, 0.98, -1.35], [side * 1.55, 0.98, -1.35]], 0.12, "bronze", 8)
    for x, z, paint in ((2.35, -1.60, "red"), (3.05, -1.62, "plain"), (3.62, 1.55, "red"), (-2.35, -1.62, "plain"), (-3.05, -1.60, "red"), (-3.62, 1.55, "plain"), (-2.95, 1.60, "red")):
        barrel(m, x, 0.22, z, paint, 0.32, 0.92)
    with m.only(0):
        parts.ladder(m, [3.86, 0.22, -0.1], [3.78, 3.4, -0.1], 0.45, (0, 0, 1), name="ladder")
        for side in (-1, 1):
            for a in (-0.75, 0.75):
                for z in (-1.0, 0.8):
                    m.lathe([side * 2.85 + a, 3.76, z], [(0.07, -0.05), (0.055, 0.05)], "gun", 5, cap="gun")
    for f in m.faces:       # the enlarged nozzle
        f["normals"] = f["normals"] / np.linalg.norm(f["normals"], axis=1, keepdims=True)
    return m


# ---- Russia ----

def icicles(m, points, name="icicle"):
    """points: (x, y, z, length)."""
    with m.only(0, 1):
        for x, y, z, long in points:
            m.lathe([x, y, z], [(0.0, -long), (long * 0.075, -long * 0.45), (long * 0.13, 0)], "ice", 5)


def drift(m, x, y, z, wide, deep, high, seed=0, name=None):
    """Snow that lies on a ledge: a flat heap with a soft edge."""
    turned = np.linspace(0, 2 * PI, 14, endpoint=False)
    wave = 1 + 0.10 * np.sin(turned * 3 + seed) + 0.06 * np.sin(turned * 5 + seed * 2.3)
    rows = [[[x + np.sin(t) * wide * r * w, y + high * h, z + np.cos(t) * deep * r * w] for t, w in zip(turned, wave)] for r, h in ((1.0, -0.12), (0.97, 0.35), (0.80, 0.80), (0.45, 1.0), (0.001, 1.04))]
    with m.same(name or f"drift {x} {y} {z}"):
        m.sheet(rows, "snow", True, 80, coarse=((0, 2, 4), range(0, 15, 2)))


def winter_tower():
    """Tanks of liquid gas under frost and snow, and on top of them a great snow cannon."""
    m = Fine(1024, 54)
    m.slab(corners(3.95, 3.95, 1.2), 0, 0.5, "concrete", bevel=0.06, inset=0.01)
    m.lathe([0, 0.5, 0], [(3.55, 0), (3.45, 0.5), (3.3, 0.58), (0.6, 0.58)], ["shadow", "shadow", "antiskid"], 24)
    # Four tanks around a thick column.
    y0, high = 1.45, 4.5
    for n in range(4):
        m.place(0, 0, 0, (n + 0.5) * PI / 2)
        with m.same("cold tank" + str(n % 2)):
            paint = "white_tank" if n % 2 else "frosted"
            with m.only(0, 2):
                m.lathe([0, y0, 2.22], [(0.25, -0.42), (0.75, -0.30), (1.12, 0.05), (1.22, 0.45), (1.22, high - 0.45), (1.12, high - 0.05), (0.75, high + 0.30), (0.25, high + 0.42)], [paint], 18, cap="gun")
            with m.only(3):
                m.lathe([0, y0, 2.22], [(1.31, 0.0), (1.31, high - 0.3), (0.3, high + 0.55)], [paint], 12)
            with m.only(0, 2):
                for y in (0.75, high - 0.75):
                    m.lathe([0, y0 + y, 2.22], [(1.22, -0.13), (1.29, -0.10), (1.29, 0.10), (1.22, 0.13)], "team", 18)
                for t in (-0.9, 0.9, PI - 0.9, PI + 0.9):
                    m.tube([np.sin(t) * 0.95, 1.05, 2.22 + np.cos(t) * 0.95], [np.sin(t) * 1.05, y0 + 0.5, 2.22 + np.cos(t) * 1.05], 0.09, "gun", 5, ends=False)
            with m.only(0, 1):
                m.box([0, y0 + 2.0, 3.45], [0.42, 0.62, 0.14], "gun", bevel=0.03)
                m.disc([0, y0 + 2.12, 3.53], [0, 0, 1], 0.13, "white_lamp", 10)
        drift(m, 0, y0 + high + 0.12, 2.22, 0.92, 0.92, 0.38, n % 2, f"cap of snow {n % 2}")
        icicles(m, [(np.sin(t) * 1.27, y0 + 0.64, 2.22 + np.cos(t) * 1.27, 0.30 + 0.28 * np.sin(t * 7) ** 2) for t in np.linspace(-1.5, 1.5, 9)] +
                [(np.sin(t) * 1.27, y0 + high - 0.86, 2.22 + np.cos(t) * 1.27, 0.35 + 0.40 * np.sin(t * 5) ** 2) for t in np.linspace(-1.4, 1.4, 8)])
        drift(m, 0.4, 0.5, 4.35, 0.85, 0.42, 0.26, n, f"foot of snow {n}")
        # The wrapped hoses climb between the tanks.
        m.place(0, 0, 0, n * PI / 2)
        with m.only(0, 2), m.same("cold hose"):
            m.hose([[0, 1.0, 3.0], [0, 1.5, 3.02], [0, 2.4, 2.65], [0, 4.6, 2.55], [0, 5.9, 2.75], [0, 6.6, 2.55], [0, 6.75, 1.9]], 0.27, "wrap", 10)
            m.lathe([0, 0.95, 3.0], [(0.42, 0), (0.42, 0.18), (0.34, 0.26)], "gun", 10)
    m.place()
    m.lathe([0, 1.0, 0], [(1.35, 0), (1.35, 5.4)], "shadow", 16)
    # The platform above, with a rail, snow and icicles.
    m.lathe([0, 0, 0], [(1.3, 6.1), (2.55, 6.42), (2.62, 6.45), (2.62, 6.78), (2.5, 6.86), (1.2, 6.86)], ["shadow", "gun", "team", "team", "antiskid"], 28)
    icicles(m, [(np.sin(t) * 2.58, 6.47, np.cos(t) * 2.58, 0.32 + 0.50 * np.sin(t * 6.3) ** 2) for t in np.linspace(0, 2 * PI, 30, endpoint=False)])
    with m.only(0, 1):
        turned = np.linspace(0.5, 2 * PI - 0.5, 15)
        for h in (0.42, 0.80):
            m.hose([[np.sin(t) * 2.48, 6.86 + h, np.cos(t) * 2.48] for t in turned], 0.028, "gun", 4)
        for t in turned:
            with m.same("post"):
                m.tube([np.sin(t) * 2.48, 6.86, np.cos(t) * 2.48], [np.sin(t) * 2.48, 7.66, np.cos(t) * 2.48], 0.028, "gun", 4, False, ends=False)
    for n, t in enumerate((1.25, 2.6, 4.3)):
        drift(m, np.sin(t) * 2.0, 6.84, np.cos(t) * 2.0, 0.55, 0.42, 0.22, n)
    with m.only(0):
        parts.ladder(m, [0.72, 1.0, -3.32], [0.72, 7.6, -2.62], 0.45, name="ladder")
    m.box([2.95, 1.45, 0.0], [0.7, 0.9, 1.0], "plain", "team", bevel=0.05)
    # The cannon: a turntable, a fork, and a fat drum with cooling fins and a wide mouth.
    m.part = 1
    m.lathe([0, 6.86, 0], [(1.35, 0), (1.35, 0.26), (1.2, 0.34), (0.1, 0.36)], ["gun", "gun", "pale"], 22)
    side_plate = [(-0.75, 7.15), (0.75, 7.15), (0.42, 9.0), (0.0, 9.3), (-0.42, 9.0)]
    for side in (-1, 1):
        a, b = sorted((side * 1.62, side * 1.88))
        with m.same(f"fork{side}"):
            cheek(m, side_plate, a, b, ["plain", "plain", "plain", "plain", "team", "team", "plain"], 0.05)
        with m.only(0, 2), m.same(f"joint{side}"):
            m.tube([side * 1.4, 8.72, 0], [side * 2.02, 8.72, 0], 0.32, "gun", 12)
    m.box([0, 7.25, 0], [3.7, 0.24, 1.5], "shadow", bottom=True, bevel=0.04)
    m.place(0, 8.72, 0, 0, PI / 2 - 0.24)
    m.lathe([0, 0, 0], [(0.35, -1.95), (0.85, -1.85), (1.16, -1.45), (1.20, -1.2), (1.20, 1.25), (1.12, 1.45), (1.32, 2.0), (1.62, 2.55), (1.62, 2.72), (1.50, 2.72)],
            ["gun", "team", "team", "frosted", "frosted", "gun", "white_tank", "white_tank", "team", "gun"], 24)
    m.lathe([0, 0, 0], [(1.50, 2.72), (1.16, 2.0), (1.02, 1.5)], "ice", 24)
    m.lathe([0, 0, 0], [(1.02, 1.5), (0.0, 1.5)], "dark", 20)
    m.disc([0, -1.95, 0], [0, -1, 0], 0.35, "mesh", 12)
    with m.only(0, 2):
        for y in np.linspace(-1.0, 1.05, 7):
            with m.same("fin"):
                m.lathe([0, y, 0], [(1.18, -0.05), (1.50, -0.03), (1.50, 0.03), (1.18, 0.05)], "pale", 24)
        with m.only(0, 1):
            for n in range(9):     # the blades behind the mouth, and the ring of fine jets
                t = n * 2 * PI / 9
                with m.same("blade"):
                    p, q = np.array([np.sin(t), 0, np.cos(t)]), np.array([np.cos(t), 0, -np.sin(t)])
                    m.face([p * 0.2 + UP * 1.62, p * 0.98 - q * 0.22 + UP * 1.56, p * 0.98 + q * 0.22 + UP * 1.80, p * 0.2 + q * 0.08 + UP * 1.70], "blade")
            for n in range(16):
                t = n * PI / 8
                with m.same("jet"):
                    m.tube([np.sin(t) * 1.56, 2.68, np.cos(t) * 1.56], [np.sin(t) * 1.50, 2.90, np.cos(t) * 1.50], 0.055, "brass", 6)
        m.lathe([0, 0, 0], [(0.30, 1.5), (0.30, 1.95), (0.0, 2.2)], ["gun", "team"], 12)
    m.place()
    # Snow on its back, icicles under its mouth.
    drift(m, 0, 10.05, -0.15, 0.50, 1.00, 0.30, 1.0)
    icicles(m, [(np.sin(t) * 1.56, 8.72 + 0.62 - np.cos(t) * 1.50, 2.62 + 0.24 * np.cos(t) * 1.5, 0.30 + 0.45 * np.sin(t * 6) ** 2) for t in np.linspace(-0.9, 0.9, 9)])
    with m.only(0, 2):
        for side in (-1, 1):
            with m.same("top hose"):
                m.hose([[side * 0.75, 7.2, -0.9], [side * 0.8, 7.55, -1.5], [side * 0.7, 8.2, -1.95], [side * 0.45, 8.45, -1.7]], 0.17, "wrap", 8)
    m.part = 0
    return m


# ---- China ----

def firework_battery():
    """Twelve boxes of red lacquer full of paper rockets, that rise like the pipes of an organ on a turning stage."""
    m = Fine(1024, 55)
    m.slab(corners(3.95, 3.95, 0.5), 0, 0.28, "paving", "team", bevel=0.05)
    m.slab(corners(3.7, 3.7, 0.5), 0.28, 0.85, "paving", bevel=0.05)
    with m.only(0, 2):
        for n in range(2):
            m.box([0, 0.33 + 0.14 * n, 3.86 - 0.12 * n], [1.9, 0.28 + 0.28 * n, 0.18], "paving", bevel=0.03)
    # The railing: posts of stone, and red bars between them.
    top = 0.85
    spots = [(-3.5, 3.5), (-1.15, 3.5), (1.15, 3.5), (3.5, 3.5), (3.5, 1.2), (3.5, -1.2), (3.5, -3.5), (-3.5, -3.5), (-3.5, -1.2), (-3.5, 1.2)]
    spots = [(np.sign(x) * min(abs(x), 3.45), z) if abs(x) > 3 and abs(z) > 3 else (x, z) for x, z in spots]
    spots = [(x * 0.96, z * 0.96) if abs(x) > 3 and abs(z) > 3 else (x, z) for x, z in spots]
    for x, z in spots:
        with m.same("stone post"):
            m.box([x, top + 0.38, z], [0.26, 0.76, 0.26], "paving", bevel=0.03)
            with m.only(0, 2):
                m.box([x, top + 0.86, z], [0.34, 0.16, 0.34], "leaf_gold", bevel=0.04, taper=(0.5, 0.5))
    for a, b in ((0, 1), (2, 3), (3, 4), (4, 5), (5, 6), (7, 8), (8, 9), (9, 0)):
        p, q = np.array([spots[a][0], 0, spots[a][1]]), np.array([spots[b][0], 0, spots[b][1]])
        with m.only(0, 2):
            m.tube(p + UP * (top + 0.62), q + UP * (top + 0.62), 0.055, "lacquer", 4, False, ends=False)
        with m.only(0, 1):
            m.tube(p + UP * (top + 0.20), q + UP * (top + 0.20), 0.045, "lacquer", 4, False, ends=False)
            for t in np.linspace(0, 1, 6)[1:-1]:
                m.tube(p + (q - p) * t + UP * (top + 0.20), p + (q - p) * t + UP * (top + 0.62), 0.03, "leaf_gold", 4, False, ends=False)
        with m.only(3):
            m.tube(p + UP * (top + 0.45), q + UP * (top + 0.45), 0.10, "lacquer", 4, False, ends=False)
    # The stage: a broad ring in the colour of the side.
    m.lathe([0, 0.85, 0.75], [(2.72, 0), (2.68, 0.06), (2.22, 0.06), (2.18, 0)], ["gun", "team", "gun"], 28)
    # The shelter behind, with a roof whose corners turn up.
    m.box([0, 1.85, -2.85], [4.3, 2.0, 1.15], "lacquer", bevel=0.04)
    with m.only(0, 2):
        for x in (-1.25, 1.25):
            with m.same("round window"):
                m.tube([x, 1.95, -3.40], [x, 1.95, -3.50], 0.62, "leaf_gold", 18)
                m.disc([x, 1.95, -3.51], [0, 0, -1], 0.52, "lit", 18)
        m.box([0, 1.0, -3.44], [4.36, 0.30, 0.10], "team", bevel=0.02)
        m.box([0, 1.95, -3.44], [0.16, 1.8, 0.08], "leaf_gold", bevel=0.02)
    for x in (-2.35, 2.35):
        for z in (-2.05, -3.4):
            with m.same("pillar"):
                m.tube([x, 0.85, z], [x, 3.05, z], 0.13, "lacquer", 10, ends=False)
                with m.only(0, 1):
                    m.lathe([x, 0.85, z], [(0.21, 0), (0.21, 0.14), (0.14, 0.2)], "paving", 10)
    with m.only(0, 2):
        for z in (-2.05, -3.4):
            with m.same("lintel"):
                m.box([0, 2.95, z], [5.0, 0.24, 0.20], "team", bottom=True, bevel=0.03)
        for x in (-1.45, 1.45):
            with m.same("shelter window"):
                m.box([x, 2.0, -2.26], [0.95, 0.95, 0.08], "leaf_gold", bevel=0.02)
                m.face([[x - 0.42, 1.58, -2.215], [x + 0.42, 1.58, -2.215], [x + 0.42, 2.42, -2.215], [x - 0.42, 2.42, -2.215]], "lit")
        m.box([0, 1.65, -2.26], [0.95, 1.6, 0.10], "gun", bevel=0.03)
        for x in (-2.35, 2.35):
            with m.same("paper lantern"):
                m.lathe([x, 2.28, -1.72], [(0.09, 0), (0.22, 0.10), (0.25, 0.23), (0.22, 0.36), (0.09, 0.46)], ["lantern"], 12, cap="leaf_gold")
                m.tube([x, 2.7, -1.72], [x, 3.0, -1.80], 0.02, "gun", 4, ends=False)
    tiled_roof(m, 0, 3.12, -2.72, 5.7, 2.35, 0.95, "shelter roof")
    # The rack turns: three steps of boxes that fan out.
    # All of it is made a tenth smaller around its ring, so that it clears the railing and the shelter.
    def smaller():
        middle = np.array([0, 0.85, 0.75])
        m.at, m.way = middle + (m.at - middle) * 0.9, m.way * 0.9

    m.part = 1
    smaller()
    m.lathe([0, 0.85, 0.75], [(2.15, 0.02), (2.15, 0.24), (2.05, 0.30), (0.1, 0.30)], ["gun", "leaf_gold", "wood"], 26)
    lean = 0.62
    steps = [(1.35, 1.35), (0.55, 2.10), (-0.25, 2.85)]     # z from the ring, and height, of the middle of each row
    for side in (-1, 1):
        a, b = sorted((side * 1.25, side * 1.45))
        with m.same(f"side of the rack{side}"):
            cheek(m, [(-1.35 + 0.75, 1.12), (1.55 + 0.75, 1.12), (1.45 + 0.75, 1.45), (-0.55 + 0.75, 3.0), (-1.05 + 0.75, 3.0)], a, b, ["lacquer", "lacquer", "lacquer", "lacquer", "team", "lacquer", "lacquer"], 0.03)
    size, long = 0.96, 1.45
    for j, (z, y) in enumerate(steps):
        for i in range(4):
            stand(m, (i - 1.5) * (1.02 + 0.03 * j), y, z + 0.75 - 0.35, 0, lean, -(i - 1.5) * 0.13)
            smaller()
            with m.same("box"):
                m.box([0, long / 2 - 0.5, 0], [size, long, size], "lacquer", "gun", bottom=True, bevel=0.035)
                with m.only(0, 2):
                    m.box([0, long - 0.56, 0], [size + 0.07, 0.13, size + 0.07], "leaf_gold", "gun", bottom=True, bevel=0.025)
            end = long - 0.49
            with m.only(2, 3), m.same(f"grid{(i + j) % 3}"):
                m.box([0, end + 0.33, 0], [0.90, 0.66, 0.90], "paper", "rocket_grid", taper=(0.95, 0.95))
            for k in range(9):
                a, b = (k % 3 - 1) * 0.285, (k // 3 - 1) * 0.285
                for level, sides in ((0, 9), (1, 6)):
                    with m.only(level):
                        with m.same(f"tube{level}"):
                            m.lathe([a, end - 0.02, b], [(0.115, 0), (0.115, 0.34)], "paper", sides)
                        with m.same(f"tip{level} {(k + i + j) % 6}"):
                            m.lathe([a, end - 0.02, b], [(0.135, 0.34), (0.08, 0.50), (0.0, 0.66)], f"tip{(k + i + j) % 6}", sides)
    m.place()
    smaller()
    with m.only(0, 1):
        for x in (-0.55, 0.55):     # props that hold the highest row from behind
            with m.same("prop"):
                m.tube([x, 1.15, -1.05], [x, 2.55, -0.45], 0.08, "leaf_gold", 8, ends=False)
    m.place()
    m.part = 0
    # Crates with more rockets beside the stage.
    with m.only(0, 2):
        for x, z, a in ((3.0, -2.2, 0.2), (-3.05, -2.2, -0.15)):
            m.place(x, 0.85, z, a)
            with m.same("crate"):
                m.box([0, 0.26, 0], [0.62, 0.52, 0.9], "lacquer", "wood", bevel=0.03)
    m.place()
    for f in m.faces:
        f["normals"] = f["normals"] / np.linalg.norm(f["normals"], axis=1, keepdims=True).clip(1e-9)
    return m


# ---- Egypt ----

def sloped(m, half0, half1, y0, y1, material, sides=4, bevel=0.0, top=None):
    """A storey of a tower, with 4 or 8 sides. half: from the middle to a wall."""
    k, turned = 1 / np.cos(PI / sides), PI / sides
    m.slab(ring(sides, half0 * k, turned), y0, y1, material, top, high=ring(sides, half1 * k, turned), bevel=bevel, bottom=True)


def pharos():
    """A lighthouse in three steps, square, eight-sided and round, and at its top a mirror that throws fire."""
    m = Fine(1024, 56)
    sloped(m, 4.95, 4.85, 0, 0.55, "limestone", bevel=0.06)
    sloped(m, 4.35, 4.25, 0.55, 1.15, "limestone", bevel=0.06)
    # The square storey.
    sloped(m, 3.45, 3.0, 1.15, 7.6, "limestone")
    sloped(m, 3.62, 3.58, 1.15, 1.65, "carved", bevel=0.04)
    sloped(m, 3.12, 3.32, 7.35, 7.65, "carved", bevel=0.03)
    sloped(m, 3.40, 3.40, 7.65, 7.95, "carved", bevel=0.04, top="team")
    for n in range(4):
        m.place(0, 0, 0, n * PI / 2)
        wall = lambda y: 3.45 - 0.45 * (y - 1.15) / 6.45
        for x in (-1.45, 0, 1.45):
            for y in (3.0, 5.3):
                if n or x or y > 4:
                    m.at = m.way @ np.array([x, 0, 0.0])
                    arched(m, 0.55, 1.15, y, wall(y + 0.4), "lit" if (n + y > 5) or x == 0 else "black", "carved", 0.12, 0.12, "slit" + str((n + y > 5) or x == 0))
        m.place(0, 0, 0, n * PI / 2)
        with m.same("belt"):
            m.box([0, 4.72, wall(4.72) - 0.02], [6.3, 0.22, 0.22], "carved", bottom=True, bevel=0.03)
        # Small lamps of copper at the corners of the terrace.
        m.place(0, 0, 0, (n + 0.5) * PI / 2)
        with m.same("corner"):
            m.box([0, 8.25, 4.15], [0.62, 0.62, 0.62], "carved", bevel=0.05)
            with m.only(0, 2):
                m.lathe([0, 8.56, 4.15], [(0.30, 0), (0.18, 0.12), (0.16, 0.32), (0.36, 0.58), (0.30, 0.60)], "old_copper", 10, cap="fire")
                tongue2(m, 0, 9.12, 4.15, 0.42, 0.16)
            with m.only(3):
                m.lathe([0, 8.5, 4.15], [(0.3, 0), (0.0, 0.9)], "fire", 4)
        with m.only(0, 2):
            m.place(0, 0, 0, n * PI / 2)
            with m.same("parapet"):
                m.box([0, 8.17, 3.22], [5.3, 0.46, 0.22], "carved", bevel=0.03)
    # The storey with eight sides.
    m.place()
    sloped(m, 2.42, 2.12, 7.95, 12.0, "limestone", 8)
    sloped(m, 2.55, 2.50, 7.95, 8.35, "carved", 8, bevel=0.03)
    sloped(m, 2.22, 2.42, 11.8, 12.05, "carved", 8, bevel=0.03)
    sloped(m, 2.48, 2.48, 12.05, 12.32, "carved", 8, bevel=0.03, top="team")
    for n in range(8):
        m.place(0, 0, 0, n * PI / 4)
        arched(m, 0.62, 1.55, 9.35, 2.42 - 0.30 * 2.1 / 4.05 + 0.03, "lit" if n % 2 == 0 else "black", "carved", 0.12, 0.12, "tall slit" + str(n % 2))
        with m.only(0, 1), m.same("ledge"):
            m.box([0, 12.45, 2.32], [1.5, 0.26, 0.16], "carved", bevel=0.03)
    # The round storey with ribs of copper.
    m.place()
    m.lathe([0, 0, 0], [(1.62, 12.32), (1.62, 12.6), (1.46, 12.7), (1.40, 13.8), (1.62, 14.05), (2.16, 14.22), (2.16, 14.52), (2.06, 14.6), (0.2, 14.6)], ["carved", "carved", "limestone", "carved", "carved", "team", "team", "old_copper"], 24)
    with m.only(0, 2):
        for n in range(8):
            m.place(0, 0, 0, (n + 0.5) * PI / 4)
            with m.same("copper rib"):
                m.box([0, 13.25, 1.44], [0.16, 1.4, 0.16], "old_copper", bevel=0.02)
        m.place()
    # The lantern is open: six thin pillars, a ring, and ribs that meet in a point, so that the fire is seen from above.
    for n in range(6):
        m.place(0, 0, 0, (n + 0.5) * PI / 3)
        with m.same("pillar"):
            m.tube([0, 14.6, 1.96], [0, 17.3, 1.96], 0.085, "old_copper", 8, ends=False)
            with m.only(0, 1):
                m.lathe([0, 14.6, 1.96], [(0.17, 0), (0.17, 0.10), (0.09, 0.2)], "carved", 8)
        with m.same("crown"):
            with m.only(0, 1):
                m.hose([[0, 17.4, 1.98], [0, 17.75, 1.80], [0, 18.15, 1.32], [0, 18.5, 0.70], [0, 18.75, 0.2]], 0.075, "old_copper", 6)
            with m.only(2, 3):
                m.hose([[0, 17.4, 1.98], [0, 18.1, 1.38], [0, 18.75, 0.2]], 0.085, "old_copper", 4)
    m.place()
    with m.only(0, 1):
        turned = np.linspace(0, 2 * PI, 25)
        for h in (0.35, 0.62):
            m.hose([[np.sin(t) * 1.96, 14.6 + h, np.cos(t) * 1.96] for t in turned], 0.028, "old_copper", 4)
    m.lathe([0, 0, 0], [(1.82, 17.28), (2.12, 17.28), (2.12, 17.46), (2.04, 17.52), (1.82, 17.52), (1.82, 17.28)], ["old_copper", "old_copper", "team", "team", "old_copper"], 24)
    m.lathe([0, 0, 0], [(0.30, 18.6), (0.40, 18.68), (0.30, 18.85), (0.10, 19.1), (0.05, 19.45)], ["old_copper", "team", "old_copper"], 14, cap="leaf_gold")
    # The way in: a ramp, and a gate with a round top.
    m.box([0, 0.42, 4.55], [1.7, 0.75, 0.75], "carved", bevel=0.04, taper=(1, 0.5), shift=(0, -0.18))
    m.box([0, 2.15, 3.42], [1.9, 2.1, 0.7], "carved", bevel=0.05)
    m.box([0, 3.28, 3.42], [2.2, 0.20, 0.95], "team", bottom=True, bevel=0.03)
    arched(m, 1.0, 1.75, 1.18, 3.78, "wood", "old_copper", 0.10, 0.10, "gate")
    with m.only(0, 2):
        for x in (-1.6, 1.6):
            with m.same("ground bowl"):
                m.lathe([x, 1.15, 3.95], [(0.22, 0), (0.12, 0.10), (0.10, 0.62), (0.30, 0.85), (0.26, 0.86)], "old_copper", 10, cap="fire")
    # The mirror, in a fork on its own turntable, with the fire in front of it.
    m.part = 1
    m.lathe([0, 14.6, 0], [(1.45, 0.02), (1.45, 0.18), (1.30, 0.24), (0.1, 0.24)], ["gun", "old_copper", "gun"], 20)
    for side in (-1, 1):
        with m.same("mirror fork"):
            m.box([side * 1.50, 15.5, -0.35], [0.13, 1.45, 0.34], "old_copper", bevel=0.02)
    with m.only(0, 2):
        m.box([0, 14.85, -0.35], [3.1, 0.18, 0.40], "old_copper", bottom=True, bevel=0.02)
    m.place(0, 16.05, -0.85, 0, PI / 2 - 0.10)
    radius, deep = 1.40, 0.66
    for first, last, part in ((0, 2, (0.0, 0.25, 0.5, 0.75, 1.0)), (3, 3, (0.0, 0.6, 1.0))):
        with m.only(first, last):
            m.lathe([0, -0.07, 0], [(max(radius * t, 1e-3), deep * t * t) for t in part], "old_copper", 24)
            m.lathe([0, 0, 0], [(max(radius * t, 1e-3), deep * t * t) for t in part[::-1]], "sun_mirror", 24)
    m.lathe([0, deep, 0], [(radius, -0.09), (radius * 1.06, -0.05), (radius * 1.06, 0.05), (radius * 0.98, 0.04)], "leaf_gold", 24)
    m.place()
    with m.only(0, 2):
        m.lathe([0, 14.8, 0.72], [(0.12, 0), (0.08, 0.50), (0.32, 0.78), (0.27, 0.78)], "gun", 10, cap="fire")
    tongue2(m, 0, 15.52, 0.72, 1.0, 0.32)
    m.part = 0
    return m


def tongue2(m, x, y, z, high, wide):
    """An orange flame, for the buildings whose red paint stays red."""
    with m.same(f"tongue {high}"):
        rows = [[[x + np.sin(t) * wide * r, y + h * high, z + np.cos(t) * wide * r] for t in np.linspace(0, 2 * PI, 8, endpoint=False)] for h, r in ((0, 0.55), (0.25, 1.0), (0.6, 0.55), (1.0, 0.02))]
        m.sheet(rows, "fire", True, 80)


# ---- North Korea ----

WIDE, DEEP = 5.80, 4.80
PORTAL = 0.40      # the hill leaves this angle free on both sides of its front


def slope(t):
    """How high the hill is at a share of the way from its foot to its middle."""
    return np.interp(t, [0, 0.05, 0.13, 0.22, 0.34, 0.50, 0.72, 1.0], [0, 1.15, 2.0, 2.45, 3.35, 3.95, 4.35, 4.5])


def ground(angle, t):
    """A place on the hill."""
    s, c = np.sin(angle), np.cos(angle)
    foot = (abs(s / WIDE) ** 3.2 + abs(c / DEEP) ** 3.2) ** (-1 / 3.2)
    # Steps of rock with ledges between them, broken by clefts.
    here = np.array([[s * foot * (1 - t), t * 9.0, c * foot * (1 - t)]])
    rough, broken = noise(here, 1.7, 141)[0] - 0.5, lattice(np.round(np.array([[angle * 40, t * 100, 1]])).astype(int), 142)[0] - 0.5
    steep = np.interp(t, [0, 0.04, 0.35, 0.6, 1], [0.3, 1, 1, 0.35, 0])
    far = foot * (1 - t) - steep * (0.42 + 1.15 * rough + 0.40 * broken) * (1 if t > 0 else 0.4)
    high = slope(t) + (0.95 * rough + 0.42 * broken) * steep * (t > 0) * min(1, t * 9 + 0.25)
    return np.array([s * far, high, c * far])


def pine(m, x, y, z, high, name="pine"):
    """A small pine, bent by the wind."""
    stand(m, x, y, z, x * 1.7 + z, 0.05, 0.05)
    with m.same(name + str(high)):
        with m.only(0, 2):
            m.lathe([0, -0.1, 0], [(0.09, 0), (0.05, high * 0.6)], "bark", 6)
        with m.only(0, 2):
            for k, (low, r, tall) in enumerate(((0.26, 0.30, 0.38), (0.48, 0.235, 0.32), (0.69, 0.16, 0.33))):
                m.lathe([0, 0, 0], [(0.05, high * (low + 0.05)), (high * r, high * low), (high * r * 0.55, high * (low + tall * 0.42)), (0.0, high * (low + tall))], "needles", 7)
        with m.only(3):
            m.lathe([0, 0, 0], [(high * 0.31, high * 0.24), (0, high * 1.03)], "needles", 5)
    m.place()


def tunnel_gun():
    """A hill with a tunnel for soldiers, and above its mouth a cupola of armour with one long gun."""
    m = Fine(1024, 57)
    # The hill, open in front where the portal stands.
    turned = np.linspace(PORTAL, 2 * PI - PORTAL, 57)
    shares = [0, 0.05, 0.09, 0.13, 0.18, 0.22, 0.28, 0.34, 0.42, 0.50, 0.61, 0.72, 0.86, 1.0]
    grid = np.array([[ground(a, t) for a in turned] for t in shares])
    grid[:, 1:-1:2] = grid[:, 1:-1:2] * 0.35 + (grid[:, :-2:2] + grid[:, 2::2]) * 0.325      # so that the coarse hill is almost the same
    grid[2:-1:2] = grid[2:-1:2] * 0.35 + (grid[1:-2:2] + grid[3::2]) * 0.325
    m.sheet(grid, "hillside", False, 32, coarse=((0, 1, 3, 5, 7, 9, 11, 13), range(0, 57, 2)))
    # Rocks at its foot and in its slopes.
    with m.only(0, 2):
        for n, (a, t, size) in enumerate(((0.95, 0.0, 0.6), (1.25, 0.0, 0.45), (1.9, 0.0, 0.75), (2.6, 0.0, 0.6), (3.6, 0.0, 0.7), (4.4, 0.0, 0.55), (4.65, 0.0, 0.42), (5.25, 0.0, 0.8), (1.35, 0.24, 0.5), (4.9, 0.26, 0.55), (2.9, 0.30, 0.55))):
            spot = ground(a, t)
            keep = lambda v, most: float(np.clip(v, -most, most))
            stand(m, keep(spot[0], WIDE - size * 0.75), max(0.0, spot[1] - 0.25) if t > 0.1 else 0, keep(spot[2], DEEP - size * 0.75), n * 1.3, 0.12, 0.1)
            with m.same("rock" + str(n)):
                shape = ring(7, size * 0.72, 0.3 * (n % 2))
                m.slab([(x * (1 + 0.15 * np.sin(k * 2.1)), z) for k, (x, z) in enumerate(shape)], -0.1, size * 1.05, "hillside", high=[(x * 0.55 + 0.08, z * 0.6) for x, z in shape], bevel=0.05)
    m.place()
    # The portal: two piers, a lintel, a roof slab, and the tunnel that goes into the dark.
    front, back, half, top = 4.45, 0.2, 1.55, 3.15
    for side in (-1, 1):
        a, b = sorted((side * half, side * 2.55))
        with m.same(f"pier{side}"):
            m.box([(a + b) / 2, 1.95, (front - 0.9)], [b - a, 3.9, 1.8], "concrete", bevel=0.07)
        with m.same(f"wing{side}"):      # walls that hold back the hill
            near, far = 2.5, 4.15
            m.solid([[(side * near, 0, 4.42), (side * far, 0, 4.62), (side * far, 1.25, 4.50), (side * near, 3.1, 4.30)][::side],
                     [(side * near, 3.1, 4.30), (side * far, 1.25, 4.50), (side * far, 1.25, 3.6), (side * near, 3.1, 3.6)][::side],
                     [(side * far, 0, 4.62), (side * far, 0, 3.6), (side * far, 1.25, 3.6), (side * far, 1.25, 4.50)][::side]], "concrete", bevel=0.05)
    m.box([0, 3.72, front - 0.85], [5.3, 1.14, 1.9], "concrete", "concrete", bottom=True, bevel=0.08)
    m.box([0, 3.75, front + 0.14], [4.3, 0.42, 0.12], "team", bevel=0.03)
    m.box([0, 4.15, 1.55], [5.0, 0.85, 3.2], "concrete", bevel=0.08)
    with m.only(0, 2):
        for x in (-2.0, 2.0):
            m.box([x, 4.40, front - 0.5], [0.9, 0.35, 0.8], "team", bevel=0.05)
    for wall in ([[-half, 0, front], [-half, 0, back], [-half, top, back], [-half, top, front]][::-1][::-1], [[half, 0, back], [half, 0, front], [half, top, front], [half, top, back]],
                 [[-half, top, front], [-half, top, back], [half, top, back], [half, top, front]], [[-half, 0, back], [half, 0, back], [half, top, back], [-half, top, back]],
                 [[-half, 0.05, front + 0.3], [half, 0.05, front + 0.3], [half, 0.05, back], [-half, 0.05, back]]):
        m.face(wall, "tunnel")
    with m.only(0, 2):
        for z in (3.9, 3.0, 2.1, 1.2):
            for side in (-1, 1):
                with m.same("tunnel lamp"):
                    m.box([side * 1.50, 2.42, z], [0.16, 0.20, 0.40], "lit_lamp", bottom=True)
            with m.only(0, 1), m.same("frame"):
                m.box([0, top - 0.08, z - 0.45], [3.05, 0.16, 0.14], "gun", bottom=True)
    # The door stands open against the wall, on two hinges, and a rail lies in the floor.
    m.place(1.62, 0, front + 0.06, -0.06)
    m.box([1.22, 1.55, 0.16], [2.35, 2.95, 0.20], "steel", bottom=True, bevel=0.05)
    with m.only(0, 2):
        for y in (0.65, 1.55, 2.45):
            with m.same("door bar"):
                m.box([1.22, y, 0.29], [2.15, 0.16, 0.08], "gun", bottom=True, bevel=0.02)
        for x in (0.25, 2.19):
            with m.same("door edge"):
                m.box([x, 1.55, 0.29], [0.14, 2.75, 0.08], "gun", bottom=True, bevel=0.02)
        for y in (0.55, 2.55):
            m.tube([0.0, y - 0.22, 0.14], [0.0, y + 0.22, 0.14], 0.11, "gun", 8)
        with m.only(0, 1):
            m.hose([[1.22 + np.cos(t) * 0.26, 2.0 + np.sin(t) * 0.26, 0.40] for t in np.linspace(0, 2 * PI, 13)], 0.035, "gun", 5)
            m.tube([1.22, 2.0, 0.2], [1.22, 2.0, 0.42], 0.05, "gun", 6)
    m.place()
    m.box([0, 0.06, front + 0.25], [3.3, 0.12, 0.45], "caution", bevel=0.03)
    with m.only(0, 2):
        for x in (-2.05,):
            m.lathe([x, 2.75, front + 0.10], [(0.0, -0.18), (0.14, -0.05), (0.14, 0.1), (0.0, 0.2)], ["lamp", "gun", "gun"], 8)
        for n, (x, y) in enumerate(((-2.75, 0.16), (-3.35, 0.16), (-3.05, 0.42), (-2.45, 0.42))):
            with m.same("sack"):
                m.box([x, y, 4.70], [0.62, 0.28, 0.40], "canvas", bevel=0.09)
    # The collar of the cupola.
    middle = [0, 0, 1.55]
    m.lathe(middle, [(2.15, 4.2), (2.08, 4.72), (1.95, 4.85), (1.2, 4.85)], ["concrete", "concrete", "gun"], 26)
    bolts_at(m, middle, 4.85, 2.0, 18)
    m.part = 1
    m.lathe(middle, [(1.88, 4.86), (1.88, 5.10), (1.6, 5.14)], "gun", 26)
    eight = lambda r: [(x, z + 1.55) for x, z in ring(8, r, PI / 8)]
    m.slab(eight(1.86), 5.08, 5.72, "plain", high=eight(1.78), bevel=0.05)
    m.slab(eight(1.80), 5.72, 6.38, "team", high=eight(1.12), bevel=0.05)
    m.slab(eight(1.10), 6.36, 6.60, "plain", high=eight(0.98), bevel=0.05)
    m.box([0, 5.68, 1.55 + 1.45], [1.35, 0.86, 1.0], "plain", "team", bottom=True, bevel=0.09, taper=(0.8, 0.75))
    with m.only(0, 2):
        parts.hatch(m, -0.42, 6.60, 1.35, 0.34, "hatch")
        m.box([0.62, 6.55, 1.75], [0.34, 0.34, 0.40], "pale", bevel=0.04)
        m.face([[0.48, 6.56, 1.955], [0.76, 6.56, 1.955], [0.76, 6.68, 1.955], [0.48, 6.68, 1.955]], "lens")
        for side in (-1, 1):
            m.box([side * 1.78, 5.45, 1.4], [0.36, 0.42, 1.0], "pale", bevel=0.05)
    parts.aerial(m, 0.75, 6.35, 0.75, 0.9)
    m.part = 2
    y = 5.72
    rows = [(0.36, 3.2), (0.34, 4.35), (0.25, 4.45), (0.21, 7.05), (0.19, 7.15)]
    m.sheet([[[r * np.cos(t), y + r * np.sin(t), z] for t in np.linspace(0, 2 * PI, 14, endpoint=False)] for r, z in rows], "plain", True, 40)
    m.tube([0, y, 7.1], [0, y, 7.75], 0.31, "gun", 12)
    m.disc([0, y, 7.76], [0, 0, 1], 0.16, "black", 10)
    with m.only(0, 2):
        for z in (7.25, 7.5):
            with m.same("brake"):
                m.box([0, y, z], [0.68, 0.22, 0.12], "black", bottom=True)
        with m.same("band"):
            m.tube([0, y, 4.0], [0, y, 4.22], 0.40, "gun", 14)
        m.tube([0, y, 5.6], [0, y, 5.72], 0.26, "gun", 14)
    m.part = 0
    # Pines on the shoulders of the hill, below the reach of the gun.
    for n, (a, t, high) in enumerate(((1.05, 0.22, 1.9), (1.45, 0.36, 1.5), (1.95, 0.20, 2.0), (2.45, 0.32, 1.5), (2.95, 0.19, 1.9), (3.45, 0.34, 1.5), (3.95, 0.21, 2.0), (4.45, 0.33, 1.5), (4.95, 0.20, 1.9), (0.72, 0.20, 1.5), (5.45, 0.24, 1.5), (5.60, 0.10, 1.5))):
        spot = ground(a, t)
        pine(m, spot[0], spot[1] - 0.12, spot[2], high)
    with m.only(0, 1):      # tufts of grass
        for n in range(26):
            spot = ground(0.55 + n * 0.205, 0.25 + 0.55 * ((n * 0.618) % 1))
            if np.hypot(spot[0], spot[2] - 1.55) > 2.4 and not (abs(spot[0]) < 2.7 and spot[2] > 0):
                with m.same("tuft"):
                    m.lathe(spot - UP * 0.08, [(0.22, 0), (0.0, 0.36)], "needles", 5)
    return m


def bolts_at(m, middle, y, radius, count):
    with m.only(0):
        for x, z in ring(count, radius):
            with m.same("collar bolt"):
                m.lathe([middle[0] + x, y, middle[2] + z], [(0.07, 0), (0.05, 0.07)], "gun", 5, cap="gun")


# ---- Iran ----

def falcon(m, x, y, z, angle, spread=False, large=1.0):
    """A small drone with the shape of a falcon. It sits with its wings folded, or holds them out. y: what it stands on."""
    m.place(x, y, z, angle, -0.35 if not spread else -0.12)
    m.way = m.way * large
    with m.same("falcon" + str(spread)):
        body = [(-0.62, 0.03, 0.13, 0.04), (-0.36, 0.12, 0.10, 0.11), (-0.05, 0.21, 0.14, 0.20), (0.20, 0.19, 0.17, 0.19), (0.36, 0.13, 0.25, 0.13), (0.50, 0.11, 0.27, 0.115), (0.64, 0.012, 0.20, 0.012)]
        with m.only(0, 1):
            m.loft([parts.section(parts.oval(w, h, 8), at, 0, 0.17 + up) for at, w, up, h in body], "drone_grey", ends=False)
            m.tube([0.05, -0.08, 0.05], [0.05, 0.22, 0.05], 0.018, "gun", 4, ends=False)
            m.tube([-0.05, -0.08, 0.05], [-0.05, 0.22, 0.05], 0.018, "gun", 4, ends=False)
            m.tube([0, 0.43, 0.50], [0, 0.42, 0.57], 0.045, "lens", 6)
        with m.only(2, 3):
            m.solid([[(-0.15, 0.30, -0.05), (0, 0.18, 0.1), (0, 0.42, 0.6), (0, 0.5, 0.1)], [(0.15, 0.30, -0.05), (0, 0.5, 0.1), (0, 0.42, 0.6), (0, 0.18, 0.1)], [(-0.15, 0.30, -0.05), (0, 0.5, 0.1), (0.15, 0.30, -0.05), (0, 0.24, -0.6)]], "drone_grey")
        # The fan of the tail.
        with m.only(0, 2):
            for points in ([[-0.05, 0.30, -0.45], [0.05, 0.30, -0.45], [0.20, 0.28, -0.88], [-0.20, 0.28, -0.88]],):
                m.face(points, "drone_grey")
                m.face([[p[0], p[1] - 0.02, p[2]] for p in points[::-1]], "gun")
        for side in (-1, 1):
            if spread:
                wing = [(0.10, 0.36, 0.22), (0.55, 0.44, 0.30), (1.15, 0.50, 0.02), (1.42, 0.50, -0.38), (0.75, 0.42, -0.16), (0.10, 0.34, -0.22)]
            else:
                wing = [(0.10, 0.46, 0.24), (0.27, 0.40, 0.22), (0.38, 0.24, -0.10), (0.22, 0.26, -0.84), (0.08, 0.38, -0.66), (0.05, 0.48, -0.10)]
            above = [(side * a, b, c) for a, b, c in wing][::side]
            m.face(above, "drone_grey")
            with m.only(0, 2):
                m.face([(a, b - 0.025, c) for a, b, c in above[::-1]], "gun")
    m.place()


def perch(m, angle, y, wall, long, sits=True):
    """A pole out of the wall with a bar across its end, and who sits on it."""
    m.place(0, 0, 0, angle)
    with m.only(0, 2), m.same(f"perch {long}"):
        m.tube([0, y, wall - 0.1], [0, y, wall + long], 0.045, "gun", 5)
        with m.only(0, 1):
            m.tube([-0.26, y + 0.02, wall + long - 0.06], [0.26, y + 0.02, wall + long - 0.06], 0.04, "bark", 5)
            m.tube([0, y - 0.32, wall - 0.04], [0, y - 0.03, wall + long * 0.7], 0.03, "gun", 4, False, ends=False)
    if sits:
        at = wall + long - 0.06
        falcon(m, np.sin(angle) * at, y + 0.13, np.cos(angle) * at, angle, large=1.0)


def falcon_loft():
    """A round tower of pale brick, after the old pigeon towers of Isfahan. Grey drones like falcons sit in it and on it."""
    m = Fine(1024, 58)
    m.slab(ring(16, 3.95, PI / 16), 0, 0.35, "pale_brick", "carved", bevel=0.05)
    wall = lambda y: 2.95 - 0.30 * (y - 0.35) / 6.35
    m.lathe([0, 0, 0], [(3.12, 0.35), (3.12, 0.85), (2.95, 0.98)], "carved", 28)
    m.lathe([0, 0, 0], [(wall(0.9), 0.9), (wall(6.75), 6.75)], "pale_brick", 28)
    # The wider top on two rows of brackets.
    m.lathe([0, 0, 0], [(2.62, 6.7), (2.86, 6.95), (2.86, 7.1), (3.12, 7.35), (3.12, 7.72)], ["carved", "carved", "carved", "pale_brick"], 28)
    m.lathe([0, 0, 0], [(3.12, 7.72), (3.20, 7.76), (3.20, 7.92), (2.94, 7.92)], ["carved", "team", "team"], 28)
    m.lathe([0, 0, 0], [(2.94, 7.92), (2.94, 7.45)], "carved", 28)
    m.lathe([0, 0, 0], [(2.94, 7.45), (1.6, 7.5)], "team", 28)
    with m.only(0, 1):
        for n in range(28):
            m.place(0, 0, 0, n * PI / 14)
            with m.same("bracket"):
                m.box([0, 7.10, 2.92], [0.20, 0.34, 0.24], "carved", taper=(1, 1), shift=(0, 0.06))
        # Merlons on the rim, like steps.
        for n in range(24):
            m.place(0, 0, 0, (n + 0.5) * PI / 12)
            if n % 4 in (3, 0):
                continue      # the drones stand here
            with m.same("merlon"):
                m.box([0, 8.02, 3.07], [0.42, 0.22, 0.20], "carved", bevel=0.02)
                m.box([0, 8.20, 3.07], [0.20, 0.16, 0.20], "carved", bevel=0.02)
    # Small round turrets that hang on the rim.
    for n in range(6):
        m.place(0, 0, 0, (n + 0.5) * PI / 3)
        with m.same("turret"):
            with m.only(0, 2):
                m.lathe([0, 0, 3.10], [(0.0, 6.55), (0.42, 7.2), (0.42, 8.75), (0.52, 8.85), (0.52, 9.0)], "carved", 14)
                m.lathe([0, 0, 3.10], [(0.52, 9.0), (0.50, 9.06), (0.10, 9.42)], "team", 14, cap="carved")
            with m.only(3):
                m.lathe([0, 0, 3.10], [(0.0, 6.55), (0.46, 7.2), (0.50, 9.0)], "carved", 6)
                m.lathe([0, 0, 3.10], [(0.56, 9.0), (0.0, 9.5)], "team", 6)
            with m.only(0, 1):
                m.lathe([0, 9.40, 3.10], [(0.10, 0), (0.14, 0.12), (0.0, 0.30)], "turquoise", 8)
                m.face(arch(0.26, 0.55, 7.9, 3.53), "lit")
    # Rows of niches, warm light in most of them.
    for row, (y, count, first) in enumerate(((1.35, 12, 0.5), (3.15, 14, 0), (4.85, 14, 0.5))):
        for n in range(count):
            angle = (n + first) * 2 * PI / count
            if row == 0 and min(angle, 2 * PI - angle) < 0.35:
                continue
            m.place(0, 0, 0, angle, -0.047)
            dark = (n * 5 + row * 3) % 4 == 0
            middle = wall(y + 0.4) / np.cos(0.047) + (y + 0.4) * 0.047 - 0.01
            arched(m, 0.46, 0.86, y, middle, "black" if dark else "lit", "carved", 0.10, 0.11, f"niche{dark}")
    # The way in.
    m.place()
    m.box([0, 1.35, 2.98], [1.7, 2.1, 0.75], "carved", bevel=0.05)
    m.box([0, 2.46, 3.0], [1.95, 0.16, 0.95], "team", bottom=True, bevel=0.03)
    arched(m, 0.95, 1.65, 0.36, 3.365, "wood", "turquoise", 0.09, 0.06, "gate")
    # The upper tower, lighter, with openings all round where the drones fly out.
    m.lathe([0, 0, 0], [(1.78, 7.45), (1.70, 7.6), (1.62, 9.45), (1.86, 9.7), (1.86, 9.95), (1.95, 10.0), (1.95, 10.14), (1.7, 10.2)], ["carved", "pale_brick", "carved", "carved", "team", "team", "team"], 24)
    m.lathe([0, 0, 0], [(1.7, 10.2), (0.55, 10.42)], "team", 24)
    for n in range(8):
        m.place(0, 0, 0, n * PI / 4)
        arched(m, 0.52, 0.95, 7.75, 1.70, "lit" if n % 2 else "black", "turquoise", 0.09, 0.08, "opening" + str(n % 2))
    m.place()
    # A small open turret on the roof, with the mast where the largest one sits.
    m.lathe([0, 0, 0], [(0.62, 10.36), (0.62, 10.55), (0.5, 10.6), (0.5, 10.95), (0.66, 11.05), (0.66, 11.2), (0.12, 11.4)], ["carved", "carved", "carved", "carved", "turquoise", "turquoise"], 14)
    m.tube([0, 11.3, 0], [0, 11.6, 0], 0.06, "gun", 6)
    falcon(m, 0, 11.68, 0, 0.5, True, 1.6)
    # Perches on the walls, and more of them on the roof.
    for angle, y in ((0.55, 2.55), (1.35, 4.25), (2.25, 2.55), (3.15, 4.25), (4.0, 2.55), (4.95, 4.25), (5.75, 2.55), (0.0, 4.25)):
        perch(m, angle, y, wall(y), 0.72)
    for n in range(6):      # between the turrets, ready to fly
        angle = n * PI / 3
        m.place(0, 0, 0, angle)
        with m.only(0, 2), m.same("stand"):
            m.tube([0, 7.7, 3.02], [0, 8.62, 3.02], 0.055, "gun", 5)
            m.tube([-0.3, 8.62, 3.02], [0.3, 8.62, 3.02], 0.05, "bark", 5)
        falcon(m, np.sin(angle) * 3.02, 8.74, np.cos(angle) * 3.02, angle, n % 3 != 1, 1.0)
    for angle in (0.9, 2.6, 4.1, 5.6):
        falcon(m, np.sin(angle) * 1.45, 10.26, np.cos(angle) * 1.45, angle, False, 1.0)
    m.place()
    with m.only(0):
        parts.ladder(m, [2.46, 0.4, -1.95], [2.24, 6.7, -1.75], 0.4, (0.62, 0, 0.78), name="ladder")
    for f in m.faces:       # the drones have several sizes
        f["normals"] = f["normals"] / np.linalg.norm(f["normals"], axis=1, keepdims=True).clip(1e-9)
    return m


MODELS = {"storm-coil": (storm_coil, "buildings"), "siege-mortar": (siege_mortar, "buildings"), "fire-gate": (fire_gate, "buildings"), "winter-tower": (winter_tower, "buildings"),
          "firework-battery": (firework_battery, "buildings"), "pharos": (pharos, "buildings"), "tunnel-gun": (tunnel_gun, "buildings"), "falcon-loft": (falcon_loft, "buildings")}
