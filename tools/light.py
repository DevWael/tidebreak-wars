#!/usr/bin/env python3
"""What shines in a picture that was drawn with --hdr: light.py FOLDER [FOLDER WITHOUT HDR]. For each NAME.half (the light itself, 1600 x 900, 3 halves for a point):
how much is above white, the brightest point, and how far the middle tones are from the picture without HDR. light.jpg shows where: what is above white has the colour of a fire."""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

folder, plain = Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv) > 2 else None
size, tiles = (900, 1600), []
for file in sorted(folder.glob('*.half')):
    light = np.fromfile(file, np.float16).reshape(*size, 3).astype(np.float32)
    top = light.max(-1)
    line = f'{file.stem:8} above white {100 * (top > 1.01).mean():6.2f} %, above twice {100 * (top > 2).mean():5.2f} %, brightest {top.max():5.2f}'
    if plain:
        old = np.asarray(Image.open(plain / f'{file.stem}.png').convert('RGB')).astype(np.float32)
        new = np.asarray(Image.open(file.with_suffix('.png')).convert('RGB')).astype(np.float32)
        middle = old.max(-1) < 204
        line += f', middle tones {np.abs(new - old)[middle].mean():4.1f} of 255 away, {(new - old)[middle].mean():+4.1f}'
    print(line)
    grey = np.clip(np.where(light <= 0, 0, np.power(np.maximum(light, 1e-6), 1 / 2.2)).mean(-1), 0, 1) * 110
    much = np.clip(np.log2(np.maximum(top, 1)) / 2, 0, 1)[..., None]
    fire = np.where(top[..., None] > 1.01, np.stack([np.full(size, 255), 90 + 165 * much[..., 0], 255 * np.maximum(0, 2 * much[..., 0] - 1)], -1), grey[..., None])
    tiles.append(Image.fromarray(fire.astype(np.uint8)).resize((800, 450)))
sheet = Image.new('RGB', (2400, 450 * -(-len(tiles) // 3)))
for n, tile in enumerate(tiles):
    sheet.paste(tile, (n % 3 * 800, n // 3 * 450))
sheet.save(folder / 'light.jpg', quality=88)
