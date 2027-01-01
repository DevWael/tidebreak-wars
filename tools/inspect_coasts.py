#!/usr/bin/env python3
"""Takes the same places of every coast at noon, in the evening, at night and in its worst weather, and puts them on one sheet for each coast.
  tools/inspect_coasts.py FOLDER [COAST ...] [--jobs=2] [--sheets] [--lacking] [--hours=noon,evening]
COAST is the name of a file in data/maps. Without a name: all that can be played. --sheets makes only the sheets again, --lacking takes only the pictures that are not there.
--named takes only the places and hours in docs/long-run/mistakes.csv, where judges saw a mistake; each coast gets one sheet of them, NAME-named.jpg.
The places come from the map: the first home and its harbour, the great place in the middle, a shore from near, and the coast from high up;
the shore and the harbour once more at Flood. It needs the same as tools/look.sh, and Pillow.
The questions for the judges are in docs/long-run/judge-coasts.md."""
import concurrent.futures, csv, json, os, pathlib, re, signal, subprocess, sys, tempfile, time
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
words = [a for a in sys.argv[1:] if not a.startswith('--')]
if not words:
    sys.exit(__doc__)
folder = pathlib.Path(words[0]).resolve()
jobs = next((int(a[7:]) for a in sys.argv if a.startswith('--jobs=')), 2)
ONLY = next((a[8:].split(',') for a in sys.argv if a.startswith('--hours=')), None)
coasts = {f.stem: json.load(open(f)) for f in sorted((root / 'data/maps').glob('*.json'))}
coasts = {n: c for n, c in coasts.items() if not c['practice'] and (len(words) == 1 or n in words[1:])}
SNOW, SAND = ('fjords', 'white-sea', 'estuary'), ('salt-coast', 'nile-delta', 'sunken') # as in WeatherClock.ClimateOf
TICKS = int(re.search(r'const int TicksPerSecond = (\d+)', ''.join(f.read_text() for f in (root / 'src/Rules').glob('*.cs'))).group(1))
EBB, FLOOD = 60 * TICKS, 242 * TICKS # soon after the sea is full: computers may win on points from 250 seconds on


NAMED = [(r['coast'], r['place'], h) for r in csv.DictReader(open(root / 'docs/long-run/mistakes.csv')) for h in r['hours'].split()] if '--named' in sys.argv else None


def places(coast):
    start = coast['starts'][0]
    middle = coast['forts'][0]['place'] if coast.get('forts') else [sum(b) / 2 for b in zip(coast['bridges'][0]['from'], coast['bridges'][0]['to'])] if coast.get('bridges') else coast['vents'][-1]['places'][0][0]
    shore = coast['starts'][-1]['harbour']
    return [(tick, f'{p[0] / 1000:.0f},{p[1] / 1000:.0f},{zoom}', turn, name) for tick, p, zoom, turn, name in [
        (EBB, start['land'], 205, 0, 'home'), (EBB, start['harbour'], 205, 0, 'harbour'), (EBB, middle, 205, 0, 'middle'), (EBB, middle, 80, 0.7, 'middle from near'), (EBB, shore, 60, 2.4, 'shore from near'),
        (EBB, middle, 420, 0, 'from high up'), (FLOOD, start['harbour'], 205, 0, 'harbour at Flood'), (FLOOD, shore, 60, 2.4, 'shore at Flood')]]


def hours(name):
    storm = 'Snow' if name in SNOW else 'Sand' if name in SAND else 'Rain'
    every = {'noon': ['--day=0'], 'evening': ['--day=Dusk'], 'night': ['--day=Night'], 'storm': ['--day=0', f'--weather={storm}:60']}
    return {h: every[h] for h in ONLY} if ONLY else every


def take(job):
    name, hour = job
    out = folder / name / hour
    out.mkdir(parents=True, exist_ok=True)
    views = ';'.join(f"{tick},{at},{place.replace(' ', '-')},{turn}" for tick, at, turn, place in places(coasts[name]) if (not NAMED or (name, place, hour) in NAMED) and ('--lacking' not in sys.argv or not (out / f"{place.replace(' ', '-')}.png").exists()))
    if not views:
        return
    with tempfile.TemporaryDirectory() as home, open(out / 'log.txt', 'w') as told:
        game = subprocess.Popen(['sh', str(root / 'tools/look.sh'), str(out), views, '1280x720', f"--map={coasts[name]['title']}", '--quality=High', *hours(name)[hour]], stdout=told, stderr=told, env={**os.environ, 'XDG_DATA_HOME': home, 'SMOOTH': '1', 'LIMIT': '1500'}, start_new_session=True)
        wanted, late, began = [out / f"{v.split(',')[4]}.png" for v in views.split(';')], 0, time.time()
        while game.poll() is None:
            time.sleep(5)
            late += 5 if all(f.exists() and f.stat().st_mtime > began for f in wanted) else 0
            if late > 60: # a short run may wait for ever for its shaders at the end (see Beside.AwaitEngine), long after the last picture
                os.killpg(game.pid, signal.SIGTERM)
                game.wait()
    wrong = sorted({line.strip()[:160] for line in (out / 'log.txt').read_text(errors='replace').splitlines() if re.search(r'Exception|SCRIPT ERROR', line)})
    print(name, hour, len(list(out.glob('*.png'))), 'pictures', *wrong, flush=True)


if '--sheets' not in sys.argv:
    with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
        list(pool.map(take, [(n, h) for n in coasts for h in hours(n)]))

letters = ImageFont.load_default(20)
if NAMED:
    for name in coasts:
        some = [(place, hour) for coast, place, hour in NAMED if coast == name and hour in hours(name) and (folder / name / hour / f"{place.replace(' ', '-')}.png").exists()]
        sheet = Image.new('RGB', (2 * 964, (len(some) + 1) // 2 * 568), (20, 24, 34))
        for n, (place, hour) in enumerate(some):
            x, y = n % 2 * 964, n // 2 * 568
            ImageDraw.Draw(sheet).text((x + 6, y + 2), f'{name}: {place}, {hour}', (235, 235, 235), letters)
            sheet.paste(Image.open(folder / name / hour / f"{place.replace(' ', '-')}.png").convert('RGB').resize((960, 540), Image.LANCZOS), (x, y + 26))
        sheet.save(folder / f'{name}-named.jpg', quality=88)
    sys.exit()
for name, coast in coasts.items():
    rows = [p[3] for p in places(coast)]
    # Two sheets, so that a judge sees the pictures large enough.
    for part, some in enumerate((rows[:4], rows[4:]), 1):
        sheet = Image.new('RGB', (4 * 644, len(some) * 390), (20, 24, 34))
        draw = ImageDraw.Draw(sheet)
        for y, place in enumerate(some):
            for x, hour in enumerate(hours(name)):
                draw.text((x * 644 + 6, y * 390 + 2), f"{name}: {place}, {hour}", (235, 235, 235), letters)
                file = folder / name / hour / f"{place.replace(' ', '-')}.png"
                if file.exists():
                    sheet.paste(Image.open(file).convert('RGB').resize((640, 360), Image.LANCZOS), (x * 644, y * 390 + 26))
                else:
                    print('LACKS', name, hour, place)
        sheet.save(folder / f'{name}-{part}.jpg', quality=90)
print(len(coasts), 'coasts in', folder)
