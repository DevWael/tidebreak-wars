"""Check that the reference, the data and the screens agree.

  python3 tools/check.py      # exits with 1 if anything is wrong
"""
import csv
import json
import re
import subprocess
import sys
from pathlib import Path

import army_page
import languages
import pacing
import same_levels

ROOT = Path(__file__).resolve().parent.parent
SCREENS = ROOT / "design/screens"
PHASES = [("ebb", 150), ("rising", 90), ("flood", 150), ("falling", 90)]
problems = []


def check(ok, message):
    if not ok:
        problems.append(message)


def table(name):
    with open(ROOT / f"data/{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


def tide_at(clock):
    minutes, seconds = map(int, clock.split(":"))
    left = (minutes * 60 + seconds) % sum(length for _, length in PHASES)
    for phase, length in PHASES:
        if left < length:
            return phase, length - left
        left -= length


def data_checks():
    units, structures = table("units"), table("structures")
    check(len(units) == 29, f"expected 29 units, found {len(units)}")
    check(len(structures) == 35, f"expected 35 structures, found {len(structures)}")
    names = {s["Structure"] for s in structures}
    for u in units:
        for place in re.split(r" or ", u["Built at"]):
            check(place in names or place == "Automatic", f"{u['Unit']}: unknown building {place}")
    for phase, (_, length) in zip(table("tide_phases"), PHASES):
        check(phase["Length"] == f"{length} s", f"tide phase {phase['Phase']} length differs")
    for row in table("unit_weapons") + table("structure_weapons"):
        owner = row.get("Unit") or row.get("Structure")
        check(owner in names | {u["Unit"] for u in units}, f"weapon on unknown object {owner}")
    return units, structures


def amount(text):
    """The first number of a cell written for people: '1,100 BF' is 1100, '55 m (77 m locked down)' is 55, '32 x 2' is 64."""
    first, times = re.match(r"([\d.,]+)(?: x (\d+))?", text).groups()
    return float(first.replace(",", "")) * int(times or 1)


def game_checks():
    """data/game is what the game loads, and docs/armies.md says it. Only the damage table must still be the one of the reference: all balance rests on it."""
    says = army_page.words()
    for row in table("game/units"):
        if row["role"] == "isle": continue  # a part of the walking island: nobody builds it, and its sign says what it is
        say, name = says.get(row["id"], {}), row["name"]
        check(say.get("job"), f"game/words.txt: nobody says what {name} is for")
        check(row["tab"] in ("structures", "defences", "none") or say.get("weak"), f"game/words.txt: {name} needs a line 'weak'")
        for key in ("strong", "weak"):
            check(not re.search(r"[.:;]", say.get(key, "")) and len(say.get(key, "")) <= 50, f"game/words.txt: {name}, '{key}' has only names of enemies, no sentence")
        check(len(say.get("job", "")) <= 200, f"game/words.txt: the job of {name} is too long to read in a match")
    for game, people in zip(table("game/damage"), table("damage_types")):
        for column in ("Infantry", "Light", "Heavy", "Hull", "Air"):
            check(int(game[column.lower()]) == amount(people[column]), f"game/damage.csv: {game['type']} against {column} differs from the reference")
        check(game["type"] == people["Damage type"].lower() and int(game["structure"]) == amount(people["vs structures"]), f"game/damage.csv: {game['type']} differs from the reference")
    check((ROOT / "docs/armies.md").read_text(encoding="utf8") == army_page.page(), "docs/armies.md is old: run tools/army_page.py")


def wreck_checks(units):
    text = (ROOT / "docs/object-reference.md").read_text(encoding="utf8")
    cost = {u["Unit"]: pacing.number(u["Cost"]) for u in units}
    for name, body in re.findall(r"^### (.+?) · .*?\n(.*?)(?=^##)", text, re.S | re.M):
        found = re.search(r"On death[^\n]*?(\d+) BF(?: of)? salvage", body)
        if found and name in cost:
            want = round(cost[name] * 0.15)
            check(int(found.group(1)) == want, f"{name}: wreck is {found.group(1)} BF, 15% is {want}")


def screen_checks(units, structures):
    cost = {}
    for row in units + structures:
        cost[row.get("Unit") or row.get("Structure")] = pacing.number(row["Cost"])
    for page in SCREENS.glob("A0*.dc.html"):
        for name, price in re.findall(r'"name": "([^"]+)"[^}]*?"cost": "([\d,]+)"', page.read_text(encoding="utf8")):
            check(cost.get(name) == int(price.replace(",", "")), f"{page.name}: {name} costs {price}, data says {cost.get(name)}")
    for page in SCREENS.glob("*.dc.html"):
        for tag in re.findall(r'<dc-import name="C-Hud"[^>]*>', page.read_text(encoding="utf8")):
            value = dict(re.findall(r'([\w-]+)="([^"]*)"', tag))
            phase, left = tide_at(value["clock"])
            shown = sum(int(n) * k for n, k in zip(value["timer"].split(":"), (60, 1)))
            check(value["phase"] == phase and abs(shown - left) <= 1,
                  f"{page.name}: at {value['clock']} the tide is {phase} with {left} s left, screen shows {value['phase']} {value['timer']}")


# One name for one thing: docs/wording.md. What a player reads never says these.
OLD_NAMES = re.compile(r"brine-fire|\bEbb\b|\bFlood\b|\bflats\b|\bplateaus?\b|mass destruction|command structure|\bstilts\b|superweapon", re.I)
NO_PLAYER_READS = re.compile(r"Test|NarratorCheck|SampleSaves|Landscape\.cs")


def wording_checks():
    """Texts are found as strings with a space, or with a capital at the start: names of files, keys and columns have neither."""
    for path in sorted([*ROOT.glob("game/*.cs"), *ROOT.glob("src/Record/*.cs"), *ROOT.glob("src/Saves/*.cs")]):
        if NO_PLAYER_READS.search(path.name):
            continue
        for number, line in enumerate(path.read_text("utf8").split("\n"), 1):
            if line.lstrip().startswith("//"):
                continue
            # A phase of the tide that is written out as it is says Ebb or Rising.
            check(not re.search(r'\$"\{[\w.]*[Pp]hase(\([\w.]*\))?\}', line), f"{path.relative_to(ROOT)}:{number}: write a phase of the tide with TideClock.NameOf, see docs/wording.md")
            # What stands in the braces of a text is code.
            line = re.sub(r"(?:TidePhase|Occasion|Mover)\.\w+", "", re.split(r"\s//", line)[0])
            for text in re.findall(r'"((?:[^"\\]|\\.)*)"', line):
                if (" " in text or text[:1].isupper()) and "/" not in text.split(" ")[0]:
                    old = OLD_NAMES.search(text)
                    check(not old, f"{path.relative_to(ROOT)}:{number}: '{old and old[0]}' in a text, see docs/wording.md: {text[:80]}")
    tables = [ROOT / "data/game" / name for name in ("words.txt", "abilities.csv", "effects.csv", "ground.csv")]
    for path in tables:
        for number, line in enumerate(path.read_text("utf8").split("\n"), 1):
            old = None if line.startswith("#") else OLD_NAMES.search(line)
            check(not old, f"{path.relative_to(ROOT)}:{number}: '{old and old[0]}' in a text, see docs/wording.md")
    for path in sorted([*(ROOT / "data/missions").glob("*.json"), *(ROOT / "data/sharp").glob("*.json")]):
        for text in {t for _, t in languages.map_texts(json.loads(path.read_text("utf8")), "")}:
            old = OLD_NAMES.search(text)
            check(not old, f"{path.relative_to(ROOT)}: '{old and old[0]}' in a text, see docs/wording.md: {text[:80]}")
    for path in sorted((ROOT / "data/maps").glob("*.json")):
        plan = json.loads(path.read_text("utf8"))
        old = OLD_NAMES.search(plan.get("title", "") + " " + plan.get("about", ""))
        check(not old, f"{path.relative_to(ROOT)}: '{old and old[0]}' in its text, see docs/wording.md")


def packed_checks():
    """The scripts of tools/maps write their files with gzip. The game reads that too, but the download is 40 % larger: docs/download-parts.md."""
    for path in sorted((ROOT / "game/maps").glob("*.view")):
        block = path.read_bytes()[:24]
        check(block[20:21] == b"N" if block[:4] == b"VIEW" else block[16:17] == b"N", f"{path.relative_to(ROOT)} is not packed: run tools/maps/tight.sh")
    for path in sorted((ROOT / "data/maps").glob("*.land")):
        check(path.name.startswith("practice") or path.read_bytes()[12:13] == b"N", f"{path.relative_to(ROOT)} is not packed: run tools/maps/tight.sh")


def level_checks():
    """A level of detail that is there twice: tools/same_levels.py."""
    for path in sorted((ROOT / "game/assets").rglob("*.glb")):
        gltf, blob = same_levels.read(path)
        gone = same_levels.needless({n: same_levels.shape(gltf, blob, node) for n, node in same_levels.levels(gltf).items()})
        check(not gone, f"{path.relative_to(ROOT)}: level {gone} is the same as the next one: run tools/same_levels.py --remove")


def handed_checks():
    """What the engine's library makes inside a call nobody holds, so it can be lost in the middle: docs/hunt.md. src/Holder holds all the rest."""
    for file in sorted((ROOT / "game").glob("*.cs")):
        check(file.name == "Handed.cs" or "AddSurfaceFromArrays(" not in file.read_text(encoding="utf8"), f"game/{file.name}: use Handed.Surface in the place of AddSurfaceFromArrays")
        if file.name != "Beside.cs" and not file.name.startswith("SelfTest"):
            check(not re.search(r"(?<![\w.])Task\.Run\(|new Thread\(|GetTree\(\)\.Quit\(", file.read_text(encoding="utf8")), f"game/{file.name}: work beside the drawing goes through Beside.Run, and the end through Beside.Quit")
        if file.name != "KeptFile.cs" and not file.name.startswith("SelfTest"):
            check(not re.search(r"\.Save\((File|Path|_file|SeenFile|\"user:)", file.read_text(encoding="utf8")), f"game/{file.name}: a ConfigFile is written with SaveWhole, or the old one is lost when the program ends in the middle")


def language_checks():
    """Every text of the game stands in the table of every language: tools/languages.py."""
    for problem in languages.problems():
        check(False, problem)


def pacing_checks():
    start = pacing.starting_bf()
    for faction in pacing.ORDERS:
        fast, normal = pacing.timeline(faction, start, 0), pacing.timeline(faction, start, 0.5)
        check(fast["tier2"] >= 135, f"{faction}: Tier 2 possible at {pacing.mmss(fast['tier2'])}, before 2:15")
        check(normal["tier2"] <= 390, f"{faction}: Tier 2 with an army at {pacing.mmss(normal['tier2'])}, after 6:30")
        check(fast["tier3"] >= 255, f"{faction}: Tier 3 possible at {pacing.mmss(fast['tier3'])}, before 4:15")
        check(normal["tier3"] <= 810, f"{faction}: Tier 3 with an army at {pacing.mmss(normal['tier3'])}, after 13:30")
        check(fast["first_strike"] >= 840, f"{faction}: superweapon at {pacing.mmss(fast['first_strike'])}, before 14:00")


def wiki_check():
    """The pages for players say what the tables say: tools/wiki.py."""
    said = subprocess.run([sys.executable, ROOT / "tools/wiki.py", "--check"], capture_output=True, text=True)
    lines = (said.stdout + said.stderr).strip().splitlines()
    for line in lines[1:9] if said.returncode else []:
        check(False, line)
    check(said.returncode == 0 or len(lines) < 10, f"{len(lines) - 9} more in the wiki: python3 tools/wiki.py --check")


def joined_checks():
    """Nothing is left of a clash between two branches, and every script can be read."""
    found = subprocess.run(["git", "grep", "-nIE", "^(<{7}|[|]{7}|>{7})( |$)"], cwd=ROOT, capture_output=True, text=True).stdout
    for line in found.splitlines()[:9]:
        check(False, f"the mark of a clash is left: {line[:120]}")
    for script in sorted((ROOT / "tools").rglob("*.sh")):
        shell = "bash" if "bash" in script.open(encoding="utf8").readline() else "sh"
        read = subprocess.run([shell, "-n", script], capture_output=True, text=True)
        check(read.returncode == 0, f"{script.relative_to(ROOT)} cannot be read: {read.stderr.strip()[:200]}")


if __name__ == "__main__":
    joined_checks()
    units, structures = data_checks()
    game_checks()
    wreck_checks(units)
    screen_checks(units, structures)
    wording_checks()
    language_checks()
    handed_checks()
    packed_checks()
    level_checks()
    voices = subprocess.run([sys.executable, ROOT / "tools/sounds/voices/missions.py", "check"], capture_output=True, text=True)
    check(voices.returncode == 0, voices.stderr.strip())
    pacing_checks()
    wiki_check()
    for p in problems:
        print("PROBLEM", p)
    print(f"{len(problems)} problems")
    sys.exit(bool(problems))
