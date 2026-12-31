#!/usr/bin/env python3
"""What each unit, defence and special building is good for in matches of computers: the table of docs/jobs.md.

  tools/jobs.py FOLDER           FOLDER holds NAME.csv and NAME-beats.csv of "armies table=NAME.csv beats=NAME-beats.csv", NAME with the level and the coast in it: J1-Hard-Storm
  tools/jobs.py FOLDER page      writes the table into docs/jobs.md, between the two marks there
"""
import collections, csv, pathlib, sys

root = pathlib.Path(__file__).resolve().parent.parent
units = {u['id']: u for u in csv.DictReader(open(root / 'data/game/units.csv'))}
small = ('Wadden', 'Nile')
jobs, now = {}, None  # what the card in the game says
for line in open(root / 'data/game/words.txt'):
    if line.startswith('['): now = line.strip()[1:-1]
    elif line.startswith('job:'): jobs[now] = line[4:].strip()
could, built, number, spent, lost, worth, killed, lived = (collections.Counter() for _ in range(8))
by = collections.defaultdict(collections.Counter)
for f in sorted(pathlib.Path(sys.argv[1]).glob('*-*-*.csv')):
    if f.stem.endswith('-beats'):
        for r in csv.DictReader(open(f)): by[r['type']][r['by']] += int(r['worth'])
        continue
    coast = 'small' if any(s in f.stem for s in small) else 'large'
    for r in csv.DictReader(open(f)):
        for key in (r['type'], (r['type'], coast)):
            could[key] += 1; built[key] += int(r['built']) > 0; number[key] += int(r['built']); spent[key] += int(r['spent'])
            lost[key] += int(r['lost']); worth[key] += int(r['lost_worth']); killed[key] += int(r['destroyed']); lived[key] += int(r['lived'])

share = lambda k: 100 * built[k] / could[k] if could[k] else 0
pays = lambda k: 100 * killed[k] / spent[k] if spent[k] else 0
rows = []
for id, u in units.items():
    if not could[id] or u['tab'] == 'none': continue
    rows.append((share(id) * min(100, pays(id)), id))
army = {'nato': 'NATO', 'soviet': 'Soviet', 'all': 'both'}
out = ['| Piece | Whose | Job | Built, large coasts | Small coasts | How many | Destroys for 100 paid | Falls after | What beats it |', '| --- | --- | --- | --- | --- | --- | --- | --- | --- |']
for _, id in sorted(rows):
    u = units[id]
    beats = ', '.join(units[b]['name'] for b, _ in by[id].most_common(3))
    fights = bool(u['weapon'])
    out.append(f"| {u['name']} | {army.get(u['army'], u['army'].capitalize())} | {jobs.get(id, '-')} | {share((id, 'large')):.0f} % | {share((id, 'small')):.0f} % | {number[id] / max(1, built[id]):.1f} | {f'{pays(id):.0f}' if fights and spent[id] else '-'} | {f'{lived[id] / lost[id] / 60:.1f} min' if lost[id] else '-'} | {beats or '-'} |")
def mark(id):
    """0 to 10. Half for how often it is built where it can be, on the coasts where it is built most, half for what it destroys for its price. Of those who do not shoot only the first is known."""
    often = max(share((id, 'large')), share((id, 'small')))
    return round(often / 20 + min(100, pays(id)) / 20) if units[id]['weapon'] else round(often / 10)

if sys.argv[2:] == ['page']:
    page = root / 'docs/jobs.md'; text = page.read_text(); a, b = '<!-- table -->\n', '<!-- end -->'
    page.write_text(text[:text.index(a) + len(a)] + '\n'.join(out) + '\n' + text[text.index(b):])
    # The marks of the question Use in the lists of the long run.
    whose = {'nato': 'NATO', 'soviet': 'Soviet Union', 'all': 'both', 'none': 'nobody', 'usa': 'United States', 'north-korea': 'North Korea'}
    marks = {f"{units[id]['name']} ({whose.get(units[id]['army'], units[id]['army'].capitalize())})": mark(id) for _, id in rows}
    lists = root / 'docs/long-run/pieces.md'; lines = lists.read_text().split('\n'); use = -1
    for n, line in enumerate(lines):
        cells = line.split('|')
        if line.startswith('| Piece |'): use = next((i for i, c in enumerate(cells) if c.strip() == 'Use'), -1)
        elif use > 0 and cells[1:] and cells[1].strip() in marks: cells[use] = f' {marks[cells[1].strip()]} '; lines[n] = '|'.join(cells)
    lists.write_text('\n'.join(lines))
else: print('\n'.join(out))
