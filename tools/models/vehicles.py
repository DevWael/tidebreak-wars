"""
The vehicles of the big arsenal that all countries of a union share: Chameleon, Refractor and Strider of NATO, Coil Crawler,
Colossus and Magnet Crane of the Soviet Union. The ten of the countries are in vehicles_countries.py and use the pieces from here.
Each has one shape that nothing else has and that is seen from far: a crest, a prism, long legs, coils, a ship on tracks, a boom.
"""
import numpy as np

from shapes import Fine
import parts
from trucks import arc, axles, fan, frame, pane, prism, ram, torus, tyre


def barrel(m, y, start, end, thick, muzzle=True, x=0.0, sleeve=True, paint="enamel"):
    """A gun along z. It belongs to the part that is set."""
    m.tube([x, y, start], [x, y, end], thick, "gun", 12, thin=thick * 0.88)
    if sleeve:
        m.tube([x, y, start], [x, y, start + (end - start) * 0.34], thick * 1.7, paint, 12, thin=thick * 1.4)
    if muzzle:
        m.tube([x, y, end - thick * 4.5], [x, y, end + thick * 0.4], thick * 1.55, "gun", 10)
        m.disc([x, y, end + thick * 0.42], [0, 0, 1], thick * 0.8, "black", 8)


def running_gear(m, x, long, count=6, radius=0.38, wide=0.62, top=1.04, ends=0.36, y=0.74, z=0.0):
    """Both tracks of a tank."""
    reach = long / 2 - 0.9
    for side in (-1, 1):
        parts.tracks(m, side * x, [z + reach - n * 2 * reach / (count - 1) for n in range(count)], radius, wide, front=(z + long / 2, y), back=(z - long / 2, y - 0.04), ends=ends, top=top)


def tank_hull(m, wide, front, back, low, deck, paint="enamel", nose=1.5, skirt=True, x=1.5):
    """A belly between the tracks, a hull over them with a slanted front, skirts and an engine deck."""
    m.box([0, low - 0.12, (front + back) / 2 - 0.1], [x * 2 - 0.66, 0.66, front - back - 0.9], "dark", bottom=True)
    prism(m, [(front, low, wide), (back, low, wide), (back + 0.12, deck, wide - 0.12), (front - nose, deck, wide - 0.12)], paint, 0.05)
    m.face([[-wide * 0.7, low - 0.5, front - 0.5], [wide * 0.7, low - 0.5, front - 0.5], [wide, low, front], [-wide, low, front]], paint)
    if skirt:
        for _ in m.both("skirt"):
            long = (front - back - 0.8) / 4
            for n in range(4):
                m.box([wide + 0.03, low - 0.18, back + 0.4 + long * (n + 0.5)], [0.08, 0.60, long - 0.06], paint, bottom=True, bevel=0.02)
            m.box([wide + 0.07, low + 0.10, (front + back) / 2 - 0.2], [0.08, 0.14, front - back - 1.0], "team", bottom=True, bevel=0.015)
    for side in (-1, 1):
        parts.lamp(m, side * (wide - 0.42), (low + deck) / 2, front - nose * 0.52, 0.11)
        parts.lamp(m, side * (wide - 0.25), (low + deck) / 2, back + 0.02, 0.07, "tail", -1, "red")
    with m.only(0, 2):
        m.box([0, deck + 0.03, back + 1.05], [wide * 1.5, 0.07, 1.5], "pale", bevel=0.02)
        m.box([0, (low + deck) / 2, back + 0.02], [wide * 1.1, (deck - low) * 0.6, 0.10], "grille", bottom=True)
    with m.only(0, 1):
        for side in (-1, 1):
            fan(m, side * wide * 0.36, deck + 0.07, back + 1.05, 0.46)


def ball(m, at, radius, material, sides=14, flat=1.0):
    """A round body. flat below 1 makes it lower than wide."""
    for first, last, around, steps in ((0, 1, sides, 7), (2, 3, 8, 4)):
        with m.only(first, last):
            turned = np.linspace(-np.pi / 2, np.pi / 2, steps + 1)
            m.lathe(at, [(max(radius * np.cos(a), 1e-3), radius * flat * np.sin(a)) for a in turned], material, around)


def chameleon():
    """NATO: a low tank with a crest of slanted screens that show what stands behind it, two eyes that turn by themselves, and a tail that is an aerial."""
    m = Fine(1024, 101)
    running_gear(m, 1.46, 7.4, 7, 0.34, 0.56)
    tank_hull(m, 1.86, 4.0, -3.8, 1.02, 1.52, nose=2.0)
    # Screens lean against the hull like scales.
    for _ in m.both("scales"):
        for n, z in enumerate(np.linspace(2.0, -3.1, 6)):
            with m.same("scale"):
                m.place(1.72, 1.50, z, np.pi / 2, -0.55)
                m.slab([(-0.52, 0.42), (0.0, 0.80), (0.52, 0.42), (0.40, 0.0), (-0.40, 0.0)], 0.0, 0.05, "mirror", bevel=0.012, bottom=True)
                m.place()
    # The tail.
    spiral = [[0, 1.6 + 0.10 * n + 0.75 * np.sin(n * 0.62) * (1 - n / 16), -3.9 - 0.75 * (1 - n / 16) * (1 - np.cos(n * 0.62)) - 0.05 * n] for n in range(13)]
    m.hose(spiral, 0.085, "team", 7)
    m.part = 1
    m.slab([(0.7, 1.7), (1.35, 0.8), (1.45, -1.0), (0.9, -1.9), (-0.9, -1.9), (-1.45, -1.0), (-1.35, 0.8), (-0.7, 1.7)], 1.54, 2.14, "enamel", "enamel", inset=0.26, bevel=0.05)
    # The crest: seven screens in a row, higher in the middle.
    for n, (z, high) in enumerate(zip(np.linspace(0.9, -2.0, 6), (0.55, 0.95, 1.25, 1.3, 1.05, 0.7))):
        plate_up(m, 0, 2.05, z, 0.62, high, "team" if n % 2 else "mirror")
    for _ in m.both("eye"):
        ball(m, [1.02, 2.12, 0.92], 0.34, "enamel", 12)
        m.tube([1.10, 2.16, 1.14], [1.22, 2.20, 1.42], 0.15, "gun", 10)
        m.disc([1.223, 2.20, 1.426], [0.4, 0.14, 1], 0.12, "lens", 10)
    m.box([0, 1.88, 1.52], [0.7, 0.42, 0.5], "enamel", bottom=True, bevel=0.04)
    m.part = 2
    barrel(m, 1.90, 1.7, 5.9, 0.085)
    m.part = 0
    return m


def plate_up(m, x, y, z, wide, high, material, thick=0.07, lean=-0.35):
    """A standing plate with a point, that looks along x and leans back."""
    side = [(z + wide / 2, y), (z - wide / 2, y), (z - wide / 2 + lean * high, y + high * 0.75), (z + lean * high, y + high), (z + wide / 2 + lean * high * 0.6, y + high * 0.6)]
    right, left = [[x + thick / 2, b, a] for a, b in side], [[x - thick / 2, b, a] for a, b in side]
    count = len(side)
    m.solid([right[::1], left[::-1]] + [[left[(n + 1) % count], right[(n + 1) % count], right[n], left[n]] for n in range(count)], material, 0.012)


def refractor():
    """NATO: eight wheels, and on its back a large prism of glass in a ring. A lens in front of it throws the beam."""
    m = Fine(1024, 102)
    axles(m, (3.0, 1.55, -1.55, -3.0), 1.18, 0.56, 0.44)
    frame(m, -3.9, 3.7, 0.98)
    for _ in m.both("body"):
        with m.only(0, 2):
            m.box([1.15, 1.30, 0], [0.80, 0.14, 7.5], "enamel", bottom=True, bevel=0.03)
            m.box([1.56, 1.28, 0], [0.06, 0.12, 7.4], "team", bottom=True)
        m.box([1.12, 0.92, 0], [0.62, 0.62, 1.5], "shadow", bottom=True, bevel=0.03)
    prism(m, [(4.0, 0.95, 1.12), (1.75, 0.95, 1.2), (1.75, 2.35, 1.0), (2.75, 2.35, 0.95), (3.9, 1.55, 1.10)], "enamel", 0.05)
    screen = [[-1.07, 1.62, 3.80], [1.07, 1.62, 3.80], [0.95, 2.30, 2.82], [-0.95, 2.30, 2.82]]
    pane(m, screen, (0.06, 0.48), (0.10, 0.90))
    pane(m, screen, (0.52, 0.94), (0.10, 0.90))
    for side in (-1, 1):
        parts.lamp(m, side * 0.8, 1.22, 4.03, 0.13)
    prism(m, [(1.6, 1.37, 1.3), (-3.9, 1.37, 1.3), (-3.7, 1.85, 1.05), (1.4, 1.85, 1.05)], "enamel", 0.05)
    for _ in m.both("cells"):
        with m.only(0, 2):
            for z in (-3.0, -2.3, 0.8):
                m.box([1.20, 1.62, z], [0.16, 0.30, 0.46], "blue_glow", bottom=True)
    m.part = 1
    m.lathe([0, 1.85, -1.1], [(1.05, 0), (1.05, 0.14), (0.8, 0.22), (0.7, 0.35)], "gun", 18, cap="gun")
    # The prism lies across, its edge up. Light comes in behind and leaves in front.
    mid, half, long = 3.05, 1.12, 0.95
    a, b, c = (0.95, mid - 0.75), (-0.95, mid - 0.75), (0.0, mid + 1.05)
    corners = lambda x: [[x, y, z - 1.1] for z, y in (a, b, c)]
    right, left = corners(long), corners(-long)
    m.solid([right[::1], left[::-1], [left[1], right[1], right[0], left[0]], [left[2], right[2], right[1], left[1]], [left[0], right[0], right[2], left[2]]], ["glass", "glass", "blue_glow", "mirror", "blue_glow"], 0.03)
    for _ in m.both("cheek"):
        m.place(1.06, mid - 0.15, -1.1, 0, 0)
        ring = [[0.0, half * 1.22 * np.cos(t), half * 1.22 * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 19)]
        m.hose(ring, 0.13, "team", 8)
        m.place()
        m.tube([1.06, 1.95, -1.1], [1.06, 2.05, -1.1], 0.20, "gun", 8)
        m.box([1.06, 2.05, -1.1], [0.22, 0.55, 0.9], "enamel", bottom=True, bevel=0.03)
    m.part = 2
    m.tube([0, mid - 0.2, 0.05], [0, mid - 0.2, 1.15], 0.30, "enamel", 14, thin=0.40)
    m.tube([0, mid - 0.2, 1.10], [0, mid - 0.2, 1.24], 0.46, "gun", 14)
    m.disc([0, mid - 0.2, 1.25], [0, 0, 1], 0.38, "blue_glow", 14)
    m.part = 0
    return m


def leg(m, part, hip, knee, foot, thick=0.24, paint="enamel", claw=0.55):
    """One leg of a machine, in its own part so that it can step: thigh, knee and shin, with a ram along the thigh and a broad foot."""
    m.part = part
    hip, knee, foot = (np.asarray(p, float) for p in (hip, knee, foot))
    ball(m, hip, thick * 1.5, "gun", 10)
    m.tube(hip, knee, thick, paint, 8, thin=thick * 0.72)
    m.tube(knee, foot + [0, 0.3, 0], thick * 0.80, paint, 8, thin=thick * 0.45)
    ball(m, knee, thick * 1.15, "team", 10)
    with m.only(0, 1):
        ram(m, hip + [0, -0.55, 0], hip + (knee - hip) * 0.72 + [0, -0.22, 0], thick * 0.36)
        m.tube(foot + [0, 0.62, 0], foot + [0, 0.85, 0], thick * 0.72, "gun", 8)
    m.lathe(foot, [(claw, 0.0), (claw * 0.92, 0.12), (thick * 0.7, 0.34)], "gun", 10, cap="gun")
    m.part = 0


def strider():
    """NATO: a small cabin high up on four long legs, with two guns under its chin."""
    m = Fine(1024, 103)
    for n, (x, z) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
        leg(m, 4 + n, [x * 1.0, 5.0, z * 0.95], [x * 2.7, 6.3, z * 2.6], [x * 3.4, 0, z * 3.4], 0.25)
    # The body: a drop of armour with glass in front.
    m.loft([parts.section(parts.oval(w, h, 12, 2.6), z, 0, y) for z, w, h, y in ((-2.3, 0.45, 0.35, 5.55), (-1.7, 0.95, 0.75, 5.45), (0, 1.25, 0.98, 5.35), (1.3, 1.10, 0.90, 5.35), (2.1, 0.62, 0.52, 5.30))], "enamel")
    ball(m, [0, 5.72, 1.22], 0.86, "glass", 14, 0.72)
    m.box([0, 6.30, -0.35], [1.1, 0.16, 1.9], "team", bottom=True, bevel=0.04)
    for _ in m.both("engine"):
        m.tube([0.72, 5.95, -0.7], [0.72, 6.0, -2.35], 0.30, "shadow", 10, thin=0.24)
        m.disc([0.72, 6.0, -2.36], [0, 0, -1], 0.18, "hot", 10)
    parts.aerial(m, 0.3, 6.35, -1.0, 1.8)
    m.part = 1
    ball(m, [0, 4.55, 1.0], 0.55, "gun", 12)
    m.box([0, 4.45, 1.05], [2.1, 0.40, 0.62], "enamel", bottom=True, bevel=0.05)
    m.part = 2
    for x in (-0.82, 0.82):
        barrel(m, 4.42, 1.2, 3.7, 0.085, x=x)
        m.box([x, 4.42, 1.0], [0.42, 0.46, 1.1], "team", bottom=True, bevel=0.04)
    m.part = 0
    return m


def coil_crawler():
    """Soviet Union: a heavy hull with a tower of coils, and in front of it an arm that ends in a ball. Lightning leaves there."""
    m = Fine(1024, 104)
    running_gear(m, 1.62, 8.4, 6, 0.44, 0.76, 1.2, 0.42, 0.82)
    tank_hull(m, 2.08, 4.5, -4.4, 1.18, 1.80, "steel", 1.4, x=1.62)
    for _ in m.both("side"):
        with m.same("insulator"):
            for z in (-3.6, -2.5):
                m.lathe([1.65, 1.8, z], [(0.22, 0), (0.22, 0.12), (0.12, 0.16), (0.2, 0.28), (0.12, 0.4), (0.2, 0.52), (0.1, 0.64), (0.0, 0.8)], "pale", 10)
        with m.only(0, 1):
            m.hose([[1.65, 2.5, -2.5], [1.3, 2.9, -1.6], [0.8, 2.7, -0.9]], 0.05, "rubber", 6)
    m.part = 1
    m.lathe([0, 1.80, -0.4], [(1.75, 0), (1.75, 0.35), (1.35, 0.75), (1.05, 0.85)], ["steel", "steel", "gun"], 18, cap="gun")
    m.box([0, 2.2, -0.4], [3.56, 0.14, 0.5], "team", bottom=True, bevel=0.02)
    for n, radius in enumerate((0.98, 0.88, 0.78, 0.68)):
        m.place(0, 2.86 + n * 0.42, -0.4)
        torus(m, radius, 0.17, "copper" if n % 2 == 0 else "team", sides=20)
    m.place()
    m.lathe([0, 2.6, -0.4], [(0.52, 0), (0.42, 1.9), (0.2, 2.0)], "dark", 12)
    ball(m, [0, 4.72, -0.4], 0.42, "blue_glow", 14)
    m.part = 2
    m.tube([0, 2.35, 0.9], [0, 2.62, 3.4], 0.26, "steel", 12, thin=0.17)
    for n in range(4):
        z = 1.5 + n * 0.5
        m.place(0, 2.35 + (z - 0.9) * 0.108, z, 0, np.pi / 2)
        torus(m, 0.42 - n * 0.045, 0.10, "copper", sides=14, around=6)
    m.place()
    ball(m, [0, 2.68, 3.72], 0.40, "blue_glow", 14)
    m.part = 0
    return m


def small_turret(m, x, y, z, radius, guns, long, angle=0.0, tilt=0.0, name="small turret"):
    """A round turret that looks to a side. It does not turn."""
    with m.same(name):
        m.place(x, y, z, angle, 0)
        m.lathe([0, 0, 0], [(radius, 0), (radius, radius * 0.5), (radius * 0.72, radius * 0.85)], "steel", 12, cap="steel")
        m.place(x, y + radius * 0.5, z, angle, tilt)
        for gun in guns:
            m.tube([gun, 0, radius * 0.6], [gun, 0, long], 0.075, "gun", 8)
        m.place()


def colossus():
    """Soviet Union: a battleship on four tracks. A turret with three guns in front, a bridge like that of a ship, small turrets at the sides and flak at the stern."""
    m = Fine(1024, 105)
    for z in (5.0, -5.0):
        for side in (-1, 1):
            parts.tracks(m, side * 3.25, [z + d for d in (3.0, 1.5, 0, -1.5, -3.0)], 0.62, 1.35, front=(z + 4.0, 1.25), back=(z - 4.0, 1.2), ends=0.62, top=1.8)
    # The hull has the bow of a ship.
    m.slab([(1.2, 10.8), (3.6, 7.6), (4.1, 0), (3.7, -9.6), (-3.7, -9.6), (-4.1, 0), (-3.6, 7.6), (-1.2, 10.8)], 1.75, 3.2, "steel", "antiskid", inset=0.05, bevel=0.08, bottom=True)
    m.box([0, 1.4, 0], [4.8, 1.2, 17.5], "dark", bottom=True)
    for _ in m.both("belt"):
        for z in np.linspace(5.6, -8.4, 7):
            m.box([4.02, 2.35, z], [0.26, 1.15, 1.8], "steel", bottom=True, bevel=0.04)
        m.box([4.17, 2.85, -1.2], [0.10, 0.24, 15.2], "team", bottom=True, bevel=0.02)
        parts.handrail(m, [[3.75, 3.2, z] for z in (7.0, 3.5, 0, -3.5, -7, -9.2)], 0.8, 0.03)
        for z in (3.2, -4.8):
            small_turret(m, 3.0, 3.2, z, 0.95, (-0.18, 0.18), 2.6, np.pi / 2, name="side turret")
    # The bridge in steps, with a tower and two funnels.
    m.box([0, 4.1, -0.6], [4.4, 1.9, 5.4], "steel", bevel=0.08, taper=(0.92, 0.94))
    m.box([0, 5.7, -0.2], [3.3, 1.5, 3.5], "steel", bevel=0.07, taper=(0.92, 0.9))
    m.box([0, 6.15, 1.45], [2.9, 0.42, 0.14], "glass", bottom=True)
    m.box([0, 7.1, -0.4], [2.2, 1.3, 2.0], "steel", bevel=0.06, taper=(0.85, 0.85))
    m.box([0, 6.52, -0.2], [3.5, 0.16, 3.7], "team", bottom=True, bevel=0.03)
    m.lathe([0, 7.75, -0.4], [(0.42, 0), (0.36, 1.3), (0.62, 1.4), (0.62, 1.7), (0.1, 1.85)], "steel", 12)
    m.tube([-1.5, 9.35, -0.4], [1.5, 9.35, -0.4], 0.12, "gun", 8)
    parts.aerial(m, 0, 9.5, -0.4, 2.0)
    for z in (-3.0, -4.4):
        with m.same("funnel"):
            m.tube([0, 4.4, z], [0, 7.3, z - 0.5], 0.62, "shadow", 14, thin=0.52)
            m.tube([0, 6.5, z - 0.36], [0, 6.85, z - 0.42], 0.60, "team", 14, ends=False)
            m.disc([0, 7.31, z - 0.5], [0, 1, -0.17], 0.42, "black", 12)
    # Flak at the stern.
    for x in (-1.3, 1.3):
        small_turret(m, x, 3.2, -7.8, 1.0, (-0.36, -0.12, 0.12, 0.36), 3.2, np.pi, -0.75, "flak")
    for side in (-1, 1):
        parts.lamp(m, side * 1.7, 2.6, 9.95, 0.22)
        with m.only(0, 2), m.same("anchor"):
            m.tube([side * 2.4, 2.9, 9.2], [side * 2.4, 1.9, 9.4], 0.10, "gun", 6)
    m.part = 1
    # The main turret, at z 5.
    m.lathe([0, 3.2, 5.0], [(2.35, 0), (2.35, 0.3)], "gun", 20, cap="gun")
    m.slab([(1.3, 7.7), (2.35, 6.2), (2.45, 4.0), (1.6, 2.9), (-1.6, 2.9), (-2.45, 4.0), (-2.35, 6.2), (-1.3, 7.7)], 3.5, 5.0, "steel", "steel", inset=0.0, high=[(1.15, 7.0), (2.0, 6.0), (2.1, 4.1), (1.4, 3.1), (-1.4, 3.1), (-2.1, 4.1), (-2.0, 6.0), (-1.15, 7.0)], bevel=0.07)
    m.box([0, 5.05, 4.6], [3.0, 0.12, 1.5], "team", bevel=0.03)
    m.part = 2
    for x in (-0.82, 0, 0.82):
        barrel(m, 4.25, 7.0, 13.0, 0.17, x=x, paint="steel")
    m.part = 0
    return m


def magnet_crane():
    """Soviet Union: a tracked crane. A boom of girders, and in front of it a great round magnet with a red rim and copper under it."""
    m = Fine(1024, 106)
    running_gear(m, 1.65, 8.2, 6, 0.42, 0.78, 1.15, 0.42, 0.80)
    tank_hull(m, 2.1, 4.2, -4.3, 1.14, 1.62, "steel", 1.0, x=1.65)
    m.part = 1
    m.lathe([0, 1.62, -1.0], [(1.7, 0), (1.7, 0.22)], "gun", 18, cap="gun")
    m.box([0, 2.35, -2.3], [3.3, 1.1, 2.9], "steel", bottom=True, bevel=0.06)
    m.box([0, 2.45, -4.0], [3.5, 1.4, 0.9], "team", bottom=True, bevel=0.10)     # the counterweight
    m.box([0, 2.45, -4.47], [2.6, 0.7, 0.05], "hazard", bottom=True)
    # The cab on the left side.
    m.box([-1.15, 2.7, 0.1], [1.1, 1.7, 1.7], "team", bottom=True, bevel=0.06, taper=(0.92, 0.85))
    pane(m, [[-1.62, 2.65, 0.97], [-0.68, 2.65, 0.97], [-0.70, 3.40, 0.86], [-1.60, 3.40, 0.86]], out=0.02)
    # The boom: four long tubes with cross bars.
    foot, head = np.array([0.55, 2.4, -0.4]), np.array([0.55, 6.6, 5.0])
    along = (head - foot) / np.linalg.norm(head - foot)
    over = np.cross([1.0, 0, 0], along)
    for w in (-0.42, 0.42):
        for h in (-0.36, 0.36):
            m.tube(foot + [w, 0, 0] + over * h, head + [w * 0.5, 0, 0] + over * h * 0.5, 0.085, "pale", 6, thin=0.065)
    with m.only(0, 2):
        count = 9
        for n in range(count):
            t, u = n / count, (n + 1) / count
            s, r = 1 - t * 0.5, 1 - u * 0.5
            p, q = foot + (head - foot) * t, foot + (head - foot) * u
            for w in (-0.42, 0.42):
                m.tube(p + [w * s, 0, 0] - over * 0.36 * s, q + [w * r, 0, 0] + over * 0.36 * r, 0.04, "gun", 4, False, ends=False)
            m.tube(p + [-0.42 * s, 0, 0] + over * 0.36 * s, q + [0.42 * r, 0, 0] + over * 0.36 * r, 0.04, "gun", 4, False, ends=False)
    ram(m, [0.55, 2.7, 0.9], foot + (head - foot) * 0.42 - over * 0.3, 0.17)
    m.tube(head - [0.45, 0, 0], head + [0.45, 0, 0], 0.32, "gun", 12)
    with m.only(0, 2):
        m.tube([0.55, 2.9, -2.9], head + [0, 0.25, 0], 0.035, "gun", 4, False, ends=False)
    # The magnet hangs on three chains.
    top = 3.0
    with m.only(0, 2):
        for t in np.linspace(0, 2 * np.pi, 3, endpoint=False):
            m.tube(head - [0, 0.2, -0.1], [0.55 + 0.95 * np.sin(t), top + 0.55, 5.1 + 0.95 * np.cos(t)], 0.05, "gun", 5, ends=False)
    m.lathe([0.55, top - 0.15, 5.1], [(1.25, 0), (1.45, 0.12), (1.45, 0.48), (1.2, 0.62), (0.45, 0.72), (0.4, 0.95)], ["copper", "team", "team", "steel", "gun"], 22, cap="gun")
    m.disc([0.55, top - 0.16, 5.1], [0, -1, 0], 1.25, "copper", 20)
    m.part = 0
    return m


MODELS = {name.replace("_", "-"): (make, "units") for name, make in dict(chameleon=chameleon, refractor=refractor, strider=strider, coil_crawler=coil_crawler, colossus=colossus, magnet_crane=magnet_crane).items()}
