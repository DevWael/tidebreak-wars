"""Estimate when each faction can reach each tier.

A calculation, not a simulation: one building at a time, two extractors before
Tier 2 and a third after it, no losses, vents always held.
  python3 tools/pacing.py            # starting brine-fire from the reference
  python3 tools/pacing.py 10000      # try another starting amount
"""
import csv
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CHARTER = ("Tier 3 charter", 1500, 45)
SUPERWEAPON_CHARGE = 7 * 60
COMMAND, EXTRACTOR = 150, {"concord": 720, "ironward": 720, "meridian": 600}  # BF a minute

ORDERS = {
    "concord": ["Fusion Plant", "Garrison", "War Hangar", "Brine Extractor", "Brine Extractor",
                "Tanker", "Radar Uplink", "Brine Extractor", "Fusion Plant", "Research Spire",
                "Fusion Plant", "Halo Array"],
    "ironward": ["Furnace Plant", "Conscript Hall", "Foundry", "Hauler", "Extractor Bunker",
                 "Extractor Bunker", "Tech Works", "Extractor Bunker", CHARTER, "Furnace Plant",
                 "Quake Hammer"],
    "meridian": ["Tidal Generator", "Dojo Barge", "Shipwright", "Extractor Barge", "Extractor Barge",
                 "Research Pagoda", "Extractor Barge", CHARTER, "Tidal Generator", "Tidal Generator",
                 "Maelstrom Engine"],
}
TIER2 = {"Radar Uplink", "Tech Works", "Research Pagoda"}
TIER3 = {"Research Spire", CHARTER[0]}
SUPER = {"Halo Array", "Quake Hammer", "Maelstrom Engine"}


def number(text):
    return int(re.sub(r"[^\d]", "", text.split("BF")[0]) or 0)


def prices():
    table = {}
    for name in ("units", "structures"):
        with open(ROOT / f"data/{name}.csv", encoding="utf8") as f:
            for row in csv.DictReader(f):
                label = row.get("Unit") or row.get("Structure")
                table[label] = (number(row["Cost"]), number(row["Build"]))
    return table


def starting_bf():
    text = (ROOT / "docs/object-reference.md").read_text(encoding="utf8")
    return int(re.search(r"skirmish starts with ([\d,]+) BF", text).group(1).replace(",", ""))


def timeline(faction, start, army_share):
    table, bank, clock, income, marks = prices(), start, 0, COMMAND / 60, {}
    keep = 1 - army_share
    for item in ORDERS[faction]:
        name, cost, build = item if isinstance(item, tuple) else (item, *table[item])
        while bank < cost:
            bank += income * keep
            clock += 1
        bank -= cost
        bank += income * keep * build
        clock += build
        if "Extractor" in name:
            income += EXTRACTOR[faction] / 60
        if name in TIER2:
            marks["tier2"] = clock
        elif name in TIER3:
            marks["tier3"] = clock
        elif name in SUPER:
            marks["first_strike"] = clock + SUPERWEAPON_CHARGE
    return marks


def mmss(seconds):
    return f"{seconds // 60}:{seconds % 60:02d}"


if __name__ == "__main__":
    start = int(sys.argv[1]) if len(sys.argv) > 1 else starting_bf()
    print(f"Starting brine-fire: {start}")
    for share, label in ((0, "no army"), (0.5, "half of income on army")):
        print(f"\n{label}")
        for faction in ORDERS:
            marks = timeline(faction, start, share)
            print(f"  {faction:9}", "  ".join(f"{k} {mmss(v)}" for k, v in marks.items()))
