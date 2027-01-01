#!/usr/bin/env python3
"""Makes the soldiers with Blender. Only for those who change one: the finished files are in game/assets/units. See docs/soldiers.md.

    /opt/blender/bin/python tools/soldiers/recruit.py [--quick] [--out=FOLDER] [NAME ...]     all or some, one to three minutes each
    ... --paint NAME ...                                                                    only new paint, on what was baked the last time
"""
import sys
import time
from pathlib import Path

import body  # first: it brings Blender
import bake
import bpy
import kit
import numpy as np
from mathutils.bvhtree import BVHTree
import paints
from pack_models import OUT, write_import_settings
from rig import *  # noqa: F401,F403
from rig import ARM_L, ARM_R, BELLY, CAPE, CHEST, FOOT_L, FOOT_R, FORE_L, FORE_R, HAND_L, HAND_R, HEAD, HIPS, SHIN_L, SHIN_R, TAIL, THIGH_L, THIGH_R, unit

import paint


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def follow(bones, part, p):
    """Which two bones move each point, and how much the second one does. p: points."""
    first, second, w = np.zeros(len(p), int), np.zeros(len(p), int), np.zeros(len(p))
    chain, up = part % 100, bones.stilts

    def bend(x, spots):
        """spots: (bone before, bone after, where, how wide), in order along x."""
        first[:] = second[:] = spots[0][0]
        for a, b, at, wide in spots:
            t = step(at - wide, at + wide, x)
            first[t > 0], second[t > 0], w[t > 0] = a, b, t[t > 0]
    if chain < 32:
        first[:] = second[:] = chain
    elif chain in (body.ARMS_L, body.ARMS_R):
        side, bone = (1, (ARM_L, FORE_L, HAND_L)) if chain == body.ARMS_L else (-1, (ARM_R, FORE_R, HAND_R))
        d = bones.down * [side, 1, 1]
        x = (p - bones.arm * [side, 1, 1]) @ d
        elbow, wrist = np.linalg.norm(bones.elbow - bones.arm), np.linalg.norm(bones.wrist - bones.arm)
        bend(x, [(CHEST, bone[0], -0.012, 0.055), (bone[0], bone[1], elbow, 0.055), (bone[1], bone[2], wrist - 0.012, 0.048)])
    elif chain in (body.LEGS_L, body.LEGS_R):
        side, bone = (1, (THIGH_L, SHIN_L, FOOT_L)) if chain == body.LEGS_L else (-1, (THIGH_R, SHIN_R, FOOT_R))
        bend(-p[:, 1], [(HIPS, bone[0], -bones.hip[1] - 0.005, 0.075), (bone[0], bone[1], -bones.knee[1], 0.060), (bone[1], bone[2], -bones.ankle[1] - 0.012, 0.035)])
    elif chain == body.TORSO:
        bend(p[:, 1] - up, [(HIPS, BELLY, 1.035, 0.055), (BELLY, CHEST, 1.170, 0.070), (CHEST, HEAD, 1.560, 0.050)])
    elif chain == body.SKIRT:
        around = np.degrees(np.arctan2(np.abs(p[:, 0]), p[:, 2]))
        behind, low = step(88, 142, around), p[:, 1] - up < 0.90
        leg = np.where(p[:, 0] > 0, PANEL_L, PANEL_R)
        first[:], second[:], w[:] = leg, TAIL, behind
        middle = (around < 60) & (np.abs(p[:, 0]) < 0.10) & (behind == 0)
        first[middle], second[middle], w[middle] = PANEL_R, PANEL_L, step(-0.10, 0.10, p[middle, 0])
        first[~low], second[~low], w[~low] = HIPS, HIPS, 0
    elif chain == body.CLOAK:
        first[:], second[:], w[:] = CHEST, CAPE, step(1.46, 1.30, p[:, 1] - up)
    else:
        raise ValueError(f"no chain {chain}")
    # The bone that counts more comes first.
    swap = w > 0.5
    first[swap], second[swap], w[swap] = second[swap], first[swap].copy(), 1 - w[swap]
    second[w < 0.004] = first[w < 0.004]
    return first, second, w


def finish(model, out, kept, ground, larger, took):
    """As in tools/blender/bake.py, but each point knows its bones, and each face what it is made of."""
    began = time.time()
    data, side, over, area = kept["data"], kept["side"], kept["over"], kept["area"]
    model.paints, model.sizes = kept["paints"], kept["sizes"]
    paints.GROUND[0] = ground and model.dusty
    colour, detail = paints.cover(model, data, kept["far"], larger, density=np.sqrt(area) * side * over)
    known = data["local"][..., 2] > 0
    if over > 1:
        fold = lambda x: x.reshape(side, over, side, over, -1).mean((1, 3))
        share = fold(known.astype(float))[..., 0]
        colour, detail = (fold(p * known[..., None]) / np.maximum(share, 1e-9)[..., None] for p in (colour, detail))
        known = share > 0
    colour, detail = bake.grown(colour, known)[::-1], bake.grown(detail, known)[::-1]
    kinds = np.array([paint.kind_of(name) for name in model.paints], float)
    levels = []
    for level in range(4):
        rows = []
        for (first, last), part, s in kept["meshes"][level // 2]:
            if not first <= level <= last:
                continue
            all_, patch = nearer(s) if level == 0 else (np.concatenate([s.places, s.normals, s.uv], 2)[s.shown], s.patch[s.shown])
            places = all_[..., :3] - aside(part)
            a, b, w = follow(model.bones, part, places.reshape(-1, 3))
            extra = np.stack([a + 32 * b, (kinds[patch][:, None].repeat(3, 1).reshape(-1) + 8 * (part // 100)) + 0.9 * w], 1).reshape(-1, 3, 2)
            rows.append(np.concatenate([places, all_[..., 3:6], all_[..., 6:] * [1, -1] + [0, 1], extra], 2))
        if not rows:
            continue
        rows = np.concatenate(rows).reshape(-1, 10).astype("<f4")
        _, first, same = np.unique(np.round(rows, 5), axis=0, return_index=True, return_inverse=True)
        one = rows[first]
        levels.append((level, [one[:, :3].copy(), one[:, 3:6].copy(), one[:, 6:8].copy(), one[:, 8:].copy(), same.reshape(-1).astype("<u4")]))
    if len(levels) == 4 and len(levels[0][1][4]) == len(levels[1][1][4]):
        levels = levels[1:]    # the finest two are the same: once is enough
    out.parent.mkdir(parents=True, exist_ok=True)
    kit.write_glb(out.with_suffix(".glb"), levels, True)
    byte = lambda p: (np.clip(p, 0, 1) * 255 + 0.5).astype("u1")
    kit.save(out.with_name(out.name + "_colour.webp"), byte(colour))
    kit.save(out.with_name(out.name + "_detail.webp"), byte(detail), 90)
    size = sum(p.stat().st_size for p in out.parent.glob(out.name + "[._]*") if p.suffix in (".glb", ".webp"))
    print(f"{out.name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels) + f", dense {kept['dense']}, {np.sqrt(area) * side:.0f} points a m, {size // 1024} KB, {took:.0f} s + {time.time() - began:.0f} s", flush=True)


def nearer(s, longest=0.036, least=0.0030, rounds=2):
    """The shape for the nearest twenty: its triangles are cut where the dense shape lies away from them, and every corner goes onto the dense shape. So folds, fingers and faces have a real outline there.
    Its light still comes from the smooth normals and the baked picture, so nothing changes in the way it is lit. What is new is cut along whole edges, or it would tear."""
    dense = getattr(s, "dense", None)
    rows = np.concatenate([s.places, s.normals, s.uv], 2)[s.shown]
    patch = s.patch[s.shown]
    if dense is None or len(dense) < 3 * len(s.places) or not len(rows):
        return rows, patch
    tree = BVHTree.FromPolygons(dense.reshape(-1, 3).tolist(), np.arange(len(dense) * 3).reshape(-1, 3).tolist())
    key = lambda p: tuple(np.round(p * 20000).astype(int))
    way = {}
    for p, n in zip(rows[..., :3].reshape(-1, 3), rows[..., 3:6].reshape(-1, 3)):
        way[key(p)] = way.get(key(p), 0) + n
    onto = {}

    def moved(p, n):
        """The place on the dense shape, as seen along the normal."""
        k = key(p)
        if k not in onto:
            n = unit(n)
            hits = [tree.ray_cast(p - n * 0.0, n * side, 0.030) for side in (1, -1)]
            hits = [np.array(h[0]) for h in hits if h[0] is not None]
            onto[k] = min(hits, key=lambda h: np.linalg.norm(h - p)) if hits else p
        return onto[k]
    for _ in range(rounds):
        mark = {}

        def split(a, b):
            ka, kb = key(a[:3]), key(b[:3])
            k = (ka, kb) if ka < kb else (kb, ka)
            if k not in mark:
                middle, n = (a[:3] + b[:3]) / 2, way[ka] + way[kb]
                far = np.linalg.norm(a[:3] - b[:3])
                mark[k] = far > longest and np.linalg.norm(n) > 1e-6 and np.linalg.norm((moved(middle, n) - middle) - ((moved(a[:3], way[ka]) - a[:3]) + (moved(b[:3], way[kb]) - b[:3])) / 2) > least
                if mark[k]:
                    way.setdefault(key(middle), n)
            return mark[k]
        out, kinds = [], []
        for three, kind in zip(rows, patch):
            cut = [split(three[n], three[(n + 1) % 3]) for n in range(3)]
            half = [(three[n] + three[(n + 1) % 3]) / 2 for n in range(3)]
            a, b, c = three
            if sum(cut) == 0:
                new = [three]
            elif sum(cut) == 3:
                new = [(a, half[0], half[2]), (half[0], b, half[1]), (half[2], half[1], c), (half[0], half[1], half[2])]
            elif sum(cut) == 1:
                n = cut.index(True)
                new = [(three[n], half[n], three[(n + 2) % 3]), (half[n], three[(n + 1) % 3], three[(n + 2) % 3])]
            else:
                n = cut.index(False)    # the edge that stays whole
                p, q, r_ = three[n], three[(n + 1) % 3], three[(n + 2) % 3]
                h1, h2 = half[(n + 1) % 3], half[(n + 2) % 3]
                new = [(h2, h1, r_), (p, q, h1), (p, h1, h2)]
            out.extend(np.array(t) for t in new)
            kinds.extend([kind] * len(new))
        rows, patch = np.array(out), np.array(kinds)
    for t in rows:
        for p in t:
            p[:3] = moved(p[:3].copy(), way[key(p[:3])])
    size = np.linalg.norm(rows[..., 3:6], axis=2, keepdims=True)
    rows[..., 3:6] /= np.maximum(size, 1e-9)
    area = np.linalg.norm(np.cross(rows[:, 1, :3] - rows[:, 0, :3], rows[:, 2, :3] - rows[:, 0, :3]), axis=1)
    good = area > 1e-10
    return rows[good], patch[good]


def aside(part):
    """While they are baked, things that only some of a squad have stand 8 m behind each other, or the cap of one would throw its shade on the face of another."""
    return np.array([0.0, 0.0, 8.0 * (part // 100)])


def clean(model, shape, quality, soup_of=kit.soup_of):
    """Folds can press a triangle flat, and Blender falls over one with two equal corners."""
    if quality == kit.DENSE and hasattr(shape, "was_dense"):    # it takes long, so it is made once
        return shape.was_dense
    soup = soup_of(model, shape, quality)
    at = np.round(soup.places, 5)
    good = (np.abs(at - np.roll(at, 1, 1)).sum(2) > 0).all(1)
    soup = kit.Soup(soup.places[good] + aside(shape.part), soup.normals[good], soup.patch[good], soup.local[good])
    if quality == kit.NEAR and shape.levels[0] == 0:    # what it looks like when everything is there: see nearer
        shape.was_dense = clean(model, shape, kit.DENSE)
        soup.dense = shape.was_dense.places
    return soup


def unwrap(places, starts, weights, size, unwrap_=kit.unwrap, object_=kit._object):
    """Laying the shapes flat needs no normals of their own, and Blender can fall over them."""
    kit._object = lambda name, places, normals, uv: bare(name, places, uv)
    try:
        return unwrap_(places, starts, weights, size)
    finally:
        kit._object = object_


def bare(name, places, uv):
    # kit.unwrap moves each shape 100 m farther than the last. So far out a leaf loses its form, and Blender never comes back:
    # they go into rows, 5 m from each other.
    shape = np.round(places[..., 0].mean(1) / 100)
    places = places + np.stack([-100 * shape + 5 * (shape % 32), 0 * shape, 5 * (shape // 32)], 1)[:, None]
    flat = places.reshape(-1, 3)
    _, first, same = np.unique(np.round(flat, 5), axis=0, return_index=True, return_inverse=True)
    data = bpy.data.meshes.new(name)
    data.from_pydata(flat[first].tolist(), [], same.reshape(-1, 3).tolist())
    data.uv_layers.new(name="map").data.foreach_set("uv", uv.reshape(-1).astype("f4"))
    thing = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(thing)
    return thing


bake.finish, bake.soup_of, bake.unwrap = finish, clean, unwrap


def main():
    import countries
    import crews
    import nato
    import soviet
    men = nato.MEN | soviet.MEN | countries.MEN | crews.MEN
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    out = next((Path(a[6:]) for a in sys.argv if a.startswith("--out=")), OUT / "units")
    for name in words or men:
        how = (men[name](), out / name, True, 1.65)
        if "--paint" in sys.argv:
            bake.repaint(*how)
        else:
            bake.build(*how, quick="--quick" in sys.argv)
    if out == OUT / "units":
        write_import_settings()


if __name__ == "__main__":
    main()
