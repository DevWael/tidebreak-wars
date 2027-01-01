#!/usr/bin/env python3
"""Fire, shots, lamps and missiles under the wings of some pieces, before and now: the game of another state above, this one below. See game/Inspect.Parts.cs and docs/light-and-fire.md.

  tools/light_fire.py FOLDER fire|shot|lamp|stores NAME,NAME,... [--before=FOLDER] [--jobs=2] [--only=now] [--size=640x360] [--sheets] [more options of the game]

--before: the folder "game" of the other state, built and imported. --only: take only the pictures of one of them, and the others stay. --sheets: no new pictures. --game: another folder for now.
FOLDER gets PART-NAME.jpg. --weather=Rain:60 for rain, --prey=ID for another target.
"""
import os, pathlib, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
if len(sys.argv) < 4: sys.exit(__doc__)
folder, part, ids = pathlib.Path(sys.argv[1]).resolve(), sys.argv[2], sys.argv[3].split(',')
options = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[4:])
before, jobs, size, only = options.pop('before', ''), int(options.pop('jobs', 2)), options.pop('size', '640x360'), options.pop('only', '')
sheets = options.pop('sheets', None) is not None
games = {'now': pathlib.Path(options.pop('game', root / 'game')).resolve()} | ({'before': pathlib.Path(before).resolve()} if before else {})
names = {'fire': ['fire-1', 'fire-1-side', 'fire-2', 'fire-2-side'], 'shot': [f'shot-{n}' for n in range(1, 9)], 'lamp': ['lamp-1', 'lamp-2', 'lamp-3'], 'stores': ['stores-1', 'stores-2', 'stores-3']}[part]
lean = dict(os.environ, MALLOC_ARENA_MAX='2', DOTNET_GCConserveMemory='8', DOTNET_GCgen0size='0x4000000')
work = []
for state, game in games.items():
    (folder / state).mkdir(parents=True, exist_ok=True)
    if sheets or only and state != only: continue
    for i in ids:
        for n in names: (folder / state / f'{i}-{n}.png').unlink(missing_ok=True)
    shares = max(1, min(-(-len(ids) // 4), -(-jobs // len(games)) if not only else jobs))
    shares = max(shares, -(-len(ids) // 12))
    work += [(state, game, ids[n::shares], n) for n in range(shares)]
running = []
for state, game, who, number in work:
    while len(running) >= jobs:
        time.sleep(0.3)
        running = [r for r in running if r.poll() is None]
    running.append(subprocess.Popen(['xvfb-run', '-a', '-s', f'-screen 0 {size}x24', 'timeout', '-k', '5', str(120 + 60 * len(who)), os.environ['GODOT'], '--path', str(game), '--audio-driver', 'Dummy', '--fixed-fps', '30',
        '--rendering-method', 'forward_plus', '--windowed', '--resolution', size, '--', f'--inspect={folder / state}', f'--parts={part}', '--rough', '--plain', '--quality=High', '--page-room=900', '--ground=grass', '--who=' + ','.join(who),
        *(f'--{k}={v}' if v else f'--{k}' for k, v in options.items())], stdout=open(folder / f'log-{part}-{state}-{number}.txt', 'w'), stderr=subprocess.STDOUT, env=lean))
for one in running: one.wait()
wide, high = map(int, size.split('x'))
for i in ids:
    across = min(4, len(names))
    rows = [(state, names[n:n + across]) for n in range(0, len(names), across) for state in ('before', 'now') if state in games]
    page = Image.new('RGB', (across * wide, high * len(rows)), 'black')
    for r, (state, row) in enumerate(rows):
        for c, name in enumerate(row):
            file = folder / state / f'{i}-{name}.png'
            if file.exists(): page.paste(Image.open(file).convert('RGB'), (c * wide, r * high))
            else: print('lacks', state, i, name)
            ImageDraw.Draw(page).text((c * wide + 8, r * high + 5), f'{i} {state} {name}', fill='white', stroke_fill='black', stroke_width=2, font=ImageFont.load_default(18))
    page.save(folder / f'{part}-{i}.jpg', quality=86)
