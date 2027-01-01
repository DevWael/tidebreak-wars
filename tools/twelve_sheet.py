"""Puts the pictures of tools/twelve.sh on one sheet: twelve_sheet.py FOLDER [OTHER FOLDER]. With two folders each moment stands there twice, side by side."""
import os, sys
from pathlib import Path
from PIL import Image, ImageDraw

folders = [Path(f) for f in sys.argv[1:]]
names = [l.split()[0] for l in Path(os.environ.get('list') or Path(__file__).parent / 'twelve.txt').read_text().splitlines() if l and l[0] != '#' and not l.startswith('match ')]
names = [n for n in names if all((f / f'{n}.png').exists() for f in folders)]
wide, high, across = 800, 450, 3 if len(folders) == 1 else 2
tiles = [(n, f) for n in names for f in folders]
sheet = Image.new('RGB', (across * wide, -(-len(tiles) // across) * high))
for k, (name, folder) in enumerate(tiles):
    x, y = k % across * wide, k // across * high
    sheet.paste(Image.open(folder / f'{name}.png').convert('RGB').resize((wide, high), Image.LANCZOS), (x, y))
    ImageDraw.Draw(sheet).text((x + 8, y + 6), name, fill='white', stroke_width=2, stroke_fill='black')
sheet.save(folders[-1] / 'sheet.jpg', quality=88)
