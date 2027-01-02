#!/usr/bin/env python3
"""
Builds what stands in Crane Harbour, into game/assets/scenery: stacks of boxes, the pieces of a fort made of them, the great crane, sheds and tanks.
All of it is invented: no names, no signs of a company, no flags.

    /opt/blender/bin/python tools/models/port.py [port-low-a box-wall ...] [--quick]

Metres, y up, front at +z. The words for shapes and the baking are those of tea.py. A box is 12 m long, 3 m wide and 3.25 m high, so that two of them end
at 6.5 m: there the game puts soldiers who climb a wall.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import tea  # noqa: E402  first: it brings Blender and the paths with it
import numpy as np  # noqa: E402
from tea import MODELS, PAINTS, build, colour, mix, model, noise, plain, step, write_import_settings  # noqa: E402

MODELS.clear()
HIGH = 3.25
CANS = {"rust": "#9a4630", "ochre": "#b5802f", "teal": "#2f6a6c", "slate": "#54677c", "bone": "#c4beab", "moss": "#5f7343", "wine": "#6d2f33", "sky": "#6f93a3"}
ONES = lambda p, c: np.ones((len(p), 3)) * colour(c)


def worn(c, p, n, much=1.0):
    """Rust that runs down from edges, dust on what looks up."""
    c = c * (1 + 0.07 * noise(p, 1.4, 3) + 0.04 * noise(p, 0.2, 4, 1))[:, None]
    run = noise(p * np.array([1, 0.14, 1]), 0.42, 25)
    c = mix(c, colour("#6a3a22"), much * 0.62 * step(0.24, 0.62, run) * step(0.7, 0.2, np.abs(n[:, 1])))
    c = mix(c, colour("#8f8a7c"), 0.30 * step(0.6, 1, n[:, 1]))
    return mix(c, colour("#6a3a22"), much * 0.55 * step(0.34, 0.66, noise(p, 0.9, 26)) * step(0.6, 1, n[:, 1]))


def can(name, tone):
    def f(p, n, q):
        """q: the place in its own box, x along it, its middle at 0 and its foot at y = 0."""
        side, end, up = np.abs(n[:, 2]) > 0.6, np.abs(n[:, 0]) > 0.6, np.abs(n[:, 1]) > 0.6
        long = np.where(end, q[:, 2], q[:, 0])
        y = q[:, 1]
        c = ONES(p, tone)
        rib = np.cos(long * 2 * np.pi / (0.46 if True else 1))
        c = c * (1 + np.where(up, 0.10 * np.cos(q[:, 0] * 2 * np.pi / 0.6), 0.17 * rib))[:, None]
        half = np.where(end, 1.5, np.abs(q[:, 0]).max() if len(q) else 6)
        frame = np.where(up, np.minimum(np.abs(q[:, 0]).max() - np.abs(q[:, 0]), 1.5 - np.abs(q[:, 2])), np.minimum(half - np.abs(long), np.minimum(y, HIGH - y)))
        c = mix(c, colour(tone) * 0.62, 0.9 * step(0.20, 0.13, frame))
        doors = end & (n[:, 0] > 0)                                # two doors with four bars
        bars = np.minimum(np.abs(np.abs(q[:, 2]) - 0.35), np.abs(np.abs(q[:, 2]) - 1.05))
        c = np.where(doors[:, None], mix(mix(ONES(p, tone) * 0.94, colour("#c9c9c4"), step(0.07, 0.04, bars)), colour("#1c1a18"), step(0.05, 0.02, np.abs(q[:, 2]))), c)
        band = side & (y > 1.05) & (y < 1.95) & (np.abs(q[:, 0] + 2.4) < 1.9)           # a field of another tone, where others have a name
        c = np.where(band[:, None], mix(c, colour("#d8d2bf"), np.full(len(p), 0.42)), c)
        return worn(c, p, n), 0.62, 0.15, 0.0
    PAINTS[name] = f


for name, tone in CANS.items():
    can(name, tone)
plain("crane", "#d08a24", 0.5, 0.2, 0, 0.10, 1.2)
plain("dark", "#2b2c2d", 0.8, 0.1)
plain("roof", "#7d868a", 0.6, 0.3, 0, 0.10, 1.0)
plain("lampglow", "#ffe2a8", 0.3, 0.0, 0.8)
plain("sand", "#b0a078", 0.95)
plain("concrete", "#9d9a8e", 0.95, 0, 0, 0.12, 0.8)
plain("white", "#d9d6ca", 0.7, 0, 0, 0.08, 1.0)
plain("glass", "#31434c", 0.12, 0.3)
plain("rope", "#383431", 0.8)


def paint(name, rough=0.7, metal=0.0):
    def keep(f):
        PAINTS[name] = lambda p, n, q: (f(p, n, q), rough, metal, 0.0)
        return f
    return keep


@paint("girder", 0.5, 0.2)
def _(p, n, q):
    """Painted steel: joints with bolts, black and yellow where somebody could bump against it."""
    c = ONES(p, "#d08a24")
    c = mix(c, colour("#8c5a18"), 0.5 * step(0.10, 0.04, np.abs(((p[:, 1] + p[:, 0]) / 2.0) % 1 - 0.5) * 2.0 - 0.9))
    low = (p[:, 1] < 2.6) & (np.abs(n[:, 1]) < 0.6)
    bands = ((p[:, 1] + p[:, 2] * 0.0) % 1.3) < 0.65
    c = np.where((low & bands)[:, None], ONES(p, "#26251f"), c)
    return worn(c, p, n, 0.8)


@paint("plates", 0.8, 0.1)
def _(p, n, q):
    """Grey plates welded onto the edge, as cover."""
    c = ONES(p, "#6f7470")
    a = np.where(np.abs(n[:, 0]) > 0.6, p[:, 2], p[:, 0])
    c = c * (0.90 + 0.16 * (np.sin(np.floor(a / 1.35) * 12.9) > 0))[:, None]
    c = mix(c, colour("#2a2b2a"), 0.8 * step(0.06, 0.03, np.abs(a / 1.35 % 1 - 0.5) * 1.35 - 0.62 + 0.06))
    return worn(c, p, n)


@paint("sheet", 0.6, 0.2)
def _(p, n, q):
    """The wall of a shed: ribbed iron over a foot of concrete, in a faded green-blue."""
    a = np.where(np.abs(n[:, 0]) > 0.6, p[:, 2], p[:, 0])
    c = ONES(p, "#6e8a8c") * (1 + 0.13 * np.cos(a * 2 * np.pi / 0.55))[:, None]
    c = np.where((p[:, 1] < 1.2)[:, None], ONES(p, "#8e8b80"), c)
    return worn(c, p, n)


@paint("shedroof", 0.65, 0.2)
def _(p, n, q):
    c = ONES(p, "#8b8d88") * (1 + 0.10 * np.cos(p[:, 0] * 2 * np.pi / 0.7))[:, None]
    light = (np.abs(p[:, 0] % 6 - 3) < 0.8) & (np.abs(np.abs(p[:, 2]) - 3.6) < 1.7)
    c = np.where(light[:, None], ONES(p, "#c3cfc8"), c)
    return worn(c, p, n, 1.3)


@paint("tankwall", 0.6, 0.1)
def _(p, n, q):
    c = ONES(p, "#cfcabb")
    c = mix(c, colour("#a9a493"), 0.5 * step(0.07, 0.03, np.abs(p[:, 1] % 2.2 - 1.1) - 0.0))
    c = np.where(((p[:, 1] > 6.6) & (p[:, 1] < 7.7))[:, None], ONES(p, "#a2472f"), c)
    return worn(c, p, n)


@paint("windowed", 0.6, 0.1)
def _(p, n, q):
    """A box in which somebody lives: windows and a door cut into it."""
    c = ONES(p, "#647a4c") * (1 + 0.12 * np.cos(np.where(np.abs(n[:, 0]) > .6, p[:, 2], p[:, 0]) * 2 * np.pi / 0.46))[:, None]
    wall = np.abs(n[:, 1]) < 0.5
    y = p[:, 1] % HIGH
    a = np.where(np.abs(n[:, 0]) > 0.6, p[:, 2], p[:, 0])
    k = a / 2.4 - np.round(a / 2.4)
    win = wall & (np.abs(k) < 0.24) & (y > 1.25) & (y < 2.45)
    rim = wall & (np.abs(k) < 0.30) & (y > 1.1) & (y < 2.6)
    c = np.where(rim[:, None], ONES(p, "#cfc9b6"), c)
    c = np.where(win[:, None], ONES(p, "#26343b"), c)
    c = mix(c, colour("#33402a"), 0.8 * step(0.16, 0.10, np.minimum(y, HIGH - y)))
    return worn(c, p, n, 0.7)


def box(m, name, x, y, z, long=12.0, turn=0.0, tip=0.0, roll=0.0, l="12", without="b"):
    with m.at(x, y, z, turn, tip, roll):
        m.box(-long / 2, long / 2, 0, HIGH, -1.5, 1.5, name, l, without)


def stack(m, rows, seed):
    """rows: for each of the two rows the tones from below to above."""
    dice = np.random.default_rng(seed)
    top = max(len(r) for r in rows)
    for r, row in enumerate(rows):
        z = -1.5 if r == 0 else 1.5
        for k, tone in enumerate(row):
            hidden = "b"
            if k + 1 < len(row):
                hidden += "t"
            if len(rows[1 - r]) > k:
                hidden += "f" if r == 0 else "k"
            short = dice.random() < 0.3 and k > 0
            dx = dice.uniform(-0.10, 0.10)
            if short:                                               # two short ones in the place of a long one
                other = str(dice.choice(list(CANS)))
                box(m, tone, -3.02, k * HIGH, z, 5.92, without=hidden), box(m, other, 3.02, k * HIGH, z, 5.92, without=hidden)
            else:
                box(m, tone, dx, k * HIGH, z, 11.9, turn=180 if dice.random() < 0.5 else 0, without="b" + ("t" if k + 1 < len(row) else ""))


@model("port-low-a", 512)
def _(m):
    stack(m, [["rust", "slate"], ["teal", "rust"]], 1)


@model("port-low-b", 512)
def _(m):
    stack(m, [["moss", "teal"], ["bone", "ochre"]], 2)


@model("port-mid-a", 512)
def _(m):
    stack(m, [["slate", "rust", "ochre"], ["wine", "bone", "ochre"]], 3)


@model("port-mid-b", 512)
def _(m):
    stack(m, [["teal", "bone", "slate"], ["rust", "moss", "sky"]], 4)


@model("port-high-a", 1024)
def _(m):
    stack(m, [["bone", "teal", "rust", "wine"], ["slate", "ochre", "moss", "rust"]], 5)


@model("port-high-b", 1024)
def _(m):
    stack(m, [["rust", "slate", "teal", "bone"], ["ochre", "wine", "sky"]], 9)


# ---------------------------------------------------------------- the fort of boxes

def cover(m, line, y=6.5, high=0.95, thick=0.22, l="12"):
    """Plates with gaps to shoot through along a line of (x, z), the outside on the right of the way."""
    for (x0, z0), (x1, z1) in zip(line, line[1:]):
        far = np.hypot(x1 - x0, z1 - z0)
        n = max(1, int(round(far / 2.0)))
        for k in range(n):
            t = (k + 0.5) / n
            with m.at(x0 + (x1 - x0) * t, y, z0 + (z1 - z0) * t, np.degrees(np.arctan2(-(z1 - z0), x1 - x0))):
                w = far / n / 2 - 0.26
                m.box(-w, w, 0, high + 0.12 * ((k * 7) % 3), -thick, thick, "plates", l)


@model("box-wall", 1024)
def _(m):
    for z, a, b in ((1.5, "rust", "teal"), (-1.5, "slate", "ochre")):
        box(m, a, 0, 0, z, 7.96, without="bt"), box(m, b, 0, HIGH, z, 7.96)
    cover(m, [(-4, 2.7), (4, 2.7)])
    for k in range(4):
        m.box(-3.6 + 1.9 * k, -2.0 + 1.9 * k, 6.5, 6.95, 1.95, 2.45, "sand", "1", taper=(0.12, 0.1))


@model("box-tower", 1024)
def _(m):
    tones = [["teal", "rust"], ["bone", "moss"], ["wine", "slate"], ["ochre", "teal"]]
    for k in range(4):
        box(m, tones[k][0], 0, 0, -4.5 + 3 * k, 11.96, without="bt"), box(m, tones[k][1], 0, HIGH, -4.5 + 3 * k, 11.96)
    cover(m, [(-5.7, 5.7), (5.7, 5.7), (5.7, -5.7)]), cover(m, [(-5.7, -5.7), (-5.7, 5.7)])
    m.box(-0.3, 0.3, 6.5, 12.6, -0.3, 0.3, "crane", "12", "b")
    m.box(-1.5, 1.5, 12.3, 12.8, -0.35, 0.35, "dark")
    for x in (-1.05, 0, 1.05):
        m.box(x - 0.35, x + 0.35, 11.7, 12.35, 0.3, 0.55, "lampglow", "12")


@model("box-gate", 1024)
def _(m):
    for s in (-1, 1):
        for k, tone in enumerate(("slate", "rust", "teal") if s < 0 else ("moss", "bone", "rust")):
            for z in (-4.5, -1.5, 1.5, 4.5):
                with m.at(8 * s, k * HIGH, z):
                    m.box(-2.98, 2.98, 0, HIGH, -1.5, 1.5, tone if (k + int(z)) % 2 else "ochre", "12", "b" + ("t" if k < 2 else ""))
    for z, tone in ((-1.5, "ochre"), (1.5, "ochre")):
        with m.at(0, 3 * HIGH, z):
            m.box(-9, 9, 0, HIGH, -1.5, 1.5, tone, "12", "")
    cover(m, [(-9, 2.8), (9, 2.8)], 4 * HIGH)
    for s in (-1, 1):
        m.box(5.2 * s - 0.25, 5.2 * s + 0.25, 0, 3 * HIGH, 5.9, 6.2, "crane")
        m.box(4.4 * s - 0.5, 4.4 * s + 0.5, 3 * HIGH - 0.8, 3 * HIGH - 0.1, 2.6, 3.2, "lampglow")


@model("box-breach", 1024)
def _(m):
    for s in (-1, 1):
        box(m, "rust" if s < 0 else "slate", 7.2 * s, -0.3, 0.9 * s, 3.4, 20 * s, 8, 14 * s)
        box(m, "ochre" if s < 0 else "teal", 6.9 * s, 1.9, -0.7 * s, 2.6, -35 * s, 20, -28 * s)
        m.box(6.0 * s - 0.5, 6.0 * s + 0.5, 0, 0.7, 1.8, 2.8, "dark", taper=(0.2, 0.2))


@model("box-barracks", 512)
def _(m):
    for k in range(2):
        m.box(-5.95, 5.95, k * HIGH, (k + 1) * HIGH, -2.95, 2.95, "windowed", "12", "b" + ("t" if k == 0 else ""))
    cover(m, [(-5.8, 2.8), (5.8, 2.8)], high=0.7)
    m.box(-0.8, 0.8, 0, 2.5, 2.9, 3.1, "dark", "1")
    m.box(1.0, 1.6, 3.25, 3.4, 3.0, 4.4, "plates", "1", ""), m.box(3.6, 5.0, 6.5, 7.4, -2.0, -0.6, "roof", "1")


@model("box-citadel", 1024)
def _(m):
    """A control tower that grows out of a block of boxes: the landmark of the harbour."""
    tones = ["slate", "rust", "teal", "bone", "ochre", "wine"]
    for k in range(6):
        for s in (-1, 1):
            for y in range(2):
                box(m, tones[(k + y * 2 + (s > 0)) % 6], 6 * s, y * HIGH, -7.5 + 3 * k, 11.94, without="b" + ("t" if y == 0 else ""))
    cover(m, [(-11.7, 8.7), (11.7, 8.7), (11.7, -8.7)]), cover(m, [(11.7, -8.7), (-11.7, -8.7), (-11.7, 8.7)])
    m.box(-4.6, 4.6, 6.5, 9.75, -4.6, 4.6, "windowed", "12", "b")
    m.box(-2.6, 2.6, 9.75, 21, -2.6, 2.6, "white", "12", "b", taper=(0.35, 0.35))
    for s in (-1, 1):
        for t in (-1, 1):
            m.pipe([(3.9 * s, 9.75, 3.9 * t), (2.5 * s, 20.6, 2.5 * t)], 0.28, "crane", "12", 4)
    m.turned([(2.4, 20.6), (4.9, 22.2), (4.9, 22.7)], 8, "white", "12", 22.5, False), m.turned([(4.75, 22.7), (5.3, 25.4)], 8, "glass", "12", 22.5, False)
    m.turned([(5.6, 25.4), (5.6, 26.0), (1.0, 26.9)], 8, "roof", "12", 22.5, False), m.disc(5.6, 25.4, 8, "dark", "1", 22.5)
    m.disc(1.0, 26.9, 8, "roof", "1", 22.5)
    m.turned([(4.95, 22.55), (4.95, 22.85)], 8, "lampglow", "12", 22.5, False)
    m.pipe([(0, 26.8, 0), (0, 32.5, 0)], 0.12, "dark", "12", 4), m.pipe([(1.3, 26.8, 0.4), (1.3, 30, 0.4)], 0.09, "dark", "1", 4)
    m.lump((0, 32.6, 0), 0.25, "lampglow", "12", 6, 4)
    with m.at(-1.8, 27.1, -0.8, 30, -35):
        m.turned([(0.1, 0), (0.9, 0.22), (1.3, 0.6)], 10, "white", "1")


# ---------------------------------------------------------------- the crane: x along it, over the water. Its line lies at y = 0

UNDER, TOP = 21.0, 23.6                     # the girders


def bar(m, a, b, w=0.5, name="girder", l="12"):
    m.pipe([a, b], w * 0.72, name, l, 4)


@model("port-crane-end", 1024)
def _(m):
    """One of its two portals. The water is at +x."""
    for z in (-10.5, 10.5):
        for x in (-0.0,):
            m.box(x - 0.95, x + 0.95, 1.0, UNDER + 0.4, z - 0.75, z + 0.75, "girder", "12", "b", taper=(0.15, 0.1))
        m.box(-1.9, 1.9, 0, 1.5, z - 1.1, z + 1.1, "dark", "12", "b", taper=(0.3, 0.2))
        for x in (-1.2, 1.2):
            m.turned([(0.55, -0.1), (0.55, 0.1)], 8, "dark", "1")
    for y, h in ((9.4, 1.1), (UNDER - 0.9, 1.4)):
        m.box(-0.7, 0.7, y, y + h, -10.0, 10.0, "girder", "12", "")
    for s in (-1, 1):
        bar(m, (0, 10.2, 9.8 * s), (0, UNDER - 1, 0.6 * s), 0.55)
    # Over it a mast from which stays hold the girders.
    for z in (-5.2, 5.2):
        bar(m, (0, TOP, z), (-0.5, 34.0, 0.5 * np.sign(z)), 0.75)
        bar(m, (-0.5, 33.4, 0.9 * np.sign(z)), (15.5, TOP, 5.2 * np.sign(z)), 0.28, "crane"), bar(m, (-0.5, 33.4, 0.9 * np.sign(z)), (-9.5, TOP, 5.2 * np.sign(z)), 0.28, "crane")
        m.box(-10.0, 4.0, UNDER, TOP, z - 0.75, z + 0.75, "girder", "12", "")
    m.box(-1.0, 0.4, 33.3, 34.5, -1.6, 1.6, "crane")
    m.lump((-0.3, 34.8, 0), 0.35, "lampglow", "12", 6, 4)
    for s in (-1, 1):
        m.box(1.0, 1.6, UNDER - 1.0, UNDER - 0.3, 7.0 * s - 0.7, 7.0 * s + 0.7, "lampglow", "12")
    m.box(-10.0, -9.2, UNDER, TOP, -5.9, 5.9, "girder", "12", "")


@model("port-crane-house", 512)
def _(m):
    """The house with the winches, on one end."""
    m.box(-5, 3, TOP, TOP + 4.2, -4.2, 4.2, "white", "12", "b"), m.box(-5.3, 3.3, TOP + 4.2, TOP + 4.6, -4.5, 4.5, "roof", "12", "b")
    for z in (-2.4, 0, 2.4):
        m.box(3.0, 3.1, TOP + 1.6, TOP + 3.0, z - 0.8, z + 0.8, "glass", "12", "l")
        m.box(-3.5, -2.0, TOP + 4.6, TOP + 5.3, z - 0.6, z + 0.6, "dark", "1")
    m.box(-5.05, 3.05, TOP + 0.3, TOP + 1.0, -4.25, 4.25, "crane", "12", "bt")


@model("port-crane-beam", 512)
def _(m):
    """8 m of both girders and the lattice between them."""
    for s in (-1, 1):
        m.box(-4, 4, UNDER, TOP, 5.2 * s - 0.75, 5.2 * s + 0.75, "girder", "12", "rl")
        m.box(-4, 4, TOP, TOP + 0.12, 6.0 * s - 0.5, 6.0 * s + 0.5, "plates", "1", "rlb")
        m.pipe([(-4, TOP + 1.1, 6.4 * s), (4, TOP + 1.1, 6.4 * s)], 0.05, "crane", "1", 3)
        m.box(-4, 4, UNDER - 0.25, UNDER, 3.6 * s - 0.18, 3.6 * s + 0.18, "dark", "12", "rl")          # the rail of each line
        m.box(-4, 4, UNDER, UNDER + 0.5, 3.6 * s - 0.35, 3.6 * s + 0.35, "girder", "1", "rl")
    for x in (-3.9, 0.1):
        m.box(x - 0.25, x + 0.25, UNDER + 0.3, UNDER + 1.1, -4.6, 4.6, "girder", "12", "")
    bar(m, (-3.9, UNDER + 0.7, -4.5), (0.1, UNDER + 0.7, 4.5), 0.3), bar(m, (0.1, UNDER + 0.7, 4.5), (4, UNDER + 0.7, -4.5), 0.3)


@model("port-trolley", 512)
def _(m):
    """It runs below the girders. y = 0 is the rail."""
    m.box(-2.6, 2.6, -1.1, -0.2, -1.5, 1.5, "crane", "12", "")
    for x in (-2.0, 2.0):
        m.box(x - 0.4, x + 0.4, -0.3, 0.25, -0.7, 0.7, "dark", "12")
    m.box(1.2, 2.5, -2.9, -1.1, -1.2, 1.2, "glass", "12", "t", taper=(0, 0))
    m.box(1.1, 2.6, -1.3, -1.05, -1.3, 1.3, "white", "12")


@model("port-hook", 512)
def _(m):
    """The frame that holds a vehicle. y = 0 is where the ropes end."""
    m.box(-3.4, 3.4, -0.5, 0, -1.7, -1.3, "crane", "12", ""), m.box(-3.4, 3.4, -0.5, 0, 1.3, 1.7, "crane", "12", "")
    for x in (-3.2, 0, 3.2):
        m.box(x - 0.25, x + 0.25, -0.45, 0, -1.5, 1.5, "crane", "12", "")
    for x in (-3.2, 3.2):
        for z in (-1.7, 1.7):
            m.pipe([(x, -0.4, z), (x * 0.94, -3.0, z * 1.05)], 0.10, "dark", "12", 4)


# ---------------------------------------------------------------- sheds and tanks

@model("port-shed", 1024)
def _(m):
    m.box(-12, 12, 0, 6.2, -7, 7, "sheet", "12", "bt")
    line = [(7.35, 6.0), (4.4, 8.3), (0, 9.2), (-4.4, 8.3), (-7.35, 6.0)]
    for (z0, y0), (z1, y1) in zip(line, line[1:]):
        m.add([[(-12.3, y0, z0), (12.3, y0, z0), (12.3, y1, z1), (-12.3, y1, z1)]], "shedroof", "12")
    for s in (-1, 1):
        end = [(12 * s, y, z * 0.95) for z, y in line]
        m.add([[end[0], end[k], end[k + 1]][::s] for k in range(1, 4)], "sheet", "12")
    for x in (-7.5, 0, 7.5):
        for z, d in ((7.0, 1), (-7.0, -1)):
            m.box(x - 2.2, x + 2.2, 0, 4.4, min(z, z + 0.12 * d), max(z, z + 0.12 * d), "dark" if x else "ochre", "12", "b")
            m.box(x - 2.6, x + 2.6, 4.5, 4.75, min(z, z + 1.5 * d), max(z, z + 1.5 * d), "roof", "1", "")
    for x in (-8, -2, 4, 9):
        m.turned([(0.45, 8.4), (0.45, 9.9), (0.75, 10.0), (0.1, 10.5)], 7, "roof", "1") if x == 0 else m.box(x - 0.5, x + 0.5, 8.6, 9.9, -0.5, 0.5, "roof", "12")


@model("port-tank", 1024)
def _(m):
    m.turned([(9.0, 0), (9.0, 8.4)], 28, "tankwall", "1"), m.turned([(9.0, 0), (9.0, 8.4)], 14, "tankwall", "2")
    m.turned([(9.15, 8.3), (9.0, 8.6), (5, 9.3), (0, 9.7)], 28, "white", "1", smooth=False), m.turned([(9.1, 8.3), (4.5, 9.4), (0, 9.7)], 14, "white", "2", smooth=False)
    for k in range(18):
        a = 0.4 + k * 0.085
        with m.at(np.sin(a) * 9.4, 0.3 + k * 0.45, np.cos(a) * 9.4, np.degrees(a)):
            m.box(-0.45, 0.45, 0, 0.12, -0.45, 0.45, "dark", "1", "")
    m.pipe([(0, 9.6, 0), (0, 10.4, 0)], 0.35, "roof", "1", 6)
    m.pipe([(9, 0.9, 1), (11.0, 0.9, 1), (11.0, -0.3, 1)], 0.35, "crane", "12", 6)


# ---------------------------------------------------------------- ships, lorries, masts

def hull(m, stations, paint_of, l):
    """stations: (x, half width at the deck, half width at the bottom, height of the deck, height of the keel), from the stern to the bow."""
    def ring(s):
        x, a, b, top, keel = s
        mid = keel + (top - keel) * 0.42
        return [(x, top, a), (x, mid, a * 0.98), (x, keel + 0.9, b + (a - b) * 0.45), (x, keel, b), (x, keel, -b), (x, keel + 0.9, -b - (a - b) * 0.45), (x, mid, -a * 0.98), (x, top, -a)]
    for s, t in zip(stations, stations[1:]):
        a, b = ring(s), ring(t)
        for k in range(7):
            m.add([[a[k], a[k + 1], b[k + 1], b[k]]], paint_of[k], l)
        m.add([[a[0], b[0], b[7], a[7]]], "shipdeck", l)
    a, b = ring(stations[0]), ring(stations[-1])
    m.add([a[::-1]], paint_of[0], l), m.add([b], paint_of[0], l)


@paint("shiphull", 0.6, 0.15)
def _(p, n, q):
    c = np.where((p[:, 1] > 4.0)[:, None], ONES(p, "#28475a"), ONES(p, "#7a2f27"))
    c = np.where((np.abs(p[:, 1] - 4.05) < 0.16)[:, None], ONES(p, "#d2ccba"), c)
    c = c * (1 - 0.10 * (np.abs((p[:, 0] / 6.0) % 1 - 0.5) > 0.485))[:, None]
    c = mix(c, colour("#3d4430"), 0.75 * step(3.6, 1.2, p[:, 1] + 0.8 * noise(p, 2.2, 31)))       # weed and mud below
    return worn(c, p, n, 1.1)


@paint("shipdeck", 0.8, 0.05)
def _(p, n, q):
    c = ONES(p, "#6d4a3c") * (1 + 0.10 * noise(p, 1.2, 33))[:, None]
    return mix(c, colour("#8f8a7c"), 0.4 * step(0.1, 0.5, noise(p, 3, 34)))


@model("port-ship", 1024)
def _(m):
    """A container ship of 88 m, its bow at +x. y = 0 is the keel: it lies on the mud, or the map holds it at the height of the water."""
    line = [(-44, 5.4, 2.0, 9.0, 1.6), (-40, 6.6, 4.4, 8.6, 0.3), (-30, 7.0, 5.6, 8.4, 0), (20, 7.0, 5.6, 8.4, 0), (30, 6.2, 4.2, 9.0, 0), (38, 3.9, 2.0, 10.2, 0.2), (43, 1.3, 0.5, 11.2, 1.2), (45.5, 0.15, 0.1, 11.8, 3.4)]
    hull(m, line, ["shiphull"] * 7, "12")
    for s in (-1, 1):
        for (x0, a0, _, y0, _), (x1, a1, _, y1, _) in zip(line, line[1:]):
            m.add([[(x0, y0, a0 * s), (x1, y1, a1 * s), (x1, y1 + 1.0, a1 * s), (x0, y0 + 1.0, a0 * s)][::s]], "shiphull", "12"), m.add([[(x0, y0, a0 * s), (x1, y1, a1 * s), (x1, y1 + 1.0, a1 * s), (x0, y0 + 1.0, a0 * s)][::-s]], "shiphull", "1")
    # The house at the stern.
    m.box(-39, -29.5, 8.5, 18.6, -5.6, 5.6, "cabins", "12", "b"), m.box(-39.4, -28.9, 18.6, 21.4, -7.2, 7.2, "cabins", "12", "b"), m.box(-39.8, -28.5, 21.4, 21.8, -7.5, 7.5, "roof", "12", "b")
    m.box(-42.6, -40.0, 9.0, 21.0, -1.9, 1.9, "ochre", "12", "b", taper=(0.2, 0.2)), m.box(-42.5, -40.1, 21.0, 22.2, -1.7, 1.7, "dark", "12", "b")
    m.pipe([(-34, 21.8, 0), (-34, 27.6, 0)], 0.25, "white", "12", 5), m.box(-34.2, -33.8, 25.2, 25.5, -2.2, 2.2, "white", "1", "")
    m.pipe([(36, 10.0, 0), (36, 17.5, 0)], 0.22, "white", "12", 5), m.lump((36, 17.8, 0), 0.28, "lampglow", "1", 6, 4), m.lump((-34, 27.9, 0), 0.28, "lampglow", "1", 6, 4)
    dice = np.random.default_rng(77)
    tones = list(CANS)
    for b, x in enumerate((-22.2, -9.6, 3.0, 15.6, 27.0)):
        for row in range(4 if b < 4 else 2):
            z = (row - (1.5 if b < 4 else 0.5)) * 3.06
            n = int(dice.integers(1, 4)) if b not in (1,) else int(dice.integers(2, 4))
            for k in range(n):
                box(m, str(dice.choice(tones)), x + dice.uniform(-0.1, 0.1), 8.5 + k * HIGH, z, 11.9, turn=180 if dice.random() < 0.5 else 0, without="b" + ("t" if k + 1 < n else ""))
    for x in (-15.9, -3.3, 9.3, 21.9):
        m.box(x - 0.15, x + 0.15, 8.5, 12.4, -6.3, 6.3, "dark", "1", "b")


@model("port-truck", 512)
def _(m):
    """A lorry with one box. Front at +z."""
    with m.at(0, 0, 0, 90):
        m.box(-8.2, 4.4, 0.95, 1.3, -1.25, 1.25, "dark", "12", ""), box(m, "ochre", -2.1, 1.3, 0, 11.9)
        m.box(4.7, 7.4, 0.8, 3.7, -1.3, 1.3, "white", "12", "", taper=(0.1, 0.05)), m.box(7.36, 7.5, 2.1, 3.3, -1.1, 1.1, "glass", "12"), m.box(4.9, 6.4, 3.7, 4.2, -1.1, 1.1, "white", "1", "b", taper=(0.3, 0.1))
        for x in (-7, -5.7, -4.4, 3.2, 6.3):
            for z in (-1.15, 1.15):
                with m.at(x, 0.55, z, 0, 90):
                    m.turned([(0.55, -0.2), (0.55, 0.2), (0.2, 0.22)], 9, "dark", "12")


@model("port-wagon", 512)
def _(m):
    """A flat wagon of a train with its load, 14 m long. The rails lie along x."""
    m.box(-6.8, 6.8, 0.95, 1.35, -1.35, 1.35, "dark", "12", ""), m.box(-7.3, -6.8, 0.9, 1.3, -0.3, 0.3, "dark", "1"), m.box(6.8, 7.3, 0.9, 1.3, -0.3, 0.3, "dark", "1")
    for x in (-4.9, 4.9):
        m.box(x - 1.5, x + 1.5, 0.3, 0.95, -1.1, 1.1, "dark", "12", "")
    box(m, "teal", -3.02, 1.35, 0, 5.92), box(m, "bone", 3.02, 1.35, 0, 5.92)


@model("port-mast", 512)
def _(m):
    """A mast with lamps, 26 m high: the yards are bright at night."""
    m.box(-0.9, 0.9, 0, 0.8, -0.9, 0.9, "roof", "12", "b"), m.turned([(0.42, 0.6), (0.20, 25)], 7, "white", "12")
    m.turned([(1.9, 24.9), (1.9, 25.2)], 10, "dark", "12"), m.disc(1.9, 25.2, 10, "dark", "12")
    for k in range(6):
        a = k * np.pi / 3
        with m.at(np.cos(a) * 1.9, 24.7, np.sin(a) * 1.9, -np.degrees(a) + 90, 30):
            m.box(-0.55, 0.55, -0.35, 0.35, -0.2, 0.25, "roof", "1", ""), m.box(-0.48, 0.48, -0.3, 0.3, 0.25, 0.32, "lampglow", "12")


@model("port-pipes", 512)
def _(m):
    """12 m of pipes on feet, along x."""
    for x in (-4.5, 1.5):
        m.box(x - 0.2, x + 0.2, 0, 2.6, -1.9, -1.5, "roof", "12", "b"), m.box(x - 0.2, x + 0.2, 0, 2.6, 1.5, 1.9, "roof", "12", "b"), m.box(x - 0.2, x + 0.2, 2.4, 2.8, -2.0, 2.0, "roof", "12", "")
    for z, r, t in ((-1.3, 0.42, "white"), (-0.3, 0.30, "rust"), (0.5, 0.30, "teal"), (1.3, 0.38, "white")):
        m.pipe([(-6, 2.8 + r, z), (6, 2.8 + r, z)], r, t, "12", 7)


@model("port-posts", 512)
def _(m):
    """Six posts in the mud, tied together: ships lay beside them."""
    for k, (x, z) in enumerate(((-1.5, -1.2), (0, -1.4), (1.5, -1.1), (-1.4, 1.2), (0.1, 1.4), (1.5, 1.2))):
        m.pipe([(x * 1.25, -0.4, z * 1.25), (x * 0.7, 7.6 + 0.5 * (k % 3), z * 0.7)], 0.38, "oldpost", "12", 7, True)
    m.box(-1.9, 1.9, 5.6, 6.1, -1.9, 1.9, "oldpost", "12", "")


@paint("cabins", 0.55, 0.05)
def _(p, n, q):
    """The white house of a ship: a row of windows on each floor."""
    c = ONES(p, "#d8d6cc")
    wall, high = np.abs(n[:, 1]) < 0.5, p[:, 1] > 18.6
    y = np.where(high, p[:, 1] - 18.6, (p[:, 1] - 8.5) % 2.52)
    a = np.where(np.abs(n[:, 0]) > 0.6, p[:, 2], p[:, 0])
    k = a / 1.9 - np.round(a / 1.9)
    c = np.where((wall & np.where(high, (y > 1.0) & (y < 2.2) & (np.abs(k) < 0.44), (y > 0.95) & (y < 1.75) & (np.abs(k) < 0.22)))[:, None], ONES(p, "#22323a"), c)
    return worn(c, p, n, 0.8)


@paint("oldpost", 0.9)
def _(p, n, q):
    c = ONES(p, "#6e5f4a") * (1 + 0.16 * noise(p * np.array([3, 0.5, 3]), 0.5, 41))[:, None]
    return mix(c, colour("#323b26"), 0.85 * step(3.6, 2.4, p[:, 1] + 0.5 * noise(p, 0.8, 42)))



if __name__ == "__main__":
    for name in [a for a in sys.argv[1:] if not a.startswith("--")] or list(MODELS):
        build(name)
    write_import_settings()
