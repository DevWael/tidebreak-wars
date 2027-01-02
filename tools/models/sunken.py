#!/usr/bin/env python3
"""
Builds the drowned harbour of the fourth campaign, into game/assets/scenery: warm limestone that lay in the sea for ages. The harbour is invented:
no gods, no writing, no signs of a faith, and no copy of a real building.

    /opt/blender/bin/python tools/models/sunken.py                      all of them
    /opt/blender/bin/python tools/models/sunken.py sunk-wall --quick    one, with a small and rough texture
    THREADS=3 ...                                                      leaves the rest of the machine to somebody else

Metres, y up, front at +z, y = 0 is the ground. Each model is first clay (a distance for every place, with the words of tools/faces/sculpt.py). A dense
surface of it is thinned to the levels 1, 2 and 3, and every point of the texture looks up in the clay how it is bent, how much of the sky it sees and how
deep in a crack it lies. So the weed ends at the same height on every stone. There is no level 0: scenery does not use it, and a level that is missing
looks like the next one.
"""
import os
import sys
import time
from pathlib import Path

os.environ.setdefault("OMP_NUM_THREADS", "1")       # the clay is asked by many threads already
import bpy  # noqa: E402  first: it brings mathutils with it
import numpy as np  # noqa: E402

here = Path(__file__).resolve().parent
sys.path[:0] = [str(here.parent), str(here.parent / "blender"), str(here.parent / "faces")]
import fast  # noqa: E402
from bake import grown  # noqa: E402
from kit import _choose, _object, save, unwrap  # noqa: E402
from pack_models import OUT as ASSETS, write_glb, write_import_settings  # noqa: E402
from sculpt import ask, ball, block, cut, join, mesh, meet, rod, slope, step, tube, turn  # noqa: E402, F401

QUICK = "--quick" in sys.argv
OUT = ASSETS / "scenery"
MODELS = {}
STONE, BRONZE, CLAY, IRON, SHADE = range(5)
F = np.float32


def model(name, size, triangles, low, high, fine, **more):
    def keep(f):
        MODELS[name] = dict(size=size, triangles=triangles, low=low, high=high, fine=fine, make=f, **more)
        return f
    return keep


def colour(c):
    return np.array([int(c[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def noise(p, size, seed, octaves=3):
    """-1 to 1."""
    return (fast.noise(p, size, seed, octaves) * 2 - 1).astype(F)


def luck(*n):
    return float(np.modf(np.abs(np.sin(sum(a * b for a, b in zip(n, (127.1, 311.7, 74.7, 19.3))) + 3.1) * 43758.5453))[0])


def near(p, stones, far=1.0):
    """Many stones at once: (middle, half its size, roundness, turn or None). Only those that can be the nearest are asked."""
    c, r = (p.min(0) + p.max(0)) / 2, np.linalg.norm(p.max(0) - p.min(0)) / 2
    away = np.array([np.linalg.norm(np.maximum(np.abs(c - s[0]) - (np.asarray(s[1]) if s[3] is None else np.linalg.norm(s[1])), 0)) for s in stones])
    d = np.full(len(p), 1e6, F)
    for n in np.flatnonzero(away - r <= away.min() + r + far):
        at, half, round_, turned = stones[n]
        d = np.minimum(d, block(p, at, half, round_, turned))
    return d


def mortar(stones, more=(0.06, 0.03, -0.10), move=(0, -0.06, 0)):
    """What fills the cracks between them, a little below their faces: or each crack would be a room of its own."""
    return stones + [(tuple(np.add(at, move)), tuple(np.add(half, more)), 0.03, turned) for at, half, _, turned in stones]


def worn(p, d, much=1.0, seed=3):
    """What the sea did: soft hollows, small holes, and now and then a piece that broke off."""
    n = noise(p, 1.5, seed)
    return d + much * (0.085 * n + 0.035 * noise(p, 0.38, seed + 1, 2) + 0.42 * np.maximum(noise(p, 1.1, seed + 2, 2) - 0.36, 0))


def shaft(p, r0, r1, high, seed=1, drum=1.75, flutes=16, deep=0.075):
    """A standing column along y: drums that are no longer quite above each other, with hollows along them."""
    n = np.floor(p[:, 1] / drum)
    x, z = p[:, 0] + 0.05 * np.sin(n * 12.9 + seed), p[:, 2] + 0.05 * np.sin(n * 78.2 + seed)
    r, a = np.hypot(x, z), np.arctan2(x, z) + 0.12 * np.sin(n * 5.1 + seed)
    d = r - (r0 + (r1 - r0) * np.clip(p[:, 1] / high, 0, 1)) + deep * np.maximum(1 - np.abs(np.sin(a * flutes / 2)), 0) ** 0.8
    joint = np.abs(p[:, 1] / drum - np.round(p[:, 1] / drum)) * drum
    d = d + 0.10 * np.exp(-(joint / 0.07) ** 2)
    return np.maximum(d, np.maximum(p[:, 1] - high, -p[:, 1] - 2)).astype(F)


def bell(p, r, high, leaves=8):
    """A capital of simple leaves, from y = 0 up."""
    t = np.clip(p[:, 1] / high, 0, 1)
    a, q = np.arctan2(p[:, 0], p[:, 2]), np.hypot(p[:, 0], p[:, 2])
    leaf = np.abs(np.cos(a * leaves / 2))
    out = r * (0.92 + 0.16 * t + 0.42 * t ** 4) + 0.16 * r * leaf ** 0.7 * np.maximum(np.sin(np.clip(t * 1.25, 0, 1) * np.pi), 0) ** 0.8 - 0.07 * r * np.exp(-((leaf - 0.04) / 0.12) ** 2)
    d = np.maximum((q - out) * 0.8, np.maximum(-p[:, 1], p[:, 1] - high))
    return np.minimum(d, block(p, (0, high * 1.02, 0), (r * 1.32, high * 0.11, r * 1.32), 0.08)).astype(F)


# ---------------------------------------------------------------- from clay to the files of the game

def thinned(thing, many):
    """A copy with so many triangles."""
    copy = thing.copy()
    copy.data = thing.data.copy()
    bpy.context.scene.collection.objects.link(copy)
    for _ in range(3):
        now = len(copy.data.polygons)
        if now <= many * 1.03:
            break
        m = copy.modifiers.new("thin", "DECIMATE")
        m.ratio = many / now
        _choose(copy)
        bpy.ops.object.modifier_apply(modifier=m.name)
    copy.data.polygons.foreach_set("use_smooth", np.ones(len(copy.data.polygons), bool))
    copy.data.set_sharp_from_angle(angle=np.radians(38))
    d = copy.data
    d.calc_loop_triangles()
    places, corner, index = np.empty(len(d.vertices) * 3, "f4"), np.empty(len(d.loops) * 3, "f4"), np.empty(len(d.loop_triangles) * 3, "i4")
    d.vertices.foreach_get("co", places), d.corner_normals.foreach_get("vector", corner), d.loop_triangles.foreach_get("loops", index)
    of = np.empty(len(d.loops), "i4")
    d.loops.foreach_get("vertex_index", of)
    p, n = places.reshape(-1, 3)[of[index]].reshape(-1, 3, 3), corner.reshape(-1, 3)[index].reshape(-1, 3, 3)
    good = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) > 1e-5
    bpy.data.objects.remove(copy)
    return p[good].astype(float), n[good].astype(float)


def outside(v, f):
    """Without crumbs, and without the hollows between the stones that nobody can see."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    many, of = connected_components(coo_matrix((np.ones(len(f) * 2), (f[:, [0, 1]].ravel(), f[:, [1, 2]].ravel())), shape=(len(v),) * 2), directed=False)
    part = of[f[:, 0]]
    p = v[f] - v.mean(0)
    size = np.bincount(part, np.einsum("ij,ij->i", p[:, 0], np.cross(p[:, 1], p[:, 2])) / 6, many)
    return f[(size > 0.03)[part]]


def surface(form, low, high, size):
    v, f, _ = mesh(form, low, high, size, max(0.96, size * 8))
    a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    if np.einsum("ij,ij->i", a - v.mean(0), np.cross(b - a, c - a)).sum() < 0:        # inside out: what it holds would be less than nothing
        f = f[:, ::-1]
    f = outside(v, f)
    data = bpy.data.meshes.new("dense")
    data.from_pydata([], [], [])
    data.vertices.add(len(v)), data.vertices.foreach_set("co", v.ravel())
    data.loops.add(f.size), data.loops.foreach_set("vertex_index", f.astype("i4").ravel())
    data.polygons.add(len(f)), data.polygons.foreach_set("loop_start", np.arange(0, f.size, 3, "i4"))
    data.update(calc_edges=True), data.validate()
    thing = bpy.data.objects.new("dense", data)
    bpy.context.scene.collection.objects.link(thing)
    return thing


def build(name):
    began = time.time()
    m = MODELS[name]
    clay = m["make"]()
    form = clay["form"]         # "plain", if it is there, is the same without what only the texture has to show
    bpy.ops.wm.read_factory_settings(use_empty=True)
    fine = m["fine"] * (1.6 if QUICK else 1)
    dense = []
    for size in (fine, fine * 2.6):      # the coarse levels come from coarse clay, that knows no thin handles and no cracks
        dense.append(surface(clay.get("coarse" if dense and "coarse" in clay else "plain", form), m["low"], m["high"], size))
    levels = [thinned(dense[min(k, 1)], n) for k, n in enumerate(m["triangles"][:2 if m["triangles"][1] == m["triangles"][2] else 3])]
    side = m["size"] // (2 if QUICK else 1)
    starts = np.cumsum([0] + [len(l[0]) for l in levels])
    p, n = (np.concatenate([l[k] for l in levels]) for k in (0, 1))
    uv = unwrap(p, starts, np.array([1.0, 0.36, 0.2])[:len(levels)], side)
    level = np.repeat(np.arange(len(levels)), [len(l[0]) for l in levels]).astype(float)
    own, known = fast.draw(uv, np.concatenate([p, n, level[:, None, None].repeat(3, 1)], 2), side)
    # Right and up of the picture on the model, for each triangle.
    e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    det = np.where(np.abs(det) < 1e-14, 1, det)[:, None]
    right, up = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det, (e2 * d1[:, :1] - e1 * d2[:, :1]) / det
    ways, _ = fast.draw(uv, np.concatenate([right, up], 1)[:, None].repeat(3, 1), side)
    at, way = own[known][:, :3].astype(F), own[known][:, 3:6]
    coarse = own[known][:, 6] > 0.5
    way = (way / np.linalg.norm(way, axis=1, keepdims=True).clip(1e-6)).astype(F)
    right, up = (ways[known][:, k:k + 3] for k in (0, 3))
    right = right - way * (right * way).sum(1, keepdims=True)
    right = right / np.linalg.norm(right, axis=1, keepdims=True).clip(1e-9)
    up = up - way * (up * way).sum(1, keepdims=True) - right * (up * right).sum(1, keepdims=True)
    up = up / np.linalg.norm(up, axis=1, keepdims=True).clip(1e-9)
    # From the light shape to the clay.
    q = at.copy()
    for turn_ in range(7):      # a coarse level can lie far inside or outside of it
        go = np.arange(len(q)) if turn_ < 3 else np.flatnonzero(coarse)
        q[go] -= way[go] * np.clip(ask(form, q[go]), -0.5, 0.4)[:, None]
    q = np.where((np.linalg.norm(q - at, axis=1) > np.where(coarse, 2.6, 0.6))[:, None], at, q).astype(F)
    true = slope(form, q, 0.035).astype(F)
    true = np.where(((true * way).sum(1) < 0.15)[:, None], way, true)
    # How much of the sky it sees: the clay says how far everything else is, along a few ways out.
    ground = lambda p: np.minimum(ask(form, p), p[:, 1] + 0.3)
    light, sky = 0, np.array([0, 1, 0], F)
    outs = [true] + [(true * 0.75 + np.array(w, F)) for w in ((0, 0.9, 0), (0.6, 0.55, 0), (-0.6, 0.55, 0), (0, 0.55, 0.6), (0, 0.55, -0.6))]
    for o in outs:
        o = o / np.linalg.norm(o, axis=1, keepdims=True).clip(0.2)
        open_ = np.ones(len(q), F)
        for far in (0.35, 1.0, 2.6, 5.5):
            open_ = np.minimum(open_, np.clip(ground(q + o * far) / (far * 0.75) + 0.12, 0, 1))
        light = light + open_ / len(outs)
    hollow = np.clip((0.22 - ask(form, q + true * 0.22)) / 0.16, -0.5, 1)       # in a joint: up to 1; on an edge: below 0
    lost = coarse & (np.abs(ask(form, q)) > 0.12)          # nothing of the clay is near: then as if it lay open
    hollow, light = np.where(lost, 0, np.where(coarse, hollow * 0.6, hollow)), np.where(lost, 0.6, np.where(coarse, np.maximum(light, 0.22), light))
    skin, rough, metal, glow = clay.get("paint", painted)(q, true, light, hollow, clay)
    shade = 0.34 + 0.66 * light
    skin = np.clip(skin, 0, 1) * shade[:, None]
    detail = np.stack([(true * right).sum(1) * 0.5 + 0.5, (true * up).sum(1) * 0.5 + 0.5, rough, metal], 1)
    flat = lambda values: grown(put(values, known), known)[::-1]
    byte = lambda x: (np.clip(x, 0, 1) * 255 + 0.5).astype("u1")
    save(OUT / f"{name}_colour.webp", byte(flat(np.concatenate([skin, glow[:, None]], 1))))
    save(OUT / f"{name}_detail.webp", byte(flat(detail)), 90)
    out = []
    for k, l in enumerate(levels):
        rows = np.concatenate([l[0], l[1], uv[starts[k]:starts[k + 1]] * [1, -1] + [0, 1]], 2).reshape(-1, 8).astype("<f4")
        _, first, same = np.unique(np.round(rows, 5), axis=0, return_index=True, return_inverse=True)
        one = rows[first]
        out.append((k + 1, (one[:, :3].copy(), one[:, 3:6].copy(), one[:, 6:].copy(), np.zeros((len(one), 2), "<f4"), same.reshape(-1).astype("<u4"))))
    if len(out) == 2:       # from the usual height a small thing is drawn with level 3, so it gets the finer one
        out.append((3, out[1][1]))
    write_glb(OUT / f"{name}.glb", out, False)
    low, high = levels[0][0].reshape(-1, 3).min(0), levels[0][0].reshape(-1, 3).max(0)
    kb = sum(x.stat().st_size for x in OUT.glob(f"{name}[._]*") if x.suffix != ".import") // 1024
    print(f"{name}: triangles {[len(l[0]) for l in levels]}, dense {len(dense[0].data.polygons)}, x {low[0]:.1f} to {high[0]:.1f}, y {low[1]:.1f} to {high[1]:.1f}, z {low[2]:.1f} to {high[2]:.1f}, {kb} KB, {time.time() - began:.0f} s", flush=True)


def put(values, known):
    picture = np.zeros(known.shape + (values.shape[1],))
    picture[known] = values
    return picture


# ---------------------------------------------------------------- paint

def mix(a, b, t):
    t = np.clip(np.asarray(t), 0, 1)[..., None]
    return a * (1 - t) + b * t


def growth(c, p, n, light, top=3.0, much=1.0):
    """What the sea left on it: weed, a dark line where the water stood, and barnacles. Dry above."""
    edge = top + 0.9 * noise(p, 2.2, 31) + 0.4 * noise(p, 0.6, 32)
    wet = step(0.5, -0.5, p[:, 1] - edge)
    c = c * (1 - 0.20 * wet * much)[:, None]
    line = np.exp(-((p[:, 1] - edge - 0.1) / 0.24) ** 2)
    c = mix(c, colour("#6a5b41"), 0.35 * line * much)
    thick = step(-0.22, 0.42, noise(p, 1.3, 33) + 0.35 * noise(p, 0.3, 34) + 0.45 * step(top, 0.0, p[:, 1]) - 0.20)
    green = mix(np.ones_like(c) * colour("#6b6a3a"), colour("#474526"), step(-0.3, 0.5, noise(p, 0.5, 35)))
    green = mix(green, colour("#7c6a35"), 0.6 * step(0.0, 0.6, noise(p, 1.7, 36)))
    c = mix(c, green, 0.78 * wet * thick * much)
    # barnacles: little white cups in crowds
    cell = p / 0.17
    base, near_, tone = np.floor(cell), np.full(len(p), 9.0), np.zeros(len(p))
    for k in np.ndindex(2, 2, 2):
        o = base + np.round(cell - base) - 1 + k
        r = [np.modf(np.abs(np.sin(o @ np.array(w)) * 43758.5))[0] for w in ((127.1, 311.7, 74.7), (269.5, 183.3, 246.1), (113.5, 271.9, 124.6))]
        d = np.linalg.norm(cell - o - 0.5 * np.stack(r, 1), axis=1)
        tone = np.where(d < near_, r[0], tone)
        near_ = np.minimum(near_, d)
    crowd = step(0.10, 0.45, noise(p, 1.0, 37) + 0.25 * noise(p, 3.0, 38)) * step(top + 0.6, top - 0.6, p[:, 1] - 0.5 * noise(p, 1.5, 39)) * much
    c = mix(c, colour("#d9d2bd") * (0.80 + 0.25 * tone[:, None]), crowd * step(0.42, 0.30, near_) * (tone > 0.25) * 0.85)
    return mix(c, colour("#4a4433"), crowd * step(0.12, 0.05, near_) * 0.6)


def limestone(p, n, light, hollow, tone=None):
    c = np.ones((len(p), 3)) * (colour("#cfb88d") if tone is None else tone)
    c = mix(c, colour("#c2a578"), 0.55 * step(-0.1, 0.6, noise(p, 3.2, 21)))
    c = mix(c, colour("#ddcba4"), 0.60 * step(0.05, 0.6, noise(p, 1.9, 22)))
    c = c * (1 + 0.10 * noise(p, 0.45, 23) + 0.05 * noise(p, 0.12, 24, 2))[:, None]
    # lighter where the sun bleaches it, brown where rain runs down
    c = mix(c, colour("#e2d3b0"), 0.38 * step(0.35, 0.95, n[:, 1]))
    run = noise(p * np.array([1, 0.16, 1]), 0.55, 25)
    c = mix(c, colour("#8d7350"), 0.42 * step(0.05, 0.6, run) * step(0.6, 0.1, np.abs(n[:, 1])))
    c = c * (1 + 0.20 * np.clip(-hollow, 0, 0.5))[:, None]
    return mix(c, colour("#4d3f2c"), 0.70 * step(0.15, 0.95, hollow))


def bronze(p, n, light, hollow):
    c = mix(np.ones((len(p), 3)) * colour("#54806f"), colour("#86ab92"), step(-0.2, 0.5, noise(p, 0.9, 41)))
    c = mix(c, colour("#2f544c"), 0.8 * step(0.0, 0.8, noise(p, 1.7, 42)))
    c = mix(c, colour("#a9793f"), 0.75 * np.clip(-hollow * 1.8 + 0.25 * noise(p, 0.5, 43), 0, 1))
    c = mix(c, colour("#6b4a2c"), 0.50 * step(0.2, 0.7, noise(p * np.array([1, 0.2, 1]), 0.6, 44)))
    return mix(c, colour("#1c3230"), 0.75 * step(0.1, 0.9, hollow))


def painted(p, n, light, hollow, clay):
    kind = clay["what"](p) if "what" in clay else np.zeros(len(p), int)
    top = clay.get("weed", 3.0)
    c = growth(limestone(p, n, light, hollow, clay.get("tone")), p, n, light, top)
    rough, metal = np.full(len(p), 0.92), np.zeros(len(p))
    if (kind == CLAY).any():
        pot = mix(np.ones((len(p), 3)) * colour("#b8683c"), colour("#d49a68"), step(-0.2, 0.6, noise(p, 1.1, 51)))
        pot = pot * (0.88 + 0.24 * np.modf(np.abs(np.sin(clay["which"](p) * 12.9898) * 437.5))[0])[:, None]
        pot = mix(pot, colour("#e2cdaa"), 0.55 * step(0.12, 0.5, noise(p, 0.7, 52)))
        pot = mix(pot, colour("#46301f"), 0.7 * step(0.2, 1, hollow))
        c = np.where((kind == CLAY)[:, None], growth(pot, p, n, light, 1.1, 0.5), c)
    if (kind == BRONZE).any():
        own = kind == BRONZE
        c = np.where(own[:, None], bronze(p, n, light, hollow), c)
        rough, metal = np.where(own, 0.62, rough), np.where(own, 0.45, metal)
    if (kind == IRON).any():
        own = kind == IRON
        c = np.where(own[:, None], mix(np.ones((len(p), 3)) * colour("#7a3f22"), colour("#3c2a22"), step(-0.3, 0.4, noise(p, 0.5, 53))), c)
    if "stain" in clay:
        c = mix(c, colour("#8c4a22"), clay["stain"](p) * (0.65 + 0.35 * noise(p, 0.4, 54)))
    if "dark" in clay:
        c = c * (1 - clay["dark"](p))[:, None]
    return c, rough, metal, np.zeros(len(p))


# ---------------------------------------------------------------- the stones

@model("sunk-column", 512, (900, 340, 110), (-1.6, -0.9, -1.6), (2.8, 10.9, 2.6), 0.055)
def column():
    tip = turn("f", 108) @ turn("x", 18)

    def form(p):
        q = p.copy()
        q[:, 0] += 0.012 * p[:, 1]
        d = shaft(q, 1.02, 0.90, 12.0, 1)
        d = np.maximum(d, (p[:, 1] - 9.55 + 0.75 * p[:, 0] - 0.35 * p[:, 2] + 0.5 * noise(p, 1.0, 5)) * 0.75)
        d = np.minimum(d, np.minimum(block(p, (0, -0.2, 0), (1.22, 0.62, 1.22), 0.16), np.hypot(np.maximum(np.hypot(q[:, 0], q[:, 2]) - 1.02, 0), p[:, 1] - 0.62) - 0.20))
        # a piece of its capital lies at its foot
        d = np.minimum(d, bell((p - np.array([1.95, 0.42, 1.15], F)) @ tip, 0.60, 1.05))
        return worn(p, d, 0.8)
    return dict(form=form)


@model("sunk-portal", 1024, (1500, 560, 180), (-8.6, -0.9, -2.6), (8.6, 12.8, 2.6), 0.085)
def portal():
    def form(p):
        d = np.full(len(p), 1e6, F)
        for n, x in enumerate((-6.5, 0.0, 6.5)):
            if p[:, 0].min() - x > 9 or p[:, 0].max() - x < -9:
                continue
            q = p - np.array([x, 0.55, 0], F)
            d = np.minimum(d, shaft(q, 1.02, 0.86, 8.35, n * 3 + 1))
            d = np.minimum(d, bell(q - np.array([0, 8.25, 0], F), 0.86, 1.15))
            d = np.minimum(d, np.hypot(np.maximum(np.hypot(q[:, 0], q[:, 2]) - 1.02, 0), q[:, 1] - 0.12) - 0.22)
        # the beam: two stones with a crack between them, and a corner that fell
        sag = 0.07 * step(4, 0, np.abs(p[:, 0]))
        q = p + np.stack([0 * sag, sag, 0 * sag], 1)
        beam = np.minimum(block(q, (-4.05, 10.75, 0), (3.93, 0.80, 1.20), 0.12), block(q, (3.75, 10.72, 0.05), (3.72, 0.80, 1.20), 0.12, turn("f", 0.5)))
        ledge = np.minimum(block(q, (-4.05, 11.72, 0), (3.95, 0.30, 1.52), 0.10), block(q, (2.35, 11.70, 0.05), (2.2, 0.30, 1.52), 0.10, turn("f", 0.5)))
        fall = (q[:, 0] - 6.9 + 0.9 * (q[:, 1] - 10.6) + 0.35 * q[:, 2] + 0.6 * noise(p, 1.2, 8)) * 0.7
        d = np.minimum(d, np.maximum(np.minimum(beam, ledge), fall))
        foot = [((x, 0.05, 0), (w, 0.52, 1.92), 0.14, None) for x, w in ((-6.05, 1.90), (-2.0, 2.05), (2.12, 1.98), (6.05, 1.88))]
        return worn(p, np.minimum(d, near(p, mortar(foot, (0.08, -0.06, -0.10)))), 0.85, 13)
    return dict(form=form)


@model("sunk-drums", 512, (1100, 420, 140), (-8.3, -0.7, -1.75), (8.3, 2.7, 1.75), 0.06)
def drums():
    """They lie as they fell, in one line."""
    pieces = [(-6.9, 0.80, 0.05, 3, 0, 1.02, 0.98), (-4.75, 0.78, -0.12, -7, 0, 1.0, 1.0), (-2.45, 0.74, 0.10, 6, 0, 1.0, 1.02), (-0.15, 0.76, -0.08, -4, 4, 0.98, 0.98), (2.20, 0.72, 0.15, 11, 0, 0.97, 1.05), (4.55, 0.62, -0.10, -13, -8, 0.95, 0.95)]
    frames = [(np.array([x, y, z], F), turn("z", tip) @ np.array(turn("f", yaw)), r, h) for x, y, z, yaw, tip, r, h in pieces]
    cap = turn("z", -96) @ turn("f", 25)

    def form(p):
        d = np.full(len(p), 1e6, F)
        for n, (at, turned, r, h) in enumerate(frames):
            q = (p - at) @ turned
            a, far = np.arctan2(q[:, 1], q[:, 2]) + n * 1.7, np.hypot(q[:, 1], q[:, 2])
            side = far - r + 0.075 * np.maximum(1 - np.abs(np.sin(a * 8)), 0) ** 0.8
            end = np.abs(q[:, 0]) - h + 0.10 * step(0.42, 0.30, far)
            d = np.minimum(d, meet(side, end, 0.22))
        d = np.minimum(d, bell((p - np.array([6.35, 0.72, 0.1], F)) @ cap, 0.78, 1.25))
        return worn(p, d, 0.8, 23)
    return dict(form=form, weed=1.9)


@model("sunk-wall", 1024, (1400, 520, 170), (-8.3, -0.9, -2.75), (8.3, 6.1, 2.75), 0.07)
def wall():
    stones, gone = [], {(3, 1, 0), (3, 3, 0), (3, 3, 1), (3, 2, 0), (2, 3, 0)}
    for row in range(4):
        y, back = 0.02 + 1.25 * row, 0.13 * row
        for n in range(-1, 6):
            for k in range(2):
                x = -8 + 3.2 * (n + 0.5) + (1.6 if (row + k) % 2 else 0)
                if (row, n, k) in gone or x < -10 or x > 10:
                    continue
                inner = abs(x) < 6.2      # the ends must meet those of the next piece
                shift = (0.10 * (luck(row, n, k, 1) - 0.5), 0.05 * (luck(row, n, k, 2) - 0.5), 0.16 * (luck(row, n, k, 3) - 0.5)) if inner else (0, 0, 0)
                half = 1.24 - back / 2 if k == 0 else 1.18
                at = (x + shift[0], y + 0.625 + shift[1], (2.46 - back - half if k == 0 else -2.46 + half + back * 0.6) + shift[2])
                stones.append((at, (1.56, 0.605, half), 0.13, turn("z", 2.5 * (luck(row, n, k, 5) - 0.5)) if inner else None))
    stones += [((0, -0.7, 0), (9.0, 0.72, 2.50), 0.1, None), ((0, 1.6, 0), (9.0, 2.0, 1.75), 0.05, None)]
    stones = stones[:-2] + mortar(stones[:-2], (0.05, 0.03, -0.10))[len(stones) - 2:] + stones[-2:]
    # one that fell and leans at the foot belongs to the picture of a harbour; the stone for the ropes stands on top
    ringed = lambda q: np.sqrt((np.hypot(q[:, 0], q[:, 1]) - 0.42) ** 2 + q[:, 2] ** 2) - 0.10

    def bollard(p):
        q = p - np.array([-2.9, 5.0, 0.9], F)
        r = np.hypot(q[:, 0], q[:, 2])
        return meet(r - 0.52 - 0.22 * step(0.55, 0.95, q[:, 1]) + 0.08 * step(0.0, 0.5, q[:, 1]), np.abs(q[:, 1] - 0.3) - 0.72, 0.2)

    def ring(p):
        return ringed(p - np.array([-2.9, 3.35, 2.36], F))

    def form(p):
        d = near(p, stones)
        d = np.minimum(np.minimum(d, bollard(p)), block(p, (-2.9, 3.85, 1.95), (0.42, 0.42, 0.5), 0.12))
        calm = step(8.0, 7.2, np.abs(p[:, 0]))
        return np.maximum(np.minimum(d + (worn(p, d, 0.95, 33) - d) * calm, ring(p)), np.abs(p[:, 0]) - 8.0)

    def stain(p):
        x = np.abs(p[:, 0] + 2.9 + 0.15 * noise(p, 0.7, 6))
        return np.clip(1.15 * step(0.75, 0.15, x) * step(0.2, 3.4, p[:, 1]) * step(4.3, 3.6, p[:, 1]) * step(1.2, 1.8, p[:, 2]) + 0.8 * step(0.35, 0.75, 1 - np.abs(p[:, 1] - 5.25)) * step(0.85, 0.6, np.hypot(p[:, 0] + 2.9, p[:, 2] - 0.9)) * (p[:, 1] > 4.95), 0, 0.9)
    return dict(form=form, stain=stain, what=lambda p: np.where(ring(p) < 0.06, IRON, STONE))


@model("sunk-stairs", 1024, (1300, 480, 160), (-7.4, -0.9, -4.4), (7.4, 6.3, 4.4), 0.075)
def stairs():
    stones, count = [], 9
    for n in range(count):
        cuts = np.sort(np.concatenate([[-6.1, 6.1], np.array([-2.2, 1.9]) + 2.6 * (np.array([luck(n, 1), luck(n, 2)]) - 0.5)]))
        for k, (a, b) in enumerate(zip(cuts, cuts[1:])):
            high = 0.555 * (n + 1) - (0.5 if (n, k) in ((8, 2), (7, 2)) else 0) - (1.15 if (n, k) == (8, 2) else 0) + 0.05 * (luck(n, k, 4) - 0.5)
            z = 3.85 - 0.80 * n
            stones.append((((a + b) / 2, high / 2 - 0.4, z - 0.40), ((b - a) / 2 - 0.035, high / 2 + 0.4, 0.44), 0.10, turn("z", 1.6 * (luck(n, k, 7) - 0.5))))
    for s in (-1, 1):       # the cheeks beside them, and what is left of a post on one
        for n, (z, high, deep) in enumerate(((3.0, 1.25, 1.0), (1.0, 2.55, 0.95), (-1.0, 3.85, 0.98), (-3.0, 5.0 if s < 0 else 3.6, 0.95))):
            stones.append(((s * 6.52, high / 2 - 0.4, z), (0.46, high / 2 + 0.4, deep), 0.13, None))
    stones = mortar(stones, (0.06, -0.05, 0.02), (0, -0.05, -0.10))
    stones.append(((-6.5, 5.35, -3.1), (0.42, 0.50, 0.42), 0.14, turn("f", 8)))

    def form(p):
        d = near(p, stones)
        tread = 0.10 * step(4.5, 0.5, np.abs(p[:, 0] - 0.6)) * np.exp(-((p[:, 1] - 2.0) / 3.0) ** 2)      # hollow in the middle, from all the feet
        return worn(p, d + tread * 0.8, 0.85, 43)
    return dict(form=form)


@model("sunk-jars", 1024, (2200, 700, 700), (-3.6, -0.6, -3.1), (3.6, 2.9, 3.1), 0.05)
def jars():
    dice, pieces = np.random.default_rng(5), []
    for n, (x, y, z, yaw, tip, size) in enumerate(((-2.1, 0.30, 0.9, 40, 82, 1.0), (-0.5, 0.35, 1.7, -25, 96, 1.05), (1.2, 0.28, 1.3, 75, 88, 1.0), (2.3, 0.25, -0.2, 160, 100, 0.95), (0.9, 0.35, -1.3, 215, 84, 1.05), (-0.9, 0.30, -1.5, 120, 94, 1.0), (-2.4, 0.25, -0.7, 280, 78, 0.95),
                                               (-0.9, 1.35, 0.3, 15, 74, 1.0), (0.7, 1.30, 0.1, -60, 98, 1.0), (0.0, 0.75, 0.5, 100, 35, 1.1), (2.0, 0.15, 1.9, 20, 30, 0.8), (-1.9, 0.0, 2.1, 0, 12, 0.85))):
        way = turn("z", 0) @ np.array([[np.cos(np.radians(yaw)), 0, np.sin(np.radians(yaw))], [0, 1, 0], [-np.sin(np.radians(yaw)), 0, np.cos(np.radians(yaw))]], F)
        a = np.radians(tip)
        lean = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]], F)
        pieces.append((np.array([x, y + 0.35, z], F), way @ lean, size * 1.12))

    def jar(q, size, broken=False, handles=True):
        """Its belly is wide, its foot pointed, and it has two handles. From y = -1.1 to 1.15."""
        q = q / size
        r, y = np.hypot(q[:, 0], q[:, 2]), q[:, 1]
        t = np.clip((y + 1.1) / 1.75, 0, 1)
        body = np.where(y < 0.65, 0.66 * np.sin(np.pi * t ** 0.80 * 0.93 + 0.12) ** 0.72 + 0.02, 0.22 + 0.10 * step(0.85, 1.12, y))
        d = np.maximum((r - body) * 0.72, np.maximum(-y - 1.12, y - 1.15))
        d = np.maximum(d, -np.maximum(r - 0.16, 0.55 - y))
        side = np.stack([np.abs(q[:, 0]), q[:, 1], q[:, 2]], 1)
        if handles:
            d = np.minimum(d, tube(side, [(0.22, 0.98, 0), (0.48, 0.92, 0), (0.58, 0.64, 0), (0.54, 0.34, 0)], 0.115))
        if broken:
            d = np.maximum(d, -np.maximum(r - body + 0.12, y - 0.6))
            d = np.maximum(d, -ball(q, (0.35, -0.2, 0.75), 0.62) + 0.10 * noise(q, 0.3, 4))
        return d * size

    def each(p):
        return np.stack([jar((p - at) @ way, size, n == 7) if np.linalg.norm(np.clip(at, p.min(0), p.max(0)) - at) < 5 else np.full(len(p), 5.0, F) for n, (at, way, size) in enumerate(pieces)])

    def heap(p):
        r = np.hypot(p[:, 0] / 3.3, p[:, 2] / 2.8)
        return ((p[:, 1] - 0.55 * np.clip(1 - r * r, -0.8, 1) + 0.02 - 0.10 * noise(p * np.array([1, 0, 1]), 1.1, 8)) * 0.85).astype(F)

    def form(p):
        d = each(p).min(0)
        return np.minimum(d + 0.022 * noise(p, 0.6, 3), heap(p) + 0.0)
    def coarse(p):
        """For far away: no handles, and no gaps between them in which one could look."""
        d = heap(p) - 0.12
        for at, way, size in pieces:
            d = join(d, jar((p - at) @ way, size, False, False), 0.25)
        return np.maximum(d, np.hypot(p[:, 0] / 3.45, p[:, 2] / 2.95) * 3 - 3 - 9 * (p[:, 1] > 0.3))
    return dict(coarse=coarse, form=lambda p: np.maximum(form(p), np.hypot(p[:, 0] / 3.45, p[:, 2] / 2.95) * 3 - 3 - 9 * (p[:, 1] > 0.3)), what=lambda p: np.where(each(p).min(0) < heap(p) + 0.02, CLAY, STONE), which=lambda p: each(p).argmin(0), weed=0.2, tone=colour("#cdb68a"))


@model("sunk-arch", 1024, (1700, 640, 200), (-8.6, -0.9, -2.7), (8.6, 15.6, 2.7), 0.09)
def arch():
    """The one arch that still stands: as wide as a portal on the ground, and half as high again."""
    def form(p):
        x, y = p[:, 0], p[:, 1] - 7.2
        r, a = np.hypot(x, y), np.degrees(np.arctan2(y, x))
        piers = [((side * 6.0, 0.55 + 1.35 * n, 0), (1.62 + 0.10 * (n % 2), 0.66, 1.62), 0.13, turn("f", 1.3 * (luck(n, side) - 0.5))) for side in (-1, 1) for n in range(5)]
        d = near(p, mortar(piers))
        d = np.minimum(d, near(p, [((side * 6.0, 7.05, 0), (2.05, 0.28, 2.0), 0.10, None) for side in (-1, 1)]))
        # thirteen stones in a ring, the one at the top a little lower and thicker: it holds all of them
        for n in range(13):
            w = np.radians((n + 0.5) * 180 / 13)
            top = n == 6
            place = (6.0 * np.cos(w), 7.2 + 6.0 * np.sin(w) - 0.12 * top, 0)
            d = np.minimum(d, block(p, place, (1.62 + 0.25 * top, 0.70 + 0.04 * top, 1.52 + 0.22 * top), 0.12, turn("f", np.degrees(w))))
        d = np.minimum(d, np.maximum(np.maximum(np.maximum(r - 7.55, 4.5 - r), np.abs(p[:, 2]) - 1.36), -y))
        # what is left of the wall over it, only on one side
        d = np.minimum(d, near(p, mortar([((-6.6 + 1.5 * n, 11.6 + 0.62 * m, 0), (0.72, 0.60, 1.25), 0.12, None) for n, m in ((0, 0), (1, 0), (1, 2), (2, 2))])))
        return worn(p, d, 0.85, 17)
    return dict(form=form)


@model("sunk-host", 1024, (2600, 900, 260), (-9.4, -1.0, -4.2), (9.4, 8.6, 4.2), 0.085)
def host():
    """A statue that fell on its back into the inner harbour. It is nobody: somebody who gives you something to drink. The head is at +x."""
    def form(p):
        q = p @ turn("f", -3)
        x, y, z = q.T
        # the gown: wide at the feet, with folds along it
        t = np.clip((x + 8.0) / 11.0, 0, 1)
        half, thick = 2.75 - 0.95 * np.sin(np.pi * np.clip(t * 1.15, 0, 1)) + 0.15 * t, 1.75 - 0.35 * np.sin(np.pi * t)
        folds = 0.16 * np.sin(z * 4.6 + 0.35 * np.sin(x * 0.7)) * step(4.0, -2.0, x)
        d = np.maximum((np.hypot(z / half, (y - 1.7) / thick) - 1) * 1.35 + folds, np.maximum(-8.0 - x, x - 3.4))
        d = join(d, ball(q, (2.6, 1.8, 0), (1.9, 1.55, 2.75)), 0.5)                                   # the shoulders
        d = join(d, rod(q, (3.6, 1.9, 0), (5.1, 2.0, 0), 0.85, 0.78), 0.35)                           # the neck
        d = join(d, ball(q, (6.3, 2.15, 0), (1.75, 1.45, 1.28)), 0.25)                                # the head looks at the sky
        d = np.minimum(d, ball(q, (6.75, 1.75, 0), (1.75, 1.62, 1.62)) + 0.07 * np.sin(x * 7 + 2 * np.abs(z)))  # its hair
        # a quiet face, worn by the water: nose, brows, closed eyes, lips
        d = join(d, rod(q, (6.75, 3.50, 0), (6.05, 3.78, 0), 0.14, 0.24), 0.22)
        for side in (-1, 1):
            d = join(d, rod(q, (6.90, 3.46, side * 0.18), (6.80, 3.26, side * 0.80), 0.12, 0.08), 0.16)
            d = join(d, ball(q, (6.55, 3.38, side * 0.48), (0.15, 0.13, 0.28)), 0.10)
        d = join(d, rod(q, (5.58, 3.42, -0.32), (5.58, 3.42, 0.32), 0.11), 0.12)
        # one arm lies on the gown, the other still holds the cup out
        d = join(d, tube(q, [(2.6, 1.9, -2.3), (0.2, 2.3, -2.7), (-1.6, 3.2, -1.2)], [0.85, 0.72, 0.50]), 0.25)
        d = join(d, ball(q, (-2.0, 3.40, -0.7), (0.70, 0.35, 0.55)), 0.2)
        d = join(d, tube(q, [(2.7, 2.0, 2.2), (1.6, 3.9, 2.9), (1.5, 6.1, 2.4)], [0.88, 0.74, 0.50]), 0.25)
        d = join(d, ball(q, (1.5, 6.6, 2.35), (0.62, 0.55, 0.60)), 0.2)
        up = q - np.array([1.5, 7.0, 2.35], F)
        round_ = np.hypot(up[:, 0], up[:, 2])
        cup = np.maximum((round_ - 0.62 - 0.17 * up[:, 1]) * 0.95, np.abs(up[:, 1] - 0.45) - 0.95)
        cup = np.maximum(cup, -np.maximum(round_ - 0.46 - 0.17 * up[:, 1], 0.1 - up[:, 1]))
        d = np.minimum(d, cup)
        for n in range(4):
            a = np.radians(-60 + 62 * n)
            d = join(d, tube(up, [(0.55 * np.cos(a), -0.45, 0.55 * np.sin(a)), (0.86 * np.cos(a), 0.0, 0.86 * np.sin(a)), (0.80 * np.cos(a + 0.35), 0.42, 0.80 * np.sin(a + 0.35))], 0.17), 0.06)
        d = np.minimum(d, block(q, (-8.35, 1.5, 0), (0.75, 1.9, 2.9), 0.16, turn("f", 2)))            # the foot on which it once stood
        crack = np.abs(x + 1.9 + 0.5 * noise(p, 1.6, 9) + 0.3 * z) - 0.07
        return worn(p, np.maximum(d, -crack), 0.55, 19)
    return dict(form=form, weed=0.75, tone=colour("#dccdb0"))


@model("sunk-light", 2048, (5000, 1700, 520), (-10.2, -0.9, -43.0), (10.2, 16.5, 43.6), 0.13)
def lighthouse():
    """The tower lies as it fell: three pieces, the lantern at the far end. Tanks drive through the gaps."""
    # from z to z, half as thick at both ends, a little out of line: to the side, turned (degrees), and rolled
    parts = [(-41.0, -13.2, 8.0, 6.9, 0.0, 0.8, 0.0), (-5.9, 17.9, 6.0, 5.2, 0.25, -1.6, 0.5), (25.6, 34.0, 4.6, 4.3, -0.25, 1.4, 1.2)]
    frames = [((a + b) / 2, turn("f", yaw), (a, b, r0, r1, x, roll)) for a, b, r0, r1, x, yaw, roll in parts]
    MODELS["sunk-light"]["frames"] = frames

    def cut_of(p):
        """In the frame of the nearest piece: along it, around it (0 is above), away from its middle, and its thickness there."""
        n = np.where(p[:, 2] < -9.5, 0, np.where(p[:, 2] < 21.8, 1, 2))
        s, a, r, thick, z0, z1 = (np.zeros(len(p), F) for _ in range(6))
        for k, (middle, turned, (a0, b0, r0, r1, x, roll)) in enumerate(frames):
            m = n == k
            if not m.any():
                continue
            q = (p[m] - np.array([x, 0, middle], F)) @ turned
            t = np.clip((q[:, 2] + middle - a0) / (b0 - a0), 0, 1)
            thick[m] = r0 + (r1 - r0) * t
            high = q[:, 1] - 0.45 * thick[m]
            s[m], a[m], r[m], z0[m], z1[m] = q[:, 2] + middle, np.arctan2(q[:, 0], high) + roll, np.hypot(q[:, 0], high), a0, b0
        return n, s, a, r, thick, z0, z1

    winding = lambda s: s * 0.34 + 2.6          # where the stair is, as an angle around the tower

    def form(p, fine=True):
        n, s, a, r, thick, z0, z1 = cut_of(p)
        # courses of huge stones
        course = np.round(s / 1.55)
        joint = np.abs(s / 1.55 - np.floor(s / 1.55) - 0.5 - 0.5) * 1.55
        joint = np.minimum(joint, 1.55 - joint)
        many = np.round(thick * 2.2)
        c = np.floor(s / 1.55)
        u = a * many / (2 * np.pi) + 0.5 * (c % 2) + 0.13 * np.sin(c * 7.7)
        seam = np.abs(u - np.round(u)) * 2 * np.pi * thick / many
        out = thick + 0.07 * np.sin(np.floor(u + 0.5) * 91.7 + c * 37.3)
        d = r - thick if not fine else r - out + 0.17 * np.exp(-(np.minimum(joint, seam) / 0.12) ** 2)
        # three broad bands, and the foot
        for at, wide, more in ((-39.9, 1.3, 1.05), (-37.6, 0.8, 0.55), (-15.4, 0.7, 0.45), (-4.6 + 99, 0.7, 0.45), (15.2, 0.75, 0.55), (32.9, 0.95, 0.75)):
            d = np.minimum(d, meet(r - thick - more, np.abs(s - at) - wide, 0.25))
        # the stair that winds around it, a step after the other
        off = (a - winding(s) + np.pi) % (2 * np.pi) - np.pi
        along = off * thick / np.hypot(1, 0.34 * thick)         # across the stair, in metres
        steps = np.modf((winding(s) + off + 40) * 8.0)[0]
        stair = np.maximum(np.maximum(r - thick - 1.55 + 0.50 * steps, thick - 1 - r), np.abs(along) - 1.15) * 0.75
        rail = np.maximum(np.maximum(r - thick - 1.8 - 0.1 * np.sin(s * 2.1), thick - 1 - r), np.abs(along + 1.42) - 0.30)
        d = np.minimum(d, np.minimum(stair, rail))
        # windows beside the stair, all the way around
        w = np.round((s - 1.0) / 5.2)
        du = ((a - winding(1.0 + w * 5.2) - np.pi * (0.62 + 0.62 * (w % 2)) + np.pi) % (2 * np.pi) - np.pi) * thick
        dv = s - 1.0 - w * 5.2
        frame = np.hypot(du, np.maximum(np.abs(dv) - 0.8, 0) * np.where(dv > 0, 1, 2.5))
        keep = (w >= -7) & (np.abs(s - z0) > 2.6) & (np.abs(s - z1) > 2.6)
        d = np.where(keep, np.minimum(d, np.maximum(np.maximum(frame - 1.30, r - thick - 0.32), thick - 1 - r)), d)
        d = np.where(keep, np.maximum(d, -np.maximum(frame - 0.82, thick - 2.0 - r)), d)
        # hollow inside, with one wall across; and the ends as they broke
        hollow = np.maximum(r - thick * 0.66, np.abs(np.abs(s - (z0 + z1) / 2) - 99) - 99.0 + 0)
        d = np.maximum(d, -np.where(np.minimum(np.abs(s - z0), np.abs(s - z1)) < 6.5, r - thick * 0.68, 9.0))
        tooth = 1.15 * noise(np.stack([a * thick / 2.6, r * 0.45, 0 * r + n * 7], 1), 1.0, 61, 2) + 0.35 * noise(p, 0.9, 62)
        low = np.where(n == 0, -9.0, tooth)
        d = np.maximum(d, np.maximum(z0 + 0.9 * (n > 0) + low - s, s - z1 + 0.9 * (n < 2) + np.where(n == 2, -0.9, np.roll(tooth, 0) * 0.9)) * 0.75)
        d = worn(p, d, 1.1, 63)
        return np.minimum(d, lantern(p)).astype(F)

    turned, at = turn("f", 3.0), np.array([-0.2, 2.25, 34.0], F)

    def lantern(p):
        """The great cage of bronze: a gallery, bars, two hoops, a dome and a ball."""
        if p[:, 2].max() < 30:
            return np.full(len(p), 6.0, F)
        q = (p - at) @ turned
        s, x, y = q[:, 2], q[:, 0], q[:, 1]
        r, a = np.hypot(x, y), np.arctan2(x, y)
        d = meet(r - 5.0, np.abs(s - 0.35) - 0.38, 0.15)
        d = np.minimum(d, np.hypot(r - 4.75, s - 1.25) - 0.17)
        k = np.round(a * 10 / (2 * np.pi)) * 2 * np.pi / 10
        across = r * np.sin(a - k)
        d = np.minimum(d, np.maximum(np.hypot(across, r - 3.75) - 0.30, np.abs(s - 2.9) - 2.7))
        k = np.round(a * 20 / (2 * np.pi)) * 2 * np.pi / 20
        d = np.minimum(d, np.maximum(np.hypot(r * np.sin(a - k), r - 4.75) - 0.12, np.abs(s - 0.9) - 0.4))
        for hoop in (2.95, 5.35):
            d = np.minimum(d, meet(np.abs(r - 3.80) - 0.26, np.abs(s - hoop) - 0.26, 0.1))
        dome = np.abs(ball(np.stack([x, y, (s - 5.5) * 1.35], 1), (0, 0, 0), 4.05)) - 0.20
        rib = 0.16 * np.abs(np.cos(a * 5)) ** 14
        d = np.minimum(d, np.maximum((dome - rib) * 0.75, 5.5 - s))
        d = np.minimum(d, np.minimum(ball(q, (0, 0, 8.55), 0.62), np.hypot(r - 0.55, s - 8.1) - 0.22))
        d = np.minimum(d, ball(q, (0, -0.6, 2.9), (1.6, 1.6, 2.0)))       # what is left of the great lens
        return (d + 0.05 * noise(p, 0.8, 71)).astype(F)

    def what(p):
        return np.where(lantern(p) < 0.05, BRONZE, STONE)

    def dark(p):
        n, s, a, r, thick, z0, z1 = cut_of(p)
        inside = step(0.93, 0.70, r / thick) * (what(p) == STONE)
        return 0.72 * inside * step(0.0, 1.6, np.minimum(np.abs(s - z0), np.abs(s - z1)) - 0.2)
    return dict(form=form, what=what, plain=lambda p: form(p, False), dark=dark, weed=3.0)


@model("sunk-door", 1024, (1700, 620, 200), (-11.3, -0.9, -5.3), (11.3, 14.7, 5.5), 0.10)
def door():
    """A front of rock, and in it a frame that somebody cut. The floor of the opening is at 0.6, the way in is 8 m wide and 10 m high."""
    frame = []
    for s in (-1, 1):
        for n in range(4):
            frame.append(((s * 5.05, 0.6 + 2.72 * (n + 0.5), 1.9), (1.02, 1.33, 1.55), 0.09, None))
        frame.append(((s * 6.25, 5.6, 1.35), (0.32, 6.2, 1.4), 0.12, None))
    frame += [((-3.25, 12.35, 2.0), (3.35, 0.86, 1.62), 0.10, None), ((3.35, 12.35, 2.0), (3.20, 0.86, 1.62), 0.10, None), ((0, 13.45, 2.1), (7.1, 0.30, 1.95), 0.12, None)]
    frame = mortar(frame, (-0.10, 0.06, -0.10), (0, 0, 0))
    steps = [((0, 0.6 - 0.2 * n - 1.0, 2.6 + 0.62 * n), (5.7 + 0.45 * n, 1.0, 1.0), 0.06, None) for n in range(3)]

    def post(p):
        """A stone post with a round hollow on top, as if made for a glass."""
        q = np.stack([np.abs(p[:, 0]) - 7.55, p[:, 1], p[:, 2] - 4.05], 1).astype(F)
        r = np.hypot(q[:, 0], q[:, 2])
        d = np.minimum(block(q, (0, 1.0, 0), (0.50, 1.3, 0.50), 0.10), np.minimum(block(q, (0, 0.1, 0), (0.72, 0.30, 0.72), 0.10), block(q, (0, 2.42, 0), (0.78, 0.24, 0.78), 0.12)))
        return np.maximum(d, -np.maximum(r - 0.52, 2.44 - q[:, 1]))

    def rock(p):
        x, y, z = p[:, 0], p[:, 1], p[:, 2]
        layer = 0.36 * np.abs(np.sin(np.minimum(y, 12.3) * 1.15 + 0.5 * noise(p, 5.0, 81))) ** 0.7
        big = 1.5 * noise(p, 5.5, 82) + 0.5 * noise(p, 1.7, 83)
        lean = 0.10 * y
        top = 13.6 - 0.10 * np.maximum(np.abs(x) - 6, 0) ** 1.6 + 0.9 * noise(p * np.array([1, 0, 1]), 3.0, 84)
        d = np.maximum(np.maximum(np.abs(x) - 10.3 + lean * 0.5, np.abs(z + 1.5) - 3.35 + lean * 0.6), y - top)
        return ((d + layer * 0.9 - 0.30 + big * 0.55) * 0.72).astype(F)

    def form(p):
        d = np.minimum(rock(p), near(p, frame))
        hole = np.maximum(np.maximum(np.abs(p[:, 0]) - 4.0, np.abs(p[:, 1] - 5.6) - 5.0), -4.3 - p[:, 2])
        d = np.maximum(d, -hole)
        d = np.minimum(d, np.minimum(near(p, steps), np.minimum(block(p, (0, 0.1, -1.5), (4.6, 0.5, 3.6), 0.05), block(p, (0, 6, -4.75), (6, 6.5, 0.42), 0.05))))
        return worn(p, np.minimum(d, post(p)), 0.75, 85)

    def dark(p):
        return 0.58 * step(4.6, 4.0, np.abs(p[:, 0])) * step(10.9, 10.4, p[:, 1]) * step(2.4, -2.2, p[:, 2])
    return dict(form=form, dark=dark, weed=2.6)


@model("sunk-leaf", 512, (900, 340, 120), (-0.3, -0.2, -1.2), (4.3, 10.3, 1.2), 0.045)
def leaf():
    """One wing of the door. Its hinge is at x = 0, on the ground."""
    ring_at = np.array([3.25, 4.7, 0.46], F)

    def ring(p):
        q = p - ring_at
        d = np.sqrt((np.hypot(q[:, 0], q[:, 1] + 0.62) - 0.62) ** 2 + (q[:, 2] - 0.05) ** 2) - 0.115
        return np.minimum(d, np.minimum(ball(q, (0, 0.05, -0.05), 0.27), meet(np.hypot(q[:, 0], q[:, 1]) - 0.48, np.abs(q[:, 2] + 0.13) - 0.10, 0.05)))

    def form(p, waves=True):
        x, y, z = p[:, 0], p[:, 1], np.abs(p[:, 2])
        slab = block(p, (2.0, 5.0, 0), (1.98, 4.98, 0.20), 0.05)
        edge = np.minimum(np.minimum(x, 4 - x), np.minimum(y, 10 - y))
        rim = np.maximum(np.maximum(-edge, edge - 0.42), z - 0.30)
        band = np.maximum(np.maximum(np.minimum(np.abs(y - 3.35), np.abs(y - 6.05)) - 0.20, -edge), z - 0.29)
        # waves, as a child would draw them
        inside = np.maximum(0.62 - edge, np.minimum(np.abs(y - 1.9) - 1.15, np.abs(y - 7.9) - 1.45))
        w = y + 0.24 * np.sin(x * np.pi / 0.84 + 0.4)
        line = np.abs((w / 0.72) - np.round(w / 0.72)) * 0.72
        wave = np.maximum(np.sqrt(line ** 2 + (z - 0.19) ** 2) - 0.115, inside)
        studs = np.sqrt((np.abs(edge - 0.21)) ** 2 + ((np.where(np.minimum(x, 4 - x) < np.minimum(y, 10 - y), y, x) + 0.25) % 0.5 - 0.25) ** 2 + (z - 0.30) ** 2) - 0.085
        d = np.minimum(np.minimum(slab, rim), band)
        if waves:
            d = np.minimum(d, np.minimum(wave, studs))
        for h in (1.4, 5.0, 8.6):
            d = np.minimum(d, rod(p, (0.02, h - 0.45, 0), (0.02, h + 0.45, 0), 0.24))
        return np.minimum(d * 0.85 + 0.016 * noise(p, 0.5, 91), ring(p)).astype(F)
    return dict(form=form, plain=lambda p: form(p, False), what=lambda p: np.full(len(p), BRONZE))


if __name__ == "__main__":
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    for one in words or list(MODELS):
        build(one)
    write_import_settings()
