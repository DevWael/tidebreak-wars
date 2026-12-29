#!/usr/bin/env python3
"""Reads what `SpeedTest -- characters ... to=FILE` wrote: does each commander win as often as without a character, and can one tell them apart?
  tools/characters.py wins FILE ...            with and without, in the same matches, and how sure that is
  tools/characters.py traits MINUTE FILE ...   what each of them does, with a character
  tools/characters.py tell MINUTE FILE ...     how often a stranger names the commander from what one can see, with characters and without
Only plain Python. MINUTE is one of those of until=, for example 10 or 60."""
import csv, math, sys
from collections import defaultdict


def read(files):
    return [row for name in files for row in csv.DictReader(open(name))]


def wins(files):
    pairs = defaultdict(dict)
    for r in read(files):
        pairs[(r['map'], r['level'], r['rich'], r['country'], r['match'])][r['half']] = (float(r['won']), float(r['minutes']))
    groups = defaultdict(list)
    for (place, level, rich, country, _), halves in pairs.items():
        if len(halves) == 2:
            for key in ((place, level, rich, country), ('all', '', '', country), (place, level, rich, 'ALL')):
                groups[key].append(halves)
    last = None
    for key in sorted(groups):
        if key[:3] != last:
            print(' '.join(key[:3]).replace(' 1', ', money without end').replace(' 0', ''))
            last = key[:3]
        rows = groups[key]
        n = len(rows)
        old, new = sum(r['without'][0] for r in rows) / n, sum(r['with'][0] for r in rows) / n
        change = [r['with'][0] - r['without'][0] for r in rows]
        mean = sum(change) / n
        error = math.sqrt(sum((c - mean) ** 2 for c in change) / max(1, n - 1) / n)
        print(f"  {key[3]:12} {n:5} matches  {100 * old:5.1f}% -> {100 * new:5.1f}%  {100 * mean:+5.1f} ± {100 * error:.1f}   {sum(r['without'][1] for r in rows) / n:.0f} -> {sum(r['with'][1] for r in rows) / n:.0f} minutes")


def facts(row, minute):
    return {k[:-len(minute) - 1]: float(v) for k, v in row.items() if k.endswith('_' + minute)}


def traits(minute, files):
    rows = [r for r in read(files)]
    for half in ('without', 'with'):
        print(half)
        names = None
        for country in dict.fromkeys(r['country'] for r in rows):
            of = [facts(r, minute) for r in rows if r['country'] == country and r['half'] == half]
            if not of:
                continue
            if names is None:
                names = list(of[0])
                print(' ' * 12 + ''.join(f'{n[:8]:>9}' for n in names))
            print(f'{country:12}' + ''.join(f'{sum(o[n] for o in of) / len(of):9.2f}' for n in names))


def tell(minute, files):
    """The nearest of ten averages, each fact measured by how much it varies. Each match is judged by the averages of the matches in the other four fifths."""
    for half in ('without', 'with'):
        rows = [(r['country'], int(r['match']), {k: v for k, v in facts(r, minute).items() if k not in ('vents', 'lost')}) for r in read(files) if r['half'] == half]
        if not rows:
            continue
        names, countries, right, seen, taken = list(rows[0][2]), sorted({c for c, _, _ in rows}), defaultdict(int), defaultdict(int), defaultdict(int)
        for fold in range(5):
            learn, test = [r for r in rows if r[1] // 2 % 5 != fold], [r for r in rows if r[1] // 2 % 5 == fold]
            mean = {c: {n: sum(f[n] for k, _, f in learn if k == c) / max(1, sum(k == c for k, _, _ in learn)) for n in names} for c in countries}
            spread = {n: math.sqrt(sum((f[n] - mean[c][n]) ** 2 for c, _, f in learn) / len(learn)) + 1e-6 for n in names}
            for c, _, f in test:
                best = min(countries, key=lambda k: sum(min(9, ((f[n] - mean[k][n]) / spread[n]) ** 2) for n in names))
                seen[c] += 1
                right[c] += best == c
                if best != c:
                    taken[(c, best)] += 1
        print(f"{half}: named after {minute} minutes in {100 * sum(right.values()) / sum(seen.values()):.0f}% of {sum(seen.values())} matches (10% would be luck): " + ', '.join(f'{c} {100 * right[c] / seen[c]:.0f}%' for c in countries))
        print('   most often taken for another: ' + ', '.join(f'{a} for {b} {n}' for (a, b), n in sorted(taken.items(), key=lambda t: -t[1])[:6]))


if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else ''
    if what == 'wins':
        wins(sys.argv[2:])
    elif what == 'traits':
        traits(sys.argv[2], sys.argv[3:])
    elif what == 'tell':
        tell(sys.argv[2], sys.argv[3:])
    else:
        sys.exit(__doc__)
