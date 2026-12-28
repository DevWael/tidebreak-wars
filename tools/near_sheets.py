#!/usr/bin/env python3
"""Puts the pictures of tools/near.sh on sheets of six, with their names: near_sheets.py FOLDER [OUT.jpg NAME ...]
With OUT.jpg and names: one sheet of these. A name may have a folder in front, for a before and an after: before/sun-dishes after/sun-dishes."""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

folder, wide = Path(sys.argv[1]), 1500


def sheet(files, out):
    rows = [Image.open(f).convert("RGB") for f in files]
    rows = [r.resize((wide, r.height * wide // r.width), Image.LANCZOS) for r in rows]
    page = Image.new("RGB", (wide, sum(r.height for r in rows)))
    pen, font, y = ImageDraw.Draw(page), ImageFont.load_default(24), 0
    for file, row in zip(files, rows):
        page.paste(row, (0, y))
        pen.text((8, y + 4), str(file.relative_to(folder).with_suffix("")), fill="white", stroke_fill="black", stroke_width=2, font=font)
        y += row.height
    page.save(out, quality=86)


if len(sys.argv) > 2:
    sheet([folder / (name + ".png") for name in sys.argv[3:]], sys.argv[2])
else:
    for old in folder.glob("sheet-*.jpg"):
        old.unlink()
    files = sorted(f for f in folder.glob("*.png"))
    for n in range(0, len(files), 6):
        sheet(files[n:n + 6], folder / f"sheet-{n // 6 + 1:02}.jpg")
