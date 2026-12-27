#!/usr/bin/env python3
"""
Autumn for plants that the game has: the pine becomes a golden larch, the shrub a red one. Only the picture of the colours is new;
shape and bumps stay those of the green plant (Scenery.Shape in the game).

    python3 tools/models/autumn.py
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from pack_models import OUT, write_import_settings  # noqa: E402

SCENERY = OUT / "scenery"


def turned(old, new, dark, light):
    """What is green gets a colour between dark and light, by how bright it was. Bark and twigs stay."""
    picture = Image.open(SCENERY / f"{old}_colour.webp")
    all_ = np.asarray(picture).astype(float) / 255
    c = all_[..., :3]
    bright = c @ [0.30, 0.59, 0.11]
    green = np.clip((c[..., 1] * 1.10 - np.maximum(c[..., 0], c[..., 2])) * 30, 0, 1)[..., None]
    low, high = np.percentile(bright[green[..., 0] > 0.5], (4, 96))
    t = np.clip((bright - low) / (high - low), 0, 1)[..., None]
    out = c * (1 - green) + (np.array(dark) * (1 - t) + np.array(light) * t) * green
    done = np.dstack([out, all_[..., 3:]]) if all_.shape[2] == 4 else out
    Image.fromarray(np.rint(np.clip(done, 0, 1) * 255).astype(np.uint8)).save(SCENERY / f"{new}_colour.webp", quality=88, method=6, exact=True)
    print(new, f"{green.mean():.0%} of the picture was green")


if __name__ == "__main__":
    turned("pine", "larch", (0.30, 0.13, 0.01), (0.80, 0.44, 0.03))
    turned("shrub", "shrub-red", (0.24, 0.05, 0.03), (0.60, 0.16, 0.07))
    write_import_settings()
