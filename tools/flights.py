#!/usr/bin/env python3
"""Film strips of aircraft: start, curve and landing, or how they fall. docs/sky-alive.md

  tools/flights.py FOLDER NAME[,NAME ...] [--falls] [--game=FOLDER] [--jobs=2] [--sheets] [--hour=night]
     FOLDER gets NAME.jpg for each, the single pictures in FOLDER/pictures. --game: the game of another state. --sheets: only the sheets

The game has to be built and imported. See game/Inspect.Flights.cs.
"""
import os, pathlib, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
folder = pathlib.Path(sys.argv[1]).resolve()
ids = [w for a in sys.argv[2:] if not a.startswith('--') for w in a.split(',')]
options = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[2:] if a.startswith('--'))
pictures, kind = folder / 'pictures', 'falls' if 'falls' in options else 'flights'
pictures.mkdir(parents=True, exist_ok=True)
lean = dict(os.environ, MALLOC_ARENA_MAX='2', DOTNET_GCConserveMemory='8', DOTNET_GCgen0size='0x4000000')
if 'sheets' not in options:
    jobs = int(options.get('jobs', 2))
    running = [subprocess.Popen(['xvfb-run', '-a', '-s', '-screen 0 960x540x24', 'timeout', '-k', '5', str(240 + 120 * len(who)), os.environ['GODOT'], '--path', options.get('game', str(root / 'game')), '--audio-driver', 'Dummy', '--fixed-fps', '30',
        '--rendering-method', 'forward_plus', '--windowed', '--resolution', '480x270', '--', f'--inspect={pictures}', f'--{kind}=yes', '--rough', '--plain', '--quality=High', '--page-room=900', '--ground=grass', *([f"--hour={options['hour']}"] if 'hour' in options else []), '--who=' + ','.join(who)],
        stdout=open(folder / f'log-{kind}-{n}.txt', 'w'), stderr=subprocess.STDOUT, env=lean) for n, who in enumerate(ids[n::jobs] for n in range(jobs)) if who]
    for one in running: one.wait()
font = ImageFont.load_default(16)
for name in ids:
    rows = [r for r in (['fall'] if kind == 'falls' else ['start', 'curve', 'stop', 'land']) if (pictures / f'{name}-{r}-1.png').exists()]
    if not rows: print(f'{name}: no pictures'); continue
    page = Image.new('RGB', (6 * 480, len(rows) * 270))
    pen = ImageDraw.Draw(page)
    for y, row in enumerate(rows):
        for n in range(6):
            file = pictures / f'{name}-{row}-{n + 1}.png'
            if file.exists(): page.paste(Image.open(file).convert('RGB'), (n * 480, y * 270))
        pen.text((6, y * 270 + 4), row, fill='white', font=font, stroke_width=2, stroke_fill='black')
    page.save(folder / f'{name}{"-falls" if kind == "falls" else ""}.jpg', quality=88)
    print(folder / f'{name}.jpg')
