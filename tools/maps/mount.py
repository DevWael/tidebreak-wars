#!/usr/bin/env python3
"""
Builds the models of the bay of the Mount in Normandy: town wall, towers, gate, houses, the castle of the dukes, farm, mill,
mussel poles, a stranded trawler, sheep and hedges. Also two buildings for the town of the Nile Delta: clock tower and water tower.

    mount.py                                    all models
    mount.py keep tower                         only these
    mount.py [names] --sheet picture.png        also draws them, from the game's angle and from the side
    mount.py [names] --measure                  what the finished files say about themselves

Painter, model maker, light and sheet renderer come from houses.py; the rules are the same (metres, y up, front at +z).
"""
import argparse
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from houses import Model as Plain  # noqa: E402
from houses import (DUST, GREEN, OUT, SAND, SOOT, arches, boards, dish, dish_skin, hut, load, lump, measure, misc, one, sheet, striped, tank, tank_skin)  # noqa: E402,F401
from pack_models import write_import_settings  # noqa: E402

PI = np.pi


class Model(Plain):
    def level(self, n):
        p, normal, panels, uv = super().level(n)
        return p, normal / np.linalg.norm(normal, axis=2, keepdims=True), panels, uv


# ---------------------------------------------------------------- parts

def span(m, a, b, y0, y1, panel, l="0123", u=0.0, v=0.0, fit=False):
    """An upright wall from a to b, each (x, z). It looks to the right of somebody who goes from b to a: a wall that looks along +z runs from left to right."""
    a, b = np.array(a, float), np.array(b, float)
    far = np.hypot(*(b - a))
    w, h = m.panels[panel][:2]
    uv = m.all_of(panel) if fit else [(u, v + y1 - y0), (u + far, v + y1 - y0), (u + far, v), (u, v)]
    m.face([(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])], panel, uv, l)


def room(m, x0, x1, z0, z1, y0, y1, panels, l="0123", v=0.0, fit=False, without=""):
    """Four walls. panels: one name, or four for front, right, back and left."""
    if isinstance(panels, str):
        panels = [panels] * 4
    c = [(x0, z1), (x1, z1), (x1, z0), (x0, z0)]
    for n, key in enumerate("frkl"):
        if key not in without:
            span(m, c[n], c[(n + 1) % 4], y0, y1, panels[n], l, 0.0, v, fit)


def crenels(m, outer, inner, solid, y0, floor, sill, top, panel, cap, l, closed=False, slope=0.0):
    """A parapet with battlements along a line. outer, inner: its points (x, z), in the direction in which the wall is looked at from
    left to right. solid: for each piece whether it stands up to top or is a gap that ends at sill. The panel shows the outer side
    from its upper edge down; cap shows inside and top."""
    w, h = m.panels[panel][:2]
    cw, ch = m.panels[cap][:2]
    outer, inner = np.array(outer, float), np.array(inner, float)
    u = 0.0
    count = len(solid)
    for n in range(count):
        o0, o1, i0, i1 = outer[n], outer[n + 1], inner[n], inner[n + 1]
        far = min(np.hypot(*(o1 - o0)), w)
        if u + far > w + 0.02:
            u = 0.0
        y = top if solid[n] else sill
        m.face([(o0[0], y0, o0[1]), (o1[0], y0, o1[1]), (o1[0], y, o1[1]), (o0[0], y, o0[1])], panel, [(u, top - y0), (u + far, top - y0), (u + far, top - y), (u, top - y)], l)
        k = min(far, cw)
        m.face([(i1[0], floor, i1[1]), (i0[0], floor, i0[1]), (i0[0], y, i0[1]), (i1[0], y, i1[1])], cap, [(k, min(ch, 0.6 + y - floor)), (0, min(ch, 0.6 + y - floor)), (0, 0.6), (k, 0.6)], l)
        m.face([(o0[0], y - slope, o0[1]), (o1[0], y - slope, o1[1]), (i1[0], y, i1[1]), (i0[0], y, i0[1])], cap, [(0, 0.55), (k, 0.55), (k, 0.0), (0, 0.0)], l)
        for side, (o, i) in ((-1, (o0, i0)), (1, (o1, i1))):
            other = n + side
            if closed:
                other %= count
            if solid[n] and 0 <= other < count and not solid[other]:
                q = [(o[0], sill, o[1]), (i[0], sill, i[1]), (i[0], top, i[1]), (o[0], top, o[1])]
                uv = [(0, 0.6 + top - sill), (0.5, 0.6 + top - sill), (0.5, 0.6), (0, 0.6)]
                m.face(q if side > 0 else [q[1], q[0], q[3], q[2]], cap, uv if side > 0 else [uv[1], uv[0], uv[3], uv[2]], l)
        u += far


def around(m, profile, sides, panel, l, times=1):
    """Like turned(), but the panel is shown several times on the way round."""
    profile = np.array(profile, float)[::-1]
    d = np.gradient(profile, axis=0) if len(profile) > 2 else np.tile(profile[1] - profile[0], (2, 1))
    out, up = -d[:, 1] / np.hypot(*d.T), d[:, 0] / np.hypot(*d.T)
    for n in range(times):
        a = 2 * PI * (n + np.linspace(0, 1, sides // times + 1)) / times
        p = np.stack([np.outer(np.sin(a), profile[:, 0]), np.tile(profile[:, 1], (len(a), 1)), np.outer(np.cos(a), profile[:, 0])], 2)
        normals = np.stack([np.outer(np.sin(a), out), np.tile(up, (len(a), 1)), np.outer(np.cos(a), out)], 2)
        w, h = m.panels[panel][:2]
        v = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(profile, axis=0).T))])
        m.grid(p, panel, l, normals=normals, show=np.stack(np.meshgrid(np.linspace(0, w, len(a)), v / v[-1] * h, indexing="ij"), 2))


def disc(m, x, y, z, r, sides, panel, l):
    """A round plate that looks along z."""
    w, h = m.panels[panel][:2]
    a = np.arange(sides) * 2 * PI / sides
    p = np.stack([x + r * np.cos(a), y + r * np.sin(a), np.full(sides, z)], 1)
    uv = np.stack([w / 2 + np.cos(a) * w / 2, h / 2 - np.sin(a) * h / 2], 1)
    for n in range(1, sides - 1):
        m.face(p[[0, n, n + 1]], panel, uv[[0, n, n + 1]], l)


def flag(m, x, y, z, w, h, panel, l, turn=0.4, steps=3):
    with m.at(x, y, z, turn):
        t = np.linspace(0, 1, steps + 1)
        wave = 0.16 * np.sin(t * 5.5) * t
        up, low = np.stack([t * w, -0.10 * t * h, wave], 1), np.stack([t * w * 0.97, -h - 0.16 * t * h, wave + 0.06], 1)
        m.grid(np.stack([up, low], 1), panel, l)


# ---------------------------------------------------------------- the town of the Nile Delta

STONE_D, STONE_L = (202, 180, 142), (218, 202, 170)
SHUTTER = (104, 128, 108)


def sandstone(s, tone=STONE_D, high=0.5):
    s.blocks(1.05, high, [tone], 0.84)
    s.put(np.clip(s.rough(2.2, 5) * 0.6, 0, 1), (184, 158, 118), 0.5)
    s.put(np.clip(s.rough(1.4, 4) * 0.6 - 0.15, 0, 1), (222, 206, 176), 0.5)


def cornice(s, y, high=0.3):
    s.put(s.area(-1, y, 99, y + high), STONE_L)
    s.times(1 - 0.34 * s.area(-1, y + high, 99, y + high + 0.2, 0.14))


def clock_tower():
    m = Model("clock-tower", 1024, 31)
    X, F, B, top, roof_y, below = 9.6, 8.4, -9.6, 5.6, 5.0, 1.5
    bay_x, bay_z = 3.2, 3.6
    wide, spring = 2.2, 2.5
    half = 2.5

    def arcade(bay):
        def paint(s):
            sandstone(s)
            r = wide / 2
            for n in range(round(s.w / bay)):
                x = (n + 0.5) * bay
                far = np.hypot(s.x - x, np.minimum(0, s.y - (top - spring)))
                ring = np.clip((0.30 - np.abs(far - r - 0.17)) * s.px, 0, 1) * (s.y < top - spring + 0.02)
                wedge = np.floor(np.arctan2(s.y - (top - spring), s.x - x) / PI * 11) % 2
                s.c += ((np.array(STONE_L) + (np.array((186, 142, 108)) - STONE_L) * wedge[..., None]) - s.c) * ring[..., None] * 0.9
                s.put(np.clip((r - far) * s.px, 0, 1) * (s.y < top + 0.1), (62, 54, 46))  # from afar the arches are only painted
                s.put(s.area(n * bay - 0.3, 1.2, n * bay + 0.3, 99), STONE_L, 0.55)  # the pillars stand out a little
                s.up += 0.05 * s.area(n * bay - 0.3, 1.2, n * bay + 0.3, 99)
                s.put(s.area(x - bay / 2 - 0.55, top - spring - 0.02, x - bay / 2 + 0.55, top - spring + 0.18), STONE_L)
            for y in (top - 0.62, top - 1.02):
                s.put(s.area(-1, y, 99, y + 0.12), (188, 148, 112), 0.5)
            cornice(s, 0.42, 0.28)
            s.streaks(0, 99, 0, 1.6, 0.40)
            s.streaks(0, 99, 0.75, 2.2, 0.28)
            s.ground_dirt(top, 1.1)
        return paint
    m.skin("arc_x", 6 * bay_x, top + below, arcade(bay_x), 0.95)
    m.skin("arc_z", 5 * bay_z, top + below, arcade(bay_z), 0.9)
    m.skin("soffit", 9, 0.8, one((176, 154, 120), 0.05, 0.8), 0.35)

    def shops(s):
        s.fill((196, 174, 138), 0.06, 1.5)
        s.put(s.area(-1, 3.4, 99, 99), (150, 160, 138), 0.7)
        for n in range(5):
            x = (n + 0.5) * s.w / 5
            s.window(x, 1.9, 1.7, 2.9, "shut" if n % 2 else "door", SHUTTER)
        s.ground_dirt(4.9, 0.6)
    m.skin("shops", 12, 4.9, shops, 0.4)

    def paving(s):
        s.fill((186, 168, 138), 0.05, 2)
        s.blocks(0.8, 0.8, [(190, 172, 142)], 0.82)
        s.put(np.clip(s.rough(1.6, 5), 0, 1), DUST, 0.5)
    m.skin("paving", 19.2, 18, paving, 0.35)

    def roof(s):
        """Cement tiles in two colours, laid in 1931 and mended ever since."""
        s.roof((184, 158, 126), 99)
        size = 0.62
        i, j = np.floor(s.x / size), np.floor(s.y / size)
        some = np.sin(i * 127.1 + j * 311.7) * 43758.5453
        some -= np.floor(some)
        tile = np.array((176, 134, 104)) + (np.array((196, 176, 144)) - (176, 134, 104)) * (((i + j) % 2)[..., None] * 0.75 + 0.25 * some[..., None])
        tile = tile * (0.88 + 0.22 * some)[..., None]
        s.c += (tile - s.c) * (0.66 * np.clip(0.95 + 0.5 * s.rough(2.2, 4), 0, 1))[..., None]
        joint = np.maximum(np.abs(s.x / size - i - 0.5), np.abs(s.y / size - j - 0.5)) > 0.44
        s.times(1 - 0.13 * joint)
        for x, y, w, h, c in ((3.2, 3.4, 2.6, 2.0, (170, 162, 148)), (15.4, 14.6, 3.0, 2.0, (150, 142, 128)), (16.6, 5.0, 1.8, 3.2, (188, 176, 152)), (6.0, 15.8, 3.6, 1.4, (178, 160, 132))):
            s.put(s.area(x - w / 2, y - h / 2, x + w / 2, y + h / 2, 0.03, 0.10), c, 0.8)
        edge = np.minimum(np.minimum(s.x, s.w - s.x), np.minimum(s.y, s.h - s.y))
        s.put(np.clip(1.2 - edge / (0.8 + 0.5 * s.noise(1.2)).clip(0.2), 0, 1), (132, 112, 88), 0.6)
        s.put(np.clip(s.rough(2.6, 5) * 0.8 - 0.1, 0, 1), (204, 186, 152), 0.5)
        s.put(np.clip(s.rough(1.3, 4) - 0.45, 0, 1), (104, 90, 74), 0.6)
        s.cloth(3.0, 14.2, 2.6, 1.6, [(140, 84, 70), (184, 164, 130), (96, 88, 82)], False, 0.22)
        s.heap(16.9, 10.6, 1.5, 2.2, (150, 100, 74))
    m.skin("roof", 19.2, 18, roof, 1.0)
    m.skin("high_roof", 10.4, 10.4, roof_small, 0.9)
    m.skin("rim", 19.2, 1.4, lambda s: (s.fill((204, 184, 148), 0.06, 1.0), s.put(s.area(-1, 0, 99, 0.32), (212, 196, 164)), s.times(1 - 0.12 * (np.abs(s.x / 0.9 % 1 - 0.5) > 0.46)), s.streaks(0, 99, 0.35, 0.8, 0.45)), 0.5)

    def clere(s):
        sandstone(s, (208, 188, 152))
        for n in range(4):
            s.window((n + 0.5) * s.w / 4, 0.75, 1.5, 1.15, "shut" if n != 2 else "half", SHUTTER, STONE_L)
        cornice(s, 0.3, 0.2)
        s.streaks(0, 99, 0, 1.4, 0.4)
        s.ground_dirt(s.h, 0.4)
    m.skin("clere", 10.4, 2.5, clere, 0.9)

    def shaft(s):
        sandstone(s, (208, 188, 152), 0.55)
        for x0, x1 in ((-1, 0.85), (4.15, 9)):
            s.put(s.area(x0, 0, x1, 99), STONE_L, 0.6)
            s.times(1 - 0.16 * (s.area(x0, 0, x1, 99) * ((s.y / 0.55 % 1) < 0.14)))
        deep = s.area(0.85, 0.5, 4.15, s.h - 0.4)
        s.up -= 0.10 * deep
        s.times(1 - 0.30 * s.area(0.85, 0.5, 4.15, 0.95, 0.2) * deep - 0.25 * s.area(0.85, 0.5, 1.05, 99, 0.1) * deep)
        for x in (1.75, 3.25):
            s.window(x, 1.2, 0.85, 2.1, "shut", SHUTTER, STONE_L)
            s.window(x, 4.7, 0.85, 2.1, "half" if x < 2 else "shut", SHUTTER, STONE_L)
        s.streaks(0, 99, 0, 5.0, 0.42)
        s.streaks(0, 99, 0, 1.4, 0.3)
        s.ground_dirt(s.h, 0.6)
    m.skin("shaft", 5, 8.8, shaft, 1.0)

    def stage(s):
        sandstone(s, STONE_L, 0.5)
        far = np.hypot(s.x - s.w / 2, s.y - s.h / 2)
        s.put(np.clip((1.86 - far) * s.px, 0, 1), (188, 148, 112), 0.7)
        s.put(np.clip((1.72 - far) * s.px, 0, 1), (120, 104, 84))
        s.streaks(0, 99, 0, 3.0, 0.38)
        for x in (0.3, s.w - 0.3):
            s.put(s.area(x - 0.3, -1, x + 0.3, 99), (214, 196, 162), 0.6)
    m.skin("stage", 4.7, 4.1, stage, 1.0)

    def clock(s):
        s.fill((226, 220, 200), 0.03, 0.8)
        dx, dy = s.x - 1.5, 1.5 - s.y
        far, a = np.hypot(dx, dy), np.arctan2(dx, dy)
        s.put(np.clip((far - 1.30) * s.px, 0, 1), (58, 60, 54))
        s.put(np.clip((0.045 - np.abs(far - 1.16)) * s.px + 0.4, 0, 1), (74, 72, 64), 0.8)
        for n in range(12):  # strokes, no numbers
            along, across = dx * np.sin(n * PI / 6) + dy * np.cos(n * PI / 6), dx * np.cos(n * PI / 6) - dy * np.sin(n * PI / 6)
            wide_ = 0.075 if n % 3 == 0 else 0.045
            s.put(np.clip((wide_ - np.abs(across)) * s.px + 0.4, 0, 1) * (along > (0.80 if n % 3 == 0 else 0.92)) * (along < 1.12), (48, 48, 44))
        for angle, long, wide_ in ((-1.02, 0.70, 0.085), (0.62, 1.05, 0.055)):  # ten past ten, about
            along, across = dx * np.sin(angle) + dy * np.cos(angle), dx * np.cos(angle) - dy * np.sin(angle)
            s.put(np.clip((wide_ * (1.25 - 0.6 * along / long) - np.abs(across)) * s.px + 0.4, 0, 1) * (along > -0.22) * (along < long), (34, 34, 32))
        s.put(np.clip((0.11 - far) * s.px, 0, 1), (34, 34, 32))
        s.streaks(0, 9, 0.2, 2.4, 0.3, (132, 104, 74))
        s.r[:] = 0.5
    m.skin("clock", 3, 3, clock, 1.5)
    m.skin("cornice", 5.6, 0.5, lambda s: (s.fill(STONE_L, 0.05, 0.8), s.times(1 - 0.4 * s.area(-1, 0.24, 99, 0.5) * (np.abs(s.x / 0.35 % 1 - 0.5) > 0.26)), s.streaks(0, 99, 0, 0.5, 0.4)), 0.9)
    m.skin("slab", 5.6, 5.6, lambda s: (s.roof((186, 170, 140), 9), s.put(np.clip(s.rough(1.2, 5), 0, 1), (150, 132, 106), 0.4)), 0.9)
    m.skin("pale", 5.6, 5.6, one((196, 178, 146), 0.06, 0.8), 0.2)
    m.skin("floor", 5.6, 5.6, one((188, 170, 138), 0.06, 0.8), 0.4)
    m.skin("balcony", 5.2, 0.8, lambda s: (s.fill(STONE_L, 0.05, 0.6), s.put(s.area(-1, 0.18, 99, 0.62) * (np.abs(s.x / 0.4 % 1 - 0.5) < 0.24), (96, 82, 64), 0.85), s.streaks(0, 99, 0, 0.8, 0.35)), 0.9)
    m.skin("pier", 0.7, 2.6, lambda s: (sandstone(s, STONE_L), s.streaks(0, 9, 0, 1.6, 0.4), s.put(s.area(-1, 0.1, 9, 0.35), (188, 148, 112), 0.5)), 0.8)
    m.skin("awning_a", 2.9, 1.9, awning((98, 124, 104), (214, 204, 180)), 0.9)
    m.skin("awning_b", 2.9, 1.9, awning((156, 84, 68), (214, 202, 176)), 0.9)
    m.skin("flag", 2.2, 1.3, one((92, 118, 92), 0.10, 0.6), 0.5)

    def fruit(s):
        s.fill((120, 92, 62), 0.05, 0.3)
        for n, c in enumerate(((176, 104, 52), (104, 118, 62), (164, 132, 66), (150, 66, 50))):
            a = s.area(0.08 + 0.55 * (n % 2), 0.08 + 0.55 * (n // 2), 0.55 + 0.55 * (n % 2), 0.55 + 0.55 * (n // 2))
            c = np.array(c, float) * (1 + 0.25 * s.noise(0.09) + 0.1 * s.grain())[..., None]
            s.c += (c - s.c) * a[..., None]
            s.up += 0.05 * a * (1 + s.noise(0.09))
    m.skin("fruit", 1.2, 1.2, fruit, 1.3)
    m.skin("crate", 1.2, 0.6, lambda s: (s.fill((156, 126, 86), 0.08, 0.3), s.times(1 - 0.5 * (np.abs(s.y / 0.2 % 1 - 0.5) > 0.38)), s.put(np.clip(s.rough(0.4, 3), 0, 1), DUST, 0.3)), 0.8)
    m.skin("sack", 1.2, 0.6, one((178, 158, 122), 0.12, 0.2), 0.5)
    misc(m), dish_skin(m), tank_skin(m, (168, 160, 146))
    m.skin("hut", 3, 2.3, lambda s: (sandstone(s), s.streaks(0, 9, 0, 1.6, 0.45), s.ground_dirt(2.3, 0.5)), 0.6)
    m.skin("hut_door", 2.6, 2.3, lambda s: (sandstone(s), s.window(1.3, 0.4, 0.95, 1.9, "door", SHUTTER)), 0.7)

    m.skin("hut_top", 2.8, 2.8, lambda s: (s.roof((190, 172, 140), 9), s.put(np.clip(s.rough(0.8, 4), 0, 1), (140, 122, 98), 0.4)), 0.8)

    # The market hall: arcades on all sides, a tiled roof, and in its middle a higher part with windows that let the heat out.
    for l, steps in (("0", 8), ("1", 4)):
        with m.at(z=F):
            arches(m, -X, bay_x, 6, -below, top, spring, wide, 0.55, "arc_x", "soffit", l, steps, 0.0, 1.0)
        with m.at(z=B, turn=PI):
            arches(m, -X, bay_x, 6, -below, top, spring, wide, 0.55, "arc_x", "soffit", l, steps, 0.0, 1.0)
        for s in (1, -1):
            with m.at(x=s * X, z=(F + B) / 2, turn=s * PI / 2):
                arches(m, -2.5 * bay_z, bay_z, 5, -below, top, spring, wide, 0.55, "arc_z", "soffit", l, steps, 0.0, 1.0)
    room(m, -X, X, B, F, -below, top, ["arc_x", "arc_z", "arc_x", "arc_z"], "23")
    m.flat(-X, X, B, F, 0.12, "paving", l="01")
    room(m, -6, 6, -6, 4.9, 0.1, 4.95, "shops", "01", fit=True)
    m.flat(-X, X, B, F, roof_y, "roof")
    t = 0.32
    for k, (a, b, c, d) in enumerate(((-X, X, F - t, F), (-X, X, B, B + t), (-X, -X + t, B + t, F - t), (X - t, X, B + t, F - t))):
        m.box(a, b, roof_y, top, c, d, "rim", "rim", l="012", without=["bflr", "bklr", "bfkl", "bfkr"][k])
        m.box(*[(a, b, top - 0.72, top - 0.42, F, F + 0.22), (a, b, top - 0.72, top - 0.42, B - 0.22, B), (-X - 0.22, -X, top - 0.72, top - 0.42, B, F), (X, X + 0.22, top - 0.72, top - 0.42, B, F)][k], "cornice", l="01", without=["bk", "bf", "br", "bl"][k])
    room(m, -5.2, 5.2, -5.2, 5.2, roof_y - 0.02, 7.45, "clere", "0123")
    m.flat(-5.2, 5.2, -5.2, 5.2, 7.05, "high_roof", l="012")
    m.flat(-5.2, 5.2, -5.2, 5.2, 7.45, "high_roof", l="3")
    for k in range(4):
        with m.at(turn=k * PI / 2):
            m.face([(5.2, 7.45, 5.2), (4.9, 7.45, 4.9), (-4.9, 7.45, 4.9), (-5.2, 7.45, 5.2)], "rim", [(10.4, 0.3), (10.1, 0), (0.3, 0), (0, 0.3)], "012")
            m.face([(4.9, 7.04, 4.9), (-4.9, 7.04, 4.9), (-4.9, 7.45, 4.9), (4.9, 7.45, 4.9)], "rim", [(10, 0.7), (0.2, 0.7), (0.2, 0.3), (10, 0.3)], "01")
            m.box(-5.35, 5.35, 6.95, 7.15, 5.2, 5.35, "cornice", l="0", without="bk")

    # The tower.
    room(m, -half, half, -half, half, 7.0, 15.7, "shaft", "0123")
    m.box(-2.8, 2.8, 15.6, 16.0, -2.8, 2.8, "cornice", "floor", l="012", without="")
    q = 2.35
    room(m, -q, q, -q, q, 16.0, 20.1, "stage", "0123")
    for k in range(4):
        with m.at(turn=k * PI / 2):
            for l, n in (("0", 20), ("1", 12), ("2", 8), ("3", 6)):
                disc(m, 0, 18.05, q + 0.10, 1.5, n, "clock", l)
            for l, n in (("0", 16), ("1", 8)):  # the hood that keeps the rain off the clock
                a = np.linspace(-0.15, PI + 0.15, n // 2 + 1)
                for a0, a1 in zip(a[:-1], a[1:]):
                    p = [(1.62 * np.cos(w), 18.05 + 1.62 * np.sin(w)) for w in (a0, a1)]
                    m.face([(*p[1], q), (*p[0], q), (*p[0], q + 0.3), (*p[1], q + 0.3)], "ledge", m.all_of("ledge"), l)
                    i = [(1.45 * np.cos(w), 18.05 + 1.45 * np.sin(w)) for w in (a0, a1)]
                    m.face([(*i[0], q + 0.3), (*p[0], q + 0.3), (*p[1], q + 0.3), (*i[1], q + 0.3)], "ledge", m.all_of("ledge"), l)
    m.box(-2.95, 2.95, 20.1, 20.5, -2.95, 2.95, "cornice", "floor", l="0123", without="")
    room(m, -2.7, 2.7, -2.7, 2.7, 20.5, 21.25, "balcony", "012", fit=True)
    for k in range(4):
        with m.at(turn=k * PI / 2):
            m.face([(2.7, 21.25, 2.7), (2.5, 21.25, 2.5), (-2.5, 21.25, 2.5), (-2.7, 21.25, 2.7)], "ledge", m.all_of("ledge"), "01")
            m.face([(2.5, 20.5, 2.5), (-2.5, 20.5, 2.5), (-2.5, 21.25, 2.5), (2.5, 21.25, 2.5)], "balcony", m.all_of("balcony"), "01")
            with m.at(1.55, 20.5, 1.55):
                m.box(-0.3, 0.3, 0, 2.3, -0.3, 0.3, "pier", l="012", without="bt")
            m.box(-0.14, 0.14, 20.5, 22.8, 1.46, 1.74, "pier", l="0", without="bt")
    m.box(-1.85, 1.85, 22.4, 23.0, -1.85, 1.85, "cornice", l="012", without="t")
    room(m, -1.6, 1.6, -1.6, 1.6, 20.5, 23.0, "balcony", "3", fit=True)
    m.box(-2.6, 2.6, 23.0, 23.3, -2.6, 2.6, "cornice", "slab", l="012", without="")
    m.box(-2.6, 2.6, 23.0, 23.3, -2.6, 2.6, "cornice", l="3", without="bt")
    m.box(-1.5, 1.5, 23.3, 23.62, -1.5, 1.5, "cornice", "hut_top", l="012", without="b")
    m.flat(-2.6, 2.6, -2.6, 2.6, 23.3, "pale", l="3")
    m.box(-0.45, 0.45, 23.6, 24.0, -0.45, 0.45, "ledge", l="01", without="b")
    m.bar((0, 23.9, 0), (0, 27.6, 0), 0.13, "iron", "012", 3, 0.06)
    flag(m, 0.04, 27.4, 0, 2.0, 1.2, "flag", "01", 0.35), flag(m, 0.04, 27.4, 0, 2.0, 1.2, "flag", "2", 0.35, 1)

    # Awnings and goods in front of the arches. They stay behind z = 10.
    for n, (panel, drop) in enumerate((("awning_a", 0), ("awning_b", 0.1), (None, 0), ("awning_a", 0.05), ("awning_b", 0), ("awning_a", 0.12))):
        x = -X + (n + 0.5) * bay_x
        if panel:
            y0, y1, z = 3.72 - drop, 3.05 - drop, 9.92
            m.face([(x - 1.4, y1, z), (x + 1.4, y1 - 0.05, z), (x + 1.4, y0, F + 0.05), (x - 1.4, y0, F + 0.05)], panel, [(0.05, 1.6), (2.85, 1.6), (2.85, 0), (0.05, 0)], "0123")
            m.face([(x - 1.4, y1 - 0.28, z + 0.02), (x + 1.4, y1 - 0.33, z + 0.02), (x + 1.4, y1 - 0.05, z), (x - 1.4, y1, z)], panel, [(0.05, 1.9), (2.85, 1.9), (2.85, 1.62), (0.05, 1.62)], "01")
            for s in (-1, 1):
                m.bar((x + s * 1.35, 0, z - 0.05), (x + s * 1.35, y1, z - 0.05), 0.07, "wood", "01", 2)
        dice = np.random.default_rng(n + 3)
        for k in range(3 if panel else 2):
            w, a, z = dice.uniform(0.35, 0.5), x - 0.95 + k * 0.92 + dice.uniform(-0.1, 0.1), 9.3 + dice.uniform(-0.15, 0.1)
            with m.at(a, 0, z, dice.uniform(-0.2, 0.2)):
                m.box(-w, w, 0, dice.uniform(0.45, 0.85), -0.36, 0.36, "crate", "fruit", l="01" if k < 2 else "0", without="bk")
    for x, z, h in ((-0.9, 9.35, 0.8), (0.95, 9.5, 0.65), (6.3, 9.75, 0.6)):
        lump(m, x, 0, z, 0.8, 0.45 if z > 9.7 else 0.7, h, "sack", "0", int(z * 9))
    # What stands on the roof.
    hut(m, 6.2, 8.6, -8.9, -6.4, roof_y, 2.3, "hut", "hut_top", "hut_door", "0123")
    tank(m, -7.9, roof_y, -7.9, 0.8, 1.5), tank(m, -7.8, roof_y, -5.8, 0.65, 1.2, "01")
    dish(m, 8.4, roof_y, 7.2, 0.35), dish(m, 7.6, 7.3, -7.0, 0.35, 0.45)
    lump(m, 4.6, roof_y, 7.0, 1.5, 0.9, 0.5, "sack", "01", 5)
    for x, z, turn in ((-8.0, 1.0, 0.2), (-7.2, 1.3, -0.3), (7.4, -3.4, 0.1)):
        with m.at(x, roof_y, z, turn):
            m.box(-0.5, 0.5, 0, 0.55, -0.35, 0.35, "crate", l="01", without="b")
    return m


def roof_small(s):
    s.roof((192, 172, 138), 2.6)
    size = 0.62
    i, j = np.floor(s.x / size), np.floor(s.y / size)
    s.put(((i + j) % 2) * np.clip(0.8 + 0.6 * s.rough(1.8, 4), 0, 1), (172, 134, 106), 0.38)
    far = np.maximum(np.abs(s.x - s.w / 2), np.abs(s.y - s.h / 2))
    s.put(np.clip(1.1 - np.abs(far - 2.5) / (0.8 + 0.3 * s.noise(0.8)), 0, 1), (120, 102, 82), 0.55)


def awning(a, b):
    """Cloth in stripes: three summers in the sun, one of them with a goat on it."""
    def paint(s):
        s.fill(b, 0.05, 0.6)
        s.put((s.x / 0.48 % 1 < 0.5) * 1.0, a)
        s.times(1 + 0.10 * s.noise(0.6, 3) + 0.05 * s.rough(0.5, 3))
        s.put(np.clip(s.rough(0.7, 4) * 0.8, 0, 1), (196, 180, 150), 0.45)
        s.put(s.area(1.7, 0.5, 2.1, 1.0), (150, 134, 106), 0.7)
        s.put(np.clip((s.y - 1.1) * 0.6, 0, 1) * np.clip(0.7 + s.noise(0.5), 0, 1), (128, 108, 82), 0.4)
    return paint


def water_tower():
    m = Model("water-tower", 512, 32)
    m.deep = 0.55

    def concrete(s, tone=(176, 168, 152)):
        s.fill(tone, 0.06, 1.5)
        s.put(np.clip(s.rough(2.0, 5) * 0.7, 0, 1), (148, 138, 122), 0.6)
        lift = np.abs(s.y / 1.2 % 1 - 0.5) > 0.475
        s.times(1 - 0.14 * lift)

    def rust(s, y, long, much=0.6):
        s.streaks(0, 99, y, long, much, (136, 82, 52), 0.16)
        s.streaks(0, 99, y, long * 0.6, 0.45, (74, 62, 52), 0.10)

    def shaft(s):
        concrete(s, (194, 184, 164))
        rust(s, 0, 7, 0.45)
        s.times(1 - 0.18 * (np.abs(s.x / s.w * 8 % 1 - 0.5) < 0.3))
        for n in range(3):
            s.window(s.w / 8 * 4.5, 1.6 + n * 3.6, 0.5, 0.9, "glass", (110, 104, 92))
        s.ground_dirt(s.h - 1.5, 1.6)
    m.skin("shaft", 9, 14.5, shaft, 0.75)

    def bowl(s):
        concrete(s, (184, 175, 158))
        s.times(1 - 0.10 * (np.abs(s.x / s.w * 16 % 1 - 0.5) > 0.45))
        rust(s, 0, 3.2, 0.7)
    m.skin("bowl", 24, 3.6, bowl, 0.55)

    def drum(s):
        concrete(s, (196, 188, 170))
        band = s.area(-1, 0.75, 99, 1.75, 0, 0.02)
        s.put(band * np.clip(0.95 - 0.8 * np.clip(s.rough(0.8, 5) - 0.1, 0, 1), 0, 1), (92, 124, 140), 0.9)
        s.times(1 - 0.10 * (np.abs(s.x / s.w * 16 % 1 - 0.5) > 0.46))
        s.put(np.clip(s.rough(0.9, 5) - 0.45, 0, 1), (146, 116, 88), 0.8)
        rust(s, 0, 2.8, 0.75)
        s.put(np.clip((s.y - s.h + 0.35) * 4, 0, 1) * np.ones_like(s.up), (110, 98, 82), 0.5)
    m.skin("drum", 24.5, 3.5, drum, 0.8)

    def lid(s):
        """The roof as seen from above: rays of joints, tar around the hatch, puddles that have dried."""
        s.fill((190, 180, 160), 0.05, 1.5)
        dx, dy = s.x - s.w / 2, s.y - s.h / 2
        far, a = np.hypot(dx, dy), np.arctan2(dx, dy)
        s.times(1 - 0.16 * np.clip(1.2 - np.abs((a / PI * 8) % 1 - 0.5) * far * PI / 8 * s.px * 0.8, 0, 1))
        s.put(np.clip(s.rough(1.6, 5) * 0.8, 0, 1), (150, 134, 110), 0.6)
        s.put(np.clip(1 - np.abs(far - 3.5) / (0.45 + 0.2 * s.noise(0.8)), 0, 1), (112, 98, 80), 0.6)
        s.put(np.clip(1.3 - far / (1.2 + 0.2 * s.noise(0.7)), 0, 1), (104, 96, 86), 0.7)
        s.put(s.spot(6.0, 5.2, 0.9, 0.5), (140, 92, 62), 0.6)
        s.put(s.spot(2.4, 2.8, 1.2, 0.6), (208, 194, 166), 0.5)
    m.skin("lid", 8, 8, lid, 0.95)
    m.skin("rib", 0.7, 14, lambda s: (concrete(s, (206, 196, 176)), rust(s, 0, 5, 0.35), s.ground_dirt(s.h - 1.5, 1.3)), 0.5)
    m.skin("rust", 0.5, 1.0, one((126, 84, 60), 0.12, 0.3, 0.8, 0.3), 0.5)
    m.skin("rail", 4, 0.3, one((132, 96, 74), 0.12, 0.3, 0.8, 0.3), 0.3)
    m.skin("door", 1.1, 2.1, lambda s: s.window(0.55, 0.05, 1.0, 2.05, "door", (96, 118, 124)), 0.7)
    m.skin("hatch", 1.2, 0.7, one((158, 146, 126), 0.1, 0.4), 0.5)

    for l, n in (("0", 24), ("1", 16), ("2", 10), ("3", 6)):
        body = [(1.5, -1.5), (1.32, 1.5), (1.15, 11.2)]
        if l in "23":  # from afar the ribs are the edges of the shaft
            m.turned([(2.0, -1.5), (1.4, 12.0)], 8 if l == "2" else 5, "shaft", l, smooth=False)
        else:
            m.turned(body if l == "0" else body[::2], n if l == "0" else 10, "shaft", l)
        flare = [(1.15, 11.2), (1.7, 12.6), (2.9, 13.9), (3.75, 14.7)]
        m.turned({"0": flare, "1": flare[0::2] + flare[3:]}.get(l, flare[::3]), n, "bowl", l)
        if l == "3":
            m.turned([(3.75, 14.7), (3.9, 18.4)], n, "drum", l)
            m.turned([(3.9, 18.4), (0, 19.4)], n, "lid", l, smooth=False)
            continue
        m.turned([(3.75, 14.7), (3.85, 18.05)], n, "drum", l, (0, 0, 1, 1))
        if l != "2":
            m.turned([(3.85, 18.05), (4.0, 18.15), (4.0, 18.4)], n, "rail", l, smooth=False)
        # The roof is a flat cone.
        a = np.arange(n + 1) * 2 * PI / n
        for i in range(n):
            ring = [(4.0, 18.4), (0.8, 19.25)]
            p = [(r * np.sin(a[k]), y, r * np.cos(a[k])) for k, (r, y) in ((i, ring[0]), (i + 1, ring[0]), (i + 1, ring[1]), (i, ring[1]))]
            m.face(p, "lid", [(4 + x, 4 + z) for x, _, z in p], l)
        k = {"0": 10, "1": 6, "2": 4}[l]
        m.turned([(0.8, 19.1), (0.8, 19.85)], k, "hatch", l, smooth=False), m.lid(0.86, 19.85, k, "hatch", l)
    for k in range(8):  # ribs that carry the bowl
        with m.at(turn=(k + 0.5) * PI / 4):
            for l, line in (("0", [(-1.5, 2.05), (6.0, 1.52), (11.2, 1.48), (13.9, 3.05)]), ("1", [(-1.5, 2.05), (12.0, 1.42)])):
                for (a, b), (c, d) in zip(line[:-1], line[1:]):
                    w, deep, v0, v1 = 0.17, 1.0, 12.5 - min(a, 12.4), 12.5 - min(c, 12.4)
                    m.face([(-w, a, b), (w, a, b), (w, c, d), (-w, c, d)], "rib", [(0, v0), (0.34, v0), (0.34, v1), (0, v1)], l)
                    for s in (-1, 1):
                        p = [(s * w, a, b), (s * w, a, b - deep), (s * w, c, d - deep), (s * w, c, d)]
                        m.face(p if s > 0 else p[::-1], "rib", [(0.35, v0), (0.7, v0), (0.7, v1), (0.35, v1)][::s], l)
    m.face([(-0.5, 0, 1.52), (0.5, 0, 1.52), (0.5, 2.1, 1.47), (-0.5, 2.1, 1.47)], "door", m.all_of("door"), "01")
    m.box(-0.8, 0.8, -1.0, 0.12, 1.2, 2.1, "hatch", l="01", without="bk")
    # The ladder: up the shaft, round the bowl, up the tank.
    with m.at(turn=0.0):
        for s in (-1, 1):
            line = [(s * 0.24, 2.4, 1.72), (s * 0.24, 12.0, 1.72), (s * 0.24, 14.6, 4.02), (s * 0.24, 19.0, 4.12)]
            for a, b in zip(line[:-1], line[1:]):
                m.bar(a, b, 0.08, "rust", "01", 2)
        for l, step in (("0", 0.45), ("1", 1.3)):
            for y in np.arange(2.6, 18.9, step):
                z = np.interp(y, [2.4, 12.0, 14.6, 19.0], [1.72, 1.72, 4.02, 4.12])
                m.face([(-0.24, y, z), (0.24, y, z), (0.24, y + 0.07, z), (-0.24, y + 0.07, z)], "rust", m.all_of("rust"), l)
    for l, n in (("0", 20), ("1", 9)):  # a rail around the roof
        a = np.linspace(0.12, 2 * PI - 0.12, n + 1)
        for i in range(n):
            p, q = [np.array([3.85 * np.sin(t), 0, 3.85 * np.cos(t)]) for t in (a[i], a[i + 1])]
            for y in (19.2, 18.85) if l == "0" else (19.2,):
                m.bar(p + [0, y, 0], q + [0, y, 0], 0.07, "rust", l, 2)
            m.bar(p + [0, 18.4, 0], p + [0, 19.2, 0], 0.07, "rust", l, 2)
    m.bar((0.4, 19.8, 0), (0.4, 20.6, 0), 0.05, "rust", "01", 2)
    return m


# ---------------------------------------------------------------- what the bay is made of

GRANITE, WARM, PALE, LICHEN = (138, 132, 122), (156, 141, 120), (172, 164, 148), (178, 174, 142)
MOSS, WET, SLATE, LEAD, WEED = (82, 84, 58), (74, 72, 64), (92, 94, 98), (134, 138, 140), (52, 54, 38)
TILE = 0.62


def chance(*n):
    some = np.sin(sum(k * f for k, f in zip(n, (127.1, 311.7, 74.7)))) * 43758.5453
    return some - np.floor(some)


def granite(s, tones=(GRANITE, WARM), high=0.42, long=0.8, dirt=1.0, y0=0.0):
    """Granite in courses: no two stones have the same colour or the same length. Lichen sits where the stone is dry."""
    row = np.floor((s.y - y0) / high)
    count = max(1, round(s.w / long))
    along = s.x / s.w * count + 0.5 * (row % 2) + 0.35 * chance(row, 3)
    along = along + 0.16 * np.sin(along * 2 * PI / max(1, count // 3 or 1) * 1 + row * 2.4) * (count >= 3)
    col = np.floor(along) % count
    a, b = chance(row, col), chance(row, col, 5)
    c = np.array(tones[0], float) + (np.array(tones[1], float) - tones[0]) * b[..., None]
    c = c * (0.80 + 0.36 * a)[..., None]
    near_y, near_x = np.abs((s.y - y0) / high - row - 0.5) * high, np.abs(along - np.floor(along) - 0.5) * s.w / count
    gap = np.clip((np.maximum(near_y - high / 2, near_x - s.w / count / 2) + 0.035) * s.px * 0.8, 0, 1)
    c = c * (1 - 0.30 * gap)[..., None] * (1 + 0.06 * s.rough(1.2, 4) + 0.03 * s.grain())[..., None]
    s.c[:] = c
    s.up += 0.03 * a - 0.03 * gap
    s.put(np.clip(s.rough(1.8, 5) * 0.8 - 0.05, 0, 1), WET, 0.42 * dirt)
    s.put(np.clip(s.rough(0.8, 5) - 0.40, 0, 1), LICHEN, 0.75)
    s.put(np.clip(s.rough(0.5, 4) - 0.75, 0, 1), (166, 142, 90), 0.45)
    s.r[:] = 0.88


def damp(s, y, long=3.0, much=0.6):
    s.streaks(0, 99, y, long, much, (52, 50, 44), 0.14)
    s.streaks(0, 99, y, long * 0.5, much * 0.6, (88, 92, 62), 0.3)


def foot(s, y, high=1.0, colour=(66, 70, 46)):
    """Moss and wet earth at the foot of a wall that stands on y."""
    climb = np.clip(1 - (y - s.y) / (high * (1 + 0.45 * s.noise(0.9, 50) + 0.25 * s.noise(0.25, 50))), 0, 1)
    s.put(climb ** 0.7, colour, 0.7)


def slates(s, soot=(), north=0.3, seed=1, new=2, ridge=True, high=0.27, wide=0.24):
    """A roof of slate, seen from outside; y runs from the ridge down. Slates have been replaced for two hundred years."""
    row = np.floor(s.y / high)
    along = s.x / wide + 0.5 * (row % 2)
    col = np.floor(along)
    a, b = chance(row, col, seed), chance(col, row, seed + 7)
    c = np.array(SLATE, float) * (0.80 + 0.34 * a)[..., None]
    c = np.where((b > 0.92)[..., None], np.array((112, 104, 96)) * (0.8 + 0.4 * a)[..., None], c)  # some come from another quarry
    c = np.where((b < 0.10)[..., None], np.array((94, 100, 92)) * (0.8 + 0.4 * a)[..., None], c)
    s.c[:] = c
    down = s.y / high - row
    s.times(1.05 - 0.20 * (1 - down) ** 2 - 0.34 * (down > 0.86) - 0.14 * (np.abs(along - col - 0.5) > 0.43))
    s.up += 0.05 * down + 0.012 * a
    s.times(1 + 0.10 * s.rough(2.2, 5))
    for _ in range(new):  # places that were mended: newer, darker, bluer slates in straight rows
        x, y, w, h = s.dice.uniform(0.1, 0.9) * s.w, np.round(s.dice.uniform(0.15, 0.8) * s.h / high) * high, s.dice.uniform(0.5, 1.4), high * s.dice.integers(2, 6)
        a_ = s.area(x - w, y, x + w, y + h, 0, 0.03)
        s.put(a_, (70, 74, 82) if s.dice.uniform() < 0.6 else (122, 122, 118), 0.5)
    s.put(np.clip(s.noise(1.3, 4) * 0.7, 0, 1), (120, 124, 120), 0.35)  # rain has washed paths
    s.put(np.clip(s.rough(1.3, 5) - 0.62 + north, 0, 1) * np.clip(0.35 + s.y / s.h, 0, 1) * np.clip(0.7 + 0.5 * s.noise(0.3), 0, 1), MOSS, 0.75)
    s.put(np.clip(s.rough(0.6, 4) - 0.7 + 0.3 * north, 0, 1), (158, 156, 122), 0.6)
    for x, r in soot:  # below a chimney
        s.put(np.clip(1.1 - np.hypot((s.x - x) / r, s.y / (r * 2.6)) + 0.35 * s.rough(0.7, 3), 0, 1), (42, 40, 40), 0.7)
    if ridge:
        s.put(s.area(-1, -1, 99, 0.24, 0, 0.01), LEAD)
        s.times(1 - 0.18 * s.area(-1, 0, 99, 0.24) * (np.abs(s.x / 1.5 % 1 - 0.5) > 0.47) - 0.35 * s.area(-1, 0.24, 99, 0.36, 0.05))
        s.streaks(0, 99, 0.24, 1.6, 0.35, (148, 150, 146))
        s.up += 0.05 * s.area(-1, -1, 99, 0.24)
    s.put(np.clip((s.y - s.h + 0.35) * 3, 0, 1) * np.clip(0.6 + s.noise(0.5), 0, 1), (54, 56, 44), 0.6)
    s.r[:] = 0.72


def flags(s, size=0.75, tone=(132, 127, 116)):
    """A walk of granite slabs. Moss grows where no boot steps."""
    s.fill(tone, 0.05, 1.5)
    s.blocks(size * 1.4, size, [tone], 0.74)
    row, col = np.floor(s.y / size), np.floor(s.x / size / 1.4)
    s.times(0.90 + 0.18 * chance(row, col))
    s.put(np.clip(s.rough(1.6, 5) * 0.8, 0, 1), (112, 108, 96), 0.55)
    s.put(np.clip(s.rough(0.7, 5) - 0.45, 0, 1), LICHEN, 0.5)
    s.put(np.clip(s.rough(1.0, 4) - 0.5, 0, 1), WET, 0.55)


def cap_paint(s):
    """Panel "cap" of a parapet: from 0 to 0.55 its top, white with lichen and worn, below it the inner side."""
    granite(s, (GRANITE, PALE), 0.45, 0.8)
    s.put(s.area(-1, -1, 99, 0.55), (150, 147, 136), 0.6)
    s.put(s.area(-1, -1, 99, 0.6) * np.clip(s.rough(0.6, 4), 0, 1), (108, 104, 92), 0.6)
    s.put(s.area(-1, -1, 99, 0.6) * np.clip(s.rough(0.4, 4) - 0.2, 0, 1), LICHEN, 0.6)
    s.times(1 - 0.3 * s.area(-1, 0.56, 99, 0.7, 0.05))
    damp(s, 0.6, 1.3, 0.5)
    s.put(np.clip((s.y - s.h + 0.5) * 2, 0, 1) * np.clip(0.8 + s.noise(0.5), 0, 1), MOSS, 0.6)


def slit(s, x, y, h=1.3, wide=0.17):
    s.put(s.area(x - 0.42, y - 0.18, x + 0.42, y + h + 0.18), PALE, 0.55)
    s.hole(x, y, wide, h, (24, 24, 24), 0.25)
    s.hole(x, y + h - 0.12, wide * 2, wide * 1.6, (24, 24, 24), 0.25)
    s.streaks(x - 0.3, x + 0.3, y + h, 1.8, 0.55, (50, 48, 42))


def tide(s, y, high=1.7):
    """Below y - high the sea comes in twice a day."""
    line = y - high + 0.18 * s.noise(1.6, 50) + 0.06 * s.noise(0.3, 50)
    s.put(np.clip((s.y - line) * 2.2, 0, 1) * np.ones_like(s.up), (62, 62, 50), 0.72)
    s.put(np.clip((s.y - line - 0.45) * 1.8, 0, 1) * np.clip(0.75 + 0.6 * s.rough(0.6, 4), 0, 1), WEED, 0.75)
    s.put(np.clip(1 - np.abs(s.y - line + 0.05) / 0.10, 0, 1), (164, 160, 144), 0.45)
    s.r -= 0.3 * np.clip((s.y - line) * 2, 0, 1)


def corbels(s, y, step=0.8, high=0.55):
    """Painted stones that carry what is above y."""
    a = s.area(-1, y, 99, y + high)
    stone = np.abs(s.x / step % 1 - 0.5) < 0.24
    s.times(1 - 0.62 * a * ~stone)
    s.put(a * stone, PALE, 0.35)
    s.up += 0.10 * a * stone
    s.times(1 - 0.35 * s.area(-1, y + high, 99, y + high + 0.45, 0.25))


# ---------------------------------------------------------------- the town wall

WALK, MERLON, SILL = 6.5, 7.7, 7.02


def rampart():
    """Pieces join in the middle of a stone of the battlements. Everything that is painted runs on at x = 4 where it began at x = -4."""
    m = Model("rampart", 512, 41)
    m.repeats, m.deep = True, 0.5
    top = MERLON

    def outside(s):
        granite(s, (GRANITE, WARM), 0.44, 0.8)
        corbels(s, 1.28, 0.8, 0.5)
        for x in (1.6, 5.6):
            slit(s, x, 3.2)
        for x in (0.0, 2.0, 4.0, 6.0, 8.0):
            slit(s, x, 0.25, 0.65, 0.12)
        damp(s, 1.3, 5.5, 0.75)
        s.streaks(3.0, 3.7, 1.9, 5.0, 0.8, (46, 48, 38), 0.2)
        s.streaks(7.0, 7.7, 1.9, 5.0, 0.8, (46, 48, 38), 0.2)
        tide(s, top, 1.5)
    m.skin("outside", 8, top + 1.5, outside, 1.0, True)

    def inside(s):
        granite(s, (GRANITE, WARM), 0.40, 0.7)
        damp(s, 0.2, 3.5, 0.6)
        s.put(np.clip(s.rough(1.5, 5) - 0.25, 0, 1), (68, 76, 50), 0.6)  # ivy and moss
        foot(s, 6.75, 1.1)
    m.skin("inside", 8, 8.3, inside, 0.65, True)

    def walk(s):
        flags(s)
        s.put(np.clip(1.15 - s.y / (0.5 + 0.2 * s.noise(0.8)).clip(0.1), 0, 1) + np.clip(1.1 - (s.h - s.y) / (0.35 + 0.15 * s.noise(0.7)).clip(0.1), 0, 1), (88, 92, 64), 0.7)
        s.put(np.clip(1 - np.abs(s.y - 1.5 + 0.15 * s.noise(2)) / 0.7, 0, 1), (166, 158, 142), 0.35)  # where they walk
        s.streaks(3.0, 3.7, 0, 0.8, 0.5)
    m.skin("walk", 8, 3.2, walk, 1.0, True)
    m.skin("cap", 8, 1.9, cap_paint, 0.9, True)
    m.skin("stone", 1.2, 0.5, one((150, 143, 130), 0.10, 0.4), 0.6)
    m.skin("end", 4, 8.2, lambda s: (granite(s, (GRANITE, WARM)), s.times(1.7)), 0.3)  # brighter: its light is that of a joint

    o, i, b = 1.72, 1.14, -2.0  # outer and inner side of the parapet, inner side of the wall
    for l, xs, solid in (("012", [-4, -3.4, -2.6, -1.4, -0.6, 0.6, 1.4, 2.6, 3.4, 4], [1, 0, 1, 0, 1, 0, 1, 0, 1]), ("3", [-4, 4], [0])):
        crenels(m, [(x, o) for x in xs], [(x, i) for x in xs], solid, WALK - 0.05, WALK, SILL if l != "3" else 7.45, top, "outside", "cap", l, slope=0.12)
    v = lambda y: top - y
    for y0, y1, z0, z1, l in ((2.2, WALK - 0.05, o, o, "012"), (-1.5, 2.2, 2.0, o, "012"), (-1.5, WALK - 0.05, 2.0, o, "3")):
        m.face([(-4, y0, z0), (4, y0, z0), (4, y1, z1), (-4, y1, z1)], "outside", [(0, v(y0)), (8, v(y0)), (8, v(y1)), (0, v(y1))], l)
    m.flat(-4, 4, b, i, WALK, "walk", l="0123")
    for l in ("012",):
        m.face([(4, -1.5, b), (-4, -1.5, b), (-4, 6.75, b), (4, 6.75, b)], "inside", [(0, 8.25), (8, 8.25), (8, 0), (0, 0)], "0123")
        m.face([(-4, 6.75, b + 0.35), (4, 6.75, b + 0.35), (4, 6.75, b), (-4, 6.75, b)], "cap", [(0, 0.4), (8, 0.4), (8, 0.05), (0, 0.05)], l)
        m.face([(-4, WALK, b + 0.35), (4, WALK, b + 0.35), (4, 6.75, b + 0.35), (-4, 6.75, b + 0.35)], "cap", [(0, 1.2), (8, 1.2), (8, 0.95), (0, 0.95)], l)
    # Real stones under the parapet, and two spouts that let the rain out.
    for n in range(10):
        x = -4 + (n + 0.5) * 0.8
        m.box(x - 0.19, x + 0.19, 5.95, 6.42, o, o + 0.30, "stone", l="0", without="kb")
        m.box(x - 0.19, x + 0.19, 5.95, 6.42, o, o + 0.30, "stone", l="1", without="kbt")
    m.box(-4, 4, 6.42, 6.58, o, o + 0.34, "cap", l="01", without="lrk")
    for x in (-0.65, 3.35):
        m.box(x - 0.11, x + 0.11, 6.12, 6.32, o, o + 0.80, "stone", l="01", without="kb")
    for s in (-1, 1):  # both ends are closed, in case a piece stands alone
        for z0, z1, y1 in ((b, 1.8, WALK), (i, o, top)):
            q = [(s * 4, -1.5 if y1 == WALK else WALK, z1), (s * 4, -1.5 if y1 == WALK else WALK, z0), (s * 4, y1, z0), (s * 4, y1, z1)]
            m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], "end", [(0, y1 - q[0][1]), (z1 - z0, y1 - q[0][1]), (z1 - z0, 0), (0, 0)], "012")
    return m


def tower():
    m = Model("tower", 512, 42)
    m.deep = 0.5
    top, sill = 7.8, 7.05

    def outside(s):
        granite(s, (GRANITE, WARM), 0.44, 0.85)
        for n in range(3):
            slit(s, (n + 0.3) * s.w / 3, 2.6 + 1.1 * (n % 2))
        damp(s, 0, 5.5, 0.75)
        s.put(np.clip(s.noise(4, 4) - 0.2, 0, 1), WARM, 0.4)
        tide(s, 5.6, 1.4)
    m.skin("outside", 14.6, 7.2, outside, 0.95, True)

    def crown(s):
        granite(s, (GRANITE, WARM), 0.42, 0.8)
        corbels(s, 1.5, s.w / 20, 0.62)
        for n in range(5):
            slit(s, (n + 0.32) * s.w / 5, 0.22, 0.7, 0.13)
        damp(s, 0, 2, 0.45)
    m.skin("crown", 15.6, 2.4, crown, 0.9, True)

    def floor(s):
        flags(s, 0.8)
        far = np.hypot(s.x - s.w / 2, s.y - s.h / 2)
        s.put(np.clip(1.1 - (4.5 - far) / (0.7 + 0.25 * s.noise(0.8)), 0, 1), (82, 86, 58), 0.7)
        s.hole(6.1, 2.2, 1.1, 1.1, (74, 58, 44), 0.05)  # a hatch of planks
        s.times(1 - 0.35 * s.area(5.55, 2.2, 6.65, 3.3) * (np.abs(s.x / 0.22 % 1 - 0.5) > 0.4))
        s.put(s.spot(3.2, 5.6, 0.8, 0.7), (56, 52, 48), 0.6)  # an old fire
    m.skin("floor", 9, 9, floor, 0.95)
    m.skin("cap", 3, 1.95, cap_paint, 0.8)
    m.skin("stone", 1.2, 0.5, one((150, 143, 130), 0.10, 0.4), 0.5)
    m.skin("iron", 0.5, 0.5, one((92, 88, 82)), 0.3)
    m.skin("flag", 2.2, 1.3, lambda s: (s.fill((84, 96, 112), 0.10, 0.5), s.put(s.area(-1, 0.45, 9, 0.85), (178, 172, 154), 0.9), s.times(1 + 0.12 * s.noise(0.3, 2))), 0.5)
    O, I = 4.98, 4.38

    for l, n, solid_parts in (("0", 10, 3), ("1", 10, 1), ("2", 7, 1), ("3", 6, 0)):
        if solid_parts:
            angles, solid = [], []
            for k in range(n):
                a, w = k * 2 * PI / n, 2 * PI / n
                for p in range(solid_parts):
                    angles.append(a + w * 0.64 * p / solid_parts), solid.append(1)
                angles.append(a + w * 0.64), solid.append(0)
            angles.append(2 * PI)
        else:
            angles, solid = list(np.linspace(0, 2 * PI, n + 1)), [0] * n
        a = np.array(angles)
        ring = lambda r: [(r * np.sin(t), r * np.cos(t)) for t in a]
        crenels(m, ring(O), ring(I), solid, 6.4, WALK, sill if l != "3" else 7.5, top, "crown", "cap", l, True, 0.1)
        body = [(5.0, -1.5), (4.95, 0.2), (4.55, 2.4), (4.5, 5.7)]
        sides = {"0": 28, "1": 18, "2": 12, "3": 6}[l]
        around(m, body if l in "01" else body[::3] if l == "2" else [(5.0, -1.5), (4.8, 6.45)], sides, "outside", l, 2)
        t = np.linspace(0, 2 * PI, sides + 1)
        for k in range(sides if l != "3" else 0):  # the stones that carry the battlements
            q = [(r * np.sin(t[j]), y, r * np.cos(t[j])) for j, r, y in ((k, 4.5, 5.6), (k + 1, 4.5, 5.6), (k + 1, O, 6.42), (k, O, 6.42))]
            u0, step = k % (sides // 2) * 31.2 / sides, 31.2 / sides
            m.face(q, "crown", [(u0, 2.35), (u0 + step, 2.35), (u0 + step, 1.4), (u0, 1.4)], l)
        a = np.array([x for x in a[:-1]]) if l != "0" else np.arange(20) * PI / 10
        p = np.stack([np.sin(a) * 4.42, np.full(len(a), WALK), np.cos(a) * 4.42], 1)
        for k in range(1, len(a) - 1):
            m.face(p[[0, k, k + 1]], "floor", [(4.5 + x, 4.5 + z) for x, _, z in p[[0, k, k + 1]]], l)
    for k in range(20):
        with m.at(turn=(k + 0.5) * PI / 10):
            m.box(-0.17, 0.17, 5.75, 6.4, 4.4, 4.93, "stone", l="0", without="kb")
    m.bar((-2.9, WALK, -2.9), (-2.9, 11.2, -2.9), 0.13, "iron", "012", 3, 0.07)
    flag(m, -2.9, 11.0, -2.9, 1.9, 1.15, "flag", "01", 0.3), flag(m, -2.9, 11.0, -2.9, 1.9, 1.15, "flag", "2", 0.3, 1)
    return m


def gatehouse():
    """Two half round towers, 4 m wide each. Between x = -4 and 4 nothing hangs lower than y = 5.05."""
    m = Model("gatehouse", 1024, 43)
    m.deep = 0.5
    top, sill, r = 8.0, 7.2, 1.86
    zc, back = 0.95, -2.85

    def shell(s):
        granite(s, (GRANITE, WARM), 0.44, 0.85)
        for x in (3.6, 6.4):
            slit(s, x, 2.6 if x < 5 else 4.0)
        damp(s, 0.2, 5.5, 0.75)
        foot(s, s.h - 1.5, 1.2)
        s.put(np.clip((s.y - s.h + 2.0) * 2, 0, 1) * np.ones_like(s.up), (74, 72, 60), 0.5)
    # Around a tower: back part of the gate side, half circle, outer side.
    m.skin("shell", 3.9 + PI * r + 3.9, WALK + 1.5, shell, 0.9)

    def crown(s):
        granite(s, (GRANITE, WARM), 0.42, 0.8)
        corbels(s, 1.75, 0.55, 0.62)
        for x in np.arange(0.35, s.w, 1.35):
            slit(s, x, 0.3, 0.75, 0.13)
        damp(s, 0, 2.2, 0.5)
    m.skin("crown", 12, 2.7, crown, 0.95)

    def front(s):
        """Above the arch, x from -4 to 4, y from 8 down to 5."""
        granite(s, (GRANITE, WARM), 0.40, 0.8)
        dx = s.x - 4
        far = np.hypot(dx, s.y - (top - ARCH_Y))
        ring = np.clip((0.42 - np.abs(far - ARCH_R - 0.42)) * s.px, 0, 1)
        wedge = chance(np.floor(np.arctan2(dx, (top - ARCH_Y) - s.y) * ARCH_R / 0.42), 4)
        c = np.array(PALE) * (0.82 + 0.25 * wedge)[..., None]
        s.c += (c - s.c) * (ring * 0.9)[..., None]
        s.times(1 - 0.3 * np.clip(1 - np.abs(far - ARCH_R - 0.86) / 0.06, 0, 1))
        s.put(s.area(3.25, 0.35, 4.75, 1.75), PALE, 0.7)  # a stone for the arms of the town, long since worn off
        s.times(1 - 0.35 * (s.area(3.25, 0.35, 4.75, 1.75) - s.area(3.37, 0.47, 4.63, 1.63)))
        s.put(s.area(3.5, 0.6, 4.5, 1.5, 0.1, 0.1), (150, 138, 118), 0.6)
        damp(s, 0, 2.6, 0.6)
    m.skin("front", 8, 3.0, front, 1.0)
    m.skin("rear", 8, 3.0, front, 0.7)
    m.skin("vault", 9, 6, lambda s: (granite(s, (GRANITE, PALE), 0.45, 0.8), s.put(np.clip(s.rough(1.5, 4), 0, 1), (54, 50, 46), 0.7)), 0.45)
    m.skin("jamb", 4.8, 6.6, lambda s: (granite(s, (GRANITE, PALE), 0.5, 1.0), damp(s, 0, 4, 0.6), foot(s, 5.1, 1.0), s.put(s.area(-1, 3.4, 99, 4.5, 0.2, 0.05), (104, 100, 92), 0.4)), 0.6)

    def walk(s):
        flags(s, 0.75)
        edge = np.minimum(s.y, s.h - s.y)
        s.put(np.clip(1.1 - edge / (0.5 + 0.2 * s.noise(0.8)).clip(0.1), 0, 1), (84, 88, 60), 0.6)
        for x in (5.6, 10.4):
            s.hole(x, 2.6, 0.9, 0.9, (70, 56, 44), 0.05)
        s.put(s.area(5.2, 1.5, 10.8, 2.2, 0.1, 0.1), (160, 152, 136), 0.4)
        for x in np.arange(5.0, 11.2, 1.0):  # holes through which stones were dropped on guests
            s.hole(x, 4.35, 0.5, 0.35, (30, 28, 26), 0.2)
    m.skin("walk", 16, 6, walk, 0.95)
    m.skin("cap", 3, 2.1, cap_paint, 0.7)
    m.skin("stone", 1.2, 0.5, one((150, 143, 130), 0.10, 0.4), 0.6)
    m.skin("iron", 0.5, 2.0, lambda s: (s.fill((70, 60, 54), 0.12, 0.3), s.put(np.clip(s.rough(0.3, 3), 0, 1), (118, 74, 50), 0.6)), 0.6)
    m.skin("flag", 1.3, 2.2, lambda s: (s.fill((110, 58, 50), 0.10, 0.5), s.put(s.area(0.45, -1, 0.85, 9), (170, 156, 122), 0.9), s.times(1 + 0.12 * s.noise(0.3, 2)), s.streaks(0, 9, 0, 2, 0.3)), 0.7)

    wall_top = WALK
    for l, n in (("0", 14), ("1", 8), ("2", 5), ("3", 3)):
        t = np.linspace(-PI / 2, PI / 2, n + 1)
        for s in (-1, 1):
            c = s * 5.96
            bow = [(c + r * np.sin(a), zc + 0.12 + r * np.cos(a)) for a in t]
            line = [(c - r - 0.06, back)] + bow + [(c + r + 0.06, back)]
            far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(np.array(line), axis=0).T))])
            for k in range(len(line) - 1):
                (xa, za), (xb, zb) = line[k], line[k + 1]
                for y0, y1, g0, g1 in ((-1.5, 1.6, 0.10, 0.0), (1.6, wall_top, 0, 0)) if l in "01" and 0 < k < len(line) - 2 else ((-1.5, wall_top, 0, 0),):
                    out = lambda x, z, g: (x + (x - c) / r * g, z + max(0, z - zc) / r * g)
                    pa, pb, qa, qb = out(xa, za, g0), out(xb, zb, g0), out(xa, za, g1), out(xb, zb, g1)
                    m.face([(pa[0], y0, pa[1]), (pb[0], y0, pb[1]), (qb[0], y1, qb[1]), (qa[0], y1, qa[1])], "shell", [(far[k], wall_top - y0), (far[k + 1], wall_top - y0), (far[k + 1], wall_top - y1), (far[k], wall_top - y1)], l)
            span(m, (c + 1.92, back), (c - 1.92, back), -1.5, WALK, "shell", l)
            # The battlements stand out in front. Where the town wall joins (z < 1), the walk stays open.
            R, parts = 2.02, {"0": 9, "1": 7, "2": 5, "3": 3}[l]
            tt = np.linspace(-PI / 2, PI / 2, parts + 1)
            ring = lambda rad: [(c + rad * np.sin(a), 0.98 + rad * np.cos(a)) for a in tt]
            crenels(m, ring(R), ring(R - 0.5), ([1, 0] * parts)[:parts] if l != "3" else [0] * 3, WALK - 0.05, WALK, sill if l != "3" else 7.6, top, "crown", "cap", l, slope=0.1)
            for k in range(parts):
                (xa, za), (xb, zb), (xc, zc_), (xd, zd) = ring(r - 0.02)[k], ring(r - 0.02)[k + 1], ring(R)[k + 1], ring(R)[k]
                m.face([(xa, WALK - 0.75, za + 0.08), (xb, WALK - 0.75, zb + 0.08), (xc, WALK - 0.03, zc_), (xd, WALK - 0.03, zd)], "crown", [(k * 0.9, 2.65), (k * 0.9 + 0.9, 2.65), (k * 0.9 + 0.9, 1.65), (k * 0.9, 1.65)], l)
    # The arch. It is flat: at the sides it begins above the head of the tallest tank.
    for l, n in (("0", 12), ("1", 8), ("2", 4), ("3", 2)):
        x = np.linspace(-4, 4, n + 1)
        y = ARCH_Y + np.sqrt(ARCH_R ** 2 - x ** 2)
        for a in range(n):
            for z, s, panel in ((1.35, 1, "front"), (back, -1, "rear")):
                q = [(x[a], y[a], z), (x[a + 1], y[a + 1], z), (x[a + 1], WALK, z), (x[a], WALK, z)]
                uv = [(4 + s * px, top - py) for px, py, _ in q]
                m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], panel, uv if s > 0 else [uv[1], uv[0], uv[3], uv[2]], l)
            m.face([(x[a], y[a], back), (x[a + 1], y[a + 1], back), (x[a + 1], y[a + 1], 1.35), (x[a], y[a], 1.35)], "vault", [(4 + x[a], 0), (4 + x[a + 1], 0), (4 + x[a + 1], 4.2), (4 + x[a], 4.2)], l)
    # The walk: a straight strip, and the round floors of the towers.
    m.face([(-7.9, WALK, 1.0), (7.9, WALK, 1.0), (7.9, WALK, back), (-7.9, WALK, back)], "walk", [(0.1, 1.0 - back), (15.9, 1.0 - back), (15.9, 0), (0.1, 0)], "0123")
    for l, n in (("0", 8), ("1", 6), ("2", 4), ("3", 3)):
        for s in (-1, 1):
            t = np.linspace(-PI / 2, PI / 2, n + 1)
            p = [(s * 5.96 + 1.7 * np.sin(a), WALK, 1.0 + 1.7 * np.cos(a)) for a in t]
            for a in range(1, n):
                m.face([p[0], p[a], p[a + 1]], "walk", [(8 + q[0], min(5.9, q[2] - back)) for q in (p[0], p[a], p[a + 1])], l)
    # Between the towers the battlements stand a little in front of the wall; one can look down between the stones.
    xs = [-4.25, -3.6, -2.95, -2.0, -1.3, -0.45, 0.45, 1.3, 2.0, 2.95, 3.6, 4.25]
    solid = [1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1]
    for l in ("012", "3"):
        X, S = (xs, solid) if l != "3" else ([-4.25, 4.25], [0])
        crenels(m, [(a, 1.75) for a in X], [(a, 1.25) for a in X], S, WALK - 0.05, WALK, sill if l != "3" else 7.6, top, "crown", "cap", l, slope=0.1)
    m.face([(-4.2, WALK - 0.6, 1.35), (4.2, WALK - 0.6, 1.35), (4.2, WALK - 0.03, 1.75), (-4.2, WALK - 0.03, 1.75)], "crown", [(0.1, 2.6), (8.5, 2.6), (8.5, 1.65), (0.1, 1.65)], "2")
    for n in range(13):
        a = -4 + (n + 0.5) * 8 / 13
        m.box(a - 0.16, a + 0.16, WALK - 0.65, WALK - 0.05, 1.35, 1.72, "stone", l="01", without="kb")
    m.face([(-4.2, WALK - 0.05, 1.35), (-4.2, WALK - 0.05, 1.75), (4.2, WALK - 0.05, 1.75), (4.2, WALK - 0.05, 1.35)], "stone", m.all_of("stone"), "0")
    # Low kerb at the back.
    m.box(-7.9, 7.9, WALK, WALK + 0.3, back, back + 0.3, "cap", l="012", without="blr")
    # Portcullis: only its teeth look out of the arch.
    for l, n in (("0", 15), ("1", 11), ("2", 7)):
        for k in range(n):
            a = -3.7 + 7.4 * k / (n - 1)
            up = ARCH_Y + np.sqrt(ARCH_R ** 2 - a * a) + 0.1
            w = 0.09 if l != "2" else 0.13
            if up < 5.5:
                continue
            m.face([(a - w, 5.3, 0.5), (a + w, 5.3, 0.5), (a + w, up, 0.5), (a - w, up, 0.5)], "iron", m.all_of("iron"), l)
            m.face([(a, 5.06, 0.5), (a + w, 5.3, 0.5), (a - w, 5.3, 0.5)], "iron", [(0.25, 0.4), (0.5, 0), (0, 0)], l)
    m.box(-3.4, 3.4, 5.42, 5.56, 0.44, 0.56, "iron", l="01", without="lr")
    # Two banners at the towers, plain cloth.
    for s in (-1, 1):
        with m.at(s * 5.96, 0, zc + 0.12):
            m.bar((0, 5.75, r - 0.1), (0, 5.75, r + 0.12), 0.06, "iron", "0", 2)
            m.face([(-0.5, 3.3, r + 0.03), (0.5, 3.2, r + 0.03), (0.5, 5.6, r + 0.06), (-0.5, 5.6, r + 0.06)], "flag", m.all_of("flag"), "012")
    return m


ARCH_R = 9.0
ARCH_Y = 5.06 - (ARCH_R ** 2 - 16) ** 0.5  # the arch begins at y = 5.06 and rises to 6.0


# ---------------------------------------------------------------- houses of the bay

BEAM, LIME, FADED = (86, 74, 62), (184, 173, 150), (120, 128, 130)


def slope(m, points, panel, u0, along=0, l="0123", ridge=None, turn=1):
    """A piece of roof. The panel is laid from the ridge down; u0 is added to the coordinate that runs along the ridge."""
    p = np.array(points, float)
    n = np.cross(p[1] - p[0], p[2] - p[0])
    n /= np.linalg.norm(n)
    k = 1 / np.sqrt(max(1e-6, 1 - n[1] ** 2))  # metres of slope for a metre of height
    top = p[:, 1].max() if ridge is None else ridge
    m.face(p, panel, [(u0 + turn * q[along], (top - q[1]) * k) for q in p], l)


def dormer(m, x, y, z, w, h, rise, ridge, k, front, side, roof, l, out=0.22):
    """A window in a roof that falls towards +z from y = ridge at z = 0, k metres for each metre. y: the foot of its front."""
    at = lambda height: (ridge - height) / k
    top, a = y + h, w / 2
    m.face([(x - a, y, z), (x + a, y, z), (x + a, top, z), (x - a, top, z)], front, [(0, m.panels[front][1]), (w, m.panels[front][1]), (w, m.panels[front][1] - h), (0, m.panels[front][1] - h)], l)
    m.face([(x - a, top, z), (x + a, top, z), (x, top + rise, z)], front, [(0, m.panels[front][1] - h), (w, m.panels[front][1] - h), (w / 2, max(0, m.panels[front][1] - h - rise))], l)
    low = ridge - z * k
    for s in (-1, 1):
        q = [(x + s * a, low, z), (x + s * a, top, at(top)), (x + s * a, top, z)]
        m.face(q if s > 0 else [q[0], q[2], q[1]], side, [(0, 1), (1, 0), (0, 0)] if s > 0 else [(0, 1), (0, 0), (1, 0)], l)
        e, drop = a + 0.18, 0.18 * rise / a
        q = [(x + s * e, top - drop, z + out), (x + s * e, top - drop, at(top - drop)), (x, top + rise, at(top + rise)), (x, top + rise, z + out)]
        w_, h_ = m.panels[roof][:2]
        long = min(w_, z + out - at(top + rise))
        uv = [(0, h_), (min(long, z + out - at(top - drop)), h_), (long, 0), (0, 0)]
        m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], roof, uv if s > 0 else [uv[1], uv[0], uv[3], uv[2]], l)


def chimney(m, x, y0, y1, z, w, d, l="012", pots=2):
    m.box(x - w / 2, x + w / 2, y0, y1, z - d / 2, z + d / 2, "stack", l=l, without="bt")
    m.box(x - w / 2 - 0.09, x + w / 2 + 0.09, y1, y1 + 0.18, z - d / 2 - 0.09, z + d / 2 + 0.09, "coping", l=l.replace("2", "").replace("3", ""), without="")
    if "2" in l:
        m.box(x - w / 2, x + w / 2, y1 - 0.01, y1, z - d / 2, z + d / 2, "coping", l=l.replace("0", "").replace("1", ""), without="bfrkl")
    for n in range(pots):
        a = (n - (pots - 1) / 2) * 0.55
        px, pz = (x + a, z) if w > d else (x, z + a)
        with m.at(px, y1 + 0.18, pz):
            m.box(-0.13, 0.13, 0, 0.5 - 0.12 * n, -0.13, 0.13, "pot", l="01", without="b", taper=0.03)


def ridge_roll(m, a, b, y, l="01", wide=0.17, high=0.09):
    """Lead over the ridge, from a to b, each (x, z)."""
    a, b = np.array(a, float), np.array(b, float)
    far = np.hypot(*(b - a))
    side = np.array([b[1] - a[1], a[0] - b[0]]) / far * wide
    for s in (-1, 1):
        q = [(a[0] + s * side[0], y - 0.16, a[1] + s * side[1]), (b[0] + s * side[0], y - 0.16, b[1] + s * side[1]), (b[0], y + high, b[1]), (a[0], y + high, a[1])]
        m.face(q if s < 0 else [q[1], q[0], q[3], q[2]], "lead", m.all_of("lead"), l)


def house_skins(m, stack=(1.2, 3.0)):
    m.skin("stack", *stack, lambda s: (granite(s, (GRANITE, WARM), 0.3, 0.5), s.put(np.clip(1.1 - s.y / 0.9 + 0.3 * s.noise(0.4), 0, 1), (48, 45, 43), 0.75), damp(s, 0, 2, 0.5)), 0.7)
    m.skin("coping", 1.4, 1.0, lambda s: (one((126, 122, 112), 0.10, 0.4)(s), s.put(np.clip(s.rough(0.4, 4) - 0.2, 0, 1), LICHEN, 0.6), s.put(s.area(0.3, 0.3, 1.1, 0.7, 0.2), (46, 44, 42), 0.8)), 0.6)
    m.skin("pot", 0.8, 0.5, lambda s: (one((134, 98, 80), 0.1, 0.3)(s), s.put(np.clip(1 - s.y / 0.2, 0, 1) * np.ones_like(s.up), (52, 42, 38), 0.8)), 0.4)
    m.skin("cheek", 1.6, 1.0, lambda s: slates(s, ridge=False, new=0), 0.7)
    m.skin("dormer_roof", 2.4, 1.3, lambda s: slates(s, north=0.25, new=1), 0.9)
    m.skin("lead", 2, 0.3, one((112, 116, 118), 0.08, 0.5, 0.6, 0.2), 0.4)
    m.skin("ledge", 5.6, 0.45, lambda s: (one((144, 138, 126), 0.12, 0.4)(s), s.times(1 - 0.2 * (np.abs(s.x / 0.8 % 1 - 0.5) > 0.46)), s.put(np.clip(s.rough(0.5, 4) - 0.2, 0, 1), LICHEN, 0.6)), 0.6)
    m.skin("beam", 7.6, 0.35, lambda s: (boards(BEAM, 0.3)(s), s.times(1 - 0.45 * (np.abs(s.x / 0.55 % 1 - 0.5) > 0.27))), 0.5)
    m.skin("step", 1.6, 0.6, one((146, 140, 126), 0.1, 0.4), 0.5)
    m.skin("shutter", 0.55, 1.4, lambda s: (s.fill(FADED, 0.08, 0.4), s.times(1 - 0.22 * (np.abs(s.x / 0.18 % 1 - 0.5) > 0.42)), s.put(np.maximum(s.area(-1, 0.2, 9, 0.32), s.area(-1, 1.05, 9, 1.17)), tuple(0.72 * c for c in FADED)), s.put(np.clip(s.rough(0.4, 4) - 0.1, 0, 1), (150, 148, 138), 0.5), s.streaks(0, 9, 0, 1.4, 0.35)), 0.6)


def timber(s, beams, posts, braces, shade=1.0):
    """A frame of oak filled with clay and lime. beams: heights in the panel, posts: (x, from, to), braces: (x0, y0, x1, y1)."""
    s.fill(LIME, 0.06, 1.2)
    s.put(np.clip(s.rough(1.2, 5) * 0.8, 0, 1), (160, 144, 116), 0.6)
    s.put(np.clip(s.rough(0.8, 4) - 0.45, 0, 1), (120, 104, 84), 0.7)
    oak = np.zeros_like(s.up)
    for y in beams:
        oak = np.maximum(oak, s.area(-1, y - 0.12, 99, y + 0.12, 0, 0.012))
    for x, a, b in posts:
        oak = np.maximum(oak, s.area(x - 0.10, a, x + 0.10, b, 0, 0.012))
    for x0, y0, x1, y1 in braces:
        d = np.array([x1 - x0, y1 - y0], float)
        long = np.linalg.norm(d)
        t = ((s.x - x0) * d[0] + (s.y - y0) * d[1]) / long
        far = np.abs((s.x - x0) * d[1] - (s.y - y0) * d[0]) / long
        oak = np.maximum(oak, np.clip((0.095 - far) * s.px + 0.5, 0, 1) * (t > 0) * (t < long))
    grain_ = np.array(BEAM) * (1 + 0.14 * s.noise(0.12, 0.9) + 0.10 * s.rough(0.6, 3))[..., None]
    s.times(1 - 0.22 * np.clip(np.roll(oak, max(1, int(0.07 * s.px)), 0) - oak, 0, 1))
    s.c += (grain_ - s.c) * oak[..., None]
    s.up += 0.05 * oak
    s.streaks(0, 99, 0, 2.5, 0.45, (92, 84, 70))


def norman_a():
    m = Model("norman-a", 512, 51)
    m.deep = 0.48
    ridge, eave, half = 12.0, 6.3, 4.0
    k = (ridge - eave) / half
    W, B, F0, F1, below = 3.7, -3.7, 3.45, 3.8, 1.5
    wall = ridge - W * k  # where the side walls meet the roof
    cut = 9.7  # the front gable is cut off at this height
    xc = (ridge - cut) / k
    zr = 2.5
    house_skins(m)

    def front(s):
        """y from the point of the gable down to the street; x from -3.7 to 3.7."""
        top = ridge
        y = lambda h: top - h
        timber(s, [y(5.75), y(3.12), y(8.2), y(9.65)], [(x, 0, y(3.1)) for x in (0.12, 1.0, 2.45, 3.7, 4.95, 6.4, 7.28)],
               [(0.15, y(3.2), 1.0, y(5.7)), (7.25, y(3.2), 6.4, y(5.7)), (0.6, y(5.8), 2.3, y(8.1)), (6.8, y(5.8), 5.1, y(8.1))])
        for x in (1.72, 5.68):
            s.window(x, y(5.2), 1.15, 1.25, "glass", (190, 184, 166), BEAM)
        s.window(3.7, y(5.2), 1.7, 1.25, "glass", (190, 184, 166), BEAM)
        for x in (3.1, 4.3):
            s.window(x, y(7.7), 0.85, 1.15, "glass", (190, 184, 166), BEAM)
        damp(s, y(3.2), 0.3, 0.3)
    m.skin("front", 7.4, ridge - 2.9, front, 1.0)

    def shop(s):
        granite(s, (GRANITE, PALE), 0.38, 0.7)
        s.window(1.5, 0.75, 1.9, 1.5, "glass", FADED, PALE)
        s.window(5.9, 0.75, 1.6, 1.5, "half", FADED, PALE)
        s.window(3.75, 0.55, 1.1, 2.35, "door", (92, 104, 98), PALE)
        s.put(s.area(0.3, 0.1, 5.0, 0.48), (84, 92, 92), 0.85)  # the board of the shop, its letters long since gone
        foot(s, 2.9, 0.6)
    m.skin("shop", 7.4, 4.4, shop, 0.9)

    def side(s):
        y = lambda h: wall - h
        s.fill(LIME)
        up = y(3.0)
        timber(s, [0.1, up], [(x, 0, up) for x in (0.12, 1.35, 2.5, 3.75, 5.0, 6.1, 7.38)], [(0.2, up, 1.3, 0.2), (7.3, up, 6.1, 0.2)])
        above, bump = s.c.copy(), s.up.copy()
        granite(s, (GRANITE, WARM), 0.38, 0.7)
        low = (s.y > up)[..., None]
        s.c[:] = np.where(low, s.c, above)
        s.up[:] = np.where(low[..., 0], s.up, bump)
        for x in (1.9, 5.5):
            s.window(x, y(5.6), 0.95, 1.3, "glass", (190, 184, 166), BEAM)
        s.window(4.4, y(2.3), 0.8, 0.9, "glass", FADED, PALE)
        damp(s, 0, 2.5, 0.4)
        foot(s, wall, 0.8)
    m.skin("side", 7.5, wall + below, side, 0.8)
    m.skin("back", 7.4, ridge + below, lambda s: (granite(s, (GRANITE, WARM), 0.4, 0.75), [s.window(x, ridge - h, 0.9, 1.2, "glass", FADED, PALE) for x, h in ((2.0, 5.4), (5.4, 5.4), (5.2, 2.4), (4.4, 8.2))], damp(s, 1, 6, 0.6), foot(s, ridge, 1.0)), 0.62)
    long = np.hypot(half, ridge - eave)
    m.skin("roof_e", 8, long + 0.02, lambda s: slates(s, [(7.0, 0.9)], 0.12, 3, 3), 1.15)
    m.skin("roof_w", 8, long + 0.02, lambda s: slates(s, [(1.0, 0.8)], 0.42, 5, 2), 1.0)
    m.skin("hip", 4, 3.0, lambda s: slates(s, (), 0.15, 8, 1, False), 1.0)
    m.skin("herbs", 1.2, 0.4, one((86, 96, 60), 0.2, 0.12), 0.5)
    m.skin("awning", 2.4, 0.8, lambda s: (s.fill((124, 78, 66), 0.08, 0.4), s.put(np.clip(s.rough(0.5, 3), 0, 1), (150, 128, 104), 0.5)), 0.6)
    m.skin("dormer", 1.5, 2.2, lambda s: (timber(s, [2.05, 0.75], [(0.1, 0.7, 9), (1.4, 0.7, 9), (0.75, 0, 0.8)], []), s.window(0.75, 0.92, 0.95, 1.05, "glass", (190, 184, 166), BEAM)), 1.0)

    room(m, -W, W, B, F0, -below, 2.92, ["shop", "side", "back", "side"], "012", without="rkl")
    m.face([(-W, 2.9, F1), (W, 2.9, F1), (W, wall, F1), (-W, wall, F1)], "front", [(0, ridge - 2.9), (7.4, ridge - 2.9), (7.4, ridge - wall), (0, ridge - wall)])
    m.face([(-W, wall, F1), (W, wall, F1), (xc, cut, F1), (-xc, cut, F1)], "front", [(0, ridge - wall), (7.4, ridge - wall), (3.7 + xc, ridge - cut), (3.7 - xc, ridge - cut)])
    m.wall(-W, W, -below, 2.9, F1, "shop", l="3")
    for s in (-1, 1):
        for z1, y0, y1, v in ((F0, -below, 2.92, wall - 2.92), (F1, 2.92, wall, 0)):
            a, b = ((s * W, z1), (s * W, B)) if s > 0 else ((s * W, B), (s * W, z1))
            u = 7.5 - (z1 - B) if s > 0 else 0
            span(m, a, b, y0, y1, "side", "0123", u, v)
    m.face([(W, -below, B), (-W, -below, B), (-W, wall, B), (W, wall, B)], "back", [(0, ridge + below), (7.4, ridge + below), (7.4, ridge - wall), (0, ridge - wall)])
    m.face([(W, wall, B), (-W, wall, B), (0, ridge, B)], "back", [(0, ridge - wall), (7.4, ridge - wall), (3.7, 0)])
    m.box(-W - 0.04, W + 0.04, 2.68, 3.0, F0, F1 + 0.06, "beam", l="01", without="kt")
    for s, panel in ((1, "roof_e"), (-1, "roof_w")):
        p = [(s * half, eave, 4.0), (s * half, eave, -4.0), (0, ridge, -4.0), (0, ridge, zr)]
        q = [p[0], p[3], (s * xc, cut, 4.0)]
        for part in (p, q):
            slope(m, part if s > 0 else part[::-1], panel, 4, 2, ridge=ridge, turn=-s)
    hip = [(-xc, cut, 4.0), (xc, cut, 4.0), (0, ridge, zr)]
    slope(m, hip, "hip", 2, 0)
    for s in (-1, 1):  # the edge of the roof seen from the street
        q = [(s * half, eave - 0.2, 3.98), (s * half, eave, 4.0), (s * xc, cut, 4.0), (s * xc, cut - 0.25, 3.98)]
        m.face(q if s > 0 else q[::-1], "beam", [(0, 0.3), (0, 0), (4, 0), (4, 0.3)][::s], "01")
    m.face([(-xc, cut - 0.25, 3.98), (xc, cut - 0.25, 3.98), (xc, cut, 4.0), (-xc, cut, 4.0)], "beam", [(0, 0.3), (3.4, 0.3), (3.4, 0), (0, 0)], "01")
    for s, x in ((1, 0.2), (-1, 0.6)):
        with m.at(turn=s * PI / 2):
            dormer(m, x, 6.9, 3.35, 1.5, 1.45, 0.75, ridge, k, "dormer", "cheek", "dormer_roof", "012")
            if s > 0:
                dormer(m, x - 0.1, 9.2, 1.65, 0.8, 0.6, 0.4, ridge, k, "dormer", "cheek", "dormer_roof", "0")
    chimney(m, 0.0, 9.6, 13.3, -3.05, 1.3, 0.8, "0123")
    ridge_roll(m, (0, -4.0), (0, zr), ridge)
    m.bar((W + 0.08, 0.1, F1 - 0.35), (W + 0.08, wall - 0.1, F1 - 0.35), 0.12, "lead", "01", 3)
    for x in (-1.98, 0.0, 1.98):  # boxes with herbs below the windows
        w = 0.62 if x else 0.9
        m.box(x - w, x + w, 3.62, 3.86, F1, F1 + 0.2, "beam", "herbs", l="01", without="kb")
    for x in (-3.5, -1.2, 1.2, 3.5):  # the beams that carry the upper floors
        m.box(x - 0.1, x + 0.1, 2.35, 2.7, F0, F1 + 0.04, "beam", l="01", without="kt")
    m.face([(-3.45, 2.2, F0 + 0.55), (-1.0, 2.15, F0 + 0.55), (-1.0, 2.62, F0 + 0.02), (-3.45, 2.62, F0 + 0.02)], "awning", m.all_of("awning"), "012")
    for s in (-1, 1):  # the back edge of the roof
        q = [(s * half, eave - 0.2, -3.99), (0, ridge - 0.25, -3.99), (0, ridge, -4.0), (s * half, eave, -4.0)]
        m.face(q if s < 0 else q[::-1], "beam", [(0, 0.3), (6, 0.3), (6, 0), (0, 0)][::-s], "01")
    m.box(-0.8, 0.8, -0.4, 0.15, F0, F0 + 0.45, "step", l="01", without="bk")
    return m


def norman_b():
    m = Model("norman-b", 512, 52)
    m.deep = 0.48
    ridge, eave, half = 10.0, 5.25, 4.0
    k = (ridge - eave) / half
    X, Z, below = 5.75, 3.65, 1.5
    wall = ridge - Z * k
    house_skins(m)
    # x, height of the upper edge, width, height, kind
    front = [(-4.2, 5.05, 1.05, 1.4), (-1.4, 5.05, 1.05, 1.4), (1.4, 5.05, 1.05, 1.4), (4.2, 5.05, 1.05, 1.4), (-4.2, 2.35, 1.05, 1.4), (1.9, 2.35, 1.05, 1.4), (4.4, 2.35, 1.05, 1.4)]
    back = [(-3.6, 5.0, 0.95, 1.2), (0.4, 5.0, 0.95, 1.2), (3.9, 5.0, 0.95, 1.2), (-3.6, 2.2, 0.8, 0.8), (2.2, 2.2, 0.95, 1.1)]

    def stone(openings, door=None):
        def paint(s):
            granite(s, (GRANITE, WARM), 0.38, 0.72)
            for x, y, w, h in openings:
                s.window(x + X, wall - y, w, h, "glass", (186, 184, 172), PALE)
            if door is not None:
                s.window(door + X, wall - 2.35, 1.1, 2.35, "door", (98, 106, 106), PALE)
            for y in (2.75, wall - 0.12):
                s.put(s.area(-1, wall - y - 0.1, 99, wall - y + 0.1), PALE, 0.45)
            damp(s, 0.1, 3.0, 0.55)
            foot(s, wall, 1.0)
        return paint
    m.skin("front", 2 * X, wall + below, stone(front, -1.2), 1.0)
    m.skin("back", 2 * X, wall + below, stone(back, -1.0), 0.62)

    def gable(s):
        granite(s, (GRANITE, WARM), 0.40, 0.75)
        s.window(2.2, ridge - 4.9, 0.8, 1.1, "glass", (186, 184, 172), PALE)
        s.put(np.clip(1 - np.abs(s.x - Z - 0.35) / 0.9, 0, 1) * (s.y < 6), (92, 86, 78), 0.35)
        damp(s, 0.6, 6, 0.55)
        foot(s, ridge + 0.3, 1.0)
        s.put(np.clip(s.rough(1.6, 5) - 0.2 + 0.5 * (s.x < 2.6) * (s.y > 6.5), 0, 1), (66, 74, 48), 0.75)  # a climber
    m.skin("gable", 8.0, ridge + 0.3 + below, gable, 0.75)
    long = np.hypot(half, ridge - eave)
    m.skin("roof_s", 11.2, long + 0.02, lambda s: slates(s, [(0.5, 0.9), (10.7, 0.9)], 0.10, 2, 4), 1.12)
    m.skin("roof_n", 11.2, long + 0.02, lambda s: slates(s, [(0.5, 0.9), (10.7, 0.9)], 0.50, 4, 3), 1.0)
    m.skin("dormer", 1.4, 2.2, lambda s: (granite(s, (PALE, GRANITE), 0.36, 0.7), s.window(0.7, 0.85, 0.9, 1.15, "glass", (186, 184, 172))), 0.95)

    m.wall(-X, X, -below, wall, Z, "front", l="0123")
    span(m, (X, -Z), (-X, -Z), -below, wall, "back")
    for s in (-1, 1):  # the gables stand a little higher than the roof
        x, g = s * X, 0.3
        a = Z + 0.2
        ya = ridge - a * k
        q = [(x, -below, s * Z), (x, -below, -s * Z), (x, ya, -s * Z), (x, ya, s * Z)]
        m.face(q, "gable", [(4 - Z, ridge + g + below), (4 + Z, ridge + g + below), (4 + Z, ridge + g - ya), (4 - Z, ridge + g - ya)])
        q = [(x, ya + g, s * a), (x, ya, s * Z), (x, ya, -s * Z), (x, ya + g, -s * a)]
        m.face(q, "gable", [(4 - a, ridge - ya), (4 - Z, ridge + g - ya), (4 + Z, ridge + g - ya), (4 + a, ridge - ya)], "01")
        m.face([(x, ya + g, s * a), (x, ya + g, -s * a), (x, ridge + g, 0)], "gable", [(4 - a, ridge - ya), (4 + a, ridge - ya), (4, 0)])
        for t in (-1, 1):
            i = x - s * 0.36
            q = [(x, ya + g, t * a), (i, ya + g, t * a), (i, ridge + g, 0), (x, ridge + g, 0)]
            m.face(q if s * t < 0 else [q[1], q[0], q[3], q[2]], "ledge", m.all_of("ledge"), "012")
            q = [(i, ya, t * a), (i, ya + g, t * a), (i, ridge + g, 0), (i, ridge, 0)]
            m.face(q if s * t < 0 else q[::-1], "ledge", m.all_of("ledge"), "01")
        chimney(m, s * (X - 0.45), ridge - 1.2, ridge + 1.35, 0, 0.8, 1.35, "0123")
    m.face([(-5.6, eave, half), (5.6, eave, half), (5.6, ridge, 0), (-5.6, ridge, 0)], "roof_s", [(0, long), (11.2, long), (11.2, 0), (0, 0)])
    m.face([(5.6, eave, -half), (-5.6, eave, -half), (-5.6, ridge, 0), (5.6, ridge, 0)], "roof_n", [(0, long), (11.2, long), (11.2, 0), (0, 0)])
    m.box(-5.4, 5.4, eave - 0.14, eave - 0.02, half - 0.10, half + 0.02, "lead", l="01", without="kblr")  # gutters
    ridge_roll(m, (-5.35, 0), (5.35, 0), ridge)
    for x in (-5.35, 5.35):
        m.bar((x, 0.1, Z + 0.09), (x, eave - 0.1, Z + 0.16), 0.12, "lead", "01", 3)  # rain pipes
    for x in (-3.4, 0.0, 3.4):
        dormer(m, x, 6.05, 3.2, 1.4, 1.35, 0.7, ridge, k, "dormer", "cheek", "dormer_roof", "012")
    with m.at(turn=PI):
        for x in (-2.4, 2.6):
            dormer(m, x, 6.6, 2.65, 1.0, 0.8, 0.5, ridge, k, "dormer", "cheek", "dormer_roof", "01")
    for n, (x, y, w, h) in enumerate(front):  # shutters; one has been lost
        for s in (-1, 1):
            if (n, s) == (6, 1):
                continue
            a, b = sorted((x + s * (w / 2 + 0.05), x + s * (w / 2 + 0.55)))
            m.face([(a, y - h, Z + 0.07), (b, y - h, Z + 0.07), (b, y, Z + 0.07), (a, y, Z + 0.07)], "shutter", m.all_of("shutter"), "01")
    m.box(-2.0, -0.4, -0.5, 0.16, Z, Z + 0.35, "step", l="01", without="bk")
    m.box(-2.0, -0.4, 2.5, 2.62, Z, Z + 0.6, "lead", l="01", without="kb")
    m.box(-5.0, -3.4, 0.45, 0.8, Z, Z + 0.35, "step", l="0", without="k")
    return m


def thatched(s, new=(0.62, 0.5), north=0.2):
    """Old reed: grey, combed by the rain, green in the shade; along the ridge grow irises that hold the clay together."""
    s.fill((124, 116, 100), 0.05, 1.5)
    s.times(1 + 0.08 * s.noise(0.08, 0.7) + 0.10 * s.noise(0.3, 2.2) + 0.05 * s.grain())
    s.up += 0.02 * s.noise(0.08, 0.9)
    for n in range(1, 9):  # the layers
        y = n * 0.95 + 0.16 * s.noise(1.3, 50) + 0.06 * s.noise(0.3, 50)
        s.times(1 - 0.11 * np.clip(1 - np.abs(s.y - y) / 0.09, 0, 1) + 0.05 * np.clip(1 - np.abs(s.y - y - 0.2) / 0.15, 0, 1))
    s.put(s.area(new[0] * s.w - 1.3, new[1] * s.h - 0.9, new[0] * s.w + 1.3, new[1] * s.h + 1.0, 0.1, 0.12), (146, 132, 104), 0.55)
    s.put(np.clip(s.rough(1.7, 5) - 0.45 + north, 0, 1), MOSS, 0.8)
    s.put(np.clip(s.noise(0.7, 4) * 0.8 - 0.1, 0, 1), (92, 82, 66), 0.5)
    s.put(s.area(-1, -1, 99, 0.5, 0.05, 0.08), (124, 104, 78), 0.8)
    s.put(s.area(-1, -1, 99, 0.42, 0.1, 0.12) * np.clip(0.55 + 0.9 * s.noise(0.25), 0, 1), (86, 96, 60), 0.8)
    s.put(np.clip((s.y - s.h + 0.45) * 3, 0, 1) * np.ones_like(s.up), (82, 72, 56), 0.65)
    s.r[:] = 0.97


def farmhouse():
    m = Model("farmhouse", 512, 53)
    m.deep = 0.48
    below = 1.5
    house_skins(m)
    X0, X1, X2, Z = -7.55, 3.1, 7.8, 3.3
    front = [(-6.2, 2.3, 0.95, 1.2, "glass"), (-3.9, 2.3, 0.95, 1.2, "glass"), (1.4, 2.3, 0.95, 1.2, "glass"), (-1.2, 2.25, 1.15, 2.25, "door")]
    back = [(-5.0, 2.2, 0.8, 0.8, "glass"), (-1.0, 2.2, 0.8, 0.8, "glass"), (1.6, 2.2, 1.0, 2.2, "door")]

    def stone(openings, x0, top):
        def paint(s):
            granite(s, (GRANITE, WARM), 0.36, 0.7)
            for x, y, w, h, kind in openings:
                s.window(x - x0, top - y, w, h, kind, (112, 120, 120) if w < 2 else (104, 90, 74), PALE)
            damp(s, 0.1, 2.0, 0.5)
            foot(s, top, 0.9)
        return paint
    m.skin("front", X1 - X0, 3.1 + below, stone(front, X0, 3.1), 1.0)
    m.skin("back", X1 - X0, 3.1 + below, stone(back, X0, 3.1), 0.6)
    m.skin("barn", X2 - X1, 3.0 + below, stone([((X1 + X2) / 2 + 0.2, 2.75, 2.8, 2.75, "door")], X1, 3.0), 0.9)
    m.skin("end", 2 * Z, 6.4 + below, stone([(0.4, 2.3, 0.9, 1.0, "glass"), (0, 4.9, 0.8, 0.9, "shut")], -Z, 6.4), 0.7)
    m.skin("thatch_s", 11.6, 6.9, lambda s: thatched(s, (0.30, 0.55), 0.12), 1.05)
    m.skin("thatch_n", 11.6, 6.9, lambda s: thatched(s, (0.7, 0.4), 0.42), 0.9)
    m.skin("door_up", 1.1, 0.85, lambda s: (s.fill((112, 98, 78), 0.1, 0.4), s.window(0.55, 0.1, 0.8, 0.7, "glass", (180, 178, 168))), 0.8)
    m.skin("tuft", 1.4, 1.7, lambda s: (thatched(s, (9, 9), 0.2)), 0.8)
    m.skin("edge", 4, 0.4, one((104, 90, 68), 0.18, 0.15), 0.6)
    long = np.hypot(3.8, 3.75)
    m.skin("slate_s", 4.8, long + 0.02, lambda s: slates(s, (), 0.15, 3, 2), 1.0)
    m.skin("slate_n", 4.8, long + 0.02, lambda s: slates(s, (), 0.5, 5, 2), 0.8)
    m.skin("wood", 0.6, 1.2, boards((104, 92, 76)), 0.4)
    m.skin("hay", 2, 1.2, one((168, 148, 100), 0.16, 0.12), 0.5)

    m.wall(X0, X1, -below, 3.1, Z, "front")
    span(m, (X1, -Z), (X0, -Z), -below, 3.1, "back")
    m.wall(X1, X2, -below, 3.0, Z - 0.25, "barn")
    span(m, (X2, -Z + 0.25), (X1, -Z + 0.25), -below, 3.0, "barn")
    for x, s, top, z in ((X0, -1, 5.0, Z), (X2, 1, 6.55, Z - 0.25)):
        q = [(x, -below, s * z), (x, -below, -s * z), (x, 2.9, -s * z), (x, 2.9, s * z)]
        m.face(q, "end", [(0, 6.4 + below), (2 * z, 6.4 + below), (2 * z, 3.5), (0, 3.5)])
        a = 1.9 if s < 0 else 0.0
        q = [(x, 2.9, s * z), (x, 2.9, -s * z), (x, top, -s * a), (x, top, s * a)]
        m.face(q if a else q[:3], "end", [(0, 3.5), (2 * z, 3.5), (z + a, 6.4 - min(top, 6.4)), (z - a, 6.4 - min(top, 6.4))][:4 if a else 3])
    # Thatch: thick and round, with half a hip at the end.
    for l, xs, profile in (("0", [-8, -7.4, -6.6, -5.7, -3.4, -1.1, 1.2, 3.35], 7), ("1", [-8, -7.0, -5.7, -1.2, 3.35], 5), ("2", [-8, -5.7, 3.35], 3), ("3", [-8, -5.7, 3.35], 2)):
        t = np.linspace(0, 1, profile)
        z = 4.0 * t
        y = 8.0 - 5.25 * t ** 0.90 * (1 - 0.05 * np.sin(PI * t)) - 0.12 * (t == 1)
        for s, panel in ((1, "thatch_s"), (-1, "thatch_n")):
            x = np.array(xs)
            sag = 0.10 * np.sin(x * 1.1) if l in "01" else 0 * x
            p = np.stack([np.stack([x, np.minimum(yy, 8.0 - np.maximum(0, -5.7 - x) * 1.28) + sag * (1 - tt), np.full(len(x), s * zz)], 1) for yy, zz, tt in zip(y, z, t)], 1)
            v = np.concatenate([[0], np.cumsum(np.hypot(np.diff(y), np.diff(z)))])
            v = v / v[-1] * 6.85
            show = np.stack(np.broadcast_arrays((x[:, None] + 8.05) if s > 0 else 11.5 - (x[:, None] + 8.05), v[None]), 2)
            m.grid(p if s > 0 else p[::-1], panel, l, show=show if s > 0 else show[::-1])
            if l in "01":  # the cut edge at the eaves and at the end
                e = p[:, -1]
                for a, b in zip(e[:-1], e[1:]):
                    q = [a - [0, 0.30, s * 0.22], b - [0, 0.30, s * 0.22], b, a]
                    m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], "edge", m.all_of("edge"), l)
                for a, b in zip(p[0][:-1], p[0][1:]):
                    q = [a, a - [-0.15, 0.36, 0], b - [-0.15, 0.36, 0], b]
                    m.face(q if s > 0 else q[::-1], "edge", [(0, 0), (0, 0.4), (1, 0.4), (1, 0)][::s], l)
    m.face([(X1 + 0.2, 2.9, Z), (X1 + 0.2, 2.9, -Z), (X1 + 0.2, 7.8, 0)], "end", [(0, 3.6), (6.6, 3.6), (3.3, 0)], "012")
    # The barn under slate.
    y0, y1, e = 2.85, 6.6, 3.8
    m.face([(3.2, y0, e), (8.0, y0, e), (8.0, y1, 0), (3.2, y1, 0)], "slate_s", [(0, long), (4.8, long), (4.8, 0), (0, 0)])
    m.face([(8.0, y0, -e), (3.2, y0, -e), (3.2, y1, 0), (8.0, y1, 0)], "slate_n", [(0, long), (4.8, long), (4.8, 0), (0, 0)])
    for s in (-1, 1):
        q = [(8.0, y0 - 0.18, s * e), (8.0, y0, s * e), (8.0, y1, 0), (8.0, y1 - 0.25, 0)]
        m.face(q if s < 0 else q[::-1], "beam", [(0, 0.3), (0, 0), (5, 0), (5, 0.3)][::-s], "01")
    chimney(m, -5.3, 6.6, 9.1, 0, 0.85, 1.2, "012")
    chimney(m, 2.6, 6.8, 9.0, 0, 0.8, 1.1, "012", 1)
    for x in (-3.0, 0.4):  # eyebrow windows in the thatch
        with m.at(x, 0, 0):
            z, y = 3.25, 4.15
            m.face([(-0.55, y, z), (0.55, y, z), (0.55, y + 0.85, z), (-0.55, y + 0.85, z)], "door_up", m.all_of("door_up"), "012")
            back_ = 2.0
            m.face([(-1.2, y + 0.35, z + 0.22), (0, y + 1.1, z + 0.32), (0, y + 1.5, back_ - 0.1), (-1.5, y + 0.9, back_ + 0.35)], "tuft", m.all_of("tuft"), "012")
            m.face([(0, y + 1.1, z + 0.32), (1.2, y + 0.35, z + 0.22), (1.5, y + 0.9, back_ + 0.35), (0, y + 1.5, back_ - 0.1)], "tuft", m.all_of("tuft"), "012")
            for s in (-1, 1):
                q = [(s * 0.55, y, z), (s * 0.55, y + 0.85, 2.6), (s * 0.55, y + 0.85, z)]
                m.face(q if s > 0 else q[::-1], "edge", [(0, 0.4), (1, 0), (0, 0)][::s], "01")
    for n, (x, y, w, h, kind) in enumerate(front):
        if kind == "glass":
            for s in (-1, 1):
                a, b = sorted((x + s * (w / 2 + 0.05), x + s * (w / 2 + 0.52)))
                m.face([(a, y - h, Z + 0.07), (b, y - h, Z + 0.07), (b, y, Z + 0.07), (a, y, Z + 0.07)], "shutter", m.all_of("shutter"), "01")
    m.box(-2.0, -0.4, -0.5, 0.12, Z, Z + 0.4, "step", l="01", without="bk")
    lump(m, 6.9, 0, 3.5, 1.5, 0.8, 0.8, "hay", "01", 4)
    m.box(-7.4, -5.4, 0, 0.9, -4.0, -3.35, "wood", l="01", without="bf")  # firewood behind the house
    return m


def windmill():
    m = Model("windmill", 512, 54)
    m.deep = 0.5
    house_skins(m)

    def wall(s):
        granite(s, (GRANITE, WARM), 0.36, 0.75)
        s.put(np.clip(s.rough(1.6, 5) * 0.9 + 0.1, 0, 1), (186, 180, 164), 0.55)  # what is left of the limewash
        u = s.w / 4
        for x, y in ((2 * u, 2.3), (0.98 * u, 3.6), (3.1 * u, 1.6)):
            s.window(x, y, 0.75, 1.0, "glass", (180, 178, 168), PALE)
        damp(s, 0, 5, 0.6)
        foot(s, s.h - 1.5, 1.4)
    m.skin("wall", 15.4, 9.0, wall, 0.95, True)
    m.skin("cap", 13.6, 4.4, lambda s: (slates(s, (), 0.22, 3, 4, False), s.put(s.area(-1, -1, 99, 0.4), LEAD)), 0.95)
    m.skin("beam2", 0.4, 5.0, boards((112, 104, 92), 0.2), 0.6)
    m.skin("lath", 0.3, 1.2, one((134, 126, 110), 0.1, 0.4), 0.4)

    def cloth(s):
        s.fill((178, 168, 144), 0.06, 0.6)
        s.times(1 + 0.12 * s.noise(0.15, 2) - 0.25 * (np.abs(s.y / 0.75 % 1 - 0.5) > 0.44))
        s.put(np.clip(s.rough(0.6, 4), 0, 1), (120, 108, 88), 0.55)
    m.skin("cloth", 0.7, 3.6, cloth, 0.7)
    m.skin("door", 1.4, 2.4, lambda s: (granite(s, (PALE, GRANITE), 0.4, 0.5), s.window(0.7, 0.2, 1.0, 2.15, "door", (98, 106, 106))), 0.8)
    for l, n in (("0", 20), ("1", 12), ("2", 8), ("3", 6)):
        m.turned([(2.95, -1.5), (2.75, 0.3), (2.35, 7.4)] if l in "01" else [(2.95, -1.5), (2.35, 7.4)], n, "wall", l)
        if l != "3":
            m.turned([(2.35, 7.35), (2.62, 7.4), (2.62, 7.62)], n, "beam", l, (0, 0, 1, 1), smooth=False)
        m.turned([(2.68, 7.55), (1.25, 9.6), (0.0, 11.0)] if l in "01" else [(2.68, 7.55), (0.0, 11.0)], n, "cap", l)
    m.turned([(0.10, 10.8), (0.13, 11.0), (0.02, 11.3)], 5, "coping", "0")
    # The head of the shaft looks out of the cap; the sails lean back a little.
    m.box(-0.55, 0.55, 8.0, 9.1, 1.0, 2.55, "beam", "cheek", l="012", without="bk")
    with m.at(0, 8.45, 0, tip=-0.09):
        m.bar((0, 0, 1.8), (0, 0, 3.75), 0.42, "beam2", "01", 5, 0.34)
        for q in range(4):
            with m.at(0, 0, 3.55, roll=0.62 + q * PI / 2):
                long = 4.75
                m.bar((0, 0.0, 0), (0, long, 0), 0.24, "beam2", "0123", 3, 0.13)
                rails = (0.42, 0.82, 1.2)
                y0 = 1.05
                for r in rails:
                    m.face([(r - 0.03, y0, 0.05), (r + 0.03, y0, 0.05), (r + 0.03, long, 0.05), (r - 0.03, long, 0.05)], "lath", m.all_of("lath"), "0" if r == 0.42 else "01" if r < 1 else "012")
                m.face([(-0.42, y0, 0.05), (-0.36, y0, 0.05), (-0.36, long, 0.05), (-0.42, long, 0.05)], "lath", m.all_of("lath"), "01")
                for l, count in (("0", 13), ("1", 8), ("2", 4)):
                    for c in range(count):
                        y = y0 + (long - y0) * c / (count - 1)
                        m.face([(-0.44, y - 0.035, 0.04), (1.24, y - 0.035, 0.04), (1.24, y + 0.035, 0.04), (-0.44, y + 0.035, 0.04)], "lath", m.all_of("lath"), l)
                m.face([(0.08, y0 + 0.1, 0.10), (0.44, y0 + 0.1, 0.12), (0.36, long - 0.1, 0.12), (0.08, long - 0.1, 0.10)], "cloth", m.all_of("cloth"), "0123")
    m.face([(-0.7, 0, 2.86), (0.7, 0, 2.86), (0.7, 2.4, 2.70), (-0.7, 2.4, 2.70)], "door", m.all_of("door"), "012")
    m.box(-0.9, 0.9, -0.6, 0.14, 2.6, 3.4, "step", l="01", without="bk")
    # The tail with which the miller turned the cap into the wind.
    for a, b, t in (((0, 8.0, -2.3), (0, 0.5, -3.9), 0.2), ((-1.4, 7.6, -2.1), (0, 1.6, -3.7), 0.12), ((1.4, 7.6, -2.1), (0, 1.6, -3.7), 0.12)):
        m.bar(a, b, t, "beam2", "012" if t > 0.15 else "01", 3 if t > 0.15 else 2)
    with m.at(1.9, 0, 3.0, 0.3):  # a millstone against the wall
        with m.at(tip=PI / 2 - 0.25, y=0.62):
            m.turned([(0.62, 0), (0.62, 0.2)], 8, "coping", "01", smooth=False), m.lid(0.62, 0.2, 8, "coping", "01")
    return m


# ---------------------------------------------------------------- the castle of the dukes

def keep():
    """Substructures up to y = 5, the great square keep to the left, the tall watch tower beside it, the hall behind the yard."""
    m = Model("keep", 1024, 61)
    m.deep = 0.46
    below, G = 1.5, 5.0
    pane = (176, 174, 162)

    def cross_window(s, x, y, w, h):
        """A window with a cross-bar as in the houses of the dukes: straight above, four lights."""
        s.window(x, y, w, h, "glass", pane, PALE)
        s.put(s.area(x - w / 2, y + h * 0.42, x + w / 2, y + h * 0.42 + 0.12) + s.area(x - 0.06, y, x + 0.06, y + h), PALE, 0.9)

    def base(s):
        granite(s, (GRANITE, WARM), 0.62, 1.25, 1.2)
        s.times(0.94)
        damp(s, 0, 6.0, 0.8)
        for x in (3.5, 8.6, 13.4, 17.8):
            slit(s, x, 2.4, 0.9, 0.14)
        s.put(np.clip(s.rough(1.8, 5) - 0.35 + 0.35 * (s.y > 3.5), 0, 1), (72, 76, 54), 0.4)
        foot(s, 5.0, 1.3, (70, 70, 52))
    m.skin("base", 20, 6.6, base, 0.85)
    m.skin("butt", 1.8, 6.6, lambda s: (granite(s, (WARM, GRANITE), 0.5, 0.9), damp(s, 0, 6, 0.6), foot(s, 5.0, 1.2)), 0.7)

    def court(s):
        flags(s, 1.1, (134, 128, 116))
        s.put(np.clip(s.rough(3.5, 5) * 0.8, 0, 1), (120, 112, 94), 0.6)
        s.put(np.clip(s.rough(1.6, 5) - 0.30, 0, 1), (86, 90, 58), 0.6)
        s.put(np.clip(1 - np.abs(s.y - 17 + 1.0 * s.noise(6)) / 1.6, 0, 1) * s.area(6, 0, 32, 99, 1), (158, 150, 132), 0.45)
    m.skin("court", 39, 23, court, 0.62)

    def great(s):
        """A side of the keep: hardly a window below, more light above."""
        granite(s, (WARM, PALE), 0.5, 1.0)
        for x in (4.0, 8.0):
            s.up += 0.06 * s.area(x - 0.65, 0, x + 0.65, 99)
            s.times(1 - 0.25 * s.area(x + 0.65, 0, x + 0.85, 99, 0.1))
        for x, y, w, h in ((6.0, 2.6, 1.3, 2.0), (2.2, 2.9, 0.9, 1.5), (9.8, 2.9, 0.9, 1.5), (6.0, 7.2, 1.3, 2.2), (2.2, 7.6, 0.7, 1.4), (9.8, 7.6, 0.7, 1.4)):
            cross_window(s, x, y, w, h)
        for x in (2.2, 6.0, 9.8):
            slit(s, x, 11.8, 1.5, 0.17)
        s.put(s.area(-1, 5.9, 99, 6.15), PALE, 0.5), s.times(1 - 0.25 * s.area(-1, 6.15, 99, 6.35, 0.1))
        damp(s, 0, 8, 0.65), damp(s, 6.1, 5, 0.4)
        foot(s, s.h, 1.2)
    m.skin("great", 12, 17, great, 0.95)

    def corner(s):
        granite(s, (PALE, WARM), 0.5, 0.95)
        for y in (3.0, 9.2, 15.2):
            slit(s, 1.45, y, 1.2)
        s.put(s.area(-1, 0, 99, 0.3), PALE, 0.5)
        damp(s, 0.2, 7, 0.6)
        foot(s, s.h, 1.2)
    m.skin("corner", 2.9, 20.5, corner, 0.85)

    def crown(s):
        granite(s, (GRANITE, PALE), 0.42, 0.8)
        corbels(s, 1.6, 0.8, 0.7)
        for x in np.arange(0.7, s.w, 1.6):
            slit(s, x, 0.3, 0.8, 0.14)
        damp(s, 0, 2, 0.45)
    m.skin("crown", 12, 2.6, crown, 0.75)
    m.skin("cap", 3, 1.95, cap_paint, 0.6)

    def hall(s):
        granite(s, (GRANITE, WARM), 0.45, 0.9)
        for n in range(5):
            x = 2.0 + 4 * n
            cross_window(s, x, 1.0, 1.7, 3.4)
            s.window(x, 6.2, 0.9, 1.0, "glass", pane, PALE)
        s.put(s.area(-1, 0, 99, 0.35), PALE, 0.6), s.times(1 - 0.3 * s.area(-1, 0.35, 99, 0.6, 0.12))
        s.put(s.area(-1, 5.1, 99, 5.35), PALE, 0.4)
        damp(s, 0.3, 5, 0.6)
        foot(s, s.h, 1.1)
    m.skin("hall", 20, 8.6, hall, 0.9)

    def gable(s):
        granite(s, (WARM, GRANITE), 0.45, 0.9)
        cross_window(s, 4.5, 4.4, 1.3, 1.9), cross_window(s, 2.2, 8.8, 1.5, 3.0), cross_window(s, 6.8, 8.8, 1.5, 3.0)
        s.window(4.5, 13.2, 1.0, 1.2, "glass", pane, PALE)
        damp(s, 0.5, 9, 0.6)
        foot(s, s.h, 1.1)
    m.skin("gable", 9, 16.3, gable, 0.8)

    def shaft(s):
        granite(s, (PALE, GRANITE), 0.48, 0.9)
        for n in range(4):
            for y in (2.2 + 1.4 * n, 9.5 + 1.4 * n, 17.0 + 1.2 * n):
                slit(s, (n + 0.4) * s.w / 4, y, 1.2, 0.18)
        for y in (6.6, 14.4):
            s.put(s.area(-1, y, 99, y + 0.28), PALE, 0.7), s.times(1 - 0.3 * s.area(-1, y + 0.28, 99, y + 0.5, 0.12))
        damp(s, 0, 10, 0.6)
    m.skin("shaft", 14.6, 25, shaft, 0.7, True)
    m.skin("ring", 9.2, 3.0, lambda s: (crown(s)), 0.8, True)
    m.skin("lantern", 12.6, 2.2, lambda s: (granite(s, (PALE, WARM), 0.4, 0.8), [s.window((n + 0.5) * s.w / 8, 0.45, 0.7, 1.2, "glass", pane) for n in range(8)]), 0.7, True)
    m.skin("spire", 17.4, 8.3, lambda s: slates(s, (), 0.12, 6, 5, False, 0.34, 0.30), 0.7, True)
    m.skin("cone", 17.0, 6.4, lambda s: slates(s, (), 0.25, 9, 4, False, 0.34, 0.30), 0.6, True)
    m.skin("drum", 8.6, 9.2, lambda s: (granite(s, (GRANITE, WARM), 0.45, 0.9), slit(s, 2.0, 2.6), slit(s, 6.2, 5.0), damp(s, 0, 7, 0.65), foot(s, s.h, 1.1)), 0.75, True)

    soot = lambda *x: [(a, 1.1) for a in x]
    long = np.hypot(4.9, 7.6)
    m.skin("roof_s", 20.4, long + 0.02, lambda s: slates(s, soot(4.6, 15.0), 0.06, 1, 7, True, 0.34, 0.30), 0.95)
    m.skin("roof_n", 20.4, long + 0.02, lambda s: slates(s, soot(5.4, 15.8), 0.42, 4, 5, True, 0.34, 0.30), 0.75)
    wing_long = np.hypot(3.5, 5.6)
    m.skin("roof_w", 11.6, wing_long + 0.02, lambda s: slates(s, soot(9.5), 0.22, 7, 4, True, 0.34, 0.30), 0.85)
    top_long = np.hypot(4.7, 5.8)
    m.skin("roof_k", 9.6, top_long + 0.02, lambda s: slates(s, (), 0.12, 5, 4, False, 0.34, 0.30), 0.85)
    m.skin("pyramid", 4.0, 4.0, lambda s: slates(s, (), 0.15, 2, 1, False, 0.34, 0.30), 0.8)
    m.skin("pent", 17.4, 3.3, lambda s: slates(s, (), 0.22, 8, 5, False, 0.34, 0.30), 0.85)
    m.skin("wing", 11, 6.6, lambda s: (granite(s, (WARM, GRANITE), 0.45, 0.9), [cross_window(s, x, 0.8, 1.2, 1.7) for x in (1.8, 5.4, 9.0)], [s.window(x, 4.1, 1.0, 1.3 if x < 8 else 2.5, "glass" if x < 8 else "door", pane if x < 8 else (96, 82, 66), PALE) for x in (1.8, 5.4, 9.0)], damp(s, 0, 5, 0.6), foot(s, 6.6, 0.9)), 0.75)
    m.skin("wing_g", 6, 12.4, lambda s: (granite(s, (WARM, GRANITE), 0.45, 0.9), [cross_window(s, x, y, 1.1, 1.7) for x, y in ((1.7, 6.6), (4.3, 6.6), (3.0, 3.4))], slit(s, 3.0, 9.6), damp(s, 0.5, 7, 0.6), foot(s, 12.4, 0.9)), 0.8)

    def arcade(s):
        granite(s, (PALE, WARM), 0.42, 0.85)
        for n in range(6):
            x = (n + 0.5) * s.w / 6
            far = np.hypot(s.x - x, np.minimum(0, s.y - 2.0))
            s.put(np.clip((0.20 - np.abs(far - 1.24)) * s.px, 0, 1) * (s.y < 2.0), PALE, 0.9)
            s.times(1 - 0.35 * np.clip(1 - np.abs(far - 1.47) / 0.06, 0, 1) * (s.y < 2.0))
            s.put(np.clip((1.05 - far) * s.px, 0, 1), (40, 38, 36))  # from afar only painted
            s.put(s.area(x - s.w / 12 - 0.45, 1.95, x - s.w / 12 + 0.45, 2.15), PALE, 0.8)
        damp(s, 0, 1.6, 0.4)
        foot(s, s.h, 0.5)
    m.skin("arcade", 17.4, 3.7, arcade, 0.85)
    m.skin("soffit", 9, 0.8, lambda s: granite(s, (PALE, GRANITE), 0.4, 0.8), 0.35)
    m.skin("curtain", 14, 4.7, lambda s: (granite(s, (GRANITE, WARM), 0.45, 0.9), [slit(s, x, 1.6) for x in (2.4, 7.0, 11.6)], damp(s, 0, 4, 0.7), foot(s, s.h, 0.9)), 0.75)
    m.skin("inner", 14, 4.7, lambda s: (granite(s, (WARM, GRANITE), 0.42, 0.8), damp(s, 0, 3, 0.6), s.put(np.clip(s.rough(1.6, 5) - 0.2, 0, 1), (68, 76, 48), 0.7), foot(s, s.h, 1.0)), 0.5)
    m.skin("walk", 14, 1.6, lambda s: flags(s, 0.7), 0.6)
    m.skin("ledge", 9.4, 0.5, lambda s: (one((146, 140, 128), 0.12, 0.4)(s), s.times(1 - 0.2 * (np.abs(s.x / 0.8 % 1 - 0.5) > 0.46)), s.put(np.clip(s.rough(0.5, 4) - 0.2, 0, 1), LICHEN, 0.6)), 0.45)
    m.skin("postern", 2.6, 3.6, lambda s: (granite(s, (PALE, WARM), 0.4, 0.6), s.window(1.3, 0.6, 1.7, 3.0, "door", (84, 72, 58))), 0.7)
    m.skin("iron", 0.5, 0.5, one((80, 78, 74)), 0.2)
    m.skin("flag", 2.2, 1.3, lambda s: (s.fill((112, 60, 52), 0.10, 0.5), s.put(s.area(-1, 0.45, 9, 0.85), (172, 156, 116), 0.9), s.times(1 + 0.12 * s.noise(0.3, 2))), 0.4)
    m.skin("wood", 1.2, 0.7, boards((112, 98, 78), 0.18), 0.4)
    m.skin("dormer", 1.5, 2.3, lambda s: (granite(s, (PALE, WARM), 0.36, 0.7), cross_window(s, 0.75, 0.75, 0.95, 1.4)), 0.7)
    m.skin("cheek", 1.6, 1.0, lambda s: slates(s, ridge=False, new=0), 0.4)
    m.skin("dormer_roof", 2.4, 1.3, lambda s: slates(s, north=0.2, new=0), 0.6)
    m.skin("stack", 1.6, 4.0, lambda s: (granite(s, (WARM, GRANITE), 0.36, 0.6), s.put(np.clip(1.2 - s.y / 0.9 + 0.3 * s.noise(0.4), 0, 1), (48, 45, 43), 0.75), damp(s, 0, 3, 0.5)), 0.5)
    m.skin("coping", 1.4, 1.0, lambda s: (one((126, 122, 112), 0.10, 0.4)(s), s.put(s.area(0.3, 0.3, 1.1, 0.7, 0.2), (46, 44, 42), 0.8)), 0.4)
    m.skin("pot", 0.8, 0.5, one((128, 92, 74), 0.1, 0.3), 0.2)

    # ---- What everything stands on: walls that lean inwards a little, with buttresses.
    bx, bz, tx, tz = 19.55, 11.55, 19.1, 11.15
    c0, c1 = [(-bx, bz), (bx, bz), (bx, -bz), (-bx, -bz)], [(-tx, tz), (tx, tz), (tx, -tz), (-tx, -tz)]
    for n in range(4):
        a0, b0, a1, b1 = (np.array(p) for p in (c0[n], c0[(n + 1) % 4], c1[n], c1[(n + 1) % 4]))
        parts = 2 if n % 2 == 0 else 1
        for k in range(parts):
            f, g = k / parts, (k + 1) / parts
            q = [a0 + (b0 - a0) * f, a0 + (b0 - a0) * g, a1 + (b1 - a1) * g, a1 + (b1 - a1) * f]
            m.face([(q[0][0], -below, q[0][1]), (q[1][0], -below, q[1][1]), (q[2][0], G, q[2][1]), (q[3][0], G, q[3][1])], "base", [(0, 6.55), (20 if n % 2 == 0 else 20, 6.55), (20, 0.05), (0, 0.05)])
        long_, far = (bx, bz) if n % 2 == 0 else (bz, bx)
        with m.at(turn=n * PI / 2):
            for x in (np.linspace(-long_ + 1.0, long_ - 1.0, 7) if n % 2 == 0 else np.linspace(-long_ + 1.0, long_ - 1.0, 4)):
                if n == 0 and abs(x) < 1:
                    continue
                w, d0, d1, y1 = 0.85, far + 0.45, far - 0.2, G - 0.7
                for l in ("012",):
                    m.face([(x - w, -below, d0), (x + w, -below, d0), (x + w, y1, d1), (x - w, y1, d1)], "butt", [(0, 6.5), (1.7, 6.5), (1.7, 0.7), (0, 0.7)], l)
                    m.face([(x - w, y1, d1), (x + w, y1, d1), (x + w, y1 + 0.6, far - 0.55), (x - w, y1 + 0.6, far - 0.55)], "ledge", [(0, 0.5), (1.7, 0.5), (1.7, 0), (0, 0)], "01")
                for s in (-1, 1):
                    q = [(x + s * w, -below, d0), (x + s * w, -below, far - 0.6), (x + s * w, y1, far - 0.6), (x + s * w, y1, d1)]
                    m.face(q if s > 0 else q[::-1], "butt", [(0.2, 6.5), (1.4, 6.5), (1.4, 0.7), (0.4, 0.7)][::s], "01")
    m.flat(-tx, tx, -tz, tz, G, "court", 0.4, 0.3)
    m.face([(-1.3, 0, bz + 0.12), (1.3, 0, bz + 0.12), (1.3, 3.6, bz - 0.12), (-1.3, 3.6, bz - 0.12)], "postern", m.all_of("postern"), "012")
    m.box(-1.7, 1.7, -1.0, 0.15, bz, 12.0, "ledge", l="01", without="bk")
    for a, b, c, d in ((-tx, tx, -tz, -tz + 0.4), (tx - 0.4, tx, -tz + 0.4, tz)):  # a low wall along the edge where no house stands
        m.box(a, b, G, G + 0.75, c, d, "ledge", l="012", without="b")

    # ---- The great keep.
    kx, kz, r, top = -12.0, -4.6, 6.0, 22.0
    with m.at(kx, 0, kz):
        room(m, -r, r, -r, r, G, top, "great", "0123")
        for k in range(4):
            with m.at(turn=k * PI / 2):
                for x in (-2.0, 2.0):  # flat strips that run up the wall
                    m.box(x - 0.6, x + 0.6, G, top - 0.6, r, r + 0.28, "corner", l="01", without="bkt")
                # The parapet between the corner turrets stands out on corbels.
                o, i, y0 = r + 0.55, r + 0.05, top - 0.1
                xs = np.linspace(-4.0, 4.0, 10)
                crenels(m, [(x, o) for x in xs], [(x, i) for x in xs], [1, 0] * 4 + [1], y0, top, top + 0.75, top + 1.6, "crown", "cap", "01", slope=0.1)
                crenels(m, [(-4.0, o), (4.0, o)], [(-4.0, i), (4.0, i)], [0], y0, top, top + 1.3, top + 1.6, "crown", "cap", "23", slope=0.1)
                m.face([(-4, top - 1.1, r), (4, top - 1.1, r), (4, y0, o), (-4, y0, o)], "crown", [(0, 2.55), (8, 2.55), (8, 1.62), (0, 1.62)], "012")
                for n in range(10):
                    x = -4 + (n + 0.5) * 0.8
                    m.box(x - 0.18, x + 0.18, top - 0.95, y0, r, o - 0.03, "ledge", l="0", without="bkt")
            # A turret at each corner, with its own small roof.
            sx, sz = ((1, 1), (1, -1), (-1, -1), (-1, 1))[k]
            with m.at(sx * (r - 0.75), 0, sz * (r - 0.75)):
                w, y1 = 1.45, 25.2
                room(m, -w, w, -w, w, G, y1, "corner", "0123")
                m.box(-w - 0.22, w + 0.22, y1 - 0.35, y1, -w - 0.22, w + 0.22, "ledge", l="01", without="")
                for q in range(4):
                    with m.at(turn=q * PI / 2):
                        e = w + 0.4
                        m.face([(-e, y1 - 0.05, e), (e, y1 - 0.05, e), (0, y1 + 3.3, 0)], "pyramid", [(0.15, 3.85), (3.85, 3.85), (2.0, 0.05)])
        m.bar((r - 0.75, 28.3, r - 0.75), (r - 0.75, 29.4, r - 0.75), 0.1, "iron", "01", 3)
        # Its steep roof behind the battlements.
        a, y0, y1, half = 4.75, top + 0.15, top + 6.0, 1.6
        m.flat(-r - 0.1, r + 0.1, -r - 0.1, r + 0.1, top, "court", 2, 2)
        for s in (-1, 1):
            q = [(-s * a, y0, s * a), (s * a, y0, s * a), (s * half, y1, 0), (-s * half, y1, 0)]
            m.face(q, "roof_k", [(0.05, top_long), (9.55, top_long), (4.8 + half, 0), (4.8 - half, 0)])
            q = [(s * a, y0, s * a), (s * a, y0, -s * a), (s * half, y1, 0)]
            m.face(q, "roof_k", [(0.05, top_long), (9.55, top_long), (4.8, 0.6)])
        m.box(-half - 0.1, half + 0.1, y1 - 0.12, y1 + 0.08, -0.14, 0.14, "ledge", l="01", without="b")
        chimney(m, 2.2, top + 2, top + 6.6, -2.0, 1.4, 0.9, "012")

    # ---- The watch tower, the needle that one sees from everywhere.
    with m.at(-4.2, 0, -9.0):
        r0 = 2.3
        for l, n in (("0", 20), ("1", 14), ("2", 8), ("3", 6)):
            m.turned([(r0, G), (r0 - 0.12, 17.0), (r0 - 0.2, 29.5)] if l in "01" else [(r0, G), (r0 - 0.2, 29.5)], n, "shaft", l)
            out = 2.85
            t = np.linspace(0, 2 * PI, n + 1)
            solid = [k % 2 for k in range(n)] if l != "3" else [0] * n
            u = 9.2 / (n // 2)
            for k in range(n):
                q = [(rr * np.sin(t[j]), y, rr * np.cos(t[j])) for j, rr, y in ((k, r0 - 0.2, 29.0), (k + 1, r0 - 0.2, 29.0), (k + 1, out, 30.2), (k, out, 30.2))]
                a = k % (n // 2) * u
                m.face(q, "ring", [(a, 2.95), (a + u, 2.95), (a + u, 1.7), (a, 1.7)], l)
            ring = lambda rad: [(rad * np.sin(v), rad * np.cos(v)) for v in t]
            crenels(m, ring(out), ring(out - 0.4), solid, 30.15, 30.4, 31.0 if l != "3" else 31.4, 31.7, "crown", "cap", l, True, 0.05)
            m.lid(out - 0.3, 30.4, n, "ledge", l.replace("3", ""))
            if l != "3":
                m.turned([(1.75, 30.4), (1.75, 32.5)], n if l != "0" else 16, "lantern", l)
            m.turned([(2.45, 32.2), (1.5, 34.4), (0.72, 36.9), (0.0, 39.2)] if l in "01" else [(2.45, 32.2), (0.0, 39.2)], n, "spire", l)
        m.turned([(0.05, 38.7), (0.17, 38.95), (0.05, 39.2)], 5, "ledge", "01")
        m.bar((0, 39.0, 0), (0, 40.0, 0), 0.08, "iron", "012", 3)
        m.face([(0.02, 39.45, 0), (0.95, 39.55, 0.1), (0.95, 39.8, 0.1), (0.02, 39.95, 0)], "flag", m.all_of("flag"), "012")
        # A stair turret leans against it.
        with m.at(1.6, 0, 2.2):
            for l, n in (("0", 12), ("1", 8), ("2", 6)):
                m.turned([(1.0, G), (1.0, 23.4)], n, "shaft", l, (0, 0.1, 0.5, 0.85))
                m.turned([(1.25, 23.3), (0, 26.6)], n, "cone", l, (0, 0, 0.5, 0.8))

    # ---- The great hall.
    X0, X1, z0, z1, eave, ridge = -2.0, 18.0, -10.5, -1.5, 13.6, 21.0
    zm, k = (z0 + z1) / 2, 7.6 / 4.9
    y_e = ridge - 7.6
    y_w = ridge - 4.5 * k
    m.wall(X0, X1, G, G + 8.6, z1, "hall")
    span(m, (X1, z0), (X0, z0), G, G + 8.6, "hall")
    g = 0.35
    for x, s in ((X0, -1), (X1, 1)):
        q = [(x, G, zm + s * 4.5), (x, G, zm - s * 4.5), (x, y_w + g, zm - s * 4.5), (x, y_w + g, zm + s * 4.5)]
        top_v = G + 16.35
        m.face(q, "gable", [(0, 16.3), (9, 16.3), (9, top_v - y_w - g), (0, top_v - y_w - g)])
        m.face([q[3], q[2], (x, ridge + g, zm)], "gable", [(0, top_v - y_w - g), (9, top_v - y_w - g), (4.5, 0)])
        for t in (-1, 1):
            i = x - s * 0.5
            q = [(x, y_w + g, zm + t * 4.5), (i, y_w + g, zm + t * 4.5), (i, ridge + g, zm), (x, ridge + g, zm)]
            m.face(q if s * t < 0 else [q[1], q[0], q[3], q[2]], "ledge", m.all_of("ledge"), "012")
            q = [(i, y_w - 0.3, zm + t * 4.5), (i, y_w + g, zm + t * 4.5), (i, ridge + g, zm), (i, ridge - 0.3, zm)]
            m.face(q if s * t < 0 else q[::-1], "ledge", m.all_of("ledge"), "01")
    m.face([(X0, y_e, zm + 4.9), (X1, y_e, zm + 4.9), (X1, ridge, zm), (X0, ridge, zm)], "roof_s", [(0.2, long), (20.2, long), (20.2, 0), (0.2, 0)])
    m.face([(X1, y_e, zm - 4.9), (X0, y_e, zm - 4.9), (X0, ridge, zm), (X1, ridge, zm)], "roof_n", [(0.2, long), (20.2, long), (20.2, 0), (0.2, 0)])
    for x in (0.0, 4.0, 8.0, 12.0, 16.0):  # buttresses between the windows
        for z, s in ((z1, 1), (z0, -1)):
            if x == 0 and s < 0 or x == 16 and s > 0:
                continue
            w, low = 0.45, G if s < 0 else 9.6
            with m.at(x, 0, z, turn=0 if s > 0 else PI):
                m.face([(-w, low, 0.75), (w, low, 0.75), (w, 12.0, 0.55), (-w, 12.0, 0.55)], "butt", [(0, 6.5), (0.9, 6.5), (0.9, 0), (0, 0)], "012")
                m.face([(-w, 12.0, 0.55), (w, 12.0, 0.55), (w, 13.0, 0), (-w, 13.0, 0)], "ledge", [(0, 0.5), (0.9, 0.5), (0.9, 0), (0, 0)], "012")
                for t in (-1, 1):
                    q = [(t * w, low, 0.75), (t * w, low, 0), (t * w, 12.6, 0), (t * w, 12.0, 0.55)]
                    m.face(q if t > 0 else q[::-1], "butt", [(0.2, 6.5), (0.9, 6.5), (0.9, 0), (0.3, 0)][::t], "01")
    with m.at(z=zm):
        for x in (2.0, 6.0, 10.0):
            dormer(m, x, 14.2, 4.35, 1.5, 1.7, 1.0, ridge, k, "dormer", "cheek", "dormer_roof", "012")
        with m.at(turn=PI):
            for x in (-14.0, -8.0, -2.0):
                dormer(m, x, 15.6, 3.4, 1.5, 1.2, 0.8, ridge, k, "dormer", "cheek", "dormer_roof", "01")
        for x in (2.4, 12.8):
            chimney(m, x, ridge - 1.4, ridge + 2.0, -0.9 if x < 5 else 0.9, 1.6, 0.9, "012")

    # ---- The arcade in front of the hall, with a roof that leans against the wall.
    ax, bay, az = -4.9, 2.9, 1.5
    for l, steps in (("0", 10), ("1", 6)):
        with m.at(z=az):
            arches(m, ax, bay, 6, G, 8.7, 6.7, 2.1, 0.55, "arcade", "soffit", l, steps, 0.0, 1.0)
    m.wall(ax, ax + 6 * bay, G, 8.7, az, "arcade", l="23")
    m.face([(ax, 8.65, az + 0.3), (12.5, 8.65, az + 0.3), (12.5, 10.0, z1), (ax, 10.0, z1)], "pent", [(0, 3.3), (17.4, 3.3), (17.4, 0), (0, 0)])
    m.face([(ax, G, -3), (ax, G, az), (ax, 8.7, az), (ax, 10.0, z1)], "inner", [(0, 4.7), (4, 4.7), (4, 1), (2, 0)], "012")

    # ---- The lodgings on the right.
    lx0, lx1, lz0, lz1, ly, lr = 12.5, 18.5, -1.5, 9.5, 11.5, 17.0
    span(m, (lx1, lz1), (lx1, lz0), G, ly, "wing"), span(m, (lx0, lz0), (lx0, lz1), G, ly, "wing")
    m.wall(lx0, lx1, G, ly, lz1, "wing_g", 0, 12.4 - (ly - G))
    m.face([(lx0, ly, lz1), (lx1, ly, lz1), ((lx0 + lx1) / 2, lr + 0.35, lz1)], "wing_g", [(0, 5.9), (6, 5.9), (3, 0)])
    lm, ze = (lx0 + lx1) / 2, lz1 - 0.05
    for s in (1, -1):
        q = [(lm + s * 3.5, lr - 5.6, ze), (lm + s * 3.5, lr - 5.6, lz0), (lm, lr, lz0), (lm, lr, ze)]
        m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], "roof_w", [(0.2, wing_long), (11.2, wing_long), (11.2, 0), (0.2, 0)] if s > 0 else [(11.2, wing_long), (0.2, wing_long), (0.2, 0), (11.2, 0)])
        q = [(lm + s * 3.2, ly, lz1), (lm + s * 3.2, ly, lz1 - 0.45), (lm, lr + 0.35, lz1 - 0.45), (lm, lr + 0.35, lz1)]
        m.face(q if s > 0 else [q[1], q[0], q[3], q[2]], "ledge", m.all_of("ledge"), "012")
        with m.at(lm, 0, 0, turn=s * PI / 2):
            for z in ((-6.6, -2.4) if s > 0 else (2.0, 6.0)):
                dormer(m, z, 12.2, 2.95, 1.3, 1.2, 0.8, lr, 5.6 / 3.5, "dormer", "cheek", "dormer_roof", "01")
    chimney(m, lm, lr - 1.2, lr + 1.7, 1.6, 0.9, 1.5, "012")

    # ---- The wall around the yard, and the round tower at its corner.
    def curtain(a, b, inner_a, inner_b, n, u=0.0):
        a, b, ia, ib = (np.array(p, float) for p in (a, b, inner_a, inner_b))
        far = np.hypot(*(b - a))
        y, t = 9.6, 0.30
        half_ = int(np.ceil(far / 14))
        for k_ in range(half_):
            p, q = a + (b - a) * k_ / half_, a + (b - a) * (k_ + 1) / half_
            span(m, p, q, G - 0.05, y, "curtain", "0123")
            p, q = ia + (ib - ia) * k_ / half_, ia + (ib - ia) * (k_ + 1) / half_
            span(m, q, p, G, y, "inner", "012")
            o0, o1 = a + (b - a) * k_ / half_, a + (b - a) * (k_ + 1) / half_
            m.face([(o0[0], y, o0[1]), (o1[0], y, o1[1]), (q[0], y, q[1]), (p[0], y, p[1])], "walk", [(0, 1.6), (np.hypot(*(o1 - o0)), 1.6), (np.hypot(*(o1 - o0)), 0), (0, 0)])
        steps = np.linspace(0, 1, 2 * n)
        pts, ins = [a + (b - a) * f for f in steps], [a + (b - a) * f + (ia + (ib - ia) * f - a - (b - a) * f) * t for f in steps]
        crenels(m, pts, ins, ([1, 0] * n)[:2 * n - 1], y, y, y + 0.55, y + 1.3, "crown", "cap", "01", slope=0.08)
        crenels(m, [a, b], [ins[0], ins[-1]], [0], y, y, y + 1.0, y + 1.3, "crown", "cap", "23", slope=0.08)
    curtain((-15.0, 10.9), (12.5, 10.9), (-15.0, 9.4), (12.5, 9.4), 13)
    curtain((-18.6, 1.4), (-18.6, 6.6), (-17.1, 1.4), (-17.1, 6.6), 3)
    with m.at(-16.6, 0, 8.6):
        rr = 2.75
        for l, n in (("0", 20), ("1", 12), ("2", 8), ("3", 6)):
            around(m, [(rr, G - 0.1), (rr - 0.1, 14.0)], n, "drum", l, 2)
            t = np.linspace(0, 2 * PI, n + 1)
            out, u = rr + 0.35, 9.2 / (n // 2)
            for q in range(n):
                p = [(rd * np.sin(t[j]), y, rd * np.cos(t[j])) for j, rd, y in ((q, rr - 0.1, 13.2), (q + 1, rr - 0.1, 13.2), (q + 1, out, 14.1), (q, out, 14.1))]
                a = q % (n // 2) * u
                m.face(p, "ring", [(a, 2.95), (a + u, 2.95), (a + u, 1.7), (a, 1.7)], l)
            ring = lambda rad: [(rad * np.sin(v), rad * np.cos(v)) for v in t]
            crenels(m, ring(out), ring(out - 0.4), [q % 2 for q in range(n)] if l != "3" else [0] * n, 14.05, 14.2, 14.8 if l != "3" else 15.1, 15.5, "crown", "cap", l, True, 0.05)
            m.lid(out - 0.3, 14.2, n, "ledge", l.replace("3", ""))
            m.turned([(2.3, 14.9), (0, 20.2)], n, "cone", l, (0, 0, 1, 0.95))
            if l != "3":
                m.turned([(1.9, 14.2), (1.9, 15.1)], n, "drum", l, (0, 0, 1, 0.1))
    # ---- The yard: a well, a shed, a cart that nobody has moved for years.
    with m.at(-3.5, G, 5.6):
        m.turned([(0.95, 0), (0.95, 0.85)], 8, "drum", "012", (0, 0.6, 0.6, 0.7), smooth=False), m.lid(0.95, 0.85, 8, "iron", "012")
        for x in (-0.95, 0.95):
            m.bar((x, 0.8, 0), (x, 2.4, 0), 0.14, "wood", "01", 3)
        m.bar((-1.05, 2.35, 0), (1.05, 2.35, 0), 0.14, "wood", "01", 3)
    m.face([(3.0, 7.2, 6.9), (11.0, 7.2, 6.9), (11.0, 8.4, 9.4), (3.0, 8.4, 9.4)][::-1], "pent", [(12, 0.2), (4, 0.2), (4, 3.0), (12, 3.0)], "012")
    m.face([(11.0, G, 7.2), (3.0, G, 7.2), (3.0, 7.3, 7.2), (11.0, 7.3, 7.2)], "wood", m.all_of("wood"), "01")
    m.face([(3.0, G, 7.2), (3.0, G, 9.4), (3.0, 8.35, 9.4), (3.0, 7.3, 7.2)][::-1], "wood", m.all_of("wood"), "01")
    for n, (x, z, w, h, turn) in enumerate(((-9.0, 7.6, 1.2, 1.0, 0.2), (-7.4, 8.2, 0.9, 0.8, -0.3), (0.6, 8.3, 1.0, 0.7, 0.1), (9.5, 4.6, 1.5, 0.9, 0.5), (-8.0, 4.0, 1.1, 0.6, 0.9))):
        with m.at(x, G, z, turn):
            m.box(-w / 2, w / 2, 0, h, -w / 3, w / 3, "wood", l="01", without="b")
    return m


# ---------------------------------------------------------------- the flats and the fields

def mussel_poles():
    m = Model("mussel-poles", 512, 71)
    m.deep = 0.55

    def mussels(s):
        """From the top: bare grey wood, then mussels in clusters, blue-black and wet, with threads of weed; at the foot sand."""
        s.fill((44, 46, 52), 0.10, 0.3)
        s.times(1 + 0.30 * s.noise(0.05) + 0.25 * s.noise(0.11) + 0.12 * s.grain())
        s.put(np.clip(s.noise(0.06) - 0.75, 0, 1), (112, 116, 124), 0.9)
        s.put(np.clip(s.noise(0.12, 0.5) * 0.9 - 0.35, 0, 1), (74, 80, 44), 0.8)
        s.up += 0.05 * s.noise(0.05) + 0.05 * s.noise(0.11)
        top = np.clip((0.30 + 0.08 * s.noise(0.2, 9) - s.y) * 12, 0, 1)
        s.put(top, (128, 120, 106)), s.times(1 - 0.25 * top * (s.noise(0.04, 1) > 0.4))
        s.put(np.clip((s.y - 2.0 + 0.12 * s.noise(0.3, 9)) * 4, 0, 1), (112, 104, 86), 0.8)
        s.r[:] = 0.45
    m.skin("pole", 3.0, 3.0, mussels, 1.0, True)
    m.skin("top", 0.5, 0.5, one((136, 126, 110), 0.12, 0.1), 0.6)
    m.skin("weed", 0.8, 1.2, lambda s: (s.fill((74, 82, 42), 0.15, 0.2), s.times(1 + 0.35 * s.noise(0.05, 1.0)), s.put(np.clip(s.y / 1.2 - 0.4, 0, 1) * np.ones_like(s.up), (48, 50, 32), 0.7)), 0.8)
    dice = np.random.default_rng(7)
    for n in range(9):
        x, z, lean, side, h = -3.56 + 0.89 * n, dice.uniform(-0.08, 0.08), *dice.uniform(-0.13, 0.13, 2), 2.2 - dice.uniform(0, 0.22) * (n != 4)
        r, u = dice.uniform(0.115, 0.15), n % 3
        for l, k in (("0", 6), ("1", 4), ("2", 3), ("3", 2)):
            if l == "3" and n % 2:
                continue
            a = dice.uniform(0, 1) + np.arange(k + 1) * 2 * PI / k
            rows = [(-0.7, r * 0.8), (0.35, r * 0.9), (1.2, r * 1.3), (1.85, r * 1.1), (h, r * 0.62)] if l == "0" else [(-0.7, r * 1.25), (h, r)]
            if l == "3":
                m.face([(x - 0.18, -0.4, z), (x + 0.18, -0.4, z), (x + side + 0.15, h, z + lean), (x + side - 0.15, h, z + lean)], "pole", [(u, 2.6), (u + 0.9, 2.6), (u + 0.9, 0.05), (u, 0.05)], l)
                continue
            p = np.array([[(x + side * max(0, y) / h + rr * np.sin(b), y, z + lean * max(0, y) / h + rr * np.cos(b)) for y, rr in rows[::-1]] for b in a])
            normals = np.array([[(np.sin(b), 0.25, np.cos(b)) for _ in rows] for b in a])
            m.grid(p, "pole", l, normals=normals, show=np.array([[(u + i / k, h - y) for y, _ in rows[::-1]] for i in range(k + 1)]))
            for i in range(1, k - 1):
                m.face([p[0, 0], p[i, 0], p[i + 1, 0]], "top", [(0.25 + 0.2 * np.sin(a[j]), 0.25 + 0.2 * np.cos(a[j])) for j in (0, i, i + 1)], l)
        a = dice.uniform(0, 6)
        for w in (0, 2.0):  # weed that hangs down
            b = a + w
            c, s = np.sin(b) * r * 1.35, np.cos(b) * r * 1.35
            m.face([(x + c - s * 0.7, 0.75, z + s + c * 0.7), (x + c * 1.3 + s * 0.2, 0.25, z + s * 1.3 - c * 0.2), (x + c + s * 0.7, 1.45, z + s - c * 0.7)], "weed", [(0, 0.7), (0.5, 1.2), (0.8, 0)], "0", [(np.sin(b), 0.5, np.cos(b))] * 3)
    return m


def trawler():
    """The sea has left it behind; it lies on its bilge and waits for the flood."""
    m = Model("trawler", 512, 72)
    m.deep = 0.5
    L = 5.9
    blue, white = (74, 100, 118), (196, 192, 178)

    def lines(t):
        """Half the width, the upper edge and the keel, from stern (-1) to bow (1)."""
        t = np.asarray(t, float)
        beam = np.where(t > 0, 2.0 * (1 - np.clip(t, 0, 1) ** 2.7), 2.0 - 0.62 * t ** 2)
        return np.maximum(beam, 0.03), 1.85 + 1.15 * np.clip(t, 0, 1) ** 2 + 0.28 * np.clip(-t, 0, 1) ** 2, 0.55 * np.clip(-t - 0.45, 0, 1) + 0.9 * np.clip(t - 0.72, 0, 1) ** 1.2

    def hull(s):
        """v is the height below y = 3.05; the coloured planks follow the upper edge."""
        top = lines(np.clip((s.x - L) / L, -1, 1))[1]
        below = s.y - (3.05 - top)
        s.fill(blue, 0.06, 1.2)
        s.put((below < 0.20) * 1.0, white), s.put(((below > 0.20) & (below < 0.30)) * 1.0, (128, 74, 58))
        s.times(1 - 0.20 * np.clip(1 - np.abs((below / 0.19 + 0.4) % 1 - 0.5) * s.px * 0.19, 0, 1))
        s.up -= 0.02 * np.clip(1 - np.abs((below / 0.19 + 0.4) % 1 - 0.5) * 6, 0, 1)
        s.put(np.clip(s.rough(0.6, 5) - 0.42, 0, 1) * 1.6 * (below > 0), (142, 122, 98), 0.8)  # paint has come off
        line = 2.05 + 0.03 * s.noise(0.5)
        s.put(np.clip((s.y - line) * 14, 0, 1), (112, 64, 54))
        s.put(np.clip((s.y - line) * 14, 0, 1) * np.clip(s.rough(0.5, 5) * 0.9 + 0.1, 0, 1), (92, 96, 74), 0.8)  # weed and shells
        s.put(np.clip(1 - np.abs(s.y - line) / 0.08, 0, 1), (64, 66, 48), 0.7)
        for x in (1.2, 4.4, 6.8, 9.9):
            s.streaks(x - 0.35, x + 0.35, 1.25, 1.2, 0.9, (134, 78, 46), 0.10)
        s.streaks(0, 99, 0.6, 1.4, 0.35, (96, 70, 54))
        s.r[:] = 0.6
    m.skin("hull", 2 * L, 3.1, hull, 1.15)
    m.skin("deck", 2 * L, 4.0, lambda s: (boards((138, 122, 98), 0.16, True)(s), s.put(np.clip(s.rough(1.0, 5) * 0.9, 0, 1), (92, 82, 68), 0.6), s.put(s.spot(4.6, 2.0, 1.5, 0.8), (104, 74, 54), 0.5)), 0.9)
    m.skin("inner", 2 * L, 0.6, lambda s: (boards((176, 174, 160), 0.6)(s), s.streaks(0, 99, 0, 0.6, 0.6, (134, 84, 54), 0.1)), 0.6)
    m.skin("rail", 2 * L, 0.25, one((122, 92, 66), 0.12, 0.4), 0.5)
    m.skin("stern", 2.9, 2.2, lambda s: (s.fill(blue, 0.06, 0.8), s.put(s.area(-1, 0, 9, 0.2), white), s.put(s.area(-1, 1.15, 9, 9), (112, 64, 54)), s.times(1 - 0.18 * (np.abs(s.y / 0.19 % 1 - 0.5) > 0.42)), s.streaks(0, 9, 0.2, 1.4, 0.7, (134, 80, 48), 0.1)), 0.8)

    def house(s):
        s.fill(white, 0.05, 0.8)
        s.put(s.area(-1, 1.55, 99, 99), blue, 0.95)
        for n in range(3):
            x = (n + 0.5) * s.w / 3
            s.put(s.area(x - 0.27, 0.32, x + 0.27, 1.0), (96, 80, 62))
            s.hole(x, 0.38, 0.42, 0.56, (40, 48, 52), 0.1)
            s.put(s.area(x - 0.21, 0.38, x + 0.05, 0.62), (128, 140, 142), 0.5)
        s.put(np.clip(s.rough(0.5, 5) - 0.4, 0, 1), (142, 110, 80), 0.9)
        s.streaks(0, 99, 0.05, 1.8, 0.7, (140, 84, 50), 0.10)
    m.skin("house", 2.1, 2.2, house, 1.0)
    m.skin("door", 1.8, 2.2, lambda s: (s.fill(white, 0.05, 0.8), s.put(s.area(-1, 1.55, 99, 99), blue, 0.95), s.window(0.9, 0.35, 0.7, 1.8, "door", (112, 84, 62)), s.streaks(0, 99, 0.05, 1.8, 0.6, (140, 84, 50), 0.10)), 0.8)
    m.skin("roof", 2.7, 2.5, lambda s: (s.fill((168, 168, 158), 0.05, 0.8), s.put(np.clip(s.rough(0.7, 5) - 0.1, 0, 1), (138, 98, 70), 0.8), s.put(s.area(0.3, 0.3, 1.0, 1.0), (92, 92, 88), 0.8)), 0.8)
    m.skin("spar", 0.5, 5, lambda s: (s.fill((168, 142, 102), 0.10, 0.6), s.put(s.area(-1, 0, 9, 0.8), white), s.streaks(0, 9, 0.8, 3, 0.6, (120, 84, 56))), 0.5)
    m.skin("rust", 1.0, 1.0, one((124, 78, 54), 0.16, 0.2, 0.8, 0.3), 0.6)
    m.skin("rope", 0.3, 0.6, one((92, 86, 74)), 0.3)
    m.skin("net", 1.6, 1.0, lambda s: (s.fill((84, 96, 84), 0.10, 0.3), s.times(1 + 0.3 * s.noise(0.06) + 0.15 * s.grain()), s.put(np.clip(s.noise(0.25) - 0.2, 0, 1), (160, 98, 58), 0.8), s.up.__iadd__(0.04 * s.noise(0.07))), 0.8)
    m.skin("float", 0.6, 0.6, one((176, 104, 62), 0.12, 0.2), 0.4)

    with m.at(0, -0.03, 0, tip=np.radians(12)):
        for l, n in (("0", 16), ("1", 10), ("2", 6), ("3", 4)):
            t = np.linspace(-1, 1, n + 1)
            beam, top, keel_ = lines(t)
            x = L * t
            high = top - keel_
            for s in (1, -1):
                rows = [np.stack([x, top, s * beam], 1), np.stack([x, keel_ + 0.52 * high, s * beam * 0.94], 1), np.stack([x, keel_ + 0.20 * high, s * beam * 0.72], 1), np.stack([x, keel_ + 0.05 * high, s * np.minimum(beam, 0.30 * np.sqrt(beam))], 1), np.stack([x, keel_, s * 0.03 + 0 * x], 1)]
                rows = {"0": rows, "1": [rows[k] for k in (0, 1, 2, 4)], "2": [rows[k] for k in (0, 2, 4)], "3": [rows[k] for k in (0, 2, 4)]}[l]
                p = np.stack(rows, 1)
                show = np.stack([p[..., 0] + L, 3.05 - p[..., 1]], 2)
                m.grid(p[::s], "hull", l, show=show[::s])
                if l != "3":
                    w = np.maximum(beam - 0.14, 0)
                    m.grid(np.stack([np.stack([x, top + 0.02, s * w], 1), np.stack([x, top + 0.02, s * (beam + 0.05)], 1)], 1)[::1 if s > 0 else -1], "rail", l, normals=np.tile([0.0, 1, 0], (n + 1, 2, 1)))
                if l in "01":
                    inner = np.stack([np.stack([x, top, s * np.maximum(beam - 0.14, 0)], 1), np.stack([x, top - 0.55, s * np.maximum(beam - 0.18, 0)], 1)], 1)
                    m.grid(inner[::-1] if s > 0 else inner, "inner", l)
            b = np.maximum(beam - 0.16, 0)
            y = top - (0.55 if l != "3" else 0.1)
            m.grid(np.stack([np.stack([x, y, -b], 1), np.stack([x, y, b], 1)], 1), "deck", l, show=np.stack(np.broadcast_arrays((x + L)[:, None], np.stack([2 - b, 2 + b], 1)), 2))
            bb, tt, kk = beam[0], top[0], keel_[0]
            back = [(-L, kk, 0), (-L, kk + 0.2 * (tt - kk), -bb * 0.72), (-L, tt, -bb), (-L, tt, bb), (-L, kk + 0.2 * (tt - kk), bb * 0.72)][::-1]
            uv = [(1.45 + z, tt - y_) for _, y_, z in back]
            m.face(back[:4], "stern", uv[:4], l), m.face([back[0], back[3], back[4]], "stern", [uv[0], uv[3], uv[4]], l)
        deck_y = 1.35
        with m.at(-3.35, deck_y, 0):  # the wheelhouse
            for l in ("012", "3"):
                m.box(-1.05, 1.05, 0, 2.2, -0.9, 0.9, "house", l=l, without="btl", taper=0.05)
                m.box(-1.05, 1.05, 0, 2.2, -0.9, 0.9, "door", l=l, without="btfkr", taper=0.05)
            m.box(-1.2, 1.35, 2.2, 2.32, -1.1, 1.1, "rail", "roof", l="01", without="b")
            m.box(-1.2, 1.35, 2.2, 2.32, -1.1, 1.1, "rail", "roof", l="23", without="bfrkl")
            m.bar((-0.5, 2.3, 0.4), (-0.5, 3.3, 0.4), 0.26, "rust", "01", 4), m.bar((-0.5, 2.3, 0.4), (-0.5, 3.3, 0.4), 0.26, "rust", "2", 3)
            m.bar((0.6, 2.3, -0.5), (0.6, 4.2, -0.5), 0.05, "rope", "01", 2)
            m.box(0.2, 0.9, 2.32, 2.5, -0.1, 0.7, "float", l="0", without="b")
        mast, head = np.array([0.7, deck_y, 0]), np.array([0.55, 7.4, 0])
        m.bar(mast, head, 0.24, "spar", "0123", 4, 0.13)
        m.bar((0.65, 2.6, 0), (-3.6, 5.2, 0.45), 0.14, "spar", "012", 3, 0.10)
        for a, b in ((head, (5.75, 3.0, 0)), (head, (-5.6, 2.1, 0.9)), (head, (-5.6, 2.1, -0.9)), (head, (0.2, 1.9, 1.95)), (head, (0.2, 1.9, -1.95)), ((-3.6, 5.2, 0.45), head)):
            m.bar(a, b, 0.045, "rope", "01", 2)
        with m.at(-5.2, deck_y + 0.15, 0):  # the gallows over the stern
            for s in (-1, 1):
                m.bar((0, 0, s * 1.0), (-0.1, 2.0, s * 0.85), 0.14, "rust", "012", 3)
            m.bar((-0.1, 2.0, -0.95), (-0.1, 2.0, 0.95), 0.15, "rust", "012", 3)
        m.box(1.5, 2.9, deck_y - 0.05, deck_y + 0.42, -0.65, 0.65, "inner", "roof", l="012", without="b")
        with m.at(-0.6, deck_y + 0.35, 0, roll=0, tip=PI / 2):  # the winch
            for l, k in (("0", 10), ("1", 6)):
                m.turned([(0.28, -0.7), (0.28, 0.7)], k, "rust", l), m.turned([(0.42, 0.5), (0.42, 0.62)], k, "rust", l, smooth=False)
        lump(m, 0.0, deck_y - 0.03, 1.1, 1.5, 0.9, 0.55, "net", "012", 3), lump(m, -1.4, deck_y, -0.9, 1.2, 0.9, 0.65, "net", "01", 8), lump(m, 3.9, deck_y + 0.45, 0.1, 1.1, 0.9, 0.35, "net", "01", 5)
        for x, z, l in ((1.2, -1.2, "01"), (1.6, -1.35, "0"), (3.2, 0.95, "01"), (-1.9, 1.3, "0")):
            with m.at(x, deck_y + 0.22, z):
                m.turned([(0.0, -0.2), (0.22, 0.0), (0.0, 0.22)], 5 if l == "01" else 6, "float", l)
        for s in (-1, 1):  # otter boards hang at the sides
            with m.at(-3.9, 1.55, s * 1.83, turn=0.05 * s):
                m.box(-0.6, 0.6, -0.35, 0.55, -0.05, 0.05, "rust", l="01", without="b")
        m.bar((-5.95, 0.6, 0), (-6.05, 1.9, 0), 0.16, "rust", "01", 3)
        m.face([(-5.85, 0.45, 0), (-6.0, 0.35, 0.02), (-6.0, 1.3, 0.02), (-5.85, 1.35, 0)], "rust", m.all_of("rust"), "01")
    m.bar((5.72, 2.55, 0.62), (6.0, 0.02, 1.9), 0.06, "rope", "01", 2)  # the anchor chain hangs down to the sand
    return m


def sheep():
    m = Model("sheep", 512, 73)
    m.deep = 0.6

    def wool(s):
        s.fill((198, 190, 170), 0.05, 0.3)
        s.times(1 + 0.05 * s.noise(0.035) + 0.05 * s.noise(0.08) + 0.03 * s.grain())
        s.up += 0.005 * s.noise(0.035) + 0.006 * s.noise(0.08)
        s.put(np.clip(np.abs(s.y / s.h - 0.5) * 3.2 - 0.75 + 0.3 * s.noise(0.2), 0, 1), (138, 124, 100), 0.75)  # the belly is dirty
        s.put(np.clip(s.noise(0.3) - 0.4, 0, 1), (164, 150, 122), 0.6)
        s.put(s.spot(0.42, 0.98, 0.09, 0.6), (112, 122, 142), 0.5)  # the mark of the farmer
    m.skin("wool", 1.5, 1.8, wool)
    m.skin("face", 0.4, 0.4, lambda s: (s.fill((46, 42, 40), 0.12, 0.1), s.put(np.clip(s.noise(0.1) - 0.5, 0, 1), (84, 78, 72), 0.6)), 0.8)
    m.skin("leg", 0.2, 0.5, one((52, 47, 44), 0.12, 0.1), 0.6)
    flock = [(-0.95, -0.45, 0.4, 1.0, True), (0.75, -0.75, 2.6, 0.95, True), (0.15, 0.65, -0.5, 1.05, True), (1.15, 0.55, 1.5, 0.74, False)]
    for x, z, turn, size, grazing in flock:
        with m.at(x, 0, z, turn):
            k = size
            # One fleece from the tail over back and shoulders into the neck. Each ring: place, half height, half width, which way its top looks, lean of the normal.
            tail, rump, mid, chest = ((-0.50, 0.66), 0, 0, (0, 1), -1), ((-0.36, 0.66), 0.29, 0.255, (0, 1), -0.45), ((-0.02, 0.645), 0.335, 0.31, (0, 1), 0.0), ((0.29, 0.67), 0.30, 0.25, (0, 1), 0.25)
            neck = ((0.53, 0.50), 0.13, 0.115, (0.80, 0.60), 0.1) if grazing else ((0.45, 0.88), 0.125, 0.115, (-0.70, 0.70), 0.1)
            nose = np.array((0.70, 0.10, 0.03) if grazing else (0.74, 0.92, 0.05)) * k
            poll = np.array((0.49, 0.56, 0) if grazing else (0.42, 0.94, 0)) * k
            for l, sides, rings in (("0", 10, (tail, rump, mid, chest, neck)), ("1", 6, (tail, rump, chest, neck)), ("2", 4, (tail, rump, chest, neck))):
                a = np.linspace(-PI, PI, sides + 1)
                p = np.array([[(k * (c[0] + tall * np.cos(b) * up[0]), k * (c[1] + tall * np.cos(b) * up[1]), k * wide * np.sin(b)) for c, tall, wide, up, _ in rings] for b in a])
                normals = np.array([[(np.cos(b) * up[0] * (abs(lean) < 1) + lean, np.cos(b) * up[1] * (abs(lean) < 1), np.sin(b) * (abs(lean) < 1)) for _, _, _, up, lean in rings] for b in a])
                along = np.array([0.03, 0.22, 0.75, 1.02, 1.38]) if len(rings) == 5 else np.array([0.03, 0.22, 1.02, 1.38])
                m.grid(p, "wool", l, normals=normals, show=np.stack(np.broadcast_arrays(along[None], 0.9 + 0.82 * a[:, None] / PI), 2))
            m.bar(poll, nose, 0.20 * k, "face", "0", 6, 0.11 * k), m.bar(poll, nose, 0.19 * k, "face", "12", 3, 0.12 * k), m.bar(poll if grazing else (0.26 * k, 0.74 * k, 0), nose, 0.20 * k, "face", "3", 2, 0.13 * k)
            m.box(nose[0] - 0.05 * k, nose[0] + 0.05 * k, nose[1] - 0.02, nose[1] + 0.03, nose[2] - 0.05 * k, nose[2] + 0.05 * k, "face", l="0", without="")
            ear = poll + (nose - poll) * 0.30
            for s in (-1, 1):
                m.face([ear + [-0.03 * k, 0.04 * k, s * 0.05 * k], ear + [0.05 * k, 0.05 * k, s * 0.06 * k], ear + [-0.03 * k, 0.08 * k, s * 0.21 * k]][::-s], "face", [(0, 0.4), (0.4, 0.4), (0.2, 0)][::-s], "01")
            for lx, lz in ((-0.32, -0.14), (-0.34, 0.14), (0.27, -0.13), (0.24, 0.14)):
                top, low = np.array((lx, 0.45, lz)) * k, np.array((lx * k + 0.03, 0, lz * k))
                m.bar(top, low, 0.10 * k, "leg", "0", 4, 0.07 * k), m.bar(top, low, 0.10 * k, "leg", "1", 2, 0.06 * k)
                m.face([top - [0.06 * k, 0, 0], low, top + [0.06 * k, 0, 0]], "leg", [(0, 0), (0.1, 0.5), (0.2, 0)], "2")
            # From far off a back, two flanks, breast and tail are enough.
            back, breast = np.array((-0.34, 0.95, 0)) * k, np.array((0.28, 0.93, 0)) * k
            low = [np.array(c) * k for c in ((-0.52, 0.42, 0.24), (0.50, 0.42, 0.20), (0.50, 0.42, -0.20), (-0.52, 0.42, -0.24))]
            n = lambda *c: np.array(c, float)
            m.face([low[0], low[1], breast, back], "wool", [(0.05, 1.45), (1.35, 1.45), (1.0, 0.9), (0.3, 0.9)], "3", [n(-0.4, 0.2, 1), n(0.4, 0.2, 1), n(0.2, 1, 0.1), n(-0.2, 1, 0.1)])
            m.face([low[2], low[3], back, breast], "wool", [(1.35, 0.35), (0.05, 0.35), (0.3, 0.9), (1.0, 0.9)], "3", [n(0.4, 0.2, -1), n(-0.4, 0.2, -1), n(-0.2, 1, -0.1), n(0.2, 1, -0.1)])
            m.face([low[1], low[2], breast], "wool", [(1.35, 1.2), (1.35, 0.6), (1.0, 0.9)], "3", [n(1, 0.3, 0.4), n(1, 0.3, -0.4), n(0.3, 1, 0)])
            m.face([low[3], low[0], back], "wool", [(0.05, 0.6), (0.05, 1.2), (0.3, 0.9)], "3", [n(-1, 0.3, -0.4), n(-1, 0.3, 0.4), n(-0.3, 1, 0)])
    return m


def leaves(s, dark=(36, 41, 27), light=(94, 102, 66), size=0.15, cover=3.2, sky=None):
    """Leaves of hawthorn, hazel and oak, painted one by one: the twigs that reach out last and brightest, over holes that one
    cannot see into. sky: how much light falls on each place, 0 to 1."""
    s.fill(dark, 0.12, 0.8)
    s.times(0.72)
    clump = np.clip(0.5 + 0.42 * s.noise(0.75) + 0.30 * s.noise(0.36), 0, 1)
    if sky is not None:
        clump = clump * (0.45 + 0.55 * sky)
    count = int(cover * s.w * s.h / (size * size * 0.5))
    x, y = s.dice.integers(0, s.nx, count), s.dice.integers(0, s.ny, count)
    out = clump[y, x] + s.dice.normal(size=count) * 0.10
    reach = max(2, int(np.ceil(size * s.px * 0.65)))
    dy, dx = np.mgrid[-reach:reach + 1, -reach:reach + 1]
    kinds = np.array([light, [c * f for c, f in zip(light, (0.80, 0.92, 0.95))], [c * f for c, f in zip(light, (1.18, 1.06, 0.92))], [c * f for c, f in zip(light, (0.92, 0.84, 0.86))]], float)
    for n in np.argsort(out):
        if out[n] < 0.14:
            continue
        turn, big = s.dice.uniform(0, 2 * PI), size * s.px * s.dice.uniform(0.40, 0.66)
        along, across = dx * np.cos(turn) + dy * np.sin(turn), -dx * np.sin(turn) + dy * np.cos(turn)
        mask = np.clip((1 - np.hypot(along / big, across / (0.52 * big))) * big * 0.7 + 0.35, 0, 1)
        rows, cols = np.clip(y[n] + dy, 0, s.ny - 1), (x[n] + dx) % s.nx  # the picture runs on at its sides
        c = kinds[s.dice.choice(4, p=(0.45, 0.25, 0.15, 0.15))] * (0.34 + 0.80 * np.clip(out[n], 0, 1.05)) * s.dice.uniform(0.85, 1.15)
        c = c * (1.0 + 0.20 * np.sign(across) * np.sign(np.sin(turn) + 0.01) - 0.10 * dy / reach)[..., None]
        s.c[rows, cols] += (c - s.c[rows, cols]) * mask[..., None]
        s.up[rows, cols] += (0.10 * out[n] + 0.02 * across / big - s.up[rows, cols]) * mask
    s.put(np.clip(s.noise(1.3) * 0.7 - 0.15, 0, 1), (92, 88, 50), 0.30)
    s.put(np.clip(s.noise(1.6) * 0.7 - 0.15, 0, 1), (44, 60, 40), 0.35)
    s.r[:] = 0.85


def hedge():
    """A bank of earth with a hedge on it, as in the bocage. Pieces join at x = -4 and 4."""
    m = Model("hedge", 512, 74)
    m.repeats, m.deep = True, 0.45

    def bank(s):
        """From the ground on one side over the top to the ground on the other side."""
        edge = np.minimum(s.y, s.h - s.y)
        leaves(s, sky=np.clip((edge - 0.9) / 1.6, 0, 1) * np.ones_like(s.up))
        low = np.clip((1.02 + 0.22 * s.noise(0.6, 50) + 0.12 * s.noise(0.2) - edge) * 4, 0, 1)
        s.put(low, (92, 92, 58), 0.9)
        s.times(1 + low * (0.20 * s.noise(0.05, 0.3) + 0.10 * s.noise(0.2)))
        s.put(low * np.clip(s.rough(0.6, 4), 0, 1), (104, 88, 66), 0.7)
        s.put(np.clip(1 - np.abs(edge - 1.12) / 0.16, 0, 1) * np.clip(0.5 + s.noise(0.4), 0, 1), (30, 32, 22), 0.6)
    m.skin("bank", 8, 6.4, bank, 1.0, True)
    m.skin("crown", 6.0, 2.8, lambda s: leaves(s, (38, 43, 29), (100, 107, 69), 0.16, sky=np.clip(1.35 - s.y / s.h, 0, 1) * np.ones_like(s.up)), 0.8, True)
    m.skin("sprig", 1.2, 0.8, lambda s: leaves(s, (50, 56, 38), (102, 108, 70), 0.15, 5.0, np.ones_like(s.up)), 0.8)
    m.skin("bark", 0.4, 1.6, one((94, 86, 72), 0.14, 0.2), 0.4)

    profile = np.array([(1.0, -0.8), (0.97, 0.15), (0.84, 0.70), (0.97, 1.25), (0.56, 1.82), (0.0, 1.98), (-0.54, 1.84), (-0.98, 1.3), (-0.82, 0.70), (-0.97, 0.15), (-1.0, -0.8)])
    wave = lambda x, a, b: np.sin(x * PI / 4 * a + b)
    far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(profile, axis=0).T))])
    for l, n, rows in (("0", 16, range(11)), ("1", 6, (0, 3, 4, 6, 7, 10)), ("2", 4, (0, 3, 5, 7, 10)), ("3", 1, (0, 3, 7, 10))):
        x = np.linspace(-4, 4, n + 1)
        p, normals = [], []
        for j in rows:
            z, y = profile[j]
            up = max(0, y - 0.5)
            dz = 0.13 * wave(x, 2, j * 1.3) + 0.12 * wave(x, 3, j * 2.1)
            dy = up * (0.15 * wave(x, 2, 0.8 + j * 0.3) + 0.12 * wave(x, 5, j * 0.8))
            p.append(np.stack([x, y + dy, np.clip(z + dz * (y > 0) * np.sign(z + 0.01), -1.02, 1.02)], 1))
            normals.append(np.stack([0.35 * wave(x, 3, j * 1.7), 0.45 + max(0, y) * 0.45 + 0 * x, z * 1.1 + 0 * x], 1))
        p, normals = np.stack(p, 1), np.stack(normals, 1)
        v = far[list(rows)] / far[-1] * 6.35
        m.grid(p[:, ::-1], "bank", l, normals=normals[:, ::-1], show=np.stack(np.broadcast_arrays((x + 4)[:, None], v[::-1][None]), 2))
        if l in "012":  # both ends are closed, in case a piece stands alone
            for i, s in ((0, -1), (n, 1)):
                for j in range(1, len(rows) - 1):
                    q = [p[i, 0], p[i, j], p[i, j + 1]]
                    m.face(q if s < 0 else q[::-1], "sprig", [(0.6, 0.75), (0.1, 0.1), (1.1, 0.1)], l, [(s, 0.4, 0)] * 3)
    # Small trees that nobody has cut for years: middle, length, height and depth of the crown. No two sides are the same.
    trees = ((-2.1, 2.45, 0.08, 1.45, 1.22, 1.08), (1.45, 1.90, -0.10, 1.25, 0.80, 0.98), (3.1, 1.95, 0.12, 0.62, 0.60, 0.6))
    knobs = np.random.default_rng(12).uniform(-1, 1, (3, 12, 7))
    for n, (x, y, z, rx, h, rz) in enumerate(trees):
        m.bar((x - 0.1, 1.2, z), (x, y, z), 0.2, "bark", "0", 3, 0.12)
        for l, k, turns in (("0", 12, (0, 0.17, 0.33, 0.50, 0.66, 0.82)), ("1", 6, (0, 0.23, 0.46, 0.80)), ("2", 5, (0, 0.28, 0.74)), ("3", 4, (0, 0.58))):
            if n == 2 and l != "0":
                continue
            a = np.arange(k + 1) * 2 * PI / k + 0.5 + n
            b = np.array(turns) * PI
            round_ = lambda t: np.sin(t) if t < PI / 2 else 0.35 + 0.65 * np.sin(t)  # below they grow out of the hedge
            knob = lambda i, j: 1 + (0.24 * knobs[n, i % k * (12 // k), j] if l in "012" and j else 0)
            p = np.array([[(x + rx * knob(i, j) * round_(t) * np.sin(a[i]) + (0.22 * rx if j == 0 else 0), y + h * np.cos(t) * knob(i, j) - (0.08 if j == 0 else 0), np.clip(z + rz * knob(i, j) * round_(t) * np.cos(a[i]), -1.15, 1.15)) for j, t in enumerate(b)] for i in range(k + 1)])
            q = (p - [x, y - 0.5 * h, z]) / [rx, h, rz]
            m.grid(p, "crown", l, normals=q)
    dice = np.random.default_rng(5)
    for l, count, size in (("0", 170, 0.42), ("1", 32, 0.70), ("2", 12, 0.90)):  # twigs that reach out and break the outline
        for n in range(count):
            if n % 2 == 0:
                x, y, z, rx, h, rz = trees[(0, 1, 0, 1, 2)[n // 2 % 5] if l == "0" else n // 2 % 2]
                b, up = n * 2.4 + dice.uniform(-0.4, 0.4), dice.uniform(-0.15, 0.80)
                flat = np.sqrt(1 - up * up)
                out = np.array([np.sin(b) * flat, up, np.cos(b) * flat])
                root = np.array([x, y, z]) + out * [rx, h, rz] * 0.80
            else:
                b = dice.uniform(-1.25, 1.25)
                out = np.array([dice.uniform(-0.3, 0.3), np.cos(b), np.sin(b)])
                root = np.array([-3.7 + 7.4 * ((n // 2 + 0.5) / (count // 2)) + dice.uniform(-0.15, 0.15), 1.22 + 0.66 * np.cos(b), 0.82 * np.sin(b)])
            way = out * 0.75 + [0, 0.25, 0] + dice.normal(size=3) * 0.45  # they lie over each other like shingles, tips outwards
            way /= np.linalg.norm(way)
            side = np.cross(out + dice.normal(size=3) * 0.25, way)
            side /= np.linalg.norm(side)
            big = size * dice.uniform(0.8, 1.25)
            q = [root - side * big * 0.62, root + side * big * 0.62, root + way * big * 0.85]
            q = [np.array([np.clip(c[0], -4, 4), c[1], np.clip(c[2], -1.15, 1.15)]) for c in q]
            if np.cross(q[1] - q[0], q[2] - q[0]) @ (out * 0.5 + [0, 1.5, 0]) < 0:  # the front is the side that sees the sky
                q[0], q[1] = q[1], q[0]
            m.face(q, "sprig", [(0.1, 0.8), (1.1, 0.8), (0.6, 0.0)], l, [out * 0.7 + [0, 0.7, 0]] * 3)
    return m


MODELS = {"clock-tower": clock_tower, "water-tower": water_tower, "rampart": rampart, "tower": tower, "gatehouse": gatehouse, "norman-a": norman_a, "norman-b": norman_b, "farmhouse": farmhouse, "windmill": windmill, "keep": keep, "mussel-poles": mussel_poles, "trawler": trawler, "sheep": sheep, "hedge": hedge}

if __name__ == "__main__":
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument("names", nargs="*", default=list(MODELS))
    ask.add_argument("--sheet"), ask.add_argument("--level", type=int, default=1), ask.add_argument("--only-sheet", action="store_true"), ask.add_argument("--measure", action="store_true")
    asked = ask.parse_args()
    if not asked.only_sheet and not asked.measure:
        for one_name in asked.names:
            MODELS[one_name]().write()
        write_import_settings()
    if asked.measure:
        for one_name in asked.names:
            measure(one_name)
    if asked.sheet:
        sheet(asked.names, asked.sheet, asked.level)
