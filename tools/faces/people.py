"""The ten commanders. All of them are invented; nobody is made after a real person."""
import numpy as np
import cloth as C
import hair as H
import stage
from bust import Bust, mix, noise
from sculpt import ask, ball, block, curve, cut, join, meet, rod, soft, step, stroke, tube, turn
from stage import linear, material

NATO, SOVIET = "#4aa8ff", "#ff5a30"
ALL = {}


def person(name):
    def keep(f):
        ALL[name] = f
        return f
    return keep


def moods(mood, calm, content, beaten, talk=0.62, **blink):
    """The knobs of a mood. "content-talk" is the glad face that speaks, "beaten-blink" the beaten one with closed eyes."""
    beaten = {**beaten, "sad": beaten.get("sad", 0) + 0.30, "shut": 0.22}
    base, _, does = mood.rpartition("-") if "-" in mood else (mood, "", "") if mood in ("calm", "content", "beaten") else ("calm", "", mood)
    k = {"calm": calm, "content": content, "beaten": beaten}[base]
    if does == "blink":
        return {**k, "shut": 1.0, **blink}
    if does == "talk":      # who laughs with an open mouth closes it to speak
        return {**k, "open": 0.25 if k.get("open", 0) > 0.4 else talk, "smile": k.get("smile", 0) * (0.6 if base == "calm" else 0.85)}
    return k


def greyed(colour, part):
    """Some hairs are grey: part(points) says how many of them."""
    def f(at, col, rng):
        g = rng.random(len(at)) < part(at)
        col = col.copy()
        col[g] = linear(colour)
        return col
    return f


@person("russia")
def gleb(mood, size, samples, path, part=None):
    k = dict(wide=1.10, long=1.05, skull=0.98, jaw=1.14, chin=1.25, chinout=0.35, chinlong=0.4, cheek=1.05, hollow=0.35, neck=1.34, fat=0.12, brow=1.5, browlow=0.35, eyehigh=0.80, eyewide=0.92, hood=0.55,
             nose=1.12, nosewide=1.25, nosebend=0.25, bridge=1.10, mouth=1.06, lips=0.72, age=0.85, ears=1.12, adam=0.6)
    k.update(moods(mood, dict(frown=0.25, look=(0, 0)), dict(smile=0.62, squint=0.25, lift=0.15, look=(0, 0)), dict(sad=0.65, press=0.4, look=(0, -10))))
    b = Bust(size, samples, k, pose=(8, 5, -1), seed=3, mood=mood, body=-5, sink=1.0)
    crop = H.scalp(line=6.9, temple=1.5, side=1.9)
    beard = lambda v: step(-3.9, -5.9, v[:, 2] - 0.62 * np.maximum(np.abs(v[:, 0]) - 3.4, 0)) * step(-0.05, 0.12, off_lips(b, v)) * step(-1.0, 1.2, v[:, 1]) * step(-14.0, -11.8, v[:, 2])
    b.skin("#d39a7c", "#a8645a", red="#c8523a", much=0.42, shade=lambda v: 0.55 * beard(v), shaded="#6d6a70", scalps=lambda v: 0.55 * crop(v), scalpcolour="#6f6a68")
    b.eyes("#7d97a6", pupil=0.34)
    back = lambda p, t: np.stack([0.12 * p[:, 0], -np.ones(len(p)), 0.25 + 0 * p[:, 0]], -1)
    b.hair(crop, 26000, back, 0.95, lambda p, t: 0.05 + 0.42 * t, "#8d8984", guides=1500, steps=5, clump=0.15, stray=0.10, thick=0.015, grey=greyed("#e6e2dc", lambda at: 0.55))
    whole_beard(b, beard, 26000, 1.5, 1.5, "#8a8178", greyed("#f1ece4", lambda at: 0.50 + 0.25 * step(2.5, 0.5, np.abs(at[:, 0]))))
    b.brows("#7c756e", 620, thick=0.62, length=1.25, wild=0.28, size=0.019, grey=greyed("#d8d2ca", lambda at: 0.35))
    b.lashes(0.30, 60)
    b.teeth()

    body = C.torso(17.5, 1.05, -0.5, 1.12)
    coat = material("coat", attribute="tone", rough=0.85, sheen=0.35, bump=[("noise", 4.0, 0.10), ("noise", 22.0, 0.05)])
    b.piece(lambda p: body(p) - C.folds(p, 1.4, 1.0) - 0.25, (-30, -14, -48), (30, 18, -12), coat, lambda v: linear("#4b5158") * (1 + 0.10 * noise(v, 1.1))[:, None], 0.28)
    # the great collar of fur
    def fur(p):
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1)
        d = tube(q, curve([(0, -9.5, -13.5), (6.5, -7.5, -14.0), (11.0, -1.5, -17.0), (10.6, 5.5, -21.5), (7.6, 10.5, -28.0), (5.4, 12.5, -36.0)], 4), 3.4)
        return d + 0.35 * np.sin(q[:, 0] * 1.3 + q[:, 2] * 0.9) * np.sin(q[:, 1] * 1.1 + 1)
    v, f, n = b.piece(fur, (-16, -14, -42), (16, 17, -8), material("under", "#2b241f", rough=0.9), None, 0.35)
    keep, b.verts, b.faces = (b.verts, b.faces), v, f
    b.hair(lambda p: np.ones(len(p)), 60000, lambda p, t: np.stack([0.5 * np.sign(p[:, 0]), 0.6 + 0 * p[:, 0], -0.9 + 0 * p[:, 0]], -1) + 1.1 * nrm(fur, p), 2.4, lambda p, t: 0.1 + 1.5 * t, "#4a3a2e", guides=2600, steps=7, clump=0.75, stray=0.25, thick=0.017, on=fur, moves=False, grey=greyed("#8c7a68", lambda at: 0.3), vary=0.35)
    b.verts, b.faces = keep
    b.boards(lambda p: body(p) - 0.3, "#3a4048", at=(10.6, 18.4), middle=0.5)
    # the scarf of his sister
    red = material("wool", attribute="tone", rough=0.95, sheen=0.6, bump=[("noise", 26.0, 0.10)])
    for pts, r in (([(-1.0, -8.8, -10.8), (-7.4, -4.5, -11.6), (-7.8, 2.0, -14.0), (-3.0, 6.6, -16.6), (3.4, 6.8, -16.9), (7.8, 2.2, -14.2), (7.4, -4.5, -11.6), (1.0, -8.8, -10.8)], 3.1),
                   ([(-9.2, -1.5, -15.0), (-6.5, 6.0, -18.2), (0.5, 9.4, -20.8), (6.0, 7.6, -19.6), (9.2, 1.0, -16.4)], 3.2), ([(1.0, 9.6, -20.6), (2.4, 12.6, -24.5), (2.6, 14.0, -31.0), (3.4, 14.4, -42.0)], 3.6)):
        s = C.loop(pts, r, ribs=0.16, flat=0.55, many=5)

        def wool(v, s=s):
            u, _ = s.where(v)
            band = np.sin(u * 0.62 + 0.4)
            c = mix(np.ones((len(v), 3)) * linear("#a8261d"), linear("#e2d2ae"), step(0.80, 0.86, band) * step(0.99, 0.965, band))
            return c * (1 + 0.14 * noise(v, 0.3))[:, None]
        b.piece(s, np.min(pts, 0) - r - 0.6, np.max(pts, 0) + r + 0.6, red, wool, 0.13 if not C_QUICK else 0.22)
    b.light(SOVIET, keyfrom=(-58, 55, 46), fill="#6d86a4", fillpower=0.5, second=0.32)
    b.shoot(path, part)


@person("france")
def solene(mood, size, samples, path, part=None):
    k = dict(arch=1.35, wide=0.92, long=1.0, skull=0.97, jaw=0.84, chin=0.8, chinlong=-0.1, cheek=1.22, hollow=0.6, neck=0.80, brow=0.62, browlow=-0.12, eyehigh=1.0, eyewide=1.04, eyetilt=0.10, hood=0.30, fold=0.34,
             noselong=-0.30, nose=1.08, nosewide=0.84, nosebend=0.3, bridge=1.0, nosetip=0.85, mouth=0.92, lips=0.72, age=0.52, ears=0.9)
    k.update(moods(mood, dict(liftone=0.55, smirk=0.22, squint=0.12, look=(0, 0)), dict(smile=0.60, smirk=0.20, squint=0.22, liftone=0.3, look=(0, 0)), dict(sad=0.45, lift=0.2, look=(0, -12))))
    b = Bust(size, samples, k, pose=(-9, -2, 4), seed=5, mood=mood, body=-18, sink=2.2)
    line = H.scalp(line=5.7, temple=0.3, side=2.5, nape=-7.5)
    b.skin("#e2ad8c", "#a04444", red="#cf5a44", much=0.40, under=0.34, spots=1.0, lid="#2b1a1a", scalps=line, scalpcolour="#2c1710",
           extra=lambda v, c: mix(c, c * np.array([0.60, 0.50, 0.55]), 0.5 * soft(np.abs(v), (3.3, 8.2, 0.75), (1.5, 1.8, 0.5))))
    b.eyes("#5f7d6a", pupil=0.36)
    parted = 2.2

    def way(p, t):
        s = np.where(p[:, 0] > parted, 1.0, -1.0)
        side = step(9.5, 3.0, p[:, 2])
        knot = np.array([-0.5, -7.5, 8.6], np.float32) - p
        first = np.stack([s * 0.9 * (1 - side), -0.9 + 0 * s, 0.30 - 0.5 * side], -1)
        k = min(1.0, t * 2.2)
        return first * (1 - k) + k * knot / np.maximum(np.linalg.norm(knot, axis=1, keepdims=True), 1e-6)
    streak = greyed("#d9d2c8", lambda at: 0.06 + 0.85 * np.exp(-((at[:, 0] - parted - 1.3) / 0.55) ** 2) * step(4, 7, at[:, 2]))
    b.hair(line, 60000, way, lambda s: 0.98 * np.linalg.norm(s - np.array([-0.5, -7.5, 8.6]), axis=1), lambda p, t: 0.10 + 1.25 * np.sin(np.minimum(t * 2.2, 1.57)) * step(1.5, 7.0, p[:, 2]) + 0.35 * np.minimum(t * 3, 1), "#5a2c1a", guides=900, steps=16, clump=0.62, stray=0.07, thick=0.014, grey=streak, rough=0.26, stiff=0.15, cutoff=0.1, inside=free_ear(b))
    # the knot
    knot = lambda p: ball(p, (-0.5, -9.4, 9.2), (4.4, 3.8, 3.7))
    keep = b.verts, b.faces
    b.verts, b.faces, _ = b.piece(knot, (-7, -15, 3), (6, -4, 15), material("under", "#2c1710"), None, 0.3, True)
    b.hair(lambda p: np.ones(len(p)), 16000, lambda p, t: np.stack([p[:, 2] - 9.2, 0.3 + 0 * t * p[:, 0], -(p[:, 0] + 0.5)], -1), 8.0, lambda p, t: 0.1 + 0.6 * np.sin(t * 3.1), "#5a2c1a", guides=500, clump=0.7, stray=0.10, thick=0.014, on=knot, rough=0.26, grey=streak)
    b.verts, b.faces = keep
    b.brows("#43241a", 460, thick=0.30, length=0.95, wild=0.10, size=0.015)
    b.lashes(0.55, 110, 0.4)
    b.teeth()
    for s in (-1, 1):
        b.piece(lambda p: ball(p, (s * 7.0, -0.2, -3.9), 0.42), (s * 7 - 1, -2, -5), (s * 7 + 1, 2, -3), material("pearl", "#f4ece0", rough=0.12, coat=0.8), None, 0.06, True)
    # the pencil
    a, z = np.array([8.6, 5.2, 3.0]), np.array([8.9, -8.0, 1.2])
    b.piece(lambda p: rod(p, a, z, 0.36), (6, -10, -1), (11, 7, 6), material("pencil", "#c8322b", rough=0.3, coat=0.5), None, 0.10, True)
    b.piece(lambda p: rod(p, a + (z - a) * -0.12, a, 0.05, 0.35), (6, 3, 0), (11, 9, 6), material("cedar", "#d8b078", rough=0.7), None, 0.06, True)
    b.piece(lambda p: rod(p, a + (z - a) * -0.135, a + (z - a) * -0.08, 0.03, 0.17), (6, 3, 0), (11, 9, 6), material("lead", "#22262b", rough=0.4), None, 0.05, True)

    body = C.torso(14.2, 0.92, -0.6, 0.90, bust=0.7)
    navy = material("navy", attribute="tone", rough=0.78, sheen=0.4, bump=[("noise", 24.0, 0.05)])
    cloth = lambda v: linear("#22355c") * (1 + 0.10 * noise(v, 1.3))[:, None]
    low, high = (-26, -13, -48), (26, 18, -9)
    b.piece(lambda p: body(p) - C.folds(p, 0.8, 2.0) - 0.2, low, high, navy, cloth, 0.28)
    flap = lambda p: np.maximum(np.abs(body(p) - 0.55) - 0.28, np.maximum(-p[:, 0] - 1.6 - 0.16 * (p[:, 2] + 18), p[:, 0] - 26))
    b.piece(flap, low, high, navy, cloth, 0.24)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 6.0, -0.10, -20.5, -12.2, 0.42, gap=0.6, flare=0.10, front=1.6), (-11, -12, -23), (11, 11, -8), navy, cloth, 0.14)
    silk = material("silk", "#efe6d6", rough=0.42, sheen=0.5)
    b.piece(lambda p: C.ring(p, (0, -2.7, 0), 5.0, -0.10, -21.0, -12.6, 0.5, front=1.0) - 0.16 * np.sin(p[:, 2] * 3.2 + 0.9 * np.sin(p[:, 0] * 0.7)), (-9, -12, -23), (9, 10, -8), silk, None, 0.14)
    brass = material("brass", "#d8a840", rough=0.26, metal=1.0)
    for z in (-25.0, -31.5, -38.0):
        for x in (-4.6, 5.4):
            f = float(H.settle(body, np.array([x], np.float32), np.array([z], np.float32))[0]) + 0.8
            b.piece(lambda p: ball(p, (x, f, z), (1.0, 0.45, 1.0)) - 0.05 * np.cos(4 * np.hypot(p[:, 0] - x, p[:, 2] - z)), (x - 1.5, f - 1.2, z - 1.5), (x + 1.5, f + 1.2, z + 1.5), brass, None, 0.08)
    b.boards(lambda p: body(p) - 0.2, "#22355c", at=(8.2, 15.0), wide=2.7, middle=0.4, over=0.75)
    b.light(NATO, keyfrom=(56, 60, 46))
    b.shoot(path, part)


@person("egypt")
def hatem(mood, size, samples, path, part=None):
    k = dict(wide=1.12, long=0.97, skull=1.0, jaw=1.12, chin=1.12, cheek=1.15, neck=1.15, fat=0.8, brow=1.15, browlow=0.0, eyehigh=0.98, eyewide=0.98, hood=0.25, nose=1.12, nosewide=1.28, nosebend=0.18, nosetip=1.15, mouth=1.12, lips=1.05, age=0.62, ears=1.08)
    k.update(moods(mood, dict(smile=0.60, squint=0.18, lift=0.55, look=(0, 0)), dict(smile=1.0, squint=0.55, lift=0.5, open=1.15, look=(0, 0)), dict(sad=0.55, lift=0.45, smile=0.10, look=(0, -8)), shut=0.95, talk=1.25))
    b = Bust(size, samples, k, pose=(-16, 2, 8), seed=8, mood=mood, body=10, sink=1.2)
    line = H.scalp(line=7.2, temple=1.2, side=1.9)
    beard = lambda v: step(-4.0, -6.4, v[:, 2] - 0.8 * np.maximum(np.abs(v[:, 0]) - 4.2, 0)) * step(-1.0, 1.2, v[:, 1]) * step(-14.0, -11.8, v[:, 2])

    def spot(v, c):
        n = noise(v, 0.5, 2.0) * 0.35
        d = np.minimum(np.hypot((v[:, 0] + 4.7) / 1.25, (v[:, 2] + 3.6) / 0.75) + n, np.hypot(v[:, 0] + 6.0, v[:, 2] + 5.2) / 0.42 + n)
        return mix(c, np.ones_like(c) * linear("#2f8fc0"), step(1.05, 0.9, d) * (v[:, 1] > 1))
    b.skin("#b57a50", "#8f4d40", red="#b8462c", much=0.36, shade=lambda v: 0.50 * beard(v), shaded="#4a4448", scalps=line, scalpcolour="#2b2422", extra=spot)
    b.eyes("#4a2a16", pupil=0.40)
    b.teeth()
    curls = dict(clump=0.85, curl=0.42, turns=2.2, stray=0.05, thick=0.015)
    b.hair(line, 30000, lambda p, t: np.stack([0.7 * np.sign(p[:, 0]), -0.4 + 0 * t * p[:, 0], 0.1 + 0 * p[:, 0]], -1), 3.0, lambda p, t: 0.1 + 0.9 * t, "#2a2220", guides=900, steps=16, grey=greyed("#b9b3ac", lambda at: 0.55), inside=free_ear(b), **curls)

    # the pride of the engineers
    glad = mood.startswith("content")
    moustache(b, 9000, "#2a211e", 0.62 if glad else 1.5, greyed("#cfc8c0", lambda at: 0.30), twist=1.9 if glad else 0.5 if mood.startswith("beaten") else 1.35)
    b.brows("#2a201c", 700, thick=0.55, length=1.2, wild=0.2, size=0.019, grey=greyed("#a59d96", lambda at: 0.15))
    b.lashes(0.40, 80)
    # the hat of the site, and the paint that was wet
    c = np.array([0, -0.8, 5.6], np.float32)
    lean = turn("x", 9)

    def hat(p):
        q = (p - c) @ lean + c
        o = ball(q, c, (9.5, 11.6, 9.4))
        i = ball(q, c, (9.0, 11.1, 8.9))
        d = np.maximum(np.maximum(o, -i), c[2] + 0.4 - q[:, 2])
        x = np.abs(q[:, 0])
        rib = np.maximum(np.maximum(ball(q, c, (10.0, 12.2, 10.0)), -i), np.maximum(np.minimum(x - 0.85, np.abs(x - 3.6) - 0.45), c[2] + 2.2 - q[:, 2]))
        d = join(d, rib, 0.35)
        r = np.sqrt((q[:, 0] / 9.4) ** 2 + ((q[:, 1] + 0.8) / 11.5) ** 2)
        out = 1.13 + 0.17 * step(2, 9, q[:, 1])
        z = c[2] + 0.35 - 0.10 * np.maximum(q[:, 1] - 8, 0)
        brim = np.maximum(np.maximum((r - out) * 9.5, (0.97 - r) * 9.5), np.abs(q[:, 2] - z) - 0.22)
        return join(d, brim, 0.5)

    def splash(v):
        base = mix(np.ones((len(v), 3)) * linear("#e8a417"), linear("#b8790c"), 0.5 * step(0.2, 0.8, noise(v, 1.8, 3.0)))
        n = noise(v, 0.8, 1.0) * 0.5
        d = np.hypot((v[:, 0] + 5.2) / 3.0, (v[:, 2] - 10.0) / 2.0) + n
        for x, z, r in ((-1.0, 12.5, 0.7), (-2.2, 9.2, 0.5), (-7.6, 7.6, 0.9), (4.8, 12.0, 0.5)):
            d = np.minimum(d, np.hypot(v[:, 0] - x, v[:, 2] - z) / r + n)
        return mix(base, linear("#2f8fc0"), step(1.02, 0.95, d) * (v[:, 1] > -3))
    b.piece(hat, (-14, -16, 3), (14, 17, 18), material("hat", attribute="tone", rough=0.34, coat=0.4, bump=[("noise", 1.5, 0.05)]), splash, 0.12 if not C_QUICK else 0.2, True)

    body = C.torso(16.6, 1.12, -0.6, 1.10)
    sand = material("sand", attribute="tone", rough=0.85, sheen=0.25, bump=[("noise", 20.0, 0.05)])
    cloth = lambda v: linear("#a8875a") * (1 + 0.12 * noise(v, 1.2))[:, None]
    low, high = (-29, -14, -48), (29, 20, -9)
    b.piece(body, low, high, material("shirt", "#d9d2c2", rough=0.8, bump=[("noise", 20.0, 0.04)]), None, 0.3)
    vee = lambda p: 2.4 + 0.30 * np.maximum(p[:, 2] + 34, 0) - np.abs(p[:, 0])
    b.piece(lambda p: meet(body(p) - C.folds(p, 1.3, 4.0) - 0.45, vee(p) * 0.9, 0.3), low, high, sand, cloth, 0.26)

    def lapel(p):
        x, z = np.abs(p[:, 0]), p[:, 2]
        v = -vee(p)
        out = 5.2 - 0.10 * np.abs(z + 24) - 1.6 * np.exp(-((z + 23.0) / 0.55) ** 2)
        return np.maximum(np.abs(body(p) - 1.05 - 0.05 * v) - 0.26, np.maximum(np.maximum(-v - 0.2, (v - out) * 0.9), np.maximum(z + 16.0, -40 - z)))
    b.piece(lapel, low, high, sand, cloth, 0.18)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 6.5, -0.16, -22.0, -13.6, 0.35, gap=0.9, flare=0.10, front=2.4), (-12, -13, -24), (12, 12, -8), material("shirt", "#e2dccd", rough=0.8, bump=[("noise", 20.0, 0.04)]), None, 0.14)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 7.2, -0.16, -21.5, -13.2, 0.45, gap=3.0, flare=0.14, front=3.6), (-12, -13, -24), (12, 12, -8), sand, cloth, 0.16)
    b.boards(lambda p: body(p) - 0.45, "#5a4426", at=(10.2, 17.6), middle=0.4)
    b.light(SOVIET, keyfrom=(52, 72, 26), key="#ffe6bf", power=1.15, eye=1.5)
    b.shoot(path, part)


def free_ear(b):
    """No hair lies over the ears: for the "inside" of Bust.hair."""
    return lambda p: -0.42 - ball(np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1), (7.9, -1.0, -1.0), (1.9, 2.0, 2.9))


def off_lips(b, v):
    """How far above or below the lips a place is."""
    w, line = b.head.mouthline(v[:, 0])
    z = np.where(v[:, 2] < 0, v[:, 2] / b.head.k["long"], v[:, 2])
    l, g = b.head.k["lips"], 0.62 * b.head.k["open"]
    t = np.sqrt(np.maximum(1 - (v[:, 0] / w) ** 2, 0))
    return np.where(np.abs(v[:, 0]) > w, 1.0, np.maximum(z - line - (0.62 * l + 0.5 * g) * t, line - (0.85 * l + 0.95 * g) * t - z))


def moustache(b, many, colour, long=1.5, grey=None, high=0.75, twist=1.25, thick=0.018):
    """It starts under the nose and goes out to both sides. twist: how much its ends turn up."""
    n = b.head.k["noselong"]

    def where(p):
        x, z = np.abs(p[:, 0]), p[:, 2] / b.head.k["long"]
        w, l = b.head.mouthline(p[:, 0])
        return step(3.9, 3.1, x) * step(-5.05 - n - 0.10 * x, -5.6 - n - 0.10 * x, z) * step(l + 0.20, l + 0.50, z) * (p[:, 1] > 6)
    b.hair(where, many, lambda p, t: np.stack([np.sign(p[:, 0]) * (0.75 + 0.6 * t), 0.28 - 0.5 * t + 0 * p[:, 0], -0.75 + twist * t * t + 0 * p[:, 0]], -1), lambda p: long + 0.42 * np.abs(p[:, 0]), lambda p, t: 0.10 + high * np.sin(np.minimum(t * 2.6, 2.4)), colour, guides=700, steps=9, clump=0.55, stray=0.08, thick=thick, cutoff=0.3, grey=grey)


def whole_beard(b, where, many, long, chin, colour, grey=None, thick=0.015, clump=0.35, curl=0.0, **more):
    """A beard that is longest at the chin, and a moustache in it."""
    def way(p, t):
        x = p[:, 0]
        up = (p[:, 2] > -7.0 * b.head.k["long"]) & (np.abs(x) < 3.2)
        return np.stack([np.where(up, np.sign(x) * (0.8 - 0.3 * t), -0.10 * x * t), np.where(up, 0.25, 0.45 - 0.5 * t), np.where(up, -0.7, -1.0)], -1)
    b.hair(where, many, way, lambda s: long * (0.55 + chin * soft(s, (0, 7.5, -11.0), (3.6, 5, 3.0))), lambda p, t: 0.03 + 0.55 * long * t * (0.45 + soft(p, (0, 8, -11.5), (4.5, 6, 3.5))), colour, guides=1600, steps=7, clump=clump, stray=0.10, thick=thick, grey=grey, cutoff=0.4, curl=curl, **more)


def closed(b, body, colour, buttons=(), rows=(-4.6, 5.4), edge=None, collar=(6.0, -20.5, -12.2, 1.6), gap=0.6, wear=0.8, seed=1.0, wide=30, mat=None, flapto=-1.6):
    """A coat that is buttoned, with a collar that stands. edge: the colour of a thin line along it."""
    m = mat or material("cloth", attribute="tone", rough=0.8, sheen=0.35, bump=[("noise", 22.0, 0.05)])
    tone = lambda v: linear(colour) * (1 + 0.10 * noise(v, 1.3))[:, None]
    low, high = (-wide, -14, -48), (wide, 20, -9)
    b.piece(lambda p: body(p) - C.folds(p, wear, seed) - 0.2, low, high, m, tone, 0.28)
    side = lambda p: -p[:, 0] + flapto - 0.16 * (p[:, 2] + 18)
    b.piece(lambda p: np.maximum(np.abs(body(p) - 0.55) - 0.28, np.maximum(side(p), p[:, 0] - 14 + 0.1 * p[:, 2])), low, high, m, tone, 0.24)
    r, l, h, f = collar
    ring = lambda p, more=0.0: C.ring(p, (0, -2.6, 0), r, -0.10, l, h + more, 0.42, gap=gap, flare=0.10, front=f)
    b.piece(ring, (-12, -12, -24), (12, 12, -8), m, tone, 0.14)
    if edge:
        e = material("edge", edge, rough=0.5, sheen=0.3)
        b.piece(lambda p: np.maximum(np.abs(body(p) - 0.62) - 0.30, np.abs(side(p) - 0.05) - 0.16), low, high, e, None, 0.13)
        b.piece(lambda p: np.maximum(ring(p, 0.22) - 0.05, -ring(p, -0.10) * 1.0 - 0.12 * 0) if False else rimof(ring, p), (-12, -12, -24), (12, 12, -8), e, None, 0.12)
    brass = material("brass", "#d8a840", rough=0.26, metal=1.0)
    for z in buttons:
        for x in rows:
            f = float(H.settle(body, np.array([x], np.float32), np.array([z], np.float32))[0]) + 0.85
            b.piece(lambda p: ball(p, (x, f, z), (1.0, 0.45, 1.0)) - 0.05 * np.cos(4 * np.hypot(p[:, 0] - x, p[:, 2] - z)), (x - 1.5, f - 1.2, z - 1.5), (x + 1.5, f + 1.2, z + 1.5), brass, None, 0.08)


def rimof(ring, p):
    """A cord along the upper edge of a collar."""
    up = np.array([0, 0, 0.42], np.float32)
    return np.maximum(ring(p - up * 0.6), -(ring(p + up) + 0.02) + 0.0) - 0.04


def opened(b, body, colour, shirt="#d9d2c2", wear=1.2, seed=4.0, deep=-34.0, slope=0.30, collar=7.2, mat=None, wide=30, lapels=5.2, under=None):
    """A jacket that is open at the neck, with a shirt below."""
    m = mat or material("cloth", attribute="tone", rough=0.85, sheen=0.25, bump=[("noise", 20.0, 0.05)])
    tone = lambda v: linear(colour) * (1 + 0.12 * noise(v, 1.2))[:, None]
    low, high = (-wide, -14, -48), (wide, 20, -9)
    linen = under or material("shirt", shirt, rough=0.8, bump=[("noise", 20.0, 0.04)])
    b.piece(body, low, high, linen, None, 0.3)
    vee = lambda p: 2.0 + slope * np.maximum(p[:, 2] - deep, 0) - np.abs(p[:, 0])
    b.piece(lambda p: meet(body(p) - C.folds(p, wear, seed) - 0.45, vee(p) * 0.9, 0.3), low, high, m, tone, 0.26)

    def lapel(p):
        z = p[:, 2]
        v = -vee(p)
        out = lapels - 0.10 * np.abs(z + 24) - 1.6 * np.exp(-((z + 23.0) / 0.55) ** 2)
        return np.maximum(np.abs(body(p) - 1.05 - 0.05 * v) - 0.26, np.maximum(np.maximum(-v - 0.2, (v - out) * 0.9), np.maximum(z + 16.0, -40 - z)))
    b.piece(lapel, low, high, m, tone, 0.18)
    if collar:
        b.piece(lambda p: C.ring(p, (0, -2.6, 0), collar, -0.16, -21.5, -13.2, 0.45, gap=3.0, flare=0.14, front=3.6), (-13, -13, -24), (13, 13, -8), m, tone, 0.16)
    return linen


@person("usa")
def loretta(mood, size, samples, path, part=None):
    k = dict(wide=1.03, long=1.0, skull=0.98, jaw=0.98, chin=1.0, cheek=1.25, neck=0.90, brow=0.75, eyehigh=1.0, eyewide=1.0, hood=0.30, socket=0.9, nose=1.0, noselong=-0.2, nosewide=1.32, nosetip=1.12, bridge=0.92, mouth=1.10, lips=1.32, lipout=0.15, age=0.55, ears=0.9)
    k.update(moods(mood, dict(smile=0.50, smirk=0.12, squint=0.12, lift=0.50, look=(0, 0)), dict(smile=0.95, open=0.70, squint=0.42, lift=0.3, look=(0, 0)), dict(sad=0.35, lift=0.5, press=0.2, smile=0.1, look=(0, -6)), shut=0.97))
    b = Bust(size, samples, k, pose=(20, -2, -6), seed=11, mood=mood, body=-14)
    line = H.scalp(line=6.6, temple=0.5, side=2.2)
    b.skin("#7e5139", "#87403c", red="#9c4030", much=0.24, under=0.25, rough=0.40, lid="#1c0f0b", scalps=line, scalpcolour="#5a514c")
    b.eyes("#3a1f10", pupil=0.42)
    b.teeth()
    b.hair(line, 52000, lambda p, t: 1.0 * nrm(b.head.skin, p) + np.array([0, -0.15, 0.30]), lambda s: 2.3 + 1.3 * step(3, 9, s[:, 2]), lambda p, t: 0.1 + 2.6 * t, "#8f8b8a", guides=1500, steps=14, clump=0.88, curl=0.36, turns=3.2, stray=0.05, thick=0.015, cutoff=0.2, grey=greyed("#eeeae6", lambda at: 0.62), vary=0.15)
    b.brows("#4a4240", 480, thick=0.38, length=0.9, wild=0.12, size=0.016, grey=greyed("#b8b2ae", lambda at: 0.35))
    b.lashes(0.52, 100, 0.35)
    # the headset that she mended herself
    shell = material("shell", "#3f5a4a", rough=0.35, coat=0.3)
    foam = material("foam", "#15171a", rough=0.9)
    steel = material("steel", "#b8bcc2", rough=0.25, metal=1.0)
    for s in (-1, 1):
        q = lambda p: p * np.array([s, 1, 1], np.float32)
        b.piece(lambda p: join(ball(q(p), (9.6, -0.8, -0.8), (1.5, 3.3, 4.1)), block(q(p), (10.4, -0.8, -0.8), (0.9, 1.9, 2.7), 0.8), 0.5), (-13, -6, -7), (13, 5, 6), shell, None, 0.12, True)
        b.piece(lambda p: ball(q(p), (8.4, -0.7, -0.8), (1.3, 3.6, 4.4)), (-13, -6, -7), (13, 5, 6), foam, None, 0.14, True)
    arc = curve([(-10.4, -0.8, 1.5), (-10.9, -1.0, 6.0), (-8.4, -1.2, 11.3), (0, -1.4, 14.3), (8.4, -1.2, 11.3), (10.9, -1.0, 6.0), (10.4, -0.8, 1.5)], 8)
    band = lambda p: tube(p * np.array([1, 0.42, 1], np.float32), arc * np.array([1, 0.42, 1]), 0.55)
    tape = lambda v: mix(np.ones((len(v), 3)) * linear("#23262b"), linear("#b9c2c8"), step(0.2, 0.0, np.abs(v[:, 0] + 5.4) - 1.7 + 0.2 * np.sin(v[:, 1] * 5)))
    b.piece(band, (-13, -5, 0), (13, 3, 18), material("band", attribute="tone", rough=0.4), tape, 0.12, True)
    boom = curve([(-9.8, 1.8, -3.0), (-8.6, 6.0, -6.4), (-5.6, 9.6, -8.6), (-3.4, 10.9, -8.9)], 5)
    b.piece(lambda p: tube(p, boom, 0.17), (-12, 0, -12), (0, 13, 0), steel, None, 0.08, True)
    b.piece(lambda p: rod(p, boom[-1], boom[-1] + np.array([1.3, 0.35, 0]), 0.62), (-6, 8, -11), (0, 13, -7), foam, None, 0.08, True)

    body = C.torso(15.2, 1.0, -0.6, 1.02, bust=0.8)
    leather = material("leather", attribute="tone", rough=0.42, coat=0.15, bump=[("cell", 2.2, 0.05), ("noise", 6.0, 0.08)])
    opened(b, body, "#5b3420", "#55686c", wear=1.7, seed=2.0, collar=0, mat=leather, deep=-40, slope=0.26)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 5.9, -0.18, -24, -16.4, 0.5, front=2.6, flare=0.22) - 0.05 * np.abs(np.sin(6 * np.arctan2(p[:, 0], p[:, 1]) * 3)), (-13, -13, -26), (13, 13, -10), material("rib", "#5d7276", rough=0.85), None, 0.14)
    fleece(b, "#e9dcc2", "#fff4dc", 2.9)
    b.boards(lambda p: body(p) - 0.45, "#2c3a4c", at=(9.6, 16.2), middle=0.8)
    b.light(NATO, keyfrom=(-54, 62, 44), key="#ffdcb0", power=1.3)
    b.shoot(path, part)


def fleece(b, colour, light, thick, line=None):
    """A wide collar of wool."""
    pts = curve(line or [(0, -9.0, -13.8), (6.5, -7.2, -14.4), (10.2, -1.5, -17.2), (9.6, 5.2, -21.5), (6.6, 9.8, -27.5), (4.2, 11.6, -35.0)], 4)

    def form(p):
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1)
        return tube(q, pts, thick) + 0.22 * np.sin(q[:, 0] * 1.7 + q[:, 2] * 1.3) * np.sin(q[:, 1] * 1.6 + 1)
    v, f, n = b.piece(form, (-16, -14, -42), (16, 17, -8), material("under", colour, rough=0.95), None, 0.3)
    keep, b.verts, b.faces = (b.verts, b.faces), v, f
    b.hair(lambda p: np.ones(len(p)), 60000, lambda p, t: nrm(form, p) + np.array([0, 0, -0.35]), 1.5, lambda p, t: 0.1 + 0.9 * t, colour, guides=3200, steps=9, clump=0.85, curl=0.26, turns=2.5, stray=0.08, thick=0.018, on=form, moves=False, grey=greyed(light, lambda at: 0.4), vary=0.12, rough=0.5)
    b.verts, b.faces = keep


@person("germany")
def henning(mood, size, samples, path, part=None):
    k = dict(wide=1.05, long=1.05, skull=1.0, jaw=1.12, chin=1.15, chinout=0.2, cheek=1.0, hollow=0.30, neck=1.08, brow=1.15, browlow=0.12, eyehigh=0.80, eyewide=0.95, hood=0.50, nose=1.08, nosewide=1.02, nosebend=0.05, mouth=1.0, lips=0.78, age=0.60, ears=1.05, adam=0.5)
    k.update(moods(mood, dict(press=0.2, lift=0.10, look=(0, 0)), dict(smile=0.75, squint=0.22, lift=0.30, look=(0, 0)), dict(sad=0.50, press=0.45, lift=0.15, look=(0, -9))))
    b = Bust(size, samples, k, pose=(-6, 1, 0), seed=21, mood=mood, body=6)
    line = H.scalp(line=7.4, temple=1.3, side=1.9)
    beard = lambda v: step(-4.2, -6.2, v[:, 2] - 0.62 * np.maximum(np.abs(v[:, 0]) - 3.6, 0)) * step(-1.0, 1.2, v[:, 1]) * step(-13.6, -12.0, v[:, 2]) * step(-0.05, 0.12, off_lips(b, v))
    b.skin("#e2b093", "#b06a60", red="#cf5a42", much=0.36, shade=lambda v: 0.4 * beard(v), shaded="#8a6a50", scalps=lambda v: 0.7 * line(v), scalpcolour="#7a5f44", spots=0.5)
    b.eyes("#5b7f9c", pupil=0.34)
    b.teeth()
    parted = -3.0

    def way(p, t):
        s = np.where(p[:, 0] > parted, 1.0, -1.0)
        side = step(8.5, 4.5, p[:, 2])
        return np.stack([s * (1.0 - 0.75 * side), -0.45 - 0.5 * side - 0.4 * t + 0 * s, 0.30 * (1 - t) - 0.55 * side], -1)
    grey = greyed("#d6cfc4", lambda at: 0.25 + 0.55 * step(6, 1, at[:, 2]))
    b.hair(line, 48000, way, lambda s: 1.3 + 3.6 * step(5, 9, s[:, 2]), lambda p, t: 0.10 + (0.35 + 1.25 * step(6, 10, p[:, 2])) * np.sin(np.minimum(t * 2.4, 1.8)), "#a98455", guides=1300, steps=10, clump=0.55, stray=0.08, thick=0.014, grey=grey, stiff=0.2)
    whole_beard(b, beard, 24000, 0.95, 1.0, "#a5794a", greyed("#e2dacd", lambda at: 0.35 + 0.3 * step(3, 1, np.abs(at[:, 0]))))
    b.brows("#97714a", 560, thick=0.48, length=1.0, wild=0.16, size=0.017, grey=greyed("#d6cfc4", lambda at: 0.2))
    b.lashes(0.32, 70, colour="#4a3524")
    # glasses, straight as a rule
    e, w = b.head.eye[0] * k["wide"], 2.55
    steel = material("frame", "#2b3138", rough=0.3, metal=0.8)

    def frame(p):
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1)
        back = 10.15 - 0.055 * q[:, 0] ** 2
        r = np.stack([np.abs(q[:, 0] - e) - (w - 0.6), np.abs(q[:, 2] + 0.35) - (1.75 - 0.6)], -1)
        box = np.sqrt((np.maximum(r, 0) ** 2).sum(1)) + np.minimum(r.max(1), 0) - 0.6
        d = np.sqrt(box ** 2 + (q[:, 1] - back) ** 2) - 0.17
        d = np.minimum(d, tube(q, [(0, 10.7, 0.35), (0.5, 10.55, 0.32), (e - w, 9.95, 0.05)], 0.16))
        return np.minimum(d, tube(q, [(e + w - 0.1, 8.0, 0.55), (e + w + 0.55, 7.0, 0.5), (7.6 * k["wide"], 0.6, 0.5), (7.4 * k["wide"], -0.6, 0.2)], [0.2, 0.2, 0.17, 0.17]))
    b.piece(frame, (-11, -4, -4), (11, 13, 3), steel, None, 0.07, True)

    body = C.torso(16.6, 1.0, -0.6, 1.08)
    closed(b, body, "#5a6a5c", (-26.0, -33.0, -40.0), rows=(1.6,), edge="#b04a30", collar=(6.9, -20.8, -13.0, 1.8), wear=0.7, seed=3.0, flapto=1.0)
    # the pocket, with a folding rule and a pencil
    f = float(H.settle(body, np.array([-8.6], np.float32), np.array([-31.0], np.float32))[0])
    pocket = lambda p: np.maximum(np.abs(body(p) - 0.75) - 0.35, np.maximum(np.abs(p[:, 0] + 8.6) - 3.6, np.abs(p[:, 2] + 34.6) - 4.2)) - 0.1
    cloth = material("pocket", "#526254", rough=0.8, sheen=0.35, bump=[("noise", 22.0, 0.05)])
    b.piece(pocket, (-14, 0, -42), (-3, 16, -28), cloth, None, 0.16)
    b.piece(lambda p: block(p, (-9.6, f + 0.30, -28.8), (0.85, 0.42, 4.2), 0.08, turn("f", 4)) + 0.03 * (np.abs(np.sin(p[:, 2] * 3.0)) < 0.2), (-13, 0, -36), (-6, 16, -23), material("rule", attribute="tone", rough=0.5), lambda v: mix(np.ones((len(v), 3)) * linear("#efc22c"), linear("#23231f"), (np.abs(np.sin(v[:, 2] * 3.1)) < 0.14) * (v[:, 0] > -9.5)), 0.08)
    b.piece(lambda p: rod(p, (-6.9, f + 0.9, -33), (-6.5, f + 0.9, -25.6), 0.40), (-9, 0, -36), (-4, 16, -23), material("pencil", "#c03a26", rough=0.4), None, 0.09)
    b.boards(lambda p: body(p) - 0.2, "#4c5b4e", at=(10.0, 17.0), middle=0.6, over=0.75)
    b.light(NATO, keyfrom=(56, 62, 44), power=0.95)
    b.shoot(path, part)


@person("pakistan")
def sarmad(mood, size, samples, path, part=None):
    k = dict(wide=0.99, long=1.06, skull=0.98, jaw=1.0, chin=1.05, cheek=1.12, hollow=0.45, neck=1.0, brow=1.25, browlow=0.10, eyehigh=0.88, eyewide=1.0, hood=0.55, nose=1.14, nosewide=1.06, nosebend=0.34, noselong=0.1, mouth=1.0, lips=0.85, age=1.0, ears=1.1, adam=0.5)
    k.update(moods(mood, dict(smile=0.32, squint=0.20, lift=0.15, look=(0, 0)), dict(smile=0.95, squint=0.40, lift=0.3, look=(0, 0)), dict(sad=0.45, lift=0.25, smile=0.12, look=(0, -9)), talk=1.15))
    b = Bust(size, samples, k, pose=(12, 3, 5), seed=31, mood=mood, body=14)
    line = H.scalp(line=7.2, temple=1.0, side=2.1)
    beard = lambda v: step(-3.4, -5.4, v[:, 2] - 0.75 * np.maximum(np.abs(v[:, 0]) - 3.6, 0)) * step(-1.0, 1.4, v[:, 1]) * step(-14.0, -12.4, v[:, 2]) * step(-0.05, 0.12, off_lips(b, v))
    b.skin("#b07a55", "#8f5548", red="#b5482e", much=0.32, under=0.40, shade=lambda v: 0.35 * beard(v), shaded="#8a7c70", scalps=lambda v: 0.6 * line(v), scalpcolour="#6a5c52", spots=0.3)
    b.eyes("#5a3a1e", pupil=0.36)
    b.teeth()
    white = greyed("#f6f2ea", lambda at: 0.70)
    b.hair(line, 26000, lambda p, t: np.stack([0.10 * p[:, 0], -1.0 + 0 * p[:, 0], -0.55 + 0 * p[:, 0]], -1), 2.6, lambda p, t: 0.1 + 0.5 * np.sin(t * 2.4), "#b5aea6", guides=900, steps=9, clump=0.5, stray=0.08, thick=0.014, grey=white)
    whole_beard(b, beard, 30000, 1.35, 1.7, "#a59c92", white, thick=0.015, clump=0.45)
    moustache(b, 8000, "#a59c92", 1.1, white, 0.55, 0.2, 0.016)
    b.brows("#3f3632", 700, thick=0.58, length=1.3, wild=0.24, size=0.019, grey=greyed("#d8d2c8", lambda at: 0.40))
    b.lashes(0.36, 80)
    felt = material("felt", attribute="tone", rough=0.92, sheen=0.7, bump=[("noise", 9.0, 0.05)])
    b.piece(C.beret, (-13, -17, 3), (17, 14, 17), felt, lambda v: linear("#1f5a48") * (1 + 0.12 * noise(v, 1.0))[:, None], 0.2 if C_QUICK else 0.14, True)
    skull = lambda p: ball(p, (0, -0.8, 4.2), (8.4, 10.2, 7.8))
    b.piece(lambda p: np.maximum(np.abs(skull(p)) - 0.35, np.abs(p[:, 2] - 7.3 - 0.10 * p[:, 1] + 0.05 * p[:, 0]) - 0.8), (-11, -13, 4), (11, 12, 11), material("band", "#15171a", rough=0.5), None, 0.13, True)
    b.star((-4.4, 9.2, 10.4), 1.5, (-0.45, 1.0, 0.35), None, True, 0.4)

    body = C.torso(15.6, 1.0, -0.6, 1.0)
    opened(b, body, "#b0a184", "#e9e3d4", wear=1.1, seed=5.0, deep=-31, slope=0.26, lapels=4.6)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 6.0, -0.14, -22.0, -13.4, 0.35, gap=0.35, flare=0.10, front=2.0), (-12, -13, -24), (12, 12, -8), material("shirt", "#e9e3d4", rough=0.8), None, 0.14)
    # the shawl over one shoulder
    for pts, r in (([(-7.5, -9.0, -15.5), (-12.0, -3.5, -17.6), (-13.2, 4.5, -21.0), (-9.6, 10.6, -28.0), (-4.0, 14.2, -36.0), (1.0, 15.6, -46.0)], 5.2),):
        s = C.loop(pts, r, ribs=0.0, flat=0.34, many=5)

        def shawl(p, s=s):
            u, h, away, off = s.where(p, True)
            return np.minimum(s(p) - step(0.0, 0.55, np.cos(h)) * (0.42 * np.sin(off * 1.7 + 0.5 * np.sin(u * 0.35)) + 0.15 * np.sin(off * 4.1 + u * 0.2)), s.core(p))

        def weave(v, s=s):
            u, h, away, off = s.where(v, True)
            c = np.ones((len(v), 3)) * linear("#7a4b34")
            c = mix(c, linear("#e6d8bb"), step(0.12, 0.0, np.abs(np.abs(off) - 4.0) - 0.42))
            c = mix(c, linear("#1f5a48"), step(0.10, 0.0, np.abs(np.abs(off) - 2.9) - 0.2))
            c = mix(c, linear("#e6d8bb"), step(0.35, 0.5, np.sin(u * 2.2) * np.sin(off * 2.2)) * (np.abs(off) < 2.4) * 0.8)
            return c * (1 + 0.12 * noise(v, 0.4))[:, None]
        b.piece(shawl, (-22, -15, -50), (8, 22, -10), material("shawl", attribute="tone", rough=0.95, sheen=0.7, bump=[("noise", 24.0, 0.07)]), weave, 0.22 if C_QUICK else 0.15)
    # a piece of salt from the mine of his grandfather
    f = float(H.settle(body, np.array([2.2], np.float32), np.array([-27.0], np.float32))[0]) + 1.4

    def salt(p):
        q = (p - np.array([2.4, f, -28.2], np.float32)) @ turn("f", 20) @ turn("z", 25)
        d = np.max(np.abs(q) @ np.array([[1, .5, 0], [0, .8, .6], [.45, 0, .8]], np.float32), axis=1) - 1.75
        return d
    b.piece(salt, (-1, f - 3, -32), (6, f + 3, -24), material("salt", "#f0927c", rough=0.18, sss=0.9, scale=1.5, coat=0.5), None, 0.07)
    b.piece(lambda p: np.minimum(tube(p, [(-5.0, 4.2, -17.5), (-1.0, f - 0.7, -23.5), (2.2, f, -26.6)], 0.14), tube(p, [(6.0, 4.0, -17.5), (4.4, f - 0.8, -23.0), (2.4, f, -26.6)], 0.14)), (-8, 0, -30), (8, 18, -14), material("cord", "#3a2a20", rough=0.9), None, 0.08)
    b.boards(lambda p: body(p) - 0.45, "#6b5a3c", at=(9.8, 16.4), middle=0.6)
    b.light(NATO, keyfrom=(-54, 60, 46), key="#ffdcb4", power=1.1)
    b.shoot(path, part)


@person("ukraine")
def nazar(mood, size, samples, path, part=None):
    k = dict(wide=0.97, long=1.02, skull=0.98, jaw=1.04, chin=1.05, chinout=0.15, cheek=1.12, hollow=0.40, neck=0.98, brow=1.0, eyehigh=0.98, eyewide=1.02, hood=0.12, nose=1.0, nosewide=0.98, nosebend=0.10, noseup=0.15, mouth=1.08, lips=0.95, age=0.06, ears=1.1, adam=0.7)
    k.update(moods(mood, dict(smile=0.55, smirk=0.35, squint=0.18, liftone=0.45, look=(0, 0)), dict(smile=1.0, open=0.85, squint=0.40, lift=0.35, look=(0, 0)), dict(sad=0.35, lift=0.35, press=0.35, smirk=0.35, look=(0, -5))))
    b = Bust(size, samples, k, pose=(-22, 2, -9), seed=41, mood=mood, body=16)
    line = H.scalp(line=6.6, temple=0.4, side=2.2)
    beard = lambda v: step(-4.4, -6.6, v[:, 2] - 0.62 * np.maximum(np.abs(v[:, 0]) - 3.6, 0)) * step(-1.0, 1.2, v[:, 1]) * step(-13.6, -12.0, v[:, 2]) * step(-0.05, 0.12, off_lips(b, v))
    b.skin("#e6b592", "#b8685c", red="#d8603e", much=0.40, shade=lambda v: 0.30 * beard(v), shaded="#8f7258", scalps=line, scalpcolour="#5a4026", spots=0.8)
    b.eyes("#4f86a8", pupil=0.40)
    b.teeth()
    b.hair(beard, 9000, lambda p, t: np.stack([0 * p[:, 0], 0.3 + 0 * p[:, 0], -1 + 0 * p[:, 0]], -1), 0.28, lambda p, t: 0.02 + 0.14 * t, "#a5835a", guides=900, steps=4, clump=0.1, stray=0.06, thick=0.010)
    skull = lambda p: ball(p, (0, -0.6, 4.2), (7.35, 9.1, 7.5))

    def way(p, t):
        top = step(3.5, 8.0, p[:, 2])
        return np.stack([0.55 + 0.35 * np.sin(p[:, 1] * 0.9) + 0.5 * t, 0.30 - 0.7 * t + 0.4 * np.sin(p[:, 0] * 1.1), 1.25 * top - 0.75 * (1 - top) - 0.5 * t], -1)
    b.hair(line, 52000, way, lambda s: 1.8 + 4.4 * step(4, 9, s[:, 2]), lambda p, t: 0.1 + 0.5 * t + 1.9 * np.sin(np.minimum(t * 2.6, 1.9)) * step(5, 9.5, p[:, 2]), "#b48a4e", guides=420, steps=12, clump=0.82, stray=0.10, thick=0.015, fall=0.35, stiff=0.35, grey=greyed("#e3c07e", lambda at: 0.30))
    b.brows("#8a6434", 560, thick=0.46, length=1.0, wild=0.16, size=0.017)
    b.lashes(0.42, 80, colour="#4a3018")
    # goggles, pushed up
    rubber, glass = material("rubber", "#23262a", rough=0.6), material("glass", "#c98a2c", rough=0.06, metal=0.55, coat=1.0)
    lean = turn("x", 28)
    c = np.array([0, 8.6, 7.4], np.float32)

    def own(p):
        q = (p - c) @ lean
        return np.stack([np.abs(q[:, 0]), q[:, 1] + 0.075 * q[:, 0] ** 2, q[:, 2]], -1).astype(np.float32)

    def cups(p):
        q = own(p)
        r = np.sqrt(((q[:, 0] - 3.5) / 1.12) ** 2 + q[:, 2] ** 2)
        d = meet(np.abs(r - 2.35) - 0.42, np.abs(q[:, 1] - 0.3) - 1.35, 0.3)
        return join(d, tube(q, [(0, 0.8, 0.5), (1.6, 0.6, 0.5)], 0.42), 0.3)
    b.piece(cups, (-10, 1, 1), (10, 14, 14), material("rim", "#8a6a3a", rough=0.35, metal=0.9), None, 0.11, True)
    b.piece(lambda p: ball(own(p), (3.5, 0.45, 0), (2.5, 0.75, 2.25)), (-10, 1, 1), (10, 14, 14), glass, None, 0.10, True)
    b.piece(lambda p: np.maximum(np.abs(skull(p) - 1.0) - 0.28, np.maximum(np.abs(p[:, 2] - 5.6 - 0.16 * p[:, 1]) - 1.15, p[:, 1] - 6.6)), (-11, -13, 0), (11, 10, 11), rubber, None, 0.13, True)

    body = C.torso(14.8, 0.95, -0.6, 0.95)
    m = material("canvas", attribute="tone", rough=0.9, sheen=0.2, bump=[("noise", 16.0, 0.07)])
    opened(b, body, "#6d7146", "#3e4a56", wear=1.6, seed=6.0, deep=-36, slope=0.22, collar=0, mat=m, lapels=3.4)
    # hood and neckerchief
    hood = C.loop([(-5.8, 6.8, -23.5), (-9.4, 1.0, -18.2), (-7.4, -7.0, -14.8), (0, -10.5, -13.6), (7.4, -7.0, -14.8), (9.4, 1.0, -18.2), (5.8, 6.8, -23.5)], 3.5, flat=0.62, ribs=0.0, many=6)
    b.piece(lambda p: hood(p) - 0.3 * np.sin(p[:, 0] * 0.9 + p[:, 2] * 0.7), (-16, -16, -30), (16, 13, -8), m, lambda v: linear("#5f6340") * (1 + 0.12 * noise(v, 1.1))[:, None], 0.2)
    ker = C.loop([(-1.0, -8.0, -12.6), (-6.6, -4.0, -13.4), (-6.6, 2.4, -15.8), (0, 6.4, -18.6), (6.6, 2.4, -15.8), (6.6, -4.0, -13.4), (1.0, -8.0, -12.6)], 2.4, flat=0.55, many=6)

    def dots(v):
        base = np.ones((len(v), 3)) * linear("#e2a81e")
        u, h, away, off = ker.where(v, True)
        d = np.hypot((u / 1.5 + 0.5 * (np.round(off / 1.1) % 2)) % 1 - 0.5, (off / 1.1 + 0.5) % 1 - 0.5)
        return mix(base, linear("#2b5a94"), step(0.26, 0.20, d)) * (1 + 0.1 * noise(v, 0.5))[:, None]
    b.piece(lambda p: ker(p) - 0.22 * np.sin(p[:, 2] * 2.1 + np.sin(p[:, 0] * 0.8)), (-11, -12, -23), (11, 11, -9), material("kerchief", attribute="tone", rough=0.8, sheen=0.4), dots, 0.12 if not C_QUICK else 0.2)
    # the radio that he repaired himself
    f = float(H.settle(body, np.array([8.6], np.float32), np.array([-29.0], np.float32))[0]) + 1.6
    b.piece(lambda p: block(p, (8.8, f, -31.5), (2.3, 1.2, 3.8), 0.4, turn("f", -5)), (5, f - 4, -37), (13, f + 3, -25), material("radio", "#3c4438", rough=0.55), None, 0.12)
    b.piece(lambda p: block(p, (8.8, f + 0.15, -30.4), (2.45, 1.22, 0.75), 0.2, turn("f", 9)), (5, f - 4, -37), (13, f + 3, -25), material("tape", "#d3d8da", rough=0.35), None, 0.10)
    b.boards(lambda p: body(p) - 0.45, "#4c5030", at=(10.8, 16.0), wide=2.6, middle=0.8, size=0.95)
    b.light(NATO, keyfrom=(56, 60, 46), key="#ffdf9e", power=1.05)
    b.shoot(path, part)


@person("china")
def qiao(mood, size, samples, path, part=None):
    k = dict(arch=0.9, wide=1.07, long=0.93, skull=0.98, jaw=0.86, chin=0.88, cheek=1.25, fat=0.05, neck=0.82, brow=0.45, browlow=-0.18, socket=0.72, eyehigh=0.92, eyewide=1.02, eyetilt=0.14, eyeout=0.18, hood=0.40, fold=0.20,
             nose=0.90, nosewide=1.14, bridge=0.72, nosetip=1.02, noselong=-0.25, mouth=1.02, lips=0.95, lipout=0.05, age=0.66, ears=0.9)
    k.update(moods(mood, dict(smile=0.32, squint=0.05, look=(0, 0)), dict(smile=0.55, squint=0.20, lift=0.12, look=(0, 0)), dict(sad=0.40, lift=0.25, press=0.2, look=(0, -9))))
    b = Bust(size, samples, k, pose=(20, 2, 3), seed=51, mood=mood, body=-20, sink=1.8)
    line = H.scalp(line=6.3, temple=0.3, side=2.5, nape=-7.5)
    b.skin("#d9a67c", "#9c4a40", red="#c65a3e", much=0.38, under=0.34, spots=0.25, lid="#1a1010", scalps=line, scalpcolour="#0d0b0c")
    b.eyes("#2e1a10", pupil=0.44)
    b.teeth()
    knot_at, ink = np.array([1.0, -8.6, 8.8], np.float32), "#17141a"
    bun(b, line, knot_at, 0.8, ink, greyed("#cfccd0", lambda at: 0.22 + 0.5 * step(7, 3, at[:, 2]) + 0.75 * np.exp(-((at[:, 0] + 2.6) / 0.9) ** 2) * step(3.5, 6, at[:, 2])), (4.6, 3.8, 4.0), rise=1.0)
    b.brows("#4a4446", 420, thick=0.32, length=0.9, wild=0.08, size=0.015)
    b.lashes(0.46, 100, 0.3)
    # a pin of jade in the knot
    jade = material("jade", "#3f9a72", rough=0.15, sss=0.5, scale=0.4, coat=0.8)
    b.piece(lambda p: join(rod(p, (-5.2, -6.0, 13.4), (6.0, -8.6, 9.6), 0.34), ball(p, (-5.4, -6.0, 13.5), (0.8, 0.7, 0.8)), 0.3), (-11, -11, 7), (12, -3, 17), jade, None, 0.08, True)

    body = C.torso(14.2, 0.92, -0.6, 0.92, bust=0.6)
    closed(b, body, "#3b4a34", (-26.0, -33.0, -40.0), rows=(1.2,), edge="#b8322a", collar=(6.0, -20.5, -12.6, 1.5), wear=0.55, seed=7.0, flapto=0.8, gap=0.35)
    # the shears for her plum trees
    f = float(H.settle(body, np.array([-7.2], np.float32), np.array([-30.0], np.float32))[0])
    b.piece(lambda p: np.maximum(np.abs(body(p) - 0.75) - 0.35, np.maximum(np.abs(p[:, 0] + 7.2) - 3.3, np.abs(p[:, 2] + 35.0) - 4.2)) - 0.1, (-13, 0, -42), (-2, 16, -28), material("pocket", "#344230", rough=0.8, sheen=0.35), None, 0.16)
    grip = material("grip", "#c8322a", rough=0.35, coat=0.4)
    for s in (-1, 1):
        bow = curve([(-7.2 + s * 0.4, f + 1.1, -31.5), (-7.2 + s * 1.7, f + 1.2, -28.8), (-7.2 + s * 2.2, f + 1.0, -26.2), (-7.2 + s * 1.2, f + 0.8, -24.6)], 6)
        b.piece(lambda p: tube(p, bow, 0.48), (-12, f - 3, -34), (-3, f + 4, -22), grip, None, 0.09)
    b.piece(lambda p: ball(p, (-7.2, f + 1.2, -30.8), (0.8, 0.5, 0.8)), (-9, f - 2, -33), (-5, f + 4, -29), material("steel", "#c4c8cc", rough=0.2, metal=1.0), None, 0.08)
    b.boards(lambda p: body(p) - 0.2, "#8c241f", at=(8.6, 15.2), wide=2.8, middle=0.6, over=0.75)
    b.light(SOVIET, keyfrom=(-54, 64, 46), key="#ffe6c8", power=0.95, second=0.4)
    b.shoot(path, part)


def bun(b, line, knot_at, parted, colour, grey, size, rise=1.25, many=60000):
    """Hair that is combed back into a knot."""
    def way(p, t):
        s = np.where(p[:, 0] > parted, 1.0, -1.0)
        side = step(9.5, 3.0, p[:, 2])
        to = knot_at + np.array([0, 1.5, -0.4], np.float32) - p
        first = np.stack([s * 0.9 * (1 - side), -0.9 + 0 * s, 0.30 - 0.5 * side], -1)
        k = min(1.0, t * 2.2)
        return first * (1 - k) + k * to / np.maximum(np.linalg.norm(to, axis=1, keepdims=True), 1e-6)
    b.hair(line, many, way, lambda s: 0.98 * np.linalg.norm(s - knot_at, axis=1), lambda p, t: 0.10 + rise * np.sin(np.minimum(t * 2.2, 1.57)) * step(1.5, 7.0, p[:, 2]) + 0.35 * np.minimum(t * 3, 1), colour, guides=900, steps=16, clump=0.62, stray=0.07, thick=0.014, grey=grey, rough=0.24, stiff=0.15, cutoff=0.1, inside=free_ear(b))
    knot = lambda p: ball(p, knot_at, size)
    keep = b.verts, b.faces
    m = np.array(size) + 1
    b.verts, b.faces, _ = b.piece(knot, knot_at - m, knot_at + m, material("under", colour), None, 0.3, True)
    b.hair(lambda p: np.ones(len(p)), many // 4, lambda p, t: np.stack([p[:, 2] - knot_at[2], 0.3 + 0 * p[:, 0], knot_at[0] - p[:, 0]], -1), 8.0, lambda p, t: 0.1 + 0.6 * np.sin(t * 3.1), colour, guides=500, clump=0.7, stray=0.10, thick=0.014, on=knot, rough=0.24)
    b.verts, b.faces = keep


@person("north-korea")
def ryu(mood, size, samples, path, part=None):
    k = dict(arch=0.25, chinout=0.1, wide=1.02, long=0.95, skull=0.98, jaw=1.0, chin=1.1, cheek=1.12, hollow=0.18, neck=0.86, brow=0.70, browlow=0.05, socket=0.78, eyehigh=0.96, eyewide=1.0, eyetilt=0.10, eyeout=0.15, hood=0.32, fold=0.18,
             nose=0.94, nosewide=1.0, bridge=0.82, nosetip=0.90, noselong=-0.15, mouth=0.9, lips=0.98, age=0.0, ears=0.95)
    k.update(moods(mood, dict(smile=0.22, lift=0.10, look=(0, 0)), dict(smirk=0.18, smile=0.62, squint=0.12, liftone=0.3, look=(0, 0)), dict(sad=0.25, press=0.5, look=(0, -8))))
    b = Bust(size, samples, k, pose=(-10, -5, -1), seed=61, mood=mood, body=-24, sink=2.6)
    line = H.scalp(line=6.6, temple=0.3, side=2.6, nape=-7.5)
    scar = lambda v, c: mix(c, linear("#f3cdb8") * np.ones_like(c), 0.42 * step(0.14, 0.05, np.abs(v[:, 0] - 4.0 - 0.28 * (v[:, 2] - 2.4))) * step(0.9, 1.2, v[:, 2]) * step(4.4, 3.9, v[:, 2]) * (v[:, 1] > 4))
    b.skin("#cf9468", "#a05a4a", red="#b84a2e", much=0.48, under=0.28, spots=0.6, lid="#1d1212", scalps=line, scalpcolour="#0c0b0e", extra=scar)
    b.eyes("#24150e", pupil=0.42)
    b.teeth()

    def way(p, t):
        s = np.sign(p[:, 0])
        return np.stack([0.30 * s * (1 - t) - 0.25 * s * t * t, -0.30 + 0.25 * t + 0 * s, -1.0 + 0 * s], -1)
    under = lambda p: line(p) * step(5.0, 3.6, p[:, 1] + 0.30 * np.maximum(p[:, 2] - 5, 0)) * step(9.5, 8.0, p[:, 2])
    b.hair(under, 56000, way, lambda s: np.clip(s[:, 2] + 9.2, 3.0, 15.0), lambda p, t: 0.10 + 0.95 * np.minimum(t * 2.5, 1.0), "#121016", guides=800, steps=16, clump=0.62, stray=0.06, thick=0.015, rough=0.20, fall=0.7, stiff=0.35, cutoff=0.06)
    b.brows("#17120f", 640, thick=0.50, length=0.95, wild=0.08, size=0.016)
    b.lashes(0.40, 90, 0.2)
    # the cap
    band, top, visor, own = C.cap()
    box = ((-13, -16, 2), (13, 17, 17))
    b.piece(band, *box, material("band", "#12151d", rough=0.7, sheen=0.3), None, 0.13, True)
    b.piece(top, *box, material("top", attribute="tone", rough=0.75, sheen=0.3, bump=[("noise", 20.0, 0.03)]), lambda v: linear("#eceae4") * (1 + 0.04 * noise(v, 1.0))[:, None], 0.16, True)
    b.piece(visor, *box, material("visor", "#0c0e12", rough=0.12, coat=1.0), None, 0.09, True)
    gold = material("cord", "#d8a840", rough=0.3, metal=1.0)

    def cord(p):
        q, r = own(p)
        a = np.sqrt(((r - 1.05) * 9.0) ** 2 + (q[:, 2] + 0.55) ** 2)
        return np.maximum(a - 0.24 - 0.06 * np.sin(q[:, 0] * 6), 5.0 - q[:, 1])
    b.piece(cord, *box, gold, None, 0.08, True)
    lean = turn("x", 6.0)
    b.star(tuple(np.array([0, -0.6, 6.2]) + lean @ np.array([0, 11.9, 3.7])), 1.75, lean @ np.array([0, 1, 0.12]), None, True, 0.45)

    body = C.torso(14.4, 0.92, -0.6, 0.92, bust=0.5)
    closed(b, body, "#1d2740", (-26.0, -32.5, -39.0), edge="#c9a24a", collar=(6.0, -20.5, -12.6, 1.5), wear=0.55, seed=9.0, gap=0.35)
    b.boards(lambda p: body(p) - 0.2, "#151b2c", at=(8.6, 15.4), wide=2.8, middle=0.6, over=0.75)
    # the whistle for the boats
    f = float(H.settle(body, np.array([-3.0], np.float32), np.array([-29.5], np.float32))[0]) + 1.5
    b.piece(lambda p: join(rod(p, (-4.6, f, -28.8), (-2.4, f + 0.1, -29.6), 0.60), ball(p, (-1.7, f + 0.1, -30.0), (1.2, 0.9, 1.2)), 0.3), (-7, f - 3, -33), (2, f + 3, -26), gold, None, 0.07)
    line_ = curve([(-4.7, f, -28.7), (-6.6, f + 0.2, -26.8), (-9.6, f - 0.9, -26.2), (-12.6, f - 3.0, -23.4), (-12.4, f - 6.5, -20.2)], 6)
    b.piece(lambda p: tube(p, line_, 0.24) - 0.05 * np.sin(p[:, 0] * 9 + p[:, 2] * 9), (-16, f - 9, -32), (0, f + 3, -17), material("line", "#e8e2d2", rough=0.8), None, 0.08)
    b.light(SOVIET, keyfrom=(54, 60, 40), key="#e6e8ff", power=1.0, fill="#3f5c90", fillpower=0.6)
    b.shoot(path, part)


@person("iran")
def golnar(mood, size, samples, path, part=None):
    k = dict(arch=1.0, wide=0.99, long=0.96, skull=0.98, jaw=0.86, chin=0.84, cheek=1.18, hollow=0.28, neck=0.84, brow=0.70, browlow=0.1, eyehigh=1.0, eyewide=1.08, eyetilt=0.08, hood=0.18, fold=0.36, nose=1.15, nosewide=0.98, nosebend=0.42, nosetip=0.90, mouth=1.0, lips=1.28, age=0.3)
    k.update(moods(mood, dict(smirk=0.12, smile=0.20, squint=0.14, liftone=0.35, look=(0, 0)), dict(smile=0.62, smirk=0.08, squint=0.22, liftone=0.3, look=(0, 0)), dict(sad=0.45, lift=0.3, look=(0, -8))))
    b = Bust(size, samples, k, pose=(24, 1, -6), seed=71, mood=mood, body=-10)
    line = H.scalp(line=6.1, temple=0.3, side=2.4, nape=-7.0)
    shadow = lambda v, c: mix(c, c * np.array([0.45, 0.36, 0.42]), 0.75 * soft(np.abs(v), (3.6, 8.4, 0.95), (1.8, 1.8, 0.6)))
    b.skin("#c88c62", "#9c3f38", red="#b84a30", much=0.38, under=0.26, lid="#120b0b", scalps=line, scalpcolour="#17100d", extra=shadow)
    b.eyes("#4a2c14", pupil=0.40)
    b.teeth()
    parted = -2.4

    def way(p, t):
        s = np.where(p[:, 0] > parted, 1.0, -1.0)
        return np.stack([s * (1.25 - 0.9 * t), 0.55 - 1.5 * t + 0 * s, 0.75 - 1.9 * t + 0 * s], -1)
    def over(p):
        d = ball(p, (0, -2.6, 3.2), (9.7, 10.6, 11.6))
        return join(d, rod(p, (0, -4.6, -4), (0, -4.4, -17), 8.6, 9.6), 5.0)
    b.hair(lambda p: line(p) * step(-1.5, 0.5, p[:, 1]), 60000, way, 6.8, lambda p, t: 0.1 + 1.3 * np.sin(np.minimum(t * 3.4, 2.0)), "#24140e", guides=800, steps=16, clump=0.68, stray=0.08, thick=0.015, rough=0.24, stiff=0.3, grey=greyed("#b9aea6", lambda at: 0.02 + 0.6 * np.exp(-((at[:, 0] - parted - 0.9) / 0.4) ** 2)), inside=lambda p: over(p) - 9 * step(1.0, 2.5, p[:, 1]))
    b.brows("#1d120e", 800, thick=0.60, length=1.05, wild=0.10, size=0.017)
    b.lashes(0.58, 120, 0.45)

    # the shawl, loose over the hair and once around the neck
    def cover(p):
        x = np.abs(p[:, 0])
        line = np.arctan2(p[:, 0], p[:, 2] + 6)
        d = over(p) - 0.32 * np.sin(p[:, 1] * 1.15 + 1.7 * np.cos(line) + 0.6 * np.sin(p[:, 2] * 0.35)) * step(-9, 4, p[:, 1]) - 0.2 * np.sin(p[:, 2] * 0.8 + p[:, 1] * 0.7)
        d = np.abs(d) - 0.24
        edge = p[:, 1] - 2.0 + 0.22 * (p[:, 2] - 6) - 0.05 * np.maximum(x - 5, 0) + 0.35 * np.sin(p[:, 2] * 0.7 + p[:, 0] * 0.3)
        return meet(d, np.maximum(edge, -22 - p[:, 2]), 0.4)
    silk = material("silk", attribute="tone", rough=0.55, sheen=0.5, bump=[("noise", 26.0, 0.03)])

    def pattern(v):
        edge = v[:, 1] - 2.0 + 0.22 * (v[:, 2] - 6) - 0.05 * np.maximum(np.abs(v[:, 0]) - 5, 0) + 0.35 * np.sin(v[:, 2] * 0.7 + v[:, 0] * 0.3)
        c = np.ones((len(v), 3)) * linear("#157a80")
        c = mix(c, linear("#e2b34a"), step(0.12, 0.0, np.abs(edge + 0.95) - 0.16))
        return c * (1 + 0.10 * noise(v, 1.0))[:, None]
    b.piece(cover, (-15, -17, -25), (15, 10, 17), silk, pattern, 0.2 if C_QUICK else 0.13, True)
    for pts, r in (([(-9.6, -3.0, -13.0), (-8.8, 3.6, -15.8), (-3.0, 8.0, -19.0), (3.6, 7.6, -19.6), (9.2, 3.0, -17.0), (10.0, -4.0, -14.6)], 3.9), ([(-9.4, -2.5, -10.5), (-7.8, 3.4, -13.0), (-2.0, 7.0, -15.8), (4.0, 6.4, -15.8), (8.8, 1.8, -13.0), (9.6, -4.0, -11.0)], 2.8), ([(5.0, 6.0, -18.0), (8.4, 9.4, -24.0), (9.0, 12.0, -32.0), (9.4, 12.6, -46.0)], 4.2)):
        s = C.loop(pts, r, flat=0.45, many=5)

        def form(p, s=s):
            u, h, away, off = s.where(p, True)
            return np.minimum(s(p) - step(0.0, 0.55, np.cos(h)) * (0.36 * np.sin(off * 2.1 + 0.8 * np.sin(u * 0.4)) + 0.12 * np.sin(off * 4.7 + u * 0.3)), s.core(p))

        def tone(v, s=s, r=r):
            u, h, away, off = s.where(v, True)
            c = mix(np.ones((len(v), 3)) * linear("#157a80"), linear("#e2b34a"), step(0.12, 0.0, np.abs(off + r * 0.72) - 0.15))
            return c * (1 + 0.10 * noise(v, 1.0))[:, None]
        b.piece(form, np.min(pts, 0) - r - 1, np.max(pts, 0) + r + 1, silk, tone, 0.2 if C_QUICK else 0.13)

    body = C.torso(14.0, 0.92, -0.6, 0.92, bust=0.6)
    closed(b, body, "#6a7362", (), collar=(6.2, -21, -15, 1.5), wear=1.2, seed=11.0)
    b.boards(lambda p: body(p) - 0.2, "#4b5446", at=(9.6, 15.2), wide=2.7, middle=0.6)
    # a feather of a white pigeon
    f = float(H.settle(body, np.array([-7.6], np.float32), np.array([-30.0], np.float32))[0]) + 1.3
    a, z = np.array([-6.4, f, -35.0]), np.array([-10.2, f - 1.6, -24.2])
    mid = curve([a, (a + z) / 2 + np.array([-0.7, 0.35, 0]), z], 14)
    n = int(1500 * b.many)
    t = b.rng.random(n) ** 0.8 * 0.92 + 0.06
    at = np.stack([np.interp(t, np.linspace(0, 1, len(mid)), mid[:, i]) for i in range(3)], -1)
    s = b.rng.choice([-1, 1], n)
    long = 1.55 * np.sin(np.clip(t * 1.1, 0, 1) * np.pi * 0.9 + 0.25) ** 0.6
    q = np.linspace(0, 1, 6)[None, :, None]
    along = (z - a) / np.linalg.norm(z - a)
    p = at[:, None] + q * (np.stack([s * 0.93, 0 * s, 0.34 * s], -1) * long[:, None])[:, None] + q ** 1.5 * (along * long[:, None] * 0.75)[:, None] + b.rng.normal(size=(n, 1, 3)) * 0.02
    b.strands(p.reshape(-1, 3), np.full(n, 6), 0.03, "#f6f4ee", vary=0.06, moves=False, tip=0.6, rough=0.5)
    lies = np.stack([np.cross(along, [0, 1.0, 0]), np.cross(np.cross(along, [0, 1.0, 0]), along), along], -1)
    lies = (lies / np.linalg.norm(lies, axis=0)).astype(np.float32)
    b.piece(lambda p: ball((p - (a + z) / 2 - along * 0.6) @ lies, (0, 0, 0), (1.35, 0.16, 5.0)), a - 6, a + np.array([4, 5, 15]), material("vane", "#fbf9f4", rough=0.6, glow=0.10), None, 0.09)
    b.piece(lambda p: tube(p, mid, 0.10), a - 5, a + np.array([3, 4, 14]), material("quill", "#e8e0d0", rough=0.4), None, 0.07)
    b.star((-6.7, f + 0.3, -33.6), 0.95, (0, 1, 0.1))
    b.light(SOVIET, keyfrom=(-54, 62, 44), key="#ffe0bc", power=1.05, second=0.4)
    b.shoot(path, part)


def nrm(form, p):
    from sculpt import slope
    return slope(form, p, 0.2)


from bust import QUICK as C_QUICK  # noqa: E402
