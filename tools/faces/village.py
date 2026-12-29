"""Four people of a fishing village at the sea. The village and all of them are invented; nobody is made after a real person."""
import cloth as C
import hair as H
import numpy as np
from bust import QUICK, Bust, mix, noise
from people import free_ear, greyed, moods, moustache, off_lips, person
from sculpt import ball, block, curve, cut, join, meet, rod, soft, step, tube, turn
from stage import linear, material

SUN = "#ffcf9a"         # the light behind them belongs to no union
# what two sisters have from the same mother: the nose, the brow and a small spot on the cheek
FAMILY = dict(nose=1.16, nosewide=1.22, nosebend=0.36, nosetip=1.18, noselong=0.15, bridge=0.95, brow=0.85, arch=1.45, eyehigh=1.22, eyewide=1.06, hood=0.30, fold=0.30, lips=0.56, age=1.1, lines=2.1)


def flowers(v, ground, colours, size=2.3, seed=1, leaf="#7f9a5a"):
    """Cotton with small flowers. The pattern goes over the form as it is seen from the front."""
    c = np.ones((len(v), 3)) * linear(ground)
    u, w = v[:, 0] / size, (v[:, 2] + 0.35 * v[:, 1]) / size
    a, b = np.floor(u), np.floor(w)
    r = lambda n: np.modf(np.abs(np.sin(a * 127.1 + b * 311.7 + seed * 7.3 + n * 74.7) * 43758.5))[0]
    x, y = u - a - 0.5 - 0.34 * (r(1) - 0.5), w - b - 0.5 - 0.34 * (r(2) - 0.5)
    d, t = np.hypot(x, y), np.arctan2(y, x) + 6.28 * r(3)
    c = mix(c, linear(leaf), step(0.05, 0.02, np.hypot(x - 0.27, y + 0.22) - 0.10) * 0.9)
    pick = (r(4) * len(colours)).astype(int) % len(colours)
    petals = np.stack([linear(k) for k in colours])[pick]
    m = step(0.03, -0.02, d - 0.19 - 0.07 * np.cos(5 * t))[:, None]
    c = c * (1 - m) + petals * m
    c = mix(c, linear("#f2c24a"), step(0.10, 0.07, d))
    return c * (1 + 0.08 * noise(v, 1.0))[:, None]


def knit(u, w):
    """Stitches: two short strokes that lean on each other, 0 to 1."""
    x = np.abs(u % 1 - 0.5)
    return np.abs(np.sin(np.pi * (w + 1.1 * x))) ** 0.7 * np.sqrt(np.maximum(1 - (2 * np.abs(2 * x - 0.5)) ** 2, 0))


def dress(b, body, tone, wear=0.9, seed=2.0, wide=28):
    b.piece(lambda p: body(p) - C.folds(p, wear, seed) - 0.2, (-wide, -14, -48), (wide, 20, -9), material("cotton", attribute="tone", rough=0.82, sheen=0.3, bump=[("noise", 24.0, 0.04)]), tone, 0.24 if QUICK else 0.15)


def headscarf(b, over, edge, material_, tone, low=-22, folds=1.0, wide=16):
    """A cloth over the hair, open in front. over: the form below; edge(p): how far in front of its hem a place is."""
    def cover(p):
        line = np.arctan2(p[:, 0], p[:, 2] + 6)
        d = over(p) - folds * (0.34 * np.sin(p[:, 1] * 1.05 + 1.7 * np.cos(line) + 0.6 * np.sin(p[:, 2] * 0.35)) * step(-9, 4, p[:, 1]) + 0.22 * np.sin(p[:, 2] * 0.75 + p[:, 1] * 0.7 + 0.3 * np.abs(p[:, 0])))
        return meet(np.abs(d) - 0.26, np.maximum(edge(p), low - p[:, 2]), 0.45)
    b.piece(cover, (-wide, -18, low - 1), (wide, 13, 19), material_, tone, 0.2 if QUICK else 0.13, True)


def wound(b, pts, r, material_, tone, flat=0.45, deep=1.0, many=5):
    """A length of cloth that lies around the neck or hangs, with long folds."""
    s = C.loop(pts, r, flat=flat, many=many)

    def form(p):
        u, h, away, off = s.where(p, True)
        return np.minimum(s(p) - deep * step(0.0, 0.55, np.cos(h)) * (0.36 * np.sin(off * 2.0 + 0.8 * np.sin(u * 0.4)) + 0.12 * np.sin(off * 4.7 + u * 0.3)), s.core(p))
    b.piece(form, np.min(pts, 0) - r - 1, np.max(pts, 0) + r + 1, material_, (lambda v: tone(v, s, r)), 0.2 if QUICK else 0.13)
    return s


def spot(x, z):
    return lambda v, c: mix(c, c * np.array([0.42, 0.30, 0.26]), step(0.30, 0.16, np.hypot(v[:, 0] - x, v[:, 2] - z)) * (v[:, 1] > 3))


@person("anisa")
def anisa(mood, size, samples, path, part=None):
    k = dict(FAMILY, wide=1.13, long=0.92, skull=0.98, jaw=1.02, chin=1.05, chinout=0.35, cheek=1.35, fat=0.75, neck=0.95, mouth=0.92, jowl=0.8, ears=0.95)
    k.update(moods(mood, dict(liftone=1.9, smirk=0.35, smile=0.30, open=0.14), dict(smile=0.95, squint=0.42, lift=0.35, liftone=0.8), dict(sad=0.40, lift=0.35, press=0.2, liftone=0.3), talk=0.72))
    b = Bust(size, samples, k, pose=(-9, 11, -5), seed=81, mood=mood, body=8, sink=5.2, nod=0.8)
    line = H.scalp(line=6.3, temple=0.4, side=2.6, nape=-7.0)
    b.skin("#bd8259", "#94503f", red="#b8482e", much=0.44, under=0.30, scalps=line, scalpcolour="#8a827c", extra=spot(-4.6, -5.4), deep=0.9)
    b.eyes("#3f2412", pupil=0.40)
    b.teeth()
    # grey hair, parted in the middle, that comes out under the scarf
    way = lambda p, t: np.stack([np.where(p[:, 0] > 0.3, 1.0, -1.0) * (1.25 - 0.6 * t), 0.35 - 1.3 * t + 0 * p[:, 0], 0.45 - 1.6 * t + 0 * p[:, 0]], -1)

    def over(p):
        d = ball(p, (0, -2.4, 3.0), (10.6, 11.0, 11.6))
        return join(d, rod(p, (0, -4.6, -3), (0, -4.2, -19), 9.6, 13.0), 5.0)
    b.hair(lambda p: line(p) * step(-1.0, 1.0, p[:, 1]), 52000, way, 6.6, lambda p, t: 0.1 + 0.95 * np.sin(np.minimum(t * 3.4, 2.0)), "#a9a29c", guides=800, steps=16, clump=0.62, stray=0.10, thick=0.015, rough=0.3, stiff=0.3, grey=greyed("#efeae4", lambda at: 0.55), inside=lambda p: over(p) - 9 * step(1.0, 2.5, p[:, 1]))
    b.brows("#cfc8c0", 800, thick=0.52, length=1.15, wild=0.24, size=0.019, grey=greyed("#e9e3dc", lambda at: 0.4))
    b.lashes(0.34, 70)

    # her glasses sit low, so that she can look over them at a general
    e, gold = b.head.eye[0] * k["wide"] * 0.98, material("wire", "#d9a441", rough=0.25, metal=1.0)

    def frame(p):
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1)
        back = 11.1 - 0.060 * q[:, 0] ** 2 + 0.10 * (q[:, 2] + 3)
        r = np.hypot((q[:, 0] - e) / 1.18, q[:, 2] + 3.05) - 1.72
        d = np.sqrt(r ** 2 + (q[:, 1] - back) ** 2) - 0.19
        d = np.minimum(d, tube(q, curve([(0, 11.35, -2.45), (0.7, 11.2, -2.5), (e - 1.95, 10.9, -2.95)], 4), 0.17))
        return np.minimum(d, tube(q, [(e + 1.98, 9.2, -2.7), (e + 2.5, 8.2, -2.5), (7.9 * k["wide"], 1.0, 0.1), (7.6 * k["wide"], -0.8, 0.0)], 0.17))
    b.piece(frame, (-12, -4, -6), (12, 14, 2), gold, None, 0.09 if QUICK else 0.07, True)

    black = material("scarf", attribute="tone", rough=0.55, sheen=0.12, bump=[("noise", 26.0, 0.03)])
    ink = lambda v, *_: linear("#0e0c12") * (1 + 0.12 * noise(v, 1.0))[:, None]
    hem = lambda p: p[:, 1] - 3.6 + 0.30 * (p[:, 2] - 6) - 0.05 * np.maximum(np.abs(p[:, 0]) - 5, 0) + 0.45 * np.sin(p[:, 2] * 0.6 + p[:, 0] * 0.3)
    headscarf(b, over, hem, black, ink, low=-21)
    body = C.torso(14.8, 1.12, -5.0, 1.12, bust=1.0)
    dress(b, body, lambda v: flowers(v, "#8c2f3a", ("#f6e6cf", "#f0b8a0", "#f6e6cf"), 2.5))
    wound(b, [(-11.0, -3.0, -18.5), (-9.4, 4.2, -20.2), (-3.0, 8.4, -22.4), (3.8, 8.0, -22.8), (9.6, 3.6, -20.8), (11.2, -3.6, -18.6)], 3.4, black, ink)
    # the shawl that she knitted, over both shoulders
    yarn = material("yarn", attribute="tone", rough=0.95, sheen=0.7, bump=[("noise", 20.0, 0.06)])
    layer = lambda p: body(p) - 1.1
    open_ = lambda p: 3.0 + 0.36 * np.maximum(-p[:, 2] - 22, 0) - np.abs(p[:, 0] - 0.6)
    row = lambda p: (np.abs(p[:, 0]) * 0.62 - 0.72 * p[:, 2]) * 0.62

    def shawl(p):
        s = knit((np.abs(p[:, 0]) * 0.72 + 0.62 * p[:, 2]) * 0.62, row(p))
        return meet(np.abs(layer(p) + 0.10 - 0.32 * s) - 0.42, open_(p), 0.4)

    def wool(v):
        n = np.floor(row(v)) % 12
        c = np.ones((len(v), 3)) * linear("#d99a3c")
        c[(n == 0) | (n == 1)] = linear("#f3e3c0")
        c[n == 5] = linear("#3f7f86")
        return c * (1 + 0.12 * noise(v, 0.5))[:, None]
    b.piece(shawl, (-30, -14, -50), (30, 22, -12), yarn, wool, 0.22 if QUICK else 0.13)
    b.light(SUN, keyfrom=(-54, 62, 46), key="#ffe2be", power=1.3, fill="#7d93a8", fillpower=0.55, rimpower=0.8, second=0.6, eye=1.4)
    b.shoot(path, part)


@person("karima")
def karima(mood, size, samples, path, part=None):
    k = {**FAMILY, **dict(eyehigh=1.06, wide=0.95, long=1.10, skull=0.97, jaw=0.84, chin=0.86, chinout=0.30, cheek=1.22, hollow=0.85, neck=0.76, mouth=0.90, jowl=0.25, ears=0.95, oneside=-1.0)}
    k.update(moods(mood, dict(liftone=1.9, press=0.35, sad=0.20, squint=0.22), dict(smile=0.62, squint=0.25, lift=0.3, liftone=0.5), dict(sad=0.55, lift=0.35, press=0.3, liftone=0.3), talk=0.66))
    b = Bust(size, samples, k, pose=(19, -5, 4), seed=82, mood=mood, body=-16, sink=-0.6, nod=0.8)
    line = H.scalp(line=6.3, temple=0.4, side=2.6, nape=-7.0)
    b.skin("#b87d57", "#94574a", red="#b0452e", much=0.34, under=0.42, scalps=line, scalpcolour="#8a827c", extra=spot(4.4, -5.6), deep=1.0)
    b.eyes("#3f2412", pupil=0.38)
    b.teeth()
    way = lambda p, t: np.stack([np.where(p[:, 0] > -0.4, 1.0, -1.0) * (1.25 - 0.6 * t), 0.25 - 1.3 * t + 0 * p[:, 0], 0.5 - 1.5 * t + 0 * p[:, 0]], -1)

    def over(p):
        d = ball(p, (0, -2.4, 4.4), (8.9, 10.4, 12.0))
        return join(d, rod(p, (0, -4.0, -3), (0, -4.0, -18), 7.4, 7.8), 5.0)
    b.hair(lambda p: line(p) * step(0.0, 1.6, p[:, 1]), 40000, way, 5.6, lambda p, t: 0.1 + 1.0 * np.sin(np.minimum(t * 3.4, 2.0)), "#8b8580", guides=800, steps=16, clump=0.66, stray=0.08, thick=0.015, rough=0.3, stiff=0.3, grey=greyed("#dcd6d0", lambda at: 0.45), inside=lambda p: over(p) - 9 * step(1.0, 2.5, p[:, 1]))
    b.brows("#cfc8c0", 760, thick=0.48, length=1.05, wild=0.16, size=0.018, grey=greyed("#e4ded6", lambda at: 0.35))
    b.lashes(0.36, 70)

    linen = material("linen", attribute="tone", rough=0.75, sheen=0.4, bump=[("noise", 26.0, 0.03)])
    hem = lambda p: p[:, 1] - 2.6 + 0.24 * (p[:, 2] - 6) - 0.05 * np.maximum(np.abs(p[:, 0]) - 5, 0) + 0.35 * np.sin(p[:, 2] * 0.7 + p[:, 0] * 0.3)

    def white(v, s=None, r=1):
        c = np.ones((len(v), 3)) * linear("#e9e2d3")
        at = np.abs(s.where(v, True)[3] + r * 0.72) - 0.17 if s else np.abs(hem(v) + 1.0) - 0.17
        return mix(c, linear("#2f7f9a"), step(0.12, 0.0, at)) * (1 + 0.07 * noise(v, 1.0))[:, None]
    headscarf(b, over, hem, linen, white, low=-19, folds=0.9)
    body = C.torso(13.4, 0.88, 0.2, 0.86, bust=0.6)
    dress(b, body, lambda v: flowers(v, "#2c4a5c", ("#d9e4e2", "#8fb8c4", "#d9e4e2"), 2.5, 4, "#5f8a7a"), seed=5.0)
    wound(b, [(-8.4, -4.0, -11.6), (-7.6, 3.0, -14.2), (-2.6, 7.0, -17.0), (3.4, 6.6, -17.2), (8.0, 2.4, -14.8), (8.8, -4.0, -12.0)], 3.0, linen, white)
    # the end of the scarf belongs to the wind
    def flag(p):
        x, z = p[:, 0], p[:, 2]
        t = np.clip((x - 6) / 16, 0, 1.2)
        middle, half = -14.6 + 6.5 * t + 1.1 * np.sin(x * 0.42 + 0.6), 1.7 + 3.0 * t
        own = (z - middle) / half
        lies = -3.4 + 1.3 * np.sin(x * 0.62 - 1.1 * own) + 0.40 * np.sin(x * 0.3 + 4.6 * own)
        end = x - 21.0 - 1.2 * own - 0.35 * np.abs(np.sin(z * 2.6)) * 1.0
        return own, half, np.maximum(np.maximum((np.abs(p[:, 1] - lies) - 0.20) * 0.7, (np.abs(own) - 1) * half * 0.8), np.maximum(end, 6 - x)), end

    def bordered(v):
        own, half, _, end = flag(v)
        c = mix(np.ones((len(v), 3)) * linear("#e9e2d3"), linear("#2f7f9a"), step(0.14, 0.0, np.minimum(np.abs((1 - np.abs(own)) * half - 0.9) - 0.18, np.abs(end + 1.6) - 0.35)))
        return c * (1 + 0.07 * noise(v, 1.0))[:, None]
    b.piece(lambda p: flag(p)[2], (5, -8, -20), (24, 1, 0), linen, bordered, 0.18 if QUICK else 0.11)
    b.light(SUN, keyfrom=(-56, 60, 44), key="#ffe4c4", power=1.0, fill="#8aa4bc", fillpower=0.6, rimpower=0.8, second=0.6, eye=1.3)
    b.shoot(path, part)


@person("awadein")
def awadein(mood, size, samples, path, part=None):
    k = dict(wide=1.03, long=1.04, skull=0.97, jaw=1.10, chin=1.22, chinout=0.45, cheek=1.18, hollow=0.45, neck=1.12, brow=1.45, browlow=0.22, eyehigh=0.94, eyewide=0.96, hood=0.45, nose=1.20, nosewide=1.20, nosebend=0.45, nosetip=1.05, bridge=1.12,
             mouth=1.02, lips=0.75, age=0.95, lines=1.3, ears=1.12, adam=0.6)
    k.update(moods(mood, dict(narrow=0.52, squint=0.22, liftone=0.75, oneside=-1.0, press=0.2, smirk=0.2), dict(narrow=0.30, smile=0.85, squint=0.42, lift=0.4, liftone=0.3, oneside=-1.0), dict(sad=0.45, lift=0.3, narrow=0.15), talk=1.1))
    b = Bust(size, samples, k, pose=(-17, -11, -4), seed=83, mood=mood, body=14, sink=0.8)
    line = H.scalp(line=7.0, temple=1.0, side=2.0)
    beard = lambda v: step(-3.8, -5.8, v[:, 2] - 0.7 * np.maximum(np.abs(v[:, 0]) - 3.6, 0)) * step(-1.0, 1.2, v[:, 1]) * step(-14.0, -12.0, v[:, 2]) * step(-0.05, 0.12, off_lips(b, v))
    b.skin("#8a5232", "#7c4336", red="#a03c22", much=0.42, under=0.32, shade=lambda v: 0.40 * beard(v), shaded="#8a827a", scalps=line, scalpcolour="#6a625c", rough=0.42, deep=0.8)
    b.eyes("#4a2c14", pupil=0.34)
    b.teeth()
    grey = greyed("#ece7df", lambda at: 0.5)
    b.hair(beard, 13000, lambda p, t: np.stack([0 * p[:, 0], 0.3 + 0 * p[:, 0], -1 + 0 * p[:, 0]], -1), 0.34, lambda p, t: 0.02 + 0.18 * t, "#b9b2aa", guides=900, steps=4, clump=0.1, stray=0.07, thick=0.012, grey=grey)
    b.hair(lambda p: line(p) * step(4.2, 3.0, p[:, 2]), 26000, lambda p, t: np.stack([0.15 * np.sign(p[:, 0]), -0.8 + 0 * p[:, 0], -0.5 + 0 * p[:, 0]], -1), 1.7, lambda p, t: 0.1 + 0.7 * t, "#a29b94", guides=900, steps=8, clump=0.7, curl=0.15, stray=0.08, thick=0.015, grey=grey, inside=free_ear(b))
    glad = mood.startswith("content")
    moustache(b, 15000, "#a8a098", 2.3 if not glad else 1.7, greyed("#f4efe8", lambda at: 0.55), high=1.05, twist=0.85 if glad else 0.05 if mood.startswith("beaten") else 0.40, thick=0.019)
    b.brows("#8f8880", 860, thick=0.66, length=1.6, wild=0.28, size=0.020, grey=greyed("#ece6de", lambda at: 0.45))
    b.lashes(0.32, 70)

    # the cap that somebody knitted for him
    lean, c = turn("x", 7) @ turn("f", -5), np.array([0, -0.9, 5.2], np.float32)

    def own(p):
        q = (p - c) @ lean
        return q, np.arctan2(q[:, 0], q[:, 1])

    def cap(p):
        q, a = own(p)
        d = ball(q, (0, -0.4, 0), (8.6, 10.2, 11.2))
        rows = knit(a * 7.6, q[:, 2] * 1.15 + 40)
        top = np.maximum(np.maximum(np.abs(d) - 0.35, 0.5 - q[:, 2]) - 0.20 * rows, -9)
        r = np.sqrt((q[:, 0] / 8.7) ** 2 + ((q[:, 1] + 0.4) / 10.3) ** 2)
        rib = 0.26 * np.abs(np.sin(a * 21))
        brim = np.sqrt((np.maximum(np.abs(r - 1.03) * 9.0 - 0.25, 0)) ** 2 + (np.maximum(np.abs(q[:, 2] - 1.5) - 1.35, 0)) ** 2) - 0.65 - rib
        return np.minimum(top, brim)

    def capwool(v):
        q, a = own(v)
        col = np.ones((len(v), 3)) * linear("#1f5f73")
        z = q[:, 2] + 0.18 * np.abs((a * 7.6) % 1 - 0.5) * 4
        col = mix(col, linear("#efdcb2"), step(0.12, 0.0, np.abs(z - 5.2) - 0.62))
        col = mix(col, linear("#c8502e"), step(0.12, 0.0, np.abs(z - 6.9) - 0.42))
        return col * (1 + 0.12 * noise(v, 0.6))[:, None]
    b.piece(cap, (-13, -15, 2), (13, 14, 20), material("capwool", attribute="tone", rough=0.95, sheen=0.7, bump=[("noise", 16.0, 0.05)]), capwool, 0.18 if QUICK else 0.11, True)

    body = C.torso(16.4, 1.02, -0.4, 1.06)

    def stripes(v):
        x = v[:, 0] + 0.35 * np.sin(v[:, 2] * 0.25)
        col = np.ones((len(v), 3)) * linear("#d9d3c4")
        col = mix(col, linear("#3c5f7f"), step(0.10, 0.0, np.abs((x / 2.6) % 1 - 0.5) * 2.6 - 0.42))
        col = mix(col, linear("#9a5a3c"), step(0.08, 0.0, np.abs((x / 2.6 + 0.5) % 1 - 0.5) * 2.6 - 0.10))
        return col * (1 + 0.09 * noise(v, 1.2))[:, None]
    dress(b, body, stripes, wear=1.3, seed=3.0, wide=30)
    # a scarf against the wind
    wool = material("neck", attribute="tone", rough=0.92, sheen=0.6, bump=[("noise", 22.0, 0.06)])

    def checks(v, s, r):
        u, h, away, off = s.where(v, True)
        col = np.ones((len(v), 3)) * linear("#d8a23a")
        col = mix(col, linear("#8c2f22"), 0.85 * step(-0.1, 0.1, np.sin(u * 1.5)) * step(-0.1, 0.1, np.sin(off * 2.4)))
        return col * (1 + 0.10 * noise(v, 0.6))[:, None]
    wound(b, [(-1.0, -8.2, -11.0), (-6.4, -4.3, -12.0), (-6.7, 2.0, -14.2), (-2.4, 5.6, -16.6), (3.0, 5.6, -16.8), (6.8, 1.8, -14.4), (6.6, -4.3, -12.0), (1.0, -8.2, -11.0)], 3.4, wool, checks, flat=0.46, deep=1.3)
    wound(b, [(1.0, 7.6, -17.6), (3.6, 9.6, -21.5), (4.8, 11.0, -27.0), (5.2, 12.0, -34.0), (5.4, 12.4, -50.0)], 4.4, wool, checks, flat=0.26, deep=0.9)
    # the net over his shoulder, with floats of cork
    net(b, body, [(-7.0, -9.0, -14.0), (-11.5, -3.0, -16.2), (-13.6, 5.0, -20.0), (-14.0, 9.8, -28.0), (-13.4, 12.0, -37.0), (-13.0, 12.6, -50.0)])
    b.light(SUN, keyfrom=(56, 62, 42), key="#ffdcae", power=1.35, fill="#6f90ac", fillpower=0.55, rimpower=0.85, second=0.6, eye=1.4)
    b.shoot(path, part)


def net(b, body, pts):
    r = 4.6
    s = C.loop(pts, r, flat=0.42, many=5)

    def lines(u, off):
        a, c = (u + off * 1.25) / 1.9, (u - off * 1.25) / 1.9
        return np.minimum(np.abs(a - np.round(a)), np.abs(c - np.round(c))) * 1.9 * 0.62

    def form(p):
        u, h, away, off = s.where(p, True)
        fold = 0.5 * np.sin(off * 1.35 + 0.7 * np.sin(u * 0.30))
        d = s(p) - fold
        return np.maximum(np.sqrt(np.maximum(np.abs(d + 0.1) - 0.05, 0) ** 2 + lines(u + 0.8 * np.sin(off * 1.35), off) ** 2) - 0.21, -(p[:, 2] + 50))
    b.piece(form, np.min(pts, 0) - r - 1, np.max(pts, 0) + r + 1, material("twine", "#3fae9c", rough=0.7, sheen=0.4), None, 0.15 if QUICK else 0.09)
    b.piece(lambda p: s(p) + 0.75 - 0.4 * np.sin(s.where(p, True)[3] * 1.35), np.min(pts, 0) - r - 1, np.max(pts, 0) + r + 1, material("within", "#1f5c56", rough=0.95), None, 0.24)
    line = curve(np.array(pts) + np.array([4.6, 2.2, 0.8]), 8)
    b.piece(lambda p: tube(p, line, 0.26), line.min(0) - 1, line.max(0) + 1, material("rope", "#e0cfa4", rough=0.9), None, 0.12)
    for n in (15, 22, 28, 34):
        at, way = line[n], line[n + 1] - line[n]
        way = way / np.linalg.norm(way) * 0.95
        b.piece(lambda p: rod(p, at - way, at + way, 1.05), at - 3, at + 3, material("cork", "#d8642c", rough=0.8, bump=[("noise", 6.0, 0.08)]), None, 0.13)


@person("simsim")
def simsim(mood, size, samples, path, part=None):
    k = dict(wide=0.91, long=1.05, skull=0.96, jaw=0.88, chin=0.90, chinlong=0.2, cheek=1.10, hollow=0.10, neck=0.70, brow=0.70, arch=1.25, eyehigh=1.28, eyewide=1.12, hood=0.0, nose=1.12, nosewide=1.05, nosebend=0.12, nosetip=1.10, mouth=1.20, lips=0.95, age=0.0, ears=1.45, earout=0.42, adam=1.0)
    k.update(moods(mood, dict(smile=1.20, open=0.80, lift=0.75, sad=0.18), dict(smile=1.30, open=1.25, squint=0.35, lift=0.8), dict(sad=0.55, lift=0.5, press=0.2, smile=0.05), talk=0.85))
    b = Bust(size, samples, k, pose=(12, 2, 9), seed=84, mood=mood, body=-6, sink=-2.2)
    line = H.scalp(line=6.2, temple=0.4, side=2.2)
    b.skin("#b0764a", "#9a4f42", red="#c04e30", much=0.44, under=0.0, scalps=lambda v: line(v) * step(7.0, 6.4, np.abs(v[:, 0])), scalpcolour="#1c1310")
    b.eyes("#4a2a12", pupil=0.44)
    b.teeth("#f4eee2")
    ears = lambda p: -0.42 - ball(np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], -1), (8.4, -1.6, -1.6), (2.9, 4.6, 5.0))
    out = lambda p: H.unit(p - np.array([0, -1.5, 3.0], np.float32))
    b.hair(line, 46000, lambda p, t: out(p) + np.array([0.15, 0.10, 0.35 - 0.6 * t]), lambda s: 0.9 + 5.0 * step(2.5, 9, s[:, 2]), lambda p, t: 0.1 + 3.6 * t * step(1, 8, p[:, 2]) + 1.0 * t, "#1f1511", guides=360, steps=20, clump=0.93, curl=0.62, turns=2.6, stray=0.05, thick=0.016, cutoff=0.15, inside=ears, grey=greyed("#4a3020", lambda at: 0.3), rough=0.24)
    b.brows("#1f1511", 560, thick=0.42, length=1.0, wild=0.14, size=0.017)
    b.lashes(0.52, 100, 0.3)

    body = C.torso(12.2, 0.84, -1.2, 0.82)

    def check(v):
        x, z = v[:, 0] + 0.15 * np.sin(v[:, 2] * 0.5), v[:, 2] + 0.35 * v[:, 1]
        a, c = step(-0.12, 0.12, np.sin(x * 1.75)), step(-0.12, 0.12, np.sin(z * 1.75))
        col = np.ones((len(v), 3)) * linear("#efe9dc")
        return mix(mix(col, linear("#4f9fc0"), 0.55 * a), linear("#1f6a94"), 0.55 * c) * (1 + 0.07 * noise(v, 1.0))[:, None]
    shirt = material("shirt", attribute="tone", rough=0.8, sheen=0.3, bump=[("noise", 24.0, 0.04)])
    low, high = (-26, -13, -48), (26, 18, -9)
    b.piece(lambda p: body(p) - C.folds(p, 1.3, 6.0) - 0.2, low, high, shirt, check, 0.22 if QUICK else 0.15)
    b.piece(lambda p: C.ring(p, (0, -2.6, 0), 5.1, -0.16, -21.6, -15.4, 0.38, gap=0.9, flare=0.20, front=2.2), (-11, -12, -24), (11, 11, -10), shirt, check, 0.14)
    # a waistcoat that is never closed: it has no sleeves
    red = material("waistcoat", attribute="tone", rough=0.8, sheen=0.4, bump=[("noise", 18.0, 0.05)])
    vee = lambda p: 2.6 + 0.10 * np.maximum(p[:, 2] + 40, 0) - np.abs(p[:, 0]) * 1.0
    side = lambda p: np.abs(p[:, 0]) - 12.3 + 0.10 * np.maximum(-p[:, 2] - 24, 0) * 0 - 0.012 * (p[:, 2] + 30) ** 2 * (p[:, 2] < -30)
    trim = lambda v: np.minimum(np.abs(vee(v) + 0.7), np.abs(side(v) + 0.7)) - 0.22
    b.piece(lambda p: meet(np.abs(body(p) - 0.95) - 0.42, np.maximum(vee(p), side(p)), 0.3), low, high, red, lambda v: mix(np.ones((len(v), 3)) * linear("#9a2f2a"), linear("#e8b24a"), step(0.10, 0.0, trim(v))) * (1 + 0.10 * noise(v, 1.1))[:, None], 0.2 if QUICK else 0.13)
    # the towel of somebody who sells tea
    cotton = material("towel", attribute="tone", rough=0.95, sheen=0.7, bump=[("noise", 14.0, 0.08)])

    def towel(v, s, r):
        u, h, away, off = s.where(v, True)
        col = np.ones((len(v), 3)) * linear("#f4efe4")
        for at in (3.2, 4.4):
            col = mix(col, linear("#c8402e"), step(0.12, 0.0, np.abs(u - s_end + at) - 0.32))
        return col * (1 + 0.06 * noise(v, 0.5))[:, None]
    pts = [(-9.0, -9.0, -19.0), (-9.6, -4.0, -17.0), (-10.0, 1.5, -18.0), (-10.4, 6.4, -23.0), (-10.4, 9.6, -30.0), (-10.0, 10.6, -37.0)]
    s_end = float(np.linalg.norm(np.diff(curve(pts, 5), axis=0), axis=1).sum())
    wound(b, pts, 3.7, cotton, towel, flat=0.32, deep=0.8)
    b.light(SUN, keyfrom=(-54, 60, 46), key="#ffdfb4", power=1.12, fill="#8096a8", fillpower=0.55, rimpower=0.8, second=0.6, eye=1.4)
    b.shoot(path, part)
