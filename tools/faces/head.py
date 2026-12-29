"""One head for everybody, with knobs. Each person of people.py turns them."""
import numpy as np
from sculpt import ball, curve, cut, join, meet, rod, slope, soft, step, stroke, tube

BASE = dict(
    wide=1.0, long=1.0, skull=1.0, jaw=1.0, jawdrop=0.0, chin=1.0, chinout=0.0, chinlong=0.0, cheek=1.0, hollow=0.0, fat=0.0, neck=1.0,
    brow=1.0, browlow=0.0, arch=1.0, socket=1.0, eyewide=1.0, eyehigh=1.0, eyetilt=0.0, eyeout=0.0, fold=0.35, hood=0.0, apart=0.0,
    nose=1.0, noselong=0.0, nosewide=1.0, nosebend=0.0, nosetip=1.0, noseup=0.0, bridge=1.0, mouth=1.0, lips=1.0, lipout=0.0, ears=1.0, earout=0.0, age=0.0, adam=0.0,
    lines=0.0, jowl=0.0,            # the lines of somebody past 75, and cheeks that have come down
    # what the face does: 0 is calm
    smile=0.0, smirk=0.0, open=0.0, teeth=0.0, frown=0.0, lift=0.0, liftone=0.0, squint=0.0, shut=0.0, press=0.0, sad=0.0,
    oneside=1.0, narrow=0.0,        # which brow liftone lifts (1 or -1), and how much smaller the eye on the right of the picture is
    look=(0.0, 0.0))
EYE = 1.62
RIM = curve([(0.15, 0.55, 0.6, 0.20), (0.35, 0.35, 2.0, 0.25), (0.48, -0.75, 2.75, 0.30), (0.55, -1.75, 1.8, 0.30), (0.50, -1.85, 0.2, 0.27), (0.32, -1.15, -1.5, 0.28), (0.15, -0.30, -2.25, 0.46)], 3)
INNER = curve([(0.35, 0.05, 1.5, 0.14), (0.42, -0.85, 0.9, 0.19), (0.38, -1.05, -0.3, 0.19), (0.35, -0.55, -1.25, 0.20)], 3)


class Head:
    def __init__(self, **knobs):
        self.k = k = {**BASE, **knobs}
        self.eye = np.array([3.35 + k["apart"], 6.66 + k["eyeout"], 0.0])

    def lids(self, x, s):
        """Upper and lower edge of the opening of an eye, from its middle, for x from the middle of the eye outwards."""
        k = self.k
        w = 1.56 * k["eyewide"]
        t = np.clip(x / w, -1, 1)
        up = 0.60 * k["eyehigh"] * (1 - 0.12 * k["age"]) * (1 - 0.30 * k["squint"]) * (1 + 0.12 * k["lift"]) * (1 - 0.16 * k["frown"]) - 0.10 * k["sad"]
        down = 0.54 * k["eyehigh"] * (1 - 0.55 * k["squint"]) * (1 - 0.35 * max(0, k["smile"]))
        if k["narrow"]:
            small = 1 - k["narrow"] * (np.asarray(s) > 0)
            up, down = up * small, down * (1 - 0.5 * (1 - small))
        up, down = up * (1 - k["shut"]) - 0.30 * k["shut"], down * (1 - 0.32 * k["shut"])
        arch = lambda t, m: np.where(t < m, 1 - ((t - m) / (-1 - m)) ** 2, 1 - ((t - m) / (1 - m)) ** 2)
        tilt = (k["eyetilt"] + 0.05 - 0.14 * k["sad"]) * t
        hood = -k["hood"] * 0.30 * step(0.0, 1.0, t)
        return up * arch(t, -0.12) ** 0.80 + tilt + hood * arch(t, 0.35), -down * np.maximum(arch(t, 0.18), 0) ** 0.9 + tilt

    def mouthline(self, x):
        k = self.k
        w = 2.55 * k["mouth"] * (1 + 0.24 * k["smile"] + 0.03 * k["open"])
        t = np.abs(x) / w
        s = k["smile"] + k["smirk"] * step(-0.5, 2.0, x)
        return w, -7.15 - k["noselong"] * 0.6 + 0.10 * np.exp(-(t * 5) ** 2) - 0.10 * np.sin(np.clip(t, 0, 1) * np.pi) + (0.86 * s - 0.70 * k["sad"] - 0.12 * k["press"]) * np.clip(t, 0, 1.2) ** 2

    def skin(self, p):
        k = self.k
        p = np.asarray(p, np.float32)
        x0, f, z = p[..., 0], p[..., 1], p[..., 2]
        side = np.sign(x0)
        z = np.where(z < 0, z / k["long"], z)
        q = np.stack([np.abs(x0) / k["wide"], f, z], -1).astype(np.float32)       # one half for both sides
        c = np.stack([x0, f, z], -1).astype(np.float32)
        fat = k["fat"]

        d = ball(q, (0, -0.6, 4.2), (7.35 * k["skull"], 9.1, 7.4))
        d = join(d, ball(q, (0, 2.6, -2.6), (5.9 + fat * 0.5, 6.1, 8.4)), 3.0)
        d = join(d, ball(q, (3.1, 3.4, -4.6), (2.9, 3.4, 3.6)), 2.6)
        gon = (4.55 * k["jaw"] + fat * 0.5, 0.6, -5.9 - k["jawdrop"])
        chin = (0.95 * k["chin"], 7.1 + k["chinout"], -9.75 - k["chinlong"] - 0.75 * k["open"])
        d = join(d, rod(q, gon, chin, 1.75 + 0.4 * fat, 1.55 * k["chin"] ** 0.5), 2.8)
        d = join(d, ball(q, (0, 7.15 + k["chinout"], chin[2] + 0.1), (1.9 * k["chin"], 1.6, 1.45)), 1.4)
        d = join(d, rod(q, (5.2, 0.4, -1.0), gon, 1.5, 1.6), 3.0)
        d = join(d, ball(q, (3.6, 4.7, -2.8), (2.75, 2.5 * k["cheek"], 2.1)), 3.2)
        if fat > 0:
            d = join(d, ball(q, (3.9, 5.0, -6.0), (2.7 * fat ** 0.3, 3.0, 2.8)), 2.4)
            d = join(d, ball(q, (0, 3.4, -10.4), (4.2, 4.6, 1.5 + 0.8 * fat)), 3.0)
        # forehead and brow
        by = 1.75 - k["browlow"] - 0.42 * k["frown"] + 0.40 * k["lift"]
        inner = by - 0.30 * k["frown"] + 0.55 * k["sad"]
        qb = q - np.stack([0 * x0, 0 * x0, 0.45 * k["liftone"] * step(0, 2, x0 * k["oneside"])], -1).astype(np.float32)
        d = join(d, tube(qb, [(0.0, 8.05, inner), (2.6, 7.75, by + 0.25), (4.9, 5.2, by - 0.1)], [0.75, 0.95 * k["brow"], 0.55]), 2.3)
        # sockets
        d = cut(d, ball(q, (self.eye[0] - 0.05, 9.75, -0.1), (2.15, 2.0 * k["socket"], 1.45)), 1.5)
        d = cut(d, ball(q, (1.65, 9.7, 0.1), (0.95, 1.7, 1.3)), 1.0)
        # nose
        tip = np.array([0, 10.9 + (k["nose"] - 1) * 3.2, -4.15 - k["noselong"] + k["noseup"]])
        root = np.array([0, 8.35 + (k["bridge"] - 1) * 2, 0.7])
        mid = root + (tip - root) * 0.48 + np.array([0, 0.18 + k["nosebend"], 0])
        nw = k["nosewide"]
        d = join(d, tube(q, [root + (0, -0.35, 0.8), root, mid, tip + (0, -0.25, 0.1)], [0.62, 0.60 * nw, 0.70 * nw, 0.80 * nw]), 1.0)
        d = join(d, ball(q, tip - (0, 0.22, 0.02), (0.92 * nw * k["nosetip"], 0.92 * k["nosetip"], 0.84 * k["nosetip"])), 0.6)
        flare = 1 + 0.10 * max(0, k["smile"]) + 0.08 * k["frown"]
        wing = (1.18 * nw * flare, tip[1] - 1.75, tip[2] - 0.22)
        d = join(d, ball(q, wing, (0.64, 1.02, 0.68)), 0.85)
        d = join(d, rod(q, tip - (0, 0.55, 0.55), (0, 8.7, tip[2] - 0.95), 0.42, 0.42), 0.5)
        d = cut(d, ball(q, (0.62 * nw, tip[1] - 1.35, tip[2] - 0.98), (0.40, 0.66, 0.42)), 0.35)

        # mouth: the muzzle, two lips, the line between them
        d = join(d, ball(q, (0, 6.6 + k["lipout"], -6.9 - k["noselong"] * 0.6), (3.1, 2.55, 2.5)), 2.0)
        w, line = self.mouthline(x0)
        t = np.clip(np.abs(x0) / w, 0, 1.3)
        gap = 0.62 * k["open"] * np.maximum(1 - t ** 2, 0) ** 0.6
        back = 9.05 + k["lipout"] - 1.75 * t ** 2 - 0.25 * k["smile"] * t - 0.15 * k["press"]
        full = np.sqrt(np.maximum(1 - (t / 1.02) ** 2, 0))
        lip = k["lips"] * (1 - 0.35 * k["press"]) * (1 - 0.22 * max(0, k["smile"]))
        bow = 1 - 0.18 * np.exp(-(t * 7) ** 2) + 0.12 * np.exp(-((t - 0.24) * 6) ** 2)
        a = np.sqrt((f - back - 0.05) ** 2 + ((z - line - 0.30 * lip * bow * full - gap * 0.45) / 0.95) ** 2) - 0.40 * lip ** 0.7 * full * bow
        b = np.sqrt((f - back + 0.02) ** 2 + ((z - line + 0.42 * lip * full + gap * 0.9) / 1.05) ** 2) - 0.50 * lip ** 0.7 * full
        far = np.maximum(np.abs(x0) - w, 0)
        d = join(d, a + far, 0.55)
        d = join(d, b + far, 0.50)
        groove = np.sqrt((f - back - 0.42) ** 2 * 0.35 + (z - line) ** 2 + (np.maximum(np.abs(x0) - w * 0.97, 0)) ** 2) - 0.055
        d = cut(d, groove, 0.30)
        if k["open"] > 0:
            hole = np.maximum(np.abs(z - line + gap * 0.22) - gap * 0.72, np.maximum(6.0 - f, np.abs(x0) - w * 0.95))
            d = cut(d, hole.astype(np.float32), 0.22)

        # softer strokes: folds, hollows, age
        cs = np.stack([np.abs(x0), f, z], -1).astype(np.float32)
        my = float(self.mouthline(np.float32(w))[1])
        smile = max(0, k["smile"]) + 0.6 * k["smirk"] * step(0, 1, x0)
        d = d + (0.04 + 0.18 * k["age"] + 0.20 * smile) * stroke(cs, [(1.75 * nw, 8.9, tip[2] + 0.1), (2.75, 8.3, -5.6), (w + 0.75, 7.2, my - 0.2)], 0.36)
        d = d - (0.10 * k["age"] + 0.52 * smile) * soft(cs, (3.9, 7.0, -3.4), (1.7, 2.2, 1.3))
        d = d + 0.55 * k["hollow"] * soft(cs, (4.6, 4.6, -5.6), (1.7, 3.0, 2.0))
        d = d + 0.12 * soft(cs, (0, 9.2, -5.6), (0.34, 1.0, 0.9)) + 0.22 * soft(cs, (0, 8.9, -8.55), (1.9, 1.2, 0.42))
        d = d + (0.01 + 0.10 * k["age"]) * stroke(cs, [(w * 0.98, 7.5, my - 0.25), (w * 1.05 + 0.15, 6.9, my - 1.5)], 0.30)
        d = d + 0.10 * soft(cs, (w * 1.02, 7.6, my), (0.40, 0.9, 0.40))
        if k["age"] > 0 or k["lift"] > 0:
            for n in range(3):
                zz = 4.0 + n * 1.25 + 0.25 * np.cos(cs[..., 0] * 0.9 + n)
                d = d + (0.055 * k["age"] + 0.05 * k["lift"]) * np.exp(-((z - zz) / 0.16) ** 2) * step(6.0, 3.2, cs[..., 0]) * step(3, 6, f)
        if k["frown"] > 0 or k["age"] > 0:
            d = d + (0.17 * k["frown"] + 0.05 * k["age"]) * stroke(cs, [(0.62, 9.0, 1.4), (0.75, 9.1, 3.0)], 0.20)
            d = d - 0.14 * k["frown"] * soft(cs, (1.35, 8.8, 1.9), (0.7, 1.2, 0.8))
        d = d + 0.06 * k["frown"] * np.exp(-((z - 0.75) / 0.13) ** 2) * step(1.2, 0.4, cs[..., 0]) * step(7, 8, f)

        if k["jowl"] > 0:
            d = d - 0.75 * k["jowl"] * soft(cs, (4.3, 5.4, -8.7), (1.9, 2.6, 1.7)) + 0.22 * k["jowl"] * stroke(cs, [(2.9, 7.6, -8.6), (2.7, 7.0, -10.4)], 0.45)
        if k["lines"] > 0:
            much, x = k["lines"], cs[..., 0]
            on = np.stack([x, 0 * x, z], -1)        # drawn on from the front, or a line would sink into the cheek and leave a dot
            for n in range(4):          # beside the eyes
                a = 0.5 - 0.42 * n
                d = d + 0.085 * much * stroke(on, [(self.eye[0] + 1.85, 0, a * 0.5), (self.eye[0] + 3.3, 0, a * 2.1 - 0.1)], 0.17) * step(2, 4, f)
            for n in range(3):          # below them, over the cheek
                d = d + (0.060 - 0.012 * n) * much * stroke(on, [(1.9 + 0.5 * n, 0, -1.55 - 0.62 * n), (3.8 + 0.4 * n, 0, -1.95 - 0.80 * n), (5.6, 0, -1.3 - 0.95 * n)], 0.17) * step(2, 4, f)
            for n in range(2):          # around a mouth that has laughed much
                o = 1.0 + 1.05 * n
                d = d + (0.050 - 0.018 * n) * much * stroke(on, [(w * 0.9 + 0.75 + o, 0, -5.0 - 0.3 * n), (w + 0.85 + o, 0, my - 0.4), (w + 0.35 + o, 0, my - 2.4)], 0.24) * step(2, 4, f)
            pleat = np.maximum(np.sin(x * 5.2 + 0.6), 0) ** 3
            d = d + 0.045 * much * pleat * step(2.3, 1.5, x) * step(7.0, 8.0, f) * (np.exp(-((z + 6.25 + k["noselong"] * 0.6) / 0.40) ** 2) + 0.2 * np.exp(-((z + 8.45) / 0.45) ** 2))
            zz = 3.4 + 0.35 * np.cos(x * 0.8)
            for n in range(4):
                d = d + 0.075 * much * np.exp(-((z - zz - 1.05 * n) / 0.17) ** 2) * step(5.6, 3.6, x) * step(3, 6, f)

        # eyes: lids lie on the ball, then the opening is cut out
        e = self.eye
        d = join(d, ball(q, (e[0], e[1] - 0.05, 0.0), EYE + 0.24), 0.55)
        ex, ez = cs[..., 0] - e[0], z - e[2]
        up, low = self.lids(ex, side)
        crease = up + k["fold"] + 0.05 - 0.12 * k["hood"]
        front = step(e[1], e[1] + 0.6, f)
        inside = step(1.9, 1.3, np.abs(ex + 0.05))
        d = d + 0.10 * np.exp(-((ez - crease) / 0.13) ** 2) * front * inside
        d = d - (0.10 + 0.25 * k["hood"]) * np.exp(-((ez - crease - 0.42) / 0.35) ** 2) * front * step(1.9, 0.9, np.abs(ex - 0.3))
        bag = 0.05 + 0.13 * k["age"] + 0.08 * k["squint"] + 0.08 * smile
        d = d - bag * np.exp(-((ez - low + 0.42) / 0.26) ** 2) * front * inside + bag * 1.0 * np.exp(-((ez - low + 0.92 + 0.10 * k["age"]) / 0.18) ** 2) * front * step(2.1, 0.9, np.abs(ex + 0.3))
        if True:
            for n, r in enumerate((-0.55, 0.0, 0.5)):
                d = d + 0.05 * (k["age"] * 0.7 + smile) * stroke(cs, [(e[0] + 1.75, 6.6, 0.05 + r * 0.45), (e[0] + 2.75, 5.6, 0.1 + r * 1.5)], 0.14)
        w2 = 1.56 * k["eyewide"]
        opening = np.maximum(np.maximum(ez - up, low - ez), np.maximum(np.abs(ex) - w2, e[1] - 0.2 - f))
        d = cut(d, opening.astype(np.float32), 0.10)
        d = join(d, ball(cs, (e[0] - w2 + 0.10, e[1] + 0.86, -0.05 - k["eyetilt"]), (0.16, 0.20, 0.14)), 0.12)

        # neck
        r = 5.0 * k["neck"]
        d = join(d, tube(c * np.float32([1, 1, 1]), [(0, -2.6, -4), (0, -2.9, -26)], [r, r * 1.12]), 2.6)
        d = d - 0.34 * stroke(cs, [(5.0, -1.8, -6.0), (3.4, 2.2, -13.5), (0.9, 3.0, -20.5)], 1.15)
        d = join(d, ball(c, (0, 2.95 * k["neck"], -13.4), (0.85, 0.45 * k["adam"] + 0.01, 1.2)), 1.4) if k["adam"] else d
        # ears
        if k["ears"]:
            d = join(d, self.ear(q), 0.35)
        return d

    def ear(self, q):
        s = self.k["ears"]
        o = np.array([7.15 * self.k["skull"], -0.7, -1.0], np.float32)
        a = q - o
        c, n = np.cos(0.50 + self.k["earout"]), np.sin(0.50 + self.k["earout"])          # leans away from the head
        u, v, w = (a[..., 0] * c + a[..., 1] * n) / s, (-a[..., 0] * n + a[..., 1] * c) / s, a[..., 2] / s
        v = v + 0.16 * w
        p = np.stack([u, v, w], -1).astype(np.float32)
        plate = ball(p, (0.05, -0.55, 0.1), (0.50, 1.55, 2.75))
        rim = tube(p, RIM[:, :3], RIM[:, 3])
        d = join(plate + 0.10, rim, 0.30)
        d = join(d, tube(p, INNER[:, :3], INNER[:, 3]), 0.25)
        d = cut(d, ball(p, (0.55, -0.15, -0.2), (0.55, 0.62, 0.85)), 0.3)
        return join(d, ball(p, (0.22, 0.48, -0.35), (0.28, 0.32, 0.45)), 0.3) * s

    # ---- Colour: masks for the paint of the skin ----

    def lipmask(self, p):
        k = self.k
        x, f, z = p[:, 0], p[:, 1], np.where(p[:, 2] < 0, p[:, 2] / k["long"], p[:, 2])
        w, line = self.mouthline(x)
        t = np.clip(np.abs(x) / w, 0, 1.2)
        full = np.sqrt(np.maximum(1 - t ** 2, 0))
        lip = k["lips"] * (1 - 0.35 * k["press"]) * (1 - 0.18 * max(0, k["smile"]))
        gap = 0.62 * k["open"] * full
        bow = 1 - 0.20 * np.exp(-(t * 7) ** 2) + 0.12 * np.exp(-((t - 0.24) * 6) ** 2)
        top, low = line + (0.70 * lip * bow) * full ** 0.9 + gap * 0.5, line - 0.98 * lip * full ** 0.8 - gap * 0.95
        return step(0.10, -0.06, np.maximum(z - top, low - z)) * step(6.5, 7.2, f) * (t < 1.0)

    def lidmask(self, p, wide=0.10):
        """The dark edge of the upper lid, where the lashes are."""
        x, f, z = np.abs(p[:, 0]) - self.eye[0], p[:, 1], p[:, 2] / np.where(p[:, 2] < 0, self.k["long"], 1)
        up, low = self.lids(x, np.sign(p[:, 0]))
        return step(wide, wide * 0.3, np.abs(z - up - wide * 0.25)) * step(self.eye[1], self.eye[1] + 0.5, f) * step(1.60, 1.40, np.abs(x)), step(0.16, 0.04, np.abs(z - low + 0.02)) * step(self.eye[1], self.eye[1] + 0.5, f) * step(1.55, 1.3, np.abs(x))

    def browline(self, t, side):
        """The middle of a brow, t from the nose (0) to the temple (1): x and z before the head is made longer or wider."""
        k = self.k
        by = 1.95 - k["browlow"] - 0.50 * k["frown"] + 0.46 * k["lift"] + (0.55 * k["liftone"] if side * k["oneside"] > 0 else 0)
        x = 0.95 + 4.15 * t
        return x, by + 0.62 * k["arch"] * np.sin(np.clip(t * 1.25, 0, 1.25) * np.pi * 0.62) - 0.45 * np.clip(t - 0.66, 0, 1) * 1.6 + (0.22 + 0.30 * (1 - k["arch"])) * t + (0.95 * k["sad"] - 0.42 * k["frown"] - 0.16) * (1 - t) ** 2
