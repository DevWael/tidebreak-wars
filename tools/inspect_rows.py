#!/usr/bin/env python3
"""What two stills cannot show: rows of six pictures while a piece does nothing, starts, turns and stops, or is put up, and a count of what changes at rest.

  tools/inspect_rows.py FOLDER [NAME ...] [--jobs=2] [--missing] [--sheets] [--game=FOLDER] [--moves] [--ground=sand|snow]
     names as in data/game/units.csv, all of them without a name. FOLDER gets NAME.jpg for each, the single pictures in FOLDER/pictures, and counted.csv
     --moves: without the pictures at rest, in half the time.
     --take=FILE: only these rows, a line for each piece: halberd rest-1 rest-2 ... stop-6
     --missing: only what has no pictures yet. --sheets: only the sheets and the count, from pictures that are there. --game: the game of another state

The game has to be built and imported. Needs the same programs as tools/inspect.sh, and Python with Pillow and numpy. See game/Inspect.Rows.cs and docs/long-run/second.md.
"""
import csv, os, pathlib, subprocess, sys, time
import numpy
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
folder = pathlib.Path(sys.argv[1]).resolve()
wanted = [w for a in sys.argv[2:] if not a.startswith('--') for w in a.split(',')]
options = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[2:] if a.startswith('--'))
take = {w[0]: w[1:] for line in open(options['take']) if (w := line.split())} if 'take' in options else None
if take: wanted = wanted or list(take)
units = {u['id']: u for u in csv.DictReader(open(root / 'data/game/units.csv'))}
ids = wanted or [i for i, u in units.items() if u['role'] != 'isle' and not i.endswith('-grounded')]
pictures = folder / 'pictures'
pictures.mkdir(parents=True, exist_ok=True)
# The libraries give memory back sooner. At its peak a program still takes up to 5 GB, so two of them, and a third only for sand or snow.
lean = dict(os.environ, MALLOC_ARENA_MAX='2', DOTNET_GCConserveMemory='8', DOTNET_GCgen0size='0x4000000')
SEEN = 12 # of 255: a smaller change of a point no eye notices
still = lambda i: units[i]['mover'] == 'fixed'
rows = lambda i: [('up', 'is put up, from the first moment to the last'), ('rest', 'does nothing, 4 seconds')] if still(i) else [('rest', 'does nothing, 4 seconds'), ('start', 'starts, 1 second'), ('curve', 'turns, 1 second'), ('stop', 'stops, 1 second')]
done = lambda i: all((pictures / f'{i}-{k}.png').exists() for k in take[i]) if take else (pictures / f"{i}-{'rest-6-bare' if still(i) else 'stop-6'}.png").exists()


def run():
    for _ in range(5): # the computer may stop one of them when its memory is full
        left = [i for i in ids if not done(i)]
        giants = [[i] for i in left if units[i]['role'] == 'giant']
        left = [i for i in left if units[i]['role'] != 'giant']
        shares = max(min(int(options.get('jobs', 2)), len(left)), -(-len(left) // 12))
        work, running = [left[n::shares] for n in range(shares)] + giants, []
        if not work: return
        for number, who in enumerate(work):
            while len(running) >= int(options.get('jobs', 2)):
                time.sleep(0.3)
                running = [r for r in running if r.poll() is None]
            running.append(subprocess.Popen(['xvfb-run', '-a', '-s', '-screen 0 960x540x24', 'timeout', '-k', '5', str(300 + 150 * len(who)), os.environ['GODOT'], '--path', options.get('game', str(root / 'game')),
                '--audio-driver', 'Dummy', '--fixed-fps', '30', '--rendering-method', 'forward_plus', '--windowed', '--resolution', '480x270', '--',
                f'--inspect={pictures}', '--rows=yes', '--rough', '--plain', '--quality=High', '--page-room=900', f"--ground={options.get('ground', 'grass')}", *([f"--take={pathlib.Path(options['take']).resolve()}"] if take else []), *(['--moves=yes'] if 'moves' in options else []), '--who=' + ','.join(who)], stdout=open(folder / f'log-rows-{number}.txt', 'w'), stderr=subprocess.STDOUT, env=lean))
        for one in running: one.wait()


def count(name):
    """How many points the piece has in the six pictures together, and how many of them change."""
    files = [pictures / f'{name}-rest-{n}-bare.png' for n in range(1, 7)]
    if not all(f.exists() for f in files): return None
    all_ = numpy.stack([numpy.asarray(Image.open(f).convert('RGB')).astype(int) for f in files])
    nothing = all_[0, 0, 0]
    piece = (abs(all_ - nothing).max(axis=3) > SEEN).any(axis=0)
    changes = (all_.max(axis=0) - all_.min(axis=0)).max(axis=2) > SEEN
    return int(piece.sum()), int((changes & piece).sum())


def sheet(name):
    wide, high, kinds = 480, 270, rows(name)
    page = Image.new('RGB', (3 * wide, 26 + 2 * high * len(kinds)), (18, 22, 26))
    pen, font, large, lacks = ImageDraw.Draw(page), ImageFont.load_default(17), ImageFont.load_default(20), 0
    pen.text((8, 1), f"{units[name]['name']}  ({name}; {units[name]['army']}, {units[name]['mover']})", fill='white', font=large)
    for k, (key, words) in enumerate(kinds):
        for n in range(6):
            x, y, file = n % 3 * wide, 26 + (2 * k + n // 3) * high, pictures / f'{name}-{key}-{n + 1}.png'
            if file.exists(): page.paste(Image.open(file).convert('RGB').resize((wide, high), Image.LANCZOS), (x, y))
            else: lacks += 1
            pen.text((x + 7, y + 4), f'{n + 1}' + (f': {words}' if n == 0 else ''), fill='white', stroke_fill='black', stroke_width=2, font=font)
        pen.line([(0, 26 + 2 * k * high), (3 * wide, 26 + 2 * k * high)], fill='white', width=2)
    page.save(folder / f'{name}.jpg', quality=86)
    if lacks: print(name, 'LACKS', lacks)


began = time.time()
if 'missing' not in options and 'sheets' not in options:
    for i in ids:
        for old in pictures.glob(f'{i}-*.png'):
            if old.name[len(i) + 1:].split('-')[0] in ('up', 'rest', 'start', 'curve', 'stop'): old.unlink()
if 'sheets' not in options: run()
with open(folder / 'counted.csv', 'w') as file:
    print('type,points,change,percent', file=file)
    for i in ids:
        sheet(i)
        if c := count(i): print(f'{i},{c[0]},{c[1]},{100 * c[1] / max(1, c[0]):.1f}', file=file)
print(f'{len(ids)} pieces in {time.time() - began:.0f} s')
