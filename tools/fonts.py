#!/usr/bin/env python3
"""Makes the fonts of the other languages small: only the letters that a language needs, at the three weights of the game.

  tools/fonts.py ar FOLDER      FOLDER holds the source files that are named below

It needs fonttools (pip install fonttools). The results go to game/fonts/ and are used beside Barlow, which has the Latin
letters and the digits. The lines of Arabic fonts are very high, because they leave room for marks above marks. The game does
not use those, so the height is set to what the letters need."""
import pathlib
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

GAME = pathlib.Path(__file__).resolve().parent.parent / "game" / "fonts"

# For each language: the source file, the letters, weights (reading, strong, title), how large beside Barlow, room above and below the line.
ARABIC = [*range(0x0600, 0x0605), 0x060C, 0x061B, 0x061C, 0x061F, *range(0x0621, 0x063B), *range(0x0640, 0x0656), 0x066A, 0x066B, 0x066C, 0x0670, 0x0671, 0x20, 0xA0, 0x200C, 0x200D, 0x200E, 0x200F]
PERSIAN = [0x067E, 0x0686, 0x0698, 0x06A9, 0x06AF, 0x06CC, 0x06C0]


def used(language):
    """Every letter in the texts and voices of a language, for writings with thousands of them. Run it again when texts change."""
    folder = GAME.parent / "languages"
    return sorted({ord(c) for f in (folder / f"{language}.json", folder / "voices" / f"{language}.json") if f.exists() for c in f.read_text(encoding="utf8")} | {ord(c) for c in "简体中文，。！？：；、（）《》“”"})


FONTS = {
    "ar": ("Cairo[slnt,wght].ttf", "Cairo", ARABIC + PERSIAN, {"Medium": 560, "SemiBold": 700, "Bold": 850}, 1.0, (1.02, 0.34)),
    "zh": ("NotoSansSC[wght].ttf", "NotoSansSC", lambda: used("zh"), {"Medium": 500, "SemiBold": 650, "Bold": 800}, 1.0, (1.0, 0.26)),
}


def make(language, folder):
    source, name, letters, weights, scale, (above, below) = FONTS[language]
    for weight, number in weights.items():
        font = TTFont(folder / source)
        axes = {a.axisTag: a.defaultValue for a in font["fvar"].axes}
        axes["wght"] = number
        instancer.instantiateVariableFont(font, axes, inplace=True)
        options = subset.Options(layout_features=["*"], name_IDs=[0, 1, 2, 4, 6, 13, 14], hinting=False, notdef_outline=True, glyph_names=False, drop_tables=["DSIG", "STAT", "MVAR", "HVAR", "avar", "meta"])
        cut = subset.Subsetter(options)
        cut.populate(unicodes=letters() if callable(letters) else letters)
        cut.subset(font)
        em = font["head"].unitsPerEm = round(font["head"].unitsPerEm / scale)
        up, down = round(above * em), round(below * em)
        hhea, os2 = font["hhea"], font["OS/2"]
        (hhea.ascent, hhea.descent, hhea.lineGap) = (os2.sTypoAscender, os2.sTypoDescender, os2.sTypoLineGap) = (up, -down, 0)
        os2.usWinAscent, os2.usWinDescent = up, down
        to = GAME / f"{name}-{weight}.ttf"
        font.save(to)
        print(f"{to.name}: {to.stat().st_size // 1024} KB")


if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in FONTS:
        sys.exit(__doc__)
    make(sys.argv[1], pathlib.Path(sys.argv[2]))
