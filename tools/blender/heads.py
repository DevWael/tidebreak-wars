#!/usr/bin/env python3
"""Lets the head of a gun tilt in its fork: what hangs in the fork becomes part 2 of the model (UV2.x), the fork and its ring stay part 1. docs/strongholds.md
    python3 tools/blender/heads.py [NAME ...]      after such a model was baked anew. Run it as often as you like
The joints themselves are in game/BuildingModels.Gunnery.cs."""
import json, struct, sys
from pathlib import Path

BUILDINGS = Path(__file__).resolve().parent.parent.parent / "game/assets/buildings"
# Which pieces tilt: (low, high) of the piece along x, y, z -> yes or no. Measured on the models.
HEADS = {
    "concord-skyguard": lambda x, y, z: y[1] > 3.4 and min(abs(x[0]), abs(x[1])) > 0.5 and max(abs(x[0]), abs(x[1])) < 2.31 or y[0] > 3.45,
    "lens-tower": lambda x, y, z: y[1] > 7.7 and not (x[1] - x[0] > 5.8 and y[1] < 9.6) and not (y[0] < 7.05 and y[1] < 9.6 and x[1] - x[0] > 2),
    "pulse-array": lambda x, y, z: y[0] > 2.7 and not (y[1] < 5.2 and y[0] < 2.6),
    "winter-tower": lambda x, y, z: y[1] > 7.4 and not (y[0] < 7.15 and y[1] < 9.7 and x[1] - x[0] < 0.7),
    "pharos": lambda x, y, z: y[1] > 14.0 and not (13.7 < y[0] < 13.95 and y[1] < 16.6),
    "fire-gate": lambda x, y, z: y[1] > 3.9,
}


def head(name):
    path = BUILDINGS / f"{name}.glb"
    data = bytearray(path.read_bytes())
    size = struct.unpack_from("<I", data, 12)[0]
    scene, start = json.loads(data[20:20 + size]), 28 + size
    told = []
    for mesh in scene["meshes"]:
        part = mesh["primitives"][0]
        def view(n):
            a = scene["accessors"][n]
            return a, start + scene["bufferViews"][a["bufferView"]].get("byteOffset", 0) + a.get("byteOffset", 0)
        (p, at), (u, uv), (i, index) = view(part["attributes"]["POSITION"]), view(part["attributes"]["TEXCOORD_1"]), view(part["indices"])
        places = [struct.unpack_from("<3f", data, at + 12 * n) for n in range(p["count"])]
        wide = {5123: ("H", 2), 5125: ("I", 4)}[i["componentType"]]
        corners = [struct.unpack_from("<" + wide[0], data, index + wide[1] * n)[0] for n in range(i["count"])]
        of = list(range(len(places)))
        def root(n):
            while of[n] != n: of[n] = of[of[n]]; n = of[n]
            return n
        same = {}
        for n, place in enumerate(places): of[root(n)] = root(same.setdefault(tuple(round(c, 2) for c in place), n))
        for n in range(0, len(corners), 3):
            of[root(corners[n])] = root(corners[n + 1]); of[root(corners[n + 1])] = root(corners[n + 2])
        pieces = {}
        for n in range(len(places)):
            if round(struct.unpack_from("<f", data, uv + 8 * n)[0]) in (1, 2): pieces.setdefault(root(n), []).append(n)
        count = 0
        for piece in pieces.values():
            tilts = HEADS[name](*((min(places[n][a] for n in piece), max(places[n][a] for n in piece)) for a in range(3)))
            count += tilts
            for n in piece: struct.pack_into("<f", data, uv + 8 * n, 2.0 if tilts else 1.0)
        told.append(f"{count} of {len(pieces)}")
    path.write_bytes(data)
    print(name, "pieces that tilt, in each level:", ", ".join(told))


for name in sys.argv[1:] or HEADS: head(name)
