#!/usr/bin/env python3
"""
Packs the sixteen ground materials into two pictures of 4 x 4 for the ground shader.

    python3 tools/maps/materials.py /path/to/Tidebreak-GameReady-v3 /path/to/free     (the second is what fetch.py made)

The map file says which colour each metre of ground has. So a material holds only what makes it look like sand or grass
from near: how much brighter or darker each point is than its surroundings, and its bumps.
    ground_colour   RGB brightness (0.5 is as bright as around it), A height
    ground_detail   R and G normal, B roughness, A shade in the hollows
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

from pack import MATERIALS, ROOT

SIZE = 512
FREE = dict(sand="coast_sand_02", grass="Grass004", mud="brown_mud", ripples="aerial_beach_01", soil="brown_mud_dry", meadow="grass_ground", snow="Snow010A", ice="Ice003", forest="forest_leaves_02", paving="PavingStones070",
            desert="aerial_sand", gravel="coral_mud_01", salt="mud_cracked_dry_03", jungle="Ground068")


def picture(path, mode):
    return np.asarray(Image.open(path).convert(mode).resize((SIZE, SIZE), Image.LANCZOS)).astype(np.float32) / 255


def load(name, pack, free):
    if name in FREE:
        part = lambda kind, mode="RGB": picture(free / f"{FREE[name]}_{kind}.jpg", mode)
        shade = part("shade", "L") if (free / f"{FREE[name]}_shade.jpg").exists() else np.ones((SIZE, SIZE), np.float32)
        return part("colour"), part("normal"), part("rough", "L"), shade, part("height", "L")
    layer = pack / "terrain/_layers"
    orm = picture(layer / f"layer_{name}_ORM.jpg", "RGB")
    height = np.asarray(Image.open(layer / f"layer_{name}_Height.png")).astype(np.float32)
    height = np.asarray(Image.fromarray((height - height.min()) / np.ptp(height)).resize((SIZE, SIZE)))
    return picture(layer / f"layer_{name}_BaseColor.jpg", "RGB"), picture(layer / f"layer_{name}_Normal.jpg", "RGB"), orm[..., 1], orm[..., 0], height


def main(pack, free):
    colours, details = np.zeros((4 * SIZE, 4 * SIZE, 4), np.uint8), np.zeros((4 * SIZE, 4 * SIZE, 4), np.uint8)
    for n, name in enumerate(MATERIALS):
        colour, normal, rough, shade, height = load(name, pack, free)
        light = colour ** 2.2 + 0.01
        around = np.stack([nd.gaussian_filter(light[..., c], SIZE / (30 if name in ("grass", "meadow", "sand", "jungle", "forest") else 16), mode="wrap") for c in range(3)], -1)
        # Only a little of its own colour stays: the map says what colour the ground has.
        ratio = light / around
        ratio = 0.7 * ratio.mean(-1, keepdims=True) + 0.3 * ratio
        # All are about equally lively, so that no material looks painted and none looks dirty.
        ratio = np.exp(np.log(ratio) * min(4.0, 0.20 / np.log(ratio).std()))
        height = height - nd.gaussian_filter(height, SIZE / 9, mode="wrap")
        height = np.clip(0.5 + 0.22 * height / max(height.std(), 1e-4), 0, 1)
        at = (slice(n // 4 * SIZE, n // 4 * SIZE + SIZE), slice(n % 4 * SIZE, n % 4 * SIZE + SIZE))
        colours[at] = np.rint(np.clip(np.dstack([np.sqrt(np.clip(ratio, 0, 4) / 4), height]), 0, 1) * 255)
        details[at] = np.rint(np.clip(np.dstack([normal[..., :2], rough, shade]), 0, 1) * 255)
    out = ROOT / "game/assets/terrain"
    Image.fromarray(colours).save(out / "ground_colour.webp", quality=88, method=6, exact=True)
    Image.fromarray(details).save(out / "ground_detail.webp", quality=92, method=6, exact=True)
    print([(p.name, p.stat().st_size // 1024) for p in out.glob("ground_*.webp")])


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]))
