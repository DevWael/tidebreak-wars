#!/usr/bin/env python3
"""A gust goes by: the same place again and again, --apart pictures of 1/15 s apart, 8 without a word, side by side on one sheet. Needs the same as tools/look.sh, and Pillow.
  tools/wind_strip.py FOLDER COAST X,Z,ZOOM [COUNT] [--apart=8] [--weather=Rain:60] [--size=640x420] [--game=/another/checkout]      FOLDER gets strip.jpg, and difference.jpg: what moved since the picture before"""
import json, os, pathlib, subprocess, sys
from PIL import Image, ImageChops

words = [a for a in sys.argv[1:] if not a.startswith('--')]
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
if len(words) < 3: sys.exit(__doc__)
folder, coast, (x, z, zoom), count = pathlib.Path(words[0]).resolve(), words[1], words[2].split(','), int((words + ['6'])[3])
root = pathlib.Path(option.get('game') or pathlib.Path(__file__).resolve().parent.parent)
title = json.load(open(root / f'data/maps/{coast}.json'))['title']
folder.mkdir(parents=True, exist_ok=True)
size = option.get('size', '640x420')
more = [f"--weather={option['weather']}"] if option.get('weather') else []
subprocess.run(['sh', str(root / 'tools/look.sh'), str(folder), ';'.join(f'1200,{x},{z},{zoom},{n},0,{option.get("dark", 0)}' for n in range(-int(option.get('skip', 0)), count)), size, f'--map={title}', '--quality=High', '--day=Night', f"--warm={int(option.get('apart', 8)) - 3}", *more],
               env={**os.environ, 'XDG_DATA_HOME': str(folder / 'home')}, stdout=open(folder / 'log.txt', 'w'), stderr=subprocess.STDOUT)
# --skip=11: so many pictures before the first one that is kept
parts = [Image.open(folder / f'{n}.png').convert('RGB') for n in range(count) if (folder / f'{n}.png').exists()]
if len(parts) < 2: sys.exit(f'see {folder}/log.txt')
wide, high = parts[0].size
across = min(3, len(parts))
for name, cells in (('strip', parts), ('difference', [ImageChops.difference(b, a).point(lambda v: min(255, v * 4)) for a, b in zip(parts, parts[1:])])):
    sheet = Image.new('RGB', (across * (wide + 4) - 4, -(-len(cells) // across) * (high + 4) - 4), (20, 24, 34))
    for n, cell in enumerate(cells): sheet.paste(cell, (n % across * (wide + 4), n // across * (high + 4)))
    sheet.save(folder / f'{name}.jpg', quality=86)
