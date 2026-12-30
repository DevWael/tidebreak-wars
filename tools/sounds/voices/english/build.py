#!/usr/bin/env python3
"""Makes Tidebreak-Voices-English.md, the one file for the sound agent, and puts new recordings into the game.

  python3 build.py            writes the file from brief.md, people.txt, cards.txt, lines/*.txt, the check of the Arabic voices, and
                              changed-words.csv: which words are other than in the game today
  python3 build.py test [WHO] what is wrong with the lines, or with those of one person
  python3 build.py work WHO   for a writer: the lines of a person, or all that begin so (m_ten1), as they are today, with the direction of the Arabic ones
  python3 build.py take FILE  takes changed rows out of a file into lines/, each in the place of the old one
  python3 build.py cues FILE  the same for single directions: file | old direction | new direction
  python3 build.py put ZIP    puts the recordings into game/sounds and, for the same files only, the new words into the tables of the game

A row in lines/ : file | words | say | moment | feeling | to | loud | speed | hit | play | spare. guide.md tells how it is written."""
import csv, io, json, re, sys, zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent; ROOT = HERE.parents[3]; ARABIC = HERE.parent / "arabic"
GAME, SOUNDS, RIVALS = ROOT / "game/languages/voices/en.json", ROOT / "game/sounds", ROOT / "data/commanders/lines.csv"
PLANS = [*sorted((ROOT / "data/missions").glob("*.json")), *sorted((ROOT / "data/sharp").glob("*.json")), *sorted((ROOT / "data/missions/together").glob("*.json"))]
STORY = {"usa": "commander-usa", "egypt": "commander-egypt", "russia": "commander-russia", "germany": "commander-germany", "north-korea": "commander-north-korea", "france": "commander-france",
    "pakistan": "commander-pakistan", "ukraine": "commander-ukraine", "iran": "commander-iran", "nine": "machine-nine", "ten": "machine-ten", "eleven": "machine-eleven",
    "anisa": "village-anisa", "awadein": "village-awadein", "simsim": "village-simsim", "karima": "village-karima"}
LOUD, SPEED = {"whisper", "low", "normal", "loud", "shout"}, {"slow": 10.5, "normal": 13, "quick": 15, "rush": 17}  # letters in a second
DRY = {"announcer-russia", "unit-russia", "commander-russia", "unit-drone", "unit-redboat", "unit-redtank", "machine-nine", "machine-eleven", "commander-north-korea"}
FIRST = ["a_egypt_flood_soon0", "a_russia_ebb_soon0", "a_france_welcome0", "a_north-korea_victory0", "v_tank_select1", "v_hover_move2", "v_sub_move4", "v_drone_select3", "v_infantry_attack0", "v_redboat_attack0", "e_egypt_greeting0", "e_russia_greeting0",
    "m_xii4_sit3", "m_xii1_early0", "m_xii4_empty0", "m_xi4_silence0"]
MOST = {"flood_soon": 50, "ebb_soon": 50, "strike": 40, "ready": 32, "welcome": 60, "winning": 60, "losing": 60, "victory": 75, "defeat": 75}
FIFTY = {"unit_lost", "ship_lost", "air_lost", "building_lost", "command_lost", "vent_lost", "tank_drowned", "ice_broken", "sea_stopped", "bridge_down", "enemy_power", "enemy_ready", "power_ready", "choose_target", "launched", "strike_stopped", "our_strike_stopped"}
SPARE = {"strike_stopped", "strike", "enemy_power", "enemy_ready", "power_ready", "launched", "our_strike_stopped", "air_raid", "submarine", "base_attacked", "attacked"}
HARSH = re.compile(r"\b(kill\w*|shoot\w*|shot|dead|deadly|die[sd]?|dying|death|blood\w*|corpse\w*|guns?|gunfire|bomb\w*|bullets?|weapon\w*|enem\w*|threat\w*|arm(y|ies)|wars?|warships?|soldiers?|missiles?|torpedo\w*|rifles?|terror\w*|battle\w*|fight\w*|attack\w*|explo(de|sion)\w*|sergeant|troops?|military|nuclear|murder\w*|knife|knives|grenade\w*|cannons?|shells?|ammunition|execut\w*|slaughter\w*|destroy\w*)\b", re.I)

STOPS = re.compile(r"\b(a stop|one stop|small stop|long stop|full stop|then stops|a pause|small pause|one beat|a beat|half a beat|silence|waits|long look|small wait|a wait|breathes in|breath in|half a breath|swallows)\b")
# A direction must have something for the voice. These words are heard; a picture alone is not.
HEARD = re.compile(r"\b(\w*(low|high|loud|soft|quiet|whisper|breath|slow|fast|quick|long|short|stop|paus|level|flat|even|ris|climb|fall|drop|sink|sank|light|heav|weight|hard|firm|clip|sharp|thin|deep|hush|near|close|call|shout|bark|sing|sung|hum|murmur|mutter|growl|purr|chirp|squeak|sigh|laugh|chuckl|giggl|smil|grin|warm|cold|cool|dry|drie|crisp|rough|hoarse|rasp|voice|tone|note|pitch|melod|tune|speed|rush|hurr|tumbl|roll|stretch|drag|linger|lean|punch|push|swing|slid|glid|jump|leap|bounc|spring|shoot|burst|crack|trembl|shak|wobbl|stumbl|snap|bit|spit|swallow|trail|fad|vanish|hang|held|hold|lift|rais|peak|top|summit|ring|bright|dark|small|tiny|big|wide|open|full|round|gentl|calm|steady|brisk|swift|lazy|lazi|sleep|yawn|groan|moan|whin|wail|cheer|boom|bellow|roar|thunder|echo|gasp|sniff|hiss|purr|silk|velvet|nasal|chest|throat|beat|rhythm|stress|accent|down|up|upward|downhill|uphill|away|forward|pleading|begging|proud|curl|bend|bow|float|flutter|skip|dart|run|ran|rac|trot|creep|settl|land|plant|place|set|lay|laid|cut|chop|tap|knock|hammer|stroke|melt|thaw|freez|froz)\w*)\b", re.I)

def spoken():
    """Every spoken line of the game, from its own tables: file -> speaker, words of today, mood, the title of the mission."""
    found = {n: dict(who={"a": "announcer-", "v": "unit-", "e": "commander-"}[n[0]] + n.split("_")[1], words=w, mood="", of="") for n, w in json.loads(GAME.read_text(encoding="utf-8")).items()}
    once = {}
    for file in PLANS:
        plan = json.loads(file.read_text(encoding="utf-8")); first = plan.get("of")
        said = [(f"briefing{n}", l["who"], l) for n, l in enumerate(plan.get("briefing", []))] + [(f"{e['id']}{n}", d["say"], d) for e in plan["events"] for n, d in enumerate(e["do"]) if "say" in d]
        for name, who, line in said:
            if "•" in line["text"] or first and once.get((who, line["text"])) == first: continue  # light only; or the mission for one has it, and the game takes that voice
            if not first: once[who, line["text"]] = plan["id"]
            found[f"m_{plan['id']}_{name}"] = dict(who=STORY[who], words=line["text"], mood=line["mood"], of=plan.get("title", f"{first} for two"))
    return found

def people(): return {r[0]: r[1:] for l in (HERE / "people.txt").read_text(encoding="utf-8").splitlines() if (r := l.split(" | "))[0]}

def rows():
    got, wrong = {}, []
    for f in sorted((HERE / "lines").glob("*.txt")):
        for l in f.read_text(encoding="utf-8").splitlines():
            if not l.strip() or l.startswith("#"): continue
            r = [p.strip() for p in l.split(" | ")]
            if len(r) != 11: wrong.append(f"{f.name}: {r[0]}: {len(r)} parts, not 11"); continue
            if r[0] in got: wrong.append(f"{r[0]}: is there twice")
            got[r[0]] = dict(zip("words say moment feeling to loud speed hit play spare".split(), r[1:])); got[r[0]]["said"] = r[1] if r[2] == "=" else r[2]
    return got, wrong

flat = lambda t: " ".join(t.split())
letters = lambda t: re.sub(r"[^a-z0-9àâçéèêëîïôûüœö]", "", t.lower())

def longest(name, r):
    """Seconds that a line may last: by its letters, its speed and its stops."""
    t = r["said"]; seconds = len(t) / SPEED[r["speed"]] + .2 * len(re.findall(r"[.!?] ", t.replace("...", ""))) + .3 * t.count("...") + .25
    waits = len(STOPS.findall(" ".join(re.findall(r"\[([^\]]*)\]", r["play"])))); seconds += .35 * waits
    if name.startswith("v_") and not waits and not (r["speed"] == "slow" and re.search(r"[.!?] ", t)) and len(t) <= {"slow": 14, "normal": 20, "quick": 23, "rush": 26}[r["speed"]]: return 1.6
    least = 1.0 if name[0] != "m" else 2.5 if r["feeling"] == "5" and r["speed"] == "slow" else 1.7  # a single word of the story needs its silence
    return max(least, round(seconds + .05, 1))

def limit(name, today):
    kind, _, line = name.split("_", 2); line = line.rstrip("0123456789")
    return {"v": 45, "e": 80}.get(kind) or (len(today) + 5 if kind == "m" else MOST.get(line, 50 if line in FIFTY else 45))

def test(who=""):
    game = spoken(); got, wrong = rows(); cast = people(); wrong += [f"{n}: the game has no such line" for n in got if n not in game]
    if set(cast) != {v["who"] for v in game.values()}: wrong.append(f"people.txt and the game differ: {set(cast) ^ {v['who'] for v in game.values()}}")
    wrong += [f"{n}: has no direction yet" for n in game if n not in got]
    for n, r in got.items():
        if n not in game: continue
        say = lambda text: wrong.append(f"{n}: {text}"); w = r["words"]; line = n.split("_", 2)[2].rstrip("0123456789"); kind = n[0]
        if r["say"] != "=" and letters(r["say"]) != letters(w) and not re.search(r"\d|[A-Z]{3}", w): say(f"says other words: {w} / {r['say']}")
        if r["feeling"] not in list("12345") or r["loud"] not in LOUD or r["speed"] not in SPEED: say(f"{r['feeling']}, {r['loud']}, {r['speed']}"); continue
        if flat(re.sub(r"\[[^\]]*\]", " ", r["play"])) != flat(r["said"]): say("play has other words than say")
        if not r["play"].startswith("[") or re.search(r"\]\s*\[|\]\s*$", r["play"]): say("play: a word without a direction or a direction without a word")
        if letters(r["hit"]) not in letters(w) or not r["hit"].strip("-"): say(f"hit is not in the words: {r['hit']}")
        if len(w) > limit(n, game[n]["words"]): say(f"{len(w)} letters, at most {limit(n, game[n]['words'])}: {w}")
        if kind == "m" and len(w.split()) > (17 if n.endswith("briefing0") else 15): say(f"{len(w.split())} words, at most 15")
        cues = r["play"].count("["); most = 2 if longest(n, r) <= 1.7 else 3 if longest(n, r) <= 3 else 5 if longest(n, r) <= 5 else 7
        if cues > most: say(f"{cues} directions in {longest(n, r)} s, at most {most}")
        for part in ("moment", "play"):
            text = r["moment"] if part == "moment" else " ".join(re.findall(r"\[([^\]]*)\]", r["play"]))
            if m := HARSH.search(text): say(f"{part} speaks of violence: {m[0]}")
        pieces = [(c, p) for c, p in re.findall(r"\[([^\]]*)\]([^\[]*)", r["play"]) if letters(r["hit"]) in letters(p)]; key = [letters(k) for k in r["hit"].split()]
        if pieces and not re.search(r"\d", r["hit"]) and not any(len(p.split()) <= len(key) + 1 or key[0] in letters(c) or key[-1] in letters(c) for c, p in pieces): say(f"the direction does not say how {r['hit']} is hit: {pieces[0][0]}")
        slow = [c for c, _ in re.findall(r"\[([^\]]*)\]([^\[]*)", r["play"]) if re.search(r"\b(slow|slower|slowly|unhurried|drawl\w*|in no hurry|word by word|each word|every word)\b", c)]
        if slow and (r["speed"] == "rush" or r["speed"] == "quick" and len(slow) * 2 >= r["play"].count("[")): say(f"speed is {r['speed']}, but: {slow[0]}")
        for cue in re.findall(r"\[([^\]]*)\]", r["play"]):
            if not HEARD.search(cue): say(f"nothing to hear in: {cue}")
            if not 1 < len(cue.split()) < 9: say(f"a direction has 2 to 8 words: {cue}")
        if not 8 <= len(r["moment"].split()) <= 32: say(f"moment has {len(r['moment'].split())} words")
        if kind == "v" and (m := HARSH.search(w)): say(f"the crew says {m[0]}: {w}")
        needs = line in SPARE or bool(HARSH.search(w)) or "target" in w.lower() if kind == "a" else line in ("attack", "ability", "retreat") if kind == "v" else bool(HARSH.search(w))
        if needs and r["spare"] == "-": say("needs a spare line")
        if r["spare"] != "-" and (HARSH.search(r["spare"]) or len(r["spare"]) > len(w) + 6): say(f"spare is harsh or longer: {r['spare']}")
        if line == "flood_soon" and not w.startswith("Water") or line == "ebb_soon" and not w.startswith("The sea"): say(f"begins wrongly: {w}")
        if kind == "a" and line in ("flood_soon", "ebb_soon") and "ten seconds" not in w.lower(): say("ten seconds are missing")
    said, cues, short = {}, {}, {}
    for n in game:
        if n not in got: continue
        r = got[n]; p = game[n]["who"]
        if n[0] in "ave" and r["words"] in said.setdefault(n[0], {}) and len(r["words"]) > 14: wrong.append(f"{n}: the same words as {said[n[0]][r['words']]}: {r['words']}")
        said.setdefault(n[0], {})[r["words"]] = n; before = cues.setdefault(p, [])
        for cue in re.findall(r"\[([^\]]*)\]", r["play"]):
            if cue in before[-20:]: wrong.append(f"{n}: the same direction again: {cue}")
            before.append(cue)
        if n[0] == "v": short.setdefault(n.rstrip("0123456789"), []).append(longest(n, r) <= 1.6)
    wrong += [f"{a}: only {sum(s)} short lines of {len(s)}" for a, s in short.items() if sum(s) < {5: 3, 4: 3, 3: 2, 2: 1}[len(s)]]
    texts = {}
    for n, g in game.items():
        if n[0] == "m" and n in got and texts.setdefault((g["who"], g["words"]), got[n]["words"]) != got[n]["words"]: wrong.append(f"{n}: other words than the same line in another mission")
    if who: wrong = [w for w in wrong if game.get(w.split(":")[0], {}).get("who", "").startswith(who) or w.split("_")[0] == "v" and w.split("_")[1] == who.split("-", 1)[-1] or w.startswith(who) or ".txt:" in w]
    return wrong

def work(who):
    sys.path.insert(0, str(ARABIC)); game = spoken(); old = {}; words = json.loads((ARABIC / "next.json").read_text(encoding="utf-8"))
    for f in sorted((ARABIC / "directions").glob("*.txt")):
        for l in f.read_text(encoding="utf-8").splitlines():
            if len(r := [p.strip() for p in l.split("|")]) == 10: old[r[0]] = r
    print((f"# {who} | " + " | ".join(people()[who]) + "\n" if who in people() else "") + "# file | words of today | mood | Arabic words | Arabic moment | feeling | loud | speed")
    for n, g in game.items():
        if g["who"] != who and not n.startswith(who): continue
        o = old.get(n, [""] * 10); print(" | ".join([n, *([] if g["who"] == who else [g["who"]]), g["words"], g["mood"], words.get(n, ""), o[2], o[3], o[5], o[6]]))

def changed():
    game = spoken(); got, _ = rows(); out = io.StringIO(); w = csv.writer(out, lineterminator="\n"); w.writerow(["file", "old", "new"])
    different = [(n, game[n]["words"], got[n]["words"]) for n in game if n in got and got[n]["words"] != game[n]["words"]]; w.writerows(different)
    (HERE / "changed-words.csv").write_text(out.getvalue(), encoding="utf-8-sig"); return len(different)

def take(file):
    new = {l.split(" | ")[0]: l.strip() for l in Path(file).read_text(encoding="utf-8").splitlines() if l.count(" | ") == 10}; count = 0
    for f in sorted((HERE / "lines").glob("*.txt")):
        old = f.read_text(encoding="utf-8").splitlines(); out = [new.get(l.split(" | ")[0], l) for l in old]
        if out != old: count += sum(a != b for a, b in zip(out, old)); f.write_text("\n".join(out) + "\n", encoding="utf-8")
    print(f"{count} rows changed, {len(new)} given")

def cues(file):
    new = [[p.strip() for p in l.split(" | ")] for l in Path(file).read_text(encoding="utf-8").splitlines() if l.count(" | ") == 2]; done = 0
    for f in sorted((HERE / "lines").glob("*.txt")):
        text = f.read_text(encoding="utf-8").splitlines(); before = list(text)
        for i, l in enumerate(text):
            for n, a, b in new:
                if l.startswith(n + " | "): text[i] = l = l.replace(f"[{a}]", f"[{b}]", 1); done += f"[{b}]" in l
        if text != before: f.write_text("\n".join(text) + "\n", encoding="utf-8")
    print(f"{done} of {len(new)} directions are in")

def script():
    """The check of the Arabic voices with what is other here. Each piece must be there exactly once: when somebody changes it, we hear of it."""
    text = (ARABIC / "check.py").read_text(encoding="utf-8").rstrip()
    for old, new in json.loads((HERE / "check-changes.json").read_text(encoding="utf-8")):
        if text.count(old) != 1: sys.exit(f"arabic/check.py has changed, {text.count(old)} times: {old[:80]}")
        text = text.replace(old, new)
    compile(text, "check.py", "exec")
    return text

def build():
    if wrong := test(): sys.exit("\n".join(wrong[:40]) + f"\n{len(wrong)} problems")
    game = spoken(); got, _ = rows(); cast = people(); cards = dict(l.split(" | ", 1) for l in (HERE / "cards.txt").read_text(encoding="utf-8").splitlines()); out = []
    assert set(cards) == set(cast)
    order = [(p, [n for n in game if game[n]["who"] == p]) for p in cast]
    for p, own in order:
        voice, accent, who, melody, phrase = cast[p]
        out += ["@" + p, f"# {voice}. {accent}. {who}", f"# Melody: {melody}" + (f" Returning phrase: \"{phrase}\"" if phrase != "-" else ""), f"# Card: {cards[p]}"]
        for n in own:
            r = got[n]
            out.append(" | ".join([n, r["words"], r["say"], r["moment"], r["feeling"], r["to"], r["loud"], r["speed"], r["hit"], r["spare"], str(longest(n, r)), r["play"]]))
    kinds = {k: sum(n[0] == k for n in game) for k in "avem"}; text = (HERE / "brief.md").read_text(encoding="utf-8")
    table = "\n".join(f"{p} | {c[0]} | {c[1]} | {c[2]}" for p, c in cast.items())
    scenes = {}
    for n in game:
        if n[0] == "m": scenes.setdefault(n.split("_")[1], []).append(n)
    story = "\n".join(f"{m} {' '.join(own)}" for m, own in scenes.items())
    for k, v in {"STORY": story, "PEOPLE": table, "LINES": "\n".join(out), "SCRIPT": script(), "COUNT": str(len(game)), "ANNOUNCERS": str(kinds["a"]), "CREWS": str(kinds["v"]), "RIVALS": str(kinds["e"]), "MISSIONS": str(kinds["m"]), "FIRST": ", ".join(f"`{n}`" for n in FIRST), "PERSONS": str(len(cast))}.items(): text = text.replace(f"@@{k}@@", v)
    assert "@@" not in text and all(n in game for n in FIRST)
    file = HERE / "Tidebreak-Voices-English.md"; file.write_text(text, encoding="utf-8"); print(f"{file.name}: {len(game)} lines {kinds}, {len(text) // 1000} thousand signs; {changed()} lines have other words than the game today")

if __name__ == "__main__":
    order, *rest = sys.argv[1:] or [""]
    if order == "test": w = test(*rest); print("\n".join(w[:80]) or "All right", f"\n{len(w)} problems" if w else "")
    elif order == "work" and rest: work(rest[0])
    elif order == "cues" and rest: cues(rest[0])
    elif order == "take" and rest: take(rest[0])
    elif order == "put" and rest: import put; put.put(rest[0])
    elif not order: build()
    else: sys.exit(__doc__)
