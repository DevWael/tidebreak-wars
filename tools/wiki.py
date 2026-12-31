#!/usr/bin/env python3
"""Writes the wiki of the game, for players: wiki/*.md out of the tables in data/game and the words in wiki/words.

  python3 tools/wiki.py              # after every change to data/game or wiki/words
  python3 tools/wiki.py --check      # says which page is old, and which words, pictures and links are missing

Numbers come from the tables only. What a person wrote about a thing lies in wiki/words/ID.md, with its headings. There
[[Halberd]] or [[Halberd|the tank]] is a link to a page, and {halberd.range} is a number of a unit: cost, health, speed, sight,
time, range, range2, longrange with its ability on, or a word of its traits: {sky-trooper.leaps}. The parts of the pages are in wiki_pages.py, the pictures come from tools/wiki_draw.py and
tools/wiki_photos.py, and tools/wiki.sh puts everything on the web.
"""
import csv
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WIKI, GAME, ASSETS = ROOT / "wiki", ROOT / "data/game", ROOT / "game/assets"
WORDS, IMAGES = WIKI / "words", WIKI / "images"
UNIONS = {"nato": "NATO", "soviet": "Soviet Union"}
COUNTRIES = {"usa": "United States", "france": "France", "germany": "Germany", "pakistan": "Pakistan", "ukraine": "Ukraine", "russia": "Russia", "china": "China", "egypt": "Egypt", "north-korea": "North Korea", "iran": "Iran"}
TABS = {"infantry": "Soldiers", "vehicles": "Vehicles", "aircraft": "Aircraft", "ships": "Ships", "structures": "Buildings", "defences": "Defences"}
# These are parts of others, or the same machine on the ground: they have no page of their own.
WITHOUT = {"boar-grounded", "stork-grounded", "ninelink-part", "snare", "lenj-boat", "wren", "fledgling"}
AIMS = {"infantry": "soldiers", "light": "light vehicles", "heavy": "tanks", "hull": "ships", "air": "aircraft", "structure": "buildings"}
problems = []


def table(name):
    with open(GAME / f"{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


def short_words():
    out, block = {}, None
    for line in (GAME / "words.txt").read_text(encoding="utf8").splitlines():
        if line.startswith("["):
            block = out.setdefault(line.strip()[1:-1], {})
        elif block is not None and ": " in line:
            key, text = line.split(": ", 1)
            block[key] = text.strip()
    return out


UNITS = {u["id"]: u for u in table("units")}
WEAPONS = {w["id"]: w for w in table("weapons")}
ABILITIES = {a["id"]: a for a in table("abilities")}
DAMAGE = {d["type"]: d for d in table("damage")}
EFFECTS = {e["id"]: e for e in table("effects")}
UPGRADES = {u["id"]: u for u in table("upgrades")}
POWERS = {p["id"]: p for p in table("powers")}
SAYS = short_words()


def paged(unit):
    return unit["id"] not in WITHOUT and unit["role"] != "isle"


PAGES = {}  # title: text. Filled by wiki_pages.py
TITLES = {u["name"]: u["id"] for u in UNITS.values() if paged(u)}
OTHERS = set()  # the titles of all other pages


def slug(title):
    return title.replace(" ", "-")


def to(title, text=None):
    """A link to a page, for Markdown."""
    if title not in TITLES and title not in OTHERS:
        problems.append(f"a link to {title}, and there is no such page")
        return text or title
    return f"[{text or title}]({slug(title)})"


def html(title, text=None):
    """The same inside a table of HTML."""
    if title not in TITLES and title not in OTHERS:
        problems.append(f"a link to {title}, and there is no such page")
        return text or title
    return f'<a href="{slug(title)}">{text or title}</a>'


def number(value):
    return f"{int(value):,}"


def seconds(ms):
    s = int(ms) / 1000
    return f"{s:g} s" if s < 120 or s % 60 else f"{s / 60:g} minutes"


def speed(unit):
    return f"{int(unit['speed_mm_s']) / 1000:g} m/s" if int(unit["speed_mm_s"]) else "—"


def fact(name):
    """{halberd.range}: a number of the tables inside a text."""
    who, _, what = name.partition(".")
    if who in UNITS:
        unit = UNITS[who]
        if what in ("cost", "health"):
            return number(unit[what])
        if what == "sight":
            return f"{unit['sight_m']} m"
        if what == "speed":
            return speed(unit)
        if what == "income":
            return f"{number(unit['income'])} a minute"
        if what == "time":
            return seconds(unit["build_ms"])
        if what in ("range", "range2") and unit["weapon" + what[5:]]:
            return WEAPONS[unit["weapon" + what[5:]]]["range_m"] + " m"
        if what == "warning" and who in POWERS:
            return f"{int(POWERS[who]['warning_ms']) // 1000}"
        if what == "longrange" and unit["ability"]:
            return f"{int(WEAPONS[unit['weapon']]['range_m']) * int(ABILITIES[unit['ability']]['range']) // 100} m"
        trait = re.search(rf"(?:^| ){re.escape(what)}=(?:[a-z-]+:)?(\d+)", unit["traits"])
        if trait:
            return trait[1]
    problems.append(f"{{{name}}} is no number of the tables")
    return "?"


def polish(text):
    text = re.sub(r"\{([a-z0-9-]+\.[a-z0-9_]+)\}", lambda m: fact(m[1]), text)
    return re.sub(r"\[\[([^\]|]+)(?:\|([^\]|]+))?\]\]", lambda m: to(m[1], m[2]), text)


def words(name, wanted=()):
    """What a person wrote: the part before the first heading as '', and each heading with its text."""
    path = WORDS / f"{name}.md"
    if not path.exists():
        problems.append(f"wiki/words/{name}.md is missing")
        return {}
    parts, now = {"": []}, ""
    for line in path.read_text(encoding="utf8").splitlines():
        if line.startswith("## "):
            now = line[3:].strip()
            parts[now] = []
        else:
            parts[now].append(line)
    parts = {k: polish("\n".join(v).strip()) for k, v in parts.items()}
    for section in wanted:
        if not parts.get(section):
            problems.append(f"wiki/words/{name}.md has no '{section}'")
    return parts


def image(name, needed=True):
    if (IMAGES / name).exists():
        return True
    if needed:
        problems.append(f"wiki/images/{name} is missing")
    return False


def picture(name, about, needed=True):
    return f"![{about}](images/{name})" if image(name, needed) else ""


def borrow(source, name):
    """Copies a picture of the game to the wiki."""
    source, target = ASSETS / source, IMAGES / name
    if source.exists() and (not target.exists() or target.read_bytes() != source.read_bytes()):
        IMAGES.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
    return image(name)


def portrait(unit):
    borrow(f"portraits/{unit['model']}.webp", f"card-{unit['id']}.webp")
    return f"images/card-{unit['id']}.webp"


def write():
    import wiki_pages
    wiki_pages.make()
    return {f"{slug(title)}.md": text.rstrip() + "\n" for title, text in PAGES.items()}


def main():
    pages, looks = write(), "--check" in sys.argv
    for name, text in pages.items():
        path = WIKI / name
        if looks:
            if not path.exists() or path.read_text(encoding="utf8") != text:
                problems.append(f"wiki/{name} is old: python3 tools/wiki.py")
        else:
            path.write_text(text, encoding="utf8")
    for path in WIKI.glob("*.md"):
        if path.name not in pages:
            if looks:
                problems.append(f"wiki/{path.name} belongs to nothing")
            else:
                path.unlink()
    used = set(re.findall(r"images/([\w.-]+)", "\n".join(pages.values())))
    problems.extend(f"wiki/images/{name} is missing" for name in used if not (IMAGES / name).exists())
    problems.extend(f"wiki/images/{p.name} is used nowhere" for p in sorted(IMAGES.glob("*")) if p.name not in used and p.name != "first.jpg")
    if looks:
        import wiki_style
        problems.extend(wiki_style.look(WORDS))
    found = list(dict.fromkeys(problems))
    print(f"wiki: {len(pages)} pages, {sum(p.stat().st_size for p in IMAGES.glob('*')) / 1e6:.0f} MB of pictures, {len(found)} problems")
    return found


if __name__ == "__main__":
    import wiki  # the same module that wiki_pages.py fills
    found = wiki.main()
    print("\n".join(found[:400]))
    sys.exit(1 if "--check" in sys.argv and found else 0)
