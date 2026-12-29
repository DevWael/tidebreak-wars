"""Compares the pictures of tools/pictures/near.sh: near.py FOLDER [HOW_MANY]. Writes near.csv, the worst first, and sheet.jpg: before, now, and the difference eight times as strong."""
import csv, glob, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter


def look(file):
    a, b = (np.asarray(Image.open(f).convert("RGB")).astype(np.float32) for f in (file, file.replace(".before.", ".now.")))
    d = np.abs(a - b)
    x, y = a @ [0.299, 0.587, 0.114], b @ [0.299, 0.587, 0.114]
    f = lambda v: gaussian_filter(v, 1.5)
    mx, my = f(x), f(y)
    alike = ((2 * mx * my + 6.5) * (2 * (f(x * y) - mx * my) + 58.5) / ((mx**2 + my**2 + 6.5) * (f(x * x) - mx**2 + f(y * y) - my**2 + 58.5)))
    soft = np.abs(gaussian_filter(x - y, 4))  # what an eye would see as a stain: the change of a whole patch and not of a point
    return os.path.basename(file)[:-11], float(d.mean()), float(np.percentile(d.max(-1), 99)), float(d.max()), float(alike.mean()), float(np.percentile(alike, 1)), float(soft.max())


if __name__ == "__main__":
    folder, most = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 6
    with ProcessPoolExecutor(3) as many: rows = sorted(many.map(look, sorted(glob.glob(folder + "/*.before.png")), chunksize=8), key=lambda r: r[4])
    with open(folder + "/near.csv", "w", newline="") as out: csv.writer(out).writerows([("picture", "mean", "99 of 100 below", "most", "alike", "worst places alike", "largest stain"), *[(r[0], *(f"{v:.4f}" for v in r[1:])) for r in rows]])
    all_ = np.array([r[1:] for r in rows])
    print(f"{len(rows)} pictures. Off by {all_[:, 0].mean():.2f} of 255 on average, {all_[:, 0].max():.2f} in the worst picture; alike (SSIM) {all_[:, 3].mean():.4f}, worst {all_[:, 3].min():.4f}; largest stain {all_[:, 5].max():.1f}")
    for r in rows[:12]: print(f"  {r[0]:<44} off {r[1]:.2f}  99% below {r[2]:.0f}  most {r[3]:.0f}  alike {r[4]:.4f}  stain {r[6]:.1f}")
    sheet = Image.new("RGB", (3 * 640, most * 360))
    for n, r in enumerate(rows[:most]):
        a, b = (Image.open(f"{folder}/{r[0]}.{w}.png").convert("RGB") for w in ("before", "now"))
        d = Image.fromarray(np.clip(np.abs(np.asarray(a).astype(int) - np.asarray(b)) * 8, 0, 255).astype("u1"))
        for m, p in enumerate((a, b, d)): sheet.paste(p.crop((160, 90, 800, 450)), (m * 640, n * 360))
        ImageDraw.Draw(sheet).text((6, n * 360 + 4), r[0], fill="white")
    sheet.save(folder + "/sheet.jpg", quality=92)
