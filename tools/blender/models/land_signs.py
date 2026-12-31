"""Signs of shops, in the language of each coast: a painted board on two posts. The words are painted into the picture, for they belong to the place and
not to the player, and no translation touches them. See docs/rich-land.md."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont

import land as l
from land import Land
from make_models import noise, smooth
from models import land_afar  # noqa: F401  its paints

FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
GREEN, BLUE, RED, SAND, BLACK = (0.17, 0.30, 0.22), (0.18, 0.30, 0.42), (0.40, 0.20, 0.16), (0.72, 0.64, 0.46), (0.16, 0.15, 0.14)
CREAM, DARK = (0.86, 0.82, 0.70), (0.18, 0.14, 0.11)
# Bakery, coffee and pancakes, fish rolls, where fish is landed, fresh fish, fish and wool, smoked fish, beef soup, coffee shop, coffee stall, tea and dates, coffee house of the Nile, coffee house of the sea.
SIGNS = [("bakery", "BOULANGERIE", BLUE, CREAM), ("creperie", "CRÊPERIE", RED, CREAM), ("rolls", "FISCHBRÖTCHEN", CREAM, BLUE), ("landing", "FISKEMOTTAK", RED, CREAM), ("ryba", "СВЕЖАЯ РЫБА", BLUE, CREAM), ("wool", "FISKUR OG ULL", BLACK, CREAM),
         ("smoked", "SAVUKALA", GREEN, CREAM), ("soup", "PHỞ BÒ", RED, SAND), ("kedai", "KEDAI KOPI", GREEN, CREAM), ("warung", "WARUNG KOPI", BLUE, SAND), ("dates", "شاي وتمر", SAND, DARK), ("nile-cafe", "قهوة النيل", GREEN, CREAM), ("sea-cafe", "قهوة البحر", BLUE, CREAM)]


def words(text, ground, ink):
    """A board with a frame and one line of writing that fills it."""
    wide, high = 640, 200
    big = ImageFont.truetype(FONT, 150)
    box = big.getbbox(text)
    font = ImageFont.truetype(FONT, int(150 * min((wide - 90) / (box[2] - box[0]), (high - 70) / (box[3] - box[1]))))
    box = font.getbbox(text)
    picture = Image.new("L", (wide, high), 0)
    ImageDraw.Draw(picture).text(((wide - box[2] - box[0]) / 2, (high - box[3] - box[1]) / 2), text, 255, font)
    mask = np.asarray(picture, float) / 255

    def paint(s):
        a, b = np.clip(s.a / max(s.wide, 0.1) + 0.5, 0, 0.999), np.clip(s.b / max(s.high, 0.1), 0, 0.999)
        ink_ = mask[((1 - b) * high).astype(int).clip(0, high - 1), (a * wide).astype(int)]
        ink_ = np.maximum(ink_, smooth(0.075, 0.06, np.abs(s.edge - 0.07) + 0.045))
        old = (0.86 + 0.28 * noise(s.P, 0.5, 91))[..., None]
        return (np.array(ground) * (1 - ink_[..., None]) + np.array(ink) * ink_[..., None]) * old, 0.8, 0, 0, 0
    return paint


l.teach(**{f"words_{name}": words(text, ground, ink) for name, text, ground, ink in SIGNS})


def signs():
    m = Land(1024, 713)
    m.cell, m.row = 6.0, 4
    for name, *_ in SIGNS:
        m.next(name)
        for x in (-1.45, 1.45):
            m.tube([x, -0.3, 0], [x, 2.75, 0], 0.07, "timber", 5)
        for z in (-0.05, 0.05):
            m.face([[-1.6, 1.6, z], [1.6, 1.6, z], [1.6, 2.6, z], [-1.6, 2.6, z]][:: 1 if z > 0 else -1], f"words_{name}")
        m.box([0, 2.64, 0], [3.4, 0.1, 0.24], "timber")
    return m


MODELS = {"land-signs": (signs, "scenery")}
