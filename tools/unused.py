#!/usr/bin/env python3
"""Lists what nobody uses: models, pictures, sounds, shaders, fonts, languages, fields of the tables, code, and pictures for the documents.

  tools/unused.py               everything, by kind: what nobody names, and what is in doubt
  tools/unused.py models        only one kind: models sounds other tables code texts design
  tools/unused.py --check       only a line for each kind, and exit 1 when something is not named by anybody

A thing is used when the code, a table, a scene or a test names it, also when the name is put together: "horn{n}" uses horn0, and the row
"explode" of a table uses explode0 to explode4. What only a tool names, or only a name put together from hardly anything, is in doubt and stays.
KEPT says of what looks unused and is not why it stays. docs/tidy.md has what was taken away."""
import csv, io, json, re, subprocess, sys, zlib
from collections import Counter, defaultdict
from pathlib import Path

import languages

ROOT = Path(__file__).resolve().parent.parent
GAME = ROOT / 'game'
KEPT = {  # name: why
    **{f'scenery/{style}-bank': 'tools/maps/forts.py puts it together when it makes a fort anew' for style in ('north', 'desert', 'coral', 'ash', 'yard')},
    **{f'menu/set-unitdetail-{n}': 'the settings show it: the name of the setting in small letters' for n in range(4)},
    **{f'fonts/OFL{font}.txt': 'the licence of a font has to go along' for font in ('', '-Cairo', '-SofiaSans', '-NotoSansJP', '-NotoSansKR', '-NotoSansSC')},
    'game/Culture.cs: Culture': 'the program itself calls it when it starts',
    'design/art/battle-flood.jpg': 'one of the two pictures that set the look: design/README.md',
    'design/shots/trailer-still.jpg': 'the title picture of the trailer, for whoever shows it somewhere',
    'design/shots/39-battle.jpg': 'a pull request links it by the name of a branch and not by a commit',
}


def files():
    out = subprocess.run(['git', 'ls-files', '-z', '--cached', '--others', '--exclude-standard'], cwd=ROOT, capture_output=True, check=True).stdout.decode()
    return [f for f in out.split('\0') if f and (ROOT / f).is_file()]


ALL = files()
WORD = re.compile(r'[A-Za-z0-9][\w-]*')


def read(name):
    return (ROOT / name).read_text(encoding='utf8', errors='replace')


class Names:
    """What some files name: whole words, and patterns for names that are put together."""

    def __init__(self):
        self.words, self.patterns = set(), {}

    def text(self, text):
        self.words.update(WORD.findall(text))

    def code(self, text):
        for one in languages.literals(text):
            if not one or not one.text:
                continue
            if not re.search(r'\{\d+\}', one.text):
                self.text(one.text)
                continue
            for part in re.split(r'[\s/]+', re.sub(r'\.(webp|glb|ogg|wav|import)$', '', one.text)):
                part = re.sub(r'\.(webp|glb|ogg|wav|gdshader|json|ttf)$', '', part)
                fixed = re.sub(r'\{\d+\}', '', part)
                if not re.search(r'\{\d+\}', part):
                    self.text(part)
                elif re.search(r'\w', fixed) and re.fullmatch(r'[\w\-{}]+', part):
                    self.patterns[re.compile(re.sub(r'\\\{\d+\\\}', r'([\\w-]+?)', re.escape(part)) + r'\Z')] = part
        for before, after in re.findall(r'"([\w-]+[-_])" \+|\+ "([-_][\w-]+?)(?:\.\w+)?"', text):
            whole = f'{before}{{0}}{after}'
            self.patterns[re.compile(re.escape(before) + r'([\w-]+?)' + re.escape(after) + r'\Z')] = whole

    def packed(self, data):
        """Names inside of the packed files of the maps: each piece of them is a gzip of its own."""
        at = data.find(b'\x1f\x8b\x08')
        while at >= 0:
            try: raw = zlib.decompressobj(31).decompress(data[at:])
            except zlib.error: raw = b''
            self.words.update(w.decode() for w in re.findall(rb'[a-z][a-z0-9]*(?:-[a-z0-9]+)*', raw) if len(w) > 3)
            at = data.find(b'\x1f\x8b\x08', at + 3)

    def has(self, name):
        """The word or the pattern that names it, or nothing."""
        if name in self.words:
            return name
        # What stands in the place of a name that is put together has to be known too.
        for pattern, text in self.patterns.items():
            if (found := pattern.match(name)) and all(part in self.words or part.isdigit() for part in found.groups()): return text

    def might(self, name):
        """A name could be put together like this, and nobody can say whether it ever is."""
        return any(pattern.match(name) and len(re.sub(r'\W|_|\d|\{.*?\}', '', text)) >= 3 for pattern, text in self.patterns.items())


def gather(without=''):
    """Who counts, and who only makes things."""
    game, tools = Names(), Names()
    for f in ALL:
        if f == without: continue
        end = f.rsplit('.', 1)[-1]
        if f.startswith(('game/', 'src/', 'tests/')) and end == 'cs':
            game.code(read(f))
        elif f.startswith('data/') and end in ('csv', 'json') or f.startswith('game/') and end in ('gdshader', 'gdshaderinc', 'tscn', 'godot', 'gd', 'tres', 'cfg', 'glsl') \
                or f.startswith('game/maps/') and end in ('json', 'csv', 'txt') or f.startswith(('src/', 'tests/')) and end in ('csv', 'json', 'txt'):
            game.text(read(f))
        elif f.endswith(('.view', '.bin', '.land')) and f.startswith(('game/maps/', 'data/')):
            game.packed((ROOT / f).read_bytes())
        elif f.startswith('tools/') and end in ('py', 'sh', 'json', 'csv', 'txt', 'toml', 'gd', 'js', 'mjs', 'c', 'patch'):
            tools.text(read(f))
    return game, tools


def judge(things, game, tools):
    """things: name -> (the names by which it can be called, its files)."""
    none, doubt = {}, {}
    for name, (called, its) in things.items():
        if any(game.has(c) for c in called):
            continue
        if name in KEPT:
            continue
        (doubt if any(c in tools.words or game.might(c) for c in called) else none)[name] = its
    return none, doubt


def with_import(paths):
    have = set(ALL)
    return [p for f in paths for p in (f, f + '.import', f + '.uid') if p in have]


def models(game, tools):
    things = {}
    for f in ALL:
        if not f.startswith('game/assets/') or f.endswith(('.import', '.uid')):
            continue
        folder, stem = f.rsplit('/', 1)[0], Path(f).stem
        base = re.sub(r'_(colour|detail)$', '', stem)
        # A commander has faces for his moods, and a building or a unit its ruin and its parts.
        face = re.sub(r'(-(beaten|content|blink|talk|hard|warm))+$', '', base)
        things.setdefault(f'{folder[12:]}/{base}', ([base, face, re.sub(r'-?\d+$', '', base)], []))[1].extend(with_import([f]))
    return judge(things, game, tools)


def sounds(game, tools):
    """A row in SoundTable.cs alone plays nothing."""
    game, things = gather(without='game/SoundTable.cs')[0], {}
    tongues = {d.name for d in (GAME / 'sounds').iterdir() if d.is_dir()}
    for f in ALL:
        if not f.startswith('game/sounds/') or not f.endswith(('.ogg', '.wav')):
            continue
        stem = Path(f).stem
        base = re.sub(r'\d+$', '', stem)
        if stem[:2] in ('v_', 'a_', 'e_', 'm_', 'n_', 'r_'):  # speech: tools/languages.py voices looks at each line
            continue
        things.setdefault(base, ([stem, base, re.sub(r'^(shot|impact|launch)_', '', base)], []))[1].extend(with_import([f]))
    return judge(things, game, tools)


def other(game, tools):
    things = {}
    for f in ALL:
        if not f.startswith('game/') or f.startswith(('game/assets/', 'game/sounds/', 'game/addons/')) or f.endswith(('.cs', '.import', '.uid', '.godot', '.sln', '.csproj', '.cfg', '.gitignore', '.md')):
            continue
        things[f[5:]] = ([Path(f).stem, Path(f).name, re.sub(r'-(Medium|SemiBold|Bold|Regular|\w+)$', '', Path(f).stem)], with_import([f]))
    return judge(things, game, tools)


def code_words():
    count = Counter()
    for f in ALL:
        if f.endswith('.cs'):
            text = re.sub(r'(?<!:)//.*', '', read(f))
            count.update(re.findall(r'[A-Za-z_]\w*', text))
    return count


def values(o):
    """Every text in a JSON file that is no key."""
    if isinstance(o, str): yield o
    for v in o.values() if isinstance(o, dict) else o if isinstance(o, list) else (): yield from values(v)


def tables(game, tools):
    """Columns that no code reads by name or by place, and keys of JSON files that no code knows."""
    words = {w.lower().replace('_', '') for w in code_words()} | {re.sub(r'\W|_', '', w).lower() for w in game_code_words()}
    toolwords = {re.sub(r'\W|_', '', w).lower() for w in tools.words}
    # A place of a mission is named by its orders, also by those of the same mission for two.
    said = {t for f in ALL if f.startswith('data/') and f.endswith('.json') for t in values(json.loads(read(f)))}
    none, doubt = {}, {}
    for f in ALL:
        if not f.startswith('data/') or not f.endswith(('.csv', '.json')) or f.count('/') == 1 and f.endswith('.csv'):
            continue  # the tables directly in data/ are the reference for people: docs/object-reference.md and tools/check.py
        names = set()
        if f.endswith('.csv'):
            names = set(next(csv.reader(io.StringIO(read(f))), []))
        else:
            def walk(o):
                if isinstance(o, dict):
                    for k, v in o.items(): names.add(k); walk(v)
                elif isinstance(o, list):
                    for v in o: walk(v)
            walk(json.loads(read(f)))
        for n in sorted(names):
            plain = re.sub(r'\W|_', '', n).lower()
            if plain in words or n in said or game.has(n) and '_' in n or f'{f}: {n}' in KEPT: continue
            (doubt if plain in toolwords else none)[f'{f}: {n}'] = []
    return none, doubt


_literals = None


def game_code_words():
    global _literals
    if _literals is None:
        _literals = set()
        for f in ALL:
            if f.endswith('.cs'):
                for one in languages.literals(read(f)):
                    if one and one.text: _literals.add(one.text); _literals.update(WORD.findall(one.text))
    return _literals


HOW = r'(?:public|private|internal|protected|static|readonly|const|sealed|override|virtual|async|partial|required|abstract|event|extern|unsafe|new|ref|record|struct|class|enum|interface)'
DECLARES = re.compile(r'\s*(?:\[.*?\]\s*)?((?:' + HOW + r'\s+)+)(.*)')


def declared(line):
    """What a line declares, and with which words before it: ("private static ", "Name"), or nothing."""
    if not (m := DECLARES.match(line)):
        return None
    how, rest = m.groups()
    if rest.startswith('('):  # a tuple is its type
        depth = 0
        for at, c in enumerate(rest):
            depth += (c == '(') - (c == ')')
            if depth == 0: break
        rest = rest[at + 1:]
    rest = re.split(r'[(;={]| : ', rest, maxsplit=1)[0]
    names = re.findall(r'\w+', re.sub(r'<[^<>]*(?:<[^<>]*>)?[^<>]*>', '', rest))
    return (how, names[-1]) if names else None


def code(game, tools):
    """Names that are declared once and stand nowhere else."""
    count, none, doubt = code_words(), {}, {}
    strings = game_code_words()
    for f in ALL:
        if not f.endswith('.cs') or f.startswith('tests/'):  # tests are called by their mark
            continue
        for line in re.sub(r'(?<!:)//.*', '', read(f)).splitlines():
            how, name = declared(line) or ('', '')
            if not name or count[name] > 1 or 'override' in how or name.startswith('_') and len(name) == 1 or f'{f}: {name}' in KEPT: continue
            # What stands in a string is looked up by its name.
            (doubt if name in strings or line.lstrip().startswith('[') else none)[f'{f}: {name}'] = []
    return none, doubt


def texts(game, tools):
    """What a language has and the code no longer says. tools/check.py names it too."""
    return {wrong: [] for wrong in languages.problems() if ': not used: ' in wrong}, {}


def design(game, tools):
    """Pictures in design and docs that no page, no code and no tool names."""
    named = Names()
    for f in ALL:
        if f.endswith(('.md', '.html', '.css', '.py', '.sh', '.json', '.svg', '.txt', '.cs', '.js')) and f.startswith(('docs/', 'design/', 'tools/', 'README', 'game/', 'src/', 'tests/')) and not f.startswith('game/languages'):
            for word in re.findall(r'[\w./-]+\.(?:png|jpe?g|webp|svg|gif|mp4|pdf)', read(f)): named.words.add(Path(word).name)
    text = '\n'.join(read(f) for f in ALL if f.startswith(('tools/', 'docs/', 'design/')) and f.endswith(('.py', '.sh', '.html', '.md', '.txt')))
    text = set(re.findall(r'[\w-]+', text))
    folders = {str((ROOT / f).parent.joinpath(to).resolve().relative_to(ROOT)) for f in ALL if f.endswith('.md') for to in re.findall(r'\]\(([\w./-]+)\)', read(f)) if (ROOT / f).parent.joinpath(to).is_dir()}  # a page that links the whole folder
    none, doubt = {}, {}
    for f in ALL:
        if not f.startswith(('design/', 'docs/')) or not f.endswith(('.png', '.jpg', '.jpeg', '.webp', '.gif', '.svg', '.mp4')) or f in KEPT:
            continue
        if Path(f).name in named.words or str(Path(f).parent) in folders: continue
        (doubt if Path(f).stem in text else none)[f] = [f]
    return none, doubt


KINDS = {'models': models, 'sounds': sounds, 'other': other, 'tables': tables, 'code': code, 'texts': texts, 'design': design}


def size(its):
    return sum((ROOT / f).stat().st_size for f in its)


def main():
    wanted = [a for a in sys.argv[1:] if not a.startswith('--')] or list(KINDS)
    brief, bad = '--check' in sys.argv, 0
    game, tools = gather()
    for kind in wanted:
        none, doubt = KINDS[kind](game, tools)
        bad += len(none)
        for title, group in (('nobody names', none), ('in doubt', doubt)):
            total = size([f for its in group.values() for f in its])
            print(f'{kind}, {title}: {len(group)}' + (f', {total / 1e6:.1f} MB' if total else ''))
            if not brief:
                for name in sorted(group, key=lambda n: (-size(group[n]), n)):
                    print(f'    {name}' + (f'  {size(group[name]) / 1000:.0f} KB' if group[name] else ''))
    sys.exit(brief and bad > 0)


if __name__ == '__main__':
    main()
