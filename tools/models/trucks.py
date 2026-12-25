"""Everything heavy on wheels: the trucks of the countries, the pickup, the jammer and the laser. They share chassis and small parts, never a cab."""
import numpy as np

from shapes import Fine
import parts


# ---- What they share. Sides are written for x > 0, inside "with m.both(...)" ----

def arc(z, y, radius, start, end, count=6):
    """Points (z, y) on a circle seen from the side. 0 is on top, positive angles are to the front."""
    return [(z + radius * np.sin(t), y + radius * np.cos(t)) for t in np.linspace(start, end, count + 1)]


def prism(m, side, material, bevel=0.04):
    """A body as wide as given at each corner of its side view: [(z, y, half its width), ...], front below, back below, back above, front above."""
    right, left = [[w, y, z] for z, y, w in side], [[-w, y, z] for z, y, w in side]
    count = len(side)
    m.solid([right, left[::-1]] + [[left[(n + 1) % count], right[(n + 1) % count], right[n], left[n]] for n in range(count)], material, bevel)


def spot(quad, a, b, out=0.0):
    """A place on a flat piece with the corners low left, low right, high right, high left, seen from outside. a and b go from 0 to 1."""
    p, q, r, s = np.asarray(quad, float)
    way = np.cross(q - p, s - p)
    return (p * (1 - a) + q * a) * (1 - b) + (s * (1 - a) + r * a) * b + way / np.linalg.norm(way) * out


def pane(m, quad, a=(0.06, 0.94), b=(0.12, 0.90), material="glass", out=0.014, rim=0.022):
    """A window or a door on a flat piece, with a seal around it."""
    corners = [spot(quad, *at, out) for at in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    m.face(corners, material)
    with m.only(0):
        for n in range(4):
            m.tube(corners[n], corners[(n + 1) % 4], rim, "gun", 4, False, ends=False)


def drum(m, x, y, profile, material, sides=16, front=None, back=None):
    """A round body that lies along z: [(z, radius), ...] from the back to the front, and into it again for a hole. material: one, or one for each piece."""
    circle = lambda z, r: [[x + r * np.cos(t), y + r * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
    paints = [material] * (len(profile) - 1) if isinstance(material, str) else material
    start = 0
    for n in range(1, len(profile)):
        if n == len(profile) - 1 or paints[n] != paints[start]:
            m.sheet([circle(z, max(r, 1e-4)) for z, r in profile[start:n + 1]], paints[start], True, 35)
            start = n
    if front:
        m.disc([x, y, profile[-1][0]], [0, 0, 1], profile[-1][1], front, sides)
    if back:
        m.disc([x, y, profile[0][0]], [0, 0, -1], profile[0][1], back, sides)


def tyre(m, x, z, radius, wide, hub="shadow", bolts=8):
    """The wheel of tools/parts.py from near. From far away a few pieces are enough."""
    for level, count in ((1, 14), (0, 20)):
        with m.only(level):
            parts.wheel(m, x, z, radius, wide, hub=hub, bolts=bolts, sides=count)
    side = np.sign(x)
    out = x + side * wide / 2
    for level, count in ((2, 10), (3, 8)):
        with m.only(level), m.same(f"far wheel {level}"):
            circle = lambda at, share=1.0: [[at, radius + share * radius * np.cos(t), z + side * share * radius * np.sin(t)] for t in np.linspace(0, 2 * np.pi, count, endpoint=False)]
            m.sheet([circle(out - side * wide), circle(out)], "rubber", True, 60, coarse=([0, 1], range(count + 1)))
            if level == 2:
                # The rim lies as deep as it does from near, because this wheel also throws the shadow of the finer ones.
                m.sheet([circle(out), circle(out, 0.62)], "rubber", True, 60, coarse=([0, 1], range(count + 1)))
                m.disc([out - side * wide * 0.28, radius, z], [side, 0, 0], radius * 0.64, hub, 10)
            else:
                m.face(circle(out), "rubber")
                m.disc([out + side * 0.01, radius, z], [side, 0, 0], radius * 0.56, hub, 6)


def axles(m, rows, x, radius, wide, hub="shadow"):
    """Wheels, axles and leaf springs."""
    for z in rows:
        for side in (-1, 1):
            tyre(m, side * x, z, radius, wide, hub)
        with m.only(0, 1), m.same("axle"):
            m.tube([-x + 0.1, radius, z], [x - 0.1, radius, z], 0.10, "dark", 8, ends=False)
            m.lathe([0, radius - 0.24, z], [(0.02, 0), (0.20, 0.08), (0.25, 0.24), (0.20, 0.40), (0.02, 0.48)], "dark", 8)
        with m.only(0), m.same("springs"):
            for side in (-1, 1):
                for n, long in enumerate((1.10, 0.80, 0.50)):
                    m.box([side * 0.50, radius + 0.22 - n * 0.05, z], [0.13, 0.045, long], "gun", bottom=True)


def frame(m, back, front, y, half=0.44):
    """Two long rails with members between them."""
    middle, long = (front + back) / 2, front - back
    with m.only(0, 1):
        for _ in m.both("rail"):
            m.box([half, y, middle], [0.13, 0.26, long], "dark", bottom=True)
        for n in range(5):
            with m.same("member"):
                m.box([0, y, back + 0.08 + (long - 0.16) * n / 4], [half * 2, 0.18, 0.12], "dark", bottom=True)
        with m.only(0):
            m.tube([0, y - 0.16, back + 0.8], [0, y - 0.16, front - 0.8], 0.06, "gun", 6, ends=False)
    with m.only(2, 3):
        m.box([0, y, middle], [half * 2 + 0.13, 0.26, long], "dark")


def mudguard(m, x, wide, path, material="shadow", thick=0.05, flap=0.0):
    """A bent sheet over wheels, along (z, y) from the back to the front. flap: how long the rubber behind it is."""
    path = np.asarray(path, float)
    way = np.gradient(path, axis=0)
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    under = path - np.stack([-way[:, 1], way[:, 0]], 1) * thick
    row = lambda at, line: [[at, y, z] for z, y in line]
    a, b = x - wide / 2, x + wide / 2
    count = len(path)
    m.sheet([row(a, path), row(b, path), row(b, under), row(a, under)], material, coarse=([0, 1], sorted({*range(0, count, 2), count - 1})))
    if flap:
        with m.only(0, 1):
            m.box([x, path[0][1] - flap / 2 + 0.04, path[0][0] + 0.02], [wide * 0.92, flap, 0.03], "rubber", bottom=True)


def flank(m, front, back, low, high, wide, arches, material, belly=0.5, well=0.30):
    """
    The side of a body with openings for its wheels. wide: how far out it is below, at its belly and on top. arches: [(z, y, radius), ...] from
    the front to the back. high: a height, or (at the front, at the back). belly: how high the widest place is, from 0 to 1.
    """
    path, kept = [(front, low)], [0]
    for z, y, radius in arches:
        reach = np.arccos((low - y) / radius)
        kept += [len(path) + n for n in (0, 2, 4, 6)]
        path += arc(z, y, radius, reach, -reach)
    path.append((back, low))
    kept.append(len(path) - 1)
    top = np.interp([z for z, _ in path], [back, front], high[::-1] if isinstance(high, tuple) else (high, high))
    middle = [max(y + 0.04, low + (t - low) * belly) for (_, y), t in zip(path, top)]
    m.sheet([[[wide[0], y, z] for z, y in path], [[wide[1], y, z] for (z, _), y in zip(path, middle)], [[wide[2], y, z] for (z, _), y in zip(path, top)]], material, crease=50, coarse=([0, 1, 2], kept))
    with m.only(0, 1):
        m.sheet([[[wide[0] - well, y, z] for z, y in path], [[wide[0], y, z] for z, y in path]], "dark", crease=50)


def box_with_lid(m, x, y, z, size, material="shadow", name="toolbox"):
    """A locker under the bed: its lid looks to the side. x, y, z: its middle."""
    with m.only(0, 2), m.same(name):
        m.box([x, y, z], size, material, bottom=True, bevel=0.025)
        with m.only(0, 1):
            m.box([x + size[0] / 2 + 0.01, y, z], [0.03, size[1] * 0.80, size[2] * 0.88], "pale", bottom=True)
        with m.only(0):
            for d in (-0.28, 0.28):
                m.box([x + size[0] / 2 + 0.035, y + size[1] * 0.22, z + d * size[2]], [0.03, 0.09, 0.06], "gun", bottom=True)


def fuel(m, x, y, z, long, radius=0.27, name="fuel"):
    """A round tank with its straps, along the frame."""
    with m.only(0, 2), m.same(name):
        drum(m, x, y, [(z - long / 2, radius * 0.86), (z - long / 2 + 0.05, radius), (z + long / 2 - 0.05, radius), (z + long / 2, radius * 0.86)], "steel", 12, "steel", "steel")
        with m.only(0, 1):
            for d in (-0.28, 0.28):
                m.tube([x, y, z + d * long - 0.03], [x, y, z + d * long + 0.03], radius * 1.05, "gun", 12)
        with m.only(0):
            m.tube([x, y + radius * 0.8, z], [x, y + radius * 1.2, z], 0.06, "gun", 7)


def outside_mirror(m, x, y, z):
    """On a bracket at the corner of a cab."""
    with m.only(0, 1), m.same("mirror"):
        m.hose([[x - 0.14, y + 0.34, z - 0.06], [x + 0.08, y + 0.32, z], [x + 0.08, y - 0.08, z], [x - 0.12, y - 0.12, z - 0.06]], 0.016, "gun", 4)
        m.box([x + 0.10, y + 0.12, z], [0.17, 0.32, 0.06], "gun", bottom=True, bevel=0.015)


def steps(m, x, high, z, wide=0.5, count=2):
    """Under a door. high: the height of the lowest and the highest one."""
    with m.only(0, 1), m.same("steps"):
        for y in np.linspace(*high, count):
            m.box([x, y, z], [0.20, 0.035, wide], "steel", bottom=True)
        for d in (-0.46, 0.46):
            m.box([x - 0.02, sum(high) / 2 + 0.06, z + d * wide], [0.05, high[1] - high[0] + 0.14, 0.03], "gun", bottom=True)


def handle(m, x, y, z):
    with m.only(0), m.same("handle"):
        m.box([x, y, z], [0.03, 0.035, 0.16], "gun", bottom=True)


def square_lamp(m, x, y, z, wide=0.30, high=0.18, material="white_lamp", way=1):
    """A lamp behind flat glass in a dark housing."""
    with m.only(0, 2), m.same(f"lamp {material} {wide}"):
        m.box([x, y, z - way * 0.05], [wide + 0.07, high + 0.07, 0.12], "gun", bottom=True, bevel=0.015)
        m.face([[x + way * a * wide / 2, y + b * high / 2, z + way * 0.016] for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], material)


def tail(m, x, y, z):
    """The lamps, the bar and the hook behind."""
    with m.only(0, 2):
        m.box([0, y, z], [x * 2, 0.16, 0.10], "gun", bottom=True, bevel=0.02)
    for side in (-1, 1):
        square_lamp(m, side * (x - 0.20), y, z - 0.06, 0.22, 0.09, "red", -1)
    with m.only(0):
        m.hose([[0, y - 0.05, z], [0, y - 0.10, z - 0.12], [0, y + 0.02, z - 0.18], [0, y + 0.06, z - 0.10]], 0.03, "gun", 5)


def stack(m, x, y, z, high, radius=0.09, material="rust", name="stack"):
    """An exhaust that stands up, with a shield full of holes and a bent end."""
    with m.only(0, 2), m.same(name):
        m.hose([[x, y, z], [x, y + high - 0.16, z], [x, y + high - 0.04, z - 0.05], [x, y + high, z - 0.18]], radius, material, 8)
        m.disc([x, y + high, z - 0.18], [0, 0.3, -1], radius, "black", 8)
        m.tube([x, y + high * 0.15, z], [x, y + high * 0.72, z], radius * 1.55, "gun", 10)


def fan(m, x, y, z, radius, name="fan"):
    """A fan under wire, in a level roof."""
    with m.only(0, 2), m.same(name):
        m.lathe([x, y, z], [(radius * 1.12, 0), (radius * 1.12, 0.07), (radius, 0.08), (radius * 0.97, 0.03)], ["pale", "pale", "dark"], 16, cap="mesh")
        with m.only(0):
            m.tube([x - radius, y + 0.085, z], [x + radius, y + 0.085, z], 0.018, "gun", 4, ends=False)
            m.lathe([x, y + 0.03, z], [(radius * 0.25, 0), (radius * 0.2, 0.05)], "gun", 8, cap="gun")


def ram(m, a, b, radius=0.10, name="ram"):
    """A hydraulic cylinder: its bright rod comes out at b."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    with m.only(3):
        m.tube(a, b, radius, "gun", 4, False, ends=False)
    with m.only(0, 2), m.same(name):
        m.tube(a, a + (b - a) * 0.58, radius, "gun", 10)
        m.tube(a + (b - a) * 0.55, b, radius * 0.6, "steel", 8, ends=False)
        with m.only(0, 1):
            m.tube(a + (b - a) * 0.54, a + (b - a) * 0.60, radius * 1.2, "gun", 10)


def torus(m, radius, thick, material, start=0.0, end=2 * np.pi, sides=24, around=8):
    """A ring that lies flat around the middle of what m.place() has set."""
    turned, tube = np.linspace(start, end, sides + 1), np.linspace(0, 2 * np.pi, around, endpoint=False)
    m.sheet([[[(radius + thick * np.cos(p)) * np.cos(t), thick * np.sin(p), (radius + thick * np.cos(p)) * np.sin(t)] for p in tube] for t in turned], material, True, 60, coarse=(range(0, sides + 1, 2), range(0, around + 1, 2)))


# ---- The trucks ----

def drone_truck():
    """Iran: a small civilian truck with a round bonnet. On its bed a steep box with six cells, and out of each one looks the nose of a drone."""
    m = Fine(1024, 26)
    axles(m, (2.72, -1.45, -2.65), 0.92, 0.50, 0.42, "pale")
    frame(m, -3.7, 3.5, 0.80, 0.40)
    # The bonnet narrows to the front, with round fenders beside it.
    bulge = lambda z, wide, low, high: parts.section(parts.oval(wide, (high - low) / 2, 16, 3.4), z, 0, (low + high) / 2)
    m.loft([bulge(1.95, 0.80, 0.80, 1.74), bulge(2.6, 0.76, 0.80, 1.70), bulge(3.3, 0.68, 0.80, 1.58), bulge(3.58, 0.62, 0.84, 1.48), bulge(3.66, 0.54, 0.90, 1.40)], "team")
    m.box([0, 1.12, 3.66], [0.86, 0.46, 0.05], "grille", bottom=True)
    with m.only(0, 1):
        for y in (0.88, 1.37):
            m.box([0, y, 3.67], [0.98, 0.05, 0.07], "pale", bottom=True, bevel=0.01)
        m.box([0, 1.12, 3.69], [0.05, 0.46, 0.05], "pale", bottom=True)
    with m.only(0, 2):
        m.box([0, 0.68, 3.74], [2.14, 0.17, 0.12], "steel", bottom=True, bevel=0.03)
    for _ in m.both("fender"):
        mudguard(m, 0.93, 0.50, [(1.98, 0.62)] + arc(2.72, 0.50, 0.68, -1.25, 1.45, 8), "enamel", 0.06)
        # A round lamp stands on each fender.
        with m.only(0, 2):
            m.tube([0.88, 1.12, 3.02], [0.88, 1.12, 3.30], 0.15, "enamel", 12)
            m.disc([0.88, 1.12, 3.305], [0, 0, 1], 0.12, "white_lamp", 12)
        # The running board.
        with m.only(0, 2):
            m.box([0.98, 0.62, 1.45], [0.34, 0.06, 1.1], "steel", bottom=True)
    # The cab: a round little house.
    prism(m, [(2.02, 0.72, 1.04), (0.90, 0.72, 1.04), (0.90, 1.66, 1.04), (2.02, 1.66, 1.04)], "enamel", 0.05)
    low, high = 1.66, 2.42
    prism(m, [(2.02, low, 1.02), (0.90, low, 1.02), (0.98, high, 0.86), (1.72, high, 0.86)], "enamel", 0.06)
    pane(m, [[-1.02, low, 2.02], [1.02, low, 2.02], [0.86, high, 1.72], [-0.86, high, 1.72]], (0.06, 0.94), (0.10, 0.86))
    for _ in m.both("door"):
        pane(m, [[1.02, low, 2.02], [1.02, low, 0.90], [0.86, high, 0.98], [0.86, high, 1.72]], (0.10, 0.84), (0.08, 0.84))
        pane(m, [[1.04, 0.80, 1.96], [1.04, 0.80, 0.98], [1.04, 1.62, 0.98], [1.04, 1.62, 1.96]], (0.04, 0.96), (0.02, 0.96), "enamel", 0.02, 0.010)
        handle(m, 1.07, 1.46, 1.16)
        outside_mirror(m, 1.12, 1.80, 1.90)
    m.box([0, 2.45, 1.34], [1.36, 0.07, 0.60], "pale", bevel=0.03)
    # The bed with boards, lockers and a tank under it.
    m.box([0, 1.17, -1.55], [2.30, 0.15, 4.5], "enamel", "wood", bottom=True, bevel=0.02)
    for _ in m.both("bed"):
        box_with_lid(m, 0.86, 0.80, -0.38, [0.46, 0.46, 0.90])
        fuel(m, 0.84, 0.78, 0.42, 0.62, 0.23)
        with m.only(0, 2):
            mudguard(m, 0.92, 0.46, arc(-2.65, 0.50, 0.60, -1.3, 0.0, 4) + arc(-1.45, 0.50, 0.60, 0.0, 1.3, 4), "gun", 0.04, 0.34)
    tail(m, 1.08, 0.94, -3.76)
    # A generator fills the wedge under the box, and two rams push it up.
    m.box([0, 1.55, 0.02], [1.70, 0.62, 0.95], "pale", bottom=True, bevel=0.03)
    m.box([0, 1.55, 0.50], [1.30, 0.42, 0.04], "grille")
    for side in (-1, 1):
        with m.same("vent"):
            with m.only(0, 2):
                m.box([side * 0.86, 1.56, 0.02], [0.03, 0.40, 0.66], "grille", bottom=True)
        ram(m, [side * 1.0, 1.28, -0.75], [side * 1.0, 2.36, 0.10], 0.09)
        with m.same("hinge"):
            with m.only(0, 2):
                m.box([side * 0.8, 1.35, -3.30], [0.20, 0.26, 0.34], "gun", bottom=True, bevel=0.02)
    # The box. Its front is a stair: each row of drones stands further out than the one above.
    m.place(0, 1.40, -3.30, 0, -0.29)
    wide, tall, deep, back = 1.18, 1.86, 4.45, 1.0
    front = lambda y: deep - back * y / tall
    right = [[wide, 0, deep], [wide, 0, 0], [wide, tall, 0], [wide, tall, deep - back]]
    for _ in m.both("box side"):
        m.face(right, "enamel")
        for z, top in ((0.10, 1), (1.20, 1), (2.35, 1), (3.38, 1)):
            with m.only(0, 2):
                m.box([wide + 0.025, tall / 2, z], [0.07, tall, 0.12], "pale", bottom=True)
        m.box([wide + 0.02, tall / 2, 1.775], [0.04, tall * 0.62, 0.90], "team", bottom=True, bevel=0.015)
    m.box([0, tall + 0.02, (deep - back) / 2], [wide * 2 + 0.10, 0.09, deep - back + 0.06], "enamel", bottom=True, bevel=0.03)
    for z in (0.12, 1.20, 2.35, 3.32):
        with m.same("roof rib"):
            with m.only(0, 2):
                m.box([0, tall + 0.08, z], [wide * 2 + 0.12, 0.06, 0.12], "pale", bevel=0.015)
    m.box([0, tall + 0.07, 1.775], [wide * 1.8, 0.05, 0.90], "team", bevel=0.015)
    with m.only(0, 2):
        m.box([0, -0.03, deep / 2], [wide * 2, 0.10, deep], "gun", bottom=True)
    m.box([0, tall / 2, -0.03], [wide * 2, tall, 0.06], "enamel", bottom=True, bevel=0.02)
    with m.only(0, 1):
        for x in (-0.58, 0.58):
            for row in range(3):
                with m.same("blast door"):
                    m.box([x, 0.31 + row * 0.62, -0.08], [1.0, 0.50, 0.05], "pale", bottom=True, bevel=0.015)
                    m.box([x, 0.31 + row * 0.62, -0.12], [0.50, 0.05, 0.04], "gun", bottom=True)
    for row in range(4):
        y = 0.62 * row
        m.box([0, min(max(y, 0.04), tall - 0.04), front(y) - 0.12], [wide * 2 + 0.04, 0.10, 0.34], "enamel", bottom=True, bevel=0.015)
    for row in range(3):
        y = 0.31 + 0.62 * row
        z = front(y)
        for x in (-wide + 0.03, 0, wide - 0.03):
            with m.same("post"):
                with m.only(0, 2):
                    m.box([x, y, z - 0.10], [0.10, 0.56, 0.30], "enamel", bottom=True)
        for x in (-0.58, 0.58):
            with m.same("cell"):
                # Dark walls, then the drone.
                a, b, c, d, e, f = x - 0.54, x + 0.54, y - 0.27, y + 0.27, z - 0.05, z - 1.2
                m.face([[a, c, f], [b, c, f], [b, d, f], [a, d, f]], "black")
                with m.only(0, 2):
                    m.face([[a, c, e], [b, c, e], [b, c, f], [a, c, f]], "dark")
                    m.face([[a, c, e], [a, c, f], [a, d, f], [a, d, e]], "dark")
                    m.face([[b, c, f], [b, c, e], [b, d, e], [b, d, f]], "dark")
                    m.face([[a, d, f], [b, d, f], [b, d, e], [a, d, e]], "dark")
                with m.only(3):
                    m.box([x, y, z + 0.25], [0.26, 0.26, 1.2], "pale", taper=(0.9, 1))
                with m.only(0, 2):
                    drum(m, x, y, [(z - 1.0, 0.16), (z + 0.45, 0.16), (z + 0.72, 0.12), (z + 0.88, 0.06), (z + 0.94, 0.0)], ["pale", "pale", "gun", "gun"], 10)
                m.slab([(x + 0.10, z + 0.72), (x + 0.50, z - 0.14), (x + 0.50, z - 0.60), (x - 0.50, z - 0.60), (x - 0.50, z - 0.14), (x - 0.10, z + 0.72)], y - 0.09, y + 0.02, "enamel", bevel=0.02, bottom=True)
    m.place()
    # The mast stands on the frame beside the cab and is clamped to it.
    for y in (1.25, 2.05):
        with m.only(0, 1), m.same("clamp"):
            m.box([1.10, y, 0.80], [0.20, 0.08, 0.20], "gun", bottom=True)
    with m.only(0, 2):
        m.tube([1.14, 0.95, 0.80], [1.14, 3.3, 0.80], 0.055, "gun", 7)
        m.tube([1.14, 3.2, 0.80], [1.14, 4.5, 0.80], 0.034, "steel", 6)
        for y, long in ((4.45, 0.30), (4.15, 0.40)):
            m.tube([1.14 - long, y, 0.80], [1.14 + long, y, 0.80], 0.024, "steel", 4)
    return m


def gun_truck():
    """France: a thick howitzer on a six-wheeled truck with an armoured cab. It drives up, fires three shells and is gone."""
    m = Fine(1024, 23)
    axles(m, (3.02, -1.20, -2.65), 1.01, 0.60, 0.46)
    frame(m, -4.2, 4.2, 0.95)
    # The cab: flat plates, small windows. The front wheels stand in its sides.
    low, high = 1.72, 2.74
    for _ in m.both("cab side"):
        flank(m, 4.36, 2.02, 0.82, low, (1.27, 1.27, 1.25), [(3.02, 0.60, 0.74)], "enamel")
        m.face([[1.27, 0.82, 4.36], [1.25, low, 4.36], [1.25, low, 4.52]], "enamel")
        side = [[1.25, low, 4.52], [1.25, low, 2.02], [1.02, high, 2.10], [1.02, high, 3.62]]
        with m.only(0, 2):
            pane(m, side, (0.38, 0.60), (0.30, 0.74), rim=0.03)
        with m.only(0, 2):
            pane(m, side, (0.70, 0.84), (0.36, 0.70), rim=0.03)
        with m.only(0, 2):
            pane(m, side, (0.33, 0.65), (0.03, 0.86), "enamel", 0.012, 0.012)
        pane(m, [[1.27, 1.40, 3.60], [1.27, 1.40, 2.10], [1.25, low, 2.10], [1.25, low, 3.60]], (0.05, 0.95), (0.05, 0.95), "team", 0.02, 0.010)
        steps(m, 1.24, (0.48, 0.74), 2.20, 0.36)
        outside_mirror(m, 1.26, 2.00, 4.10)
        square_lamp(m, 0.92, 1.28, 4.44, 0.30, 0.17)
        with m.only(0, 1):
            m.hose([[0.55, 0.92, 4.40], [0.55, 0.86, 4.58], [0.55, 1.00, 4.60], [0.55, 1.06, 4.48]], 0.035, "gun", 6)
    m.face([[-1.27, 0.82, 4.36], [1.27, 0.82, 4.36], [1.25, low, 4.52], [-1.25, low, 4.52]], "enamel")
    with m.only(0, 2):
        m.face([[1.27, 0.82, 2.02], [-1.27, 0.82, 2.02], [-1.25, low, 2.02], [1.25, low, 2.02]], "shadow")
    prism(m, [(4.52, low, 1.25), (2.02, low, 1.25), (2.10, high, 1.02), (3.62, high, 1.02)], "enamel", 0.05)
    screen = [[-1.25, low, 4.52], [1.25, low, 4.52], [1.02, high, 3.62], [-1.02, high, 3.62]]
    for a in ((0.09, 0.46), (0.54, 0.91)):
        pane(m, screen, a, (0.36, 0.78), rim=0.035)
    m.box([0, 1.24, 4.47], [1.20, 0.52, 0.06], "grille", bottom=True)
    m.box([0, 0.80, 4.46], [2.40, 0.26, 0.24], "gun", bottom=True, bevel=0.04)
    parts.hatch(m, 0.42, high, 2.80, 0.30)
    parts.lid(m, -0.45, high, 2.62, 0.62, 0.62)
    parts.aerial(m, -0.86, high, 2.24, 0.55)
    # The bed. Two racks with shells fill it, and leave a way for the barrel between them.
    m.box([0, 1.33, -1.10], [2.44, 0.18, 6.1], "enamel", "antiskid", bottom=True, bevel=0.03)
    for _ in m.both("rack"):
        m.box([0.74, 1.76, 0.66], [0.94, 0.68, 2.36], "enamel", "dark", bevel=0.03)
        for z in (-0.12, 0.66, 1.44):
            with m.only(0, 1), m.same("rack door"):
                m.box([1.22, 1.74, z], [0.04, 0.54, 0.70], "pale", bottom=True, bevel=0.012)
                m.box([1.25, 1.74, z + 0.22], [0.04, 0.18, 0.05], "gun", bottom=True)
        for x in (0.30, 1.18):
            with m.only(0, 2):
                m.box([x, 2.17, 0.66], [0.06, 0.18, 2.36], "enamel", bottom=True)
        for z in (-0.49, 1.81):
            with m.only(0, 2):
                m.box([0.74, 2.17, z], [0.90, 0.18, 0.06], "enamel", bottom=True)
        for n in range(6):
            for x in (0.54, 0.94):
                with m.only(0, 2), m.same("shell"):
                    m.lathe([x, 2.08, -0.26 + n * 0.37], [(0.145, 0), (0.145, 0.20), (0.115, 0.33), (0.02, 0.46)], ["yellow", "pale"], 8)
        with m.only(3):
            m.box([0.74, 2.24, 0.66], [0.62, 0.12, 2.1], "pale")
        with m.only(0, 2):
            mudguard(m, 1.01, 0.50, arc(-2.65, 0.60, 0.70, -1.3, 0.0, 4) + arc(-1.20, 0.60, 0.70, 0.0, 1.3, 4), "shadow", 0.05, 0.40)
        box_with_lid(m, 0.98, 0.88, 0.25, [0.46, 0.56, 1.05])
        fuel(m, 0.98, 0.88, 1.32, 0.86, 0.27)
        # Arms and rams of the spade.
        with m.only(0, 2):
            m.tube([0.72, 1.18, -4.05], [0.86, 0.66, -4.62], 0.13, "enamel", 4, False)
        ram(m, [0.36, 1.28, -4.10], [0.42, 0.72, -4.66], 0.085)
    # One spade over the whole width digs in when it fires.
    m.solid([[[-1.24, 0.22, -4.74], [1.24, 0.22, -4.74], [1.24, 1.00, -4.58], [-1.24, 1.00, -4.58]], [[1.24, 0.12, -4.92], [-1.24, 0.12, -4.92], [-1.24, 1.00, -4.74], [1.24, 1.00, -4.74]],
             [[1.24, 0.22, -4.74], [1.24, 0.12, -4.92], [1.24, 1.00, -4.74], [1.24, 1.00, -4.58]], [[-1.24, 0.12, -4.92], [-1.24, 0.22, -4.74], [-1.24, 1.00, -4.58], [-1.24, 1.00, -4.74]],
             [[-1.24, 1.00, -4.58], [1.24, 1.00, -4.58], [1.24, 1.00, -4.74], [-1.24, 1.00, -4.74]], [[-1.24, 0.12, -4.92], [1.24, 0.12, -4.92], [1.24, 0.22, -4.74], [-1.24, 0.22, -4.74]]], "hazard", 0.02)
    with m.only(0, 1):
        for x in np.linspace(-1.05, 1.05, 6):
            with m.same("tooth"):
                m.box([x, 0.13, -4.84], [0.16, 0.22, 0.10], "gun", bottom=True, taper=(1, 1.4))
    # The gun: a turntable, two cheeks and a shield with a slot.
    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 1.42, -2.70], [(1.02, 0), (1.02, 0.12), (0.92, 0.14), (0.88, 0.32)], ["gun", "gun", "enamel"], 20, cap="shadow")
    with m.only(3):
        m.lathe([0, 1.42, -2.70], [(1.02, 0), (0.88, 0.32)], "shadow", 10, cap="shadow")
    for _ in m.both("cheek"):
        cheek = [(-1.95, 1.74), (-3.40, 1.74), (-3.20, 2.55), (-2.95, 3.02), (-2.50, 3.02), (-2.20, 2.55)]
        m.solid([[[0.66, y, z] for z, y in cheek], [[0.44, y, z] for z, y in cheek][::-1]] + [[[0.44, *cheek[(n + 1) % 6][::-1]], [0.66, *cheek[(n + 1) % 6][::-1]], [0.66, *cheek[n][::-1]], [0.44, *cheek[n][::-1]]] for n in range(6)], "enamel", 0.03)
        with m.only(0, 2):
            m.tube([0.66, 2.76, -2.70], [0.76, 2.76, -2.70], 0.20, "gun", 12)
        # The shield: a plate that leans back on each side of the barrel.
        a, b, c, d = [0.36, 1.86, -1.62], [1.18, 1.86, -1.90], [1.06, 3.12, -2.22], [0.36, 3.30, -1.98]
        thick = np.array([-0.03, 0, -0.09])
        a, b, c, d = map(np.array, (a, b, c, d))
        m.solid([[a, b, c, d], [b + thick, a + thick, d + thick, c + thick], [b, b + thick, c + thick, c], [a + thick, a, d, d + thick], [d, c, c + thick, d + thick], [a + thick, b + thick, b, a]], ["enamel", "enamel"] + ["team"] * 4, 0.02)
        pane(m, [a, b, c, d], (0.06, 0.94), (0.42, 0.94), "team", 0.015, 0.012)
    # The gunner's place on the left, the loader on the right.
    m.box([-0.92, 2.10, -2.95], [0.44, 0.66, 0.85], "enamel", "team", bottom=True, bevel=0.04)
    m.box([0.92, 2.02, -3.05], [0.44, 0.50, 0.95], "pale", bottom=True, bevel=0.04)
    with m.only(0, 1):
        m.box([-0.92, 2.60, -2.72], [0.20, 0.34, 0.20], "gun", bevel=0.02)
        m.box([-0.92, 2.64, -2.61], [0.13, 0.12, 0.02], "lens")
        m.tube([0.92, 2.38, -3.45], [0.92, 2.38, -2.70], 0.125, "yellow", 10)
    m.place(0, 2.76, -2.70, 0, -0.17)
    m.box([0, -0.32, 0.75], [0.56, 0.28, 3.1], "enamel", bottom=True, bevel=0.03)
    m.box([0, 0.06, 0.55], [0.76, 0.62, 0.70], "enamel", bottom=True, bevel=0.05)
    for x in (-0.21, 0.21):
        with m.same("recoil"):
            m.tube([x, 0.38, -0.55], [x, 0.38, 2.05], 0.125, "gun", 10)
            with m.only(0, 1):
                m.tube([x, 0.38, 2.05], [x, 0.38, 2.22], 0.09, "mirror", 8)
    with m.only(0, 2):
        m.box([0, 0.20, 2.10], [0.74, 0.66, 0.16], "enamel", bottom=True, bevel=0.03)
    m.part = 2
    m.box([0, 0.02, -1.10], [0.70, 0.66, 0.80], "gun", bottom=True, bevel=0.05)
    with m.only(0, 2):
        m.box([0, 0.02, -1.54], [0.46, 0.44, 0.12], "steel", bottom=True, bevel=0.03)
    with m.only(0, 2):
        drum(m, 0, 0.02, [(-0.75, 0.30), (2.35, 0.27), (2.42, 0.31), (2.62, 0.31), (2.70, 0.235), (4.55, 0.215), (4.60, 0.18), (6.45, 0.165)], ["plain", "gun", "gun", "gun", "team", "gun", "gun"], 14)
    with m.only(3):
        drum(m, 0, 0.02, [(-0.75, 0.30), (2.70, 0.27), (4.60, 0.22), (6.7, 0.17)], ["plain", "team", "gun"], 10)
    # The muzzle brake: two thick plates with a gap for the gas.
    with m.only(0, 2):
        drum(m, 0, 0.02, [(6.40, 0.20), (6.52, 0.25), (6.60, 0.17), (7.30, 0.17)], "gun", 12)
    for z in (6.78, 7.14):
        with m.same("brake"):
            m.box([0, 0.02, z], [0.74, 0.46, 0.21], "gun", bottom=True, bevel=0.05)
    with m.only(0, 2):
        drum(m, 0, 0.02, [(7.26, 0.23), (7.40, 0.23), (7.40, 0.125), (7.15, 0.12)], ["gun", "gun", "black"], 12, "black")
    m.place()
    m.part = 0
    tail(m, 0.60, 1.02, -4.22)
    return m


def markhor():
    """Pakistan: eight wheels under a tall flat cab, a radar with ribs that turns, and one large turret with eight missiles and a laser on its roof."""
    m = Fine(1024, 24)
    axles(m, (3.45, 1.95, -1.75, -3.20), 1.09, 0.56, 0.44)
    frame(m, -4.4, 4.4, 0.92)
    # The cab: upright, high, all glass in front.
    low, high = 1.84, 2.92
    for _ in m.both("cab side"):
        flank(m, 4.72, 2.62, 0.80, low, (1.34, 1.35, 1.34), [(3.45, 0.56, 0.70)], "enamel")
        side = [[1.34, low, 4.74], [1.34, low, 2.62], [1.20, high, 2.70], [1.20, high, 4.52]]
        pane(m, side, (0.08, 0.50), (0.08, 0.84))
        pane(m, side, (0.60, 0.88), (0.20, 0.80))
        with m.only(0, 2):
            pane(m, [[1.355, 1.34, 4.60], [1.355, 1.34, 3.60], [1.345, low, 3.60], [1.345, low, 4.60]], (0.02, 0.98), (0.02, 0.98), "enamel", 0.012, 0.010)
        handle(m, 1.37, 1.72, 3.75)
        steps(m, 1.32, (0.46, 0.70), 4.36, 0.44)
        outside_mirror(m, 1.36, 2.16, 4.62)
        square_lamp(m, 0.98, 1.12, 4.80, 0.32, 0.20)
        with m.only(0, 1):
            m.box([1.12, 1.48, 4.77], [0.22, 0.26, 0.05], "team", bottom=True, bevel=0.012)
    m.face([[-1.34, 0.80, 4.72], [1.34, 0.80, 4.72], [1.34, low, 4.74], [-1.34, low, 4.74]], "enamel")
    with m.only(0, 2):
        m.face([[1.34, 0.80, 2.62], [-1.34, 0.80, 2.62], [-1.34, low, 2.62], [1.34, low, 2.62]], "shadow")
    prism(m, [(4.74, low, 1.34), (2.62, low, 1.34), (2.70, high, 1.20), (4.52, high, 1.20)], "enamel", 0.05)
    screen = [[-1.34, low, 4.74], [1.34, low, 4.74], [1.20, high, 4.52], [-1.20, high, 4.52]]
    pane(m, screen, (0.05, 0.49), (0.08, 0.82))
    pane(m, screen, (0.51, 0.95), (0.08, 0.82))
    # A visor, slats for the engine under the glass, and a machine for cold air on the roof.
    m.box([0, 2.90, 4.66], [2.30, 0.07, 0.34], "gun", bottom=True, bevel=0.015)
    with m.only(0, 2):
        m.box([0, 1.48, 4.76], [1.50, 0.36, 0.05], "grille", bottom=True)
    m.box([0, 0.80, 4.80], [2.62, 0.30, 0.20], "shadow", bottom=True, bevel=0.04)
    m.box([0, 3.02, 3.42], [1.50, 0.20, 1.10], "pale", bevel=0.05)
    fan(m, -0.34, 3.12, 3.42, 0.24, "small fan")
    fan(m, 0.34, 3.12, 3.42, 0.24, "small fan")
    # The bed, mudguards, tanks and lockers.
    m.box([0, 1.32, -0.95], [2.56, 0.16, 7.05], "enamel", "antiskid", bottom=True, bevel=0.03)
    for _ in m.both("under"):
        with m.only(0, 2):
            mudguard(m, 1.09, 0.50, arc(1.95, 0.56, 0.67, -1.3, 1.1, 6), "shadow", 0.05, 0.34)
        with m.only(0, 2):
            mudguard(m, 1.09, 0.50, arc(-3.20, 0.56, 0.67, -1.3, 0.0, 4) + arc(-1.75, 0.56, 0.67, 0.0, 1.3, 4), "shadow", 0.05, 0.38)
        fuel(m, 1.02, 0.86, 0.82, 0.86, 0.29)
        # Legs that keep it still while it fires.
        for z in (-0.35, -4.22):
            with m.same("leg"):
                with m.only(0, 2):
                    m.box([1.02, 1.08, z], [0.70, 0.24, 0.26], "enamel", bottom=True, bevel=0.03)
                with m.only(0, 2):
                    m.tube([1.30, 0.42, z], [1.30, 1.44, z], 0.11, "enamel", 10)
                with m.only(0, 2):
                    m.tube([1.30, 0.26, z], [1.30, 0.50, z], 0.065, "mirror", 8)
                with m.only(0, 2):
                    m.lathe([1.30, 0.18, z], [(0.26, 0), (0.26, 0.05), (0.10, 0.12)], "gun", 10)
    tail(m, 0.90, 1.06, -4.46)
    with m.only(0, 2):
        m.box([0, 1.50, -4.24], [1.90, 0.22, 0.34], "pale", bottom=True, bevel=0.03)
    # The generator between the cab and the turret.
    m.box([0, 1.94, 1.38], [2.36, 1.08, 2.24], "enamel", bottom=True, bevel=0.05)
    for _ in m.both("generator"):
        m.box([1.19, 1.96, 1.80], [0.04, 0.70, 1.00], "grille", bottom=True)
        with m.only(0, 1):
            m.box([1.19, 1.92, 0.72], [0.04, 0.84, 0.74], "pale", bottom=True, bevel=0.012)
            handle(m, 1.22, 1.95, 0.98)
    fan(m, -0.62, 2.48, 0.86, 0.34)
    fan(m, 0.62, 2.48, 0.86, 0.34)
    m.box([0, 2.51, 2.10], [2.0, 0.08, 0.50], "team", bevel=0.025)
    with m.only(0, 2):
        stack(m, 1.00, 2.40, 2.30, 0.44, 0.07)
    with m.only(0, 1):
        for x in (-0.3, 0.3):
            m.hose([[x, 1.60, 0.26], [x, 1.50, 0.05], [x * 1.4, 1.46, -0.35], [x * 1.5, 1.46, -0.75]], 0.05, "rubber", 6)
    with m.only(0, 2):
        m.lathe([0, 2.48, 1.50], [(0.36, 0), (0.34, 0.16), (0.20, 0.24), (0.18, 0.46)], ["enamel", "enamel", "gun"], 12, cap="gun")
    with m.only(3):
        m.tube([0, 2.48, 1.50], [0, 3.10, 1.50], 0.2, "gun", 4, False, ends=False)
    # The radar: a bent grid in a thick frame, with ribs behind it and a horn in front.
    m.part = 3
    with m.only(0, 2):
        m.lathe([0, 2.92, 1.50], [(0.25, 0), (0.25, 0.14)], "gun", 12, cap="gun")
    face = lambda a, y, d=0.0: [1.18 * np.sin(a), y, 1.50 + 0.86 - 1.05 * np.cos(a) + d]
    ways = np.linspace(-1.05, 1.05, 9)
    front, behind = [[face(-a, y) for a in -ways] for y in (3.10, 4.22)], [[face(a, y, -0.07) for a in -ways] for y in (3.10, 4.22)]
    m.sheet(front, "mesh", coarse=([0, 1], [0, 2, 4, 6, 8]))
    m.sheet(behind, "enamel", coarse=([0, 1], [0, 2, 4, 6, 8]))
    for y in (3.10, 4.22):
        m.sheet([[np.array(face(a, y)) + d for d in ([0, -0.06, 0.05], [0, -0.06, -0.11], [0, 0.06, -0.11], [0, 0.06, 0.05])] for a in ways], "team", True, 30, coarse=([0, 2, 4, 6, 8], range(5)))
    for a in (ways[0], ways[-1]):
        with m.same("radar end"):
            m.tube(np.array(face(a, 3.06, -0.03)), np.array(face(a, 4.26, -0.03)), 0.10, "team", 4, False)
    with m.only(0, 1):
        for a in ways[1:-1]:
            with m.same("rib"):
                m.tube(face(a, 3.12, -0.10), face(a, 4.20, -0.10), 0.030, "gun", 4, False, ends=False)
                m.tube(face(a, 3.12, 0.02), face(a, 4.20, 0.02), 0.020, "pale", 4, False, ends=False)
        for y in (3.47, 3.84):
            m.hose([face(a, y, -0.11) for a in ways], 0.035, "gun", 4)
    m.box([0, 3.50, 1.18], [0.40, 0.90, 0.18], "gun", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.tube([0, 3.02, 1.50], [0, 3.62, 2.18], 0.045, "gun", 6)
        m.box([0, 3.66, 2.20], [0.34, 0.20, 0.16], "gun", bottom=True, bevel=0.02)
    # The turret.
    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 1.40, -2.15], [(1.16, 0), (1.16, 0.12), (1.06, 0.14), (1.02, 0.34)], ["gun", "gun", "shadow"], 20)
    with m.only(3):
        m.lathe([0, 1.40, -2.15], [(1.16, 0), (1.02, 0.34)], "gun", 10)
    foot, head = (1.28, 1.70), (0.80, 3.50)
    prism(m, [(-2.15 + z, y, w) for z, y, w in ((*foot, 1.20), (-1.20, 1.70, 1.20), (-1.42, 2.60, 1.20), (-1.05, 3.50, 1.20), (*head, 1.20))], "enamel", 0.07)
    for _ in m.both("turret side"):
        with m.only(0, 2):
            m.box([1.215, 2.72, -2.36], [0.05, 0.62, 1.60], "pale", bottom=True, bevel=0.015)
        with m.only(0, 1):
            m.box([1.215, 1.92, -2.20], [0.05, 0.30, 1.50], "grille", bottom=True)
            parts.handrail(m, [[1.08, 3.50, -3.05], [1.08, 3.50, -1.75]], 0.14)
        m.box([0.64, 3.53, -2.64], [0.94, 0.07, 1.06], "team", bevel=0.02)
    m.box([0, 3.10, -3.46], [1.60, 0.70, 0.10], "grille", bottom=True)
    # Round tubes in the front plate, which leans back. Each one holds a missile deep inside.
    lean = np.arctan2(foot[0] - head[0], head[1] - foot[1])
    middle = np.array([(foot[1] + head[1]) / 2, -2.15 + (foot[0] + head[0]) / 2])
    m.place(0, middle[0], middle[1], 0, -lean)
    for x in (-0.86, -0.30, 0.30, 0.86):
        for y in (-0.46, 0.34):
            with m.same("tube"):
                with m.only(2, 3):
                    drum(m, x, y, [(-0.02, 0.27), (0.17, 0.27)], "gun", 12)
                    m.disc([x, y, 0.10], [0, 0, 1], 0.27, "black", 12)
                with m.only(0, 1):
                    drum(m, x, y, [(-0.02, 0.27), (0.16, 0.27), (0.17, 0.245), (0.16, 0.21), (-0.30, 0.205)], ["gun", "gun", "gun", "dark"], 14, "black")
                    drum(m, x, y, [(-0.30, 0.13), (-0.12, 0.12), (0.03, 0.06), (0.07, 0.0)], ["pale", "yellow", "yellow"], 8)
    with m.only(0, 1):
        m.box([0, -0.06, 0.02], [2.20, 0.07, 0.05], "gun", bottom=True)
    m.place()
    # The laser: a ball in a fork.
    with m.only(0, 2):
        m.lathe([0, 3.48, -1.78], [(0.40, 0), (0.38, 0.12)], "gun", 14, cap="gun")
    for x in (-0.42, 0.42):
        with m.same("fork"):
            with m.only(0, 2):
                m.box([x, 3.86, -1.78], [0.12, 0.62, 0.36], "enamel", bottom=True, bevel=0.03, taper=(1, 0.6))
    with m.only(0, 2):
        m.lathe([0, 3.90, -1.78], [(0.34 * np.cos(a), 0.34 * np.sin(a)) for a in np.linspace(-1.45, 1.45, 7)], "plain", 14)
    with m.only(3):
        m.lathe([0, 3.90, -1.78], [(0.1, -0.34), (0.36, 0), (0.1, 0.34)], "plain", 8)
    with m.only(0, 2):
        drum(m, 0, 3.90, [(-1.58, 0.25), (-1.38, 0.25), (-1.38, 0.19), (-1.44, 0.18)], ["gun", "gun", "dark"], 12, "blue_glow")
    with m.only(3):
        m.disc([0, 3.90, -1.44], [0, 0, 1], 0.2, "blue_glow", 8)
    m.part = 0
    return m


def carrier_hunter():
    """China: two huge tubes with hypersonic missiles on a cradle that lifts them, on ten wheels. Two low cabins stand left and right under their noses."""
    m = Fine(1024, 25)
    axles(m, (2.92, 1.55, -1.05, -2.42, -3.79), 1.13, 0.58, 0.46)
    frame(m, -5.1, 4.9, 0.94)
    # The two cabins, and the radiator with its winch between them.
    for _ in m.both("cabin"):
        m.place(0.95)
        low, high = 1.44, 2.14
        prism(m, [(5.16, 0.72, 0.46), (3.72, 0.60, 0.46), (3.72, low, 0.47), (5.22, low, 0.47)], "enamel", 0.05)
        prism(m, [(5.22, low, 0.47), (3.72, low, 0.47), (3.82, high, 0.38), (4.80, high, 0.38)], "enamel", 0.05)
        pane(m, [[-0.47, low, 5.22], [0.47, low, 5.22], [0.38, high, 4.80], [-0.38, high, 4.80]], (0.08, 0.92), (0.10, 0.86))
        side = [[0.47, low, 5.22], [0.47, low, 3.72], [0.38, high, 3.82], [0.38, high, 4.80]]
        pane(m, side, (0.14, 0.56), (0.10, 0.82))
        pane(m, side, (0.62, 0.90), (0.16, 0.80))
        with m.only(0, 2):
            pane(m, [[0.465, 0.70, 5.02], [0.465, 0.70, 4.12], [0.47, 1.42, 4.12], [0.47, 1.42, 5.02]], (0.02, 0.98), (0.02, 0.98), "enamel", 0.016, 0.010)
        handle(m, 0.49, 1.28, 4.28)
        square_lamp(m, 0.08, 1.02, 5.24, 0.42, 0.17)
        m.box([0, high + 0.03, 4.30], [0.58, 0.07, 0.74], "team", bevel=0.02)
        m.place()
        outside_mirror(m, 1.42, 1.60, 5.02)
        steps(m, 1.38, (0.36, 0.52), 4.55, 0.60)
        with m.only(0, 2):
            mudguard(m, 1.13, 0.52, arc(1.55, 0.58, 0.69, -1.3, 0.0, 4) + arc(2.92, 0.58, 0.69, 0.0, 0.75, 3), "shadow", 0.05, 0.36)
        with m.only(0, 2):
            mudguard(m, 1.13, 0.52, arc(-3.79, 0.58, 0.69, -1.3, 0.0, 4) + arc(-1.05, 0.58, 0.69, 0.0, 1.3, 4), "shadow", 0.05, 0.40)
        fuel(m, 1.06, 0.88, 0.25, 1.05, 0.29)
    m.box([0, 1.02, 4.45], [0.98, 0.66, 1.30], "shadow", bottom=True, bevel=0.03)
    with m.only(0, 2):
        m.box([0, 1.06, 5.12], [0.84, 0.50, 0.05], "grille", bottom=True)
    m.box([0, 0.62, 5.20], [2.76, 0.24, 0.20], "gun", bottom=True, bevel=0.04)
    with m.only(0, 1):
        m.tube([-0.28, 0.78, 5.30], [0.28, 0.78, 5.30], 0.10, "rope", 10)
        fan(m, 0, 1.35, 4.45, 0.34)
    m.box([0, 1.33, -0.75], [2.66, 0.16, 8.7], "enamel", "antiskid", bottom=True, bevel=0.03)
    # Engine house behind the cabins; lockers along the bed.
    m.box([0, 1.76, 2.75], [2.44, 0.72, 1.55], "enamel", bottom=True, bevel=0.05)
    for _ in m.both("engine house"):
        with m.only(0, 2):
            m.box([1.23, 1.76, 2.75], [0.04, 0.46, 1.20], "grille", bottom=True)
        stack(m, 1.24, 1.42, 1.78, 1.15, 0.075)
        m.box([1.16, 1.60, -1.35], [0.30, 0.40, 4.3], "enamel", bottom=True, bevel=0.03)
        m.box([1.325, 1.60, -1.35], [0.03, 0.22, 4.1], "team", bottom=True)
        # Thick rams push the cradle up.
        ram(m, [0.80, 1.50, 0.10], [0.72, 2.18, 1.70], 0.15)
        # Feet at the back that take the blast.
        with m.only(0, 2):
            m.box([1.12, 1.02, -4.86], [0.52, 0.30, 0.34], "enamel", bottom=True, bevel=0.03)
        with m.only(0, 2):
            m.tube([1.24, 0.40, -4.86], [1.24, 1.40, -4.86], 0.12, "gun", 10)
        with m.only(0, 2):
            m.lathe([1.24, 0.18, -4.86], [(0.27, 0), (0.27, 0.06), (0.11, 0.24)], "gun", 10)
    tail(m, 0.80, 1.04, -5.12)
    # The cradle, then the tubes with their rings and lids.
    with m.only(0, 2):
        m.box([0, 1.60, -4.62], [1.9, 0.42, 0.46], "gun", bottom=True, bevel=0.03)
    m.place(0, 2.22, -4.60, 0, -0.125)
    for x in (-0.66, 0.66):
        with m.same("cradle rail"):
            with m.only(0, 2):
                m.box([x, -0.62, 3.55], [0.26, 0.20, 7.3], "gun", bottom=True)
    for z in (0.30, 2.25, 4.30, 6.35):
        with m.same("saddle"):
            with m.only(0, 2):
                m.box([0, -0.46, z], [2.36, 0.34, 0.34], "shadow", bottom=True, bevel=0.03)
    for x in (-0.655, 0.655):
        with m.same("missile tube"):
            r = 0.60
            drum(m, x, 0, [(-0.45, r * 0.86), (-0.38, r), (8.30, r)], "enamel", 18, None, "gun")
            for z in (-0.20, 1.55, 3.45, 5.35, 7.10):
                with m.only(0, 1):
                    drum(m, x, 0, [(z - 0.12, r), (z - 0.10, r + 0.055), (z + 0.10, r + 0.055), (z + 0.12, r)], "gun", 18)
                with m.only(2):
                    drum(m, x, 0, [(z - 0.12, r), (z, r + 0.08), (z + 0.12, r)], "gun", 18)
                if z in (1.55, 5.35):
                    with m.only(3):
                        drum(m, x, 0, [(z - 0.10, r + 0.05), (z + 0.10, r + 0.05)], "gun", 18)
            # A wide band in the colour of the side, and a round lid with bolts.
            drum(m, x, 0, [(7.30, r + 0.012), (8.02, r + 0.012)], "team", 18)
            with m.only(0, 2):
                drum(m, x, 0, [(8.05, r), (8.08, r + 0.075), (8.34, r + 0.075), (8.36, r * 0.94), (8.50, r * 0.80)], ["gun", "gun", "gun", "team"], 18, "team")
            with m.only(3):
                drum(m, x, 0, [(8.05, r + 0.075), (8.34, r + 0.075), (8.50, r * 0.80)], ["gun", "team"], 18, "team")
            with m.only(0, 2):
                m.box([x, 0, 8.52], [0.11, r * 1.62, 0.08], "gun", bottom=True, bevel=0.02)
                m.box([x, 0, 8.52], [r * 1.62, 0.11, 0.08], "gun", bottom=True, bevel=0.02)
            with m.only(0):
                for t in np.linspace(0, 2 * np.pi, 12, endpoint=False):
                    m.tube([x + 0.60 * np.cos(t), 0.60 * np.sin(t), 8.30], [x + 0.60 * np.cos(t), 0.60 * np.sin(t), 8.40], 0.035, "steel", 5)
            with m.only(0, 1):
                m.tube([x, 0, -0.52], [x, 0, -0.44], 0.30, "black", 12)
                m.box([x, r + 0.04, 4.4], [0.18, 0.09, 1.45], "pale", bevel=0.02)
                m.box([x, r + 0.04, 2.5], [0.18, 0.09, 1.45], "pale", bevel=0.02)
    # Cables run along the tubes from one box to the next.
    with m.only(0, 1):
        m.box([0, 0.40, 0.75], [0.42, 0.24, 0.66], "gun", bevel=0.03)
        for x in (-0.09, 0.09):
            m.hose([[x, 0.40, 1.0], [x, 0.34, 2.4], [x, 0.36, 4.4], [x, 0.34, 6.2], [x * 4, 0.60, 6.9]], 0.045, "rubber", 6)
    m.place()
    for _ in m.both("aerial foot"):
        parts.aerial(m, 1.24, 2.12, 3.30, 1.7, (0.03, -0.10))
    return m


def steppe_raider():
    """Ukraine's pickup: a guided missile on each side of a sight, on a turntable in the bed. Cans, a rolled tarpaulin, and a small drone on the roof."""
    m = Fine(1024, 22)
    front_wheel, back_wheel = 1.62, -1.58
    for z in (front_wheel, back_wheel):
        for side in (-1, 1):
            tyre(m, side * 0.87, z, 0.48, 0.34, "steel", 6)
    with m.only(0, 1):
        for z in (front_wheel, back_wheel):
            with m.same("axle"):
                m.tube([-0.8, 0.46, z], [0.8, 0.46, z], 0.07, "dark", 8, ends=False)
    m.box([0, 0.66, -0.05], [1.20, 0.34, 5.0], "dark", bottom=True)
    belt = lambda z: np.interp(z, [0.9, 2.5], [1.24, 1.10])
    for _ in m.both("body side"):
        # One skin from the lamps to the tailgate, with openings for the wheels and a flare over each.
        flank(m, 2.50, 0.90, 0.50, (1.10, 1.24), (0.95, 1.00, 0.93), [(front_wheel, 0.48, 0.60)], "enamel", 0.6)
        flank(m, 0.90, -2.62, 0.50, 1.24, (0.95, 1.00, 0.93), [(back_wheel, 0.48, 0.60)], "enamel", 0.6)
        for z in (front_wheel, back_wheel):
            with m.same("flare"):
                with m.only(0, 2):
                    mudguard(m, 1.02, 0.16, arc(z, 0.48, 0.63, -1.5, 1.5, 8), "gun", 0.05)
        # The corners in front and behind close the skin.
        edge = [(0.95, 0.50), (1.00, 0.94), (0.93, 1.10)], [(0.95, 0.50), (1.00, 0.94), (0.93, 1.24)]
        for (a, y0), (b, y1) in zip(edge[0], edge[0][1:]):
            m.face([[0.80, y0, 2.58], [a, y0, 2.50], [b, y1, 2.50], [0.80, y1, 2.58]], "enamel")
        for (a, y0), (b, y1) in zip(edge[1], edge[1][1:]):
            m.face([[a, y0, -2.62], [0.80, y0, -2.65], [0.80, y1, -2.65], [b, y1, -2.62]], "enamel")
        with m.only(0, 2):
            m.box([1.00, 0.46, 0.02], [0.18, 0.10, 1.75], "gun", bottom=True, bevel=0.02)
        for z in (0.88, 0.16, -0.56):
            with m.only(0, 1), m.same("gap"):
                m.box([0.985, 0.90, z], [0.02, 0.62, 0.02], "black", bottom=True)
        handle(m, 0.99, 1.10, 0.34)
        handle(m, 0.99, 1.10, -0.40)
        outside_mirror(m, 0.98, 1.36, 0.78)
        # Inside of the bed.
        m.face([[0.86, 0.80, -2.56], [0.86, 0.80, -0.62], [0.86, 1.24, -0.62], [0.86, 1.24, -2.56]][::-1], "shadow")
        m.box([0.90, 1.27, -1.60], [0.12, 0.06, 2.06], "gun", bottom=True, bevel=0.015)
        with m.only(0, 2):
            m.box([0.965, 1.13, -1.60], [0.08, 0.17, 1.96], "team", bottom=True, bevel=0.01)
    # The bonnet: bent across and falling to the front, then down to the bumper.
    across = np.array([-1, -0.86, -0.55, 0, 0.55, 0.86, 1])[::-1]
    crown = np.array([0, 0.055, 0.12, 0.15, 0.12, 0.055, 0])
    rows = [[[a * w, belt(z) + c * s - d, z + f] for a, c in zip(across, crown)] for z, w, s, d, f in ((0.90, 0.93, 1, 0, 0), (1.5, 0.93, 1, 0, 0), (2.1, 0.92, 0.95, 0, 0), (2.40, 0.91, 0.80, 0.01, 0), (2.50, 0.90, 0.45, 0.06, 0.03))]
    m.sheet(rows, "team", coarse=([0, 2, 4], range(7)))
    m.sheet([rows[-1], [[a * 0.88, 0.50, 2.58] for a in across]], "enamel")
    with m.only(0, 2):
        m.box([0, 1.36, 1.62], [0.62, 0.10, 0.90], "gun", bevel=0.03, taper=(0.85, 0.85), shift=(0, -0.05))
    m.box([0, 0.90, 2.585], [1.02, 0.24, 0.05], "grille", bottom=True)
    for side in (-1, 1):
        square_lamp(m, side * 0.70, 0.92, 2.62, 0.28, 0.17)
    # A bar of tubes in front, with two far lights on it.
    m.box([0, 0.60, 2.66], [2.00, 0.22, 0.20], "gun", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.hose([[-0.62, 0.64, 2.74], [-0.56, 1.10, 2.76], [-0.46, 1.20, 2.74], [0.46, 1.20, 2.74], [0.56, 1.10, 2.76], [0.62, 0.64, 2.74]], 0.045, "gun", 6)
        with m.only(0, 1):
            m.hose([[-0.59, 0.90, 2.76], [0.59, 0.90, 2.76]], 0.03, "gun", 5)
    for x in (-0.26, 0.26):
        parts.lamp(m, x, 1.05, 2.84, 0.10, "far light")
    # The cabin.
    low, high = 1.23, 1.90
    prism(m, [(1.12, low, 0.92), (-0.52, low, 0.92), (-0.40, high, 0.74), (0.42, high, 0.74)], "enamel", 0.05)
    pane(m, [[-0.92, low, 1.12], [0.92, low, 1.12], [0.74, high, 0.42], [-0.74, high, 0.42]], (0.05, 0.95), (0.14, 0.92))
    pane(m, [[0.92, low, -0.52], [-0.92, low, -0.52], [-0.74, high, -0.40], [0.74, high, -0.40]], (0.10, 0.90), (0.16, 0.86))
    for _ in m.both("cabin side"):
        side = [[0.92, low, 1.12], [0.92, low, -0.52], [0.74, high, -0.40], [0.74, high, 0.42]]
        pane(m, side, (0.17, 0.53), (0.10, 0.88))
        pane(m, side, (0.57, 0.92), (0.10, 0.88))
    m.box([0, 1.98, 0.36], [1.20, 0.12, 0.14], "gun", bottom=True, bevel=0.02)
    with m.only(0, 2):
        for x in (-0.45, -0.15, 0.15, 0.45):
            m.disc([x, 1.98, 0.436], [0, 0, 1], 0.055, "white_lamp", 8)
    # A small drone on the roof: four arms with fans.
    m.box([0, 2.00, -0.04], [0.24, 0.10, 0.34], "gun", bevel=0.03)
    for x in (-0.33, 0.33):
        for z in (-0.24, 0.16):
            with m.only(0, 1), m.same("fan arm"):
                m.tube([x * 0.2, 2.01, -0.04 + (z + 0.04) * 0.4], [x, 2.01, z], 0.022, "gun", 4)
                m.lathe([x, 1.97, z], [(0.15, 0), (0.15, 0.06), (0.13, 0.06), (0.13, 0.03)], ["gun", "gun", "dark"], 10, cap="mesh")
    with m.only(2):
        for x in (-0.33, 0.33):
            for z in (-0.24, 0.16):
                m.disc([x, 2.03, z], [0, 1, 0], 0.15, "gun", 8)
    # The bed: floor, tailgate, roll bar, cans, the spare wheel and a tarpaulin.
    m.face([[-0.88, 0.80, -0.54], [0.88, 0.80, -0.54], [0.88, 0.80, -2.60], [-0.88, 0.80, -2.60]], "shadow")
    m.box([0, 0.98, -2.62], [1.84, 0.58, 0.09], "enamel", bottom=True, bevel=0.025)
    with m.only(0, 1):
        m.box([0, 1.12, -2.68], [0.30, 0.08, 0.04], "gun", bottom=True)
    m.box([0, 0.58, -2.70], [2.0, 0.20, 0.16], "gun", bottom=True, bevel=0.03)
    for side in (-1, 1):
        square_lamp(m, side * 0.82, 1.06, -2.68, 0.13, 0.26, "red", -1)
    with m.only(0, 2):
        for z in (-0.64,):
            m.hose([[-0.80, 1.25, z], [-0.76, 1.80, z], [-0.64, 1.95, z], [0.64, 1.95, z], [0.76, 1.80, z], [0.80, 1.25, z]], 0.05, "gun", 6)
        for x in (-0.74, 0.74):
            m.hose([[x, 1.78, -0.66], [x * 1.12, 1.45, -1.20], [x * 1.16, 1.27, -1.50]], 0.04, "gun", 6)
    for x in (-0.68, -0.46):
        parts.can(m, x, 0.98, -0.82, 0, material="pale")
    m.box([0.10, 0.96, -0.78], [0.62, 0.32, 0.32], "wood", bottom=True, bevel=0.02)
    parts.roll(m, [-0.62, 1.00, -2.42], [0.50, 1.00, -2.42], 0.15)
    with m.only(0, 1):
        m.place(0.66, 1.02, -1.02, 0.5)
        parts.can(m, 0, 0, 0)
        m.place()
    parts.aerial(m, 0.84, 1.24, 1.02, 1.6)
    # The turntable: a post, a seat for the gunner, the sight in the middle and two thick tubes.
    m.part = 1
    with m.only(0, 2):
        m.lathe([0, 0.80, -1.65], [(0.56, 0), (0.54, 0.10), (0.24, 0.16), (0.20, 1.15)], ["gun", "gun", "enamel"], 14, cap="gun")
    with m.only(3):
        m.tube([0, 0.8, -1.65], [0, 1.95, -1.65], 0.22, "enamel", 4, False, ends=False)
    m.box([0, 2.02, -1.65], [1.02, 0.18, 0.54], "gun", bottom=True, bevel=0.03)
    m.box([0, 2.34, -1.62], [0.30, 0.52, 0.62], "enamel", bottom=True, bevel=0.04)
    with m.only(0, 2):
        m.box([0, 2.42, -1.30], [0.22, 0.24, 0.05], "gun", bottom=True, bevel=0.01)
        m.disc([0, 2.42, -1.27], [0, 0, 1], 0.085, "lens", 10)
    with m.only(0, 1):
        m.tube([0, 2.44, -2.08], [0, 2.44, -1.92], 0.06, "rubber", 8)
        m.hose([[-0.20, 1.98, -1.92], [-0.20, 1.92, -2.22], [0.20, 1.92, -2.22], [0.20, 1.98, -1.92]], 0.025, "gun", 5)
        m.box([0, 1.42, -2.02], [0.36, 0.07, 0.34], "rubber", bottom=True, bevel=0.02)
        m.tube([0, 1.40, -1.80], [0, 1.40, -2.0], 0.04, "gun", 6)
    for x in (-0.44, 0.44):
        with m.same("launcher"):
            r = 0.235
            drum(m, x, 2.38, [(-2.78, r + 0.03), (-2.60, r), (-0.58, r)], ["gun", "enamel"], 14, None, "black")
            for z in (-2.2, -1.25):
                with m.only(0, 2):
                    m.tube([x, 2.38, z], [x, 2.38, z + 0.10], r + 0.025, "gun", 14)
            with m.only(0, 2):
                drum(m, x, 2.38, [(-0.98, r + 0.004), (-0.94, r + 0.03), (-0.64, r + 0.03), (-0.60, r)], "team", 14)
            with m.only(3):
                drum(m, x, 2.38, [(-0.98, r + 0.03), (-0.60, r + 0.03)], "team", 14)
            with m.only(0, 2):
                drum(m, x, 2.38, [(-0.58, r + 0.025), (-0.42, r + 0.025), (-0.42, r - 0.04), (-0.62, r - 0.045)], ["gun", "gun", "black"], 14, "black")
            with m.only(3):
                drum(m, x, 2.38, [(-0.60, r + 0.03), (-0.42, r + 0.03)], "gun", 14, "black")
            with m.only(0, 2):
                drum(m, x, 2.38, [(-0.62, 0.13), (-0.50, 0.11), (-0.42, 0.0)], "yellow", 8)
            with m.only(0, 1):
                m.box([x, 2.65, -1.72], [0.07, 0.07, 0.55], "gun", bevel=0.015)
    m.part = 0
    return m


def lightkeeper():
    """NATO's laser: one armoured hull with slanted sides on eight wheels. A deep lens in a thick housing turns to whatever flies, and a flat radar turns over the crew."""
    m = Fine(1024, 6)
    rows = (2.42, 1.12, -1.42, -2.72)
    axles(m, rows, 1.10, 0.58, 0.42)
    m.box([0, 0.86, -0.15], [1.70, 0.66, 6.6], "dark", bottom=True)
    # The hull: low sides with openings for the wheels, a sharp edge all around, and slanted plates above it.
    edge, roof = 1.42, 2.12
    for _ in m.both("hull side"):
        flank(m, 3.42, -3.70, 0.76, edge, (1.32, 1.38, 1.42), [(z, 0.58, 0.655) for z in rows], "enamel", 0.55, 0.26)
        m.box([1.42, edge, -0.14], [0.07, 0.12, 7.0], "team", bottom=True, bevel=0.02)
        side = [[1.42, edge, 3.42], [1.42, edge, -3.70], [1.06, roof, -3.50], [1.06, roof, 1.92]]
        pane(m, side, (0.30, 0.42), (0.40, 0.88), rim=0.03)
        with m.only(0, 2):
            pane(m, side, (0.27, 0.45), (0.06, 0.95), "enamel", 0.012, 0.012)
        pane(m, side, (0.49, 0.64), (0.16, 0.86), "grille", 0.02, 0.03)
        with m.only(0, 2):
            pane(m, side, (0.82, 0.97), (0.14, 0.86), "pale", 0.02, 0.012)
        square_lamp(m, 1.02, 1.24, 3.44, 0.34, 0.15)
        steps(m, 1.36, (0.44, 0.66), -0.15, 0.6)
        with m.only(0, 1):
            m.hose([[0.60, 0.84, 3.50], [0.60, 0.78, 3.62], [0.60, 0.90, 3.65], [0.60, 0.96, 3.50]], 0.035, "gun", 6)
    prism(m, [(3.42, edge, 1.42), (-3.70, edge, 1.42), (-3.50, roof, 1.06), (1.92, roof, 1.06)], "enamel", 0.05)
    m.face([[-1.32, 0.76, 3.42], [1.32, 0.76, 3.42], [1.42, edge, 3.42], [-1.42, edge, 3.42]], "enamel")
    m.face([[1.32, 0.76, -3.70], [-1.32, 0.76, -3.70], [-1.42, edge, -3.70], [1.42, edge, -3.70]], "enamel")
    # The crew looks out through two narrow panes in the front plate.
    nose = [[-1.42, edge, 3.42], [1.42, edge, 3.42], [1.06, roof, 1.92], [-1.06, roof, 1.92]]
    for a in ((0.13, 0.47), (0.53, 0.87)):
        pane(m, nose, a, (0.56, 0.86), rim=0.035)
    pane(m, nose, (0.22, 0.78), (0.10, 0.44), "team", 0.02, 0.014)
    with m.only(0, 2):
        m.box([0, 1.08, 3.43], [1.30, 0.26, 0.06], "grille", bottom=True)
    m.box([0, 0.80, 3.47], [2.5, 0.20, 0.18], "gun", bottom=True, bevel=0.04)
    parts.hatch(m, 0.58, roof, 1.55, 0.30)
    parts.hatch(m, -0.58, roof, 1.55, 0.30)
    # Copper capacitors lie in a cradle behind the crew.
    m.box([0, roof + 0.10, 0.22], [1.86, 0.20, 1.16], "gun", bevel=0.03)
    for x in (-0.60, 0, 0.60):
        with m.same("capacitor"):
            with m.only(0, 2):
                drum(m, x, roof + 0.36, [(-0.34, 0.16), (-0.30, 0.22), (-0.14, 0.22), (-0.14, 0.25), (0.58, 0.25), (0.58, 0.22), (0.74, 0.22), (0.78, 0.16)], ["gun", "gun", "copper", "copper", "copper", "gun", "gun"], 12, "gun", "gun")
            with m.only(3):
                m.tube([x, roof + 0.36, -0.30], [x, roof + 0.36, 0.76], 0.25, "copper", 6)
    with m.only(0, 1):
        for x in (-0.60, 0.60):
            m.hose([[x, roof + 0.36, -0.30], [x, roof + 0.30, -0.44], [x * 0.9, roof + 0.05, -0.50]], 0.05, "rubber", 6)
    parts.aerial(m, 0.94, roof, -3.36, 1.5)
    parts.aerial(m, -0.94, roof, -3.36, 1.5)
    tail(m, 1.10, 1.02, -3.70)
    with m.only(0, 2):
        m.box([0, 1.30, -3.70], [1.50, 0.26, 0.06], "grille", bottom=True)
    # The radar that finds the targets, on its mast in front.
    with m.only(0, 2):
        m.lathe([0, roof, 1.32], [(0.24, 0), (0.22, 0.12), (0.12, 0.18), (0.11, 0.70)], ["enamel", "enamel", "gun"], 12, cap="gun")
    with m.only(3):
        m.tube([0, roof, 1.32], [0, 2.8, 1.32], 0.12, "gun", 4, False, ends=False)
    m.part = 3
    m.box([0, 3.17, 1.32], [1.50, 0.76, 0.18], "team", bottom=True, bevel=0.04)
    m.box([0, 3.17, 1.42], [1.30, 0.58, 0.04], "gun", bottom=True)
    with m.only(0, 1):
        for x in np.linspace(-0.54, 0.54, 7):
            with m.same("strip"):
                m.box([x, 3.17, 1.45], [0.09, 0.50, 0.04], "pale", bottom=True)
        for y in (2.97, 3.17, 3.37):
            with m.same("fin"):
                m.box([0, y, 1.20], [1.20, 0.05, 0.12], "gun", bottom=True)
    # What turns: a fork with thick arms.
    m.part = 1
    middle = -1.78
    with m.only(0, 2):
        m.lathe([0, roof, middle], [(1.10, 0), (1.10, 0.10), (1.00, 0.12), (0.92, 0.30)], ["gun", "gun", "enamel"], 22, cap="shadow")
    with m.only(3):
        m.lathe([0, roof, middle], [(1.10, 0), (0.92, 0.30)], "enamel", 12)
    for _ in m.both("arm"):
        arm = [(0.62, 2.40), (-0.66, 2.40), (-0.40, 3.52), (0.30, 3.52)]
        a = [[1.20, y, middle + z] for z, y in arm]
        b = [[0.90, y, middle + z] for z, y in arm]
        m.solid([a, b[::-1]] + [[b[(n + 1) % 4], a[(n + 1) % 4], a[n], b[n]] for n in range(4)], "enamel", 0.05)
        with m.only(0, 2):
            m.tube([1.16, 3.18, middle - 0.03], [1.28, 3.18, middle - 0.03], 0.24, "gun", 14)
        m.box([1.21, 2.72, middle], [0.05, 0.30, 0.80], "team", bottom=True, bevel=0.015)
    # The housing: rings one behind the other, cooling fins at the back, and the lens deep inside.
    y = 3.18
    at = lambda *profile: [(middle + z, r) for z, r in profile]
    with m.only(0, 2):
        drum(m, 0, y, at((-0.86, 0.34), (-0.80, 0.52), (-0.62, 0.60), (-0.10, 0.62)), "gun", 20, None, "gun")
    with m.only(3):
        drum(m, 0, y, at((-0.86, 0.45), (-0.10, 0.72)), "gun", 16, None, "gun")
    for z in (-0.70, -0.54, -0.38, -0.22):
        with m.only(0, 1), m.same("cooling fin"):
            drum(m, 0, y, at((z, 0.60), (z, 0.78), (z + 0.06, 0.78), (z + 0.06, 0.60)), "steel", 20)
    with m.only(2):
        for z in (-0.66, -0.38):
            drum(m, 0, y, at((z, 0.76), (z + 0.14, 0.76)), "steel", 20, "steel", "steel")
    with m.only(0, 2):
        drum(m, 0, y, at((-0.10, 0.62), (-0.08, 0.86), (0.42, 0.90), (0.46, 0.86), (0.60, 0.86), (0.64, 0.93), (0.96, 0.96), (1.04, 0.92), (1.04, 0.82)), ["enamel", "enamel", "gun", "gun", "gun", "team", "enamel", "gun"], 20)
    with m.only(3):
        drum(m, 0, y, at((-0.10, 0.80), (0.42, 0.90), (0.64, 0.90), (1.04, 0.94), (1.04, 0.82)), ["enamel", "gun", "team", "gun"], 16)
    with m.only(0, 2):
        drum(m, 0, y, at((1.04, 0.82), (0.88, 0.76), (0.88, 0.70), (0.66, 0.66), (0.66, 0.60), (0.46, 0.58)), ["gun", "steel", "dark", "steel", "dark"], 20)
    with m.only(3):
        drum(m, 0, y, at((1.04, 0.82), (0.50, 0.58)), "dark", 16)
    with m.only(0, 2):
        drum(m, 0, y, at((0.46, 0.58), (0.54, 0.36), (0.57, 0.0)), "blue_glow", 20)
    with m.only(3):
        m.disc([0, y, middle + 0.5], [0, 0, 1], 0.60, "blue_glow", 16)
    # Two small eyes on top aim it.
    for x in (-0.34, 0.34):
        with m.only(0, 2), m.same("eye"):
            m.box([x, y + 0.92, middle + 0.20], [0.26, 0.22, 0.56], "gun", bevel=0.03)
            m.disc([x, y + 0.92, middle + 0.485], [0, 0, 1], 0.08, "lens", 10)
    m.part = 0
    return m


def static():
    """The Soviet jammer: an iron truck with a long bonnet and round fenders. On its bed two thick rings with coils turn around a red core."""
    m = Fine(1024, 9)
    axles(m, (2.42, -1.42, -2.78), 1.13, 0.62, 0.46)
    frame(m, -3.7, 3.3, 0.96)
    # The bonnet: plates and rivets, a high grille, a bumper with stripes.
    prism(m, [(3.38, 0.86, 0.74), (1.80, 0.86, 0.86), (1.80, 1.86, 0.84), (3.30, 1.70, 0.72)], "team", 0.07)
    m.box([0, 1.26, 3.38], [1.14, 0.74, 0.08], "grille", bottom=True)
    with m.only(0, 2):
        for x in (-0.60, 0.60):
            m.box([x, 1.26, 3.40], [0.08, 0.84, 0.12], "steel", bottom=True, bevel=0.015)
        m.box([0, 1.68, 3.38], [1.28, 0.09, 0.14], "steel", bottom=True, bevel=0.015)
    m.box([0, 0.78, 3.56], [2.56, 0.30, 0.20], "gun", bottom=True, bevel=0.03)
    for _ in m.both("front"):
        mudguard(m, 1.12, 0.62, [(1.48, 0.62)] + arc(2.42, 0.62, 0.80, -1.15, 1.35, 8), "team", 0.07)
        with m.only(0, 1):
            for z in (2.35, 2.62, 2.89):
                m.box([0.80, 1.40, z], [0.05, 0.34, 0.10], "dark", bottom=True)
        parts.lamp(m, 1.00, 1.36, 3.26, 0.17, "headlamp")
        with m.only(0, 1):
            m.tube([1.00, 1.05, 3.02], [1.00, 1.24, 3.14], 0.05, "gun", 6)
        with m.only(0, 2):
            m.box([1.16, 0.60, 1.08], [0.46, 0.07, 0.90], "steel", bottom=True)
        stack(m, 1.14, 1.10, 0.36, 2.20, 0.10, "steel")
    # The cab: a box of iron with small panes under a brow.
    low, high = 1.84, 2.68
    prism(m, [(1.84, 0.84, 1.16), (0.52, 0.84, 1.16), (0.52, low, 1.16), (1.84, low, 1.16)], "team", 0.05)
    prism(m, [(1.84, low, 1.14), (0.52, low, 1.14), (0.58, high, 1.00), (1.66, high, 1.00)], "team", 0.06)
    screen = [[-1.14, low, 1.84], [1.14, low, 1.84], [1.00, high, 1.66], [-1.00, high, 1.66]]
    pane(m, screen, (0.08, 0.48), (0.18, 0.80), rim=0.03)
    pane(m, screen, (0.52, 0.92), (0.18, 0.80), rim=0.03)
    m.box([0, 2.60, 1.84], [2.10, 0.06, 0.42], "steel", bottom=True, bevel=0.015)
    for _ in m.both("door"):
        pane(m, [[1.14, low, 1.84], [1.14, low, 0.52], [1.00, high, 0.58], [1.00, high, 1.66]], (0.16, 0.78), (0.14, 0.80), rim=0.03)
        with m.only(0, 2):
            pane(m, [[1.16, 0.96, 1.76], [1.16, 0.96, 0.66], [1.16, 1.80, 0.66], [1.16, 1.80, 1.76]], (0.03, 0.97), (0.02, 0.97), "team", 0.02, 0.012)
        handle(m, 1.19, 1.58, 0.84)
        outside_mirror(m, 1.18, 2.02, 1.76)
    parts.lid(m, 0, high, 1.02, 0.80, 0.66, material="steel")
    # The bed of iron plates with everything that stands on it.
    m.box([0, 1.38, -1.75], [2.60, 0.18, 4.05], "steel", "antiskid", bottom=True, bevel=0.03)
    for _ in m.both("bed"):
        with m.only(0, 2):
            mudguard(m, 1.13, 0.54, arc(-2.78, 0.62, 0.73, -1.3, 0.0, 4) + arc(-1.42, 0.62, 0.73, 0.0, 1.3, 4), "steel", 0.05, 0.40)
        fuel(m, 1.02, 0.92, -0.22, 0.80, 0.29)
        # A generator that glows at its sides.
        m.box([1.06, 1.98, -0.24], [0.05, 0.62, 0.62], "hot", bottom=True)
        with m.only(0, 1):
            for z in np.linspace(-0.54, 0.06, 5):
                m.box([1.10, 1.98, z], [0.05, 0.66, 0.05], "gun", bottom=True)
        # Insulators at the corners feed the rings.
        for z in (-1.10, -3.42):
            with m.same("insulator"):
                with m.only(0, 1):
                    m.lathe([1.02, 1.47, z], [(0.26, 0), (0.26, 0.16), (0.13, 0.18), (0.23, 0.26), (0.13, 0.34), (0.23, 0.42), (0.13, 0.50), (0.10, 0.66), (0.16, 0.72), (0.0, 0.84)], ["gun", "gun"] + ["pale"] * 5 + ["gun"], 12)
            with m.only(2, 3):
                m.lathe([1.02, 1.47, z], [(0.22, 0), (0.18, 0.55), (0.0, 0.84)], "pale", 8)
            with m.only(0, 1):
                m.hose([[1.02, 2.20, z], [0.78, 2.05, z + (0.25 if z < -2 else -0.25)], [0.40, 1.80, z + (0.75 if z < -2 else -0.75)]], 0.035, "rubber", 5)
    m.box([0, 1.98, -0.22], [2.10, 1.04, 0.92], "steel", bottom=True, bevel=0.05)
    fan(m, -0.50, 2.50, -0.22, 0.34)
    fan(m, 0.50, 2.50, -0.22, 0.34)
    tail(m, 1.10, 1.10, -3.80)
    with m.only(0, 2):
        m.lathe([0, 1.47, -2.26], [(0.86, 0), (0.86, 0.14), (0.66, 0.30), (0.62, 0.46)], ["gun", "steel", "steel"], 18, cap="gun")
    with m.only(3):
        m.lathe([0, 1.47, -2.26], [(0.86, 0), (0.62, 0.46)], "steel", 10, cap="gun")
    # What turns: a neck of insulators, and two rings that cross.
    m.part = 3
    with m.only(0, 2):
        m.lathe([0, 1.93, -2.26], [(0.50, 0), (0.48, 0.12), (0.24, 0.16), (0.40, 0.28), (0.22, 0.40), (0.36, 0.52), (0.20, 0.64), (0.32, 0.76), (0.18, 0.88), (0.18, 1.30)], ["gun", "gun"] + ["pale"] * 6 + ["steel"], 14)
    with m.only(3):
        m.lathe([0, 1.93, -2.26], [(0.40, 0), (0.24, 1.2)], "pale", 8)
    core = 3.52
    with m.only(0, 2):
        m.lathe([0, core, -2.26], [(0.46 * np.cos(a), 0.46 * np.sin(a)) for a in np.linspace(-1.5, 1.5, 8)], "red", 14)
    with m.only(3):
        m.lathe([0, core, -2.26], [(0.1, -0.45), (0.46, 0), (0.1, 0.45)], "red", 8)
    with m.only(0, 2):
        m.lathe([0, core - 0.07, -2.26], [(0.50, 0), (0.50, 0.14)], "steel", 14)
    for name, radius, thick, angle, tilt in (("large ring", 1.42, 0.15, 0.0, 0.42), ("small ring", 1.00, 0.125, 0.0, -0.62)):
        m.place(0, core, -2.26, angle, tilt)
        with m.only(0, 2):
            torus(m, radius, thick, "team")
        with m.only(3):
            torus(m, radius, thick * 1.2, "team", sides=16, around=6)
        for n in range(6):
            # Coils of copper between iron collars.
            t = n * np.pi / 3 + np.pi / 6
            with m.same(name + " coil"):
                with m.only(0, 2):
                    torus(m, radius, thick * 1.45, "rope", t - 0.20, t + 0.20, 4)
                with m.only(0, 1):
                    for d in (-0.22, 0.22):
                        torus(m, radius, thick * 1.7, "steel", t + d - 0.03, t + d + 0.03, 2)
                        for e in (-0.03, 0.03):
                            way = np.array([-np.sin(t + d), 0, np.cos(t + d)]) * np.sign(e)
                            m.disc(np.array([np.cos(t + d + e), 0, np.sin(t + d + e)]) * radius, way, thick * 1.7, "steel", 8)
        # It hangs on two arms at the core.
        for side in (-1, 1):
            with m.only(0, 2):
                m.tube([side * 0.40, 0, 0], [side * radius, 0, 0], 0.075, "steel", 8, ends=False)
    m.place()
    m.part = 0
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    drone_truck=drone_truck, gun_truck=gun_truck, markhor=markhor, carrier_hunter=carrier_hunter, steppe_raider=steppe_raider,
    static=static, lightkeeper=lightkeeper).items()}
