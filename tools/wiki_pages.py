"""The pages of the wiki: see wiki.py, which calls make()."""
import re

import wiki
from wiki import (ABILITIES, AIMS, COUNTRIES, DAMAGE, EFFECTS, OTHERS, PAGES, POWERS, SAYS, TABS, UNIONS, UNITS, UPGRADES, WEAPONS, borrow, html, number, paged, picture, portrait, seconds, speed,
                  table, to, words)

KINDS = {"bullet": "bullets", "ap": "armour-piercing", "he": "explosive", "fire": "fire", "energy": "energy"}
ARMOUR = {"infantry": "soldier", "light": "light", "heavy": "heavy", "hull": "ship", "air": "aircraft"}
MOVES = {"foot": "on foot", "land": "on land", "hover": "on land and water", "ship": "on water", "air": "in the air", "fixed": ""}
GROUNDS = {"vent": "on a vent", "water": "in the water at the shore", "deep": "in deep water"}


# Where a card of the game (data/game/words.txt) says something that its own rules do not, or in English that is not good: docs/wiki-game-texts.md.
# When a card is repaired, its line here goes.
CARDS = {("black-ice", "strong"): "Splinters, Coxswains, other ships", ("hush", "weak"): "Anti-air, fighters", ("simurgh", "weak"): "Anti-air, fighters, jammers",
         ("haversack", "weak"): "Anti-air turrets, fighters", ("humpback", "weak"): "Anti-air turrets, fighters", ("stork", "weak"): "Anything that shoots"}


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
    say("figures", lambda v: f"{v} to a squad" if unit["tab"] == "infantry" else f"Flies as a group of {v}" if unit["mover"] == "air" else f"A group of {v}")
    say("crushes", "Can crush enemy soldiers")
    say("stout", "Tanks can't crush them")
    say("repairs", "Repairs buildings, vehicles and ships, and captures enemy buildings")
    say("flies", lambda v: f"Flies {v} m above the ground")
    if "jet" in has:
        out.append("Needs no airfield: it circles over the place you send it to" if "circles" in has else "Needs a free place on an airfield")
    say("ammo", lambda v: f"Has ammunition for {v} attacks, then flies home to reload" if v != "1" else "Attacks once, then flies home to reload")
    say("rearm", lambda v: f"Takes {v} s to reload at home")
    say("pads", lambda v: f"Room for {v} jets")
    say("lasts", lambda v: f"Lasts {v} s")
    say("dives", lambda v: f"Under water, enemies only notice it within {v} m, or with sonar")
    say("sonar", lambda v: f"Its sonar finds submarines within {v} m")
    say("quiet", lambda v: f"Quiet: sonar picks it up at {v}% of the usual distance")
    say("hacks", lambda v: f"Shuts down enemy buildings from up to {v} m away")
    say("robs", lambda v: f"Has to stand at the door of an enemy building for {tenth(v)}")
    say("comesback", "Survives the theft and can do it again")
    say("sinks", lambda v: f"In deep water, enemies only notice it within {v} m, or with sonar")
    say("fins", lambda v: f"Swims {int(v) / 100:g} times as fast as other soldiers")
    say("jams", lambda v: f"Jams drones and missiles within {v} m")
    say("dome", lambda v: f"The dome has a radius of {v} m and stops shells, rockets, missiles and bombs")
    say("store", lambda v: f"The dome can absorb {int(v):,} damage")
    say("refill", lambda v: f"It recovers {v} a second, so an empty dome takes {round(int(has['store']) / int(v))} s to fill")
    say("aura", lambda v: f"Within {v.split(':')[1]} m, enemies: {condition(v)[0].lower()}{condition(v)[1:]}" if v.split(":")[0] != "lit" else f"Lights up enemies within {v.split(':')[1]} m: {condition(v)[0].lower()}{condition(v)[1:]}")
    say("returns", lambda v: f"Throws {v}% of a hit back at anyone who shot from within {has['returns_m']} m")
    say("mends", lambda v: "Repairs itself when it isn't being hit")
    say("buried", lambda v: f"Takes only {v}% of a hit while it is " + ("closed" if unit["speed_mm_s"] != "0" else "down"))
    say("stealth", lambda v: f"Hidden until it shoots or an enemy comes within {v} m")
    say("tunnel", "Soldiers who go in can come out of any other one you own")
    say("leaps", lambda v: f"Jumps up to {v} m when the way round is long")
    say("climbs", lambda v: f"Climbs cliffs, up to {v} m in one go")
    say("digs", lambda v: f"Digs a tunnel of up to {v} m")
    say("skates", "Walks over water")
    say("rides", "Can shoot on the move")
    say("still", lambda v: f"Standing still, it is only seen from within {v} m")
    say("ambush", lambda v: f"The first shot out of hiding does {v}% more damage")
    say("charms", lambda v: f"Takes over one enemy crew within {v} m")
    say("calls", lambda v: f"Takes over one enemy drone within {v} m")
    say("loyal", "Can't be taken over by the enemy")
    say("low", "Flies so low that hills and cliffs hide it")
    say("pops", "Hides behind a cliff, pops up to shoot and drops down again")
    say("dodges", lambda v: f"{v}% of shots miss it")
    say("photo", lambda v: f"Reveals everything within {v} m of its path for 12 s")
    say("glides", lambda v: f"On its way to a target it is only noticed within {v} m, except by scouts and radar")
    say("overwater", lambda v: f"Does {int(v) - 100}% more damage over water")
    say("brood", lambda v: f"Carries {v.split(':')[1]} small {UNITS[v.split(':')[0]]['name']}s")
    say("launches", lambda v: f"Launches them at enemies within {v} m")
    say("lifts", "Lifts one light vehicle")
    say("grounded", "Can land anywhere, but tanks can hit it on the ground")
    say("serves", lambda v: f"On the ground it repairs friends within {v} m")
    say("uncrewed", "Has no crew, so anything that jams drones works on it")
    say("screen", lambda v: f"Friends up to {v} m behind the shields take {has['screens']}% less damage from the front")
    say("cheers", lambda v: f"Friends within {v.split(':')[1]} m: {condition(v)[0].lower()}{condition(v)[1:]}")
    say("joins", lambda v: f"Each other one within {v} m takes {has['joint']}% off a direct hit (three count at most)")
    say("paves", "Freezes the shallow water around it, and others can drive on the ice")
    say("mirrors", lambda v: f"Reflects {v}% of beams and lightning")
    say("swims", lambda v: f"Swims at {v}% of its speed")
    say("stilts", "Walks through the sea")
    say("single", "You can only have one at a time")
    say("tends", lambda v: f"Repairs friends within {v} m")
    say("raises", lambda v: f"Can put up a {UNITS[v]['name']}")
    say("holds", lambda v: f"Carries {int(v):,} gold")
    say("carries", "Carries tanks across water")
    say("foils", "At full speed, torpedoes, harpoons and snares pass underneath it")
    say("settles", lambda v: f"When the water leaves, it settles on the ground and takes {100 - int(v)}% less damage" if v != "100" else "When the water leaves, it settles on the ground and waits")
    say("settled_reload", lambda v: f"Settled, it reloads in {v}% of the usual time")
    say("seats", lambda v: f"Carries {v} squads, or {int(v) // 2} vehicle{'s' if int(v) > 3 else ''}" if int(v) > 1 else "Carries one squad")
    say("plugs", lambda v: f"Gives {unit['power']} power when it is within {v} m of your base")
    say("breaks", lambda v: f"Breaks into {v.split(':')[1]} smaller ships that fight on")
    say("boats", lambda v: f"Makes up to {v.split(':')[1]} small boats, one every {has['boat_s']} s")
    say("oneway", "Flies into its target and explodes, so you can use it only once")
    say("shield", lambda v: f"Shoots down a missile every {v} s")
    say("guards", lambda v: f"Shoots down missiles and rockets within {v} m")
    if unit["weapon"] and "dives" not in has and (unit["mover"] == "ship" or unit["stands_on"] in ("water", "deep")) and unit["id"] not in POWERS:
        out.append("At high water its weapons have 25% more range")
    if int(unit["build_range_m"] or 0):
        out.append(f"You can build within {unit['build_range_m']} m of it")
    return [line for line in out if line]


def weapon_rules(w):
    has, out = traits(w["traits"]), []
    if "jumps" in has:
        out.append(f"jumps to {has['jumps']} more targets, each within {has['over']} m of the last")
    if "splits" in has:
        out.append(f"splits and hits up to {has['splits']} more beside the target")
    if "heats" in has:
        out.append(f"each shot at the same target does {has['heats']}% more, up to {int(has['hottest']) / 100:g} times")
    if "flushes" in has:
        out.append("ignores the protection of woods, houses and digging in")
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


def against_walls(damage):
    """Percent that gets through to a building: nearly all have heavy armour, and the game multiplies both numbers (Catalogue.cs)."""
    return int(damage["heavy"]) * int(damage["structure"]) / 100


def per_second(w):
    """Damage a second against each kind it can hit."""
    shots = int(w["damage"]) * int(w["volley"]) / (int(w["reload_ms"]) / 1000)
    out = {k: shots * int(DAMAGE[w["damage_type"]][k]) / 100 for k in ("infantry", "light", "heavy", "hull", "air") if int(w["prefer_" + k])}
    if any(k != "air" for k in out):
        raze = traits(w["traits"]).get("razes")
        if int(w["prefer_heavy"]):
            out["structure"] = shots * against_walls(DAMAGE[w["damage_type"]]) / 100 * (int(raze) / 100 if raze else 1)
    return out


def damage_table(guns):
    """What its weapons do in a second, one row for each."""
    guns = [w for w in guns if int(w["reload_ms"]) and int(w["damage"])]
    if not guns:
        return ""
    kinds = [k for k in AIMS if any(k in per_second(w) for w in guns)]
    lines = ["| Damage per second | " + " | ".join(AIMS[k].capitalize() for k in kinds) + " |", "| --- |" + " ---: |" * len(kinds)]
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
            ("Cost", None if capture or unit["mover"] == "fixed" and "lasts" in traits(unit["traits"]) or int(unit["cost"]) < 2 else number(unit["cost"])),
            ("Build time", None if capture or not int(unit["build_ms"]) else seconds(unit["build_ms"])),
            ("Health", f"{number(unit['health'])}" + (f", {ARMOUR[unit['armour']]}" if unit["mover"] != "fixed" else "")),
            ("Speed", f"{speed(unit)}, {MOVES[unit['mover']]}" if int(unit["speed_mm_s"]) else None),
            ("Sight", f"{unit['sight_m']} m" if int(unit["sight_m"]) else None)]
    rows += [("Weapon" if n == 0 else "Second weapon", f"{w['name']}<br>range {reach(w)}") for n, w in enumerate(guns)]
    rows += [("Power", f"+{power}" if power > 0 else f"needs {-power}") if power and unit["mover"] == "fixed" else ("Power", None),
             ("Income", f"{income:,} a minute" if income else None),
             ("Built", GROUNDS.get(unit["stands_on"])),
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
    a = ABILITIES[unit["ability"]]
    facts = []
    if int(a["lasts_ms"]) > 999:
        facts.append(f"lasts {seconds(a['lasts_ms'])}")
    if int(a["setup_ms"]):
        facts.append(f"takes {seconds(a['setup_ms'])} to set up")
    if int(a["rest_ms"]):
        facts.append(f"can be used again after {seconds(a['rest_ms'])}")
    if int(a["radius_m"]):
        facts.append(f"reaches {a['radius_m']} m around the unit")
    text = f"**{a['name']}** (key **F**): {a['text'][0].lower() if a['text'][1:2].islower() else a['text'][:1]}{a['text'][1:]}."
    if a["use"] == "hold":
        text += " It stays on until you press the key again."
    return text + (f" {'; '.join(facts).capitalize()}." if facts else "")


def fights(unit):
    """A building without a weapon needs no picture of a battle."""
    return unit["mover"] != "fixed" or bool(unit["weapon"])


BESIDE = 130  # words


def unit_page(unit):
    """The box, then what a person wrote with its own headings and in its own order, and at the end the drawing and the numbers of the tables."""
    say, own = {**SAYS.get(unit["id"], {}), **{key: text for (name, key), text in CARDS.items() if name == unit["id"]}}, dict(words(unit["id"]))
    guns = [WEAPONS[unit[w]] for w in ("weapon", "weapon2") if unit[w]]
    first = own.pop("", "")
    if not first:
        wiki.problems.append(f"wiki/words/{unit['id']}.md has no beginning")
    out = [path_line(unit), "", unit_box(unit), "", first, ""]
    near = ['<br clear="right">', "", picture(f"near-{unit['id']}.webp", f"{unit['name']} up close"), ""]
    battle = [picture(f"strike-{unit['id']}.webp", f"{unit['name']} at work") if unit["id"] in POWERS else picture(f"battle-{unit['id']}.webp", f"{unit['name']} in battle", fights(unit)), ""]
    pictures, beside = [near, battle], len(first.split())
    for heading, text in own.items():
        # The box is as high as some 130 words: a wide picture above that would leave a hole beside it.
        if pictures and beside >= BESIDE:
            out += pictures.pop(0)
        out += [f"## {heading}", "", text, ""]
        beside += len(text.split()) + 20
    for rest in pictures:
        out += rest
    out += ["## Numbers", ""]
    if unit["ability"]:
        out += [ability_text(unit), ""]
    if say.get("strong"):
        out += [f"**Strong against:** {say['strong'][0].lower() + say['strong'][1:]}  "]
    if say.get("weak"):
        out += [f"**Weak against:** {say['weak'][0].lower() + say['weak'][1:]}"]
    out += [""]
    does = damage_table(guns)
    if does:
        out += [does, ""]
    out += [f"- {w['name']}: " + "; ".join(weapon_rules(w)) for w in guns if weapon_rules(w)]
    out += [*(f"- {r}" for r in small_rules(unit)), "", picture(f"plan-{unit['id']}.webp", f"{unit['name']} from the side, the front and above")]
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
    own = dict(words(name, ["The commander"]))
    leader = commanders()[name]
    borrow(f"flags/{name}.webp", f"flag-{name}.webp")
    borrow(f"commanders/{name}.webp", f"commander-{name}.webp")
    borrow(f"menu/army-{name}.webp", f"army-{name}.webp")
    things = own_things(name)
    weapon = next(u for u in things if u["role"] == "national-weapon")
    better = next((u for u in UPGRADES.values() if u["army"] == name), None)
    rows = [("Union", html(UNIONS[country["union"]])), ("Commander", leader["name"]), ("Advantages", "<br>".join(bonuses(country)) or None), ("Big weapon", html(weapon["name"])), ("Upgrade", better and f"{better['name']}<br><sub>{better['text']}</sub>")]
    out = [f"{to(UNIONS[country['union']])} › {title}", "", box(title, f"images/flag-{name}.webp", rows), "", own.pop("", ""), "", '<br clear="right">', "",
           picture(f"army-{name}.webp", f"The army of {title}"), "", f"## Only in {'the ' if name == 'usa' else ''}{title}", "", tiles(things, 4, lambda u: CALLED.get(u["role"], {"tank": "Tank", "raider": "Raider", "bomber": "Bomber"}.get(u["role"], "Vehicle"))), "",
           f"Everything else comes from the {to(UNIONS[country['union']], UNIONS[country['union']] + ' list')}.", ""]
    for heading, text in own.items():
        if heading == "The commander":
            out += [f"## {leader['name']}", "", f'<img align="left" src="images/commander-{name}.webp" width="220" alt="{leader["name"]}">', "", text, "", '<br clear="left">', ""]
        else:
            out += [f"## {heading}", "", text, ""]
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
