#!/usr/bin/env python3
"""The tables of docs/fair-countries.md from the rows that "SpeedTest fair" writes.

    tools/fair.py FILE [FILE ...]                  countries, coasts, start places, how the matches go, the big weapons
    tools/fair.py FILE --units [country]           what each type costs its owners and what it destroys
    tools/fair.py FILE --against OTHER             the same numbers of two counts beside each other

A match without an end counts for whoever is clearly ahead, and half for each when nobody is.
"""
import collections, math, statistics, sys

NATO = ["usa", "france", "germany", "pakistan", "ukraine"]
SOVIET = ["russia", "china", "egypt", "north-korea", "iran"]
SMALL = {"Wadden Sea", "White Sea", "Nile Delta", "Strait of Malacca"}
CLEAR = 1.25  # so much more, in army and buildings, is clearly ahead


class Match:
    def __init__(self, line):
        f = line.rstrip("\n").split("\t")
        self.level, self.map, self.seed = f[0], f[1], int(f[2])
        self.start, self.country = (int(f[3]), int(f[4])), (f[5], f[6])
        self.winner, self.minutes = int(f[7]), int(f[8]) / 60
        self.course = [[int(x) for x in part.split("/")] for part in f[9].split(";") if part]
        self.big = [(int(a), b, *map(int, rest)) for a, b, *rest in (x.split(":") for x in f[10].split())]
        self.kinds = [(int(a), b, *map(int, rest)) for a, b, *rest in (x.split(":") for x in f[11].split())] if len(f) > 11 else []
        self.nato = 0 if self.country[0] in NATO else 1
        self.open = self.winner < 0
        ahead = self.ahead(self.course[-1]) if self.course else 0
        self.points = [float(self.winner == 0), float(self.winner == 1)] if not self.open else [0.5 + ahead / 2, 0.5 - ahead / 2]

    @staticmethod
    def worth(c, p): return c[4 * p] + c[4 * p + 1] * 0.5
    @classmethod
    def ahead(cls, c):
        a, b = cls.worth(c, 0), cls.worth(c, 1)
        return 1 if a > b * CLEAR else -1 if b > a * CLEAR else 0
    def leads(self):
        """Who led by ten in a hundred, one after the other."""
        row = []
        for c in self.course[3:]:
            a, b = self.worth(c, 0), self.worth(c, 1)
            who = 0 if a > b * 1.1 else 1 if b > a * 1.1 else None
            if who is not None and (not row or row[-1] != who): row.append(who)
        return row
    def decided(self):
        """The minute from which the winner was clearly ahead until the end, or None."""
        if self.open: return None
        want, at = 1 if self.winner == 0 else -1, len(self.course)
        while at > 0 and self.ahead(self.course[at - 1]) == want: at -= 1
        return at + 1


def read(files):
    return [Match(l) for f in files for l in open(f) if l.count("\t") >= 10]


def share(points):
    points = list(points); n = len(points)
    return (100 * sum(points) / n if n else float("nan"), n)


def show(points, low, high):
    p, n = share(points)
    if not n: return "-"
    return f"{'' if low <= p <= high else '**'}{p:.0f}{'' if low <= p <= high else '**'} ({n})"


def table(head, rows):
    print("| " + " | ".join(head) + " |"); print("|" + " --- |" * len(head))
    for r in rows: print("| " + " | ".join(str(x) for x in r) + " |")
    print()


def countries(ms, groups):
    def of(ms, c): return [m.points[m.country.index(c)] for m in ms if c in m.country]
    table(["Country"] + [g for g, _ in groups], [[c] + [show(of(s, c), 42, 58) for _, s in groups] for c in NATO + SOVIET])


def main(args):
    files = []
    while args and not args[0].startswith("--"): files.append(args.pop(0))
    ms = read(files)
    if "--level" in args: ms = [m for m in ms if m.level == args[args.index("--level") + 1]]
    if "--map" in args: ms = [m for m in ms if m.map in args[args.index("--map") + 1].split(",")]
    levels = [l for l in ("Easy", "Medium", "Hard", "Admiral") if any(m.level == l for m in ms)]
    maps = sorted({m.map for m in ms}, key=lambda m: (m in SMALL, m))
    if "--units" in args:
        at = args.index("--units"); return units(ms, args[at + 1] if len(args) > at + 1 and not args[at + 1].startswith("--") else None)
    if "--pairs" in args:
        for l in levels: table([l] + SOVIET, [[n] + [show([m.points[m.nato] for m in ms if m.level == l and n in m.country and s in m.country], 30, 70) for s in SOVIET] for n in NATO])
        return
    if "--course" in args: return course(ms, levels, maps)
    print(f"{len(ms)} matches, seeds {min(m.seed for m in ms)} to {max(m.seed for m in ms)}. In percent, in brackets the matches.\n")
    nato = lambda s: [m.points[m.nato] for m in s]
    table(["NATO wins"] + levels, [[c] + [show(nato([m for m in ms if m.level == l and m.map == c]), 45, 55) for l in levels] for c in maps] + [["**All**"] + [show(nato([m for m in ms if m.level == l]), 45, 55) for l in levels]])
    sizes = [("large" if s else "small", [m for m in ms if (m.map not in SMALL) == s]) for s in (True, False)]
    countries(ms, [(f"{l}, {name}", [m for m in s if m.level == l]) for l in levels for name, s in sizes if s])
    rows = []
    for c in maps:
        for pair in sorted({tuple(sorted(m.start)) for m in ms if m.map == c}):
            here = [m for m in ms if m.map == c and tuple(sorted(m.start)) == pair]
            rows.append([c, f"{pair[0]} against {pair[1]}"] + [show([m.points[m.start.index(pair[0])] for m in here if m.level == l], 45, 55) for l in levels] + [show([m.points[m.start.index(pair[0])] for m in here], 45, 55)])
    table(["Coast", "The first of two places wins"] + levels + ["Both"], rows)
    rows = []
    for l in levels:
        for c in maps + ["All"]:
            s = [m for m in ms if m.level == l and c in (m.map, "All")]
            if not s: continue
            d = [m.decided() for m in s if not m.open]
            rows.append([l, c, f"{statistics.median(m.minutes for m in s):.0f}", f"{100 * sum(m.open for m in s) / len(s):.0f}", f"{statistics.mean(max(0, len(m.leads()) - 1) for m in s):.1f}",
                f"{100 * sum(m.minutes < 10 for m in s) / len(s):.0f}", f"{100 * sum(x <= 10 for x in d) / max(1, len(d)):.0f}", f"{100 * sum(not m.open and bool(m.leads()) and m.leads()[0] != m.winner for m in s) / len(s):.0f}"])
    table(["Level", "Coast", "Minutes, half of them", "No end %", "The lead changes", "Over before minute 10 %", "Decided before minute 10 %", "Won from behind %"], rows)
    rows = []
    for l in levels:
        s = [m for m in ms if m.level == l]
        for c in NATO + SOVIET:
            here = [(m, [b for b in m.big if m.country[b[0]] == c]) for m in s if c in m.country]
            long = [(m, b) for m, b in here if m.minutes >= 20]
            own = [[x for x in b if x[1] != "missile-silo"] for _, b in long]
            any_ = sum(any(x[5] for x in b) for _, b in long)
            own_ = sum(any(x[5] for x in b) for b in own)
            rows.append([l, c, len(here), len(long), sum(bool(b) for _, b in long), sum(any(x[3] for x in b) for _, b in long), any_, sum(bool(b) for b in own), sum(any(x[3] for x in b) for b in own), own_, sum(x[5] for b in own for x in b), sum(x[4] for b in own for x in b) // max(1, sum(any(x[3] for x in b) for b in own))])
    table(["Level", "Country", "Matches", "Of 20 minutes or more", "has a big weapon", "ready", "fired", "has its own", "ready", "fired", "shots", "seconds it waits ready"], rows)


def units(ms, only):
    sums = collections.defaultdict(lambda: [0] * 6)
    sides = collections.Counter()
    for m in ms:
        for c in m.country: sides[c] += 1
        for p, t, built, spent, lost, destroyed in m.kinds:
            c = m.country[p]
            if only and c != only: continue
            s = sums[t]; s[0] += built > 0; s[1] += built; s[2] += spent; s[3] += lost; s[4] += destroyed
    whole = sum(s[2] for s in sums.values())
    n = sides[only] if only else sum(sides.values())
    table(["Type", "in % of matches", "each", "% of money", "destroyed for 100 paid", "for 100 lost"], [[t, f"{100 * s[0] / n:.0f}", f"{s[1] / max(1, s[0]):.1f}", f"{100 * s[2] / whole:.1f}", f"{100 * s[4] / max(1, s[2]):.0f}", f"{100 * s[4] / max(1, s[3]):.0f}"] for t, s in sorted(sums.items(), key=lambda x: -x[1][2])[:60]])


def course(ms, levels, maps):
    """What NATO and the Soviet side have on average, and the winner and the loser."""
    for l in levels:
        rows = []
        for minute in (3, 5, 7, 9, 11, 13, 15, 18, 21, 25):
            s = [(m, m.course[minute - 1]) for m in ms if m.level == l and len(m.course) >= minute]
            if len(s) < 10: continue
            mean = lambda of: statistics.mean(of(m, c) for m, c in s)
            rows.append([minute, len(s)] + [f"{mean(lambda m, c: c[4 * m.nato + k]):.0f} / {mean(lambda m, c: c[4 * (1 - m.nato) + k]):.0f}" for k in (0, 1, 2)] + [f"{mean(lambda m, c: c[4 * m.nato + 3]):.1f} / {mean(lambda m, c: c[4 * (1 - m.nato) + 3]):.1f}"])
        table([f"{l}, minute", "matches", "army, NATO / Soviet", "buildings", "income", "extractors"], rows)


if __name__ == "__main__": main(sys.argv[1:])
