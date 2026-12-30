#!/usr/bin/env python3
"""Draws what fresh judges get: python3 sample.py LANGUAGE ROUND FOLDER. Writes lines.txt (120 rows of all groups with the people), blind.txt (24 people, three lines each, no names) and answers.txt."""
import random, sys
from pathlib import Path
from build import Language

name, number, folder = sys.argv[1], int(sys.argv[2]), Path(sys.argv[3]); folder.mkdir(parents=True, exist_ok=True)
l = Language(name); got, _ = l.rows(); cast = l.people(); dice = random.Random(f"{name} {number}"); by = {k: [n for n in l.game if n[0] == k and n in got] for k in "avem"}
text = ["# file | words on the screen | said (= the same) | moment | feeling | to | loud | speed | hit | spare | longest seconds | play. Lines of the story stand with the line before them in brackets"]; order = [n for n in l.game if n in got]
for k, many in dict(a=42, v=36, e=8, m=34).items():
    for n in sorted(dice.sample(by[k], many), key=order.index):
        p = l.game[n]["who"]; text.append(f"\n({p}: {cast[p][0]}; {cast[p][1]}. {cast[p][2]})")
        if k == "m" and order[order.index(n) - 1].split("_")[1] == n.split("_")[1]: b = order[order.index(n) - 1]; text.append(f"(before, {l.game[b]['who']}: {got[b]['words']})")
        text.append(l.row(n, got[n]))
(folder / "lines.txt").write_text("\n".join(text) + "\n", encoding="utf-8")
people = dice.sample([p for p in cast if p != "machine-eleven" and not p.startswith("commander") and any(l.game[n]["who"] == p for n in got)], 24); blind, answers = ["# The people"] + [f"{p} | {cast[p][0]} | {cast[p][2]}" for p in sorted(people)] + ["", "# Who says these three lines? Each person once"], []
for i, p in enumerate(dice.sample(people, 24), 1):
    own = [got[n]["words"] for n in got if l.game[n]["who"] == p]; blind.append(f"{i}: " + " / ".join(dice.sample(own, min(3, len(own))))); answers.append(f"{i} {p}")
(folder / "blind.txt").write_text("\n".join(blind) + "\n", encoding="utf-8"); (folder / "answers.txt").write_text("\n".join(answers) + "\n", encoding="utf-8")
print(f"{folder}: {len(text)} rows of text")
