#!/usr/bin/env python3
"""Puts pictures of the same places before and now on one sheet, before on the left.
  tools/home_sheet.py SHEET.jpg BEFORE NOW COAST ... [--views=n,a]     the folders have COAST/VIEW.png"""
import pathlib, sys
from PIL import Image, ImageDraw, ImageFont

words = [a for a in sys.argv[1:] if not a.startswith('--')]
if len(words) < 4:
    sys.exit(__doc__)
views = next((a[8:].split(',') for a in sys.argv if a.startswith('--views=')), ['n', 'a'])
WIDE, HIGH = 640, 360
rows = [(coast, view) for coast in words[3:] for view in views]
sheet = Image.new('RGB', (2 * WIDE + 6, len(rows) * (HIGH + 26)), (20, 24, 34))
draw, letters = ImageDraw.Draw(sheet), ImageFont.load_default(18)
for y, (coast, view) in enumerate(rows):
    for x, folder in enumerate(words[1:3]):
        draw.text((x * (WIDE + 6) + 6, y * (HIGH + 26) + 2), f"{coast}, {'from near' if view == 'n' else 'from 205 m'}, {'now' if x else 'before'}", (235, 235, 235), letters)
        sheet.paste(Image.open(pathlib.Path(folder) / coast / f'{view}.png').convert('RGB').resize((WIDE, HIGH), Image.LANCZOS), (x * (WIDE + 6), y * (HIGH + 26) + 26))
sheet.save(words[0], quality=86)
