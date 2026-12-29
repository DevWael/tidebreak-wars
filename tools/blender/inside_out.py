#!/usr/bin/env python3
"""Finds faces that are the wrong way round: the game does not draw them, so there is a hole. It looks at the finished models from
seven sides, on the levels 0 and 2, and prints for how many of a hundred looks the first thing that is met turns its back.

    /opt/blender/bin/python tools/blender/inside_out.py [NAME ...]      units or buildings; without names: all of UnitModels._fleet

Up to 4 or so is normal: one looks under a wing or through a net."""
import json
import re
import struct
import sys
from pathlib import Path

import numpy as np

GAME = Path(__file__).resolve().parents[2] / "game"
LOOKS = np.array([(0.02, 1, 0.01), (0.5, 1, 0.6), (-0.5, 1, -0.6), (1, 0.3, 0.05), (-1, 0.3, 0.05), (0.05, 0.3, 1), (0.05, 0.3, -1)])
KINDS = {5126: "<f4", 5125: "<u4", 5123: "<u2"}


def levels(file):
    """The corners of all triangles of each level."""
    data = file.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    plan, body = json.loads(data[20:20 + size]), data[28 + size:]

    def read(which, wide):
        a = plan["accessors"][which]
        view = plan["bufferViews"][a["bufferView"]]
        return np.frombuffer(body, KINDS[a["componentType"]], a["count"] * wide, view.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, wide)
    for mesh in plan["meshes"]:
        for part in mesh["primitives"]:
            yield mesh.get("name"), read(part["attributes"]["POSITION"], 3)[read(part["indices"], 1).reshape(-1, 3)].astype(float)


def two(found):
    """The levels 0 and 2. One that is missing looks like the next coarser one."""
    return [next(found[f"level{n}"] for n in range(first, 4) if f"level{n}" in found) for first in (0, 2)]


def turned(faces, way, steps=56):
    way = way / np.linalg.norm(way)
    u = np.cross(way, [0, 0, 1.0] if abs(way[2]) < 0.9 else [0, 1.0, 0])
    u /= np.linalg.norm(u)
    v = np.cross(way, u)
    low, high = faces.min((0, 1)), faces.max((0, 1))
    from_middle = faces - (low + high) / 2
    x, y, near = from_middle @ u, from_middle @ v, from_middle @ way
    front = np.cross(faces[:, 1] - faces[:, 0], faces[:, 2] - faces[:, 0]) @ way
    whole = (y[:, 1] - y[:, 2]) * (x[:, 0] - x[:, 2]) + (x[:, 2] - x[:, 1]) * (y[:, 0] - y[:, 2])
    ok = np.abs(whole) > 1e-9
    x, y, near, front, whole = x[ok], y[ok], near[ok], front[ok], whole[ok]
    reach, met, wrong = np.linalg.norm(high - low) / 2 + 1, 0, 0
    rows = np.linspace(-reach, reach, steps)[:, None]
    for at in rows[:, 0]:
        here = (x.min(1) <= at) & (x.max(1) >= at)
        if not here.any():
            continue
        a, b, n, w = x[here], y[here], near[here], whole[here]
        first = ((b[:, 1] - b[:, 2]) * (at - a[:, 2]) + (a[:, 2] - a[:, 1]) * (rows - b[:, 2])) / w
        second = ((b[:, 2] - b[:, 0]) * (at - a[:, 2]) + (a[:, 0] - a[:, 2]) * (rows - b[:, 2])) / w
        third = 1 - first - second
        inside = (first >= 0) & (second >= 0) & (third >= 0)
        nearest = np.where(inside, first * n[:, 0] + second * n[:, 1] + third * n[:, 2], -1e9).argmax(1)
        hit = inside.any(1)
        met, wrong = met + hit.sum(), wrong + (hit & (front[here][nearest] < 0)).sum()
    return 100 * wrong / max(met, 1)


names = sys.argv[1:] or re.findall(r'"([a-z-]+)"', re.search(r"_fleet = (\[.*\])", (GAME / "UnitModels.cs").read_text())[1])
for name in names:
    print(f"{name:16}", "  |".join("".join(f"{turned(faces, way):4.0f}" for way in LOOKS) for faces in two(dict(levels(next(GAME.glob(f"assets/*s/{name}.glb")))))), flush=True)
