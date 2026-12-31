"""Makes the gulls over the coast out of nothing: a loop of 50 s, two channels. No recording is used.
Usage: gulls.py FOLDER. Then: level.py --write FOLDER, and FOLDER/gulls.wav becomes game/sounds/gulls.ogg (ffmpeg, libvorbis, -q:a 7).

A gull has one voice in its throat that gives a tone with all its overtones, and a throat and a beak that let some of them through.
So each call here is a row of overtones over one pitch that falls, louder where the throat rings (about 1.5, 3 and 4.7 kHz), with breath in it,
a pitch that is never quite steady, and a rough moment where the voice breaks into half its pitch. No two calls are equal, and each bird has
a voice of its own. What is far away has lost its high parts in the air and comes with more of its echo from the water and the harbour."""
import os, sys
import numpy as np, soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt

RATE, LONG = 44100, 50.0
rng = np.random.default_rng(1954)


def band(x, low=None, high=None, order=2):
    kind, f = ("bp", [low, high]) if low and high else ("hp", low) if low else ("lp", high)
    return sosfilt(butter(order, f, kind, fs=RATE, output="sos"), x)


def drift(n, hz):
    """A slow random walk without a trend, about 1 in size: nothing alive is steady."""
    points = max(4, int(n / RATE * hz) + 4)
    return np.interp(np.linspace(0, points - 1, n), np.arange(points), rng.standard_normal(points))


class Bird:
    """One bird: how high it calls, how its throat rings, how rough it is."""
    def __init__(self, pitch, rough=0.3, breath=0.12):
        self.pitch, self.rough, self.breath = pitch, rough, breath
        self.rings = [(1500 * pitch * rng.uniform(.94, 1.06), 420, 1.0), (3050 * pitch ** .5 * rng.uniform(.94, 1.06), 620, .75), (4750 * rng.uniform(.95, 1.05), 850, .20), (6700, 1100, .035)]

    def note(self, seconds, pitch, loud, rough=None, open_=1.0):
        """pitch and loud: points (part of the note from 0 to 1, value). open_: how far the beak opens, more lets the high parts out."""
        n = int(seconds * RATE); at = np.linspace(0, 1, n); rough = self.rough if rough is None else rough
        hz = np.interp(at, *zip(*pitch)) * self.pitch
        k = np.hanning(int(.012 * RATE)); hz = np.convolve(np.pad(hz, len(k), "edge"), k / k.sum(), "same")[len(k):-len(k)]
        hz *= 1 + .006 * drift(n, 28) + .004 * drift(n, 90) * (1 + 2 * rough)
        phase = 2 * np.pi * np.cumsum(hz) / RATE
        env = np.interp(at, *zip(*loud)) * (1 + .10 * drift(n, 35))
        beak = np.clip(np.interp(at, [0, .12, .45, 1], [.45, 1, .85, .35]) * open_, .2, 1.2)      # it opens at once and closes slowly
        broken = rough * np.clip(np.interp(at, [0, .06, .3, .55, 1], [1.2, .8, .25, .1, .5]) + .35 * drift(n, 14), 0, 1.3)
        x = np.zeros(n)
        for h in range(1, 13):
            f = h * hz
            throat = sum(a * np.exp(-((f - c * (.93 + .07 * beak)) / w) ** 2 / 2) * (beak ** (.8 * i)) for i, (c, w, a) in enumerate(self.rings)) + .035 / h ** 1.6
            live = f < 15000
            x += throat * live * (1 + .18 * drift(n, 22)) * np.sin(h * phase + rng.uniform(0, 6.28))
            half = (h - .5) * hz                                                                        # the voice breaks: half steps between the overtones
            throat = sum(a * np.exp(-((half - c) / w) ** 2 / 2) for c, w, a in self.rings)
            x += broken * throat * .7 * np.sin((h - .5) * phase + rng.uniform(0, 6.28))
        air = rng.standard_normal(n)
        air = sum(a * band(air, max(200, c - w), c + w) for c, w, a in self.rings[:3])
        x = x * (1 + broken * .8 * band(rng.standard_normal(n), 40, 160) * 8) + air * self.breath * (3 + 5 * broken)
        return x * env * beak

    # The calls. Each gives a list of (start, sound).
    def long_call(self, count, step=.62):
        """The laugh of a big gull: some long notes that fall, then faster and shorter ones that grow tired."""
        out, t = [], 0.0
        for k in range(count):
            tired = k / max(1, count - 1); size = rng.uniform(.86, 1.14)
            long = (.66 - .26 * tired) * size; top = (1.0 + .10 * np.sin(np.pi * min(1, tired * 1.4)) - .10 * tired) * rng.uniform(.97, 1.03)
            p = [(0, 1180 * top), (rng.uniform(.05, .10), rng.uniform(1520, 1640) * top), (.18, 1470 * top), (.38, rng.uniform(1240, 1320) * top), (.65, 1120 * top), (1, rng.uniform(940, 1050) * top)]
            l = [(0, 0), (.05, .8), (.14, 1), (.4, .75), (.75, .33), (1, 0)]
            out.append((t, self.note(long, p, l, self.rough * rng.uniform(.5, 1.5)) * (.75 + .25 * np.sin(np.pi * (.25 + .6 * tired))))); t += (step * (1.12 - .42 * tired)) * rng.uniform(.93, 1.08)
        return out

    def mew(self, seconds=1.0):
        """Long and complaining: up, a while there, and down."""
        a = rng.uniform(.96, 1.04)
        return [(0, self.note(seconds, [(0, 780 * a), (.22, 1090 * a), (.5, 1150 * a), (.8, 960 * a), (1, 800 * a)], [(0, 0), (.15, .5), (.45, 1), (.75, .6), (1, 0)], self.rough * .35, .8))]

    def kek(self, count):
        """Short and dry, when somebody comes too near."""
        out, t = [], 0.0
        for k in range(count):
            a = rng.uniform(.95, 1.05); out.append((t, self.note(rng.uniform(.085, .12), [(0, 1150 * a), (.3, 1420 * a), (1, 1050 * a)], [(0, 0), (.12, 1), (.5, .7), (1, 0)], self.rough * 1.7) * rng.uniform(.7, 1))); t += rng.uniform(.15, .21)
        return out

    def scream(self):
        """The hoarse cry of the small gulls."""
        a = rng.uniform(.95, 1.05)
        return [(0, self.note(rng.uniform(.38, .6), [(0, 1500 * a), (.15, 1900 * a), (.5, 1760 * a), (1, 1380 * a)], [(0, 0), (.1, .9), (.4, 1), (.7, .5), (1, 0)], self.rough * 2.2, 1.1))]


def air(x, metres):
    """What the way through the air leaves over: the high parts go first."""
    n = len(x); f = np.fft.rfftfreq(n, 1 / RATE) / 1000
    return np.fft.irfft(np.fft.rfft(x) * 10 ** (-(metres / 100) * (.5 * f + .24 * f ** 2) / 20), n)


def shore():
    """The echo of an open harbour: a few answers from walls and water, then a thin dark tail. One for each ear."""
    n = int(1.7 * RATE); out = []
    for _ in range(2):
        t = np.arange(n) / RATE; tail = band(rng.standard_normal(n), 300, 3200) * np.exp(-t * 4.2) * np.clip(t / .06, 0, 1) * .020
        for at in rng.uniform(.03, .5, 9): tail[int(at * RATE)] += rng.choice([-1, 1]) * .22 * np.exp(-at * 4)
        out.append(tail)
    return out


def main(folder):
    n = int(LONG * RATE); extra = 6 * RATE; dry, wet = np.zeros((n + extra, 2)), np.zeros((n + extra, 2))
    big, old, small, young, pale = Bird(1.0, .34), Bird(.86, .5, .16), Bird(1.22, .30), Bird(1.12, .16, .2), Bird(.94, .22)
    # when, who, what, metres away, from where to where (-1 left, 1 right)
    plan = [
        (1.3, big, big.long_call(6), 60, -.45, -.2), (4.2, small, small.scream(), 240, .7, .6),
        (8.8, pale, pale.mew(1.05), 170, .55, .7), (10.6, pale, pale.mew(.85), 185, .7, .75), (11.4, small, small.scream(), 300, .1, .2), (12.1, small, small.scream(), 310, .15, .3),
        (17.2, old, old.long_call(8, .72), 110, .35, .1), (21.4, big, big.kek(3), 210, -.6, -.6),
        (28.4, big, big.kek(4), 85, -.7, -.55), (29.8, big, big.long_call(4, .55), 95, -.5, -.3), (31.9, young, young.mew(.7), 260, .5, .4),
        (36.4, pale, pale.long_call(7, .66), 75, .15, .45), (39.0, old, old.mew(1.1), 230, -.4, -.5), (41.6, small, small.scream(), 200, -.8, -.6), (42.5, small, small.scream(), 210, -.7, -.5),
        (46.0, old, old.long_call(5, .7), 330, -.2, 0), (48.6, young, young.scream(), 280, .6, .7)]
    for when, bird, notes, metres, left, right in plan:
        long = notes[-1][0] + 2.0
        for at, x in notes:
            x = air(np.pad(x / 2.2, (400, 400)), metres) * (60 / metres) ** .8                      # softer with the distance, but less than in life: one shall hear it
            place = left + (right - left) * at / long; a = (place + 1) * np.pi / 4; s = int((when + at) * RATE)
            late = int(.00035 * RATE * place)
            for c, gain in enumerate((np.cos(a), np.sin(a))):
                k = s + (late if c == 0 else -late); dry[k:k + len(x), c] += x * gain
            wet[s:s + len(x)] += x[:, None] * min(2.6, (metres / 60) ** .55)
    for c, tail in enumerate(shore()): dry[:, c] += fftconvolve(wet[:, c], tail)[:len(dry)] * .75
    dry[:extra] += dry[n:]; x = dry[:n]                                                                      # what sounds on after the end is heard at the beginning
    # The gaps are air, not silence: far water and wind, very soft. It is made as a ring, so there is no seam.
    f = np.fft.rfftfreq(n, 1 / RATE); level = np.sqrt((x ** 2).mean())
    for c in range(2):
        s = np.fft.rfft(rng.standard_normal(n)) * (f / 500) / (1 + (f / 500) ** 2) ** .95 * (f > 120) / (1 + (f / 4200) ** 4)
        y = np.fft.irfft(s, n); t = np.arange(n) / LONG / RATE * 2 * np.pi
        y *= 1 + .22 * np.sin(5 * t + c) + .16 * np.sin(9 * t + 2 + c) + .1 * np.sin(17 * t)
        x[:, c] += y / np.sqrt((y ** 2).mean()) * level * 10 ** (-16 / 20)
    sf.write(os.path.join(folder, "gulls.wav"), x / np.abs(x).max() * .7, RATE, subtype="PCM_16")


if __name__ == "__main__": main(sys.argv[1])
