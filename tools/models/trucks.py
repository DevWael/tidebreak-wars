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
        for z in (0.10, 1.20, 2.35, 3.38):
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


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(
    drone_truck=drone_truck, carrier_hunter=carrier_hunter).items()}
