"""The pictures of tools/sounds/smaller.py --pictures: spectra of the worst files before and after, and the spread of the measure."""
import csv
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import smaller as s

INK, SOFT, PAPER, LINE = (28, 34, 40), (95, 104, 112), (252, 252, 250), (214, 218, 221)
BEFORE, AFTER = (42, 111, 151), (196, 92, 38)
MAP = np.array([np.interp(np.linspace(0, 1, 256), [0, .25, .5, .75, 1], c) for c in ([8, 52, 150, 235, 255], [10, 32, 48, 130, 246], [28, 96, 104, 44, 200])]).T.astype(np.uint8)
font = lambda size: ImageFont.load_default(size)
KEYS = [("noise", "noise over the mask, dB", s.NOISE), ("middle", "the same from 2 to 8 kHz, dB", s.MIDDLE), ("oft", "moments with a band over it, %", s.OFT), ("moment", "worst moment of 12 ms, dB", s.MOMENT), ("loud", "change of loudness, LU", s.LOUD)]


def spectrum(x, wide, high):
    step = max(1, (len(x) - 1024) // wide)
    power = np.abs(np.fft.rfft(np.lib.stride_tricks.sliding_window_view(np.pad(x, (0, 1024)), 1024)[::step][:wide] * np.hanning(1024))) / 256
    db = 20 * np.log10(power + 1e-7)
    rows = np.linspace(20000, 0, high) / s.RATE * 1024
    picture = np.array([np.interp(rows, np.arange(db.shape[1]), d) for d in db]).T
    return Image.fromarray(MAP[np.clip((picture + 110) / 110 * 255, 0, 255).astype(int)])


def sheet(title, rows, top, packed, to):
    wide, high, left = 470, 116, 40
    page = Image.new("RGB", (left + 3 * wide + 60, 60 + len(rows) * (high + 46)), PAPER)
    d = ImageDraw.Draw(page)
    d.text((left, 10), title, INK, font(19))
    for c, name in enumerate(("before", "after", "what was added or lost (after minus before)")): d.text((left + c * (wide + 15), 36), name, SOFT, font(14))
    for n, (r, why) in enumerate(rows):
        y = 60 + n * (high + 46)
        size = "" if r["how"] == "QOA" else f", {int(r['before']) / 1000:.0f} to {int(r['after']) / 1000:.0f} KB"
        a = s.read(top / r["file"]); now = s.SOUNDS / r["file"]
        b = packed[now.name] if r["how"] == "QOA" else s.read(now.with_suffix(".ogg"))
        for c, x in enumerate((a, b, b - a)): page.paste(spectrum(x[:, 0], wide, high), (left + c * (wide + 15), y))
        for hz in (0, 10, 20): d.text((left - 6, y + high * (1 - hz / 20)), f"{hz}k", SOFT, font(11), anchor="rm")
        d.text((left, y + high + 4), f"{r['file']}  {r['how']}, {len(a) / s.RATE:.1f} s{size}. Worst in: {why}", INK, font(13))
        d.text((left, y + high + 21), ", ".join(f"{label} {float(r[k]):.2f}" for k, label, _ in KEYS) + f", signal to noise {float(r['snr']):.1f} dB", SOFT, font(12))
    page.save(to, quality=82)


def spread(rows, to):
    """One small picture for each number that is judged: speech and packed short sounds, with the limit."""
    wide, high = 440, 150
    page = Image.new("RGB", (3 * wide + 40, 2 * (high + 78) + 40), PAPER)
    d = ImageDraw.Draw(page)
    d.text((20, 10), "How the files are spread. The upright line is the limit; the height is the share of the files.", INK, font(17))
    groups = [("speech", BEFORE, [r for r in rows if s.SPEECH.match(Path(r["file"]).name)]), ("short sounds", AFTER, [r for r in rows if r["file"].endswith(".wav")])]
    for n, (key, label, limit) in enumerate(KEYS):
        x0, y0 = 20 + n % 3 * wide, 60 + n // 3 * (high + 78)
        values = [np.array([float(r[key]) for r in g]) for _, _, g in groups]
        low, top = min(np.percentile(v, .5) for v in values), max(max(v.max() for v in values), limit)
        edge = np.linspace(low - .02 * (top - low), top + .04 * (top - low), 41)
        at = lambda v: x0 + (v - edge[0]) / (edge[-1] - edge[0]) * (wide - 50)
        shares = [np.histogram(v, edge)[0] / len(v) for v in values]
        for (_, colour, _), share in zip(groups, shares):
            line = [(at((edge[i] + edge[i + 1]) / 2), y0 + 20 + high * (1 - share[i] / max(map(max, shares)))) for i in range(40)]
            d.line(line, colour, 2)
        d.line([(at(edge[0]), y0 + 20 + high), (at(edge[-1]), y0 + 20 + high)], LINE)
        for mark in [limit] + ([-limit] if key == "loud" else []): d.line([(at(mark), y0 + 20), (at(mark), y0 + 20 + high)], INK, 1)
        d.text((x0, y0), label, INK, font(14))
        for v in np.linspace(edge[0], edge[-1], 5): d.text((at(v), y0 + 25 + high), f"{v:.2f}" if key == "loud" else f"{v:.0f}", SOFT, font(12), anchor="ma")
    x0, y0 = 20 + 2 * wide, 60 + high + 78
    for n, (name, colour, g) in enumerate(groups):
        d.line([(x0, y0 + 30 + 26 * n), (x0 + 26, y0 + 30 + 26 * n)], colour, 3)
        d.text((x0 + 34, y0 + 21 + 26 * n), f"{name}: {len(g)} files that were packed anew", INK, font(14))
    d.text((x0, y0 + 90), "A short sound may be past a limit alone", SOFT, font(13))
    d.text((x0, y0 + 108), "when the quietest sea hides the rest.", SOFT, font(13))
    page.save(to, quality=85)


def draw(top, folder, rows):
    folder.mkdir(parents=True, exist_ok=True)
    rows = [r for r in csv.DictReader(open(rows)) if r["how"] != "same"]
    speech, short = [r for r in rows if s.SPEECH.match(Path(r["file"]).name)], [r for r in rows if r["file"].endswith(".wav")]
    def worst(of):
        out = {}
        for key, label, _ in KEYS:
            r = max((r for r in of if r["file"] not in out), key=lambda r: abs(float(r[key])) if key == "loud" else float(r[key]))
            out[r["file"]] = (r, label)
        return list(out.values())
    mine = worst(short)
    packed = s.packed_by_godot([s.SOUNDS / r["file"] for r, _ in mine if r["how"] == "QOA"])
    sheet("Speech: the worst file in each number, out of all languages", worst(speech), top, packed, folder / "sound-speech.jpg")
    sheet("Short sounds: the worst file in each number", mine, top, packed, folder / "sound-short.jpg")
    spread(rows, folder / "sound-spread.jpg")
