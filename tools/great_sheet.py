#!/usr/bin/env python3
"""Puts the great moments of tools/great.sh on one sheet: great_sheet.py OUT.jpg FOLDER [FOLDER2] [names=a,b] [take=1,3,4,6,9] [wide=300]. With two folders each moment has two rows, before and now."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
out, *rest = sys.argv[1:]
folders = [Path(a) for a in rest if "=" not in a]
has = dict(a.split("=") for a in rest if "=" in a)
order = [l.split()[0] for l in (Path(__file__).parent / "great.txt").read_text().splitlines() if l and l[0] != "#"]
names = has["names"].split(",") if "names" in has else [n for n in order if all((f / n).is_dir() for f in folders)]
take, wide = [int(n) for n in has.get("take", "1,3,4,6,7,9").split(",")], int(has.get("wide", 300))
high, side = wide * 9 // 16, 96
font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 13) if Path("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf").exists() else ImageFont.load_default()
sheet = Image.new("RGB", (side + wide * len(take), high * len(names) * len(folders)), (12, 16, 20))
pen, row = ImageDraw.Draw(sheet), 0
for name in names:
    for n, folder in enumerate(folders):
        files = sorted((folder / name).glob("*.png"))
        for k, t in enumerate(take):
            if t < len(files): sheet.paste(Image.open(files[t]).convert("RGB").resize((wide, high), Image.LANCZOS), (side + k * wide, row * high))
        pen.text((6, row * high + 8), name.replace("-", "\n") + ("" if len(folders) < 2 else "\n" + ("before", "now")[n]), fill=(230, 235, 240), font=font)
        row += 1
sheet.save(out, quality=80)
print(out, sheet.size)
