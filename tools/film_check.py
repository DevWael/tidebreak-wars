"""Looks for what disturbs in a film: things that vanish, appear or jump from one picture to the next, and large areas that flash.
   python3 tools/film_check.py FILE...     a film, or a folder with 0000.png, 0001.png and so on. Ends with 1 when it found something"""
import subprocess, sys, os
import numpy as np
from scipy import ndimage

WIDE, HIGH = 96, 54

def pictures(name):
    what = ["-framerate", "24", "-i", os.path.join(name, "%04d.png")] if os.path.isdir(name) else ["-i", name]
    raw = subprocess.run(["ffmpeg", "-v", "error", *what, "-vf", f"scale={WIDE}:{HIGH}:flags=area,format=gray", "-f", "rawvideo", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, HIGH, WIDE).astype(float)

found = False
for name in sys.argv[1:]:
    light = pictures(name)
    step = np.diff(light, axis=0)
    size = np.abs(step)
    told = []
    for n in range(len(step)):
        near = [size[k] for k in range(max(0, n - 3), min(len(size), n + 4)) if k != n]
        # What moves changes in every picture. A fault changes once, and before and after it all is as usual.
        usual = ndimage.maximum_filter(np.median(near, axis=0), 3)
        alone = (size[n] > 7) & (size[n] > 4 * usual + 3)
        areas, count = ndimage.label(alone)
        largest = max(ndimage.sum(alone, areas, range(1, count + 1)), default=0)
        flash = max((step[n] > 3).mean(), (step[n] < -3).mean()) - np.median([max((step[k] > 3).mean(), (step[k] < -3).mean()) for k in range(max(0, n - 6), min(len(step), n + 7))])
        if largest >= 8:
            row, column = ndimage.center_of_mass(alone, areas, 1 + int(np.argmax(ndimage.sum(alone, areas, range(1, count + 1)))))
            told.append(f"picture {n + 1}: something jumps at {column / WIDE:.0%} from the left, {row / HIGH:.0%} from above, {largest / WIDE / HIGH:.1%} of the picture")
        if flash > 0.06:
            told.append(f"picture {n + 1}: {flash:.0%} of the picture flashes")
    found |= bool(told)
    print(f"{name}: {len(light)} pictures, " + ("nothing jumps or flashes" if not told else "\n  " + "\n  ".join(told)))
sys.exit(found)
