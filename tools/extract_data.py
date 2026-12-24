"""Rebuild data/*.csv from the tables in docs/object-reference.md.

Run after every change to the reference:  python3 tools/extract_data.py
"""
import csv
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FACTIONS = {"Concord": "concord", "Ironward": "ironward", "Meridian": "meridian"}

# (header row of the table) -> output file
TABLES = {
    "Unit|Tier|Cost": "units",
    "Structure|Tier|Cost": "structures",
    "Unit|Weapon|Type": "unit_weapons",
    "Structure|Weapon|Type": "structure_weapons",
    "Weapon|On|Type": "weapon_specs",
    "Weapon|Hits|Aim": "weapon_behaviour",
    "Weapon|Source|Type": "special_weapons",
    "Damage type|Infantry": "damage_types",
    "Card|Tier|Charge": "doctrine_cards",
    "Superweapon|Faction|Charge": "superweapons",
    "Faction|Country": "countries",
    "Phase|Length": "tide_phases",
    "Object|Type|Health": "neutral_objects",
    "Tile|Height band": "terrain_tiles",
    "Setting|Easy": "difficulty",
}
# These tables repeat once per faction, so each row gets a faction column.
PER_FACTION = {"units", "structures", "unit_weapons", "structure_weapons",
               "weapon_specs", "weapon_behaviour", "doctrine_cards"}


def cells(line):
    parts = re.split(r"(?<!\\)\|", line.strip().strip("|"))
    return [re.sub(r"[*`\\]", "", p).strip() for p in parts]


def main():
    lines = (ROOT / "docs/object-reference.md").read_text(encoding="utf8").splitlines()
    out, faction, i = {}, "", 0
    while i < len(lines):
        line = lines[i]
        if not line.startswith("|"):
            for name, key in FACTIONS.items():
                if re.match(rf"^[#*]*\s*{name}\b.*(units|structures|weapons|cards)", line):
                    faction = key
            i += 1
            continue
        head = cells(line)
        rows = []
        i += 2  # skip the header and the |---| line
        while i < len(lines) and lines[i].startswith("|"):
            rows.append(cells(lines[i]))
            i += 1
        for prefix, name in TABLES.items():
            if "|".join(head).startswith(prefix):
                if name in PER_FACTION:
                    head = ["Faction"] + head
                    rows = [[faction] + r for r in rows]
                out.setdefault(name, [head])
                out[name] += rows
                break
    (ROOT / "data").mkdir(exist_ok=True)
    for name in TABLES.values():
        with open(ROOT / f"data/{name}.csv", "w", newline="", encoding="utf8") as f:
            csv.writer(f, lineterminator="\n").writerows(out[name])
        print(f"{name}.csv: {len(out[name]) - 1} rows")


if __name__ == "__main__":
    main()
