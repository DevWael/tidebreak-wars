#!/usr/bin/env python3
"""Puts what the judges of the inspection said into docs/long-run: marks into pieces.md, words into found.md, life and movement into life.md, the order of the work into worst.md.

  tools/inspect_marks.py [FOLDER] [BEFORE] [FIRST]     docs/long-run/judges-three, judges-two and judges without a word

FOLDER and BEFORE have a JSON file of each judge, see docs/long-run/judge.md. Files called rows-* are about rows of six pictures (judge-rows.md), files
called old-* about sheets of the time of BEFORE that were put among the new ones: what differs there is the error of the measure and not the game.
counted.csv and old-counted.csv in FOLDER say how many points of a piece change at rest (tools/inspect_rows.py).

docs/long-run/built.csv says how many of each one player builds in a match: counted with `armies 2v2 16 Hard minutes=30` of src/SpeedTest.
"""
import collections, csv, json, pathlib, statistics, subprocess, sys

root = pathlib.Path(__file__).resolve().parent.parent
docs = root / 'docs/long-run'
units = {u['id']: u for u in csv.DictReader(open(root / 'data/game/units.csv'))}
armies = {'nato': 'NATO', 'soviet': 'Soviet Union', 'all': 'both', 'none': 'nobody', 'usa': 'United States', 'north-korea': 'North Korea'}
title = lambda i: f"{units[i]['name']} ({armies.get(units[i]['army'], units[i]['army'].capitalize())})" # as in tools/long_run.py
QUESTIONS = ['near', 'above', 'idle', 'move', 'world', 'shot', 'card']
COLUMN = {'near': 1, 'above': 2, 'idle': 3, 'move': 4, 'world': 5, 'shot': 6, 'card': 10}
# From the height of play one sees the shape, the shot and the movement. Near and the menu come less often.
SHARE = {'near': 1.5, 'above': 2, 'idle': 1, 'move': 1, 'world': 1, 'shot': 1.5, 'card': 0.5}

GOAL = 8 # what 1.0 wants of every piece that a player often sees

ROWS = ['rest', 'start', 'curve', 'stop', 'up']
now, then, first = (pathlib.Path(sys.argv[n]) if len(sys.argv) > n else docs / usual for n, usual in ((1, 'judges-three'), (2, 'judges-two'), (3, 'judges')))
DAYS = 'January 2, 2027, in brackets those of December 31, 2026 and January 1, 2027 ([inspection.md](inspection.md), [second.md](second.md), [third.md](third.md))'


def read(folder, start=''):
    """What was said about each piece in the files that begin like this."""
    all_ = collections.defaultdict(list)
    for file in sorted(folder.glob('*.json')):
        if ('old-' if file.name.startswith('old-') else '') + ('rows-' if 'rows-' in file.name else '') != start: continue
        for name, words in json.load(open(file)).items():
            if name not in units: sys.exit(f'{file}: {name} is not in units.csv')
            all_[name].append(words)
    return all_


def means(all_, questions): return {i: {q: statistics.mean(v) for q in questions if (v := [w[q] for w in words if w.get(q) is not None])} for i, words in all_.items()}
def together(of): return sum(SHARE[q] * m for q, m in of.items()) / sum(SHARE[q] for q in of)


said, rows, was, again, rows_again = read(now), read(now, 'rows-'), read(then), read(now, 'old-'), read(now, 'old-rows-')
very_first = means(read(first), QUESTIONS)
marks, before, old, alive, alive_old = means(said, QUESTIONS), means(was, QUESTIONS), means(again, QUESTIONS), means(rows, ROWS), means(rows_again, ROWS)
whole, whole_was, whole_first = ({i: together(of) for i, of in m.items() if of} for m in (marks, before, very_first))
counted, counted_old = ({r['type']: float(r['percent']) for r in csv.DictReader(open(f)) if r['points'] != '0'} if (f := now / name).exists() else {} for name in ('counted.csv', 'old-counted.csv'))


def lively(i):
    """The same as whole, but rest and movement come from six pictures each and not from two."""
    of, six = dict(marks[i]), alive.get(i, {})
    if 'rest' in six: of['idle'] = six['rest']
    if moves := [six[q] for q in ROWS[1:] if q in six]: of['move'] = statistics.mean(moves)
    return together(of)


order_by = {i: lively(i) for i in whole}

# How often a player sees it: how many of them one player builds in a match, on average. What stands in every base from the start counts as one more.
made = collections.defaultdict(float, {r['type']: float(r['for_each_player']) for r in csv.DictReader(open(docs / 'built.csv'))})
START = {'harbour-command', 'bastion'}
FIRST = ['skiff-lancer', 'halberd', 'bastion', 'pike', 'riflemen', 'harbour-command'] # the brief names them


def seen(i):
    """0.4 to 1: what comes in hundreds counts two and a half times as much as what nobody builds."""
    return 1.0 if i in FIRST else min(1.0, 0.4 + 0.6 * (made[i] + (i in START)) ** 0.5 / 3)


page = docs / 'pieces.md'
subprocess.run([sys.executable, str(root / 'tools/long_run.py')], check=True, stdout=subprocess.DEVNULL)
lines, names = page.read_text().splitlines(), {title(i): i for i in units}
plain = lambda m: f'{m:.1f}'.rstrip('0').rstrip('.')
for n, line in enumerate(lines):
    cells = [c.strip() for c in line.strip('|').split('|')]
    if not line.startswith('| ') or len(cells) != 11 or (i := names.get(cells[0])) not in marks: continue
    for q, c in COLUMN.items(): cells[c] = plain(marks[i][q]) + (f" ({', '.join(earlier)})" if (earlier := [plain(m[i][q]) for m in (very_first, before) if q in m.get(i, {})]) else '') if q in marks[i] else '—' if q == 'shot' and not units[i]['weapon'] else cells[c]
    lines[n] = '| ' + ' | '.join(cells) + ' |'
page.write_text('\n'.join(lines).replace('Marks are 0 to 10, empty', f'Marks are 0 to 10: those of {DAYS}. Empty', 1) + '\n')

was_ = lambda i: ' | '.join(f'{m[i]:.1f}' if i in m else '' for m in (whole_first, whole_was))
clean = lambda s: ' '.join(str(s).replace('|', '/').split()).rstrip('.')
out = ['# What the judges found', '', 'Written by `tools/inspect_marks.py` from what fresh judges said about the sheets of `tools/inspect.sh` ([inspection.md](inspection.md), [second.md](second.md), [third.md](third.md)). For each piece the worst thing, and the one change that would help most. The marks are in [pieces.md](pieces.md).', '']
for tab, name in [('structures', 'Buildings'), ('defences', 'Defences'), ('vehicles', 'Vehicles'), ('infantry', 'Soldiers'), ('aircraft', 'Aircraft'), ('ships', 'Ships'), ('none', 'Places, parts and what is not built')]:
    out += [f'## {name}', '', '| Piece | First | Second | Now | The worst | What would help most |', '| --- | --- | --- | --- | --- | --- |']
    out += [f"| {title(i)} | {was_(i)} | {whole[i]:.1f} | " + ' — '.join(clean(w['worst']) for w in said[i]) + ' | ' + ' — '.join(clean(w['change']) for w in said[i]) + ' |' for i in units if units[i]['tab'] == tab and i in whole]
    out.append('')
out += ['## What looks like a mistake', '', 'Said by judges who do not know the game, so some of it may be meant. What comes back in many pieces is put together in [inspection.md](inspection.md). A dead man who lies beside living ones, and aircraft that show their tail in the picture called front, come from the tool and not from the game.', '']
out += [f"- **{title(i)}:** {clean(w['broken'])}" for i in units for w in said.get(i, []) if w.get('broken')]
(docs / 'found.md').write_text('\n'.join(out) + '\n')

life = ['# Life and movement', '', 'Written by `tools/inspect_marks.py`. A judge saw six pictures in four seconds while a piece does nothing, and six in one second when it starts, turns and stops, or six while a building is put up ([judge-rows.md](judge-rows.md)). **Points that change:** how many of the points of the piece are not the same in all six pictures at rest, counted by `tools/inspect_rows.py` without ground, sky and plants. Whatever flies or swims is never quite still, so there it says little.', '']
for tab, name in [('structures', 'Buildings'), ('defences', 'Defences'), ('vehicles', 'Vehicles'), ('infantry', 'Soldiers'), ('aircraft', 'Aircraft'), ('ships', 'Ships'), ('none', 'Places, parts and what is not built')]:
    life += [f'## {name}', '', '| Piece | Points that change | At rest | Starts | Turns | Stops | Is put up | What should move and does not |', '| --- | --- | --- | --- | --- | --- | --- | --- |']
    life += [f"| {title(i)} | {f'{counted[i]:.0f} %' if i in counted else ''} | " + ' | '.join(plain(alive[i][q]) if q in alive.get(i, {}) else '—' for q in ROWS) + f" | {' — '.join(clean(w['dead']) for w in rows.get(i, []) if w.get('dead'))} |" for i in units if units[i]['tab'] == tab and i in alive]
    life.append('')
life += ['## What looks like a mistake in the rows', ''] + [f"- **{title(i)}:** {clean(w['odd'])}" for i in units for w in rows.get(i, []) if w.get('odd')]
(docs / 'life.md').write_text('\n'.join(life) + '\n')

order = sorted(whole, key=lambda i: -max(0, GOAL - order_by[i]) * seen(i))
out = ['# The worst fifty', '', 'Written by `tools/inspect_marks.py`. **First** is December 31, 2026, **second** January 1, **now** January 2, 2027, all from the same questions. **With six pictures**: rest and movement as in [life.md](life.md), everything else as in the column before it. The order comes from that: what is missing to 8, times how often a player sees it. How often: how many of it one player builds in a match, counted in matches of computers. The pieces that the brief names (Skiff, Halberd, Bastion, Pike, Riflemen, Harbour Command) count full.', '',
       '| | Piece | First | Second | Now | With six pictures | Weakest | For each player and match | Place before | The worst | What would help most |', '| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |']
place = {i: n for n, i in enumerate(sorted(whole_was, key=lambda i: -max(0, GOAL - whole_was[i]) * seen(i)), 1)}
word = {'near': 'near', 'above': 'from above', 'idle': 'idle', 'move': 'movement', 'world': 'world', 'shot': 'shot', 'card': 'card'}
for n, i in enumerate(order[:50], 1):
    low = sorted(marks[i], key=marks[i].get)[:2]
    out.append(f"| {n} | {title(i)} | {was_(i)} | {whole[i]:.1f} | {order_by[i]:.1f} | " + ', '.join(f'{word[q]} {plain(marks[i][q])}' for q in low) + f" | {made[i]:.1f} | {place.get(i, '')} | {clean(said[i][0]['worst'])} | {clean(said[i][0]['change'])} |")
(docs / 'worst.md').write_text('\n'.join(out) + '\n')

print(len(whole), 'pieces;', ', '.join(f'{q} {statistics.mean(m[q] for m in marks.values() if q in m):.1f}' for q in QUESTIONS))


def gaps(one, two, questions, ids=None):
    """Mean of two minus one, and the mean distance without its sign, for each question."""
    return {q: (statistics.mean(d), statistics.mean(map(abs, d)), max(map(abs, d)), len(d)) for q in questions if (d := [two[i][q] - one[i][q] for i in ids or two if q in one.get(i, {}) and q in two.get(i, {})])}


def tell(words, of): print(words, ', '.join(f'{q} {a:+.1f} (apart {b:.1f}, most {c:.1f}, {n})' for q, (a, b, c, n) in of.items()))


pairs = {i: w for i, w in said.items() if len(w) > 1}
tell('two judges now:', gaps(means({i: w[:1] for i, w in pairs.items()}, QUESTIONS), means({i: w[1:2] for i, w in pairs.items()}, QUESTIONS), QUESTIONS))
tell('the same old sheet, now against then (the error):', gaps(before, old, QUESTIONS))
tell('these pieces, new sheet now against old sheet now (the game):', gaps(old, marks, QUESTIONS, list(old)))
tell('these pieces, rows, new against old:', gaps(alive_old, alive, ROWS, list(alive_old)))
tell('all pieces, now against then:', gaps(before, marks, QUESTIONS))
print('rows:', ', '.join(f'{q} {statistics.mean(v):.1f}' for q in ROWS if (v := [m[q] for m in alive.values() if q in m])))
if both := [i for i in counted_old if i in counted]: print('points that change:', ' '.join(f'{i} {counted_old[i]:.0f}>{counted[i]:.0f}' for i in both))
print('worst:', ' '.join(order[:12]))

print('by kind, first, second, now:')
for tab in ('structures', 'defences', 'vehicles', 'infantry', 'aircraft', 'ships', 'none'):
    its = [i for i in whole if units[i]['tab'] == tab]
    print(tab, len(its), ' | '.join(f'{q} ' + ' '.join(f'{statistics.mean(v):.1f}' if (v := [m[i][q] for i in its if q in m.get(i, {})]) else '-' for m in (very_first, before, marks)) for q in QUESTIONS), '| all', ' '.join(f'{statistics.mean(v):.1f}' if (v := [m[i] for i in its if i in m]) else '-' for m in (whole_first, whole_was, whole)))
print('at 8 or more now:', sum(v >= 8 for v in whole.values()), 'of', len(whole))

# Where the points to 8 are missing, each piece times how often it is seen: what many share stands first.
missing = collections.Counter()
for i in whole:
    for q, m in marks[i].items(): missing[units[i]['tab'], q] += max(0, GOAL - m) * seen(i) * SHARE[q]
print('missing most:', ', '.join(f'{tab} {q} {v:.0f}' for (tab, q), v in missing.most_common(14)))
