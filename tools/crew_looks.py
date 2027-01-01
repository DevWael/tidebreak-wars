#!/usr/bin/env python3
"""Development only: looks at the crew of ships, guns and machines from very near, each man by himself, always from the same places.
    tools/crew_looks.py FOLDER NAME,NAME... [--moments=2] [--men=2] [--game=GAME] [--far=7]      names as in data/game/units.csv
It reads where they stand from game/Dressing.Places.cs. --game: another state of the game, which has Inspect.Crews.cs too. Two such folders side by side:
    tools/crew_looks.py pairs BEFORE NOW OUT.jpg NAME-1,NAME-2...
It needs the same programs as tools/look.sh, a built game and, for pairs, Pillow."""
import csv, os, re, subprocess, sys
from pathlib import Path

here = Path(__file__).resolve().parents[1]
option = lambda name, usual: next((a.split("=", 1)[1] for a in sys.argv if a.startswith(f"--{name}=")), usual)
words = [a for a in sys.argv[1:] if not a.startswith("--")]


def places(model):
    found = re.search(rf'\["{model}"\] = new\(\[(.*?)\](?:, |\))', (here / "game/Dressing.Places.cs").read_text())
    return [[float(n.strip().rstrip("f")) for n in man.split(",")] for man in re.findall(r"new\(Duty\.\w+, ([^)]*)\)", found[1])] if found else []


def take(folder, names):
    rows = list(csv.reader(open(here / "data/game/units.csv")))
    head = rows[0]
    model = {r[0]: (r[head.index("model")] if "model" in head else r[7]) for r in rows[1:] if r}
    eyes = []
    for name in names:
        for n, man in enumerate(places(model.get(name, name) or name)[:int(option("men", "2"))], 1):
            x, y, z, turn = (man + [0.0] * 4)[:4]
            eyes.append(f"{name}:{n},{x},{y + 0.95},{z},{option('far', '7')},{turn * 57.3 + (25 if n % 2 else -30):.0f},14")
    Path(folder).mkdir(parents=True, exist_ok=True)
    game = option("game", str(here / "game"))
    done = subprocess.run(["xvfb-run", "-a", "-s", "-screen 0 800x800x24", "timeout", "-k", "5", os.environ.get("LIMIT", "900"), os.environ["GODOT"], "--path", game, "--audio-driver", "Dummy", "--fixed-fps", "30", "--rendering-method", "forward_plus",
                           "--windowed", "--resolution", "720x720", "--", f"--inspect={Path(folder).resolve()}", "--quality=High", f"--who={','.join(names)}", f"--eyes={';'.join(eyes)}", f"--moments={option('moments', '1')}"], capture_output=True, text=True)
    (Path(folder) / "log.txt").write_text(done.stdout + done.stderr)
    print(*[line for line in done.stdout.splitlines() if "inspect" in line][-3:], *[line for line in done.stderr.splitlines() if "ERROR" in line or "inspect" in line][:5], sep="\n")


def pairs(before, now, out, names):
    from PIL import Image
    size = int(option("size", "420"))
    sheet = Image.new("RGB", (size * len(names), size * 2 + 6), "white")
    for n, name in enumerate(names):
        for row, folder in enumerate((before, now)):
            sheet.paste(Image.open(Path(folder) / f"{name}.png").convert("RGB").resize((size, size), Image.LANCZOS), (n * size, row * (size + 6)))
    sheet.save(out, quality=90)


if not words:
    sys.exit(__doc__)
pairs(words[1], words[2], words[3], words[4].split(",")) if words[0] == "pairs" else take(words[0], words[1].split(","))
