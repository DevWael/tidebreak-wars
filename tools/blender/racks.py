#!/usr/bin/env python3
"""Says which rocket lies open on a vehicle or a boat, so that it is gone after its shot until the next one is loaded: docs/open-mistakes.md.

    python3 tools/blender/racks.py      Only needs numpy. Afterwards import the project once

Like stores.py it writes into the finished file which corners belong together. After make.py has made one of these models again, run it again. Twice changes nothing.
UV2.x of a corner: 140 + n for rocket n on the part that turns, 150 + n for one on the hull. The rail stays. game/UnitModels.Racks.cs knows how many there are.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from rolls import UNITS, pieces, read  # noqa: E402

# For each rocket the box that its pieces lie in, with their whole size, and 140 or 150. In m of the file, +Z is ahead, +X is left. A shot of the other side is number 1.
RACKS = {
    "steppe-raider": (140, [((-0.06, 1.8, -2.9), (1.0, 2.95, -0.3)), ((-1.0, 1.8, -2.9), (0.06, 2.95, -0.3))]),
    "lenj-boat": (150, [((-0.35, 1.78, -2.0), (0.35, 2.72, 1.2))]),
}
# What lies in such a box and is no rocket.
RAIL = {"lenj-boat": [((0, 1.81, -1.22), 0.1), ((0, 2.02, 1.18), 0.1), ((0.03, 1.99, 0.61), 0.05), ((-0.03, 1.99, 0.61), 0.05)]}


def tag(name):
    first, boxes = RACKS[name]
    blob, levels = read(UNITS / f"{name}.glb")
    found = []
    for place, extra, faces in levels:
        extra[:, 0] = np.where(extra[:, 0] > 139.5, 150 - first > 5, extra[:, 0])
        count = 0
        for p, _ in pieces(place, faces):
            low, high = place[p].min(0), place[p].max(0)
            if any((abs((low + high) / 2 - at) < near).all() for at, near in RAIL.get(name, [])):
                continue
            for n, (least, most) in enumerate(boxes):
                if (low > np.array(least) - 0.01).all() and (high < np.array(most) + 0.01).all():
                    extra[p, 0] = first + n
                    count += 1
        found.append(count)
    (UNITS / f"{name}.glb").write_bytes(blob)
    print(f"{name}: {len(boxes)} rockets, pieces in each level {found}")


if __name__ == "__main__":
    for one in RACKS:
        tag(one)
