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
    im = im + (shape(w, h, lambda p: (p.line(bolt, 8), p.line([(850, 250), (905, 330), (895, 400)], 4)), 10) * 0.60)[..., None] * rgb("#dfe6ff")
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
    """Her shipyard in the mist of the morning."""
    im = sky(w, h, (0, "#7f9c9c"), (0.3, "#b9cbc0"), (0.52, "#f3e0c2"), (0.62, "#d8c8b0"), (1, "#5f7a7c"))
    im = im + (shape(w, h, lambda p: p.ball(760, 420, 74), 5) * 0.35)[..., None] * rgb("#ff9a6a")
    im = over(im, 0.55 * ridge(w, h, 0.50, 0.045, 6, 10, 0, 1.4), "#8fa8a6")

    def cranes(p):      # high ones on two legs, with one arm up over the ship that grows
        for x, t, k, s_ in ((70, 470, 1.0, 1), (905, 500, 0.95, -1)):
            for leg in (-46, 46):
                p.line([(x + leg * k, 800), (x + leg * 0.7 * k, t)], 13)
            p.line([(x - 44 * k, t + 110), (x + 44 * k, t + 200)], 6); p.line([(x + 44 * k, t + 110), (x - 44 * k, t + 200)], 6)
            p.box(x - 58 * k, t - 34, x + 58 * k, t + 8)
            p.line([(x - s_ * 95 * k, t - 12), (x + s_ * 20 * k, t - 12), (x + s_ * 215 * k, t - 190 * k)], 15)
            p.line([(x + s_ * 170 * k, t - 150 * k), (x + s_ * 170 * k, t + 40)], 4); p.box(x + s_ * 170 * k - 13, t + 40, x + s_ * 170 * k + 13, t + 66)
        p.area([(-20, 716), (330, 706), (372, 660), (384, 800), (-20, 800)]); p.area([(640, 706), (1044, 716), (1044, 800), (620, 800), (600, 662)])
        for n in range(6):
            p.box(690 + n * 58, 676 - 22 * (n % 3), 740 + n * 58, 712)

    im = over(im, 0.85 * shape(w, h, cranes, 5), "#54706f")
    im = over(im, np.exp(-((np.arange(h)[:, None] / h - 0.63) / 0.07) ** 2) * np.ones((1, w)) * 0.7, "#e8ddc8")
    return lights(im, w, h, 9, 12, 520, 800, ["#ffdf9a", "#ff9a60"], (5, 10), 0.7)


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


def soft_light(im, w, h, x, y, r, colour, much):
    return im + (shape(w, h, lambda p: p.ball(x, y, r), r * 0.45) * much)[..., None] * rgb(colour)


@place
def anisa(w, h):
    """Her house: white lime, a blue door, and a geranium in a tin."""
    im = sky(w, h, (0, "#e9dfcb"), (0.6, "#dccdb2"), (1, "#a8947a"))
    im = im + 0.030 * clouds(w, h, 41, (14, 40, 110), 1.2)[..., None]
    im = over(im, 0.35 * shape(w, h, lambda p: p.area([(-20, 0), (420, 0), (120, 1300), (-20, 1300)]), 40), "#b9b3c0")
    # the door, in its deep frame
    im = over(im, shape(w, h, lambda p: p.box(560, 60, 1044, 1300), 5), "#8f7f6c")
    im = over(im, shape(w, h, lambda p: p.box(592, 96, 1044, 1300), 4), "#2478a4")
    im = over(im, 0.8 * shape(w, h, lambda p: [p.box(x, 96, x + 7, 1300) for x in (690, 790, 890, 990)], 3), "#123f5e")
    im = over(im, 0.5 * shape(w, h, lambda p: [p.box(x, 96, x + 9, 1300) for x in (600, 700, 800, 900, 1000)], 4), "#6fb8d6")
    im = over(im, shape(w, h, lambda p: (p.box(592, 250, 1044, 306), p.box(592, 860, 1044, 916)), 4), "#1c6890")
    im = over(im, shape(w, h, lambda p: [p.ball(x, y, 9) for y in (278, 888) for x in (640, 740, 840, 940)], 2.5), "#d8b46a")
    im = im * (1 - 0.35 * (shape(w, h, lambda p: p.box(592, 96, 1044, 190), 26))[..., None])
    # the ledge with the tin
    im = over(im, shape(w, h, lambda p: p.box(-20, 700, 240, 740), 5), "#c9b594")
    im = over(im, 0.7 * shape(w, h, lambda p: p.box(-20, 740, 230, 775), 9), "#8c7a66")
    im = over(im, shape(w, h, lambda p: p.area([(58, 560), (182, 560), (174, 702), (66, 702)]), 4), "#d9a233")
    im = over(im, shape(w, h, lambda p: p.box(62, 604, 179, 660), 4), "#b8382c")
    rng = np.random.default_rng(5)
    leaf = [(120 + rng.normal() * 58, 470 + rng.normal() * 52, rng.uniform(16, 30)) for _ in range(46)]
    im = over(im, shape(w, h, lambda p: [p.ball(*q) for q in leaf], 5), "#3f6a34")
    im = over(im, 0.8 * shape(w, h, lambda p: [p.ball(x - 5, y - 8, r * 0.5) for x, y, r in leaf[::2]], 5), "#7fa04a")
    for x, y in ((70, 400), (150, 372), (205, 440), (108, 455), (40, 480)):
        im = over(im, shape(w, h, lambda p: [p.ball(x + 17 * np.cos(a), y + 15 * np.sin(a), 13) for a in np.arange(0, 6.2, 0.9)], 4), "#e0382c")
        im = over(im, 0.7 * shape(w, h, lambda p: p.ball(x - 5, y - 8, 9), 5), "#ff8a70")
    return im


@place
def karima(w, h):
    """High above the sea: clouds beside her, a rail, and small boats far below."""
    im = sky(w, h, (0, "#4f94c4"), (0.30, "#9ac6dc"), (0.46, "#f2dfbe"), (0.50, "#f6e2ba"), (0.51, "#6fb0b8"), (0.72, "#3a8a9c"), (1, "#1d5a74"))
    c = clouds(w, h, 52, (24, 60, 120), 2.2)
    high = np.clip(1.1 - np.arange(h) / h * 1.7, 0, 1)[:, None]
    im = over(im, np.clip(c - 0.1, 0, 1) * 0.55 * high, "#ffffff")

    def heap(seed, x, y, many, wide, tall):
        rng = np.random.default_rng(seed)
        return [(x + rng.normal() * wide, y - abs(rng.normal()) * tall, rng.uniform(26, 62)) for _ in range(many)]
    for q, dark in ((heap(1, 120, 500, 26, 120, 70), 34), (heap(2, 930, 610, 26, 120, 80), 30), (heap(3, 60, 830, 20, 110, 44), 26)):
        im = over(im, 0.92 * shape(w, h, lambda p: [p.ball(x, y + dark, r) for x, y, r in q], 15), "#a9bccb")
        im = over(im, 0.92 * shape(w, h, lambda p: [p.ball(x, y, r * 0.92) for x, y, r in q], 14), "#fbf3e6")
    boats = shape(w, h, lambda p: [p.area([(x - 11, y), (x + 11, y), (x + 1, y - 26)]) for x, y in ((250, 700), (300, 742), (770, 735), (815, 800))], 2.5)
    im = over(im, 0.9 * boats, "#fdf6e6")
    im = im + (shape(w, h, lambda p: [p.line([(x - 26, y), (x + 26, y)], 3) for x, y in ((200, 760), (330, 800), (720, 770), (850, 730), (250, 860), (790, 850), (960, 790))], 3) * 0.25)[..., None]

    def rail(p):
        p.line([(-20, 900), (1044, 868)], 26)
        p.line([(-20, 1060), (1044, 1034)], 13)
        for x in (60, 330, 700, 970):
            p.box(x - 11, 886 - x * 0.02, x + 11, 1300)
    im = over(im, shape(w, h, rail, 4), "#7a5a3c")
    return over(im, 0.8 * shape(w, h, lambda p: p.line([(-20, 893), (1044, 861)], 7), 3), "#e6bd84")


@place
def awadein(w, h):
    """The harbour of the village in the morning, with the painted bows of its boats."""
    im = sky(w, h, (0, "#5aa0c8"), (0.32, "#a8d0d8"), (0.50, "#f7e2b4"), (0.545, "#fbe6b8"), (0.55, "#5fb0b4"), (0.75, "#2f8a96"), (1, "#175a6a"))
    im = im + 0.040 * clouds(w, h, 61, wide=4)[..., None]
    im = over(im, ridge(w, h, 0.548, 0.005, 6, 5) * (np.arange(h)[:, None] < 0.556 * h), "#c9a878")

    def bow(im, x, y, k, s, hull, band, line):
        """One boat that looks at us from the side: a high bow with bands of paint,."""
        q = lambda pts: [(x + s * a * k, y + b * k) for a, b in pts]
        im = over(im, shape(w, h, lambda p: p.area(q([(-160, 10), (40, 18), (150, -20), (212, -120), (236, -118), (214, 40), (170, 130), (-160, 130)])), 4), hull)
        im = over(im, shape(w, h, lambda p: p.area(q([(-160, 42), (50, 48), (160, 16), (222, -66), (218, -22), (166, 58), (52, 88), (-160, 84)])), 4), band)
        im = over(im, shape(w, h, lambda p: p.line(q([(-160, 12), (40, 20), (150, -18), (214, -118)]), 11 * k), 3), line)
        im = over(im, shape(w, h, lambda p: [p.area(q([(a, b), (a + 13, b - 15), (a + 26, b - 4), (a + 13, b + 12)])) for a, b in ((10, 66), (56, 62), (102, 50), (146, 30))], 2.5), line)
        return over(im, 0.5 * shape(w, h, lambda p: p.area(q([(-160, 112), (178, 112), (150, 136), (-160, 136)])), 8), "#12454f")
    for x, t in ((190, 250), (905, 210)):
        im = over(im, shape(w, h, lambda p: (p.line([(x, 800), (x + 8, t)], 11), p.line([(x + 6, t + 20), (x + (150 if x < 500 else -150), 700)], 3)), 3.5), "#7a5236")
    for x, t, c in ((197, 262, "#e2452e"), (912, 222, "#f2b62e")):
        im = over(im, shape(w, h, lambda p: p.area([(x, t), (x - 74, t + 16), (x - 66, t + 34), (x, t + 44)]), 4), c)
    im = bow(im, 960, 716, 0.95, -1, "#e8b02e", "#1f7f5c", "#fdf3dc")
    im = bow(im, -30, 770, 1.25, 1, "#1f77b4", "#e2452e", "#fdf0d0")
    im = bow(im, 1050, 880, 1.45, -1, "#d8402e", "#f4e6c8", "#1f5f94")
    return im


@place
def simsim(w, h):
    """His cart: the striped umbrella, the brass kettle, and steam."""
    im = sky(w, h, (0, "#c98a5a"), (0.35, "#f0c88a"), (0.58, "#f3d9a8"), (0.62, "#c9a06a"), (1, "#7a5a3c"))
    im = im + 0.03 * clouds(w, h, 71, wide=3)[..., None]
    im = over(im, 0.5 * shape(w, h, lambda p: [p.box(x, y, x + wd, 800) for x, y, wd in ((-20, 520, 130), (120, 580, 110), (700, 560, 120), (840, 500, 90), (930, 560, 120))], 14), "#b98a66")
    # the umbrella above him
    top, seams = (512, -330), [-300, -120, 60, 240, 420, 604, 784, 964, 1144, 1324]
    for n, (a, b) in enumerate(zip(seams, seams[1:])):
        ya, yb = (190 - ((x - 512) / 640) ** 2 * -46 for x in (a, b))
        im = over(im, shape(w, h, lambda p: (p.area([top, (a, ya), (b, yb)]), p.ball((a + b) / 2, (ya + yb) / 2 - 4, (b - a) / 2, 34)), 3.5), "#cf3a2c" if n % 2 else "#f6ead0")
    im = im * (1 - 0.30 * shape(w, h, lambda p: p.box(-20, -20, 1044, 120), 60)[..., None])
    im = over(im, shape(w, h, lambda p: p.box(866, 200, 882, 800), 4), "#8a5a34")
    # the kettle on its fire
    brass, shine, dark = "#c98f2c", "#ffe9a8", "#6a4214"
    x, y = 170, 700
    im = over(im, shape(w, h, lambda p: (p.line([(x - 84, y - 60), (x - 70, y - 170), (x + 70, y - 170), (x + 84, y - 60)], 15), p.area([(x - 60, y - 6), (x - 150, y - 86), (x - 168, y - 80), (x - 86, y + 50)])), 4), dark)
    im = over(im, shape(w, h, lambda p: (p.ball(x, y, 118, 104), p.ball(x, y - 96, 58, 22), p.ball(x, y - 124, 17)), 4), brass)
    im = over(im, 0.75 * shape(w, h, lambda p: p.ball(x + 26, y + 40, 84, 50), 18), dark)
    im = over(im, 0.95 * shape(w, h, lambda p: (p.ball(x - 42, y - 44, 24, 34), p.ball(x - 10, y - 104, 22, 5)), 8), shine)
    im = over(im, shape(w, h, lambda p: p.box(-20, y + 92, 340, y + 124), 4), "#2f7f9a")
    im = over(im, shape(w, h, lambda p: p.box(-20, y + 124, 340, 1300), 5), "#b8382c")
    # glasses of tea on the other side
    im = over(im, shape(w, h, lambda p: p.box(740, 806, 1044, 832), 4), "#d8a840")
    for gx in (800, 880, 960):
        im = over(im, shape(w, h, lambda p: p.area([(gx - 24, 716), (gx + 24, 716), (gx + 19, 806), (gx - 19, 806)]), 3), "#a8341c")
        im = over(im, 0.8 * shape(w, h, lambda p: p.area([(gx - 24, 716), (gx + 24, 716), (gx + 23, 738), (gx - 23, 738)]), 3), "#fbe6c4")
    rng = np.random.default_rng(4)
    for sx, sy in ((20, 590), (800, 690), (880, 690), (960, 690)):
        puffs = [(sx + 34 * np.sin(n * 0.7 + sx) + rng.normal() * 9, sy - n * 30, 16 + n * (4.2 if sx < 500 else 2.2)) for n in range(11)]
        im = over(im, (0.55 if sx < 500 else 0.38) * shape(w, h, lambda p: [p.ball(*q) for q in puffs], 20), "#fff8ea")
    return im
