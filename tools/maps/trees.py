#!/usr/bin/env python3
"""
Grows the broad trees that the asset pack does not have, for jungle and mangrove: heaps of leaves on a trunk, seen from
above. Two shapes, "jungle" (a tall crown) and "mangrove" (low and wide, on stilts), each in four levels of detail.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
from pack_models import write_glb  # noqa: E402

OUT = ROOT / "game/assets/scenery"


def ball(times):
    """A ball of triangles: 20, 80 or 320 of them."""
    g = (1 + 5 ** 0.5) / 2
    p = [np.array(v, float) / np.hypot(1, g) for v in [(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)]]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(times):
        middle, new = {}, []

        def half(a, b):
            key = (min(a, b), max(a, b))
            if key not in middle:
                v = p[a] + p[b]
                p.append(v / np.linalg.norm(v))
                middle[key] = len(p) - 1
            return middle[key]
        for a, b, c in f:
            ab, bc, ca = half(a, b), half(b, c), half(c, a)
            new += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        f = new
    return np.array(p), np.array(f)


def crown(dice, times, heaps, radius, base, tall, flat):
    places, normals, uvs, faces, start = [], [], [], [], 0
    shape, sides = ball(times)
    for n in range(heaps):
        turn, far = n * 2.4 + dice.uniform(-.3, .3), radius * (0.0 if n == 0 else 0.62 * np.sqrt((n + 0.5) / heaps))
        middle = np.array([np.cos(turn) * far, base + tall * (1 - 0.55 * (far / radius) ** 2) + dice.uniform(-.3, .3), np.sin(turn) * far])
        size = radius * (0.56 if n == 0 else dice.uniform(0.36, 0.50))
        lumps = 1 + 0.16 * np.sin(shape @ dice.normal(0, 4.2, (3, 3))).sum(1) / 1.7
        p = shape * lumps[:, None] * size * [1, flat, 1]
        places.append(p + middle)
        # Leaves catch the light as one crown, not as single balls.
        away = p / np.linalg.norm(p, axis=1, keepdims=True) * 0.65 + (p + middle - [0, base * 0.6, 0]) / radius * 0.5
        normals.append(away / np.linalg.norm(away, axis=1, keepdims=True))
        high = np.clip((p[:, 1] + middle[1] - base + size * flat) / (tall + 2 * size * flat), 0, 1)
        uvs.append(np.stack([np.arctan2(shape[:, 2], shape[:, 0]) / 2 / np.pi * 1.0 + 0.13 * n, 0.98 - 0.94 * high], 1))
        faces.append(sides + start)
        start += len(p)
    return places, normals, uvs, faces, start


def trunk(places, normals, uvs, faces, start, radius, top, legs):
    for n in range(legs):
        turn = n / max(1, legs) * 2 * np.pi
        foot = np.array([np.cos(turn), 0, np.sin(turn)]) * (radius * 7 if legs > 1 else 0)
        a = np.linspace(0, 2 * np.pi, 6, endpoint=False)
        ring = np.stack([np.cos(a), 0 * a, np.sin(a)], 1)
        places += [ring * radius + foot - [0, 0.4, 0], ring * radius * 0.7 + [0, top, 0]]
        normals += [ring, ring]
        uvs += [np.full((6, 2), (0.5, 0.995))] * 2
        faces.append(np.array([(i, i + 6, (i + 1) % 6) for i in range(6)] + [((i + 1) % 6, i + 6, (i + 1) % 6 + 6) for i in range(6)]) + start)
        start += 12
    return start


def tree(name, seed, radius, base, tall, flat, stem, legs):
    levels = []
    for level, (times, heaps) in enumerate([(2, 11), (1, 11), (1, 6), (0, 6)]):
        dice = np.random.default_rng(seed)
        parts = crown(dice, times, heaps, radius, base, tall, flat)
        trunk(*parts, stem, base + 0.5, legs if level < 2 else 1)
        place, normal, uv, face = [np.concatenate(p) for p in parts[:4]]
        a, b, c = place[face[:, 0]], place[face[:, 1]], place[face[:, 2]]
        wrong = (np.cross(b - a, c - a) * normal[face[:, 0]]).sum(1) < 0
        face[wrong] = face[wrong][:, [0, 2, 1]]
        levels.append((level, (place.astype("<f4"), normal.astype("<f4"), uv.astype("<f4"), np.zeros((len(place), 2), "<f4"), face.reshape(-1).astype("<u4"))))
    write_glb(OUT / f"{name}.glb", levels, False)
    print(name, [len(m[4]) // 3 for _, m in levels])


def leaves(name, seed, dark, light, brown):
    """The skin of a crown: clumps of leaves with dark gaps, darker towards the bottom of the picture."""
    size, rng = 512, np.random.default_rng(seed)

    def soft(reach):
        n = nd.gaussian_filter(rng.normal(size=(size, size)), reach, mode="wrap")
        return (n - n.mean()) / n.std()
    height = 0.55 * np.abs(soft(9)) + 0.45 * np.abs(soft(4.5)) + 0.28 * np.abs(soft(2)) + 0.10 * soft(1)
    height = np.clip(height / 1.9, 0, 1)
    down = np.linspace(0, 1, size)[:, None]
    mix_ = np.clip(height * 1.25 - 0.55 * down ** 1.5 + 0.10 * soft(28), 0, 1)[..., None]
    colour = np.array(dark) + (np.array(light) - dark) * mix_ + np.clip(soft(3) - 2.0, 0, 1)[..., None] * (np.array(brown) - light) * 0.6
    colour[int(size * 0.985):] = [84, 70, 56]
    dz, dx = np.gradient(nd.gaussian_filter(height, 0.8, mode="wrap") * 9)
    length = np.sqrt(dx * dx + dz * dz + 1)
    normal = np.stack([-dx / length, dz / length], -1) * 0.5 + 0.5
    Image.fromarray(np.dstack([np.clip(colour, 0, 255), np.zeros((size, size))]).astype("u1")).save(OUT / f"{name}_colour.webp", quality=88, method=6, exact=True)
    Image.fromarray((np.dstack([normal, np.full((size, size), 0.86), np.zeros((size, size))]) * 255).astype("u1")).save(OUT / f"{name}_detail.webp", quality=90, method=6, exact=True)


if __name__ == "__main__":
    tree("jungle", 3, 5.0, 6.5, 2.6, 0.72, 0.42, 1)
    leaves("jungle", 5, (22, 38, 14), (106, 134, 58), (150, 128, 60))
    tree("mangrove", 8, 3.6, 2.2, 1.5, 0.62, 0.10, 6)
    leaves("mangrove", 9, (28, 40, 20), (118, 134, 74), (150, 138, 70))
