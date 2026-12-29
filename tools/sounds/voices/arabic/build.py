#!/usr/bin/env python3
"""Makes out/Tidebreak-Voices-Arabic.md, the one file for the sound agent, and puts new recordings into the game.

  python3 build.py            writes the file from brief.md, people.txt, energy.txt, range.txt, next.json, directions/*.txt, check.py and the missions
  python3 build.py sofar      the same with only the lines that have a direction already
  python3 build.py missing    which lines have no direction yet, or one for other words
  python3 build.py put ZIP    puts the recordings of the agent into game/sounds/ar and, for the same files only, the new words into
                              game/languages/voices/ar.json. What the zip lacks keeps its old words with its old recording.

A direction is one row: file | say | moment | feeling | to | loud | speed | hit | breath | longest"""
import csv, json, re, sys, zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent; ROOT = HERE.parents[3]
NEXT, GAME, SOUNDS = HERE / "next.json", ROOT / "game/languages/voices/ar.json", ROOT / "game/sounds/ar"
FIRST = ["a_egypt_flood_soon0", "a_russia_ebb_soon0", "a_france_welcome0", "a_north-korea_victory0", "v_tank_select1", "v_hover_move2", "v_sub_move4", "v_drone_select3", "v_infantry_attack0", "e_egypt_greeting0", "e_russia_greeting0", "m_nine1_nothing0"]
LOUD, SPEED = {"whisper", "low", "normal", "loud", "shout"}, {"slow", "normal", "quick", "rush"}

def missions():
    with open(HERE.parent / "later/missions.csv", encoding="utf-8-sig") as f: return {r["file"]: r for r in csv.DictReader(f) if r["arabic"]}  # Station Eleven only blinks, except for one word

def person(name, story):
    if name in story: return story[name]["speaker"]
    kind, who = name.split("_")[:2]
    return {"a": "announcer-", "v": "unit-", "e": "commander-"}[kind] + who

TAKES = ("Row: file, words, say (ONLY this goes to the tool), moment, feeling 1-5, to, loud, speed, hit, breath, longest. Meaning first: what does he want? 3 takes, 5 for feeling 4, 8 for feeling 5. "
    "Refuse: flat, newsreader, Standard Arabic, the melody of the line before. Next: check.py takes, choose, finish, progress.csv, check.py todo. After 50 lines: part 0.")

def respell(t):
    """Egyptians say s and z where the spelling has th: a machine would lisp."""
    return t.replace("ث", "س").replace("ذ", "ز")

bare = lambda t: re.sub(r"[^\w]", "", re.sub("[\u064b-\u0652\u0670\u0640]", "", t)).replace("ءاعد", "قاعد")

def gather():
    story = missions(); words = json.loads(NEXT.read_text(encoding="utf-8")) | {n: r["arabic"] for n, r in story.items()}
    said, wrong = {}, []
    for f in sorted((HERE / "directions").glob("*.txt")):
        for row in f.read_text(encoding="utf-8").splitlines():
            if not row.strip(): continue
            r = [p.strip() for p in row.split("|")]
            if len(r) != 10 or r[0] not in words: wrong.append(f"{f.name}: {row[:70]}"); continue
            said[r[0]] = r[1:]
    for n, w in words.items():
        if n not in said: wrong.append(f"{n}: no direction"); continue
        say, _, feeling, _, loud, speed, *_, longest = said[n]
        if bare(say) != bare(w) and not re.search(r"\d", w): wrong.append(f"{n}: says other words: {w} / {say}")
        for x, y in zip(re.findall(r"[\w\u064b-\u0652]+", w), re.findall(r"[\w\u064b-\u0652]+", say)):
            if "\u0651" in x and "\u0651" not in y: wrong.append(f"{n}: {y} has lost the double sound of {x}")
        if feeling not in "12345" or loud not in LOUD or speed not in SPEED or not re.fullmatch(r"\d+(\.\d)?", longest): wrong.append(f"{n}: {feeling}, {loud}, {speed}, {longest}")
    return words, said, wrong, story

def build(so_far=False):
    words, said, wrong, story = gather()
    if so_far:
        words = {n: w for n, w in words.items() if n in said}; story = {n: r for n, r in story.items() if n in said}
        wrong = [w for w in wrong if not w.endswith(": no direction")]
    if wrong: sys.exit("\n".join(wrong[:40]) + f"\n{len(wrong)} problems")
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
        rows += ["@" + p, f"# Born Egyptian, speaks as Cairo speaks today, feels it and does not read. {told[p]} {energy.get(p, '')} {temper}".strip(), f"# {TAKES}"]
        for i, n in enumerate(n for n in words if person(n, story) == p):
            if i and i % 15 == 0: rows.append(f"# {p}: {'. '.join(told[p].split('. ')[:2]).rstrip('.')}. Born Egyptian, Cairo today. Feels it, does not read. {TAKES}")
            say, *rest = said[n]; rows.append(" | ".join([n, words[n], respell(say), *rest]))
    text = (HERE / "brief.md").read_text(encoding="utf-8")
    first = ", ".join(f"`{n}`" for n in FIRST if n in words)
    for k, v in {"PEOPLE": people, "LINES": "\n".join(rows), "SCRIPT": (HERE / "check.py").read_text(encoding="utf-8").rstrip(), "COUNT": str(len(words)), "MISSIONS": str(len(story)), "NINETY": str(len(words) * 97 // 100), "FIRST": first}.items(): text = text.replace(f"@@{k}@@", v)
    assert "@@" not in text
    (HERE / "out").mkdir(exist_ok=True); out = HERE / "out/Tidebreak-Voices-Arabic.md"; out.write_text(text, encoding="utf-8"); print(f"{out}: {len(words)} lines, {len(text) // 1000} thousand signs")

def put(package):
    words, _, _, story = gather(); game = json.loads(GAME.read_text(encoding="utf-8")); new = []
    with zipfile.ZipFile(package) as z:
        for entry in z.infolist():
            path = Path(entry.filename)
            if path.suffix != ".ogg" or path.stem not in words: continue
            data = z.read(entry)
            if data[:4] != b"OggS": sys.exit(f"{path.name} is no OGG file; nothing more was changed")
            (SOUNDS / path.name).write_bytes(data); new.append(path.stem)
    for n in new:
        if n in game: game[n] = words[n]
    GAME.write_text(json.dumps(game, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    left = [n for n in words if n not in new]
    print(f"{len(new)} recordings and their words are in the game. {len(left)} were not in the package" + (": " + ", ".join(left[:20]) if left else ""))
    print("Now: godot --headless --path game --import, then commit the files together with their .import")

if __name__ == "__main__":
    order = sys.argv[1] if len(sys.argv) > 1 else ""
    if order == "sofar": build(True)
    elif order == "missing": print("\n".join(gather()[2][:60]) or "Nothing is missing")
    elif order == "put" and len(sys.argv) == 3: put(sys.argv[2])
    elif not order: build()
    else: sys.exit(__doc__)
