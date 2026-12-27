"""The vehicles that carry an economy: the base vehicles of both unions, with a whole headquarters folded up on their backs."""
import numpy as np

import parts
from make_models import lines, smooth
from models.arsenal_soviet import lit, warm_copper  # noqa: F401  their names are kinds of paint
from models.ironward import brick, iron  # noqa: F401
from models.trucks import drum, fan, pane, prism, ram, square_lamp, steps
from parts import ring
from shapes import Fine, Finish

PI = np.pi


# ---- Paint ----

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


for paint in (oxide, riveted_team):
    setattr(Finish, paint.__name__, staticmethod(paint))


# ---- Shapes that several of them have ----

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

def base_carrier():
    """A headquarters on two wide tracks. The bridge looks out in front. Behind it lie the walls, plate beside plate, the blue dome like a closed umbrella, the mast of the radar and a crane."""
    m = Fine(1536, 151)
    for side in (-1, 1):
        parts.tracks(m, side * 2.55, [4.65, 3.10, 1.55, 0.0, -1.55, -3.10, -4.65], 0.56, 1.36, front=(5.85, 1.06), back=(-5.85, 1.02), ends=0.52, returns=0)
    m.box([0, 1.20, 0], [3.7, 1.10, 12.4], "dark", bottom=True)
    # The deck over the tracks, with a slanted front, and heavy skirts.
    low = [(-3.1, 6.95), (3.1, 6.95), (3.34, 6.2), (3.34, -6.7), (3.0, -6.95), (-3.0, -6.95), (-3.34, -6.7), (-3.34, 6.2)]
    high = [(-2.7, 6.25), (2.7, 6.25), (3.24, 5.7), (3.24, -6.5), (2.9, -6.8), (-2.9, -6.8), (-3.24, -6.5), (-3.24, 5.7)]
    m.slab(low, 1.72, 2.42, "enamel", "antiskid", high=high, bevel=0.05)
    m.face([[-1.8, 0.75, 6.2], [1.8, 0.75, 6.2], [3.1, 1.72, 6.95], [-3.1, 1.72, 6.95]], "enamel")
    with m.only(0, 2):
        m.face([[1.8, 0.75, -6.2], [-1.8, 0.75, -6.2], [-3.0, 1.72, -6.95], [3.0, 1.72, -6.95]], "shadow")
    for _ in m.both("skirt"):
        for n, (z, long) in enumerate(((5.05, 2.2), (2.72, 2.3), (0.36, 2.3), (-2.0, 2.3), (-4.45, 2.4))):
            y = 1.02 if n % 2 else 0.94
            plank(m, 3.24, 3.38, [(z + long / 2 - (0.55 if n == 0 else 0.10), y), (z - long / 2 + (0.55 if n == 4 else 0.10), y), (z - long / 2, y + 0.45), (z - long / 2, 1.80), (z + long / 2, 1.80), (z + long / 2, y + 0.45)],
                  "team" if n in (1, 3) else "enamel", 0.03)
        square_lamp(m, 2.35, 2.02, 6.70, 0.62, 0.20)
        with m.only(0, 1):
            m.hose([[1.2, 1.15, 6.50], [1.2, 1.02, 6.75], [1.2, 1.24, 6.85], [1.2, 1.40, 6.68]], 0.06, "gun", 6)
        steps(m, 3.30, (0.55, 0.80), 3.9, 0.9)
    # A strong bumper with stripes, and the lamps above it.
    m.box([0, 1.62, 6.98], [4.2, 0.34, 0.24], "hazard", bottom=True, bevel=0.04)
    # The bridge: a block with a grille, and above it a room of glass that leans outwards like that of a ship.
    prism(m, [(6.05, 2.42, 2.75), (2.70, 2.42, 2.75), (2.70, 3.45, 2.55), (5.55, 3.45, 2.45)], "enamel", 0.06)
    front = [[-2.75, 2.42, 6.05], [2.75, 2.42, 6.05], [2.45, 3.45, 5.55], [-2.45, 3.45, 5.55]]
    pane(m, front, (0.30, 0.70), (0.14, 0.80), "grille", 0.03, 0.03)
    for a in ((0.06, 0.27), (0.73, 0.94)):
        with m.only(0, 2):
            pane(m, front, a, (0.16, 0.78), "team", 0.02, 0.02)
    with m.only(0, 2):
        m.box([0, 3.53, 4.15], [4.7, 0.18, 2.95], "blue_glow", bevel=0)
    a, b, c, d, e, f, g, h = [-2.25, 3.6, 5.45], [2.25, 3.6, 5.45], [2.62, 4.72, 6.0], [-2.62, 4.72, 6.0], [-2.25, 3.6, 2.8], [2.25, 3.6, 2.8], [2.62, 4.72, 2.65], [-2.62, 4.72, 2.65]
    m.solid([[a, b, c, d], [f, e, h, g], [b, f, g, c], [e, a, d, h], [d, c, g, h]], "enamel", 0.05)
    for n in range(4):
        with m.same("front pane"):
            pane(m, [a, b, c, d], (0.03 + n * 0.24, 0.25 + n * 0.24), (0.20, 0.86), rim=0.03)
    for _ in m.both("side pane"):
        for n in range(2):
            pane(m, [b, f, g, c], (0.05 + n * 0.34, 0.36 + n * 0.34), (0.20, 0.86), rim=0.03)
        with m.only(0, 2):
            pane(m, [[2.75, 2.42, 6.05], [2.75, 2.42, 2.70], [2.55, 3.45, 2.70], [2.45, 3.45, 5.55]], (0.62, 0.86), (0.05, 0.94), "pale", 0.02, 0.016)
    m.slab([(-2.75, 6.2), (2.75, 6.2), (2.75, 2.5), (-2.75, 2.5)], 4.72, 4.98, "team", bevel=0.06, inset=0.02)
    with m.only(0, 2):
        m.box([1.35, 5.10, 3.5], [1.5, 0.26, 1.3], "pale", "grille", bevel=0.04)
        m.lathe([-1.35, 4.98, 4.2], [(0.42, 0), (0.36, 0.14), (0.14, 0.20), (0.13, 0.48)], ["enamel", "enamel", "gun"], 12, cap="gun")
        for x in (-2.35, 2.35):
            with m.same("roof lamp"):
                m.lathe([x, 4.98, 5.75], [(0.14, 0), (0.12, 0.16), (0.0, 0.26)], ["gun", "lamp"], 8)
    parts.aerial(m, 2.35, 4.98, 2.85, 1.0)
    parts.hatch(m, 0.35, 4.98, 5.1, 0.34)
    # The radar of the bridge turns.
    m.part = 3
    with m.only(0, 2):
        m.box([-1.35, 5.64, 4.2], [1.9, 0.44, 0.22], "enamel", bottom=True, bevel=0.04)
        m.box([-1.35, 5.64, 4.33], [1.7, 0.30, 0.05], "gun", bottom=True)
    with m.only(3):
        m.box([-1.35, 5.64, 4.2], [1.9, 0.44, 0.26], "enamel", bottom=True)
    m.part = 0

    # The bed. On each side four walls of the headquarters lie folded beside each other, each with a slanted end.
    for _ in m.both("walls"):
        for n, (x, top, back, front_) in enumerate(((1.72, 4.82, -3.55, 2.20), (2.14, 4.60, -3.30, 2.02), (2.56, 4.34, -3.05, 1.84), (2.98, 4.06, -2.80, 1.66))):
            paint = ("enamel", "pale", "enamel", "enamel")[n]
            plank(m, x - 0.12, x + 0.12, [(front_, 2.50), (back, 2.50), (back, top - 0.75), (back + 0.65, top), (front_ - 0.65, top), (front_, top - 0.75)], paint, 0.035)
            with m.only(0, 2):    # a coping in the paint of the side
                m.box([x, top + 0.03, (back + front_) / 2], [0.30, 0.10, front_ - back - 1.35], "team" if n != 1 else "blue_glow", bevel=0.02)
        # What one sees of the outer wall: ribs, dark windows and a stripe.
        with m.only(0, 2):
            m.box([3.12, 3.62, -0.57], [0.05, 0.26, 4.3], "team", bottom=True)
            for z in (-2.05, -0.57, 0.91):
                with m.same("window of the wall"):
                    m.box([3.12, 3.05, z], [0.05, 0.46, 0.95], "glass", bottom=True)
        with m.only(0, 1):
            for z in (-2.79, -1.31, 0.17, 1.65):
                with m.same("rib of the wall"):
                    m.box([3.13, 3.15, z], [0.10, 1.25, 0.14], "pale", bottom=True, bevel=0.02)
            for z in (-2.2, 1.1):
                for x in (1.93, 2.35, 2.77):
                    with m.same("hinge of the wall"):
                        m.tube([x, 2.62, z - 0.25], [x, 2.62, z + 0.25], 0.10, "gun", 8)
        # Legs that will carry it, folded at the corners.
        for z in (2.42, -6.15):
            with m.same("leg"):
                m.box([2.92, 2.66, z], [0.66, 0.48, 0.72], "gun", bevel=0.04)
                m.box([2.92, 3.38, z], [0.36, 1.30, 0.44], "yellow", bevel=0.04)
                with m.only(0, 2):      # its foot looks up while it is folded
                    m.box([2.92, 4.06, z], [0.62, 0.12, 0.74], "hazard", bottom=True, bevel=0.03)
                    m.tube([2.92, 2.85, z + 0.30], [2.92, 3.85, z + 0.27], 0.08, "steel", 6)
    # The dome, closed like an umbrella: folds of blue between white ribs.
    m.lathe([0, 2.42, -0.65], [(1.52, 0), (1.52, 0.30), (1.40, 0.36)], ["gun", "pale"], 20, cap="gun")
    count, rows = 9, ((1.36, 2.75), (1.52, 3.40), (1.47, 4.20), (1.20, 4.95), (0.70, 5.50), (0.16, 5.76))
    fold = lambda r, y, deep: [[np.sin(t) * r * k, y, -0.65 + np.cos(t) * r * k] for n in range(count) for t, k in ((n * 2 * PI / count, 1), ((n + 0.5) * 2 * PI / count, deep))]
    m.sheet([fold(r, y, 0.74) for r, y in rows], "team", True, 20, coarse=((0, 2, 3, 4, 5), range(count * 2 + 1)))
    with m.only(0, 2):
        for n in range(count):
            t = n * 2 * PI / count
            with m.only(0, 2), m.same("rib of the dome"):
                m.place(0, 0, -0.65, t)
                m.hose([[0, y, r + 0.02] for r, y in rows], 0.075, "enamel", 4)
                m.place()
        m.lathe([0, 5.68, -0.65], [(0.26, 0), (0.26, 0.16), (0.10, 0.20), (0.10, 0.34)], ["gun", "gun", "lamp"], 8, cap="lamp")
        with m.only(0, 1):
            m.lathe([0, 0, -0.65], [(1.54, 3.36), (1.54, 3.52)], "gun", 18)     # the belt that holds it

    # The radar mast lies on the left walls, its dish folded flat. The crane lies on the right ones.
    with m.only(0, 2):
        m.box([-1.95, 3.35, -5.05], [1.0, 1.90, 0.95], "enamel", bevel=0.05, taper=(0.75, 0.8))
    m.box([-1.95, 4.75, -4.95], [0.62, 0.90, 0.85], "gun", bevel=0.05)
    lattice_arm(m, [-1.95, 5.05, -5.0], [-1.95, 5.22, 1.7], 0.24, "steel", 8, "mast", 0.055)
    m.place(-1.95, 5.42, 1.22)
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(0.30, 0), (0.75, 0.10), (1.10, 0.34), (1.16, 0.34), (1.12, 0.40), (0.72, 0.18), (0.0, 0.10)], ["enamel", "enamel", "gun", "team", "pale", "pale"], 18)
        m.tube([0, 0.1, 0], [0, 0.62, 0], 0.05, "gun", 6)
        m.lathe([0, 0.55, 0], [(0.13, 0), (0.13, 0.14)], "gun", 8, cap="lamp")
        with m.only(0, 1):
            for t in (0.5, 2.6, 4.7):
                m.tube([np.sin(t) * 0.8, 0.22, np.cos(t) * 0.8], [0, 0.56, 0], 0.025, "gun", 4, False, ends=False)
    with m.only(3):
        m.lathe([0, 0, 0], [(0.30, 0), (1.14, 0.36), (0.0, 0.12)], ["enamel", "pale"], 10)
    m.place()
    with m.only(0, 2):
        m.lathe([1.95, 2.42, -4.75], [(0.80, 0), (0.80, 0.24), (0.62, 0.30), (0.56, 1.45)], ["gun", "yellow", "yellow"], 14, cap="gun")
    m.box([1.95, 4.35, -4.85], [0.95, 1.15, 1.35], "yellow", bevel=0.06, taper=(0.85, 0.8))
    m.box([2.00, 5.17, -1.55], [0.46, 0.46, 6.9], "yellow", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.box([1.95, 5.50, -0.35], [0.30, 0.28, 3.9], "yellow", bottom=True, bevel=0.03)
        m.tube([1.66, 5.36, 1.72], [2.24, 5.36, 1.72], 0.27, "gun", 10)
        m.box([1.95, 5.42, -2.45], [0.56, 0.40, 0.50], "gun", bottom=True, bevel=0.04)
        m.box([1.95, 4.42, -5.72], [0.90, 0.85, 0.50], "gun", bottom=True, bevel=0.05)     # its counterweight
        ram(m, [1.95, 4.15, -4.1], [1.95, 5.02, -2.3], 0.13)
        with m.only(0, 1):
            m.hose([[1.95, 5.36, -2.62], [1.95, 5.0, -2.70], [1.80, 4.86, -2.78], [1.95, 4.74, -2.80], [2.06, 4.86, -2.76]], 0.05, "gun", 5)
    # The engines between them, with fans, grilles and exhausts.
    prism(m, [(-3.35, 2.42, 1.20), (-6.75, 2.42, 1.20), (-6.55, 3.62, 1.05), (-3.35, 3.62, 1.05)], "enamel", 0.06)
    for z in (-4.25, -5.75):
        fan(m, 0, 3.62, z, 0.58)
    with m.only(0, 2):
        m.box([0, 3.05, -6.70], [1.7, 0.80, 0.10], "grille", bottom=True)
        m.box([0, 2.07, -6.92], [3.2, 0.42, 0.10], "grille", bottom=True)
    for _ in m.both("stern"):
        with m.only(0, 2):
            m.lathe([1.32, 2.42, -6.35], [(0.17, 0), (0.17, 1.50), (0.22, 1.52), (0.22, 1.75), (0.13, 1.75)], ["steel", "steel", "gun", "black"], 10, cap="black")
        square_lamp(m, 2.55, 2.05, -6.93, 0.42, 0.16, "red", -1)
        with m.only(0, 1):
            m.hose([[2.0, 1.5, -6.6], [2.0, 1.35, -6.9], [2.0, 1.55, -7.0], [2.0, 1.72, -6.85]], 0.06, "gun", 6)
    for _ in m.both("rail of the bridge"):
        parts.handrail(m, [[2.65, 4.98, z] for z in (5.4, 4.2, 3.1)], 0.42, 0.025, "roof rail")
        parts.ladder(m, [1.4, 2.42, 2.66], [1.4, 4.72, 2.60], 0.5, name="bridge ladder")
    return m


# ---- The Soviet Union ----

def crawling_bastion():
    """A fortress that walks on four tracks. Its tower looks out in front, its battlements lie folded on both sides, and a great gear on top of the winch will pull them up."""
    m = Fine(1536, 152)
    for x in (-2.72, 2.72):
        for z in (4.75, -4.75):
            m.place(0, 0, z)
            with m.same("track unit" + str(x > 0)):
                parts.tracks(m, x, [1.30, 0.0, -1.30], 0.50, 1.46, front=(2.02, 1.12), back=(-2.02, 1.12), ends=0.46, sag=0.0, name="track" + str(x > 0))
            m.place()
    # The body: a keel of iron, a wide belly between the tracks, and the walls of the fort above it.
    m.box([0, 1.45, 0], [3.7, 1.5, 13.0], "iron", bottom=True)
    m.slab([(-1.9, 6.85), (1.9, 6.85), (2.9, 6.2), (2.9, -6.6), (2.2, -7.2), (-2.2, -7.2), (-2.9, -6.6), (-2.9, 6.2)], 2.05, 3.30, "oxide", "antiskid", inset=0.05, bevel=0.07)
    # A ram of thick plates in front, like the bow of a ship, with a gate above it.
    a, b, c, d = [-2.05, 0.75, 6.35], [0, 0.70, 6.95], [0, 2.75, 7.40], [-2.35, 2.75, 6.70]
    e, f, g = [2.05, 0.75, 6.35], [2.35, 2.75, 6.70], [0, 2.75, 6.2]
    h, k = [-2.35, 2.75, 6.2], [2.35, 2.75, 6.2]
    m.solid([[a, b, c, d], [b, e, f, c], [d, c, f, k, h], [e, [2.05, 0.75, 6.1], k, f], [[-2.05, 0.75, 6.1], a, d, h]], ["riveted_team", "riveted_team", "iron", "iron", "iron"], 0.05)
    with m.only(0, 2):
        for side in (-1, 1):
            with m.same("rib of the ram" + str(side)):
                for t in (0.30, 0.72):
                    p, q = np.array(b) + (np.array(e if side > 0 else a) - b) * t, np.array(c) + (np.array(f if side > 0 else d) - c) * t
                    m.beam(p + [0, 0.05, 0.02], q + [0, -0.05, 0.02], 0.16, "gun")
        m.beam(np.array(b) + [0, 0.05, 0.0], np.array(c) + [0, 0.05, -0.05], 0.24, "gun")
    for _ in m.both("side"):
        # A house of armour over each track unit.
        for z in (4.75, -4.75):
            with m.same("housing"):
                plank(m, 1.95, 3.56, [(z + 2.62, 1.55), (z - 2.62, 1.55), (z - 2.45, 2.20), (z - 1.75, 2.78), (z + 1.75, 2.78), (z + 2.45, 2.20)], "oxide", 0.06)
                with m.only(0, 2):
                    m.box([3.57, 2.17, z], [0.08, 0.62, 2.9], "riveted_team", bottom=True, bevel=0.02)
                    m.box([2.80, 2.80, z], [1.25, 0.08, 2.9], "riveted_team", bevel=0.02)
                with m.only(0):
                    for d in (-1.2, -0.4, 0.4, 1.2):
                        m.tube([3.60, 1.70, z + d], [3.66, 1.70, z + d], 0.09, "gun", 6)
        square_lamp(m, 2.75, 2.00, 7.33, 0.46, 0.26)
        # Between them hang a fuel drum, pipes of copper and a stair.
        with m.only(0, 2):
            drum(m, 2.60, 1.45, [(-1.05, 0.42), (-0.95, 0.52), (0.95, 0.52), (1.05, 0.42)], "steel", 14, "steel", "steel")
            with m.only(0, 1):
                for z in (-0.6, 0.6):
                    m.tube([2.60, 1.45, z - 0.05], [2.60, 1.45, z + 0.05], 0.56, "gun", 14)
            m.tube([2.98, 2.36, -2.4], [2.98, 2.36, 2.4], 0.13, "bronze", 8, ends=False)
            with m.only(0, 1):
                for z in (-1.6, 0.0, 1.6):
                    with m.same("clip"):
                        m.tube([2.98, 2.36, z - 0.06], [2.98, 2.36, z + 0.06], 0.19, "gun", 8)

    # The tower in front: eight sides, slits with light, battlements, a roof of iron.
    m.place(0, 0, 3.55)
    eight = lambda r: ring(8, r, PI / 8)
    m.slab(eight(2.25), 3.30, 3.70, "iron", bevel=0.05)
    m.slab(eight(2.10), 3.70, 4.95, "oxide", inset=0.05, bevel=0.05)
    m.slab(eight(2.12), 4.95, 5.20, "riveted_team", "iron", bevel=0.05, bottom=True)
    m.slab(eight(1.45), 5.20, 5.62, "iron")
    with m.only(0, 2):
        m.lathe([0, 0, 0], [(1.72, 5.60), (1.62, 5.72), (0.28, 6.32), (0.28, 6.42)], ["gun", "riveted_team", "gun"], 16, cap="gun")
    with m.only(3):
        m.lathe([0, 0, 0], [(1.72, 5.60), (0.2, 6.40)], "riveted_team", 8)
    for n in range(8):
        m.place(0, 0, 3.55, n * PI / 4)
        with m.only(0, 2), m.same("battlement"):
            m.box([0, 5.36, 1.84], [0.72, 0.34, 0.26], "oxide", bevel=0.03)
        with m.only(0, 1), m.same("slit below the roof"):
            m.box([0, 5.42, 1.35], [0.80, 0.16, 0.05], "lit", bottom=True)
        if n in (0, 1, 2, 6, 7):
            with m.only(0, 2), m.same("window"):
                m.box([0, 4.36, 1.92], [0.98, 0.46, 0.16], "gun", bottom=True, bevel=0.03)
                m.box([0, 4.36, 2.0], [0.80, 0.28, 0.05], "lit", bottom=True)
        with m.only(0, 1):
            m.place(0, 0, 3.55, (n + 0.5) * PI / 4)
            with m.same("corner of the tower"):
                m.tube([0, 3.7, 2.11], [0, 4.95, 2.0], 0.10, "gun", 5, ends=False)
    m.place()
    with m.only(0, 2):
        for x in (-0.75, 0.75):       # lamps on the prow
            with m.same("prow lamp"):
                m.tube([x, 3.62, 5.85], [x, 3.62, 6.20], 0.27, "gun", 12)
                m.disc([x, 3.62, 6.21], [0, 0, 1], 0.22, "white_lamp", 12)
        m.box([0, 3.36, 6.0], [2.4, 0.12, 0.8], "riveted_team", bevel=0.03)
    # Walls of iron with battlements lie folded, one on the other, leaning inwards. Barrels of hinges at their feet.
    for _ in m.both("folded walls"):
        for n, (x, high, back, front_) in enumerate(((1.90, 2.05, -3.75, 1.35), (2.38, 1.72, -3.45, 1.10), (2.86, 1.38, -3.15, 0.85))):
            m.place(x, 3.32, 0)
            c, s = np.cos(0.16), np.sin(0.16)
            m.way = m.way @ np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
            paint = ("iron", "oxide", "riveted_team")[n]
            plank(m, -0.15, 0.15, [(front_, 0.0), (back, 0.0), (back, high), (front_, high)], paint, 0.04)
            wide = (front_ - back) / 7
            for k in range(4):
                with m.same(f"merlon {n}"):
                    m.box([0, high + 0.19, back + wide * (0.5 + 2 * k)], [0.30, 0.40, wide], paint, bevel=0.03)
            if n == 2:
                with m.only(0, 2):
                    for z in (-2.35, -1.15, 0.05):
                        with m.same("shot hole"):
                            m.box([0.17, 0.85, z], [0.06, 0.55, 0.16], "black", bottom=True)
                    for z in (-3.0, -1.75, -0.55, 0.70):
                        with m.same("strap of the wall"):
                            m.box([0.18, high / 2, z], [0.08, high * 0.96, 0.17], "gun", bottom=True)
            with m.only(0, 1):
                for z in (back + 0.8, front_ - 0.8):
                    with m.same("hinge"):
                        m.tube([0.05, 0.02, z - 0.35], [0.05, 0.02, z + 0.35], 0.19, "gun", 8)
            m.place()
        # Chains from the winch to the walls.
        with m.only(0, 1):
            for z in (-2.3, 0.1):
                with m.same("chain"):
                    m.hose([[0.7, 4.15, -1.2 + (z + 1.2) * 0.5], [1.2, 4.35, z], [1.62, 5.05, z]], 0.055, "gun", 4)
    # The winch: a drum of rope, and the great gear that turns on it.
    m.lathe([0, 0, -1.2], [(1.35, 3.30), (1.35, 3.60), (1.02, 3.66), (0.92, 3.80), (0.92, 4.40), (1.15, 4.46), (1.15, 4.58)], ["gun", "iron", "gun", "rope", "gun", "iron"], 18, cap="iron")
    m.part = 3
    y = 4.86
    for first, last, sides in ((0, 1, 32), (2, 3, 16)):
        with m.only(first, last), m.same("gear"):
            m.lathe([0, y, -1.2], [(1.16, -0.19), (1.50, -0.19), (1.50, 0.19), (1.16, 0.19), (1.16, -0.19)], ["gun", "iron", "bronze", "gun"], sides)
            m.lathe([0, y, -1.2], [(0.46, -0.24), (0.46, 0.28), (0.30, 0.36)], ["gun", "bronze"], 12, cap="gun")
    for n in range(16):
        m.place(0, y, -1.2, n * PI / 8)
        with m.only(0, 3), m.same("tooth"):
            m.box([0, 0, 1.62], [0.30, 0.34, 0.30], "bronze", taper=(1, 1))
    for n in range(6):
        m.place(0, y, -1.2, n * PI / 3)
        with m.same("spoke"):
            m.box([0, 0, 0.80], [0.24, 0.22, 0.85], "iron")
    m.place()
    m.part = 0
    # Behind: the boiler house with a red boiler across it, and two short chimneys.
    m.box([0, 3.80, -5.35], [3.7, 1.0, 2.5], "brick", "iron", bevel=0.05)
    m.tube([-1.7, 4.55, -4.95], [1.7, 4.55, -4.95], 0.72, "riveted_team", 16)
    with m.only(0, 2):
        for x in (-1.25, 0, 1.25):
            with m.same("strap"):
                m.tube([x - 0.08, 4.55, -4.95], [x + 0.08, 4.55, -4.95], 0.77, "gun", 16)
        m.box([0, 3.75, -6.62], [1.5, 0.75, 0.12], "gun", bevel=0.03)
        for x in (-0.36, 0.36):
            m.box([x, 3.75, -6.69], [0.52, 0.46, 0.05], "brine", bottom=True)
        m.box([0, 2.65, -7.02], [2.6, 0.7, 0.16], "grille", bottom=True)
        m.hose([[0, 5.2, -4.95], [0, 5.45, -4.6], [0, 5.40, -4.0], [0, 4.6, -3.2], [0, 3.6, -2.7]], 0.15, "warm_copper", 7)
    for side in (-1, 1):
        with m.same("chimney"):
            with m.only(0, 2):
                m.lathe([side * 1.15, 0, -6.05], [(0.62, 4.30), (0.62, 4.55), (0.50, 4.60), (0.44, 5.95), (0.58, 6.02), (0.58, 6.45), (0.40, 6.45)], ["iron", "iron", "brick", "gun", "gun", "gun"], 12, cap="brine")
            with m.only(3):
                m.lathe([side * 1.15, 0, -6.05], [(0.56, 4.30), (0.52, 6.45)], "brick", 8, cap="gun")
        square_lamp(m, side * 2.75, 2.25, -7.34, 0.40, 0.18, "lamp", -1)
    for _ in m.both("rail"):
        parts.handrail(m, [[2.62, 3.30, z] for z in (6.0, 4.9, 3.8, 2.7, 1.6)], 0.6, 0.03, "deck rail")
        parts.ladder(m, [3.12, 0.6, 0.0], [2.86, 3.3, 0.0], 0.55, (0, 0, 1), name="side ladder")
    parts.aerial(m, 1.2, 5.2, 2.2, 1.2)
    return m


MODELS = {"base-carrier": (base_carrier, "units"), "crawling-bastion": (crawling_bastion, "units")}
