"""The bomber of the Tsar Bomb, and its bomb. The buildings of the national weapons are in tools/blender/models."""
import numpy as np

from make_models import Model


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


MODELS = {"bomber": (bomber, "powers"), "great-bomb": (great_bomb, "powers")}
