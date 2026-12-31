#!/usr/bin/env python3
"""Pictures of the great moments for the wiki: each big weapon at work, both giants when they wake, and the powers of a commander.

    python3 tools/wiki_moments.py [NAME ...] [--jobs=3]

Writes wiki/images/NAME.webp. The moments are those of game/GreatRow.cs and tools/great.txt. Each is played with three times,
and PICK says which of them is the picture; all three stay in /tmp/wiki-moments/NAME. It needs the same as tools/stage.sh."""
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT, WORK = ROOT / "wiki/images", Path("/tmp/wiki-moments")
# Name: options, seconds after the blow, which of them (from 0).
MOMENTS = {
    "strike-missile-silo": ("--moment=strike:missile-silo --seed=4", "0.5,1.2,3", 1),
    "strike-orbital-hammer": ("--moment=strike:orbital-hammer", "0.6,2,4", 2),
    "strike-strike-submarine": ("--moment=strike:strike-submarine", "0.6,1.6,3.1", 2),
    "strike-thunder-gun": ("--moment=strike:thunder-gun", "1.8,3.6,9", 1),
    "strike-sunflower": ("--moment=strike:sunflower", "1,4,8", 1),
    "strike-monsoon": ("--moment=strike:monsoon", "3,6,12", 0),
    "strike-tsar-bomb": ("--moment=strike:tsar-bomb", "0.5,1.2,3", 1),
    "strike-dragon-rain": ("--moment=strike:dragon-rain", "2,5,8", 2),
    "strike-high-dam": ("--moment=strike:high-dam --map=Wadden_Sea --minute=12.5", "2.5,4,6", 1),
    "strike-ash-storm": ("--moment=strike:ash-storm", "4,6,9", 1),
    "strike-thousand-wings": ("--moment=strike:thousand-wings", "3,6,10", 2),
    "giant-longlight": ("--moment=giant:longlight", "5,6.5,8.9", 1),
    "giant-domna": ("--moment=giant:domna", "5,6.5,9", 1),
}
# A scene of tools/stage.sh: smoke before the enemy, and a repair drop on the tanks that come.
SCENES = {
    "scene-powers": ["bulwark,1,232,244,1,100,0,20;bulwark,1,230,256,1,100,0,20;mule,1,236,236,1,100,0,20;halberd,0,280,264,1,60,0,200;halberd,0,286,276,1,50,0,200;halberd,0,292,262,1,70,0,200;missile-team,0,276,272,1,100,0,200", "6,264,262,75,scene-powers", "1280x720",
                     "--calm", "--powers", "--uses=Smoke,0,248,254,1;Repair,0,284,268,3", "--quality=High", "--sun=34,62,fff0d8,3.2,2c5f92,cfe0e6", "--level=0", "--tide=40"],
}


def scene(name):
    # Without a camera of its own the stage does not close by itself after its picture, so it gets little time.
    folder = WORK / name
    folder.mkdir(parents=True, exist_ok=True)
    with open(folder / "log.txt", "w") as log:
        subprocess.run([str(ROOT / "tools/stage.sh"), str(folder), *SCENES[name]], env={**os.environ, "LIMIT": "100"}, stdout=log, stderr=log)
    if not (folder / f"{name}.png").exists():
        return f"MISSING {name}, see {folder}/log.txt"
    Image.open(folder / f"{name}.png").convert("RGB").save(OUT / f"{name}.webp", quality=80, method=6)
    return name


def play(name):
    if name in SCENES:
        return scene(name)
    options, ages, pick = MOMENTS[name]
    folder = WORK / name
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob("*.png"):
        old.unlink()
    command = ["xvfb-run", "-a", "-s", "-screen 0 1280x720x24", "timeout", "-k", "5", "900", os.environ["GODOT"], "--path", str(ROOT / "game"), "--audio-driver", "Dummy", "--fixed-fps", "15", "--rendering-method", "forward_plus",
               "--windowed", "--resolution", "1280x720", "--", f"--great={folder}", "--rough", *(o.replace("_", " ") for o in options.split()), f"--ages={ages}"]
    with open(folder / "log.txt", "w") as log:
        subprocess.run(command, stdout=log, stderr=log)
    found = sorted(folder.glob("*.png"))
    if len(found) <= pick:
        return f"MISSING {name}, see {folder}/log.txt"
    Image.open(found[pick]).convert("RGB").save(OUT / f"{name}.webp", quality=80, method=6)
    return name


def main():
    names = [a for a in sys.argv[1:] if not a.startswith("--")] or [*MOMENTS, *SCENES]
    jobs = int(next((a[7:] for a in sys.argv[1:] if a.startswith("--jobs=")), 3))
    with ThreadPoolExecutor(jobs) as pool:
        for text in pool.map(play, names):
            print(text, flush=True)


if __name__ == "__main__":
    main()
