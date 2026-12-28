#!/usr/bin/env python3
"""Makes the models that do not come from the asset pack: the special units, the drones and jammers, some soldiers, the missile silo and the national weapons.

    pip install numpy pillow
    python3 tools/make_models.py [--quick] [name ...]

A model is put together from simple shapes in tools/models/*.py. Every face gets its own piece of one texture. There it is
painted at its place on the model: panel lines, rivets, worn edges, dirt that runs down, and the shade that the other parts
throw on it (measured with rays). So a model made of boxes and cylinders sits beside those of the asset pack.
The files are the same as those of tools/pack_models.py: levels of detail as meshes, the moving part in UV2.x (1 the part
that moves, 3 what spins), team paint in UV2.y, and two textures.

Newer models are finer: they are a Fine from tools/shapes.py, with rounded edges and real levels of detail, and share the
wheels, tracks and hatches of tools/model_parts.py. tools/model_views.sh shows what came out.
"""
import importlib.util
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from pack_models import OUT, save, write_glb, write_import_settings  # noqa: E402

UP = np.array([0.0, 1.0, 0.0])


def unit(v):
    v = np.asarray(v, float)
    return v / max(1e-9, np.linalg.norm(v))


def turn(angle):
    c, s = np.cos(angle), np.sin(angle)
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


class Model:
    """All places in m, y is up, the front looks along +z."""

    def __init__(self, size=1024, seed=1):
        self.faces, self.size, self.seed = [], size, seed
        self.part, self.fine, self.at, self.way = 0, 0, np.zeros(3), np.eye(3)
        # A round body needs a mesh of its own for each level of detail: levels says for which this one is (nothing: for all),
        # and finer how many points of the texture it gets, 1 as many as the others.
        self.levels, self.finer = None, 1.0

    def place(self, x=0, y=0, z=0, angle=0, tilt=0):
        """What follows stands here, leans forward by tilt, and is then turned by angle."""
        c, s = np.cos(tilt), np.sin(tilt)
        self.at, self.way = np.array([x, y, z], float), turn(angle) @ np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
        return self

    def face(self, points, material, normals=None):
        points = np.asarray(points, float) @ self.way.T + self.at
        flat = unit(np.cross(points[1] - points[0], points[2] - points[0]))
        normals = np.repeat(flat[None], len(points), 0) if normals is None else np.asarray(normals, float) @ self.way.T
        self.faces.append(dict(points=points, normals=normals, flat=flat, material=material, part=self.part, fine=self.fine, levels=self.levels, finer=self.finer, soft=False))

    def box(self, centre, size, material, top=None, bottom=False, taper=(1, 1), skip=""):
        """taper: how much smaller the top is. skip: sides to leave out, such as "xX" for left and right."""
        x, y, z = np.asarray(size, float) / 2
        c = np.asarray(centre, float)
        p = lambda sx, sy, sz: c + [sx * x * (taper[0] if sy > 0 else 1), sy * y, sz * z * (taper[1] if sy > 0 else 1)]
        for name, corners in {"Z": [(-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)], "z": [(1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1)],
                              "X": [(1, -1, 1), (1, -1, -1), (1, 1, -1), (1, 1, 1)], "x": [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)],
                              "Y": [(-1, 1, 1), (1, 1, 1), (1, 1, -1), (-1, 1, -1)]}.items():
            if name not in skip:
                self.face([p(*q) for q in corners], (top or material) if name == "Y" else material)
        if bottom:
            self.face([p(*q) for q in [(-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)]], material)

    def slab(self, outline, y0, y1, material, top=None, inset=0.0):
        """A plate with any convex outline [(x, z), ...], counted against the clock as seen from above."""
        low = [np.array([x, y0, z]) for x, z in outline]
        high = [np.array([x * (1 - inset), y1, z * (1 - inset)]) for x, z in outline]
        for a in range(len(outline)):
            b = (a + 1) % len(outline)
            self.face([low[a], low[b], high[b], high[a]], material)
        self.face(high, top or material)

    def lathe(self, base, profile, material, sides=16, cap=None, smooth=True, half=1.0):
        """Turned around the y axis: profile [(radius, height), ...] from below. material may be a list, one for each part."""
        base = np.asarray(base, float)
        angles = np.linspace(0, 2 * np.pi * half, sides + 1)
        for n in range(len(profile) - 1):
            (r0, y0), (r1, y1) = profile[n], profile[n + 1]
            paint = material[n] if isinstance(material, (list, tuple)) else material
            slope = unit([y1 - y0, r0 - r1])
            for a, b in zip(angles[:-1], angles[1:]):
                da, db = np.array([np.sin(a), 0, np.cos(a)]), np.array([np.sin(b), 0, np.cos(b)])
                quad, norm = [base + da * r0 + UP * y0, base + db * r0 + UP * y0, base + db * r1 + UP * y1, base + da * r1 + UP * y1], [da, db, db, da]
                if r1 < 1e-6:
                    quad, norm = quad[:3], norm[:3]
                elif r0 < 1e-6:
                    quad, norm = [quad[0], quad[2], quad[3]], [da, db, da]
                self.face(quad, paint, [unit(d * slope[0] + UP * slope[1]) for d in norm] if smooth else None)
        if cap:
            r, y = profile[-1]
            self.face([base + np.array([np.sin(a) * r, y, np.cos(a) * r]) for a in angles[:-1]], cap)

    def skin(self, grid, material, closed=True, inside=False):
        """A smooth surface over rings of points, [ring][point]. inside: it is seen from within. Its shade is smooth too."""
        grid = np.asarray(grid, float)
        middle = grid.mean(1, keepdims=True)
        if closed:
            grid = np.concatenate([grid, grid[:, :1]], 1)
        along = np.gradient(grid, axis=0)
        around = np.concatenate([grid[:, 1:2] - grid[:, -2:-1], grid[:, 2:] - grid[:, :-2], grid[:, 1:2] - grid[:, -2:-1]], 1) if closed else np.gradient(grid, axis=1)
        normals = np.cross(around, along)
        length = np.linalg.norm(normals, axis=2, keepdims=True)
        # A point where the rings close: the normal looks along the body.
        tips = middle - middle.mean(0)
        normals = np.where(length > 1e-9, normals / np.maximum(length, 1e-9), tips / np.maximum(1e-9, np.linalg.norm(tips, axis=2, keepdims=True)))
        way = np.sign(((grid - middle) * normals * (length > 1e-9)).sum())
        normals = np.where(length > 1e-9, normals * way, normals) * (-1 if inside else 1)
        for a in range(len(grid) - 1):
            for b in range(grid.shape[1] - 1):
                corners = [(a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1)]
                corners = [c for n, c in enumerate(corners) if np.linalg.norm(grid[c] - grid[corners[n - 1]]) > 1e-6]
                if len(corners) < 3:
                    continue
                points, norm = np.array([grid[c] for c in corners]), np.array([normals[c] for c in corners])
                if np.cross(points[1] - points[0], points[2] - points[0]) @ norm.sum(0) < 0:
                    points, norm = points[::-1], norm[::-1]
                self.face(points, material, norm)
                self.faces[-1]["soft"] = True

    def tube(self, a, b, radius, material, sides=8, smooth=True):
        a, b = np.asarray(a, float), np.asarray(b, float)
        along = unit(b - a)
        side = unit(np.cross(along, UP if abs(along[1]) < 0.95 else [1, 0, 0]))
        other = np.cross(along, side)
        ring = [side * np.cos(t) + other * np.sin(t) for t in np.linspace(0, 2 * np.pi, sides + 1)]
        for d, e in zip(ring[:-1], ring[1:]):
            self.face([a + d * radius, a + e * radius, b + e * radius, b + d * radius], material, [d, e, e, d] if smooth else None)
        self.face([b + d * radius for d in ring[:-1]], material)
        self.face([a + d * radius for d in ring[:-1]][::-1], material)

    def beam(self, a, b, width, material):
        self.tube(a, b, width * 0.7071, material, 4, False)

    def pipe(self, points, radius, material, sides=8):
        for a, b in zip(points[:-1], points[1:]):
            self.tube(a, b, radius, material, sides)


# ---- Painting ----

def lattice(cells, seed):
    x, y, z = (cells[..., n].astype(np.int64) for n in range(3))
    h = (x * 374761393 + y * 668265263 + z * 2147483647 + seed * 974711) & 0x7FFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0x7FFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0


def noise(at, size, seed, octaves=3):
    total, weight = 0, 0
    for o in range(octaves):
        p = at / size * 2 ** o
        cell = np.floor(p)
        f = p - cell
        f = f * f * (3 - 2 * f)
        value = 0
        for corner in range(8):
            d = np.array([corner & 1, corner >> 1 & 1, corner >> 2 & 1])
            value = value + lattice(cell + d, seed + o) * np.prod(np.where(d, f, 1 - f), axis=-1)
        total, weight = total + value * 0.5 ** o, weight + 0.5 ** o
    return total / weight


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def lines(x, step, width):
    """1 on thin lines at every step."""
    away = np.abs((x / step + 0.5) % 1 - 0.5) * step
    return 1 - smooth(width * 0.5, width, away)


class Paint:
    """The materials. s: P place on the model, a and b place on the face in m, wide and high its size, edge the distance to its border, N its normal."""
    glow = 0.0

    @staticmethod
    def wear(s, colour, amount=1.0, bare=(0.42, 0.43, 0.45)):
        grain = noise(s.P, 0.35, 5)
        worn = (1 - smooth(0.02, 0.11, s.edge)) * smooth(0.45, 0.62, grain) * amount
        colour = colour * (1 - worn[..., None]) + np.array(bare) * worn[..., None]
        # Rain takes dirt down the walls, and it gathers at the foot.
        wall = 1 - abs(s.N[1])
        streak = smooth(0.52, 0.75, noise(s.P * [1, 0.12, 1], 0.5, 9)) * wall * 0.20
        foot = smooth(1.4, 0.0, s.P[..., 1]) * wall * 0.25
        cloud = (noise(s.P, 3.0, 3) - 0.5) * 0.16
        return colour * (1 - np.clip(streak + foot, 0, 0.6) * amount - 0.0)[..., None] * (1 + cloud)[..., None], worn

    @staticmethod
    def enamel(s, base=(0.86, 0.87, 0.88), step=(2.4, 1.6)):
        colour = np.broadcast_to(np.array(base), s.P.shape).copy()
        seam = np.maximum(lines(s.a, step[0], 0.045), lines(s.b, step[1], 0.045)) * (min(s.wide, s.high) > 1.2)
        near = np.minimum(np.abs((s.a / step[0] + 0.5) % 1 - 0.5) * step[0], 9)
        rivet = (np.abs(near - 0.14) < 0.035) * (np.abs((s.b / 0.4) % 1 - 0.5) < 0.09) * (min(s.wide, s.high) > 1.2)
        colour, worn = Paint.wear(s, colour)
        colour *= (1 - 0.45 * seam - 0.18 * rivet)[..., None]
        return colour, 0.42 + 0.25 * worn, 0.1 + 0.6 * worn, 0, -0.030 * seam + 0.012 * rivet

    @staticmethod
    def team(s):
        return Paint.enamel(s, (0.84, 0.84, 0.84))

    @staticmethod
    def concrete(s, base=(0.60, 0.585, 0.56), slab=4.0):
        colour = np.broadcast_to(np.array(base), s.P.shape).copy()
        joint = np.maximum(lines(s.a, slab, 0.06), lines(s.b, slab, 0.06)) * (max(s.wide, s.high) > slab)
        spots = noise(s.P, 0.16, 21, 2)
        colour *= (0.86 + 0.30 * noise(s.P, 2.2, 13, 4))[..., None] * (0.93 + 0.14 * spots)[..., None]
        crack = 1 - smooth(0.004, 0.012, np.abs(noise(s.P, 3.3, 31, 4) - 0.5))
        stain = smooth(0.60, 0.80, noise(s.P, 1.7, 41))
        colour, _ = Paint.wear(s, colour, 0.8, (0.70, 0.69, 0.66))
        colour *= (1 - 0.38 * joint - 0.25 * crack * 0.7 - 0.22 * stain)[..., None]
        return colour, 0.92, 0.0, 0, -0.03 * joint - 0.008 * crack + 0.004 * spots

    @staticmethod
    def stone(s):
        """Large blocks, each course set off against the one below."""
        row = np.floor(s.b / 1.1)
        a = s.a + (row % 2) * 1.1
        joint = np.maximum(lines(a, 2.2, 0.07), lines(s.b, 1.1, 0.07))
        block = lattice(np.stack([np.floor(a / 2.2 + 0.5), row, row * 0 + 3], -1), 77)
        colour = np.array([0.70, 0.60, 0.45]) * (0.82 + 0.26 * block)[..., None] * (0.88 + 0.24 * noise(s.P, 0.7, 51))[..., None]
        colour, _ = Paint.wear(s, colour, 0.7, (0.78, 0.70, 0.55))
        return colour * (1 - 0.4 * joint)[..., None], 0.95, 0.0, 0, -0.05 * joint + 0.02 * noise(s.P, 0.3, 52)

    @staticmethod
    def basalt(s):
        """The same blocks, of dark stone from a volcano."""
        colour, rough, metal, glow, height = Paint.stone(s)
        return (colour @ np.array([0.30, 0.59, 0.11]))[..., None] * np.array([0.63, 0.61, 0.62]), rough, metal, glow, height

    @staticmethod
    def asphalt(s):
        colour = np.array([0.17, 0.175, 0.18]) * (0.85 + 0.3 * noise(s.P, 1.5, 61, 4))[..., None] * (0.9 + 0.2 * noise(s.P, 0.09, 62, 1))[..., None]
        return colour, 0.95, 0.0, 0, 0.004 * noise(s.P, 0.09, 62, 1)

    @staticmethod
    def steel(s, base=(0.30, 0.32, 0.35)):
        colour, worn = Paint.wear(s, np.broadcast_to(np.array(base), s.P.shape).copy(), 1.0, (0.55, 0.56, 0.57))
        rust = smooth(0.62, 0.80, noise(s.P, 0.8, 71)) * 0.45
        colour = colour * (1 - rust[..., None]) + np.array([0.30, 0.17, 0.09]) * rust[..., None]
        seam = lines(s.b, 1.5, 0.04) * (max(s.wide, s.high) > 2)
        return colour * (1 - 0.35 * seam)[..., None], 0.5 + 0.3 * rust, 0.65 - 0.5 * rust, 0, -0.02 * seam

    @staticmethod
    def dark(s):
        return Paint.steel(s, (0.10, 0.105, 0.115))

    @staticmethod
    def rubber(s):
        tread = np.abs((s.b / 0.16) % 1 - 0.5) * 2
        dust = smooth(0.45, 0.75, noise(s.P, 0.4, 25)) * 0.10
        return np.array([0.055, 0.053, 0.050]) * (0.7 + 0.5 * tread)[..., None] + dust[..., None] * np.array([1, 0.85, 0.62]), 0.95, 0.0, 0, 0.02 * tread

    @staticmethod
    def black(s):
        return np.full(s.P.shape, 0.03), 0.9, 0.0, 0, 0

    @staticmethod
    def hazard(s):
        bar = smooth(0.46, 0.50, np.abs(((s.a + s.b) / 1.1) % 1 - 0.5) * 2)
        colour = np.array([0.82, 0.60, 0.06]) * bar[..., None] + np.array([0.06, 0.06, 0.06]) * (1 - bar[..., None])
        colour, worn = Paint.wear(s, colour, 1.3, (0.45, 0.45, 0.44))
        return colour, 0.6, 0.1, 0, 0

    @staticmethod
    def trefoil(s):
        """White paint with the sign for radiation in the middle of the model, seen from above."""
        colour, rough, metal, glow, bump = Paint.enamel(s)
        x, z = s.P[..., 0], s.P[..., 2]
        far, way = np.hypot(x, z), np.arctan2(x, z)
        disc = 1 - smooth(2.28, 2.34, far)
        blade = (np.cos(3 * way) > 0) * (far > 0.62) * (far < 2.0) + (far < 0.42)
        colour = colour * (1 - disc[..., None]) + np.array([0.86, 0.64, 0.05]) * (disc * (1 - blade))[..., None] + 0.03 * (disc * blade)[..., None]
        return colour, rough, 0.05, glow, bump

    @staticmethod
    def yellow(s):
        return Paint.enamel(s, (0.80, 0.58, 0.08))

    @staticmethod
    def red(s):
        return Paint.enamel(s, (0.62, 0.09, 0.06))

    @staticmethod
    def window(s, light=(1.0, 0.80, 0.45), pane=(1.1, 1.0), glow=0.42):
        bar = np.maximum(lines(s.a, pane[0], 0.12), lines(s.b, pane[1], 0.12))
        bar = np.maximum(bar, 1 - smooth(0.05, 0.12, s.edge))
        on = lattice(np.stack([np.floor(s.a / pane[0] + 0.5), np.floor(s.b / pane[1] + 0.5), s.a * 0 + round(s.wide * 10)], -1), 5) > 0.3
        shine = np.where(bar > 0.5, 0, np.where(on, glow, 0.0))
        colour = np.where((bar > 0.5)[..., None], np.array([0.22, 0.24, 0.26]), np.where(on[..., None], np.array(light), np.array([0.05, 0.08, 0.11])))
        return colour, 0.25 + 0.4 * bar, 0.3, shine, -0.03 * (1 - bar)

    @staticmethod
    def grille(s):
        bar = smooth(0.35, 0.6, np.abs((s.b / 0.34) % 1 - 0.5) * 2)
        frame = 1 - smooth(0.06, 0.10, s.edge)
        bar = np.maximum(bar, frame)
        return np.array([0.33, 0.35, 0.37]) * bar[..., None] + 0.015, 0.6, 0.6, 0, 0.06 * bar

    @staticmethod
    def light(s, colour=(1.0, 0.13, 0.07)):
        return np.broadcast_to(np.array(colour), s.P.shape), 0.4, 0.0, 1.0, 0

    lamp = light

    @staticmethod
    def white_lamp(s):
        return Paint.light(s, (0.85, 0.93, 1.0))

    @staticmethod
    def blue_glow(s):
        ring = 0.55 + 0.45 * np.sin(s.b * 9)
        return np.array([0.25, 0.65, 1.0]) * (0.7 + 0.3 * ring)[..., None], 0.3, 0.0, 0.55 + 0.35 * ring, 0

    @staticmethod
    def hot(s):
        fire = noise(s.P, 0.6, 81)
        return np.array([1.0, 0.42, 0.10]) * (0.5 + 0.7 * fire)[..., None], 0.8, 0.0, 0.35 + 0.6 * fire, 0

    @staticmethod
    def copper(s):
        colour, worn = Paint.wear(s, np.broadcast_to(np.array([0.62, 0.36, 0.20]), s.P.shape).copy(), 1.0, (0.80, 0.52, 0.32))
        coil = np.abs((s.b / 0.22) % 1 - 0.5) * 2
        return colour * (0.6 + 0.4 * coil)[..., None], 0.35, 0.85, 0, 0.05 * coil

    @staticmethod
    def mirror(s):
        joint = np.maximum(lines(s.a, 1.0, 0.05), lines(s.b, 1.0, 0.05))
        return np.array([0.62, 0.72, 0.80]) * (1 - 0.6 * joint)[..., None], 0.25, 0.9, 0, -0.02 * joint

    @staticmethod
    def tiles(s):
        """Glazed grey-green roof tiles: round rows that run down the slope."""
        row, step = np.abs((s.a / 0.42) % 1 - 0.5) * 2, lines(s.b, 0.5, 0.05)
        colour = np.array([0.10, 0.19, 0.16]) * (0.75 + 0.6 * (1 - row) + 0.25 * noise(s.P, 0.6, 95))[..., None]
        return colour * (1 - 0.35 * step)[..., None], 0.35, 0.0, 0, 0.06 * np.sqrt(np.clip(1 - row ** 2, 0, 1)) - 0.02 * step

    @staticmethod
    def missile(s):
        colour, worn = Paint.wear(s, np.broadcast_to(np.array([0.88, 0.89, 0.90]), s.P.shape).copy(), 0.6)
        seam = lines(s.P[..., 1], 2.3, 0.05)
        return colour * (1 - 0.5 * seam)[..., None], 0.38, 0.25, 0, -0.02 * seam


# ---- From shapes to files ----

class Spot:
    pass


def pack(sizes, side):
    """Shelves: the tallest pieces first. Returns where each one goes, or nothing when they do not fit."""
    order = sorted(range(len(sizes)), key=lambda n: (-sizes[n][1], -sizes[n][0]))
    place, x, y, shelf = [None] * len(sizes), 0, 0, 0
    for n in order:
        w, h = sizes[n]
        if x + w > side:
            x, y, shelf = 0, y + shelf, 0
        if y + h > side or w > side:
            return None
        place[n] = (x, y)
        x, shelf = x + w, max(shelf, h)
    return place


def shade(points, normals, triangles, ground, reach=9.0, rays=48):
    """How much of the sky each point sees, 0 to 1."""
    random = np.random.default_rng(4)
    low, high = triangles.min(1), triangles.max(1)
    u, v = random.random((2, rays))
    local = np.stack([np.sqrt(u) * np.cos(2 * np.pi * v), np.sqrt(u) * np.sin(2 * np.pi * v), np.sqrt(1 - u)], 1)
    seen = np.zeros(len(points))
    for start in range(0, len(points), 24):
        p, n = points[start:start + 24], normals[start:start + 24]
        # What is further away than a ray reaches, or behind the face, throws no shade on it.
        near = triangles[((low < p.max(0) + reach) & (high > p.min(0) - reach)).all(1)]
        near = near[((near @ n.T).max(1) - (p * n).sum(1) > 1e-3).any(1)]
        if len(near) == 0:
            near = triangles[:1]
        a, ab, ac = near[:, 0], near[:, 1] - near[:, 0], near[:, 2] - near[:, 0]
        side = np.cross(n, np.where(np.abs(n[:, 1:2]) < 0.9, UP, np.array([1.0, 0, 0])))
        side /= np.linalg.norm(side, axis=1, keepdims=True)
        other = np.cross(n, side)
        way = (local[None, :, 0:1] * side[:, None] + local[None, :, 1:2] * other[:, None] + local[None, :, 2:3] * n[:, None]).reshape(-1, 3)
        origin = np.repeat(p + n * 0.03, rays, 0)
        h = np.cross(way[:, None], ac[None])
        det = np.einsum("tk,rtk->rt", ab, h)
        det = np.where(np.abs(det) < 1e-9, 1e-9, det)
        s = origin[:, None] - a[None]
        uu = np.einsum("rtk,rtk->rt", s, h) / det
        q = np.cross(s, ab[None])
        vv = np.einsum("rk,rtk->rt", way, q) / det
        t = np.einsum("tk,rtk->rt", ac, q) / det
        far = np.where((uu >= 0) & (vv >= 0) & (uu + vv <= 1) & (t > 1e-3), t, np.inf).min(1)
        light = np.clip(far / reach, 0, 1) ** 0.6
        if ground:
            down = np.where(way[:, 1] < -0.02, origin[:, 1] / np.maximum(1e-6, -way[:, 1]), np.inf)
            light = np.where(down < far, np.minimum(light, 0.62 + 0.38 * np.clip(down / reach, 0, 1)), light)
        seen[start:start + 24] = light.reshape(-1, rays).mean(1)
    return seen


def smooth_shade(faces, triangles, ground):
    """The shade at every corner of the smooth surfaces, so that it runs on from one face to the next."""
    known = {}
    for f in faces:
        f["sky"] = []
        for p, n in zip(f["points"], f["normals"]):
            key = tuple(np.round(np.concatenate([p, n * 2]), 2))
            if key not in known:
                known[key] = shade(p[None], n[None], triangles, ground, rays=200)[0]
            f["sky"].append(known[key])


def between(corners, values, at):
    """Values at the corners of a face, spread over it as the graphics card does it: triangle by triangle."""
    out = None
    for n in range(1, len(corners) - 1):
        a, b, c = corners[0], corners[n], corners[n + 1]
        area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        d = at - a
        u = (d[..., 0] * (c[1] - a[1]) - d[..., 1] * (c[0] - a[0])) / area
        v = ((b[0] - a[0]) * d[..., 1] - (b[1] - a[1]) * d[..., 0]) / area
        u, v = u.clip(0, 1), v.clip(0, 1)
        value = values[0] + (values[n] - values[0]) * u + (values[n + 1] - values[0]) * v
        out = value if out is None else np.where(first, out, value)
        first = (c[0] - a[0]) * d[..., 1] - (c[1] - a[1]) * d[..., 0] <= 0 if area > 0 else (c[0] - a[0]) * d[..., 1] - (c[1] - a[1]) * d[..., 0] >= 0
    return out.clip(min(values), max(values))


def build(model, out, ground=True, larger=1.0):
    """larger: a small thing is painted as if it were so many times its size, so that panels, rivets and dirt fit it."""
    side = model.size
    for f in model.faces:
        f["points"] = f["points"] * larger
    for f in model.faces:
        p = f["points"]
        f["u"] = unit(p[1] - p[0]) if abs(f["flat"][1]) < 0.9 or len(p) == 4 else np.array([1.0, 0, 0])
        if abs(f["flat"][1]) < 0.9:
            f["u"] = unit(np.cross(UP, f["flat"]))
        f["v"] = np.cross(f["flat"], f["u"])
        f["flatplace"] = np.stack([p @ f["u"], p @ f["v"]], 1)
        f["low"], f["span"] = f["flatplace"].min(0), np.ptp(f["flatplace"], 0)
    area = sum(float(np.prod(f["span"] + 0.1)) * f["finer"] ** 2 for f in model.faces)
    density = side / np.sqrt(area) * 0.98
    while True:
        sizes = [tuple(int(np.ceil(max(3, s * density * f["finer"]))) + 4 for s in f["span"]) for f in model.faces]
        spots = pack(sizes, side)
        if spots:
            break
        density *= 0.97
    triangles = np.concatenate([[(f["points"][0], f["points"][n], f["points"][n + 1]) for n in range(1, len(f["points"]) - 1)] for f in model.faces if f["fine"] < 2 and (f["levels"] is None or 0 in f["levels"])])
    smooth_shade([f for f in model.faces if f["soft"]], triangles, ground)
    colour, detail = np.zeros((side, side, 4)), np.zeros((side, side, 4))
    detail[..., :3] = (0.5, 0.5, 0.8)
    for f, (w, h), (x, y) in zip(model.faces, sizes, spots):
        f["origin"], f["scale"] = np.array([x + 2, y + 2], float), density * f["finer"]
        rows, columns = np.mgrid[0:h, 0:w]
        a, b = (columns - 1.5) / f["scale"], (h - 4 - rows + 1.5) / f["scale"]    # b goes up, rows go down
        flat = np.stack([a, b], -1) + f["low"]
        s = Spot()
        s.P = f["u"] * flat[..., :1] + f["v"] * flat[..., 1:] + f["flat"] * (f["points"][0] @ f["flat"])
        s.a, s.b, (s.wide, s.high), s.N = a - f["span"][0] / 2, b, f["span"], f["flat"]
        s.edge = np.full(a.shape, 9.0)
        corners = f["flatplace"]
        for n in range(len(corners)):
            c, d = corners[n], corners[(n + 1) % len(corners)]
            along = unit(d - c)
            s.edge = np.minimum(s.edge, np.maximum(0, (flat - c) @ np.array([-along[1], along[0]])))
        if f["material"] in ("missile",) or not np.allclose(f["normals"], f["flat"]):
            s.edge = np.minimum(b, s.high - b).clip(0)              # round things have no edges along their length
        rgb, rough, metal, glow, bump = (f["material"] if callable(f["material"]) else getattr(Paint, f["material"]))(s)
        # Shade is soft, so a few points for each face are enough.
        many = [max(2, min(12, int(np.ceil(e / 0.7)) + 1)) for e in f["span"]]
        ga, gb = np.meshgrid(np.linspace(0.04, 0.96, many[0]) * f["span"][0], np.linspace(0.04, 0.96, many[1]) * f["span"][1])
        points = f["u"] * (ga + f["low"][0]).reshape(-1, 1) + f["v"] * (gb + f["low"][1]).reshape(-1, 1) + f["flat"] * (f["points"][0] @ f["flat"])
        if f["soft"]:
            sky = between(corners, f["sky"], flat)
        else:
            sky = shade(points, np.repeat(f["flat"][None], len(points), 0), triangles, ground).reshape(ga.shape)
            sky = np.asarray(Image.fromarray(sky[::-1].astype("f4")).resize((w, h), Image.BICUBIC)).clip(0, 1)
        light = np.where(np.asarray(glow) > 0.1, 1.0, 0.30 + 0.75 * sky)
        patch = np.zeros((h, w, 4))
        patch[..., :3], patch[..., 3] = np.asarray(rgb) * light[..., None], glow
        colour[y:y + h, x:x + w] = patch
        bump = np.broadcast_to(np.asarray(bump, float), (h, w)) * f["scale"]
        dy, dx = np.gradient(bump)
        normal = np.stack([-dx, dy, np.ones_like(dx)], -1)
        normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
        patch = np.zeros((h, w, 4))
        patch[..., 0], patch[..., 1], patch[..., 2], patch[..., 3] = normal[..., 0] * 0.5 + 0.5, normal[..., 1] * 0.5 + 0.5, rough, metal
        detail[y:y + h, x:x + w] = patch
    levels = []
    for level in range(4):
        place, normal, uv, extra, index, start = [], [], [], [], [], 0
        for f in model.faces:
            if f["fine"] > 0 and level > 2 - f["fine"] or f["levels"] is not None and level not in f["levels"]:
                continue
            k = len(f["points"])
            spot = (f["flatplace"] - f["low"]) * f["scale"]
            high = np.ceil(max(3, f["span"][1] * f["scale"]))
            place.append(f["points"] / larger)
            normal.append(f["normals"])
            uv.append((f["origin"] + np.stack([spot[:, 0], high - spot[:, 1]], 1)) / side)
            extra.append(np.repeat([[f["part"], float(f["material"] == "team")]], k, 0))
            index.append(np.array([(0, n + 1, n) for n in range(1, k - 1)])[:, [0, 2, 1]].reshape(-1) + start)
            start += k
        levels.append((level, [np.concatenate(place).astype("<f4"), np.concatenate(normal).astype("<f4"), np.concatenate(uv).astype("<f4"), np.concatenate(extra).astype("<f4"), np.concatenate(index).astype("<u4")]))
    out.parent.mkdir(parents=True, exist_ok=True)
    write_glb(out.with_suffix(".glb"), levels, True)
    byte = lambda p: (np.clip(p, 0, 1) * 255 + 0.5).astype("u1")
    save(out.with_name(out.name + "_colour.webp"), byte(colour))
    save(out.with_name(out.name + "_detail.webp"), byte(detail), 95)
    print(f"{out.name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels) + f", {density * larger:.0f} points a m")


def main():
    import shapes
    quick = "--quick" in sys.argv    # a rough texture, for a first look at the shape
    wanted = [a for a in sys.argv[1:] if a != "--quick"]
    for file in sorted((Path(__file__).parent / "models").glob("*.py")):
        if file.stem == "forts":
            continue    # the walls of the forts are scenery, and that file is a program of its own
        spec = importlib.util.spec_from_file_location(file.stem, file)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        for name, (make, folder, *larger) in getattr(module, "MODELS", {}).items():  # some files only have paints
            if not wanted or name in wanted:
                model = make()
                if hasattr(model, "build"):
                    model.build(OUT / folder / name, quick)    # soldiers put themselves together
                elif isinstance(model, shapes.Fine):
                    shapes.build(model, OUT / folder / name, folder != "powers", *larger, quick=quick)
                else:
                    build(model, OUT / folder / name, folder != "powers", *larger)
    write_import_settings()


if __name__ == "__main__":
    main()
