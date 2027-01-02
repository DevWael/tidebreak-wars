#!/usr/bin/env python3
"""Draws the crests that players choose for themselves (docs/own-name.md).

  tools/crests.py [SHEET.svg]

It needs fonttools and skia-pathops, as tools/pad_signs.py does. A crest has one colour and stands in a line of text like a letter:
game/fonts/Crests.ttf has them from 0xEA00 on. The same shapes go to game/Crest.Shapes.cs for the plates and the pennants.
The place of a crest in the list is what travels and is saved: new ones go to the end, and none is ever taken out."""
import pathlib
import sys

import pathops
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.svgLib.path import parse_path

GAME = pathlib.Path(__file__).resolve().parent.parent / "game"
FIRST = 0xEA00
JOIN, CAP = pathops.LineJoin, pathops.LineCap


def fill(d):
    path = pathops.Path()
    parse_path(d, path.getPen(glyphSet=None))
    path.simplify()
    return path


def line(d, wide=2.0, sharp=False):
    path = pathops.Path()
    parse_path(d, path.getPen(glyphSet=None))
    path.stroke(wide, CAP.BUTT_CAP if sharp else CAP.ROUND_CAP, JOIN.MITER_JOIN if sharp else JOIN.ROUND_JOIN, 4)
    path.convertConicsToQuads(0.02)
    path.simplify()
    return path


def disc(x, y, r): return fill(f"M{x - r} {y}A{r} {r} 0 1 1 {x + r} {y}A{r} {r} 0 1 1 {x - r} {y}Z")
def ring(x, y, r, wide): return cut(disc(x, y, r), disc(x, y, r - wide))
def join(*all_):
    path = all_[0]
    for one in all_[1:]: path = pathops.op(path, one, pathops.PathOp.UNION)
    return path
def cut(path, *holes):
    for hole in holes: path = pathops.op(path, hole, pathops.PathOp.DIFFERENCE)
    return path


def both(path):
    """What is drawn at the left stands at the right too."""
    other = pathops.Path()
    path.draw(TransformPen(other.getPen(glyphSet=None), (-1, 0, 0, 1, 24, 0)))
    return join(path, other)


def turned(path, times):
    import math
    all_ = [path]
    for n in range(1, times):
        c, s = math.cos(n * 2 * math.pi / times), math.sin(n * 2 * math.pi / times)
        one = pathops.Path()
        path.draw(TransformPen(one.getPen(glyphSet=None), (c, s, -s, c, 12 - 12 * c + 12 * s, 12 - 12 * s - 12 * c)))
        all_.append(one)
    return join(*all_)


CRESTS = {
    "anchor": lambda: join(ring(12, 4.4, 2.9, 1.7), fill("M10.8 7H13.2V21H10.8Z"), line("M7.4 9.9H16.6", 2.1), both(join(line("M12 21C7.4 21 4.2 18 3.7 14.2", 2.5), fill("M1.2 16.4L3.2 10.6L7.4 15.2Z")))),
    "falcon": lambda: cut(fill("M2 4.6C6.2 4.4 9 6 10.8 8.8C11.2 6.4 12.8 5 15 5C17.2 5 18.6 6 19.2 7.6L22.4 9.6L19 10.4C18.4 13.6 16.6 15.8 13.8 16.8L15.4 21.6L11.6 19.4L8.4 22L8.6 17.2C5.6 16.2 4.2 14.2 4 12L6.4 12.4C4.4 10.8 3 8.8 2.6 7.2L5.2 8C3.6 6.8 2.6 5.8 2 4.6Z"), disc(16, 7.9, 0.95)),
    "wave": lambda: join(cut(fill("M1.5 18.2C1.5 9.4 6.6 3.6 13.4 3.6C18.6 3.6 22.2 6.8 22.4 11.2C20.8 9.2 18.6 8.6 16.8 9.4C14.6 10.4 14.4 13.2 16 14.8C17.8 16.6 20.4 17 22.5 16.4V18.2Z"), line("M7.6 16C7.4 12 9 9.2 12 7.8", 1.5)), fill("M1.5 19.8H22.5V21.9H1.5Z")),
    "lighthouse": lambda: cut(join(fill("M9 9.6H15L16.8 22H7.2Z"), fill("M7.4 7.6H16.6V9.9H7.4Z"), fill("M8.8 3.9L12 1.3L15.2 3.9V8H8.8Z"), both(fill("M7.2 4.7L1.2 2.4V8L7.2 6.3Z"))), fill("M10.6 4.6H13.4V6.9H10.6Z"), fill("M8.2 14.3L16 12.6V14.9L7.9 16.6Z")),
    "lotus": lambda: join(fill("M12 2.6C15.2 6.2 15.6 11.6 12 16.6C8.4 11.6 8.8 6.2 12 2.6Z"), both(cut(join(fill("M5.6 5.6C9 7.6 11.2 11.8 11.4 17.4C7.2 15.6 4.8 11 5.6 5.6Z"), fill("M1.4 10.6C5.6 11 9 13.4 11.2 18C6.6 18.6 2.8 15.8 1.4 10.6Z")), line("M5.2 5C4.6 11 7 15.8 11.4 18", 0.9))), line("M4.6 20.9H19.4", 2)),
    "crab": lambda: cut(join(fill("M12 9.4C17 9.4 19.4 12 19.4 14.8C19.4 18 16.2 20 12 20C7.8 20 4.6 18 4.6 14.8C4.6 12 7 9.4 12 9.4Z"), both(join(line("M6 12.4L3.4 9.4", 1.9), fill("M4.6 10.4C1.6 10 .6 6.6 2.4 3.6L4.2 6.6L6.8 3.4C8 6.6 7.2 9.8 4.6 10.4Z"), line("M5.6 17L2 18.4", 1.7), line("M6.8 19L4.4 21.6", 1.7), line("M9.6 10L9 6.8", 1.4), disc(8.9, 6.4, 1.3)))), both(disc(9.4, 13.6, 1.05))),
    "fish": lambda: cut(fill("M1.6 12C4.6 7.4 8.8 5.4 12.6 5.8L15 3.4L15.8 7C17 7.8 18 8.8 18.8 10L22.6 6.8C21.6 10.2 21.6 13.8 22.6 17.2L18.8 14C18 15.2 17 16.2 15.8 17L14.4 20.2L12 18.2C8.4 18.4 4.6 16.6 1.6 12Z"), disc(6.6, 10.9, 1.15), line("M10.4 8.6C11.8 10.8 11.8 13.2 10.4 15.4", 1.3)),
    "octopus": lambda: cut(join(fill("M12 1.8C16.4 1.8 18.8 4.8 18.8 8.4C18.8 11 17.6 12.6 16.8 14.4H7.2C6.4 12.6 5.2 11 5.2 8.4C5.2 4.8 7.6 1.8 12 1.8Z"), both(join(line("M8 13.4C7.4 16.6 4.6 17.6 2.6 15.4", 2.3), line("M9.6 14C9.4 18.4 7.2 21 4 20.2", 2.3), line("M11 14.2C11 18 10.8 20 9 21.6", 2.2)))), both(fill("M7.4 9.4C8.8 8.6 10.2 9 10.9 10.6C9.6 11.6 7.8 11.2 7.4 9.4Z"))),
    "turtle": lambda: join(cut(fill("M12 5.4C16.4 5.4 18.6 8.8 18.6 12.8C18.6 16.8 15.8 20 12 20C8.2 20 5.4 16.8 5.4 12.8C5.4 8.8 7.6 5.4 12 5.4Z"), line("M12 9.2L15.2 11.2V14.8L12 16.8L8.8 14.8V11.2Z", 1.1), line("M12 9.2V5.4", 1.1), line("M12 16.8V20.4", 1.1), both(join(line("M8.8 11.2L5.6 9.6", 1.1), line("M8.8 14.8L5.8 16.8", 1.1)))), fill("M12 .9C13.8 .9 14.8 2.1 14.8 3.4C14.8 4.1 14.5 4.7 14 5.2H10C9.5 4.7 9.2 4.1 9.2 3.4C9.2 2.1 10.2 .9 12 .9Z"), both(join(fill("M6.4 7.2C4.2 5 2 5 1 6.6C1.2 9 2.8 10.6 5 10.6Z"), fill("M5.6 17C3.8 17.8 3.2 19.6 3.8 21.4C5.8 21.4 7.2 20.6 7.8 19.2Z")))),
    "whale": lambda: join(both(fill("M12 9.8C10.6 5.6 6.4 2.6 1.4 3.2C1.8 8 5.2 11.2 10 11.6C10.4 14.6 10 17.4 8.2 20H12Z")), line("M1.8 21.2H22.2", 2)),
    "shark": lambda: join(fill("M4 16.4C6.6 8.6 11.8 3.4 20 2.4C16.6 7 16.2 11.6 18.6 16.4Z"), line("M1.8 20C3.4 18.4 5.2 18.4 6.9 20C8.6 21.6 10.4 21.6 12 20C13.6 18.4 15.4 18.4 17.1 20C18.8 21.6 20.6 21.6 22.2 20", 2)),
    "compass": lambda: cut(join(ring(12, 12, 10.6, 1.9), fill("M12 3.4L14.5 9.5L20.6 12L14.5 14.5L12 20.6L9.5 14.5L3.4 12L9.5 9.5Z")), disc(12, 12, 1.5)),
    "helm": lambda: cut(join(ring(12, 12, 7.8, 2.1), turned(line("M12 12V1.9", 2), 8), disc(12, 12, 3.1)), disc(12, 12, 1.2)),
    "sail": lambda: join(fill("M12.9 1.8C17.6 5.2 20 10 20.2 15.2H12.9Z"), fill("M11.2 4.4V15.2H3.8C5 10.8 7.6 7 11.2 4.4Z"), fill("M2 16.9H22C21 20 18.8 22 15.8 22H8.2C5.2 22 3 20 2 16.9Z")),
    "trident": lambda: join(fill("M10.9 5H13.1V22.4H10.9Z"), fill("M12 .9L15 5.8H9Z"), both(join(line("M12 14C7.6 14 5.2 11.6 5.2 6.4", 2.1), fill("M5.2 2.2L8 7.2H2.4Z"))), line("M8.8 18H15.2", 1.9)),
    "bolt": lambda: fill("M14.6 1.2L4 13.6H10.4L8.2 22.8L20 9.4H13.2Z"),
    "flame": lambda: cut(fill("M12.6 1.2C13.2 5.4 19.6 8.2 19.6 14.6C19.6 19.4 16.4 22.6 12 22.6C7.6 22.6 4.4 19.4 4.4 15C4.4 11.8 6 9.8 7.6 8C7.8 9.8 8.4 10.8 9.6 11.4C9.2 7.4 10.2 3.8 12.6 1.2Z"), fill("M12.4 12.4C12.8 14.6 15.4 15.6 15.4 18C15.4 19.8 14 21 12 21C10 21 8.6 19.8 8.6 18C8.6 15.8 11.4 15 12.4 12.4Z")),
    "mountain": lambda: cut(fill("M.8 20.6L9.2 3.6L14 13L16.4 9.2L23.2 20.6Z"), fill("M9.2 7L11.8 12.2L10 11.4L8.8 13.2L7.4 11.6L6.6 12.2Z")),
    "palm": lambda: join(line("M12.4 8.4C13.4 12.6 12.8 17 11 21", 2.3), fill("M4.8 22.4C7.4 19.8 15.6 19.8 18.2 22.4Z"), fill("M12 8.6C8.8 6.6 5 7.4 2.4 11.8C1.4 6.8 6.4 3.6 12 8.6Z"), fill("M12 8.6C15.2 6.6 19 7.4 21.6 11.8C22.6 6.8 17.6 3.6 12 8.6Z"), fill("M12 8.6C9.4 9 7.4 11.6 7.4 16C4.4 12.4 6.2 7.8 12 8.6Z"), fill("M12 8.6C14.8 9 17 11.4 17.4 15.6C20.2 12 17.8 7.8 12 8.6Z"), fill("M12 8.6C9.4 6 9.2 3.2 11.2 1.2C14.4 2.6 14.6 5.8 12 8.6Z")),
    "bull": lambda: cut(join(both(join(fill("M12 7.2H8.4C4.6 7.2 3 5.2 3.6 1.8C.4 4.6 .6 10.4 6.4 11.2L8 16.6L9.4 21.4L12 22.4Z"), fill("M6.6 11.2L2.4 12L5 14.4L7.4 14Z")))), both(fill("M7.8 11.4L10.6 13.2L8.6 13.9Z")), both(disc(10.7, 19, 0.75))),
    "owl": lambda: cut(join(both(fill("M12 4.8C9.2 4.8 7 3.8 4.6 1.6C3.8 6 3.4 9.6 3.8 13.4C4.4 18.8 7.6 21.6 12 22.4Z"))), both(cut(disc(8.5, 9.7, 2.7), disc(8.8, 9.7, 1.15))), fill("M10.9 12.2H13.1L12 14.8Z"), line("M9 17.2L12 18.8L15 17.2", 1.2)),
    "cat": lambda: cut(both(fill("M12 6.2C10.6 6.2 9.4 6.4 8.4 6.8L3.4 1.8C2.6 5.6 2.4 9.4 2.8 13C3.4 18.2 7.4 21.6 12 21.6Z")), both(fill("M6 11.6C7.8 10.6 9.6 11.2 10.3 13.2C8.4 14.2 6.6 13.6 6 11.6Z")), fill("M10.7 16H13.3L12 17.6Z"), line("M9.6 19.2C10.6 19.4 11.6 18.8 12 17.6C12.4 18.8 13.4 19.4 14.4 19.2", 0.9)),
    "paw": lambda: join(fill("M12 11C15.4 11 18.8 15.2 18.8 18.4C18.8 20.8 17 22 15 21.6C13 21.2 11 21.2 9 21.6C7 22 5.2 20.8 5.2 18.4C5.2 15.2 8.6 11 12 11Z"), both(join(fill("M8.6 1.8C10.4 1.8 11.2 4 11.2 5.8C11.2 7.8 10.2 9.2 8.8 9.2C7.2 9.2 6.2 7.4 6.2 5.4C6.2 3.4 7.2 1.8 8.6 1.8Z"), fill("M3.2 7.6C4.8 7.2 6.2 9 6.4 11C6.6 12.8 5.8 14.2 4.4 14.4C2.8 14.6 1.6 13 1.4 11.2C1.2 9.4 1.8 8 3.2 7.6Z")))),
    "feather": lambda: cut(join(fill("M21.8 2.2C13.4 1.8 6.6 5.8 5 13C4.6 15 4.8 16.8 5.4 18.6C7.2 19.2 9 19.4 11 19C12.8 18.6 14.4 17.8 15.8 16.6L12.6 16.2L18 14C19 12.4 19.8 10.6 20.2 8.8L16.6 9.2L21 6.2C21.4 4.8 21.7 3.5 21.8 2.2Z"), line("M7.4 16.6L2.6 21.4", 2)), line("M8 16L16.6 7.4", 1.2)),
    "shell": lambda: cut(join(fill("M12 2.6C17.8 2.6 22.4 6.8 22.4 12.2L14.6 20H9.4L1.6 12.2C1.6 6.8 6.2 2.6 12 2.6Z"), fill("M7.4 18.6H16.6L17.8 22H6.2Z")), fill("M11.4 4.6H12.6L12.4 18H11.6Z"), both(join(fill("M7.1 5.9L8.2 5.4L11.1 18H10.4Z"), fill("M3.6 9.8L4.3 8.8L9.9 18L9.3 18.2Z")))),
    "rook": lambda: cut(join(fill("M4.6 2.2H8.4V4.8H10.1V2.2H13.9V4.8H15.6V2.2H19.4V8L16.8 10.2V16.4L18.4 18.4H5.6L7.2 16.4V10.2L4.6 8Z"), fill("M4 19.4H20V22.2H4Z")), fill("M10.6 16.4V13.4C10.6 11.4 13.4 11.4 13.4 13.4V16.4Z")),
    "gem": lambda: cut(fill("M6.2 3.2H17.8L23 9.6L12 22L1 9.6Z"), line("M1 9.6H23", 1.1, True), line("M12 22L7.8 9.6L12 3.2L16.2 9.6Z", 1.1, True)),
    "cactus": lambda: join(fill("M9.4 5C9.4 .9 14.6 .9 14.6 5V20H9.4Z"), line("M10 15.4H7.2C5.4 15.4 4.6 14.4 4.6 12.8V9", 3), line("M14 12.6H16.8C18.6 12.6 19.4 11.6 19.4 10V6.6", 3), fill("M5 19.6H19V22.2H5Z")),
    "pyramid": lambda: join(cut(fill("M13.6 2.8L23.4 20.4H.6Z"), fill("M13.2 4.4L15 20.4H16.2L14.4 5.4Z")), fill("M.6 21.2H23.4V22.6H.6Z"), disc(4.8, 6, 2.6)),
    "swords": lambda: both(join(fill("M21.6 1.6L21 6.2L9.2 17.4L6.6 14.8L17.4 2.4Z"), line("M4.4 13.6L10.4 19.6", 2), line("M6.8 17.2L3.4 20.6", 2.3), disc(3, 21, 1.5))),
}


def main():
    shapes = {name: make() for name, make in CRESTS.items()}
    glyphs, widths = {".notdef": TTGlyphPen(None).glyph()}, {".notdef": (500, 0)}
    scale, side = 36.0, 30
    for n, path in enumerate(shapes.values()):
        name, pen = f"uni{FIRST + n:04X}", TTGlyphPen(None)
        # A little larger than a capital letter, as the signs of a controller are.
        path.draw(TransformPen(Cu2QuPen(pen, 1.0, reverse_direction=True), (scale, 0, 0, -scale, side, 340 + 12 * scale)))
        glyphs[name] = pen.glyph()
        widths[name] = (round(24 * scale + 2 * side) + 150, 0)  # and the gap to the name
    font = FontBuilder(1000, isTTF=True)
    font.setupGlyphOrder(list(glyphs))
    font.setupCharacterMap({FIRST + n: f"uni{FIRST + n:04X}" for n in range(len(shapes))})
    font.setupGlyf(glyphs)
    font.setupHorizontalMetrics({name: (width, font.font["glyf"][name].xMin if name != ".notdef" else 0) for name, (width, _) in widths.items()})
    font.setupHorizontalHeader(ascent=1000, descent=-200)
    font.setupNameTable({"familyName": "Tidebreak Crests", "styleName": "Regular", "psName": "TidebreakCrests-Regular"})
    font.setupOS2(sTypoAscender=1000, sTypoDescender=-200, sTypoLineGap=0, usWinAscent=1000, usWinDescent=200, sCapHeight=700, fsType=0)
    font.setupPost()
    font.font.recalcTimestamp = False
    font.font["head"].created = font.font["head"].modified = 3800000000
    font.save(GAME / "fonts" / "Crests.ttf")

    outlines = {}
    for name, path in shapes.items():
        pen = SVGPathPen(None, ntos=lambda v: f"{v:.2f}".rstrip("0").rstrip("."))
        path.draw(pen)
        outlines[name] = pen.getCommands()
    lines = "\n".join(f'        ("{name}", "{d}"), // no text' for name, d in outlines.items())
    (GAME / "Crest.Shapes.cs").write_text(f"""namespace TidebreakWars.Game;

// Made by tools/crests.py: change them there.
public static partial class Crest
{{
    /// <summary>The name of each crest for our tests, and its outline in a field of 24 x 24.</summary>
    private static readonly (string Name, string Outline)[] Shapes =
    [
{lines}
    ];
}}
""")
    print(f"{len(shapes)} crests, {(GAME / 'fonts' / 'Crests.ttf').stat().st_size // 1024} KB")
    if len(sys.argv) > 1:
        cells = "".join(f'<g transform="translate({n % 10 * 90 + 10} {n // 10 * 130 + 10})"><rect width="80" height="80" rx="10" fill="#1c56b4"/><g transform="translate(10 10) scale(2.5)"><path fill="#fff" fill-rule="evenodd" d="{d}"/></g><rect y="86" width="28" height="28" rx="4" fill="#b02a1a"/><g transform="translate(2 88)"><path fill="#fff" fill-rule="evenodd" d="{d}"/></g></g>' for n, d in enumerate(outlines.values()))
        pathlib.Path(sys.argv[1]).write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="920" height="400"><rect width="920" height="400" fill="#0c1a23"/>{cells}</svg>')


if __name__ == "__main__":
    main()
