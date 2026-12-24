"""Rebuilds the sounds of the weapons of mass destruction from ~/sound-sources/dl into ~/sound-sources/out.
   powers.py            build all        powers.py nuke alarm     build only these
Each one is a few layers of recordings (number = line in index/orig.tsv; get.py --fetch gets them). Also writes powers_sources.tsv."""
import glob, os, sys, numpy as np, soundfile as sf, librosa
from scipy.signal import butter, sosfilt, fftconvolve
B = os.path.expanduser('~/sound-sources'); R = 44100
INDEX = [l.rstrip('\n').split('\t') for l in open(B + '/index/orig.tsv')]
used = {}; NOW = None

def raw(i, start=0, dur=None, speed=1.0):
    """A piece of a recording in stereo. speed below 1 makes it slower and deeper."""
    f = glob.glob(f'{B}/dl/{i}_*.flac')[0]; used.setdefault(NOW, set()).add(i)
    with sf.SoundFile(f) as s:
        s.seek(int(start * s.samplerate)); x = s.read(-1 if dur is None else int(dur * s.samplerate), always_2d=True); r = s.samplerate
    x = np.repeat(x, 2, 1) if x.shape[1] == 1 else x[:, :2]
    return np.stack([librosa.resample(c, orig_sr=r * speed, target_sr=R, res_type='soxr_hq') for c in x.T], 1)

def cut(x, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=R, output='sos'), x, axis=0)
def level(x, db): return x * 10 ** (db / 20) / (np.sqrt(np.convolve((x ** 2).mean(1), np.ones(2205) / 2205, 'same').max()) + 1e-9)
def fade(x, a=0.005, b=0.05):
    n, m = int(a * R), int(b * R); x = x.copy(); x[:n] *= np.linspace(0, 1, n)[:, None]; x[-m:] *= (np.linspace(1, 0, m) ** 1.5)[:, None]; return x
def lay(length, *layers):
    out = np.zeros((int(length * R), 2))
    for at, x in layers:
        s = int(at * R); n = min(len(x), len(out) - s); out[s:s + n] += x[:n]
    return out
def bus(x, drive=1.6): return np.tanh(x / np.abs(x).max() * drive) / np.tanh(drive) * 0.89
def shape(x, points):
    t = np.arange(len(x)) / R; return x * np.interp(t, *zip(*points))[:, None]
def hall(x, seconds, mix, dark=3500, seed=3):
    n = int(seconds * R); r = np.random.default_rng(seed); tail = cut(r.standard_normal((n, 2)) * np.exp(-6.9 * np.arange(n) / n)[:, None], 'lp', dark)
    wet = np.stack([fftconvolve(x[:, c], tail[:, c])[:len(x)] for c in (0, 1)], 1); return x + wet / (np.abs(wet).max() + 1e-9) * np.abs(x).max() * mix

def nuke():
    # The light is there at once: a dry crack. Half a second later comes the blast, and it rolls on for a long time.
    crack = level(fade(cut(raw(520, 0, 1.2), 'hp', 900), 0.001, 0.8), -20)
    blast = level(fade(raw(6611), 0.004, 1), -6)
    ground = level(fade(cut(raw(2643, 6, 14, 0.8), 'lp', 180), 0.4, 6), -13)
    thunder = level(fade(cut(raw(521, 0, 16, 0.7), 'lp', 400), 0.6, 7), -15)
    t = np.arange(int(3 * R)) / R; f = 46 * np.exp(-t / 1.6) + 24; sub = np.sin(2 * np.pi * np.cumsum(f) / R) * np.exp(-t / 0.9); sub = level(np.stack([sub, sub], 1), -9)
    wind = level(fade(cut(raw(2350, 20, 12), 'lp', 900), 3, 5), -27)
    return shape(bus(lay(18, (0, crack), (0.42, blast), (0.42, sub), (0.7, ground), (1.6, thunder), (5, wind)), 1.8), [(0, 1), (9, 0.75), (18, 0)])

def alarm():
    # A hand-cranked siren of an old tank, slower and in a wide place. Its steady part goes on until the hit.
    up, steady = raw(2720, 0.15, 3.4, 0.74), raw(2720, 2.2, 2.6, 0.74)
    x, piece, over = up, steady, int(0.5 * R)
    while len(x) < 16 * R:
        ramp = np.linspace(0, 1, over)[:, None]
        x = np.concatenate([x[:-over], x[-over:] * np.sqrt(1 - ramp) + piece[:over] * np.sqrt(ramp), piece[over:]])
    x = cut(cut(x[:16 * R], 'hp', 260), 'lp', 4200)
    return bus(fade(hall(x, 2.4, 0.5), 0.05, 1.2), 1.2)

def launch():
    hatch = level(fade(raw(566, 0, 3), 0.01, 0.8), -20)
    fire = level(fade(raw(2156, 2.2, 9, 0.8), 0.05, 5), -9)
    roar = level(fade(cut(raw(5637, 24, 11, 0.7), 'lp', 900), 0.3, 6), -9)
    kick = level(fade(raw(765, 0, 3), 0.002, 1.5), -11)
    x = lay(11, (0, hatch), (1.1, kick), (1.15, fire), (1.2, roar))
    return bus(shape(x, [(0, 1), (3, 1), (11, 0)]), 1.7).mean(1, keepdims=True)

def wave():
    # A wall of water that takes sixteen seconds to run over the land: it breaks, roars on with new breakers, and drains away.
    deep = level(fade(cut(raw(2002, 5, 14, 0.6), 'lp', 260), 0.3, 6), -9)
    flow = level(fade(cut(raw(1503, 5, 17, 0.8), 'hp', 90), 0.8, 6), -14)
    first = level(fade(raw(1434, 18.4, 5, 0.75), 0.4, 2.5), -9)
    second, third = level(fade(raw(1435, 23.2, 5, 0.78)[:, ::-1], 0.5, 2.5), -11), level(fade(raw(1434, 18.4, 5, 0.66)[:, ::-1], 0.6, 3), -12)
    crash = level(fade(raw(1436, 0.4, 3.6, 0.7), 0.003, 1.8), -9)
    blow = level(fade(cut(raw(5458, 0, 3, 0.7), 'lp', 300), 0.004, 2), -10)
    x = lay(19, (0, deep), (0.2, flow), (0, first), (1.2, blow), (1.3, crash), (4.3, second), (8.6, third), (7.4, level(crash, -14)))
    return shape(bus(x, 1.7), [(0, 0.7), (1.2, 1), (12, 0.85), (16, 0.4), (19, 0)])

def gates():
    # The gates of a dam: chains and steel, then the water shoots out.
    clank = level(fade(raw(566, 0, 3, 0.7), 0.01, 1), -14)
    water = level(fade(cut(raw(1503, 5, 9, 1.0), 'hp', 120), 1.2, 4), -10)
    deep = level(fade(cut(raw(2002, 5, 9, 0.7), 'lp', 240), 1.0, 4), -14)
    return bus(shape(lay(11, (0, clank), (1.4, level(clank, -19)), (0.9, water), (0.9, deep)), [(0, 1), (6, 0.9), (11, 0)]), 1.5).mean(1, keepdims=True)

def ring(x, over=1.5):
    """A loop: its end melts into its beginning."""
    n = int(over * R); r = np.linspace(0, 1, n)[:, None]
    y = x[:-n].copy(); y[:n] = y[:n] * np.sqrt(r) + x[-n:] * np.sqrt(1 - r); return y

def hammer(which):
    # A pillar of metal goes into the ground: a crack, a deep blow, and stones that fall back.
    crack = level(fade(cut(raw(520, 0, 0.9, (1.15, 1.0)[which]), 'hp', 700), 0.001, 0.6), -17)
    blow = level(fade(raw(5458, 0, 3, (0.95, 0.85)[which]), 0.002, 1.6), -7)
    kick = level(fade(raw(765, 0, 2.5, (0.9, 1.05)[which]), 0.002, 1.4), -10)
    stones = level(fade(raw(258, 0, 1.9, (0.8, 0.7)[which]), 0.05, 0.8), -21)
    return bus(shape(lay(4, (0, crack), (0.02, blow), (0.03, kick), (0.6, stones)), [(0, 1), (1.5, 0.7), (4, 0)]), 1.7).mean(1, keepdims=True)

def thunder(which):
    source, start, speed = ((520, 0, 1.0), (519, 0, 1.1), (522, 0, 1.0))[which]
    first = level(fade(raw(source, start, 5, speed), 0.001, 3), -8)
    snap = level(fade(cut(raw(1140, 3 + which * 4, 0.35, 1.3), 'hp', 1500), 0.001, 0.25), -19)
    return bus(shape(lay(5, (0, first), (0, snap)), [(0, 1), (2, 0.6), (5, 0)]), 1.5).mean(1, keepdims=True)

def rail():
    # The charge whines up for a moment, then the air tears.
    t = np.arange(int(0.45 * R)) / R; whine = np.sin(2 * np.pi * np.cumsum(300 + 5200 * (t / 0.45) ** 2) / R) * (t / 0.45) ** 2
    whine = level(np.stack([whine, whine], 1), -27)
    crack = level(fade(cut(raw(520, 0, 2.6, 1.25), 'hp', 250), 0.001, 2), -7)
    kick = level(fade(raw(765, 0, 2.5, 0.8), 0.002, 1.5), -8)
    buzz = level(fade(cut(raw(1140, 6, 1.6, 0.8), 'hp', 500), 0.002, 1.3), -22)
    return bus(lay(3.6, (0, whine), (0.42, crack), (0.42, kick), (0.45, buzz)), 1.7).mean(1, keepdims=True)

def sunbeam():
    hum = level(cut(raw(6534, 2, 10, 0.8), 'lp', 900), -13)
    fire = level(cut(raw(2156, 2.2, 8, 0.8), 'bp', [120, 3500]), -14)
    roar = level(cut(raw(5637, 24, 10, 0.6), 'lp', 500), -13)
    fizz = level(cut(raw(1140, 5, 10, 0.7), 'hp', 1800), -29)
    n = min(map(len, (hum, fire, roar, fizz)))
    return bus(ring(hum[:n] + fire[:n] + roar[:n] + fizz[:n]), 1.4).mean(1, keepdims=True)

def sandstorm():
    wind, low, dust = level(raw(2350, 20, 12), -10), level(cut(raw(2350, 34, 12, 0.6), 'lp', 420), -12), level(cut(raw(3951, 10, 14, 0.8), 'hp', 2500), -26)
    n = min(map(len, (wind, low, dust)))
    return bus(ring(wind[:n] + low[:n] + dust[:n], 2), 1.4).mean(1, keepdims=True)

def rain():
    return bus(ring(level(cut(raw(3951, 10, 12), 'hp', 160), -14) + level(cut(raw(521, 5, 12)[: 12 * R], 'lp', 260), -20), 2), 1.2).mean(1, keepdims=True)

def bomber():
    # Four engines of an old bomber, slowed down until they are as large as this one's.
    near, deep = level(raw(3779, 12, 9, 0.8), -10), level(cut(raw(3779, 12, 9, 0.62), 'lp', 380), -11)
    n = min(len(near), len(deep))
    return bus(ring(near[:n] + deep[:n], 2), 1.3).mean(1, keepdims=True)

MAKE = {'hammer0': lambda: hammer(0), 'hammer1': lambda: hammer(1), 'thunder0': lambda: thunder(0), 'thunder1': lambda: thunder(1), 'thunder2': lambda: thunder(2), 'rail0': rail,
        'sunbeam': sunbeam, 'sandstorm': sandstorm, 'rain': rain, 'bomber': bomber, 'wave': wave, 'gates0': gates, 'nuke': nuke, 'alarm': alarm, 'launch0': launch}
if __name__ == '__main__':
    want = sys.argv[1:] or list(MAKE)
    for NOW in want: sf.write(f'{B}/out/{NOW}.wav', MAKE[NOW](), R, subtype='PCM_16'); print(NOW)
    notes = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'powers_sources.tsv')
    old = [l for l in open(notes).read().splitlines()[1:] if l.split('\t')[0] not in want] if os.path.exists(notes) else []
    rows = old + [f'{n}\t{INDEX[i][0]}\t{INDEX[i][1]}\tSonniss GameAudioGDC bundle licence (royalty-free, commercial use, no attribution needed)' for n in want for i in sorted(used[n])]
    open(notes, 'w').write('sound\tsource year\tsource path\tlicence\n' + '\n'.join(sorted(rows)) + '\n')
