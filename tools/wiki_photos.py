#!/usr/bin/env python3
"""Takes the photos of the wiki from the game itself: every unit and building from near, and in battle.

  tools/wiki_photos.py [NAME ...] [--near | --battle] [--draft] [--jobs=2] [--missing]

NAME is an id of data/game/units.csv; without one all of them. They go to wiki/images/near-ID.webp and battle-ID.webp. --missing takes
only what is not there yet, --draft small ones into /tmp/wiki-draft. One start of the game takes several pictures. A scene that needs
its own places stands in tools/wiki_scenes.csv. It needs the same programs as tools/look.sh (. /opt/tidebreak/env.sh).
"""
import csv
import math
import os
import re
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

from wiki_draw import drawn, path_of, shape

ROOT = Path(__file__).resolve().parent.parent
HERE = ROOT / "tools"
OUT = ROOT / "wiki/images"
PARTNER = {"usa": "russia", "france": "china", "germany": "russia", "pakistan": "iran", "ukraine": "russia", "russia": "usa", "china": "france", "egypt": "germany", "north-korea": "usa", "iran": "pakistan"}
DAY = "--sun=30,62,fff0d8,3.2,2c5f92,cfe0e6"
# Places on the usual coast of the stage, x and z in m. The camera looks to the north-west, over the water.
FLATS, FIGHTS = [(250, 240), (262, 262), (290, 292), (277, 250)], [(272, 252), (322, 352)]
GRASS, SEA, SEA_FIGHTS = [(206, 336)], [(200, 250), (160, 232), (178, 282)], [(196, 246)]


def table(name):
    with open(ROOT / f"data/game/{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


UNITS = {u["id"]: u for u in table("units")}
WEAPONS = {w["id"]: w for w in table("weapons")}


def scenes():
    path = HERE / "wiki_scenes.csv"
    return {(r["id"], r["kind"]): r for r in csv.DictReader(open(path, encoding="utf8"))} if path.exists() else {}


def country(unit):
    return unit["army"] if unit["army"] in PARTNER else "russia" if unit["army"] == "soviet" else "usa"


def side(unit):
    """The colour it wears: NATO stands on the blue side and the Soviet Union on the red one."""
    return 1 if country(unit) in ("russia", "china", "egypt", "north-korea", "iran") else 0


def flies(unit):
    found = re.search(r"flies=(\d+)", unit["traits"])
    return int(found[1]) if found else 0


def size(unit):
    try:
        corners = shape(path_of(unit["model"]), drawn(unit["model"]))[0].reshape(-1, 3)
    except StopIteration:
        return 20, 20
    long, high = max(float(corners[:, 0].max() - corners[:, 0].min()), float(corners[:, 2].max() - corners[:, 2].min())), float(corners[:, 1].max())
    if unit["mover"] == "foot":
        return 6.5, 3.4
    if "figures=" in unit["traits"]:
        long *= 1.8
    return long, high


def sort(unit):
    return "sea" if unit["mover"] == "ship" or unit["armour"] == "hull" else "grass" if unit["mover"] == "fixed" else "flats"


def near(unit, place):
    """Units and view for one picture from near."""
    long, high = size(unit)
    x, z = place
    if unit["mover"] == "fixed":
        far, turn, steep, aim = max(long * 1.9, high * 2.2) + 8, 0.62, 13, high * 0.42
    elif unit["mover"] == "air":
        far, turn, steep, aim = long * 1.75 + 4, 1.0, 4, 0.4
    elif unit["mover"] == "foot":
        far, turn, steep, aim = 10.5, 0.95, 7, 1.5
    else:
        far, turn, steep, aim = max(long * 1.45, high * 2.4) + 3, 1.0, 8, high * 0.42
    face = 90 if unit["mover"] == "fixed" else 55
    if unit["mover"] == "ship":
        aim, far = high * 0.30, far * 0.92
    if unit["mover"] != "fixed":
        turn = -0.75 if unit["mover"] == "foot" else 0.62
        view = f"{0 if unit['mover'] == 'air' else 1},@NUMBER,0,{far:.1f},near-{unit['id']},{turn},{steep},40"
        return f"{unit['id']},{side(unit)},{x},{z},1,100,0,{face}", view, f"near-{unit['id']}:{aim:.1f}"
    return f"{unit['id']},{side(unit)},{x},{z},1,100,0,{face}", f"{0 if unit['mover'] == 'air' else 1},{x},{z},{far:.1f},near-{unit['id']},{turn},{steep},40", f"near-{unit['id']}:+{aim:.1f}"


def foes(unit):
    """Whom it is shown against: what its weapon is best at."""
    west = country(unit) in ("usa", "france", "germany", "pakistan", "ukraine")
    guns = [WEAPONS[unit[w]] for w in ("weapon", "weapon2") if unit[w]]
    like = {k: max((int(g["prefer_" + k]) for g in guns), default=0) for k in ("infantry", "light", "heavy", "hull", "air")}
    if unit["mover"] == "ship" or (guns and like["hull"] and not like["heavy"] and not like["infantry"]):
        return ["pike", "splinter"] if west else ["lamplighter", "coxswain"]
    if like["air"] and like["air"] >= max(like["heavy"], like["light"], like["infantry"]):
        return ["boar", "hornets"] if west else ["hammerhead", "shrike"]
    if like["infantry"] > max(like["heavy"], like["light"]):
        return ["conscripts", "grenadiers", "mule"] if west else ["riflemen", "missile-team", "skiff-lancer"]
    return ["bulwark", "mule", "bulwark"] if west else ["halberd", "skiff-lancer", "halberd"]


def battle(unit, place):
    long, high = size(unit)
    x, z = place
    reach = max([int(WEAPONS[unit[w]]["range_m"]) for w in ("weapon", "weapon2") if unit[w]] or [30])
    least = max([int(WEAPONS[unit[w]]["least_m"]) for w in ("weapon",) if unit[w]] or [0])
    me = side(unit)
    gap = min(max(24, least + 8, long * 1.6), reach * 0.8, 34) if unit["weapon"] else 30
    mate = "" if "single" in unit["traits"] or unit["mover"] == "fixed" else f"{unit['id']},{me},{x - 5 - long * .5:.0f},{z + 7 + long * .7:.0f},1,100,0,20;"
    if not unit["weapon"]:
        mate += f"{'halberd' if country(unit) in ('usa', 'france', 'germany', 'pakistan', 'ukraine') else 'bulwark'},{me},{x + 4},{z - 12},1,100,0,20;"
    if unit["mover"] == "fixed":  # attackers come over the meadow at its right
        gap = long * 0.5 + (14 if unit["weapon"] else 20)
        view = near(unit, place)[1].split(",")
        view[0], view[1], view[3], view[4] = "3", f"{x + long * .3:.0f}", f"{float(view[3]) * 1.12 + 6:.1f}", f"battle-{unit['id']}"
        others = ";".join(f"{foe},{1 - me},{x + gap + n * 5:.0f},{z + 13 - n * 11},1,100,0,190" for n, foe in enumerate(foes(unit)))
        return f"{unit['id']},{me},{x},{z},1,{100 if unit['weapon'] else 62},0,90;{others}", ",".join(view), f"battle-{unit['id']}:+{high * .35:.1f}"
    way = math.radians(18)
    others = []
    for n, foe in enumerate(foes(unit)):
        off = (n - (len(foes(unit)) - 1) / 2) * 13
        others.append(f"{foe},{1 - me},{x + gap * math.cos(way) - off * math.sin(way):.0f},{z + gap * math.sin(way) + off * math.cos(way):.0f},1,100,0,198")
    far = 12 if unit["mover"] == "foot" else long * 1.35 + 8
    aim = f"{0 if unit['mover'] == 'air' else high * 0.4 + 0.4:.1f}"
    # Over its shoulder, to the enemy.
    return f"{unit['id']},{me},{x},{z},1,100,1,18;{mate}" + ";".join(others), f"{1.2 if unit['mover'] == 'air' else 3},@NUMBER,0,{far:.1f},battle-{unit['id']},{2.35},{12 if unit['mover'] != 'air' else 6},50", f"battle-{unit['id']}:{aim}"


def shoot(work, options):
    number, (kind, land, name, some) = work
    draft = "--draft" in options
    own = scenes()
    places = {"near": {"flats": FLATS, "grass": GRASS, "sea": SEA}, "battle": {"flats": FIGHTS, "grass": GRASS, "sea": SEA_FIGHTS}}[kind][land]
    units, views, aims, more = [], [], [], []
    count = 0
    for unit, place in zip(some, places):
        mine = own.get((unit["id"], kind))
        if mine:
            units.append(mine["units"]), views.append(mine["view"].replace("NAME", f"{kind}-{unit['id']}")), aims.append(f"{kind}-{unit['id']}:{mine['aim']}")
            more += mine["more"].split()
        else:
            for part, to in zip((near if kind == "near" else battle)(unit, place), (units, views, aims)):
                to.append(part)
        views[-1] = views[-1].replace("@NUMBER", f"@{count}")
        count += sum(int(u.split(",")[4]) if u.count(",") > 3 else 1 for u in units[-1].split(";") if u)
    folder = Path(tempfile.mkdtemp(prefix="wiki-"))
    level = 3 if land == "sea" else 0
    command = [str(HERE / "stage.sh"), str(folder), ";".join(units), ";".join(views), "640x360" if draft else "1600x900", f"--aims={';'.join(aims)}",
               "--calm" if kind == "near" else "--stand", "--countries=" + ",".join((name, PARTNER[name])[::-1 if side(some[0]) else 1]), "--quality=" + ("Medium" if draft else "High"), DAY, f"--level={level}", f"--tide={285 if land == 'sea' else 40}", *more]
    env = {**os.environ, "ROUGH": "", "LIMIT": "400"}
    with open(folder / "log.txt", "w") as log:
        subprocess.run(command, env=env, stdout=log, stderr=log)
    out = Path("/tmp/wiki-draft") if draft else OUT
    out.mkdir(parents=True, exist_ok=True)
    said = []
    for unit in some:
        shot = folder / f"{kind}-{unit['id']}.png"
        if shot.exists():
            picture = Image.open(shot).convert("RGB")
            if not draft:
                picture = picture.resize((1280, 720), Image.LANCZOS)
            picture.save(out / f"{kind}-{unit['id']}.webp", quality=80, method=6)
            said.append(f"{kind}-{unit['id']}")
        else:
            said.append(f"MISSING {kind}-{unit['id']}, see {folder}/log.txt")
    return ", ".join(said)


def main():
    options = [a for a in sys.argv[1:] if a.startswith("--")]
    names = [a for a in sys.argv[1:] if not a.startswith("--")]
    kinds = [k for k in ("near", "battle") if f"--{k}" in options] or ["near", "battle"]
    jobs = int(next((a[7:] for a in options if a.startswith("--jobs=")), 3))
    own, groups = scenes(), {}
    for unit in UNITS.values():
        if names and unit["id"] not in names:
            continue
        for kind in kinds:
            if "--missing" in options and (OUT / f"{kind}-{unit['id']}.webp").exists():
                continue
            key = (kind, sort(unit), country(unit)) + ((unit["id"],) if (unit["id"], kind) in own else ())
            groups.setdefault(key, []).append(unit)
    room = {("near", "flats"): 4, ("near", "grass"): 1, ("near", "sea"): 3, ("battle", "flats"): 2, ("battle", "grass"): 1, ("battle", "sea"): 1}
    work = [(*key[:3], some[n:n + room[key[:2]]]) for key, some in groups.items() for n in range(0, len(some), room[key[:2]])]
    with ThreadPoolExecutor(jobs) as pool:
        for text in pool.map(lambda w: shoot(w, options), enumerate(work)):
            print(text, flush=True)


if __name__ == "__main__":
    main()
