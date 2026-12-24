"""The two plain maps that the rule tests play on: the first maps of the game, made of circles. Nobody else sees them."""
import sys
from pathlib import Path

import numpy as np

from pack import write_land, write_plan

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
