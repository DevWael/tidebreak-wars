"""Houses that belong to one coast and to no other: four for each, in a file of their own for each coast (land-home-NAME), so that a match loads only those of its
land. The grounds are those of the maps (see land_afar.py); coasts whose maps know only huts have four small ones. What one sees from the height of play is the
roof, so no two roofs of a coast are alike. Signs are written in the language of the coast, and no house carries a sign of a faith. See docs/villages.md."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import land as l
from land import BACK, FRONT, LEFT, RIGHT, Land
from make_models import lattice, noise, smooth
from models.land_afar import _earth, awning, block, dome, lifted, slits, stilts

FONTS = Path(__file__).resolve().parents[3] / "game/fonts"
SIDES = (FRONT, BACK, LEFT, RIGHT)


# ---- Paints ----

def timbered(wall, beam=(0.27, 0.20, 0.145), step=1.15):
    """Beams with plaster between them, posts and rails and here and there a slanting one."""
    def paint(s):
        x, y = s.a / step + 50.5, s.b / 1.45
        n = np.floor(x)
        luck = lattice(np.stack([n, np.floor(y), n * 0 + 4], -1), 6)
        fx, fy = x % 1, y % 1
        line = lambda d, w: smooth(w + 0.02, w - 0.01, np.abs(d))
        k = np.maximum(line((fx - 0.5) * step, 0.095), line((fy - 0.5) * 1.45, 0.10))
        k = np.maximum(k, np.where(luck > 0.62, line((fx - fy) * 0.75, 0.085), 0)), 
        k = np.maximum(k[0], smooth(0.20, 0.16, s.edge))
        plaster = np.array(wall) * (0.90 + 0.2 * noise(s.P, 1.2, 3))[..., None] * l._run(s, 0.2)[..., None]
        wood = np.array(beam) * (0.8 + 0.4 * noise(s.P, 0.3, 5))[..., None]
        return l._foot(s, plaster * (1 - k[..., None]) + wood * k[..., None], much=0.4), 0.92, 0, 0, 0.03 * k
    return paint


def bands(wall, one, two):
    """A painted front of the Nile: a dark foot, and a row of triangles and squares above the door."""
    def paint(s):
        colour = np.array(wall) * (0.88 + 0.22 * noise(s.P, 1.1, 71))[..., None]
        y = s.P[..., 1]
        foot = smooth(1.02, 0.96, y)[..., None]
        colour = colour * (1 - foot) + np.array(one) * (0.9 + 0.2 * noise(s.P, 0.4, 6))[..., None] * foot
        zig = np.abs((s.a / 0.7) % 1 - 0.5) * 2
        row = (smooth(0.03, 0.0, np.abs(y - 2.75) - 0.22) * smooth(0.06, 0.0, zig - (y - 2.53) / 0.44))[..., None]
        colour = colour * (1 - row) + np.array(two) * row
        for h in (2.47, 3.03):
            k = smooth(0.045, 0.03, np.abs(y - h))[..., None]
            colour = colour * (1 - k) + np.array(one) * k
        return colour, 0.95, 0, 0, 0.02 * noise(s.P, 0.4, 74)
    return paint


def words(text, ground, ink, font="SofiaSans-Bold.ttf", plain=False):
    """One line of writing that fills its board. The engine of the picture joins Arabic letters and sets them from the right."""
    wide, high = 720, 180
    big = ImageFont.truetype(str(FONTS / font), 150, layout_engine=ImageFont.Layout.RAQM)
    box = big.getbbox(text)
    size = int(150 * min((wide - 70) / (box[2] - box[0]), (high - 50) / (box[3] - box[1])))
    letters = ImageFont.truetype(str(FONTS / font), size, layout_engine=ImageFont.Layout.RAQM)
    box = letters.getbbox(text)
    picture = Image.new("L", (wide, high), 0)
    ImageDraw.Draw(picture).text(((wide - box[2] - box[0]) / 2, (high - box[3] - box[1]) / 2), text, 255, letters)
    mask = np.asarray(picture, float) / 255

    def paint(s):
        a, b = np.clip(s.a / max(s.wide, 0.1) + 0.5, 0, 0.999), np.clip(s.b / max(s.high, 0.1), 0, 0.999)
        k = mask[((1 - b) * high).astype(int).clip(0, high - 1), (a * wide).astype(int)]
        if not plain:
            k = np.maximum(k, smooth(0.035, 0.025, np.abs(s.edge - 0.05)))
        old = (0.88 + 0.22 * noise(s.P, 0.5, 91))[..., None]
        return (np.array(ground) * (1 - k[..., None]) + np.array(ink) * k[..., None]) * old, 0.85, 0, 0, 0
    return paint


GREEN, BLUE, RED, SAND, CREAM, DARK, WHITE = (0.17, 0.30, 0.22), (0.20, 0.31, 0.40), (0.40, 0.21, 0.17), (0.74, 0.66, 0.50), (0.86, 0.82, 0.70), (0.18, 0.14, 0.11), (0.84, 0.82, 0.76)
ARABIC = "Cairo-Bold.ttf"
# Cider, groceries, smoked fish, coffee, coffee, bakery, shop, coffee, groceries, shop; bread, grocer; fish market; dates and coffee.
SIGNS = {"cidre": ("CIDRERIE", GREEN, CREAM), "epicerie": ("ÉPICERIE", BLUE, CREAM), "raucher": ("RÄUCHERFISCH", CREAM, BLUE), "kafe": ("KAFÉ", GREEN, CREAM), "kaffi": ("KAFFIHÚS", CREAM, DARK), "leipomo": ("LEIPOMO", RED, CREAM),
         "magazin": ("МАГАЗИН", BLUE, CREAM), "caphe": ("CÀ PHÊ", RED, CREAM), "runcit": ("KEDAI RUNCIT", GREEN, CREAM), "toko": ("TOKO KELAPA", BLUE, CREAM),
         "khubz": ("مخبز", SAND, DARK, ARABIC), "baqala": ("بقالة", GREEN, CREAM, ARABIC), "samak": ("سوق السمك", BLUE, CREAM, ARABIC), "tamr": ("تمور وقهوة", SAND, DARK, ARABIC)}

l.teach(frame_cream=timbered((0.84, 0.78, 0.64)), frame_rose=timbered((0.76, 0.62, 0.50)), frame_white=timbered((0.82, 0.80, 0.74), (0.16, 0.15, 0.14)),
        nile_front=bands((0.80, 0.70, 0.54), (0.38, 0.54, 0.58), (0.68, 0.36, 0.24)), nile_white=bands((0.85, 0.83, 0.76), (0.66, 0.46, 0.28), (0.34, 0.50, 0.56)),
        logs_brown=l.boards((0.42, 0.32, 0.22), 0.30, False, 0.25), logs_grey=l.boards((0.50, 0.46, 0.39), 0.30, False, 0.5), barn_red=l.boards((0.60, 0.31, 0.23), 0.2, False, 0.2), clap_green=l.boards((0.36, 0.45, 0.36), 0.2, False, 0.25), clap_blue=l.boards((0.42, 0.52, 0.56), 0.2, False, 0.25), clap_yellow=l.boards((0.78, 0.66, 0.38), 0.2, False, 0.2), clap_black=l.boards((0.14, 0.135, 0.13), 0.2, False, 0.15),
        sheet_white=l.iron((0.76, 0.76, 0.72), rusty=0.3), sheet_green=l.iron((0.36, 0.46, 0.38), rusty=0.35), sheet_rust=l.iron((0.48, 0.30, 0.22), rusty=0.6), sheet_ochre=l.iron((0.66, 0.54, 0.32), rusty=0.35), brick_dark=l.rubble((0.48, 0.33, 0.26), (0.30, 0.12), 0.05), coral_stone=l.rubble((0.74, 0.68, 0.56), (0.5, 0.3), 0.0), old_stone=l.rubble((0.70, 0.61, 0.47), (0.8, 0.42), 0.0),
        falu=l.boards((0.70, 0.30, 0.20), 0.2, False, 0.12), clap_butter=l.boards((0.90, 0.76, 0.42), 0.2, False, 0.12), tile_fjord=l.pantiles((0.72, 0.38, 0.25)), sheet_pale=l.iron((0.74, 0.77, 0.78), rusty=0.18), sod=l.straw((0.50, 0.60, 0.26)),
        wood_teal=l.boards((0.34, 0.50, 0.48)), frond=l.boards((0.60, 0.50, 0.32), 0.09, True, 0.4), straw_roof=l.thatch((0.66, 0.57, 0.38), 0.0), tiles=l.stripes((0.64, 0.42, 0.26), (0.80, 0.76, 0.66), 0.3), reeds_dry=l.straw((0.64, 0.54, 0.34)),
        **{f"say_{name}": words(*how) for name, how in SIGNS.items()})


def board(m, name, x, y, off, wide=3.0, high=0.75, side=FRONT):
    """A painted board on a wall."""
    with m.moved(angle=side):
        m.box([x, y, off + 0.03], [wide + 0.1, high + 0.1, 0.1], "timber")
        m.face([[x - wide / 2, y - high / 2, off + 0.1], [x + wide / 2, y - high / 2, off + 0.1], [x + wide / 2, y + high / 2, off + 0.1], [x - wide / 2, y + high / 2, off + 0.1]], f"say_{name}")


def dormer(*how):
    l.dormer(*how, last=3)


def cut_hull(m, wide, deep, eave, ridge, wall, over=0.5, cut=0.45):
    """The walls under a roof of halfhip: the gables end where it cuts them."""
    x, z = wide / 2, deep / 2
    low = eave - over * (ridge - eave) / z
    y, b = ridge - (ridge - low) * cut - 0.12, (z + over) * cut
    l.hull(m, wide, deep, eave, eave, wall)
    for s in (1, -1):
        m.face([[s * x, eave, s * z], [s * x, eave, -s * z], [s * x, y, -s * b], [s * x, y, s * b]], wall)


def halfhip(m, wide, deep, eave, ridge, paint, over=0.5, cut=0.45, thick=0.3):
    """A roof whose gables are cut: its ends fall a little to the sides."""
    x, z = wide / 2 + over, deep / 2 + over
    low = eave - over * (ridge - eave) / (deep / 2)
    y, b = ridge - (ridge - low) * cut, z * cut
    r = wide / 2 - b * 0.7
    for s in (1, -1):
        p = [[-x, low, s * z], [x, low, s * z], [x, y, s * b], [r, ridge, 0], [-r, ridge, 0], [-x, y, s * b]]
        m.face(p if s > 0 else p[::-1], paint)
        m.face([[-s * x, low - thick, s * z], [s * x, low - thick, s * z], [s * x, low, s * z], [-s * x, low, s * z]], paint)
        m.face([[s * x, y, s * b], [s * x, y, -s * b], [s * r, ridge, 0]], paint)


def pyramid(m, wide, deep, eave, top, paint, over=0.5, flat=0.0, thick=0.3):
    """All four sides meet in one point, or in a short ridge."""
    x, z, y = wide / 2 + over, deep / 2 + over, eave - 0.2
    low = [[-x, y, z], [x, y, z], [x, y, -z], [-x, y, -z]]
    up = [[-flat, top, 0], [flat, top, 0]]
    m.solid([[low[0], low[1], up[1], up[0]] if flat else [low[0], low[1], up[0]], [low[1], low[2], up[1]], [low[2], low[3], up[0], up[1]] if flat else [low[2], low[3], up[0]], [low[3], low[0], up[0]]], paint)
    m.solid([[[a[0], a[1] - thick, a[2]], [b[0], b[1] - thick, b[2]], b, a] for a, b in zip(low, low[1:] + low[:1])], paint)


def plain(m, wide, deep, eave, ridge, wall, roof_, gable=None, over=0.38, thick=0.18, cap="lead", rim="timber", low=-1.4):
    l.hull(m, wide, deep, eave, ridge, wall, gable, low)
    l.roof(m, wide, deep, eave, ridge, roof_, over, thick, rim=rim, cap=cap)


# ---- Bay of the Mount: beams, apples, granite ----

def bay1(m):
    """A narrow house of beams whose upper floor hangs over the street."""
    m.box([0, 0.9, 0], [6.2, 4.4, 6.2], "granite")
    with m.moved(angle=np.pi / 2, y=3.0):
        plain(m, 7.0, 7.0, 2.7, 6.6, "frame_cream", "slate", low=0)
    l.door(m, FRONT, 3.1, -1.6, "door_green"), l.window(m, FRONT, 3.1, 1.1, 0.9, 1.9, 1.4, "pane_small")
    for x in (-1.9, 0, 1.9):
        l.window(m, FRONT, 3.5, x, 3.7, 0.9, 1.3, "pane_small", "timber", box="blossom" if x else None)
    l.window(m, FRONT, 3.5, 0, 6.4, 0.9, 1.1, "pane_small", "timber")
    for s in (LEFT, RIGHT, BACK):
        l.window(m, s, 3.5, 0.9, 3.8, 0.9, 1.2, trim="timber")
    l.chimney(m, 1.7, -2.4, 6.6, 10.4, 0.9, 1.1, "brick")


def bay2(m):
    """Granite, a round stair tower with a pointed hat, and the cider shop."""
    plain(m, 10.4, 6.4, 4.7, 8.3, "granite_warm", "slate")
    m.lathe([-3.0, -1.2, 3.1], [(1.5, 0), (1.5, 7.6)], "granite", 12), m.lathe([-3.0, 6.3, 3.1], [(1.85, 0), (0.05, 3.9)], "slate_dark", 12)
    l.door(m, FRONT, 4.55, -3.0, "door_wood", 1.0, 2.1), l.window(m, FRONT, 4.55, -3.0, 3.8, 0.6, 1.1, "pane_small")
    l.door(m, FRONT, 3.2, 1.0, "door_green", 1.5, 2.3), l.window(m, FRONT, 3.2, 3.5, 0.9, 1.5, 1.4, "pane_small")
    board(m, "cidre", 2.2, 3.02, 3.22, 3.6, 0.72)
    for x in (0.6, 3.4):
        l.window(m, FRONT, 3.2, x, 3.5, 0.9, 1.1, shutters="plank_green"), l.window(m, BACK, 3.2, x, 3.3, 0.9, 1.1), l.window(m, BACK, 3.2, -x, 1.0, 0.9, 1.1)
    dormer(m, 2.1, 5.3, 2.8, 2.1, 0, 1.5, 1.2, "granite_warm", "slate")
    l.chimney(m, 4.65, 0, 6.8, 9.8, 0.8, 1.3, "granite")
    for x in (4.3, 5.2):
        l.barrel(m, x, 4.0)


def bay3(m):
    """The farm of the cider: a long house of beams under reed, a press, heaps of apples."""
    with m.moved(-1.6, 0):
        cut_hull(m, 11.6, 6.0, 3.0, 7.0, "frame_cream", 0.7, 0.42)
        halfhip(m, 11.6, 6.0, 3.0, 7.0, "reed", 0.7, 0.42, 0.36)
        m.tube([-4.5, 7.05, 0], [4.5, 7.05, 0], 0.3, "leaves", 6)
        l.door(m, FRONT, 3.0, -1.2, "door_green", trim="timber"), l.door(m, FRONT, 3.0, 3.6, "door_wood", 2.2, 2.3, "timber", 0)
        for x in (-4.3, 1.2):
            l.window(m, FRONT, 3.0, x, 1.0, 1.3, 1.15, "pane_small", "timber", "plank_green"), l.window(m, BACK, 3.0, x, 1.0, 1.0, 1.1, trim="timber")
        dormer(m, -2.9, 3.5, 2.6, 2.0, 0, 1.5, 1.0, "frame_cream", "reed")
        l.chimney(m, -0.3, 0, 6.2, 8.5, 0.9, 1.1, "brick")
    with m.moved(6.0, -0.4, np.pi / 2):
        plain(m, 5.4, 3.4, 2.3, 4.1, "frame_rose", "tile_red", over=0.3)
        l.window(m, FRONT, 1.7, 0, 0, 2.6, 2.1, "soot", "timber", sill=False)
    with m.only(0, 2):
        m.lathe([5.9, 0, 3.6], [(1.0, 0), (0.55, 0.45), (0.02, 0.62)], "apples", 9)
    l.barrel(m, 4.0, 3.7), l.barrel(m, 4.1, 2.9)


def bay4(m):
    """Granite with a stair outside to the rooms above the cellar."""
    plain(m, 6.6, 6.6, 5.2, 8.6, "granite", "slate_warm", over=0.15)
    for k in range(6):
        m.box([2.9 - 0.56 * k, 0.17 * k - 0.6 + 0.25 * k, 3.95], [0.58, 1.4 + 0.42 * k * 0.9, 1.1], "granite", top="quoin")
    l.door(m, FRONT, 3.3, -1.0, "door_blue", 1.0, 2.0, steps=0) if False else l.window(m, FRONT, 3.3, -1.3, 2.35, 1.05, 2.1, "door_blue", "quoin", sill=False)
    l.window(m, FRONT, 3.3, -1.9, 0.0, 1.3, 1.7, "door_wood", "quoin", sill=False), l.window(m, FRONT, 3.3, 1.5, 3.1, 1.0, 1.3, shutters="plank_blue")
    for s in (LEFT, RIGHT, BACK):
        l.window(m, s, 3.3, -0.8, 3.2, 0.9, 1.2)
    dormer(m, 0.2, 5.6, 2.9, 2.1, 0, 1.6, 1.3, "granite", "slate_warm")
    l.chimney(m, -2.75, 0, 6.6, 9.9, 0.8, 1.4), l.chimney(m, 2.75, 0, 6.6, 9.6, 0.8, 1.1, pots=1)


# ---- Storm Coast: low, white and tied down ----

def ropes(m, wide, deep, eave, ridge, over, n=5):
    """Ropes with stones over a roof, so that the wind leaves it."""
    fall = (ridge - eave) / (deep / 2)
    with m.only(0, 2):
        for x in np.linspace(-wide / 2 + 0.5, wide / 2 - 0.5, n):
            for s in (-1, 1):
                z = deep / 2 + over
                m.tube([x, ridge + 0.5, 0], [x, eave - over * fall + 0.42, s * z], 0.045, "rope", 3, ends=False)


def storm1(m):
    """A white cottage under reed that is tied down with ropes and stones."""
    cut_hull(m, 7.6, 5.2, 2.7, 5.7, "lime_white", 0.35, 0.30), halfhip(m, 7.6, 5.2, 2.7, 5.7, "straw_roof", 0.35, 0.30, 0.36), ropes(m, 7.0, 5.2, 2.7, 5.3, 0.35)
    l.door(m, FRONT, 2.6, 0.2, "door_blue"), l.chimney(m, -3.25, 0, 4.4, 6.7, 0.8, 1.0, "lime_white", 1), l.chimney(m, 3.25, 0, 4.4, 6.5, 0.8, 1.0, "lime_white", 1)
    for x in (-2.2, 2.4):
        l.window(m, FRONT, 2.6, x, 0.95, 0.95, 1.0, shutters="plank_blue"), l.window(m, BACK, 2.6, x, 1.0, 0.8, 0.9)
    m.box([-3.9, 0.2, 3.6], [0.5, 1.7, 2.4], "drywall"), m.box([-2.7, 0.2, 4.6], [2.9, 1.7, 0.5], "drywall")


def storm2(m):
    """The shop: stone below, slates on the walls that look to the sea."""
    plain(m, 10.6, 6.2, 4.6, 7.8, "lime_white", "slate", "slate_dark", 0.2)
    m.box([0, 0.3, 0], [10.9, 2.6, 6.5], "granite")
    l.door(m, FRONT, 3.25, -0.2, "door_blue", 1.3, 2.3), l.window(m, FRONT, 3.25, -3.1, 0.8, 2.3, 1.5, "pane_small", "plank_blue"), l.window(m, FRONT, 3.25, 2.7, 0.8, 2.3, 1.5, "pane_small", "plank_blue")
    board(m, "epicerie", -0.1, 2.95, 3.3, 4.6, 0.7)
    for x in (-3.6, 0, 3.6):
        l.window(m, FRONT, 3.1, x, 3.45, 0.9, 1.0, shutters="plank_blue"), l.window(m, BACK, 3.1, x, 3.2, 0.85, 1.1)
    l.chimney(m, -5.0, 0, 6.4, 9.3, 0.8, 1.3, "granite"), l.chimney(m, 5.0, 0, 6.4, 9.1, 0.8, 1.3, "granite")
    with m.moved(0, -3.1, BACK):
        l.leanto(m, 6.4, 1.8, 2.9, 2.0, "granite", "slate_dark")
    l.crate(m, 4.6, 3.8, 0.8), l.crate(m, 4.7, 4.7, 0.7, 0.3), l.barrel(m, -5.0, 4.0, paint="paint_blue")


def storm3(m):
    """A farm in a row behind its wall: house, stable and shed, each lower than the last, with their backs to the wind."""
    for x, wide, eave, ridge, wall, top in ((-4.6, 6.6, 2.9, 6.0, "lime_white", "straw_roof"), (1.2, 5.0, 2.4, 4.9, "granite", "straw_roof"), (5.6, 3.8, 2.0, 3.8, "drywall", "turf")):
        with m.moved(x, -0.6):
            plain(m, wide, 5.4, eave, ridge, wall, top, over=0.12, thick=0.32, cap=None, rim="same")
    with m.moved(-4.6, -0.6):
        ropes(m, 6.2, 5.4, 2.9, 6.0, 0.12, 4)
        l.door(m, FRONT, 2.7, 0.4, "door_red"), l.window(m, FRONT, 2.7, -1.8, 1.0, 0.9, 1.0), l.window(m, FRONT, 2.7, 2.2, 1.0, 0.9, 1.0), l.window(m, BACK, 2.7, 0, 1.0, 0.8, 0.9)
    with m.moved(0, -0.6):
        l.door(m, FRONT, 2.7, 1.2, "door_wood", 1.8, 2.0, None, 0), l.door(m, FRONT, 2.7, 5.6, "plank_blue", 1.2, 1.7, None, 0)
    l.chimney(m, -7.5, -0.6, 5.0, 7.3, 0.8, 1.1, "lime_white", 1), l.chimney(m, -1.6, -0.6, 5.0, 7.1, 0.8, 1.1, "lime_white", 1)
    for x, w in ((-5.0, 5.6), (4.0, 7.0)):
        m.box([x, 0.0, 4.2], [w, 1.9, 0.55], "drywall")
    m.box([6.0, 0.35, 3.0], [1.7, 1.2, 1.3], "reeds_dry", taper=(0.6, 0.6), bevel=0.05)


def storm4(m):
    """The loft of the sailmaker: slates to the ground, and a gate under the roof."""
    with m.moved(angle=np.pi / 2):
        plain(m, 5.8, 6.4, 3.3, 6.8, "slate_dark", "slate_warm", "lime_white", 0.2)
    l.door(m, FRONT, 2.9, 0, "plank_blue", 2.6, 2.6, "quoin", 0), l.window(m, FRONT, 2.9, 0, 3.7, 1.3, 1.6, "plank_blue", "quoin", sill=False), l.window(m, BACK, 2.9, 0, 3.4, 1.0, 1.2)
    m.box([0, 5.9, 3.5], [0.2, 0.22, 1.6], "timber")
    m.box([2.6, 0.7, 3.4], [1.5, 1.4, 0.3], "sail"), l.barrel(m, -2.7, 3.5, paint="tar")


# ---- Wadden Sea: brick, reed, and one great roof ----

def wadden1(m):
    """The long low house of the islands: reed, and a pointed gable over the door."""
    cut_hull(m, 7.8, 5.2, 2.5, 5.9, "brick", 0.45, 0.25), halfhip(m, 7.8, 5.2, 2.5, 5.9, "reed", 0.45, 0.25, 0.36), m.tube([-3.3, 5.95, 0], [3.3, 5.95, 0], 0.26, "turf", 6)
    m.solid([[[-1.15, -1, 2.9], [1.15, -1, 2.9], [1.15, 3.0, 2.9], [0, 5.3, 2.9], [-1.15, 3.0, 2.9]], [[1.15, -1, 2.9], [1.15, -1, 0], [1.15, 3.0, 0], [1.15, 3.0, 2.9]], [[-1.15, -1, 0], [-1.15, -1, 2.9], [-1.15, 3.0, 2.9], [-1.15, 3.0, 0]]], "brick")
    for s in (-1, 1):
        p = [[0, 5.6, 3.15], [s * 1.5, 2.75, 3.15], [s * 1.5, 2.75, 0.5], [0, 5.6, 0.5]]
        m.face(p[::-1] if s > 0 else p, "reed") if s < 0 else m.face([p[0], p[3], p[2], p[1]][::-1], "reed")
    l.door(m, FRONT, 2.92, 0, "door_blue", 1.1, 2.1, "plank_white"), l.window(m, FRONT, 2.92, 0, 3.1, 0.7, 0.9, trim="plank_white")
    for x in (-3.0, -1.9, 1.9, 3.0):
        l.window(m, FRONT, 2.6, x, 0.8, 0.72, 1.15, "pane_small", "plank_white"), l.window(m, BACK, 2.6, x, 0.8, 0.72, 1.1, "pane_small", "plank_white")
    l.chimney(m, 1.9, 0, 5.0, 6.9, 0.7, 0.9, "brick", 0)


def wadden2(m):
    """The great farm of the marsh, made small: four posts, and one roof like a hill down to the height of a man."""
    m.box([0, 0.5, 0], [7.8, 3.6, 6.8], "brick"), pyramid(m, 7.8, 6.8, 2.5, 8.6, "reed", 0.55, 0.9, 0.36), m.tube([-1.2, 8.55, 0], [1.2, 8.55, 0], 0.28, "turf", 6)
    dormer(m, 0, 2.0, 3.75, 2.2, 0, 2.2, 1.9, "brick", "reed"), l.door(m, FRONT, 3.79, 0, "door_green", 1.7, 2.2, "plank_white", 0)
    for x in (-2.7, 2.7):
        l.window(m, FRONT, 3.4, x, 0.8, 0.8, 1.1, "pane_small", "plank_white"), l.window(m, BACK, 3.4, x, 0.8, 0.8, 1.1, "pane_small", "plank_white"), l.window(m, LEFT, 3.9, x * 0.7, 0.8, 0.8, 1.1, "pane_small", "plank_white"), l.window(m, RIGHT, 3.9, x * 0.7, 0.8, 0.8, 1.1, "pane_small", "plank_white")
    l.chimney(m, 1.1, -0.9, 6.0, 9.2, 0.7, 0.7, "brick", 0)


def wadden3(m):
    """Smoked fish: a gable of green boards, a hatch to the street and a tall flue."""
    with m.moved(angle=np.pi / 2):
        plain(m, 6.0, 5.8, 2.9, 6.0, "brick_dark", "tile_red", "clap_green", 0.3)
    m.face([[-2.3, 0.95, 3.03], [0.6, 0.95, 3.03], [0.6, 2.25, 3.03], [-2.3, 2.25, 3.03]], "pane_tall"), m.box([-0.85, 0.85, 3.25], [3.1, 0.12, 0.6], "plank_white")
    m.solid([[[-2.5, 2.35, 4.2], [0.8, 2.35, 4.2], [0.8, 2.75, 3.0], [-2.5, 2.75, 3.0]], [[0.8, 2.3, 4.2], [-2.5, 2.3, 4.2], [-2.5, 2.7, 3.0], [0.8, 2.7, 3.0]]], "cloth_blue")
    board(m, "raucher", 0, 3.25, 3.0, 4.4, 0.7), l.door(m, FRONT, 3.0, 1.9, "door_green", 1.0, 2.1, "plank_white"), l.window(m, FRONT, 3.0, 0, 4.1, 0.9, 1.0, trim="plank_white")
    l.window(m, LEFT, 2.9, 0, 1.0, 1.0, 1.1, trim="plank_white"), l.window(m, BACK, 3.0, 1, 1.0, 1.0, 1.1, trim="plank_white")
    m.box([1.9, 4.6, -1.9], [1.2, 6.4, 1.2], "brick_dark", top="soot")
    l.crate(m, 3.4, 2.4, 0.8, 0, 0, "plank_blue"), l.crate(m, 3.4, 2.4, 0.8, 0.2, 0.64)


def wadden4(m):
    """The captain's house: two floors of brick, white frames, a hipped roof of tiles and a pole for his flag."""
    m.box([0, 1.7, 0], [7.2, 6.2, 5.6], "brick"), l.hip(m, 7.2, 5.6, 4.8, 7.7, "tile_red", 0.35, 0.7)
    for x in (-2.4, 0, 2.4):
        l.window(m, FRONT, 2.8, x, 3.0, 0.85, 1.35, "pane_small", "plank_white"), l.window(m, BACK, 2.8, x, 3.0, 0.85, 1.35, "pane_small", "plank_white")
        if x:
            l.window(m, FRONT, 2.8, x, 0.7, 0.85, 1.5, "pane_small", "plank_white", "plank_green")
    l.door(m, FRONT, 2.8, 0, "door_blue", 1.1, 2.2, "plank_white", 2), l.window(m, LEFT, 3.6, 0, 3.0, 0.85, 1.3, trim="plank_white"), l.window(m, RIGHT, 3.6, 0, 3.0, 0.85, 1.3, trim="plank_white")
    l.chimney(m, -2.0, 0, 6.4, 8.7, 0.7, 0.9, "brick", 1), l.chimney(m, 2.0, 0, 6.4, 8.7, 0.7, 0.9, "brick", 1), m.tube([3.6, 0, 3.9], [3.6, 7.4, 3.9], 0.07, "paint_white", 5)
    with m.only(0, 2):
        l.fence(m, (-3.7, 4.3), (-0.8, 4.3), 0.9, "plank_white"), l.fence(m, (0.8, 4.3), (3.4, 4.3), 0.9, "plank_white")


# ---- Northern Fjords: red at the water, turf on the hill ----

def fjord1(m):
    """A fisher's red house on a pier of stones, its feet on posts."""
    m.box([0, -0.2, -1.2], [7.4, 1.9, 4.0], "drywall"), m.box([0, 0.85, 0.3], [7.6, 0.2, 6.8], "silver", bottom=True)
    for x in (-3.4, 0, 3.4):
        m.tube([x, -1.4, 3.4], [x, 0.8, 3.4], 0.16, "timber", 5)
    with m.moved(0, -0.5, y=0.9):
        plain(m, 6.6, 4.6, 2.6, 5.2, "falu", "sheet_pale", low=0, rim="plank_white")
        l.door(m, FRONT, 2.3, -1.4, "door_wood", 1.0, 2.0, "plank_white", 0)
        for x in (0.3, 2.1):
            l.window(m, FRONT, 2.3, x, 0.9, 0.95, 1.1, "pane_small", "plank_white")
        for s, off in ((LEFT, 3.3), (RIGHT, 3.3), (BACK, 2.3)):
            l.window(m, s, off, 0, 0.9, 0.95, 1.1, "pane_small", "plank_white")
        l.chimney(m, 1.4, -0.3, 4.4, 6.3, 0.7, 0.7, "brick", 1)
    l.barrel(m, 3.0, 3.0, 0.95), l.crate(m, -3.0, 3.0, 0.7, 0.2, 0.95)


def fjord2(m):
    """The storehouse on its stones: a small foot, a wider floor above it, and grass on the roof."""
    for x in (-1.9, 1.9):
        for z in (-1.7, 1.7):
            m.box([x, 0.2, z], [0.6, 1.8, 0.6], "granite", taper=(0.7, 0.7)), m.box([x, 1.12, z], [1.0, 0.16, 1.0], "slate_dark")
    m.box([0, 2.35, 0], [4.4, 2.3, 4.2], "logs_grey", bottom=True)
    with m.moved(angle=np.pi / 2, y=3.5):
        plain(m, 6.0, 5.8, 2.2, 4.3, "logs_grey", "sod", "teak", 0.5, 0.36, None, low=0)
    m.box([0, 3.5, 0], [5.9, 0.2, 6.1], "timber", bottom=True)
    l.door(m, FRONT, 2.1, 0, "door_red", 1.1, 1.9, "timber", 0) if False else l.window(m, FRONT, 2.1, 0, 1.25, 1.1, 1.9, "door_red", "timber", sill=False)
    l.window(m, FRONT, 3.0, 0, 4.0, 1.0, 1.7, "door_wood", "timber", sill=False)
    for s in (LEFT, RIGHT):
        l.window(m, s, 2.9, 0, 4.3, 0.6, 0.6, "pane_dark", "timber")
    for k in range(3):
        m.box([0, 0.1 + 0.36 * k, 3.5 - 0.42 * k], [1.5, 0.2, 0.5], "quoin")


def fjord3(m):
    """The yellow house with its carved gallery, where travellers get coffee."""
    plain(m, 11.0, 6.0, 5.2, 8.2, "clap_butter", "tile_fjord", over=0.75, rim="plank_white")
    with m.moved(0, 0.3, np.pi / 2):
        plain(m, 7.4, 4.6, 5.6, 8.6, "clap_butter", "tile_fjord", over=0.6, rim="plank_white")
    m.box([0, 3.05, 4.9], [5.2, 0.16, 1.9], "plank_white", bottom=True), m.box([0, 3.6, 5.75], [5.2, 0.8, 0.08], "lattice", bottom=True)
    for x in (-2.4, -0.85, 0.85, 2.4):
        m.box([x, 1.5, 5.7], [0.16, 3.1, 0.16], "plank_white")
    l.door(m, FRONT, 4.0, 0, "door_green", 1.3, 2.3, "plank_white", 2), board(m, "kafe", 0, 2.62, 5.72, 1.5, 0.6), l.window(m, FRONT, 4.0, 0, 3.4, 1.1, 1.9, "pane_small", "plank_white", sill=False), l.window(m, FRONT, 4.0, 0, 6.1, 0.9, 1.1, trim="plank_white")
    for x in (-4.1, 4.1):
        for y in (0.9, 3.3):
            l.window(m, FRONT, 3.0, x, y, 1.1, 1.35, "pane_small", "plank_white")
    for x in (-3.8, -1.3, 1.3, 3.8):
        l.window(m, BACK, 3.0, x, 1.0, 1.0, 1.3, trim="plank_white") if abs(x) > 2.4 else None
    for s in (LEFT, RIGHT):
        l.window(m, s, 5.5, 0, 3.3, 1.1, 1.3, trim="plank_white"), l.window(m, s, 5.5, 0, 0.9, 1.1, 1.3, trim="plank_white")
    l.chimney(m, -3.0, 0, 7.0, 9.3, 0.8, 0.8, "brick"), l.chimney(m, 3.0, 0, 7.0, 9.3, 0.8, 0.8, "brick")
    for x in (-4.4, 4.4):
        m.box([x, 0.4, 4.6], [1.6, 0.1, 0.9], "plank_white"), m.box([x, 0.15, 4.6], [0.3, 0.5, 0.5], "timber")


def fjord4(m):
    """Three sheds for boats wall to wall, each of another family."""
    for x, wall, top, h in ((-2.75, "falu", "sheet_pale", 4.6), (0, "clap_white", "sod", 5.2), (2.75, "clap_butter", "tile_fjord", 4.7)):
        with m.moved(x, 0, np.pi / 2):
            plain(m, 6.0, 2.6, h - 2.1, h, wall, top, over=0.12, thick=0.16, cap=None, rim="plank_white")
        m.face([[x - 0.95, 0, 3.05], [x + 0.95, 0, 3.05], [x + 0.95, h - 2.3, 3.05], [x - 0.95, h - 2.3, 3.05]], "plank_white" if x < 0 else "soot" if x == 0 else "door_green")
        l.window(m, FRONT, 3.0, x, h - 1.75, 0.55, 0.6, "pane_dark", "plank_white")
    for z in (3.6, 4.4):
        m.tube([-1.0, 0.05, z], [1.0, 0.05, z], 0.11, "timber", 5)


# ---- Ember Island: turf, iron in colours, black boards ----

def ember1(m):
    """The old farm: a row of gables with white fronts, and grass over all of it."""
    for x, h in ((-5.6, 4.0), (-2.0, 4.9), (1.6, 4.9), (5.0, 3.8)):
        with m.moved(x, 0, np.pi / 2):
            l.hull(m, 6.4, 3.0, h - 2.2, h, "turf", "clap_black" if h > 4.5 else "clap_white"), l.roof(m, 6.2, 3.0, h - 2.2, h, "turf", 0.06, 0.3, rim="turf", cap=None)
        m.face([[x - 0.5, 0, 3.26], [x + 0.5, 0, 3.26], [x + 0.5, 1.9, 3.26], [x - 0.5, 1.9, 3.26]], "door_red" if h > 4.5 else "door_green")
        l.window(m, FRONT, 3.2, x, 2.35 if h > 4.5 else 2.0, 0.8, 0.9, trim="plank_white")
        for s in (-1, 1):
            m.face([[x, h + 0.35, 3.3], [x + s * 1.72, h - 2.35, 3.3], [x + s * 1.72, h - 2.0, 3.3], [x, h + 0.02 + 0.66, 3.3]][::-s], "plank_white")
    for x in (-3.8, -0.2, 3.3):
        m.box([x, 0.3, 0.1], [1.1, 3.0, 6.6], "turf", taper=(0.6, 0.96), bevel=0.06)
    m.box([-7.4, 0.3, 0], [1.2, 3.2, 6.6], "turf", taper=(0.5, 0.94)), m.box([6.8, 0.2, 0], [1.2, 2.8, 6.6], "turf", taper=(0.5, 0.94)), m.box([-2.0, 5.3, -1.0], [0.5, 1.2, 0.5], "granite")


def ember2(m):
    """A small house all in corrugated iron, white with a green roof, on a foot of lava."""
    m.box([0, 0, 0], [6.5, 1.5, 5.3], "slate_dark"), plain(m, 6.4, 5.2, 3.5, 6.3, "sheet_white", "sheet_green", rim="plank_white", over=0.25)
    l.door(m, FRONT, 2.6, 1.7, "door_red", 1.0, 2.1, "plank_white", 2)
    for x in (-1.9, -0.2):
        l.window(m, FRONT, 2.6, x, 1.2, 0.9, 1.3, "pane_small", "plank_white")
    dormer(m, -0.9, 3.9, 2.2, 1.9, 0, 1.6, 1.2, "sheet_white", "sheet_green")
    for s, off in ((LEFT, 3.2), (RIGHT, 3.2), (BACK, 2.6)):
        l.window(m, s, off, 0.3, 1.3, 0.9, 1.2, trim="plank_white")
    l.chimney(m, 1.3, 0, 5.4, 7.2, 0.6, 0.6, "sheet_white", 1)


def ember3(m):
    """Half in the earth: walls of lava stones, a roof of grass that begins at the ground, and a small front."""
    rows = [[[3.7 * np.cos(a), max(0, 3.3 * np.sin(a)) - (0.5 if k in (0, 8) else 0), z] for k, a in enumerate(np.linspace(0, np.pi, 9))] for z in (2.4, -3.2)]
    m.sheet(np.array(rows)[:, ::-1], "turf", crease=60), m.face(rows[1][::-1], "turf"), m.face(rows[0], "drywall")
    m.box([0, 0.6, 2.5], [6.8, 2.2, 0.8], "drywall", taper=(0.72, 0.9)), m.solid([[[-1.5, 1.0, 2.95], [1.5, 1.0, 2.95], [0, 3.6, 2.95]]], "clap_black")
    l.door(m, FRONT, 2.95, 0, "door_green", 1.0, 1.9, "plank_white", 0), m.tube([1.2, 2.6, -1.0], [1.2, 4.1, -1.0], 0.16, "iron_dark", 6)
    l.woodpile(m, -2.7, 3.4, 1.8, 0.9), l.barrel(m, 2.5, 3.5, paint="tar")


def ember4(m):
    """Black boards, white windows and grass on the roof: the coffee house."""
    m.box([0, 0, 0], [7.5, 1.5, 5.3], "drywall"), plain(m, 7.4, 5.2, 3.0, 5.6, "clap_black", "turf", over=0.4, thick=0.34, cap=None, rim="plank_white")
    l.door(m, FRONT, 2.6, -0.1, "door_red", 1.1, 2.0, "plank_white", 1)
    for x in (-2.5, 2.3):
        l.window(m, FRONT, 2.6, x, 1.05, 1.3, 1.15, "pane_small", "plank_white"), l.window(m, BACK, 2.6, x, 1.05, 1.0, 1.1, "pane_small", "plank_white")
    l.window(m, LEFT, 3.7, 0, 3.0, 0.8, 0.9, trim="plank_white"), l.window(m, RIGHT, 3.7, 0, 3.0, 0.8, 0.9, trim="plank_white")
    board(m, "kaffi", 0, 2.66, 2.62, 3.2, 0.62), l.chimney(m, 2.2, 0, 4.6, 6.7, 0.7, 0.7, "granite", 0)
    m.box([2.5, 0.45, 3.3], [2.0, 0.1, 0.5], "plank_white"), m.box([2.5, 0.2, 3.3], [1.5, 0.45, 0.2], "timber")


# ---- Amber Estuary: red earth paint, glass porches, a bath at the water ----

def estuary1(m):
    """The farmhouse: red boards, white corners, and a porch with many small panes."""
    l.hull(m, 12.0, 6.0, 4.0, 6.8, "clap_red"), l.roof(m, 12.0, 6.0, 4.0, 6.8, "tile_brown", 0.4, 0.18, rim="plank_white")
    for x in (-6.0, 0 - 0.0, 6.0):
        for z in (-3.0, 3.0):
            m.box([x, 1.6, z], [0.26, 4.8, 0.26], "plank_white")
    m.box([1.9, 1.3, 4.0], [3.0, 3.2, 2.0], "plank_white"), l.hip(m, 3.0, 2.2, 3.0, 4.3, "tile_brown", 0.25, 0.9) if False else m.solid([[[0.2, 2.9, 5.2], [3.6, 2.9, 5.2], [1.9, 4.5, 5.2]], [[3.6, 2.9, 5.2], [3.6, 2.9, 2.9], [1.9, 4.5, 2.9], [1.9, 4.5, 5.2]], [[0.2, 2.9, 2.9], [0.2, 2.9, 5.2], [1.9, 4.5, 5.2], [1.9, 4.5, 2.9]]], ["plank_white", "tile_brown", "tile_brown"])
    for a, b in ((0.95, 2.85),):
        m.face([[0.55, 0.9, 5.04], [1.3, 0.9, 5.04], [1.3, 2.6, 5.04], [0.55, 2.6, 5.04]], "pane_tall"), m.face([[2.5, 0.9, 5.04], [3.25, 0.9, 5.04], [3.25, 2.6, 5.04], [2.5, 2.6, 5.04]], "pane_tall")
    l.door(m, FRONT, 5.0, 1.9, "door_green", 1.0, 2.1, "plank_white", 2)
    for x in (-4.6, -2.7, -0.8, 4.7):
        l.window(m, FRONT, 3.0, x, 1.1, 0.95, 1.35, "pane_small", "plank_white"), l.window(m, BACK, 3.0, x, 1.1, 0.95, 1.3, "pane_small", "plank_white")
    for s in (LEFT, RIGHT):
        l.window(m, s, 6.0, 0, 4.1, 0.9, 1.0, trim="plank_white"), l.window(m, s, 6.0, 0, 1.1, 0.95, 1.3, trim="plank_white")
    l.chimney(m, -2.0, 0, 5.8, 8.1, 0.9, 0.9, "brick", 0), l.chimney(m, 3.2, 0, 5.8, 8.1, 0.9, 0.9, "brick", 0)


def estuary2(m):
    """The bath house: old logs, a low door, a bench, and boards out to the water."""
    plain(m, 5.6, 4.6, 2.3, 4.3, "logs_grey", "shingle", over=0.6, cap=None)
    with m.moved(0, 2.3):
        l.porch(m, 5.4, 1.5, 2.0, "shingle", "grey_wood")
    l.door(m, FRONT, 2.35, -1.1, "door_wood", 0.9, 1.7, "timber", 0), l.window(m, FRONT, 2.3, 1.3, 0.9, 0.7, 0.6, "pane_dark", "plank_white"), l.window(m, LEFT, 2.8, 0, 0.9, 0.7, 0.6, "pane_dark", "plank_white")
    m.box([1.3, 5.0, -0.8], [0.8, 2.2, 0.8], "granite", top="soot"), m.box([-1.1, 0.16, 5.0], [1.4, 0.14, 2.8], "grey_wood", bottom=True), m.box([1.4, 0.45, 3.1], [2.0, 0.1, 0.5], "grey_wood")
    l.woodpile(m, 3.4, 0, 3.6, 1.5, np.pi / 2), m.lathe([-2.9, 0, 3.4], [(0.55, 0), (0.6, 0.7)], "plank", 9, cap="water")


def estuary3(m):
    """The granary: two doors below, two above, a gallery with a stair between them."""
    l.hull(m, 7.2, 4.4, 4.8, 6.9, "logs_brown"), l.roof(m, 7.2, 5.8, 4.6, 7.0, "shingle", 0.4, 0.16, cap=None)
    m.box([0, 2.6, 2.75], [7.2, 0.16, 1.2], "grey_wood", bottom=True), m.box([0, 3.15, 3.3], [7.2, 0.75, 0.08], "plank_red", bottom=True)
    for x in (-3.5, 0, 3.5):
        m.box([x, 2.3, 3.25], [0.18, 4.7, 0.18], "timber")
    for x in (-2.3, 1.2):
        for y, p in ((0.2, "door_red"), (2.7, "door_wood")):
            l.window(m, FRONT, 2.2, x, y, 1.0, 1.8, p, "timber", sill=False)
    for k in range(5):
        m.box([2.3 + 0.24 * k, 0.4 + 0.48 * (4 - k), 3.0], [0.3, 0.1, 0.9], "grey_wood", bottom=True)
    for x in (-3.3, 3.3):
        for z in (-2.0, 2.0):
            m.box([x, -0.4, z], [0.7, 1.3, 0.7], "granite")


def estuary4(m):
    """The baker: ochre boards, a mansard roof, a low window full of bread."""
    l.hull(m, 7.0, 5.6, 3.2, 3.2, "clap_ochre")
    a = [[-3.15, 2.85], [-2.55, 5.0], [0, 6.2], [2.55, 5.0], [3.15, 2.85]]
    m.sheet(np.array([[[3.8, y, z] for z, y in a[::-1]], [[-3.8, y, z] for z, y in a[::-1]]]), "tile_red", crease=10)
    for s in (1, -1):
        m.face([[s * 3.5, y, z] for z, y in (a if s < 0 else a[::-1])], "clap_ochre")
    l.door(m, FRONT, 2.8, 1.9, "door_green", 1.0, 2.1, "plank_white"), l.window(m, FRONT, 2.8, -1.1, 0.8, 2.6, 1.3, "pane_small", "plank_white"), board(m, "leipomo", -0.9, 2.62, 2.84, 3.2, 0.62)
    dormer(m, 0, 3.6, 2.9, 1.5, 0, 1.5, 1.2, "clap_ochre", "tile_red")
    for s, off in ((LEFT, 3.5), (RIGHT, 3.5)):
        l.window(m, s, off, 0, 1.0, 1.0, 1.2, trim="plank_white"), l.window(m, s, off, 0, 3.6, 0.9, 1.0, trim="plank_white")
    l.window(m, BACK, 2.8, 1, 1.0, 1.0, 1.2, trim="plank_white"), m.box([-2.2, 5.6, -1.2], [1.0, 3.6, 1.0], "brick", top="soot"), l.woodpile(m, 3.0, -3.3, 2.0, 1.1)


# ---- White Sea: logs, and frames like lace ----

def lace(m, side, off, x, y, colour="plank_blue"):
    """A window with a carved crown and painted shutters."""
    l.window(m, side, off, x, y, 0.75, 1.0, "pane_small", "plank_white", colour)
    with m.moved(angle=side), m.only(0, 2):
        m.solid([[[x - 0.75, y + 1.15, off + 0.12], [x + 0.75, y + 1.15, off + 0.12], [x, y + 1.62, off + 0.12]]], colour)


def white1(m):
    """A house of logs, its gable with three windows to the street, and the stair under a roof of its own."""
    with m.moved(-0.8, 0, np.pi / 2):
        plain(m, 6.2, 5.4, 3.6, 6.4, "logs_brown", "shingle", "logs_brown", 0.55, rim="plank_white")
    for x in (-2.5, -0.8, 0.9):
        lace(m, FRONT, 3.1, x, 1.5)
    lace(m, FRONT, 3.1, -0.8, 4.0), lace(m, LEFT, 3.5, 0, 1.5), l.window(m, BACK, 3.1, 0.8, 1.5, 0.8, 1.0, trim="plank_white")
    with m.moved(2.9, 0.6):
        m.box([0, 0.5, -0.8], [2.0, 2.6, 3.4], "logs_grey"), l.roof(m, 2.2, 4.6, 2.5, 3.7, "shingle", 0.25, 0.14, cap=None)
        for k in range(4):
            m.box([0, 0.2 + 0.28 * k - 0.3, 2.4 - 0.34 * k], [1.4, 0.7, 0.4], "grey_wood")
        l.window(m, FRONT, 0.92, 0, 1.0 - 0.1, 0.9, 1.6, "door_green", "plank_white", sill=False)
    l.chimney(m, -1.2, -0.8, 5.4, 7.4, 0.8, 0.8, "lime_white", 0)


def white2(m):
    """House and barn under one long roof, with a ramp of logs to the hay."""
    plain(m, 8.4, 5.4, 3.9, 6.4, "logs_grey", "silver", over=0.5, cap=None)
    for x in (-3.3, -1.9):
        lace(m, FRONT, 2.7, x, 1.7, "plank_green")
    lace(m, LEFT, 4.2, -1.1, 1.7, "plank_green"), lace(m, LEFT, 4.2, 1.1, 1.7, "plank_green"), lace(m, LEFT, 4.2, 0, 4.1, "plank_green")
    l.window(m, FRONT, 2.7, 2.3, 1.7, 2.3, 2.1, "door_wood", "timber", sill=False), l.door(m, FRONT, 2.7, -0.2, "door_wood", 0.9, 1.9, "timber", 1)
    m.solid([[[1.0, 1.7, 2.7], [1.0, -0.2, 5.6], [3.6, -0.2, 5.6], [3.6, 1.7, 2.7]], [[3.6, 1.7, 2.7], [3.6, -0.2, 5.6], [3.6, -0.2, 2.7]], [[1.0, -0.2, 2.7], [1.0, -0.2, 5.6], [1.0, 1.7, 2.7]]], "grey_wood")
    l.chimney(m, -2.3, 0, 5.4, 7.3, 0.8, 0.8, "lime_white", 0)


def white3(m):
    """Nets and boats: a shed of boards with a roof to one side, a ladder and oars at its wall."""
    m.solid([[[-3.2, -1.4, 2.6], [3.2, -1.4, 2.6], [3.2, 2.4, 2.6], [-3.2, 2.4, 2.6]], [[3.2, -1.4, -2.4], [-3.2, -1.4, -2.4], [-3.2, 4.3, -2.4], [3.2, 4.3, -2.4]], [[3.2, -1.4, 2.6], [3.2, -1.4, -2.4], [3.2, 4.3, -2.4], [3.2, 2.4, 2.6]], [[-3.2, -1.4, -2.4], [-3.2, -1.4, 2.6], [-3.2, 2.4, 2.6], [-3.2, 4.3, -2.4]]], "silver")
    m.solid([[[-3.7, 2.3, 3.2], [3.7, 2.3, 3.2], [3.7, 4.6, -2.8], [-3.7, 4.6, -2.8]], [[-3.7, 2.12, 3.2], [3.7, 2.12, 3.2], [3.7, 2.3, 3.2], [-3.7, 2.3, 3.2]], [[3.7, 2.12, 3.2], [3.7, 4.42, -2.8], [3.7, 4.6, -2.8], [3.7, 2.3, 3.2]], [[-3.7, 4.42, -2.8], [-3.7, 2.12, 3.2], [-3.7, 2.3, 3.2], [-3.7, 4.6, -2.8]], [[3.7, 4.42, -2.8], [-3.7, 4.42, -2.8], [-3.7, 4.6, -2.8], [3.7, 4.6, -2.8]]], "iron_grey")
    l.door(m, FRONT, 2.6, -1.1, "plank_blue", 2.4, 2.0, None, 0), l.window(m, FRONT, 2.6, 1.9, 1.0, 0.8, 0.8, trim="plank_white")
    with m.only(0, 2):
        for x in (2.9, 3.0):
            m.tube([x, 0, 3.6], [x - 0.3, 2.9, 2.9], 0.05, "grey_wood", 4)
    m.box([-3.9, 0.35, 0.4], [1.0, 1.0, 2.4], "net_green", taper=(0.6, 0.8), bevel=0.05), l.barrel(m, 3.8, 0.8), l.barrel(m, 3.8, -0.1, paint="paint_blue")


def white4(m):
    """The shop: boards in faded blue, a porch, a bench."""
    plain(m, 7.4, 5.0, 3.1, 5.2, "clap_blue", "sheet_rust", over=0.4, rim="plank_white")
    with m.moved(0, 2.5):
        l.porch(m, 3.0, 1.5, 2.5, "sheet_rust", "plank_white")
    l.door(m, FRONT, 2.5, 0, "door_green", 1.1, 2.1, "plank_white", 1), board(m, "magazin", 0, 3.2, 3.95, 3.2, 0.66)
    for x in (-2.6, 2.6):
        l.window(m, FRONT, 2.5, x, 1.0, 1.2, 1.2, "pane_small", "plank_white"), l.window(m, BACK, 2.5, x, 1.1, 0.9, 1.1, trim="plank_white")
    lace(m, LEFT, 3.7, 0, 1.1, "plank_white"), lace(m, RIGHT, 3.7, 0, 1.1, "plank_white")
    l.chimney(m, 2.4, -0.4, 4.3, 6.2, 0.7, 0.7, "brick", 0), l.crate(m, 2.7, 3.3, 0.7), l.woodpile(m, -2.7, 3.2, 1.8, 0.9)


# ---- Great Delta: narrow and high, long and low ----

def delta1(m):
    """Three town houses wall to wall, each as narrow as a door and a shop, each of another colour and height."""
    for x, high, wall, top in ((-4.1, 7.4, "lime_ochre", "tin"), (0, 9.6, "limed_pink", "quoin"), (4.1, 6.2, "lime_green", "tile_red")):
        m.box([x, high / 2 - 0.7, -0.3], [4.0, high + 1.4, 8.0], wall, top=top), m.face([[x - 1.6, 0, 3.74], [x + 1.6, 0, 3.74], [x + 1.6, 2.5, 3.74], [x - 1.6, 2.5, 3.74]], "soot" if x == 0 else "door_wood")
        for n in range(int((high - 5.2) // 2.9) + 1):
            y = 3.2 + 2.9 * n
            l.window(m, FRONT, 3.7, x, y + 0.1, 2.3, 1.9, "pane_green", None, sill=False), m.box([x, y, 4.2], [3.6, 0.16, 1.2], "quoin", bottom=True), m.box([x, y + 0.5, 4.75], [3.6, 0.8, 0.08], "lattice", bottom=True)
        l.window(m, BACK, 4.3, -x, 3.6, 1.2, 1.3, "pane_green")
    m.box([0, 10.0, -1.8], [3.0, 1.6, 3.0], "limed_pink", top="tin"), m.lathe([0.9, 9.6, 1.6], [(0.6, 0), (0.6, 1.2)], "lead", 9, cap="lead")
    with m.moved(4.1, -0.3, np.pi / 2):
        l.roof(m, 8.0, 4.0, 6.2, 7.6, "tile_red", 0.1, 0.14)
    for x, p in ((-4.1, "cloth_blue"), (4.1, "cloth_red")):
        m.solid([[[x - 1.8, 2.3, 5.3], [x + 1.8, 2.3, 5.3], [x + 1.8, 2.8, 3.7], [x - 1.8, 2.8, 3.7]], [[x + 1.8, 2.25, 5.3], [x - 1.8, 2.25, 5.3], [x - 1.8, 2.75, 3.7], [x + 1.8, 2.75, 3.7]]], p)
    board(m, "caphe", 0, 2.85, 3.75, 2.8, 0.6)


def delta2(m):
    """The family house of three bays: wood behind a deep roof, and its pond with lotus."""
    m.box([0, -0.4, -1.2], [9.4, 1.5, 6.4], "quoin")
    with m.moved(0, -1.2, y=0.3):
        m.box([0, 1.4, -0.5], [8.2, 2.8, 4.4], "lime_cream"), m.face([[-3.9, 0, 1.74], [3.9, 0, 1.74], [3.9, 2.6, 1.74], [-3.9, 2.6, 1.74]], "lattice"), l.roof(m, 9.0, 6.4, 2.9, 6.1, "tile_brown", 0.4, 0.18, rim="teak", cap="quoin")
        l.hull(m, 8.2, 5.2, 2.7, 5.4, "lime_cream", low=2.0)
        for x in (-4.0, -1.4, 1.4, 4.0):
            m.tube([x, 0, 2.9], [x, 2.8, 2.9], 0.14, "teak", 6)
    m.lathe([0, -0.2, 4.0], [(1.9, 0), (1.9, 0.5), (1.6, 0.5), (1.55, 0.3)], "quoin", 14, cap="water")
    with m.only(0, 2):
        for x, z in ((-0.6, 3.6), (0.5, 4.4), (0.4, 3.3)):
            m.disc([x, 0.34, z], [0, 1, 0], 0.36, "leaves", 7)
        for x in (-3.4, 3.4):
            m.lathe([x, 0, 3.8], [(0.3, 0), (0.45, 0.4), (0.35, 0.7)], "jar", 8, cap="earth"), m.lathe([x, 0.65, 3.8], [(0.2, 0), (0.6, 0.5), (0.05, 1.2)], "leaves", 6)


def delta3(m):
    """Over the ditch on thin legs: leaves and mats, a landing with a ladder."""
    stilts(m, 5.0, 4.0, 1.7, "mat", "straw_roof", 2.2, 4.6, 0.9, "cane")
    with m.moved(3.3, 0.3, y=1.7):
        m.box([0, 0, 0], [1.7, 0.16, 4.2], "teak", bottom=True), l.hull(m, 1.6, 2.2, 1.6, 2.5, "mat", low=0), l.roof(m, 1.6, 2.2, 1.6, 2.6, "tin", 0.3, 0.1, cap=None)
    for z in (-1.6, 2.2):
        m.tube([4.0, -1.2, z], [4.0, 1.7, z], 0.12, "timber", 4)


def delta4(m):
    """The rice merchant: two halls side by side and a high gate, sacks before it."""
    for x, top, wall in ((-3.0, "tile_brown", "lime_ochre"), (3.0, "tin_green", "limed_pink")):
        with m.moved(x, -0.6, np.pi / 2):
            l.hull(m, 8.6, 5.8, 3.8, 6.3, wall), l.roof(m, 8.6, 5.8, 3.8, 6.3, top, 0.35, 0.16)
        l.window(m, FRONT, 3.7, x, 0, 2.6, 2.8, "door_wood" if x < 0 else "soot", "quoin", sill=False), l.window(m, FRONT, 3.7, x, 3.9, 1.1, 1.0, "lattice", "quoin")
        for s in (1,):
            l.window(m, LEFT if x < 0 else RIGHT, 5.9, 0, 1.2, 1.1, 1.3, "lattice", "quoin"), l.window(m, LEFT if x < 0 else RIGHT, 5.9, 2.4, 1.2, 1.1, 1.3, "lattice", "quoin")
    with m.only(0, 2):
        for k, (x, z, y) in enumerate(((1.2, 4.6, 0), (2.0, 4.7, 0), (1.6, 4.6, 0.42), (-1.6, 4.8, 0))):
            m.box([x, 0.22 + y, z], [0.8, 0.44, 0.55], "cloth_white", taper=(0.8, 0.7))
    awning(m, 3.0, 4.9, 3.6, 2.0, 2.9, "cloth_blue")


# ---- Strait of Malacca: high roofs, horns, tiles on the stair ----

def malacca1(m):
    """The house of the strait: on posts, its roof in two steps, and a stair of bright tiles that opens like a fan."""
    stilts(m, 5.8, 4.6, 1.5, "wood_teal", "palm_new", 2.5, 5.9, 0.9, "plank_white")
    with m.moved(-3.5, -0.3, y=1.3):
        l.hull(m, 2.4, 3.4, 2.0, 3.4, "teak", low=0), l.roof(m, 2.4, 3.4, 2.0, 3.5, "palm", 0.5, 0.2, rim="palm", cap=None)
    for k in range(4):
        m.box([2.0, 0.17 + 0.17 * k - 0.0, 4.55 - 0.42 * k], [2.6 - 0.28 * k, 0.5 + 0.34 * k, 0.5], "tiles", top="quoin")


def horned(m, wide, deep, eave, ridge, paint, rise=2.4, over=0.7):
    """A roof whose ridge swings up at both ends like the horns of a buffalo."""
    ks = np.linspace(-1, 1, 9)
    for s in (1, -1):
        up = lambda k: rise * abs(k) ** 2.6
        rows = np.array([[[k * (wide / 2 + over), eave - 0.25 + 0.28 * up(k), s * (deep / 2 + over * 0.8) * (1 - 0.18 * abs(k) ** 3)] for k in ks], [[k * (wide / 2 + over) * 1.05, (eave + ridge) / 2 - 0.25 + 0.55 * up(k), s * deep * 0.22] for k in ks], [[k * (wide / 2 + over) * 1.16, ridge + up(k), 0] for k in ks]])
        m.sheet(rows if s > 0 else rows[:, ::-1], paint, crease=60), m.sheet((rows - [0, 0.16, 0])[:, ::-1] if s > 0 else rows - [0, 0.16, 0], "timber", crease=60)
    for s in (-1, 1):
        m.solid([[[s * wide / 2, eave - 0.3, deep / 2], [s * wide / 2, eave - 0.3, -deep / 2], [s * (wide / 2 + over) * 1.1, ridge + rise * 0.82, 0]][::s]], "mat")


def malacca2(m):
    """The long house with horns, as across the strait."""
    m.box([0, 1.5, 0.2], [7.0, 0.2, 4.6], "teak", bottom=True)
    for x in (-3.0, 0, 3.0):
        for z in (-1.6, 2.0):
            m.tube([x, -1.2, z], [x, 1.5, z], 0.16, "timber", 5)
    m.box([0, 2.75, 0], [6.6, 2.4, 3.8], "teak", taper=(1.05, 1.0)), horned(m, 6.4, 3.8, 3.9, 5.6, "palm")
    l.window(m, FRONT, 1.92, 0, 1.6, 1.1, 2.0, "door_red", "plank_white", sill=False)
    for x in (-2.0, 2.0):
        l.window(m, FRONT, 1.92, x, 2.3, 1.0, 1.0, "lattice", "plank_white"), l.window(m, BACK, 1.92, x, 2.3, 1.0, 1.0, "lattice", "plank_white")
    for k in range(4):
        m.box([0, 0.2 + 0.36 * k, 3.9 - 0.4 * k], [1.3, 0.1, 0.36], "teak", bottom=True)


def malacca3(m):
    """The shop: two floors, a covered walk before it, green shutters above."""
    m.box([0, 2.1, -0.6], [6.8, 5.8, 5.4], "lime_cream"), m.box([0, 3.95, 2.6], [6.8, 2.1, 1.4], "lime_cream", bottom=True)
    for x in (-3.15, 3.15):
        m.box([x, 1.1, 3.05], [0.5, 3.8, 0.5], "quoin")
    l.roof(m, 6.8, 6.6, 5.5, 7.4, "tile_red", 0.35, 0.16, cap="quoin"), l.hull(m, 6.8, 6.6, 5.5, 7.4, "lime_cream", low=5.0)
    for x in (-2.0, 0, 2.0):
        l.window(m, FRONT, 3.3, x, 3.6, 0.95, 1.6, "pane_green", None, "plank_green", False)
    m.face([[-3.0, 0, 2.13], [3.0, 0, 2.13], [3.0, 2.6, 2.13], [-3.0, 2.6, 2.13]], "door_wood"), board(m, "runcit", 0, 3.08, 3.3, 4.6, 0.62)
    l.window(m, BACK, 3.3, 1.4, 3.4, 0.9, 1.3, "pane_green"), l.window(m, LEFT, 3.4, 0, 3.6, 0.9, 1.3, "pane_green"), l.window(m, RIGHT, 3.4, 0, 3.6, 0.9, 1.3, "pane_green")
    with m.only(0, 2):
        for x, p in ((-2.0, "apples"), (-0.9, "leaves"), (1.9, "hay")):
            m.box([x, 0.4, 3.0], [0.9, 0.7, 0.7], "wicker", top=p)


def malacca4(m):
    """A fisher's house over the water line: blue boards, tin, a long landing with its nets."""
    stilts(m, 6.4, 3.8, 1.3, "wood_blue", "tin_blue", 2.4, 3.9, 0.5, "silver")
    m.box([-2.0, 1.3, 4.3], [2.2, 0.16, 2.6], "silver", bottom=True)
    for x in (-2.9, -1.1):
        m.tube([x, -1.2, 5.3], [x, 2.5, 5.3], 0.1, "timber", 4)
    m.tube([-3.1, 2.4, 5.3], [-0.9, 2.4, 5.3], 0.06, "timber", 4), m.box([-2.0, 1.75, 5.3], [1.7, 1.3, 0.12], "net_green", bottom=True)


# ---- Coral Isles: roofs like hats ----

def coral1(m):
    """The rice barn: a roof like a horseshoe on four round posts, and a floor where one sits in the shade."""
    for x in (-2.3, 2.3):
        for z in (-1.5, 1.5):
            m.tube([x, -0.8, z], [x, 2.3, z], 0.2, "teak", 7), m.disc([x, 2.0, z], [0, 1, 0], 0.5, "teak", 10)
    m.box([0, 0.75, 0], [5.4, 0.18, 4.0], "teak", bottom=True), m.box([0, 2.35, 0], [5.6, 0.2, 4.0], "teak", bottom=True)
    arc = [[2.5, 2.1], [2.55, 3.2], [2.1, 4.6], [1.2, 5.9], [0, 6.5], [-1.2, 5.9], [-2.1, 4.6], [-2.55, 3.2], [-2.5, 2.1]]
    m.sheet(np.array([[[3.6, y, z] for z, y in arc], [[-3.6, y, z] for z, y in arc]]), "straw_roof", crease=60)
    for s in (1, -1):
        m.face([[s * 3.1, y, z * 0.95] for z, y in (arc if s < 0 else arc[::-1])][:: 1], "mat"), l.window(m, RIGHT if s > 0 else LEFT, 3.1, 0, 3.6, 0.8, 0.9, "door_wood", "timber")
    m.box([0, 0.88, 0], [3.4, 0.08, 2.4], "mat")


def coral2(m):
    """The house with the high hat: a wide low roof and a steep one that rises out of it."""
    m.box([0, 0.7, 0], [7.4, 0.2, 6.4], "cane", bottom=True)
    for x in (-3.3, 0, 3.3):
        for z in (-2.8, 2.8):
            m.tube([x, -1.0, z], [x, 2.4, z], 0.15, "timber", 5)
    m.box([0, 1.7, 0], [5.6, 2.0, 4.6], "mat")
    low, mid, top = [[-4.3, 2.0, 3.8], [4.3, 2.0, 3.8], [4.3, 2.0, -3.8], [-4.3, 2.0, -3.8]], [[-1.7, 4.3, 1.4], [1.7, 4.3, 1.4], [1.7, 4.3, -1.4], [-1.7, 4.3, -1.4]], [[-1.0, 9.0, 0.35], [1.0, 9.0, 0.35], [1.0, 9.0, -0.35], [-1.0, 9.0, -0.35]]
    for a, b, p in ((low, mid, "palm"), (mid, top, "straw_roof")):
        m.solid([[a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]] for k in range(4)], p)
    m.solid([[[x, y - 0.3, z], [u, v - 0.3, w], [u, v, w], [x, y, z]] for (x, y, z), (u, v, w) in zip(low, low[1:] + low[:1])], "palm"), m.box([0, 9.1, 0], [2.3, 0.3, 0.8], "timber")
    l.door(m, FRONT, 2.3, 0, "door_wood", 1.1, 1.7, None, 0) if False else l.window(m, FRONT, 2.3, 0, 0.8, 1.1, 1.5, "soot", "timber", sill=False)
    for k in range(2):
        m.box([0, 0.15 + 0.3 * k, 3.9 - 0.35 * k], [1.5, 0.1, 0.4], "cane", bottom=True)


def coral3(m):
    """The shop: walls of coral lime, a deep veranda, a roof of old tin. Coconuts before it."""
    m.box([0, 1.0, -0.8], [7.0, 4.2, 4.6], "lime_white"), m.box([0, 0.0, 0.4], [7.6, 0.8, 7.0], "quoin")
    l.hip(m, 7.0, 6.9, 3.0, 5.4, "sheet_rust", 0.4, 0.7) 
    for x in (-3.3, -1.1, 1.1, 3.3):
        m.box([x, 1.6, 3.2], [0.16, 2.8, 0.16], "wood_teal")
    l.door(m, FRONT, 1.5, 0, "wood_teal", 1.3, 2.3, "wood_teal", 0), board(m, "toko", 0, 2.7, 3.3, 3.8, 0.6)
    for x in (-2.3, 2.3):
        l.window(m, FRONT, 1.5, x, 1.0, 1.1, 1.3, "lattice", "wood_teal", "wood_teal"), l.window(m, BACK, 3.1, x, 1.0, 1.0, 1.2, "lattice", "wood_teal")
    l.window(m, LEFT, 3.5, 0.8, 1.0, 1.0, 1.2, "lattice", "wood_teal"), l.window(m, RIGHT, 3.5, -0.8, 1.0, 1.0, 1.2, "lattice", "wood_teal")
    with m.only(0, 2):
        m.lathe([2.7, 0.4, 4.3], [(0.8, -0.4), (0.5, 0.1), (0.02, 0.4)], "jar", 7)


def coral4(m):
    """A boat builder's roof: open on all sides, a hull on its blocks under it."""
    for x in (-3.4, 0, 3.4):
        for z in (-2.3, 2.3):
            m.tube([x, -0.8, z], [x, 2.7, z], 0.14, "timber", 5)
    l.roof(m, 7.4, 5.2, 2.7, 5.0, "palm", 0.7, 0.26, rim="palm", cap=None)
    rows = np.array([[[3.0 * k, 0.5 + 0.9 * b + 0.5 * abs(k) ** 3, 0.95 * a * (1 - abs(k) ** 2.4)] for a, b in ((-1, 1), (-0.8, 0.35), (0, 0), (0.8, 0.35), (1, 1))] for k in np.linspace(-1, 1, 7)])
    m.sheet(rows[::-1], "boat_warm", crease=60), m.sheet((rows * [0.95, 1, 0.86] + [0, 0.1, 0]), "teak", crease=60)
    for x in (-1.5, 1.5):
        m.box([x, 0.2, 0], [0.3, 0.7, 1.4], "timber")
    m.box([-3.0, 0.3, 3.4], [2.2, 0.5, 0.9], "plank")


# ---- Nile Delta: earth, straw on the roofs, doves above ----

def straw_stack(m, x, y, z, wide, deep, high=0.9):
    """Cane and straw that lie dry on the roof."""
    m.box([x, y + high / 2, z], [wide, high, deep], "reeds_dry", taper=(0.86, 0.8), bevel=0.06)


def nile1(m):
    """Brick of river mud, two floors, straw on the one roof and a tower for doves on the other."""
    block(m, -1.6, -0.4, 5.6, 7.4, 6.0, "clay", 0.45, "clay_pale"), block(m, 2.9, 0.2, 3.6, 6.4, 3.3, "nile_white", 0.4, "limed")
    straw_stack(m, -2.2, 6.0, -1.4, 3.6, 4.0, 1.1), m.box([-1.8, 6.1, 2.0], [3.6, 0.22, 1.6], "corn")
    m.lathe([3.2, 3.3, -1.5], [(1.15, 0), (1.05, 1.6), (0.72, 3.4), (0.2, 4.6), (0.02, 4.8)], "clay_pale", 10)
    with m.only(0, 2):
        for y, r in ((4.3, 1.1), (5.3, 0.92), (6.2, 0.74)):
            for a in np.linspace(0, 2 * np.pi, 5)[:-1] + y:
                m.tube([3.2 + r * 0.9 * np.cos(a), y, -1.5 + r * 0.9 * np.sin(a)], [3.2 + (r + 0.4) * np.cos(a), y, -1.5 + (r + 0.4) * np.sin(a)], 0.045, "timber", 3)
    with m.moved(-1.6, -0.4):
        l.door(m, FRONT, 3.66, -0.5, "door_blue", 1.2, 2.2, None, 0), slits(m, FRONT, 3.6, (-1.5, 0.2, 1.7), 3.8, "pane_green", 0.75, 1.3), slits(m, LEFT, 2.76, (-2.0, 0.6), 3.8), slits(m, BACK, 3.6, (-1.3, 1.4), 3.8)
    slits(m, FRONT, 3.36, (2.9,), 1.3, "pane_green"), slits(m, RIGHT, 4.66, (-1.2, 1.2), 1.5)
    m.box([-4.0, 0.35, 4.2], [2.2, 0.5, 0.8], "clay"), awning(m, 2.9, 2.0, 2.6, 1.8, 5.3, "mat")


def nile2(m):
    """Two houses of one family with a painted wall between them, vaults over the cool rooms."""
    for x, front in ((-3.6, "limed_blue"), (3.4, "limed_pink")):
        block(m, x, -1.2, 5.6, 6.0, 3.5, front, 0.35, "clay_pale")
    for x, r in ((-3.6, 1.9), (3.4, 1.9)):
        arc = np.linspace(0, np.pi, 8)
        m.sheet(np.array([[[x + r * np.cos(a), 3.5 + r * 0.72 * np.sin(a), 0.9] for a in arc], [[x + r * np.cos(a), 3.5 + r * 0.72 * np.sin(a), -3.9] for a in arc]])[:, ::-1], "limed" if x < 0 else "clay_pale", crease=60)
        for z, s in ((0.9, 1), (-3.9, -1)):
            m.face([[x + r * np.cos(a), 3.5 + r * 0.72 * np.sin(a), z] for a in (arc if s > 0 else arc[::-1])], "limed")
        l.door(m, FRONT, 1.82, x, "door_green" if x < 0 else "door_blue", 1.2, 2.1, "limed", 0), slits(m, FRONT, 1.78, (x - 1.8, x + 1.8), 1.3, "pane_green", 0.7, 0.9)
    m.box([-0.1, 0.6, 1.4], [1.6, 3.2, 0.4], "nile_white"), m.box([-3.6, 0.3, 2.4], [4.4, 0.5, 0.8], "limed"), m.box([3.4, 0.3, 2.4], [4.4, 0.5, 0.8], "limed")
    with m.only(0, 2):
        for x in (-6.0, 1.0, 6.0):
            m.lathe([x, 0, 2.6], [(0.2, 0), (0.38, 0.35), (0.3, 0.7), (0.16, 0.85)], "jar", 7, cap="soot")
    straw_stack(m, 5.3, 3.5, -2.9, 1.3, 2.2, 0.7)


def nile3(m):
    """A farm around its yard: a gate of palm wood, vines over the table, the oven in the corner."""
    block(m, -3.2, -3.0, 5.4, 5.0, 5.9, "limed_ochre", 0.4, "clay_pale"), block(m, 2.6, -3.6, 6.0, 3.8, 3.2, "limed", 0.35, "clay_pale"), block(m, 4.1, 1.0, 3.0, 5.2, 2.7, "clay", 0.3)
    straw_stack(m, 2.6, 3.2, -3.7, 5.0, 2.6, 1.0), m.box([4.1, 2.8, 1.0], [2.1, 0.24, 3.9], "corn")
    for x, w in ((-4.0, 3.6), (2.8, 5.4)):
        m.box([x, 0.5, 4.7], [w, 3.4, 0.45], "clay")
    m.box([-5.6, 0.5, 2.1], [0.45, 3.4, 5.4], "clay"), m.box([-1.0, 2.35, 4.7], [3.0, 0.35, 0.6], "timber"), m.face([[-2.2, -0.1, 4.6], [0.1, -0.1, 4.6], [0.1, 2.2, 4.6], [-2.2, 2.2, 4.6]], "door_blue")
    awning(m, -3.4, 1.6, 3.2, 2.6, 2.6, "leaves"), m.lathe([1.0, -0.1, 1.2], [(0.95, 0), (0.95, 0.6), (0.62, 1.2), (0.05, 1.45)], "clay_pale", 10)
    with m.moved(-3.2, -3.0):
        l.door(m, FRONT, 2.5, 0.6, "door_green", 1.1, 2.1, None, 0), slits(m, FRONT, 2.42, (-1.2, 1.2), 3.7, "pane_green"), slits(m, LEFT, 2.62, (0,), 3.7, "pane_green"), slits(m, BACK, 2.42, (-1.0, 1.0), 3.6)


def nile4(m):
    """Bread and groceries: two shops with awnings under the rooms of their families, washing and a dish of doves' grain on the roof."""
    block(m, 0, -1.0, 11.6, 6.8, 6.4, "limed", 0.6, "limed"), m.box([-4.6, 6.5, 0.9], [1.8, 0.22, 2.2], "corn")
    for x, sign, cloth in ((-2.9, "khubz", "awning_sand"), (2.9, "baqala", "awning_green")):
        m.face([[x - 2.2, 0, 2.5], [x + 2.2, 0, 2.5], [x + 2.2, 2.5, 2.5], [x - 2.2, 2.5, 2.5]], "soot"), board(m, sign, x, 3.45, 2.42, 3.4, 0.95)
        m.solid([[[x - 2.6, 2.15, 4.7], [x + 2.6, 2.15, 4.7], [x + 2.6, 2.85, 2.5], [x - 2.6, 2.85, 2.5]], [[x + 2.6, 2.1, 4.7], [x - 2.6, 2.1, 4.7], [x - 2.6, 2.8, 2.5], [x + 2.6, 2.8, 2.5]]], cloth)
        for k in (-1.4, 1.4):
            l.window(m, FRONT, 2.36, x + k, 4.3, 0.9, 1.4, "pane_green", None, "plank_green", False)
        m.box([x, 0.45, 3.1], [3.6, 0.9, 0.8], "plank", top="bread" if x < 0 else "apples"), l.window(m, BACK, 4.4, x, 3.9, 0.9, 1.4, "pane_green", None, sill=False)
    straw_stack(m, 3.8, 6.4, -2.4, 2.6, 3.0, 0.8), awning(m, -3.0, -1.4, 3.6, 3.0, 8.6, "mat"), m.lathe([0.6, 6.4, -2.6], [(0.7, 0), (0.7, 1.3)], "lead", 9, cap="lead")
    for s in (LEFT, RIGHT):
        l.window(m, s, 5.72, -0.6, 4.0, 0.9, 1.4, "pane_green", None, sill=False)


l.teach(corn=l.heap(((0.86, 0.56, 0.16), (0.94, 0.74, 0.30)), 0.2), limed_ochre=_earth((0.88, 0.70, 0.44)), awning_sand=l.stripes((0.70, 0.55, 0.36), (0.84, 0.80, 0.70), 0.5), awning_green=l.stripes((0.36, 0.46, 0.36), (0.84, 0.80, 0.70), 0.5), bread=l.heap(((0.66, 0.47, 0.26), (0.80, 0.63, 0.40)), 0.3))


# ---- Sunken Harbour: red roofs over pale stone, and what was there before ----

def arches(m, side, off, x, y, wide=2.9, high=2.3, paint="pane_green"):
    """Three pointed windows side by side, as the large room has them."""
    for k in (-1, 0, 1):
        a, w = x + k * wide / 3, wide / 3 - 0.16
        with m.moved(angle=side):
            m.face([[a - w / 2, y, off + 0.04], [a + w / 2, y, off + 0.04], [a + w / 2, y + high * 0.7, off + 0.04], [a + w * 0.3, y + high * 0.92, off + 0.04], [a, y + high, off + 0.04], [a - w * 0.3, y + high * 0.92, off + 0.04], [a - w / 2, y + high * 0.7, off + 0.04]], paint)
    with m.moved(angle=side), m.only(0, 2):
        m.box([x, y - 0.1, off + 0.12], [wide + 0.3, 0.16, 0.3], "quoin")


def sunken1(m):
    """The house with the middle room: three arches to the sea and a red roof to all sides."""
    m.box([0, 2.2, 0], [8.6, 7.2, 8.0], "old_stone"), l.hip(m, 8.6, 8.0, 5.8, 8.3, "tile_red", 0.45, 0.85, cap="quoin")
    arches(m, FRONT, 4.0, 0, 3.0), arches(m, BACK, 4.0, 0, 3.0), m.box([0, 2.8, 4.5], [3.8, 0.18, 1.1], "quoin", bottom=True), m.box([0, 3.35, 5.0], [3.8, 0.85, 0.07], "lattice", bottom=True)
    l.door(m, FRONT, 4.0, 0, "door_blue", 1.4, 2.3, "quoin", 1)
    for x in (-3.0, 3.0):
        for y in (0.8, 3.3):
            l.window(m, FRONT, 4.0, x, y, 0.9, 1.5, "pane_green", "quoin", "plank_blue"), l.window(m, BACK, 4.0, x, y, 0.9, 1.5, "pane_green", "quoin")
    for s in (LEFT, RIGHT):
        for x in (-1.9, 1.9):
            l.window(m, s, 4.3, x, 3.3, 0.9, 1.5, "pane_green", "quoin", "plank_blue")


def sunken2(m):
    """The fish market: four vaults in a row, open to the street."""
    m.box([0, 1.5, -0.4], [12.4, 5.8, 7.0], "old_stone", top="limed")
    for x in (-4.5, -1.5, 1.5, 4.5):
        m.face([[x - 1.15, 0, 3.14], [x + 1.15, 0, 3.14], [x + 1.15, 1.9, 3.14], [x + 0.75, 2.75, 3.14], [x, 3.1, 3.14], [x - 0.75, 2.75, 3.14], [x - 1.15, 1.9, 3.14]], "soot")
        arc = np.linspace(0, np.pi, 7)
        m.sheet(np.array([[[x + 1.4 * np.cos(a), 4.35 + 1.15 * np.sin(a), 2.9] for a in arc], [[x + 1.4 * np.cos(a), 4.35 + 1.15 * np.sin(a), -3.7] for a in arc]])[:, ::-1], "limed", crease=60)
        m.face([[x + 1.4 * np.cos(a), 4.35 + 1.15 * np.sin(a), 2.9] for a in arc], "old_stone"), m.face([[x + 1.4 * np.cos(a), 4.35 + 1.15 * np.sin(a), -3.7] for a in arc[::-1]], "old_stone")
        with m.only(0, 2):
            m.box([x, 0.45, 3.7], [1.9, 0.8, 0.9], "plank", top="fish")
        l.window(m, BACK, 3.9, -x, 1.6, 0.9, 1.1, "lattice", "quoin")
    board(m, "samak", 0, 3.72, 3.14, 4.6, 0.9)
    m.solid([[[-6.2, 2.5, 5.0], [-3.0, 2.5, 5.0], [-3.0, 3.1, 3.1], [-6.2, 3.1, 3.1]], [[-3.0, 2.45, 5.0], [-6.2, 2.45, 5.0], [-6.2, 3.05, 3.1], [-3.0, 3.05, 3.1]]], "cloth_blue")


def sunken3(m):
    """Somebody has built his rooms between the columns of an old hall."""
    block(m, -1.8, -1.6, 7.6, 7.0, 4.6, "limed", 0.4, "clay_pale"), block(m, 3.9, -2.6, 3.6, 5.0, 3.1, "limed_pink", 0.3, "clay_pale")
    for x, h in ((-5.4, 6.6), (-3.1, 6.6), (-0.8, 6.6), (1.5, 6.6), (3.8, 5.2)):
        m.lathe([x, -0.6, 2.4], [(0.72, 0), (0.72, 0.5), (0.52, 0.7), (0.46, h - 0.6), (0.7, h - 0.2), (0.7, h)], "coral_stone", 10, cap="coral_stone")
    m.box([-3.2, 6.35, 2.4], [6.4, 0.75, 1.1], "coral_stone", bottom=True), m.lathe([4.6, 0.25, 4.6], [(0.5, -0.5), (0.5, 0.5)], "coral_stone", 9, cap="coral_stone")
    with m.moved(-1.8, -1.6):
        l.door(m, FRONT, 3.5, 0.2, "door_blue", 1.1, 2.1, "limed_blue", 0), slits(m, FRONT, 3.42, (-2.3, 2.3), 1.4, "pane_green"), slits(m, LEFT, 3.72, (-1.6, 1.4), 1.6, "pane_green"), slits(m, BACK, 3.42, (-1.8, 1.8), 1.6, "pane_green")
    awning(m, 4.0, 1.4, 3.2, 2.6, 2.7, "cloth_white"), m.box([4.0, 0.25, 1.4], [2.2, 0.5, 1.4], "carpet"), m.box([-4.6, 5.3, -2.6], [1.8, 1.4, 2.2], "limed", top="clay_pale")


def sunken4(m):
    """White steps of roofs down a slope, blue doors, a stair outside."""
    block(m, -1.6, -1.6, 5.4, 5.4, 6.2, "limed", 0.35, "limed"), block(m, 2.5, -1.4, 3.6, 5.6, 4.1, "limed", 0.3, "limed"), block(m, -0.2, 2.6, 7.8, 3.4, 3.0, "limed", 0.3, "limed")
    for k in range(6):
        m.box([4.5, 2.9 - 0.5 * k - 1.0, 1.9 + 0.5 * k], [1.0, 2.2, 0.5], "limed")
    dome(m, -1.6, 6.2, -1.6, 1.7, "limed_blue", 0.9)
    l.door(m, FRONT, 4.3, -2.0, "door_blue", 1.1, 2.1, "limed_blue", 1), slits(m, FRONT, 4.24, (0.4, 2.2), 1.2, "pane_green"), l.window(m, FRONT, 1.05, -1.6, 3.5, 1.0, 1.9, "door_blue", "limed_blue", sill=False), slits(m, LEFT, 4.24, (-1.4, 1.6), 1.4, "pane_green"), slits(m, BACK, 4.22, (-2.4, 1.6), 2.0, "pane_green")
    awning(m, 1.8, 2.6, 3.2, 2.2, 5.1, "mat")
    with m.only(0, 2):
        for x in (-3.4, -0.6):
            m.lathe([x, 0, 4.9], [(0.3, 0), (0.42, 0.5)], "jar", 7, cap="earth"), m.lathe([x, 0.5, 4.9], [(0.15, 0), (0.5, 0.45), (0.04, 1.0)], "blossom", 6)


# ---- Salt Coast: towers that catch the wind ----

def teeth(m, x, z, wide, deep, y, paint):
    """A row of small steps on the edge of a roof."""
    with m.only(0, 2):
        for a in np.arange(-wide / 2 + 0.4, wide / 2, 1.3):
            m.box([x + a, y + 0.2, z + deep / 2 - 0.15], [0.6, 0.45, 0.26], paint)


def salt1(m):
    """The house with the tower that catches the wind."""
    block(m, 0, 0.2, 8.4, 7.6, 3.8, "coral_stone", 0.5), block(m, -2.2, -1.5, 3.8, 3.8, 6.0, "limed", 0.4)
    teeth(m, 0, 0.2, 8.4, 7.6, 4.3, "coral_stone")
    x, z = 2.4, -1.8
    m.box([x, 6.4, z], [2.5, 6.4, 2.5], "limed", top="clay_pale"), m.box([x, 9.7, z], [2.8, 0.3, 2.8], "limed"), m.box([x, 6.6, z], [2.7, 0.2, 2.7], "quoin")
    with m.moved(x, z):
        for s in SIDES:
            for k in (-0.62, 0.62):
                l.window(m, s, 1.25, k, 7.0, 0.9, 2.3, "soot", None, sill=False)
    l.door(m, FRONT, 4.05, -0.6, "door_wood", 1.5, 2.4, "quoin", 1), slits(m, FRONT, 4.0, (-2.9, 1.7, 3.1), 1.4, "lattice", 0.8, 1.5), slits(m, LEFT, 4.14, (-1.6, 1.8), 1.4), slits(m, RIGHT, 4.14, (-1.6, 1.8), 1.4), slits(m, BACK, 3.6, (-2.2, 2.2), 1.5)
    with m.only(0, 2):
        for k in (-0.9, 0.9):
            for h in (5.0, 5.9):
                m.tube([x + k, h, z - 1.7], [x + k, h, z + 1.7], 0.06, "timber", 4)


def salt2(m):
    """The merchant's house: white, with bays of carved wood over three floors."""
    block(m, 0, -0.6, 11.6, 7.4, 8.2, "limed", 0.7, "clay_pale"), teeth(m, 0, -0.6, 11.6, 7.4, 8.9, "limed")
    for x, lows in ((-3.8, (2.9, 5.6)), (0, (5.6,)), (3.8, (2.9, 5.6))):
        for y in lows:
            m.box([x, y + 1.05, 3.5], [2.3, 2.1, 1.3], "teak", bottom=True), m.face([[x - 1.0, y + 0.3, 4.17], [x + 1.0, y + 0.3, 4.17], [x + 1.0, y + 1.8, 4.17], [x - 1.0, y + 1.8, 4.17]], "lattice")
    l.door(m, FRONT, 3.12, 0, "door_wood", 2.0, 3.0, "quoin", 1)
    for x in (-3.8, 3.8):
        l.window(m, FRONT, 3.1, x, 0.6, 1.3, 1.6, "lattice", "quoin")
    for x in (-3.6, 0, 3.6):
        for y in (1.4, 4.6):
            l.window(m, BACK, 4.3, x, y, 1.0, 1.5, "lattice", "quoin")
    for s in (LEFT, RIGHT):
        l.window(m, s, 5.72, 0.6, 4.6, 1.1, 1.5, "lattice", "quoin"), l.window(m, s, 5.72, 0.6, 1.4, 1.1, 1.5, "lattice", "quoin")
    m.box([3.0, 9.0, -2.2], [3.6, 1.8, 2.6], "limed", top="clay_pale"), awning(m, -2.8, -1.2, 4.0, 3.0, 10.4, "mat")


def salt3(m):
    """Huts of palm fronds behind a fence of them: one to sleep in, one open to the wind, boats' gear between."""
    for x, z, w, d, a in ((-2.6, -2.6, 6.0, 4.0, 0.0), (3.4, -1.0, 4.6, 3.6, np.pi / 2)):
        with m.moved(x, z, a):
            l.hull(m, w, d, 2.3, 3.9, "frond"), l.roof(m, w, d, 2.3, 3.9, "palm_new", 0.35, 0.22, rim="palm_new", cap=None)
            l.window(m, FRONT, d / 2, 0, 0, 1.1, 1.9, "soot" if a else "door_wood", "timber", sill=False)
    for x, z, w, d in ((-3.6, 4.6, 4.2, 0.1), (3.4, 4.6, 4.6, 0.1), (-5.7, 1.6, 0.1, 6.0), (5.7, 3.0, 0.1, 3.4)):
        m.box([x, 0.6, z], [w, 2.2, d], "frond")
    awning(m, -2.6, 1.6, 4.4, 2.8, 2.4, "palm_new"), m.box([-2.6, 0.3, 1.6], [3.2, 0.3, 1.8], "carpet")
    with m.only(0, 2):
        for x, z in ((2.4, 3.2), (3.2, 3.4), (2.8, 2.5)):
            m.lathe([x, 0, z], [(0.2, 0), (0.4, 0.4), (0.3, 0.8), (0.16, 0.95)], "jar", 7, cap="soot")


def salt4(m):
    """Dates and coffee: a low house with round corners and a tower like a drum at one of them."""
    block(m, 0.6, -0.4, 8.0, 7.0, 3.6, "clay_pale", 0.5), m.lathe([-3.2, -1.2, 2.4], [(1.9, 0), (1.65, 7.0), (1.8, 7.1), (1.8, 7.5)], "clay_pale", 14, cap="clay"), teeth(m, 0.6, -0.4, 8.0, 7.0, 4.1, "clay_pale")
    with m.only(0, 2):
        for a in np.linspace(-0.6, 2.2, 4):
            m.box([-3.2 + 1.72 * np.sin(a), 4.9, 2.4 + 1.72 * np.cos(a)], [0.34, 0.7, 0.34], "soot")
    l.door(m, FRONT, 3.1, 1.0, "door_wood", 1.4, 2.2, "quoin", 0), slits(m, FRONT, 3.06, (3.2,), 1.2, "lattice", 1.0, 1.2), board(m, "tamr", 1.2, 3.0, 3.1, 3.6, 0.85)
    awning(m, 1.8, 4.6, 4.8, 2.2, 2.5, "tent"), slits(m, RIGHT, 4.56, (-1.6, 1.6), 1.3), slits(m, BACK, 3.86, (-2.2, 1.4), 1.3)
    m.box([2.6, 0.25, 4.7], [2.6, 0.45, 0.9], "carpet")


COASTS = {"bay": (bay1, bay2, bay3, bay4), "storm": (storm1, storm2, storm3, storm4), "wadden": (wadden1, wadden2, wadden3, wadden4), "fjord": (fjord1, fjord2, fjord3, fjord4), "ember": (ember1, ember2, ember3, ember4),
          "estuary": (estuary1, estuary2, estuary3, estuary4), "white": (white1, white2, white3, white4), "delta": (delta1, delta2, delta3, delta4), "malacca": (malacca1, malacca2, malacca3, malacca4), "coral": (coral1, coral2, coral3, coral4),
          "nile": (nile1, nile2, nile3, nile4), "sunken": (sunken1, sunken2, sunken3, sunken4), "salt": (salt1, salt2, salt3, salt4)}


def village(coast, seed):
    def make():
        m = Land(1536, seed)
        m.cell, m.row = 24.0, 2
        m.sharper = {f"say_{name}": 2.6 for name in SIGNS}
        for n, how in enumerate(COASTS[coast]):
            m.next(f"{coast}{n + 1}"), how(m)
        return m
    return make


MODELS = {f"land-home-{coast}": (village(coast, 530 + n), "scenery") for n, coast in enumerate(COASTS)}
