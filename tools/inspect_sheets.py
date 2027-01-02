#!/usr/bin/env python3
"""Runs the game for tools/inspect.sh, several at once, and puts the pictures of each piece on one sheet.

  tools/inspect_sheets.py FOLDER [NAME ...] [--jobs=2] [--only=grass,sand,snow] [--missing] [--sheets]
     --still: only from the front, from behind, from 205 m and twice from very near, and no sheets: a minute for four buildings
     --take=FILE: only these pictures, a line for each piece: halberd front shot-2. No sheets, and what is there already is not taken again
     --missing: only what has no pictures yet, to go on after a stop. --sheets: only the sheets, from pictures that are there
"""
import csv, os, pathlib, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
folder = pathlib.Path(sys.argv[1]).resolve()
wanted = [w for a in sys.argv[2:] if not a.startswith('--') for w in a.split(',')]
options = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[2:] if a.startswith('--'))
jobs, only = int(options.get('jobs', 2)), options.get('only', 'grass,sand,snow').split(',')
take = {w[0]: w[1:] for line in open(options['take']) if (w := line.split())} if 'take' in options else None
if take: wanted = wanted or list(take); options['missing'] = ''
units = {u['id']: u for u in csv.DictReader(open(root / 'data/game/units.csv'))}
if missing := [w for w in wanted if w not in units]: sys.exit('unknown: ' + ' '.join(missing))
# The parts of the walking island only stand on the island (docs/walking-island.md), and the grounded aircraft are bodies for the rules that nobody sees.
ids = wanted or [i for i, u in units.items() if u['role'] != 'isle' and not i.endswith('-grounded')]
pictures = folder / 'pictures'
pictures.mkdir(parents=True, exist_ok=True)
# The libraries give memory back sooner. At its peak a program still takes up to 5 GB, so two of them, and a third only for sand or snow.
lean = dict(os.environ, MALLOC_ARENA_MAX='2', DOTNET_GCConserveMemory='8', DOTNET_GCgen0size='0x4000000')


KINDS = ['front', 'behind', 'high', 'close-1', 'close-2', 'rest-1', 'rest-2', 'go-1', 'go-2', 'broken', 'night', 'night-high'] + [f'{k}-{n}' for k in ('shot', 'fall') for n in range(1, 6)]
LAST = {'grass': 'broken', 'sand': 'sand', 'snow': 'snow'}


def done(ground, name):
    """Whether everything of this piece is there. The last picture of a flight of pictures tells it."""
    if take: return all((pictures / f'{name}-{k}.png').exists() for k in take[name] if (k in ('sand', 'snow')) == (ground != 'grass') and (k == ground or ground == 'grass'))
    last = 'close-2' if ground == 'grass' and 'still' in options else 'fall-5' if ground == 'grass' and units[name]['weapon'] == '' else 'go-2' if ground == 'grass' and units[name]['mover'] != 'fixed' else LAST[ground]
    return (pictures / f'{name}-{last}.png').exists()


def run():
    if 'missing' not in options:
        for name in ids:
            for ground in only:
                for old in KINDS if ground == 'grass' else [ground]: (pictures / f'{name}-{old}.png').unlink(missing_ok=True)
    # The computer may stop one of them when its memory is full. What is missing then is taken once more.
    for _ in range(5):
        work = []
        for ground in only:
            left = [i for i in ids if not done(ground, i) and units[i]['role'] != 'giant']
            most = 12 if ground == 'grass' else 45 # then a new program: it gives its memory back
            shares = max(min(jobs, -(-len(left) // 4)), -(-len(left) // most))
            work += [(ground, left[n::shares]) for n in range(shares)]
            work += [(ground, [i]) for i in ids if not done(ground, i) and units[i]['role'] == 'giant'] # it stands there for ever
        if not work: return
        running = []
        for number, (ground, who) in enumerate(work):
            while len(running) >= jobs:
                time.sleep(0.3)
                running = [r for r in running if r.poll() is None]
            running.append(subprocess.Popen(['xvfb-run', '-a', '-s', '-screen 0 960x540x24', 'timeout', '-k', '5', os.environ.get('LIMIT', str(200 + 150 * len(who))), os.environ['GODOT'], '--path', str(root / 'game'),
                '--audio-driver', 'Dummy', '--fixed-fps', '30', '--rendering-method', 'forward_plus', '--windowed', '--resolution', '960x540', '--',
                f'--inspect={pictures}', '--rough', '--plain', '--quality=High', '--page-room=900', f'--ground={ground}', '--who=' + ','.join(who), *(['--still=yes'] if 'still' in options else []), *([f"--take={pathlib.Path(options['take']).resolve()}"] if take else [])], stdout=open(folder / f'log-{ground}-{number}.txt', 'w'), stderr=subprocess.STDOUT, env=lean))
        for one in running: one.wait()


def sheet(name):
    unit = units[name]
    wide, high = 480, 270
    # Two large ones, then 16 small ones.
    fires, still = unit['weapon'] != '', unit['mover'] == 'fixed'
    rows = [('front', 'front, 15 m'), ('behind', 'behind, 15 m')]
    small = [('high', 'from 205 m, as on the screen'), ('rest-1', 'does nothing'), ('rest-2', '4 s later'), ('card', 'in the menu')]
    small += [('go-1', 'is put up' if still else 'starts'), ('go-2', 'is put up, 1 s later' if still else 'curve')]
    small += [(f'shot-{n}', f'shot, {s} s') if fires else (f'fall-{n}', f'falls, {f} s') for n, s, f in zip(range(1, 6), ('0.05', '0.13', '0.27', '0.5', '1'), ('0.1', '0.4', '0.9', '1.8', '3.5'))]
    small += [('broken', 'half broken'), ('night', 'at night'), ('night-high', 'at night, from 205 m'), ('sand', 'on sand'), ('snow', 'on snow')]
    page = Image.new('RGB', (4 * wide, 2 * high + 4 * high + 26), (18, 22, 26))
    pen, font, large = ImageDraw.Draw(page), ImageFont.load_default(17), ImageFont.load_default(20)
    pen.text((8, 1), f"{unit['name']}  ({name}; {unit['army']}, {unit['mover']})", fill='white', font=large)
    lacks = []

    def put(key, words, x, y, scale):
        size = (wide * scale, high * scale)
        file = pictures / f'{name}-{key}.png'
        if key == 'card':
            file = root / f"game/assets/portraits/{unit['model']}.webp"
            if file.exists():
                card = Image.open(file).convert('RGBA')
                card.thumbnail(size)
                page.paste(card, (x + (size[0] - card.width) // 2, y + (size[1] - card.height) // 2), card)
        elif file.exists():
            picture = Image.open(file).convert('RGB')
            if key.endswith('high'): # one point is one point, and what is tall reaches up from the middle
                up = high // 2 - (130 if unit['role'] == 'giant' else 60 if still else 0)
                picture = picture.crop((wide // 2, up, wide // 2 + wide, up + high))
            page.paste(picture if picture.size == size else picture.resize(size, Image.LANCZOS), (x, y))
        if not file.exists(): lacks.append(key)
        pen.text((x + 7, y + 4), words, fill='white', stroke_fill='black', stroke_width=2, font=font)

    for n, (key, words) in enumerate(rows): put(key, words, n * 2 * wide, 26, 2)
    for n, (key, words) in enumerate(small): put(key, words, n % 4 * wide, 26 + (2 + n // 4) * high, 1)
    page.save(folder / f'{name}.jpg', quality=88)
    print(folder / f'{name}.jpg', *(['LACKS', *lacks] if lacks else []))


began = time.time()
if 'sheets' not in options: run()
if 'still' not in options and not take:
    for name in ids: sheet(name)
print(f'{len(ids)} pieces in {time.time() - began:.0f} s')
