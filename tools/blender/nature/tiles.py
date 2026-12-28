"""
Paints the pictures that all plants share: one tile of leaves, needles or bark for each kind, 256 points a side, in one file.
A tile shows a handful of leaves with dark between them, its foot at the bottom. The triangles cut out its outline.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parents[3] / "game/assets/nature"
SIDE, BIG, ACROSS, DOWN = 256, 1024, 8, 4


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


PAINT = {
    "jungle": lambda: leaves(3, "3a5a20", "93b04c", 44, (270, 350), 0.25, odd="a8a548", share=0.10),
    "jungle-dark": lambda: leaves(4, "2f5226", "6f9a46", 40, (300, 400), 0.30, odd="7f9c4a", share=0.08),
    "bark": lambda: bark(20, "3a3026", "8a7a64"),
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
