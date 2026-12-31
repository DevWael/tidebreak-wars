#!/usr/bin/env python3
"""Pictures of hit and lost buildings, always the same scenes: ruins.py FOLDER [NAME,NAME] [option of the game ...]. SIDE=N draw at once, GAME=FOLDER draws another copy, SIZE=1600x900.
ruins.py sheet OUT.jpg FOLDER [FOLDER2] [names=a,b] [wide=480]: with two folders each scene has two rows, before and now."""
import os, shlex, signal, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
HERE = Path(__file__).parent
SCENES = {}
for line in (HERE / "ruins.txt").read_text().splitlines():
    if line and line[0] != "#":
        name, units, views, more = (p.strip() for p in line.split("|"))
        SCENES[name] = (units, views, shlex.split(more))
CROP = {"fall": (0.22, 0.10, 0.82, 0.70), "night": (0.22, 0.10, 0.82, 0.70), "states": (0.10, 0.06, 0.90, 0.86), "battle": (0.10, 0.08, 0.90, 0.88)} # what of the picture is on the sheet
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

def draw(name, folder, options):
    units, views, more = SCENES[name]
    start, to = time.time(), folder / name
    for old in to.glob("*.png"): old.unlink()
    to.mkdir(parents=True, exist_ok=True)
    log = open(to / "log.txt", "w")
    game = subprocess.Popen([HERE / "stage.sh", to, units, views, os.environ.get("SIZE", "1600x900"), *more, *options], stdout=log, stderr=log, start_new_session=True)
    # It can take minutes to close with buildings that burn, so it is ended when the last picture is there.
    while game.poll() is None:
        time.sleep(0.5)
        if len(list(to.glob("*.png"))) >= len(views.split(";")):
            time.sleep(1.5)
            os.killpg(game.pid, signal.SIGTERM)
            game.wait()
    said = [l for l in (to / "log.txt").read_text(errors="replace").splitlines() if any(w in l for w in ("Exception", "SHADER ERROR", "ERROR", "cannot", "   at Tide")) and "leaked" not in l and "BUG:" not in l]
    print(f"{name}: {len(list(to.glob('*.png')))} pictures, {time.time() - start:.0f} s", *said[:8], sep="\n  ", flush=True)

def sheet(out, folders, names, wide):
    rows = []
    for name in names:
        for n, folder in enumerate(folders):
            files = sorted((folder / name).glob("*.png"))
            if len(files) == 2: files = files[:1]
            if files: rows.append((name + ("" if len(folders) < 2 else (": before", ": now")[n]), files))
    font = ImageFont.truetype(FONT, 18) if Path(FONT).exists() else ImageFont.load_default()
    pictures = []
    for title, files in rows:
        # One picture alone is shown large, eight in two rows of four.
        across = 1 if len(files) == 1 else 4
        w = wide * 4 // across
        h = w * 9 // 16
        block = Image.new("RGB", (wide * 4, 26 + h * -(-len(files) // across)), (12, 16, 20))
        ImageDraw.Draw(block).text((8, 2), title, fill=(230, 235, 240), font=font)
        for n, f in enumerate(files):
            p = Image.open(f).convert("RGB")
            if title.split(":")[0] in CROP: p = p.crop([int(c * p.size[k % 2]) for k, c in enumerate(CROP[title.split(":")[0]])])
            block.paste(p.resize((w, h), Image.LANCZOS), (n % across * w, 26 + n // across * h))
        pictures.append(block)
    whole = Image.new("RGB", (wide * 4, sum(p.height for p in pictures)))
    at = 0
    for p in pictures: whole.paste(p, (0, at)); at += p.height
    whole.save(out, quality=82)
    print(out, whole.size)

if __name__ == "__main__":
    if len(sys.argv) < 2: sys.exit(__doc__)
    if sys.argv[1] == "sheet":
        has = dict(a.split("=") for a in sys.argv[3:] if "=" in a)
        folders = [Path(a) for a in sys.argv[3:] if "=" not in a]
        sheet(sys.argv[2], folders, has["names"].split(",") if "names" in has else list(SCENES), int(has.get("wide", 480)))
    else:
        rest = sys.argv[2:]
        names = rest.pop(0).split(",") if rest and rest[0][0] != "-" else list(SCENES)
        with ThreadPoolExecutor(int(os.environ.get("SIDE", 3))) as pool: list(pool.map(lambda n: draw(n, Path(sys.argv[1]), rest), names))
