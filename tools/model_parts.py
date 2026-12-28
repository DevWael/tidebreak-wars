"""Things that many models have: wheels, tracks, hatches, lamps, aerials. For a Fine from tools/shapes.py."""
import numpy as np


def ring(sides, radius, start=0.0):
    """An outline for slab(), against the clock as seen from above."""
    return [(np.sin(a) * radius, np.cos(a) * radius) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False) + start]


def oval(wide, high, count=16, square=2.0, flat=0.0):
    """A cross-section for loft(): half its width and height. square 2 is an ellipse, 4 almost a box. flat: cuts the bottom at this share of the height."""
    points = []
    for t in np.linspace(0, 2 * np.pi, count, endpoint=False):
        c, s = np.cos(t), np.sin(t)
        points.append((wide * np.sign(c) * abs(c) ** (2 / square), max(high * np.sign(s) * abs(s) ** (2 / square), -high * (1 - flat))))
    return points


def section(points, z, x=0.0, y=0.0):
    """Puts a cross-section [(x, y), ...] at a place along the body."""
    return [(x + p[0], y + p[1], z) for p in points]


def wheel(m, x, z, radius=0.56, wide=0.40, y=None, name="wheel", hub="shadow", bolts=8, sides=20):
    """A road wheel with a tyre. x: its middle; it looks away from the middle of the model. About 420, 230, 90 and 40 triangles."""
    side, y = (1 if x >= 0 else -1), radius if y is None else y
    out = lambda d: np.array([x + side * d, y, z])
    turned = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    circle = lambda d, r: [out(d) + r * np.array([0, np.cos(t), side * np.sin(t)]) for t in turned]
    half = wide / 2
    with m.same(name):
        m.sheet([circle(-half * 0.80, radius), circle(half * 0.80, radius)], "tread", True, 60)
        # The shoulder, the wall of the tyre, the deep rim and the hub.
        with m.only(0, 2):
            m.sheet([circle(half * 0.80, radius), circle(half, radius * 0.90), circle(half * 0.98, radius * 0.66), circle(half * 0.90, radius * 0.60)], "rubber", True, 50)
            m.sheet([circle(half * 0.90, radius * 0.60), circle(half * 0.45, radius * 0.52), circle(half * 0.45, radius * 0.26)], hub, True, 30)
            m.sheet([circle(half * 0.45, radius * 0.26), circle(half * 0.85, radius * 0.22), circle(half * 0.92, radius * 0.10)], hub, True, 30)
            m.disc(out(half * 0.92), [side, 0, 0], radius * 0.10, "gun", 8)
        with m.only(3):
            m.disc(out(half * 0.80), [side, 0, 0], radius, "rubber", 10)
        with m.only(0):
            for t in np.linspace(0, 2 * np.pi, bolts, endpoint=False):
                spot = np.array([0, np.cos(t), np.sin(t)]) * radius * 0.39
                m.tube(out(half * 0.45) + spot, out(half * 0.58) + spot, radius * 0.045, "gun", 5)
        with m.only(0, 1):
            m.disc(out(-half * 0.80), [-side, 0, 0], radius, "rubber", sides)


def tracks(m, x, wheels, radius=0.36, wide=0.56, front=(3.3, 0.72), back=(-3.3, 0.66), ends=0.34, top=1.02, returns=0, name="track", sag=0.05):
    """
    One track with its wheels. x: its middle. wheels: where the road wheels stand along z. front and back: z and y of the
    driving wheel and the idler, ends: their radius. About 2,200, 900, 330 and 110 triangles.
    """
    side = 1 if x >= 0 else -1
    thick = 0.055
    first, last = max(wheels), min(wheels)

    def path(step):
        """The way of the belt, from the front wheel over the top to the back and along the ground."""
        points = []
        f, b = np.array(front), np.array(back)
        for t in np.linspace(-0.75, np.pi / 2, step + 1):
            points.append((f[0] + (ends + thick) * np.cos(t), f[1] + (ends + thick) * np.sin(t)))
        for s in np.linspace(0, 1, step + 1)[1:-1]:
            level = (f[1] + ends + thick) * (1 - s) + (b[1] + ends + thick) * s
            points.append((f[0] * (1 - s) + b[0] * s, level - sag * np.sin(np.pi * s)))
        for t in np.linspace(np.pi / 2, np.pi + 0.75, step + 1):
            points.append((b[0] + (ends + thick) * np.cos(t), b[1] + (ends + thick) * np.sin(t)))
        points += [(last - radius * 0.35, 0.02), (last, 0.0), (first, 0.0), (first + radius * 0.35, 0.02)]
        return points

    def belt(step, low, high):
        points = np.array(path(step))
        count = len(points)
        ways = np.roll(points, -1, 0) - np.roll(points, 1, 0)
        ways /= np.linalg.norm(ways, axis=1, keepdims=True)
        inner = points + np.stack([ways[:, 1], -ways[:, 0]], 1) * -thick
        a, b = x + wide / 2, x - wide / 2
        order = list(range(count))
        with m.only(low, high):
            closed = lambda values, at: [[at, values[n % count][1], values[n % count][0]] for n in order + [0]]
            grid = [[q, p] for p, q in zip(closed(points, a), closed(points, b))]
            m.sheet(grid, "track", False, 50, coarse=(range(count + 1), range(2)))
            if low == 0:
                m.sheet([[p, q] for p, q in zip(closed(inner, a), closed(inner, b))], "track", False, 50, coarse=(range(count + 1), range(2)))
            outer, inside = (closed(points, x + side * wide / 2), closed(inner, x + side * wide / 2))
            m.sheet([[p, q][::side] for p, q in zip(outer, inside)], "gun", False, 60, coarse=(range(count + 1), range(2)))
        return points

    with m.same(name):
        belt(6, 0, 1)
        belt(3, 2, 2)
        points = belt(1, 3, 3)
        with m.only(2, 3):
            # From far away the wheels are only a dark wall behind the skirt.
            wall = [[x + side * wide * 0.30, p[1], p[0]] for p in points]
            m.face(wall[::-1] if side > 0 else wall, "rubber")
    for n, z in enumerate(wheels):
        road_wheel(m, x, radius + thick, z, radius, wide * 0.86, name + " wheel", 0, 2)
    for (z, y), teeth in ((front, True), (back, False)):
        road_wheel(m, x, y, z, ends, wide * 0.80, name + (" driver" if teeth else " idler"), 0, 1, teeth)
    for n in range(returns):
        z = back[0] + (front[0] - back[0]) * (n + 1) / (returns + 1)
        road_wheel(m, x, top - radius * 0.45, z, radius * 0.36, wide * 0.7, name + " roller", 0, 0)


def road_wheel(m, x, y, z, radius, wide, name, first=0, last=2, teeth=False):
    side = 1 if x >= 0 else -1
    circle = lambda d, r, n: [np.array([x + side * d, y + r * np.cos(t), z + side * r * np.sin(t)]) for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    half = wide / 2
    with m.only(first, last), m.same(name):
        n = 16
        m.sheet([circle(-half, radius, n), circle(half, radius, n)], "gun" if teeth else "rubber", True, 60)
        m.sheet([circle(half, radius, n), circle(half, radius * 0.80, n)], "gun" if teeth else "rubber", True, 60)
        with m.only(0, 1):
            m.sheet([circle(half, radius * 0.80, n), circle(half * 0.55, radius * 0.70, n), circle(half * 0.55, radius * 0.34, n)], "shadow", True, 30)
            m.sheet([circle(half * 0.55, radius * 0.34, n), circle(half * 0.95, radius * 0.26, n)], "shadow", True, 30)
        m.disc([x + side * half * 0.95, y, z], [side, 0, 0], radius * 0.26, "shadow", 8)
        with m.only(2, 3):
            m.disc([x + side * half * 0.8, y, z], [side, 0, 0], radius * 0.80, "shadow", 8)
        if teeth:
            with m.only(0):
                for t in np.linspace(0, 2 * np.pi, 12, endpoint=False):
                    spot = np.array([0, np.cos(t), np.sin(t)])
                    m.tube(np.array([x + side * half * 0.4, y, z]) + spot * radius * 0.9, np.array([x + side * half * 0.4, y, z]) + spot * radius * 1.16, 0.035, "gun", 4, False)


def hatch(m, x, y, z, radius=0.30, name="hatch", angle=0.0, sides=14):
    """A round lid with its hinge and handle, on a level roof."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y, z], [(radius * 1.12, 0), (radius * 1.12, 0.035), (radius, 0.045), (radius * 0.96, 0.085), (radius * 0.80, 0.105)], "pale", sides, cap="pale")
        with m.only(0):
            c, s = np.cos(angle), np.sin(angle)
            at = lambda a, h, b: [x + a * c + b * s, y + h, z - a * s + b * c]
            m.tube(at(-0.10, 0.09, -radius * 1.1), at(0.10, 0.09, -radius * 1.1), 0.035, "gun", 6)
            m.hose([at(-0.07, 0.10, radius * 0.4), at(-0.07, 0.15, radius * 0.4), at(0.07, 0.15, radius * 0.4), at(0.07, 0.10, radius * 0.4)], 0.014, "gun", 4)


def lid(m, x, y, z, wide, deep, name="lid", material="pale", high=0.05):
    """A square cover with rounded edges and four bolts, on a level surface."""
    with m.only(0, 1), m.same(name):
        m.box([x, y + high / 2, z], [wide, high, deep], material, bevel=min(0.02, high * 0.4), taper=(0.97, 0.97))
        with m.only(0):
            for a in (-1, 1):
                for b in (-1, 1):
                    m.lathe([x + a * (wide / 2 - 0.06), y + high, z + b * (deep / 2 - 0.06)], [(0.018, 0), (0.014, 0.012)], "gun", 5, cap="gun")


def lamp(m, x, y, z, radius=0.11, name="lamp", way=1, material="white_lamp"):
    """A round headlamp in its housing that looks along +z, or back with way=-1."""
    with m.only(0, 2), m.same(name):
        m.tube([x, y, z - way * radius * 1.1], [x, y, z], radius * 1.18, "gun", 10)
        m.disc([x, y, z + way * 0.006], [0, 0, way], radius * 0.94, material, 10)


def guard(m, x, y, z, wide=0.34, high=0.30, name="guard"):
    """Bars in front of a lamp."""
    with m.only(0), m.same(name):
        for a in (-0.5, 0, 0.5):
            m.hose([[x + a * wide, y - high / 2, z - 0.10], [x + a * wide, y - high / 2, z + 0.06], [x + a * wide, y + high / 2, z + 0.06], [x + a * wide, y + high / 2, z - 0.10]], 0.012, "gun", 4)


def aerial(m, x, y, z, high=2.0, lean=(0.0, -0.15), name="aerial"):
    with m.same(name):
        with m.only(0, 1):
            m.lathe([x, y, z], [(0.055, 0), (0.05, 0.10), (0.022, 0.16), (0.018, 0.26)], "gun", 7)
        with m.only(0, 2):
            m.tube([x, y, z], [x + lean[0] * high, y + high, z + lean[1] * high], 0.014, "gun", 4, thin=0.007, ends=False)


def smoke_launchers(m, x, y, z, side=1, count=4, name="smoke", tilt=0.5):
    """A row of short tubes that throw smoke, on the side of a turret."""
    with m.only(0, 2), m.same(name):
        for n in range(count):
            a = np.array([x, y + (n % 2) * 0.13, z - (n // 2) * 0.17])
            way = np.array([side * 0.62, tilt, 0.62])
            m.tube(a, a + way * 0.26, 0.052, "gun", 8)


def handrail(m, points, high=0.0, radius=0.016, name="rail", posts=True, material="gun"):
    """A rail through these points. high: how far it stands above them, on posts."""
    points = np.asarray(points, float)
    up = np.array([0, high, 0])
    with m.only(0, 1), m.same(name):
        for a, b in zip(points[:-1], points[1:]):
            m.tube(a + up, b + up, radius, material, 4, False, ends=False)
        if posts and high:
            for p in points:
                m.tube(p, p + up, radius, material, 4, False, ends=False)


def can(m, x, y, z, angle=0.0, name="can", material="pale"):
    """A jerrycan: 0.17 wide, 0.46 high, 0.34 long."""
    c, s = np.cos(angle), np.sin(angle)
    before = m.at, m.way
    m.at, m.way = m.way @ np.array([x, y, z], float) + m.at, m.way @ np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    with m.only(0, 1), m.same(name):
        m.box([0, 0.20, 0], [0.17, 0.40, 0.34], material, bevel=0.03)
        with m.only(0):
            m.tube([0, 0.40, 0.09], [0.0, 0.46, 0.12], 0.03, "gun", 6)
            m.hose([[0, 0.39, -0.12], [0, 0.45, -0.10], [0, 0.45, 0.03], [0, 0.39, 0.05]], 0.014, "gun", 4)
    m.at, m.way = before


def roll(m, a, b, radius=0.13, name="roll", straps=2):
    """A rolled tarpaulin with straps."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    with m.only(0, 2), m.same(name):
        m.tube(a, b, radius, "canvas", 10)
        with m.only(0, 1):
            for t in np.linspace(0.18, 0.82, straps):
                p, d = a + (b - a) * t, (b - a) / np.linalg.norm(b - a) * 0.025
                m.tube(p - d, p + d, radius * 1.07, "gun", 10, ends=False)


def cable(m, points, radius=0.022, name="cable"):
    """A tow rope along the hull."""
    with m.only(0, 1), m.same(name):
        m.hose(points, radius, "rope", 5)


def ladder(m, a, b, wide=0.4, across=(1, 0, 0), step=0.30, name="ladder"):
    a, b, side = np.asarray(a, float), np.asarray(b, float), np.asarray(across, float) * wide / 2
    with m.only(0, 1), m.same(name):
        for s in (-1, 1):
            m.tube(a + side * s, b + side * s, 0.022, "gun", 4, False)
        for t in np.linspace(0, 1, int(np.linalg.norm(b - a) / step) + 1)[1:-1]:
            m.tube(a + (b - a) * t - side, a + (b - a) * t + side, 0.016, "gun", 4, False, ends=False)


def machine_gun(m, x, y, z, long=1.0, name="machine gun"):
    """On a pintle, looks along +z."""
    with m.only(0, 2), m.same(name):
        m.tube([x, y - 0.22, z], [x, y, z], 0.03, "gun", 6)
        m.box([x, y + 0.04, z], [0.09, 0.12, 0.46], "gun", bottom=True, bevel=0.012)
        m.tube([x, y + 0.05, z + 0.2], [x, y + 0.05, z + 0.2 + long * 0.75], 0.022, "gun", 6)
        with m.only(0):
            m.tube([x, y + 0.05, z + 0.24], [x, y + 0.05, z + 0.24 + long * 0.35], 0.036, "dark", 8)
            m.box([x + 0.13, y + 0.02, z], [0.14, 0.17, 0.22], "pale", bottom=True, bevel=0.012)
