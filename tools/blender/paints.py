"""Paints what kit.py has baked. The kinds of paint are those of Finish in tools/shapes.py; the ones here know the real edges,
corners and shade of the dense shape, and wear off where a hand or a boot would touch them."""
import numpy as np

import shapes
import wear
from kit import MADE
from make_models import Spot, lines, noise, smooth

BARE = dict(gun=0.5, bolt=0.6, steel=0.5, dark=0.4, brass=0.4, blade=0.2)    # how much brighter an edge gets
GROUND = [True]    # stands on the ground
PAINTED = {"armour", "enamel", "plain", "team", "pale", "shadow", "bolt", "weld", "seam", "concrete", "roofing", "deck", "signplate", "signteam"}
SOFT = {"uniform", "strap", "boots", "lip", "visor", "sack", "pane", "lantern", "rubber", "tread", "track", "canvas", "rope", "glass", "lens", "blue_glow", "white_lamp", "skin", "wood", "black", "gap"}


def enamel(s, base):
    """Paint on plates: a little uneven, darker where rain runs down, dusty near the ground."""
    colour = np.broadcast_to(np.array(base, float), s.P.shape).copy()
    wall = 1 - np.abs(s.N[1])
    run = smooth(0.50, 0.78, noise(s.P * [1, 0.10, 1], 0.26, 9)) * wall
    cloud = noise(s.P, 1.5, 3) - 0.5
    blot = smooth(0.58, 0.74, noise(s.P, 0.55, 23)) * 0.05
    colour *= (1 + 0.09 * cloud - 0.14 * run - blot)[..., None]
    if GROUND[0]:    # what the wheels and the rain throw up
        foot = smooth(1.15, 0.15, s.P[..., 1]) * wall * (0.25 + 0.75 * smooth(0.30, 0.70, noise(s.P, 0.45, 19))) * 0.42
        colour = colour * (1 - foot[..., None]) + np.array([0.44, 0.37, 0.27]) * foot[..., None]
    return colour, 0.50 + 0.25 * noise(s.P, 0.35, 27), 0.05, 0, 0


class Paint(shapes.Finish):
    enamel = staticmethod(lambda s: enamel(s, (0.86, 0.87, 0.88)))
    plain = enamel
    team = staticmethod(lambda s: enamel(s, (0.84, 0.84, 0.84)))
    pale = staticmethod(lambda s: enamel(s, (0.68, 0.69, 0.70)))
    shadow = staticmethod(lambda s: enamel(s, (0.47, 0.48, 0.49)))
    bolt = staticmethod(lambda s: enamel(s, (0.62, 0.63, 0.64)))
    weld = staticmethod(lambda s: enamel(s, (0.70, 0.71, 0.71)))

    seam = staticmethod(lambda s: enamel(s, (0.40, 0.41, 0.42)))

    @staticmethod
    def gap(s):
        return np.broadcast_to(np.array([0.16, 0.165, 0.17]), s.P.shape), 0.85, 0.0, 0, 0


def concrete(s):
    """Warm grey, cast in boards, with stains."""
    made = list(shapes.Finish.concrete(s, (0.63, 0.59, 0.52)))
    return made


def roofing(s):
    """Grey sheets on a flat roof, their joints sealed, with dry puddles."""
    colour = np.broadcast_to(np.array([0.70, 0.69, 0.67]), s.P.shape).copy()
    joint = lines(s.P[..., 0], 1.15, 0.03)
    puddle = smooth(0.52, 0.60, noise(s.P, 2.2, 61)) * 0.14
    return colour * (1 - 0.22 * joint - puddle + 0.12 * (noise(s.P, 0.5, 62) - 0.5))[..., None], 0.92, 0.0, 0, 0.012 * joint


def deck(s):
    """Rough paint on the deck of a ship, in a dark tone, with its plates."""
    colour, rough, metal, glow, _ = enamel(s, (0.58, 0.59, 0.60))
    seam = np.maximum(lines(s.P[..., 0], 1.4, 0.03), lines(s.P[..., 2], 2.1, 0.03))
    return colour * (1 - 0.30 * seam)[..., None], 0.95, metal, glow, -0.01 * seam


def orange(s):
    return enamel(s, (0.80, 0.36, 0.08))


def pane(s):
    """A row of windows that mirror the sky."""
    sky = smooth(0.1, 1.0, s.b / np.maximum(s.high, 0.01))
    glint = smooth(0.80, 0.90, np.abs((s.a * 0.8 - s.b) % 1.7 - 0.85) + 0.1) * 0.35
    return np.array([0.075, 0.120, 0.160]) + (0.26 * sky + 0.16 * glint)[..., None] * np.array([0.6, 0.88, 1.0]), 0.22, 0.2, 0, 0


def lantern(s):
    """Warm light behind thick glass."""
    ring = np.abs((s.b / 0.17) % 1 - 0.5) * 2
    return np.array([1.0, 0.80, 0.42]) * (0.75 + 0.25 * ring)[..., None], 0.2, 0.0, 0.55, 0.01 * ring


def cloth(s, base):
    """Strong cloth: folds, and a little dust below the knees."""
    fold = noise(s.P * [1, 0.6, 1], 0.16, 33) - 0.5
    colour = np.array(base) * (1 + 0.34 * fold + 0.10 * (noise(s.P, 0.02, 34, 1) - 0.5))[..., None]
    foot = smooth(0.75, 0.1, s.P[..., 1]) * 0.35 * smooth(0.3, 0.7, noise(s.P, 0.2, 19))
    return colour * (1 - foot[..., None]) + np.array([0.46, 0.39, 0.29]) * foot[..., None], 0.95, 0.0, 0, 0.006 * fold


def plastic(s, base, rough=0.55):
    """Hard plates that soldiers wear."""
    return np.array(base) * (0.95 + 0.10 * noise(s.P, 0.3, 3))[..., None], rough, 0.0, 0, 0


def visor(s):
    return np.array([0.05, 0.09, 0.14]) + 0.5 * (smooth(0.62, 0.72, s.b / np.maximum(s.high, 1e-3)) * smooth(0.95, 0.85, s.b / np.maximum(s.high, 1e-3)))[..., None] * np.array([0.35, 0.55, 0.75]), 0.12, 0.3, 0, 0


WORN = dict(uniform=(cloth, (0.30, 0.38, 0.52)), strap=(cloth, (0.27, 0.27, 0.24)), boots=(cloth, (0.44, 0.33, 0.22)), skin=(plastic, (0.76, 0.56, 0.44), 0.7),
            lip=(plastic, (0.52, 0.32, 0.27), 0.7), armour=(plastic, (0.86, 0.88, 0.90)), gunmetal=(plastic, (0.20, 0.21, 0.22), 0.5))
for _name, (_kind, *_rest) in WORN.items():
    setattr(Paint, _name, staticmethod(lambda s, kind=_kind, rest=_rest: kind(s, *rest)))


def scorched(s):
    """Metal behind an engine: straw, blue and brown from the heat."""
    hot = smooth(1.0, 0.0, s.b / np.maximum(s.high, 0.01) * -1 + 1.0)
    colour = np.array([0.34, 0.31, 0.28]) * (1 - hot)[..., None] + np.array([0.20, 0.17, 0.17]) * hot[..., None]
    return colour * (0.85 + 0.3 * noise(s.P * [3, 1, 0.3], 0.3, 51))[..., None], 0.62, 0.35, 0, 0


def sack(s):
    return np.array([0.66, 0.58, 0.42]) * (0.86 + 0.3 * noise(s.P, 0.3, 33))[..., None] * (0.94 + 0.12 * noise(s.P, 0.03, 34, 1))[..., None], 0.95, 0.0, 0, 0


def green(s):
    return enamel(s, (0.31, 0.35, 0.22))


def panes(s):
    """Windows of a house: dark glass, and somebody is at home."""
    colour, rough, metal, _, lift = pane(s)
    warm = smooth(0.60, 0.0, s.b / np.maximum(s.high, 0.01)) * 0.75
    return colour + warm[..., None] * np.array([0.55, 0.36, 0.13]), rough, metal, 0.45 * warm, lift


for _paint in (visor, scorched, concrete, sack, green, panes, roofing, deck, orange, pane, lantern):
    setattr(Paint, _paint.__name__, staticmethod(_paint))


import weathered  # noqa: E402  (it adds paints to those above)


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
        house = model.told and MADE.get(name, 0) in weathered.CODES
        distant = bool(away[mine[0]])    # a piece is either for near or for far
        rgb, rough, metal, glow, lift = (weathered.NEAR[name] if model.told and name in weathered.NEAR else getattr(Paint, name))(s)
        rgb = np.array(np.broadcast_to(np.asarray(rgb, float), (len(mine), 3)))
        rough, metal = (np.array(np.broadcast_to(np.asarray(v, float), len(mine))) for v in (rough, metal))
        glow = np.broadcast_to(np.asarray(glow, float), len(mine))
        for mark in model.marks:
            if mark.get("on", "") not in name:    # letters for a plate, not for what lies under it
                continue
            to = s.P / larger - mark["at"]
            across, up, thick = to @ mark["right"], to @ mark["up"], to @ mark["n"]
            inside = (np.abs(across) < mark["wide"] / 2) & (np.abs(up) < mark["height"] / 2) & (np.abs(thick) < mark["depth"]) & (normals[mine] @ mark["n"] > 0.55)
            if inside.any():
                tall, broad = mark["picture"].shape
                i, j = ((0.5 - up / mark["height"]) * tall).clip(0, tall - 1).astype(int), ((across / mark["wide"] + 0.5) * broad).clip(0, broad - 1).astype(int)
                strong = (mark["picture"][i, j] * inside * mark["strong"] * (1 if mark.get("whole") else smooth(0.25, 0.40, noise(s.P, 0.12, 8))))[:, None]
                rgb = rgb * (1 - strong) + mark["colour"] * strong
        lit = glow > 0.1
        painted = model.told and name not in MADE
        if painted:
            wall = 1 - np.abs(s.N[1])
            rgb = rgb * (1 + 0.07 * (np.random.default_rng(int(patch[mine[0]]) * 7 + 1).random() - 0.5))    # no two plates come from the same pot
        # Edges catch the light and lose their paint first; corners keep the dirt.
        edge, corner = smooth(0.10, 0.50, s.rim), smooth(0.12, 0.62, s.deep)
        if name not in SOFT:
            grain = noise(s.P, 0.14, 5)
            touched = edge * (0.45 + 0.55 * smooth(0.36, 0.60, grain))
            light = (0.10 if painted else BARE.get(name, 0.22)) * np.where(away[mine], 1.35, 1.0)
            rgb = rgb * (1 + light * touched)[:, None]
            chips = ~painted * smooth(0.35, 0.75, s.rim) * smooth(0.60, 0.68, noise(s.P, 0.09, 15)) * (0.5 if name in BARE else 0.75) * ~away[mine]
            rgb = rgb * (1 - chips[:, None]) + np.array([0.42, 0.43, 0.44]) * chips[:, None]
            metal, rough = np.maximum(metal, 0.6 * chips), rough - 0.12 * touched
        dirt = corner * (0.55 + 0.45 * noise(s.P, 0.3, 29)) * ~lit
        rgb = rgb * (1 - (np.where(away[mine], 0.66, 0.56) * dirt)[:, None]) + np.array([0.30, 0.25, 0.18]) * (0.07 * dirt)[:, None]
        rough = np.minimum(1, rough + 0.2 * dirt)
        soft = np.where(away[mine], 0.34, 0.26) + np.where(away[mine], 0.74, 0.82) * np.clip(shade[mine], 0, 1) ** np.where(away[mine], 1.15, getattr(model, "shady", 1.15))    # shady: a man shows more shade under helmet, belt and arms
        rgb = rgb * np.where(lit, 1.0, soft)[:, None]
        if name in PAINTED:    # the shader knows paint by its brightness
            rgb = np.maximum(rgb, 0.33) if name != "gap" else rgb
        if painted:
            # Rust runs down from what is screwed on and from the upper edge, soot and oil gather in corners.
            below = smooth(1.1, 0.0, s.high - s.b) * 0.8 + 0.2
            more = getattr(model, "weary", 1.0)
            cloud = 0.3 if getattr(model, "stood", False) else 1.0    # on the large walls of a house broad noise looks like fog
            streak = smooth(0.60 - 0.05 * (more - 1), 0.74, noise(s.P * [1, 0.05, 1], 0.075, 171)) * smooth(0.45, 0.62, noise(s.P * [1, 0.4, 1], 0.7, 172)) * wall * below * ~lit
            seep = smooth(0.30, 0.80, s.deep) * smooth(0.46, 0.66, noise(s.P, 0.22, 173)) * ~lit
            # Grey water runs over all of it, and what lies flat keeps rings where puddles dried.
            grey = 0.24 * more * smooth(0.48, 0.70, noise(s.P * [1, 0.07, 1], 0.13, 177)) * wall * (0.35 + 0.65 * below) + cloud * 0.17 * smooth(0.50, 0.72, noise(s.P, 0.9, 178)) + cloud * 0.16 * smooth(0.05, 0.0, np.abs(noise(s.P, 0.7, 179) - 0.52)) * (1 - wall)
            rgb = rgb * (1 - grey * ~lit * (0.6 if name == "team" else 1.0))[:, None] * (1 - grey[:, None] * np.array([0.0, 0.05, 0.12]))
            rgb = rgb * (1 - 0.52 * streak)[:, None] + np.array([0.30, 0.170, 0.085]) * (0.52 * streak)[:, None]
            rgb = rgb * (1 - 0.55 * seep)[:, None] + np.array([0.21, 0.120, 0.062]) * (0.55 * seep)[:, None]
            weary = getattr(model, "weary", 1.0)    # large clean plates ask for more
            worn = weary * 0.95 * smooth(0.05 / weary, 0.42 / weary, s.rim) * (0.40 + 0.60 * smooth(0.38, 0.62, noise(s.P, 0.24, 174))) + cloud * 0.26 * weary * smooth(0.50 - 0.06 * (weary - 1), 0.70, noise(s.P, 0.8, 175)) + 0.55 * (weary - 1) * smooth(0.60, 0.72, noise(s.P * [6, 6, 0.5], 0.5, 180))
            for spot, radius, much in model.trodden:
                worn = worn + much * smooth(1.0, 0.25, np.linalg.norm(s.P / larger - spot, axis=1) / radius + 0.5 * (noise(s.P, 0.16, 176) - 0.5))
            metal = np.clip(worn, 0, 1) * (0.55 if getattr(model, "stood", False) else 1.0)    # nobody climbs over a house all day
        if model.told and (house or painted) and getattr(model, "stood", False):
            rgb, off = weathered.weather(model, s, rgb, metal, lit, larger, distant, name.endswith("team"))
            if house: metal = off
        if getattr(model, "worn", None) and not painted:    # wear.py: only for models that ask for it
            rgb, rough, metal = wear.put_on(model, s, name, rgb, rough, metal, lit, name in SOFT)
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
