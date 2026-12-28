"""Hair, brows, beards and lashes: a few guides walk over the skin, and many hairs follow them."""
import numpy as np
from scipy.spatial import cKDTree
from sculpt import ask, slope, step


def roots(verts, faces, chance, many, rng):
    """Places on the skin. chance(points) says how likely a hair is there, 0 to 1."""
    a, b, c = (verts[faces[:, i]] for i in range(3))
    size = np.linalg.norm(np.cross(b - a, c - a), axis=1) * np.clip(chance((a + b + c) / 3), 0, 1)
    pick = rng.choice(len(faces), many, p=size / size.sum())
    u, v = rng.random((2, many))
    u, v = np.where(u + v > 1, 1 - u, u), np.where(u + v > 1, 1 - v, v)
    return a[pick] + (b[pick] - a[pick]) * u[:, None] + (c[pick] - a[pick]) * v[:, None]


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def walk(form, start, way, length, height, steps=14, fall=0.0, stiff=0.0):
    """Guides: from each root along way(p, t), always height(p, t) over the skin. fall: how much weight pulls down where nothing carries them."""
    p = start.copy().astype(np.float32)
    out = [p.copy()]
    length = np.broadcast_to(length, len(p))[:, None] / steps
    old = None
    for n in range(1, steps + 1):
        t = n / steps
        g = slope(form, p, 0.12)
        w = np.asarray(way(p, t), np.float32)
        far = ask(form, p)[:, None]
        near = np.clip(1.6 - far / 2.0, 0, 1)
        w = w - g * (w * g).sum(-1, keepdims=True) * near
        w = unit(w) + np.array([0, 0, -fall], np.float32) * t
        if old is not None:
            w = unit(w) * (1 - stiff) + old * stiff
        old = unit(w)
        p = p + old * length
        d = ask(form, p)
        h = np.asarray(height(p, t))
        p = p + slope(form, p, 0.12) * np.maximum(h - d, 0)[:, None].astype(np.float32)
        out.append(p.copy())
    return np.stack(out, 1)


def follow(guides, start, rng, clump=0.6, stray=0.05, curl=0.0, turns=2.0, even=2, cutoff=0.25, loose=1.0):
    """Many hairs that go the way of the guides beside them. Gives all points in a row, and how many each has."""
    tree = cKDTree(guides[:, 0])
    dist, near = tree.query(start, even)
    steps = guides.shape[1]
    t = np.linspace(0, 1, steps)[None, :, None]
    w = 1 / (dist + 0.05) ** 3
    w /= w.sum(1, keepdims=True)
    lead = guides[near[:, 0]]
    mix = sum(w[:, i, None, None] * (guides[near[:, i]] - guides[near[:, i], :1]) for i in range(even))
    away = (start - guides[near[:, 0], 0])[:, None]
    path = start[:, None] + mix
    tight = lead + away * (1 - 0.86 * t ** 0.7)
    path = path * (1 - clump * t ** 0.6) + tight * clump * t ** 0.6
    many = len(start)
    a = rng.normal(size=(many, 1, 3)) * stray
    b = rng.normal(size=(many, 1, 3)) * stray * 0.7
    path = path + a * t * loose + b * np.sin(t * 7 + rng.random((many, 1, 1)) * 6)
    if curl:
        ph = (near[:, 0] * 2.399)[:, None, None] + rng.normal(size=(many, 1, 1)) * 0.35
        along = unit(np.gradient(path, axis=1))
        s1 = unit(np.cross(along, np.array([0.3, 0.2, 1.0])))
        s2 = np.cross(along, s1)
        path = path + curl * np.minimum(t * 3, 1) * (np.cos(ph + t * turns * 2 * np.pi) * s1 + np.sin(ph + t * turns * 2 * np.pi) * s2)
    # not all are as long as their guide
    keep = np.maximum(3, np.round(steps * (1 - cutoff * rng.random(many) ** 2))).astype(int)
    take = np.arange(steps)[None] < keep[:, None]
    return path[take], keep


def scalp(line=6.6, temple=0.8, side=2.0, nape=-7.0, peak=0.0, thin=0.0):
    """How likely hair grows at a place of the head. line: the height of the hairline in the middle; temple: how deep the corners go back."""
    def chance(p):
        x, f, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
        front = np.interp(z, [-9, -4.5, -2.6, 1.0, 3.2, line - 0.6, line + 0.6, line + 3], [-3.6, -2.8, side, side + 0.3, 4.4 - temple, 6.6 - temple * 1.6, 8.2, 12.0])
        front = front - peak * np.exp(-(x / 1.2) ** 2) * 0 + np.where(z > line - 1.4, -0.9 * temple * np.exp(-((x - 4.6) / 1.4) ** 2), 0)
        ear = ((f + 1.2) / 2.3) ** 2 + ((z + 1.4) / 2.6) ** 2 < 1
        inside = step(0.35, -0.35, f - front) * step(nape - 0.6, nape + 0.6, z)
        return np.where(ear & (x > 5.5), 0, inside) * (1 - thin * step(7, 11, z))
    return chance


def brow(head, side, many, rng, thick=0.5, length=0.95, wild=0.15, form=None):
    """Roots and guides of one brow."""
    k = head.k
    t = rng.random(many) ** 0.9
    x, z = head.browline(t, side)
    body = thick * np.interp(t, [0, 0.12, 0.45, 0.8, 1], [0.45, 0.95, 0.9, 0.5, 0.12])
    off = (rng.random(many) - 0.5) * 2 * body
    x, z = x * k["wide"] * side, z + off
    f = settle(form, x, z)
    up = np.interp(t, [0, 0.2, 0.5, 1], [1.5, 0.75, 0.15, -0.35]) - off * 0.9 / max(thick, 0.1)
    way = unit(np.stack([np.full(many, side * 1.0), np.full(many, -0.25), up], -1) + rng.normal(size=(many, 3)) * wild)
    start = np.stack([x, f, z], -1).astype(np.float32)
    size = length * np.interp(t, [0, 0.3, 0.8, 1], [0.7, 1, 0.8, 0.55]) * rng.uniform(0.7, 1.15, many)
    return walk(form, start, lambda p, _: way, size, lambda p, t: 0.02 + 0.13 * np.sin(t * 2.6), 6)


def settle(form, x, z, low=1.0, high=14.0):
    """The front of the skin at x and z: from the front backwards until the form is met."""
    f = np.full(len(x), high, np.float32)
    for _ in range(60):
        f = f - np.clip(form(np.stack([x, f, z], -1).astype(np.float32)), -0.5, 1.5) * 0.8
    return np.maximum(f, low)


def lashes(head, side, rng, many=90, length=0.55, lower=False):
    k, e = head.k, head.eye
    w = 1.44 * k["eyewide"]
    t = np.linspace(-0.92, 0.99, many) + rng.normal(size=many) * 0.008
    up, low = head.lids(t * w, side)
    z = low if lower else up
    from head import EYE
    x, z0 = t * w, z
    f = e[1] + np.sqrt(np.maximum((EYE + 0.20) ** 2 - x * x - z0 * z0, 0.05))
    start = np.stack([(e[0] + x) * side * k["wide"], f, z0 * np.where(z0 < 0, k["long"], 1)], -1)
    size = length * np.interp(t, [-1, -0.3, 0.6, 1], [0.35, 0.8, 1.15, 1.05]) * rng.uniform(0.75, 1.1, many)
    out = []
    bend = -0.6 if lower else 1.0
    droop = 1 - k["shut"] * 1.7
    for s in np.linspace(0, 1, 6):
        out.append(start + np.stack([side * (0.42 * t) * size * s, size * (0.85 * s - 0.25 * s * s), size * bend * (droop * 0.25 * s + (0.62 * droop) * s * s)], -1))
    return np.stack(out, 1).astype(np.float32)


def flat(guides):
    """Guides themselves as hairs."""
    return guides.reshape(-1, 3), np.full(len(guides), guides.shape[1])
