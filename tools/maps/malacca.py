"""
Strait of Malacca, after the coast of Malaysia. A deep strait full of ships between two shores of mangrove and jungle, with
limestone towers standing in the lagoons. Coral reefs close the strait in two places at Ebb: there tanks wade across, and
ships have to wait. This is a map for fleets, hovercraft and soldiers; tanks need the few paths.
"""
import draw
from land import *
from pack import KINDS, ROOT, write_plan

NAME = "malacca"
WIDE, HIGH = 640, 576
SEED = 133
LOOK = {"sun": [-58, -70], "sun_colour": "fff1d6", "sun_energy": 2.1, "sky_top": "4f86b0", "sky_horizon": "d3e2e0", "exposure": 0.92, "saturation": 1.04, "water": [1.15, 1.25, 1.12]}

# Drawn for the side in the west and turned for the other one.
BASE = (136, 330)
FLEET = (152, 214)
YARD = (160, 246)
FRONT = (182, 340)
PLATEAU = [(20, 290), (80, 272), (140, 280), (190, 294), (210, 334), (198, 380), (152, 404), (92, 412), (30, 400), (-14, 350)]
RAMPS = [[(184, 326), (214, 312), (252, 300)], [(166, 380), (188, 404), (206, 440)], [(60, 380), (44, 410), (40, 446)]]
SHORE = [(-60, 40), (-10, 76), (44, 100), (78, 142), (96, 196), (132, 272), (186, 280), (222, 262), (252, 282), (262, 330), (248, 384), (262, 436), (296, 478), (318, 530), (330, 586)]
RIVER = [(-560, 420, 9, 1.8), (-430, 330, 10, 2.0), (-330, 372, 11, 2.0), (-240, 296, 13, 2.4), (-150, 316, 15, 2.6), (-50, 268, 17, 3.2), (24, 244, 20, 4.0), (76, 226, 27, 4.8), (128, 240, 36, 5.2), (166, 238, 40, 5.6), (204, 214, 44, 6), (236, 180, 50, 6.6)]
STRAIT = [(-60, -140, 120, 10), (60, -40, 104, 9), (150, 60, 88, 8.4), (228, 150, 74, 7.6), (286, 226, 62, 7), (320, 288, 58, 6.6)]
# Reefs that close the strait at Ebb: middle, half width.
REEFS = [[(236, 296, 20), (268, 268, 26), (300, 250, 25), (334, 226, 26), (372, 200, 24), (398, 178, 20)], [(70, 88, 17), (112, 60, 22), (150, 40, 20)], [(276, 420, 20), (308, 400, 23), (330, 372, 15)], [(312, 456, 24), (344, 470, 30), (372, 494, 26), (384, 522, 18)]]
TOWERS = [(286, 300, 17, 19), (344, 190, 14, 16), (108, 96, 15, 18), (212, 236, 9, 12), (318, 432, 13, 17)]     # x, z, radius, height
HILLS = [(16, 190, 50, 11), (6, 500, 56, 12), (214, 552, 40, 10)]
# The roads and the plantation of palms in rows: first in the west, then in the east. Each shore has its own.
PATHS = [[[(150, 344), (184, 326), (214, 312), (252, 300)], [(150, 356), (166, 380), (188, 404), (206, 440), (236, 470), (262, 520), (270, 600)], [(100, 360), (60, 380), (44, 410), (40, 446), (84, 500), (140, 516), (200, 490), (236, 470)], [(40, 446), (-20, 470), (-120, 440)]],
         [[(490, 232), (456, 250), (426, 264), (388, 276)], [(490, 220), (474, 196), (452, 172), (434, 136), (404, 106), (386, 62), (398, 10), (380, -60)],
          [(540, 216), (580, 196), (596, 166), (602, 128), (612, 88), (596, 44), (606, -20), (590, -90)], [(434, 136), (468, 118), (512, 124), (556, 108), (604, 112)], [(612, 88), (680, 70), (770, 96)]]]
VENTS = [(72, 344), (222, 474), (62, 132)]
ESTATE = [[(84, 430), (160, 424), (206, 452), (190, 500), (120, 496), (70, 470)], [(440, 84), (486, 96), (530, 100), (578, 86), (572, 44), (548, 14), (506, 34), (462, 26), (430, 48)]]

SHORES = [[(-520, -160), (-380, -60), (-240, -20), (-140, 20), *SHORE, (300, 680), (350, 760), (300, 900)],
          [(1160, 760), (1000, 640), (880, 610), (780, 556), *[(WIDE - a, HIGH - b) for a, b in SHORE], (360, -100), (300, -190), (360, -330)]]
CLOSING = [[(260, 1300), (-900, 1300), (-900, -160)], [(420, -700), (1500, -700), (1500, 760)]]
FELLS = [[(-80, 160, 70, 17), (-120, 330, 80, 20), (-90, 540, 74, 18), (60, 640, 90, 22), (-240, 420, 100, 26), (-200, 640, 90, 24), (180, 700, 70, 16), (-260, 180, 80, 20)],
         [(730, 420, 74, 18), (760, 260, 84, 21), (720, 60, 70, 17), (590, -70, 86, 22), (880, 180, 100, 26), (840, -60, 90, 24), (470, -130, 66, 16), (900, 400, 80, 20)]]
FAR_TOWERS = [(-40, -30, 20, 24), (10, -80, 14, 18), (-110, -90, 24, 28), (-190, -60, 17, 20), (180, -110, 19, 22), (690, 590, 22, 26), (650, 640, 15, 19), (760, 650, 24, 28), (850, 700, 18, 22), (470, 690, 20, 23), (420, 730, 13, 16)]


def one_side(w, n):
    s = SEED + 1000 * n
    t = (lambda p: w.turn(p)) if n else (lambda p: list(p))
    x, z = w.x, w.z
    r = {}
    bx, bz = bend(w, s + 10, (140, 20), (46, 13), (17, 5), (6, 1.6))
    r["land"] = area(bx, bz, SHORES[n] + CLOSING[n])
    bx, bz = bend(w, s + 20, (90, 9), (32, 7), (12, 3), (5, 1.2))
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
    jx, jz = bend(w, s + 35, (60, 8), (20, 2.5))
    for line in PATHS[n]:
        path = np.minimum(path, near_line(jx, jz, curve([(*p, 0) for p in line], 3))[0])
    r["path"] = -path
    sea, deep = np.full(w.shape, -999, np.float32), np.zeros(w.shape, np.float32)
    for m, line in enumerate((RIVER, STRAIT)):
        bx, bz = bend(w, s + 40 + 10 * m, (110, 14), (36, 7), (13, 2.5))
        c = curve(t(line))
        far, at, side = near_line(bx, bz, c)
        width = along(c, at, 2) * (1 + 0.14 * noise(x, z, 70, s + 45 + m))
        sea = np.maximum(sea, width - far)
        deep = np.maximum(deep, along(c, at, 3) * step(1.02, 0.42, far / width))
        if m == 0:
            r["river"] = np.where(at < len(c) - 1.01, width - far, -999)
    r["sea"], r["deep"] = sea, deep
    reef = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, s + 60, (54, 13), (20, 8), (8, 3))
    for line in REEFS:
        c = curve(t(line))
        far, at, _ = near_line(bx, bz, c)
        reef = np.maximum(reef, along(c, at, 2) - far)
    r["reef"] = reef
    # Limestone towers: steep on all sides, worn hollow at the foot, a cap of jungle on top.
    tower = np.zeros(w.shape, np.float32)
    bx, bz = bend(w, s + 70, (26, 7), (10, 3.4), (4, 1.2))
    for tx, tz, radius, top in t(TOWERS) + ([(a, b, c, d) for a, b, c, d in FAR_TOWERS] if n == 0 else []):
        far = np.hypot(bx - tx, bz - tz)
        tower = np.maximum(tower, top * step(radius * 1.02, radius * 0.60, far) ** 0.7 * (1 + 0.10 * noise(x, z, 7, s + 75, 2)))
    r["tower"] = tower
    hill = np.zeros(w.shape, np.float32)
    bx, bz = bend(w, s + 80, (80, 26), (30, 10), (11, 3))
    for hx, hz, radius, top in t(HILLS) + FELLS[n]:
        hill = np.maximum(hill, top * step(radius, radius * 0.1, np.hypot(bx - hx, bz - hz)))
    r["hill"] = hill
    bx, bz = bend(w, s + 85, (60, 5))
    r["estate"] = area(bx, bz, ESTATE[n], soft=False)
    return r


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    a, b = one_side(w, 0), one_side(w, 1)
    r = {k: np.maximum(a[k], b[k]) for k in a if k != "fall"}
    r["fall"] = np.where(a["ramp"] >= b["ramp"], a["fall"], b["fall"])
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    land, reef, p = r["land"], r["reef"], r["plateau"]
    # ---- The seabed: sand that falls away to the strait, coral heads in the shallows ----
    away = -land
    height = np.interp(away, [-10, 0, 14, 60, 140, 280], [1.2, 0.35, -0.5, -1.2, -2.1, -4.6]) + 0.45 * middle * step(6, 30, away) + 0.3 * large
    height -= r["deep"] * (1 + 0.10 * large) * step(-40, 0, r["sea"])
    heads = step(0.30, 0.62, noise(x, z, 19, SEED + 4, 3)) * step(8, 24, away) * step(-6, -1, height + 3.2) * step(-5.5, -3.4, height)
    height = np.maximum(height, mix(height, -0.7 + 0.3 * small, heads))
    # Reefs: at Ebb the sea stands half a metre deep over them, and in places they lie dry.
    top = -0.18 + 0.42 * noise(x, z, 34, SEED + 5, 3) + 0.22 * small
    height = mix(height, np.maximum(height, np.maximum(top, -0.72)), step(-9, 2, reef))
    # Sand cays on the reefs.
    cay = step(0.36, 0.62, noise(x, z, 46, SEED + 6, 2)) * step(4, 14, reef)
    height = np.maximum(height, mix(height, 0.95 + 0.2 * small, cay))

    # ---- Mangrove: mud between the lines of Ebb and Flood, cut by creeks ----
    fringe = np.clip(34 + 44 * noise(x, z, 105, SEED + 13, 2) + 10 * middle, 12, 92)
    beach = step(0.20, 0.42, noise(x, z, 90, SEED + 7, 2)) * step(0, 6, -r["river"] + 26)       # open sand here and there
    grown = step(-3, 3, land) * step(fringe + 4, fringe - 4, land) * (1 - beach)
    mud = 0.62 + 0.55 * step(0, 26, land) + 0.10 * small
    low = np.where(land > 0, mix(mud, 1.0 + 0.05 * np.clip(land, 0, 40), beach), height)
    height = mix(height, low, step(-4, 3, land))
    water = creeks(w, (land > -2) & (land < fringe + 6), (land > -4) & (land <= -1), SEED + 8, wild=1.9, size=15)
    cut = carve(water, 170, 1.9, 1.3, power=0.38, most=5, soft=0.7) * grown
    height -= cut
    inland = 3.35 + 0.35 * large + 0.35 * middle + 0.12 * small
    height = mix(height, inland, step(fringe - 3, fringe + 12, land))
    # ---- Hills, river, towers ----
    hill = r["hill"] * step(fringe, fringe + 26, land) * step(-2, -16, p)
    ribs = ridges(x, z, 26, SEED + 9, octaves=3)
    hill = hill * (0.78 + 0.30 * blur(ribs, 2.5))
    height = height + hill
    river = step(-7, 5, r["river"] + 2.5 * middle)
    height = mix(height, np.minimum(height, -np.maximum(r["deep"], 1.6)), river)
    # ---- The plateau ----
    high = 7.1 + 0.4 * large + 0.1 * middle
    loose = step(-0.1, 0.5, noise(x, z, 48, SEED + 10, 2))
    broken = p + 2.0 * noise(x, z, 9, SEED + 11, 3) * step(12, 2, np.abs(p))
    bluff = step(-2.6 - 9 * loose, 1.4, broken)
    ramp = step(-2, 5, r["ramp"])
    under = height
    height = mix(height, high, bluff)
    height = mix(height, mix(high, np.maximum(under, 0.3), np.clip((r["fall"] - 0.10) / 0.86, 0, 1)), ramp)
    even, on = blur(height, 6), step(7, 4, -r["path"]) * (land > 3)
    height = mix(height, even, on * (1 - ramp) * (1 - (np.abs(bluff - 0.5) < 0.45)))
    height = np.where(r["tower"] > 0.15, np.maximum(height, np.maximum(height * 0.3, 0.2) + r["tower"]), height)
    height = pads(w, height, VENTS)
    estate = (r["estate"] > 0) & (p < -8) & (r["ramp"] < -3) & (land > fringe + 10)
    clear = (p < -5) & (r["ramp"] < -4) & (r["path"] < -8) & (r["river"] < -9) & (land > fringe + 2) & ~estate & (np.minimum.reduce([np.hypot(x - a, z - b) for a, b in [*VENTS, *w.turn(VENTS)]]) > 24)
    glade = step(0.46, 0.60, -shared(w, -noise(x, z, 52, SEED + 12, 2), clear, BASE, -0.53))       # as much jungle around both bases
    r.update(height=height.astype(np.float32), hill=hill, bluff=bluff, ramp_in=ramp, large=large, middle=middle, small=small, cut=cut, heads=heads, cay=cay, beach=beach, fringe=fringe, river_in=river,
             mangrove=(grown * step(0.5, 0.2, cut) * (1 - ramp) * (r["path"] < -6) * (bluff < 0.2)).astype(np.float32), jungle=(clear * (1 - glade)).astype(np.float32), estate_in=estate, on_path=on)
    return w, r


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land = r["large"], r["middle"], r["small"], r["land"]
    fine = noise(x, z, 3.6, SEED + 20, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    # Pale coral sand under clear water, seagrass and coral on it.
    pic = lerp(c3("8f8a6c") * np.ones((*h.shape, 1), np.float32), c3("e3d6b4"), step(-3.2, 0.6, h + 0.5 * middle))
    pic = lerp(pic, c3("5c6b45"), 0.65 * step(0.22, 0.60, noise(x, z, 26, SEED + 21, 4)) * step(0.2, -0.6, h))
    coral = np.maximum(step(-3, 4, r["reef"]), r["heads"]) * step(0.9, 0.3, h) * step(-2.4, -1.2, h)
    pattern = noise(x, z, 6, SEED + 22, 4, rough=0.65)
    pic = lerp(pic, lerp(c3("8a6f52") * np.ones_like(pic), c3("b99a6e"), step(-0.5, 0.6, pattern)), 0.85 * coral)
    pic = lerp(pic, c3("5a5844"), 0.6 * coral * step(0.25, 0.6, noise(x, z, 11, SEED + 23, 3)))
    pic = lerp(pic, c3("ecdfc0"), step(0.35, 0.8, h) * np.maximum(r["cay"], step(0.3, 0.7, r["beach"])) * step(3.0, 2.0, h))
    # Mangrove mud with its roots.
    mud = step(-6, 0, land) * step(4, -2, land - r["fringe"]) * (1 - step(0.3, 0.7, r["beach"]))
    pic = lerp(pic, lerp(c3("5e5340") * np.ones_like(pic), c3("7c6e52"), 0.5 + pattern), mud)
    pic = lerp(pic, c3("3b3a2c"), 0.75 * step(0.3, 0.9, r["cut"]))
    # Inland: grass, ferns and red earth.
    dry = step(-2, 8, land - r["fringe"])
    g = lerp(c3("4e6b2f") * np.ones_like(pic), c3("7f8b45"), step(-0.5, 0.7, middle + 0.4 * small))
    g = lerp(g, c3("9a5f3b"), 0.55 * step(0.42, 0.72, noise(x, z, 24, SEED + 24, 4)))
    g = g * (1 + 0.22 * noise(x, z, 4.5, SEED + 25, 3))[..., None]
    pic = lerp(pic, g, dry)
    pic = lerp(pic, c3("26351a"), 0.80 * r["jungle"])
    pic = lerp(pic, c3("2f3b1f"), 0.55 * r["mangrove"])
    # The estate: rows of palms on mown ground, with straight tracks.
    e = lerp(c3("6d7f3c") * np.ones_like(pic), c3("8a8a4c"), 0.5 + middle)
    e = lerp(e, c3("a0744c"), 0.7 * step(2.2, 1.2, np.abs(np.mod(x * 0.94 + z * 0.34, 54) - 27)))
    pic = lerp(pic, e, r["estate_in"].astype(np.float32) * 0.95)
    high = step(0.5, 0.75, np.maximum(r["bluff"], 0) + 0.3 * fine)
    top = lerp(c3("577038") * np.ones_like(pic), c3("868548"), step(-0.4, 0.7, large + 0.6 * middle))
    top = lerp(top, c3("a86f47"), 0.65 * step(0.35, 0.65, noise(x, z, 30, SEED + 26, 4)))
    top = top * (1 + 0.20 * noise(x, z, 4.2, SEED + 27, 3))[..., None]
    pic = lerp(pic, top, high)
    red = np.maximum(step(5.0, 3.2, -r["path"] + 1.2 * fine) * (h > 0.3), step(3, 8, r["ramp"] + 6 * middle) * step(0.02, 0.1, r["fall"]) * step(0.99, 0.9, r["fall"]))
    pic = lerp(pic, lerp(c3("93603f") * np.ones_like(pic), c3("ab8058"), 0.5 + small), 0.88 * red)
    # Limestone: grey and white with ochre streaks; laterite on the bluffs.
    lean = slope(blur(h, 0.8))
    steep = step(0.55, 1.0, lean + 0.15 * fine) * step(0.4, 1.2, h) * (1 - 0.94 * r["jungle"])
    lime = step(0.4, 1.5, r["tower"])
    rock = lerp(c3("9c958a") * np.ones_like(pic), c3("c9c2b2"), 0.5 + 0.8 * noise(x, z, 5, SEED + 28, 3))
    rock = lerp(rock, c3("9a7048"), 0.5 * step(0.2, 0.6, noise(x, z, 9, SEED + 29, 2)))
    clay = lerp(c3("9a5a38") * np.ones_like(pic), c3("7d5a42"), 0.5 + middle)
    pic = lerp(pic, lerp(clay, rock, lime), 0.95 * steep)
    pic = lerp(pic, c3("30431f"), lime * (1 - steep) * 0.9)
    pic *= (1 + 0.06 * fine)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep, red=red, coral=coral, mud=mud, dry=dry, lime=lime)


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    kind[(share(r["reef"]) > -4) & (h < 0.7)] = KINDS.index("reef")
    kind[(share(r["land"]) > 0) & (h < 1.9)] = KINDS.index("mud")
    kind[(share(r["land"]) > 0) & (share(r["beach"]) > 0.6) & (h < 2.6)] = KINDS.index("sand")
    kind[h >= 1.9] = KINDS.index("grass")
    kind[share(r["estate_in"]) > 0.5] = KINDS.index("field")
    kind[share(r["mangrove"]) > 0.5] = KINDS.index("mangrove")
    kind[(share(r["jungle"]) > 0.5) & (h > 1.9)] = KINDS.index("jungle")
    kind[share(r["tower"]) > 1.0] = KINDS.index("rock")
    kind[(share(r["path"]) > -5) & (h > 0.4)] = KINDS.index("road")
    kind[(share(r["ramp"]) > 3) & (share(r["fall"]) > 0.08) & (share(r["fall"]) < 0.96)] = KINDS.index("road")
    return h, kind


def plan(w, h, kind):
    turned = lambda p: w.turn([p])[0]
    rows = [row.split(",") for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:]]
    percent = np.array([int(row[4]) for row in rows])[kind]
    fair = Fair(h, percent, [BASE, turned(BASE)], [FLEET, turned(FLEET)])
    print(f"base to base {fair.ways[0][0][int(turned(BASE)[1] // 2), int(turned(BASE)[0] // 2)]:.0f} s at Ebb")
    flats, dry, deep = fair.room(-0.9, 1.5, 9), fair.room(1.9, 99, 17.5) & (nd.distance_transform_edt(~np.isin(kind, [KINDS.index("jungle"), KINDS.index("mangrove")])) * 2 > 15), nd.distance_transform_edt(h < -1.6) * 2 > 12
    vents = []
    for names, places, fits, kinds in ((("West Hill Vent", "East Hill Vent"), [VENTS[0]], dry, (0,)), (("North Strait Vent", "South Strait Vent"), [(120, 34), (196, 96)], deep, (1,)), (("Estate Vent", "Village Vent"), [VENTS[1]], dry, (0,)),
                                       (("West Reef Vent", "East Reef Vent"), [(268, 270), (306, 404)], flats, (0, 1))):
        found = [fair.pair(p, fits, kinds=kinds) for p in places]
        print(names[0], [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        vents.append({"names": names, "places": [f[0] for f in found]})
    salvage = []
    for places in ([(292, 256), (250, 306)], [(104, 66), (329, 347)]):
        found = [fair.pair(p, fair.room(-0.3, 1.5, 5)) for p in places]
        print("salvage", [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        salvage.append([f[0] for f in found])
    mm = lambda p: [int(p[0] * 1000), int(p[1] * 1000)]
    start = lambda t: {"land": mm(t(BASE)), "sea": mm(t(FLEET)), "harbour": mm(t(YARD)), "front": mm(t(FRONT)), "landReach": 42, "seaReach": 24}
    write_plan(NAME, {
        "title": "Strait of Malacca", "about": "The coast of Malaysia. A deep strait between mangrove and jungle, with limestone towers in the lagoons and reefs that close the way for ships at Ebb.",
        "practice": False, "mirror": False, "wet": True, "starts": [start(lambda p: p), start(turned)], "vents": vents, "salvage": salvage,
        "lands": [["Open strait", "Deep at every tide: the place for fleets."], ["Reefs and lagoons", "Ships pass at Flood only. At Ebb tanks wade across."], ["Mangrove", "No tanks. Hovercraft and soldiers slip through and are hard to see."],
                  ["Jungle", "Blocks the view. Tanks crawl, wheels and hovercraft need the paths."], ["Limestone towers", "Nobody climbs them, and nobody sees past them."]]})


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("gravel", 0.9 * more["coral"])
    lay("mud", more["mud"])
    lay("meadow", more["dry"])
    lay("jungle", 0.9 * np.maximum(r["jungle"], more["lime"]))
    lay("grass", step(0.5, 0.75, r["bluff"]))
    lay("soil", 0.85 * more["red"])
    lay("rock", more["steep"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    flat = slope(blur(h, 1.5)) < 0.7
    all_ = []
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("jungle", np.where(flat, 0.97 * r["jungle"], 0), 90000, (0.75, 1.45), 0.5, gap=6.6)
    add("mangrove", 0.97 * r["mangrove"], 120000, (0.7, 1.35), 0.2, gap=3.5)
    add("mangrove", np.where((r["tower"] > 5) & (slope(blur(h, 1.2)) < 1.3), 0.9, 0), 90000, (0.6, 1.1), 0.9, gap=3.4)
    edge = (r["plateau"] > 0.5) & (r["plateau"] < 7) & (slope(blur(h, 1.5)) < 0.3) & (r["ramp"] < -4)
    add("jungle", np.where(edge, 0.75 * step(-0.1, 0.2, noise(x, z, 30, SEED + 42, 2)), 0), 40000, (0.55, 0.95), 0.4, gap=5)
    add("palm", np.where(edge, 0.35, 0) + np.where((r["beach"] > 0.6) & (h > 1.6) & (h < 3.6) & (r["path"] < -7), 0.6, 0) + np.where((r["cay"] > 0.8) & (w.outside > 3), 0.4, 0), 60000, (0.8, 1.3), 0.1, gap=5)
    # Palms in rows, nine metres apart.
    a, b = np.meshgrid(np.arange(-160, 160) * 9.0, np.arange(-160, 160) * 9.0)
    px, pz = 320 + a * 0.94 - b * 0.34, 288 + a * 0.34 + b * 0.94
    ok = (np.abs(px - 320) < 600) & (np.abs(pz - 288) < 560)
    px, pz = px[ok], pz[ok]
    keep = pick(r["estate_in"].astype(np.float32), px, pz) > 0.5
    keep &= np.abs(np.mod(px * 0.94 + pz * 0.34, 54) - 27) > 3.2
    keep &= pick(r["path"], px, pz) < -7
    for qx, qz in zip(px[keep], pz[keep]):
        all_.append(("palm", qx + dice.uniform(-.5, .5), qz + dice.uniform(-.5, .5), dice.uniform(0.62, 0.80), dice.uniform(0, 6.28), 0.1))
    add("shrub", np.where((r["jungle"] < 0.3) & (h > 3) & (slope(h) < 0.4) & (r["path"] < -6) & (r["ramp"] < -4), 0.12, 0), 90000, (0.25, 0.44), 0.03)
    add("coral", np.where((r["reef"] > 0) & (h < 0.2) & (h > -1), 0.35, 0), 60000, (0.2, 0.42), 0.1)
    add("stone", np.where((r["reef"] > -2) & (h > -0.6) & (h < 0.9), 0.15, 0) + np.where((r["tower"] > 0.05) & (r["tower"] < 2), 0.7, 0), 90000, (0.2, 0.7), 0.1, power=2)
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1, **k: all_.append((name, x, z, size, turn, sink))
    for fx, fz in ((-70, 20), (-130, 60), (350, 640), (700, 540), (760, 520), (290, -70)):
        for n in range(8):
            put("fishing-hut", fx + dice.uniform(-20, 20), fz + dice.uniform(-20, 20), dice.uniform(0.9, 1.3), dice.uniform(0, 6.28), 0.2)
        for n in range(9):
            put("palm", fx + dice.uniform(-26, 26), fz + dice.uniform(-26, 26), dice.uniform(0.8, 1.3), dice.uniform(0, 6.28), 0.1)
    put("shipwreck", 30, -60, 1.4, 1.1, 1.0)
    put("shipwreck", 600, 640, 1.4, 4.0, 1.0)
    return all_


if __name__ == "__main__":
    import sys
    draw.main(sys.modules[__name__])
