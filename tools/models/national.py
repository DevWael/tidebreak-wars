"""The buildings of the national weapons that the asset pack does not have."""
import numpy as np

from make_models import Model


def ring(sides, radius, start=0.0):
    return [(np.sin(a) * radius, np.cos(a) * radius) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False) + start]


def petals(m, x, y, z, count, profile, material, thick=0.35):
    """Tall leaves around a middle, as on the lotus tower beside the dam of Aswan. profile: (distance, height, half the width) from below."""
    for n in range(count):
        m.place(x, y, z, n * 2 * np.pi / count)
        for (r0, h0, w0), (r1, h1, w1) in zip(profile[:-1], profile[1:]):
            out = [[-w0, h0, r0], [w0, h0, r0], [w1, h1, r1], [-w1, h1, r1]]
            back = [[w0, h0, r0 - thick], [-w0, h0, r0 - thick], [-w1, h1, r1 - thick], [w1, h1, r1 - thick]]
            m.face(out, material)
            m.face(back, material)
            m.face([out[1], back[0], back[3], out[2]], material)
            m.face([back[1], out[0], out[3], back[2]], material)
    m.place()


def high_dam():
    """Four gates between piers of stone, a lake behind them, and a tower like a lotus flower. The gates are the part that moves up."""
    m = Model(1024, 3)
    m.box([0, 0.35, 0], [24, 0.7, 16], "stone", "concrete")
    # The lake behind the wall, held by banks of stone.
    m.box([-3.0, 2.9, -7.4], [18.0, 4.6, 1.2], "stone", "concrete", taper=(1, 0.7))
    m.box([-11.4, 2.9, -3.2], [1.2, 4.6, 8.0], "stone", "concrete", taper=(0.7, 1))
    m.face([[-10.9, 4.7, 1.2], [5.6, 4.7, 1.2], [5.6, 4.7, -7.0], [-10.9, 4.7, -7.0]], "water")
    bays = [-7.8, -2.6, 2.6, 7.8]
    for n in range(5):
        x = -10.4 + 5.2 * n
        # A pier with a round nose towards the water that comes out.
        m.box([x, 4.4, 0.6], [1.5, 7.4, 6.4], "concrete", taper=(1, 0.86))
        m.lathe([x, 0.7, 3.8], [(0.75, 0), (0.75, 5.0), (0.0, 6.6)], "concrete", 10)
        m.box([x, 8.45, 0.4], [1.9, 0.7, 5.6], "team")
        m.fine = 1
        m.box([x, 9.1, 2.6], [0.3, 0.6, 0.3], "lamp" if n in (0, 4) else "white_lamp")
        m.fine = 0
    for x in bays:
        # The sill, the slope that the water runs down, and the dark behind the gate.
        m.face([[x - 1.86, 0.7, 6.9], [x + 1.86, 0.7, 6.9], [x + 1.86, 2.0, 1.6], [x - 1.86, 2.0, 1.6]], "concrete")
        m.box([x, 3.4, -0.6], [3.8, 5.4, 0.5], "black", skip="xXzY")
        m.box([x, 7.0, 0.4], [3.8, 1.1, 3.2], "concrete", "asphalt")
    m.part = 1
    for x in bays:
        m.box([x, 3.8, 1.7], [3.6, 3.9, 0.35], "steel")
        m.box([x, 5.35, 1.9], [3.6, 0.7, 0.25], "team")
        for h in (2.6, 4.0):
            m.box([x, h, 1.95], [3.6, 0.3, 0.3], "dark")
    m.part = 0
    # The road over the dam and the crane that lifts the gates.
    m.box([0, 7.75, -0.5], [22.6, 0.35, 2.8], "concrete", "asphalt")
    m.fine = 1
    for z in (-1.85, 0.85):
        m.beam([-11.2, 8.5, z], [11.2, 8.5, z], 0.10, "steel")
        for x in np.linspace(-11.2, 11.2, 12):
            m.beam([x, 7.9, z], [x, 8.5, z], 0.08, "steel")
    m.fine = 0
    for x in (-5.4, -1.8):
        for z in (-2.2, 1.6):
            m.box([x, 9.6, z], [0.45, 3.6, 0.45], "yellow")
    m.box([-3.6, 11.5, -0.3], [4.6, 0.6, 4.8], "yellow", "hazard")
    m.box([-3.6, 12.15, -0.9], [1.9, 0.9, 1.9], "enamel", "grille")
    # The hall of the turbines beside the lake, with lines that carry the power away.
    m.box([8.7, 2.7, -2.6], [5.6, 4.0, 4.4], "enamel", "concrete", taper=(0.96, 0.96))
    m.box([11.42, 3.0, -2.6], [0.12, 1.3, 3.4], "window")
    m.box([8.7, 3.6, -4.82], [4.2, 1.1, 0.12], "window")
    # The tower: five petals that open at the top, on a round base with water around it.
    m.lathe([8.6, 0.7, -5.9], [(2.1, 0), (2.1, 0.5), (1.5, 0.9), (0.55, 1.2), (0.5, 12.2)], ["stone", "stone", "concrete", "concrete"], 14)
    petals(m, 8.6, 1.4, -5.9, 5, [(1.25, 0, 0.62), (0.95, 5.0, 0.5), (0.95, 10.0, 0.52), (1.5, 13.4, 0.72), (2.3, 15.6, 0.45), (2.75, 16.8, 0.05)], "enamel")
    m.lathe([8.6, 1.4, -5.9], [(1.35, 11.3), (1.45, 11.7), (1.35, 12.1)], "team", 14)
    m.fine = 1
    m.box([8.6, 14.3, -5.9], [0.5, 0.5, 0.5], "lamp")
    for x in (-9.6, -6.0):
        m.pipe([[x, 0.9, 7.2], [x + 2.4, 0.9, 7.2]], 0.35, "copper", 8)
    m.fine = 0
    # The basin in front, where the water calms down.
    m.box([0, 0.95, 7.7], [22.4, 0.5, 0.6], "stone", "concrete")
    m.face([[-10.6, 0.92, 7.4], [10.6, 0.92, 7.4], [10.6, 0.92, 5.9], [-10.6, 0.92, 5.9]], "water")
    return m


def octagon(radius):
    return ring(8, radius, np.pi / 8)


def dish(m, radius, deep, inside="enamel", outside="team", sides=18):
    """A bowl that looks up: its lowest point lies at 0."""
    steps = [(radius * t, deep * t * t) for t in (0.12, 0.4, 0.7, 1.0)]
    m.lathe([0, -0.25, 0], steps, outside, sides)
    # The inside is the same bowl, with its faces the other way round.
    for (r0, y0), (r1, y1) in zip(steps[:-1], steps[1:]):
        angles = np.linspace(0, 2 * np.pi, sides + 1)
        for a, b in zip(angles[:-1], angles[1:]):
            p = lambda t, r, y: [np.sin(t) * r, y, np.cos(t) * r]
            n = lambda t: [-np.sin(t) * 0.5, 0.85, -np.cos(t) * 0.5]
            m.face([p(b, r0, y0), p(a, r0, y0), p(a, r1, y1), p(b, r1, y1)], inside, [n(b), n(a), n(a), n(b)])
    m.face([[np.sin(t) * radius * 0.12, deep * 0.0144, np.cos(t) * radius * 0.12] for t in np.linspace(0, 2 * np.pi, 8, endpoint=False)], "dark")


def orbital_uplink():
    """A great dish that looks up at what waits in orbit, on a round house with a ring of light. The dish turns."""
    m = Model(1024, 4)
    m.slab(octagon(8.6), 0, 0.7, "concrete", "concrete", inset=0.02)
    m.lathe([0, 0.7, 0], [(5.4, 0), (5.2, 2.6), (4.6, 3.4), (3.0, 3.8)], ["enamel", "team", "enamel"], 20, cap="concrete")
    m.lathe([0, 0.7, 0], [(5.46, 1.1), (5.42, 1.7)], "blue_glow", 20)
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2 + np.pi / 4)
        m.box([0, 1.7, 5.6], [2.6, 2.2, 1.6], "concrete", "steel", taper=(0.8, 0.7))
        m.box([0, 1.6, 6.42], [1.3, 1.1, 0.1], "grille")
    m.place()
    # The turning part: a fork, and the dish between its arms.
    m.part = 1
    m.lathe([0, 4.4, 0], [(2.3, 0), (2.2, 0.8)], "dark", 16, cap="steel")
    for x in (-2.7, 2.7):
        m.box([x, 7.0, -0.4], [0.7, 5.2, 1.9], "enamel", "team", taper=(1, 0.55))
        m.tube([x - 0.55, 9.0, -0.4], [x + 0.55, 9.0, -0.4], 0.7, "steel", 12)
    m.box([0, 5.4, -0.6], [5.0, 0.8, 1.8], "enamel")
    m.place(0, 8.4, -0.1, 0, 0.62)
    dish(m, 6.3, 2.0)
    for a in (0.5, 2.6, 4.7):
        m.beam([np.sin(a) * 5.0, 1.3, np.cos(a) * 5.0], [0, 5.6, 0], 0.16, "steel")
    m.lathe([0, 5.2, 0], [(0.35, 0), (0.55, 0.5), (0.45, 1.1), (0, 1.3)], ["dark", "team", "red"], 10)
    m.lathe([0, 0.05, 0], [(0.5, 0), (0.3, 1.5), (0, 1.7)], ["steel", "blue_glow"], 10)
    m.place()
    m.part = 0
    # Two small dishes, tanks with coolant, and a mast.
    for x, z, a in ((-6.4, 5.6, -0.6), (6.4, 5.6, 0.5)):
        m.lathe([x, 0.7, z], [(0.5, 0), (0.35, 2.0)], "steel", 8)
        m.place(x, 2.8, z, a, 0.8)
        dish(m, 1.5, 0.5, sides=12)
        m.place()
    for x in (-6.9, -5.4):
        m.lathe([x, 0.7, -5.8], [(0.62, 0), (0.62, 2.8), (0.3, 3.3), (0, 3.35)], ["enamel", "team", "team"], 10)
    m.fine = 1
    m.tube([6.4, 0.7, -5.9], [6.4, 11.5, -5.9], 0.10, "steel", 6)
    for h in (4.0, 7.0, 10.0):
        m.beam([5.7, h, -5.9], [7.1, h, -5.9], 0.08, "steel")
    m.box([6.4, 11.7, -5.9], [0.26, 0.26, 0.26], "lamp")
    for x, z in ring(8, 7.9, np.pi / 8):
        m.box([x, 0.95, z], [0.3, 0.5, 0.3], "white_lamp")
    m.fine = 0
    m.box([5.6, 1.6, -5.2], [2.4, 1.8, 2.0], "enamel", "grille")
    return m


def thunder_gun():
    """A railgun as long as a ship, on a turntable of rails, with towers that store its charge. The gun turns."""
    m = Model(1024, 5)
    m.box([0, 0.35, 0], [18, 0.7, 22], "concrete", "concrete", taper=(0.98, 0.98))
    m.lathe([0, 0.7, 0], [(7.6, 0), (7.6, 0.5), (7.0, 0.55), (7.0, 0.15), (4.4, 0.15)], ["steel", "steel", "dark", "asphalt"], 28, smooth=False)
    m.lathe([0, 0.7, 0], [(4.4, 0.1), (4.2, 0.8)], "hazard", 24, cap="steel")
    m.part = 1
    m.lathe([0, 1.5, 0], [(5.6, 0), (5.4, 1.0), (4.8, 1.3)], ["enamel", "team"], 20, cap="enamel")
    for x in (-2.5, 2.5):
        m.box([x, 4.9, -0.6], [1.3, 4.6, 6.4], "enamel", "team", taper=(0.9, 0.5))
        m.box([x * 1.32, 4.2, -0.8], [0.35, 2.0, 3.4], "grille")
    # The gun lies on its cradle and looks up a little. Two rails with light between them.
    m.place(0, 6.6, -1.0, 0, -0.30)
    m.box([0, 0, -3.4], [2.6, 2.4, 5.6], "enamel", "team", bottom=True)
    m.box([0, 0, -6.6], [1.9, 1.7, 1.0], "copper", bottom=True)
    m.part = 2      # it kicks back
    for y in (-0.62, 0.62):
        m.box([0, y, 7.2], [1.1, 0.55, 16.0], "steel", "enamel", bottom=True, taper=(0.8, 1))
    m.box([0, 0, 7.0], [0.36, 0.72, 15.4], "blue_glow", skip="Yy")
    for z in (0.6, 3.4, 6.2, 9.0, 11.8, 14.4):
        m.box([0, 0, z], [1.7, 2.1, 0.55], "dark" if z < 14 else "team", bottom=True)
        m.fine = 1
        m.box([0, 1.15, z], [0.7, 0.35, 0.8], "copper")
        m.fine = 0
    m.part = 1
    m.place()
    m.box([0, 3.2, -4.2], [3.6, 1.6, 1.8], "enamel", "grille")
    m.fine = 1
    m.box([1.5, 4.0, 2.6], [0.9, 0.7, 0.4], "window")
    m.fine = 0
    m.part = 0
    # Towers that store the charge: copper coils with a cap of light.
    for x, z in ((-7.4, -9.2), (-3.9, -9.6), (3.9, -9.6), (7.4, -9.2)):
        m.lathe([x, 0.7, z], [(1.15, 0), (1.15, 0.6), (0.8, 0.7), (0.8, 4.4), (1.2, 4.6), (1.0, 5.2)], ["concrete", "concrete", "copper", "dark", "team"], 14, cap="steel")
        m.lathe([x, 5.9, z], [(0.35, 0), (0.55, 0.45), (0.3, 0.9), (0, 0.95)], "blue_glow", 10)
    m.fine = 1
    for x0, x1 in ((-7.4, -3.9), (3.9, 7.4)):
        m.pipe([[x0, 1.2, -8.2], [x1, 1.2, -8.4]], 0.16, "copper", 6)
    m.pipe([[-3.9, 1.1, -8.4], [-2.2, 1.1, -7.2]], 0.22, "copper", 6)
    m.pipe([[3.9, 1.1, -8.4], [2.2, 1.1, -7.2]], 0.22, "copper", 6)
    m.fine = 0
    # The bunker of the crew, and shells in a rack.
    m.box([-6.9, 1.9, 8.6], [3.6, 2.4, 3.6], "concrete", "team", taper=(0.9, 0.9))
    m.box([-5.15, 2.2, 8.6], [0.12, 0.5, 2.2], "window")
    for n in range(4):
        m.tube([5.4 + n * 0.8, 1.2, 7.4], [5.4 + n * 0.8, 1.2, 9.8], 0.32, "copper", 8)
    m.box([6.6, 0.95, 8.6], [3.8, 0.3, 2.9], "hazard")
    return m


def wing(m, root, tip, chord0, chord1, sweep, thick, y, material, rise=0.0):
    """Half a wing on each side. root and tip: distance from the middle; sweep: how far its tip lies back. The nose looks along +z."""
    for side in (1, -1):
        p = lambda x, z, h: [side * x, y + h + (rise * (x - root) / (tip - root)), z]
        a, b = (root, chord0 / 2), (tip, -sweep + chord1 / 2)
        c, d = (tip, -sweep - chord1 / 2), (root, -chord0 / 2)
        up = [p(*a, thick / 2), p(*b, thick / 5), p(*c, thick / 5), p(*d, thick / 2)]
        low = [p(*a, -thick / 2), p(*b, -thick / 5), p(*c, -thick / 5), p(*d, -thick / 2)]
        m.face(up if side > 0 else up[::-1], material)
        m.face(low[::-1] if side > 0 else low, material)
        for n in range(3):
            q = [low[n], low[n + 1], up[n + 1], up[n]]
            m.face(q if side > 0 else q[::-1], material)


def bomber():
    """Four pairs of propellers, wings swept back, and a belly for one bomb. The propellers are the part that spins."""
    m = Model(1024, 7)
    m.place(0, 0, 0, 0, np.pi / 2)
    m.lathe([0, 0, 0], [(0.15, -23), (0.9, -19), (1.75, -9), (1.9, 0), (1.9, 13), (1.6, 17.5), (0.95, 20.4), (0, 21.6)], ["enamel", "enamel", "enamel", "enamel", "enamel", "window", "enamel"], 16)
    m.place()
    wing(m, 1.2, 25, 7.2, 2.8, 12.5, 0.9, 0.5, "enamel", 0.8)
    wing(m, 0.4, 8.2, 3.8, 1.8, 3.6, 0.4, 1.1, "team")
    for part in m.faces[-10:]:
        part["points"] = part["points"] + [0, 0, -19.0]
    m.face([[0.16, 1.2, -15.5], [0.16, 1.2, -21.5], [0.16, 7.6, -23.0], [0.16, 7.6, -20.4]], "team")
    m.face([[-0.16, 1.2, -21.5], [-0.16, 1.2, -15.5], [-0.16, 7.6, -20.4], [-0.16, 7.6, -23.0]], "team")
    for x, z in ((8.0, 0.8), (-8.0, 0.8), (15.5, -3.2), (-15.5, -3.2)):
        m.tube([x, 0.6, z - 2.5], [x, 0.6, z + 3.2], 0.85, "steel", 12)
    # Under its belly: the bay for the bomb.
    m.box([0, -1.7, 2.0], [2.6, 0.7, 11.0], "steel", bottom=True)
    return m


def great_bomb():
    m = Model(512, 8)
    m.lathe([0, 0, 0], [(0, -4.2), (0.9, -3.4), (1.25, -1.8), (1.25, 1.6), (0.75, 3.2), (0.5, 4.0)], ["red", "missile", "missile", "missile", "dark"], 16, cap="dark")
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2)
        for flip in (1, -1):
            fin = [[flip * 0.05, 2.4, 0.7], [flip * 0.05, 2.9, 1.9], [flip * 0.05, 4.3, 1.9], [flip * 0.05, 4.2, 0.5]]
            m.face(fin if flip < 0 else fin[::-1], "steel")
    return m


def monsoon_tower():
    """A tall mast of rings that calls the clouds, on legs like the roots of a mangrove. The rings turn."""
    m = Model(1024, 10)
    m.slab(octagon(8.6), 0, 0.6, "concrete", "stone", inset=0.02)
    for n in range(6):
        t = n * np.pi / 3
        out = np.array([np.sin(t), 0, np.cos(t)])
        m.pipe([out * 7.2 + [0, 0.5, 0], out * 5.6 + [0, 3.6, 0], out * 2.4 + [0, 6.4, 0]], 0.42, "enamel", 8)
        m.lathe(out * 7.2 + [0, 0.6, 0], [(0.95, 0), (0.7, 0.7)], "team", 8, cap="steel")
    m.lathe([0, 5.6, 0], [(1.2, 0), (2.7, 0.9), (2.7, 1.7), (1.3, 2.5)], ["enamel", "team", "enamel"], 16)
    m.lathe([0, 0.6, 0], [(1.9, 0), (1.6, 2.4), (1.0, 5.2)], ["enamel", "steel"], 14)
    m.lathe([0, 8.0, 0], [(1.0, 0), (0.55, 10.5), (0.2, 13.4)], ["enamel", "steel"], 12)
    for h in (9.6, 11.0, 12.4):
        m.lathe([0, h, 0], [(0.98, 0), (1.1, 0.25), (0.98, 0.5)], "copper", 12)
    m.part = 3
    for h, r in ((10.6, 4.3), (13.6, 3.4), (16.4, 2.5)):
        for a, b in zip(ring(18, r), ring(18, r)[1:] + ring(18, r)[:1]):
            m.beam([a[0], h, a[1]], [b[0], h, b[1]], 0.42, "copper" if h != 13.6 else "team")
        for n in range(3):
            t = n * 2 * np.pi / 3 + h
            m.beam([0.5 * np.sin(t), h, 0.5 * np.cos(t)], [np.sin(t) * r, h, np.cos(t) * r], 0.2, "steel")
            m.lathe([np.sin(t) * r, h - 0.45, np.cos(t) * r], [(0.2, 0), (0.42, 0.45), (0.2, 0.9), (0, 0.95)], "blue_glow", 8)
    m.part = 0
    m.lathe([0, 21.2, 0], [(0.25, 0), (0.75, 0.7), (0.75, 1.0), (0.2, 1.7), (0, 1.75)], "blue_glow", 12)
    for t in (0.5, 2.6, 4.7):
        x, z = np.sin(t) * 5.6, np.cos(t) * 5.6
        m.lathe([x, 0.6, z], [(0.9, 0), (0.9, 2.2), (0.4, 2.8), (0, 2.85)], ["enamel", "team", "team"], 10)
    m.box([4.6, 1.6, 4.9], [3.2, 2.0, 2.4], "enamel", "grille", taper=(0.94, 0.94))
    m.box([4.6, 1.9, 6.12], [2.2, 0.6, 0.1], "window")
    m.fine = 1
    for x, z in ring(8, 7.9, np.pi / 8):
        m.box([x, 0.85, z], [0.28, 0.5, 0.28], "white_lamp")
    m.fine = 0
    return m


def dragon_battery():
    """Four racks of rocket tubes on one plate, and a gate-like tower in the middle that aims them."""
    m = Model(1024, 11)
    m.box([0, 0.35, 0], [18, 0.7, 18], "concrete", "asphalt", taper=(0.98, 0.98))
    for x in (-8.3, 8.3):
        m.box([x, 1.2, 0], [0.9, 1.2, 16.6], "stone", "concrete")
    for n in range(4):
        x = (n - 1.5) * 3.6
        m.box([x, 1.2, 1.6], [2.7, 1.0, 6.4], "enamel", "steel")
        m.box([x, 2.6, -0.6], [0.6, 2.4, 1.6], "steel")
        # A rack of twenty tubes that looks up.
        m.place(x, 3.9, 1.4, 0, -0.72)
        m.box([0, 0, 0], [2.9, 2.5, 6.6], "enamel", "team", bottom=True)
        m.box([0, 0, 3.33], [2.7, 2.3, 0.08], "red", bottom=True)
        for i in range(5):
            for j in range(4):
                c = np.array([(i - 2) * 0.52, (j - 1.5) * 0.52, 3.40])
                m.face([c + [np.cos(t) * 0.21, np.sin(t) * 0.21, 0] for t in np.linspace(0, 2 * np.pi, 8, endpoint=False)], "black")
        m.box([0, 0, -3.35], [2.6, 2.2, 0.14], "grille", bottom=True)
        m.place()
    # A gate as they stand over Chinese streets: four pillars, three roofs of tiles, the middle one higher. The battery is aimed from
    # the house behind it.
    for x, high in ((-6.2, 6.0), (-2.5, 8.2), (2.5, 8.2), (6.2, 6.0)):
        m.lathe([x, 0.7, -5.6], [(0.62, 0), (0.62, 0.5), (0.40, 0.7), (0.38, high)], ["stone", "stone", "red"], 10)
    for x, y, wide in ((-4.35, 5.2, 4.4), (4.35, 5.2, 4.4), (0, 7.3, 5.6)):
        m.box([x, y, -5.6], [wide - 0.6, 0.9, 0.34], "team", bottom=True)
        m.box([x, y - 1.0, -5.6], [wide - 0.6, 0.35, 0.30], "red", bottom=True)
        # Brackets under the eaves, then the roof: steep, with a ridge and corners that turn up.
        m.box([x, y + 0.72, -5.6], [wide * 0.86, 0.5, 0.9], "copper", bottom=True, taper=(1.1, 1.5))
        m.box([x, y + 1.42, -5.6], [wide + 0.9, 0.9, 2.5], "tiles", bottom=True, taper=(0.80, 0.12))
        m.box([x, y + 1.98, -5.6], [wide * 0.80, 0.30, 0.34], "tiles")
        for side in (-1, 1):
            m.box([x + side * wide * 0.40, y + 2.15, -5.6], [0.30, 0.62, 0.36], "tiles")
            for front in (-1, 1):
                m.beam([x + side * (wide * 0.5 + 0.2), y + 1.0, -5.6 + front * 1.05], [x + side * (wide * 0.5 + 0.75), y + 1.5, -5.6 + front * 1.4], 0.2, "tiles")
    m.box([0, 2.6, -7.6], [6.4, 3.8, 1.8], "enamel", "steel")
    m.box([0, 3.6, -6.66], [4.6, 0.8, 0.1], "window")
    for x in (-6.4, 6.4):
        for y in (1.1, 1.85):
            m.tube([x - 1.3, y, -7.2], [x + 1.3, y, -7.2], 0.34, "copper", 8)
        m.tube([x - 1.3, 1.1, -6.4], [x + 1.3, 1.1, -6.4], 0.34, "copper", 8)
    m.fine = 1
    for x in (-7.4, 7.4):
        for z in (-3.5, 7.6):
            m.tube([x, 0.7, z], [x, 2.6, z], 0.07, "steel", 6)
            m.lathe([x, 2.5, z], [(0.18, 0), (0.36, 0.3), (0.18, 0.62), (0, 0.65)], "light", 8)
    m.fine = 0
    m.box([0, 0.78, 7.6], [13.6, 0.14, 1.3], "hazard")
    return m


def ash_mast():
    """A great fan that lies on a tower of dark volcanic stone and throws ash into the sky. The fan turns."""
    m = Model(1024, 12)
    m.slab(octagon(8.6), 0, 0.6, "basalt", "concrete", inset=0.02)
    m.box([0, 4.4, 0], [8.0, 7.6, 8.0], "basalt", taper=(0.80, 0.80))
    for n in range(4):
        m.place(0, 0, 0, n * np.pi / 2)
        # Tall slots that catch the wind, and beams that stick out of the wall.
        for x in (-1.9, 0, 1.9):
            m.box([x, 5.0, 3.62], [0.9, 4.0, 0.3], "black", taper=(1, 1))
        for x in (-2.9, -0.95, 0.95, 2.9):
            m.box([x, 7.5, 3.6], [0.22, 0.22, 1.2], "dark", bottom=True)
        m.box([0, 1.6, 4.3], [2.2, 2.0, 0.7], "enamel", "team")
        m.box([3.7, 4.2, 3.7], [1.0, 7.2, 1.0], "basalt", taper=(0.7, 0.7))
        m.box([3.2, 8.3, 3.2], [0.9, 1.3, 0.9], "team", taper=(0.3, 0.3))
    m.place()
    m.lathe([0, 8.2, 0], [(3.3, 0), (4.5, 0.6), (4.9, 1.7), (4.6, 1.8), (4.2, 0.9)], ["enamel", "team", "steel", "dark"], 24)
    m.lathe([0, 8.2, 0], [(4.2, 0.75), (0.5, 0.75)], "black", 24)
    m.part = 3
    m.lathe([0, 8.9, 0], [(0.9, 0), (0.9, 0.7), (0, 1.3)], ["steel", "team"], 12)
    for n in range(7):
        m.place(0, 9.35, 0, n * 2 * np.pi / 7)
        blade = [[-0.45, -0.28, 0.7], [0.45, 0.28, 0.7], [0.95, 0.42, 4.05], [-0.95, -0.42, 4.05]]
        m.face(blade, "steel")
        m.face(blade[::-1], "steel")
    m.place()
    m.part = 0
    for t in (0, 2.09, 4.19):
        m.beam([np.sin(t) * 4.6, 9.9, np.cos(t) * 4.6], [0, 13.4, 0], 0.22, "steel")
    m.lathe([0, 13.0, 0], [(0.5, 0), (0.7, 0.4), (0.25, 1.0), (0.12, 4.6), (0, 4.7)], ["enamel", "team", "steel", "steel"], 10)
    m.box([0, 17.8, 0], [0.3, 0.3, 0.3], "lamp")
    for x, z in ((-6.2, 5.4), (6.2, 5.4), (-6.2, -5.4)):
        m.lathe([x, 0.6, z], [(1.05, 0), (1.05, 1.9), (0.5, 2.6), (0, 2.7)], ["enamel", "enamel", "team"], 12)
    m.box([6.0, 1.5, -5.4], [2.8, 1.8, 2.6], "enamel", "grille")
    return m


MODELS = {"high-dam": (high_dam, "buildings"), "orbital-uplink": (orbital_uplink, "buildings"), "thunder-gun": (thunder_gun, "buildings"), "monsoon-tower": (monsoon_tower, "buildings"), "dragon-battery": (dragon_battery, "buildings"), "ash-mast": (ash_mast, "buildings"),
          "bomber": (bomber, "powers"), "great-bomb": (great_bomb, "powers")}
