#!/usr/bin/env python3
"""Makes one file for the sound agent for each language that is not English or Arabic. One machine for all of them.

  python3 build.py spanish             tests the lines and writes ../spanish/Tidebreak-Voices-Spanish.md and changed-words.csv
  python3 build.py spanish test [WHO]  what is wrong with the lines, or with those of everybody whose name begins so
  python3 build.py spanish work WHO    for a writer: the lines of a person, or all files that begin so (m_ten1): the words of today, the English line, how it is played
  python3 build.py spanish show WHO    for a judge: the finished rows as the agent gets them
  python3 build.py spanish take FILE   takes changed rows out of a file into lines/, each in the place of the old one, new ones at the end

What is the same in every language is not written twice: moment, feeling, listener, loudness and speed come from ../english/lines/.
A row in ../spanish/lines/ : file | hit | play | spare | and only where it is other than in English: moment=... | feeling=... | to=... | loud=... | speed=...
The words are those of play without the brackets. guide.md tells the rest. Recordings are put into the game with ../put.py."""
import csv, importlib.util, io, json, re, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent; VOICES = HERE.parent; ROOT = VOICES.parents[2]
spec = importlib.util.spec_from_file_location("english_build", VOICES / "english/build.py"); english = importlib.util.module_from_spec(spec); spec.loader.exec_module(english)
ALL = json.loads((HERE / "languages.json").read_text(encoding="utf-8"))
OTHER = ("moment", "feeling", "to", "loud", "speed")

letters = lambda t: re.sub(r"[\W_]", "", t.casefold())
flat = lambda t: " ".join(t.split())
cues = lambda play: re.findall(r"\[([^\]]*)\]([^\[]*)", play)

def words_of(play):
    """What stands on the screen, and what the tool gets. "…" is a stop that only the voice makes; {1962|mil novecientos} is written and said in two ways."""
    said = flat(re.sub(r"\[[^\]]*\]", " ", play)); said = re.sub(r"(?<=[\u3000-\u9fff\uff00-\uffef…]) (?=[\u3000-\u9fff\uff00-\uffef…])", "", said)
    seen = re.sub(r"\{([^|}]*)\|[^}]*\}", r"\1", said); said = re.sub(r"\{[^|}]*\|([^}]*)\}", r"\1", said)
    seen = re.sub(r"…$", ".", re.sub(r"…(?= ?[¿¡\"“]*[A-ZÀ-ÞĞİŞ])", ".", seen)).replace("… ", " ")
    return seen.replace("…", "，" if re.search(r"[\u4e00-\u9fff]", seen) else " "), said.replace("…", "……" if re.search(r"[\u4e00-\u9fff]", said) else "...")

class Language:
    def __init__(self, name):
        if name not in ALL: sys.exit("Which language? " + ", ".join(ALL))
        self.name, self.title, self.folder = name, name.capitalize(), VOICES / name
        self.__dict__.update(ALL[name]); self.game = english.spoken(); self.harsh = re.compile(self.harsh, re.I)
        self.voices, self.screen = ROOT / f"game/languages/voices/{self.id}.json", ROOT / f"game/languages/{self.id}.json"
        said = json.loads(self.voices.read_text(encoding="utf-8")); seen = {k: v for part in json.loads(self.screen.read_text(encoding="utf-8")).values() for k, v in part.items()}
        self.today = {n: said.get(n) or seen.get(g["words"], "") for n, g in self.game.items()}
        self.model, _ = english.rows()

    def people(self):
        """The people of the English file with another accent and another returning phrase."""
        cast = english.people(); own = {r[0]: r[1:] for l in (self.folder / "accents.txt").read_text(encoding="utf-8").splitlines() if l.strip() and not l.startswith("#") and (r := [p.strip() for p in l.split(" | ")])}
        if set(cast) != set(own): sys.exit(f"accents.txt has other people: {set(cast) ^ set(own)}")
        cast["announcer-usa"][2] = cast["announcer-usa"][2].replace("never louder", "seldom louder")
        return {p: [c[0], own[p][0], *c[2:4], own[p][1] if len(own[p]) > 1 else "-"] for p, c in cast.items()}

    def rows(self):
        got, wrong = {}, []
        for f in sorted((self.folder / "lines").glob("*.txt")):
            for l in f.read_text(encoding="utf-8").splitlines():
                if not l.strip() or l.startswith("#"): continue
                r = [p.strip() for p in l.split(" | ")]
                if len(r) < 4 or any(p.split("=")[0] not in OTHER for p in r[4:]): wrong.append(f"{f.name}: {r[0]}: file, hit, play, spare and then only moment= feeling= to= loud= speed="); continue
                if r[0] in got: wrong.append(f"{r[0]}: is there twice")
                if r[0] not in self.model: wrong.append(f"{f.name}: the game has no {r[0]}"); continue
                new = {k: self.model[r[0]][k] for k in OTHER} | dict(p.split("=", 1) for p in r[4:]); words, said = words_of(r[2])
                play = re.sub(r"\{[^|}]*\|([^}]*)\}", r"\1", flat(r[2])).replace("…", "..." if self.id != "zh" else "……")
                hit = re.compile(rf"(?<![\w\"]){re.escape(r[1])}(?![\w\"])", re.I); play = re.sub(r"\[([^\]]*)\]", lambda m: "[" + hit.sub(lambda h: f'"{h[0]}"', m[1]) + "]", play)  # the word of the language stands out in the English direction
                got[r[0]] = new | dict(words=words, said=said, hit=r[1], play=play, spare=r[3])
        return got, wrong

    def seconds(self, r):
        """How long the words take without anything around them."""
        return len(r["said"]) / self.speed[r["speed"]]

    def longest(self, name, r):
        t = r["said"]; ends = r"[。！？] ?(?=.)" if self.id == "zh" else r"[.!?] "; stops = t.count("……" if self.id == "zh" else "...")
        waits = len(english.STOPS.findall(" ".join(c for c, _ in cues(r["play"])))); ended = len(re.findall(ends, t.replace("...", "")))
        if name.startswith("v_") and not waits and not (r["speed"] == "slow" and ended) and self.seconds(r) <= 1.56: return 1.6
        time = self.seconds(r) + .2 * ended + .3 * stops + .25 + .35 * waits; least = 1.0 if name[0] != "m" else 2.5 if r["feeling"] == "5" and r["speed"] == "slow" else 1.7
        return max(least, round(time + .05, 1))

    def limit(self, name):
        if name[0] == "m": return max(round((len(self.game[name]["words"]) + 6) * self.room), len(self.today[name]) + 6)
        return round(english.limit(name, "") * self.room)

    def test(self, who=""):
        got, wrong = self.rows(); cast = self.people(); mine = lambda n: self.game[n]["who"].startswith(who) or n.startswith(who)
        wrong += [f"{n}: has no direction yet" for n in self.game if n not in got and mine(n)]; short, used, texts, before = {}, {}, {}, {}
        for n, g in self.game.items():
            if n not in got: continue
            r = got[n]; say = lambda text: mine(n) and wrong.append(f"{n}: {text}"); w = r["words"]; line = n.split("_", 2)[2].rstrip("0123456789"); kind = n[0]
            if r["feeling"] not in list("12345") or r["loud"] not in english.LOUD or r["speed"] not in self.speed: say(f"{r['feeling']}, {r['loud']}, {r['speed']}"); continue
            if not r["play"].startswith("[") or re.search(r"\]\s*\[|\]\s*$", r["play"]): say("play: a word without a direction or a direction without a word")
            if not letters(r["hit"]) or letters(r["hit"]) not in letters(r["said"]): say(f"hit is not in the words: {r['hit']}")
            if len(w) > self.limit(n): say(f"{len(w)} letters, at most {self.limit(n)}: {w}")
            time = self.longest(n, r); most = 2 if time <= 1.7 else 3 if time <= 3 else 5 if time <= 5 else 7; pieces = cues(r["play"])
            if len(pieces) > most: say(f"{len(pieces)} directions in {time} s, at most {most}")
            for part, text in (("moment", r["moment"]), ("play", " ".join(c for c, _ in pieces))):
                if m := english.HARSH.search(text): say(f"{part} speaks of violence: {m[0]}")
            hit = letters(r["hit"]); there = [(c, p) for c, p in pieces if hit in letters(p)]
            near = lambda p: len(letters(p)) <= len(hit) + (3 if self.id == "zh" else 9) or len(p.split()) <= len(r["hit"].split()) + 1 and self.id != "zh"
            if there and not any(near(p) or hit in letters(c) or letters(r["hit"].split()[0]) in letters(c) for c, p in there): say(f"the direction does not say how {r['hit']} is hit: {there[0][0]}")
            if r["hit"].casefold() in self.weak and there and not any(re.search(rf"\b{re.escape(r['hit'])}\s*([.!?,;:…]|$)", p, re.I) for _, p in there): say(f"the weight lies on a weak word: {r['hit']} in {there[0][1].strip()}")
            slow = [c for c, _ in pieces if re.search(r"\b(slow|slower|slowly|unhurried|drawl\w*|in no hurry|word by word|each word|every word)\b", c)]
            if slow and (r["speed"] == "rush" or r["speed"] == "quick" and len(slow) * 2 >= len(pieces)): say(f"speed is {r['speed']}, but: {slow[0]}")
            for c, _ in pieces:
                if not english.HEARD.search(c): say(f"nothing to hear in: {c}")
                if not 1 < len(re.findall(r"[^\s,]+", c)) < 10: say(f"a direction has 2 to 9 words: {c}")
                if c in before.setdefault(g["who"], [])[-20:]: say(f"the same direction again: {c}")
                before[g["who"]].append(c)
            if not 8 <= len(r["moment"].split()) <= 34: say(f"moment has {len(r['moment'].split())} words")
            if kind == "v" and (m := self.harsh.search(w)): say(f"the crew says {m[0]}: {w}")
            if self.model[n]["spare"] != "-" and r["spare"] == "-" and (kind == "v" or self.harsh.search(w)): say("needs a spare line, as in English")
            if self.harsh.search(w) and r["spare"] == "-" and (kind != "a" or line in english.SPARE): say(f"needs a spare line: {self.harsh.search(w)[0]}")
            if r["spare"] != "-" and ((m := self.harsh.search(r["spare"])) or len(r["spare"]) > len(w) + round(10 * self.room)): say(f"spare is harsh or longer: {r['spare']}")
            for key, start in self.begins.items():
                if kind == "a" and line == key and not re.sub(r"^[¡¿ ]+", "", w).startswith(tuple(start)): say(f"has to begin with {' or '.join(start)}: {w}")
            if kind == "a" and line in ("flood_soon", "ebb_soon") and self.ten not in w.casefold(): say(f"{self.ten} is missing")
            if bad := re.search(self.never, w + " " + r["spare"]): say(f"not in this language: {bad[0]}")
            if kind in "ave" and len(letters(w)) > 14 * (.4 if self.id == "zh" else 1):
                if w in used.setdefault(kind, {}): say(f"the same words as {used[kind][w]}: {w}")
                used[kind][w] = n
            if kind == "v": short.setdefault(n.rstrip("0123456789"), []).append(time <= 1.6)
            if kind == "m" and texts.setdefault(g["words"], w) != w: say(f"other words than the same English line in another place: {texts[g['words']]}")
        wrong += [f"{a}: only {sum(s)} short lines of {len(s)}" for a, s in short.items() if mine(a + "0") and sum(s) < {5: 3, 4: 3, 3: 2, 2: 1, 1: 0}[len(s)]]
        return wrong

    def work(self, who):
        cast = self.people(); cards = self.cards(); last = None
        print("# file | words of today in this language || English words | moment | feeling, to, loud, speed | hit | play | spare")
        for n, g in self.game.items():
            if not (g["who"] == who or n.startswith(who)): continue
            if g["who"] != last and n[0] != "m": last = g["who"]; print(f"\n# {last} | " + " | ".join(cast[last]) + f"\n# Card: {cards[last]}")
            m = self.model[n]; print(f"{n}{' (' + g['who'] + ')' if n[0] == 'm' else ''} | {self.today[n]} || {m['words']} | {m['moment']} | {m['feeling']}, {m['to']}, {m['loud']}, {m['speed']} | {m['hit']} | {m['play']} | {m['spare']}")

    def cards(self): return dict(l.split(" | ", 1) for l in (VOICES / "english/cards.txt").read_text(encoding="utf-8").splitlines())

    def row(self, n, r): return " | ".join([n, r["words"], "=" if r["said"] == r["words"] else r["said"], r["moment"], r["feeling"], r["to"], r["loud"], r["speed"], r["hit"], r["spare"], str(self.longest(n, r)), r["play"]])

    def head(self, p, cast, cards):
        voice, accent, who, melody, phrase = cast[p]
        return ["@" + p, f"# {voice}. {accent}. {who}", f"# Melody: {melody}" + (f" Returning phrase: \"{phrase}\"" if phrase != "-" else ""), f"# Card: {cards[p]}"]

    def take(self, file):
        new = {l.split(" | ")[0]: l.strip() for l in Path(file).read_text(encoding="utf-8").splitlines() if l.count(" | ") >= 3 and not l.startswith("#")}; given, count = len(new), 0
        for f in sorted((self.folder / "lines").glob("*.txt")):
            old = f.read_text(encoding="utf-8").splitlines(); out = [new.pop(l.split(" | ")[0], l) for l in old]
            if out != old: count += sum(a != b for a, b in zip(out, old)); f.write_text("\n".join(out) + "\n", encoding="utf-8")
        print(f"{given} rows given, {count} changed" + (f", without an old one, not taken: {', '.join(new)}" if new else ""))

    def script(self):
        """The script of the English voices with another name, other sayings for the recogniser, and letters of every kind."""
        text = english.script().replace("Tidebreak-Voices-English.md", f"Tidebreak-Voices-{self.title}.md").replace("tidebreak-voices-english.zip", f"tidebreak-voices-{self.name}.zip")
        fold = 'text.replace("I", "ı").replace("İ", "i")' if self.id == "tr" else "text"
        for old, new in [("speaks English well", f"speaks {self.title} well"),
            ('plain = lambda t: re.sub(r"[^a-z0-9]", "", re.sub(r"\\b10\\b", "ten", t.lower())); no = 0;', "no = 0;"),
            ("def run(*command)", f"""SAME = {json.dumps(self.same, ensure_ascii=False)}  # two spellings of one sound

def bare(text):
    \"\"\"Without signs and accents. Letters that make another word (ñ, ã, ı, ş) stay.\"\"\"
    return re.sub(r"[\\W_]", "", unicodedata.normalize("NFC", re.sub("[\\u0300-\\u0302\\u0307]", "", unicodedata.normalize("NFKD", {fold}.casefold()))))

def plain(text):
    text = bare(text)
    for a, b in SAME.items(): text = text.replace(bare(a), bare(b))
    return text

def table(path, *head):
    \"\"\"The rows of a table that you wrote. A wrong first row is named.\"\"\"
    with open(path, encoding="utf-8-sig") as f: got = csv.DictReader(f); names = [n.strip() for n in got.fieldnames or []]; out = list(got)
    return out if names == list(head) else sys.exit(f"The first row of {{path.name}} has to be: {{','.join(head)}}")

def run(*command)"""),
            ("import csv, hashlib, json, re, statistics, subprocess, sys, zipfile", "import csv, hashlib, json, re, statistics, subprocess, sys, unicodedata, zipfile"),
            ("part = r[:, 32:372] - 0.02 * np.log2(np.arange(32, 372) / 32)", "part = r[:, 20:372] - 0.02 * np.log2(np.arange(20, 372) / 20)"), ("np.log2(16000 / (k + 32) / 100)", "np.log2(16000 / (k + 20) / 100)"),
            ('for r in csv.DictReader(open(extra, encoding="utf-8-sig"))}', 'for r in table(extra, "file", "dialogue")}'), ('in csv.DictReader(open(top / "dialogue.csv", encoding="utf-8-sig"))', 'in table(top / "dialogue.csv", "file", "dialogue")'),
            ('with open("lines.csv", "w"', 'name = f"lines-{person}.csv" if person else "lines.csv"\n        with open(name, "w"'), ('print(f"lines.csv: {len(wanted)} rows")', 'print(f"{name}: {len(wanted)} rows")'),
            ('        if not (top / "notes.txt").is_file()', '        told = {r["file"].removesuffix(".ogg") + ".ogg" for r in table(top / "heard.csv", "file", "text")} if (top / "heard.csv").is_file() else set(); silent = [n for n in wanted if made(top, n) and n not in told]\n        if silent and not anyway: sys.exit(f"Not packed: nobody has written down what {len(silent)} files say (heard.csv, part 4, step 6), for example {silent[0]}")\n        if not (top / "notes.txt").is_file()')]:
            if text.count(old) != 1: sys.exit(f"the script of the English voices has changed: {old}")
            text = text.replace(old, new)
        compile(text, "check.py", "exec"); return text

    def changed(self):
        got, _ = self.rows(); out = io.StringIO(); w = csv.writer(out, lineterminator="\n"); w.writerow(["file", "old", "new"]); other = [(n, self.today[n], got[n]["words"]) for n in self.game if n in got and got[n]["words"] != self.today[n]]
        w.writerows(other); (self.folder / "changed-words.csv").write_text(out.getvalue(), encoding="utf-8-sig"); return len(other)

    def build(self):
        if wrong := self.test(): sys.exit("\n".join(wrong[:40]) + f"\n{len(wrong)} problems")
        got, _ = self.rows(); cast, cards, out, scenes = self.people(), self.cards(), [], {}
        for p in cast: out += self.head(p, cast, cards) + [self.row(n, got[n]) for n in self.game if self.game[n]["who"] == p]
        for n in self.game:
            if n[0] == "m": scenes.setdefault(n.split("_")[1], []).append(n)
        kinds = {k: sum(n[0] == k for n in self.game) for k in "avem"}; text = (HERE / "brief.md").read_text(encoding="utf-8")
        own = dict(re.findall(r"^## (\w+)\n+(.*?)(?=^## |\Z)", (self.folder / "language.md").read_text(encoding="utf-8"), re.S | re.M)); own = {k: v.strip() for k, v in own.items()}
        parts = own | {"NAME": self.title, "SLUG": self.name, "STORY": "\n".join(f"{m} {' '.join(o)}" for m, o in scenes.items()), "PEOPLE": "\n".join(f"{p} | {c[0]} | {c[1]} | {c[2]}" for p, c in cast.items()), "LINES": "\n".join(out), "SCRIPT": self.script(),
            "COUNT": str(len(self.game)), "ANNOUNCERS": str(kinds["a"]), "CREWS": str(kinds["v"]), "RIVALS": str(kinds["e"]), "MISSIONS": str(kinds["m"]), "FIRST": ", ".join(f"`{n}`" for n in english.FIRST), "PERSONS": str(len(cast)), "EXAMPLE": got["v_tank_select1"]["words"], "EXHIT": got["v_tank_select1"]["hit"]}
        for k, v in parts.items(): text = text.replace(f"@@{k}@@", v)
        if left := re.findall(r"@@\w+@@", text): sys.exit(f"language.md has no {left}")
        file = self.folder / f"Tidebreak-Voices-{self.title}.md"; file.write_text(text, encoding="utf-8")
        print(f"{file.name}: {len(self.game)} lines {kinds}, {len(text) // 1000} thousand signs; {self.changed()} lines have other words than the game today")

if __name__ == "__main__":
    name, order, *rest = [*sys.argv[1:], "", ""][:3] if len(sys.argv) > 1 else sys.exit(__doc__); l = Language(name)
    if order == "test": w = l.test(rest[0]); print("\n".join(w[:120]) or "All right", f"\n{len(w)} problems" if w else "")
    elif order == "work" and rest[0]: l.work(rest[0])
    elif order == "show":
        got, _ = l.rows(); cast, cards = l.people(), l.cards(); last = ""
        for n, g in l.game.items():
            if n in got and (g["who"] == rest[0] or n.startswith(rest[0])):
                if g["who"] != last and n[0] != "m": print("\n".join(l.head(g["who"], cast, cards)))
                last = g["who"]; print((f"({last}) " if n[0] == "m" else "") + l.row(n, got[n]))
    elif order == "take" and rest[0]: l.take(rest[0])
    elif not order: l.build()
    else: sys.exit(__doc__)
