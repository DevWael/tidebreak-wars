#!/usr/bin/env python3
"""How alive are the voices? Range of pitch and energy, speed and pauses of recordings, language beside language.

  python3 alive.py FOLDER...            a table for each folder of .ogg files, for example ../../../game/sounds/ar
  python3 alive.py --csv OUT FOLDER     every file with its numbers

Only files that all folders have are compared, so everybody says the same things. Needs numpy and ffmpeg."""
import csv, statistics, subprocess, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np

RATE, HOP, WIN = 16000, 160, 1024

def pitch_track(a):
    """Pitch in half tones every 10 ms, nan where there is no voice: autocorrelation, corrected for the window (Boersma 1993)."""
    if len(a) < WIN + HOP: return np.array([])
    f = np.lib.stride_tricks.sliding_window_view(a, WIN)[::HOP]
    f = f - f.mean(1, keepdims=True); w = np.hanning(WIN)
    ac = lambda x: np.fft.irfft(np.abs(np.fft.rfft(x, 2 * WIN)) ** 2)[..., :WIN]
    r, rw = ac(f * w), ac(w); r = r / np.maximum(r[:, :1], 1e-9) / np.maximum(rw / rw[0], 1e-3)
    lo, hi = RATE // 500, RATE // 60; part = r[:, lo:hi] - 0.02 * np.log2(np.arange(lo, hi) / lo)  # a small push towards the higher octave
    k = part.argmax(1); best = part[np.arange(len(k)), k]; rms = np.sqrt((f ** 2).mean(1))
    ok = (best > 0.5) & (rms > rms.max() * 0.05)
    return np.where(ok, 12 * np.log2(RATE / (k + lo) / 100), np.nan)

def measure(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(RATE), "-f", "s16le", "-"], capture_output=True).stdout
    a = np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768
    if len(a) < 4000: return None
    p = pitch_track(a); v = p[~np.isnan(p)]
    if len(v) > 8: v = v[np.abs(v - np.median(v)) < 10]  # without jumps of an octave
    frames = a[: len(a) // 320 * 320].reshape(-1, 320); db = 20 * np.log10(np.sqrt((frames ** 2).mean(1)) + 1e-5)
    loud = db > db.max() - 35; where = np.flatnonzero(loud); inside = loud[where[0]: where[-1] + 1]; said = db[loud]
    pauses, run = [], 0
    for x in inside:
        if x: pauses += [run * 0.02] if run >= 6 else []; run = 0
        else: run += 1
    smooth = np.convolve(np.pad(db[where[0]: where[-1] + 1], 2, mode="edge"), np.ones(5) / 5, "valid")
    peaks = sum(1 for i in range(1, len(smooth) - 1) if smooth[i] >= smooth[i - 1] and smooth[i] > smooth[i + 1] and smooth[i] > smooth.max() - 20 and smooth[i] - min(smooth[max(0, i - 6): i + 7]) > 2)
    seconds = len(inside) * 0.02
    return dict(file=path.stem, person=path.stem.rsplit("_", 1)[0].split("_")[0] + "_" + path.stem.split("_")[1],
        seconds=seconds, pitch=float(np.median(v)) if len(v) > 8 else np.nan,
        pitch_range=float(np.percentile(v, 95) - np.percentile(v, 5)) if len(v) > 8 else np.nan,
        energy_range=float(np.percentile(said, 95) - np.percentile(said, 10)), beats_per_second=peaks / max(seconds, .2), pauses=len(pauses), pause_seconds=sum(pauses))

KEYS = ["seconds", "pitch_range", "energy_range", "beats_per_second", "pauses", "pause_seconds"]
if __name__ == "__main__":
    args = sys.argv[1:]; out = None
    if args[:1] == ["--csv"]: out, args = args[1], args[2:]
    if not args: sys.exit(__doc__)
    folders = [Path(x) for x in args]; names = [{f.stem for f in d.glob("*.ogg") if f.stem[:2] in ("a_", "v_", "e_")} for d in folders]; both = sorted(set.intersection(*names))
    with ProcessPoolExecutor() as pool: got = {d: [m for m in pool.map(measure, [d / f"{n}.ogg" for n in both], chunksize=20) if m] for d in folders}
    if out:
        with open(out, "w", newline="", encoding="utf-8") as f: w = csv.DictWriter(f, ["folder", *got[folders[0]][0]]); w.writeheader(); [w.writerow({"folder": d.name, **{k: round(v, 2) if isinstance(v, float) else v for k, v in m.items()}}) for d in folders for m in got[d]]
    print(f"{len(both)} files that all have")
    for group, test in {"all": "", "announcers": "a_", "crews": "v_", "commanders": "e_", "warnings": ("flood_soon", "ebb_soon", "strike0", "hq_danger", "base_attacked"), "victory": ("victory",)}.items():
        print(f"\n{group}\n| folder | files | " + " | ".join(KEYS) + " | spread of the pitch inside one person |\n|" + "---|" * (len(KEYS) + 3))
        for d in folders:
            rows = [m for m in got[d] if (m["file"].startswith(test) if isinstance(test, str) else any(t in m["file"] for t in test))]
            people = {}
            for m in rows: people.setdefault(m["person"], []).append(m["pitch"])
            spread = [np.nanstd(v) for v in people.values() if np.sum(~np.isnan(v)) > 4]
            print(f"| {d.name} | {len(rows)} | " + " | ".join(f"{np.nanmean([m[k] for m in rows]):.2f}" for k in KEYS) + f" | {np.mean(spread) if spread else float('nan'):.2f} |")
