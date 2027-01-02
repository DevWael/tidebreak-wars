#!/usr/bin/env python3
"""The table of docs/abilities.md: how often computers use each ability, from the output of the match tool.
  tools/ability_table.py Medium=FILE Hard=FILE Admiral=FILE      files of "abilities count N LEVEL"
"""
import csv, pathlib, sys
root = pathlib.Path(__file__).resolve().parent.parent
names = {a['id']: a['name'] for a in csv.DictReader(open(root / 'data/game/abilities.csv'))}
units = {u['id']: u['name'] for u in csv.DictReader(open(root / 'data/game/units.csv'))}
levels = {}
for word in sys.argv[1:]:
    level, file = word.split('=', 1)
    for line in open(file):
        p = line.split()
        if len(p) == 8 and p[1] in units: levels.setdefault(tuple(p[:2]), {})[level] = p
head = [w.split('=')[0] for w in sys.argv[1:]]
print('| Ability | Unit | ' + ' | '.join(f'{h}: players who used it | units that used it, times each' for h in head) + ' |')
print('| --- | --- |' + ' --- | --- |' * len(head))
for (ability, unit), by in sorted(levels.items(), key=lambda k: (names.get(k[0][0], ''), k[0][1])):
    cells = []
    for h in head:
        p = by.get(h)
        cells += [f'{p[3]} of {p[2]}', f'{p[5]}, {p[6]}'] if p else ['-', '-']
    print(f"| {names.get(ability, ability)} | {units[unit]} | " + ' | '.join(cells) + ' |')
