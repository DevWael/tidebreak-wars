#!/usr/bin/env python3
"""
Grows all plants of the game: tools/blender/nature/grow.py [KIND ...]. Without a kind it makes all of them and their pictures.
Needs numpy and pillow. Each kind becomes game/assets/nature/KIND.plant with some shapes, each in three levels of detail.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import crowns  # noqa: E402
import shape  # noqa: E402
import tiles  # noqa: E402

T = tiles.tile
LEAF, WOOD = "jungle", "bark"


def jungle(level):
    return [
        # tall with an even crown; broad and flat like an umbrella; a leaning one with two heads
        crowns.tree(3, level, T("jungle"), T("bark"), 4.6, 6.3, 2.7, 0.72, 8, 330, 1.45, 0.42, top=0.56, spread=0.66),
        crowns.tree(12, level, T("jungle-dark"), T("bark"), 5.2, 7.4, 1.5, 0.50, 9, 340, 1.50, 0.46, top=0.50, spread=0.74, ragged=0.35),
        crowns.tree(21, level, T("jungle"), T("bark"), 4.3, 5.8, 3.0, 0.80, 7, 310, 1.40, 0.38, lean=(0.10, 0.05), top=0.52, spread=0.78, ragged=0.6),
    ]


KINDS = {"jungle": jungle}

if __name__ == "__main__":
    wanted = sys.argv[1:] or list(KINDS)
    tiles.paint()
    for name in wanted:
        plants = [KINDS[name](level) for level in range(3)]
        shapes = [[plants[level][n].mesh() for level in range(3)] for n in range(len(plants[0]))]
        size = shape.write(tiles.OUT / f"{name}.plant", shapes)
        print(name, [[len(m[5]) for m in levels] for levels in shapes], f"{size / 1024:.0f} KB")
