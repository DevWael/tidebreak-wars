"""The large buildings of NATO: white cast walls with buttresses, domes and round towers, light-blue glass, and roofs one can look down into."""
import numpy as np

import details as d
import paints
import yard as y_
from houses import aircon
from kit import Forge
from make_models import lattice, lines, noise, smooth
from make_models import unit as unit_
from PIL import Image, ImageDraw, ImageFont
from shapes import FONT

UP = [0, 1, 0]


# ---- Paints of their own ----

def lead(s):
    """A flat roof in broad grey sheets, with dry puddles. Darker than the walls, so that the parapets stand out."""
    joint = np.maximum(lines(s.P[..., 0], 2.4, 0.07), lines(s.P[..., 2], 2.4, 0.07))
    sheet = lattice(np.stack([np.floor(s.P[..., 0] / 2.4 + 0.5), s.b * 0, np.floor(s.P[..., 2] / 2.4 + 0.5)], -1), 52)
    puddle = smooth(0.52, 0.60, noise(s.P, 2.6, 61)) * 0.13
    return np.array([0.52, 0.54, 0.57]) * (1 - 0.22 * joint - puddle + 0.12 * (sheet - 0.5) + 0.10 * (noise(s.P, 0.5, 62) - 0.5))[..., None], 0.92, 0.0, 0, 0.012 * joint


def apron(s):
    """The ground around a house: light concrete in large slabs, with tyre marks."""
    joint = np.maximum(lines(s.P[..., 0], 3.0, 0.07), lines(s.P[..., 2], 3.0, 0.07)) * (s.N[1] > 0.5)
    slab = lattice(np.stack([np.floor(s.P[..., 0] / 3 + 0.5), s.b * 0, np.floor(s.P[..., 2] / 3 + 0.5)], -1), 53)
    stain = smooth(0.56, 0.72, noise(s.P, 1.7, 41)) * 0.16
    return np.array([0.62, 0.60, 0.555]) * (0.94 + 0.12 * slab - 0.34 * joint - stain + 0.12 * (noise(s.P, 0.6, 13) - 0.5))[..., None], 0.93, 0.0, 0, -0.02 * joint


def aqua(s):
    """Light-blue glass in white bars, a little light behind it."""
    across, up = s.a / 0.9, s.b / 0.95
    bar = np.maximum(lines(s.a, 0.9, 0.10), lines(s.b - s.high / 2, max(0.8, s.high / 2.01), 0.09))
    bar = np.maximum(bar, 1 - smooth(0.05, 0.09, s.edge))
    tone = lattice(np.stack([np.floor(across + 0.5), s.b * 0, np.floor(up)], -1), 54)
    rise = s.b / np.maximum(s.high, 0.01)
    glass = np.array([0.14, 0.42, 0.58]) * (0.62 + 0.45 * rise + 0.32 * tone)[..., None]
    return glass * (1 - bar[..., None]) + np.array([0.72, 0.75, 0.78]) * bar[..., None], 0.25 + 0.4 * bar, 0.1, 0.17 * (1 - bar), 0.015 * bar


def homely(s):
    """Windows in a row. Behind most of them there is warm light."""
    cell = np.floor(s.a / 0.8 + 0.5)
    lit = lattice(np.stack([cell, np.floor(s.P[..., 1] / 2.5), np.floor((s.P[..., 0] + s.P[..., 2]) / 4)], -1), 55) > 0.36
    bar = np.maximum(lines(s.a + 0.4, 0.8, 0.09), 1 - smooth(0.04, 0.07, s.edge))
    warm, cold = np.array([1.0, 0.66, 0.22]), np.array([0.13, 0.30, 0.42])
    colour = np.where(lit[..., None], warm, cold) * (0.75 + 0.35 * s.b / np.maximum(s.high, 0.01))[..., None]
    return colour * (1 - bar[..., None]) + 0.10 * bar[..., None], 0.3, 0.1, np.where(lit, 0.38, 0.0) * (1 - bar), 0.01 * bar


def beam(s):
    """Clear white light along a line."""
    return np.array([0.70, 0.90, 1.0]) * np.ones(s.P.shape), 0.3, 0.0, 0.55, 0


def pad(s):
    """A landing pad seen from above: a white ring and an H on dark ground."""
    x, z = s.P[..., 0] - PAD[0], s.P[..., 2] - PAD[1]
    r = np.hypot(x, z)
    ring = smooth(0.17, 0.12, np.abs(r - PAD[2] * 0.80))
    h = np.maximum((np.abs(np.abs(x) - 0.62) < 0.20) * (np.abs(z) < 1.05), (np.abs(z) < 0.19) * (np.abs(x) < 0.7))
    white = np.maximum(ring, h) * (0.82 + 0.18 * smooth(0.3, 0.5, noise(s.P, 0.3, 8)))
    return (np.array([0.35, 0.36, 0.38]) * (0.9 + 0.2 * noise(s.P, 0.7, 9))[..., None]) * (1 - white[..., None]) + 0.88 * white[..., None], 0.9, 0.0, 0, 0


def stripes(s):
    """Yellow and black, broad enough to be seen from the field."""
    bar = smooth(0.47, 0.53, np.abs(((s.P[..., 0] + s.P[..., 1] + s.P[..., 2]) / 1.5) % 1 - 0.5) * 2)
    return np.array([0.80, 0.56, 0.06]) * bar[..., None] + 0.06 * (1 - bar[..., None]), 0.6, 0.1, 0, 0


def quay(s):
    """The top of a quay: grey concrete in large slabs, with rust and water stains."""
    colour, rough, metal, glow, lift = apron(s)
    return np.asarray(colour) * np.array([0.84, 0.87, 0.90]), rough, metal, glow, lift


def plasma(s):
    """What burns in a fusion reactor, behind thick glass."""
    wave = noise(s.P * [1, 2.5, 1], 0.7, 71)
    return np.array([0.12, 0.62, 0.95]) * (0.55 + 0.75 * wave)[..., None] + np.array([0.5, 0.36, 0.05]) * smooth(0.62, 0.80, wave)[..., None], 0.2, 0.0, 0.50, 0


def magma(s):
    """Hot brine and stone in a vent: a dark crust with bright cracks."""
    n = np.abs(noise(s.P, 1.1, 72) - 0.5) * 2
    hot = smooth(0.13, 0.02, n)[..., None]
    return np.array([0.25, 0.03, 0.0]) * (1 - hot) + np.array([1.0, 0.36, 0.02]) * hot, 0.6, 0.0, 0.12 + 0.60 * hot[..., 0], 0    # the crust is dark, because the shader washes light ground with the colour of the country


def workshop(s):
    """What is seen through the open gate of a hall: dark, with rows of warm lamps."""
    lamp = smooth(0.30, 0.18, np.abs((s.a / 1.7) % 1 - 0.5)) * smooth(0.10, 0.05, np.abs(s.b / np.maximum(s.high, 0.01) - 0.80))
    low = smooth(0.85, 0.0, s.b / np.maximum(s.high, 0.01)) * 0.16
    return np.array([1.0, 0.70, 0.30]) * (0.04 + low + lamp)[..., None], 0.8, 0.0, 0.12 + 0.5 * lamp, 0


def steelframe(s):
    """Grey-blue beams with a joint now and then."""
    colour, *rest = paints.enamel(s, (0.78, 0.83, 0.88))
    return colour, *rest


def plateteam(s):
    """The plates of the dome: each was painted on another day."""
    colour, *rest = paints.Paint.team(s)
    turn, up = np.arctan2(s.P[..., 2], s.P[..., 0]) / (np.pi / 4), s.b / max(float(s.high), 0.01) * 4
    own = lattice(np.stack([np.floor(turn), np.floor(up), turn * 0], -1), 95)
    return colour * (0.80 + 0.30 * own)[..., None], *rest


def hall(s):
    """A hall behind a front of glass: a gallery, lamps in rows, desks with screens, people, and a map of the sea on the wall behind."""
    u, v = s.a, s.b / np.maximum(s.high, 0.01)
    colour = np.zeros(s.P.shape) + np.array([0.62, 0.52, 0.36]) * (0.75 + 0.5 * v)[..., None]
    lamp = smooth(0.42, 0.30, np.abs((u / 0.95) % 1 - 0.5) * 2) * (np.abs(v - 0.93) < 0.025) + smooth(0.42, 0.30, np.abs((u / 0.95) % 1 - 0.5) * 2) * (np.abs(v - 0.46) < 0.018)
    floor_, gallery = v < 0.07, np.abs(v - 0.52) < 0.022
    rail = (np.abs(v - 0.645) < 0.008) | ((np.abs((u / 0.22) % 1 - 0.5) > 0.44) & (v > 0.54) & (v < 0.65))
    chart = (np.abs(u - 0.35) < 1.05) & (v > 0.60) & (v < 0.86)
    desk = (np.abs((u / 1.25) % 1 - 0.5) < 0.36) & (v > 0.07) & (v < 0.20)
    screen = (np.abs((u / 1.25) % 1 - 0.5) < 0.17) & (v > 0.215) & (v < 0.30)
    who = np.floor(u / 0.83)
    man = lattice(np.stack([who, who * 0, who * 0], -1), 57) > 0.45
    x = (u / 0.83) % 1 - 0.5
    body = man & (np.abs(x) < 0.12) & (v > 0.07) & (v < 0.31) | man & (np.hypot(x * 0.83, (v - 0.355) * s.high) < 0.10)
    glow = np.full(u.shape, 0.26) * (0.7 + 0.6 * v)
    for where, paint, light in ((floor_ | gallery, (0.16, 0.13, 0.10), 0.05), (rail, (0.10, 0.10, 0.10), 0.02), (chart, (0.10, 0.36, 0.52), 0.32), (desk, (0.14, 0.11, 0.09), 0.03), (body, (0.09, 0.12, 0.17), 0.02), (screen, (0.35, 0.80, 0.95), 0.42)):
        colour, glow = np.where(where[..., None], np.array(paint), colour), np.where(where, light, glow)
    colour, glow = colour * (1 - lamp[..., None]) + np.array([1.0, 0.86, 0.60]) * lamp[..., None], glow + 0.45 * lamp
    sky = smooth(0.72, 0.86, np.abs(((u * 0.8 - s.b) / 3.1) % 1 - 0.5) + 0.42) * 0.14    # and what the glass mirrors
    return colour + sky[..., None] * np.array([0.6, 0.85, 1.0]), 0.12, 0.1, glow, 0


PAD = (-9.2, 9.2, 2.85)
for _paint in (lead, apron, aqua, homely, beam, pad, stripes, quay, plasma, magma, workshop, steelframe, plateteam, hall):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"lead", "apron", "pad", "quay"}
paints.SOFT |= {"aqua", "homely", "beam", "pad", "plasma", "magma", "workshop", "hall"}


# ---- Shapes that come again ----

def words(text):
    """A picture of words, for m.write."""
    font = ImageFont.truetype(str(FONT / "BarlowCondensed-Bold.ttf"), 96)
    box = font.getbbox(text)
    image = Image.new("L", (box[2] - box[0] + 8, box[3] - box[1] + 8))
    ImageDraw.Draw(image).text((4 - box[0], 4 - box[1]), text, 255, font)
    return np.asarray(image, float) / 255


def cut(x0, x1, z0, z1, *corners):
    """A rectangle with cut corners, against the clock from above: front right, back right, back left, front left."""
    a, b, c, e = corners if len(corners) == 4 else corners * 4
    return [(x1, z1 - a), (x1, z0 + b), (x1 - b, z0), (x0 + c, z0), (x0, z0 + c), (x0, z1 - e), (x0 + e, z1), (x1 - a, z1)]


def inset(outline, by):
    """The same outline, this far inwards. Every side stays parallel."""
    p, out = np.asarray(outline, float), []
    for n in range(len(p)):
        a, b, c = p[n - 1], p[n], p[(n + 1) % len(p)]
        u, v = (b - a) / np.linalg.norm(b - a), (c - b) / np.linalg.norm(c - b)
        m, k = np.array([u[1], -u[0]]), np.array([v[1], -v[0]])    # inwards
        out.append(b + (m + k) * by / (1 + m @ k))
    return [tuple(q) for q in out]


def rim(m, outline, thick, y0, y1, floor, material="enamel", top=None, inner=None, bevel=0.05, lean=0.0):
    """A wall around something that is open above: its outside from y0 to y1, its top, and its inside down to floor."""
    top_out, low_in = inset(outline, lean), inset(outline, thick + lean)
    count, faces, names = len(outline), [], []
    at = lambda p, y: [p[0], y, p[1]]
    for a in range(count):
        b = (a + 1) % count
        faces += [[at(outline[a], y0), at(outline[b], y0), at(top_out[b], y1), at(top_out[a], y1)],
                  [at(top_out[a], y1), at(top_out[b], y1), at(low_in[b], y1), at(low_in[a], y1)],
                  [at(low_in[b], floor), at(low_in[a], floor), at(low_in[a], y1), at(low_in[b], y1)]]
        names += [material, top or material, inner or material]
    m.solid(faces, names, bevel)
    return low_in


def level(m, outline, y, material):
    m.face([[x, y, z] for x, z in outline], material)


def big(m, base, profile, material, sides, cap=None, keep=None, last=None):
    """A large round thing. keep: which points of its outline are left on level 2, last: on level 3. An empty last leaves it out there."""
    paints_ = material if isinstance(material, list) else [material] * (len(profile) - 1)
    keep = list(range(len(profile))) if keep is None else [k % len(profile) for k in keep]
    last = keep if last is None else [k % len(profile) for k in last]
    with m.only(0, 1):
        m.lathe(base, profile, material, sides, cap)
    small = getattr(m, "small", False)    # a turret is so small on the field that a match shows its last level
    for one, some, count in ((2, keep, sides * getattr(m, "rounder", 1.2)), (3, keep if small and last else last, sides * (0.85 if small else 0.55))):
        if some and (not m._levels or m._levels[0] <= one <= m._levels[1]):
            with m.only(one, one), m.whole():    # level 2 must not hide level 3 while the tool looks for what nobody can see
                m.lathe(base, [profile[k] for k in some], [paints_[min(b, len(paints_)) - 1] for b in some[1:]], int(count), cap)


def ribs(m, x, y, z, bow, count, wide=0.42, high=0.12, material="enamel", start=0.0, name="dome rib", far=(0, 2, 4, -1)):
    """Broad ribs over a dome. bow: its outline as (radius, height)."""
    bow = np.asarray(bow, float)
    way = np.gradient(bow, axis=0)
    out = np.stack([way[:, 1], -way[:, 0]], 1) / np.linalg.norm(way, axis=1)[:, None]
    for t in start + np.arange(count) * 2 * np.pi / count:
        c, s = np.cos(t), np.sin(t)
        rows = []
        for (r, h), n in zip(bow, out):
            w = min(wide, r * 0.8) / 2
            at = lambda side, up: [x + (r + n[0] * up) * c - side * s, y + h + n[1] * up, z + (r + n[0] * up) * s + side * c]
            rows.append([at(w, -0.05), at(w * 0.8, high), at(-w * 0.8, high), at(-w, -0.05)])
        with m.same(name):
            m.sheet(rows, material, False, 30, coarse=([k % len(bow) for k in far], range(4)))


def buttress(m, foot, way, wide, y0, y1, deep, top=0.35, material="enamel", name=None, bevel=0.06):
    """A pillar that leans on a wall. foot: where it meets the wall, way: out of the wall, deep: how far it stands out below, top: above."""
    way = np.asarray(way, float) / np.linalg.norm(way)
    side = np.array([-way[1], way[0]]) * wide / 2
    f = np.asarray(foot, float)
    p = lambda s, o, y: [f[0] + side[0] * s + way[0] * o, y, f[1] + side[1] * s + way[1] * o]
    back = -0.15
    step = y0 + (y1 - y0) * 0.86
    left = [p(1, back, y0), p(1, deep, y0), p(1, top, step), p(1, top * 0.55, y1), p(1, back, y1)]
    right = [p(-1, back, y0), p(-1, deep, y0), p(-1, top, step), p(-1, top * 0.55, y1), p(-1, back, y1)]
    faces = [left[::-1], right, [right[4], right[3], left[3], left[4]]] + [[left[k], right[k], right[k + 1], left[k + 1]][::-1] for k in (1, 2)]
    # The order of the corners depends on which way it looks, so it is found out and not thought out.
    middle = np.mean(left + right, 0)
    good = []
    for q in faces:
        q = np.asarray(q, float)
        n = np.cross(q[1] - q[0], q[2] - q[0])
        good.append(q if n @ (q.mean(0) - middle) > 0 else q[::-1])
    if name:
        with m.same(name):
            m.solid(good, material, bevel)
    else:
        m.solid(good, material, bevel)


def fan(m, x, y, z, radius, high=0.35, name="fan", ring="enamel", part=0, blade="steel"):
    """A round shaft in a roof with a large fan in it. part 3: it turns."""
    r = radius
    with m.same(f"{name} {radius} {part}"):
        big(m, [x, y, z], [(r * 1.22, 0), (r * 1.20, high), (r, high), (r, 0.03)], [ring, ring, "dark"], 20, "black", last=())
        if not m._levels:
            with m.only(3, 3), m.whole():
                m.lathe([x, y, z], [(r * 1.2, 0), (r * 1.2, high)], ring, 10, cap="dark")
        before, m.part = m.part, part or m.part
        for t in np.linspace(0, 2 * np.pi, 6)[:-1]:
            p, q = np.array([np.cos(t), 0, np.sin(t)]), np.array([np.cos(t + 0.62), 0, np.sin(t + 0.62)])
            c = np.array([x, y + high * 0.45, z])
            with m.only(0, 2), m.whole():
                m.face([c + q * r * 0.16, c + q * r * 0.93, c + p * r * 0.93 + [0, high * 0.3, 0], c + p * r * 0.16 + [0, high * 0.3, 0]], blade)
        with m.only(0, 2), m.whole():
            m.lathe([x, y + high * 0.35, z], [(r * 0.24, 0), (r * 0.24, high * 0.7)], "enamel", 10, cap="enamel")
        m.part = before


def skylight(m, x, y, z, wide, deep, high=0.75, turned=0.0, name="skylight"):
    """A long roof of glass on a curb, with its ridge along z."""
    m.place(x, y, z, turned)
    w, l, c = wide / 2, deep / 2, 0.28
    with m.only(0, 2), m.same(f"{name} {wide} {deep}"):
        m.box([0, c / 2, 0], [wide + 0.3, c, deep + 0.3], "enamel", bevel=0.04)
        a, b, r = [-w, c, l], [w, c, l], [0, c + high, l]
        e, f, g = [-w, c, -l], [w, c, -l], [0, c + high, -l]
        m.face([b, f, g, r], "aqua"), m.face([e, a, r, g], "aqua"), m.face([a, b, r], "enamel"), m.face([f, e, g], "enamel")
        with m.only(0, 2):
            m.box([0, c + high, 0], [0.20, 0.12, deep + 0.2], "enamel", bevel=0.03)
    m.place()


def window(m, wall, a, b, material="homely", rim_=0.09, hood=None):
    """A window in a wall of four corners. Its glass lies deep in a frame that throws a shade, with a sill, and a hood if wanted."""
    p = [d.on(wall, u, v, 0.03) for u, v in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    normal = np.cross(p[1] - p[0], p[3] - p[0])
    normal /= np.linalg.norm(normal)
    with m.only(0, 2):
        m.face(p, material)
    along, up = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]), (p[3] - p[0]) / np.linalg.norm(p[3] - p[0])
    t, out = rim_ * 2.0, normal * rim_ * 3.4
    corners = [p[0] - along * t - up * t, p[1] + along * t - up * t, p[2] + along * t + up * t, p[3] - along * t + up * t]
    with m.only(0, 2):
        m.solid([q for k in range(4) for q in ([corners[k], corners[(k + 1) % 4], corners[(k + 1) % 4] + out, corners[k] + out], [corners[k] + out, corners[(k + 1) % 4] + out, p[(k + 1) % 4] + out, p[k] + out], [p[k] + out, p[(k + 1) % 4] + out, p[(k + 1) % 4], p[k]])], "enamel", 0.02)
    with m.only(0, 1):
        q = [p[0] - along * t * 1.7 - up * t * 1.05, p[1] + along * t * 1.7 - up * t * 1.05]
        m.solid([[q[0] + out * 1.5 - up * 0.08, q[1] + out * 1.5 - up * 0.08, q[1] + out * 1.5 + up * 0.03, q[0] + out * 1.5 + up * 0.03], [q[0] + out * 1.5 + up * 0.03, q[1] + out * 1.5 + up * 0.03, q[1] + up * 0.05, q[0] + up * 0.05], [q[1] + out * 1.5 - up * 0.08, q[0] + out * 1.5 - up * 0.08, q[0] - up * 0.08, q[1] - up * 0.08]], "steelframe")
    if hood:
        along = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]) * 0.2
        u, v = p[3] - along + [0, 0.12, 0], p[2] + along + [0, 0.12, 0]
        o = normal * 0.80
        with m.only(0, 2):
            m.solid([[u + o - [0, 0.16, 0], v + o - [0, 0.16, 0], v + [0, 0.04, 0], u + [0, 0.04, 0]], [u + o - [0, 0.26, 0], v + o - [0, 0.26, 0], v + o - [0, 0.16, 0], u + o - [0, 0.16, 0]]], hood)


def sides(outline, y0, y1, high=None):
    """The walls of an outline as pieces with four corners."""
    high = high or outline
    return [[[outline[a][0], y0, outline[a][1]], [outline[b][0], y0, outline[b][1]], [high[b][0], y1, high[b][1]], [high[a][0], y1, high[a][1]]] for a, b in ((n, (n + 1) % len(outline)) for n in range(len(outline)))]


def joints(m, walls, step=2.4, up=(0.5,)):
    """Joints between the plates of cast walls, with the holes of the moulds. Only light and shade."""
    for wall in walls:
        w = np.asarray(wall, float)
        normal, long = np.cross(w[1] - w[0], w[3] - w[0]), np.linalg.norm(w[1] - w[0])
        count = max(1, int(round(long / step)))
        for v in up:
            m.gap([d.on(wall, 0.01, v), d.on(wall, 0.99, v)], normal, 0.07, "seam")
        for n in range(count):
            if n:
                m.gap([d.on(wall, n / count, 0.05), d.on(wall, n / count, 0.95)], normal, 0.07, "seam")
            m.bolts([d.on(wall, (n + u) / count, v) for u in (0.2, 0.8) for v in (0.22, 0.78)], normal, 0.06, "gun", 0.2)


def tank(m, x, y, z, radius, high, material="enamel", roof="team", name="tank"):
    """A standing tank with a domed roof and two hoops."""
    with m.same(f"{name} {radius} {high}"):
        big(m, [x, y, z], [(radius, 0), (radius, high)], material, 18)
        big(m, [x, y + high, z], [(radius * 1.04, -0.12), (radius * 1.04, 0.06), (radius * 0.85, radius * 0.24), (radius * 0.45, radius * 0.40), (0.01, radius * 0.45)], roof, 18, None, (0, 2, 4), (0, 4))
        with m.baked():
            for t in (high * 0.22, high * 0.62):
                m.lathe([x, y + t, z], [(radius, 0), (radius + 0.06, 0.03), (radius + 0.06, 0.25), (radius, 0.28)], "shadow", 24)


def lamp_post(m, x, y, z, high=1.0):
    with m.only(0, 2), m.same(f"lamp post {high}"):
        m.lathe([x, y, z], [(0.20, 0), (0.12, 0.12), (0.10, high)], "gun", 8)
        m.lathe([x, y + high, z], [(0.17, 0), (0.17, 0.26), (0.02, 0.36)], ["beam", "gun"], 8)


# ---- Harbour Command ----

def command():
    """NATO's Harbour Command: a great blue dome on a ring of glass, over a white house with eight sides. Behind it stands the tower of the harbour master, and a radar turns on it."""
    m = Forge(2048, 91)
    m.rounder = 0.92
    m.told, m.stood, m.foot, m.clean, m.gain = True, True, 0.6, 0.15, 1.10
    # The ground, with a step around it and a drive to the gate.
    base = cut(-12.95, 12.95, -12.95, 12.95, 3.0, 3.0, 3.0, 4.2)
    m.slab(base, 0, 0.6, "apron", "apron", inset=0.012, bevel=0.07)
    m.box([0, 0.70, 11.45], [5.6, 0.22, 2.9], "concrete", bevel=0.05)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([s * 2.75, 0.84, 11.5], [0.34, 0.5, 2.8], "enamel", bevel=0.04)
            m.face([[s * 2.75 - 0.16, 1.095, 12.88], [s * 2.75 + 0.16, 1.095, 12.88], [s * 2.75 + 0.16, 1.095, 10.12], [s * 2.75 - 0.16, 1.095, 10.12]], "hazard")
    # The landing pad.
    with m.only(0, 2):
        m.lathe([PAD[0], 0.5, PAD[1]], [(PAD[2], 0), (PAD[2] - 0.06, 0.20)], "concrete", 28)
    m.disc([PAD[0], 0.71, PAD[1]], UP, PAD[2] - 0.06, "pad", 28)
    # The house: a plinth, walls that lean in a little, a broad band in the colour of the side, and a parapet around a sunken roof.
    body = cut(-9.5, 9.5, -9.3, 9.6, 5.2, 3.6, 3.6, 5.2)
    upper, roof = inset(body, 0.25), 4.75
    with m.only(0, 2):
        m.solid(sides(inset(body, -0.22), 0.6, 1.25, inset(body, -0.10)) + [[[x, 1.25, z] for x, z in inset(body, -0.10)]], "shadow", 0.04)
    walls = sides(body, 1.2, 4.9, upper)
    m.solid(walls, "cast", 0.05)
    rim(m, inset(body, -0.05), 0.95, 4.72, 5.35, 5.30, "team", "team", "team", 0.06)
    inside = rim(m, inset(body, 0.55), 0.42, 5.2, 5.95, roof, "enamel", "enamel", "enamel", 0.06)
    level(m, inside, roof, "lead")
    # Buttresses: large ones that climb over the parapet.
    for x in (-4.1, 4.1):
        buttress(m, (x, 9.45), (0, 1), 0.75, 0.6, 6.25, 1.15, 0.55, "cast", name="front pillar")
    for s in (-1, 1):
        for z in (4.0, 0.9, -2.2, -5.3):
            buttress(m, (s * 9.4, z), (s, 0), 0.70, 0.6, 6.2, 1.45, 0.50, "cast", name=f"side pillar {s}")
    for x in (-5.4, -1.8, 1.8):
        buttress(m, (x, -9.2), (0, -1), 0.70, 0.6, 6.2, 1.45, 0.50, "cast", name="back pillar")
    # Between them roofs of glass over the offices on both sides.
    for s in (-1, 1):
        for z in (2.45, -0.65, -3.75):
            a, b = (z + 1.2, z - 1.2) if s > 0 else (z - 1.2, z + 1.2)
            with m.same(f"office {s}"):
                x0, x1 = s * 10.75, s * 9.40
                m.face([[x0, 0.6, a], [x0, 0.6, b], [x0, 2.2, b], [x0, 2.2, a]], "homely")
                m.face([[x0, 2.2, a], [x0, 2.2, b], [x1, 3.6, b], [x1, 3.6, a]], "aqua")
                m.box([s * 10.78, 2.2, z], [0.16, 0.18, 2.4], "enamel")
    # Windows in the walls that stand aslant, louvres behind.
    joints(m, walls)
    for wall in (walls[1], walls[3]):
        for t in (0.16, 0.56):
            window(m, wall, (t, t + 0.28), (0.42, 0.78), hood="team")
    for a in ((0.24, 0.42), (0.56, 0.74)):
        d.louvres(m, walls[2], a, (0.25, 0.70), 8, 0.10, "pale", 0.08)
    # The gate in its portal, and its broad roof.
    for s in (-1, 1):
        m.box([s * 2.55, 2.55, 10.05], [0.9, 3.9, 1.3], "cast", bevel=0.07)
    m.box([0, 4.35, 10.05], [6.0, 0.75, 1.3], "cast", bevel=0.07)
    m.face([[-2.12, 0.8, 9.72], [2.12, 0.8, 9.72], [2.12, 4.0, 9.72], [-2.12, 4.0, 9.72]], "black")
    m.box([0, 3.94, 10.35], [4.0, 0.12, 0.2], "beam", bottom=True)
    m.part = 1
    m.solid([[[-2.1, 0.97, 10.12], [2.1, 0.97, 10.12], [2.1, 3.93, 10.12], [-2.1, 3.93, 10.12]], [[2.1, 0.97, 9.87], [-2.1, 0.97, 9.87], [-2.1, 3.93, 9.87], [2.1, 3.93, 9.87]], [[-2.1, 3.93, 10.12], [2.1, 3.93, 10.12], [2.1, 3.93, 9.87], [-2.1, 3.93, 9.87]]], "shadow")
    with m.baked():
        for x in np.arange(-1.8, 1.9, 0.6):
            m.box([x, 2.45, 10.13], [0.46, 2.7, 0.06], "pale", bevel=0.02)
        m.box([0, 1.12, 10.14], [4.15, 0.22, 0.08], "yellow")
    m.part = 0
    canopy = [[-3.35, 4.45, 12.85], [3.35, 4.45, 12.85], [3.35, 4.95, 10.0], [-3.35, 4.95, 10.0]]
    low = [[x, y - 0.32, z] for x, y, z in canopy]
    m.solid([canopy, [low[0], low[1], canopy[1], canopy[0]], [low[1], low[2], canopy[2], canopy[1]], [low[3], low[0], canopy[0], canopy[3]], low[::-1]], ["team", "enamel", "enamel", "enamel", "pale"], 0.05)
    with m.only(0, 2):
        for s in (-1, 1):
            a, b = s * 3.15 - 0.17, s * 3.15 + 0.17    # a kerb that follows the slope of the roof
            q = lambda x, z, up: [x, 4.45 + (12.85 - z) * 0.5 / 2.85 + up, z]
            m.solid(y_.outwards([[q(x, 12.9, -0.2), q(x, 10.0, -0.2), q(x, 10.0, 0.16), q(x, 12.9, 0.16)] for x in (a, b)] + [[q(a, z, -0.2), q(b, z, -0.2), q(b, z, 0.16), q(a, z, 0.16)] for z in (12.9, 10.0)] + [[q(a, 12.9, up), q(b, 12.9, up), q(b, 10.0, up), q(a, 10.0, up)] for up in (-0.2, 0.16)]), "enamel", 0.04)
            m.tube([s * 3.0, 0.6, 12.5], [s * 3.0, 4.3, 12.5], 0.17, "steelframe", 8, ends=False)
            m.tube([s * 3.0, 2.9, 12.5], [s * 3.0, 4.45, 11.2], 0.09, "steelframe", 6, ends=False), m.tube([s * 3.0, 3.1, 12.5], [s * 1.7, 4.2, 12.5], 0.08, "steelframe", 6, ends=False)
            m.box([s * 3.0, 0.72, 12.5], [0.55, 0.24, 0.55], "concrete", bevel=0.03)
    # The terrace around the dome, the ring of glass, and the dome with its ribs.
    big(m, [0, roof, 0], [(6.35, 0), (6.25, 1.35), (5.95, 1.45), (5.30, 1.45)], ["cast", "cast", "lead"], 32, None, (0, 1, 3), (0, 1))
    big(m, [0, roof + 1.4, 0], [(5.30, 0), (5.30, 1.50)], "aqua", 32)
    big(m, [0, roof + 2.75, 0], [(5.45, 0), (5.80, 0.12), (5.80, 0.55), (5.55, 0.72), (5.12, 0.76)], "enamel", 32, None, (1, 2, 4), (1, 4))
    y = roof + 3.45
    bow = [(5.15 * np.cos(t), 4.25 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.20, 9)]
    big(m, [0, y, 0], bow, "plateteam", 32, None, (0, 2, 4, 6, 8), (0, 3, 6, 8))
    with m.only(0, 2):
        ribs(m, 0, y, 0, bow, 8, 0.62, 0.17, start=np.pi / 8, far=(0, 2, 4, 6, 8))
    with m.baked():    # plates of the dome, riveted to one another
        for k in (2, 4, 6):
            m.hose([[bow[k][0] * np.cos(t), y + bow[k][1], bow[k][0] * np.sin(t)] for t in np.linspace(0, 2 * np.pi, 97)], 0.045, "team", 5)
        for t in np.arange(8) * np.pi / 4:
            m.hose([[r * np.cos(t), y + h, r * np.sin(t)] for r, h in bow], 0.045, "team", 5)
        for t in np.arange(16) * np.pi / 8 + np.pi / 16:
            for k in (1, 2, 3, 4, 5): m.bolts([[bow[k][0] * np.cos(t), y + bow[k][1], bow[k][0] * np.sin(t)]], [np.cos(t), 0.5, np.sin(t)], 0.05, "team")
    big(m, [0, y + 4.02, 0], [(1.45, 0), (1.45, 0.24), (1.25, 0.34), (0.80, 0.34), (0.80, 0.85), (0.95, 0.90), (0.40, 1.20)], ["enamel", "enamel", "enamel", "beam", "enamel", "enamel"], 18, "enamel", (1, 3, 4, 6), (1, 6))
    with m.only(0, 1):
        for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
            c, s = np.cos(t), np.sin(t)
            m.tube([5.32 * c, roof + 1.45, 5.32 * s], [5.36 * c, roof + 2.9, 5.36 * s], 0.17, "enamel", 6, ends=False)
    # The tower of the harbour master.
    tx, tz = TOWER
    big(m, [tx, 0.5, tz], [(2.55, 0), (2.45, 0.7), (1.95, 0.9), (1.75, 7.0), (2.55, 8.2), (2.65, 8.45)], ["cast"] * 5, 24, None, (0, 2, 3, 5), (0, 3, 5))
    big(m, [tx, 8.95, tz], [(2.42, 0), (2.88, 1.45)], "aqua", 24)
    big(m, [tx, 10.38, tz], [(3.0, -0.10), (3.12, 0.05), (3.12, 0.36), (2.70, 0.52)], "enamel", 24, None, (0, 2, 3), (0, 3))
    big(m, [tx, 10.90, tz], [(2.70, 0), (2.0, 0.24), (0.6, 0.38)], "team", 24, "team", (0, 2), (0, 2))
    for t in (np.pi / 2, 0, np.pi, -np.pi / 2):
        with m.only(0, 1), m.same("tower window"):
            c, s = np.cos(t), np.sin(t)
            m.place(tx, 0, tz, t)
            m.box([0, 5.2, 1.80], [0.42, 1.5, 0.16], "gun")
    m.place()
    big(m, [tx, 8.70, tz], [(2.62, 0), (2.76, 0.10), (2.76, 0.30), (2.4, 0.30)], "team", 24, None, (0, 2, 3), ())
    m.part = 3
    m.lathe([tx, 11.2, tz], [(0.42, 0), (0.36, 0.5), (0.22, 0.75)], "gun", 10, cap="gun")
    m.place(tx, 12.15, tz, 0, -0.42)
    curve = [[[x, h, 0.055 * x * x] for x in np.linspace(-2.55, 2.55, 7)] for h in (-0.55, 0.95)]
    m.sheet(curve, "enamel", coarse=(range(2), (0, 2, 3, 4, 6)))
    m.sheet([[[p[0], p[1], p[2] - 0.16] for p in row[::-1]] for row in curve], "team", coarse=(range(2), (0, 2, 3, 4, 6)))
    m.box([0, 0.98, 0.07], [5.0, 0.14, 0.34], "enamel"), m.box([0, -0.58, 0.07], [5.0, 0.14, 0.34], "enamel", bottom=True)
    m.box([0, 0.1, -0.35], [0.6, 0.7, 0.5], "gun", bottom=True)
    with m.baked():
        for h in (-0.2, 0.2, 0.6):
            m.hose([[x, h, 0.055 * x * x + 0.03] for x in np.linspace(-2.5, 2.5, 9)], 0.05, "gun")
        for x in np.linspace(-2.2, 2.2, 8):
            m.tube([x, -0.5, 0.055 * x * x + 0.04], [x, 0.9, 0.055 * x * x + 0.04], 0.04, "gun")
    m.place()
    m.part = 0
    # What stands in the sunken roof: two large fans, coolers, roofs of glass, a tank, a hatch.
    with m.only(0, 2):
        fan(m, -7.15, roof, -4.7, 1.0, 0.55), fan(m, -7.35, roof, -1.8, 1.0, 0.55)
        tank(m, 2.5, roof, -7.25, 0.85, 1.35)
    skylight(m, 7.35, roof, -2.2, 1.3, 4.2)
    skylight(m, 7.35, roof, 2.6, 1.3, 2.4)
    m.write(words("HQ"), [0, roof, 7.45], UP, [0, 0, -1], 1.5, colour=(0.88, 0.89, 0.90), strong=0.9)
    aircon(m, -4.6, roof, -7.2, 2.0, 1.5, 1.0), aircon(m, -1.9, roof, -7.2, 2.0, 1.5, 1.0)
    m.box([-6.9, roof + 0.45, 2.7], [1.6, 0.9, 1.9], "enamel", bevel=0.05)
    m.box([-6.9, roof + 0.96, 2.7], [1.85, 0.16, 2.15], "team", bevel=0.04)
    with m.only(0, 1):
        m.hose([[-0.7, roof + 0.2, -7.2], [1.5, roof + 0.2, -7.2]], 0.12, "steel", 7)
        m.hose([[-7.2, roof + 0.2, -6.3], [-7.0, roof + 0.2, -7.2], [-5.8, roof + 0.2, -7.2]], 0.12, "steel", 7)
        m.hose([[3.5, roof + 0.2, -7.2], [5.4, roof + 0.2, -7.2], [6.9, roof + 0.2, -5.6]], 0.12, "steel", 7)
    # Outside: boxes, lamps, and the number on the ground.
    d.crate(m, -11.2, 0.6, 2.6, (1.5, 1.0, 1.1), "pale", "stores", 0.1)
    d.crate(m, -11.3, 0.6, 1.1, (1.1, 0.8, 1.0), "green", "stores 2", -0.15)
    d.crate(m, 10.6, 0.6, 7.7, (1.6, 1.1, 1.2), "pale", "stores 3", 0.7)
    tank(m, -10.6, 0.6, -10.3, 1.15, 2.0), tank(m, -7.9, 0.6, -11.3, 1.15, 2.0)
    for x, z in ((-12.2, 5.6), (-5.3, 12.3), (12.2, 9.2), (12.3, -4), (-12.3, -4), (5.0, 12.3)):
        lamp_post(m, x, 0.6, z)
    _lived_in(m, walls, roof)
    m.write(words("01"), [7.2, 0.6, 11.2], UP, [0, 0, -1], 1.7, colour=(0.90, 0.90, 0.88), strong=0.9)
    return m


def _glass_front(m, wall, deep):
    a, b = np.array(wall[1])[[0, 2]], np.array(wall[0])[[0, 2]]
    n2 = unit_([a[1] - b[1], b[0] - a[0]])
    n2 = n2 if n2 @ (a + b) > 0 else -n2
    middle = (a + b) / 2
    m.place(middle[0], 0, middle[1], np.arctan2(n2[0], n2[1]))
    w, y0, y1 = 2.55, 0.85, 4.35
    m.box([0, 0.72, deep / 2], [2 * w + 0.5, 0.26, deep + 0.3], "concrete", bevel=0.04)
    m.face([[-w, y0, deep - 0.22], [w, y0, deep - 0.22], [w, y1, deep - 0.22], [-w, y1, deep - 0.22]], "hall")
    for s in (-1, 1): m.face([[s * w, y0, deep - 0.2], [s * w, y0, -0.2], [s * w, y1, -0.2], [s * w, y1, deep - 0.2]][::s], "hall")
    with m.only(0, 2):
        m.box([0, y1 + 0.14, deep / 2 + 0.12], [2 * w + 0.7, 0.30, deep + 0.75], "steelframe", bevel=0.03, bottom=True)
        m.box([0, y1 + 0.32, deep / 2 + 0.12], [2 * w + 0.5, 0.08, deep + 0.60], "team")
        for x in np.linspace(-w, w, 5):
            with m.same("glass post"): m.box([x, (y0 + y1) / 2, deep - 0.08], [0.15, y1 - y0, 0.30], "steelframe", bevel=0.02)
        for y in (y0 + 0.08, 2.55): m.box([0, y, deep - 0.10], [2 * w, 0.14, 0.24], "steelframe", bottom=True)
        for s in (-1, 1): m.box([s * (w + 0.02), (y0 + y1) / 2, 0.05], [0.16, y1 - y0, 0.3], "steelframe")
    with m.only(0, 1):
        for x in np.linspace(-w, w, 5): m.tube([x, y1 - 0.75, deep + 0.03], [x, y1 + 0.05, deep + 0.45], 0.045, "steelframe", 5)
    m.place()


def _lived_in(m, walls, roof):
    """What years in the harbour have left at the feet, on the walls and on the roof of the Harbour Command."""
    g = 0.6
    out = lambda wall: np.cross(np.subtract(wall[1], wall[0]), np.subtract(wall[3], wall[0]))
    # Fronts of glass, two storeys high, with the hall of the staff behind them. The one on the right stands out, beside the pad there is no room for that.
    _glass_front(m, walls[7], 1.05), _glass_front(m, walls[5], 0.42)
    # Beams of steel climb over the walls between the pillars, behind and in front.
    for wall, spots in ((walls[1], (0.06, 0.94)), (walls[3], (0.06, 0.94))):
        n = unit_(out(wall))
        for t in spots:
            foot, head = d.on(wall, t, -0.12, 0.06), d.on(wall, t, 1.0, 0.06)
            side = unit_(np.cross([0, 1, 0], n)) * 0.13
            with m.only(0, 2):
                m.solid([[foot - side + n * 0.26, foot + side + n * 0.26, head + side + n * 0.40, head - side + n * 0.40], [foot + side + n * 0.26, foot + side, head + side, head + side + n * 0.40], [foot - side, foot - side + n * 0.26, head - side + n * 0.40, head - side]], "steelframe", 0.02)
    # A stair of iron outside, from the yard to the roof.
    y_.stair(m, [12.0, g, 3.6], [12.0, 5.95, -3.2], [1, 0, 0], 1.05, "steelframe")
    with m.only(0, 2):
        m.box([11.0, 5.95, -3.85], [3.1, 0.12, 1.3], "steel", bottom=True)
        for x, z in ((12.45, -3.3), (12.45, -4.4), (11.55, -4.4)): m.tube([x, g, z], [x, 5.9, z], 0.07, "steelframe", 6, ends=False)
    y_.railing(m, [[12.5, 6.01, -3.2], [12.5, 6.01, -4.45], [9.6, 6.01, -4.45]], 0.95, "steelframe", 1.0)
    # The harbour master walks around his tower.
    tx, tz = TOWER
    big(m, [tx, 7.35, tz], [(1.9, -0.55), (3.25, 0.0), (3.25, 0.16), (1.9, 0.18)], ["steelframe", "steelframe", "steel"], 20, None, (0, 1, 2, 3), (0, 1, 3))
    y_.railing(m, [[tx + 3.15 * np.sin(t), 7.5, tz + 3.15 * np.cos(t)] for t in np.linspace(0, 2 * np.pi, 13)], 0.9, "steelframe", 5)
    # A mast with dishes, and trays with cables from it.
    y_.lattice_mast(m, -5.6, roof, -5.6, 6.2, 1.0, "steelframe", 3)
    with m.only(0, 1):
        m.box([-3.4, roof + 0.16, -5.55], [3.6, 0.10, 0.42], "steel", bottom=True), m.box([-1.55, roof + 0.16, -6.4], [0.42, 0.10, 2.0], "steel", bottom=True)
        for k in (-0.1, 0.0, 0.1): m.hose([[-5.2, roof + 0.26, -5.55 + k], [-1.7, roof + 0.26, -5.55 + k], [-1.55 + k, roof + 0.26, -5.9], [-1.55 + k, roof + 0.26, -7.3]], 0.05, "black", 4)
        for y in (1.55, 1.75): m.box([-0.9, y + 0.6, -9.43], [1.5, 0.06, 0.30], "steel", bottom=True)
    # Rain comes down at the corners, beside the front and behind.
    for wall, t in ((walls[7], 0.95), (walls[5], 0.05)):
        p, n = d.on(wall, t, 0.0, 0.03), out(wall)
        y_.downpipe(m, (p[0], p[2]), (n[0], n[2]), g, 4.65)
        y_.drain(m, p[0] + n[0] / np.linalg.norm(n) * 0.75, g, p[2] + n[2] / np.linalg.norm(n) * 0.75, 0.55, 0.55, np.arctan2(n[0], n[2]))
    for wall, t in ((walls[1], 0.5), (walls[3], 0.3), (walls[2], 0.15), (walls[2], 0.86)):
        m.stain("water", d.on(wall, t, 0.98), 3.2, 1.1)
    # Behind: a door for the crew, machines that cool the house, and what they drink.
    y_.steps(m, 4.35, g, g + 0.01, -9.6, 1.3, 1, 0.3, np.pi)
    y_.door(m, [4.35, g, -9.53], [0, 0, -1], 1.0, 2.05, "team")
    y_.cooler(m, [2.65, 3.55, -9.24], [0, 0, -1]), y_.cooler(m, [-3.7, 3.4, -9.24], [0, 0, -1]), y_.fuse_box(m, [-4.55, 1.95, -9.28], [0, 0, -1])
    # A lift in a shaft of glass, from the yard to the roof.
    m.box([0.0, 4.5, -10.05], [2.1, 7.8, 1.75], "aqua")
    with m.only(0, 2):
        for x in (-1.05, 1.05):
            for z in (-10.92, -9.25):
                with m.same("lift post"): m.box([x, 4.5, z], [0.24, 7.9, 0.24], "steelframe", bevel=0.03)
        for y_at in (0.75, 3.3, 5.9): m.box([0, y_at, -10.05], [2.3, 0.26, 1.95], "steelframe", bevel=0.03, bottom=True)
    m.box([0.0, 8.6, -10.05], [2.6, 0.45, 2.2], "team", taper=(0.85, 0.85), bevel=0.05, bottom=True)
    with m.only(0, 1): m.box([0.0, 1.9, -10.96], [1.1, 2.1, 0.10], "steel", bevel=0.02), m.box([0.0, 8.95, -10.05], [1.0, 0.4, 0.9], "lead", bevel=0.03)
    # Two white balls that hide aerials.
    for x, z, r in ((6.0, 5.5, 1.30), (7.0, -5.75, 0.85)):
        with m.only(0, 2): m.lathe([x, roof, z], [(r * 0.75, 0), (r * 0.62, 0.9)], "steelframe", 14)
        big(m, [x, roof + 0.75 + r, z], [(r * np.sin(t), -r * np.cos(t)) for t in np.linspace(0.55, np.pi - 0.02, 9)], "cast", 18, None, (0, 2, 4, 6, 8), (0, 3, 5, 8))
    # Who paints the dome walks around it, and climbs over it.
    dome = roof + 3.45
    y_.railing(m, [[5.62 * np.sin(t), dome + 0.05, 5.62 * np.cos(t)] for t in np.linspace(0, 2 * np.pi, 25)], 0.85, "steelframe", 5)
    arc = [(5.33 * np.cos(t), 4.43 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.25, 12)]
    with m.only(0, 1), m.thin():
        for side in (-0.28, 0.28): m.hose([[side, dome + h, r] for r, h in arc], 0.045, "steelframe", 5)
        for k in range(1, 45):
            r, h = (np.interp(k / 45 * 11, range(12), [q[j] for q in arc]) for j in (0, 1))
            m.tube([-0.28, dome + h, r], [0.28, dome + h, r], 0.028, "steelframe", 4)
    y_.seat(m, 3.0, g, -11.9, 0.3, 1.6), y_.pots(m, 5.5, g, -9.85, (0, 0, -1), 2)
    y_.barrels(m, -3.7, g, -12.0, "drum_blue", 0.15, 4), y_.drum(m, -1.3, g, -12.1, 0.62, 0.62, 0.5), y_.drum(m, 0.35, g, -12.0, 0.45, 0.5, 0.0, False)
    y_.pipe_run(m, [[-8.0, g + 0.35, -10.2], [-8.0, g + 0.35, -9.2], [-7.2, g + 0.35, -8.3]], 0.11, "steel"), y_.pipe_run(m, [[-9.45, g + 0.30, -10.6], [-9.05, g + 0.30, -11.0]], 0.11, "steel")
    m.stain("oil", [-9.2, g, -9.9], 1.3), m.stain("oil", [-7.0, g, -11.9], 0.8), m.stain("rust", [-10.6, 2.4, -9.2], 1.8, 0.6), m.stain("rust", [-7.9, 2.4, -10.2], 1.8, 0.5)
    # The sides: people work here all day.
    y_.bicycle(m, 11.12, g, -0.45, np.pi / 2), y_.trough(m, 12.35, g, 5.6, 1.6, 0.6, np.pi / 2)
    y_.pots(m, 11.2, g, 1.75, (0, 0, 1), 3, "pot 2")
    y_.crate(m, 11.9, g, -6.4, (1.1, 0.75, 0.8), 0.2), y_.crate(m, 11.85, g + 0.75, -6.45, (0.7, 0.5, 0.6), 0.5), y_.crate(m, 11.7, g, -7.55, (0.9, 0.8, 0.8), -0.1)
    y_.kennel(m, -12.1, g, -1.5, np.pi / 2 + 0.2), y_.barrels(m, -11.8, g, -6.9, "drum_ochre", 0.4, 5), y_.seat(m, -11.2, g, -4.1, np.pi / 2 * -1, 1.7)
    y_.trough(m, -12.3, g, 4.6, 2.2, 0.62, np.pi / 2)
    m.stain("earth", [-11.4, g, -1.4], 1.2)
    # In front: tyres have come and gone, a sign for whoever comes in, what a crew paints at its door.
    m.stain("tyres", [0.3, 0.82, 13.2], [0.1, 0.82, 9.9], 1.7), m.stain("tyres", [5.2, g, 13.0], [9.4, g, 6.6], 1.5), m.stain("tyres", [-3.4, g, 13.0], [-8.6, g, 5.3], 1.3)
    m.stain("oil", [9.0, g, 9.3], 0.9), m.stain("oil", [6.0, g, 10.4], 0.5)
    y_.manhole(m, -4.4, g, 11.0)
    y_.poster(m, "habit", [2.55, 2.3, 10.71], [0, 0, 1], 0.74, False), y_.poster(m, "number", [-2.55, 2.3, 10.71], [0, 0, 1], 0.70, False)
    y_.trough(m, 4.0, g, 10.9, 1.5, 0.62), y_.trough(m, -4.0, g, 11.9, 1.3, 0.5)
    for s in (-1, 1): m.stain("water", [s * 2.55, 4.7, 10.7], 2.4, 0.9)
    # The roof: aerials, a dish, an iron stair to the terrace, a bench that nobody was meant to know about.
    y_.aerial(m, -5.2, roof, 7.0, 2.2, 4, -0.7), y_.dish(m, 5.35, roof, -6.4, 0.55, 2.6), y_.dish(m, -8.1, roof, 4.3, 0.42, -0.9)
    y_.ladder(m, (0, 6.32), (0, 0, 1), roof, roof + 1.5, 0.5)
    y_.seat(m, -5.6, roof, 6.4, 0.75, 1.5), y_.pots(m, -4.6, roof, 7.2, (1, 0, 0.2), 2)
    y_.pipe_run(m, [[-7.2, roof + 0.12, 0.2], [-6.75, roof + 0.12, 1.4], [-6.9, roof + 0.12, 1.9]], 0.10, "steel")
    for x, z in ((-7.15, -4.7), (-7.35, -1.8), (2.5, -7.25), (-3.2, -7.2)): m.stain("rust", [x + 0.9, roof + 0.3, z + 0.7], 0.9, 1.0), m.stain("oil", [x + 0.8, roof, z + 0.9], 0.8)
    # The dome and the tower: gulls, salt and rain.
    for t in np.arange(9) * 2 * np.pi / 9 + 0.35: m.stain("water", [5.6 * np.cos(t), roof + 3.0, 5.6 * np.sin(t)], 1.4, 0.7)
    for t in np.arange(7) * 2 * np.pi / 7: m.stain("lime", [TOWER[0] + 3.0 * np.cos(t), 11.2, TOWER[1] + 3.0 * np.sin(t)], 0.9, 0.5), m.stain("water", [TOWER[0] + 1.9 * np.cos(t), 7.6, TOWER[1] + 1.9 * np.sin(t)], 4.2, 0.6)


TOWER = (8.35, -8.35)


# ---- Vaults ----

def bow_of(x, half, y0, spring, crown):
    """The outline of a vault from its right foot over the crown to its left foot."""
    return [(x + half, y0)] + [(x + half * np.cos(t), spring + (crown - spring) * np.sin(t)) for t in np.linspace(0, np.pi, 21)] + [(x - half, y0)]    # so many points that the dense shape lies close to it


ARCH = (0, 1, 3, 6, 9, 13, 16, 19, 21, 22)    # what is left of it far away


def vault(m, bow, z0, z1, material):
    m.sheet([[[x, y, z] for x, y in bow] for z in (z0, z1)], material, coarse=(range(2), ARCH))


def arch(m, bow, z0, z1, out=0.28, material="enamel", name=None):
    """A broad rib over a vault, on the outside of it."""
    x, y = np.mean([p[0] for p in bow]), bow[0][1]
    half, high = bow[0][0] - x, bow[11][1] - y
    wide = [(x + (a - x) * (half + out) / half, y + (b - y) * (high + out) / high) for a, b in bow]
    rows = [[[a, b, z] for a, b in line] for line, z in ((bow, z0), (wide, z0), (wide, z1), (bow, z1))]
    if name:
        with m.same(name):
            m.sheet(rows, material, coarse=(range(4), ARCH))
    else:
        m.sheet(rows, material, coarse=(range(4), ARCH))


def gable(m, bow, z, way, material):
    points = [[x, y, z] for x, y in bow]
    order = list(range(len(points)))
    m.face(points if way > 0 else points[::-1], material, coarse=list(ARCH) if way > 0 else [order[::-1].index(k) for k in ARCH][::-1])


def flat_house(m, outline, y0, roof, high, thick=0.32, band=0.5, name=None):
    """A small house: white walls, a band in the colour of the side, and a sunken roof."""
    walls = sides(outline, y0, high)
    m.solid(walls, "enamel", 0.05)
    rim(m, inset(outline, -0.12), thick + 0.12, high - band, high + 0.08, roof, "team", "team", "enamel", 0.05)
    level(m, inset(outline, thick), roof, "lead")
    return walls


# ---- War Hangar ----

def hangar():
    """NATO's factory for vehicles: a long vault with blue bays between white ribs and glass along its ridge, a high portal in front, and a workshop beside it with a large fan."""
    m = Forge(1024, 92)
    m.slab(cut(-9.44, 9.44, -11.94, 11.94, 1.6), 0, 0.4, "apron", "apron", inset=0.01, bevel=0.06)
    cx = -2.2
    bow = bow_of(cx, 6.65, 0.4, 2.2, 6.45)
    edges = np.linspace(-9.2, 8.0, 6)
    for k in range(5):
        vault(m, bow, edges[k], edges[k + 1], "team" if k % 2 else "enamel")
    for k, z in enumerate(edges):
        arch(m, bow, z - 0.34, z + 0.34, 0.30, name="rib")
    gable(m, bow, -9.2, -1, "enamel")
    # Glass along the ridge, one roof for each bay.
    for k in range(5):
        skylight(m, cx, 6.22, (edges[k] + edges[k + 1]) / 2, 2.2, 2.3, 0.62, name="ridge")
    # Behind: louvres, a door and a duct.
    back = [[4.0, 0.4, -9.2], [-8.4, 0.4, -9.2], [-8.4, 5.0, -9.2], [4.0, 5.0, -9.2]]
    d.louvres(m, back, (0.22, 0.42), (0.42, 0.80), 7, 0.10, "pale", 0.10), d.louvres(m, back, (0.58, 0.78), (0.42, 0.80), 7, 0.10, "pale", 0.10)
    window(m, back, (0.45, 0.55), (0.02, 0.52), "shadow")
    # Feet of the ribs.
    for z in edges:
        with m.only(0, 2), m.same("foot"):
            m.box([cx - 6.82, 0.95, z], [0.76, 1.1, 1.0], "enamel", taper=(0.7, 0.8), shift=(0.1, 0), bevel=0.05)
    # The portal. The door goes up between its two walls.
    for s in (-1, 1):
        m.box([cx + s * 4.78, 3.85, 8.9], [0.96, 6.9, 1.8], "enamel", bevel=0.08)
        m.face([[cx + s * 4.78 - 0.48, 0.45, 9.81], [cx + s * 4.78 + 0.48, 0.45, 9.81], [cx + s * 4.78 + 0.48, 2.6, 9.81], [cx + s * 4.78 - 0.48, 2.6, 9.81]], "stripes")
    m.box([cx, 6.25, 9.50], [8.64, 2.0, 0.60], "enamel", bottom=True, bevel=0.06)
    m.box([cx, 6.25, 8.38], [8.64, 2.0, 0.70], "enamel", bottom=True, bevel=0.06)
    m.box([cx, 6.25, 9.80], [7.4, 1.35, 0.14], "team", bevel=0.04)
    m.write(words("02"), [cx, 6.25, 9.87], [0, 0, 1], UP, 1.05, colour=(0.10, 0.11, 0.13), strong=0.95)
    m.box([cx, 5.18, 9.55], [8.0, 0.12, 0.3], "beam", bottom=True)
    m.face([[cx - 4.3, 0.42, 8.75], [cx + 4.3, 0.42, 8.75], [cx + 4.3, 5.25, 8.75], [cx - 4.3, 5.25, 8.75]], "workshop")
    m.part = 1
    m.solid([[[-6.48, 0.47, 9.1], [2.08, 0.47, 9.1], [2.08, 5.22, 9.1], [-6.48, 5.22, 9.1]], [[2.08, 0.47, 8.8], [-6.48, 0.47, 8.8], [-6.48, 5.22, 8.8], [2.08, 5.22, 8.8]], [[-6.48, 5.22, 9.1], [2.08, 5.22, 9.1], [2.08, 5.22, 8.8], [-6.48, 5.22, 8.8]]], "shadow")
    with m.baked():
        for y in np.arange(0.9, 5.1, 0.78):
            m.box([cx, y, 9.11], [8.3, 0.60, 0.08], "pale", bevel=0.03)
        m.box([cx, 0.62, 9.13], [8.5, 0.3, 0.09], "yellow")
    m.part = 0
    # The drive in front, and a crane beside the gate.
    for s in (-1, 1):
        m.face([[cx + s * 4.35 - 0.16, 0.412, 11.85], [cx + s * 4.35 + 0.16, 0.412, 11.85], [cx + s * 4.35 + 0.16, 0.412, 9.85], [cx + s * 4.35 - 0.16, 0.412, 9.85]], "yellow")
    with m.only(0, 2):
        m.box([-8.35, 0.65, 10.5], [1.0, 0.5, 1.0], "concrete", bevel=0.04)
        m.tube([-8.35, 0.8, 10.5], [-8.35, 5.9, 10.5], 0.22, "yellow", 8)
        m.box([-6.9, 5.75, 10.5], [3.9, 0.36, 0.34], "yellow", bottom=True, bevel=0.03)
        m.box([-5.6, 5.45, 10.5], [0.55, 0.45, 0.5], "gun", bottom=True)
        with m.only(0, 1):
            m.tube([-5.6, 5.3, 10.5], [-5.6, 3.6, 10.5], 0.035, "gun", 4)
            m.box([-5.6, 3.5, 10.5], [0.3, 0.4, 0.3], "yellow", bottom=True)
    # The workshop at the side: a sunken roof with a large fan that turns, and a round control room.
    annex = cut(4.95, 9.1, -4.6, 7.0, 0.7, 0.7, 0.05, 0.05)
    walls = flat_house(m, annex, 0.4, 3.55, 4.15, band=0.55)
    joints(m, walls[1:2] + walls[7:8])
    for a in ((0.07, 0.22), (0.30, 0.45), (0.53, 0.68), (0.76, 0.91)):
        window(m, walls[0], a, (0.34, 0.68), hood=None)
    window(m, walls[6], (0.55, 0.9), (0.34, 0.68)), window(m, walls[6], (0.12, 0.40), (0.02, 0.62), "shadow")
    fan(m, *FAN, 1.30, 0.75, "large fan", part=3, blade="enamel")
    big(m, [7.0, 3.5, -2.4], [(1.62, 0), (1.62, 1.35), (1.75, 1.45), (1.75, 1.60)], "enamel", 20, None, (0, 1, 3), (0, 3))
    big(m, [7.0, 4.05, -2.4], [(1.66, 0), (1.66, 0.65)], "aqua", 20, None, None, ())
    big(m, [7.0, 5.08, -2.4], [(1.75, 0), (1.35, 0.36), (0.7, 0.58), (0.02, 0.64)], "team", 20, None, (0, 1, 3), (0, 3))
    aircon(m, 6.1, 3.55, 1.0, 1.6, 1.3, 0.8), aircon(m, 7.9, 3.55, 1.0, 1.6, 1.3, 0.8)
    # Tanks behind it, and what lies about.
    tank(m, 6.6, 0.4, -7.0, 1.15, 3.0), tank(m, 6.6, 0.4, -9.7, 1.15, 3.0)
    with m.only(0, 2):
        m.hose([[6.6, 3.6, -7.0], [6.6, 4.3, -7.0], [5.6, 4.6, -7.0], [3.2, 4.6, -7.0]], 0.16, "steel", 7)
        m.hose([[6.6, 3.6, -9.7], [6.6, 4.3, -9.7], [6.6, 4.3, -7.0]], 0.16, "steel", 7)
    d.crate(m, 5.2, 0.4, 9.3, (1.7, 1.1, 1.3), "pale", "stores", 0.08), d.crate(m, 7.3, 0.4, 9.0, (1.4, 1.0, 1.2), "green", "stores 2", -0.12)
    d.crate(m, 5.3, 1.5, 9.3, (1.2, 0.7, 1.0), "green", "stores 3", 0.3)
    with m.only(0, 2):
        for x, z in ((7.0, 10.6), (7.75, 10.75), (7.4, 11.3)):
            with m.same("drum"):
                m.lathe([x, 0.4, z], [(0.33, 0), (0.33, 0.95)], "team", 10, cap="team")
    for x, z in ((-8.9, 8.3), (8.9, 8.9), (8.8, -10.6), (4.4, 11.4)):
        lamp_post(m, x, 0.4, z)
    return m


FAN = (7.0, 3.55, 4.55)


# ---- Naval Yard ----

def navalyard():
    """NATO's shipyard: a quay on three sides of a basin and a high white bridge crane across it. Its trolley runs along the bridge. A new bow stands on the right pier."""
    m = Forge(1024, 93)
    edge = [(15.0, 11.0), (15.0, -11.2), (14.2, -11.95), (-14.2, -11.95), (-15.0, -11.2), (-15.0, 11.0), (-14.0, 11.95), (-7.5, 11.95), (-7.5, -5.5), (7.5, -5.5), (7.5, 11.95), (14.0, 11.95)]
    m.solid(sides(edge, -0.2, 2.6) + [[[x, 2.6, z] for x, z in edge]], ["concrete"] * 12 + ["quay"], 0.07)
    for c, size in (([-7.7, 2.72, 3.2], [0.55, 0.26, 17.4]), ([7.7, 2.72, 3.2], [0.55, 0.26, 17.4]), ([0, 2.72, -5.75], [15.9, 0.26, 0.55])):
        m.box(c, size, "stripes", bevel=0.03)
    with m.only(0, 1):
        for z in (-3, 1, 5, 9):
            for s in (-1, 1):
                with m.same("fender"):
                    m.tube([s * 7.3, 0.3, z], [s * 7.3, 2.3, z], 0.26, "rubber", 8)
    # The bridge on its four legs.
    for s in (-1, 1):
        for z in (-1, 1):
            with m.same("leg"):
                m.box([s * 11.6, 2.95, z * 3.9], [1.7, 0.7, 1.5], "shadow", bevel=0.05)
                m.tube([s * 11.6, 3.2, z * 3.9], [s * 11.6, 13.6, z * 2.55], 0.62, "enamel", 4, False, ends=False, thin=0.50, bevel=0.05)
        m.box([s * 11.6, 7.4, 0], [0.62, 0.7, 6.4], "enamel", bottom=True, bevel=0.05)
        m.box([s * 12.7, 14.15, 0], [1.2, 1.5, 6.5], "enamel", bottom=True, bevel=0.06)
        with m.only(0, 2):
            m.lathe([s * 12.7, 14.9, 0], [(0.28, 0), (0.28, 0.35), (0.05, 0.5)], "red", 8)
    for z in (-1, 1):
        with m.same(f"girder {z}"):
            m.box([0, 14.05, z * 2.65], [24.4, 1.55, 1.25], "team", "team", bottom=True, bevel=0.05)
            m.box([0, 14.88, z * 2.65], [24.4, 0.14, 0.42], "enamel")
        with m.only(0, 2):
            for x in np.arange(-9.0, 9.1, 4.5):
                with m.same(f"stiff {z}"):
                    m.box([x, 14.05, z * 2.65], [0.35, 1.62, 1.40], "enamel", bottom=True)
    # The trolley: it runs from one end of the bridge to the other.
    m.part = 1
    m.box([0, 15.30, 0], [5.0, 0.70, 7.0], "enamel", bottom=True, bevel=0.07)
    m.box([-0.3, 16.05, -0.9], [3.6, 0.95, 4.0], "enamel", "team", bevel=0.08)
    m.box([-0.3, 16.56, -0.9], [3.8, 0.12, 4.2], "team", bevel=0.03)
    fan(m, 0.2, 15.62, 2.3, 0.85, 0.40, "winch fan")
    m.box([1.5, 13.4, 0.2], [1.9, 1.8, 2.1], "aqua", bottom=True)
    m.box([1.5, 14.45, 0.2], [2.2, 0.35, 2.4], "team", bottom=True, bevel=0.03)
    for z in (-0.45, 0.45):
        with m.only(0, 2):
            m.tube([-0.8, 9.6, z], [-0.8, 15.0, z], 0.07, "gun", 4, ends=False)
    m.box([-0.8, 9.2, 0], [1.1, 1.3, 1.3], "stripes", bottom=True, bevel=0.06)
    with m.only(0, 2):
        m.hose([[-0.8, 8.6, 0], [-0.8, 8.1, 0], [-0.8, 7.8, 0.25], [-0.8, 7.55, 0], [-0.8, 7.75, -0.3]], 0.14, "gun", 6)
    m.part = 0
    # The house of the yard: a round watch room on the left, a workshop under a blue vault on the right.
    low = [(-1.7, -7.2), (-1.7, -11.5), (-5.8, -11.5), (-5.8, -7.2)]
    walls = flat_house(m, low, 2.6, 5.2, 5.75)
    window(m, walls[3], (0.10, 0.62), (0.40, 0.72)), window(m, walls[2], (0.2, 0.8), (0.40, 0.72)), window(m, walls[3], (0.72, 0.92), (0.02, 0.62), "shadow")
    big(m, [-3.75, 5.1, -9.35], [(1.75, 0), (1.70, 1.6)], "enamel", 22)
    big(m, [-3.75, 6.7, -9.35], [(1.70, 0), (2.0, 1.0)], "aqua", 22)
    big(m, [-3.75, 7.68, -9.35], [(2.02, -0.05), (2.2, 0.05), (2.2, 0.28), (1.9, 0.36)], "enamel", 22, None, (0, 2, 3), (0, 3))
    big(m, [-3.75, 8.03, -9.35], [(1.9, 0), (1.3, 0.28), (0.02, 0.42)], "team", 22, None, (0, 1, 2), (0, 2))
    bow = bow_of(2.0, 3.65, 2.6, 4.5, 6.5)
    vault(m, bow, -11.4, -7.3, "team")
    for z in (-11.3, -9.35, -7.4):
        arch(m, bow, z - 0.26, z + 0.26, 0.24, name="shed rib")
    gable(m, bow, -11.4, -1, "enamel"), gable(m, bow, -7.3, 1, "enamel")
    m.face([[0.0, 2.65, -7.27], [4.0, 2.65, -7.27], [4.0, 5.3, -7.27], [0.0, 5.3, -7.27]], "workshop")
    with m.only(0, 2):
        for x in (-0.1, 4.1):
            m.box([x, 3.95, -7.2], [0.3, 2.7, 0.3], "pale")
        m.box([2.0, 5.4, -7.2], [4.5, 0.3, 0.3], "pale")
    tank(m, 9.0, 2.6, -9.3, 1.35, 2.7), tank(m, 12.2, 2.6, -9.3, 1.35, 2.7)
    with m.only(0, 2):
        m.hose([[5.6, 4.4, -9.3], [7.0, 4.4, -9.3], [7.7, 4.4, -9.3]], 0.17, "steel", 7), m.hose([[10.3, 4.4, -9.3], [10.9, 4.4, -9.3]], 0.17, "steel", 7)
    aircon(m, -9.6, 2.6, -9.2, 2.0, 1.7, 1.2), aircon(m, -12.4, 2.6, -9.2, 2.0, 1.7, 1.2)
    # A new bow on the right pier: blue below, white above, and open behind, so that one sees its frames.
    zs = np.array([5.4, 6.8, 8.2, 9.5, 10.6, 11.5])
    beam_ = np.array([2.05, 2.05, 1.85, 1.35, 0.70, 0.06])
    x = 11.3
    line = lambda k, share, y, on: [x + beam_[k] * share, y, zs[k] + on * max(0, k - 2) / 3 * 0.35]
    for low_, high_, y0, y1, on0, on1, paint in ((0.22, 0.80, 3.05, 4.35, -2.4, -0.8, "team"), (0.80, 1.0, 4.35, 6.0, -0.8, 0.3, "enamel")):
        m.sheet([[line(k, low_, y0, on0) for k in range(5, -1, -1)], [line(k, high_, y1, on1) for k in range(5, -1, -1)]], paint)
        m.sheet([[line(k, -low_, y0, on0) for k in range(6)], [line(k, -high_, y1, on1) for k in range(6)]], paint)
    m.face(([line(k, 0.99, 5.72, 0.3) for k in range(1, 6)] + [line(k, -0.99, 5.72, 0.3) for k in range(5, 0, -1)])[::-1], "deck")
    m.face([line(1, -0.98, 6.0, 0), line(1, -0.78, 4.35, 0), line(1, -0.2, 3.05, 0), line(1, 0.2, 3.05, 0), line(1, 0.78, 4.35, 0), line(1, 0.98, 6.0, 0)][::-1], "shadow")
    with m.only(0, 2):
        for share, y in ((1, 5.2), (-1, 5.2)):
            m.tube([x + share * 1.9, 3.6, 6.2], [x + share * 1.98, 6.0, 6.2], 0.13, "orange", 4, False)
        m.tube([x - 1.95, 5.95, 6.2], [x + 1.95, 5.95, 6.2], 0.13, "orange", 4, False)
        for z in (6.2, 8.6):
            m.box([x, 2.85, z], [3.6, 0.55, 0.6], "gun", bevel=0.03)
    # On the left pier: plates of steel, a drum of cable, boxes, and the number of the yard.
    with m.only(0, 2):
        for k in range(3):
            m.box([-11.6 + 0.12 * k, 2.72 + 0.26 * k, 8.8 - 0.1 * k], [2.7, 0.22, 4.2 - 0.3 * k], "steel" if k % 2 else "rust", bevel=0.02)
        m.tube([-13.2, 3.65, 5.4], [-11.4, 3.65, 5.4], 0.72, "gun", 14)
        for q in (-13.3, -11.4):
            with m.same("drum end"):
                m.tube([q, 3.65, 5.4], [q + 0.14, 3.65, 5.4], 1.02, "yellow", 14)
    d.crate(m, -12.4, 2.6, 0.2, (2.0, 1.3, 1.6), "pale", "stores", 0.06), d.crate(m, -12.6, 2.6, -1.9, (1.6, 1.1, 1.3), "green", "stores 2", -0.1)
    d.crate(m, 12.6, 2.6, -0.6, (2.0, 1.3, 1.6), "green", "stores 3", 0.1), d.crate(m, 12.7, 3.9, -0.6, (1.4, 0.8, 1.1), "pale", "stores 4", 0.4)
    m.write(words("Y2"), [-9.7, 2.6, -1.8], UP, [0, 0, -1], 2.2, colour=(0.90, 0.90, 0.88), strong=0.9)
    for s in (-1, 1):
        with m.same("light"):
            big(m, [s * 13.7, 2.6, 10.6], [(0.75, 0), (0.55, 0.4), (0.45, 2.6), (0.70, 2.8)], "enamel", 14, None, (0, 1, 3), (0, 3))
            m.lathe([s * 13.7, 5.4, 10.6], [(0.45, 0), (0.45, 0.6)], "beam", 10)
            m.lathe([s * 13.7, 6.0, 10.6], [(0.72, 0), (0.05, 0.5)], "team", 10)
    return m


# ---- Sentinel ----

def sentinel():
    """NATO's gun turret: a white bastion with six buttresses, a blue dome that turns on a ring of light, and two long barrels with glowing coils."""
    m = Forge(1024, 94)
    m.small = True
    big(m, [0, 0, 0], [(2.86, 0), (2.84, 0.32), (2.62, 0.38)], "concrete", 24, None, (0, 1, 2), (0, 2))
    big(m, [0, 0.34, 0], [(2.52, 0), (2.18, 1.45)], "enamel", 24)
    big(m, [0, 1.76, 0], [(2.20, 0), (2.36, 0.08), (2.36, 0.46), (2.18, 0.56)], "team", 24, None, (0, 1, 2, 3), (0, 3))
    big(m, [0, 2.30, 0], [(2.20, 0), (1.80, 0.02)], "lead", 24, "lead", None, ())
    big(m, [0, 2.31, 0], [(1.90, 0), (1.90, 0.14)], "beam", 24, "gun", None, ())
    for t in np.linspace(0, 2 * np.pi, 7)[:-1] + np.pi / 6:
        buttress(m, (2.28 * np.cos(t), 2.28 * np.sin(t)), (np.cos(t), np.sin(t)), 0.62, 0.32, 2.42, 0.52, 0.26, name="pillar")
    with m.only(0, 2):
        for t in (0.0, np.pi / 3, 2 * np.pi / 3, np.pi, -np.pi / 3, -2 * np.pi / 3):
            m.place(2.36 * np.sin(t), 1.15, 2.36 * np.cos(t), t)
            with m.same("slit"):
                m.box([0, 0, 0], [0.75, 0.32, 0.12], "gun")
    m.place()
    m.part = 1
    big(m, [0, 2.45, -0.1], [(1.62, 0), (1.95, 0.30), (1.95, 0.85), (1.78, 1.00)], "enamel", 24, None, (0, 1, 2, 3), (0, 2, 3))
    bow = [(1.80 * np.cos(t), 1.45 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.22, 7)]
    big(m, [0, 3.42, -0.1], bow, "team", 24, None, (0, 2, 4, 6), (0, 3, 6))
    ribs(m, 0, 3.42, -0.1, bow, 6, 0.42, 0.10, name="turret rib", far=(0, 2, 4, 6))
    big(m, [0, 4.80, -0.1], [(0.62, 0), (0.62, 0.16), (0.48, 0.26)], "enamel", 14, "gun", (0, 2), (0, 2))
    # The shield in front, with a slot for each barrel.
    m.box([0, 3.40, 1.45], [2.20, 1.25, 1.25], "enamel", taper=(0.82, 0.62), shift=(0, -0.22), bottom=True, bevel=0.08)
    m.face([[-0.86, 3.10, 2.05], [0.86, 3.10, 2.05], [0.86, 3.72, 1.86], [-0.86, 3.72, 1.86]], "dark")
    # Behind: the magazine with its cooler.
    m.box([0, 3.35, -1.62], [2.0, 1.15, 0.80], "enamel", bottom=True, taper=(0.9, 0.8), bevel=0.07)
    d.louvres(m, [[0.9, 2.8, -2.03], [-0.9, 2.8, -2.03], [-0.85, 3.85, -1.98], [0.85, 3.85, -1.98]], (0.12, 0.88), (0.15, 0.85), 5, 0.05, "pale", 0.05)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([s * 1.72, 3.55, 0.75], [0.35, 0.40, 0.5], "gun", bevel=0.03)
            m.face([[s * 1.72 - 0.13, 3.42, 1.006], [s * 1.72 + 0.13, 3.42, 1.006], [s * 1.72 + 0.13, 3.68, 1.006], [s * 1.72 - 0.13, 3.68, 1.006]], "white_lamp")
        m.tube([0.35, 4.9, -0.4], [0.38, 5.5, -0.5], 0.03, "gun", 4)
    m.part = 2
    for x in (-0.5, 0.5):
        with m.same("barrel"):
            m.tube([x, 3.4, 1.4], [x, 3.4, 3.05], 0.33, "enamel", 14, ends=True, bevel=0.03)
            m.tube([x, 3.4, 3.0], [x, 3.4, 4.45], 0.20, "gun", 12, ends=False)
            m.tube([x, 3.4, 4.38], [x, 3.4, 5.10], 0.32, "gun", 14, bevel=0.03)
            m.disc([x, 3.4, 5.105], [0, 0, 1], 0.19, "black", 12)
            for z in (3.25, 3.65, 4.05):
                with m.only(0, 3):
                    m.tube([x, 3.4, z], [x, 3.4, z + 0.18], 0.30, "beam", 12)
    m.part = 0
    return m


# ---- Skyguard ----

def skyguard():
    """NATO's turret against aircraft: two boxes of four missiles that look up into the sky, and a white dish between them, on a low base with cut corners."""
    m = Forge(1024, 95)
    m.told, m.stood, m.recast, m.foot = True, True, True, 0.34
    m.small = True
    m.slab(cut(-2.85, 2.85, -2.85, 2.85, 1.1), 0, 0.34, "concrete", inset=0.02, bevel=0.05)
    foot, top = cut(-2.55, 2.55, -2.55, 2.55, 0.95), cut(-2.05, 2.05, -2.05, 2.05, 0.85)
    walls = sides(foot, 0.32, 1.75, top)
    m.solid(walls, "cast", 0.06)
    joints(m, walls[0::2], 1.4)
    rim(m, inset(top, -0.14), 0.42, 1.55, 2.02, 1.72, "team", "team", "team", 0.05)
    level(m, inset(top, 0.25), 1.75, "lead")
    with m.only(0, 2):
        for k in (1, 3, 5, 7):
            window(m, walls[k], (0.18, 0.82), (0.45, 0.72), "gun")
    big(m, [0, 1.75, 0], [(1.62, 0), (1.62, 0.36)], "beam", 20, "gun")
    m.part = 1
    big(m, [0, 2.15, 0], [(1.70, 0), (1.70, 0.28), (1.15, 0.50), (0.95, 1.15)], "enamel", 20, "enamel", (0, 1, 3), (0, 1, 3))
    m.box([0, 3.35, 0.35], [1.75, 0.75, 1.10], "shadow", bottom=True, bevel=0.05)
    for s in (-1, 1):
        m.place(s * 1.5, 3.70, 1.90, 0, -0.32)
        with m.same("launcher"):
            _launcher(m)
        # The axle it hangs on, with its cap of bolts on the outside.
        with m.only(0, 2):
            m.tube([s * 0.80, -0.10, -1.42], [s * 0.97, -0.10, -1.42], 0.43, "pale", 16, bevel=0.03)
            m.tube([s * 0.96, -0.10, -1.42], [s * 1.04, -0.10, -1.42], 0.25, "gun", 12)
        m.bolts([[s * 0.97, -0.10 + 0.34 * np.sin(t), -1.42 + 0.34 * np.cos(t)] for t in np.arange(10) * np.pi / 5], [s, 0, 0], 0.035, "gun")
        m.stain("rust", [s * 0.83, -0.42, -1.42], 0.5, 0.6)
    m.place()
    _between(m)
    # The dish between them.
    with m.only(0, 2):
        m.tube([0, 3.5, 0], [0, 4.5, 0], 0.20, "gun", 8)
    m.part = 3    # it looks for aircraft all the time, around the middle of the turret
    m.place(0, 4.50, 0, 0, 0.75)
    bowl = [(1.02, 0.34), (0.98, 0.30), (0.62, 0.10), (0.02, 0.0)]
    ring = lambda r_, h, n: [[r_ * np.cos(t), h, -r_ * np.sin(t)] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    m.sheet([ring(r_, h, 18) for r_, h in bowl], "enamel", True, 60)
    m.sheet([ring(r_, h - 0.07, 18) for r_, h in bowl[::-1]], "team", True, 60)
    with m.only(0, 2):
        m.tube([0, 0, 0], [0, 0.62, 0], 0.05, "gun", 5), m.lathe([0, 0.55, 0], [(0.15, 0), (0.15, 0.16)], "gun", 8, cap="gun")
        m.sheet([ring(r_, h, 18) for r_, h in ((1.00, 0.26), (1.09, 0.28), (1.09, 0.37), (1.00, 0.38))], "shadow", True, 30)
        m.lathe([0, -0.34, 0], [(0.24, 0), (0.30, 0.08), (0.30, 0.28)], "gun", 10)
    with m.only(0, 1):
        for t in np.arange(3) * np.pi * 2 / 3 + 0.5: m.tube([0.88 * np.cos(t), 0.24, 0.88 * np.sin(t)], [0.08 * np.cos(t), 0.66, 0.08 * np.sin(t)], 0.022, "gun", 4, ends=False)
        for t in np.arange(8) * np.pi / 4: m.hose([[r_ * np.cos(t), h - 0.10, r_ * np.sin(t)] for r_, h in ((0.28, 0.0), (0.62, 0.10), (1.0, 0.31))], 0.03, "gun", 4)
    m.place()
    m.part = 0
    _watched(m)
    return m


def _launcher(m):
    """A box of four missiles. Its mouth is the middle of the place and looks along z: frames around it, a lid that stands open, doors, and the holes at the back where the fire goes out."""
    m.box([0, 0, -1.52], [1.56, 1.36, 2.95], "enamel", bottom=True, bevel=0.05)
    for z, deep in ((-0.10, 0.34), (-1.00, 0.17), (-1.92, 0.17), (-2.88, 0.26)):
        with m.only(0, 3 if deep > 0.3 else 2): m.box([0, 0, z], [1.80, 1.60, deep], "pale" if deep < 0.3 else "enamel", "team", bottom=True, bevel=0.045)
        for s in (-1, 1): m.row([s * 0.90, -0.68, z], [s * 0.90, 0.68, z], [s, 0, 0], 0.27, 0.030, "gun")
    # Between the frames: lids in the colour of the side, each with its handle and two rings to lift the box by.
    with m.only(3, 3), m.whole(): m.box([0, 0.73, -1.52], [1.76, 0.14, 2.9], "team")
    for a, b in ((-0.90, -0.29), (-1.82, -1.10), (-2.74, -2.02)):
        with m.only(0, 2): m.box([0, 0.73, (a + b) / 2], [1.44, 0.12, b - a - 0.06], "team", bevel=0.03)
        y_.gear.grab(m, [-0.16, 0.79, (a + b) / 2], [0.16, 0.79, (a + b) / 2], 0.09, 0.022)
        for s in (-1, 1): y_.gear.hinge(m, [s * 0.60, 0.79, a + 0.06], [1, 0, 0], long=0.24, radius=0.035)
    for s in (-1, 1):
        for z in (-1.00, -2.88): y_.gear.eye(m, [s * 0.62, 0.80, z], radius=0.10, thick=0.032)
        side = lambda a, b, low, high: [[s * 0.78, low, a if s > 0 else b], [s * 0.78, low, b if s > 0 else a], [s * 0.78, high, b if s > 0 else a], [s * 0.78, high, a if s > 0 else b]]
        # A door for the one who sets them, slats for the cooler, and a deep field with a rib across it.
        y_.gear.flap(m, side(-0.34, -0.86, -0.58, 0.58), material="pale", thick=0.05, bolts=0.2, hinges="a0")
        d.louvres(m, side(-2.06, -2.70, -0.46, 0.50), count=7, deep=0.07, material="pale", frame=0.06)
        with m.only(0, 2):
            for y in (-0.50, 0.50): m.box([s * 0.81, y, -1.46], [0.10, 0.10, 0.76], "pale", bottom=True, bevel=0.02)
        with m.only(0, 1): m.hose([[s * 0.82, -0.60, -0.30], [s * 0.93, -0.62, -0.60], [s * 0.94, -0.62, -2.6], [s * 0.82, -0.60, -2.9]], 0.035, "black", 5)
        m.stain("water", [s * 0.80, 0.66, -0.60], 1.1, 0.5), m.stain("rust", [s * 0.80, 0.55, -1.02], 1.0, 0.22), m.stain("rust", [s * 0.80, 0.55, -1.94], 1.0, 0.22), m.stain("water", [s * 0.80, -0.40, -2.4], 0.5, 0.6)
    # The mouth: four short tubes, and the lid above them, held up by two rams.
    m.face([[-0.76, -0.66, 0.075], [0.76, -0.66, 0.075], [0.76, 0.66, 0.075], [-0.76, 0.66, 0.075]], "dark")
    for a in (-0.38, 0.38):
        for b in (-0.33, 0.33):
            m.tube([a, b, 0.0], [a, b, 0.16], 0.31, "gun", 12, ends=False)
            m.tube([a, b, 0.05], [a, b, 0.42], 0.23, "orange", 10, thin=0.04)
    foot, tip = np.array([0, 0.84, 0.02]), np.array([0, 1.66, -0.56])
    x, w = np.array([0.84, 0, 0]), np.array([0, 0.05, 0.07])
    m.solid([[foot - x, tip - x, tip + x, foot + x][::-1], [foot + x + w, tip + x * 0.9 + w, tip - x * 0.9 + w, foot - x + w][::-1][::-1], [foot - x, foot - x + w, tip - x * 0.9 + w, tip - x], [foot + x + w, foot + x, tip + x, tip + x * 0.9 + w], [tip - x, tip - x * 0.9 + w, tip + x * 0.9 + w, tip + x], [foot + x, foot + x + w, foot - x + w, foot - x]], ["team", "team", "pale", "pale", "pale", "pale"], 0.02)
    with m.only(0, 1):
        for a in (-0.38, 0.38): m.tube(foot + (tip - foot) * 0.52 + [a, 0, 0.05], foot + (tip - foot) * 0.52 + [a, 0.05, 0.13], 0.20, "pale", 12)
        for s in (-1, 1): y_.gear.ram(m, [s * 0.74, 0.80, -0.62], [s * 0.74, 1.34, -0.34], 0.045, 0.5)
    # The back: where the fire leaves.
    m.face([[0.72, -0.62, -3.02], [-0.72, -0.62, -3.02], [-0.72, 0.62, -3.02], [0.72, 0.62, -3.02]], "pale")
    for a in (-0.38, 0.38):
        for b in (-0.30, 0.30):
            m.tube([a, b, -3.00], [a, b, -3.20], 0.27, "gun", 12, ends=False, thin=0.31)
            m.disc([a, b, -3.035], [0, 0, -1], 0.255, "black", 12)
            m.stain("soot", [a, b + 0.15, -3.05], 0.62)
    m.stain("soot", [0, 0.8, -2.9], 0.8)


def _between(m):
    """What stands between the two boxes: in front the eye of the gunner, behind it the cooler with its two pipes, and the rams that lift the boxes."""
    m.box([0, 2.98, 1.02], [1.16, 0.86, 0.66], "enamel", bottom=True, taper=(0.86, 0.72), shift=(0, -0.10), bevel=0.05)
    m.box([0, 3.58, 1.05], [1.02, 0.44, 0.80], "pale", "team", bottom=True, bevel=0.05)
    m.box([0, 3.84, 1.14], [1.16, 0.09, 1.02], "team", bottom=True, bevel=0.02)
    with m.only(0, 2):
        m.tube([-0.20, 3.57, 1.40], [-0.20, 3.57, 1.53], 0.19, "gun", 12, ends=False), m.disc([-0.20, 3.57, 1.49], [0, 0, 1], 0.17, "lens", 12)
        m.tube([0.24, 3.57, 1.40], [0.24, 3.57, 1.50], 0.11, "gun", 10, ends=False), m.disc([0.24, 3.57, 1.47], [0, 0, 1], 0.095, "amber", 10)
    d.louvres(m, [[-0.42, 2.66, 1.345], [0.42, 2.66, 1.345], [0.40, 3.14, 1.26], [-0.40, 3.14, 1.26]], (0.1, 0.9), (0.1, 0.9), 5, 0.05, "pale", 0.04)
    m.box([0, 3.02, -1.02], [1.06, 1.10, 0.95], "enamel", "team", bevel=0.05)
    d.louvres(m, [[0.44, 2.62, -1.50], [-0.44, 2.62, -1.50], [-0.44, 3.42, -1.50], [0.44, 3.42, -1.50]], count=7, deep=0.07, material="pale", frame=0.06)
    with m.only(0, 2):
        for s in (-1, 1): m.hose([[s * 0.28, 3.50, -1.10], [s * 0.28, 3.95, -1.12], [s * 0.30, 4.12, -1.32]], 0.095, "scorched", 8)
    for s in (-1, 1):
        y_.gear.ram(m, [s * 1.18, 2.42, 0.62], [s * 1.42, 3.05, 1.36], 0.10, 0.55, 2)
        with m.only(0, 1): m.hose([[s * 0.50, 2.75, -1.1], [s * 0.72, 2.62, -0.9], [s * 0.86, 2.95, -0.7]], 0.05, "black", 6)
        m.stain("soot", [s * 0.30, 3.6, -1.15], 0.5)
    with m.only(0, 1), m.thin():
        for s, h in ((-1, 2.6), (1, 1.9)): m.tube([s * 0.46, 3.55, -1.36], [s * 0.60, 3.55 + h, -1.60], 0.016, "gun", 4)
    m.row([-0.50, 3.50, -0.58], [0.50, 3.50, -0.58], [0, 1, 0], 0.2, 0.03, "gun")
    # A ring of bolts where the turret stands on its bearing.
    for t in np.arange(24) * np.pi / 12: m.bolts([[1.45 * np.sin(t), 2.53, 1.45 * np.cos(t)]], [0, 1, 0], 0.04, "gun")


def _watched(m):
    """The Skyguard Battery has stood in the rain and has been loaded many times."""
    g = 0.34
    for a in np.arange(8) * np.pi / 4 + 0.3: m.stain("water", [2.2 * np.sin(a), 1.7, 2.2 * np.cos(a)], 1.3, 0.8)
    for x, z in ((2.3, 2.3), (-2.3, 2.3), (2.3, -2.3), (-2.3, -2.3)): m.stain("rust", [x, 1.35, z], 0.9, 0.5)
    y_.ladder(m, (0.9, -2.52), (0, 0, -1), g, 1.95, 0.44), y_.fuse_box(m, [-0.75, 1.0, -2.45], [0, 0, -1], 0.5, 0.62, 0.5)
    y_.crate(m, -2.62, g, 0.55, (0.38, 0.34, 0.8), 0.0), y_.crate(m, -2.62, g + 0.34, 0.55, (0.34, 0.26, 0.62), 0.1)
    # The next ones to be loaded lie on two arms of steel at the wall.
    for y, x in ((0.78, 2.68), (1.34, 2.58)):
        with m.only(0, 2), m.same("spare missile"):
            m.tube([x, y, -1.25], [x, y, 0.45], 0.215, "pale", 10, bevel=0.02), m.tube([x, y, 0.45], [x, y, 0.98], 0.20, "orange", 10, thin=0.03)
        with m.only(0, 1), m.same("spare missile irons"):
            for z in (-0.95, 0.15): m.box([x - 0.10, y - 0.25, z], [0.56, 0.08, 0.10], "gun", bottom=True), m.tube([x, y, z - 0.04], [x, y, z + 0.04], 0.235, "gun", 10)
        for z in (-0.95, 0.15): m.stain("rust", [x - 0.3, y - 0.25, z], 0.8, 0.4)
    y_.pipe_run(m, [[2.40, 0.95, 1.25], [2.70, 0.95, 1.25], [2.70, g, 1.25]], 0.055, "steel", False, True)
    y_.railing(m, [[1.5, 2.02, -1.85], [1.85, 2.02, -1.5], [1.85, 2.02, 1.3]], 0.5, "gun", 0.8, 1)
    m.stain("soot", [0, 1.9, -1.9], 1.5), m.stain("oil", [0, 1.76, -1.2], 0.9), m.stain("wet", [2.6, g, 1.3], 0.5)
    y_.poster(m, "habit", [0.0, 1.0, 2.42], [0, 0.12, 1], 0.55, False)


# ---- Fusion Plant ----

def power():
    """NATO's power station: two round reactors with blue domes. The plasma shines out between their coils and through the glass on top; a glowing pipe joins them."""
    m = Forge(1024, 96)
    m.told, m.stood, m.recast, m.foot = True, True, True, 0.4
    m.rounder = 1.0
    m.slab(cut(-5.94, 5.94, -4.44, 4.44, 1.2), 0, 0.4, "apron", "apron", inset=0.012, bevel=0.05)
    bow = [(2.36 * np.cos(t), 2.2 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.42, 7)]
    for s in (-1, 1):
        x, z = s * 3.2, -0.55
        with m.same("reactor"):
            big(m, [x, 0.38, z], [(2.66, 0), (2.60, 0.45), (2.25, 0.62)], "cast", 26, None, (0, 1, 2), (0, 2))
            big(m, [x, 0.95, z], [(2.12, 0), (2.12, 4.6)], "plasma", 26)
            for y in (1.55, 2.80, 4.05):
                big(m, [x, y, z], [(2.12, 0), (2.42, 0.08), (2.42, 0.62), (2.12, 0.70)], "enamel", 26, None, (0, 1, 2, 3), ())
                with m.only(3, 3), m.whole():
                    m.lathe([x, y, z], [(2.4, 0), (2.4, 0.7)], "enamel", 12)
            big(m, [x, 5.25, z], [(2.12, 0), (2.56, 0.10), (2.56, 0.45), (2.34, 0.55)], "enamel", 26, None, (0, 1, 2, 3), (0, 3))
            big(m, [x, 5.78, z], bow, "team", 26, None, (0, 2, 4, 6), (0, 3, 6))
            with m.only(0, 2):
                ribs(m, x, 5.78, z, bow, 6, 0.40, 0.11, start=np.pi / 6, name="reactor rib", far=(0, 2, 4, 6))
            r_, h = bow[-1]
            big(m, [x, 5.72 + h, z], [(r_ + 0.18, 0), (r_ + 0.18, 0.30), (r_ - 0.12, 0.36)], "enamel", 20, None, (0, 1, 2), (0, 2))
            big(m, [x, 6.02 + h, z], [(r_ - 0.12, 0), (0.55, 0.26), (0.02, 0.36)], "plasma", 20, None, (0, 1, 2), (0, 2))
        for t in np.linspace(0, 2 * np.pi, 7)[:-1] + np.pi * 2 / 3:    # the first one stands in the light: the others wear its picture
            c, q = np.cos(t), np.sin(t)
            with m.only(0, 2):
                buttress(m, (x + 2.2 * c, z + 2.2 * q), (c, q), 0.42, 0.4, 5.5, 0.44, 0.30, name="reactor pillar", bevel=0.04)
    # The pipe between them.
    m.tube([-1.15, 4.75, -0.55], [1.15, 4.75, -0.55], 0.50, "plasma", 14, ends=False)
    for x in (-0.55, 0.55):
        with m.only(0, 2), m.same("hoop"):
            m.tube([x - 0.16, 4.75, -0.55], [x + 0.16, 4.75, -0.55], 0.66, "enamel", 14)
    # The control house, with a fan that turns.
    house = cut(-1.55, 1.55, 1.05, 3.75, 0.4, 0.05, 0.05, 0.4)
    walls = flat_house(m, house, 0.4, 2.55, 3.0, 0.24, 0.42)
    window(m, walls[6], (0.42, 0.92), (0.40, 0.74)), window(m, walls[6], (0.08, 0.32), (0.02, 0.70), "shadow")
    fan(m, 0, 2.55, 2.4, 0.86, 0.52, "house fan", part=3, blade="enamel")
    # Behind: a tank for the coolant and its pipes.
    tank(m, 0, 0.4, -3.1, 0.92, 2.5)
    with m.only(0, 2):
        for s in (-1, 1):
            m.hose([[s * 0.8, 0.85, -3.6], [s * 4.6, 0.85, -3.6], [s * 5.2, 0.85, -3.3], [s * 5.45, 0.85, -2.6], [s * 5.45, 0.85, -1.4]], 0.21, "steel", 8)
    # Transformers at the front corners.
    for s in (-1, 1):
        with m.only(0, 2), m.same("transformer"):
            m.box([s * 4.55, 1.10, 3.05], [1.5, 1.4, 1.35], "pale", bevel=0.05)
            m.box([s * 4.55, 1.84, 3.05], [1.62, 0.12, 1.47], "team", bevel=0.03)
            for a in (-0.42, 0.42):
                m.lathe([s * 4.55 + a, 1.88, 3.05], [(0.16, 0), (0.12, 0.5), (0.05, 0.62)], "orange", 8)
            d.louvres(m, [[s * 4.55 - 0.7, 0.5, 3.73], [s * 4.55 + 0.7, 0.5, 3.73], [s * 4.55 + 0.7, 1.7, 3.73], [s * 4.55 - 0.7, 1.7, 3.73]], (0.1, 0.9), (0.15, 0.85), 5, 0.05, "pale", 0)
    for s in (-1, 1):
        lamp_post(m, s * 2.5, 0.4, 3.9)
    _powered(m)
    return m


def _powered(m):
    """The Fusion Plant: pipes that sweat, transformers that leak, a crew that waits."""
    g = 0.4
    for s in (-1, 1):
        for t in np.arange(8) * np.pi / 4 + 0.2 * s: m.stain("water", [s * 3.2 + 2.5 * np.cos(t), 5.6, -0.55 + 2.5 * np.sin(t)], 1.5, 0.7), m.stain("rust", [s * 3.2 + 2.45 * np.cos(t + 0.35), 1.5, -0.55 + 2.45 * np.sin(t + 0.35)], 1.0, 0.4)
        for t in np.arange(6) * np.pi / 3: m.stain("water", [s * 3.2 + 1.9 * np.cos(t), 7.2, -0.55 + 1.9 * np.sin(t)], 1.4, 0.6)
        m.stain("oil", [s * 4.55, g, 2.5], 0.95), m.stain("rust", [s * 4.55 + 0.4, 1.8, 3.75], 1.1, 0.5), m.stain("rust", [s * 5.45, 0.8, -1.6], 0.6, 0.6)
        y_.railing(m, [[s * 5.7, g, 3.0], [s * 5.7, g, 1.2]], 0.85)
        m.sign("power", [s * 4.55 + 0.42, 0.85, 3.79], [0, 0, 1], 0.36, last=1)
    y_.cooler(m, [1.58, 1.55, 1.7], [1, 0, 0], 0.7, 0.52), y_.downpipe(m, (-1.56, 1.35), (-1, 0), g, 2.6, 0.06), y_.drain(m, -2.0, g, 1.35, 0.4, 0.4)
    y_.aerial(m, 1.25, 2.6, 1.35, 1.7, 4), y_.seat(m, 0.95, g, 4.05, 0.0, 1.1, False), y_.pots(m, -1.9, g, 3.6, (0, 0, -1), 2)
    y_.barrels(m, 1.95, g, -3.55, "drum_blue", 0.2, 4), y_.drum(m, -1.75, g, -3.75, 0.45, 0.45, 0.4), y_.crate(m, 5.35, g, 0.4, (0.65, 0.5, 0.8), 0.1)
    y_.manhole(m, 1.9, g, 3.3, 0.28), y_.poster(m, "habit", [-1.585, 1.7, 2.75], [-1, 0, 0], 0.62, False)
    m.stain("water", [0, 2.7, 3.78], 1.9, 1.2), m.stain("tyres", [2.9, g, 4.6], [2.9, g, 2.0], 0.9)


# ---- Brine Extractor ----

def extractor():
    """NATO's extractor: a white tripod over a glowing vent. A pipe with blue collars brings the brine up, and the steam turns a large wheel on top."""
    m = Forge(1024, 97)
    m.told, m.stood, m.recast, m.foot = True, True, True, 0.38
    m.slab(cut(-4.58, 4.58, -4.58, 4.58, 2.65), 0, 0.38, "apron", "apron", inset=0.02, bevel=0.05)
    # The vent in its collar.
    big(m, [0, 0.36, 0.35], [(2.72, 0), (2.62, 0.48), (2.24, 0.52), (2.16, 0.06)], ["enamel", "enamel", "dark"], 24, None, (0, 1, 2, 3), (0, 1))
    m.disc([0, 0.43, 0.35], UP, 2.25, "magma", 20)
    with m.only(0, 2):
        for t in np.linspace(0, 2 * np.pi, 9)[:-1] + np.pi / 8:
            m.place(2.44 * np.sin(t), 0.90, 0.35 + 2.44 * np.cos(t), t)
            with m.same("collar plate"):
                m.box([0, 0, 0], [0.85, 0.12, 0.46], "stripes")
    m.place()
    # Three legs, one behind, so that the vent is open to the front.
    for x, z in ((-3.35, 1.75), (3.35, 1.75), (0, -3.55)):
        a = np.arctan2(x, z)
        with m.same("tripod"):
            m.place(x, 0.36, z, a)
            m.box([0, 0.42, 0], [1.25, 0.84, 1.25], "concrete", taper=(0.75, 0.75), bevel=0.06)
        m.place()
        top = np.array([x, 0, z]) * 0.36 + [0, 8.6, 0]
        m.tube([x, 0.9, z], top, 0.46, "enamel", 4, False, ends=False, thin=0.40, bevel=0.05)
        mid = np.array([x, 0.9, z]) * 0.5 + top * 0.5
        with m.only(0, 1):
            m.tube(mid, [0, 5.2, 0.2], 0.10, "gun", 6, ends=False)
    # The pipe in the middle, with its collars.
    m.lathe([0, 0.4, 0.1], [(0.95, 0), (0.70, 0.9), (0.62, 1.2), (0.62, 8.2)], ["rust", "gun", "pale"], 14)
    for y in (2.3, 4.5, 6.7):
        with m.same("collar"):
            m.lathe([0, y, 0.1], [(0.66, 0), (0.92, 0.10), (0.92, 0.60), (0.66, 0.70)], "team", 14)
    # The head: a round deck, a blue drum, and the wheel in its ring.
    big(m, [0, 8.3, 0], [(1.35, -0.30), (2.20, 0.05), (2.20, 0.30), (1.95, 0.32)], "enamel", 24, None, (0, 1, 2, 3), (0, 2))
    big(m, [0, 8.6, 0], [(1.92, 0), (1.92, 0.75)], "team", 24)
    fan(m, 0, 9.25, 0, 1.72, 0.62, "wheel", ring="team", part=3, blade="team")
    with m.only(0, 1):
        for t in np.linspace(0, 2 * np.pi, 7)[:-1]:
            m.place(1.94 * np.sin(t), 8.98, 1.94 * np.cos(t), t)
            with m.same("head window"):
                m.box([0, 0, 0], [0.7, 0.32, 0.08], "beam")
    m.place()
    # Tanks for the brine.
    tank(m, 3.05, 0.38, -1.75, 1.22, 3.0), tank(m, -3.05, 0.38, -1.65, 0.95, 2.1)
    with m.only(0, 2):
        m.hose([[0.4, 5.15, 0.0], [1.6, 5.15, -0.8], [2.9, 5.0, -1.7], [3.05, 4.5, -1.75], [3.05, 3.7, -1.75]], 0.19, "orange", 7)
        m.hose([[-0.4, 3.4, 0.0], [-1.8, 3.4, -0.9], [-2.95, 3.35, -1.6], [-3.05, 3.1, -1.65], [-3.05, 2.6, -1.65]], 0.16, "orange", 7)
        m.box([-1.75, 0.95, 3.7], [1.2, 1.15, 0.8], "pale", bevel=0.05)
        m.box([-1.75, 1.56, 3.7], [1.35, 0.12, 0.95], "team", bevel=0.03)
    with m.only(0, 2):
        m.tube([1.5, 9.4, -1.5], [1.5, 10.8, -1.5], 0.06, "gun", 4)
        m.lathe([1.5, 10.6, -1.5], [(0.14, 0), (0.14, 0.24)], "red", 6, cap="red")
    lamp_post(m, 1.6, 0.38, 4.0), lamp_post(m, 4.1, 0.38, 0.0)
    _drilled(m)
    return m


def _drilled(m):
    """The Brine Extractor: salt where brine has dried, rust below each collar, mud around the vent."""
    g = 0.38
    for y in (2.3, 4.5, 6.7):
        for t in (0.3, 1.7, 3.4, 4.9): m.stain("rust", [0.7 * np.sin(t), y, 0.1 + 0.7 * np.cos(t)], 1.7, 0.4)
    for x, z in ((-3.35, 1.75), (3.35, 1.75), (0, -3.55)): m.stain("rust", [x * 0.95, 2.6, z * 0.95], 1.9, 0.7), m.stain("lime", [x, 1.25, z], 0.9, 1.3), m.stain("bare", [x, g, z], 1.3)
    for x, h, r in ((3.05, 3.38, 1.22), (-3.05, 2.48, 0.95)):
        for t in np.arange(6) * np.pi / 3: m.stain("lime" if int(t * 2) % 2 else "rust", [x + r * np.sin(t), h, -1.7 + r * np.cos(t)], h * 0.7, 0.45)
    m.stain("earth", [0, g, 2.6], 1.8), m.stain("oil", [-1.6, g, 3.2], 0.8), m.stain("wet", [1.7, g, -2.6], 1.0), m.stain("soot", [0, 9.4, 0], 2.0)
    y_.ladder(m, (4.27, -1.75), (1, 0, 0), g, 3.3, 0.4), y_.fuse_box(m, [-1.75, 1.1, 4.1], [0, 0, 1], 0.5, 0.6, 0.4)
    y_.barrels(m, -4.05, g, 0.0, "drum_ochre", 0.1, 3, False), y_.crate(m, 1.5, g, 3.85, (0.75, 0.5, 0.55), 0.2), y_.drum(m, 0.35, g, 4.1, 0.36, 0.38, 0.9)
    y_.pipe_run(m, [[3.05, 0.75, -2.9], [3.05, 0.75, -3.3], [2.2, 0.75, -3.75], [1.6, 0.75, -3.95], [1.6, g, -3.95]], 0.10, "steel", True, True)
    y_.railing(m, [[-1.9, g, 2.95], [-2.6, g, 1.9]], 0.8)


# ---- Airfield ----

def flightpad(s):
    """The middle of a landing pad: dark, with a white ring and a large H."""
    x, z = (s.P[..., 0] + 6.5) % 13 - 6.5, s.P[..., 2]
    ring = smooth(0.20, 0.13, np.abs(np.hypot(x, z) - 3.95))
    h = np.maximum((np.abs(np.abs(x) - 1.15) < 0.36) * (np.abs(z) < 1.95), (np.abs(z) < 0.34) * (np.abs(x) < 1.3))
    white = np.maximum(ring, h) * (0.80 + 0.20 * smooth(0.3, 0.5, noise(s.P, 0.4, 8)))
    burnt = smooth(3.2, 0.4, np.hypot(x, z)) * smooth(0.35, 0.70, noise(s.P, 1.3, 81)) * 0.30
    return (np.array([0.205, 0.215, 0.235]) * (0.92 + 0.16 * noise(s.P, 0.8, 9) - burnt)[..., None]) * (1 - white[..., None]) + 0.86 * white[..., None], 0.9, 0.0, 0, 0


setattr(paints.Paint, "flightpad", staticmethod(flightpad))
paints.SOFT.add("flightpad")


def landing(s):
    """The ground of a field or a works: the slabs of the apron, but lighter."""
    colour, rough, metal, glow, lift = apron(s)
    return np.asarray(colour) * 1.16, rough, metal, glow, lift


paints.Paint.landing = staticmethod(landing)
paints.PAINTED.add("landing")
CONTROL = (9.3, -12.25)


def airfield():
    """NATO's airfield: three dark pads with broad blue rings, a striped vault for the jets, and a tower whose great blue hat turns a radar."""
    m = Forge(1024, 98)
    # The deck. Jets stand on it, so its heights and pads are those of the rules: see World.Air.PadAt and Shift in game/BuildingModels.cs.
    m.slab(cut(-20, 20, -6.95, 6.95, 1.5, 0.8, 0.8, 1.5), 0, 0.5, "landing", "landing", inset=0.004, bevel=0.06)
    for x in (-13, 0, 13):
        with m.same("landing pad"):
            big(m, [x, 0.5, 0], [(5.55, 0), (5.45, 0.085), (4.55, 0.085)], ["enamel", "team"], 32, None, (0, 1, 2), (0, 2))
        m.lathe([x, 0.585, 0], [(4.56, 0), (0.01, 0)], "flightpad", 32)    # not shared: its picture depends on the place
        for k in range(8):
            t = (k + 0.5) * np.pi / 4
            a, b = x + 5.0 * np.sin(t), 5.0 * np.cos(t)
            with m.only(0, 1), m.same("pad light"):
                m.lathe([a, 0.58, b], [(0.26, 0), (0.20, 0.09)], "beam", 8, cap="beam")
            with m.only(2, 2), m.same("far pad light"):
                m.face([[a - 0.3, 0.60, b + 0.3], [a + 0.3, 0.60, b + 0.3], [a + 0.3, 0.60, b - 0.3], [a - 0.3, 0.60, b - 0.3]], "beam")
    for k, x in enumerate((-7.0, 6.0, 17.9)):
        m.write(words(str(k + 1)), [x, 0.5, 5.2], UP, [0, 0, -1], 2.3, colour=(0.12, 0.13, 0.15), strong=0.95)
    m.face([[-18.2, 0.512, -5.70], [18.2, 0.512, -5.70], [18.2, 0.512, -5.98], [-18.2, 0.512, -5.98]], "yellow")    # the line along which they are towed
    # The ground behind, and the hall of the jets: a vault of four bays.
    m.slab(cut(-15.6, 17.0, -16.2, -6.8, 0.1, 1.2, 1.2, 0.1), 0, 0.4, "landing", "landing", bevel=0.05)
    cx = -8.7
    bow = bow_of(cx, 6.15, 0.4, 1.7, 5.9)
    edges = np.linspace(-15.75, -8.3, 5)
    for k in range(4):
        vault(m, bow, edges[k], edges[k + 1], "enamel" if k % 2 else "team")
    for k, z in enumerate(edges):
        if k in (0, 4):
            arch(m, bow, z - 0.27, z + 0.27, 0.27, name="hall rib")
        else:
            with m.only(0, 2):
                arch(m, bow, z - 0.27, z + 0.27, 0.27, name="inner hall rib")
    gable(m, bow, -15.75, -1, "enamel")
    for k in (0, 1, 2, 3):
        skylight(m, cx, 5.68, (edges[k] + edges[k + 1]) / 2, 1.9, 1.05, 0.55, name="hall ridge")
    d.louvres(m, [[-5.4, 0.4, -15.75], [-12.0, 0.4, -15.75], [-12.0, 5.0, -15.75], [-5.4, 5.0, -15.75]], (0.2, 0.8), (0.35, 0.75), 7, 0.10, "pale", 0.10)
    # Its mouth: a dark hall with lamps, and two leaves of the door that stand open.
    gable(m, bow, -8.35, 1, "workshop")
    for s in (-1, 1):
        with m.same(f"leaf {s}"):
            m.box([cx + s * 4.75, 2.1, -7.95], [2.3, 3.4, 0.34], "enamel", bevel=0.05)
            m.box([cx + s * 4.75, 2.35, -7.76], [1.8, 1.5, 0.08], "team", bevel=0.02)
            m.box([cx + s * 4.75, 0.75, -7.76], [2.2, 0.55, 0.08], "stripes", bevel=0.02)
    # The house below the tower, with a sunken roof.
    house = cut(1.2, 13.6, -14.6, -8.3, 1.0, 0.8, 0.8, 1.0)
    walls = flat_house(m, house, 0.4, 3.35, 4.1, 0.42, 0.75)
    joints(m, walls[0::2])
    for a in (0.05, 0.24, 0.43, 0.62, 0.81):
        window(m, walls[6], (a, a + 0.14), (0.34, 0.70))
    window(m, walls[0], (0.2, 0.8), (0.34, 0.70)), window(m, walls[2], (0.1, 0.4), (0.34, 0.70)), window(m, walls[4], (0.2, 0.8), (0.34, 0.70))
    for x in (1.9, 5.0, 12.9):
        with m.only(0, 2):
            buttress(m, (x, -14.5), (0, -1), 0.6, 0.4, 4.4, 0.95, 0.35, name="house pillar")
    skylight(m, 5.2, 3.35, -11.3, 1.5, 4.0)
    fan(m, 2.95, 3.35, -10.2, 0.85, 0.5)
    aircon(m, 2.95, 3.35, -12.8, 1.7, 1.3, 0.9)
    # The passage from the hall to the house, under glass.
    with m.only(0, 2):
        skylight(m, -0.7, 0.4, -11.6, 3.0, 3.6, 1.5, np.pi / 2, "passage")
    # The tower: a waisted shaft, a cab of glass that leans out, and a great blue roof.
    tx, tz = CONTROL
    big(m, [tx, 3.3, tz], [(2.25, 0), (2.15, 0.6), (1.60, 0.9), (1.45, 4.2), (2.55, 5.6), (2.70, 5.85)], "enamel", 24, None, (0, 2, 3, 5), (0, 3, 5))
    big(m, [tx, 9.1, tz], [(2.52, 0), (3.05, 1.6)], "aqua", 24)
    big(m, [tx, 10.62, tz], [(3.2, 0), (3.72, 0.10), (3.72, 0.48), (3.35, 0.62)], "enamel", 24, None, (0, 1, 2, 3), (1, 2, 3))
    big(m, [tx, 11.2, tz], [(3.37, 0), (2.4, 0.36), (1.1, 0.58)], "team", 24, "team", (0, 1, 2), (0, 2))
    big(m, [tx, 6.2, tz], [(1.52, 0), (1.72, 0.08), (1.72, 0.72), (1.52, 0.80)], "team", 24, None, (1, 2, 3), ())
    with m.only(0, 1):
        for t in np.arange(8) * np.pi / 4:
            c, s = np.cos(t), np.sin(t)
            m.tube([tx + 2.55 * c, 9.1, tz + 2.55 * s], [tx + 3.09 * c, 10.7, tz + 3.09 * s], 0.10, "enamel", 6, ends=False)
    m.part = 3
    m.lathe([tx, 11.7, tz], [(0.40, 0), (0.30, 0.55)], "gun", 10, cap="gun")
    m.place(tx, 12.75, tz, 0, -0.30)
    curve = [[[x, h, 0.07 * x * x] for x in np.linspace(-2.1, 2.1, 7)] for h in (-0.45, 0.62)]
    m.sheet(curve, "enamel", coarse=(range(2), (0, 2, 3, 4, 6)))
    m.sheet([[[p[0], p[1], p[2] - 0.14] for p in row[::-1]] for row in curve], "team", coarse=(range(2), (0, 2, 3, 4, 6)))
    m.box([0, 0.66, 0.05], [4.2, 0.13, 0.30], "enamel"), m.box([0, 0.05, -0.32], [0.6, 0.55, 0.45], "gun", bottom=True)
    m.place()
    m.part = 0
    # Fuel, and the truck that brings it to the pads.
    tank(m, 15.45, 0.4, -13.9, 1.32, 2.6), tank(m, 15.45, 0.4, -10.6, 1.32, 2.6)
    with m.only(0, 2):
        m.hose([[15.45, 0.75, -9.4], [15.45, 0.75, -8.0], [12.5, 0.75, -7.5], [9.0, 0.75, -7.5]], 0.16, "orange", 6)
        m.place(-6.5, 0.5, -4.35, np.pi / 2)
        m.tube([0, 1.42, -2.2], [0, 1.42, 1.0], 0.86, "team", 12, bevel=0.03)
        m.box([0, 0.55, -0.4], [1.5, 0.35, 4.6], "gun", bevel=0.02)
        m.box([0, 1.20, 1.85], [1.75, 1.35, 1.2], "enamel", bevel=0.06, taper=(0.9, 0.75))
        m.face([[-0.70, 1.25, 2.40], [0.70, 1.25, 2.40], [0.66, 1.75, 2.33], [-0.66, 1.75, 2.33]], "gun")
        with m.only(0, 1):
            for z in (-1.7, -0.6, 1.8):
                m.tube([-0.85, 0.42, z], [0.85, 0.42, z], 0.42, "rubber", 10)
        m.place(6.4, 0.5, -4.5, 1.2)
        m.box([0, 0.55, 0], [1.3, 0.6, 2.2], "yellow", bevel=0.05), m.box([0, 1.0, -0.4], [1.1, 0.5, 0.8], "yellow", "gun", bevel=0.04)
        m.place()
    # Walls that turn the hot wind of the engines, lamps, and a windsock.
    for x in (3.4, 7.2, 11.0, 14.8):
        with m.same("blast wall"):
            m.solid([[[x - 1.7, 0.5, -6.0 - 0.3], [x + 1.7, 0.5, -6.3], [x + 1.7, 1.75, -6.85], [x - 1.7, 1.75, -6.85]], [[x + 1.7, 0.4, -7.0], [x - 1.7, 0.4, -7.0], [x - 1.7, 1.75, -6.95], [x + 1.7, 1.75, -6.95]], [[x - 1.7, 1.75, -6.85], [x + 1.7, 1.75, -6.85], [x + 1.7, 1.75, -6.95], [x - 1.7, 1.75, -6.95]],
                     [[x + 1.7, 0.5, -6.3], [x + 1.7, 0.4, -7.0], [x + 1.7, 1.75, -6.95], [x + 1.7, 1.75, -6.85]], [[x - 1.7, 0.4, -7.0], [x - 1.7, 0.5, -6.3], [x - 1.7, 1.75, -6.85], [x - 1.7, 1.75, -6.95]]], "enamel")
    for x in (-19.0, 19.0):
        with m.only(0, 2), m.same("light mast"):
            m.tube([x, 0.5, -6.2], [x, 7.0, -6.2], 0.17, "enamel", 6, ends=False)
            m.box([x, 7.1, -6.05], [1.9, 0.75, 0.35], "enamel", bottom=True, bevel=0.03)
            m.face([[x - 0.8, 6.85, -5.86], [x + 0.8, 6.85, -5.86], [x + 0.8, 7.35, -5.86], [x - 0.8, 7.35, -5.86]], "white_lamp")
    with m.only(0, 2):
        m.tube([17.2, 0.5, -6.4], [17.2, 4.2, -6.4], 0.09, "enamel", 5)
        m.tube([17.2, 4.0, -6.4], [18.9, 3.7, -5.9], 0.36, "orange", 8, thin=0.20)
    return m


# ---- Radar Uplink ----

def radar():
    """NATO's radar: a slender tower on four white legs, a round room of glass with a blue roof, and on it a great dish with a blue rim that searches the sky."""
    m = Forge(1024, 99)
    m.slab(cut(-3.96, 3.96, -3.96, 3.96, 1.0), 0, 0.38, "apron", "apron", inset=0.015, bevel=0.05)
    # The house at its foot.
    house = cut(-2.75, 2.75, -2.75, 2.75, 1.3)
    walls = flat_house(m, house, 0.38, 2.35, 2.85, 0.30, 0.50)
    window(m, walls[6], (0.62, 0.92), (0.30, 0.66)), window(m, walls[6], (0.12, 0.46), (0.02, 0.66), "shadow")
    window(m, walls[0], (0.2, 0.8), (0.30, 0.66)), window(m, walls[4], (0.2, 0.8), (0.30, 0.66))
    d.louvres(m, walls[2], (0.2, 0.8), (0.2, 0.7), 6, 0.08, "pale", 0.06)
    # The shaft with rings of light, and its four legs.
    big(m, [0, 2.3, 0], [(1.35, 0), (1.15, 0.5), (1.05, 4.4)], "enamel", 18, None, (0, 1, 2), (0, 2))
    for y in (3.3, 4.4, 5.5):
        with m.only(0, 2), m.same("ring of light"):
            m.lathe([0, y, 0], [(1.12, 0), (1.26, 0.06), (1.26, 0.38), (1.12, 0.44)], ["enamel", "beam", "enamel"], 14)
    for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1)):
        with m.same("foot of a leg"):
            m.place(a * 3.05, 0.38, b * 3.05, np.arctan2(a, b))
            m.box([0, 0.35, 0], [1.15, 0.7, 1.15], "concrete", taper=(0.75, 0.75), bevel=0.05)
        m.place()
        with m.same("leg of the tower"):
            m.tube([a * 3.05, 0.8, b * 3.05], [a * 1.60, 7.05, b * 1.60], 0.42, "enamel", 4, False, ends=False, thin=0.34, bevel=0.04)
    # The room of glass.
    big(m, [0, 6.35, 0], [(1.05, 0), (2.55, 0.65), (2.75, 0.85), (2.75, 1.0)], ["enamel", "team", "team"], 24, None, (0, 1, 3), (0, 3))
    big(m, [0, 7.33, 0], [(2.58, 0), (2.92, 1.0)], "aqua", 24)
    big(m, [0, 8.28, 0], [(3.0, 0), (3.32, 0.08), (3.32, 0.36), (3.05, 0.46)], "enamel", 24, None, (0, 1, 2, 3), (1, 2, 3))
    big(m, [0, 8.70, 0], [(3.07, 0), (1.9, 0.30), (0.9, 0.42)], "team", 24, "team", (0, 1, 2), (0, 2))
    # The dish. It looks up aslant, so that from above one sees into it.
    m.part = 3
    m.lathe([0, 9.05, 0], [(0.85, 0), (0.70, 0.30), (0.52, 1.0)], "enamel", 12, cap="gun")
    m.box([0, 10.15, -0.75], [1.5, 0.9, 1.1], "gun", bottom=True, bevel=0.06)
    m.place(0, 10.25, -0.35, 0, 0.80)
    bowl = [(2.92, 0.98), (2.42, 0.66), (1.75, 0.34), (0.9, 0.09), (0.02, 0.0)]
    ring = lambda r, h, n: [[r * np.cos(t), h, -r * np.sin(t)] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    n = 26
    m.sheet([ring(r, h, n) for r, h in bowl[:2]], "team", True, 60)
    m.sheet([ring(r, h, n) for r, h in bowl[1:]], "enamel", True, 60, coarse=((0, 1, 3), range(0, n, 2)))
    m.sheet([ring(r, h, n) for r, h in ((2.92, 0.80), (2.98, 0.84), (2.98, 0.96), (2.92, 0.98))], "enamel", True, 30, coarse=((0, 1, 2, 3), range(0, n, 2)))
    m.sheet([ring(r, h - 0.18, n) for r, h in bowl[::-1]], "enamel", True, 60, coarse=((0, 1, 3, 4), range(0, n, 2)))
    with m.baked():
        for r, h in ((1.75, 0.35), (2.42, 0.67)):
            m.hose([*ring(r, h, 24), ring(r, h, 24)[0]], 0.035, "seam")
        for t in np.arange(8) * np.pi / 4:
            m.hose([[r * np.cos(t), h + 0.01, r * np.sin(t)] for r, h in bowl[:4]], 0.03, "seam")
    for t in np.arange(3) * 2 * np.pi / 3 + np.pi / 2:
        with m.only(0, 2):
            m.tube([2.0 * np.cos(t), 0.45, 2.0 * np.sin(t)], [0, 2.15, 0], 0.08, "gun", 5, ends=False)
    m.lathe([0, 1.95, 0], [(0.20, 0), (0.42, 0.12), (0.42, 0.40), (0.12, 0.62)], ["gun", "orange", "orange"], 10, cap="orange")
    m.place()
    m.part = 0
    with m.only(0, 2):
        m.box([-1.9, 2.75, -1.2], [0.9, 0.8, 1.0], "pale", bevel=0.04), m.box([1.9, 2.75, 1.0], [0.9, 0.8, 1.0], "pale", "team", bevel=0.04)
    d.crate(m, 3.2, 0.38, 0.4, (0.8, 0.8, 1.3), "green", "stores")
    lamp_post(m, 0.9, 0.38, 3.6), lamp_post(m, -0.9, 0.38, 3.6)
    return m


# ---- Gold Refinery ----

def golden(s):
    """High panes with golden light behind them, brightest below, where the furnaces are."""
    bar = np.maximum(np.maximum(lines(s.a, 1.14, 0.08), lines(s.b, 1.40, 0.08)), 1 - smooth(0.05, 0.11, s.edge))
    light = 0.62 + 0.45 * smooth(1.0, 0.0, s.b / np.maximum(s.high, 0.1)) + 0.4 * (noise(s.P, 1.2, 161) - 0.5)
    colour = np.array([1.0, 0.66, 0.13]) * np.clip(light, 0.3, 1.1)[..., None]
    return colour * (1 - bar[..., None]) + 0.20 * bar[..., None], 0.25, 0.1, 0.42 * light * (1 - bar), 0.02 * bar


def melted(s):
    """Molten gold: a bright skin that breaks and is brighter still between its floes."""
    n = np.abs(noise(s.P, 1.5, 162) - 0.5) * 2
    crack = smooth(0.12, 0.0, n)[..., None]
    return np.array([0.80, 0.49, 0.0]) * (1 - crack) + np.array([1.0, 0.77, 0.12]) * crack, 0.6, 0.0, 0.50 + 0.05 * crack[..., 0], 0


def ore(s):
    """Gold as it comes from the trucks. It shines a little by itself, because the paint of a country also lies on what looks up."""
    fine, large = noise(s.P, 0.22, 143, 2), noise(s.P, 0.75, 144)
    return np.array([0.80, 0.51, 0.01]) * (0.45 + 0.50 * fine + 0.35 * large)[..., None], 0.55, 0.15, 0.40 + 0.12 * fine, 0.05 * fine


def bullion(s):
    return np.array([0.92, 0.66, 0.06]) * (0.88 + 0.2 * noise(s.P, 0.5, 163))[..., None], 0.40, 0.2, 0.24, 0


def sieve(s):
    """The wall of the drum: white plates full of holes, with gold behind them."""
    row = np.floor(s.b / 0.44)
    hole = smooth(0.16, 0.13, np.hypot((s.a + (row % 2) * 0.24) % 0.48 - 0.24, s.b % 0.44 - 0.22))
    plate = np.array([0.70, 0.52, 0.13])
    return plate * (1 - hole[..., None]) + np.array([1.0, 0.76, 0.16]) * hole[..., None], 0.5, 0.3, 0.05 + 0.28 * hole, -0.03 * hole


def bay_floor(s):
    colour, rough, metal, glow, lift = apron(s)
    dust = smooth(0.58, 0.78, noise(s.P, 0.5, 164))[..., None] * 0.5
    return np.asarray(colour) * 0.62 * (1 - dust) + np.array([0.70, 0.52, 0.12]) * dust, rough, metal, glow, lift


for _paint in (golden, melted, ore, bullion, sieve, bay_floor):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED.add("bay_floor")
paints.SOFT |= {"golden", "melted", "ore", "bullion"}


def rod(m, a, b, wide, high, material, top=None, bevel=0.0, ends="Zz"):
    """A beam with four sides from a to b, that stands upright."""
    a, b, before = np.asarray(a, float), np.asarray(b, float), (m.at, m.way)
    z = (b - a) / np.linalg.norm(b - a)
    x = np.cross(UP, z)
    x /= np.linalg.norm(x)
    m.at, m.way = m.way @ a + m.at, m.way @ np.stack([x, np.cross(z, x), z], 1)
    long = float(np.linalg.norm(b - a))
    m.box([0, 0, long / 2], [wide, high, long], material, top, bottom=True, bevel=bevel)
    m.at, m.way = before


def golden_top(m):
    """The last shape is gold that lies level. Its normals lean to the front, or the shader takes it for a roof and washes it with the paint of the country."""
    m.shapes[-1].lean = (0, 0.56, 0.8285)


def heap(m, x0, x1, z0, z1, y, high, count=14, seed=1, size=(0.22, 0.42), last=3):
    """Gold in a pile, with single lumps on it."""
    r = np.random.default_rng(seed)
    bump = lambda u, v: high * ((1 - abs(u) ** 2.2) * (1 - abs(v) ** 2.4)) * (0.88 + 0.18 * np.sin(5.1 * u + seed) * np.cos(4.3 * v + seed))
    at = lambda u, v: np.array([x0 + (x1 - x0) * (u + 1) / 2, y + bump(u, v), z0 + (z1 - z0) * (v + 1) / 2])
    with m.only(0, last):
        m.sheet([[at(u, v) for u in np.linspace(-1, 1, 9)] for v in np.linspace(1, -1, 9)], "ore", crease=80, coarse=(range(0, 9, 2), range(0, 9, 2)))
        golden_top(m)
    for n in range(count):
        p, k = at(*r.uniform(-0.78, 0.78, 2)), r.uniform(*size)
        with m.only(0, 2 if n < 6 else 1), m.same("lump"):
            m.place(*p, n * 1.7, 0.4 * np.sin(n * 2.3))
            m.box([0, 0.1 * k, 0], [1.7 * k, 1.2 * k, 1.5 * k], "bullion", taper=(0.6, 0.55))
        m.place()


def bars(m, x, y, z, turned=0.0, rows=(3, 2, 1), name="bars"):
    """Large bars of gold on a pallet, so large that one sees them from the field."""
    m.place(x, y, z, turned)
    with m.same(name):
        with m.only(0, 2):
            m.box([0, 0.10, 0], [0.86 * rows[0] + 0.2, 0.20, 2.2], "wood")
        for level_, count in enumerate(rows):
            for n in range(count):
                with m.only(0, 2):
                    m.box([(n - (count - 1) / 2) * 0.86, 0.45 + level_ * 0.50, 0], [0.80, 0.50, 1.95], "bullion", taper=(0.72, 0.86), bevel=0.03)
        with m.only(3, 3):
            m.box([0, 0.2 + 0.25 * len(rows), 0], [0.86 * rows[0], 0.5 * len(rows), 1.95], "bullion", taper=(0.4, 0.9))
    m.place()


def goldworks():
    """NATO's gold refinery: trucks tip their gold into a pit, a belt lifts it to the top of a round tower of golden glass, and there it melts in an open pool. In front turns the drum that sorts it."""
    m = Forge(1024, 161)
    m.rounder = 0.95
    bay, half, back = 5.5, 2.6, -0.4
    m.slab([(bay - half, 9.0), (bay - half, -9.0), (-9.8, -9.0), (-11, -7.8), (-11, 7.8), (-9.8, 9.0)], 0, 0.4, "landing", bevel=0.05)
    m.slab([(9.8, 9.0), (11, 7.8), (11, -7.8), (9.8, -9.0), (bay + half, -9.0), (bay + half, 9.0)], 0, 0.4, "landing", bevel=0.05)
    m.box([bay, 0.2, (back - 9) / 2], [half * 2, 0.4, back + 9], "landing", skip="xX")
    m.box([bay, 0.04, (back + 9) / 2], [half * 2, 0.08, 9 - back], "bay_floor", skip="xXz")
    # The bay: low walls with a blue top, and a gate.
    for s in (-1, 1):
        with m.same("wall of the bay"):
            m.box([bay + s * 2.95, 0.95, 2.7], [0.55, 1.10, 6.2], "enamel", bevel=0.05)
            m.box([bay + s * 2.95, 1.55, 2.7], [0.70, 0.18, 6.3], "team", bevel=0.03)
        with m.same("edge of the bay"):
            m.box([bay + s * 2.82, 0.43, 7.4], [0.44, 0.10, 3.1], "stripes")
        with m.same("post of the gate"):
            m.box([bay + s * 3.0, 2.65, 6.5], [0.75, 4.5, 1.0], "enamel", bevel=0.06, taper=(0.8, 0.8))
    m.box([bay, 5.25, 6.5], [7.2, 0.85, 1.25], "team", bottom=True, bevel=0.07)
    with m.only(0, 2):
        for x in (-1.6, 1.6):
            with m.same("light of the gate"):
                m.box([bay + x, 5.25, 7.14], [1.9, 0.30, 0.08], "beam", bottom=True)
    # The pit with its high heap of gold.
    pit = [(bay + 2.7, -0.4), (bay + 2.7, -3.9), (bay - 2.7, -3.9), (bay - 2.7, -0.4)]
    rim(m, pit, 0.32, 0.4, 1.8, 0.6, "enamel", "team", "shadow", 0.05)
    heap(m, bay - 2.4, bay + 2.4, -3.6, -0.7, 1.35, 1.75, 16, 5)
    # The hall behind it, a vault that lies across, with glass along its ridge.
    m.place(5.5, 0, -6.55, np.pi / 2)
    bow = bow_of(0, 2.15, 0.4, 2.5, 5.0)
    edges = np.linspace(-5.0, 5.0, 4)
    for k in range(3):
        vault(m, bow, edges[k], edges[k + 1], "enamel" if k % 2 else "team")
    for k, z in enumerate(edges):
        with m.only(0, 3 if k in (0, 3) else 2):
            arch(m, bow, z - 0.28, z + 0.28, 0.24, name=f"hall rib {k in (0, 3)}")
    gable(m, bow, -5.0, -1, "enamel"), gable(m, bow, 5.0, 1, "enamel")
    with m.only(0, 2):
        for z in (0.0,):
            m.box([0, 5.25, z], [1.1, 0.5, 2.4], "enamel", "golden", bevel=0.04)
        m.face([[-1.2, 0.5, 5.03], [1.2, 0.5, 5.03], [1.2, 3.2, 5.03], [-1.2, 3.2, 5.03]], "workshop")
    m.place()
    with m.only(0, 2):
        for x in (2.2, 8.8):
            with m.same("fan of the hall"):
                m.box([x, 4.98, -6.55], [1.7, 0.6, 1.7], "pale", bevel=0.04)
                m.lathe([x, 5.28, -6.55], [(0.72, 0), (0.72, 0.2), (0.60, 0.2), (0.58, 0.05)], ["gun", "gun", "dark"], 14, cap="black")
    # The tower: golden glass between white ribs, and the open pool on top.
    tx, tz = -6.4, -4.4
    big(m, [tx, 0.38, tz], [(3.75, 0), (3.65, 0.7), (3.15, 1.0)], "enamel", 28, None, (0, 1, 2), (0, 2))
    big(m, [tx, 1.3, tz], [(2.90, 0), (2.90, 8.6)], "golden", 28)
    for y in (4.0, 6.7):
        big(m, [tx, y, tz], [(2.90, 0), (3.12, 0.08), (3.12, 0.62), (2.90, 0.70)], "enamel", 28, None, (0, 1, 2, 3), ())
    big(m, [tx, 9.5, tz], [(2.90, 0), (3.72, 0.75), (3.72, 1.75), (3.45, 1.9), (2.75, 1.9), (2.62, 1.35)], ["enamel", "team", "team", "enamel", "dark"], 28, None, (0, 1, 2, 3, 4, 5), (0, 1, 3, 4, 5))
    m.disc([tx, 10.95, tz], UP, 2.68, "melted", 28)
    golden_top(m)
    for t in np.arange(8) * np.pi / 4 + np.pi / 8:
        c, q = np.cos(t), np.sin(t)
        with m.only(0, 2):
            buttress(m, (tx + 2.92 * c, tz + 2.92 * q), (c, q), 0.60, 0.4, 10.3, 0.72, 0.42, name="tower pillar", bevel=0.05)
    # Behind it a chimney for the steam.
    with m.only(0, 2):
        big(m, [-9.7, 0.4, -7.7], [(0.78, 0), (0.70, 0.6), (0.52, 1.0), (0.46, 12.0), (0.62, 12.2), (0.62, 13.2), (0.40, 13.2)], ["concrete", "concrete", "enamel", "enamel", "team", "gun"], 14, "black", (0, 3, 5, 6))
    with m.only(3, 3):
        m.tube([-9.7, 0.4, -7.7], [-9.7, 13.6, -7.7], 0.5, "enamel", 6)
    # The belt from the pit to the pool, on two frames, with a house for its motor.
    foot, top = np.array([4.1, 2.1, -2.5]), np.array([tx + 2.7, 12.0, tz + 0.1])
    rod(m, foot, top, 1.25, 0.34, "dark")
    way = (top - foot) / np.linalg.norm(top - foot)
    side = np.cross(UP, way)
    side /= np.linalg.norm(side)
    high = np.cross(way, side) * 0.19
    m.face([foot + high - side * 0.62, top + high - side * 0.62, top + high + side * 0.62, foot + high + side * 0.62], "ore")
    golden_top(m)
    for s in (-1, 1):
        with m.same("side of the belt"):
            rod(m, foot + side * s * 0.76 + [0, 0.12, 0], top + side * s * 0.76 + [0, 0.12, 0], 0.26, 0.78, "team", bevel=0.03)
    for t, spread in ((0.36, 0.5), (0.68, 0.8)):
        p = foot * (1 - t) + top * t
        for s in (-1, 1):
            with m.only(0, 2):
                m.tube([p[0], p[1] - 0.2, p[2] + s * 0.6], [p[0], 0.4, p[2] + s * (0.6 + spread)], 0.24, "enamel", 4, False, ends=False)
        with m.only(3, 3):
            m.box([p[0], p[1] / 2, p[2]], [0.35, p[1], 1.0], "enamel")
    m.box([tx + 2.55, 12.15, tz + 0.1], [1.9, 1.5, 2.5], "enamel", "team", bottom=True, bevel=0.07)
    # The drum, that turns over rollers in a cradle.
    dx, dy = -6.4, 2.75
    m.box([dx, 0.75, 3.1], [3.9, 0.70, 5.9], "pale", bevel=0.05)
    with m.only(0, 2):
        for z in (1.3, 4.9):
            for s in (-1, 1):
                with m.same("cradle"):
                    m.box([dx + s * 1.62, 1.45, z], [0.62, 1.1, 0.8], "gun", bevel=0.05)
    m.part = 3
    circle = lambda z, r, n: [[dx + r * np.cos(t), dy + r * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    n = 24
    m.sheet([circle(z, 1.58, n) for z in (0.7, 5.6)], "sieve", True, 60)
    with m.only(0, 2):
        m.sheet([circle(z, r, n) for z, r in ((5.6, 1.60), (5.65, 1.25), (4.7, 1.15))], "gun", True, 40)
    m.disc([dx, dy, 4.8], [0, 0, 1], 1.18, "ore", 18)
    m.disc([dx, dy, 0.72], [0, 0, -1], 1.58, "enamel", 18)
    for k, z in enumerate((0.98, 3.1, 5.25)):
        with m.same(f"hoop {k % 2}"), m.only(0, 3 if k == 1 else 2):
            m.sheet([circle(z + s, r, n) for s, r in ((-0.33, 1.58), (-0.33, 1.80), (0.33, 1.80), (0.33, 1.58))], "team" if k == 1 else "enamel", True, 30)
    for k in range(6):
        t = k * np.pi / 3
        with m.only(0, 2), m.same("rib of the drum"):
            m.tube([dx + 1.62 * np.cos(t), dy + 1.62 * np.sin(t), 0.8], [dx + 1.62 * np.cos(t), dy + 1.62 * np.sin(t), 5.4], 0.15, "enamel", 4, False, ends=False)
    m.part = 0
    bin_ = [(dx + 2.1, 8.6), (dx + 2.1, 6.2), (dx - 2.1, 6.2), (dx - 2.1, 8.6)]
    rim(m, bin_, 0.24, 0.4, 1.35, 0.6, "enamel", "team", "shadow", 0.04)
    heap(m, dx - 1.86, dx + 1.86, 6.44, 8.36, 1.0, 0.75, 9, 7, (0.18, 0.32), 2)
    # Between drum and bay: a round room with a blue roof, and gold that is ready to go.
    big(m, [-1.1, 0.4, 1.3], [(1.85, 0), (1.85, 1.1)], "enamel", 20)
    big(m, [-1.1, 1.5, 1.3], [(1.80, 0), (1.80, 0.95)], "aqua", 20)
    big(m, [-1.1, 2.42, 1.3], [(2.05, 0), (2.05, 0.24)], "enamel", 20)
    big(m, [-1.1, 2.66, 1.3], [(2.05, 0), (1.35, 0.55), (0.55, 0.80), (0.02, 0.84)], "team", 20, None, (0, 1, 3), (0, 3))
    bars(m, -2.4, 0.4, 6.6), bars(m, 0.8, 0.4, 6.9, 0.10)
    bars(m, 0.95, 0.4, 4.2, np.pi / 2 + 0.05, (2, 1), "few bars")
    for x, z in ((-10.3, 0.6), (2.0, 8.5), (10.2, 7.6)):
        lamp_post(m, x, 0.4, z)
    tank(m, 9.75, 0.4, -2.2, 0.95, 2.2)
    with m.only(0, 2):
        m.box([9.8, 0.95, 2.2], [1.4, 1.1, 2.4], "pale", "team", bevel=0.05)
    return m


# ---- Oil Refinery ----

def oil(s):
    """Raw oil: black, with the sheen of the sky on it."""
    n = noise(s.P, 1.1, 171)
    sheen = smooth(0.52, 0.62, n)[..., None] * 0.6
    return np.array([0.045, 0.040, 0.045]) * (1 - sheen) + np.array([0.16, 0.20, 0.30]) * sheen, 0.16, 0.1, 0, 0


def flame(s):
    """Burning gas: bright below, orange above."""
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)[..., None]
    return np.array([0.95, 0.55, 0.06]) * (1 - up) + np.array([0.85, 0.20, 0.0]) * up, 0.8, 0.0, 0.85, 0


for _paint in (oil, flame):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"oil", "flame"}


def oilworks():
    """NATO's oil refinery: three white columns like the pipes of an organ, two great balls of gas with blue caps, a cooler with a wide fan, orange pipes between them, and a flame."""
    m = Forge(1024, 162)
    m.rounder = 0.68
    m.slab(cut(-9, 9, -7, 7, 1.2), 0, 0.4, "landing", "landing", inset=0.008, bevel=0.05)
    # The columns, each with blue bands and platforms.
    columns = ((-6.75, -4.3, 1.50, 13.3), (-3.05, -4.5, 1.18, 10.4), (-0.15, -4.4, 0.92, 7.7))
    for k, (x, z, r, high) in enumerate(columns):
        big(m, [x, 0.4, z], [(r * 1.42, 0), (r * 1.38, 0.6), (r, 1.4), (r, high - 1.2), (r * 1.02, high - 1.2), (r * 0.80, high - 0.55), (r * 0.42, high - 0.3), (r * 0.42, high)], ["concrete", "enamel", "enamel", "team", "team", "team", "gun"], 20 - 2 * k, "black", (0, 1, 2, 3, 5, 6, 7), (0, 3, 6))
        count = 3 if k == 0 else 2 if k == 1 else 1
        for n in range(count):
            y = 2.0 + (high - 2.8) * (n + 0.75) / (count + 0.35)
            with m.same(f"platform {k}"):
                big(m, [x, y, z], [(r, -0.45), (r + 0.50, -0.08), (r + 0.50, 0.14), (r, 0.14)], ["enamel", "enamel", "lead"], 18, None, (0, 2, 3), (1, 2))
                big(m, [x, y + 0.7, z], [(r, 0), (r + 0.06, 0.05), (r + 0.06, 0.95), (r, 1.0)], "team", 18, None, (1, 2), (1, 2))
                with m.only(0, 1), m.thin():
                    points = [[x + (r + 0.46) * np.sin(t), y + 0.62, z + (r + 0.46) * np.cos(t)] for t in np.linspace(0, 2 * np.pi, 13)]
                    m.hose(points, 0.035, "yellow", 4)
    with m.only(0, 2):
        for (x, z, r, high), (x2, z2, r2, high2) in zip(columns[:-1], columns[1:]):    # what comes out on top goes into the next one
            y, y2, mid = high + 0.3, high2 - 2.3, (x + r + x2 - r2) / 2
            m.hose([[x, y, z], [x, y + 0.75, z], [x + 0.4, y + 1.0, z], [mid - 0.4, y + 1.0, z], [mid, y + 0.6, z], [mid, y2 + 0.4, z2], [mid + 0.2, y2, z2], [x2 - r2 + 0.1, y2, z2]], 0.27, "orange", 7)
        x, z, r, high = columns[2]
        m.hose([[x, high + 0.3, z], [x, high + 1.0, z], [x + 0.4, high + 1.25, z], [1.3, high + 1.25, z], [1.75, high + 0.8, z], [1.75, 3.4, z], [1.75, 2.9, z + 0.6], [1.75, 2.9, -1.6]], 0.25, "orange", 7)
    # Two balls full of gas on their legs.
    for x, z in ((5.95, 2.25), (5.95, -3.85)):    # the front one first: the other wears its picture
        y, r = 3.55, 2.60
        low = [(r * np.cos(t), r * np.sin(t)) for t in np.linspace(-1.30, 0.28, 7)]
        cap = [(r * 1.015 * np.cos(t), r * 1.015 * np.sin(t)) for t in np.linspace(0.40, 1.36, 6)]
        with m.same("ball"):
            big(m, [x, y, z], low, "enamel", 26, None, (0, 2, 4, 6), (0, 3, 6))
            big(m, [x, y, z], [(r * 0.96, 0.66), (r * 1.07, 0.72), (r * 1.05, 1.05), (r * 0.94, 1.10)], "enamel", 26, None, (0, 1, 2, 3), (0, 1, 3))
            big(m, [x, y, z], cap, "team", 26, None, (0, 2, 4, 5), (0, 3, 5))
            with m.only(0, 2):
                ribs(m, x, y, z, cap, 6, 0.36, 0.10, name="ball rib", far=(0, 2, 5))
            big(m, [x, y + r - 0.12, z], [(0.72, 0), (0.72, 0.24), (0.40, 0.30), (0.40, 0.62)], ["enamel", "enamel", "gun"], 14, "gun", (0, 1, 2, 3), (0, 1))
        for t in (np.arange(6) + 0.5) * np.pi / 3:
            with m.only(0, 2), m.same("leg of a ball"):
                m.tube([x + 2.52 * np.sin(t), 0.4, z + 2.52 * np.cos(t)], [x + 2.52 * np.sin(t), y + 0.2, z + 2.52 * np.cos(t)], 0.24, "enamel", 6, ends=False)
        with m.only(3, 3):
            m.lathe([x, 0.4, z], [(2.4, 0), (2.4, 1.6)], "shadow", 6)
        with m.only(0, 1), m.same("foot of a ball"):
            m.lathe([x, 0.4, z], [(2.72, 0), (2.66, 0.28), (2.2, 0.30)], ["concrete", "concrete"], 18, cap="dark")
    # The rack: broad pipes in several colours run through the works.
    for z, paint, r in ((-1.62, "orange", 0.27), (-0.98, "enamel", 0.24), (-0.40, "team", 0.27)):
        with m.only(0, 2):
            m.tube([-8.2, 2.62 + r, z], [2.7, 2.62 + r, z], r, paint, 8)
    with m.only(3, 3):
        m.box([-2.7, 2.85, -1.0], [11.0, 0.4, 1.7], "enamel", "orange", bottom=True)
    for x in (-7.8, -4.4, -1.0, 2.4):
        with m.only(0, 2), m.same("frame of the rack"):
            m.box([x, 2.48, -1.0], [0.34, 0.30, 2.3], "enamel", bottom=True, bevel=0.03)
            for z in (-1.95, -0.05):
                m.box([x, 1.4, z], [0.30, 2.1, 0.30], "enamel")
    with m.only(0, 2):
        m.hose([[2.6, 2.9, -1.62], [3.0, 2.85, -1.62], [3.15, 2.5, -1.7], [3.15, 1.0, -1.7], [3.4, 0.8, -1.9], [4.4, 0.8, -2.6]], 0.24, "orange", 7)
        m.hose([[2.6, 2.9, -0.40], [3.0, 2.85, -0.40], [3.15, 2.5, -0.3], [3.15, 1.0, -0.3], [3.4, 0.8, -0.1], [4.4, 0.8, 0.8]], 0.24, "team", 7)
        for x in (-6.75, -3.05, -0.15):
            m.hose([[x, 1.6, -3.2], [x, 1.6, -2.4], [x, 1.9, -1.9], [x, 2.7, -1.62]], 0.20, "orange", 6)
    # The cooler with its great fan.
    cx, cz = COOLER
    m.box([cx, 2.10, cz], [5.0, 1.5, 4.9], "enamel", "lead", bottom=True, bevel=0.07)
    m.box([cx, 1.0, cz], [3.6, 1.3, 3.6], "dark")
    with m.only(0, 2):
        for x in (-2.2, 2.2):
            for z in (-2.15, 2.15):
                with m.same("leg of the cooler"):
                    m.box([cx + x, 0.95, cz + z], [0.42, 1.2, 0.42], "enamel")
    d.louvres(m, [[cx - 2.5, 1.35, cz + 2.45], [cx + 2.5, 1.35, cz + 2.45], [cx + 2.5, 2.85, cz + 2.45], [cx - 2.5, 2.85, cz + 2.45]], (0.08, 0.92), (0.15, 0.85), 6, 0.08, "pale", 0.06)
    d.louvres(m, [[cx - 2.5, 1.35, cz - 2.45], [cx - 2.5, 1.35, cz + 2.45], [cx - 2.5, 2.85, cz + 2.45], [cx - 2.5, 2.85, cz - 2.45]], (0.08, 0.92), (0.15, 0.85), 6, 0.08, "pale", 0.06)
    fan(m, cx, 2.84, cz, 1.95, 0.80, "great fan", ring="team", part=3, blade="enamel")
    # The room of the engineers, and an open basin where oil and water part.
    room = cut(-2.75, 0.55, 2.7, 6.2, 0.7, 0.05, 0.05, 0.7)
    walls = flat_house(m, room, 0.4, 2.7, 3.2, 0.28, 0.48)
    window(m, walls[6], (0.08, 0.60), (0.34, 0.72), "aqua"), window(m, walls[6], (0.70, 0.94), (0.02, 0.70), "shadow")
    window(m, walls[0], (0.1, 0.9), (0.34, 0.72), "aqua"), window(m, walls[1], (0.2, 0.8), (0.34, 0.72))
    aircon(m, -1.1, 2.7, 4.3, 1.7, 1.4, 0.8)
    big(m, [2.05, 0.4, 5.1], [(1.42, 0), (1.42, 0.85), (1.16, 0.85), (1.16, 0.4)], ["enamel", "team", "dark"], 20, None, (0, 1, 2, 3), (0, 1, 2))
    m.disc([2.05, 0.98, 5.1], UP, 1.17, "oil", 20)
    # The flame on its thin stack.
    fx, fz = 2.75, -6.0
    with m.only(0, 2):
        m.lathe([fx, 0.4, fz], [(0.62, 0), (0.62, 0.4), (0.27, 0.7), (0.23, 10.2), (0.44, 10.4), (0.44, 11.1)], ["concrete", "concrete", "enamel", "gun", "gun"], 10, cap="black")
        for t in (0.5, 2.6, 4.7):
            with m.thin():
                m.tube([fx, 7.0, fz], [fx + np.sin(t) * 1.0, 0.4, fz + np.cos(t) * 0.8], 0.05, "gun", 4, False, ends=False)
    with m.only(3, 3):
        m.tube([fx, 0.4, fz], [fx, 11.5, fz], 0.30, "enamel", 5)
    m.lathe([fx, 11.45, fz], [(0.32, 0), (0.70, 0.7), (0.46, 1.7), (0.0, 3.0)], "flame", 9)
    for x, z in ((-8.3, 6.3), (3.9, 6.3), (8.4, 5.6)):
        lamp_post(m, x, 0.4, z)
    return m


COOLER = (-5.9, 3.8)


# ---- Halo: the Sunflower Array ----

def petal(s):
    """A mirror with a skin of gold in broad plates, darker at its foot, that throws the light of the sky back."""
    up = s.b / np.maximum(s.high, 0.01)
    plate = lattice(np.stack([np.floor(s.a / 1.45 + 0.5), s.b * 0, np.floor(s.b / 1.45)], -1), 181)
    joint = np.maximum(lines(s.a, 1.45, 0.10), lines(s.b - 0.72, 1.45, 0.10))
    tone = np.array([0.72, 0.36, 0.03]) * (1 - up[..., None]) + np.array([1.0, 0.74, 0.12]) * up[..., None]
    glint = smooth(0.72, 0.95, np.abs((s.a * 0.35 + s.b * 0.6) % 3.4 - 1.7) / 1.7) * 0.22
    return tone * (0.86 + 0.22 * plate)[..., None] * (1 - 0.42 * joint[..., None]) + glint[..., None] * np.array([0.6, 0.6, 0.35]), 0.35, 0.25, (0.10 + 0.14 * up) * (1 - joint), 0


def heart(s):
    """The heart of the flower: glowing seeds in two sets of spirals."""
    x, z = s.P[..., 0], s.P[..., 2]
    r, t = np.hypot(x, z), np.arctan2(x, z)
    seeds = np.sin(13 * t + 3.4 * r) * np.sin(8 * t - 3.4 * r)
    bright = smooth(-0.05, 0.45, np.abs(seeds) - 0.25)[..., None]
    return np.array([0.34, 0.12, 0.02]) * (1 - bright) + np.array([1.0, 0.62, 0.16]) * bright, 0.5, 0.0, 0.16 + 0.42 * bright[..., 0], 0


for _paint in (petal, heart):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"petal", "heart"}


def leaf(m, angle, points, front, back, name, y=0.0):
    """A petal that points outwards. points: (radius, height, half its width, how deep its middle lies) from its foot to its tip."""
    m.place(0, y, 0, angle)
    row = lambda r, h, w, deep, low: [[-w, h - low, r], [0, h - deep - low, r], [w, h - low, r]]
    with m.same(name):
        m.sheet([row(*p, 0) for p in points][::-1], front, False, 50, coarse=(range(len(points)), range(3)))
        with m.only(0, 2):
            m.sheet([row(*p, 0.16) for p in points], back, False, 50, coarse=((0, 2, len(points) - 1), range(3)))
    m.place()


def halo():
    """NATO's array of mirrors: a great sunflower with golden mirrors for petals on a ring of white legs. The flower turns, its heart glows, and a needle in the middle sends the light to the sky."""
    m = Forge(1024, 180)
    m.rounder = 0.9
    big(m, [0, 0, 0], [(13.45, 0), (13.40, 0.50), (10.9, 0.52)], "apron", 24, None, (0, 1, 2), (0, 1, 2))
    big(m, [0, 0.50, 0], [(11.0, 0), (10.8, 0.75), (10.2, 0.80), (9.0, 0.80), (8.8, 0.10)], ["enamel", "enamel", "team", "shadow"], 32, None, (0, 1, 2, 3, 4), (0, 1, 3))
    big(m, [0, 0.60, 0], [(8.85, 0), (4.0, 0.02)], "lead", 24)
    with m.only(3, 3):
        m.lathe([0, 1.25, 0], [(10.8, 0), (3.5, 0.02)], "lead", 16)
    # The core with rings of light.
    big(m, [0, 0.6, 0], [(4.6, 0), (4.5, 0.9), (3.3, 1.5), (2.3, 3.6), (2.1, 10.6), (3.4, 12.0)], "enamel", 26, None, (0, 1, 2, 3, 4, 5), (0, 2, 4, 5))
    for y in (4.6, 6.6, 8.6):
        with m.same("ring of the core"):
            big(m, [0, y, 0], [(2.2, 0), (2.62, 0.10), (2.62, 0.75), (2.2, 0.85)], ["enamel", "beam", "enamel"], 20, None, (0, 1, 2, 3), ())
    for k, t in enumerate(np.arange(8) * np.pi / 4 + np.pi / 8):
        c, q = np.sin(t), np.cos(t)
        # A leg: broad below, with a blue plate on its back, and a line of light from the core to its foot.
        with m.same("leg of the flower"):
            m.place(0, 0, 0, t)
            f = lambda x, y, z: [x, y, z]
            outer, inner = [(11.2, 0.5), (9.6, 5.2), (7.0, 12.0)], [(9.0, 0.6), (7.9, 5.2), (5.6, 12.0)]
            wide = (0.95, 0.75, 0.62)
            for n in range(2):
                (ro, yo), (ro2, yo2), (ri, yi), (ri2, yi2), w, w2 = outer[n], outer[n + 1], inner[n], inner[n + 1], wide[n], wide[n + 1]
                m.solid([[f(-w, yo, ro), f(w, yo, ro), f(w2, yo2, ro2), f(-w2, yo2, ro2)], [f(w, yi, ri), f(-w, yi, ri), f(-w2, yi2, ri2), f(w2, yi2, ri2)],
                         [f(w, yo, ro), f(w, yi, ri), f(w2, yi2, ri2), f(w2, yo2, ro2)], [f(-w, yi, ri), f(-w, yo, ro), f(-w2, yo2, ro2), f(-w2, yi2, ri2)]], "enamel")
            m.solid([[f(-0.62, 1.9, 10.86), f(0.62, 1.9, 10.86), f(0.52, 5.0, 9.80), f(-0.52, 5.0, 9.80)], [f(-0.62, 1.9, 10.6), f(0.62, 1.9, 10.6), f(0.62, 1.9, 10.86), f(-0.62, 1.9, 10.86)][::-1]], "team")
            with m.only(0, 2):
                m.box([0, 0.72, 6.2], [0.55, 0.22, 5.2], "beam")
            m.place()
    # The ring on which the flower turns.
    big(m, [0, 11.7, 0], [(5.5, 0), (7.3, 0.0), (7.5, 0.25), (7.5, 0.95), (7.2, 1.15), (5.0, 1.15)], ["enamel", "enamel", "team", "enamel", "lead"], 32, None, (1, 2, 3, 4, 5), (1, 3, 5))
    m.part = 3
    big(m, [0, 12.87, 0], [(5.0, 0), (4.4, 0.6), (3.6, 1.6), (3.3, 2.3)], "enamel", 26, None, (0, 1, 2, 3), (0, 3))
    for k in range(12):
        t = k * np.pi / 6
        leaf(m, t, [(3.2, 14.3, 0.75, 0.05), (5.2, 14.8, 1.45, 0.22), (7.2, 15.9, 1.62, 0.28), (8.6, 17.1, 1.05, 0.18), (9.35, 18.0, 0.10, 0.0)], "petal", "enamel", "petal")
        leaf(m, t + np.pi / 12, [(3.4, 13.7, 0.8, 0.0), (6.4, 14.2, 1.35, 0.10), (9.0, 15.6, 0.12, 0.0)], "team", "team", "sepal")
    big(m, [0, 14.7, 0], [(3.55, -0.5), (3.70, 0.0), (3.55, 0.35), (3.15, 0.45)], "enamel", 26, None, (0, 1, 2, 3), (1, 3))
    big(m, [0, 15.05, 0], [(3.20, 0), (2.6, 0.55), (1.6, 0.95), (0.6, 1.08)], "heart", 26, None, (0, 1, 2, 3), (0, 2, 3))
    # The needle.
    m.lathe([0, 15.9, 0], [(0.95, 0), (0.85, 0.5), (0.42, 1.2), (0.34, 4.0)], "enamel", 12)
    for y in (17.6, 18.6, 19.5):
        with m.only(0, 2), m.same("ring of the needle"):
            m.lathe([0, y, 0], [(0.40, 0), (0.80, 0.08), (0.80, 0.30), (0.40, 0.38)], ["team", "team", "team"], 12)
    m.lathe([0, 19.9, 0], [(0.36, 0), (0.78, 0.8), (0.50, 1.7), (0.0, 3.0)], "beam", 9)
    m.part = 0
    # The house of the crew, tanks and lamps around it.
    m.place(11.9, 0, 0, np.pi / 2)
    with m.only(0, 2):
        m.box([0, 1.35, 0], [2.6, 1.7, 1.9], "enamel", bevel=0.06), m.box([0, 2.28, 0], [2.9, 0.24, 2.2], "team", bevel=0.04)
        m.face([[-1.0, 1.1, 0.97], [1.0, 1.1, 0.97], [1.0, 1.75, 0.97], [-1.0, 1.75, 0.97]], "homely")
    m.place()
    tank(m, -11.8, 0.5, -1.2, 1.0, 1.9), tank(m, -11.8, 0.5, 1.2, 1.0, 1.9)
    for t in (np.arange(8) * np.pi / 4):
        lamp_post(m, 12.7 * np.sin(t + 0.16), 0.5, 12.7 * np.cos(t + 0.16), 1.2)
    m.write(words("07"), [0, 0.52, 12.1], UP, [0, 0, -1], 1.5, colour=(0.93, 0.93, 0.91), strong=0.95)
    return m


MODELS = {"concord-hq": (command, "buildings"), "concord-hangar": (hangar, "buildings"), "concord-navalyard": (navalyard, "buildings"), "concord-sentinel": (sentinel, "buildings"),
          "concord-skyguard": (skyguard, "buildings"), "concord-power": (power, "buildings"), "concord-extractor": (extractor, "buildings"),
          "concord-airfield": (airfield, "buildings"), "concord-radar": (radar, "buildings"), "concord-goldworks": (goldworks, "buildings"), "concord-oilworks": (oilworks, "buildings"), "concord-halo": (halo, "buildings")}
