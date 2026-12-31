"""What stands and lies around a building, and what is screwed on its walls. Each thing is where somebody would need it. Lengths in m, y is the ground.
What is fixed on a wall takes a place on it and the way out of it. docs/building-skins.md"""
import numpy as np

import gear
import paints
import weathered  # noqa: F401  (m.stain)
from make_models import UP, noise, unit
from gear import TURN


def near(m): return m.only(0, 0)    # small things: level 1 does without them, or the file doubles
def large(m): return m.only(0, 1)


def _flags(name, base, rough=0.9):
    setattr(paints.Paint, name, staticmethod(lambda s: (np.array(base) * (0.86 + 0.28 * noise(s.P, 0.5, 191))[..., None], rough, 0.0, 0, 0)))


_flags("cloth_red", (0.50, 0.16, 0.12)), _flags("cloth_blue", (0.17, 0.27, 0.42)), _flags("drum_blue", (0.13, 0.25, 0.40)), _flags("drum_green", (0.20, 0.28, 0.17)), _flags("drum_ochre", (0.55, 0.40, 0.13)), _flags("leaf", (0.17, 0.26, 0.09))
import kit  # noqa: E402
kit.MADE |= dict(cloth_red=3, cloth_blue=3, leaf=3)


def _way(normal):
    n = unit(normal)
    return n, unit(np.cross(UP, n)), np.arctan2(n[0], n[2])


def barrel(m, x, y, z, paint="drum_blue", lying=None, turned=0.0):
    """0.88 high. lying: which way it rolls."""
    r, h = 0.29, 0.88
    if lying is None:
        with m.only(0, 2), m.same(f"barrel {paint}"):
            m.lathe([x, y, z], [(r, 0), (r, h * 0.33), (r + 0.018, h * 0.35), (r, h * 0.37), (r, h * 0.65), (r + 0.018, h * 0.67), (r, h * 0.69), (r, h), (r - 0.02, h), (r - 0.025, h - 0.02)], paint, 14, cap=paint)
        with m.only(0, 0):
            m.lathe([x + 0.15, y + h - 0.02, z + 0.06], [(0.035, 0), (0.035, 0.025)], "gun", 6, cap="gun")
        return
    a = np.array([np.sin(lying), 0, np.cos(lying)]) * h / 2
    c = np.array([x, y + r, z])
    with m.only(0, 2):
        m.tube(c - a, c + a, r, paint, 14, bevel=0.012)
    with near(m):
        for t in (-0.32, 0.32): m.tube(c + a * (t - 0.03), c + a * (t + 0.03), r + 0.018, paint, 14)


def barrels(m, x, y, z, paint="drum_blue", turned=0.0, count=5, pallet=True):
    """On a pallet, not quite in order."""
    c, s = np.cos(turned), np.sin(turned)
    at = lambda a, b: (x + a * c + b * s, z - a * s + b * c)
    if pallet: pallet_(m, x, y, z, turned, 1.35, 1.35)
    for k, (a, b) in enumerate([(-0.33, -0.33), (0.31, -0.30), (-0.30, 0.33), (0.34, 0.31), (1.02, 0.1)][:count]):
        px, pz = at(a, b)
        barrel(m, px, y + (0.14 if pallet and k < 4 else 0), pz, paint if k != 1 else "rusty")
    m.stain("oil", [x, y, z], 1.0), m.stain("rust", [x, y + 0.9, z], 0.9, 0.5)


def pallet_(m, x, y, z, turned=0.0, wide=1.2, deep=0.9, name="pallet"):
    m.place(x, y, z, turned)
    with near(m), m.same(f"{name} {wide}"):
        for k in range(5): m.box([(k - 2) * wide / 4.6, 0.12, 0], [wide / 6.4, 0.03, deep], "plank", bottom=False)
        for k in (-1, 0, 1): m.box([0, 0.055, k * deep * 0.42], [wide, 0.10, 0.09], "plank")
    m.place()


def crate(m, x, y, z, size=(1.0, 0.7, 0.7), turned=0.0):
    """Planks with battens at its edges."""
    w, h, l = size
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same(f"wooden crate {size}"):
        m.box([0, h / 2, 0], [w, h, l], "plank", bevel=0.012)
    with large(m), m.same(f"battens {size}"):
        for s in (-1, 1):
            for t in (-1, 1):
                m.box([t * (w / 2 - 0.05), h / 2, s * (l / 2 + 0.012)], [0.09, h, 0.03], "plank")
            for t in (0.06, h - 0.06): m.box([0, t, s * (l / 2 + 0.012)], [w - 0.2, 0.09, 0.03], "plank")
    with m.only(0, 0):
        for s in (-1, 1): m.hose([[s * w / 2, h * 0.6, -0.12], [s * (w / 2 + 0.05), h * 0.52, -0.10], [s * (w / 2 + 0.05), h * 0.52, 0.10], [s * w / 2, h * 0.6, 0.12]], 0.016, "rope", 4)
    m.place()


def drum(m, x, y, z, radius=0.62, wide=0.62, turned=0.0, stands=True):
    """A drum of cable. stands: on its rim."""
    m.place(x, y + (radius if stands else 0), z, turned)
    a = np.array([1.0, 0, 0]) if stands else np.array(UP, float)
    o = np.zeros(3) if stands else a * wide / 2
    with m.only(0, 2), m.same(f"drum {radius} {stands}"):
        for s in (-1, 1): m.tube(o + a * (s * wide / 2 - 0.035), o + a * (s * wide / 2 + 0.035), radius, "plank", 16)
        m.tube(o - a * wide / 2, o + a * wide / 2, radius * 0.74, "black", 14, ends=False)
    with m.baked(), m.same(f"windings {radius} {stands}"):
        for t in np.linspace(-0.42, 0.42, 9): m.tube(o + a * wide * (t - 0.035), o + a * wide * (t + 0.035), radius * 0.77, "rubber", 20)
    with m.only(0, 0):
        m.tube(o - a * (wide / 2 + 0.06), o + a * (wide / 2 + 0.06), 0.05, "gun", 8)
    m.place()


def bicycle(m, x, y, z, turned=0.0, lean=0.16):
    """Leans on a wall behind it. 1.7 long, along x."""
    m.place(x, y, z, turned, -lean)
    ring = lambda cx, r, count=16: [[cx + r * np.cos(t), 0.33 + r * np.sin(t), 0] for t in np.linspace(0, TURN, count + 1)]
    with near(m), m.thin():
        for cx in (-0.52, 0.52): m.hose(ring(cx, 0.31), 0.022, "rubber", 4)
        for a, b in (((-0.52, 0.33), (-0.14, 0.34)), ((-0.14, 0.34), (-0.26, 0.80)), ((-0.26, 0.80), (-0.52, 0.33)), ((-0.14, 0.34), (0.32, 0.78)), ((-0.24, 0.74), (0.31, 0.80)), ((0.52, 0.33), (0.30, 0.95)), ((-0.26, 0.78), (-0.28, 0.92))):
            m.tube([*a, 0], [*b, 0], 0.018, "drum_green", 5)
        m.hose([[0.40, 0.97, -0.27], [0.30, 0.98, -0.10], [0.30, 0.98, 0.10], [0.40, 0.97, 0.27]], 0.014, "steel", 5)
        m.box([-0.29, 0.94, 0], [0.26, 0.05, 0.14], "black", bevel=0.012)
        m.box([-0.56, 0.68, 0], [0.36, 0.02, 0.14], "gun", bottom=True)
        m.box([-0.56, 0.80, 0], [0.30, 0.22, 0.24], "plank", bottom=True)
    with m.only(0, 0), m.thin():
        for cx in (-0.52, 0.52):
            for t in np.arange(6) * np.pi / 6: m.tube([cx + 0.3 * np.cos(t), 0.33 + 0.3 * np.sin(t), 0], [cx - 0.3 * np.cos(t), 0.33 - 0.3 * np.sin(t), 0], 0.004, "steel", 3, ends=False)
    m.place()


def seat(m, x, y, z, turned=0.0, long=1.7, back=True):
    """A bench with its back to -z of the place."""
    m.place(x, y, z, turned)
    with large(m), m.same(f"seat {long}"):
        for k in range(3): m.box([0, 0.44, -0.14 + 0.15 * k], [long, 0.035, 0.125], "plank", bottom=True, bevel=0.006)
        if back:
            for k in range(2): m.box([0, 0.66 + 0.16 * k, -0.24 - 0.03 * k], [long, 0.12, 0.03], "plank", bottom=True)
        for s in (-1, 1): m.box([s * long * 0.38, 0.22, 0], [0.06, 0.44, 0.40], "gun")
    m.place()


def bowl(m, x, y, z):
    """For the dog that belongs to nobody, with a bone beside it."""
    with m.only(0, 0):
        m.lathe([x, y, z], [(0.15, 0), (0.12, 0.08), (0.10, 0.08), (0.08, 0.03)], "cloth_red", 12, cap="glass")
        m.tube([x + 0.22, y + 0.02, z + 0.05], [x + 0.36, y + 0.02, z + 0.12], 0.018, "sack", 5)


def kennel(m, x, y, z, turned=0.0):
    m.place(x, y, z, turned)
    with large(m):
        m.box([0, 0.36, 0], [0.80, 0.72, 1.0], "plank", bevel=0.012)
        m.solid([[[-0.50, 0.66, 0.58], [0, 1.06, 0.58], [0, 1.06, -0.58], [-0.50, 0.66, -0.58]], [[0.50, 0.66, -0.58], [0, 1.06, -0.58], [0, 1.06, 0.58], [0.50, 0.66, 0.58]], [[-0.44, 0.68, 0.50], [0.44, 0.68, 0.50], [0, 1.03, 0.50]], [[0.44, 0.68, -0.50], [-0.44, 0.68, -0.50], [0, 1.03, -0.50]]], "tin")
        m.face([[-0.21, 0.04, 0.507], [0.21, 0.04, 0.507], [0.21, 0.42, 0.507], [0, 0.56, 0.507], [-0.21, 0.42, 0.507]], "black")
    m.place()
    bowl(m, x + 0.62 * np.cos(turned) + 0.6 * np.sin(turned), y, z - 0.62 * np.sin(turned) + 0.6 * np.cos(turned))


def pots(m, x, y, z, along=(1, 0, 0), count=3, name="pot"):
    """Somebody waters them."""
    a = unit(along)
    for k in range(count):
        p = np.array([x, y, z]) + a * k * 0.42
        with near(m), m.same(name):
            m.lathe(p, [(0.10, 0), (0.15, 0.24), (0.17, 0.24), (0.17, 0.29), (0.14, 0.29)], "brick", 9, cap="black")
        with near(m), m.same(name + " leaves"):
            m.lathe(p + [0, 0.27, 0], [(0.06, 0), (0.20, 0.13), (0.17, 0.27), (0.05, 0.38)], "leaf", 6)


def trough(m, x, y, z, long=2.4, wide=0.7, turned=0.0, high=0.42, material="concrete"):
    """A bed for flowers behind a low kerb."""
    m.place(x, y, z, turned)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([0, high / 2, s * (wide / 2 - 0.06)], [long, high, 0.12], material, bevel=0.02)
            m.box([s * (long / 2 - 0.06), high / 2, 0], [0.12, high, wide - 0.24], material, bevel=0.02)
        m.face([[-long / 2 + 0.1, high - 0.08, wide / 2 - 0.1], [long / 2 - 0.1, high - 0.08, wide / 2 - 0.1], [long / 2 - 0.1, high - 0.08, -wide / 2 + 0.1], [-long / 2 + 0.1, high - 0.08, -wide / 2 + 0.1]], "sack")
    for k in range(int(long / 0.42)):
        with near(m), m.same("bush"):
            m.lathe([-long / 2 + 0.33 + k * 0.42, high - 0.10, 0.07 * (-1) ** k], [(0.10, 0), (0.24, 0.12), (0.20, 0.27), (0.05, 0.36)], "leaf", 7)
    m.place()


def drain(m, x, y, z, wide=0.5, deep=0.5, turned=0.0):
    """A grate in the ground, with wet slabs around it."""
    m.place(x, y, z, turned)
    with near(m):
        m.box([0, 0.012, 0], [wide, 0.024, deep], "gun")
    with m.baked():
        for t in np.linspace(-0.38, 0.38, 6): m.box([t * wide, 0.028, 0], [wide * 0.06, 0.012, deep * 0.8], "black")
    m.stain("wet", [0, 0, 0], 1.0)
    m.place()


def manhole(m, x, y, z, radius=0.36):
    with near(m):
        m.lathe([x, y, z], [(radius + 0.06, 0), (radius + 0.05, 0.022), (radius, 0.022), (radius, 0.014)], "steel", 16, cap="lead")
    with m.baked():
        for i in (-1, 0, 1):
            for j in (-1, 0, 1): m.box([x + i * radius * 0.42, y + 0.02, z + j * radius * 0.42], [radius * 0.2, 0.014, radius * 0.2], "steel")


def kerb(m, points, y, wide=0.24, high=0.14, material="concrete", closed=True):
    """Stones around a yard, a little gap between them. points: x and z."""
    p = [np.asarray(q, float) for q in points]
    for a, b in zip(p, p[1:] + p[:1] if closed else p[1:]):
        long = np.linalg.norm(b - a)
        if long < 0.3: continue
        turned = np.arctan2(b[0] - a[0], b[1] - a[1])
        m.place((a[0] + b[0]) / 2, y, (a[1] + b[1]) / 2, turned)
        with m.only(0, 2):
            m.box([0, high / 2, 0], [wide, high, long], material, bevel=0.03)
        with m.baked():
            for t in np.arange(1.2, long, 1.2): m.box([0, high / 2, t - long / 2], [wide + 0.02, high + 0.015, 0.025], "gap")
        m.place()


def downpipe(m, at, normal, y0, y1, radius=0.075, material="iron_sheet", shoe=True):
    """From the gutter to the ground. at: x and z on the wall. Water has run beside it for years."""
    n, side, turned = _way([normal[0], 0, normal[1]])
    p = np.array([at[0], 0, at[1]]) + n * (radius + 0.05)
    up = lambda y, out=0.0: p + n * out + [0, y, 0]
    with m.only(0, 1):
        m.hose([up(y1 + 0.02, -radius), up(y1 - 0.12, 0.02), up(y1 - 0.3)] + [up(y0 + 0.25)] + ([up(y0 + 0.10, 0.05), up(y0 + 0.05, 0.22)] if shoe else [up(y0)]), radius, material, 7)
    m.place(p[0], y1 + 0.05, p[2], turned)
    with large(m), m.same("hopper"):
        m.box([0, 0, 0], [0.34, 0.26, 0.26], material, bevel=0.015, taper=(1.25, 1.2), bottom=True)
    m.place()
    with near(m):
        for y in np.arange(y0 + 0.8, y1 - 0.4, 1.5): m.box(up(y) - n * 0.03, [0.24, 0.05, 0.24], "gun")
    m.stain("water", p + [0, y1 - 0.1, 0] - n * radius, (y1 - y0) * 0.95, 0.75)
    m.stain("rust", p + side * 0.10 + [0, y0 + (y1 - y0) * 0.6, 0] - n * radius, (y1 - y0) * 0.45, 0.35)
    m.stain("wet", up(y0) + n * 0.5, 0.75)


def gutter(m, a, b, normal, radius=0.09, material="iron_sheet"):
    """Along an edge of a roof."""
    a, b, n = np.asarray(a, float), np.asarray(b, float), unit(normal)
    a, b = a + n * radius, b + n * radius
    side = unit(b - a)
    with m.only(0, 1):
        m.sheet([[q + (n * np.cos(t) + np.array(UP) * np.sin(t)) * radius for t in np.linspace(np.pi, TURN, 6)] for q in ((a, b) if np.dot(np.cross(b - a, UP), n) > 0 else (b, a))], material)
        m.sheet([[q + (n * np.cos(t) + np.array(UP) * np.sin(t)) * radius * 0.8 for t in np.linspace(TURN, np.pi, 6)] for q in ((a, b) if np.dot(np.cross(b - a, UP), n) > 0 else (b, a))], "gun")
    return side


def vent_box(m, at, normal, wide=0.7, high=0.5, material="iron_sheet"):
    """Air comes out here, and the wall above it shows it."""
    n, side, turned = _way(normal)
    at = np.asarray(at, float)
    m.place(*at, turned)
    with large(m), m.same(f"vent box {wide}"):
        m.box([0, 0, 0.09], [wide, high, 0.18], material, bevel=0.015, bottom=True)
        for k in range(4): m.box([0, (k - 1.5) * high * 0.2, 0.19], [wide * 0.84, high * 0.09, 0.05], "black", bottom=True)
    m.place()
    m.stain("water", at - [0, high / 2, 0], 1.6, wide), m.stain("soot", at + [0, high * 0.7, 0], 0.6)


def cooler(m, at, normal, wide=0.85, high=0.62):
    """The box of an air conditioner with its fan, on two irons, and it drips."""
    n, side, turned = _way(normal)
    at = np.asarray(at, float)
    m.place(*at, turned)
    with large(m), m.same(f"cooler box {wide}"):
        m.box([0, 0, 0.23], [wide, high, 0.32], "pale", bevel=0.02, bottom=True)
        m.disc([-wide * 0.14, 0, 0.395], [0, 0, 1], high * 0.38, "black", 14)
    with m.only(0, 0):
        for s in (-1, 1): m.box([s * wide * 0.32, -high / 2 - 0.03, 0.2], [0.04, 0.05, 0.42], "gun", bottom=True)
        for t in np.arange(3) * np.pi / 3: m.box([-wide * 0.14, 0, 0.405], [high * 0.74 * abs(np.cos(t)) + 0.02, high * 0.74 * abs(np.sin(t)) + 0.02, 0.012], "gun")
    m.place()
    m.stain("rust", at - [side[0] * -wide * 0.3, high / 2, side[2] * -wide * 0.3], 1.9, 0.35), m.stain("water", at - [0, high / 2, 0], 2.4, 0.5)


def fuse_box(m, at, normal, wide=0.6, high=0.8, up=2.0):
    """Power comes in here."""
    n, side, turned = _way(normal)
    m.place(*np.asarray(at, float), turned)
    with near(m), m.same(f"fuse box {wide}"):
        m.box([0, 0, 0.11], [wide, high, 0.22], "pale", bevel=0.02, bottom=True)
    with m.only(0, 0):
        for s in (-0.15, 0.05, 0.2): m.hose([[s, high / 2 - 0.02, 0.1], [s, high / 2 + 0.2, 0.05], [s, high / 2 + up, 0.05]], 0.02, "black", 4)
        m.box([wide * 0.36, 0, 0.235], [0.03, 0.14, 0.03], "gun")
    m.sign("power", [0, high * 0.08, 0.222], [0, 0, 1], wide * 0.55, first=0, last=1)
    m.place()


def poster(m, kind, at, normal, high=0.9, frame=True, last=1):
    """A sign as a plate on a wall: what skins.py has drawn."""
    n, side, turned = _way(normal)
    m.place(*np.asarray(at, float), turned)
    with large(m), m.same(f"poster {high}"):
        m.box([0, 0, 0.02], [high * 1.08, high * 1.08, 0.05], "plank" if frame else "gun", bottom=True)
    m.sign(kind, [0, 0, 0.046], [0, 0, 1], high, first=0, last=last)
    m.place()
    m.stain("rust", np.asarray(at, float) - [0, high * 0.5, 0], 1.0, high * 0.8)


def ladder(m, at, normal, y0, y1, wide=0.5, cage=False):
    """Up a wall."""
    n, side, turned = _way(normal)
    p = np.array([at[0], 0, at[1]])
    gear.ladder(m, p + [0, y0, 0], p + [0, y1, 0], n, wide, max(3, int((y1 - y0) / 0.42)), 0.16)
    if cage:
        with m.only(0, 0), m.thin():
            rings = np.arange(y0 + 2.2, y1 + 0.5, 0.85)
            hoop = lambda y: [p + side * np.cos(t) * 0.36 + n * (0.16 + np.sin(t) * 0.62) + [0, y, 0] for t in np.linspace(0, np.pi, 7)]
            for y in rings: m.hose(hoop(y), 0.014, "gun", 4)
            for k in (1, 3, 5): m.tube(hoop(rings[0])[k], hoop(rings[-1])[k], 0.012, "gun", 4)
    m.stain("rust", p + [0, y1 * 0.6 + y0 * 0.4, 0], (y1 - y0) * 0.5, 0.6)


def aerial(m, x, y, z, high=2.4, bars=5, turned=0.4):
    m.place(x, y, z, turned)
    with near(m), m.thin():
        m.tube([0, 0, 0], [0, high, 0], 0.025, "steel", 5)
        m.tube([0, high * 0.94, -0.5], [0, high * 0.94, 0.7], 0.014, "steel", 4)
    with m.only(0, 0), m.thin():
        for k in range(bars): m.tube([-0.34 + 0.04 * k, high * 0.94, -0.45 + k * 0.26], [0.34 - 0.04 * k, high * 0.94, -0.45 + k * 0.26], 0.009, "steel", 4)
        for a in (0.4, 2.5, 4.6): m.tube([0, high * 0.7, 0], [np.sin(a) * 0.9, 0, np.cos(a) * 0.9], 0.006, "gun", 3)
    m.place()


def dish(m, x, y, z, radius=0.5, turned=0.0):
    m.place(x, y, z, turned)
    with near(m), m.same(f"dish {radius}"):
        m.tube([0, 0, 0], [0, radius * 1.3, 0], 0.04, "gun", 6)
    m.place(x, y + radius * 1.4, z, turned, -0.75)
    with near(m), m.same(f"dish bowl {radius}"):
        m.sheet([[[r * np.cos(t), r * np.sin(t), 0.32 * r * r / radius] for t in np.linspace(0, TURN, 14, endpoint=False)] for r in (radius, radius * 0.6, 0.01)][::-1], "pale", True)
        m.sheet([[[r * np.cos(t), r * np.sin(t), 0.32 * r * r / radius - 0.03] for t in np.linspace(0, TURN, 14, endpoint=False)] for r in (radius, radius * 0.6, 0.01)], "gun", True)
        m.tube([0, -radius * 0.5, 0.05], [0, 0, radius * 0.8], 0.012, "gun", 4)
    m.place()


def pipe_run(m, points, radius=0.09, material="steel", flanges=True, into=False):
    """A pipe with flanges at its bends. into: it ends in the ground, in a collar."""
    points = [np.asarray(p, float) for p in points]
    with m.only(0, 1):
        m.hose(points, radius, material, 8)
    if flanges:
        with m.only(0, 0):
            for a, b in zip(points[:-1], points[1:]):
                long = np.linalg.norm(b - a)
                if long > 1.2:
                    for t in (0.22 / long, 1 - 0.22 / long):
                        p, w = a + (b - a) * t, unit(b - a) * 0.03
                        m.tube(p - w, p + w, radius * 1.5, "gun", 10)
    if into:
        with near(m): m.lathe(points[-1], [(radius * 2.4, 0), (radius * 2.2, 0.10), (radius, 0.14)], "concrete", 10)
        m.stain("rust", points[-1], 0.5, 0.6), m.stain("wet", points[-1], 0.6)


def railing(m, points, high=1.0, material="gun", posts=1.6, rails=2):
    """points: x, y, z of its feet."""
    points = [np.asarray(p, float) for p in points]
    with m.only(0, 1), m.thin():
        for k in range(rails): m.hose([p + [0, high * (1 - 0.45 * k), 0] for p in points], 0.024, material, 4)
        for a, b in zip(points[:-1], points[1:]):
            count = max(1, int(np.linalg.norm(b - a) / posts))
            for t in np.arange(count + 1) / count: m.tube(a + (b - a) * t, a + (b - a) * t + [0, high, 0], 0.022, material, 4)


def shutters(m, at, normal, wide, high, paint="drum_green"):
    """Two leaves beside a window. at: the middle of its sill."""
    n, side, turned = _way(normal)
    m.place(*np.asarray(at, float), turned)
    with large(m), m.same(f"shutters {wide} {high} {paint}"):
        for s in (-1, 1):
            m.box([s * (wide * 0.75 + 0.05), high / 2, 0.05], [wide * 0.5, high, 0.05], paint, bottom=True, bevel=0.008)
            for k in range(6): m.box([s * (wide * 0.75 + 0.05), high * (0.14 + 0.145 * k), 0.085], [wide * 0.38, 0.05, 0.03], paint, bottom=True)
    m.place()


def deep_window(m, at, normal, wide=1.0, high=1.3, frame="pale", glass="homely", sill="concrete", bars=(1, 1), lintel=True):
    """A window with depth: a frame that stands out, glass that lies back, a sill that drips. at: the middle of its lower edge."""
    n, side, turned = _way(normal)
    at = np.asarray(at, float)
    m.place(*at, turned)
    w, h, t = wide / 2, high, 0.10
    with m.only(0, 2), m.same(f"glass {wide} {high} {glass}"):
        m.face([[-w, 0, 0.02], [w, 0, 0.02], [w, h, 0.02], [-w, h, 0.02]], glass)
    with large(m), m.same(f"frame {wide} {high} {frame}"):
        for s in (-1, 1): m.box([s * (w + t / 2), h / 2, 0.07], [t, h + 2 * t, 0.16], frame, bevel=0.012, bottom=True)
        m.box([0, h + t / 2, 0.07], [wide, t, 0.16], frame, bottom=True), m.box([0, -t / 2, 0.07], [wide, t, 0.16], frame, bottom=True)
        for k in range(bars[0]): m.box([wide * ((k + 1) / (bars[0] + 1) - 0.5), h / 2, 0.045], [0.05, h, 0.05], frame)
        for k in range(bars[1]): m.box([0, h * (k + 1) / (bars[1] + 1), 0.045], [wide, 0.05, 0.05], frame, bottom=True)
        m.box([0, -t - 0.035, 0.13], [wide + 0.42, 0.09, 0.32], sill, bevel=0.015, bottom=True)
        if lintel: m.box([0, h + t + 0.07, 0.08], [wide + 0.42, 0.16, 0.2], sill, bevel=0.015, bottom=True)
    m.place()
    for s in (-1, 1): m.stain("water", at + side * s * (w + 0.12) - [0, 0.16, 0], 1.5, 0.34)


def steps(m, x, y0, y1, z, wide=1.6, count=4, deep=0.3, turned=0.0, material="concrete"):
    """Up to a door, its upper edge at z of the place, down towards +z."""
    m.place(x, 0, z, turned)
    rise = (y1 - y0) / count
    with m.only(0, 2):
        for k in range(count): m.box([0, y0 + rise * (k + 0.5), deep * (count - k) - deep / 2], [wide, rise, deep], material, bevel=0.015)
    m.place()


def door(m, at, normal, wide=1.0, high=2.1, paint="team", frame="pale", lamp=True):
    """A door for people, with a lamp, a handle and a mat."""
    n, side, turned = _way(normal)
    at = np.asarray(at, float)
    m.place(*at, turned)
    with large(m), m.same(f"door {wide} {paint}"):
        m.box([0, high / 2, 0.02], [wide, high, 0.06], paint)
        for s in (-1, 1): m.box([s * (wide / 2 + 0.06), high / 2 + 0.05, 0.06], [0.12, high + 0.1, 0.16], frame, bevel=0.012)
        m.box([0, high + 0.06, 0.06], [wide, 0.12, 0.16], frame, bottom=True)
        m.box([0, high * 0.74, 0.052], [wide * 0.5, high * 0.22, 0.02], "warmglass" if hasattr(paints.Paint, "warmglass") else "homely", bottom=True)
        m.box([0, 0.02, 0.55], [wide * 0.8, 0.03, 0.55], "rubber")
        m.solid([[[-wide * 0.8, high + 0.32, 0.75], [wide * 0.8, high + 0.32, 0.75], [wide * 0.8, high + 0.50, 0.0], [-wide * 0.8, high + 0.50, 0.0]], [[-wide * 0.8, high + 0.25, 0.75], [wide * 0.8, high + 0.25, 0.75], [wide * 0.8, high + 0.32, 0.75], [-wide * 0.8, high + 0.32, 0.75]],
                 [[-wide * 0.8, high + 0.43, 0.0], [wide * 0.8, high + 0.43, 0.0], [wide * 0.8, high + 0.25, 0.75], [-wide * 0.8, high + 0.25, 0.75]]], "iron_sheet")
    with m.only(0, 0):
        m.box([wide * 0.36, high * 0.48, 0.09], [0.05, 0.16, 0.06], "brass", bottom=True)
        if lamp: m.box([0, high + 0.20, 0.12], [0.2, 0.08, 0.12], "lantern", bottom=True)
    m.place()
    m.tread(at + n * 0.3, 0.6, 0.5)


# ---- What gives a wall its shape ----

def chain(m, a, b, link=0.34, thick=0.045, sag=0.5, material="gun"):
    """Links from a to b, every second one turned."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    count = max(3, int(np.linalg.norm(b - a) / (link * 0.72)))
    at = lambda t: a + (b - a) * t - np.array([0, sag * 4 * t * (1 - t), 0])
    for k in range(count):
        p, q = at((k + 0.5) / count), at((k + 1.0) / count)
        way = unit(q - p)
        side = unit(np.cross(way, UP))
        side = side if k % 2 else np.cross(way, side)
        with large(m):
            m.hose([p + way * link / 2 * np.cos(t) + side * link * 0.30 * np.sin(t) for t in np.linspace(0, TURN, 9)], thick, material, 4)
    with m.only(2, 2), m.whole():
        m.hose([at(t) for t in np.linspace(0, 1, 5)], thick * 1.8, material, 3)


def anchor(m, at, normal, size=1.0, material="gun"):
    """The end of an iron beam that holds the wall from inside: an S on a plate."""
    n, side, turned = _way(normal)
    m.place(*np.asarray(at, float), turned)
    with large(m), m.same(f"anchor {size}"):
        m.hose([[size * x, size * y, 0.09] for x, y in ((0.26, 0.42), (0.10, 0.50), (-0.12, 0.42), (-0.14, 0.22), (0.0, 0.0), (0.14, -0.22), (0.12, -0.42), (-0.10, -0.50), (-0.26, -0.42))], 0.065 * size, material, 5)
        m.box([0, 0, 0.07], [0.30 * size, 0.30 * size, 0.18], material, bevel=0.02)
    m.place()
    m.stain("rust", np.asarray(at, float) - [0, size * 0.4, 0], 1.7, 0.6)


def outwards(faces):
    """The corners of each face in the order that lets it look away from the middle of all."""
    middle, good = np.mean([p for q in faces for p in q], 0), []
    for q in faces:
        q = np.asarray(q, float)
        way = sum(np.cross(q[k] - q[0], q[k + 1] - q[0]) for k in range(1, len(q) - 1))
        good.append(q if way @ (q.mean(0) - middle) > 0 else q[::-1])
    return good


def corbels(m, a, b, normal, y, step=0.95, size=(0.42, 0.70, 0.55), material="ashlar"):
    """Stones that carry what stands out above. a and b: x and z on the wall, y: their upper side."""
    n, side, turned = _way([normal[0], 0, normal[1]])
    a, b = np.asarray(a, float), np.asarray(b, float)
    long = np.linalg.norm(b - a)
    w, h, d = size
    for t in (np.arange(int(long / step)) + 0.5) / int(long / step):
        p = a + (b - a) * t
        m.place(p[0], y, p[1], turned)
        with m.only(0, 2), m.same(f"corbel {size}"):
            out = [(0, 0), (d, 0), (d, -h * 0.35), (d * 0.55, -h * 0.70), (0.0, -h)]
            f = lambda x: [[x, v, u] for u, v in out]
            faces = [f(w / 2), f(-w / 2)] + [[[-w / 2, out[k + 1][1], out[k + 1][0]], [w / 2, out[k + 1][1], out[k + 1][0]], [w / 2, out[k][1], out[k][0]], [-w / 2, out[k][1], out[k][0]]] for k in range(1, 4)]
            m.solid(outwards(faces), material, 0.03)
        m.place()


def main_pipe(m, points, radius=0.45, material="steelwork", step=1.6):
    """As thick as a man, with flanges that are bolted together."""
    points = [np.asarray(p, float) for p in points]
    with m.only(0, 2):
        m.hose(points, radius, material, 12)
    for a, b in zip(points[:-1], points[1:]):
        long = np.linalg.norm(b - a)
        if long < step: continue
        w = unit(b - a)
        s = unit(np.cross(w, UP if abs(w[1]) < 0.9 else [1.0, 0, 0]))
        o = np.cross(w, s)
        for t in np.linspace(0.12, 0.88, max(2, int(long / step))):
            p = a + (b - a) * t
            with large(m): m.tube(p - w * 0.09, p + w * 0.09, radius * 1.24, "gun", 14)
            for k in np.arange(10) * TURN / 10: m.bolts([p + (s * np.cos(k) + o * np.sin(k)) * radius * 1.24], s * np.cos(k) + o * np.sin(k), 0.05, "gun")
            m.stain("rust", p, 0.9, 0.9)


def lattice_mast(m, x, y, z, high=6.0, wide=0.8, material="gun", dishes=2):
    """A mast of angle iron with dishes, held by ropes."""
    m.place(x, y, z)
    foot = [np.array([a, 0, b]) * wide / 2 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    at = lambda k, t: foot[k % 4] * (1 - 0.72 * t) + np.array([0, high * t, 0])
    with m.only(0, 2), m.thin():
        for k in range(4): m.tube(at(k, 0), at(k, 1), 0.045, material, 4)
    with large(m), m.thin():
        for s in range(5):
            for k in range(4):
                m.tube(at(k, s / 5), at(k + 1, (s + 1) / 5), 0.024, material, 3, ends=False), m.tube(at(k, (s + 1) / 5), at(k + 1, (s + 1) / 5), 0.024, material, 3, ends=False)
        m.tube([0, high, 0], [0, high * 1.22, 0], 0.03, "steel", 4)
    m.place()
    for k in range(dishes): dish(m, x + (0.35 if k % 2 else -0.35), y + high * (0.48 + 0.2 * k), z + 0.2, 0.42 - 0.08 * k, 0.7 - 1.9 * k)


def stair(m, a, b, side, wide=1.0, material="gun", tread="steel"):
    """An iron stair from a up to b with railings. side: across it."""
    a, b, s = np.asarray(a, float), np.asarray(b, float), unit(side) * wide / 2
    count = max(3, int((b[1] - a[1]) / 0.24))
    way = unit([b[0] - a[0], 0, b[2] - a[2]])
    turned = np.arctan2(way[0], way[2])
    for k in range(count):
        p = a + (b - a) * (k + 0.5) / count
        m.place(*p, turned)
        with large(m), m.same(f"tread {wide}"): m.box([0, 0, 0], [wide, 0.05, 0.27], tread, bottom=True)
        m.place()
    with m.only(0, 2):
        for t in (-1, 1): m.solid([[a + s * t + [0, -0.16, 0], b + s * t + [0, -0.16, 0], b + s * t + [0, 0.10, 0], a + s * t + [0, 0.10, 0]], [a + s * t + [0, 0.10, 0], b + s * t + [0, 0.10, 0], b + s * t + [0, -0.16, 0], a + s * t + [0, -0.16, 0]]], material)
    for t in (-1, 1): railing(m, [a + s * t, b + s * t], 0.95, material, 1.1)
