"""The pages of the wiki: see wiki.py, which calls make()."""
import re

import wiki
from wiki import (ABILITIES, AIMS, COUNTRIES, DAMAGE, EFFECTS, OTHERS, PAGES, POWERS, SAYS, SECTIONS, TABS, UNIONS, UNITS, UPGRADES, WEAPONS, borrow, html, number, paged, picture, portrait, seconds, speed,
                  table, to, words)

KINDS = {"bullet": "bullets", "ap": "armour-piercing", "he": "explosive", "fire": "fire", "energy": "energy"}
ARMOUR = {"infantry": "soldier", "light": "light", "heavy": "heavy", "hull": "ship", "air": "aircraft"}
MOVES = {"foot": "on foot", "land": "on land", "hover": "on land and water", "ship": "on water", "air": "in the air", "fixed": ""}
GROUNDS = {"vent": "on a vent", "water": "in the water at the shore", "deep": "in deep water"}


def union_of(army):
    return next((c["union"] for c in table("countries") if c["id"] == army), army)


def army_title(army):
    return UNIONS.get(army) or COUNTRIES.get(army)


def army_link(army, link=html):
    if army == "all":
        return "All countries"
    if army == "none":
        return "Nobody"
    return link(army_title(army))


def traits(text):
    out = {}
    for word in text.split():
        name, _, value = word.partition("=")
        out[name] = value
    return out


def small_rules(unit):
    """The small rules of a unit in plain words, from its traits."""
    has, out = traits(unit["traits"]), []
    def say(name, text):
        if name in has:
            value = has[name]
            out.append(text(value) if callable(text) else text)
    tenth = lambda v: f"{int(v) / 10:g} s"
    condition = lambda v: EFFECTS[v.split(":")[0]]["text"]
    say("figures", lambda v: f"One squad is {v}" + (" aircraft" if unit["mover"] == "air" else " figures" if unit["tab"] != "infantry" else " soldiers"))
    say("crushes", "Drives over enemy soldiers")
    say("stout", "No tank can drive over them")
    say("repairs", "Repairs buildings, vehicles and ships, and takes enemy buildings")
    say("flies", lambda v: f"Flies {v} m above the ground")
    if "jet" in has:
        out.append("A jet: it needs no field and circles over a place" if "circles" in has else "A jet: it needs a free place on an airfield")
    say("ammo", lambda v: f"Attacks {v} times, then flies home" if v != "1" else "Attacks once, then flies home")
    say("rearm", lambda v: f"Needs {v} s to load again at home")
    say("pads", lambda v: f"Places for {v} jets")
    say("lasts", lambda v: f"Works for {v} s")
    say("dives", lambda v: f"Under water it is found only from {v} m, or by sonar")
    say("sonar", lambda v: f"Finds submarines up to {v} m away")
    say("quiet", lambda v: f"Sonar hears it only from {v}% of the usual distance")
    say("hacks", lambda v: f"Stops enemy buildings up to {v} m away")
    say("robs", lambda v: f"Needs {tenth(v)} at the door of an enemy building")
    say("comesback", "Lives on after a theft")
    say("sinks", lambda v: f"In deep water found only from {v} m, or by sonar")
    say("fins", lambda v: f"Swims at {int(v) / 100:g} times the speed of other soldiers")
    say("jams", lambda v: f"Disturbs drones and missiles within {v} m")
    say("dome", lambda v: f"A dome {v} m to each side stops shells, rockets, missiles and bombs")
    say("store", lambda v: f"The dome holds {int(v):,} damage")
    say("refill", lambda v: f"It fills by {v} a second: an empty dome needs {round(int(has['store']) / int(v))} s to come back")
    say("aura", lambda v: f"Within {v.split(':')[1]} m, enemies: {condition(v)[0].lower()}{condition(v)[1:]}" if v.split(":")[0] != "lit" else f"Lights up enemies within {v.split(':')[1]} m: {condition(v)[0].lower()}{condition(v)[1:]}")
    say("returns", lambda v: f"Gives {v}% of a hit back to whoever shot from within {has['returns_m']} m")
    say("mends", lambda v: f"Repairs itself when nobody hits it")
    say("buried", lambda v: f"Takes only {v}% of a hit while it is " + ("closed" if unit["speed_mm_s"] != "0" else "down"))
    say("stealth", lambda v: f"Hidden: enemies see it only from {v} m, or when it shoots")
    say("tunnel", "Soldiers who go in come out at another one of yours")
    say("leaps", lambda v: f"Jumps {v} m where the way round is long")
    say("climbs", lambda v: f"Climbs cliffs, up to {v} m in one go")
    say("digs", lambda v: f"Digs a tunnel of up to {v} m")
    say("skates", "Walks over water")
    say("rides", "Shoots while it drives past")
    say("still", lambda v: f"Whoever stands still is seen only from {v} m")
    say("ambush", lambda v: f"The first shot out of hiding does {v}% more")
    say("charms", lambda v: f"Takes over one enemy crew within {v} m")
    say("calls", lambda v: f"Takes over one enemy drone within {v} m")
    say("loyal", "Nobody can take it over")
    say("low", "Hills and cliffs hide it like a tank")
    say("pops", "Hides behind a cliff, comes up, shoots and goes down again")
    say("dodges", lambda v: f"{v} of 100 shots miss it")
    say("photo", lambda v: f"Shows the ground {v} m around its way for 12 s")
    say("glides", lambda v: f"On the way to a target nobody hears it from further than {v} m. Scouts and radar do")
    say("overwater", lambda v: f"Fires {int(v) - 100}% more over water")
    say("brood", lambda v: f"Carries {v.split(':')[1]} small {UNITS[v.split(':')[0]]['name']}s")
    say("launches", lambda v: f"Sends them at enemies within {v} m")
    say("lifts", "Lifts one light vehicle")
    say("grounded", "Can land anywhere. On the ground tanks hit it too")
    say("serves", lambda v: f"On the ground it repairs friends within {v} m")
    say("uncrewed", "A robot: whatever disturbs drones works on it")
    say("screen", lambda v: f"Friends within {v} m behind the shields take {has['screens']}% less from the front")
    say("cheers", lambda v: f"Friends within {v.split(':')[1]} m: {condition(v)[0].lower()}{condition(v)[1:]}")
    say("joins", lambda v: f"Each other one within {v} m takes {has['joint']}% off a direct shot, three at most")
    say("paves", "Shallow water freezes around it, and others can drive there")
    say("mirrors", lambda v: f"Gives {v}% of a beam or lightning back")
    say("swims", lambda v: f"Swims at {v}% of its speed")
    say("stilts", "Walks through the sea")
    say("single", "One at a time")
    say("tends", lambda v: f"Repairs friends within {v} m")
    say("raises", lambda v: f"Can put up a {UNITS[v]['name']}")
    say("holds", lambda v: f"Carries {int(v):,} gold")
    say("carries", "Carries tanks over the water")
    say("foils", "At full speed torpedoes, harpoons and snares pass below it")
    say("settles", lambda v: f"Where the water leaves it, it stands and takes {100 - int(v)}% less" if v != "100" else "Where the water leaves it, it stands on the ground and waits")
    say("settled_reload", lambda v: f"There it loads in {v}% of the time")
    say("seats", lambda v: f"{v} places for others")
    say("plugs", lambda v: f"Gives {unit['power']} power when it lies within {v} m of your base")
    say("breaks", lambda v: f"Breaks into {v.split(':')[1]} smaller ships that fight on")
    say("boats", lambda v: f"Makes up to {v.split(':')[1]} small boats, one in {has['boat_s']} s")
    say("oneway", "Flies into its target and is gone")
    say("shield", lambda v: f"Shoots down one missile every {v} s")
    say("guards", lambda v: f"Stops missiles and rockets within {v} m")
    if unit["weapon"] and "dives" not in has and (unit["mover"] == "ship" or unit["stands_on"] in ("water", "deep")) and unit["id"] not in POWERS:
        out.append("At high water its weapons reach 25% further")
    if int(unit["build_range_m"] or 0):
        out.append(f"You can build within {unit['build_range_m']} m of it")
    return [line for line in out if line]


def weapon_rules(w):
    has, out = traits(w["traits"]), []
    if "jumps" in has:
        out.append(f"jumps on to {has['jumps']} more, each within {has['over']} m")
    if "splits" in has:
        out.append(f"splits and hits up to {has['splits']} more beside the target")
    if "heats" in has:
        out.append(f"each shot at the same target does {has['heats']}% more, up to {int(has['hottest']) / 100:g} times")
    if "flushes" in has:
        out.append("woods, houses and digging in do not help against it")
    if "razes" in has:
        out.append(f"only {has['razes']}% damage to buildings")
    if w["effect"]:
        for one in w["effect"].split():
            name = one.split(":")[0]
            if name in EFFECTS:
                out.append(f"the target: {EFFECTS[name]['text'][0].lower()}{EFFECTS[name]['text'][1:]}")
    return out


def reach(w):
    return (f"{w['least_m']} to " if int(w["least_m"]) else "") + f"{w['range_m']} m"


def per_second(w):
    """Damage a second against each kind it can hit."""
    shots = int(w["damage"]) * int(w["volley"]) / (int(w["reload_ms"]) / 1000)
    out = {k: shots * int(DAMAGE[w["damage_type"]][k]) / 100 for k in ("infantry", "light", "heavy", "hull", "air") if int(w["prefer_" + k])}
    if any(k != "air" for k in out):
        raze = traits(w["traits"]).get("razes")
        out["structure"] = shots * int(DAMAGE[w["damage_type"]]["structure"]) / 100 * (int(raze) / 100 if raze else 1)
    return out


def damage_table(guns):
    """What its weapons do in a second, one row for each."""
    guns = [w for w in guns if int(w["reload_ms"]) and int(w["damage"])]
    if not guns:
        return ""
    kinds = [k for k in AIMS if any(k in per_second(w) for w in guns)]
    lines = ["| Damage a second | " + " | ".join(AIMS[k].capitalize() for k in kinds) + " |", "| --- |" + " ---: |" * len(kinds)]
    for w in guns:
        does = per_second(w)
        most = max(does.values())
        lines.append(f"| {w['name']} | " + " | ".join("—" if k not in does else f"**{does[k]:.0f}**" if does[k] == most else f"{does[k]:.0f}" for k in kinds) + " |")
    return "\n".join(lines)


def box(title, image, rows):
    """The box at the right side of a page."""
    lines = ['<table align="right" width="330">', f'<tr><th colspan="2">{title}</th></tr>', f'<tr><td colspan="2"><img src="{image}" width="310" alt="{title}"></td></tr>']
    lines += [f"<tr><td><b>{name}</b></td><td>{value}</td></tr>" for name, value in rows if value]
    return "\n".join(lines + ["</table>"])


def counterpart(unit, name):
    """A Soviet country has the building of its own union for the same task, where the tables name that of NATO."""
    one = UNITS[name]
    if union_of(unit["army"]) == "soviet" and one["army"] == "nato":
        return next((u for u in UNITS.values() if u["army"] == "soviet" and u["role"] == one["role"]), one)
    return one


def unit_box(unit):
    guns = [WEAPONS[unit[w]] for w in ("weapon", "weapon2") if unit[w]]
    makers = list(dict.fromkeys(html(counterpart(unit, m)["name"]) for m in unit["made_by"].split()))
    income = int(unit["income"] or 0)
    power = int(unit["power"] or 0)
    capture = not makers and unit["army"] == "none"
    rows = [("Army", army_link(unit["army"])),
            ("Price", None if capture or unit["mover"] == "fixed" and "lasts" in traits(unit["traits"]) or int(unit["cost"]) < 2 else number(unit["cost"])),
            ("Time", None if capture or not int(unit["build_ms"]) else seconds(unit["build_ms"])),
            ("Strength", f"{number(unit['health'])}" + (f", {ARMOUR[unit['armour']]}" if unit["mover"] != "fixed" else "")),
            ("Speed", f"{speed(unit)}, {MOVES[unit['mover']]}" if int(unit["speed_mm_s"]) else None),
            ("Sight", f"{unit['sight_m']} m" if int(unit["sight_m"]) else None)]
    rows += [("Weapon" if n == 0 else "Second weapon", f"{w['name']}<br>reaches {reach(w)}") for n, w in enumerate(guns)]
    rows += [("Power", f"gives {power}" if power > 0 else f"needs {-power}") if power and unit["mover"] == "fixed" else ("Power", None),
             ("Earns", f"{income:,} a minute" if income else None),
             ("Stands", GROUNDS.get(unit["stands_on"])),
             ("Made in" if unit["mover"] != "fixed" else "Built by", " or ".join(makers)),
             ("Needs", ", ".join(dict.fromkeys(html(counterpart(unit, n)["name"]) for n in unit["needs"].split())))]
    return box(unit["name"], portrait(unit), rows)


def path_line(unit):
    """Where one is: NATO › Vehicles › Halberd."""
    army = unit["army"]
    parts = []
    if army in COUNTRIES:
        parts = [to(army_title(union_of(army))), to(army_title(army))]
    elif army in UNIONS:
        parts = [to(army_title(army))]
    if unit["tab"] in TABS and "All units" in OTHERS:
        parts.append(to("All units", TABS[unit["tab"]]))
    return " › ".join(parts + [unit["name"]])


def ability_text(unit):
    if not unit["ability"]:
        return ""
    a = ABILITIES[unit["ability"]]
    facts = []
    if int(a["lasts_ms"]) > 999:
        facts.append(f"lasts {seconds(a['lasts_ms'])}")
    if int(a["setup_ms"]):
        facts.append(f"needs {seconds(a['setup_ms'])} to begin")
    if int(a["rest_ms"]):
        facts.append(f"ready again after {seconds(a['rest_ms'])}")
    if int(a["radius_m"]):
        facts.append(f"works {a['radius_m']} m around")
    text = f"**{a['name']}** (key **F**). {a['text']}."
    if a["use"] == "hold":
        text += " It stays on until you press the key again."
    return text + (f"\n\n{'; '.join(facts).capitalize()}." if facts else "")


def names_in(text):
    return text


def fights(unit):
    """A building without a weapon needs no picture of a battle."""
    return unit["mover"] != "fixed" or bool(unit["weapon"])


def unit_page(unit):
    say, own = SAYS.get(unit["id"], {}), words(unit["id"], [s for s in SECTIONS if not (s in ("At low and at high water", "Good together with") and unit["mover"] == "fixed")])
    guns = [WEAPONS[unit[w]] for w in ("weapon", "weapon2") if unit[w]]
    out = [path_line(unit), "", unit_box(unit), "", f"**{own.get('') or say.get('job', '').split('. ')[0].rstrip('.') + '.'}**", ""]
    out += ["## What it is", "", own.get("What it is") or say.get("job", ""), ""]
    rules = small_rules(unit)
    if rules:
        out += [*(f"- {r}" for r in rules), ""]
    if unit["ability"]:
        out += ["## Its special ability", "", ability_text(unit), ""]
        if own.get("Its special ability"):
            out += [own["Its special ability"], ""]
    out += ["<br clear=\"right\">", "", picture(f"near-{unit['id']}.webp", f"{unit['name']} from near"), "", "## The plan", "", picture(f"plan-{unit['id']}.webp", f"{unit['name']} from the side, the front and above"), ""]
    out += ["## How to use it", "", own.get("How to use it", ""), "", picture(f"strike-{unit['id']}.webp", f"{unit['name']} at work") if unit["id"] in POWERS else picture(f"battle-{unit['id']}.webp", f"{unit['name']} in battle", fights(unit)), ""]
    out += ["## What beats it and what it beats", ""]
    if say.get("strong") or say.get("weak"):
        # A building without a gun is strong against nobody: then only the other half is said.
        out += ["| Strong against | Weak against |", "| --- | --- |", f"| {say['strong']} | {say.get('weak', '—')} |", ""] if say.get("strong") else [f"**Weak against:** {say['weak']}", ""]
    out += [own.get("What beats it and what it beats", ""), ""]
    does = damage_table(guns)
    if does:
        out += [does, ""]
        extra = [f"- **{w['name']}:** " + "; ".join(weapon_rules(w)) + "." for w in guns if weapon_rules(w)]
        out += extra + [""] if extra else []
    if own.get("At low and at high water") or say.get("sea"):
        out += ["## At low and at high water", "", own.get("At low and at high water") or say["sea"] + ".", ""]
    if own.get("Good together with"):
        out += ["## Good together with", "", own["Good together with"], ""]
    PAGES[unit["name"]] = tidy(out)


def tidy(lines):
    return re.sub(r"\n{3,}", "\n\n", "\n".join(lines)).strip() + "\n"


def tiles(units, columns=5, note=None):
    """Small pictures with names, side by side."""
    out = ["<table>"]
    for n in range(0, len(units), columns):
        out.append("<tr>")
        for u in units[n:n + columns]:
            under = f"<br><sub>{note(u)}</sub>" if note else ""
            out.append(f'<td align="center" width="{100 // columns}%"><a href="{wiki.slug(u["name"])}"><img src="{portrait(u)}" width="150" alt="{u["name"]}"></a><br>{html(u["name"])}{under}</td>')
        out.append("</tr>")
    return "\n".join(out + ["</table>"])


def price(u):
    return number(u["cost"])


def bonuses(country):
    """The advantages of a country in words, from countries.csv, as game/Nations.cs says them."""
    say = {"aircraft": "Aircraft cost {less}% less", "sight": "Units see {more}% further", "vents": "Extractors pay {more}% more", "reach": "What shoots far reaches {more}% further", "field_repair": "Vehicles repair themselves outside of battle",
           "repair": "Repairs go {more}% faster", "defences": "Defences cost {less}% less", "buildings": "Buildings cost {less}% less", "light_pace": "Light vehicles are {more}% faster", "heavy_damage": "Tanks do {more}% more damage",
           "defence_taken": "Defences take {less}% less damage", "factories": "Factories make units {more}% faster", "units": "Every unit costs {less}% less", "wading": "Tanks wade through shallow water at full speed", "legs": "Sea legs cost {less}% less",
           "boat_pace": "Ships and hovercraft are {more}% faster", "infantry": "Soldiers cost {less}% less", "boat_price": "Hovercraft cost {less}% less", "drones": "Drones cost {less}% less"}
    out = []
    for name, value in traits(country["bonus"]).items():
        change = int(value) - 100
        if name not in ("wading", "field_repair") and abs(change) < 5:
            continue  # only for the balance, and the game does not show it either
        if name in ("vents", "buildings") and ("{more}" in say[name]) != (change > 0):
            continue
        out.append(say[name].format(more=change, less=-change))
    return out


ORDER = ["warrior", "vehicle", "flyer", "vessel", "defence", "national-weapon"]
CALLED = {"warrior": "Soldiers", "vehicle": "Vehicle", "flyer": "Aircraft", "vessel": "Ship", "defence": "Defence", "national-weapon": "Big weapon"}


def own_things(army):
    return sorted((u for u in UNITS.values() if u["army"] == army and paged(u) and u["made_by"]), key=lambda u: ORDER.index(u["role"]) if u["role"] in ORDER else -1)


def commanders():
    import csv
    with open(wiki.ROOT / "data/commanders/commanders.csv", encoding="utf8") as f:
        return {r["country"]: r for r in csv.DictReader(f)}


def country_page(country):
    name, title = country["id"], COUNTRIES[country["id"]]
    own = words(name, ["The country", "The commander", "How to play it", "How to play against it"])
    leader = commanders()[name]
    borrow(f"flags/{name}.webp", f"flag-{name}.webp")
    borrow(f"commanders/{name}.webp", f"commander-{name}.webp")
    borrow(f"menu/army-{name}.webp", f"army-{name}.webp")
    things = own_things(name)
    weapon = next(u for u in things if u["role"] == "national-weapon")
    better = next((u for u in UPGRADES.values() if u["army"] == name), None)
    rows = [("Union", html(UNIONS[country["union"]])), ("Commander", leader["name"]), ("Advantages", "<br>".join(bonuses(country)) or None), ("Big weapon", html(weapon["name"])), ("Upgrade", better and f"{better['name']}<br><sub>{better['text']}</sub>")]
    out = [f"{to(UNIONS[country['union']])} › {title}", "", box(title, f"images/flag-{name}.webp", rows), "", f"**{own.get('', '')}**" if own.get("") else "", "", own.get("The country", ""), "", '<br clear="right">', "",
           picture(f"army-{name}.webp", f"The army of {title}"), "", "## Only here", "", tiles(things, 4, lambda u: CALLED.get(u["role"], "Its own " + {"tank": "tank", "raider": "raider", "bomber": "bomber"}.get(u["role"], "vehicle"))), ""]
    out += ["## The commander", "", f'<img align="left" src="images/commander-{name}.webp" width="220" alt="{leader["name"]}">', "", f"### {leader['name']}", "", own.get("The commander", ""), "", '<br clear="left">', ""]
    out += ["## How to play it", "", own.get("How to play it", ""), "", "## How to play against it", "", own.get("How to play against it", ""), ""]
    out += ["Everything else it shares with its union: " + to(UNIONS[country["union"]]) + ".", ""]
    PAGES[title] = tidy(out)


def make():
    OTHERS.update(["Home", *UNIONS.values(), *COUNTRIES.values()])
    import wiki_more
    OTHERS.update(wiki_more.TITLES)
    wiki_more.make()
    for unit in UNITS.values():
        if paged(unit):
            unit_page(unit)
    for country in table("countries"):
        country_page(country)
