"""
Draws a map and writes its files. Each map is a module with a NAME and these steps:

    build()             the grid w and a dictionary r with "height" and whatever the other steps need
    paint(w, r)         the colour of each metre of ground, and more for stuff()
    ground(w, r)        height and kind of each cell of 2 m, for the rules
    plan(w, h, kind)    start places, vents, salvage and texts
    stuff(w, r, more)   how much of each material lies where
    things(w, r)        plants, stones and houses
    ice(w, r)           only where the sea freezes: 1 on ice, 0 on water that stays open

    python3 tools/maps/NAME.py FOLDER                a quick sketch with a point for each 2 m, as pictures in FOLDER
    python3 tools/maps/NAME.py FOLDER full           the real map, into data/maps and game/maps
    python3 tools/maps/NAME.py FOLDER again [full]   takes the land of the last run and only paints and places anew
"""
import pickle
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import land
from land import BEYOND, FLOOD, SAFE, SAIL, blur, cells, light, mix
from pack import write_card, write_land, write_view


def aerial(h, pic, level):
    """What it will look like from high above."""
    d = level - h
    water = np.stack([np.interp(d, [0, .4, 1.3, 3, 8], c) for c in ([.17, .10, .03, .012, .005], [.22, .19, .11, .06, .03], [.20, .19, .14, .09, .07])], -1)
    cover = (np.interp(d, [0, .05, .8, 2], [0, .30, .8, 1]) * (d > 0))[..., None]
    shade = np.clip(1 - 0.25 * (blur(h, 5) - h), 0.6, 1.1)
    lit = light(h, strong=1.3) * shade
    return (np.clip(mix(pic * lit[..., None], water, cover) * 1.25, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)


def main(m):
    folder, full = Path(sys.argv[1]), "full" in sys.argv
    land.GRID = 1 if full else 2
    store = folder / f"{m.NAME}-{land.GRID}.pickle"
    w, r = pickle.loads(store.read_bytes()) if "again" in sys.argv else m.build()
    store.write_bytes(pickle.dumps((w, r)))
    h, edge = r["height"], BEYOND // land.GRID
    inside = h[edge:-edge, edge:-edge]
    print(f"dry at Ebb {np.mean(inside > 0):.0%}, dry at Flood {np.mean(inside > FLOOD):.0%}, safe for tanks {np.mean(inside > SAFE):.0%}, deep {np.mean(inside < SAIL):.0%}")
    colour, more = m.paint(w, r)
    rules, kind = m.ground(w, r)
    m.plan(w, rules, kind)
    ice = m.ice(w, r) if hasattr(m, "ice") else None
    if full:
        write_land(m.NAME, rules, kind)
        lit = colour * (light(h, strong=1.3) * 1.25)[..., None]
        write_card(m.NAME, rules, np.stack([cells(lit[..., c], w) for c in range(3)], -1), None if ice is None else cells(ice, w))
        print(write_view(m.NAME, h, colour, m.stuff(w, r, more), m.things(w, r), getattr(m, "LOOK", {}), ice)[1])
    for level in (0, 3):
        picture = aerial(h, colour, level)
        if ice is not None and level == 0:
            white = np.array([196, 212, 222]) * np.clip(light(h * 0, strong=1) * (0.92 + 0.08 * land.noise(w.x, w.z, 9, 5, 3)), 0, 1.2)[..., None]
            picture = mix(picture, white, ((h < 0) * ice)[..., None]).clip(0, 255).astype(np.uint8)
        Image.fromarray(picture).save(folder / f"{m.NAME}-{level}.png")
