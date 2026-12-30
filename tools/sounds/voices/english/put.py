"""Puts the package of the sound agent into the game: python3 build.py put ZIP. Only what is in the package changes."""
import csv, json, re, sys, zipfile
from pathlib import Path
import build

quote = lambda t: json.dumps(t, ensure_ascii=False)

def put(package):
    game, (rows, _), sounds, other = build.spoken(), build.rows(), {}, {}
    with zipfile.ZipFile(package) as z:
        if "dialogue.csv" in z.namelist():  # lines that the agent has recorded with their spare words
            other = {Path(r["file"]).stem: " ".join(r["dialogue"].split()) for r in csv.DictReader(z.read("dialogue.csv").decode("utf-8-sig").splitlines())}
        for entry in z.infolist():
            path = Path(entry.filename)
            if path.suffix != ".ogg" or path.stem not in game: continue
            data = z.read(entry)
            if data[:4] != b"OggS": sys.exit(f"{path.name} is no OGG file; nothing was changed")
            sounds[path.stem] = data
    now = {n: other.get(n, rows[n]["words"]) for n in sounds}
    changed = {n: w for n, w in now.items() if w != game[n]["words"]}
    for n, data in sounds.items(): (build.SOUNDS / f"{n}.ogg").write_bytes(data)

    table = json.loads(build.GAME.read_text(encoding="utf-8")); table |= {n: w for n, w in now.items() if n in table}
    build.GAME.write_text(json.dumps(table, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    def swap(files, old, new):
        """The same text with another sentence in it. Returns in how many places."""
        count = 0
        for f in files:
            text = f.read_text(encoding="utf-8")
            if hits := text.count(old): f.write_text(text.replace(old, new), encoding="utf-8"); count += hits
        return count
    for n in changed:
        old, new = game[n]["words"], changed[n]
        if n[0] == "e": swap([build.RIVALS], f'"{old.replace(chr(34), chr(34) * 2)}"', f'"{new.replace(chr(34), chr(34) * 2)}"') or print(f"{n}: not found in {build.RIVALS.name}")
        if n[0] == "m":
            swap(build.PLANS, f'"text": {quote(old)}', f'"text": {quote(new)}') or print(f"{n}: not found in the missions")
            for f in sorted((build.ROOT / "game/languages").glob("*.json")):  # the English sentence is the key of the translations
                if f'{quote(new)}:' not in f.read_text(encoding="utf-8"): swap([f], f"{quote(old)}:", f"{quote(new)}:")
    missing = [n for n in game if n not in sounds]; people = {}
    for n in missing: people[game[n]["who"]] = people.get(game[n]["who"], 0) + 1
    print(f"{len(sounds)} recordings are in the game, {len(changed)} with other words than before, {len([n for n in sounds if n in other])} of them with spare words.")
    print(f"{len(missing)} are not in the package: " + ", ".join(f"{p} {c}" for p, c in sorted(people.items(), key=lambda x: -x[1])))
    print("Now: python3 tools/sounds/voices/missions.py, tools/sounds/smaller.py, tools/check.py, godot --headless --path game --import, then commit the files together with their .import")
