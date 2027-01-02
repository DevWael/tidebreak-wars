#!/usr/bin/env python3
"""
Puts fortresses on the land: walls along any polygon, towers on its corners, gates, fallen pieces of wall, a landmark and houses.

    height_and_more = forts.raise_fort(w, height, fort)         the docstring there says what a fort is
    python3 tools/maps/forts.py FOLDER [great-north ...]        raises test forts of each style, checks them and draws them into FOLDER
    python3 tools/maps/forts.py FOLDER quick                    only checks them

The models come from tools/models/forts.py. Where soldiers stand, every model is level 6.5 m above the court, because the
game lifts soldiers on "wall" and "house" by that much. So the ground below all walls and houses is exactly as high as the court.
"""
import math
import sys
from pathlib import Path

import numpy as np
from scipy import ndimage as nd

sys.path.insert(0, str(Path(__file__).resolve().parent))
import land  # noqa: E402
from land import BEYOND, _inside, mix, near_line, noise, step  # noqa: E402

SCENERY = Path(__file__).resolve().parents[2] / "game/assets/scenery"
BANK = 3.4                      # height of the rampart of a star
LANE, CLEAR = 7.0, 5.6          # half the width of a road through a gate, and of the way that no wall and no house may touch
STEEP = 0.20                    # how much a road to a gate climbs for each metre
PIECE = 8.0                     # length of a piece of wall
WALL, SHUT, HOUSE = 1, 2, 3     # what "built" says: wall that soldiers climb, nobody, house for soldiers

# What each model covers: (code, x0, x1, z0, z1) in metres around its middle with the front at +z, or (code, radius). Later ones go before earlier ones.
FOOT = {
    "rampart": [(WALL, -4, 4, -2.2, 2.2)], "tower": [(WALL, 5.0)], "gatehouse": [(SHUT, -10, -5, -3.6, 3.8), (SHUT, 5, 10, -3.6, 3.8)], "keep": [(SHUT, -20, 20, -12, 12)], "clock-tower": [(SHUT, -10, 10, -10, 10)],
    "storm-breach": [(SHUT, -8, -CLEAR, -2.2, 2.4), (SHUT, CLEAR, 8, -2.2, 2.4)], "storm-battery": [(WALL, -16, 16, -5, 8)], "storm-watch": [(SHUT, 4.6)], "storm-barracks": [(HOUSE, -8, 8, -4, 4)],
    "north-wall": [(WALL, -4, 4, -3, 2.6)], "north-bastion": [(WALL, "bastion")], "north-gate": [(SHUT, -10, -5, -5, 4.4), (SHUT, 5, 10, -5, 4.4)], "north-breach": [(SHUT, -8, -CLEAR, -3, 3), (SHUT, CLEAR, 8, -3, 3)],
    "north-citadel": [(HOUSE, 14.0), (SHUT, 9.4), (SHUT, -2.2, 2.2, 14, 21.6)], "north-watch": [(SHUT, 5.0)], "north-barracks": [(SHUT, -9, 3, -4, 4), (HOUSE, 3, 9, -4, 4)],
    "delta-wall": [(WALL, -4, 4, -2.4, 2.3)], "delta-tower": [(WALL, -5.5, 5.5, -5.5, 5.5)], "delta-gate": [(SHUT, -11, -5, -6, 6), (SHUT, 5, 11, -6, 6)], "delta-breach": [(SHUT, -8, -CLEAR, -2.4, 2.4), (SHUT, CLEAR, 8, -2.4, 2.4)],
    "delta-citadel": [(HOUSE, -13, 13, -13, 13), (SHUT, -8, 8, -8, 8), (SHUT, -3.2, 3.2, 13, 19)], "delta-watch": [(SHUT, -5, 5, -5, 5)], "delta-barracks": [(SHUT, -9, 3, -4, 4), (HOUSE, 3, 9, -4, 4)],
    "desert-wall": [(WALL, -4, 4, -2.2, 2.2)], "desert-tower": [(WALL, 5.2)], "desert-gate": [(SHUT, -11, -5, -5, 5), (SHUT, 5, 11, -5, 5)], "desert-breach": [(SHUT, -8, -CLEAR, -2.2, 2.4), (SHUT, CLEAR, 8, -2.2, 2.4)],
    "desert-keep": [(HOUSE, -15, 15, -12, 12), (SHUT, -15, 9, -12, 4), (SHUT, -2.6, 2.6, 12, 17.8)], "desert-watch": [(SHUT, 4.8)], "desert-barracks": [(HOUSE, -8, 8, -4, 4)],
    **{f"{q}-post": [(WALL, 4.4 if q == "north" else 3.3)] for q in ("north", "delta", "desert", "storm")}, **{f"{q}-drum": [(HOUSE, 9.6), (SHUT, 4.8)] for q in ("north", "delta", "desert", "storm")},
    **{f"{q}-bank": [(SHUT, -4, 4, -2, 2)] for q in ("north", "delta", "desert", "storm")}, **{f"{q}-ruin": [(SHUT, -4, 4, -2.4, 2.3)] for q in ("north", "delta", "desert", "storm")},
    **{f"{q}-fall": [(SHUT, -2.2, 2.2, -1.5, 1.5)] for q in ("north", "delta", "desert", "storm")},
    "fort-well": [(SHUT, 2.1)], "fort-stores": [(SHUT, -3, 3, -2, 2)], "fort-mast": [(SHUT, 1.2)], "delta-house": [(SHUT, -4.5, 4.5, -3.5, 3.5)], "delta-store": [(SHUT, -8, 8, -3.5, 3.5)],
    "house-a": [(HOUSE, -5, 5, -5, 5)], "house-b": [(HOUSE, -7, 7, -5, 5)], "house-c": [(HOUSE, -6, 6, -6, 6)], "apartments": [(HOUSE, -8, 8, -6, 6)], "norman-a": [(SHUT, -4, 4, -4, 4)], "norman-b": [(SHUT, -6, 6, -4, 4)],
    "water-tower": [(SHUT, -4, 4, -4, 4)], "farmhouse": [(SHUT, -8, 8, -4, 4)],
}
BASTION = [(-8, -6), (8, -6), (8, 3), (0, 12), (-8, 3)]          # the angular bastion of the north, seen from above
FOOT |= {name.replace("north-", style): foot for name, foot in FOOT.items() if name.startswith("north-") for style in ("coral-", "yard-", "ash-")}        # the same pieces in other paint
FOOT |= {"yard-crane": [(SHUT, -3.4, 3.4, -3.4, 3.4)], "yard-hull": [(SHUT, -7.4, 7.4, -20, 20)], "yard-shed": [(SHUT, -12, 12, -7, 7)]}
SCALE = {"gatehouse": 1.25}                                     # the old gate of the Mount is 8 m wide; a fortress needs 10
STAND_IN = {"wall": "rampart", "tower": "tower", "bastion": "tower", "gate": "gatehouse", "citadel": "keep", "keep": "keep", "watch": "water-tower", "barracks": "farmhouse", "post": "tower", "drum": "tower", "bank": "sandbags", "house": "farmhouse", "store": "farmhouse"}     # until a model is there

# into: how far from a corner the wall begins, inside the tower. wide: how much of an edge a gate takes. deep: from the line of the wall inwards.
STYLES = {
    "north": dict(wall="north-wall", tower="north-bastion", gate="north-gate", breach="north-breach", great="north-citadel", small="north-watch", homes=["north-barracks"], civil=["north-barracks"], trees=[("pine", 0.45, 0.75)], post=3.0, into=7.2, wide=20, deep=3.0, front=5.0),
    "delta": dict(wall="delta-wall", tower="delta-tower", gate="delta-gate", breach="delta-breach", great="delta-citadel", small="delta-watch", homes=["delta-barracks"], civil=["delta-house", "delta-house", "delta-store", "delta-house"], trees=[("jungle", 0.4, 0.65), ("palm", 0.7, 1.0)], post=2.4, into=5.0, wide=22, deep=2.4, front=4.0),
    "desert": dict(wall="desert-wall", tower="desert-tower", gate="desert-gate", breach="desert-breach", great="desert-keep", small="desert-watch", homes=["desert-barracks"], civil=["house-a", "desert-barracks", "house-a"], trees=[("palm", 0.75, 1.1)], post=2.4, into=4.3, wide=22, deep=2.2, front=3.5),
    "storm": dict(wall="rampart", tower="tower", gate="gatehouse", breach="storm-breach", great="keep", small="storm-watch", homes=["storm-barracks", "storm-barracks", "norman-b"], civil=["norman-a", "norman-b"], trees=[("jungle", 0.35, 0.55)], post=2.4, into=4.4, wide=20, deep=2.0, front=3.0, battery="storm-battery"),
}

STYLES["coral"] = {**{k: v.replace("north-", "coral-") if isinstance(v, str) else v for k, v in STYLES["north"].items()}, "homes": ["coral-barracks"], "civil": ["coral-barracks"], "trees": [("palm", 0.75, 1.1), ("jungle", 0.4, 0.6)]}
STYLES["ash"] = {**{k: v.replace("north-", "ash-") if isinstance(v, str) else v for k, v in STYLES["north"].items()}, "homes": ["ash-barracks"], "civil": ["ash-barracks"], "trees": [("pine", 0.4, 0.7)]}
STYLES["yard"] = {**{k: v.replace("north-", "yard-") if isinstance(v, str) else v for k, v in STYLES["north"].items()}, "homes": ["yard-barracks"], "civil": ["yard-barracks"], "trees": [("larch", 0.45, 0.75)]}
# Boxes of a harbour, stacked: see tools/models/port.py.
STYLES["box"] = {**STYLES["yard"], "wall": "box-wall", "tower": "box-tower", "gate": "box-gate", "breach": "box-breach", "great": "box-citadel", "homes": ["box-barracks"], "civil": ["box-barracks"], "into": 5.0, "wide": 20}
FOOT |= {"box-wall": [(WALL, -4, 4, -3, 3)], "box-tower": [(WALL, -6, 6, -6, 6)], "box-gate": [(SHUT, -11, -5, -6, 6), (SHUT, 5, 11, -6, 6)], "box-breach": [(SHUT, -8, -CLEAR, -3, 3), (SHUT, CLEAR, 8, -3, 3)],
         "box-citadel": [(HOUSE, -12, 12, -9, 9), (SHUT, -5, 5, -5, 5)], "box-barracks": [(HOUSE, -6, 6, -3, 3)]}

# How a piece looks from high above, for the pictures of big.py: wide, deep, high in metres, colour. Walls are darker than the ground of their maps, landmarks have the colour of their roofs.
BLOCKS = {
    "north-wall": (8.4, 6.4, 7.6, "3f4643"), "north-bastion": (16, 17, 7.6, "485040"), "north-gate": (20, 9, 15, "6b3027"), "north-breach": (16, 5, 1.6, "8d8c84"), "north-citadel": (19, 19, 27, "5f9a86"), "north-watch": (9, 9, 18, "7c3a2e"), "north-barracks": (18, 8, 9, "5e4038"),
    "delta-wall": (8.4, 5, 8, "5f3a2e"), "delta-tower": (11, 11, 14, "9a5436"), "delta-gate": (21, 11, 18, "a85c3a"), "delta-breach": (16, 5, 1.6, "a98a74"), "delta-citadel": (26, 26, 12, "6e4030"), "delta-watch": (10, 10, 16, "a85c3a"), "delta-barracks": (18, 8, 8, "985238"), "delta-house": (9, 7, 6, "5d5f5c"), "delta-store": (16, 7, 6, "7b6a50"),
    "desert-wall": (8.4, 5, 8.2, "7a4a30"), "desert-tower": (10, 10, 8.8, "8a5638"), "desert-gate": (22, 10, 12, "8a5638"), "desert-breach": (16, 5, 1.6, "c79a72"), "desert-keep": (30, 24, 14, "e4d6b8"), "desert-watch": (8, 8, 16, "e4d6b8"), "desert-barracks": (16, 8, 7, "c39a70"),
    "rampart": (8.4, 4.4, 7.7, "4f4c46"), "tower": (10, 10, 8, "5a564f"), "gatehouse": (16, 6, 8, "4c4842"), "keep": (40, 24, 26, "444952"), "storm-breach": (16, 5, 1.6, "a09a8c"), "storm-battery": (32, 12, 8, "57534c"), "storm-watch": (9, 9, 18, "474c56"), "storm-barracks": (16, 8, 7, "77736a"),
    **{f"{q}-post": (6.4, 6.4, 8, c) for q, c in (("north", "5f9a86"), ("delta", "9a5436"), ("desert", "8a5638"), ("storm", "474c56"))}, **{f"{q}-drum": (18, 18, 12, c) for q, c in (("north", "5f9a86"), ("delta", "a85c3a"), ("desert", "e4d6b8"), ("storm", "5c5850"))},
    **{f"{q}-{k}": (*size, c) for k, size in (("bank", (8.4, 2.4, 4.4)), ("ruin", (8, 4, 3.4)), ("fall", (4.2, 2.8, 1.8))) for q, c in (("north", "4a504c"), ("delta", "6e4436"), ("desert", "8a5638"), ("storm", "5a564f"))},
    "fort-gun": (1.4, 3, 1.4, "2c2e2e"), "fort-well": (3, 3, 2.6, "8a7a60"), "fort-stores": (6, 4, 2.2, "7c7450"), "fort-mast": (1.4, 1.4, 18, "ded6c4"), "crates": (3, 3, 1.6, "8a6a42"), "drums": (2.4, 2.4, 1.2, "7a3a30"), "sandbags": (4, 1.6, 1, "a89a78"),
}
BLOCKS |= {name.replace("north-", "coral-"): (*block[:3], "a8573a" if name[6:] in ("gate", "citadel", "watch", "barracks", "drum", "post") else "8fa05c" if name[6:] in ("bastion", "bank") else "d8cfb8") for name, block in BLOCKS.items() if name.startswith("north-")}
BLOCKS |= {name.replace("north-", "yard-"): (*block[:3], "474e55" if name[6:] in ("gate", "citadel", "watch", "barracks", "drum", "post") else "8a7440" if name[6:] in ("bastion", "bank") else "7a4636") for name, block in BLOCKS.items() if name.startswith("north-")}
BLOCKS |= {name.replace("north-", "ash-"): (*block[:3], "7a3a2a" if name[6:] in ("gate", "citadel", "watch", "barracks", "drum", "post") else "6c7a34" if name[6:] in ("bastion", "bank") else "3c3836") for name, block in BLOCKS.items() if name.startswith("north-")}
BLOCKS |= {"yard-crane": (4, 4, 20, "7a4630"), "yard-hull": (9, 38, 6, "b09a70"), "yard-shed": (25, 14, 9, "6c7072")}


def hump(u, v):
    """The heap of stones in a gap of the wall, in metres above the court. The land and the model of the gap both have this shape."""
    return 0.9 * np.exp(-(np.asarray(v) / 3.4) ** 2) * (1 + 0.10 * np.sin(np.asarray(u) * 0.9 + 0.6)) * step(9.5, 5.0, np.abs(u))


def frame(turn, x, z, px, pz):
    """Places as somebody sees them who stands at (px, pz) and looks along turn: u to his left, v ahead."""
    c, s = math.cos(turn), math.sin(turn)
    return (x - px) * c - (z - pz) * s, (x - px) * s + (z - pz) * c


def reaches(name):
    """Half the width and half the depth of a model."""
    boxes = [(b[1], b[1]) if len(b) == 2 and b[1] != "bastion" else (9, 12) if len(b) == 2 else (max(-b[1], b[2]), max(-b[3], b[4])) for b in FOOT[name]]
    return max(b[0] for b in boxes), max(b[1] for b in boxes)


def covers(name, u, v, more=0.0):
    """Which code each place gets from a model: 0 where it does not stand."""
    out, more = np.zeros(np.shape(u), np.uint8), more + 0.02            # two pieces that touch leave no cell between them
    for code, *b in FOOT.get(name, []):                             # goods such as crates stand in nobody's way
        if b == ["bastion"]:
            x, z = np.abs(u), v
            inside = (x < 8 + more) & (z > -6 - more) & (z < 12 + more - x * 9 / 8)
        elif len(b) == 1:
            inside = np.hypot(u, v) < b[0] + more
        else:
            inside = (u > b[0] - more) & (u < b[1] + more) & (v > b[2] - more) & (v < b[3] + more)
        out[inside] = code
    return out


def share_out(length, wide, wanted):
    """
    Where on a piece of wall the gates stand, so that whole pieces of wall fit between them. wide: how much each takes,
    wanted: where their middle would be best. Returns their middles and the middles of the pieces.
    """
    rest = length - sum(wide)
    if rest < -0.01:
        raise ValueError(f"an edge has {length:.0f} m between its towers, but its gates need {sum(wide):.0f} m")
    count = math.ceil((rest - 0.3) / PIECE) if rest > 0.3 else 0
    pitch = rest / count if count else 0
    middles, pieces, before, done = [], [], 0.0, 0
    for n, (w_, at) in enumerate([*zip(wide, wanted), (0, None)]):
        until = count if at is None else min(count, max(done, round((at - w_ / 2 - before) / pitch))) if count else 0
        start, long = before + done * pitch, (until - done) * pitch
        more = until - done
        if more == 1:
            pieces.append(start + long / 2)
        for k in range(more if more > 1 else 0):                    # the first and the last piece end exactly where the wall ends, the others share the overlap
            pieces.append(start + PIECE / 2 + k * (long - PIECE) / (more - 1))
        done = until
        if at is not None:
            middles.append(before + done * pitch + w_ / 2)
            before += w_
    return middles, pieces


def shape(fort, style):
    """
    Another kind of fort than the walled court with towers. The kind is fitted to the corners that the fort already has (their middle and
    their size count, or "middle" and "size"), and gates and breaches go where they were wanted, as near as the new walls allow.
        tower       a round gun tower in the back wall of a small yard, no other towers
        star        a low star of earth: the ground itself is the wall, faced with stone, and tanks drive up on it from inside
        battery     a half moon with guns towards the water ("to": [x, z] says where that is), with its gate in the back
        barrier     one wall across a pass, with a level yard behind it ("line": [[x, z], ...] from cliff to cliff, "to": the side it looks at)
        ruin        the corners as they are, but half of the walls have come down and trees grow in the court
    """
    kind = fort.get("kind")
    if not kind:
        return fort
    q = dict(fort)
    old, dice = [tuple(c[:2]) for c in fort.get("corners") or []], np.random.default_rng(fort.get("seed", len(fort["name"])) + 5)
    line = [tuple(c[:2]) for c in fort.get("line") or []]
    mx, mz = fort.get("middle") or (centre(old) if len(old) > 2 else np.mean(line, 0))
    size = fort.get("size") or (np.mean([math.hypot(c[0] - mx, c[1] - mz) for c in old]) if old else 32.0)
    place = lambda e, t: (old[e][0] + (old[(e + 1) % len(old)][0] - old[e][0]) * t, old[e][1] + (old[(e + 1) % len(old)][1] - old[e][1]) * t)
    wish = {k: [place(*g) if old and float(g[0]).is_integer() and 0 <= g[1] <= 1 and g[0] < len(old) else tuple(g) for g in fort.get(k) or []] for k in ("gates", "breaches")}
    look = lambda p: math.atan2(p[0] - mx, p[1] - mz)
    ahead = look(fort["to"]) if fort.get("to") else look(wish["gates"][0]) + (math.pi if kind == "battery" else 0) if wish["gates"] else 0.0
    c, s = math.cos(ahead), math.sin(ahead)
    at = lambda u, v: (mx + u * c + v * s, mz - u * s + v * c)
    small, tops, shut_ = style["post"], None, []
    if kind == "tower":
        k = float(np.clip(size / 29, 1.06 if fort["style"] in ("north", "coral") else 1.0, 1.5))
        turned = 1 if not fort.get("to") else -1                    # with "to" the gun tower looks there, else the gate looks to its road
        points = [(-17, 20), (17, 20), (27, 1), (18, -19), (-18, -19), (-27, 1)]
        q["corners"] = [at(u * k, v * k * turned) for u, v in points]
        tops, q["drums"] = ["post"] * 6, [(3, 0.5)]
        shut_ = [3]
        q["keep"] = False if fort.get("keep") is None else fort["keep"]
    elif kind == "battery":
        k, wide = float(np.clip(size / 30, 1.0, 1.5)), 19 if style.get("battery") else 15
        q["corners"] = [at(u * k, v * k) for u, v in [(-32, -15), (-30, 4), (-wide, 17), (wide, 17), (30, 4), (32, -15)]]
        tops = ["tower", "post", "post", "post", "post", "tower"]
        q["batteries"], q["guns"] = [(2, 0.5)] if style.get("battery") else [], [1, 3] if style.get("battery") else [0, 1, 2, 3, 4]
        shut_ = [0, 1, 2, 3, 4]
        q["mast"] = at(0, -2) if fort.get("keep") is None else None
        q["keep"] = False if fort.get("keep") is None else fort["keep"]
    elif kind == "star":
        n = int(fort.get("points") or (4 if size < 36 else 5))
        far, near, half = float(np.clip(size * 1.35, 47, 90)), 0, math.radians({3: 26, 4: 20, 5: 16, 6: 12}.get(n, 10))
        near = far * (0.70 if n < 6 else 0.76)
        corners = []
        for m in range(n):                                          # its points are not all alike, and the gate stands between two of them
            a, long = (m + 0.5) * math.tau / n, far * dice.uniform(0.92, 1.08)
            corners += [at(math.sin(a - half) * near, math.cos(a - half) * near), at(math.sin(a) * long, math.cos(a) * long), at(math.sin(a + half) * near, math.cos(a + half) * near)]
        q["corners"], tops, q["bank"] = corners, [None] * len(corners), True
        shut_ = [k for k in range(3 * n) if k % 3 != 2]
        q["mast"] = at(-9, -11) if fort.get("keep") is None else None
        q["keep"] = False if fort.get("keep") is None else fort["keep"]
        q["ahead"] = ahead
        q["points_at"] = [corners[3 * m + 1] for m in range(n)]
    elif kind == "barrier":
        deep = float(fort.get("deep") or 27)
        front = line or [at(-size * 1.15, 0), at(0, dice.uniform(3, 7)), at(size * 1.15, 0)]
        back = [(x - s * deep, z - c * deep) for x, z in front[::-1]]
        q["corners"], q["open_edges"], q["soft"] = front + back, list(range(len(front) - 1, 2 * len(front))), True
        tops = ["tower"] + ["post"] * (len(front) - 2) + ["tower"] + [None] * len(front)
        shut_ = q["open_edges"]
    elif kind == "ruin":
        q["corners"] = old
        tops, q["ruined"] = [dice.choice(["tower", "post"]) for _ in old], True
    else:
        raise ValueError(f"{fort['name']}: there is no kind of fort called {kind}")
    corners, count = q["corners"], len(q["corners"])
    longs = [math.dist(corners[k], corners[(k + 1) % count]) for k in range(count)]
    into = lambda k: {"tower": style["into"], "post": small, None: 0.5}[tops[k % count]]
    left = [longs[k] - into(k) - into(k + 1) for k in range(count)]
    def spread(places, wide, what):
        rows = []
        for p in places:
            fits = [k for k in range(count) if k not in q.get("open_edges", []) and left[k] >= wide - 0.01 and (what == "breaches" or k not in shut_) and not (what == "breaches" and k in [e for e, _ in q.get("drums", [])])]
            if not fits:
                raise ValueError(f"{fort['name']}: a {kind} of this size has no room for all its {what}; give it more size or fewer of them")
            def off(k):
                (ax, az), (bx, bz) = corners[k], corners[(k + 1) % count]
                t = np.clip(((p[0] - ax) * (bx - ax) + (p[1] - az) * (bz - az)) / longs[k] ** 2, 0.3, 0.7)
                return math.hypot(ax + (bx - ax) * t - p[0], az + (bz - az) * t - p[1]), float(t)
            k = min(fits, key=lambda k: off(k)[0])
            t = off(k)[1]
            rows.append((k, t if kind in ("barrier", "ruin") else 0.5 if left[k] == longs[k] - into(k) - into(k + 1) else 0.75))
            left[k] -= wide
        return rows
    q["gates"] = spread(wish["gates"], 13 if q.get("bank") else style["wide"], "gates")
    q["breaches"] = spread(wish["breaches"], 13 if q.get("bank") else 16, "breaches")
    if kind == "ruin":
        for k in range(count):                                      # more gaps wherever a whole one fits
            if left[k] > 26 and dice.random() < 0.5:
                q["breaches"].append((k, float(dice.uniform(0.25, 0.75))))
                left[k] -= 16
    q["tops"] = tops
    return q


def plan_walls(fort, style):
    """The pieces of the walls: rows of (name, x, z, turn, lift), and gates and breaches as (kind, x, z, turn)."""
    corners = [tuple(map(float, c[:2])) for c in fort["corners"]]
    count, closed = len(corners), [k not in set(fort.get("open_edges") or []) for k in range(len(corners))]
    round_ = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(corners, corners[1:] + corners[:1]))
    side = 1 if round_ > 0 else -1                                  # on which hand the outside is
    ways = [(b[0] - a[0], b[1] - a[1]) for a, b in zip(corners, corners[1:] + corners[:1])]
    longs = [math.hypot(*q) for q in ways]
    ways = [(q[0] / l, q[1] / l) for q, l in zip(ways, longs)]
    outs = [(q[1] * side, -q[0] * side) for q in ways]
    rows, holes, bank, dice = [], [], fort.get("bank"), np.random.default_rng(fort.get("seed", len(fort["name"])) + 3)
    tops = fort.get("tops") or ["tower"] * count
    kind_of = {"tower": style["tower"], "post": f"{fort['style']}-post"}
    into = [{"tower": style["into"], "post": style["post"], None: 0.0 if not bank else -0.4}[t] for t in tops]
    battery = list(fort.get("batteries") or [])
    if not battery and fort.get("great") and (SCENERY / f"{style.get('battery')}.glb").exists() and fort.get("batteries") is None:         # the guns look out over the longest wall without a gate
        busy = {e for e, _ in [*fort.get("gates", []), *(fort.get("breaches") or [])]}
        free = [k for k in range(count) if closed[k] and k not in busy and longs[k] > 48]
        battery = [(max(free, key=lambda k: longs[k]), 0.5)] if free else []
    for k in range(count):
        before = (k - 1) % count
        if not closed[k] and not closed[before] or tops[k] is None:
            continue
        x, z = corners[k]
        a, b = outs[before], outs[k]
        if tops[k] == "tower" and style["tower"].endswith("bastion"):       # its point looks away from both walls; at a corner that points inwards it looks into the court
            bend = ways[before][0] * b[0] + ways[before][1] * b[1]
            mx, mz = a[0] + b[0], a[1] + b[1]
            turn = math.atan2(mx, mz) + (math.pi if bend < -0.02 else 0)
            if not closed[k] or not closed[before]:                 # the end of a wall
                turn = math.atan2(*(b if closed[k] else a))
        else:
            turn = math.atan2(*(b if closed[k] else a))
        rows.append((kind_of[tops[k]], x, z, turn, 0.0))
    model = {**{k: style.get(k) for k in ("gate", "breach", "battery")}, "drum": f"{fort['style']}-drum"}
    for k in range(count):
        if not closed[k]:
            continue
        start = into[k]
        long, (ax, az), way, out = longs[k] - start - into[(k + 1) % count], corners[k], ways[k], outs[k]
        turn = math.atan2(*out)
        here = sorted([(t, "gate", 13 if bank else style["wide"]) for e, t in fort.get("gates") or [] if e == k] + [(t, "breach", 13 if bank else 16) for e, t in fort.get("breaches") or [] if e == k]
                      + [(t, "battery", 32) for e, t in battery if e == k] + [(t, "drum", 17.6) for e, t in fort.get("drums") or [] if e == k])
        middles, pieces = share_out(long, [q[2] for q in here], [q[0] * longs[k] - start for q in here])
        spot = lambda u: (ax + way[0] * (start + u), az + way[1] * (start + u))
        for n, u in enumerate(pieces):                              # where two pieces overlap, one stands 3 cm back, or their faces would flicker
            x, z = spot(u)
            name = f"{fort['style']}-bank" if bank else f"{fort['style']}-ruin" if fort.get("ruined") and dice.random() < 0.55 else style["wall"]
            rows.append((name, x - out[0] * 0.03 * (n % 2), z - out[1] * 0.03 * (n % 2), turn, -0.02 * (n % 2)))
        for (_, kind, _), u in zip(here, middles):
            x, z = spot(u)
            if not bank:
                rows.append((model[kind], x, z, turn, -float(hump(0, 0)) if kind == "breach" else 0.0))
            elif kind == "gate":                                    # two round posts stand beside the way
                for s in (-1, 1):
                    off = CLEAR + reaches(kind_of["post"])[0] + 0.2
                    rows.append((kind_of["post"], x + way[0] * off * s, z + way[1] * off * s, turn, 0.0))
            if kind in ("gate", "breach"):
                holes.append((kind, x, z, turn))
    return rows, holes, corners, closed

BLOCKS |= {"box-wall": (8.2, 6, 7.4, "7a4636"), "box-tower": (12, 12, 10, "3f6a70"), "box-gate": (22, 12, 12, "a8782e"), "box-breach": (16, 6, 1.8, "6b5a4a"), "box-citadel": (24, 18, 26, "c9c6ba"), "box-barracks": (12, 6, 6.6, "55704a"),
           "port-ship": (88, 14, 14, "6b4a44"), "port-truck": (3, 15, 4, "b5802f"), "port-wagon": (14, 3, 4, "6a7d78"), "port-mast": (1.5, 1.5, 24, "b9b9b2"), "port-pipes": (12, 4, 3.4, "a9a79c"), "port-posts": (4, 4, 8, "5c5140"),
           "port-low-a": (12, 6, 6.5, "8a4634"), "port-low-b": (12, 6, 6.5, "39666c"), "port-mid-a": (12, 6, 9.75, "a5762c"), "port-mid-b": (12, 6, 9.75, "4c5f74"), "port-high-a": (12, 6, 13, "7d3a2c"), "port-high-b": (12, 6, 13, "b9b3a0"), "port-shed": (24, 14, 9, "6c7578"), "port-tank": (18, 18, 9, "b9b5a6")}


def raise_fort(w, height, fort):
    """
    fort: a dictionary with
        name, style ("north", "delta", "desert", "storm", "coral", "yard", "ash"), great (True or False), floor (height of the court in m)
        corners [(x, z), ...]       the line of the wall: any polygon without crossings. An edge with a gate is at least 36 m long
        gates, breaches [(edge, 0..1), ...]     edge n runs from corner n to n + 1. They move by up to 4 m, so that whole pieces of wall fit
        open_edges [edge, ...]      no wall there, for example on a cliff
        keep (x, z, turn)           the landmark; None: a good place is found; False: there is none
        inside [(name, x, z, turn), ...]        what stands in the court; None: it furnishes itself
        skirt                       metres in which the ground outside meets the land
        extra [(name, (x, z), turn), ...]       more things in the court that the furniture makes room for
        free [(x, z, radius), ...]  optional: nothing is put there, for example around a vent
        batteries [(edge, 0..1)]    optional, storm only: where the sea battery stands. [] for none
        kind, to, line, size, middle, points, deep      optional: another kind of fort, see shape()
        seed                        optional
    Returns a dictionary: height, built (0 nothing, 1 wall that soldiers climb, 2 nobody, 3 house for soldiers), things, court, gates,
    breaches, plan as the contract of the big maps says, and for the painter from 0 to 1: way (roads through gates and gaps, and the paths that feet
    and wheels have worn in the court), level (the ground of the fort), rubble (where a wall has fallen, a fan of stones), grass (gardens in the court).
    """
    grid, style = land.GRID, STYLES[fort["style"]]
    floor, skirt, dice = float(fort["floor"]), max(4.0, float(fort.get("skirt", 24))), np.random.default_rng(fort.get("seed", len(fort["name"])))
    fort = shape(fort, style)
    rows, holes, corners, closed = plan_walls(fort, style)
    # Only a window of the world is touched. Its edge lies on whole cells of 2 m.
    pad = skirt * 1.2 + 170
    x0, z0 = (2 * math.floor((min(c[n] for c in corners) - pad) / 2) for n in (0, 1))
    x1, z1 = (2 * math.ceil((max(c[n] for c in corners) + pad) / 2) for n in (0, 1))
    west, north = BEYOND - land.WEST, BEYOND - land.NORTH
    at = np.s_[max(0, (z0 + north) // grid):max(0, (z1 + north) // grid), max(0, (x0 + west) // grid):max(0, (x1 + west) // grid)]
    x, z = w.x[at] + grid / 2, w.z[at] + grid / 2
    old = height[at].astype(np.float32)
    line = np.array([*corners, corners[0]], float)
    far, where, _ = near_line(x, z, line)
    inside = _inside(x.astype(np.float32), z.astype(np.float32), line)
    out = np.where(inside, -far, far)

    # ---- The ground: level inside and under the walls, then down or up to the land ----
    front = np.where(np.array(closed), style["front"] + 2.0, 2.0)[np.clip(where.astype(int), 0, len(closed) - 1)]
    level = out < front
    for name, px, pz, turn, _ in rows:
        if name != style["wall"] and not name.endswith("-bank"):
            level |= covers(name, *frame(turn, x, z, px, pz), more=3.0) > 0
    e = nd.distance_transform_edt(~level).astype(np.float32) * grid
    reach = nd.gaussian_filter(np.where(np.array(closed), skirt, skirt if fort.get("soft") else min(skirt, 7.0))[np.clip(where.astype(int), 0, len(closed) - 1)].astype(np.float32), 5 / grid) * (1 + 0.16 * noise(x, z, 24, 977, 2))
    flat = step(np.maximum(reach, 3), 0, e)
    new = mix(old, floor, flat)
    way, rubble, luck = np.zeros(old.shape, np.float32), np.zeros(old.shape, np.float32), np.random.default_rng(fort.get("seed", len(fort["name"])) + 11)
    ragged = noise(x, z, 9, 978, 3)
    for kind, px, pz, turn in holes:                                # a road leads through each gate and each gap down to the land, each one a little different
        swing, wave, grade, begin = luck.choice([-1, 1]) * luck.uniform(3, 10), luck.uniform(0, 6), luck.uniform(0.7, 1.0) * STEEP, style["front"] + 3.0
        off = lambda v: (swing * step(begin + 4, begin + 52, v) + 1.4 * step(begin, begin + 14, v) * np.sin(v / 8 + wave)).astype(np.float32)
        u, v = frame(turn, x, z, px, pz)
        u = u - off(v)
        s = np.arange(0, 150, 1.0)
        gx, gz = px + math.sin(turn) * s + math.cos(turn) * off(s), pz + math.cos(turn) * s - math.sin(turn) * off(s)
        row, column = (np.clip(((q - o) / grid).astype(int), 0, n - 1) for q, o, n in ((gz, z[0, 0] - grid / 2, old.shape[0]), (gx, x[0, 0] - grid / 2, old.shape[1])))
        there = nd.gaussian_filter1d(nd.gaussian_filter(new, 2 / grid)[row, column].astype(float), 3)
        most = grade * np.maximum(0, s - begin)
        road = floor + np.clip(there - floor, -most, most)
        # Only as long as the road is not at the height of the land yet, and it never climbs back: after that the land goes on by itself.
        apart = np.abs(road - there) > 0.12
        end = min(float(s[-1]), float(s[apart].max()) if apart.any() else begin) + 4
        here = np.interp(v, s, nd.gaussian_filter1d(road, 1.5)).astype(np.float32)
        wide = LANE + step(end - 16, end + 6, v) * 4 + 1.3 * ragged * step(begin - 1, begin + 6, v)          # it runs out into the land
        fan = LANE - 1 + 0.55 * np.clip(v - 2, 0, 14)
        if kind == "breach":
            wide = np.maximum(wide, fan + 1.5 * ragged * (v > 5))
        lane = step(wide + 3 + np.minimum(12, 1.6 * np.abs(here - new)), wide - 0.5, np.abs(u)) * step(end + 8, end, v) * (v > 0)
        new = mix(new, here, lane)
        way = np.maximum(way, step(wide + 0.8, wide - 1.5, np.abs(u)) * step(end + 6, end - 3, v + 5 * ragged * (v > begin + 3)) * step(-16, -10, v))
        if kind == "breach":                                        # stones lie thick in the gap and thinner in front of it, like water that has run out
            new = new + hump(u, v).astype(np.float32) * (np.abs(v) < 14)
            rubble = np.maximum(rubble, step(1.12, 0.75, np.abs(u) / (fan + 2) + 0.25 * ragged) * step(21, 9, v + 5 * ragged) * step(-12, -5, v + 3 * ragged))
            new = new + 0.10 * rubble * noise(x, z, 3, 979, 2)
    new = np.where(level & (way < 0.01), floor, new).astype(np.float32)
    band = np.zeros(old.shape, bool)
    if fort.get("bank"):                                            # a rampart of earth behind the face of stone, a dry ditch in front of it; under the stones it is level, so that they all stand equally high
        gap = np.zeros(old.shape, np.float32)
        for kind, px, pz, turn in holes:
            u, v = frame(turn, x, z, px, pz)
            gap = np.maximum(gap, step(12, CLEAR + 0.5, np.abs(u)) * step(32, 28, np.abs(v)))
        for name, px, pz, turn, _ in rows:
            if name.endswith("-post"):
                gap = np.maximum(gap, step(5.5, 4.2, np.hypot(x - px, z - pz)))
        band = far < 2.02
        new = new + ((BANK * step(13, 4.5, -out) * step(1.3, 2.4, -out) - 1.5 * step(1.4, 2.6, out) * step(9, 5, out)) * (1 - gap)).astype(np.float32)

    # ---- What stands there, in cells of 2 m ----
    cx, cz = (q.reshape(q.shape[0] // (2 // grid), 2 // grid, -1, 2 // grid).mean((1, 3)) for q in (x, z))
    built, taken = np.zeros(cx.shape, np.uint8), np.zeros(cx.shape, bool)
    lanes = np.zeros(cx.shape, bool)
    middle = centre(corners)
    near_wall = near_line(cx, cz, line)[0]
    if fort.get("bank"):
        built[near_wall < 2.02] = SHUT
        taken |= near_wall < 11
    for kind, px, pz, turn in holes:
        u, v = frame(turn, cx, cz, px, pz)
        lanes |= (np.abs(u) < CLEAR) & (np.abs(v) < (3.4 if fort.get("bank") else 9))
        taken |= (np.abs(u) < 9) & (v > -22) & (v < 9)
        tx, tz = px - math.sin(turn) * 20, pz - math.cos(turn) * 20
        taken |= near_line(cx, cz, [(tx, tz), middle])[0] < 6.5
    for px, pz, radius in fort.get("free") or []:
        taken |= np.hypot(cx - px, cz - pz) < radius
    things, placed = [], []

    def put(name, px, pz, turn, sink=0.0, size=None):
        code = covers(name, *frame(turn, cx, cz, px, pz))
        mine = (code > 0) & ((built == 0) | (code == WALL))
        built[mine] = code[mine]
        model = name if (SCENERY / f"{name}_colour.webp").exists() or "-" not in name else STAND_IN.get(name.split("-")[1])      # a name without a dash is a plant: assets/nature
        if model:
            things.append((model, float(px), float(pz), size or SCALE.get(model, 1.0), float(turn), float(sink)))

    for name, px, pz, turn, lift in sorted(rows, key=lambda r: r[0] in (style["wall"], f"{fort['style']}-ruin")):
        put(name, px, pz, turn, -lift)
    built[lanes] = 0
    walls = built > 0
    for kind, px, pz, turn in holes:
        if kind == "breach":
            stones(fort["style"], px, pz, turn, luck, put, things)
    for k in fort.get("guns") or []:                                # guns on the walls look out through the battlements
        (ax, az), (bx, bz) = corners[k], corners[(k + 1) % len(corners)]
        long = math.dist((ax, az), (bx, bz))
        ox, oz = (az - bz) / long, (bx - ax) / long
        if (ax + bx) / 2 * ox + (az + bz) / 2 * oz < middle[0] * ox + middle[1] * oz:
            ox, oz = -ox, -oz
        for n in range(int((long - 7) // 5)):
            t = (n + 0.5) / int((long - 7) // 5) * (long - 7) / long + 3.5 / long
            put("fort-gun", ax + (bx - ax) * t - ox * 0.5, az + (bz - az) * t - oz * 0.5, math.atan2(ox, oz), -6.5)
    for px, pz in fort.get("points_at") or []:                      # and on the points of a star
        a, long = math.atan2(px - middle[0], pz - middle[1]), math.hypot(px - middle[0], pz - middle[1])
        for side_ in (-0.09, 0.09):
            put("fort-gun", middle[0] + math.sin(a + side_) * (long - 9), middle[1] + math.cos(a + side_) * (long - 9), a + side_ * 4)
    court = nd.binary_fill_holes(inside.reshape(inside.shape[0] // (2 // grid), 2 // grid, -1, 2 // grid).mean((1, 3)) >= 0.5) & ~walls

    # ---- The landmark, and houses along the walls ----
    main = max([h for h in holes if h[0] == "gate"] or holes or [("gate", *corners[0], 0.0)], key=lambda h: math.cos(h[3]))      # its front looks to the gate that the camera sees best
    great = style["great" if fort.get("great") else "small"]
    if fort.get("mast"):
        put("fort-mast", *fort["mast"], 0.0)
        taken |= np.hypot(cx - fort["mast"][0], cz - fort["mast"][1]) < 5
    for name, (px, pz), turn in fort.get("extra", []):
        put(name, px, pz, turn)
        taken |= covers(name, *frame(turn, cx, cz, px, pz), more=5.0) > 0
    keep = fort.get("keep")
    room = nd.distance_transform_edt(court) * 2
    if keep is None:
        hx, hz = reaches(great)
        best = None
        for turn in (main[3], main[3] + math.pi / 2, main[3] - math.pi / 2):
            for px, pz in zip(cx[court & (room > min(hx, hz))][::2], cz[court & (room > min(hx, hz))][::2]):
                mine = covers(great, *frame(turn, cx, cz, px, pz), more=1.0) > 0
                if (mine & (taken | ~court)).any():
                    continue
                gap = min(room[mine].min(), 9)                      # tanks can drive all around it if there is room
                away = min((math.hypot(px - q[1], pz - q[2]) for q in holes), default=0)
                good = gap * 4 + min(away, 60) * 0.3 - math.hypot(px - middle[0], pz - middle[1]) * 0.35 - (3 if turn != main[3] else 0)
                if best is None or good > best[0]:
                    best = (good, px, pz, turn)
        keep = best and best[1:]
        if keep is None:
            print(f"{fort['name']}: no room for {great} in the court")
    if keep:
        put(great, *keep)
        placed.append((great, *keep))
        taken |= covers(great, *frame(keep[2], cx, cz, keep[0], keep[1]), more=8.0 if fort.get("great") else 6.0) > 0
    grass = np.zeros(cx.shape, np.float32)
    paths = worn(x, z, holes, keep or None, middle, luck) * inside
    if fort.get("inside") is not None:
        for name, px, pz, turn in fort["inside"]:
            put(name, px, pz, turn)
    else:
        beaten = paths.reshape(cx.shape[0], 2 // grid, -1, 2 // grid).mean((1, 3)) > 0.4
        grass = furnish(fort, style, corners, closed, dice, cx, cz, court, taken | beaten & bool(fort.get("great")), put)
    built[lanes] = 0
    fine = np.repeat(np.repeat(built, 2 // grid, 0), 2 // grid, 1)
    new = np.where((fine == WALL) | (fine == HOUSE) | (fine == SHUT) & ~band & inside, floor, new).astype(np.float32)          # soldiers on the roofs all stand equally high
    way = np.maximum(way, 0.85 * paths * (fine == 0))
    grass = np.clip(nd.zoom(nd.gaussian_filter(grass, 1.2), 2 // grid, order=1, grid_mode=True, mode="nearest") * 1.6 - 0.3 + 0.3 * ragged, 0, 1) * inside * (fine == 0) * (1 - paths)

    result = {"height": height.astype(np.float32).copy()}
    result["height"][at] = new
    for name, part, kind in (("built", fine, np.uint8), ("court", inside & (fine == 0), bool), ("way", way, np.float32), ("level", flat, np.float32), ("rubble", rubble, np.float32), ("grass", grass, np.float32)):
        result[name] = np.zeros(height.shape, kind)
        result[name][at] = part
    places = lambda kind: [[round(h[1], 1), round(h[2], 1)] for h in holes if h[0] == kind]
    result.update(things=things, gates=places("gate"), breaches=places("breach"), plan={
        "name": fort["name"], "great": bool(fort.get("great")), "style": fort["style"], "middle": [round(middle[0], 1), round(middle[1], 1)],
        "reach": round(max(math.hypot(c[0] - middle[0], c[1] - middle[1]) for c in corners) + style["front"], 1), "gates": places("gate")})
    return result


def centre(corners):
    """The middle of an area."""
    p, q = np.array(corners), np.roll(np.array(corners), -1, 0)
    cross = p[:, 0] * q[:, 1] - q[:, 0] * p[:, 1]
    return tuple(float(v) for v in ((p + q) * cross[:, None]).sum(0) / (3 * cross.sum()))


def stones(style, px, pz, turn, dice, put, things):
    """What lies around a gap in the wall: great pieces of it at the sides of the way, and a fan of stones that thins out."""
    out = lambda u, v: (px + u * math.cos(turn) + v * math.sin(turn), pz - u * math.sin(turn) + v * math.cos(turn))
    for u, v in ((-8.6, 6.5), (9.4, 7.5), (-11.5, 12), (10.8, 13.5), (8.8, -6), (-9.2, -7)):
        if dice.random() < 0.9:
            put(f"{style}-fall", *out(u + dice.uniform(-0.6, 1.2) * np.sign(u), v + dice.uniform(-1, 1)), turn + dice.uniform(-0.7, 0.7) + (math.pi if dice.random() < 0.5 else 0), dice.uniform(0.1, 0.5), dice.uniform(0.75, 1.15))
    for _ in range(90):
        v = dice.triangular(-10, 3, 20)
        half = 6.5 + 0.55 * max(0, v)
        u = dice.normal(0, 0.5) * half
        size = dice.uniform(0.3, 0.55) if abs(u) < 5 else dice.uniform(0.4, 1.3)          # in the way of a tank only small ones
        things.append(("stone", *map(float, out(u, v)), float(size), float(dice.uniform(0, math.tau)), 0.1))


def worn(x, z, holes, keep, middle, dice):
    """Paths across the court, from each gate to the others and to the landmark, 0 to 1. Nobody walks straight."""
    out = np.zeros(x.shape, np.float32)
    inner = [(h[1] - math.sin(h[3]) * 9, h[2] - math.cos(h[3]) * 9) for h in holes]
    hub = (middle[0] + dice.uniform(-5, 5), middle[1] + dice.uniform(-5, 5))
    ways = [(p, hub) for p in inner]
    if keep:
        k = 19 if math.dist(keep[:2], middle) > 24 else 13
        ways.append((hub, (keep[0] + math.sin(keep[2]) * k, keep[1] + math.cos(keep[2]) * k)))
    if len(inner) > 2:
        ways += [(inner[n], inner[n + 1]) for n in range(len(inner) - 1) if dice.random() < 0.6]
    thin = noise(x, z, 7, 981, 3)
    for n, (a, b) in enumerate(ways):
        long = math.dist(a, b) + 0.1
        bow = dice.uniform(-0.12, 0.12) * long
        mid = ((a[0] + b[0]) / 2 + (b[1] - a[1]) / long * bow, (a[1] + b[1]) / 2 - (b[0] - a[0]) / long * bow)
        far = near_line(x, z, land.curve([a, mid, b], 2))[0]
        half = 3.4 if n < len(inner) else 2.0
        out = np.maximum(out, step(half + 1.4, half - 1.0, far + 1.6 * thin) * (1 if n < len(inner) else 0.8))
    return np.maximum(out, step(8, 4, np.hypot(x - hub[0], z - hub[1]) + 2 * thin))


def furnish(fort, style, corners, closed, dice, cx, cz, court, taken, put):
    """
    Fills the court. A great one has quarters of different kinds: crowded ones where people live, barracks in rows, gardens with trees and a
    well, and yards with stores. The ways from the gates to the middle stay open. Returns where grass grows.
    """
    side = 1 if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(corners, corners[1:] + corners[:1])) > 0 else -1
    great, ruined, count, taken = bool(fort.get("great")), fort.get("ruined"), 0, taken.copy()
    room = nd.distance_transform_edt(court) * 2
    space = float(court.sum() * 4)
    most = max(12, int(space / 420)) if great else 1 if ruined else 3
    seeds, tried = [], np.flatnonzero(court & (room > 8))
    kinds = list(dice.permutation(["crowd", "garden", "barracks", "yard"])) if great else ["garden" if ruined or fort["style"] == "desert" else "yard"]
    for n in range(max(4, int(space / 1500)) if great else 1):
        if len(tried):
            best = max((int(k) for k in dice.choice(tried, 12)), key=lambda k: min((math.hypot(cx.flat[k] - q[0], cz.flat[k] - q[1]) for q in seeds), default=0) + (0 if great else -room.flat[k]))
            seeds.append((float(cx.flat[best]), float(cz.flat[best]), kinds[n % len(kinds)]))
    if not seeds:
        return np.zeros(cx.shape, np.float32)
    quarter = np.argmin([np.hypot(cx - q[0], cz - q[1]) for q in seeds], 0)
    of = lambda px, pz: seeds[int(np.argmin([math.hypot(px - q[0], pz - q[1]) for q in seeds]))][2]
    edges = []
    for k, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
        long = math.dist(a, b)
        edges.append((a, ((b[0] - a[0]) / long, (b[1] - a[1]) / long), long, closed[k]))

    def house(name, px, pz, turn, more):
        """Puts a house there if it fits. more: how much stays free around it."""
        nonlocal count, taken
        half, deep = reaches(name)
        view = frame(turn, cx, cz, px, pz)
        own = covers(name, *view) > 0
        if count >= most or own.sum() < half * deep * (0.9 if half > 3 else 0.5) or (own & (~court | taken)).any() or (covers(name, *view, more=1.0) > 0)[taken].any():
            return False
        put(name, px, pz, turn)
        taken |= covers(name, *view, more=more) > 0
        count += 1
        return True

    chance = {"crowd": (0.95, 1.6), "barracks": (0.85, 2.6), "garden": (0.22, 4.0), "yard": (0.35, 4.0)} if great else {"garden": (0.85, 3.0), "yard": (0.85, 2.5)}
    for k in dice.permutation(len(edges)):                          # with their backs to the wall
        (ax, az), (wx, wz), long, shut_ = edges[k]
        ox, oz = wz * side, -wx * side
        turn, u = math.atan2(-ox, -oz), 9.0
        while u < long - 9 and not fort.get("bank"):
            kind = of(ax + wx * u - ox * 9, az + wz * u - oz * 9)
            names = style["civil"] if kind == "crowd" else style["homes"]
            name = names[int(dice.integers(len(names)))] if count else style["homes"][0]                  # the first one is for soldiers
            half, deep = reaches(name)
            back = (style["deep"] if shut_ else 3.0) + deep + 0.8 + (dice.uniform(0, 1.5) if kind == "crowd" else 0)
            if dice.random() < chance[kind][0] and house(name, ax + wx * u - ox * back, az + wz * u - oz * back, turn, chance[kind][1]):
                u += half * 2
            u += 1.5
    if fort.get("bank"):                                            # in a star the houses stand free, sheltered by the earth
        for near in dice.choice(tried, 200) if len(tried) else ():
            house(style["homes"][0], float(cx.flat[near]), float(cz.flat[near]), fort.get("ahead", 0.0) + math.pi / 2 * int(dice.integers(4)), 4.0)
    grass = np.zeros(cx.shape, np.float32)
    for n, (sx, sz, kind) in enumerate(seeds):
        mine = court & (quarter == n)
        (ax, az), (wx, wz), long, _ = min(edges, key=lambda e: float(near_line(np.array([[sx]]), np.array([[sz]]), [e[0], (e[0][0] + e[1][0] * e[2], e[0][1] + e[1][1] * e[2])])[0][0, 0]))
        turn = math.atan2(-wz * side, wx * side) + (math.pi / 2 if dice.random() < 0.3 else 0)
        c, s = math.cos(turn), math.sin(turn)
        spot = lambda u, v: (sx + u * c + v * s, sz - u * s + v * c)
        free = lambda px, pz: (lambda i: bool(mine.flat[i] and not taken.flat[i]))(int(np.argmin(np.hypot(cx - px, cz - pz))))
        if kind in ("garden", "yard") or n == 0:                    # a well, before trees and houses take its place
            for near in dice.choice(np.flatnonzero(mine), 40) if mine.any() else ():
                most += 1
                if room.flat[near] > 6 and house("fort-well", float(cx.flat[near]), float(cz.flat[near]), turn, 4.0):
                    break
                most -= 1
        if kind in ("crowd", "barracks") and great:
            v, row = -30.0, 0
            while v < 32:
                u = -34.0 + dice.uniform(0, 5)
                while u < 34:
                    names = style["civil"] if kind == "crowd" else style["homes"][:1]
                    name = names[int(dice.integers(len(names)))]
                    px, pz = spot(u + reaches(name)[0], v + (dice.uniform(-0.8, 0.8) if kind == "crowd" else 0))
                    if of(px, pz) == kind and free(px, pz) and dice.random() < 0.9 and house(name, px, pz, turn + (math.pi if row % 2 else 0) + (dice.uniform(-0.06, 0.06) if kind == "crowd" else 0), 1.4 if kind == "crowd" else 2.4):
                        u += reaches(name)[0] * 2
                    u += 2.0 if kind == "crowd" else 3.0
                v += 9.0 if kind == "crowd" and row % 2 == 0 else 15.0
                row += 1
        elif kind == "garden":
            grass[mine] = 1
            for m in range(40 if great else 26):
                near = dice.choice(np.flatnonzero(mine))
                px, pz = cx.flat[near] + dice.uniform(-1, 1), cz.flat[near] + dice.uniform(-1, 1)
                if free(px, pz):
                    name, low, high = style["trees"][int(dice.integers(len(style["trees"])))]
                    put(name, px, pz, dice.uniform(0, math.tau), 0.15, dice.uniform(low, high))
                    taken = taken | (np.hypot(cx - px, cz - pz) < 4.2)
        else:
            for m in range(9 if great else 3):                      # stores in rows
                px, pz = spot((m % 3 - 1) * 9, (m // 3 - 1) * 8) if great else (cx.flat[k_] , cz.flat[k_]) if (k_ := int(dice.choice(np.flatnonzero(mine)))) >= 0 else (0, 0)
                if free(px, pz) and dice.random() < 0.8:
                    most += 1
                    house("fort-stores", px, pz, turn, 3.0)
    edge = nd.distance_transform_edt(court)
    for _ in range(24 if great else 5 if ruined else 9):            # goods in the corners
        name, size = [("crates", 1.0), ("drums", 0.8), ("sandbags", 1.0)][int(dice.integers(3))]
        n = np.flatnonzero(court & ~taken & (edge < 3.2))
        if len(n):
            m = int(dice.choice(n))
            put(name, cx.flat[m], cz.flat[m], dice.uniform(0, math.tau), 0.05, size * dice.uniform(0.8, 1.0))
            taken |= np.hypot(cx - cx.flat[m], cz - cz.flat[m]) < 5
    return grass


# ---------------------------------------------------------------- the test

TESTS = {
    "great-north": dict(style="north", great=True, floor=7.5, corners=[(150, 262), (143, 186), (196, 141), (268, 152), (292, 214), (246, 268)], gates=[(5, 0.5), (2, 0.5)], breaches=[(0, 0.5)], skirt=26),
    "great-delta": dict(style="delta", great=True, floor=6.0, corners=[(138, 270), (138, 142), (270, 134), (298, 190), (290, 272)], gates=[(4, 0.5), (1, 0.4), (3, 0.5)], breaches=[(0, 0.6)], skirt=20),
    "great-desert": dict(style="desert", great=True, floor=9.0, corners=[(146, 250), (152, 172), (206, 140), (276, 158), (284, 236), (216, 272)], gates=[(5, 0.5), (3, 0.5)], breaches=[(1, 0.5)], skirt=30),
    "great-storm": dict(style="storm", great=True, floor=7.0, corners=[(142, 246), (158, 160), (222, 138), (284, 172), (280, 256), (206, 276)], gates=[(5, 0.5)], breaches=[(3, 0.4)], open_edges=[1], skirt=18),
    "small-north": dict(style="north", great=False, floor=5.0, corners=[(182, 232), (180, 178), (234, 178), (240, 232)], gates=[(3, 0.5)], breaches=[(1, 0.5)], skirt=16),
    "small-delta": dict(style="delta", great=False, floor=5.0, corners=[(182, 228), (182, 180), (232, 180), (232, 228)], gates=[(3, 0.5)], breaches=[(0, 0.5)], skirt=14),
    "small-desert": dict(style="desert", great=False, floor=6.0, corners=[(184, 232), (174, 190), (212, 170), (244, 196), (234, 236)], gates=[(4, 0.5)], breaches=[(1, 0.5)], skirt=16),
    "small-storm": dict(style="storm", great=False, floor=6.0, corners=[(184, 230), (180, 186), (226, 178), (238, 224)], gates=[(3, 0.5)], breaches=[(1, 0.5)], skirt=14),
    "tower-storm": dict(style="storm", kind="tower", great=False, floor=6.0, corners=[(184, 230), (180, 186), (226, 178), (238, 224)], gates=[(3, 0.5)], breaches=[(1, 0.5)], skirt=14),
    "tower-desert": dict(style="desert", kind="tower", great=False, floor=6.0, corners=[(184, 232), (174, 190), (212, 170), (244, 196), (234, 236)], gates=[(4, 0.5)], breaches=[(0, 0.5)], skirt=14),
    "star-north": dict(style="north", kind="star", great=False, floor=6.0, corners=[(182, 232), (180, 178), (234, 178), (240, 232)], gates=[(3, 0.5)], breaches=[(1, 0.5)], skirt=18),
    "star-storm": dict(style="storm", kind="star", points=5, great=False, floor=6.0, corners=[(182, 232), (180, 178), (234, 178), (240, 232)], gates=[(3, 0.5), (2, 0.5)], breaches=[], skirt=18),
    "battery-storm": dict(style="storm", kind="battery", great=False, floor=6.0, corners=[(184, 230), (180, 186), (226, 178), (238, 224)], to=(60, 260), gates=[(2, 0.5)], breaches=[], skirt=12),
    "battery-north": dict(style="north", kind="battery", great=False, floor=6.0, corners=[(184, 230), (180, 186), (226, 178), (238, 224)], to=(60, 230), gates=[(2, 0.5)], breaches=[(0, 0.5)], skirt=12),
    "battery-delta": dict(style="delta", kind="battery", great=False, floor=5.0, corners=[(184, 230), (180, 186), (226, 178), (238, 224)], to=(210, 330), gates=[(1, 0.5)], breaches=[], skirt=12),
    "barrier-north": dict(style="north", kind="barrier", great=False, floor=6.0, line=[(150, 216), (200, 226), (258, 214)], to=(200, 330), gates=[(200, 226)], breaches=[(240, 220)], skirt=18),
    "barrier-desert": dict(style="desert", kind="barrier", great=False, floor=6.0, corners=[(184, 232), (174, 190), (212, 170), (244, 196), (234, 236)], gates=[(4, 0.5)], breaches=[], skirt=18),
    "ruin-delta": dict(style="delta", kind="ruin", great=False, floor=5.0, corners=[(176, 232), (182, 176), (236, 172), (250, 214), (216, 246)], gates=[(4, 0.5)], breaches=[(1, 0.5)], skirt=14),
    "ruin-desert": dict(style="desert", kind="ruin", great=False, floor=6.0, corners=[(178, 236), (170, 186), (212, 162), (252, 196), (240, 240)], gates=[(4, 0.5)], breaches=[(1, 0.5)], skirt=16),
}


def walk(height, built, start, wide):
    """All cells that somebody reaches who is `wide` cells wide (1 or 3), does not climb more than 1.4 m and does not cut corners."""
    free = nd.binary_erosion(built == 0, np.ones((wide, wide)), border_value=0) if wide > 1 else built == 0
    seen, todo = np.zeros(free.shape, bool), [start]
    if not free[start]:
        return seen
    seen[start] = True
    while todo:
        r, c = todo.pop()
        open_ = {}
        for dr, dc in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            q = r + dr, c + dc
            open_[dr, dc] = 0 <= q[0] < free.shape[0] and 0 <= q[1] < free.shape[1] and free[q] and abs(height[q] - height[r, c]) <= 1.4 and (not dr or not dc or (open_[dr, 0] and open_[0, dc]))
            if open_[dr, dc] and not seen[q]:
                seen[q] = True
                todo.append(q)
    return seen


def check(w, fort, result):
    """Closed for tanks except at gates and gaps, and each of these lets a tank of three cells through. Returns what is wrong."""
    wrong, fort = [], shape(fort, STYLES[fort["style"]])
    h, built = land.cells(result["height"], w), land.cells(result["built"], w, np.max)
    if (built != land.cells(result["built"], w, np.min)).any():
        wrong.append("built is not in whole cells")
    court = land.cells(result["court"].astype(np.float32), w) > 0.5
    middle = result["plan"]["middle"]
    cz, cx = np.mgrid[0:h.shape[0], 0:h.shape[1]] * 2 + 1
    free = nd.binary_erosion(built == 0, np.ones((3, 3))) & court
    start = np.unravel_index(np.argmin(np.where(free, np.hypot(cx - middle[0], cz - middle[1]), 1e9)), h.shape)
    holes = [("gate", *g) for g in result["gates"]] + [("breach", *g) for g in result["breaches"]]
    _, found, corners, closed = plan_walls(fort, STYLES[fort["style"]])
    turns = {(k, round(x, 1), round(z, 1)): t for k, x, z, t in found}
    def shut(which):
        """Closes gates and gaps, and the edges without a wall."""
        b = built.copy()
        for k, x, z in which:
            u, v = frame(turns[k, x, z], cx, cz, x, z)
            b[(np.abs(u) < 11) & (np.abs(v) < 2.2)] = SHUT
        for n, c in enumerate(closed):
            if not c:
                b[near_line(cx, cz, [corners[n], corners[(n + 1) % len(corners)]])[0] < 2.2] = SHUT
        return b
    outside = lambda seen: seen[2, 2] or seen[:, 0].any() or seen[-1].any() or seen[:, -1].any() or seen[0].any()
    if outside(walk(h, shut(holes), start, 1)):
        wrong.append("the wall has a hole")
    for hole in holes:
        if not outside(walk(h, shut([q for q in holes if q != hole]), start, 3)):
            wrong.append(f"no tank gets through the {hole[0]} at {hole[1:]}")
        u, v = frame(turns[hole], cx, cz, *hole[1:])
        open_ = ((np.abs(v) < 4) & (np.abs(u) < 7) & (built == 0)).sum() * 4 / 8           # on average, because a gate that stands askew has steps of 2 m
        if hole[0] == "gate" and open_ < 10:
            wrong.append(f"the gate at {hole[1:]} is only {open_:.1f} m wide")
    reached = walk(h, built, start, 3)
    whole = np.where(court & (built == 0) & nd.binary_dilation(reached, np.ones((3, 3))), 1, 0)[:court.shape[0] // 4 * 4, :court.shape[1] // 4 * 4]
    tanks = int(whole.reshape(whole.shape[0] // 4, 4, -1, 4).min((1, 3)).sum()) // 2          # places of 8 x 8 m, and every second one stays free to drive
    if fort.get("great") and tanks < 30:
        wrong.append(f"only {tanks} tanks have room in the court")
    share = nd.binary_dilation(reached, np.ones((3, 3)))[court].mean()
    if share < 0.85:
        wrong.append(f"tanks reach only {share:.0%} of the court")
    under = h[(built == WALL) | (built == HOUSE)]
    if np.ptp(under) > 0.02:
        wrong.append(f"the ground under the walls is uneven by {np.ptp(under):.2f} m")
    count = {}
    for t in result["things"]:
        count[t[0]] = count.get(t[0], 0) + 1
    houses = int((built == HOUSE).sum()) * 4
    print(f"{fort['name']}: court {int(court.sum()) * 4} m2, tanks reach {share:.0%} and {tanks} have room, walls for soldiers {int((built == WALL).sum()) * 4} m2, houses {houses} m2; " + ", ".join(f"{n} {k}" for k, n in sorted(count.items())))
    for text in wrong:
        print("   WRONG:", text)
    return wrong


def test(folder, names=(), pictures=True, level=1):
    """Raises a great and a small fort of each style on rolling land, checks and draws them."""
    folder, failed = Path(folder), 0
    folder.mkdir(parents=True, exist_ok=True)
    for name in names or TESTS:
        fort = {"name": name, "keep": None, "inside": None, **TESTS[name]}
        w = land.World(420, 400)
        ground = 3.2 + 2.2 * noise(w.x, w.z, 150, 5, 2) + 0.4 * noise(w.x, w.z, 30, 6, 2) - 3.4 * step(210, 60, w.x + 30 * noise(w.x, w.z, 90, 8, 2))
        result = raise_fort(w, ground.astype(np.float32), fort)
        failed += len(check(w, fort, result))
        if pictures:
            draw(w, result, folder / f"{name}.png", level)
    print("ALL PASS" if not failed else f"{failed} WRONG")
    return failed


# ---------------------------------------------------------------- pictures

def draw(w, result, path, level=1, size=(1600, 900)):
    """From above on the left; from the game's angle on the right; below them the whole fort from low in the south-west."""
    from PIL import Image
    x, z = result["plan"]["middle"]
    r = result["plan"]["reach"] + 14
    top = view(w, result, level, (size[0] // 2, size[1]), (0.001, 1, 0.0012), (x, z), r * 2)
    game = view(w, result, level, (size[0] // 2, size[1]), (0.0, 1.18, 1.0), (x, z), r * 1.75)
    low = view(w, result, level, (size[0], size[1]), (-0.55, 0.42, 0.9), (x, z), r * 2.3)
    page = Image.new("RGB", (size[0], size[1] * 2))
    page.paste(top, (0, 0)), page.paste(game, (size[0] // 2, 0)), page.paste(low, (0, size[1]))
    page.save(path)


@land.nb.njit(cache=True)
def _raster(xy, depth, w, h):
    best, which, inside = np.full((h, w), -1e9, np.float32), np.full((h, w), -1, np.int32), np.zeros((h, w, 3), np.float32)
    for t in range(len(xy)):
        ax, ay, bx, by, cx, cy = xy[t, 0, 0], xy[t, 0, 1], xy[t, 1, 0], xy[t, 1, 1], xy[t, 2, 0], xy[t, 2, 1]
        size = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax)
        if abs(size) < 1e-9:
            continue
        for y in range(max(0, int(min(ay, by, cy))), min(h, int(max(ay, by, cy)) + 2)):
            for x in range(max(0, int(min(ax, bx, cx))), min(w, int(max(ax, bx, cx)) + 2)):
                b = ((x + 0.5 - ax) * (cy - ay) - (y + 0.5 - ay) * (cx - ax)) / size
                c = ((bx - ax) * (y + 0.5 - ay) - (by - ay) * (x + 0.5 - ax)) / size
                a = 1 - b - c
                if a >= -1e-4 and b >= -1e-4 and c >= -1e-4:
                    d = a * depth[t, 0] + b * depth[t, 1] + c * depth[t, 2]
                    if d > best[y, x]:
                        best[y, x], which[y, x] = d, t
                        inside[y, x, 0], inside[y, x, 1], inside[y, x, 2] = a, b, c
    return best, which, inside


def view(w, result, level, size, way, middle, span, sun=(-0.55, 0.80, 0.42), sharp=2, cache={}):
    """The fort on its land, drawn like the sheets of houses.py, but fast enough for a hundred pieces."""
    from PIL import Image

    from houses import OUT, load, looking, turning
    grid, h = land.GRID, result["height"]
    row, column = int((middle[1] + BEYOND) / grid), int((middle[0] + BEYOND) / grid)
    far = int(span * 0.9 / grid)
    r0, r1, c0, c1 = max(0, row - far), min(h.shape[0], row + far), max(0, column - far), min(h.shape[1], column + far)
    part = np.s_[r0:r1, c0:c1]
    p = np.stack([w.x[part] + grid / 2, h[part], w.z[part] + grid / 2], -1).astype(np.float64)
    dz, dx = np.gradient(h[part], grid)
    n = np.stack([-dx, np.ones_like(dx), -dz], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    fine = noise(w.x[part], w.z[part], 6, 3, 3)[..., None]
    ground = np.array([0.42, 0.45, 0.29]) + fine * 0.05
    ground = mix(ground, np.array([0.55, 0.50, 0.40]) + fine * 0.05, step(0.8, 1.0, result["level"][part])[..., None] * 0.9)
    ground = mix(ground, np.array([0.60, 0.54, 0.42]) + fine * 0.04, result["way"][part][..., None])
    ground = mix(ground, np.array([0.42, 0.46, 0.28]) + fine * 0.05, result["grass"][part][..., None] * 0.85)
    ground = mix(ground, np.array([0.66, 0.63, 0.57]) + fine * 0.10, result["rubble"][part][..., None] * 0.8)
    ground = mix(ground, [0.62, 0.57, 0.44], step(1.6, 0.6, h[part])[..., None])
    quads = lambda q: np.concatenate([np.stack([q[1:, :-1], q[1:, 1:], q[:-1, 1:]], 2), np.stack([q[1:, :-1], q[:-1, 1:], q[:-1, :-1]], 2)]).reshape(-1, 3, q.shape[-1])
    points, normals, shades, skins = [quads(p)], [quads(n)], [quads(ground)], [np.full(len(quads(p)), -1)]
    pictures, names = [], []
    for name, x, z, scale, turn, sink in result["things"]:
        name, scale = ("boulder", scale * 0.35) if name == "stone" else (name, scale)        # the game makes its stones by itself
        if (name, level) not in cache:
            cache[name, level] = load(name, level), *(np.asarray(Image.open(OUT / f"{name}_{kind}.webp").convert("RGB" if kind == "colour" else "RGBA")).astype("f4") / 255 for kind in ("colour", "detail"))
        if name not in names:
            names.append(name), pictures.append(cache[name, level][1:])
        q, m, uv = cache[name, level][0]
        t = turning(turn)
        points.append(q * scale @ t.T + [x, land.pick(h, [x], [z])[0] - sink, z]), normals.append(m @ t.T)
        shades.append(np.dstack([uv, np.zeros(uv.shape[:2])])), skins.append(np.full(len(q), names.index(name)))
    p, n, shade, skin = (np.concatenate(q) for q in (points, normals, shades, skins))
    axes, wide, high = looking(way), size[0] * sharp, size[1] * sharp
    focus, scale = axes @ np.array([middle[0], h[row, column] + 3, middle[1]]), wide / span
    q = p @ axes.T
    _, which, inside = _raster(np.stack([(q[..., 0] - focus[0]) * scale + wide / 2, high / 2 - (q[..., 1] - focus[1]) * scale], 2), q[..., 2], wide, high)
    t = which.clip(0)
    place, normal, at = ((inside[..., None] * a[t]).sum(2) for a in (p, n, shade))
    colour = at.copy()
    e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], shade[:, 1] - shade[:, 0], shade[:, 2] - shade[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    det = np.where(np.abs(det) < 1e-12, 1, det)[:, None]
    right, down = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / det, (e2 * d1[:, :1] - e1 * d2[:, :1]) / det
    right, down = (a / np.linalg.norm(a, axis=1, keepdims=True).clip(1e-9) for a in (right, down))
    bump = np.full((*which.shape, 2), 0.5)
    for k, (c, d) in enumerate(pictures):
        mine = (skin[t] == k) & (which >= 0)
        if mine.any():
            u, v = (at[mine][:, 0] * c.shape[1]).astype(int).clip(0, c.shape[1] - 1), (at[mine][:, 1] * c.shape[0]).astype(int).clip(0, c.shape[0] - 1)
            colour[mine], bump[mine] = c[v, u], d[v, u, :2]
    normal = right[t] * (bump[..., :1] * 2 - 1) - down[t] * (bump[..., 1:2] * 2 - 1) + normal
    normal /= np.linalg.norm(normal, axis=2, keepdims=True).clip(1e-9)
    behind = (np.cross(e1, e2) @ axes[2] < 0)[t]
    normal = np.where((behind & (skin[t] >= 0))[..., None], -normal, normal)
    light_axes = looking(sun)
    s, dots = p @ light_axes.T, 3000
    centre_, wide_ = light_axes @ np.array([middle[0], 0, middle[1]]), span * 1.9
    best, _, _ = _raster((s[..., :2] - centre_[:2]) / wide_ * dots + dots / 2, s[..., 2], dots, dots)
    e = (place + normal * 0.08) @ light_axes.T
    gx, gy = (((e[..., c] - centre_[c]) / wide_ * dots + dots / 2).astype(int).clip(1, dots - 2) for c in (0, 1))
    lit = sum((best[gy + b, gx + a] < e[..., 2] + 0.12).astype(np.float32) for a, b in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1))) / 5
    facing = np.clip(normal @ light_axes[2], 0, 1) * lit
    bright = facing[..., None] * np.array([2.35, 2.2, 1.95]) + (0.55 + 0.45 * normal[..., 1:2]) * np.array([0.52, 0.62, 0.78])
    out = np.clip(colour, 0, 1) ** 2.2 * bright
    out[which < 0] = (0.42, 0.50, 0.58)
    out = np.clip(out / (1 + 0.28 * out), 0, 1) ** (1 / 2.2)
    return Image.fromarray((out.reshape(size[1], sharp, size[0], sharp, 3).mean((1, 3)) * 255).astype("u1"))


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    sys.exit(1 if test(sys.argv[1], [a for a in sys.argv[2:] if a in TESTS], "quick" not in sys.argv) else 0)
