#!/usr/bin/env python3
"""Compares the texts in the code with the tables of the languages in game/languages.

  tools/languages.py            what is wrong, by file (tools/check.py runs the same)
  tools/languages.py keys       every English text that the game can show, with where it stands
  tools/languages.py missing ar     the texts that a table does not have, as JSON ready to be filled in
  tools/languages.py voices [es]    for each folder of voices: what is missing, too much, or not mono with 44.1 kHz
  tools/languages.py around     texts in the code that go around the tables

How texts are written in the code: docs/languages.md."""
import csv
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GAME, TABLES = ROOT / "game", ROOT / "game/languages"
# Files whose words no player sees: tests, pictures for developers, and lists of names for files.
INSIDE = re.compile(r"^(CoastName|Battle\.Saving|SelfTest|SoundTest|SpeedTest|Snapshot|Sample|Screens|Showcase|Stage|Views|Visitor|Pictures|Portraits|Parade|Reel|Budget|Twelve|DailyCheck|NarratorCheck|Language\.cs|Icons|Sounds|SoundTable|Cursors|\w*Models|Landscape|PlainLand|Mixer|Music|Paint|Effects|Graphics\.cs|BlastLook|StrikeLook|MedalArt|Crowds|GroundShape|Scenery|Terrain|Fog)")
FORMS = {"ar": ["zero", "one", "two", "few", "many", "other"], "es": ["one", "other"], "pt": ["one", "other"], "tr": ["one", "other"], "zh": ["other"], "de": ["one", "other"], "fr": ["one", "other"], "ru": ["one", "few", "many", "other"], "uk": ["one", "few", "many", "other"],
         "ja": ["other"], "ko": ["other"], "fa": ["one", "other"]}
SOUNDS = GAME / "sounds"


class Literal:
    """One string of the code. Text has {0}, {1} for its places; span is where it begins and ends."""

    def __init__(self, text, line, calls, span):
        self.text, self.line, self.calls, self.span = text, line, calls, span


def literals(code):
    """Every string in C# code, with the names of the calls around it: [("T", 0)] is the first argument of T."""
    found = []
    escapes = {"n": "\n", "t": "\t", '"': '"', "\\": "\\", "r": "\r", "0": "\0", "'": "'"}

    def string(i, stack, dollar, verbatim):
        # i is behind the opening quote. Returns the end and the literal.
        out, places, start = [], 0, i
        while True:
            c = code[i]
            if c == '"':
                if verbatim and code[i + 1:i + 2] == '"':
                    out.append('"'); i += 2; continue
                return i + 1, "".join(out)
            if c == "\\" and not verbatim:
                n = code[i + 1]
                if n in "ux":
                    out.append(chr(int(code[i + 2:i + 6], 16))); i += 6
                else:
                    out.append(escapes.get(n, n)); i += 2
                continue
            if dollar and c in "{}" and code[i + 1] == c:
                out.append(c); i += 2; continue
            if dollar and c == "{":
                out.append("{%d}" % places); places += 1
                i = scan(i + 1, stack + [("{", -1)], "}")
                continue
            out.append(c); i += 1

    def scan(i, stack, until=None):
        """Walks through code until a closing sign at its own depth. Returns the place behind it."""
        depth = len(stack)
        while i < len(code):
            c = code[i]
            if code.startswith("//", i):
                i = code.find("\n", i); i = len(code) if i < 0 else i
            elif code.startswith("/*", i):
                i = code.index("*/", i) + 2
            elif code.startswith('"""', i) or re.match(r'\$+"""', code[i:i + 6]):
                i = code.index('"""', i) + 3; i = code.index('"""', i) + 3
            elif c == "'":
                i += 2 if code[i + 1] != "\\" else 3
                i = code.index("'", i) + 1
            elif c == '"' or c in "$@" and re.match(r'(\$@|@\$|\$|@)"', code[i:i + 3]):
                mark = re.match(r'[$@]*', code[i:]).group()
                line = code.count("\n", 0, i) + 1
                at, begin = len(found), i; found.append(None)
                i, text = string(i + len(mark) + 1, stack, "$" in mark, "@" in mark)
                found[at] = Literal(text, line, [s if isinstance(s, tuple) else tuple(s) for s in stack if s[0]], (begin, i))
            elif c in "([{":
                name = re.search(r"([\w.]+)(?:<[\w, ]*>)?\s*$", code[max(0, i - 60):i]) if c == "(" else None
                stack.append([name.group(1) if name else ("(" if c == "(" else c), 0]); i += 1
            elif c in ")]}":
                if until == c and len(stack) == depth:
                    return i + 1
                if len(stack) > 1: stack.pop()
                i += 1
            elif c == ",":
                if isinstance(stack[-1], list): stack[-1][1] += 1
                i += 1
            elif until == "}" and c == ":" and len(stack) == depth and code[i + 1] != ":" and "?" not in code[code.rfind("{", 0, i):i]:
                i = code.index("}", i)  # a format: {x:N0}
            else:
                i += 1
        return i

    scan(0, [["", 0]])
    return found


def owner(literal):
    """The nearest call of T, N or P around a text, not looking out of the place of another text, and which argument it is."""
    for call in reversed(literal.calls):
        if call == ("{", -1):  # it stands in a place of another text
            return None
        if call[0] in ("T", "N", "P"):
            return call
    return None


COUNTED = set()  # the texts that P asks for: they need a text for every form


def texts():
    """All English texts that the game asks for: {text: where}. Also those of the data."""
    keys = {}

    def add(text, where):
        if text and re.search(r"[A-Za-z]", re.sub(r"\{\d\}", "", text)):
            keys.setdefault(text, where)

    for file in sorted(GAME.glob("*.cs")):
        code = file.read_text(encoding="utf8")
        calls = list(literals(code))
        for n, l in enumerate(calls):
            own = owner(l)
            if own is None:
                continue
            if own in (("T", 1), ("P", 3)):
                continue  # says what the text before it is about
            if own[0] == "P" and own[1] == 1:
                continue  # the English form for one
            text = l.text
            if (own[0], n + 1 < len(calls) and owner(calls[n + 1])) in (("T", ("T", 1)), ("P", ("P", 3))):
                text += "#" + calls[n + 1].text
            if own[0] == "P": COUNTED.add(text)
            add(text, f"game/{file.name}:{l.line}")
    for where, text in data_texts():
        add(text, where)
    return keys


def data_texts():
    def table(name):
        with open(ROOT / f"data/{name}.csv", encoding="utf8") as f:
            return list(csv.DictReader(f))

    for name, columns in (("game/units", ["name"]), ("game/abilities", ["name", "text"]), ("game/upgrades", ["name", "text"]), ("game/effects", ["name", "text"]), ("game/ground", ["rule"])):
        for row in table(name):
            for column in columns:
                yield f"data/{name}.csv", row[column]
    for line in (ROOT / "data/game/words.txt").read_text(encoding="utf8").splitlines():
        if (said := re.match(r"(job|strong|weak|sea): (.*)", line)):
            yield "data/game/words.txt", said.group(2)
    for row in table("commanders/commanders"):
        for column in row:
            if column not in ("country", "id", "gender"):
                yield "data/commanders/commanders.csv", row[column]
    spoken = set(json.loads((TABLES / "voices/ar.json").read_text(encoding="utf8")))
    for row in table("commanders/lines"):  # the lines with a voice stand in languages/voices
        if f"e_{row['country']}_{row['event']}{row['number']}" not in spoken:
            yield "data/commanders/lines.csv", row["line"]
    for row in table("commanders/remarks"):  # never spoken
        yield "data/commanders/remarks.csv", row["text"]
    for row in table("conquest/lines"):
        yield "data/conquest/lines.csv", row["line"]
    for region in json.loads((ROOT / "data/conquest/coast.json").read_text(encoding="utf8"))["regions"]:
        yield "data/conquest/coast.json", region["name"]
    for file in sorted((ROOT / "data/maps").glob("*.json")):
        yield from map_texts(json.loads(file.read_text(encoding="utf8")), f"data/maps/{file.name}")
    yield from coast_texts()
    for file in sorted([*(ROOT / "data/missions").glob("*.json"), *(ROOT / "data/missions/together").glob("*.json"), *(ROOT / "data/sharp").glob("*.json")]):
        yield from map_texts(json.loads(file.read_text(encoding="utf8")), f"data/{file.parent.name}/{file.name}")
    for file in (ROOT / "src/Record/Medal.cs", ROOT / "src/Record/RecordBook.cs", ROOT / "src/Saves/SaveShelf.cs"):  # what the libraries say to the player
        for l in literals(file.read_text(encoding="utf8")):
            if is_text(l.text) and not any(c[0].endswith("Exception") or c[0] == "Regex" for c in l.calls):
                yield f"src/{file.parent.name}/{file.name}:{l.line}", l.text


def coast_texts():
    """The names on the coasts that the game draws itself: their vents, forts and bridges."""
    for file in (ROOT / "src/NewCoast/Find.cs", ROOT / "src/NewCoast/Coast.cs"):
        code, where = file.read_text(encoding="utf8"), f"src/NewCoast/{file.name}"
        for kind in re.findall(r'\bOwnVents\("(\w+)"', code):  # each start place has one, with its number
            yield from ((where, f"{kind} Vent {n}") for n in range(1, 9))
        yield from ((where, name) for name in re.findall(r'"([A-Z][\w -]* Vent)"', code))
        forts = re.search(r"_forts = new\(\)\s*\{(.*?)\};", code, re.S)
        if forts:
            yield where, "Bridge"
            yield from ((where, name) for name in re.findall(r'"([A-Z][^"]*)"', forts.group(1)))


def map_texts(plan, where):
    if isinstance(plan, dict):
        for key, value in plan.items():
            if key in ("name", "title", "about", "text", "line") and isinstance(value, str):
                yield where, value
            elif key in ("names", "parts"):
                yield from ((where, name) for name in value)
            else:
                yield from map_texts(value, where)
    elif isinstance(plan, list):
        for value in plan:
            yield from map_texts(value, where)


def is_text(text):
    """Whether it looks like something to read: words with a space between them, or one word with a capital."""
    bare = re.sub(r"\{\d\}", "", text)
    if "/" in bare and " " not in bare or re.search(r"[<>_=]|res:|user:|^[a-z0-9.-]+$|^#|^[MLHVCSZ0-9 .,-]+$", bare):
        return False
    return bool(re.search(r"[A-Za-z]{2,}[ ,.!?:]+[A-Za-z]|^[A-Z][a-z]+[.!?:]?$|^[A-Z]{3,}$|^ ?[a-z]{2,} ?$", bare)) and bool(re.search(r"[A-Za-z]{2}", bare))


def around():
    """Texts in the code of the game that nobody gives to T, N or P."""
    for file in sorted(GAME.glob("*.cs")):
        if INSIDE.match(file.name):
            continue
        code = file.read_text(encoding="utf8")
        lines = code.splitlines()
        for l in literals(code):
            if owner(l) is None and is_text(l.text) and re.search(r"[A-Z]| ", l.text) and not re.search(r"// no text|GD\.Pr|LoadClock\.Of|GD\.Push|Exception\(|SetShader|AddTheme|GetTheme|theme\.Set|SetValue|GetValue|StartsWith\(|Name = ", lines[l.line - 1]):
                yield f"game/{file.name}:{l.line}", l.text


def voices(language):
    """What is wrong with the voices of a language, and which files it does not have."""
    # The words of all recordings are written down, and those are the ones that the game can play.
    english = {f"{name}.ogg" for name in json.loads((TABLES / "voices/ar.json").read_text(encoding="utf8"))}
    there = {f.name: f for f in (SOUNDS / language).glob("*.ogg")}
    with open(ROOT / "tools/sounds/voices/later/missions.csv", encoding="utf-8-sig") as f: missions = {r["file"] + ".ogg" for r in csv.DictReader(f)}  # Arabic was the first to have them
    wrong = [f"sounds/{language}/{name}: the game has no voice of this name" for name in sorted(set(there) - english - missions)]
    for name, file in sorted(there.items()):
        head = file.open("rb").read(64)
        at = head.find(b"\x01vorbis")
        if at < 0: wrong.append(f"sounds/{language}/{name}: not OGG Vorbis")
        elif head[at + 11] != 1 or int.from_bytes(head[at + 12:at + 16], "little") != 44100: wrong.append(f"sounds/{language}/{name}: not mono with 44.1 kHz")
    return wrong, sorted(english - set(there))


def load(file):
    table = {}
    for part, entries in json.loads(file.read_text(encoding="utf8")).items():
        for key, value in entries.items():
            if key in table:
                yield f"{file.name}: twice: {key}", None, None
            table[key] = value
            yield None, key, value


def places(text):
    return sorted(re.findall(r"\{\d\}", text))


def problems():
    keys = texts()
    said = {f.stem: set(json.loads(f.read_text(encoding="utf8"))) for f in (TABLES / "voices").glob("*.json")}
    for language, names in said.items():
        for name in sorted(set.union(*said.values()) - names):
            yield f"voices/{language}.json: nobody has written down what {name} says"
    for folder in sorted(f.name for f in SOUNDS.iterdir() if f.is_dir()):
        yield from voices(folder)[0]  # what is missing is no fault: the game says something else or nothing
    for where, text in around():
        yield f"{where}: goes around the tables: {text!r}"
    for file in sorted(TABLES.glob("*.json")):
        language, table = file.stem, {}
        for wrong, key, value in load(file):
            if wrong: yield wrong
            else: table[key] = value
        for key, where in keys.items():
            if key not in table:
                yield f"{file.name}: missing: {key!r} ({where})"
        for key, value in table.items():
            if key not in keys:
                yield f"{file.name}: not used: {key!r}"
                continue
            forms = value if isinstance(value, dict) else {"": value}
            if (key in COUNTED) != isinstance(value, dict):
                yield f"{file.name}: {'needs a text for every form' if key in COUNTED else 'needs one text and no forms'}: {key!r}"
            if isinstance(value, dict) and set(value) != set(FORMS[language]):
                yield f"{file.name}: needs the forms {', '.join(FORMS[language])}: {key!r}"
            for form, text in forms.items():
                # "One tank" and "two tanks" can say their number in a word. Everything else has the places of the English.
                missing = [p for p in places(key.split("#")[0]) if p not in places(text)]
                if set(places(text)) - set(places(key)) or missing and form not in ("zero", "one", "two") or not text:
                    yield f"{file.name}: other places than the English: {key!r} {form}: {text!r}"


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else ""
    if what == "keys":
        for key, where in texts().items(): print(f"{where}\t{key!r}")
    elif what == "missing":
        have = {k for w, k, v in load(TABLES / f"{sys.argv[2]}.json") if k}
        out = {}
        for key, where in texts().items():
            if key not in have: out.setdefault(where.split(":")[0], {})[key] = dict.fromkeys(FORMS[sys.argv[2]], "") if key in COUNTED else ""
        print(json.dumps(out, ensure_ascii=False, indent=1))
    elif what == "voices":
        for folder in sys.argv[2:] or sorted(f.name for f in SOUNDS.iterdir() if f.is_dir()):
            wrong, missing = voices(folder)
            print("\n".join(wrong + [f"{folder}: {len(missing)} files are missing", *missing]))
    elif what == "around":
        for where, text in around(): print(f"{where}\t{text!r}")
    elif what:
        sys.exit(__doc__)
    else:
        wrong = list(problems())
        print("\n".join(wrong) or "all texts are in the tables")
        sys.exit(bool(wrong))
