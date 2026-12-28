#!/usr/bin/env python3
"""Writes the lines of the missions for the sound agent: later/missions.md to read, later/missions.csv for a script.

  python3 missions.py          reads data/missions/*.json, data/sharp/*.json and game/languages/*.json
  python3 missions.py check    only says whether both are up to date

A file is called m_MISSION_briefingN or m_MISSION_EVENTN, where N is the place of the line in its list, from 0: the game looks for these names."""
import csv
import io
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SPEAKERS = {
    "usa": ("commander-usa", "Loretta Tarbrook"),
    "egypt": ("commander-egypt", "Hatem Elgisrawy"),
    "russia": ("commander-russia", "Gleb Zalivnov"),
    "germany": ("commander-germany", "Henning Brinkwerth"),
    "north-korea": ("commander-north-korea", "Ryu Hae-sol"),
    "france": ("commander-france", "Solène Courvallon"),
    "pakistan": ("commander-pakistan", "Sarmad Tanoli"),
    "ukraine": ("commander-ukraine", "Nazar Stepovenko"),
    "nine": ("machine-nine", "Station Nine"),
    "ten": ("machine-ten", "Station Ten"),
    "eleven": ("machine-eleven", "Station Eleven"),
}
NINE = ("A machine under the sea, built in 1961 and never relieved. A clear, even, friendly voice of medium height, like the announcer of an old railway station "
        "who has said the same words for seventy years. Endlessly polite. It never threatens and never raises its voice, whatever explodes. A little echo of a large "
        "empty room, and before the first word the soft click of a loudspeaker. It has no country and no accent.")

TEN = ("The new model of the same machine, switched on for the first time. The same loudspeaker, but a young, bright, quick voice, a little too loud, full of joy about everything. "
       "It wants to do it right so much that it stumbles over its words now and then. It is never mean and never sad for long. After \"Did I do well?\" it waits, and one hears that it waits.")

ELEVEN = ("A lighthouse that walks, built in 1962 and forgotten. It has no words, only light, and what it says is a row of short and long tones: four short, three long, two long, one short. "
          "That is HOME in Morse code. A deep, warm, round tone like a ship's horn far away over water at night, never a beep. The same row every time, but how it sounds is in the column How: afraid, tired, glad. One point is 0.17 s, a line is three points, and the pause between two letters is three points too: the whole row lasts six seconds, and the picture blinks in this time.")


def lines():
    for file in [*sorted((ROOT / "data/missions").glob("*.json")), *sorted((ROOT / "data/sharp").glob("*.json"))]:
        plan = json.loads(file.read_text(encoding="utf-8"))
        for n, line in enumerate(plan["briefing"]):
            yield plan, f"m_{plan['id']}_briefing{n}", line["who"], line["mood"], line["text"]
        for event in plan["events"]:
            for n, deed in enumerate(event["do"]):
                if "say" in deed:
                    yield plan, f"m_{plan['id']}_{event['id']}{n}", deed["say"], deed["mood"], deed["text"]


def table(code):
    return {key: text for part in json.loads((ROOT / f"game/languages/{code}.json").read_text(encoding="utf-8")).values() for key, text in part.items()}


arabic, spoken = table("ar"), list(lines())
sheet = io.StringIO()
rows = csv.writer(sheet, lineterminator="\n")
rows.writerow(["file", "speaker", "mood", "english", "arabic"])
for _, name, who, mood, text in spoken:
    rows.writerow([name, SPEAKERS[who][0], mood, text, arabic.get(text, "")])

page = ["# The lines of the missions", "", "Written by `missions.py`; do not change it by hand. The same as a table for a script: `missions.csv`.", "",
        f"{len(spoken)} lines, in the order in which they are heard. Nobody has spoken them yet: the game shows them as text. When a file with the name is there, it is heard too, and nothing else has to be done.", "",
        "The commanders are the people of `people.txt`, with the voices they have already. In the missions they talk to a partner whom they like: closer and more relaxed than as an opponent. New are three voices:", "", f"- **machine-nine**: {NINE}", f"- **machine-ten**: {TEN}", f"- **machine-eleven**: {ELEVEN}"]
shown = None
for plan, name, who, mood, text in spoken:
    if plan["id"] != shown:
        shown = plan["id"]
        page += ["", f"## {plan['title']}", "", "| File | Who | How | English | Arabic |", "|---|---|---|---|---|"]
    page.append(f"| `{name}` | {SPEAKERS[who][1]} | {mood} | {text} | {arabic.get(text, '')} |")

old = 0
for file, text in ((HERE / "later/missions.md", "\n".join(page) + "\n"), (HERE / "later/missions.csv", sheet.getvalue())):
    if sys.argv[1:] == ["check"]:
        old += not file.exists() or file.read_text(encoding="utf-8") != text
    else:
        file.write_text(text, encoding="utf-8")
if old:
    sys.exit("The list of the lines of the missions is old: python3 tools/sounds/voices/missions.py")
