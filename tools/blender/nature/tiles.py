"""
Paints the pictures that all plants share: one tile of leaves, needles or bark for each kind, 256 points a side, in one file.
A tile shows a handful of leaves with dark between them, its foot at the bottom. The triangles cut out its outline.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[3] / "game/assets/nature"
SIDE, BIG, ACROSS, DOWN = 256, 1024, 8, 5


def rgb(code):
    return np.array([int(code[i:i + 2], 16) for i in (0, 2, 4)], float)


def leaf(draw, foot, turn, long_, wide, colour, belly=0.42, rib=1.18, fold=0.84):
    """One leaf: two halves, one in the light, and its rib."""
    t = np.linspace(0, 1, 9)
    half = wide * np.sin(np.pi * t ** (np.log(0.5) / np.log(belly))) ** 0.85
    along, across = np.array([np.sin(turn), -np.cos(turn)]), np.array([np.cos(turn), np.sin(turn)])
    line = foot + along * (t * long_)[:, None]
    left, right = line + across * half[:, None], line - across * half[:, None]
    lit = across @ [-0.6, -0.8] > 0
    for side, light in ((left, 1.0 if lit else fold), (right, fold if lit else 1.0)):
        draw.polygon([tuple(p) for p in np.concatenate([line, side[::-1]])], fill=tuple(int(c) for c in np.clip(colour * light, 0, 255)))
    draw.line([tuple(p) for p in line[:-1]], fill=tuple(int(c) for c in np.clip(colour * rib, 0, 255)), width=max(2, int(wide * 0.10)))


def leaves(seed, dark, light, count=46, long_=(250, 330), wide=0.23, fan=1.25, odd=None, share=0.0, belly=0.42, spread=0.36, fold=0.84):
    """Leaves in layers around a twig: the lower ones dark, the upper ones in the light."""
    dice, picture = np.random.default_rng(seed), Image.new("RGB", (BIG, BIG), tuple(int(c) for c in rgb(dark) * 0.78))
    draw, dark, light = ImageDraw.Draw(picture), rgb(dark), rgb(light)
    for n in range(count):
        t = n / count
        up = dice.uniform(-0.05, 0.80)
        side = dice.uniform(-1, 1)
        foot = np.array([BIG * (0.5 + side * spread * (0.35 + 0.65 * min(1, up * 2.2))), BIG * (0.99 - up)])
        turn = side * fan + dice.normal(0, 0.28)
        size = dice.uniform(*long_) * (1.0 - 0.25 * t)
        colour = dark + (light - dark) * np.clip(t ** 0.9 + dice.normal(0, 0.09), 0, 1)
        if odd and dice.random() < share:
            colour = colour * 0.35 + rgb(odd) * 0.65 * (0.55 + 0.45 * t)
        leaf(draw, foot, turn, size, size * wide * dice.uniform(0.85, 1.15), colour, belly, fold=fold)
    return picture


def bark(seed, dark, light, up=26, across=3, rings=0.0, spots=None):
    """Runs up the stem and joins itself at both ends."""
    dice = np.random.default_rng(seed)
    f = np.fft.fftfreq(SIDE)[:, None], np.fft.fftfreq(SIDE)[None]
    def soft(a, b):
        n = np.real(np.fft.ifft2(np.fft.fft2(dice.normal(size=(SIDE, SIDE))) * np.exp(-2 * np.pi ** 2 * ((f[0] * a) ** 2 + (f[1] * b) ** 2))))
        return n / n.std()
    h = 0.55 + 0.20 * np.abs(soft(up, across)) - 0.16 * np.abs(soft(up * 0.4, across * 0.5)) + 0.10 * soft(5, 5)
    if rings:
        h = h * (1 - rings) + rings * (0.5 + 0.5 * np.sin(np.arange(SIDE)[:, None] / SIDE * 2 * np.pi * 9 + 0.5 * soft(12, 12)))
    h = np.clip(h, 0, 1)[..., None]
    c = rgb(dark) + (rgb(light) - rgb(dark)) * h
    if spots:
        k = np.clip((soft(2.2, 13) - 1.15) * 2.4, 0, 1)[..., None]
        c = c * (1 - k) + rgb(spots) * k
    return Image.fromarray(np.clip(c, 0, 255).astype("u1"))


# The number of each tile. Leaves first, wood behind them.
TILES = {}


def tile(name):
    return list(PAINT).index(name)


def frond(seed, dark, light, leaflets=17, fine=1.0, rib="b5a765", tilt=0.62):
    """One long leaf with its leaflets, rib in the middle, foot at the bottom."""
    dice, picture = np.random.default_rng(seed), Image.new("RGB", (BIG, BIG), tuple(int(c) for c in rgb(dark) * 0.72))
    draw, dark, light = ImageDraw.Draw(picture), rgb(dark), rgb(light)
    for layer in (0.35, 1.0):
        for n in range(leaflets):
            y = BIG * (1.02 - (n + (0.5 if layer < 1 else 0)) / leaflets)
            for s in (-1, 1):
                colour = (dark + (light - dark) * layer) * dice.uniform(0.88, 1.10) * (0.86 + 0.20 * n / leaflets)
                leaf(draw, np.array([BIG * .5, y]), s * (np.pi / 2 - tilt + dice.normal(0, .05)), BIG * .60, BIG / leaflets * .62 * fine, colour, 0.35, 1.10, 0.80)
    draw.line([(BIG * .5, BIG), (BIG * .5, 0)], fill=tuple(int(c) for c in rgb(rib)), width=16)
    return picture


def blade(seed, dark, light, tip=None):
    """Grass: runs from a dark foot to a light tip."""
    dice, t = np.random.default_rng(seed), np.linspace(1, 0, SIDE)[:, None, None]
    c = rgb(dark) * (1 - t) + rgb(light) * t
    if tip:
        k = np.clip((t - .72) / .28, 0, 1)
        c = c * (1 - k) + rgb(tip) * k
    lines = np.repeat(dice.normal(1, .07, (1, SIDE // 4, 1)), 4, 1)
    return Image.fromarray(np.clip(c * lines, 0, 255).astype("u1"))


def flowers(picture, seed, colours, count=60, size=34):
    """Flowers on a tile of leaves."""
    dice, draw = np.random.default_rng(seed), ImageDraw.Draw(picture)
    for _ in range(count):
        x, y, r, c = dice.uniform(60, BIG - 60), dice.uniform(40, BIG * .78), size * dice.uniform(.7, 1.2), rgb(dice.choice(colours)) * dice.uniform(.85, 1.08)
        a = dice.uniform(0, 6)
        for n in range(5):
            px, py = x + np.cos(a + n * 1.257) * r * .8, y + np.sin(a + n * 1.257) * r * .8
            draw.ellipse([px - r * .62, py - r * .62, px + r * .62, py + r * .62], fill=tuple(int(v) for v in np.clip(c * (0.9 + .05 * n), 0, 255)))
        draw.ellipse([x - r * .3, y - r * .3, x + r * .3, y + r * .3], fill=(228, 190, 70))
    return picture


def needles(seed, dark, light, twigs=15, brown=None):
    """A bough: twigs on both sides, each with a comb of needles."""
    dice, picture = np.random.default_rng(seed), Image.new("RGB", (BIG, BIG), tuple(int(c) for c in rgb(dark) * 0.80))
    draw, dark, light = ImageDraw.Draw(picture), rgb(dark), rgb(light)
    for layer in (.25, .62, 1.0):
        for n in range(twigs):
            for s in (-1, 1):
                foot = np.array([BIG * .5, BIG * (1.02 - (n + dice.random()) / twigs)])
                turn, long_ = s * dice.uniform(.70, 1.05), BIG * dice.uniform(.42, .62)
                way = np.array([np.sin(turn), -np.cos(turn)])
                colour = (dark + (light - dark) * layer) * dice.uniform(.88, 1.10)
                if brown and dice.random() < .12:
                    colour = colour * .4 + rgb(brown) * .6
                for k in range(26):
                    f = k / 26
                    for q in (-1, 1):
                        b = turn + q * .75
                        p = foot + way * long_ * f
                        e = p + np.array([np.sin(b), -np.cos(b)]) * BIG * .075 * (1.1 - .6 * f)
                        draw.line([tuple(p), tuple(e)], fill=tuple(int(c) for c in np.clip(colour * (.9 + .25 * f), 0, 255)), width=9)
    return picture


def petals(colours):
    """Four colours of flowers side by side."""
    t = np.linspace(1.05, .8, SIDE)[:, None, None]
    return Image.fromarray(np.clip(np.repeat(np.array([rgb(c) for c in colours])[None], SIDE // 4, 1) * t, 0, 255).astype("u1"))


PAINT = {
    # Broad leaves
    "jungle": lambda: leaves(3, "34511e", "7d9843", 44, (270, 350), 0.25, odd="b0a94e", share=0.10),
    "jungle-dark": lambda: leaves(4, "2a4a23", "5f863e", 40, (300, 400), 0.30, odd="8aa654", share=0.08),
    "mangrove": lambda: leaves(5, "41562a", "8f9f52", 60, (200, 270), 0.32, odd="b3a550", share=0.10),
    "oak": lambda: leaves(6, "384f22", "7c9444", 62, (190, 260), 0.36, odd="9c8f44", share=0.08),
    "poplar": lambda: leaves(7, "4c6630", "a3b566", 66, (170, 230), 0.42, odd="c7c884", share=0.10),
    "birch-gold": lambda: leaves(8, "8a641c", "dda632", 70, (160, 220), 0.40, odd="b8762a", share=0.16),
    "olive": lambda: leaves(9, "56654a", "a5b08c", 80, (200, 270), 0.15, odd="c3c9ae", share=0.20),
    "acacia": lambda: leaves(10, "55662c", "a1ab58", 90, (130, 190), 0.20, odd="c0b060", share=0.12),
    # Needles
    "spruce": lambda: needles(11, "21402a", "557c4c"),
    "pine": lambda: needles(12, "2c4526", "62823f", brown="7a6636"),
    "larch": lambda: needles(13, "7c4a18", "b97a2b", brown="a04f1e"),
    # Long leaves
    "coconut": lambda: frond(14, "3a5722", "88a049"),
    "date": lambda: frond(15, "4c603a", "98a878", 24, .8, rib="a9a27a", tilt=.80),
    "frond-dry": lambda: frond(16, "6b5230", "a98d5a", 15),
    "banana": lambda: frond(17, "4c7228", "a4c456", 26, 1.9, rib="dfe3a0", tilt=.22),
    "bamboo": lambda: leaves(18, "5a7232", "b3c26a", 60, (280, 380), 0.13, odd="d0c878", share=0.10),
    # Bushes and flowers
    "heath": lambda: flowers(leaves(19, "4a5632", "8a9258", 90, (110, 160), 0.24), 1, ["9a5c86", "8a4f7c", "b07a9c"], 60, 24),
    "gorse": lambda: flowers(leaves(20, "3b4f26", "74883e", 90, (120, 170), 0.20), 2, ["e6bd2e", "f0cc3e"], 85, 26),
    "bush": lambda: leaves(21, "4a5a2c", "97a258", 78, (150, 210), 0.36, odd="b8ab62", share=0.10),
    "saltbush": lambda: leaves(22, "6d7050", "b4b38c", 90, (110, 160), 0.36, odd="a78a5e", share=0.14),
    "tundra-red": lambda: leaves(23, "6a2c1c", "b9552c", 90, (110, 160), 0.44, odd="d08a34", share=0.22),
    "bloom": lambda: flowers(leaves(24, "3a5a26", "86a34a", 60, (190, 250), 0.34), 3, ["d8567a", "e88aa0", "f0b0bc"], 15, 38),
    # Blades
    "grass": lambda: blade(25, "4d6328", "a3b25a", "c5bf7a"),
    "reed": lambda: blade(26, "586a34", "a5ab62", "c9b578"),
    "plume": lambda: leaves(27, "8a7550", "d0bd90", 80, (160, 240), 0.10, odd="e6d8b4", share=0.2),
    "kelp": lambda: blade(28, "2c2a16", "5e5626"),
    # Wood
    "bark": lambda: bark(30, "3a3026", "8a7a64"),
    "bark-red": lambda: bark(31, "4a2f22", "ab6e48", 18, 5),
    "bark-white": lambda: bark(32, "b9b5a8", "e8e5da", 8, 8, spots="35302b"),
    "bark-ring": lambda: bark(33, "5b5040", "a59579", 6, 10, rings=.62),
    "bark-grey": lambda: bark(34, "6f6a60", "c2bbab", 30, 3),
    "petals": lambda: petals(["f2efe2", "f0c63a", "b06fc0", "e4574a"]),
    "crop": lambda: leaves(36, "4a6a28", "a2c050", 50, (220, 300), 0.26),
    "cane": lambda: bark(35, "6f7a35", "b2b05c", 40, 3, rings=.25),
}


def paint():
    sheet = Image.new("RGB", (SIDE * ACROSS, SIDE * DOWN), (60, 70, 40))
    for n, make in enumerate(PAINT.values()):
        one = make()
        if one.width != SIDE:
            one = one.resize((SIDE, SIDE), Image.LANCZOS)
        sheet.paste(one, (n % ACROSS * SIDE, n // ACROSS * SIDE))
    OUT.mkdir(parents=True, exist_ok=True)
    sheet.save(OUT / "leaves.webp", quality=92, method=6)
    note = OUT / "leaves.webp.import"
    if not note.exists():
        note.write_text('[remap]\n\nimporter="2d_array_texture"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality=true\nmipmaps/generate=true\n' + f"slices/horizontal={ACROSS}\nslices/vertical={DOWN}\n")
    return sheet
