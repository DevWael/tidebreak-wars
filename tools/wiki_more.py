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
    own = words("Home")
    borrow("menu/home.webp", "home.webp")
    out = ["# Tidebreak Wars", "", picture("home.webp", "The sea comes in: a tank on the last wet sand, and the warship that takes over"), "", own.get("", ""), ""]
    start = [(t, note) for t, note in (("First match", "New to the game? Start here"), ("The sea", "How the tide works and what it does to your units"), ("Coasts", "The maps, seen from above at low and high water"), ("Ways to play", "Skirmishes, survival, missions and playing with friends"), ("Tips", "What to learn once you can beat Easy"), ("Keys", "Keyboard, mouse and controller controls"), ("Questions", "The things people get stuck on")) if t in OTHERS]
    if start:
        out += ["## Getting started", "", "| | |", "| --- | --- |", *(f"| **{to(t)}** | {note} |" for t, note in start), ""]
    out += ["## The ten countries", "", f"**{to('NATO')}:** " + ", ".join(to(COUNTRIES[c['id']]) for c in table("countries") if c["union"] == "nato") + ".", "",
            f"**{to('Soviet Union')}:** " + ", ".join(to(COUNTRIES[c['id']]) for c in table("countries") if c["union"] == "soviet") + ".", "", flags(), ""]
    faces = {"infantry": ("missile-team", "volt-trooper"), "vehicles": ("halberd", "bulwark"), "aircraft": ("kestrel", "zeppelin"), "ships": ("lamplighter", "groundswell"), "structures": ("harbour-command", "bastion"), "defences": ("lens-tower", "storm-coil")}
    out += ["## Units and buildings", "", f"These are the units every country in a union can build. Each country's own units are on its page, and {to('All units', 'one big table')} compares everything.", ""]
    for side, (army, title) in enumerate(UNIONS.items()):
        out += [f"### {title}", "", "| | | |", "| --- | --- | --- |"]
        for tab, name in TABS.items():
            some = [u for u in UNITS.values() if u["army"] == army and u["tab"] == tab and paged(u) and u["made_by"]]
            if some:
                face = UNITS[faces[tab][side]]
                out.append(f'| <img src="{portrait(face)}" width="110" alt="{face["name"]}"> | **{name}** | ' + " · ".join(to(u["name"]) for u in some) + " |")
        out.append("")
    more = [(t, note) for t, note in (("Big weapons", "What they do, and what to do when the siren goes"), ("Giants", "The two huge walking machines"), ("Powers", "Smoke, paratroops and the rest: what you buy with points"), ("Special abilities", "What the F key does for each unit"), ("Weapons", "Every gun in one table"),
                                      ("Upgrades", "Bought once, for every unit of that kind"), ("What beats what", "Damage types, armour and the best value for money"), ("Wild land", "Volcanoes, whirlwinds and other local trouble"), ("Places to capture", "Oil rigs, lighthouses and forts you can take over"), ("Weather", "How fog, rain, snow, sand and night change a match"), ("Missions", "Twenty missions in four campaigns")) if t in OTHERS]
    if more:
        out += ["## Everything else", "", "| | |", "| --- | --- |", *(f"| **{to(t)}** | {note} |" for t, note in more), ""]
    PAGES["Home"] = tidy(out)


def union(name):
    title, own = UNIONS[name], dict(words(name))
    mine = [c["id"] for c in table("countries") if c["union"] == name]
    out = [own.pop("", ""), "", "## The countries", "", "| | | |", "| --- | --- | --- |"]
    for c in table("countries"):
        if c["id"] in mine:
            borrow(f"flags/{c['id']}.webp", f"flag-{c['id']}.webp")
            out.append(f'| <img src="images/flag-{c["id"]}.webp" width="60" alt=""> | **{to(COUNTRIES[c["id"]])}** | ' + ". ".join(bonuses(c)) + " |")
    out.append("")
    for heading, text in own.items():
        out += [f"## {heading}", "", text, ""]
    for tab, heading in TABS.items():
        some = [u for u in UNITS.values() if u["army"] == name and u["tab"] == tab and paged(u) and u["made_by"]]
        if some:
            out += [f"## {heading}", "", tiles(some, 5, price), ""]
    PAGES[title] = tidy(out)


def all_units():
    out = ["Every unit and building you can buy, with its numbers. Where a unit has two weapons, both ranges are given. For what does best against what, see " + to("What beats what") + ".", ""]
    for tab, heading in TABS.items():
        out += [f"## {heading}", "", "| | Army | Cost | Build time | Health | Speed | Sight | Range |", "| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |"]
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
        lines += ["**Getting started**", "", *(f"- {to(t)}" for t in begin), ""]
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
    PAGES["_Footer"] = f"Tidebreak Wars, version {newest}. The numbers are taken from the game's own data."


def make():
    home()
    for name in UNIONS:
        union(name)
    all_units()
    wiki_rest.make()
    around()
