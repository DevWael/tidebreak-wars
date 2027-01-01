#!/usr/bin/env python3
"""Finds what shines on every building (windows, lamps, furnaces) in its model and its paint, and writes where it is: game/assets/buildings/places.lamps.
building_lamps.py [NAME ...]     Run it again after a change to a model. NightView paints a light on the ground for each: Battle.Lamps.cs."""
import json, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image
HERE = Path(__file__).resolve().parent.parent / "game/assets/buildings"
KINDS = {5120: ("i1", 1), 5121: ("u1", 1), 5122: ("<i2", 2), 5123: ("<u2", 2), 5125: ("<u4", 4), 5126: ("<f4", 4)}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
MOST = 12   # lamps of one building

def read(file):
    raw = file.read_bytes()
    size = struct.unpack("<I", raw[12:16])[0]
    head, body = json.loads(raw[20:20 + size]), raw[28 + size:]
    def get(n):
        a = head["accessors"][n]; v = head["bufferViews"][a["bufferView"]]
        kind, each = KINDS[a["componentType"]]; wide = WIDE[a["type"]]
        start, step = v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", each * wide)
        rows = np.frombuffer(body, np.uint8)[start:start + step * (a["count"] - 1) + each * wide]
        out = np.lib.stride_tricks.as_strided(rows, (a["count"], each * wide), (step, 1)).copy().view(kind).astype(float)
        if a.get("normalized"): out /= {1: 255, 2: 65535}[each]
        return out
    mesh = min(head["meshes"], key=lambda m: m["name"])["primitives"][0]
    return get(mesh["attributes"]["POSITION"]), get(mesh["attributes"]["TEXCOORD_0"]), get(mesh["attributes"]["TEXCOORD_1"]) if "TEXCOORD_1" in mesh["attributes"] else None, get(mesh["indices"]).astype(int).reshape(-1, 3)

def lamps(name):
    at, uv, more, faces = read(HERE / f"{name}.glb")
    paint = np.asarray(Image.open(HERE / f"{name}_colour.webp").convert("RGBA"), float) / 255
    high, wide = paint.shape[:2]
    a, b, c = (at[faces[:, n]] for n in range(3))
    way = np.cross(c - a, b - a); area = np.linalg.norm(way, axis=1) / 2
    # glTF turns the other way round than Godot shows it: the front of a triangle is where its points go against the clock.
    normal = -way / np.maximum(np.linalg.norm(way, axis=1, keepdims=True), 1e-9)
    found = []
    for u, v, w in ((1/3, 1/3, 1/3), (.6, .2, .2), (.2, .6, .2), (.2, .2, .6)):
        spot = u * uv[faces[:, 0]] + v * uv[faces[:, 1]] + w * uv[faces[:, 2]]
        colour = paint[np.clip((spot[:, 1] % 1 * high).astype(int), 0, high - 1), np.clip((spot[:, 0] % 1 * wide).astype(int), 0, wide - 1)]
        place = u * a + v * b + w * c
        lit = (colour[:, 3] > 0.06) & (area > 0.004)
        if more is not None: lit &= np.round(more[faces[:, 0], 0]) == 0   # what turns has no fixed place
        if more is not None: lit &= np.round((more[faces[:, 0], 1] % 0.5) * 32) < 13   # a sign has its place in another picture
        found.append(np.column_stack([place, normal, (colour[:, :3] ** 2.2) * colour[:, 3:4], area * colour[:, 3] / 4])[lit])
    found = np.concatenate(found)
    if not len(found): return []
    # What lies close together and looks the same way is one lamp.
    groups, reach = [], max(2.2, np.ptp(at[:, [0, 2]]) / 9)
    for one in found[np.argsort(-found[:, 9])]:
        side = one[[3, 5]]
        for g in groups:
            if np.linalg.norm(g["at"] - one[:3]) < reach and np.dot(g["side"], side) > -0.2: break
        else:
            groups.append(g := {"at": one[:3], "side": side, "rows": []})
        g["rows"].append(one)
    out = []
    for g in groups:
        rows = np.array(g["rows"]); much = rows[:, 9:10]; whole = much.sum()
        place, facing, colour = ((rows[:, k:k + 3] * much).sum(0) / whole for k in (0, 3, 6))
        place = rows[np.linalg.norm(rows[:, :3] - place, axis=1).argmin(), :3]   # on the glass or the coals, not in the air between two windows
        # One that hangs low lights the yard, and one high on the roof hardly does. A fire in a bowl throws its light down from a tower too.
        deep = 14 if colour[0] > 2.4 * colour[1] and colour[2] < 0.1 * colour[0] else 5
        out.append((min(whole, 3) ** 0.7 * (0.4 + colour.max()) * (0.12 + np.exp(-max(place[1], 0) / deep)), place, facing, colour / max(colour.max(), 1e-6), whole))
    best = sorted(out, key=lambda o: -o[0])[:MOST]
    return [(name, *(round(float(n), 2) for n in (*place, facing[0], facing[2], *colour, area))) for power, place, facing, colour, area in best if power > 0.02 * best[0][0]]

if __name__ == "__main__":
    file = HERE / "places.lamps"
    names = sys.argv[1:] or sorted(p.stem for p in HERE.glob("*.glb"))
    old = [l for l in file.read_text().splitlines()[1:] if l.split(",")[0] not in names] if file.exists() else []
    new = [",".join(map(str, row)) for name in names for row in lamps(name)]
    file.write_text("\n".join(["model,x,y,z,facing_x,facing_z,red,green,blue,area", *sorted(old + new, key=lambda l: l.split(",")[0])]) + "\n")
    print(f"{len(new)} lamps on {len(names)} buildings")
