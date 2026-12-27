#!/usr/bin/env python3
"""Writes later/missing.md: every line that a language does not have yet, with its words and the reason.

  python3 gaps.py     reads results/LANGUAGE/missing.csv and game/languages/voices/LANGUAGE.json

When a line has arrived, take it out of missing.csv and run this again."""
import csv
import json
import re
from collections import defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
WORDS = HERE.parents[2] / "game/languages/voices"
NAMES = {"en": "English", "ar": "Arabic", "es": "Spanish", "pt": "Portuguese (Brazil)", "tr": "Turkish", "zh": "Chinese", "de": "German",
         "fr": "French", "ru": "Russian", "uk": "Ukrainian", "ko": "Korean", "ja": "Japanese", "fa": "Persian"}
KINDS = {"a": "announcer", "v": "unit", "e": "commander"}
TOTAL = len(json.loads((WORDS / "en.json").read_text(encoding="utf-8")))


def reason(text):
    if "blocked" in text and not text.startswith("Sound blocked"):
        return "unclear, then blocked"
    return "blocked" if "blocked" in text else "failed"


gaps, everywhere = {}, defaultdict(dict)
for folder in sorted((HERE / "results").iterdir(), key=lambda f: list(NAMES).index(f.name)):
    file, lines = folder / "missing.csv", []
    if file.exists():
        with file.open(encoding="utf-8-sig") as rows:
            lines = [(row["file"].removesuffix(".ogg"), reason(row["reason"])) for row in csv.DictReader(rows)]
    gaps[folder.name] = lines
    for name, _ in lines:
        group = re.sub(r"\d+$", "", name)
        everywhere[group][folder.name] = everywhere[group].get(folder.name, 0) + 1

out = ["# Lines that are still missing", "", "Written by `gaps.py`; do not change it by hand.", "",
       "| Language | There | Missing |", "|---|---|---|"]
out += [f"| {NAMES[code]} | {TOTAL - len(lines)} of {TOTAL} | {len(lines)} |" for code, lines in gaps.items()]
out += ["", "**Blocked** means that the sound tool refused the recording. It refuses whole groups, so harmless lines such as \"Low water.\" are among them. **Failed** means that the tool broke off, and the same words can be tried again. What to do with each: `README.md` in this folder.",
        "", "## Missing in more than one language", "", "These are the ones to look at first: one change helps several languages.", "", "| Lines | Languages |", "|---|---|"]
out += [f"| `{group}` | {', '.join(NAMES[c] for c in codes)} |" for group, codes in sorted(everywhere.items(), key=lambda g: (-len(g[1]), g[0])) if len(codes) > 1]
for code, lines in gaps.items():
    if not lines:
        continue
    words, people = json.loads((WORDS / f"{code}.json").read_text(encoding="utf-8")), defaultdict(list)
    for name, why in lines:
        kind, who, _ = name.split("_", 2)
        people[f"{who}, {KINDS[kind]}"].append(f"| `{name}` | {words[name]} | {why} |")
    out += ["", f"## {NAMES[code]}: {len(lines)}"]
    for person, table in people.items():
        out += ["", f"### {person.capitalize()}", "", "| File | Words | Reason |", "|---|---|---|", *table]
(HERE / "later/missing.md").write_text("\n".join(out) + "\n", encoding="utf-8")
print({code: len(lines) for code, lines in gaps.items()})
