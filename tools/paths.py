#!/usr/bin/env python3
"""Draws what `SpeedTest -- characters ... paths=FOLDER` wrote: a map for each commander, with the ways of everybody who fought for them.
  tools/paths.py PICTURE.jpg FOLDER [usa,iran,...]
All matches of a commander that are in the folder come onto one map. Take only even numbers of matches, or only odd ones, so that all begin at the same end.
Yellow: wheels and tracks. White: on foot. Light blue: hovercraft. Blue: ships. Pink: aircraft. Red squares: their buildings, blue squares: the enemy's.
UNTIL=1200 (second of the match at which it ends), SIZE=380 (width of a map). It needs Pillow."""
import glob, os, sys
from collections import defaultdict
from PIL import Image, ImageDraw, ImageFont

COLOURS = {'Land': (255, 214, 90), 'Foot': (255, 255, 255), 'Hover': (90, 235, 235), 'Ship': (70, 130, 255), 'Air': (255, 110, 200)}
ORDER = 'usa,france,germany,pakistan,ukraine,russia,china,egypt,north-korea,iran'
UNTIL, SIZE, FINE = int(os.environ.get('UNTIL', '1200')), int(os.environ.get('SIZE', '380')), 2


def draw(files):
    lines = [(n, line.split()) for n, name in enumerate(files) for line in open(name)]
    wide, high, cell = map(int, lines[0][1][1:4])
    ground = [list(map(int, words[1:])) for n, words in lines if words[0] == 'g' and n == 0]
    picture = Image.new('RGB', (len(ground[0]), len(ground)))
    # Always water, dry at low water, always dry.
    picture.putdata([(24, 44, 66) if height < 0 else (70, 82, 82) if height < 30 else (58, 76, 54) for row in ground for height in row])
    picture = picture.resize((SIZE * FINE, SIZE * FINE * high // wide), Image.BILINEAR)
    brush, scale = ImageDraw.Draw(picture, 'RGBA'), SIZE * FINE / (wide * cell)
    ways, buildings = defaultdict(list), {}
    for match, words in lines:
        if words[0] not in 'ub' or int(words[1]) > UNTIL:
            continue
        x, y = int(words[3]) * scale, int(words[4]) * scale
        if words[0] == 'u':
            ways[match, words[2]].append((int(words[1]), x, y, words[6]))
        elif match == 0:
            buildings[words[2]] = (x, y, words[5] == '1')
    for way in ways.values():
        for (then, x, y, _), (now, to_x, to_y, kind) in zip(way, way[1:]):
            if now - then <= 2 and abs(x - to_x) + abs(y - to_y) < 60 * scale:
                brush.line((x, y, to_x, to_y), fill=COLOURS[kind] + (150 // len(files) + 30,), width=2 * FINE)
    for x, y, own in buildings.values():
        half = 3 * FINE
        brush.rectangle((x - half, y - half, x + half, y + half), fill=(235, 70, 50) if own else (70, 150, 255), outline=(0, 0, 0))
    return picture.resize((SIZE, picture.height // FINE), Image.LANCZOS)


if __name__ == '__main__':
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    who = (sys.argv[3] if len(sys.argv) > 3 else ORDER).split(',')
    maps = [(c, draw(sorted(glob.glob(f'{sys.argv[2]}/{c}-with-*.txt')))) for c in who]
    row, columns = maps[0][1].height + 22, min(5, len(maps))
    sheet = Image.new('RGB', (columns * SIZE, -(-len(maps) // columns) * row), (12, 16, 22))
    brush, font = ImageDraw.Draw(sheet), ImageFont.load_default(15)
    for n, (country, picture) in enumerate(maps):
        x, y = n % columns * SIZE, n // columns * row
        sheet.paste(picture, (x, y + 22))
        brush.text((x + 6, y + 2), country.replace('-', ' ').upper(), font=font, fill='white')
    sheet.save(sys.argv[1], quality=88)
