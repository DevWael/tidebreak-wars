#!/usr/bin/env python3
"""
Draws the sea ice for the water shader: floes that fit together without a gap, in one picture that repeats.
    R  how far a place is from the edge of its floe, G a number for each floe, B snow and ridges on it
"""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree

from pack import ROOT

SIZE, COUNT = 1024, 130
dice = np.random.default_rng(12)


def wavy(size, seed):
    """Soft noise that repeats."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(SIZE) * SIZE
    r = np.hypot(*np.meshgrid(f, f))
    n = np.fft.ifft2(np.fft.fft2(rng.normal(size=(SIZE, SIZE))) * np.exp(-(r / (SIZE / size)) ** 2)).real
    return (n - n.mean()) / n.std()


# Seeds of very different spacing make large and small floes side by side.
seeds = []
while len(seeds) < COUNT:
    p, room = dice.uniform(0, SIZE, 2), dice.choice([38, 62, 100], p=[0.5, 0.32, 0.18])
    if all(np.hypot(*(np.abs(p - q[:2]) - SIZE * (np.abs(p - q[:2]) > SIZE / 2))) > (room + q[2]) * 0.62 for q in seeds):
        seeds.append((*p, room))
    elif dice.random() < 0.02:
        seeds.append((*p, 24))
seeds = np.array(seeds)
all_ = np.concatenate([seeds + (dx * SIZE, dz * SIZE, 0) for dx in (-1, 0, 1) for dz in (-1, 0, 1)])
z, x = np.mgrid[0:SIZE, 0:SIZE].astype(float)
x += 7 * wavy(70, 1) + 2.4 * wavy(18, 2)
z += 7 * wavy(70, 3) + 2.4 * wavy(18, 4)
far, who = cKDTree(all_[:, :2]).query(np.stack([x.ravel(), z.ravel()], 1), k=2)
a, b = all_[who[:, 0], :2], all_[who[:, 1], :2]
edge = ((far[:, 1] ** 2 - far[:, 0] ** 2) / (2 * np.maximum(np.hypot(*(a - b).T), 1e-3))).reshape(SIZE, SIZE)
number = dice.permutation(COUNT)[who[:, 0] % len(seeds)].reshape(SIZE, SIZE) / (COUNT - 1)
# Pressure ridges run along some edges, and the wind has laid snow in long tongues.
ridge = np.exp(-((edge - 5) / 3.0) ** 2) * (wavy(60, 5) > 0.35)
tongues = np.clip(0.5 + 0.28 * nd.gaussian_filter(wavy(14, 6), (3, 16), mode="wrap") / nd.gaussian_filter(wavy(14, 6), (3, 16), mode="wrap").std(), 0, 1)
snow = np.clip(0.55 * tongues + 0.25 * number + 0.45 * ridge + 0.05 * wavy(4, 7), 0, 1)
out = np.stack([np.clip(edge / 60, 0, 1), number, snow], -1)
Image.fromarray((out * 255).astype("u1")).save(ROOT / "game/assets/terrain/floes.webp", quality=95, method=6)
