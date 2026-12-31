#!/usr/bin/env python3
"""Does one know the units apart in a crowd? docs/apart.md. Three steps, and a judge who has seen nothing else in between.

    python3 tools/apart.py plan FOLDER [--seed=N] [--calm: before the first shot, vehicles only]         the battles: FOLDER/MAP.json, for game/KnownApart.cs
    python3 tools/apart.py sheets FOLDER                  marks 20 units in each picture, all kinds equally often: FOLDER/sheets/*.png, and the menu pictures; FOLDER/truth.json is not for the judge
    python3 tools/apart.py count FOLDER ANSWERS.json      the share that is right, by kind and picture, and which pairs are mixed up"""
import collections
import csv
import json
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
UNITS = {u["id"]: u for u in csv.DictReader(open(ROOT / "data/game/units.csv"))}
VEHICLES = [i for i, u in UNITS.items() if u["mover"] in ("land", "hover") and u["role"] not in ("giant", "isle") and not i.endswith("-grounded")]
MEN = ["riflemen", "missile-team", "engineers", "conscripts", "grenadiers", "sappers", "longshot", "volt-trooper", "stoker", "shield-bearer", "wind-rider", "clay-guard"]
FLYERS = ["gull", "kestrel", "nightjar", "hush", "comet", "zeppelin", "hornets", "hammerhead", "boar", "storm-glider", "stork", "blizzard"]
# map, name, units of both sides, night, weather
BATTLES = [("Storm Coast", "day-20", 20, False, None), ("Storm Coast", "day-40", 40, False, None), ("Storm Coast", "day-80", 80, False, None), ("Storm Coast", "night-40", 40, True, None),
           ("White Sea", "snow-40", 40, False, "Snow"), ("Storm Coast", "storm-40", 40, False, "Rain")]
# Before the first shot nothing lies over anything: only the look counts.
CALM = [("Storm Coast", "calm-1", 40, False, None), ("Storm Coast", "calm-2", 40, False, None), ("White Sea", "calm-snow", 40, False, "Snow"), ("Storm Coast", "calm-night", 40, True, None)]
option = lambda name, normal: next((a.split("=", 1)[1] for a in sys.argv if a.startswith(f"--{name}=")), normal)
font = lambda size: ImageFont.load_default(size)


def plan(folder):
    luck, plans = random.Random(int(option("seed", "1"))), collections.defaultdict(list)
    decks = {}

    def draw(deck):    # each kind once before any comes again
        if not decks.get(id(deck)):
            decks[id(deck)] = luck.sample(deck, len(deck))
        return decks[id(deck)].pop()
    for number, (place, name, count, night, weather) in enumerate(CALM if "--calm" in sys.argv else BATTLES):
        men, flyers = (0, 0) if "--calm" in sys.argv else (round(count * 0.15), round(count * 0.10))
        all_ = [draw(VEHICLES) for _ in range(count - men - flyers)] + [draw(MEN) for _ in range(men)] + [draw(FLYERS) for _ in range(flyers)]
        # Every kind can fight on either side, so nobody guesses the side from the kind.
        luck.shuffle(all_)
        plans[place].append(dict(name=name, one=all_[::2], two=all_[1::2], night=night, weather=weather, seed=luck.randrange(9999), zooms=[205] if "--calm" in sys.argv else [205, 130], calm="--calm" in sys.argv))
    for place, battles in plans.items():
        (folder / f"{place}.json").write_text(json.dumps(battles, indent=1))
    print(*[f"{p}: {len(b)} battles" for p, b in plans.items()], sep="\n")


def sheets(folder):
    out, truth, used = folder / "sheets", {}, collections.Counter()
    out.mkdir(exist_ok=True)
    luck = random.Random(7)
    for file in sorted(folder.glob("*-205.json")) + sorted(folder.glob("*-130.json")):
        picture = Image.open(file.with_suffix(".png")).convert("RGB")
        seen = [u for u in json.loads(file.read_text()) if u["Left"] > 26 and u["Top"] > 34 and u["Right"] < picture.width - 26 and u["Bottom"] < picture.height - 10 and u["Kind"] in VEHICLES + MEN + FLYERS]
        luck.shuffle(seen)
        chosen = []
        for pool, most in ((VEHICLES, 36 if file.stem.startswith("calm") else 15), (MEN, 3), (FLYERS, 2)):
            mine = sorted((u for u in seen if u["Kind"] in pool), key=lambda u: used[u["Kind"], file.stem[-3:]])
            mine = [u for n, u in enumerate(mine) if u["Kind"] not in [v["Kind"] for v in mine[:n]]] + [u for n, u in enumerate(mine) if u["Kind"] in [v["Kind"] for v in mine[:n]]]
            chosen += mine[:most]
        chosen.sort(key=lambda u: (u["Y"] // 180, u["X"]))
        scale = 2
        big = picture.resize((picture.width * scale, picture.height * scale), Image.LANCZOS)
        pen = ImageDraw.Draw(big)
        for n, u in enumerate(chosen, 1):    # corners around it and a number outside: nothing lies over it
            used[u["Kind"], file.stem[-3:]] += 1
            truth[f"{file.stem}/{n}"] = dict(kind=u["Kind"], side="blue" if u["Player"] == 0 else "red")
            a, b, c, d = (v * scale + k for v, k in zip((u["Left"], u["Top"], u["Right"], u["Bottom"]), (-8, -8, 8, 8)))
            for x, y, sx, sy in ((a, b, 1, 1), (c, b, -1, 1), (a, d, 1, -1), (c, d, -1, -1)):
                for colour, wide in (("black", 5), ("white", 2)):
                    pen.line([(x + sx * 14, y), (x, y), (x, y + sy * 14)], fill=colour, width=wide)
            pen.text((a, b - 28), str(n), fill="white", stroke_fill="black", stroke_width=3, font=font(26))
        # Cut to the armies, in parts that a judge sees without anything made smaller.
        x0, y0 = (max(0, int(min(u[k] for u in chosen) * scale - 110)) for k in ("Left", "Top"))
        x1, y1 = (min(most, int(max(u[k] for u in chosen) * scale + 110)) for k, most in (("Right", big.width), ("Bottom", big.height)))
        across, down = -(-(x1 - x0) // 1500), -(-(y1 - y0) // 1100)
        w, h = (x1 - x0) // across, (y1 - y0) // down
        for k in range(across * down):
            x, y = x0 + k % across * w, y0 + k // across * h
            big.crop((max(x0, x - 60), max(y0, y - 60), min(x1, x + w + 60), min(y1, y + h + 60))).save(out / f"{file.stem}-{'abcdefghi'[k]}.jpg", quality=93)
    (folder / "truth.json").write_text(json.dumps(truth, indent=1))
    for name, kinds in (("vehicles", VEHICLES), ("men-and-flyers", MEN + FLYERS)):
        across, wide, high = 6, 330, 165
        page = Image.new("RGB", (across * wide, -(-len(kinds) // across) * (high + 26)), (18, 22, 26))
        pen = ImageDraw.Draw(page)
        for n, kind in enumerate(kinds):
            x, y = n % across * wide, n // across * (high + 26)
            card = ROOT / f"game/assets/portraits/{UNITS[kind]['model'] or kind}.webp"
            card = card if card.exists() else ROOT / f"game/assets/portraits/{kind}.webp"
            page.paste(Image.open(card).convert("RGB").resize((wide - 6, high)), (x, y))
            pen.text((x + 6, y + high + 1), kind, fill="white", font=font(19))
        page.save(out / f"menu-{name}.jpg", quality=90)
    print(len(truth), "marked;", "times each kind:", collections.Counter(v["kind"] for v in truth.values()).most_common())


def count(folder, answers):
    truth, said = json.loads((folder / "truth.json").read_text()), json.loads(Path(answers).read_text())
    group = lambda kind: "vehicles" if kind in VEHICLES else "men" if kind in MEN else "flyers"
    tables = collections.defaultdict(lambda: [0, 0, 0])
    pairs, wrong_side = collections.Counter(), collections.Counter()
    for key, true in truth.items():
        mine = said.get(key) or {}
        kind, side, (scene, zoom) = mine.get("kind") == true["kind"], mine.get("side") == true["side"], key.split("/")[0].rsplit("-", 1)
        for table in (f"all {group(true['kind'])} {zoom}", f"scene {scene} {zoom}", f"kind {true['kind']} {zoom}", f"side {true['side']} {group(true['kind'])} {zoom}"):
            row = tables[table]
            row[0] += 1; row[1] += kind; row[2] += side
        if not kind:
            pairs[true["kind"], mine.get("kind", "?")] += 1
        if not side:
            wrong_side[true["kind"], true["side"], key] += 1
    for table, (n, kind, side) in sorted(tables.items()):
        print(f"{table:40} {n:4}  kind {100 * kind / n:4.0f} %  side {100 * side / n:4.0f} %")
    print("\ntaken for:", *[f"{a} -> {b} {n}" for (a, b), n in pairs.most_common()], sep="\n  ")
    print("\nwrong side:", *[" ".join(k) for k in wrong_side], sep="\n  ")


if __name__ == "__main__":
    what, folder = sys.argv[1], Path(sys.argv[2])
    folder.mkdir(parents=True, exist_ok=True)
    plan(folder) if what == "plan" else sheets(folder) if what == "sheets" else count(folder, sys.argv[3])
