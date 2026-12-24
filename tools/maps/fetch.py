#!/usr/bin/env python3
"""
Downloads the free ground materials (all CC0) that the original asset pack does not have.

    python3 tools/maps/fetch.py FOLDER

Every source and its licence is in docs/sources.md. Files that are there already are not fetched again.
"""
import io
import json
import sys
import urllib.request
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

# From polyhaven.com, all CC0.
POLY = ["aerial_mud_1", "brown_mud_02", "brown_mud_dry", "coast_sand_05", "aerial_beach_01", "aerial_beach_02", "aerial_sand", "grass_ground", "snow_02", "snow_field_aerial",
        "forrest_ground_01", "forest_leaves_02", "forest_ground_04", "asphalt_02", "gravelly_sand", "mud_cracked_dry_03", "dry_mud_field_001", "aerial_beach_03", "coast_sand_01", "coast_sand_02", "brown_mud", "brown_mud_03", "coral_mud_01", "rocky_terrain_02", "sand_01"]
# From ambientcg.com, all CC0.
AMBIENT = ["Ice003", "PavingStones070", "Snow010A", "Ground054", "Ground068", "Grass001", "Grass004", "Ground037", "Ground003"]


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=60).read()


def poly(name, out):
    if (out / f"{name}_rough.jpg").exists():
        return name
    files = json.loads(get(f"https://api.polyhaven.com/files/{name}"))
    for ours, theirs in (("colour", ("Diffuse", "diffuse", "diff")), ("normal", ("nor_gl",)), ("height", ("Displacement", "disp")), ("shade", ("AO", "ao")), ("rough", ("Rough", "rough", "arm"))):
        key = next((k for k in theirs if k in files), None)
        if key:
            (out / f"{name}_{ours}.jpg").write_bytes(get(files[key]["1k"]["jpg"]["url"]))
    return name


def ambient(name, out):
    if (out / f"{name}_rough.jpg").exists():
        return name
    packed = zipfile.ZipFile(io.BytesIO(get(f"https://ambientcg.com/get?file={name}_1K-JPG.zip")))
    for ours, theirs in (("colour", "Color"), ("normal", "NormalGL"), ("height", "Displacement"), ("shade", "AmbientOcclusion"), ("rough", "Roughness")):
        found = [n for n in packed.namelist() if n.endswith(f"_{theirs}.jpg")]
        if found:
            (out / f"{name}_{ours}.jpg").write_bytes(packed.read(found[0]))
    return name


if __name__ == "__main__":
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    with ThreadPoolExecutor(6) as pool:
        for job in [pool.submit(poly, n, out) for n in POLY] + [pool.submit(ambient, n, out) for n in AMBIENT]:
            try:
                print(job.result())
            except Exception as wrong:
                print("FAILED", wrong)
