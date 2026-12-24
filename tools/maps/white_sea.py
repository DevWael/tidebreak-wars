"""
White Sea, after Russia's Arctic coast. A strait between two snowy shores with granite hills and pine forest. The strait
freezes at every Ebb and carries even tanks, and it breaks when the sea rises. Each side has a fjord that never freezes,
and an open lead along its own coast. At both ends of the strait gravel banks and rocky islets make the other way across.
"""
import draw
from land import *
from pack import KINDS, ROOT, write_plan

NAME = "white-sea"
WIDE, HIGH = 640, 576
SEED = 77
LOOK = {"sun": [-31, -118], "sun_colour": "ffe2c4", "sun_energy": 1.75, "sky_top": "5b7ea6", "sky_horizon": "d5dde4", "exposure": 0.86, "saturation": 0.96, "snow": 0.85, "water": [0.55, 0.75, 1.0]}

# Drawn for the side in the north-west and turned for the other one.
BASE = (190, 166)
FLEET = (94, 236)
YARD = (94, 184)
FRONT = (236, 190)
PLATEAU = [(128, 84), (176, 70), (232, 84), (276, 116), (284, 166), (258, 214), (212, 236), (160, 232), (134, 196), (128, 140)]
RAMPS = [[(226, 196), (252, 220), (284, 250)], [(258, 128), (290, 108), (330, 92)], [(160, 98), (146, 62), (132, 18)]]
SHORE = [(-80, 420), (0, 398), (58, 380), (112, 344), (156, 300), (206, 276), (262, 246), (304, 204), (336, 150), (356, 88), (392, 30), (426, -40)]
FJORD = [(104, 372, 40, 5), (112, 318, 32, 5.4), (100, 262, 33, 6), (92, 200, 34, 6), (84, 144, 27, 5), (70, 98, 17, 3)]
LEAD = [(104, 366, 40, 5), (66, 418, 42, 5.5), (10, 466, 46, 6), (-80, 520, 56, 6.5)]
# Gravel banks: middle, half width. The first two make the way across the end of the strait.
BANKS = [[(364, 96, 26), (404, 118, 24), (446, 124, 27), (490, 142, 25), (540, 168, 30), (596, 196, 24)], [(300, 250, 12), (318, 270, 17), (330, 296, 10)]]
ISLETS = [(424, 98, 20, 6.5), (512, 168, 22, 7.5), (346, 262, 15, 5.5)]     # x, z, radius, height
HILLS = [(36, 60, 44, 11), (20, 236, 34, 10), (330, 20, 30, 9), (-60, 130, 60, 15), (-90, 320, 50, 12), (200, -50, 60, 14), (60, -80, 50, 13)]
ROADS = [[(190, 190), (226, 196), (252, 220), (284, 250)], [(214, 150), (258, 128), (290, 108), (330, 92), (366, 96)], [(176, 130), (160, 98), (146, 62), (128, 24), (60, 10), (12, 110), (28, 170), (24, 300), (40, 356)]]

SHORES = [[(-520, 560), (-300, 500), *SHORE, (450, -140), (500, -330)], [(1160, 40), (940, 80), *[(WIDE - a, HIGH - b) for a, b in SHORE], (170, 690), (120, 820), (60, 960)]]
CLOSING = [[(500, -700), (-900, -700), (-900, 560)], [(60, 1300), (1500, 1300), (1500, 40)]]


def one_side(w, n):
    s = SEED + 1000 * n
    t = (lambda p: w.turn(p)) if n else (lambda p: list(p))
    x, z = w.x, w.z
    r = {}
    # Granite breaks along lines: the shore is jagged, with small coves.
    bx, bz = bend(w, s + 10, (120, 18), (40, 13), (15, 6), (6, 2.2))
    r["land"] = area(bx, bz, SHORES[n] + CLOSING[n])
    bx, bz = bend(w, s + 20, (90, 9), (32, 8), (12, 4), (5, 1.6))
    r["plateau"] = area(bx, bz, t(PLATEAU))
    ramp, fall = np.full(w.shape, -99, np.float32), np.zeros(w.shape, np.float32)
    for m, line in enumerate(RAMPS):
        c = curve(t([(*p, 0) for p in line]), 2)
        jx, jz = bend(w, s + 30 + m, (40, 4), (14, 1.6))
        far, at, _ = near_line(jx, jz, c)
        better = 21 - far > ramp
        ramp[better], fall[better] = (21 - far)[better], (at / (len(c) - 1))[better]
    r["ramp"], r["fall"] = ramp, fall
    road = np.full(w.shape, 999, np.float32)
    jx, jz = bend(w, s + 35, (60, 7), (20, 1.5))
    for line in ROADS:
        road = np.minimum(road, near_line(jx, jz, curve(t([(*p, 0) for p in line]), 3))[0])
    r["road"] = -road
    lead, deep = np.full(w.shape, -999, np.float32), np.zeros(w.shape, np.float32)
    for m, line in enumerate((FJORD, LEAD)):
        bx, bz = bend(w, s + 40 + 10 * m, (90, 10), (30, 7), (11, 3))
        c = curve(t(line))
        far, at, side = near_line(bx, bz, c)
        width = along(c, at, 2) * (1 + 0.12 * noise(x, z, 60, s + 45 + m))
        lead = np.maximum(lead, width - far)
        deep = np.maximum(deep, along(c, at, 3) * step(1.02, 0.55, far / width))
    r["lead"], r["lead_deep"] = lead, deep
    bank = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, s + 60, (60, 12), (22, 8), (9, 3))
    for line in BANKS:
        c = curve(t(line))
        far, at, _ = near_line(bx, bz, c)
        bank = np.maximum(bank, along(c, at, 2) - far)
    r["bank"] = bank
    islet = np.zeros(w.shape, np.float32)
    bx, bz = bend(w, s + 70, (36, 9), (13, 5), (5, 1.6))
    for ix, iz, radius, top in t(ISLETS):
        islet = np.maximum(islet, top * step(radius, radius * 0.45, np.hypot(bx - ix, bz - iz)))
    r["islet"] = islet
    hill = np.zeros(w.shape, np.float32)
    bx, bz = bend(w, s + 80, (70, 22), (26, 9), (10, 3))
    for hx, hz, radius, top in t(HILLS):
        far = np.hypot((bx - hx) * 0.86 + (bz - hz) * 0.3, (bz - hz) * 1.1 - (bx - hx) * 0.3)
        hill = np.maximum(hill, top * step(radius, radius * 0.25, far))
    r["hill"] = hill
    return r


def build():
    w = World(WIDE, HIGH)
    x, z = w.x, w.z
    a, b = one_side(w, 0), one_side(w, 1)
    r = {k: np.maximum(a[k], b[k]) for k in a if k != "fall"}
    r["fall"] = np.where(a["ramp"] >= b["ramp"], a["fall"], b["fall"])
    r["north"] = a["land"] >= b["land"]
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    land, bank, lead = r["land"], r["bank"], r["lead"]

    # ---- The seabed ----
    away = -np.maximum(land, bank)
    height = -0.55 - 4.6 * step(3, 34, away) * (1 + 0.18 * large) - 2.6 * step(60, 200, away) + 0.5 * middle * step(8, 30, away)
    banks = 0.62 + 0.26 * large + 0.22 * middle + 0.14 * small
    height = mix(height, banks, step(-5, 3, bank))
    # The shore: a gravel beach that the sea covers, then the snow begins.
    beach = np.interp(land, [-14, -3, 6, 12, 18, 40], [-1.0, 0.1, 0.75, 1.5, 2.3, 2.6]) + 0.12 * small
    height = np.where(land > -14, np.maximum(height, mix(height, beach, step(-14, -4, land))), height)
    height = mix(height, 2.55 + 0.45 * large + 0.35 * middle + 0.012 * np.clip(land, 0, 90), step(14, 34, land))
    height = np.maximum(height, np.where(land > 10, 2.45, -99))
    # Hills of granite, worn round by the ice, with steps where it broke.
    hill = r["hill"] * step(6, 30, land)
    rough = 1 + 0.16 * noise(x, z, 24, SEED + 4, 3) + 0.10 * noise(x, z, 9, SEED + 5, 3)
    steps_ = np.floor(hill * rough / 2.4) * 2.4 + 2.4 * step(0.35, 0.75, np.mod(hill * rough / 2.4, 1))
    hill = mix(hill * rough, steps_, 0.75 * step(0.2, 1.5, hill)) * step(0, 10, -r["plateau"] + 6)
    height = np.where(hill > 0.05, np.maximum(height, height * 0.5 + hill), height)
    islet = r["islet"] * (1 + 0.14 * noise(x, z, 9, SEED + 6, 3))
    height = np.where(islet > 0.1, np.maximum(height, 0.5 + islet), height)

    # ---- Fjords and leads ----
    low = height
    wall = step(-9, 2, lead + 2.2 * middle + 1.2 * small)
    height = mix(height, np.minimum(height, -r["lead_deep"] * (1 + 0.1 * middle) - 0.4), wall)
    # A narrow shore under the walls of the fjord.

    # ---- The plateau ----
    p = r["plateau"]
    top = 7.1 + 0.35 * large + 0.10 * middle
    loose = step(-0.1, 0.5, noise(x, z, 48, SEED + 7, 2))
    broken = p + 2.2 * noise(x, z, 9, SEED + 8, 3) * step(12, 2, np.abs(p))
    bluff = step(-2.4 - 9 * loose, 1.4, broken) * step(-1, 6, -lead + 0)
    ramp = step(-2, 5, r["ramp"])
    under = height
    height = mix(height, top, bluff)
    height = mix(height, mix(top, np.maximum(under, 0.4), np.clip((r["fall"] - 0.10) / 0.86, 0, 1)), ramp)
    # Roads are cut a little into the land, so they run even.
    even = blur(height, 7)
    on = step(7, 4, -r["road"]) * (land > 4)
    height = mix(height, even, on * (1 - ramp) * (1 - step(0.2, 0.8, np.abs(bluff - 0.5) < 0.45)))
    # Wind has drawn the snow into long drifts.
    drift = noise(x, z, 13, SEED + 9, 3, stretch=3.2, turn=28)
    snow = step(8, 20, land) * (1 - on)
    height = height + 0.16 * drift * snow * (1 - ramp)
    ice = step(0.0, -0.5, height) * (1 - step(-6, 1, lead)) * (land < 20)
    r.update(height=height.astype(np.float32), hill=hill, islet=islet, bluff=bluff, ramp_in=ramp, large=large, middle=middle, small=small, drift=drift, on_road=on, snow=snow, ice=ice.astype(np.float32), wall=wall)
    # Forest: in belts, never on roads, beaches, ramps or the ground of the base.
    grove = noise(x, z, 72, SEED + 40, 3) + 0.25 * noise(x, z, 20, SEED + 41, 2)
    clear = (land > 24) & (p < -7) & (r["ramp"] < -6) & (r["road"] < -11) & (lead < -12) & (hill < 6.5)
    r["forest"] = (step(-0.02, 0.10, grove) * clear).astype(np.float32)
    return w, r


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small = r["large"], r["middle"], r["small"]
    fine = noise(x, z, 3.6, SEED + 20, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    lean = slope(blur(h, 0.9))
    # The bed of the sea and the gravel that the tide keeps free of snow.
    pic = lerp(c3("4e4a44") * np.ones((*h.shape, 1), np.float32), c3("8d857a"), step(-0.6, 1.1, h + 0.3 * middle + 0.2 * fine))
    pic = lerp(pic, c3("3d3f38"), 0.7 * step(0.25, 0.7, noise(x, z, 17, SEED + 21, 4)) * step(1.4, 0.5, h))
    # Blocks and crusts of ice that the last tide has left lying.
    left = step(0.30, 0.55, noise(x, z, 7, SEED + 22, 3) + 0.5 * noise(x, z, 31, SEED + 23, 2)) * step(-0.3, 0.2, h) * step(2.2, 1.0, h)
    pic = lerp(pic, c3("c3d2da"), 0.85 * left)
    # Snow: white on the crests of the drifts, bluer between, thin where the wind blows.
    s = lerp(c3("c9d6e2") * np.ones_like(pic), c3("eef3f6"), step(-0.6, 0.6, r["drift"] + 0.4 * large))
    thin = step(0.32, 0.62, noise(x, z, 34, SEED + 24, 4) + 0.18 * r["drift"])
    s = lerp(s, c3("9d978a"), 0.45 * thin * step(0.1, 0.5, noise(x, z, 5, SEED + 25, 3)))
    cover = step(1.25, 2.1, h + 0.5 * small + 0.3 * fine)
    pic = lerp(pic, s, cover)
    # Granite: grey and rose, dark with lichen, bare where it is steep.
    rock = step(0.42, 0.85, lean + 0.22 * fine + 0.12 * small) * step(0.7, 1.6, h)
    rock = np.maximum(rock, step(3.0, 7.0, r["hill"]) * step(0.18, 0.5, noise(x, z, 12, SEED + 26, 4) + 0.25 * lean))
    rock = np.maximum(rock, step(0.5, 2.0, r["islet"]) * step(-0.1, 0.3, noise(x, z, 9, SEED + 27, 3)))
    g = lerp(c3("6d6864") * np.ones_like(pic), c3("8f7f77"), 0.5 + middle)
    g = lerp(g, c3("45463f"), 0.6 * step(0.1, 0.6, noise(x, z, 6, SEED + 28, 3)))
    pic = lerp(pic, g, 0.95 * rock)
    # Under the trees the snow is patchy and full of needles.
    pic = lerp(pic, c3("7f8583"), r["forest"] * (0.45 + 0.35 * step(-0.2, 0.4, noise(x, z, 6, SEED + 29, 3))))
    # Trodden snow of the base, with traces; roads scraped down to ice and gravel.
    yard = step(3, 9, r["plateau"]) * step(-0.2, 0.3, 0.6 - np.minimum(np.hypot(x - BASE[0], z - BASE[1]), np.hypot(x - WIDE + BASE[0], z - HIGH + BASE[1])) / 90 + 0.5 * middle)
    pic = lerp(pic, c3("b4b6b6"), 0.55 * yard)
    way = step(5.2, 3.6, -r["road"] + 0.8 * fine) * step(0.3, 0.9, h)
    pic = lerp(pic, c3("8e8a85"), 0.85 * way)
    ruts = np.maximum(step(0.75, 0.2, np.abs(-r["road"] - 1.7)), 0)
    pic = lerp(pic, c3("c9cdd0"), 0.45 * way * (1 - ruts) * step(-0.3, 0.3, fine + middle))
    pic = lerp(pic, c3("e6edf2"), 0.8 * step(4.4, 5.4, -r["road"]) * step(8.0, 6.2, -r["road"]) * cover * (1 - r["ramp_in"]))     # banks of cleared snow
    pic = lerp(pic, c3("a8a6a2"), 0.7 * step(4, 9, r["ramp"] + 5 * middle) * step(0.02, 0.1, r["fall"]) * step(0.99, 0.9, r["fall"]))
    pic *= (1 + 0.05 * middle + 0.05 * fine)[..., None]
    return np.clip(pic, 0, 0.92).astype(np.float32), dict(rock=rock, cover=cover, way=way, left=left)


def ground(w, r):
    share = lambda f: cells(f.astype(np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("gravel"), np.uint8)
    kind[share(r["ice"]) > 0.5] = KINDS.index("ice")
    kind[(h > 1.75) & (kind != KINDS.index("ice"))] = KINDS.index("snow")
    kind[(share(r["bluff"]) > 0.6) & (share(r["plateau"]) > 2)] = KINDS.index("packed")
    kind[(share(r["hill"]) > 4) | (share(r["islet"]) > 1.2)] = KINDS.index("rock")
    kind[share(r["forest"]) > 0.5] = KINDS.index("forest")
    kind[(share(r["road"]) > -5) & (h > 0.4)] = KINDS.index("road")
    kind[(share(r["ramp"]) > 3) & (share(r["fall"]) > 0.08) & (share(r["fall"]) < 0.96)] = KINDS.index("road")
    return h, kind


def plan(w, h, kind):
    turned = lambda p: w.turn([p])[0]
    percent = np.array([int(row.split(",")[4]) for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:]])[kind]
    fair = Fair(h, percent, [BASE, turned(BASE)], [FLEET, turned(FLEET)], ice=kind == KINDS.index("ice"))
    print(f"base to base {fair.ways[0][0][int(turned(BASE)[1] // 2), int(turned(BASE)[0] // 2)]:.0f} s at Ebb")
    flats, dry, deep = fair.room(0.15, 1.5, 13), fair.room(1.9, 99, 11), nd.distance_transform_edt((h < -1.6) & (kind != KINDS.index("ice"))) * 2 > 12
    vents = []
    for names, places, fits, kinds in ((("North Terrace Vent", "South Terrace Vent"), [(168, 112)], dry, (0,)), (("North Lead Vent", "South Lead Vent"), [(30, 450)], deep, (1,)), (("Sawmill Vent", "Camp Vent"), [(44, 326), (20, 150)], dry, (0,)),
                                       (("North Bank Vent", "South Bank Vent"), [(452, 124), (404, 118)], flats, (0, 1)), (("Cape Vent", "Bay Vent"), [(344, 60)], dry, (0,))):
        found = [fair.pair(p, fits, kinds=kinds) for p in places]
        print(names[0], [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        vents.append({"names": names, "places": [f[0] for f in found]})
    salvage = []
    for places in ([(318, 272), (300, 252)], [(488, 142), (372, 100)]):
        found = [fair.pair(p, fair.room(0.1, 1.5, 7)) for p in places]
        print("salvage", [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        salvage.append([f[0] for f in found])
    mm = lambda p: [int(p[0] * 1000), int(p[1] * 1000)]
    start = lambda t: {"land": mm(t(BASE)), "sea": mm(t(FLEET)), "harbour": mm(t(YARD)), "front": mm(t(FRONT)), "landReach": 42, "seaReach": 24}
    write_plan(NAME, {
        "title": "White Sea", "about": "The Arctic coast. A strait that freezes at every Ebb and breaks when the sea rises, between two shores of snow, granite and pine forest.",
        "practice": False, "mirror": False, "wet": True, "starts": [start(lambda p: p), start(turned)], "vents": vents, "salvage": salvage,
        "lands": [["Sea ice", "At Ebb it carries tanks over deep water and holds ships fast. When the sea rises it breaks, and who is on it sinks."], ["Deep snow", "Everybody is slow. The cleared roads are fast."],
                  ["Pine forest", "Nobody sees far into it. Slow for tanks, closed to hovercraft."], ["Fjords and leads", "They never freeze: ships sail here at every tide."], ["Granite hills", "They hide what is behind them, also from ships at Flood."]]})


def ice(w, r):
    return r["ice"]


def stuff(w, r, more):
    h = r["height"]
    share = {"gravel": 1 - more["cover"], "snow": more["cover"]}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("mud", step(0.4, -0.4, h))
    lay("forest", 0.6 * r["forest"])
    lay("rock", more["rock"])
    lay("soil", 0.8 * more["way"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    flat = slope(blur(h, 1.5)) < 0.35
    all_ = []
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    add("pine", np.where(flat, 0.95 * r["forest"], 0), 60000, (1.0, 1.9), 0.15, gap=4.6)
    edge = (r["plateau"] > 0.5) & (r["plateau"] < 6) & flat & (r["ramp"] < -4)
    add("pine", np.where(edge, 0.8 * step(0.0, 0.3, noise(x, z, 30, SEED + 42, 2)), 0), 40000, (0.9, 1.5), 0.15, gap=3.4)
    add("pine", np.where((r["islet"] > 2.5) & flat, 0.5, 0), 40000, (0.7, 1.2), 0.15, gap=3.5)
    add("shrub", np.where((r["snow"] > 0.9) & flat & (r["road"] < -7), 0.02 + 0.10 * step(0.2, 0.5, noise(x, z, 26, SEED + 43, 3)), 0), 60000, (0.25, 0.44), 0.05)
    steep = (slope(blur(h, 1.2)) > 0.45) & (h > 0.5) & (r["ramp"] < -4)
    add("boulder", np.where(steep, 0.35, 0), 60000, (0.3, 1.0), 0.35, power=2, gap=1.8)
    add("rocks", np.where((r["hill"] > 5) & ~flat, 0.25, 0), 40000, (0.5, 1.1), 0.3, power=1.5, gap=4)
    add("stone", np.where((h > -0.3) & (h < 1.7), 0.35 * step(-0.1, 0.4, noise(x, z, 11, SEED + 44, 2)), 0) + np.where(steep, 0.5, 0), 120000, (0.18, 0.6), 0.05, power=2.2)
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    for fx, fz in ((-40, 200), (-30, 60), (240, -30), (680, 380), (672, 520), (400, 610)):
        for n in range(5):
            put("fishing-hut", fx + dice.uniform(-15, 15), fz + dice.uniform(-15, 15), dice.uniform(1.1, 1.5), dice.uniform(0, 6.28), 0.2)
    put("lighthouse", 440, -60, 1.4, 0.4, 0.3)
    put("lighthouse", 196, 640, 1.4, 2.4, 0.3)
    put("shipwreck", 560, -40, 1.4, 1.1, 1.2)
    put("shipwreck", -60, 610, 1.4, 4.0, 1.2)
    return all_


if __name__ == "__main__":
    import sys
    draw.main(sys.modules[__name__])
