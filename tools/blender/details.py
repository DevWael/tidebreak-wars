"""Details for a Forge: some are shapes on the near levels, the small parts are only in the dense shape. All of it can be seen from
above and from the side, so the far levels keep it as light and shade."""
import numpy as np

from make_models import UP, unit


def on(quad, a, b, out=0.0):
    """A place on a piece with four corners: a from its first to its second corner, b from there to the third."""
    q = np.asarray(quad, float)
    normal = unit(np.cross(q[1] - q[0], q[3] - q[0]))
    return (q[0] * (1 - a) + q[1] * a) * (1 - b) + (q[3] * (1 - a) + q[2] * a) * b + normal * out


def plate(m, quad, a=(0, 1), b=(0, 1), thick=0.05, material="enamel", bevel=0.015, bolts=0.0, low=-0.02, slope=0.0):
    """A plate screwed onto a flat piece. slope: how much smaller its outside is, in m."""
    corners = [(a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1])]
    foot, top = [on(quad, *c, low) for c in corners], [on(quad, *c, thick) for c in corners]
    if slope:
        top = [t + (unit(top[k - 1] - t) + unit(top[(k + 1) % 4] - t)) * slope for k, t in enumerate(top)]
    m.solid([top] + [[foot[k], foot[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], material, bevel)
    if bolts:
        normal = unit(np.cross(top[1] - top[0], top[3] - top[0]))
        inner = [t + (unit(top[k - 1] - t) + unit(top[(k + 1) % 4] - t)) * 0.06 for k, t in enumerate(top)]
        for k in range(4):
            m.row(inner[k], inner[(k + 1) % 4], normal, bolts, 0.018)
    return top


def tiles(m, quad, across, up, gap=0.035, thick=0.07, material="enamel", bevel=0.018, edge=0.02, bolts=True, skip=(), slope=0.0):
    """Blocks of armour side by side, with gaps between them."""
    q = np.asarray(quad, float)
    wide, high = np.linalg.norm(q[1] - q[0]), np.linalg.norm(q[3] - q[0])
    g, h, e, f = gap / wide / 2, gap / high / 2, edge / wide, edge / high
    for i in range(across):
        for j in range(up):
            if (i, j) in skip:
                continue
            a = [e + (1 - 2 * e) * i / across + g, e + (1 - 2 * e) * (i + 1) / across - g]
            b = [f + (1 - 2 * f) * j / up + h, f + (1 - 2 * f) * (j + 1) / up - h]
            top = plate(m, quad, a, b, thick, material, bevel, slope=slope)
            if bolts:
                normal, middle = unit(np.cross(top[1] - top[0], top[3] - top[0])), np.mean(top, 0)
                m.bolts([t + unit(middle - t) * 0.075 for t in top], normal, 0.02)


def louvres(m, quad, a=(0, 1), b=(0, 1), count=8, deep=0.06, material="pale", frame=0.05):
    """Slats over a dark hole, in a frame. On the light levels it is one flat piece."""
    inner = [on(quad, x, y, 0.012) for x, y in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    m.face(inner, "dark")
    normal = unit(np.cross(inner[1] - inner[0], inner[3] - inner[0]))
    up = unit(inner[3] - inner[0])
    with m.baked():
        for k in range(count):
            t = (k + 0.5) / count
            left, right = inner[0] * (1 - t) + inner[3] * t, inner[1] * (1 - t) + inner[2] * t
            half = np.linalg.norm(inner[3] - inner[0]) / count * 0.44
            m.solid([[left - up * half + normal * deep * 0.75, right - up * half + normal * deep * 0.75, right + up * half + normal * deep * 0.15, left + up * half + normal * deep * 0.15]], material)
            m.solid([[left - up * half, right - up * half, right - up * half + normal * deep * 0.75, left - up * half + normal * deep * 0.75]], "shadow")
    if frame:
        for k in range(4):
            p, q = inner[k], inner[(k + 1) % 4]
            side = unit(np.cross(normal, q - p)) * -frame
            along = unit(q - p) * frame
            top = [p - along + side + normal * deep, q + along + side + normal * deep, q + normal * deep, p + normal * deep]
            low = [p - along + side - normal * 0.02, q + along + side - normal * 0.02, q, p]
            m.solid([top] + [[low[n], low[(n + 1) % 4], top[(n + 1) % 4], top[n]] for n in range(4)], material)


def mesh(m, quad, a=(0, 1), b=(0, 1), step=0.09, material="gun"):
    """Bars crossing over a dark hole."""
    inner = np.array([on(quad, x, y, 0.01) for x, y in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))])
    m.face(inner, "black")
    normal = unit(np.cross(inner[1] - inner[0], inner[3] - inner[0]))
    with m.baked():
        for p, q, r, s in ((0, 1, 3, 2), (0, 3, 1, 2)):
            count = max(2, int(np.linalg.norm(inner[r] - inner[p]) / step))
            for t in np.linspace(0, 1, count + 1):
                m.tube(inner[p] * (1 - t) + inner[r] * t + normal * 0.02, inner[q] * (1 - t) + inner[s] * t + normal * 0.02, 0.014, material, 6, ends=False)


def hatch(m, x, y, z, radius=0.32, turned=0.0, name="hatch", scopes=5, material="pale"):
    """A round lid on its ring, with hinge, handle, lock and small windows around it."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y - 0.01, z], [(radius * 1.24, 0), (radius * 1.20, 0.07), (radius * 1.05, 0.09)], "enamel", 18, cap="gun")
        m.lathe([x, y + 0.06, z], [(radius, 0), (radius, 0.05), (radius * 0.90, 0.085), (radius * 0.5, 0.115)], material, 16, cap=material)
        c, s = np.cos(turned), np.sin(turned)
        at = lambda a, h, b: [x + a * c + b * s, y + h, z - a * s + b * c]
        with m.baked():
            m.bolts([at(radius * 1.12 * np.cos(t), 0.08, radius * 1.12 * np.sin(t)) for t in np.linspace(0, 6.28, 13)[:-1]], UP, 0.018)
            m.lathe([x, y + 0.17, z], [(0.07, 0), (0.06, 0.03)], "gun", 10, cap="gun")
        with m.only(0, 1):
            m.tube(at(-0.15, 0.10, -radius * 1.12), at(0.15, 0.10, -radius * 1.12), 0.045, "gun", 8)
            m.hose([at(-0.09, 0.15, radius * 0.55), at(-0.09, 0.21, radius * 0.55), at(0.09, 0.21, radius * 0.55), at(0.09, 0.15, radius * 0.55)], 0.016, "gun", 5)
    if scopes:
        for k, t in enumerate(np.linspace(-1.15, 1.15, scopes)):
            t += turned
            m.place(x + np.sin(t) * radius * 1.38, y, z + np.cos(t) * radius * 1.38, t)
            with m.only(0, 1), m.same("scope"):
                m.box([0, 0.055, 0], [0.17, 0.12, 0.13], "gun", bevel=0.018)
                m.face([[-0.06, 0.03, 0.067], [0.06, 0.03, 0.067], [0.06, 0.095, 0.067], [-0.06, 0.095, 0.067]], "lens")
            m.place()


def crate(m, x, y, z, size, material="pale", name=None, turned=0.0, far=2):
    """A box for tools: lid with a gap, two locks, hinges."""
    w, h, d = np.array(size) / 2
    m.place(x, y, z, turned)
    with m.same(name or f"crate {size} {material}"), m.only(0, far):
        m.box([0, h, 0], [w * 2, h * 2, d * 2], material, bevel=0.022)
        m.gap([[-w, h * 1.45, d], [w, h * 1.45, d]], [0, 0, 1], 0.02)
        m.gap([[w, h * 1.45, d], [w, h * 1.45, -d]], [1, 0, 0], 0.02)
        with m.baked():
            for s in (-0.55, 0.55):
                m.box([s * w, h * 1.40, d + 0.012], [0.05, 0.10, 0.03], "gun")
            for s in (-0.6, 0, 0.6):
                m.box([s * w, h * 2 + 0.008, 0], [0.035, 0.02, d * 1.9], material)
    m.place()


def roll(m, a, b, radius=0.14, name="roll", straps=3):
    """A rolled tarpaulin, thick and thin, with belts."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    along = unit(b - a)
    side = unit(np.cross(along, UP))
    up = np.cross(side, along)
    with m.only(0, 2), m.same(name):
        rows = []
        for n, t in enumerate(np.linspace(0, 1, 7)):
            r = radius * (0.86 if n in (0, 6) else 1.0 + 0.07 * np.sin(n * 2.6))
            rows.append([a + (b - a) * t + up * np.cos(k) * r + side * np.sin(k) * r for k in np.linspace(0, 2 * np.pi, 10, endpoint=False)])
        m.loft(rows, "canvas")
        with m.baked():
            for t in np.linspace(0.18, 0.82, straps):
                p = a + (b - a) * t
                m.tube(p - along * 0.03, p + along * 0.03, radius * 1.10, "gun", 14)


def cable(m, points, radius=0.032, name="tow"):
    """A tow rope with its eyes and clamps."""
    points = np.asarray(points, float)
    with m.only(0, 1), m.same(name):
        m.hose(points, radius, "rope", 6)
    with m.baked():
        for p in points[1:-1]:
            m.box(p + [0, 0.005, 0], [0.12, 0.09, 0.07], "gun")
        for p in (points[0], points[-1]):
            m.lathe(p - [0, 0.03, 0], [(0.09, 0), (0.09, 0.07), (0.05, 0.07)], "gun", 12)


def tools(m, x, y, z, long=1.1, way=1):
    """A shovel and a bar in their clamps, along z."""
    with m.baked():
        m.tube([x, y + 0.04, z - long / 2], [x, y + 0.04, z + long * 0.28], 0.022, "wood", 8)
        m.box([x, y + 0.04, z + long * 0.40], [0.17, 0.03, 0.28], "gun")
        m.tube([x + way * 0.17, y + 0.035, z - long / 2], [x + way * 0.17, y + 0.035, z + long / 2], 0.018, "steel", 8)
        for t in (-0.3, 0.12):
            m.box([x + way * 0.085, y + 0.03, z + t * long], [0.30, 0.07, 0.05], "gun")


def links(m, x, wide, path, step=0.17, material="track"):
    """The links of a track as real blocks. path: z and y of the outside of the belt, closed."""
    path = np.asarray(path, float)
    path = np.concatenate([path, path[:1]])
    long = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    count = int(long[-1] / step)
    with m.baked():
        for n in range(count):
            t = (n + 0.5) * long[-1] / count
            here, there = ([np.interp(v, long, path[:, k]) for k in (0, 1)] for v in (t - step * 0.40, t + step * 0.40))
            along = unit([0, there[1] - here[1], there[0] - here[0]])
            out = np.cross([-1.0, 0, 0], along)
            a, b = np.array([x, here[1], here[0]]), np.array([x, there[1], there[0]])
            for low, high in ((-0.48, -0.08), (0.08, 0.48)):
                p = [a + [low * wide, 0, 0], a + [high * wide, 0, 0], b + [high * wide, 0, 0], b + [low * wide, 0, 0]]
                top = [c + out * 0.028 for c in p]
                if np.dot(np.cross(top[1] - top[0], top[3] - top[0]), out) < 0:
                    p, top = p[::-1], top[::-1]
                m.solid([top] + [[p[k], p[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], material)


def round_z(x, y, profile, sides):
    """Rings around a line along x: profile is [(x, radius), ...]. For wheels: seen from outside, x grows towards the eye."""
    return [[[x0, y[0] + r * np.cos(t), y[1] + r * np.sin(t)] for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)] for x0, r in ((x + p, q) for p, q in profile)]


def wheel(m, x, z, radius=0.58, wide=0.42, hub="pale", lugs=18, bolts=10, name="wheel", y=None):
    """A wheel with blocks of rubber, a deep rim and its nuts. For the side with x > 0, inside of m.both()."""
    y, h = radius if y is None else y, wide / 2
    c = (y, z)
    with m.same(name):
        with m.only(0, 1):
            m.sheet(round_z(x, c, [(-h, radius * 0.72), (-h, radius * 0.90), (-h * 0.72, radius), (h * 0.72, radius), (h, radius * 0.90), (h * 1.02, radius * 0.74), (h * 0.90, radius * 0.62)], 20), "rubber", True, 34)
            m.sheet(round_z(x, c, [(h * 0.90, radius * 0.63), (h * 0.80, radius * 0.58), (h * 0.35, radius * 0.50), (h * 0.35, radius * 0.27)], 20), hub, True, 34)
            m.sheet(round_z(x, c, [(h * 0.35, radius * 0.28), (h * 0.95, radius * 0.24), (h * 1.05, radius * 0.17), (h * 1.05, 0.001)], 12), hub, True, 34)
        with m.only(0, 1):    # its back, or one looks through it from the other side
            m.sheet(round_z(x, c, [(-h, 0.001), (-h, radius * 0.73)], 20), "gun", True, 34)
        with m.only(2, 3):
            m.sheet(round_z(x, c, [(-h, radius), (h * 0.95, radius), (h * 0.95, 0.001)], 18), "rubber", True, 34, coarse=(range(3), range(0, 19, 2)))
        with m.baked():
            for t in np.linspace(0, 2 * np.pi, lugs, endpoint=False):
                for side in (-1, 1):
                    u = t + (np.pi / lugs if side > 0 else 0)
                    out, along = np.array([0, np.cos(u), np.sin(u)]), np.array([0, -np.sin(u), np.cos(u)])
                    p = np.array([x, y, z]) + out * radius
                    s = np.array([side * h, 0, 0])
                    w = radius * np.pi / lugs * 0.62
                    q = [p + s * 0.08 - along * w, p + s * 0.08 + along * w, p + s * 0.98 + along * w * 1.3 - out * 0.05, p + s * 0.98 - along * w * 0.7 - out * 0.05]
                    q = q if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), out) > 0 else q[::-1]
                    top = [k + out * 0.035 for k in q]
                    m.solid([top] + [[q[k], q[(k + 1) % 4], top[(k + 1) % 4], top[k]] for k in range(4)], "rubber")
            for t in np.linspace(0, 2 * np.pi, bolts, endpoint=False):
                a = np.array([x + h * 0.33, y + np.cos(t) * radius * 0.39, z + np.sin(t) * radius * 0.39])
                m.tube(a, a + [0.05, 0, 0], radius * 0.045, "gun", 6)
            for t in np.linspace(0, 2 * np.pi, 6, endpoint=False):
                a = np.array([x + h * 1.04, y + np.cos(t) * radius * 0.13, z + np.sin(t) * radius * 0.13])
                m.tube(a, a + [0.03, 0, 0], radius * 0.03, "gun", 6)


def lamp(m, x, y, z, wide=0.34, high=0.16, material="white_lamp", way=1, bars=True):
    """A lamp in a housing with a hood, behind bars."""
    with m.only(0, 2), m.same(f"lamp {material} {wide}"):
        m.box([x, y, z + way * 0.02], [wide + 0.10, high + 0.10, 0.14], "gun", bottom=True, bevel=0.02)
        m.face([[x + way * a * wide / 2, y + b * high / 2, z + way * 0.097] for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], material)
        if bars:
            with m.only(0, 1), m.thin():
                for a in (-0.3, 0, 0.3):
                    m.tube([x + a * wide, y - high * 0.62, z + way * 0.14], [x + a * wide, y + high * 0.62, z + way * 0.14], 0.013, "gun", 5, ends=False)
