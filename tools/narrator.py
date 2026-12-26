#!/usr/bin/env python3
"""Counts how much the narrator says in whole matches of computers. Build and import the game first.
   tools/narrator.py [MATCHES] [vents|teams] [few]      about half a minute for each match, four at the same time
A grave minute has a line that is grave or stands higher, except the sea that turns; all others are normal minutes."""
import collections, os, statistics, subprocess, sys

words = [w for w in sys.argv[1:] if not w.isdigit()]
count = next((int(w) for w in sys.argv[1:] if w.isdigit()), 12)
game = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game")
jobs = min(4, count)
runs = [subprocess.Popen([os.environ["GODOT"], "--headless", "--path", game, "--", "--narrator=" + ",".join([str(n * count // jobs), str((n + 1) * count // jobs - n * count // jobs), *words])],
                         stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True) for n in range(jobs)]
matches = []
for run in runs:
    for line in run.communicate()[0].splitlines():
        part = line.split()
        if line.startswith("MATCH "):
            matches.append(dict(own=part[2], seconds=int(part[4]), together=int(part[5]), asked=int(part[6]), said=[]))
        elif line.startswith("SAID "):
            matches[-1]["said"].append((float(part[1]), part[2], part[3], part[4]))
        elif line.startswith("FAIL"):
            print(line)
if len(matches) != count or any(r.returncode for r in runs):
    sys.exit(f"only {len(matches)} of {count} matches were played")

normal, grave = [], []
for m in matches:
    for minute in range(m["seconds"] // 60):
        lines = [s for s in m["said"] if minute * 60 <= s[0] < minute * 60 + 60]
        heavy = any(s[1] in ("Grave", "First") for s in lines)
        (grave if heavy else normal).append(sum(s[1] != "Answer" for s in lines))
minutes = sum(m["seconds"] for m in matches) / 60
said = [s for m in matches for s in m["said"]]
print(f"{count} matches{' ' + ' '.join(words) if words else ''}: {minutes / count:.0f} minutes each, {len(said) / count:.0f} lines in a match, {len(said) / minutes:.2f} in a minute; asked for {sum(m['asked'] for m in matches) / minutes:.1f} in a minute")
for name, all in (("normal", normal), ("grave", grave)):
    if all:
        print(f"  {name:6} minutes {len(all):4}: {statistics.mean(all):.2f} lines, at most {max(all)};  " + "  ".join(f"{k}: {v}" for k, v in sorted(collections.Counter(all).items())))
print("  at the same time as a commander:", sum(m["together"] for m in matches), "ticks")
for matter in ("First", "Urgent", "Grave", "News", "Small", "Answer"):
    names = collections.Counter(s[2] for s in said if s[1] == matter)
    print(f"  {matter:6} {sum(names.values()) / minutes:.2f} in a minute  " + "  ".join(f"{k} {v / count:.1f}" for k, v in names.most_common()))
wrong = [s[3] for m in matches for s in m["said"] if not s[3].startswith(f"a_{m['own']}_")]
print("  not in the voice of the country:", " ".join(sorted(set(wrong))) or "none")
