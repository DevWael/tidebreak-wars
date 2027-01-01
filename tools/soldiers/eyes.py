#!/usr/bin/env python3
"""Paints calm eyes into the finished pictures of the soldiers, without Blender and without baking them again. Run it after recruit.py has made one of them, then import the game.

    python3 tools/soldiers/eyes.py [NAME ...]                  all soldiers and crews without a name. A second run changes nothing: what is done stands in the picture's own notes
    python3 tools/soldiers/eyes.py --look=OUT.png NAME ...     only faces from the front, as they are now

Before, an eye was a white ball with a dark dot in its middle, open all around, so everybody stared. Now a lid covers the upper part of the iris, the white is as dull as it is in a shade,
and the iris reaches from lid to lid. Who wears glasses or a mask has no eyes here and stays as he is. See docs/open-mistakes.md.
"""
import json
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ASSETS = Path(__file__).resolve().parent.parent.parent / "game/assets"
HEAD, NECK = 3, np.array([0, 1.535, -0.012])    # as in rig.py
EYE = np.array([0.034, 0.145])                  # from the neck, in m: as in body.py
DONE = b"calm eyes"
OWN = {"rusalka", "understudy", "cracker"}       # a face of their own, or glasses over their eyes


def read(path):
    """The finest mesh: places, place in the picture, bones and who of a squad, triangles."""
    data = path.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    head, blob = json.loads(data[20:20 + size]), data[28 + size:]
    mesh = head["meshes"][0]["primitives"][0]

    def get(index):
        a = head["accessors"][index]
        v = head["bufferViews"][a["bufferView"]]
        kind = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        wide = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
        return np.frombuffer(blob, kind, a["count"] * wide, v["byteOffset"]).reshape(a["count"], wide)
    a = mesh["attributes"]
    return get(a["POSITION"]), get(a["TEXCOORD_0"]), get(a["TEXCOORD_1"]), get(mesh["indices"]).reshape(-1, 3)


def raster(corners, values, wide, high):
    """Every point of a picture inside of a triangle, a little beyond its edge too, with the value there."""
    low, top = np.floor(corners.min(0)).astype(int) - 1, np.ceil(corners.max(0)).astype(int) + 1
    x, y = np.meshgrid(np.arange(max(0, low[0]), min(wide, top[0] + 1)), np.arange(max(0, low[1]), min(high, top[1] + 1)))
    (ax, ay), (bx, by), (cx, cy) = corners
    d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
    if abs(d) < 1e-9 or not x.size:
        return np.zeros(0, int), np.zeros(0, int), np.zeros((0, values.shape[1]))
    px, py = x + 0.5, y + 0.5
    v, w = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / d, ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / d
    edge = 0.7 * max(np.hypot(bx - ax, by - ay), np.hypot(cx - ax, cy - ay), np.hypot(cx - bx, cy - by)) / abs(d)
    inside = (v > -edge) & (w > -edge) & (v + w < 1 + edge)
    v, w = v[inside], w[inside]
    return x[inside], y[inside], values[0] * (1 - v - w)[:, None] + values[1] * v[:, None] + values[2] * w[:, None]


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def paint(name):
    picture = name.with_name(name.name + "_colour.webp")
    image = Image.open(picture)
    if image.info.get("xmp", b"").find(DONE) >= 0:
        return 0
    whole = np.asarray(image.convert("RGBA")).astype(float) / 255    # the fourth value is how much it glows
    colour = whole[..., :3].copy()
    high, wide = colour.shape[:2]
    places, uv, extra, triangles = read(name.with_suffix(".glb"))
    bone, who = extra[:, 0].astype(int), (extra[:, 1] // 8).astype(int)
    place = places - NECK
    near = (bone == HEAD * 33) & (np.abs(np.abs(place[:, 0]) - EYE[0]) < 0.060) & (np.abs(place[:, 1] - EYE[1]) < 0.060) & (place[:, 2] > 0.02)
    chosen = triangles[near[triangles].all(1)]
    heads = {}
    for three in chosen:
        x, y, at = raster(uv[three] * [wide, high], place[three], wide, high)
        for part, one in zip(heads.setdefault(who[three[0]], ([], [], [])), (x, y, at)):
            part.append(one)
    done = 0
    for x, y, at in heads.values():
        x, y, at = (np.concatenate(p) for p in (x, y, at))
        old = colour[y, x]
        for side in (-1, 1):
            dx, dy = (at[:, 0] * side - EYE[0]) / 0.0172, at[:, 1] - EYE[1]
            ball = (dx * 0.0172 / 0.0185) ** 2 + (dy / 0.0125) ** 2 < 1
            # An eye is white with something very dark in it. Glasses, masks and painted faces are not.
            light = old.max(1)
            inner = (np.abs(dx) < 0.85) & (np.abs(dy) < 0.008)
            pale, dark = inner & (np.ptp(old, axis=1) < 0.10), inner & (light < 0.13) & (np.hypot(dx * 0.0172, dy) < 0.009)
            if pale.sum() < 0.9 * inner.sum() or dark.sum() < 4 or np.percentile(light[inner], 75) < 2.5 * np.percentile(light[inner], 5):
                continue
            around = ~ball & (np.abs(dx) < 1.9) & (dy < -0.013) & (dy > -0.034) & (at[:, 2] > 0.07)
            if around.sum() < 12:
                continue
            skin = np.median(old[around], 0)
            tone = min(1, skin.max() / 0.62)    # a cap throws its shade on them
            open_ = np.maximum(1 - dx ** 2, 0)
            top, low = 0.0046 * open_ ** 0.7 - 0.0010 * dx, -0.0064 * open_ ** 0.8 - 0.0006
            far = np.hypot(dx * 0.0172 - 0.0005, dy + 0.0006)
            lid = skin * (0.80 - 0.10 * step(0.004, 0.011, dy))[:, None]
            white = tone * np.array([0.60, 0.565, 0.53]) * (1 - 0.35 * step(top - 0.0045, top, dy))[:, None] * (1 - 0.25 * np.abs(dx) ** 3)[:, None]
            iris = np.array([0.235, 0.165, 0.115]) * (1 - 0.35 * step(-0.001, 0.004, dy))[:, None]
            eye = white + (iris - white) * step(0.0074, 0.0062, far)[:, None]
            eye = eye + (0.055 - eye) * step(0.0034, 0.0025, far)[:, None]
            edge = 0.0007
            new = lid + (eye - lid) * (step(top + edge, top - edge, dy) * step(low - edge, low + edge, dy) * (np.abs(dx) < 1))[:, None]
            lash = step(0.0019, 0.0006, np.abs(dy - top)) * (np.abs(dx) < 1.02)
            new = new + (np.array([0.13, 0.10, 0.085]) - new) * (0.85 * lash)[:, None]
            share = step(1.18, 0.96, np.sqrt((dx * 0.0172 / 0.0185) ** 2 + (dy / 0.0125) ** 2))
            # Brows are hair and stay.
            share = np.where((dy > 0.0105) & (light < 0.35), 0, share)
            colour[y, x] = old = old + (new - old) * share[:, None]
            done += 1
    if name.name == "crew-sailor":
        # The tape on the vests was painted as a lamp and shone by day. It is cloth that throws light back: pale, and at night a little brighter than the rest.
        tape = step(0.10, 0.45, whole[..., 3]) * (np.ptp(colour, axis=2) < 0.20) * (colour.max(2) > 0.3)
        colour *= 1 - 0.38 * tape[..., None]
        whole[..., 3] *= 1 - 0.93 * tape
        done += int(tape.sum() > 100)
    if done:
        whole[..., :3] = colour
        note = b"<x:xmpmeta xmlns:x='adobe:ns:meta/'>" + DONE + b"</x:xmpmeta>"
        Image.fromarray((np.clip(whole, 0, 1) * 255 + 0.5).astype("u1")).save(picture, quality=92, method=6, exact=True, xmp=note)
    return done


def face(name, who, fine=0.0006):
    """A head from the front, as it is painted."""
    places, uv, extra, triangles = read(name.with_suffix(".glb"))
    colour = np.asarray(Image.open(name.with_name(name.name + "_colour.webp")).convert("RGB"))
    wide, high = int(0.26 / fine), int(0.28 / fine)
    page, deep = np.zeros((high, wide, 3), "u1"), np.full((high, wide), -9.0)
    mine = (extra[:, 0].astype(int) == HEAD * 33) & np.isin((extra[:, 1] // 8).astype(int), [0, who])
    for three in triangles[mine[triangles].all(1)]:
        spot = (places[three][:, :2] * [1, -1] + [0.13, 1.80]) / fine
        x, y, at = raster(spot, np.concatenate([uv[three], places[three][:, 2:]], 1), wide, high)
        front = at[:, 2] > deep[y, x]
        x, y, at = x[front], y[front], at[front]
        deep[y, x] = at[:, 2]
        page[y, x] = colour[np.clip((at[:, 1] * colour.shape[0]).astype(int), 0, colour.shape[0] - 1), np.clip((at[:, 0] * colour.shape[1]).astype(int), 0, colour.shape[1] - 1)]
    return page


def main():
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    out = next((a[7:] for a in sys.argv if a.startswith("--look=")), None)
    all_ = [p.with_suffix("") for folder in ("units", "crews") for p in sorted((ASSETS / folder).glob("*.glb"))]
    if out:
        faces = [face(next(p for p in all_ if p.name == w.split(":")[0]), int((w + ":2").split(":")[1])) for w in words]
        Image.fromarray(np.concatenate(faces, 1)).save(out)
        return
    for one in all_:
        if words and one.name not in words or one.name in OWN or not one.with_name(one.name + "_colour.webp").exists():
            continue
        if count := paint(one):
            print(f"{one.name}: {count} places")


if __name__ == "__main__":
    main()
