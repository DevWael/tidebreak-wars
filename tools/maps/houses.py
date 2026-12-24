#!/usr/bin/env python3
"""
Builds what people have built in the Nile Delta: houses, flats, a mosque, a pigeon tower, a sailing boat, reeds and the
pieces of a stone bridge. Every model has four levels of detail (level 1 is what the game mostly draws) and its own skin.

    houses.py                                   all models
    houses.py house-a mosque                    only these
    houses.py [names] --sheet picture.png       also draws them, from the game's angle and from the side
    houses.py [names] --sheet picture.png --level 3 --only-sheet

How it works: a model is a list of flat panels, measured in metres, and of faces that show a part of a panel. Panels are
painted here (colour, height, roughness), packed into one picture, and darkened where little of the sky can be seen.
"""
import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))
from pack_models import read, read_glb, write_glb  # noqa: E402

OUT = ROOT / "game/assets/scenery"
GUTTER = 4  # points around each panel, so that small versions of the picture do not mix the panels

# Colours that the sun has bleached.
OCHRE, PINK, WHITE, BLUE = (190, 164, 126), (180, 145, 127), (214, 207, 192), (160, 177, 178)
BRICK, MORTAR, CONCRETE, DUST = (150, 100, 78), (160, 146, 128), (152, 146, 136), (190, 170, 138)
CEMENT, WOOD, DARK, IRON = (170, 158, 138), (122, 94, 66), (44, 40, 38), (62, 66, 64)
STONE, SAND, SOOT = (214, 206, 188), (190, 160, 116), (74, 66, 58)
GREEN, STRAW = (98, 116, 92), (168, 149, 112)


# ---------------------------------------------------------------- painting

class Skin:
    """A panel while it is painted. x goes right and y goes down, in metres."""

    def __init__(self, w, h, px, seed, wrap):
        self.w, self.h, self.px, self.wrap, self.dice = w, h, px, wrap, np.random.default_rng(seed)
        self.sand = np.random.default_rng(seed + 1)
        self.nx, self.ny = max(2, round(w * px)), max(2, round(h * px))
        self.x, self.y = (np.arange(self.nx) + 0.5)[None, :] * w / self.nx, (np.arange(self.ny) + 0.5)[:, None] * h / self.ny
        self.c = np.full((self.ny, self.nx, 3), 128.0)
        self.up, self.r, self.m = np.zeros((self.ny, self.nx)), np.full((self.ny, self.nx), 0.9), np.zeros((self.ny, self.nx))

    def noise(self, sx, sy=None):
        """Smooth hills and hollows of a size in metres, about -1 to 1. The same at every resolution."""
        sy = sy or sx
        gx, gy = max(3, round(self.w / sx)), max(3, round(self.h / sy) + 3)
        grid = self.dice.normal(size=(gy, gx))  # drawn even if it is too fine to see, so that all resolutions get the same dice
        if max(sx, sy) * self.px < 1.2:
            return np.zeros((self.ny, self.nx))
        at = np.broadcast_arrays(self.y / self.h * (gy - 3) + 1, self.x / self.w * gx)
        return nd.map_coordinates(grid, at, order=3, mode="grid-wrap") * 0.8

    def rough(self, size, times=4):
        total, share = 0, 1.0
        for _ in range(times):
            total, share, size = total + share * self.noise(size), share * 0.6, size / 2
        return total

    def grain(self):
        return self.sand.normal(size=(self.ny, self.nx))

    def area(self, x0, y0, x1, y1, soft=0.0, ragged=0.0):
        """1 inside a rectangle. Its edge may be soft or ragged."""
        soft = max(soft, 0.7 / self.px)
        inside = np.minimum(np.minimum(self.x - x0, x1 - self.x), np.minimum(self.y - y0, y1 - self.y))
        if ragged:
            inside = inside + ragged * self.rough(ragged * 4, 3)
        return np.clip(inside / soft + 0.5, 0, 1)

    def spot(self, x, y, radius, soft=0.3, ragged=0.35):
        far = np.hypot(self.x - x, self.y - y) / radius + (ragged * self.rough(radius, 3) if ragged else 0)
        return np.clip((1 - far) / soft + 0.5, 0, 1)

    def put(self, mask, colour, amount=1.0):
        self.c += (np.array(colour, float) - self.c) * (np.asarray(mask) * amount)[..., None]

    def times(self, factor):
        self.c *= np.asarray(factor)[..., None] if np.ndim(factor) else factor

    def fill(self, colour, uneven=0.06, size=1.6):
        self.c[:] = colour
        self.times(1 + uneven * self.rough(size, 5) + 0.02 * self.grain())

    def streaks(self, x0, x1, y, long, dark=0.3, colour=SOOT, fine=0.12):
        """Dirt that rain has washed down from y."""
        run = np.clip(self.noise(fine, long * 1.3) * 1.1 + 0.4 * self.noise(fine * 4, long) + 0.1, 0, 1)
        fade = np.clip(1 - (self.y - y) / (long * (0.75 + 0.5 * self.noise(0.35, 50))), 0, 1) * (self.y > y)
        self.put(run * fade * self.area(x0, -9, x1, 99, 0.1), colour, dark)

    def bricks(self, mask=1.0, tone=BRICK, long=0.34, high=0.135, joint=MORTAR):
        row = np.floor(self.y / high)
        col = np.floor(self.x / long + 0.5 * (row % 2))
        some = np.sin(row * 127.1 + (col % 97) * 311.7) * 43758.5453
        some = some - np.floor(some)
        c = np.array(tone) * (0.80 + 0.36 * some[..., None]) + np.array([10, 2, -4]) * (np.sin(some * 40)[..., None])
        near_y, near_x = np.abs(self.y / high - row - 0.5) * high, np.abs(self.x / long + 0.5 * (row % 2) - col - 0.5) * long
        gap = np.clip((np.maximum(near_y - high / 2, near_x - long / 2) + 0.022) * self.px + 0.3, 0, 1)
        c = c + (np.array(joint) * 0.86 - c) * (0.62 * gap[..., None])
        c = c * (1 + 0.07 * self.rough(1.5, 3))[..., None]
        self.c += (c - self.c) * np.broadcast_to(np.asarray(mask), gap.shape)[..., None]
        self.up -= 0.012 * gap * mask

    def blocks(self, long, high, tones, joint=0.80, mask=1.0, y0=0.0):
        """Courses of cut stone. The tones take turns from course to course."""
        row = np.floor((self.y - y0) / high)
        col = np.floor(self.x / long + 0.5 * (row % 2))
        some = np.sin(row * 97.1 + (col % max(1, round(self.w / long))) * 211.7) * 43758.5453
        some = some - np.floor(some)
        c = np.array(tones, float)[(row % len(tones)).astype(int)] * (0.93 + 0.13 * some[..., None]) if len(tones) > 1 else np.array(tones[0], float) * (0.90 + 0.18 * some[..., None])
        near_y, near_x = np.abs((self.y - y0) / high - row - 0.5) * high, np.abs(self.x / long + 0.5 * (row % 2) - col - 0.5) * long
        gap = np.clip((np.maximum(near_y - high / 2, near_x - long / 2) + 0.03) * self.px * 0.8, 0, 1)
        c = c * (1 - (1 - joint) * gap)[..., None] * (1 + 0.05 * self.rough(1.2, 4))[..., None]
        self.c += (c - self.c) * np.broadcast_to(np.asarray(mask), gap.shape)[..., None]
        self.up -= 0.02 * gap * mask

    def peel(self, area, much=0.0):
        """Plaster has come off and shows the bricks."""
        hole = np.clip((self.rough(0.9, 5) + 0.35 * self.noise(0.18) + much - 0.25 - 2 * (1 - area)) * 5, 0, 1)
        rim = np.clip(nd.gaussian_filter(hole, 0.05 * self.px) * 2, 0, 1) - hole
        self.put(np.clip(rim, 0, 1), (206, 192, 168), 0.5)
        self.bricks(hole)
        self.put(hole * np.clip(self.noise(0.4) + 0.5, 0, 1), DUST, 0.5)
        self.up -= 0.018 * hole

    def ground_dirt(self, y, high=0.9):
        """Damp and dust that climb up a wall from the ground at y."""
        climb = np.clip(1 - (y - self.y) / (high * (1 + 0.45 * self.noise(0.9, 50) + 0.2 * self.noise(0.25, 50))), 0, 1)
        self.put(climb ** 0.7, (138, 116, 90), 0.62)

    def hole(self, x, y, w, h, colour=DARK, deep=0.14):
        a = self.area(x - w / 2, y, x + w / 2, y + h)
        self.put(a, colour)
        self.up -= deep * a
        self.r += (0.35 - self.r) * a * (deep > 0.1)
        return a

    def window(self, x, y, w, h, kind="open", frame=GREEN, trim=None):
        """x is the middle and y the upper edge."""
        frame = np.array(frame) * self.dice.uniform(0.88, 1.12)
        if trim is not None:
            self.put(self.area(x - w / 2 - 0.13, y - 0.13, x + w / 2 + 0.13, y + h + 0.1), trim)
        if kind == "shut" or kind == "half":
            self.hole(x, y, w, h, frame, 0.06)
            slats = 0.80 + 0.26 * (np.sin(self.y * 2 * np.pi / 0.17) > -0.2)
            inside = self.area(x - w / 2 + 0.06, y + 0.06, x + w / 2 - 0.06, y + h - 0.06)
            self.times(1 + (slats * (1 + 0.1 * self.noise(0.25)) - 1) * inside)
            self.put(self.area(x - 0.035, y, x + 0.035, y + h), frame * 0.62)
            if kind == "half":
                self.hole(x + w / 4, y + 0.05, w / 2 - 0.05, h - 0.05, (50, 47, 44))
        elif kind == "door":
            self.hole(x, y, w, h, frame * 0.92, 0.16)
            for n in range(4):
                self.put(self.area(x - w / 2 + 0.12, y + h * (0.06 + 0.24 * n), x + w / 2 - 0.12, y + h * (0.24 + 0.24 * n)), frame * 1.12)
            self.put(self.area(x - 0.02, y, x + 0.02, y + h), frame * 0.5)
        else:
            self.hole(x, y, w, h, (52, 54, 54))
            pane = self.area(x - w / 2 + 0.07, y + 0.07, x + w / 2 - 0.07, y + h - 0.07)
            self.put(pane * np.clip((self.y - y) / h - 0.3 + 0.3 * self.noise(0.7), 0, 1), (112, 116, 112), 0.65)
            self.put(self.area(x - 0.04, y, x + 0.04, y + h) + self.area(x - w / 2, y + h * 0.35, x + w / 2, y + h * 0.35 + 0.06), frame, 0.9)
        # The wall is thick: shade below its upper edge, a pale sill with a stain below it.
        self.times(1 - 0.55 * self.area(x - w / 2, y, x + w / 2, y + 0.24, 0.12) - 0.25 * self.area(x - w / 2, y, x - w / 2 + 0.12, y + h, 0.08))
        if kind != "door":
            self.put(self.area(x - w / 2 - 0.1, y + h, x + w / 2 + 0.1, y + h + 0.09), (208, 198, 178))
            self.times(1 - 0.25 * self.area(x - w / 2 - 0.1, y + h + 0.09, x + w / 2 + 0.1, y + h + 0.2, 0.08))
            self.streaks(x - w / 2 - 0.05, x + w / 2 + 0.05, y + h + 0.1, 1.0, 0.38)

    def cloth(self, x, y, w, h, colours, turn=False, wide=0.22):
        """A mat or a rug with stripes, lying flat."""
        a = self.area(x - w / 2, y - h / 2, x + w / 2, y + h / 2, 0, 0.02)
        self.times(1 - 0.35 * self.area(x - w / 2 - 0.06, y - h / 2 - 0.02, x + w / 2 + 0.14, y + h / 2 + 0.16, 0.12))
        along = (self.y - y if turn else self.x - x) + 100
        band = np.floor(along / wide).astype(int) % len(colours)
        c = np.array(colours, float)[np.broadcast_to(band, a.shape)] * (1 + 0.10 * self.rough(0.6, 3))[..., None]
        self.c += (c - self.c) * a[..., None]
        self.put(a * np.clip(self.noise(0.9) * 0.7 + 0.2, 0, 1), DUST, 0.5)

    def heap(self, x, y, w, h, colour, thick=0.05):
        """Grain, dates or peppers spread out to dry."""
        a = self.area(x - w / 2, y - h / 2, x + w / 2, y + h / 2, 0.1, 0.10)
        c = np.array(colour, float) * (1 + 0.16 * self.grain() + 0.10 * self.rough(0.4, 3))[..., None]
        self.c += (c - self.c) * (a * np.clip(0.8 + 0.4 * self.noise(0.3), 0, 1))[..., None]
        self.up += thick * a

    def roof(self, colour=CEMENT, seam=2.5):
        """A flat roof of cement, on which dust, sun and rain have worked for years."""
        self.fill(colour, 0.05, 2.5)
        self.put(np.clip(self.rough(3.5, 4) * 0.7, 0, 1), (146, 134, 118), 0.55)
        for n in range(1, 9):
            for line, high in ((np.abs(self.x - n * seam + 0.03 * self.noise(0.8)), 1), (np.abs(self.y - n * seam + 0.03 * self.noise(0.8)), 1)):
                self.times(1 - 0.17 * np.clip(1.2 - line * self.px * 0.7, 0, 1))
        # New cement over an old crack, and a dark coat against the rain that has worn away.
        for _ in range(3):
            x, y = self.dice.uniform(0.15, 0.85) * self.w, self.dice.uniform(0.15, 0.85) * self.h
            w, h = self.dice.uniform(0.5, 1.5, 2)
            self.put(self.area(x - w, y - h, x + w, y + h, 0.05, 0.12), self.dice.choice([(190, 180, 162), (140, 134, 126), (160, 142, 118)]), 0.5)
        for _ in range(4):
            x, y, r = self.dice.uniform(0.1, 0.9) * self.w, self.dice.uniform(0.1, 0.9) * self.h, self.dice.uniform(0.5, 1.3)
            self.put(self.spot(x, y, r, 0.6), (112, 102, 90), 0.42)
            self.put(self.spot(x, y, r * 1.08, 0.12) - self.spot(x, y, r * 0.95, 0.12), (202, 190, 166), 0.3)
        edge = np.minimum(np.minimum(self.x, self.w - self.x), np.minimum(self.y, self.h - self.y))
        self.put(np.clip(1.15 - edge / (0.75 + 0.5 * self.noise(1.2)).clip(0.2), 0, 1), DUST, 0.75)
        self.put(np.clip(self.rough(1.8, 5) - 0.35, 0, 1), (206, 188, 156), 0.6)
        self.up += 0.012 * self.rough(0.5, 3)


# ---------------------------------------------------------------- building

def turning(angle, axis="y"):
    c, s = np.cos(angle), np.sin(angle)
    return np.array({"y": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "x": [[1, 0, 0], [0, c, -s], [0, s, c]], "z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])


class Model:
    def __init__(self, name, size, seed):
        self.name, self.size, self.seed = name, size, seed
        self.panels, self.faces, self.base, self.where = {}, [], np.eye(3), np.zeros(3)
        self.repeats, self.deep = False, 0.40

    def skin(self, name, w, h, paint, dense=1.0, wrap=False):
        self.panels[name] = [w, h, paint, dense, wrap]

    def at(self, x=0.0, y=0.0, z=0.0, turn=0.0, tip=0.0, roll=0.0):
        """What follows in the with block is built at this place."""
        model = self

        class Place:
            def __enter__(self):
                self.old = model.base, model.where
                model.where = model.base @ np.array([x, y, z], float) + model.where
                model.base = model.base @ turning(turn) @ turning(tip, "x") @ turning(roll, "z")

            def __exit__(self, *_):
                model.base, model.where = self.old
        return Place()

    def face(self, points, panel, uv, l="0123", normals=None):
        """Three or four corners, against the clock when seen from outside, and what they show of the panel in metres."""
        p = np.array(points, float) @ self.base.T + self.where
        if normals is None:
            n = np.cross(p[1] - p[0], p[2] - p[0])
            if np.linalg.norm(n) < 1e-9 and len(p) == 4:
                n = np.cross(p[2] - p[0], p[3] - p[0])
            n = np.tile(n / max(1e-12, np.linalg.norm(n)), (len(p), 1))
        else:
            n = np.array(normals, float) @ self.base.T
            lost = np.linalg.norm(n, axis=1) < 0.5  # where a sheet closes to a point, its slope says nothing
            if lost.any():
                flat = [np.cross(p[b] - p[a], p[c] - p[a]) for a, b, c in ((0, 1, 2), (0, 2, 3))[:len(p) - 2]]
                n[lost] = max(flat, key=np.linalg.norm) / max(np.linalg.norm(f) for f in flat)
        uv = np.array(uv, float)
        if normals is not None and np.cross(p[1] - p[0], p[2] - p[0]) @ n.sum(0) < -1e-9:
            p, n, uv = p[::-1], n[::-1], uv[::-1]  # the engine takes the order of the corners for the front
        w, h = self.panels[panel][:2]
        assert uv.min() > -0.03 and uv[:, 0].max() < w + 0.03 and uv[:, 1].max() < h + 0.03, (self.name, panel, (w, h), uv.tolist())
        for corner in ([0, 1, 2], [0, 2, 3])[:len(p) - 2]:
            if np.linalg.norm(np.cross(p[corner[1]] - p[corner[0]], p[corner[2]] - p[corner[0]])) > 1e-6:
                self.faces.append((l, p[corner], n[corner], panel, uv[corner]))

    def all_of(self, panel):
        w, h = self.panels[panel][:2]
        return [(0, h), (w, h), (w, 0), (0, 0)]

    def wall(self, x0, x1, y0, y1, z, panel, u=0.0, v=0.0, l="0123"):
        """An upright face that looks along z."""
        self.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], panel, [(u, v + y1 - y0), (u + x1 - x0, v + y1 - y0), (u + x1 - x0, v), (u, v)], l)

    def flat(self, x0, x1, z0, z1, y, panel, u=0.0, v=0.0, l="0123"):
        self.face([(x0, y, z1), (x1, y, z1), (x1, y, z0), (x0, y, z0)], panel, [(u, v + z1 - z0), (u + x1 - x0, v + z1 - z0), (u + x1 - x0, v), (u, v)], l)

    def box(self, x0, x1, y0, y1, z0, z1, side, top=None, l="0123", without="b", taper=0.0):
        """Each side shows the whole panel. Sides: f r k l (front, right, back, left), t top, b bottom."""
        a, b, c, d = (x0, x1, z0, z1)
        t = taper
        low, high = [(a, y0, d), (b, y0, d), (b, y0, c), (a, y0, c)], [(a + t, y1, d - t), (b - t, y1, d - t), (b - t, y1, c + t), (a + t, y1, c + t)]
        for n, key in enumerate("frkl"):
            if key not in without:
                m = (n + 1) % 4
                self.face([low[n], low[m], high[m], high[n]], side, self.all_of(side), l)
        if "t" not in without:
            self.face(high, top or side, self.all_of(top or side), l)
        if "b" not in without:
            self.face([low[3], low[2], low[1], low[0]], side, self.all_of(side), l)

    def grid(self, p, panel, l="0123", part=(0, 0, 1, 1), normals=None, show=None):
        """A bent sheet: p[i][j] with i to the right and j down. show: what each point shows, else the panel is spread."""
        p = np.array(p, float)
        w, h = self.panels[panel][:2]
        if normals is None:
            du, dv = np.gradient(p, axis=0), np.gradient(p, axis=1)
            normals = np.cross(du, -dv)
            normals /= np.linalg.norm(normals, axis=2, keepdims=True).clip(1e-9)
        n, k = p.shape[:2]
        u, v = (part[0] + (part[2] - part[0]) * np.arange(n) / (n - 1)) * w, (part[1] + (part[3] - part[1]) * np.arange(k) / (k - 1)) * h
        for i in range(n - 1):
            for j in range(k - 1):
                q = [(i, j + 1), (i + 1, j + 1), (i + 1, j), (i, j)]
                self.face([p[a] for a in q], panel, [(u[a], v[b]) if show is None else show[a, b] for a, b in q], l, [normals[a] for a in q])

    def turned(self, profile, sides, panel, l="0123", part=(0, 0, 1, 1), smooth=True, start=0.0):
        """Something round about the y axis. The profile is a list of (radius, height) from bottom to top."""
        profile = np.array(profile, float)[::-1]
        a = start + np.arange(sides + 1) * 2 * np.pi / sides
        p = np.stack([np.outer(np.sin(a), profile[:, 0]), np.tile(profile[:, 1], (sides + 1, 1)), np.outer(np.cos(a), profile[:, 0])], 2)
        if smooth:
            d = np.gradient(profile, axis=0) if len(profile) > 2 else np.tile(profile[1] - profile[0], (2, 1))
            out, up = -d[:, 1], d[:, 0]
            size = np.hypot(out, up).clip(1e-9)
            normals = np.stack([np.outer(np.sin(a), out / size), np.tile(up / size, (sides + 1, 1)), np.outer(np.cos(a), out / size)], 2)
        w, h = self.panels[panel][:2]
        long = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(profile, axis=0).T))])
        u, v = (part[0] + (part[2] - part[0]) * np.arange(sides + 1) / sides) * w, (part[1] + (part[3] - part[1]) * long / long[-1]) * h
        if smooth:
            self.grid(p, panel, l, part, normals, np.stack(np.meshgrid(u, v, indexing="ij"), 2))
            return
        for i in range(sides):
            for j in range(len(profile) - 1):
                q = [(i, j + 1), (i + 1, j + 1), (i + 1, j), (i, j)]
                self.face([p[c] for c in q], panel, [(u[c], v[d]) for c, d in q], l)

    def lid(self, radius, y, sides, panel, l="0123", start=0.0):
        w, h = self.panels[panel][:2]
        a = start + np.arange(sides) * 2 * np.pi / sides
        p = np.stack([np.sin(a) * radius, np.full(sides, y), np.cos(a) * radius], 1)
        uv = np.stack([(0.5 + 0.5 * np.sin(a)) * w, (0.5 + 0.5 * np.cos(a)) * h], 1)
        for n in range(1, sides - 1):
            self.face([p[0], p[n], p[n + 1]], panel, uv[[0, n, n + 1]], l)

    def bar(self, a, b, thick, panel, l="0123", sides=3, thin=None):
        """A pole or a rope between two places."""
        a, b = np.array(a, float), np.array(b, float)
        way = b - a
        side = np.cross(way, [0.3, 1, 0.2] if abs(way[1]) < 0.9 * np.linalg.norm(way) else [1, 0.1, 0.3])
        side /= np.linalg.norm(side)
        up = np.cross(side, way / np.linalg.norm(way))
        thin = thick if thin is None else thin
        if sides == 2:  # only a strip; it can be seen from both sides
            self.face([a - side * thick / 2, a + side * thick / 2, b + side * thin / 2, b - side * thin / 2], panel, self.all_of(panel), l)
            return
        w, h = self.panels[panel][:2]
        for n in range(sides):
            r = [side * np.cos(t) + up * np.sin(t) for t in (n * 2 * np.pi / sides, (n + 1) * 2 * np.pi / sides)]
            u = w * n / sides, w * (n + 1) / sides
            self.face([a + r[1] * thick / 2, a + r[0] * thick / 2, b + r[0] * thin / 2, b + r[1] * thin / 2], panel, [(u[1], h), (u[0], h), (u[0], 0), (u[1], 0)], l, [r[1], r[0], r[0], r[1]])

    # ---- the picture

    def paint(self):
        """Packs the panels as large as they fit, paints them, and returns the picture and where each panel is."""
        names = sorted(self.panels, key=lambda n: -self.panels[n][1] * self.panels[n][3])

        def pack(px):
            sky, where = np.zeros(self.size, int), {}
            for name in names:
                w, h, _, dense, _ = self.panels[name]
                a, b = max(2, round(w * px * dense)) + 2 * GUTTER, max(2, round(h * px * dense)) + 2 * GUTTER
                if a > self.size:
                    return None
                tops = np.array([sky[x:x + a].max() for x in range(0, self.size - a + 1, 4)])
                x = int(tops.argmin()) * 4
                if tops.min() + b > self.size:
                    return None
                where[name] = (x + GUTTER, int(tops.min()) + GUTTER, a - 2 * GUTTER, b - 2 * GUTTER)
                sky[x:x + a] = tops.min() + b
            return where
        low, high = 0.5, 400.0
        for _ in range(16):
            px = (low * high) ** 0.5
            low, high = (px, high) if pack(px) else (low, px)
        where = pack(low)
        self.px = low
        colour, detail = np.full((self.size, self.size, 3), 128.0), np.full((self.size, self.size, 4), 0.5)
        for n, name in enumerate(self.panels):
            w, h, paint, dense, wrap = self.panels[name]
            s = Skin(w, h, low * dense, self.seed * 100 + n if not wrap else 7, wrap)
            paint(s)
            x, y, a, b = where[name]
            assert (s.nx, s.ny) == (a, b), (name, s.nx, s.ny, a, b)
            pad = lambda t: np.pad(np.pad(t, [(GUTTER, GUTTER), (0, 0)] + [(0, 0)] * (t.ndim - 2), "edge"), [(0, 0), (GUTTER, GUTTER)] + [(0, 0)] * (t.ndim - 2), "wrap" if wrap else "edge")
            up = pad(s.up) * s.px
            dy, dx = np.gradient(nd.gaussian_filter(up, 0.5))
            dx, dy = np.clip(dx, -1.6, 1.6), np.clip(dy, -1.6, 1.6)
            size = np.sqrt(dx * dx + dy * dy + 1)
            put = np.s_[y - GUTTER:y + b + GUTTER, x - GUTTER:x + a + GUTTER]
            colour[put] = pad(s.c)
            detail[put] = np.dstack([-dx / size * 0.5 + 0.5, dy / size * 0.5 + 0.5, pad(s.r), pad(s.m)])
        return colour, detail, where

    def level(self, n):
        chosen = [f for f in self.faces if str(n) in f[0]]
        return np.array([f[1] for f in chosen]), np.array([f[2] for f in chosen]), [f[3] for f in chosen], np.array([f[4] for f in chosen])

    def on_picture(self, panels, uv, where):
        box, size = np.array([where[p] for p in panels], float)[:, None], np.array([self.panels[p][:2] for p in panels], float)[:, None]
        return box[..., :2] + uv / size * box[..., 2:]

    def write(self):
        colour, detail, where = self.paint()
        shade = daylight(self, where)
        colour = np.clip(colour * (self.deep + (1 - self.deep) * shade)[..., None], 0, 255)
        levels = []
        for n in range(4):
            p, normal, panels, uv = self.level(n)
            uv = self.on_picture(panels, uv, where) / self.size
            corners = np.concatenate([p, normal, uv], 2).reshape(-1, 8)
            _, first, same = np.unique(np.round(corners, 5), axis=0, return_index=True, return_inverse=True)
            c = corners[first].astype("<f4")
            levels.append((n, (c[:, :3].copy(), c[:, 3:6].copy(), c[:, 6:].copy(), np.zeros((len(c), 2), "<f4"), same.reshape(-1).astype("<u4"))))
        write_glb(OUT / f"{self.name}.glb", levels, False)
        nothing = np.zeros((self.size, self.size))
        Image.fromarray(np.dstack([colour, nothing]).astype("u1")).save(OUT / f"{self.name}_colour.webp", quality=90, method=4, exact=True)
        Image.fromarray((np.clip(detail, 0, 1) * 255).round().astype("u1")).save(OUT / f"{self.name}_detail.webp", quality=90, method=4, exact=True)
        print(f"{self.name}: triangles {[len(m[4]) // 3 for _, m in levels]}, {self.px:.0f} points per metre", flush=True)


# ---------------------------------------------------------------- light

def raster(xy, depth, w, h):
    """Which triangle is seen at each point, how near it is, and where in the triangle. Larger depth is nearer."""
    best, which, inside = np.full((h, w), -1e9), np.full((h, w), -1), np.zeros((h, w, 3), "f4")
    for t in range(len(xy)):
        (ax, ay), (bx, by), (cx, cy) = xy[t]
        x0, x1 = max(0, int(min(ax, bx, cx))), min(w, int(max(ax, bx, cx)) + 2)
        y0, y1 = max(0, int(min(ay, by, cy))), min(h, int(max(ay, by, cy)) + 2)
        size = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax)
        if x0 >= x1 or y0 >= y1 or abs(size) < 1e-9:
            continue
        x, y = np.arange(x0, x1)[None] + 0.5, np.arange(y0, y1)[:, None] + 0.5
        b = ((x - ax) * (cy - ay) - (y - ay) * (cx - ax)) / size
        c = ((bx - ax) * (y - ay) - (by - ay) * (x - ax)) / size
        a = 1 - b - c
        z = a * depth[t, 0] + b * depth[t, 1] + c * depth[t, 2]
        view = np.s_[y0:y1, x0:x1]
        ok = (a >= -1e-4) & (b >= -1e-4) & (c >= -1e-4) & (z > best[view])
        if ok.any():
            best[view][ok], which[view][ok] = z[ok], t
            inside[view][ok] = np.stack([a[ok], b[ok], c[ok]], 1)
    return best, which, inside


def looking(way):
    """Right, up and towards the eye, for somebody who looks at the model from this direction."""
    way = np.array(way, float) / np.linalg.norm(way)
    right = np.cross([0, 1, 0], way) if abs(way[1]) < 0.999 else np.array([1.0, 0, 0])
    right /= np.linalg.norm(right)
    return np.stack([right, np.cross(way, right), way])


def daylight(model, where):
    """How much of the sky each point of the picture sees, 0 to 1. Measured on level 1."""
    step = model.size // 256
    n = model.size // step
    p, normal, panels, uv = model.level(1)
    at = model.on_picture(panels, uv, where) / step
    _, which, inside = raster(at, np.zeros((len(at), 3)), n, n)
    # The first face that shows a part of the picture decides; others share its light.
    seen = which >= 0
    t = which[seen]
    place, way = (inside[seen][:, :, None] * p[t]).sum(1), (inside[seen][:, :, None] * normal[t]).sum(1)
    way /= np.linalg.norm(way, axis=1, keepdims=True).clip(1e-9)
    around = np.concatenate([p, p + [8, 0, 0], p - [8, 0, 0]]) if model.repeats else p
    k = np.arange(60) + 0.5
    high = 1 - 1.22 * k / 60
    turn = np.pi * (1 + 5 ** 0.5) * k
    sky = np.stack([np.cos(turn) * np.sqrt(1 - high ** 2), high, np.sin(turn) * np.sqrt(1 - high ** 2)], 1)
    light, most = np.zeros(len(place)), np.zeros(len(place))
    for d in sky:
        axes = looking(d)
        q, s = around @ axes.T, (place + way * 0.09) @ axes.T
        low = q.reshape(-1, 3).min(0)
        scale = 200 / max(np.ptp(q[..., 0]), np.ptp(q[..., 1]))
        best, _, _ = raster((q[..., :2] - low[:2]) * scale + 1, q[..., 2], 204, 204)
        x, y = ((s[:, :2] - low[:2]) * scale + 1).astype(int).clip(0, 203).T
        much = np.abs(way @ d) if model.name in ("reeds",) else np.clip(way @ d, 0, 1)
        light += much * (best[y, x] < s[:, 2] + 0.10)
        most += much
    result, weight = np.zeros((n, n)), np.zeros((n, n))
    result[seen], weight[seen] = light / most.clip(1e-6), 1
    soft = nd.gaussian_filter(result, 0.8) / nd.gaussian_filter(weight, 0.8).clip(1e-6)
    result = np.where(seen, soft, 0)
    near = nd.distance_transform_edt(~seen, return_distances=False, return_indices=True)
    result = result[near[0], near[1]]
    return nd.zoom(result, step, order=1, mode="nearest", grid_mode=True)


def sheet(names, path, level, cell=(800, 560), columns=3):
    """Draws the finished files, as a check of what the game will show."""
    rows = -(-len(names) // columns)
    page = Image.new("RGB", (cell[0] * columns, cell[1] * rows))
    for n, name in enumerate(names):
        page.paste(portrait([(name, 0, 0, 0, 0)], level, cell, name), (n % columns * cell[0], n // columns * cell[1]))
    page.save(path)


def load(name, level):
    gltf, blob = read_glb(OUT / f"{name}.glb")
    mesh = gltf["meshes"][level]["primitives"][0]
    p, n, uv = (read(gltf, blob, mesh["attributes"][a]).astype(float) for a in ("POSITION", "NORMAL", "TEXCOORD_0"))
    f = read(gltf, blob, mesh["indices"]).reshape(-1, 3).astype(int)
    return p[f], n[f], uv[f]


def look(things, level, size, way, focus=None, span=None, ground=None, sun=(-0.55, 0.80, 0.42), sharp=2):
    """One picture. things: (name, x, y, z, turn)."""
    parts, skins = [], []
    for name, x, y, z, turn in things:
        p, n, uv = load(name, level)
        r = turning(turn)
        parts.append((p @ r.T + [x, y, z], n @ r.T, uv, np.full(len(p), len(skins))))
        skins.append([np.asarray(Image.open(OUT / f"{name}_{kind}.webp").convert(mode)).astype("f4") / 255 for kind, mode in (("colour", "RGB"), ("detail", "RGBA"))])
    p, n, uv, skin = (np.concatenate(c) for c in zip(*parts))
    if ground is not None:
        big = 60
        q = np.array([[-big, ground, big], [big, ground, big], [big, ground, -big], [-big, ground, -big]], float)
        p = np.concatenate([p, q[[[0, 1, 2], [0, 2, 3]]]])
        n, uv = np.concatenate([n, np.tile([0.0, 1, 0], (2, 3, 1))]), np.concatenate([uv, np.zeros((2, 3, 2))])
        skin = np.concatenate([skin, [-1, -1]])
    w, h = size[0] * sharp, size[1] * sharp
    axes = looking(way)
    body = p[skin >= 0] @ axes.T
    low, high = body.reshape(-1, 3).min(0), body.reshape(-1, 3).max(0)
    middle = (low + high) / 2 if focus is None else np.array(focus) @ axes.T
    scale = min(w / (high[0] - low[0]), h / (high[1] - low[1])) * 0.86 if span is None else w / span
    q = p @ axes.T
    xy = np.stack([(q[..., 0] - middle[0]) * scale + w / 2, h / 2 - (q[..., 1] - middle[1]) * scale], 2)
    _, which, inside = raster(xy, q[..., 2], w, h)
    t = which.clip(0)
    place, normal, at = ((inside[..., None] * a[t]).sum(2) for a in (p, n, uv))
    # The same as the engine: a face seen from behind turns its normal round.
    e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
    det = np.where(np.abs(det) < 1e-12, 1, det)[:, None]
    right, down = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det, (e2 * d1[:, :1] - e1 * d2[:, :1]) / det
    right, down = (a / np.linalg.norm(a, axis=1, keepdims=True).clip(1e-9) for a in (right, down))
    behind = (np.cross(e1, e2) @ axes[2] < 0)[t]
    colour, bump = np.full((h, w, 3), (0.56, 0.50, 0.41)), np.full((h, w, 4), 0.5)
    if ground is not None and ground < 0:
        colour[:] = (0.30, 0.36, 0.33)
    for k, (c, d) in enumerate(skins):
        mine = (skin[t] == k) & (which >= 0)
        for target, source in ((colour, c), (bump, d)):
            u, v = at[mine][:, 0] * source.shape[1] - 0.5, at[mine][:, 1] * source.shape[0] - 0.5
            target[mine] = np.stack([nd.map_coordinates(source[..., ch], [v, u], order=1, mode="nearest") for ch in range(source.shape[2])], 1)
    normal = right[t] * (bump[..., :1] * 2 - 1) - down[t] * (bump[..., 1:2] * 2 - 1) + normal
    normal /= np.linalg.norm(normal, axis=2, keepdims=True).clip(1e-9)
    normal = np.where(behind[..., None], -normal, normal)
    sun_axes = looking(sun)
    s = p @ sun_axes.T
    m = body.reshape(-1, 3) @ axes @ sun_axes.T
    reach = max(np.ptp(m[:, 0]), np.ptp(m[:, 1])) * 1.05
    centre, dots = (m.min(0) + m.max(0)) / 2, 1100
    best, _, _ = raster((s[..., :2] - centre[:2]) / reach * dots + dots / 2, s[..., 2], dots, dots)
    e = (place + normal * 0.05) @ sun_axes.T
    lit = 0
    for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
        x, y = ((e[..., c] - centre[c]) / reach * dots + dots / 2 + o for c, o in ((0, dx), (1, dy)))
        out = (x < 0) | (y < 0) | (x >= dots) | (y >= dots)
        lit = lit + (out | (best[y.astype(int).clip(0, dots - 1), x.astype(int).clip(0, dots - 1)] < e[..., 2] + 0.08)) / 5
    facing = np.clip(normal @ sun_axes[2], 0, 1) * lit
    light = facing[..., None] * np.array([2.35, 2.2, 1.95]) + (0.55 + 0.45 * normal[..., 1:2]) * np.array([0.52, 0.62, 0.78]) + np.clip(-normal[..., 1:2], 0, 1) * [0.2, 0.17, 0.12]
    result = np.clip(colour, 0, 1) ** 2.2 * light
    result[which < 0] = (0.42, 0.50, 0.58)
    result = np.clip(result / (1 + 0.28 * result), 0, 1) ** (1 / 2.2)
    result = result.reshape(size[1], sharp, size[0], sharp, 3).mean((1, 3))
    return Image.fromarray((result * 255).astype("u1"))


def portrait(things, level, cell, title):
    ground = -5.0 if title in ("bridge-span", "bridge-pier", "bridge-end", "bridge-broken") else 0.0
    left = look(things, level, (cell[0] * 6 // 10, cell[1]), (0.5 * np.cos(0.87), np.sin(0.87), 0.87 * np.cos(0.87)), ground=ground)
    right = look(things, level, (cell[0] - left.width, cell[1]), (0.42, 0.12, 0.9), ground=ground)
    page = Image.new("RGB", cell)
    page.paste(left, (0, 0))
    page.paste(right, (left.width, 0))
    ImageDraw.Draw(page).text((8, 6), f"{title}  level {level}: {len(load(title, level)[0])} triangles", fill=(20, 20, 20))
    return page


# ---------------------------------------------------------------- parts of houses

def one(colour, uneven=0.08, size=0.4, rough=0.9, metal=0.0):
    """A panel of one worn material."""
    def paint(s):
        s.fill(colour, uneven, size)
        s.put(np.clip(s.rough(size * 1.5, 3) - 0.3, 0, 1), DUST, 0.45)
        s.r[:], s.m[:] = rough, metal
    return paint


def boards(colour, wide=0.16, across=False):
    def paint(s):
        s.fill(colour, 0.10, 0.6)
        along = s.y if across else s.x
        n = np.floor(along / wide)
        s.times(0.86 + 0.22 * (np.sin(n * 12.9) * 0.5 + 0.5) - 0.35 * np.clip(1.2 - np.abs(along / wide - n - 0.5 + 0.5) * wide * s.px, 0, 1))
        s.put(np.clip(s.rough(0.5, 3) - 0.2, 0, 1), DUST, 0.4)
    return paint


def thatch(colour=STRAW):
    """Reed mats and palm leaves."""
    def paint(s):
        s.fill(colour, 0.08, 0.6)
        s.times(1 + 0.20 * s.noise(0.05, 0.7) + 0.13 * s.noise(0.7, 0.10))
        s.put(np.clip(s.rough(0.7, 3) - 0.1, 0, 1), (128, 108, 76), 0.55)
        s.up += 0.02 * s.noise(0.07, 0.6)
    return paint


def striped(*colours, wide=0.3):
    def paint(s):
        s.fill(colours[0], 0.05, 0.4)
        for n, c in enumerate(colours[1:]):
            s.put(np.abs((s.x / wide - n / len(colours)) % 1 - 0.5) < 0.32 / len(colours) + 0.05, c)
        s.times(1 + 0.12 * s.noise(0.25, 2) + 0.06 * s.rough(0.5, 3))
        s.put(np.clip(s.rough(0.6, 3), 0, 1), (200, 188, 164), 0.35)
    return paint


def misc(m):
    """Small panels that all houses share."""
    m.skin("ledge", 1.5, 0.4, one((184, 172, 150)), 0.5)
    m.skin("dark", 0.5, 0.5, one((70, 64, 58)), 0.5)
    m.skin("iron", 0.5, 0.5, one((104, 92, 80), metal=0.4, rough=0.7), 0.5)
    m.skin("wood", 0.6, 1.2, boards(WOOD), 0.6)
    m.skin("dish", 1.2, 1.2, lambda s: (s.fill((196, 192, 182), 0.03), s.times(1 - 0.18 * s.spot(0.6, 0.6, 0.62, 0.9, 0)), s.put(s.spot(0.8, 0.9, 0.4, 0.8), (150, 122, 92), 0.5)), 0.8)


def flat_roof(m, w, d, y, high, thick, walls, gap=(0, 1.0, 2.4), below=0.8, l3=True):
    """Four walls that end in a parapet, and the roof between them. Panel "rim": the inside and top of the parapet.
    walls: the panels for front, right, back and left. gap: in which wall the parapet is open, and from where to where."""
    top, off = y + high, y - 0.02
    for k in range(4):
        long, far = (w, d) if k % 2 == 0 else (d, w)
        a, i = long / 2, long / 2 - thick
        with m.at(turn=k * np.pi / 2):
            z, q = far / 2, far / 2 - thick
            cuts = [(-a, a, True)] if k != gap[0] else [(-a, gap[1], True), (gap[1], gap[2], False), (gap[2], a, True)]
            for x0, x1, tall in cuts:
                h = top if tall else y
                m.wall(x0, x1, -below, h, z, walls[k], x0 + a, top - h, "012")
                s0, s1 = max(x0, -i), min(x1, i)
                if tall:
                    m.face([(s1, off, q), (s0, off, q), (s0, top, q), (s1, top, q)], "rim", [(s1 + a, 0.3 + high), (s0 + a, 0.3 + high), (s0 + a, 0.3), (s1 + a, 0.3)], "012")
                    m.face([(x0, top, z), (x1, top, z), (s1, top, q), (s0, top, q)], "rim", [(x0 + a, 0.28), (x1 + a, 0.28), (s1 + a, 0.02), (s0 + a, 0.02)], "012")
                    for x, s in ((x1, 1), (x0, -1)):
                        if abs(x) < i:
                            p = [(x, off, z), (x, off, q), (x, top, q), (x, top, z)]
                            m.face(p if s > 0 else p[::-1], "rim", [(1, 1), (1.2, 1), (1.2, 0.3), (1, 0.3)][::s], "012")
                else:
                    m.face([(x0, y, z), (x1, y, z), (x1, y, q), (x0, y, q)], "rim", [(x0 + a, 0.28), (x1 + a, 0.28), (x1 + a, 0.02), (x0 + a, 0.02)], "012")
            if l3:
                m.wall(-a, a, -below, top, z, walls[k], 0, 0, "3")
    m.flat(-w / 2 + thick, w / 2 - thick, -d / 2 + thick, d / 2 - thick, y, "roof", 0, 0, "012")
    m.face([(-w / 2, y, d / 2), (w / 2, y, d / 2), (w / 2, y, -d / 2), (-w / 2, y, -d / 2)], "roof", m.all_of("roof"), "3")


def fittings(m, turn, far, openings, shutter="shutter", ledge=True):
    """What sticks out of a wall around its windows: a ledge that throws a shadow, and open shutters."""
    with m.at(turn=turn):
        for x, y, w, h, kind in openings:
            if ledge:
                m.box(x - w / 2 - 0.2, x + w / 2 + 0.2, y + 0.12, y + 0.24, far, far + (0.55 if kind == "door" else 0.34), "ledge", l="01", without="kb")
            if kind == "open":
                for s in (-1, 1):
                    a, b = (x + s * w / 2, far + 0.02), (x + s * (w / 2 + w * 0.46), far + 0.16)
                    if s < 0:
                        a, b = b, a
                    m.face([(a[0], y - h, a[1]), (b[0], y - h, b[1]), (b[0], y, b[1]), (a[0], y, a[1])], shutter, m.all_of(shutter), "01")


def windows(s, top, openings, frame, trim=None):
    for x, y, w, h, kind in openings:
        s.window(x + s.w / 2, top - y, w, h, kind, frame, trim)


def dish(m, x, y, z, turn, size=0.55, l="01"):
    """A satellite dish on its pole. All of them look to the south, at the same satellite."""
    with m.at(x, y, z, turn):
        m.bar((0, 0, 0), (0, 0.75, 0), 0.07, "iron", l, 2)
        with m.at(0, 0.85, 0, tip=-0.75):
            for level, sides in (("0", 12), ("1", 8), ("2", 6)):
                if level in l:
                    with m.at(tip=np.pi / 2):
                        m.turned([(0.0, -0.02), (size * 0.6, 0.05), (size, 0.17)][0::2 if level != "0" else 1], sides, "dish_in", level, (0, 0, 1, 1))
            if "0" in l:
                m.bar((0, -size * 0.8, 0.1), (0, 0.0, 0.55), 0.045, "iron", "0", 2)


def dish_skin(m):
    m.skin("dish_in", 1.0, 0.6, lambda s: (s.fill((190, 186, 176), 0.04, 0.3), s.streaks(0, 1, 0, 0.5, 0.35, (150, 116, 84))), 0.5)


def tank(m, x, y, z, r, h, l="012", stand=0.35):
    if stand:
        with m.at(x, y, z):
            m.box(-r * 0.8, r * 0.8, 0, stand, -r * 0.8, r * 0.8, "ledge", l=l.replace("2", ""), without="b")
    with m.at(x, y + stand, z):
        for level, sides in (("0", 14), ("1", 8), ("2", 6)):
            if level in l:
                top = [(r, 0), (r, h * 0.86), (r * 0.72, h), (r * 0.3, h * 1.03)] if level == "0" else [(r, 0), (r, h * 0.9)]
                m.turned(top[:2], sides, "tank", level)
                m.turned(top[1:] if level == "0" else [(r, h * 0.9), (r * 0.35, h)], sides, "tank_top", level)
                m.lid(r * 0.35 if level != "0" else r * 0.3, h if level != "0" else h * 1.03, {"0": 6, "1": 4, "2": 3}[level], "dark", level)


def tank_skin(m, colour, wide=3.6, high=1.3):
    def side(s):
        s.fill(colour, 0.04, 0.6)
        s.times(0.86 + 0.18 * (np.sin(s.y * 2 * np.pi / 0.26) > -0.3))
        s.streaks(0, s.w, 0, 1.1, 0.5, (142, 116, 88))
        s.put(np.clip(s.rough(0.7, 3) - 0.2, 0, 1), DUST, 0.5)
        s.r[:] = 0.7
    m.skin("tank", wide, high, side, 0.6)
    m.skin("tank_top", wide, 0.6, lambda s: (s.fill(colour, 0.04, 0.6), s.put(np.clip(s.rough(0.5, 4) + 0.45, 0, 1), DUST, 0.75)), 0.6)


def lump(m, x, y, z, w, d, h, panel, l="012", seed=1, sides=(9, 6, 5)):
    """A heap: straw, sand, firewood."""
    dice = np.random.default_rng(seed)
    wave = dice.uniform(0, 6, 3)
    with m.at(x, y, z):
        for level, n in zip("012", sides):
            if level not in l:
                continue
            a = np.arange(n + 1) * 2 * np.pi / n
            r = 1 + 0.16 * np.sin(2 * a + wave[0]) + 0.10 * np.sin(3 * a + wave[1])
            ring = lambda f, up: np.stack([np.sin(a) * w / 2 * r * f, np.full(n + 1, up), np.cos(a) * d / 2 * r * f], 1)
            m.grid(np.stack([np.tile([[0.05 * w, h, 0.04 * d]], (n + 1, 1)), ring(0.55, h * 0.78), ring(1, -0.02)], 1), panel, level)


def hut(m, x0, x1, z0, z1, y, h, side, top, door, l="0123"):
    """The small house at the head of the stairs. door: the panel that is shown on the front."""
    with m.at(0, y, 0):
        m.box(x0, x1, -0.02, h, z0, z1, side, l=l, without="btf")
        m.box(x0, x1, -0.02, h, z0, z1, door, l=l, without="btrkl")
        e = 0.16
        m.box(x0 - e, x1 + e, h, h + 0.14, z0 - e, z1 + e, "ledge", top, l=l.replace("3", "").replace("2", ""), without="b")
        m.face([(x0 - e, h + 0.02, z1 + e), (x1 + e, h + 0.02, z1 + e), (x1 + e, h + 0.02, z0 - e), (x0 - e, h + 0.02, z0 - e)], top, m.all_of(top), "23")


def rug(m, turn, x, w, far, top, thick, down, panel, l="012"):
    """A rug that hangs over the parapet in the sun."""
    with m.at(turn=turn):
        z, q, y, h = far + 0.05, far - thick - 0.05, top + 0.04, m.panels[panel][1]
        a, b = x - w / 2, x + w / 2
        m.face([(a, y - down, z), (b, y - down, z), (b, y, z), (a, y, z)], panel, [(0, h), (w, h), (w, h - down), (0, h - down)], l)
        m.face([(a, y, z), (b, y, z), (b, y, q), (a, y, q)], panel, [(0, h - down), (w, h - down), (w, h - down - 0.3), (0, h - down - 0.3)], l)
        m.face([(b, y - 0.45, q), (a, y - 0.45, q), (a, y, q), (b, y, q)], panel, [(w, 0), (0, 0), (0, 0.45), (w, 0.45)], l.replace("2", ""))


# ---------------------------------------------------------------- the models

def house_a():
    m = Model("house-a", 512, 11)
    top = 7.2
    front = [(-3.3, 5.8, 1.0, 1.3, "open"), (0.0, 5.8, 1.0, 1.3, "shut"), (3.3, 5.8, 1.0, 1.3, "open"), (-1.2, 2.35, 1.3, 2.35, "door"), (2.6, 2.6, 1.0, 1.1, "shut")]
    side = [(-2.6, 5.8, 1.0, 1.3, "open"), (2.2, 5.8, 1.0, 1.3, "shut"), (-0.4, 2.6, 0.8, 0.8, "shut")]
    back = [(-2.8, 5.8, 1.0, 1.3, "shut"), (2.8, 5.8, 1.0, 1.3, "open"), (0.4, 2.7, 0.7, 0.7, "glass")]

    def plaster(openings, bare):
        def paint(s):
            s.fill(OCHRE, 0.07, 2.0)
            s.put(np.clip(s.rough(2.5, 4) * 0.6, 0, 1), (214, 190, 150), 0.6)
            low = s.area(-1, top - 3.05, 99, 99, 0.02)
            s.put(low, PINK)
            s.times(1 + low * 0.09 * s.rough(1.3, 4))
            s.put(s.area(-1, top - 3.2, 99, top - 3.03), (206, 186, 156))
            s.times(1 - 0.22 * s.area(-1, top - 3.03, 99, top - 2.85, 0.1))
            for x, y, r in bare:
                s.peel(s.spot(x, y, r, 0.9, 0), 0.35)
            s.streaks(0, 99, 0, 2.6, 0.42)
            s.streaks(0, 99, top - 3.0, 1.3, 0.25)
            windows(s, top, openings, (86, 112, 104), (204, 188, 160))
            s.ground_dirt(top, 1.0)
        return paint
    m.skin("front", 10, 8, plaster(front, [(9.2, 6.4, 1.6), (0.3, 1.2, 1.2)]))
    m.skin("side", 10, 8, plaster(side, [(8.4, 2.2, 1.5), (1.0, 6.2, 1.5)]))
    m.skin("back", 10, 8, plaster(back, [(5.0, 5.6, 1.9), (9.2, 1.0, 1.0)]), 0.8)

    def roof(s):
        s.roof((178, 162, 136))
        s.put(np.clip(1 - np.abs(s.x - 4.6 - (s.y - 5) * 0.55 + 0.4 * s.noise(1.5)) / 1.0, 0, 1) * (s.y > 4.2), (198, 182, 152), 0.55)
        s.cloth(7.2, 2.4, 2.0, 3.0, [(134, 88, 76), (182, 160, 128), (112, 76, 68), (96, 100, 96)], True, 0.24)
        s.heap(1.9, 7.2, 2.0, 2.6, (150, 112, 80))
        s.heap(2.6, 7.3, 0.9, 1.2, (172, 146, 98))
    m.skin("roof", 9.52, 9.52, roof, 1.15)
    m.skin("rim", 10, 1.0, lambda s: (s.fill((204, 180, 142), 0.07, 1.0), s.put(s.area(-1, 0, 99, 0.29), (196, 178, 146)), s.times(1 - 0.3 * s.area(-1, 0.8, 99, 2, 0.3)), s.streaks(0, 99, 0.3, 0.7, 0.4)), 0.9)
    misc(m), dish_skin(m)
    m.skin("shutter", 0.5, 1.3, lambda s: (s.fill((92, 118, 108), 0.08, 0.4), s.times(0.80 + 0.28 * (np.sin(s.y * 2 * np.pi / 0.17) > -0.2)), s.put(np.clip(s.rough(0.5, 3) - 0.2, 0, 1), DUST, 0.4)), 0.7)
    m.skin("hut", 3, 2.3, lambda s: (s.fill(PINK, 0.08, 1.2), s.peel(s.spot(2.6, 2.0, 0.8, 0.9, 0), 0.3), s.streaks(0, 9, 0, 1.6, 0.45), s.ground_dirt(2.3, 0.5)), 0.8)
    m.skin("hut_door", 2.6, 2.3, lambda s: (s.fill(PINK, 0.08, 1.2), s.streaks(0, 9, 0, 1.2, 0.45), s.window(1.35, 0.4, 0.95, 1.9, "door", (112, 84, 60))), 0.9)
    m.skin("hut_top", 3, 3.4, lambda s: (s.roof((186, 170, 144), 9), s.heap(1.5, 1.8, 2.2, 2.4, STRAW, 0.1)), 0.9)
    m.skin("straw", 3, 1.4, thatch(), 0.7)
    m.skin("coop", 1.6, 1.0, boards((140, 112, 80), 0.2), 0.7)
    m.skin("rug", 1.5, 1.9, striped((150, 74, 62), (196, 172, 134), (70, 84, 92), wide=0.75), 0.8)
    m.skin("jar", 1.2, 0.7, one((166, 112, 80)), 0.6)

    flat_roof(m, 10, 10, 6.5, 0.7, 0.24, ["front", "side", "back", "side"], (0, 1.3, 2.7))
    for k, o in enumerate([front, side, back, side]):
        fittings(m, k * np.pi / 2, 5, o)
    hut(m, -4.0, -1.4, -4.2, -1.2, 6.5, 2.3, "hut", "hut_top", "hut_door")
    # A pen for hens and ducks with a roof of palm leaves, straw for the oven, jars.
    with m.at(3.4, 6.5, -3.9, 0.06):
        m.box(-1.0, 1.0, 0, 0.75, -0.55, 0.55, "coop", l="012", without="bt")
        m.face([(-1.2, 0.72, 0.8), (1.2, 0.72, 0.8), (1.2, 0.98, -0.7), (-1.2, 0.98, -0.7)], "straw", [(0, 1.4), (2.4, 1.4), (2.4, 0), (0, 0)], "012")
    lump(m, 3.6, 6.5, 3.4, 1.9, 1.5, 0.75, "straw", "012", 4)
    lump(m, -4.2, 6.5, 0.2, 0.9, 1.6, 0.6, "straw", "01", 7)
    for x, z, r in ((-3.9, 4.1, 0.24), (-3.35, 4.25, 0.2)):
        with m.at(x, 6.5, z):
            m.turned([(r * 0.5, 0), (r, 0.3), (r * 0.55, 0.62)], 6, "jar", "01")
            m.lid(r * 0.55, 0.62, 6, "dark", "0")
    dish(m, -1.75, 8.9, -3.8, 0.35)
    rug(m, np.pi / 2, 1.8, 1.5, 5, top, 0.24, 1.35, "rug")
    return m


def house_b():
    m = Model("house-b", 512, 12)
    top = 7.2
    front = [(-5.3, 5.7, 1.1, 1.4, "open"), (-1.7, 5.75, 1.2, 2.25, "door"), (0.7, 5.7, 1.1, 1.4, "shut"), (4.9, 5.7, 1.1, 1.4, "open"), (-4.6, 2.5, 1.1, 1.2, "shut"), (0.9, 2.45, 1.4, 2.45, "door"), (4.6, 2.5, 1.1, 1.2, "shut")]
    side = [(-2.5, 5.7, 1.0, 1.4, "shut"), (2.3, 5.7, 1.0, 1.4, "shut"), (0.2, 2.6, 0.8, 0.8, "glass")]
    back = [(-4.8, 5.7, 1.0, 1.4, "open"), (0.4, 5.7, 1.0, 1.4, "shut"), (4.8, 5.7, 1.0, 1.4, "shut"), (-2.2, 2.6, 0.8, 0.8, "glass"), (3.0, 2.6, 0.8, 0.8, "glass")]
    frame = (74, 108, 122)

    def lime(openings, bare):
        def paint(s):
            s.fill(WHITE, 0.05, 2.0)
            s.put(np.clip(s.rough(1.8, 5) * 0.6, 0, 1), (196, 184, 160), 0.6)
            blue = s.area(-1, top - 3.0, 99, 99, 0.03, 0.02)
            s.put(blue * np.clip(1.0 - 0.5 * np.clip(s.rough(1.2, 5) - 0.3, 0, 1), 0, 1), BLUE, 0.92)
            s.put(s.area(-1, 0.55, 99, 0.80, 0, 0.01), BLUE, 0.85)
            for x, y, r in bare:
                s.peel(s.spot(x, y, r, 0.9, 0), 0.30)
            s.streaks(0, 99, 0, 2.4, 0.42)
            windows(s, top, openings, frame, (214, 206, 190))
            s.ground_dirt(top, 1.1)
        return paint
    m.skin("front", 14, 8, lime(front, [(13.3, 6.3, 1.5), (3.6, 4.3, 0.7)]))
    m.skin("side", 10, 8, lime(side, [(1.2, 6.2, 1.7)]), 0.9)
    m.skin("back", 14, 8, lime(back, [(7.0, 6.2, 1.6), (13.2, 1.2, 1.0)]), 0.72)

    def roof(s):
        s.roof((186, 176, 158), 2.8)
        s.put(s.area(0.3, 5.6, 5.6, 9.2, 0.05, 0.08), (166, 156, 146), 0.6)
        s.cloth(2.4, 7.0, 2.6, 1.7, [(142, 84, 70), (184, 164, 130), (94, 86, 80), (184, 164, 130)], False, 0.22)
        s.cloth(3.2, 2.2, 1.3, 2.2, [(104, 116, 118), (176, 166, 144)], True, 0.18)
        s.heap(5.6, 1.8, 1.6, 2.0, (126, 92, 78))
        s.put(np.clip(1 - np.abs(s.y - 5.2 + 0.5 * s.noise(2)) / 0.9, 0, 1), (202, 190, 166), 0.5)
        s.cloth(8.4, 7.4, 2.6, 1.9, [(150, 142, 112), (176, 160, 118)], False, 0.18)
        s.put(s.spot(11.6, 2.6, 1.9, 0.9), (96, 98, 88), 0.55)  # the tank leaks
    m.skin("roof", 13.52, 9.52, roof, 1.1)
    m.skin("rim", 14, 1.0, lambda s: (s.fill((206, 198, 182), 0.06, 1.0), s.put(s.area(-1, 0, 99, 0.29), (198, 188, 168)), s.times(1 - 0.3 * s.area(-1, 0.8, 99, 2, 0.3)), s.streaks(0, 99, 0.3, 0.7, 0.42)), 0.75)
    misc(m), dish_skin(m), tank_skin(m, (168, 176, 178))
    m.skin("shutter", 0.55, 1.4, lambda s: (s.fill(frame, 0.08, 0.4), s.times(0.82 + 0.28 * (np.sin(s.y * 2 * np.pi / 0.17) > -0.2)), s.put(np.clip(s.rough(0.5, 3) - 0.1, 0, 1), DUST, 0.5)), 0.7)
    m.skin("hut", 3, 2.4, lambda s: (s.fill(BLUE, 0.07, 1.2), s.put(np.clip(s.rough(0.9, 4) - 0.1, 0, 1), WHITE, 0.6), s.streaks(0, 9, 0, 1.6, 0.45), s.ground_dirt(2.4, 0.5)), 0.8)
    m.skin("hut_door", 2.6, 2.4, lambda s: (s.fill(BLUE, 0.07, 1.2), s.streaks(0, 9, 0, 1.2, 0.45), s.window(1.3, 0.45, 0.95, 1.95, "door", (126, 96, 68))), 0.9)
    m.skin("hut_top", 3, 3.2, lambda s: s.roof((190, 180, 160), 9), 0.8)
    m.skin("mat", 3.6, 3.0, thatch((178, 156, 110)), 0.9)
    m.skin("rail", 4.4, 0.95, lambda s: (s.fill(BLUE, 0.06, 0.8), [s.hole(0.3 + 0.38 * n, 0.24, 0.2, 0.5, (92, 100, 100), 0.08) for n in range(11)], s.put(s.area(-1, 0, 9, 0.12), WHITE), s.streaks(0, 9, 0.7, 0.4, 0.3)), 0.9)
    m.skin("sheet", 1.3, 1.3, striped((206, 200, 186), (170, 176, 176), wide=0.65), 0.6)
    m.skin("rug", 1.3, 1.9, striped((88, 104, 112), (194, 178, 146), (142, 84, 70), wide=0.65), 0.7)

    flat_roof(m, 14, 10, 6.5, 0.7, 0.24, ["front", "side", "back", "side"], (2, -3.4, -2.0))
    for k, o in enumerate([front, side, back, side]):
        fittings(m, k * np.pi / 2, 7 if k % 2 else 5, [q for q in o if q[4] != "glass" and not (k == 0 and q[4] == "door" and q[1] > 5)])
    # The balcony, with washing over its rail.
    x0, x1, y, z0, z1 = -3.9, 0.5 + 1.2, 3.35, 5.0, 6.05
    m.box(x0, x1, y - 0.2, y, z0, z1, "ledge", l="012", without="k")
    for l, thick in (("01", 0.12), ("2", 0)):
        m.wall(x0, x1, y, y + 0.95, z1, "rail", 0, 0, l) if x1 - x0 <= 4.4 else m.face([(x0, y, z1), (x1, y, z1), (x1, y + 0.95, z1), (x0, y + 0.95, z1)], "rail", m.all_of("rail"), l)
        for x, s in ((x0, -1), (x1, 1)):
            p = [(x, y, z1), (x, y, z0), (x, y + 0.95, z0), (x, y + 0.95, z1)]
            m.face(p[::s] if s > 0 else [p[1], p[0], p[3], p[2]], "rail", [(0, 0.95), (1.05, 0.95), (1.05, 0), (0, 0)], l)
        if thick:
            m.face([(x1 - thick, y, z1 - thick), (x0 + thick, y, z1 - thick), (x0 + thick, y + 0.95, z1 - thick), (x1 - thick, y + 0.95, z1 - thick)], "rail", m.all_of("rail"), l)
            m.box(x0 - 0.03, x1 + 0.03, y + 0.95, y + 1.03, z1 - 0.15, z1 + 0.04, "ledge", l=l, without="bk")
    rug(m, 0, -2.6, 1.2, z1 - 0.02, y + 1.03, 0.12, 0.95, "rug", "01")
    hut(m, 1.0, 3.6, -4.3, -1.5, 6.5, 2.4, "hut", "hut_top", "hut_door")
    tank(m, 5.7, 6.5, -3.7, 0.75, 1.5)
    tank(m, 5.75, 6.5, -1.9, 0.6, 1.2, "01")
    # A roof of reeds on four poles: here the family sits in the evening.
    x0, x1, z0, z1 = -6.3, -3.0, 0.9, 4.0
    for x in (x0 + 0.2, x1 - 0.2):
        for z in (z0 + 0.2, z1 - 0.2):
            m.bar((x, 6.5, z), (x, 8.7, z), 0.12, "wood", "0", 3)
            m.bar((x, 6.5, z), (x, 8.7, z), 0.13, "wood", "1", 2)
    m.face([(x0, 8.75, z1), (x1, 8.62, z1 + 0.1), (x1 + 0.1, 8.8, z0), (x0 + 0.1, 8.7, z0 - 0.1)], "mat", m.all_of("mat"), "012")
    dish(m, 6.2, 6.5, 3.9, 0.35)
    dish(m, 1.5, 9.0, -3.9, 0.35, 0.45)
    dish(m, 4.9, 6.5, 4.2, 0.35, 0.45, "0")
    return m


def house_c():
    m = Model("house-c", 512, 13)
    top, e = 7.2, 0.06
    front = [(-3.0, 5.6, 1.1, 1.3, "half"), (0.0, 5.6, 1.1, 1.3, "shut"), (3.0, 5.6, 1.1, 1.3, "bare"), (-3.0, 2.5, 2.6, 2.5, "gate"), (0.0, 2.35, 1.1, 2.35, "door"), (3.0, 2.5, 1.1, 1.1, "shut")]
    side = [(-3.0, 5.6, 1.1, 1.3, "bare"), (3.0, 5.6, 1.1, 1.3, "shut"), (-3.0, 2.5, 0.8, 0.8, "shut"), (0.2, 5.6, 0.6, 0.6, "bare")]
    back = [(-3.0, 5.6, 1.1, 1.3, "bare"), (3.0, 5.6, 1.1, 1.3, "half"), (0, 2.5, 0.8, 0.8, "bare")]

    def raw(openings):
        def paint(s):
            s.bricks()
            s.put(np.clip(s.rough(2.6, 4) - 0.1, 0, 1), (174, 128, 100), 0.45)
            frame = np.zeros_like(s.up)
            for x in (0, 4.0, 8.0, 12.0):
                frame = np.maximum(frame, s.area(x - 0.2, -1, x + 0.2, 99, 0, 0.015))
            for y in (top - 3.25, top - 6.5):
                frame = np.maximum(frame, s.area(-1, y - 0.2, 99, y + 0.2, 0, 0.015))
            for x, y, w, h, _ in openings:  # lintels
                frame = np.maximum(frame, s.area(x + s.w / 2 - w / 2 - 0.2, top - y - 0.16, x + s.w / 2 + w / 2 + 0.2, top - y))
            c = np.array(CONCRETE) * (1 + 0.09 * s.rough(0.8, 4) - 0.10 * (np.abs(s.y / 0.55 % 1 - 0.5) > 0.46))[..., None]
            s.c += (c - s.c) * frame[..., None]
            s.up += 0.05 * frame
            # Mortar that ran down between the bricks.
            s.streaks(0, 99, top - 6.3, 1.6, 0.45, (186, 176, 158))
            s.streaks(0, 99, top - 3.05, 1.2, 0.35, (186, 176, 158))
            s.streaks(0, 99, 0, 1.2, 0.35)
            for x, y, w, h, kind in openings:
                if kind == "bare":  # a hole with a plastic sheet or nothing at all
                    s.hole(x + s.w / 2, top - y, w, h, (48, 42, 38))
                    s.times(1 - 0.5 * s.area(x + s.w / 2 - w / 2, top - y, x + s.w / 2 + w / 2, top - y + 0.3, 0.15))
                elif kind == "gate":
                    s.hole(x + s.w / 2, top - y, w, h, (112, 122, 118), 0.1)
                    s.times(1 - 0.14 * s.area(x + s.w / 2 - w / 2, top - y, x + s.w / 2 + w / 2, top - y + h) * (np.sin(s.y * 2 * np.pi / 0.2) > 0))
                    s.streaks(x + s.w / 2 - w / 2, x + s.w / 2 + w / 2, top - y, 2.4, 0.4, (132, 84, 56))
                else:
                    s.window(x + s.w / 2, top - y, w, h, kind, (120, 96, 70))
            s.ground_dirt(top, 1.0)
        return paint
    m.skin("front", 12, 8, raw(front))
    m.skin("side", 12, 8, raw(side), 0.9)
    m.skin("back", 12, 8, raw(back), 0.7)

    def roof(s):
        s.roof((168, 160, 146), 3.0)
        for x, y in ((3.4, 3.4), (3.4, 7.8), (7.8, 3.4), (7.8, 7.8)):
            s.put(s.area(x - 0.2, y - 0.2, x + 0.2, y + 0.2), (140, 134, 126))
        s.put(s.spot(9.4, 2.4, 1.7, 0.7), (150, 98, 74), 0.55)  # brick dust
        s.put(s.spot(2.6, 8.8, 1.6, 0.6), (204, 182, 140), 0.8)  # sand
        s.put(s.area(5.6, 8.6, 7.8, 10.4, 0.05, 0.1), (120, 112, 102), 0.4)
        s.cloth(8.7, 6.4, 1.7, 2.4, [(122, 128, 118), (150, 146, 126)], True, 0.2)
    m.skin("roof", 11.4, 11.4, roof, 1.1)

    def rim(s):
        s.bricks()
        s.put(s.area(-1, 0, 99, 0.29), (168, 150, 130), 0.75)
        s.times(1 - 0.3 * s.area(-1, 0.8, 99, 2, 0.3))
        s.put(np.clip(s.rough(1.0, 4), 0, 1), DUST, 0.35)
    m.skin("rim", 12, 1.0, rim, 0.8)
    misc(m), dish_skin(m), tank_skin(m, (104, 104, 100))
    m.skin("post", 0.4, 2.0, lambda s: (s.fill(CONCRETE, 0.08, 0.5), s.times(1 - 0.12 * (np.abs(s.y / 0.55 % 1 - 0.5) > 0.44))), 0.7)
    m.skin("steel", 0.3, 0.6, one((118, 74, 52), rough=0.8, metal=0.3), 0.5)
    m.skin("hut", 3, 2.4, lambda s: (s.bricks(), s.put(np.maximum(s.area(-1, -1, 0.25, 9), s.area(2.75, -1, 9, 9)), CONCRETE), s.streaks(0, 9, 0, 1.2, 0.4, (186, 176, 158)), s.ground_dirt(2.4, 0.4)), 0.8)
    m.skin("hut_door", 3.0, 2.4, lambda s: (s.bricks(), s.put(np.maximum(s.area(-1, -1, 0.25, 9), s.area(2.75, -1, 9, 9)), CONCRETE), s.hole(1.5, 0.35, 1.1, 2.1, (46, 40, 36)), s.put(s.area(0.75, 0.2, 2.25, 0.36), CONCRETE)), 0.8)

    def tin(s):
        s.fill((150, 142, 130), 0.05, 1.0)
        s.times(1 + 0.12 * np.sin(s.x * 2 * np.pi / 0.24))
        s.up += 0.03 * np.sin(s.x * 2 * np.pi / 0.24)
        s.put(np.clip(s.rough(0.9, 5) + 0.1, 0, 1), (138, 86, 58), 0.75)
        s.put(np.clip(s.rough(1.2, 4) - 0.2, 0, 1), DUST, 0.5)
        s.r[:], s.m[:] = 0.65, 0.3
    m.skin("tin", 3.4, 3.4, tin, 0.9)
    m.skin("sand", 2, 1, one((200, 176, 132), 0.05), 0.6)
    m.skin("pile", 1.2, 0.8, lambda s: s.bricks(1.0, (164, 98, 72), 0.24, 0.12), 0.8)
    washing = [(206, 200, 188), (124, 140, 152), (158, 108, 96), (202, 192, 170), (92, 98, 108), (180, 160, 124), (208, 204, 196), (136, 150, 128)]
    for n, c in enumerate(washing):
        m.skin(f"cloth{n}", 0.8, 0.9, one(c, 0.09, 0.2), 0.35)

    with m.at():
        flat_roof(m, 12 - 2 * e, 12 - 2 * e, 6.5, 0.7, 0.24, ["front", "side", "back", "side"], (3, 1.2, 2.6))
    # Concrete columns that end in bars, for the floor that the son will build when he marries.
    for k in range(4):
        with m.at(turn=k * np.pi / 2):
            for x, l in ((-5.8, "012"), (-2.0, "01" if k % 2 == 0 else "0"), (2.0, "01" if k == 0 else "0")):
                bars = l[:2]
                h, z = 7.75 if x < -5 else 7.5, 6.0
                m.box(x - 0.2, x + 0.2, -0.8 if x < -5 else 7.1, h, z - 0.4, z, "post", l=l, without="b")
                for dx, dz, long in ((-0.12, -0.12, 0.75), (0.12, -0.28, 0.9), (0.10, -0.10, 0.7), (-0.1, -0.3, 1.0)):
                    m.bar((x + dx, h - 0.02, z + dz), (x + dx * 1.6 + 0.05 * np.sin(9 * x + k), h + long, z + dz * 1.1), 0.05, "steel", bars if dx * dz > 0 or x < -5 and dz < -0.2 else "0", 2)
    for k, o in enumerate([front, side, back, side]):
        fittings(m, k * np.pi / 2, 6 - e, [q for q in o if q[4] in ("shut", "door")])
    hut(m, 1.2, 4.2, -5.2, -2.2, 6.5, 2.3, "hut", "tin", "hut_door")
    # The washing.
    for z, x0, x1, first in ((1.6, -5.0, 2.8, 0), (3.0, -5.0, 2.8, 4)):
        for x in (x0, x1):
            m.bar((x, 6.5, z), (x, 8.45, z), 0.10, "wood", "01", 2)
        m.bar((x0, 8.35, z), (x1, 8.35, z), 0.035, "dark", "0", 2)
        for n in range(6):
            x, w, h = x0 + 0.75 + n * 1.12, (0.75, 0.95, 0.6)[(n + first) % 3], (0.95, 0.75, 1.15)[(n * 2 + first) % 3]
            sway = 0.10 * np.sin(n * 2.1 + first)
            panel = f"cloth{(n * 3 + first) % 8}"
            m.face([(x - w / 2, 8.35 - h, z + sway + 0.12), (x + w / 2, 8.35 - h * 0.94, z + sway + 0.16), (x + w / 2, 8.35, z), (x - w / 2, 8.35, z)], panel, m.all_of(panel), "01")
            if n % 2 == 0:
                m.face([(x - w / 2, 8.35, z), (x + w / 2, 8.35, z), (x + w / 2, 8.35 - h * 0.7, z - 0.14), (x - w / 2, 8.35 - h * 0.7, z - 0.10)][::-1], panel, m.all_of(panel), "0")
        for n in range(4):
            x, panel = x0 + 1.0 + n * 1.9, f"cloth{(n * 3 + first) % 8}"
            m.face([(x - 0.55, 7.45, z + 0.12), (x + 0.55, 7.45, z + 0.12), (x + 0.55, 8.35, z), (x - 0.55, 8.35, z)], panel, m.all_of(panel), "2")
    lump(m, -3.6, 6.5, 4.4, 1.9, 1.4, 0.6, "sand", "012", 5)
    with m.at(4.3, 6.5, -0.6, 0.12):
        m.box(-0.6, 0.6, 0, 0.7, -0.4, 0.4, "pile", l="012", without="b")
        m.box(-0.2, 0.7, 0, 0.35, 0.5, 1.1, "pile", l="0", without="b")
    tank(m, -4.4, 6.5, -4.3, 0.7, 1.4, "012", 0.5)
    dish(m, 4.9, 6.5, 4.6, 0.35, 0.55, "0")
    return m


def apartments():
    m = Model("apartments", 1024, 14)
    y, top = 12.3, 13.0
    floors = [0.0, 3.1, 6.2, 9.2]
    tone = (202, 184, 154)
    front, side, back = [], [], []
    for n, f in enumerate(floors):
        if n:
            front += [(-5.0, f + 2.4, 1.3, 2.2, "door"), (-1.6, f + 2.4, 1.0, 1.3, ["shut", "half", "glass", "shut"][n]), (1.6, f + 2.4, 1.0, 1.3, ["shut", "shut", "half", "glass"][n]), (5.0, f + 2.4, 1.3, 2.2, "door")]
            back += [(-4.6, f + 2.4, 1.3, 2.2, "door"), (0.0, f + 2.2, 0.8, 0.8, "glass"), (4.6, f + 2.4, 1.3, 1.3, ["shut", "half", "shut", "shut"][n])]
        side += [(-3.2, f + 2.4, 1.0, 1.2, ["shut", "glass", "shut", "half"][n]), (3.2, f + 2.4, 1.0, 1.2, ["half", "shut", "glass", "shut"][n])]
    front += [(0, 2.6, 1.8, 2.6, "door")]
    back += [(0, 2.4, 1.1, 2.4, "door"), (-4.6, 2.4, 1.1, 1.0, "shut"), (4.6, 2.4, 1.1, 1.0, "shut")]

    def frame(s, xs):
        mask = np.zeros_like(s.up)
        for x in xs:
            mask = np.maximum(mask, s.area(x - 0.22, -1, x + 0.22, 99, 0, 0.012))
        for f in floors[1:] + [y]:
            mask = np.maximum(mask, s.area(-1, top - f - 0.05, 99, top - f + 0.38, 0, 0.012))
        c = np.array((158, 151, 139)) * (1 + 0.08 * s.rough(0.9, 4))[..., None]
        s.c += (c - s.c) * mask[..., None]
        s.up += 0.05 * mask

    def show(s):
        s.fill(tone, 0.06, 2.5)
        s.put(np.clip(s.rough(3, 4) * 0.7, 0, 1), (184, 158, 126), 0.5)
        s.put(s.area(6.6, -1, 9.4, 99), (178, 132, 108), 0.8)  # the stairs behind a strip in another colour
        for f in floors[1:]:
            s.put(s.area(-1, top - f, 99, top - f + 0.3), (186, 172, 148))
            s.times(1 - 0.2 * s.area(-1, top - f + 0.3, 99, top - f + 0.5, 0.1))
        s.put(s.area(-1, top - 3.05, 99, 99), (150, 132, 112), 0.7)
        for x, w, c in ((2.4, 3.4, (106, 118, 112)), (13.4, 3.6, (124, 98, 76))):  # shops with roller shutters
            s.hole(x, top - 2.5, w, 2.5, c, 0.12)
            s.times(1 - 0.16 * s.area(x - w / 2, top - 2.5, x + w / 2, top) * (np.sin(s.y * 2 * np.pi / 0.16) > 0))
            s.put(s.area(x - w / 2 - 0.2, top - 3.0, x + w / 2 + 0.2, top - 2.55), np.array(c) * 1.25)
        s.peel(s.spot(15.3, 4.0, 1.6, 0.9, 0), 0.2)
        s.streaks(0, 99, 0, 3.4, 0.42)
        for f in floors[1:]:
            s.streaks(0, 99, top - f + 0.3, 1.5, 0.22)
        windows(s, top, front, (122, 104, 82), (206, 194, 170))
        s.ground_dirt(top, 1.0)

    def bare(openings, xs):
        def paint(s):
            s.bricks(1.0, (156, 96, 72))
            s.put(np.clip(s.rough(3, 4), 0, 1), (170, 128, 102), 0.45)
            frame(s, xs)
            for f in floors[1:] + [y]:
                s.streaks(0, 99, top - f + 0.38, 1.6, 0.42, (184, 174, 156))
            s.streaks(0, 99, 0, 3.0, 0.35)
            for x in (s.w * 0.5 + 0.9,):  # a drain pipe and what it has leaked
                s.put(s.area(x - 0.07, 0.8, x + 0.07, 99), (170, 164, 150))
                s.times(1 - 0.35 * s.area(x + 0.07, 0.8, x + 0.2, 99, 0.05))
                s.streaks(x - 0.7, x + 0.7, 4.0, 5.0, 0.5, (90, 82, 70))
            windows(s, top, openings, (116, 100, 80))
            s.ground_dirt(top, 1.0)
        return paint
    m.skin("front", 16, 13.8, show)
    m.skin("side", 12, 13.8, bare(side, (0, 6, 12)), 0.85)
    m.skin("back", 16, 13.8, bare(back, (0, 5.3, 10.7, 16)), 0.75)

    def roof(s):
        s.roof((174, 164, 146), 2.6)
        s.put(s.spot(3.0, 3.0, 2.6, 0.9), (112, 108, 98), 0.6)
        s.put(s.spot(12.6, 8.6, 1.7, 0.9), (118, 112, 100), 0.5)
        s.put(s.area(9.6, 0.4, 15.2, 4.6, 0.05, 0.1), (134, 128, 120), 0.5)
        s.cloth(4.4, 8.9, 1.7, 2.6, [(138, 92, 80), (182, 164, 134), (96, 104, 104)], True, 0.25)
        s.cloth(1.7, 7.4, 1.5, 2.2, [(158, 148, 118), (180, 164, 126)], False, 0.2)
        s.put(np.clip(1 - np.abs(s.y - 6.0 + 0.6 * s.noise(2.5)) / 0.8, 0, 1), (196, 184, 160), 0.5)
    m.skin("roof", 15.5, 11.5, roof, 1.15)
    m.skin("rim", 16, 1.0, lambda s: (s.fill((186, 172, 148), 0.07, 1.0), s.put(s.area(-1, 0, 99, 0.29), (184, 172, 150)), s.times(1 - 0.3 * s.area(-1, 0.8, 99, 2, 0.3)), s.streaks(0, 99, 0.3, 0.7, 0.45), s.peel(s.spot(4, 0.7, 1.4, 0.9, 0), 0.4)), 0.8)
    misc(m), dish_skin(m), tank_skin(m, (176, 178, 172))
    m.skin("hut", 4, 2.6, lambda s: (s.bricks(1.0, (156, 96, 72)), s.put(np.maximum(s.area(-1, -1, 0.3, 9), s.area(3.7, -1, 9, 9)), CONCRETE), s.streaks(0, 9, 0, 1.4, 0.4, (184, 174, 156)), s.ground_dirt(2.6, 0.4)), 0.7)
    m.skin("hut_door", 4, 2.6, lambda s: (s.fill(tone, 0.07, 1.4), s.streaks(0, 9, 0, 1.6, 0.45), s.window(1.3, 0.5, 1.0, 2.1, "door", (106, 90, 72)), s.window(3.0, 0.7, 0.8, 0.8, "glass", (106, 90, 72))), 0.8)
    m.skin("hut_top", 4.4, 4.4, lambda s: (s.roof((182, 170, 150), 9), s.put(s.spot(2.4, 2.0, 1.2, 0.8), (110, 104, 94), 0.5)), 0.9)
    for name, c in (("rail0", (198, 184, 158)), ("rail1", (164, 116, 94)), ("rail2", (138, 154, 152))):
        m.skin(name, 3.2, 1.0, lambda s, c=c: (s.fill(c, 0.06, 0.7), s.put(s.area(-1, 0, 9, 0.14), (206, 196, 176)), s.times(1 - 0.16 * s.area(0.25, 0.3, 2.95, 0.85)), s.streaks(0, 9, 0.1, 0.9, 0.4)), 0.8)
    m.skin("floor", 3.2, 1.2, one((164, 150, 128)), 0.5)
    m.skin("closed", 3.2, 1.6, lambda s: (s.fill((132, 138, 132), 0.05), s.times(0.86 + 0.2 * (np.sin(s.x * 2 * np.pi / 0.4) > -0.4)), s.put(s.area(0.2, 0.25, 3.0, 1.2), (66, 70, 70), 0.7), [s.put(s.area(0.75 * n, 0, 0.75 * n + 0.09, 9), (156, 156, 146)) for n in range(5)]), 0.6)
    m.skin("cooler", 0.9, 0.7, lambda s: (s.fill((198, 194, 182), 0.05, 0.3), s.put(s.spot(0.4, 0.35, 0.28, 0.2, 0), (84, 82, 78)), s.streaks(0, 1, 0, 0.7, 0.4, (138, 96, 66))), 0.6)
    m.skin("awning", 4, 1.2, striped((142, 78, 62), (198, 180, 146), wide=0.8), 0.6)
    for n, c in enumerate([(206, 200, 188), (124, 140, 152), (172, 108, 92), (196, 168, 118)]):
        m.skin(f"cloth{n}", 0.8, 0.9, one(c, 0.09, 0.2), 0.3)

    flat_roof(m, 16, 12, y, 0.7, 0.25, ["front", "side", "back", "side"], (0, 1.2, 1.3))
    for turn, places in ((0, (-5.0, 5.0)), (np.pi, (-4.6,))):
        with m.at(turn=turn):
            for c, x in enumerate(places):
                for n, f in enumerate(floors[1:]):
                    a, b, z0, z1, q = x - 1.6, x + 1.6, 6.0, 7.15, 7.03
                    rail = f"rail{(n + c + (turn > 0)) % 3 if turn else [0, 1, 0, 0, 0, 2][n + 3 * c]}"
                    m.box(a, b, f - 0.16, f + 1.0, z0, z1, rail, l="0123" if turn == 0 else "012", without="kbt")
                    m.face([(a, f - 0.16, z0), (b, f - 0.16, z0), (b, f - 0.16, z1), (a, f - 0.16, z1)], "floor", m.all_of("floor"), "01")
                    if (n + c * 2) % 4 == 2:  # somebody has made a room of his balcony
                        m.box(a, b, f + 1.0, f + 2.65, z0, z1, "closed", "floor", l="012", without="kb")
                        continue
                    m.flat(a, b, z0, z1, f + 0.05, "floor", 0, 0.02, "012")
                    m.face([(b, f + 0.05, q), (a, f + 0.05, q), (a, f + 1, q), (b, f + 1, q)], rail, m.all_of(rail), "01")
                    m.face([(a, f + 1, z1), (b, f + 1, z1), (b, f + 1, q), (a, f + 1, q)], rail, [(0, 0.12), (3.2, 0.12), (3.2, 0.02), (0, 0.02)], "01")
                    if (n + c) % 2 == 0:
                        m.bar((a, f + 1.25, z1 + 0.3), (b, f + 1.25, z1 + 0.3), 0.04, "dark", "0", 2)
                        for i in range(4):
                            panel, u, h = f"cloth{(i * 3 + n + c) % 4}", a + 0.45 + i * 0.75, 0.75 + 0.2 * ((i * 7 + n) % 3)
                            m.face([(u - 0.3, f + 1.2 - h, z1 + 0.34), (u + 0.3, f + 1.2 - h, z1 + 0.34), (u + 0.3, f + 1.2, z1 + 0.3), (u - 0.3, f + 1.2, z1 + 0.3)], panel, m.all_of(panel), "01")
    for k, o in enumerate([front, side, back, side]):
        fittings(m, k * np.pi / 2, 8 if k % 2 else 6, [q for q in o if q[4] != "door"], ledge=k % 2 == 0)
    for turn, far, x, h in ((0, 6, -2.5, 4.2), (0, 6, 2.7, 7.4), (0, 6, -2.6, 10.3), (np.pi / 2, 8, 1.4, 7.5), (np.pi / 2, 8, -4.6, 10.6), (-np.pi / 2, 8, 1.5, 4.4), (np.pi, 6, 2.9, 10.4), (np.pi, 6, 6.2, 7.3)):
        with m.at(turn=turn):
            m.box(x - 0.45, x + 0.45, h, h + 0.65, far, far + 0.4, "cooler", "ledge", l="01", without="k")
    for x, w in ((-5.6, 3.8), (5.4, 4.0)):
        m.face([(x - w / 2, 2.55, 7.3), (x + w / 2, 2.6, 7.3), (x + w / 2, 3.0, 6), (x - w / 2, 3.0, 6)], "awning", m.all_of("awning"), "012")
    hut(m, -1.6, 2.4, -4.6, -0.6, y, 2.6, "hut", "hut_top", "hut_door")
    tank(m, -5.9, y, -4.2, 0.8, 1.6)
    tank(m, -4.0, y, -4.3, 0.8, 1.6)
    tank(m, -6.0, y, -2.3, 0.7, 1.4)
    tank(m, 0.4, y + 2.75, -3.2, 0.8, 1.5, "012", 0.2)
    for x, z, h, s in ((6.6, -4.9, 0, 0.6), (5.2, -5.0, 0, 0.6), (3.7, -5.0, 0, 0.5), (6.8, -3.2, 0, 0.5), (-1.0, -1.1, 2.75, 0.5), (6.9, 4.6, 0, 0.6), (-7.0, 4.9, 0, 0.5)):
        dish(m, x, y + h, z, 0.35, s)
    m.bar((1.9, y + 2.7, -4.1), (1.9, y + 5.6, -4.1), 0.07, "iron", "01", 3)
    for h, w in ((5.4, 0.7), (4.9, 0.9), (4.4, 1.1)):
        m.bar((1.9 - w, y + h, -4.1), (1.9 + w, y + h, -4.1), 0.05, "iron", "01", 2)
    for x in (3.2, 7.2):  # washing on the roof
        m.bar((x, y, 2.6), (x, y + 1.9, 2.6), 0.08, "wood", "01", 3)
    m.bar((3.2, y + 1.85, 2.6), (7.2, y + 1.85, 2.6), 0.04, "dark", "01", 2)
    for i in range(4):
        x, h = 3.8 + i * 0.95, (1.1, 0.8, 1.2, 0.9)[i]
        m.face([(x - 0.4, y + 1.85 - h, 2.75), (x + 0.4, y + 1.85 - h, 2.72), (x + 0.4, y + 1.85, 2.6), (x - 0.4, y + 1.85, 2.6)], f"cloth{i}", m.all_of(f"cloth{i}"), "01")
    return m


def arches(m, x0, bay, count, y0, y1, spring, wide, deep, panel, inner, l, steps, u=0.0, point=1.15):
    """A wall along x that looks along z, with open arches in it."""
    for n in range(count):
        a, c = x0 + n * bay, x0 + (n + 0.5) * bay
        b, r = a + bay, wide / 2
        t = np.linspace(-1, 1, steps + 1)
        arch = np.stack([c + r * np.sin(t * np.pi / 2), spring + r * point * np.cos(t * np.pi / 2) ** 0.92], 1)
        uv = lambda *p: [(u + x - x0, y1 - y) for x, y in p]
        for left, right in ((a, c - r), (c + r, b)):
            q = [(left, y0), (right, y0), (right, y1), (left, y1)]
            m.face([(x, y, 0) for x, y in q], panel, uv(*q), l)
        for (xa, ya), (xb, yb) in zip(arch[:-1], arch[1:]):
            q = [(xa, ya), (xb, yb), (xb, y1), (xa, y1)]
            m.face([(x, y, 0) for x, y in q], panel, uv(*q), l)
        ring = np.concatenate([[(c - r, y0)], arch, [(c + r, y0)]])
        far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(ring, axis=0).T))]) / 15 * m.panels[inner][0]
        for i in range(len(ring) - 1):
            (xa, ya), (xb, yb) = ring[i], ring[i + 1]
            m.face([(xa, ya, 0), (xa, ya, -deep), (xb, yb, -deep), (xb, yb, 0)], inner, [(far[i], 0.7), (far[i], 0), (far[i + 1], 0), (far[i + 1], 0.7)], l)


def mosque():
    m = Model("mosque", 1024, 15)
    white, sand = (212, 205, 188), (188, 158, 116)
    hall, low, roof_y = 7.9, 4.9, 7.2

    def ablaq(s, y0=0.0, high=0.55, joint=0.86):
        s.blocks(1.1, high, [white, sand], joint, 1.0, y0)
        s.put(np.clip(s.rough(2.4, 5) * 0.6 - 0.05, 0, 1), (196, 180, 150), 0.6)

    def tall(s, x, y, w, h):
        """A window under a round arch in a shallow niche."""
        far = np.hypot(s.x - x, np.minimum(0, s.y - y - w / 2 - 0.35))
        niche = np.clip((w / 2 + 0.35 - far) * s.px, 0, 1) * s.area(x - 9, -9, x + 9, y + h + 0.3)
        s.put(niche, (204, 194, 172))
        s.times(1 - 0.3 * niche * np.clip((far - w / 2 - 0.1) * 4, 0, 1) * (s.y < y + 1.2))
        far = np.hypot(s.x - x, np.minimum(0, s.y - y - w / 2))
        pane = np.clip((w / 2 - far) * s.px, 0, 1) * s.area(x - 9, -9, x + 9, y + h)
        s.put(pane, (64, 62, 58))
        lattice = (np.abs((s.x + s.y) / 0.3 % 1 - 0.5) < 0.17) | (np.abs((s.x - s.y) / 0.3 % 1 - 0.5) < 0.17)
        s.put(pane * lattice, (122, 104, 80), 0.75)
        s.times(1 - 0.45 * pane * np.clip(1 - (s.y - y) / 0.7, 0, 1))
        s.up -= 0.12 * niche + 0.12 * pane

    def side(s):
        ablaq(s)
        for x in np.arange(5) * (s.w / 5) + s.w / 10:
            tall(s, x, 2.6, 1.0, 2.7)
        s.put(s.area(-1, 0.62, 99, 0.95), (216, 208, 190))
        s.times(1 - 0.28 * s.area(-1, 0.95, 99, 1.15, 0.12))
        s.streaks(0, 99, 0, 2.8, 0.30)
        s.ground_dirt(hall, 1.0)
    m.skin("hall", 20, hall + 0.8, side)
    m.skin("hall_front", 20, hall + 0.8, lambda s: (ablaq(s), [tall(s, x, 2.6, 1.0, 2.5) for x in (4.6, 7.2, 12.8, 15.4)], tall(s, 10, 2.9, 1.9, 6), s.put(s.area(-1, 0.62, 99, 0.95), (216, 208, 190)), s.streaks(0, 99, 0, 2.6, 0.30), s.ground_dirt(hall, 0.6)), 0.8)

    def wall(s):
        ablaq(s)
        for x in np.arange(max(1, round(s.w / 2.5))) * 2.5 + 1.25:
            tall(s, x, 1.5, 0.75, 1.7)
        s.streaks(0, 99, 0, 2.0, 0.32)
        s.ground_dirt(low, 1.0)
    m.skin("low", 10, low + 0.8, wall, 0.9)

    def arcade(s):
        ablaq(s, 0, 0.45)
        for n in range(6):  # stones around the arches
            x = (n + 0.5) * 2.5
            far = np.hypot(s.x - x, (s.y - (low - 2.6)) / 1.15)
            ring = np.clip((0.28 - np.abs(far - 1.18)) * s.px, 0, 1) * (s.y < low - 2.6)
            wedge = np.floor(np.arctan2(s.y - (low - 2.6), s.x - x) / np.pi * 11) % 2
            s.c += ((np.array(white) + (np.array(sand) - white) * wedge[..., None]) - s.c) * ring[..., None]
        s.put(s.area(-1, 0, 99, 0.3), (214, 206, 188))
        s.times(1 - 0.25 * s.area(-1, 0.3, 99, 0.5, 0.1))
        s.streaks(0, 99, 0, 1.2, 0.3)
    m.skin("arcade", 15, low, arcade, 0.9)

    def gate(s):
        s.blocks(1.2, 0.55, [white, sand], 0.86)
        s.put(np.clip(s.rough(2.4, 5) * 0.6 - 0.05, 0, 1), (196, 180, 150), 0.6)
        for x0, x1, y0, y1 in ((0.12, 4.68, 0.35, 0.5), (0.12, 0.27, 0.35, 7.5), (4.53, 4.68, 0.35, 7.5)):  # a plain frame
            s.put(s.area(x0, y0, x1, y1), (226, 218, 200)), s.times(1 - 0.3 * s.area(x0, y1, x1, y1 + 0.12, 0.06))
        far = np.hypot(s.x - 2.4, (s.y - 3.7) / 1.2)
        ring = np.clip((0.36 - np.abs(far - 1.76)) * s.px, 0, 1) * (s.y < 3.7)
        wedge = np.floor(np.arctan2(s.y - 3.7, s.x - 2.4) / np.pi * 15) % 2
        s.c += ((np.array(white) + (np.array(sand) - white) * wedge[..., None]) - s.c) * ring[..., None]
        s.put(np.clip((1.4 - np.where(s.y < 3.7, far, np.abs(s.x - 2.4))) * s.px, 0, 1) * (s.y < 7.3), (70, 56, 42))  # from afar the gate is only painted
        s.streaks(0, 99, 0, 2.2, 0.32)
        s.ground_dirt(7.3, 0.9)
    m.skin("gate", 4.8, 8.1, gate, 0.9)
    m.skin("soffit", 9, 0.8, lambda s: (s.fill((186, 172, 148), 0.05, 0.8), s.times(1 - 0.08 * (np.sin(s.x * 2 * np.pi / 0.9) > 0))), 0.4)
    m.skin("inside", 10, low, lambda s: (s.fill((168, 152, 126), 0.05, 1.5), s.put(s.area(-1, 3.2, 99, 99), (138, 116, 90), 0.7)), 0.3)

    def paving(s):
        s.fill((196, 186, 166), 0.04, 2)
        s.blocks(1.0, 1.0, [(206, 197, 178)], 0.84)
        band = np.minimum(np.minimum(s.x, s.w - s.x), np.minimum(s.y, s.h - s.y))
        s.put((np.abs(band - 0.9) < 0.22).astype(float), (150, 112, 86), 0.75)
        s.put((np.abs(np.hypot(s.x - s.w / 2, s.y - s.h / 2) - 2.0) < 0.2).astype(float), (150, 112, 86), 0.75)
        s.put(np.clip(s.rough(1.8, 5) - 0.1, 0, 1), DUST, 0.45)
    m.skin("court", 15, 6.5, paving, 0.9)

    def roof(s):
        s.roof((190, 178, 156), 3.2)
        far = np.hypot(s.x - s.w / 2, s.y - s.h / 2)
        s.put(np.clip(1 - np.abs(far - 5.2) / (0.7 + 0.3 * s.noise(1)), 0, 1), (136, 124, 106), 0.5)
        s.put(s.area(17.6, 1.0, 18.8, 2.4), (120, 110, 98), 0.9)
    m.skin("roof", 19.3, 10.3, roof, 0.95)
    m.skin("low_roof", 20, 3.4, lambda s: (s.roof((188, 174, 150), 2.5), s.cloth(13.0, 1.6, 2.6, 1.2, [(140, 74, 62), (180, 150, 112)], False, 0.3)), 0.9)
    m.skin("rim", 20, 1.0, lambda s: (s.fill((204, 194, 174), 0.05, 1.0), s.times(1 - 0.12 * (np.abs(s.x / 0.9 % 1 - 0.5) > 0.46)), s.streaks(0, 99, 0.3, 0.7, 0.45)), 0.6)
    m.skin("merlon", 0.8, 0.8, lambda s: (s.fill((210, 200, 180), 0.06, 0.4), s.streaks(0, 1, 0, 0.8, 0.4)), 0.7)

    def dome(s):
        """Ribs of stone that run to the top, darker in between; the wind has left dust on one side."""
        s.fill((206, 197, 176), 0.04, 2.0)
        ribs = np.abs((s.x / s.w * 32) % 1 - 0.5) * 2
        s.times(1.03 - 0.20 * ribs ** 3)
        s.up += 0.05 * (1 - ribs ** 2)
        course = np.floor(s.y / 0.62)
        s.times(1 - 0.10 * (np.abs(s.y / 0.62 - course - 0.5) > 0.44))
        s.put(np.clip(s.noise(5, 9) * 0.7 + 0.1, 0, 1), (184, 158, 118), 0.45)
        s.streaks(0, 99, 0.6, 6.0, 0.40, (112, 98, 80), 0.3)
        s.put(s.area(-1, s.h - 0.7, 99, s.h - 0.2), sand, 0.9)
    m.skin("dome", 28, 7.4, dome, 0.62)

    def drum(s):
        s.blocks(1.1, 0.5, [white, sand], 0.86)
        for n in range(12):
            tall(s, (n + 0.5) * s.w / 12, 0.55, 0.7, 1.1)
        s.streaks(0, 99, 0, 1.6, 0.3)
    m.skin("drum", 28.8, 2.2, drum, 0.62)

    def shaft(s):
        ablaq(s, 0, 0.6)
        s.streaks(0, 99, 0, 5, 0.3)
        for n in range(4):
            tall(s, (n + 0.5) * s.w / 4, 1.6, 0.42, 1.5)
        s.ground_dirt(s.h - 0.8, 1.2)
    m.skin("shaft4", 12.8, 10.4, shaft, 0.75)

    def shaft8(s):
        s.fill(white, 0.04, 1.5)
        s.blocks(0.9, 0.5, [(214, 206, 188)], 0.86)
        for y in (0.3, s.h - 0.7):
            s.put(s.area(-1, y, 99, y + 0.4), sand)
        for n in range(8):
            tall(s, (n + 0.5) * s.w / 8, 2.0 if s.h > 5 else 1.2, 0.36, 1.6)
        s.streaks(0, 99, 0, 4, 0.32)
    m.skin("shaft8", 8.8, 7.4, shaft8, 0.75)
    m.skin("shaft", 6.0, 5.6, shaft8, 0.75)

    def corbel(s):
        s.fill((206, 194, 170), 0.04, 0.6)
        s.times(1 - 0.30 * (np.abs((s.x / 0.42 + 0.5 * (np.floor(s.y / 0.3) % 2)) % 1 - 0.5) > 0.30))
        s.streaks(0, 99, 0, 0.8, 0.3)
    m.skin("corbel", 10, 0.9, corbel, 0.7)
    m.skin("rail", 10, 0.9, lambda s: (s.fill((210, 200, 180), 0.04, 0.6), s.put(s.area(-1, 0.22, 99, 0.72) * (np.abs(s.x / 0.42 % 1 - 0.5) < 0.30), (128, 112, 90), 0.8), s.streaks(0, 99, 0, 0.9, 0.35)), 0.7)
    m.skin("floor", 3.4, 3.4, one((190, 176, 152)), 0.4)
    m.skin("bulb", 6, 2.6, lambda s: (s.fill((202, 194, 174), 0.05, 1), s.streaks(0, 9, 0.2, 2.2, 0.4)), 0.6)
    m.skin("copper", 1, 1, one((128, 118, 78), rough=0.6, metal=0.4), 0.4)
    m.skin("water", 2, 2, lambda s: (s.fill((74, 96, 94), 0.05, 0.8), s.r.fill(0.35)), 0.4)
    m.skin("door", 2.6, 4.0, lambda s: (s.fill((98, 72, 50), 0.08, 0.8), [s.put(s.area(0.15 + 0.62 * a, 0.3 + 0.75 * b, 0.62 + 0.62 * a, 0.88 + 0.75 * b), (124, 94, 64), 0.8) for a in range(4) for b in range(5)], s.put(s.area(1.27, 0, 1.33, 9), (50, 38, 28))), 0.7)

    # The prayer hall.
    with m.at(z=-4.5):
        flat_roof(m, 20, 11, roof_y, hall - roof_y, 0.35, ["hall_front", "hall", "hall", "hall"], (9, 0, 0), l3=True)
        for k in range(4):
            long, far = (20, 5.5) if k % 2 == 0 else (11, 10)
            with m.at(turn=k * np.pi / 2):
                for l, count in (("0", int(long / 0.9)), ("1", int(long / 1.25))):
                    step = long / count
                    for n in range(count):
                        x, w = -long / 2 + (n + 0.5) * step, step * 0.34
                        outer, inner = far - 0.02, far - 0.33
                        q = [(x - w, hall, outer), (x + w, hall, outer), (x + w * 0.35, hall + 0.75, far - 0.13), (x - w * 0.35, hall + 0.75, far - 0.13)]
                        m.face(q, "merlon", m.all_of("merlon"), l)
                        q = [(x + w, hall, inner), (x - w, hall, inner), (x - w * 0.35, hall + 0.75, far - 0.22), (x + w * 0.35, hall + 0.75, far - 0.22)]
                        m.face(q, "merlon", m.all_of("merlon"), l)
                        if l == "0":
                            for s in (-1, 1):
                                q = [(x + s * w, hall, outer), (x + s * w, hall, inner), (x + s * w * 0.35, hall + 0.75, far - 0.22), (x + s * w * 0.35, hall + 0.75, far - 0.13)]
                                m.face(q if s > 0 else q[::-1], "merlon", m.all_of("merlon"), l)
        # Its dome, with a point as in Cairo.
        with m.at(y=roof_y):
            t = np.linspace(0, 1, 11)
            shape = np.stack([4.5 * np.cos(t * np.pi / 2) ** 0.80, 2.45 + 5.5 * np.sin(t * np.pi / 2) ** 1.02], 1)
            shape[-1] = (0.0, 7.98)
            for l, sides, every in (("0", 32, 1), ("1", 24, 2), ("2", 14, 2), ("3", 9, 5)):
                m.turned([(4.6, -0.02), (4.6, 2.1)], sides, "drum", l)
                if l != "3":
                    m.turned([(4.6, 2.1), (4.85, 2.2), (4.85, 2.4), (4.5, 2.45)][0 if l == "0" else 1:], sides, "dome", l, (0, 0.92, 1, 1), smooth=False)
                m.turned(shape[::every], sides, "dome", l, (0, 0, 1, 0.92))
            m.bar((0, 7.9, 0), (0, 9.5, 0), 0.13, "copper", "012", 4, 0.05)
            for y, r in ((8.35, 0.24), (8.8, 0.16)):
                m.turned([(0.03, y - r), (r, y), (0.03, y + r)], 6, "copper", "01")
            a = np.linspace(0.5, 2 * np.pi - 0.5, 7)  # the crescent, open at the top
            for a0, a1 in zip(a[:-1], a[1:]):
                p = [(r * np.sin(q), 9.75 - r * np.cos(q - np.pi) * -1 + d, 0) for q, r, d in ((a0, 0.38, 0), (a1, 0.38, 0), (a1, 0.27, 0.07), (a0, 0.27, 0.07))]
                m.face(p, "copper", m.all_of("copper"), "0")

    # The court with arcades on three sides.
    x0, z0, z1, e = 7.5, 1.0, 7.0, 9.8
    m.flat(-x0, x0, z0, z1 + 0.5, 0.12, "court", 0, 0, "0123")
    for a, b, l in ((-e, -2.3, "0123"), (2.3, e, "0123")):
        m.wall(a, b, -0.8, low, e, "low", 0 if a < 0 else 0.0, 0, l)
    for s in (-1, 1):
        with m.at(turn=s * np.pi / 2):
            m.wall(-e if s > 0 else z0, -z0 if s > 0 else e, -0.8, low, e, "low", 0, 0, "0123")
    for l, steps in (("0", 10), ("1", 6), ("2", 3)):
        with m.at(z=z1, turn=np.pi):
            arches(m, -x0, 2.5, 6, 0.1, low, 2.6, 1.8, 0.6, "arcade", "soffit", l, steps)
        for s in (-1, 1):
            with m.at(x=s * x0, turn=-s * np.pi / 2):
                a = z0 if s < 0 else -z1
                with m.at(x=(z0 + z1) / 2 * (-1 if s < 0 else 1) * 1.0):
                    arches(m, -3.0, 3.0, 2, 0.1, low, 2.6, 2.1, 0.6, "arcade", "soffit", l, steps, 0, 1.0)
    # Behind the arches: the inner side of the outer walls, and the floor.
    m.face([(e - 0.3, 0.1, e - 0.3), (-e + 0.3, 0.1, e - 0.3), (-e + 0.3, low, e - 0.3), (e - 0.3, low, e - 0.3)], "inside", m.all_of("inside"), "012")
    for s in (-1, 1):
        q = [(s * (e - 0.3), 0.1, z0), (s * (e - 0.3), 0.1, e - 0.3), (s * (e - 0.3), low, e - 0.3), (s * (e - 0.3), low, z0)]
        m.face(q if s < 0 else [q[1], q[0], q[3], q[2]], "inside", m.all_of("inside"), "012")
        m.face([(min(s * x0, s * e), 0.11, e), (max(s * x0, s * e), 0.11, e), (max(s * x0, s * e), 0.11, z0), (min(s * x0, s * e), 0.11, z0)], "floor", m.all_of("floor"), "012")
    m.face([(-x0, 0.11, e), (x0, 0.11, e), (x0, 0.11, z1), (-x0, 0.11, z1)], "floor", m.all_of("floor"), "012")
    m.face([(-e, low, e), (e, low, e), (e, low, z1), (-e, low, z1)], "low_roof", [(0, 2.8), (19.6, 2.8), (19.6, 0), (0, 0)])
    for s in (-1, 1):
        a, b = sorted((s * x0, s * e))
        m.face([(a, low, z1), (b, low, z1), (b, low, z0), (a, low, z0)], "low_roof", [(0.2, 2.4), (0.2, 0.1), (6.2, 0.1), (6.2, 2.4)])
    # A low wall along the edges of the arcade roofs.
    for a, b, c, d in ((-e, -2.4, e - 0.28, e), (2.4, e, e - 0.28, e), (-x0, x0, z1, z1 + 0.25), (-e, -e + 0.28, z0, e - 0.28), (e - 0.28, e, z0, e - 0.28), (-x0 - 0.25, -x0, z0, z1), (x0, x0 + 0.25, z0, z1)):
        m.box(a, b, low - 0.02, low + 0.42, c, d, "rim", l="012", without="b")
    # The gate.
    for l, steps in (("0", 12), ("1", 8), ("2", 4)):
        with m.at(z=10.0):
            arches(m, -2.4, 4.8, 1, -0.8, 7.3, 3.6, 2.8, 1.3, "gate", "soffit", l, steps, 0.0, 1.2)
    m.face([(-1.4, 0, 8.7), (1.4, 0, 8.7), (1.4, 5.6, 8.7), (-1.4, 5.6, 8.7)], "door", m.all_of("door"), "012")
    m.face([(-2.4, -0.8, 10), (2.4, -0.8, 10), (2.4, 7.3, 10), (-2.4, 7.3, 10)], "gate", m.all_of("gate"), "3")
    m.box(-2.4, 2.4, low - 0.1, 7.3, 8.3, 10, "merlon", "floor", l="012", without="bf")
    for s in (-1, 1):
        m.face([(s * 2.4, -0.8, 10), (s * 2.4, -0.8, 9.6), (s * 2.4, low, 9.6), (s * 2.4, low, 10)][::s], "merlon", m.all_of("merlon"), "01")
    for l, count in (("0", 6), ("1", 5)):
        for n in range(count):
            x, w = -2.4 + (n + 0.5) * 4.8 / count, 0.3
            for z in (9.95,):
                m.face([(x - w, 7.3, z), (x + w, 7.3, z), (x + w * 0.35, 8.0, z - 0.1), (x - w * 0.35, 8.0, z - 0.1)], "merlon", m.all_of("merlon"), l)
                m.face([(x + w, 7.3, z - 0.3), (x - w, 7.3, z - 0.3), (x - w * 0.35, 8.0, z - 0.2), (x + w * 0.35, 8.0, z - 0.2)], "merlon", m.all_of("merlon"), l)
    # Where people wash before they pray.
    with m.at(0, 0.12, 4.1):
        m.turned([(1.15, 0), (1.15, 0.65)], 8, "corbel", "012", smooth=False)
        m.turned([(1.15, 0.65), (0.92, 0.65), (0.92, 0.5)], 8, "corbel", "01", (0, 0, 1, 0.4), smooth=False)
        m.lid(0.95, 0.5, 8, "water", "01"), m.lid(1.15, 0.65, 8, "water", "2")
        m.turned([(0.16, 0.4), (0.14, 1.1), (0.4, 1.25)], 6, "corbel", "01")

    # The minaret: square, then eight sides, then round.
    with m.at(-8.0, 0, 8.0):
        for k in range(4):
            with m.at(turn=k * np.pi / 2):
                m.face([(-1.6, -0.8, 1.6), (1.6, -0.8, 1.6), (1.6, 9.6, 1.6), (-1.6, 9.6, 1.6)], "shaft4", [(3.2 * k, 10.4), (3.2 * k + 3.2, 10.4), (3.2 * k + 3.2, 0), (3.2 * k, 0)])
        eighth = np.pi / 8
        for k in range(4):  # from four corners to eight
            with m.at(turn=k * np.pi / 2):
                r = 1.42 * np.cos(eighth)
                h = 1.42 * np.sin(eighth)
                m.face([(-1.6, 9.6, 1.6), (1.6, 9.6, 1.6), (h, 10.6, r), (-h, 10.6, r)], "merlon", m.all_of("merlon"), "012")
                m.face([(1.6, 9.6, 1.6), (r, 10.6, h), (h, 10.6, r)], "merlon", [(0.4, 0.8), (0.8, 0), (0, 0)], "012")
        eight = lambda profile, panel, l, part=(0, 0, 1, 1): m.turned(profile, 8, panel, l, part, False, eighth)
        eight([(1.42, 10.6), (1.34, 17.0)], "shaft8", "012")
        m.turned([(1.42, 9.6), (1.0, 22.6), (0.9, 23.4), (0, 26.1)][:4], 4, "shaft8", "3", (0, 0, 1, 1), False, np.pi / 4)

        def balcony(y, inner, outer, sides, l, start):
            m.turned([(inner, y - 0.9), (outer, y)], sides, "corbel", l, smooth=False, start=start)
            m.turned([(outer, y), (outer, y + 0.85)], sides, "rail", l, smooth=False, start=start)
            if l != "2":
                m.turned([(outer, y + 0.85), (outer - 0.14, y + 0.85), (outer - 0.14, y + 0.05)], sides, "rail", l, (0, 0, 1, 0.9), smooth=False, start=start)
            m.lid(outer - 0.05, y + 0.06, sides, "floor", l, start)
        for l in "012":
            balcony(17.2, 1.34, 2.05, 8, l, eighth)
            balcony(22.0, 0.86, 1.45, {"0": 12, "1": 8, "2": 6}[l], l, eighth)
            m.turned([(0.98, 17.2), (0.88, 21.6)], {"0": 14, "1": 9, "2": 6}[l], "shaft", l)
        for k in range(8):  # thin columns carry the top
            a = k * np.pi / 4
            m.bar((0.66 * np.sin(a), 22.0, 0.66 * np.cos(a)), (0.66 * np.sin(a), 23.7, 0.66 * np.cos(a)), 0.2, "merlon", "0" if k % 2 else "01", 3)
        m.turned([(0.62, 22), (0.62, 23.7)], 5, "merlon", "2")
        for l, sides in (("0", 12), ("1", 8), ("2", 6)):
            m.turned([(0.55, 23.65), (0.95, 23.8), (0.95, 23.95), (0.5, 24.1)], sides, "corbel", l, smooth=False)
            m.turned([(0.5, 24.05), (0.74, 24.55), (0.52, 25.1), (0.12, 25.6)] if l != "2" else [(0.6, 24.1), (0.7, 24.6), (0.1, 25.6)], sides, "bulb", l)
        m.bar((0, 25.5, 0), (0, 26.5, 0), 0.10, "copper", "01", 3, 0.03)
        m.turned([(0.02, 25.75), (0.15, 25.9), (0.02, 26.05)], 5, "copper", "0")
    return m


def dovecote():
    m = Model("dovecote", 512, 16)
    lime = (212, 203, 184)

    def cone(rows, start, step, around, w0):
        def paint(s):
            s.fill(lime, 0.06, 1.4)
            s.put(np.clip(s.rough(1.6, 5) * 0.8 - 0.1, 0, 1), (176, 150, 114), 0.8)  # mud where the lime is gone
            s.times(1 + 0.05 * s.noise(3, 0.25))
            s.up += 0.03 * s.rough(0.8, 3)
            for r in range(rows):
                y = start + r * step
                for n in range(around):
                    x, y1 = (n + 0.5 * (r % 2) + 0.25 + s.dice.uniform(-0.12, 0.12)) * s.w / around, y + s.dice.uniform(-0.05, 0.05)
                    far, size = np.hypot((s.x - x) * 1.15, s.y - y1), s.dice.uniform(0.068, 0.092)
                    s.put(np.clip((size + 0.05 - far) * s.px, 0, 1), (186, 168, 140), 0.5)
                    s.put(np.clip((size - far) * s.px + 0.5, 0, 1), (66, 56, 48), s.dice.uniform(0.7, 1.0))
                    s.up -= 0.06 * np.clip((size - far) * s.px, 0, 1)
                    s.put(s.area(x - 0.05, y1 + 0.10, x + 0.05, y1 + s.dice.uniform(0.2, 0.55), 0.05), (158, 144, 122), 0.5)  # droppings
                if r % 3 == 2:
                    s.put(s.area(-1, y + step * 0.42, 99, y + step * 0.62, 0.05), (180, 160, 128), 0.6)
            s.streaks(0, 99, 0, s.h * 0.5, 0.3, (140, 118, 90))
        return paint
    m.skin("tower", 11, 7.6, cone(11, 1.25, 0.56, 26, 11), 0.9)
    m.skin("small", 6, 4.9, cone(7, 0.95, 0.52, 14, 6), 0.9)

    def base(s):
        s.fill(lime, 0.06, 1.6)
        s.put(np.clip(s.rough(1.8, 5) * 0.8, 0, 1), (176, 148, 110), 0.7)
        s.up += 0.015 * s.rough(0.6, 3)
        s.streaks(0, 99, 0, 2.4, 0.4, (140, 118, 90))
        s.window(s.w * 0.5, 1.15, 0.95, 1.85, "door", (112, 86, 60))
        s.ground_dirt(3.0, 1.0)
    m.skin("base", 6, 3.8, base, 0.9)

    def top(s):
        s.fill((190, 172, 140), 0.06, 1.2)
        s.put(np.clip(s.rough(1.0, 5) + 0.2, 0, 1), (166, 142, 106), 0.6)
        s.put(np.clip(s.grain() - 1.6, 0, 1), (222, 216, 200), 0.8)
    m.skin("top", 5.6, 5.6, top, 0.8)
    m.skin("cap", 1.4, 1.4, lambda s: (s.fill((196, 184, 160), 0.05, 0.6), s.put(s.spot(0.7, 0.7, 0.42, 0.2, 0.1), (58, 50, 44))), 0.6)
    m.skin("stick", 0.3, 0.6, one((112, 88, 62)), 0.5)

    t = 0.22
    m.box(-3, 3, -0.8, 3.0, -3, 3, "base", "top", l="0123", taper=t)
    m.box(-2.92, 2.92, 2.96, 3.35, -2.92, 2.92, "cap", "top", l="0", without="b", taper=0.12)

    def tower(x, z, y0, y1, r0, r1, panel, sides, rings, l, seed):
        s = np.linspace(0, 1, rings + 1)
        shape = [(r0 + (r1 - r0) * q ** 0.85 + 0.10 * r0 * np.sin(q * np.pi), y0 + (y1 - y0) * q) for q in s]
        shape.append((r1 * 0.55, y1 + r1 * 0.35))
        with m.at(x, 0, z, seed):
            m.turned(shape, sides, panel, l)
            if l != "3":
                m.lid(r1 * 0.56, y1 + r1 * 0.35, 6 if l == "0" else 5, "cap", l)
    small = [(-1.75, 1.75, 7.6), (1.8, 1.7, 8.1), (1.7, -1.8, 7.3), (-1.8, -1.7, 7.9)]
    for l, a, b, c, d in (("0", 18, 7, 12, 5), ("1", 12, 4, 8, 2), ("2", 8, 3, 6, 1)):
        tower(0, 0, 2.9, 10.7, 2.05, 0.75, "tower", a, b, l, 0.0)
        for n, (x, z, h) in enumerate(small):
            tower(x, z, 2.9, h, 1.05, 0.48, "small", c, d, l, n * 1.3)
    m.turned([(2.2, 2.9), (0.45, 10.9)], 5, "tower", "3")
    for x, z, h in small:
        with m.at(x, 0, z, 0.4):
            m.turned([(1.15, 2.9), (0.0, h + 1.2)], 4, "small", "3")
    # Sticks where the birds land, and where the keeper climbs.
    for r in range(5):
        y, count = 4.6 + r * 1.35, 7
        radius = 2.05 - 1.3 * ((y - 2.9) / 7.8) ** 0.85 + 0.2 * np.sin((y - 2.9) / 7.8 * np.pi)
        for n in range(count):
            a = (n + 0.5 * (r % 2)) * 2 * np.pi / count
            m.bar((radius * 0.9 * np.sin(a), y, radius * 0.9 * np.cos(a)), ((radius + 0.42) * np.sin(a), y + 0.05, (radius + 0.42) * np.cos(a)), 0.065, "stick", "01" if r in (2, 3, 4) else "0", 2)
    for x, z, h in small:
        for y in (h - 0.9, h - 2.2):
            for a in (0.4, 2.0, 3.6, 5.2):
                m.bar((x + 0.5 * np.sin(a), y, z + 0.5 * np.cos(a)), (x + 1.05 * np.sin(a), y + 0.05, z + 1.0 * np.cos(a)), 0.06, "stick", "0", 2)
    return m


def felucca():
    m = Model("felucca", 512, 17)

    def hull(s):
        """v is the height below 1.4 m; the coloured planks follow the upper edge of the boat."""
        below = s.y - (1.4 - lines((s.x - 5.5) / 5.5)[1])
        s.fill((200, 194, 178), 0.05, 1.5)
        s.put((below < 0.24) * 1.0, (84, 112, 120))
        s.put(((below > 0.24) & (below < 0.32)) * 1.0, (158, 98, 76))
        s.times(1 - 0.22 * np.clip(1 - np.abs((below / 0.2 + 0.4) % 1 - 0.5) * s.px * 0.2, 0, 1))
        s.put(np.clip(s.rough(1.0, 5) - 0.15, 0, 1), (150, 122, 90), 0.6)
        s.put(np.clip((s.y - 1.27 + 0.04 * s.noise(0.5)) * 12, 0, 1), (92, 80, 62), 0.85)  # below the water: tar and weed
        s.streaks(0, 99, 0.3, 0.7, 0.4, (120, 84, 60))

    def lines(t):
        """Half the width, the upper edge and the keel, from stern (-1) to bow (1)."""
        beam = 1.35 * (1 - np.abs(np.clip((t + 0.12) / np.where(t > -0.12, 1.12, 1.45), -1, 1)) ** 2.5)
        return np.maximum(beam, 0.02), 0.62 + 0.75 * np.clip(t, 0, 1) ** 2.2 + 0.28 * np.clip(-t, 0, 1) ** 2, -0.42 + 0.62 * np.clip(np.abs(t) - 0.55, 0, 1) ** 1.3 * (1 + (t > 0) * 0.5)
    m.skin("hull", 11, 1.85, hull, 1.2)

    def deck(s):
        boards((154, 122, 86), 0.18, True)(s)
        s.put(np.clip(s.rough(0.9, 4) - 0.2, 0, 1), (112, 88, 62), 0.6)
        for x in np.arange(1, 10.5, 0.8):
            s.times(1 - 0.3 * s.area(x, -1, x + 0.1, 9))
    m.skin("deck", 10.5, 2.2, deck, 1.1)
    m.skin("inner", 11, 0.6, boards((132, 104, 74), 0.15, True), 0.7)
    m.skin("rail", 11, 0.3, one((142, 108, 72), 0.1, 0.6), 0.6)
    m.skin("wood", 0.5, 6, boards((138, 106, 70), 0.2), 0.7)
    m.skin("rope", 0.3, 0.6, one((150, 134, 104)), 0.4)

    def sail(s):
        s.fill((218, 208, 184), 0.03, 2.5)
        for n in range(1, 14):  # sewn of narrow lengths of cotton
            line = np.abs(s.x - n * 0.72 + 0.02 * s.noise(1.5))
            s.times(1 - 0.17 * np.clip(1.3 - line * s.px * 0.8, 0, 1))
            s.up += 0.008 * np.clip(1 - line * 8, 0, 1)
        s.put(np.clip(s.rough(2.4, 5) - 0.05, 0, 1), (186, 164, 126), 0.6)
        for x, y, w, h, c in ((3.2, 5.2, 1.1, 0.9, (196, 178, 142)), (6.4, 7.4, 0.8, 1.2, (170, 150, 118)), (2.2, 8.6, 0.9, 0.7, (222, 214, 196)), (7.8, 9.2, 0.7, 0.7, (148, 132, 108))):
            s.put(s.area(x - w / 2, y - h / 2, x + w / 2, y + h / 2), c, 0.75)
        s.streaks(0, 99, 0, 7, 0.22, (150, 126, 90), 0.3)
        s.times(1 + 0.05 * s.noise(1.3, 5))
        s.put(s.area(-1, s.h - 1.0, 99, 99, 0.5), (150, 126, 92), 0.4)
    m.skin("sail", 8, 9, sail, 0.85)
    m.skin("load", 1.0, 0.7, lambda s: (s.fill((176, 152, 108), 0.08, 0.4), s.times(1 + 0.12 * np.sin(s.x * 2 * np.pi / 0.2))), 0.7)

    for l, n in (("0", 14), ("1", 9), ("2", 5), ("3", 3)):
        t = np.linspace(-1, 1, n + 1)
        beam, top, keel = lines(t)
        x = 5.5 * t
        for s in (1, -1):
            rows = [np.stack([x, top, s * beam], 1), np.stack([x, 0.45 * top + 0.55 * keel, s * beam * 0.90], 1), np.stack([x, 0.10 * top + 0.90 * keel, s * beam * 0.55], 1), np.stack([x, keel, 0 * x], 1)]
            if l in "23":
                rows = [rows[0], rows[-1]] if l == "3" else [rows[0], rows[1], rows[3]]
            sheet_ = np.stack(rows, 1)
            show = np.stack([sheet_[..., 0] + 5.5, 1.4 - sheet_[..., 1]], 2)
            m.grid(sheet_[::s], "hull", l, show=show[::s])
            if l != "3":
                w = 0.13
                m.grid(np.stack([np.stack([x, top + 0.02, s * np.maximum(beam - w, 0)], 1), np.stack([x, top + 0.02, s * (beam + 0.04)], 1)], 1)[::1 if s > 0 else -1], "rail", l, (0, 0, 1, 1), np.tile([0.0, 1, 0], (n + 1, 2, 1)))
            if l in "01":
                inner = np.stack([np.stack([x, top, s * np.maximum(beam - 0.13, 0)], 1), np.stack([x, 0 * x + 0.20 + 0.3 * np.clip(np.abs(t) - 0.6, 0, 1), s * np.maximum(beam - 0.25, 0)], 1)], 1)
                m.grid(inner[::-1] if s > 0 else inner, "inner", l)
        y = 0.20 + 0.3 * np.clip(np.abs(t) - 0.6, 0, 1) if l != "3" else top - 0.1
        b = np.maximum(beam - (0.2 if l != "3" else 0.02), 0)
        m.grid(np.stack([np.stack([x, y, -b], 1), np.stack([x, y, b], 1)], 1), "deck", l)
    # Decks at both ends and a bench.
    for a, b, y in ((3.0, 4.6, 0.72), (-4.9, -3.4, 0.62)):
        wa, wb = lines(np.array([a / 5.5]))[0][0] - 0.12, lines(np.array([b / 5.5]))[0][0] - 0.10
        m.face([(a, y, wa), (b, y, wb), (b, y, -wb), (a, y, -wa)], "deck", [(2, 2), (3.6, 2), (3.6, 0.2), (2, 0.2)], "012")
        near, wide = (a, wa) if a > 0 else (b, wb)
        q = [(near, 0.2, wide), (near, 0.2, -wide), (near, y, -wide), (near, y, wide)]
        m.face(q if a < 0 else [q[1], q[0], q[3], q[2]], "inner", [(0, 0.6), (2, 0.6), (2, 0), (0, 0)], "01")
    m.box(-1.6, -1.25, 0.45, 0.55, -1.15, 1.15, "wood", l="01", without="bfk")
    m.box(-3.0, -2.65, 0.45, 0.55, -1.05, 1.05, "wood", l="01", without="bfk")
    for x, z, w, d, h, turn in ((0.6, 0.45, 0.9, 0.7, 0.45, 0.2), (0.5, -0.5, 0.8, 0.6, 0.38, -0.3), (-0.4, 0.55, 0.7, 0.6, 0.35, 0.5)):
        with m.at(x, 0.2, z, turn):
            m.box(-w / 2, w / 2, 0, h, -d / 2, d / 2, "load", l="01", without="b", taper=0.06)
    # The mast leans forward, the long yard hangs across it, and the sail is out to one side.
    foot, head = np.array([1.5, 0.1, 0.0]), np.array([1.95, 6.6, 0.0])
    m.bar(foot, head, 0.24, "wood", "0123", 5, 0.14)
    tack, peak = np.array([4.3, 1.75, -0.75]), np.array([-1.7, 12.0, 1.0])
    m.bar(tack + (tack - peak) * 0.03, (tack + peak) * 0.5, 0.11, "wood", "012", 4, 0.17)
    m.bar((tack + peak) * 0.5, peak + (peak - tack) * 0.03, 0.17, "wood", "012", 4, 0.06)
    sheet_end = np.array([-4.3, 1.55, 1.9])
    for l, n in (("0", 9), ("1", 6), ("2", 4), ("3", 2)):
        a, b = np.meshgrid(np.linspace(0, 1, n + 1), np.linspace(0, 1, n + 1), indexing="ij")
        # From the yard (b = 0) down to the foot of the sail (b = 1), closing to a point at the tack.
        yard, low = peak + (tack - peak) * a[..., None], sheet_end + (tack - sheet_end) * a[..., None]
        p = yard + (low - yard) * b[..., None]
        belly = 1.15 * np.sin(np.pi * np.clip(b, 0, 1) ** 0.8) * np.sin(np.pi * (0.10 + 0.90 * (1 - a)) * 0.92) * (1 - a) ** 0.35
        p += np.array([0.10, -0.05, 1.0]) * belly[..., None]
        p[..., 1] += 0.35 * b ** 4 * np.sin(np.pi * a)
        m.grid(p, "sail", l)
    for a, b in ((head, (-2.2, 0.7, 1.15)), (head, (-1.4, 0.65, -1.2)), (sheet_end, (-4.2, 0.75, 0.55)), (head, (4.9, 1.2, 0))):
        m.bar(a, b, 0.035, "rope", "01", 2)
    m.bar((5.5, -0.3, 0), (5.62, 1.62, 0), 0.14, "wood", "012", 3)
    # Rudder and tiller.
    m.face([(-5.45, -0.5, 0), (-5.95, -0.5, 0), (-5.85, 0.95, 0), (-5.45, 1.0, 0)], "wood", [(0, 1.5), (0.5, 1.5), (0.5, 0), (0, 0)], "012")
    m.bar((-5.7, 1.0, 0), (-4.2, 1.15, 0.25), 0.08, "wood", "01", 3)
    return m


def reeds():
    m = Model("reeds", 512, 18)
    m.deep = 0.72

    def leaf(s):
        """Green at the foot, straw at the tips, brown where last year's leaves stand. x picks the kind of blade."""
        down = s.y / s.h
        s.fill((116, 126, 76), 0.05, 0.4)
        s.put(np.clip(1.05 - down * 1.7, 0, 1) * np.ones_like(s.up), (170, 160, 112), 0.7)
        s.put(np.clip(down * 1.9 - 0.9, 0, 1) * np.ones_like(s.up), (84, 90, 54), 0.8)
        kind = np.floor(s.x / s.w * 4)
        s.put((kind == 1) * 1.0, (164, 144, 94), 0.55)
        s.put((kind == 2) * 1.0, (84, 106, 54), 0.40)
        s.times(1 + 0.12 * s.noise(0.05, 0.9))
        # A triangle is a sheaf of three leaves that meet at the tip. The outer ones end lower, in front of the dark inside.
        across = (s.x / s.w * 4 - kind - 0.5) / 0.38 / down.clip(0.02)
        side = np.abs(across) > 0.36
        s.times(np.where(side, np.where(across > 0, 0.80, 0.92), 1.14) - 0.42 * np.clip(1 - np.abs(np.abs(across) - 0.36) / 0.10, 0, 1) * np.clip(down * 3 - 0.4, 0, 1))
        s.put(np.clip(down * 2.2 - 1.6, 0, 1) * np.ones_like(s.up), (70, 70, 46), 0.45)
    m.skin("leaf", 1.0, 2.2, leaf)
    m.skin("tuft", 1.0, 0.5, lambda s: (s.fill((126, 134, 82), 0.05, 0.3), s.put(np.clip(1.6 - s.y / 0.2, 0, 1) * np.ones_like(s.up), (142, 124, 94), 1.0), s.times(1 + 0.12 * s.noise(0.05, 0.6))))
    for l, blades, plumes, tufts, rays, wide in (("0", 70, 12, 3, 9, 0.17), ("1", 38, 8, 2, 7, 0.27), ("2", 28, 5, 1, 5, 0.34), ("3", 20, 2, 0, 0, 0.44)):
        dice = np.random.default_rng(5)
        for n in range(blades):
            a = n * 2.39996 + dice.uniform(-0.3, 0.3)
            far = 0.72 * np.sqrt((n + 0.5) / blades)
            foot = np.array([np.sin(a) * far, -0.15, np.cos(a) * far])
            h = dice.uniform(1.35, 2.25) * (1 - 0.22 * far)
            out = np.array([np.sin(a + dice.uniform(-0.6, 0.6)), 0, np.cos(a + dice.uniform(-0.6, 0.6))])
            lean = (0.10 + 0.80 * far) * dice.uniform(0.6, 1.3)
            tip = foot + out * lean * (1.1 if l != "0" else 1.25) + [0, h, 0]
            tip[[0, 2]] = np.clip(tip[[0, 2]], -1.2, 1.2)
            face = a + dice.uniform(-0.8, 0.8)
            across = np.array([np.cos(face), 0, -np.sin(face)]) * wide * dice.uniform(0.8, 1.25)
            k = 0.25 * dice.choice([0, 0, 1, 2, 3])
            uv = [(k + 0.03, 2.15), (k + 0.22, 2.15), (k + 0.125, 0.05)]
            q = [foot - across / 2, foot + across / 2, tip]
            normal = np.cross(q[1] - q[0], q[2] - q[0])
            if normal[1] < 0:  # the front is the side that sees the sky
                q, normal = [q[1], q[0], q[2]], -normal
            normal = normal / np.linalg.norm(normal) + [0, 0.35, 0]
            normal /= np.linalg.norm(normal)
            if l == "0":  # the upper half bends over
                mid = foot + (tip - foot) * 0.55 - out * lean * 0.22
                m.face([q[0], q[1], mid + (q[1] - q[0]) * 0.32, mid - (q[1] - q[0]) * 0.32], "leaf", [uv[0], uv[1], (k + 0.18, 1.0), (k + 0.07, 1.0)], l, [normal] * 4)
                m.face([mid - (q[1] - q[0]) * 0.32, mid + (q[1] - q[0]) * 0.32, tip], "leaf", [(k + 0.07, 1.0), (k + 0.18, 1.0), uv[2]], l, [normal] * 3)
            else:
                m.face(q, "leaf", uv, l, [normal] * 3)
        for n in range(plumes):  # the reed carries a brown plume that bends with the wind
            a, far = n * 2.4 + 1.9, 0.15 + 0.055 * n
            foot = np.array([np.sin(a) * far, 0, np.cos(a) * far])
            head = foot * 1.5 + [0.05, 1.98 - 0.05 * (n % 5), 0]
            way = np.array([0.30, 0.16 - 0.05 * (n % 3), 0.10 * np.sin(n * 2)])
            side = np.array([-0.25, 0.1, 0.85]) * (0.06 if l in "01" else 0.10)
            m.face([foot - side * 0.4, foot + side * 0.4, head + way * 0.2], "leaf", [(0.3, 2), (0.4, 2), (0.35, 0.6)], l)
            m.face([head - side, head + way * [1, 1.0, 1], head + side], "tuft", [(0.6, 0.3), (0.7, 0.0), (0.8, 0.3)], l, [[-0.3, 0.9, 0.2]] * 3)
        for n in range(tufts):  # papyrus: a bare stem and a mop of threads
            a, far = n * 2.4 + 0.7, 0.42
            foot, head = np.array([np.sin(a) * far, 0, np.cos(a) * far]), np.array([np.sin(a) * far * 1.7, 1.9 - 0.12 * n, np.cos(a) * far * 1.7])
            m.face([foot - [0.04, 0, 0], foot + [0.04, 0, 0], head], "leaf", [(0.5, 2), (0.6, 2), (0.55, 0.6)], l)
            for r in range(rays):
                b = (r + 0.3 * n) * 2 * np.pi / rays
                out, side = np.array([np.sin(b), 0, np.cos(b)]), np.array([np.cos(b), 0, -np.sin(b)]) * 0.045
                m.face([head - side, head + side, head + out * (0.31 + 0.09 * np.sin(r * 4)) - [0, 0.13 + 0.07 * np.sin(r * 5), 0]], "tuft", [(0.1, 0.48), (0.3, 0.48), (0.2, 0.32)], l, [[out[0] * 0.4, 0.9, out[2] * 0.4]] * 3)
    return m


# ---- the bridge

ROAD, KERB, HALF = 6.5, 0.17, 8.0
SEED_ROAD = 7
BRIDGE = (190, 176, 150)


def road(s):
    """Asphalt between z = -6.5 and 6.5, for 8 m along the bridge. All pieces show the same picture, so they join."""
    s.fill((104, 99, 92), 0.05, 2.0)
    s.times(1 + 0.05 * s.grain())
    for z in (-4.6, -2.6, 2.6, 4.6):  # where the wheels run
        s.put(np.clip(1 - np.abs(s.y - ROAD - z + 0.12 * s.noise(4)) / 0.55, 0, 1), (84, 80, 76), 0.55)
    s.put(np.clip(1 - np.abs(s.y - ROAD + 0.2 * s.noise(4)) / 0.9, 0, 1), (122, 114, 102), 0.35)
    edge = np.minimum(s.y, s.h - s.y)
    s.put(np.clip(1.1 - edge / (0.65 + 0.35 * s.noise(1.3)).clip(0.15), 0, 1), DUST, 0.72)
    s.put(np.clip(0.35 + 0.45 * s.rough(2.4, 5), 0, 1) ** 1.5, (150, 137, 116), 0.55)
    line = s.area(2.0, ROAD - 0.11, 6.0, ROAD + 0.11, 0, 0.01)
    s.put(line * np.clip(0.75 + 0.6 * s.rough(0.5, 4), 0, 1), (206, 198, 176), 0.8)
    s.put(s.area(3.4, 8.6, 5.6, 9.9, 0, 0.05), (90, 86, 81), 0.6)
    s.put(s.area(1.2, 2.2, 2.3, 4.4, 0, 0.05), (110, 103, 94), 0.5)
    for f in (3.1, 6.1, 9.4):  # cracks
        s.times(1 - 0.32 * np.clip(1.2 - np.abs(s.y - f - 0.5 * s.noise(2.0, 60) - 0.20 * s.noise(0.5, 60) - 0.08 * s.noise(0.15, 60)) * s.px * 0.7, 0, 1) * np.clip(2 * s.noise(1.0), 0, 1))
    for f in (2.9, 7.1):
        s.times(1 - 0.28 * np.clip(1.2 - np.abs(s.x - f - 0.25 * s.noise(60, 1.4) - 0.12 * s.noise(60, 0.4)) * s.px * 0.7, 0, 1) * np.clip(2 * s.noise(1.0), 0, 1))
    s.put(s.spot(6.6, 4.4, 0.6, 1.2), (74, 70, 66), 0.35)
    s.r[:] = 0.92


def pavement(s):
    """y = 0 is the kerb, 1.5 the railing."""
    s.fill((176, 163, 140), 0.05, 1.5)
    s.blocks(0.8, 0.5, [(180, 167, 144)], 0.80)
    s.put(s.area(-1, 0, 99, 0.24), (196, 184, 160))
    s.times(1 - 0.25 * s.area(-1, 0.24, 99, 0.29))
    s.put(np.clip(s.rough(1.2, 5), 0, 1), DUST, 0.45)
    s.put(np.clip(s.rough(0.7, 4) - 0.6, 0, 1), (110, 98, 82), 0.6)


def masonry(depth_of_arch=True):
    """The outside of the arch: courses of stone and a ring of wedges."""
    def paint(s):
        s.blocks(1.0, 0.42, [BRIDGE], 0.76)
        if depth_of_arch:
            under = 0.87 + 1.3 * ((s.x - 4) / 4) ** 2
            ring = np.clip((s.y - under + 0.50) * s.px, 0, 1)
            wedge = np.floor(s.x / 0.5)
            s.put(ring, (204, 190, 164))
            s.times(1 - 0.24 * ring * (np.abs(s.x / 0.5 - wedge - 0.5) > 0.44) - 0.3 * np.clip(1 - np.abs(s.y - under + 0.50) * s.px * 0.6, 0, 1))
        s.put(np.clip(s.rough(1.8, 5) * 0.7, 0, 1), (150, 132, 106), 0.55)
        s.streaks(0, 99, 0, 2.0, 0.55, (84, 74, 62))
    return paint


def bridge_skins(m, dense=1.0):
    m.skin("road", 8, 2 * ROAD, road, dense, True)
    m.skin("walk", 8, 1.5, pavement, dense, True)
    m.skin("kerb", 8, 0.2, lambda s: (s.fill((186, 174, 150), 0.05, 1.2), s.times(1 - 0.3 * (np.abs(s.x / 0.8 % 1 - 0.5) > 0.46)), s.put(s.area(-1, 0.12, 99, 1, 0.05), (110, 98, 82), 0.5)), 0.5 * dense, True)
    m.skin("edge", 8, 0.6, lambda s: (s.fill((198, 184, 158), 0.05, 1.2), s.times(1 - 0.2 * (np.abs(s.x / 1.0 % 1 - 0.5) > 0.47)), s.streaks(0, 99, 0, 0.7, 0.45)), 0.8 * dense, True)
    m.skin("foot", 3.4, 0.3, one((192, 178, 152), 0.05, 1.0), 0.6 * dense)
    m.skin("stone", 1.2, 1.2, lambda s: (s.fill((198, 185, 160), 0.06, 0.8), s.put(s.area(-1, 0, 99, 0.16), (208, 196, 172)), s.streaks(0, 9, 0.1, 1.1, 0.45)), 0.8 * dense)
    m.skin("iron", 0.6, 0.9, lambda s: (s.fill((74, 82, 76), 0.08, 0.3), s.put(np.clip(s.rough(0.4, 4) - 0.2, 0, 1), (122, 80, 54), 0.6), s.r.fill(0.65), s.m.fill(0.35)), 0.5 * dense)
    m.skin("glass", 0.4, 0.4, lambda s: (s.fill((214, 208, 190), 0.04, 0.2), s.r.fill(0.4)), 0.5 * dense)
    m.skin("rubble", 4, 2.4, broken_stone, 0.9 * dense)


def broken_stone(s):
    s.fill((176, 163, 140), 0.07, 0.8)
    s.put(np.clip(s.rough(0.5, 4), 0, 1), (136, 122, 104), 0.7)
    s.put(np.clip(s.rough(0.35, 3) - 0.3, 0, 1), (190, 178, 156), 0.7)
    s.put(s.area(-1, -1, 99, 0.16, 0.05), (84, 80, 76), 0.85)
    s.up += 0.10 * s.rough(0.4, 4)


def deck(m, x0, x1, l, u0=0.0, half=HALF):
    """Road, kerbs, pavements and the edge of the deck."""
    long = x1 - x0
    m.flat(x0, x1, -ROAD, ROAD, 0, "road", u0, 0, l)
    for s in (0, np.pi):
        with m.at((x0 + x1) / 2, 0, 0, s):
            a, u = long / 2, [(u0, u0 + long), (u0 + long, u0)][s > 0]
            m.face([(a, 0, ROAD), (-a, 0, ROAD), (-a, KERB, ROAD), (a, KERB, ROAD)], "kerb", [(u[1], 0.2), (u[0], 0.2), (u[0], 0), (u[1], 0)], l)
            m.face([(-a, KERB, half), (a, KERB, half), (a, KERB, ROAD), (-a, KERB, ROAD)], "walk", [(u[0], 1.5), (u[1], 1.5), (u[1], 0), (u[0], 0)], l)
            m.face([(-a, KERB - 0.55, half), (a, KERB - 0.55, half), (a, KERB, half), (-a, KERB, half)], "edge", [(u[0], 0.6), (u[1], 0.6), (u[1], 0), (u[0], 0)], l)


def rail_part(m, x0, x1, l, count, thick=0.075):
    """Iron between two stone posts, from x0 to x1 at z = 0, standing on y = 0: a low stone foot, bars and a rail."""
    m.box(x0, x1, 0, 0.22, -0.14, 0.14, "foot", l=l, without="blr")
    m.box(x0, x1, 0.98, 1.08, -0.07, 0.07, "iron", l=l, without="lrb" if l != "0" else "lr")
    for n in range(count):
        x = x0 + (n + 0.5) * (x1 - x0) / count
        m.face([(x - thick / 2, 0.2, 0), (x + thick / 2, 0.2, 0), (x + thick / 2, 1.0, 0), (x - thick / 2, 1.0, 0)], "iron", m.all_of("iron"), l)


def lamp(m, l):
    """A cast iron post with two arms, standing on y = 0."""
    sides = 6 if l == "0" else 4
    m.turned(([(0.17, 0), (0.12, 0.5), (0.075, 0.9), (0.055, 4.0)] if l == "0" else [(0.105, 0), (0.055, 4.0)]), sides, "iron", l)
    m.bar((-0.62, 3.75, 0), (0.62, 3.75, 0), 0.08, "iron", l, 3)
    for x in (-0.6, 0.6):
        with m.at(x, 3.8, 0):
            m.turned([(0.04, 0), (0.19, 0.2), (0.17, 0.36), (0.02, 0.48)] if l == "0" else [(0.03, 0), (0.20, 0.22), (0.02, 0.46)], sides + (l == "0") * 2, "glass", l)


def bridge_span():
    m = Model("bridge-span", 1024, 19)
    m.repeats = True
    bridge_skins(m)
    m.skin("arch", 8, 2.2, masonry(), 0.9, True)
    m.skin("below", 8, 15.4, lambda s: (s.blocks(1.0, 1.1, [(150, 136, 114)], 0.78), s.put(np.clip(s.rough(2.0, 4), 0, 1), (104, 94, 80), 0.6)), 0.35, True)
    face = 7.7
    under = lambda x: -0.9 - 1.3 * (np.abs(x) / 4) ** 2
    deck(m, -4, 4, "0123")
    for l, n in (("0", 16), ("1", 8), ("2", 4), ("3", 2)):
        x = np.linspace(-4, 4, n + 1)
        for a, b in zip(x[:-1], x[1:]):
            for s in (0, np.pi):
                with m.at(turn=s):
                    m.face([(a, under(a), face), (b, under(b), face), (b, KERB - 0.55, face), (a, KERB - 0.55, face)], "arch", [(q + 4, -0.03 - y) for q, y in ((a, under(a)), (b, under(b)), (b, KERB - 0.55), (a, KERB - 0.55))], l)
            slope = [np.array([2 * 1.3 * q / 16, -1.0, 0]) for q in (a, b)]
            slope = [-np.array([-q[0], -q[1], 0]) / np.linalg.norm(q) for q in slope]
            m.face([(a, under(a), -face), (b, under(b), -face), (b, under(b), face), (a, under(a), face)], "below", [(a + 4, 0), (b + 4, 0), (b + 4, 15.4), (a + 4, 15.4)], l, [(-slope[0][0], slope[0][1], 0), (-slope[1][0], slope[1][1], 0), (-slope[1][0], slope[1][1], 0), (-slope[0][0], slope[0][1], 0)])
    for s in (0, np.pi):
        with m.at(turn=s):
            m.face([(-4, KERB - 0.55, face), (4, KERB - 0.55, face), (4, KERB - 0.55, HALF), (-4, KERB - 0.55, HALF)][::-1], "edge", [(0, 0.5), (8, 0.5), (8, 0.6), (0, 0.6)][::-1], "01")
            # Ends of the piece. They are only seen where the next one is missing.
            m.face([(4, -2.2, face), (4, -2.2, -face), (4, KERB - 0.55, -face), (4, KERB - 0.55, face)], "rubble", m.all_of("rubble"), "012")
            m.face([(4, KERB - 0.55, HALF), (4, KERB - 0.55, -HALF), (4, 0, -HALF), (4, 0, HALF)], "rubble", [(0, 0.5), (4, 0.5), (4, 0.2), (0, 0.2)], "012")
            with m.at(0, KERB, 7.72):
                for l, count in (("0", 16), ("1", 13), ("2", 0)):
                    for a, b in ((-3.72, -0.4), (0.4, 3.72)):
                        if l == "2":
                            m.face([(a, 0, 0), (b, 0, 0), (b, 0.24, 0), (a, 0.24, 0)], "foot", m.all_of("foot"), l)
                            m.face([(a, 0.9, 0), (b, 0.9, 0), (b, 1.08, 0), (a, 1.08, 0)], "iron", m.all_of("iron"), l)
                        else:
                            rail_part(m, a, b, l, count)
                    for a, b in ((-4, -3.72), (3.72, 4)):
                        m.box(a, b, 0, 1.22, -0.22, 0.22, "stone", l=l, without="bl" if a < 0 else "br")
                    m.box(-0.4, 0.4, 0, 1.32, -0.24, 0.24, "stone", l=l, without="b")
                    if l != "2":
                        m.box(-0.46, 0.46, 1.32, 1.44, -0.27, 0.27, "stone", l=l, without="b")
                        with m.at(0, 1.42, 0, np.pi / 2):
                            lamp(m, l)
                m.bar((0, 1.3, 0), (0, 5.4, 0), 0.11, "iron", "2", 3)
                m.face([(-4, 0, 0), (4, 0, 0), (4, 0.24, 0), (-4, 0.24, 0)], "foot", m.all_of("foot"), "3")
                m.face([(-4, 0.88, 0), (4, 0.88, 0), (4, 1.08, 0), (-4, 1.08, 0)], "iron", m.all_of("iron"), "3")
    return m


def bridge_pier():
    m = Model("bridge-pier", 512, 20)

    def body(s):
        s.blocks(1.3, 0.55, [(186, 171, 144)], 0.72)
        s.put(np.clip(s.rough(2.0, 5) * 0.8, 0, 1), (150, 132, 106), 0.6)
        s.streaks(0, 99, 0, 3.4, 0.55, (84, 74, 62))
        # The river rises and falls: a pale line, and green and black below it.
        y = 0.95 + 0.12 * s.noise(1.6, 50)  # 2.8 m below the road; the lowest water stands 3.7 m below it
        s.put(np.clip((s.y - y) * 4, 0, 1) * np.ones_like(s.up), (104, 100, 74), 0.66)
        s.put(np.clip((s.y - y - 0.7) * 0.8, 0, 1) * np.ones_like(s.up), (58, 60, 46), 0.62)
        s.put(np.clip(1 - np.abs(s.y - y + 0.08) * 6, 0, 1) * np.ones_like(s.up), (206, 196, 172), 0.5)
    m.skin("body", 19, 7.6, body)
    m.skin("cap", 19, 0.7, lambda s: (s.fill((198, 184, 158), 0.05, 1.2), s.times(1 - 0.25 * (np.abs(s.x / 1.2 % 1 - 0.5) > 0.47)), s.streaks(0, 99, 0, 0.7, 0.4)), 0.9)
    m.skin("torn2", 2.4, 13.5, lambda s: (s.fill((150, 135, 112), 0.12, 0.6), s.put(np.clip(s.rough(0.5, 4), 0, 1), (100, 88, 72), 0.7), s.times(1 + 0.10 * s.grain())), 0.7)
    m.skin("top", 2.6, 4.0, lambda s: (s.blocks(0.9, 0.7, [(192, 178, 152)], 0.78), s.put(np.clip(s.rough(0.9, 5) + 0.1, 0, 1), DUST, 0.5), s.put(np.clip(s.grain() - 1.7, 0, 1), (222, 216, 200), 0.7)), 0.9)

    def ring(half, long, steps):
        """The outline: straight sides and two pointed ends, against the clock from above, starting at x = half."""
        end = []
        straight = long - 1.75
        for t in np.linspace(0, 1, steps + 1):  # a pointed arch in plan, like the bow of a ship
            end.append((half * (1 - t ** 1.7), straight + (long - straight) * np.sin(t * np.pi / 2) ** 0.9 if t < 1 else long))
        right = [(x, -z) for x, z in end[::-1]] + end
        return np.array([(x, z) for x, z in right] + [(-x, z) for x, z in end[::-1][1:]] + [(-x, -z) for x, z in end[:-1]] + [(0.0, -long)])
    for l, steps in (("0", 6), ("1", 4), ("2", 2), ("3", 1)):
        def wall(low, high, y0, y1, panel):
            far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(low, axis=0).T))])
            far = far / far[-1] * m.panels[panel][0]
            h = m.panels[panel][1]
            for i in range(len(low) - 1):
                (ax, az), (bx, bz), (cx, cz), (dx, dz) = low[i], low[i + 1], high[i + 1], high[i]
                # In this direction the outside is on the right, so the corners go the other way round.
                m.face([(bx, y0, bz), (ax, y0, az), (dx, y1, dz), (cx, y1, cz)], panel, [(m.panels[panel][0] - far[i + 1], h), (m.panels[panel][0] - far[i], h), (m.panels[panel][0] - far[i], 0), (m.panels[panel][0] - far[i + 1], 0)], l)
        base, body_, cap = ring(1.2, 8.5, steps), ring(1.05, 8.3, steps), ring(1.2, 8.5, steps)
        wall(base, body_, -9, -1.85, "body")
        if l != "3":
            wall(body_, cap, -1.85, -1.7, "cap"), wall(cap, cap, -1.7, -1.3, "cap")
        else:
            wall(body_, body_, -1.85, -1.3, "cap")
        # The ends slope up to the foot of the arch, so that rain and mud run off.
        edge = cap if l != "3" else body_
        for s in (1, -1):
            top = [(1.05, -0.6, s * 7.3), (-1.05, -0.6, s * 7.3)]
            tip = [p for p in edge if p[1] * s > 6.5]
            tip = sorted(set((round(x, 4), round(z, 4)) for x, z in tip), key=lambda p: -p[0])
            peak = (0.0, -0.6, s * 7.45)
            for (ax, az), (bx, bz) in zip(tip[:-1], tip[1:]):
                q = [(ax, -1.3, az), (bx, -1.3, bz), peak]
                m.face(q[::-1] if s > 0 else q, "top", [((a + 1.3), 3.9 - (abs(c) - 6.5) * 1.7) for a, _, c in (q[::-1] if s > 0 else q)], l)
        x, z = (1.2, 6.75) if l != "3" else (1.05, 6.55)
        if l != "3":  # flat between the two ends
            m.flat(-x, x, -z, z, -1.3, "torn2", l=l)
            for s in (1, -1):
                m.face([(-s * x, -1.3, s * z), (0, -0.6, s * 7.45), (s * x, -1.3, s * z)][::-1], "top", [(2.5, 3.9), (1.3, 2.6), (0.1, 3.9)], l)
            continue
        for s in (1, -1):
            m.face([(s * x, -1.3, z), (s * x, -1.3, -z), (0, -0.6, -7.45), (0, -0.6, 7.45)][::s], "top", [(1.0, 4), (1.0, 0), (2.3, 0), (2.3, 4)][::s], l)
    # Where the arches stood on it. A whole bridge hides this: less than 1.2 m from a joint its arches are lower than y = -1.5.
    m.skin("stump", 3, 1.0, lambda s: (s.blocks(0.8, 0.45, [(150, 134, 110)], 0.6), s.put(np.clip(s.rough(0.7, 5), 0, 1), (112, 98, 80), 0.7), s.times(1 + 0.12 * s.grain()), s.streaks(0, 9, 0.1, 1.0, 0.3)), 0.7)
    m.skin("torn", 2, 3, lambda s: (s.fill((158, 143, 120), 0.12, 0.5), s.put(np.clip(s.rough(0.35, 4), 0, 1), (104, 92, 76), 0.7), s.times(1 + 0.10 * s.grain())), 0.7)
    dice = np.random.default_rng(12)
    z = -6.65
    while z < 5.6:
        long = min(dice.uniform(0.9, 2.6), 6.65 - z)
        h, a, b = dice.uniform(-1.02, -0.62) + dice.uniform(-0.2, 0, 4), -dice.uniform(0.35, 1.15, 2), dice.uniform(0.35, 1.15, 2)
        h[dice.integers(4)] -= 0.22
        slant = dice.uniform(-0.4, 0.4, 2) * (abs(z + long / 2) < 5)
        low = [(a[0], z + long + slant[0]), (b[0], z + long - slant[0]), (b[1], z - slant[1]), (a[1], z + slant[1])]
        high = [(x * 0.88, h[n], c + (0.08 if n > 1 else -0.08)) for n, (x, c) in enumerate(low)]
        for n in range(4):
            k = (n + 1) % 4
            wide = 1.8 if n % 2 == 0 else long
            m.face([(low[n][0], -1.32, low[n][1]), (low[k][0], -1.32, low[k][1]), high[k], high[n]], "stump", [(0, 0.6), (wide, 0.6), (wide, 0), (0, 0)], "012" if n % 2 else "01")
        m.face(high, "torn", [(0, long), (2, long), (2, 0), (0, 0)], "012")
        z += long - 0.05
    return m


def ragged_box(m, outline, y0, y1, top, side, l, shift=0.12, seed=1, uv=None):
    """A slab with a broken outline (against the clock from above, as (x, z)), its lower edge a little elsewhere."""
    dice = np.random.default_rng(seed)
    up = np.array(outline, float)
    down = up + dice.uniform(-shift, shift, up.shape)
    middle = up.mean(0)
    uv = uv or (lambda x, z: (x + 4, z + ROAD))
    n = len(up)
    for i in range(n):
        j = (i + 1) % n
        far = np.hypot(*(up[j] - up[i]))
        m.face([(down[i][0], y0, down[i][1]), (down[j][0], y0, down[j][1]), (up[j][0], y1, up[j][1]), (up[i][0], y1, up[i][1])], side, [(i % 3, 0.9), (i % 3 + min(far, 1), 0.9), (i % 3 + min(far, 1), 0), (i % 3, 0)], l)
        m.face([(up[i][0], y1, up[i][1]), (up[j][0], y1, up[j][1]), (middle[0], y1, middle[1])], top, [uv(*up[i]), uv(*up[j]), uv(*middle)], l)


def bridge_end():
    m = Model("bridge-end", 512, 21)
    bridge_skins(m, 0.8)
    m.panels["road"][3], m.panels["rubble"][3] = 0.95, 0.3
    m.skin("wing", 6, 8.2, lambda s: (s.blocks(1.2, 0.55, [BRIDGE], 0.74), s.put(np.clip(s.rough(2.0, 5) * 0.7, 0, 1), (150, 132, 106), 0.55), s.streaks(0, 99, 0, 3, 0.55, (84, 74, 62)), s.put(np.clip((s.y - 2.9 - 0.15 * s.noise(1.5, 50)) * 2, 0, 1) * np.ones_like(s.up), (88, 86, 62), 0.7)), 0.9)
    m.skin("front", 18, 8, lambda s: (s.blocks(1.2, 0.55, [BRIDGE], 0.74), s.put(np.clip(s.rough(2.0, 5) * 0.7, 0, 1), (150, 132, 106), 0.55), s.streaks(0, 99, 0, 3.5, 0.6, (84, 74, 62)), s.put(np.clip((s.y - 2.7 - 0.15 * s.noise(1.5, 50)) * 2, 0, 1) * np.ones_like(s.up), (88, 86, 62), 0.7)), 0.6)

    def pylon(s):
        s.blocks(1.0, 0.62, [(204, 191, 166)], 0.76)
        s.put(s.area(0.45, 1.0, s.w - 0.45, 3.6), (190, 176, 150), 0.7)  # one sunk field, empty
        s.times(1 - 0.35 * (s.area(0.38, 0.93, s.w - 0.38, 3.67) - s.area(0.45, 1.0, s.w - 0.45, 3.6)))
        s.times(1 - 0.2 * s.area(0.45, 1.0, s.w - 0.45, 1.25, 0.12))
        s.up -= 0.06 * s.area(0.45, 1.0, s.w - 0.45, 3.6)
        s.put(np.clip(s.rough(1.4, 5) * 0.7 - 0.05, 0, 1), (160, 140, 112), 0.5)
        s.streaks(0, 99, 0, 3.0, 0.5, (90, 80, 66))
        s.ground_dirt(s.h, 0.5)
    m.skin("pylon", 2.2, 4.6, pylon, 1.0)
    m.skin("cap", 2.6, 2.6, lambda s: (s.fill((206, 194, 170), 0.05, 1.0), s.blocks(1.3, 1.3, [(206, 194, 170)], 0.82), s.put(np.clip(s.rough(0.9, 5) - 0.1, 0, 1), (150, 134, 110), 0.55)), 0.9)
    m.skin("step", 2.5, 2.0, one((200, 188, 164), 0.05, 0.8), 0.5)
    m.skin("ledge", 2.0, 0.4, one((200, 188, 164), 0.05, 0.8), 0.7)
    m.skin("base", 2.6, 1.0, lambda s: (s.blocks(1.3, 0.5, [(194, 180, 154)], 0.76), s.streaks(0, 9, 0, 1, 0.3), s.ground_dirt(1.0, 0.3)), 0.8)
    m.skin("plinth", 2.6, 1.0, lambda s: (s.blocks(1.3, 0.5, [(194, 180, 154)], 0.76), s.streaks(0, 9, 0, 1, 0.4), s.ground_dirt(1.0, 0.4)), 0.8)

    # u = x + 2, so that the road at x = 6 is the road at the beginning of the next piece.
    deck(m, 0, 6, "0123", 2.0)
    for s in (0, np.pi):
        with m.at(turn=s):
            long = [(0, 6), (-6, 0)][s > 0]
            a, b = long
            m.wall(a, b, -8, KERB, 9, "wing", 0, 0)
            m.face([(a, KERB, 9), (b, KERB, 9), (b, KERB, 8), (a, KERB, 8)], "edge", [(0, 0.5), (6, 0.5), (6, 0.1), (0, 0.1)], "0123")
            # A solid wall of stone on both sides, with its coping.
            m.box(a, b, KERB, 1.12, 8.05, 8.5, "plinth", l="012", without="bt")
            m.box(a, b, 1.12, 1.27, 7.98, 8.57, "stone", l="01", without="b")
            m.face([(a, 1.12, 8.5), (b, 1.12, 8.5), (b, 1.12, 8.05), (a, 1.12, 8.05)], "stone", m.all_of("stone"), "2")
            c = (a + b) / 2 + (0.6 if s == 0 else -0.6)
            with m.at(c, KERB, 8.0):
                m.box(-1.25, 1.25, 0, 0.8, -0.98, 0.98, "base", "step", l="012", without="b")
                m.box(-1.05, 1.05, 0.8, 5.05, -0.82, 0.82, "pylon", l="0123", without="bt", taper=0.10)
                m.box(-1.16, 1.16, 5.05, 5.3, -0.93, 0.93, "cap", l="012", without="")
                m.box(-0.98, 0.98, 5.3, 5.6, -0.76, 0.76, "ledge", l="01", without="bt")
                m.box(-0.98, 0.98, 5.6, 5.83, -0.76, 0.76, "ledge", "cap", l="01", without="b", taper=0.42)
                m.face([(-0.95, 5.4, 0.72), (0.95, 5.4, 0.72), (0.95, 5.4, -0.72), (-0.95, 5.4, -0.72)], "cap", m.all_of("cap"), "23")
    for x, turn in ((6, 0), (0, np.pi)):
        with m.at(3, 0, 0, turn):
            m.face([(3, -8, 9), (3, -8, -9), (3, -0.02, -9), (3, -0.02, 9)], "front", m.all_of("front"), "0123" if turn == 0 else "012")
            for s in (-1, 1):
                q = [(3, -0.02, s * 9), (3, -0.02, s * ROAD), (3, KERB, s * ROAD), (3, KERB, s * 9)]
                m.face(q[::s] if s > 0 else [q[1], q[0], q[3], q[2]], "edge", [(0, 0.3), (2.5, 0.3), (2.5, 0), (0, 0)], "01")
    return m


def bridge_broken():
    m = Model("bridge-broken", 512, 22)
    bridge_skins(m)
    m.panels["road"][3] = 0.9
    m.skin("arch", 8, 2.2, masonry(), 0.6, True)
    m.skin("steel", 0.3, 0.9, one((98, 70, 56), rough=0.8, metal=0.3), 0.5)
    m.skin("under", 3, 3, one((120, 108, 92)), 0.3)
    face = 7.7
    under = lambda x: -0.9 - 1.3 * (np.abs(x) / 4) ** 2
    dice = np.random.default_rng(9)
    # How far the deck still reaches, from one side to the other.
    fine = np.array([-8, -7.4, -6.5, -5.9, -4.4, -4.0, -2.2, -1.7, -0.3, 0.9, 1.3, 2.9, 3.2, 4.7, 5.3, 6.1, 6.5, 7.3, 8])
    reach = np.array([-2.7, -2.2, -2.35, -1.7, -1.55, -2.25, -1.9, -1.25, -1.1, -1.5, -2.2, -2.45, -1.75, -1.35, -1.6, -1.95, -2.05, -2.7, -2.9])
    keep = {"0": np.arange(19), "1": np.arange(19), "2": np.array([0, 2, 5, 8, 12, 16, 18]), "3": np.array([0, 2, 16, 18])}
    for l, chosen in keep.items():
        z, x = fine[chosen], reach[chosen]
        for i in range(len(z) - 1):
            za, zb, xa, xb = z[i], z[i + 1], x[i], x[i + 1]
            side = abs((za + zb) / 2) > ROAD
            y = KERB if side else 0.0
            if side:
                v = lambda q: abs(q) - ROAD
                m.face([(-4, y, zb), (xb, y, zb), (xa, y, za), (-4, y, za)], "walk", [(0, v(zb)), (xb + 4, v(zb)), (xa + 4, v(za)), (0, v(za))], l)
            else:
                m.face([(-4, y, zb), (xb, y, zb), (xa, y, za), (-4, y, za)], "road", [(0, zb + ROAD), (xb + 4, zb + ROAD), (xa + 4, za + ROAD), (0, za + ROAD)], l)
            # The break: first the slab of the road, set back below it the stones of the arch.
            if l == "3":
                m.face([(xb, -1.2, zb), (xa, -1.2, za), (xa, y, za), (xb, y, zb)], "rubble", [(0, 1.4), (4, 1.4), (4, 0), (0, 0)], l)
                continue
            u = (za + 8) % 1.7
            back = [-0.35 - 0.45 * abs(np.sin(q * 3.1)) for q in (za, zb)]
            low = [min(under(xa + back[0]), -0.8), min(under(xb + back[1]), -0.8)]
            mid = [-0.42 - 0.1 * np.sin(q * 5) for q in (za, zb)]
            m.face([(xb - 0.12, mid[1], zb), (xa - 0.12, mid[0], za), (xa, y, za), (xb, y, zb)], "rubble", [(u + min(zb - za, 2.2), 0.45), (u, 0.45), (u, 0), (u + min(zb - za, 2.2), 0)], l)
            ia, ib = np.clip(za, -face, face), np.clip(zb, -face, face)
            m.face([(xb + back[1], low[1], ib), (xa + back[0], low[0], ia), (xa - 0.12, mid[0], za), (xb - 0.12, mid[1], zb)], "rubble", [(u + min(zb - za, 2.2), 1.8), (u, 1.8), (u, 0.5), (u + min(zb - za, 2.2), 0.5)], l)
            m.face([(-4, -2.2, ia), (xa + back[0], low[0], ia), (xb + back[1], low[1], ib), (-4, -2.2, ib)], "under", [(0, 0), (3, 0), (3, 1), (0, 1)], l)
    for s, end in ((1, reach[-1]), (-1, reach[0])):
        q = [(end, KERB - 0.55, s * 8), (-4, KERB - 0.55, s * 8), (-4, KERB, s * 8), (end, KERB, s * 8)]
        m.face(q if s < 0 else [q[1], q[0], q[3], q[2]], "edge", [(0, 0.6), (2, 0.6), (2, 0), (0, 0)])
        e2 = end - 0.5
        q = [(e2, under(e2), s * face), (-4, -2.2, s * face), (-4, KERB - 0.55, s * face), (end, KERB - 0.55, s * face)]
        uv = [(e2 + 4, -0.03 - under(e2)), (0, 2.17), (0, 0.35), (end + 4, 0.35)]
        m.face(q if s < 0 else [q[1], q[0], q[3], q[2]], "arch", uv if s < 0 else [uv[1], uv[0], uv[3], uv[2]])
        m.face([(-4, 0, s * ROAD), (reach[2 if s < 0 else -3], 0, s * ROAD), (reach[2 if s < 0 else -3], KERB, s * ROAD), (-4, KERB, s * ROAD)][::-s], "kerb", [(0, 0.2), (2, 0.2), (2, 0), (0, 0)][::-s], "01")
    # What is left of the railing: on one side it stands, on the other it hangs over the edge.
    with m.at(0, KERB, -7.72):
        m.box(-4, -3.72, 0, 1.22, -0.22, 0.22, "stone", l="012", without="bl")
        rail_part(m, -3.72, -2.6, "0", 5), rail_part(m, -3.72, -2.6, "1", 3)
        with m.at(-2.6, 0.95, 0, roll=-0.5, turn=0.25):
            m.box(0, 1.1, -0.03, 0.07, -0.07, 0.07, "iron", l="01", without="lb")
            for n in range(3):
                m.bar((0.25 + 0.35 * n, 0, 0), (0.15 + 0.4 * n, -0.6 - 0.1 * n, 0.05 * n), 0.07, "iron", "01", 2)
    with m.at(0, KERB, 7.72):
        m.box(-4, -3.72, 0, 1.22, -0.22, 0.22, "stone", l="012", without="bl")
        with m.at(-3.72, 0.5, 0.05, turn=-0.12, roll=-0.95, tip=0.25):
            m.box(0, 2.9, 0.42, 0.52, -0.07, 0.07, "iron", l="01", without="lb")
            m.box(0.2, 2.6, -0.38, -0.30, -0.06, 0.06, "iron", l="01", without="lb")
            for n in range(9):
                x = 0.25 + n * 0.3
                m.bar((x, 0.45, 0), (x + 0.05 * np.sin(n * 3), -0.35, 0.03 * np.sin(n * 2)), 0.07, "iron", "0" if n % 2 else "01", 2)
    # Bars that held the slab, torn and bent by its weight.
    for n, z in enumerate(np.linspace(-6.9, 6.7, 17)):
        x = np.interp(z, fine, reach) - 0.1
        long, bend, aside = dice.uniform(0.9, 1.9), dice.uniform(0.2, 1.4), dice.uniform(-0.4, 0.4)
        p = [np.array([x, -0.24, z]), np.array([x + long * 0.55, -0.24 - bend * 0.15, z + aside * 0.3]), np.array([x + long * 0.85, -0.24 - bend * 0.6, z + aside * 0.7]), np.array([x + long * (0.95 if n % 3 else 0.6), -0.24 - bend * 1.25, z + aside])]
        for a, b in zip(p[:-1], p[1:]):
            m.bar(a, b, 0.10, "steel", "01" if n % 2 == 0 else "0", 2)
        if n % 4 == 0:
            m.bar(p[0], p[3], 0.08, "steel", "2", 2)
    # The rest lies in the river.
    slabs = [((0.9, -4.2, 3.6), 0.25, -0.16, -0.52, [(-1.7, 2.0), (-0.4, 2.5), (1.3, 1.9), (1.9, 0.4), (1.5, -1.6), (0.2, -2.3), (-1.4, -1.9), (-1.8, -0.3)], 0),
             ((1.9, -4.35, -1.9), -0.35, 0.40, 0.24, [(-1.9, 1.7), (-0.2, 2.2), (1.6, 1.8), (2.0, -0.2), (1.2, -2.1), (-0.8, -1.8), (-2.0, -0.6)], 0),
             ((0.4, -4.9, -5.9), 0.6, -0.30, 0.34, [(-1.3, 1.3), (0.4, 1.6), (1.6, 0.7), (1.3, -1.1), (-0.3, -1.5), (-1.5, -0.4)], 0),
             ((3.0, -5.1, 6.4), 1.1, 0.35, 0.1, [(-0.9, 0.9), (0.7, 1.1), (1.0, -0.5), (-0.2, -1.1), (-1.1, -0.3)], 0)]
    for n, ((x, y, z), turn, tip, roll, outline, _) in enumerate(slabs):
        with m.at(x, y, z, turn, tip, roll):
            ragged_box(m, outline, -0.62, 0, "road", "rubble", "012", 0.22, n + 3, lambda a, b, n=n: (a + 3.6, b + 3.2 + 2.9 * (n % 3)))
            for a, b in outline[1::3]:
                m.bar((a * 0.95, -0.25, b * 0.95), (a * 1.35, -0.1 + 0.2 * np.sin(a * 5), b * 1.3), 0.07, "steel", "01", 2)
            if n < 2:
                m.face([(a, 0, b) for a, b in (outline[0], outline[2], outline[4], outline[-2])], "road", [(1, 6), (4, 6), (4, 2), (1, 2)], "3")
    for n in range(9):
        x, z, r = dice.uniform(-0.8, 3.6), dice.uniform(-7.4, 7.4), dice.uniform(0.3, 0.6)
        with m.at(x, -5.0 + 0.4 * r, z, dice.uniform(0, 3), dice.uniform(-0.5, 0.5), dice.uniform(-0.5, 0.5)):
            m.box(-r, r, -r * 0.7, r * 0.6, -r * 0.8, r * 0.8, "stone" if n % 3 else "rubble", l="01" if n < 6 else "0", taper=r * 0.25)
    # The lamp went down with it.
    with m.at(2.6, -4.35, 1.0, turn=0.5, tip=1.25, roll=0.3):
        for l in "01":
            lamp(m, l)
    return m


MODELS = {"house-a": house_a, "house-b": house_b, "house-c": house_c, "apartments": apartments, "mosque": mosque, "dovecote": dovecote, "felucca": felucca,
          "reeds": reeds, "bridge-span": bridge_span, "bridge-pier": bridge_pier, "bridge-end": bridge_end, "bridge-broken": bridge_broken}


def measure(name):
    """What the finished file says about itself."""
    for level in range(4):
        p, n, _ = load(name, level)
        up = p[(n[:, :, 1] > 0.99).all(1)]
        area = np.linalg.norm(np.cross(up[:, 1] - up[:, 0], up[:, 2] - up[:, 0]), axis=1) / 2
        heights = {}
        for y, a in zip(np.round(up[:, :, 1].mean(1), 3), area):
            heights[y] = heights.get(y, 0) + a
        largest = sorted(heights.items(), key=lambda h: -h[1])[:2]
        low, high = p.reshape(-1, 3).min(0), p.reshape(-1, 3).max(0)
        print(f"  {name} level {level}: {len(p)} triangles, " + ", ".join(f"{c} {a:.2f} to {b:.2f}" for c, a, b in zip("xyz", low, high)) + "; largest flats " + ", ".join(f"y = {y:g} ({a:.0f} m2)" for y, a in largest))


if __name__ == "__main__":
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument("names", nargs="*", default=list(MODELS))
    ask.add_argument("--sheet"), ask.add_argument("--level", type=int, default=1), ask.add_argument("--only-sheet", action="store_true"), ask.add_argument("--measure", action="store_true")
    asked = ask.parse_args()
    if not asked.only_sheet and not asked.measure:
        for one_name in asked.names:
            MODELS[one_name]().write()
    if asked.measure:
        for one_name in asked.names:
            measure(one_name)
    if asked.sheet:
        sheet(asked.names, asked.sheet, asked.level)
