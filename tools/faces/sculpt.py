"""Words for sculpting: every form is a distance (cm) that melts into the next one, as wet clay does.

A place is (x, f, z): x to the left hand of the person (right in the picture), f to the front, z up. The middle between the eyes is z = 0.
"""
import os
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from skimage.measure import marching_cubes


def ball(p, at, r):
    """An ellipsoid, or a ball when r is a number."""
    q = p - np.asarray(at, np.float32)
    if np.isscalar(r):
        return np.sqrt((q * q).sum(-1)) - r
    r = np.asarray(r, np.float32)
    a = np.sqrt(((q / r) ** 2).sum(-1))
    b = np.sqrt(((q / (r * r)) ** 2).sum(-1))
    return a * (a - 1) / np.maximum(b, 1e-6)


def rod(p, a, b, ra, rb=None):
    """A stick with round ends, thicker at one end if wanted."""
    a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
    rb = ra if rb is None else rb
    v = b - a
    t = np.clip(((p - a) @ v) / (v @ v), 0, 1)
    q = p - a - t[..., None] * v
    return np.sqrt((q * q).sum(-1)) - (ra + (rb - ra) * t)


def tube(p, points, radii):
    """A rod through many points."""
    points = np.asarray(points, np.float32)
    radii = np.broadcast_to(radii, len(points))
    d = np.full(p.shape[:-1], 1e9, np.float32)
    for n in range(len(points) - 1):
        d = np.minimum(d, rod(p, points[n], points[n + 1], radii[n], radii[n + 1]))
    return d


def block(p, at, half, round=0.1, turn=None):
    q = p - np.asarray(at, np.float32)
    if turn is not None:
        q = q @ np.asarray(turn, np.float32)
    q = np.abs(q) - (np.asarray(half, np.float32) - round)
    return np.sqrt((np.maximum(q, 0) ** 2).sum(-1)) + np.minimum(q.max(-1), 0) - round


def join(a, b, k):
    if k <= 0:
        return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * h * k / 6


def cut(a, b, k):
    return -join(-a, b, k)


def meet(a, b, k=0.0):
    return -join(-a, -b, k)


def soft(p, at, r):
    """A soft brush: 1 in the middle, 0 a little outside r."""
    q = (p - np.asarray(at, np.float32)) / np.asarray(r, np.float32)
    return np.exp(-1.6 * (q * q).sum(-1))


def stroke(p, points, r):
    """A soft brush drawn along a line."""
    d = np.maximum(tube(p, points, 0.0), 0) / r
    return np.exp(-1.6 * d * d)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def turn(axis, degrees):
    a = np.radians(degrees)
    c, s = np.cos(a), np.sin(a)
    return np.array({"x": [[1, 0, 0], [0, c, -s], [0, s, c]], "f": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis], np.float32)


def curve(points, many=6):
    """More points on a round line through the given ones."""
    p = np.asarray(points, float)
    p = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]])
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.arange(many) / many:
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array([*out, p[-2]])


_threads = ThreadPoolExecutor(int(os.environ.get("THREADS", 4)))


def ask(form, p):
    """A form at many points, on all processors."""
    parts = np.array_split(p, max(1, len(p) // 60000))
    return np.concatenate(list(_threads.map(form, parts)))


def mesh(form, low, high, fine=0.12, rough=0.96):
    """The surface of a form as points, faces and normals. Only what lies beside the surface is looked at closely, in two steps."""
    many = max(1, int(round(rough / 2 / fine)))
    half, fine = rough / 2, rough / 2 / many
    low = np.asarray(low, np.float32)
    cells = np.ceil((np.asarray(high) - low) / rough).astype(int)

    def middles(at, size):
        return low + (at.astype(np.float32) + 0.5) * size

    def corners(n):
        return np.stack(np.meshgrid(*[np.arange(n)] * 3, indexing="ij"), -1).reshape(-1, 3)
    every = np.stack(np.meshgrid(*[np.arange(c) for c in cells], indexing="ij"), -1).reshape(-1, 3)
    far = ask(form, middles(every, rough))
    grid = np.repeat(np.repeat(np.repeat(far.reshape(cells), 2 * many, 0), 2 * many, 1), 2 * many, 2).astype(np.float32)
    near = (every[np.abs(far) < rough * 1.3][:, None] * 2 + corners(2)[None]).reshape(-1, 3)
    d = ask(form, middles(near, half))
    near = near[np.abs(d) < half * 1.35]
    at = (near[:, None] * many + corners(many)[None]).reshape(-1, 3)
    grid[at[:, 0], at[:, 1], at[:, 2]] = ask(form, middles(at, fine))
    verts, faces, _, _ = marching_cubes(grid, 0)
    verts = (low + (verts + 0.5) * fine).astype(np.float32)
    return verts, faces, slope(form, verts, fine * 0.6)


def slope(form, p, e=0.05):
    g = np.stack([ask(form, p + d) - ask(form, p - d) for d in np.eye(3, dtype=np.float32) * e], -1)
    return g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-9)
