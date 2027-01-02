#!/usr/bin/env python3
"""Development only: pictures of every special ability before, while and after it works, on the stage of game/AbilityStage.cs.
  tools/abilities.py FOLDER [--only=ID,ID] [--unit] [--night] [--where] [--jobs=2] [--moments=-0.4,0.3,2] [--zoom=205] [--count=3] [--size=640x400] [--crop=480x300]
--only takes abilities or units. Without --unit one unit stands for each ability. FOLDER gets a picture of each moment and sheet-N.jpg with six rows.
It needs what tools/look.sh needs."""
import csv, os, pathlib, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
if len(sys.argv) < 2: sys.exit(__doc__)
folder = pathlib.Path(sys.argv[1]).resolve(); folder.mkdir(parents=True, exist_ok=True)
words = dict((w[2:].split('=', 1) + [None])[:2] for w in sys.argv[2:] if w.startswith('--'))
jobs, size, crop = int(words.pop('jobs', 2)), words.pop('size', '640x400'), words.pop('crop', None)
only = (words.pop('only', None) or '').split(',') if words.get('only') else []
units = [u for u in csv.DictReader(open(root / 'data/game/units.csv')) if u['ability'] and u['tab'] != 'none']
pick = [u for u in units if not only or u['id'] in only or u['ability'] in only]
if 'unit' not in words:
    first = {}
    for u in pick: first.setdefault(u['ability'], u)
    for u in pick:
        if u['id'] in only: first[u['ability']] = u
    pick = list(first.values())
running = []
for n in range(min(jobs, len(pick))):
    command = ['xvfb-run', '-a', '-s', f'-screen 0 {size}x24', 'timeout', '-k', '5', os.environ.get('LIMIT', '900'), os.environ['GODOT'], '--path', str(root / 'game'), '--audio-driver', 'Dummy', '--fixed-fps', '30',
               '--rendering-method', os.environ.get('METHOD', 'forward_plus'), '--windowed', '--resolution', size, '--', f'--abilities={folder}', '--rough', '--unit', '--only=' + ','.join(u['id'] for u in pick[n::jobs])]
    command += [f'--{k}' if v is None else f'--{k}={v}' for k, v in words.items() if k != 'unit']
    running.append(subprocess.Popen(command, stdout=open(folder / f'log-{n}.txt', 'w'), stderr=subprocess.STDOUT))
for r in running: r.wait()
rows = []
for u in pick:
    pictures = sorted(folder.glob(f"{u['ability']}-{u['id']}-*.png"), key=lambda p: int(p.stem.rsplit('-', 1)[1]))
    if not pictures: print('no pictures of', u['ability'], u['id']); continue
    images = [Image.open(p).convert('RGB') for p in pictures]
    if crop:
        (a, b), (w, h) = map(int, crop.split('x')), images[0].size
        images = [i.crop(((w - a) // 2, (h - b) // 2, (w + a) // 2, (h + b) // 2)) for i in images]
    w, h = images[0].size
    row = Image.new('RGB', (w * len(images), h))
    for n, image in enumerate(images): row.paste(image, (n * w, 0))
    ImageDraw.Draw(row).text((8, 6), f"{u['ability']}: {u['name']}", fill='white', font=ImageFont.load_default(20), stroke_width=2, stroke_fill='black')
    rows.append(row)
for n in range(0, len(rows), 6):
    part = rows[n:n + 6]
    whole = Image.new('RGB', (max(r.width for r in part), sum(r.height for r in part)))
    at = 0
    for r in part: whole.paste(r, (0, at)); at += r.height
    whole.save(folder / f'sheet-{n // 6}.jpg', quality=86)
    print(folder / f'sheet-{n // 6}.jpg')
# All of them in one picture of two columns: design/shots/abilities-day.jpg and -night.jpg.
half, (w, h) = (len(rows) + 1) // 2, (1000, 154)
if half > 3:
    whole = Image.new('RGB', (2 * w + 12, half * h))
    for n, r in enumerate(rows): whole.paste(r.resize((w, h), Image.LANCZOS), (n // half * (w + 12), n % half * h))
    whole.save(folder / f'{folder.name}.jpg', quality=86)
    print(folder / f'{folder.name}.jpg')
