#!/usr/bin/env python3
"""New buildings while they are put together, always the same places and moments. See docs/working-buildings.md.
rising.py FOLDER [ID,ID,ID,ID] [--night] [option of the game ...]     four buildings in one picture, six moments. GAME=FOLDER draws another copy, SIZE=1600x900, TIMES=0.4,1,...
rising.py sheet OUT.jpg TITLE=FOLDER [TITLE=FOLDER ...]     one row for each folder"""
import os, signal, subprocess, sys, time
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
HERE = Path(__file__).parent
PLACES = [(108, 422), (144, 422), (106, 456), (146, 456)]
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

def draw(folder, ids, options):
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob("*.png"): old.unlink()
    # Two plants more for each side, far away, so that nobody sits in the dark.
    units = ";".join(f"{name},{int(n % 2)},{x},{z}" for n, (name, (x, z)) in enumerate(zip(ids, PLACES)))
    units += ";" + ";".join(f"{plant},{side},{60 + 20 * n},{330 + 24 * side}" for side, plant in enumerate(("fusion-plant", "heat-plant")) for n in range(3))
    times = os.environ.get("TIMES", "0.4,1,1.6,2.2,2.9,5").split(",")
    views = ";".join(f"{t},126,440,{os.environ.get('ZOOM', '98')},{chr(97 + n)}" for n, t in enumerate(times))
    if "--night" in options: options = [o for o in options if o != "--night"] + ["--day=Night"]
    start, log = time.time(), open(folder / "log.txt", "w")
    game = subprocess.Popen([HERE / "stage.sh", folder, units, views, os.environ.get("SIZE", "1600x900"), "--calm", "--tide=20", *options], stdout=log, stderr=log, start_new_session=True)
    while game.poll() is None:
        time.sleep(0.5)
        if len(list(folder.glob("*.png"))) >= len(times): time.sleep(1); os.killpg(game.pid, signal.SIGTERM); game.wait()
    said = [l for l in (folder / "log.txt").read_text(errors="replace").splitlines() if any(w in l for w in ("Exception", "SHADER ERROR", "ERROR", "   at Tide")) and "leaked" not in l]
    print(f"{folder}: {len(list(folder.glob('*.png')))} pictures, {time.time() - start:.0f} s", *said[:10], sep="\n  ")

def sheet(out, rows, wide=560):
    font = ImageFont.truetype(FONT, 20)
    blocks = []
    for row in rows:
        title, folder = row.split("=", 1)
        files = sorted(Path(folder).glob("*.png"))
        high = wide * 9 // 16
        across = 3 if len(files) > 4 else len(files)
        block = Image.new("RGB", (wide * across, 30 + high * -(-len(files) // across)), (12, 16, 20))
        ImageDraw.Draw(block).text((8, 3), title, fill=(230, 235, 240), font=font)
        for n, f in enumerate(files): block.paste(Image.open(f).convert("RGB").resize((wide, high), Image.LANCZOS), (n % across * wide, 30 + n // across * high))
        blocks.append(block)
    whole = Image.new("RGB", (max(b.width for b in blocks), sum(b.height for b in blocks)))
    at = 0
    for b in blocks: whole.paste(b, (0, at)); at += b.height
    whole.save(out, quality=84); print(out, whole.size)

if len(sys.argv) < 3 and "sheet" in sys.argv or len(sys.argv) < 2: sys.exit(__doc__)
if sys.argv[1] == "sheet": sheet(sys.argv[2], sys.argv[3:])
else:
    more = sys.argv[2:]
    ids = more.pop(0).split(",") if more and not more[0].startswith("--") else ["fusion-plant", "heat-plant", "war-hangar", "foundry"]
    draw(Path(sys.argv[1]).resolve(), ids, more)
