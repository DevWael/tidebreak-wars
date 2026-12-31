#!/usr/bin/env python3
"""Finds what rolls, whips and hangs on a vehicle, and says so in its finished file, so that unit.gdshader can move it: docs/weight.md.

    python3 tools/blender/rolls.py [NAME ...]      without a name all vehicles. Only needs numpy. Afterwards run limbs.py for the same
    names, and import the project once

It looks at the shape alone: a wheel is a round thing that stands on the ground or lies in a track. No model has to be made again, and running
it twice changes nothing. UV2.x of a corner says what it belongs to (0 to 19 are the moving parts as before):
    20 + n      wheel n of the list that game/UnitModels.Rolls.cs has of this model
    50          the belt of a track
    64 + h      an aerial on the hull, h m above its foot       80 + h   the same on the turret
    100 + h     something that hangs from the turret, h m below where it hangs
"""
import csv
import json
import re
import struct
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
UNITS, TABLE = ROOT / "game/assets/units", ROOT / "game/UnitModels.Rolls.cs"
HANGS = {"magnet-crane": lambda low, high: low[2] > 3.4 and low[1] < 4.1}     # the magnet and its chains
PIVOT = {"magnet-crane": 5.92}


def vehicles():
    rows = csv.DictReader(open(ROOT / "data/game/units.csv", encoding="utf-8"))
    return sorted({r["model"] for r in rows if r["mover"] in ("land", "hover") and r["role"] != "giant" and not r["id"].endswith("-grounded")})


def read(path):
    """The bytes of the file, and for each level views of its places, second UV and triangles. What is written into a view is in the bytes."""
    blob = bytearray(path.read_bytes())
    long = struct.unpack("<I", blob[12:16])[0]
    head = json.loads(blob[20:20 + long])

    def view(n):
        a = head["accessors"][n]
        b = head["bufferViews"][a["bufferView"]]
        wide = {"VEC3": 3, "VEC2": 2, "SCALAR": 1}[a["type"]]
        return np.frombuffer(blob, {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]], a["count"] * wide, 28 + long + b.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, wide)
    levels = []
    for mesh in head["meshes"]:
        one = mesh["primitives"][0]
        levels.append((view(one["attributes"]["POSITION"]), view(one["attributes"]["TEXCOORD_1"]), view(one["indices"]).astype(int).reshape(-1, 3)))
    return blob, levels


def pieces(place, faces):
    """What hangs together: for each piece its corners, and how much skin it has."""
    _, same = np.unique(np.round(place, 3), axis=0, return_inverse=True)
    same = same.reshape(-1)
    group, corners = np.arange(same.max() + 1), same[faces]
    while True:
        low, before = group[corners].min(1), group.copy()
        for side in range(3):
            np.minimum.at(group, corners[:, side], low)
        group = group[group]
        if (group == before).all():
            break
    own = group[same]
    skin = np.linalg.norm(np.cross(place[faces[:, 1]] - place[faces[:, 0]], place[faces[:, 2]] - place[faces[:, 0]]), axis=1) / 2
    order = np.argsort(own, kind="stable")
    cuts = np.flatnonzero(np.diff(own[order])) + 1
    area = np.bincount(own[faces[:, 0]], skin, own.max() + 1)
    return [(part, area[own[part[0]]]) for part in np.split(order, cuts)]


def find(name):
    blob, levels = read(UNITS / f"{name}.glb")
    for _, extra, _ in levels:    # as it was before this tool
        extra[:, 0] = np.where(extra[:, 0] < 19.5, extra[:, 0], np.where((extra[:, 0] < 79.5) | (abs(extra[:, 0] - 114.5) < 5), 0, 1))
    cut = [pieces(place, faces) for place, _, faces in levels]
    # From the finest level: the belts first, then the wheels.
    place, extra, _ = levels[0]
    belts, wheels = [], []
    boxes = [(place[p].min(0), place[p].max(0), p) for p, _ in cut[0] if extra[p, 0].max() < 0.5]
    round_ = lambda low, high: abs((high - low)[1] - (high - low)[2]) < 0.08 * (high - low)[1:].max()
    for low, high, p in boxes:
        long = high[2] - low[2]
        if low[1] < 0.02 and low[0] > 0.3 and long > 3 and 0.7 < high[1] < 2.2 and high[0] - low[0] < 1.8 and len(p) > 60:
            if sum(round_(a, b) and (a > low - 0.03).all() and (b < high + 0.03).all() and (b - a)[1] > 0.5 for a, b, _ in boxes) >= 4:
                belts.append((low, high))
    for low, high, p in boxes:
        size, middle = high - low, (low + high) / 2
        radius = size[1:].mean() / 2
        if low[0] < 0.3 or radius < 0.3 or radius > 1.4 or size[0] < 0.17 or not round_(low, high) or len(p) < 20:
            continue
        inside = any((middle[1:] > a[1:]).all() and (middle[1:] < b[1:]).all() and middle[0] > a[0] and middle[0] < b[0] for a, b in belts)
        if inside or (abs(low[1]) < 0.06 and not belts):
            wheels.append((*middle, radius, size[0] / 2))
    # A hub that somebody made alone lies in the middle of its wheel.
    wheels = [w for w in sorted(wheels, key=lambda w: -w[3]) if not any(v is not w and v[3] > w[3] + 0.02 and abs(v[1] - w[1]) + abs(v[2] - w[2]) < 0.1 for v in wheels)]
    wheels = sorted({(round(w[1], 1), round(w[2], 1)): w for w in wheels}.values(), key=lambda w: w[2])
    assert len(wheels) <= 24, name
    count = [0, 0, 0, 0]
    for level, ((place, extra, _), parts) in enumerate(zip(levels, cut)):
        for p, area in parts:
            own = extra[p, 0].max()
            at = place[p]
            low, high = at.min(0), at.max(0)
            size = high - low
            if own > 1.5 or extra[p, 0].min() != own:
                continue
            if name in HANGS and own == 1 and HANGS[name](low, high):
                extra[p, 0] = 100 + np.clip(PIVOT[name] - at[:, 1], 0, 5)
                count[3] += 1
                continue
            if size[1] > 0.7 and max(size[0], size[2]) < size[1] * 0.6 and area / size[1] / 6.28 < 0.02:
                extra[p, 0] = (80 if own else 64) + np.clip(at[:, 1] - low[1], 0, 12)
                count[2] += 1
                continue
            if own:
                continue
            middle = abs((low[0] + high[0]) / 2)
            if low[0] * high[0] <= 0 and size[0] > 0.01:
                continue
            for n, (x, y, z, radius, half) in enumerate(wheels):
                if np.hypot(at[:, 1] - y, at[:, 2] - z).max() < radius * 1.05 + 0.03 and abs(middle - x) < half + 0.12 and size[0] < 2 * half + 0.1:
                    extra[p, 0] = 20 + n
                    count[0] += 1
                    break
            else:
                aside = np.abs(at[:, 0])
                if any(aside.min() > a[0] - 0.06 and aside.max() < b[0] + 0.06 and (low[1:] > a[1:] - 0.06).all() and (high[1:] < b[1:] + 0.06).all() for a, b in belts):
                    extra[p, 0] = 50
                    count[1] += 1
    return blob, wheels, belts, count


def main():
    asked = sys.argv[1:]
    lines = {}
    if TABLE.exists():
        lines = {m[1]: m[0] for m in re.finditer(r'^        \["([a-z-]+)"\] = .*$', TABLE.read_text(encoding="utf-8"), re.M)}
    for name in asked or vehicles():
        if not (UNITS / f"{name}.glb").exists():
            continue
        blob, wheels, belts, count = find(name)
        (UNITS / f"{name}.glb").write_bytes(blob)
        # Who has wheels alone steers with those before the middle, most with the first.
        first = max([w[2] for w in wheels], default=1)
        turns = lambda z: 0 if belts or z < 0.15 * first else z / first
        number = lambda v: f"{v:.2f}".rstrip("0").rstrip(".") + ("f" if "." in f"{v:.2f}".rstrip("0").rstrip(".") else "")
        width = np.mean([(a[0] + b[0]) / 2 for a, b in belts]) if belts else np.mean([w[0] for w in wheels]) if wheels else 0
        wheel = ", ".join(f"new({number(x)}, {number(y)}, {number(z)}, {number(r)}, {number(turns(z))})" for x, y, z, r, _ in wheels)
        lines[name] = f'        ["{name}"] = new({number(width)}, {"true" if belts else "false"}, [{wheel}]),'
        print(f"{name:18} {len(wheels):2} wheels on each side, {len(belts)} belts; pieces: {count[0]} of wheels, {count[1]} of belts, {count[2]} aerials, {count[3]} hang")
    TABLE.write_text("""namespace TidebreakWars.Game;

// Written by tools/blender/rolls.py. Do not change it by hand.
public partial class UnitModels
{
    private static readonly Dictionary<string, Rolls> _rolls = new()
    {
""" + "\n".join(lines[n] for n in sorted(lines)) + "\n    };\n}\n", encoding="utf-8")


if __name__ == "__main__":
    main()
