#!/usr/bin/env python3
"""Makes the pictures behind the menus out of the two battle images in design/art: game/assets/menu/*.webp.

    pip install numpy opencv-python-headless
    python3 tools/menu_art.py

It paints over what belongs to a battle and not to a picture: the health bars and the rings of the selected units.
"""
from pathlib import Path

import cv2
import numpy as np

HOME = Path(__file__).resolve().parent.parent
# Name, picture, the part of it that is used (x, y, wide; in points of the original), the rings (middle and half axes), and
# the health bars (x, y, wide; in points of a finished picture that is 1817 wide).
VIEWS = [
    ("flood", "battle-flood.jpg", (430, 250, 2450), [(1027, 517, 0, 0), (1150, 517, 62, 45), (1027, 579, 63, 45), (1230, 607, 63, 45), (1107, 680, 65, 47), (1347, 679, 64, 45), (1234, 1045, 196, 165)],
     [(510, 154, 45), (418, 200, 40), (574, 220, 40), (478, 275, 42), (658, 275, 44), (208, 211, 45), (1148, 341, 45), (1260, 486, 45), (563, 452, 45)]),
    ("ebb", "battle-rising-tide.jpg", (560, 330, 2200), [(1061, 847, 66, 46), (1187, 783, 65, 45), (1370, 725, 61, 42), (1463, 789, 65, 47), (1306, 838, 65, 45), (1187, 903, 86, 62), (1230, 962, 92, 73), (1401, 910, 66, 48), (1558, 873, 66, 48), (963, 949, 66, 48), (1062, 1004, 68, 50), (885, 1078, 72, 52), (977, 1174, 72, 55), (1229, 1110, 69, 53), (1327, 1032, 70, 53), (1180, 1108, 69, 56), (1492, 1015, 70, 52), (1405, 1112, 70, 51), (1272, 1193, 71, 54), (1106, 1229, 74, 57)],
     [(608, 3, 42), (733, 88, 40), (1203, 29, 48), (1010, 68, 52), (1120, 127, 45), (488, 324, 48), (384, 370, 48), (590, 371, 48), (674, 427, 46), (304, 462, 46), (236, 563, 46), (322, 639, 50), (484, 596, 48), (556, 662, 44), (1350, 826, 52), (722, 330, 45), (646, 279, 46), (802, 401, 46), (1465, 602, 50)]),
]


def main():
    into = HOME / "game/assets/menu"
    into.mkdir(exist_ok=True)
    for name, file, (left, top, wide), rings, bars in VIEWS:
        picture = cv2.imread(str(HOME / "design/art" / file))
        mask = np.zeros(picture.shape[:2], np.uint8)
        for x, y, long in bars:
            x, y, long = left + x * wide / 1817, top + y * wide / 1817, long * wide / 1817
            cv2.rectangle(mask, (round(x) - 5, round(y) - 4), (round(x + long) + 6, round(y + 10 * wide / 1817) + 4), 1, -1)
        near = np.zeros_like(mask)
        for x, y, a, b in rings:
            if a:
                cv2.ellipse(near, (x, y), (a, b), 0, 0, 360, 1, 34)
        # Within that band only the thin pale line itself.
        blue, green, red = [picture[..., n].astype(int) for n in range(3)]
        soft = cv2.GaussianBlur(picture, (0, 0), 7).astype(int)
        line = (near > 0) & (green > 150) & (green >= blue + 4) & (green >= red - 4) & (green - soft[..., 1] > 9)
        mask |= cv2.dilate(line.astype(np.uint8), np.ones((5, 5), np.uint8))
        picture = cv2.inpaint(picture, mask, 5, cv2.INPAINT_TELEA)
        high = round(wide * 9 / 16)
        picture = cv2.resize(picture[top:top + high, left:left + wide], (1920, 1080), interpolation=cv2.INTER_AREA)
        cv2.imwrite(str(into / f"{name}.webp"), picture, [cv2.IMWRITE_WEBP_QUALITY, 88])
        print(name, picture.shape, (into / f"{name}.webp").stat().st_size)


main()
