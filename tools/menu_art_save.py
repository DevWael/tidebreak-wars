#!/usr/bin/env python3
"""Turns the raw pictures of tools/menu_art.sh into the .webp files of the game. "settings" stands for all SETTING-VALUE pictures."""
import re
import sys
from pathlib import Path

import cv2

raw, into, names = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3:]
if names == ["settings"]:
    names = [p.stem for p in sorted(raw.glob("*-*.png")) if re.fullmatch(r"[A-Z]\w+-\d", p.stem)]
for name in names:
    picture = cv2.imread(str(raw / f"{name}.png"))
    file = into / f"{'set-' if name[0].isupper() else ''}{name.lower()}.webp"
    if name.startswith(("Smoothing", "Filtering")):  # steps along edges show only when the points are large
        high, wide = picture.shape[:2]
        part = picture[high // 3:high * 2 // 3, wide // 3:wide * 2 // 3]
        picture = cv2.resize(part, (wide, high), interpolation=cv2.INTER_NEAREST)
    if name.startswith("light-"):  # a face is small, and only the lamp counts
        picture = cv2.resize(picture[110:785, 90:690], (400, 450), interpolation=cv2.INTER_AREA)
    cv2.imwrite(str(file), picture, [cv2.IMWRITE_WEBP_QUALITY, 86])
    print(name, picture.shape[1], picture.shape[0], file.stat().st_size)
