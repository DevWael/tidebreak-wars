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
    "house-a": [(HOUSE, -5, 5, -5, 5)], "house-b": [(HOUSE, -7, 7, -5, 5)], "house-c": [(HOUSE, -6, 6, -6, 6)], "apartments": [(HOUSE, -8, 8, -6, 6)], "norman-a": [(SHUT, -4, 4, -4, 4)], "norman-b": [(SHUT, -6, 6, -4, 4)],
    "water-tower": [(SHUT, -4, 4, -4, 4)], "farmhouse": [(SHUT, -8, 8, -4, 4)],
}
BASTION = [(-8, -6), (8, -6), (8, 3), (0, 12), (-8, 3)]          # the angular bastion of the north, seen from above
SCALE = {"gatehouse": 1.25}                                     # the old gate of the Mount is 8 m wide; a fortress needs 10
STAND_IN = {"wall": "rampart", "tower": "tower", "bastion": "tower", "gate": "gatehouse", "citadel": "keep", "keep": "keep", "watch": "water-tower", "barracks": "farmhouse"}     # until a model is there

# into: how far from a corner the wall begins, inside the tower. wide: how much of an edge a gate takes. deep: from the line of the wall inwards.
STYLES = {
    "north": dict(wall="north-wall", tower="north-bastion", gate="north-gate", breach="north-breach", great="north-citadel", small="north-watch", homes=["north-barracks"], into=7.2, wide=20, deep=3.0, front=5.0),
    "delta": dict(wall="delta-wall", tower="delta-tower", gate="delta-gate", breach="delta-breach", great="delta-citadel", small="delta-watch", homes=["delta-barracks"], into=5.0, wide=22, deep=2.4, front=4.0),
    "desert": dict(wall="desert-wall", tower="desert-tower", gate="desert-gate", breach="desert-breach", great="desert-keep", small="desert-watch", homes=["desert-barracks", "desert-barracks", "house-a"], into=4.3, wide=22, deep=2.2, front=3.5),
    "storm": dict(wall="rampart", tower="tower", gate="gatehouse", breach="storm-breach", great="keep", small="storm-watch", homes=["storm-barracks", "norman-b", "norman-a", "storm-barracks"], into=4.4, wide=20, deep=2.0, front=3.0, battery="storm-battery"),
}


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
    rows, holes = [], []
    battery = list(fort.get("batteries") or [])
    if not battery and fort.get("great") and (SCENERY / f"{style.get('battery')}.glb").exists() and fort.get("batteries") is None:         # the guns look out over the longest wall without a gate
        busy = {e for e, _ in [*fort.get("gates", []), *(fort.get("breaches") or [])]}
        free = [k for k in range(count) if closed[k] and k not in busy and longs[k] > 48]
        battery = [(max(free, key=lambda k: longs[k]), 0.5)] if free else []
    for k in range(count):
        before = (k - 1) % count
        if not closed[k] and not closed[before]:
            continue
        x, z = corners[k]
        a, b = outs[before], outs[k]
        if style["tower"].endswith("bastion"):                      # its point looks away from both walls; at a corner that points inwards it looks into the court
            bend = ways[before][0] * b[0] + ways[before][1] * b[1]
            mx, mz = a[0] + b[0], a[1] + b[1]
            turn = math.atan2(mx, mz) + (math.pi if bend < -0.02 else 0)
        else:
            turn = math.atan2(*(b if closed[k] else a))
        rows.append((style["tower"], x, z, turn, 0.0))
    for k in range(count):
        if not closed[k]:
            continue
        long, (ax, az), way, out = longs[k] - 2 * style["into"], corners[k], ways[k], outs[k]
        turn = math.atan2(*out)
        here = sorted([(t, "gate", style["wide"]) for e, t in fort.get("gates", []) if e == k] + [(t, "breach", 16) for e, t in fort.get("breaches") or [] if e == k] + [(t, "battery", 32) for e, t in battery if e == k])
        middles, pieces = share_out(long, [q[2] for q in here], [q[0] * longs[k] - style["into"] for q in here])
        spot = lambda u: (ax + way[0] * (style["into"] + u), az + way[1] * (style["into"] + u))
        for n, u in enumerate(pieces):                              # where two pieces overlap, one stands 3 cm back, or their faces would flicker
            x, z = spot(u)
            rows.append((style["wall"], x - out[0] * 0.03 * (n % 2), z - out[1] * 0.03 * (n % 2), turn, -0.02 * (n % 2)))
        for (_, kind, _), u in zip(here, middles):
            x, z = spot(u)
            rows.append((style[kind], x, z, turn, -float(hump(0, 0)) if kind == "breach" else 0.0))
            if kind != "battery":
                holes.append((kind, x, z, turn))
    return rows, holes, corners, closed


def raise_fort(w, height, fort):
    """
    fort: a dictionary with
        name, style ("north", "delta", "desert", "storm"), great (True or False), floor (height of the court in m)
        corners [(x, z), ...]       the line of the wall: any polygon without crossings. An edge with a gate is at least 36 m long
        gates, breaches [(edge, 0..1), ...]     edge n runs from corner n to n + 1. They move by up to 4 m, so that whole pieces of wall fit
        open_edges [edge, ...]      no wall there, for example on a cliff
        keep (x, z, turn)           the landmark; None: a good place is found; False: there is none
        inside [(name, x, z, turn), ...]        what stands in the court; None: it furnishes itself
        skirt                       metres in which the ground outside meets the land
        free [(x, z, radius), ...]  optional: nothing is put there, for example around a vent
        batteries [(edge, 0..1)]    optional, storm only: where the sea battery stands. [] for none
        seed                        optional
    Returns a dictionary: height, built (0 nothing, 1 wall that soldiers climb, 2 nobody, 3 house for soldiers), things, court, gates,
    breaches, plan as the contract of the big maps says, and way (0 to 1: roads through gates and gaps, for the painter), level (0 to 1: the ground of the fort).
    """
    grid, style = land.GRID, STYLES[fort["style"]]
    floor, skirt, dice = float(fort["floor"]), max(4.0, float(fort.get("skirt", 24))), np.random.default_rng(fort.get("seed", len(fort["name"])))
    rows, holes, corners, closed = plan_walls(fort, style)
    # Only a window of the world is touched. Its edge lies on whole cells of 2 m.
    pad = skirt * 1.2 + 170
    x0, z0 = (2 * math.floor((min(c[n] for c in corners) - pad) / 2) for n in (0, 1))
    x1, z1 = (2 * math.ceil((max(c[n] for c in corners) + pad) / 2) for n in (0, 1))
    at = np.s_[max(0, (z0 + BEYOND) // grid):max(0, (z1 + BEYOND) // grid), max(0, (x0 + BEYOND) // grid):max(0, (x1 + BEYOND) // grid)]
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
        if name != style["wall"]:
            level |= covers(name, *frame(turn, x, z, px, pz), more=3.0) > 0
    e = nd.distance_transform_edt(~level).astype(np.float32) * grid
    reach = nd.gaussian_filter(np.where(np.array(closed), skirt, min(skirt, 7.0))[np.clip(where.astype(int), 0, len(closed) - 1)].astype(np.float32), 5 / grid) * (1 + 0.16 * noise(x, z, 24, 977, 2))
    flat = step(np.maximum(reach, 3), 0, e)
    new = mix(old, floor, flat)
    way = np.zeros(old.shape, np.float32)
    for kind, px, pz, turn in holes:                                # a road leads through each gate and each gap down to the land
        u, v = frame(turn, x, z, px, pz)
        s = np.arange(0, 150, 1.0)
        gx, gz = px + math.sin(turn) * s, pz + math.cos(turn) * s
        row, column = (np.clip(((q - o) / grid).astype(int), 0, n - 1) for q, o, n in ((gz, z[0, 0] - grid / 2, old.shape[0]), (gx, x[0, 0] - grid / 2, old.shape[1])))
        there = nd.gaussian_filter1d(nd.gaussian_filter(new, 2 / grid)[row, column].astype(float), 3)
        begin = style["front"] + 3.0
        most = STEEP * np.maximum(0, s - begin)
        road = floor + np.clip(there - floor, -most, most)
        # Only as long as the road is not at the height of the land yet, and it never climbs back: after that the land goes on by itself.
        off = np.abs(road - there) > 0.12
        end = min(float(s[-1]), float(s[off].max()) if off.any() else begin) + 4
        here = np.interp(v, s, nd.gaussian_filter1d(road, 1.5)).astype(np.float32)
        lane = step(LANE + 3 + np.minimum(12, 1.6 * np.abs(here - new)), LANE - 0.5, np.abs(u)) * step(end + 8, end, v) * (v > 0)
        new = mix(new, here, lane)
        way = np.maximum(way, step(LANE + 0.5, LANE - 1.5, np.abs(u)) * step(end + 6, end - 2, v) * step(-16, -10, v))
        if kind == "breach":
            new = new + hump(u, v).astype(np.float32) * (np.abs(v) < 14)
    new = np.where(level & (way < 0.01), floor, new).astype(np.float32)

    # ---- What stands there, in cells of 2 m ----
    cx, cz = (q.reshape(q.shape[0] // (2 // grid), 2 // grid, -1, 2 // grid).mean((1, 3)) for q in (x, z))
    built, taken = np.zeros(cx.shape, np.uint8), np.zeros(cx.shape, bool)
    lanes = np.zeros(cx.shape, bool)
    middle = centre(corners)
    for kind, px, pz, turn in holes:
        u, v = frame(turn, cx, cz, px, pz)
        lanes |= (np.abs(u) < CLEAR) & (np.abs(v) < 9)
        taken |= (np.abs(u) < 9) & (v > -22) & (v < 9)
        tx, tz = px - math.sin(turn) * 20, pz - math.cos(turn) * 20
        taken |= near_line(cx, cz, [(tx, tz), middle])[0] < 6.5
    for px, pz, radius in fort.get("free") or []:
        taken |= np.hypot(cx - px, cz - pz) < radius
    things, placed = [], []

    def put(name, px, pz, turn, sink=0.0, size=None):
        code = covers(name, *frame(turn, cx, cz, px, pz))
        built[(code > 0) & ((built == 0) | (code == WALL))] = code[(code > 0) & ((built == 0) | (code == WALL))]
        model = name if (SCENERY / f"{name}.glb").exists() else STAND_IN.get(name.split("-")[1])
        if model:
            things.append((model, float(px), float(pz), size or SCALE.get(model, 1.0), float(turn), float(sink)))

    for name, px, pz, turn, lift in sorted(rows, key=lambda r: r[0] == style["wall"]):
        put(name, px, pz, turn, -lift)
    built[lanes] = 0
    walls = built > 0
    court = nd.binary_fill_holes(inside.reshape(inside.shape[0] // (2 // grid), 2 // grid, -1, 2 // grid).mean((1, 3)) >= 0.5) & ~walls

    # ---- The landmark, and houses along the walls ----
    main = max([h for h in holes if h[0] == "gate"] or holes or [("gate", *corners[0], 0.0)], key=lambda h: math.cos(h[3]))      # its front looks to the gate that the camera sees best
    great = style["great" if fort.get("great") else "small"]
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
    if fort.get("inside") is not None:
        for name, px, pz, turn in fort["inside"]:
            put(name, px, pz, turn)
    else:
        furnish(fort, style, corners, closed, dice, cx, cz, court, taken, put)
    built[lanes] = 0
    fine = np.repeat(np.repeat(built, 2 // grid, 0), 2 // grid, 1)
    new = np.where(fine > 0, floor, new)                            # soldiers on the roofs all stand equally high

    result = {"height": height.astype(np.float32).copy()}
    result["height"][at] = new
    for name, part, kind in (("built", fine, np.uint8), ("court", inside & (fine == 0), bool), ("way", way, np.float32), ("level", flat, np.float32)):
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


def furnish(fort, style, corners, closed, dice, cx, cz, court, taken, put):
    """Houses with their backs to the wall, a second row in a great fort, and goods in the corners. The ways from the gates to the middle stay open."""
    side = 1 if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(corners, corners[1:] + corners[:1])) > 0 else -1
    full = ~court | taken
    great, count = bool(fort.get("great")), 0
    most = max(12, int(court.sum() * 4 / 750)) if great else 3
    for row in range(2 if great else 1):
        for k in dice.permutation(len(corners)):
            (ax, az), (bx, bz) = corners[k], corners[(k + 1) % len(corners)]
            long = math.hypot(bx - ax, bz - az)
            wx, wz = (bx - ax) / long, (bz - az) / long
            ox, oz = wz * side, -wx * side
            turn, u = math.atan2(-ox, -oz), 9.0
            while u < long - 9:
                name = style["homes"][int(dice.integers(len(style["homes"]))) if count else 0]        # the first one is for soldiers
                half, deep = reaches(name)
                back = (style["deep"] if closed[k] else 3.0) + deep + 0.8 + row * (deep * 2 + 9)
                px, pz = ax + wx * u - ox * back, az + wz * u - oz * back
                own, wider = (covers(name, *frame(turn, cx, cz, px, pz), more=m) > 0 for m in (0.0, 1.2))
                if not (own & full).any() and (own.sum() >= half * deep * 0.9) and not (wider & taken).any() and count < most and dice.random() < (0.85 if row == 0 else 0.7):
                    put(name, px, pz, turn)
                    taken |= covers(name, *frame(turn, cx, cz, px, pz), more=5.0 if row or dice.random() < 0.4 else 2.5) > 0
                    full = ~court | taken
                    count += 1
                    u += half * 2
                u += 1.5
    goods = [("crates", 1.0), ("drums", 0.8), ("sandbags", 1.0)]
    for _ in range(24 if great else 9):
        name, size = goods[int(dice.integers(3))]
        n = np.flatnonzero(~full & ~taken & (nd.distance_transform_edt(court) < 3.2))
        if len(n):
            m = int(dice.choice(n))
            put(name, cx.flat[m], cz.flat[m], dice.uniform(0, math.tau), 0.05, size * dice.uniform(0.8, 1.0))
            taken |= np.hypot(cx - cx.flat[m], cz - cz.flat[m]) < 5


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
    wrong = []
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
    share = nd.binary_dilation(reached, np.ones((3, 3)))[court].mean()
    if share < 0.85:
        wrong.append(f"tanks reach only {share:.0%} of the court")
    under = h[(built > 0) & (land.cells(result["way"], w) < 0.01)]
    if np.ptp(under) > 0.02:
        wrong.append(f"the ground under the walls is uneven by {np.ptp(under):.2f} m")
    count = {}
    for t in result["things"]:
        count[t[0]] = count.get(t[0], 0) + 1
    houses = int((built == HOUSE).sum()) * 4
    print(f"{fort['name']}: court {int(court.sum()) * 4} m2, tanks reach {share:.0%}, walls for soldiers {int((built == WALL).sum()) * 4} m2, houses {houses} m2; " + ", ".join(f"{n} {k}" for k, n in sorted(count.items())))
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
    ground = mix(ground, [0.62, 0.57, 0.44], step(1.6, 0.6, h[part])[..., None])
    quads = lambda q: np.concatenate([np.stack([q[1:, :-1], q[1:, 1:], q[:-1, 1:]], 2), np.stack([q[1:, :-1], q[:-1, 1:], q[:-1, :-1]], 2)]).reshape(-1, 3, q.shape[-1])
    points, normals, shades, skins = [quads(p)], [quads(n)], [quads(ground)], [np.full(len(quads(p)), -1)]
    pictures, names = [], []
    for name, x, z, scale, turn, sink in result["things"]:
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
