#!/usr/bin/env python3
"""
Builds what the village brings to the harbour, into game/assets/scenery: the tea cart of Simsim, the armchair of Teta Anisa on its three-wheeler, and a
chair and a table that are far too large.

    /opt/blender/bin/python tools/models/tea.py [tea-cart granny-cart cafe-chair tea-table] [--quick]

Metres, y up, front at +z. A model is a list of simple parts, each with a paint. A paint is a rule that gives every place its colour, so patterns are
written in metres on the model and not on the picture. Levels as in sunken.py. From the usual height
such small things are always drawn with level 3, so it is the same as level 2.
"""
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import sunken  # noqa: E402  first: it brings Blender and the paths with it
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from scipy import ndimage as nd  # noqa: E402
from sunken import OUT, colour, fast, grown, mix, noise, put, save, step, unwrap, write_glb, write_import_settings  # noqa: E402

QUICK, TURN, MODELS = "--quick" in sys.argv, 2 * np.pi, {}


class Things:
    def __init__(self):
        self.parts, self.base, self.where = [], np.eye(3), np.zeros(3)

    def at(self, x=0.0, y=0.0, z=0.0, turn=0.0, tip=0.0, roll=0.0):
        """What follows in the with block is built at this place. Degrees."""
        me = self
        c, s = np.cos(np.radians([turn, tip, roll])), np.sin(np.radians([turn, tip, roll]))
        r = np.array([[c[0], 0, s[0]], [0, 1, 0], [-s[0], 0, c[0]]]) @ np.array([[1, 0, 0], [0, c[1], -s[1]], [0, s[1], c[1]]]) @ np.array([[c[2], -s[2], 0], [s[2], c[2], 0], [0, 0, 1]])

        class Place:
            def __enter__(self):
                self.old = me.base, me.where
                me.where, me.base = me.base @ np.array([x, y, z], float) + me.where, me.base @ r

            def __exit__(self, *_):
                me.base, me.where = self.old
        return Place()

    def grown(self, size):
        """What follows in the with block is so many times as large, from the place of now."""
        me = self

        class Size:
            def __enter__(self):
                self.old = me.base
                me.base = me.base * size

            def __exit__(self, *_):
                me.base = self.old
        return Size()

    def add(self, faces, paint, l="12", normals=None, same=None, fine=1.0):
        """faces: a list of corners, 3 or 4 each, against the clock from outside. same: parts with this name share one piece of texture."""
        p, n = [], []
        for k, f in enumerate(faces):
            f = np.array(f, float)
            for c in ([0, 1, 2], [0, 2, 3])[:len(f) - 2]:
                q = f[c]
                way = np.cross(q[1] - q[0], q[2] - q[0])
                size = np.linalg.norm(way)
                if size < 1e-9:
                    continue
                p.append(q)
                n.append(np.tile(way / size, (3, 1)) if normals is None else np.array(normals[k], float)[c])
        p, n = np.array(p), np.array(n)
        self.parts.append(dict(own=p, p=p @ self.base.T + self.where, n=n @ self.base.T / np.linalg.norm(self.base[:, 0]), paint=paint, l=l, same=same and f"{same}/{len(p)}", fine=fine))

    def box(self, x0, x1, y0, y1, z0, z1, paint, l="12", without="b", taper=(0.0, 0.0), **more):
        """Sides: f front, r right, k back, l left, t top, b bottom. taper: how much narrower the top is on each side, in x and z."""
        t, u = taper
        low, high = [(x0, y0, z1), (x1, y0, z1), (x1, y0, z0), (x0, y0, z0)], [(x0 + t, y1, z1 - u), (x1 - t, y1, z1 - u), (x1 - t, y1, z0 + u), (x0 + t, y1, z0 + u)]
        sides = {k: [low[n], low[(n + 1) % 4], high[(n + 1) % 4], high[n]] for n, k in enumerate("frkl")} | {"t": high, "b": low[::-1]}
        self.add([f for k, f in sides.items() if k not in without], paint, l, **more)

    def turned(self, profile, sides, paint, l="12", start=0.0, smooth=True, part=1.0, **more):
        """Round about y. profile: (radius, height) from below to above, seen from outside. part: how much of the whole turn."""
        q = np.array(profile, float)
        a = np.radians(start) + np.arange(sides + 1) * TURN * part / sides
        d = np.gradient(q, axis=0) if len(q) > 2 else np.tile(q[1] - q[0], (2, 1))
        d /= np.linalg.norm(d, axis=1, keepdims=True).clip(1e-9)
        point = lambda i, j: (np.sin(a[i]) * q[j, 0], q[j, 1], np.cos(a[i]) * q[j, 0])
        way = lambda i, j: (np.sin(a[i]) * d[j, 1], -d[j, 0], np.cos(a[i]) * d[j, 1])
        faces, normals = [], []
        for i in range(sides):
            for j in range(len(q) - 1):
                c = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                if q[j, 0] < 1e-6:
                    c = [c[0], c[2], c[3]]
                elif q[j + 1, 0] < 1e-6:
                    c = c[:3]
                faces.append([point(*k) for k in c]), normals.append([way(*k) for k in c])
        self.add(faces, paint, l, normals if smooth else None, **more)

    def disc(self, r, y, sides, paint, l="12", start=0.0, **more):
        a = np.radians(start) + np.arange(sides) * TURN / sides
        p = np.stack([np.sin(a) * r, np.full(sides, y), np.cos(a) * r], 1)
        self.add([[p[0], p[k], p[k + 1]] for k in range(1, sides - 1)], paint, l, **more)

    def pipe(self, line, r, paint, l="12", sides=5, ends=False, **more):
        """A tube along a line. r: one number, or one for each point."""
        p = np.array(line, float)
        r = np.broadcast_to(r, len(p))
        way = np.gradient(p, axis=0)
        way /= np.linalg.norm(way, axis=1, keepdims=True).clip(1e-9)
        s = np.cross(way[0], (0, 1, 0) if abs(way[0][1]) < 0.9 else (1, 0, 0))
        rings, outs = [], []
        for k in range(len(p)):
            s = s - way[k] * (s @ way[k])
            s /= np.linalg.norm(s)
            t = np.cross(way[k], s)
            o = np.array([s * np.cos(a) + t * np.sin(a) for a in np.arange(sides) * TURN / sides])
            rings.append(p[k] + o * r[k]), outs.append(o)
        faces, normals = [], []
        for k in range(len(p) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                faces.append([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]]), normals.append([outs[k][i], outs[k][j], outs[k + 1][j], outs[k + 1][i]])
        self.add(faces, paint, l, normals, **more)
        if ends:
            self.add([[rings[-1][0], rings[-1][k], rings[-1][k + 1]] for k in range(1, sides - 1)], paint, l, **more)

    def lump(self, c, r, paint, l="12", sides=8, rings=5, **more):
        """An ellipsoid."""
        t = np.linspace(-np.pi / 2, np.pi / 2, rings + 1)
        a = np.arange(sides + 1) * TURN / sides
        r = np.broadcast_to(r, 3).astype(float)
        u = lambda i, j: np.array([np.cos(t[j]) * np.sin(a[i]), np.sin(t[j]), np.cos(t[j]) * np.cos(a[i])])
        faces, normals = [], []
        for i in range(sides):
            for j in range(rings):
                k = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                k = [k[0], k[2], k[3]] if j == 0 else k[:3] if j == rings - 1 else k
                faces.append([np.array(c) + u(*x) * r for x in k])
                normals.append([(u(*x) / r) / np.linalg.norm(u(*x) / r) for x in k])
        self.add(faces, paint, l, normals, **more)


def model(name, size):
    def keep(f):
        MODELS[name] = (size, f)
        return f
    return keep


def build(name):
    began = time.time()
    size, make = MODELS[name]
    side = size // (2 if QUICK else 1)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = Things()
    make(m)
    own, first = [], {}
    for k, part in enumerate(m.parts):
        if part["same"] is None or part["same"] not in first:
            first[part["same"] or k] = len(own)
            own.append(part)
        part["of"] = first[part["same"] or k]
    starts = np.cumsum([0] + [len(o["p"]) for o in own])
    weight = np.array([o["fine"] * (1.0 if "1" in o["l"] else 0.45 if "2" in o["l"] else 0.3) for o in own])
    uv = unwrap(np.concatenate([o["p"] for o in own]), starts, weight, side)
    for a, b, o in zip(starts, starts[1:], own):
        o["uv"] = uv[a:b]
    p, n, q = (np.concatenate([o[k] for o in own]) for k in ("p", "n", "own"))
    which = np.repeat(np.arange(len(own)), np.diff(starts)).astype(float)
    rows, known = fast.draw(uv, np.concatenate([p, n, q, which[:, None, None].repeat(3, 1)], 2), side)
    rows = rows[known]
    place, way, local, which = rows[:, :3], rows[:, 3:6], rows[:, 6:9], rows[:, 9].round().astype(int)
    way = way / np.linalg.norm(way, axis=1, keepdims=True).clip(1e-6)
    # the light of the sky, on a coarser picture
    trees = {}
    for level in "21":         # each level throws its own shade
        near = np.concatenate([o["p"] for o in m.parts if level in o["l"]] + [np.array([[[-40, 0, 40], [40, 0, 40], [40, 0, -40]], [[-40, 0, 40], [40, 0, -40], [-40, 0, -40]]], float)])
        trees[level] = BVHTree.FromPolygons(near.reshape(-1, 3).tolist(), np.arange(len(near) * 3).reshape(-1, 3).tolist())
    y, x = np.nonzero(known)
    some = np.flatnonzero((x % 2 == 0) & (y % 2 == 0))
    k = np.arange(26) + 0.5
    high, turn = 1 - 1.15 * k / 26, np.pi * (1 + 5 ** 0.5) * k
    sky = np.stack([np.cos(turn) * np.sqrt(1 - high ** 2), high, np.sin(turn) * np.sqrt(1 - high ** 2)], 1)
    seen = np.zeros(known.shape + (2,))
    for s in some:
        tree = trees[own[which[s]]["l"][0]]
        o, d = place[s] + way[s] * 0.02, way[s]
        much = np.clip(sky @ d + 0.05, 0, 1)
        free = sum(w for v, w in zip(sky, much) if w > 0.02 and tree.ray_cast(o.tolist(), v.tolist(), 6.0)[0] is None)
        seen[y[s], x[s]] = free / max(much.sum(), 0.3), 1
    soft = nd.gaussian_filter(seen, (1.3, 1.3, 0))
    light = grown((soft[..., :1] / soft[..., 1:].clip(1e-6)), soft[..., 1] > 0.02)[known][:, 0]
    c, rough, metal, glow = np.zeros((len(rows), 3)), np.full(len(rows), 0.8), np.zeros(len(rows)), np.zeros(len(rows))
    for name_ in {o["paint"] for o in own}:
        mine = np.isin(which, [k for k, o in enumerate(own) if o["paint"] == name_])
        got = PAINTS[name_](place[mine], way[mine], local[mine])
        got = got if isinstance(got, tuple) else (got, 0.75, 0.0, 0.0)
        c[mine], rough[mine], metal[mine], glow[mine] = got
    dust = np.clip(0.5 - place[:, 1] * 0.45 + 0.35 * noise(place, 0.7, 5), 0, 1) * 0.45 + 0.10 * step(0.0, 0.6, noise(place, 0.5, 6))
    c = mix(c, colour("#b89a6c"), dust * (glow == 0))
    c = c * np.where(glow > 0, 1, 0.40 + 0.60 * light)[:, None]
    flat = lambda values: grown(put(values, known), known)[::-1]
    byte = lambda v: (np.clip(v, 0, 1) * 255 + 0.5).astype("u1")
    save(OUT / f"{name}_colour.webp", byte(flat(np.concatenate([c, glow[:, None]], 1))))
    save(OUT / f"{name}_detail.webp", byte(flat(np.stack([0 * rough + 0.5, 0 * rough + 0.5, rough, metal], 1))), 90)
    out = []
    for level in (1, 2, 3):
        got = [(o["p"], o["n"], own[o["of"]]["uv"]) for o in m.parts if str(min(level, 2)) in o["l"]]
        r = np.concatenate([np.concatenate(g[:2] + (g[2] * [1, -1] + [0, 1],), 2) for g in got]).reshape(-1, 8).astype("<f4")
        _, at, same = np.unique(np.round(r, 5), axis=0, return_index=True, return_inverse=True)
        one = r[at]
        out.append((level, (one[:, :3].copy(), one[:, 3:6].copy(), one[:, 6:].copy(), np.zeros((len(one), 2), "<f4"), same.reshape(-1).astype("<u4"))))
    write_glb(OUT / f"{name}.glb", out, False)
    low, top = near[:-2].reshape(-1, 3).min(0), near[:-2].reshape(-1, 3).max(0)
    kb = sum(f.stat().st_size for f in OUT.glob(f"{name}[._]*") if f.suffix != ".import") // 1024
    print(f"{name}: triangles {[len(o[1][4]) // 3 for o in out]}, x {low[0]:.1f} to {top[0]:.1f}, y {low[1]:.1f} to {top[1]:.1f}, z {low[2]:.1f} to {top[2]:.1f}, {kb} KB, {time.time() - began:.0f} s", flush=True)


# ---------------------------------------------------------------- paints: (place, way it looks, place in its own part) to colour

PAINTS = {}
RED, BLUE, YELLOW, CREAM, TURQUOISE = "#c4321f", "#1f63a0", "#efb12a", "#f3e6c6", "#2fa79c"


def plain(name, c, rough=0.75, metal=0.0, glow=0.0, uneven=0.07, size=0.4):
    PAINTS[name] = lambda p, n, q: (colour(c) * (1 + uneven * noise(p, size, 3) + 0.03 * noise(p, 0.06, 4, 1))[:, None], rough, metal, glow)


def paint(name, rough=0.7, metal=0.0):
    def keep(f):
        PAINTS[name] = lambda p, n, q: (f(p, n, q), rough, metal, 0.0)
        return f
    return keep


for one in (("red", RED, 0.45), ("blue", BLUE, 0.45), ("yellow", YELLOW, 0.5), ("cream", CREAM, 0.6), ("turquoise", TURQUOISE, 0.5), ("tyre", "#2a2826", 0.95), ("hub", "#c9c3b4", 0.45, 0.4), ("dark", "#241f1d", 0.9), ("steel", "#8f9498", 0.4, 0.7),
            ("glass", "#8fb4bd", 0.15), ("tea", "#a3260f", 0.12), ("rim", "#f4d9b8", 0.2), ("lamp", "#fff0c0", 0.3), ("skin", "#b8794f", 0.7), ("black", "#1b181d", 0.75), ("shawl", "#d99a3c", 0.95), ("grey", "#c9c4be", 0.9), ("wood", "#8a5a34", 0.7), ("pole", "#e9dcc0", 0.6), ("gold", "#dca83a", 0.3, 0.8)):
    plain(*one)
plain("ember", "#ff7a22", 0.8, 0.0, 0.85, 0.3, 0.1)


@paint("brass", 0.30, 0.75)
def _(p, n, q):
    c = mix(np.ones((len(p), 3)) * colour("#dc9f35"), colour("#f4cf73"), step(0.0, 1.0, n[:, 1]) * 0.8)
    return mix(c, colour("#8a5a1e"), 0.45 * step(0.1, 0.6, noise(p, 0.35, 11)))


def diamond(u, v, w, h):
    return np.abs(u) / w + np.abs(v) / h - 1


@paint("panel", 0.5)
def _(p, n, q):
    """The boards of the tea cart, painted by hand: a red frame, blue fields, a yellow star of diamonds in each, and white dots."""
    side = np.abs(n[:, 0]) > np.abs(n[:, 2])
    u, v = np.where(side, p[:, 2] + 1.05, p[:, 0]), p[:, 1] - 1.33
    wide = np.where(side, 0.966, 0.80)
    u = u + 0.012 * noise(p, 0.3, 15)
    a = u - np.round(u / wide) * wide
    c = np.ones((len(p), 3)) * colour(RED)
    field = np.maximum(np.abs(a) - wide * 0.41, np.abs(v) - 0.27)
    c = mix(c, colour(YELLOW), step(0.045, 0.030, field))
    c = mix(c, colour(BLUE), step(0.005, -0.010, field))
    c = mix(c, colour(CREAM), step(0.03, 0.0, diamond(a, v, 0.36, 0.25)))
    c = mix(c, colour(RED), step(0.03, 0.0, diamond(a, v, 0.29, 0.195)))
    c = mix(c, colour(YELLOW), step(0.05, 0.0, diamond(a, v, 0.16, 0.11)))
    for s in (-1, 1):
        for t in (-1, 1):
            c = mix(c, colour(CREAM), step(0.045, 0.03, np.hypot(a - s * 0.31, v - t * 0.19)))
    dots = np.hypot((u / 0.12 - np.round(u / 0.12)) * 0.12, np.abs(v) - 0.345)
    c = mix(c, colour(CREAM), step(0.030, 0.018, dots))
    return c * (1 + 0.06 * noise(p, 0.5, 16))[:, None]


@paint("stripes", 0.8)
def _(p, n, q):
    """The umbrella: q is its own place, with the pole at x = z = 0."""
    a = np.arctan2(q[:, 0], q[:, 2]) / TURN * 8
    c = np.where((np.floor(a) % 2 == 0)[:, None], colour("#d2301f"), colour("#f7ecd2"))
    r = np.hypot(q[:, 0], q[:, 2])
    c = mix(c, colour("#1f63a0"), step(0.02, 0.0, np.abs(r - 2.06) - 0.05) * 0.95)
    c = mix(c, colour(YELLOW), step(0.24, 0.20, r))
    return c * (1 + 0.05 * noise(p, 0.6, 17))[:, None]


@paint("parasol", 0.8)
def _(p, n, q):
    r, a = np.hypot(q[:, 0], q[:, 2]), np.arctan2(q[:, 0], q[:, 2]) / TURN * 10
    c = mix(np.ones((len(p), 3)) * colour("#f2c23a"), colour("#fbf1d8"), (np.floor(a) % 2)[:])
    c = mix(c, colour("#d8506a"), step(0.02, 0.0, np.abs(r - 1.36) - 0.07))
    return c * (1 + 0.05 * noise(p, 0.6, 18))[:, None]


@paint("roses", 0.95)
def _(p, n, q):
    """The cloth of the armchair: roses that one knows from an aircraft."""
    side = np.argmax(np.abs(n), 1)
    u, v = np.where(side == 0, p[:, 2], p[:, 0]), np.where(side == 1, p[:, 2], p[:, 1])
    c = np.ones((len(p), 3)) * colour("#f2dcc0")
    for size, off, r in ((0.52, 0.0, 0.175), (0.52, 0.26, 0.12)):
        i, j = np.round((u - off) / size), np.round((v - off) / size)
        jit = lambda k: np.modf(np.abs(np.sin(i * 12.9 + j * 78.2 + side * 3.3 + k) * 43758.5))[0] - 0.5
        x, y = u - off - i * size - 0.12 * jit(1), v - off - j * size - 0.12 * jit(2)
        a, d = np.arctan2(y, x), np.hypot(x, y)
        for t in (0.6, 2.7, 4.5):
            lx, ly = x - 1.12 * r * np.cos(t + jit(3)), y - 1.12 * r * np.sin(t + jit(3))
            c = mix(c, colour("#5f8a4a"), step(0.02, 0.0, np.hypot(lx, ly) - 0.42 * r))
        c = mix(c, colour("#cf3a4e"), step(0.02, 0.0, d - r * (1 + 0.10 * np.cos(5 * a))))
        c = mix(c, colour("#f08c90"), step(0.015, 0.0, np.abs(d - r * (0.55 + 0.10 * np.sin(3 * a))) - 0.018))
        c = mix(c, colour("#8f1f33"), step(0.015, 0.0, d - r * 0.20))
    return c * (1 + 0.05 * noise(p, 0.3, 19))[:, None]


@paint("wicker", 0.9)
def _(p, n, q):
    a = np.arctan2(q[:, 0], q[:, 2]) * 7
    w = np.sin(p[:, 1] * TURN / 0.09 + np.pi * (np.floor(a) % 2))
    return colour("#c08d4c") * (0.86 + 0.24 * w * np.abs(np.sin(a * np.pi)) ** 0.3)[:, None]


@paint("cloth", 0.9)
def _(p, n, q):
    f = lambda t: step(-0.1, 0.1, np.sin(t * TURN / 0.16))
    return mix(mix(np.ones((len(p), 3)) * colour("#fbf3e4"), colour("#d9604f"), 0.55 * f(p[:, 0])), colour("#c23a2e"), 0.55 * f(p[:, 2]))


@paint("table", 0.28, 0.8)
def _(p, n, q):
    """A great tray of brass with rings and leaves beaten into it."""
    r, a = np.hypot(p[:, 0], p[:, 2]), np.arctan2(p[:, 0], p[:, 2])
    c = mix(np.ones((len(p), 3)) * colour("#dca23a"), colour("#f2cb70"), step(-0.2, 0.6, noise(p, 0.8, 21)))
    line = np.min([np.abs(r - x) - 0.018 for x in (0.42, 0.50, 1.02, 1.10, 1.74, 1.80)], 0)
    c = mix(c, colour("#8a561a"), 0.8 * step(0.02, 0.0, line))
    leaf = np.abs(np.abs(np.sin(a * 8)) - np.clip(np.sin((r - 0.50) / 0.52 * np.pi), 0, 1)) - 0.07
    c = mix(c, colour("#94601f"), 0.7 * step(0.05, 0.0, leaf) * (r > 0.5) * (r < 1.02))
    star = np.abs(np.abs(np.cos(a * 4)) - np.clip(1 - r / 0.42, 0, 1)) - 0.06
    return mix(c, colour("#94601f"), 0.7 * step(0.05, 0.0, star) * (r < 0.42))


# ---------------------------------------------------------------- the models

def wheel(m, x, y, z, r, wide, hub="yellow"):
    with m.at(x, y, z, roll=90):
        for l, n in (("1", 14), ("2", 9)):
            m.turned([(r, -wide / 2), (r, wide / 2)], n, "tyre", l, same=f"tread{r}{l}", fine=0.5)
            for s in (-1, 1):
                with m.at(tip=0 if s > 0 else 180):
                    m.disc(r, wide / 2, n, "tyre", l, same=f"side{r}{l}", fine=0.6)
                    m.turned([(r * 0.58, wide / 2 + 0.005), (r * 0.40, wide / 2 + 0.035), (0, wide / 2 + 0.05)][:: 1], n, hub, l, same=f"hub{r}{l}{hub}", fine=0.8)


def glass(m, x, y, z, size=1.0, l="12"):
    """A small glass of red tea, with a bright rim."""
    with m.at(x, y, z):
        for k, n in (("1", 7), ("2", 4)):
            if k in l:
                r = size
                m.turned([(0.62 * r, 0), (0.56 * r, 0.5 * r), (0.72 * r, 1.75 * r)], n, "tea", k, same=f"tea{size}{k}", fine=0.7) if k == "1" else m.turned([(0.6 * r, 0), (0.72 * r, 1.75 * r)], n, "tea", k, same=f"tea{size}{k}", fine=0.8)
                if k == "1":
                    m.turned([(0.72 * r, 1.75 * r), (0.76 * r, 2.05 * r), (0.66 * r, 1.98 * r)], n, "rim", k, same=f"rim{size}{k}", fine=0.7)
                m.disc(0.68 * r, 1.80 * r, n, "tea", k, same=f"top{size}{k}", fine=1.2)


def tray(m, x, y, z, r, many, size, turn=0.0):
    with m.at(x, y, z, turn):
        for l, n in (("1", 14), ("2", 8)):
            m.turned([(r * 0.9, 0), (r, 0.07), (r * 0.94, 0.09), (r * 0.90, 0.03)], n, "brass", l) if l == "1" else None
            m.disc(r * (0.92 if l == "1" else 1), 0.035, n, "brass", l)
        for k in range(many):
            a = k * TURN / (many - 1) if k else 0
            glass(m, np.sin(a) * r * 0.62 * (k > 0), 0.04, np.cos(a) * r * 0.62 * (k > 0), size)


def umbrella(m, r, high, paint_, deep, sides, knob="yellow"):
    """The pole is at x = z = 0, the edge at y = 0."""
    curve = lambda k: [(r * np.cos(t), high * np.sin(t) ** 0.9 if t else 0.0) for t in np.linspace(0, np.pi / 2, k + 1)[:-1]] + [(0, high)]
    for l, n, k in (("1", sides, 4), ("2", sides, 2)):
        m.turned(curve(k), n, paint_, l, fine=1.2)
        a = np.arange(n + 1) * TURN / n
        at = lambda t, rr, y: (np.sin(t) * rr, y, np.cos(t) * rr)
        faces = []
        for i in range(n):
            mid = (a[i] + a[i + 1]) / 2
            faces.append([at(a[i], r, 0), at(mid, r * 1.015, -deep), at(a[i + 1], r, 0)])
        m.add(faces, paint_, l)
        m.lump((0, high + 0.06, 0), (0.13, 0.15, 0.13), knob, l, 6 if l == "1" else 4, 3 if l == "1" else 2)


@model("tea-cart", 1024)
def tea_cart(m):
    wheel(m, 0, 0.42, 1.98, 0.42, 0.24, "yellow")
    for s in (-1, 1):
        wheel(m, s * 1.02, 0.46, -1.55, 0.46, 0.26, "yellow")
        # wings over the wheels
        with m.at(s * 1.06, 0.46, -1.55, roll=90):
            m.turned([(0.56, -0.20), (0.56, 0.20)], 7, "blue", "1", 0, part=0.5), m.turned([(0.56, -0.20), (0.56, 0.20)], 3, "blue", "2", 0, part=0.5)
    # the bed with its painted boards
    m.box(-1.12, 1.12, 0.62, 0.92, -2.42, 0.36, "dark", "12", without="t")
    m.box(-1.16, 1.16, 0.92, 1.76, -2.50, 0.40, "panel", "12", without="tb", fine=1.7)
    m.add([[(-1.16, 1.76, 0.40), (1.16, 1.76, 0.40), (1.16, 1.76, -2.50), (-1.16, 1.76, -2.50)]], "wood", "12")      # the counter
    for a, b, c, d in ((-1.24, 1.24, 0.32, 0.46), (-1.24, 1.24, -2.56, -2.42), (-1.24, -1.10, -2.42, 0.32), (1.10, 1.24, -2.42, 0.32)):
        m.box(a, b, 1.72, 1.86, c, d, "yellow", "12")
    for x in (-1.16, 1.16):
        for z in (-2.5, 0.4):
            m.lump((x, 1.95, z), 0.10, "red", "1", 6, 4)
    # the kettle on its fire
    with m.at(0.12, 1.76, -1.60, 68), m.grown(1.28):
        m.box(-0.52, 0.52, 0, 0.30, -0.52, 0.52, "dark", "12", taper=(0.06, 0.06))
        m.box(-0.36, 0.36, 0.06, 0.24, 0.40, 0.535, "ember", "1", without="btkrl")
        prof = [(0.44, 0.30), (0.68, 0.48), (0.74, 0.76), (0.60, 1.08), (0.32, 1.24)]
        m.turned(prof, 14, "brass", "1", fine=1.4), m.turned(prof[::2], 8, "brass", "2")
        m.turned([(0.36, 1.22), (0.30, 1.32), (0.10, 1.38), (0, 1.39)], 12, "brass", "1"), m.disc(0.32, 1.24, 8, "brass", "2")
        m.lump((0, 1.46, 0), 0.10, "red", "1", 6, 4)
        m.pipe([(0, 0.62, 0.62), (0, 0.74, 0.92), (0, 1.02, 1.08), (0, 1.22, 1.24)], [0.16, 0.12, 0.085, 0.07], "brass", "1", 7), m.pipe([(0, 0.6, 0.6), (0, 1.22, 1.24)], [0.14, 0.07], "brass", "2", 3)
        t = np.linspace(0, np.pi, 9)
        m.pipe(np.stack([0 * t, 1.12 + 0.58 * np.sin(t), -0.52 * np.cos(t)], 1), 0.052, "wood", "1", 5), m.pipe([(0, 1.1, -0.52), (0, 1.66, -0.3), (0, 1.66, 0.3), (0, 1.1, 0.52)], 0.05, "wood", "2", 3)
    tray(m, -0.56, 1.77, -0.22, 0.50, 7, 0.095, 20), tray(m, 0.56, 1.77, -0.22, 0.50, 7, 0.095, 8)
    # tins of tea and sugar
    for x, z, c, h in ((0.96, -2.25, "blue", 0.42), (-0.96, -2.25, "red", 0.40), (-0.96, -1.95, "turquoise", 0.32)):
        with m.at(x, 1.76, z):
            m.turned([(0.13, 0), (0.13, h), (0, h + 0.04)], 8, c, "1", smooth=False)
    # the front: a saddle, a round nose with its lamp, handlebars and a small windscreen
    m.box(-0.62, 0.62, 0.50, 0.66, 0.36, 1.55, "dark", "12")
    m.box(-0.55, 0.55, 0.66, 1.06, 0.44, 1.02, "blue", "12", taper=(0.04, 0.04)), m.box(-0.50, 0.50, 1.06, 1.20, 0.48, 0.98, "red", "1", taper=(0.05, 0.05))
    nose = [(-0.80, 0.50, 1.55), (0.80, 0.50, 1.55), (0.72, 1.42, 1.50), (-0.72, 1.42, 1.50)]
    tip = [(-0.36, 0.60, 2.42), (0.36, 0.60, 2.42), (0.34, 1.22, 2.30), (-0.34, 1.22, 2.30)]
    m.add([tip, [nose[1], nose[2], tip[2], tip[1]], [nose[0], tip[0], tip[3], nose[3]], [tip[3], tip[2], nose[2], nose[3]], [nose[1], nose[0], nose[3], nose[2]]], "red", "12")
    m.box(-0.30, 0.30, 0.30, 0.72, 1.62, 2.40, "blue", "1", taper=(0.02, 0.1))
    m.add([[(-0.10, 1.30, 2.312), (0.10, 1.30, 2.312), (0.10, 1.47, 1.52), (-0.10, 1.47, 1.52)]], "yellow", "1")
    with m.at(0, 0.98, 2.36, tip=84):
        m.turned([(0.22, 0), (0.24, 0.10), (0.20, 0.13)], 10, "brass", "1"), m.disc(0.20, 0.125, 10, "lamp", "1"), m.disc(0.24, 0.06, 6, "lamp", "2")
    m.pipe([(-0.62, 1.60, 1.16), (-0.35, 1.62, 1.40), (0.35, 1.62, 1.40), (0.62, 1.60, 1.16)], 0.045, "steel", "1", 4)
    m.add([[(-0.66, 1.42, 1.56), (0.66, 1.42, 1.56), (0.56, 2.02, 1.40), (-0.56, 2.02, 1.40)]], "glass", "12")
    m.pipe([(-0.68, 1.42, 1.56), (-0.58, 2.05, 1.40), (0.58, 2.05, 1.40), (0.68, 1.42, 1.56)], 0.045, "yellow", "1", 4)
    # a rope with small flags from the pole to the back
    a, b = np.array([-1.16, 2.9, -2.45]), np.array([1.16, 2.9, -2.45])
    for x in (-1.16, 1.16):
        m.pipe([(x, 1.8, -2.45), (x, 2.95, -2.45)], 0.04, "blue", "1", 4)
    for k in range(7):
        t0, t1 = k / 7 + 0.01, (k + 1) / 7 - 0.01
        q = [a + (b - a) * t + np.array([0, -0.9 * t * (1 - t), 0]) for t in (t0, t1)]
        m.add([[q[0], (q[0] + q[1]) / 2 + np.array([0, -0.30, 0.03]), q[1]]], ("yellow", "red", "cream", "blue")[k % 4], "12", fine=0.7)
    # the umbrella leans a little, and leaves the kettle in the sun
    m.pipe([(-0.35, 1.7, 0.15), (-0.30, 3.6, 0.95)], 0.055, "pole", "12", 5)
    with m.at(-0.29, 3.05, 0.95, tip=9, roll=5):
        umbrella(m, 2.25, 0.95, "stripes", 0.24, 16)


@model("granny-cart", 1024)
def granny_cart(m):
    wheel(m, 0, 0.42, 2.12, 0.42, 0.24, "cream")
    for s in (-1, 1):
        wheel(m, s * 0.98, 0.44, -1.75, 0.44, 0.26, "cream")
        with m.at(s * 1.02, 0.44, -1.75, roll=90):
            m.turned([(0.55, -0.18), (0.55, 0.18)], 7, "turquoise", "1", 0, part=0.5), m.turned([(0.55, -0.18), (0.55, 0.18)], 3, "turquoise", "2", 0, part=0.5)
    # the bed
    m.box(-1.02, 1.02, 0.55, 0.78, -2.72, 0.70, "dark", "12", without="t")
    m.add([[(-1.08, 0.86, 0.72), (1.08, 0.86, 0.72), (1.08, 0.86, -2.76), (-1.08, 0.86, -2.76)]], "wood", "12")
    for a, b, c, d in ((-1.10, 1.10, 0.62, 0.72), (-1.10, 1.10, -2.76, -2.66), (-1.10, -1.00, -2.66, 0.62), (1.00, 1.10, -2.66, 0.62)):
        m.box(a, b, 0.74, 1.24, c, d, "turquoise", "12"), m.box(a - 0.03, b + 0.03, 1.24, 1.30, c - 0.03, d + 0.03, "cream", "1")
    # the cab: round and old, with a cream roof
    ring = lambda y, x, z0, z1, k=0.24: [(-x + k, y, z1), (x - k, y, z1), (x, y, z1 - k * 1.4), (x, y, z0), (-x, y, z0), (-x, y, z1 - k * 1.4)]
    rings = [ring(0.46, 0.96, 0.80, 2.58), ring(1.12, 1.00, 0.80, 2.66), ring(1.22, 0.96, 0.80, 2.40), ring(1.86, 0.86, 0.86, 2.02), ring(2.06, 0.74, 0.96, 1.88)]
    for r0, r1, c, l in ((0, 1, "turquoise", "12"), (1, 2, "cream", "12"), (2, 3, "glass", "12"), (3, 4, "cream", "12")):
        m.add([[rings[r0][k], rings[r0][(k + 1) % 6], rings[r1][(k + 1) % 6], rings[r1][k]] for k in range(6)], c, l)
    top = rings[4]
    m.add([[top[0], top[1], top[2], top[5]], [top[5], top[2], top[3], top[4]]], "cream", "12")
    for k in range(6):          # posts between the windows
        m.pipe([rings[2][k], rings[3][k]], 0.055, "turquoise", "1", 4)
    for s in (-1, 1):
        with m.at(s * 0.58, 0.92, 2.60, tip=88):
            m.turned([(0.17, 0), (0.17, 0.09), (0.13, 0.11)], 9, "steel", "1", same="ring"), m.disc(0.14, 0.105, 9, "lamp", "1", same="eye"), m.disc(0.18, 0.08, 5, "lamp", "2", same="eye2")
        m.lump((s * 1.10, 1.46, 1.92), (0.12, 0.09, 0.05), "steel", "1", 6, 3)
    m.box(-0.86, 0.86, 0.42, 0.56, 2.56, 2.72, "steel", "12")
    m.box(-0.34, 0.34, 0.72, 0.98, 2.60, 2.68, "cream", "1", without="bk")
    m.box(-0.30, 0.30, 0.34, 0.62, 1.70, 2.40, "dark", "1")

    # the armchair: this is the thing one sees
    with m.at(-0.18, 0.86, -1.02):
        for x in (-0.68, 0.68):
            for z in (-0.55, 0.62):
                m.box(x - 0.07, x + 0.07, 0, 0.16, z - 0.07, z + 0.07, "wood", "1")
        m.box(-0.84, 0.84, 0.14, 0.50, -0.70, 0.74, "roses", "12", fine=1.2)
        m.box(-0.54, 0.54, 0.50, 0.74, -0.40, 0.80, "roses", "12", taper=(0.05, 0.05), fine=1.2)
        # its back is high and round
        prof = [(-0.80, 0.4), (-0.86, 1.30), (-0.70, 1.78), (-0.34, 2.02), (0.34, 2.02), (0.70, 1.78), (0.86, 1.30), (0.80, 0.4)]
        for l, q in (("1", prof), ("2", [prof[k] for k in (0, 1, 3, 4, 6, 7)])):
            lean = lambda y: -0.16 * (y - 0.4)
            f, k = [(x, y, -0.38 + lean(y)) for x, y in q], [(x, y, -0.74 + lean(y)) for x, y in q]
            m.add([[f[0], f[n + 1], f[n]] for n in range(1, len(q) - 1)], "roses", l, fine=1.2)
            m.add([[k[0], k[n], k[n + 1]] for n in range(1, len(q) - 1)], "roses", l)
            m.add([[f[n], f[n + 1], k[n + 1], k[n]] for n in range(len(q) - 1)], "roses", l)
        for s in (-1, 1):       # thick rolled arms
            m.box(s * 0.74 - 0.16, s * 0.74 + 0.16, 0.50, 0.92, -0.62, 0.70, "roses", "12", fine=1.1)
            m.pipe([(s * 0.76, 0.98, -0.60), (s * 0.76, 0.98, 0.76)], 0.22, "roses", "1", 9, ends=True, fine=1.1), m.pipe([(s * 0.76, 0.98, -0.60), (s * 0.76, 0.98, 0.76)], 0.22, "roses", "2", 5, ends=True)
        # Teta Anisa: small, round, in black, with the shawl that she knitted
        with m.at(0, 0.02, -0.02), m.grown(1.16):
            m.lump((0, 0.98, 0.06), (0.44, 0.50, 0.40), "black", "12", 9, 5)
            m.lump((0, 0.88, 0.42), (0.40, 0.22, 0.42), "black", "1", 8, 4)
            m.box(-0.36, 0.36, 0.22, 0.90, 0.62, 0.92, "black", "12", taper=(0.02, 0.06))
            for s in (-1, 1):
                m.lump((s * 0.15, 0.20, 0.96), (0.10, 0.07, 0.15), "dark", "1", 6, 3)
                m.pipe([(s * 0.34, 1.26, 0.08), (s * 0.60, 1.12, 0.24), (s * 0.70, 1.22, 0.56)], [0.15, 0.13, 0.09], "shawl", "1", 6), m.pipe([(s * 0.30, 1.24, 0.08), (s * 0.68, 1.18, 0.60)], [0.15, 0.09], "shawl", "2", 4, ends=True)
                m.lump((s * 0.71, 1.24, 0.64), (0.085, 0.07, 0.11), "skin", "1", 6, 3)
            shawl = [(0.55, 1.00), (0.47, 1.24), (0.24, 1.46)]
            with m.at(0, 0, 0.04):
                m.turned(shawl, 10, "shawl", "1"), m.turned([shawl[0], shawl[2]], 6, "shawl", "2")
            m.lump((0, 1.68, 0.06), (0.285, 0.30, 0.285), "black", "1", 9, 6), m.lump((0, 1.68, 0.06), (0.285, 0.30, 0.285), "black", "2", 6, 3)
            m.lump((0, 1.655, 0.165), (0.205, 0.225, 0.225), "skin", "1", 8, 5), m.lump((0, 1.65, 0.18), (0.20, 0.22, 0.22), "skin", "2", 5, 3)
            m.lump((0, 1.80, 0.19), (0.17, 0.085, 0.16), "grey", "1", 7, 4)
            for s in (-1, 1):
                t = np.arange(7) * TURN / 6
                m.pipe(np.stack([s * 0.085 + 0.065 * np.cos(t), 1.645 + 0.06 * np.sin(t), 0.415 - 0.25 * np.abs(0.085 + 0.065 * np.cos(t) * s) ** 1.2 * 0.6 + 0 * t], 1), 0.013, "gold", "1", 3, fine=0.5)
            m.lump((0, 1.62, 0.40), (0.04, 0.05, 0.05), "skin", "1", 5, 3)
    # the basket beside her, under a cloth
    with m.at(0.74, 0.86, 0.12):
        for l, n in (("1", 12), ("2", 6)):
            m.turned([(0.27, 0), (0.36, 0.42), (0.38, 0.45)], n, "wicker", l, fine=1.2)
            m.turned([(0.37, 0.44), (0.26, 0.54), (0, 0.58)], n, "cloth", l, fine=1.2)
        t = np.linspace(0, np.pi, 8)
        m.pipe(np.stack([0 * t, 0.44 + 0.44 * np.sin(t), 0.35 * np.cos(t)], 1), 0.032, "wicker", "1", 4)
    # the parasol stands behind her and leans back, so that one sees her
    m.pipe([(0.72, 0.9, -2.35), (0.62, 3.4, -2.20)], 0.045, "pole", "12", 5)
    with m.at(0.50, 3.2, -2.10, tip=-13, roll=6):
        umbrella(m, 1.50, 0.62, "parasol", 0.16, 10, "cream")


@model("cafe-chair", 512)
def cafe_chair(m):
    """3 m high. Only its seat and back are light, so that a tint colours them most."""
    for s in (-1, 1):
        m.pipe([(s * 0.78, 0, 0.80), (s * 0.68, 1.45, 0.66)], [0.075, 0.095], "wood", "12", 6)
        back = [(s * 0.74, 0, -0.88), (s * 0.66, 1.45, -0.66), (s * 0.68, 2.25, -0.80), (s * 0.70, 2.96, -1.06)]
        m.pipe(back, [0.075, 0.095, 0.085, 0.07], "wood", "1", 6, ends=True), m.pipe([back[0], back[1], back[3]], 0.085, "wood", "2", 4, ends=True)
        m.pipe([(s * 0.74, 0.62, 0.75), (s * 0.71, 0.62, -0.79)], 0.05, "wood", "12", 5)
    m.pipe([(-0.73, 0.80, 0.73), (0.73, 0.80, 0.73)], 0.05, "wood", "12", 5), m.pipe([(-0.71, 0.80, -0.77), (0.71, 0.80, -0.77)], 0.05, "wood", "1", 5)
    m.box(-0.80, 0.80, 1.36, 1.46, -0.74, 0.80, "wood", "12", without="t")
    edge = lambda y, k: [(-0.70 * k, y, 0.84 * k), (0.70 * k, y, 0.84 * k), (0.86 * k, y, 0.66 * k), (0.80 * k, y, -0.72 * k), (-0.80 * k, y, -0.72 * k), (-0.86 * k, y, 0.66 * k)]
    lo, hi, top = edge(1.44, 1.0), edge(1.54, 1.0), edge(1.59, 0.90)
    for q0, q1 in ((lo, hi), (hi, top)):
        m.add([[q0[k], q0[(k + 1) % 6], q1[(k + 1) % 6], q1[k]] for k in range(6)], "cream", "12")
    m.add([[top[0], top[1], top[2], top[5]], [top[5], top[2], top[3], top[4]]], "cream", "12")

    def board(y0, y1, z0, z1, arch, l, k):
        """A bent board between the posts of the back."""
        a = np.linspace(-1, 1, k + 1)
        f = lambda y, z, out: [np.array([0.70 * t, y + (arch * (1 - t * t) if y == y1 else 0), z - 0.16 * (1 - t * t) + out]) for t in a]
        fl, fh, bl, bh = f(y0, z0, 0.05), f(y1, z1, 0.05), f(y0, z0, -0.05), f(y1, z1, -0.05)
        way = lambda n, s: (-0.42 * a[n] * s, 0.18 * s, 0.9 * s)
        m.add([[fl[n], fl[n + 1], fh[n + 1], fh[n]] for n in range(k)], "cream", l, [[way(n, 1), way(n + 1, 1), way(n + 1, 1), way(n, 1)] for n in range(k)])
        m.add([[bl[n + 1], bl[n], bh[n], bh[n + 1]] for n in range(k)], "cream", l, [[way(n + 1, -1), way(n, -1), way(n, -1), way(n + 1, -1)] for n in range(k)])
        m.add([[fh[n], fh[n + 1], bh[n + 1], bh[n]] for n in range(k)] + [[bl[n], bl[n + 1], fl[n + 1], fl[n]] for n in range(k)], "cream", l)
    board(2.36, 2.92, -0.84, -1.04, 0.16, "1", 6), board(2.36, 2.92, -0.84, -1.04, 0.16, "2", 3)
    board(1.90, 2.12, -0.74, -0.78, 0.0, "1", 5), board(1.90, 2.12, -0.74, -0.78, 0.0, "2", 2)


@model("tea-table", 1024)
def tea_table(m):
    y = 2.0
    for l, n in (("1", 32), ("2", 18)):
        prof = [(1.72, y - 0.10), (1.97, y + 0.04), (2.0, y + 0.15), (1.93, y + 0.16), (1.86, y + 0.05)] if l == "1" else [(1.75, y - 0.08), (2.0, y + 0.14), (1.88, y + 0.05)]
        m.turned(prof, n, "brass", l, smooth=l == "1")
        m.disc(1.87, y + 0.05, n, "table", l, fine=1.6)
    for k in range(3):
        a = k * TURN / 3 + 0.5
        d = np.array([np.sin(a), 0, np.cos(a)])
        line = [d * 1.35 + (0, y - 0.05, 0), d * 0.95 + (0, 1.45, 0), d * 0.55 + (0, 0.95, 0), d * 0.95 + (0, 0.42, 0), d * 1.45 + (0, 0.06, 0)]
        m.pipe(line, [0.09, 0.10, 0.12, 0.10, 0.08], "wood", "1", 6), m.pipe([line[0], line[2], line[4]], 0.10, "wood", "2", 4)
        m.lump(line[-1] + (0, 0.02, 0), 0.12, "brass", "1", 6, 4)
    m.lump((0, 0.95, 0), (0.62, 0.10, 0.62), "brass", "12", 9, 4)
    for k in range(12):
        a, r = (k * TURN / 8 + 0.2, 1.36) if k < 8 else ((k - 8) * TURN / 4 + 0.6, 0.66)
        glass(m, np.sin(a) * r, y + 0.05, np.cos(a) * r, 0.24)
        with m.at(np.sin(a) * r, y + 0.052, np.cos(a) * r):
            m.turned([(0.29, 0), (0.33, 0.045), (0.16, 0.03)], 10, "rim", "1", same="saucer", fine=0.6)


if __name__ == "__main__":
    for name in [a for a in sys.argv[1:] if not a.startswith("--")] or list(MODELS):
        build(name)
    write_import_settings()
