#!/usr/bin/env python3
"""Says which missile under a wing leaves with which shot, so that one that was fired is gone: docs/light-and-fire.md.

    python3 tools/blender/stores.py [NAME ...]      without a name all of STORES. Only needs numpy. Afterwards import the project once
    python3 tools/blender/stores.py --list NAME     the long pieces of a model, to find the place of a new one

Like rolls.py and limbs.py it writes into the finished file which corners belong together. After make.py has made one of these models again, run it again. Twice changes nothing.
UV2.x of a corner: 130 + n for what leaves with shot n, counted from 0. The pylon stays. game/UnitModels.Stores.cs gets the places.
There are as many as the jet has shots in data/game/units.csv, because the number that is left must be true. Lengths are in m of the file, +Z is ahead, +X is left.
"""
import csv
import json
import struct
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from rolls import ROOT, UNITS, pieces, read  # noqa: E402

TABLE = ROOT / "game/UnitModels.Stores.cs"
# name: for each shot the middle of what leaves with it. Two in one shot: each aircraft of a pair drops two.
STORES = {
    "kestrel": [[(5.24, 0.10, -1.60)], [(-5.24, 0.10, -1.60)], [(3.90, -0.24, -0.65)], [(-3.90, -0.24, -0.65)], [(2.60, -0.30, 0.30)], [(-2.60, -0.30, 0.30)]],
    "comet": [[(3.16, -0.76, -0.38)], [(-3.16, -0.76, -0.38)], [(2.16, -0.74, 0.67)], [(-2.16, -0.74, 0.67)], [(0.0, -1.42, 0.67)]],
    "swallow": [[(2.55, -0.04, 0.95)], [(-2.55, -0.04, 0.95)], [(1.55, -0.10, 1.05)], [(-1.55, -0.10, 1.05)], [(0.0, -0.62, 0.55)]],
    "wren": [[(0.82, -0.10, 0.23)], [(-0.82, -0.10, 0.23)]],
    "night-crane": [[(2.0, -0.72, 0.62), (-2.0, -0.72, 0.62)], [(1.2, -0.72, 0.62), (-1.2, -0.72, 0.62)]],
    "arrow": [[(0.0, -0.42, 0.90)]],
}
# One more than the model was made with: everything in the box, and how far from there it hangs. With its pylon.
COPIES = {"comet": (((1.85, -1.05, -0.75), (2.48, -0.36, 2.10)), (-2.16, -0.68, 0.0))}
KINDS = {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1", 5120: "i1", 5122: "<i2"}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def copied(name):
    """Hangs the one that is missing, if it does not hang there yet."""
    path = UNITS / f"{name}.glb"
    blob = path.read_bytes()
    long = struct.unpack("<I", blob[12:16])[0]
    head, data = json.loads(blob[20:20 + long]), blob[28 + long:]
    (low, high), by = COPIES[name]

    def get(n):
        a = head["accessors"][n]
        v = head["bufferViews"][a["bufferView"]]
        kind, wide, start = np.dtype(KINDS[a["componentType"]]), WIDE[a["type"]], v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.ndarray((a["count"], wide), kind, data, start, (v.get("byteStride", kind.itemsize * wide), kind.itemsize)).copy()
    new = {}
    for mesh in head["meshes"]:
        (one,) = mesh["primitives"]
        place, faces = get(one["attributes"]["POSITION"]), get(one["indices"]).astype(int).reshape(-1, 3)
        parts = [p for p, _ in pieces(place, faces)]
        if any(np.allclose((place[p].min(0) + place[p].max(0)) / 2, STORES[name][-1][0], atol=0.06) for p in parts):
            return
        take = [p for p in parts if (place[p].min(0) > low).all() and (place[p].max(0) < high).all()]
        if not take:
            continue
        take = np.sort(np.concatenate(take))
        number = np.full(len(place), -1)
        number[take] = np.arange(len(take)) + len(place)
        for what, n in one["attributes"].items():
            old = get(n)
            new[n] = np.concatenate([old, old[take] + np.array(by, old.dtype) if what == "POSITION" else old[take]])
        more = number[faces[(number[faces] >= 0).all(1)]]
        new[one["indices"]] = np.concatenate([faces, more]).reshape(-1, 1)
        print(f"  {name}: {len(take)} corners more")
    # The file anew: one view for each list.
    out, views = bytearray(), []
    images = {i["bufferView"] for i in head.get("images", []) if "bufferView" in i}
    assert not images, "pictures in the file"
    for n, a in enumerate(head["accessors"]):
        values = new.get(n, get(n))
        kind = KINDS[a["componentType"]]
        if values.max() > 65535 and kind == "<u2":
            kind, a["componentType"] = "<u4", 5125
        out += b"\0" * (-len(out) % 4)
        raw = values.astype(kind).tobytes()
        views.append({"buffer": 0, "byteOffset": len(out), "byteLength": len(raw)} | {k: v for k, v in head["bufferViews"][a["bufferView"]].items() if k == "target"})
        out += raw
        a.pop("byteOffset", None)
        a["bufferView"], a["count"] = n, len(values)
        if "min" in a:
            a["min"], a["max"] = values.min(0).tolist(), values.max(0).tolist()
    out += b"\0" * (-len(out) % 4)
    head["bufferViews"], head["buffers"] = views, [{"byteLength": len(out)}]
    text = json.dumps(head, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<4sIII4s", b"glTF", 2, 28 + len(text) + len(out), len(text), b"JSON") + text + struct.pack("<I4s", len(out), b"BIN\0") + out)


def tag(name):
    if name in COPIES:
        copied(name)
    blob, levels = read(UNITS / f"{name}.glb")
    found = []
    for place, extra, faces in levels:
        extra[:, 0] = np.where(extra[:, 0] > 129.5, 0, extra[:, 0])
        count = 0
        boxes = [(p, place[p].min(0), place[p].max(0)) for p, _ in pieces(place, faces)]
        for n, shot in enumerate(STORES[name]):
            for middle in shot:
                # The body: as long and thin as a missile, in this place.
                body = [(low, high) for _, low, high in boxes if (abs((low + high) / 2 - middle) < (0.09, 0.09, 0.4)).all() and 0.9 < (high - low)[2] < 3 and (high - low)[:2].max() < 0.60]
                if not body:
                    continue
                low_, high_ = max(body, key=lambda b: (b[1] - b[0])[:2].max())
                around = (high_ - low_)[:2].max() * 1.35 + 0.05
                for p, low, high in boxes:
                    # Everything close around it belongs to it, such as fins and bands that were made alone. What is long and lies above it is the pylon.
                    close = (low[:2] > np.array(middle)[:2] - around).all() and (high[:2] < np.array(middle)[:2] + around).all() and low[2] > low_[2] - 0.5 and high[2] < high_[2] + 0.5
                    if close and not (low[1] > middle[1] + 0.03 and (high - low)[2] > 0.55):
                        extra[p, 0] = 130 + n
                        count += 1
        found.append(count)
    (UNITS / f"{name}.glb").write_bytes(blob)
    print(f"{name}: {len(STORES[name])} shots, pieces in each level {found}")


def table():
    with open(ROOT / "data/game/units.csv", encoding="utf-8") as file:
        ammo = {r["model"]: int(next((t[5:] for t in r["traits"].split() if t.startswith("ammo=")), 0)) for r in csv.DictReader(file)}
    for name, shots in STORES.items():
        assert ammo[name] == len(shots), f"{name} has {ammo[name]} shots and {len(shots)} things under its wings"
    number = lambda v: f"{v:g}" + ("f" if v != int(v) else "")
    rows = "\n".join(f'        ["{name}"] = [{", ".join("new(" + ", ".join(number(v) for v in shot[0]) + ")" for shot in shots)}],' for name, shots in sorted(STORES.items()))
    TABLE.write_text(f"""using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/stores.py. Do not change it by hand.
public partial class UnitModels
{{
    /// <summary>What hangs under the wings of a jet: where the missile of each of its shots is, the first one first.</summary>
    private static readonly Dictionary<string, Vector3[]> _stores = new()
    {{
{rows}
    }};
}}
""", encoding="utf-8")


def show(name):
    place, _, faces = read(UNITS / f"{name}.glb")[1][0]
    for p, _ in pieces(place, faces):
        low, high = place[p].min(0), place[p].max(0)
        if (high - low)[2] > 2.2 * (high - low)[:2].max() and (high - low)[2] > 0.5:
            print(len(p), "middle", np.round((low + high) / 2, 2), "size", np.round(high - low, 2))


if __name__ == "__main__":
    if sys.argv[1:2] == ["--list"]:
        show(sys.argv[2])
    else:
        for one in sys.argv[1:] or STORES:
            tag(one)
        table()
