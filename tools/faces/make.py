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
MOODS = ("calm", "content", "beaten", "blink")


def main():
    import people
    work = Path(options.get("out") or here / "work")
    work.mkdir(parents=True, exist_ok=True)
    for name in words or list(people.ALL):
        for mood in options.get("mood", ",".join(MOODS if "look" not in options else ("calm",))).split(","):
            t = time.time()
            raw = work / f"{name}-{mood}-raw.png"
            if "paint" not in options:
                size, samples = ((480, 600), 20) if "look" in options else ((1024, 1280), 72)
                people.ALL[name](mood, size, samples, raw)
            finish(name, raw, work / f"{name}-{mood}.png")
            print(name, mood, round(time.time() - t), "s", flush=True)


def finish(name, raw, to):
    import places
    from paint import grain, paint
    im = np.asarray(Image.open(raw)).astype(np.float32) / 255
    high, wide = im.shape[:2]
    scale = high / 1280
    back = places.ALL[name](wide, high) if name in places.ALL else np.ones((high, wide, 3)) * 0.2
    a = im[..., 3:]
    both = im[..., :3] * a + back * (1 - a)
    # small strokes on the eyes and the mouth, wide ones on cloth and sky
    y, x = np.mgrid[0:high, 0:wide] / scale
    face = np.exp(-(((x - 512) / 250) ** 2 + ((y - 440) / 260) ** 2) ** 2)
    r = (6.4 - 3.9 * face) * scale
    r = np.where(a[..., 0] < 0.5, 8.5 * scale, r)
    out = paint(both, r, seed=len(name))
    v = 1 - 0.34 * np.clip(np.hypot((x - 512) / 760, (y - 520) / 940), 0, 1) ** 2.4
    out = out * v[..., None]
    Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(to)


if __name__ == "__main__":
    main()
