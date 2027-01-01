#!/usr/bin/env python3
"""Gives aircraft what moves in the air: ailerons, flaps, elevators, rudders, and the head and claws of a bird. docs/sky-alive.md

    python3 tools/blender/surfaces.py [NAME ...]      without a name all of SURFACES. Only needs numpy. Afterwards import the project once

Like limbs.py it writes into the finished file which corners belong together. But a wing is one skin, so this cuts it first: along the hinge
and at both ends. Only the two finest levels have such parts. It wants the file as make.py left it, and leaves one alone that is cut already:
to change a part, first `git checkout` the file from before.
UV2.x of a corner: 110 + n for part n. game/UnitModels.Surfaces.cs gets the hinges. Lengths are in m of the file, +Z is ahead, +X is left.
"""
import json
import struct
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from rolls import ROOT, UNITS  # noqa: E402

TABLE = ROOT / "game/UnitModels.Surfaces.cs"
ROLL, NOSE, OPEN, HEAD, LEG = 4, 5, 6, 7, 8       # what moves it: leaning, the nose up and down, 0 to 1 for flaps and claws, looking aside, and a leg that folds back with what hangs on it
KINDS = {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1", 5120: "i1", 5122: "<i2"}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
ALL = 99


def strip(x0, z0, x1, z1, far, by, behind=3.0, y=(-ALL, ALL)):
    """What lies behind a line across a wing, and the same on the other wing. far: degrees, down is above 0."""
    out = []
    for side in (1, -1):
        a, b = np.array([side * x0, 0, z0]), np.array([side * x1, 0, z1])
        way = (b - a) / np.linalg.norm(b - a) * side         # so that the same turn goes down on both
        out.append(dict(x=sorted((side * x0, side * x1)), y=y, line=(z0, (z1 - z0) / (x1 - x0)), behind=behind, hinge=a, way=way, far=-far * (side if by == ROLL else 1), by=by))
    return out


def box(x, y, z, hinge, way, far, by, whole=False):
    """Everything between these planes. whole: only pieces that lie wholly in it, and nothing is cut."""
    return [dict(x=x, y=y, z=z, hinge=np.array(hinge, float), way=np.array(way, float) / np.linalg.norm(way), far=far, by=by, whole=whole)]


X, Y = (1, 0, 0), (0, 1, 0)


def tail(x0, x1, z0, z1, at, far=22, y=(-ALL, ALL)):
    """Both halves of a tail plane turn around one line."""
    one = box((x0, x1), y, (z0, z1), (0, 0, at), X, far, NOSE)[0]
    return [one | dict(both=True)]


def fins(x0, x1, y0, y1, z0, z1, at, far=20):
    return [d for s in (1, -1) for d in box(sorted((s * x0, s * x1)), (y0, y1), (z0, z1), (s * (x0 + x1) / 2, y0, at), Y, far, ROLL)]


# The swing of the whole wing: where it begins beside the hull, where its tip is, how far the tip goes up in m, and how far the one goes up when the other goes down.
SURFACES = {
    "kestrel": (strip(3.35, -1.98, 5.06, -2.02, 24, ROLL, 0.8) + strip(1.55, -2.02, 3.3, -2.0, 30, OPEN, 0.85, (-0.3, 0.3)) + tail(1.25, 3.2, -4.9, -3.3, -4.0, y=(-0.3, 0.36)) + fins(1.05, 2.0, 0.52, 2.2, -4.6, -3.85, -3.85)[:2], (1.5, 5.2, 0.16, 0.02)),
    "nightjar": (strip(5.6, -2.28, 8.2, -2.82, 22, ROLL, 1.0) + strip(3.25, -1.88, 5.5, -2.26, 28, OPEN, 0.9, (-0.3, 0.3)) + fins(1.9, 2.95, 0.30, 1.9, -3.3, -2.5, -2.5), (2.8, 8.5, 0.50, 0.05)),
    "ghost": (strip(5.6, -1.72, 8.4, -2.42, 22, ROLL, 1.1), (3.5, 8.6, 0.42, 0.05)),
    "comet": (strip(2.72, -2.10, 3.82, -2.02, 22, ROLL, 0.9) + strip(1.5, -2.35, 2.55, -2.20, 30, OPEN, 0.9, (-0.9, 0.3)) + tail(1.25, 2.9, -6.0, -5.05, -5.05, y=(-0.3, 0.7)) + box((-0.2, 0.2), (1.62, 3.25), (-6.0, -4.72), (0, 1.6, -4.72), Y, 20, ROLL), (1.4, 3.9, 0.09, 0.02)),
    "arrow": (strip(2.05, -6.15, 4.0, -6.75, 20, ROLL, 1.0), (1.8, 4.1, 0.12, 0.02)),
    "swallow": (tail(0.10, 2.0, -7.0, -3.95, -3.95, 16), (1.0, 6.1, 0.62, 0.20)),
    "night-owl": (tail(0.0, 1.0, -4.0, -3.02, -3.02, 20), (1.5, 7.0, 0.66, 0.16)),
    "blizzard": (strip(5.05, -1.20, 7.35, -1.16, 22, ROLL, 2.0) + strip(2.2, -1.48, 3.85, -1.40, 30, OPEN, 0.9, (0.1, 1.2)) + tail(0.5, 2.8, -7.6, -6.25, -6.25, y=(0.1, 0.9)) + box((-0.14, 0.14), (0.95, 3.1), (-7.3, -6.15), (0, 1, -6.15), Y, 18, ROLL), (1.2, 7.5, 0.34, 0.03)),
    "night-crane": (strip(2.0, 0.38, 4.7, 0.38, 20, ROLL, 0.8) + tail(0.14, 1.8, -4.5, -3.86, -3.86) + box((-0.12, 0.12), (0.4, 1.7), (-4.8, -3.86), (0, 0.5, -3.86), Y, 24, ROLL), (1.0, 5.0, 0.08, 0.02)),
    "cloudbreaker": (strip(6.75, 0.42, 9.3, 0.50, 20, ROLL, 0.9) + strip(3.6, -0.08, 5.35, 0.14, 30, OPEN, 0.8, (0.8, 1.9)) + tail(0.55, 2.98, -9.0, -8.12, -8.12) + fins(3.0, 3.3, 0.3, 3.3, -9.0, -8.05, -8.05), (2.0, 9.6, 0.48, 0.03)),
    "solar-ibis": (tail(0.0, 1.4, -6.2, -4.72, -4.72, 18), (1.2, 11.8, 1.9, 0.26)),
    "lammergeier": (box((-0.8, 0.8), (-1.0, 1.1), (4.58, 5.8), (0, 0.5, 4.62), Y, 26, HEAD)
                    + box((-1.4, 1.4), (-2.4, -1.33), (0.16, 1.5), (0, -1.32, 0.16), X, 46, OPEN) + box((-1.4, 1.4), (-2.4, -1.33), (-1.2, 0.16), (0, -1.32, 0.16), X, -46, OPEN)
                    + box((-1.4, 1.4), (-1.34, -0.50), (-0.3, 0.75), (0, -0.50, 0.30), X, 78, LEG)
                    + tail(0.0, 1.2, -5.4, -3.6, -3.6, 20), (0.9, 5.0, 1.25, 0.34)),
    "zeppelin": (tail(1.0, 9.0, -22.4, -20.12, -20.12, 20, y=(0.3, 2.0)) + box((-0.5, 0.5), (2.3, 12), (-22.4, -20.12), (0, 0, -20.12), Y, 24, ROLL) + box((-0.5, 0.5), (-10, -0.1), (-22.4, -20.12), (0, 0, -20.12), Y, 24, ROLL), (0, 0, 0, 0)),
    "simurgh": (box((-1.6, 1.6), (-0.5, 3.4), (4.75, 7.5), (0, 0.9, 4.75), Y, 24, HEAD) + tail(0.0, 4.0, -8.6, -3.75, -3.75, 16), (0, 0, 0, 0)),
    "storm-glider": ([], (1.0, 5.2, 0.34, 0.06)),
    "wren": ([], (0.5, 1.6, 0.05, 0.02)),
}


def load(path):
    blob = path.read_bytes()
    long = struct.unpack("<I", blob[12:16])[0]
    head, data = json.loads(blob[20:20 + long]), blob[28 + long:]

    def get(n):
        a = head["accessors"][n]
        v = head["bufferViews"][a["bufferView"]]
        kind, wide, start = np.dtype(KINDS[a["componentType"]]), WIDE[a["type"]], v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.ndarray((a["count"], wide), kind, data, start, (v.get("byteStride", kind.itemsize * wide), kind.itemsize)).copy()
    return head, get


def save(path, head, get, new):
    out, views = bytearray(), []
    assert not [i for i in head.get("images", []) if "bufferView" in i], "pictures in the file"
    for n, a in enumerate(head["accessors"]):
        values = new.get(n)
        values = get(n) if values is None else values
        kind = KINDS[a["componentType"]]
        if kind == "<u2" and values.max() > 65535:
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


def planes(part):
    """Inside is where all of these are above 0."""
    out = []
    if part.get("both"):
        pass
    else:
        out += [lambda p, a=part["x"][0]: p[:, 0] - a, lambda p, b=part["x"][1]: b - p[:, 0]]
    if part["y"][0] > -ALL:
        out += [lambda p, a=part["y"][0]: p[:, 1] - a]
    if part["y"][1] < ALL:
        out += [lambda p, b=part["y"][1]: b - p[:, 1]]
    if "line" in part:
        z0, slope = part["line"]
        x0 = abs(part["hinge"][0])
        out += [lambda p: z0 + slope * (np.abs(p[:, 0]) - x0) - p[:, 2]]
        out += [lambda p: p[:, 2] - (z0 + slope * (np.abs(p[:, 0]) - x0) - part["behind"])]
    else:
        out += [lambda p, a=part["z"][0]: p[:, 2] - a, lambda p, b=part["z"][1]: b - p[:, 2]]
    return out


def cut(lists, faces, part, number):
    """Cuts the triangles that lie across the edges of a part, and tags what is inside. lists: for each attribute its values, the place first and the second UV second."""
    place, extra = lists[0], lists[1]
    halves = [part] if not part.get("both") else [{**part, "both": False, "x": (part["x"][0], part["x"][1])}, {**part, "both": False, "x": (-part["x"][1], -part["x"][0])}]
    for half in halves:
        edges = planes(half)
        busy = np.flatnonzero((lists[1][faces[:, 0], 0] < 0.5) | (np.abs(lists[1][faces[:, 0], 0] - 110 - number) < 0.5))
        # Only what touches the part at all is looked at.
        near = np.ones(len(busy), bool)
        for e in edges:
            d = e(lists[0])
            near &= d[faces[busy]].max(1) > 1e-3
        todo = [tuple(f) for f in faces[busy[near]]]
        keep = np.ones(len(faces), bool)
        keep[busy[near]] = False
        outside = []
        for e in edges:
            inside, seen = [], {}
            d = list(e(lists[0]))
            more = [[] for _ in lists]
            base = len(lists[0])

            def middle(a, b):
                if (b, a) in seen or (a, b) in seen:
                    return seen.get((a, b), seen.get((b, a)))
                t = d[a] / (d[a] - d[b])
                for k, values in enumerate(lists):
                    v = values[a] * (1 - t) + values[b] * t
                    if k > 1 and len(v) >= 3:
                        v[:3] = v[:3] / max(np.linalg.norm(v[:3]), 1e-6)
                        if len(v) == 4:
                            v[3] = values[a][3]
                    more[k].append(v)
                seen[a, b] = base + len(more[0]) - 1
                return seen[a, b]
            for f in todo:
                s = [d[c] > 1e-4 for c in f]
                if all(s):
                    inside.append(f)
                elif not any(d[c] > 1e-3 for c in f):
                    outside.append(f)
                else:
                    ins, outs = [], []
                    for n in range(3):
                        a, b = f[n], f[(n + 1) % 3]
                        (ins if s[n] else outs).append(a)
                        if s[n] != s[(n + 1) % 3]:
                            m = middle(a, b)
                            ins.append(m)
                            outs.append(m)
                    inside += [(ins[0], ins[n], ins[n + 1]) for n in range(1, len(ins) - 1)]
                    outside += [(outs[0], outs[n], outs[n + 1]) for n in range(1, len(outs) - 1)]
            if more[0]:
                for k in range(len(lists)):
                    lists[k] = np.concatenate([lists[k], np.array(more[k])])
            todo = inside
        faces = faces[keep]
        if outside:
            faces = np.concatenate([faces, np.array(outside)])
        if not todo:
            continue
        # The part has corners of its own, or the skin would be drawn out at the hinge.
        todo = np.array(todo)
        used = np.unique(todo)
        to = np.zeros(len(lists[0]), int)
        to[used] = np.arange(len(used)) + len(lists[0])
        for k in range(len(lists)):
            lists[k] = np.concatenate([lists[k], lists[k][used]])
        lists[1][-len(used):, 0] = 110 + number
        faces = np.concatenate([faces, to[todo]])
    return lists, faces


def tag(name):
    path = UNITS / f"{name}.glb"
    head, get = load(path)
    parts = SURFACES[name][0]
    new, count = {}, []
    if any((np.abs(get(m["primitives"][0]["attributes"]["TEXCOORD_1"])[:, 0] - 114.5) < 5).any() for m in head["meshes"][:2]):
        print(f"{name:14} is cut already")
        return
    for mesh in head["meshes"][:2]:
        (one,) = mesh["primitives"]
        names = ["POSITION", "TEXCOORD_1"] + [a for a in one["attributes"] if a not in ("POSITION", "TEXCOORD_1")]
        lists = [get(one["attributes"][a]).astype(float) for a in names]
        faces = get(one["indices"]).astype(int).reshape(-1, 3)
        old = len(faces)
        lists[1][np.abs(lists[1][:, 0] - 114.5) < 5, 0] = 0
        for n, part in enumerate(parts):
            lists, faces = cut(lists, faces, part, n)
        used = np.unique(faces)
        to = np.zeros(len(lists[0]), int)
        to[used] = np.arange(len(used))
        for a, values in zip(names, lists):
            new[one["attributes"][a]] = values[used]
        new[one["indices"]] = to[faces].reshape(-1, 1)
        count.append(f"{old} -> {len(faces)} triangles, " + " ".join(str(int((np.abs(lists[1][faces[:, 0], 0] - 110 - n) < 0.5).sum())) for n in range(len(parts))))
    if parts:
        save(path, head, get, new)
    print(f"{name:14}", "; ".join(count))


def number(v):
    text = f"{v:.3f}".rstrip("0").rstrip(".")
    return ("0" if text == "-0" else text) + ("f" if "." in text else "")


def table():
    lines = []
    for name, (parts, swing) in sorted(SURFACES.items()):
        assert len(parts) <= 8 and sum(p["by"] == LEG for p in parts) < 2, name
        made = ", ".join(f"new(new({', '.join(map(number, p['hinge']))}), new({', '.join(map(number, p['way']))}), {number(np.radians(p['far']))}, {p['by']})" for p in parts)
        lines.append(f'        ["{name}"] = new([{made}], new({", ".join(map(number, swing))})),')
    TABLE.write_text("""using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/surfaces.py. Do not change it by hand.
public partial class UnitModels
{
    private static readonly Dictionary<string, Surfaces> _surfaces = new()
    {
""" + "\n".join(lines) + "\n    };\n}\n", encoding="utf-8")


if __name__ == "__main__":
    for one in sys.argv[1:] or SURFACES:
        tag(one)
    table()
