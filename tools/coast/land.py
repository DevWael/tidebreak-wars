#!/usr/bin/env python3
"""Makes the coast of the conquest: game/maps/conquest.view, from data/conquest/coast.json.

    pip install numpy pillow scipy
    python3 tools/coast/land.py [--look FOLDER]
    tools/maps/tight.sh

The shapes in the file say where the land of each region is. Noise bends their shores, rivers carve them (erode.c), and each
kind of land gets its own ground: snow and bare rock, heath, fields, a delta, desert with canyons, coral isles. The land is
invented; it is no real place. The file holds parts one after the other, each with its length in front:
  1 heights and the region of each point, in the form of a data/maps/NAME.land (docs/maps.md), 2 the colours of the ground,
  3 lamps (red), ice (green), distance to the border of the region (blue), 4 what stands there, as JSON.
"""
import ctypes
import io
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter, zoom
from scipy.sparse import csr_matrix

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/maps"))
import pack  # noqa: E402
COAST = json.loads((ROOT / "data/conquest/coast.json").read_text())
WIDE, HIGH, S = COAST["wide"], COAST["high"], 3          # S: points of the colours for each metre
H = 2                                                    # and of the heights
PAD = 16
KINDS = ["snow", "heath", "fields", "delta", "desert", "isles"]
LOW, SPAN = -20.0, 100.0                                 # the heights in the file: LOW + SPAN * value / 65535
METHOD = 2 if "--look" in sys.argv else 6                # a quick file while one looks, a small one to keep
dice = np.random.default_rng(1961)


def spline(points, size, cells, start):
    """Weights that lay a soft curve through a row of numbers: four of them for each point."""
    at = np.arange(points, dtype=np.float32) / size + start + 1
    whole = np.floor(at).astype(int)
    t = at - whole
    weights = np.stack([(1 - t) ** 3, 3 * t ** 3 - 6 * t ** 2 + 4, -3 * t ** 3 + 3 * t ** 2 + 3 * t + 1, t ** 3], 1) / 6
    return csr_matrix((weights.ravel(), (np.repeat(np.arange(points), 4), np.clip(whole[:, None] + np.arange(-1, 3), 0, cells - 1).ravel())), (points, cells))


def noise(shape, size, octaves=5, fall=0.5, ridged=False):
    """Soft noise about 0, or sharp crests from 0 to 1. size: how wide its largest hills are, in points."""
    total, sum_, power = np.zeros(shape, np.float32), 0, 1.0
    for _ in range(octaves):
        cells = (int(shape[0] / size) + 5, int(shape[1] / size) + 5)
        grid = dice.normal(size=cells).astype(np.float32)
        # Across the rows first, then down the columns: a hundred times quicker than point by point.
        part = (spline(shape[0], size, cells[0], dice.random()) @ (spline(shape[1], size, cells[1], dice.random()) @ grid.T).T).astype(np.float32) * 1.7
        total += power * (1 - np.abs(part) if ridged else part)
        sum_ += power
        power, size = power * fall, max(size / 2.03, 1.5)
    return total / sum_


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (b - a) * (t[..., None] if np.ndim(t) == 2 and np.ndim(a if np.ndim(a) > np.ndim(b) else b) == 3 or np.ndim(t) == 2 and np.shape(a) == (3,) else t)


def paint(*rgb):
    return (np.array(rgb, np.float32) / 255) ** 2.2


def shapes(x, y):
    """How far each point is from the land of each region: below 0 inside."""
    far = []
    for region in COAST["regions"]:
        best = np.full(x.shape, 1e3, np.float32)
        for ax, ay, ar, bx, by, br in region["shape"]:
            t = np.clip(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / max((bx - ax) ** 2 + (by - ay) ** 2, 1), 0, 1)
            d = np.hypot(x - ax - t * (bx - ax), y - ay - t * (by - ay)) - (ar + t * (br - ar))
            k = 9.0
            h = np.clip(0.5 + 0.5 * (best - d) / k, 0, 1)
            best = best + (d - best) * h - k * h * (1 - h)
        far.append(best)
    return np.stack(far)


def erode(h, up, hard, rounds, step, slip):
    with tempfile.TemporaryDirectory() as folder:
        library = f"{folder}/erode.so"
        subprocess.run(["gcc", "-O3", "-shared", "-fPIC", "-o", library, str(Path(__file__).with_name("erode.c")), "-lm"], check=True)
        call = ctypes.CDLL(library).erode
    f = np.ctypeslib.ndpointer(np.float32, flags="C")
    call.argtypes = [ctypes.c_int, ctypes.c_int, f, f, f, f, ctypes.c_int, ctypes.c_float, ctypes.c_float, ctypes.c_float]
    h, area = np.ascontiguousarray(h, np.float32), np.zeros(h.shape, np.float32)
    call(h.shape[1], h.shape[0], h, np.ascontiguousarray(up, np.float32), np.ascontiguousarray(hard, np.float32), area, rounds, step, 0.0, slip)
    return h, area


def make():
    # Some land more on every side, which is cut away at the end: at a border all water runs off.
    y, x = np.mgrid[-PAD * H:(HIGH + PAD) * H, -PAD * H:(WIDE + PAD) * H].astype(np.float32) / H
    size = x.shape
    # The shores wander: large bays first, then small coves.
    bx = x + 15 * noise(size, 62 * H, 3) + 7 * noise(size, 17 * H, 4)
    by = y + 15 * noise(size, 62 * H, 3) + 7 * noise(size, 17 * H, 4)
    far = shapes(bx, by)
    region = np.argmin(far, 0)
    k = 4.0
    land = -k * np.log(np.exp(-np.clip(far, -60, 160) / k).sum(0) + 1e-30)  # all together, melted into each other
    kind_of = np.array([KINDS.index(r["land"]) for r in COAST["regions"]])
    # What kind of land each point has, with soft borders.
    share = np.stack([gaussian_filter((kind_of[region] == n).astype(np.float32), 6 * H) for n in range(6)])
    share /= share.sum(0)
    snow, heath, fields, delta, desert, isles = share

    inland = np.clip(-land, 0, None)
    # ---- How the ground rises, and the rivers cut it ----
    crests = np.clip(noise(size, 46 * H, 5, 0.55, True), 0, 1)
    hills = noise(size, 34 * H, 5)
    mountains = smooth(0.50, 0.92, crests + 0.10 * hills)
    towns = np.ones(size, np.float32)
    for r in COAST["regions"]:
        tx, ty = r["town"]
        towns *= 1 - 0.94 * np.exp(-((x - tx) ** 2 + (y - ty) ** 2) / (2 * 15.0 ** 2))
    up = (snow * (0.35 + 2.6 * mountains) + heath * (0.30 + 1.35 * mountains) + fields * (0.10 + 0.22 * mountains) + delta * (0.05 + 0.06 * mountains) + desert * (0.22 + 1.7 * smooth(0.35, 0.8, crests)) + isles * (0.22 + 1.1 * smooth(0.3, 0.8, crests)))
    up *= smooth(0, 15, inland) * (0.10 + 0.90 * towns)
    start = np.where(land < 0, 0.4 + 0.06 * inland + 0.5 * np.abs(hills), -1)
    hard = 0.030 * (1 + 0.5 * noise(size, 12 * H, 3))
    # The large valleys on a coarse net, which is four times as quick, and the small ones on the fine one.
    rough, _ = erode(start[::2, ::2], up[::2, ::2], hard[::2, ::2] * 1.4, 34, 1.0, 1.9)
    rough = zoom(rough, 2, order=1, grid_mode=True, mode="nearest")
    height, area = erode(np.where(land < 0, np.maximum(rough, start), -1), up, hard, 12, 1.0, 0.95)
    top = snow * 27 + heath * 12 + fields * 5 + delta * 3 + desert * 19 + isles * 9
    scale = top / np.maximum(1e-3, gaussian_filter(np.where(land < 0, height, 0), 26 * H) * 2.3 + 1.5)
    height = np.where(land < 0, height * np.clip(gaussian_filter(scale, 14 * H), 0.05, 6), height)
    height = np.where(land < 0, 46 * np.tanh(height / 46), height)

    # Desert tableland: steps, as wind and water leave them.
    step = 6.5
    wobble = height + 1.1 * hills
    stairs = (np.floor(wobble / step) + smooth(0.62, 0.94, wobble / step % 1)) * step
    height = np.where(land < 0, height + desert * 0.80 * (np.clip(stairs, 0, None) - height) * smooth(2, 7, height), height)
    # Dunes, where the desert is low.
    dune = np.abs(((x * 0.5 + y * 0.86) / 9 + 1.5 * noise(size, 40 * H, 3)) % 1 - 0.32)
    height += np.where(land < -4, desert * smooth(9, 3, height) * 1.5 * (0.7 - dune) * smooth(0, 1, noise(size, 60 * H, 2) + 0.4), 0)
    # Cliffs in the west: the shore stands up at once. Everywhere else it is a beach.
    cliff = heath * smooth(-0.25, 0.35, noise(size, 48 * H, 2)) + 0.6 * snow * smooth(0, 0.5, noise(size, 40 * H, 2))
    height += np.where(land < 0, cliff * 5.0 * smooth(0.5, 3.4, inland) * (0.35 + 0.65 * towns), 0)

    # ---- The sea ground: flats that fall dry, a shelf, and the deep ----
    out = np.clip(land, 0, None)
    flat = heath * 0.75 + fields * 0.8 + delta * 1.0 + desert * 0.35 + isles * 0.8 + snow * 0.05
    flat = flat * (0.55 + 0.45 * smooth(-0.5, 0.5, noise(size, 40 * H, 3)))
    wide = 2 + 17 * flat
    ground = -1.5 * smooth(0, 1, out / wide) - 6.5 * smooth(0.9, 2.6, out / (wide + 6)) - 7 * smooth(28, 80, out) + 0.35 * noise(size, 9 * H, 4) * smooth(1, 6, out)
    # Channels wind through the flats.
    creek = np.abs(noise(size, 22 * H, 4))
    ground -= 1.6 * flat * smooth(0.09, 0.0, creek) * smooth(0.5, 5, out)
    # Reefs around the isles.
    reef = isles * smooth(0.25, 0.7, noise(size, 15 * H, 4) + 0.55 * smooth(30, 8, out))
    ground = np.maximum(ground, -9 + 8.1 * reef)
    shore = 0.25 * noise(size, 6 * H, 3)
    height = np.where(land < 0, height + shore * smooth(3, 0, inland), ground)
    height = np.where(land < 0, np.maximum(height, 0.15 + 0.5 * smooth(0, 3, inland)), height)

    # Rivers show as water: their beds lie a little below the ground beside them.
    river = np.where(land < 0, smooth(3.05, 3.85, np.log10(area + 1)) * smooth(0, 3, inland + 3), 0).astype(np.float32)
    river = np.maximum(river, gaussian_filter(river, 0.6))
    arms = delta * smooth(0.055, 0.02, np.abs(noise(size, 40 * H, 3))) * (land < 0) * (1 - (1 - towns) * 0.9)
    river = np.maximum(river, arms * 0.95)
    height = gaussian_filter(height, 0.55)
    cut = lambda a: np.ascontiguousarray(a[..., PAD * H:-PAD * H, PAD * H:-PAD * H])
    return {name: cut(a) for name, a in dict(land=land, region=region, share=share, height=height, river=river, area=area, inland=inland, out=out, towns=towns, reef=reef).items()}


def roads(m):
    """Lines between towns that lie on one land: they wander around what is high."""
    from heapq import heappop, heappush
    c = 6  # one step of the search, in points
    h, land, river = m["height"][::c, ::c], m["land"][::c, ::c], m["river"][::c, ::c]
    lines, done = [], set()
    where = {r["id"]: r for r in COAST["regions"]}
    for r in COAST["regions"]:
        for other in r["beside"]:
            if (other, r["id"]) in done:
                continue
            done.add((r["id"], other))
            a, b = [tuple(int(v * H / c) for v in where[n]["town"][::-1]) for n in (r["id"], other)]
            best, came, heap = {a: 0}, {}, [(0, a)]
            while heap:
                d, at = heappop(heap)
                if at == b:
                    break
                if d > best[at] or d > 420:
                    continue
                for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                    v, u = at[0] + dy, at[1] + dx
                    if not (0 <= v < h.shape[0] and 0 <= u < h.shape[1]) or land[v, u] > -1:
                        continue
                    e = d + np.hypot(dy, dx) * (1 + 0.05 * max(0, h[v, u]) + 1.2 * abs(h[v, u] - h[at]) + 3 * river[v, u])
                    if e < best.get((v, u), 1e9):
                        best[(v, u)], came[(v, u)] = e, at
                        heappush(heap, (e, (v, u)))
            if b in came:
                line = [b]
                while line[-1] != a:
                    line.append(came[line[-1]])
                line = np.array(line, np.float32)[:, ::-1] * c / H
                for _ in range(3):
                    line[1:-1] = (line[:-2] + 2 * line[1:-1] + line[2:]) / 4
                lines.append(line)
    return lines


def colours(m, lines):
    grow = lambda a, order=1: zoom(a, S / H, order=order, grid_mode=True, mode="nearest").astype(np.float32)
    h, river, inland, out, land = [grow(m[n]) for n in ("height", "river", "inland", "out", "land")]
    share = np.stack([grow(s) for s in m["share"]])
    snow, heath, fields, delta, desert, isles = share
    size = h.shape
    y, x = np.mgrid[0:size[0], 0:size[1]].astype(np.float32) / S
    gy, gx = np.gradient(h, 1 / S)
    slope = np.hypot(gx, gy)
    fine, soft, broad = noise(size, 3 * S, 3), noise(size, 14 * S, 4), noise(size, 60 * S, 3)
    wet = smooth(2.0, 3.6, np.log10(grow(m["area"]) + 1))
    rgb = np.zeros(size + (3,), np.float32)

    def add(weight, colour):
        rgb[...] += weight[..., None] * colour

    # Snow with bare rock and dark woods in the valleys.
    c = mix(paint(206, 218, 230), paint(240, 245, 250), smooth(-0.5, 0.7, soft))
    c = mix(c, paint(96, 102, 112), 0.92 * smooth(1.05, 1.6, slope + 0.3 * fine))
    c = mix(c, paint(74, 92, 84), 0.75 * smooth(13, 3, h + 5 * soft) * smooth(0.0, 0.5, broad + 0.6 * soft) * smooth(1.0, 0.5, slope))
    add(snow, c)
    # Heath: olive, purple where it blooms, grey cliffs.
    c = mix(paint(84, 104, 54), paint(118, 126, 68), smooth(-0.6, 0.6, soft))
    c = mix(c, paint(112, 78, 96), 0.55 * smooth(0.1, 0.8, soft + 0.4 * broad) * smooth(3, 9, h))
    c = mix(c, paint(48, 74, 42), 0.8 * smooth(0.25, 0.6, -soft + 0.5 * wet) * smooth(16, 6, h))
    c = mix(c, paint(122, 116, 106), smooth(0.95, 1.5, slope + 0.25 * fine))
    c = mix(c, paint(150, 146, 134), 0.6 * smooth(20, 28, h + 3 * soft))
    add(heath, c)
    # Fields: a patchwork.
    def patches(cell, turn):
        u, v = x * np.cos(turn) + y * np.sin(turn) + 2 * soft, -x * np.sin(turn) + y * np.cos(turn) + 2 * soft
        row = np.floor(v / cell)
        col = np.floor((u + 3.1 * row * cell * 0.37) / (cell * 1.7))
        luck = np.modf(np.abs(np.sin(row * 12.9898 + col * 78.233) * 43758.5453))[0]
        edge = np.minimum(np.abs(v / cell % 1 - 0.5), 1.7 * np.abs((u + 3.1 * row * cell * 0.37) / (cell * 1.7) % 1 - 0.5))
        lines = 0.5 + 0.5 * np.sin((u if True else v) * (2.2 + luck))
        return luck.astype(np.float32), smooth(0.44, 0.49, np.maximum(np.abs(v / cell % 1 - 0.5), np.abs((u + 3.1 * row * cell * 0.37) / (cell * 1.7) % 1 - 0.5))).astype(np.float32), lines.astype(np.float32)

    luck, hedge, furrow = patches(7.5, 0.35)
    palette = np.stack([paint(*p) for p in [(104, 134, 58), (196, 176, 92), (132, 150, 66), (84, 114, 52), (168, 142, 80), (116, 142, 62), (212, 190, 104)]])
    c = palette[np.clip((luck * 7).astype(int), 0, 6)] * (0.93 + 0.10 * furrow[..., None])
    c = mix(c, paint(52, 76, 38), 0.8 * hedge)
    wood = smooth(0.25, 0.42, soft + 0.35 * broad)
    c = mix(c, paint(50, 78, 40), wood)
    add(fields, c)
    # Delta: paddies that mirror the sky, green rims, mud.
    luck, hedge, furrow = patches(5.0, -0.5)
    palette = np.stack([paint(*p) for p in [(96, 146, 66), (124, 168, 78), (92, 132, 104), (106, 152, 62), (150, 172, 86), (84, 124, 96), (112, 158, 70)]])
    c = palette[np.clip((luck * 7).astype(int), 0, 6)]
    c = mix(c, paint(66, 92, 44), 0.7 * hedge)
    c = mix(c, paint(48, 86, 44), smooth(0.22, 0.5, soft + 0.2 * broad))
    add(delta, c)
    # Desert: ochre with red bands on the steps, pale salt where it is low.
    band = 0.5 + 0.5 * np.sin(h * 2.6 + 1.5 * soft)
    c = mix(paint(214, 170, 112), paint(228, 192, 138), smooth(-0.6, 0.6, soft))
    c = mix(c, mix(paint(158, 84, 54), paint(196, 122, 78), band), smooth(0.45, 1.0, slope))
    c = mix(c, paint(188, 118, 76), 0.55 * smooth(8, 20, h + 3 * soft))
    salt = np.exp(-(((x - 520) / 34) ** 2 + ((y - 436) / 21) ** 2) * 1.2) + 0.35 * soft
    c = mix(c, paint(238, 232, 220), smooth(0.34, 0.60, salt) * smooth(1.0, 0.4, slope))
    c = mix(c, paint(112, 122, 62), 0.7 * smooth(0.55, 0.85, wet + 0.3 * soft))
    add(desert, c)
    # Isles: jungle, bright rims.
    c = mix(paint(40, 92, 46), paint(78, 132, 58), smooth(-0.6, 0.6, soft + 0.4 * fine))
    c = mix(c, paint(116, 116, 100), smooth(1.15, 1.8, slope))
    add(isles, c)
    # Beaches, and what lies under the sea.
    sand = share[0][..., None] * paint(150, 158, 164) + (heath + fields)[..., None] * paint(196, 178, 138) + delta[..., None] * paint(150, 130, 98) + desert[..., None] * paint(226, 200, 152) + isles[..., None] * paint(244, 232, 200)
    beach = smooth(2.2, 0.8, h + 0.7 * fine) * smooth(1.0, 0.5, slope) * smooth(5.5, 2.5, inland + fine)
    rgb = mix(rgb, sand, beach)
    mud = sand * (0.80 + 0.12 * fine[..., None])
    under = mix(mud, paint(60, 96, 92), smooth(-0.8, -5, h))
    under = mix(under, paint(168, 132, 126), 0.6 * grow(m["reef"]) * smooth(0.2, 0.8, fine + 0.4))
    rgb = mix(rgb, under, smooth(0.35, -0.25, h))
    water = mix(paint(46, 92, 108), paint(150, 178, 196), snow)
    rgb = mix(rgb, water, river * smooth(-0.2, 0.3, h))
    # Roads, pale with a dark side.
    way = np.full(size, 9.0, np.float32)
    for line in lines:
        for (ax, ay), (bx, by) in zip(line[:-1], line[1:]):
            l, r, t, b = int(min(ax, bx) * S) - 6, int(max(ax, bx) * S) + 7, int(min(ay, by) * S) - 6, int(max(ay, by) * S) + 7
            l, t = max(l, 0), max(t, 0)
            u, v = x[t:b, l:r], y[t:b, l:r]
            k = np.clip(((u - ax) * (bx - ax) + (v - ay) * (by - ay)) / max((bx - ax) ** 2 + (by - ay) ** 2, 1e-6), 0, 1)
            way[t:b, l:r] = np.minimum(way[t:b, l:r], np.hypot(u - ax - k * (bx - ax), v - ay - k * (by - ay)))
    rgb = mix(rgb, rgb * 0.55, 0.5 * smooth(1.25, 0.8, way))
    rgb = mix(rgb, mix(paint(206, 190, 156), paint(236, 240, 244) * 0.86, snow), 0.85 * smooth(0.72, 0.42, way))
    # Towns stand on trodden ground.
    town = np.zeros(size, np.float32)
    for r in COAST["regions"]:
        town = np.maximum(town, np.exp(-np.hypot(x - r["town"][0], y - r["town"][1]) ** 2 / (2 * 7.5 ** 2)))
    rgb = mix(rgb, mix(paint(160, 146, 120), paint(206, 212, 218), snow), 0.62 * smooth(0.35, 0.7, town + 0.12 * fine) * smooth(0, 0.6, h))
    # Hollows are darker, crests lighter: the eye reads the relief at every hour.
    form = h - gaussian_filter(h, 3.0 * S)
    rgb *= np.clip(1 + 0.055 * form, 0.62, 1.30)[..., None] * (1 + 0.05 * fine[..., None])
    # Lamps: the towns, and a few along the roads.
    lamps = np.zeros(size, np.float32)
    rng = np.random.default_rng(7)
    def lamp(px, py, strong, reach):
        l, r, t, b = [int(v) for v in (max(0, (px - 4 * reach) * S), min(size[1], (px + 4 * reach) * S), max(0, (py - 4 * reach) * S), min(size[0], (py + 4 * reach) * S))]
        if r > l and b > t:
            d = np.hypot(x[t:b, l:r] - px, y[t:b, l:r] - py)
            lamps[t:b, l:r] += strong * np.exp(-(d / reach) ** 2)
    for r in COAST["regions"]:
        tx, ty = r["town"]
        lamp(tx, ty, 0.35, 13)
        for _ in range(34):
            a, d = rng.random() * 6.283, abs(rng.normal()) * 7.5
            lamp(tx + d * np.cos(a), ty + d * np.sin(a), 0.5, 1.3)
    for line in lines:
        for px, py in line[::4]:
            lamp(px, py, 0.32, 1.0)
    ice = snow * smooth(-1.2, -2.5, h) * smooth(-0.1, 0.35, noise(size, 46 * S, 4) + 0.55 * smooth(96, 40, y) * smooth(60, 6, out))
    return np.clip(rgb, 0, 1) ** (1 / 2.2), np.clip(lamps, 0, 1), np.clip(ice, 0, 1), way


def things(m, way):
    """What stands on the coast: woods, houses, boats. Each is a name with places: x, y, turn, size."""
    rng = np.random.default_rng(2035)
    h, land, river, share = m["height"], m["land"], m["river"], m["share"]
    gy, gx = np.gradient(h, 1 / H)
    slope = np.hypot(gx, gy)
    soft = noise(h.shape, 13 * H, 4)
    found = {}
    at = lambda a, px, py: a[min(int(py * H), a.shape[0] - 1), min(int(px * H), a.shape[1] - 1)]
    towns = [r["town"] for r in COAST["regions"]]
    put = lambda name, px, py, turn, size: found.setdefault(name, []).append([round(float(v), 2) for v in (px, py, turn, size)])
    near = lambda px, py: min(np.hypot(px - tx, py - ty) for tx, ty in towns)
    for _ in range(60000):
        px, py = rng.random() * WIDE, rng.random() * HIGH
        if at(land, px, py) > -1.5 or at(river, px, py) > 0.3 or at(slope, px, py) > 1.1 or way[min(int(py * S), way.shape[0] - 1), min(int(px * S), way.shape[1] - 1)] < 1.7:
            continue
        kind, tall, wood = int(np.argmax(share[:, int(py * H), int(px * H)])), at(h, px, py), at(soft, px, py)
        if near(px, py) < 15 or tall < 1.3:
            continue
        name = KINDS[kind]
        if name == "snow" and tall < 19 and wood > 0.16 and rng.random() < 0.40: put("pine", px, py, rng.random() * 6.28, 0.30 + 0.16 * rng.random())
        elif name == "heath" and tall < 16 and wood > 0.28 and rng.random() < 0.30: put("pine", px, py, rng.random() * 6.28, 0.26 + 0.14 * rng.random())
        elif name == "fields" and wood > 0.30 and rng.random() < 0.34: put("shrub", px, py, rng.random() * 6.28, 0.55 + 0.35 * rng.random())
        elif name == "delta" and wood > 0.28 and rng.random() < 0.26: put("jungle" if rng.random() < 0.4 else "palm", px, py, rng.random() * 6.28, 0.26 + 0.14 * rng.random())
        elif name == "desert" and tall < 4.5 and wood > 0.55 and rng.random() < 0.30: put("palm", px, py, rng.random() * 6.28, 0.28 + 0.12 * rng.random())
        elif name == "isles" and wood > -0.25 and rng.random() < 0.55: put("jungle" if rng.random() < 0.6 else "palm", px, py, rng.random() * 6.28, 0.24 + 0.14 * rng.random())
    homes = {"snow": ["fishing-hut", "house-a", "house-b"], "heath": ["house-a", "house-b", "norman-a", "house-c"], "fields": ["farmhouse", "house-c", "norman-b", "house-a"], "delta": ["delta-house", "delta-store"], "desert": ["desert-house"], "isles": ["fishing-hut"]}
    have = {p.stem for p in (ROOT / "game/assets/scenery").glob("*.glb")}
    for r in COAST["regions"]:
        tx, ty = r["town"]
        names = [n for n in homes[r["land"]] if n in have] or ["house-b"]
        placed = []
        for _ in range(900):
            if len(placed) >= 17: break
            a, d = rng.random() * 6.283, 8.0 + abs(rng.normal()) * 5.5
            px, py = tx + d * np.cos(a), ty + d * np.sin(a)
            if at(land, px, py) > -0.8 or at(slope, px, py) > 0.8 or at(h, px, py) < 0.4 or any(np.hypot(px - u, py - v) < 3.4 for u, v in placed): continue
            placed.append((px, py))
            put(names[rng.integers(len(names))], px, py, round(rng.random() * 4) * 1.57 + 0.35 * r["town"][0] % 1 + 0.12 * rng.normal(), 0.26 + 0.05 * rng.random())
    return found


def picture(array, quality=None):
    out = io.BytesIO()
    image = Image.fromarray(array)
    image.save(out, "WEBP", **({"lossless": True, "quality": 100, "method": METHOD} if quality is None else {"quality": quality, "method": METHOD}))
    return out.getvalue()


def main():
    m = make()
    lines = roads(m)
    rgb, lamps, ice, way = colours(m, lines)
    stands = things(m, way)
    form = np.clip((m["height"] - LOW) / SPAN * 65535, 0, 65535).astype(np.uint16)
    # Distance to the nearest other region, up to 25 m.
    big = zoom(m["region"], S / H, order=0, grid_mode=True, mode="nearest")
    edge = np.zeros(big.shape, bool)
    edge[:, 1:] |= big[:, 1:] != big[:, :-1]
    edge[1:] |= big[1:] != big[:-1]
    border = np.clip(distance_transform_edt(~edge) / S / 25 * 255, 0, 255)
    # Heights and regions in the form of a NAME.land. tools/maps/tight.sh makes it half as large: run it afterwards.
    ground = struct.pack("<4sHH", b"LAND", form.shape[1], form.shape[0]) + pack.squeeze(np.frombuffer(pack.steps((form.astype(np.int32) - 32768).astype("<i2")).tobytes() + m["region"].astype("u1").tobytes(), "u1"))
    parts = [ground, picture((rgb * 255).astype(np.uint8), 90),
             picture(np.dstack([lamps * 255, ice * 255, border]).astype(np.uint8), 92), json.dumps(stands, separators=(",", ":")).encode()]
    file = ROOT / "game/maps/conquest.view"
    file.write_bytes(b"".join(struct.pack("<I", len(p)) + p for p in parts))
    print("wrote", file.name, [len(p) // 1024 for p in parts], "KB;", {k: len(v) for k, v in stands.items()})
    if "--look" in sys.argv:
        folder = Path(sys.argv[sys.argv.index("--look") + 1])
        h = zoom(m["height"], S / H, order=1, grid_mode=True, mode="nearest")
        gy, gx = np.gradient(h, 1 / S)
        n = np.dstack([-gx, -gy, np.full_like(h, 1.3)])
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        light = np.clip((n * (np.array([-0.55, -0.6, 0.58]))).sum(2), 0, 1)
        sea = smooth(0.1, -0.1, h)
        view = rgb * (0.45 + 0.75 * light[..., None])
        view = mix(view, mix(np.array([0.30, 0.62, 0.62], np.float32), np.array([0.04, 0.16, 0.26], np.float32), smooth(-0.5, -7, h)), 0.85 * sea)
        view = mix(view, np.array([1, 0.85, 0.3], np.float32), smooth(1.2, 0.5, border / 255 * 25) * 0.7)
        Image.fromarray((np.clip(view, 0, 1) * 255).astype(np.uint8)).resize((1600, 1000), Image.LANCZOS).save(folder / "coast.png")


if __name__ == "__main__":
    main()
