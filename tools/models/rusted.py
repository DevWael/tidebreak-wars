#!/usr/bin/env python3
"""
Builds the ships that the sea has left in the desert of Rust Coast, into game/assets/scenery. They are nobody's, and no copy of a real ship.

    /opt/blender/bin/python tools/models/rusted.py                          all of them
    /opt/blender/bin/python tools/models/rusted.py rust-trawler --quick     one, with a small and rough texture

Made from clay as in sunken.py. Metres, y up, the bow at +z, y = 0 is the sand. The deck of each ship lies 6.5 m above it: there the game puts the
soldiers, along the rail, so nothing stands within 3 m of the side. Sides, ribs and bulkheads are real, so one looks through the holes.
"""
import sys

import numpy as np

from sunken import F, MODELS, block, build, colour, fast, join, meet, mix, model, noise, rod, step, turn, write_import_settings  # noqa: F401

DECK = 6.5


def sides(p, long, wide, bow=0.35, stern=0.30, rake=0.45, flare=0.30, square=False):
    """How far outside of the skin of a hull a place is, above and below without an end. square: broken off at -z."""
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    front = long - rake * np.clip(DECK + 1 - y, 0, 9)
    t = z / front
    k = np.clip((t - bow) / (1 - bow), 0, 1)
    half = wide * np.sqrt(np.clip(1 - k ** 2.1, 0, 1)) * (1 - flare * k * np.clip(1 - y / DECK, 0, 1))
    if not square:
        half = half * (1 - stern * np.clip((-z / long - 0.72) / 0.28, 0, 1) ** 2)
        half = half * (1 - 0.25 * np.clip((-z / long - 0.80) / 0.20, 0, 1) * np.clip(1 - y / DECK, 0, 1))
    return np.maximum((x - half) * 0.82, np.maximum(z - front, -z - long)).astype(F)


def hull(p, long, wide, holes, bulkheads=(), rail=1.05, hatches=(), **more):
    """holes: (side, z, y, half long, half high). hatches: (z, half long, half wide, open)."""
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    s = sides(p, long, wide, **more)
    bite = noise(p, 3.4, 61)
    edge = DECK + rail * step(-0.42, -0.30, noise(np.stack([0 * x, 0 * y, z + 50 * np.sign(x)], 1), 7.0, 62, 2)) + 0.9 * step(0.62 * long, 0.90 * long, z)
    shell = np.maximum(np.maximum(s, -(s + 0.34)), y - edge)
    deck = np.maximum(s + 0.1, np.abs(y - DECK + 0.17) - 0.17)
    gone = np.full(len(p), 9.0, F)
    for side, hz, hy, a, b in holes:
        d = (np.sqrt(((z - hz) / a) ** 2 + ((y - hy) / b) ** 2) - 1 + 0.38 * bite) * min(a, b) * 0.7
        gone = np.minimum(gone, np.where(x * side > 0, d, 9.0))
    shell = np.maximum(shell, -gone)
    for hz, a, b, open_ in hatches:
        frame = np.maximum(np.abs(z - hz) - a, np.abs(x) - b)
        if open_:
            deck = np.maximum(deck, -frame)
        rim = np.maximum(np.maximum(frame, -(frame + 0.28)), np.abs(y - DECK - 0.35) - 0.42)
        lid = np.maximum(frame + 0.2, np.abs(y - DECK - 0.62 - 0.05 * np.sin(z * 4)) - 0.14)
        deck = np.minimum(deck, rim if open_ else np.minimum(rim, lid))
    deep = s + 0.62
    ribs = np.maximum(np.maximum(np.abs(deep) - 0.30, np.abs(np.mod(z, 2.4) - 1.2) - 0.11), np.abs(y - 3) - 3.3)
    string = np.maximum(np.maximum(np.abs(s + 0.5) - 0.16, np.abs(np.mod(y + 0.6, 2.0) - 1.0) - 0.10), np.abs(y - 3) - 3.2)
    d = np.minimum(np.minimum(shell, deck), np.minimum(ribs, string))
    for bz in bulkheads:
        d = np.minimum(d, np.maximum(np.maximum(np.abs(z - bz) - 0.14, s + 0.2), y - DECK + 0.1))
    floor = np.maximum(s + 0.2, y - 0.35 - 0.5 * noise(p, 6, 63, 2))                                  # the sand has come in
    rivets = 0.035 * step(0.10, 0.03, np.abs(np.mod(y, 1.9) - 0.95)) + 0.03 * step(0.10, 0.03, np.abs(np.mod(z, 5.2) - 2.6))
    dents = 0.10 * noise(p, 2.6, 64) + 0.03 * noise(p, 0.7, 65, 2)
    return np.minimum(d - rivets * (np.abs(s) < 0.3) + dents * 0.5, floor).astype(F), s


def house(p, at, half, rows=1, pane=1.9, high=0.55, wall=0.3, top=True):
    """A white house of plates with windows that are holes. at: the middle of its floor."""
    x, y, z = p[:, 0] - at[0], p[:, 1] - at[1], p[:, 2] - at[2]
    a, b, c = half
    box = np.maximum(np.maximum(np.abs(x) - a, np.abs(z) - c), np.abs(y - b) - b)
    inner = np.maximum(np.maximum(np.abs(x) - a + wall, np.abs(z) - c + wall), np.abs(y - b) - b + 0.2)
    each = 2 * b / rows
    row = np.abs(np.mod(y, each) - each * 0.56) - high
    along = np.minimum(np.where(np.abs(x) > a - wall - 0.1, np.abs(np.mod(z + pane / 2, pane) - pane / 2), 9), np.where(np.abs(z) > c - wall - 0.1, np.abs(np.mod(x + pane / 2, pane) - pane / 2), 9)) - pane * 0.27
    corner = np.minimum(np.where(np.abs(x) > a - wall - 0.1, c - np.abs(z), a - np.abs(x)), 9)
    hole = np.maximum(np.maximum(row, along), 0.7 - corner)
    d = np.maximum(np.maximum(box, -inner), -hole)
    if top:
        d = np.minimum(d, np.maximum(np.maximum(np.abs(x) - a - 0.45, np.abs(z) - c - 0.45), np.abs(y - 2 * b) - 0.14))
    return d.astype(F)


def funnel(p, foot, high, a, b, lean=0.0, side=0.0):
    """An oval pipe that leans aft."""
    y = p[:, 1] - foot[1]
    x, z = p[:, 0] - foot[0] - side * y, p[:, 2] - foot[2] + lean * y
    r = np.sqrt((x / a) ** 2 + (z / b) ** 2)
    d = (r - 1) * min(a, b) * 0.9
    skin = np.maximum(np.maximum(d, -(d + 0.3)), np.maximum(-y, y - high - 0.35 * np.sin(z * 2.1)))
    ring = np.maximum(np.abs(d - 0.05) - 0.16, np.abs(np.mod(y, high * 0.33) - high * 0.165) - 0.12)
    return np.minimum(skin, np.maximum(ring, np.maximum(-y, y - high))).astype(F)


def mast(p, x, z, high, arms=(), lean=0.0, thick=0.34):
    d = rod(p, (x, DECK, z), (x, DECK + high, z + lean * high), thick, thick * 0.5)
    d = np.minimum(d, rod(p, (x - 2.4, DECK + high * 0.62, z + lean * high * 0.62), (x + 2.4, DECK + high * 0.62, z + lean * high * 0.62), 0.20))
    for to in arms:
        d = np.minimum(d, rod(p, (x, DECK + 1.6, z), to, 0.24, 0.17))
    return d


def skin(upper, lower, white="#cfc6b2", line=3.4, much=1.0, pipe="#b08a3e"):
    """Old paint, and what the salt, the sand and fifty years have left of it."""
    def paint(p, n, light, hollow, clay):
        s, what = clay["sides"](p), clay["what"](p)
        one = np.ones((len(p), 3))
        y = p[:, 1]
        red = mix(one * colour("#8e4a26"), one * colour("#5e301f"), step(-0.25, 0.45, noise(p, 2.1, 71)))
        red = mix(red, one * colour("#b8693a"), 0.65 * step(0.10, 0.55, noise(p, 1.0, 72)))
        red = mix(red, one * colour("#3a2420"), 0.55 * step(0.25, 0.65, noise(p * np.array([1, 0.35, 1]), 0.8, 73)))
        coat = np.where((what == 0)[:, None], mix(one * colour(upper), one * colour(lower), step(line + 0.10, line - 0.10, y)), one * colour(white))
        coat = np.where((what == 1)[:, None], one * colour("#7c6a55"), coat)
        coat = np.where((what == 3)[:, None], mix(one * colour(pipe), one * colour("#2b2624"), step(0.70, 0.74, clay["high"](p))), coat)
        coat = mix(coat, one * colour("#d9cdb8"), 0.30 * step(-0.1, 0.6, noise(p, 3.5, 74)))
        run = noise(p * np.array([1, 0.07, 1]), 0.9, 75)
        rust = np.clip(0.50 * much + 0.55 * noise(p, 4.2, 76) + 0.42 * noise(p, 1.3, 77) + 0.40 * step(0.05, 0.5, run) * (np.abs(n[:, 1]) < 0.5) + 0.5 * np.clip(-hollow, 0, 1), 0, 1)
        rust = step(0.34, 0.62, rust - 0.16 * (what == 2) - 0.10 * (what == 3))
        c = mix(coat, red, 0.94 * rust)
        seam = np.maximum(step(0.13, 0.03, np.abs(np.mod(y, 1.9) - 0.95)), step(0.13, 0.03, np.abs(np.mod(p[:, 2], 5.2) - 2.6)))
        c = c * (1 - 0.20 * seam * (what == 0))[:, None]
        c = mix(c, one * colour("#d8b98a"), 0.75 * step(1.5, 0.1, y + 0.8 * noise(p, 2.4, 78)) * step(-0.6, 0.2, s + 0.3))        # the sand has polished its foot
        c = mix(c, one * colour("#e0c290"), 0.80 * step(0.55, 0.95, n[:, 1]) * step(-0.15, 0.35, noise(p, 2.2, 79)))                   # and lies on everything that is level
        inside = step(-0.40, -0.75, s) * (y < DECK - 0.1)
        c = mix(c, mix(one * colour("#4a2c20"), one * colour("#2a1a15"), step(-0.3, 0.3, noise(p, 1.4, 80))), 0.9 * inside * (n[:, 1] < 0.6))
        c = mix(c, one * colour("#1d1512"), 0.55 * step(0.25, 0.95, hollow))
        return c * (1 + 0.08 * noise(p, 0.35, 81, 2))[:, None], np.where(rust > 0.5, 0.94, 0.72), 0.12 * rust, np.zeros(len(p))
    return paint


def ship(parts, long, wide, **how):
    """parts(p) gives the forms of hull (0), deck (1), white houses (2) and pipes (3)."""
    def form(p):
        return np.minimum.reduce(parts(p)[0]).astype(F)

    def what(p):
        out = np.argmin(np.stack(parts(p)[0]), 0)
        return np.where((out == 0) & (np.abs(p[:, 1] - DECK) < 0.5) & (parts(p)[1] < -0.5), 1, out)
    return dict(form=form, what=what, sides=lambda p: parts(p)[1], **how)


@model("rust-freighter", 2048, (4600, 1700, 520), (-9, -1, -37), (9, 24, 37.5), 0.17)
def freighter():
    holes = [(1, 8, 2.6, 7, 2.6), (1, -13, 3.6, 3.2, 1.8), (-1, -2, 2.4, 9, 2.3), (-1, 20, 3.4, 3.6, 2.0), (1, 24, 1.6, 3, 1.4), (-1, -24, 2.0, 3.4, 1.7)]

    def parts(p):
        h, s = hull(p, 36, 7.5, holes, (-16, 2, 18), hatches=((9.5, 5.5, 3.6, True), (-5.5, 5.0, 3.6, False)))
        x, y, z = p[:, 0], p[:, 1], p[:, 2]
        up = np.minimum(house(p, (0, DECK, -25), (4.3, 2.7, 6.2), 2), house(p, (0, DECK + 5.4, -23.5), (4.7, 1.35, 3.1), 1, 1.5, 0.6))
        up = np.minimum(up, house(p, (0, DECK, 31.5 - 2), (1.9, 1.1, 1.6), 1))
        iron = np.minimum(mast(p, 0, 1.8, 15, ((3.2, 11.5, 11), (-2.6, DECK + 1.2, 12.5)), -0.03), mast(p, 0, 20, 11, ((-3.0, DECK + 1.1, 10.5),), 0.05, 0.28))
        pipe = funnel(p, (0, DECK + 5.4, -28.6), 6.4, 1.6, 2.1, -0.10, 0.05)
        return [h, iron, up, pipe], s
    d = ship(parts, 36, 7.5, paint=skin("#3f4a50", "#8a3b2a"))
    return {**d, "high": lambda p: (p[:, 1] - DECK - 5.4) / 6.4}


@model("rust-coaster", 1024, (3600, 1300, 420), (-7.5, -1, -27), (7.5, 20, 27.5), 0.15)
def coaster():
    holes = [(1, 2, 2.4, 6, 2.4), (-1, 7, 2.8, 5, 2.4), (-1, -11, 2.2, 3.5, 1.8), (1, -14, 3.4, 2.4, 1.5), (1, 16, 2.0, 2.6, 1.6)]

    def parts(p):
        h, s = hull(p, 26, 6.0, holes, (-9, 8), hatches=((1.0, 6.5, 2.9, True),), bow=0.30)
        up = np.minimum(house(p, (0, DECK, -18), (3.0, 1.35, 4.6), 1), house(p, (0, DECK + 2.7, -16.6), (2.9, 1.25, 2.3), 1, 1.4, 0.55))
        iron = mast(p, 0, 11.5, 12, ((2.6, 12.0, 3.5), (-1.6, DECK + 1.0, 1.5)), 0.06, 0.28)
        pipe = funnel(p, (0, DECK + 2.7, -20.6), 4.6, 1.15, 1.4, -0.08)
        return [h, iron, up, pipe], s
    d = ship(parts, 26, 6, paint=skin("#4f7f7c", "#7d3526", line=2.8, much=0.92))
    return {**d, "high": lambda p: (p[:, 1] - DECK - 2.7) / 4.6}


@model("rust-trawler", 1024, (2600, 950, 300), (-5.5, -1, -14), (5.5, 17, 14.5), 0.11)
def trawler():
    holes = [(1, 1, 2.6, 3.4, 2.0), (-1, -4, 2.2, 2.8, 1.8), (-1, 6, 3.6, 1.8, 1.2)]

    def parts(p):
        h, s = hull(p, 13, 4.0, holes, (-3,), hatches=((-5.5, 2.0, 1.6, True),), bow=0.05, rail=0.9)
        up = house(p, (0, DECK, 2.2), (1.9, 1.35, 2.3), 1, 1.2, 0.5, 0.24)
        iron = np.minimum(mast(p, 0, -1.2, 8.5, ((1.2, 10.5, -10.5),), -0.05, 0.22), rod(p, (-2.2, DECK, -10.5), (-2.2, DECK + 3.4, -10.9), 0.2))
        iron = np.minimum(iron, np.minimum(rod(p, (2.2, DECK, -10.5), (2.2, DECK + 3.4, -10.9), 0.2), rod(p, (-2.3, DECK + 3.4, -10.9), (2.3, DECK + 3.4, -10.9), 0.2)))
        pipe = funnel(p, (0.7, DECK + 2.7, 0.9), 1.8, 0.5, 0.5)
        return [h, iron, up, pipe], s
    d = ship(parts, 13, 4, paint=skin("#5a7a52", "#7f3526", line=2.6, much=0.85))
    return {**d, "high": lambda p: (p[:, 1] - DECK - 2.7) / 1.8}


def torn(p, end):
    """Where the liner broke: every plate at its own length."""
    return end + 2.6 * noise(p * np.array([1, 1, 0.15]), 3.6, 91) + 1.3 * noise(p * np.array([1, 1, 0.2]), 1.1, 92, 2) - 2.2 * step(2, 9, np.abs(p[:, 1] - 7))


def floors(p, s, end):
    """The decks inside, as one sees them in the break."""
    y, z = p[:, 1], p[:, 2]
    d = np.minimum(np.abs(y - 2.1), np.abs(y - 4.3)) - 0.13
    walls = np.maximum(np.minimum(np.abs(p[:, 0] - 2.2), np.abs(p[:, 0] + 3.4)) - 0.11, np.abs(y - 3.2) - 3.2)
    return np.maximum(np.minimum(d, walls), np.maximum(s + 0.3, z - end - 12))


@model("rust-bow", 2048, (6200, 2300, 700), (-12.5, -1, -43), (12.5, 34, 43), 0.20)
def bow():
    holes = [(1, 6, 2.4, 8, 2.1), (-1, 18, 3.0, 6, 2.2), (1, 27, 4.0, 3, 1.5), (-1, -14, 2.2, 7, 2.0), (1, -24, 3.2, 4.5, 1.9)]

    def parts(p):
        h, s = hull(p, 42, 11.5, holes, (-20, 4, 22), hatches=((20.5, 4.0, 3.2, True),), square=True, bow=0.10, rake=0.62)
        up = np.minimum(house(p, (0, DECK, -16), (7.6, 2.8, 26.5), 2, 2.0), house(p, (0, DECK + 5.6, -19), (6.8, 2.7, 22), 2, 2.4, 0.7))
        up = np.minimum(up, house(p, (0, DECK + 5.6, 5.2), (8.6, 1.5, 2.6), 1, 1.5, 0.72))
        iron = np.minimum(mast(p, 0, 29, 21, (), -0.10, 0.46), mast(p, 0, 15, 7.5, ((-4.4, DECK + 3.4, 24), (4.0, DECK + 1.2, 25)), 0.0, 0.3))
        boats = np.full(len(p), 9.0, F)
        for z in (-32, -21, -10):                       # davits, and a boat that still hangs there
            for side in (-1, 1):
                boats = np.minimum(boats, np.minimum(rod(p, (side * 7.2, DECK + 5.6, z - 3), (side * 8.9, DECK + 8.3, z - 3), 0.2), rod(p, (side * 7.2, DECK + 5.6, z + 3), (side * 8.9, DECK + 8.3, z + 3), 0.2)))
        q = (p - np.array([-8.9, DECK + 6.9, -21], F)) / np.array([1.1, 1.0, 3.6], F)
        boat = np.maximum((np.sqrt((q * q).sum(1)) - 1) * 0.9, p[:, 1] - DECK - 7.3)
        pipe = funnel(p, (0, DECK + 10.8, -17), 11.5, 2.5, 3.6, 0.14)
        edge = torn(p, -40)
        rest = lambda d: np.maximum(d, edge - p[:, 2])
        return [rest(np.minimum(h, floors(p, s, -40))), rest(np.minimum(iron, boats)), rest(np.minimum(up, boat)), pipe], s
    d = ship(parts, 42, 11.5, paint=skin("#2f3134", "#7c3427", "#d8cfbb", 3.0, 0.90, "#b8763a"))
    return {**d, "high": lambda p: (p[:, 1] - DECK - 10.8) / 11.5}


@model("rust-stern", 2048, (6200, 2300, 700), (-12.5, -1, -40), (12.5, 31, 40), 0.20)
def stern():
    """Its round end is at +z, the break at -z."""
    holes = [(1, -8, 2.6, 7, 2.2), (-1, 4, 2.4, 9, 2.2), (1, 16, 3.2, 4, 1.8), (-1, -24, 3.0, 5, 2.2), (-1, 27, 3.6, 2.6, 1.4)]

    def parts(p):
        h, s = hull(p, 39, 11.5, holes, (-18, 8, 24), square=True, bow=0.52, rake=0.34, flare=0.5)
        up = np.minimum(house(p, (0, DECK, -11), (7.6, 2.8, 28), 2, 2.0), house(p, (0, DECK + 5.6, -16), (6.8, 1.4, 22), 1, 2.4, 0.7))
        up = np.minimum(up, house(p, (0, DECK, 26), (5.2, 1.4, 4.4), 1, 1.8))
        iron = np.minimum(mast(p, 0, 20, 15, ((-3.4, DECK + 2.9, 11),), 0.12, 0.4), rod(p, (0, DECK, 36.0), (0, DECK + 5.4, 38.0), 0.22))
        for z in (-29, -18, -7, 4):
            for side in (-1, 1):
                iron = np.minimum(iron, np.minimum(rod(p, (side * 7.2, DECK + 5.6, z - 3), (side * 8.9, DECK + 8.3, z - 3), 0.2), rod(p, (side * 7.2, DECK + 5.6, z + 3), (side * 8.9, DECK + 8.3, z + 3), 0.2)))
        # One funnel stands, the other one has fallen over the roof and lies there.
        pipe = funnel(p, (0, DECK + 8.4, -20), 11.5, 2.5, 3.6, -0.14)
        q = (p - np.array([-0.6, DECK + 10.6, -1.0], F)) @ turn("x", 84) @ turn("z", 12)
        q = np.stack([q[:, 0], q[:, 1], q[:, 2]], 1)
        pipe = np.minimum(pipe, funnel(q, (0, -6.0, 0), 11.0, 2.4, 2.5))
        edge = torn(p, -37)
        rest = lambda d: np.maximum(d, edge - p[:, 2])
        return [rest(np.minimum(h, floors(p, s, -37))), rest(iron), rest(up), pipe], s
    d = ship(parts, 39, 11.5, paint=skin("#2f3134", "#7c3427", "#d8cfbb", 3.0, 0.95, "#b8763a"))
    return {**d, "high": lambda p: np.where(p[:, 2] < -12, (p[:, 1] - DECK - 8.4) / 11.5, 0.3)}


if __name__ == "__main__":
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    for one in words or [name for name in MODELS if name.startswith("rust-")]:
        build(one)
    write_import_settings()
