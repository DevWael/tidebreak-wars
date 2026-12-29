"""A person from the forms: skin, hair and clothes together, turned as they hold themselves, in the light of the studio."""
import math
import os

import numpy as np
import hair as H
import stage
from head import Head
from sculpt import ask, ball, mesh, slope, soft, step, turn
from stage import linear

QUICK = os.environ.get("QUICK", "") != ""


CAMERA = ((0, 168, -6.0), (0, 0, -10.2), 128)


def area(spots, part):
    """The part of the picture that changes: its middle, and half of its width and height."""
    l, r, m, c = (np.array(spots[k]) for k in ("left", "right", "mouth", "chin"))
    if part == "eyes":
        return *((l + r) / 2), abs(r - l)[0] * 1.05, abs(r - l)[0] * 0.36
    if part == "mouth":
        return *((m + c) / 2 + np.array([0, -0.004])), abs(r - l)[0] * 0.98, (c - m)[1] * 1.45
    low = (l + r + m)[1] / 3 + 0.44     # up to above the edge of the picture, or the calm hat shows over the one that hangs
    return (l + r + m)[0] / 3, (low - 0.2) / 2, 0.44, (low + 0.2) / 2


def mix(a, b, t):
    t = np.asarray(t)[..., None]
    return a * (1 - t) + b * t


def noise(p, size, seed=0.0):
    """A cheap soft pattern in space, about -1 to 1."""
    q = p / size
    a = np.sin(q[:, 0] * 1.7 + 1.3 * np.sin(q[:, 1] * 1.1 + seed) + seed) + np.sin(q[:, 1] * 1.9 + 1.7 * np.sin(q[:, 2] * 1.3 + seed * 2)) + np.sin(q[:, 2] * 2.1 + 1.5 * np.sin(q[:, 0] * 0.9 - seed))
    return a / 3


class Bust:
    def __init__(self, size, samples, face, pose=(0, 0, 0), seed=1, mood="calm", nod=1.0, body=0, sink=1.5):
        stage.begin(*size, samples, 7)
        self.body, self.sink, self.stars = turn("z", -body), sink, []        # body: how far the shoulders are turned; sink: how deep the head sits
        self.seen = np.array(CAMERA[0], float) @ self.body
        self.rng = np.random.default_rng(seed)
        # glad people lift their head, beaten ones let it hang
        more = {"content": (0, -5, 4 if pose[2] >= 0 else -4), "beaten": (4 if pose[0] < 0 else -4, 10, 2)}.get(mood.split("-")[0], (0, 0, 0))
        yaw, pitch, roll = (a + nod * b for a, b in zip(pose, more))
        self.turned = turn("z", -yaw) @ turn("x", -pitch) @ turn("f", roll)
        self.pivot = np.array([0, -2.6, -11.5], np.float32)
        # they look at whoever looks at them; "look" says how far beside
        eye = (self.seen - np.array([0, 5, 0])) @ self.turned
        off = face.get("look", (0, 0))
        face = {**face, "look": (np.degrees(np.arctan2(eye[0], eye[1])) + off[0], np.degrees(np.arctan2(eye[2], np.hypot(eye[0], eye[1]))) + off[1])}
        self.head = Head(**face)
        self.fine = 0.17 if QUICK else 0.10
        self.many = (0.45 if QUICK else 1.0) 

    # ---- Turning ----

    def move(self, p, w=1.0):
        p = np.asarray(p, np.float32)
        q = (p - self.pivot) @ self.turned.T + self.pivot
        w = np.asarray(w, np.float32)
        q = q - np.array([0, 0, self.sink], np.float32)
        return p + (q - p) * (w[..., None] if w.ndim else w)

    # ---- Skin ----

    def skin(self, colour, lips, red="#b0503a", much=0.35, shade=None, shaded="#5a5560", spots=0.0, under=0.25, rough=0.46, lid=None, scalps=None, scalpcolour="#1a1412", extra=None, deep=0.0):
        h = self.head
        low = -26 if not QUICK else -24
        v, f, n = mesh(h.skin, (-11.5, -12, low), (11.5, 14.5, 13.5), self.fine)
        self.verts, self.faces, self.normals = v, f, n
        c = np.ones((len(v), 3)) * linear(colour)
        a = np.stack([np.abs(v[:, 0]), v[:, 1], v[:, 2]], -1)
        c = c * (1 + 0.07 * noise(v, 1.6, 1.0) + 0.05 * noise(v, 0.55, 4.0))[:, None]
        warm = 0.9 * soft(a, (4.1, 7.0, -3.2), (2.2, 3, 1.7)) + 0.9 * soft(a, (0, 11, -4.2), (1.3, 2.0, 1.1)) + 0.7 * step(7.2, 8.4, a[:, 0]) + 0.4 * soft(a, (0, 9, -9.8), (1.6, 2, 1.0))
        warm = np.clip(warm * (1 + 0.35 * noise(v, 0.7, 2.0)), 0, 1)
        c = mix(c, c * linear(red) / linear(red).max() * 1.25, much * 1.15 * warm)
        bag = soft(a, (h.eye[0] - 0.2, 8.0, -1.35), (1.7, 1.6, 0.55)) + 0.8 * soft(a, (h.eye[0] - 1.5, 8.2, -0.2), (0.6, 1.5, 0.9))
        c = mix(c, c * np.array([0.62, 0.48, 0.50]), np.clip(under * 1.5 * bag, 0, 1))
        if shade is not None:
            c = mix(c, linear(shaded) * 0.5 + c * 0.5 * np.array([0.85, 0.95, 1.05]), np.clip(shade(v), 0, 1))
        if spots:
            r = np.random.default_rng(5)
            for _ in range(int(150 * spots)):
                at = np.array([r.normal() * 3.4, 0, -2.6 + r.normal() * 1.5])
                d = np.hypot(v[:, 0] - at[0], v[:, 2] - at[2])
                c = mix(c, c * np.array([0.62, 0.45, 0.35]), step(0.16, 0.05, d) * (v[:, 1] > 4) * r.uniform(0.3, 0.9))
        if scalps is not None:
            c = mix(c, np.ones_like(c) * linear(scalpcolour), np.clip(scalps(v), 0, 1) * 0.92)
        lip = h.lipmask(v)
        w, line = h.mouthline(v[:, 0])
        z = np.where(v[:, 2] < 0, v[:, 2] / h.k["long"], v[:, 2])
        lc = linear(lips) * (1 + 0.12 * np.sin(v[:, 0] * 14 + np.sin(v[:, 0] * 5)))[:, None]
        lc = lc * np.where(z > line, 0.80, 1.05)[:, None]
        c = mix(c, lc, lip * 0.92)
        up, low_ = h.lidmask(v, 0.16)
        c = mix(c, c * np.array([0.55, 0.36, 0.34]), low_ * 0.75)
        c = mix(c, np.ones_like(c) * linear(lid or "#2a1713"), up * (0.92 if lid else 0.7))
        if deep:        # what lies in a line is darker, and what stands beside it lighter
            hole = 0.30 - ask(h.skin, v + 0.30 * n)
            c = c * (1 - deep * np.clip(hole / 0.16 - 0.10, -0.12, 0.8)[:, None] * np.array([0.75, 1.0, 1.05]))
        if extra:
            c = extra(v, c)
        r = np.full(len(v), rough) - 0.10 * lip + 0.05 * noise(v, 0.4, 3.0)
        s = stage.material("skin", attribute="tone", rough=rough, roughattr="gloss", sss=0.55, scale=0.42, spec=0.42, bump=[("noise", 5.0, 0.035), ("cell", 9.0, 0.012)])
        w = step(-22.0, -13.5, v[:, 2])
        stage.solid("skin", self.move(v, w), f, self.bend(n, w), s, tone=np.clip(c, 0, 1), gloss=np.clip(r, 0.15, 0.9))

    def bend(self, n, w=1.0):
        w = np.asarray(w, np.float32)
        q = n @ self.turned.T
        q = n + (q - n) * (w[..., None] if w.ndim else w)
        return q / np.linalg.norm(q, axis=-1, keepdims=True)

    def eyes(self, iris, **more):
        stage.eyes(self.head, iris, self.move, **more)

    # ---- Hair ----

    def hair(self, chance, many, way, length, height, colour, guides=500, steps=14, thick=0.012, fall=0.0, stiff=0.0, grey=None, rough=0.32, red=0.3, on=None, moves=True, vary=0.22, tip=0.25, start=None, startway=None, inside=None, **how):
        """Grown on the skin where chance says so. grey: a function of the roots that gives a colour for each, or None."""
        form = on or self.head.skin
        many = int(many * self.many)
        if start is None:
            s = H.roots(self.verts, self.faces, chance, many + guides, self.rng)
        else:
            s = start
        g = H.walk(form, s[:guides], way, length(s[:guides]) if callable(length) else length, height, steps, fall, stiff)
        p, n = H.follow(g, s[guides:], self.rng, **how)
        s = s[guides:]
        if inside:      # what would come out through a cloth is cut
            first = np.cumsum(n) - n
            good = np.maximum.reduceat(ask(inside, p), first) < -0.45
            p, s, n = p[np.repeat(good, n)], s[good], n[good]
        self.strands(p, n, thick, colour, s, grey, rough, vary, tip, moves)

    def strands(self, p, n, thick, colour, at=None, grey=None, rough=0.32, vary=0.22, tip=0.25, moves=True):
        col = np.ones((len(n), 3)) * linear(colour)
        if grey is not None:
            col = grey(at, col, self.rng)
        fat = thick / (self.many ** 0.5)
        stage.hairs("hair", self.move(p) if moves else p, n, fat, col, rough=rough, vary=vary, tip=tip, seed=int(self.rng.integers(1e6)))

    def brows(self, colour, many=420, thick=0.5, length=0.95, wild=0.15, size=0.016, grey=None):
        for side in (-1, 1):
            g = H.brow(self.head, side, many, self.rng, thick, length, wild, self.head.skin)
            p, n = H.flat(g)
            self.strands(p, n, size * self.many ** 0.5, colour, g[:, 0], grey, vary=0.2)

    def lashes(self, length=0.5, many=80, lower=0.0, colour="#120c0a", size=0.018):
        for side in (-1, 1):
            p, n = H.flat(H.lashes(self.head, side, self.rng, many, length))
            self.strands(p, n, size * self.many ** 0.5, colour)
            if lower:
                p, n = H.flat(H.lashes(self.head, side, self.rng, many // 2, length * lower, True))
                self.strands(p, n, size * 0.7 * self.many ** 0.5, colour)

    # ---- What they wear and carry ----

    def piece(self, form, low, high, material, tone=None, fine=None, moves=False):
        """A form of its own. tone(points) gives its colours; moves: it turns with the head."""
        v, f, n = mesh(form, low, high, fine or self.fine * 1.6)
        more = {}
        if tone is not None:
            c = tone(v)
            more["tone"] = np.clip(np.broadcast_to(c, (len(v), 3)), 0, 1)
        if moves:
            stage.solid("piece", self.move(v), f, self.bend(n), material, **more)
        else:
            stage.solid("piece", v, f, n, material, **more)
        return v, f, n

    def teeth(self, colour="#e8dfd0"):
        """What shows when the mouth is open: a row of teeth, and the dark behind."""
        h = self.head
        if h.k["open"] <= 0:
            return
        w, line = h.mouthline(np.zeros(1, np.float32))
        long = h.k["long"]
        z0 = float(line[0]) - 0.35 * 0.62 * h.k["open"] + 0.60

        def row(p):
            x, f, z = p[:, 0], p[:, 1], p[:, 2] / long - 0.5 * h.k["smile"] * (p[:, 0] / w) ** 2
            arc = f - (8.35 + h.k["lipout"] - 0.155 * x ** 2)
            t = np.abs(x)
            gaps = np.abs((t / 0.62) % 1.0 - 0.5)
            d = np.maximum(np.abs(arc + 0.3) - 0.42, np.abs(z - z0) - 0.62 + 0.07 * (t > 0.6))
            return np.maximum(d + 0.07 * step(0.44, 0.5, gaps), t - 2.9)
        self.piece(row, (-3.4, 4, z0 * long - 1.4), (3.4, 10, z0 * long + 1.4), stage.material("tooth", colour, rough=0.25, sss=0.3, scale=0.2), None, 0.06, True)
        self.piece(lambda p: ball(p, (0, 6.0, -7.4 * long), (2.6, 1.5, 1.6)), (-3, 3, -11), (3, 9, -5), stage.material("dark", "#2a0d0c", rough=0.6), None, 0.2, True)

    def boards(self, body, colour, many=3, edge="#c9a24a", at=(9.6, 16.8), wide=3.0, over=0.35, middle=-1.0, size=1.3):
        """The boards on the shoulders, with the three stars of a general."""
        cloth = stage.material("board", colour, rough=0.7, sheen=0.3, bump=[("noise", 18.0, 0.04)])
        brass = stage.material("brass", "#d8a840", rough=0.28, metal=1.0)

        def plate(p, high, thick, less):
            x, f = np.abs(p[:, 0]), p[:, 1] - middle
            end = np.maximum(np.abs(f) - (wide - less) + 0.9 * np.maximum(at[0] + 1.6 - x, 0), np.maximum(x - (at[1] - less), at[0] + less - x))
            return np.maximum(np.maximum(np.abs(body(p) - high) - thick, end), -(p[:, 2] + 34))
        box = ((-22, -9, -31), (22, 9, -12))
        self.piece(lambda p: plate(p, over, 0.22, 0.0), *box, stage.material("edge", edge, rough=0.4, metal=0.8), None, self.fine * 1.4)
        self.piece(lambda p: plate(p, over + 0.12, 0.24, 0.32), *box, cloth, None, self.fine * 1.4)
        for side in (-1, 1):
            for n in range(many):
                x = side * (at[0] + 2.2 + n * (at[1] - at[0] - 3.4) / max(many - 1, 1))
                zz = np.linspace(-34, -10, 400)
                d = body(np.stack([np.full(400, x), np.full(400, middle), zz], -1).astype(np.float32)) - over - 0.36
                z = zz[np.argmax(d > 0)] if (d > 0).any() else -20
                g = slope(body, np.array([[x, middle, z]], np.float32))[0]
                self.star((x, middle + 0.25, z + 0.25), size, 0.55 * g + np.array([0, 0.85, 0]) @ self.body, brass)

    def star(self, at, size, way, mat=None, moves=False, thick=0.32):
        """A star of brass on a surface that looks along way."""
        from cloth import stars
        self.stars.append((at, moves))
        way = np.asarray(way, float) / np.linalg.norm(way)
        side = np.cross([0, 0, 1.0], way) if abs(way[2]) < 0.9 else np.array([-1.0, 0, 0])
        side = -side / np.linalg.norm(side)
        up = np.cross(side, way)
        if up[2] - 0.3 * up[1] < 0:
            up = -up
        turned = np.stack([side, way, up], -1).astype(np.float32)
        at = np.asarray(at, np.float32)
        mat = mat or stage.material("brass", "#d8a840", rough=0.28, metal=1.0)
        m = size + 0.4
        v, f, n = mesh(lambda q: stars(q, (0, 0, 0), size, thick), (-m, -m, -m), (m, m, m), 0.07 if QUICK else 0.04, 0.56)
        v, n = v @ turned.T + at, n @ turned.T
        if np.linalg.det(turned) < 0:
            f = f[:, ::-1]
        stage.solid("star", self.move(v) if moves else v, f, self.bend(n) if moves else n, mat)

    # ---- Light ----

    def light(self, rim, key="#ffe0bd", keyfrom=(-55, 62, 48), power=1.0, fill="#54708c", fillpower=0.42, rimpower=1.0, second=0.55, eye=1.0):
        """One warm lamp from the side, the colour of the union from behind on both sides, and a little of the sky."""
        stage.world(fill, fillpower)
        at = (0, 0, -4)
        stage.lamp(keyfrom, at, (34, 40), 125000 * power, key)
        stage.lamp((54, -66, 22), at, (18, 60), 105000 * rimpower, rim)
        stage.lamp((-58, -70, 30), at, (14, 60), 105000 * rimpower * second, rim)
        soft_ = stage.lamp((18, 120, 6), (0, 6, -2), (12, 12), 16000 * eye, "#ffffff")
        soft_.visible_glossy = False        # one clear light in each eye is enough

    def shoot(self, path, part=None):
        """part: only the "eyes", the "mouth" or the "head", when the rest stays as it was in the calm picture."""
        import json
        import bpy
        from bpy_extras.object_utils import world_to_camera_view
        from mathutils import Vector
        cam = stage.camera(*CAMERA)
        scene = bpy.context.scene
        bpy.context.view_layer.update()

        a = np.arctan2(self.body[0, 1], self.body[0, 0])
        for o in scene.collection.objects:
            if o.type in ("MESH", "CURVES"):
                o.rotation_euler.z = a

        def see(p, moves=True):
            p = np.array(p, np.float32)
            q = world_to_camera_view(scene, cam, Vector(stage.there((self.move(p) if moves else p) @ self.body.T).tolist()))
            return [float(q.x), float(1 - q.y)]
        e, w = self.head.eye, self.head.k["wide"]
        spots = dict(left=see((-e[0] * w, 8.2, 0)), right=see((e[0] * w, 8.2, 0)), mouth=see((0, 9, -7.2 * self.head.k["long"])), chin=see((0, 8, -11.5 * self.head.k["long"])), top=see((0, 6, 9)), stars=[see(*s) for s in self.stars])
        path.with_suffix(".json").write_text(json.dumps(spots))
        if part:
            x, y, a, b = area(spots, part)
            s = scene.render
            s.use_border, s.use_crop_to_border = True, False
            s.border_min_x, s.border_max_x, s.border_min_y, s.border_max_y = max(x - a, 0), min(x + a, 1), max(1 - y - b, 0), min(1 - y + b, 1)
        stage.finish(path)
