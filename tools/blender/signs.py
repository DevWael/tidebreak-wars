#!/usr/bin/env python3
"""The signs on a machine become a mesh of their own, "signs", beside level0 to level3:

    python3 tools/blender/signs.py mule chameleon     the last step after make.py, rolls.py and limbs.py
    python3 tools/blender/signs.py                     all that have signs

A sign lets the paint below it through, and for that its shader throws points away. If the whole machine wore that shader, an Apple card would draw
all of it that is hidden, too. So only the signs wear it, a few hundred triangles that are drawn from near: game/UnitModels.Skin.cs.
Doing it twice changes nothing."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from pack_models import OUT, read, read_glb, write_glb  # noqa: E402


def taken(mesh, mine):
    place, normal, uv, extra, faces = mesh
    used, index = np.unique(faces.reshape(-1, 3)[mine], return_inverse=True)
    return [place[used], normal[used], uv[used], extra[used], index.reshape(-1).astype("<u4")]


def split(path):
    gltf, blob = read_glb(path)
    levels, signs = [], None
    for shape in gltf["meshes"]:
        if shape["name"] == "signs":
            return None
        one = shape["primitives"][0]
        if "TEXCOORD_1" not in one["attributes"]:
            return None
        mesh = [read(gltf, blob, one["attributes"][a]) for a in ("POSITION", "NORMAL", "TEXCOORD_0", "TEXCOORD_1")] + [read(gltf, blob, one["indices"]).astype("<u4").reshape(-1)]
        told = mesh[3][:, 1] * 32
        if np.abs(told - np.round(told)).max() > 0.01 or not (np.round(told % 16) == 1).any():    # soldiers keep something else there
            return None
        code = np.round(mesh[3][:, 1] % 0.5 * 32)[mesh[4].reshape(-1, 3)[:, 0]]
        sign = (code > 12) & (code < 16)
        if sign.any() and signs is None:
            signs = taken(mesh, sign)
        levels.append((int(shape["name"][-1]), taken(mesh, ~sign) if sign.any() else mesh))
    if signs is None:
        return None
    write_glb(path, levels, True, signs)
    return len(signs[4]) // 3


if __name__ == "__main__":
    for path in [OUT / "units" / f"{name}.glb" for name in sys.argv[1:]] or sorted((OUT / "units").glob("*.glb")):
        many = split(path)
        if many or len(sys.argv) > 1:
            print(f"{path.stem:20}{many or 'no'} triangles of signs")
