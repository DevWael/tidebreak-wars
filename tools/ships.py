#!/usr/bin/env python3
"""Every ship at rest, starting, under way, in a curve, stopping and turning on the spot, from near and from 205 m, by day, at night and in a storm, and how it comes ashore (--hours=shore). See game/Inspect.Ships.cs.

  tools/ships.py FOLDER [NAME ...] [--hours=day,night,storm] [--jobs=2]    takes the pictures and puts each ship on a sheet, FOLDER/NAME.jpg
  tools/ships.py pairs OUT.jpg BEFORE NOW NAME[,NAME] [KEY,KEY]            two folders side by side, unmarked with --blind=SEED (then OUT.txt says which is which)
Build and import first. Needs GODOT, xvfb and Pillow.
"""
import os, pathlib, random, subprocess, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = pathlib.Path(__file__).resolve().parent.parent
SHIPS = 'lamplighter pike moray splinter bristler groundswell coxswain dovecote beeline ricochet seawall saltkeep hearthlight black-ice ninelink noonday night-net lenj drawbridge oxcart lenj-boat sea-tigers skiff-lancer'.split()
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
rest = [a for a in sys.argv[1:] if not a.startswith('--')]
WORDS = {'rest': 'at rest', 'behind': 'at rest, from behind', 'start': 'starts', 'sails': 'under way', 'curve': 'in a curve', 'stop': 'stops', 'turn': 'turns on the spot', 'in-1': 'comes ashore', 'in-2': 'on the line', 'in-3': 'on land', 'in-4': 'a few seconds later', 'out-1': 'goes back', 'out-2': 'is afloat'}
KEYS = {'day': ['rest', 'behind', 'start', 'sails', 'curve', 'stop', 'turn'], 'night': ['rest', 'sails'], 'storm': ['rest', 'sails'], 'shore': ['in-1', 'in-2', 'in-3', 'in-4', 'out-1', 'out-2']}
WIDE, HIGH = 640, 360
font = ImageFont.load_default(15)


def run(folder, names, hours):
    work = [(h, names[n::2] if len(names) > 12 else names) for h in hours for n in range(2 if len(names) > 12 else 1)]
    running, jobs = [], int(option.get('jobs', 2))
    (folder / 'pictures').mkdir(parents=True, exist_ok=True)
    for number, (hour, who) in enumerate(work):
        while len([r for r in running if r.poll() is None]) >= jobs: running[[r.poll() is None for r in running].index(True)].wait()
        running.append(subprocess.Popen(['xvfb-run', '-a', '-s', f'-screen 0 {WIDE}x{HIGH}x24', 'timeout', '-k', '5', str(150 + 60 * len(who)), os.environ['GODOT'], '--path', option.get('game', str(ROOT / 'game')), '--audio-driver', 'Dummy',
            '--fixed-fps', '30', '--rendering-method', 'forward_plus', '--windowed', '--resolution', f'{WIDE}x{HIGH}', '--', f'--inspect={folder}/pictures', '--rough', '--plain', '--quality=High', f'--sail={hour}', '--who=' + ','.join(who)],
            stdout=open(folder / f'log-{hour}-{number}.txt', 'w'), stderr=subprocess.STDOUT))
    for one in running: one.wait()


def sheet(folder, name, hours):
    shots = [(h, k, high) for h in hours for k in KEYS[h] for high in ('', '-high') if not ((k == 'behind' or h == 'shore') and high)]
    page = Image.new('RGB', (4 * WIDE, -(-len(shots) // 4) * HIGH), (18, 22, 26))
    pen = ImageDraw.Draw(page)
    for n, (hour, key, high) in enumerate(shots):
        file, (x, y) = folder / 'pictures' / f'{name}-{hour}-{key}{high}.png', (n % 4 * WIDE, n // 4 * HIGH)
        if file.exists(): page.paste(Image.open(file).convert('RGB'), (x, y))
        pen.text((x + 6, y + 4), f'{name}: {hour}, {WORDS[key]}{", from 205 m" if high else ""}', fill='white', font=font, stroke_width=2, stroke_fill='black')
    page.save(folder / f'{name}.jpg', quality=88)


def pairs(out, before, now, names, keys):
    luck = random.Random(int(option['blind'])) if 'blind' in option else None
    rows = [(n, k) for n in names for k in keys]
    page, told = Image.new('RGB', (2 * WIDE + 8, len(rows) * (HIGH + 6)), (18, 22, 26)), []
    pen = ImageDraw.Draw(page)
    for n, (name, key) in enumerate(rows):
        sides = [(before, 'before'), (now, 'now')]
        if luck and luck.random() < 0.5: sides.reverse()
        for side, (folder, word) in enumerate(sides):
            x, y = side * (WIDE + 8), n * (HIGH + 6)
            page.paste(Image.open(pathlib.Path(folder) / 'pictures' / f'{name}-{key}.png').convert('RGB'), (x, y))
            pen.text((x + 6, y + 4), f'{n + 1}{"AB"[side]} {name}' if luck else f'{name}, {word}', fill='white', font=font, stroke_width=2, stroke_fill='black')
        told.append(f'{n + 1} {name} {key}: A is {sides[0][1]}')
    page.save(out, quality=90)
    if luck: pathlib.Path(out).with_suffix('.txt').write_text('\n'.join(told) + '\n')


if not rest: sys.exit(__doc__)
if rest[0] == 'pairs': pairs(rest[1], rest[2], rest[3], rest[4].split(','), rest[5].split(',') if len(rest) > 5 else ['day-rest', 'day-sails', 'day-sails-high'])
else:
    folder, names, hours = pathlib.Path(rest[0]).resolve(), [w for a in rest[1:] for w in a.split(',')] or SHIPS, option.get('hours', 'day,night,storm').split(',')
    if 'sheets' not in option: run(folder, names, hours)
    for name in names: sheet(folder, name, hours)
