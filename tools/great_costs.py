#!/usr/bin/env python3
"""What the great moments ask of a graphics card at their worst: layers that are see-through and looks into pictures for each point, counted by the
layer of tools/costs.py while tools/great.txt plays. No graphics card is needed.
  tools/great_costs.py FOLDER NAME[,NAME] [--game=/another/checkout] [--ages=0.5,1,3] [--shaders]    with --game: that one first, then this one, and the difference"""
import json, os, re, subprocess, sys
sys.argv, given = [sys.argv[0], '--compare'], sys.argv[1:]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
source = open(f'{ROOT}/tools/costs.py').read()
costs = {'__name__': 'costs', '__file__': f'{ROOT}/tools/costs.py'}
exec(compile(source[:source.index("\nif 'compare' in option")], 'costs.py', 'exec'), costs) # its ways of counting, not its beginning
option = dict((a[2:].split('=', 1) + [''])[:2] for a in given if a.startswith('--'))
rest = [a for a in given if not a.startswith('--')]
if len(rest) < 2: sys.exit(__doc__)
folder, names = os.path.abspath(rest[0]), rest[1].split(',')


def play(game, which):
    here = f'{folder}/{which}'
    os.makedirs(here, exist_ok=True)
    costs['layer'](here)
    path, shaders = costs['marked'](here, os.path.abspath(game))
    rows = {}
    for name in names:
        words = next(l for l in open(f'{ROOT}/tools/great.txt') if l.startswith(name + ' ')).split(' ', 1)[1].strip()
        asks = f'{here}/{name}'
        os.makedirs(asks, exist_ok=True)
        for f in os.listdir(asks): os.remove(f'{asks}/{f}')
        env = dict(os.environ, VK_LAYER_PATH=here, VK_INSTANCE_LAYERS='VK_LAYER_TIDEBREAK_looks', LOOKS_FOLDER=asks)
        ages = option.get('ages', '0.2,0.6,1.2,2,3,4.5,6,9')
        call = f"xvfb-run -a -s '-screen 0 640x360x24' timeout -k 5 900 '{os.environ['GODOT']}' --path '{path}' --audio-driver Dummy --fixed-fps 15 --rendering-method forward_plus --windowed --resolution 640x360 --verbose -- --great={asks} --rough --ages={ages} {words}"
        subprocess.run(call, shell=True, env=env, stdout=open(f'{asks}/log.txt', 'w'), stderr=subprocess.STDOUT)
        for n, age in enumerate(ages.split(',')):
            file = f'{asks}/{n:02}.txt'
            if os.path.exists(file): rows[f'{name} {age}'] = costs['read'](file, ([640, 360], [0] * 5, [0, 0]), shaders)
            else: print(f'{which}: {name} at {age} s was not counted, see {asks}/log.txt')
    json.dump(rows, open(f'{here}/costs.json', 'w'))
    return rows


old = play(option['game'], 'before') if option.get('game') else {}
new = play(ROOT, 'now')
print(f'{"moment, s after the blow":<28}{"see-through layers":>26}{"looks":>26}')
for row in new:
    text = ''
    for c in ('clear', 'looks'):
        v, b = new[row]['costs'][c], old.get(row, {}).get('costs', {}).get(c)
        text += f'{v:.2f}'.rjust(26) if b is None else f'{b:.2f} -> {v:.2f} ({(v / max(b, 0.001) - 1) * 100:+.0f}%)'.rjust(26)
    print(f'{row:<28}{text}')
for name in names:
    most = lambda rows, c: max((r['costs'][c] for k, r in rows.items() if k.startswith(name + ' ')), default=0)
    print(f'worst of {name}: layers ' + (f'{most(old, "clear"):.2f} -> ' if old else '') + f'{most(new, "clear"):.2f}, looks ' + (f'{most(old, "looks"):.1f} -> ' if old else '') + f'{most(new, "looks"):.1f}')
if 'shaders' in option:
    for name in names:
        row = max((r for r in new if r.startswith(name + ' ')), key=lambda r: new[r]['costs']['clear'])
        print(f'\n{row}:')
        for s, v in sorted(new[row]['shaders'].items(), key=lambda s: -s[1][0]):
            if s.startswith('clear') and v[0] > 0.01: print(f'  {s:<50}{v[0]:7.3f} layers{v[1]:8.2f} looks   before {old.get(row, {}).get("shaders", {}).get(s, [0])[0]:.3f}')
