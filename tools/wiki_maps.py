#!/usr/bin/env python3
"""Pictures of the coasts for the wiki: each from above at low and at high water, painted like the card of a map in the game (game/MapCard.cs).

    python3 tools/wiki_maps.py [ID ...]

Writes wiki/images/coast-ID-low.webp and coast-ID-high.webp, with the start places, the vents and the forts of data/maps/ID.json."""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "wiki/images"
COASTS = ["storm-coast", "salt-coast", "great-delta", "fjords", "coral", "estuary", "ember", "sunken"]
WIDE = 1200


def colour(text):
    return np.array([int(text[n:n + 2], 16) for n in (0, 2, 4)], float)


FOAM, WADE, SAIL, DEEP = map(colour, ("d5ebe6", "6fb3ae", "1f6f8a", "0c2f4c"))


def painted(name, level):
    both = np.asarray(Image.open(ROOT / f"game/maps/{name}.card").convert("RGB"), float)
    high = both.shape[0] // 3  # the land above, then its heights, then where the sea freezes
    land, height, frost = both[:high].copy(), both[high:2 * high, :, 0], both[2 * high:3 * high, :, 0]
    depth = level - (height / 16 - 8)
    far = np.clip((depth - 1.2) / 4, 0, 1)[..., None]
    water = np.where((depth < 0.1)[..., None], (FOAM + land) / 2, np.where((depth < 1.2)[..., None], WADE * 0.65 + land * 0.35, SAIL + (DEEP - SAIL) * far))
    if level < 0.5:
        water = np.where((frost > 127)[..., None], np.array([188, 208, 219.0]), water)
    return Image.fromarray(np.where((depth > 0)[..., None], water, land).round().astype("uint8"))


def main():
    letters = ImageFont.truetype(str(ROOT / "game/fonts/BarlowCondensed-Bold.ttf"), 66)
    for name in sys.argv[1:] or COASTS:
        plan = json.loads((ROOT / f"data/maps/{name}.json").read_text(encoding="utf8"))
        for level, word in ((0, "low"), (3, "high")):
            picture = painted(name, level)
            points = WIDE * 2 / picture.width  # drawn twice as large, so that the signs have smooth edges
            scale = points / 2000  # places are in mm, a point of the card is 2 m
            picture = picture.resize((WIDE * 2, round(picture.height * points)), Image.LANCZOS)
            draw = ImageDraw.Draw(picture)
            at = lambda place: (place[0] * scale, place[1] * scale)
            for group in plan["vents"]:
                for x, y in (at(p) for choice in group["places"] for p in choice):
                    draw.ellipse((x - 12, y - 12, x + 12, y + 12), fill="#ffb547", outline="#3a2408", width=4)
            for fort in plan.get("forts", []):
                (x, y), r = at(fort["place"]), 32 if fort.get("great") else 20
                draw.rectangle((x - r, y - r, x + r, y + r), fill="#f2efe6", outline="#23303a", width=6)
                for n in (-1, 0, 1):
                    draw.rectangle((x + n * r * .66 - r * .2, y - r * 1.4, x + n * r * .66 + r * .2, y - r), fill="#f2efe6", outline="#23303a", width=4)
            for n, start in enumerate(plan["starts"], 1):
                x, y = at(start["land"])
                draw.ellipse((x - 46, y - 46, x + 46, y + 46), fill="#12314a", outline="#ffffff", width=7)
                draw.text((x, y - 2), str(n), font=letters, fill="#ffffff", anchor="mm")
            picture = picture.resize((WIDE, picture.height // 2), Image.LANCZOS)
            picture.save(OUT / f"coast-{name}-{word}.webp", quality=78, method=6)
        print(name, picture.size, [round((OUT / f"coast-{name}-{w}.webp").stat().st_size / 1000) for w in ("low", "high")], "kB")


if __name__ == "__main__":
    main()
