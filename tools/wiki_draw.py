#!/usr/bin/env python3
"""Draws the plans of the wiki out of the models of the game: from the side, the front and above, white lines on blue paper.

  tools/wiki_draw.py [NAME ...]     ids of data/game/units.csv; without a name all of them. They go to wiki/images/plan-ID.webp

All things of one kind have the same scale: see KINDS. It needs numpy, Pillow and a C compiler.
"""
import csv
import ctypes
import re
import subprocess
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from pack_models import read, read_glb

ROOT = Path(__file__).resolve().parent.parent
MODELS, OUT, FONTS = ROOT / "game/assets", ROOT / "wiki/images", ROOT / "game/fonts"
WIDE, EDGE, GAP, MORE = 1600, 46, 64, 3  # the sheet in points; MORE: how many times finer the shapes are looked at
PAPER, LIGHT = (20, 52, 92), (232, 242, 252)
# What is drawn with one scale, in points for each m. The largest of a kind has to fit on the sheet.
KINDS = {"soldiers": 230, "vehicles": 70, "great vehicles": 38, "small aircraft": 105, "aircraft": 42, "great aircraft": 33, "ships": 33, "buildings": 25, "defences": 40, "great buildings": 21, "giants": 14}
LEGS = (4, 5, 6, 7)

RASTER = r"""
#include <math.h>
// For each triangle (nine numbers: x, y, depth of three corners, in points) keeps what is nearest: its depth, its number, and its slopes.
void raster(const float *t, int n, int w, int h, float *deep, int *who) {
    for (int i = 0; i < n; i++, t += 9) {
        float ax = t[3] - t[0], ay = t[4] - t[1], bx = t[6] - t[0], by = t[7] - t[1], area = ax * by - ay * bx;
        if (fabsf(area) < 1e-6f) continue;
        float az = t[5] - t[2], bz = t[8] - t[2], sx = (az * by - bz * ay) / area, sy = (bz * ax - az * bx) / area;
        int x0 = (int)floorf(fminf(t[0], fminf(t[3], t[6]))), x1 = (int)ceilf(fmaxf(t[0], fmaxf(t[3], t[6])));
        int y0 = (int)floorf(fminf(t[1], fminf(t[4], t[7]))), y1 = (int)ceilf(fmaxf(t[1], fmaxf(t[4], t[7])));
        if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 > w) x1 = w; if (y1 > h) y1 = h;
        float turn = area > 0 ? 1 : -1;
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) {
            float px = x + .5f - t[0], py = y + .5f - t[1];
            float u = (px * by - py * bx) * turn, v = (ax * py - ay * px) * turn, all = area * turn;
            if (u < 0 || v < 0 || u + v > all) continue;
            float z = t[2] + sx * px + sy * py;
            int at = y * w + x;
            if (z > deep[at]) { deep[at] = z; who[at] = i; }
        }
    }
}
"""
_raster = None


def raster():
    global _raster
    if _raster is None:
        folder = Path(tempfile.mkdtemp())
        (folder / "raster.c").write_text(RASTER)
        subprocess.run(["cc", "-O3", "-shared", "-fPIC", folder / "raster.c", "-o", folder / "raster.so", "-lm"], check=True)
        _raster = ctypes.CDLL(str(folder / "raster.so")).raster
    return _raster


def font(size, bold=False):
    return ImageFont.truetype(str(FONTS / ("BarlowCondensed-Bold.ttf" if bold else "Barlow-Medium.ttf")), size)


def shape(path, scale=1.0):
    """The finest level of a model: triangles (n, 3, 3) in m, their normals, and which piece each belongs to."""
    gltf, blob = read_glb(path)
    part = gltf["meshes"][0]["primitives"][0]
    at = part["attributes"]
    place, index = read(gltf, blob, at["POSITION"]) * scale, read(gltf, blob, part["indices"]).reshape(-1, 3).astype(np.int64)
    corners = place[index]
    face = np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0])
    size = np.linalg.norm(face, axis=1)
    keep = size > 1e-9
    index, corners, face = index[keep], corners[keep], face[keep] / size[keep, None]
    # Corners at the same place hold together: what hangs together is one piece, and gets a line around it.
    _, same = np.unique(np.round(place, 3), axis=0, return_inverse=True)
    linked, parent = same.reshape(-1)[index], np.arange(same.max() + 1)
    while True:
        least = parent[linked].min(1)
        before = parent.copy()
        for c in range(3):
            np.minimum.at(parent, linked[:, c], least)
        parent = parent[parent]
        if (parent == before).all():
            return corners, face, parent[linked[:, 0]]


def view(model, right, up, scale):
    """One view, as lines from 0 to 1 and a shade of the paper: `right` and `up` are the axes of the model that point there on the sheet."""
    corners, face, piece = model
    right, up = np.array(right, float), np.array(up, float)
    towards = np.cross(right, up)
    s = scale * MORE
    flat = np.stack([corners @ right, corners @ up, corners @ towards], -1) * s
    low, high = flat.min((0, 1)), flat.max((0, 1))
    pad = 6 * MORE
    w, h = (int(np.ceil(high[a] - low[a])) + 2 * pad for a in (0, 1))
    w, h = w + -w % MORE, h + -h % MORE
    flat[..., 0] += pad - low[0]
    flat[..., 1] = high[1] + pad - flat[..., 1]
    deep, who = np.full((h, w), -1e9, np.float32), np.full((h, w), -1, np.int32)
    tri = np.ascontiguousarray(flat.reshape(-1, 9), np.float32)
    raster()(tri.ctypes.data_as(ctypes.c_void_p), len(tri), w, h, deep.ctypes.data_as(ctypes.c_void_p), who.ctypes.data_as(ctypes.c_void_p))
    there = who >= 0
    normal = np.where(there[..., None], face[who], 0)
    seen = np.where(there, piece[who], -1)
    away = np.clip(np.abs(normal @ towards), 0.05, 1)
    line = np.zeros((h, w), np.float32)
    thick = np.zeros((h, w), bool)
    for dy, dx in ((0, 1), (1, 0)):
        a, b = (slice(0, h - dy), slice(0, w - dx)), (slice(dy, h), slice(dx, w))
        outer = there[a] != there[b]
        step = np.abs(deep[a] - deep[b]) - 2.5 / np.minimum(away[a], away[b])
        both = there[a] & there[b]
        jump = both & (step > 0.10 * s)
        small = both & (step > 0.025 * s) & (seen[a] != seen[b])
        bend = both & ((normal[a] * normal[b]).sum(-1) < 0.80)
        other = both & (seen[a] != seen[b])
        line[a] = np.maximum(line[a], np.select([outer | jump, small, bend, other], [1.0, 0.8, 0.62, 0.42], 0))
        thick[a] |= outer | jump
    wide = line.copy()
    wide[:, 1:] = np.maximum(wide[:, 1:], line[:, :-1])
    wide[1:] = np.maximum(wide[1:], line[:-1])
    for _ in range(1):  # the outline is a little stronger
        grown = thick.copy()
        for axis, by in ((0, 1), (0, -1), (1, 1), (1, -1)):
            grown |= np.roll(thick, by, axis)
        thick = grown
    wide = np.maximum(wide, thick * 1.0)
    # A faint wash gives it body: what faces the light is a little brighter.
    light = towards * 0.55 + up * 0.75 + right * -0.35
    tone = np.where(there, 0.05 + 0.11 * np.clip(normal @ (light / np.linalg.norm(light)), 0, 1), 0)

    def down(x):
        return x.reshape(h // MORE, MORE, w // MORE, MORE).mean((1, 3))
    return np.clip(down(wide) * 1.25, 0, 1), down(tone), (high - low)[:2] / s


def table(name):
    with open(ROOT / f"data/game/{name}.csv", encoding="utf8") as f:
        return list(csv.DictReader(f))


SOURCE = (ROOT / "game/UnitModels.cs").read_text(encoding="utf8")


def slanted(model, wide, high, most):
    """From its front corner and a little above, as large as fits."""
    turn, steep = np.radians(-38), np.radians(24)
    right = np.array((np.cos(turn), 0, np.sin(turn)))
    ahead = np.array((-np.sin(turn), 0, np.cos(turn)))  # from it to the eye, level
    up = np.array((0, np.cos(steep), 0)) - ahead * np.sin(steep)
    flat = model[0].reshape(-1, 3)
    w, h = np.ptp(flat @ right), np.ptp(flat @ up)
    return view(model, right, up, min(most, (wide - 14) / w, (high - 14) / h))


def drawn(model):
    """How much larger than its file the game draws it. Soldiers are drawn larger than life there, so a plan shows them as they are."""
    line = next((l for l in SOURCE.splitlines() if re.search(rf'(new|Flyer)\("{model}"', l)), "")
    found = re.search(rf'"{model}".*?\bScale = ([\d.]+)f', line)
    return float(found[1]) if found and 'Style = "' not in line else 1.0


def kind(unit, model):
    size = np.ptp(model[0].reshape(-1, 3), axis=0)
    if unit["mover"] == "foot":
        return "soldiers"
    if unit["role"] in ("giant",):
        return "giants"
    if unit["mover"] == "fixed":
        most = max(size)
        return "defences" if most < 17 else "buildings" if most < 28 else "great buildings"
    if unit["mover"] == "air":
        return "small aircraft" if max(size) < 7.5 else "aircraft" if size[0] + size[2] < 32.4 else "great aircraft"
    if unit["mover"] == "ship":
        return "ships" if max(size) > 9 else "vehicles"
    return "vehicles" if max(size) < 13 else "great vehicles"


def path_of(model):
    return next(p for p in (MODELS / f"units/{model}.glb", MODELS / f"buildings/{model}.glb") if p.exists())


def metres(value):
    return f"{value:.1f} m"


# The giants are made of parts: these are the numbers of game/GiantModels.cs and src/Rules/Giants.cs.
GIANTS = {"longlight": dict(plane=26, thigh=17, shin=19, hips=[(7, 7), (-7, 7), (7, -7), (-7, -7)], feet=[(15, 15), (-15, 15), (15, -15), (-15, -15)]),
          "domna": dict(plane=15, thigh=9, shin=10, hips=[(9, 10), (-9, 10), (9, 0), (-9, 0), (9, -10), (-9, -10)], feet=[(17, 14), (-17, 14), (17.5, 0), (-17.5, 0), (17, -14), (-17, -14)])}


def giant(name):
    """A giant that stands still, put together as GiantModels.Assemble does it."""
    kit, parts, count = GIANTS[name], [], 0
    slender = name == "longlight"
    unit = lambda v: np.array(v, float) / np.linalg.norm(v)
    body = np.array((0, kit["plane"], 0.0))

    def put(part, at, turn=np.eye(3)):
        nonlocal count
        corners, face, piece = shape(MODELS / f"units/{name}-{part}.glb")
        parts.append((corners @ turn.T + at, face @ turn.T, piece + count))
        count += piece.max() + 1

    def limb(start, way, back, longer=1.0):
        z = unit(way)
        x = unit(np.cross(back, z))
        return start, np.stack([x, np.cross(z, x), z * longer], 1)

    def bend(hip, ankle, upper, lower, towards):
        way = ankle - hip
        far = max(np.linalg.norm(way), abs(upper - lower) + 0.5)
        longer = max(1, far / ((upper + lower) * 0.995))
        upper, lower, way = upper * longer, lower * longer, unit(way)
        along = (far * far + upper * upper - lower * lower) / (2 * far)
        return hip + way * along + unit(towards - way * (towards @ way)) * np.sqrt(max(0, upper * upper - along * along)), longer

    put("body", body)
    if slender:
        for part, at in (("ring", (0, 17, 0)), ("bay", (0, 7, -8)), ("lantern", (0, 26, 0))):
            put(part, body + at)
    else:
        put("stack", body + (0, 18, -7))
        for side, tool, rest in ((1, "hammer", (17, 1, 19)), (-1, "ladle", (-16, 8, 23))):
            shoulder, to = body + (13 * side, 14, 5), body + rest
            elbow, _ = bend(shoulder, to, 11, 12, np.array((side * 0.8, 0.7, -0.7)))
            put("arm", *limb(shoulder, elbow - shoulder, (0, 1, 0)))
            put(tool, *limb(elbow, to - elbow, (0, 1, 0)))
    for (hx, hz), (fx, fz) in zip(kit["hips"], kit["feet"]):
        hip, ankle = body + (hx, 0, hz), np.array((fx, 2, fz), float)
        outward = np.array((hx + (0 if slender else np.sign(hx) * 9), 0, hz), float)
        knee, longer = bend(hip, ankle, kit["thigh"], kit["shin"], unit(outward) + (0, 1.1 if slender else 0.7, 0))
        put("thigh", *limb(hip, knee - hip, (0, 1, 0), longer))
        put("shin", *limb(knee, ankle - knee, outward, longer))
        put("foot", ankle)
    return tuple(np.concatenate([p[n] for p in parts]) for n in range(3))


def apart(model):
    """The file of a soldier holds what he carries beside him: him alone, and each of these things."""
    corners, face, piece = model
    low, high = {}, {}
    for n in np.unique(piece):
        z = corners[piece == n][..., 2]
        low[n], high[n] = z.min(), z.max()
    groups = []
    for n in sorted(low, key=low.get):
        if groups and low[n] < groups[-1][1] + 0.35:
            groups[-1] = (groups[-1][0] + [n], max(groups[-1][1], high[n]))
        else:
            groups.append(([n], high[n]))
    parts = [np.isin(piece, g) for g, _ in groups]
    parts = [(corners[p], face[p], piece[p]) for p in parts]
    body = min(range(len(parts)), key=lambda n: abs(float(np.median(parts[n][0][..., 2]))))
    return parts[body], [p for n, p in enumerate(parts) if n != body]


def soldier(unit, model, army, scale):
    man, things = apart(model)
    views = [view(man, (0, 0, -1), (0, 1, 0), scale), view(man, (1, 0, 0), (0, 1, 0), scale), view(man, (-1, 0, 0), (0, 1, 0), scale), view(man, (0, 0, -1), (-1, 0, 0), scale)]
    size = np.ptp(man[0].reshape(-1, 3), axis=0)
    carried = []
    for thing in things:
        flat = thing[0].reshape(-1, 3)
        wide = float(np.ptp(flat[:, 2]))
        if float(np.ptp(flat[:, 0])) > wide * 1.3:
            carried.append(view(thing, (1, 0, 0), (0, 1, 0), min(scale, 560 / float(np.ptp(flat[:, 0])))))
        elif wide * 1.6 < float(np.ptp(flat[:, 1])):  # staffs lie down
            carried.append(view(thing, (0, 1, 0), (0, 0, 1), min(scale, 560 / float(np.ptp(flat[:, 1])))))
        else:
            carried.append(view(thing, (0, 0, -1), (0, 1, 0), min(scale, 560 / wide)))
    top, x = EDGE + 66, EDGE + 90
    figures, places, names = [], [], []
    room = (WIDE - 2 * EDGE - 120 - sum(v[0].shape[1] for v in views[:3])) // 3
    for v, name in zip(views[:3], ("Side", "Front", "Behind")):
        figures.append(v), places.append((x, top + max(w[0].shape[0] for w in views[:3]) - v[0].shape[0])), names.append(name)
        x += v[0].shape[1] + room
    second = top + max(v[0].shape[0] for v in views[:3]) + GAP + 20
    figures.append(views[3]), places.append((EDGE + 90, second)), names.append("Above")
    x, y, floor = EDGE + 90 + max(views[3][0].shape[1], views[0][0].shape[1]) + 120, second, 0
    for n, v in enumerate(carried):
        if x + v[0].shape[1] > WIDE - EDGE - 480:
            x, y = EDGE + 90 + views[3][0].shape[1] + 120, floor + 20
        figures.append(v), places.append((x, y)), names.append("Carries" if n == 0 else "")
        x += v[0].shape[1] + 60
        floor = max(floor, y + v[0].shape[0])
    high = max(second + 236, second + views[3][0].shape[0] + 30, floor + 20) + EDGE - 10
    return finish(unit, army, scale, "soldiers", high, figures, places, names, (None, float(size[0]), float(size[1])))


def sheet(unit, army):
    model = giant(unit["model"]) if unit["model"] in GIANTS else shape(path_of(unit["model"]), drawn(unit["model"]))
    sort = kind(unit, model)
    scale = KINDS[sort]
    if sort == "soldiers":
        return soldier(unit, model, army, scale)
    # It looks to the left.
    side, front, above = view(model, (0, 0, -1), (0, 1, 0), scale), view(model, (1, 0, 0), (0, 1, 0), scale), view(model, (0, 0, -1), (-1, 0, 0), scale)
    sizes = [v[0].shape for v in (side, front, above)]
    (sh, sw), (fh, fw), (ah, aw) = sizes
    top = EDGE + 66
    free = WIDE - 2 * EDGE - 60 - sw - fw
    assert free > 60, f"{unit['id']}: {sw} + {fw} points are too wide for {sort}"
    left = EDGE + 60 + min(free // 3, 60)
    column = WIDE - EDGE - 30 - fw - min(max(free - 200, 0) // 3, 110)
    second = top + sh + GAP + 26
    beside = left + max(aw, 0) + 70
    room = (WIDE - EDGE - beside, max(ah - 170, 330))
    corner = slanted(model, *room, scale * 1.15)
    high = second + max(ah + 74, corner[0].shape[0] + 236) + EDGE - 10
    places = [(left, top), (column, top), (left, second), (beside + (room[0] - corner[0].shape[1]) // 2, second + max(0, high - EDGE - 236 - second - corner[0].shape[0]) // 2)]
    if left + aw > WIDE - EDGE - 450 or room[0] < 360:  # a long one: the slanted view goes below
        corner = slanted(model, WIDE - 2 * EDGE - 560, 360, scale * 1.15)
        high = second + ah + 74 + max(corner[0].shape[0], 226) + EDGE
        places[3] = (left + (WIDE - 2 * EDGE - 560 - corner[0].shape[1]) // 2, second + ah + 64)
    figures = [side, front, above, corner]
    if sort != "soldiers" and unit["mover"] != "air":  # somebody stands beside it, so that one sees how large it is
        man = view(shape(MODELS / "units/riflemen.glb"), (1, 0, 0), (0, 1, 0), scale)
        between = (left + sw + column) // 2 - man[0].shape[1] // 2
        if column - left - sw > man[0].shape[1] + 30:
            figures.append(man)
            places.append((between, top + sh - man[0].shape[0]))
    return finish(unit, army, scale, sort, high, figures, places, ("Side", "Front", "Above"), (side[2][0], front[2][0], side[2][1]))


def finish(unit, army, scale, sort, high, figures, places, names, measures):
    """Puts the views on paper, with the frame, the measures and the name."""
    ink, wash = np.zeros((high, WIDE), np.float32), np.zeros((high, WIDE), np.float32)
    for (lines, tone, _), (x, y) in zip(figures, places):
        h, w = min(lines.shape[0], high - y), min(lines.shape[1], WIDE - x)
        ink[y:y + h, x:x + w] = np.maximum(ink[y:y + h, x:x + w], lines[:h, :w])
        wash[y:y + h, x:x + w] = np.maximum(wash[y:y + h, x:x + w], tone[:h, :w])

    # Paper: a grid of one and five m, a little darker to the edges.
    paper = np.tile(np.array(PAPER, np.float32), (high, WIDE, 1))
    ys, xs = np.mgrid[0:high, 0:WIDE]
    paper *= (1.08 - 0.22 * (((xs / WIDE - .5) * 1.5) ** 2 + ((ys / high - .5) * 1.5) ** 2))[..., None]
    step = scale * next(m for m in (0.1, 0.5, 1, 5, 10) if m * scale >= 18)
    for lines, by, strength in ((xs, step, 6), (xs, step * 5, 9), (ys, step, 6), (ys, step * 5, 9)):
        paper += ((lines % by) < 1)[..., None] * strength
    page = paper + (np.array(LIGHT) - paper) * np.maximum(wash, ink * 0.95)[..., None]
    page = Image.fromarray(np.clip(page, 0, 255).astype(np.uint8))
    pen = ImageDraw.Draw(page)
    soft, line = (150, 184, 216), (120, 158, 196)
    for inset, width in ((14, 1), (20, 3)):
        pen.rectangle((inset, inset, WIDE - 1 - inset, high - 1 - inset), outline=line, width=width)
    small, normal = font(20), font(24)

    def across(x0, x1, y, text, frm):
        for x in (x0, x1):
            pen.line((x, frm, x, y + 7), fill=line)
        pen.line((x0, y, x1, y), fill=soft)
        for x, way in ((x0, 1), (x1, -1)):
            pen.polygon([(x, y), (x + 11 * way, y - 4), (x + 11 * way, y + 4)], fill=soft)
        wide = pen.textlength(text, normal)
        middle = (x0 + x1) / 2
        if x1 - x0 > wide + 50:
            pen.rectangle((middle - wide / 2 - 8, y - 3, middle + wide / 2 + 8, y + 3), fill=page.getpixel((int(middle), int(y) + 9)))
            pen.text((middle, y), text, LIGHT, normal, "mm")
        else:
            pen.text((middle, y + 10), text, LIGHT, normal, "mt")

    def upright(y0, y1, x, text, frm):
        for y in (y0, y1):
            pen.line((frm, y, x - 7, y), fill=line)
        pen.line((x, y0, x, y1), fill=soft)
        for y, way in ((y0, 1), (y1, -1)):
            pen.polygon([(x, y), (x - 4, y + 11 * way), (x + 4, y + 11 * way)], fill=soft)
        wide = int(pen.textlength(text, normal)) + 8
        note = Image.new("L", (wide, 34))
        ImageDraw.Draw(note).text((wide / 2, 17), text, 255, normal, "mm")
        note = note.rotate(90, expand=True)
        page.paste(LIGHT, (int(x) - 36, int((y0 + y1) / 2 - note.height / 2)), note)

    pad = 6
    for (x, y), v, name in zip(places, figures, names):
        pen.text((x + pad, y - 34), name.upper(), soft, small)
    l, w, h = measures
    if unit["mover"] != "air":  # the ground, or the bottom of the keel
        for (x, y), v in list(zip(places, figures))[:3 if l is None else 2]:
            pen.line((x - 26, y + v[0].shape[0] - pad, x + v[0].shape[1] + 26, y + v[0].shape[0] - pad), fill=soft)
    (left, top), tall = places[0], figures[0][0].shape[0]
    upright(top + pad, top + tall - pad, left - 26, metres(h), left - 2)
    if l is not None:
        (_, second), (ah, _) = places[2], figures[2][0].shape
        across(left + pad, left + pad + l * scale, second + ah + 22, metres(l), second + ah - 2)
        upright(second + pad, second + pad + w * scale, left - 26, metres(w), left - 2)

    # The box with the name.
    box = (WIDE - EDGE - 440, high - EDGE - 206, WIDE - EDGE, high - EDGE)
    pen.rectangle(box, fill=tuple(int(c * 0.86) for c in PAPER), outline=soft, width=2)
    x, y = box[0] + 22, box[1] + 14
    size = 52
    while pen.textlength(unit["name"].upper(), font(size, True)) > 396:
        size -= 2
    pen.text((x, y + 26), unit["name"].upper(), LIGHT, font(size, True), "lm")
    pen.line((box[0], y + 62, box[2], y + 62), fill=soft)
    pen.text((x, y + 74), army, LIGHT, normal)
    pen.text((x, y + 106), (f"Length {metres(l)}   Width {metres(w)}   " if l is not None else "") + f"Height {metres(h)}", soft, small)
    bar = next(m for m in (0.5, 1, 2, 5, 10, 20, 50) if m * scale >= 90)
    for n in range(2):
        pen.rectangle((x + n * bar * scale / 2, y + 150, x + (n + 1) * bar * scale / 2, y + 158), fill=LIGHT if n else None, outline=LIGHT)
    pen.text((x + bar * scale + 14, y + 154), f"{bar:g} m", LIGHT, small, "lm")
    return page, sort


ARMIES = {"nato": "NATO", "soviet": "Soviet Union", "none": "", "all": "All countries", "usa": "United States", "north-korea": "North Korea"}


def make(unit):
    page, sort = sheet(unit, ARMIES.get(unit["army"], unit["army"].title()))
    OUT.mkdir(parents=True, exist_ok=True)
    page.save(OUT / f"plan-{unit['id']}.webp", quality=72, method=6)
    return f"{unit['id']}: {sort}, {page.width} x {page.height}, {(OUT / f'plan-{unit['id']}.webp').stat().st_size // 1024} KB"


if __name__ == "__main__":
    names = sys.argv[1:]
    from wiki import WITHOUT  # who has no page
    units = [u for u in table("units") if (not names or u["id"] in names) and u["role"] != "isle" and (names or u["id"] not in WITHOUT)]
    raster()
    if len(units) < 3:
        for u in units:
            print(make(u))
    else:
        with ProcessPoolExecutor(3) as pool:
            for text in pool.map(make, units):
                print(text)
