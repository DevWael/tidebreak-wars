"""
Bakes fortresses for the coasts that the game draws itself: src/NewCoast lays them on the land as they are, turned by quarters.
Each one is raised by forts.py on level ground, so walls, gates and houses are the same as on the maps made by hand.

    python3 tools/maps/stamps.py        writes data/coast/forts.bin. Again after every change of forts.py or of the models of a fort

The great ones have a gate for every second start place (2, 3 or 4 of them) and their gap between two gates. The small ones have their gate at one
side and the gap at the other, and each is there in three directions, 30 degrees apart: with quarters that makes twelve.

The file, packed with gzip: the number of forts; for each its name (style-kind-turn), half its size in cells, for every cell a byte (1-3: wall, shut, house; 4: court;
8: ground of the fort), its height above the court in cm, and the shares of way, rubble and grass from 0 to 15; then gates and gaps, the reach in m, and its things.
"""
import math
import struct
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import forts  # noqa: E402
import land  # noqa: E402
from pack import zip_  # noqa: E402

OUT = Path(__file__).resolve().parents[2] / "data/coast/forts.bin"
AT = 320                                                        # m: the middle of the empty world in which they are raised
GREAT = {4: (104, 8), 3: (84, 6), 2: (68, 6)}                   # gates: metres from the middle to the corners, and how many corners


def ring(size, count, turn, dice, rough=0.08):
    return [(AT + size * dice.uniform(1 - rough, 1 + rough) * math.cos(a), AT + size * dice.uniform(1 - rough, 1 + rough) * math.sin(a)) for a in (turn + math.tau * n / count for n in range(count))]


def facing(corners, turn):
    """The wall that looks to a side."""
    x, z = AT + 400 * math.cos(turn), AT + 400 * math.sin(turn)
    ends = zip(corners, corners[1:] + corners[:1])
    return int(np.argmin([math.dist(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), (x, z)) for a, b in ends]))


def wishes():
    for s, style in enumerate(forts.STYLES):
        for gates, (size, count) in GREAT.items():
            dice = np.random.default_rng(900 + s * 10 + gates)
            corners = ring(size, count, -math.pi / count, dice, 0.05)               # its first wall looks east
            every = count // gates
            yield f"{style}-great-{gates}", dict(name="F", style=style, great=True, floor=6, corners=corners, gates=[(n * every, 0.5) for n in range(gates)], breaches=[(every * (gates // 2) + (every // 2 if every > 1 else 0), 0.5)], keep=None, inside=None,
                                                 skirt=4, seed=s + 1, free=[(AT, AT, 13)], batteries=[])
        for kind in ("walls", "tower", "battery", "ruin"):
            for part in range(3):
                dice, turn = np.random.default_rng(40 + s * 7), math.radians(30 * part)
                size, count = {"walls": (43, 6), "tower": (37, 6), "battery": (43, 6), "ruin": (41, 6)}[kind]
                corners = ring(size, count, turn - math.pi / count, dice, 0.07)
                out = lambda a, far: (AT + far * math.cos(turn + a), AT + far * math.sin(turn + a))
                fort = dict(name="F", style=style, great=False, floor=6, corners=corners, gates=[(0, 0.5)], breaches=[(3, 0.5)], skirt=4, seed=s + 3, free=[(AT, AT, 13)])
                if kind in ("tower", "battery"):
                    fort |= dict(kind=kind, gates=[out(0, 60)], breaches=[out(2.6 if kind == "battery" else math.pi, 45)])
                if kind == "battery":
                    fort["to"] = out(math.pi, 400)
                if kind == "ruin":
                    fort["kind"] = "ruin"
                yield f"{style}-{kind}-{part}", fort


def main():
    land.GRID = 2
    w = land.World(2 * AT, 2 * AT)
    flat = np.full(w.shape, 6, np.float32)
    rows = []
    for name, fort in wishes():
        r = forts.raise_fort(w, flat, fort)
        assert r["gates"], name
        half = int(math.ceil((r["plan"]["reach"] + 16) / 2))
        middle = (AT + land.BEYOND) // 2
        cut = np.s_[middle - half:middle + half, middle - half:middle + half]
        f = {k: r[k][cut] for k in ("built", "court", "level", "way", "rubble", "grass", "height")}
        flags = f["built"].astype("u1") | (f["court"] * 4).astype("u1") | ((f["level"] > 0.97) * 8).astype("u1")
        part = lambda k: np.rint(np.clip(f[k], 0, 1) * 15).astype("u1")
        up = np.clip(np.rint((f["height"] - 6) * 100), -300, 900).astype("<i2")
        body = flags.tobytes() + up.tobytes() + part("way").tobytes() + part("rubble").tobytes() + part("grass").tobytes()
        # Where a road through a wall leads to, seen from the middle of the fort.
        _, holes, *_ = forts.plan_walls(forts.shape(fort, forts.STYLES[fort["style"]]), forts.STYLES[fort["style"]])
        ways = b"".join(struct.pack("<Bfff", kind == "breach", x - AT, z - AT, turn) for kind, x, z, turn in holes)
        things = [(n, x - AT, z - AT, *more) for n, x, z, *more in r["things"]]
        names = sorted({t[0] for t in things})
        listed = bytes([len(names)]) + b"".join(bytes([len(n)]) + n.encode() for n in names) + struct.pack("<i", len(things)) + b"".join(struct.pack("<B5f", names.index(n), *v) for n, *v in things)
        rows.append(bytes([len(name)]) + name.encode() + struct.pack("<H", half) + body + bytes([len(holes)]) + ways + struct.pack("<f", r["plan"]["reach"]) + listed)
        print(name, 2 * half, len(holes), len(things), int((f["court"] & (f["built"] == 0)).sum() * 4), "m2")
    OUT.parent.mkdir(exist_ok=True)
    OUT.write_bytes(zip_(struct.pack("<i", len(rows)) + b"".join(rows)))
    print(len(rows), "forts,", OUT.stat().st_size // 1024, "KB")


if __name__ == "__main__":
    main()
