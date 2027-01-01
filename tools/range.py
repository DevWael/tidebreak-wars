#!/usr/bin/env python3
"""Development only: pictures of weapons from the muzzle to the hit, on the shooting range of game/Range.cs.

  tools/range.py FOLDER [all | ID,ID,... | flight=rocket] [--jobs=2] [--size=640x360] [--lanes=4] [--crop=640x420] [more options of the range]

Weapons of ships fire at sea, all others on land. For each few weapons a sheet: the moments from left to right.
It needs the same programs as tools/look.sh. Put --night for the dark, --past to see what the ground or the sea does.
--zoom=205 --size=640x1080 --crop=640x420 shows it as large as a player with 1080 lines sees it from the usual height.
"""
import csv, os, pathlib, subprocess, sys
from PIL import Image, ImageDraw

root = pathlib.Path(__file__).resolve().parent.parent
if len(sys.argv) < 2: sys.exit(__doc__)
folder = pathlib.Path(sys.argv[1]).resolve()
wanted = [a for a in sys.argv[2:] if not a.startswith('--')]
options = dict(a[2:].split('=', 1) if '=' in a else (a[2:], None) for a in sys.argv[2:] if a.startswith('--'))
jobs, size, lanes = int(options.pop('jobs', 2)), options.pop('size', '640x360'), int(options.get('lanes') or 4)
crop = options.pop('crop', None)
moments = (options.get('moments') or '0.04,0.1,0.2,0.3,0.6,1.2').split(',')
rows = {r['id']: r for r in csv.DictReader(open(root / 'data/game/weapons.csv'))}
movers = {}
for unit in csv.DictReader(open(root / 'data/game/units.csv')):
    for part in ('weapon', 'weapon2'):
        if unit[part]: movers.setdefault(unit[part], unit['mover'])
word = wanted[0] if wanted else 'all'
if word == 'all': ids = [i for i in rows if i in movers]
elif word.startswith('flight='): ids = [i for i in rows if i in movers and rows[i]['flight'] in word[7:].split(',')]
else: ids = word.split(',')

folder.mkdir(parents=True, exist_ok=True)
land = [i for i in ids if movers.get(i) != 'ship' and rows[i]['flight'] != 'torpedo']
sets = [(False, land[n:n + lanes]) for n in range(0, len(land), lanes)]
sea = [i for i in ids if i not in land]
sets += [(True, sea[n:n + lanes]) for n in range(0, len(sea), lanes)]
# Each program takes some sheets of one kind.
work = []
for at_sea in (False, True):
    mine = [s for kind, s in sets if kind == at_sea]
    parts = max(1, min(jobs, len(mine)))
    work += [(at_sea, [s for s in mine[n::parts]]) for n in range(parts) if mine]

def start(at_sea, sheets, number):
    wide, high = size.split('x')
    command = ['xvfb-run', '-a', '-s', f'-screen 0 {size}x24', 'timeout', '-k', '5', os.environ.get('LIMIT', '900'), os.environ['GODOT'], '--path', str(root / 'game'), '--audio-driver', 'Dummy', '--fixed-fps', '30',
               '--rendering-method', os.environ.get('METHOD', 'forward_plus'), '--windowed', '--resolution', size, '--', f'--range={folder}', '--rough', '--guns=' + ','.join(i for s in sheets for i in s)]
    command += [f'--{k}' if v is None else f'--{k}={v}' for k, v in options.items()] + (['--at-sea'] if at_sea else [])
    return subprocess.Popen(command, stdout=open(folder / f'log-{number}.txt', 'w'), stderr=subprocess.STDOUT)

waiting, running = [start_args for start_args in work], []
while waiting or running:
    while waiting and len(running) < jobs: running.append(start(*waiting.pop(0), len(waiting)))
    running[0].wait(); running.pop(0)

for _, sheet in sets:
    pictures = [folder / f'{sheet[0]}-{n}.png' for n in range(len(moments))]
    if not all(p.exists() for p in pictures): print('no pictures of', sheet); continue
    images = [Image.open(p).convert('RGB') for p in pictures]
    if crop:
        (a, b), (w, h) = map(int, crop.split('x')), images[0].size
        images = [i.crop(((w - a) // 2, (h - b) // 2, (w + a) // 2, (h + b) // 2)) for i in images]
    wide, high = images[0].size
    across = 3
    down = -(-len(images) // across)
    whole = Image.new('RGB', (wide * across, high * down + 22), 'black')
    for n, image in enumerate(images):
        whole.paste(image, (n % across * wide, 22 + n // across * high))
        ImageDraw.Draw(whole).text((n % across * wide + 6, 26 + n // across * high), f'{moments[n]} s', fill='white')
    ImageDraw.Draw(whole).text((6, 5), 'from the back: ' + ' | '.join(sheet), fill='white')
    whole.save(folder / f'sheet-{sheet[0]}.jpg', quality=88)
    for p in pictures: p.unlink()
    print(folder / f'sheet-{sheet[0]}.jpg')
