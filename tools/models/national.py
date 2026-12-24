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


MODELS = {"high-dam": (high_dam, "buildings")}
