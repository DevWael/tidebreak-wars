#!/usr/bin/env python3
"""The faces of the commanders. Only for whoever changes one: the finished files are in game/assets/commanders.

    python3 -m venv /opt/blender && /opt/blender/bin/pip install bpy numpy pillow scikit-image scipy numba
    /opt/blender/bin/python tools/faces/make.py --look russia            a quick, small one, to look at
    /opt/blender/bin/python tools/faces/make.py russia egypt             the finished ones: calm, content, beaten and with closed eyes
    ... --mood=calm      only one of them        --paint      paint again what was rendered the last time      --out=FOLDER
"""
import os
import sys
import time
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
words = [a for a in sys.argv[1:] if not a.startswith("--")]
options = dict((a[2:].split("=", 1) + [""])[:2] for a in sys.argv[1:] if a.startswith("--"))
if "look" in options:
    os.environ["QUICK"] = "1"
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402

OUT = here.parent.parent / "game/assets/commanders"
PART = {"calm": None, "content": "head", "beaten": "head", "talk": "mouth", "blink": "eyes"}
MOODS = tuple(PART)


def main():
    import people
    work = Path(options.get("out") or here / "work")
    work.mkdir(parents=True, exist_ok=True)
    for name in words or list(people.ALL):
        for mood in options.get("mood", ",".join(MOODS if "look" not in options else ("calm",))).split(","):
            t = time.time()
            raw = work / f"{name}-{mood}-raw.png"
            if "paint" not in options:
                size, samples = ((480, 600), 20) if "look" in options and not options["look"] else ((800, 1000), 24) if "look" in options else ((1024, 1280), 72)
                people.ALL[name](mood, size, samples, raw, PART[mood])
            finish(name, mood, work)
            print(name, mood, round(time.time() - t), "s", flush=True)


def finish(name, mood, work):
    import json
    import places
    from bust import area
    from paint import paint
    from scipy.ndimage import gaussian_filter
    raw = work / f"{name}-{mood}-raw.png"
    im = np.asarray(Image.open(raw)).astype(np.float32) / 255
    high, wide = im.shape[:2]
    scale = high / 1280
    spots = json.loads(raw.with_suffix(".json").read_text())
    y, x = np.mgrid[0:high, 0:wide].astype(np.float32)
    if PART[mood]:
        calm = np.asarray(Image.open(work / f"{name}-calm-raw.png")).astype(np.float32) / 255
        mx, my, a, b = area(spots, PART[mood])
        far = np.maximum(np.abs(x / wide - mx) / a, np.abs(y / high - my) / b) if PART[mood] == "head" else np.hypot((x / wide - mx) / a, (y / high - my) / b)
        t = np.clip((0.97 - far) / 0.22, 0, 1)[..., None]
        im = im * t + calm * (1 - t)
    back = places.ALL[name](wide, high)
    back = paint(np.clip(back, 0, 1), 9.0 * scale, seed=3, stretch=1.4, texture=0.010, lie=0.06)
    a = im[..., 3:]
    im = im[..., :3] * a + back * (1 - a)
    # small strokes on the eyes and the mouth, wide ones on cloth
    mx, my = (np.array(spots["left"]) + spots["right"] + spots["mouth"]) / 3
    face = np.exp(-(((x / wide - mx) / 0.21) ** 2 + ((y / high - my) / 0.19) ** 2) ** 2)
    eyes = sum(np.exp(-(((x / wide - spots[k][0]) / 0.055) ** 2 + ((y / high - spots[k][1]) / 0.026) ** 2) ** 2) for k in ("left", "right"))
    out = paint(im, (5.6 - 2.6 * face - 1.7 * np.clip(eyes, 0, 1)) * scale, seed=len(name), texture=0.012 * (1 - 0.6 * face) + 0.004, lie=1.0)
    front = gaussian_filter(a[..., 0], 0.7 * scale)[..., None]
    v = 1 - 0.30 * np.clip(np.hypot((x / wide - 0.5) / 0.74, (y / high - 0.42) / 0.74), 0, 1)[..., None] ** 2.4
    whole = (out * front + back * (1 - front)) * v
    save = lambda im, to: Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8)).save(to)
    save(whole, work / f"{name}-{mood}.png")
    save(back * v, work / f"{name}-back.png")
    save(np.concatenate([out * v, front], -1), work / f"{name}-{mood}-front.png")


if __name__ == "__main__":
    main()
