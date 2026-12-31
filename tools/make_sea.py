#!/usr/bin/env python3
"""Makes the pictures of the sea: game/assets/terrain/sea_waves.webp, sea_crests.webp, sea_foam.webp and sea_light.webp.

    pip install numpy pillow scipy
    python3 tools/make_sea.py [waves] [foam] [light]

Waves: a square of open sea in 64 moments that begin again without a jump, worked out from many hundred waves of all lengths between 1/3 and 1/60 of
the square. They are pushed together at their crests, as real ones are, so crests are sharp and valleys wide. The shader lays the same square over
itself in three sizes that do not fit each other. Each of the 8 x 8 fields has what it needs for one moment and for the next one, so one look is enough.
  sea_waves:  how the water leans, east and south, now and at the next moment
  sea_crests: how high it stands, now and next, and how much foam is there, now and next: it is born where a crest folds over, stays and gets less

Foam: red, green and blue say how much foam must be there for this point to be white. All values are equally frequent, so half of the foam is
half of the area. Red: a sheet with holes that grow until only threads are left. Green: the same, drawn out by the wind. Blue: large soft patches.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates, zoom
from scipy.spatial import cKDTree

HERE = Path(__file__).resolve().parent.parent / "game/assets/terrain"
SIDE, ROWS = 192, 8
FRAMES = ROWS * ROWS
random = np.random.default_rng(2035)


def waves():
    across = np.fft.fftfreq(SIDE, 1 / SIDE)
    kx, kz = np.meshgrid(across, across)
    k = np.hypot(kx, kz)
    k[0, 0] = 1
    along = kx / k  # they run to the east: the shader turns the picture into the wind
    spread = np.where(along > 0, along, 0) ** 3 + 0.05 + 0.10 * along ** 2
    band = 1 / (1 + (2.6 / k) ** 10) / (1 + (k / 46) ** 8)
    size = k ** -2.05 * np.sqrt(spread) * band
    size[0, 0] = 0
    start = size * (random.standard_normal(k.shape) + 1j * random.standard_normal(k.shape))
    turns = np.clip(np.round(2.0 * np.sqrt(k / 3)), 1, 5)  # how often a wave of this length passes until it all begins again. The shortest ones are slower than real ones, or they would flicker
    points = np.stack(np.meshgrid(np.arange(SIDE), np.arange(SIDE), indexing="ij")).astype(float)
    high, lean, fold = [], [], []
    push = None
    for n in range(FRAMES):
        now = start * np.exp(-2j * np.pi * turns * n / FRAMES)
        h = np.fft.ifft2(now).real
        dx, dz = np.fft.ifft2(-1j * kx / k * now).real, np.fft.ifft2(-1j * kz / k * now).real
        if push is None:
            sx = np.fft.ifft2(1j * kx * now).real
            push = 0.36 / np.std(sx) / 2 / np.pi  # until some crests fold over
        # Where does the water that stands here now come from?
        from_ = points.copy()
        for _ in range(30):
            there = np.stack([map_coordinates(d, from_, order=1, mode="grid-wrap") for d in (dz, dx)])
            from_ -= 0.4 * (from_ - push * SIDE * there - points)
        xx, zz, xz = (np.fft.ifft2(2 * np.pi * a * b / k * now).real * push for a, b in ((kx, kx), (kz, kz), (kx, kz)))
        jam = (1 - xx) * (1 - zz) - xz ** 2
        high.append(map_coordinates(h, from_, order=1, mode="grid-wrap"))
        fold.append(map_coordinates(jam, from_, order=1, mode="grid-wrap"))
    high = np.array(high)
    high /= np.std(high)
    lean = np.stack([(np.roll(high, -1, 2) - np.roll(high, 1, 2)), (np.roll(high, -1, 1) - np.roll(high, 1, 1))])
    lean /= np.std(lean)
    print("folded over:", np.mean(np.array(fold) < 0.25))
    foam, left = [], np.zeros((SIDE, SIDE))
    for n in range(2 * FRAMES):
        new = np.clip((0.42 - fold[n % FRAMES]) * 2.2, 0, 1)
        left = np.maximum(gaussian_filter(left, 0.6, mode="wrap") * 0.90, new)
        if n >= FRAMES:
            foam.append(left)
    foam = np.array(foam)
    print("foam: a tenth of the sea has more than", np.quantile(foam, 0.9))

    def pack(fields, name, side):
        sheet = np.zeros((side * ROWS, side * ROWS, 4), np.uint8)
        for n in range(FRAMES):
            row, column = n // ROWS * side, n % ROWS * side
            for c, (field, later) in enumerate(fields):
                here = field[(n + later) % FRAMES]
                if side < SIDE:
                    here = zoom(here, side / SIDE, order=1, mode="grid-wrap", grid_mode=True)
                sheet[row:row + side, column:column + side, c] = np.clip(np.round(here * 255), 0, 255)
        # Without loss, and Godot must not compress them either (compress/mode=3 in the .import): both damage this moment and the next one in different
        # ways, so they no longer fit each other, and the sea trembles ten times a second. tools/sea.sh with NAME*7@ shows it.
        sheet = (sheet.astype(int) + 2) // 4 * 4  # 64 steps are enough, and the file is half as large
        Image.fromarray(np.clip(sheet, 0, 255).astype(np.uint8)).save(HERE / name, lossless=True, exact=True, method=6, quality=100)
        print(name, (HERE / name).stat().st_size)

    x, z = np.clip(0.5 + lean / 8, 0, 1)
    h = np.clip(0.5 + high / 7, 0, 1)
    pack([(x, 0), (z, 0), (x, 1), (z, 1)], "sea_waves.webp", SIDE)
    pack([(h, 0), (h, 1), (foam, 0), (foam, 1)], "sea_crests.webp", 128)


def even(field):
    """The same picture with all values from 0 to 1 equally frequent."""
    order = np.argsort(field, axis=None)
    result = np.empty(field.size, np.float32)
    result[order] = np.linspace(0, 1, field.size)
    return result.reshape(field.shape)


def drift(side, power, lowest=1, highest=1e9):
    f = np.fft.fftfreq(side) * side
    far = np.hypot(f[:, None], f[None, :])
    w = np.fft.fft2(random.standard_normal((side, side)))
    w *= np.where((far >= lowest) & (far <= highest), np.maximum(far, 1) ** -power, 0)
    r = np.fft.ifft2(w).real
    return (r - r.mean()) / r.std()


def holes(side, count, small, large, bend, stretch=1.0):
    """A sheet with round holes, few of them large and many small: how far each point is from the nearest edge of one."""
    r = small * (large / small) ** (random.random(count) ** 2.6)
    c = random.random((count, 2)) * side
    row, column = np.mgrid[0:side, 0:side].astype(float)
    row += bend * drift(side, 1.9, 3, 40)
    column += bend * drift(side, 1.9, 3, 40)
    c[:, 0] *= stretch
    tree = cKDTree(np.mod(c, (side * stretch, side)), boxsize=(side * stretch, side))
    at = np.stack([np.mod(row, side) * stretch, np.mod(column, side)], -1).reshape(-1, 2)
    far, who = tree.query(at, k=14, workers=-1)
    return ((far - r[who]) / r[who] ** 0.45).min(1).reshape(side, side)


def foam():
    side = 1024
    fine, tiny = holes(side, 2600, 5, 60, 11.0), holes(side, 24000, 2.5, 10, 4.0)
    patches = drift(side, 1.5, 2, 9)
    red = even(fine / fine.std() + 0.30 * tiny / tiny.std() + 0.45 * patches)
    long_ = holes(side, 3600, 5, 40, 11.0, 3.2)
    green = even(long_ / long_.std() + 0.25 * tiny / tiny.std() + 0.45 * patches)
    blue = even(drift(side, 1.75, 1, 400) + 0.5 * np.abs(drift(side, 1.5, 2, 300)) * -1)
    Image.fromarray((np.stack([red, green, blue], -1) * 255).round().astype(np.uint8)).save(HERE / "sea_foam.webp", quality=90, method=6)
    print("sea_foam.webp", (HERE / "sea_foam.webp").stat().st_size)


def light():
    """What the sun paints on the floor: rays bent by small waves, counted where they land. Bright lines, and wide calm fields between them."""
    side, rays = 512, 2048
    f = np.fft.fftfreq(side) * side
    kz, kx = np.meshgrid(f, f, indexing="ij")
    far = np.hypot(kx, kz)
    w = np.fft.fft2(random.standard_normal((side, side))) * np.exp(-((far - 7) / 5.0) ** 2) * (far > 1.5)
    lean = np.stack([np.fft.ifft2(1j * k * w).real for k in (kz, kx)])
    lean /= lean.std()
    at = (np.stack(np.mgrid[0:rays, 0:rays]) + random.random((2, rays, rays))) * side / rays
    land = at + 7.5 * np.stack([map_coordinates(one, at, order=1, mode="grid-wrap") for one in lean])
    count = np.histogram2d(np.mod(land[0], side).ravel(), np.mod(land[1], side).ravel(), bins=side, range=((0, side), (0, side)))[0] / (rays / side) ** 2
    count = 0.65 * gaussian_filter(count, 0.7, mode="wrap") + 0.35 * gaussian_filter(count, 5.0, mode="wrap")
    grey = np.clip((count - 0.45) / 2.6, 0, 1) ** 0.75
    print("light: mean", grey.mean())
    Image.fromarray((np.repeat(grey[..., None], 3, 2) * 255).round().astype(np.uint8)).save(HERE / "sea_light.webp", quality=88, method=6)


for part in sys.argv[1:] or ["waves", "foam", "light"]:
    {"waves": waves, "foam": foam, "light": light}[part]()
