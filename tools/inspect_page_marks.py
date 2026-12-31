#!/usr/bin/env python3
"""Puts what the judges of the pages and of the coasts said into docs/long-run: all marks into pages.md and coasts.md, each with its worst fifty first.

  tools/inspect_page_marks.py     reads docs/long-run/judges-pages and docs/long-run/judges-coasts, a JSON file of each judge

The questions are in docs/long-run/judge-pages.md and docs/long-run/judge-coasts.md, how it was done is in docs/long-run/inspection.md.
"""
import collections, json, pathlib, re, statistics

docs = pathlib.Path(__file__).resolve().parent.parent / 'docs/long-run'
clean = lambda s: ' '.join(str(s or '').replace('|', '/').split()).rstrip('.')
plain = lambda m: '—' if m is None else f'{m:.1f}'.rstrip('0').rstrip('.')


def read(folder):
    said = collections.defaultdict(list)
    for file in sorted((docs / folder).glob('*.json')):
        for name, words in json.load(open(file)).items(): said[name].append(words)
    return said


def mean(said, name, question):
    given = [w[question] for w in said[name] if w.get(question) is not None]
    return statistics.mean(given) if given else None


def whole(marks, share):
    given = {q: m for q, m in marks.items() if m is not None}
    return sum(share[q] * m for q, m in given.items()) / sum(share[q] for q in given)


def told(said, share, what):
    means = {q: [m[q] for m in said.values() if m[q] is not None] for q in share}
    print(len(said), what + ';', ', '.join(f'{q} {statistics.mean(v):.1f}' for q, v in means.items() if v))


def pages():
    said = read('judges-pages')
    if not said: return
    # What stops a player or cannot be read counts more than what is only plain.
    share = {'clear': 1.5, 'lean': 1, 'fits': 1.5, 'right': 1, 'picture': 1}
    # How often a player sees it: decided by hand, the first line that fits counts. In every match, at every start, now and then, seldom.
    often = [(r'(base|structures|unit|commander|army|place|late-.*|power-.*|short|strike|rebuild)$', 1.0), (r'(home.*|start(-new|-all|-country|-coasts|-teams)?|loading.*|victory|defeat|pause)$', 0.95),
             (r'(coast(-new|-continue)?|missions|missions-won|fleet|options|gameplay|graphics|daily|medals|victory-.*|structure.*)$', 0.8),
             (r'(start-.*|coast-.*|mouse|keys|controls|sound|video|view|language|orders|saves|replays|record|rivals|players-list|together|together-(list|host|guest|plan)|rival-.*|allies.*|patrol.*|own|parts.*|isle-.*|shared.*|sharp.*|pad.*|help|rules)$', 0.65), (r'.*', 0.5)]
    ours = {'parts', 'parts-battle', 'faces', 'faces-cards', 'medal-art'} # sheets for who works on the game: no player sees them
    seen = lambda n: 0 if n in ours else next(s for pattern, s in often if re.match(pattern, n))
    marks = {n: {q: mean(said, n, q) for q in share} for n in said}
    all_in_all = {n: whole(m, share) for n, m in marks.items()}
    order = sorted(said, key=lambda n: -(10 - all_in_all[n]) * seen(n))
    out = ['# The pages and panels', '', 'Written by `tools/inspect_page_marks.py` from what fresh judges said about the sheets of `tools/inspect_pages.py`. How it was done, and what comes back on many pages: [inspection.md](inspection.md). The names are those of `tools/screens.sh`: `tools/inspect_pages.py FOLDER NAME` takes a page again.', '',
           '## The worst fifty', '', 'The order: what is missing to 10, times how often a player sees the page (1 in every match, 0.5 seldom; decided by hand in the tool). The sheets for our own work (parts, parts-battle, faces, faces-cards, medal-art) are marked below, but no player sees them, so they are not in this list.', '',
           '| | Page | All in all | Weakest | Seen | The worst | What would help most |', '| --- | --- | --- | --- | --- | --- | --- |']
    for k, n in enumerate(order[:50], 1):
        low = sorted((q for q in share if marks[n][q] is not None), key=marks[n].get)[:2]
        out.append(f"| {k} | {n} | {all_in_all[n]:.1f} | " + ', '.join(f'{q} {plain(marks[n][q])}' for q in low) + f" | {seen(n)} | {clean(said[n][0]['worst'])} | {clean(said[n][0]['change'])} |")
    out += ['', '## All marks', '', '| Page | All in all | ' + ' | '.join(q.capitalize() for q in share) + ' | The worst | What would help most |', '| --- | ' + '--- | ' * (len(share) + 3)]
    out += [f'| {n} | {all_in_all[n]:.1f} | ' + ' | '.join(plain(marks[n][q]) for q in share) + ' | ' + ' — '.join(clean(w['worst']) for w in said[n]) + ' | ' + ' — '.join(clean(w['change']) for w in said[n]) + ' |' for n in sorted(said)]
    out += ['', '## What looks like a mistake', '', 'Said by judges who do not know the game, so some of it may be meant.', '']
    out += [f"- **{n}:** {clean(w['broken'])}" for n in sorted(said) for w in said[n] if w.get('broken')]
    (docs / 'pages.md').write_text('\n'.join(out).replace(' \n', '\n') + '\n')
    told(marks, share, 'pages')
    print('worst:', ' '.join(order[:15]))


def coasts():
    said = read('judges-coasts')
    if not said: return
    share = {'land': 1.5, 'sea': 1.5, 'light': 1, 'storm': 1, 'own': 1, 'clear': 1.5}
    marks = {n: {q: mean(said, n, q) for q in share} for n in said}
    out = ['# The coasts', '', 'Written by `tools/inspect_page_marks.py` from what fresh judges said about the sheets of `tools/inspect_coasts.py`: eight places of each coast at noon, in the evening, at night and in a storm. How it was done, and what comes back on many coasts: [inspection.md](inspection.md).', '',
           '| Coast | All in all | ' + ' | '.join(q.capitalize() for q in share) + ' | The worst | What would help most |', '| --- | ' + '--- | ' * (len(share) + 3)]
    out += [f'| {n} | {whole(marks[n], share):.1f} | ' + ' | '.join(plain(marks[n][q]) for q in share) + ' | ' + ' — '.join(clean(w['worst']) for w in said[n]) + ' | ' + ' — '.join(clean(w['change']) for w in said[n]) + ' |' for n in sorted(said, key=lambda n: whole(marks[n], share))]
    worst = sorted(((p['mark'], n, k, p) for n in said for w in said[n] for k, p in enumerate(w.get('places', [])) if p.get('mark') is not None), key=lambda x: x[:3])
    out += ['', '## The worst fifty places', '', '| | Coast | Where | Mark | The worst | What would help most |', '| --- | --- | --- | --- | --- | --- |']
    out += [f"| {k} | {n} | {clean(p['where'])} | {plain(mark)} | {clean(p['worst'])} | {clean(p['change'])} |" for k, (mark, n, _, p) in enumerate(worst[:50], 1)]
    out += ['', '## What looks like a mistake', '', 'Said by judges who do not know the game, so some of it may be meant.', '']
    out += [f"- **{n}:** {clean(w['broken'])}" for n in sorted(said) for w in said[n] if w.get('broken')]
    (docs / 'coasts.md').write_text('\n'.join(out) + '\n')
    told(marks, share, 'coasts')


pages()
coasts()
