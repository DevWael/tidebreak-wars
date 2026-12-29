#!/usr/bin/env python3
"""Makes Tidebreak-Voices-Arabic.md, the one file for the sound agent, and puts new recordings into the game.

  python3 build.py            writes the file from brief.md, people.txt, cards.txt, energy.txt, range.txt, next.json, directions/*.txt, play/*.txt, check.py
                              and the missions
  python3 build.py sofar      the same with only the lines that have a direction already
  python3 build.py missing    which lines have no direction yet, or one for other words
  python3 build.py put ZIP    puts the recordings of the agent into game/sounds/ar and, for the same files only, the new words into
                              game/languages/voices/ar.json. What the zip lacks keeps its old words with its old recording.

A direction is one row: file | say | moment | feeling | to | loud | speed | hit | breath | longest
The acting word by word is another: file | [what the voice does] words [what it does] words. play/README.md tells how it is written"""
import csv, json, re, sys, zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent; ROOT = HERE.parents[3]
NEXT, GAME, SOUNDS = HERE / "next.json", ROOT / "game/languages/voices/ar.json", ROOT / "game/sounds/ar"
FIRST = ["a_egypt_flood_soon0", "a_russia_ebb_soon0", "a_france_welcome0", "a_north-korea_victory0", "v_tank_select1", "v_hover_move2", "v_sub_move4", "v_drone_select3", "v_infantry_attack0", "e_egypt_greeting0", "e_russia_greeting0", "v_redboat_attack0", "m_xii4_sit3", "m_xii1_early0", "m_xii4_empty0"]
LOUD, SPEED = {"whisper", "low", "normal", "loud", "shout"}, {"slow", "normal", "quick", "rush"}

RECORDED = HERE / "recorded.json"

def missions():
    with open(HERE.parent / "later/missions.csv", encoding="utf-8-sig") as f: return {r["file"]: r for r in csv.DictReader(f) if r["arabic"]}  # Station Eleven only blinks, except for one word

def person(name, story):
    if name in story: return story[name]["speaker"]
    kind, who = name.split("_")[:2]
    return {"a": "announcer-", "v": "unit-", "e": "commander-"}[kind] + who

TAKES = ("Row: file, words, say (the spoken text), moment, feeling 1-5, to, loud, speed, hit, breath, longest, play (what the voice does on each word; what is in brackets is never spoken). Meaning first: what does he want? 3 takes, 5 for feeling 4, 8 for feeling 5. "
    "Refuse: flat, newsreader, Standard Arabic, the melody of the line before. Next: check.py takes, choose, finish, progress.csv, check.py todo. After 50 lines: part 0.")

def respell(t):
    """Egyptians say s and z where the spelling has th: a machine would lisp."""
    return t.replace("ث", "س").replace("ذ", "ز")

bare = lambda t: re.sub(r"[^\w]", "", re.sub("[\u064b-\u0652\u0670\u0640]", "", t)).replace("الميه", "المية").replace("إنتي", "إنت").replace("ءاعد", "قاعد").replace("ءافل", "قافل").replace("ءفل", "قافل")

def recorded():
    """Lines that the agent has recorded with other words than ours: file -> what is said. put writes it."""
    return json.loads(RECORDED.read_text(encoding="utf-8")) if RECORDED.exists() else {}

def gather():
    story = missions(); words = json.loads(NEXT.read_text(encoding="utf-8")) | {n: r["arabic"] for n, r in story.items()}
    said, wrong = {}, []
    for f in sorted((HERE / "directions").glob("*.txt")):
        for row in f.read_text(encoding="utf-8").splitlines():
            if not row.strip(): continue
            r = [p.strip() for p in row.split("|")]
            if len(r) != 10 or r[0] not in words: wrong.append(f"{f.name}: {row[:70]}"); continue
            said[r[0]] = r[1:]
    for n, line in recorded().items():
        if n in said: words[n], said[n][0] = shown(line), line
    for n, w in words.items():
        if n not in said: wrong.append(f"{n}: no direction"); continue
        say, _, feeling, _, loud, speed, *_, longest = said[n]
        if bare(say) != bare(w) and not re.search(r"\d", w): wrong.append(f"{n}: says other words: {w} / {say}")
        for x, y in zip(re.findall(r"[\w\u064b-\u0652]+", w), re.findall(r"[\w\u064b-\u0652]+", say)):
            if "\u0651" in x and "\u0651" not in y: wrong.append(f"{n}: {y} has lost the double sound of {x}")
        if feeling not in "12345" or loud not in LOUD or speed not in SPEED or not re.fullmatch(r"\d+(\.\d)?", longest): wrong.append(f"{n}: {feeling}, {loud}, {speed}, {longest}")
    return words, said, wrong, story

def acting(said):
    """The acting word by word: file -> text, and what is wrong with it."""
    played, wrong, flat, done = {}, [], lambda t: " ".join(t.split()), recorded()
    for f in sorted((HERE / "play").glob("*.txt")):
        for row in f.read_text(encoding="utf-8").splitlines():
            if not row.strip(): continue
            name, _, text = row.partition(" | ")
            if name not in said: wrong.append(f"{f.name}: {row[:70]}"); continue
            if name in done: played[name] = "[recorded already, with these words] " + respell(done[name]); continue
            if flat(re.sub(r"\[[^\]]*\]", " ", text)) != flat(respell(said[name][0])): wrong.append(f"{name}: play has other words than say")
            if any(len(re.findall(r"[\w\u064b-\u0652]+", w)) > 3 for w in re.split(r"\[[^\]]*\]", text)) or not text.startswith("["): wrong.append(f"{name}: a word without a direction of its own")
            played[name] = flat(text)
    return played, wrong + [f"{n}: nobody has written how it is played" for n in said if n not in played]

def people_(): return (HERE / "people.txt").read_text(encoding="utf-8").strip().splitlines()

def build(so_far=False):
    words, said, wrong, story = gather()
    if so_far:
        words = {n: w for n, w in words.items() if n in said}; story = {n: r for n, r in story.items() if n in said}
        wrong = [w for w in wrong if not w.endswith(": no direction")]
    played, unplayed = acting({n: said[n] for n in words if n in said}); wrong += unplayed
    if wrong: sys.exit("\n".join(wrong[:40]) + f"\n{len(wrong)} problems")
    cards = (HERE / "cards.txt").read_text(encoding="utf-8").strip(); card = dict(l.split(" | ", 1) for l in cards.splitlines())
    assert set(card) == {l.split(" | ")[0] for l in people_()}, "cards.txt and people.txt have other people"
    people = (HERE / "people.txt").read_text(encoding="utf-8").strip(); order = [p.split(" | ")[0] for p in people.splitlines()]; rows = []
    told = dict(p.split(" | ", 1) for p in people.splitlines()); energy = dict(l.split(" | ", 1) for l in (HERE / "energy.txt").read_text(encoding="utf-8").splitlines() if l.strip())
    span = {}
    for l in (HERE / "range.txt").read_text(encoding="utf-8").splitlines():
        p, melody, files = l.split(" | "); quiet, funny, danger = files.split()
        if not {quiet, funny, danger} <= set(words): continue
        span[p] = f"{melody} The whole range: quiet, {words[quiet]} Funny: {words[funny]} Danger: {words[danger]}"
    people = "\n".join(f"{l} {span.get(l.split(' | ')[0], '')}".strip() for l in people.splitlines())
    for p in order:
        if not any(person(n, story) == p for n in words): continue
        temper = span.get(p, "").split(" The whole range:")[0]
        rows += ["@" + p, f"# Born Egyptian, speaks as Cairo speaks today, feels it and does not read. {told[p]} {energy.get(p, '')} {temper}".strip(), f"# Card: {card[p]}", f"# {TAKES}"]
        for i, n in enumerate(n for n in words if person(n, story) == p):
            if i and i % 15 == 0: rows.append(f"# {p}: {'. '.join(told[p].split('. ')[:2]).rstrip('.')}. Born Egyptian, Cairo today. Feels it, does not read. {card[p].split('. Happy')[0]}. {TAKES}")
            say, *rest = said[n]; rows.append(" | ".join([n, words[n], respell(say), *rest, played[n]]))
    text = (HERE / "brief.md").read_text(encoding="utf-8")
    first = ", ".join(f"`{n}`" for n in FIRST if n in words)
    for k, v in {"PEOPLE": people, "CARDS": cards, "LINES": "\n".join(rows), "SCRIPT": (HERE / "check.py").read_text(encoding="utf-8").rstrip(), "COUNT": str(len(words)), "MISSIONS": str(len(story)), "NINETY": str(len(words) - 40), "FIRST": first}.items(): text = text.replace(f"@@{k}@@", v)
    assert "@@" not in text
    out = HERE / "Tidebreak-Voices-Arabic.md"; out.write_text(text, encoding="utf-8"); print(f"{out}: {len(words)} lines, {len(text) // 1000} thousand signs")

SCREEN = ROOT / "game/languages/ar.json"

def shown(text):
    """The words of the agent as the game writes them: without the signs for the voice, and with our spelling."""
    # North and left are one word without these signs.
    text = re.sub("الش[\u064e\u0651]+مال", "\ue001", text); text = re.sub("ش\u0650مال", "\ue002", text)
    text = re.sub("[\u064c-\u0652\u0670\u0640]", "", text).replace("…", "...").replace("الميه", "المية").replace("إنتي", "إنتِ")
    return re.sub(r"\s+", " ", text.replace("\ue001", "الشَمال").replace("\ue002", "شِمال")).strip()

def put(package):
    """What is in the folder sounds of the package goes into the game, and what stands on the screen follows what is said."""
    words, said, _, story = gather(); game = json.loads(GAME.read_text(encoding="utf-8")); new, other, lines = [], {}, recorded()
    with zipfile.ZipFile(package) as z:
        if "dialogue.csv" in z.namelist():
            for r in csv.DictReader(z.read("dialogue.csv").decode("utf-8-sig").splitlines()):
                n = Path(r["file"]).stem
                if n in said and bare(respell(r["dialogue"])) != bare(respell(said[n][0])): other[n], lines[n] = shown(r["dialogue"]), r["dialogue"]
        for entry in z.infolist():
            path = Path(entry.filename)
            if path.suffix != ".ogg" or path.stem not in words or "optional" in path.parts: continue
            data = z.read(entry)
            if data[:4] != b"OggS": sys.exit(f"{path.name} is no OGG file; nothing more was changed")
            (SOUNDS / path.name).write_bytes(data); new.append(path.stem)
    for n in new:
        if n in game: game[n] = other.get(n, words[n])
    GAME.write_text(json.dumps(game, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    changed = {story[n]["english"]: (story[n]["arabic"], other[n]) for n in new if n in story and n in other}
    screen = SCREEN.read_text(encoding="utf-8"); quote = lambda t: json.dumps(t, ensure_ascii=False)
    for english, (old, now) in changed.items():
        row = f"{quote(english)}: {quote(old)}"
        if row not in screen: print(f"Not on the screen as we wrote it: {english}"); continue
        screen = screen.replace(row, f"{quote(english)}: {quote(now)}")
    SCREEN.write_text(screen, encoding="utf-8")
    RECORDED.write_text(json.dumps({n: l for n, l in lines.items() if n in new or n in recorded()}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    left = [n for n in words if n not in new]
    print(f"{len(new)} recordings and their words are in the game; {len([n for n in new if n in other])} say other words than we wrote. {len(left)} were not in the package" + (": " + ", ".join(left[:20]) if left else ""))
    print("Now: tools/sounds/smaller.py, godot --headless --path game --import, then commit the files together with their .import")

if __name__ == "__main__":
    order = sys.argv[1] if len(sys.argv) > 1 else ""
    if order == "sofar": build(True)
    elif order == "missing": print("\n".join(gather()[2][:60]) or "Nothing is missing")
    elif order == "put" and len(sys.argv) == 3: put(sys.argv[2])
    elif not order: build()
    else: sys.exit(__doc__)
