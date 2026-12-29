#!/usr/bin/env python3
"""Takes levels of detail out of the models that are the same as the next one, byte for byte.

  tools/same_levels.py            says which models hold one twice, and ends with 1 when there are any
  tools/same_levels.py --remove   takes the first of the two out of the file

A model without level 1 shows level 2 there, one without level 4 shows level 3: UnitModels.LoadLevels gives back the same
shape at both places. So nothing changes on the screen, and the download and the memory of the graphics card have it once.
tools/pack_models.py and tools/make_models.py do the same before they write a file.
"""
import json
import struct
import sys
from pathlib import Path

ASSETS = Path(__file__).resolve().parent.parent / "game/assets"
SIZE = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def needless(shapes):
    """The numbers of the levels that can go. shapes: what each level looks like, by number. Levels are looked at from the coarsest on, as the game fills them."""
    gone = {4} if 3 in shapes and shapes.get(4) == shapes[3] else set()
    return gone | {n for n in shapes if n < 3 and shapes.get(n + 1) == shapes[n]}


def read(path):
    data = path.read_bytes()
    size, = struct.unpack_from("<I", data, 12)
    return json.loads(data[20:20 + size]), data[28 + size:]


def raw(gltf, blob, number):
    """What an accessor says, without where it lies."""
    a = gltf["accessors"][number]
    view = gltf["bufferViews"][a["bufferView"]]
    wide = SIZE[a["componentType"]] * WIDE[a["type"]]
    assert view.get("byteStride", wide) == wide and "sparse" not in a, "a form that this tool does not know"
    at = view.get("byteOffset", 0) + a.get("byteOffset", 0)
    return a["componentType"], a["type"], a["count"], a.get("normalized", False), blob[at:at + a["count"] * wide]


def shape(gltf, blob, node):
    mesh = gltf["meshes"][node["mesh"]]
    parts = [({k: raw(gltf, blob, v) for k, v in p["attributes"].items()}, raw(gltf, blob, p["indices"]), p.get("material"), p.get("mode", 4), {k: v for k, v in p.items() if k not in ("attributes", "indices", "material", "mode")})
             for p in mesh["primitives"]]
    return parts, {k: v for k, v in node.items() if k not in ("name", "mesh")}, {k: v for k, v in mesh.items() if k not in ("name", "primitives")}


def levels(gltf):
    """The nodes of a model by the number of their level, or nothing when it is built in another way."""
    found = {int(n["name"][-1]): n for n in gltf["nodes"] if "mesh" in n and n["name"][:5] == "level" and n["name"][5:].isdigit()}
    return found if len(found) == len(gltf["nodes"]) == len(gltf["meshes"]) else {}


def without(gltf, blob, gone):
    """The file anew with the other levels only."""
    keep = [n for n in gltf["nodes"] if int(n["name"][-1]) not in gone]
    new = {**gltf, "nodes": [], "meshes": [], "accessors": [], "bufferViews": [], "scenes": [{**gltf["scenes"][0], "nodes": list(range(len(keep)))}]}
    out = bytearray()

    def take(number):
        a = gltf["accessors"][number]
        view, data = gltf["bufferViews"][a["bufferView"]], raw(gltf, blob, number)[4]
        out.extend(b"\0" * (-len(out) % 4))
        new["bufferViews"].append({**view, "byteOffset": len(out), "byteLength": len(data)})
        new["accessors"].append({k: v for k, v in a.items() if k != "byteOffset"} | {"bufferView": len(new["bufferViews"]) - 1})
        out.extend(data)
        return len(new["accessors"]) - 1

    for node in keep:
        mesh = gltf["meshes"][node["mesh"]]
        parts = [{**p, "attributes": {k: take(v) for k, v in p["attributes"].items()}, "indices": take(p["indices"])} for p in mesh["primitives"]]
        new["meshes"].append({**mesh, "primitives": parts})
        new["nodes"].append({**node, "mesh": len(new["meshes"]) - 1})
    out.extend(b"\0" * (-len(out) % 4))
    new["buffers"] = [{"byteLength": len(out)}]
    head = json.dumps(new, separators=(",", ":")).encode()
    head += b" " * (-len(head) % 4)
    return struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(out)) + struct.pack("<I4s", len(head), b"JSON") + head + struct.pack("<I4s", len(out), b"BIN\0") + bytes(out)


def main():
    files = twice = before = after = 0
    for path in sorted(ASSETS.rglob("*.glb")):
        gltf, blob = read(path)
        nodes = levels(gltf)
        shapes = {n: shape(gltf, blob, node) for n, node in nodes.items()}
        gone = needless(shapes)
        if not gone:
            continue
        new = without(gltf, blob, gone)
        after_, blob_ = read_bytes(new)
        kept = {n: shape(after_, blob_, node) for n, node in levels(after_).items()}
        assert kept == {n: s for n, s in shapes.items() if n not in gone}, f"{path}: the other levels have changed"
        files, twice, before, after = files + 1, twice + len(gone), before + path.stat().st_size, after + len(new)
        print(f"{path.relative_to(ASSETS)}: level {', '.join(map(str, sorted(gone)))} of {', '.join(map(str, sorted(nodes)))}")
        if "--remove" in sys.argv:
            path.write_bytes(new)
    print(f"{twice} levels in {files} models are there twice: {before:,} -> {after:,} bytes{', taken out' if '--remove' in sys.argv and twice else ''}")
    return 1 if twice and "--remove" not in sys.argv else 0


def read_bytes(data):
    size, = struct.unpack_from("<I", data, 12)
    return json.loads(data[20:20 + size]), data[28 + size:]


if __name__ == "__main__":
    sys.exit(main())
