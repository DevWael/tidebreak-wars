"""
The ground of the armoury: a long quay at a harbour basin, and beside it a shore to shoot on. docs/armoury.md says what stands where.
Nobody plays a match here, so it is not in the list of maps. It needs only numpy and pillow.

    python3 tools/maps/armoury.py
"""
import numpy as np

from pack import KINDS, write_land, write_view

WIDE, HIGH, BEYOND = 1180, 400, 320                                # m
QUAY = (44, 756, 40, 226)                                          # west, east, north, and the edge to the water
DECK = 5.0


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(x, z, size, seed):
    """Smooth hills between -1 and 1."""
    dice = np.random.default_rng(seed)
    grid = dice.uniform(-1, 1, (64, 64))
    u, v = x / size + 400, z / size + 400
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    a, b = u - i, v - j
    a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
    at = lambda p, q: grid[q % 64, p % 64]
    return (at(i, j) * (1 - a) + at(i + 1, j) * a) * (1 - b) + (at(i, j + 1) * (1 - a) + at(i + 1, j + 1) * a) * b


def rough(x, z, size, seed):
    return sum(noise(x, z, size / 2 ** n, seed + n) / 2 ** n for n in range(4)) / 1.9


def heights(x, z):
    west, east, north, edge = QUAY
    # The land: dunes and hills behind the quay, a shore that falls to the south, flats, and the sea.
    bend = 14 * noise(x, z * 0, 90, 3) * ease(790, 880, x)
    s = z + bend
    shore = np.interp(s, [-320, -40, 60, 118, 150, 196, 262, 300, 340], [34, 20, 6.2, 5.2, 4.2, 1.5, 0.75, -2.2, -6])
    h = shore + 9 * np.clip(rough(x, z, 150, 11) + 0.25, 0, 1) * ease(50, -60, z) + 0.22 * rough(x, z, 34, 21) * ease(-6, 0, shore) * ease(9, 5, shore)
    # Two creeks run through the flats: they fill first.
    for cx, turn in ((930, 1.7), (1090, -2.2)):
        way = cx + turn * 7 * np.sin(z / 17) + (z - 200) * 0.12 * turn
        h -= 0.55 * np.exp(-((x - way) / 5.5) ** 2) * ease(178, 215, z) * ease(300, 262, z)
    # Sand bars in the sea: at low water they lie bare.
    bar = np.exp(-(((x - 1040) / 60) ** 2 + ((z - 352) / 13) ** 2) ** 2)
    h = np.maximum(h, -6 + 6.55 * bar)
    # West of the quay a head of land closes the harbour.
    head = np.interp(np.hypot((x + 56) / 1.0, (z - 205) / 1.9), [0, 60, 96, 122], [11, 8, 2.5, -6])
    h = np.maximum(h, np.where(x < 74, head + 1.5 * rough(x, z, 40, 31), -99))
    # A mole of rock between the harbour and the range.
    mole = np.interp(np.abs(x - 772 - 5 * np.sin(z / 40)), [0, 6, 15], [4.6, 4.2, -6]) * 1.0
    h = np.where((z > 215) & (z < 352), np.maximum(h, mole - 9 * ease(330, 352, z)), h)
    # The basin and the quay itself.
    basin = (x > west + 6) & (x < 754) & (z > edge)
    h = np.where(basin, np.minimum(h, -6.2 + 0.2 * rough(x, z, 30, 5)), h)
    flat = (x >= west) & (x <= east) & (z >= north) & (z <= edge)
    rim = ease(west - 22, west, x) * ease(east + 22, east, x) * ease(north - 34, north, z) * (z <= edge)
    h = np.where(z <= edge, h * (1 - rim) + DECK * rim, h)
    return np.where(flat, DECK, h), flat, bar


def main():
    z, x = np.mgrid[0:HIGH + 2 * BEYOND, 0:WIDE + 2 * BEYOND].astype(np.float64)
    x, z = x - BEYOND + 0.5, z - BEYOND + 0.5
    h, flat, bar = heights(x, z)
    down, right = np.gradient(h)
    slope = np.hypot(down, right)
    lush = np.clip(0.5 + rough(x, z, 26, 41), 0, 1)

    # ---- What it is made of ----
    rock = ease(0.55, 1.0, slope)
    paving = flat * 1.0
    grass = ease(3.6, 5.0, h + 0.7 * rough(x, z, 18, 51)) * (1 - rock)
    meadow = grass * ease(0.45, 0.75, lush) * 0.8
    sand = ease(1.1, 1.8, h) * (1 - ease(3.6, 5.0, h)) * (1 - rock)
    wet = (1 - ease(-0.4, 0.4, h)) * (1 - rock)
    ripples = np.clip(1 - sand - grass - wet - rock, 0, 1)
    mud = ripples * ease(0.35, 0.9, lush) * 0.55
    share = {"paving": paving, "grass": np.clip(grass - meadow, 0, 1), "rock": rock, "sand": sand, "ripples": ripples - mud, "wet": wet, "mud": mud, "meadow": meadow}
    for name in share:
        if name != "paving":
            share[name] = share[name] * (1 - paving)
    tint = {"paving": (0.150, 0.152, 0.150), "grass": (0.118, 0.145, 0.052), "rock": (0.175, 0.160, 0.140), "sand": (0.400, 0.320, 0.205), "ripples": (0.300, 0.250, 0.170),
            "wet": (0.110, 0.120, 0.100), "mud": (0.160, 0.133, 0.095), "meadow": (0.170, 0.180, 0.075)}
    total = sum(share.values())
    colour = sum(share[n][..., None] * np.array(c) for n, c in tint.items()) / np.maximum(total, 1e-3)[..., None]
    colour *= (1 + 0.16 * rough(x, z, 60, 61) + 0.10 * rough(x, z, 9, 71))[..., None]

    # ---- Trees and rocks: only where no unit stands ----
    dice, things = np.random.default_rng(5), []
    ground = lambda px, pz: h[int(pz + BEYOND), int(px + BEYOND)]
    for _ in range(5200):
        px, pz = dice.uniform(-300, WIDE + 300), dice.uniform(-300, 60)
        if ground(px, pz) < 6.4 or slope[int(pz + BEYOND), int(px + BEYOND)] > 0.6 or noise(np.array(px), np.array(pz), 60, 81) < dice.uniform(-0.5, 0.7) or QUAY[0] - 12 < px < QUAY[1] + 12 and pz > 24:
            continue
        things.append(("pine" if dice.random() < 0.75 else "shrub", px, pz, dice.uniform(0.85, 1.5), dice.uniform(0, 6.28), 0.15))
    for n in range(210):
        pz = 218 + 132 * dice.random()
        px = 772 + 5 * np.sin(pz / 40) + dice.normal(0, 7)
        things.append(("boulder", px, pz, dice.uniform(0.7, 1.9), dice.uniform(0, 6.28), 0.5))
    for n in range(90):
        turn = dice.uniform(-0.6, 1.3)
        far = dice.uniform(84, 112)
        things.append(("boulder", -56 + far * np.cos(turn), 205 + 1.9 * far * np.sin(turn), dice.uniform(0.8, 2.2), dice.uniform(0, 6.28), 0.5))
    look = {"sun": [-40, -58], "sun_colour": "ffe6c2", "sun_energy": 2.0, "sky_top": "4a7098", "sky_horizon": "c9d6da", "exposure": 0.97, "saturation": 1.04}
    path, sizes = write_view("armoury", h, colour, share, things, look)
    print(path.name, path.stat().st_size, sizes, len(things), "things")

    # ---- The rules ----
    cells = h[BEYOND:BEYOND + HIGH, BEYOND:BEYOND + WIDE].reshape(HIGH // 2, 2, WIDE // 2, 2).mean((1, 3))
    part = lambda a: a[BEYOND:BEYOND + HIGH, BEYOND:BEYOND + WIDE].reshape(HIGH // 2, 2, WIDE // 2, 2).mean((1, 3))
    kind = np.full(cells.shape, KINDS.index("plain"))
    kind[part(sand) > 0.5] = KINDS.index("sand")
    kind[part(grass) > 0.5] = KINDS.index("grass")
    kind[part(rock) > 0.5] = KINDS.index("rock")
    kind[part(paving) > 0.5] = KINDS.index("road")
    path = write_land("armoury", cells, kind)
    print(path.name, path.stat().st_size)


PLAN = {
    "title": "Armoury", "about": "", "practice": True, "mirror": False,
    "starts": [{"land": [791000, 61000], "sea": [841000, 361000], "harbour": [841000, 361000], "front": [811000, 81000], "landReach": 20, "seaReach": 20},
               {"land": [1121000, 61000], "sea": [1101000, 361000], "harbour": [1101000, 361000], "front": [1101000, 81000], "landReach": 20, "seaReach": 20}],
    "vents": [], "salvage": [],
}


if __name__ == "__main__":
    import json
    from pack import ROOT
    main()
    (ROOT / "data/maps/armoury.json").write_text("{\n" + ",\n".join(f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in PLAN.items()) + "\n}\n")
