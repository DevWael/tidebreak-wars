"""The second half of tools/blender: puts the shapes together, bakes them, paints the result and writes the files of the game."""
import pickle
import tempfile
import time
from pathlib import Path

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from PIL import Image

from kit import DENSE, FAR, FARTHER, MADE, NEAR, Oven, Soup, _object, save, seen_faces, soup_of, unwrap, write_glb
from make_models import Spot, noise, smooth
import fast
import make_models
import paints
import shapes
import wear
import weathered

make_models.noise = shapes.noise = paints.noise = wear.noise = weathered.noise = fast.noise


KEPT = Path(tempfile.gettempdir()) / "tidebreak-bakes"
DULL = {"dark", "rubber", "gun", "black", "rope", "blade", "tread"}    # even and dark: half as many points do


def meet(model, quality):
    """The shapes of one quality: a list of (shape, soup, number of the shape whose texture it wears)."""
    made, where = [], {id(s): n for n, s in enumerate(model.shapes)}
    for n, shape in enumerate(model.shapes):
        first, last = shape.levels
        if first > last or quality == DENSE and first > 0 or quality == NEAR and (shape.baked or first > 1) or quality == FAR and (shape.baked or last < 2):
            made.append(None)
        elif shape.mirror:
            of = where[id(shape.mirror)]
            base = made[of]
            made.append((shape, base[1].mirrored(), base[2]))
        else:
            soup, of = soup_of(model, shape, quality), shape.stamp
            if of is not None and (made[of] is None or len(made[of][1].places) != len(soup.places)):
                of = None    # cut into other triangles than the first one of its name, so it cannot wear the same piece of texture
            made.append((shape, soup, n if of is None else of))
    return made


def drop_hidden(model, made, below):
    """Leaves out what nobody can see. Shapes that share a texture lose a triangle only when it is hidden on all of them."""
    seen = {}
    levels = {level for m in made if m for level in range(m[0].levels[0], m[0].levels[1] + 1)}
    for part, level in sorted({(m[0].part, level) for m in made if m for level in levels}):
        # Each level by itself: what is only on level 2 must not hide what is only on level 3.
        mine = [m for m in made if m and m[0].part == part and m[0].levels[0] <= level <= m[0].levels[1]]
        if not mine:
            continue
        places = np.concatenate([m[1].places for m in mine])
        tree = BVHTree.FromPolygons(places.reshape(-1, 3).tolist(), np.arange(len(places) * 3).reshape(-1, 3).tolist())
        shown, start = seen_faces(places, tree, below), 0
        for shape, soup, of in mine:
            now = shown[start:start + len(soup.places)] | shape.keep
            start += len(soup.places)
            assert of not in seen or len(seen[of]) == len(now), "with m.same(...): two shapes are cut into different triangles"
            seen[of] = seen.get(of, False) | now
    for m in made:
        if m:
            m[1].shown = seen[m[2]]
    lost = [(model.paints[m[1].patch[0]], m[1].places.mean((0, 1)).round(1).tolist()) for m in made if m and not m[1].shown.any()]
    if lost:
        print(f"  nobody can see {len(lost)} shapes (inside of others, or inside out), such as {lost[:8]}")


def quiet(picture):
    """Takes the grain out of the shade: each point becomes the middle one of the nine around it that were measured."""
    p = picture[..., 0]
    around = np.stack([np.roll(p, (i, j), (0, 1)) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    around = np.where(around > 0, around, p)
    return np.where(p > 0, np.sort(around, 0)[2:7].mean(0), 0)[..., None].repeat(3, 2)


def grown(picture, known):
    """Fills what is empty between the pieces with the colours beside it, so that small versions of the picture stay clean."""
    levels, side = [(picture * known[..., None], known.astype(float))], len(picture)
    while side % 2 == 0:
        side //= 2
        p, k = levels[-1]
        fold = lambda x: x.reshape(side, 2, side, 2, -1).sum((1, 3))
        p, k = fold(p), fold(k)[..., 0]
        levels.append((p / np.maximum(k, 1e-9)[..., None] * (k > 0)[..., None], (k > 0).astype(float)))
    p, k = levels[-1]    # 1 point, or 3 x 3 of a picture of 1536
    full = np.where(k[..., None] > 0, p, p.sum((0, 1)) / max(k.sum(), 1))
    for p, k in levels[-2::-1]:
        full = full.repeat(2, 0).repeat(2, 1)
        full = np.where(k[..., None] > 0, p, full)
    return full


def build(model, out, ground=True, larger=1.0, quick=False, below=None):
    """larger: a small thing is painted as if it were so many times its size. quick: a rough texture, to look at the shape."""
    began = time.time()
    model.hold = []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    near, far, dense = meet(model, NEAR), meet(model, FAR), meet(model, DENSE)
    below = not ground if below is None else below
    drop_hidden(model, near, below)
    drop_hidden(model, far, below)
    side = model.size // (2 if quick else 1)
    # One layout for both.
    unique, starts, weights = [], [0], []
    for made, fine in ((near, 1.0), (far, 0.48)):
        for n, m in enumerate(made):
            if m and m[2] == n and m[1].shown.any():
                unique.append((made, n))
                starts.append(starts[-1] + int(m[1].shown.sum()))
                names = [model.paints[p].removeprefix("edge:") for p in np.unique(m[1].patch)]
                weights.append(fine * (0.55 if all(name in DULL for name in names) else 1.0) * max(model.sharper.get(name, 1.0) for name in names))
    laid = unwrap(np.concatenate([made[n][1].places[made[n][1].shown] for made, n in unique]), np.array(starts), np.array(weights), side)
    for (made, n), a, b in zip(unique, starts[:-1], starts[1:]):
        soup = made[n][1]
        soup.uv = np.zeros(soup.places.shape[:2] + (2,))
        soup.uv[soup.shown] = laid[a:b]
    for made in (near, far):
        for m in made:
            if m and m[1].uv is None and m[1].shown.any():
                first = made[m[2]][1].uv
                m[1].uv = first[:, ::-1] if m[0].mirror else first
                if m[0].mirror and m[0].mirror.stamp is not None:
                    m[1].uv = first[:, ::-1]
    # What is baked, and what it is baked onto.
    over = 1 if quick or side > 1024 else 2
    oven = Oven(side * over)
    tags = lambda soup: np.concatenate([soup.local, np.repeat(soup.patch[:, None, None] + 1.0, 3, 1)], 2)
    join = lambda soups, get: np.concatenate([get(s) for s in soups])

    def dense_object(name, soups):
        thing = _object(name, join(soups, lambda s: s.places), join(soups, lambda s: s.normals), join(soups, tags))
        thing.data.materials.append(oven.paint)
        return thing
    everything = dense_object("dense", [m[1] for m in dense if m])
    solid = dense_object("solid", [m[1] for m in dense if m and not m[0].thin])
    if ground:
        oven.ground = _object("ground", np.array([[[-90, 0, -90], [0, 0, 180], [90, 0, -90]]], float), np.zeros((1, 3, 3)) + [0, 1, 0])
    size = (side * over,) * 2
    data = {name: np.zeros(size + (3,), "f4") for name in ("place", "normal", "local", "edges", "shade", "bumps")}
    far_away = np.zeros(size, bool)
    for made, source, reach, rim, deep in ((near, everything, 0.035, 0.035, 0.12), (far, solid, 0.20, 0.10, 0.35)):
        soups = [m[1] for n, m in enumerate(made) if m and m[2] == n and m[1].shown.any()]
        if not soups:
            continue
        pick = lambda get: join(soups, lambda s: get(s)[s.shown])
        light = _object("light", pick(lambda s: s.places), pick(lambda s: s.normals), None, pick(lambda s: s.uv))
        oven.rim.inputs["Distance"].default_value, oven.deep.inputs["Distance"].default_value = rim / larger, deep / larger
        # Where a point is on the model, the light shape knows as well as the dense one.
        own, covered = fast.draw(pick(lambda s: s.uv), pick(lambda s: np.concatenate([s.places, s.normals, tags(s)], 2)), side * over)
        found = oven.bake("local", light, source, reach=reach / larger)
        hit = (found[..., 2] > FARTHER + 0.5) & covered
        put = lambda name, new, where: np.copyto(data[name], new, where=where[..., None])
        put("local", own[..., 6:] + FARTHER, covered)
        put("local", found, hit)
        put("place", own[..., :3] + FARTHER, covered)
        put("normal", own[..., 3:6] + FARTHER, covered)
        data["edges"][covered], data["shade"][covered], data["bumps"][covered] = 1, 0.7, (0.5, 0.5, 1)
        put("bumps", oven.bake("BUMPS", light, source, 1, reach / larger), hit)
        # Edges and shade are soft: half the size with more rays is quieter in the same time.
        double = lambda p: p.repeat(over, 0).repeat(over, 1)
        rims = double(oven.bake("edges", light, source, 3 if quick else 6, reach / larger, side))
        put("edges", rims, hit & (rims[..., 0] > 0))
        bpy.context.scene.world = bpy.context.scene.world or bpy.data.worlds.new("sky")
        bpy.context.scene.world.light_settings.distance = 5.0 / larger
        rough = oven.bake("SHADE", light, source, 12 if quick else 32, reach / larger, side // 2)
        real = rough[..., 0] > 0.004
        if real.any():
            soft = grown(quiet(rough * real[..., None]), real)[..., 0]
            soft = np.asarray(Image.fromarray(soft.astype("f4")).resize((side * over,) * 2, Image.BICUBIC)).clip(0, 1)
            put("shade", soft[..., None].repeat(3, 2), covered)
        far_away |= covered & (made is far)
        bpy.data.objects.remove(light)
    # Kept, so that --paint can try other colours without baking again.
    kept = dict(data=data, far=far_away, side=side, over=over, area=area_of(unique), paints=model.paints, sizes=model.sizes, dense=sum(len(m[1].places) for m in dense if m),
                meshes=[[(m[0].levels, m[0].part, m[1]) for m in made if m and m[1].shown.any()] for made in (near, far)])
    KEPT.mkdir(parents=True, exist_ok=True)
    (KEPT / f"{out.name}.pickle").write_bytes(pickle.dumps(kept))
    finish(model, out, kept, ground, larger, time.time() - began)


def repaint(model, out, ground=True, larger=1.0):
    """Only the paint, on what was baked the last time. The shapes must be the same."""
    finish(model, out, pickle.loads((KEPT / f"{out.name}.pickle").read_bytes()), ground, larger, 0)


LIT = ("lamp", "glow", "ember", "lantern", "pane", "light", "sign")    # parts of the names of paints that shine or carry letters: they are small, and missed at once


def lighter(near, share=0.785, most=0.006, paints_=()):
    """Which shapes level 1 leaves out: those with the least surface for their triangles, until it has this share of the triangles of
    level 0. Never one that level 2 shows, or it would come and go twice, and none with more than this part of the whole
    surface: the skin of a wing can be a shape of the near levels too.
    Only for models that ask for it (m.lighter = True): look at level 1 afterwards, a cap or a sign can be missing."""
    area = {id(s): np.linalg.norm(np.cross(s.places[:, 1] - s.places[:, 0], s.places[:, 2] - s.places[:, 0]), axis=1)[s.shown].sum() / 2 for _, _, s in near}
    count = lambda level: sum(int(s.shown.sum()) for (first, last), _, s in near if first <= level <= last)
    much, enough, whole, out = count(1), count(0) * share, sum(area.values()), set()
    for (first, last), _, s in sorted(near, key=lambda n: area[id(n[2])] / n[2].shown.sum()):
        if much > enough and first <= 1 == last and area[id(s)] < most * whole and not any(word in paints_[p] for p in set(s.patch) for word in LIT):
            out.add(id(s))
            much -= int(s.shown.sum())
    print(f"  level 1 leaves out {len(out)} shapes with {sum(area[n] for n in out) / whole:.1%} of the surface")
    return out


def finish(model, out, kept, ground, larger, took):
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
    colour, detail = grown(colour, known)[::-1], grown(detail, known)[::-1]    # pictures begin at the top, Blender at the bottom
    levels, left_out = [], lighter(kept["meshes"][0], paints_=model.paints) if model.lighter else set()
    for level in model.kept:
        rows = []
        for (first, last), part, s in kept["meshes"][level // 2]:
            if first <= level <= last and not (level == 1 and id(s) in left_out):
                team = np.array([model.paints[p].endswith("team") for p in s.patch], float)
                if model.told:
                    team = team * 0.5 + np.array([MADE.get(model.paints[p].removeprefix("edge:"), 1) for p in s.patch]) / 32
                extra = np.stack([np.full(len(team), float(part)), team], 1)[:, None].repeat(3, 1)
                rows.append(np.concatenate([s.places, s.normals, s.uv * [1, -1] + [0, 1], extra], 2)[s.shown])
        for corners, normal, spots, code, team, part, (first, last) in model.signs:
            if first <= level <= last:
                quad = np.concatenate([corners, np.repeat(normal[None], 4, 0), spots, np.repeat([[float(part), 0.5 * team + code / 32]], 4, 0)], 1)
                rows.append(quad[[0, 1, 2, 0, 2, 3]].reshape(2, 3, 10))
        if not rows:
            continue
        rows = np.concatenate(rows).reshape(-1, 10).astype("<f4")
        _, first, same = np.unique(np.round(rows, 5), axis=0, return_index=True, return_inverse=True)
        one = rows[first]
        levels.append((level, [one[:, :3].copy(), one[:, 3:6].copy(), one[:, 6:8].copy(), one[:, 8:].copy(), same.reshape(-1).astype("<u4")]))
    out.parent.mkdir(parents=True, exist_ok=True)
    write_glb(out.with_suffix(".glb"), levels, True)
    byte = lambda p: (np.clip(p, 0, 1) * 255 + 0.5).astype("u1")
    save(out.with_name(out.name + "_colour.webp"), byte(colour))
    save(out.with_name(out.name + "_detail.webp"), byte(detail), 92)
    bytes_ = sum(p.stat().st_size for p in out.parent.glob(out.name + "[._]*") if p.suffix in (".glb", ".webp"))
    print(f"{out.name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels) + f", dense {kept['dense']}, "
          f"{np.sqrt(area) * side:.0f} points a m, {bytes_ // 1024} KB, {took:.0f} s + {time.time() - began:.0f} s", flush=True)


def area_of(unique):
    """How much of the picture a square metre gets on the near levels."""
    flat = lambda p: np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1).sum()
    made, n = max((u for u in unique if u[0] is unique[0][0]), key=lambda u: flat(u[0][u[1]][1].places[u[0][u[1]][1].shown]))
    soup = made[n][1]
    uv = soup.uv[soup.shown]
    return flat(np.concatenate([uv, np.zeros(uv.shape[:2] + (1,))], 2)) / flat(soup.places[soup.shown])
