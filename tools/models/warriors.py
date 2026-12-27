"""The sixteen warriors. They are made like the soldiers in soldiers.py: the body of a rifleman or a conscript with bent arms,
and equipment that is a Fine model of its own. What is new here: clothes in another colour, hats in place of the helmet,
cloth that hangs and blows, suits that hide the body, a body that stands higher or sits, and things that turn.

Each one has one large thing that sticks out, because from 40 to 100 m above nothing smaller tells them apart.
What moves with a leg has its number in m.part: 4 and 5 the left thigh and shin, 6 and 7 the right ones. 8 and 10 are wheels
that roll, 9 and 11 are discs that turn all the time. Their middles are the fifth and later joints in game/UnitModels.cs.
"""
import copy
import importlib.util
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from make_models import noise, smooth, unit
from pack_models import OUT, read, read_glb, save
from shapes import Finish, Fine

# The files of this folder are loaded one by one, so this one asks for its neighbour by its path.
_place = importlib.util.spec_from_file_location("soldiers_of_warriors", Path(__file__).with_name("soldiers.py"))
soldiers = importlib.util.module_from_spec(_place)
_place.loader.exec_module(soldiers)
Arm, Soldier, turned, pieces = soldiers.Arm, soldiers.Soldier, soldiers.turned, soldiers.pieces


# ---- Paints. Where all three colours are above 0.6 the coat of the country takes over, unless the paint glows. ----

def cloth_of(colour, rough=0.95, fold=0.35):
    """Cloth in a colour of its own, with folds that run down."""
    def made(s):
        deep = noise(s.P * [1, 0.30, 1], 0.22, 33)
        weave = 0.95 + 0.10 * noise(s.P, 0.03, 34, 1)
        return np.array(colour) * ((1 - fold / 2) + fold * deep)[..., None] * weave[..., None], rough, 0.0, 0, 0.02 * deep
    return made


def lit(colour, glow):
    """Something that shines, brighter in its middle."""
    def made(s):
        far = np.hypot(s.a / max(s.wide, 0.01), s.b / max(s.high, 0.01) - 0.5) * 2
        return np.array(colour) * (1 - 0.35 * smooth(0.5, 1.1, far))[..., None], 0.3, 0.0, glow, 0
    return made


def leaf(s):
    """Dry and green leaves and strips of sacking."""
    patch, small = noise(s.P, 0.16, 61), noise(s.P, 0.05, 62)
    colour = np.where((patch > 0.52)[..., None], np.array([0.235, 0.300, 0.115]), np.array([0.330, 0.270, 0.140]))
    return colour * (0.55 + 0.9 * small)[..., None], 0.95, 0.0, 0, 0.02 * small


def fur(s):
    hair = noise(s.P * [1, 0.5, 1], 0.035, 63)
    return np.array([0.42, 0.335, 0.245]) * (0.45 + 1.0 * hair)[..., None], 0.98, 0.0, 0, 0.03 * hair


def frost(s):
    """Metal under white frost. It glows a little, so that it stays white under every coat."""
    spots = noise(s.P, 0.10, 64)
    return np.array([0.62, 0.86, 0.98]) * (0.70 + 0.35 * spots)[..., None], 0.55, 0.0, 0.16, 0.01 * spots


def spiral(s):
    """Two arms that wind to the middle, black on white."""
    x, y = s.a, s.b - s.high / 2
    far, way = np.hypot(x, y) / (min(s.wide, s.high) / 2), np.arctan2(y, x)
    wave = np.sin(2 * way + 21 * far ** 0.75)
    white = smooth(-0.18, 0.18, wave) * (far < 0.93)
    return np.array([0.93, 0.90, 0.99]) * (0.02 + 0.98 * white)[..., None], 0.35, 0.0, 0.10 + 0.30 * white, 0


def drumhead(s):
    """The skin of a drum, with a ring of nails around it."""
    x, y = s.a, s.b - s.high / 2
    far, way = np.hypot(x, y) / (min(s.wide, s.high) / 2), np.arctan2(y, x)
    nail = (np.abs(far - 0.93) < 0.035) & (np.abs((way * 24 / (2 * np.pi)) % 1 - 0.5) < 0.27)
    colour = np.array([0.93, 0.80, 0.49]) * (1 - 0.18 * smooth(0.35, 0.0, far) + 0.10 * (noise(s.P, 0.2, 65) - 0.5))[..., None]
    colour = np.where((np.abs(far - 0.62) < 0.025)[..., None], np.array([0.55, 0.10, 0.06]), colour)
    return np.where(nail[..., None], np.array([0.20, 0.15, 0.06]), colour), 0.8, 0.0, 0.14, 0


def cut(s):
    """Bare steel of a drill: bright ridges that wind around it. a goes around, b along."""
    ridge = np.abs(((s.a / max(s.wide, 0.01) * 2 + s.b / max(s.high, 0.01) * 5) % 1) - 0.5) * 2
    return np.array([0.36, 0.37, 0.39]) * (0.35 + 0.85 * smooth(0.25, 0.75, ridge))[..., None], 0.35, 0.8, 0, 0.03 * ridge


PAINTS = dict(
    leaf=leaf, fur=fur, frost=frost, spiral=spiral, drumhead=drumhead, cut=cut,
    cloth=cloth_of((0.80, 0.79, 0.76)), cloth_team=cloth_of((0.84, 0.84, 0.84)), night=cloth_of((0.070, 0.070, 0.108), 0.7), wine=cloth_of((0.255, 0.048, 0.072), 0.8), black=cloth_of((0.075, 0.068, 0.066), 0.6),
    wool=cloth_of((0.46, 0.35, 0.22)), dust=cloth_of((0.43, 0.32, 0.20)), sand=cloth_of((0.60, 0.47, 0.30)), leather=cloth_of((0.27, 0.165, 0.095), 0.6),
    white=lambda s: (np.array([0.88, 0.87, 0.84]) * (0.85 + 0.2 * noise(s.P, 0.2, 32))[..., None], 0.7, 0.0, 0.16, 0), hair=cloth_of((0.085, 0.065, 0.055), 0.5, 0.8),
    skin=lambda s: (np.array([0.50, 0.33, 0.235]) * (0.92 + 0.12 * noise(s.P, 0.1, 32))[..., None], 0.75, 0.0, 0, 0),
    lit_cyan=lit((0.12, 0.76, 0.95), 0.55), lit_blade=lit((0.42, 0.88, 1.0), 0.80), lit_warm=lit((1.0, 0.62, 0.18), 0.60), lit_rose=lit((1.0, 0.18, 0.72), 0.60),
    lit_fire=lit((1.0, 0.36, 0.06), 0.65), lit_ice=lit((0.25, 0.68, 1.0), 0.40))
for _name, _paint in PAINTS.items():
    setattr(Finish, _name, staticmethod(_paint))


# ---- The bodies ----

def dressed(body, cloth, **changes):
    """The same body with another lining."""
    other = copy.copy(body)
    other.cloth = cloth
    for name, value in changes.items():
        setattr(other, name, value)
    return other


RIFLEMAN, CONSCRIPT = soldiers.RIFLEMAN, soldiers.CONSCRIPT
HELMET = [(-.15, 1.63, -.14, .15, 1.85, .15), (-.15, 1.68, -.03, -.14, 1.88, -.02), (-.02, 1.84, -.07, .02, 1.85, .10)]    # of the riflemen
GOGGLES = [(-.11, 1.62, .04, .10, 1.71, .16), (-.10, 1.63, .07, .09, 1.70, .16)]
TALK = [(.03, 1.58, .03, .14, 1.63, .14)]    # what he speaks into
STEEL_HAT = [(-.18, 1.70, -.18, .18, 1.86, .22), (-.17, 1.70, -.17, .15, 1.74, .21), (-.14, 1.73, -.14, .14, 1.76, .18), (-.03, 1.75, .17, .01, 1.80, .18), (-.02, 1.83, -.09, .01, 1.88, .13),
             (-.09, 1.55, .02, -.05, 1.71, .09), (.03, 1.55, .03, .09, 1.71, .09)]    # of the conscripts, with its straps


class Warrior(Soldier):
    """dye: another colour for the clothes of the body, as {"trunk": colour, "legs": colour}. drop(low, high, part) says which other
    pieces of the body go, by the corners of their box. raised: he stands so much higher, and what he stands on is made for y below 0.
    sits: how far his thighs are swung forward, his shins back and his knees apart."""

    def __init__(self, body, gear, arms, without=(), dye=None, drop=None, raised=0.0, sits=None):
        super().__init__(body, gear, arms, without)
        gear.off = 0.015
        self.dye, self.drop, self.raised, self.sits = dye, drop, raised, sits

    def level(self, gltf, blob, mesh):
        place, normal, uv, extra, index = super().level(gltf, blob, mesh)
        faces, part = index.reshape(-1, 3), np.round(extra[:, 0])
        if self.drop:
            piece = pieces(place, faces)
            for n in range(piece.max() + 1):
                own = place[faces[piece == n]]
                if self.drop(own.min((0, 1)), own.max((0, 1)), part[faces[piece == n][0, 0]]):
                    faces = np.where((piece == n)[:, None], -1, faces)
            faces = faces[faces[:, 0] >= 0]
        if self.sits:
            thigh, shin, apart = self.sits
            for first, hip, knee in ((4, (.1, .9, 0), (.1, .5, .05)), (6, (-.1, .9, 0), (-.1, .5, 0))):
                for which, joint, angle in ((part == first + 1, knee, shin), ((part == first) | (part == first + 1), hip, -thigh), ):
                    place[which], normal[which] = bent(place[which], joint, angle), bent(normal[which], (0, 0, 0), angle)
                which = (part == first) | (part == first + 1)
                place[which, 0] += np.sign(hip[0]) * apart * smooth(0, 0.45, np.linalg.norm(place[which] - hip, axis=1))
        used, index = np.unique(faces, return_inverse=True)
        return [place[used], normal[used], uv[used], extra[used], index.reshape(-1)]

    def build(self, out, quick=False):
        units = OUT / "units"
        body = self.body
        if self.dye:
            # The body is read under another name with its clothes in the new colour, and that copy is thrown away afterwards.
            self.body = dressed(body, body.cloth, file=f"{out.name}-dyed")
            for end in (".glb", "_detail.webp"):
                (units / (self.body.file + end)).write_bytes((units / (body.file + end)).read_bytes())
            self.dyed(units / body.file).save(units / f"{self.body.file}_colour.webp", lossless=True, exact=True)
        try:
            super().build(out, quick)
        finally:
            if self.dye:
                for end in (".glb", "_detail.webp", "_colour.webp"):
                    (units / (self.body.file + end)).unlink(missing_ok=True)
            self.body = body
        if self.raised:
            lift(out.with_suffix(".glb"), self.raised)

    def dyed(self, file):
        picture = Image.open(file.with_name(file.name + "_colour.webp")).convert("RGBA")
        gltf, blob = read_glb(file.with_suffix(".glb"))
        mask = {name: Image.new("L", picture.size) for name in self.dye}
        held = [box for side in (self.body.right, self.body.left) for box in side["hand"]]
        for mesh in gltf["meshes"]:
            at = mesh["primitives"][0]["attributes"]
            place, uv, extra = (read(gltf, blob, at[a]).astype(float) for a in ("POSITION", "TEXCOORD_0", "TEXCOORD_1"))
            faces = read(gltf, blob, mesh["primitives"][0]["indices"]).reshape(-1, 3).astype(int)
            piece = pieces(place, faces)
            for n in range(piece.max() + 1):
                own = faces[piece == n]
                box = np.concatenate([place[own].min((0, 1)), place[own].max((0, 1))])
                group = "legs" if extra[own[0, 0], 0] >= 4 else "trunk"
                boots = group == "legs" and box[4] < 0.32
                if group not in self.dye or boots or group == "trunk" and (box[4] > 1.60 or any(np.abs(box - h).max() < 0.04 for h in held)):
                    continue
                draw = ImageDraw.Draw(mask[group])
                for corners in uv[own]:
                    draw.polygon([tuple(c * picture.size) for c in corners], 255, 255)
        colours = np.asarray(picture).astype(float) / 255
        bright = colours[..., :3] @ [0.3, 0.6, 0.1]
        for name, colour in self.dye.items():
            on = np.asarray(mask[name]) > 0
            tone = (bright / max(0.05, np.median(bright[on]))).clip(0.3, 1.7)
            colours[on, :3] = (np.array(colour) * tone[..., None])[on]
        return Image.fromarray((colours.clip(0, 1) * 255 + 0.5).astype("u1"))


def bent(points, joint, angle):
    """As the shader bends legs: around a line across the body."""
    c, s = np.cos(angle), np.sin(angle)
    y, z = points[:, 1] - joint[1], points[:, 2] - joint[2]
    return np.stack([points[:, 0], joint[1] + c * y + s * z, joint[2] + c * z - s * y], 1)


def lift(file, high):
    """Moves a finished model up."""
    from pack_models import write_glb
    gltf, blob = read_glb(file)
    levels = []
    for mesh in gltf["meshes"]:
        at = mesh["primitives"][0]["attributes"]
        parts = [read(gltf, blob, at[a]).astype("<f4") for a in ("POSITION", "NORMAL", "TEXCOORD_0", "TEXCOORD_1")]
        parts[0] = parts[0] + np.array([0, high, 0], "<f4")
        levels.append((int(mesh["name"][-1]), parts + [read(gltf, blob, mesh["primitives"][0]["indices"]).reshape(-1).astype("<u4")]))
    write_glb(file, levels, True)


def vest(low, high, part):
    """What the riflemen and the conscripts wear over their coats: bags, buckles and plates. A hand or a sleeve reaches further out."""
    return part == 0 and high[1] < 1.47 and low[0] > -0.215 and high[0] < 0.215


def under_a_coat(low, high, part):
    """The same, and the skirts of the old coat."""
    return vest(low, high, part) or part in (4, 6) and high[1] < 0.96 and high[2] - low[2] > 0.4


def pointing(side, hand, along, elbow):
    """An arm whose open hand goes on in the direction of the arm, in place of holding something."""
    _, _, wrist, palm = soldiers.ARMS[side]
    x, y, ahead = (soldiers.swing(palm - wrist, along, 1) @ soldiers.frame(soldiers.RIFLE)).T
    across = unit(np.cross([0, 1, 0], ahead))
    return Arm(side, hand, ahead, np.degrees(np.arctan2(x @ np.cross(ahead, across), x @ across)), elbow)


# ---- Shapes that several of them need ----

def rings(m, rows, material, sides=12, far=None, crease=50):
    """A round body that stands: rows are (y, half width, half depth, x, z) from below, the last three may be missing."""
    angles = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    grid = []
    for row in rows:
        y, wide, deep, x, z = (*row, *(row[1], 0, 0)[len(row) - 2:])
        grid.append([(x + max(wide, 1e-4) * np.sin(t), y, z + max(deep, 1e-4) * np.cos(t)) for t in angles])
    m.sheet(grid, material, True, crease, coarse=(far or range(len(rows)), range(0, sides + 1, 2)))


def ball(m, centre, size, material, sides=10, rows=6, low=-1.0, high=1.0):
    """A ball or an egg: size is one radius or three. low and high cut it, from -1 to 1."""
    x, y, z = centre
    wide, tall, deep = (size,) * 3 if np.isscalar(size) else size
    ups = np.linspace(np.arcsin(low), np.arcsin(high), rows)
    rings(m, [(y + tall * np.sin(a), wide * np.cos(a), deep * np.cos(a), x, z) for a in ups], material, sides, sorted({0, *range(1, rows - 1, 2), rows - 1}), 70)


def tyre(m, centre, axis, radius, thick, material, sides=16, round_=6, flat=1.0):
    """A ring of any direction. flat: how wide it is along its axis against its thickness."""
    n = unit(axis)
    u = unit(np.cross([0, 1, 0] if abs(n[1]) < 0.9 else [0, 0, 1.0], n))
    v = np.cross(n, u)
    rows = []
    for t in np.linspace(0, 2 * np.pi, sides + 1):
        way = u * np.cos(t) + v * np.sin(t)
        rows.append([np.asarray(centre) + way * (radius + thick * np.cos(k)) + n * thick * flat * np.sin(k) for k in np.linspace(0, 2 * np.pi, round_, endpoint=False)[::-1]])
    m.sheet(rows, material, True, 75, coarse=(range(0, sides + 1, 2), range(0, round_ + 1, 2) if round_ >= 6 else range(round_ + 1)))


def cloth(m, grid, outside, inside=None, coarse=None):
    """Cloth that is seen from both sides. Rows go up and columns against the clock, as seen from outside."""
    m.sheet(grid, outside, False, 60, coarse=coarse)
    back = [row[::-1] for row in grid]
    count = len(grid[0])
    m.sheet(back, inside or outside, False, 60, coarse=coarse and (coarse[0], sorted(count - 1 - c for c in coarse[1])))


def crest(m, centre, size, wide, material="cloth_team", start=1.0, end=-1.35, count=7):
    """A band over a round helmet, from the front to the back."""
    x, y, z = centre
    m.sheet([[(x - wide, y + size[0] * np.cos(t), z + size[1] * np.sin(t)), (x + wide, y + size[0] * np.cos(t), z + size[1] * np.sin(t))] for t in np.linspace(start, end, count)], material, False, 60, coarse=(range(0, count, 2), range(2)))


def around(rows, start, end, count, wave=0.0, waves=5, ragged=0.0):
    """Rows of cloth that hangs around a body, from the angle start to end; 0 is ahead and pi / 2 his left side."""
    grid = []
    for n, (y, wide, deep, *z) in enumerate(rows):
        deeper = 1 - n / (len(rows) - 1)
        row = []
        for i, t in enumerate(np.linspace(start, end, count)):
            far = 1 + wave * deeper * np.sin(t * waves)
            row.append((wide * far * np.sin(t), y + (ragged * (i % 2) if n == 0 else 0), (z[0] if z else 0) + deep * far * np.cos(t)))
        grid.append(row)
    return grid


def legs(m, name):
    """Both legs, one after the other: gives the number of the thigh. The left leg stands a little ahead, as in the files."""
    for side, _ in enumerate(m.both(name)):
        m.place(0, 0, 0 if side else 0.05)
        yield 4 + 2 * side
    m.place()
    m.part = 0


def skirt(m, rows, outside, inside, count=6, wave=0.05, open_=0.12):
    """The lower half of a long coat. Each side hangs on one thigh and moves with it."""
    for side, _ in enumerate(m.both("skirt")):
        m.part = 4 + 2 * side
        cloth(m, around(rows, open_, np.pi, count, wave, 7), outside, inside, (range(0, len(rows), max(1, len(rows) - 1)), range(0, count, 1 if count < 5 else 2)) if count % 2 else None)
    m.part = 0


def in_hands(m):
    """What follows lies in the hands as the rifle did, and points along z."""
    way = unit(soldiers.RIFLE)
    m.place(-.118, 1.225, .22, np.arctan2(way[0], way[2]), np.arcsin(-way[1]))


# ---- NATO ----

def longshot():
    """A sniper who looks like a bush, with a rifle that is longer than he is tall."""
    m = Fine(1024, 71)
    rng = np.random.default_rng(3)
    m.place(-0.125, 1.545, 0, tilt=-0.03)
    # The rifle.
    m.box([0, -0.055, 0.17], [0.055, 0.13, 0.30], "walnut", bottom=True, taper=(0.8, 1))
    m.box([0, -0.02, 0.50], [0.070, 0.095, 0.42], "gun", bottom=True)
    turned(m, [(0.68, 0.042), (1.28, 0.040), (1.30, 0.025)], "walnut", 8)
    m.tube([0, 0, 1.28], [0, 0, 2.22], 0.025, "gun", 6)
    m.tube([0, 0, 2.18], [0, 0, 2.40], 0.050, "dark", 6)
    turned(m, [(0.98, 0.047), (1.16, 0.047)], "team", 8)
    with m.only(1):
        m.box([0, -0.12, 0.38], [0.04, 0.13, 0.055], "walnut", bottom=True)
        m.box([0, -0.10, 0.56], [0.045, 0.10, 0.09], "dark", bottom=True)
        for x in (-0.05, 0.05):
            m.tube([x * 0.5, -0.05, 1.22], [x * 0.6, -0.060, 1.80], 0.011, "gun", 4)
        for z in (0.40, 0.66):
            m.box([0, 0.055, z], [0.035, 0.08, 0.04], "dark")
    # Its telescope.
    turned(m, [(0.22, 0.040), (0.22, 0.058), (0.34, 0.058), (0.40, 0.040), (0.66, 0.040), (0.80, 0.082), (1.02, 0.088), (1.02, 0.070)], "dark", 10, 0, 0.145, [1, 2, 3, 5, 6])
    m.disc([0, 0.145, 1.012], [0, 0, 1], 0.078, "lit_cyan", 10)
    m.place()
    # The cloak with its hood, open in front.
    hang = [(0.66, 0.50, 0.46, -0.04), (0.98, 0.47, 0.42, -0.04), (1.30, 0.40, 0.32, -0.03), (1.48, 0.27, 0.22, -0.02), (1.575, 0.14, 0.14, -0.02)]
    cloth(m, around(hang, 0.75, 2 * np.pi - 0.75, 15, 0.06, 6, 0.13), "leaf", "dust", (range(5), range(15)))
    hood = [(1.50, 0.20, 0.19, -0.02), (1.66, 0.205, 0.20, -0.02), (1.80, 0.185, 0.185, -0.03), (1.90, 0.115, 0.12, -0.04), (1.945, 0.004, 0.004, -0.05)]
    cloth(m, around(hood, 0.62, 2 * np.pi - 0.62, 9), "leaf", "dust", (range(5), range(0, 9, 2)))
    m.sheet([[(p[0] * 1.06, y, -0.02 + (p[2] + 0.02) * 1.06) for p in around([(y, 0.205, 0.20, -0.02)] * 2, 0.62, 2 * np.pi - 0.62, 9)[0]] for y in (1.655, 1.735)], "cloth_team", False, 60, coarse=(range(2), range(0, 9, 2)))
    # Leaves and strips all over it. Every fifth one has the colour of his side.
    def tuft(at, out, long, wide, paint, name):
        out = unit(out)
        side = unit(np.cross([0, 1, 0], out)) * wide
        tip = np.array(at) + out * long
        middle = np.array(at) + out * long * 0.45
        with m.same(name):
            m.face([middle - side, tip, middle + side, at], paint)
            m.face([at, middle + side, tip, middle - side], paint)
    for n in range(74):
        t, y = rng.uniform(0.80, 2 * np.pi - 0.80), rng.uniform(0.74, 1.50)
        wide, deep = np.interp(y, [r[0] for r in hang], [r[1] for r in hang]), np.interp(y, [r[0] for r in hang], [r[2] for r in hang])
        at, out = [wide * 0.98 * np.sin(t), y, -0.04 + deep * 0.98 * np.cos(t)], [np.sin(t), rng.uniform(-0.9, 0.35), np.cos(t)]
        with m.only(1, 3 if n < 20 else 1):
            band = n % 5 == 0
            tuft(at, out, rng.uniform(0.13, 0.22), rng.uniform(0.035, 0.06), "cloth_team" if band else "leaf", "strip" if band else "leaf")
    for n in range(16):
        t, y = rng.uniform(0.9, 2 * np.pi - 0.9), rng.uniform(1.74, 1.92)
        wide = np.interp(y, [r[0] for r in hood], [r[1] for r in hood])
        with m.only(1, 3 if n < 7 else 1):
            tuft([wide * np.sin(t), y, -0.03 + wide * np.cos(t)], [np.sin(t), rng.uniform(0.5, 1.6), np.cos(t)], rng.uniform(0.14, 0.24), 0.04, "leaf", "leaf")
    arms = [Arm("right", (-0.125, 1.435, 0.38), (0, 0.03, 1), 0, (-0.9, -1, 0)), Arm("left", (-0.105, 1.475, 0.66), (0, 0.03, 1), 0, (0.5, -1, 0.1))]
    return Warrior(dressed(RIFLEMAN, "leaf"), m, arms, [*RIFLEMAN.pack, *HELMET, *TALK], dye={"trunk": (0.26, 0.27, 0.13), "legs": (0.27, 0.26, 0.15)})


def sky_trooper():
    """Two fat jet engines with short wings on his back."""
    m = Fine(1024, 72)
    m.box([0, 1.26, -0.21], [0.30, 0.44, 0.16], "gun", bottom=True, bevel=0.015)
    with m.only(1):
        m.box([0, 1.36, -0.305], [0.16, 0.14, 0.03], "lit_cyan")
        m.box([0, 1.14, -0.305], [0.18, 0.12, 0.03], "grille")
    for _ in m.both("engine"):
        m.place(0.235, 1.30, -0.36, 0, 0.0)
        rings(m, [(-0.50, 0.165), (-0.44, 0.150), (-0.32, 0.100), (-0.24, 0.150), (0.05, 0.172), (0.30, 0.165), (0.47, 0.140), (0.54, 0.120), (0.50, 0.100)], "pale", 14, [0, 2, 4, 6, 7, 8])
        rings(m, [(-0.02, 0.176), (0.14, 0.176)], "team", 14)
        m.disc([0, 0.50, 0], [0, 1, 0], 0.105, "dark", 10)
        m.disc([0, -0.47, 0], [0, -1, 0], 0.150, "lit_fire", 12)
        with m.only(1):
            rings(m, [(-0.50, 0.150), (-0.50, 0.166)], "dark", 12)
            rings(m, [(0.50, 0.050), (0.60, 0.045), (0.68, 0.0)], "gun", 8)
            for t in (0.8, 2.4, 4.0, 5.6):
                m.box([0.169 * np.sin(t), 0.22, 0.169 * np.cos(t)], [0.03, 0.10, 0.03], "dark", bottom=True)
        # A wing on each side, its tip in the colour of his side.
        m.place(0.235, 1.30, -0.36, 0, -0.10)
        m.solid(wing([(0.14, 0.17), (0.14, -0.17), (0.48, -0.20), (0.48, 0.03)], 0.20, 0.035), "pale")
        m.solid(wing([(0.48, 0.03), (0.48, -0.20), (0.70, -0.21), (0.70, -0.08)], 0.20, 0.035), "team")
        m.box([0.70, 0.22, -0.145], [0.03, 0.22, 0.16], "team", bottom=True)
        m.place()
        with m.only(1):
            m.hose([(0.10, 1.12, -0.29), (0.14, 1.02, -0.33), (0.20, 1.03, -0.36)], 0.018, "rubber", 5)
            m.hose([(0.16, 1.14, -0.13), (0.19, 1.28, 0.10), (0.15, 1.45, 0.13), (0.13, 1.545, 0.0), (0.12, 1.46, -0.15)], 0.017, "webbing", 4)
    # A crest on the helmet, so that he looks fast.
    m.solid([[(0.02, 1.80, 0.12), (0.02, 1.84, -0.24), (0.0, 1.96, -0.26)], [(-0.02, 1.80, 0.12), (0.0, 1.96, -0.26), (-0.02, 1.84, -0.24)], [(0.02, 1.84, -0.24), (-0.02, 1.84, -0.24), (0.0, 1.96, -0.26)]], "team")
    # The carbine: a short lance of light.
    in_hands(m)
    m.box([0, 0.03, 0.02], [0.065, 0.12, 0.46], "pale", bottom=True, bevel=0.012)
    m.box([0, -0.05, -0.16], [0.05, 0.13, 0.16], "gun", bottom=True)
    turned(m, [(0.25, 0.050), (0.34, 0.056), (0.62, 0.040), (0.66, 0.052), (0.70, 0.052)], "gun", 8, 0, 0.03, [0, 2, 3, 4])
    m.tube([0, 0.03, 0.68], [0, 0.03, 0.84], 0.030, "lit_cyan", 6, thin=0.008)
    with m.only(1):
        m.box([0, 0.105, 0.02], [0.03, 0.03, 0.24], "dark")
        m.box([0, 0.03, 0.10], [0.072, 0.05, 0.16], "lit_cyan")
    m.place()
    return Warrior(RIFLEMAN, m, [], RIFLEMAN.pack)


def plate(m, corners, thick, material):
    """A thin plate through any corners, which need not lie flat."""
    corners = np.array(corners, float)
    way = unit(sum(np.cross(corners[n] - corners[0], corners[n + 1] - corners[0]) for n in range(1, len(corners) - 1)))
    high, low, n = corners + way * thick / 2, corners - way * thick / 2, len(corners)
    m.solid([high, low[::-1]] + [[low[i], low[(i + 1) % n], high[(i + 1) % n], high[i]] for i in range(n)], material)


def sleeves(m, arms, material, thick=0.074):
    """Wide sleeves over arms that are held far from where they were: those of the old coat tear there."""
    for arm in arms:
        shoulder, joint, wrist = arm.joints
        m.hose([shoulder * [0.93, 1, 1], joint, wrist + (joint - wrist) * 0.12], thick, material, 8)


def wing(outline, y, thick):
    """A flat plate with any outline [(x, z), ...], against the clock from above, as faces for solid()."""
    high, low = [(x, y + thick / 2, z) for x, z in outline], [(x, y - thick / 2, z) for x, z in outline]
    n = len(outline)
    if sum(outline[i][1] * outline[(i + 1) % n][0] - outline[i][0] * outline[(i + 1) % n][1] for i in range(n)) < 0:
        high, low = high[::-1], low[::-1]
    return [high, low[::-1]] + [[low[i], low[(i + 1) % n], high[(i + 1) % n], high[i]] for i in range(n)]


def illusionist():
    """A stage magician: a top hat, a wide cape with a bright lining, and a staff with three lit lenses."""
    m = Fine(1024, 73)
    # The hat.
    rings(m, [(1.725, 0.150, 0.165), (1.722, 0.255, 0.270), (1.750, 0.268, 0.280), (1.755, 0.160, 0.170)], "night", 14, [0, 1, 2, 3])
    rings(m, [(1.75, 0.158, 0.166), (1.83, 0.155, 0.162)], "cloth_team", 14)
    rings(m, [(1.83, 0.152, 0.160), (2.10, 0.172, 0.180), (2.125, 0.160, 0.168), (2.128, 0.0, 0.0)], "night", 14, [0, 1, 3])
    # The cape: a high collar, and cloth that swings out behind him to both sides.
    collar = [(1.47, 0.15, 0.13, -0.01), (1.60, 0.21, 0.17, -0.02), (1.74, 0.29, 0.22, -0.05)]
    cloth(m, around(collar, 0.95, 2 * np.pi - 0.95, 9), "night", "cloth_team", (range(0, 3, 2), range(0, 9, 2)))
    cape = [(0.22, 0.74, 0.60, -0.16), (0.55, 0.62, 0.50, -0.13), (0.95, 0.48, 0.37, -0.09), (1.28, 0.35, 0.25, -0.05), (1.47, 0.24, 0.17, -0.02), (1.545, 0.13, 0.11, -0.01)]
    cloth(m, around(cape, 1.25, 2 * np.pi - 1.25, 15, 0.12, 9), "night", "cloth_team", ((0, 2, 4, 5), range(0, 15, 2)))
    with m.only(1):
        m.tube([-0.10, 1.50, 0.115], [0.10, 1.50, 0.115], 0.010, "brass", 5)
        for x in (-0.11, 0.11):
            ball(m, (x, 1.50, 0.115), 0.026, "brass", 6, 4)
    # The soldiers have no eyes under their glasses, so he gets a face of his own, and a mask as on a stage.
    rings(m, [(1.60, 0.088, 0.102, 0, 0.020), (1.66, 0.099, 0.118, 0, 0.018), (1.76, 0.102, 0.120, 0, 0.012)], "skin", 12)
    m.sheet([[(p[0], y, p[2]) for p in around([(y, 0.107, 0.127, 0.018)] * 2, -1.35, 1.35, 7)[0]] for y in (1.650, 1.705)], "night", False, 60, coarse=(range(2), range(0, 7, 2)))
    with m.only(1):
        for _ in m.both("eye"):
            m.disc([0.043, 1.678, 0.140], [0.30, 0, 1], 0.015, "white", 6)
    # Shirt and bow.
    m.sheet([[(-0.050, 1.08, 0.165), (0.050, 1.08, 0.165)], [(-0.085, 1.30, 0.192), (0.085, 1.30, 0.192)], [(-0.070, 1.46, 0.160), (0.070, 1.46, 0.160)]], "white", False, 60)
    with m.only(1):
        for _ in m.both("bow"):
            m.box([0.045, 1.485, 0.150], [0.075, 0.055, 0.03], "cloth_team", bottom=True, taper=(1, 1))
        for y in (1.15, 1.25, 1.35):
            ball(m, (0, y, 0.188), 0.012, "brass", 5, 3)
        for _ in m.both("moustache"):
            m.tube([0.0, 1.612, 0.150], [0.058, 1.622, 0.132], 0.009, "hair", 4, thin=0.003)
    # The tails of his coat.
    for side, _ in enumerate(m.both("tail")):
        m.part = 4 + 2 * side
        cloth(m, [[(0.13, 0.52, -0.16), (0.05, 0.50, -0.17)], [(0.20, 1.0, -0.08), (0.01, 1.0, -0.13)]], "night", "cloth_team")
    m.part = 0
    # The staff, with a lantern of three lenses that throws the pictures.
    x, z = -0.50, 0.34
    m.tube([x, 0.20, z], [x, 2.10, z], 0.022, "dark", 6)
    m.tube([x, 0.14, z], [x, 0.26, z], 0.030, "brass", 6)
    rings(m, [(2.06, 0.030, 0.030, x, z), (2.12, 0.115, 0.115, x, z), (2.34, 0.125, 0.125, x, z), (2.40, 0.075, 0.075, x, z), (2.50, 0.0, 0.0, x, z)], "brass", 12, [0, 1, 2, 4])
    for n, paint in enumerate(("lit_cyan", "lit_rose", "lit_warm")):
        t = 0.35 + n * 2 * np.pi / 3
        way = np.array([np.sin(t), 0.12, np.cos(t)])
        at = np.array([x, 2.23, z])
        m.tube(at + way * 0.08, at + way * 0.20, 0.075, "gun", 8, ends=False, thin=0.098)
        m.disc(at + way * 0.195, way, 0.095, paint, 8)
    arms = [Arm("right", (-0.485, 1.42, 0.33), (0.25, 0.9, 0.5), -90, (-0.6, -1, -0.2)), pointing("left", (0.60, 1.30, 0.26), (0.8, 0.1, 0.5), (0.5, -1, -0.3))]
    sleeves(m, arms, "night", 0.066)
    return Warrior(dressed(RIFLEMAN, "night"), m, arms, [*RIFLEMAN.pack, *HELMET, *GOGGLES, *TALK, *RIFLEMAN.pads], dye={"trunk": (0.085, 0.085, 0.115), "legs": (0.09, 0.09, 0.12)}, drop=vest)


# ---- The Soviet Union ----

def suit(m, wide, deep, material, belly=0.0, shoulders=0.0):
    """The trunk of a heavy suit around the body."""
    rings(m, [(0.80, wide * 0.72, deep * 0.80), (0.92, wide * 0.90, deep * 0.98), (1.12, wide * 0.98 + belly, deep * 1.02 + belly), (1.34, wide, deep), (1.48, wide * 0.80, deep * 0.80), (1.56, wide * 0.45, deep * 0.50)], material, 14, [0, 1, 3, 5])


def boots(m, thick, material, sole="rubber", knee=None):
    """Thick legs and boots that move with the legs."""
    for first in legs(m, "leg"):
        m.part = first
        m.tube([0.105, 0.90, -0.03], [0.140, 0.50, 0.0], thick * 1.12, material, 10, thin=thick)
        m.part = first + 1
        if knee:
            ball(m, (0.143, 0.50, 0.03), thick * 0.98, knee, 8, 5)
        m.tube([0.143, 0.50, 0.0], [0.190, 0.10, -0.02], thick, material, 10, thin=thick * 1.08)
        m.box([0.205, 0.085, 0.045], [0.19, 0.17, 0.36], sole, bottom=True, bevel=0.03, taper=(0.86, 0.80), shift=(0, -0.02))


def coil(m, x, y0, y1, z, radius, turns, material="brass"):
    """A pillar with rings of wire, and a ball at its top."""
    m.tube([x, y0, z], [x, y1, z], radius * 0.62, "ears", 8)
    for n in range(turns):
        y = y0 + (y1 - y0) * (n + 0.5) / turns
        with m.same(f"winding{radius}"):
            tyre(m, (x, y, z), (0, 1, 0), radius * (1.0 - 0.25 * n / turns), radius * 0.30, material, 12, 6)


def volt_trooper():
    """One large man in a round heavy suit. Gauntlets of coils, and two pillars of lightning on his back."""
    m = Fine(1024, 74)
    suit(m, 0.370, 0.315, "olive", 0.02)
    tyre(m, (0, 0.93, 0), (0, 1, 0), 0.335, 0.045, "leather", 16, 6, 1.4)
    boots(m, 0.125, "olive", "ears", "team")
    # The helmet: a bell with one round window.
    rings(m, [(1.50, 0.235, 0.225), (1.58, 0.225, 0.220), (1.72, 0.225, 0.225), (1.86, 0.180, 0.185), (1.945, 0.085, 0.09), (1.965, 0.0, 0.0)], "brass", 14, [0, 2, 3, 5])
    tyre(m, (0, 1.53, 0), (0, 1, 0), 0.235, 0.035, "gun", 14, 6)
    tyre(m, (0, 1.70, 0.225), (0, 0.05, 1), 0.112, 0.030, "gun", 12, 6)
    m.disc([0, 1.70, 0.238], [0, 0.05, 1], 0.105, "lit_cyan", 12)
    with m.only(1):
        for x in (-0.045, 0.045):
            m.tube([x, 1.60, 0.262], [x, 1.80, 0.255], 0.009, "gun", 4)
        for _ in m.both("port"):
            tyre(m, (0.215, 1.70, 0.02), (1, 0, 0), 0.055, 0.016, "gun", 10, 5)
            m.disc([0.226, 1.70, 0.02], [1, 0, 0], 0.05, "lit_cyan", 8)
    # Shoulders in the colour of his side, and thick arms.
    arms = [Arm("right", (-0.46, 1.16, 0.50), (0, 0.05, 1), 0, (-1, -0.5, -0.4)), Arm("left", (0.46, 1.16, 0.52), (0, 0.05, 1), 0, (1, -0.5, -0.4))]
    for _ in m.both("arm"):
        ball(m, (0.36, 1.42, 0.0), (0.185, 0.165, 0.19), "team", 12, 6)
        m.tube([0.40, 1.36, 0.0], [0.49, 1.16, 0.12], 0.105, "olive", 8)
        a, b = np.array([0.49, 1.15, 0.10]), np.array([0.46, 1.16, 0.50])
        way = unit(b - a)
        m.tube(a, b, 0.125, "leather", 10, thin=0.150)
        for n in range(3):
            with m.same("glove ring"):
                tyre(m, a + way * (0.12 + 0.125 * n), way, 0.150, 0.026, "brass", 12, 6)
        tyre(m, a + way * 0.185, way, 0.142, 0.018, "lit_cyan", 10, 4)
        tyre(m, a + way * 0.31, way, 0.148, 0.018, "lit_cyan", 10, 4)
        # The fist, with two prongs that the lightning jumps from.
        ball(m, b + way * 0.05, (0.145, 0.125, 0.14), "ears", 10, 5)
        for x in (-0.07, 0.07):
            m.tube(b + way * 0.12 + [x, 0.03, 0], b + way * 0.32 + [x * 0.6, 0.03, 0], 0.020, "brass", 5, thin=0.014)
            with m.only(1):
                ball(m, b + way * 0.33 + [x * 0.6, 0.03, 0], 0.030, "lit_cyan", 6, 4)
    # The pack with its pillars.
    m.box([0, 1.20, -0.40], [0.56, 0.52, 0.22], "gun", bottom=True, bevel=0.03)
    m.box([0, 1.24, -0.518], [0.30, 0.22, 0.02], "team", bottom=True)
    for _ in m.both("pillar"):
        coil(m, 0.20, 1.42, 2.10, -0.42, 0.095, 5)
        ball(m, (0.20, 2.17, -0.42), 0.105, "steel", 10, 6)
        with m.only(1):
            tyre(m, (0.20, 2.05, -0.42), (0, 1, 0), 0.06, 0.02, "lit_cyan", 10, 4)
            m.hose([(0.24, 1.05, -0.48), (0.42, 0.98, -0.30), (0.52, 1.05, -0.05), (0.50, 1.14, 0.10)], 0.026, "rubber", 5)
    return Warrior(dressed(CONSCRIPT, "olive"), m, arms, [*CONSCRIPT.pack, *STEEL_HAT], drop=lambda low, high, part: True)


def stoker():
    """A flame thrower: two tanks with a little chimney between them, a mask with round eyes, and a long lance with a flame."""
    m = Fine(1024, 75)
    for _ in m.both("tank"):
        rings(m, [(0.86, 0.0, 0.0, 0.175, -0.33), (0.88, 0.100, 0.100, 0.175, -0.33), (0.94, 0.158, 0.158, 0.175, -0.33), (1.48, 0.158, 0.158, 0.175, -0.33), (1.58, 0.110, 0.110, 0.175, -0.33), (1.62, 0.0, 0.0, 0.175, -0.33)], "steel", 12, [1, 2, 3, 5])
        rings(m, [(1.22, 0.163, 0.163, 0.175, -0.33), (1.40, 0.163, 0.163, 0.175, -0.33)], "team", 12)
        with m.only(1):
            rings(m, [(0.98, 0.163, 0.163, 0.175, -0.33), (1.04, 0.163, 0.163, 0.175, -0.33)], "hazard", 12)
            m.tube([0.175, 1.60, -0.33], [0.175, 1.69, -0.33], 0.026, "brass", 6)
            tyre(m, (0.175, 1.69, -0.33), (0, 1, 0), 0.045, 0.012, "brass", 8, 4)
            m.hose([(0.175, 1.65, -0.33), (0.10, 1.68, -0.33), (0.0, 1.62, -0.36)], 0.014, "brass", 5)
            m.hose([(0.17, 1.12, -0.13), (0.19, 1.30, 0.10), (0.15, 1.45, 0.13), (0.12, 1.535, 0.0), (0.12, 1.46, -0.15)], 0.019, "leather", 4)
    # The stove that keeps the oil thin.
    m.box([0, 1.12, -0.42], [0.20, 0.34, 0.20], "dark", bottom=True)
    m.disc([0, 1.12, -0.523], [0, 0, -1], 0.070, "lit_fire", 8)
    m.tube([0, 1.28, -0.43], [0, 2.12, -0.43], 0.048, "gun", 8)
    rings(m, [(2.10, 0.050, 0.050, 0, -0.43), (2.17, 0.085, 0.085, 0, -0.43), (2.25, 0.0, 0.0, 0, -0.43)], "gun", 8)
    # The mask: two round eyes and a filter.
    rings(m, [(1.55, 0.06, 0.07, 0, 0.075), (1.61, 0.105, 0.105, 0, 0.065), (1.70, 0.112, 0.110, 0, 0.060), (1.75, 0.10, 0.10, 0, 0.05)], "ears", 10)
    for _ in m.both("eye"):
        m.tube([0.052, 1.675, 0.14], [0.060, 1.675, 0.192], 0.043, "brass", 8)
        m.disc([0.060, 1.675, 0.195], [0.15, 0, 1], 0.035, "lit_warm", 8)
    m.tube([0, 1.60, 0.14], [0, 1.555, 0.27], 0.052, "gun", 8, thin=0.060)
    # A leather apron.
    m.sheet([[(-0.13, 1.02, 0.165), (0.13, 1.02, 0.165)], [(-0.15, 1.22, 0.185), (0.15, 1.22, 0.185)], [(-0.10, 1.44, 0.165), (0.10, 1.44, 0.165)]], "leather", False, 60)
    # The lance.
    in_hands(m)
    m.tube([0, 0, -0.30], [0, 0, 1.12], 0.027, "gun", 6)
    m.tube([0, 0, 0.42], [0, 0, 0.80], 0.050, "walnut", 8)
    m.box([0, 0.0, -0.14], [0.07, 0.11, 0.26], "steel", bottom=True)
    turned(m, [(1.06, 0.030), (1.12, 0.062), (1.32, 0.080), (1.32, 0.060)], "dark", 8)
    turned(m, [(1.30, 0.064), (1.40, 0.078), (1.50, 0.050), (1.68, 0.0)], "lit_fire", 8, 0, 0.01)
    m.place()
    with m.only(1):
        m.hose([(-0.17, 1.30, 0.08), (-0.33, 1.12, 0.02), (-0.36, 0.98, -0.14), (-0.24, 0.92, -0.30)], 0.024, "rubber", 6)
    return Warrior(CONSCRIPT, m, [], [*CONSCRIPT.pack, soldiers.POUCH, *soldiers.BELT])


def mesmer():
    """A slim hypnotist: a long coat with a very high collar, and a large disc with a spiral that turns before him."""
    m = Fine(1024, 76)
    coat = [(0.24, 0.37, 0.34, -0.03), (0.62, 0.285, 0.25, -0.02), (0.88, 0.245, 0.205, -0.01), (1.03, 0.200, 0.170, 0.0)]
    skirt(m, coat, "wine", "cloth_team", 7, 0.06)
    rings(m, [(0.97, 0.190, 0.160), (1.05, 0.185, 0.155), (1.22, 0.192, 0.172), (1.42, 0.205, 0.160), (1.52, 0.105, 0.095)], "wine", 12, [0, 1, 3, 4])
    rings(m, [(0.995, 0.232, 0.200), (1.080, 0.212, 0.180)], "cloth_team", 12)
    collar = [(1.45, 0.150, 0.125, -0.01), (1.62, 0.230, 0.185, -0.03), (1.86, 0.330, 0.240, -0.08)]
    cloth(m, around(collar, 0.85, 2 * np.pi - 0.85, 9), "wine", "cloth_team", (range(0, 3), range(0, 9, 2)))
    # Black lapels and a black hem, both with a thin line of gold.
    for _ in m.both("lapel"):
        m.sheet([[(0.012, 1.10, 0.186), (0.040, 1.10, 0.184)], [(0.015, 1.30, 0.200), (0.105, 1.34, 0.182)], [(0.040, 1.50, 0.140), (0.125, 1.47, 0.125)]], "black", False, 60)
        with m.only(1):
            m.hose([(0.042, 1.10, 0.186), (0.107, 1.34, 0.184), (0.127, 1.47, 0.127)], 0.006, "brass", 4)
    low, high = (np.array(row) for row in around(coat, 0.12, np.pi, 7, 0.06, 7)[:2])
    for side, _ in enumerate(m.both("hem")):
        m.part = 4 + 2 * side
        m.sheet([row * [1.02, 1, 1.02] for row in (low, low + (high - low) * 0.22)], "black", False, 60)
    m.part = 0
    # Smooth dark hair with a point in the front, and a small beard.
    ball(m, (0, 1.715, -0.015), (0.112, 0.105, 0.128), "hair", 12, 5, -0.15, 1.0)
    with m.only(1):
        m.solid([[(-0.03, 1.79, 0.085), (0, 1.735, 0.128), (0.03, 1.79, 0.085)], [(-0.03, 1.79, 0.085), (0.03, 1.79, 0.085), (0, 1.82, 0.03)]], "hair")
        rings(m, [(1.50, 0.0, 0.0, 0, 0.13), (1.565, 0.026, 0.02, 0, 0.115)], "hair", 6)
        for y in (1.12, 1.22, 1.32, 1.42):
            ball(m, (0.055, y, 0.168), 0.014, "brass", 5, 3)
        tyre(m, (0.042, 1.665, 0.135), (0.1, 0, 1), 0.030, 0.006, "brass", 8, 4)
    arms = [Arm("right", (-0.60, 1.42, 0.10), (0.1, 0.75, 0.7), -70, (-0.7, -1, 0)), pointing("left", (0.54, 1.44, 0.36), (0.6, 0.2, 0.7), (0.5, -1, -0.2))]
    sleeves(m, arms, "wine")
    # Bell cuffs.
    for arm in arms:
        _, joint, wrist = arm.joints
        way = unit(wrist - joint)
        m.tube(wrist - way * 0.13, wrist - way * 0.005, 0.055, "black", 8, thin=0.090)
        tyre(m, wrist - way * 0.012, way, 0.090, 0.010, "brass", 10, 4)
    # The disc on its handle. It leans back, so that one sees it from above.
    middle, way = np.array(DISC), unit(DISC_WAY)
    up = unit(np.cross(way, np.cross([0, 1, 0], way)))
    m.tube(middle - up * 0.62 - way * 0.03, middle - up * 0.05 - way * 0.03, 0.020, "brass", 6)
    m.tube(middle - way * 0.05, middle - way * 0.01, 0.060, "brass", 8)
    tyre(m, middle, way, 0.425, 0.022, "team", 20, 6)
    m.part = 9
    m.disc(middle + way * 0.012, way, 0.415, "spiral", 20)
    m.disc(middle - way * 0.012, -way, 0.415, "spiral", 20)
    with m.only(1):
        m.tube(middle, middle + way * 0.035, 0.030, "brass", 8)
    m.part = 0
    # A watch on a chain in the other hand.
    with m.only(1):
        m.hose([(0.54, 1.38, 0.38), (0.55, 1.20, 0.39), (0.57, 1.02, 0.39)], 0.006, "brass", 3)
    m.tube([0.575, 0.96, 0.375], [0.575, 0.96, 0.405], 0.062, "brass", 10)
    return Warrior(dressed(CONSCRIPT, "wine"), m, arms, [*CONSCRIPT.pack, *STEEL_HAT, soldiers.POUCH, *soldiers.BELT], dye={"trunk": (0.255, 0.048, 0.072), "legs": (0.09, 0.08, 0.08)}, drop=under_a_coat)


DISC, DISC_WAY = (-0.66, 1.92, 0.30), (-0.12, 0.42, 1.0)


MODELS = {"longshot": (longshot, "units"), "sky-trooper": (sky_trooper, "units"), "illusionist": (illusionist, "units"),
          "volt-trooper": (volt_trooper, "units"), "stoker": (stoker, "units"), "mesmer": (mesmer, "units")}
