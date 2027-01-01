#!/usr/bin/env python3
"""Gives vehicles parts that move by themselves: hatches that open, drums that turn, blades that come down. docs/alive.md.

    python3 tools/blender/limbs.py [NAME ...]      without a name all of LIMBS. Only needs numpy. Afterwards import the project once
    python3 tools/blender/limbs.py --list NAME     the pieces of a model, to find the box around a new one

Like rolls.py it writes into the finished file which corners belong together, and no model has to be made again. Run it after rolls.py, not before.
UV2.x of a corner: 110 + n for limb n on the hull, 120 + n on the turret. game/UnitModels.Limbs.cs gets the hinges.
A limb is every piece that lies wholly in one of its boxes. Lengths are in m of the file, +Z is ahead, +X is left.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from rolls import ROOT, UNITS, pieces, read  # noqa: E402

TABLE = ROOT / "game/UnitModels.Limbs.cs"
HATCH, TURN, TOOL, HEAD = 0, 1, 2, 3
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
# name: [([(box from, box to), ...], hinge, around, how far in degrees, what moves it), ...], where somebody looks out or None (without a lid that opens, Crew.cs puts one there), where the engine breathes out: [(place, way), ...]
UP, BACK, OUT = (0, 1, -0.15), (0, 0.25, -1), (-0.8, 0.1, -0.5)


def hatch(x0, y0, z0, x1, y1, z1, pipes=(), more=(), aside=0.0):
    """A lid of the kit (its own box), with its handle and its hinge behind it, and somebody who looks out of it. aside: how far he stands from its middle, where a hull is too narrow below."""
    x, z = (x0 + x1) / 2, (z0 + z1) / 2
    return ([([((x0 - 0.02, y0 - 0.02, z0 - 0.10), (x1 + 0.02, y1 + 0.07, z1 + 0.02))], (x, y0 + 0.03, z0 - 0.02), X, -104, HATCH), *more], (x + aside, y0 + 0.02, z), list(pipes))


def stacks(x, y, z, way=UP):
    return [((-x, y, z), way), ((x, y, z), way)]


LIMBS = {
    # The tanks, transports, trucks and bases that one meets most.
    "halberd": hatch(-1.04, 2.66, -0.70, -0.36, 2.78, -0.02, stacks(1.02, 1.30, -4.45, BACK)),
    "bulwark": hatch(0.38, 3.22, -0.76, 1.06, 3.34, -0.08, stacks(1.0, 3.12, -3.86)),
    "gold-runner": ([([((-1.80, 0.05, 3.42), (1.80, 1.10, 4.35)), ((1.55, 0.30, 0.80), (1.80, 1.80, 3.90)), ((-1.80, 0.30, 0.80), (-1.55, 1.80, 3.90))], (0, 1.52, 1.0), X, -21, TOOL)], (0.40, 2.73, 1.32), [((-1.5, 0.52, 0.30), OUT)]),
    "gold-crawler": ([([((-1.64, 0.02, 2.70), (1.64, 1.98, 4.66))], (0, 1.0, 3.68), X, 360, TURN)], None, [((-1.52, 3.34, 0.92), UP)]),
    "base-carrier": hatch(-0.11, 5.03, 4.66, 0.61, 5.14, 5.38, stacks(2.78, 3.92, -6.02)),
    "crawling-bastion": ([], (0, 6.31, 3.62), stacks(1.15, 6.44, -6.15)),
    "mule": hatch(-0.95, 2.72, 0.43, -0.37, 2.84, 1.01, stacks(0.80, 3.64, -3.38), aside=0.13),
    "skiff-lancer": hatch(-0.25, 1.76, -0.67, 0.25, 1.88, -0.17),
    "lightkeeper": hatch(-0.85, 2.18, 1.11, -0.27, 2.30, 1.69),
    "thunderhead": ([([((-1.42, 1.45, -3.75), (1.42, 4.2, 1.20))], (0, 1.74, -3.05), X, -38, TOOL), ([((1.40, 1.55, -1.985), (1.60, 2.30, 0.45)), ((-1.60, 1.55, -1.985), (-1.40, 2.30, 0.45))], (0, 1.66, -1.90), X, -52, TOOL)], (-0.40, 2.91, 1.75), stacks(0.98, 3.38, 1.10)),
    "static": hatch(-0.30, 2.77, 0.76, 0.30, 2.88, 1.36, stacks(1.18, 3.04, 0.24)),
    # And those of single countries and of the great arsenal.
    "panther": hatch(-0.88, 2.52, -1.18, -0.32, 2.63, -0.62, stacks(0.76, 1.35, -3.82, BACK)),
    "markhor": ([], (0.78, 3.57, -2.42), []),
    "steppe-raider": ([], (0, 1.92, 0.13), []),
    "furnace": hatch(-0.82, 1.61, 1.03, -0.28, 1.73, 1.57, stacks(1.30, 2.64, -3.42)),
    "crossing-rig": ([([((-1.55, 3.38, -5.10), (-0.34, 4.65, 2.02)), ((-1.40, 2.64, 0.15), (-0.95, 4.10, 1.40))], (-1.20, 3.40, 1.62), Y, -34, TOOL)], None, []),
    "carrier-hunter": ([], None, stacks(1.36, 2.64, 3.10)),
    "drone-truck": ([([((-1.34, 3.10, -4.26), (1.34, 3.90, -1.90))], (0, 3.14, -4.10), X, -17, TOOL)], (0.45, 2.44, 1.20), stacks(1.10, 2.88, 0.46)),
    "indus": hatch(0.03, 2.99, -1.13, 0.57, 3.11, -0.59),
    "longhorn": hatch(0.19, 2.58, -1.57, 0.73, 2.69, -1.03),
    "refractor": hatch(0.09, 2.38, 1.83, 0.63, 2.49, 2.37),
    "mirror-tank": ([], None, stacks(1.44, 2.48, -3.62)),
    "icebreaker": ([], None, [((0, 5.46, -2.12), UP)]),
    "colossus": ([], None, [((0, 7.32, -4.1), UP), ((0, 7.32, -2.7), UP)]),
    "workshop-walker": ([([((-0.50, 4.50, 1.00), (0.50, 6.30, 3.80))], (0, 6.0, 1.34), X, 27, TOOL)], None, [((0.98, 4.78, -1.9), UP)]),
    "wagon-fort": hatch(-0.06, 4.64, 0.00, 0.38, 4.74, 0.43, [((0.98, 4.34, -1.30), UP)]),
    "cuirassier": hatch(0.20, 2.78, -0.58, 0.70, 2.90, -0.10),
    "turtle": ([([((-1.10, 0.90, 3.52), (1.10, 2.46, 5.60))], (0, 1.5, 3.45), Y, 24, HEAD)], None, [((0, 1.50, 5.30), (0, 0.25, 1))]),
}


def tag(name):
    blob, levels = read(UNITS / f"{name}.glb")
    limbs = LIMBS[name][0]
    count = [[0] * len(levels) for _ in limbs]
    for level, (place, extra, faces) in enumerate(levels):
        old = extra[:, 0] > 109.5
        extra[old, 0] = np.where(extra[old, 0] < 119.5, 0, 1)     # as it was before this tool
        for p, _ in pieces(place, faces):
            low, high, own = place[p].min(0), place[p].max(0), extra[p, 0]
            if own.max() > 1.5 or own.min() != own.max():
                continue
            for n, (boxes, *_rest) in enumerate(limbs):
                if any((low >= np.array(a) - 0.005).all() and (high <= np.array(b) + 0.005).all() for a, b in boxes):
                    extra[p, 0] = (120 if own.max() > 0.5 else 110) + n
                    count[n][level] += 1
                    break
    (UNITS / f"{name}.glb").write_bytes(blob)
    print(f"{name:18}", "; ".join(f"limb {n}: {c} pieces in each level" for n, c in enumerate(count)))


def number(v):
    text = f"{v:.3f}".rstrip("0").rstrip(".")
    return ("0" if text == "-0" else text) + ("f" if "." in text else "")


def table():
    lines = []
    for name, (limbs, looks, pipes) in sorted(LIMBS.items()):
        made = ", ".join(f"new(new({', '.join(map(number, hinge))}), new({', '.join(map(number, way))}), {number(np.radians(far))}, {drive})" for _, hinge, way, far, drive in limbs)
        vector = lambda v: f"new({', '.join(map(number, v))})"
        lines.append(f'        ["{name}"] = new([{made}], {"null" if looks is None else "new(" + ", ".join(map(number, looks)) + ")"}, [{", ".join(f"new({vector(a)}, {vector(b)})" for a, b in pipes)}]),')
    TABLE.write_text("""using Godot;

namespace TidebreakWars.Game;

// Written by tools/blender/limbs.py. Do not change it by hand.
public partial class UnitModels
{
    private static readonly Dictionary<string, Limbs> _limbs = new()
    {
""" + "\n".join(lines) + "\n    };\n}\n", encoding="utf-8")


def show(name):
    _, levels = read(UNITS / f"{name}.glb")
    place, extra, faces = levels[0]
    rows = [(extra[p, 0].max(), place[p].min(0), place[p].max(0), area) for p, area in pieces(place, faces)]
    for own, low, high, area in sorted((r for r in rows if not 19.5 < r[0] < 51), key=lambda r: (r[0], -r[3])):
        print(f"{own:5.1f}  x {low[0]:6.2f} {high[0]:6.2f}   y {low[1]:6.2f} {high[1]:6.2f}   z {low[2]:6.2f} {high[2]:6.2f}   {area:6.2f} m2")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--list"]:
        show(sys.argv[2])
    else:
        for one in sys.argv[1:] or LIMBS:
            tag(one)
        table()
