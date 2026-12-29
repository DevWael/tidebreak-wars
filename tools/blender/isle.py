#!/usr/bin/env python3
"""The walking island: one file with all of its pieces, and the picture of its deck. A program of its own, because it is far too large for a baked texture:
every corner knows its shade and what it is made of, and game/isle.gdshader paints the rest.

    /opt/blender/bin/python tools/blender/isle.py [--quick]

Measures are those of src/Rules/Isle.cs: x to its left side, y up from the flats while it kneels, z ahead, in m. The deck is at 17 m, and nothing here may
stand where IslePlan.IsWall says that one can drive. Pieces that move have their origin at the joint by which they hang, with z along them.
What belongs to what, and what breaks off when: docs/walking-island.md.
"""
import sys
from pathlib import Path

import bpy  # first: it brings mathutils with it
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image

here = Path(__file__).resolve().parent
sys.path[:0] = [str(here), str(here.parent)]
from make_models import noise  # noqa: E402
from pack_models import OUT, write_glb, write_import_settings  # noqa: E402

QUICK = "--quick" in sys.argv
WIDE, LONG, DECK = 112.0, 72.0, 17.0
PEAK = (0.0, -12.0, 42.0, 27.0)     # its middle, and half as wide and long
GAPS = [(34, 1), (-34, 1), (1, -34), (-1, -34)]
TURN = 2 * np.pi
# What a corner is made of. game/isle.gdshader has the same order.
ROCK, DECKS, CONCRETE, STEEL, RUST, WHITE, ROOF, WOOD, PINE, LEAF, ACCENT, LIT, FIRE, LENS, DARK, BRASS = range(16)
rng = np.random.default_rng(7)


def fbm(P, size, seed, steps=4):
    """From -1 to 1, rough in all sizes."""
    P, all_, high, total = np.asarray(P, float), 0, 1.0, 0
    for k in range(steps):
        all_, total = all_ + (noise(P, size / 2 ** k, seed + k) - 0.5) * 2 * high, total + high
        high *= 0.5
    return all_ / total * 1.6


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Piece:
    """Corners, faces and what they are made of."""

    def __init__(self):
        self.v, self.f, self.m, self.g, self.t, self.crease, self.count = [], [], [], [], [], [], 0

    def add(self, v, f, m, glow=0.0, tint=None, crease=35, place=None):
        """crease: edges sharper than this many degrees stay sharp."""
        v = np.asarray(v, float).reshape(-1, 3)
        if place is not None:
            v = place(v)
        for face in f:
            self.f.append([i + self.count for i in face])
        self.v.append(v)
        self.m.append(np.full(len(v), m))
        self.g.append(np.broadcast_to(glow, len(v)))
        self.t.append(np.full(len(v), rng.random() if tint is None else tint))
        self.crease.extend([crease] * len(f))
        self.count += len(v)
        return self

    def join(self, other, place=lambda v: v):
        for face in other.f:
            self.f.append([i + self.count for i in face])
        self.v += [place(v) for v in other.v]
        self.m += other.m
        self.g += other.g
        self.t += other.t
        self.crease += other.crease
        self.count += other.count
        return self

    # ---- Shapes ----

    def box(self, c, s, m, turn=0.0, taper=1.0, glow=0.0, place=None, tint=None):
        x, y, z = np.asarray(s) / 2
        t = taper if np.ndim(taper) else (taper, taper)
        v = np.array([(sx * x * (t[0] if sy > 0 else 1), sy * y, sz * z * (t[1] if sy > 0 else 1)) for sy in (-1, 1) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        co, si = np.cos(turn), np.sin(turn)
        v = np.stack([v[:, 0] * co + v[:, 2] * si, v[:, 1], -v[:, 0] * si + v[:, 2] * co], 1) + c
        return self.add(v, [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)], m, glow, tint, place=place)

    def tube(self, a, b, r, m, r2=None, n=12, glow=0.0, caps=True, place=None, tint=None):
        a, b = np.asarray(a, float), np.asarray(b, float)
        w = (b - a) / np.linalg.norm(b - a)
        s = np.cross(w, (0, 1, 0) if abs(w[1]) < 0.95 else (1, 0, 0))
        s /= np.linalg.norm(s)
        t = np.cross(w, s)
        k = np.arange(n) * TURN / n
        ring = np.cos(k)[:, None] * s + np.sin(k)[:, None] * t
        v = np.concatenate([a + ring * r, b + ring * (r if r2 is None else r2)])
        f = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        if caps:
            f += [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        return self.add(v, f, m, glow, tint, place=place)

    def lathe(self, profile, m, n=24, at=(0, 0, 0), glow=0.0, crease=35, place=None, tint=None):
        """profile: (radius, height), from below to above, seen from outside."""
        k = np.arange(n) * TURN / n
        v = np.concatenate([np.stack([r * np.sin(k), np.full(n, y), r * np.cos(k)], 1) for r, y in profile]) + at
        f = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(profile) - 1) for i in range(n)]
        return self.add(v, f, m, glow, tint, crease, place)

    def grid(self, P, m, glow=0.0, closed=False, turned=False, crease=35, tint=None):
        """P: rows of corners."""
        rows, cols = P.shape[:2]
        f = []
        for j in range(rows - 1):
            for i in range(cols if closed else cols - 1):
                q = (j * cols + i, j * cols + (i + 1) % cols, (j + 1) * cols + (i + 1) % cols, (j + 1) * cols + i)
                f.append(q[::-1] if turned else q)
        return self.add(P.reshape(-1, 3), f, m, np.reshape(glow, -1) if np.ndim(glow) else glow, tint, crease)


def moved(at, turn=0.0, size=1.0, lean=0.0):
    co, si = np.cos(turn), np.sin(turn)

    def place(v):
        v = np.asarray(v) * size
        if lean:
            v = np.stack([v[:, 0], v[:, 1] * np.cos(lean) - v[:, 2] * np.sin(lean), v[:, 1] * np.sin(lean) + v[:, 2] * np.cos(lean)], 1)
        return np.stack([v[:, 0] * co + v[:, 2] * si, v[:, 1], -v[:, 0] * si + v[:, 2] * co], 1) + at
    return place


def oval(x, z):
    return np.hypot(x / WIDE, z / LONG)


PIECES = {}


# ---- The rock around it: ten pieces between the four ramps ----

def rim_table():
    a = np.linspace(-np.pi, np.pi, 4001)
    x, z = WIDE * np.sin(a), LONG * np.cos(a)
    way = np.concatenate([[0], np.cumsum(np.hypot(np.diff(x), np.diff(z)))])
    return a, way


RIM_A, RIM_WAY = rim_table()
RIM = RIM_WAY[-1]


def way_of(x, z):
    return np.interp(np.arctan2(x / WIDE, z / LONG), RIM_A, RIM_WAY)


def gaps():
    """Where the ramps go through, along the rim."""
    hole = 11.5
    front = [way_of(s, np.sqrt(1 - (s / WIDE) ** 2) * LONG) for s in (34 - hole, 34 + hole, -34 - hole, -34 + hole)]
    side = [way_of(sx * np.sqrt(1 - (z / LONG) ** 2) * WIDE, z) for sx in (1, -1) for z in (-34 + hole, -34 - hole)]
    return front, side


(F1, F2, F3, F4), (S1, S2, S3, S4) = gaps()
MIDDLE = RIM / 2      # straight ahead


def spans():
    left, right = np.linspace(F2, S1, 4), np.linspace(S3, F3, 4)
    back = np.linspace(S2, S4 + RIM, 4)
    return [(F4, F1)] + list(zip(left, left[1:])) + list(zip(back, back[1:])) + list(zip(right, right[1:]))


OUTSIDE = [(0.93, -5.5), (0.985, -8.5), (1.02, -4), (1.045, 1.5), (1.055, 7), (1.045, 12.5), (1.02, 17.5), (0.99, 21.5), (0.962, 23.6), (0.935, 23.2), (0.915, 21.0), (0.902, 17.6), (0.901, 16.6)]
INSIDE = [(0.94, 15.5), (0.975, 11), (0.99, 5), (0.97, -2)]


def crust(k, span):
    m = Piece()
    fine = 2.6 if QUICK else 1.5
    a, b = span
    cols = max(6, int((b - a) / fine))
    s = np.linspace(a, b, cols + 1)
    line = []
    for (r0, y0), (r1, y1) in zip(OUTSIDE, OUTSIDE[1:]):
        steps = max(1, int(np.hypot((r1 - r0) * 90, y1 - y0) / fine))
        line += [(r0 + (r1 - r0) * t / steps, y0 + (y1 - y0) * t / steps) for t in range(steps)]
    line = np.array(line + [OUTSIDE[-1]])
    angle = np.interp(s % RIM, RIM_WAY, RIM_A)
    r, y = np.meshgrid(line[:, 0], angle)[0].T, None
    r = np.repeat(line[:, 0][:, None], cols + 1, 1)
    y = np.repeat(line[:, 1][:, None], cols + 1, 1)
    A = np.repeat(angle[None], len(line), 0)
    flat = np.stack([WIDE * r * np.sin(A), y, LONG * r * np.cos(A)], -1)
    # Between two pieces that will part, the seam is ragged; beside a ramp it is straight.
    ends = np.minimum(s - a, b - s)[None]
    # Its height goes up and down along the rim, lower over the eyes in front, where the hangar lets its aircraft out.
    along = np.stack([WIDE * np.sin(A), 0 * A, LONG * np.cos(A)], -1)
    hill = 3.2 * fbm(along, 46, 11, 2) + 1.4 * fbm(along, 14, 12, 2)
    front = np.where(np.cos(A) > 0, smooth(27, 17, np.abs(flat[..., 0])), 0)
    top = smooth(12, 22, y) * smooth(0.902, 0.93, r)
    y2 = y + (hill * (1 - front) - 7.2 * front) * top
    hang = smooth(0, -8, y) * (2 + 5 * np.clip(fbm(along, 17, 13, 3), -0.3, 1))
    y2 = y2 - hang * smooth(0, 11, ends)
    outward = np.stack([np.sin(A) / WIDE, 0 * A, np.cos(A) / LONG], -1)
    outward /= np.linalg.norm(outward, axis=-1, keepdims=True)
    P = np.stack([flat[..., 0], y2, flat[..., 2]], -1)
    layer = y2 * 0.30 + 1.2 * fbm(along, 60, 14, 2)
    strata = (layer % 1 - 0.5) * (layer % 1 < 0.86)
    face = smooth(0.94, 0.99, r) * smooth(-9, -3, y)
    big = fbm(P * [1, 0.35, 1], 21, 15, 3)
    push = face * (4.2 * big + 1.9 * strata + 1.3 * fbm(P * [1, 1.6, 1], 6.5, 16, 3)) + (1 - face) * 0.5 * fbm(P, 7, 17, 2)
    push = np.where(r < 0.935, np.clip(push, -0.1, 1), push)     # nothing hangs over where one drives
    P = P + outward * push[..., None]
    P[..., 1] += 0.7 * fbm(P, 4.5, 18, 2) * smooth(0.91, 0.95, r)
    glow = 0.0
    m.grid(P, ROCK, glow, crease=38, tint=0.5)
    # The inner side, which one sees when it falls, and both ends.
    I = np.stack([np.stack([WIDE * q * np.sin(angle), np.full_like(angle, h), LONG * q * np.cos(angle)], -1) for q, h in INSIDE])
    I[1:3] += 1.2 * fbm(I[1:3], 9, 19, 2)[..., None] * outward[0][None]
    m.grid(np.concatenate([P[-1:], I, P[:1]]), ROCK, crease=30, tint=0.4)
    for end, back in ((0, False), (-1, True)):
        ring = np.concatenate([P[:, end], I[:, end]])
        middle = ring.mean(0)
        inner = middle + (ring - middle) * 0.5
        inner += 0.8 * fbm(inner, 5, 20, 2)[:, None]
        m.grid(np.stack([ring, inner, np.repeat(middle[None], len(ring), 0)]), ROCK, closed=True, turned=not back, crease=30, tint=0.4)
    return m


# ---- The peak: three wedges around the heart ----

HILL = [(1.0, 15.5), (0.985, 20), (0.95, 25), (0.90, 27.6), (0.74, 28.6), (0.70, 33), (0.655, 36.6), (0.50, 37.8), (0.47, 43), (0.43, 47), (0.30, 48.4), (0.255, 53), (0.17, 57), (0.06, 58.4), (0.0, 58.6)]
WEDGES = [(-0.62 * np.pi, 0.03 * np.pi), (0.03 * np.pi, 0.66 * np.pi), (0.66 * np.pi, 1.38 * np.pi)]    # right, left, behind
HEART = np.array([0.0, 31.0, -12.0])
HOLLOW = 13.5


def hill_line(fine):
    line = []
    for (r0, y0), (r1, y1) in zip(HILL, HILL[1:]):
        steps = max(1, int(np.hypot((r1 - r0) * 34, y1 - y0) / fine))
        line += [(r0 + (r1 - r0) * t / steps, y0 + (y1 - y0) * t / steps) for t in range(steps)]
    return np.array(line + [HILL[-1]])


def hill_at(r, y, a):
    """A place on the peak: the same for two wedges that touch."""
    x, z = PEAK[2] * r * np.sin(a), PEAK[3] * r * np.cos(a)
    flat = np.stack([x, y, z], -1)
    out = np.stack([np.sin(a), 0 * a, np.cos(a)], -1)
    side = np.stack([PEAK[2] * np.sin(a), 0 * a, PEAK[3] * np.cos(a)], -1)
    layer = y * 0.27 + 1.1 * fbm(side, 40, 24, 2)
    strata = (layer % 1 - 0.5) * (layer % 1 < 0.88)
    push = smooth(0, 0.3, r) * (4.4 * fbm(flat * [1, 0.4, 1], 15, 25, 3) + 1.5 * strata + 0.9 * fbm(flat, 5, 26, 3))
    push = np.where(r > 0.9, np.minimum(push, 0.6), push)
    P = flat + out * push[..., None]
    P[..., 1] += (4.2 * fbm(side * [1, 0, 1] + [0, 40, 0], 34, 27, 2) * smooth(0.12, 0.4, r) + 1.5 * fbm(flat, 17, 23, 2) + 0.4 * fbm(flat, 5, 28, 2)) * smooth(1.0, 0.80, r)
    return P + [PEAK[0], 0, PEAK[1]]


def seam(y, which):
    """The line along which two wedges part, ragged."""
    return 0.10 * fbm(np.stack([y * 1.0, 0 * y + 31 * which, 0 * y], -1), 9, 29, 3)


def wedge(k):
    m = Piece()
    fine = 2.4 if QUICK else 1.35
    line = hill_line(fine)
    a0, a1 = WEDGES[k]
    cols = int((a1 - a0) * 34 / fine)
    t = np.linspace(0, 1, cols + 1)
    r = np.repeat(line[:, 0][:, None], cols + 1, 1)
    y = np.repeat(line[:, 1][:, None], cols + 1, 1)
    left, right = a0 + seam(line[:, 1], k), a1 + seam(line[:, 1], (k + 1) % 3)
    a = left[:, None] * (1 - t) + right[:, None] * t
    P = hill_at(r, y, a)
    # Light comes out of the cracks, and more of it the nearer the heart is behind them.
    ends = np.minimum(t, 1 - t)[None] * (a1 - a0) * np.maximum(r, 0.05) * 34
    crack = smooth(1.5, 0.2, ends) * smooth(0.99, 0.93, r)
    P -= (crack * 0.9)[..., None] * np.stack([np.sin(a), 0 * a, np.cos(a)], -1)
    m.grid(P, ROCK, crack, crease=38, tint=0.5)
    # The two walls inside, with the hollow of the heart.
    for edge, back in ((0, False), (-1, True)):
        rows = 12
        E = P[:, edge]
        q = np.linspace(0, 1, rows)[:, None, None]
        axis = np.stack([0 * E[:, 0] + PEAK[0], E[:, 1], 0 * E[:, 0] + PEAK[1]], -1)
        W = E[None] * (1 - q) + axis[None] * q
        away = W - HEART
        far = np.linalg.norm(away, axis=-1, keepdims=True)
        middle = (a0 + a1) / 2
        inward = np.array([np.sin(middle), 0, np.cos(middle)])
        W = W + inward * np.clip(HOLLOW - far, 0, None) * 1.1
        W[1:] += 0.9 * fbm(W[1:], 6, 33 + k, 3)[..., None] * inward
        hot = smooth(HOLLOW + 7, HOLLOW - 4, far[..., 0]) * 0.8
        m.grid(W, ROCK, hot, turned=back, crease=30, tint=0.3)
    return m


# ---- What people built ----

def house(m, at, turn, size=1.0, wide=8.0, deep=6.0, high=5.2, roof=ROOF):
    p = moved(at, turn, size)
    m.box((0, high / 2 - 1.5, 0), (wide, high + 3, deep), WHITE, place=p)
    w, d, e = wide / 2 + 0.5, deep / 2 + 0.55, high
    t = rng.random()
    m.add([(-w, e - 0.35, -d), (w, e - 0.35, -d), (w, e - 0.35, d), (-w, e - 0.35, d), (-w, e + 2.9, 0), (w, e + 2.9, 0)], [(3, 2, 5, 4), (1, 0, 4, 5), (2, 1, 5), (0, 3, 4), (0, 1, 2, 3)], roof, tint=t, place=p)
    m.box((wide * 0.25, e + 2.4, -0.8), (0.9, 2.6, 0.9), CONCRETE, place=p)
    for floor in range(1 if high < 4.5 else 2):
        for x in (-0.33, 0.0, 0.33):
            if floor == 0 and x == 0:
                m.box((0, 1.0, deep / 2 + 0.05), (1.1, 2.1, 0.12), WOOD, place=p)
                continue
            m.box((x * wide, 1.4 + 2.5 * floor, deep / 2 + 0.03), (1.0, 1.2, 0.1), LIT, glow=1 if rng.random() < 0.7 else 0.05, place=p)
            m.box((x * wide, 0.68 + 2.5 * floor, deep / 2 + 0.12), (1.3, 0.12, 0.25), WHITE, place=p)
        for sx in (-1, 1):
            m.box((sx * (wide / 2 + 0.03), 1.4 + 2.5 * floor, 0.6), (0.1, 1.2, 1.0), LIT, glow=1 if rng.random() < 0.5 else 0.05, place=p)


def pine(m, at, high):
    n, t, a = 7, rng.random(), rng.random() * TURN
    m.tube((at[0], at[1] - 0.6, at[2]), (at[0], at[1] + high * 0.3, at[2]), high * 0.03, WOOD, n=5, caps=False)
    lean = (rng.random(2) - 0.5) * high * 0.05
    for k in range(4):
        low, up, r = high * (0.12 + 0.20 * k), high * (0.46 + 0.18 * k), high * (0.235 - 0.045 * k)
        q = a + k + np.arange(n) * TURN / n
        w = r * (0.82 + 0.36 * rng.random(n))
        ring = np.stack([at[0] + np.sin(q) * w, at[1] + low - 0.05 * high * rng.random(n), at[2] + np.cos(q) * w], 1)
        tip = np.array([[at[0] + lean[0] * k, at[1] + up, at[2] + lean[1] * k]])
        inner = np.array([[at[0], at[1] + low + 0.07 * high, at[2]]])
        m.add(np.concatenate([ring, tip, inner]), [(i, (i + 1) % n, n) for i in range(n)] + [((i + 1) % n, i, n + 1) for i in range(n)], PINE, tint=t, crease=80)


BALL = None


def ball(fine=2):
    global BALL
    if BALL is None or fine != 2:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=fine, radius=1)
        o = bpy.context.object
        BALL = (np.array([v.co[:] for v in o.data.vertices])[:, [0, 2, 1]] * [1, 1, -1], [tuple(p.vertices) for p in o.data.polygons])
        bpy.data.objects.remove(o)
        if fine != 2:
            shape, BALL = BALL, None
            return shape
    return BALL


def broad(m, at, high):
    v, f = ball()
    t = rng.random()
    m.tube((at[0], at[1] - 0.6, at[2]), (at[0], at[1] + high * 0.5, at[2]), high * 0.04, WOOD, n=5, caps=False)
    for k in range(2):
        r = high * (0.30 - 0.08 * k)
        c = np.array(at) + [(rng.random() - 0.5) * high * 0.25, high * (0.55 + 0.2 * k), (rng.random() - 0.5) * high * 0.25]
        m.add(c + v * r * [1, 0.85, 1] * (1 + 0.22 * fbm(v * 3 + at, 1.6, 41, 2))[:, None], f, LEAF, tint=t, crease=80)


def rail(m, points, high=1.1, m_=STEEL):
    points = np.asarray(points, float)
    for a, b in zip(points, points[1:]):
        for h in (high, high * 0.5):
            m.tube(a + [0, h, 0], b + [0, h, 0], 0.06, m_, n=4, caps=False)
        steps = max(1, int(np.linalg.norm(b - a) / 2.4))
        for k in range(steps):
            q = a + (b - a) * k / steps
            m.tube(q, q + [0, high, 0], 0.05, m_, n=4, caps=False)


class Ground:
    """What stands on a piece finds its height with this."""

    def __init__(self, *pieces):
        v, f, n = [], [], 0
        for p in pieces:
            v += [w for w in p.v]
            f += [[i + n for i in face] for face in p.f]
            n += p.count
        self.tree = BVHTree.FromPolygons([Vector(q) for q in np.concatenate(v)], f)

    def at(self, x, z, top=140.0):
        hit, normal, *_ = self.tree.ray_cast(Vector((x, top, z)), Vector((0, -1, 0)))
        return (hit.y, abs(normal.y)) if hit else (None, 0)


# ---- The fortress inside: what is left when the rock is gone ----

CORE = [(0.70, -3.5), (0.93, -2.2), (0.965, 1.0), (0.965, 6.6), (0.995, 6.9), (0.995, 8.0), (0.945, 8.2), (0.945, 13.0), (0.972, 13.3), (0.972, 14.2), (0.925, 14.4), (0.925, 20.2), (0.903, 20.2), (0.903, 16.9)]


def in_gap(x, z, wide=9.2):
    return (z > 55) & (np.abs(np.abs(x) - 34) < wide) | (np.abs(x) > 86) & (np.abs(z + 34) < wide)


def core():
    m = Piece()
    n = 240 if QUICK else 480
    way = np.arange(n) * RIM / n
    a = np.interp(way, RIM_WAY, RIM_A)
    rows = []
    for r, y in CORE:
        x, z = WIDE * r * np.sin(a), LONG * r * np.cos(a)
        rows.append(np.stack([x, np.where(in_gap(x, z), np.minimum(y, 9.0), y), z], -1))
    m.grid(np.array(rows), CONCRETE, closed=True, crease=25, tint=0.5)
    # The deck: a fine net, lower where a ramp comes in.
    step = 2.0
    xs, zs = np.arange(-104, 104.1, step), np.arange(-68, 68.1, step)
    deck, walls, side = [], [], []
    here_ = lambda x, z: 9.0 if (z > 60 and abs(abs(x) - 34) < 9 or abs(x) > 92 and abs(z + 34) < 9) else DECK
    for x in xs:
        for z in zs:
            if oval(x + 1, z + 1) > 0.925:
                continue
            y = here_(x + 1, z + 1)
            q = np.array([(x, y, z), (x, y, z + step), (x + step, y, z + step), (x + step, y, z)])
            r = oval(q[:, 0], q[:, 2])
            q[:, [0, 2]] *= (np.minimum(1, 0.904 / np.maximum(r, 1e-6)))[:, None]
            deck.append(q)
            for (dx, dz), (i, j) in zip(((-step, 0), (0, step), (step, 0), (0, -step)), ((0, 1), (1, 2), (2, 3), (3, 0))):
                if here_(x + 1 + dx, z + 1 + dz) < y and oval(x + 1 + dx, z + 1 + dz) < 0.93:
                    side.append(np.array([q[i], q[i] * [1, 0, 1] + [0, 9, 0], q[j] * [1, 0, 1] + [0, 9, 0], q[j]]))
    deck = np.array(deck)
    m.add(deck.reshape(-1, 3), [tuple(range(4 * k, 4 * k + 4)) for k in range(len(deck))], DECKS, tint=0.5)
    side = np.array(side)
    m.add(side.reshape(-1, 3), [tuple(range(4 * k, 4 * k + 4)) for k in range(len(side))], STEEL, tint=0.5)
    # Frames of the four gates, with light in them.
    for x, z, t in ((34, 63, 0), (-34, 63, 0), (95, -34, np.pi / 2), (-95, -34, -np.pi / 2)):
        p = moved((x, 0, z), t)
        for sx in (-1, 1):
            m.box((sx * 10.2, 13, 1), (2.4, 11.5, 5), CONCRETE, place=p)
            m.box((sx * 10.2, 19.4, 1), (3.0, 1.4, 5.6), STEEL, place=p)
            m.box((sx * 8.93, 15.6, 1), (0.2, 1.0, 3.6), LIT, glow=1, place=p)
            m.box((sx * 10.2, 20.6, 1), (0.9, 1.2, 0.9), LIT, glow=1, place=p)
        m.box((0, 5.5, 3.4), (18, 6.5, 1), DARK, place=p)
    # Windows in rows, ribs between them, pipes and lamps.
    for r, y, every, h in ((0.966, 3.4, 5.2, 1.5), (0.946, 10.6, 4.0, 1.4), (0.926, 17.4, 6.4, 1.1)):
        count = int(RIM / every)
        for k in range(count):
            q = np.interp((k + 0.5) * RIM / count, RIM_WAY, RIM_A)
            x, z = WIDE * r * np.sin(q), LONG * r * np.cos(q)
            if in_gap(x, z, 12.5) and y > 6:
                continue
            t = np.arctan2(np.sin(q) / WIDE, np.cos(q) / LONG)
            p = moved((x, y, z), t)
            if k % 4 == 3:
                m.box((0, -0.3, 0.5), (1.3, 5.4 if y < 14 else 4.6, 1.7), CONCRETE, taper=(1, 0.5), place=p)
                continue
            m.box((0, 0, 0.02), (every * 0.62, h + 0.5, 0.3), STEEL, place=p)
            m.box((0, 0, 0.10), (every * 0.54, h, 0.3), LIT, glow=1 if rng.random() < 0.86 else 0.05, place=p)
            if every < 5:
                m.box((0, 0, 0.2), (0.16, h, 0.26), STEEL, place=p)
    for r, y, w in ((0.985, 7.9, 0.45), (0.962, 14.2, 0.35), (0.975, -0.4, 0.7)):
        k = np.linspace(0, RIM, 200)
        q = np.interp(k, RIM_WAY, RIM_A)
        c = np.stack([WIDE * r * np.sin(q), np.full_like(q, y + w), LONG * r * np.cos(q)], -1)
        for i in range(len(c) - 1):
            if not in_gap(*c[i, [0, 2]], 13) or y < 5:
                m.tube(c[i], c[i + 1], w, RUST, n=6, caps=False)
    # The machine below: ribs, a ring of fire in the middle, tanks and chains.
    m.lathe([(0.1, -7.5), (13, -7.5), (15, -5.5)], FIRE, 40, glow=0.9)
    m.lathe([(15, -5.4), (17, -8.4), (21, -8.0), (24, -4.5), (40, -3.2), (60, -3.0)], STEEL, 48, place=lambda v: v * [1.25, 1, 1])
    for k in range(20):
        q = k * TURN / 20 + 0.1
        e = np.array([WIDE * 0.9 * np.sin(q), -1.5, LONG * 0.9 * np.cos(q)])
        m.tube((26 * np.sin(q), -6, 21 * np.cos(q)), e, 1.5, RUST if k % 2 else STEEL, 1.0, 8)
        if k % 2:
            c = e * [0.72, 1, 0.72]
            m.tube(c + [0, -3.5, 0], c + [0, 0, 0], 4.2, STEEL, 4.6, 14)
            m.tube(c + [0, -4.6, 0], c + [0, -3.5, 0], 2.6, FIRE, 3.0, 12, glow=0.7)
    for k in range(16):
        q, r = rng.random() * TURN, 0.35 + 0.5 * rng.random()
        c = np.array([WIDE * r * np.sin(q), -3, LONG * r * np.cos(q)])
        m.tube(c, c - [0, 3 + 7 * rng.random(), 0], 0.28, RUST, n=5)
    # Lamps along the edge of the deck, benches, crates.
    for k in range(40):
        q = np.interp((k + 0.5) * RIM / 40, RIM_WAY, RIM_A)
        x, z = WIDE * 0.885 * np.sin(q), LONG * 0.885 * np.cos(q)
        if in_gap(x, z, 13):
            continue
        m.tube((x, 17, z), (x, 21.6, z), 0.09, STEEL, n=5)
        m.box((x * 0.99, 21.6, z * 0.99), (0.7, 0.22, 0.7), LIT, glow=1)
    return m


# ---- What stands on the deck ----

def hangar():
    """A vault with an open gate and a sill that reaches out over the eyes."""
    m = Piece()
    n = 16
    q = np.linspace(0, np.pi, n + 1)
    arch = np.stack([-17.5 * np.cos(q), 2.5 + 10.5 * np.sin(q) ** 0.8], 1)
    arch = np.concatenate([[(-17.5, -0.5)], arch, [(17.5, -0.5)]])
    out = np.stack([np.stack([arch[:, 0], arch[:, 1], np.full(len(arch), z)], -1) for z in (-8.5, 8.6)])
    m.grid(out, CONCRETE, crease=30, turned=True)
    inn = out * [0.92, 0.93, 1]
    m.grid(inn + [0, 0, 0.02], DARK, crease=30)
    m.grid(np.stack([out[1], inn[1]]), CONCRETE, turned=True)
    back = np.concatenate([out[0], [(0, 0, -8.5)]])
    m.add(back, [(i, len(back) - 1, i + 1) for i in range(len(back) - 2)], CONCRETE)
    m.box((0, 5.5, -7.6), (29, 11, 0.4), LIT, glow=0.75)
    for k in range(5):
        x = -14 + 7 * k
        m.box((x, 5, -7.2), (0.5, 11, 0.5), STEEL)
        m.box((x, 12.2, 0), (0.5, 0.5, 15), STEEL)
    for k in range(4):
        m.box((-10.5 + 7 * k, 11.6, 3), (3.4, 0.2, 0.7), LIT, glow=1)
    for k in range(6):            # ribs outside
        z = -7.5 + 3.1 * k
        rib = np.stack([arch[:, 0] * 1.02, arch[:, 1] * 1.025, np.full(len(arch), z)], -1)
        m.grid(np.stack([rib, rib + [0, 0, 0.7]]), STEEL, crease=30, turned=True)
        m.grid(np.stack([rib, rib * [0.97, 0.97, 1]]), STEEL, crease=30)
        m.grid(np.stack([rib + [0, 0, 0.7], (rib * [0.97, 0.97, 1]) + [0, 0, 0.7]]), STEEL, crease=30, turned=True)
    m.box((0, 13.6, -2), (7, 1.8, 9), ACCENT)          # the light above, and vents
    for x in (-3.8, 3.8):
        m.tube((x * 2.2, 11.5, -4), (x * 2.2, 14.6, -4), 1.3, STEEL, 1.1, 12)
    # The sill.
    m.box((0, -1.0, 19), (30, 1.6, 23), STEEL, taper=(1, 1))
    m.box((0, -0.12, 19), (29, 0.2, 22.4), DECKS)
    for x in (-14.4, 14.4):
        m.box((x, 0.1, 19), (0.8, 0.5, 22.6), ACCENT)
        for k in range(8):
            m.box((x, 0.5, 9.4 + 2.8 * k), (0.4, 0.4, 0.4), LIT, glow=1)
    for x in (-10, 0, 10):
        m.tube((x, -1.8, 27), (x, -10, 14), 0.8, RUST, n=8)
    m.box((0, -1.0, 30.7), (30, 1.7, 0.5), ACCENT)
    return m


def yard():
    """A hall with a saw roof, a half finished tank before it, and the foot of a crane."""
    m = Piece()
    m.box((0, 4, -2), (12.5, 9, 8.5), CONCRETE)
    for k in range(4):
        x = -4.7 + 3.12 * k
        m.add([(x - 1.56, 8.5, -6.3), (x + 1.56, 8.5, -6.3), (x + 1.56, 8.5, 2.3), (x - 1.56, 8.5, 2.3), (x - 1.56, 11.4, -6.3), (x - 1.56, 11.4, 2.3)], [(4, 5, 2, 1), (5, 3, 2), (4, 1, 0), (0, 3, 5, 4)], ROOF, tint=0.2)
        m.box((x - 1.62, 9.9, -2), (0.1, 1.8, 7.8), LIT, glow=0.8)
    m.box((0, 3.4, 2.4), (8.4, 6.6, 0.3), LIT, glow=0.7)
    for x in (-4.4, -1.5, 1.5, 4.4):
        m.box((x, 3.6, 2.6), (0.5, 7, 0.5), STEEL)
    m.box((0, 7.2, 2.7), (10, 0.9, 0.8), ACCENT)
    m.box((0, 0.7, 4.6), (4, 1.2, 3), RUST)
    m.tube((-5.4, 6, -6.6), (-5.4, 16, -6.6), 0.9, STEEL, 0.7, 12)
    m.tube((-3.2, 6, -6.8), (-3.2, 14, -6.8), 0.7, STEEL, 0.6, 12)
    m.tube((5.2, -0.3, 4.2), (5.2, 1.4, 4.2), 1.6, CONCRETE, n=12)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube((5.2 + 0.8 * sx, 1, 4.2 + 0.8 * sz), (5.2 + 0.7 * sx, 17, 4.2 + 0.7 * sz), 0.16, ACCENT, n=5)
    for k in range(8):
        for sx in (-1, 1):
            m.tube((5.2 - 0.8 * sx, 1 + 2 * k, 4.2 + 0.8 * sx), (5.2 + 0.8 * sx, 3 + 2 * k, 4.2 + 0.8 * sx), 0.09, ACCENT, n=4)
            m.tube((5.2 + 0.8 * sx, 1 + 2 * k, 4.2 - 0.8 * sx), (5.2 + 0.8 * sx, 3 + 2 * k, 4.2 + 0.8 * sx), 0.09, ACCENT, n=4)
    return m


def crane():
    """What turns on top of its mast. Origin at the pivot, the arm along +z."""
    m = Piece()
    m.box((0, 0.8, 0), (2.4, 2.2, 2.6), ACCENT)
    m.box((1.1, 0.7, 1.4), (1.4, 1.6, 1.5), LIT, glow=0.5)
    for x, y in ((-0.7, 0.4), (0.7, 0.4), (0, 1.9)):
        m.tube((x, y, -8), (x * 0.6, y, 24), 0.14, ACCENT, n=5)
    for k in range(20):
        z = -7.5 + 1.55 * k
        for a, b in (((-0.7, 0.4), (0, 1.9)), ((0, 1.9), (0.7, 0.4)), ((0.7, 0.4), (-0.7, 0.4))):
            m.tube((*a, z), (*b, z + 0.8), 0.07, ACCENT, n=4)
    m.box((0, 0, -7.2), (2.4, 2.2, 2.4), CONCRETE)
    m.tube((0, 0.4, 17), (0, -9, 17), 0.06, DARK, n=4)
    m.box((0, -9.8, 17), (3.6, 1.4, 2.2), RUST)
    m.tube((0, 1.9, 0), (0, 4.6, 0), 0.2, ACCENT, n=5)
    m.tube((0, 4.6, 0), (0, 1.9, 21), 0.06, DARK, n=4)
    m.tube((0, 4.6, 0), (0, 1.6, -7), 0.06, DARK, n=4)
    m.box((0, 5.0, 0), (0.5, 0.6, 0.5), FIRE, glow=1)
    return m


def shield():
    """Four ribs that hold a ball of light."""
    m = Piece()
    m.lathe([(6.8, -0.5), (6.8, 1.4), (6.0, 2.0), (3.6, 2.2), (3.2, 4.0), (2.2, 4.4), (0.1, 4.4)], CONCRETE, 28)
    m.lathe([(6.95, 0.5), (6.95, 1.1)], ACCENT, 28)
    for k in range(4):
        q = k * TURN / 4 + TURN / 8
        s, c = np.sin(q), np.cos(q)
        points = [(5.4, 1.6), (6.3, 6.0), (5.8, 10.5), (3.6, 14.2)]
        for (r0, y0), (r1, y1) in zip(points, points[1:]):
            m.tube((r0 * s, y0, r0 * c), (r1 * s, y1, r1 * c), 0.75 if y0 < 5 else 0.6, WHITE, 0.6 if y0 < 5 else 0.45, 8)
        m.tube((3.6 * s, 14.2, 3.6 * c), (2.7 * s, 13.2, 2.7 * c), 0.6, BRASS, 0.2, 8)
        m.box((6.35 * s, 6, 6.35 * c), (1.6, 1.2, 1.6), ACCENT, turn=q)
    return m


def ballpiece():
    """The ball of the shield, and a ring around it. It turns."""
    m = Piece()
    v, f = ball(4)
    m.add(v * 2.9, f, LENS, 1.0, crease=80)
    n = 32
    q = np.arange(n) * TURN / n
    for i in range(n):
        a, b = q[i], q[(i + 1) % n]
        m.tube((4.0 * np.sin(a), 0, 4.0 * np.cos(a)), (4.0 * np.sin(b), 0, 4.0 * np.cos(b)), 0.28, BRASS, n=6, caps=False)
    return m


def gun_base():
    m = Piece()
    m.lathe([(6.9, -0.6), (6.9, 1.5), (6.4, 2.0), (5.2, 2.1), (5.0, 2.7), (0.1, 2.7)], CONCRETE, 30)
    m.lathe([(7.0, 0.6), (7.0, 1.2)], ACCENT, 30)
    for k in range(10):
        q = k * TURN / 10
        m.box((6.0 * np.sin(q), 2.3, 6.0 * np.cos(q)), (0.6, 0.7, 0.6), STEEL, turn=q)
    for q, w, h, d, what in ((2.5, 1.8, 1.2, 1.1, WOOD), (2.75, 1.6, 0.9, 1.1, WOOD), (3.0, 1.1, 1.5, 1.1, RUST), (3.9, 2.4, 1.0, 1.0, WOOD), (-2.4, 1.2, 1.8, 1.2, STEEL)):
        m.box((7.9 * np.sin(q), h / 2, 7.9 * np.cos(q)), (w, h, d), what, turn=q + 0.2)
    for k in range(5):
        m.tube((8.0 * np.sin(3.3 + 0.12 * k), 0, 8.0 * np.cos(3.3 + 0.12 * k)), (8.0 * np.sin(3.3 + 0.12 * k), 1.1, 8.0 * np.cos(3.3 + 0.12 * k)), 0.36, RUST if k % 2 else ACCENT, n=8)
    return m


def gun_top():
    """Three long barrels in a hood. Origin on the ring, looks along +z."""
    m = Piece()
    m.lathe([(4.9, 0), (4.9, 0.7), (4.4, 0.9)], STEEL, 24)
    side = [(-5.2, 0.8), (4.3, 0.8), (5.0, 2.2), (2.6, 5.4), (-3.6, 5.8), (-5.8, 3.6)]
    v = np.array([(sx * (4.6 if y < 3 else 3.6), y, z) for sx in (-1, 1) for z, y in side])
    n = len(side)
    m.add(v, [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)] + [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))], STEEL, tint=0.5)
    m.box((0, 5.75, -1), (3.4, 0.5, 4.4), ACCENT)
    m.box((0, 3.1, -5.9), (6.4, 2.6, 1.4), STEEL)
    for sx in (-1, 1):
        m.box((sx * 4.35, 3.2, -0.6), (0.35, 1.5, 5.4), ACCENT, turn=0)
        m.tube((sx * 4.4, 5.2, 0.2), (sx * 5.7, 5.2, 0.2), 0.5, STEEL, n=8)
        m.box((sx * 5.6, 5.2, 0.75), (0.8, 0.7, 0.3), LENS, glow=0.7)
    m.tube((2.2, 5.8, -3), (2.2, 6.7, -3), 0.7, STEEL, n=10)
    m.tube((-2.4, 5.7, -3.2), (-2.4, 11, -3.2), 0.07, DARK, n=4)
    for x in (-2.3, 0, 2.3):
        up = np.array([0, 0.16, 1.0])
        a = np.array([x, 2.9, 3.6])
        m.tube(a, a + up * 4.5, 1.0, STEEL, 0.85, 12)
        m.tube(a + up * 4.5, a + up * 16.5, 0.62, STEEL, 0.5, 12)
        m.tube(a + up * 11, a + up * 12.4, 0.72, ACCENT, 0.72, 12)
        m.tube(a + up * 16.3, a + up * 18, 0.74, DARK, 0.74, 12)
    return m


def heart():
    """A ball of fire. Origin in its middle."""
    m = Piece()
    v, f = ball(4)
    m.add(v / np.linalg.norm(v, axis=1, keepdims=True) * 9.2 * (1 + 0.04 * fbm(v * 9, 3, 51, 2))[:, None], f, FIRE, 1.0, crease=80)
    return m


def cage():
    """The iron around it, which turns."""
    m = Piece()
    n = 28
    for tilt in range(3):
        for i in range(n):
            q = np.array([i, i + 1]) * TURN / n
            ring = np.stack([10.8 * np.cos(q), 0 * q, 10.8 * np.sin(q)], -1)
            b = tilt * np.pi / 3
            ring = np.stack([ring[:, 0] * np.cos(b), ring[:, 0] * np.sin(b), ring[:, 2]], -1)
            m.tube(ring[0], ring[1], 0.75, STEEL, n=6, caps=False)
    for sy in (-1, 1):
        m.tube((0, 0, sy * 9.6), (0, 0, sy * 13.4), 2.6, STEEL, 1.6, 14)
        m.tube((0, 0, sy * 11), (0, 0, sy * 11.8), 2.8, BRASS, 2.8, 14)
    return m


def cradle():
    """What the heart hangs in, when the peak has opened: a pit with teeth."""
    m = Piece()
    m.lathe([(19, 0), (19, 2.2), (17, 3.0), (13.5, 1.8), (6, 0.8), (0.1, 0.8)], STEEL, 40)
    m.lathe([(12, 1.75), (7, 1.0)], FIRE, 40, glow=0.8)
    for k in range(8):
        q = k * TURN / 8
        s, c = np.sin(q), np.cos(q)
        for (r0, y0), (r1, y1) in zip([(17.5, 1), (17, 9), (14.5, 14)], [(17, 9), (14.5, 14), (11.8, 15.5)]):
            m.tube((r0 * s, y0, r0 * c), (r1 * s, y1, r1 * c), 1.3, RUST, 1.0, 8)
        m.tube((12.3 * s, 15.4, 12.3 * c), (10.8 * s, 15.2, 10.8 * c), 0.8, BRASS, 0.3, 8)
    return m


def lighthouse(m, at):
    p = moved(at)
    bands = [(3.6, 0), (3.35, 4), (3.1, 8), (2.85, 12), (2.6, 16), (2.4, 20)]
    m.lathe([(5, -3), (5, 0.6), (4.4, 1.0), (3.6, 1.0)], CONCRETE, 24, place=p)
    for k, (a, b) in enumerate(zip(bands, bands[1:])):
        m.lathe([a, b], ROOF if k % 2 else WHITE, 24, place=p, tint=0.1)
        for q in (0.4, 2.6, 4.7):
            r = (a[0] + b[0]) / 2
            m.box((r * np.sin(q + k), a[1] + 2, r * np.cos(q + k)), (0.7, 1.2, 0.5), LIT, turn=q + k, glow=1, place=p)
    m.lathe([(2.4, 19.7), (3.9, 20.2), (3.9, 20.6), (0.1, 20.6)], STEEL, 24, place=p)
    k = np.linspace(0, TURN, 17)
    rail(m, p(np.stack([3.7 * np.sin(k), 0 * k + 20.6, 3.7 * np.cos(k)], -1)))
    m.lathe([(1.9, 20.6), (1.9, 23.6)], LENS, 12, glow=1, place=p)
    for q in range(8):
        s, c = np.sin(q * TURN / 8), np.cos(q * TURN / 8)
        m.tube((2.0 * s, 20.6, 2.0 * c), (2.0 * s, 23.8, 2.0 * c), 0.1, DARK, n=4, place=p)
    m.lathe([(2.6, 23.6), (2.3, 24.6), (0.9, 26.2), (0.05, 26.6)], ROOF, 16, place=p, tint=0.1)
    m.tube((0, 26.5, 0), (0, 29, 0), 0.09, STEEL, n=4, place=p)


def eye():
    """A searchlight behind the rock. Origin in its middle, looks along +z."""
    m = Piece()
    back = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1)
    m.lathe([(0.1, -4.2), (3.2, -4.0), (4.6, -1.5), (4.9, 1.6), (5.3, 1.8), (5.3, 2.6), (4.5, 2.6)], STEEL, 28, place=back)
    m.lathe([(4.5, 2.2), (3.0, 2.9), (0.1, 3.2)], LENS, 28, glow=1, place=back, crease=60)
    for k in range(-2, 3):
        m.box((k * 1.7, 0, 3.1), (0.18, 2 * np.sqrt(max(0.1, 20 - (k * 1.7) ** 2)), 0.2), DARK)
    return m


def lid():
    """The iron lid before an eye: it slides up into the rock."""
    m = Piece()
    back = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1)
    m.lathe([(6.0, 0), (6.0, 0.7), (5.2, 1.3), (0.1, 1.9)], STEEL, 20, place=back)
    for k in range(-2, 3):
        m.box((0, k * 2.0, 1.75 - abs(k) * 0.15), (2 * np.sqrt(27 - (k * 2) ** 2), 0.35, 0.5), RUST)
    return m


# ---- Legs ----

THIGH, SHIN, FOOT = 50.0, 68.0, 6.0


def girder(m, z0, z1, w0, w1, h0, h1, mat=STEEL):
    """A beam of plates between two bands, thicker at one end."""
    n = 6
    for k in range(n):
        a, b = k / n, (k + 0.93) / n
        q = [(z0 + (z1 - z0) * t, w0 + (w1 - w0) * t, h0 + (h1 - h0) * t) for t in (a, b)]
        v = np.array([(sx * w * (1 if abs(sy) < 1 else 0.62), sy * h, z) for z, w, h in q for sx, sy in ((-1, -0.45), (-1, 0.45), (-1, 1), (1, 1), (1, 0.45), (1, -0.45), (1, -1), (-1, -1))])
        v[:, 1] *= 1
        m.add(v, [(i, i + 8, (i + 1) % 8 + 8, (i + 1) % 8) for i in range(8)] + [tuple(range(8)), tuple(range(15, 7, -1))], mat, tint=0.4 + 0.2 * rng.random())
    m.tube((0, 0, z0), (0, 0, z1), min(w0, h0) * 0.6, DARK, min(w1, h1) * 0.6, 12)


def drum(m, z, r, wide, glow=True):
    m.tube((-wide, 0, z), (wide, 0, z), r, STEEL, n=28)
    for sx in (-1, 1):
        m.tube((sx * wide, 0, z), (sx * (wide + 0.9), 0, z), r * 0.8, RUST, r * 0.7, 28)
        m.tube((sx * (wide + 0.8), 0, z), (sx * (wide + 1.5), 0, z), r * 0.42, BRASS, r * 0.36, 16)
        if glow:
            m.tube((sx * (wide - 0.7), 0, z), (sx * (wide - 1.3), 0, z), r * 1.02, FIRE, n=28, glow=0.55, caps=False)
        for k in range(12):
            q = k * TURN / 12
            c = np.array([sx * (wide + 0.9), 0.62 * r * np.sin(q), z + 0.62 * r * np.cos(q)])
            m.tube(c, c + [sx * 0.4, 0, 0], 0.35, STEEL, n=6)


def thigh():
    m = Piece()
    drum(m, 0, 8.4, 6.4)
    girder(m, 6, THIGH - 5, 5.6, 4.4, 6.0, 4.6)
    m.box((0, 6.0, 20), (7.4, 1.6, 22), CONCRETE, taper=(0.8, 0.94))
    m.box((0, 7.0, 20), (3.4, 0.7, 19), ACCENT)
    for sx in (-1, 1):
        m.tube((sx * 6.2, -4.2, 6), (sx * 5.6, -4.4, 26), 1.35, RUST, n=12)
        m.tube((sx * 5.6, -4.4, 26), (sx * 5.0, -5.6, 45), 0.7, BRASS, n=10)
        rail(m, [(sx * 3.4, 6.8, 10), (sx * 3.4, 6.8, 30)])
        for k in range(5):
            m.tube((sx * 5.6, 2.2 - k * 0.7, 4), (sx * 4.9, 1.8 - k * 0.6, THIGH - 4), 0.22, DARK, n=5, caps=False)
    return m


def shin():
    m = Piece()
    drum(m, 0, 7.4, 5.4)
    girder(m, 5, SHIN - 8, 4.7, 3.0, 5.4, 3.4)
    m.box((0, 5.4, 22), (6.4, 1.8, 26), CONCRETE, taper=(0.75, 0.94))
    m.box((0, 6.5, 13), (3.0, 0.6, 7), ACCENT)
    m.tube((0, -5.6, 9), (0, -4.8, 34), 1.7, RUST, n=12)
    m.tube((0, -4.8, 34), (0, -3.2, 54), 0.9, BRASS, n=10)
    m.tube((0, 0, SHIN - 9), (0, 0, SHIN), 3.6, STEEL, 4.4, 16)
    for k in range(3):
        m.tube((0, 0, SHIN - 8 + 2.4 * k), (0, 0, SHIN - 7 + 2.4 * k), 4.3 + 0.25 * k, RUST, n=16)
    for sx in (-1, 1):
        for k in range(12):
            m.box((sx * 4.4 * (1 - 0.02 * k), 0, 9 + 4 * k), (0.8, 1.7, 0.18), RUST)
    return m


def foot():
    """It stands on three broad toes and a heel. Origin at the ankle, the sole at -6."""
    m = Piece()
    m.lathe([(8.5, -5.2), (7.6, -2.8), (5.2, 0.4), (4.4, 2.0), (0.1, 2.4)], STEEL, 20)
    for k, long_ in ((0, 13), (TURN / 3.1, 12), (-TURN / 3.1, 12), (np.pi, 10)):
        p = moved((0, 0, 0), k)
        m.add([(-4.6, -6, 3), (4.6, -6, 3), (5.8, -6, long_), (-5.8, -6, long_), (-3.0, 0, 3), (3.0, 0, 3), (4.2, -3.4, long_ - 1.2), (-4.2, -3.4, long_ - 1.2)], [(3, 2, 1, 0), (4, 7, 6, 5), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], STEEL, place=p)
        for x in (-3.6, 0, 3.6):
            m.box((x, -5.2, long_ + 0.7), (2.4, 1.9, 2.6), RUST, taper=(0.8, 0.4), place=p)
    return m


def ramp():
    """53 m long from its hinge along +z, 16 m wide."""
    m = Piece()
    m.box((0, -1.1, 27), (16, 1.8, 54), STEEL)
    m.box((0, -0.12, 27), (15.2, 0.16, 53.6), DECKS)
    for k in range(18):
        m.box((0, 0.02, 2 + 3 * k), (15, 0.12, 0.35), STEEL)
    for sx in (-1, 1):
        m.box((sx * 8.3, 0.3, 27), (0.8, 1.6, 54), CONCRETE)
        m.box((sx * 8.3, 1.2, 27), (0.5, 0.25, 53), ACCENT)
        for k in range(11):
            m.box((sx * 8.3, 1.5, 2 + 5 * k), (0.5, 0.45, 0.5), LIT, glow=1)
        m.tube((sx * 5, -2.4, 3), (sx * 5, -2.2, 50), 0.6, RUST, n=8)
    m.box((0, -1.2, 54.3), (15.6, 1.2, 1.6), RUST, taper=(0.98, 0.4))
    return m


# ---- The village, the woods and the small things ----

def settle(rocks, wedges):
    """Puts trees on the rim, and a village on the steps of the peak. What stands on a rock belongs to it and goes with it."""
    grounds = [Ground(p) for p in rocks]
    n = 0
    tries = 0
    want = 90 if QUICK else 330
    while n < want and tries < 9000:
        tries += 1
        q, r = rng.random() * TURN, 0.925 + 0.085 * rng.random()
        x, z = WIDE * r * np.sin(q), LONG * r * np.cos(q)
        if fbm(np.array([[x, 0, z]]), 30, 61, 2)[0] < -0.25 or z > 60 and abs(x) < 22:
            continue
        for p, g in zip(rocks, grounds):
            y, up = g.at(x, z)
            if y is None or y < 19.5 or up < 0.72:
                continue
            high = 4.5 + 5.5 * rng.random()
            (pine if rng.random() < 0.68 else broad)(p, (x, y - 0.3, z), high)
            n += 1
            break
    grounds = [Ground(p) for p in wedges]

    def on(x, z):
        for k, g in enumerate(grounds):
            y, up = g.at(x, z)
            if y is not None:
                return k, y, up
        return None, None, 0
    houses = []
    for r, count, size in ((0.82, 17, 0.95), (0.58, 11, 0.9), (0.365, 5, 0.85)):
        for k in range(count):
            q = (k + 0.5 + 0.55 * (rng.random() - 0.5)) * TURN / count
            r_ = r + 0.07 * (rng.random() - 0.5)
            if any(abs((q - s + np.pi) % TURN - np.pi) * r * 34 < 5.2 for w in WEDGES for s in w[:1]):
                continue
            x, z = PEAK[2] * r_ * np.sin(q), PEAK[1] + PEAK[3] * r_ * np.cos(q)
            k_, y, up = on(x, z)
            if k_ is None or rng.random() < 0.12:
                continue
            t = np.arctan2(np.sin(q) * PEAK[3], np.cos(q) * PEAK[2]) + 0.2 * (rng.random() - 0.5)
            w = 6.4 + 2.6 * rng.random()
            house(wedges[k_], (x, y + 0.1, z), t, size, w, 5.2, 5.2 if rng.random() < 0.6 else 3.2)
            houses.append((x, z))
    n = tries = 0
    while n < (30 if QUICK else 120) and tries < 6000:
        tries += 1
        q, r = rng.random() * TURN, np.sqrt(rng.random()) * 0.92
        x, z = PEAK[2] * r * np.sin(q), PEAK[1] + PEAK[3] * r * np.cos(q)
        if any(np.hypot(x - a, z - b) < 5.4 for a, b in houses) or np.hypot(x - TOWER[0], z - TOWER[1]) < 7:
            continue
        k_, y, up = on(x, z)
        if k_ is None or up < 0.75 or abs(y - 58) < 1.5 and r < 0.2:
            continue
        (pine if rng.random() < 0.6 else broad)(wedges[k_], (x, y - 0.3, z), 3.6 + 3.8 * rng.random())
        n += 1


TOWER = (0.0, -19.5)


def jetty(rock, ground):
    """A landing stage that was at the water once. Now it reaches out into the air, and a boat hangs from it."""
    q = -0.78 * np.pi
    x, z = WIDE * np.sin(q), LONG * np.cos(q)
    t = np.arctan2(np.sin(q) / WIDE, np.cos(q) / LONG)
    p = moved((x, 19.5, z), t)
    m = rock
    m.box((0, 0, 8), (3.4, 0.35, 22), WOOD, place=p)
    for k in range(6):
        for sx in (-1, 1):
            m.tube((sx * 1.7, -5 - 2 * rng.random(), 0.5 + 3.6 * k), (sx * 1.7, 1.3, 0.5 + 3.6 * k), 0.24, WOOD, n=6, place=p)
        m.box((0, -1.2, 0.5 + 3.6 * k), (3.8, 0.3, 0.3), WOOD, place=p)
    m.box((0, 2.0, -4.5), (6, 4.4, 6), WOOD, place=p)
    m.add(p(np.array([(-3.6, 4, -8), (3.6, 4, -8), (3.6, 4, -1), (-3.6, 4, -1), (0, 6.6, -8), (0, 6.6, -1)])), [(0, 4, 5, 3), (4, 1, 2, 5), (3, 5, 2), (1, 4, 0)], ROOF)
    for sz in (14.4, 17.6):
        m.tube((2.6, -4.6, sz), (1.6, 0.2, sz), 0.07, DARK, n=4, place=p)
    boat = np.array([(1.5, -5.6, 13.6), (3.7, -5.6, 13.6), (3.7, -5.6, 17.6), (2.6, -5.4, 19.6), (1.5, -5.6, 17.6), (1.9, -6.6, 14.2), (3.3, -6.6, 14.2), (3.3, -6.6, 17.2), (2.6, -6.3, 18.6), (1.9, -6.6, 17.2)])
    m.add(p(boat), [(0, 1, 6, 5), (1, 2, 7, 6), (2, 3, 8, 7), (3, 4, 9, 8), (4, 0, 5, 9), (5, 6, 7, 8, 9), (4, 3, 2, 1, 0)], WHITE)


def paint_deck(path):
    """The picture of the deck from above: streets, a square, a playing field, grass between them. 232 x 152 m."""
    k = 4 if QUICK else 6
    wide, high = 232 * k, 152 * k
    x, z = np.meshgrid((np.arange(wide) + 0.5) / k - 116, (np.arange(high) + 0.5) / k - 76)
    P = np.stack([x, 0 * x, z], -1)
    n1, n2, n3 = (noise(P, s, 70 + i) for i, s in enumerate((22, 5, 1.2)))
    grass = np.array([0.30, 0.36, 0.13])[None, None] * (0.72 + 0.35 * n1 + 0.28 * n2 + 0.16 * n3)[..., None]
    dry = smooth(0.55, 0.75, n1)[..., None]
    c = grass * (1 - 0.45 * dry) + np.array([0.46, 0.40, 0.22]) * 0.45 * dry

    def over(mask, colour, rough=0.10):
        nonlocal c
        colour = np.array(colour) * (1 - rough + 2 * rough * n2 * n3 * 2)[..., None]
        c = c * (1 - mask[..., None]) + colour * mask[..., None]

    def line(points, width, soft=0.7):
        far = np.full_like(x, 1e9)
        for (ax, az), (bx, bz) in zip(points, points[1:]):
            dx, dz = bx - ax, bz - az
            t = np.clip(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz), 0, 1)
            far = np.minimum(far, np.hypot(x - ax - t * dx, z - az - t * dz))
        return smooth(width / 2 + soft / 2, width / 2 - soft / 2, far + 0.9 * (n2 - 0.5))
    ring = np.linspace(0, TURN, 60)
    street = [(68 * np.sin(q), -10 + 40 * np.cos(q)) for q in ring]
    ways = [street, [(34, 76), (34, 28)], [(-34, 76), (-34, 28)], [(116, -34), (58, -36)], [(-116, -34), (-58, -36)], [(68, -8), (80, -4)], [(-68, -8), (-80, -4)], [(0, 60), (0, 42)], [(0, -50), (0, -44)]]
    edge = np.max([line(w, 9.5, 2.5) for w in ways], 0)
    over(edge * 0.75, (0.40, 0.34, 0.25))
    over(np.max([line(w, 7.4) for w in ways], 0), (0.42, 0.42, 0.41))
    for w in ways[:5]:
        far = line(w, 0.28, 0.2)
        dash = ((np.arctan2(x, z + 10) * 60 if w is street else (z if abs(w[0][0]) < 60 else x)) / 4 % 1) < 0.5
        over(far * dash * 0.8, (0.85, 0.83, 0.74))
    # Around everything that shoots or works the ground is bare.
    for px, pz, r in ((66, 32, 12), (-66, 32, 12), (90, -2, 11), (-90, -2, 11), (0, -56, 11.5), (-58, -24, 13), (58, -24, 11.5)):
        far = np.hypot(x - px, z - pz) + 1.6 * (n2 - 0.5)
        over(smooth(r, r - 1, far), (0.50, 0.48, 0.44))
        over(smooth(0.4, 0.1, np.abs(np.hypot(x - px, z - pz) - r + 2.2)) * 0.8, (0.85, 0.62, 0.16))
    over(smooth(20.5, 19.5, np.abs(x)) * smooth(11.5, 10.5, np.abs(z - 52)), (0.46, 0.46, 0.45))
    # Who lives here grows what he eats: fields in strips, in the four corners of the island.
    for fx0, fz0, wide_, deep_, turn, tones in ((-30, 44, 17, 21, 0.10, ((0.42, 0.36, 0.16), (0.30, 0.38, 0.12))), (70, 11, 15, 12, 0.2, ((0.50, 0.42, 0.17), (0.36, 0.27, 0.16))), (-72, 12, 14, 12, -0.25, ((0.30, 0.38, 0.12), (0.48, 0.40, 0.18))),
                                               (30, -52, 26, 12, 0.12, ((0.36, 0.27, 0.16), (0.44, 0.40, 0.15))), (-31, -52, 25, 12, -0.12, ((0.34, 0.40, 0.13), (0.50, 0.42, 0.17)))):
        if abs(fx0) == 30 and fz0 == 44:
            continue
        co, si = np.cos(turn), np.sin(turn)
        u, v = (x - fx0) * co + (z - fz0) * si, -(x - fx0) * si + (z - fz0) * co
        area = smooth(wide_ / 2 + 0.3, wide_ / 2 - 0.3, np.abs(u)) * smooth(deep_ / 2 + 0.3, deep_ / 2 - 0.3, np.abs(v))
        strip = np.floor((u + 40) / 4.4)
        rows = 0.5 + 0.5 * np.sin(v * TURN / 0.9)
        for odd in (0, 1):
            over(area * (strip % 2 == odd) * 0.92, tones[odd])
        c *= (1 - 0.30 * area * rows * 0.8)[..., None]
        over(area * smooth(0.35, 0.15, np.abs((u + 40) % 4.4 - 2.2 + 2.2) % 4.4) * 0.6, (0.42, 0.34, 0.24))
    # A square before the village, and bays for tanks beside the hangar.
    over(smooth(9, 8.4, np.hypot(x, (z - 14.8) * 1.6)), (0.52, 0.47, 0.40))
    over(smooth(0.3, 0.12, np.abs(np.hypot(x, (z - 14.8) * 1.6) - 6)) * 0.6, (0.72, 0.66, 0.55))
    for sx in (-1, 1):
        bay = smooth(5.4, 5.0, np.abs(x - sx * 48)) * smooth(11.5, 11.0, np.abs(z - 41))
        over(bay, (0.44, 0.44, 0.43))
        over(bay * smooth(0.25, 0.1, np.abs((z - 41 + 11) % 5.5)) * 0.85, (0.88, 0.85, 0.75))
    # Soldiers play here in the evening.
    fx, fz = np.abs(x), np.abs(z - 29.5)
    inside = smooth(17, 16.6, fx) * smooth(9.8, 9.4, fz)
    stripes = 0.5 + 0.5 * np.sign(np.sin(x * np.pi / 3.4))
    over(inside * 0.85, (0.24, 0.40, 0.13), 0.05)
    c *= (1 + 0.10 * inside * (stripes - 0.5))[..., None]
    lines_ = np.maximum.reduce([smooth(0.22, 0.10, np.abs(fx - 16)) * (fz < 9), smooth(0.22, 0.10, np.abs(fz - 9)) * (fx < 16), smooth(0.22, 0.10, fx) * (fz < 9), smooth(0.22, 0.10, np.abs(np.hypot(fx, fz) - 3)), smooth(0.22, 0.10, np.abs(fx - 12.5)) * (fz < 4.5), smooth(0.22, 0.10, np.abs(fz - 4.5)) * (fx > 12.5) * (fx < 16)])
    over(lines_ * 0.85, (0.9, 0.9, 0.86), 0.02)
    # Dirt where the wheels turn, and moss at the edge.
    c *= (0.88 + 0.24 * n1)[..., None]
    c = np.clip(c, 0, 1) ** (1 / 1.35)
    Image.fromarray((c * 255).astype("u1")).save(path, quality=88, method=6)
    print("deck", path.stat().st_size // 1024, "KB", wide, "x", high)


# ---- Shade, normals and the file ----

def mesh_of(piece, name):
    v = np.concatenate(piece.v)
    d = bpy.data.meshes.new(name)
    d.from_pydata(v.tolist(), [], piece.f)
    d.validate(clean_customdata=False)
    crease = np.array(piece.crease)
    d.update()
    # An edge stays sharp when it is sharper than its shape allows.
    d.polygons.foreach_set("use_smooth", np.ones(len(d.polygons), bool))
    return d, v, crease


def finish(name, piece, tree, place):
    """Corners with one normal each, their shade, and the numbers for the shader."""
    v = np.concatenate(piece.v)
    m, g, t = np.concatenate(piece.m), np.concatenate(piece.g), np.concatenate(piece.t)
    tri, crease = [], []
    for face, c in zip(piece.f, piece.crease):
        for k in range(1, len(face) - 1):
            tri.append((face[0], face[k], face[k + 1]))
            crease.append(c)
    tri, crease = np.array(tri), np.array(crease)
    n = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
    size = np.linalg.norm(n, axis=1)
    keep = size > 1e-6
    tri, crease, n, size = tri[keep], crease[keep], n[keep], size[keep]
    unit = n / size[:, None]
    # Corners at the same place share their light, unless the edge between the faces is sharp.
    _, same = np.unique(np.round(v, 3), axis=0, return_inverse=True)
    same = same.reshape(-1)
    corner = same[tri].reshape(-1)
    face = np.repeat(np.arange(len(tri)), 3)
    order = np.argsort(corner, kind="stable")
    starts = np.flatnonzero(np.r_[True, np.diff(corner[order]) != 0])
    ends = np.r_[starts[1:], len(order)]
    normals = np.zeros((len(corner), 3))
    limit = np.cos(np.radians(crease))
    for a, b in zip(starts, ends):
        who = order[a:b]
        f = face[who]
        alike = unit[f] @ unit[f].T >= limit[f][:, None]
        normals[who] = alike @ n[f]
    long_ = np.linalg.norm(normals, axis=1, keepdims=True)
    normals = np.where(long_ > 1e-9, normals / np.maximum(long_, 1e-9), unit[face])
    index = tri.reshape(-1)
    key = np.concatenate([index[:, None], np.round(normals * 200)], 1)
    _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
    V, N, idx = v[index[first]], normals[first], index[first]
    # How much of the sky each corner sees.
    P, Q = (V, N) if place is None else (place(V), place(N) - place(np.zeros((1, 3))))
    rays = 10 if QUICK else 28
    k = np.arange(rays) + 0.5
    up = np.sqrt(1 - k / rays)
    around = k * 2.399963
    shade = np.zeros(len(V))
    side = np.cross(Q, np.where(np.abs(Q[:, 1:2]) < 0.9, [[0.0, 1, 0]], [[1.0, 0, 0]]))
    side /= np.maximum(np.linalg.norm(side, axis=1, keepdims=True), 1e-9)
    other = np.cross(Q, side)
    for u, a in zip(up, around):
        w = np.sqrt(1 - u * u)
        way = Q * u + side * (w * np.cos(a)) + other * (w * np.sin(a))
        for i in range(len(P)):
            hit = tree.ray_cast(Vector(P[i] + Q[i] * 0.12), Vector(way[i]), 26.0)
            shade[i] += 1.0 if hit[0] is None else min(1.0, (hit[3] / 26.0)) ** 0.5
    shade = (shade / rays) ** 1.15
    uv = np.stack([shade, m[idx].astype(float)], 1).astype("<f4")
    extra = np.stack([g[idx], t[idx]], 1).astype("<f4")
    faces = back.reshape(-1).astype("<u4")
    faces = faces.reshape(-1, 3)[:, ::1].reshape(-1)
    print(f"{name:10} {len(faces) // 3:7} triangles {len(V):7} corners")
    return name, (V.astype("<f4"), N.astype("<f4"), uv, extra, faces)


def main():
    rocks = [crust(k, s) for k, s in enumerate(spans())]
    wedges = [wedge(k) for k in range(3)]
    settle(rocks, wedges)
    jetty(rocks[5], None)
    y, _ = Ground(wedges[2]).at(*TOWER)
    y = min(y or 55, 57.5)
    lighthouse(wedges[2], (TOWER[0], y - 0.6, TOWER[1]))
    print("lighthouse at", TOWER[0], round(y - 0.6, 2), TOWER[1])
    deck = lambda x, z: moved((x, DECK, z))
    pieces = [(f"rock{k}", p, None) for k, p in enumerate(rocks)] + [(f"peak{k}", p, None) for k, p in enumerate(wedges)]
    pieces += [("core", core(), None), ("hangar", hangar(), deck(0, 52)), ("yard", yard(), deck(-58, -24)), ("crane", crane(), moved((-52.8, DECK + 17, -19.8))), ("shield", shield(), deck(58, -24)), ("ball", ballpiece(), moved((58, DECK + 9.6, -24))),
               ("gunbase", gun_base(), deck(66, 32)), ("guntop", gun_top(), moved((66, DECK + 2.7, 32))), ("cradle", cradle(), None), ("heart", heart(), None), ("cage", cage(), None), ("eye", eye(), None), ("lid", lid(), None),
               ("thigh", thigh(), None), ("shin", shin(), None), ("foot", foot(), None), ("ramp", ramp(), None)]
    # Those that belong together shade each other; what moves alone only shades itself.
    alone = {"cradle", "heart", "cage", "eye", "lid", "thigh", "shin", "foot", "ramp"}
    v, f, n = [], [], 0
    for name, p, place in pieces:
        if name in alone:
            continue
        w = np.concatenate(p.v)
        v.append(w if place is None else place(w))
        f += [[i + n for i in face] for face in p.f]
        n += p.count
    together = BVHTree.FromPolygons([Vector(q) for q in np.concatenate(v)], f)
    # The fortress is only seen without its rock.
    keep = [(name, p, place) for name, p, place in pieces if name not in alone and not name.startswith("rock")]
    v, f, n = [], [], 0
    for name, p, place in keep:
        w = np.concatenate(p.v)
        v.append(w if place is None else place(w))
        f += [[i + n for i in face] for face in p.f]
        n += p.count
    bare = BVHTree.FromPolygons([Vector(q) for q in np.concatenate(v)], f)
    out = []
    for name, p, place in pieces:
        tree = BVHTree.FromPolygons([Vector(q) for q in np.concatenate(p.v)], p.f) if name in alone else bare if name in ("core", "hangar") else together
        out.append(finish(name, p, tree, None if name in alone else place))
    path = OUT / "scenery" / "isle.glb"
    write_glb(path, out, True)
    print("all", sum(len(q[1][4]) for q in out) // 3, "triangles,", path.stat().st_size // 1024, "KB")
    paint_deck(OUT / "scenery" / "isle_deck.webp")
    write_import_settings()


if __name__ == "__main__":
    main()
