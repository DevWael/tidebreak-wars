"""Check that the reference, the data and the screens agree.

  python3 tools/check.py      # exits with 1 if anything is wrong
"""
import csv
import re
import sys
from pathlib import Path

import army_page
import pacing

ROOT = Path(__file__).resolve().parent.parent
SCREENS = ROOT / "design/screens"
PHASES = [("ebb", 90), ("rising", 60), ("flood", 90), ("falling", 60)]
problems = []


def check(ok, message):
    if not ok:
        problems.append(message)


def table(name):
    with open(ROOT / f"data/{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


def tide_at(clock):
    minutes, seconds = map(int, clock.split(":"))
    left = (minutes * 60 + seconds) % 300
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


# The game keeps its own numbers here on purpose, with the reason. Everything else must match the reference.
GAME_DIFFERS = {
    ("Halberd", "sight_m"): "docs/roadmap.md, decision 4",
    ("Skiff Lancer", "sight_m"): "docs/roadmap.md, decision 4",
    ("Lamplighter", "sight_m"): "docs/roadmap.md, decision 4",
    ("War Hangar", "needs"): "needs a Fusion Plant until there is a Garrison",
    ("Naval Yard", "needs"): "needs a Fusion Plant, so that power comes first",
    ("Sentinel Turret", "needs"): "needs a Fusion Plant until there is a Garrison",
    ("Harbour Command", "needs"): "a second one needs a War Hangar",
    ("Halberd", "needs"): "Tier 2, which the Radar Uplink opens",
    ("Lamplighter", "needs"): "Tier 2, which the Radar Uplink opens",
}


def amount(text):
    """The first number of a cell written for people: '1,100 BF' is 1100, '55 m (77 m locked down)' is 55, '32 x 2' is 64."""
    first, times = re.match(r"([\d.,]+)(?: x (\d+))?", text).groups()
    return float(first.replace(",", "")) * int(times or 1)


def game_checks(units, structures):
    """data/game is what the game loads. What it shares with the reference must be the same there; the rest is in docs/armies.md."""
    reference = {u["Unit"]: u for u in units} | {s["Structure"]: s for s in structures}
    weapons = {}
    for w in table("unit_weapons") + table("structure_weapons"):
        weapons.setdefault(w.get("Unit") or w["Structure"], w)
    guns, says = {w["id"]: w for w in table("game/weapons")}, army_page.words()
    unions = {"concord": "nato", "ironward": "soviet"}
    for row in table("game/units"):
        name, unit, weapon = row["name"], reference.get(row["name"]), weapons.get(row["name"])
        check(says.get(row["id"], {}).get("job"), f"game/words.txt: nobody says what {name} is for")
        check(row["tab"] in ("structures", "defences", "none") or all(says.get(row["id"], {}).get(k) for k in ("beware", "ebb", "flood")), f"game/words.txt: {name} needs beware, ebb and flood")
        if not unit:
            continue  # it is new since the reference was written
        want = {"cost": amount(unit["Cost"].removeprefix("Start; ")), "health": amount(unit["Health"]), "armour": unit["Armour"].lower(), "army": unions[unit["Faction"]]}
        if "Speed" in unit:
            want |= {"speed_mm_s": amount(unit["Speed"]) * 1000, "sight_m": amount(unit["Sight"]), "supply": amount(unit["Supply"]), "needs": "",
                     "made_by": unit["Built at"].lower().replace(" or ", ",").replace(" ", "-").replace(",", " ")}
        else:
            wide, deep = re.match(r"(\d+) x (\d+) m", unit["Footprint"]).groups()
            want |= {"width_m": float(wide), "depth_m": float(deep), "power": float(unit["Power"].replace("−", "-")), "stands_on": "water" if "on water" in unit["Footprint"] else "vent" if "a vent" in unit["Requires"] else "ground"}
        want["build_ms"] = amount(unit["Build"]) * 1000
        for column, value in want.items():
            value = value if isinstance(value, str) else f"{value:.0f}"
            check(row[column] == value or (name, column) in GAME_DIFFERS, f"game/units.csv: {name} has {column} {row[column]}, the reference says {value}")
        if weapon and row["weapon"]:
            gun = guns[row["weapon"]]
            want = {"damage_type": weapon["Type"].lower(), "reload_ms": amount(weapon["Reload"]) * 1000, "range_m": amount(weapon["Range"].split("–")[-1]), "hit_percent": amount(weapon["Hit chance"])}
            for column, value in want.items():
                value = value if isinstance(value, str) else f"{value:.0f}"
                check(gun[column] == value or (name, column) in GAME_DIFFERS, f"game/weapons.csv: {name} has {column} {gun[column]}, the reference says {value}")
            check(int(gun["damage"]) * int(gun["volley"]) == amount(weapon["Damage"]) or (name, "damage") in GAME_DIFFERS, f"game/weapons.csv: {name} does {gun['damage']} x {gun['volley']}, the reference says {weapon['Damage']}")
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


def pacing_checks():
    start = pacing.starting_bf()
    for faction in pacing.ORDERS:
        fast, normal = pacing.timeline(faction, start, 0), pacing.timeline(faction, start, 0.5)
        check(fast["tier2"] >= 135, f"{faction}: Tier 2 possible at {pacing.mmss(fast['tier2'])}, before 2:15")
        check(normal["tier2"] <= 390, f"{faction}: Tier 2 with an army at {pacing.mmss(normal['tier2'])}, after 6:30")
        check(fast["tier3"] >= 255, f"{faction}: Tier 3 possible at {pacing.mmss(fast['tier3'])}, before 4:15")
        check(normal["tier3"] <= 810, f"{faction}: Tier 3 with an army at {pacing.mmss(normal['tier3'])}, after 13:30")
        check(fast["first_strike"] >= 840, f"{faction}: superweapon at {pacing.mmss(fast['first_strike'])}, before 14:00")


if __name__ == "__main__":
    units, structures = data_checks()
    game_checks(units, structures)
    wreck_checks(units)
    screen_checks(units, structures)
    pacing_checks()
    for p in problems:
        print("PROBLEM", p)
    print(f"{len(problems)} problems")
    sys.exit(bool(problems))
