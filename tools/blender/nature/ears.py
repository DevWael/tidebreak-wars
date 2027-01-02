#!/usr/bin/env python3
"""Paints a handful of ripe corn, stems with nodding ears and beards, and beside it one of green blades, for game/assets/nature/ears.webp:  python3 tools/blender/nature/ears.py
Bright and dark only: undergrowth.gdshader gives the colour, so wheat and ripe rice share the ears, and young rice, rape and cane the blades. It needs Pillow."""
import math, pathlib, random
from PIL import Image, ImageDraw

OUT = pathlib.Path(__file__).resolve().parents[3] / 'game/assets/nature/ears.webp'
WIDE, HIGH, FINE = 512, 512, 4 # a card is as wide as it is high, and both its sides meet
dice = random.Random(5)
tone = holes = paint = cut = None


def begin():
    global tone, holes, paint, cut
    tone, holes = Image.new('L', (WIDE * FINE, HIGH * FINE), 150), Image.new('L', (WIDE * FINE, HIGH * FINE), 0)
    paint, cut = ImageDraw.Draw(tone), ImageDraw.Draw(holes)


def done():
    """What is beside a stem is nearly as bright as it, so that no edge is dark from far away."""
    small = tone.resize((WIDE, HIGH), Image.LANCZOS)
    return Image.merge('RGBA', (small, small, small, holes.resize((WIDE, HIGH), Image.LANCZOS)))


def line(points, wide, bright):
    for shift in (-WIDE, 0, WIDE):
        there = [((x + shift) * FINE, (HIGH - y) * FINE) for x, y in points]
        paint.line(there, fill=int(bright), width=max(1, round(wide * FINE)), joint='curve')
        cut.line(there, fill=255, width=max(1, round(wide * FINE)), joint='curve')


def grain(x, y, way, long_, wide, bright):
    points = []
    for k in range(13):
        a = k / 12 * math.tau
        along, across = math.cos(a) * long_ / 2, math.sin(a) * wide / 2 * (1 - 0.35 * math.cos(a))
        points.append((x + math.cos(way) * along - math.sin(way) * across, y + math.sin(way) * along + math.cos(way) * across))
    for shift in (-WIDE, 0, WIDE):
        there = [((px + shift) * FINE, (HIGH - py) * FINE) for px, py in points]
        paint.polygon(there, fill=int(bright), outline=int(bright * 0.66))
        cut.polygon(there, fill=255)


begin()
stems = 21
for n in sorted(range(stems), key=lambda _: dice.random()):
    foot, high, light = (n + dice.random()) * WIDE / stems, HIGH * dice.uniform(0.54, 0.76), dice.uniform(0.84, 1.0)
    lean, nods = dice.uniform(4, 26), dice.uniform(0.5, 1.5)
    stem = [(foot + lean * (k / 12) ** 2, high * k / 12) for k in range(13)]
    line(stem, 4.2, 150 * light)
    if n % 2 == 0: # a dry leaf that hangs from the stem
        at, side, reach = dice.uniform(0.3, 0.62), dice.choice((-1, 1)), dice.uniform(34, 62)
        x, y = foot + lean * at ** 2, high * at
        leaf = [(x + side * reach * k / 8, y + 50 * math.sin(k / 8 * 2.5) - 22 * (k / 8) ** 2) for k in range(9)]
        for k in range(8): line(leaf[k:k + 2], 6.5 * (1 - k / 9), 128 * light)
    # The ear goes on from the stem and bends over: two rows of grains, and from each a hair.
    x, y = stem[-1]
    way, step = math.pi / 2 - 0.16, 8.2
    for k in range(12):
        x, y, way = x + math.cos(way) * step, y + math.sin(way) * step, way - nods * 0.115
        full = math.sin((k + 1.6) / 13.2 * math.pi) ** 0.5
        for side in (-1, 1):
            out = way + side * 0.36
            px, py = x - math.sin(way) * side * 4.3 * full, y + math.cos(way) * side * 4.3 * full
            if k > 2: line([(px, py), (px + math.cos(way + side * 0.17) * 50, py + math.sin(way + side * 0.17) * 50 - 3)], 1.25, 225 * light)
            grain(px, py, out, 15.5, 8.6 * full, (232 if side > 0 else 196) * light)
both = Image.new('RGBA', (WIDE * 2, HIGH))
both.paste(done(), (0, 0))

# Blades that rise from one foot and bend over, with a pale rib; the last ones are in front and bright.
begin()
blades = 54
for n in range(blades):
    foot, high, light = dice.random() * WIDE, HIGH * dice.uniform(0.55, 0.93), 0.62 + 0.38 * n / blades
    lean, wide = dice.gauss(18, 46), dice.uniform(8, 14)
    bend = dice.uniform(1.6, 3.2)
    spine = [(foot + lean * (k / 14) ** bend, high * (k / 14 - 0.16 * (k / 14) ** 5 * abs(lean) / 46)) for k in range(15)]
    for side, bright in ((1, 236), (-1, 196)):
        edge = [(x + side * wide / 2 * min(1, 0.55 + k / 9) * (1 - (k / 14) ** 2.4), y) for k, (x, y) in enumerate(spine)]
        for shift in (-WIDE, 0, WIDE):
            there = [((x + shift) * FINE, (HIGH - y) * FINE) for x, y in spine + edge[::-1]]
            paint.polygon(there, fill=int(bright * light))
            cut.polygon(there, fill=255)
both.paste(done(), (WIDE, 0))
both.save(OUT, lossless=True, exact=True)
