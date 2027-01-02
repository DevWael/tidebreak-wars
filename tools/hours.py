#!/usr/bin/env python3
"""The same moment of a battle at six hours on each of the eight coasts, for docs/night-and-colour.md. See game/HoursRow.cs.
  tools/hours.py FOLDER [COAST ...] [--jobs=2] [--game=/another/checkout] [--hours=night,evening] [--spots=base,fight,near] [--more="--bare --preset=0"] [--size=1280x720]
  tools/hours.py --sheet SHEET.jpg FOLDER [COAST ...] [--spots=fight] [--hours=...] [--wide=640]      a row for each coast and spot, a column for each hour
  tools/hours.py --pair SHEET.jpg BEFORE NOW [COAST ...] [--spots=...] [--hours=...] [--wide=960]      before on the left, now on the right
  tools/hours.py --measure=1 FOLDER [FOLDER]      how far units stand out from the ground (needs pictures taken with --more=--bare), and how far the coasts are from each other, in steps of CIE Lab
It needs the same as tools/look.sh, and Pillow. ROUGH=1 leaves out the smooth edges."""
import concurrent.futures, os, pathlib, queue, re, signal, subprocess, sys, time
from PIL import Image, ImageDraw, ImageFont

COASTS = {'storm-coast': 'Storm Coast', 'salt-coast': 'Salt Coast', 'great-delta': 'Great Delta', 'fjords': 'Northern Fjords', 'coral': 'Coral Isles', 'estuary': 'Amber Estuary', 'ember': 'Ember Island', 'sunken': 'Sunken Harbour'}
STORY = {'bay': 'Bay of the Mount', 'nile-delta': 'Nile Delta', 'wadden-sea': 'Wadden Sea', 'white-sea': 'White Sea', 'malacca': 'Strait of Malacca'}  # only when they are named
words = [a for a in sys.argv[1:] if not a.startswith('--')]
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
root = pathlib.Path(option.get('game') or pathlib.Path(__file__).resolve().parent.parent)
HOURS = option.get('hours', 'morning,noon,evening,night,storm,stormnight').split(',')
SPOTS = option.get('spots', 'base,fight,near').split(',')
if not words: sys.exit(__doc__)
names = [w for w in words if w in COASTS | STORY] or list(COASTS)
rest = [w for w in words if w not in COASTS | STORY]
COASTS |= STORY


def put(sheet, draw, letters, file, x, y, wide, text):
    draw.text((x + 6, y + 2), text, (235, 235, 235), letters)
    if file.exists(): sheet.paste(Image.open(file).convert('RGB').resize((wide, wide * 9 // 16), Image.LANCZOS), (x, y + 24))


if 'sheet' in option or 'pair' in option:
    pair, folders = 'pair' in option, [pathlib.Path(f) for f in rest[1:]]
    wide = int(option.get('wide') or (960 if pair else 640))
    rows = [[(f / n / f'{s}-{h}.png', f'{n}, {s}, {h}, {w}') for f, w in zip(folders, ('before', 'now'))] for n in names for s in SPOTS for h in HOURS] if pair else [[(folders[0] / n / f'{s}-{h}.png', f'{n}, {s}, {h}') for h in HOURS] for n in names for s in SPOTS]
    high = wide * 9 // 16 + 28
    sheet = Image.new('RGB', (len(rows[0]) * (wide + 4), len(rows) * high), (20, 24, 34))
    draw, letters = ImageDraw.Draw(sheet), ImageFont.load_default(17)
    for y, row in enumerate(rows):
        for x, (file, text) in enumerate(row): put(sheet, draw, letters, file, x * (wide + 4), y * high, wide, text)
    sheet.save(rest[0], quality=86)
    sys.exit()

if 'measure' in option:
    import itertools
    import numpy as np
    sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
    sys.argv = sys.argv[:1]
    from land_contrast import lab, measure
    for hour in HOURS:
        line = f'{hour:11}'
        for f in rest:
            at, looks, stands = pathlib.Path(f), [], []
            for n in names:
                files = [at / n / f'{s}-{hour}.png' for s in SPOTS]
                if not all(f.exists() for f in files): continue
                looks.append(np.concatenate([lab(Image.open(f).convert('RGB').resize((160, 90))).reshape(-1, 3) for f in files]))
                stands += [m[0] for f in files if (b := f.with_name(f.stem + '-bare.png')).exists() and (m := measure(f, b))]
            # Between two coasts: the distance of the middles of their colour alone (a and b), and of their light and colour.
            far = [(np.linalg.norm((a.mean(0) - b.mean(0))[1:]), np.linalg.norm(a.mean(0) - b.mean(0))) for a, b in itertools.combinations(looks, 2)]
            line += f"  | light {np.mean([l[:, 0].mean() for l in looks]):5.1f}  coasts apart {np.mean([x[0] for x in far]):5.1f} in colour, the two nearest {min(x[0] for x in far):4.1f}" + (f"  units {np.mean(stands):5.1f}, the worst {min(stands):4.1f}" if stands else '') if far else '  | nothing'
        print(line)
    sys.exit()

folder, jobs = pathlib.Path(rest[0]).resolve(), int(option.get('jobs', 2))
homes = queue.SimpleQueue()
for n in range(jobs): homes.put(folder / f'home-{n}')


def take(name):
    (folder / name).mkdir(parents=True, exist_ok=True)
    home, size = homes.get(), option.get('size', '1280x720')
    home.mkdir(exist_ok=True)
    began, log = time.time(), folder / name / 'log.txt'
    with open(log, 'w') as out:
        subprocess.run(['xvfb-run', '-a', '-s', f'-screen 0 {size}x24', 'timeout', '-k', '5', os.environ.get('LIMIT', '1500'), os.environ['GODOT'], '--path', str(root / 'game'), '--audio-driver', 'Dummy', '--fixed-fps', '15', '--rendering-method', 'forward_plus', '--windowed', '--resolution', size,
                        '--', f'--hours-row={folder / name}', f'--map={COASTS[name]}', f"--hours={','.join(HOURS)}", f"--spots={','.join(SPOTS)}", *(['--rough'] if os.environ.get('ROUGH') else []), *option.get('more', '').split()], stdout=out, stderr=out,
                       env={**os.environ, 'XDG_DATA_HOME': str(home), 'MALLOC_ARENA_MAX': '2', 'DOTNET_GCConserveMemory': '8'})
    homes.put(home)
    wrong = sorted({l.strip()[:160] for l in log.read_text(errors='replace').splitlines() if re.search(r'Exception|SHADER ERROR|SCRIPT ERROR', l)})
    print(name, sum((folder / name / f'{s}-{h}.png').exists() for s in SPOTS for h in HOURS), 'pictures', f'{time.time() - began:.0f} s', *wrong, flush=True)


with concurrent.futures.ThreadPoolExecutor(jobs) as pool: list(pool.map(take, names))
