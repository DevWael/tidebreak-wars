#!/usr/bin/env python3
"""What the guns and walls of a base do, one row of pictures for each: docs/strongholds.md, game/Stage.Guns.cs.
guns.py FOLDER TYPE[,TYPE ...] [--far=26] [option of the game ...]     pictures. GAME=FOLDER draws another copy of the game, SIZE=400x400, JOBS=2 programs at once
guns.py sheet OUT.jpg WIDE TITLE=FOLDER[:TYPE] ...     one row for each, ten moments. WIDE: points of one picture"""
import os, signal, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
HERE = Path(__file__).parent
WORDS = ["rests", "too far away", "aims", "fires", "0.2 s", "hot", "40 %", "18 %", "falls", "gone"]
WALL = ["whole", "gate opens", "open", "65 %", "40 %", "20 %", "a gap"]


def draw(folder, name, options):
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob(f"{name}-[0-9][0-9].png"): old.unlink()
    wanted, start = len(WALL) if name.startswith("wall") else len(WORDS), time.time()
    with open(folder / f"{name}.txt", "w") as log:
        scene = ["--strip=wall", f"--who={name}"] if name.startswith("wall") else ["--strip=gun", f"--who={name}"]
        game = subprocess.Popen([HERE / "stage.sh", folder, "", "", os.environ.get("SIZE", "400x400"), *scene, *options], stdout=log, stderr=log, start_new_session=True)
        while game.poll() is None:
            time.sleep(0.4)
            if len(list(folder.glob(f"{name}-[0-9][0-9].png"))) >= wanted: time.sleep(0.7); os.killpg(game.pid, signal.SIGKILL); game.wait()
    said = [l for l in (folder / f"{name}.txt").read_text(errors="replace").splitlines() if any(w in l for w in ("Exception", "SHADER ERROR", "ERROR", " at Tide", "GUN")) and "leaked" not in l]
    print(f"{name}: {len(list(folder.glob(f'{name}-[0-9][0-9].png')))} pictures, {time.time() - start:.0f} s", *said[:8], sep="\n  ", flush=True)


def sheet(out, wide, rows):
    font, all_ = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 15), []
    for row in rows:
        title, _, place = row.partition("=")
        folder, _, name = place.partition(":")
        files = sorted(Path(folder).glob(f"{name or '*'}-[0-9][0-9].png"))
        first = Image.open(files[0])
        high = wide * first.height // first.width
        block = Image.new("RGB", (wide * len(files), high + 22), (12, 16, 20))
        for n, file in enumerate(files):
            block.paste(Image.open(file).convert("RGB").resize((wide, high), Image.LANCZOS), (n * wide, 22))
            words = WALL if len(files) == len(WALL) else WORDS
            ImageDraw.Draw(block).text((n * wide + 5, 2), (title + ": " if n == 0 else "") + words[n % len(words)], fill=(230, 235, 240), font=font)
        all_.append(block)
    whole = Image.new("RGB", (max(b.width for b in all_), sum(b.height for b in all_)))
    at = 0
    for b in all_: whole.paste(b, (0, at)); at += b.height
    whole.save(out, quality=84); print(out, whole.size)


if len(sys.argv) < 3: sys.exit(__doc__)
if sys.argv[1] == "sheet": sheet(sys.argv[2], int(sys.argv[3]), sys.argv[4:])
else:
    with ThreadPoolExecutor(int(os.environ.get("JOBS", "2"))) as jobs:
        list(jobs.map(lambda name: draw(Path(sys.argv[1]).resolve(), name, sys.argv[3:]), sys.argv[2].split(",")))
