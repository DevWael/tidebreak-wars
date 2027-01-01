#!/usr/bin/env python3
"""How well units stand out from the ground they stand on, from the pictures of tools/clear.sh --bare.

  tools/clear.py FOLDER [OTHER FOLDER]

For each unit: how far its points are from the ground around it (Delta E 76 in Lab), how much lighter than it the unit is,
and how far the two are from each other as a whole, as an eye sees it that does not look closely. Then the same for the worst quarter of the units.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage


def lab(file):
    c = np.asarray(Image.open(file).convert("RGB"), np.float32) / 255
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4) @ np.array([[0.4124, 0.2126, 0.0193], [0.3576, 0.7152, 0.1192], [0.1805, 0.0722, 0.9505]]) / [0.9505, 1, 1.089]
    f = np.where(c > 0.008856, np.cbrt(c), 7.787 * c + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def measure(folder, name):
    seen, alone = lab(folder / f"{name}-bare.png"), lab(folder / f"{name}-alone.png")
    behind = ndimage.median_filter(alone[::8, ::8], size=(25, 25, 1)).repeat(8, 0).repeat(8, 1)[:alone.shape[0], :alone.shape[1]]
    units = ndimage.binary_closing(np.linalg.norm(alone - behind, axis=2) > 6)
    numbers, many = ndimage.label(units)
    found = []
    for n, (y, x) in enumerate(ndimage.find_objects(numbers), 1):
        where = (slice(max(0, y.start - 14), y.stop + 14), slice(max(0, x.start - 14), x.stop + 14))
        own = numbers[where] == n
        around = ndimage.binary_dilation(own, iterations=12) & ~ndimage.binary_dilation(units[where], iterations=2)
        if own.sum() < 80 or around.sum() < 60:
            continue
        ground = seen[where][around].mean(axis=0)
        off = seen[where][own] - ground
        found.append((np.linalg.norm(off, axis=1).mean(), off[:, 0].mean(), np.linalg.norm(off.mean(axis=0)), own.sum()))
    return np.array(found)


folders = [Path(f) for f in sys.argv[1:]]
if not folders:
    sys.exit(__doc__)
print(f"{'':16}" + "".join(f"{f.name:>40}" for f in folders))
print(f"{'':16}" + "   units  points  lighter   whole  worst" * len(folders))
for name in sorted(p.name[:-9] for p in folders[0].glob("*-bare.png")):
    row = f"{name:16}"
    for folder in folders:
        f = measure(folder, name)
        row += f"{len(f):8}{f[:, 0].mean():8.1f}{f[:, 1].mean():9.1f}{f[:, 2].mean():8.1f}{np.sort(f[:, 2])[:max(1, len(f) // 4)].mean():7.1f}"
    print(row)
