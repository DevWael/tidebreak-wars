#!/usr/bin/env python3
"""The clouds over the photo mode: game/assets/photo/sky.webp, the whole dome as seen from the ground. Needs numpy and Pillow."""
import sys
import numpy as np
from PIL import Image

W, H = 2048, 1024
rng = np.random.default_rng(5)
GRID = rng.random((256, 256)).astype(np.float32)


def noise(x, y):
    a, b = np.floor(x).astype(int), np.floor(y).astype(int)
    u, v = x - a, y - b
    u, v = u * u * u * (u * (u * 6 - 15) + 10), v * v * v * (v * (v * 6 - 15) + 10)
    at = lambda i, j: GRID[(b + j) & 255, (a + i) & 255]
    return (at(0, 0) * (1 - u) + at(1, 0) * u) * (1 - v) + (at(0, 1) * (1 - u) + at(1, 1) * u) * v


def rough(x, y, steps, puffy=False):
    total, much, size = 0, 0.5, 0
    for n in range(steps):
        one = noise(x, y)
        total = total + much * (1 - np.abs(2 * one - 1) if puffy else one)
        size += much
        much *= 0.5
        x, y = 1.6 * x + 1.2 * y + 17.3, -1.2 * x + 1.6 * y + 5.1  # turned, or the grid shows
    return total / size


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


v, u = np.mgrid[0:H // 2, 0:W].astype(np.float32)
high, turn = (0.5 - (v + 0.5) / H) * np.pi, (u + 0.5) / W * 2 * np.pi
# A flat layer of clouds over a round world: towards the horizon they come close together, but not without end.
far = np.cos(high) / (np.sin(high) + 0.16)
x, y = 1.7 * far * np.sin(turn) + 40, 1.7 * far * np.cos(turn) + 40


def thick(x, y):
    bend = 0.35 * (rough(x * 1.3 + 9, y * 1.3, 3) - 0.5), 0.35 * (rough(x * 1.3, y * 1.3 + 31, 3) - 0.5)
    x, y = x + bend[0], y + bend[1]
    return 0.72 * rough(x * 0.85, y * 0.85, 6) + 0.28 * rough(x * 1.7 + 3, y * 1.7, 6, True)


body = thick(x, y)
puffs = smooth(0.54, 0.62, body)
veil = 0.28 * smooth(0.45, 0.8, rough(x * 0.35 + 7, y * 1.1 + 3, 5))
# The rim lets the light through, and the middle of a thick one is darker from below.
dark = smooth(0.58, 0.78, body)
lit = 1.0 - 0.36 * dark + 0.10 * (rough(x * 4, y * 4, 4) - 0.5)
alpha = np.maximum(puffs * 0.97, veil) * smooth(0.0, 0.16, high)
colour = np.stack([lit * 0.985, lit * 0.992, np.minimum(1, lit * 1.0 + 0.05 * dark)], -1)
whole = np.zeros((H, W, 4), np.float32)
whole[..., :3] = 1
whole[:H // 2] = np.dstack([colour, alpha])
Image.fromarray((np.clip(whole, 0, 1) * 255 + 0.5).astype(np.uint8)).save(sys.argv[1] if len(sys.argv) > 1 else "game/assets/photo/sky.webp", quality=88, method=6)
