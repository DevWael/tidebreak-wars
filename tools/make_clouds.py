#!/usr/bin/env python3
"""Makes the clouds that lie over the ground nobody has seen yet: game/assets/terrain/clouds.webp.

    pip install numpy pillow scipy
    python3 tools/make_clouds.py

It fills a flat box with cloud, lets the sun shine through it and looks at it from above. The picture repeats without a seam.
Red is how high the cloud stands, green how much light comes back from it. The sun comes from the upper left, exactly along
the diagonal: the shader lays a second layer over the first with its two directions exchanged, and the light still fits.
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

SIDE, HIGH = 1024, 44
random = np.random.default_rng(2035)


def even(field):
    """From 0 to 1, without the few extreme points."""
    low, high = np.percentile(field[::3, ::3], [0.5, 99.5])
    return np.clip((field - low) / (high - low), 0, 1).astype(np.float32)


def drift(power, lowest):
    """Soft noise in the whole box: the larger the power, the softer."""
    across, up = np.fft.fftfreq(SIDE) * SIDE, np.fft.rfftfreq(HIGH) * SIDE  # a step upwards is as long as one sideways
    far = np.sqrt(across[:, None, None] ** 2 + across[None, :, None] ** 2 + up[None, None, :] ** 2).astype(np.float32)
    waves = np.fft.rfftn(random.standard_normal((SIDE, SIDE, HIGH), np.float32))
    waves *= np.where(far >= lowest, np.maximum(far, 1) ** -power, 0)
    return even(np.fft.irfftn(waves, s=(SIDE, SIDE, HIGH)))


def puffs(across, bend):
    """Round balls side by side: 1 in the middle of each, 0 between them."""
    reach = SIDE / across
    places = random.random((int(across * across * HIGH * 1.6 / reach) + across * across, 3)) * (SIDE, SIDE, HIGH)
    places = np.concatenate([places + (a * SIDE, b * SIDE, 0) for a in (-1, 0, 1) for b in (-1, 0, 1)])
    places = places[(places[:, :2] > -2 * reach).all(1) & (places[:, :2] < SIDE + 2 * reach).all(1)]
    tree, out = cKDTree(places), np.empty((SIDE, SIDE, HIGH), np.float32)
    y, z = np.meshgrid(np.arange(SIDE), np.arange(HIGH), indexing="ij")
    for x in range(SIDE):
        at = np.stack([np.full_like(y, x) + bend[x] , y + bend[x], z], -1)
        out[x] = np.clip(1 - tree.query(at, workers=-1)[0] / reach, 0, 1)
    return out


def main():
    soft, fine = drift(2.7, 2), drift(2.05, 9)
    bend = (fine - 0.5) * 26
    body = 0.52 * soft + 0.30 * puffs(11, bend) + 0.15 * puffs(27, bend) + 0.12 * fine
    del soft, bend
    # Thick below, and only the strongest heads reach the top.
    level = np.linspace(0, 1, HIGH, dtype=np.float32)
    middle = float(np.median(body))
    thick = np.clip((body - middle + 0.13 - 0.36 * level ** 1.3) * 9, 0, 1) * 0.16
    del body, fine

    # The sun loses strength on its way down through the cloud, one step sideways for each step down.
    above, sun = np.zeros((SIDE, SIDE), np.float32), np.empty_like(thick)
    for z in range(HIGH - 1, -1, -1):
        above = np.roll(above, (2, 2), (0, 1)) * 0.97 + thick[..., z]
        sun[..., z] = 0.78 * np.exp(-1.15 * above) + 0.22 * np.exp(-0.22 * above)  # some light finds its way around
    seen, light, high, share = np.ones((SIDE, SIDE), np.float32), 0, 0, 0
    for z in range(HIGH - 1, -1, -1):
        part = seen * (1 - np.exp(-1.5 * thick[..., z]))
        light, high, share, seen = light + part * (0.80 * sun[..., z] + 0.20 * level[z]), high + part * level[z], share + part, seen - part
    light, high = light + seen * 0.06, high / np.maximum(share, 0.05)
    print("open", float(seen.mean()))
    picture = np.stack([even(gaussian_filter(high * (1 - seen), 1.5, mode="wrap")), even(light), even(light)], -1)
    into = Path(__file__).resolve().parent.parent / "game/assets/terrain/clouds.webp"
    Image.fromarray((picture * 255).round().astype(np.uint8)).save(into, quality=90, method=6)
    print(into, into.stat().st_size)


main()
