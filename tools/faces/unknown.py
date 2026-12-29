"""The outlines of commanders whom nobody knows yet: game/assets/menu/unknown.webp, seven beside each other.
They are cut out of seven portraits, turned round and made smooth, so that nobody can tell who it will be.
  python3 tools/faces/unknown.py        (needs opencv-python-headless and pillow; afterwards import once)
"""
import os
import cv2
import numpy as np
from PIL import Image

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../game/assets")
WHO = {"russia": 1.0, "china": 1.07, "germany": 0.94, "france": 1.1, "ukraine": 0.96, "usa": 0.9, "iran": 1.12}  # and how wide he gets
WIDE, HIGH = 256, 320


def outline(who, wide):
    picture = np.array(Image.open(f"{HERE}/commanders/{who}.webp").convert("RGB").resize((WIDE, HIGH), Image.LANCZOS))[:, :, ::-1].copy()
    mask = np.full((HIGH, WIDE), cv2.GC_PR_BGD, np.uint8)
    middle = {"france": 112, "ukraine": 108, "iran": 138, "china": 135}.get(who, 128)
    mask[:, :6] = mask[:28] = cv2.GC_BGD
    mask[:170, :48] = mask[:170, -44:] = cv2.GC_BGD
    cv2.ellipse(mask, (middle, 112), (66, 84), 0, 0, 360, cv2.GC_PR_FGD, -1)
    cv2.ellipse(mask, (middle, 118), (36, 58), 0, 0, 360, cv2.GC_FGD, -1)
    cv2.fillPoly(mask, [np.array([(28, 320), (40, 220), (90, 190), (170, 190), (222, 220), (240, 320)])], cv2.GC_PR_FGD)
    cv2.fillPoly(mask, [np.array([(60, 320), (66, 235), (108, 205), (152, 205), (196, 235), (204, 320)])], cv2.GC_FGD)
    cv2.grabCut(picture, mask, None, np.zeros((1, 65)), np.zeros((1, 65)), 8, cv2.GC_INIT_WITH_MASK)
    found = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 255, 0).astype(np.uint8)
    # What is thin goes away: a pencil, a microphone, a pin.
    round_ = lambda size: cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (size, size))
    found = cv2.morphologyEx(cv2.morphologyEx(found, cv2.MORPH_CLOSE, round_(17)), cv2.MORPH_OPEN, round_(27))
    count, parts, stats, _ = cv2.connectedComponentsWithStats(found)
    found = np.where(parts == 1 + np.argmax(stats[1:, cv2.CC_STAT_AREA]), 255, 0).astype(np.uint8)
    found = cv2.GaussianBlur(found, (0, 0), 5).astype(np.float32)
    found = np.clip((found - 128) * 3.5 + 128, 0, 255).astype(np.uint8)
    found[190:] = np.maximum.accumulate(found[190:], axis=0)  # the arms go on to the foot of the picture
    turned = cv2.warpAffine(found[:, ::-1], np.float32([[wide, 0, (1 - wide) * WIDE / 2], [0, 1, 0]]), (WIDE, HIGH), borderMode=cv2.BORDER_REPLICATE)
    return turned


all_ = np.concatenate([outline(who, wide) for who, wide in WHO.items()], axis=1)
Image.fromarray(np.dstack([np.full_like(all_, 255)] * 3 + [all_]), "RGBA").save(f"{HERE}/menu/unknown.webp", quality=80)
Image.fromarray(255 - all_).save(os.environ.get("LOOK", "/dev/null"), "PNG")
