"""The two machines of the missions: Station Nine from 1961, and Station Ten, the same model as new as on the day it was packed.

Their screens stay dark here. The game draws on them what never rests: the line that turns, and the eyes of the young one.
"""
import json

import bust
import numpy as np
import places
import stage
from bust import Bust, mix, noise
from people import ALL, NATO, SOVIET
from places import clouds, lights, over, place, rgb, shape, sky
from sculpt import ball, block, curve, cut, join, meet, rod, step, tube, turn
from stage import linear, material

MIDDLE, WIDE = (0, 9.0, 1.0), 9.2        # of the screen


def station(name, old, path, size, samples):
    b = Bust(size, samples, {}, pose=(0, 0, 0), seed=9, sink=0)
    fine = 0.22 if b.fine > 0.12 else 0.14
    paint, worn, rust = ("#5d7263", "#33423a", "#8a4a22") if old else ("#efe6cf", "#d8ccb0", "#d8ccb0")

    def coat(v):
        c = np.ones((len(v), 3)) * linear(paint)
        if old:
            c = mix(c, linear(worn), step(0.1, 0.7, noise(v, 3.0, 2.0) + 0.5 * noise(v, 0.9, 5.0)) * 0.7)
            drip = step(0.35, 0.7, noise(v * np.array([1, 1, 0.22]), 0.9, 3.0) + 0.25 * noise(v, 0.4, 1.0)) * step(-4, 10, 12 - v[:, 2])
            c = mix(c, linear(rust), drip * 0.75)
        else:
            c = mix(c, linear("#2aa39a"), (np.abs(v[:, 2] + 15.6) < 2.4) * 1.0)
        return c

    def hull(p):
        x, f, z = p[:, 0], p[:, 1], p[:, 2]
        dome = np.sqrt(x ** 2 + np.maximum(z - 2.0, 0) ** 2) - 14.6
        d = meet(np.maximum(dome, np.abs(x) - 14.6), np.maximum(np.abs(f) - 7.5, -42 - z), 2.2)
        d = cut(d, np.maximum(np.sqrt(x ** 2 + (z - MIDDLE[2]) ** 2) - WIDE - 0.5, 5.6 - f), 0.4)
        for s in (-1, 1):       # shoulders with hoses
            d = join(d, rod(p, (s * 13.5, -1, -20), (s * 19, -1, -27), 6.0, 6.6), 2.0)
        return d
    b.piece(hull, (-28, -12, -44), (28, 12, 20), material("hull", attribute="tone", rough=0.5 if old else 0.28, coat=0.1 if old else 0.7, bump=[("noise", 2.6 if old else 0.6, 0.12 if old else 0.02)]), coat, fine)
    brass = material("brass", attribute="tone", rough=0.36 if old else 0.2, metal=1.0, bump=[("noise", 6.0, 0.04)] if old else None)
    gold = lambda v: mix(np.ones((len(v), 3)) * linear("#b98a3e" if old else "#e0b050"), linear("#3f7a66"), (step(0.2, 0.8, noise(v, 1.2, 1.0)) * 0.6) if old else 0.0 * v[:, 0])

    def ring(p):
        r = np.sqrt(p[:, 0] ** 2 + (p[:, 2] - MIDDLE[2]) ** 2)
        d = np.sqrt((r - WIDE - 0.9) ** 2 + ((p[:, 1] - 7.6) * 0.9) ** 2) - 1.45
        a = np.arctan2(p[:, 2] - MIDDLE[2], p[:, 0])
        k = np.round(a / (np.pi / 6)) * np.pi / 6
        at = np.stack([np.cos(k) * (WIDE + 0.95), 0 * k + 9.0, np.sin(k) * (WIDE + 0.95) + MIDDLE[2]], -1)
        return join(d, np.sqrt(((p - at) ** 2).sum(1)) - 0.62, 0.12)
    b.piece(ring, (-13, 4, -11), (13, 12, 13), brass, gold, fine * 0.6)
    b.piece(lambda p: ball(p, (0, 1.2, MIDDLE[2]), (WIDE + 1.0, 7.2, WIDE + 1.0)), (-12, -7, -12), (12, 9, 14), material("glass", "#0b1210" if old else "#062621", rough=0.10, coat=1.0), None, fine)
    dark, light = material("dark", "#16191a", rough=0.6), material("lamp", "#ffb040" if old else "#7ff0c8", glow=5.0)
    # what it speaks through, two knobs, and a lamp on each shoulder
    b.piece(lambda p: np.maximum(block(p, (0, 7.6, -15.6), (6.2, 0.5, 2.0), 0.4), -(np.abs(np.sin(p[:, 0] * 2.6)) * 0.4 - 0.16)), (-8, 5, -19), (8, 10, -12), dark, None, fine * 0.6)
    for s in (-1, 1):
        b.piece(lambda p: meet(np.sqrt((p[:, 0] - s * 10.2) ** 2 + (p[:, 2] + 15.6) ** 2) - 1.7 - 0.12 * np.cos(9 * np.arctan2(p[:, 2] + 15.6, p[:, 0] - s * 10.2)), np.abs(p[:, 1] - 8.4) - 1.3, 0.3), (s * 10.2 - 3, 6, -19), (s * 10.2 + 3, 11, -12), brass, gold, fine * 0.6)
        b.piece(lambda p: join(rod(p, (s * 16.5, 0, -18), (s * 16.5, 0, -14.5), 1.6), ball(p, (s * 16.5, 0, -14.2), (2.0, 2.0, 1.2)), 0.3), (s * 16.5 - 4, -4, -21), (s * 16.5 + 4, 4, -11), brass, gold, fine)
        b.piece(lambda p: ball(p, (s * 16.5, 0, -11.8), (1.7, 1.7, 2.3)), (s * 16.5 - 3, -3, -15), (s * 16.5 + 3, 3, -8), light, None, fine)
        hose = curve([(s * 9, 6.5, -24), (s * 12, 10.0, -27), (s * 11, 11.0, -34), (s * 6, 10.0, -44)], 8)
        b.piece(lambda p: tube(p, hose, 1.25) - 0.16 * np.sin(p[:, 2] * 5.0), (min(s * 4, s * 15), 3, -46), (max(s * 4, s * 15), 14, -20), dark, None, fine * 0.8)
    if old:     # what has grown on it in all the years
        for _ in range(26):
            s = b.rng.choice([-1, 1])
            a = b.rng.uniform(0.2, 1.4)
            at = np.array([s * np.cos(a) * 13.4, 6.6, 2 + np.sin(a) * 13.4]) if b.rng.random() < 0.55 else np.array([s * b.rng.uniform(11, 14), 7.3, b.rng.uniform(-24, 0)])
            r = b.rng.uniform(0.45, 1.0)
            b.piece(lambda p: cut(meet(ball(p, at, (r, r * 1.1, r)), at[1] + r * 0.75 - p[:, 1] - 9, 0.1), ball(p, at + np.array([0, r, 0]), r * 0.5), 0.1) + 0.05 * np.sin(8 * np.arctan2(p[:, 2] - at[2], p[:, 0] - at[0])), at - 1.6, at + 1.6, material("shell", "#cfc6b4", rough=0.85), None, 0.12)
    else:       # the ribbon of the parcel
        red = material("ribbon", "#d8302a", rough=0.35, sheen=0.4)
        b.piece(lambda p: np.maximum(np.abs(hull(p) - 0.12) - 0.12, np.maximum(np.abs(p[:, 0]) - 1.1, 11.4 - p[:, 2])), (-3, -10, 9), (3, 10, 19), red, None, fine * 0.6)
        for s in (-1, 1):
            loop = curve([(0, 5.5, 16.4), (s * 3.6, 6.6, 19.4), (s * 6.6, 6.0, 18.6), (s * 5.4, 5.6, 16.0), (0, 5.5, 16.2)], 8)
            b.piece(lambda p: tube(p * np.float32([1, 0.42, 1]), loop * np.array([1, 0.42, 1]), 0.42), (-9, 1, 13), (9, 11, 22), red, None, fine * 0.6)
            tail = curve([(0, 6.0, 16.2), (s * 2.6, 7.4, 14.6), (s * 4.6, 7.6, 12.6)], 6)
            b.piece(lambda p: tube(p * np.float32([1, 0.42, 1]), tail * np.array([1, 0.42, 1]), 0.38), (-7, 2, 11), (7, 11, 18), red, None, fine * 0.6)
        b.piece(lambda p: ball(p, (0, 6.2, 16.4), (1.3, 1.2, 1.1)), (-3, 4, 14), (3, 9, 19), red, None, fine * 0.6)
    b.light("#ffb060" if old else "#6fe8d0", keyfrom=(-50, 66, 48), power=0.85 if old else 0.95, fill="#4f8078", fillpower=0.6)
    before, bust.CAMERA = bust.CAMERA, ((0, 196, -2.0), (0, 0, -5.0), 128)       # a little further away: it is large
    b.shoot(path)
    bust.CAMERA = before
    # where the screen is seen, for the game
    from bpy_extras.object_utils import world_to_camera_view
    import bpy
    from mathutils import Vector
    see = lambda p: world_to_camera_view(bpy.context.scene, bpy.context.scene.camera, Vector(stage.there(np.array(p, np.float32)).tolist()))
    m, e = see((0, 8.2, MIDDLE[2])), see((WIDE - 0.1, 8.2, MIDDLE[2]))
    spots = json.loads(path.with_suffix(".json").read_text())
    path.with_suffix(".json").write_text(json.dumps({**spots, "left": [m.x, 1 - m.y], "right": [m.x, 1 - m.y], "screen": e.x - m.x, "top": [0.5, 1 - see((0, 7, 17)).y], "chin": [0.5, 1 - see((0, 7, -18)).y]}))


ALL["nine"] = lambda mood, size, samples, path, part=None: station("nine", True, path, size, samples)
ALL["ten"] = lambda mood, size, samples, path, part=None: station("ten", False, path, size, samples)


@place
def nine(w, h):
    """The hall under the sea where it has worked since 1961."""
    im = sky(w, h, (0, "#3f7f7a"), (0.4, "#245450"), (1, "#0a1f22"))
    im = im + 0.03 * clouds(w, h, 3)[..., None]
    im = im + (shape(w, h, lambda p: [p.area([(x, -40), (x + 70, -40), (x + 250, 1300), (x + 60, 1300)]) for x in (60, 330, 640)], 34) * 0.16)[..., None] * rgb("#bff0dc")
    im = over(im, 0.75 * shape(w, h, lambda p: (p.box(-20, 300, 120, 1300), p.box(900, 220, 1044, 1300), p.line([(60, 300), (60, -20)], 40), p.line([(970, 220), (970, -20)], 50), p.line([(-20, 210), (1044, 160)], 26)), 9), "#0f2c2c")
    return lights(im, w, h, 4, 14, 330, 1000, ["#ffb050", "#ff7040"], (5, 10), 0.7)


@place
def ten(w, h):
    """The salt coast on the morning when somebody opened the parcel."""
    im = sky(w, h, (0, "#58b6c8"), (0.4, "#bfe6dc"), (0.55, "#fdf0cf"), (0.6, "#f3d9b8"), (1, "#c99a72"))
    im = im + 0.04 * clouds(w, h, 13, wide=3)[..., None]
    im = over(im, places.ridge(w, h, 0.56, 0.02, 7, 8), "#e9d3bd")
    im = over(im, shape(w, h, lambda p: (p.area([(-20, 560), (190, 590), (190, 1000), (-20, 1010)]), p.area([(850, 610), (1044, 570), (1044, 1000), (850, 960)])), 8), "#a8743e")
    im = over(im, shape(w, h, lambda p: (p.line([(-20, 700), (190, 712)], 14), p.line([(850, 730), (1044, 712)], 14), p.line([(-20, 860), (190, 862)], 14), p.line([(850, 860), (1044, 862)], 14)), 7), "#6a4322")
    return lights(im, w, h, 14, 20, 60, 520, ["#ffffff", "#fff0c0"], (5, 13), 0.35)
