"""Builds what is heard from the building when a weapon of mass destruction is started, and the alarm that can go on for as long as it has to.
   starts.py             build all        starts.py start_gun0 alarm     build only these
No recordings are needed here: the layers are finished files of game/sounds, and tones that are calculated. Everything is in mono, only the alarm keeps its two sides.
The files go to $SOUND_SOURCES/out (default ~/sound-sources/out), from there install.sh takes them. Also writes starts_sources.tsv: which finished files are in a sound,
and which recordings those were made from."""
import io, os, subprocess, sys, numpy as np, soundfile as sf, librosa
from scipy.ndimage import map_coordinates
from scipy.signal import butter, sosfilt, fftconvolve
HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(HERE, '../../../game/sounds/')
B = os.environ.get('SOUND_SOURCES', os.path.expanduser('~/sound-sources')); R = 44100
used = {}; NOW = None

def src(name, start=0, dur=None, speed=1.0):
    """A piece of a finished sound. speed below 1 makes it slower and deeper."""
    f = GAME + name; used.setdefault(NOW, {})[name] = 1
    x, r = sf.read(f, always_2d=True); assert r == R
    x = x.mean(1)[int(start * R):None if dur is None else int((start + dur) * R)]
    return x if speed == 1 else librosa.resample(x, orig_sr=R * speed, target_sr=R, res_type='soxr_hq')

def cut(x, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=R, output='sos'), x)
def level(x, db): return x * 10 ** (db / 20) / (np.sqrt(np.convolve(x ** 2, np.ones(2205) / 2205, 'same').max()) + 1e-9)
def fade(x, a=0.005, b=0.05):
    n, m = int(a * R), int(b * R); x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5; return x
def lay(length, *layers):
    out = np.zeros(int(length * R))
    for at, x in layers:
        s = int(at * R); n = min(len(x), len(out) - s); out[s:s + n] += x[:n]
    return out
def time(seconds): return np.arange(int(seconds * R)) / R
def along(n, points): return np.interp(np.arange(n) / R, *zip(*points))
def shape(x, points): return x * along(len(x), points)
def tone(hz, parts, seed=0):
    """A tone whose pitch follows hz (one value for each sample). parts: how strong each overtone is."""
    p = 2 * np.pi * np.cumsum(hz) / R; start = np.random.default_rng(seed).uniform(0, 6.28, len(parts))
    return sum(a * np.sin(k * p + s) * (k * hz < 16000) for k, (a, s) in enumerate(zip(parts, start), 1))
def steady(x, seconds=0.25):
    """Takes out the slow swells of a recording, so that only the curve given to it decides how loud it is."""
    n = int(seconds * R); e = np.sqrt(np.convolve(np.pad(x ** 2, n, 'reflect'), np.hanning(n) / np.hanning(n).sum(), 'same')[n:-n]); return x / (e + e.max() * 0.03)
def glide(x, speed):
    """Plays a loop with a speed that changes from sample to sample, like an engine that runs up."""
    return map_coordinates(x, [np.cumsum(speed) % (len(x) - 1)], order=3, mode='grid-wrap')
def hall(x, seconds, mix, dark=3500, seed=3):
    n = int(seconds * R); tail = cut(np.random.default_rng(seed).standard_normal(n) * np.exp(-6.9 * np.arange(n) / n), 'lp', dark)
    wet = fftconvolve(x, tail)[:len(x)]; return x + wet / (np.abs(wet).max() + 1e-9) * np.abs(x).max() * mix
def finish(x, drive, end):
    """A little saturation, nothing below 28 Hz, and silence at both ends."""
    x = np.tanh(x / np.abs(x).max() * drive) / np.tanh(drive); x = fade(cut(x, 'hp', 28), 0.004, end); return x / np.abs(x).max() * 0.89

def hammer():
    # The ground station of the satellite: data chirps go up, the dish turns after them, clamps let go, and far above the rods come loose.
    rng = np.random.default_rng(11); chirps = np.zeros(int(6.5 * R))
    for at, count in (0.02, 9), (1.25, 7), (2.45, 11):
        for k in range(count):
            t = time(0.055); f = rng.choice([1250, 1500, 1870, 2240, 2800]); s = int((at + k * 0.075) * R)
            chirps[s:s + len(t)] += (np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t)) * np.sin(np.pi * t / 0.055) ** 0.5
    n = int(3.0 * R); dish = tone(along(n, [(0, 90), (0.5, 310), (2.3, 330), (3.0, 120)]), [1, 0.6, 0.5, 0.25, 0.3, 0.1, 0.15]) * (1 + 0.3 * np.sin(2 * np.pi * 23 * time(3.0)[:n]))
    dish = level(fade(cut(dish, 'bp', [180, 2600]), 0.15, 0.3), -20)
    clamp, second = level(fade(src('lock0.wav'), 0.002, 0.3), -12), level(fade(src('lock1.wav', speed=0.8), 0.002, 0.4), -9)
    n = int(2.6 * R); fall = tone(along(n, [(0, 2900), (2.6, 700)]), [1, 0.15]) * np.linspace(0, 1, n) ** 0.5; fall = level(fade(fall, 0.3, 1.2), -21)
    x = lay(6.5, (0, level(chirps, -15)), (0.35, dish), (2.6, clamp), (3.35, second), (3.75, fall))
    return finish(hall(x, 1.6, 0.35), 1.4, 1.2)

def gun():
    # The turret of the giant gun: a motor turns it, it locks with a blow, and the banks charge with a whine that climbs and climbs.
    n = int(2.6 * R); motor = tone(along(n, [(0, 40), (0.35, 96), (2.1, 104), (2.6, 45)]), [1, 0.8, 0.7, 0.6, 0.4, 0.35, 0.2, 0.2, 0.1, 0.1])
    motor = level(fade(cut(motor, 'lp', 1100), 0.03, 0.2), -13); gears = level(fade(cut(src('lock1.wav', 0, 0.8, 0.33), 'lp', 1500), 0.05, 0.3), -14)
    bolt = level(fade(src('lock1.wav', speed=0.62), 0.002, 0.6), -7)
    n = int(5.0 * R); t = time(5.0); f = 110 * (5200 / 110) ** ((t / 5.0) ** 0.85)
    whine = tone(f, [1, 0.45, 0.3, 0.12, 0.1]) * (1 + 0.25 * np.sin(2 * np.pi * np.cumsum(8 + 5 * t) / R)); whine = level(shape(whine, [(0, 0.15), (1, 0.6), (4.2, 1), (4.75, 0.9), (5.0, 0)]), -14)
    mains = level(shape(tone(np.full(n, 100.0), [1, 0.5, 0.6, 0.3, 0.4, 0.2, 0.2]), [(0, 0), (4.5, 1), (5.0, 0)]), -17)
    rng = np.random.default_rng(12); sparks = np.zeros(n)
    for at in np.sort(rng.uniform(0, 1, 34) ** 0.6) * 4.7: s = int(at * R); k = min(700, n - s); sparks[s:s + k] += rng.standard_normal(k) * np.exp(-np.arange(k) / 130) * rng.uniform(0.3, 1)
    sparks = level(cut(sparks, 'hp', 2500), -21)
    x = lay(8, (0, motor), (0, gears), (2.35, bolt), (2.7, whine), (2.7, mains), (2.7, sparks), (7.62, level(fade(src('lock0.wav', 0.3, speed=1.2), 0.004, 0.2), -16)))
    return finish(hall(x, 1.2, 0.25), 1.6, 0.35)

def sun():
    # The mirror opens like a flower: a row of light clicks, each leaf rings a step higher, and the light that gathers becomes a warm chord.
    x = np.zeros(int(7.5 * R)); steps = [0, 4, 7, 11, 12, 16, 19, 23, 24, 28, 31, 35]; rng = np.random.default_rng(13)
    for k, up in enumerate(steps):
        f = 293.7 * 2 ** (up / 12); t = time(3.0)
        leaf = sum(a * np.sin(2 * np.pi * f * m * t + rng.uniform(0, 6.28)) * np.exp(-t / d) for m, a, d in ((1, 1, 0.9), (2.76, 0.35, 0.35), (5.4, 0.18, 0.12)))
        tick = rng.standard_normal(500) * np.exp(-np.arange(500) / 60); leaf[:500] += cut(tick, 'hp', 3000) * 0.5
        s = int((0.02 + k * 0.24) * R); leaf = fade(leaf, 0.001, 0.5) * (1 - 0.035 * k); m = min(len(leaf), len(x) - s); x[s:s + m] += leaf[:m]
    x = level(x, -14); t = time(6.4); chord = 0
    for k, up in enumerate((0, 7, 12, 16, 19, 24, 28)):
        for off in (-0.12, 0.09): chord = chord + np.sin(2 * np.pi * 146.8 * 2 ** ((up + off) / 12) * t + k) * np.clip((t - k * 0.35) / 1.6, 0, 1) / (1 + 0.25 * k)
    chord = level(shape(chord, [(0, 0), (3.6, 1), (4.6, 1), (6.4, 0)]), -12)
    beam = level(shape(cut(src('sunbeam.ogg', 0, 5.6), 'hp', 500), [(0, 0), (2.8, 1), (3.6, 0.8), (5.6, 0)]), -23)
    return finish(hall(lay(7.5, (0, x), (1.0, chord), (1.7, beam)), 2.6, 0.4, 6000), 1.2, 1.6)

def storm():
    # The weather machine: a blow of thunder at once, a huge fan runs up and the wind turns round and round with it, then thunder rolls and the first rain comes down.
    first, far, near = level(fade(src('thunder2.ogg', 0.42, 1.5, 0.9), 0.003, 0.6), -6), level(fade(src('thunder1.ogg', 0.4, 2.6, 0.7), 0.3, 1.5), -13), level(fade(src('thunder0.ogg', 0.3, 3.2, 0.7), 0.3, 2.5), -8)
    noise = steady(src('sandstorm.ogg', 0, 8.2)); t = time(8.2)[:len(noise)]; turn = 0.5 - 0.5 * np.cos(2 * np.pi * np.cumsum(0.35 + 0.09 * t) / R)
    low, mid, high = cut(noise, 'bp', [150, 420]), cut(noise, 'bp', [420, 1000]), cut(noise, 'bp', [1000, 2600]) * 1.6
    wind = low * (1 - turn) + mid * np.sin(np.pi * turn) + high * turn; wind = wind * (0.25 + 0.75 * turn); wind = level(shape(wind, [(0, 0.5), (2.5, 0.8), (5, 1), (8.2, 0.3)]), -14)
    n = int(7.5 * R); fan = tone(along(n, [(0, 28), (3.5, 118), (6, 126), (7.5, 80)]), [1, 0.8, 0.9, 0.4, 0.5, 0.2, 0.2]); fan = level(shape(fan, [(0, 0), (0.5, 0.8), (3.5, 1), (5.5, 0.7), (7.5, 0)]), -14)
    rain = level(shape(cut(src('rain.ogg', 0, 6), 'hp', 700), [(0, 0), (3, 1), (4.2, 0.9), (6, 0)]), -23)
    return finish(shape(lay(8.5, (0, first), (0.1, wind), (0.2, fan), (2.5, rain), (2.7, far), (4.7, near)), [(0, 1), (6.5, 1), (8.5, 0)]), 1.5, 1.5)

def bomber():
    # Four engines start one after another: a starter whines, the cylinders cough, catch, and then all four run up together.
    rng = np.random.default_rng(15); L = 9.0; x = np.zeros(int(L * R)); loop = steady(src('bomber.ogg'), 0.4)
    for k, at in enumerate((0.0, 1.1, 2.0, 2.8)):
        n = int((L - at) * R); catch = 0.75 + 0.1 * k; top = 25.5 + 0.9 * k
        crank = tone(along(int(0.9 * R), [(0, 240), (0.7, 620), (0.9, 500)]), [1, 0.5, 0.4, 0.2]); x[int(at * R):int(at * R) + len(crank)] += level(fade(crank, 0.04, 0.2), -16 - k)
        rate = along(n, [(0, 5), (0.3, 7), (catch, 9), (catch + 1.2, top * 0.6), (6.2 - at, top), (L - at, top * 1.04)]); beat = np.cumsum(rate) / R
        hits = np.flatnonzero(np.diff(np.floor(beat)) > 0); cough = np.zeros(n); early = hits / R < catch
        for h, e in zip(hits, early):  # each blow of the exhaust; before the engine catches some of them fail
            if e and rng.random() < 0.3: continue
            m = min(2600, n - h); cough[h:h + m] += (rng.standard_normal(m) * 0.6 + 2.2 * np.sin(2 * np.pi * 85 * np.arange(m) / R)) * np.exp(-np.arange(m) / (700 if e else 450)) * rng.uniform(0.6, 1)
        cough = level(shape(cut(cough, 'lp', 1400) + 1.5 * cut(cough, 'bp', [500, 2500]), [(0, 0.8), (catch, 1), (catch + 1.5, 0.55), (L - at, 0.35)]), -13 - 0.7 * k)
        run = glide(loop, along(n, [(0, 0.3), (catch, 0.36), (catch + 1.5, 0.6), (6.2 - at, 0.95 + 0.025 * k), (L - at, 1.0 + 0.025 * k)])); run = np.roll(run, k * 40000)
        run = level(shape(run, [(0, 0), (catch - 0.1, 0), (catch + 0.6, 0.5), (6.3 - at, 1), (L - at, 0.9)]), -14)
        s = int(at * R); x[s:s + n] += cough + run
    return finish(shape(x, [(0, 1), (7.4, 1), (L, 0)]), 1.5, 1.2)

def ash():
    # The furnace is opened: steam shoots out of the valves, a heavy lid moves, and something dark and gritty rolls out of the ground.
    rng = np.random.default_rng(16); n = int(2.2 * R); steam = cut(cut(rng.standard_normal(n), 'hp', 3000), 'lp', 9000)
    steam = level(shape(steam, [(0, 0), (0.02, 1), (0.5, 0.75), (1.3, 0.35), (2.2, 0)]), -15)
    lid = level(fade(src('gates0.ogg', 0.9, 1.2, 0.55), 0.05, 0.8), -15); blow = level(fade(cut(src('launch0.ogg', 1.05, 2.5, 0.6), 'lp', 200), 0.01, 2), -9)
    n = int(7.4 * R); dark = steady(cut(src('sandstorm.ogg', 0, 4.4, 0.5), 'lp', 260)); dark = dark[:n]; t = time(8.8)[:len(dark)]
    dark = level(shape(dark * (1 + 0.22 * np.sin(2 * np.pi * np.cumsum(11 + 2 * np.sin(1.3 * t)) / R)), [(0, 0), (2.2, 0.8), (4.4, 1), (7.4, 0)]), -9)
    grit = np.zeros(n)
    for at in rng.beta(2.2, 2.2, 1500) * 7.2: s = int(at * R); m = min(260, n - s); grit[s:s + m] += rng.standard_normal(m) * np.exp(-np.arange(m) / 45) * rng.uniform(0.1, 1) ** 2
    grit = level(cut(grit, 'bp', [1500, 7000]), -24)
    return finish(shape(lay(8.5, (0, steam), (0.25, lid), (0.9, blow), (0.9, dark), (0.9, grit)), [(0, 1), (6, 1), (8.5, 0)]), 1.7, 1.6)

def swarm():
    # Forty-four small motors start one after another, no two at the same pitch, and the whole cloud lifts off.
    rng = np.random.default_rng(17); L = 7.5; x = np.zeros(int(L * R)); starts = np.sort(np.r_[0.01, 0.12, 0.25, rng.uniform(0.3, 3.6, 41)])
    for k, at in enumerate(starts):
        n = int((L - at) * R); t = np.arange(n) / R; f = rng.uniform(250, 520); wake = rng.uniform(0.25, 0.5)
        hz = f * (1 - 0.85 * np.exp(-t / wake)) * (1 + 0.012 * np.sin(2 * np.pi * rng.uniform(3, 7) * t + rng.uniform(0, 6))); hz *= along(n, [(0, 1), (max(0.1, 4.4 - at), 1), (5.4 - at, 1.22), (L - at, 1.12)])
        v = tone(hz, [1, 0.7, 0.55, 0.3, 0.3, 0.18, 0.12, 0.1], k) * (1 - np.exp(-t / 0.06)) * rng.uniform(0.5, 1)
        tick = rng.standard_normal(400) * np.exp(-np.arange(400) / 50); v[:400] += cut(tick, 'hp', 2000) * 2.5  # its lid springs open
        s = int(at * R); x[s:s + n] += v * (1.0 if k > 2 else 1.6) / (1 + 0.02 * k)
    x = level(cut(x, 'hp', 160), -12); air = level(shape(cut(rng.standard_normal(6 * R), 'bp', [900, 5000]), [(0, 0), (3.5, 1), (6, 0.4)]), -22)
    return finish(shape(lay(L, (0, x), (1.2, air)), [(0, 1), (5.2, 1), (6.4, 0.45), (L, 0)]), 1.3, 1.0)

# The siren of powers.py repeats itself every 2.6 / 0.74 - 0.5 s, on the sample. The first repeats still hold the rise and its echo, and after 14.8 s it fades out.
PERIOD, LOOP = 132896, int(6.5 * R)
def alarm():
    # Run this after powers.py alarm, which makes the one of 16 s. The alarm of powers.py without its end: the game plays it from the start and jumps from its last sample back to LOOP (6.5 s), as often as it has to.
    old = subprocess.run(['git', '-C', HERE, 'show', '0031164:game/sounds/alarm.ogg'], capture_output=True, check=True).stdout  # the one of 16 s, so that running this twice gives the same
    x, r = sf.read(io.BytesIO(old), always_2d=True); assert r == R and len(x) == 16 * R; used.setdefault(NOW, {})['alarm.ogg'] = 1
    end, n = LOOP + 2 * PERIOD, int(0.05 * R); ramp = np.linspace(0, 1, n)[:, None]; y = x[:end].copy()
    y[-n:] = y[-n:] * (1 - ramp) + x[LOOP - n:LOOP] * ramp; return y  # the last 50 ms melt into what stands before LOOP

MAKE = {'start_hammer0': hammer, 'start_gun0': gun, 'start_sun0': sun, 'start_storm0': storm, 'start_bomber0': bomber, 'start_ash0': ash, 'start_swarm0': swarm, 'alarm': alarm}
# These finished files have no rows of their own in the lists. The numbers are those of powers.py.
UNLISTED = {'thunder0.ogg': '520 and 1140', 'thunder1.ogg': '519 and 1140', 'thunder2.ogg': '522 and 1140', 'sunbeam.ogg': '6534, 2156, 5637 and 1140'}
LICENCE = 'Sonniss GameAudioGDC bundle licence (royalty-free, commercial use, no attribution needed)'
def origins(name):
    """What the lists say about a finished file: year, recording and licence."""
    if name in UNLISTED: return [['', f'recordings {UNLISTED[name]} of index/orig.tsv, see powers.py', LICENCE]]
    for tsv in 'powers', 'battle', 'sea':
        rows = [l.rstrip('\n').split('\t') for l in open(f'{HERE}/{tsv}_sources.tsv')]; rows = [r[1:4] for r in rows if r[0] == name.split('.')[0]]
        if rows: return rows
    raise SystemExit(f'no origin known for {name}')

if __name__ == '__main__':
    want = sys.argv[1:] or list(MAKE)
    for NOW in want: sf.write(f'{B}/out/{NOW}.wav', MAKE[NOW](), R, subtype='PCM_24' if NOW == 'alarm' else 'PCM_16'); print(NOW)
    notes = HERE + '/starts_sources.tsv'; old = [l for l in open(notes).read().splitlines()[1:] if l.split('\t')[0] not in want] if os.path.exists(notes) else []
    rows = old + [f'{n}\t\tcalculated in starts.py, no recording\t' for n in want if not used.get(n)] + [f'{n}\t{year}\t{path} (taken from the finished {f})\t{licence}' for n in want for f in used.get(n, {}) for year, path, licence in origins(f)]
    open(notes, 'w').write('sound\tsource year\tsource path\tlicence\n' + '\n'.join(sorted(rows)) + '\n')
