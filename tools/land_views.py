#!/usr/bin/env python3
"""Photographs the land of every coast from 15 m, from 60 m and from the height of play, by day, in the evening and in rain, to judge the ground alone.
  tools/land_views.py FOLDER [COAST ...] [--jobs=2] [--only=home-15,open-60] [--rain] [--smooth] [--size=960x540] [--game=/another/checkout] [--more="--bare-home"]
  tools/land_views.py --sheet SHEET.jpg FOLDER [FOLDER] COAST ... [--views=home-15,home-60]   one folder, or before on the left and now on the right
--places=FILE adds the remembered places (LandPlan.Place.cs): FILE has what  godot --headless --path game -- --landmap=/tmp/maps --places  prints.
home is the ground of the first base beside its middle, open is the land on the way to the front. --smooth: with smooth edges, slower. --rain adds the pictures in rain, in a program of their own.
It needs the same as tools/look.sh, and Pillow."""
import concurrent.futures, json, math, os, pathlib, queue, re, signal, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

words = [a for a in sys.argv[1:] if not a.startswith('--')]
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
root = pathlib.Path(option.get('game') or pathlib.Path(__file__).resolve().parent.parent)
coasts = {f.stem: json.load(open(f)) for f in sorted((root / 'data/maps').glob('*.json'))}
coasts = {n: c for n, c in coasts.items() if not c['practice']}
TICKS = int(re.search(r'const int TicksPerSecond = (\d+)', ''.join(f.read_text() for f in (root / 'src/Rules').glob('*.cs'))).group(1))
spots_of = {} # of each coast the first remembered place
for line in open(option['places']) if option.get('places') else []:
    if line.startswith('PLACE '): spots_of.setdefault(line.split()[1], tuple(float(n) for n in line.split()[2:4]))
VIEWS = (['place-40', 'place-205'] if spots_of else []) + ['home-15', 'home-60', 'home-205', 'open-15', 'open-60', 'open-205', 'home-60-evening', 'open-205-evening', 'home-60-rain', 'open-205-rain']

if 'sheet' in option:
    sheet, rest = words[0], words[1:]
    folders, names = [w for w in rest if w not in coasts], [w for w in rest if w in coasts]
    views = option['views'].split(',') if option.get('views') else VIEWS
    WIDE, HIGH, GAP = 960, 540, 26
    cells = [(n, v, f) for n in names for v in views for f in folders]
    whole = Image.new('RGB', (2 * WIDE + 6, (len(cells) + 1) // 2 * (HIGH + GAP)), (20, 24, 34))
    draw, letters = ImageDraw.Draw(whole), ImageFont.load_default(18)
    for k, (name, view, folder) in enumerate(cells):
        x, y, file = k % 2 * (WIDE + 6), k // 2 * (HIGH + GAP), pathlib.Path(folder) / name / f'{view}.png'
        draw.text((x + 6, y + 2), f"{name}, {view}" + ('' if len(folders) == 1 else ', now' if k % 2 else ', before'), (235, 235, 235), letters)
        if file.exists(): whole.paste(Image.open(file).convert('RGB').resize((WIDE, HIGH), Image.LANCZOS), (x, y + GAP))
    whole.save(sheet, quality=88)
    sys.exit()
if not words: sys.exit(__doc__)

folder, jobs = pathlib.Path(words[0]).resolve(), int(option.get('jobs', 2))
homes = queue.SimpleQueue()
for n in range(jobs): homes.put(folder / f'home-{n}')


def take(job):
    name, rain = job
    start = coasts[name]['starts'][0]
    (x, z), (fx, fz) = [[v / 1000 for v in start[k]] for k in ('land', 'front')]
    far = math.hypot(fx - x, fz - z) or 1
    way = ((fx - x) / far, (fz - z) / far)
    # Beside the middle, and a good way outside of the base.
    spots = {'home': (x - 30 * way[1] + 6, z + 30 * way[0] + 12), 'open': (x + 150 * way[0], z + 150 * way[1]), 'place': spots_of.get(name)}
    views = [v for v in VIEWS if v.endswith('rain') == rain and ('only' not in option or v in option['only'].split(',')) and spots[v.split('-')[0]]]
    if not views: return
    at = ';'.join(f"{60 * TICKS},{spots[v.split('-')[0]][0]:.0f},{spots[v.split('-')[0]][1]:.0f},{v.split('-')[1]},{v},0,{0.5 if 'evening' in v else 0}" for v in views)
    (folder / name).mkdir(parents=True, exist_ok=True)
    files, home = [folder / name / f'{v}.png' for v in views], homes.get()
    home.mkdir(exist_ok=True)
    with open(folder / name / f'log{"-rain" if rain else ""}.txt', 'w') as log:
        game = subprocess.Popen(['sh', str(root / 'tools/look.sh'), str(folder / name), at, option.get('size', '960x540'), f"--map={coasts[name]['title']}", '--quality=High', *(['--day=0', '--weather=Rain:60'] if rain else ['--day=Night']), *option.get('more', '').split()], stdout=log, stderr=log, env={**os.environ, 'XDG_DATA_HOME': str(home), **({'SMOOTH': '1'} if 'smooth' in option else {}), 'MALLOC_ARENA_MAX': '2', 'DOTNET_GCConserveMemory': '8', 'DOTNET_GCgen0size': '0x4000000', 'LIMIT': '1500'}, start_new_session=True)
        began, late = time.time(), 0
        while game.poll() is None:
            time.sleep(1)
            late += all(f.exists() and f.stat().st_mtime > began for f in files)
            if late > 3: # the pictures are there; its shaders it may keep for the next one a while longer
                os.killpg(game.pid, signal.SIGTERM)
                game.wait()
    homes.put(home)
    print(name, 'rain' if rain else '', sum(f.exists() and f.stat().st_mtime > began for f in files), 'of', len(files), f'{time.time() - began:.0f} s', flush=True)


with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
    list(pool.map(take, [(n, r) for n in (words[1:] or coasts) for r in ((False, True) if 'rain' in option else (False,))]))
