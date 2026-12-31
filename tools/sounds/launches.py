"""Makes what is heard from the building when a great weapon starts, seven sounds: launch_ID for the weapons of data/game/powers.csv.
Usage: launches.py FOLDER [NAME ...]. Then: level.py --write FOLDER, and FOLDER/launch_ID0.wav becomes game/sounds/launch_ID0.ogg (ffmpeg, libvorbis, -q:a 7).

Everything is calculated: tones, steel that rings, and noise that is painted, which is noise with a loudness for each moment and each pitch.
Where a real body is needed (an engine, thunder, rain), finished files of game/sounds lie under it. All of these were made for this game; no recording of
others is in them, see docs/sources.md. One channel, because the game gives the sound its place on the map."""
import os, sys
import numpy as np, soundfile as sf
from scipy.ndimage import map_coordinates
from scipy.signal import butter, fftconvolve, istft, resample, sosfilt, stft

R = 44100
GAME = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../game/sounds/")
OURS = {"bomber.ogg", "sandstorm.ogg", "rain.ogg", "thunder0.ogg", "thunder1.ogg", "thunder2.ogg"}     # the only files that may be used here


def time(s): return np.arange(int(s * R)) / R
def curve(s, *points): return np.interp(time(s), *zip(*points))
def cut(x, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=R, output="sos"), x)
def fade(x, a=.004, b=.05):
    n, m = max(1, int(a * R)), int(b * R); x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m) ** 1.5; return x
def level(x, db):
    """The loudest twentieth of a second at so many dB."""
    return x * 10 ** (db / 20) / (np.sqrt(np.convolve(x ** 2, np.ones(2205) / 2205, "same").max()) + 1e-9)
def lay(s, *layers):
    out = np.zeros(int(s * R))
    for at, x in layers: k = int(at * R); n = min(len(x), len(out) - k); out[k:k + n] += x[:n]
    return out
def ours(name, start=0., seconds=None, speed=1.):
    assert name in OURS; x, r = sf.read(GAME + name, always_2d=True); x = x.mean(1)[int(start * r):None if seconds is None else int((start + seconds) * r)]
    return x if speed == 1 and r == R else resample(x, int(len(x) * R / r / speed))
def even(x, s=.3):
    n = int(s * R); w = np.hanning(n); e = np.sqrt(fftconvolve(np.pad(x ** 2, n, "reflect"), w / w.sum(), "same")[n:-n].clip(0)); return x / (e + e.max() * .03)
def tone(hz, parts, rng, unsteady=0.):
    """A tone with overtones whose pitch follows hz."""
    if unsteady: hz = hz * (1 + unsteady * walk(len(hz), 12, rng))
    p = 2 * np.pi * np.cumsum(hz) / R
    return sum(a * np.sin(k * p + rng.uniform(0, 6.28)) * np.clip((17000 - k * hz) / 3000, 0, 1) for k, a in enumerate(parts, 1) if a)
def walk(n, hz, rng):
    k = max(4, int(n / R * hz) + 3); return np.interp(np.linspace(0, k - 1, n), np.arange(k), rng.standard_normal(k))
def paint(s, how, rng):
    """Noise with how(t, f) as its loudness: t in seconds, f in Hz, both as fields."""
    n = int(s * R); f, t, Z = stft(rng.standard_normal(n), R, nperseg=1024, noverlap=768); return istft(Z * how(t[None, :], np.maximum(f, 20)[:, None]), R, nperseg=1024, noverlap=768)[1][:n]
def hump(f, middle, wide):
    """Loud at the pitch middle, softer to both sides. wide in octaves."""
    return np.exp(-(np.log2(f / middle) / wide) ** 2)
def steel(s, base, ring, rng, many=70, hard=1.):
    """A great piece of steel is struck: many tones without an order; the high ones die first. hard: how much of them there is."""
    t = time(s); x = np.zeros(len(t))
    for k in range(many):
        f = base * (1 + k * .55 + rng.uniform(-.25, .25)) ** 1.16
        if f > 11000: break
        a, d = rng.uniform(.2, 1) ** 1.5 * np.exp(-f / (2600 * hard)), ring / (1 + f / 500) * rng.uniform(.5, 1.3)
        x += a * np.exp(-t / d) * (np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28)) + .6 * np.sin(2 * np.pi * f * rng.uniform(1.002, 1.012) * t + rng.uniform(0, 6.28)))
    knock = rng.standard_normal(len(t)); knock = cut(knock * np.exp(-t / .007), "bp", [300, 7000]) + .35 * cut(knock * np.exp(-t / .07), "bp", [150, 2200])
    return fade(x / np.abs(x).max() + .55 * knock / np.abs(knock).max(), .0005, .1)
def blow(s, high, low, fall, rng):
    """What one feels in the stomach: a deep tone that drops, and earth."""
    t = time(s); x = np.sin(2 * np.pi * np.cumsum(low + (high - low) * np.exp(-t / .045)) / R) * np.exp(-t / fall)
    return fade(x + 1.2 * cut(rng.standard_normal(len(t)), "lp", 180, 3) * np.exp(-t / (fall * .7)), .002, .1)
def grains(s, when, long, rng):
    """Many tiny knocks at the times when: grit, sparks, drops."""
    x = np.zeros(int(s * R)); m = int(long * R * 6); d = np.exp(-np.arange(m) / (long * R))
    for at in when:
        k = int(at * R); n = min(m, len(x) - k)
        if n > 0: x[k:k + n] += rng.standard_normal(n) * d[:n] * rng.uniform(.15, 1) ** 2
    return x
def field(x, rng, wet=.3, long=2., dark=2600, walls=5):
    """The open country of a base: a few answers from buildings and hills, then a dark tail."""
    n = int(long * R); t = np.arange(n) / R; tail = cut(rng.standard_normal(n), "bp", [70, dark]) * np.exp(-6.2 * t / long) * np.clip(t / .05, 0, 1); tail /= np.sqrt((tail ** 2).sum())
    for at in np.sort(rng.uniform(.06, .55, walls)): tail[int(at * R)] += .5 * np.exp(-at * 3.5) * rng.choice([-1, 1])
    y = fftconvolve(x, cut(tail, "lp", dark * 1.6))[:len(x)]; return x + wet * y * np.sqrt((x ** 2).mean() / ((y ** 2).mean() + 1e-12))
def finish(x, push, end):
    """Glued together, nothing below 28 Hz, silence at both ends."""
    x = np.tanh(x / np.abs(x).max() * push) / np.tanh(push); return fade(cut(x, "hp", 28), .004, end)


def hammer(rng):
    """Rods fall out of the sky. The ground station calls its satellite, far above the clamps open with a blow, and three rods come down: a whistle of many tones that sinks, and more and more air."""
    L = 6.5; call = np.zeros(int(1.9 * R))
    for at, count in (.03, 8), (.95, 10):
        for k in range(count):
            t = time(.06); f = rng.choice([620, 775, 930, 1240, 1550]); a = int((at + k * .078) * R)
            call[a:a + len(t)] += (np.sin(2 * np.pi * f * t) + .4 * np.sin(4 * np.pi * f * t) + .25 * np.sin(6 * np.pi * f * t)) * np.sin(np.pi * t / .06) ** .4
    dish = tone(curve(2.1, (0, 38), (.4, 92), (1.7, 98), (2.1, 40)), [1, .8, .6, .5, .5, .3, .25, .2, .15, .1], rng, .01) * (1 + .3 * np.sin(2 * np.pi * 23 * time(2.1))) * (1 + 7 * cut(rng.standard_normal(int(2.1 * R)), "lp", 140))
    gears = cut(rng.standard_normal(int(2.1 * R)), "bp", [250, 2200]) * (.3 + .7 * np.sin(np.pi * np.cumsum(curve(2.1, (0, 6), (.4, 19), (1.7, 20), (2.1, 6))) / R) ** 8)
    power = tone(curve(2.2, (0, 45), (2.2, 130)), [1, .6, .4, .3, .2, .1], rng, .004) * curve(2.2, (0, 0), (2.0, 1), (2.2, 0))
    s = 4.3; fall = np.zeros(int(s * R))
    for k, (late, top) in enumerate(((0, 1), (.22, .86), (.47, 1.13))):                                                                         # three rods, never at one pitch
        t = time(s - late); f = top * (430 + 2300 * np.exp(-t / 1.5)); rod = sum(a * np.sin(2 * np.pi * np.cumsum(f * m * (1 + .004 * walk(len(t), 20, rng))) / R + rng.uniform(0, 6)) for m, a in ((1, 1), (1.51, .5), (2.32, .35), (3.1, .2)))
        rod = rod * (1 + .9 * cut(rng.standard_normal(len(t)), "lp", 90) * 14)                                                                    # the air tears at it
        fall[int(late * R):] += rod * np.clip(t / 1.6, 0, 1) ** 1.3 * (.75 + .25 * np.sin(2 * np.pi * (7 + 3 * k) * t))
    whistle = paint(s, lambda t, f: sum(g * np.clip((t - late) / 1.6, 0, 1) ** 1.2 * hump(f, top * (430 + 2300 * np.exp(-np.maximum(t - late, 0) / 1.5)), .07) for late, top, g in ((0, 1, 1), (.22, .86, .8), (.47, 1.13, .7))), rng)
    rush = paint(s, lambda t, f: np.clip(t / 3.1, 0, 1) ** 1.6 * (hump(f, 330 + 2200 * np.exp(-t / 1.4), 1.1) + .9 * hump(f, 90, 1.) * np.clip(t / 3, 0, 1)) * f ** -.35, rng)
    end = curve(s, (0, 1), (3.3, 1), (s, 0))
    x = lay(L, (0, level(call, -17)), (.1, level(fade(cut(dish, "lp", 1500), .1, .3), -18)), (.1, level(fade(gears, .1, .3), -23)), (.1, level(power, -25)), (2.12, level(blow(1.6, 150, 41, .5, rng), -5)), (2.12, level(steel(2.6, 118, 1.5, rng), -9)), (2.3, level(steel(1.6, 205, .7, rng), -13)),
            (2.2, level(fall * end, -17)), (2.2, level(whistle * end, -12)), (2.2, level(rush * end, -8)))
    return finish(field(x, rng, .32, 2.2), 1.5, .9)


def gun(rng):
    """A railgun as large as a tower. Heavy motors turn it with their gears, it locks with a blow, and its banks drink current: a hum that grows and a whine that climbs, until a switch as big as a door says: loaded."""
    L = 8.; s = 2.5; speed = curve(s, (0, .2), (.5, 1), (2.0, 1.06), (s, .3)); motor = tone(48 * speed, [1, .9, .8, .6, .55, .4, .3, .3, .2, .2, .15, .1], rng, .012)
    teeth = tone(48 * 7 * speed, [1, .5, .5, .3, .2], rng, .02) * (1 + .5 * np.sin(2 * np.pi * np.cumsum(12 * speed) / R)); grind = cut(rng.standard_normal(len(speed)), "bp", [180, 1500]) * (.35 + .65 * np.sin(np.pi * np.cumsum(12 * speed) / R) ** 6)
    s = 4.75; t = time(s); f = 70 * (3100 / 70) ** ((t / s) ** .9); pulse = 1 + .35 * np.sin(2 * np.pi * np.cumsum(6 + 5 * t) / R)
    whine = (tone(f, [1, .5, .35, .2, .12, .06], rng, .003) + .6 * tone(f * 1.007, [1, .4, .3, .1], rng, .003) + .5 * tone(f * .5, [1, .6, .4, .3, .2], rng)) * pulse * curve(s, (0, .25), (1, .6), (4.3, 1), (4.6, .9), (s, 0)) / (f / 300) ** .35
    mains = np.tanh(2.5 * tone(np.full(len(t), 50.), [1, .9, .3, .6, .2, .4, .1, .3], rng)) * curve(s, (0, 0), (.3, .35), (4.4, 1), (4.7, .9), (s, 0)) ** 1.3
    air = paint(s, lambda t, f: np.clip(t / 4.5, 0, 1) ** 2 * (hump(f, 300 + 2500 * (t / 4.75) ** 2, .8) + .2 * (f > 3000)) * f ** -.3, rng) * pulse * curve(s, (0, 1), (4.6, 1), (s, 0))
    sparks = cut(grains(s, rng.uniform(0, 1, 90) ** .5 * 4.6, .0016, rng), "hp", 1800)
    x = lay(L, (0, level(fade(cut(motor, "lp", 1300), .04, .25), -10)), (0, level(fade(cut(teeth, "bp", [250, 2400]), .1, .25), -17)), (0, level(fade(grind, .1, .2), -14)),
            (2.35, level(blow(1.4, 130, 38, .45, rng), -4)), (2.35, level(steel(2.4, 74, 1.3, rng), -7)), (2.44, level(steel(1.2, 160, .5, rng), -11)),
            (2.75, level(whine, -11)), (2.75, level(cut(mains, "lp", 1400), -11)), (2.75, level(air, -15)), (2.75, level(sparks, -20)),
            (7.38, level(fade(steel(.6, 190, .35, rng), .001, .3), -9)), (7.38, level(fade(blow(.6, 110, 45, .2, rng), .001, .3), -7)))
    return finish(field(x, rng, .22, 1.5), 1.6, .22)


def sun(rng):
    """Mirrors in orbit open like petals: twelve leaves of glass, each a step higher, and the light that they gather becomes a warm chord, larger and larger, over a deep ground."""
    L = 7.5; x = np.zeros(int(L * R)); steps = [0, 4, 7, 11, 12, 16, 19, 23, 24, 28, 31, 35]
    for k, up in enumerate(steps):
        f = 293.7 * 2 ** (up / 12); t = time(3.2); leaf = sum(a * np.sin(2 * np.pi * f * m * (1 + rng.uniform(-.0015, .0015)) * t + rng.uniform(0, 6.28)) * np.exp(-t / d) for m, a, d in ((1, 1, 1.), (1.003, .6, .8), (2.76, .3, .4), (5.4, .13, .15), (8.9, .05, .06)))
        leaf = lay(3.2, (.02, leaf), (0, .35 * cut(rng.standard_normal(700) * np.exp(-np.arange(700) / 90), "bp", [1500, 7000])))
        sweep = paint(.45, lambda t, g: np.sin(np.pi * np.clip(t / .45, 0, 1)) ** 2 * hump(g, 700 + 2600 * t / .45 + 90 * k, .6), rng); a = int((.02 + k * .235) * R)
        x += lay(L, (a / R, fade(leaf, .001, .6) * (1 - .035 * k)), (max(0, a / R - .12), .10 * sweep / np.abs(sweep).max()))
    s = 6.4; t = time(s); chord = np.zeros(len(t))
    for k, up in enumerate((-12, 0, 7, 12, 16, 19, 24, 28, 31)):
        for off in (-.11, .02, .09): chord += np.sin(2 * np.pi * 146.8 * 2 ** ((up + off) / 12) * t + rng.uniform(0, 6)) * np.clip((t - max(0, k - 1) * .33) / 1.7, 0, 1) / (1 + .22 * abs(k - 1)) * (1 + .12 * np.sin(2 * np.pi * (.7 + .13 * k) * t + k))
    chord = np.tanh(1.2 * chord / np.abs(chord).max()) * curve(s, (0, 0), (3.7, 1), (4.7, 1), (s, 0))
    ground = tone(np.full(len(t), 73.4), [1, .5, .25, .12], rng, .002) * curve(s, (0, 0), (3.6, 1), (4.8, .9), (s, 0)) ** 1.5
    heat = paint(5.7, lambda t, f: (hump(f, 900 + 700 * t, .9) + .25 * hump(f, 6500, .5) * (.6 + .4 * np.sin(2 * np.pi * 11 * t))) * f ** -.3, rng) * curve(5.7, (0, 0), (3.0, 1), (3.8, .8), (5.7, 0))
    return finish(field(lay(L, (0, level(x, -9)), (1., level(cut(chord, "hp", 110), -11)), (1., level(ground, -17)), (1.7, level(heat, -19))), rng, .4, 3., 5000), 1.25, 1.4)


def storm(rng):
    """The weather obeys. A thunderclap at once, over the machine a wind begins to turn, faster and faster, thunder rolls around it, and the first rain falls."""
    L = 8.5; s = 8.2; t = time(s); round_ = np.cumsum(.33 + .11 * t) / R
    turn = .5 - .5 * np.cos(2 * np.pi * round_)
    def gale(tt, f):
        w = np.interp(tt, t, turn); return (hump(f, 170 + 520 * w, .75) + .5 * hump(f, 420 + 1500 * w, .5) + .12 * w * hump(f, 3800, .9)) * (.5 + .5 * w) * f ** -.25
    wind = paint(s, gale, rng) * curve(s, (0, .35), (2.5, .75), (5.2, 1), (s, .3))
    howl = tone(210 + 260 * turn, [1, .3, .12], rng, .025) * (.15 + .85 * turn) ** 2 * curve(s, (0, 0), (2, .5), (5, 1), (s, .2))
    body = even(cut(ours("sandstorm.ogg", 0, 8.2), "lp", 900)); body = body[:len(t)] * (.4 + .6 * turn[:len(body)]) * curve(s, (0, .4), (5, 1), (s, .3))[:len(body)]
    fan = tone(curve(7.5, (0, 22), (3.5, 74), (6, 80), (7.5, 50)), [1, .9, .9, .5, .5, .3, .2], rng, .01) * curve(7.5, (0, 0), (.5, .7), (3.5, 1), (5.5, .7), (7.5, 0))
    crack = paint(1.3, lambda t, f: (np.exp(-t / .05) + .5 * np.exp(-np.abs(t - .11) / .03) + .35 * np.exp(-np.abs(t - .24) / .05) + .2 * np.exp(-t / .4)) * (f / 300) ** -.55 * np.exp(-f * t / 900), rng)
    rain = cut(ours("rain.ogg", 0, 6), "hp", 900) * curve(6, (0, 0), (3, 1), (4.2, .9), (6, 0))
    first = level(fade(ours("thunder2.ogg", 0, 3.2, .9), .002, 1.5), -6)
    x = lay(L, (0, level(fade(crack, .001, .4), -5)), (0, first), (0, level(blow(2.2, 95, 34, .8, rng), -7)), (.1, level(wind, -11)), (.1, level(body, -15)), (.1, level(howl, -22)), (.2, level(fan, -18)), (2.5, level(rain, -21)),
            (1.7, level(fade(ours("thunder1.ogg", 0, 3.4, .75), .5, 1.6), -10)), (4.6, level(fade(ours("thunder0.ogg", 0, 3.6, .75), .15, 2.4), -7)))
    return finish(field(x, rng, .2, 2.6, 1800) * curve(L, (0, 1), (6.6, 1), (L, 0)), 1.5, 1.4)


def bomber(rng):
    """A giant with eight airscrews. Four engines start one after another: a starter whines, the exhaust coughs, catches; they run up together, and the machine passes over the head and is gone, with its pitch falling."""
    L = 9.; over = 7.0; x = np.zeros(int(L * R)); t = time(L); loop = even(ours("bomber.ogg"), .4)
    pass_ = 1.04 - .17 / (1 + np.exp(-(t - over) / .22))                                                                                              # it comes, it goes: the pitch falls
    for k, at in enumerate((0., .95, 1.75, 2.45)):
        s = L - at; n = int(s * R); u = np.arange(n) / R; catch = .7 + .08 * k; top = 23.5 + .55 * k
        crank = tone(curve(catch + .15, (0, 90), (catch, 560), (catch + .15, 430)), [1, .7, .5, .3, .2, .1], rng, .01)
        rate = np.interp(u, *zip((0, 4), (.3, 6.5), (catch, 8.5), (catch + 1.1, top * .62), (5.6 - at, top), (s, top * 1.03))) * pass_[-n:]
        hits = np.flatnonzero(np.diff(np.floor(np.cumsum(rate) / R)) > 0); cough = np.zeros(n)
        for h in hits:
            early = h / R < catch
            if early and rng.random() < .3: continue
            m = min(3200, n - h); q = np.arange(m); cough[h:h + m] += (rng.standard_normal(m) * .7 + 2.4 * np.sin(2 * np.pi * (62 + 6 * k) * q / R)) * np.exp(-q / (800 if early else 500)) * rng.uniform(.6, 1.15)
        cough = (cut(cough, "lp", 1500) + 1.2 * cut(cough, "bp", [400, 2600])) * np.interp(u, [0, catch, catch + 1.5, s], [1.1, 1, .3, .12])
        blades = tone(rate * 4 * (1 + .003 * walk(n, 3, rng)), [1, .9, .7, .6, .45, .4, .3, .25, .2, .16, .13, .1, .08, .06], rng) * np.interp(u, [0, catch, catch + 1.5, 5.6 - at, s], [0, 0, .3, 1, 1])     # two airscrews on one shaft, against each other
        blades *= 1 + .25 * np.sin(2 * np.pi * np.cumsum(rate * .13) / R + k)
        speed = np.interp(u, *zip((0, .3), (catch, .36), (catch + 1.5, .6), (5.6 - at, .92 + .02 * k), (s, .95 + .02 * k))) * pass_[-n:]
        run = map_coordinates(loop, [(np.cumsum(speed) + k * 40000) % (len(loop) - 1)], order=3, mode="grid-wrap") * np.interp(u, [0, catch - .1, catch + .6, 5.6 - at, s], [0, 0, .6, 1, 1])
        x += lay(L, (at, level(fade(crank * (1 + 8 * cut(rng.standard_normal(len(crank)), "lp", 120)), .05, .2), -19 - k)), (at, level(cough, -10 - .7 * k)), (at, level(blades, -17)), (at, level(run, -8)))
    near = np.exp(-((t - over) / .75) ** 2); wash = paint(L, lambda tt, f: np.exp(-((tt - over - .12) / .6) ** 2) * hump(f, 650 - 260 * np.tanh((tt - over) / .5), 1.5) * f ** -.35, rng)
    x = x * (np.interp(t, [0, 2.6, 5.6, L], [1.9, 1.5, 1, .85]) * (.85 + .32 * near) * np.interp(t, [0, over + .3, L], [1, 1, .22]))
    far = cut(x, "lp", 420); away = np.interp(t, [0, over + .1, L], [0, 0, 1]); x = x * (1 - away) + far * away                                      # what flies away gets dull
    return finish(field(x + level(wash, -12), rng, .22, 2.2, 1800) * curve(L, (0, 1), (8.1, 1), (L, 0)), 1.6, .8)


def ash(rng):
    """A furnace under the earth is opened. Steam shoots out of the valves, a lid of many tons moves, and something dark and full of grit climbs out of the ground and breathes."""
    L = 8.5; s = 2.4
    steam = paint(s, lambda t, f: (np.clip(t / .015, 0, 1) * np.exp(-t / .75)) * (hump(f, 5200 - 1500 * t, .9) + .35 * hump(f, 1500, .7)), rng) * (1 + .15 * walk(int(s * R), 30, rng))
    lid = tone(curve(1.7, (0, 31), (.8, 44), (1.7, 26)), [1, .8, .9, .7, .8, .5, .6, .4, .4, .3, .3, .2, .2, .2], rng, .05) * (.4 + .6 * np.abs(walk(int(1.7 * R), 16, rng)).clip(0, 1.4)); scrape = cut(rng.standard_normal(int(1.7 * R)), "bp", [240, 1300]) * np.abs(walk(int(1.7 * R), 22, rng)) ** 1.5
    s = 7.1; t = time(s); breath = .5 - .5 * np.cos(2 * np.pi * np.cumsum(np.interp(t, [0, s], [.55, .85])) / R); swell = curve(s, (0, 0), (1.6, .75), (4.2, 1), (5.4, .85), (s, 0))
    dark = paint(s, lambda tt, f: (hump(f, 62 + 26 * np.interp(tt, t, breath), .9) + 1.1 * hump(f, 170 + 150 * np.interp(tt, t, breath), .7) + .22 * hump(f, 700, 1.1)), rng)
    growl = np.tanh(2.2 * tone(29 + 9 * breath + 1.5 * walk(len(t), 5, rng), [1, .9, .8, .7, .6, .5, .4, .3, .25, .2, .15, .1], rng, .04)) * (.45 + .55 * breath)
    dust = cut(even(ours("sandstorm.ogg", 0, 7.2)), "bp", [300, 2600])[:len(t)]; dust = np.pad(dust, (0, len(t) - len(dust))) * (.35 + .65 * breath)
    grit = cut(grains(s, rng.beta(2.2, 2., 1900) * s, .0011, rng), "bp", [1200, 6500]); stones = cut(grains(s, rng.beta(2.4, 1.8, 70) * s, .012, rng), "bp", [110, 900])
    x = lay(L, (0, level(steam, -13)), (.2, level(fade(lid, .15, .4), -19)), (.2, level(fade(scrape, .1, .3), -13)), (1.45, level(blow(2.4, 85, 31, .9, rng), -4)), (1.45, level(steel(1.6, 58, .5, rng, 70, .5), -15)),
            (1.3, level(dark * swell, -7)), (1.3, level(cut(growl, "lp", 700) * swell, -18)), (1.3, level(dust * swell, -14)), (1.3, level(grit * swell, -24)), (1.3, level(stones * swell, -13)))
    return finish(field(x, rng, .22, 2.4, 1500) * curve(L, (0, 1), (6.4, 1), (L, 0)), 1.7, 1.3)


def swarm(_):
    """Forty-four small motors start one after another, no two at the same pitch, and the whole cloud lifts off."""
    rng = np.random.default_rng(17); L = 7.5; x = np.zeros(int(L * R)); starts = np.sort(np.r_[.01, .12, .25, rng.uniform(.3, 3.6, 41)])
    old = lambda f, parts, seed: sum(a * np.sin(k * p + s) * (k * f < 16000) for p in [2 * np.pi * np.cumsum(f) / R] for k, (a, s) in enumerate(zip(parts, np.random.default_rng(seed).uniform(0, 6.28, len(parts))), 1))
    for k, at in enumerate(starts):
        n = int((L - at) * R); t = np.arange(n) / R; f = rng.uniform(250, 520); wake = rng.uniform(.25, .5)
        hz = f * (1 - .85 * np.exp(-t / wake)) * (1 + .012 * np.sin(2 * np.pi * rng.uniform(3, 7) * t + rng.uniform(0, 6))); hz *= np.interp(t, [0, max(.1, 4.4 - at), 5.4 - at, L - at], [1, 1, 1.22, 1.12])
        v = old(hz, [1, .7, .55, .3, .3, .18, .12, .1], k) * (1 - np.exp(-t / .06)) * rng.uniform(.5, 1); tick = rng.standard_normal(400) * np.exp(-np.arange(400) / 50); v[:400] += cut(tick, "hp", 2000) * 2.5
        s = int(at * R); x[s:s + n] += v * (1. if k > 2 else 1.6) / (1 + .02 * k)
    x = level(cut(x, "hp", 160), -12); puff = level(cut(rng.standard_normal(6 * R), "bp", [900, 5000]) * curve(6, (0, 0), (3.5, 1), (6, .4)), -22)
    return finish(lay(L, (0, x), (1.2, puff)) * curve(L, (0, 1), (5.2, 1), (6.4, .45), (L, 0)), 1.3, 1.)


MAKE = {"orbital-hammer": hammer, "thunder-gun": gun, "sunflower": sun, "monsoon": storm, "tsar-bomb": bomber, "ash-storm": ash, "thousand-wings": swarm}

if __name__ == "__main__":
    for number, (name, make) in enumerate(MAKE.items()):
        if sys.argv[2:] and name not in sys.argv[2:]: continue
        x = make(np.random.default_rng(100 + number)); sf.write(os.path.join(sys.argv[1], f"launch_{name}0.wav"), x / np.abs(x).max() * .8, R, subtype="PCM_16"); print(name, len(x) / R)
