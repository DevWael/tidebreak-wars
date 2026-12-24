"""
Wadden Sea, after Germany's North Sea coast. The mainland with its fields behind the dyke lies in the south-west, an
island with dunes and a beach on the open sea in the north-east. The sea comes in from both ends of the basin between
them, and in the middle the flats are highest: there people cross on foot when the water is gone. On the map itself the
two sides are the same land turned half around, but every shore, creek, dune and field is drawn anew for each.
"""
from scipy.spatial import cKDTree

from land import *
from pack import KINDS, ROOT, write_plan

NAME = "wadden-sea"
WIDE, HIGH = 640, 576
SEED = 41

# Everything here is drawn for the side in the south-west and turned for the other one.
BASE = (172, 382)
FLEET = (112, 246)
YARD = (152, 270)
FRONT = (214, 376)
PLATEAU = [(30, 362), (82, 334), (136, 322), (190, 328), (232, 352), (254, 394), (246, 440), (216, 478), (164, 500), (108, 494), (50, 508), (-40, 526), (-160, 506), (-210, 426), (-100, 380)]
RAMPS = [[(192, 360), (210, 336), (236, 300)], [(218, 420), (250, 427), (292, 434)], [(178, 470), (184, 500), (192, 540)]]
SHORE = [(-90, 236), (6, 268), (72, 304), (138, 309), (200, 310), (250, 340), (284, 394), (302, 450), (336, 500), (390, 532), (440, 570)]
DYKE = [(284, 436), (302, 472), (338, 516), (392, 550), (430, 580)]
GATES = [0.36]
CHANNEL = [(-84, 108, 60, 7), (0, 172, 56, 6.4), (66, 234, 56, 6), (136, 260, 56, 5.8), (192, 238, 44, 5.2), (222, 190, 34, 4.8), (240, 152, 26, 3.8), (250, 126, 14, 2.2)]
ARMS = [[(112, 220, 34, 5), (124, 172, 25, 4.0), (156, 142, 21, 3.4), (170, 106, 19, 3.0), (150, 66, 21, 3.4), (100, 34, 24, 3.8), (36, 8, 28, 4.4), (-40, -10, 32, 5.0), (-130, -10, 34, 5.4)],
        [(204, 210, 24, 4), (244, 220, 15, 2.6), (270, 210, 7, 1.0)], [(20, 196, 24, 4.2), (18, 152, 13, 2.2), (4, 130, 6, 1.0)], [(166, 118, 17, 3.0), (208, 98, 15, 2.6), (242, 74, 13, 2.3), (274, 62, 6, 1.2)]]
SPIT = [(-66, 60, 16), (-18, 76, 34), (34, 99, 42), (86, 114, 33), (120, 112, 14)]
HALLIG = (292, 226, 24)
HOLLOW = (42, 99)

# Beyond the map each side is its own.
SHORES = [[(-520, 130), (-300, 176), (-180, 206), *SHORE, (510, 638), (610, 704), (760, 740), (1100, 860)],
          [(1100, 130), (900, 300), (820, 362), *[(WIDE - a, HIGH - b) for a, b in SHORE], (142, -46), (76, -120), (40, -190), (60, -240), (150, -270)]]
CLOSING = [[(1100, 1200), (-600, 1200)], [(300, -300), (470, -262), (600, -190), (720, -96), (840, 0), (980, 84), (1100, 110)]]
CHANNELS = [[(-420, -80, 84, 8.4), (-300, -30, 76, 8), (-180, 40, 66, 7.6), *CHANNEL], [(1060, 700, 88, 8.4), (930, 616, 76, 8), (820, 542, 66, 7.6), *[(WIDE - a[0], HIGH - a[1], a[2], a[3]) for a in CHANNEL]]]
DYKES = [[*DYKE, (500, 648), (590, 716), (760, 760), (1000, 850)], [*[(WIDE - a, HIGH - b) for a, b in DYKE], (166, -40), (128, -96)]]
WEST_DYKE = [(-20, 346), (-60, 276), (-180, 240), (-320, 220), (-520, 176)]
SEASIDE = [(150, -330), (300, -292), (470, -254), (600, -182), (720, -88), (840, 8), (980, 92), (1100, 118)]


def one_side(w, n):
    s = SEED + 1000 * n
    t = (lambda p: w.turn(p)) if n else (lambda p: list(p))
    r = {}
    bx, bz = bend(w, s + 10, (150, 15), (48, 9), (15, 3.4))
    r["land"] = area(bx, bz, SHORES[n] + CLOSING[n])
    bx, bz = bend(w, s + 20, (110, 10), (34, 8), (12, 3.2), (5, 1.2))
    r["plateau"] = area(bx, bz, t(PLATEAU))
    ramp, fall = np.full(w.shape, -99, np.float32), np.zeros(w.shape, np.float32)
    for m, line in enumerate(RAMPS):
        c = curve(t([(*p, 0) for p in line]), 2)
        jx, jz = bend(w, s + 30 + m, (40, 4), (14, 1.6))
        far, at, _ = near_line(jx, jz, c)
        better = 21 - far > ramp
        ramp[better], fall[better] = (21 - far)[better], (at / (len(c) - 1))[better]
    r["ramp"], r["fall"] = ramp, fall
    path = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, s + 35, (50, 9), (17, 2))
    for line in RAMPS:
        path = np.minimum(path, near_line(jx, jz, np.array(t([(p[0], p[1], 0) for p in [BASE, *line]])))[0])
    r["path"] = -path
    # The channels: the great one, and arms that end in the flats.
    sea = np.full(w.shape, -999, np.float32)
    deep = np.zeros(w.shape, np.float32)
    for m, line in enumerate([CHANNELS[n], *[t(a) for a in ARMS]]):
        bx, bz = bend(w, s + 40 + 10 * m, (120, 22 if m == 0 else 8), (44, 11), (17, 4.5), (7, 1.5))
        c = curve(line)
        far, at, side = near_line(bx, bz, c)
        width = along(c, at, 2) * (1 + 0.22 * noise(w.x, w.z, 70, s + 45 + m))
        # A channel is deepest near one bank: it cuts there and leaves a bar on the other side.
        lean = 0.35 * side * noise(w.x, w.z, 90, s + 48 + m) * far / width
        sea = np.maximum(sea, width - far)
        deep = np.maximum(deep, along(c, at, 3) * step(1.02, 0.30, far / width + lean))
    r["sea"], r["deep"] = sea, deep
    bx, bz = bend(w, s + 60, (70, 14), (26, 9), (10, 3.2))
    c = curve(t(SPIT))
    far, at, _ = near_line(bx, bz, c)
    r["spit"] = along(c, at, 2) - far
    c = curve(DYKES[n], 2)
    jx, jz = bend(w, s + 70, (90, 7), (30, 1.5))
    far, at, side = near_line(jx, jz, c)
    r["dyke"] = -far
    gate = np.zeros(w.shape, np.float32)
    for g in GATES:
        gx, gz = t([curve(DYKE, 2)[int(g * len(curve(DYKE, 2)))]])[0][:2]
        gate = np.maximum(gate, step(17, 10, np.hypot(jx - gx, jz - gz)))
    r["gate"] = gate
    r["behind"] = np.where(side > 0, far, -far)      # metres behind the dyke, on the land side
    r["mile"] = np.where((at > 0.01) & (at < len(c) - 1.02), at * 2, -1)    # metres along it, -1 beyond its ends
    if n == 0:
        c = curve(WEST_DYKE, 2)
        far, at, side = near_line(jx, jz, c)
        west = far < -r["dyke"]
        r["dyke"] = np.maximum(r["dyke"], -far)
        r["behind"] = np.where(west, np.where(side < 0, far, -far), r["behind"])
        r["mile"] = np.where(west, np.where((at > 0.01) & (at < len(c) - 1.02), at * 2 + 3000, -1), r["mile"])
    hx, hz = t([HALLIG])[0][:2]
    bx, bz = bend(w, s + 80, (50, 10), (18, 6), (7, 2))
    r["hallig"] = HALLIG[2] - np.hypot((bx - hx) * (0.8 if n else 1), (bz - hz) * (1 if n else 0.84))
    r["mound"] = 12 - np.hypot(bx - hx - 3, (bz - hz) * 1.2)
    return r


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    a, b = one_side(w, 0), one_side(w, 1)
    both = {k: np.maximum(a[k], b[k]) for k in a if k not in ("fall", "behind", "mile")}
    first = a["dyke"] >= b["dyke"]
    for k in ("behind", "mile"):
        both[k] = np.where(first, a[k], b[k])
    both["fall"] = np.where(a["ramp"] >= b["ramp"], a["fall"], b["fall"])
    both["path"] = -both["path"]
    both["south"] = a["land"] >= b["land"]
    c = curve(SEASIDE)
    bx, bz = bend(w, SEED + 90, (160, 14), (50, 5))
    far, _, side = near_line(bx, bz, c)
    both["seaside"] = np.where(side < 0, far, -far)  # metres out into the open sea from the beach of the island
    return w, shape(w, both)


def shape(w, r):
    x, z = w.x, w.z
    # ---- The seabed ----
    away = -r["sea"]                                 # metres from the nearest channel
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 2)
    height = 0.12 + 0.66 * step(-4, 110, away) + 0.26 * large + 0.20 * middle
    bank = step(0.10, 0.75, noise(x + 9 * middle, z, 62, SEED + 4, 3, stretch=2.4, turn=38))    # they lie along the current
    height += 0.46 * bank * step(-6, 26, away)
    pool = step(0.42, 0.75, noise(x, z, 30, SEED + 11, 3)) * step(8, 40, away) * (1 - bank)
    height = mix(height, np.minimum(height, -0.25), pool)
    height -= r["deep"] * (1 + 0.14 * large + 0.10 * middle) + 0.35 * step(2, -10, away)
    # Bars under the water, so that a channel is no canal.
    height += 1.5 * step(0.2, 0.8, noise(x, z, 40, SEED + 12, 3, stretch=2.2, turn=35)) * step(2.6, 6.0, r["deep"])

    # ---- Creeks ----
    land = np.maximum(np.maximum(r["land"], r["spit"] - 4), r["hallig"])
    sea = away < -6
    water = creeks(w, land < 5, sea, SEED + 5, wild=1.25, size=34)
    creek = carve(water, 420, 2.3, 1.0, power=0.40, most=11) * step(1.0, -1.5, land) * step(-13, 4, away)
    height -= creek * (0.85 + 0.4 * step(3000, 20000, water))

    # ---- Low land: a salt meadow in front, fields behind the dyke ----
    edge = step(-2.2, 1.6, land)
    behind = np.where(r["land"] > 0, r["behind"] - 10, -9)
    fields = step(0, 6, behind) * step(-4, -13, r["plateau"]) * (r["mile"] >= 0) * (r["dyke"] > -420)
    salt = (1 - fields) * edge * step(3, -3, r["plateau"])
    mwater = creeks(w, (land > -3) & (r["plateau"] < 2), (land > -4) & (land <= -1), SEED + 6, wild=1.7, size=12)
    mcut = carve(mwater, 150, 1.5, 1.05, power=0.36, most=3.2, soft=0.6) * salt
    parcel = farm(r, fields)
    low = mix(2.14 + 0.24 * large + 0.12 * small + 0.02 * np.clip(land, 0, 30) - mcut, 3.22 + 0.10 * large + parcel["lift"], fields)
    height = mix(height, low, edge)

    # ---- The dyke ----
    d = -r["dyke"]
    wall = (5.3 + 0.2 * large) * step(16, 2.6, d) * (1 - r["gate"])
    height = np.where((d < 17) & (r["gate"] < 1), np.maximum(height, wall), height)

    # ---- The plateau, with a broken edge ----
    p = r["plateau"]
    loose = step(-0.1, 0.55, noise(x, z, 52, SEED + 7, 2))         # where the bluff has slumped to a slope
    top = 7.0 + 0.40 * large + 0.10 * middle
    broken = p + 1.8 * noise(x, z, 8, SEED + 8, 3) * step(12, 2, np.abs(p))
    bluff = step(-2.6 - 9 * loose, 1.4, broken)
    ramp = step(-2, 5, r["ramp"])
    low = height
    height = mix(height, top, bluff)
    height = mix(height, mix(top, low, np.clip((r["fall"] - 0.10) / 0.86, 0, 1)), ramp)

    # ---- Dunes: on the sandy islands, and along the open sea ----
    s = r["spit"]
    height = np.maximum(height, mix(height, 1.62 + 0.12 * small + 0.012 * np.clip(s, 0, 40), step(-10, 2, s)))
    belt = np.where(r["south"], -99, -r["seaside"])                # metres inland from the beach of the island
    crest = ridges(x + 9 * middle, z + 7 * small, 30, SEED + 9, octaves=3, stretch=1.9, turn=24)
    heap = 0.7 + 4.9 * np.clip(crest - 0.30, 0, 1) ** 1.35 * 1.35 * (0.75 + 0.5 * large)
    dunes = np.maximum(step(4, 15, s + 5 * middle), step(34, 60, belt + 12 * middle) * step(170, 110, belt + 24 * middle) * step(-6, -26, p))
    dunes *= step(12, 26, d)
    # Hollows between the dunes, blown out down to the damp sand: there a vent has room.
    for hx, hz in [HOLLOW, w.turn([HOLLOW])[0]]:
        dunes *= step(18, 30, np.hypot(x - hx, z - hz) + 3 * small)
    height += dunes * heap * 1.4
    beach = step(-60, 0, belt)
    outer = np.interp(belt, [-400, -120, -40, 0, 40, 60], [-9, -6.5, -2.4, 0.3, 1.9, 2.5]) + 0.7 * step(0.1, 0.8, noise(x, z, 46, SEED + 13, 2, stretch=3, turn=38)) * step(-10, -50, belt)
    height = np.where(r["south"], height, mix(height, outer, step(62, 38, belt)))
    m = r["mound"]
    height = np.maximum(height, np.where(m > -9, 2.0 + 3.2 * step(-9, 4, m), -99))
    r.update(height=height.astype(np.float32), away=away, creek=creek, bank=bank, pool=pool, salt=salt, fields=fields, dunes=dunes, bluff=bluff, ramp_in=ramp, large=large, middle=middle, small=small,
             shore=land, mcut=mcut, belt=belt, wall=wall, crest=crest, parcel=parcel, beach=beach)
    return r


def farm(r, fields):
    """Long fields at right angles to the dyke, each with its own crop, with ditches between them."""
    dice = np.random.default_rng(SEED)
    u, v = r["mile"], r["behind"]
    rows, edges = 120.0, np.concatenate([[-20.0], np.cumsum(dice.uniform(24, 46, 199))])
    row = np.clip(np.floor((v - 14) / rows), 0, 40)
    shift = u + 17 * row
    n = np.searchsorted(edges, shift)
    left, right = edges[np.clip(n - 1, 0, None)], edges[np.clip(n, 0, 199)]
    aside = np.minimum(shift - left, right - shift)
    end = np.minimum(np.mod(v - 14, rows), rows - np.mod(v - 14, rows))
    ditch = step(2.4, 0.4, aside)
    road = step(3.4, 2.4, np.minimum(end, np.abs(v - 17)))
    kind = np.where(r["south"], 0, 57) + n * 7 + row * 13
    return dict(lift=-0.40 * ditch * (1 - road), ditch=ditch * (1 - road), road=road, kind=kind.astype(int), aside=aside, across=shift, deep=v)


def parcels(x, z, size, seed):
    """Fields of old times, each with its own shape: metres to the nearest border, and a number from 0 to 1 for each field."""
    dice = np.random.default_rng(seed)
    gx, gz = np.meshgrid(np.arange(-BEYOND, WIDE + BEYOND + size, size), np.arange(-BEYOND, HIGH + BEYOND + size, size))
    seeds = np.stack([gx.ravel(), gz.ravel()], 1) + dice.uniform(-0.42, 0.42, (gx.size, 2)) * size
    far, who = cKDTree(seeds).query(np.stack([x.ravel(), z.ravel()], 1), k=2)
    a, b = seeds[who[:, 0]], seeds[who[:, 1]]
    border = (far[:, 1] ** 2 - far[:, 0] ** 2) / (2 * np.maximum(np.hypot(*(a - b).T), 1e-3))
    return border.reshape(x.shape).astype(np.float32), dice.random(len(seeds))[who[:, 0]].reshape(x.shape).astype(np.float32)


def hedge(w, r):
    """Metres to the nearest old hedge on the high ground: crooked lines, open around the base."""
    x, z = bend(w, SEED + 300, (60, 9), (20, 2.5))
    far, _ = parcels(x, z, 64, SEED)
    gone = noise(w.x, w.z, 24, SEED + 302, 2) < -0.30
    near = np.minimum(np.hypot(w.x - BASE[0], w.z - BASE[1]), np.hypot(w.x - w.wide + BASE[0], w.z - w.high + BASE[1])) < 52
    return np.where(gone | near | (r["plateau"] < 5) | (r["ramp"] > -16), 99, far)


# ---- Paint ----

def paint(w, r):
    """The colour of each place as from an aeroplane, in linear light, and what it is made of."""
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 20, 2)
    ragged = 0.5 * middle + 0.3 * small + 0.25 * fine
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    # The flats: dark and wet low down, pale where the sand is high and dries.
    dry = step(0.15, 1.35, h + 0.30 * middle + 0.12 * fine)
    pic = lerp(c3("6b6250") * np.ones((*h.shape, 1), np.float32), c3("cfbd99"), dry)
    pic = lerp(pic, c3("7a705a"), 0.55 * step(0.1, 0.8, noise(x, z, 24, SEED + 21, 4)) * (1 - r["bank"]) * step(1.6, 0.6, h))
    # The water that ran off last has drawn fine lines, and ripples catch the light in bands.
    runs = ridges(x, z, 9, SEED + 31, octaves=3, stretch=2.6, turn=-52)
    pic = pic * (1 - 0.30 * step(0.80, 0.98, runs) * step(1.3, 0.7, h))[..., None]
    pic = pic * (1 + 0.16 * noise(x, z, 4.5, SEED + 32, 3, stretch=2.2, turn=35) + 0.10 * noise(x, z, 2.2, SEED + 33, 1))[..., None]
    pic = lerp(pic, c3("e0d2b2"), 0.75 * step(0.55, 0.95, r["bank"] + 0.25 * middle) * step(0.5, 1.1, h))
    # Seagrass and mussel beds, thin and dark, near the creeks.
    beds = step(0.35, 0.72, noise(x, z, 27, SEED + 22, 4)) * step(1.05, 0.5, h) * step(-0.9, -0.1, h)
    pic = lerp(pic, c3("5b5c3a"), 0.62 * beds)
    mussels = step(0.50, 0.75, noise(x, z, 15, SEED + 23, 3)) * step(40, 8, r["away"]) * step(-0.5, 0.0, h) * step(0.9, 0.5, h)
    pic = lerp(pic, c3("35342e"), 0.8 * mussels)
    pic = lerp(pic, c3("4c4638"), 0.70 * step(0.15, 0.8, r["creek"]))
    pic = lerp(pic, c3("5d5a48"), step(0.0, -1.6, h))
    # Salt meadow: samphire red at the edge, then grey-green, purple where the sea lavender grows, straw higher up.
    shore = r["shore"]
    m = lerp(c3("747a48") * np.ones_like(pic), c3("9b9560"), step(-0.1, 0.7, large + ragged))
    m = lerp(m, c3("8a7480"), 0.6 * step(0.25, 0.7, noise(x, z, 33, SEED + 24, 3)))
    m = lerp(m, c3("80604a"), 0.55 * step(5, 0, shore + 4 * middle + 3 * small) * step(-0.3, 0.4, noise(x, z, 21, SEED + 34, 2)))
    m = m * (1 + 0.20 * noise(x, z, 5, SEED + 35, 3) + 0.10 * noise(x, z, 2.3, SEED + 36))[..., None]
    m = lerp(m, c3("5c6a3c"), 0.5 * step(0.05, 0.5, r["mcut"]))
    m = lerp(m, c3("51493a"), step(0.35, 0.8, r["mcut"]))
    pic = lerp(pic, m, r["salt"] * step(-1.2, 1.0, shore + fine))
    # Fields.
    p = r["parcel"]
    crops = np.stack([colour(t) for t in ("858f52", "c0a96c", "68794a", "8d7759", "a59f60", "758650", "bfae55", "929a62", "7c684a", "ccb985")])
    f = crops[p["kind"] * 2654435761 % 4294967296 // 65536 % len(crops)]
    f = f * (1 + 0.10 * np.sin(p["across"] * 2 * np.pi / 3.1) + 0.12 * middle + 0.07 * fine)[..., None]
    f = lerp(f, c3("5a6a3e"), 0.8 * step(3.4, 1.6, p["aside"]))
    f = lerp(f, c3("3d463a"), 0.9 * step(1.6, 0.6, p["aside"]) * (1 - p["road"]))
    f = lerp(f, c3("b3a183"), 0.9 * p["road"])
    pic = lerp(pic, f, r["fields"])
    # High ground: grazed meadows, dry grass, and brown heath with its patches.
    wander = noise(x, z, 9, SEED + 29, 4, rough=0.65)
    g = lerp(c3("5e7440") * np.ones_like(pic), c3("948f58"), step(-0.5, 0.8, 0.8 * large + 0.5 * middle + 0.5 * wander))
    g = lerp(g, c3("7a6a5c"), 0.65 * step(0.15, 0.55, noise(x, z, 46, SEED + 25, 4) + 0.35 * wander))
    g = lerp(g, c3("4a6033"), 0.65 * step(0.20, 0.55, noise(x, z, 26, SEED + 26, 3) + 0.35 * wander))
    g = lerp(g, c3("b0a377"), 0.4 * step(0.50, 0.80, wander + 0.2 * middle))
    g = g * (1 + 0.24 * noise(x, z, 4.2, SEED + 37, 3) + 0.12 * noise(x, z, 2.1, SEED + 38))[..., None]
    plot = parcels(*bend(w, SEED + 300, (60, 9), (20, 2.5)), 64, SEED)[1]
    g = lerp(g, c3("a39a63"), 0.45 * (plot > 0.72)) * (0.88 + 0.24 * np.mod(plot * 7, 1))[..., None]
    # Old hedges divide it, and paths lead from the ramps to the middle.
    g = lerp(g, c3("3c4d2a"), 0.75 * step(1.6, 0.5, hedge(w, r)))
    g = lerp(g, c3("a08a62"), 0.7 * step(3.2, 1.6, r["path"] + 1.5 * fine) * step(-0.75, -0.2, noise(x, z, 12, SEED + 39, 2)))
    bare = step(0.40, 0.75, noise(x, z, 20, SEED + 27, 4)) * step(8, 0, r["plateau"])
    g = lerp(g, c3("a88c60"), np.maximum(0.8 * bare, 0.8 * step(3, 7, r["ramp"] + 7 * ragged + 3 * fine) * step(3, -5, r["plateau"] - 14)))
    high = np.maximum(r["bluff"], r["ramp_in"])
    pic = lerp(pic, g, step(0.5, 0.7, high + 0.35 * fine + 0.25 * small))
    # The dyke is mown and grazed, with a path on top.
    d = -r["dyke"]
    on = step(15, 12, d + 1.5 * fine) * (1 - r["gate"]) * (1 - r["bluff"])
    k = lerp(c3("66803f") * np.ones_like(pic), c3("828f52"), 0.5 + middle)
    k = lerp(k, c3("a99b78"), step(1.7, 1.0, d))
    pic = lerp(pic, k, on)
    # Dunes: white sand on the wind side and the crests, grey-green grass between.
    s = r["spit"]
    sand = np.maximum(step(-9, -1, s + 2 * fine), step(75, 58, r["belt"] + 8 * middle) * (r["belt"] > -80) * (~r["south"]))
    white = lerp(c3("cdbd97") * np.ones_like(pic), c3("ddd0b0"), step(-0.4, 0.5, large + 0.5 * middle)) * (1 + 0.10 * noise(x, z, 5, SEED + 45, 3, stretch=2.5, turn=60))[..., None]
    pic = lerp(pic, white, sand)
    grass = r["dunes"] * step(-0.10, 0.50, noise(x, z, 17, SEED + 28, 4) + 0.25 * large - 0.35 * step(0.70, 0.97, r["crest"]) + 0.16 + 0.004 * np.clip(r["belt"], -99, 120))
    pic = lerp(pic, lerp(c3("9c9a72") * np.ones_like(pic), c3("7d8458"), 0.5 + ragged), 0.92 * grass)
    pic = lerp(pic, lerp(c3("72864a") * np.ones_like(pic), c3("8f9760"), 0.5 + middle), step(-12, -2, r["mound"]))
    # Steep ground is bare: reddish loam, with grass where it has slumped.
    steep = step(0.42, 0.80, slope(blur(h, 0.8)) + 0.12 * fine) * step(1.2, 2.2, h) * step(12, 18, d)
    pic = lerp(pic, lerp(c3("a07a52") * np.ones_like(pic), c3("7f6a50"), 0.5 + small), 0.9 * steep * (1 - r["dunes"]))
    pic *= (1 + 0.10 * middle + 0.06 * fine + 0.05 * large)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep)


def aerial(h, pic, level):
    """What it will look like from high above."""
    d = level - h
    water = np.stack([np.interp(d, [0, .4, 1.3, 3, 8], c) for c in ([.17, .10, .03, .012, .005], [.22, .19, .11, .06, .03], [.20, .19, .14, .09, .07])], -1)
    cover = (np.interp(d, [0, .05, .8, 2], [0, .30, .8, 1]) * (d > 0))[..., None]
    shade = np.clip(1 - 0.25 * (blur(h, 5) - h), 0.6, 1.1)
    lit = light(h, strong=1.3) * shade
    return (np.clip(mix(pic * lit[..., None], water, cover) * 1.25, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)


# ---- What the rules get ----

def ground(w, r):
    """The kind of ground of each cell."""
    kind = np.full((w.high // 2, w.wide // 2), KINDS.index("sand"), np.uint8)
    h = cells(r["height"], w)
    share = lambda f: cells(f.astype(np.float32), w)
    wet = share(step(0.72, 0.42, r["height"] + 0.22 * r["middle"] - 0.5 * r["bank"]))
    kind[(wet > 0.5) | (h < 0)] = KINDS.index("mud")
    kind[share(r["salt"]) > 0.5] = KINDS.index("meadow")
    kind[share(r["fields"]) > 0.5] = KINDS.index("field")
    kind[(share(r["bluff"]) > 0.6) | (share(r["dyke"]) > -14) | (share(r["mound"]) > -6)] = KINDS.index("grass")
    kind[(share(r["dunes"]) > 0.35)] = KINDS.index("dune")
    kind[(share(r["ramp"]) > 3) & (share(r["fall"]) > 0.08) & (share(r["fall"]) < 0.96)] = KINDS.index("road")
    return h, kind


def plan(w, h, kind):
    turned = lambda p: w.turn([p])[0]
    percent = np.array([int(row.split(",")[4]) for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:]])[kind]
    fair = Fair(h, percent, [BASE, turned(BASE)], [FLEET, turned(FLEET)])
    print(f"base to base {fair.ways[0][0][int(turned(BASE)[1] // 2), int(turned(BASE)[0] // 2)]:.0f} s at Ebb")
    flats, dry, deep = fair.room(0.15, 1.5, 15), fair.room(1.9, 99, 9), nd.distance_transform_edt(h < -1.6) * 2 > 12
    vents = []
    for names, places, fits, kinds in ((("Heath Vent", "Island Vent"), [(98, 408)], dry, (0,)), (("West Channel Vent", "East Channel Vent"), [(40, 214)], deep, (1,)), (("Polder Vent", "Village Vent"), [(306, 531)], dry, (0,)),
                                       (("South Flats Vent", "North Flats Vent"), [(306, 340), (338, 356), (276, 288)], flats, (0, 1)), (("West Dune Vent", "East Dune Vent"), [HOLLOW], fair.room(1.4, 3.0, 7), ())):
        found = [fair.pair(p, fits, kinds=kinds) for p in places]
        print(names[0], [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        vents.append({"names": names, "places": [f[0] for f in found]})
    salvage = []
    for places in ([(300, 296), (318, 250), (250, 280)], [(222, 66), (236, 104), (150, 14)]):
        found = [fair.pair(p, fair.room(0.15, 1.5, 9)) for p in places]
        print("salvage", [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        salvage.append([f[0] for f in found])
    mm = lambda p: [int(p[0] * 1000), int(p[1] * 1000)]
    start = lambda t: {"land": mm(t(BASE)), "sea": mm(t(FLEET)), "harbour": mm(t(YARD)), "front": mm(t(FRONT)), "landReach": 42, "seaReach": 24}
    write_plan(NAME, {
        "title": "Wadden Sea", "about": "The North Sea coast. The mainland with its fields behind the dyke in the south-west, a dune island in the north-east, and between them a sea that comes and goes.",
        "practice": False, "mirror": False, "starts": [start(lambda p: p), start(turned)], "vents": vents, "salvage": salvage,
        "lands": [["Tidal flats", "Sand is fast, mud is slow for tanks. All of it is sea at Flood."], ["Salt meadow", "Never deep, but soft: tanks slow down."], ["Fields behind the dyke", "The dyke hides you from the flats. A gate leads through."],
                  ["Dune islands", "Loose sand is slow. The crests hide you and see far."], ["Deep channels", "Ships sail at every tide, up to the harbours."]]})


def stuff(r, paint_):
    """How much of each material lies at each place, for the look from near."""
    h, small = r["height"], r["small"]
    dry = step(0.25, 0.95, h + 0.3 * r["middle"] + 0.12 * small)
    share = {"mud": 1 - dry, "ripples": dry * (1 - step(0.75, 1.3, h)), "sand": dry * step(0.75, 1.3, h)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("meadow", r["salt"] * (1 - step(0.4, 0.8, r["mcut"])))
    lay("soil", r["fields"])
    lay("grass", np.maximum(step(0.5, 0.9, np.maximum(r["bluff"], r["ramp_in"])), step(15, 12, -r["dyke"]) * (1 - r["gate"])))
    lay("sand", np.maximum(step(-9, -1, r["spit"]), step(75, 58, r["belt"]) * (~r["south"])))
    lay("meadow", 0.8 * r["dunes"] * step(-0.1, 0.4, r["middle"]))
    lay("soil", 0.8 * step(4, 12, r["ramp"]))
    lay("rock", paint_["steep"] * (1 - r["dunes"]))
    return share


def things(w, r):
    """Plants, stones and houses. Big ones stay on the edge of the high ground and outside the map."""
    dice = np.random.default_rng(SEED + 9)
    x, z, h, p = w.x, w.z, r["height"], r["plateau"]
    out_ = w.outside > 4
    flat = slope(blur(h, 1.5)) < 0.22
    clear = r["ramp"] < -4                                      # nothing stands in the way up
    grove = noise(x, z, 34, SEED + 40, 3)
    edge = (p > 0.5) & (p < 6.5) & flat & clear
    forest = out_ & (r["belt"] > 95) & (r["belt"] < 330) & (h > 3.2) & (~r["south"]) & (r["fields"] < 0.1) & (p < -8)
    wood = out_ & r["south"] & (p > 2) & (grove > 0.12)
    all_ = []
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("pine", np.where(forest, step(-0.25, 0.15, grove), 0) + np.where(wood, 0.9, 0), 26000, (0.9, 1.7), 0.15, gap=3.6)
    add("pine", np.where(edge, 0.9 * step(-0.12, 0.15, grove), 0), 60000, (0.9, 1.5), 0.15, gap=3.2)
    line = hedge(w, r)
    add("shrub", np.where(line < 1.1, 0.9, 0), 260000, (0.45, 1.0), 0.05, gap=1.5)
    add("pine", np.where(line < 1.0, 0.10, 0), 160000, (0.7, 1.2), 0.15, gap=7)
    add("shrub", np.where(edge | (r["mound"] > -4), 0.35, 0) + 0.30 * r["dunes"] * flat + np.where(r["salt"] > 0.8, 0.012, 0), 60000, (0.5, 1.2), 0.05, gap=2)
    add("shrub", 0.5 * r["dunes"] + np.where((r["salt"] > 0.8) & flat, 0.16, 0) + np.where((r["bluff"] > 0.9) & flat & clear, 0.05 + 0.25 * step(0.2, 0.5, grove), 0), 90000, (0.20, 0.42), 0.02)
    foot = (p < 1) & (p > -9) & (h > 1.2) & clear & (r["fields"] < 0.5)
    add("boulder", np.where(foot & ~flat, 0.30 * step(0.0, 0.5, noise(x, z, 14, SEED + 42)), 0), 60000, (0.25, 0.8), 0.35, power=2, gap=1.6)
    add("stone", np.where(foot, 0.5, 0) + np.where((h > -0.6) & (h < 1.7) & (r["away"] < 60), 0.10 * step(0.3, 0.7, noise(x, z, 15, SEED + 23, 3)), 0) + np.where(p > 2, 0.012, 0), 110000, (0.15, 0.55), 0.05, power=2.5)
    # The harbours have a stone foot against the ships' waves.
    quay = (r["land"] > -6) & (r["land"] < -1.5) & (r["away"] < 26)
    add("stone", np.where(quay, 0.8, 0), 60000, (0.3, 0.8), 0.15, power=1.5)
    # Beyond the map: farms, a village by the lighthouse, wrecks.
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    for fx, fz in ((250, 640), (336, 694), (120, 610), (470, 756), (-60, 330), (-210, 300)):
        for n in range(3):
            put("fishing-hut", fx + dice.uniform(-9, 9), fz + dice.uniform(-9, 9), dice.uniform(1.2, 1.7), dice.uniform(0, 6.28), 0.2)
        for n in range(16):
            a = dice.uniform(0, 6.28)
            put("pine" if n % 3 else "shrub", fx + 19 * np.cos(a) + dice.uniform(-3, 3), fz + 17 * np.sin(a) + dice.uniform(-3, 3), dice.uniform(0.9, 1.5), a, 0.15)
    for n in range(15):
        put("fishing-hut", 330 + 13 * (n % 5) + dice.uniform(-3, 3), -46 - 14 * (n // 5) + 5 * (n % 5) + dice.uniform(-3, 3), dice.uniform(1.1, 1.6), 0.4 + dice.choice([0, 1.57]) + dice.uniform(-.2, .2), 0.2)
    put("lighthouse", 420, -120, 1.5, 0.4, 0.3)
    put("lighthouse", -96, 260, 1.2, 2.4, 0.3)
    put("shipwreck", -120, -60, 1.3, 2.1, 1.4)
    put("shipwreck", 760, 680, 1.2, 0.7, 1.2)
    put("shipwreck", 240, -248, 1.4, 1.1, 1.2)
    return all_


if __name__ == "__main__":
    import pickle
    import sys
    from pathlib import Path
    from PIL import Image
    import land
    from pack import *
    land.GRID = 1 if "full" in sys.argv else 2
    # "again" takes the land of the last run and only paints and places anew.
    store = Path(sys.argv[1]) / f"{NAME}-{land.GRID}.pickle"
    w, r = pickle.loads(store.read_bytes()) if "again" in sys.argv else build()
    store.write_bytes(pickle.dumps((w, r)))
    h = r["height"]
    edge = BEYOND // land.GRID
    inside = h[edge:-edge, edge:-edge]
    print(f"dry at Ebb {np.mean(inside > 0):.0%}, dry at Flood {np.mean(inside > FLOOD):.0%}, safe for tanks {np.mean(inside > SAFE):.0%}, deep {np.mean(inside < SAIL):.0%}")
    pic, more = paint(w, r)
    rules, kind = ground(w, r)
    plan(w, rules, kind)
    if land.GRID == 1:
        write_land(NAME, rules, kind)
        lit = pic * (light(h, strong=1.3) * 1.25)[..., None]
        write_card(NAME, rules, np.stack([cells(lit[..., c], w) for c in range(3)], -1))
        print(write_view(NAME, h, pic, stuff(r, more), things(w, r)))
    for level in (0, 3):
        Image.fromarray(aerial(h, pic, level)).save(f"{sys.argv[1]}/{NAME}-{level}.png")
