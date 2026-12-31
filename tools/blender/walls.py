#!/usr/bin/env python3
"""What all buildings share: a picture of what walls and roofs are made of from near. docs/building-skins.md. The grain of paint, steel, cloth and wood and the signs come from skins.py.
    python3 tools/blender/walls.py [--look=FOLDER]      writes game/assets/buildings/walls.webp

4 x 3 squares of 4.8 m that repeat. R and G: how it slopes. B: how much of its second colour is there (mortar, rust, moss). A: light and dark, 0.5 is as painted
    boards  brick   cast   tiles        concrete poured between boards; bricks; smooth walls; tiles of a roof
    stone   slabs   felt   corrugated   rough stones; slabs of a yard; felt on a flat roof; corrugated iron
    paint   metal   cloth  wood         those of the machines (skins.py) once more, so that a point of a building needs one look for whatever it is made of
game/building_skin.gdshaderinc reads it."""
import multiprocessing
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

import skins
from skins import SIDE, scratches, step

OUT = Path(__file__).resolve().parent.parent.parent / "game/assets/buildings"
WIDE = 4.8    # m
Y, X = np.mgrid[:SIDE, :SIDE] * WIDE / SIDE
Y = WIDE - Y    # up


def n(seed, low, high, stretch=(1, 1)):
    k = skins.METRES / WIDE
    return skins.spectrum(seed, low * k, high * k, stretch)


def luck(seed, *cells):
    """A number of its own from 0 to 1 for each cell."""
    table = np.random.default_rng(seed).random(4099)
    at = 0
    for c in cells: at = at * 71 + np.asarray(c, int)
    return table[at % 4099]


def layer(height, second, tone, strong=1.0):
    """height in mm."""
    unit = WIDE / SIDE * 1000
    slope = [(np.roll(height, -1, k) - np.roll(height, 1, k)) / (2 * unit) * way for k, way in ((1, 1), (0, -1))]
    return np.stack([0.5 + 0.5 * np.clip(s * strong, -1, 1) for s in slope] + [np.clip(second, 0, 1), np.clip(tone, 0, 1)], 2)


def boards():
    high = 0.20
    row = np.floor(Y / high)
    at = Y % high
    shift = luck(1, row) * WIDE
    end = np.abs((X + shift) % 2.4 - 1.2)    # where two boards meet
    seam = step(0.012, 0.0, np.minimum(at, high - at)) * (0.4 + 0.6 * luck(2, row))
    joint = step(0.012, 0.0, end)
    fibre = np.take_along_axis(n(3, 0.012, 0.05, (0.05, 1)), ((np.arange(SIDE)[None] + (luck(4, row) * SIDE).astype(int)) % SIDE), 1)
    holes = step(0.034, 0.022, np.hypot(X % 1.2 - 0.6, Y % 1.2 - 0.7))
    pores = step(1.7, 2.3, n(5, 0.012, 0.03))
    steps = (luck(6, row) - 0.5) * 5
    height = steps + 0.7 * fibre + 4 * seam + 3 * joint - 14 * holes - 3 * pores + 1.4 * n(7, 0.2, 0.9)
    tone = 0.5 + 0.13 * (luck(8, row, np.floor((X + shift + 1.2) / 2.4) % 2) - 0.5) + 0.035 * fibre - 0.10 * seam - 0.12 * joint - 0.34 * holes - 0.12 * pores + 0.03 * n(9, 0.3, 1.2)
    rust = holes * 0.4 + step(0.05, 0.0, np.abs(X % 1.2 - 0.6)) * step(0.7, 0.62, Y % 1.2) * (Y % 1.2 / 0.7) * 0.45 * (luck(10, np.floor(X / 1.2), np.floor(Y / 1.2)) > 0.55)
    return layer(height, rust, tone)


def brick():
    high, long = WIDE / 32, WIDE / 10    # larger than real ones, or nobody would see them
    row = np.floor(Y / high)
    wobble = 0.004 * n(20, 0.05, 0.3)
    a = X + (row % 2) * long / 2 + wobble
    b = Y + 0.003 * n(21, 0.05, 0.3)
    col = np.floor(a / long)
    edge = np.minimum(np.minimum(a % long, long - a % long), np.minimum(b % high, high - b % high))
    chipped = 0.006 * np.maximum(0, n(22, 0.02, 0.08) - 0.6)
    face = step(0.009, 0.017, edge - chipped)
    own = luck(23, row, col % 10)
    gone = (own > 0.985) * face    # one fell out
    burnt = (luck(24, row, col % 10) > 0.86) * 0.13
    height = 7 * face - 26 * gone + 2.5 * (luck(25, row, col % 10) - 0.5) * face + 0.8 * n(26, 0.01, 0.04)
    tone = 0.5 + face * (0.52 * (own - 0.5) - burnt) + 0.045 * n(27, 0.01, 0.05) + 0.03 * n(28, 0.3, 1.2) - 0.35 * gone
    lime = step(1.5, 2.3, n(29, 0.05, 0.5)) * 0.35
    return layer(height, np.maximum((1 - face) * 0.85, lime * face), tone)


def cast():
    soft = n(40, 0.25, 1.1)
    pores = step(1.9, 2.4, n(41, 0.012, 0.03))
    hair = step(0.020, 0.0, np.abs(n(42, 0.35, 1.4))) * step(0.3, 0.9, n(43, 0.5, 1.6))    # cracks as thin as a hair
    knocks = step(2.1, 2.5, n(44, 0.03, 0.09))
    height = 1.6 * soft + 0.35 * n(45, 0.015, 0.05) - 2.2 * pores - 3 * hair - 3 * knocks
    tone = 0.5 + 0.035 * soft + 0.022 * n(46, 0.02, 0.08) - 0.10 * pores - 0.20 * hair - 0.05 * knocks
    return layer(height, 0.65 * hair + 0.5 * knocks, tone)


def tiles():
    high, wide = WIDE / 16, WIDE / 24
    row = np.floor(Y / high)
    a = X + (row % 2) * wide / 2
    col, u, v = np.floor(a / wide) % 24, a % wide / wide - 0.5, Y % high / high
    round_ = v - 0.28 * (np.abs(u) * 2) ** 3    # its lower edge is round
    lip = step(0.10, 0.0, np.where(round_ < 0, 1.0, round_))
    gap = step(0.47, 0.495, np.abs(u))
    own = luck(60, row, col)
    height = 20 * (1 - v) + 9 * (1 - 4 * u * u) - 12 * gap - 12 * (round_ < 0) + 5 * (own - 0.5) + 0.5 * n(61, 0.012, 0.05)
    height = ndimage.gaussian_filter(height, 1.2, mode="wrap")
    tone = 0.5 + 0.34 * (own - 0.5) - 0.24 * gap - 0.22 * (round_ < 0) + 0.10 * lip + 0.04 * n(62, 0.02, 0.1)
    moss = step(0.7, 1.7, n(63, 0.08, 0.5) + 0.8 * (1 - v) - 0.3)
    return layer(height, moss * 0.8, tone, 0.8)


def cracked(seed, count, wide):
    """Stones of many shapes: how far a point is from the next joint, and which stone it lies in."""
    rng = np.random.default_rng(seed)
    grid = (np.stack(np.meshgrid(np.arange(count), np.arange(count)), -1) + 0.5 + rng.uniform(-0.33, 0.33, (count, count, 2))) * WIDE / count
    grid[1::2, :, 0] += WIDE / count / 2
    seeds = grid.reshape(-1, 2)
    first, second, which = np.full(X.shape, 9.0), np.full(X.shape, 9.0), np.zeros(X.shape, int)
    bend = 0.02 * n(seed + 1, 0.08, 0.3)
    first, second = first.astype("f4"), second.astype("f4")
    for k, (x, y) in enumerate(seeds.astype("f4")):
        dx = (X + bend - x + WIDE / 2) % WIDE - WIDE / 2
        dy = (Y - y + WIDE / 2) % WIDE - WIDE / 2
        far = np.maximum(np.abs(dx) * 0.8 + 0.2 * np.hypot(dx, dy), np.abs(dy) * 1.25)
        new = far < first
        second = np.where(new, first, np.minimum(second, far))
        which = np.where(new, k, which)
        first = np.where(new, far, first)
    return (second - first) / wide, which


def stone():
    edge, which = cracked(80, 11, 1.0)
    face = step(0.012, 0.05, edge)
    own = luck(81, which)
    height = 16 * np.sqrt(face) + 3.5 * n(82, 0.05, 0.2) + 1.2 * n(83, 0.012, 0.05)
    tone = 0.5 + face * 0.34 * (own - 0.5) - 0.16 * (1 - face) + 0.05 * n(84, 0.02, 0.1)
    return layer(height, (1 - face) * 0.7, tone, 0.8)


def slabs():
    size = 1.2
    i, j = np.floor(X / size), np.floor(Y / size)
    edge = np.minimum(np.minimum(X % size, size - X % size), np.minimum(Y % size, size - Y % size)) + 0.003 * n(100, 0.03, 0.2)
    joint = step(0.020, 0.006, edge)
    own = luck(101, j, i)
    broken = (luck(102, j, i) > 0.70) * step(0.035, 0.0, np.abs(n(103, 0.3, 1.2)))    # some are cracked
    tipped = (X % size - 0.6) * (luck(104, j, i) - 0.5) * 9 + (Y % size - 0.6) * (luck(105, j, i) - 0.5) * 9
    grit = n(106, 0.008, 0.02)
    height = tipped - 12 * joint - 5 * broken + 0.5 * grit + 0.8 * n(107, 0.06, 0.3)
    tone = 0.5 + 0.17 * (own - 0.5) - 0.26 * joint - 0.24 * broken + 0.03 * grit + 0.03 * n(108, 0.2, 0.8)
    green = joint * step(-0.2, 0.9, n(109, 0.3, 1.2)) + 0.5 * step(0.05, 0.0, edge) * step(0.8, 1.6, n(110, 0.05, 0.3))
    return layer(height, green, tone)


def felt():
    wide = WIDE / 4
    lap = X % wide
    strip = np.floor(X / wide)
    seam = step(0.03, 0.0, np.abs(lap - 0.06))
    wrinkle = n(120, 0.06, 0.4, (1.0, 0.4))
    patch = np.zeros_like(X)
    rng = np.random.default_rng(121)
    for _ in range(4):
        x, y, w, h = rng.uniform(0, WIDE, 2).tolist() + rng.uniform(0.22, 0.5, 2).tolist()
        dx, dy = np.abs((X - x + WIDE / 2) % WIDE - WIDE / 2), np.abs((Y - y + WIDE / 2) % WIDE - WIDE / 2)
        patch = np.maximum(patch, step(0.012, -0.012, np.maximum(dx - w, dy - h)))
    grit = n(122, 0.008, 0.02)
    tar = step(0.035, 0.0, np.abs(lap - 0.10 + 0.012 * n(123, 0.05, 0.3)))
    height = 4 * step(0.0, 0.02, lap - 0.06) * step(0.6, 0.1, lap) + 0.9 * wrinkle + 3 * patch + 0.12 * grit
    tone = 0.5 + 0.09 * (luck(124, strip) - 0.5) - 0.17 * tar - 0.10 * patch + 0.020 * grit + 0.04 * n(125, 0.15, 0.7) - 0.05 * seam
    return layer(height, step(1.0, 2.0, n(126, 0.05, 0.4)) * 0.45, tone)


def corrugated():
    wave = WIDE / 60
    swing = np.cos(X * 2 * np.pi / wave)
    sheet, course = np.floor(X / 0.8), np.floor(Y / 1.6)
    side, low = step(0.018, 0.0, X % 0.8), step(0.03, 0.0, Y % 1.6)
    screw = step(0.020, 0.012, np.hypot((X + wave / 2) % (wave * 3) - wave * 1.5, (Y % 1.6) - 0.10)) + step(0.020, 0.012, np.hypot((X + wave / 2) % (wave * 3) - wave * 1.5, (Y % 1.6) - 0.85))
    own = luck(140, course, sheet)
    height = 9 * swing + 6 * step(0.0, 0.03, Y % 1.6) + 5 * screw + 4 * n(141, 0.2, 0.8)
    rust = step(0.6, 1.8, n(142, 0.05, 0.5, (1, 0.35)) + 1.6 * (own > 0.80) + 0.7 * step(0.35, 0.0, Y % 1.6)) + screw * 0.6
    tone = 0.5 + 0.11 * swing + 0.17 * (own - 0.5) - 0.24 * side - 0.26 * low + 0.03 * n(143, 0.01, 0.05) - 0.1 * screw
    return layer(height, rust * 0.9, tone, 0.55)


def _make(name):
    return (globals()[name]() * 255 + 0.5).astype("u1")


def main():
    rows = ((boards, brick, cast, tiles), (stone, slabs, felt, corrugated))
    skin = np.asarray(skins.skin(), "u2").copy()
    skin[..., 1] = 255 - skin[..., 1]    # here up is up
    skin = ((skin[::2, ::2] + skin[1::2, ::2] + skin[::2, 1::2] + skin[1::2, 1::2] + 2) // 4).astype("u1")    # 2.4 m in half of a square
    half = SIDE // 2
    third = np.concatenate([np.tile(skin[y:y + half, x:x + half], (2, 2, 1)) for y, x in ((0, 0), (0, half), (half, 0), (half, half))], 1)
    with multiprocessing.Pool(4) as pool:    # one square takes some seconds
        made = pool.map(_make, [make.__name__ for row in rows for make in row], 1)
    page = np.concatenate([np.concatenate(made[k:k + 4], 1) for k in (0, 4)] + [third], 0)
    # 768 points for each square: 4096 looked the same and made the download 13 MB larger. Each channel alone, because A is no transparency.
    page = Image.merge("RGBA", [Image.fromarray(page[..., k]).resize((3072, 2304), Image.BOX) for k in range(4)])
    page.save(OUT / "walls.webp", quality=80, alpha_quality=85, method=4, exact=True)
    print(page.size, (OUT / "walls.webp").stat().st_size // 1024, "KB")
    for look in (Path(a[7:]) for a in sys.argv if a.startswith("--look=")):
        r, g, b, a = (np.asarray(p, float) / 255 for p in page.split())
        lit = np.clip(a + 0.9 * (r - 0.5) * -1 + 0.9 * (g - 0.5) * -1, 0, 1)
        Image.fromarray((np.stack([lit, lit * (1 - 0.3 * b), lit * (1 - 0.6 * b)], 2) * 255).astype("u1")).resize((2048, 1536), Image.LANCZOS).save(look / "walls.jpg")


if __name__ == "__main__":
    main()
