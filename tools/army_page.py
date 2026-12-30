"""Writes docs/armies.md: every unit and building as it is in the game, from the tables in data/game.

  python3 tools/army_page.py          # after every change to data/game
"""
import csv
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GAME = ROOT / "data/game"
ARMIES = {"nato": "NATO", "soviet": "Soviet Union"}
COUNTRIES = {"usa": "United States", "france": "France", "germany": "Germany", "pakistan": "Pakistan", "ukraine": "Ukraine", "russia": "Russia", "china": "China", "egypt": "Egypt", "north-korea": "North Korea", "iran": "Iran"}
HEAD = ["| | Price | Time | Health | Speed | Sees | Made by | Needs |", "| --- | --- | --- | --- | --- | --- | --- | --- |"]
TABS = [("infantry", "Infantry"), ("vehicles", "Vehicles"), ("aircraft", "Aircraft"), ("ships", "Ships"), ("structures", "Buildings"), ("defences", "Defences")]


def table(name):
    with open(GAME / f"{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


def words():
    out, block = {}, None
    for line in (GAME / "words.txt").read_text(encoding="utf8").splitlines():
        if line.startswith("["):
            block = out.setdefault(line.strip()[1:-1], {})
        elif block is not None and ": " in line:
            key, text = line.split(": ", 1)
            block[key] = text.strip()
    return out


def weapon_line(w, damage):
    against = {k: int(damage[w["damage_type"]][k]) for k in ("infantry", "light", "heavy", "hull", "air") if int(w["prefer_" + k])}
    shots = int(w["damage"]) * int(w["volley"])
    per_second = {k: shots * p / 100 / (int(w["reload_ms"]) / 1000) for k, p in against.items()}
    names = {"infantry": "infantry", "light": "light vehicles", "heavy": "tanks", "hull": "ships", "air": "aircraft"}
    text = f"{w['name']}: {w['damage']}{' x ' + w['volley'] if int(w['volley']) > 1 else ''} {w['damage_type']} every {int(w['reload_ms']) / 1000:g} s, {(w['least_m'] + ' to ') if int(w['least_m']) else ''}{w['range_m']} m"
    if int(w["blast_mm"]):
        text += f", {int(w['blast_mm']) / 1000:g} m blast"
    return text + ". Damage a second: " + ", ".join(f"{v:.0f} to {names[k]}" for k, v in per_second.items()) + "".join(f"; to buildings only {t[6:]}%" for t in w["traits"].split() if t.startswith("razes="))


def page():
    units, weapons, abilities, says = table("units"), {w["id"]: w for w in table("weapons")}, {a["id"]: a for a in table("abilities")}, words()
    damage = {d["type"]: d for d in table("damage")}
    named = {u["id"]: u["name"] for u in units}
    out = ["# The armies as they are in the game", "",
           "This page is written by `tools/army_page.py` from the tables in `data/game`, so it always says what the game does. Change the tables, not this page.",
           "Each unit has one job, one ability (F) and a clear counter, and the sea matters to every one of them.", ""]
    def row(u):
        speed = f"{int(u['speed_mm_s']) / 1000:g} m/s" if int(u["speed_mm_s"]) else "—"
        makers = " or ".join(named[m] for m in u["made_by"].split())
        needs = ", ".join(named[n] for n in u["needs"].split()) or "—"
        return f"| **{u['name']}** | {int(u['cost']):,} | {int(u['build_ms']) / 1000:g} s | {int(u['health']):,} {u['armour']} | {speed} | {u['sight_m']} m | {makers} | {needs} |"

    def about(u):
        say = says.get(u["id"], {})
        lines = [f"- **{u['name']}.** {say.get('job', '')}"]
        for w in (u["weapon"], u["weapon2"]):
            if w:
                lines.append(f"  - {weapon_line(weapons[w], damage)}.")
        if u["ability"]:
            a = abilities[u["ability"]]
            lines.append(f"  - F, {a['name']}: {a['text']}.")
        lines += [f"  - {name}: {say[key]}." for key, name in (("strong", "Strong against"), ("weak", "Weak against"), ("sea", "Sea")) if say.get(key)]
        return lines

    for army, title in ARMIES.items():
        own = [u for u in units if u["army"] == army]
        if not own:
            continue
        out += [f"## {title}", ""]
        for tab, heading in TABS:
            part = [u for u in own if u["tab"] == tab]
            if not part:
                continue
            out += [f"### {heading}", "", *HEAD]
            out += [row(u) for u in part] + [""] + [line for u in part for line in about(u)]
            out.append("")
    out += ["## Upgrades", "", "Bought once, and all units of that page of the build menu have it. How they work: [rules.md](rules.md#upgrades).", "", "| | Whose | Price | Time | What it does |", "| --- | --- | --- | --- | --- |"]
    out += [f"| **{u['name']}** | {(ARMIES | COUNTRIES)[u['army']]} | {int(u['cost']):,} | {int(u['build_ms']) // 1000} s | {u['text']} |" for u in table("upgrades")] + [""]
    # The weapons of mass destruction have a page of their own: docs/countries.md.
    out += ["## Only one country has it", "", "What a country has besides that of its union, or instead of it. Where a building is named, the one of its own union with the same task is meant.", ""]
    for army, title in COUNTRIES.items():
        part = [u for u in units if u["army"] == army and u["role"] != "national-weapon"]
        out += [f"### {title}", "", *HEAD, *[row(u) for u in part], "", *[line for u in part for line in about(u)], ""]
    return "\n".join(out).rstrip() + "\n"


if __name__ == "__main__":
    (ROOT / "docs/armies.md").write_text(page(), encoding="utf8")
    print("docs/armies.md")
