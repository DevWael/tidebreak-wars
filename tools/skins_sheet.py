#!/usr/bin/env python3
"""Before and after of vehicles and buildings, from two folders of tools/inspect.sh: near in front, near behind, and from 205 m as large as on the screen.
    python3 tools/skins_sheet.py OUT.jpg BEFORE NOW NAME,NAME... [--blind=KEY.txt]     --blind: A and B in a mixed order, for a judge; the key says which is new"""
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

out, before, now, names = sys.argv[1:5]
blind = next((a[8:] for a in sys.argv if a.startswith("--blind=")), None)
wide, high, small = 800, 450, 400
names, key = names.split(","), []
page = Image.new("RGB", (2 * wide + small, len(names) * 2 * high), (18, 22, 26))
pen, font = ImageDraw.Draw(page), ImageFont.load_default(24)
for n, name in enumerate(names):
    pair = [("before", before), ("now", now)]
    if blind:
        random.SystemRandom().shuffle(pair)
        key.append(f"{name}: {'A' if pair[0][0] == 'now' else 'B'} is new")
    for k, (word, folder) in enumerate(pair):
        y = (2 * n + k) * high
        for i, kind in enumerate(("front", "behind")):
            page.paste(Image.open(Path(folder) / "pictures" / f"{name}-{kind}.png").convert("RGB").resize((wide, high), Image.LANCZOS), (i * wide, y))
        far = Image.open(Path(folder) / "pictures" / f"{name}-high.png").convert("RGB")
        page.paste(far.crop(((far.width - small) // 2, (far.height - high) // 2, (far.width + small) // 2, (far.height + high) // 2)), (2 * wide, y))
        pen.text((8, y + 6), f"{name} {'AB'[k] if blind else word}", fill="white", stroke_fill="black", stroke_width=2, font=font)
page.save(out, quality=84)
if blind:
    Path(blind).write_text("\n".join(key) + "\n")
