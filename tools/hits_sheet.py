#!/usr/bin/env python3
"""The pictures of one or two folders of tools/hits.sh on one sheet: hits_sheet.py OUT.jpg FOLDER[,FOLDER] [CROP] [TAKE]. CROP is how much of the middle is kept, TAKE which pictures. With two folders the first one is above, as before."""
import sys
from pathlib import Path
from PIL import Image
out, folders = sys.argv[1], sys.argv[2].split(",")
crop = float(sys.argv[3]) if len(sys.argv) > 3 else 0.62
rows = []
for folder in folders:
    files = sorted(Path(folder).glob("*.png"))
    if len(sys.argv) > 4: files = [files[int(n)] for n in sys.argv[4].split(",")]
    pictures = []
    for file in files:
        p = Image.open(file).convert("RGB")
        w, h = p.size
        pictures.append(p.crop((int(w * (1 - crop) / 2), int(h * (1 - crop) / 2), int(w * (1 + crop) / 2), int(h * (1 + crop) / 2))))
    if pictures: rows += [pictures[n:n + 4] for n in range(0, len(pictures), 4)]
if rows:
    wide, high = rows[0][0].size
    sheet = Image.new("RGB", (max(len(r) for r in rows) * wide, len(rows) * high))
    for y, r in enumerate(rows):
        for x, p in enumerate(r): sheet.paste(p, (x * wide, y * high))
    if sheet.width > 2600: sheet = sheet.resize((2600, sheet.height * 2600 // sheet.width), Image.LANCZOS)
    sheet.save(out, quality=86)
