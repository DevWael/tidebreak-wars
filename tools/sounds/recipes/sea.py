"""Rebuilds the sea, machine and interface sounds from ~/sound-sources/dl.
Usage: sea.py [name or group ...]   no names = everything. Groups: loops sinks drowns ui
Each builder layers real recordings; numbers are line numbers in index/orig.tsv (fetch with tools/get.py)."""
import glob, os, sys
import numpy as np, soundfile as sf, soxr, pyloudnorm as pyln
from scipy.signal import butter, sosfilt, sosfiltfilt, fftconvolve, lfilter
from scipy.ndimage import maximum_filter1d, uniform_filter1d

R = 44100
B = os.path.expanduser('~/sound-sources')
INDEX = [l.rstrip('\n').split('\t') for l in open(B + '/index/orig.tsv')]
used, MAKERS = {}, {}
# read in full on 24 Dec 2026: recipes/sonniss_licence.pdf, the same file (same checksum) in the 2015-2020, 2023, 2024 and 2026 bundles
LICENCE = 'Sonniss #GameAudioGDC Bundle Licensing Agreement (sonniss_licence.pdf): royalty-free, commercial use and changes allowed, no attribution; may not be sold as they come or used to train AI'
now = ''
db = lambda v: 10 ** (v / 20)

# ---------- reading and placing ----------
def src(n, start=0, dur=None, speed=1.0, stereo=False, ch=None):
    """Part of a recording at 44100 Hz. speed < 1 is slower and lower, like a tape. start and dur are in source seconds."""
    f = [p for p in glob.glob(f'{B}/dl/{n}_*.flac')][0]
    used.setdefault(now, {})[n] = 1
    with sf.SoundFile(f) as h:
        h.seek(int(start * h.samplerate))
        x = h.read(-1 if dur is None else int(dur * h.samplerate), always_2d=True, dtype='float64'); r = h.samplerate
    if ch is not None: x = x[:, ch:ch + 1]
    x = soxr.resample(x, r, R / speed, 'VHQ')
    if not stereo: return x.mean(1)
    return x[:, :2] if x.shape[1] >= 2 else np.repeat(x, 2, 1)

def n_(s): return int(round(s * R))
def fades(x, a=.002, b=.01):
    x = x.copy(); a, b = max(1, n_(a)), max(1, n_(b)); s = (slice(None), None) if x.ndim == 2 else slice(None)
    x[:a] *= (.5 - .5 * np.cos(np.linspace(0, np.pi, a)))[s]; x[-b:] *= (.5 + .5 * np.cos(np.linspace(0, np.pi, b)))[s]
    return x
def curve(n, pts, log=False):
    """Envelope through (second, value) points."""
    t, v = zip(*pts); x = np.arange(n) / R
    return np.exp(np.interp(x, t, np.log(np.maximum(v, 1e-4)))) if log else np.interp(x, t, v)
def env(x, pts, log=False):
    e = curve(len(x), pts, log); return x * (e[:, None] if x.ndim == 2 else e)
def bed(sec, stereo=False): return np.zeros((n_(sec), 2) if stereo else n_(sec))
def put(b, x, at=0, gain=0, pan=0):
    """Adds x to the bed. gain in dB relative to x having peak 1 after norm(); pan -1..1 for stereo beds."""
    i = n_(at); x = x * db(gain)
    if b.ndim == 2 and x.ndim == 1: x = np.stack([x * np.cos((pan + 1) * np.pi / 4), x * np.sin((pan + 1) * np.pi / 4)], 1) * 1.2
    x = x[:max(0, len(b) - i)]; b[i:i + len(x)] += x; return b
def norm(x): return x / (np.abs(x).max() + 1e-12)
def rms(x): return x / (np.sqrt((x ** 2).mean()) + 1e-12) * .1
def hit(x, look=.25):
    """Cuts everything before the first strong onset so layers line up to the sample."""
    m = np.abs(x if x.ndim == 1 else x.mean(1)); i = int(np.argmax(m > m.max() * look)); return x[max(0, i - 24):]

# ---------- tone ----------
def hp(x, f, o=2): return sosfilt(butter(o, f, 'high', fs=R, output='sos'), x, 0)
def lp(x, f, o=2): return sosfilt(butter(o, f, 'low', fs=R, output='sos'), x, 0)
def bell(x, f, g, q=1.0):
    A = 10 ** (g / 40); w = 2 * np.pi * f / R; al = np.sin(w) / (2 * q); c = np.cos(w)
    b = np.array([1 + al * A, -2 * c, 1 - al * A]); a = np.array([1 + al / A, -2 * c, 1 - al / A]); return lfilter(b / a[0], a / a[0], x, 0)
def shelf(x, f, g, high=True):
    A = 10 ** (g / 40); w = 2 * np.pi * f / R; c, s = np.cos(w), np.sin(w); al = s / 2 * np.sqrt(2); k = 2 * np.sqrt(A) * al; q = 1 if high else -1
    b = np.array([A * ((A + 1) + q * (A - 1) * c + k), -2 * q * A * ((A - 1) + q * (A + 1) * c), A * ((A + 1) + q * (A - 1) * c - k)])
    a = np.array([(A + 1) - q * (A - 1) * c + k, 2 * q * ((A - 1) - q * (A + 1) * c), (A + 1) - q * (A - 1) * c - k]); return lfilter(b / a[0], a / a[0], x, 0)
def sweep_lp(x, pts):
    """Low-pass whose corner moves through (second, Hz) points: a thing going under water."""
    out = np.zeros_like(x); N = 2048; w = np.hanning(N + 1)[:N]; e = curve(len(x) + N, pts, True)
    xp = np.pad(x, ((N, N),) + ((0, 0),) * (x.ndim - 1)); out = np.zeros_like(xp); f = np.fft.rfftfreq(N, 1 / R)
    for i in range(0, len(xp) - N, N // 2):
        g = 1 / np.sqrt(1 + (f / e[max(0, min(len(e) - 1, i - N // 2))]) ** 6); fr = xp[i:i + N]
        ww = np.sqrt(w); sh = (slice(None), None) if x.ndim == 2 else slice(None)
        out[i:i + N] += np.fft.irfft(np.fft.rfft(fr * ww[sh], axis=0) * g[sh], N, axis=0) * ww[sh]
    return out[N:N + len(x)]
def sat(x, drive=1.5): return np.tanh(x * drive) / np.tanh(drive)
def snap(x, amount=1.0, fast=.002, slow=.03):
    """Transient shaper: lifts attacks (amount > 0) or softens them."""
    m = np.abs(x if x.ndim == 1 else x.mean(1)); f = lambda t: lfilter([1 - np.exp(-1 / (t * R))], [1, -np.exp(-1 / (t * R))], m) + 1e-6
    g = np.clip((f(fast) / f(slow)) ** (amount * .5), .3, 3); return x * (g[:, None] if x.ndim == 2 else g)
def comp(x, thr=-18, ratio=3, att=.005, rel=.12):
    m = np.abs(x if x.ndim == 1 else x).reshape(len(x), -1).max(1); lv = 20 * np.log10(uniform_filter1d(m, n_(att) | 1) + 1e-6)
    g = np.maximum(0, lv - thr) * (1 / ratio - 1); a = np.exp(-1 / (rel * R)); o = np.empty_like(g); s = 0.
    for i, v in enumerate(g): s = v if v < s else a * s + (1 - a) * v; o[i] = s
    o = db(uniform_filter1d(o, n_(att) | 1)); return x * (o[:, None] if x.ndim == 2 else o)
def limit(x, ceil=-1.0, look=.0015):
    """Look-ahead limiter on 4x oversampled peaks, so nothing passes the ceiling between samples either."""
    c = db(ceil - .1); m = np.abs(x).reshape(len(x), -1).max(1); up = np.abs(soxr.resample(x, R, R * 4)).reshape(-1, 1 if x.ndim == 1 else 2).max(1)
    up = up[:len(up) // 4 * 4].reshape(-1, 4).max(1); m[:len(up)] = np.maximum(m[:len(up)], up[:len(m)])
    k = n_(look) | 1; need = np.minimum(1, c / (m + 1e-9)); g = -maximum_filter1d(-need, 2 * k + 1); g = uniform_filter1d(g, k)
    return x * (g[:, None] if x.ndim == 2 else g)
def space(x, sec=2.0, dark=3000, wet=-12, slaps=(), seed=1, pre=.03):
    """Open-air stereo tail: a few distant echoes and a soft diffuse decay. x may be mono; returns stereo, longer by sec."""
    rng = np.random.default_rng(seed); n = n_(sec); t = np.arange(n) / R
    ir = rng.normal(size=(n, 2)) * (np.exp(-6.9 * t / sec) * np.minimum(1, t / .08))[:, None]; ir = hp(lp(ir, dark), 120); ir /= np.sqrt((ir ** 2).sum(0))
    ir = np.vstack([np.zeros((n_(pre), 2)), ir]) * db(wet)
    for at, g, p in slaps:
        i = n_(at); s = lp(rng.normal(size=(n_(.03), 1)) * np.hanning(n_(.03))[:, None], dark * .8); s /= np.sqrt((s ** 2).sum()); ir[i:i + len(s)] += s * db(g) * np.array([[np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4)]]) * 1.4
    d = x if x.ndim == 2 else np.stack([x, x], 1); w = np.stack([fftconvolve(d[:, c], ir[:, c]) for c in (0, 1)], 1); w[:len(d)] += d; return w
def loopify(x, xf):
    """Equal-power crossfade of the end into the start."""
    k = n_(xf); a = np.linspace(0, np.pi / 2, k); a = a[:, None] if x.ndim == 2 else a
    y = x[k:].copy(); y[-k:] = y[-k:] * np.cos(a) + x[:k] * np.sin(a); return y
def steady(x, sec=1.0, amount=.7):
    """Rides the level so a long recording has no loud or quiet stretch that would be noticed when it repeats."""
    m = np.sqrt(uniform_filter1d((x ** 2).reshape(len(x), -1).mean(1), n_(sec), mode='nearest')) + 1e-9
    g = (np.median(m) / m) ** amount; return x * (g[:, None] if x.ndim == 2 else g)
def widen(x, w):
    m, s = x.mean(1), (x[:, 0] - x[:, 1]) / 2 * w; return np.stack([m + s, m - s], 1)

# ---------- writing ----------
def save(name, x, peak=-1.0, lufs=None, end=.02, start=.0005, loop=False):
    x = x - x.mean(0)
    if not loop:
        x = sosfiltfilt(butter(2, 22, 'high', fs=R, output='sos'), x, 0); x = fades(x, start, end)
    if lufs is not None:
        y = np.concatenate([x, x]) if loop else x; x = x * db(lufs - pyln.Meter(R).integrated_loudness(y))
        if np.abs(x).max() > db(-1.5):
            k = n_(.05); x = limit(np.concatenate([x[-k:], x, x[:k]]), -1.5)[k:-k] if loop else limit(x, -1.5)
    else: x = norm(x) * db(peak)
    d = np.random.default_rng(7); y = np.round(x * 32767 + d.random(x.shape) - d.random(x.shape)); y = np.where(x == 0, 0, y).clip(-32768, 32767)
    sf.write(f'{B}/out/{name}.wav', y.astype('int16'), R, 'PCM_16'); print('wrote', name, f'{len(x) / R:.2f}s peak {20 * np.log10(np.abs(x).max()):.1f}', flush=True)

def sound(*names, group=''):
    def reg(f):
        for i, n in enumerate(names): MAKERS[n] = (f, i, len(names), group)
        return f
    return reg

# ==================== the siren ====================
def track(n, a, b, lo, hi):
    """Pitch of the strongest partial between lo and hi over time, for steering playback speed."""
    x = src(n, a, b - a); N = 8192; h = 1024; f = np.fft.rfftfreq(N * 4, 1 / R); s = (f >= lo) & (f <= hi); out = []
    for i in range(0, len(x) - N, h): out.append(f[s][np.argmax(np.abs(np.fft.rfft(x[i:i + N] * np.hanning(N), N * 4))[s])])
    return x, (np.arange(len(out)) * h + N / 2) / R, np.array(out)
def rotor(n, a, b, lo, hi, pitch):
    """Plays the steady part of a siren so that its pitch follows the given curve (Hz per output sample), running back and forth inside a..b."""
    x, t, f = track(n, a, b, lo, hi); L = len(x) / R; k = .3; 
    p = np.empty(len(pitch)); ft = np.interp(np.arange(len(x)) / R, t, f)
    y = loopify(x, k); fy = ft[n_(k):]; q = 0.; M = len(y)
    for i in range(len(pitch)): p[i] = q; q = (q + pitch[i] / fy[int(q)]) % (M - 1)
    j = p.astype(int); r = p - j; g = lambda o: y[(j + o) % M]                      # 4-point Hermite
    a0, b0, c0, d0 = g(-1), g(0), g(1), g(2); return b0 + .5 * r * (c0 - a0 + r * (2 * a0 - 5 * b0 + 4 * c0 - d0 + r * (3 * (b0 - c0) + d0 - a0)))

@sound('siren')
def siren(i, name):
    # A 1940s hand-cranked rotor siren, played at about half speed so it becomes a big fixed one, with a second rotor a minor
    # third lower, a ship horn an octave under for weight, and an answering siren from across the bay.
    T = 9.6; n = n_(T); top = 432.
    f = curve(n, [(0, 95), (.35, 190), (.8, 292), (1.3, 362), (1.9, 408), (2.6, 427), (3.2, top), (5.5, top), (5.9, 415), (6.6, 345), (7.4, 270), (8.2, 208), (9.6, 140)])
    f = uniform_filter1d(f, n_(.18), mode='nearest') * (1 + .0025 * np.sin(2 * np.pi * 4.6 * np.arange(n) / R))
    loud = [(0, .05), (.35, .25), (.9, .6), (1.8, .92), (2.8, 1), (5.5, 1), (6.2, .72), (7.0, .42), (7.8, .2), (8.5, .08), (9.6, .012)]
    hi = rms(rotor(2720, 2.3, 4.9, 760, 880, f)); low = rms(rotor(2720, 2.3, 4.9, 760, 880, f * 5 / 6 * 1.002))
    horn = rms(rotor(3835, .3, 2.2, 330, 390, f / 2))
    body = env(hi, loud) + env(low, loud) * .85 + env(lp(horn, 900), loud) * .55
    b = hp(body, 90); b = shelf(b, 2200, -4); b = bell(b, 3300, -7, .7); b = lp(b, 7000); b = bell(b, 430, 1.5, 1)
    b = sat(b / np.abs(b).max(), 1.4)
    far = rms(rotor(3815, 6.8, 7.4, 420, 620, np.concatenate([np.full(n_(1.15), 80.), f * 1.122])[:n]))
    far = env(lp(hp(far, 250), 1800), [(0, 0), (1.2, .02), (3, .8), (6.4, 1), (8, .35), (9.6, 0)])
    out = space(np.stack([b * .72, b * .72], 1), 2.6, 3000, -7, [(.19, -11, -.8), (.31, -12, .85), (.52, -15, -.5), (.78, -18, .6)], 3)
    fw = space(norm(far) * .11, 2.6, 1500, -2, [], 5); fw = np.stack([fw[:, 0] * .45, fw[:, 1]], 1); m = min(len(out), len(fw)); out[:m] += fw[:m]
    out = out[:n_(10)]; out = env(out, [(0, 1), (8.8, 1), (10, .0)]); out = limit(comp(norm(out), -12, 2, .01, .3) * 1.25, -1)
    save(name, out, -1, end=.4, start=.01)

# ==================== warship goes under ====================
def groan(x, low=140, lift=5):
    """Steel recordings are nearly all sub-bass; this brings up the part small speakers can play."""
    x = hp(x, low, 2); x = bell(x, 420, lift, .7); x = bell(x, 1100, lift * .8, .8); return norm(sat(norm(x), 2.2))
def bub(x): return norm(bell(hp(x, 90), 520, 6, .7))
def under(x, at, floor=260, speed=1.2):
    """Water closes over the sound: the top end sinks away from second `at`."""
    return sweep_lp(x, [(0, 14000), (at, 12000), (at + speed, 1100), (at + speed * 2, floor), (20, floor)])

@sound('sink0', 'sink1', 'sink2', group='sinks')
def sinks(i, name):
    T = (4.1, 3.9, 4.3)[i]; b = bed(T)
    if i == 0:   # magazine blast, long bending hull, water pours in
        put(b, env(norm(hit(src(1607))), [(0, 1), (.5, .8), (1.2, .2), (2.2, 0)]), 0, -1)
        put(b, env(norm(hp(hit(src(4390)), 180)), [(0, 1), (.25, .8), (.9, .15), (1.8, 0)]), 0, -5)
        put(b, env(norm(src(5458, 0, 1.6)), [(0, 0), (.02, .8), (1.0, .4), (1.6, 0)]), .02, -5)
        put(b, env(groan(src(6737, .3, 3.4, .92)), [(0, 0), (.25, .9), (2.4, 1), (3.3, 0)]), .3, -5)
        put(b, env(groan(src(1953, 2.75, 2.3, .62), 180, 2), [(0, 0), (.2, 1), (2.2, .8), (3.3, 0)]), .55, -11)
        w = under(hp(norm(src(1503, 3, T - .4)), 130), .9, 420); put(b, env(w, [(0, 0), (.8, .5), (1.9, 1), (2.8, .55), (3.6, 0)]), .3, -6)
        put(b, env(bub(src(546, 1.8, 1.6, .62)), [(0, 0), (.3, .8), (1.7, 1), (2.4, 0)]), 1.65, -5)
        put(b, env(bub(src(2836, 1.0, 2.2, .8)), [(0, 0), (.5, 1), (2.2, .9), (2.7, 0)]), 1.4, -9)
    if i == 1:   # torpedo-like thump, plates tearing, a gulp of air
        put(b, env(norm(hit(src(2877))), [(0, 1), (.6, .8), (1.6, 0)]), 0, -1)
        put(b, env(norm(hp(hit(src(1608)), 150)), [(0, 1), (.3, .6), (.8, 0)]), 0, -6)
        put(b, env(norm(hp(hit(src(4381)), 200)), [(0, .3), (.9, 1), (1.6, .5), (2.4, 0)]), .12, -8)
        put(b, env(groan(src(7455, .5, 3.6, 1.12), 120), [(0, 0), (.2, .8), (1.5, 1), (2.6, 0)]), .45, -12)
        put(b, env(groan(src(711, 2.4, 3.6, 1.1), 200), [(0, 0), (.4, 1), (1.5, .7), (2.6, 0)]), .8, -16)
        put(b, env(under(hp(norm(src(879, 58, 3.4)), 120), .6, 500), [(0, 0), (.6, .8), (1.4, 1), (3.0, 0)]), .6, -7)
        put(b, env(bub(src(545, .7, 1.9, .8)), [(0, 0), (.4, .7), (1.7, 1), (2.3, 0)]), 1.5, -9)
        put(b, env(bub(src(546, 0, 1.4, .75)), [(0, 0), (.1, 1), (1.6, .9), (1.86, 0)]), 1.9, -2)
        put(b, env(bub(src(2836, .2, 2.0, .95)), [(0, 0), (.4, 1), (1.7, .8), (2.1, 0)]), 1.6, -7)
    if i == 2:   # second explosion inside, collapse, big bubbles
        put(b, env(norm(hit(src(5457, 0, 3))), [(0, 1), (.4, .7), (1.2, .25), (2.4, 0)]), 0, -1)
        put(b, env(norm(hp(src(3924, 5.72, 2.6), 160)), [(0, 0), (.004, 1), (1.4, .6), (2.4, 0)]), .42, -4)
        put(b, env(groan(src(712, 1.8, 3.2, .95), 150, 7), [(0, 0), (.2, .9), (1.8, 1), (2.8, 0)]), .6, -11)
        put(b, env(groan(src(3924, 9.0, 2.2, .8), 200, 3), [(0, 0), (.3, 1), (2.0, .8), (2.7, 0)]), 1.0, -13)
        put(b, env(under(hp(norm(src(549, 13.0, 3.2, .85)), 150), 1.0, 420), [(0, 0), (.4, .9), (1.4, 1), (2.8, 0)]), .5, -9)
        put(b, env(limit(bub(src(4251, 1.6, 2.4, .62)) * 1.8, 0), [(0, 0), (.3, .8), (2.4, 1), (2.9, 0)]), 1.35, -10)
        put(b, env(bub(src(2836, 2.4, 2.2, .7)), [(0, 0), (.6, 1), (2.0, .9), (2.6, 0)]), 1.7, -7)
    b = hp(b, 32, 2); b = bell(b, 70, -2, .8); b = snap(b, .5); b = comp(norm(b), -12, 2.2, .004, .15); b = env(b, [(0, 1.15), (.5, 1), (1.6, .95), (T - .9, .8), (T - .3, .25), (T, 0)])
    save(name, limit(norm(b) * db((5, 3.5, 2.5)[i]), -1), -1, end=.25)

# ==================== interface ====================
# One family: every sound opens with a real switch or lever, tones come from one struck metal voice (singing bowl + small bell)
# tuned to D and A, and radio noise comes from one walkie-talkie. Dry, with a hair of width.
D4, F4, A4, D5, E5, A5 = 293.66, 349.23, 440., 587.33, 659.26, 880.
def click(n, at, dur, speed=1.0, low=60, high=11000, ch=None):
    """One switch movement cut from a longer take, starting on its first strong sample."""
    x = lp(hp(src(n, at, dur, speed, ch=ch), low), high); return fades(norm(hit(x, .3)), .0004, .012)
def tone(f, dur, decay=.12, bright=-13, drive=1.3, ring=-9):
    x = norm(src(3914, 9, dur * f / 290.0 + .05, f / 290.0))[:n_(dur)]; y = norm(src(2298, .01, dur * f * 2 / 758.3 + .02, f * 2 / 758.3))[:n_(dur)]
    m = min(len(x), len(y)); t = np.arange(m) / R; x = x[:m] * np.exp(-t / decay) + y[:m] * np.exp(-t / (decay * .6)) * db(bright)
    # the inharmonic ring of struck iron on top, so the note is heard as metal and not as a beep
    k = norm(hit(hp(src(6945, 1.75, .6, f / 430.), 900), .3)); k = lp(k, 6500)[:m]; x = norm(sat(norm(x), drive)); x[:len(k)] += k * np.exp(-np.arange(len(k)) / R / (decay * .5)) * db(ring)
    return fades(norm(x), .0015, min(.05, dur * .3))
def radio(at, dur, low=500, high=3200):
    """Squelch burst from a hand-held radio."""
    return fades(rms(lp(hp(src(1128, at, dur), low), high)) * 3, .001, .012)
def wide(b, amount=.18):
    """A little width from two very short, filtered copies; collapses cleanly to mono."""
    s = hp(np.concatenate([np.zeros(n_(.0065)), b])[:len(b)], 500) * amount; return np.stack([b + s, b - s], 1)
def finish(name, b, end=.02, peak=-6):
    b = b if b.ndim == 2 else wide(b); save(name, limit(norm(b) * db(1.5), -1), peak, end=end, start=.0003)

@sound('click', group='ui')
def ui_click(i, name):
    b = bed(.09); put(b, click(4388, 0, .055, .85, 200, 8000), 0, 0); put(b, click(7289, .008, .08, 1.05, 90, 5000), 0, -3); put(b, click(666, .018, .05, .9, 900, 9000), .032, -14); finish(name, shelf(b, 3000, -5))
@sound('select', group='ui')
def ui_select(i, name):
    # a small switch with a low latch under it and a short breath of the metal voice
    b = bed(.17); put(b, click(3562, .006, .12, 1.0, 130, 9000), 0, 0); put(b, click(7289, .008, .08, 1.1, 90, 5000), 0, -4); put(b, click(666, .018, .06, .95, 900, 8000), .0005, -10); put(b, tone(D5, .15, .04), .008, -11); finish(name, b, .03)
@sound('order', group='ui')
def ui_order(i, name):
    # press and release of one switch, with a short radio key-up between them
    b = bed(.28); put(b, click(4387, .004, .06, .85, 150, 12000), 0, 0); put(b, click(7289, .008, .08, 1.0, 80, 4000), .001, -5)
    put(b, radio(8.3, .075), .035, -12); put(b, tone(A4, .11, .045), .02, -16); put(b, tone(D5, .16, .05), .105, -13); put(b, click(4387, .128, .05, .95, 300, 12000), .1, -2); finish(name, b, .04)
@sound('attack', group='ui')
def ui_attack(i, name):
    # a heavy lever thrown home, harder radio burst, low double note
    b = bed(.33); put(b, click(6537, .12, .16, 1.0, 110, 13000), 0, 0); put(b, shelf(click(5184, .16, .09, .8, 800, 13000), 4000, -3), .004, -5); put(b, click(6536, .0, .07, 1.0, 60, 9000), .085, -2); put(b, click(4387, .128, .05, .8, 300, 12000), .087, -3)
    put(b, radio(8.02, .13, 700, 3800), .05, -9); put(b, tone(D4, .14, .06, -8, 2.4), .01, -15); put(b, tone(D4, .2, .07, -8, 2.4), .095, -12); finish(name, b, .05)
@sound('deny', group='ui')
def ui_deny(i, name):
    # two dead thuds and a falling, dull reed buzz (a mechanical stall-warning horn at half speed)
    b = bed(.34); buzz = lambda s, d: fades(norm(sat(norm(lp(hp(src(4246, 1.0, d * s, s), 90), 1300, 4)), 2.5)), .003, .02)
    put(b, click(7289, .008, .1, .7, 60, 3500), 0, 1); put(b, click(4386, .05, .03, .8, 300, 9000), 0, -3); put(b, buzz(.66, .11), .004, -6); put(b, click(7289, .008, .1, .62, 60, 3500), .15, 1); put(b, buzz(.55, .16), .154, -5); put(b, click(4386, .05, .03, .7, 300, 9000), .15, -3); finish(name, b, .05)
@sound('arrive', group='ui')
def ui_arrive(i, name):
    # radio opens, two latches engage, three calm rising notes, radio closes
    b = bed(1.3); put(b, click(4387, .004, .06, .85, 150, 12000), 0, 0); put(b, radio(8.05, .16), .012, -9)
    put(b, click(1571, .5, .12, .9, 120, 12000), .15, -2); put(b, click(6536, .0, .25, .95, 60, 7000), .33, -3)
    for t, f, g in ((.16, D4, -9), (.34, A4, -8), (.52, D5, -6)): put(b, tone(f, .72, .2, -14), t, g)
    put(b, radio(8.38, .11), 1.02, -14); put(b, click(4387, .128, .05, .95, 300, 12000), 1.13, -4); finish(name, b, .06)
@sound('taken', group='ui')
def ui_taken(i, name):
    # a big lever goes home under a snap of canvas, a bolt locks, a radio keys up; three quick rising notes, unevenly spaced and
    # short so the metalwork leads and it does not turn into a doorbell
    L = 1.3; b = bed(L); t0, t1, t2 = .10, .26, .55
    put(b, env(click(6535, .43, .7, 1.0, 50, 9000), [(0, 1), (.3, .5), (.7, 0)]), 0, 1); put(b, fades(norm(sat(hp(hit(src(5956, 0, .6)), 70), 1.6)), .0005, .1), 0, -16)
    put(b, click(2380, .14, .35, .9, 120, 9000), t1, -6); put(b, click(6536, .0, .25, .95, 60, 7000), t2, -6); put(b, radio(8.05, .16), t2 + .04, -9); put(b, click(4387, .128, .05, .95, 300, 12000), t2 + .21, -8)
    for t, f, d, g in ((t0, D4, .28, -13), (t0, A4, .28, -16), (t1, D5, .3, -11), (t1, A4, .28, -15), (t2, A5, .28, -13), (t2, D5, .33, -11), (t2, D4, .33, -14)): put(b, tone(f, L - .05 - t, d, -15), t, g)
    finish(name, b, .3)
@sound('lost', group='ui')
def ui_lost(i, name):
    # the same lever pulled back, notes fall and darken, steel settles
    b = bed(1.7); put(b, env(click(6536, .07, .8, .72, 45, 6500), [(0, 1), (.4, .5), (1.0, 0)]), 0, 1)
    for t, f, d, g in ((.10, A4, .22, -9), (.10, D4, .25, -12), (.36, F4, .26, -8), (.62, D4, .5, -8), (.62, D4 / 2, .5, -6), (.62, F4 / 2, .4, -12)): put(b, lp(tone(f, 1.65 - t, d, -20, 2.2), 1900), t, g)
    put(b, click(7289, .008, .12, .6, 50, 2000), .36, -6); put(b, click(7289, .008, .12, .5, 50, 2000), .62, -3)
    put(b, env(groan(src(1953, 3.4, .9, .8), 150, 2), [(0, 0), (.3, 1), (1.05, 0)]), .55, -21); finish(name, b, .3)
@sound('alert', group='ui')
def ui_alert(i, name):
    # two blasts of a cockpit landing-gear horn against a big alarm, E against B flat: as tense as two notes get, and shared with
    # no other sound (the good news lives on D and A). A lever and a switch slam in front of each blast.
    b = bed(1.0); part = lambda n, at, s, d, low: fades(norm(sat(lp(hp(norm(src(n, at, d * s, s)), low), 5000), 2.1)), .003, .02)
    for t, g in ((0, -2), (.48, -4)):
        put(b, click(6537, .12, .12, 1.1, 110, 13000), t, g); put(b, click(4387, .004, .05, .9, 150, 12000), t, g - 2)
        put(b, part(4465, .01, 1.0, .4, 150), t + .008, -3); put(b, part(6135, .58, .936, .4, 200), t + .008, -6)
    finish(name, b, .06, -7.5)                                                                                             # dense, so a little under the other buttons at the same peak

# ==================== machines under way (mono loops) ====================
@sound('tanks', group='loops')
def tanks(i, name):
    # tracks and running gear of an M10 driving fast, a T-44 heard from outside, Centurion exhaust at a steady speed for the weight
    T, xf = 12.0, 2.5; L = T + xf; soft = lambda x: limit(norm(x) * 1.6, 0)
    k = n_(L); tr = src(4965, 49, L); t2 = src(4560, 34.5, L * .95 + .1, .95)[:k]; ex = src(4870, 32, L * .94 + .1, .94)[:k]
    b = rms(steady(soft(hp(tr, 70)), 1.2, .6)) + rms(steady(soft(hp(t2, 45)), 1.2, .7)) * .7 + rms(steady(hp(lp(ex, 700), 38), .8)) * .85
    b = bell(b, 140, 3, .8); b = bell(b, 1100, 2, .7); b = shelf(b, 5500, -3); b = lp(b, 10000); b = steady(limit(norm(b) * 1.5, 0), .7, .75); save(name, loopify(b, xf), lufs=-23, loop=True)
@sound('hovers', group='loops')
def hovers(i, name):
    # small real jet turbine, jet-ski pump drive and torn-off spray; everything sits above the tanks
    T, xf = 9.0, 1.6; L = T + xf
    drift = lambda c, p, g: db(g * np.sin(2 * np.pi * c * np.arange(n_(L)) / R / T + p))                                    # load and spray swing by a few dB, whole cycles per loop
    k = n_(L); tur = src(3864, 74.8, L * .9 + .1, .9)[:k]; ski = src(2932, 9, L * 1.35 + .1, 1.35)[:k]; spray = src(2931, 40, L * 1.2 + .1, 1.2)[:k]
    b = rms(steady(hp(tur, 150, 3), .5)) * drift(1, 0, 1.0) + rms(steady(hp(ski, 110, 4), .4)) * .8 * drift(2, 2.1, 1.6) + rms(steady(bell(hp(spray, 900, 3), 2500, -2), .4)) * .45 * drift(3, 4, 3.0)
    b = bell(b, 160, -3, .8); b = shelf(b, 6000, -6); b = lp(b, 10000)[:n_(L)]; save(name, loopify(b, xf), lufs=-23, loop=True)
@sound('ships', group='loops')
def ships(i, name):
    # slow marine diesel with the bow wash of a large ferry along the hull
    T, xf = 14.0, 2.0; L = T + xf
    eng = src(7302, 1, L * .8, .8); thud = src(2751, 40, L * .72, .72); wash = src(3282, .2, 16.4 * .99, .99); w2 = src(3888, 2, L, 1.0)
    wash = np.concatenate([wash, wash[:n_(1)]])[:n_(L)] if len(wash) < n_(L) else wash[:n_(L)]
    b = rms(steady(hp(eng, 34), .5)) * .8 + rms(steady(hp(thud, 38), .6)) * .8
    b = bell(sat(norm(b), 1.6), 170, 4, .8); b = rms(b)[:n_(L)]
    b += rms(hp(bell(bell(wash, 440, -14, 3), 432, -8, 8), 200)) * .3 + rms(hp(w2, 250))[:n_(L)] * .36
    b = shelf(b, 60, -3, False); b = lp(b, 7000); b = steady(b, .8, .5); save(name, loopify(b, xf), lufs=-23, loop=True)

# ==================== sea and air (stereo loops) ====================
def cut(n, at, sec, w=1.0, speed=1.0, low=40): return widen(hp(src(n, at, sec * speed, speed, True)[:n_(sec)], low), w)
def gate(x, floor=-14, over=2.0):
    """Turns the steady hiss of a location recording down and leaves the calls."""
    N, H = 2048, 512; w = np.sqrt(np.hanning(N + 1)[:N]); f = np.fft.rfftfreq(N, 1 / R); y = np.zeros((len(x) + 2 * N, x.shape[1])); xp = np.pad(x, ((N, N), (0, 0)))
    pos = range(0, len(xp) - N, H); X = np.stack([np.fft.rfft(xp[i:i + N] * w[:, None], axis=0) for i in pos]); P = (np.abs(X) ** 2).mean(2)
    P = uniform_filter1d(uniform_filter1d(P, 5, axis=0), 5, axis=1); noise = np.percentile(P, 35, axis=0); g = np.clip((P / (noise * over ** 2 + 1e-15)), 0, 1) ** .8; g = np.maximum(g, db(floor)); g = uniform_filter1d(maximum_filter1d(g, 7, axis=0), 7, axis=0)
    for k, i in enumerate(pos): y[i:i + N] += np.fft.irfft(X[k] * g[k][:, None], N, axis=0) * w[:, None] * .5
    return y[N:N + len(x)]

@sound('surf', group='loops')
def surf(i, name):
    # two sandy beaches at once so no single wave stands out; medium sets behind, gentle lapping in front
    T, xf = 40.0, 5.0; L = T + xf
    b = rms(steady(cut(1800, 18, L, 1.2, low=70), 6, .5)) + rms(steady(cut(5658, 4, L, 1.0, low=120), 4, .5)) * .62
    b = shelf(b, 5000, -4); b = bell(b, 300, 1.5, .8); b = steady(b, 5, .35); save(name, loopify(b, xf), lufs=-23, loop=True)
@sound('wind', group='loops')
def wind(i, name):
    # steady air through a distant tree line rises and falls, over slow winter gusts from open ground for the body
    T, xf = 38.0, 5.0; L = T + xf
    air = cut(1696, 90, L, 1.0, low=90); gusts = cut(3415, 2, L, 1.3, low=45)
    swell = curve(len(air), [(0, .8), (5, 1.0), (9, .72), (14, 1.15), (19, .8), (24, .95), (28, .7), (33, 1.2), (38, .8), (43, 1.0)])[:, None]
    b = rms(steady(bell(air, 2200, -4, .7), 4, .2)) * swell + rms(steady(shelf(gusts, 200, -6, False), 4, .35)) * 1.1
    b = hp(b, 80); b = shelf(b, 4000, -5); b = lp(b, 8000); save(name, loopify(b, xf), lufs=-23, loop=True)
@sound('rush', group='loops')
def rush(i, name):
    # a dam running at full gate, a close torrent, and big seas rolling through it from side to side
    T, xf = 26.0, 4.0; L = T + xf; n = n_(L); t = np.arange(n) / R
    dam = cut(2002, 10, L, 1.3, .85, 32); tor = cut(1503, 0, 24.5, 1.2, low=110); tor = np.concatenate([loopify(tor, 3.), loopify(tor, 3.)])[:n]
    sea = fades(cut(1434, 11.5, 27, 1.3, .92, 38), .01, 2.5); sea = np.concatenate([sea, np.zeros((n, 2))])[:n]
    sea2 = np.roll(loopify(cut(1435, 1, L + 3, 1.3, .8, 38)[:, ::-1], 3.), n_(3.7), 0)                                       # made seamless first, so turning it round leaves no edge
    slow = lambda p, a: (1 + a * np.sin(2 * np.pi * (t / T * p[0]) + p[1]))                       # whole cycles in T, so the loop point is inside the movement
    pan = np.stack([slow((2, 0), .35), slow((2, np.pi), .35)], 1)
    b = rms(dam) * 1.0 * slow((3, 1), .18)[:, None] + rms(tor) * .9 * pan + rms(comp(sea, -20, 1.6)) * 1.15 + rms(comp(sea2, -20, 1.6)) * 1.1
    b = sat(b / np.abs(b).max() * 1.0, 1.5); b = bell(b, 90, 2.5, .8); b = bell(b, 480, 2, .7); b = shelf(b, 4500, -5); b = steady(b, 6, .25); save(name, loopify(b, xf), lufs=-23, loop=True)
@sound('gulls', group='loops')
def gulls(i, name):
    # chosen gull calls from three harbours, thinned out, pushed far away and spread along the shore, with real gaps
    T, xf = 50.0, 2.0; b = bed(T + 12, True)
    for n, a, d, at, g, p in ((2885, 91.8, 4.8, 1.5, 0, -.3), (4119, 85.5, 5.0, 9.5, -9, .6), (2885, 72.5, 7.4, 17, 0, .4), (4045, 142.2, 6.0, 28.5, -4, -.6), (2885, 98.3, 8.0, 36, -2, .1), (4119, 28, 3.5, 45.5, -11, -.5)):
        x = src(n, a, d, 1.0, True); x = hp(x, 900, 5); x = gate(x, -26, 3.2); x = lp(x, 5500); x = shelf(x, 3000, -4); x = comp(norm(x), -14, 2.5, .01, .2)
        x = fades(norm(x), .8, 1.2); m = x.mean(1); put(b, widen(x, .5) * .5 + np.stack([m * np.cos((p + 1) * np.pi / 4), m * np.sin((p + 1) * np.pi / 4)], 1) * .7, at, g)
    quiet = loopify(hp(src(4045, 60, T + xf, 1.0, True), 350), xf); b[:n_(T)] += rms(lp(quiet, 5000)) * db(-19)                            # the pier itself, so the gaps are air and not dead silence
    y = space(b[:n_(T)], 2.0, 2600, -7, [(.24, -14, -.7), (.41, -16, .8), (.7, -19, 0)], 9); k = len(y) - n_(T); y[:k] += y[n_(T):]; y = y[:n_(T)]   # tails wrap round, so the join is exact
    save(name, y, lufs=-23, loop=True)

# ==================== tank swallowed by the sea ====================
def warp(x, pts):
    """Plays x at a speed that follows (second, speed) points: an engine losing its revs."""
    n = int(len(x) / max(.3, np.mean([v for _, v in pts]))); p = np.cumsum(curve(n, pts)); p = p[p < len(x) - 2]; return np.interp(p, np.arange(len(x)), x)
def choke(x, speed, coughs):
    x = warp(hp(x, 45), speed); x = bell(bell(norm(x), 150, 4, .8), 750, 2, .7); return norm(sat(env(norm(x), coughs), 1.3))
@sound('drown0', 'drown1', 'drown2', group='drowns')
def drowns(i, name):
    T = (2.5, 2.2, 2.9)[i]; b = bed(T)
    if i == 0:   # one big slap of water, engine coughs twice and stops
        put(b, env(norm(hit(src(4381, .15, 2.2))), [(0, 1), (1.1, .9), (1.9, 0)]), 0, -3); put(b, env(norm(hit(src(7277))), [(0, 1), (1.2, .4), (2.0, 0)]), 0, 0)
        put(b, choke(src(6262, 34.45, 1.6), [(0, 1), (.4, .95), (1.4, .42)], [(0, 0), (.02, 1), (.34, 1), (.41, .08), (.5, .95), (.66, .8), (.74, .05), (.86, .8), (1.05, .4), (1.2, 0)]), .06, -7)
        put(b, env(bub(src(546, 1.8, 1.4, .85)), [(0, 0), (.15, .9), (1.2, 1), (1.6, 0)]), .85, -3)
    if i == 1:   # wave rolls over, V8 bogs down
        put(b, env(norm(hit(src(549, 12.75, 2.6, 1.0), .2)), [(0, .9), (.6, .8), (1.3, 1), (1.9, 0)]), 0, 0); put(b, env(norm(hit(src(5955, 0, 1.4, .7))), [(0, 1), (1.0, .4), (1.7, 0)]), 0, -7)
        put(b, choke(src(4870, 52.4, 1.8), [(0, .95), (.5, .8), (1.3, .35)], [(0, 0), (.03, .6), (.2, .95), (.42, 1), (.52, .1), (.6, 1), (.78, .7), (.88, .1), (.97, .7), (1.15, 0)]), .05, -7)
        put(b, env(bub(src(2836, 1.5, 1.6, .9)), [(0, 0), (.2, .9), (1.2, 1), (1.5, 0)]), .65, -3)
    if i == 2:   # slower and deeper: the sea climbs the hull, revs rise, then it drowns
        put(b, env(norm(src(1435, 24.1, 2.2, 1.0)), [(0, 0), (.02, .5), (.5, 1), (1.2, .7), (2.1, 0)]), 0, -1); put(b, env(norm(hit(src(958, 19.0, 1.8, .7))), [(0, 1), (1.2, .7), (2.2, 0)]), 0, 0)
        put(b, choke(src(5033, 54.3, 2.6), [(0, 1.05), (.5, 1.0), (1.6, .4)], [(0, 0), (.03, .35), (.35, .9), (.55, 1), (.66, .15), (.78, 1), (.98, .8), (1.08, .05), (1.22, .75), (1.4, .35), (1.55, 0)]), .05, -6)
        put(b, env(bub(src(545, .9, 1.7, .95)), [(0, 0), (.3, 1), (1.4, 1), (1.7, 0)]), .95, -6); put(b, env(bub(src(546, 0, 1.4, .95)), [(0, 0), (.1, 1), (1.2, .8), (1.45, 0)]), 1.3, -4)
    b = under(b, .8, 480, .7)
    b = hp(b, 38); b = shelf(b, 110, -3, False); b = comp(norm(b), -14, 2.5, .004, .15); b = env(b, [(0, 1.1), (.5, 1), (T - .7, .7), (T, 0)]); save(name, limit(norm(b) * db((1.5, 1, 2.5)[i]), -1), -1, end=.2)

# ==================== the wave front ====================
@sound('surge')
def surge(i, name):
    # 0.0 far rumble grows, 1.5 the front breaks across the picture, then a wall of white water that drains away
    T = 5.6; b = bed(T, True); wv = lambda n, a, d, s=1.0: rms(hp(src(n, a, d, s, True), 35)) * 3
    put(b, env(rms(hp(src(2002, 5, T, .8, True), 32)) * 3, [(0, 0), (.4, .12), (1.2, .5), (1.5, 1), (2.2, .7), (3.6, .25), (5.5, 0)]), 0, -5)
    put(b, env(wv(1434, 18.4, 5.0, .85), [(0, 0), (.6, .2), (1.3, .55), (1.6, 1), (2.6, .75), (4.0, .3), (5.2, 0)]), .05, 0)
    put(b, env(wv(1435, 23.2, 4.8, .9)[:, ::-1], [(0, 0), (.6, .3), (1.0, 1), (1.9, .75), (3.2, .3), (4.6, 0)]), .55, -1)
    c = hit(src(1436, .4, 3.4, .8, True), .5); put(b, env(rms(c) * 3, [(0, 1), (1.0, .5), (3.2, 0)]), 1.5, 1)
    put(b, env(norm(hp(src(5458, 0, 2.4, .8), 30)), [(0, 0), (.04, 1), (.8, .4), (2.6, 0)]), 1.48, -5); put(b, env(rms(hp(src(1503, 5, 3.6, 1.0, True), 250)) * 3, [(0, 0), (.25, 1), (1.2, .5), (3.4, 0)]), 1.55, -5)
    m = np.stack([curve(len(b), [(0, .55), (1.5, 1), (3, 1), (5.6, .8)]), curve(len(b), [(0, 1), (1.5, 1), (3, .8), (5.6, .8)])], 1); b *= m                     # the front comes in from one side
    b = sat(norm(b), 1.1); b = bell(b, 75, 2, .8); b = shelf(b, 5000, -3); b = comp(norm(b), -10, 1.6, .01, .25); save(name, limit(norm(b) * db(1.5), -1), -1, end=.5, start=.15)

#MAIN
def main():
    global now
    want = sys.argv[1:] or list(MAKERS)
    for n, (f, i, _, g) in MAKERS.items():
        if n in want or g in want: now = n; f(i, n)
    p = f'{B}/recipes/sea_sources.tsv'; old = {}
    if os.path.exists(p):
        for l in open(p).read().split('\n')[1:]:
            if l: old.setdefault(l.split('\t')[0], []).append('\t'.join(l.split('\t')[:3] + [LICENCE]))
    for s, u in used.items(): old[s] = [f"{s}\t{INDEX[k][0]}\t{INDEX[k][1]}\t{LICENCE}" for k in u]
    with open(p, 'w') as h: h.write('sound\tsource year\tsource path\tlicence\n' + '\n'.join(l for s in MAKERS for l in old.get(s, [])) + '\n')
if __name__ == '__main__': main()
