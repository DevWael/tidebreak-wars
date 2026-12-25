"""
The plain maps that the rule tests play on, made of circles. Nobody else sees them.

practice, practice-bases    the first maps of the game, for two.
practice-eight              the largest map there can be, for eight.
"""
import sys
from pathlib import Path

import numpy as np

from pack import KINDS, write_land, write_plan

WIDE, HIGH = 224, 200


def distance(x, y, cx, cy):
    return np.floor(np.sqrt((x - cx) ** 2 + (y - cy) ** 2)).astype(int)


def heights(harbour):
    y, x = np.mgrid[0:HIGH, 0:WIDE]
    turned = (y > HIGH - 1 - y) | ((y == HIGH - 1 - y) & (x > WIDE / 2))
    x, y = np.where(turned, WIDE - 1 - x, x), np.where(turned, HIGH - 1 - y, y)
    bump = (x * 7919 + y * 104729 + x * y * 31) % 200
    flats = 400 + bump
    ridge = np.abs((x - 112) * 3 - (y - 100) * 4) // 5
    h = np.where(ridge < 9, flats + 400 - ridge * 40, flats)
    basin = distance(x, y, 172, 44)
    h = np.where(basin <= 50, -4500 + (basin - 38) * 400 + bump, h)
    h = np.where(basin <= 38, -4500 + bump, h)
    base = distance(x, y, 50, 45)
    h = np.where(base <= 57, 1600 + bump // 2, h)
    if harbour:
        ax, ay, bx, by = 101, 16, 165, 24
        along = np.clip(np.trunc(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) * 100 / ((bx - ax) ** 2 + (by - ay) ** 2)).astype(int), 0, 100)
        arm = distance(x * 100, y * 100, ax * 100 + (bx - ax) * along, ay * 100 + (by - ay) * along) // 100
        sea = np.minimum(distance(x, y, ax, ay) - 15, arm - 9)
        h = np.where((sea <= 6) & ((sea <= 0) | (basin > 50)), -4500 + np.maximum(0, sea) * 800 + bump, h)
    east = np.where((np.abs(y - 45) <= 8) & (x > 50), x - 90, -1)
    south = np.where((np.abs(x - 50) <= 8) & (y > 45), y - 85, -1)
    down = np.maximum(east, south)
    h = np.where((down >= 0) & (down <= 14), 7000 - down * 5400 // 14 + bump // 4, h)
    return np.where(base <= 40, 7000 + bump, h)


def cell(x, y):
    return [x * 2000 + 1000, y * 2000 + 1000]


def pair(x, y):
    return [[cell(x, y), cell(WIDE - 1 - x, HIGH - 1 - y)]]


def starts(sea, harbour):
    return [{"land": p(50, 45), "sea": p(*sea), "harbour": p(*harbour), "front": p(67, 52), "landReach": 40, "seaReach": 40} for p in (cell, lambda x, y: cell(WIDE - 1 - x, HIGH - 1 - y))]


# ---- The map for eight ----
#
# Everything is drawn once, in one eighth of the square, and mirrored into the other seven. There u goes from the middle of
# the map to its nearest edge and v along that edge, both in cells; v is never more than u. So all eight starts are equal.

HALF = 512
BASE, HILL_TOP, RAMP, RAMP_LONG = (400, 165), 44, 10, 14      # the ramps lead to both neighbours
HARBOUR, SEA, FRONT = (457, 165), (478, 215), (384, 158)
TERRACE, WATER, SHORE, FLATS = (376, 185), (485, 120), (312, 205), ((325, 60), (265, 130))
SALVAGE = (((200, 100), (235, 95)), ((150, 60),))
DRY = ((215, 0, 48, 0), (205, 205, 64, 6000), (335, 335, 98, 7800), (385, 60, 30, 5500))   # land no tide covers: u, v, radius and the height of its hill in mm
WOODS = ((385, 285, 17), (215, 175, 13))
FORT = 26
COUNT = ("First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth")


def eight():
    """Height in mm and kind of ground of each cell."""
    line = np.arange(2 * HALF)
    line = np.where(line < HALF, HALF - 1 - line, line - HALF)
    across, down = np.meshgrid(line, line)
    u, v = np.maximum(across, down), np.minimum(across, down)
    bump = (u * 7919 + v * 104729 + u * v * 31) % 200
    away = lambda cu, cv: np.hypot(u - cu, v - cv)
    middle, base = np.hypot(u + 0.5, v + 0.5), away(*BASE)
    # Lowland and dry land rise so slowly from the flats that one can build on their slopes.
    lowland = 1600 - 140 * np.maximum(0, np.minimum.reduce([base - 64, away(*SHORE) - 30, middle - 50]))
    h = np.maximum(500, lowland)
    for cu, cv, radius, top in DRY:
        far = away(cu, cv)
        h = np.maximum(h, np.minimum(3800, 3000 + 155 * (radius - far)))
        h = np.maximum(h, np.minimum(top, 3800 + 155 * (radius - 10 - far)))
    h = np.minimum(h, -600 + 280 * np.maximum(0, np.abs(middle - 122) - 4))     # a creek that tanks wade through at Ebb
    # The sea goes round the whole map, with a bay in each corner and an inlet in the middle of each side.
    sea = np.minimum.reduce([452 - u, away(475, 475) - 75, away(345, 0) - 32, np.maximum(v - 10, 345 - u)])
    h = np.minimum(h, -4500 + 800 * np.maximum(0, sea))
    h = np.where((u >= 445) & (np.abs(v - BASE[1]) <= 30), -4500, h)
    h = h + np.where((h > 300) & (h < 600), bump - 100, bump // 2)              # the flats lie between 0.4 and 0.6 m
    # The ramps begin a little inside the round top, or there would be holes in the corners.
    ramp = np.where(np.abs(u - BASE[0]) <= RAMP, np.abs(v - BASE[1]) - HILL_TOP, -99)
    ramp = np.maximum(ramp, np.where(v <= RAMP, u - FORT, -99))
    h = np.where((ramp >= -5) & (ramp <= RAMP_LONG), 7000 - np.maximum(0, ramp) * 5400 / RAMP_LONG + bump // 4, h)
    h = np.where((base <= HILL_TOP) | (middle <= FORT), 7000 + bump // 2, h)

    kind = np.full(h.shape, KINDS.index("plain"))
    kind[(h > 3000) & (base > HILL_TOP + 20) & (middle > FORT + 20)] = KINDS.index("grass")
    kind[(np.abs(middle - 122) < 22) & (h < 700)] = KINDS.index("mud")
    kind[away(*DRY[3][:2]) < 20] = KINDS.index("dune")
    for cu, cv, radius in WOODS:
        kind[away(cu, cv) <= radius] = KINDS.index("forest")
    return np.rint(h).astype(int), kind


def around(u, v):
    """The same place for all eight starts, clockwise from the one north-west of the middle of the north side."""
    return [[(HALF + n) * 2000 + 1000 for n in place] for place in
            ((~v, ~u), (v, ~u), (u, ~v), (u, v), (v, u), (~v, u), (~u, v), (~u, ~v))]


def plan_eight():
    places = zip(*(around(*p) for p in (BASE, SEA, HARBOUR, FRONT)))
    ring = lambda u, v: [cell(HALF + x, HALF + y) for x, y in ((0, 0), (v, ~u), (u, v), (~v, u), (~u, ~v))]    # one in the middle and four a quarter turn apart
    return {
        "title": "Practice for eight", "about": "Plain ground for tests, for up to eight players.", "practice": True, "mirror": False,
        "starts": [{"land": land, "sea": sea, "harbour": harbour, "front": front, "landReach": 40, "seaReach": 40} for land, sea, harbour, front in places],
        "vents": [{"names": [f"{c} {name}" for c in COUNT], "places": [around(*p) for p in choices]} for name, choices in
                  (("Terrace", (TERRACE,)), ("Harbour", (WATER,)), ("Shore", (SHORE,)), ("Flats", FLATS))] +
                 [{"names": ["Citadel Vent", "North Vent", "East Vent", "South Vent", "West Vent"], "places": [ring(90, 0), ring(64, 64)]}],
        "salvage": [[around(*p) for p in choices] for choices in SALVAGE],
        "forts": [{"name": "The Citadel", "place": cell(HALF, HALF), "reach": 40, "great": True}],
    }


if __name__ == "__main__":
    for harbour, name, title in ((False, "practice", "Practice"), (True, "practice-bases", "Practice with bases")):
        h = heights(harbour)
        if len(sys.argv) > 1:       # compare with the heights of the old program
            old = np.fromfile(Path(sys.argv[1]) / ("saltmarsh-harbour.raw" if harbour else "saltmarsh-crossing.raw"), "<i4").reshape(HIGH, WIDE)
            print(title, "differs in", int((old != h).sum()), "cells")
        write_land(name, h / 1000, np.zeros_like(h))
        vents = [{"names": ["North " + n, "South " + n], "places": pair(*at)} for n, *at in (("Terrace", 30, 60), ("Harbour", 128, 19), ("Shore", 96, 66), ("Flats", 129, 78))] if harbour else \
            [{"names": ["West Vent", "East Vent"], "places": pair(42, 96)}, {"names": ["Middle Vent"], "places": [[[224000, 200000]]], "cell": [111, 99]}]
        write_plan(name, {"title": title, "about": "Plain ground for tests.", "practice": True, "mirror": True, "starts": starts((172, 44), (100, 16)), "vents": vents,
                          "salvage": [pair(68, 104), pair(112, 88)] if harbour else []})
    h, kind = eight()
    write_land("practice-eight", h / 1000, kind)
    write_plan("practice-eight", plan_eight())
