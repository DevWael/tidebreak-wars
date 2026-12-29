#!/usr/bin/env python3
"""
Paints pieces of the fortresses and houses again with more points, for films and pictures that are looked at in full size. In the game nobody comes so near.
    python3 tools/film_paint.py TIMES [NAME ...]     4 delta- fort- : everything whose name begins so, with 4 times as many points along each side
It writes over the files of this folder: use it only in a copy of the project, as tools/film_copy.sh does.
"""
import importlib.util
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE / "maps")]
FROM = {"fortresses": HERE / "models/forts.py", "mount": HERE / "maps/mount.py", "houses": HERE / "maps/houses.py"}  # there are two files with the name forts.py


def models(module):
    if module not in sys.modules:
        plan = importlib.util.spec_from_file_location(module, FROM[module])
        sys.modules[module] = importlib.util.module_from_spec(plan)
        plan.loader.exec_module(sys.modules[module])
    return sys.modules[module].MODELS


def grained(kind):
    """Bricks and cut stone as they are, and what one only sees from near: no two have the same edge, and none is smooth."""
    def laid(s, *more, **words):
        kind(s, *more, **words)
        dice, s.dice = s.dice, np.random.default_rng(97)   # what is painted after it stays where it was
        grit = 0.55 * s.rough(0.16, 3) + 0.35 * s.noise(0.045) + 0.25 * s.noise(0.02)
        s.times(1 + 0.17 * grit)
        s.up += 0.002 * grit
        s.dice = dice
    return laid


def paint(job):
    module, name, times = job
    models("houses")
    canvas = sys.modules["houses"].Skin
    if not hasattr(canvas, "smooth"):
        canvas.smooth, canvas.bricks, canvas.blocks = True, grained(canvas.bricks), grained(canvas.blocks)
    model = models(module)[name]()
    model.size *= times
    model.write()


if __name__ == "__main__":
    times, wanted = int(sys.argv[1]), tuple(sys.argv[2:]) or ("",)
    jobs = [(module, name, times) for module in FROM for name in models(module) if name.startswith(wanted)]
    with ProcessPoolExecutor(3) as pool:
        list(pool.map(paint, jobs))
