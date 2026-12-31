"""Bodies, heads, clothes and boots of all soldiers. Each man is a Man: a Forge (tools/blender/kit.py) that also knows which bone
moves what. They are a little larger in head, hands and boots than in life, because they are seen from far above."""
import sys
from contextlib import contextmanager
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path[:0] = [str(here.parent / "blender"), str(here.parent)]
import kit  # noqa: E402  first: it brings Blender
from kit import DENSE, FAR, NEAR, finer  # noqa: E402
import numpy as np  # noqa: E402

from make_models import noise  # noqa: E402
from rig import *  # noqa: E402,F403
from rig import AWAY, BEHIND, UP, Bones, unit  # noqa: E402

# How skin and cloth follow the bones: a chain of bones, and how wide the bend between two of them is.
TORSO, ARMS_L, ARMS_R, LEGS_L, LEGS_R, SKIRT, CLOAK = range(40, 47)

# From the chin to the crown: how high, half the width, how far the front and the back are.
HEAD_RINGS = [(0.020, 0.030, 0.092, 0.010), (0.034, 0.052, 0.106, -0.030), (0.062, 0.068, 0.110, -0.076), (0.098, 0.079, 0.108, -0.100), (0.135, 0.085, 0.103, -0.110), (0.172, 0.088, 0.104, -0.114), (0.215, 0.084, 0.092, -0.108), (0.250, 0.064, 0.066, -0.084), (0.268, 0.030, 0.026, -0.044)]


class Man(kit.Forge):
    def __init__(self, seed, size=1024, bones=None):
        super().__init__(size, seed)
        self.bones, self.seed, self.dusty = bones or Bones(), seed, True
        self.part = CHEST

    @contextmanager
    def of(self, bone, only=0):
        """What is made inside moves with this bone or chain. only: 1 to 3, one of the squad has it and the others do not."""
        before, self.part = self.part, bone + 100 * (only or self.part // 100)
        yield self
        self.part = before

    @contextmanager
    def just(self, which):
        """Only one of the squad has it: 1, 2 or 3. 4: all but the first, 5: all but the second, 6: the first and the fourth, 7: the fourth."""
        before, self.part = self.part, self.part % 100 + 100 * which
        yield self
        self.part = before

    @contextmanager
    def held(self, bone=WEAPON):
        """Things in his hands are made around their grip, pointing ahead."""
        way, at = self.way, self.at
        self.way, self.at = np.eye(3), (AWAY if bone == WEAPON else BEHIND).copy()
        with self.of(bone):
            yield self
        self.way, self.at = way, at

    @contextmanager
    def turned(self, at, r):
        """Moves what is made inside: at, and turned by r."""
        way, was = self.way, self.at
        self.way, self.at = way @ r, was + way @ np.asarray(at, float)
        yield self
        self.way, self.at = way, was

    # ---- Skins ----

    def skin(self, points, sizes, material, sides=12, square=2.0, folds=0.0, ends=False, crease=60, far=None, toward=(0, 0, 1.0), shift=None, long=0.0, coarse=None):
        """A body along a line. sizes: at each point its half width and half depth. square: 2 is round, 4 nearly a box.
        folds: how deep the folds of the cloth are. far: the rows that are left when it is far away. toward: where the depth is."""
        points = np.asarray(points, float)
        sizes = np.array([(s, s) if np.isscalar(s) else s for s in sizes], float)
        square = np.broadcast_to(np.asarray(square, float), len(points))
        rows = []
        for n, p in enumerate(points):
            way = unit(points[min(n + 1, len(points) - 1)] - points[max(n - 1, 0)])
            y = np.asarray(toward, float)
            y = y - way * (way @ y)
            y = unit(y) if np.linalg.norm(y) > 0.05 else unit(np.cross(way, [0.3, 0.2, 1]))
            x = np.cross(y, way)
            t = np.linspace(0, 2 * np.pi, sides, endpoint=False) + np.pi / sides
            c, s = np.cos(t), np.sin(t)
            c, s = np.sign(c) * abs(c) ** (2 / square[n]), np.sign(s) * abs(s) ** (2 / square[n])
            rows.append(p - x * (sizes[n][0] * c)[:, None] + y * (sizes[n][1] * s)[:, None])
        self.cloth(rows, material, folds, True, ends, crease, far, long, coarse)

    def cloth(self, rows, material, folds=0.0, closed=True, ends=False, crease=60, far=None, long=0.0, coarse=None, inside=False):
        """A skin through rows of points. Its folds are only in the dense shape and are baked."""
        rows = np.asarray(rows, float)
        if closed:    # so nobody has to think about which way round the points go
            down, side = rows[1:] - rows[:-1], np.roll(rows, -1, 1) - rows
            out = np.cross(side[:-1], down)
            if ((out * (rows[:-1] - rows[:-1].mean(1, keepdims=True))).sum() < 0) != inside:
                rows = rows[:, ::-1]
        seed = self.seed * 7 + len(self.shapes)
        keep = list(range(len(rows))) if far is None else list(far)

        def make(q):
            grid = rows
            if q == DENSE:
                grid = finer(finer(grid, 1, closed, crease), 0, False, crease)
                if folds:
                    grid = finer(finer(grid, 1, closed, 180, 2), 0, False, 180, 3)
                    grid = wrinkle(grid, folds, closed, seed, long)
                faces = self._grid(grid, material, closed, 180, None, NEAR)
            elif q == FAR:
                columns = coarse if coarse is not None else (list(range(0, rows.shape[1], 2)) if closed and rows.shape[1] > 7 else list(range(rows.shape[1])) if rows.shape[1] < 5 else sorted({*range(0, rows.shape[1], 2), rows.shape[1] - 1}))
                grid = rows[np.ix_(keep, columns)]
                if closed and rows.shape[1] > 7 and coarse is None:    # fewer corners make it thinner
                    middle = grid.mean(1, keepdims=True)
                    grid = middle + (grid - middle) * 1.05
                faces = self._grid(grid, material, closed, crease, None, NEAR)
            else:
                faces = self._grid(grid, material, closed, crease, None, NEAR)
            if ends:
                for section, back in ((grid[-1], False), (grid[0], True)):
                    faces.append(self._flat(section[::-1] if back else section, ends if isinstance(ends, str) else material))
            return faces
        self._keep(make, 0, crease)

    def ribbon(self, rows, material, folds=0.0, inner=None, thick=0.016, **more):
        """A strip of cloth on his back that is seen from both sides. rows: from the top down, from his right to his left."""
        rows = np.asarray(rows, float)
        with self.whole():
            self.cloth(rows, material, folds, False, coarse=[0, rows.shape[1] - 1], **more)
            self.cloth((rows + [0, 0, thick])[:, ::-1], inner or material, 0, False, coarse=[0, rows.shape[1] - 1], far=more.get("far"))

    def around(self, points, sizes, *a, **k):
        """The same, closed at both ends with a small cap."""
        self.skin(points, sizes, *a, ends=True, **k)

    def lathe_ahead(self, at, profile, material, sides=12, cap=None):
        """A round thing that points ahead. profile: its half width and how far ahead that is."""
        paints = material if isinstance(material, (list, tuple)) else [material] * (len(profile) - 1)
        at, t = np.asarray(at, float), np.linspace(0, 2 * np.pi, sides, endpoint=False)
        ring = lambda r, z: at + np.stack([r * np.cos(t), r * np.sin(t), np.full(sides, z)], 1)
        start = 0
        for n in range(1, len(profile)):
            if n == len(profile) - 1 or paints[n] != paints[start]:
                self.cloth([ring(*profile[k]) for k in range(start, n + 1)], paints[start], 0, True, crease=40)
                start = n
        for (r, z), front in ((profile[0], -1), (profile[-1], 1)):
            if r > 0.012:
                self.disc(at + [0, 0, z], [0, 0, front], r, cap or paints[0 if front < 0 else -1], sides)

    def ball(self, at, size, material, sides=10, rows=6, square=2.0, folds=0.0, low=-1.0, high=1.0, far=None):
        """An egg. low, high: which part of it, from -1 to 1."""
        at, size = np.asarray(at, float), np.broadcast_to(np.asarray(size, float), 3)
        t = np.linspace(np.arcsin(low), np.arcsin(high), rows)
        t[0], t[-1] = max(t[0], -1.45), min(t[-1], 1.45)
        self.skin([at + [0, size[1] * np.sin(a), 0] for a in t], [(size[0] * np.cos(a), size[2] * np.cos(a)) for a in t], material, sides, square, folds, True, 70, far or (list(range(0, rows, 2)) + ([rows - 1] if rows % 2 == 0 else [])))

    # ---- Clothes ----

    def trousers(self, cloth="coat", boot="boots", wide=1.0, tucked=0.33, knee=None, folds=0.013, shaft=None, sole="rubber", bags=None, shin=None):
        """Two legs and boots. tucked: how high the boots are. knee, shin: plates."""
        b = self.bones
        for side, chain, foot in ((1, LEGS_L, FOOT_L), (-1, LEGS_R, FOOT_R)):
            f = np.array([side, 1, 1.0])
            hip, kn, an = b.hip * f, b.knee * f, b.ankle * f
            top = hip + [0.004 * side, 0.055, -0.006]
            low = an + (kn - an) * ((tucked - an[1]) / (kn[1] - an[1]))
            with self.of(chain):
                self.skin([low + [0, -0.025, -0.004], low + [0, 0.015, -0.006], an * 0.42 + kn * 0.58 + [0, 0.01, -0.014], kn + [0, -0.055, -0.004], kn + [0, 0.045, 0.006], hip * 0.42 + kn * 0.58 + [0, 0, 0.006], hip * 0.78 + kn * 0.22, top],
                          [(0.062 * wide, 0.066 * wide), (0.080 * wide, 0.086 * wide), (0.078 * wide, 0.086 * wide), (0.074 * wide, 0.080 * wide), (0.078 * wide, 0.084 * wide), (0.090 * wide, 0.098 * wide), (0.103, 0.116), (0.096, 0.112)],
                          cloth, 12, 2.2, folds, far=(0, 1, 3, 5, 7))
                self.boot(side, an, low, boot, sole, shaft)
                if knee:
                    self.plate(kn + [0, 0.0, 0.086 * wide], [0.064, 0.082, 0.030], knee, (0.2, 0, 1.0))
                if shin:
                    self.plate(an * 0.45 + kn * 0.55 + [0, 0.0, 0.074 * wide], [0.058, 0.105, 0.026], shin, (0, 0, 1.0))
                if bags and (bags is True or bags == side):
                    x = 0.112 * wide * side
                    self.bag(hip * 0.5 + kn * 0.5 + [x, 0.03, 0], (0.052, 0.17, 0.14), "webbing", yaw(np.pi / 2 * side))

    def boot(self, side, an, low, boot, sole="rubber", shaft=None):
        """A boot from the sole to where the trousers begin."""
        x, z = an[0], an[2]
        self.skin([an + [0, 0.005, -0.004], an + [0, 0.055, -0.006], (an + [0, 0.055, -0.006]) * 0.5 + low * 0.5 + [0, 0, -0.004], low + [0, 0.0, -0.005]], [(0.056, 0.070), (0.058, 0.066), (0.063, 0.069), (0.070, 0.075)], boot, 10, 2.2, 0.006, far=(0, 3))
        if shaft:    # a cuff at the top
            self.skin([low + [0, -0.03, -0.005], low + [0, 0.012, -0.005]], [(0.080, 0.085), (0.084, 0.089)], shaft, 10, far=(0, 1))
        row = lambda zz, w, y0, y1: [[x + side * 0.006 + w * np.sign(np.cos(t)) * abs(np.cos(t)) ** 0.7, (y0 + y1) / 2 + (y1 - y0) / 2 * np.sign(np.sin(t)) * abs(np.sin(t)) ** 0.7, z + zz] for t in np.linspace(0, 2 * np.pi, 10, endpoint=False) + np.pi / 10]
        self.cloth([row(-0.092, 0.042, 0.02, 0.120), row(-0.070, 0.057, 0.02, 0.150), row(0.02, 0.060, 0.02, 0.160), row(0.085, 0.066, 0.02, 0.115), row(0.150, 0.064, 0.02, 0.092), row(0.192, 0.042, 0.02, 0.070)][::-1], boot, 0.003, ends=True, far=(0, 2, 4, 5))
        self.box([x + side * 0.006, 0.014, z + 0.045], [0.128, 0.030, 0.290], sole, bevel=0.010, taper=(0.98, 0.98))
        with self.baked():
            for k in range(6):
                y, zz = 0.115 + k * 0.024, 0.078 - k * 0.012
                self.tube([x - 0.030, y, z + zz], [x + 0.030, y + 0.008, z + zz], 0.0065, "webbing", 6)
            for zz in np.arange(-0.08, 0.18, 0.028):
                self.box([x + side * 0.006, 0.010, z + zz], [0.136, 0.022, 0.012], sole)

    def torso(self, cloth="coat", wide=1.0, deep=1.0, folds=0.013, collar=True, low=0.93):
        """The body from the hips to the neck."""
        up = np.array([0, self.bones.stilts, 0])
        p = np.array([[0, low, -0.004], [0, 0.985, -0.004], [0, 1.065, 0.0], [0, 1.16, 0.002], [0, 1.27, 0.0], [0, 1.37, -0.006], [0, 1.445, -0.014], [0, 1.495, -0.018], [0, 1.530, -0.014]]) + up
        s = np.array([(0.158, 0.118), (0.174, 0.128), (0.160, 0.120), (0.166, 0.124), (0.188, 0.136), (0.200, 0.134), (0.182, 0.114), (0.112, 0.086), (0.070, 0.074)])
        s[:7] *= [wide, deep]
        with self.of(TORSO):
            self.skin(p, s, cloth, 16, [2.3, 2.3, 2.3, 2.4, 2.6, 2.7, 2.5, 2.1, 2.0], folds, far=(0, 2, 4, 5, 6, 8))
            if collar:
                self.skin([up + [0, 1.485, -0.016], up + [0, 1.530, -0.012], up + [0, 1.556, -0.010]], [(0.092, 0.090), (0.084, 0.086), (0.090, 0.094)], cloth, 12, folds=0.004, far=(0, 2))

    def sleeves(self, cloth="coat", glove="glove", wide=1.0, cuff=None, folds=0.012, elbow=None, bare=0.0, forearm=None, hands=True, shoulder=1.0):
        """Two arms with their hands. bare: how much of the forearm is without a sleeve."""
        b = self.bones
        for side, chain, bone in ((1, ARMS_L, HAND_L), (-1, ARMS_R, HAND_R)):
            f = np.array([side, 1, 1.0])
            a, e, w = b.arm * f, b.elbow * f, b.wrist * f
            end = 1 - 0.72 * bare
            at = lambda t: a + (e - a) * t if t <= 1 else e + (w - e) * (t - 1)
            pts = [a + (a - e) * 0.13 + [-side * 0.030, 0.012, 0], at(0.0) + [0, 0.012, 0], at(0.30), at(0.72), at(1.0), at(1.25), at(1 + 0.62 * end), at(1 + 0.94 * end)]
            z = 0.075 * wide
            with self.of(chain):
                self.skin(pts, [(0.066 * shoulder, 0.062 * shoulder), (0.086 * shoulder, 0.082 * shoulder), (z * 1.02, z), (z * 0.90, z * 0.90), (z * 0.90, z * 0.92), (z * 0.88, z * 0.88), (z * 0.80, z * 0.80), (0.052 * max(1, wide * 0.9), 0.052 * max(1, wide * 0.9))], cloth, 10, 2.1, folds, ends=True, far=(0, 1, 3, 4, 7))
                if bare:
                    self.skin([at(1 + 0.86 * end), at(1.6), at(1.97)], [(0.050, 0.050), (0.046, 0.044), (0.036, 0.033)], "skin", 8, far=(0, 2))
                if cuff:
                    self.skin([at(1.70), at(1.80), at(1.97)], [(0.062, 0.062), (0.066, 0.066), (0.058, 0.058)], cuff, 10, folds=0.003, far=(0, 2))
                if elbow:
                    self.plate(at(1.0) + [0, -0.01, -0.070 * wide], [0.050, 0.066, 0.026], elbow, (0, -0.2, -1.0))
                if forearm:
                    self.skin([at(1.22), at(1.45), at(1.86)], [(0.072, 0.072), (0.076, 0.076), (0.062, 0.062)], forearm, 8, 2.8, far=(0, 2), ends=False)
            if hands:
                with self.of(bone):
                    self.fist(side, glove)

    def fist(self, side, glove="glove", size=1.12):
        """A hand that holds something: the rod goes through it from back to front."""
        b = self.bones
        f = np.array([side, 1, 1.0])
        w, d = b.wrist * f, b.down * f
        inside = np.cross(d, [0, 0, 1.0]) * side    # the palm
        inside = inside if inside[0] * side < 0 else -inside
        with self.of(self.part):
            at = lambda along, across, z: w + d * along * size + inside * across * size + np.array([0, 0, z * size])
            self.skin([at(-0.02, 0, 0), at(0.02, -0.004, 0.0), at(0.060, -0.012, 0.002), at(0.098, -0.008, 0.002), at(0.120, 0.012, 0.0)],
                      [(0.034, 0.030), (0.038, 0.036), (0.030, 0.052), (0.030, 0.052), (0.022, 0.044)], glove, 8, 2.6, 0.002, ends=True, far=(0, 2, 4))
            self.skin([at(0.118, 0.014, 0.0), at(0.112, 0.044, 0.0), at(0.082, 0.052, 0.0), at(0.066, 0.040, 0)], [(0.018, 0.046), (0.017, 0.046), (0.016, 0.044), (0.012, 0.040)], glove, 8, 2.8, 0.0, ends=True, far=(0, 1, 3))
            self.around([at(0.030, 0.012, 0.034), at(0.055, 0.034, 0.050), at(0.090, 0.050, 0.050)], [0.019, 0.018, 0.014], glove, 6, far=(0, 2))
            with self.baked():
                for z in (-0.0225, 0.0, 0.0225):
                    self.hose([at(0.070, -0.044, z), at(0.108, -0.036, z), at(0.136, 0.010, z), at(0.126, 0.052, z)], 0.003, "gap", 6)

    def plate(self, at, size, material, out, square=2.7, up=UP, bevel=0.35, sides=10):
        """A curved plate of armour that looks to one side. size: half its width and height, and how thick it is."""
        r = facing(out, up)
        at = np.asarray(at, float)
        w, h, d = size
        ring = lambda k, z: [at + r @ np.array([k * w * np.sign(np.cos(t)) * abs(np.cos(t)) ** (2 / square), k * h * np.sign(np.sin(t)) * abs(np.sin(t)) ** (2 / square), z - 0.35 * d * (k * np.cos(t)) ** 2]) for t in np.linspace(0, 2 * np.pi, sides, endpoint=False) + np.pi / sides]
        rows = np.array([ring(1.0, -0.5 * d), ring(1.0, 0.1 * d), ring(1 - bevel * 0.4, 0.5 * d)])

        def make(q):
            g = rows if q == NEAR else rows[[0, 2]][:, ::(2 if sides > 7 else 1)] if q == FAR else finer(rows, 1, True, 100)
            return self._grid(g, material, True, 40, None, NEAR) + [self._flat(g[-1], material)]
        self._keep(make, 0, 42)

    def bag(self, at, size, material="webbing", r=np.eye(3), lid=True, only_near=True):
        """A bag with a lid and a button. at: its middle. z points away from the body."""
        with self.turned(at, r):
            w, h, d = np.asarray(size, float) / 2
            with self.same(f"bag {tuple(np.round(size, 3))} {material} {self.part // 100}"):
                self.box([0, 0, 0], np.asarray(size, float), material, bottom=True, bevel=min(size) * 0.17)
                if lid:
                    with self.baked():
                        self.box([0, h * 0.60, d * 0.50], [w * 2.14, h * 0.90, d * 1.20], material)
                        self.tube([0, h * 0.28, d * 1.1], [0, h * 0.28, d * 1.26], min(w, h) * 0.15, "gunmetal", 8)

    def belt(self, material="webbing", wide=1.0, y=1.01, buckle="gunmetal", deep=1.0, high=0.026):
        up = self.bones.stilts
        with self.of(TORSO):
            self.skin([[0, y + up - high, -0.002], [0, y + up + high, -0.002]], [(0.182 * wide, 0.137 * deep), (0.177 * wide, 0.134 * deep)], material, 16, 2.3, far=(0, 1))
            with self.of(HIPS):
                self.box([0, y + up, 0.137 * deep], [0.062, 0.050, 0.020], buckle, bevel=0.006)

    def straps(self, material="webbing", wide=1.0, x=0.105, deep=1.0):
        """Over both shoulders."""
        up = np.array([0, self.bones.stilts, 0])
        for side in (-1, 1):
            f = np.array([side, 1, 1.0])
            with self.of(CHEST):
                path = np.array([[x, 1.17, 0.128 * deep], [x, 1.33, 0.144 * deep], [x * 1.02, 1.44, 0.122 * deep], [x, 1.505, 0.050], [x, 1.512, -0.030], [x, 1.455, -0.128 * deep], [x, 1.32, -0.144 * deep]]) * f + up
                rows = [[p + [side * w, 0, 0] for w in (-0.022, 0.022)][::side] for p in path]
                self.cloth(rows, material, 0, False, crease=80, far=(0, 2, 3, 4, 6), coarse=[0, 1])

    # ---- Heads ----

    def face(self, skin="skin", hair=None, beard=None, brows="hair", glasses=None, mask=None, ears=True, stern=0.0, rings=None):
        """A head that looks ahead. The neck comes with it. rings: a head of its own shape. mask: anything but None leaves out nose, lips and eyes."""
        up = np.array([0, self.bones.stilts, 0])
        o = self.bones.neck - up
        with self.of(HEAD), self.turned(o + up, np.eye(3)):
            self.skin([[0, -0.055, -0.004], [0, 0.055, 0.004]], [(0.058, 0.060), (0.054, 0.058)], skin, 8, far=(0, 1))
            # From the chin to the crown: half the width, how far the front and the back are.
            rings = rings or HEAD_RINGS
            rows = []
            for y, w, f, back in rings:
                t = np.linspace(0, 2 * np.pi, 14, endpoint=False) + np.pi / 14
                c, s = np.cos(t), np.sin(t)
                rows.append(np.stack([w * np.sign(c) * abs(c) ** 0.88, np.full(14, y), (f + back) / 2 + (f - back) / 2 * np.sign(s) * abs(s) ** 0.92], 1)[::-1])
            self.cloth(rows, skin, 0, True, True, 70, far=(0, 2, 5, 7, 8))
            if not mask:
                # Nose, lips, brows and eyes.
                self.solid([[[-0.017, 0.100, 0.104], [0, 0.094, 0.137], [0, 0.156, 0.108]], [[0, 0.094, 0.137], [0.017, 0.100, 0.104], [0, 0.156, 0.108]], [[0.017, 0.100, 0.104], [0, 0.094, 0.137], [-0.017, 0.100, 0.104]]], skin)
                with self.baked():
                    self.around([[-0.024, 0.066, 0.100], [0, 0.068, 0.111], [0.024, 0.066, 0.100]], [0.005, 0.0085, 0.005], "lip", 8, toward=UP)
                    self.around([[-0.016, 0.104, 0.112], [0.016, 0.104, 0.112]], [0.013, 0.013], skin, 8, toward=UP)
                    for side in (-1, 1):
                        self.ball([side * 0.034, 0.145, 0.092], [0.017, 0.0095, 0.014], "eye", 10, 6)
                        self.ball([side * 0.034, 0.145, 0.102], [0.0068, 0.0075, 0.0055], "pupil", 8, 5)
                        self.around([[side * 0.012, 0.166 - stern * 0.004, 0.107], [side * 0.036, 0.172, 0.103], [side * 0.058, 0.164, 0.084]], [0.0065, 0.0075, 0.005], brows, 6, toward=UP)
                        self.around([[side * 0.016, 0.156, 0.103], [side * 0.036, 0.159, 0.101], [side * 0.054, 0.153, 0.086]], [0.006, 0.006, 0.005], skin, 6, toward=UP)
                        self.ball([side * 0.043, 0.104, 0.070], [0.032, 0.030, 0.026], skin, 8, 6)
            if ears and not mask:
                for side in (-1, 1):
                    self.ball([side * 0.092, 0.135, -0.012], [0.012, 0.032, 0.022], skin, 6, 4)
            if hair:
                self.hair(hair)
            if beard:
                self.beard(beard)
            if glasses:
                self.goggles(glasses)
            if mask == "cloth":
                self.mask()
                self.eyes()

    def beard(self, material="hair", long=0.0):
        """On his cheeks and chin. long: how far it hangs down. Made at the head."""
        rows = [[[w * np.sin(u), y - long * max(0, np.cos(u)) * (y < 0.05), -0.004 + d * np.cos(u)] for u in np.linspace(-1.75, 1.75, 9)] for y, w, d in ((0.006, 0.036, 0.094), (0.022, 0.066, 0.122), (0.052, 0.080, 0.128), (0.080, 0.087, 0.118), (0.118, 0.091, 0.078))]
        rows = np.array(rows)
        rows[3:, 2:7, 1] -= [[0.012, 0.020, 0.024, 0.020, 0.012], [0.032, 0.046, 0.048, 0.046, 0.032]]
        self.cloth(rows, material, 0.004, False, far=(0, 2, 4))

    def moustache(self, material="hair"):
        for side in (-1, 1):
            self.around([[0, 0.083, 0.116], [side * 0.022, 0.080, 0.113], [side * 0.046, 0.066, 0.096]], [(0.008, 0.007), (0.010, 0.008), (0.004, 0.004)], material, 6, toward=UP)

    def mask(self, material="scarf"):
        """A cloth over nose and mouth."""
        rows = [[[w * np.sin(u), y, -0.006 + d * np.cos(u)] for u in np.linspace(0, 2 * np.pi, 12, endpoint=False)] for y, w, d in ((-0.030, 0.076, 0.082), (0.020, 0.074, 0.106), (0.070, 0.084, 0.126), (0.112, 0.092, 0.122), (0.128, 0.093, 0.114))]
        self.cloth(rows, material, 0.007, True, far=(0, 2, 4))

    def spectacles(self, frame="gunmetal"):
        for side in (-1, 1):
            ring = [[side * 0.037 + 0.023 * np.cos(a), 0.146 + 0.019 * np.sin(a), 0.121] for a in np.linspace(0, 2 * np.pi, 9)]
            self.hose(ring, 0.0036, frame, 4)
            self.disc([side * 0.037, 0.146, 0.1195], [0, 0, 1], 0.021, "visor", 8)
            self.hose([[side * 0.060, 0.148, 0.120], [side * 0.094, 0.150, 0.030]], 0.0036, frame, 4)

    def leaves(self, material="leaf", count=16, seed=1, wide=0.142, deep=0.162, top=0.312):
        """Twigs behind the net of a helmet."""
        rng = np.random.default_rng(seed)
        for n in range(count):
            u, t = n * 2.4 + rng.uniform(-0.3, 0.3), rng.uniform(0.25, 0.95)
            if abs(np.sin(u)) < 0.30 and np.cos(u) > 0:
                continue
            r = np.cos(t * np.pi / 2) ** 0.7
            at = np.array([wide * r * np.sin(u), 0.150 + (top - 0.150) * np.sin(t * np.pi / 2), -0.008 + deep * r * np.cos(u)])
            out = unit(at - [0, 0.12, 0])
            way = unit(out * 0.55 + rng.uniform(-1, 1, 3) * 0.8)
            side, long = unit(np.cross(way, out)) * rng.uniform(0.012, 0.020), rng.uniform(0.050, 0.085)
            a, b, c = at - out * 0.004, at + way * long * 0.5 + out * 0.012, at + way * long
            self.solid([[a, b - side, c], [a, c, b + side], [a, c, b - side], [a, b + side, c]], material)

    def heads(self, who, stern=0.0):
        """One head for each man of a squad: who says whose it is (see just) and how it is built. From far away they share the usual one."""
        with self.only(2, 3):
            self.face(stern=stern)
        with self.only(0, 1):
            for which, build in who.items():
                jaw, wide, chin, brows = dict(broad=(1.13, 1.04, 0.004, "hair"), lean=(0.90, 0.95, -0.004, "hair_fair"), old=(1.02, 0.99, 0.008, "hair_grey"))[build]
                rings = [(y - (0.010 if build == "lean" and y < 0.05 else 0), w * (jaw if y < 0.08 else wide), f + (chin if y < 0.05 else 0), b) for y, w, f, b in HEAD_RINGS]
                with self.just(which):
                    self.face(stern=stern + (0.8 if build == "old" else 0), brows=brows, rings=rings)
                    if build == "old":    # furrows beside nose and mouth, and across the brow
                        with self.of(HEAD), self.turned(self.bones.neck, np.eye(3)), self.baked():
                            for side in (-1, 1):
                                self.hose([[side * 0.024, 0.104, 0.109], [side * 0.036, 0.080, 0.105], [side * 0.038, 0.060, 0.098]], 0.0028, "lip", 5)
                            self.hose([[-0.045, 0.186, 0.096], [0, 0.190, 0.104], [0.045, 0.186, 0.096]], 0.0024, "lip", 5)

    def character(self, skin, brow, hair=None, rings=None, brows=(0.0, 0.0), smile=(0.0, 0.0), wide=0.028, lips="lip", nose=1.0, lash=0.0035):
        """The face of somebody whom one knows again: large eyes, strong brows and lips are shapes of their own, so they are left in the far model too.
        skin: a paint of paint.py with its own colour, not that of the country. brows, smile: how much the left and the right side are lifted."""
        rings = rings or HEAD_RINGS
        self.face(skin, hair, mask="own", rings=rings)
        rows = np.array(rings)

        def on(x, y, lift):
            """A place on the face, a little before it."""
            w, front, back = (np.interp(y, rows[:, 0], rows[:, k]) for k in (1, 2, 3))
            c = min(1, abs(x) / w) ** (1 / 0.88)
            return np.array([x, y, (front + back) / 2 + (front - back) / 2 * np.sqrt(max(0, 1 - c * c)) ** 0.92 + lift])

        def patch(points, material, lift):
            points = np.asarray(points, float)
            after = np.roll(points, -1, 0)
            turns = (points[:, 0] * after[:, 1] - points[:, 1] * after[:, 0]).sum()
            points = points if turns > 0 else points[::-1]
            middle, ring = on(*points.mean(0), lift), [on(*p, lift) for p in points]
            self.solid([[middle, ring[n], ring[(n + 1) % len(ring)]] for n in range(len(ring))], material)
        strip = lambda line, thick: [(x, y + t) for (x, y), t in zip(line, thick)] + [(x, y - t) for (x, y), t in list(zip(line, thick))[::-1]]
        with self.of(HEAD), self.turned(self.bones.neck, np.eye(3)):
            for side in (-1, 1):
                self.ball([side * 0.092, 0.135, -0.012], [0.012, 0.032, 0.022], skin, 6, 4)
            tip, root = [0, 0.099, 0.112 + 0.028 * nose], [0, 0.156, 0.106]
            l, r, low = [-0.019 * nose, 0.098, 0.103], [0.019 * nose, 0.098, 0.103], [0, 0.088, 0.108]
            self.solid([[l, tip, root], [tip, r, root], [l, low, tip], [low, r, tip]], skin)
            for side, up in ((1, brows[0]), (-1, brows[1])):
                f = np.array([side, 1])
                for levels, more, off in (((0, 1), 1.0, 0.0), ((2, 3), 1.32, 0.004)):    # from afar they are larger still
                    with self.only(*levels):
                        middle = np.array([0.037 + off, 0.147])
                        white = np.array([(0.012, 0.142), (0.022, 0.158), (0.040, 0.163), (0.057, 0.155), (0.062, 0.147), (0.048, 0.134), (0.026, 0.132)])
                        patch(((white - [0.037, 0.147]) * more + middle) * f, "eye_clear", 0.0035)
                        patch((np.array([(0.0098 * np.cos(a), 0.0118 * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 6, endpoint=False)]) * more + middle + [0, 0.001]) * f, "pupil", 0.0065)
                        patch(np.array(strip([(0.012, 0.176 + up * 0.5 + off), (0.036, 0.184 + up + off), (0.064, 0.173 + up * 0.8 + off)], np.array([0.0070, 0.0065, 0.0025]) * more)) * f, brow, 0.0060)
                with self.only(0, 1):
                    patch(np.array(strip([(0.011, 0.145), (0.022, 0.160), (0.040, 0.165), (0.058, 0.157), (0.067, 0.150 + lash)], (0.0015, lash, lash, lash, 0.0012))) * f, "pupil", 0.0072)
                    patch((np.array([(-0.003, 0), (0, -0.003), (0.003, 0), (0, 0.003)]) + [side * 0.037 + 0.004, 0.153]), "eye_clear", 0.0090)
            a, b = smile
            patch([(-wide, 0.064 + b), (-0.011, 0.0735), (0, 0.0710), (0.011, 0.0735), (wide, 0.064 + a), (0.012, 0.0555), (-0.012, 0.0555)], lips, 0.0050)
            with self.only(0, 1):
                patch(strip([(-wide - 0.004, 0.066 + b * 1.25), (-0.012, 0.0645), (0.012, 0.0645), (wide + 0.004, 0.066 + a * 1.25)], (0.0010, 0.0014, 0.0014, 0.0010)), "mouth", 0.0070)

    def eyes(self):
        with self.baked():
            for side in (-1, 1):
                self.ball([side * 0.034, 0.145, 0.094], [0.017, 0.0095, 0.014], "eye", 10, 6)
                self.ball([side * 0.034, 0.145, 0.104], [0.0068, 0.0075, 0.0055], "pupil", 8, 5)

    def hair(self, material="hair", low=0.12, front=0.205, full=1.0, tail=False):
        rows = []
        for k, t in enumerate(np.linspace(0, 1, 6)):
            row = []
            for u in np.linspace(0, 2 * np.pi, 14, endpoint=False):
                rim = low + (front - low) * max(0, np.cos(u)) ** 0.5 if np.cos(u) > 0 else low - 0.05 * -np.cos(u)
                r = np.cos(t * np.pi / 2) ** 0.62 if t < 1 else 0.02
                row.append([0.098 * full * r * np.sin(u), rim + (0.283 * full - rim) * np.sin(t * np.pi / 2), -0.006 + 0.117 * full * r * np.cos(u)])
            rows.append(row)
        self.cloth(rows, material, 0.005, True, far=(0, 2, 5), long=3)

    def goggles(self, glass="visor", y=0.147, frame="gunmetal", high=0.030, strap=None):
        """Glasses from one side to the other."""
        band = lambda yy, r: [[r * 0.092 * np.sin(u), yy, -0.004 + r * 0.112 * np.cos(u)] for u in np.linspace(-1.2, 1.2, 7)]
        self.cloth([band(y - high, 1.02), band(y - high * 0.6, 1.11), band(y + high * 0.7, 1.12), band(y + high, 1.04)], glass, 0, False, crease=80, far=(0, 1, 3), coarse=[0, 2, 4, 6])
        with self.baked():
            for yy in (y - high, y + high):
                self.hose([[1.06 * p[0], p[1], p[2] * 1.05] for p in band(yy, 1.04)], 0.0055, frame, 6)
        if strap:
            self.cloth([[[0.115 * np.sin(u), y - 0.012 + h, -0.008 + 0.128 * np.cos(u)] for u in np.linspace(1.1, 2 * np.pi - 1.1, 9)] for h in (0, 0.028)], strap, 0, False, far=(0, 1))

    def helmet(self, material, wide=0.134, deep=0.156, top=0.305, front=0.186, back=0.125, side=0.128, brim=0.0, flat=0.72, sides=16, rim="gunmetal", inner=True, middle=-0.008, back_out=0.0):
        """A dome that is cut higher over the face than at the back. brim: how far its edge stands out."""
        rows = []
        steps = np.linspace(0, 1, 6)
        for t in steps:
            row = []
            for u in np.linspace(0, 2 * np.pi, sides, endpoint=False) + np.pi / sides:
                c = np.cos(u)
                low = side + (front - side) * np.clip(c, 0, 1) ** 1.2 if c > 0 else side + (back - side) * (-c) ** 1.2
                r = np.cos(t * np.pi / 2) ** flat if t < 1 else 0.02
                grow = 1 + (back_out * max(0, -c) * (1 - t) ** 2)
                row.append([wide * r * np.sin(u), low + (top - low) * np.sin(t * np.pi / 2), middle + deep * grow * r * c])
            rows.append(row)
        if brim:
            first = np.array(rows[0])
            out = first.copy()
            out[:, [0, 2]] = (first[:, [0, 2]] - [0, middle]) * (1 + brim / wide) + [0, middle]
            out[:, 1] -= brim * 0.45
            rows = [out.tolist()] + rows
        self.cloth(rows, material, 0, True, far=(0, 2, 4, 5) if not brim else (0, 1, 3, 5, 6), crease=62)
        edge = np.array(rows[0])
        if inner:
            small = edge.copy()
            small[:, [0, 2]] = (edge[:, [0, 2]] - [0, middle]) * 0.90 + [0, middle]
            small[:, 1] += 0.012
            self.cloth([small, edge], "dark", 0, True, crease=80, far=(0, 1), inside=True)
        with self.baked():
            self.hose([*edge, edge[0]], 0.006, rim, 6)
        return np.array(rows)

    def band(self, material, wide=0.034, top=0.309, deep=0.159, start=-1.15, end=1.2, middle=-0.008, flat=0.72, low=0.13):
        """A stripe over the helmet from front to back: seen from above, it says whose man he is."""
        rows = []
        for a in np.linspace(start, end, 8):
            y = low + (top - low) * np.cos(a) ** (1 if abs(a) < 1.5 else 1)
            z = middle - deep * np.sign(a) * abs(np.sin(a)) ** flat if flat != 1 else middle - deep * np.sin(a)
            rows.append([[x, y, z] for x in (-wide, wide)][::-1])
        self.cloth(rows, material, 0, False, crease=80, far=(0, 2, 4, 5, 7), coarse=[0, 1])


def wrinkle(grid, deep, closed, seed, long=0.0):
    """Folds of cloth: ridges that run around a limb where it bends, and hang down on a coat (long above 0)."""
    down = np.roll(grid, -1, 0) - grid
    down[-1] = down[-2]
    side = np.roll(grid, -1, 1) - grid
    if not closed:
        side[:, -1] = side[:, -2]
    out = np.cross(side, down)
    out /= np.maximum(np.linalg.norm(out, axis=2), 1e-9)[..., None]
    middle = grid.mean((0, 1))
    if ((grid - grid.mean(1, keepdims=True)) * out).sum() < 0 and closed or not closed and (out * (grid - middle * [0, 1, 0])).sum() < 0:
        out = -out
    # In the direction of the limb the folds are short, around it they are long.
    axis = unit(grid[-1].mean(0) - grid[0].mean(0))
    along = (grid @ axis)[..., None] * axis
    if long:
        places = along * 0.22 + (grid - along) * 1.0
        size = 0.085
    else:
        places = along * 1.0 + (grid - along) * 0.42
        size = 0.075
    slant = (grid @ np.roll(axis, 1))[..., None] * axis * 0.5
    a = noise(places + slant, size, seed, 2)
    b = noise(places - slant, size * 1.7, seed + 5, 2)
    ridge = lambda n: 1 - np.abs(n * 2 - 1) * 1.6
    lift = 0.6 * ridge(a).clip(-0.4) + 0.55 * ridge(b).clip(-0.4) - 0.62
    ends = np.minimum(np.arange(len(grid)), np.arange(len(grid))[::-1]) / max(1, len(grid) - 1)
    lift = lift * np.clip(ends * 14, 0.15, 1)[:, None]
    return grid + out * (deep * lift)[..., None]
