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
