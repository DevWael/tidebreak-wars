#!/usr/bin/env python3
"""Writes the lists of all pieces of the game for docs/long-run/pieces.md. Marks that stand there already are kept.

  tools/long_run.py
"""
import collections, csv, json, pathlib, re

root = pathlib.Path(__file__).resolve().parent.parent
page = root / 'docs/long-run/pieces.md'
old = {}
if page.exists():
    for line in page.read_text().splitlines():
        cells = [c.strip() for c in line.strip('|').split('|')]
        if line.startswith('| ') and len(cells) > 2: old[cells[0]] = cells

def table(out, title, names, columns):
    out += [f'## {title} ({len(names)})', '', '| ' + ' | '.join(['Piece', *columns]) + ' |', '|' + ' --- |' * (len(columns) + 1)]
    for name in names:
        kept = old.get(name, [])
        out.append('| ' + ' | '.join([name, *(kept[1:] if len(kept) == len(columns) + 1 else [''] * len(columns))]) + ' |')
    out.append('')

units = list(csv.DictReader(open(root / 'data/game/units.csv')))
armies = {'nato': 'NATO', 'soviet': 'Soviet Union', 'all': 'both', 'none': 'nobody', 'usa': 'United States', 'north-korea': 'North Korea'}
army = lambda u: armies.get(u['army'], u['army'].capitalize())
kinds = [('Buildings', 'structures'), ('Defences', 'defences'), ('Vehicles', 'vehicles'), ('Soldiers', 'infantry'), ('Aircraft', 'aircraft'), ('Ships', 'ships'), ('Places, parts and what is not built', 'none')]
look = ['Near', 'From above', 'Idle', 'Movement', 'World', 'Shot', 'Hit and fall', 'Sound', 'Use', 'Card']
out = ['# All pieces', '', 'Written by `tools/long_run.py` from the tables of the game. Marks are 0 to 10, empty is not looked at yet, a line means that the question does not fit. What the questions mean and in which order the work goes: [../long-run.md](../long-run.md).', '']
for title, tab in kinds:
    table(out, title, [f"{u['name']} ({army(u)})" for u in units if u['tab'] == tab], look)
table(out, 'Big weapons', [next(u['name'] for u in units if u['id'] == p['id']) + ', the strike' for p in csv.DictReader(open(root / 'data/game/powers.csv'))], ['Warning', 'Flight', 'Blow', 'What stays', 'Sound', 'Use'])
table(out, 'Special abilities', [k for k in dict.fromkeys(u['ability'] for u in units) if k], ['One sees it', 'One hears it', 'Use', 'Computer uses it'])
table(out, 'Coasts', sorted(json.load(open(f))['title'] for f in (root / 'data/maps').glob('*.json') if not f.stem.startswith('practice')), ['Low water', 'High water', 'Night', 'Weather', 'Near', 'Villages', 'Deciding place', 'Fair', 'Speed'])
pages = sorted({re.sub(r'(?<=[a-z])(?=[A-Z])', ' ', f.stem.split('.')[0]) for f in (root / 'game').glob('*.cs') if re.search(r'(Screen|Page|Panel|Bar|Card|Menu|Menus)$', f.stem.split('.')[0])})
table(out, 'Pages and panels', pages, ['3 seconds', 'Nothing too much', 'Answers', 'Mouse and keys', 'Controller', '13 languages', 'Picture'])
shaders = sorted(f.stem for f in (root / 'game').glob('*.gdshader'))
table(out, 'Drawings (shaders)', shaders, ['Look', 'Looks into pictures', 'ms on the Mac'])
page.write_text('\n'.join(out).rstrip() + '\n')
print(sum(1 for l in out if l.startswith('| ') and '---' not in l and not l.startswith('| Piece')), 'pieces')
