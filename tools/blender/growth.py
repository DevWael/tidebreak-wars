#!/usr/bin/env python3
"""How much larger the download gets: what Godot made of the models and pictures that differ between two folders of the
project, packed as a zip packs it. Both must have been imported.

    python3 tools/blender/growth.py FOLDER_OF_MAIN [FOLDER_OF_THE_BRANCH]
"""
import re
import sys
import zlib
from pathlib import Path

here = Path(__file__).resolve().parents[2]
roots = [Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv) > 2 else here]


def packed(root, name):
    """Size of the finished files of one asset."""
    note = root / "game" / (name + ".import")
    if not note.exists():
        return 0
    made = set(re.findall(r'"res://(\.godot/imported/[^"]+)"', note.read_text()))
    return sum(len(zlib.compress((root / "game" / f).read_bytes(), 6)) for f in made if (root / "game" / f).exists())


names = {str(f.relative_to(r / "game")) for r in roots for f in (r / "game" / "assets").rglob("*") if f.suffix in (".glb", ".webp")}
total = [0, 0]
for name in sorted(names):
    files = [r / "game" / name for r in roots]
    if all(f.exists() for f in files) and files[0].read_bytes() == files[1].read_bytes():
        continue
    sizes = [packed(r, name) for r in roots]
    total = [a + b for a, b in zip(total, sizes)]
    print(f"{name}: {sizes[0] / 1e6:.2f} -> {sizes[1] / 1e6:.2f} MB")
print(f"together {total[0] / 1e6:.1f} -> {total[1] / 1e6:.1f} MB: {(total[1] - total[0]) / 1e6:+.1f} MB")
