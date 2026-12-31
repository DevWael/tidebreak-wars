#!/usr/bin/env python3
"""Before and now of some pieces on one sheet, from two folders of tools/inspect.sh.

    tools/pairs.py OUT.jpg BEFORE NOW NAME,NAME [PICTURE,PICTURE,...]
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

out, before, now, names = sys.argv[1:5]
shots = (sys.argv[5] if len(sys.argv) > 5 else "front,rest-2,go-1,sand,snow").split(",")
wide, high = 480, 270
try:
    font = ImageFont.truetype("DejaVuSans.ttf", 15)
except OSError:
    font = ImageFont.load_default()
rows = [(name, word, Path(folder)) for name in names.split(",") for word, folder in (("before", before), ("now", now))]
sheet = Image.new("RGB", (wide * len(shots), high * len(rows)))
draw = ImageDraw.Draw(sheet)
for y, (name, word, folder) in enumerate(rows):
    for x, shot in enumerate(shots):
        file = folder / "pictures" / f"{name}-{shot}.png"
        if file.exists():
            sheet.paste(Image.open(file).convert("RGB").resize((wide, high), Image.LANCZOS), (x * wide, y * high))
        draw.text((x * wide + 6, y * high + 4), f"{name}, {word}: {shot}", "white", font, stroke_width=2, stroke_fill="black")
sheet.save(out, quality=88)
