#!/usr/bin/env python3
"""Draws the signs for the buttons of game controllers and writes them as the font game/fonts/PadSigns.ttf.

  tools/pad_signs.py

It needs fonttools and skia-pathops (pip install fonttools skia-pathops). A sign stands in a line of text like a capital letter, a
little larger, and has one colour: letters and shapes are holes. The letters come from Barlow Condensed (OFL). The signs have the
codes 0xE900 (Xbox), 0xE940 (PlayStation) and 0xE980 (Nintendo) plus the number of the button, see signs(). The rare buttons follow from 20 on. Arrows are at 0xE9C0."""
import math
import pathlib

import pathops
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

GAME = pathlib.Path(__file__).resolve().parent.parent / "game" / "fonts"
LETTERS = TTFont(GAME / "BarlowCondensed-Bold.ttf")
BOTTOM, TOP, SIDE = -100, 780, 40
MIDDLE, HALF = (TOP + BOTTOM) / 2, (TOP - BOTTOM) / 2
CAPITAL = 700  # height of a capital letter in Barlow


# Shapes. Every one is a path, and paths are joined with + and cut with -.
class Shape:
    def __init__(self, path=None): self.path = path or pathops.Path()
    def __add__(self, other): return Shape(pathops.op(self.path, other.path, pathops.PathOp.UNION))
    def __sub__(self, other): return Shape(pathops.op(self.path, other.path, pathops.PathOp.DIFFERENCE))

    def moved(self, a=1, b=0, c=0, d=1, x=0, y=0):
        path = pathops.Path()
        self.path.draw(TransformPen(path.getPen(), (a, b, c, d, x, y)))
        return Shape(path)

    def turned(self, degrees, x, y):
        """Turned to the left around a point."""
        c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
        return self.moved(c, s, -s, c, x - c * x + s * y, y - s * x - c * y)


def polygon(*points):
    shape = Shape()
    pen = shape.path.getPen()
    pen.moveTo(points[0])
    for p in points[1:]: pen.lineTo(p)
    pen.closePath()
    return shape


def plate(left, bottom, right, top, *round_):
    """A plate with round corners: one size for all, or lower left, lower right, upper right, upper left."""
    sizes = round_ * 4 if len(round_) == 1 else round_
    corners = [(left, bottom, 180), (right, bottom, 270), (right, top, 0), (left, top, 90)]
    shape, first = Shape(), True
    pen = shape.path.getPen()
    for (x, y, start), r in zip(corners, sizes):
        cx, cy = x + (r if x == left else -r), y + (r if y == bottom else -r)
        def at(angle, size): return cx + size * math.cos(math.radians(angle)), cy + size * math.sin(math.radians(angle))
        (pen.moveTo if first else pen.lineTo)(at(start, r))
        first = False
        if r:
            for step in range(3): pen.qCurveTo(at(start + step * 30 + 15, r / math.cos(math.radians(15))), at(start + step * 30 + 30, r))
    pen.closePath()
    return shape


def box(x, y, width, height, r=0): return plate(x - width / 2, y - height / 2, x + width / 2, y + height / 2, r)
def disc(x, y, r): return box(x, y, 2 * r, 2 * r, r)
def frame(x, y, width, height, line, r=0): return box(x, y, width, height, r) - box(x, y, width - 2 * line, height - 2 * line, max(0, r - line))
def triangle(x, y, width, height): return polygon((x - width / 2, y - height / 2), (x + width / 2, y - height / 2), (x, y + height / 2))


def text(letters, x, y, height, gap=0, wide=1):
    """Letters with their middle at x, y. A little more room between them (gap) keeps them apart when they are small."""
    glyphs, names, scale = LETTERS.getGlyphSet(), LETTERS.getBestCmap(), height / CAPITAL
    shape, at = Shape(), 0
    for letter in letters:
        one = pathops.Path()
        glyphs[names[ord(letter)]].draw(TransformPen(one.getPen(), (scale * wide, 0, 0, scale, 0, 0)))
        left, _, right, _ = one.bounds
        one.simplify()
        shape += Shape(one).moved(x=at - left)
        at += right - left + gap
    return shape.moved(x=x - (at - gap) / 2, y=y - height / 2)


# Signs. Each one is drawn from x = 0 to its width.
C = HALF  # the middle of a round button


def button(hole): return disc(C, MIDDLE, HALF) - hole
def letter(l): return button(text(l, C, MIDDLE, 600, wide=1.12))


def stick(l, moved):
    """Pressed: an arrow goes down on the stick. Moved: arrows to all four sides."""
    if not moved:
        r = 325
        return disc(r, BOTTOM + r, r) - text(l, r, BOTTOM + r, 440 if len(l) == 1 else 370, wide=1.15 if len(l) == 1 else 1) + triangle(r, TOP - 85, 360, 170).turned(180, r, TOP - 85)
    one = triangle(C, TOP - 52, 300, 104)
    shape = disc(C, MIDDLE, 302) - text(l, C, MIDDLE, 430, wide=1.2)
    for turn in range(4): shape += one.turned(90 * turn, C, MIDDLE)
    return shape


def mirrored(shape, width, right): return shape.moved(a=-1, x=width) if right else shape


def shoulder(name, right):
    width = 860
    return mirrored(plate(0, MIDDLE - 310, width, MIDDLE + 310, 110, 110, 110, 300), width, right) - text(name, width / 2 + (-15 if right else 15), MIDDLE, 430, 45, 1.1)


def trigger(name, right):
    """Higher than a shoulder, and the outer upper corner is one large curve."""
    width = 720
    return mirrored(plate(0, BOTTOM, width, TOP, 90, 90, 90, 520), width, right) - text(name, width / 2 + (-10 if right else 10), MIDDLE - 130, 430, 45, 1.05)


def cross(full=None):
    """The cross with one full arm (0 up, then to the left around), or the whole one."""
    arm, line = 330, 75
    def plus(less): return box(C, MIDDLE, arm - less, 2 * HALF - less, 50 - less / 4) + box(C, MIDDLE, 2 * HALF - less, arm - less, 50 - less / 4)
    if full is None: return plus(0) - disc(C, MIDDLE, 95)
    return plus(0) - plus(2 * line) + plate(C - arm / 2, MIDDLE + 60, C + arm / 2, TOP, 0, 0, 50, 50).turned(90 * full, C, MIDDLE)


def lines(x, width, line, step):
    shape = Shape()
    for n in (-1, 0, 1): shape += box(x, MIDDLE + n * step, width, line)
    return shape


def windows():
    back, front, size, line = (C - 85, MIDDLE + 85), (C + 85, MIDDLE - 85), 350, 80
    return button(frame(*back, size, size, line) - box(*front, size + 110, size + 110) + frame(*front, size, size, line))


def share():
    """A small upright bar with three rays above it."""
    x, shape = 260, plate(80, BOTTOM, 440, 420, 150)
    for turn in (-42, 0, 42): shape += box(x, 655, 105, 250).turned(turn, x, 330)
    return shape


def touch():
    """The touch field: a wide plate with a finger on it."""
    return plate(0, MIDDLE - 300, 900, MIDDLE + 300, 170, 170, 90, 90) - disc(450, MIDDLE, 175) + disc(450, MIDDLE, 95)


def middle(base):
    """The small button in the middle: a microphone (PlayStation), a picture that is sent (Xbox), a picture that is taken (Nintendo)."""
    if base == 0xE940: return button(box(C, MIDDLE + 90, 190, 380, 95) + box(C, MIDDLE - 235, 80, 130) + box(C, MIDDLE - 270, 300, 70))
    if base == 0xE900: return button(triangle(C, MIDDLE + 190, 330, 190) + box(C, MIDDLE + 40, 95, 240) + (box(C, MIDDLE - 150, 480, 250) - box(C, MIDDLE - 90, 300, 220)))
    return box(C, MIDDLE, 2 * HALF, 2 * HALF, 150) - disc(C, MIDDLE, 230)


def paddle(n):
    """The four paddles at the back, as P1 to P4."""
    return plate(0, MIDDLE - 310, 800, MIDDLE + 310, 260, 110, 260, 110) - text(f"P{n + 1}", 400, MIDDLE, 430, 45, 1.1)


def arrow(turn):
    x = 220
    one = triangle(x, MIDDLE + 130, 440, 270) + box(x, MIDDLE - 115, 150, 300)
    return one.turned(turn, x, MIDDLE)


def signs():
    side = 460
    faces = {
        0xE900: [letter(l) for l in "ABXY"],
        0xE940: [button((box(C, MIDDLE, 620, 105) + box(C, MIDDLE, 105, 620)).turned(45, C, MIDDLE)), button(disc(C, MIDDLE, 275) - disc(C, MIDDLE, 170)),
                 button(frame(C, MIDDLE, side, side, 100)), button(triangle(C, MIDDLE + 45, 600, 520) - triangle(C, MIDDLE + 20, 270, 235))],
        0xE980: [letter(l) for l in "BAYX"],
    }
    small = {
        0xE900: (windows(), button(lines(C, 480, 90, 175))),
        0xE940: (share(), plate(0, BOTTOM, 560, TOP, 230) - lines(280, 320, 90, 175)),
        0xE980: (button(box(C, MIDDLE, 540, 130)), button(box(C, MIDDLE, 540, 130) + box(C, MIDDLE, 130, 540))),
    }
    names = {0xE900: ("LB", "RB", "LT", "RT"), 0xE940: ("L1", "R1", "L2", "R2"), 0xE980: ("L", "R", "ZL", "ZR")}
    all_ = {}
    for base in faces:
        lb, rb, lt, rt = names[base]
        all_ |= {base + n: shape for n, shape in enumerate(faces[base])}
        all_ |= {base + 4: small[base][0], base + 6: small[base][1], base + 7: stick("L3" if base == 0xE940 else "L", False), base + 8: stick("R3" if base == 0xE940 else "R", False), base + 9: shoulder(lb, False), base + 10: shoulder(rb, True)}
        all_ |= {base + 11: cross(0), base + 12: cross(2), base + 13: cross(1), base + 14: cross(3), base + 15: trigger(lt, False), base + 16: trigger(rt, True)}
        all_ |= {base + 17: stick("L", True), base + 18: stick("R", True), base + 19: cross()}
        all_ |= {base + 20: touch(), base + 21: middle(base)} | {base + 22 + n: paddle(n) for n in range(4)}
    # Arrows: up, up-right, right, down-right, down, down-left, left, up-left.
    return all_ | {0xE9C0 + n: arrow(-45 * n) for n in range(8)} | {0xE9D0 + n: arrow(-30 * n) for n in range(12)}


def main():
    glyphs, widths = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (500, 0)}
    codes = signs()
    for code, shape in codes.items():
        shape.path.simplify(clockwise=True)
        left, _, right, _ = shape.path.bounds
        pen, name = TTGlyphPen(None), f"uni{code:04X}"
        # Arrows all have the same width, so that a row of them is even.
        width = 520 if code >= 0xE9C0 else right - left + 2 * SIDE
        shape.moved(x=(width - left - right) / 2).path.draw(pen)
        glyphs[name] = pen.glyph()
        widths[name] = (round(width), 0)
    font = FontBuilder(1000, isTTF=True)
    font.setupGlyphOrder(list(glyphs))
    font.setupCharacterMap({code: f"uni{code:04X}" for code in codes})
    font.setupGlyf(glyphs)
    font.setupHorizontalMetrics({name: (width, font.font["glyf"][name].xMin if name != ".notdef" else 0) for name, (width, _) in widths.items()})
    font.setupHorizontalHeader(ascent=1000, descent=-200)
    font.setupNameTable({"familyName": "Pad Signs", "styleName": "Regular", "psName": "PadSigns-Regular", "licenseDescription": "SIL Open Font License 1.1. The letters in the signs come from Barlow.", "licenseInfoURL": "https://openfontlicense.org"})
    font.setupOS2(sTypoAscender=1000, sTypoDescender=-200, sTypoLineGap=0, usWinAscent=1000, usWinDescent=200, sCapHeight=CAPITAL, fsType=0)
    font.setupPost()
    # Always the same date, so that the file only changes when a sign changes.
    font.font.recalcTimestamp = False
    font.font["head"].created = font.font["head"].modified = 3800000000
    to = GAME / "PadSigns.ttf"
    font.save(to)
    print(f"{to.name}: {len(codes)} signs, {to.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
