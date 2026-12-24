"""
Wadden Sea, after Germany's North Sea coast. The mainland with its fields behind the dyke lies in the south-west, an
island with dunes and a beach on the open sea in the north-east. The sea comes in from both ends of the basin between
them, and in the middle the flats are highest: there people cross on foot when the water is gone. On the map itself the
two sides are the same land turned half around, but every shore, creek, dune and field is drawn anew for each.
"""
from land import *

WIDE, HIGH = 640, 576
SEED = 41

# Everything here is drawn for the side in the south-west and turned for the other one.
BASE = (180, 388)
PLATEAU = [(40, 350), (95, 324), (150, 313), (206, 320), (250, 344), (275, 386), (268, 432), (236, 470), (180, 492), (120, 484), (60, 500), (-40, 520), (-160, 500), (-210, 420), (-100, 372)]
RAMPS = [[(206, 356), (228, 326), (256, 288)], [(238, 410), (272, 417), (314, 426)], [(196, 462), (201, 492), (208, 530)]]
SHORE = [(-90, 226), (10, 258), (80, 294), (150, 298), (215, 300), (268, 330), (303, 384), (320, 440), (352, 492), (404, 526), (452, 566)]
DYKE = [(300, 424), (318, 462), (352, 508), (404, 544), (440, 576)]
GATES = [0.36]
CHANNEL = [(-84, 112, 48, 6.4), (0, 172, 43, 5.8), (66, 226, 44, 5.4), (136, 243, 46, 5.2), (190, 224, 34, 4.8), (222, 186, 27, 4.2), (238, 152, 20, 3.0), (246, 132, 10, 1.6)]
ARMS = [[(120, 214, 26, 4.4), (134, 176, 17, 2.8), (164, 150, 12, 1.7), (176, 126, 6, 0.9)], [(204, 206, 20, 3.4), (240, 214, 12, 2.0), (262, 206, 6, 1.0)], [(20, 196, 20, 3.6), (30, 150, 12, 2.0), (22, 128, 6, 1.0)]]
SPIT = [(-60, 52, 14), (-14, 68, 28), (40, 92, 34), (92, 100, 27), (128, 92, 12)]
HALLIG = (285, 238, 25)

# Beyond the map each side is its own.
SHORES = [[(-520, 130), (-300, 176), (-180, 196), *SHORE, (520, 634), (610, 700), (760, 740), (1100, 860)],
          [(1100, 130), (900, 300), (820, 372), *[(WIDE - a, HIGH - b) for a, b in SHORE], (132, -46), (70, -120), (36, -190), (60, -240), (150, -270)]]
CLOSING = [[(1100, 1200), (-600, 1200)], [(300, -300), (470, -262), (600, -190), (720, -96), (840, 0), (980, 84), (1100, 110)]]
CHANNELS = [[(-420, -70, 74, 8), (-300, -20, 66, 7.5), (-180, 46, 56, 7), *CHANNEL], [(1060, 700, 78, 8), (930, 612, 66, 7.4), (820, 540, 56, 7), *[(WIDE - a[0], HIGH - a[1], a[2], a[3]) for a in CHANNEL]]]
DYKES = [[*DYKE, (500, 640), (590, 712), (760, 756), (1000, 846)], [*[(WIDE - a, HIGH - b) for a, b in DYKE], (156, -40), (120, -96)]]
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
    r["mile"] = at * 2                               # metres along it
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
    fields = step(0, 6, behind) * step(-4, -13, r["plateau"]) * (r["dyke"] > -330)
    salt = (1 - fields) * edge * step(3, -3, r["plateau"])
    mwater = creeks(w, (land > -3) & (r["plateau"] < 2), (land > -4) & (land <= -1), SEED + 6, wild=1.7, size=12)
    mcut = carve(mwater, 150, 1.5, 1.05, power=0.36, most=3.2, soft=0.6) * salt
    parcel = farm(r, fields)
    low = mix(2.12 + 0.30 * large + 0.12 * small + 0.02 * np.clip(land, 0, 30) - mcut, 2.72 + 0.12 * large + parcel["lift"], fields)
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
    height = mix(height, top, bluff)
    height = mix(height, mix(top, 2.2 + 0.0 * height, step(0.14, 0.95, r["fall"])), ramp)

    # ---- Dunes: on the sandy islands, and along the open sea ----
    s = r["spit"]
    height = np.maximum(height, mix(height, 1.62 + 0.12 * small + 0.012 * np.clip(s, 0, 40), step(-10, 2, s)))
    belt = np.where(r["south"], -99, -r["seaside"])                # metres inland from the beach of the island
    crest = ridges(x + 9 * middle, z + 7 * small, 30, SEED + 9, octaves=3, stretch=1.9, turn=24)
    heap = 0.7 + 4.9 * np.clip(crest - 0.30, 0, 1) ** 1.35 * 1.35 * (0.75 + 0.5 * large)
    dunes = np.maximum(step(7, 20, s + 6 * middle), step(34, 60, belt + 12 * middle) * step(170, 110, belt + 24 * middle) * step(-6, -26, p))
    dunes *= step(12, 26, d)
    height += dunes * heap * 1.15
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
    rows, edges = 120.0, np.cumsum(dice.uniform(24, 46, 400))
    row = np.clip(np.floor((v - 14) / rows), 0, 40)
    shift = u + 17 * row
    n = np.searchsorted(edges, shift)
    left, right = edges[np.clip(n - 1, 0, None)], edges[np.clip(n, 0, 399)]
    aside = np.minimum(shift - left, right - shift)
    end = np.minimum(np.mod(v - 14, rows), rows - np.mod(v - 14, rows))
    ditch = np.maximum(step(2.0, 0.7, aside), 0.0)
    road = step(3.4, 2.4, np.minimum(end, np.abs(v - 17)))
    kind = np.where(r["south"], 0, 57) + n * 7 + row * 13
    return dict(lift=-0.75 * ditch * (1 - road), ditch=ditch * (1 - road), road=road, kind=kind.astype(int), aside=aside, across=shift, deep=v)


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
    m = lerp(m, c3("8c5744"), 0.75 * step(9, 1, shore + 5 * middle + 2 * fine))
    m = lerp(m, c3("5c6a3c"), 0.5 * step(0.05, 0.5, r["mcut"]))
    m = lerp(m, c3("51493a"), step(0.35, 0.8, r["mcut"]))
    pic = lerp(pic, m, r["salt"] * step(-1.2, 1.0, shore + fine))
    # Fields.
    p = r["parcel"]
    crops = np.stack([colour(t) for t in ("7f8f45", "c4ab66", "5f7c38", "8a7053", "a9a255", "6d8a3e", "c9b742", "8f9b52", "77603f", "d0ba7c")])
    f = crops[p["kind"] * 2654435761 % 4294967296 // 65536 % len(crops)]
    f = f * (1 + 0.10 * np.sin(p["across"] * 2 * np.pi / 3.1) + 0.12 * middle + 0.07 * fine)[..., None]
    f = lerp(f, c3("4a5c30"), 0.85 * step(3.4, 1.6, p["aside"]))
    f = lerp(f, c3("2f3b33"), p["ditch"])
    f = lerp(f, c3("b3a183"), 0.9 * p["road"])
    pic = lerp(pic, f, r["fields"])
    # High ground: meadows, dry grass and heath.
    g = lerp(c3("6f8440") * np.ones_like(pic), c3("a59c5c"), step(-0.35, 0.75, 0.8 * large + 0.6 * middle))
    g = lerp(g, c3("7c6a66"), 0.55 * step(0.30, 0.70, noise(x, z, 38, SEED + 25, 4)))
    g = lerp(g, c3("55702f"), 0.6 * step(0.25, 0.65, noise(x, z, 22, SEED + 26, 3)))
    bare = step(0.40, 0.75, noise(x, z, 20, SEED + 27, 4)) * step(8, 0, r["plateau"])
    g = lerp(g, c3("b69a6c"), np.maximum(0.8 * bare, 0.75 * step(4, 12, r["ramp"] + 6 * ragged) * step(3, -5, r["plateau"] - 14)))
    high = np.maximum(r["bluff"], r["ramp_in"])
    pic = lerp(pic, g, step(0.5, 0.9, high + 0.2 * fine))
    # The dyke is mown and grazed, with a path on top.
    d = -r["dyke"]
    on = step(15, 12, d + 1.5 * fine) * (1 - r["gate"]) * (1 - r["bluff"])
    k = lerp(c3("71904a") * np.ones_like(pic), c3("8fa35a"), 0.5 + middle)
    k = lerp(k, c3("bcae8c"), step(1.7, 1.0, d))
    pic = lerp(pic, k, on)
    # Dunes: white sand on the wind side and the crests, grey-green grass between.
    s = r["spit"]
    sand = np.maximum(step(-9, -1, s + 2 * fine), step(75, 58, r["belt"] + 8 * middle) * (r["belt"] > -80) * (~r["south"]))
    pic = lerp(pic, c3("dfd2b4"), sand)
    grass = r["dunes"] * step(-0.15, 0.40, noise(x, z, 17, SEED + 28, 4) + 0.3 * large + 0.12)
    pic = lerp(pic, lerp(c3("8b9160") * np.ones_like(pic), c3("6c7a45"), 0.5 + ragged), 0.92 * grass)
    pic = lerp(pic, lerp(c3("72864a") * np.ones_like(pic), c3("8f9760"), 0.5 + middle), step(-12, -2, r["mound"]))
    # Steep ground is bare: reddish loam, with grass where it has slumped.
    steep = step(0.42, 0.80, slope(blur(h, 0.8)) + 0.12 * fine) * step(1.2, 2.2, h) * (1 - on)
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


if __name__ == "__main__":
    import sys
    from PIL import Image
    w, r = build()
    h = r["height"]
    inside = h[BEYOND:-BEYOND, BEYOND:-BEYOND]
    print(f"dry at Ebb {np.mean(inside > 0):.0%}, dry at Flood {np.mean(inside > FLOOD):.0%}, safe for tanks {np.mean(inside > SAFE):.0%}, deep {np.mean(inside < SAIL):.0%}")
    pic, _ = paint(w, r)
    for level in (0, 3):
        Image.fromarray(aerial(h, pic, level)).save(f"{sys.argv[1]}/wadden-{level}.png")
