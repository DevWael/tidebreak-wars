#!/usr/bin/env python3
"""Reads what "middle" of the match tool wrote (src/SpeedTest/Middle.cs) and says how the middle of the matches is.

  tools/middle.py FILE.tsv ...             one line for each kind of match, then all together
  tools/middle.py --minutes FILE.tsv ...   what each minute is made of
The numbers are explained in docs/middle-game.md.
"""
import sys
from collections import defaultdict
from statistics import mean, median

PAIRS = "army built away money income cores bases lost fell drowned".split()


def read(files):
    matches = defaultdict(list)
    for name in files:
        for line in open(name):
            w = line.rstrip("\n").split("\t")
            if len(w) < 7:
                continue  # the first line says which match it was
            row = {"t": int(w[4]), "winner": int(w[5]), "phase": w[6]}
            for n, key in enumerate(PAIRS):
                row[key] = (int(w[7 + 2 * n]), int(w[8 + 2 * n]))
            row["shots"], row["vents"], row["places"], row["attack"], row["second"], row["great"] = map(int, w[27:33])
            matches[tuple(w[:4])].append(row)
    return matches


def share(row, side):
    """What a side has of all armies and buildings, in percent."""
    own, all_ = row["army"][side] + row["built"][side], sum(row["army"]) + sum(row["built"])
    return 100 * own / max(1, all_)


def look(rows):
    """What one match says."""
    end, winner = rows[-1]["t"], rows[-1]["winner"]
    out = {"end": end / 60, "open": winner < 0, "attack": rows[-1]["attack"] / 60 if rows[-1]["attack"] > 0 else None,
           "second": rows[-1]["second"] / 60 if rows[-1]["second"] > 0 else None,
           "great": rows[-1]["great"] / 60 if rows[-1]["great"] > 0 else None}
    middle = [r for r in rows if 300 < r["t"] <= 900]
    # A minute without a fight: in two rows less than 300 was lost by everybody together
    minutes = defaultdict(int)
    for r in middle:
        minutes[(r["t"] - 1) // 60] += sum(r["lost"]) + sum(r["fell"]) + sum(r["drowned"])
    out["quiet"] = sum(v < 300 for v in minutes.values()) * 10 / max(1, len(minutes))
    out["idle"] = mean(sum(r["money"]) / len(r["money"]) for r in middle) if middle else 0
    out["drowned"] = sum(sum(r["drowned"]) for r in rows)
    leads = [share(r, 0) >= 50 for r in rows if r["t"] > 240]
    out["turns"] = sum(a != b for a, b in zip(leads, leads[1:]))
    if winner >= 0:
        # Decided: from then on the winner always has two thirds of everything
        at = end
        for r in reversed(rows):
            if share(r, winner) < 66.7:
                break
            at = r["t"]
        out["decided"], out["drags"] = at / 60, (end - at) / 60
        at = end
        for r in reversed(rows):
            if r["army"][winner] < 4 * r["army"][1 - winner]:
                break
            at = r["t"]
        out["beaten"] = (end - at) / 60      # the other one has less than a quarter of the army
        out["behind"] = any(share(r, winner) < 40 for r in rows if r["t"] > 240)
    return out


def tell(name, looks):
    def of(key, how=mean):
        values = [x[key] for x in looks if x.get(key) is not None]
        return f"{how(values):.1f}" if values else "-"
    ended = [x for x in looks if not x["open"]]
    drags = sorted(x["drags"] for x in ended)
    print(f"{name:30} {len(looks):4} | end {of('end')} (mid {of('end', median)}), open {sum(x['open'] for x in looks)} | attack {of('attack', median)} second {of('second', median)} "
          f"great {of('great', median)} | quiet {of('quiet')} of 10, idle {of('idle')} | decided {of('decided')}, drags {of('drags')} (mid {of('drags', median)}, worst tenth {drags[len(drags) * 9 // 10] if drags else 0:.1f}), "
          f"quarter army {of('beaten')} | turns {of('turns')}, won from behind {100 * sum(x['behind'] for x in ended) // max(1, len(ended))}%")


def main():
    words = [w for w in sys.argv[1:] if not w.startswith("--")]
    matches = read(words)
    if "--minutes" in sys.argv:
        by = defaultdict(list)
        for rows in matches.values():
            for r in rows:
                by[(r["t"] - 1) // 60].append(r)
        print("minute rows | army built money income | lost fell | away % | share of the stronger | rows without a loss %")
        for minute in range(0, 40):
            if not by[minute]:
                continue
            rs = by[minute]
            half = lambda key: mean(sum(r[key]) / 2 for r in rs)
            print(f"{minute:3} {len(rs):4} | {half('army'):7.0f} {half('built'):7.0f} {half('money'):6.0f} {half('income'):5.0f} | {2 * half('lost'):6.0f} {2 * half('fell'):6.0f} | "
                  f"{100 * half('away') / max(1, half('army')):3.0f} | {mean(max(share(r, 0), share(r, 1)) for r in rs):3.0f} | {100 * mean(sum(r['lost']) + sum(r['fell']) == 0 for r in rs):3.0f}")
        return
    kinds = defaultdict(list)
    for key, rows in sorted(matches.items()):
        kinds[f"{key[1]} {key[2]} {key[0]}"].append(look(rows))
    for kind, looks in kinds.items():
        tell(kind, looks)
    tell("ALL", [x for looks in kinds.values() for x in looks])


if __name__ == "__main__":
    main()
