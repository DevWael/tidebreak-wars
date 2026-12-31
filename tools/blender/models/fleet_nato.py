"""Ships of NATO: white walls, vaults and glass, dark decks with clear lines, and the colour of the side on roofs and bows."""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import details as d  # noqa: E402
import naval as n  # noqa: E402
import paints  # noqa: E402
import wear  # noqa: E402
import model_parts as parts  # noqa: E402
from fleet_soviet import ship  # noqa: E402
from make_models import UP, noise, smooth, unit  # noqa: E402
from soviet_units import drum  # noqa: E402

TURN = 2 * np.pi


def eelskin(s):
    """The dark coat of a submarine: rubber tiles that swallow sound."""
    seam = np.maximum(n.lines(s.P[..., 2], 0.9, 0.035), n.lines(s.a, 0.7, 0.035))
    return np.array([0.150, 0.178, 0.190]) * (0.90 + 0.28 * noise(s.P, 1.7, 401) - 0.35 * seam)[..., None], 0.62, 0.05, 0, -0.012 * seam


def nestglow(s):
    """The room behind a round door: warm light, brightest in the middle."""
    far = np.hypot(s.a, s.b - s.high / 2) / max(0.01, min(s.wide, s.high) / 2)
    light = smooth(1.05, 0.15, far)
    return np.array([0.50, 0.25, 0.06]) + light[..., None] * np.array([0.50, 0.50, 0.26]), 0.5, 0.0, 0.20 + 0.32 * light, 0




def skylight(s):
    """A roof of glass over a bright room."""
    cloud = noise(s.P, 1.6, 402)[..., None]
    return np.array([0.30, 0.62, 0.70]) * (0.75 + 0.5 * cloud), 0.3, 0.1, 0.30, 0


paints.Paint.skylight = staticmethod(skylight)
paints.Paint.eelskin, paints.Paint.nestglow = staticmethod(eelskin), staticmethod(nestglow)
paints.SOFT |= {"nestglow", "skylight"}


def sign(size=512, letter=True):
    """The mark of a landing place: two rings and two wings."""
    from PIL import Image, ImageDraw
    image = Image.new("L", (size, size))
    pen, s = ImageDraw.Draw(image), size / 512
    pen.ellipse([14 * s, 14 * s, 498 * s, 498 * s], outline=255, width=int(24 * s))
    pen.ellipse([64 * s, 64 * s, 448 * s, 448 * s], outline=255, width=int(8 * s))
    if letter:    # wings that come home
        for y in (0, 96):
            pen.polygon([(a * s, (b + y) * s) for a, b in ((256, 130), (400, 250), (400, 310), (256, 200), (112, 310), (112, 250))], fill=255)
    return np.asarray(image, float) / 255


def bird(m, x, y, z, turned=0.0, name="bird"):
    """A drone at rest: a small dark arrow with a bright back."""
    m.place(x, y, z, turned)
    with m.only(0, 3), m.same(name):
        m.slab([(0.14, 0.98), (1.18, -0.42), (1.05, -0.72), (0.30, -0.50), (-0.30, -0.50), (-1.05, -0.72), (-1.18, -0.42), (-0.14, 0.98)], 0.20, 0.34, "gun", "team", inset=0.05, bottom=True)
        with m.only(0, 2):
            m.loft([[(w * a, 0.30 + h * b, t) for a, b in ((1, 0), (0.6, 0.8), (-0.6, 0.8), (-1, 0))] for t, w, h in ((-0.75, 0.10, 0.12), (-0.3, 0.24, 0.26), (0.4, 0.20, 0.24), (0.95, 0.06, 0.08))], "enamel", closed=False, ends=False)
        with m.only(0, 1):
            m.box([0, 0.40, 0.62], [0.16, 0.08, 0.16], "coollamp")
    m.place()


def dovecote():
    """A dovecote at sea: a long white vault with twelve lit nests, a bird in each, a ridge that opens, and a broad deck behind it where they come home."""
    m = ship(1024, 295)
    hull = n.Hull(m, [(-13.0, 3.95, 3.10, 3.30, 2.3, 0.40), (-10.5, 4.25, 3.10, 3.70, 2.7, 0.10), (-6.0, 4.28, 3.10, 3.75, 2.8, 0.0), (0.0, 4.28, 3.12, 3.72, 2.7, 0.0), (4.0, 4.12, 3.22, 3.35, 2.1, 0.0), (7.2, 3.45, 3.42, 2.40, 1.3, 0.05),
                      (9.8, 2.40, 3.72, 1.35, 0.6, 0.20), (11.8, 1.22, 4.00, 0.50, 0.2, 0.50), (12.9, 0.45, 4.18, 0.14, 0.08, 0.9), (13.4, 0.05, 4.26, 0.03, 0.02, 1.3)], deck="slate", split=0.66, bulwark=(8.2, 0.60), lip="enamel", rake=0.55)
    hull.ports((-11.6, -9.9, -8.2, -6.5, -4.8, -3.1, -1.4, 0.3, 2.0, 3.7, 8.6, 9.8), 0.36, 0.17, "coollamp")
    hull.anchor(10.3, 0.58, 0.85)
    hull.name("D7", 7.0, 0.42, 0.95)
    hull.rail(7.6, 6.4, 5.2, 4.4)
    n.bollards(m, hull, (7.9, 5.0))
    n.field(m, hull, 8.2, 12.2, "team", 0.24)
    n.capstan(m, 0, 3.98, 11.1, 0.9, "steel")
    d.hatch(m, 0.9, hull.deck(8.9) + 0.09, 8.7, 0.34, scopes=0)
    # The deck where they land: a bird in two rings, lamps along the edge, nets outside.
    m.write(sign(), [0, 3.16, -10.45], UP, [0, 0, 1], 5.0, (0.93, 0.94, 0.95), 1.0)
    m.marks[-1]["whole"] = True
    for _ in m.both("landing"):
        with m.only(0, 2):
            m.box([3.72, 3.17, -10.4], [0.16, 0.05, 4.9], "plain")
        for z in (-12.6, -11.5, -10.4, -9.3, -8.2):
            with m.only(0, 3):
                m.box([3.98, 3.20, z], [0.20, 0.14, 0.34], "coollamp")
        with m.only(0, 2):
            m.solid([[(4.05, 3.02, -8.0), (4.95, 3.30, -8.15), (4.72, 3.30, -12.75), (3.86, 3.02, -12.9)][::-1], [(4.05, 3.06, -8.0), (4.95, 3.34, -8.15), (4.72, 3.34, -12.75), (3.86, 3.06, -12.9)]], "shadow")
            for z0, z1 in ((-8.2, -10.3), (-10.5, -12.7)):
                pass
    bird(m, 2.55, 3.13, -8.75, 0.5)
    bird(m, -2.45, 3.13, -11.75, -2.4)
    with m.only(0, 2):
        m.box([0, 2.55, -13.06], [4.6, 0.85, 0.14], "team", bottom=True, bevel=0.04)
    m.write("DOVECOTE", [0, 2.55, -13.14], [0, 0, -1], [0, 1, 0], 0.50, (0.95, 0.95, 0.95), 1.0)

    # The cote. A cross-section of its vault, for x > 0, from the foot to the ridge.
    z0, z1 = -7.45, 3.35
    arc = [(3.42, 3.12), (3.46, 4.15), (3.20, 5.40), (2.62, 6.55), (1.80, 7.45), (0.95, 7.95)]
    shell = lambda grow: [(x + grow * (0.4 + 0.6 * x / 3.4), y + grow * max(0, (y - 4.0) / 4.0)) for x, y in arc]
    for _ in m.both("vault"):
        m.sheet([[[x, y, z] for z in (z1, z0)] for x, y in arc], "enamel", crease=60)
        # A band in the colour of the side below the ridge.
        up = shell(0.05)
        m.sheet([[[x, y, z] for z in (z1 - 0.3, z0 + 0.3)] for x, y in (up[3], up[4], up[5])], "team", crease=60)
        # Ribs, thick and white.
        for z in np.linspace(z0 + 0.12, z1 - 0.12, 7):
            outer, inner = shell(0.26), shell(-0.05)
            with m.only(0, 3), m.same("vault rib"):
                m.place(0, 0, z)
                for a, b in ((0.15, -0.15),):
                    m.sheet([[[x, y, k] for k in (a, b)] for x, y in outer], "enamel", crease=60)
                    with m.only(0, 2):
                        m.sheet([[[x, y, a] for x, y in inner], [[x, y, a] for x, y in outer]], "enamel", crease=60)
                        m.sheet([[[x, y, b] for x, y in outer], [[x, y, b] for x, y in inner]], "enamel", crease=60)
                m.place()
        # Twelve nests, two rows on each side make six and six: a round door, a lip, a light inside, a perch, and a bird that looks out.
        for row, (a, b, t) in enumerate(((1, 2, 0.42), (2, 3, 0.62))):
            (xa, ya), (xb, yb) = arc[a], arc[b]
            along = unit([xb - xa, yb - ya, 0])
            out = np.array([along[1], -along[0], 0])
            middle = np.array([xa + (xb - xa) * t, ya + (yb - ya) * t, 0])
            for z in np.linspace(z0 + 0.12, z1 - 0.12, 7)[:-1] + (z1 - z0 - 0.24) / 12:
                at = middle + [0, 0, z]
                ring = lambda r, o, count=12: [at + out * o + r * (along * np.sin(k) + np.array([0, 0, 1.0]) * np.cos(k)) for k in np.arange(count) * TURN / count]
                with m.same(f"nest {row}"):
                    m.face(ring(0.50, 0.03)[::-1] if np.dot(np.cross(ring(1, 0)[1] - ring(1, 0)[0], ring(1, 0)[2] - ring(1, 0)[1]), out) < 0 else ring(0.50, 0.03), "nestglow", coarse=list(range(0, 12, 2)))
                    with m.only(0, 2):
                        rows = [ring(0.70, 0.0), ring(0.67, 0.20), ring(0.52, 0.20), ring(0.50, 0.03)]
                        m.sheet(rows if np.dot(np.cross(rows[0][1] - rows[0][0], rows[1][0] - rows[0][0]), at + 0 * out - middle + out * 0) >= 0 and False else [r[::-1] for r in rows], "enamel", True, 40, coarse=(range(4), range(0, 13, 2)))
                    with m.only(0, 1):
                        m.box(at + out * 0.42 - along * 0.66, [0.50, 0.07, 0.80], "gun", bottom=True)
                        # The bird: a beak and two wings folded.
                        tip = at + out * 0.46 - along * 0.18
                        m.loft([[at + out * o - along * 0.20 + np.array([0, 0, 1.0]) * w * np.cos(k) + along * h * np.sin(k) for k in np.arange(6) * TURN / 6] for o, w, h in ((0.05, 0.30, 0.16), (0.30, 0.20, 0.14), (0.52, 0.03, 0.03))][::-1], "gun", ends=False)
    for z, way in ((z1, 1), (z0, -1)):
        ring = [(x, y, z) for x, y in arc] + [(-x, y, z) for x, y in arc[::-1]]
        m.face(ring if way > 0 else ring[::-1], "enamel")
    # The ridge: a long lantern of glass whose lid stands open where the birds fly out.
    m.slab([(0.95, 3.1), (0.95, -7.2), (-0.95, -7.2), (-0.95, 3.1)], 7.85, 8.18, "enamel", "gun", bevel=0.04)
    m.slab([(0.66, 2.8), (0.66, -6.9), (-0.66, -6.9), (-0.66, 2.8)], 8.18, 8.62, "skylight", "skylight", inset=0.0, high=[(0.52, 2.6), (0.52, -6.7), (-0.52, -6.7), (-0.52, 2.6)])
    with m.only(0, 2):
        for z in np.linspace(-6.4, 2.3, 8):
            m.box([0, 8.42, z], [1.44, 0.52, 0.16], "enamel", taper=(0.86, 1))
        for _ in m.both("lid"):
            m.solid([[(0.70, 8.30, -4.4), (0.70, 8.30, 0.4), (1.62, 8.92, 0.4), (1.62, 8.92, -4.4)], [(0.74, 8.24, 0.4), (0.74, 8.24, -4.4), (1.66, 8.86, -4.4), (1.66, 8.86, 0.4)], [(1.62, 8.92, -4.4), (1.62, 8.92, 0.4), (1.66, 8.86, 0.4), (1.66, 8.86, -4.4)]], "team")
    # The great gate behind, half open, with light inside.
    m.face([(1.75, 3.2, z0 - 0.02), (-1.75, 3.2, z0 - 0.02), (-1.75, 5.3, z0 - 0.02), (-1.0, 6.1, z0 - 0.02), (1.0, 6.1, z0 - 0.02), (1.75, 5.3, z0 - 0.02)], "nestglow")
    with m.only(0, 2):
        for _ in m.both("gate"):
            m.box([1.72, 4.45, z0 - 0.12], [1.10, 2.5, 0.16], "team", bottom=True, bevel=0.03)
        m.box([0, 6.22, z0 - 0.14], [2.9, 0.22, 0.24], "warnline", bottom=True, bevel=0.03)
        m.hose([(2.0, 3.2, z0 - 0.08), (2.0, 5.4, z0 - 0.08), (1.1, 6.32, z0 - 0.08), (-1.1, 6.32, z0 - 0.08), (-2.0, 5.4, z0 - 0.08), (-2.0, 3.2, z0 - 0.08)], 0.12, "enamel", 6)

    # The bridge in front: glass from side to side.
    low = n.plan(2.90, 7.5, 3.3, 1.5, 0.52)
    walls = n.house(m, low, 3.2, 4.95, [(x * 0.95, z - 0.1) for x, z in low], "enamel", "slate", lip="enamel")
    n.lights(m, walls, (1, 3), 4, 0.58, 0.18, "coollamp", (0.1, 0.72))
    n.lights(m, walls, (0, 4), 2, 0.58, 0.18, "coollamp", (0.3, 0.7))
    n.door(m, walls[1], (0.80, 0.94), (0.05, 0.86))
    a, b = n.plan(2.35, 6.4, 3.3, 1.3, 0.5), n.plan(2.66, 6.95, 3.3, 1.5, 0.5)
    m.slab(a, 5.05, 6.15, "enamel", high=b, bevel=0.04)
    walls = [n.quad(a, b, k, 5.05, 6.15) for k in range(6)]
    n.glazing(m, walls, (5, 0, 4, 1, 3), (0.03, 0.97), (0.26, 0.90), 0.7)
    m.slab(n.plan(2.84, 7.2, 3.2, 1.55, 0.5), 6.15, 6.42, "team", inset=0.03, bottom=True, bevel=0.06)
    n.navlamps(m, 2.86, 5.75, 4.0, 0.24)
    n.dome(m, 1.75, 6.40, 4.55, 0.50, 0.30)
    n.dome(m, -1.75, 6.40, 4.55, 0.50, 0.30)
    n.mast(m, 0, 6.4, 4.3, 2.5, 0.8, -0.2, (0.55, 0.85), 1.5, "enamel")
    n.searchlight(m, 1.55, 5.05, 7.0, 0.3, 0.22, "enamel")
    n.searchlight(m, -1.55, 5.05, 7.0, -0.3, 0.22, "enamel")
    for x, z in ((3.6, 5.6), (-3.6, 5.6)):
        n.raft(m, x * 0.98, hull.deck(z) + 0.03, z - 0.6, 0.15 * np.sign(x))
    m.part = 3
    with m.only(0, 3):
        m.box([0, 8.0, 5.35], [2.0, 0.42, 0.14], "enamel", bottom=True, bevel=0.03)
        m.box([0, 8.0, 5.44], [1.8, 0.28, 0.05], "gun", bottom=True)
        m.tube([0, 6.4, 5.35], [0, 7.9, 5.35], 0.09, "gun", 6)
    m.part = 0
    return m


def body(form, square=1.0, count=16):
    """Rings of a hull that is round: z, half width, top, bottom."""
    rows = []
    for z, wide, top, low in form:
        t = np.arange(count) * TURN / count
        c, s = np.cos(t), np.sin(t)
        rows.append(np.stack([wide * np.sign(c) * np.abs(c) ** square, (top + low) / 2 + (top - low) / 2 * np.sign(s) * np.abs(s) ** square, np.full(count, z)], 1))
    return np.array(rows)


def moray():
    """The hunter: an eel of dark rubber. A line of light runs along its flanks, gills open where the torpedoes wait, and a crest in the colour of the side runs down its back."""
    m = ship(1024, 32)
    m.worn = wear.ship(rust=0.45, salt=0.8, tone=0.18)
    axis = 2.17
    form = [(-11.0, 0.62, 2.72, 1.62), (-9.6, 1.02, 3.10, 1.18), (-7.6, 1.55, 3.42, 0.62), (-5.0, 1.98, 3.66, 0.18), (-1.5, 2.16, 3.76, 0.0), (2.5, 2.18, 3.80, 0.0), (5.6, 2.02, 3.74, 0.10), (8.0, 1.64, 3.50, 0.42), (9.8, 1.14, 3.12, 0.92), (10.9, 0.62, 2.72, 1.42), (11.35, 0.22, 2.36, 1.86)]
    rings = body(form, 0.92)
    far = (range(len(form)), range(0, 17, 2))
    m.sheet(rings, "eelskin", True, 60, coarse=far)
    m.face(rings[-1], "eelskin")
    z_, w_, t_, b_ = np.array(form).T
    at = lambda z, k: float(np.interp(z, z_, (w_, t_, b_)[k]))
    skin = lambda z, angle, out=0.0: [(at(z, 0) + out) * np.sign(np.cos(angle)) * abs(np.cos(angle)) ** 0.92, (at(z, 1) + at(z, 2)) / 2 + ((at(z, 1) - at(z, 2)) / 2 + out) * np.sign(np.sin(angle)) * abs(np.sin(angle)) ** 0.92, z]
    # Broad fields on the back.
    for z0, z1, a in ((5.4, 8.8, 0.62), (-7.8, -1.9, 0.66)):
        zs = np.linspace(z1, z0, 6)
        with m.only(0, 3):
            m.sheet([[skin(z, np.pi / 2 + a * s * np.clip(min(z - z0 + 0.35, z1 - z + 0.35) / 0.8, 0.45, 1), 0.085) for z in zs[::-1]] for s in (1, 0.5, 0, -0.5, -1)], "team", crease=60, coarse=(range(0, 5, 2), range(0, 6)))
    for _ in m.both("flank"):
        # The line of light, and long ears above it.
        zs = [9.6, 8.2, 6.4, 4.2, 1.8, -0.8, -3.4, -5.8, -7.8, -9.2]
        for a, b in zip(zs[:-1], zs[1:]):
            with m.only(0, 3):
                m.sheet([[skin(z, k, o) for z in np.linspace(a - 0.16, b + 0.16, 3)] for k, o in ((0.02, 0.03), (0.075, 0.075), (0.13, 0.03))], "coilglow", crease=60, coarse=(range(0, 3, 2), range(0, 3, 2)))
        with m.only(0, 2):
            m.sheet([[skin(z, k, o) for z in (4.8, 4.6, 2.0, -1.0, -4.2, -4.5)] for k, o in ((0.24, 0.0), (0.30, 0.12), (0.62, 0.12), (0.68, 0.0))], "gun", crease=30, coarse=(range(4), range(0, 6)))
        for z in np.arange(-4.0, 4.6, 0.8):
            m.gap([skin(z, 0.31, 0.125), skin(z, 0.61, 0.125)], [0.9, 0.45, 0], 0.04)
        # Gills: three slanted shutters over the mouths of the torpedoes.
        for k, z in enumerate((8.75, 8.05, 7.35)):
            with m.only(0, 2):
                p = lambda dz, a, o: skin(z + dz - 0.5 * a, a, o)
                m.sheet([[p(0.20, a, 0.01) for a in (0.75, 0.45, 0.2)], [p(0.05, a, 0.13) for a in (0.75, 0.45, 0.2)], [p(-0.16, a, 0.01) for a in (0.75, 0.45, 0.2)]], "steel", crease=30, coarse=(range(3), range(3)))
        # The eye.
        with m.only(0, 2):
            eye, way = np.array(skin(9.9, 0.55, 0.0)), unit([0.72, 0.42, 0.5])
            m.tube(eye - way * 0.2, eye + way * 0.06, 0.25, "gun", 10)
            m.disc(eye + way * 0.065, way, 0.18, "coilglow", 10)
        # Planes on the sail.
        m.solid([[(0.5, 5.36, 3.55), (2.5, 5.32, 2.85), (2.5, 5.32, 1.95), (0.5, 5.36, 1.75)], [(0.5, 5.18, 1.75), (2.5, 5.24, 1.95), (2.5, 5.24, 2.85), (0.5, 5.18, 3.55)], [(0.5, 5.18, 3.55), (2.5, 5.24, 2.85), (2.5, 5.32, 2.85), (0.5, 5.36, 3.55)], [(2.5, 5.24, 2.85), (2.5, 5.24, 1.95), (2.5, 5.32, 1.95), (2.5, 5.32, 2.85)],
                 [(2.5, 5.24, 1.95), (0.5, 5.18, 1.75), (0.5, 5.36, 1.75), (2.5, 5.32, 1.95)]], "team", 0.02)
        # The fins behind stand like an X.
        for a in (np.pi / 4, -np.pi / 4):
            o, f = np.array([np.cos(a), np.sin(a), 0]), np.array([-np.sin(a), np.cos(a), 0])
            q = lambda r, z, s, t: np.array([0, axis, z]) + o * r + f * s * t
            c = {(r, z, s): q((0.7, 2.62)[r], ((-7.7, -9.8), (-8.7, -9.9))[r][z], s, (0.14, 0.05)[r]) for r in (0, 1) for z in (0, 1) for s in (-1, 1)}
            m.solid([[c[0, 0, 1], c[1, 0, 1], c[1, 1, 1], c[0, 1, 1]], [c[0, 1, -1], c[1, 1, -1], c[1, 0, -1], c[0, 0, -1]], [c[0, 0, -1], c[1, 0, -1], c[1, 0, 1], c[0, 0, 1]], [c[1, 0, -1], c[1, 1, -1], c[1, 1, 1], c[1, 0, 1]], [c[1, 1, -1], c[0, 1, -1], c[0, 1, 1], c[1, 1, 1]]], "team" if a > 0 else "eelskin", 0.02)
    # The sail, soft at its foot.
    foil = lambda y, front, back, wide: [[wide * x, y, front + (back - front) * t] for t, x in ((0, 0.0), (0.05, 0.55), (0.18, 0.95), (0.38, 1.0), (0.62, 0.78), (0.85, 0.34), (1.0, 0.03), (0.85, -0.34), (0.62, -0.78), (0.38, -1.0), (0.18, -0.95), (0.05, -0.55))]
    sail = [foil(3.55, 6.3, -2.6, 1.10), foil(3.95, 5.55, -1.6, 0.86), foil(4.5, 5.05, -1.1, 0.74), foil(5.6, 4.80, -0.85, 0.66), foil(6.25, 4.62, -0.72, 0.60), foil(6.42, 4.35, -0.55, 0.44)]
    m.sheet(sail[:3], "eelskin", True, 60, coarse=(range(3), range(0, 13, 2)))
    m.sheet(sail[2:5], "team", True, 60, coarse=(range(3), range(0, 13, 2)))
    m.sheet(sail[4:], "gun", True, 60, coarse=(range(2), range(0, 13, 2)))
    m.face(sail[-1], "gun", coarse=list(range(0, 12, 2)))
    n.navlamps(m, 0.66, 5.75, 3.9, 0.15)
    with m.only(0, 2):
        # Windows at the front of the sail, and what looks over the water.
        m.sheet([[np.array(p) + [0, 0, 0.03] for p in (foil(y, f, b, w)[1], foil(y, f, b, w)[0], foil(y, f, b, w)[11])] for y, f, b, w in ((5.75, 4.78, -0.8, 0.70), (6.10, 4.70, -0.76, 0.68))], "litpane", crease=60, coarse=(range(2), range(3)))
        m.tube([0, 6.3, 2.55], [0, 7.5, 2.55], 0.10, "steel", 8)
        m.box([0, 7.62, 2.57], [0.26, 0.32, 0.36], "gun", bottom=True, bevel=0.03)
        m.tube([0, 6.3, 1.75], [0, 7.15, 1.75], 0.13, "enamel", 8)
        m.lathe([0, 7.1, 1.75], [(0.22, 0), (0.22, 0.18), (0.12, 0.32), (0, 0.36)], "enamel", 8)
        m.tube([0, 6.3, 1.05], [0, 7.75, 1.05], 0.05, "gun", 6)
    for z in (6.4, -3.2, -6.2):
        d.hatch(m, 0, at(z, 1) + 0.02, z, 0.30, scopes=0, material="gun")
    # The ring around the screw.
    n.lathe_z(m, 0, axis, 0, [(-11.35, 0.92), (-10.4, 1.14), (-9.75, 1.17), (-9.55, 1.06)][::1], "steel", 16)
    n.lathe_z(m, 0, axis, 0, [(-9.55, 1.06), (-10.3, 0.98), (-11.35, 0.85), (-11.35, 0.92)], "dark", 16, 2)
    with m.only(0, 3):
        m.disc([0, axis, -10.35], [0, 0, -1], 0.99, "coilglow", 12)
    m.part = 3
    with m.only(0, 2):
        n.lathe_z(m, 0, axis, 0, [(-11.75, 0.0), (-11.4, 0.22), (-10.6, 0.32)], "steel", 8, 2)
        for k in range(7):
            a = k * TURN / 7
            p = lambda r, t, z: [r * np.sin(t), axis + r * np.cos(t), z]
            q = [p(0.28, a, -10.72), p(0.28, a + 0.40, -11.05), p(0.80, a + 0.72, -11.1), p(0.80, a + 0.20, -10.76)]
            m.face(q, "polished")
            m.face(q[::-1], "polished")
    m.part = 0
    return m


def beam(m, a, b, wide, high, material, bevel=0.0, up=UP):
    a, b = np.asarray(a, float), np.asarray(b, float)
    along = unit(b - a)
    side = unit(np.cross(up, along)) * wide / 2
    top = np.cross(along, unit(side)) * high / 2
    c = lambda e, i, j: e + side * i + top * j
    k = [(1, -1), (1, 1), (-1, 1), (-1, -1)]
    m.solid([[c(a, *k[q]), c(b, *k[q]), c(b, *k[(q + 1) % 4]), c(a, *k[(q + 1) % 4])] for q in range(4)] + [[c(b, *p) for p in k[::-1]][::-1], [c(a, *p) for p in k][::-1]], material, bevel)


def drawbridge():
    """A castle gate that swims: two sharp bows, a tower on each with lit windows, and between them the drawbridge, up, on its chains. Tanks stand on the open deck behind it."""
    m = ship(1024, 611)
    hull = n.Hull(m, [(-10.0, 3.00, 2.25, 2.70, 1.8, 0.40), (-8.4, 3.35, 2.25, 3.00, 2.1, 0.10), (-5.0, 3.55, 2.25, 3.18, 2.3, 0.0), (0.0, 3.62, 2.25, 3.22, 2.3, 0.0), (5.0, 3.45, 2.30, 2.95, 2.0, 0.05), (8.4, 3.05, 2.35, 2.45, 1.6, 0.30)], deck="slate", split=0.5, rake=0, lip="enamel", plates=2.2)
    m.face([(2.45, 1.16, 8.4), (3.05, 2.35, 8.4), (-3.05, 2.35, 8.4), (-2.45, 1.16, 8.4)], "gun")
    # The two bows.
    prow = [(3.2, 3.62, 3.10, 3.30, 2.60), (5.0, 3.58, 2.20, 3.30, 3.20), (6.8, 3.50, 1.95, 3.24, 3.42), (8.4, 3.30, 2.00, 3.02, 3.62), (9.5, 2.98, 2.22, 2.80, 3.80), (10.25, 2.60, 2.52, 2.55, 3.95)]
    for _ in m.both("prow"):
        m.sheet([[(o - 0.10, h - 0.75, z - 0.12) for z, o, i, k, h in prow[::-1]], [(o + 0.02, h, z) for z, o, i, k, h in prow[::-1]]], "team", crease=60)
        m.sheet([[(k, 0.40 + 0.16 * q, z - 0.55 * (q > 2)) for q, (z, o, i, k, h) in list(enumerate(prow))[::-1]], [(o - 0.10, h - 0.75, z - 0.12) for z, o, i, k, h in prow[::-1]]], "enamel", crease=60)
        m.sheet([[(i, h, z) for z, o, i, k, h in prow[::-1]], [(k, 0.40 + 0.16 * q, z - 0.55 * (q > 2)) for q, (z, o, i, k, h) in list(enumerate(prow))[::-1]]], "enamel", crease=60)
        m.sheet([[(o + 0.02, h, z) for z, o, i, k, h in prow], [(i, h, z) for z, o, i, k, h in prow]][::-1], "slate", crease=60)
        with m.only(0, 2):
            m.hose([(o + 0.03, h + 0.02, z) for z, o, i, k, h in prow], 0.09, "enamel", 5)
        # The walls of the open deck lean outwards a little, with ribs, fenders and lamps.
        wall = [(-5.6, 3.02, 3.50), (0.0, 3.16, 3.68), (4.4, 3.06, 3.60)]
        m.sheet([[(o - 0.10, 2.20, z) for z, i, o in wall[::-1]], [(o + 0.06, 3.38, z) for z, i, o in wall[::-1]]], "enamel", crease=60)
        m.sheet([[(o + 0.06, 3.38, z) for z, i, o in wall[::-1]], [(i + 0.06, 3.38, z) for z, i, o in wall[::-1]]], "team", crease=60)
        m.sheet([[(i + 0.06, 3.38, z) for z, i, o in wall[::-1]], [(i, 2.20, z) for z, i, o in wall[::-1]]], "pale", crease=60)
        for z in np.arange(-4.9, 4.4, 1.55):
            x = float(np.interp(z, [w[0] for w in wall], [w[1] for w in wall]))
            y = float(np.interp(z, [w[0] for w in wall], [w[2] for w in wall]))
            with m.only(0, 2):
                m.box([x + 0.02, 2.80, z], [0.20, 1.16, 0.22], "enamel", bevel=0.02)
                m.tube([y + 0.02, 2.25, z + 0.75], [y + 0.12, 3.20, z + 0.75], 0.17, "rubber", 8)
            with m.only(0, 3):
                m.box([x + 0.28, 3.42, z], [0.16, 0.10, 0.34], "coollamp")
        # The tower: square, battered, a lit slit, a broad cap with merlons and the wheel for the chain.
        m.box([2.66, 4.75, 7.05], [1.10, 4.40, 1.60], "enamel", taper=(0.84, 0.80), bevel=0.06)
        for y in (3.9, 5.2):
            m.gap([[3.24, y, 7.7], [3.24, y, 6.4]], [1, 0, 0], 0.05)
        with m.only(0, 3):
            m.box([3.16, 5.55, 7.05], [0.10, 1.50, 0.26], "warmlamp", bottom=True)
            m.box([2.66, 5.55, 7.78], [0.26, 1.50, 0.10], "warmlamp", bottom=True)
        m.box([2.66, 7.05, 7.05], [1.28, 0.40, 1.70], "team", bevel=0.05, bottom=True)
        with m.only(0, 2):
            for dx, dz in ((0.46, 0.66), (0.46, 0.0), (0.46, -0.66), (-0.46, 0.66), (-0.46, -0.66)):
                m.box([2.66 + dx, 7.40, 7.05 + dz], [0.32, 0.34, 0.36], "enamel", bevel=0.03)
            m.tube([2.36, 7.30, 7.05], [2.62, 7.30, 7.05], 0.46, "gun", 12)
            m.tube([2.33, 7.30, 7.05], [2.36, 7.30, 7.05], 0.30, "polished", 10)
        # Chains to the end of the bridge.
        with m.only(0, 2):
            m.hose([(2.30, 7.66, 7.15), (2.06, 6.9, 7.55), (1.92, 5.35, 8.12)], 0.075, "steel", 4)
            m.hose([(2.30, 6.92, 6.85), (1.85, 7.15, 6.62)], 0.075, "steel", 4)
        with m.baked():
            for t in np.linspace(0, 1, 13):
                a, b = np.array([2.30, 7.66, 7.15]), np.array([1.92, 5.35, 8.12])
                m.box(a + (b - a) * t + [0, -0.25 * np.sin(t * 3.1), 0.12 * np.sin(t * 3.1)], [0.10, 0.20, 0.20], "steel")
    # The drawbridge: a great leaf with beams outside and planks inside, bent in its middle.
    joints = [np.array([0, 2.35, 8.72]), np.array([0, 5.05, 8.12]), np.array([0, 7.35, 6.70])]
    for number, (a, b, wide) in enumerate(((joints[0], joints[1], 3.95), (joints[1], joints[2], 3.65))):
        way = unit(b - a)
        out = np.cross([1.0, 0, 0], way) * -1
        out = out if out[2] > 0 else -out
        a, b = a + way * 0.10, b - way * 0.06
        p = lambda e, x, o: e + np.array([x * wide / 2, 0, 0]) + out * o
        m.solid([[p(a, -1, 0.14), p(a, 1, 0.14), p(b, 1, 0.14), p(b, -1, 0.14)], [p(a, 1, -0.14), p(a, -1, -0.14), p(b, -1, -0.14), p(b, 1, -0.14)], [p(a, 1, 0.14), p(a, 1, -0.14), p(b, 1, -0.14), p(b, 1, 0.14)], [p(a, -1, -0.14), p(a, -1, 0.14), p(b, -1, 0.14), p(b, -1, -0.14)],
                 [p(b, -1, 0.14), p(b, 1, 0.14), p(b, 1, -0.14), p(b, -1, -0.14)], [p(a, 1, 0.14), p(a, -1, 0.14), p(a, -1, -0.14), p(a, 1, -0.14)]], ["team", "teak", "team", "team", "team", "team"], 0.03)
        with m.only(0, 2):
            for x in (-0.86, 0.0, 0.86):
                beam(m, p(a, x, 0.24), p(b, x, 0.24), 0.26, 0.30, "enamel", 0.02)
            for t in (0.06, 0.5, 0.94):
                e = a + (b - a) * t
                beam(m, p(e, -0.96, 0.20), p(e, 0.96, 0.20), 0.22, 0.20, "enamel", 0.02, up=out)
    with m.only(0, 2):
        for y, z, w in ((5.06, 8.14, 2.05), (2.32, 8.70, 2.1)):
            m.tube([-w, y, z], [w, y, z], 0.21, "gun", 8)
    # The deck: lanes for vehicles, rings to tie them, a line of warning at the ramp.
    with m.only(0, 2):
        for x in (-2.72, 0.0, 2.72):
            m.box([x, 2.33, 0.6], [0.16, 0.03, 12.0], "yellow")
        for z in (-3.4, 0.4, 4.2):
            m.box([0, 2.325, z], [5.3, 0.03, 0.12], "plain")
        m.box([0, 2.36, 7.2], [3.8, 0.05, 1.2], "warnline")
    with m.only(0, 1):
        for x in (-1.36, 1.36):
            for z in np.arange(-4.4, 6.6, 1.25):
                with m.same("lashing"):
                    m.lathe([x, 2.31, z], [(0.15, 0), (0.13, 0.05), (0.07, 0.05), (0.06, 0.02)], "gun", 8, cap="black")
    # The stern: engines below, the bridge to starboard as a tower of glass, a boat on the other side.
    m.slab([(3.46, -5.5), (3.32, -8.4), (2.92, -9.9), (-2.92, -9.9), (-3.32, -8.4), (-3.46, -5.5)], 2.20, 3.40, "enamel", "slate", bevel=0.06)
    with m.only(0, 2):
        m.box([0, 3.42, -7.7], [6.4, 0.06, 4.1], "slate")
    n.field(m, type("Deck", (), {"wide": staticmethod(lambda z: 2.9), "deck": staticmethod(lambda z: 3.42)})(), -9.75, -8.95, "team", 0.1, columns=2)
    shift = lambda outline: [(x + 1.55, z) for x, z in outline]
    a = shift(n.plan(1.50, -5.7, -9.0, 0.9))
    walls = n.house(m, a, 3.40, 4.80, shift(n.plan(1.42, -5.85, -8.9, 0.9)), "enamel", "slate", lip="enamel")
    n.lights(m, walls, (1, 3), 3, 0.58, 0.16, "coollamp")
    n.door(m, walls[2], (0.35, 0.65), (0.04, 0.9))
    b, c = shift(n.plan(1.30, -6.0, -8.7, 0.8)), shift(n.plan(1.50, -5.65, -8.85, 0.95))
    m.slab(b, 4.90, 5.80, "enamel", high=c, bevel=0.04)
    n.glazing(m, [n.quad(b, c, k, 4.90, 5.80) for k in range(6)], (5, 0, 4, 1, 3, 2), (0.04, 0.96), (0.24, 0.90), 0.6)
    m.slab(shift(n.plan(1.64, -5.45, -9.0, 1.0)), 5.80, 6.04, "team", inset=0.0, bottom=True, bevel=0.05)
    n.mast(m, 1.55, 6.04, -7.9, 1.75, 0.6, -0.3, (0.6,), 1.0, "enamel", 3)
    n.lifeboat(m, -2.35, 3.52, -7.0, 2.6, 0.5, "orange", "canvas", "gun", -1)
    with m.only(0, 2):
        for z in (-6.5, -8.0):
            with m.same("outlet"):
                m.box([-0.75, 3.72, z], [1.05, 0.62, 1.10], "enamel", bevel=0.05, taper=(0.86, 0.80), shift=(0, -0.10))
        for x in (-1.5, 1.5):
            m.tube([x, 1.35, -9.9], [x, 1.35, -10.30], 0.50, "gun", 12)
            m.disc([x, 1.35, -10.31], [0, 0, -1], 0.38, "black", 12)
    for z in (-6.5, -8.0):
        d.louvres(m, [[-0.35, 4.045, z - 0.52], [-1.15, 4.045, z - 0.52], [-1.15, 4.045, z + 0.32], [-0.35, 4.045, z + 0.32]], count=5, deep=0.05, frame=0.0)
    for side, paint in ((1, "portlamp"), (-1, "starlamp")):
        with m.only(0, 3):
            m.box([side * 2.66, 6.72, 7.86], [0.44, 0.24, 0.16], paint, bottom=True)
    n.rail(m, [[-3.30, 3.42, -5.7], [-3.20, 3.42, -8.4], [-2.80, 3.42, -9.75], [2.80, 3.42, -9.75], [3.20, 3.42, -9.0]], 0.7, "stern rail")
    m.part = 3
    with m.only(0, 2):
        m.box([1.55, 6.62, -6.75], [1.7, 0.30, 0.14], "enamel", bottom=True, bevel=0.03)
        m.box([1.55, 6.62, -6.67], [1.5, 0.20, 0.04], "gun", bottom=True)
        m.tube([1.55, 6.0, -6.75], [1.55, 6.55, -6.75], 0.09, "gun", 6)
    m.part = 0
    return m


def coxswain():
    """A stout little dog of a boat: a fat orange collar, a wheelhouse all of glass, a gun in front, and over the stern a frame from which a glowing ball listens under water."""
    m = ship(1024, 294)
    hull = n.Hull(m, [(-6.6, 1.95, 1.95, 1.75, 1.2, 0.35), (-5.0, 2.14, 1.95, 1.90, 1.4, 0.15), (-2.5, 2.24, 2.00, 1.96, 1.4, 0.05), (0.0, 2.28, 2.15, 1.90, 1.3, 0.05), (2.4, 2.05, 2.48, 1.48, 0.9, 0.08), (4.4, 1.48, 2.90, 0.86, 0.4, 0.25), (5.9, 0.82, 3.25, 0.36, 0.14, 0.65), (6.8, 0.36, 3.48, 0.12, 0.06, 1.1), (7.2, 0.05, 3.60, 0.03, 0.02, 1.4)],
                  deck="slate", split=0.45, bulwark=None, rake=0.5, bow=2.2, plates=1.9)
    # A fat collar around the hull.
    for _ in m.both("collar"):
        m.hose([(0.0, 3.58, 7.34), *[(hull.wide(z) + 0.05, hull.deck(z) - 0.02, z) for z in (6.75, 5.9, 4.4, 2.4, 0.0, -2.5, -5.0, -6.5)]], 0.26, "orange", 8)
        with m.only(0, 2):
            for z in (5.6, 4.0, 2.2, 0.2, -2.0, -4.2, -6.0):
                m.hose([(hull.wide(z) + 0.05 + 0.29 * np.cos(t), hull.deck(z) - 0.02 + 0.29 * np.sin(t), z) for t in np.linspace(-1.4, 2.6, 6)], 0.05, "gun", 4)
    hull.name("C3", 3.1, 0.40, 0.80)
    n.field(m, hull, 4.6, 6.5, "team", 0.30, columns=4)
    hull.rail(3.0, 4.6, 5.8, 6.7, high=0.65, inside=0.34)
    n.capstan(m, 0, 3.24, 5.75, 0.6, "steel")
    n.chain(m, [0, 3.28, 6.0], [0, 3.52, 6.9], 0.09)
    # The wheelhouse.
    a = n.plan(1.62, 2.1, -1.9, 0.8)
    walls = n.house(m, a, 2.10, 3.36, n.plan(1.50, 1.85, -1.75, 0.8), "enamel", "slate", lip="enamel")
    n.lights(m, walls, (1, 3), 3, 0.58, 0.17, "warmlamp", (0.12, 0.62))
    n.door(m, walls[2], (0.35, 0.65), (0.04, 0.90))
    b, c = n.plan(1.38, 1.60, -1.6, 0.75), n.plan(1.62, 2.10, -1.65, 0.95)
    m.slab(b, 3.44, 4.36, "enamel", high=c, bevel=0.04)
    n.glazing(m, [n.quad(b, c, k, 3.44, 4.36) for k in range(6)], (5, 0, 4, 1, 3), (0.04, 0.96), (0.20, 0.90), 0.6)
    m.slab(n.plan(1.76, 2.35, -1.8, 1.0), 4.36, 4.62, "team", inset=0.02, bottom=True, bevel=0.06)
    n.navlamps(m, 1.78, 4.0, -1.2, 0.20)
    n.dome(m, 0.85, 4.60, 0.5, 0.36, 0.16)
    n.searchlight(m, -0.85, 4.60, 1.35, 0.0, 0.24, "enamel")
    n.mast(m, 0, 4.60, -1.1, 1.65, 0.55, -0.2, (0.55, 0.85), 0.95, "enamel", 3)
    with m.only(0, 2):
        for _ in m.both("life ring"):
            m.hose([(1.60, 2.86 + 0.29 * np.cos(t), -0.95 + 0.29 * np.sin(t)) for t in np.linspace(0, TURN, 10)], 0.085, "orange", 5)
    # Depth charges in two racks, with yellow bands.
    for _ in m.both("racks"):
        for z in (-2.75, -3.60, -4.45, -5.30):
            with m.same("charge"):
                m.tube([0.86, 2.42, z], [1.72, 2.42, z], 0.37, "gun", 10, bevel=0.04)
                with m.only(0, 2):
                    m.tube([1.18, 2.42, z], [1.42, 2.42, z], 0.395, "yellow", 10)
        with m.only(0, 1):
            for x in (0.80, 1.80):
                m.hose([(x, 2.0, -2.25), (x, 2.86, -2.35), (x, 2.86, -5.7), (x, 2.0, -5.8)], 0.05, "steel", 5)
    # The frame over the stern and the ball that listens.
    for _ in m.both("frame"):
        with m.only(0, 3):
            m.hose([(1.62, 1.95, -5.95), (1.40, 4.15, -6.60), (0.0, 4.42, -6.72)], 0.17, "team", 6)
        with m.only(0, 1):
            m.tube([1.55, 2.0, -4.9], [1.46, 3.6, -6.42], 0.06, "enamel", 5)
    with m.only(0, 2):
        m.tube([0, 4.35, -6.75], [0, 3.55, -6.75], 0.06, "steel", 5, ends=False)
        m.box([0, 4.36, -6.72], [0.42, 0.40, 0.40], "gun", bottom=True, bevel=0.04)
    m.lathe([0, 2.58, -6.75], [(0.0, 0.0), (0.36, 0.12), (0.52, 0.40)], "yellow", 12)
    m.lathe([0, 2.58, -6.75], [(0.52, 0.40), (0.55, 0.52), (0.52, 0.64)], "coilglow", 12)
    m.lathe([0, 2.58, -6.75], [(0.52, 0.64), (0.36, 0.92), (0.0, 1.04)], "yellow", 12)
    n.winch(m, 0, 2.0, -4.6, 0, 0.75, "rope", "enamel")
    # The gun.
    n.barbette(m, 0, 2.62, 3.7, 0.84, 0.28, "shadow")
    m.part = 1
    low, high = [(0.36, 4.62), (0.72, 4.05), (0.68, 3.0), (-0.68, 3.0), (-0.72, 4.05), (-0.36, 4.62)], [(0.28, 4.22), (0.54, 3.92), (0.54, 3.12), (-0.54, 3.12), (-0.54, 3.92), (-0.28, 4.22)]
    m.slab(low, 2.90, 3.66, "enamel", "team", high=high, bevel=0.06)
    with m.only(0, 2):
        m.box([0.42, 3.80, 3.6], [0.26, 0.28, 0.40], "gun", bevel=0.03)
        m.disc([0.42, 3.80, 3.805], [0, 0, 1], 0.09, "coollamp", 8)
    d.hatch(m, -0.16, 3.66, 3.45, 0.22, scopes=0)
    m.part = 2
    n.barrel(m, 0, 3.26, 4.2, 2.05, 0.085, 0.07, "gun", "enamel", None, "little gun")
    m.part = 0
    return m


MODELS = {"dovecote": (dovecote, "units"), "moray": (moray, "units"), "drawbridge": (drawbridge, "units"), "coxswain": (coxswain, "units")}
