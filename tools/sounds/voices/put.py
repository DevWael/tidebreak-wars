#!/usr/bin/env python3
"""Puts a package of the sound agent into the game: python3 put.py tidebreak-voices-LANGUAGE.zip [LANGUAGE] [--part]. For every language.

Only what is in the package changes. The texts in the tables of the game follow what is said, for the same files only.
English and Arabic have a put of their own, which is called from here."""
import csv, json, subprocess, sys, zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent; quote = lambda t: json.dumps(t, ensure_ascii=False)

def put(package, name):
    sys.path.insert(0, str(HERE / "world")); import build
    l = build.Language(name); rows, _ = l.rows(); folder = build.ROOT / "game/sounds" / l.id; sounds, other = {}, {}
    with zipfile.ZipFile(package) as z:
        if "dialogue.csv" in z.namelist():  # lines that the agent has recorded with their spare words
            other = {Path(r["file"]).stem: " ".join(r["dialogue"].split()) for r in csv.DictReader(z.read("dialogue.csv").decode("utf-8-sig").splitlines())}
        for entry in z.infolist():
            path = Path(entry.filename)
            if path.suffix != ".ogg" or path.stem not in rows: continue
            data = z.read(entry)
            if data[:4] != b"OggS": sys.exit(f"{path.name} is no OGG file; nothing was changed")
            sounds[path.stem] = data
    now = {n: l.shown(other.get(n, rows[n]["words"])) for n in sounds}; changed = [n for n in now if not build.same_words(now[n], l.today[n])]
    if not sounds: sys.exit("The package has no recording of the game; nothing was changed")
    if new := not folder.exists():  # the game offers a language as soon as it has a folder
        silent = [n for n in l.game if n not in sounds]
        if len(silent) > len(l.game) * .05 and "--part" not in sys.argv: sys.exit(f"{l.title} has no voices in the game yet, and {len(silent)} of {len(l.game)} lines are not in the package: the game would offer a language that is mostly silent. Nothing was changed. With --part it goes in all the same")
    folder.mkdir(exist_ok=True)
    for n, data in sounds.items(): (folder / f"{n}.ogg").write_bytes(data)
    table = json.loads(l.voices.read_text(encoding="utf-8")); table |= {n: w for n, w in now.items() if n in table}
    l.voices.write_text(json.dumps(table, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    screen = l.screen.read_text(encoding="utf-8")
    for n in changed:
        if n[0] != "m": continue
        old, new = (f"{quote(l.game[n]['words'])}: {quote(w)}" for w in (l.today[n], now[n]))
        if old in screen: screen = screen.replace(old, new)
        elif new not in screen: print(f"{n}: not found in {l.screen.name}")
    l.screen.write_text(screen, encoding="utf-8")
    if new: print(f"{l.title} is new: the settings offer it by themselves now, and whoever reads the game in it hears it at once")
    missing = [n for n in l.game if n not in sounds]; people = {}
    for n in missing: people[l.game[n]["who"]] = people.get(l.game[n]["who"], 0) + 1
    print(f"{len(sounds)} recordings are in {folder.relative_to(build.ROOT)}, {len(changed)} with other words than before, {len([n for n in sounds if n in other])} of them with spare words.")
    print(f"{len(missing)} are not in the package: " + ", ".join(f"{p} {c}" for p, c in sorted(people.items(), key=lambda x: -x[1])))
    print("Now: tools/sounds/smaller.py, tools/check.py, godot --headless --path game --import, then commit the files together with their .import")

if __name__ == "__main__":
    if len(sys.argv) < 2: sys.exit(__doc__)
    package = sys.argv[1]; name = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != "--part" else Path(package).stem.split("-")[-1]
    if name in ("english", "arabic"):
        sys.exit(subprocess.run([sys.executable, str(HERE / name / "build.py"), "put", package]).returncode)
    else: put(package, name)
