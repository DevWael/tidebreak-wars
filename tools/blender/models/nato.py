"""The large buildings of NATO: white cast walls with buttresses, domes and round towers, light-blue glass, and roofs one can look down into."""
import numpy as np

import details as d
import paints
from houses import aircon
from kit import Forge
from make_models import lattice, lines, noise, smooth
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


PAD = (-9.2, 9.2, 2.85)
for _paint in (lead, apron, aqua, homely, beam, pad, stripes, quay, plasma, magma, workshop):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"lead", "apron", "pad", "quay"}
paints.SOFT |= {"aqua", "homely", "beam", "pad", "plasma", "magma", "workshop"}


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
    """A window in a wall of four corners, with a frame, and a hood if wanted."""
    p = [d.on(wall, u, v, 0.03) for u, v in ((a[0], b[0]), (a[1], b[0]), (a[1], b[1]), (a[0], b[1]))]
    normal = np.cross(p[1] - p[0], p[3] - p[0])
    normal /= np.linalg.norm(normal)
    with m.only(0, 2):
        m.face(p, material)
    with m.only(0, 1):
        for k in range(4):
            m.tube(p[k] + normal * 0.03, p[(k + 1) % 4] + normal * 0.03, rim_, "pale", 4, False)
    if hood:
        along = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]) * 0.2
        u, v = p[3] - along + [0, 0.12, 0], p[2] + along + [0, 0.12, 0]
        o = normal * 0.45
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
    m.solid(walls, "enamel", 0.05)
    rim(m, inset(body, -0.05), 0.95, 4.72, 5.35, 5.30, "team", "team", "team", 0.06)
    inside = rim(m, inset(body, 0.55), 0.42, 5.2, 5.95, roof, "enamel", "enamel", "enamel", 0.06)
    level(m, inside, roof, "lead")
    # Buttresses: large ones that climb over the parapet.
    for x in (-4.1, 4.1):
        buttress(m, (x, 9.45), (0, 1), 0.75, 0.6, 6.25, 1.15, 0.55, name="front pillar")
    for s in (-1, 1):
        for z in (4.0, 0.9, -2.2, -5.3):
            buttress(m, (s * 9.4, z), (s, 0), 0.70, 0.6, 6.2, 1.45, 0.50, name=f"side pillar {s}")
    for x in (-5.4, -1.8, 1.8):
        buttress(m, (x, -9.2), (0, -1), 0.70, 0.6, 6.2, 1.45, 0.50, name="back pillar")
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
    for wall in (walls[7], walls[5]):
        for t in (0.13, 0.41, 0.69):
            window(m, wall, (t, t + 0.18), (0.42, 0.78), hood="team")
    for wall in (walls[1], walls[3]):
        for t in (0.16, 0.56):
            window(m, wall, (t, t + 0.28), (0.42, 0.78), hood="team")
    for a in ((0.24, 0.42), (0.56, 0.74)):
        d.louvres(m, walls[2], a, (0.25, 0.70), 8, 0.10, "pale", 0.08)
    # The gate in its portal, and its broad roof.
    for s in (-1, 1):
        m.box([s * 2.55, 2.55, 10.05], [0.9, 3.9, 1.3], "enamel", bevel=0.07)
    m.box([0, 4.35, 10.05], [6.0, 0.75, 1.3], "enamel", bevel=0.07)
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
            m.box([s * 3.15, 4.80, 11.4], [0.34, 0.36, 3.0], "enamel", bevel=0.05)
            m.tube([s * 3.0, 0.6, 12.5], [s * 3.0, 4.3, 12.5], 0.15, "enamel", 8, ends=False)
    # The terrace around the dome, the ring of glass, and the dome with its ribs.
    big(m, [0, roof, 0], [(6.35, 0), (6.25, 1.35), (5.95, 1.45), (5.30, 1.45)], ["enamel", "enamel", "lead"], 32, None, (0, 1, 3), (0, 1))
    big(m, [0, roof + 1.4, 0], [(5.30, 0), (5.30, 1.50)], "aqua", 32)
    big(m, [0, roof + 2.75, 0], [(5.45, 0), (5.80, 0.12), (5.80, 0.55), (5.55, 0.72), (5.12, 0.76)], "enamel", 32, None, (1, 2, 4), (1, 4))
    y = roof + 3.45
    bow = [(5.15 * np.cos(t), 4.25 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.20, 9)]
    big(m, [0, y, 0], bow, "team", 32, None, (0, 2, 4, 6, 8), (0, 3, 6, 8))
    with m.only(0, 2):
        ribs(m, 0, y, 0, bow, 8, 0.62, 0.17, start=np.pi / 8, far=(0, 2, 4, 6, 8))
    big(m, [0, y + 4.02, 0], [(1.45, 0), (1.45, 0.24), (1.25, 0.34), (0.80, 0.34), (0.80, 0.85), (0.95, 0.90), (0.40, 1.20)], ["enamel", "enamel", "enamel", "beam", "enamel", "enamel"], 18, "enamel", (1, 3, 4, 6), (1, 6))
    with m.only(0, 1):
        for t in np.linspace(0, 2 * np.pi, 9)[:-1]:
            c, s = np.cos(t), np.sin(t)
            m.tube([5.32 * c, roof + 1.45, 5.32 * s], [5.36 * c, roof + 2.9, 5.36 * s], 0.17, "enamel", 6, ends=False)
    # The tower of the harbour master.
    tx, tz = TOWER
    big(m, [tx, 0.5, tz], [(2.55, 0), (2.45, 0.7), (1.95, 0.9), (1.75, 7.0), (2.55, 8.2), (2.65, 8.45)], ["enamel"] * 5, 24, None, (0, 2, 3, 5), (0, 3, 5))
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
    m.write(words("01"), [7.2, 0.6, 11.2], UP, [0, 0, -1], 1.7, colour=(0.90, 0.90, 0.88), strong=0.9)
    return m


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
    m.small = True
    m.slab(cut(-2.85, 2.85, -2.85, 2.85, 1.1), 0, 0.34, "concrete", inset=0.02, bevel=0.05)
    foot, top = cut(-2.55, 2.55, -2.55, 2.55, 0.95), cut(-2.05, 2.05, -2.05, 2.05, 0.85)
    walls = sides(foot, 0.32, 1.75, top)
    m.solid(walls, "enamel", 0.06)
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
            m.box([0, 0, -1.52], [1.62, 1.42, 2.95], "enamel", bottom=True, bevel=0.07)
            m.box([0, 0.73, -1.60], [1.36, 0.10, 2.35], "team", bevel=0.03)
            m.box([0, 0, -0.10], [1.78, 1.58, 0.34], "enamel", bottom=True, bevel=0.05)
            m.face([[-0.76, -0.66, 0.075], [0.76, -0.66, 0.075], [0.76, 0.66, 0.075], [-0.76, 0.66, 0.075]], "dark")
            for a in (-0.38, 0.38):
                for b in (-0.33, 0.33):
                    m.tube([a, b, 0.0], [a, b, 0.16], 0.31, "gun", 12, ends=False)
                    m.tube([a, b, 0.05], [a, b, 0.42], 0.23, "orange", 10, thin=0.04)
            m.face([[0.66, -0.56, -3.0], [-0.66, -0.56, -3.0], [-0.66, 0.56, -3.0], [0.66, 0.56, -3.0]], "dark")
    m.place()
    # The dish between them.
    with m.only(0, 2):
        m.tube([0, 3.5, -0.45], [0, 4.4, -0.55], 0.20, "gun", 8)
    m.place(0, 4.50, -0.45, 0, 0.75)
    bowl = [(1.02, 0.34), (0.98, 0.30), (0.62, 0.10), (0.02, 0.0)]
    ring = lambda r_, h, n: [[r_ * np.cos(t), h, -r_ * np.sin(t)] for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    m.sheet([ring(r_, h, 18) for r_, h in bowl], "enamel", True, 60)
    m.sheet([ring(r_, h - 0.07, 18) for r_, h in bowl[::-1]], "team", True, 60)
    with m.only(0, 2):
        m.tube([0, 0, 0], [0, 0.62, 0], 0.05, "gun", 5), m.lathe([0, 0.55, 0], [(0.15, 0), (0.15, 0.16)], "gun", 8, cap="gun")
    m.place()
    m.part = 0
    return m


# ---- Fusion Plant ----

def power():
    """NATO's power station: two round reactors with blue domes. The plasma shines out between their coils and through the glass on top; a glowing pipe joins them."""
    m = Forge(1024, 96)
    m.rounder = 1.0
    m.slab(cut(-5.94, 5.94, -4.44, 4.44, 1.2), 0, 0.4, "apron", "apron", inset=0.012, bevel=0.05)
    bow = [(2.36 * np.cos(t), 2.2 * np.sin(t)) for t in np.linspace(0, np.pi / 2 - 0.42, 7)]
    for s in (-1, 1):
        x, z = s * 3.2, -0.55
        with m.same("reactor"):
            big(m, [x, 0.38, z], [(2.66, 0), (2.60, 0.45), (2.25, 0.62)], "enamel", 26, None, (0, 1, 2), (0, 2))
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
    return m


# ---- Brine Extractor ----

def extractor():
    """NATO's extractor: a white tripod over a glowing vent. A pipe with blue collars brings the brine up, and the steam turns a large wheel on top."""
    m = Forge(1024, 97)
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
    fan(m, 0, 9.25, 0, 1.72, 0.62, "wheel", ring="team", part=3, blade="enamel")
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
    return m


MODELS = {"concord-hq": (command, "buildings"), "concord-hangar": (hangar, "buildings"), "concord-navalyard": (navalyard, "buildings"), "concord-sentinel": (sentinel, "buildings"),
          "concord-skyguard": (skyguard, "buildings"), "concord-power": (power, "buildings"), "concord-extractor": (extractor, "buildings")}
