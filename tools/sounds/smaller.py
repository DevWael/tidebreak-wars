#!/usr/bin/env python3
"""Makes the sounds of the game smaller and measures what that does to them. Nobody has to hear anything: docs/download-sound.md.

  tools/sounds/smaller.py                              the speech and the short sounds in game/sounds
  tools/sounds/smaller.py --check BEFORE [--rows=CSV]  compares the folder BEFORE (a copy of game/sounds from before) with game/sounds, and says FAIL when a file is outside of the limits
  tools/sounds/smaller.py --pictures BEFORE FOLDER     after --check --rows=CSV: spectra of the worst files and the spread of the measure (--rows=CSV again)
  tools/sounds/smaller.py --heard BEFORE               writes game/sounds/heard.json, how long each packed sound is heard, out of the plain files

It needs ffmpeg with libvorbis, numpy, scipy, soundfile, and GODOT with the path of the program for the short sounds. At most two processes.

Speech is already Vorbis and there are no originals, so it is packed a second time, and never a third time: a file that is done has the tag
"smaller" inside, with its quality. A short sound is kept as .wav; Godot packs it (QOA) when its .import file says compress/mode=2.
"""
import concurrent.futures, csv, json, os, re, struct, subprocess, sys, tempfile
from functools import lru_cache
from pathlib import Path

os.environ.setdefault("OMP_NUM_THREADS", "1"); os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
import numpy as np
import soundfile as sf
from scipy.signal import lfilter

ROOT = Path(__file__).resolve().parents[2]
SOUNDS = ROOT / "game/sounds"
RATE = 44100
SPEECH = re.compile(r"^[avem]_")
# These are heard many at once, each time beginning anew. Vorbis takes half a millisecond of the picture to begin, so they are never Vorbis.
OFTEN = re.compile(r"^(shot_.*|impact_.*|naval|lance|bolt|rifle|missile|rocket|torpedo|laser|flak|ping|hit|splash|blast|flame|far|dome_hit|explode)\d*$")
SURF = 0.4      # the sea is never softer than this in a match: Sounds.Follow

# The limits. All but the length are in dB. "noise" is what the packing adds, "mask" the loudest noise that the sound itself hides (nmr below).
NOISE, MIDDLE, OFT, MOMENT, LOUD = -10, -8.5, 10, 3, 0.1
WITH_SEA, OFT_WITH_SEA = -8, 25   # a shot may have this much without the sea when it keeps the limits with it
LIMITS = f"noise {NOISE} dB under the mask, {MIDDLE} dB from 2 to 8 kHz, at most {OFT} % of the moments with a band over it, no moment of 12 ms more than {MOMENT} dB over it, loudness within {LOUD} LU"


# ---- the measure ----

@lru_cache
def _tables(size):
    """The ear as in ITU-R BS.1387 (basic version): a quarter of a Bark for each band, 92 dB for the loudest tone a file can hold."""
    f = np.fft.rfftfreq(size, 1 / RATE)
    k = np.maximum(f, 20) / 1000
    ear = 10 ** ((-0.6 * 3.64 * k ** -0.8 + 6.5 * np.exp(-0.6 * (k - 3.3) ** 2) - 1e-3 * k ** 3.6) / 10)
    bark, hz = (lambda h: 7 * np.arcsinh(h / 650)), (lambda b: 650 * np.sinh(b / 7))
    edge = np.arange(bark(80), bark(18000), 0.25)
    low, high, z = hz(edge), hz(edge + 0.25), edge + 0.125
    centre, half = hz(z), RATE / size / 2
    share = np.maximum(0, np.minimum(f + half, high[:, None]) - np.maximum(f - half, low[:, None])) * size / RATE
    inner = 10 ** (0.1456 * (centre / 1000) ** -0.8)
    # How far each band reaches into the others: 27 dB in a Bark downwards, upwards less when it is loud. For each whole dB from -20 to 120.
    away, level = z[None, :] - z[:, None], np.arange(-20, 121)
    reach = np.where(away[None] >= 0, (-24 - 230 / centre[None, :, None] + 0.2 * level[:, None, None]) * away[None], 27 * away[None])
    reach = 10 ** (reach / 10)
    reach = (reach / reach.sum(2, keepdims=True)) ** 0.4
    flat = (reach[20].sum(0)) ** 2.5
    window = np.hanning(size)
    scale = 10 ** 9.2 / (window.sum() / 2) ** 2
    tau = 0.008 + 100 / centre * 0.022
    offset = 10 ** (np.where(z <= 12, 3, 0.25 * z) / 10)
    return ear * scale, share.T, inner, reach, flat, window, np.exp(-size / 2 / RATE / tau), offset, centre


def nmr(a, b, size):
    """The noise over the mask for each moment and band, and the loudness of each moment in dB."""
    ear, share, inner, reach, flat, window, holds, offset, centre = _tables(size)
    step = size // 2
    count = max(1, (len(a) - size + step - 1) // step + 1)
    view = lambda x: np.lib.stride_tricks.sliding_window_view(np.pad(x, (0, max(0, (count - 1) * step + size - len(x)))), size)[::step][:count]
    A, B = (np.abs(np.fft.rfft(view(x) * window)) for x in (a, b))
    power, noise = (A * A * ear) @ share + inner, ((A - B) ** 2 * ear) @ share
    level = np.clip(np.rint(10 * np.log10(power)), -20, 120).astype(int) + 20
    root = power ** 0.4
    mask = np.empty_like(power)
    bands = np.arange(len(centre))
    for n in range(count): mask[n] = root[n] @ reach[level[n], bands]
    mask = mask ** 2.5 / flat
    for n in range(1, count): mask[n] = np.maximum(mask[n], holds * mask[n - 1])
    return noise / (mask / offset), 10 * np.log10(np.maximum(power, noise).mean(1))


def loudness(x):
    """LUFS after ITU-R BS.1770; a sound shorter than 0.4 s as a whole."""
    y = x
    for f, q, gain in ((1681.974450955533, 0.7071752369554196, 3.999843853973347), (38.13547087602444, 0.5003270373238773, None)):
        k = np.tan(np.pi * f / RATE); a0 = 1 + k / q + k * k; a = [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
        if gain: vh = 10 ** (gain / 20); vb = vh ** 0.4996667741545416; b = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
        else: b = [1, -2, 1]
        y = lfilter(b, a, y, axis=0)
    total = np.concatenate([[0], np.cumsum((y * y).sum(1))])
    size, step = int(0.4 * RATE), int(0.1 * RATE)
    if len(x) <= size: return -0.691 + 10 * np.log10(total[-1] / len(x) + 1e-12)
    at = np.arange(0, len(x) - size + 1, step)
    m = (total[at + size] - total[at]) / size
    db = -0.691 + 10 * np.log10(m + 1e-12)
    if not (db > -70).any(): return float(db.max())
    gate = -0.691 + 10 * np.log10(m[db > -70].mean()) - 10
    return -0.691 + 10 * np.log10(m[(db > -70) & (db > gate)].mean())


FIELDS = "noise middle oft moment snr spectrum loud before_peak after_peak length".split()

def measure(a, b, sea=None):
    """Everything that is judged. For a sound with two channels the worse one counts."""
    length = len(b) - len(a)
    n = min(len(a), len(b))
    row = dict(loud=loudness(b) - loudness(a), before_peak=float(np.abs(a).max()), after_peak=float(np.abs(b).max()), length=length)
    a, b = a[:n], b[:n]
    row["snr"] = 10 * np.log10((a * a).mean() / max(((a - b) ** 2).mean(), 1e-20))
    under = 0 if sea is None else SURF * np.resize(sea, (n, 1))
    a, b = a + under, b + under
    found = []
    db = lambda v: 10 * np.log10(max(float(v), 1e-9))
    for c in range(a.shape[1]):
        r, level = nmr(a[:, c], b[:, c], 2048)
        r = r[level > 25] if (level > 25).any() else r      # below that nobody hears anything at all
        centre = _tables(2048)[8]
        short, _ = nmr(a[:, c], b[:, c], 512)
        A, B = (np.abs(np.fft.rfft(np.lib.stride_tricks.sliding_window_view(np.pad(x[:, c], (0, 2048)), 2048)[::1024] * np.hanning(2048))) ** 2 + 1e-3 for x in (a, b))
        far = np.sqrt((((10 * np.log10(A / B))[:, 93:372]) ** 2).mean(1)).mean() # 2 to 8 kHz
        found.append((db(r.mean()), db(r[:, (centre > 2000) & (centre < 8000)].mean()), float((r.max(1) > 10 ** 0.15).mean() * 100), db(np.percentile(short.mean(1), 99)), float(far)))
    row["noise"], row["middle"], row["oft"], row["moment"], row["spectrum"] = (max(f[i] for f in found) for i in range(5))
    return {k: round(float(row[k]), 3) for k in FIELDS}


def faults(m, noise=NOISE):
    return [what for what, bad in [("noise", m["noise"] > noise), ("2 to 8 kHz", m["middle"] > MIDDLE), ("too often", m["oft"] > OFT), ("one moment", m["moment"] > MOMENT), ("loudness", abs(m["loud"]) > LOUD),
                                   ("length", m["length"] != 0), ("clips", m["after_peak"] >= 1 and m["after_peak"] > m["before_peak"])] if bad]


def right(before, after, often):
    """The measure, and what is outside of the limits. A shot is judged with the quietest second of the sea too."""
    m = measure(before, after)
    bad = faults(m)
    if bad and often and not {"length", "clips", "loudness"} & set(bad) and m["noise"] <= WITH_SEA and m["oft"] <= OFT_WITH_SEA: bad = faults(measure(before, after, sea()))
    return m, bad


@lru_cache
def sea():
    x = read(SOUNDS / "surf.ogg")
    seconds = [x[i:i + RATE, :1] for i in range(0, len(x) - RATE, RATE)]
    return min(seconds, key=lambda s: (s * s).mean())


# ---- files ----

def read(path):
    x, rate = sf.read(path, always_2d=True)
    if rate != RATE: raise ValueError(f"{path}: {rate} Hz")
    return x


def tag(path):
    """The quality that this tool has given to a file, or nothing."""
    found = re.search(rb"smaller=(q\d)", Path(path).open("rb").read(6000))
    return found and found[1].decode()


def vorbis(x, quality, to):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", str(x.shape[1]), "-i", "-", "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", str(quality), "-threads", "1",
                    "-fflags", "+bitexact", "-flags:a", "+bitexact", "-metadata:s:a:0", f"smaller=q{quality}", str(to)], input=x.astype("<f4").tobytes(), check=True)


def pack_vorbis(source, target, qualities, often=False):
    """The lowest quality that keeps the limits. Returns it with its measure, or None: then the file stays as it is."""
    x = read(source)
    with tempfile.TemporaryDirectory() as folder:
        new = Path(folder) / "new.ogg"
        for quality in qualities:
            vorbis(x, quality, new)
            if source.suffix == ".ogg" and new.stat().st_size >= source.stat().st_size: return None
            m, bad = right(x, read(new), often)
            if not bad:
                target.write_bytes(new.read_bytes())
                return quality, m
    return None


def speech(path):
    if tag(path): return path, "done before", None
    before = path.stat().st_size
    found = pack_vorbis(path, path, (4, 5, 6, 7))
    return path, f"q{found[0]}" if found else "stays", (before, path.stat().st_size)


_STEP = np.round(np.arange(1, 17) ** 2.75)
_VALUE = np.array([[np.floor(abs(v * s) + 0.5) * np.sign(v) for v in (0.75, -0.75, 2.5, -2.5, 4.5, -4.5, 7, -7)] for s in _STEP]).astype(np.int64)

def unpack_qoa(d):
    """What Godot plays from a QOA stream (qoaformat.org): 16 bit, samples x channels. All parts of 5120 samples at once."""
    total, channels, at, parts = struct.unpack(">I", d[4:8])[0], d[8], 8, []
    while len(parts) * 5120 < total:
        n, size = struct.unpack(">HH", d[at + 4:at + 8]); parts.append((at, n)); at += size
    last, weight, slices = np.zeros((len(parts), channels, 4), np.int64), np.zeros((len(parts), channels, 4), np.int64), np.zeros((len(parts), channels, 256), np.uint64)
    for i, (at, n) in enumerate(parts):
        for c in range(channels): both = np.frombuffer(d, ">i2", 8, at + 8 + 16 * c); last[i, c], weight[i, c] = both[:4], both[4:]
        k = (n + 19) // 20
        slices[i, :, :k] = np.frombuffer(d, ">u8", k * channels, at + 8 + 16 * channels).reshape(k, channels).T
    last, weight, slices = last.reshape(-1, 4), weight.reshape(-1, 4), slices.reshape(-1, 256)
    out = np.zeros((len(last), 5120), np.int16)
    for s in range(256):
        word = slices[:, s]
        values = _VALUE[(word >> np.uint64(60)).astype(int)]
        for i in range(20):
            rest = np.take_along_axis(values, ((word >> np.uint64(57 - 3 * i)) & np.uint64(7)).astype(int)[:, None], 1)[:, 0]
            y = np.clip(((last * weight).sum(1) >> 13) + rest, -32768, 32767)
            out[:, s * 20 + i] = y
            move = (rest >> 4)[:, None]
            weight, last = weight + np.where(last < 0, -move, move), np.concatenate([last[:, 1:], y[:, None]], 1)
    return np.concatenate([out.reshape(len(parts), channels, 5120)[i, :, :n] for i, (_, n) in enumerate(parts)], 1).T


def packed_by_godot(files):
    """Each .wav as Godot packs it: {name: samples x channels}. In a project of its own, so that the game is not touched."""
    if not files: return {}
    godot = os.environ.get("GODOT") or sys.exit("Set GODOT to the path of the Godot program")
    out = {}
    with tempfile.TemporaryDirectory() as folder:
        top = Path(folder)
        (top / "project.godot").write_text("config_version=5\n")
        for f in files:
            (top / f.name).write_bytes(f.read_bytes())
            (top / f"{f.name}.import").write_text('[remap]\n\nimporter="wav"\ntype="AudioStreamWAV"\n\n[params]\n\nforce/8_bit=false\nforce/mono=false\nforce/max_rate=false\nforce/max_rate_hz=44100\nedit/trim=false\nedit/normalize=false\nedit/loop_mode=0\nedit/loop_begin=0\nedit/loop_end=-1\ncompress/mode=2\n')
        subprocess.run([godot, "--headless", "--path", folder, "--import"], capture_output=True)
        for f in files:
            d = next((top / ".godot/imported").glob(f"{f.name}-*.sample")).read_bytes()
            at = d.find(b"qoaf")
            out[f.name] = unpack_qoa(d[at:at + struct.unpack("<I", d[at - 4:at])[0]]) / 32768
    return out


def is_qoa(wav): return "compress/mode=2" in Path(f"{wav}.import").read_text()

def heard(x):
    """Mixer.HeardFor for plain samples: seconds until the rest is 20 dB quieter than the loudest twentieth of a second."""
    whole = np.rint(x * 32768).astype(np.int64)
    step, size = RATE // 20, 0
    parts = len(whole) // step
    power = (whole[:parts * step] ** 2).reshape(parts, -1).sum(1).astype(float)
    over = len(x) / RATE
    least = (power.max() if parts else 0) / 10 ** 2.0
    loud = np.flatnonzero(power > least)
    return round(max(0.05, min(over, (loud[-1] + 1 if len(loud) else 0) / 20)), 6)


def short_one(job):
    f, y = job
    x, often = read(f), bool(OFTEN.match(f.stem))
    m, bad = right(x, y, often)
    if not bad: return f, "QOA", heard(x)
    if not often and (found := pack_vorbis(f, f.with_suffix(".ogg"), (6, 7, 8))): return f, f"Vorbis q{found[0]}", heard(x)
    return f, "stays: " + ", ".join(bad), None


def workers(): return concurrent.futures.ProcessPoolExecutor(2)

def work():
    new = [f.name for f in SOUNDS.glob("*.wav") if not Path(f"{f}.import").exists()]
    if new: sys.exit(f"Import first (godot --headless --path game --import), because Godot does not know these yet: {', '.join(sorted(new))}")
    os.nice(10)
    files = sorted(f for f in SOUNDS.rglob("*.ogg") if SPEECH.match(f.name))
    count, sizes = {}, [0, 0]
    with workers() as pool:
        for n, (path, what, size) in enumerate(pool.map(speech, files, chunksize=8), 1):
            count[what] = count.get(what, 0) + 1
            if size: sizes = [sizes[0] + size[0], sizes[1] + size[1]]
            if n % 500 == 0: print(f"speech {n} of {len(files)}: {count}", flush=True)
    print(f"speech: {count}, {sizes[0] / 1e6:.1f} -> {sizes[1] / 1e6:.1f} MB")

    plain = sorted(f for f in SOUNDS.glob("*.wav") if not is_qoa(f))
    small = packed_by_godot(plain)
    known = json.loads((SOUNDS / "heard.json").read_text()) if (SOUNDS / "heard.json").exists() else {}
    count = {}
    with workers() as pool:
        for f, what, length in pool.map(short_one, ((f, small[f.name]) for f in plain), chunksize=4):
            kind = what.split(":")[0]
            count[kind] = count.get(kind, 0) + 1
            if what != "QOA": print(f"  {f.name}: {what}")
            if length: known[f.stem] = length
            else: known.pop(f.stem, None)
            if what == "QOA":
                note = Path(f"{f}.import"); note.write_text(note.read_text().replace("compress/mode=0", "compress/mode=2"))
            elif what.startswith("Vorbis"): f.unlink(); Path(f"{f}.import").unlink(missing_ok=True)
    known |= {f.stem: heard(read(f)) for f in SOUNDS.glob("*.wav") if is_qoa(f)} # also of one that somebody has replaced
    write_heard(known)
    print(f"short sounds: {count}. Now let Godot import them: $GODOT --headless --path game --import")


def write_heard(known): (SOUNDS / "heard.json").write_text("{\n" + ",\n".join(f'  "{k}": {v}' for k, v in sorted(known.items())) + "\n}\n")


# ---- the proof ----

def compare(job):
    name, before, after, y = job
    if before.read_bytes() == after.read_bytes() and y is None: return name, "same", None, []
    m, bad = right(read(before), read(after) if y is None else y, before.suffix == ".wav" and bool(OFTEN.match(before.stem)))
    return name, "QOA" if y is not None else tag(after) or "?", m, bad


def group(name):
    own = Path(name).name
    return ("speech " + (name.split("/")[0] if "/" in name else "en")) if SPEECH.match(own) else "short sounds" if own.endswith(".wav") else "music" if own.startswith("music") else "loops and long sounds"


def check(top, rows):
    os.nice(10)
    before = {str(f.relative_to(top)): f for f in sorted(top.rglob("*")) if f.suffix in (".ogg", ".wav")}
    wrong, jobs, packed = [], [], [f for f in SOUNDS.glob("*.wav") if is_qoa(f)]
    small = packed_by_godot(packed)
    for name, f in before.items():
        now = SOUNDS / name
        if not now.exists(): now = now.with_suffix(".ogg")
        if not now.exists(): wrong.append(f"{name} is gone"); continue
        jobs.append((name, f, now, small.get(now.name) if now.suffix == ".wav" else None))
    known = json.loads((SOUNDS / "heard.json").read_text()) if (SOUNDS / "heard.json").exists() else {}
    found = []
    with workers() as pool:
        for (name, f, now, y), (_, how, m, bad) in zip(jobs, pool.map(compare, jobs, chunksize=8)):
            found.append((name, how, f.stat().st_size, now.stat().st_size, m))
            if bad: wrong.append(f"{name}: {', '.join(bad)} {m}")
            if f.suffix == ".wav" and how != "same" and known.get(f.stem) != heard(read(f)): wrong.append(f"{name}: heard.json says {known.get(f.stem)} s and the file from before {heard(read(f))} s")
    if rows:
        with open(rows, "w", newline="") as out:
            w = csv.writer(out); w.writerow(["file", "how", "before", "after", *FIELDS])
            for name, how, a, b, m in found: w.writerow([name, how, a, b, *([m[k] for k in FIELDS] if m else [""] * len(FIELDS))])
    groups = {}
    for row in found: groups.setdefault(group(row[0]), []).append(row)
    for name, those in sorted(groups.items()):
        ms = [r[4] for r in those if r[4]]
        kinds = {}
        for r in those: kinds[r[1]] = kinds.get(r[1], 0) + 1
        line = f"{name:22} {len(those):5} files {sum(r[2] for r in those) / 1e6:7.2f} MB before, now " + ", ".join(f"{k} {v}" for k, v in sorted(kinds.items()))
        if ms:
            line += "".join(f"\n    {label:36} middle {np.median([m[k] for m in ms]):7.2f}   worst {max((m[k] for m in ms), key=lambda v: v if k != 'loud' else abs(v)):7.2f}" for k, label in (("noise", "noise over the mask, dB"), ("middle", "the same, 2 to 8 kHz"), ("oft", "moments with a band over it, %"), ("moment", "worst moment of 12 ms, dB"), ("spectrum", "distance of the spectra 2 to 8 kHz, dB"), ("loud", "loudness, LU")))
        print(line)
    for w in wrong: print("FAIL", w)
    print(f"limits: {LIMITS}")
    print("SMALLER PASS" if not wrong else f"SMALLER FAIL {len(wrong)}")
    return bool(wrong)


def main():
    words = [a for a in sys.argv[1:] if not a.startswith("--rows=")]
    rows = next((a[7:] for a in sys.argv[1:] if a.startswith("--rows=")), None)
    if not words: return work()
    if words[0] == "--check" and len(words) == 2: return check(Path(words[1]).resolve(), rows)
    if words[0] == "--pictures" and len(words) == 3 and rows:
        import smaller_pictures
        return smaller_pictures.draw(Path(words[1]).resolve(), Path(words[2]), rows)
    if words[0] == "--heard" and len(words) == 2:
        return write_heard({f.stem: heard(read(f)) for f in Path(words[1]).glob("*.wav") if (SOUNDS / f"{f.stem}.ogg").exists() or (SOUNDS / f.name).exists() and is_qoa(SOUNDS / f.name)})
    sys.exit(__doc__)


if __name__ == "__main__": sys.exit(main())
