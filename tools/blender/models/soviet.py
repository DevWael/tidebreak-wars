"""Buildings of the Soviet Union: brick between ribs of raw concrete, dark riveted steel, big gears, chimneys and fire.

What is seen from the height of play is made as shape, and what lies less than 0.2 m on a wall is only on the near levels: the far ones get it
from the baking. Paint that is redder than its green takes the colour of the side (see building.gdshader), so brick, gold and fire hold enough green."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

import details as d
import paints
import yard as y_
from kit import Forge
from houses import bags
from make_models import UP, lattice, lines, noise, smooth, unit
from shapes import FONT

TURN = 2 * np.pi


# ---- Paint ----

def brick(s):
    """Courses of brown brick, larger than real ones, or nobody would see them, with soot."""
    high, long = 0.30, 0.74
    row = np.floor(s.P[..., 1] / high)
    a = s.a + (row % 2) * long / 2
    joint = np.maximum(np.abs(a / long % 1 - 0.5) > 0.46, np.abs(s.P[..., 1] / high % 1 - 0.5) > 0.42)
    tone = lattice(np.stack([np.floor(a / long), row, row * 0 + round(s.wide * 7)], -1), 83)
    colour = np.array([0.510, 0.402, 0.262]) * (0.72 + 0.50 * tone)[..., None] * (0.82 + 0.36 * noise(s.P, 1.6, 84))[..., None]
    colour = np.where(joint[..., None], np.array([0.38, 0.335, 0.24]), colour)
    return np.minimum(colour, [1, 1, 0.245]), 0.93, 0.0, 0, -0.018 * joint


def steelwork(s, base=(0.215, 0.220, 0.228)):
    """Dark plates with big rivets along their edges and a little rust."""
    side = np.minimum(np.abs(s.b), np.abs(s.high - s.b))
    rivet = (np.hypot((s.a + 0.22) % 0.44 - 0.22, side - 0.16) < 0.065) * (s.high > 0.5)
    seam = lines(s.a, 2.2, 0.05) * (s.wide > 3)
    rust = smooth(0.60, 0.82, noise(s.P, 0.9, 86)) * 0.40
    colour = np.array(base) * (0.86 + 0.28 * noise(s.P, 1.1, 85))[..., None]
    colour = colour * (1 - rust[..., None]) + np.array([0.27, 0.215, 0.15]) * rust[..., None]
    return colour * (1 + 0.55 * rivet - 0.4 * seam)[..., None], 0.55, 0.35, 0, 0.02 * rivet - 0.01 * seam


def greyplate(s):
    """Plates of armour in grey paint."""
    return steelwork(s, (0.46, 0.465, 0.47))


def sootblack(s):
    """Soot in the mouth of a chimney."""
    return np.array([0.055, 0.050, 0.048]) * (0.7 + 0.6 * noise(s.P, 0.4, 96))[..., None], 0.98, 0.0, 0, 0


def blackwork(s):
    return steelwork(s, (0.135, 0.138, 0.145))


def tin(s):
    """Grey sheets of a roof with standing seams."""
    seam = lines(s.a, 0.9, 0.10)
    colour = np.array([0.40, 0.405, 0.41]) * (0.86 + 0.28 * noise(s.P * [1, 1, 0.4], 1.2, 91))[..., None]
    rust = smooth(0.62, 0.80, noise(s.P, 1.3, 92)) * 0.35
    colour = colour * (1 - rust[..., None]) + np.array([0.40, 0.33, 0.24]) * rust[..., None]
    return colour * (1 - 0.35 * seam)[..., None], 0.7, 0.2, 0, 0.02 * seam


def sheetteam(s):
    """A painted roof of sheets with standing seams."""
    colour, *rest = paints.enamel(s, (0.84, 0.84, 0.84))
    seam = lines(s.a, 1.0, 0.09)
    return colour * (1 - 0.30 * seam)[..., None], *rest[:3], 0.02 * seam


def rawcast(s):
    """Raw concrete, with the marks of its boards and rain."""
    colour, *rest = paints.concrete(s)
    return colour * np.array([1.03, 1.02, 1.00]), *rest


def granite(s):
    """Dark stone slabs around a building."""
    step = 1.9
    i, j = np.floor(s.P[..., 0] / step), np.floor(s.P[..., 2] / step)
    joint = np.maximum(lines(s.P[..., 0] - step / 2, step, 0.07), lines(s.P[..., 2] - step / 2, step, 0.07)) * (abs(s.N[1]) > 0.5)
    tone = lattice(np.stack([i, j, i * 0], -1), 87)
    return np.array([0.47, 0.452, 0.415]) * ((0.88 + 0.22 * tone) * (0.90 + 0.20 * noise(s.P, 1.3, 88)) * (1 - 0.45 * joint))[..., None], 0.95, 0.0, 0, -0.01 * joint


def ember(s):
    """Embers: deep orange with dark crusts. What glows does not take the colour of the side (see building.gdshader)."""
    hot = smooth(0.36, 0.58, noise(s.P, 0.75, 89))[..., None]
    heart = smooth(0.55, 0.80, noise(s.P, 0.5, 94))[..., None]
    fire = np.array([0.95, 0.27, 0.05]) * (1 - heart) + np.array([1.0, 0.46, 0.09]) * heart
    return np.array([0.24, 0.060, 0.025]) * (1 - hot) + fire * hot, 0.9, 0.0, 0.14 + 0.32 * hot[..., 0], 0


def warmglass(s):
    """Windows with light behind iron bars."""
    bar = np.maximum(np.maximum(lines(s.a, 0.62, 0.10), lines(s.b - 0.1, 0.80, 0.10)), 1 - smooth(0.05, 0.10, s.edge))
    light = np.array([1.0, 0.80, 0.36]) * (0.62 + 0.28 * noise(s.P, 0.9, 90))[..., None]
    return light * (1 - bar[..., None]) + 0.06 * bar[..., None], 0.4, 0.1, 0.27 * (1 - bar), 0.01 * bar


def gilt(s):
    """Gold paint, not so red that it would take the colour of the side."""
    return np.array([0.86, 0.71, 0.20]) * (0.85 + 0.25 * noise(s.P, 0.6, 93))[..., None], 0.35, 0.45, 0, 0


def greencopper(s):
    """A roof of copper that has seen a hundred winters: green, brown where the rain does not wash it, with standing seams."""
    brown = smooth(0.56, 0.74, noise(s.P * [1, 0.35, 1], 0.7, 172))[..., None] * 0.6
    colour = np.array([0.42, 0.66, 0.54]) * (0.86 + 0.28 * noise(s.P, 0.5, 173))[..., None]
    return (colour * (1 - brown) + np.array([0.44, 0.34, 0.20]) * brown) * (1 - 0.35 * lines(s.a, 0.55, 0.06))[..., None], 0.55, 0.3, 0, 0


def oldbrass(s):
    """Brass that nobody polishes: brown where it is old, bright where something rubs."""
    old = smooth(0.35, 0.68, noise(s.P, 0.8, 171))[..., None]
    return np.array([0.95, 0.72, 0.28]) * (1 - 0.30 * old), 0.40 + 0.25 * old[..., 0], 0.5, 0, 0


def caution(s):
    bar = smooth(0.44, 0.54, np.abs(((s.P[..., 0] + s.P[..., 1] + s.P[..., 2]) / 1.3) % 1 - 0.5) * 2)
    return np.array([0.78, 0.63, 0.12]) * bar[..., None] + 0.06 * (1 - bar[..., None]), 0.7, 0.0, 0, 0


for _paint in (brick, steelwork, greyplate, sootblack, blackwork, tin, sheetteam, rawcast, granite, ember, warmglass, gilt, oldbrass, greencopper, caution):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.PAINTED |= {"rawcast", "sheetteam"}
paints.SOFT |= {"ember", "warmglass", "sootblack"}


# ---- Shapes ----

def block(x, z, cut=0.0):
    """Outline of a floor, its corners cut off."""
    if not cut:
        return [(x, z), (x, -z), (-x, -z), (-x, z)]
    return [(x, z - cut), (x, -z + cut), (x - cut, -z), (-x + cut, -z), (-x, -z + cut), (-x, z - cut), (-x + cut, z), (x - cut, z)]


def around(m, rows, materials, cap=None, n=8, bevel=0.0, x=0.0, z=0.0):
    """A building with n sides, one of them to the front. rows: distance of its walls from the middle, and height."""
    m.place(x, 0, z, np.pi / n)
    m.lathe([0, 0, 0], [(a / np.cos(np.pi / n), y) for a, y in rows], materials, n, cap=cap, smooth=False, bevel=bevel)
    m.place()


def rim(m, x0, x1, z0, z1, y0, y1, wide, material, bevel=0.05, name=None):
    """A parapet around a roof."""
    out, inner = [(x1, z1), (x1, z0), (x0, z0), (x0, z1)], [(x1 - wide, z1 - wide), (x1 - wide, z0 + wide), (x0 + wide, z0 + wide), (x0 + wide, z1 - wide)]
    faces = []
    for k in range(4):
        a, b, p, q = out[k], out[(k + 1) % 4], inner[k], inner[(k + 1) % 4]
        at = lambda c, y: [c[0], y, c[1]]
        faces += [[at(a, y0), at(b, y0), at(b, y1), at(a, y1)], [at(a, y1), at(b, y1), at(q, y1), at(p, y1)], [at(q, y0), at(p, y0), at(p, y1), at(q, y1)]]
    m.solid(faces, material, bevel)


def prism(m, outline, z0, z1, material, front=None, bevel=0.0):
    """A plate that stands: outline in x and y, against the clock as seen from its front (+z)."""
    n = len(outline)
    sides = [[[*outline[k], z0], [*outline[(k + 1) % n], z0], [*outline[(k + 1) % n], z1], [*outline[k], z1]] for k in range(n)]
    m.solid(sides + [[[x, y, z1] for x, y in outline]], [material] * n + [front or material], bevel)


def arch(wide, high, bend=5):
    """The outline of a window with a round top."""
    r = wide / 2
    return [(-r, 0), (r, 0)] + [(r * np.cos(t), high - r + r * np.sin(t)) for t in np.linspace(0, np.pi, bend + 2)]


def window(m, x, y, wide, high, paint="warmglass", frame="blackwork"):
    """A tall window with a round top, on the wall that lies at z = 0 of the place. Its glass lies deep in a frame of iron, with stones around it that throw a shade."""
    ring = lambda grow, z: [[x + a, y - grow * 0.4 + b, z] for a, b in arch(wide + grow, high + grow * 0.9)]
    with m.only(0, 1), m.same(f"window {wide} {high} {paint}"):
        out, inner, deep = 0.34, 0.24, 0.03
        for big_, small_, z0, z1, made in ((0.95, 0.36, -0.05, out, "ashlar"), (0.36, 0.0, -0.05, inner, frame)):
            a, b, c, e = ring(big_, z0), ring(big_, z1), ring(small_, z1), ring(small_, deep)
            n = len(a)
            m.solid([q for k in range(n) for q in ([a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]], [b[k], b[(k + 1) % n], c[(k + 1) % n], c[k]], [c[k], c[(k + 1) % n], e[(k + 1) % n], e[k]])], made, 0.025 if made == "ashlar" else 0.0)
        m.face([[x + a, y + b, deep + 0.01] for a, b in arch(wide, high)], paint)
        m.box([x, y - 0.26, 0.26], [wide + 1.15, 0.24, 0.62], "ashlar", bevel=0.03, bottom=True)
    m.stain("water", [x - wide * 0.55, y - 0.36, 0.1], 1.6, 0.4), m.stain("water", [x + wide * 0.55, y - 0.36, 0.1], 1.6, 0.4)


def gear(m, x, y, z, inner, outer, tooth, count, thick, material="steelwork", spokes=0, wide=None):
    """A gear that lies level."""
    m.lathe([x, y, z], [(outer, 0), (outer, thick), (inner, thick), (inner, 0)], material, max(20, count + 4))
    wide = wide or TURN * outer / count * 0.55
    for t in np.arange(count) * TURN / count:
        m.place(x, y, z, t)
        with m.same(f"tooth {outer} {tooth}"):
            m.box([0, thick / 2, outer + tooth / 2 - 0.1], [wide, thick, tooth + 0.2], material, taper=(0.92, 1), bevel=0.04)
    for t in np.arange(spokes) * TURN / max(1, spokes):
        m.place(x, y, z, t)
        with m.same(f"spoke {outer}"):
            m.box([0, thick / 2, inner / 2], [inner * 0.22, thick * 0.7, inner + 0.2], material, bevel=0.03)
    m.place()


def wheel_sign(m, x, y, z, radius, teeth=10, face="lantern", material="gilt"):
    """A gear as a sign on a wall that looks to the front, with a light in its middle."""
    outline = []
    for k in range(teeth):
        for u, r in ((-0.28, 0.84), (-0.17, 1.0), (0.17, 1.0), (0.28, 0.84)):
            t = (k + u) * TURN / teeth
            outline.append((x + radius * r * np.sin(-t), y + radius * r * np.cos(t)))
    with m.only(0, 1):
        prism(m, outline, z - 0.05, z + 0.17, material, bevel=0.02)
        m.disc([x, y, z + 0.185], [0, 0, 1], radius * 0.56, face, 16)


def star(m, x, y, z, radius, material="gilt", thick=0.10):
    """A plain star that lies on a roof, its point to the front."""
    points = [(x + radius * r * np.sin(t), z + radius * r * np.cos(t)) for t, r in zip(np.arange(10) * TURN / 10, [1, 0.42] * 5)]
    with m.only(0, 1):
        top = [x, y + thick * 2.2, z]
        for k in range(10):
            a, b = points[k], points[(k + 1) % 10]
            m.solid([[[a[0], y, a[1]], [b[0], y, b[1]], [b[0], y + thick, b[1]], [a[0], y + thick, a[1]]], [[a[0], y + thick, a[1]], [b[0], y + thick, b[1]], top]], material)


def number(m, text, centre, normal, up, height, colour=(0.09, 0.09, 0.10)):
    """A big painted number. The font is named, because the first one in the folder has no digits."""
    font = ImageFont.truetype(str(FONT / "BarlowCondensed-Bold.ttf"), 160)
    box = font.getbbox(text)
    image = Image.new("L", (box[2] - box[0] + 8, box[3] - box[1] + 8))
    ImageDraw.Draw(image).text((4 - box[0], 4 - box[1]), text, 255, font)
    m.write(np.asarray(image, float) / 255, centre, normal, up, height, colour=colour, strong=0.95, depth=0.3)
    m.marks[-1]["whole"] = True


def fire(m, x, y, z, radius, sides=12, paint="ember"):
    """Fire in a mouth: a funnel, because the paint of the country lies on all that is level."""
    m.lathe([x, y, z], [(radius, 0), (0.02, -1.75 * radius)], paint, sides)


def stack(m, x, z, y0, y1, r, sides=14, bands=4, name="stack", body="brick", thin=0.80, glow="ember"):
    """A chimney with steel bands, a heavy crown, and fire deep inside."""
    h = y1 - y0
    with m.same(name):
        m.lathe([x, y0, z], [(r, 0), (r * thin, h - 1.5), (r * thin * 1.22, h - 1.15), (r * thin * 1.22, h), (r * thin * 0.96, h), (r * thin * 0.60, h - 0.75)],
                [body, "steelwork", "steelwork", "steelwork", "sootblack"], sides)
        fire(m, x, y1 - 0.75, z, r * thin * 0.60, sides, glow)
        with m.only(0, 1):
            for t in (np.arange(bands) + 0.6) / (bands + 0.3):
                q = r + (r * thin - r) * t * h / (h - 1.5)
                m.lathe([x, y0 + t * (h - 1.5), z], [(q - 0.02, -0.18), (q + 0.13, -0.15), (q + 0.12, 0.15), (q - 0.03, 0.18)], "steelwork", sides)


def merlons(m, spots, y, size, material="rawcast", name="merlon", bevel=0.05):
    """Blocks on a parapet, x along the wall of the place."""
    for x, z in spots:
        with m.only(0, 2), m.same(name):
            m.box([x, y + size[1] / 2, z], size, material, bevel=bevel, taper=(0.94, 0.86))


def vent(m, x, y, z, radius=0.9, high=0.6, name="vent"):
    """A round fan that lies in the roof."""
    with m.only(0, 2), m.same(f"{name} {radius}"):
        m.lathe([x, y, z], [(radius, 0), (radius, high), (radius * 0.80, high), (radius * 0.78, high * 0.55)], ["steelwork", "steelwork", "dark"], 14, cap="black")
        with m.baked():
            for t in np.arange(6) * TURN / 6:
                p, q = np.array([np.sin(t), 0, np.cos(t)]), np.array([np.sin(t + 0.6), 0, np.cos(t + 0.6)])
                m.face([np.array([x, y + high * 0.62, z]) + v for v in (p * 0.1, p * radius * 0.76, q * radius * 0.76 + [0, 0.05, 0], q * 0.1)], "steel")


def pipe(m, points, radius, material="steelwork", sides=8, last=2):
    with m.only(0, last):
        m.hose(points, radius, material, sides)


# ---- Buildings ----

def bastion():
    """The Command Bastion: a fortress in three steps with a gatehouse, two gun towers and two chimneys. A great gear turns under its dome."""
    m = Forge(2048, 201)
    m.told, m.stood, m.foot = True, True, 1.15
    side = lambda a, k, y=0.0, tilt=0.0: m.place(a * np.sin(k * TURN / 8), y, a * np.cos(k * TURN / 8), k * TURN / 8, tilt)
    # The ground it stands on, in two steps, and the way in.
    m.slab(block(14.95, 14.95, 6.4), 0, 0.55, "rawcast", "granite", inset=0.012, bevel=0.06)
    around(m, [(13.35, 0.5), (13.2, 1.15)], "rawcast", "granite", bevel=0.06)
    m.solid([[[-2.9, 0.5, 14.85], [2.9, 0.5, 14.85], [2.9, 1.2, 13.1], [-2.9, 1.2, 13.1]], [[2.9, 0.5, 14.85], [2.9, 0.5, 13.1], [2.9, 1.2, 13.1]], [[-2.9, 0.5, 13.1], [-2.9, 0.5, 14.85], [-2.9, 1.2, 13.1]]], "tin")
    # The first step: brick on a foot of steel, with a walk behind its parapet.
    around(m, [(12.0, 1.1), (11.9, 2.1), (11.75, 2.2)], ["steelwork", "steelwork"])
    around(m, [(11.75, 2.2), (11.2, 7.0)], "brick")
    around(m, [(11.2, 6.9), (11.65, 7.15), (11.65, 8.3), (10.75, 8.3), (10.75, 7.3)], ["rawcast"] * 4, "tin", bevel=0.05)
    lean = -np.arctan2(0.55, 4.8)
    for k in range(8):
        side(11.75, k, 2.2, lean)
        if k in (2, 6, 4):
            for x in (-2.35, 0, 2.35) if k != 4 else (-2.5, 0, 2.5):
                window(m, x, 1.2, 1.35, 2.7)
        side(0, k)
        if k:
            spots = {1: (-3.4, 3.4), 7: (-3.4, 3.4), 3: (-3.4, 3.4), 5: (-3.4, 3.4)}.get(k, (-3.0, -1.0, 1.0, 3.0))
            merlons(m, [(x, 11.2) for x in spots], 8.25, [1.15, 0.95, 0.95])
    # Ribs of concrete at its corners.
    for k in range(8):
        t = (k + 0.5) * TURN / 8
        m.place(12.45 * np.sin(t), 0, 12.45 * np.cos(t), t)
        with m.only(0, 2), m.same("rib"):
            m.box([0, 5.0, 0], [1.9, 7.8, 2.2], "rawcast", taper=(0.80, 0.62), shift=(0, -0.42), bevel=0.08)
            with m.only(0, 2):
                m.box([0, 9.15, -0.42], [1.72, 0.55, 1.6], "steelwork", taper=(0.7, 0.7), bevel=0.05)
    m.place()
    # The second step: concrete and steel, tall windows, and the painted roof.
    around(m, [(8.6, 7.2), (7.75, 13.4)], "rawcast")
    around(m, [(7.7, 13.2), (8.25, 13.5), (8.25, 14.35)], ["team", "team"], bevel=0.05)
    around(m, [(8.25, 14.35), (7.6, 14.35), (7.6, 13.95)], ["team", "team"], "sheetteam", bevel=0.04)
    lean = -np.arctan2(0.85, 6.2)
    for k in range(8):
        side(8.6, k, 7.2, lean)
        window(m, 0, 1.5, 2.0, 3.7)
        with m.only(0, 1), m.same("strip"):
            for s in (-1, 1):
                m.box([s * 1.95, 3.0, 0.08], [0.5, 6.2, 0.3], "steelwork", bevel=0.04)
        t = (k + 0.5) * TURN / 8
        m.place(9.15 * np.sin(t), 0, 9.15 * np.cos(t), t)
        with m.only(0, 2), m.same("rib 2"):
            m.box([0, 10.2, 0], [1.25, 6.4, 1.0], "rawcast", taper=(0.8, 0.8), shift=(0, -0.84), bevel=0.06)
        m.place(8.6 * np.sin(t), 0, 8.6 * np.cos(t), t)
        with m.only(0, 2), m.same("post"):
            m.box([0, 14.65, -0.15], [1.5, 1.5, 1.2], "rawcast", taper=(0.85, 0.8), bevel=0.05)
        side(0, k)
        merlons(m, [(-1.25, 7.92), (1.25, 7.92)], 14.3, [1.15, 0.75, 0.62], "rawcast", "merlon 2")
    m.place()
    # The great gear, and the drum with its lights inside of it.
    m.part = 3
    with m.only(0, 2):
        gear(m, 0, 14.9, 0, 5.2, 6.45, 0.8, 18, 0.62, "oldbrass", 6)
    m.part = 0
    m.lathe([0, 13.9, 0], [(3.95, 0.6), (3.95, 2.75), (4.95, 2.95)], ["warmglass", "steelwork"], 24)
    with m.only(0, 1):
        for t in np.arange(12) * TURN / 12:
            m.place(3.98 * np.sin(t), 0, 3.98 * np.cos(t), t)
            with m.same("mullion"):
                m.box([0, 15.85, 0], [0.34, 1.9, 0.28], "steelwork", bevel=0.03)
        m.place()
    # On top an armoured cupola in steps: slanting plates, every second one painted, a slit with light, and a lid of steel.
    around(m, [(4.95, 16.7), (4.95, 17.45), (4.6, 17.5)], "steelwork", "blackwork", bevel=0.05)
    slope = np.arctan2(1.35, 2.0)
    for k in range(8):
        side(4.72, k, 17.4, -slope)
        with m.same("plate even" if k % 2 == 0 else "plate odd"):
            w, v, h = 1.86, 1.28, 2.42
            m.solid([[[-w, 0, 0], [w, 0, 0], [v, h, 0], [-v, h, 0]], [[w, 0, 0], [w, 0, -0.5], [v, h, -0.5], [v, h, 0]], [[-w, 0, -0.5], [-w, 0, 0], [-v, h, 0], [-v, h, -0.5]], [[-v, h, 0], [v, h, 0], [v, h, -0.5], [-v, h, -0.5]]],
                    "team" if k % 2 == 0 else "steelwork", 0.06)
            with m.only(0, 1):
                m.row([-w + 0.25, 0.22, 0], [w - 0.25, 0.22, 0], [0, 0, 1], 0.5, 0.075, "steelwork")
    m.place()
    around(m, [(3.4, 17.4), (3.25, 19.45), (2.75, 19.45), (2.75, 20.35), (3.2, 20.4), (3.2, 20.9), (1.5, 21.75)], ["blackwork", "blackwork", "warmglass", "steelwork", "steelwork", "steelwork"], "team", bevel=0.05)
    with m.only(0, 2):
        for t in np.arange(8) * TURN / 8 + TURN / 16:
            m.place(2.8 * np.sin(t), 0, 2.8 * np.cos(t), t)
            with m.same("slit post"):
                m.box([0, 19.9, 0], [0.55, 1.0, 0.5], "steelwork")
        m.place()
        m.lathe([0, 21.7, 0], [(0.7, 0), (0.6, 0.35), (0.2, 0.55)], "steelwork", 10, cap="steelwork")
        m.tube([0, 21.9, 0], [0, 25.2, 0], 0.11, "steel", 6)
    # The gatehouse: two pylons, a gate of steel, a gear with a light, and a star on its roof.
    m.box([0, 5.4, 11.6], [7.2, 8.6, 3.2], "rawcast", "sheetteam", bevel=0.06)
    with m.only(0, 2):
        rim(m, -3.6, 3.6, 10.1, 13.2, 9.6, 10.15, 0.42, "steelwork")
    star(m, 0, 9.72, 11.65, 1.28)
    for s in (-1, 1):
        with m.same("pylon"):
            m.box([s * 3.75, 5.85, 12.15], [1.7, 9.6, 3.0], "rawcast", taper=(0.86, 0.80), bevel=0.08)
            with m.only(0, 2):
                m.box([s * 3.75, 10.95, 12.15], [1.75, 0.6, 2.7], "team", bevel=0.05)
            with m.only(0, 2):
                m.box([s * 3.75, 11.7, 12.15], [0.95, 0.95, 1.3], "warmglass", "steelwork")
            with m.only(0, 2):
                m.box([s * 3.75, 12.25, 12.15], [1.3, 0.24, 1.65], "blackwork", bevel=0.04)
    with m.only(0, 1):
        prism(m, [(-2.7, 1.15), (2.7, 1.15), (2.7, 4.9), (1.9, 6.0), (-1.9, 6.0), (-2.7, 4.9)], 13.15, 13.40, "steelwork", bevel=0.04)
        m.face([[-2.3, 1.2, 13.41], [2.3, 1.2, 13.41], [2.3, 4.75, 13.41], [1.7, 5.6, 13.41], [-1.7, 5.6, 13.41], [-2.3, 4.75, 13.41]], "blackwork")
        for x in (-1.65, -0.55, 0.55, 1.65):
            with m.same("bar"):
                m.box([x, 3.3, 13.44], [0.24, 4.2, 0.12], "steel", bevel=0.02)
        for y in (2.2, 3.6, 5.0):
            with m.same("cross bar"):
                m.box([0, y, 13.44], [4.3 if y < 5 else 4.3, 0.24, 0.10], "steel", bevel=0.02)
        m.face([[-2.3, 1.2, 13.52], [2.3, 1.2, 13.52], [2.3, 1.75, 13.52], [-2.3, 1.75, 13.52]], "caution")
    wheel_sign(m, 0, 8.72, 13.2, 1.40, 12)
    # Two round towers with guns under painted domes, at the corners in front.
    for k in (1, 7):
        t = k * TURN / 8
        m.place(11.5 * np.sin(t), 0, 11.5 * np.cos(t), t)
        with m.same("tower"):
            m.lathe([0, 1.1, 0], [(2.75, 0), (2.5, 1.0), (2.3, 7.3), (2.75, 7.6), (2.75, 8.6)], ["steelwork", "brick", "rawcast", "rawcast"], 15, cap="tin")
            for h, r, tall in ((1.0, 2.62, 0.55), (3.55, 2.53, 0.34), (5.85, 2.45, 0.34)):
                with m.only(0, 2): m.lathe([0, 1.1 + h, 0], [(r - 0.2, 0), (r, 0.03), (r - 0.01, tall), (r - 0.2, tall + 0.05)], "ashlar", 15)
            with m.only(0, 2):
                m.lathe([0, 8.6, 0], [(2.1, 0), (2.1, 1.2), (1.35, 2.3)], ["steelwork", "team"], 6, cap="steelwork", smooth=False, bevel=0.05)
            for s in (-0.55, 0.55):
                with m.only(0, 2):
                    m.tube([s, 9.6, 1.2], [s, 9.9, 3.75], 0.20, "blackwork", 8)
            with m.only(0, 1):
                m.box([0, 9.55, 1.75], [1.9, 0.85, 0.7], "blackwork", bevel=0.06)
                for a in (-0.9, 0, 0.9):
                    m.face([[2.42 * np.sin(a + b), y, 2.42 * np.cos(a + b)] for b, y in ((-0.10, 5.4), (0.10, 5.4), (0.10, 6.9), (-0.10, 6.9))], "warmglass")
    # Two chimneys behind, on their furnaces, with pipes to the house.
    for k in (3, 5):
        t = k * TURN / 8
        m.place(12.0 * np.sin(t), 0, 12.0 * np.cos(t), t)
        with m.same("furnace"):
            m.box([0, 4.6, 0], [4.6, 8.2, 4.4], "brick", taper=(0.86, 0.86), bevel=0.10)
            with m.only(0, 1):
                prism(m, [(x, 1.3 + y) for x, y in arch(2.2, 2.4)], 2.1, 2.24, "blackwork")
                m.face([[x, 1.5 + y, 2.26] for x, y in arch(1.6, 1.9)], "ember")
        stack(m, 0, 0, 8.6, 18.6, 1.75, name="stack")
        pipe(m, [[0, 10.2, -0.8], [0, 10.2, -2.6], [0, 9.7, -3.2], [0, 9.7, -4.6]], 0.62, "steelwork", 10)
    m.place()
    # On the walk: coolers at the sides.
    for s in (-1, 1):
        m.place(s * 9.75, 0, 0, s * TURN / 4)
        with m.only(0, 2), m.same("cooler"):
            m.box([0, 7.95, 0], [3.0, 1.35, 1.35], "tin", bevel=0.05)
            for x in (-0.75, 0.75):
                m.lathe([x, 8.6, 0], [(0.56, 0), (0.56, 0.16), (0.44, 0.16)], "blackwork", 12, cap="black")
    m.place()
    _grown(m)
    _garrison(m)
    return m


def _garrison(m):
    """What soldiers and years have done to the Command Bastion."""
    g, low = 1.15, 0.55
    face = lambda a, k: (np.array([np.sin(k * TURN / 8), 0, np.cos(k * TURN / 8)]) * a, np.array([np.sin(k * TURN / 8), 0, np.cos(k * TURN / 8)]))
    beside = lambda k: np.array([np.cos(k * TURN / 8), 0, -np.sin(k * TURN / 8)])
    # ---- Shape that the eye finds at once.
    for k in range(8):
        n, side_ = face(1, k)[1], beside(k)
        lean = lambda y: 11.75 - 0.55 * (y - 2.2) / 4.8
        if k:
            # A course of stone in the brick, stones below the parapet, and the irons that hold the beams.
            for y in (4.45,) if k not in (2, 4, 6) else (): 
                p = n * lean(y)
                m.place(*(p + [0, y, 0]), k * TURN / 8)
                with m.only(0, 2), m.same("course"): m.box([0, 0, 0.0], [7.9, 0.36, 0.34], "ashlar", bevel=0.03, bottom=True)
                m.place()
            q = n * 11.18
            y_.corbels(m, (q + side_ * -3.9)[[0, 2]], (q + side_ * 3.9)[[0, 2]], (n[0], n[2]), 7.12, 1.05, (0.44, 0.78, 0.62))
            for x in ((-3.35, 3.35) if k in (2, 6) else (-3.5, 3.5) if k == 4 else (-1.9, 1.9)): y_.anchor(m, n * (lean(5.75) + 0.02) + side_ * x + [0, 5.75, 0], n, 0.95)
        # Caps of stone on the ribs, lighter than all around.
        t = (k + 0.5) * TURN / 8
        m.place(12.45 * np.sin(t), 0, 12.45 * np.cos(t), t)
        with m.only(0, 2), m.same("rib foot"): m.box([0, 1.75, 0.10], [2.25, 1.25, 2.55], "ashlar", taper=(0.94, 0.94), bevel=0.07)
        with m.only(0, 2), m.same("rib belt"): m.box([0, 6.2, -0.27], [1.90, 0.36, 1.98], "ashlar", bevel=0.05, bottom=True)
        m.place()
        q = n * 8.0
        y_.corbels(m, (q + side_ * -2.9)[[0, 2]], (q + side_ * 2.9)[[0, 2]], (n[0], n[2]), 13.35, 1.16, (0.36, 0.62, 0.50))
    # The balcony of the commander over the gate, with a door behind it.
    with m.only(0, 2):
        m.box([0, 6.42, 14.15], [5.2, 0.34, 2.0], "ashlar", bevel=0.05, bottom=True)
        for x in (-1.9, 0, 1.9):
            with m.same("bracket"): m.solid(y_.outwards([[[x + 0.22, 6.25, 13.2], [x + 0.22, 6.25, 14.85], [x + 0.22, 5.95, 14.85], [x + 0.22, 5.0, 13.2]][::-1], [[x - 0.22, 6.25, 13.2], [x - 0.22, 6.25, 14.85], [x - 0.22, 5.95, 14.85], [x - 0.22, 5.0, 13.2]], [[x - 0.22, 5.0, 13.2], [x + 0.22, 5.0, 13.2], [x + 0.22, 5.95, 14.85], [x - 0.22, 5.95, 14.85]][::-1], [[x - 0.22, 5.95, 14.85], [x + 0.22, 5.95, 14.85], [x + 0.22, 6.25, 14.85], [x - 0.22, 6.25, 14.85]]]), "ashlar", 0.03)
    y_.railing(m, [[-2.5, 6.59, 13.3], [-2.5, 6.59, 15.05], [2.5, 6.59, 15.05], [2.5, 6.59, 13.3]], 1.0, "gilt", 0.42, 2)
    y_.pots(m, -2.1, 6.59, 14.8, (1, 0, 0), 2), y_.seat(m, 1.4, 6.59, 13.75, 0.0, 1.3)
    # Two chains hold the ramp.
    for s_ in (-1, 1):
        y_.chain(m, [s_ * 2.75, 5.35, 13.5], [s_ * 2.65, 0.95, 14.9], 0.46, 0.065, 0.35)
        with m.only(0, 1): m.box([s_ * 2.75, 5.45, 13.45], [0.5, 0.5, 0.4], "gun", bevel=0.04)
    # Steam goes around the house in a pipe as thick as a man.
    for s_ in (-1, 1):
        x = lambda out: s_ * (11.75 + out)
        y_.main_pipe(m, [[x(-0.6), 9.35, -4.15], [x(0.35), 9.45, -4.15], [x(0.72), 9.0, -4.15], [x(0.95), 2.75, -4.05], [x(0.98), 2.15, -3.6], [x(0.98), 2.05, -2.9], [x(0.98), 2.05, 2.9], [x(0.98), 1.9, 3.6], [x(0.98), 1.1, 3.85]], 0.40, "steelwork")
        for z in (-1.8, 0.2, 2.2):
            with m.only(0, 1), m.same("pipe foot"): m.box([x(0.98), 1.4, z], [0.95, 0.55, 0.36], "ashlar", bevel=0.03)
        m.stain("wet", [x(1.3), g, 3.9], 1.0)
    # Rain: from the walk, from each sill, over the painted edge of the second step.
    for k in range(8):
        p, n = face(11.7, k)
        for x in (-3.9, -1.3, 1.6, 3.7) if k else (): m.stain("water", p + beside(k) * x + [0, 7.1, 0], 4.6, 0.9)
        p, n = face(8.3, k)
        for x in (-2.6, 2.4): m.stain("water", p + beside(k) * x + [0, 13.6, 0], 5.6, 0.9)
        m.stain("rust", face(8.6, k)[0] + beside(k) * -1.95 + [0, 9.0, 0], 1.8, 0.6), m.stain("rust", face(11.9, k)[0] + beside(k) * 2.9 + [0, 2.0, 0], 1.2, 1.8)
    # Pipes from the walk to the ground, on the slanting sides.
    for k, x in ((1, 3.4), (7, -3.4), (3, -2.9), (5, 2.9)):
        p, n = face(11.62, k)
        p = p + beside(k) * x
        y_.downpipe(m, (p[0], p[2]), (n[0], n[2]), g, 6.9, 0.10, "blackwork")
        y_.drain(m, p[0] + n[0] * 1.15, g, p[2] + n[2] * 1.15, 0.5, 0.5, k * TURN / 8)
    # Two sides have a yard: fuel for the furnaces, cable, a door for the crew, a bench in the sun.
    p, n = face(12.0, 4)
    y_.steps(m, 1.25, g, g + 0.01, -12.0, 1.5, 1, 0.3, np.pi), y_.door(m, [1.25, g, -12.06], [0, 0, -1], 1.05, 2.15, "team", "steelwork")
    y_.fuse_box(m, [-1.25, 2.85, -11.72], [0, 0, -1], 0.7, 0.9), y_.cooler(m, [2.7, 2.8, -11.75], [0, 0, -1])
    y_.barrels(m, -4.0, low, -14.2, "drum_green", 0.1, 4), y_.drum(m, -1.9, low, -14.2, 0.6, 0.6, 0.6), y_.seat(m, 3.1, low, -14.1, np.pi, 1.8), y_.bicycle(m, -2.4, g, -12.35, np.pi), y_.kennel(m, 5.4, low, -14.1, np.pi - 0.3)
    for s, k in ((1, 2), (-1, 6)):
        x = s * 14.15
        y_.crate(m, x, low, -3.4, (1.1, 0.8, 0.85), 0.15), y_.crate(m, x, low, -2.1, (0.9, 0.7, 0.8), -0.2), y_.crate(m, x, low + 0.8, -3.2, (0.8, 0.55, 0.6), 0.4)
        y_.barrels(m, x, low, 3.9, "drum_ochre" if s > 0 else "drum_green", 0.3 * s, 4)
        y_.drum(m, x, low, 1.7, 0.55, 0.55, 0.3)
    # The way in: chains of tanks, a sentry box, what the garrison painted.
    m.stain("tyres", [0.2, g, 15.0], [0.0, g, 12.8], 2.6), m.stain("tyres", [-0.5, low, 15.2], [-0.2, g, 12.9], 2.4), m.stain("oil", [1.4, low, 14.4], 0.8)
    for s in (-1, 1):
        m.stain("water", [s * 3.75, 10.6, 13.5], 5.0, 1.2), m.stain("rust", [s * 1.9, 5.9, 13.3], 2.4, 0.9), m.stain("rust", [s * 3.75, 8.4, 13.6], 1.8, 0.5)
    y_.poster(m, "habit", [3.75, 3.6, 13.70], [0, 0, 1], 1.05), y_.poster(m, "number", [-3.75, 3.6, 13.70], [0, 0, 1], 0.95)
    # Fire: the chimneys and the furnaces below them.
    for k in (3, 5):
        p, n = face(12.0, k)
        m.stain("soot", p + n * 1.9 + [0, 4.0, 0], 2.6), m.stain("soot", p + [0, 17.6, 0], 4.2), m.stain("soot", p * 0.86 + [0, 9.0, 0], 2.2), m.stain("oil", p + n * 2.8 + [0, low, 0], 1.3)
        for x in (-1.1, 0.9): m.stain("rust", p + n * 1.5 + beside(k) * x + [0, 16.6, 0], 2.8, 0.5)
    # The walk behind the parapet: aerials, a bench, a tub with flowers.
    y_.aerial(m, 7.4, 7.3, -6.8, 3.0, 5, 0.8), y_.aerial(m, -6.9, 7.3, -7.3, 2.4, 4, -0.5), y_.dish(m, 2.6, 7.3, -9.9, 0.5, 2.8), y_.seat(m, -7.0, 7.3, 6.6, np.pi * 1.25, 1.5), y_.pots(m, 6.3, 7.3, 7.6, (1, 0, -1), 3)
    for t in np.arange(10) * TURN / 10: m.stain("rust", [3.3 * np.sin(t), 19.4, 3.3 * np.cos(t)], 1.6, 0.6), m.stain("water", [2.4 * np.sin(t + 0.3), 21.0, 2.4 * np.cos(t + 0.3)], 1.0, 0.5)


def _grown(m):
    """Parts between a wall and a bolt, which change the outline of the Command Bastion."""
    for k in (3, 5):    # chimneys stand in groups of three
        t = k * TURN / 8
        m.place(12.0 * np.sin(t), 0, 12.0 * np.cos(t), t)
        for s_, top in ((-1, 14.6), (1, 16.2)):
            with m.same("pier"):
                m.box([s_ * 2.75, 4.7, -0.3], [1.35, 8.4, 1.6], "brick", taper=(0.90, 0.90), bevel=0.06)
                with m.only(0, 2): m.box([s_ * 2.70, 8.95, -0.3], [1.45, 0.36, 1.65], "ashlar", bevel=0.05)
            stack(m, s_ * 2.70, -0.3, 9.0, top, 0.55, sides=10, bands=3, name=f"small stack {s_}")
    for k in (2, 4, 6):    # rooms of the staff that stand out of the second step, under roofs of copper
        m.place(8.35 * np.sin(k * TURN / 8), 0, 8.35 * np.cos(k * TURN / 8), k * TURN / 8)
        with m.same("bay"):
            m.box([0, 10.65, 0.35], [3.3, 3.3, 2.2], "ashlar", bevel=0.06, bottom=True)
            with m.only(0, 1):
                for x in (-1.0, 0, 1.0): m.face([[x - 0.38, 9.75, 1.47], [x + 0.38, 9.75, 1.47], [x + 0.38, 11.75, 1.47], [x - 0.38, 11.75, 1.47]], "warmglass")
                for x in (-1.5, -0.5, 0.5, 1.5): m.box([x, 10.75, 1.50], [0.20, 2.2, 0.16], "blackwork", bevel=0.02)
                for y in (9.70, 11.85): m.box([0, y, 1.50], [3.2, 0.16, 0.18], "blackwork", bottom=True)
            m.box([0, 12.75, 0.45], [3.7, 0.95, 2.6], "greencopper", taper=(0.55, 0.30), shift=(0, -0.7), bevel=0.04, bottom=True)
            with m.only(0, 2):
                for x in (-1.2, 0, 1.2): m.solid(y_.outwards([[[x + d_, 9.0, 0.2], [x + d_, 9.0, 1.35], [x + d_, 8.75, 1.35], [x + d_, 7.75, 0.2]] for d_ in (-0.2, 0.2)] + [[[x - 0.2, 9.0, 1.35], [x + 0.2, 9.0, 1.35], [x + 0.2, 8.75, 1.35], [x - 0.2, 8.75, 1.35]], [[x - 0.2, 8.75, 1.35], [x + 0.2, 8.75, 1.35], [x + 0.2, 7.75, 0.2], [x - 0.2, 7.75, 0.2]]]), "ashlar", 0.03)
    for k in range(8):    # hoods of copper on the posts of the second parapet
        t = (k + 0.5) * TURN / 8
        m.place(8.45 * np.sin(t), 0, 8.45 * np.cos(t), t)
        with m.same("hood"): m.box([0, 15.85, 0], [1.6, 1.0, 1.4], "greencopper", taper=(0.12, 0.12), bevel=0.03, bottom=True)
    m.place()
    for s_ in (-1, 1):    # and on the two pylons of the gate
        with m.same("pylon hood"): m.box([s_ * 3.75, 13.0, 12.15], [1.7, 1.3, 2.05], "greencopper", taper=(0.10, 0.10), bevel=0.04, bottom=True)


def fan(m, x, y, z, radius, blades=6, material="steel"):
    """What turns in a large mouth."""
    for t in np.arange(blades) * TURN / blades:
        m.place(x, y, z, t)
        with m.same(f"blade {radius}"):
            w = radius * 0.30
            m.solid([[[-w, 0, 0.3 * radius], [-w, 0, radius], [w, 0.28 * radius, radius], [w * 0.5, 0.2 * radius, 0.3 * radius]]], material)
    m.place()
    m.lathe([x, y - 0.1, z], [(radius * 0.36, 0), (radius * 0.33, radius * 0.3), (radius * 0.12, radius * 0.42)], "gilt", 10, cap="gilt")


def ribs(m, x0, x1, count, y0, y1, size=(0.8, 0.5), name="wall rib", skip=(), material="rawcast"):
    """Pillars on the wall at z = 0 of the place."""
    for n, x in enumerate(np.linspace(x0, x1, count)):
        if n not in skip:
            with m.only(0, 2), m.same(name):
                m.box([x, (y0 + y1) / 2, size[1] / 2 - 0.05], [size[0], y1 - y0, size[1] + 0.1], material, taper=(0.9, 0.6), shift=(0, -size[1] * 0.18), bevel=0.05)


def foundry():
    """The factory for vehicles: a hall under a saw-tooth roof, a blast furnace with its hoist, and a gatehouse where they drive out."""
    m = Forge(1024, 202)
    m.solid([[[x, 0, z] for x, z in ((-14.95, 11.15), (14.95, 11.15))] + [[14.85, 0.55, 11.05], [-14.85, 0.55, 11.05]], [[14.95, 0, 11.15], [14.95, 0, -10.95], [14.85, 0.55, -10.85], [14.85, 0.55, 11.05]],
             [[14.95, 0, -10.95], [-14.95, 0, -10.95], [-14.85, 0.55, -10.85], [14.85, 0.55, -10.85]], [[-14.95, 0, -10.95], [-14.95, 0, 11.15], [-14.85, 0.55, 11.05], [-14.85, 0.55, -10.85]],
             [[-14.85, 0.55, 11.05], [14.85, 0.55, 11.05], [14.85, 0.55, -10.85], [-14.85, 0.55, -10.85]]], ["rawcast"] * 4 + ["granite"], 0.05)
    # The hall.
    x0, x1, z0, z1, top = -14.2, 10.8, -10.4, 4.0, 6.8
    m.box([(x0 + x1) / 2, (0.5 + top) / 2, (z0 + z1) / 2], [x1 - x0, top - 0.5, z1 - z0], "brick", "tin")
    for angle, at, a, b, count, skip in ((0, z1, x0 + 0.4, x1 - 0.4, 8, (4, 5, 6)), (np.pi, -z0, -x1 + 0.4, -x0 - 0.4, 8, ()), (np.pi / 2, x1, -z1 + 0.4, -z0 - 0.4, 5, ()), (-np.pi / 2, -x0, z0 + 0.4, z1 - 0.4, 5, ())):
        m.place(np.sin(angle) * at, 0, np.cos(angle) * at, angle)
        ribs(m, a, b, count, 0.5, 7.0, skip=skip)
        step = (b - a) / (count - 1)
        for n in range(count - 1):
            if angle or n in (0, 1, 2) or n == 6:
                window(m, a + step * (n + 0.5), 1.9, 1.6, 3.6)
        with m.only(0, 1):
            m.box([(a + b) / 2, 1.0, 0.03], [b - a, 0.9, 0.24], "steelwork", bevel=0.03)
    m.place()
    # Three teeth of the roof: glass with light behind it to the front, painted sheets behind.
    left, right, deep, high = -4.9, x1 + 0.15, 4.75, 2.9
    for n in range(3):
        a = z1 + 0.05 - n * deep
        b = a - deep
        with m.same("tooth"):
            m.solid([[[left, top - 0.1, a], [right, top - 0.1, a], [right, top + high, a - 0.55], [left, top + high, a - 0.55]], [[right, top + high, a - 0.55], [right, top + 0.1, b], [left, top + 0.1, b], [left, top + high, a - 0.55]],
                     [[right, top - 0.1, a], [right, top - 0.1, b], [right, top + 0.1, b], [right, top + high, a - 0.55]], [[left, top - 0.1, b], [left, top - 0.1, a], [left, top + high, a - 0.55], [left, top + 0.1, b]]], ["steelwork", "sheetteam", "rawcast", "rawcast"], 0.04)
            for x in np.linspace(left + 0.25, right - 0.25, 5)[:-1] + (right - left - 0.5) / 8:
                w = (right - left) / 8 - 0.35
                with m.only(0, 1):
                    m.face([[x - w, top + 0.45, a - 0.08], [x + w, top + 0.45, a - 0.08], [x + w, top + 2.45, a - 0.46], [x - w, top + 2.45, a - 0.46]], "warmglass")
            m.box([(left + right) / 2, top + high + 0.02, a - 0.62], [right - left + 0.3, 0.42, 0.6], "steelwork", bevel=0.04)
    # The house of the furnace, with a sunken roof.
    rim(m, x0 - 0.15, left - 0.05, z0 - 0.15, z1 + 0.15, top - 0.3, top + 0.95, 0.6, "rawcast")
    fx, fz = -9.6, -1.6
    m.lathe([fx, top - 0.05, fz], [(3.55, 0), (3.35, 1.0), (3.0, 1.6), (2.45, 4.2), (2.15, 4.4), (2.15, 5.7), (2.6, 5.9), (2.6, 6.6), (2.1, 6.6), (1.5, 5.8)], ["steelwork", "steelwork", "steelwork", "steelwork", "steelwork", "blackwork", "blackwork", "steelwork", "sootblack"], 18)
    fire(m, fx, top + 5.75, fz, 1.5, 16)
    with m.only(0, 2):
        m.lathe([fx, top + 2.05, fz], [(2.5, 0), (3.75, 0.15), (3.75, 0.6), (2.6, 0.6)], ["blackwork", "team", "team"], 18)
    with m.only(0, 1):
        for y, r_ in ((3.1, 2.72), (3.9, 2.55)):
            m.lathe([fx, top + y, fz], [(r_ - 0.05, 0), (r_ + 0.12, 0.03), (r_ + 0.10, 0.28), (r_ - 0.08, 0.3)], "blackwork", 18)
        for t in np.arange(6) * TURN / 6:
            m.place(fx + 3.42 * np.sin(t), 0, fz + 3.42 * np.cos(t), t)
            with m.same("tap"):
                m.box([0, top + 0.6, 0], [0.9, 0.8, 0.5], "steelwork", bevel=0.04)
                m.disc([0, top + 0.6, 0.26], [0, 0, 1], 0.24, "ember", 8)
        m.place()
    # The hoist that fills it: a slanting bridge from the yard to the mouth.
    a, b = np.array([fx, 0.4, 10.2]), np.array([fx, top + 6.6, fz + 2.0])
    along = unit(b - a)
    up = np.array([0, along[2] * -1, along[1]])
    at = lambda s, t, h: a + (b - a) * t + up * h + [s, 0, 0]
    m.solid([[at(-0.95, 0, 0.55), at(0.95, 0, 0.55), at(0.95, 1, 0.55), at(-0.95, 1, 0.55)], [at(0.95, 0, -0.35), at(0.95, 1, -0.35), at(0.95, 1, 0.55), at(0.95, 0, 0.55)], [at(-0.95, 1, -0.35), at(-0.95, 0, -0.35), at(-0.95, 0, 0.55), at(-0.95, 1, 0.55)],
             [at(-0.95, 0, -0.35), at(0.95, 0, -0.35), at(0.95, 0, 0.55), at(-0.95, 0, 0.55)]], ["blackwork", "steelwork", "steelwork", "steelwork"], 0.05)
    with m.only(0, 1):
        for s in (-0.55, 0.55):
            m.tube(at(s, 0.02, 0.60), at(s, 0.98, 0.60), 0.09, "steel", 6)
    with m.only(0, 2):
        for t in (0.12, 0.34, 0.58, 0.82):
            with m.same("sleeper"):
                m.solid([[at(-1.15, t - 0.02, 0.72), at(1.15, t - 0.02, 0.72), at(1.15, t + 0.02, 0.72), at(-1.15, t + 0.02, 0.72)]], "gilt")
        m.solid([[at(-0.75, 0.45, 1.5), at(0.75, 0.45, 1.5), at(0.75, 0.62, 1.5), at(-0.75, 0.62, 1.5)], [at(-0.75, 0.45, 0.6), at(0.75, 0.45, 0.6), at(0.75, 0.45, 1.5), at(-0.75, 0.45, 1.5)],
                 [at(0.75, 0.45, 0.6), at(0.75, 0.62, 0.6), at(0.75, 0.62, 1.5), at(0.75, 0.45, 1.5)], [at(-0.75, 0.62, 0.6), at(-0.75, 0.45, 0.6), at(-0.75, 0.45, 1.5), at(-0.75, 0.62, 1.5)]], "team", 0.05)
        for s in (-1.1, 1.1):
            m.tube([fx + s, 0.5, 6.0], [fx + s * 0.8, 6.0, 5.4], 0.26, "steelwork", 6)
    # Two chimneys behind it, and the pipe for the gas.
    for x in (-12.1, -7.3):
        stack(m, x, -8.1, top - 0.1, 16.8, 1.45)
    pipe(m, [[fx, top + 3.6, fz - 2.0], [fx, top + 3.6, -6.6], [fx + 0.6, top + 3.4, -7.6], [-7.8, top + 3.2, -8.0]], 0.6, "gilt", 8)
    # The gatehouse with its painted roof and a number on it.
    gx, w = 3.0, 4.6
    m.solid([[[gx - w, 0.5, 8.3], [gx + w, 0.5, 8.3], [gx + w, 8.6, 8.3], [gx - w, 8.6, 8.3]], [[gx + w, 0.5, 8.3], [gx + w, 0.5, 3.9], [gx + w, 8.6, 3.9], [gx + w, 11.2, 5.0], [gx + w, 8.6, 8.3]],
             [[gx - w, 0.5, 3.9], [gx - w, 0.5, 8.3], [gx - w, 8.6, 8.3], [gx - w, 11.2, 5.0], [gx - w, 8.6, 3.9]], [[gx + w, 8.6, 3.9], [gx - w, 8.6, 3.9], [gx - w, 11.2, 5.0], [gx + w, 11.2, 5.0]]], ["rawcast", "rawcast", "rawcast", "tin"], 0.06)
    slope = np.array([[gx - w + 0.35, 8.72, 8.75], [gx + w - 0.35, 8.72, 8.75], [gx + w - 0.35, 11.35, 5.0], [gx - w + 0.35, 11.35, 5.0]])
    low = slope - [0, 0.4, 0]
    m.solid([slope, [low[0], low[1], slope[1], slope[0]], [low[1], low[2], slope[2], slope[1]], [low[3], low[0], slope[0], slope[3]]], ["sheetteam", "team", "team", "team"], 0.04)
    normal = np.cross(slope[1] - slope[0], slope[3] - slope[0])
    number(m, "4", slope.mean(0), normal, slope[3] - slope[0], 2.9)
    for s in (-1, 1):
        with m.same("gate pillar"):
            m.box([gx + s * 4.45, 5.6, 7.9], [1.3, 10.2, 1.9], "rawcast", taper=(0.85, 0.85), bevel=0.07)
            with m.only(0, 2):
                m.box([gx + s * 4.45, 10.95, 7.9], [1.35, 0.6, 1.85], "steelwork", bevel=0.05)
    with m.only(0, 1):
        prism(m, [(gx - 3.4, 0.5), (gx + 3.4, 0.5), (gx + 3.4, 6.3), (gx - 3.4, 6.3)], 8.25, 8.45, "steelwork", bevel=0.04)
        m.face([[gx - 2.9, 0.55, 8.47], [gx + 2.9, 0.55, 8.47], [gx + 2.9, 5.8, 8.47], [gx - 2.9, 5.8, 8.47]], "blackwork")
        for k in range(1, 5):
            with m.same("leaf"):
                m.box([gx, 1.15 + k * 1.05, 8.46], [5.6, 0.92, 0.14], "tin", bevel=0.04)
        m.box([gx, 1.1, 8.46], [5.6, 1.0, 0.16], "caution")
    wheel_sign(m, gx, 7.45, 8.32, 1.0)
    # The lane out of it.
    m.box([gx, 0.58, 9.7], [6.6, 0.16, 2.6], "tin")
    with m.only(0, 2):
        for s in (-1, 1):
            with m.same("lane"):
                m.box([gx + s * 3.55, 0.62, 9.7], [0.5, 0.3, 2.6], "caution")
    # In the yard: a ladle full of iron, a fan tower, a tank, and ore in its bin.
    with m.only(0, 2):
        m.lathe([-4.6, 0.5, 7.6], [(1.25, 0.2), (1.6, 2.2), (1.8, 2.3), (1.8, 2.7), (1.45, 2.7), (1.35, 2.4)], ["blackwork", "steelwork", "steelwork", "steelwork", "blackwork"], 14)
        fire(m, -4.6, 2.9, 7.6, 1.35)
        for s in (-1, 1):
            m.box([-4.6 + s * 2.05, 1.7, 7.6], [0.45, 2.6, 0.9], "steelwork", bevel=0.05)
    cx, cz = 12.75, -8.2
    m.lathe([cx, 0.5, cz], [(1.95, 0), (1.75, 4.5), (1.95, 6.8), (2.05, 6.9), (2.05, 7.4), (1.75, 7.4), (1.7, 6.6)], ["steelwork", "steelwork", "team", "team", "team", "blackwork"], 16, cap="black")
    m.part = 3
    with m.only(0, 2):
        fan(m, cx, 7.3, cz, 1.6)
    m.part = 0
    m.lathe([12.85, 0.5, -3.7], [(1.85, 0), (1.85, 5.0), (1.2, 5.7)], ["steelwork", "steelwork"], 16, cap="team")
    with m.only(0, 1):
        for y in (1.4, 3.0, 4.6):
            m.lathe([12.85, y, -3.7], [(1.84, 0), (1.97, 0.03), (1.97, 0.3), (1.84, 0.33)], "blackwork", 16)
    with m.only(0, 2):
        rim(m, 11.0, 14.7, 1.4, 7.0, 0.5, 2.2, 0.45, "rawcast")
        m.lathe([12.85, 0.5, 4.2], [(2.3, 0.4), (1.3, 1.9), (0.3, 2.5)], "blackwork", 9, cap="blackwork")
    return m


def pillbox():
    """The gun turret: a low fort of concrete under plates of armour, and a heavy gun in a turret with edges."""
    m = Forge(1024, 203)
    m.clean, m.gain = 0.5, 1.14    # mostly dark steel: with all the dirt it was darker than before
    m.slab(block(4.95, 4.35, 1.9), 0, 0.4, "rawcast", "granite", inset=0.02, bevel=0.05)
    m.slab(block(4.5, 3.95, 1.7), 0.35, 1.75, "rawcast", inset=0, bevel=0.07, high=block(4.1, 3.55, 1.55))
    m.slab(block(4.45, 3.9, 1.7), 1.6, 2.05, "steelwork", "blackwork", bevel=0.05, bottom=True)
    # Eight plates that lean on the ring of the turret, the four at the corners are painted.
    out, inner = block(4.42, 3.87, 1.68), block(2.1, 2.05, 0.9)
    for k in range(8):
        n = (k + 1) % 8
        a, b, c, e = ([x, y, z] for (x, z), y in ((out[k], 2.0), (out[n], 2.0), (inner[n], 2.72), (inner[k], 2.72)))
        q = np.array([a, b, c, e])
        middle = q.mean(0)
        low = middle + (q - middle) * 0.955
        high = low + [0, 0.17, 0]
        m.solid([high] + [[low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i]] for i in range(4)], "team" if k % 2 else "greyplate", 0.05)
        with m.only(0, 1):
            normal = np.cross(high[1] - high[0], high[3] - high[0])
            m.row(d.on(high, 0.10, 0.12), d.on(high, 0.90, 0.12), normal, 0.45, 0.055, "steelwork")
    m.lathe([0, 2.4, 0], [(2.25, 0), (2.2, 0.42), (1.8, 0.45)], "blackwork", 20)
    # Slits with light behind them, under hoods of steel.
    for t, a in ((0, 3.78), (TURN / 4, 4.32), (-TURN / 4, 4.32)):
        m.place(a * np.sin(t), 0, a * np.cos(t), t)
        for x in (-1.15, 1.15):
            with m.only(0, 2), m.same("slit"):
                m.box([x, 1.18, 0.05], [1.5, 0.62, 0.34], "blackwork", bevel=0.05)
                with m.only(0, 1):
                    m.face([[x - 0.55, 1.05, 0.225], [x + 0.55, 1.05, 0.225], [x + 0.55, 1.28, 0.225], [x - 0.55, 1.28, 0.225]], "warmglass")
    m.place(0, 0, -3.7, np.pi)
    with m.only(0, 2):
        m.box([0, 1.05, 0.05], [1.3, 1.5, 0.35], "steelwork", bevel=0.05)
    m.place()
    with m.only(0, 2):
        m.tube([-3.3, 2.0, -2.6], [-3.3, 5.1, -2.6], 0.05, "gun", 5)
        for x in (3.25, 2.55):
            m.lathe([x, 2.1, -2.55], [(0.22, 0), (0.22, 0.55), (0.42, 0.6), (0.42, 0.85), (0.1, 1.05)], "blackwork", 9)
    bags(m, [-2.95, 0.38, 4.05], [-1.2, 0.38, 4.05], 2)
    bags(m, [1.2, 0.38, 4.05], [2.95, 0.38, 4.05], 2)
    # The turret.
    m.part = 1
    low = [(1.0, 1.95), (1.95, 0.75), (1.95, -0.9), (1.15, -1.75), (-1.15, -1.75), (-1.95, -0.9), (-1.95, 0.75), (-1.0, 1.95)]
    high = [(0.8, 1.15), (1.4, 0.45), (1.4, -0.75), (0.8, -1.3), (-0.8, -1.3), (-1.4, -0.75), (-1.4, 0.45), (-0.8, 1.15)]
    m.slab(low, 2.86, 4.15, "greyplate", "team", bevel=0.07, high=high)
    m.slab([(x * 1.03, z * 1.03) for x, z in low], 2.8, 3.05, "blackwork", bevel=0.04)
    with m.only(0, 2):
        m.box([0, 3.42, 1.55], [1.35, 1.0, 1.1], "blackwork", taper=(0.85, 0.7), bevel=0.08)
        m.lathe([-0.65, 4.13, -0.55], [(0.48, 0), (0.48, 0.16), (0.36, 0.22)], "steelwork", 10, cap="blackwork")
        m.box([0.75, 4.27, 0.2], [0.5, 0.3, 0.6], "blackwork", bevel=0.05)
    with m.only(0, 1):
        for k in (0, 1, 2, 4, 5, 6):
            a, b = low[k], low[k + 1]
            c, e = high[k + 1], high[k]
            q = np.array([[a[0], 2.86, a[1]], [b[0], 2.86, b[1]], [c[0], 4.15, c[1]], [e[0], 4.15, e[1]]])
            m.row(d.on(q, 0.12, 0.30), d.on(q, 0.88, 0.30), np.cross(q[1] - q[0], q[3] - q[0]), 0.35, 0.05, "steelwork")
    m.part = 2
    m.tube([0, 3.4, 1.7], [0, 3.4, 2.9], 0.42, "steelwork", 10, bevel=0.03)
    m.tube([0, 3.4, 2.7], [0, 3.4, 4.3], 0.28, "blackwork", 8)
    m.tube([0, 3.4, 4.0], [0, 3.4, 4.6], 0.44, "steelwork", 10, bevel=0.03)
    m.disc([0, 3.4, 4.605], [0, 0, 1], 0.26, "black", 10)
    m.part = 0
    return m


def flak():
    """The tower against aircraft: brick between leaning ribs of steel, a broad platform, and two long guns between plates of armour."""
    m = Forge(1024, 204)
    m.told, m.stood, m.foot = True, True, 0.5
    around(m, [(3.25, 0), (3.2, 0.5)], "rawcast", "granite", bevel=0.05)
    around(m, [(2.75, 0.45), (2.7, 1.1), (2.55, 1.15)], "rawcast")
    around(m, [(2.5, 1.1), (2.05, 6.4)], "brick")
    around(m, [(2.0, 5.9), (3.05, 6.8), (3.05, 7.75), (2.7, 7.75), (2.7, 7.3)], ["rawcast", "team", "team", "blackwork"], "tin", bevel=0.05)
    lean = -np.arctan2(0.45, 5.3)
    for k in range(8):
        t = (k + 0.5) * TURN / 8
        m.place(2.95 * np.sin(t), 0, 2.95 * np.cos(t), t)
        with m.same("rib"):
            m.box([0, 3.6, 0], [0.55, 6.3, 0.75], "rawcast", taper=(0.85, 0.75), shift=(0, -0.34), bevel=0.05)
        t = k * TURN / 8
        m.place(2.5 * np.sin(t), 1.1, 2.5 * np.cos(t), t, lean)
        if k:
            window(m, 0, 2.5, 0.75, 1.7)
        with m.only(0, 1), m.same("belt"):
            m.box([0, 1.6, 0.03], [1.75, 0.35, 0.16], "steelwork", bevel=0.03)
        m.place(3.05 * np.sin(t), 0, 3.05 * np.cos(t), t)
        with m.only(0, 2), m.same("merlon"):
            m.box([0, 7.85, -0.17], [1.1, 0.42, 0.42], "rawcast", bevel=0.04)
    m.place()
    with m.only(0, 2):
        m.box([0, 1.6, 2.55], [1.35, 2.3, 0.7], "rawcast", bevel=0.05)
        with m.only(0, 1):
            m.box([0, 1.45, 2.92], [0.9, 1.8, 0.1], "blackwork", bevel=0.03)
            m.lathe([0, 2.45, 2.98], [(0.16, 0), (0.16, 0.2)], "warmglass", 8, cap="blackwork")
    # The guns on their turntable.
    m.part = 1
    m.lathe([0, 7.4, 0], [(1.68, 0), (1.68, 0.5), (1.45, 0.6)], "blackwork", 16, cap="steelwork")
    for s in (-1, 1):
        # A cheek of armour that leans outwards.
        x0, x1 = s * 1.1, s * 1.85
        side_ = [(-1.55, 7.95), (1.45, 7.95), (1.6, 9.0), (0.7, 10.0), (-1.3, 10.0)]
        a, b = [[x0 + (y - 7.95) * s * 0.06, y, z] for z, y in side_], [[x1 - (y - 7.95) * s * 0.16, y, z] for z, y in side_]
        n = 5
        faces = [b if s < 0 else b[::-1], a[::-1] if s < 0 else a] + [[a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]] if s < 0 else [b[k], b[(k + 1) % n], a[(k + 1) % n], a[k]] for k in range(n)]
        m.solid(faces, ["team"] * 7, 0.06)
        with m.only(0, 2), m.same("drum"):
            m.tube([s * 0.18, 9.35, 0.05], [s * 0.88, 9.35, 0.05], 0.62, "gilt", 12, bevel=0.04)
    m.box([0, 8.7, -0.35], [2.1, 1.5, 1.5], "greyplate", bevel=0.06)
    with m.only(0, 2):
        m.box([0, 9.0, 0.75], [1.7, 0.7, 0.8], "blackwork", bevel=0.05)
        m.box([0, 9.0, -1.35], [1.5, 0.8, 0.6], "blackwork", bevel=0.05)
    m.part = 2
    for s in (-0.5, 0.5):
        with m.same("barrel"):
            m.tube([s, 9.1, 0.9], [s, 9.1, 2.7], 0.27, "steelwork", 8, bevel=0.03)
            m.tube([s, 9.1, 2.6], [s, 9.1, 4.5], 0.15, "blackwork", 7)
            m.tube([s, 9.1, 4.3], [s, 9.1, 4.88], 0.19, "steelwork", 8, thin=0.29)
    m.part = 0
    _climbed(m)
    return m


def _climbed(m):
    """The Flak Tower: rain from its platform, soot from its guns, empty cases at its foot."""
    g = 0.5
    for t in np.arange(8) * TURN / 8: m.stain("water", [2.35 * np.sin(t), 6.3, 2.35 * np.cos(t)], 4.5, 1.1), m.stain("rust", [2.45 * np.sin(t + 0.12), 2.6, 2.45 * np.cos(t + 0.12)], 1.3, 0.8)
    m.stain("soot", [0, 7.7, 2.7], 1.5), m.stain("rust", [0, 1.0, 2.95], 1.0, 0.6)
    y_.crate(m, 2.55, g, 1.3, (0.6, 0.42, 0.42), 1.1), y_.barrel(m, -2.6, g, 1.25, "drum_green")
    y_.poster(m, "number", [0.0, 3.35, 2.33], [0, 0.09, 1], 0.72)
    with m.only(0, 0):
        for k in range(9): m.tube([0.95 + 0.2 * (k % 3), g + 0.05, 2.72 + 0.12 * (k // 3)], [1.15 + 0.2 * (k % 3), g + 0.05, 2.80 + 0.12 * (k // 3)], 0.035, "brass", 6)
    t = 3 * TURN / 16


def target(m, x, y, z, radius):
    """A target for shooting, leaning back so that one sees it from above."""
    m.place(x, y, z, 0, -0.75)
    with m.only(0, 2):
        m.tube([0, radius, -0.12], [0, radius, 0], radius, "wood", 14)
        m.disc([0, radius, 0.01], [0, 0, 1], radius * 0.98, "bullseye", 14)
    m.place()


def bullseye(s):
    far = np.hypot(s.a, s.b - s.high / 2) / (s.high / 2)
    dark = (np.floor(far * 2.5 + 0.5) % 2) < 0.5
    return np.where(dark[..., None], np.array([0.09, 0.09, 0.10]), np.array([0.88, 0.88, 0.86])), 0.8, 0.0, 0, 0


def drillsand(s):
    """Trodden sand of a drill yard."""
    return np.array([0.50, 0.42, 0.225]) * (0.78 + 0.40 * noise(s.P, 1.2, 95))[..., None], 0.95, 0.0, 0, 0


def hall():
    """The Drill Hall: a high hall with a gable in steps, and beside it two yards on the roofs, one for shooting and one for climbing."""
    m = Forge(1024, 205)
    m.slab(block(9.95, 6.15, 1.2), 0, 0.5, "rawcast", "granite", inset=0.01, bevel=0.05)
    for s in (-1, 1):
        x0, x1 = (3.5, 8.75) if s > 0 else (-8.75, -3.5)
        mid = (x0 + x1) / 2
        m.place()
        m.box([mid, 2.9, -0.55], [x1 - x0, 4.8, 8.4], "brick", "drillsand")
        rim(m, x0 - (s < 0) * 0.15, x1 + (s > 0) * 0.15, -4.9, 3.8, 5.0, 6.35, 0.55, "rawcast")
        m.place(s * 8.75, 0, -0.55, s * TURN / 4)
        ribs(m, -3.9, 3.9, 4, 0.5, 5.6, (0.75, 0.42))
        for x in (-2.6, 0, 2.6):
            window(m, x, 1.8, 1.35, 2.8)
        m.place(mid, 0, -4.75, np.pi)
        ribs(m, -2.3, 2.3, 3, 0.5, 5.6, (0.75, 0.42))
        for x in (-1.15, 1.15):
            window(m, x, 1.8, 1.25, 2.8)
        # The side gates, with painted roofs over them.
        m.place(mid + s * 0.1, 0, 3.65)
        with m.same("side gate"):
            for x in (-1.95, 1.95):
                m.box([x, 2.6, 0.25], [0.6, 4.4, 0.6], "steelwork", bevel=0.05)
            with m.only(0, 1):
                m.face([[-1.7, 0.5, 0.05], [1.7, 0.5, 0.05], [1.7, 4.0, 0.05], [-1.7, 4.0, 0.05]], "blackwork")
                for y in (0.95, 1.85, 2.75, 3.6):
                    m.box([0, y, 0.07], [3.2, 0.8, 0.12], "tin", bevel=0.03)
            m.solid([[[-2.35, 4.25, 1.75], [2.35, 4.25, 1.75], [2.35, 5.05, 0.05], [-2.35, 5.05, 0.05]], [[-2.35, 4.0, 1.75], [2.35, 4.0, 1.75], [2.35, 4.25, 1.75], [-2.35, 4.25, 1.75]],
                     [[2.35, 4.0, 1.75], [2.35, 4.8, 0.05], [2.35, 5.05, 0.05], [2.35, 4.25, 1.75]], [[-2.35, 4.8, 0.05], [-2.35, 4.0, 1.75], [-2.35, 4.25, 1.75], [-2.35, 5.05, 0.05]]], ["sheetteam", "team", "team", "team"], 0.03)
    m.place()
    # The high hall. Its gate goes up behind the stone over it.
    w, z0, z1, eaves, ridge = 3.55, -5.2, 4.2, 7.3, 9.9
    m.solid([[[-w, 0.5, z1], [w, 0.5, z1], [w, eaves, z1], [0, ridge, z1], [-w, eaves, z1]], [[w, 0.5, z0], [-w, 0.5, z0], [-w, eaves, z0], [0, ridge, z0], [w, eaves, z0]],
             [[w, 0.5, z1], [w, 0.5, z0], [w, eaves, z0], [w, eaves, z1]], [[-w, 0.5, z0], [-w, 0.5, z1], [-w, eaves, z1], [-w, eaves, z0]]], "brick")
    for s in (-1, 1):
        a, b, c, e = [s * (w + 0.3), eaves - 0.05, z1], [s * (w + 0.3), eaves - 0.05, z0 - 0.2], [0, ridge + 0.17, z0 - 0.2], [0, ridge + 0.17, z1]
        q = [a, b, c, e] if s > 0 else [b, a, e, c]
        low = np.array(q) - [0, 0.3, 0]
        m.solid([q, [low[0], low[1], q[1], q[0]]] + ([[low[1], low[2], q[2], q[1]]] if s > 0 else [[low[3], low[0], q[0], q[3]]]), ["sheetteam", "team", "team"], 0.03)
    # A row of windows along the ridge.
    m.box([0, ridge + 0.12, -0.7], [1.7, 0.9, 6.6], "steelwork", bevel=0.05)
    m.solid([[[-0.95, ridge + 0.5, 2.75], [0.95, ridge + 0.5, 2.75], [0, ridge + 0.62, 2.75]]], "steelwork")
    with m.only(0, 1):
        for s in (-1, 1):
            for z in np.linspace(-3.2, 1.8, 4):
                x = s * 0.45
                m.face([[x - 0.32, ridge + 0.585, z + 0.62], [x + 0.32, ridge + 0.585, z + 0.62], [x + 0.32, ridge + 0.585, z - 0.62], [x - 0.32, ridge + 0.585, z - 0.62]], "warmglass")
    # The front gable in steps, with a star.
    steps = [(-3.95, 6.9), (3.95, 6.9), (3.95, 8.35), (2.6, 8.35), (2.6, 9.4), (1.3, 9.4), (1.3, 10.35), (-1.3, 10.35), (-1.3, 9.4), (-2.6, 9.4), (-2.6, 8.35), (-3.95, 8.35)]
    out = [[[*steps[k], 4.1], [*steps[(k + 1) % 12], 4.1], [*steps[(k + 1) % 12], 5.05], [*steps[k], 5.05]] for k in range(12)]
    m.solid(out + [[[x, y, 5.05] for x, y in steps], [[x, y, 4.1] for x, y in steps[::-1]]], "rawcast", 0.06)
    for s in (-1, 1):
        with m.same("portal"):
            m.box([s * 2.95, 3.7, 4.6], [2.0, 6.5, 0.95], "rawcast", bevel=0.06)
    m.box([0, 5.55, 4.75], [4.0, 2.75, 0.62], "rawcast", bevel=0.05)
    m.box([0, 4.25, 5.1], [4.1, 0.4, 0.35], "team", bevel=0.04)
    wheel_sign(m, 0, 6.9, 5.04, 1.35)
    m.face([[-2.0, 0.5, 4.23], [2.0, 0.5, 4.23], [2.0, 4.3, 4.23], [-2.0, 4.3, 4.23]], "black")
    m.part = 1
    m.box([0, 2.33, 4.36], [3.9, 3.6, 0.10], "steelwork")
    with m.only(0, 1):
        for x in (-1.45, -0.5, 0.5, 1.45):
            m.box([x, 2.33, 4.42], [0.28, 3.5, 0.10], "tin", bevel=0.02)
        m.box([0, 0.95, 4.44], [3.9, 0.7, 0.10], "caution")
    m.part = 0
    # The yard for shooting on the left, the yard for climbing on the right.
    for x in (-6.25, -4.4):
        target(m, x, 5.35, -3.3, 0.9)
    with m.only(0, 2):
        m.box([-6.1, 5.65, 1.7], [4.0, 0.7, 0.7], "wood", bevel=0.05)
        for z in (-2.6, -0.4, 1.8):
            with m.same("frame"):
                for x in (4.6, 7.6):
                    m.box([x, 6.1, z], [0.3, 1.7, 0.3], "wood")
                m.box([6.1, 6.95, z], [3.5, 0.3, 0.34], "wood")
        for x in (5.2, 6.1, 7.0):
            with m.same("beam"):
                m.box([x, 7.15, -0.4], [0.22, 0.2, 5.0], "wood")
    with m.only(0, 2):
        stack(m, 7.85, -4.0, 5.2, 10.2, 0.62, 10, 2, "small stack")
        stack(m, -7.85, -4.0, 5.2, 10.2, 0.62, 10, 2, "small stack")
    return m


def furnace():
    """The Heat Plant: three boilers with fire behind their doors, three chimneys with painted bands, and a flywheel in the roof."""
    m = Forge(1024, 206)
    m.told, m.stood, m.foot = True, True, 0.5
    m.slab(block(7.95, 5.95, 1.3), 0, 0.5, "rawcast", "granite", inset=0.01, bevel=0.05)
    x, z0, z1, top = 7.1, -5.4, 1.0, 5.9
    m.box([0, (0.5 + top) / 2, (z0 + z1) / 2], [2 * x, top - 0.5, z1 - z0], "brick", "tin")
    rim(m, -x - 0.15, x + 0.15, z0 - 0.12, z1 + 0.15, top - 0.3, top + 0.95, 0.5, "rawcast")
    m.place(0, 0, z0, np.pi)
    ribs(m, -6.7, 6.7, 5, 0.5, 5.9)
    for n in range(4):
        window(m, -5.02 + n * 3.35, 1.7, 1.6, 3.2)
    for s in (-1, 1):
        m.place(s * x, 0, (z0 + z1) / 2, s * TURN / 4)
        ribs(m, -2.8, 2.8, 3, 0.5, 5.9)
        for a in (-1.4, 1.4):
            window(m, a, 1.7, 1.4, 3.2)
    m.place()
    # The chimneys, with bands of paint, fat at their feet.
    for n in (-4.7, 0, 4.7):
        with m.same("foot"):
            m.box([n, top + 0.5, -3.45], [3.3, 1.2, 3.1], "rawcast", taper=(0.85, 0.85), bevel=0.07)
        h, r = 14.8 - 6.9, 1.32
        with m.same("chimney"):
            m.lathe([n, 6.9, -3.45], [(r, 0), (r * 0.94, 2.3), (r * 0.88, 4.2), (r * 0.84, h - 1.3), (r * 1.06, h - 1.0), (r * 1.06, h), (r * 0.84, h), (r * 0.54, h - 0.75)],
                    ["brick", "team", "brick", "steelwork", "team", "team", "sootblack"], 14)
            fire(m, n, 14.05, -3.45, r * 0.54, 12)
            with m.only(0, 1):
                for y in (2.3, 4.2):
                    m.lathe([n, 6.9 + y, -3.45], [(r * 0.9, -0.15), (r * 1.0, -0.13), (r * 0.99, 0.13), (r * 0.86, 0.15)], "steelwork", 14)
    # The boilers: painted drums with hoops, and a fire door each.
    for n in (-4.7, 0, 4.7):
        with m.same("boiler"):
            y, r = 2.75, 1.5
            m.box([n, 1.05, 3.1], [2.5, 1.2, 4.3], "rawcast", taper=(0.8, 1), bevel=0.06)
            m.tube([n, y, 0.9], [n, y, 5.1], r, "sheetteam", 16)
            for z in (1.55, 4.75):
                m.tube([n, y, z - 0.3], [n, y, z + 0.3], r + 0.14, "steelwork", 16)
            m.tube([n, y, 5.0], [n, y, 5.35], r * 0.86, "blackwork", 16, thin=r * 0.66)
            m.disc([n, y, 5.36], [0, 0, 1], r * 0.60, "ember", 14)
            with m.only(0, 1):
                for a in (-0.3, 0, 0.3):
                    m.box([n + a, y, 5.38], [0.12, 1.75, 0.08], "blackwork")
            with m.only(0, 2):
                m.lathe([n, y + r - 0.1, 3.15], [(0.55, 0), (0.55, 0.55), (0.42, 0.6)], "steelwork", 10, cap="blackwork")
                m.hose([[n, y + r + 0.3, 3.0], [n, y + r + 1.7, 2.9], [n, y + r + 2.35, 2.3], [n, y + r + 2.45, 0.4]], 0.36, "gilt", 8)
    # A flywheel turns in the roof, between windows with light behind them.
    for n in (-1, 1):
        with m.only(0, 2), m.same("lantern"):
            m.box([n * 4.3, top + 0.35, -0.45], [4.4, 0.8, 1.7], "steelwork", taper=(0.95, 0.75), bevel=0.05)
            with m.only(0, 1):
                for k in (-1.45, 0, 1.45):
                    m.face([[n * 4.3 + k - 0.6, top + 0.765, 0.1], [n * 4.3 + k + 0.6, top + 0.765, 0.1], [n * 4.3 + k + 0.6, top + 0.765, -1.0], [n * 4.3 + k - 0.6, top + 0.765, -1.0]], "warmglass")
    m.lathe([0, top - 0.05, -0.55], [(1.62, 0), (1.62, 0.55), (1.35, 0.55)], "steelwork", 16)
    m.part = 3
    with m.only(0, 2):
        gear(m, 0, top + 0.65, -0.55, 0.85, 1.2, 0.35, 10, 0.32, "gilt", 6)
    m.part = 0
    # Coal on the left, and pillars of porcelain for the current on the right.
    with m.only(0, 2):
        m.lathe([-7.0, 0.5, 3.4], [(0.85, 0), (0.7, 0.7), (0.15, 1.2)], "blackwork", 8, cap="blackwork")
        for z in (2.2, 3.7):
            with m.same("insulator"):
                m.lathe([7.05, 0.5, z], [(0.5, 0), (0.5, 0.7), (0.25, 0.75), (0.42, 1.1), (0.22, 1.3), (0.40, 1.65), (0.20, 1.85), (0.36, 2.2), (0.12, 2.5)], ["steelwork", "steelwork"] + ["blackwork"] * 6, 9, cap="gilt")
    _stoked(m)
    return m


def _stoked(m):
    """The Heat Plant burns day and night."""
    g = 0.5
    for n in (-4.7, 0, 4.7):
        m.stain("soot", [n, 13.6, -3.45], 3.4), m.stain("soot", [n, 3.6, 5.3], 1.7), m.stain("oil", [n, g, 5.4], 1.0), m.stain("water", [n + 1.2, 6.9, -2.6], 1.3, 1.0)
        for z in (1.7, 3.2, 4.6): m.stain("rust", [n - 1.35, 3.2, z], 1.6, 0.5), m.stain("rust", [n + 1.35, 3.2, z], 1.6, 0.5)
        m.stain("rust", [n + 0.5, 12.6, -2.35], 3.0, 0.5)
    for x in (-5.9, -3.3, -1.6, 1.7, 3.3, 6.2): m.stain("water", [x, 5.6, 1.05], 4.2, 0.9), m.stain("water", [x, 5.6, -5.45], 4.4, 0.9)
    for s in (-1, 1):
        for z in (-4.6, -2.2, 0.2): m.stain("water", [s * 7.1, 5.6, z], 4.4, 0.9)
        y_.downpipe(m, (s * 3.35, -5.42), (0, -1), g, 5.7, 0.09, "blackwork")
    y_.door(m, [2.35, g, 1.03], [0, 0, 1], 0.95, 2.0, "team", "steelwork"), y_.fuse_box(m, [-2.35, 2.0, 1.02], [0, 0, 1], 0.6, 0.8)
    y_.barrels(m, 2.35, g, 4.6, "drum_green", 0.2, 4), y_.crate(m, -2.35, g, 3.4, (0.7, 0.5, 0.9), 0.15), y_.seat(m, -2.3, g, 1.75, 0.0, 1.3, False)
    m.stain("oil", [-6.6, g, 3.6], 1.5), m.stain("soot", [-7.0, g, 3.4], 1.4)
    with m.only(0, 1):
        for k, (x, z, r) in enumerate(((-6.05, 4.3, 0.24), (-6.5, 4.75, 0.17), (-5.95, 3.7, 0.13), (-7.2, 4.5, 0.15))): m.lathe([x, g, z], [(r, 0), (r * 0.8, r * 0.7), (r * 0.2, r)], "blackwork", 6, cap="blackwork")
    y_.vent_box(m, [6.0, 4.3, 1.02], [0, 0, 1], 0.8, 0.5), y_.poster(m, "habit", [-6.05, 3.3, 1.03], [0, 0, 1], 0.9)
    y_.ladder(m, (0.0, -5.42), (0, 0, -1), g, 6.8, 0.5, True), y_.aerial(m, 6.3, 5.95, -0.2, 2.2, 4)
    for s in (-1, 1): m.stain("rust", [s * 1.55, 6.4, -0.55], 0.9, 0.9)


def drydock():
    """The shipyard: a basin between two quays under a great crane, a winch that turns, and the bow of a ship that is being built."""
    m = Forge(1024, 207)
    m.dusty = False
    X, Z, w, back, deck = 15.4, 11.95, 6.4, -3.3, 3.0
    low = -1.2
    # The quays around the basin.
    shape = [(X, Z), (X, -Z), (-X, -Z), (-X, Z), (-w, Z), (-w, back), (w, back), (w, Z)]
    walls = [[[shape[k][0], low, shape[k][1]], [shape[(k + 1) % 8][0], low, shape[(k + 1) % 8][1]], [shape[(k + 1) % 8][0], deck, shape[(k + 1) % 8][1]], [shape[k][0], deck, shape[k][1]]] for k in range(8)]
    m.solid(walls, "granite")
    for x0, x1, z0, z1 in ((-X, -w, -Z, Z), (w, X, -Z, Z), (-w, w, -Z, back)):
        m.face([[x0, deck, z1], [x1, deck, z1], [x1, deck, z0], [x0, deck, z0]], "granite")
    for c, s in (([-w - 0.35, deck, (Z + back) / 2 - 0.4], [0.9, 0.5, Z - back + 0.7]), ([w + 0.35, deck, (Z + back) / 2 - 0.4], [0.9, 0.5, Z - back + 0.7]), ([0, deck, back - 0.35], [2 * w - 0.2, 0.5, 0.9])):
        m.box(c, s, "caution", bevel=0.05)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([s * (X - 0.25), deck + 0.1, 0], [0.6, 0.5, 2 * Z - 0.1], "rawcast", bevel=0.05)
            for z in (0.0, 4.4, 8.8):
                with m.same("fender"):
                    m.box([s * (w - 0.05), 1.3, z], [0.55, 2.4, 0.9], "blackwork", bevel=0.08)
            for z in (-7.5, -2.5, 2.5, 7.5):
                with m.same("buttress"):
                    m.box([s * (X - 0.05), 0.8, z], [0.5, 3.8, 1.3], "granite", bevel=0.05)
        for x in (-10.8, -5.4, 0, 5.4, 10.8):
            with m.same("buttress back"):
                m.box([x, 0.8, -Z + 0.05], [1.3, 3.8, 0.5], "granite", bevel=0.05)
    # The workshop behind the basin, with a painted roof and two chimneys.
    m.box([0, 5.4, -8.1], [10.6, 4.9, 5.6], "brick")
    q = [[-5.75, 7.6, -4.9], [5.75, 7.6, -4.9], [5.75, 10.1, -8.3], [-5.75, 10.1, -8.3]]
    p = [[5.75, 7.6, -11.2], [-5.75, 7.6, -11.2], [-5.75, 10.1, -8.3], [5.75, 10.1, -8.3]]
    drop = lambda c: [c[0], c[1] - 0.45, c[2]]
    m.solid([q, p, [drop(q[0]), drop(q[1]), q[1], q[0]], [drop(p[0]), drop(p[1]), p[1], p[0]], [drop(q[1]), drop(p[0]), p[0], q[2], q[1]], [drop(p[1]), drop(q[0]), q[0], q[3], p[1]]], ["sheetteam", "sheetteam", "team", "team", "rawcast", "rawcast"], 0.04)
    with m.only(0, 2):
        for x in (-3.4, 3.4):
            with m.same("skylight"):
                m.solid([[[x - 1.3, 8.75, -5.6], [x + 1.3, 8.75, -5.6], [x + 1.3, 9.75, -7.0], [x - 1.3, 9.75, -7.0]], [[x - 1.3, 7.9, -5.6], [x + 1.3, 7.9, -5.6], [x + 1.3, 8.75, -5.6], [x - 1.3, 8.75, -5.6]],
                         [[x + 1.3, 7.9, -5.6], [x + 1.3, 9.2, -7.0], [x + 1.3, 9.75, -7.0], [x + 1.3, 8.75, -5.6]], [[x - 1.3, 9.2, -7.0], [x - 1.3, 7.9, -5.6], [x - 1.3, 8.75, -5.6], [x - 1.3, 9.75, -7.0]]], ["warmglass", "steelwork", "steelwork", "steelwork"], 0)
    for angle, a, half, count in ((0, -5.3, 5.3, 5), (np.pi, 10.9, 5.3, 5)):
        m.place(0, 0, a if not angle else -a, angle)
        ribs(m, -half + 0.4, half - 0.4, count, 3.0, 7.4, (0.7, 0.4))
        for n in range(count - 1):
            window(m, (-half + 0.4) + (2 * half - 0.8) / (count - 1) * (n + 0.5), 3.7, 1.3, 2.6)
    for s in (-1, 1):
        m.place(s * 5.3, 0, -8.1, s * TURN / 4)
        for a in (-1.3, 1.3):
            window(m, a, 3.7, 1.3, 2.6)
    m.place()
    for x in (-2.1, 0.6):
        stack(m, x, -9.9, 8.0, 14.3, 0.95, 12, 3)
    # The bridge of the crane stands still on its four legs, and the trolley runs on it.
    for z in (-0.75, 4.75):
        with m.same("girder"):
            m.box([0, 12.35, z], [27.2, 0.5, 0.9], "steelwork", bottom=True, bevel=0.04)
            m.box([0, 14.55, z], [27.2, 0.5, 1.15], "team", bottom=True, bevel=0.05)
            for x in np.linspace(-13.2, 13.2, 9):
                m.box([x, 13.45, z], [0.42, 1.8, 0.5], "steelwork")
            with m.only(0, 2):
                for k, x in enumerate(np.linspace(-13.2, 13.2, 9)[:-1]):
                    a, b = (12.55, 14.35) if k % 2 else (14.35, 12.55)
                    m.tube([x, a, z], [x + 3.3, b, z], 0.17, "steelwork", 4, smooth=False, ends=False)
        for s in (-1, 1):
            with m.same(f"leg {s}"):
                foot = [[s * 7.8 + i * 0.55, 3.1, z + j * 0.6] for i, j in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
                head = [[s * 9.0 + i * 0.42, 12.2, z + j * 0.42] for i, j in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
                m.solid([[foot[k], foot[(k + 1) % 4], head[(k + 1) % 4], head[k]] for k in range(4)], "rawcast", 0.05)
    with m.only(0, 2):
        for s in (-1, 1):
            for a, b in ((3.6, 11.4), (11.4, 3.6)):
                m.tube([s * (7.8 + 1.2 * (a - 3.1) / 9.1), a, -0.4], [s * (7.8 + 1.2 * (b - 3.1) / 9.1), b, 4.4], 0.17, "steelwork", 4, smooth=False, ends=False)
            m.box([s * 13.3, 14.5, 2.0], [0.6, 0.5, 4.6], "steelwork", bevel=0.04, bottom=True)
            m.box([s * 7.85, 3.35, 2.0], [1.7, 0.7, 7.4], "blackwork", bevel=0.05)
    m.part = 1
    m.place(0, 0.27, 0)
    m.box([0.6, 15.05, 2.0], [6.0, 0.5, 6.9], "tin", bottom=True, bevel=0.05)
    m.box([0.0, 16.4, 2.0], [4.0, 2.4, 4.6], "greyplate", bevel=0.06)
    m.solid([[[-2.35, 17.5, 4.65], [2.35, 17.5, 4.65], [2.35, 18.6, 2.0], [-2.35, 18.6, 2.0]], [[2.35, 17.5, -0.65], [-2.35, 17.5, -0.65], [-2.35, 18.6, 2.0], [2.35, 18.6, 2.0]], [[2.35, 17.5, 4.65], [2.35, 17.5, -0.65], [2.35, 18.6, 2.0]], [[-2.35, 17.5, -0.65], [-2.35, 17.5, 4.65], [-2.35, 18.6, 2.0]]], ["sheetteam", "sheetteam", "team", "team"], 0.03)
    with m.only(0, 1):
        m.face([[-1.6, 15.9, 4.32], [1.6, 15.9, 4.32], [1.6, 17.1, 4.32], [-1.6, 17.1, 4.32]], "warmglass")
    with m.only(0, 2):
        m.tube([2.75, 15.95, 0.4], [2.75, 15.95, 3.6], 0.62, "gilt", 10)
        for z in (1.5, 2.5):
            m.tube([2.75, 15.2, z], [2.4, 8.2, 2.0], 0.06, "gun", 4, ends=False)
        m.box([2.4, 7.6, 2.0], [1.1, 1.3, 0.8], "caution", bevel=0.06, bottom=True)
        m.hose([[2.4, 7.0, 2.0], [2.4, 6.3, 2.0], [2.75, 5.9, 2.0], [2.55, 5.45, 2.0], [2.1, 5.6, 2.0]], 0.16, "gun", 6)
    m.place()
    # The winch on the left quay. Only its gear turns.
    m.part = 0
    m.lathe([-11.2, deck, -7.4], [(2.7, 0), (2.6, 0.45), (1.6, 0.5), (1.5, 1.0)], ["rawcast", "rawcast", "blackwork"], 18, cap="blackwork")
    m.part = 3
    with m.only(0, 2):
        gear(m, -11.2, deck + 0.75, -7.4, 1.25, 2.0, 0.5, 14, 0.5, "gilt", 6)
        m.lathe([-11.2, deck + 0.8, -7.4], [(0.7, 0), (0.55, 0.9), (0.9, 1.7)], "steelwork", 10, cap="team")
    m.part = 0
    # The bow of a ship on its blocks, half plated, on the right quay.
    zs = [-0.4, 2.2, 4.6, 6.8, 8.6, 9.8]
    top, keel, high = [1.9, 1.95, 1.75, 1.3, 0.65, 0.04], [1.3, 1.25, 0.95, 0.5, 0.14, 0.02], [5.9, 5.9, 6.05, 6.3, 6.65, 6.95]
    cx = 11.9
    for s in (-1, 1):
        rows = [[[cx + s * keel[k], 3.7, zs[k] - (1.0 if k == 5 else 0)] for k in range(6)], [[cx + s * (keel[k] * 0.35 + top[k] * 0.65), 4.8, zs[k] - (0.5 if k == 5 else 0)] for k in range(6)], [[cx + s * top[k], high[k], zs[k]] for k in range(6)]]
        rows = rows if s < 0 else [row[::-1] for row in rows]
        m.sheet(rows, "greyplate", crease=50, coarse=([0, 2], range(6)))
        inner = [[[cx + s * (top[k] - 0.02), high[k], zs[k]] for k in range(6)], [[cx + s * max(0.0, top[k] - 0.4), high[k], zs[k] - (0.6 if k == 5 else 0)] for k in range(6)], [[cx + s * max(0.0, top[k] - 0.5), 4.3, zs[k] - (0.8 if k == 5 else 0)] for k in range(6)]]
        inner = inner if s < 0 else [row[::-1] for row in inner]
        m.sheet(inner, "tin", crease=40, coarse=(range(3), range(6)))
    m.face([[cx - 1.5, 4.32, 8.2], [cx + 1.5, 4.32, 8.2], [cx + 1.5, 4.32, -0.4], [cx - 1.5, 4.32, -0.4]], "black")
    with m.only(0, 2):
        for z in (0.6, 2.2, 3.8, 5.4):
            with m.same("frame of the ship"):
                m.box([cx, 5.5, z], [3.0, 0.3, 0.3], "gilt")
        for z in (0.4, 3.2, 6.0):
            with m.same("keel block"):
                m.box([cx, 3.35, z], [3.2, 0.75, 0.7], "wood", bevel=0.05)
        for x in (-10.0, -11.2, -12.4):
            with m.same("pipe"):
                m.tube([x, deck + 0.5, 4.8], [x, deck + 0.5, 10.4], 0.52, "tin", 9)
        for z in (-8.6, -5.4):
            with m.same("tank"):
                m.lathe([12.0, deck, z], [(1.45, 0), (1.45, 2.9), (0.9, 3.5)], ["steelwork", "steelwork"], 14, cap="team")
        for s in (-1, 1):
            for z in (1.0, 9.9):
                with m.same("bollard"):
                    m.lathe([s * 7.4, deck, z if s < 0 or z > 5 else -2.2], [(0.32, 0), (0.24, 0.5), (0.42, 0.6), (0.36, 0.85)], "blackwork", 9, cap="blackwork")
    return m


for _paint in (bullseye, drillsand):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))


# ---- The second group: mast, laboratory, smelter, oil, drill and silo ----

def jetpad(s):
    """The place of one jet, seen from above: a light edge, a broad frame in the colour of the side, dark ground inside, and what the engine has burnt."""
    x, z = np.abs(s.P[..., 0]) - 13, s.P[..., 2]
    if abs(np.mean(s.N[1])) < 0.5:
        return rawcast(s)
    light, rough, *_ = rawcast(s)
    red, white, yellow = np.array([0.98, 0.70, 0.70]), np.array([0.80, 0.80, 0.78]), np.array([0.82, 0.68, 0.14])
    joint = np.maximum(lines(x, 3.0, 0.07), lines(z, 3.0, 0.07))
    ground = np.array([0.20, 0.20, 0.205]) * ((0.86 + 0.28 * noise(s.P, 1.4, 45)) * (1 - 0.35 * joint))[..., None]
    frame = np.maximum(np.abs(x) - 3.55, np.abs(z) - 8.55)      # how far outside of the frame
    colour = np.where((frame > -1.5)[..., None], red * (0.90 + 0.14 * noise(s.P, 0.9, 46))[..., None], ground)
    colour = np.where((np.abs(frame + 1.58) < 0.09)[..., None], white, colour)
    colour = np.where((frame > 0)[..., None], light, colour)
    mark = (np.abs(x) < 0.13) & (np.abs(z + 0.5) < 5.2) | (np.abs(np.hypot(x, z + 0.4) - 1.9) < 0.13)
    colour = np.where(mark[..., None], yellow, colour)
    burnt = 1 - smooth(0.5, 2.9, np.hypot(x * 1.1, (z + 6.4) * 0.75) + 1.2 * (noise(s.P, 0.9, 48) - 0.5))
    return colour * (1 - 0.72 * burnt)[..., None], rough, 0.0, 0, -0.01 * joint


def ore(s):
    """Rock with gold in it. It shines a little by itself, because the paint of a country also covers what looks up."""
    lump = noise(s.P, 0.38, 141, 2)
    share = smooth(0.30, 0.52, lump)[..., None]
    return np.array([0.56, 0.42, 0.05]) * (1 - share) + np.array([0.90, 0.66, 0.05]) * share, 0.6, 0.2, 0.09, 0.05 * lump


def melt(s):
    """Molten gold with a skin that breaks. It holds enough green to stay gold in the paint of every side."""
    crack = smooth(0.09, 0.0, np.abs(noise(s.P, 0.9, 162) - 0.5))[..., None]
    return np.array([0.86, 0.60, 0.05]) * (1 - crack) + np.array([1.0, 0.84, 0.30]) * crack, 0.6, 0.0, 0.30 + 0.20 * crack[..., 0], 0


def bullion(s):
    """Bars of pure gold."""
    return np.array([0.97, 0.74, 0.09]) * (0.86 + 0.22 * noise(s.P, 0.5, 163))[..., None] * (1 - 0.30 * smooth(0.06, 0.0, s.edge))[..., None], 0.35, 0.25, 0.09, 0


def oldcopper(s):
    """The belly of the still, with green where the rain runs. Redder, and it would take the colour of the side."""
    green = smooth(0.52, 0.72, noise(s.P * [1, 0.35, 1], 0.8, 166))[..., None] * 0.55
    colour = np.array([0.66, 0.51, 0.25]) * (0.82 + 0.36 * noise(s.P, 0.6, 167))[..., None]
    return (colour * (1 - green) + np.array([0.26, 0.48, 0.40]) * green) * (1 - 0.4 * lines(s.b, 1.2, 0.07))[..., None], 0.40, 0.4, 0, 0


def flame(s):
    """A flame of burning gas."""
    up = np.clip(s.b / np.maximum(s.high, 0.01), 0, 1)[..., None]
    return np.array([1.0, 0.52, 0.10]) * (1 - up) + np.array([0.95, 0.24, 0.04]) * up, 0.9, 0.0, 0.60, 0


def trefoil(s):
    """White paint, and in the middle of the model the sign for radiation, seen from above."""
    colour, rough, *_ = paints.enamel(s, (0.84, 0.85, 0.85))
    x, z = s.P[..., 0], s.P[..., 2]
    far, way = np.hypot(x, z), np.arctan2(x, z)
    inside = far < 2.35
    dark = (np.cos(3 * way) > 0) & (far > 0.68) & (far < 2.05) | (far < 0.42)
    colour = np.where(inside[..., None], np.where(dark[..., None], 0.05, np.array([0.86, 0.66, 0.08])), colour)
    return colour, rough, 0.05, 0, 0


for _paint in (jetpad, ore, melt, bullion, oldcopper, flame, trefoil):
    setattr(paints.Paint, _paint.__name__, staticmethod(_paint))
paints.SOFT |= {"melt", "flame"}


def spun(m, base, profile, paints_, sides, keep, far=10):
    """A round shape. Its coarsest level has only the rows named in keep, the paint of each last one, and fewer sides."""
    with m.only(0, 2):
        m.lathe(base, profile, paints_, sides)
    each = paints_ if isinstance(paints_, list) else [paints_]
    with m.only(3):
        m.lathe(base, [profile[k] for k in keep], [each[min(k - 1, len(each) - 1)] for k in keep[1:]], far)


def chimney(m, x, z, y0, y1, r, sides=14, bands=4, thin=0.80):
    """A stack with a simple shape for the coarsest level."""
    with m.only(0, 2):
        stack(m, x, z, y0, y1, r, sides, bands, thin=thin)
    q, h = r * thin, y1 - y0
    with m.only(3):
        m.lathe([x, y0, z], [(r, 0), (q, h - 1.4), (q * 1.22, h - 1.2), (q * 1.22, h), (q * 0.85, h - 0.1), (0.02, h - 1.5)], ["brick", "steelwork", "steelwork", "sootblack", "ember"], 9)


def cog(m, x, y, z, inner, outer, tooth, count, thick, material="gilt", spokes=6, spoke="steelwork", hub="steelwork"):
    """A gear that stands and looks to the front. z: its middle."""
    ring = lambda sides, r, d: [[x + r * np.cos(t), y + r * np.sin(t), z + d] for t in np.linspace(0, TURN, sides, endpoint=False)]
    h = thick / 2
    for first, last, sides in ((0, 1, 28), (2, 2, 16), (3, 3, 10)):
        with m.only(first, last):
            m.sheet([ring(sides, r, d) for r, d in ((inner, -h), (outer, -h), (outer, h), (inner, h), (inner, -h))[first == 3:]], material, True, 30, coarse=(range(5 - (first == 3)), range(sides + 1)))
            if first < 3:
                m.sheet([ring(sides, r, d) for r, d in ((inner * 0.32, -h * 1.2), (inner * 0.32, h * 1.4), (0.001, h * 1.4))], hub, True, 30, coarse=(range(3), range(sides + 1)))
    out = lambda t, r: [x + r * np.cos(t), y + r * np.sin(t), z]
    for t in np.arange(count) * TURN / count:
        with m.only(0, 2), m.same(f"cog {outer}"):
            m.tube(out(t, outer - 0.06), out(t, outer + tooth), TURN * outer / count * 0.33, material, 4, False)
    for t in np.arange(spokes) * TURN / spokes:
        with m.same(f"cog spoke {outer}"):
            m.beam(out(t, inner * 0.25), out(t, inner + 0.05), inner * 0.18, spoke)


def gable(m, x, z, wide, deep, y0, eaves, ridge, wall="brick", over=0.35):
    """A house whose ridge runs along x, with a painted roof."""
    a, b, c, e = x - wide / 2, x + wide / 2, z - deep / 2, z + deep / 2
    m.solid([[[a, y0, e], [b, y0, e], [b, eaves, e], [a, eaves, e]], [[b, y0, c], [a, y0, c], [a, eaves, c], [b, eaves, c]],
             [[b, y0, e], [b, y0, c], [b, eaves, c], [b, ridge, z], [b, eaves, e]], [[a, y0, c], [a, y0, e], [a, eaves, e], [a, ridge, z], [a, eaves, c]]], wall)
    drop = over * (ridge - eaves) / (deep / 2)
    A, B = a - over, b + over
    for s in (1, -1):
        q = [[A, eaves - drop + 0.2, z + s * (deep / 2 + over)], [B, eaves - drop + 0.2, z + s * (deep / 2 + over)], [B, ridge + 0.2, z], [A, ridge + 0.2, z]]
        q = q if s > 0 else [q[1], q[0], q[3], q[2]]
        low = [[p[0], p[1] - 0.35, p[2]] for p in q]
        m.solid([q, [low[0], low[1], q[1], q[0]], [low[1], low[2], q[2], q[1]], [low[3], low[0], q[0], q[3]]], ["sheetteam", "team", "team", "team"], 0.03)
    with m.only(0, 2):
        m.box([x, ridge + 0.22, z], [wide + 2 * over, 0.28, 0.6], "steelwork", bevel=0.03)


def tank(m, x, z, y, r, high, body="greyplate", hoops=2, sides=16, roof=0.30, name="tank"):
    """A round tank of plates with hoops, under a painted roof with a rim."""
    with m.same(name):
        with m.only(0, 2):
            m.lathe([x, y, z], [(r, 0), (r, high)], body, sides)
            m.lathe([x, y, z], [(r, high - 0.1), (r + 0.18, high), (r + 0.18, high + 0.45), (r - 0.05, high + 0.5)], ["blackwork", "team", "team"], sides)
        with m.only(3):
            m.lathe([x, y, z], [(r + 0.05, 0), (r + 0.05, high), (r + 0.18, high + 0.45), (0.02, high + 0.6 + r * roof)], [body, "team", "sheetteam"], min(sides, 15))
        with m.only(0, 2):
            m.lathe([x, y, z], [(r - 0.02, high + 0.47), (r * 0.22, high + 0.5 + r * roof), (r * 0.22, high + 0.8 + r * roof), (r * 0.02, high + 0.85 + r * roof)], ["sheetteam", "blackwork", "gilt"], 12, smooth=False)
        with m.only(0, 1):
            for t in (np.arange(hoops) + 0.6) / (hoops + 0.2):
                m.lathe([x, y + high * t, z], [(r - 0.02, -0.16), (r + 0.10, -0.14), (r + 0.10, 0.14), (r - 0.02, 0.16)], "blackwork", sides)


def mast():
    """The Airship Mast: a tower on four leaning legs around a shaft of brick, a round platform with the cabin of the crew, and an arm that catches airships."""
    m = Forge(1024, 211)
    m.slab(block(8.95, 8.95, 3.0), 0, 0.55, "rawcast", "granite", inset=0.01, bevel=0.05)
    top, foot = 23.6, 0.5
    half = lambda y: 6.55 - (y - foot) / (top - foot) * 4.45
    # The shaft of the lift, with light in its long windows.
    m.box([0, 12.2, 0], [3.7, 23.4, 3.7], "brick", taper=(0.76, 0.76))
    for k in range(4):
        m.place(0, 0, 0, k * TURN / 4)
        lean = lambda y: 1.86 - (y - 0.5) / 23.4 * 0.444
        with m.only(0, 1), m.same("light of the shaft"):
            for y0, y1 in ((3.0, 8.0), (10.2, 15.6), (17.8, 22.0)):
                m.solid([[[-0.72, y0, lean(y0) + 0.07], [0.72, y0, lean(y0) + 0.07], [0.72, y1, lean(y1) + 0.07], [-0.72, y1, lean(y1) + 0.07]]], "blackwork")
                m.face([[-0.5, y0 + 0.25, lean(y0) + 0.10], [0.5, y0 + 0.25, lean(y0) + 0.10], [0.5, y1 - 0.25, lean(y1) + 0.10], [-0.5, y1 - 0.25, lean(y1) + 0.10]], "warmglass")
    m.place()
    # Four legs, on feet of concrete.
    for sx in (-1, 1):
        for sz in (-1, 1):
            with m.same("leg"):
                w0, w1, a, b = 0.72, 0.46, half(foot), half(top)
                low = [[sx * a + i * w0, foot, sz * a + j * w0] for i, j in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
                high = [[sx * b + i * w1, top, sz * b + j * w1] for i, j in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
                m.solid([[low[k], low[(k + 1) % 4], high[(k + 1) % 4], high[k]] for k in range(4)], "rawcast", 0.05)
            with m.same("foot of the leg"):
                m.box([sx * 6.5, 1.55, sz * 6.5], [2.7, 2.2, 2.7], "rawcast", taper=(0.72, 0.72), bevel=0.08)
    # Two painted girdles hold them together, and crosses between.
    for y, h in ((8.9, 1.15), (16.7, 0.95)):
        for k in range(4):
            m.place(0, 0, 0, k * TURN / 4)
            with m.same(f"girdle {y}"):
                m.box([0, y, half(y)], [2 * half(y) + 1.1, h, 0.9], "team", bottom=True, bevel=0.05)
        m.place()
    with m.only(0, 2):
        for y0, y1 in ((2.4, 8.4), (9.4, 16.3), (17.1, 22.9)):
            for k in range(4):
                m.place(0, 0, 0, k * TURN / 4)
                with m.same(f"cross {y0}"):
                    for s in (-1, 1):
                        m.tube([s * half(y0), y0, half(y0)], [-s * half(y1), y1, half(y1)], 0.24, "steelwork", 4, smooth=False, ends=False)
        m.place()
    # The platform: a flaring crown, a painted parapet, and a cabin with windows all around.
    around(m, [(2.5, 22.3), (4.3, 24.0), (4.55, 24.1), (4.55, 25.3), (4.0, 25.3), (4.0, 24.7)], ["rawcast", "rawcast", "team", "team", "blackwork"], "tin", bevel=0.05)
    around(m, [(2.75, 24.6), (2.75, 25.3), (2.65, 26.9)], ["steelwork", "warmglass"])
    around(m, [(2.65, 26.8), (3.4, 26.9), (3.4, 27.3)], ["steelwork", "team"], bevel=0.04)
    around(m, [(3.4, 27.3), (1.25, 28.7)], "sheetteam", "steelwork", bevel=0.04)
    with m.only(0, 2):
        for k in range(8):
            t = (k + 0.5) * TURN / 8
            m.place(2.92 * np.sin(t), 0, 2.92 * np.cos(t), t)
            with m.same("post of the cabin"):
                m.box([0, 25.95, 0], [0.34, 2.0, 0.34], "steelwork")
        m.place()
    # The arm: it reaches out to the front and ends in a funnel that takes the nose of a ship.
    y = 29.35
    m.lathe([0, 28.6, 0], [(1.2, 0), (1.05, 1.5), (0.6, 1.8)], "steelwork", 12, cap="steelwork")
    m.solid([[[-0.6, y - 0.5, 5.9], [-0.35, y - 0.5, 5.9], [0.35, y - 0.5, 5.9], [0.35, y + 0.35, 5.9], [-0.35, y + 0.35, 5.9]][1:],
             [[0.35, y - 0.5, 5.9], [0.6, y - 0.7, -3.4], [0.6, y + 0.5, -3.4], [0.35, y + 0.35, 5.9]], [[-0.6, y - 0.7, -3.4], [-0.35, y - 0.5, 5.9], [-0.35, y + 0.35, 5.9], [-0.6, y + 0.5, -3.4]],
             [[-0.35, y + 0.35, 5.9], [0.35, y + 0.35, 5.9], [0.6, y + 0.5, -3.4], [-0.6, y + 0.5, -3.4]], [[-0.6, y - 0.7, -3.4], [0.6, y - 0.7, -3.4], [0.35, y - 0.5, 5.9], [-0.35, y - 0.5, 5.9]]], "greyplate", 0.04)
    m.box([0, y - 0.1, -3.5], [2.1, 1.7, 1.5], "blackwork", bottom=True, bevel=0.07)
    m.tube([0, y, 5.8], [0, y, 6.5], 0.62, "steelwork", 12)
    m.tube([0, y, 6.4], [0, y, 8.7], 0.62, "team", 12, thin=1.62, ends=False)
    m.tube([0, y, 8.6], [0, y, 9.1], 1.72, "blackwork", 12)
    m.disc([0, y, 9.12], [0, 0, 1], 1.42, "lantern", 12)
    # The radar on top of it turns.
    m.part = 3
    m.lathe([0, 30.3, 0], [(0.42, 0), (0.30, 0.5)], "blackwork", 8, cap="blackwork")
    bow = lambda x, up, d: [x, 31.3 + up, 0.55 - (x / 2.6) ** 2 * 0.8 + d]
    rows = [[bow(x, up, d) for x in np.linspace(-2.6, 2.6, 7)] for up, d in ((-0.75, 0), (0.75, 0), (0.75, -0.24), (-0.75, -0.24), (-0.75, 0))]
    m.sheet(np.array(rows)[::-1], "gilt", crease=30, coarse=(range(5), range(0, 7, 2)))
    m.part = 0
    # At its foot: the house of the engine behind, the winch in front, and the oil for it.
    gable(m, 0, -6.35, 6.6, 3.8, 0.5, 4.2, 5.9)
    m.place(0, 0, -8.25, np.pi)
    for x in (-1.9, 0, 1.9):
        window(m, x, 1.6, 1.1, 2.1)
    m.place()
    with m.only(0, 2):
        m.tube([-1.7, 1.75, 5.6], [1.7, 1.75, 5.6], 0.95, "blackwork", 12)
        for s in (-1, 1):
            m.tube([s * 1.55, 1.75, 5.6], [s * 2.0, 1.75, 5.6], 1.35, "gilt", 14)
            m.box([s * 2.5, 1.3, 5.6], [0.6, 1.6, 1.6], "rawcast", bevel=0.05)
        m.tube([0, 2.6, 5.6], [0, 28.2, 6.1], 0.07, "gun", 4, ends=False)
    tank(m, -6.9, 0, 0.5, 1.35, 2.9, "steelwork", 2, 14)
    pipe(m, [[-5.6, 1.1, 0], [-3.4, 1.1, 0], [-1.8, 1.1, 0]], 0.25, "gilt", 8)
    with m.only(0, 2):
        m.box([6.7, 1.45, 0], [2.2, 1.9, 3.4], "steelwork", "team", bevel=0.07)
        for z in (-0.8, 0.8):
            m.lathe([6.7, 2.4, z], [(0.6, 0), (0.6, 0.2), (0.46, 0.2)], "blackwork", 10, cap="black")
    return m


def mast_apron():
    """A place for a jet on each side of the mast. The pads and all heights are those of World.PadAt and Snapshot.AltitudeOf: the middle of each is 13 m beside the mast."""
    m = Forge(1024, 212)
    high = 0.15
    for side in (-1, 1):
        x = 13 * side
        m.box([x, (high - 0.35) / 2, 0], [8.0, high + 0.35, 18.0], "rawcast", "jetpad")
        number(m, "1" if side < 0 else "2", [x + 1.15, high, 5.6], [0, 1, 0], [0, 0, -1], 2.0, (0.82, 0.82, 0.80))
        # The wall behind the jet leans back and throws the blast upwards.
        a, b = x - 3.4, x + 3.4
        m.solid([[[a, high, -7.5], [b, high, -7.5], [b, 1.6, -8.35], [a, 1.6, -8.35]], [[a, 1.6, -8.35], [b, 1.6, -8.35], [b, 1.6, -8.8], [a, 1.6, -8.8]], [[b, high, -8.95], [a, high, -8.95], [a, 1.6, -8.8], [b, 1.6, -8.8]],
                 [[b, high, -7.5], [b, high, -8.95], [b, 1.6, -8.8], [b, 1.6, -8.35]], [[a, high, -8.95], [a, high, -7.5], [a, 1.6, -8.35], [a, 1.6, -8.8]]], ["blackwork", "caution", "steelwork", "steelwork", "steelwork"], 0.03)
        with m.only(0, 2):
            for k in (-3.3, 0, 3.3):
                with m.same("rib of the wall"):
                    m.solid([[[x + k - 0.2, high, -7.2], [x + k + 0.2, high, -7.2], [x + k + 0.2, 1.65, -8.2], [x + k - 0.2, 1.65, -8.2]], [[x + k + 0.2, high, -7.2], [x + k + 0.2, high, -8.2], [x + k + 0.2, 1.65, -8.2]], [[x + k - 0.2, high, -8.2], [x + k - 0.2, high, -7.2], [x + k - 0.2, 1.65, -8.2]]], "rawcast")
        # The pump beside the nose, and drums in the corner behind the wing.
        px, pz = side * 10.0, 7.4
        m.box([px, high + 0.6, pz], [1.3, 1.2, 1.9], "greyplate", "team", taper=(0.92, 0.94), bevel=0.06)
        with m.only(0, 2):
            m.tube([px + side * 0.5, high + 0.55, pz - 0.4], [px + side * 0.85, high + 0.55, pz - 0.4], 0.42, "gilt", 10)
            for dx, dz, paint in ((15.9, -6.0, "steelwork"), (16.45, -6.7, "gilt"), (15.7, -6.85, "steelwork")):
                m.lathe([side * dx, high, dz], [(0.38, 0), (0.38, 1.0)], paint, 9, cap="blackwork")
            for lx in (9.35, 16.65):
                for lz in (8.65, 3.0, -3.0) if lx > 10 else (8.65, 3.0):
                    with m.same("lamp"):
                        m.lathe([side * lx, high, lz], [(0.22, 0), (0.17, 0.22), (0.15, 0.42)], ["blackwork", "lantern"], 6, cap="lantern")
        with m.only(0, 1):
            m.hose([[px + side * 0.8, high + 0.2, pz - 0.7], [px + side * 1.1, high + 0.07, pz - 1.3], [px + side * 1.7, high + 0.07, pz - 1.8], [px + side * 1.5, high + 0.07, pz - 3.0], [px + side * 1.9, high + 0.07, pz - 3.8]], 0.08, "gun", 5)
    return m


def techworks():
    """The Tech Works: a hall under a painted roof with a great gear in its gable, planets of brass that turn on a tower in its middle, a coil for lightning, and a chimney."""
    m = Forge(1024, 213)
    m.slab(block(8.95, 6.95, 1.4), 0, 0.5, "rawcast", "granite", inset=0.01, bevel=0.05)
    w, z0, z1, eaves, ridge = 7.2, -5.7, 4.5, 6.6, 9.6
    m.solid([[[-w, 0.5, z1], [w, 0.5, z1], [w, eaves, z1], [0, ridge, z1], [-w, eaves, z1]], [[w, 0.5, z0], [-w, 0.5, z0], [-w, eaves, z0], [0, ridge, z0], [w, eaves, z0]],
             [[w, 0.5, z1], [w, 0.5, z0], [w, eaves, z0], [w, eaves, z1]], [[-w, 0.5, z0], [-w, 0.5, z1], [-w, eaves, z1], [-w, eaves, z0]]], "brick")
    for s in (-1, 1):
        m.place()
        a, b, c, e = [s * (w + 0.4), eaves + 0.05, z1 - 0.2], [s * (w + 0.4), eaves + 0.05, z0 - 0.25], [0, ridge + 0.25, z0 - 0.25], [0, ridge + 0.25, z1 - 0.2]
        q = [a, b, c, e] if s > 0 else [b, a, e, c]
        low = np.array(q) - [0, 0.4, 0]
        m.solid([q, [low[0], low[1], q[1], q[0]], [low[1], low[2], q[2], q[1]] if s > 0 else [low[3], low[0], q[0], q[3]]], ["sheetteam", "team", "team"], 0.03)
        # Windows in the roof, with light behind them.
        with m.only(0, 2):
            for z in (2.6,):
                with m.same("roof window"):
                    slope = np.arctan2(ridge - eaves, w)
                    p = lambda x, up: [s * x, eaves + 0.15 + (w - x) * np.tan(slope) + up]
                    q = [[*p(5.9, 0.42), z + 1.0], [*p(5.9, 0.42), z - 1.0], [*p(3.6, 0.42), z - 1.0], [*p(3.6, 0.42), z + 1.0]]
                    low = [[v[0], v[1] - 0.45, v[2]] for v in q]
                    q, low = (q, low) if s > 0 else (q[::-1], low[::-1])
                    m.solid([q] + [[low[k], low[(k + 1) % 4], q[(k + 1) % 4], q[k]] for k in range(4)], ["warmglass"] + ["steelwork"] * 4)
        m.place(s * w, 0, (z0 + z1) / 2, s * TURN / 4)
        ribs(m, -4.7, 4.7, 4, 0.5, 6.5)
        for n in range(3):
            window(m, (n - 1) * 3.13, 1.6, 1.6, 3.8)
    m.place(0, 0, z0, np.pi)
    ribs(m, -6.7, 6.7, 5, 0.5, 6.5)
    for n in range(4):
        window(m, -5.02 + n * 3.35, 1.6, 1.6, 3.8)
    m.place()
    # The gable in front: concrete in steps, two pillars, and the great gear with light in its middle.
    steps = [(-w - 0.3, 0.5), (w + 0.3, 0.5), (w + 0.3, 7.5), (5.2, 7.5), (5.2, 8.7), (3.5, 8.7), (3.5, 10.3), (-3.5, 10.3), (-3.5, 8.7), (-5.2, 8.7), (-5.2, 7.5), (-w - 0.3, 7.5)]
    m.solid([[[*steps[k], 4.3], [*steps[(k + 1) % 12], 4.3], [*steps[(k + 1) % 12], 5.1], [*steps[k], 5.1]] for k in range(1, 12)] + [[[x, y, 5.1] for x, y in steps], [[x, y, 4.3] for x, y in steps[::-1]]], "rawcast", 0.06)
    for s in (-1, 1):
        m.place(s * 5.35, 0, 5.1)
        window(m, 0, 1.7, 1.9, 4.0)
        m.place()
        with m.same("front pillar"):
            m.box([s * 3.2, 5.6, 5.45], [1.35, 10.3, 1.5], "rawcast", taper=(0.88, 0.85), bevel=0.06)
            m.box([s * 3.2, 11.0, 5.4], [1.75, 0.65, 1.75], "team", bevel=0.05)
    m.box([0, 9.75, 5.25], [5.2, 1.0, 0.7], "team", bevel=0.05)
    wheel_sign(m, 0, 6.35, 5.12, 2.35, 12)
    with m.only(2, 3):      # what the sign is painted on for the far levels
        m.face([[-2.45, 3.9, 5.25], [2.45, 3.9, 5.25], [2.45, 8.8, 5.25], [-2.45, 8.8, 5.25]], "rawcast")
    m.box([0, 3.4, 5.6], [3.6, 0.45, 1.5], "team", bottom=True, bevel=0.05)
    with m.only(0, 1):
        m.box([0, 1.85, 5.15], [2.5, 2.7, 0.2], "blackwork", bevel=0.04)
        for x in (-0.58, 0.58):
            m.box([x, 1.8, 5.26], [1.0, 2.4, 0.08], "steelwork", bevel=0.03)
    # The tower in the middle, and the planets on it.
    cz = -0.9
    around(m, [(3.15, 6.8), (2.95, 11.0)], "rawcast", z=cz)
    around(m, [(2.95, 10.6), (3.4, 10.9), (3.4, 11.7), (2.85, 11.7), (2.85, 11.2)], ["rawcast", "team", "team", "blackwork"], "tin", bevel=0.05, z=cz)
    for k in range(8):
        t = k * TURN / 8
        m.place(3.05 * np.sin(t), 0, cz + 3.05 * np.cos(t), t)
        with m.only(0, 1), m.same("tower window"):
            m.box([0, 9.45, -0.02], [1.7, 1.35, 0.2], "blackwork", bevel=0.03)
            m.face([[-0.65, 8.95, 0.095], [0.65, 8.95, 0.095], [0.65, 9.95, 0.095], [-0.65, 9.95, 0.095]], "warmglass")
    m.place()
    m.part = 3
    ball = lambda r, n=5: [(max(0.001, r * np.sin(t)), -r * np.cos(t)) for t in np.linspace(0, np.pi, n)]
    m.lathe([0, 11.2, cz], [(1.3, 0), (1.3, 0.35), (0.35, 0.6), (0.28, 1.5)], ["gilt", "gilt", "steelwork"], 14)
    m.lathe([0, 13.45, cz], ball(1.12, 7), "lantern", 16)
    for t, reach, r, y, paint in ((0.3, 2.75, 0.62, 12.6, "team"), (2.5, 2.35, 0.48, 12.2, "gilt"), (4.4, 3.0, 0.42, 13.0, "greyplate")):
        p = [reach * np.sin(t), y, cz + reach * np.cos(t)]
        m.tube([0, y - 0.35, cz], [p[0], y - 0.35, p[2]], 0.13, "gilt", 5)
        m.tube([p[0], y - 0.4, p[2]], p, 0.13, "gilt", 5)
        m.lathe([p[0], y + 0.3, p[2]], ball(r), paint, 10)
    with m.only(0, 2):
        m.lathe([0, 13.45, cz], [(1.45, -0.09), (1.75, -0.09), (1.75, 0.09), (1.45, 0.09), (1.45, -0.09)], "gilt", 18)
    m.part = 0
    # The coil behind on the left, on its own block, and the chimney on the right.
    for s in (-1, 1):
        with m.same("block of concrete"):
            m.box([s * 6.0, 4.4, -4.6], [3.6, 8.2, 3.6], "rawcast", taper=(0.9, 0.9), bevel=0.09)
        with m.only(0, 2):
            m.box([s * 6.0, 8.6, -4.6], [3.5, 0.5, 3.5], "steelwork", "tin", bevel=0.05)
    cx, cz = -6.0, -4.6
    turns = []
    for n in range(5):
        turns += [(1.02, n * 0.62), (0.70, n * 0.62 + 0.31)]
    spun(m, [cx, 8.8, cz], [(1.15, 0), (1.15, 0.35)] + [(r, y + 0.45) for r, y in turns] + [(0.7, 3.6)], ["blackwork"] + ["oldcopper"] * 11, 12, (1, 12), 9)
    with m.only(0, 2):
        m.lathe([cx, 13.0, cz], [(0.75, -0.62), (1.35, -0.50), (1.66, 0), (1.35, 0.50), (0.75, 0.62), (0.6, 0.35)], "greyplate", 16, cap="lantern")
    with m.only(3):
        m.lathe([cx, 13.0, cz], [(0.7, -0.6), (1.66, 0), (0.7, 0.6)], "greyplate", 12, cap="lantern")
    m.lathe([cx, 13.35, cz], [(0.5, 0), (0.42, 0.7), (0.001, 1.0)], "lantern", 8)
    chimney(m, 6.0, -4.6, 8.6, 15.6, 1.2, 14, 3)
    pipe(m, [[8.3, 0.5, -1.2], [8.3, 5.4, -1.2], [8.2, 6.0, -1.8], [7.6, 6.2, -3.4]], 0.38, "gilt", 8)
    # The boiler in the yard.
    with m.only(0, 2):
        m.tube([-8.0, 1.6, 5.75], [-4.9, 1.6, 5.75], 0.75, "team", 12)
        for x in (-7.3, -5.6):
            m.box([x, 0.95, 5.75], [0.5, 1.0, 1.5], "blackwork", bevel=0.04)
    return m


def mound(m, x0, x1, z0, z1, y, high, material="ore", seed=1):
    """A heap that lies between walls."""
    r = np.random.default_rng(seed)
    rows = [[[x0 + (x1 - x0) * i / 8, y + high * (1 - abs(i / 4 - 1) ** 2.2) * (1 - abs(j / 3 - 1) ** 2.4) * r.uniform(0.75, 1.15), z1 + (z0 - z1) * j / 6] for i in range(9)] for j in range(7)]
    m.sheet(rows, material, crease=20, coarse=(range(0, 7, 2), range(0, 9, 2)))
    if material == "ore":
        m.shapes[-1].lean = (0, 0.56, 0.8285)


def bars(m, x, y, z, turned=0.0, rows=(4, 3, 2), long=1.9, wide=0.66, high=0.36):
    """A heap of gold bars, larger than real ones."""
    m.place(x, y, z, turned)
    with m.only(0, 2), m.same("pallet"):
        m.box([0, 0.12, 0], [wide * 4.3, 0.24, long * 1.1], "wood", bevel=0.03)
    for level, count in enumerate(rows):
        for n in range(count):
            with m.only(0, 1), m.same("bar"):
                m.box([(n - (count - 1) / 2) * wide * 1.03, 0.24 + high * (level + 0.5), 0], [wide * 0.97, high, long * (1 - 0.04 * level)], "bullion", taper=(0.74, 0.90), bevel=0.02)
        with m.only(2, 3), m.same(f"row of bars {level}"):
            m.box([0, 0.24 + high * (level + 0.5), 0], [wide * count * 1.03, high, long * (1 - 0.04 * level)], "bullion", taper=(1 - 0.24 / count, 0.90))
    m.place()


def goldworks():
    """The Gold Smelter: a bottle of brick as high as a house, in which gold melts. A belt feeds it from the pit behind the bay, a crucible hangs in front, and bars lie in the yard."""
    m = Forge(1024, 214)
    bay, half, back = -5.7, 2.7, -0.8
    a, b, cut = 11.95, 8.95, 1.4
    m.slab([(-a, b - cut), (-a + cut, b), (bay - half, b), (bay - half, -b), (-a + cut, -b), (-a, -b + cut)], 0, 0.5, "rawcast", "granite", bevel=0.05)
    m.slab([(bay + half, b), (a - cut, b), (a, b - cut), (a, -b + cut), (a - cut, -b), (bay + half, -b)], 0, 0.5, "rawcast", "granite", bevel=0.05)
    m.box([bay, 0.25, (back - b) / 2], [half * 2, 0.5, back + b], "granite", skip="xXz")
    m.box([bay, 0.04, (back + b) / 2], [half * 2, 0.08, b - back], "tin", skip="xXz")
    for s in (-1, 1):
        with m.same("wall of the bay"):
            m.box([bay + s * 3.1, 1.2, 2.5], [0.7, 1.5, 6.6], "brick", bevel=0.05)
            m.box([bay + s * 3.1, 2.02, 2.5], [0.95, 0.28, 6.7], "caution", bevel=0.04)
        with m.same("post of the gate"):
            m.box([bay + s * 3.25, 3.1, 6.6], [1.2, 5.4, 1.4], "rawcast", taper=(0.88, 0.88), bevel=0.07)
            with m.only(0, 2):
                m.box([bay + s * 3.25, 6.0, 6.6], [1.4, 0.6, 1.6], "steelwork", bevel=0.05)
    m.box([bay, 5.35, 6.6], [5.6, 0.9, 1.25], "team", bottom=True, bevel=0.06)
    with m.only(0, 1):
        for x in (-1.5, 0, 1.5):
            m.lathe([bay + x, 4.62, 6.6], [(0.34, 0), (0.12, 0.28)], "blackwork", 8)
    # The pit with the ore.
    m.solid([[[bay - 3.0, 0.5, -0.8], [bay + 3.0, 0.5, -0.8], [bay + 3.0, 1.9, -0.6], [bay - 3.0, 1.9, -0.6]]], "steelwork")
    rim(m, bay - 3.0, bay + 3.0, -3.75, -0.6, 0.5, 2.0, 0.35, "steelwork")
    mound(m, bay - 2.8, bay + 2.8, -3.6, -0.8, 1.55, 1.2)
    # The engine house behind it, and the gear that drives the belt.
    ex, ez = bay - 0.1, -6.55
    gable(m, ex, ez, 9.0, 3.9, 0.5, 4.5, 6.5)
    m.place(ex, 0, ez - 1.95, np.pi)
    ribs(m, -4.2, 4.2, 5, 0.5, 4.5, (0.7, 0.35))
    for n in range(4):
        window(m, -3.15 + n * 2.1, 1.4, 1.1, 2.2)
    m.place(ex, 0, ez + 1.95)
    for x in (0.4, 2.1, 3.6):
        window(m, x, 1.9, 1.0, 1.9)
    m.place()
    wx, wy, wz = -7.6, 4.7, -4.01
    with m.only(0, 2):
        m.box([wx, 2.6, -4.45], [1.1, 4.4, 0.35], "steelwork")
    m.part = 3
    cog(m, wx, wy, wz, 1.25, 1.75, 0.34, 12, 0.5)
    m.part = 0
    # The smelter: a bottle of brick with hoops of steel, a foot of concrete, and mouths of fire around it.
    kx, kz = 4.6, -3.0
    body = [(4.0, 1.5), (4.02, 3.4), (3.75, 4.8), (3.15, 6.2), (2.5, 7.5), (2.05, 8.8), (1.95, 11.3)]
    around(m, [(4.35, 0.5), (4.2, 1.6)], "rawcast", "rawcast", n=12, bevel=0.06, x=kx, z=kz)
    spun(m, [kx, 0, kz], body, "brick", 20, (0, 1, 3, 5, 6), 12)
    spun(m, [kx, 0, kz], [(1.95, 10.6), (2.45, 11.0), (2.45, 12.1), (1.95, 12.1), (1.7, 11.5)], ["steelwork", "team", "team", "sootblack"], 18, (0, 1, 2, 3, 4), 11)
    fire(m, kx, 11.5, kz, 1.7, 16, "melt")
    width = lambda y: np.interp(y, [p[1] for p in body], [p[0] for p in body])
    with m.only(0, 2):
        for y in (3.6, 6.4):
            m.lathe([kx, 0, kz], [(width(y - 0.3) - 0.05, y - 0.3), (width(y - 0.3) + 0.20, y - 0.28), (width(y + 0.3) + 0.20, y + 0.28), (width(y + 0.3) - 0.05, y + 0.3)], "steelwork", 20)
    for k in range(8):
        m.place(kx + 4.0 * np.sin(k * TURN / 8), 0, kz + 4.0 * np.cos(k * TURN / 8), k * TURN / 8)
        if k in (0, 1, 2, 6, 7):
            with m.only(0, 2), m.same("mouth of fire"):
                prism(m, [(x, 1.4 + y) for x, y in arch(1.9, 1.9, 3)], -0.3, 0.28, "steelwork", bevel=0.04)
                m.face([[x, 1.55 + y, 0.30] for x, y in arch(1.35, 1.5, 3)], "melt")
        t = (k + 0.5) * TURN / 8
        m.place(kx, 0, kz, t)
        with m.only(0, 2), m.same("rib of the smelter"):
            m.solid([[[-0.35, 0.5, 4.75], [0.35, 0.5, 4.75], [0.28, 5.6, 3.75], [-0.28, 5.6, 3.75]], [[0.35, 0.5, 4.75], [0.35, 0.5, 3.6], [0.28, 5.6, 3.2], [0.28, 5.6, 3.75]], [[-0.35, 0.5, 3.6], [-0.35, 0.5, 4.75], [-0.28, 5.6, 3.75], [-0.28, 5.6, 3.2]], [[-0.28, 5.6, 3.75], [0.28, 5.6, 3.75], [0.28, 5.6, 3.2], [-0.28, 5.6, 3.2]]], "rawcast", 0.05)
    m.place()
    # A painted floor around its neck, where the belt arrives.
    spun(m, [kx, 0, kz], [(2.1, 8.2), (3.2, 8.7), (3.2, 9.2), (2.0, 9.2)], ["steelwork", "team", "team"], 16, (0, 1, 2, 3), 11)
    # The belt with ore on it.
    foot, top = np.array([bay + 1.5, 1.7, -2.3]), np.array([kx - 1.7, 10.3, -2.9])
    way = unit(top - foot)
    out = unit(np.cross(way, UP))
    up = np.cross(out, way)
    at = lambda s, t, h: foot + (top - foot) * t + out * s + up * h
    m.solid([[at(-1.05, 0, 0.45), at(1.05, 0, 0.45), at(1.05, 1, 0.45), at(-1.05, 1, 0.45)][::1], [at(1.05, 0, -0.35), at(1.05, 1, -0.35), at(1.05, 1, 0.45), at(1.05, 0, 0.45)], [at(-1.05, 1, -0.35), at(-1.05, 0, -0.35), at(-1.05, 0, 0.45), at(-1.05, 1, 0.45)],
             [at(-1.05, 0, -0.35), at(1.05, 0, -0.35), at(1.05, 0, 0.45), at(-1.05, 0, 0.45)], [at(1.05, 1, -0.35), at(-1.05, 1, -0.35), at(-1.05, 1, 0.45), at(1.05, 1, 0.45)], [at(1.05, 0, -0.35), at(-1.05, 0, -0.35), at(-1.05, 1, -0.35), at(1.05, 1, -0.35)]],
            ["steelwork", "steelwork", "steelwork", "steelwork", "steelwork", "blackwork"], 0.04)
    m.sheet([[at(-0.72, t, 0.47), at(-0.3, t, 0.74), at(0.3, t, 0.74), at(0.72, t, 0.47)] for t in (0.02, 0.98)], "ore", crease=50)
    m.shapes[-1].lean = (0, 0.56, 0.8285)    # or the shader takes level gold for a roof
    with m.only(0, 2):
        for t in (0.36, 0.68):
            p = at(0, t, -0.3)
            for s in (-1, 1):
                m.beam([p[0], p[1], p[2] + s * 0.8], [p[0], 0.5, p[2] + s * 1.5], 0.42, "steelwork")
    # The tall chimney with its flue.
    x, z = 10.0, -6.9
    m.box([x, 1.8, z], [3.1, 2.8, 3.1], "rawcast", taper=(0.88, 0.88), bevel=0.07)
    chimney(m, x, z, 3.1, 17.4, 1.25, 14, 5, thin=0.72)
    pipe(m, [[kx + 2.6, 5.6, kz - 1.8], [kx + 4.0, 5.6, kz - 2.9], [x - 0.6, 5.4, z + 0.4]], 0.6, "steelwork", 10)
    # The crucible hangs under a painted beam, and the gold runs into moulds below.
    px, pz = 5.7, 5.4
    for s in (-1, 1):
        with m.same("frame of the crucible"):
            for d_ in (-1, 1):
                m.beam([px + s * 3.35, 0.5, pz + d_ * 1.7], [px + s * 3.2, 6.0, pz + d_ * 1.45], 0.5, "greyplate")
            with m.only(0, 2):
                m.box([px + s * 3.3, 0.75, pz], [1.1, 0.5, 4.4], "rawcast", bevel=0.05)
    m.box([px, 6.2, pz - 1.5], [7.8, 0.8, 0.8], "team", bottom=True, bevel=0.06)
    m.box([px, 6.2, pz + 1.5], [7.8, 0.8, 0.8], "team", bottom=True, bevel=0.06)
    with m.only(0, 2):
        for s in (-1, 1):
            m.box([px + s * 3.4, 6.25, pz], [0.9, 0.6, 3.6], "steelwork", bottom=True, bevel=0.05)
            m.box([px + s * 2.1, 4.9, pz], [0.3, 2.6, 0.5], "blackwork", bottom=True)
    spun(m, [px, 0, pz], [(0.9, 1.7), (1.5, 2.2), (1.8, 3.6), (2.0, 3.7), (2.0, 4.25), (1.65, 4.25), (1.6, 3.9)], ["blackwork", "steelwork", "steelwork", "gilt", "gilt", "blackwork"], 16, (0, 3, 4, 6), 11)
    fire(m, px, 3.95, pz, 1.62, 14, "melt")
    m.box([px, 0.85, pz + 2.35], [5.0, 0.8, 1.5], "steelwork", bevel=0.05)
    with m.only(0, 1):
        for n in range(5):
            m.face([[px - 2.2 + n * 0.92, 1.27, pz + 2.9], [px - 1.52 + n * 0.92, 1.27, pz + 2.9], [px - 1.52 + n * 0.92, 1.27, pz + 1.8], [px - 2.2 + n * 0.92, 1.27, pz + 1.8]], "melt")
    bars(m, -0.4, 0.5, 6.3, 0.10)
    bars(m, -0.3, 0.5, 3.4, -0.06)
    bars(m, 10.55, 0.5, 2.0, np.pi / 2 + 0.05)
    m.lathe([-10.6, 0.5, 1.6], [(1.1, 0), (0.8, 0.9), (0.2, 1.4)], "blackwork", 8, cap="blackwork")
    return m


def oilworks():
    """The Oil Works: a great pump nods in front of its boiler house, a still of copper cooks the oil, two tanks keep it, and what is left over burns."""
    m = Forge(1024, 215)
    m.slab(block(9.95, 6.95, 1.2), 0, 0.5, "rawcast", "granite", inset=0.01, bevel=0.05)
    # The pump: legs like an A, a heavy painted beam with a round head over the well, and a gear at its other end.
    z, pivot = 2.9, np.array([-4.3, 6.4, 2.9])
    m.box([-3.7, 0.8, z], [8.4, 0.7, 3.3], "rawcast", bevel=0.06)
    for s in (-1, 1):
        with m.same("leg of the pump"):
            for x in (-1.7, 1.5):
                m.beam([pivot[0] + x, 1.0, z + s * 1.3], [pivot[0] + 0.12 * x, pivot[1] + 0.1, z + s * 0.62], 0.5, "greyplate")
            with m.only(0, 2):
                m.beam([pivot[0] - 0.95, 3.4, z + s * 1.0], [pivot[0] + 0.85, 3.4, z + s * 1.0], 0.3, "steelwork")
    m.tube(pivot + [0, 0, -0.95], pivot + [0, 0, 0.95], 0.5, "gilt", 10)
    front, rear = pivot + [-3.7, 0.95, 0], pivot + [3.7, -0.55, 0]
    way = unit(front - rear)
    up = np.array([-way[1], way[0], 0]) * (-1 if way[0] < 0 else 1)
    at = lambda t, h, d_: rear + (front - rear) * t + up * h + [0, 0, d_]
    for h0, h1, wide, paint in ((-0.32, 0.72, 0.42, "team"), (-0.52, -0.30, 0.62, "steelwork"), (0.70, 0.88, 0.62, "team")):
        q = [at(0, h0, 0), at(0, h1, 0), at(1, h1, 0), at(1, h0, 0)]
        f, b = [p + [0, 0, wide] for p in q], [p - [0, 0, wide] for p in q]
        m.solid([f[::-1] if np.cross(f[1] - f[0], f[2] - f[0])[2] < 0 else f, b if np.cross(b[1] - b[0], b[2] - b[0])[2] < 0 else b[::-1]] +
                [[f[k], b[k], b[(k + 1) % 4], f[(k + 1) % 4]] if np.dot(np.cross(b[k] - f[k], f[(k + 1) % 4] - f[k]), (f[k] + f[(k + 1) % 4]) / 2 - at(0.5, (h0 + h1) / 2, 0)) > 0 else [f[(k + 1) % 4], b[(k + 1) % 4], b[k], f[k]] for k in range(4)], paint, 0.04)
    reach = np.hypot(3.7, 0.95) + 0.65
    outer = [pivot + [-reach * np.cos(t), reach * np.sin(t), 0] for t in np.linspace(-0.36, 0.68, 6)]
    inner = [pivot + [-(reach - 1.25) * np.cos(t), (reach - 1.25) * np.sin(t), 0] for t in (0.46, 0.04)]
    shape = outer + inner
    lo, hi = [p + [0, 0, -0.55] for p in shape], [p + [0, 0, 0.55] for p in shape]
    n8 = len(shape)
    m.solid([hi[::-1], lo] + [[hi[n], hi[(n + 1) % n8], lo[(n + 1) % n8], lo[n]] for n in range(n8)], "gilt", 0.05)
    well = pivot[0] - reach + 0.1
    with m.only(0, 2):
        m.tube([well, 1.6, z], [well, pivot[1] - 0.4, z], 0.12, "steel", 5, ends=False)
    spun(m, [well, 0.5, z], [(0.75, 0), (0.75, 0.75), (0.42, 0.85), (0.42, 1.6), (0.6, 1.65), (0.6, 1.95), (0.2, 2.2)], ["blackwork", "blackwork", "team", "steelwork", "steelwork", "gilt"], 10, (0, 1, 4, 6), 8)
    cx, cy = -0.7, 2.55
    m.box([cx + 0.2, 1.9, z - 0.75], [2.4, 2.3, 1.7], "steelwork", "team", bevel=0.07)
    with m.only(0, 2):
        for s in (-1, 1):
            m.beam([cx + 0.2, cy + 0.4, z + s * 0.45], [rear[0], rear[1] - 0.1, z + s * 0.45], 0.26, "steelwork")
        m.tube([cx, cy, z - 0.5], [cx, cy, z + 0.8], 0.26, "blackwork", 8)
    m.part = 3
    cog(m, cx, cy, z + 0.98, 1.12, 1.50, 0.26, 12, 0.4)
    m.part = 0
    # The boiler house with its painted roof, and the chimney.
    hx, hz = -4.7, -3.9
    gable(m, hx, hz, 7.4, 4.6, 0.5, 4.4, 6.6)
    for turned, sign in ((0, 1), (np.pi, -1)):
        m.place(hx, 0, hz + sign * 2.3, turned)
        ribs(m, -3.4, 3.4, 4, 0.5, 4.4, (0.7, 0.35))
        for x in (-2.27, 0, 2.27):
            window(m, x, 1.4, 1.3, 2.2)
    m.place()
    m.box([-8.55, 1.6, -5.5], [2.6, 2.4, 2.6], "rawcast", taper=(0.88, 0.88), bevel=0.07)
    chimney(m, -8.55, -5.5, 2.7, 13.9, 1.1, 14, 4)
    # The still: a belly of copper over a ring of fire, with a long neck that bends down to the tank.
    sx, sz = 1.5, -2.7
    m.lathe([sx, 0, sz], [(2.0, 0.5), (1.9, 1.5), (1.65, 1.6), (1.65, 2.0)], ["rawcast", "rawcast", "ember"], 14)
    spun(m, [sx, 0, sz], [(1.65, 1.95), (1.95, 2.7), (1.95, 3.7), (1.5, 4.9), (0.85, 5.7), (0.55, 6.6), (0.5, 7.4)], "oldcopper", 16, (0, 2, 4, 6), 11)
    with m.only(0, 2):
        m.lathe([sx, 0, sz], [(1.95, 3.0), (2.12, 3.05), (2.12, 3.5), (1.95, 3.55)], "blackwork", 16)
        m.hose([[sx, 7.2, sz], [sx + 0.1, 7.95, sz], [sx + 0.6, 8.3, sz - 0.05], [sx + 1.2, 8.0, sz - 0.1], [sx + 2.5, 6.9, sz - 0.3], [sx + 3.2, 6.5, sz - 0.4]], 0.46, "oldcopper", 9)
    with m.only(3):
        m.beam([sx, 7.6, sz], [sx + 3.4, 6.5, sz - 0.4], 0.8, "oldcopper")
    # Two tanks, with hoops and painted roofs.
    tank(m, 6.65, -3.55, 0.5, 3.0, 5.0, name="large tank", hoops=2, sides=20)
    tank(m, 6.95, 3.6, 0.5, 2.65, 3.2, name="small tank", hoops=1, sides=18)
    # Pipes from the well to the still, and to the tanks.
    pipe(m, [[well + 0.4, 1.3, z - 0.3], [well + 0.7, 1.3, z - 1.6], [well + 1.3, 1.1, z - 2.6], [-0.4, 1.1, z - 2.7], [0.3, 1.2, -0.7], [0.8, 1.3, -1.4]], 0.32, "gilt", 8)
    pipe(m, [[sx + 1.2, 2.3, sz + 1.2], [sx + 2.0, 2.1, sz + 2.4], [sx + 2.1, 1.3, sz + 3.6], [sx + 2.1, 1.2, 3.2], [4.7, 1.2, 3.6]], 0.32, "gilt", 8)
    # The flare that burns what is left over.
    fx, fz = 2.6, -6.0
    spun(m, [fx, 0.5, fz], [(0.6, 0), (0.5, 0.6), (0.26, 0.9), (0.24, 10.4), (0.5, 10.7), (0.5, 11.3)], ["rawcast", "rawcast", "steelwork", "blackwork", "blackwork"], 8, (3, 5), 6)
    with m.only(3):
        m.tube([fx, 0.5, fz], [fx, 10.9, fz], 0.28, "steelwork", 4, False, ends=False)
    m.lathe([fx, 11.6, fz], [(0.35, 0), (0.75, 0.6), (0.55, 1.4), (0.001, 2.45)], "flame", 8)
    with m.only(0, 2):
        for t in (0.5, 2.6, 4.7):
            m.tube([fx, 7.4, fz], [fx + np.sin(t) * 0.9, 0.5, fz + np.cos(t) * 0.9], 0.08, "steelwork", 4, False, ends=False)
    return m


def extractor():
    """The Extractor Bunker: an armoured fort over a vent. A great gear turns the drill in its glowing throat, a painted portal holds it, and a boiler gives the steam."""
    m = Forge(1024, 216)
    m.told, m.stood, m.foot = True, True, 0.5
    around(m, [(5.88, 0), (5.8, 0.5)], "rawcast", "granite", bevel=0.05)
    around(m, [(4.05, 0.5), (4.0, 1.2), (3.85, 1.3)], "steelwork")
    around(m, [(3.8, 1.2), (3.6, 3.3)], "brick")
    around(m, [(3.55, 3.1), (4.1, 3.5), (4.1, 4.2)], "rawcast", "rawcast", bevel=0.05)
    around(m, [(4.0, 4.2), (2.3, 5.2)], "blackwork")
    # The roof: plates of armour, every second one painted.
    slope = np.arctan2(1.05, 1.65)
    for k in range(8):
        t = k * TURN / 8
        m.place(4.0 * np.sin(t), 4.18, 4.0 * np.cos(t), t, slope - TURN / 4)
        with m.same("plate even" if k % 2 else "plate odd"):
            a, b, h = 1.52, 0.90, 1.9
            m.solid([[[-a, 0, 0.16], [a, 0, 0.16], [b, h, 0.16], [-b, h, 0.16]], [[a, 0, 0.16], [a, 0, -0.1], [b, h, -0.1], [b, h, 0.16]], [[-a, 0, -0.1], [-a, 0, 0.16], [-b, h, 0.16], [-b, h, -0.1]], [[-a, 0, -0.1], [a, 0, -0.1], [a, 0, 0.16], [-a, 0, 0.16]]],
                    "team" if k % 2 == 0 else "greyplate", 0.04)
        t = (k + 0.5) * TURN / 8
        m.place(4.15 * np.sin(t), 0, 4.15 * np.cos(t), t)
        with m.same("rib"):
            m.box([0, 2.3, 0], [0.95, 3.7, 1.1], "rawcast", taper=(0.85, 0.7), shift=(0, -0.12), bevel=0.06)
        t = k * TURN / 8
        m.place(3.7 * np.sin(t), 0, 3.7 * np.cos(t), t)
        if k in (1, 7, 2, 6):
            with m.only(0, 1), m.same("slit"):
                m.box([0, 2.5, 0.06], [1.5, 0.75, 0.24], "blackwork", bevel=0.04)
                m.face([[-0.55, 2.35, 0.19], [0.55, 2.35, 0.19], [0.55, 2.65, 0.19], [-0.55, 2.65, 0.19]], "warmglass")
    m.place()
    # The throat, and the drill that goes down in it.
    m.lathe([0, 0, 0], [(2.45, 5.0), (2.45, 5.75), (2.0, 5.75), (1.9, 5.3)], ["steelwork", "steelwork", "sootblack"], 18)
    fire(m, 0, 5.35, 0, 1.92, 16)
    m.part = 3
    with m.only(0, 2):
        m.lathe([0, 5.2, 0], [(0.5, 0), (0.5, 3.0)], "blackwork", 9)
    with m.only(3):
        m.lathe([0, 5.2, 0], [(0.95, 0), (0.6, 1.6)], "gun", 5)
    with m.only(0, 2):
        for y in (5.45, 6.0):
            m.lathe([0, y, 0], [(0.5, 0), (0.85, 0.12), (0.5, 0.3)], "blackwork", 10)
    gear(m, 0, 6.6, 0, 2.32, 2.85, 0.35, 14, 0.5, "gilt", 5)
    with m.only(0, 2):
        m.lathe([0, 6.45, 0], [(0.85, 0), (0.85, 0.9), (0.6, 1.1)], "steelwork", 12)
    m.part = 0
    # The portal over it, with the cylinder that presses the drill down.
    for s in (-1, 1):
        with m.same("leg of the portal"):
            for d_ in (-1, 1):
                m.beam([s * 3.75, 4.0, d_ * 1.05], [s * 3.65, 8.7, d_ * 0.35], 0.45, "steelwork")
            with m.only(0, 2):
                m.box([s * 3.72, 4.35, 0], [0.8, 0.55, 2.9], "rawcast", bevel=0.05)
    m.box([0, 8.85, 0], [8.5, 0.75, 1.25], "team", bottom=True, bevel=0.06)
    m.lathe([0, 0, 0], [(0.8, 8.0), (1.05, 8.3), (1.05, 10.0), (0.45, 10.6)], ["steelwork", "steelwork", "team"], 12, cap="gilt")
    with m.only(0, 2):
        m.lathe([0, 9.45, 0], [(1.05, 0), (1.16, 0.05), (1.16, 0.4), (1.05, 0.45)], "gilt", 12)
        m.lathe([0, 10.6, 0], [(0.16, 0), (0.2, 0.3), (0.18, 0.55)], ["blackwork", "lantern"], 6, cap="lantern")
    # The gate.
    m.box([0, 1.85, 4.0], [2.3, 2.7, 1.3], "rawcast", bevel=0.06)
    m.box([0, 3.25, 4.3], [2.7, 0.35, 2.1], "team", bottom=True, bevel=0.05)
    with m.only(0, 1):
        m.box([0, 1.55, 4.68], [1.5, 2.0, 0.12], "blackwork", bevel=0.03)
    # The boiler behind, and its chimney.
    m.box([-0.9, 1.0, -4.85], [4.0, 1.1, 1.9], "rawcast", bevel=0.06)
    m.tube([-3.0, 2.25, -4.85], [0.9, 2.25, -4.85], 0.95, "team", 14)
    with m.only(0, 2):
        for x in (-2.4, 0.2):
            m.tube([x - 0.18, 2.25, -4.85], [x + 0.18, 2.25, -4.85], 1.05, "blackwork", 14)
    chimney(m, 2.05, -4.75, 0.5, 9.4, 0.95, 12, 3)
    pipe(m, [[-1.1, 3.1, -4.8], [-1.1, 7.8, -4.4], [-1.0, 9.0, -3.7], [-0.7, 9.4, -2.0], [-0.4, 9.4, -0.8]], 0.26, "gilt", 8)
    # Two tanks in front, and the pipes that go into the ground.
    for s, high in ((1, 3.2), (-1, 2.4)):
        tank(m, s * 4.15, 3.55, 0.5, 1.22, high, "greyplate", 1, 12, name=f"tank {high}")
        pipe(m, [[s * 4.1, high + 1.1, 3.4], [s * 4.0, high + 1.7, 3.2], [s * 3.3, high + 1.75, 2.6], [s * 2.9, 4.3, 2.3]], 0.24, "gilt", 7)
        pipe(m, [[s * 3.4, 2.1, -1.6], [s * 4.5, 2.1, -2.1], [s * 5.0, 1.7, -2.3], [s * 5.0, 0.4, -2.3]], 0.5, "steelwork", 10)
    _dug(m)
    return m


def _dug(m):
    """The Extractor Bunker: rust below each plate, soot from its boiler, black ground."""
    g = 0.5
    for k in range(8):
        t = k * TURN / 8
        n = np.array([np.sin(t), 0, np.cos(t)])
        side = np.array([n[2], 0, -n[0]])
        m.stain("rust", n * 4.15 + [0, 4.15, 0], 1.0, 1.3), m.stain("water", n * 3.7 + side * 0.8 + [0, 3.3, 0], 2.2, 0.7), m.stain("water", n * 3.7 - side * 0.9 + [0, 3.3, 0], 2.0, 0.6), m.stain("rust", n * 3.4 + side * 0.4 + [0, 4.9, 0], 1.0, 0.5)
        m.stain("water", n * 4.5 + [0, 3.9, 0], 3.2, 0.5)
    for s in (-1, 1):
        m.stain("rust", [s * 3.7, 8.4, 0], 3.4, 0.7), m.stain("rust", [s * 4.6, 2.9, 3.9], 2.3, 0.7), m.stain("water", [s * 4.1, 3.0, 4.75], 2.3, 0.8), m.stain("oil", [s * 5.0, g, -2.3], 0.8)
    for x in (-3.0, 0.9): m.stain("rust", [x, 9.2, 0.65], 0.9, 0.8)
    m.stain("soot", [2.05, 9.0, -4.75], 3.0), m.stain("soot", [2.0, 5.2, -3.6], 1.6), m.stain("rust", [-1.0, 2.2, -5.85], 1.3, 0.9), m.stain("oil", [0, g, 5.2], 0.9), m.stain("soot", [0, 5.6, 0], 2.8)
    y_.barrel(m, 1.9, g, 5.05, "drum_green"), y_.barrel(m, 2.45, g, 5.1, "rusty"), y_.crate(m, -1.95, g, 5.0, (0.7, 0.5, 0.5), 0.1)
    y_.crate(m, 5.15, g, 0.6, (0.5, 0.45, 0.8), 0.0), y_.drum(m, -5.1, g, 0.5, 0.42, 0.4, 0.1)
    y_.ladder(m, (3.0, -2.35), (0.7, 0, -0.7), g, 4.3, 0.44), y_.poster(m, "number", [0, 2.95, 4.70], [0, 0, 1], 0.42, False)


def silo():
    """The missile silo of both unions: a deep shaft with a ring of light in a fort of concrete, and a round lid whose halves slide apart on rails."""
    m = Forge(1024, 217)
    around(m, [(8.0, 0), (7.9, 0.7)], "rawcast", "granite", bevel=0.06)
    top = 2.6
    around(m, [(6.05, 0.7), (5.85, 1.5), (5.1, top)], ["steelwork", "rawcast"], bevel=0.05)
    m.lathe([0, 0, 0], [(5.45, top), (3.35, top)], "caution", 24)
    # The shaft. The ground hides what is below 0, so it gets narrower to look deeper.
    spun(m, [0, 0, 0], [(3.35, top), (3.35, 2.1), (3.05, 2.1), (3.05, 1.8), (3.0, 1.55), (2.65, 1.5), (2.65, 0.85), (2.25, 0.85), (2.25, 0.1), (0.6, 0.1)],
            ["steelwork", "blackwork", "lantern", "blackwork", "blackwork", "blackwork", "black", "black", "black"], 22, (0, 1, 7, 9), 16)
    # The missile rises from here: until then its point waits in the same place.
    m.lathe([0, -12.3, 0], [(0.98, 12.4), (0.88, 12.8), (0.74, 13.4), (0.45, 14.0), (0.14, 14.33), (0.001, 14.4)], ["enamel", "enamel", "orange"], 14)
    with m.only(0, 2):
        for n in range(4):
            m.place(0, 0, 0, (n + 0.5) * TURN / 4)
            with m.same("clamp"):
                m.box([0, 1.15, 1.75], [0.45, 0.35, 1.5], "gilt", bottom=True, bevel=0.03)
    m.place()
    # Rails on each side that carry the open lid, on feet of concrete.
    for s in (-1, 1):
        for z in (-2.4, 2.4):
            with m.same("rail"):
                m.box([s * 6.5, top - 0.2, z], [3.1, 0.38, 0.7], "blackwork", "steel", bottom=True, bevel=0.04)
                m.box([s * 7.1, 1.5, z], [1.5, 1.7, 1.1], "rawcast", taper=(0.9, 0.9), bevel=0.06)
                with m.only(0, 2):
                    m.box([s * 7.95, top + 0.12, z], [0.3, 0.7, 0.9], "caution", bottom=True, bevel=0.04)
        m.box([s * 6.75, 1.0, 0], [2.3, 0.7, 3.4], "blackwork", bevel=0.05)
    # The lid: steel below, a painted ring, and a plate in its middle with the sign for radiation.
    m.part = 1
    y0 = top + 0.10
    for way in (-1, 1):
        curve = lambda r: [(way * max(0.03, np.sin(a) * r), way * np.cos(a) * r) for a in np.linspace(0, np.pi, 11)]
        with m.same("lid"):
            m.slab(curve(4.05), y0, y0 + 0.35, "blackwork", bevel=0.05, bottom=True)
            m.slab(curve(3.9), y0 + 0.35, y0 + 0.72, "team", bevel=0.07)
        m.slab(curve(2.75), y0 + 0.70, y0 + 0.93, "enamel", "trefoil", bevel=0.05)
        with m.only(0, 2), m.same("clasp"):
            for a in (0.5, 1.57, 2.64):
                m.place(way * np.sin(a) * 3.35, 0, way * np.cos(a) * 3.35, np.arctan2(way * np.sin(a), way * np.cos(a)))
                m.box([0, y0 + 0.78, 0], [0.75, 0.24, 1.0], "blackwork", bevel=0.04)
        m.place()
        with m.only(0, 2), m.same("rod"):
            m.box([way * 0.9, y0 + 0.35, way * 3.95], [1.0, 0.55, 0.6], "gilt", bottom=True, bevel=0.05)
            m.tube([way * 1.2, y0 + 0.35, way * 4.05], [way * 4.28, y0 + 0.35, way * 4.05], 0.17, "steel", 7)
    m.part = 0
    for way in (-1, 1):
        with m.only(0, 2), m.same("cylinder"):
            m.tube([way * 4.25, y0 + 0.35, way * 4.05], [way * 7.7, y0 + 0.35, way * 4.05], 0.36, "gilt", 10)
            m.box([way * 6.0, 1.7, way * 4.05], [2.6, 2.0, 0.8], "rawcast", taper=(0.9, 0.8), bevel=0.05)
        # Its pump.
        m.place(way * 4.75, 0.7, way * 5.3, TURN / 8 + (np.pi if way < 0 else 0))
        with m.same("pump"):
            m.box([0, 0.65, 0], [2.6, 1.3, 1.5], "greyplate", "team", bevel=0.06)
        m.place()
    # The openings for the fire of the engine, in front and behind.
    for angle in (0, np.pi):
        m.place(0, 0, 0, angle)
        with m.same("flue"):
            m.solid([[[-2.6, 0.7, 7.75], [2.6, 0.7, 7.75], [2.4, 1.3, 7.7], [-2.4, 1.3, 7.7]], [[2.6, 0.7, 7.75], [2.6, 0.7, 5.6], [2.4, 2.5, 5.2], [2.4, 1.3, 7.7]], [[-2.6, 0.7, 5.6], [-2.6, 0.7, 7.75], [-2.4, 1.3, 7.7], [-2.4, 2.5, 5.2]], [[-2.4, 1.3, 7.7], [2.4, 1.3, 7.7], [2.4, 2.5, 5.2], [-2.4, 2.5, 5.2]]], "rawcast", 0.06)
            q = [[-1.95, 1.50, 7.45], [1.95, 1.50, 7.45], [1.95, 2.50, 5.45], [-1.95, 2.50, 5.45]]
            m.face(q, "black")
            with m.only(0, 2):
                for t in (0.2, 0.5, 0.8):
                    p = d.on(q, 0.5, t)
                    m.box([0, p[1] + 0.02, p[2]], [4.0, 0.22, 0.28], "steelwork", bevel=0.03)
    # The bunker of the crew looks at the lid. All of it lies lower than the open lid, which slides over its edge.
    m.place(-4.77, 0.7, 4.77, -TURN / 8)
    m.box([0, 0.5, 0], [4.6, 1.0, 2.2], "rawcast", taper=(0.95, 0.94), bevel=0.08)
    m.box([0, 1.2, 0], [4.1, 0.5, 1.8], "warmglass")
    m.box([0, 1.66, 0], [4.7, 0.46, 2.35], "team", bottom=True, bevel=0.07)
    with m.only(0, 2):
        m.box([-1.0, 2.05, 0.45], [1.1, 0.4, 0.9], "greyplate", bevel=0.05)
        m.tube([1.5, 1.8, 0.6], [1.5, 5.7, 0.6], 0.09, "gun", 5)
        m.lathe([1.5, 5.5, 0.6], [(0.2, 0), (0.2, 0.3)], "lantern", 6, cap="lantern")
    # Fuel in a tank opposite.
    m.place()
    tank(m, 4.1, -5.6, 0.7, 1.15, 2.4, "greyplate", 1, 14, name="fuel")
    pipe(m, [[3.6, 1.5, -5.0], [3.3, 1.6, -4.5], [2.9, 1.8, -4.0]], 0.28, "gilt", 8)
    return m


MODELS = {"ironward-bastion": (bastion, "buildings"), "ironward-foundry": (foundry, "buildings"), "ironward-drydock": (drydock, "buildings"), "ironward-pillbox": (pillbox, "buildings"),
          "ironward-flak": (flak, "buildings"), "ironward-hall": (hall, "buildings"), "ironward-furnace": (furnace, "buildings"),
          "ironward-mast": (mast, "buildings"), "mast-apron": (mast_apron, "buildings"), "ironward-techworks": (techworks, "buildings"), "ironward-goldworks": (goldworks, "buildings"),
           "ironward-oilworks": (oilworks, "buildings"), "ironward-extractor": (extractor, "buildings"), "missile-silo": (silo, "buildings")}
