#!/usr/bin/env python3
"""Lays the tables of several speed test reports side by side: what each part of the picture costs in each version.
  tools/speed_tables.py REPORT.txt [REPORT.txt ...]      a report is what the speed test copies (user://speed-test.txt)
  tools/speed_tables.py --short REPORT.txt                 what it found, in three lines
  tools/speed_tables.py --ways NOW.txt ROUND.txt GATHER.txt  which way to draw was the fastest
It says so when two tables were not measured at the same picture: then their numbers cannot be compared."""
import re
import sys


def table(path):
    """The heading and the costs of the last table in a report."""
    found = None
    for line in open(path, encoding="utf-8"):
        head = re.match(r"TABLE (\d+) · version (\S+) · (.*?) · (.*)", line.strip())
        if head:
            found = {"edition": head[1], "version": head[2], "picture": head[3], "unit": head[4], "rows": {}}
        elif found and (row := re.match(r"  (\S.*?)\s{2,}(-?[\d.]+)\s+(-?[\d.]+)\s+(-?[\d.]+)\s+(\?|[\d.]+)", line)):
            found["rows"][row[1]] = float(row[4])
        elif found and (whole := re.match(r"  the whole picture\s+([\d.]+)", line)):
            found["rows"]["the whole picture"] = float(whole[1])
    if not found:
        sys.exit(f"{path} has no table: it is of a version before 0.29, or the test was stopped")
    return found


if len(sys.argv) < 2:
    sys.exit(__doc__)
if sys.argv[1] == "--short":
    one, text = table(sys.argv[2]), open(sys.argv[2], encoding="utf-8").read()
    rows, saved = one["rows"], ("a sky nobody sees", "the world behind panels", "units that can dissolve")
    whole = rows.pop("the whole picture", 0)
    same = one["picture"].startswith("High") and re.search(r" x 1440\b", one["picture"])
    print(f"1. {whole:.1f} ms for a picture: " + (f"High with 1440 lines. It was 28; the goal is below 17. {'REACHED' if whole < 17 else 'NOT REACHED'}." if same else "NOT at High with 1440 lines, so it says nothing about the goal.") + f" {one['picture']}, {one['unit']}, version {one['version']}")
    dear = sorted((r for r in rows.items() if r[0] not in saved + ("half of the points", "ambient shading")), key=lambda r: -r[1])[:4]
    print("2. What costs most: " + ", ".join(f"{name} {cost:.1f} ms" for name, cost in dear))
    kept = [f"{name} {rows[name]:.1f} ms" for name in saved if name in rows]
    battle = re.search(r"^(PASS|CLOSE|FAIL).*?average (\d+) fps.*?slowest 1% (\d+) fps", text, re.M)
    print("3. Left out now, and what it would cost: " + (", ".join(kept) or "not measured") + (f". A battle at the best picture: {battle[2]} fps, slowest 1% {battle[3]}" if battle else ""))
    sys.exit()
if sys.argv[1] == "--ways":
    names, took = ("as now", "everything in one round", "gathered over several pictures"), {}
    for name, path in zip(names, sys.argv[2:]):
        try: one = table(path)
        except SystemExit: print(f"{name}: no table in {path}, so it does not count"); continue
        if "the whole picture" not in one["rows"]: print(f"{name}: not measured"); continue
        took[name] = one["rows"]["the whole picture"], one["unit"]
        print(f"{name}: {took[name][0]:.1f} {one['unit']}, {one['picture']}")
    if "as now" not in took or len(took) < 2: sys.exit("NOTHING TO COMPARE.")
    if len({unit for _, unit in took.values()}) > 1: sys.exit("NOT MEASURED IN THE SAME WAY: do not compare these numbers.")
    now, best = took["as now"][0], min(took, key=lambda n: took[n][0])
    print("FASTEST: as now." if best == "as now" else f"FASTEST: {best}, {now - took[best][0]:.1f} ms less for each picture than now ({100 * (1 - took[best][0] / now):.0f} %).")
    sys.exit()
all_of = [table(path) for path in sys.argv[1:]]
for one in all_of:
    print(f"{one['version']}: {one['picture']}, {one['unit']}")
if len({(t["edition"], t["picture"], t["unit"]) for t in all_of}) > 1:
    print("NOT THE SAME PICTURE: do not compare these numbers.")
names = list(dict.fromkeys(name for t in all_of for name in t["rows"]))
print(f"{'':26}" + "".join(f"{t['version']:>10}" for t in all_of) + ("    change" if len(all_of) > 1 else ""))
for name in names:
    costs = [t["rows"].get(name) for t in all_of]
    change = f"{costs[-1] - costs[0]:+10.2f}" if len(costs) > 1 and None not in (costs[0], costs[-1]) else ""
    print(f"{name:26}" + "".join(f"{'-' if c is None else f'{c:.2f}':>10}" for c in costs) + change)
