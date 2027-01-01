#!/usr/bin/env python3
"""Finds what shines on every vehicle, ship, aircraft and soldier (head lamps, great lamps, suns, fires) in its model and its paint, and writes where it is:
game/assets/units/places.lamps. And what shines on the turning parts of buildings, which tools/building_lamps.py leaves out: game/assets/buildings/turning.lamps.
  tools/unit_lamps.py [NAME ...]     Run it again after a change to a model. At night each of them lights what is before it: game/Battle.Lamps.cs, docs/light-and-fire.md."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
sys.path.insert(0, str(Path(__file__).resolve().parent))
from building_lamps import read
ASSETS = Path(__file__).resolve().parent.parent / "game/assets"
MOST = 6 # lamps of one model

def lamps(folder, name):
    if not (folder / f"{name}_colour.webp").exists(): return []
    at, uv, more, faces = read(folder / f"{name}.glb")
    paint = np.asarray(Image.open(folder / f"{name}_colour.webp").convert("RGBA"), float) / 255
    high, wide = paint.shape[:2]
    part = np.round(more[faces[:, 0], 0]) if more is not None else np.zeros(len(faces))
    a, b, c = (at[faces[:, n]] for n in range(3))
    way = np.cross(c - a, b - a); area = np.linalg.norm(way, axis=1) / 2
    normal = -way / np.maximum(np.linalg.norm(way, axis=1, keepdims=True), 1e-9)
    found = []
    for u, v, w in ((1/3, 1/3, 1/3), (.6, .2, .2), (.2, .6, .2), (.2, .2, .6)):
        spot = u * uv[faces[:, 0]] + v * uv[faces[:, 1]] + w * uv[faces[:, 2]]
        colour = paint[np.clip((spot[:, 1] % 1 * high).astype(int), 0, high - 1), np.clip((spot[:, 0] % 1 * wide).astype(int), 0, wide - 1)]
        lit = (colour[:, 3] > 0.10) & (area > 1e-5)
        if folder.name == "buildings": lit &= part > 0
        found.append(np.column_stack([u * a + v * b + w * c, normal, (colour[:, :3] ** 2.2) * colour[:, 3:4], area * colour[:, 3] / 4, part])[lit])
    found = np.concatenate(found)
    if not len(found): return []
    size = np.ptp(at, axis=0).max()
    groups, reach = [], max(0.35, size / 9)
    for one in found[np.argsort(-found[:, 9])]:
        for g in groups:
            if g["part"] == one[10] and np.linalg.norm(g["at"] - one[:3]) < reach: break
        else: groups.append(g := {"at": one[:3], "part": one[10], "rows": []})
        g["rows"].append(one)
    out = []
    for g in groups:
        rows = np.array(g["rows"]); much = rows[:, 9:10]; whole = much.sum()
        place, facing, colour = ((rows[:, k:k + 3] * much).sum(0) / whole for k in (0, 3, 6))
        out.append((whole ** 0.6 * (0.3 + colour.max()), int(g["part"]), place, facing, colour / max(colour.max(), 1e-6), whole))
    best = sorted(out, key=lambda o: -o[0])[:MOST]
    return [(name, part, *(round(float(n), 2) for n in (*place, *facing, *colour)), round(float(area), 3)) for power, part, place, facing, colour, area in best if power > 0.12 * best[0][0]]

if __name__ == "__main__":
    only = [a for a in sys.argv[1:] if not a.startswith("--")]
    for folder, file in ((ASSETS / "units", "places.lamps"), (ASSETS / "buildings", "turning.lamps")):
        names = [n for n in only if (folder / f"{n}.glb").exists()] or ([] if only else sorted(p.stem for p in folder.glob("*.glb")))
        if not names: continue
        old = [l for l in (folder / file).read_text().splitlines()[1:] if l.split(",")[0] not in names] if (folder / file).exists() else []
        new = [",".join(map(str, row)) for name in names for row in lamps(folder, name)]
        (folder / file).write_text("\n".join(["model,part,x,y,z,facing_x,facing_y,facing_z,red,green,blue,area", *sorted(old + new, key=lambda l: l.split(",")[0])]) + "\n")
        print(f"{len(new)} lamps on {len(names)} {folder.name}")
