#!/usr/bin/env python3
"""Where a jacket lies on trousers, a few faces of the trousers get the paint of the jacket in the bake. What takes the colour of a country is painted pale grey,
so they were white specks at the belt. This paints them like the trousers around them.    calm.py NAME ...    run it after recruit.py"""
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parents[2] / "game/assets"
LEGS = (0, 10, 13, 320, 330, 416, 429)    # hips and thighs, alone or two together: see finish in recruit.py


def read(file):
    data = file.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    head, body = json.loads(data[20:20 + size]), data[28 + size:]

    def get(n):
        a = head["accessors"][n]
        v = head["bufferViews"][a["bufferView"]]
        kind, wide = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]], {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        return np.frombuffer(body, kind, a["count"] * wide, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, wide)
    for mesh in head["meshes"]:
        part = mesh["primitives"][0]
        order = get(part["indices"]).reshape(-1, 3)
        yield [get(part["attributes"][k])[order] for k in ("POSITION", "TEXCOORD_0", "TEXCOORD_1")]


def calm(name):
    base = HERE / ("crews" if name.startswith("crew-") else "units") / name
    picture = Image.open(f"{base}_colour.webp").convert("RGBA")
    seen = np.asarray(picture, float) / 255
    high, wide = seen.shape[:2]
    brush, count = ImageDraw.Draw(picture), 0
    for places, uv, extra in read(base.with_suffix(".glb")):
        middle, spot = places.mean(1), uv.mean(1) % 1
        colour = seen[(spot[:, 1] * high).astype(int).clip(0, high - 1), (spot[:, 0] * wide).astype(int).clip(0, wide - 1)][:, :3]
        legs = np.isin(np.round(extra[:, 0, 0]).astype(int), LEGS) & (np.floor(extra[:, 0, 1] + 0.02) % 8 == 0) & (middle[:, 1] > 0.84) & (middle[:, 1] < 1.02)
        if not legs.any():
            continue
        bright = colour.mean(1)
        usual = np.median(colour[legs], 0)
        if usual.mean() > 0.3:
            continue    # pale trousers
        for n in np.flatnonzero(legs & (bright > max(0.30, 2.5 * usual.mean())) & (np.ptp(colour, 1) < 0.05)):
            corners = [(float(x * wide), float(y * high)) for x, y in uv[n] % 1]
            brush.polygon(corners, fill=(*(int(c * 255) for c in usual), 0), outline=(*(int(c * 255) for c in usual), 0))
            count += 1
    if count:
        picture.save(f"{base}_colour.webp", quality=92, method=6, exact=True)
    print(name, count, "faces")


for name in sys.argv[1:]:
    calm(name)
