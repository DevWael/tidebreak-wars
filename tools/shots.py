#!/usr/bin/env python3
"""Takes the pictures of the pages anew, and says which of them no longer show the game as it is.

  tools/shots.py NAME ...      takes these: a file, its name without the ending, a group in [brackets], or with * for many
  tools/shots.py               takes all, one after the other (hours without a graphics card)
  tools/shots.py --old         names those that are older than the last change of a look they show. Exit 1 when there are any
  tools/shots.py --right NAME  somebody looked at these: they still show the game as it is, so they are not old any more
  tools/shots.py --page        writes the list of all pictures in docs/shots.md anew. --check only says whether every picture has its row
  --try=FOLDER                 leaves the finished pictures there and touches no page: look at them in full size first
  --jobs=2                     so many programs at once   --keep=FOLDER  keeps the raw pictures

The table is tools/shots.txt: which file, what of the game it shows, and how it is taken. It needs the same programs as tools/look.sh
(. /opt/tidebreak/env.sh). The dates come from git, so --old needs the whole history: git fetch --unshallow."""
import fnmatch
import os
import re
import shlex
import shutil
import signal
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SEEN, TABLE, PAGE = ROOT / 'tools/shots.seen', ROOT / 'tools/shots.txt', ROOT / 'docs/shots.md'
ENDS = ('.png', '.jpg', '.jpeg', '.webp', '.gif', '.svg')
MARK = '<!-- Below this line: tools/shots.py --page -->'


@dataclass
class Row:
    what: str      # a file, or a pattern
    group: str
    looks: list    # names of LOOKS, or nothing for one that stays
    shape: str     # which raw pictures, and how they are put together
    how: str       # the command, or why it stays


def table():
    """The looks (name: paths), the short words, and all rows."""
    looks, words, rows, group = {}, {}, [], ''
    for line in TABLE.read_text(encoding='utf8').splitlines():
        if not line.strip() or line.startswith('#'): continue
        if line.startswith('['): group = line.strip('[] '); continue
        if line.startswith('look '): name, paths = line[5:].split('=', 1); looks[name.strip()] = paths.split(); continue
        if line.startswith('word '): name, text = line[5:].split('=', 1); words[name.strip()] = text.strip(); continue
        parts = [p.strip() for p in line.split(' | ', 3)]
        if parts[1] == 'stays': rows.append(Row(parts[0], group, [], '', ' | '.join(parts[2:])))
        else: rows.append(Row(parts[0], group, parts[1].split(), parts[2], parts[3]))
    for row in rows:
        for name, text in words.items(): row.how = row.how.replace(f'<{name}>', text)
    return looks, words, rows


def files():
    out = subprocess.run(['git', 'ls-files', '-z', '--cached', '--others', '--exclude-standard'], cwd=ROOT, capture_output=True, check=True).stdout.decode()
    return sorted({f for f in out.split('\0') if f and (ROOT / f).is_file()})


def pictures(every):
    """Every picture that belongs to a page: not those of the game itself, and not the sketches of a page that is drawn with code."""
    return [f for f in every if f.lower().endswith(ENDS) and f.split('/')[0] in ('design', 'docs', 'wiki', 'README.md') or f.count('/') == 0 and f.lower().endswith(ENDS)]


def row_of(name, rows):
    """The first row that fits: a single file stands before its pattern."""
    return next((r for r in rows if r.what == name), None) or next((r for r in rows if fnmatch.fnmatchcase(name, r.what)), None)


def dates():
    """When each file and folder was last changed, as git has it."""
    if subprocess.run(['git', 'rev-parse', '--is-shallow-repository'], cwd=ROOT, capture_output=True, text=True).stdout.strip() == 'true':
        sys.exit('This copy has not the whole history, so nobody can say how old a picture is: git fetch --unshallow --filter=blob:none')
    last, now = {}, 0
    for line in subprocess.run(['git', '-c', 'core.quotepath=off', 'log', '--format=@%ct', '--name-only', '--no-renames'], cwd=ROOT, capture_output=True, text=True, check=True).stdout.splitlines():
        if line.startswith('@'): now = int(line[1:])
        elif line: last.setdefault(line, now)
    for line in subprocess.run(['git', 'status', '--porcelain', '-uall'], cwd=ROOT, capture_output=True, text=True).stdout.splitlines():
        path = ROOT / line[3:].strip('"')
        if path.is_file(): last[line[3:].strip('"')] = int(path.stat().st_mtime)
    return last


def models():
    import csv
    with open(ROOT / 'data/game/units.csv', encoding='utf8') as f: return {u['id']: u['model'] for u in csv.DictReader(f)}


def old(names, rows, looks):
    """Each picture with a look that was changed after it was taken, and the file that was changed."""
    last, model, known, found, looked = dates(), models(), {}, [], seen()
    here = [(f, when) for f, when in last.items() if f.startswith(('game/', 'design/shots/', 'wiki/')) and not f.endswith(('.import', '.uid')) and (ROOT / f).exists()]
    def newest(pattern):
        if pattern not in known: known[pattern] = max(((when, f) for f, when in here if fnmatch.fnmatchcase(f, pattern)), default=(0, ''))
        return known[pattern]
    for name in names:
        row = row_of(name, rows)
        if row is None or not row.looks: continue
        stem = Path(name).stem
        own = stem.split('-', 1)[-1]
        paths = [p.replace('{model}', model.get(own, own)).replace('{name}', stem).replace('{id}', own) for look in row.looks for p in looks[look]]
        when, why = max(newest(p) for p in paths)
        if max(last.get(name, 0), looked.get(name, 0)) < when: found.append((name, row, why))
    return found


def seen():
    """When a picture was taken or looked at, for those that came out the same as before: git knows nothing of them."""
    return {n: int(w) for n, w in (line.rsplit(' ', 1) for line in SEEN.read_text(encoding='utf8').splitlines())} if SEEN.exists() else {}


def note(names):
    know = {**seen(), **{n: int(time.time()) for n in names}}
    SEEN.write_text(''.join(f'{n} {w}\n' for n, w in sorted(know.items()) if (ROOT / n).exists()), encoding='utf8')


# ---- Taking them ----

def compose(shape, raw, out, name):
    """SHAPE: "a" one picture; "a+b/c+d" two rows; "a:0.5" at half the size; "a@X,Y,W,H" a part of it, in shares. "own" when the command writes the file itself."""
    from PIL import Image
    def one(word):
        word, _, scale = word.partition(':')
        word, _, part = word.partition('@')
        found = next((raw / f'{word}{end}' for end in ('.png', '.jpg', '.webp') if (raw / f'{word}{end}').exists()), None)
        if found is None: raise FileNotFoundError(f'{word} was not drawn')
        picture = Image.open(found).convert('RGB')
        if part:
            x, y, w, h = (float(n) for n in part.split(','))
            picture = picture.crop((round(x * picture.width), round(y * picture.height), round((x + w) * picture.width), round((y + h) * picture.height)))
        return picture.resize((round(picture.width * float(scale)), round(picture.height * float(scale))), Image.LANCZOS) if scale else picture
    lines, gap = [[one(w) for w in line.split('+')] for line in shape.split('/')], 6
    if len(lines) == 1 and len(lines[0]) == 1: sheet = lines[0][0]
    else:
        wide = max(sum(p.width for p in line) + gap * (len(line) - 1) for line in lines)
        sheet = Image.new('RGB', (wide, sum(max(p.height for p in line) for line in lines) + gap * (len(lines) - 1)), 'white')
        y = 0
        for line in lines:
            x = 0
            for p in line: sheet.paste(p, (x, y)); x += p.width + gap
            y += max(p.height for p in line) + gap
    if sheet.width > 1920: sheet = sheet.resize((1920, round(sheet.height * 1920 / sheet.width)), Image.LANCZOS)
    target = out / name
    target.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(target, quality=85, **({'method': 6} if name.endswith('.webp') else {'optimize': True, 'progressive': True}))


def ran(command, log):
    """Runs a command. Godot 4.8 sometimes never ends after the game has closed; the pictures are there by then, so it is ended here."""
    run = subprocess.Popen(['bash', '-c', command], cwd=ROOT, stdout=log, stderr=log, start_new_session=True, env={**os.environ, 'SMOOTH': '1', 'ROUGH': '', 'LIMIT': os.environ.get('LIMIT', '900')})
    closed, since = 0, 0.0
    while run.poll() is None:
        time.sleep(1)
        now = Path(log.name).read_text(errors='replace').count('closed after ')
        if now > closed: closed, since = now, time.time()
        if since and time.time() - since > 20:
            for pid in leftovers(run.pid): os.kill(pid, signal.SIGKILL)
            since = 0.0
    return run.returncode


def leftovers(session):
    """The Godot programs of this session that have been there for longer than the 20 seconds."""
    lines = subprocess.run(['ps', '-o', 'pid=,etimes=,comm=', '--sid', str(session)], capture_output=True, text=True).stdout.split('\n')
    return [int(pid) for pid, age, name in (line.split(None, 2) for line in lines if line.strip()) if name.startswith('Godot') and int(age) >= 20]


def take(names, rows, options):
    trial, keep = options.get('try'), options.get('keep')
    out = Path(trial).resolve() if trial else ROOT
    work = {}
    for name in names:
        row = row_of(name, rows)
        if row is None: print(f'{name}: no row in tools/shots.txt'); continue
        if not row.looks: print(f'{name} stays: {row.how}'); continue
        if row.how.startswith('by hand'): print(f'{name}: {row.how}'); continue
        stem = Path(name).stem
        command = row.how.replace('{id}', stem.split('-', 1)[-1]).replace('{name}', stem)
        work.setdefault(command, []).append((name, row))

    def run(item):
        number, (command, some) = item
        folder = Path(keep).resolve() / Path(some[0][0]).stem if keep else Path(tempfile.mkdtemp(prefix='shots-'))
        folder.mkdir(parents=True, exist_ok=True)
        for left in folder.glob('*'): # a run that fails must not pass with the pictures of the one before
            if left.is_file() and left.suffix in ENDS: left.unlink()
        with open(folder / 'log.txt', 'w') as log:
            code = ran(command.replace('{to}', shlex.quote(str(folder))), log)
        said, good = [], True
        for name, row in some:
            try:
                if row.shape != 'own': compose(row.shape.replace('{id}', Path(name).stem.split('-', 1)[-1]).replace('{name}', Path(name).stem), folder, out, name)
                said.append(name)
            except (FileNotFoundError, OSError) as problem: said.append(f'MISSING {name}: {problem}, exit {code}, see {folder}/log.txt'); good = False
        if good and not keep: shutil.rmtree(folder)
        return good, said

    bad = 0
    with ThreadPoolExecutor(int(options.get('jobs', 1))) as pool:
        for good, said in pool.map(run, enumerate(work.items())):
            print('\n'.join(said), flush=True); bad += not good
            if not trial: note([n for n in said if not n.startswith('MISSING')])
    return bad


# ---- The page ----

def shown(every):
    """picture: the first page that shows it, and what is written about it there."""
    out = {}
    for f in every:
        if not f.endswith(('.md', '.html')) or f in ('docs/shots.md', 'docs/tidy-pictures.md'): continue
        for number, line in enumerate((ROOT / f).read_text(encoding='utf8', errors='replace').splitlines(), 1):
            for m in re.finditer(r'(?:\[([^\]]*)\]\(|(?:src|href)=")([^)"\s]+\.(?:png|jpe?g|webp|gif|svg))', line):
                name = os.path.normpath(os.path.join(os.path.dirname(f), m[2]))
                about = m[1] or (re.search('alt="([^"]*)"', line[m.start():]) or ('', ''))[1]
                out.setdefault(name, []).append((f, about))
    return out


def page(names, rows, every, looks):
    late = {name for name, _, _ in old(names, rows, looks)}
    where, out, group = shown(every), [], None
    order = sorted(names, key=lambda n: (next((i for i, r in enumerate(rows) if r is row_of(n, rows)), 9999), n))
    for name in order:
        row = row_of(name, rows)
        if row and row.group != group:
            group = row.group
            out += ['', f'### {group}', '', '| Picture | Page | What it shows | Which one | How, or why it stays |', '| --- | --- | --- | --- | --- |']
        uses = where.get(name, [])
        link = f'[{Path(name).name}]({os.path.relpath(ROOT / name, PAGE.parent)})'
        pages = f'[{Path(uses[0][0]).stem}]({os.path.relpath(ROOT / uses[0][0], PAGE.parent)})' + (f' and {len({u[0] for u in uses}) - 1} more' if len({u[0] for u in uses}) > 1 else '') if uses else 'a tool or a folder'
        about = next((u[1] for u in uses if u[1]), '').replace('|', ' ')
        how = 'no row' if row is None else row.how if not row.looks else row.how if row.how.startswith('by hand') else f'`{re.split(chr(32), row.how)[0].split("/")[-1] if "=" not in row.how.split(chr(32))[0] else row.how.split(chr(32))[1].split("/")[-1]}`'
        out.append(f'| {link} | {pages} | {about} | {"stays" if row and not row.looks else "old" if name in late else "today"} | {how} |')
    return '\n'.join(out) + '\n'


def main():
    words = [a for a in sys.argv[1:] if not a.startswith('--')]
    options = {a[2:].partition('=')[0]: a.partition('=')[2] or 'yes' for a in sys.argv[1:] if a.startswith('--')}
    if 'help' in options: print(__doc__); return 0
    looks, _, rows = table()
    every = files()
    names = pictures(every)
    lonely = [n for n in names if row_of(n, rows) is None]
    gone = [r.what for r in rows if not any(c in r.what for c in '*?') and r.what not in names]
    if 'check' in options:
        for n in lonely: print(f'{n}: no row in tools/shots.txt')
        for n in gone: print(f'{n}: has a row and is not there')
        return bool(lonely or gone)
    if words: names = sorted({n for n in {*names, *(r.what for r in rows if '*' not in r.what)} for w in words if n == w or Path(n).stem == w or fnmatch.fnmatchcase(n, w) or fnmatch.fnmatchcase(Path(n).stem, w) or (r := row_of(n, rows)) and f'[{r.group}]' == w})
    if words and not names: print('No picture has this name.'); return 2
    if 'right' in options: note(names); return 0
    if 'old' in options:
        found = old(names, rows, looks)
        for name, row, why in found: print(f'{name}  after it changed: {why}')
        print(f'{len(found)} old of {sum(bool(r and r.looks) for r in (row_of(n, rows) for n in names))} that show the game of today, {sum(bool(r and not r.looks) for r in (row_of(n, rows) for n in names))} stay as they are')
        return bool(found)
    if 'page' in options:
        text = PAGE.read_text(encoding='utf8').split(MARK)[0]
        PAGE.write_text(text + MARK + '\n' + page(pictures(every), rows, every, looks), encoding='utf8')
        return 0
    if 'list' in options: print('\n'.join(names)); return 0
    return bool(take(names, rows, options))


if __name__ == '__main__':
    sys.exit(main())
