#!/usr/bin/env python3
"""Pictures before and after, side by side, out of two folders of tools/model_views.sh.

    python3 tools/blender/compare.py BEFORE AFTER OUT NAME ...      writes OUT-near.jpg (front and above) and OUT-field.jpg (as in a match, 3 times larger)
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

before, after, out, *names = sys.argv[1:]
font = ImageFont.load_default(20)


def views(folder, name):
    whole = Image.open(Path(folder) / f"{name}.png").convert("RGB")
    w, h = whole.width // 2, whole.height // 2
    return [whole.crop((x * w, y * h, x * w + w, y * h + h)) for y in (0, 1) for x in (0, 1)]    # front, behind, above, field


def label(picture, words):
    picture = picture.copy()
    pen = ImageDraw.Draw(picture)
    pen.text((8, 6), words, "white", font, stroke_width=2, stroke_fill="black")
    return picture


def sheet(rows, file, width):
    w, h = rows[0][0].size
    page = Image.new("RGB", (len(rows[0]) * (w + 4), len(rows) * (h + 4)), (18, 20, 22))
    for j, row in enumerate(rows):
        for i, picture in enumerate(row):
            page.paste(picture, (i * (w + 4), j * (h + 4)))
    if page.width > width:
        page = page.resize((width, page.height * width // page.width), Image.LANCZOS)
    page.save(file, quality=84)
    print(file, page.size, Path(file).stat().st_size // 1024, "KB")


near, field = [], []
for name in names:
    old, new = views(before, name), views(after, name)
    near.append([label(old[0], f"{name}: before"), old[2], label(new[0], "after"), new[2]])
    field.append([label(old[3], f"{name}: before"), label(new[3], "after")])
if len(field) % 2:
    field.append([Image.new("RGB", field[0][0].size)] * 2)
sheet(near, f"{out}-near.jpg", 1560)
sheet([a + b for a, b in zip(field[::2], field[1::2])], f"{out}-field.jpg", 1560)
