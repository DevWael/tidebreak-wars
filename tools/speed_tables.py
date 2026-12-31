#!/usr/bin/env python3
"""Lays the tables of several speed test reports side by side: what each part of the picture costs in each version.
  tools/speed_tables.py REPORT.txt [REPORT.txt ...]      a report is what the speed test copies (user://speed-test.txt)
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
