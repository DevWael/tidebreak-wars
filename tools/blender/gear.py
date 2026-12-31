"""What a crew hangs on its machine. Each thing is a real shape on the near levels and light and shade on the far ones, and is told where it is
fixed: hooks, straps and clamps come with it. Written for a surface that looks up (or out, with m.place turned); lengths in m."""
import numpy as np

import details as d
import paints
from make_models import UP, noise, unit

TURN = 2 * np.pi


def _net(s):
    """Cords with rags in them."""
    cord = np.minimum(np.abs(((s.a + s.b) / 0.075) % 1 - 0.5), np.abs(((s.a - s.b) / 0.075) % 1 - 0.5)) * 2
    rag = noise(s.P, 0.10, 181)
    colour = np.array([0.150, 0.155, 0.085]) * (0.45 + 1.1 * rag)[..., None] + np.array([0.06, 0.02, 0.0]) * (rag > 0.58)[..., None]
    return colour * (0.5 + 0.7 * np.clip(cord * 2.2, 0, 1))[..., None], 0.96, 0.0, 0, -0.012 * np.clip(1 - cord * 2.2, 0, 1)


def _rusty(s):
    """Steel that has lain in the rain: brown and orange, dark in its pits."""
    a, b = noise(s.P, 0.30, 182), noise(s.P, 0.05, 183)
    return (np.array([0.205, 0.155, 0.120]) + np.array([0.200, 0.105, 0.050]) * (a * b * 1.7)[..., None]) * (0.62 + 0.7 * b)[..., None], 0.80, 0.35, 0, 0.004 * b


paints.Paint.net, paints.Paint.rusty = staticmethod(_net), staticmethod(_rusty)
paints.SOFT |= {"net"}
paints.BARE |= dict(rusty=0.7)


def near(m): return m.only(0, 1)


def grab(m, a, b, out=0.07, radius=0.016, normal=UP, material="gun"):
    """A handle to hold on to."""
    a, b, n = np.asarray(a, float), np.asarray(b, float), unit(normal)
    c = unit(b - a) * out * 0.4
    with m.only(0, 0), m.thin():
        m.hose([a, a + n * out * 0.8 + c * 0.2, a + n * out + c, b + n * out - c, b + n * out * 0.8 - c * 0.2, b], radius, material, 5)
    with m.baked():
        for p in (a, b):
            m.bolts([p + unit(b - a) * k for k in (-0.035, 0.035)], n, 0.013)


def eye(m, at, normal=UP, along=(0, 0, 1), radius=0.07, thick=0.022, material="gun"):
    """A ring to lift it by."""
    at, n, l = np.asarray(at, float), unit(normal), unit(along)
    with m.only(0, 0):
        m.hose([at + l * radius * np.cos(t) + n * (radius * np.sin(t) + 0.01) for t in np.linspace(-0.25, np.pi + 0.25, 8)], thick, material, 5)
        m.box(at, [0.10, 0.04, 0.10], material)


def hinge(m, at, along, normal=UP, long=0.16, radius=0.022, material="gun"):
    at, l, n = np.asarray(at, float), unit(along) * long / 2, unit(normal)
    with m.only(0, 0):
        m.tube(at - l + n * radius * 0.6, at + l + n * radius * 0.6, radius, material, 6)
    side = np.cross(unit(along), n)
    with m.baked():
        for s in (-1, 1):
            m.bolts([at + side * s * 0.055 + l * k for k in (-0.6, 0.6)], n, 0.012)


def flap(m, quad, a=(0, 1), b=(0, 1), material="plain", thick=0.035, hinges="b0", bolts=0.0, handle=True, name=None):
    """A lid over an opening: a raised plate with hinges on one edge and a handle by the other. hinges: b0 below, b1 above, a0 and a1 at the sides."""
    top = d.plate(m, quad, a, b, thick, material, 0.012, bolts)
    normal = unit(np.cross(top[1] - top[0], top[3] - top[0]))
    edge = {"b0": (0, 1), "a1": (1, 2), "b1": (2, 3), "a0": (3, 0)}[hinges]
    p, q = top[edge[0]], top[edge[1]]
    for t in (0.2, 0.8):
        hinge(m, p + (q - p) * t, q - p, normal, min(0.16, np.linalg.norm(q - p) * 0.25))
    if handle:
        far = (top[(edge[1] + 1) % 4] + top[(edge[1] + 2) % 4]) / 2
        inside = far + (np.mean(top, 0) - far) * 0.28
        way = unit(q - p) * 0.07
        grab(m, inside - way, inside + way, 0.045, 0.012, normal)
        m.tread(inside, 0.16, 0.45)
    return top


def jerry(m, x, y, z, turned=0.0, material="plain", name="jerry"):
    """A can for water or fuel, 0.35 wide, 0.47 high, 0.17 deep, in its frame with a strap."""
    m.place(x, y, z, turned)
    with near(m), m.same(f"{name} {material}"):
        m.slab([(-0.170, 0.080), (0.170, 0.080), (0.170, -0.080), (-0.170, -0.080)], 0.02, 0.43, material, bevel=0.030)
        m.box([-0.105, 0.447, 0], [0.075, 0.05, 0.075], "gun", bevel=0.012)
        with m.baked():
            for s in (-1, 1):
                for a, b in (((-0.12, 0.08), (0.12, 0.37)), ((-0.12, 0.37), (0.12, 0.08))):
                    m.tube([a[0], a[1], s * 0.082], [b[0], b[1], s * 0.082], 0.012, material, 8)
            m.box([0, 0.225, 0], [0.352, 0.045, 0.176], "strap")
    with m.only(0, 0), m.same(f"{name} handles"):
        for s in (-0.045, 0, 0.045):
            m.hose([[-0.045, 0.425, s], [-0.03, 0.475, s], [0.11, 0.475, s], [0.135, 0.425, s]], 0.011, "gun", 4)
        for s in (-1, 1):
            m.box([0, 0.035, s * 0.095], [0.36, 0.05, 0.012], "gun")
            m.box([s * 0.178, 0.10, 0], [0.012, 0.18, 0.05], "gun")
    m.place()


def spare_wheel(m, at, normal, radius=0.5, wide=0.26, hub="pale", name="spare", lugs=16):
    """It lies or hangs with its back on a plate."""
    at, n = np.asarray(at, float), unit(normal)
    a = unit(np.cross(n, UP if abs(n[1]) < 0.9 else [0, 0, 1.0]))
    b = np.cross(n, a)
    ring = lambda h, r, sides: [at + n * h + (a * np.cos(t) + b * np.sin(t)) * r for t in np.linspace(0, TURN, sides, endpoint=False)]
    with m.only(0, 2), m.same(name):
        m.sheet([ring(h, r, 16) for h, r in ((0.0, radius * 0.88), (wide * 0.14, radius), (wide * 0.86, radius), (wide, radius * 0.90), (wide * 1.02, radius * 0.72), (wide * 0.92, radius * 0.60))], "rubber", True, 34)
    with near(m), m.same(name + " hub"):
        m.sheet([ring(h, r, 16) for h, r in ((wide * 0.93, radius * 0.61), (wide * 0.72, radius * 0.55), (wide * 0.62, radius * 0.24), (wide * 0.78, radius * 0.20), (wide * 0.78, 0.001))], hub, True, 34)
    with m.baked():
        m.bolts([at + n * wide * 0.66 + (a * np.cos(t) + b * np.sin(t)) * radius * 0.38 for t in np.linspace(0, TURN, 8, endpoint=False)], n, 0.022, "gun")
        for t in np.linspace(0, TURN, lugs, endpoint=False):
            out, along = a * np.cos(t) + b * np.sin(t), b * np.cos(t) - a * np.sin(t)
            for low, high, skew in ((0.10, 0.47, 0.0), (0.53, 0.90, 0.5)):
                c = [at + n * wide * h + (out + along * (skew + k) * TURN / lugs * 0.55) * radius for h, k in ((low, -0.5), (low, 0.5), (high, 0.5), (high, -0.5))]
                top = [p + out * 0.022 for p in c]
                if np.dot(np.cross(top[1] - top[0], top[3] - top[0]), out) < 0:
                    c, top = c[::-1], top[::-1]
                m.solid([top] + [[c[k], c[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], "rubber")
    with m.only(0, 0):
        m.tube(at + n * wide * 0.7, at + n * wide * 1.12, radius * 0.07, "gun", 6)


def spare_links(m, a, b, normal, high=0.34, count=6, material="rusty", name="links"):
    """Links of a track side by side on a wall, held by a bar. a to b along the lower edge."""
    a, b, n = np.asarray(a, float), np.asarray(b, float), unit(normal)
    way = (b - a) / count
    up = np.cross(n, unit(b - a))
    up = up if up[1] > -0.01 else -up
    long = np.linalg.norm(way)
    with near(m):
        for k in range(count):
            p = a + way * (k + 0.5)
            quad = [p - way * 0.46, p + way * 0.46, p + way * 0.46 + up * high, p - way * 0.46 + up * high]
            quad = quad if np.dot(np.cross(quad[1] - quad[0], quad[3] - quad[0]), n) > 0 else [quad[1], quad[0], quad[3], quad[2]]
            d.plate(m, quad, thick=0.055, material=material, bevel=0.012)
            with m.baked():
                for s in (0.22, 0.78):
                    c = p + up * high * s + n * 0.055
                    m.tube(c, c + n * 0.03, long * 0.20, material, 10)
                m.tube(p - way * 0.5 + up * 0.02 + n * 0.05, p - way * 0.5 + up * (high - 0.02) + n * 0.05, 0.016, "gun", 8)
    with m.only(0, 0):
        m.tube(a + up * high * 0.5 + n * 0.075 - unit(way) * 0.05, b + up * high * 0.5 + n * 0.075 + unit(way) * 0.05, 0.02, "gun", 5)


def beam(m, a, b, radius=0.15, straps=2, name="log"):
    """A trunk to put under the tracks when it is stuck."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    along = unit(b - a)
    side = unit(np.cross(along, UP))
    up = np.cross(side, along)
    with m.only(0, 2), m.same(name):
        m.loft([[a + (b - a) * t + (up * np.cos(k) + side * np.sin(k)) * radius * (r + 0.05 * np.sin(3 * k + 5 * t)) for k in np.linspace(0, TURN, 10, endpoint=False)] for t, r in ((0, 1.02), (0.35, 0.96), (0.7, 1.03), (1, 0.93))], "wood", crease=60)
    with near(m):
        for t in np.linspace(0.18, 0.82, straps):
            p = a + (b - a) * t
            m.tube(p - along * 0.025, p + along * 0.025, radius * 1.12, "gun", 10)


def net(m, x, y, z, long=1.2, wide=0.45, high=0.28, turned=0.0, name="net", seed=3):
    """A net for hiding, thrown together, with a strap over it."""
    rng = np.random.default_rng(seed)
    m.place(x, y, z, turned)
    lumps = rng.normal(0, 1, (5, 9))
    with m.only(0, 2), m.same(name):
        rows = []
        for i, u in enumerate(np.linspace(-1, 1, 5)):
            fat = (1 - abs(u) ** 3) ** 0.5 if abs(u) < 1 else 0.35
            rows.append([[u * long / 2 + 0.03 * lumps[i, k % 9], max(0.0, np.sin(t)) * high * max(fat, 0.4) * (1 + 0.16 * lumps[i, k % 9]), -np.cos(t) * wide / 2 * max(fat, 0.55) * (1 + 0.12 * lumps[i, (k + 4) % 9])] for k, t in enumerate(np.linspace(0, np.pi, 9))])
        m.sheet(rows, "net", crease=70)
    with m.only(0, 0):
        for u in (-0.42, 0.42):
            m.hose([[u * long / 2, max(0, np.sin(t)) * high * 1.06, -np.cos(t) * wide / 2 * 1.02] for t in np.linspace(0, np.pi, 6)], 0.018, "strap", 4)
    m.place()


def bucket(m, x, y, z, radius=0.15, high=0.26, material="steel"):
    with near(m), m.same(f"bucket {material}"):
        m.lathe([x, y, z], [(radius * 0.76, 0), (radius * 0.94, high * 0.9), (radius * 1.04, high), (radius * 0.94, high), (radius * 0.72, high * 0.25)], material, 12, cap="black")
    with m.only(0, 0):
        m.hose([[x - radius, y + high * 0.95, z], [x - radius * 0.7, y + high * 0.72, z + radius * 0.95], [x + radius * 0.7, y + high * 0.72, z + radius * 0.95], [x + radius, y + high * 0.95, z]], 0.009, "gun", 4)


def shovel(m, a, b, normal=UP, kind="shovel"):
    """A tool along a line, its iron at b, in two clamps."""
    a, b, n = np.asarray(a, float), np.asarray(b, float), unit(normal)
    way, long = unit(b - a), np.linalg.norm(b - a)
    side = np.cross(n, way)
    a, b = a + n * 0.045, b + n * 0.045
    with m.only(0, 1):
        m.tube(a, b - way * long * 0.18, 0.019, "wood", 6)
    with m.only(0, 1):
        if kind == "shovel":
            p = b - way * 0.26
            m.solid([[p - side * 0.085, p + side * 0.085, b + side * 0.075, b + way * 0.05, b - side * 0.075]] if np.dot(np.cross(side, way), n) > 0 else [[b - side * 0.075, b + way * 0.05, b + side * 0.075, p + side * 0.085, p - side * 0.085]], "steel")
        elif kind == "axe":
            p = b - way * 0.14
            m.solid([[p - side * 0.03 - way * 0.05 + n * 0.02, p + side * 0.17 - way * 0.09 + n * 0.005, p + side * 0.17 + way * 0.09 + n * 0.005, p - side * 0.03 + way * 0.05 + n * 0.02]] if np.dot(np.cross(side, way), n) > 0 else [[p - side * 0.03 + way * 0.05 + n * 0.02, p + side * 0.17 + way * 0.09 + n * 0.005, p + side * 0.17 - way * 0.09 + n * 0.005, p - side * 0.03 - way * 0.05 + n * 0.02]], "steel")
            m.box(p + n * 0.0, [0.07, 0.05, 0.07], "steel")
        else:    # a pick, or a crowbar
            p = b - way * 0.10
            m.hose([p - side * 0.27 - way * 0.05, p - side * 0.12, p, p + side * 0.12, p + side * 0.27 - way * 0.05], 0.022, "steel", 5)
    with m.only(0, 0):
        for t in (0.22, 0.62):
            p = a + (b - a) * t
            m.solid([[p + side * s + way * w + n * 0.03 for s, w in ((-0.035, -0.02), (0.035, -0.02), (0.035, 0.02), (-0.035, 0.02))][::1 if np.dot(np.cross(side, way), n) > 0 else -1]], "gun")


def rope(m, points, radius=0.026, name=None):
    """A steel rope or a tow rope, with eyes at its ends."""
    points = np.asarray(points, float)
    with m.only(0, 1):
        m.hose(points, radius, "rope", 5)
    with m.only(0, 0):
        for p, q in ((points[0], points[1]), (points[-1], points[-2])):
            way = unit(p - q)
            side = unit(np.cross(way, UP if abs(way[1]) < 0.9 else [1.0, 0, 0]))
            m.hose([p + way * 0.07 * (1 - np.cos(t)) + side * 0.055 * np.sin(t) for t in np.linspace(0, TURN, 7)], radius * 0.85, "steel", 4)


def coil(m, x, y, z, radius=0.22, turns=3, thick=0.026, name="coil"):
    """A rope that lies in rings."""
    with m.only(0, 1), m.same(name):
        m.hose([[x + (radius + 0.012 * np.sin(3 * t)) * np.cos(t), y + thick + thick * 1.7 * t / TURN, z + (radius + 0.02 * np.cos(2 * t)) * np.sin(t)] for t in np.linspace(0, TURN * turns, 10 * turns)], thick, "rope", 5)


def ladder(m, a, b, normal, wide=0.36, rungs=4, out=0.09, material="gun"):
    """Steps up a wall from a to b."""
    a, b, n = np.asarray(a, float), np.asarray(b, float), unit(normal)
    side = unit(np.cross(b - a, n)) * wide / 2
    with m.only(0, 1), m.thin():
        for s in (-1, 1):
            m.hose([a + side * s, a + side * s + n * out, b + side * s + n * out, b + side * s], 0.017, material, 5)
        for t in np.linspace(0.08, 0.92, rungs):
            p = a + (b - a) * t + n * out
            m.tube(p - side, p + side, 0.015, material, 5, ends=False)
            m.tread(p, 0.12, 0.3)


def rung(m, at, normal, along=(0, 0, 1), wide=0.30, out=0.13):
    """One step of bent iron."""
    at, n, l = np.asarray(at, float), unit(normal), unit(along) * wide / 2
    with m.only(0, 1), m.thin():
        m.hose([at - l, at - l + n * out, at + l + n * out, at + l], 0.02, "gun", 5)
    m.tread(at, 0.25, 0.4)


def flask(m, a, b, radius=0.075, material="red"):
    """A bottle: against fire, or with air for the brakes."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = unit(b - a)
    with m.only(0, 1):
        m.tube(a, b, radius, material, 10, bevel=0.018)
        m.tube(b, b + way * 0.07, radius * 0.42, "brass", 6)
    with m.only(0, 0):
        for t in (0.25, 0.75):
            p = a + (b - a) * t
            m.tube(p - way * 0.014, p + way * 0.014, radius * 1.10, "gun", 10)


def helmet(m, x, y, z, turned=0.0, material="plain"):
    m.place(x, y, z, turned)
    with near(m), m.same(f"helmet {material}"):
        m.lathe([0, 0, 0], [(0.150, 0), (0.138, 0.02), (0.128, 0.08), (0.090, 0.135), (0.03, 0.155)], material, 12, cap=material)
    m.place()


def sandbags(m, a, b, count=5, high=0.15, name="bag", rows=1):
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = (b - a) / count
    turned = np.arctan2(way[0], way[2])
    for r in range(rows):
        for k in range(count - r % 2):
            m.place(*(a + way * (k + 0.5 + 0.5 * (r % 2)) + [0, r * high * 0.86, 0]), turned + 0.05 * np.sin(k * 2.3 + r))
            with m.only(0, 2), m.same(name):
                long = np.linalg.norm(way) * 0.52
                m.loft([[[w * 0.17 * np.cos(t), high * 0.5 + h * high * 0.52 * np.sin(t), u * long] for t in np.linspace(0, TURN, 8, endpoint=False)] for u, w, h in ((-1, 0.62, 0.50), (-0.75, 1.0, 0.95), (0.75, 1.0, 0.95), (1, 0.62, 0.50))], "sack", crease=60)
            m.place()


def bench(m, a, b, deep=0.36, high=0.42, planks=3):
    """A seat of planks on iron feet, from a to b along its back edge."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = unit(b - a)
    side = np.cross(UP, way)
    turned = np.arctan2(way[0], way[2])
    for k in range(planks):
        m.place(*((a + b) / 2 + side * deep * (k + 0.5) / planks + [0, high, 0]), turned)
        with near(m), m.same(f"plank {np.linalg.norm(b - a):.2f}"):
            m.box([0, 0, 0], [deep / planks * 0.86, 0.035, np.linalg.norm(b - a)], "wood", bottom=True, bevel=0.006)
        m.place()
    with m.only(0, 0):
        for t in (0.12, 0.88):
            p = a + (b - a) * t
            m.hose([p, p + [0, high - 0.03, 0], p + side * deep + [0, high - 0.03, 0], p + side * deep], 0.016, "gun", 4)


def mudflap(m, x, y0, y1, z, wide=0.5):
    with m.only(0, 1):
        m.box([x, (y0 + y1) / 2, z], [wide, y1 - y0, 0.03], "rubber", bottom=True)
        m.box([x, y1 - 0.02, z], [wide + 0.02, 0.05, 0.05], "gun")


def weld_ring(m, corners):
    """A bead of welding around a plate."""
    corners = [np.asarray(c, float) for c in corners]
    m.weld([*corners, corners[0]], 0.016)


def cable_run(m, points, clamps=4, radius=0.012):
    """A cable to a lamp, along the plates."""
    points = np.asarray(points, float)
    with m.only(0, 0), m.thin():
        m.hose(points, radius, "black", 4)


def cloth(m, corners, material="canvas", thick=0.016):
    """Something flat with two sides: washing, a kite, a leaf. A face without thickness is taken for one that nobody can see."""
    a = np.asarray(corners, float)
    n = unit(np.cross(a[1] - a[0], a[-1] - a[0])) * thick / 2
    top, low = a + n, a - n
    with near(m):
        m.solid([top, low[::-1]] + [[low[k], low[(k + 1) % len(a)], top[(k + 1) % len(a)], top[k]] for k in range(len(a))], material)


# ---- Shapes that a machine is known by: horns, joints, chains, people, rooms behind glass ----

paints.WORN["drill"] = (paints.cloth, (0.54, 0.51, 0.36))
paints.Paint.drill = staticmethod(lambda s: paints.cloth(s, (0.54, 0.51, 0.36)))
paints.SOFT |= {"drill"}


def curve(points, count):
    """A smooth way through points."""
    p = np.asarray(points, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for t in np.linspace(0, len(p) - 3, count):
        n = min(int(t), len(p) - 4)
        u, a, b, c, e = t - n, *p[n:n + 4]
        out.append(0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - e) * u * u + (3 * b - a - 3 * c + e) * u ** 3))
    return np.array(out)


def horn(m, points, radii, material, rings=9, deep=0.13, sides=12, flat=1.0, wound=0.0, keel=0.0, first=0.0, last=1.0):
    """A horn that has grown: rings as on that of a ram (rings, deep), or wound like a corkscrew with a sharp keel (wound: in turns, keel, flat). first, last: only a piece of it."""
    if rings:
        rows = [(k + a) / rings * 1.0 for k in range(rings) for a in (0.0, 0.72, 0.93)] + [1.0]
        swell = [1 + deep * a for _ in range(rings) for a in (0.0, 1.0, 1.0)] + [1.0]
    else:
        rows, swell = list(np.linspace(0, 1, 37 if wound else 13)), None
        swell = [1.0] * len(rows)
    way, sections = curve(points, 121), []
    radii = np.asarray(radii, float)
    side = None
    for t, k in zip(rows, swell):
        t = first + (last - first) * t
        at = lambda q: np.array([np.interp(q * 120, np.arange(121), way[:, i]) for i in range(3)])
        along = unit(at(min(t + 0.01, 1)) - at(max(t - 0.01, 0)))
        side = unit(np.cross(UP, along)) if side is None else unit(side - along * (side @ along))
        up = np.cross(along, side)
        r = np.interp(t, np.linspace(0, 1, len(radii)), radii) * k
        turn = wound * TURN * t
        a_, b_ = side * np.cos(turn) + up * np.sin(turn), up * np.cos(turn) - side * np.sin(turn)
        sections.append([at(t) + r * (1 + keel * max(np.cos(q), 0) ** 6) * (a_ * np.cos(q) + b_ * np.sin(q) * flat) for q in np.arange(sides) * TURN / sides])
    n = len(sections)
    m.loft(sections, material, crease=38 if rings else 50, coarse=(sorted({0, n - 1, *range(0, n, 3 if n < 30 else 4)}), range(0, sides, 2)))


def ram(m, a, b, thick=0.09, share=0.55, last=1, body="gun"):
    """A cylinder with its rod, and an eye at each end."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    along, middle = unit(b - a), a + (b - a) * share
    with m.only(0, last):
        m.tube(a, middle, thick, body, 9), m.tube(middle, b, thick * 0.55, "steel", 7)
    with m.only(0, min(last, 1)):
        m.tube(middle - along * thick * 0.9, middle + along * thick * 0.15, thick * 1.22, "gun", 9)
        across = unit(np.cross(along, UP if abs(along[1]) < 0.9 else [1.0, 0, 0]))
        for p in (a, b):
            m.tube(p - across * thick * 1.2, p + across * thick * 1.2, thick * 0.95, "gun", 8)


def joint(m, at, axis, radius, wide, caps="steel", last=2):
    """A hinge as thick as an arm, with a cap and its bolts at each end."""
    at, axis = np.asarray(at, float), unit(axis)
    with m.only(0, last):
        m.tube(at - axis * wide / 2, at + axis * wide / 2, radius, "gun", 14, bevel=0.02)
    with m.only(0, min(last, 1)):
        for s in (1, -1):
            m.tube(at + axis * s * wide / 2, at + axis * s * (wide / 2 + 0.05), radius * 0.70, caps, 12)
            a = unit(np.cross(axis, UP if abs(axis[1]) < 0.9 else [1.0, 0, 0]))
            b = np.cross(axis, a)
            m.bolts([at + axis * s * (wide / 2 + 0.05) + (a * np.cos(t) + b * np.sin(t)) * radius * 0.48 for t in np.arange(6) * TURN / 6], axis * s, radius * 0.10)


def chain(m, a, b, link=0.24, thick=0.034, material="gun", slack=0.0):
    """A chain of real links from near, a rod from afar."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    count = max(3, int(round(np.linalg.norm(b - a) / (link * 0.74))))
    at = lambda t: a + (b - a) * t - UP * slack * 4 * t * (1 - t)
    for k in range(count):
        p, q = at(k / count), at((k + 1) / count)
        along, c = unit(q - p), (p + q) / 2
        side = unit(np.cross(along, UP if abs(along[1]) < 0.95 else [1.0, 0, 0]))
        side = side if k % 2 else np.cross(along, side)
        with near(m):
            m.hose([c + along * link * 0.5 * np.cos(t) + side * link * 0.27 * np.sin(t) for t in np.linspace(0, TURN, 9)], thick, material, 5)
    with m.only(2, 3):
        m.tube(a, b, thick * 1.7, material, 5, ends=False)


def bust(m, x, y, z, turned=0.0, cap="black", big=1.0):
    """Somebody at a window: a head with a cap and shoulders, dark before the light."""
    m.place(x, y, z, turned)
    k = big
    with near(m), m.same(f"bust {cap} {big}"):
        m.loft([[[w * k * np.cos(t), h * k, -e * k * np.sin(t)] for t in np.arange(8) * TURN / 8] for h, w, e in ((0, 0.20, 0.11), (0.17, 0.215, 0.11), (0.23, 0.13, 0.08), (0.27, 0.05, 0.05))], "drill", crease=60)
        m.lathe([0, 0.26 * k, 0.01], [(0.05 * k, 0), (0.088 * k, 0.05 * k), (0.092 * k, 0.12 * k)], "skin", 8)
        m.lathe([0, 0.37 * k, 0.01], [(0.105 * k, 0), (0.098 * k, 0.06 * k), (0.05 * k, 0.11 * k)], cap, 8, cap=cap)
    m.place()


def commando(m, x, y, z, turned=0.0, holds=True):
    """Somebody who sits astride in a boat: boots, knees, a vest with pouches, arms, a weapon across the chest, goggles below the helmet. A little larger than life, so that one can count them from above."""
    m.place(x, y, z, turned)
    o = lambda h, w, e, c: [[w * np.cos(t), h, c - e * np.sin(t)] for t in np.arange(10) * TURN / 10]
    with m.same(f"commando {holds}"):
        with m.only(0, 1):
            m.box([0, 0.26, -0.10], [0.34, 0.52, 0.66], "iron", bevel=0.03, taper=(0.8, 0.95)), m.box([0, 0.55, -0.10], [0.32, 0.09, 0.62], "black", bevel=0.03)
            for s in (1, -1):
                m.tube([s * 0.11, 0.62, -0.08], [s * 0.29, 0.58, 0.32], 0.105, "drill", 8, thin=0.088), m.tube([s * 0.29, 0.60, 0.33], [s * 0.31, 0.16, 0.24], 0.084, "drill", 8, thin=0.066)
                m.box([s * 0.31, 0.09, 0.30], [0.14, 0.18, 0.32], "boots", bevel=0.03, taper=(0.9, 0.7))
                m.box([s * 0.293, 0.585, 0.375], [0.13, 0.15, 0.08], "black", bevel=0.02)    # a guard on the knee
            m.loft([o(0.60, 0.20, 0.15, -0.09), o(0.78, 0.185, 0.13, -0.04), o(1.00, 0.255, 0.155, 0.02), o(1.10, 0.23, 0.12, 0.03), o(1.17, 0.08, 0.08, 0.04)], "drill", crease=60)
            m.loft([o(0.76, 0.205, 0.155, -0.045), o(1.00, 0.262, 0.185, 0.018), o(1.09, 0.17, 0.155, 0.03)], "strap", crease=50)
            for a in (-0.12, 0.0, 0.12):
                m.box([a, 0.83, 0.155], [0.095, 0.15, 0.07], "sack", bevel=0.012)
            m.box([0, 0.97, -0.20], [0.27, 0.32, 0.13], "drill", bevel=0.03)
            for s in (1, -1):
                hand = np.array([s * 0.15, 0.80 + (0.06 * s if holds else 0), 0.36]) if holds else np.array([s * 0.30, 0.72, 0.36])
                elbow = np.array([s * 0.37, 0.80, 0.12])
                m.tube([s * 0.25, 1.05, 0.02], elbow, 0.082, "drill", 7, thin=0.066), m.tube(elbow, hand, 0.064, "drill", 7, thin=0.050)
                m.box(hand, [0.08, 0.09, 0.09], "black", bevel=0.02)
            if holds:
                m.tube([-0.26, 0.75, 0.385], [0.42, 0.965, 0.385], 0.022, "gunmetal", 6), m.box([0.02, 0.84, 0.385], [0.34, 0.085, 0.055], "gunmetal", bevel=0.012), m.box([-0.24, 0.755, 0.385], [0.22, 0.11, 0.045], "wood", bevel=0.012), m.box([0.03, 0.74, 0.385], [0.06, 0.17, 0.04], "gunmetal", bevel=0.01)
            m.lathe([0, 1.15, 0.05], [(0.062, 0), (0.105, 0.06), (0.118, 0.14), (0.112, 0.20)], "skin", 10)
            m.box([0, 1.305, 0.145], [0.19, 0.065, 0.06], "visor", bevel=0.015), m.box([0, 1.305, 0.05], [0.245, 0.04, 0.20], "strap")
            m.lathe([0, 1.32, 0.04], [(0.158, 0), (0.152, 0.03), (0.140, 0.09), (0.095, 0.15), (0.03, 0.17)], "team", 12, cap="team")
        with m.only(2):
            m.box([0, 0.34, -0.02], [0.62, 0.62, 0.66], "drill", taper=(0.6, 0.6)), m.lathe([0, 0.62, 0], [(0.22, 0), (0.30, 0.38), (0.10, 0.56)], "drill", 7), m.lathe([0, 1.16, 0.04], [(0.12, 0), (0.17, 0.15), (0.10, 0.30)], "team", 7, cap="team")
        with m.only(3):
            m.box([0, 0.75, 0], [0.5, 1.3, 0.5], "drill", "team", taper=(0.7, 0.7))
    m.place()
