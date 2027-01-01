#!/usr/bin/env python3
"""Puts pictures of tools/inspect_coasts.py from two folders side by side, before on the left.
  tools/mistakes_sheet.py SHEET.jpg BEFORE NOW "COAST/HOUR/PLACE" ... [--mixed=NUMBER]     --mixed: for a judge, the sides by chance and named A and B; it prints on which side now is"""
import pathlib, random, sys
from PIL import Image, ImageDraw, ImageFont

words = [a for a in sys.argv[1:] if not a.startswith('--')]
if len(words) < 4:
    sys.exit(__doc__)
mixed = next((int(a[8:]) for a in sys.argv if a.startswith('--mixed=')), None)
dice = random.Random(mixed)
WIDE, HIGH = (960, 540) if mixed is not None else (800, 450)
sheet = Image.new('RGB', (2 * WIDE + 6, len(words[3:]) * (HIGH + 26)), (20, 24, 34))
draw, letters = ImageDraw.Draw(sheet), ImageFont.load_default(18)
for y, place in enumerate(words[3:]):
    sides = [('before', words[1]), ('now', words[2])]
    if mixed is not None and dice.random() < 0.5:
        sides.reverse()
    for x, (name, folder) in enumerate(sides):
        coast, hour, where = place.split('/')
        draw.text((x * (WIDE + 6) + 6, y * (HIGH + 26) + 2), f"{coast}: {where.replace('-', ' ')}, {hour}, {name if mixed is None else 'AB'[x]}", (235, 235, 235), letters)
        sheet.paste(Image.open(pathlib.Path(folder) / f'{place}.png').convert('RGB').resize((WIDE, HIGH), Image.LANCZOS), (x * (WIDE + 6), y * (HIGH + 26) + 26))
    if mixed is not None:
        print(place, 'AB'[[n for n, _ in sides].index('now')])
sheet.save(words[0], quality=84)
