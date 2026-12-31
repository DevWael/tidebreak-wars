"""The pages of the wiki that are not about one unit or one country: Home, the unions, lists, and what surrounds every page."""
import wiki
from wiki import COUNTRIES, OTHERS, PAGES, TABS, TITLES as NAMES, UNIONS, UNITS, WEAPONS, borrow, html, number, paged, picture, portrait, slug, speed, table, to, words
from wiki_pages import army_link, bonuses, per_second, reach, seconds, tidy, tiles, price, union_of, small_rules

import wiki_rest

TITLES = ["All units", *wiki_rest.TITLES]


def flags(columns=5):
    out = ["<table>"]
    ids = list(COUNTRIES)
    for n in range(0, len(ids), columns):
        out.append("<tr>")
        for name in ids[n:n + columns]:
            borrow(f"flags/{name}.webp", f"flag-{name}.webp")
            title = COUNTRIES[name]
            out.append(f'<td align="center" width="{100 // columns}%"><a href="{slug(title)}"><img src="images/flag-{name}.webp" width="130" alt="{title}"></a><br>{html(title)}</td>')
        out.append("</tr>")
    return "\n".join(out + ["</table>"])


def home():
    own = words("Home", ["The game"])
    borrow("menu/home.webp", "home.webp")
    out = ["# Tidebreak Wars", "", picture("home.webp", "The sea comes in: a tank on the last wet sand, and the warship that takes over"), "", f"**{own.get('', '')}**", "", own.get("The game", ""), ""]
    start = [(t, note) for t, note in (("First match", "Somebody who has never played begins here"), ("The sea", "When it comes, when it goes, and who drowns"), ("Coasts", "Every place to fight, from above"), ("Ways to play", "Alone, against waves, in missions, with friends"), ("Tips", "For later"), ("Keys", "Keyboard, mouse and controller"), ("Questions", "Short answers")) if t in OTHERS]
    if start:
        out += ["## Begin here", "", "| | |", "| --- | --- |", *(f"| **{to(t)}** | {note} |" for t, note in start), ""]
    out += ["## The ten countries", "", f"**{to('NATO')}:** " + ", ".join(to(COUNTRIES[c['id']]) for c in table("countries") if c["union"] == "nato") + ".", "",
            f"**{to('Soviet Union')}:** " + ", ".join(to(COUNTRIES[c['id']]) for c in table("countries") if c["union"] == "soviet") + ".", "", flags(), ""]
    faces = {"infantry": ("missile-team", "volt-trooper"), "vehicles": ("halberd", "bulwark"), "aircraft": ("kestrel", "zeppelin"), "ships": ("lamplighter", "groundswell"), "structures": ("harbour-command", "bastion"), "defences": ("lens-tower", "storm-coil")}
    out += ["## Units and buildings", "", f"{to('All units')} side by side, with all numbers. What only one country has stands on the page of that country.", ""]
    for side, (army, title) in enumerate(UNIONS.items()):
        out += [f"### {title}", "", "| | | |", "| --- | --- | --- |"]
        for tab, name in TABS.items():
            some = [u for u in UNITS.values() if u["army"] == army and u["tab"] == tab and paged(u) and u["made_by"]]
            if some:
                face = UNITS[faces[tab][side]]
                out.append(f'| <img src="{portrait(face)}" width="110" alt="{face["name"]}"> | **{name}** | ' + " · ".join(to(u["name"]) for u in some) + " |")
        out.append("")
    more = [(t, note) for t, note in (("Big weapons", "Everybody hears them before they come"), ("Giants", "Two that are larger than houses"), ("Powers", "What the commander can do himself"), ("Special abilities", "One for each unit, on one key"), ("Weapons", "Every gun with its numbers"),
                                      ("Upgrades", "Bought once, for all"), ("What beats what", "Who should shoot at whom"), ("Wild land", "The land itself joins in"), ("Places to capture", "Oil, light and guns that belong to nobody"), ("Weather", "Fog, rain, snow, sand and the night"), ("Missions", "Four stories, twenty missions")) if t in OTHERS]
    if more:
        out += ["## Everything else", "", "| | |", "| --- | --- |", *(f"| **{to(t)}** | {note} |" for t, note in more), ""]
    PAGES["Home"] = tidy(out)


def union(name):
    title, own = UNIONS[name], words(name, ["The union", "How it plays", "Its weak side"])
    mine = [c["id"] for c in table("countries") if c["union"] == name]
    out = [f"**{own.get('', '')}**", "", own.get("The union", ""), "", "## The countries", "", "| | | |", "| --- | --- | --- |"]
    for c in table("countries"):
        if c["id"] in mine:
            borrow(f"flags/{c['id']}.webp", f"flag-{c['id']}.webp")
            out.append(f'| <img src="images/flag-{c["id"]}.webp" width="60" alt=""> | **{to(COUNTRIES[c["id"]])}** | ' + ". ".join(bonuses(c)) + " |")
    out += ["", "## How it plays", "", own.get("How it plays", ""), "", "## Its weak side", "", own.get("Its weak side", ""), ""]
    for tab, heading in TABS.items():
        some = [u for u in UNITS.values() if u["army"] == name and u["tab"] == tab and paged(u) and u["made_by"]]
        if some:
            out += [f"## {heading}", "", tiles(some, 5, price), ""]
    PAGES[title] = tidy(out)


def all_units():
    out = ["Every unit and building with its numbers. **Strength** is how much it can take, **reach** is how far its weapon goes. The best number of a column says nothing alone: a unit is good when it is at the right place while the water is right.", ""]
    for tab, heading in TABS.items():
        out += [f"## {heading}", "", "| | Army | Price | Time | Strength | Speed | Sight | Reach |", "| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |"]
        for u in UNITS.values():
            if u["tab"] == tab and paged(u) and u["made_by"]:
                guns = [WEAPONS[u[w]] for w in ("weapon", "weapon2") if u[w]]
                out.append(f"| **{to(u['name'])}** | {army_link(u['army'], to)} | {number(u['cost'])} | {seconds(u['build_ms'])} | {number(u['health'])} | {speed(u)} | {u['sight_m']} m | {' / '.join(reach(w) for w in guns) or '—'} |")
        out.append("")
    PAGES["All units"] = tidy(out)


def around():
    lines = ["**[Tidebreak Wars](Home)**", ""]
    begin = [t for t in ("First match", "The sea", "Tips", "Keys", "Questions") if t in OTHERS]
    if begin:
        lines += ["**Begin**", "", *(f"- {to(t)}" for t in begin), ""]
    for name, title in UNIONS.items():
        lines += [f"**{to(title)}**", "", *(f"- {to(COUNTRIES[c['id']])}" for c in table("countries") if c["union"] == name), ""]
    rest = [t for t in ("All units", "What beats what", "Weapons", "Special abilities", "Upgrades", "Big weapons", "Giants", "Powers") if t in OTHERS]
    lines += ["**Units and weapons**", "", *(f"- {to(t)}" for t in rest), ""]
    rest = [t for t in ("Ways to play", "Missions", "Coasts", "Places to capture", "Wild land", "Weather") if t in OTHERS]
    if rest:
        lines += ["**The world**", "", *(f"- {to(t)}" for t in rest), ""]
    PAGES["_Sidebar"] = tidy(lines)
    version = (wiki.ROOT / "docs/releases").glob("*.md")
    newest = max((p.stem for p in version), key=lambda v: [int(x) for x in v.split(".")])
    PAGES["_Footer"] = f"Tidebreak Wars, version {newest}. All numbers come from the game itself."


def make():
    home()
    for name in UNIONS:
        union(name)
    all_units()
    wiki_rest.make()
    around()
