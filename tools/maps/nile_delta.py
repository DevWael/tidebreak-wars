"""
Nile Delta, after Egypt. The river comes from the south, splits into two arms and runs into the sea in the north. Between
desert in the west and desert in the east lies black earth in fine strips, with ditches, palms and villages on mounds. Every
Flood covers the fields, as the Nile did for thousands of years. Then only the roads on the dykes and three bridges carry
tanks, and the town between the arms lies like an island. The sides face each other like left and right hand.
"""
import draw
from land import *
from pack import KINDS, ROOT, write_plan

NAME = "nile-delta"
WIDE, HIGH = 640, 576
SEED = 211
LOOK = {"sun": [-46, -38], "sun_colour": "ffe2b4", "sun_energy": 2.2, "sky_top": "5b86ab", "sky_horizon": "e6d6b8", "exposure": 0.90, "saturation": 1.03, "water": [1.75, 1.02, 0.66]}

# The two halves are drawn apart, so that nobody sees a mirror: only the ways are equally long. First the west, then the east.
BASE = [(100, 332), (538, 308)]
FLEET = [(96, 134), (556, 122)]
YARD = [(112, 220), (532, 196)]
FRONT = [(146, 336), (498, 314)]
PLATEAU = [[(-60, 262), (30, 252), (84, 250), (140, 254), (166, 284), (172, 330), (168, 372), (146, 402), (92, 412), (20, 416), (-60, 430)],
           [(700, 240), (630, 226), (566, 222), (506, 232), (478, 258), (468, 306), (476, 350), (502, 380), (556, 392), (612, 412), (700, 396)]]
RAMPS = [[([(148, 334), (176, 333), (202, 336)], 3.7), ([(112, 390), (120, 418), (136, 448)], 3.7), ([(136, 272), (160, 246), (182, 224)], 2.5)],
         [([(494, 316), (468, 326), (444, 344)], 3.7), ([(532, 372), (526, 404), (508, 432)], 3.7), ([(508, 250), (488, 226), (468, 202)], 2.5)]]
SHORE = [(-340, 168), (-120, 190), (-20, 186), (40, 200), (84, 238), (130, 242), (154, 208), (160, 164), (158, 120), (172, 84), (212, 82), (250, 108), (292, 116), (340, 90), (392, 96), (412, 116),
         (456, 134), (478, 158), (476, 186), (500, 214), (550, 216), (592, 190), (636, 148), (700, 160), (820, 200), (980, 172)]
NILE = [(312, 1000, 32, 3.6), (300, 860, 31, 3.6), (318, 720, 31, 3.6), (338, 610, 30, 3.6), (326, 524, 26, 3.4)]
ARM = [[*NILE, (304, 470, 23, 3.0), (274, 440, 18, 2.8), (248, 404, 16, 2.7), (234, 366, 16, 2.8), (239, 334, 17, 3.0), (254, 292, 16, 2.8), (242, 250, 16, 2.6), (212, 214, 17, 2.7), (196, 170, 20, 2.8), (194, 126, 23, 3.2), (188, 84, 32, 4.4), (176, 36, 50, 6.0)],
       [*NILE, (348, 468, 26, 3.0), (388, 440, 25, 2.9), (414, 400, 24, 2.8), (404, 366, 23, 2.9), (401, 343, 23, 3.0), (408, 300, 24, 2.9), (428, 262, 22, 2.7), (430, 222, 22, 2.7), (420, 176, 26, 2.9), (432, 130, 30, 3.3), (450, 84, 38, 4.4), (466, 36, 52, 6.0)]]
FORDS = [[(246, 400, 17), (229, 234, 17)], [(415, 398, 20), (430, 238, 20)]]                   # x, z and half the length along the river
LAGOON = [(262, 142), (290, 124), (336, 118), (368, 130), (376, 152), (352, 178), (312, 170), (284, 186), (264, 172)]
INLET = [(338, 152), (350, 122), (344, 96), (352, 62)]
TOWN = [(260, 330), (268, 303), (290, 284), (320, 291), (342, 279), (366, 298), (379, 326), (372, 350), (350, 361), (340, 382), (348, 408), (347, 434), (329, 446), (312, 431), (305, 404), (288, 384), (268, 368), (256, 349)]
STREET = [(258, 331), (290, 326), (330, 334), (378, 338)]
VILLAGES = [(166, 516, 26, 3), (203, 276, 22, 2), (62, 494, 20, 1), (468, 524, 30, 4), (566, 474, 22, 2), (392, 556, 19, 1)]        # x, z, radius and houses
DYKES = [[[(196, 335), (207, 338)], [(130, 442), (166, 452), (216, 430)], [(203, 339), (204, 384), (216, 430), (234, 474), (258, 510), (289, 531)]],
         [[(446, 343), (436, 351)], [(510, 428), (506, 454), (480, 480), (436, 488), (396, 502), (362, 516)], [(445, 346), (454, 382), (449, 420), (432, 452), (420, 490)]]]
TRACKS = [[[(178, 226), (202, 246), (203, 276), (201, 330)], [(166, 516), (170, 456)], [(62, 494), (110, 470), (142, 460)], [(318, 288), (330, 250), (300, 222)]],
          [[(466, 204), (458, 250), (456, 300), (446, 336)], [(468, 524), (456, 486)], [(566, 474), (512, 442)], [(392, 556), (400, 502)]]]
BRIDGES = [("West Bridge", (213, 338), (264.4, 330)), ("East Bridge", (372, 336), (430.4, 349.8)), ("Great Nile Bridge", (296.6, 530), (355.4, 518))]
DECK, ROAD = 3.72, 3.66
VENTS = [[(44, 362), (112, 548), (268, 238)], [(598, 342), (530, 530), (374, 240)]]
ALL_VENTS = VENTS[0] + VENTS[1]
PYRAMIDS = [(-96, 470, 62, 31), (-176, 566, 58, 29), (-226, 648, 34, 17)]          # x, z, half a side, height; to the west of the river, as in Giza
HOUSES = {"house-a": (10, 10), "house-b": (14, 10), "house-c": (12, 12), "apartments": (16, 12), "clock-tower": (20, 20), "water-tower": (8, 8), "dovecote": (6, 6)}
CLOSED = {"apartments", "clock-tower", "water-tower", "dovecote"}
FAR_VILLAGES = [(150, 660, 30), (240, 760, 34), (430, 680, 30), (520, 780, 34), (90, 800, 30), (380, 830, 26), (590, 660, 24)]


def one_side(w, n):
    s = SEED + 1000 * n
    x, z = w.x, w.z
    r = {}
    bx, bz = bend(w, s + 20, (90, 8), (32, 6), (12, 2.4), (5, 1))
    r["plateau"] = area(bx, bz, PLATEAU[n])
    ramp, fall, foot = np.full(w.shape, -99, np.float32), np.zeros(w.shape, np.float32), np.zeros(w.shape, np.float32)
    for m, (line, low) in enumerate(RAMPS[n]):
        c = curve([(*p, 0) for p in line], 2)
        jx, jz = bend(w, s + 30 + m, (40, 3), (14, 1.2))
        far, at, _ = near_line(jx, jz, c)
        better = 20 - far > ramp
        ramp[better], fall[better], foot[better] = (20 - far)[better], (at / (len(c) - 1))[better], low
    r["ramp"], r["fall"], r["foot"] = ramp, fall, foot
    # Dykes and tracks are the work of people: nearly straight, so they bend only a little.
    jx, jz = bend(w, s + 35, (70, 1.6))
    line = lambda lines: np.minimum.reduce([near_line(jx, jz, curve([(*p, 0) for p in l], 3))[0] for l in lines])
    r["dyke"], r["track"] = -line(DYKES[n]), -line(TRACKS[n])
    bx, bz = bend(w, s + 40, (120, 9), (40, 4), (14, 1.6))
    c = curve(ARM[n])
    # Near the bridges the river keeps to its banks.
    calm = np.minimum.reduce([np.hypot(x - (a[0] + b[0]) / 2, z - (a[1] + b[1]) / 2) for _, a, b in BRIDGES])
    k = step(24, 60, calm)
    far, at, side = near_line(mix(x, bx, k), mix(z, bz, k), c)
    width = along(c, at, 2) * (1 + 0.12 * k * noise(x, z, 60, s + 45))
    r["river"] = width - far
    r["deep"] = along(c, at, 3) * step(1.0, 0.5, far / width)
    ford = np.zeros(w.shape, np.float32)
    for fx, fz, half in FORDS[n]:
        ford = np.maximum(ford, step(half + 9, half - 3, np.hypot(x - fx, z - fz) + 3 * noise(x, z, 15, s + 47)))
    r["ford"] = ford
    mound = np.full(w.shape, -999, np.float32)
    bx, bz = bend(w, s + 60, (40, 10), (14, 3.5))
    for vx, vz, radius, *_ in (VILLAGES + FAR_VILLAGES if n == 0 else []):
        mound = np.maximum(mound, radius - np.hypot(bx - vx, bz - vz))
    r["mound"] = mound
    return r


def build():
    w = World(WIDE, HIGH, facing=True)
    x, z = w.x, w.z
    a, b = one_side(w, 0), one_side(w, 1)
    r = {k: np.maximum(a[k], b[k]) for k in a}
    for k in ("fall", "foot"):
        r[k] = np.where(a["ramp"] >= b["ramp"], a[k], b[k])
    r["deep"] = np.maximum(np.where(a["river"] > 0, a["deep"], 0), np.where(b["river"] > 0, b["deep"], 0))
    large, middle, small = noise(x, z, 130, SEED + 1, 3), noise(x, z, 42, SEED + 2, 3), noise(x, z, 11, SEED + 3, 3)
    bx, bz = bend(w, SEED + 10, (150, 15), (50, 10), (18, 4), (6, 1.4))
    land = area(bx, bz, SHORE + [(1500, 1500), (-900, 1500)])
    bx, bz = bend(w, SEED + 12, (44, 9), (16, 5), (6, 1.6))
    lagoon = area(bx, bz, LAGOON)
    bx, bz = bend(w, SEED + 14, (44, 6), (15, 3), (6, 1))
    town = area(bx, bz, TOWN)
    river, p = r["river"], r["plateau"]

    # ---- The sea: a flat shelf of silt, bars of sand before the mouths ----
    away = -land
    height = np.interp(away, [-12, 0, 12, 34, 70, 200], [1.9, 0.3, -0.5, -1.7, -3.2, -6.0]) + 0.3 * middle * step(8, 30, away) + 0.3 * large * step(20, 60, away)
    bars = step(0.35, 0.62, noise(x, z, 40, SEED + 4, 3, stretch=2.4)) * step(8, 18, away) * step(60, 34, away)
    height = np.maximum(height, mix(height, -0.5 + 0.2 * small, bars))

    # ---- Black earth: blocks of fields with a ditch around each, at slightly different heights, so that they flood one by one ----
    jx, jz = bend(w, SEED + 16, (120, 10), (40, 2))
    border, who = parcels(jx * 0.78, jz * 1.24 + 90, 58, SEED + 17)
    ditch = step(2.3, 0.7, border)
    fields = 0.82 + 0.72 * np.mod(who * 7.13, 1) + 0.06 * large
    ways = np.maximum(r["dyke"], r["track"])
    cut = ditch * step(-4, -8, ways) * step(-3, -8, river) * step(-2, -8, town) * step(-2, -7, r["mound"]) * step(-2, -14, lagoon)
    low = fields - 0.85 * cut
    dune_bar = 2.3 + 0.8 * step(0.0, 0.7, noise(x, z, 26, SEED + 18, 2)) + 0.15 * small
    coast = step(40, 24, land)                                                    # dunes along the beach
    height = mix(height, mix(low, dune_bar, coast * step(-6, -16, river)), step(2, 16, land))
    # Banks of the river: a little higher than the fields, as the river made them.
    bank = step(-18, -3, river) * step(12, 24, land)
    height = height + 0.45 * bank * (1 - cut)

    # ---- The desert: it rises from the fields on both sides ----
    edge = np.interp(z, [-320, 200, 260, 420, 470, 576, 900], [150, 150, 150, 120, 84, 66, 60]) + 15 * noise(x, z, 70, SEED + 21, 3)
    east = WIDE - np.interp(z, [-320, 200, 250, 390, 440, 500, 576, 900], [146, 146, 150, 124, 78, 66, 92, 50]) - 15 * noise(x, z, 70, SEED + 19, 3)
    sand = np.maximum(edge - x, x - east)                                # metres into the desert
    ridge = ridges(x + 9 * middle, z, 46, SEED + 22, octaves=2, stretch=2.6, turn=62)
    waves = blur(ridge ** 2.2, 1.6)
    desert = 3.3 + 1.0 * step(4, 50, sand) + 0.4 * large + 3.4 * waves * step(16, 60, sand) + 0.12 * small
    desert = desert + step(30, 200, w.outside * step(30, 90, sand)) * (3 + 5 * step(-0.2, 0.8, noise(x, z, 160, SEED + 23, 2)))
    on_sand = step(-10, 8, sand) * step(6, 22, land)
    height = mix(height, desert, on_sand)

    # ---- River, lagoon ----
    marsh = -0.75 + 0.55 * step(0.1, 0.6, noise(x, z, 18, SEED + 24, 3)) + 0.12 * small
    height = mix(height, np.minimum(height, marsh), step(-3, 6, lagoon))
    inlet = near_line(jx, jz, np.array(INLET, float))[0]
    height = mix(height, np.minimum(height, -1.0), step(11, 6, inlet))
    # A harbour beside each base, deep at every tide.
    for px, pz in YARD:
        basin = np.hypot((x - px) / 1.15, z - pz + 8) + 11 * noise(x, z, 34, SEED + 25, 3)
        height = mix(height, np.minimum(height, -2.4 + 0.2 * small), step(40, 29, basin))
    wet = step(-6, 4, river + 1.4 * middle)
    bed = -np.maximum(r["deep"], 1.0) * (1 + 0.08 * large)
    bed = mix(bed, np.maximum(bed, -0.62 + 0.08 * small), r["ford"])
    height = mix(height, np.minimum(height, bed), wet)
    flat_shore = step(-14, -1, river) * r["ford"]                                 # easy ways down to the fords
    height = np.where(river < 4, mix(height, np.minimum(height, 0.5), flat_shore * 0.8), height)

    # ---- What people heaped up ----
    mounds = np.maximum(step(-9, 1, town) * 4.0, step(-8, 1, r["mound"]) * 3.9)
    height = np.where(mounds > 0, np.maximum(height, mounds + 0.05 * small), height)
    dyke = step(-12.5, -6.6, r["dyke"])
    high = 7.0 + 0.35 * large + 0.08 * middle
    broken = p + 2.4 * noise(x, z, 10, SEED + 26, 3) * step(12, 2, np.abs(p))
    bluff = step(-4.5, 1.6, broken)
    ramp = step(-2, 5, r["ramp"])
    under = height
    height = mix(height, high, bluff)
    height = np.where(dyke > 0, mix(height, np.maximum(height * (r["dyke"] < -7), ROAD), dyke * (1 - bluff)), height)
    height = mix(height, mix(high, r["foot"], np.clip((r["fall"] - 0.10) / 0.86, 0, 1)), ramp)
    even, on = blur(height, 5), step(-8, -4.5, r["track"]) * (height > 0.4) * (1 - ramp) * (1 - dyke) * (np.abs(bluff - 0.5) > 0.45)
    height = mix(height, even, on)
    height = pads(w, height, ALL_VENTS, both=False)
    for px, pz, half, top in PYRAMIDS:
        c, q = np.cos(0.05), np.sin(0.05)
        d = np.maximum(np.abs((x - px) * c + (z - pz) * q), np.abs((z - pz) * c - (x - px) * q))
        height = np.where(d < half + 14, mix(height, 7.0, step(half + 14, half + 2, d)), height)
        height = np.maximum(height, np.where(d < half, 7.0 + np.floor(top * (1 - d / half) / 1.1) * 1.1, -99))
    r.update(height=height.astype(np.float32), land=land, lagoon=lagoon, town=town, large=large, middle=middle, small=small, border=border, who=who, cut=cut, sand=sand, on_sand=on_sand, waves=waves,
             bluff=bluff, ramp_in=ramp, wet=wet, dyke_in=dyke, coast=coast, bars=bars, bank=bank)
    r["street"] = near_line(x, z, curve([(*p, 0) for p in STREET], 3))[0]
    r["houses"] = settle(w, r)
    built = np.full(w.shape, 0, np.uint8)
    for name, hx, hz, turned in r["houses"]:
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        built[(np.abs(x + 0.5 - hx) < a / 2) & (np.abs(z + 0.5 - hz) < b / 2)] = 2 if name in CLOSED else 1
    r["built"] = built
    busy = np.minimum.reduce([-r["dyke"] - 7, -r["track"] - 5, -r["ramp"] - 2, -river - 2, land - 20, -town - 3, -r["mound"] - 1] + [np.hypot(x - a, z - b) - 24 for a, b in ALL_VENTS])
    near_people = np.maximum(step(-46, -20, r["mound"]), 0.8 * step(-40, -24, river))
    clear = (busy > 0) & (r["on_sand"] < 0.2) & (height > 0.5) & (lagoon < -8)
    grove = shared(w, noise(x, z, 34, SEED + 28, 3) + 0.95 * near_people, clear, BASE[0], 0.86, other=BASE[1])
    r["grove"] = ((grove > 0.86) & clear).astype(np.float32)
    # Reeds: around the lagoon, on its islets and along the river.
    swamp = step(-14, -6, lagoon) * (height < 1.5) * (height > -0.62)
    r["reeds"] = ((np.maximum(swamp, 0.8 * (np.abs(river + 1) < 6) * (land > 30) * (r["ford"] < 0.1)) > 0.5) & (noise(x, z, 15, SEED + 29, 3) > -0.12) & (r["dyke"] < -9) & (r["track"] < -6) & (np.minimum.reduce([np.hypot(x - a, z - b) for a, b in ALL_VENTS]) > 22)
                  & (height > -0.8) & (height < 2.2) & (inlet > 9)).astype(np.float32)
    return w, r


def settle(w, r):
    """Houses stand on the cells of the rules, so their corners are even numbers. Between them stay lanes that a tank fits through."""
    dice = np.random.default_rng(SEED + 5)
    out = [("clock-tower", 324, 308, False), ("dovecote", 301, 363, False), ("water-tower", 352, 304, False)]
    taken = [(hx, hz, *HOUSES[name]) for name, hx, hz, _ in out]
    middle = lambda hx: np.interp(hx, *zip(*STREET))
    street = lambda hx, hz, a, b: abs(hz - middle(hx)) < 9 + b / 2 or (abs(hx - 322) < 6 + a / 2 and hz < 392) or (abs(hx - 326) < 15 + a / 2 and 320 < hz < 352 + b / 2)
    def put(name, hx, hz, turned, gap, inside):
        a, b = HOUSES[name][::-1] if turned else HOUSES[name]
        hx, hz = 2 * round((hx - a / 2) / 2) + a / 2, 2 * round((hz - b / 2) / 2) + b / 2
        if any(abs(hx - q[0]) < (a + q[2]) / 2 + (1.9 if gap > 3 else gap) and abs(hz - q[1]) < (b + q[3]) / 2 + gap for q in taken):
            return
        corners = [(hx + i * (a / 2 + 2), hz + j * (b / 2 + 2)) for i in (-1, 1) for j in (-1, 1)]
        if not all(pick(inside, [cx], [cz])[0] > 0 for cx, cz in corners) or any(pick(np.maximum(r["dyke"], r["track"]), [cx], [cz])[0] > -5 for cx, cz in corners):
            return
        if pick(r["town"], [hx], [hz])[0] > 0 and street(hx, hz, a, b):
            return
        taken.append((hx, hz, a, b))
        out.append((name, hx, hz, turned))
    # The town: rows of houses along the main street and behind it.
    for gx in (274, 289, 304, 319, 335, 351, 366):
        for row in (-16, -33, 16, 33, 50, 67, 84, 101):
            name = dice.choice(["house-a", "house-b", "house-c", "apartments"], p=[.34, .26, .30, .10])
            put(name, gx + dice.uniform(-.8, .8), middle(gx) + row + dice.uniform(-.8, .8), dice.random() < 0.3 and name == "house-b", 3.5, r["town"])
    for vx, vz, radius, most in VILLAGES:
        before = len(out)
        for _ in range(400):
            if len(out) - before < most:
                put(dice.choice(["house-a", "house-b", "house-c"], p=[.46, .25, .29]), vx + dice.uniform(-radius, radius), vz + dice.uniform(-radius, radius), dice.random() < 0.5, 3, r["mound"])
    for vx, vz, radius in FAR_VILLAGES:
        for _ in range(60):
            put(dice.choice(["house-a", "house-b", "house-c", "apartments"], p=[.4, .25, .25, .1]), vx + dice.uniform(-radius, radius), vz + dice.uniform(-radius, radius), dice.random() < 0.5, 3, r["mound"])
    return out


CROPS = ["5f7f34", "6f8c3a", "86953f", "b59f55", "c4ad62", "4c6a30", "6b5238", "5a4430", "7b8a44", "93a04c"]


def paint(w, r):
    x, z, h = w.x, w.z, r["height"]
    large, middle, small, land, river = r["large"], r["middle"], r["small"], r["land"], r["river"]
    fine = noise(x, z, 3.6, SEED + 40, 2)
    c3 = lambda t: colour(t)[None, None, :]
    lerp = lambda a, b, t: a + (b - a) * np.clip(t, 0, 1)[..., None]
    ones = np.ones((*h.shape, 1), np.float32)
    # Sea and river bed: pale sand off the coast, brown silt where the river brings it.
    pic = lerp(c3("7d7455") * ones, c3("d8c598"), step(-3.4, 0.4, h + 0.5 * middle))
    silt = np.maximum(step(-26, 10, river), 0.8 * step(-10, 0, r["lagoon"]))
    pic = lerp(pic, lerp(c3("5a4a33") * ones, c3("8a7450"), step(-0.5, 0.6, middle + 0.5 * small)), 0.85 * silt)
    beach = step(-4, 4, land) * step(-4, -14, river)
    pic = lerp(pic, lerp(c3("d9c394") * ones, c3("e6d6ae"), 0.5 + middle), beach)
    # Strips of crops: each block has its own direction, each strip its own crop.
    who = r["who"]
    turn = np.where(np.mod(who * 13.7, 1) < 0.5, 0.0, np.pi / 2) + 0.5 * (np.mod(who * 29.3, 1) - 0.5) + 0.12
    u, v = x * np.cos(turn) + z * np.sin(turn), z * np.cos(turn) - x * np.sin(turn)
    broad = 7.5 + 6 * np.mod(who * 41.1, 1)
    strip, half = np.floor(u / broad), np.floor(v / (34 + 30 * np.mod(who * 17.9, 1)))
    luck = np.mod(np.sin(strip * 12.9898 + who * 978.233 + half * 37.719) * 43758.5453, 1)
    crops = np.stack([colour(c) for c in CROPS])
    crop = crops[np.clip((luck * len(CROPS)).astype(int), 0, len(CROPS) - 1)]
    crop = crop * (1 + 0.10 * np.sin(u * 2 * np.pi / 1.5) * step(0.2, 0.5, np.mod(luck * 7.7, 1)) + 0.12 * fine + 0.10 * middle)[..., None]
    seam = np.minimum(np.mod(u, broad), broad - np.mod(u, broad))
    crop = lerp(crop, c3("54402b"), 0.7 * step(0.9, 0.3, seam))
    crop = lerp(crop, c3("6f7a3c"), 0.65 * step(4.4, 3.0, r["border"]) * step(1.6, 2.6, r["border"]))
    crop = lerp(crop, c3("43402a"), 0.75 * step(0.35, 0.8, r["cut"]))
    farm = step(16, 26, land) * (1 - r["on_sand"]) * step(-2, -7, river) * step(0, -8, r["lagoon"])
    pic = lerp(pic, crop, farm)
    pic = lerp(pic, lerp(c3("4f5f2c") * ones, c3("76803f"), 0.5 + 0.7 * small), step(-13, -6, river) * step(1, -4, river) * step(30, 44, land) * 0.75)
    # Desert: gold on the crests, pale between them, stones where the wind has blown the sand away.
    d = lerp(c3("d2ae73") * ones, c3("e7cd98"), step(0.15, 0.8, r["waves"] + 0.25 * middle))
    d = lerp(d, c3("b48d5a"), 0.55 * step(0.25, 0.6, noise(x, z, 60, SEED + 41, 3)) * (1 - step(0.2, 0.5, r["waves"])))
    ripple = np.sin((x * 0.86 + z * 0.5 + 5 * middle) * 2 * np.pi / 3.1)
    d = d * (1 + 0.035 * ripple + 0.05 * fine)[..., None]
    pic = lerp(pic, d, r["on_sand"])
    high = step(0.5, 0.8, np.maximum(r["bluff"], 0) + 0.2 * fine)
    top = lerp(c3("cfab73") * ones, c3("dfc595"), step(-0.5, 0.6, large + 0.6 * middle))
    top = lerp(top, c3("a98a5e"), 0.6 * step(0.30, 0.62, noise(x, z, 34, SEED + 42, 4)))
    pic = lerp(pic, top * (1 + 0.07 * fine + 0.05 * small)[..., None], high)
    # The town and the villages: trodden earth and dust, darker along the walls.
    people = np.maximum(step(-5, 0, r["town"]), step(-5, 0, r["mound"]))
    dust = lerp(c3("a58a62") * ones, c3("c2a77c"), step(-0.5, 0.6, middle + 0.6 * small))
    near = blur((r["built"] > 0).astype(np.float32), 2.2)
    pic = lerp(pic, lerp(dust, c3("7e6748"), 0.55 * near), people)
    # Roads: tarmac under sand on the dykes and in the main street, earth elsewhere.
    main_street = step(8.0, 6.6, np.abs(r["street"]) + 0.6 * fine) * step(-4, 2, r["town"])
    tar = np.maximum(step(-5.4, -4.2, r["dyke"] + 0.5 * fine), main_street)
    line = np.maximum(step(0.42, 0.22, np.abs(r["dyke"])) * (np.mod(x + z, 7) < 3.6) * (tar > 0.9), 0)
    asphalt = lerp(c3("65605a") * ones, c3("8b7f6c"), step(-0.3, 0.7, middle + 0.5 * small))
    pic = lerp(pic, c3("a5895f"), 0.85 * step(-9, -6.5, r["dyke"]))
    pic = lerp(pic, asphalt, 0.92 * tar)
    pic = lerp(pic, c3("d6cfbd"), 0.6 * line)
    earth = np.maximum(step(-3.8, -2.4, r["track"] + 0.8 * fine) * (h > 0.4), step(4, 9, r["ramp"] + 4 * middle) * step(0.02, 0.1, r["fall"]))
    pic = lerp(pic, lerp(c3("9c7f57") * ones, c3("bb9d70"), 0.5 + small), 0.85 * earth * (1 - tar))
    pic = lerp(pic, c3("4a4a26"), 0.55 * r["grove"])
    pic = lerp(pic, c3("4d5528"), 0.75 * r["reeds"])
    # Rock: limestone at the edge of the desert, and the stones of the pyramids.
    lean = slope(blur(h, 0.8))
    stone = np.zeros(w.shape, np.float32)
    for px, pz, side, _ in PYRAMIDS:
        stone = np.maximum(stone, (np.maximum(np.abs(x - px), np.abs(z - pz)) < side + 3).astype(np.float32))
    steep = np.maximum(step(0.55, 1.0, lean + 0.15 * fine) * step(0.8, 1.8, h) * (np.abs(r["bluff"] - 0.5) < 0.48) * (r["dyke"] < -13), stone)
    rock = lerp(c3("a88a5f") * ones, c3("d6bd8d"), 0.5 + 0.8 * noise(x, z, 5, SEED + 43, 3))
    rock = lerp(rock, c3("8a6c47"), 0.45 * step(0.1, 0.5, np.sin(h * 5 + 2 * small)))
    pic = lerp(pic, rock, 0.95 * steep)
    pic *= (1 + 0.05 * fine)[..., None]
    return np.clip(pic, 0, 1).astype(np.float32), dict(steep=steep, farm=farm, tar=tar, high=high, people=people, silt=silt, beach=beach, earth=earth)


def decks():
    """How high the roads of the bridges lie, for each cell, and nan elsewhere."""
    cz, cx = np.mgrid[0:HIGH // 2, 0:WIDE // 2] * 2 + 1
    out = np.full(cz.shape, np.nan)
    for _, a, b in BRIDGES:
        long = np.hypot(b[0] - a[0], b[1] - a[1])
        wx, wz, dx, dz = (b[0] - a[0]) / long, (b[1] - a[1]) / long, cx - (a[0] + b[0]) / 2, cz - (a[1] + b[1]) / 2
        out[(np.abs(dx * wx + dz * wz) < long / 2) & (np.abs(dz * wx - dx * wz) < 8)] = DECK
    return out


def ground(w, r):
    share = lambda f: cells(np.asarray(f, np.float32), w)
    h = cells(r["height"], w)
    kind = np.full(h.shape, KINDS.index("sand"), np.uint8)
    land, river = share(r["land"]), share(r["river"])
    farm = (land > 20) & (share(r["on_sand"]) < 0.5) & (river < -4) & (h > 0.1)
    kind[farm] = KINDS.index("farm")
    kind[(land > 0) & (river > -4) & (h > -0.7)] = KINDS.index("mud")
    kind[(share(r["lagoon"]) > -4) & (h < 1.0)] = KINDS.index("mud")
    kind[share(r["on_sand"]) >= 0.5] = KINDS.index("desert")
    kind[(share(r["on_sand"]) > 0.5) & (share(r["waves"] * step(16, 60, r["sand"])) > 0.32) & (share(r["bluff"]) < 0.1)] = KINDS.index("dune")
    kind[share(r["bluff"]) >= 0.5] = KINDS.index("desert")
    kind[(share(r["town"]) > -3) | (share(r["mound"]) > -3)] = KINDS.index("plain")
    kind[share(r["grove"]) > 0.5] = KINDS.index("grove")
    kind[share(r["reeds"]) > 0.5] = KINDS.index("reeds")
    kind[(share(r["track"]) > -4) & (h > 0.4)] = KINDS.index("road")
    kind[share(r["dyke"]) > -6] = KINDS.index("road")
    kind[(share(r["ramp"]) > 3) & (share(r["fall"]) > 0.04) & (share(r["fall"]) < 0.99)] = KINDS.index("road")
    kind[(share(np.abs(r["street"])) < 8) & (share(r["town"]) > -4)] = KINDS.index("road")
    built = cells(r["built"], w, np.max)
    kind[built == 1] = KINDS.index("house")
    kind[built == 2] = KINDS.index("block")
    return h, kind


def plan(w, h, kind):
    rows = [row.split(",") for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:]]
    percent = np.array([int(row[4]) for row in rows])[kind]
    fair = Fair(h, percent, BASE, FLEET, decks=decks(), facing=True)
    print(f"base to base {fair.ways[0][0][int(BASE[1][1] // 2), int(BASE[1][0] // 2)]:.0f} s at Ebb")
    free = nd.distance_transform_edt(~np.isin(kind, [KINDS.index(k) for k in ("house", "block", "grove", "reeds", "road")])) * 2 > 15
    flats, dry, deep = fair.room(0.1, 1.55, 11) & free, fair.room(3.1, 99, 17.5) & free, nd.distance_transform_edt(h < -1.6) * 2 > 12
    vents = []
    for names, places, fits, kinds in ((("West Desert Vent", "East Desert Vent"), [VENTS[0][0]], dry, (0,)), (("North-West Sea Vent", "North-East Sea Vent"), [(150, 92), (92, 60)], deep, (1,)),
                                       (("West Field Vent", "East Field Vent"), [VENTS[0][1]], flats, (0,)), (("West Lagoon Vent", "East Lagoon Vent"), [VENTS[0][2]], flats, (0,))):
        found = [fair.pair(p, fits, kinds=kinds) for p in places]
        print(names[0], [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        vents.append({"names": names, "places": [f[0] for f in found]})
    salvage = []
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1
    apart = np.minimum.reduce([np.hypot(cx - q[0] / 1000, cz - q[1] / 1000) for v in vents for pair in v["places"] for q in pair]) > 34       # not on top of a vent
    for places in ([(238, 128), (300, 268)], [(190, 304), (212, 470)]):
        found = [fair.pair(p, fair.room(0.1, 1.6, 5) & apart, kinds=(0,)) for p in places]
        print("salvage", [f"{f[1]:.0f}%" for f in found], [f[0] for f in found])
        salvage.append([f[0] for f in found])
    mm = lambda p: [int(p[0] * 1000), int(p[1] * 1000)]
    start = lambda n: {"land": mm(BASE[n]), "sea": mm(FLEET[n]), "harbour": mm(YARD[n]), "front": mm(FRONT[n]), "landReach": 42, "seaReach": 24}
    write_plan(NAME, {
        "title": "Nile Delta", "about": "Egypt. Two arms of the river between desert and sea, with villages on mounds in black earth. Every Flood covers the fields. Then only three bridges and the roads on the dykes carry tanks.",
        "practice": False, "mirror": False, "facing": True, "starts": [start(0), start(1)], "vents": vents, "salvage": salvage,
        "bridges": [{"name": b["name"], "from": mm(b["from"]), "to": mm(b["to"]), "wide": 16000, "deck": round(DECK * 1000)} for b in [dict(zip(("name", "from", "to"), q)) for q in BRIDGES]],
        "lands": [["Bridges", "They carry tanks at every tide and stop ships. Fire breaks them, engineers build them up again."], ["Farmland", "Fast while it is dry. The Flood covers it and leaves mud for a minute."],
                  ["Town and villages", "Only soldiers get into the houses. On the roofs they see far and suffer half the damage."], ["Lagoon and reeds", "Soldiers and hovercraft hide in the reeds."],
                  ["Desert", "High and dry. Wheels fly over it, dunes slow everybody."]]})


def stuff(w, r, more):
    share = {"sand": np.ones(w.shape, np.float32)}
    def lay(name, how):
        for k in share:
            share[k] = share[k] * (1 - how)
        share[name] = share.get(name, 0) + how
    lay("mud", 0.9 * more["silt"])
    lay("meadow", 0.75 * more["farm"])
    lay("soil", more["farm"] * np.maximum(step(0.3, 0.8, r["cut"]), 0.35))
    lay("desert", r["on_sand"])
    lay("gravel", 0.55 * more["high"])
    lay("soil", 0.8 * np.maximum(more["people"], more["earth"]))
    lay("paving", more["tar"])
    lay("rock", more["steep"])
    return share


def things(w, r):
    dice = np.random.default_rng(SEED + 9)
    x, z, h = w.x, w.z, r["height"]
    all_ = []
    add = lambda *a, **k: all_.extend(scatter(dice, *a, **k))
    put = lambda name, x, z, size=1.0, turn=0.0, sink=0.1: all_.append((name, x, z, size, turn, sink))
    for name, hx, hz, turned in r["houses"]:
        put(name, hx, hz, 1.0, (np.pi / 2 if turned else 0) + (0 if name in ("clock-tower", "apartments") else np.pi * dice.integers(2)), 0.0)
    clear = (r["dyke"] < -8) & (r["track"] < -5) & (r["ramp"] < -4) & (r["built"] == 0)
    away = np.minimum.reduce([np.hypot(x - a, z - b) for a, b in ALL_VENTS]) > 20
    add("palm", 0.95 * r["grove"], 90000, (0.75, 1.25), 0.1, gap=5.0)
    # Palms in rows along the ditches and the dykes, and single ones between the houses.
    row = (np.abs(r["border"] - 3.4) < 0.9) & (np.mod(r["who"] * 53.7, 1) < 0.42) & (r["on_sand"] < 0.2) & (r["land"] > 34) & (r["river"] < -6) & (r["lagoon"] < -8) & (r["town"] < -4)
    add("palm", np.where(row & clear & away, 0.8, 0), 160000, (0.7, 1.15), 0.1, gap=7)
    side = (np.abs(-r["dyke"] - 9.4) < 1.0) & (r["river"] < -3) & (r["ramp"] < -4) & (r["track"] < -6) & (r["bluff"] < 0.1)
    add("palm", np.where(side, 0.7, 0), 90000, (0.85, 1.25), 0.1, gap=9)
    yard = ((r["town"] > 1) | (r["mound"] > 0)) & (blur((r["built"] > 0).astype(np.float32), 1.2) < 0.02) & (np.abs(r["street"]) > 11) & clear
    add("palm", np.where(yard, 0.05, 0), 90000, (0.7, 1.05), 0.1, gap=8)
    # Palms and shrubs at the foot of the desert, where water is near.
    add("palm", np.where((np.abs(r["sand"] + 4) < 7) & clear & away & (r["land"] > 24) & (r["bluff"] < 0.1), 0.22, 0), 60000, (0.7, 1.15), 0.1, gap=6)
    add("shrub", np.where((r["on_sand"] > 0.6) & (r["sand"] < 60) & (slope(h) < 0.5) & clear, 0.07, 0) + np.where((r["coast"] > 0.5) & (h > 1.9) & clear, 0.14, 0), 90000, (0.22, 0.42), 0.03)
    add("reeds", 0.95 * r["reeds"], 420000, (0.8, 1.35), 0.15, gap=1.45)
    add("stone", np.where((np.abs(r["bluff"] - 0.4) < 0.38) & (r["ramp"] < -2) & (r["dyke"] < -13), 0.5, 0), 90000, (0.2, 0.8), 0.1, power=2)
    add("boulder", np.where((np.abs(r["bluff"] - 0.35) < 0.3) & (r["ramp"] < -5) & (r["dyke"] < -15), 0.25, 0), 14000, (0.6, 1.2), 0.3, power=2, gap=8)
    for bx, bz, turn in ((252, 286, 1.4), (414, 292, 1.7), (424, 250, 1.2), (356, 462, 0.4), (330, 566, 1.5), (322, 660, 1.6), (306, 800, 1.4), (200, 160, 2.0), (424, 160, 1.2), (330, 52, 0.7), (250, 20, 0.5), (430, -30, 1.0)):
        put("felucca", bx, bz, dice.uniform(0.9, 1.15), turn, 0.0)
    put("shipwreck", 20, 60, 1.4, 1.1, 1.0)
    return all_


if __name__ == "__main__":
    import sys
    draw.main(sys.modules[__name__])
