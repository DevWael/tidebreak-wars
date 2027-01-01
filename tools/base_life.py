#!/usr/bin/env python3
"""How buildings live while they stand there: pictures from near and from the height of play, a second and a half apart, on one sheet.
  tools/base_life.py FOLDER NAME[,NAME...] [--count=4] [--jobs=2] [--busy] [--loaded=0.9] [--old=GAME] [--size=480x270]      names as in data/game/units.csv
     --old: the game of another state (built and imported) on a row below. Writes FOLDER/NAME.jpg. See game/Inspect.Lives.cs and docs/bases-work.md."""
import os, pathlib, subprocess, sys
from PIL import Image, ImageDraw, ImageFont
root = pathlib.Path(__file__).resolve().parent.parent
rest = [a for a in sys.argv[1:] if not a.startswith('--')]
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
if len(rest) < 2: sys.exit(__doc__)
folder, names, count, jobs = pathlib.Path(rest[0]).resolve(), rest[1].split(','), int(option.get('count', 4)), int(option.get('jobs', 2))
size = option.get('size', '480x270')
lean = dict(os.environ, MALLOC_ARENA_MAX='2', DOTNET_GCConserveMemory='8', DOTNET_GCgen0size='0x4000000')
states = [('now', root / 'game')] + ([('old', pathlib.Path(option['old']))] if 'old' in option else [])
work = [(state, game, names[n::max(1, jobs // len(states))]) for state, game in states for n in range(max(1, jobs // len(states)))]
running = []
for number, (state, game, who) in enumerate(w for w in work if w[2]):
    (folder / state).mkdir(parents=True, exist_ok=True)
    more = [f'--{k}' + (f'={option[k]}' if option[k] else '') for k in ('busy', 'loaded', 'still-bases', 'ground') if k in option]
    running.append(subprocess.Popen(['xvfb-run', '-a', '-s', '-screen 0 1280x720x24', 'timeout', '-k', '5', '900', os.environ['GODOT'], '--path', str(game), '--audio-driver', 'Dummy', '--fixed-fps', '30', '--rendering-method', 'forward_plus',
        '--windowed', '--resolution', size, '--', f'--inspect={folder / state}', f'--lives={count}', '--rough', '--plain', '--quality=High', '--page-room=900', '--who=' + ','.join(who)] + more, stdout=open(folder / f'log-{state}-{number}.txt', 'w'), stderr=subprocess.STDOUT, env=lean))
for one in running: one.wait()
wide, high = map(int, size.split('x'))
font = ImageFont.load_default(16)
for name in names:
    page = Image.new('RGB', (count * wide, 2 * len(states) * high))
    pen = ImageDraw.Draw(page)
    for row, (state, kind) in enumerate((s[0], k) for k in ('near', 'play') for s in states[::-1]):
        for n in range(count):
            file = folder / state / f'{name}-{kind}-{n + 1}.png'
            if file.exists(): page.paste(Image.open(file).convert('RGB').resize((wide, high), Image.LANCZOS), (n * wide, row * high))
        pen.text((6, row * high + 4), f'{name} {state}', fill='white', stroke_fill='black', stroke_width=2, font=font)
    page.save(folder / f'{name}.jpg', quality=88)
