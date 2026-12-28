"""What lies behind them: their country out of focus, painted by code."""
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
from paint import grain

ALL = {}


def place(f):
    ALL[f.__name__.replace("_", "-")] = f
    return f


def rgb(c):
    return np.array([int(c[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def sky(w, h, *stops):
    """Colours from above to below: (height 0 to 1, colour)."""
    y = np.linspace(0, 1, h)
    return np.stack([np.interp(y, [s[0] for s in stops], [rgb(s[1])[i] for s in stops]) for i in range(3)], -1)[:, None].repeat(w, 1)


def blur(m, r):
    return gaussian_filter(m, r)


def over(im, mask, colour):
    c = rgb(colour) if isinstance(colour, str) else colour
    return im * (1 - mask[..., None]) + c * mask[..., None]


def shape(w, h, draw, soft):
    """What draw(pen, scale) draws in white, out of focus. It counts as if the picture were 1024 x 1280."""
    m = Image.new("L", (w, h), 0)
    s = h / 1280
    pen = ImageDraw.Draw(m)

    class Pen:
        def line(self, p, wide=4): pen.line([(x * s, y * s) for x, y in p], 255, max(1, int(wide * s)))
        def area(self, p): pen.polygon([(x * s, y * s) for x, y in p], 255)
        def ball(self, x, y, r, r2=None): pen.ellipse([(x - r) * s, (y - (r2 or r)) * s, (x + r) * s, (y + (r2 or r)) * s], 255)
        def box(self, a, b, c, d): pen.rectangle([a * s, b * s, c * s, d * s], 255)
    draw(Pen())
    return blur(np.asarray(m) / 255.0, soft * s)


def ridge(w, h, at, rough, seed, soft, slope=0.0, jag=1.0):
    """Hills: everything below a line that goes up and down."""
    rng = np.random.default_rng(seed)
    x = np.linspace(0, 1, w)
    y = np.zeros(w)
    for n in range(1, 8):
        y += np.sin(x * n * 4.1 * jag + rng.uniform(0, 6.3)) * rng.uniform(0.4, 1) / n ** 1.25
    y = (at + slope * (x - 0.5) + rough * y) * h
    return blur((np.arange(h)[:, None] > y[None]).astype(float), soft * h / 1280)


def clouds(w, h, seed, sizes=(26, 60, 130), wide=3.0):
    s = h / 1280
    rng = np.random.default_rng(seed)
    g = sum(gaussian_filter(rng.normal(size=(h, w)), (a * s, a * s * wide)) * a for a in sizes)
    return g / g.std()


def lights(im, w, h, seed, many, low, high, colours, size=(7, 22), power=0.55):
    """Lamps far away, out of focus."""
    rng = np.random.default_rng(seed)
    for _ in range(many):
        x, y, r = rng.uniform(0, 1024), rng.uniform(low, high), rng.uniform(*size)
        m = shape(w, h, lambda p: p.ball(x, y, r), 2.5)
        im = im + (m * power * rng.uniform(0.3, 1))[..., None] * rgb(colours[rng.integers(len(colours))])
    return im


@place
def russia(w, h):
    """The frozen sea in the evening, dark firs, and snow in the air."""
    im = sky(w, h, (0, "#3a5470"), (0.35, "#7f97ab"), (0.55, "#d9b9a4"), (0.62, "#e9cdb4"), (0.64, "#b9c6d2"), (1, "#5e7488"))
    im = im + 0.05 * clouds(w, h, 1)[..., None] * np.array([1.0, 0.95, 0.9])
    im = over(im, ridge(w, h, 0.60, 0.02, 4, 9) * 0.5, "#6c8093")
    rng = np.random.default_rng(3)

    def firs(p):
        for side in (0, 1):
            for n in range(9):
                x = (-30 + n * 34 if side == 0 else 1050 - n * 32) + rng.uniform(-10, 10)
                t = 520 + 230 * (n / 9) ** 1.3 + rng.uniform(-40, 40)
                p.area([(x, t), (x + 46 - 2 * n, 900), (x - 46 + 2 * n, 900)])
    im = over(im, shape(w, h, firs, 9), "#22343c")
    im = over(im, ridge(w, h, 0.69, 0.012, 9, 12), "#a9b9c6")
    snow = shape(w, h, lambda p: [p.ball(rng.uniform(0, 1024), rng.uniform(0, 1280), rng.uniform(2, 8)) for _ in range(120)], 3)
    return over(im, 0.75 * snow, "#eef4fa")


@place
def france(w, h):
    """High white cliffs over the sea, after the sun has gone."""
    im = sky(w, h, (0, "#2b3f6a"), (0.28, "#6b6f9a"), (0.45, "#d99a86"), (0.53, "#f3c79a"), (0.55, "#54739a"), (1, "#16294a"))
    im = im + 0.045 * clouds(w, h, 5, wide=5)[..., None] * np.array([1.2, 0.9, 0.8])
    cliff = shape(w, h, lambda p: (p.area([(-20, 330), (150, 345), (215, 390), (250, 520), (275, 720), (-20, 740)]), p.area([(250, 560), (330, 575), (352, 720), (260, 724)])), 8)
    im = over(im, cliff, sky(w, h, (0, "#e8d8cc"), (0.4, "#d8bfb4"), (0.58, "#8a86a0"), (1, "#8a86a0")))
    im = over(im, shape(w, h, lambda p: p.area([(-20, 318), (150, 332), (220, 385), (120, 366), (-20, 360)]), 6), "#54684c")
    im = over(im, shape(w, h, lambda p: p.area([(850, 600), (1040, 560), (1040, 716), (820, 716)]), 9), "#5a628a")
    return lights(im, w, h, 2, 16, 640, 712, ["#ffd48a", "#ffb060"], (4, 10), 0.6)


@place
def egypt(w, h):
    """A new bridge over a wide river, in the gold of the late afternoon."""
    im = sky(w, h, (0, "#4a8fb5"), (0.3, "#9cc4c4"), (0.5, "#f4d492"), (0.56, "#f9dfa0"), (0.57, "#d9b468"), (0.75, "#5e9aa0"), (1, "#2f6a78"))
    im = im + 0.03 * clouds(w, h, 7, wide=4)[..., None]
    im = over(im, ridge(w, h, 0.545, 0.018, 12, 8), "#c79a5e")

    def bridge(p):
        p.line([(-20, 640), (1044, 560)], 20)
        for x, y in ((130, 628), (880, 571)):
            p.box(x - 14, y - 330, x + 14, y + 150)
            for n in range(1, 9):
                p.line([(x, y - 320 + n * 8), (x - n * 48, y + n * 3.6)], 4)
                p.line([(x, y - 320 + n * 8), (x + n * 48, y - n * 3.6)], 4)
    im = over(im, 0.9 * shape(w, h, bridge, 5), "#7a4c34")

    def palms(p):
        for x, t in ((40, 560), (95, 600), (985, 530), (930, 590)):
            p.line([(x, 760), (x + 6, t)], 11)
            for n in range(11):
                a = n * 0.571
                p.line([(x + 6, t), (x + 6 + 52 * np.cos(a), t + 26 * np.sin(a) - 14), (x + 6 + 86 * np.cos(a), t + 50 * np.sin(a) + 12)], 9)
    return over(im, 0.92 * shape(w, h, palms, 7), "#3f5a34")


@place
def usa(w, h):
    """The open sea in the first sun, and the deck of a carrier with its aircraft."""
    im = sky(w, h, (0, "#3f7fb8"), (0.3, "#86b6d8"), (0.48, "#f6d9ae"), (0.54, "#ffe9bd"), (0.55, "#6f9fb8"), (0.7, "#2f6e92"), (1, "#153f5e"))
    im = im + 0.05 * clouds(w, h, 11, wide=3.5)[..., None] * np.array([1.0, 1.0, 0.95])
    im = im + (blur(shape(w, h, lambda p: p.ball(860, 655, 60), 26), 6 * h / 1280) * 0.55)[..., None] * rgb("#fff0c8")

    def ship(p):
        p.area([(-20, 690), (330, 700), (300, 780), (-20, 800)])
        p.box(90, 560, 180, 700); p.box(110, 500, 150, 570); p.line([(130, 510), (130, 400)], 7); p.line([(100, 455), (160, 455)], 5)
        for x in (215, 275):
            p.area([(x - 34, 694), (x + 30, 690), (x + 34, 678), (x - 10, 676), (x - 22, 650), (x - 34, 650)])
    im = over(im, 0.92 * shape(w, h, ship, 6), "#4c6072")
    jet = shape(w, h, lambda p: [p.area([(x, y), (x + 58 * k, y + 15 * k), (x + 40 * k, y + 20 * k), (x + 10 * k, y + 42 * k), (x + 14 * k, y + 20 * k), (x - 8 * k, y + 16 * k)]) for x, y, k in ((800, 190, 1.5), (905, 255, 1.2), (715, 262, 1.2))], 4)
    return over(im, 0.75 * jet, "#46607a")


@place
def germany(w, h):
    """A hall where machines are made: lamps in rows, and a crane under the roof."""
    im = sky(w, h, (0, "#24343c"), (0.35, "#45606a"), (0.62, "#8fa3a0"), (0.7, "#5d6c6c"), (1, "#28343a"))

    def roof(p):
        for n in range(-6, 7):
            p.line([(512 + n * 60, 520), (512 + n * 260, -40)], 12)
        for y, t in ((60, 20), (210, 14), (330, 10), (420, 7)):
            p.line([(-20, y), (1044, y)], t)
    im = over(im, 0.65 * shape(w, h, roof, 7), "#17242b")
    windows = shape(w, h, lambda p: [p.box(x, 560, x + 34, 720) for x in range(-10, 1040, 52)], 9)
    im = im + (windows * 0.42)[..., None] * rgb("#ffe6b0")
    im = over(im, shape(w, h, lambda p: (p.box(-20, 250, 1044, 292), p.box(800, 292, 870, 350), p.line([(835, 350), (835, 560)], 7), p.ball(835, 575, 20)), 6), "#c98a22")
    tank = shape(w, h, lambda p: (p.area([(-20, 760), (250, 760), (290, 810), (270, 860), (-20, 860)]), p.area([(20, 700), (170, 700), (200, 762), (0, 762)]), p.line([(180, 725), (400, 708)], 15)), 9)
    im = over(im, 0.9 * tank, "#33443a")
    for x, y, r in ((110, 130, 30), (330, 130, 26), (700, 130, 26), (930, 130, 30), (215, 270, 17), (770, 270, 17)):
        im = im + (shape(w, h, lambda p: p.ball(x, y, r, r * 0.5), 6) * 0.8)[..., None] * rgb("#ffe9c0")
        im = im + (shape(w, h, lambda p: p.ball(x, y, r * 2.6), 26) * 0.14)[..., None] * rgb("#ffe9c0")
    return im


@place
def pakistan(w, h):
    """Mountains of salt under the clouds of the monsoon, and lightning far away."""
    im = sky(w, h, (0, "#2c3c54"), (0.25, "#4c5f7c"), (0.45, "#b08c96"), (0.56, "#f0b69a"), (1, "#8a5a52"))
    c = clouds(w, h, 21, (30, 70, 150), 2.4)
    fade = np.clip(1.15 - np.arange(h) / h * 2.2, 0, 1)[:, None]
    im = im * (1 - 0.30 * fade[..., None] * np.clip(c, 0, 2)[..., None] * 0.8) + 0.07 * (fade * np.clip(-c, 0, 2))[..., None]
    bolt = [(842, 90), (815, 190), (850, 250), (806, 350), (836, 420), (818, 560)]
    im = im + (shape(w, h, lambda p: (p.line(bolt, 7), p.line([(850, 250), (905, 330), (895, 400)], 4)), 2.5) * 0.9)[..., None] * rgb("#dfe6ff")
    im = im + (shape(w, h, lambda p: p.line(bolt, 60), 40) * 0.30)[..., None] * rgb("#a9b8ff")
    im = over(im, ridge(w, h, 0.50, 0.050, 5, 9, 0.02, 1.8), "#8f7f9c")
    im = over(im, ridge(w, h, 0.565, 0.045, 8, 8, -0.05, 2.0), "#d99a90")
    im = over(im, ridge(w, h, 0.64, 0.035, 14, 10, 0.06, 1.6), "#b8706a")
    return im + 0.04 * clouds(w, h, 4, (12, 30), 0.6)[..., None] * (np.arange(h) > 0.55 * h)[:, None, None]


@place
def ukraine(w, h):
    """The wide steppe in summer, a windmill, and sunflowers up to the road."""
    im = sky(w, h, (0, "#2f78c0"), (0.35, "#7fb8e0"), (0.52, "#e6ecd8"), (0.56, "#f6e3a8"), (0.57, "#d9ac3a"), (0.72, "#c08a1c"), (1, "#5a5a22"))
    c = clouds(w, h, 33, (22, 60, 110), 2.6)
    im = over(im, np.clip(c - 0.35, 0, 1) * 0.75 * np.clip(1.25 - np.arange(h) / h * 2.1, 0, 1)[:, None], "#ffffff")
    im = over(im, ridge(w, h, 0.565, 0.006, 3, 5), "#c9a03a")

    def mill(p):
        p.area([(846, 735), (926, 735), (908, 610), (864, 610)]); p.area([(858, 614), (914, 614), (886, 574)])
        for a in (0.5, 2.07, 3.64, 5.21):
            p.line([(886, 612), (886 + 118 * np.cos(a), 612 + 118 * np.sin(a))], 5)
            p.area([(886 + 30 * np.cos(a), 612 + 30 * np.sin(a)), (886 + 118 * np.cos(a), 612 + 118 * np.sin(a)), (886 + 118 * np.cos(a) - 22 * np.sin(a), 612 + 118 * np.sin(a) + 22 * np.cos(a)), (886 + 30 * np.cos(a) - 22 * np.sin(a), 612 + 30 * np.sin(a) + 22 * np.cos(a))])
    im = over(im, 0.9 * shape(w, h, mill, 5), "#6a4a34")
    rng = np.random.default_rng(8)
    for row in range(9):
        y, r = 750 + row * row * 6.2, 7 + row * 4.2
        xs = rng.uniform(-20, 1044, 34 - 2 * row)
        im = over(im, 0.8 * shape(w, h, lambda p: [p.box(x - r * 0.2, y, x + r * 0.2, y + 5 * r) for x in xs], 5), "#4c6426")
        im = over(im, 0.95 * shape(w, h, lambda p: [p.ball(x, y + (n * 37 % 17) - 8, r, r * 0.92) for n, x in enumerate(xs)], 3.5 + row * 0.5), "#f6c21c")
        im = over(im, 0.95 * shape(w, h, lambda p: [p.ball(x, y + (n * 37 % 17) - 8, r * 0.42) for n, x in enumerate(xs)], 3 + row * 0.4), "#5a3414")
    return im


@place
def china(w, h):
    """A shipyard in the mist of the morning, seen through the twigs of a plum tree."""
    im = sky(w, h, (0, "#7f9c9c"), (0.3, "#b9cbc0"), (0.52, "#f3e0c2"), (0.62, "#d8c8b0"), (1, "#5f7a7c"))
    im = im + (shape(w, h, lambda p: p.ball(760, 420, 74), 5) * 0.35)[..., None] * rgb("#ff9a6a")
    im = over(im, 0.55 * ridge(w, h, 0.50, 0.045, 6, 10, 0, 1.4), "#8fa8a6")

    def cranes(p):
        for x, t, k in ((70, 330, 1.0), (240, 430, 0.75), (930, 360, 0.95)):
            p.line([(x, 780), (x, t)], 15 * k); p.line([(x + 60 * k, 780), (x + 60 * k, t + 20)], 15 * k)
            p.line([(x - 130 * k, t), (x + 230 * k, t)], 17 * k)
            p.line([(x + 30, t - 80 * k), (x - 130 * k, t)], 6); p.line([(x + 30, t - 80 * k), (x + 230 * k, t)], 6); p.line([(x + 180 * k, t), (x + 180 * k, t + 160 * k)], 4)
        p.area([(-20, 720), (380, 700), (420, 660), (440, 700), (400, 800), (-20, 800)])
    im = over(im, 0.75 * shape(w, h, cranes, 6), "#6a8486")
    im = over(im, np.exp(-((np.arange(h)[:, None] / h - 0.63) / 0.07) ** 2) * np.ones((1, w)) * 0.7, "#e8ddc8")
    twigs = shape(w, h, lambda p: (p.line([(1044, 40), (900, 110), (780, 120), (690, 180)], 15), p.line([(900, 110), (840, 200), (800, 235)], 9), p.line([(1044, 230), (960, 250), (900, 310)], 11)), 5)
    im = over(im, twigs, "#3a2a26")
    rng = np.random.default_rng(5)
    spots = [(rng.uniform(690, 1030), 0) for _ in range(34)]
    spots = [(x, np.interp(x, [690, 780, 900, 1044], [180, 120, 110, 40]) + rng.normal() * 34) for x, _ in spots] + [(rng.uniform(890, 1030), rng.uniform(215, 320)) for _ in range(12)]
    im = over(im, shape(w, h, lambda p: [p.ball(x, y, 15) for x, y in spots], 6), "#f3a9b6")
    return over(im, 0.8 * shape(w, h, lambda p: [p.ball(x, y, 5) for x, y in spots], 3), "#c03a5c")


@place
def north_korea(w, h):
    """The sea at four in the morning. It belongs to nobody."""
    im = sky(w, h, (0, "#0c1630"), (0.35, "#1f3a62"), (0.54, "#5f86a8"), (0.56, "#1c3c5c"), (1, "#060f22"))
    im = im + 0.035 * clouds(w, h, 17, wide=4)[..., None]
    rng = np.random.default_rng(2)
    im = im + (shape(w, h, lambda p: [p.ball(rng.uniform(0, 1024), rng.uniform(0, 480), rng.uniform(1, 3.2)) for _ in range(90)], 1.2) * 0.8)[..., None]
    im = im + (shape(w, h, lambda p: p.ball(190, 250, 170), 70) * 0.22)[..., None] * rgb("#bcd4ff")
    im = over(im, shape(w, h, lambda p: p.ball(190, 250, 74), 4), "#f3f1e2")
    im = over(im, 0.25 * shape(w, h, lambda p: (p.ball(170, 235, 17), p.ball(215, 270, 24), p.ball(200, 215, 11)), 7), "#a9b4c0")
    im = over(im, 0.9 * ridge(w, h, 0.525, 0.030, 9, 7, -0.05, 1.5) * (np.arange(w)[None] > 0.56 * w), "#0f2038")
    glints = shape(w, h, lambda p: [p.line([(190 + rng.normal() * (12 + n * 1.0), 725 + n * 6), (190 + rng.normal() * (12 + n * 1.0) + 40, 725 + n * 6)], 4) for n in range(80)], 3)
    im = im + (glints * 0.6)[..., None] * rgb("#d9e4f4")
    im = over(im, 0.92 * shape(w, h, lambda p: (p.area([(780, 742), (960, 742), (985, 716), (890, 712), (872, 690), (838, 690), (826, 712), (760, 716)]), p.line([(852, 690), (852, 640)], 5)), 5), "#0a1526")
    return lights(im, w, h, 6, 2, 690, 712, ["#ff5030", "#ffd080"], (5, 8), 1.0)


@place
def iran(w, h):
    """Bare mountains with snow on them in the last light, and all the birds coming home."""
    im = sky(w, h, (0, "#3a3c78"), (0.28, "#8a5a90"), (0.46, "#f08a5c"), (0.55, "#ffc878"), (1, "#7a4a52"))
    im = im + 0.045 * clouds(w, h, 27, wide=5)[..., None] * np.array([1.1, 0.8, 0.8])
    far = ridge(w, h, 0.50, 0.065, 10, 6, 0, 1.7)
    snow = np.clip(far - ridge(w, h, 0.555, 0.090, 10, 12, 0, 1.7), 0, 1)
    im = over(im, far, "#6f5a86")
    im = over(im, snow * 0.8, "#f7cdb4")
    im = over(im, ridge(w, h, 0.61, 0.030, 18, 9, 0.05, 1.9), "#8c5a5e")
    im = over(im, ridge(w, h, 0.70, 0.020, 23, 11, -0.05, 1.5), "#5a3c4c")
    rng = np.random.default_rng(12)

    def birds(p):
        for n in range(64):
            a = n / 64
            x, y = (30 + 330 * a if n % 2 else 1000 - 280 * a) + rng.normal() * 34, 120 + 300 * a * (1 - 0.4 * a) + rng.normal() * 44
            s = 6 + 13 * rng.random() * (1 - 0.4 * a)
            up = rng.uniform(-0.5, 0.9)
            p.area([(x - 1.7 * s, y - up * s), (x - 0.5 * s, y - 0.25 * s), (x, y), (x - 0.4 * s, y + 0.22 * s)])
            p.area([(x + 1.7 * s, y - up * s), (x + 0.5 * s, y - 0.25 * s), (x, y), (x + 0.4 * s, y + 0.22 * s)])
            p.ball(x, y, s * 0.34, s * 0.24)
    return over(im, 0.85 * shape(w, h, birds, 2.2), "#2c2238")
