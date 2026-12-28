"""The music of the battle in numbers: docs/battle-music.md. It needs ffmpeg, numpy, scipy, soundfile and pyloudnorm.

  score.py table                 measures every part of every piece again and writes data/game/music.csv
  score.py layers FOLDER         makes the layers: a deep blow, a swell, a long low tone, and big drums in the time of each battle piece
  score.py mix LINE OUT.ogg [from=SECONDS] [for=SECONDS] [sea]     plays what `speedtest music ... line=LINE` has written down
  score.py joins LINE            whether one hears where bars were joined
  score.py picture LINE OUT.png  the line of the music over a match: what happened above, what was played below
"""
import csv, subprocess, sys
from functools import cache
from pathlib import Path

import numpy as np

HOME = Path(__file__).resolve().parents[2]
SOUNDS, TABLE = HOME / 'game/sounds', HOME / 'data/game/music.csv'
RATE = 44100

# Piece: beats a minute, seconds of its first bar line, key, and its parts as (first bar, bar after the last, what it is good for).
# Tempo and first bar line come from beats.py and from folding all onsets on one bar; the borders from where the bars stop being like each other.
PIECES = {
    'music_calm0': (122.0, 0.037, 'C', [(0, 3, 'lead'), (3, 43, 'lead'), (43, 51, 'calm'), (51, 67, 'lead'), (67, 75, 'calm'), (75, 91, 'lead'), (91, 99, 'calm'), (99, 115, 'lead'), (115, 124, 'calm'), (124, 139, 'lead'), (139, 148, 'calm')]),
    'music_calm1': (120.0, 0.0, 'E', [(0, 8, 'calm'), (8, 16, 'low'), (16, 32, 'calm'), (32, 48, 'low'), (48, 57, 'calm'), (57, 76, 'lead'), (76, 84, 'lead'), (84, 88, 'low'), (88, 98, 'calm')]),
    'music_calm2': (113.0, 0.0, 'Dm', [(0, 8, 'lead'), (8, 16, 'calm'), (16, 28, 'low'), (28, 44, 'lead'), (44, 52, 'low'), (52, 60, 'calm'), (60, 85, 'lead'), (85, 92, 'calm')]),
    'music_fight0': (128.0, 0.0, 'Em', [(0, 4, 'open'), (4, 12, 'fight'), (12, 20, 'fight'), (20, 28, 'great'), (28, 36, 'fight'), (36, 44, 'fight'), (44, 52, 'fight'), (52, 68, 'great'), (68, 76, 'ahead'), (76, 84, 'ahead'), (84, 88, 'break'), (88, 107, 'ahead')]),
    'music_fight1': (172.0, 0.02, 'Am', [(1, 17, 'fight'), (17, 33, 'fight'), (33, 41, 'great'), (41, 49, 'break'), (49, 65, 'fight'), (65, 81, 'great'), (81, 97, 'great'), (97, 113, 'fight'), (113, 129, 'great'), (129, 137, 'great'), (137, 145, 'break')]),
    'music_fight2': (240 / 2.7098, 0.0, 'Bm', [(0, 10, 'great'), (10, 18, 'drums'), (18, 28, 'great'), (28, 36, 'drums'), (36, 46, 'great')]),
}


@cache
def load(name, folder=SOUNDS):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(Path(folder) / f'{name}.ogg'), '-ac', '2', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2)


def loudness(x):
    import pyloudnorm
    if len(x) < RATE * 0.4: return -99.0
    return max(-99.0, pyloudnorm.Meter(RATE).integrated_loudness(x))


def low_pass(x, hertz):
    """The same filter as Godot's: 12 dB for each octave."""
    from scipy.signal import butter, sosfilt
    return sosfilt(butter(2, hertz, fs=RATE, output='sos'), x, axis=0)


# ---- The table ----

def table():
    rows = []
    for name, (bpm, first, key, parts) in PIECES.items():
        x, bar = load(name), 240 / bpm
        spectrum = lambda a, lo, hi: float(np.sqrt((np.abs(np.fft.rfft(a.mean(1)))[(f := np.fft.rfftfreq(len(a), 1 / RATE)).searchsorted(lo):f.searchsorted(hi)] ** 2).sum()) / len(a))
        for start, end, use in parts:
            a = x[int((first + start * bar) * RATE):int((first + end * bar) * RATE)]
            total = spectrum(a, 20, 20000)
            share = lambda lo, hi: round(20 * np.log10(spectrum(a, lo, hi) / total))
            assert first + end * bar <= len(x) / RATE + 0.01, (name, end)
            rows.append([name, f'{bpm:.4f}'.rstrip('0').rstrip('.'), first, key, start, end, use, f'{loudness(a):.1f}', f'{loudness(low_pass(a, 260)):.1f}', share(20, 200), share(200, 2000), share(2000, 12000)])
    with open(TABLE, 'w', newline='') as f:
        out = csv.writer(f, lineterminator='\n')
        out.writerow('piece,tempo,first,key,from,to,use,loud,under,low,mid,high'.split(','))
        out.writerows(rows)
    print(TABLE, len(rows), 'parts')


# ---- The layers. Everything is made here, and nothing is a recording. ----

def band(x, low, high, order=2):
    from scipy.signal import butter, sosfilt
    if low: x = sosfilt(butter(order, low, 'high', fs=RATE, output='sos'), x, axis=0)
    if high: x = sosfilt(butter(order, high, 'low', fs=RATE, output='sos'), x, axis=0)
    return x


def hall(x, rng, seconds=2.2, wet=0.3, dark=2600):
    """A large room: noise that dies away, the high end of it sooner, different on both sides."""
    from scipy.signal import fftconvolve
    n = int(seconds * 1.6 * RATE)
    t = np.arange(n) / RATE
    tail = np.stack([band(rng.standard_normal(n), 90, dark) * np.exp(-6.9 * t / seconds) + 0.5 * band(rng.standard_normal(n), 1500, None) * np.exp(-16 * t / seconds) for _ in range(2)], 1)
    tail[:int(0.018 * RATE)] = 0
    tail /= np.sqrt((tail ** 2).sum(0))
    dry = np.stack([x, x], 1) if x.ndim == 1 else x
    out = np.zeros((len(dry) + n - 1, 2))
    out[:len(dry)] += dry * (1 - wet)
    for side in range(2): out[:, side] += fftconvolve(dry[:, side], tail[:, side]) * wet
    return out


def skin(rng, height, seconds, hard=1.0):
    """A big drum: the skin gives way when it is hit, so the tone falls. Its overtones are those of a round skin and no harmonics, and no two strokes are the same."""
    t = np.arange(int(seconds * RATE)) / RATE
    height *= rng.uniform(0.985, 1.015)
    out = np.zeros(len(t))
    for ratio, loud, fall in ((1, 1, 3.4), (1.59, 0.5, 7), (2.14, 0.32, 9), (2.30, 0.22, 10), (2.65, 0.2, 13), (2.92, 0.14, 15), (3.5, 0.10, 19)):
        f = height * ratio * rng.uniform(0.99, 1.01)
        out += loud * hard ** (ratio - 1) * np.sin(2 * np.pi * np.cumsum(f * (1 + 0.35 * hard * np.exp(-t * 32))) / RATE + rng.uniform(0, 0.5)) * np.exp(-t * fall * rng.uniform(0.9, 1.1))
    stick = band(rng.standard_normal(len(t)), 180, 1500 + 1500 * hard) * np.exp(-t * 85) * 0.7 * hard
    return np.tanh((out + stick) * 0.9) * np.minimum(t / 0.0015, 1)


def level(x, lufs):
    x = x * 10 ** ((lufs - loudness(x)) / 20)
    peak = np.abs(x).max()
    return x if peak < 0.89 else np.tanh(x / peak * 1.4) / np.tanh(1.4) * 0.89


def drums(name, rng):
    """Four bars in the time of a piece, made to be repeated: what rings at the end is laid over the beginning."""
    bpm = PIECES[name][0]
    beat = 60 / bpm
    pattern = {  # (beat, deep or high, how hard)
        'music_fight0': [(0, 0, 1), (1.5, 1, .45), (2.5, 0, .7), (3, 1, .5), (4, 0, .95), (5.5, 1, .45), (6.5, 0, .7), (7, 1, .5), (8, 0, 1), (9.5, 1, .45), (10.5, 0, .7), (11, 1, .5), (12, 0, .95), (13, 1, .5), (13.5, 1, .55), (14, 0, .75), (14.5, 1, .6), (15, 1, .7), (15.5, 1, .8)],
        'music_fight1': [(0, 0, 1), (3, 1, .5), (4, 0, .85), (6, 1, .45), (7, 1, .5), (8, 0, 1), (11, 1, .5), (12, 0, .85), (13, 1, .5), (14, 1, .6), (14.5, 1, .6), (15, 1, .7), (15.5, 1, .8)],
        'music_fight2': [(0, 0, 1), (1.5, 1, .4), (2, 0, .7), (3.5, 1, .5), (4, 0, .95), (5.5, 1, .4), (6, 0, .7), (6.5, 1, .4), (7, 1, .5), (7.5, 1, .55), (8, 0, 1), (9.5, 1, .4), (10, 0, .7), (11.5, 1, .5), (12, 0, .95), (13, 1, .5), (13.5, 1, .5), (14, 0, .75), (14.5, 1, .55), (15, 1, .65), (15.25, 1, .6), (15.5, 1, .75), (15.75, 1, .8)],
    }[name]
    whole = int(round(16 * beat * RATE))
    dry = np.zeros((whole + 6 * RATE, 2))
    for at, high, hard in pattern:
        for player in range(3):  # three people never hit together
            late = max(0, rng.normal(0.004, 0.005))
            one = skin(rng, (92 if high else 54) * (1 + 0.045 * (player - 1)), 1.1 if high else 1.8, hard) * hard * (0.55 if high else 0.8)
            a, left = int((at * beat + late) * RATE), 0.5 + 0.22 * (player - 1) * (-1 if high else 1)
            dry[a:a + len(one)] += one[:, None] * np.array([np.sqrt(left), np.sqrt(1 - left)])
    wet = hall(dry, rng, 1.7, 0.3)
    out = wet[:whole].copy()
    for start in range(whole, len(wet), whole):
        more = wet[start:start + whole]
        out[:len(more)] += more
    return level(band(out, 32, None), -18)


def blow(rng):
    """The air is drawn in for 1.2 s, and then something very large falls."""
    t = np.arange(int(1.2 * RATE)) / RATE
    air = np.stack([band(rng.standard_normal(len(t)), 250, 3800) for _ in range(2)], 1) * ((t / 1.2) ** 4)[:, None] * 0.16
    s = np.arange(int(3.2 * RATE)) / RATE
    deep = np.sin(2 * np.pi * np.cumsum(36 + 46 * np.exp(-s * 9)) / RATE) * np.exp(-s * 2.1)
    fall = sum(skin(rng, h, 3.2, 1.0) * a for h, a in ((43, .8), (57, .6), (71, .3))) + deep
    dust = band(rng.standard_normal(len(s)), 150, 1400) * np.exp(-s * 11) * 0.5
    out = np.zeros((int(5 * RATE), 2))
    out[:len(air)] += air
    big = hall(np.tanh((fall + dust) * 0.8), rng, 2.6, 0.35)
    big = big[:len(out) - len(air)]
    out[len(air):len(air) + len(big)] += big / np.abs(big).max() * 0.85
    out[-RATE // 2:] *= np.linspace(1, 0, RATE // 2)[:, None]
    return band(out, 26, None)


def low(rng, seconds=24):
    """A long low D like many bowed strings that breathe: twelve voices a little out of tune, and no two of them move together. It has no beginning and no end."""
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    whole = lambda f: round(f * seconds) / seconds  # so that every wave fits into the loop
    out = np.zeros((n, 2))
    for height, loud in ((36.71, .55), (73.42, 1), (110.0, .32), (146.83, .22)):
        for voice in range(6):
            f, side = whole(height * 2 ** (rng.normal(0, 5) / 1200)), rng.uniform(0.2, 0.8)
            breath = 0.65 + 0.35 * np.sin(2 * np.pi * whole(rng.uniform(0.08, 0.3)) * t + rng.uniform(0, 6.3))
            wave = sum(np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6.3)) / k ** 1.5 for k in range(1, 9) if f * k < 900)
            out += (wave * breath * loud)[:, None] * np.array([np.sqrt(side), np.sqrt(1 - side)])
    ring = np.fft.irfft(np.fft.rfft(rng.standard_normal((n, 2)), axis=0) * np.exp(-((np.fft.rfftfreq(n, 1 / RATE)[:, None] - 160) / 130) ** 2), n, axis=0)
    return level(out / np.abs(out).max() + ring / np.abs(ring).max() * 0.05, -20)


def layers(folder):
    import soundfile
    Path(folder).mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(1)
    made = {'music_blow': blow(rng), 'music_low': low(rng)} | {name.replace('fight', 'drums'): drums(name, rng) for name in PIECES if 'fight' in name}
    for name, x in made.items():
        wav = Path(folder) / f'{name}.wav'
        soundfile.write(wav, x, RATE, subtype='PCM_16')
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(wav), '-c:a', 'libvorbis', '-q:a', '5', '-fflags', '+bitexact', '-flags:a', '+bitexact', str(wav.with_suffix('.ogg'))], check=True)
        print(f'{name}: {len(x) / RATE:.4f} s, {loudness(x):.1f} LUFS, peak {20 * np.log10(np.abs(x).max()):.1f} dB, {wav.with_suffix(".ogg").stat().st_size // 1024} KB')


# ---- The mix ----

@cache
def read(line):
    voices, rest = {}, {'R': [], 'C': [], 'B': [], 'T': [], 'S': []}
    for one in open(line):
        kind, *cells = one.rstrip('\n').split(' ')
        if kind == 'V': voices.setdefault((int(cells[1]), int(cells[2]), cells[3]), []).append((float(cells[0]), float(cells[4]), float(cells[5]), float(cells[6]), float(cells[7])))
        else: rest[kind].append(cells)
    return {name: np.array(told) for name, told in voices.items()}, rest


def find(name, folder):
    """A layer that is not in the game yet lies in a folder of its own."""
    return load(name, folder) if folder and (Path(folder) / f'{name}.ogg').exists() else load(name)


def sweep(x, cut):
    """A low-pass that moves: a two-pole filter that is worked out anew every 64 samples."""
    from scipy.signal import butter, sosfilt
    if cut.min() > 19000: return x
    out, state = np.empty_like(x), np.zeros((1, 2, 2))
    for a in range(0, len(x), 256):
        out[a:a + 256], state = sosfilt(butter(2, min(20000, float(cut[a])), fs=RATE, output='sos'), x[a:a + 256], axis=0, zi=state)
    return out


def render(line, start, long, folder=None):
    """The line as it sounds. Every voice is laid down once, from its beginning to its end, so a join that is late would be heard."""
    voices, _ = read(line)
    out = np.zeros((int(long * RATE), 2))
    for (slot, _, name), told in voices.items():
        told = told[(told[:, 0] >= start - 0.2) & (told[:, 0] <= start + long + 0.2)]
        if len(told) < 2 or told[:, 2].max() <= 0: continue
        x, pitch = find(name, folder), told[0, 4]
        a, b = max(0, int((told[0, 0] - start) * RATE)), min(len(out), int((told[-1, 0] - start) * RATE))
        if b - a < 2: continue
        t = start + np.arange(a, b) / RATE
        at = told[0, 1] + (t - told[0, 0]) * pitch
        place = at * RATE
        if slot in (2, 3): place = place % len(x)  # loops
        whole = np.floor(place).astype(int)
        part = (place - whole)[:, None]
        good = whole < len(x) - 1
        piece = np.where(good[:, None], x[np.minimum(whole, len(x) - 1)] * (1 - part) + x[np.minimum(whole + 1, len(x) - 1) if slot not in (2, 3) else (whole + 1) % len(x)] * part, 0) if pitch != 1 or slot in (2, 3) else np.where(good[:, None], x[np.minimum(np.round(place).astype(int), len(x) - 1)], 0)
        gain = np.interp(t, told[:, 0], told[:, 2])
        out[a:b] += sweep(piece, np.interp(t, told[:, 0], told[:, 3])) * gain[:, None]
    return out


def mix(line, to, *more):
    said = dict(m.split('=') for m in more if '=' in m)
    start, long = float(said.get('from', 0)), float(said.get('for', 120))
    x = render(line, start, long, said.get('layers'))
    if 'sea' in more:
        surf = load('surf')
        x += np.resize(surf, x.shape) * 10 ** (-9 / 20)
    x *= min(1, 0.95 / np.abs(x).max())
    fade = int(1.5 * RATE)
    x[-fade:] *= np.linspace(1, 0, fade)[:, None]
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '5', to], input=x.astype(np.float32).tobytes(), check=True)
    print(f'{to}: {long:.0f} s, {loudness(x):.1f} LUFS, {Path(to).stat().st_size / 1e6:.2f} MB')


def joins(line, *more):
    """Whether one hears that something was joined: how much quieter the 0.1 s before and after each join are than the bars around it, and how far the first beat is from the bar line."""
    said = dict(m.split('=') for m in more if '=' in m)
    _, rest = read(line)
    late, dips, names = [], [], []
    for time, cue, piece, bar, what, *_ in rest['B']:
        if what not in ('jumps', 'goes') or cue == 'Build': continue
        x = render(line, (t := float(time)) - 2, 4, said.get('layers')).mean(1)
        # `line` tells of a join a moment after its bar line.
        true = 2 - (float(bar) - round(float(bar))) * 240 / PIECES[piece][0]
        e = np.sqrt(np.convolve(x ** 2, np.ones(1764) / 1764, 'same'))[::88]
        near = e[int((true - 0.1) * RATE / 88):int((true + 0.12) * RATE / 88)]
        names.append(f'{int(t) // 60}:{t % 60:04.1f} {cue} {piece} {round(float(bar))}')
        dips.append(20 * np.log10(near.min() / np.median(e) + 1e-6))
        rise = np.maximum(0, np.diff(np.log(np.sqrt(np.convolve(band(x, 1500, None) ** 2, np.ones(220) / 220, 'same'))[::44] + 1e-5)))
        window = rise[int((true - 0.05) * RATE / 44):int((true + 0.06) * RATE / 44)]
        late.append((window.argmax() * 44 / RATE - 0.05) * 1000)
    for n in np.argsort(dips)[:8]: print(f'  {dips[n]:.0f} dB, first beat {late[n]:.0f} ms: {names[n]}')
    print(f'{len(dips)} joins. Quietest moment around each: median {np.median(dips):.1f} dB, worst {min(dips):.1f} dB. First beat after the bar line: median {np.median(late):.0f} ms, nine of ten between {np.percentile(late, 5):.0f} and {np.percentile(late, 95):.0f} ms')


# ---- The picture ----

COLOURS = {'Build': '#6fa8b8', 'Scout': '#4f8f7c', 'Night': '#46508c', 'Sea': '#2f78b7', 'After': '#dfe6ea', 'Comes': '#d9a441', 'Fight': '#d9692f', 'Ahead': '#e8c53a', 'Brink': '#7a3b5e', 'Giant': '#5b2a86', 'Last': '#ff3d6e'}
NAMES = {'music_calm0': 'Happy Bee - Surf', 'music_calm1': 'Surf Inspector', 'music_calm2': 'Kool Kats', 'music_fight0': 'Hotrock', 'music_fight1': 'Ready Aim Fire', 'music_fight2': 'Volatile Reaction'}


def _curve(job):
    line, start, long, folder = job
    from scipy.ndimage import uniform_filter1d
    import pyloudnorm
    before = min(start, 6)
    x = render(line, start - before, long + before + 3, folder)
    for one in pyloudnorm.Meter(RATE)._filters.values():
        for side in range(2): x[:, side] = one.apply_filter(x[:, side])
    e = uniform_filter1d((x ** 2).sum(1), 3 * RATE, mode='nearest')[before * RATE::RATE][:long]
    return np.maximum(-60, -0.691 + 10 * np.log10(e + 1e-12))


def curve(line, folder=None):
    """Loudness over 3 seconds, for each second of the line."""
    from concurrent.futures import ProcessPoolExecutor
    voices, rest = read(line)
    for _, _, name in voices: find(name, folder)  # once, before the others begin: they share it
    end = int(float(rest['R'][-1][0]))
    with ProcessPoolExecutor(3) as pool: return np.concatenate(list(pool.map(_curve, [(line, a, min(240, end - a), folder) for a in range(0, end, 240)])))


def picture(line, to, *more):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    said = dict(m.split('=') for m in more if '=' in m)
    voices, rest = read(line)
    R = np.array([[float(c) for c in r] for r in rest['R']])
    t, end = R[:, 0] / 60, R[-1, 0] / 60
    fig, ax = plt.subplots(4, 1, figsize=(20, 11), sharex=True, gridspec_kw={'height_ratios': [3, 1.1, 3.4, 2.4], 'hspace': 0.12}, facecolor='#f7f4ee')
    for a in ax:
        a.set_facecolor('#fffdf8')
        for side in ('top', 'right'): a.spines[side].set_visible(False)
    ax[0].fill_between(t, R[:, 1], color='#c8472b', alpha=.75, lw=0)
    ax[0].fill_between(t, np.minimum(R[:, 3] / 25, 620), color='#d9a441', alpha=.35, lw=0)
    ax[0].set_ylim(0, 780)
    ax[0].set_ylabel('The match')
    def spans(values):
        edges = np.flatnonzero(np.diff(np.r_[0, values.astype(int), 0]))
        return zip(edges[::2], edges[1::2])
    for column, colour, height, word in ((R[:, 4] >= 0, '#2f78b7', 735, 'sea comes'), (R[:, 5] > 0, '#1d1d1d', 672, 'big weapon'), (R[:, 6] > 0, '#5b2a86', 609, 'giant'), (R[:, 7] > 0, '#46508c', 546, 'night')):
        for a, b in spans(column): ax[0].plot([t[a], t[min(b, len(t) - 1)]], [height, height], color=colour, lw=6, solid_capstyle='butt')
        if column.any(): ax[0].text(end * 1.004, height, word, color=colour, va='center', fontsize=11)
    ax[0].text(end * 1.004, 300, 'shots and\nlosses', color='#c8472b', va='center', fontsize=11)
    ax[0].text(end * 1.004, 120, 'an army\non its way', color='#a87a22', va='center', fontsize=11)
    cues = [(float(c[0]) / 60, c[1]) for c in rest['C']] + [(end, '')]
    for (a, cue), (b, _) in zip(cues, cues[1:]):
        ax[1].barh(0, b - a, left=a, height=1, color=COLOURS[cue], edgecolor='#f7f4ee', lw=1.5)
        if (b - a) / end > 0.014: ax[1].text((a + b) / 2, 0, cue, ha='center', va='center', fontsize=10, rotation=0 if (b - a) / end > 0.032 else 90, color='#222' if cue in ('After', 'Ahead', 'Comes') else 'white')
        ax[0].axvline(a, color='#00000018', lw=1)
        ax[2].axvline(a, color='#00000018', lw=1)
    on = None
    for at, what in [(float(s[0]) / 60, s[1]) for s in rest['S']] + [(end, 'no-drums')]:
        if what == 'weapon': ax[1].plot(at, 0.62, 'v', color='#1d1d1d', ms=9, clip_on=False)
        elif what == 'drums': on = at
        elif on is not None: ax[1].barh(-0.41, at - on, left=on, height=0.18, color='#7d120c'); on = None
    ax[1].text(end * 1.004, 0.55, 'a big weapon', color='#1d1d1d', va='center', fontsize=11)
    ax[1].text(end * 1.004, -0.41, 'big drums', color='#7d120c', va='center', fontsize=11)
    ax[1].set_ylim(-0.5, 0.75)
    ax[1].set_yticks([])
    ax[1].set_ylabel('It tells')
    lanes = list(NAMES) + ['drums', 'low', 'blow']
    ink = ['#6fa8b8', '#4f8f7c', '#7a9c58', '#d9692f', '#b5281f', '#5b2a86', '#8a6d3b', '#3d5a80', '#1d1d1d']
    for (_, _, name), told in voices.items():
        lane = lanes.index(name) if name in lanes else lanes.index(name[6:].rstrip('012'))
        bright = np.clip(np.log2(told[:, 3] / 250) / np.log2(20000 / 250), 0, 1)
        thick = 0.44 * np.clip(told[:, 2], 0, 1) ** 0.7
        ax[2].fill_between(told[:, 0] / 60, -lane - thick, -lane + thick, color=ink[lane], alpha=.28, lw=0)
        ax[2].fill_between(told[:, 0] / 60, -lane - thick * bright, -lane + thick * bright, color=ink[lane], lw=0)
        if name == 'music_blow': ax[2].plot(told[0, 0] / 60 + 0.02, -lane, 'v', color='#1d1d1d', ms=7)
    ax[2].set_yticks([-n for n in range(len(lanes))], [NAMES.get(n, {'drums': 'made: big drums', 'low': 'made: low tone', 'blow': 'made: blow'}.get(n)) for n in lanes], fontsize=11)
    ax[2].set_ylim(-len(lanes) + 0.45, 0.6)
    ax[2].text(end * 1.004, -1, 'dark: what is\nleft of it by\nthe filter\n\nheight:\nloudness', fontsize=11, va='top', color='#444')
    if 'before' in said:
        old = curve(said['before'], said.get('layers'))
        ax[3].plot(np.arange(len(old)) / 60, old, color='#999', lw=1, label='before')
    new = curve(line, said.get('layers'))
    ax[3].plot(np.arange(len(new)) / 60, np.maximum(new, -50), color='#1c4e63', lw=1.6, label='now')
    ax[3].set_ylim(-50, -10)
    ax[3].set_ylabel('Music, LUFS')
    ax[3].legend(loc='lower right', frameon=False, ncol=2)
    ax[3].set_xlabel('Minutes')
    ax[3].set_xlim(0, end)
    fig.suptitle('What happened in the match, and what was played', fontsize=18, x=0.125, ha='left', y=0.93)
    fig.savefig(to, dpi=80, bbox_inches='tight', facecolor=fig.get_facecolor())
    for name, c in (('before', old if 'before' in said else None), ('now', new)):
        if c is not None: print(f'{name}: over the whole match {10 * np.log10(np.mean(10 ** (c / 10))):.1f} LUFS, tenths ' + ' '.join(f'{v:.0f}' for v in np.percentile(c, range(0, 101, 10))) + f', silence {np.mean(c < -45):.0%}, loudest 3 s {c.max():.1f}')


if __name__ == '__main__':
    what, rest = (sys.argv[1] if len(sys.argv) > 1 else ''), sys.argv[2:]
    if what == 'table': table()
    elif what == 'layers' and rest: layers(rest[0])
    elif what == 'mix' and len(rest) > 1: mix(*rest)
    elif what == 'joins' and rest: joins(*rest)
    elif what == 'picture' and len(rest) > 1: picture(*rest)
    else: sys.exit(__doc__)
