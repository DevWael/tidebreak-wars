"""
Bay of the Mount, after the bay of Mont-Saint-Michel in Normandy, where the tide goes out for miles and comes back faster than
a man walks. At Ebb the bay is one wide plain of sand with quicksand in it, and a walled town on a rock stands in the middle.
At Flood the rock is an island, and the only dry way from side to side is the old road behind the salt meadows, over two
bridges. The sides face each other like left and right hand, but each half is drawn for itself.
"""
import draw
from land import *
from pack import KINDS, ROOT, write_plan

NAME = "bay"
WIDE, HIGH = 640, 576
SEED = 419
LOOK = {"sun": [-42, -52], "sun_colour": "ffeed2", "sun_energy": 1.9, "sky_top": "6d8fae", "sky_horizon": "d6dcd8", "exposure": 0.92, "saturation": 0.98, "water": [1.02, 1.0, 0.94]}

# First the west, then the east. Only the ways are equally long.
BASE = [(109, 322), (537, 306)]
FLEET = [(86, 120), (560, 108)]
YARD = [(106, 211), (536, 194)]
FRONT = [(146, 322), (500, 280)]
PLATEAU = [[(-60, 250), (26, 246), (82, 240), (134, 250), (164, 280), (170, 322), (160, 366), (136, 392), (84, 402), (20, 396), (-60, 404)],
           [(700, 232), (640, 222), (584, 224), (520, 228), (484, 246), (468, 290), (472, 336), (496, 374), (548, 390), (606, 384), (700, 392)]]
RAMPS = [[([(144, 306), (174, 300), (208, 292)], 0.9), ([(126, 378), (146, 408), (168, 438)], 3.4), ([(134, 268), (156, 240), (178, 212)], 1.0)],
         [([(494, 316), (474, 321), (452, 324)], 0.9), ([(524, 376), (506, 406), (486, 438)], 3.4), ([(510, 246), (488, 218), (470, 188)], 1.0)]]
SHORE = [(-340, 150), (-160, 176), (-40, 168), (30, 178), (70, 214), (104, 230), (138, 222), (164, 238), (182, 286), (184, 330), (196, 356), (232, 370), (276, 384), (312, 410), (346, 430), (396, 424), (440, 418),
         (464, 380), (456, 324), (456, 274), (472, 236), (500, 212), (536, 218), (566, 204), (600, 170), (650, 158), (760, 176), (980, 150)]
DYKE = [(148, 462), (196, 474), (250, 480), (300, 474), (352, 474), (404, 480), (456, 468), (500, 454)]      # behind the meadows, with the road on top
# The river wanders over the sands: x, z, half width, depth.
RIVER = [(300, 1000, 24, 3.0), (316, 780, 23, 3.0), (356, 640, 22, 3.0), (342, 550, 20, 2.9), (328, 474, 19, 2.8), (352, 420, 18, 2.1), (404, 372, 16, 1.2), (420, 318, 15, 1.05), (410, 262, 15, 1.1), (384, 206, 16, 1.2), (366, 144, 20, 1.8), (340, 84, 32, 3.2), (330, 20, 50, 5.0)]
BRIDGES = [("Couesnon Bridge", (306, 474), (350, 474))]
DECK, ROAD = 4.32, 4.26
CAUSEWAY = [(276, 478), (284, 440), (304, 396), (318, 352), (322, 316)]
MOUNT = (322, 246, 62)                      # the rock: x, z, radius
TOWN = (322, 266)                           # the middle of its square, where the vent is
GATE = (322, 311)
# The wall runs from the gate over these towers to the rock, first in the west, then in the east.
WALLS = [[(314, 311), (287, 304), (262, 279), (270, 238)], [(330, 311), (367, 307), (389, 268), (373, 232)]]
SKERRIES = [(192, 124, 29, 8.5), (448, 138, 19, 6.5), (466, 112, 13, 5.0), (438, 104, 9, 3.8), (268, 74, 14, 5.0)]                    # x, z, radius, height
QUICK = [[(226, 300, 27), (206, 240, 20), (252, 206, 27), (262, 150, 18)], [(452, 356, 18), (448, 250, 22), (404, 172, 25), (376, 330, 20), (424, 210, 15)]]
VILLAGES = [(196, 520, 26), (470, 516, 24), (404, 548, 20), (268, 552, 17)]
FAR_VILLAGES = [(120, 650, 28), (340, 700, 32), (540, 660, 28), (-120, 420, 26), (780, 360, 28), (240, 820, 28)]
VENTS = [[(46, 350), (112, 500), (236, 108)], [(596, 344), (530, 486), (404, 104)]]
ALL_VENTS = VENTS[0] + VENTS[1]
SIZE = {"norman-a": (8, 8), "norman-b": (12, 8), "farmhouse": (16, 8), "windmill": (8, 8), "keep": (40, 24), "tower": (10, 10), "rampart": (8, 4), "gatehouse": (16, 6)}
HELD = {"rampart", "tower"}                 # soldiers stand on them


def one_side(w, n):
    s = SEED + 1000 * n
    x, z = w.x, w.z
    r = {}
    bx, bz = bend(w, s + 20, (90, 9), (32, 7), (12, 3), (5, 1.2))
    r["plateau"] = area(bx, bz, PLATEAU[n])
    ramp, fall, foot = np.full(w.shape, -99, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    for m, (line, low) in enumerate(RAMPS[n]):
        c = curve([(*p, 0) for p in line], 2)
        jx, jz = bend(w, s + 30 + m, (40, 3), (14, 1.2))
        far, at, _ = near_line(jx, jz, c)
        better = 20 - far > ramp
        ramp[better], fall[better], foot[better] = (20 - far)[better], (at / (len(c) - 1))[better], low
    r["ramp"], r["fall"], r["foot"] = ramp, fall, foot
    bx, bz = bend(w, SEED + 40, (110, 12), (36, 6), (13, 2.2))
    calm = np.minimum.reduce([np.hypot(x - (a[0] + b[0]) / 2, z - (a[1] + b[1]) / 2) for _, a, b in BRIDGES])
    k = step(26, 60, calm)
    c = curve(RIVER)
    far, at, _ = near_line(mix(x, bx, k), mix(z, bz, k), c)
    width = along(c, at, 2) * (1 + 0.16 * k * noise(x, z, 50, SEED + 45))
    r["river"], r["deep"] = width - far, along(c, at, 3) * step(1.05, 0.45, far / width)
    quick = np.full(w.shape, -99, np.float32)
    bx, bz = bend(w, s + 50, (40, 12), (15, 5), (6, 2))
    for qx, qz, radius in QUICK[n]:
        quick = np.maximum(quick, radius - np.hypot((bx - qx) * 0.86, bz - qz))
    r["quick"] = quick
    return r


def build():
    w = World(WIDE, HIGH, facing=True)
    x, z = w.x, w.z
    a, b = one_side(w, 0), one_side(w, 1)
    r = {k: np.maximum(a[k], b[k]) for k in a}
    for k in ("fall", "foot"):
        r[k] = np.where(a["ramp"] >= b["ramp"], a[k], b[k])
    r["deep"] = np.maximum(np.where(a["river"] > -2, a["deep"], 0), np.where(b["river"] > -2, b["deep"], 0))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    bx, bz = bend(w, SEED + 10, (120, 13), (46, 9), (17, 4), (6, 1.4))
    land = area(bx, bz, SHORE + [(1500, 1500), (-900, 1500)])
    river, p = r["river"], r["plateau"]
    # ---- The sands: a plain with banks and runnels that falls away to the sea ----
    out = z + 26 * large + 10 * middle                                      # how far south of the open sea
    side = np.minimum(np.abs(x - 40), np.abs(x - 600))                       # deep water comes in along both coasts
    sea = np.maximum(step(74, 6, out), step(120, 58, side + 14 * middle) * step(238, 196, z + 8 * middle) * step(0, -14, land))
    bank = step(0.10, 0.75, noise(x + 9 * middle, z, 66, SEED + 4, 3, stretch=2.6, turn=74))
    height = 0.50 + 0.22 * large + 0.16 * middle + 0.46 * bank + 0.35 * step(120, 400, z)
    away = -river
    height -= 0.30 * step(30, 4, away)
    height = mix(height, np.interp(out, [-300, -100, 0, 40, 80], [-9, -6.2, -3.4, -1.9, -0.6]) + 0.4 * middle, step(90, 40, out))
    height = mix(height, np.minimum(height, -2.6 - 0.8 * step(60, 20, side) + 0.4 * middle), sea)
    height -= r["deep"] * (1 + 0.12 * large)
    water = creeks(w, (land < 4) & (height > -1), height < -0.9, SEED + 5, wild=1.3, size=30)
    runnel = carve(water, 520, 2.2, 0.85, power=0.40, most=9) * step(1, -2, land) * step(-10, 4, away)
    height -= runnel
    quick = step(0, 5, r["quick"]) * step(1, -8, land) * (height > -0.5)
    height = mix(height, np.minimum(height, 0.55 + 0.05 * small), quick)

    # ---- Salt meadows, the dyke with its road, and polders behind it ----
    d = near_line(*bend(w, SEED + 35, (80, 2)), curve([(*q, 0) for q in DYKE], 3))
    dyke, behind = -d[0], np.where(d[2] > 0, d[0], -d[0])
    behind = np.where(x < DYKE[0][0], z - DYKE[0][1], np.where(x > DYKE[-1][0], z - DYKE[-1][1], behind))
    edge = step(-2.5, 1.8, land)
    polder = step(2, 9, behind) * edge
    salt = edge * (1 - polder) * step(3, -3, p)
    mwater = creeks(w, (land > -3) & (behind < 0) & (p < 2), (land > -4) & (land <= -1), SEED + 6, wild=1.7, size=12)
    mcut = carve(mwater, 150, 1.6, 1.05, power=0.36, most=3.2, soft=0.6) * salt
    jx, jz = bend(w, SEED + 16, (120, 8), (40, 2))
    border, who = parcels(jx * 0.8, jz * 1.25 + 90, 54, SEED + 17)
    ditch = step(2.2, 0.7, border) * step(6, 12, np.abs(behind)) * polder
    low = mix(2.12 + 0.22 * large + 0.10 * small + 0.010 * np.clip(land, 0, 40) - mcut, np.where(np.mod(who * 5.3, 1) > 0.36, 2.55, 3.38) + 0.14 * large + 0.03 * small - 0.4 * ditch, polder)      # some plots are water meadows
    height = mix(height, low, edge)
    # ---- Hills of granite with fields and hedges behind the bases ----
    inland = np.maximum(step(150, 60, x + 16 * middle), step(490, 580, x + 16 * middle)) * step(4, 40, land) * step(-2, -16, p)
    height = height + inland * (1.6 + 1.2 * large + 0.8 * middle) + inland * step(20, 240, w.outside) * (6 + 6 * noise(x, z, 120, SEED + 7, 2))
    wet = step(-5, 4, river + 1.2 * middle) * step(-8, 0, land)
    height = mix(height, np.minimum(height, -np.maximum(r["deep"], 0.7)), wet)
    # ---- Harbours, deep at every tide ----
    for px, pz in YARD:
        basin = np.hypot((x - px) / 1.15, z - pz + 10) + 11 * noise(x, z, 34, SEED + 25, 3)
        height = mix(height, np.minimum(height, -2.5 + 0.2 * small), step(42, 30, basin))
    # ---- What people heaped up ----
    mound = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, SEED + 60, (40, 9), (14, 3))
    for vx, vz, radius in VILLAGES + FAR_VILLAGES:
        mound = np.maximum(mound, radius - np.hypot(bx - vx, bz - vz))
    height = np.where(mound > -8, np.maximum(height, mix(height, 3.9 + 0.05 * small, step(-8, 1, mound))), height)
    on_dyke = step(-14, -6.6, dyke) * step(-1, -3, river)
    height = np.where(on_dyke > 0, mix(height, np.maximum(ROAD, height * (dyke < -7)), on_dyke), height)
    # ---- The plateaus ----
    high = 7.0 + 0.4 * large + 0.1 * middle
    broken = p + 2.0 * noise(x, z, 9, SEED + 26, 3) * step(12, 2, np.abs(p))
    bluff = step(-4.0, 1.5, broken)
    ramp = step(-2, 5, r["ramp"])
    under = height
    height = mix(height, high, bluff)
    height = mix(height, mix(high, r["foot"], np.clip((r["fall"] - 0.10) / 0.86, 0, 1)), ramp)
    # ---- The Mount: a level town inside the wall, and the rock behind it ----
    mx, mz, radius = MOUNT
    tx, tz = TOWN
    bx, bz = bend(w, SEED + 70, (30, 5), (11, 3.4), (4, 1.4))
    far = np.hypot(bx - mx, (bz - mz) * 1.04)
    town = -area(x, z, WALLS[0][::-1] + WALLS[1] + [(350, 214), (294, 216)], soft=False)      # metres outside the wall
    crag = np.interp(bz, [mz - 62, mz - 46, mz - 34, mz - 22, mz - 14], [2, 12, 15.5, 15.5, 6.0]) * step(56, 34, np.abs(bx - mx) + 0.4 * np.abs(bz - mz + 30))
    crag = crag * (0.92 + 0.14 * blur(ridges(x, z, 14, SEED + 71, octaves=3), 1))
    rock = np.maximum(crag, 6.0 * step(8, 3, town))
    rock = mix(rock, 6.0, step(27, 22, np.hypot(x - tx, z - tz)))
    rock = np.where((np.abs(x - mx) < 21) & (np.abs(z - 212) < 13), 15.2, rock)    # the keep stands level
    mount = far < radius + 14
    height = np.where(mount, np.maximum(height, rock), height)
    cw, cat, _ = near_line(*bend(w, SEED + 72, (60, 2)), curve([(*q, 0) for q in CAUSEWAY], 2))
    share_ = np.clip(cat / (cat.max() + 1e-6), 0, 1)
    top = np.interp(z, [292, 316, 352, 432, 458], [6.0, 6.0, 1.35, 1.35, ROAD])
    way = step(11, 5.5, cw) * (z > 305)
    height = np.where(way > 0, mix(height, top, way), height)
    for sx, sz, radius_, tall in SKERRIES:
        q = np.hypot(bx - sx, bz - sz)
        height = np.where(q < radius_, np.maximum(height, mix(height, tall * (0.9 + 0.2 * noise(x, z, 7, SEED + 73, 2)), step(radius_, radius_ * 0.35, q) ** 0.8)), height)
    height = pads(w, height, ALL_VENTS[:2] + ALL_VENTS[3:5], both=False)
    for vx, vz in (VENTS[0][2], VENTS[1][2]):                                  # firm sand around the vents on the flats
        near = step(26, 17, np.hypot(x - vx, z - vz) + 3 * middle)
        height, quick = mix(height, 0.85, near), quick * (1 - near)
    r.update(height=height.astype(np.float32), land=land, large=large, middle=middle, small=small, bank=bank, runnel=runnel, quick_in=quick, dyke=dyke, behind=behind, polder=polder, salt=salt, mcut=mcut,
             border=border, who=who, ditch=ditch, inland=inland, wet=wet, mound=mound, on_dyke=on_dyke, bluff=bluff, ramp_in=ramp, town=town, mount=mount, rock=rock, cause=-cw, way=way, sea=sea)
    # Hedges on the high ground around the bases: crooked lines on banks, with gaps.
    hx, hz = bend(w, SEED + 80, (60, 9), (20, 2.5))
    line, plot = parcels(hx, hz, 50, SEED + 81)
    gap = noise(x, z, 22, SEED + 82, 2) < -0.22
    away_ = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) for q in ALL_VENTS])
    calm = np.minimum(np.hypot(x - BASE[0][0], z - BASE[0][1]), np.hypot(x - BASE[1][0], z - BASE[1][1])) > 74
    r["hedge"] = ((line < 2.6) & ~gap & calm & (away_ > 24) & (r["ramp"] < -8) & (mound < -4) & (dyke < -12) & (river < -10) & (height > 3.6) & (np.maximum(inland, polder * (np.abs(x - 320) > 150)) > 0.6) & (p < -6)).astype(np.float32)
    r["plot"], r["line"] = plot, line
    r["houses"] = settle(w, r)
    built = np.zeros(w.shape, np.uint8)
    for name, hx_, hz_, turn in r["houses"]:
        a_, b_ = SIZE[name]
        c, q = np.cos(turn), np.sin(turn)
        dx, dz = x + 0.5 - hx_, z + 0.5 - hz_
        u, v = dx * c - dz * q, dx * q + dz * c
        inside = (np.abs(u) < a_ / 2) & (np.abs(v) < b_ / 2)
        if name == "gatehouse":
            inside &= np.abs(u) > 4.2
        built[inside & (built == 0)] = 1 if name in HELD else 2
    r["built"] = built
    return w, r


def settle(w, r):
    """The wall around the town, the keep on the rock, and houses; then farms and villages."""
    dice = np.random.default_rng(SEED + 5)
    out = [("keep", MOUNT[0], 212, 0.0), ("gatehouse", *GATE, 0.0)]
    ring = []
    for line in WALLS:
        for (ax, az), (bx, bz) in zip(line, line[1:]):
            long = np.hypot(bx - ax, bz - az)
            nx, nz = (bz - az) / long, -(bx - ax) / long
            if (ax - TOWN[0]) * nx + (az - TOWN[1]) * nz < 0:
                nx, nz = -nx, -nz                                        # outwards
            turn, first, last = np.arctan2(nx, nz), (0 if (ax, az) == line[0] else 4.4), long - 4.4
            count = int(np.ceil((last - first) / 8))
            gap = (last - first) / count
            for k in range(count):
                u = first + gap * (k + 0.5)
                out.append(("rampart", ax + (bx - ax) / long * u, az + (bz - az) / long * u, turn))
            out.append(("tower", bx, bz, turn))
            # Houses behind the wall.
            u = 8.0 if line[0] == (ax, az) else 10.0
            while u < long - 6:
                name = dice.choice(["norman-a", "norman-b"], p=[.6, .4])
                hx, hz = ax + (bx - ax) / long * u - nx * 11.5, az + (bz - az) / long * u - nz * 11.5
                if np.hypot(hx - TOWN[0], hz - TOWN[1]) > 24 and abs(hx - GATE[0]) > 13 and all(np.hypot(hx - q[0], hz - q[1]) > 11 for q in ring):
                    ring.append((hx, hz))
                    out.append((name, hx, hz, turn + np.pi))
                u += 3
    taken = [(q[1], q[2], 9) for q in out[1:]]
    def put(name, hx, hz, turn):
        half = max(SIZE[name]) / 2 + 1.5
        if any(np.hypot(hx - q[0], hz - q[1]) < half + q[2] for q in taken):
            return
        if pick(r["dyke"], [hx], [hz])[0] > -half - 7 or pick(r["mound"], [hx], [hz])[0] < 3 or pick(r["river"], [hx], [hz])[0] > -14:
            return
        taken.append((hx, hz, half))
        out.append((name, hx, hz, turn))
    for vx, vz, radius in VILLAGES + FAR_VILLAGES:
        for _ in range(60):
            put(dice.choice(["norman-a", "norman-b", "farmhouse", "windmill"], p=[.28, .36, .28, .08]), vx + dice.uniform(-radius, radius), vz + dice.uniform(-radius, radius), dice.choice([0, np.pi / 2, 0.3, -0.4]))
    return out


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land, river = r["large"], r["middle"], r["small"], r["land"], r["river"]
    fine = noise(x, z, 3.6, SEED + 20, 2)
    ragged = 0.5 * middle + 0.3 * small + 0.25 * fine
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    # The sands: grey silver, pale where they dry, dark and shining in the runnels.
    pic = lerp(c3("8d8067") * ones, c3("cdbb93"), step(0.05, 1.15, h + 0.30 * middle + 0.12 * fine))
    runs = ridges(x, z, 9, SEED + 31, octaves=3, stretch=2.8, turn=80)
    pic = pic * (1 - 0.13 * step(0.80, 0.98, runs) * step(1.3, 0.6, h))[..., None]
    pic = pic * (1 + 0.07 * noise(x, z, 4.5, SEED + 32, 3, stretch=2.4, turn=10) + 0.04 * noise(x, z, 2.2, SEED + 33, 1))[..., None]
    pic = lerp(pic, c3("dccaa2"), 0.55 * step(0.55, 0.95, r["bank"] + 0.25 * middle) * step(0.5, 1.1, h))
    pic = lerp(pic, c3("6d6350"), 0.60 * step(0.15, 0.8, r["runnel"]))
    pic = lerp(pic, c3("5c594a"), step(0.0, -1.6, h))
    # Quicksand: smooth, darker and wet, with rings where it has settled. That is how one knows it.
    q = r["quick_in"]
    rings = 0.5 + 0.5 * np.sin(r["quick"] * 1.25 + 2.2 * middle + 1.5 * small)
    pic = lerp(pic, lerp(c3("4f4532") * ones, c3("6f6248"), rings * 0.6), 0.92 * q)
    pic = lerp(pic, c3("a3987a"), 0.6 * step(0.05, 0.4, q) * step(0.9, 0.5, q))
    # Salt meadows, grazed short by sheep.
    m = lerp(c3("6f7d42") * ones, c3("9a9a5c"), step(-0.1, 0.7, large + ragged))
    m = lerp(m, c3("877480"), 0.45 * step(0.25, 0.7, noise(x, z, 33, SEED + 24, 3)))
    m = lerp(m, c3("7d624a"), 0.5 * step(5, 0, land + 4 * middle + 3 * small))
    m = m * (1 + 0.20 * noise(x, z, 5, SEED + 35, 3) + 0.10 * noise(x, z, 2.3, SEED + 36))[..., None]
    m = lerp(m, c3("4d4838"), step(0.2, 0.8, r["mcut"]))
    pic = lerp(pic, m, r["salt"] * step(-1.2, 1.0, land + fine))
    # Polders and the fields behind the bases: green and brown, each plot by itself.
    crops = np.stack([colour(t) for t in ("5f7a3a", "74883f", "8a8f4c", "a99a58", "6a5a40", "56703a", "7f7048", "93985a")])
    def plots(who, line, turn, broad):
        f = crops[(who * 997).astype(int) % len(crops)]
        u = x * np.cos(turn + 3 * who) + z * np.sin(turn + 3 * who)
        f = f * (1 + 0.09 * np.sin(u * 2 * np.pi / broad) + 0.10 * middle + 0.08 * fine)[..., None]
        return f
    f = plots(r["who"], r["border"], 0.2, 2.6)
    f = lerp(f, c3("3d4632"), 0.85 * step(0.3, 0.8, r["ditch"]))
    pic = lerp(pic, f, r["polder"])
    g = plots(r["plot"], r["line"], 1.1, 3.0)
    g = lerp(g, c3("5b7038"), 0.5)
    pic = lerp(pic, g, r["inland"] * step(-1, -6, r["plateau"]))
    pic = lerp(pic, c3("2f3d20"), 0.8 * blur(r["hedge"], 0.8))
    # The plateaus: short grass and gorse on granite.
    wander = noise(x, z, 9, SEED + 29, 4, rough=0.65)
    t = lerp(c3("617a3e") * ones, c3("97925a"), step(-0.5, 0.8, 0.8 * large + 0.5 * middle + 0.5 * wander))
    t = lerp(t, c3("a5895c"), 0.55 * step(0.30, 0.65, noise(x, z, 30, SEED + 25, 4) + 0.3 * wander))
    t = t * (1 + 0.20 * noise(x, z, 4.2, SEED + 37, 3) + 0.10 * noise(x, z, 2.1, SEED + 38))[..., None]
    high = step(0.5, 0.75, r["bluff"] + 0.25 * fine)
    pic = lerp(pic, t, high)
    people = step(-5, 0, r["mound"])
    pic = lerp(pic, lerp(c3("8d8162") * ones, c3("7b8450"), step(-0.3, 0.5, middle + small)), people)
    # The dyke and its road, the causeway, the ramps.
    pic = lerp(pic, lerp(c3("647a3c") * ones, c3("84904f"), 0.5 + middle), step(-14, -11, r["dyke"]) * r["on_dyke"])
    tar = np.maximum(step(-5.2, -4.0, r["dyke"] + 0.5 * fine) * (r["on_dyke"] > 0.9), step(-5.4, -4.2, r["cause"] + 0.6 * fine) * (r["way"] > 0.5))
    stone = lerp(c3("7a766d") * ones, c3("9a9484"), step(-0.4, 0.6, middle + 0.6 * small))
    pic = lerp(pic, stone, 0.92 * tar)
    earth = step(4, 9, r["ramp"] + 4 * middle) * step(0.02, 0.1, r["fall"]) * step(1.0, 0.92, r["fall"])
    pic = lerp(pic, lerp(c3("957f5c") * ones, c3("b3a17a"), 0.5 + small), 0.85 * earth)
    # Granite: grey with ochre lichen, black weed at the foot where the sea stands.
    lean = slope(blur(h, 0.8))
    crag = r["mount"] & (h > 1.0) & ((r["town"] > 1) | (h > 7))
    skerry = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in SKERRIES]) < 2
    steep = np.maximum(np.maximum(step(0.55, 1.0, lean + 0.15 * fine), (crag & (h > 7)).astype(np.float32)) * step(0.8, 1.6, h) * (r["dyke"] < -15) * (r["way"] < 0.3), (skerry & (h > 0.8)).astype(np.float32))
    rock = lerp(c3("5f5b53") * ones, c3("928a7a"), 0.5 + 0.8 * noise(x, z, 5, SEED + 43, 3))
    rock = rock * (1 - 0.25 * step(0.55, 0.9, ridges(x, z, 7, SEED + 48, octaves=3)))[..., None]
    rock = lerp(rock, c3("9a8a55"), 0.4 * step(0.2, 0.6, noise(x, z, 9, SEED + 44, 3)))
    rock = lerp(rock, c3("353a2a"), 0.8 * step(3.2, 2.2, h + 0.5 * small) * step(0.3, 0.8, h))
    pic = lerp(pic, rock, 0.95 * steep)
    pic = lerp(pic, c3("4c6032"), 0.85 * crag * step(1.1, 0.5, lean) * step(-0.25, 0.15, noise(x, z, 16, SEED + 45, 3)) * step(4, 6, h))
    cobble = r["mount"] & (r["town"] < 1) & (h < 6.6)
    pic = lerp(pic, lerp(c3("6b655a") * ones, c3("8f8673"), 0.5 + 0.6 * small + 0.3 * fine), cobble.astype(np.float32) * 0.95)
    pic *= (1 + 0.05 * fine + 0.05 * large)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep, tar=np.maximum(tar, cobble), high=high, earth=earth, people=people)


def decks():
    cz, cx = np.mgrid[0:HIGH // 2, 0:WIDE // 2] * 2 + 1
    out = np.full(cz.shape, np.nan)
    for _, a, b in BRIDGES:
        out[(cx > a[0]) & (cx < b[0]) & (np.abs(cz - a[1]) < 8)] = DECK
    return out


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    kind[(share(step(0.42, 0.22, r["height"] + 0.2 * r["middle"] - 0.4 * r["bank"])) > 0.5) & (h > -0.7)] = KINDS.index("mud")
    kind[share(r["quick_in"]) > 0.5] = KINDS.index("quicksand")
    kind[share(r["salt"]) > 0.5] = KINDS.index("meadow")
    kind[(share(r["polder"]) > 0.5) | (share(r["inland"]) > 0.4)] = KINDS.index("field")
    kind[share(r["river"]) > -3] = KINDS.index("mud")
    kind[(share(r["bluff"]) > 0.5) | (share(r["mound"]) > -5)] = KINDS.index("grass")
    kind[share(r["hedge"]) > 0.45] = KINDS.index("hedge")
    kind[(share(r["dyke"]) > -6.5) & (share(r["on_dyke"]) > 0.6)] = KINDS.index("road")
    kind[(share(r["ramp"]) > 3) & (share(r["fall"]) > 0.04) & (share(r["fall"]) < 0.96)] = KINDS.index("road")
    rock = (share(r["mount"]) > 0.5) & (h > 1.4) & (share(r["town"]) > 1)
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1
    for q in SKERRIES:
        rock |= (np.hypot(cx - q[0], cz - q[1]) < q[2] + 3) & (h > 1.6)
    kind[rock] = KINDS.index("rock")
    kind[(share(r["mount"]) > 0.5) & (share(r["town"]) < 1) & (h > 5)] = KINDS.index("road")
    kind[share(r["way"]) > 0.6] = KINDS.index("road")
    built = share(r["built"] == 1), share(r["built"] == 2)
    kind[built[0] >= 0.5] = KINDS.index("wall")
    kind[built[1] >= 0.5] = KINDS.index("block")
    kind[(share(r["mount"]) > 0.5) & (h > 8)] = KINDS.index("block")                # nobody climbs the rock
    return h, kind


def plan(w, h, kind):
    rows = [row.split(",") for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:]]
    percent = np.array([int(row[4]) for row in rows])[kind]
    fair = Fair(h, percent, BASE, FLEET, decks=decks(), facing=True)
    time = lambda s, p, k=0: fair.ways[s][k][int(p[1] // 2), int(p[0] // 2)]
    print(f"base to base {time(0, BASE[1]):.0f} s at Ebb; to the town {time(0, TOWN):.0f} and {time(1, TOWN):.0f} s; to the bridges {time(0, BRIDGES[0][1]):.0f} and {time(1, BRIDGES[0][2]):.0f} s")
    free = nd.distance_transform_edt(~np.isin(kind, [KINDS.index(k) for k in ("wall", "block", "hedge", "quicksand", "road", "rock")])) * 2 > 14
    flats, dry, deep = fair.room(0.2, 1.55, 11) & free, fair.room(3.1, 99, 17.5) & free, nd.distance_transform_edt(h < -1.6) * 2 > 12
    vents = []
    for names, places, fits, kinds in ((("West Hill Vent", "East Hill Vent"), [VENTS[0][0]], dry, (0,)), (("North-West Sea Vent", "North-East Sea Vent"), [(100, 60), (44, 84)], deep, (1,)),
                                       (("West Polder Vent", "East Polder Vent"), [VENTS[0][1]], dry, (0,)), (("West Skerry Vent", "East Skerry Vent"), [VENTS[0][2]], flats, (0, 1))):
        found = [fair.pair(p, fits, kinds=kinds) for p in places]
        print(names[0], [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        vents.append({"names": names, "places": [f[0] for f in found]})
    vents.append({"names": ["Mount Vent"], "places": [[[TOWN[0] * 1000 + 1000, TOWN[1] * 1000 + 1000]]]})
    salvage = []
    for places in ([(262, 342), (214, 176)], [(252, 178), (230, 340)]):
        found = [fair.pair(p, fair.room(0.1, 1.6, 5) & free, kinds=(0,)) for p in places]
        print("salvage", [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        salvage.append([f[0] for f in found])
    mm = lambda p: [int(p[0] * 1000), int(p[1] * 1000)]
    start = lambda n: {"land": mm(BASE[n]), "sea": mm(FLEET[n]), "harbour": mm(YARD[n]), "front": mm(FRONT[n]), "landReach": 42, "seaReach": 24}
    write_plan(NAME, {
        "title": "Bay of the Mount", "about": "Normandy. The greatest tide of all: at Ebb a plain of sand with a walled town on a rock in the middle, at Flood a sea with an island in it.",
        "practice": False, "mirror": False, "facing": True, "starts": [start(0), start(1)], "vents": vents, "salvage": salvage,
        "bridges": [{"name": n, "from": mm(a), "to": mm(b), "wide": 16000, "deck": round(DECK * 1000)} for n, a, b in BRIDGES],
        "lands": [["Sands", "The widest and fastest way at Ebb. The Flood covers all of it."], ["Quicksand", "Dark rings in the sand. Whoever stands still there sinks, so drive on."],
                  ["Town on the rock", "One gate, and walls that soldiers hold. At Flood an island: only hovercraft and aircraft come and go."], ["Salt meadows and dyke road", "Soft but never deep. The road with its two bridges is the only way for tanks at Flood."],
                  ["Fields with hedges", "Hedges stop wheels, slow tanks and hide soldiers."]]})


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    h = r["height"]
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("ripples", 0.8 * step(1.2, 0.5, h) * step(-1.5, 0, h))
    lay("wet", np.maximum(0.9 * step(0.2, 0.7, r["runnel"]), r["quick_in"]))
    lay("meadow", np.maximum(r["salt"], np.maximum(r["polder"], r["inland"])))
    lay("grass", np.maximum(more["high"], more["people"]))
    lay("soil", 0.85 * more["earth"])
    lay("rock", more["steep"])
    lay("paving", more["tar"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    all_ = []
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.0: all_.append((name, x, z, size, turn, sink))
    for name, hx, hz, turn in r["houses"]:
        put(name, hx, hz, 1.0, turn)
    # Hedges in pieces along their lines.
    gz, gx = np.gradient(blur(r["line"], 1.5), GRID)
    spots = scatter(dice, "hedge", 0.95 * r["hedge"], 120000, (0.85, 1.15), 0.2, gap=4.4)
    for name, hx, hz, size, _, sink in spots:
        turn = np.arctan2(float(pick(gx, [hx], [hz])[0]), float(pick(gz, [hx], [hz])[0]))
        all_.append((name, hx, hz, size, turn, sink))
    add("sheep", np.where((h > 3.25) & (np.maximum(r["polder"], np.maximum(r["inland"], r["bluff"])) > 0.8) & (r["hedge"] < 0.5) & (slope(h) < 0.25) & (r["ramp"] < -6) & (r["mound"] < -6) & (noise(x, z, 60, SEED + 46, 2) > 0.22) & (r["dyke"] < -16) & (np.minimum(np.hypot(x - BASE[0][0], z - BASE[0][1]), np.hypot(x - BASE[1][0], z - BASE[1][1])) > 62), 0.10, 0), 26000, (0.95, 1.1), 0.0, gap=7)
    away = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) for q in ALL_VENTS]) > 26
    for px, pz, turn, rows in ((196, 172, 1.35, 7), (450, 152, 1.75, 8), (330, 128, 1.5, 6)):
        for n in range(rows):
            for m in range(5):
                qx, qz = px + (n - rows / 2) * 6 * np.cos(turn) + (m - 2) * 8.4 * np.sin(turn) * 0 + (m - 2) * 8.4 * np.cos(turn + np.pi / 2), pz - (n - rows / 2) * 6 * np.sin(turn) - (m - 2) * 8.4 * np.sin(turn + np.pi / 2)
                if -0.7 < pick(h, [qx], [qz])[0] < 1.4 and pick(away, [qx], [qz])[0]:
                    put("mussel-poles", qx, qz, 1.0, turn + np.pi / 2, 0.2)
    for tx_, tz_, turn in ((168, 258, 0.7), (356, 326, 2.0), (474, 262, 1.1), (300, 372, 2.6)):
        put("trawler", tx_, tz_, 1.0, turn, 0.1)
    wood = (r["mount"] & (h > 4) & (h < 14) & (slope(blur(h, 1.2)) < 1.2) & (r["town"] > 5)) | ((r["mound"] > -6) & (r["mound"] < 2) & (r["dyke"] < -12))
    add("jungle", np.where(wood & (blur((r["built"] > 0).astype(np.float32), 2) < 0.02), 0.6 * (r["way"] < 0.01) * (np.hypot(x - GATE[0], z - GATE[1]) > 24), 0), 60000, (0.46, 0.75), 0.4, gap=5)
    add("jungle", np.where((w.outside > 6) & (r["inland"] > 0.6) & (noise(x, z, 48, SEED + 47, 3) > 0.32), 0.7, 0), 60000, (0.7, 1.2), 0.4, gap=7)
    add("shrub", np.where((r["bluff"] > 0.9) & (r["plateau"] > 2) & (r["plateau"] < 9) & (r["ramp"] < -4), 0.2, 0), 60000, (0.25, 0.44), 0.03)
    # A market in the square: goods along the houses, never where an extractor stands.
    for a in np.arange(0, 2 * np.pi, 0.42):
        qx, qz = TOWN[0] + np.cos(a) * 25 + dice.uniform(-2, 2), TOWN[1] + np.sin(a) * 23 + dice.uniform(-2, 2)
        if abs(qx - GATE[0]) > 9 and pick(r["built"], [qx], [qz])[0] == 0 and dice.random() < 0.6:
            put(dice.choice(["crates", "drums"]), qx, qz, dice.uniform(0.7, 1.0), dice.uniform(0, 6.28), 0.05)
    skerry = np.minimum.reduce([np.hypot(x - q[0], z - q[1]) - q[2] for q in SKERRIES])
    add("boulder", np.where(((np.abs(skerry) < 5) | (r["mount"] & (np.abs(np.hypot(x - MOUNT[0], z - MOUNT[1]) - 63) < 6) & (r["way"] < 0.01) & (z < 300))) & (h > -0.5) & (h < 2.6), 0.5, 0), 40000, (0.5, 1.3), 0.4, power=2, gap=5)
    add("stone", np.where((np.abs(r["bluff"] - 0.4) < 0.38) & (r["ramp"] < -2), 0.4, 0) + np.where((np.abs(skerry) < 7) & (h > -0.5), 0.5, 0), 90000, (0.2, 0.7), 0.1, power=2)
    return all_


if __name__ == "__main__":
    import sys
    draw.main(sys.modules[__name__])
