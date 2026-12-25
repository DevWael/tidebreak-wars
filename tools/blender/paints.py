"""Paints what kit.py has baked. The kinds of paint are those of Finish in tools/shapes.py; the ones here know the real edges,
corners and shade of the dense shape, and wear off where a hand or a boot would touch them."""
import numpy as np

import shapes
from make_models import Spot, lines, noise, smooth

BARE = dict(gun=0.5, bolt=0.6, steel=0.5, dark=0.4, brass=0.4, blade=0.2)    # how much brighter an edge gets
PAINTED = {"enamel", "plain", "team", "pale", "shadow", "bolt", "weld"}
SOFT = {"rubber", "tread", "track", "canvas", "rope", "glass", "lens", "blue_glow", "white_lamp", "skin", "wood", "black", "gap"}


def enamel(s, base):
    """Paint on plates: a little uneven, darker where rain runs down, dusty near the ground."""
    colour = np.broadcast_to(np.array(base, float), s.P.shape).copy()
    wall = 1 - np.abs(s.N[1])
    run = smooth(0.50, 0.78, noise(s.P * [1, 0.10, 1], 0.26, 9)) * wall
    cloud = noise(s.P, 1.5, 3) - 0.5
    blot = smooth(0.58, 0.74, noise(s.P, 0.55, 23)) * 0.10
    colour *= (1 + 0.16 * cloud - 0.17 * run - blot)[..., None]
    return colour, 0.50 + 0.25 * noise(s.P, 0.35, 27), 0.05, 0, 0


class Paint(shapes.Finish):
    enamel = staticmethod(lambda s: enamel(s, (0.80, 0.81, 0.82)))
    plain = enamel
    team = staticmethod(lambda s: enamel(s, (0.80, 0.80, 0.80)))
    pale = staticmethod(lambda s: enamel(s, (0.68, 0.69, 0.70)))
    shadow = staticmethod(lambda s: enamel(s, (0.47, 0.48, 0.49)))
    bolt = staticmethod(lambda s: enamel(s, (0.62, 0.63, 0.64)))
    weld = staticmethod(lambda s: enamel(s, (0.70, 0.71, 0.71)))

    @staticmethod
    def gap(s):
        return np.broadcast_to(np.array([0.16, 0.165, 0.17]), s.P.shape), 0.85, 0.0, 0, 0


def cover(model, data, far, larger, density):
    """Colour and detail for every point of the picture. density: points a m."""
    known = data["local"][..., 2] > 0
    spots = np.nonzero(known)
    local = data["local"][spots] - 100.0
    patch = np.round(local[:, 2]).astype(int) - 1
    places, normals = (data["place"][spots] - 100.0) * larger, data["normal"][spots] - 100.0
    normals /= np.maximum(np.linalg.norm(normals, axis=1), 1e-6)[:, None]
    rim, deep, shade, away = 1 - data["edges"][spots][:, 0], 1 - data["edges"][spots][:, 1], data["shade"][spots][:, 0], far[spots]
    count = len(patch)
    colour, rest, bump = np.zeros((count, 3)), np.zeros((count, 3)), np.zeros(count)
    order = np.argsort(patch, kind="stable")
    cuts = np.flatnonzero(np.diff(patch[order])) + 1
    for mine in np.split(order, cuts):
        name, (wide, high) = model.paints[patch[mine[0]]], model.sizes[patch[mine[0]]] * larger
        s = Spot()
        s.P, s.N, s.a, s.b, s.wide, s.high = places[mine], normals[mine].T, local[mine, 0] * larger, local[mine, 1] * larger, wide, high
        s.edge = np.minimum(np.minimum(wide / 2 - np.abs(s.a), s.b), high - s.b).clip(0)
        s.rim, s.deep = rim[mine], deep[mine]
        rgb, rough, metal, glow, lift = getattr(Paint, name)(s)
        rgb = np.array(np.broadcast_to(np.asarray(rgb, float), (len(mine), 3)))
        rough, metal = (np.array(np.broadcast_to(np.asarray(v, float), len(mine))) for v in (rough, metal))
        glow = np.broadcast_to(np.asarray(glow, float), len(mine))
        for mark in model.marks:
            to = s.P / larger - mark["at"]
            across, up, thick = to @ mark["right"], to @ mark["up"], to @ mark["n"]
            inside = (np.abs(across) < mark["wide"] / 2) & (np.abs(up) < mark["height"] / 2) & (np.abs(thick) < mark["depth"]) & (normals[mine] @ mark["n"] > 0.55)
            if inside.any():
                tall, broad = mark["picture"].shape
                i, j = ((0.5 - up / mark["height"]) * tall).clip(0, tall - 1).astype(int), ((across / mark["wide"] + 0.5) * broad).clip(0, broad - 1).astype(int)
                strong = (mark["picture"][i, j] * inside * mark["strong"] * smooth(0.25, 0.40, noise(s.P, 0.12, 8)))[:, None]
                rgb = rgb * (1 - strong) + mark["colour"] * strong
        lit = glow > 0.1
        # Edges catch the light and lose their paint first; corners keep the dirt.
        edge, corner = smooth(0.10, 0.50, s.rim), smooth(0.12, 0.62, s.deep)
        if name not in SOFT:
            grain = noise(s.P, 0.14, 5)
            touched = edge * (0.45 + 0.55 * smooth(0.36, 0.60, grain))
            light = BARE.get(name, 0.22) * np.where(away[mine], 1.35, 1.0)
            rgb = rgb * (1 + light * touched)[:, None]
            chips = smooth(0.35, 0.75, s.rim) * smooth(0.60, 0.68, noise(s.P, 0.09, 15)) * (0.5 if name in BARE else 0.75) * ~away[mine]
            rgb = rgb * (1 - chips[:, None]) + np.array([0.42, 0.43, 0.44]) * chips[:, None]
            metal, rough = np.maximum(metal, 0.6 * chips), rough - 0.12 * touched
        dirt = corner * (0.55 + 0.45 * noise(s.P, 0.3, 29)) * ~lit
        rgb = rgb * (1 - (np.where(away[mine], 0.66, 0.56) * dirt)[:, None]) + np.array([0.30, 0.25, 0.18]) * (0.07 * dirt)[:, None]
        rough = np.minimum(1, rough + 0.2 * dirt)
        soft = 0.24 + 0.84 * np.clip(shade[mine], 0, 1) ** 1.15
        rgb = rgb * np.where(lit, 1.0, soft)[:, None]
        if name in PAINTED:    # the shader knows paint by its brightness
            rgb = np.maximum(rgb, 0.33) if name != "gap" else rgb
        colour[mine] = rgb
        rest[mine], bump[mine] = np.stack([rough, metal, glow], 1), lift
    side = len(known)
    height, piece = np.zeros((side, side)), np.full((side, side), -1)
    height[spots], piece[spots] = bump * density / larger, patch
    slope = []
    for axis in (1, 0):
        before, after = np.roll(height, 1, axis), np.roll(height, -1, axis)
        same = (np.roll(piece, 1, axis) == piece) & (np.roll(piece, -1, axis) == piece)
        slope.append(np.where(same, (after - before) / 2, 0)[spots])
    turned = data["bumps"][spots] * 2 - 1
    turned[:, 2] = np.maximum(turned[:, 2], 0.25)
    turned[:, :2] = turned[:, :2] / turned[:, 2:] - np.stack(slope, 1)
    turned[:, 2] = 1
    turned /= np.linalg.norm(turned, axis=1)[:, None]
    full = np.zeros((side, side, 4)), np.zeros((side, side, 4))
    full[0][spots] = np.concatenate([colour, rest[:, 2:]], 1)
    full[1][spots] = np.concatenate([turned[:, :2] * 0.5 + 0.5, rest[:, :2]], 1)
    return full
