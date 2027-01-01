#!/usr/bin/env python3
"""Does every crane, fan, laundry line and worker of a building stand on something? Reads the tables in game/BuildingWork.cs and game/LifeView.Decks.cs and measures the models.
stands.py [--find]     --find also names the nearest place that would do. Run it after a change to a model. It names each one that floats, is sunk in, or has a wall through it, and ends with 1 when there is one."""
import re, sys
from pathlib import Path
import numpy as np
from building_lamps import HERE, read
GAME = HERE.parent.parent
N = r"(-?[\d.]+)f?"
WIDE = {"Crane": 0.6, "Fan": 0.8, "Laundry": 0, "Beacon": 0, "Hand": 0.15}   # half of what touches the ground, in m
TALL = {"Crane": 4.4, "Fan": 0.6, "Laundry": 2.2, "Beacon": 1.3, "Hand": 1.7}
FLOAT, SUNK = 0.30, 0.30

def heights(a, b, c, x, z):
    """All heights at which a line straight down through x, z meets the model."""
    d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
    with np.errstate(divide="ignore", invalid="ignore"):
        u = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
        v = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
    hit = (np.abs(d) > 1e-9) & (u >= 0) & (v >= 0) & (u + v <= 1)
    return np.sort((u * a[:, 1] + v * b[:, 1] + (1 - u - v) * c[:, 1])[hit])

def things():
    for line in (GAME / "BuildingWork.cs").read_text().splitlines():
        if not (m := re.match(r'\s*\["([\w-]+)"\] = \[new\(What', line)): continue
        for what, x, y, z, rest in re.findall(rf"new\(What\.(\w+), new\({N}, {N}, {N}\)([^\[\]]*?)\)(?=, new|\])", line):
            if what in ("Belt", "Piston"): continue   # it lies on a belt that the model has
            turn = re.match(rf", {N}", rest); size = re.search(rf"(?:Size: |, {N}, ){N}", rest)
            yield m[1], what, [np.array([float(x), float(y), float(z)])], float(turn[1]) if turn else 0, float(size[size.lastindex]) if size else 1
    for line in (GAME / "LifeView.Decks.cs").read_text().splitlines():
        if not (m := re.match(r'\s*\["([\w-]+)"\] = \[new\(LifeKind', line)): continue
        for hand in re.findall(rf"LifeKind\.\w+, new\({N}, {N}, {N}\), new\({N}, {N}, {N}\)", line):
            v = np.array(hand, float); a, b = v[:3], v[3:]
            yield m[1], "Hand", [a + (b - a) * t for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / 0.7) + 1))], 0, 1

def judge(model, what, places, turn, size):
    """What is wrong with it: a list of (how much, in words)."""
    half, tall, bad = WIDE[what] * size, TALL[what] * size, []
    feet = [(sx * half, sz * half) for sx in (-1, 1) for sz in (-1, 1)] if half else [(-2.9 * size, 0), (0, 0), (2.9 * size, 0)] if what == "Laundry" else [(0, 0)]
    for p in places:
        for fx, fz in feet:
            x, z = p[0] + fx * np.cos(turn) + fz * np.sin(turn), p[2] + fz * np.cos(turn) - fx * np.sin(turn)
            all_ = heights(*model, x, z)
            below = all_[all_ <= p[1] + SUNK]; above = all_[(all_ > p[1] + SUNK) & (all_ < p[1] + tall)]
            ground = below[-1] if len(below) else 0.0   # the land beside the slab
            if p[1] - ground > FLOAT: bad.append((p[1] - ground, f"{p[1] - ground:.1f} m above what is below it"))
            if len(above): bad.append((above[0] - p[1], f"something {above[0] - p[1]:.1f} m above its foot"))
    if what == "Hand":
        roofed = sum((heights(*model, p[0], p[2]) > p[1] + SUNK).any() for p in places)
        if roofed > len(places) / 3: bad.append((9, "nobody sees him: he is under a roof or inside"))
    return bad

def find(model, what, places, turn, size):
    """The nearest place where all of it stands. A step up or down counts three times a step aside."""
    best = None
    for dx in np.arange(-5, 5.1, 0.5):
        for dz in np.arange(-5, 5.1, 0.5):
            x, z = places[0][0] + dx, places[0][2] + dz
            for y in heights(*model, x, z):
                far = np.hypot(dx, dz) + 3 * abs(y - places[0][1])
                if y < 0.05 or best and far >= best[0]: continue
                moved = [np.array([p[0] + dx, y, p[2] + dz]) for p in places]
                if not judge(model, what, moved, turn, size): best = (far, moved)
    return best and best[1]

np.seterr(all="ignore")
wrong, models, seen = [], {}, 0
for name, what, places, turn, size in things():
    if name not in models:
        at, _, more, faces = read(HERE / f"{name}.glb")
        faces = faces.reshape(-1, 3)
        if more is not None: faces = faces[np.round(more[faces[:, 0], 0]) == 0]   # nothing stands on what turns or opens
        models[name] = [at[faces[:, n]] for n in range(3)]
    seen += 1
    if not (bad := judge(models[name], what, places, turn, size)): continue
    say = f"{name}: {what} at {', '.join(f'{n:g}' for n in places[0])}: {max(bad)[1]}"
    if "--find" in sys.argv:
        to = find(models[name], what, places, turn, size)
        say += " -> " + ("nothing near" if to is None else " to ".join(", ".join(f"{n:.1f}" for n in p) for p in ([to[0], to[-1]] if what == "Hand" else to)))
    wrong.append(say)
print(*wrong, f"{len(wrong)} of {seen} stand wrong", sep="\n")
sys.exit(bool(wrong))
