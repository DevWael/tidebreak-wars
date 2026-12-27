"""Soldiers with special equipment. Their bodies are those of the riflemen and the conscripts, whose files are in the
repository: the rifle is taken away, the arms are bent so that the hands hold the new things, and the equipment is a Fine
model of its own. Both share one texture: the body on its left half, the equipment on its right half.

Soldiers have two levels of detail only, 2 and 3. The equipment is made as levels 1 and 3 of a Fine, so that it is round
and has all its small parts in the pictures of the menus; round things have half as many sides in the second. Their right side is at x < 0.
"""
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

import shapes
from make_models import lines, noise, smooth, unit
from pack_models import OUT, read, read_glb, save, write_glb
from shapes import Finish, Fine

LEVELS = {2: "level1", 3: "level3"}  # the levels of a soldier, and those of the equipment that go with them


# ---- Paints that keep their own colour under every coat ----

def olive(s):
    colour, bared = Finish.worn(s, np.broadcast_to(np.array([0.245, 0.265, 0.140]), s.P.shape).copy(), 0.6)
    return colour, 0.6, 0.1, 0, 0


def cream(s):
    """Marks on warheads. Yellow would turn into the colour of the side, as red does."""
    return Finish.gun(s, (0.60, 0.53, 0.36))[0], 0.6, 0.0, 0, 0


def walnut(s):
    """Oiled wood with its grain."""
    grain = noise(s.P * [1, 1, 0.14], 0.10, 35)
    return np.array([0.45, 0.275, 0.145]) * (0.62 + 0.62 * grain)[..., None] * (0.55 + 0.45 * smooth(0, 0.05, s.edge))[..., None], 0.55, 0.0, 0, 0.004 * grain


def navy(s):
    """The cloth of the riflemen."""
    return np.array([0.225, 0.275, 0.355]) * (0.8 + 0.4 * noise(s.P, 0.3, 32))[..., None], 0.95, 0.0, 0, 0


def greatcoat(s):
    return np.array([0.345, 0.335, 0.250]) * (0.8 + 0.4 * noise(s.P, 0.3, 32))[..., None], 0.95, 0.0, 0, 0


def webbing(s):
    """Straps of cloth."""
    return np.array([0.25, 0.22, 0.14]) * (0.8 + 0.4 * noise(s.P, 0.05, 34, 1))[..., None], 0.95, 0.0, 0, 0


def ears(s):
    """Soft black leather."""
    return np.array([0.060, 0.058, 0.060]) * (0.8 + 0.5 * noise(s.P, 0.12, 31))[..., None], 0.7, 0.0, 0, 0


def screen(s):
    """A lit screen: a map with a building in the middle, and lines of text beside it."""
    x, y = s.a / s.wide + 0.5, s.b / s.high
    frame = np.minimum(np.minimum(x, 1 - x) * s.wide, np.minimum(y, 1 - y) * s.high)
    inside = frame > 0.06 * s.high
    colour = np.array([0.02, 0.20, 0.26]) + 0.10 * np.maximum(lines(s.a, s.wide / 9, 0.03), lines(s.b, s.wide / 9, 0.03))[..., None] * np.array([0.3, 1, 1])
    row, far = np.floor(y * 13), np.hypot((x - 0.33) * s.wide, (y - 0.5) * s.high) / s.high
    text = (x > 0.64) & (x < 0.70 + 0.22 * ((row * 0.618) % 1)) & (y * 13 % 1 > 0.42)
    ring = (np.abs(far - 0.30) < 0.022) | (np.abs(far - 0.16) < 0.022) | (far < 0.06)
    colour = np.where((text | ring)[..., None], np.array([0.62, 1.0, 0.92]), colour)
    return np.where(inside[..., None], colour, 0.03), 0.2, 0.0, np.where(inside, 0.62, 0.0), 0


def keys(s):
    """Rows of keys, and a plate for a finger below them."""
    x, y = s.a / s.wide + 0.5, s.b / s.high
    key = (np.abs(x * 11 % 1 - 0.5) < 0.38) & (np.abs((y - 0.36) * 8 % 1 - 0.5) < 0.36) & (y > 0.36) & (y < 0.95) & (x > 0.045) & (x < 0.955)
    plate = (np.abs(x - 0.5) < 0.15) & (np.abs(y - 0.18) < 0.11)
    return np.where(key[..., None], np.array([0.30, 0.32, 0.34]), np.where(plate[..., None], 0.19, 0.085)), 0.6, 0.1, 0, 0.01 * key


def dial(s):
    """A round scale with a needle, lit a little from behind."""
    far, way = np.hypot(s.a, s.b - s.high / 2) / (s.high / 2), np.arctan2(s.b - s.high / 2, s.a)
    face = far < 0.82
    tick = (far > 0.52) & (far < 0.74) & (np.abs((way / 0.42) % 1 - 0.5) > 0.36) & (way > -0.4) | (np.abs(way - 0.9) < 0.10) & (far < 0.70)
    colour = np.where(tick[..., None], 0.05, np.array([0.93, 0.84, 0.58]))
    return np.where(face[..., None], colour, np.array([0.42, 0.31, 0.12])), 0.35, 0.2, np.where(face & ~tick, 0.16, 0.0), 0


def dish(s):
    """The hollow side of a dish: pressed ribs that run to its middle, and two rings. a goes around."""
    rib = np.abs((s.a / s.wide * 12) % 1 - 0.5) * 2
    line = np.maximum(smooth(0.80, 0.95, rib), smooth(0.05, 0.02, np.abs(s.b / s.high - 0.45)))
    return np.array([0.80, 0.82, 0.84]) * (1 - 0.45 * line)[..., None], 0.5, 0.1, 0, 0.02 * line


for _paint in (olive, cream, walnut, navy, greatcoat, webbing, ears, screen, keys, dial, dish):
    setattr(Finish, _paint.__name__, staticmethod(_paint))


# ---- The bodies ----

class Body:
    """Where things are on a body. Pieces are given by the corners of the box around them, in m."""

    def __init__(self, file, cloth, rifle, pack, right, left, pads):
        self.cloth, self.file, self.rifle, self.pack, self.right, self.left, self.pads = cloth, file, rifle, pack, right, left, pads


RIFLEMAN = Body(
    "riflemen", "navy",
    rifle=[(-.16, 1.15, 0, 0, 1.42, .62), (-.12, 1.18, .20, -.08, 1.27, .29), (-.10, 1.31, .31, -.04, 1.40, .47), (-.09, 1.08, .33, -.06, 1.23, .41),
           (-.07, 1.30, .45, -.04, 1.34, .47), (-.04, 1.06, .60, .04, 1.20, .92), (-.01, 1.04, .84, .06, 1.12, .95)],
    pack=[(-.08, 1.11, -.30, .24, 1.34, -.07), (-.07, 1.43, -.26, .22, 1.52, -.08), (-.05, 1.43, -.27, .04, 1.53, -.15), (-.05, 1.35, -.28, .21, 1.43, -.09),
          (0, 1.42, -.28, .01, 1.93, -.26), (.12, 1.43, -.19, .20, 1.53, -.08), (.13, 1.36, -.23, .17, 1.40, -.21)],
    right=dict(hand=[(-.20, 1.15, .12, -.05, 1.27, .32), (-.17, 1.22, .09, -.10, 1.26, .15)], guard=[(-.27, 1.09, .02, -.08, 1.21, .18)]),
    left=dict(hand=[(-.10, 1.12, .42, .11, 1.26, .58), (-.01, 1.12, .42, .11, 1.24, .53)], guard=[(0, 1.11, .29, .20, 1.29, .49)]),
    pads=[(-.27, 1.32, -.19, -.11, 1.52, .01), (-.28, 1.43, -.17, -.23, 1.47, -.09), (.12, 1.32, -.03, .29, 1.52, .17), (.24, 1.43, .06, .29, 1.47, .15)])
CONSCRIPT = Body(
    "conscripts", "greatcoat",
    rifle=[(-.18, 1.11, -.10, .02, 1.43, .75), (-.12, 1.26, .20, -.04, 1.39, .44), (-.09, 1.15, .35, -.05, 1.25, .44), (-.08, 1.02, .39, .07, 1.31, 1.06),
           (-.07, 1.30, .25, .01, 1.35, .29), (-.03, 1.16, .67, 0, 1.20, .70), (-.01, 1.30, .25, .02, 1.33, .28), (.05, .92, 1.04, .10, 1.03, 1.29)],
    pack=[(-.14, .93, -.28, .02, 1.18, -.21), (-.11, 1.43, -.27, -.02, 1.46, -.22), (-.10, 1.38, -.28, .25, 1.49, -.06), (-.08, 1.11, -.27, -.05, 1.44, -.23),
          (-.07, 1.37, -.28, .02, 1.49, -.15), (-.06, 1.11, -.28, .22, 1.37, -.08), (.05, 1.17, -.27, .07, 1.28, -.26), (.13, 1.37, -.19, .22, 1.49, -.06), (.15, 1.17, -.22, .17, 1.27, -.21)],
    right=dict(hand=[(-.20, 1.15, .12, -.05, 1.28, .32)], guard=[]),
    left=dict(hand=[(-.09, 1.10, .45, .11, 1.24, .61)], guard=[]),
    pads=[(-.20, 1.48, -.12, -.07, 1.51, -.02), (.08, 1.48, 0, .21, 1.51, .10)])

POUCH = (.16, 1.08, -.09, .24, 1.18, -.01)
BELT = [(-.13, 1.05, -.16, .17, 1.43, .15), (-.19, 1.32, -.01, -.14, 1.43, .08)]    # over the shoulder

# Shoulder, elbow, wrist and the middle of the hand, as the arms are in the files, and the way the rifle points.
ARMS = {"right": np.array([(-.205, 1.43, -.06), (-.250, 1.11, -.04), (-.150, 1.20, .15), (-.120, 1.21, .22)]),
        "left": np.array([(.190, 1.42, .04), (.185, 1.28, .24), (.095, 1.20, .42), (.005, 1.19, .50)])}
RIFLE = (.13, -.295, .83)


def pieces(place, faces):
    """The number of the connected piece that each triangle belongs to."""
    _, same = np.unique(np.round(place, 4), axis=0, return_inverse=True)
    corners = same.reshape(-1)[faces]
    group = np.arange(corners.max() + 1)
    while True:
        before, low = group.copy(), group[corners].min(1)
        for side in range(3):
            np.minimum.at(group, corners[:, side], low)
        group = group[group]
        if (group == before).all():
            return np.unique(group[corners[:, 0]], return_inverse=True)[1]


def frame(forward, roll=0.0):
    """The three directions of a thing that points forward, leaned to the side by roll."""
    forward = unit(forward)
    side = unit(np.cross([0, 1, 0], forward))
    up = np.cross(forward, side)
    c, s = np.cos(roll), np.sin(roll)
    return np.stack([side * c + up * s, up * c - side * s, forward], 1)


def swing(a, b, long):
    """Turns the direction a into b on the shortest way, and makes everything along it so many times longer."""
    a, b = unit(a), unit(b)
    v, c = np.cross(a, b), a @ b
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return (np.eye(3) + k + k @ k / (1 + c)) @ (np.eye(3) + (long - 1) * np.outer(a, a))


def beside(points, a, b):
    """How far points are from a line between two places, and where along it."""
    t = ((points - a) @ (b - a) / ((b - a) @ (b - a))).clip(0, 1)
    return np.linalg.norm(points - a - t[:, None] * (b - a), axis=1), t


def seen(mesh):
    """Leaves out what is always hidden, such as the back of the coat under a pack. The legs move, so they hide nothing and stay."""
    place, faces = mesh[0], mesh[4].reshape(-1, 3)
    fixed = mesh[3][faces[:, 0], 0] < 4
    corners = place[faces[fixed]]
    ways = np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0])
    ways /= np.maximum(1e-12, np.linalg.norm(ways, axis=1, keepdims=True))
    shares = np.array([(1, 1, 1), (8, 1, 1), (1, 8, 1), (1, 1, 8), (4, 4, 1), (1, 4, 4), (4, 1, 4)], float)
    spots = np.einsum("sc,fcx->sfx", shares / shares.sum(1, keepdims=True), corners)
    light = shapes.sky(spots.reshape(-1, 3), np.tile(ways, (len(shares), 1)), corners, False, 3.0, 128).reshape(len(shares), -1).max(0)
    stays = np.ones(len(faces), bool)
    stays[fixed] = light > 0.004
    used, index = np.unique(faces[stays], return_inverse=True)
    return [a[used] for a in mesh[:4]] + [index.reshape(-1)]


class Arm:
    """An arm that reaches for a place. forward, roll: how the hand lies, as if the rifle pointed there. elbow: where the elbow is pushed to."""

    def __init__(self, side, hand, forward=(0, 0, 1), roll=0, elbow=(0, -1, 0)):
        self.old = shoulder, bend, wrist, palm = ARMS[side]
        self.side = side
        turned = frame(forward, np.radians(roll)) @ frame(RIFLE).T
        hand = np.array(hand, float)
        reach = hand + turned @ (wrist - palm)
        upper, lower = np.linalg.norm(bend - shoulder), np.linalg.norm(wrist - bend)
        far = np.linalg.norm(reach - shoulder)
        longer = max(1, far / (upper + lower) * 1.01)
        upper, lower, way = upper * longer, lower * longer, (reach - shoulder) / far
        along = (far ** 2 + upper ** 2 - lower ** 2) / (2 * far)
        push = np.array(elbow, float)
        joint = shoulder + way * along + unit(push - way * (push @ way)) * np.sqrt(max(0, upper ** 2 - along ** 2))
        self.joints = shoulder, joint, reach
        # Each bone: how it turns, a place on it before, and the same place afterwards.
        self.bones = [(np.eye(3), shoulder, shoulder), (swing(bend - shoulder, joint - shoulder, longer), shoulder, shoulder),
                      (swing(wrist - bend, reach - joint, longer), bend, joint), (turned, palm, hand)]

    def move(self, place, normal, weights):
        """weights: for each point, how much it follows the trunk, the upper arm, the forearm and the hand."""
        moved = sum(w[:, None] * ((place - a) @ turn.T + b) for w, (turn, a, b) in zip(weights.T, self.bones))
        ways = sum(w[:, None] * (normal @ turn.T) for w, (turn, _, _) in zip(weights.T, self.bones))
        return moved, ways / np.maximum(1e-9, np.linalg.norm(ways, axis=1, keepdims=True))

    def sleeve(self, place):
        """The weights for the points of the coat, which is one piece with both sleeves."""
        shoulder, bend, wrist, palm = self.old
        (upper, t), (lower, _) = beside(place, shoulder, bend), beside(place, bend, palm)
        trunk = (np.hypot(place[:, 0] / 0.165, (place[:, 2] + 0.01) / 0.125) - 1) * 0.14
        on = smooth(-0.035, 0.035, trunk - (np.minimum(upper, lower) - 0.075)) * smooth(0.17, 0.12, np.minimum(upper, lower)) * (place[:, 0] * np.sign(shoulder[0]) > -0.10)
        low = smooth(-0.05, 0.05, upper - lower)
        high = on * (1 - low) * smooth(-0.10, 0.45, t)
        cuff = on * low * smooth(0, 0.05, (place - wrist) @ unit(palm - wrist))
        return np.stack([1 - on * low - high, high, on * low - cuff, cuff], 1)


class Soldier:
    """A body, what is taken from it, how its arms are held, and its equipment."""

    def __init__(self, body, gear, arms, without=()):
        self.body, self.gear, self.arms, self.without = body, gear, arms, without
        # The coats have holes where the rifle and the pack hid them, and tear where an arm moves far. A lining closes them.
        around = lambda y, wide, deep: [(wide * np.cos(t), y, -0.01 - deep * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 10, endpoint=False)]
        gear.sheet([around(1.02, 0.142, 0.100), around(1.20, 0.152, 0.110), around(1.40, 0.155, 0.112), around(1.49, 0.10, 0.07)], body.cloth, True, 70)
        for arm in arms:
            gear.hose(arm.joints, 0.047, body.cloth, 6)

    def level(self, gltf, blob, mesh):
        at = mesh["primitives"][0]["attributes"]
        place, normal, uv, extra = (read(gltf, blob, at[a]).astype(float) for a in ("POSITION", "NORMAL", "TEXCOORD_0", "TEXCOORD_1"))
        faces = read(gltf, blob, mesh["primitives"][0]["indices"]).reshape(-1, 3).astype(int)
        piece, before = pieces(place, faces), place.copy()
        boxes = [np.concatenate([place[faces[piece == n]].min((0, 1)), place[faces[piece == n]].max((0, 1))]) for n in range(piece.max() + 1)]
        find = lambda wanted: [n for n, box in enumerate(boxes) if any(np.abs(box - w).max() < 0.04 for w in wanted)]
        points = lambda numbers: np.unique(faces[np.isin(piece, numbers)])
        gone = find([*self.body.rifle, *self.without])
        coat = points([max(range(len(boxes)), key=lambda n: (boxes[n][3] - boxes[n][0]) * (boxes[n][1] > 0.95))])
        for arm in self.arms:
            held = getattr(self.body, arm.side)
            groups = [(coat, arm.sleeve(place[coat]))]
            pads = [p for p in self.body.pads if p[0] * arm.old[0][0] > 0]
            for wanted, weights in ((held["hand"], (0, 0, 0, 1)), (held["guard"], (0, 0, 1, 0)), (pads, (0.6, 0.4, 0, 0))):
                which = points(find(wanted))
                groups.append((which, np.tile(np.array(weights, float), (len(which), 1))))
            for which, weights in groups:
                place[which], normal[which] = arm.move(place[which], normal[which], weights)
        # Between a sleeve and the coat some triangles only close a gap that is now wide open.
        long = lambda at: np.linalg.norm(at[faces] - at[np.roll(faces, 1, 1)], axis=2).max(1)
        torn = (long(place) > 0.07) & (long(place) > 1.4 * long(before))
        faces = faces[~np.isin(piece, gone) & ~torn]
        used, index = np.unique(faces, return_inverse=True)
        return [place[used], normal[used], uv[used], extra[used], index.reshape(-1)]

    def build(self, out, quick=False):
        """Writes the files of the game: body and equipment as one mesh with one texture."""
        units = OUT / "units"
        with tempfile.TemporaryDirectory() as folder:
            gear = Path(folder) / "equipment"
            shapes.build(self.gear, gear, False, 3.0, quick)
            for kind in ("colour", "detail"):
                left, right = (Image.open(p.with_name(f"{p.name}_{kind}.webp")).convert("RGBA") for p in (units / self.body.file, gear))
                # Only a quick one has another size. Anything smoother would lose the colours where the glow is 0.
                right = right.resize(left.size, Image.NEAREST) if right.size != left.size else right
                save(out.with_name(f"{out.name}_{kind}.webp"), np.hstack([np.asarray(left), np.asarray(right)]), 95 if kind == "detail" else 90)
            added, more = read_glb(gear.with_suffix(".glb"))
        gltf, blob = read_glb(units / f"{self.body.file}.glb")
        levels = []
        for number, name in LEVELS.items():
            body = self.level(gltf, blob, next(m for m in gltf["meshes"] if m["name"] == f"level{number}"))
            mesh = next(m for m in added["meshes"] if m["name"] == name)["primitives"][0]
            extra = [read(added, more, mesh["attributes"][a]).astype(float) for a in ("POSITION", "NORMAL", "TEXCOORD_0", "TEXCOORD_1")]
            extra.append(read(added, more, mesh["indices"]).reshape(-1).astype(int) + len(body[0]))
            for half, part in enumerate((body, extra)):
                part[2] = part[2] * [0.5, 1] + [0.5 * half, 0]
            joined = seen([np.concatenate(pair) for pair in zip(body, extra)])
            levels.append((number, [a.astype("<f4") for a in joined[:4]] + [joined[4].astype("<u4")]))
        write_glb(out.with_suffix(".glb"), levels, True)
        print(f"{out.name}: triangles " + ", ".join(str(len(mesh[4]) // 3) for _, mesh in levels))


# ---- The equipment ----

def turned(m, profile, material, sides=12, x=0.0, y=0.0, far=None):
    """A round thing along z: profile is [(z, radius), ...] from the back to the front, and may go back inside of itself. far: the rings that are left from far away."""
    angles = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    grid = [[(x + max(r, 1e-4) * np.cos(t), y + max(r, 1e-4) * np.sin(t), z) for t in angles] for z, r in profile]
    m.sheet(grid, material, True, 50, coarse=(far or range(len(profile)), range(0, sides + 1, 2)))


def missile_team():
    """NATO: a guided missile in a thick tube with fat ends and a large sight, and a second missile across the back."""
    m = Fine(1024, 51)
    m.place(-0.245, 1.605, 0, tilt=-0.05)
    turned(m, [(-0.50, 0.074), (0.60, 0.074)], "pale", 14)
    turned(m, [(-0.66, 0.080), (-0.68, 0.100), (-0.66, 0.112), (-0.54, 0.112), (-0.49, 0.076)], "gun", 14, far=[0, 2, 3, 4])
    turned(m, [(0.55, 0.074), (0.60, 0.112), (0.76, 0.112), (0.78, 0.100), (0.775, 0.082)], "gun", 14, far=[0, 1, 2, 4])
    turned(m, [(0.36, 0.082), (0.54, 0.082)], "team", 14)
    turned(m, [(0.775, 0.082), (0.70, 0.080)], "dark", 14)
    turned(m, [(-0.60, 0.078), (-0.66, 0.080)], "dark", 14)
    for z, way, paint in ((0.70, 1, "lens"), (-0.60, -1, "dark")):
        m.disc([0, 0, z], [0, 0, way], 0.081, paint, 14)
    with m.only(1):
        turned(m, [(0.36, 0.074), (0.36, 0.082)], "dark", 14)
        turned(m, [(0.54, 0.082), (0.54, 0.074)], "dark", 14)
        for z in (-0.30, -0.02):
            turned(m, [(z - 0.02, 0.079), (z + 0.02, 0.079)], "dark", 14)
        # The rest on the shoulder, the grip with its trigger, and the handle in front.
        m.box([0.0, -0.085, -0.06], [0.10, 0.05, 0.20], "rubber", bottom=True)
        m.box([0.0, -0.155, 0.235], [0.042, 0.13, 0.055], "dark", bottom=True, taper=(1, 1.25))
        m.box([0.0, -0.082, 0.26], [0.05, 0.03, 0.16], "gun", bottom=True)
    # The sight in front of the eye.
    m.box([0.125, 0.075, 0.33], [0.135, 0.165, 0.20], "shadow", bottom=True, bevel=0.012)
    with m.only(1):
        m.box([0.06, 0.03, 0.33], [0.05, 0.06, 0.12], "gun", bottom=True)
        m.box([0.125, 0.165, 0.33], [0.10, 0.020, 0.13], "team", bevel=0.006)
        turned(m, [(0.43, 0.056), (0.475, 0.060), (0.475, 0.048), (0.45, 0.046)], "dark", 10, 0.125, 0.09)
        turned(m, [(0.19, 0.036), (0.19, 0.050), (0.235, 0.042)], "rubber", 8, 0.115, 0.085)
        m.box([0.125, 0.012, 0.445], [0.09, 0.03, 0.02], "lens", bottom=True)
    m.disc([0.125, 0.09, 0.452], [0, 0, 1], 0.047, "lens", 10)
    # The second missile, over the backpack.
    m.place()
    m.box([0.03, 1.21, -0.215], [0.31, 0.28, 0.17], "pale", bottom=True, bevel=0.022)
    with m.only(1):
        m.box([0.03, 1.13, -0.312], [0.25, 0.12, 0.04], "shadow", bottom=True)
    a, b = np.array([-0.21, 1.02, -0.37]), np.array([0.27, 1.60, -0.35])
    way = unit(b - a)
    long = np.linalg.norm(b - a)
    with m.same("spare"):
        m.tube(a, b, 0.068, "pale", 10, ends=False)
    for end, out in ((a, -way), (b, way)):
        with m.same("spare end"):
            m.tube(end - out * 0.10, end + out * 0.03, 0.092, "gun", 12)
            with m.only(1):
                m.tube(end + out * 0.03, end + out * 0.045, 0.06, "dark", 8)
    m.tube(a + way * long * 0.42, a + way * long * 0.58, 0.074, "team", 10, ends=False)
    with m.only(1):
        for t in (0.27, 0.73):
            p = a + way * long * t
            m.tube(p - way * 0.022, p + way * 0.022, 0.077, "webbing", 10, ends=False)
            m.box(p + [0, 0, 0.06], [0.05, 0.05, 0.10], "webbing", bottom=True)
    arms = [Arm("right", (-0.245, 1.475, 0.245), (0, 0.05, 1), 0, (-0.8, -1, 0)), Arm("left", (-0.215, 1.535, 0.42), (0, 0.05, 1), 0, (0.6, -1, 0.1))]
    return Soldier(RIFLEMAN, m, arms, RIFLEMAN.pack[:1])


def rocket(m, base, way, size, sides=10):
    """The warhead of a rocket: a stem, a fat body and a long point. With few sides it is one in a bag, and simpler."""
    base, way = np.asarray(base, float), unit(way)
    side = unit(np.cross(way, [0.3, 0, 1]))
    other = np.cross(way, side)
    ring = lambda z, r, n: [base + way * z * size + max(r, 1e-4) * size * (side * np.cos(t) + other * np.sin(t)) for t in np.linspace(0, 2 * np.pi, n, endpoint=False)]
    body = [(0, 0.040), (0.08, 0.044), (0.20, 0.108), (0.30, 0.112), (0.44, 0.070), (0.56, 0.026), (0.62, 0)]
    if sides < 9:
        body = body[1:4] + body[5:]
    rows = range(len(body)) if sides < 9 else (0, 2, 3, 5, 6)
    m.sheet([ring(z, r, sides) for z, r in body], "olive", True, 35, coarse=(rows, range(0, sides + 1, 2) if sides > 9 else range(sides + 1)))
    with m.only(1):
        m.sheet([ring(z, r, sides) for z, r in ((0.262, 0.1155), (0.295, 0.1165))], "cream", True, 35)
        m.sheet([ring(z, r, sides) for z, r in ((0.525, 0.043), (0.635, 0))], "brass", True, 60)


def grenadiers():
    """Soviet: a thin rocket launcher with a wooden guard, a bell at its back and a fat pointed rocket in front, and more rockets in a bag."""
    m = Fine(1024, 52)
    tilt = 0.10
    m.place(-0.215, 1.575, 0, tilt=-tilt)
    turned(m, [(-0.50, 0.036), (0.48, 0.036)], "gun", 12)
    turned(m, [(-0.70, 0.092), (-0.66, 0.088), (-0.52, 0.048), (-0.46, 0.036)], "gun", 12, far=[0, 2, 3])
    turned(m, [(-0.20, 0.040), (-0.18, 0.058), (0.13, 0.060), (0.15, 0.040)], "walnut", 12)
    with m.only(1):
        turned(m, [(-0.52, 0.036), (-0.70, 0.080), (-0.70, 0.092)], "dark", 12)
        turned(m, [(0.455, 0.036), (0.46, 0.046), (0.49, 0.046)], "steel", 10)
        for z in (-0.13, 0.08):
            turned(m, [(z - 0.014, 0.063), (z + 0.014, 0.063)], "steel", 12)
        # Two grips, the trigger, the sight on its arm and the irons.
        m.box([0, -0.105, 0.225], [0.036, 0.14, 0.050], "walnut", bottom=True, taper=(1, 1.2))
        m.box([0, -0.045, 0.235], [0.034, 0.03, 0.13], "gun", bottom=True)
        m.box([0, -0.10, 0.385], [0.036, 0.13, 0.046], "walnut", bottom=True)
        m.box([0.055, 0.055, 0.21], [0.05, 0.06, 0.05], "gun", bottom=True)
        turned(m, [(0.12, 0.030), (0.13, 0.022), (0.27, 0.022), (0.30, 0.034), (0.34, 0.034)], "dark", 8, 0.075, 0.095)
        m.disc([0.075, 0.095, 0.341], [0, 0, 1], 0.033, "lens", 8)
        m.disc([0.075, 0.095, 0.119], [0, 0, -1], 0.029, "rubber", 8)
        m.box([0, 0.06, 0.43], [0.012, 0.06, 0.02], "gun")
    m.place()
    ahead = np.array([0, np.sin(tilt), np.cos(tilt)])
    rocket(m, np.array([-0.215, 1.575, 0]) + ahead * 0.47, ahead, 1.12, 12)
    # The bag with three more rockets.
    m.box([0.03, 1.17, -0.255], [0.34, 0.44, 0.19], "canvas", bottom=True, taper=(1.04, 1.0))
    with m.only(1):
        m.box([0.03, 1.365, -0.255], [0.385, 0.06, 0.225], "webbing", bottom=True)
        m.box([0.03, 1.12, -0.365], [0.23, 0.20, 0.05], "canvas", bottom=True)
        for x in (-0.085, 0.145):
            m.box([x, 1.18, -0.353], [0.028, 0.38, 0.012], "webbing")
    m.box([0.03, 1.215, -0.372], [0.25, 0.08, 0.055], "team", bottom=True)
    for x, z, lean in ((-0.060, -0.260, -0.03), (0.045, -0.280, 0.03), (0.150, -0.250, 0.12)):
        rocket(m, [x, 1.34, z], [lean, 1, -0.10], 0.86, 6)
    arms = [Arm("right", (-0.215, 1.49, 0.235), (0, tilt, 1), 0, (-0.8, -1, 0)), Arm("left", (-0.200, 1.515, 0.385), (0, tilt, 1), 0, (0.6, -1, 0.1))]
    return Soldier(CONSCRIPT, m, arms, [*CONSCRIPT.pack, POUCH])


def headphones(m, wide, y, over, z=0.0, size=0.062):
    """Two cups and the band over the helmet. over: the way of the band as [(x, y), ...], from the left cup to the top."""
    for _ in m.both("cup"):
        m.tube([wide - 0.035, y, z], [wide + 0.012, y, z], size, "ears", 8, False)
        with m.only(1):
            m.tube([wide + 0.012, y, z], [wide + 0.035, y, z], size * 0.92, "gun", 8, thin=size * 0.70)
    arc = [(a, b, z) for a, b in over] + [(-a, b, z) for a, b in over[-2::-1]]
    across = lambda points: [[(p[0], p[1], p[2] + 0.022), (p[0], p[1], p[2] - 0.022)] for p in points]
    m.sheet(across(arc), "ears", False, 60, coarse=(range(0, 9, 2), range(2)))
    with m.only(1):
        m.sheet(across(arc[::-1]), "ears", False, 60)


def hacker():
    """NATO: an open computer on a tray before his chest, a headset, and a pack with a small dish and an aerial."""
    m = Fine(1024, 53)
    # The computer. Its lid leans back, so that the screen is seen from behind and from above.
    m.place(0.0, 1.135, 0.36, tilt=0.12)
    m.box([0, 0, 0], [0.44, 0.045, 0.28], "gun", top="keys", bottom=True)
    with m.only(1):
        m.box([0, -0.034, 0], [0.38, 0.03, 0.22], "webbing", bottom=True)
        for x in (-0.215, 0.215):
            for z in (-0.135, 0.135):
                m.box([x, 0.002, z], [0.05, 0.056, 0.05], "rubber", bottom=True)
        for x in (-0.14, 0.14):
            m.tube([x - 0.04, 0.03, 0.148], [x + 0.04, 0.03, 0.148], 0.018, "dark", 6)
    lean = 0.62
    m.place(0.0, 1.135 + 0.012, 0.36 + 0.150, tilt=0.12 + lean)
    m.box([0, 0.165, 0], [0.44, 0.31, 0.030], "gun", bottom=True)
    m.face([(0.20, 0.03, -0.0165), (-0.20, 0.03, -0.0165), (-0.20, 0.30, -0.0165), (0.20, 0.30, -0.0165)], "screen")
    m.box([0, 0.165, 0.021], [0.30, 0.19, 0.016], "team", bevel=0.005)
    with m.only(1):
        for x in (-0.215, 0.215):
            m.box([x, 0.305, 0], [0.05, 0.05, 0.042], "rubber", bottom=True)
    m.place()
    for _ in m.both("strap"):
        m.hose([(0.20, 1.15, 0.27), (0.155, 1.33, 0.175), (0.125, 1.47, 0.09), (0.115, 1.535, 0.0), (0.12, 1.47, -0.15)], 0.013, "webbing", 4)
    headphones(m, 0.158, 1.675, [(0.172, 1.71), (0.150, 1.777), (0.107, 1.831), (0.055, 1.858), (0, 1.867)])
    with m.only(1):
        m.hose([(0.17, 1.66, 0.03), (0.15, 1.60, 0.12), (0.06, 1.585, 0.185)], 0.007, "dark", 4)
        m.box([0.05, 1.585, 0.187], [0.035, 0.024, 0.024], "ears", bottom=True)
    # The pack.
    m.box([0.0, 1.27, -0.26], [0.36, 0.46, 0.20], "pale", bottom=True, bevel=0.022)
    with m.only(1):
        m.box([0.0, 1.13, -0.375], [0.28, 0.13, 0.05], "shadow", bottom=True, bevel=0.012)
        m.face([(0.07, 1.36, -0.3885), (-0.07, 1.36, -0.3885), (-0.07, 1.42, -0.3885), (0.07, 1.42, -0.3885)], "grille")
        for _ in m.both("pouch"):
            m.box([0.20, 1.17, -0.26], [0.05, 0.22, 0.15], "shadow", bottom=True, bevel=0.012)
        m.hose([(-0.07, 1.50, -0.27), (-0.07, 1.545, -0.27), (0.03, 1.545, -0.27), (0.03, 1.50, -0.27)], 0.011, "dark", 4)
    m.box([0.0, 1.345, -0.372], [0.26, 0.20, 0.03], "team", bottom=True, bevel=0.008)
    # The aerial.
    m.tube([0.145, 1.50, -0.30], [0.145, 1.60, -0.305], 0.017, "dark", 5)
    m.tube([0.145, 1.60, -0.305], [0.165, 2.55, -0.36], 0.0085, "gun", 4, thin=0.006)
    # The dish on its mast.
    m.tube([-0.10, 1.48, -0.28], [-0.10, 1.98, -0.28], 0.020, "gun", 6)
    m.tube([-0.10, 1.50, -0.28], [-0.10, 1.62, -0.28], 0.030, "dark", 6)
    up = 0.62
    m.place(-0.10, 2.04, -0.26, tilt=-up)
    bowl = lambda k: (0.115 * k ** 2, 0.265 * k)
    steps = (0.12, 0.45, 0.75, 1.0)
    turned(m, [(z - 0.012, r) for z, r in map(bowl, steps)], "pale", 16, far=[0, 2, 3])
    turned(m, [bowl(k) for k in steps[::-1]], "dish", 16, far=[0, 1, 3])
    turned(m, [(0.100, 0.265), (0.106, 0.278), (0.120, 0.278), (0.115, 0.262)], "team", 16, far=[0, 2, 3])
    turned(m, [(0.24, 0.012), (0.245, 0.034), (0.285, 0.030), (0.29, 0.0)], "dark", 8)
    m.box([0, 0, -0.03], [0.07, 0.09, 0.06], "gun", bottom=True)
    for t in np.radians([90, 210, 330]):
        c, s = np.cos(t), np.sin(t)
        m.tube([0.20 * c, 0.20 * s, 0.065], [0.02 * c, 0.02 * s, 0.25], 0.007, "gun", 3, False, ends=False)
    m.place()
    arms = [Arm("right", (-0.105, 1.215, 0.33), (0.45, -0.25, 1), -60, (-1, -0.6, -0.3)), Arm("left", (0.215, 1.115, 0.36), (0, -0.12, 1), 0, (1, -0.7, -0.3))]
    return Soldier(RIFLEMAN, m, arms, RIFLEMAN.pack)


def hoop(m, centre, radius, thick, angle, material, sides=24):
    """A ring that stands upright, turned around its mast."""
    side = np.array([np.cos(angle), 0, -np.sin(angle)])
    out = np.array([np.sin(angle), 0, np.cos(angle)])
    corners = np.linspace(0, 2 * np.pi, 4 if thick > 0.02 else 3, endpoint=False) + np.pi / 4
    rows = []
    for t in np.linspace(0, 2 * np.pi, sides + 1):
        ray = side * np.sin(t) - np.array([0, 1.0, 0]) * np.cos(t)
        rows.append([np.asarray(centre) + ray * (radius + thick * np.cos(k)) + out * thick * np.sin(k) for k in corners[::-1]])
    m.sheet(rows, material, True, 100, coarse=(range(0, sides + 1, 2), range(len(corners) + 1)))


def cracker():
    """Soviet: a field radio in a wooden case before his chest, headphones over the helmet, and a large loop aerial on his back."""
    m = Fine(1024, 54)
    # The case, open at the top: its panel leans towards him.
    x, y0, y1, y2, z0, z1 = 0.225, 1.02, 1.19, 1.29, 0.235, 0.455
    m.solid([[(-x, y0, z1), (x, y0, z1), (x, y2, z1), (-x, y2, z1)], [(x, y0, z0), (-x, y0, z0), (-x, y1, z0), (x, y1, z0)],
             [(x, y0, z1), (x, y0, z0), (x, y1, z0), (x, y2, z1)], [(-x, y0, z0), (-x, y0, z1), (-x, y2, z1), (-x, y1, z0)],
             [(-x, y2, z1), (x, y2, z1), (x, y1, z0), (-x, y1, z0)], [(-x, y0, z0), (x, y0, z0), (x, y0, z1), (-x, y0, z1)]], "walnut", bevel=0.010)
    slope = np.arctan2(y2 - y1, z1 - z0)
    m.place(0, (y1 + y2) / 2, (z0 + z1) / 2, tilt=-slope)
    m.box([0, 0.006, 0], [0.40, 0.014, 0.205], "gun")
    for n in (-1, 1):
        m.disc([n * 0.125, 0.016, 0.035], [0, 1, 0], 0.052, "dial", 10)
    with m.only(1):
        m.lathe([0, 0.012, 0.035], [(0.040, 0), (0.036, 0.028)], "ears", 8, cap="steel")
        for n in (-0.14, -0.05, 0.05, 0.14):
            m.lathe([n, 0.012, -0.055], [(0.016, 0), (0.013, 0.022)], "brass", 6, cap="brass")
    m.place()
    # The front: a loudspeaker, a scale, corners of brass and a handle on each side.
    with m.only(1):
        turned(m, [(z1, 0.090), (z1 + 0.012, 0.076)], "brass", 12, -0.10, 1.155)
        turned(m, [(z1, 0.070), (z1 + 0.014, 0.058)], "gun", 12, 0.105, 1.18)
        for n in (0.06, 0.15):
            turned(m, [(z1, 0.022), (z1 + 0.030, 0.0)], "brass", 6, n, 1.075)
        for _ in m.both("corner"):
            for y in (y0 + 0.022, y2 - 0.022):
                m.box([x - 0.018, y, z1 - 0.018], [0.046, 0.054, 0.046], "brass", bottom=y < 1.1, skip="xzY" if y < 1.1 else "xz")
    m.disc([-0.10, 1.155, z1 + 0.004], [0, 0, 1], 0.080, "mesh", 12)
    m.disc([0.105, 1.18, z1 + 0.010], [0, 0, 1], 0.062, "dial", 12)
    for _ in m.both("strap"):
        m.hose([(x + 0.004, 1.20, 0.33), (0.17, 1.36, 0.19), (0.115, 1.485, 0.10), (0.09, 1.545, -0.02), (0.10, 1.47, -0.16)], 0.014, "webbing", 4)
    headphones(m, 0.135, 1.655, [(0.160, 1.66), (0.200, 1.725), (0.155, 1.805), (0.085, 1.872), (0, 1.900)], 0.0, 0.066)
    with m.only(1):
        m.hose([(0.15, 1.60, 0.0), (0.20, 1.48, 0.13), (0.21, 1.33, 0.27), (0.17, 1.27, 0.40)], 0.007, "ears", 4)
    # The set on his back that the aerial belongs to.
    m.box([0.0, 1.27, -0.245], [0.36, 0.42, 0.20], "olive", bottom=True, bevel=0.018)
    m.box([0.0, 1.49, -0.255], [0.38, 0.035, 0.20], "walnut", bottom=True)
    m.box([0.0, 1.30, -0.352], [0.24, 0.20, 0.022], "team", bottom=True)
    with m.only(1):
        for n in (-0.15, 0.15):
            m.box([n, 1.27, -0.35], [0.026, 0.42, 0.014], "webbing")
        m.box([0.0, 1.13, -0.355], [0.20, 0.06, 0.022], "grille")
    # Two loops on one mast, a large one across and a smaller one along.
    mast, middle = -0.26, 2.09
    m.tube([0, 1.50, mast], [0, 1.60, mast], 0.034, "ears", 6, thin=0.026)
    m.tube([0, 1.60, mast], [0, middle + 0.36, mast], 0.016, "gun", 6)
    m.tube([-0.36, middle, mast], [0.36, middle, mast], 0.014, "team", 5)
    hoop(m, [0, middle, mast], 0.37, 0.021, 0.0, "brass", 20)
    with m.only(1):
        hoop(m, [0, middle, mast], 0.31, 0.007, 0.0, "steel", 12)
        m.tube([0, middle, mast - 0.23], [0, middle, mast + 0.23], 0.012, "team", 5)
        m.box([0, middle, mast], [0.075, 0.075, 0.075], "gun")
    hoop(m, [0, middle, mast], 0.24, 0.016, np.pi / 2, "brass", 14)
    arms = [Arm("right", (-0.13, 1.315, 0.33), (0.35, -0.05, 1), -45, (-1, -0.5, -0.3)), Arm("left", (0.235, 1.085, 0.35), (0, -0.05, 1), 0, (1, -0.7, -0.3))]
    return Soldier(CONSCRIPT, m, arms, [*CONSCRIPT.pack, POUCH, *BELT])


MODELS = {"missile-team": (missile_team, "units"), "grenadiers": (grenadiers, "units"), "hacker": (hacker, "units"), "cracker": (cracker, "units")}
