"""
The toolbox for big maps with four to eight start places. It adds to land.py what land of two kilometres needs: rain that cuts
valleys and fills their floors, rivers that begin somewhere, places for many bases, and pictures that show the whole and any part.

Each big map is a module with NAME, SEED, LOOK and these steps, like the small ones in draw.py:

    build()             the grid w and a dictionary r with "height", "things" of the fortresses and whatever the other steps need
    paint(w, r)         the colour of each metre of ground, and more for stuff()
    ground(w, r)        height and kind of each cell of 2 m, for the rules
    plan(w, r, h, kind) start places, vents, salvage, fortresses and texts, in metres
    stuff(w, r, more)   how much of each material lies where
    things(w, r)        plants, stones and houses
    CORNER              the north-west corner of the map in the numbers of the module, (0, 0) without it. plan() always gives metres from that corner
    ice(w, r)           only where the sea freezes: 1 on ice, 0 on water that stays open
    FAIRER              what plan() has laid and matches have shown to be unfair, without a new search that would move everything else: see fairer()

    python3 tools/maps/NAME.py FOLDER                a sketch with a point for each 2 m: pictures, rules and plan in FOLDER
    python3 tools/maps/NAME.py FOLDER full           the real map with a point for each metre, also in FOLDER
    ... again                                        keeps the land of the last run and only paints and places anew
    ... look=X,Z,REACH                               also a large picture of the part around a place, at Ebb and at Flood; may come more than once
    ... full install                                 writes the files of the game, into data/maps and game/maps
"""
import json
import math
import pickle
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from heapq import heappop, heappush
from pathlib import Path

import numba as nb
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

import land
import pack
from land import BEYOND, FLOOD, SAFE, SAIL, area, bend, blur, cells, curve, light, mix, near_line, noise, step

COARSE = 4      # metres between two points of the grid on which rain and rivers work


# ---- Rain and rivers, on a grid with a point for each 4 m ----

class Coarse:
    """The same world as World, with fewer points. noise(c.x, c.z, ...) and area(c.x, c.z, ...) work on it too."""

    def __init__(self, w):
        self.wide, self.high = w.wide, w.high
        self.shape = ((w.high + 2 * BEYOND) // COARSE, (w.wide + 2 * BEYOND) // COARSE)
        z, x = np.mgrid[0:self.shape[0], 0:self.shape[1]].astype(np.float32) * COARSE
        self.x, self.z = x - BEYOND + land.WEST, z - BEYOND + land.NORTH
        self.outside = np.maximum(np.maximum(land.WEST - self.x, self.x - land.WEST - w.wide), np.maximum(land.NORTH - self.z, self.z - land.NORTH - w.high))


def finer(w, field, soft=2.5):
    """A field of the coarse grid on the grid of w."""
    k = land.GRID / COARSE
    out = nd.affine_transform(np.asarray(field, np.float32), [k, k], output_shape=w.shape, order=1, mode="nearest")
    return blur(out, soft) if soft else out


@nb.njit(cache=True)
def _pour(height, sea):
    """Fills every hollow up to its lowest rim and says where the water of each place goes. order: the lowest first."""
    high, wide = height.shape
    full = np.full(height.size, np.float32(1e9))
    to = np.full(height.size, -1, np.int32)
    order = np.empty(height.size, np.int32)
    flat = height.ravel()
    heap = [(np.float32(0), np.int32(0))]
    heap.pop()
    for n in range(height.size):
        r, c = n // wide, n % wide
        if flat[n] <= sea or r == 0 or c == 0 or r == high - 1 or c == wide - 1:
            full[n] = flat[n]
            heappush(heap, (full[n], np.int32(n)))
    done, count = np.zeros(height.size, np.bool_), 0
    while heap:
        level, n = heappop(heap)
        if done[n]:
            continue
        done[n] = True
        order[count] = n
        count += 1
        r, c = n // wide, n % wide
        for dr in (-1, 0, 1):
            for dc in (-1, 0, 1):
                rr, cc = r + dr, c + dc
                if (dr == 0 and dc == 0) or rr < 0 or cc < 0 or rr >= high or cc >= wide:
                    continue
                m = rr * wide + cc
                new = max(flat[m], level + np.float32(0.002))
                if not done[m] and new < full[m]:
                    full[m] = new
                    heappush(heap, (new, np.int32(m)))
    # Down the steepest way, not the one the filling came from.
    for n in range(height.size):
        r, c = n // wide, n % wide
        if flat[n] <= sea or r == 0 or c == 0 or r == high - 1 or c == wide - 1:
            continue
        best = 0.0
        for dr in (-1, 0, 1):
            for dc in (-1, 0, 1):
                if dr == 0 and dc == 0:
                    continue
                m = (r + dr) * wide + c + dc
                fall = (full[n] - full[m]) / (1.41421 if dr and dc else 1.0)
                if fall > best:
                    best, to[n] = fall, m
    return full.reshape(height.shape), order, to


@nb.njit(cache=True)
def _run(order, to, rain):
    water = rain.copy()
    for k in range(len(order) - 1, -1, -1):
        if to[order[k]] >= 0:
            water[to[order[k]]] += water[order[k]]
    return water


@nb.njit(cache=True)
def _cut(height, order, to, water, soft, power, wide):
    """One step of a river that cuts into its bed, worked out from the mouth up, so that it stays calm with any step."""
    flat = height.ravel()
    for n in order:
        m = to[n]
        if m < 0:
            continue
        far = 1.41421 if (n % wide != m % wide and n // wide != m // wide) else 1.0
        f = soft.flat[n] * water[n] ** power / far
        if flat[m] < flat[n]:
            flat[n] = (flat[n] + f * flat[m]) / (1 + f)


def rain_on(height, sea=0.0, rain=1.0):
    """Where the water goes: how high it stands in hollows, the order from below, where each place drains, and square metres of land behind each place."""
    full, order, to = _pour(np.asarray(height, np.float32), sea)
    water = _run(order, to, (np.broadcast_to(np.asarray(rain, np.float64), height.shape) * COARSE * COARSE).ravel().copy())
    return full, order, to, water.reshape(height.shape)


def erode(height, times=40, strong=0.0016, soft=1.0, power=0.5, creep=0.08, fill=0.5, rise=0.0, sea=0.0, rain=1.0):
    """
    Lets it rain on a coarse height field: valleys branch and join, crests stay between them, and what comes down fills the hollows
    to level floors. soft: how easily each place is cut (a field: hard rock 0.3, sand 2). creep: how round the slopes get. fill: how
    much of each hollow is filled at the end. rise: metres that the land goes up in all, a field or a number, so that peaks stay high.
    """
    h = np.array(height, np.float32)
    soft = np.ascontiguousarray(np.broadcast_to(np.asarray(soft, np.float64), h.shape) * strong)
    for _ in range(times):
        _, order, to, water = rain_on(h, sea, rain)
        h = np.ascontiguousarray(h + np.asarray(rise, np.float32) / times * (h > sea))
        _cut(h, order, to, water.ravel(), soft, power, h.shape[1])
        h = h + creep * nd.laplace(h, mode="nearest") * (h > sea)
    full = rain_on(h, sea, rain)[0]
    return mix(h, full, fill).astype(np.float32)


def streams(c, height, least, sea=0.0, rain=1.0, soft=5.0, wander=0.0, seed=0):
    """The rivers of a coarse height field as soft lines from the source to the mouth: rows of x, z, water (square metres behind) and height."""
    full, order, to, water = rain_on(height, sea, rain)
    flat, wide = water.ravel(), height.shape[1]
    big = flat >= least
    fed = np.zeros(flat.size, bool)
    fed[to[big & (to >= 0)]] = True
    seen, out = np.zeros(flat.size, bool), []
    heads = np.nonzero(big & ~fed & (np.asarray(height).ravel() > sea))[0]
    reach = {}
    for n in heads:                     # the longest rivers first, so that brooks end in them and not the other way round
        reach[n], m = 0, n
        while to[m] >= 0:
            reach[n], m = reach[n] + 1, to[m]
    for n in sorted(heads, key=lambda q: -reach[q]):
        line, m = [], n
        while m >= 0:
            line.append((c.x.flat[m], c.z.flat[m], flat[m], full.flat[m]))
            if seen[m]:
                break
            seen[m], m = True, to[m]
        if len(line) < 6:
            continue
        p = np.array(line)
        ends = p[[0, -1], :2].copy()
        p[:, :2] = nd.gaussian_filter1d(p[:, :2], soft, axis=0, mode="nearest")
        if wander:
            u = np.arange(len(p), dtype=np.float32)[None] * COARSE
            side = np.gradient(p[:, :2], axis=0)
            side = side[:, ::-1] * [1, -1] / np.maximum(np.hypot(*side.T), 1e-6)[:, None]
            calm = np.clip(np.minimum(np.arange(len(p)), np.arange(len(p))[::-1]) / 12, 0, 1)
            p[:, :2] += side * (wander * calm * noise(u, u * 0 + 7.7 * (n % 97), 70, seed, 2)[0])[:, None]
        t = np.clip(np.arange(len(p)) / 5, 0, 1)[:, None]           # sources and mouths stay where they are
        p[:, :2] = mix(ends[0], p[:, :2], t) if len(p) > 12 else p[:, :2]
        p[:, :2] = mix(ends[1], p[:, :2], t[::-1])
        out.append(p)
    return out


def near_streams(w, lines, columns=(2, 3)):
    """For any number of lines: metres to the nearest one, and the values of its columns at the nearest place."""
    mask, fields = np.ones(w.shape, bool), [np.zeros(w.shape, np.float32) for _ in columns]
    for p in lines:
        p = np.asarray(p, float)
        far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p[:, :2], axis=0).T))])
        at = np.arange(0, far[-1], land.GRID * 0.7)
        q = [np.interp(at, far, p[:, k]) for k in range(p.shape[1])]
        row, column = np.rint((q[1] - land.NORTH + BEYOND) / land.GRID).astype(int), np.rint((q[0] - land.WEST + BEYOND) / land.GRID).astype(int)
        ok = (row >= 0) & (column >= 0) & (row < w.shape[0]) & (column < w.shape[1])
        mask[row[ok], column[ok]] = False
        for f, k in zip(fields, columns):
            f[row[ok], column[ok]] = q[k][ok]
    far, (row, column) = nd.distance_transform_edt(mask, return_indices=True)
    return (far * land.GRID).astype(np.float32), *[f[row, column] for f in fields]


def carve_streams(w, height, lines, wide=0.020, least=1.2, most=26.0, deep=0.9, bank=9.0, source=70.0, mouth=1.8, below=-1.4):
    """
    Lays rivers into the land. Half the width grows with the root of the water (wide), from nothing at the source to `most`; at the sea it
    opens `mouth` times. The bed always falls and lies `deep` metres under the land beside it, more for large rivers, down to `below` at the mouth.
    bank: how far the land leans down to the water. Returns the new height and metres inside the water (below 0 outside).
    """
    out = []
    for p in lines:
        p = np.asarray(p, float)
        far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p[:, :2], axis=0).T))])
        joins = p[-1, 3] > 0.5                      # it ends in another river, not in the sea
        young = np.clip(far / source, 0, 1) ** 0.7
        old = 0 if joins else np.clip(1 - (far[-1] - far) / 130, 0, 1) ** 2
        half = np.clip(wide * np.sqrt(p[:, 2]), least, most) * young * (1 + (mouth - 1) * old)
        bed = np.minimum.accumulate(nd.gaussian_filter1d(p[:, 3], 6, mode="nearest")) - deep * young * (0.7 + half / 9)
        bed = mix(bed, np.minimum(bed, below), old)
        out.append(np.column_stack([p[:, :2], half, bed]))
    far, half, bed = near_streams(w, out)
    half, bed = blur(half, 3), blur(bed, 3)
    far = far + (0.4 + 0.12 * half) * noise(w.x, w.z, 17, 733, 3)
    inside = half - far
    lean = bank * np.clip(half / 5, 0.35, 1.6)
    height = mix(height, np.minimum(height, bed + 0.15 * np.clip(far - half * 0.6, 0, 9)), step(-lean, np.minimum(1.0, half * 0.4), inside))
    return height.astype(np.float32), inside.astype(np.float32)


# ---- Bases ----

def homes(w, height, starts, seed):
    """
    Makes room for the bases. Each start is a dictionary with "land", "harbour", "sea" and
        ramps     lines from the base down to the land: [(x, z), ...], at least two of them; each is 40 m wide and ends on the ground that is there
        channel   the way of the ships from the harbour to deep water: [(x, z), ...], about 60 m wide, or (x, z, width) for one that is wider here and narrower there
        water     points around the harbour, or nothing for a round basin of about 37 m around "harbour": draw a cove, a bend of the river, a quay
        shape     points around the high ground, or nothing for an uneven shape of about `room` metres around "land"
        room, high, edge   default 86, 7.0 and 5: edge is how wide the slope at the rim is; 5 is a cliff, 16 and more a hillside
    Returns the new height and a dictionary of fields: base (metres inside the high ground), top (0 to 1), ramp (0 to 1), fall (0 up to 1 down a ramp), basin (0 to 1).
    """
    x, z = w.x, w.z
    out = {"base": np.full(w.shape, -999, np.float32), "top": np.zeros(w.shape, np.float32), "ramp": np.zeros(w.shape, np.float32), "fall": np.zeros(w.shape, np.float32), "basin": np.zeros(w.shape, np.float32)}
    height = np.array(height, np.float32)
    column, row = (lambda v: int((v - land.WEST + BEYOND) / land.GRID)), lambda v: int((v - land.NORTH + BEYOND) / land.GRID)
    for n, s in enumerate(starts):
        lines = [s["land"], s.get("harbour", s["land"]), *s.get("channel", []), *s.get("shape", []), *s.get("water", []), *[p for line in s["ramps"] for p in line]]
        xs, zs = [p[0] for p in lines], [p[1] for p in lines]
        part = (slice(max(0, row(min(zs) - 150)), row(max(zs) + 150)), slice(max(0, column(min(xs) - 150)), column(max(xs) + 150)))
        px, pz, h = x[part], z[part], height[part]
        k = seed + 131 * n
        wx = px + 9 * noise(px, pz, 80, k) + 4 * noise(px, pz, 28, k + 1) + 1.6 * noise(px, pz, 10, k + 2)
        wz = pz + 9 * noise(px, pz, 80, k + 3) + 4 * noise(px, pz, 28, k + 4) + 1.6 * noise(px, pz, 10, k + 5)
        cx, cz = s["land"]
        if "shape" in s:
            p = area(wx, wz, s["shape"])
        else:
            lean = k * 1.7
            u, v = (wx - cx) * math.cos(lean) + (wz - cz) * math.sin(lean), (wz - cz) * math.cos(lean) - (wx - cx) * math.sin(lean)
            p = s.get("room", 86) + 26 * noise(px, pz, 120, k + 6, 2) - np.hypot(u * 0.90, v * 1.10)
        edge, high = s.get("edge", 5), s.get("high", 7.0) + 0.30 * noise(px, pz, 130, k + 7)
        top = step(-edge, min(2.0, edge * 0.4), p + 1.5 * noise(px, pz, 9, k + 8, 3) * step(14, 2, np.abs(p)))
        h = mix(h, high, top)
        water = np.zeros(h.shape, np.float32)                       # an old site of a base may lie inland
        if "harbour" in s:
            basin = np.hypot(px - s["harbour"][0], pz - s["harbour"][1]) + 9 * noise(px, pz, 36, k + 9, 3)
            water = step(43, 31, basin)
        if "water" in s:
            water = step(-7, 5, area(px + 5 * noise(px, pz, 40, k + 13, 3), pz + 5 * noise(px, pz, 40, k + 14, 3), s["water"]))
        if "channel" in s and any(len(q) > 2 for q in s["channel"]):
            c = curve([(*s["harbour"][:2], 60), *[(*q[:2], q[2] if len(q) > 2 else 60) for q in s["channel"]]])
            far, at, _ = near_line(px + 7 * noise(px, pz, 60, k + 10, 2), pz + 7 * noise(px, pz, 60, k + 11, 2), c)
            half = land.along(c, at, 2) / 2
            water = np.maximum(water, step(half + 3, half - 9, far))
        elif "channel" in s:
            far = near_line(px + 7 * noise(px, pz, 60, k + 10, 2), pz + 7 * noise(px, pz, 60, k + 11, 2), curve([s["harbour"], *s["channel"]]))[0]
            water = np.maximum(water, step(33, 21, far))
        h = mix(h, np.minimum(h, -2.5 + 0.25 * noise(px, pz, 24, k + 12, 2)), water)
        ramps, fall, foot, before = np.zeros(h.shape, np.float32), np.zeros(h.shape, np.float32), np.zeros(h.shape, np.float32), blur(np.maximum(height[part], 0.3), 7)
        for m, line in enumerate(s["ramps"]):
            c = curve(line, 2)
            far, at, _ = near_line(px + 5 * noise(px, pz, 50, k + 20 + m, 2), pz + 5 * noise(px, pz, 50, k + 30 + m, 2), c)
            at = at / (len(c) - 1)
            r = step(38, 19, far) * step(1.0, 0.86, at)                 # soft shoulders, and at its foot it runs out into the land
            better = r > ramps
            ramps[better], fall[better], foot[better] = r[better], np.clip((at / 0.90 - 0.05) / 0.90, 0, 1)[better], before[better]
        ramps = ramps * (1 - water)
        h = mix(h, mix(high, foot, fall), ramps)
        height[part] = h
        for name, field in (("base", p), ("top", top * (1 - water)), ("ramp", ramps), ("basin", water)):
            out[name][part] = np.maximum(out[name][part], field)
        out["fall"][part] = np.where(ramps > 0, fall, out["fall"][part])
    return height.astype(np.float32), out


# ---- Pictures ----

@nb.njit(parallel=True, fastmath=True, cache=True)
def _shadow(h, dx, dz, down, most):
    """1 where something towards the sun stands in the light. One step goes one point far."""
    out = np.zeros(h.shape, np.float32)
    for r in nb.prange(h.shape[0]):
        for c in range(h.shape[1]):
            for k in range(1, most):
                rr, cc = int(r + dz * k), int(c + dx * k)
                if rr < 0 or cc < 0 or rr >= h.shape[0] or cc >= h.shape[1]:
                    break
                over = h[rr, cc] - h[r, c] - down * k
                if over > 0:
                    out[r, c] = min(1.0, over * 1.5)
                    break
    return out


# How plants look from above in the pictures: metres across at size 1, metres high, colour. Everything else is drawn as a block: wide, deep, high, colour.
CROWNS = {"palm": (3.4, 8, "5b6b34"), "pine": (2.6, 9, "26382a"), "pine-scorched": (1.6, 8, "4b4038"), "jungle": (4.8, 9, "3c5226"), "mangrove": (3.6, 4, "4a5a30"), "shrub": (4.0, 2, "5d6638"), "reeds": (1.3, 2, "6c7038"),
          "boulder": (2.6, 2.4, "77706a"), "rocks": (4.0, 3.0, "77706a"), "stone": (1.2, 0.6, "8a8172"), "hedge": (2.4, 2, "35452a"), "coral": (2.0, 1, "b08a70")}
BLOCKS = {"house-a": (10, 10, 6, "b59b74"), "house-b": (14, 10, 6, "ad8c78"), "house-c": (12, 12, 7, "c4b9a4"), "apartments": (16, 12, 14, "b8a88c"), "clock-tower": (12, 12, 22, "a89878"), "water-tower": (8, 8, 14, "8a8a86"), "dovecote": (6, 6, 8, "b89868"),
          "norman-a": (8, 8, 8, "4d5058"), "norman-b": (12, 8, 8, "4d5058"), "farmhouse": (16, 8, 7, "8a7448"), "windmill": (8, 8, 13, "8c8478"), "keep": (40, 24, 26, "6b675f"), "tower": (10, 10, 8, "85807a"), "rampart": (8, 4, 8, "85807a"), "gatehouse": (16, 6, 11, "7a766e"),
          "fishing-hut": (7, 6, 5, "7c4038"), "lighthouse": (7, 7, 20, "d8d2c8"), "trawler": (12, 4, 4, "6a5444"), "felucca": (9, 3, 8, "cbb893"), "shipwreck": (30, 8, 6, "6a4a38"), "tank-wreck": (7, 4, 3, "5a4a3c"), "pier": (18, 4, 2, "7a6a54")}


def _stamp(pic, tall, things):
    """Puts plants and houses into the colour from above and into the height, so that they throw shadows."""
    g = land.GRID
    try:
        import forts
        blocks = {**BLOCKS, **getattr(forts, "BLOCKS", {})}         # its own pieces: name -> wide, deep, high, colour
    except ImportError:
        blocks = BLOCKS
    ground = tall.copy()
    for name, x, z, size, turn, _ in things:
        if name in CROWNS:
            across, high, tone = CROWNS[name]
            wide = deep = across * size
        elif name in blocks:
            wide, deep, high, tone = blocks[name]
            wide, deep = wide * size, deep * size
        else:
            wide, deep, high, tone = 4 * size, 4 * size, 3, "8a8078"
        reach = int((math.hypot(wide, deep) / 2 if name not in CROWNS else wide / 2) / g) + 1
        x, z = x - land.WEST, z - land.NORTH
        row, column = int((z + BEYOND) / g), int((x + BEYOND) / g)
        if row < reach or column < reach or row >= pic.shape[0] - reach or column >= pic.shape[1] - reach:
            continue
        part = (slice(row - reach, row + reach + 1), slice(column - reach, column + reach + 1))
        dz, dx = np.mgrid[-reach:reach + 1, -reach:reach + 1] * g + 0.0
        dx, dz = dx + column * g - BEYOND - x, dz + row * g - BEYOND - z
        c = land.colour(tone)
        if name in CROWNS:
            far = np.hypot(dx, dz) / (wide / 2)
            inside = far < 1 if reach > 1 or wide > g * 1.5 else (dx == dx.flat[dx.size // 2]) & (dz == dz.flat[dz.size // 2])
            round_ = np.sqrt(np.clip(1 - far ** 2, 0, 1))
            tone_ = c * (0.75 + 0.4 * round_ - 0.10 * (dx + dz) / wide)[..., None]
            up = ground[row, column] + high * size * (0.5 + 0.5 * round_)
        else:
            u, v = dx * math.cos(turn) - dz * math.sin(turn), dx * math.sin(turn) + dz * math.cos(turn)
            inside = (np.abs(u) <= wide / 2) & (np.abs(v) <= deep / 2)
            tone_ = np.broadcast_to(c, (*u.shape, 3)) * np.where(v < 0, 1.12, 0.9)[..., None]
            up = np.full(u.shape, ground[row, column] + high * size)
        pic[part] = np.where(inside[..., None], tone_, pic[part])
        tall[part] = np.where(inside, np.maximum(tall[part], up), tall[part])
    return pic, tall


def from_above(w, height, colour, things, level, ice=None, sun=(-0.62, 0.50)):
    """The world from high above at a height of the sea, as an array of bytes. The sun stands in the north-west."""
    pic, tall = _stamp(np.array(colour, np.float32), np.array(height, np.float32), things)
    long = math.hypot(*sun)
    dark = _shadow(tall, sun[0] / long, -sun[1] / long, 0.78 * land.GRID, int(44 / land.GRID))
    shade = np.clip(1 - 0.22 * (blur(height, 5) - height), 0.6, 1.1)
    lit = light(height, sun=(sun[0], 0.62, -sun[1]), strong=1.3) * shade * (1 - 0.5 * dark)
    d = level - height
    depths = [0, .4, 1.3, 3, 8]
    tint = [np.interp(d, depths, c) for c in ([.17, .10, .03, .012, .005], [.22, .19, .11, .06, .03], [.20, .19, .14, .09, .07])]
    water = np.stack(tint, -1).astype(np.float32)
    cover = (np.interp(d, [0, .05, .8, 2], [0, .30, .8, 1]) * (tall < level))[..., None]
    out = mix(pic * lit[..., None], water, cover)
    if ice is not None and level < 0.5:
        frost = np.array([.52, .64, .72]) * np.clip(0.92 + 0.08 * noise(w.x, w.z, 9, 5, 3), 0, 1.2)[..., None]
        out = mix(out, frost, ((height < 0) * ice)[..., None])
    return (np.clip(out * 1.3, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)


def mark(picture, plan, corner=(-BEYOND, -BEYOND), scale=1.0):
    """The plan drawn over a picture: starts with numbers, vents (own ones with the number), salvage, gates and weak sides."""
    im = Image.fromarray(picture)
    d = ImageDraw.Draw(im)
    at = lambda p: ((p[0] - corner[0]) * scale, (p[1] - corner[1]) * scale)
    def dot(p, r, fill, text=""):
        x, y = at(p)
        d.ellipse([x - r, y - r, x + r, y + r], fill=fill, outline="black")
        if text:
            d.text((x - 3 * len(text), y - 6), text, fill="white", stroke_width=2, stroke_fill="black")
    for v in plan.get("vents", []):
        for p in v["places"]:
            dot(p, 6, "orange" if v.get("start") is None else "gold", "" if v.get("start") is None else str(v["start"] + 1))
    for s in plan.get("salvage", []):
        for p in s["places"]:
            dot(p, 4, "saddlebrown")
    for n, s in enumerate(plan["starts"]):
        d.line([at(s["land"]), at(s["harbour"]), at(s["sea"])], fill="white", width=2)
        dot(s["harbour"], 6, "deepskyblue"), dot(s["front"], 4, "red"), dot(s["land"], 12, "blue", str(n + 1))
    for f in plan.get("forts", []):
        x, y = at(f["middle"])
        r = f["reach"] * scale
        d.ellipse([x - r, y - r, x + r, y + r], outline="red" if f["great"] else "magenta", width=3)
        d.text((x - r, y - r - 12), f["name"], fill="white", stroke_width=2, stroke_fill="black")
        for g in f["gates"]:
            dot(g, 5, "lime")
        if f.get("weak"):
            dot(f["weak"]["place"], 5, "red")
    box = [*at((0, 0)), *at(plan["size"])]
    d.rectangle(box, outline="white", width=2)
    return im


# ---- The plan as the game reads it ----

def guard_fronts(plan, height, kind, least=46, enough=58):
    """
    Moves the front of each start to where a turret sees every way of tanks into the base as well as it can: see GUARD in check_big.py.
    Call it at the end of plan(), when vents and salvage have their places. least: metres from the command. A start that is guarded well enough keeps its front.
    """
    from check_big import GUARD, TANK, TURRET, Land
    land_, starts = Land(height, kind, plan), plan["starts"]
    vents = [p for v in plan["vents"] for p in v["places"]]
    for n, s in enumerate(starts):
        ways, home = [], land_.cell(s["land"])
        jobs = [(phase, t["land"]) for phase in range(4) if not land_.closed(TANK, phase).flat[home] for other, t in enumerate(starts) if other != n]
        for phase in range(4):
            land_.cost(TANK, phase)
        with ThreadPoolExecutor(4) as pool:                     # the loops do not hold Python up
            for way in pool.map(lambda j: np.array(land_.trail(TANK, j[0], j[1], home)), jobs):
                if len(way) > 1:
                    x, z = way % land_.wide * 2 + 1.0, way // land_.wide * 2 + 1.0
                    out = np.hypot(x - s["land"][0], z - s["land"][1]) > 45
                    ways.append((x[out], z[out]))
        def misses(px, pz):
            return max((float(np.hypot(x - px, z - pz).min()) for x, z in ways if len(x)), default=0)
        now, best = misses(*s["front"][:2]), None
        if now <= enough:
            continue
        for dx in range(-92, 93, 3):
            for dz in range(-92, 93, 3):
                far, x, z = math.hypot(dx, dz), s["land"][0] + dx, s["land"][1] + dz
                if not least <= far <= 92 or not (0 < x < land_.wide * 2 and 0 < z < land_.high * 2) or height[int(z) // 2, int(x) // 2] < 3.2:
                    continue
                if min(math.dist((x, z), p[:2]) for p in vents) < 34 or math.dist((x, z), s["harbour"][:2]) < 40:
                    continue
                cost = misses(x, z) - 0.3 * min(far, 64)                 # further out is better: the troops wait there
                if (best is None or cost < best[0]) and land_.site(TURRET, land_.cell((x, z))) == "Fine":
                    best = cost, (float(x), float(z))
        if best and misses(*best[1]) < now:
            s["front"] = best[1]
        print(f"front {n + 1}: the ways into the base passed it at {now:.0f} m, now at {misses(*s['front'][:2]):.0f} m")


def benches(w, height, places, top=1.1, seed=77):
    """Flat banks at the edge of deep water that only the Flood covers, as rivers and screes leave them: x, z, radius. Ships come beside them, tanks drive down to them."""
    x, z = w.x + 7 * noise(w.x, w.z, 34, seed, 3), w.z + 7 * noise(w.x, w.z, 34, seed + 1, 3)
    for px, pz, radius in places:
        far = np.hypot(x - px, z - pz)
        height = mix(height, top + 0.12 * noise(w.x, w.z, 12, seed + 2, 3), step(radius + 13, radius, far)).astype(np.float32)
    return height


def fair_flats(plan, height, kind, apart=0.035, wish={}, room=9):
    """
    Finds places for the own vents on the flats that tanks of every start reach equally soon, also when the sea rises, and ships at Flood at times as equal as the land allows.
    In a race for vents these are the only own ones. Call it in plan(), after everything else has its place.
    wish: for the number of a start the place that its vent has to be near, when the others would lie on the road of a neighbour.
    room: cells of open ground on each side of the square around a vent. 11 is what the checker asks for: an extractor and 6 m around it.
    apart: how far from the common time the tanks of one start may be, as a part of it.
    """
    from check_big import SHIP, TANK, Land
    land_, starts, count = Land(height, kind, plan), plan["starts"], len(plan["starts"])
    shape = height.shape
    way = lambda mover, phase, key: np.stack([np.asarray(land_.drive(mover, phase, s[key])).reshape(shape) for s in starts])
    ebb, rising, ship = way(TANK, 0, "land"), way(TANK, 1, "land"), way(SHIP, 2, "sea")
    even = nd.binary_erosion(land_.level & ~land_.barred[TANK] & (land_.tall == 0) & ~land_.ramp & ~land_.quick & ~land_.deck & ~land_.ice, np.ones((room, room)))
    even &= (height > 0.45) & (height < 1.6) & (nd.maximum_filter(height, 9) < 1.85) & ~nd.binary_dilation(land_.ramp, np.ones((13, 13)))
    cz, cx = np.mgrid[0:shape[0], 0:shape[1]] * 2 + 1.0
    own = [v for v in plan["vents"] if v["ground"] == "flats" and v["start"] is not None]
    others = [p for v in plan["vents"] if not any(v is o for o in own) for p in v["places"]] + [p for q in plan["salvage"] for p in q["places"]]
    free = even.copy()
    for p in others:
        free &= np.hypot(cx - p[0], cz - p[1]) > 36
    for s in starts:
        free &= (np.hypot(cx - s["front"][0], cz - s["front"][1]) > 34) & (np.hypot(cx - s["harbour"][0], cz - s["harbour"][1]) > 50)
    spots = []
    for n in range(count):
        near_ = np.hypot(cx - wish[n][0], cz - wish[n][1]) < 45 if n in wish else True
        first = near_ & (ebb[n] <= 0.88 * np.min(np.delete(ebb, n, 0), 0))
        spots.append(np.nonzero(free & first & (ebb[n] > 24) & (ebb[n] < 64) & (rising[n] < 1.04 * ebb[n] + 0.5) & (ship[n] < 400)))
        if not len(spots[-1][0]):
            print(f"flats: no place for start {n + 1} that tanks and ships reach")
            return
    best = []
    for t in np.arange(25, 62, 0.5):
        near = [np.abs(ebb[n][z, x] / t - 1) < apart for n, (z, x) in enumerate(spots)]
        if not all(q.any() for q in near):
            continue
        for u in 14 * 1.07 ** np.arange(0, 38):                         # tanks need equally long, and ships as nearly as the land allows
            picks, times = [], []
            for n, (z, x) in enumerate(spots):
                k = int(np.where(near[n], np.abs(np.log(ship[n][z, x] / u)), 99).argmin())
                times.append(float(ship[n][z[k], x[k]]))
                picks.append((float(x[k] * 2 + 1), float(z[k] * 2 + 1)))
            best.append((max(times) / min(times), t, times, picks))
    if not best:
        print("flats: no time for tanks that all starts have in common", [(round(float(ebb[n][q].min())), round(float(ebb[n][q].max()))) for n, q in enumerate(spots)])
        return
    best.sort(key=lambda b: b[0])
    choices = [best[0]]
    more = [b for b in best if b[0] < best[0][0] * 1.15 and min(math.dist(p, q) for p, q in zip(b[3], best[0][3])) > 24]
    if len(own[0]["places"]) > 1 and more:
        choices.append(more[0])
    for _, t, times, _ in choices:
        print(f"flats: {t:.0f} s for tanks, {' '.join(f'{u:.0f}' for u in times)} s for ships")
    for v in own:
        v["places"] = [c[3][v["start"]] for c in choices]


def fairer(plan, wish):
    """
    Moves single vents and fields of salvage of a finished plan. All places in metres from the north-west corner. A start place that is
    pressed by both of its neighbours needs more around it than one in a corner, and only matches tell who that is ("starts" of the match tool).

        "vents": {name: place, or (new name, place)}     only vents that belong to nobody
        "moved": [(old place, new place), ...]           fields of salvage, also those of a start
        "salvage": [place, ...]                          new ones that belong to nobody
    """
    free = {v["name"]: v for v in plan["vents"] if v.get("start") is None}       # by the old names, because two vents may swap theirs
    for name, to in wish.get("vents", {}).items():
        vent = free[name]
        vent["name"], place = to if isinstance(to[0], str) else (name, to)
        vent["places"] = [tuple(place)]
    for old, new in wish.get("moved", ()):
        field, n = next((f, n) for f in plan["salvage"] for n, p in enumerate(f["places"]) if math.dist(p[:2], old) < 3)
        field["places"][n] = tuple(new)
    plan["salvage"] += [{"start": None, "places": [tuple(p)]} for p in wish.get("salvage", ())]


def for_the_game(plan):
    """
    The plan in the form of docs/maps.md, chapter "The map file": places in mm in the middle of a cell, starts in order around the map,
    and vents and salvage in groups that hold one thing for each start. What belongs to nobody is a group by itself.
    """
    spot = lambda p: [int(v // 2) * 2000 + 1000 for v in p[:2]]
    exact = lambda p: [int(round(v * 1000)) for v in p[:2]]
    starts = plan["starts"]
    mx, mz = np.mean([s["land"] for s in starts], axis=0)
    order = sorted(range(len(starts)), key=lambda n: math.atan2(starts[n]["land"][1] - mz, starts[n]["land"][0] - mx))      # clockwise from the west
    if "first" in plan:                                     # or from the start with that number in the plan: the first two are used for a duel
        order = order[order.index(plan["first"]):] + order[:order.index(plan["first"])]
    def groups(things, kind_of):
        out = []
        for kind in dict.fromkeys(kind_of(t) for t in things if t.get("start") is not None):
            own = [[t for t in things if t.get("start") == n and kind_of(t) == kind] for n in order]
            assert len({len(o) for o in own}) == 1, f"the starts have different numbers of {kind or 'salvage'}: {[len(o) for o in own]}, in the order {[n + 1 for n in order]}"
            for row in zip(*own):
                choices = len(row[0]["places"])
                assert all(len(t["places"]) == choices for t in row), f"{kind or 'salvage'}: the starts have different numbers of choices, {[len(t['places']) for t in row]}"
                out.append(([t.get("name") for t in row], [[spot(t["places"][c]) for t in row] for c in range(choices)]))
        return out + [([t.get("name")], [[spot(p)] for p in t["places"]]) for t in things if t.get("start") is None]
    vents = groups(plan["vents"], lambda v: v["ground"])
    salvage = groups(plan["salvage"], lambda v: "")
    own = lambda things: sum(t.get("start") is not None for t in things) / len(starts)
    assert own(plan["vents"]) >= 4 and own(plan["salvage"]) >= 2, "each start needs four vents and two fields of salvage of its own"
    assert len(plan["vents"]) <= 48, f"{len(plan['vents'])} vents, and a map can have 48"
    out = {"title": plan["title"], "about": plan["about"], "practice": False, "mirror": False}
    if plan.get("wet"):
        out["wet"] = True
    out["starts"] = [{**{k: spot(starts[n][k]) for k in ("land", "sea", "harbour", "front")}, "landReach": int(starts[n]["landReach"]), "seaReach": int(starts[n]["seaReach"])} for n in order]
    out["vents"] = [{"names": names, "places": places} for names, places in vents]
    out["salvage"] = [places for _, places in salvage]
    if plan.get("forts"):
        out["forts"] = [{"name": f["name"], "place": spot(f["middle"]), "reach": int(round(f["reach"] / 2)), "great": bool(f["great"]), "gates": [spot(g) for g in f["gates"] + [b for b in f.get("breaches", []) if not f.get("weak") or math.dist(b[:2], f["weak"]["place"][:2]) > 3]],
                         **({"weak": [{"place": spot(f["weak"]["place"]), "phase": f["weak"]["opens"]}]} if f.get("weak") else {})} for f in plan["forts"]]
    if plan.get("bridges"):
        out["bridges"] = [{"name": b["name"], "from": exact(b["from"]), "to": exact(b["to"]), "wide": int(round(b["wide"] * 1000)), "deck": int(round(b["deck"] * 1000)), **{k: True for k in ("high", "solid", "crane") if b.get(k)}, **({"stand": spot(b["stand"])} if "stand" in b else {})} for b in plan["bridges"]]
    out["lands"] = [list(row) for row in plan["lands"]]
    return out


# ---- All together ----

def main(m):
    start, folder = time.time(), Path(sys.argv[1])
    full, install = "full" in sys.argv, "install" in sys.argv
    folder.mkdir(parents=True, exist_ok=True)
    land.GRID = g = 1 if full else 2
    land.WEST, land.NORTH = getattr(m, "CORNER", (0, 0))
    store = folder / f"{m.NAME}-{g}.pickle"
    say = lambda what: print(f"{time.time() - start:5.0f} s  {what}", flush=True)
    w, r = pickle.loads(store.read_bytes()) if "again" in sys.argv else m.build()
    if "again" not in sys.argv:
        store.write_bytes(pickle.dumps((w, r), protocol=5))
    h = r["height"]
    edge = BEYOND // g
    inside = h[edge:-edge, edge:-edge]
    say(f"land: dry at Ebb {np.mean(inside > 0):.0%}, dry at Flood {np.mean(inside > FLOOD):.0%}, safe for tanks {np.mean(inside > SAFE):.0%}, deep {np.mean(inside < SAIL):.0%}, highest {inside.max():.0f} m")
    colour, more = m.paint(w, r)
    rules, kind = m.ground(w, r)
    plan = m.plan(w, r, rules, kind)
    fairer(plan, getattr(m, "FAIRER", {}))
    plan["size"], plan["players"] = [w.wide, w.high], len(plan["starts"])
    ice = m.ice(w, r) if hasattr(m, "ice") else None
    things = m.things(w, r)
    say(f"painted, {len(things)} things")
    np.savez_compressed(folder / f"{m.NAME}.rules.npz", height=rules.astype(np.float32), kind=kind.astype(np.uint8), **({} if ice is None else {"ice": cells(ice, w) > 0.5}))
    (folder / f"{m.NAME}.plan.json").write_text(json.dumps(plan, indent=1, ensure_ascii=False, default=float))
    views = [tuple(float(v) for v in a[5:].split(",")) for a in sys.argv if a.startswith("look=")]
    for level in (0, 1.5, 3):
        picture = from_above(w, h, colour, things, level, ice)
        small = Image.fromarray(picture).resize((picture.shape[1] * g // 2, picture.shape[0] * g // 2), Image.LANCZOS)
        small.save(folder / f"{m.NAME}-{level}.png")
        if level == 0:
            mark(np.asarray(small), plan, scale=0.5).save(folder / f"{m.NAME}-plan.png")
            chart = small.crop((BEYOND // 2, BEYOND // 2, small.width - BEYOND // 2, small.height - BEYOND // 2))
            chart.resize((256, 256 * chart.height // chart.width), Image.LANCZOS).save(folder / f"{m.NAME}-minimap.png")
        for x, z, reach in views if level != 1.5 else []:
            a, b, k = int((x - land.WEST + BEYOND) / g), int((z - land.NORTH + BEYOND) / g), int(reach / g)
            Image.fromarray(picture[max(0, b - k):b + k, max(0, a - k):a + k]).resize((1400, 1400), Image.LANCZOS).save(folder / f"{m.NAME}-{x:.0f}-{z:.0f}-{level}.png")
    say("pictures")
    if full:
        # Files in the form of the game. They stay in FOLDER/files until they are installed.
        if not install:
            pack.ROOT = folder / "files"
            for part in ("data/maps", "game/maps"):
                (pack.ROOT / part).mkdir(parents=True, exist_ok=True)
        pack.write_plan(m.NAME, for_the_game(plan))
        pack.write_land(m.NAME, rules, kind)
        lit = colour * (light(h, strong=1.3) * 1.25)[..., None]
        pack.write_card(m.NAME, rules, np.stack([cells(lit[..., c], w) for c in range(3)], -1), None if ice is None else cells(ice, w))
        say(pack.write_view(m.NAME, h, colour, m.stuff(w, r, more), [(name, x - land.WEST, z - land.NORTH, *more_) for name, x, z, *more_ in things], getattr(m, "LOOK", {}), ice)[1])
