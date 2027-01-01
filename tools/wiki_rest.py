"""The pages of the wiki that a person has written as a whole: wiki/words/TITLE.md, with a line <<name what|caption>> wherever a table or a picture comes out of the data of the game."""
import json
import re
import shutil

import wiki
from wiki import (ABILITIES, AIMS, COUNTRIES, IMAGES, OTHERS, PAGES, POWERS, ROOT, TABS, UNIONS, UNITS, UPGRADES, WEAPONS, WORDS, borrow, image, number, paged, picture, polish, problems, seconds, table, to)
from wiki_pages import KINDS, against_walls, army_link, damage_table, per_second, reach, tidy, traits, union_of, weapon_rules

PLAIN = ["First match", "The sea", "Tips", "Keys", "Questions", "Big weapons", "Giants", "Powers", "Special abilities", "Weapons", "Upgrades", "What beats what", "Coasts", "Wild land", "Places to capture", "Ways to play", "Missions", "Weather"]
COASTS = {"storm-coast": "wild-ghost-ship", "salt-coast": "wild-sand", "great-delta": "wild-great-delta", "fjords": "wild-rockfall", "coral": "wild-whirlwind", "estuary": "wild-forest-fire", "ember": "wild-volcano-2-wakes", "sunken": ""}
HAZARDS = {"wild-ghost-ship": "A ghost ship", "wild-sand": "A sandstorm", "wild-great-delta": "A whirlwind", "wild-rockfall": "A rockfall", "wild-whirlwind": "A whirlwind", "wild-forest-fire": "A forest fire", "wild-volcano-2-wakes": "The volcano wakes up"}
PLANS = {name: json.loads((ROOT / f"data/maps/{name}.json").read_text(encoding="utf8")) for name in COASTS}
TITLES = PLAIN + [p["title"] for p in PLANS.values()]


def rows(head, lines):
    left = ["| " + " | ".join(h.rstrip(">") for h in head) + " |", "| " + " | ".join("---:" if h.endswith(">") else "---" for h in head) + " |"]
    return "\n".join(left + ["| " + " | ".join(str(c) for c in line) + " |" for line in lines])


def shot(what, caption):
    """A picture of the documents."""
    source, target = ROOT / f"design/shots/{what}.jpg", IMAGES / f"shot-{what}.jpg"
    if source.exists() and (not target.exists() or target.read_bytes() != source.read_bytes()):
        shutil.copyfile(source, target)
    return picture(target.name, caption) + f"\n\n*{caption}*\n"


def menu(what, caption):
    borrow(f"menu/{what}.webp", f"{what}.webp")
    return picture(f"{what}.webp", caption) + f"\n\n*{caption}*\n"


def own(what, caption):
    return picture(f"{what}.webp", caption) + f"\n\n*{caption}*\n"


def makers():
    """Who carries which weapon."""
    out = {}
    for u in UNITS.values():
        if paged(u):
            for w in ("weapon", "weapon2"):
                if u[w]:
                    out.setdefault(u[w], []).append(u)
    return out


def weapons(what, _):
    lines, seen = [], set()
    for w, users in makers().items():
        gun = WEAPONS[w]
        if users[0]["tab"] != what or w in seen:
            continue
        seen.add(w)
        likes = [AIMS[k] for k in ("infantry", "light", "heavy", "hull", "air") if int(gun["prefer_" + k]) and k in per_second(gun) and per_second(gun)[k] >= 0.99 * max(v for n, v in per_second(gun).items() if n != "structure")] if int(gun["reload_ms"]) and int(gun["damage"]) else []
        hits = f"{gun['volley']} × {number(gun['damage'])}" if int(gun["volley"]) > 1 else number(gun["damage"])
        lines.append((f"**{gun['name']}**", ", ".join(to(u["name"]) for u in users), KINDS.get(gun["damage_type"], gun["damage_type"]), hits, f"{int(gun['reload_ms']) / 1000:g} s", reach(gun), ", ".join(likes) or "—", ". ".join(r[0].upper() + r[1:] for r in weapon_rules(gun)) or ""))
    return rows(["Weapon", "Used by", "Type", "Damage>", "Reload>", "Range>", "Best against", "Notes"], sorted(lines))


def matrix(_, __):
    kinds = ["infantry", "light", "heavy", "hull", "air", "structure"]
    lines = []
    for name, d in wiki.DAMAGE.items():
        gets = {k: against_walls(d) if k == "structure" else int(d[k]) for k in kinds}
        most = max(gets.values())
        lines.append((f"**{KINDS[name].capitalize()}**", *(f"**{gets[k]:.0f}%**" if gets[k] == most else f"{gets[k]:.0f}%" for k in kinds)))
    return rows(["", *(AIMS[k].capitalize() + ">" for k in kinds)], lines)


def best(what, _):
    """Who does most damage a second for the same money against one kind, for each union."""
    lines = []
    for union in UNIONS:
        found = []
        for u in UNITS.values():
            guns = [WEAPONS[u[w]] for w in ("weapon", "weapon2") if u[w]]
            guns = [g for g in guns if int(g["reload_ms"]) and int(g["damage"])]
            if not guns or not paged(u) or not u["made_by"] or union_of(u["army"]) != union or not int(u["cost"]) or {"oneway", "ammo"} & set(traits(u["traits"])) or u["role"] == "giant":
                continue
            does = sum(per_second(g).get(what, 0) for g in guns)
            if does:
                found.append((does * 1000 / int(u["cost"]), does, u))
        found.sort(key=lambda f: -f[0])
        for tab in ("infantry", "vehicles", "aircraft", "ships", "defences"):
            some = [f for f in found if f[2]["tab"] == tab][:3]
            if some:
                lines.append((f"**{UNIONS[union]}**", TABS[tab], ", ".join(f"{to(u['name'])} ({each:.0f})" for each, _, u in some)))
    return rows(["", "", "Damage per second for every 1,000 money"], lines)


def upgrades(what, _):
    return rows(["Upgrade", "Used by", "Cost>", "Bought in", "What it does"], [
        (f"**{u['name']}**", army_link(u["army"], to), number(u["cost"]), " or ".join(dict.fromkeys(to(UNITS[m]["name"]) for m in u["made_by"].split() if union_of(u["army"]) == UNITS[m]["army"])), u["text"])
        for u in UPGRADES.values() if (u["army"] in UNIONS) == (what == "union")])


def abilities(what, _):
    lines = []
    for a in ABILITIES.values():
        users = [u for u in UNITS.values() if u["ability"] == a["id"] and paged(u)]
        if users and a["use"] == what:
            wait = [] if what == "burst" else [f"takes {seconds(a['setup_ms'])}"] if int(a["setup_ms"]) else []
            lines.append((f"**{a['name']}**", ", ".join(to(u["name"]) for u in users), a["text"], f"every {seconds(int(a['rest_ms']) + (int(a['lasts_ms']) if int(a['lasts_ms']) >= 500 else 0))}" if what == "burst" else ", ".join(wait) or "at once", "yes" if a["auto"] == "1" else "no"))
    return rows(["Ability", "Who has it", "What it does", "Ready again" if what == "burst" else "Switching", "Automatic"], sorted(lines))


def strikes(_, __):
    lines = []
    for p in POWERS.values():
        u = UNITS[p["id"]]
        lines.append((f"**{to(u['name'])}**", to(COUNTRIES[p["country"]]) if p["country"] else "All", number(u["cost"]), seconds(p["warning_ms"]), "at once" if not int(p["lasts_ms"]) else seconds(p["lasts_ms"]),
                      {"place": "Click a spot", "places": "Click three spots", "line": "Draw a line", "way": "Draw a path", "steered": "Click a spot, then steer it with the mouse"}[p["aim"]]))
    return rows(["Weapon", "Used by", "Cost>", "Warning>", "Lasts>", "How you aim it"], lines)


def keys(what, _):
    """Out of game/Keys.cs, where the game itself has them."""
    text = (ROOT / "game/Keys.cs").read_text(encoding="utf8")
    parts = re.findall(r'\(N\("([^"]+)"\), Act\.(\w+)\)', text[text.index("Parts ="):text.index("_info = new()")])
    acts = [(m[1], m[2], m[3], m[4] or "") for m in re.finditer(r'\[Act\.(\w+)\] = new\(N\("([^"]+)"\), (.+?)(?:, N\("([^"]+)"\))?\),\n', text)]
    if len(acts) < 60:
        problems.append("tools/wiki_rest.py can no longer read game/Keys.cs")
    names = {"Slash": "/", "Apostrophe": "'", "Quoteleft": "`", "Comma": ",", "Period": ".", "Semicolon": ";", "Bracketleft": "[", "Bracketright": "]", "Equal": "=", "Minus": "-", "Backslash": "\\\\", "Kp4": "4 (number pad)", "Kp6": "6 (number pad)", "Kp8": "8 (number pad)", "Kp2": "2 (number pad)", "Kp5": "5 (number pad)", "KpEnter": "Enter (number pad)", "Pause": "Pause"}

    def read(combos):
        out = []
        for m in re.finditer(r"new\(Key\.(\w+)((?:, \w+: true)+)\)|Key\.(\w+)", combos):
            key = m[1] or m[3]
            held = "".join(f"{h} + " for h in re.findall(r"(\w+): true", m[2] or ""))
            out.append(f"**{held}{names.get(key, key)}**")
        return " or ".join(out)
    begins = [first for _, first in parts]
    now, lines = None, []
    for act, name, combos, note in acts:
        if act in begins:
            now = parts[begins.index(act)][0]
        if now == what:
            lines.append((read(combos) or "not set", name, note))
    if not lines:
        problems.append(f"no keys for the part {what}")
    return rows(["Key", "What it does", ""], lines) if any(note for _, _, note in lines) else rows(["Key", "What it does"], [line[:2] for line in lines])


def boons(_, __):
    """Points, size and times out of src/Rules/Boon.cs."""
    text = (ROOT / "src/Rules/Boon.cs").read_text(encoding="utf8")
    says = json.loads((WORDS / "powers.json").read_text(encoding="utf8"))
    lines = []
    for m in re.finditer(r"new\(BoonKind\.(\w+), (\d), (\d+), ([\d_]+), ([^,]+), ([^,]+), (\d+) \* Second\)", text):
        name, does, helps = says[m[1]]
        wide, lasts = int(m[4].replace("_", "")) // 1000, re.match(r"(\d+) \* Second", m[6])
        lines.append((f"**{name}**", ("first", "second")[int(m[2])], m[3], f"{wide} m" if wide else "the whole sea", f"{lasts[1]} s" if lasts else "—", f"{m[7]} s", does, helps))
    if len(lines) != 7:
        problems.append("tools/wiki_rest.py can no longer read src/Rules/Boon.cs")
    return rows(["Power", "Choice", "Points>", "Radius>", "Lasts>", "Recharge>", "What it does", "How to deal with it"], lines)


def water(text):
    """The words of the map cards, with the names that all other pages have."""
    text = re.sub(r"\bThe Flood\b", "High water", text)
    text = re.sub(r"\bthe Flood\b", "high water", text)
    text = re.sub(r"\b([Ii])n (low|high) water\b", lambda m: ("A" if m[1] == "I" else "a") + "t " + m[2] + " water", text)
    return re.sub(r"\b([Aa])t (Ebb|Flood)\b", lambda m: f"{m[1]}t {'low' if m[2] == 'Ebb' else 'high'} water", text)


def coasts(_, __):
    lines = []
    for name, plan in PLANS.items():
        wide, high = size(name)
        lines.append((f"[<img src=\"images/coast-{name}-low.webp\" width=\"220\" alt=\"{plan['title']} at low water\">]({plan['title'].replace(' ', '-')})", f"**{to(plan['title'])}**<br>{water(plan['about'])}", len(plan["starts"]), f"{wide:,} × {high:,} m", len(plan["forts"]), len(plan.get("bridges", [])) or "—"))
    return rows(["", "Coast", "Start positions>", "Size>", "Forts>", "Bridges>"], lines)


def size(name):
    """Of the map in m, from the card: a point is 2 m."""
    with open(ROOT / f"game/maps/{name}.card", "rb") as f:
        head = f.read(40)
    if head[12:16] == b"VP8L":
        bits = int.from_bytes(head[21:25], "little")
        wide, high = (bits & 0x3FFF) + 1, (bits >> 14 & 0x3FFF) + 1
    elif head[12:16] == b"VP8X":
        wide, high = int.from_bytes(head[24:27], "little") + 1, int.from_bytes(head[27:30], "little") + 1
    else:
        wide, high = int.from_bytes(head[26:28], "little") & 0x3FFF, int.from_bytes(head[28:30], "little") & 0x3FFF
    return wide * 2, high // 3 * 2


def coast(name, plan):
    text = polish((WORDS / f"coast-{name}.md").read_text(encoding="utf8").strip()) if (WORDS / f"coast-{name}.md").exists() else problems.append(f"wiki/words/coast-{name}.md is missing") or ""
    first, _, rest = text.partition("\n\n")
    title, (wide, high) = plan["title"], size(name)
    out = [to("Coasts") + f" › **{title}**", "", first, "", "| Low water | High water |", "| --- | --- |", f"| {picture(f'coast-{name}-low.webp', title + ' at low water')} | {picture(f'coast-{name}-high.webp', title + ' at high water')} |", "",
           "*Numbers mark the start positions and white squares the forts; the biggest square is the fortress. Orange dots are possible vents. Only some of them are used in any one match.*", "",
           f"**{wide:,} × {high:,} m, {len(plan['starts'])} start positions, {len(plan['forts'])} forts**" + (f", {len(plan['bridges'])} bridges" if len(plan.get("bridges", [])) > 1 else ", one bridge" if plan.get("bridges") else ""), "",
           rest, "", "## The land", "", rows(["", ""], [(f"**{water(a)}**", water(b)) for a, b in plan["lands"]]), "", "## Forts", "",
           ", ".join(f"**{f['name']}** (the fortress)" if f.get("great") else f["name"] for f in plan["forts"]) + f". For what holding one gives you, see {to('Places to capture')}.", ""]
    if COASTS[name]:
        out += [shot(COASTS[name], HAZARDS[COASTS[name]]), "", f"When it comes and what to do is explained under {to('Wild land')}.", ""]
    PAGES[title] = tidy(out)


def missions(what, _):
    lines = []
    says = json.loads((WORDS / "missions.json").read_text(encoding="utf8"))
    for path in sorted((ROOT / "data/missions").glob("*.json"), key=lambda p: json.loads(p.read_text(encoding="utf8"))["number"]):
        m = json.loads(path.read_text(encoding="utf8"))
        if m["campaign"] == what:
            if m["id"] not in says:
                problems.append(f"wiki/words/missions.json has nothing about {m['id']}")
            borrow(f"menu/mission-{m['id']}.webp", f"mission-{m['id']}.webp")
            image(f"mission-{m['id']}.webp")
            lines.append((f"<img src=\"images/mission-{m['id']}.webp\" width=\"260\" alt=\"{m['title']}\">", f"**{m['number']}. {m['title']}**<br>{to(m['map']) if m['map'] in OTHERS else m['map']}", says.get(m["id"], "")))
    return rows(["", "", ""], lines)


BLOCKS = {"shot": shot, "menu": menu, "own": own, "weapons": weapons, "matrix": matrix, "best": best, "upgrades": upgrades, "abilities": abilities, "strikes": strikes, "keys": keys, "boons": boons, "coasts": coasts, "missions": missions}


def page(title):
    path = WORDS / f"{title}.md"
    if not path.exists():
        problems.append(f"wiki/words/{title}.md is missing")
        return
    def block(m):
        name, _, what = m[1].partition(" ")
        what, _, caption = what.partition("|")
        if name not in BLOCKS:
            problems.append(f"wiki/words/{title}.md: there is no <<{name}>>")
            return ""
        return BLOCKS[name](what, caption)
    PAGES[title] = tidy(re.sub(r"^<<(.+)>>$", block, polish(path.read_text(encoding="utf8").strip()), flags=re.M).split("\n"))


def make():
    for title in PLAIN:
        page(title)
    for name, plan in PLANS.items():
        coast(name, plan)
