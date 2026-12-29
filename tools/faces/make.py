#!/usr/bin/env python3
"""The faces of the commanders. Only for whoever changes one: the finished files are in game/assets/commanders.

    python3 -m venv /opt/blender && /opt/blender/bin/pip install bpy numpy pillow scikit-image scipy numba
    /opt/blender/bin/python tools/faces/make.py --look russia            a quick, small one, to look at
    /opt/blender/bin/python tools/faces/make.py russia egypt             the finished ones: calm, content, beaten and with closed eyes
    ... --mood=calm      only one of them        --paint      paint again what was rendered the last time      --out=FOLDER
    /opt/blender/bin/python tools/faces/make.py --pack [--out=FOLDER]    puts what is finished into the game, and writes game/FaceMap.cs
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
PART = {"calm": None, "content": "head", "beaten": "head", "talk": "mouth", "blink": "eyes", "content-talk": "mouth", "content-blink": "eyes", "beaten-talk": "mouth", "beaten-blink": "eyes"}
MOODS = tuple(PART)
LIGHTER = {"usa": 1.14, "iran": 1.06, "north-korea": 1.08}     # so that all are as bright on a small card


def main():
    work = Path(options.get("out") or here / "work")
    work.mkdir(parents=True, exist_ok=True)
    if "pack" in options:
        return pack(work)
    import machines  # noqa: F401
    import people
    import village  # noqa: F401
    for name in words or list(people.ALL):
        for mood in ["calm"] if name in ("nine", "ten") else options.get("mood", ",".join(MOODS if "look" not in options else ("calm",))).split(","):
            t = time.time()
            raw = work / f"{name}-{mood}-raw.png"
            if "paint" not in options:
                size, samples = ((480, 600), 20) if "look" in options and not options["look"] else ((800, 1000), 24) if "look" in options else ((1024, 1280), 40)
                people.ALL[name](mood, size, samples, raw, PART[mood])
            finish(name, mood, work)
            print(name, mood, round(time.time() - t), "s", flush=True)


def mask(spots, part, wide, high):
    """Where a mood differs from the calm picture: 1 inside, soft at the edge."""
    from bust import area
    y, x = np.mgrid[0:high, 0:wide].astype(np.float32)
    mx, my, a, b = area(spots, part)
    dx, dy = np.abs(x / wide - mx) / a, np.abs(y / high - my) / b
    return np.clip((0.97 - (np.maximum(dx, dy) if part == "head" else np.hypot(dx, dy))) / 0.22, 0, 1)


def pack(work):
    """The calm picture as a whole, of the others only the part that changes."""
    import json
    wide, high = 640, 800
    OUT.mkdir(parents=True, exist_ok=True)
    rows, old = {}, here.parent.parent / "game/FaceMap.cs"
    for line in old.read_text().splitlines() if old.exists() else []:        # who is not in the folder stays as he is
        if line.startswith('        "'):
            rows[line.split('"')[1]] = line
    for calm in sorted(work.glob("*-calm.png")):
        name = calm.name[:-9]
        whole = Image.open(calm).convert("RGB").resize((wide, high), Image.LANCZOS)
        keep(whole, OUT / f"{name}.webp")
        spots = json.loads((work / f"{name}-calm-raw.json").read_text()) if (work / f"{name}-calm-raw.json").exists() else None
        if not spots:
            continue
        boxes = []
        for mood in MOODS[1:]:
            file = work / f"{name}-{mood}.png"
            if "screen" in spots:       # a machine: the game draws its face
                boxes = ["[]"] + [f"{spots['screen']:.4f}f"]
                break
            if not file.exists():
                boxes.append("default")
                continue
            own = json.loads((work / f"{name}-{mood}-raw.json").read_text())
            m = mask(own, PART[mood], wide, high)
            rgb = np.asarray(Image.open(file).convert("RGB").resize((wide, high), Image.LANCZOS))
            ys, xs = np.nonzero(m > 0.004)
            x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
            keep(Image.fromarray(np.dstack([rgb, (m * 255).astype(np.uint8)])[y0:y1, x0:x1]), OUT / f"{name}-{mood}.webp")
            boxes.append(f"new({x0 / wide:.4f}f, {y0 / high:.4f}f, {(x1 - x0) / wide:.4f}f, {(y1 - y0) / high:.4f}f)")
        eye = (np.array(spots["left"]) + spots["right"]) / 2
        rows[name] = f'        "{name}" => new(new({eye[0]:.4f}f, {eye[1]:.4f}f), {spots["top"][1]:.4f}f, {spots["chin"][1]:.4f}f, {", ".join(boxes) if "screen" in spots else "[" + ", ".join(boxes) + "]"}),'
    old.write_text("""using Godot;

namespace TidebreakWars.Game;

/// <summary>Written by tools/faces/make.py --pack: do not change it by hand.</summary>
public static class FaceMap
{
    public static FaceSpots? Of(string who) => who switch
    {
""" + "\n".join(rows[k] for k in sorted(rows)) + """
        _ => null,
    };
}
""")
    print(len(rows), "faces,", sum(f.stat().st_size for f in OUT.glob("*.webp")) // 1024, "KB")


def keep(picture, file):
    picture.save(file, quality=88, method=6, exact=True)
    note = file.with_name(file.name + ".import")
    if not note.exists():    # small in the download, and smooth when it is drawn small
        note.write_text('[remap]\n\nimporter="texture"\n\n[params]\n\ncompress/mode=1\ncompress/lossy_quality=0.9\nmipmaps/generate=true\nprocess/fix_alpha_border=false\ndetect_3d/compress_to=0\n')


def finish(name, mood, work):
    import json
    import places
    from paint import paint
    from scipy.ndimage import gaussian_filter
    raw = work / f"{name}-{mood}-raw.png"
    im = np.asarray(Image.open(raw)).astype(np.float32) / 255
    high, wide = im.shape[:2]
    scale = high / 1280
    spots = json.loads(raw.with_suffix(".json").read_text())
    y, x = np.mgrid[0:high, 0:wide].astype(np.float32)
    if PART[mood]:
        calm = np.asarray(Image.open(work / f"{name}-{mood.split('-')[0] if '-' in mood else 'calm'}-whole.png")).astype(np.float32) / 255
        t = mask(spots, PART[mood], wide, high)[..., None]
        im = im * t + calm * (1 - t)
    if mood in ("calm", "content", "beaten"):      # what the smaller changes lie on
        Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8)).save(work / f"{name}-{mood}-whole.png")
    back = places.ALL[name](wide, high)
    back = paint(np.clip(back, 0, 1), 9.0 * scale, seed=3, stretch=1.4, texture=0.010, lie=0.06)
    a = im[..., 3:]
    im = np.clip(im[..., :3] * LIGHTER.get(name, 1), 0, 1) * a + back * (1 - a)
    # small strokes on the eyes and the mouth, wide ones on cloth
    mx, my = (np.array(spots["left"]) + spots["right"] + spots["mouth"]) / 3
    face = np.exp(-(((x / wide - mx) / 0.21) ** 2 + ((y / high - my) / 0.19) ** 2) ** 2)
    eyes = sum(np.exp(-(((x / wide - spots[k][0]) / 0.055) ** 2 + ((y / high - spots[k][1]) / 0.026) ** 2) ** 2) for k in ("left", "right"))
    small = 5.6 - 2.6 * face - 1.7 * np.clip(eyes, 0, 1)
    for sx, sy in spots.get("stars", []):
        small = small - (small - 1.0) * np.exp(-(((x / wide - sx) / 0.030) ** 2 + ((y / high - sy) / 0.024) ** 2) ** 2)
    out = paint(im, small * scale, seed=len(name), texture=0.012 * (1 - 0.6 * face) + 0.004, lie=1.0)
    front = gaussian_filter(a[..., 0], 0.7 * scale)[..., None]
    v = 1 - 0.30 * np.clip(np.hypot((x / wide - 0.5) / 0.74, (y / high - 0.42) / 0.74), 0, 1)[..., None] ** 2.4
    whole = (out * front + back * (1 - front)) * v
    save = lambda im, to: Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8)).save(to)
    save(whole, work / f"{name}-{mood}.png")
    save(back * v, work / f"{name}-back.png")
    save(np.concatenate([out * v, front], -1), work / f"{name}-{mood}-front.png")


if __name__ == "__main__":
    main()
