#!/usr/bin/env python3
"""Photographs the largest village of every coast from 60 m and from the height of play: at noon, in the evening and, with --all, in the morning, at night and after a fight.
  tools/village_views.py FOLDER [COAST ...] [--jobs=2] [--only=near,far,evening] [--size=960x540] [--game=/another/checkout] [--more="--hud"]
  tools/village_views.py --sheet SHEET.jpg FOLDER [FOLDER] COAST ... [--views=near,far]     one folder, or before on the left and now on the right
  --only=war --more=--life-scare=143        people run in, doors fall shut, lamps go out     --only=after --warm=160 --more=--life-scare=30        who comes back first has a broom
It needs the same as tools/look.sh, and Pillow."""
import concurrent.futures, json, os, pathlib, queue, re, signal, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

words = [a for a in sys.argv[1:] if not a.startswith('--')]
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
root = pathlib.Path(option.get('game') or pathlib.Path(__file__).resolve().parent.parent)
# The middle of the village, as  godot --headless --path game -- --landmap=FOLDER  prints it. Those of Malacca, the Wadden Sea and the White Sea stand beyond the edge of the map.
PLACES = {'bay': (330, 278), 'coral': (735, 228), 'ember': (599, 516), 'estuary': (430, 476), 'fjords': (530, 458), 'great-delta': (730, 618), 'malacca': (636, 522, -1.57), 'nile-delta': (322, 364), 'salt-coast': (862, 229), 'storm-coast': (1146, 801), 'sunken': (866, 1062), 'wadden-sea': (356, -50, 0.0001), 'white-sea': (684, 384, -1.57)}
TITLES = {f.stem: json.load(open(f))['title'] for f in sorted((root / 'data/maps').glob('*.json'))}
TICKS = int(re.search(r'const int TicksPerSecond = (\d+)', ''.join(f.read_text() for f in (root / 'src/Rules').glob('*.cs'))).group(1))
# second of the match, zoom, how dark
VIEWS = {'near': (140, 60, 0), 'far': (140, 205, 0), 'evening': (145, 60, 0.45), 'lamps': (147, 60, 0.72), 'morning': (20, 60, 0.12), 'night': (150, 60, 1), 'close': (140, 30, 0), 'dusk-far': (145, 205, 0.45), 'war': (158, 60, 0.72), 'after': (170, 34, 0)}
chosen = [v for v in VIEWS if v in option['only'].split(',')] if option.get('only') else ['near', 'far', 'evening'] if 'all' not in option else list(VIEWS)

if 'sheet' in option:
    sheet, rest = words[0], words[1:]
    folders, names = [w for w in rest if w not in PLACES], [w for w in rest if w in PLACES] or list(PLACES)
    views = option['views'].split(',') if option.get('views') else ['near', 'far']
    across = int(option.get('across', 2))
    WIDE, HIGH, GAP = 1920 // across, 1080 // across, 24
    cells = [(n, v, f) for n in names for v in views for f in folders]
    whole = Image.new('RGB', (across * (WIDE + 4), -(-len(cells) // across) * (HIGH + GAP)), (20, 24, 34))
    draw, letters = ImageDraw.Draw(whole), ImageFont.load_default(17)
    for k, (name, view, folder) in enumerate(cells):
        x, y, file = k % across * (WIDE + 4), k // across * (HIGH + GAP), pathlib.Path(folder) / name / f'{view}.png'
        draw.text((x + 6, y + 2), TITLES[name] + ('' if len(views) == 1 else f', {view}') + ('' if len(folders) == 1 else ', now' if k % 2 else ', before'), (235, 235, 235), letters)
        if file.exists(): whole.paste(Image.open(file).convert('RGB').resize((WIDE, HIGH), Image.LANCZOS), (x, y + GAP))
    whole.save(sheet, quality=86)
    sys.exit()
if not words: sys.exit(__doc__)

folder, jobs = pathlib.Path(words[0]).resolve(), int(option.get('jobs', 2))
homes = queue.SimpleQueue()
for n in range(jobs): homes.put(folder / f'home-{n}')


def take(name):
    x, z, *turned = PLACES[name] # and how far the view is turned
    back = 1.7 if turned else 1 # the camera stays over the map, so what is beyond the edge is seen from a little further away
    at = ';'.join(f'{VIEWS[v][0] * TICKS},{x},{z},{VIEWS[v][1] * (back if VIEWS[v][1] < 100 else 1):.0f},{v},{turned[0] if turned else 0},{VIEWS[v][2]}' for v in sorted(chosen, key=lambda v: VIEWS[v][0]))
    (folder / name).mkdir(parents=True, exist_ok=True)
    files, home = [folder / name / f'{v}.png' for v in chosen], homes.get()
    home.mkdir(exist_ok=True)
    with open(folder / name / 'log.txt', 'w') as log:
        game = subprocess.Popen(['sh', str(root / 'tools/look.sh'), str(folder / name), at, option.get('size', '960x540'), f'--map={TITLES[name]}', '--quality=High', '--day=Night', '--bases', f"--warm={option.get('warm', 75)}", *option.get('more', '').split()], stdout=log, stderr=log, env={**os.environ, 'XDG_DATA_HOME': str(home), 'LIMIT': '900'}, start_new_session=True)
        began, late = time.time(), 0
        while game.poll() is None:
            time.sleep(1)
            late += all(f.exists() and f.stat().st_mtime > began for f in files)
            if late > 3:
                os.killpg(game.pid, signal.SIGTERM)
                game.wait()
    homes.put(home)
    print(name, sum(f.exists() and f.stat().st_mtime > began for f in files), 'of', len(files), f'{time.time() - began:.0f} s', flush=True)


with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
    list(pool.map(take, words[1:] or PLACES))
