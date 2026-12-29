"""Takes small discs of light out of a film that are there for one picture only: something thinner than a point gave a broken number, and the glow spread it.
Since game/FilmStrip.cs repairs such points before the glow, new pictures have none. The place is filled from the pictures before and after.
   python3 tools/film_mend.py FILE...        says where they are
   python3 tools/film_mend.py --mend FILE... writes FILE anew where there are any, as good as before"""
import os, subprocess, sys
import numpy as np
from scipy import ndimage

WIDE, HIGH, CELL = 3840, 2160, 8

def discs(before, now, after):
    """Where the light is higher than in both neighbours, over an area that is round and falls to its edge."""
    small = [np.asarray(p[:HIGH * WIDE]).reshape(HIGH // CELL, CELL, WIDE // CELL, CELL).mean((1, 3), dtype=np.float32) for p in (before, now, after)]
    more = np.minimum(small[1] - small[0], small[1] - small[2])
    areas, count = ndimage.label(more > 12)
    found = []
    for n, box in enumerate(ndimage.find_objects(areas), 1):
        high, wide = box[0].stop - box[0].start, box[1].stop - box[1].start
        size = (areas[box] == n).sum()
        if min(high, wide) < 3 or size < 0.6 * high * wide or more[box].max() < 30 or not 0.6 < high / wide < 1.7 and min(box[0].start, box[1].start) > 0 and box[0].stop < HIGH // CELL and box[1].stop < WIDE // CELL: continue
        x, y, far = int((box[1].start + box[1].stop) * CELL / 2), int((box[0].start + box[0].stop) * CELL / 2), int(max(high, wide) * CELL / 2)
        # Spray and the crest of a wave come and go as fast, but only this has a broken point in its middle: black, and all light around it.
        middle = np.asarray(now[:HIGH * WIDE]).reshape(HIGH, WIDE)[max(0, y - far):y + far, max(0, x - far):x + far]
        if not any(np.median(middle[max(0, b - 3):b + 4, max(0, a - 3):a + 4]) > 90 for b, a in np.argwhere(middle <= 24)): continue
        found.append((x, y, far, float(more[box].max())))
    return found

def fill(before, now, after, x, y, far):
    """The mean of both neighbours, each moved so that it fits around the place."""
    reach = far * 2 + 24
    light = lambda p: np.asarray(p[:HIGH * WIDE]).reshape(HIGH, WIDE)
    top, left = max(0, y - reach) & ~1, max(0, x - reach) & ~1
    low, right = min(HIGH, y + reach) & ~1, min(WIDE, x + reach) & ~1
    # Beyond the edge of the picture its last points go on.
    cut = lambda plane, t, b, l, r, dx, dy: plane[np.ix_(np.clip(np.arange(t + dy, b + dy), 0, plane.shape[0] - 1), np.clip(np.arange(l + dx, r + dx), 0, plane.shape[1] - 1))]
    rows, columns = np.mgrid[top:low, left:right]
    ring = np.hypot(rows - y, columns - x) > far * 1.6 + 12
    def moved(p):
        best = min(((np.abs(cut(light(p), top, low, left, right, a, b).astype(int) - light(now)[top:low, left:right])[ring].mean(), abs(a) + abs(b), a, b) for a in range(-14, 15, 2) for b in range(-8, 9, 2)))
        return best[2], best[3]
    ways = [moved(before), moved(after)]
    result = now.copy()
    start = 0
    for part in (1, 2, 2):
        high, wide = HIGH // part, WIDE // part
        plane = lambda p: p[start:start + high * wide].reshape(high, wide)
        t, l, b, r = top // part, left // part, low // part, right // part
        mean = sum(cut(plane(p), t, b, l, r, dx // part, dy // part).astype(np.float32) for p, (dx, dy) in zip((before, after), ways)) / 2
        rows, columns = np.mgrid[t:b, l:r]
        take = np.clip((far * 1.6 + 12 - np.hypot(rows * part - y, columns * part - x)) / 10, 0, 1)
        old = plane(now)[t:b, l:r]
        plane(result)[t:b, l:r] = np.round(old * (1 - take) + mean * take).astype(np.uint8)
        start += high * wide
    return result

def pictures(name):
    size = WIDE * HIGH * 3 // 2
    with subprocess.Popen(["ffmpeg", "-v", "error", "-i", name, "-pix_fmt", "yuv420p", "-f", "rawvideo", "-"], stdout=subprocess.PIPE) as reader:
        while len(data := reader.stdout.read(size)) == size: yield np.frombuffer(data, np.uint8)

mend = "--mend" in sys.argv
for name in [a for a in sys.argv[1:] if a != "--mend"]:
    writer, half = None, name + ".half.mkv"
    def write(p):
        if writer: writer.stdin.write(p.tobytes())
    if mend: writer = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "yuv420p", "-s", f"{WIDE}x{HIGH}", "-r", "24", "-i", "-", "-c:v", "libx264", "-preset", "fast", "-crf", "7", "-g", "24", "-color_range", "tv", half], stdin=subprocess.PIPE)
    before = now = None
    told, n = [], 0
    for after in pictures(name):
        if now is None: now = after; continue
        out = now
        for x, y, far, more in discs(before if before is not None else after, now, after):
            told.append((n, x, y, far, round(more)))
            out = fill(before if before is not None else after, out, after, x, y, far)
        write(out)
        before, now, n = now, after, n + 1
    for x, y, far, more in discs(before, now, before):
        told.append((n, x, y, far, round(more)))
        now = fill(before, now, before, x, y, far)
    write(now)
    if writer:
        writer.stdin.close()
        if writer.wait(): sys.exit("ffmpeg failed")
        if told: os.replace(half, name)
        else: os.remove(half)
    print(f"{os.path.basename(name)}: {n + 1} pictures, {len(told)} discs" + "".join(f"\n  picture {p} at {x}, {y}, {far} points wide to each side, {more} brighter" for p, x, y, far, more in told[:20]), flush=True)
