"""Makes the sounds of the giants. Low tones, noise and metal are computed here, and layers of the game's own recordings, slowed down,
give them body. giants.py [folder]    writes into game/sounds; then level.py --write brings a folder with only these files to the loudness of the others. The files in the game are .ogg."""
import sys, os, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, resample, fftconvolve
R = 44100
GAME = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../game/sounds')
OUT = sys.argv[1] if len(sys.argv) > 1 else GAME
rng = np.random.default_rng(7)

def t(sec): return np.arange(int(sec * R)) / R
def cut(x, f, kind='lp', order=4): return sosfilt(butter(order, f, kind, fs=R, output='sos'), x)
def rec(name, slower=1.0, sec=None):
    """One of the game's sounds, slower and so much deeper."""
    x, r = sf.read(next(f for f in (f'{GAME}/{name}.wav', f'{GAME}/../../tools/sounds/unused/{name}.wav') if os.path.exists(f)), always_2d=True); x = x.mean(1); x = resample(x, int(len(x) * R / r * slower)); x /= np.abs(x).max() + 1e-9
    return x if sec is None else x[:int(sec * R)]
def put(all_, x, at=0.0, gain=1.0):
    n = int(at * R); m = min(len(x), len(all_) - n)
    if m > 0: all_[n:n + m] += gain * x[:m]
def tone(sec, freq, wobble=0.0):
    f = np.broadcast_to(freq, int(sec * R)).astype(float); return np.sin(2 * np.pi * np.cumsum(f) / R + rng.uniform(0, 6) + wobble * np.sin(2 * np.pi * 5 * t(sec)))
def noise(sec): return rng.standard_normal(int(sec * R)) / 3
def swell(sec, up, down):
    x = t(sec); return np.clip(x / up, 0, 1) ** 1.5 * np.clip((sec - x) / down, 0, 1) ** 1.5
def fade(sec, tau): return np.exp(-t(sec) / tau)
def room(x, tau=1.6, wet=0.35, dark=2200):
    """An open place with hills around it."""
    tail = cut(noise(tau * 3) * fade(tau * 3, tau), dark); tail /= np.sqrt((tail ** 2).sum()); y = np.zeros(len(x)); w = fftconvolve(x, tail)[:len(x)]; y[:] = x + wet * w * np.abs(x).max() / (np.abs(w).max() + 1e-9); return y
def metal(sec, base, tau):
    """A great plate of steel that is struck."""
    y = np.zeros(int(sec * R))
    for k, part in enumerate([1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.43, 6.71]): y += tone(sec, base * part) * fade(sec, tau / (1 + 0.45 * k)) / (1 + 0.6 * k)
    return y
def thump(sec, high, low, tau): return tone(sec, low + (high - low) * np.exp(-t(sec) / 0.05)) * fade(sec, tau)
def save(name, x, drive=1.6):
    x = np.tanh(drive * x / (np.abs(x).max() + 1e-9)); x = cut(x, 24, 'hp', 2); n = int(0.004 * R); x[:n] *= np.linspace(0, 1, n); m = int(0.12 * R); x[-m:] *= np.linspace(1, 0, m) ** 2
    os.makedirs(OUT, exist_ok=True); sf.write(f'{OUT}/{name}.wav', 0.8 * x / np.abs(x).max(), R, subtype='PCM_16')

# Everybody hears this once: something very large has been begun, far away.
s = 7.0; x = np.zeros(int(s * R))
for f, g in ((41.2, 1), (61.7, .8), (82.4, .55), (123.5, .28), (164.8, .12)): put(x, tone(s, f * (1 + 0.006 * np.sin(2 * np.pi * 0.4 * t(s)))) * swell(s, 1.0, 4.2), 0, g)
put(x, metal(6, 55, 2.4), 0.15, .9); put(x, cut(rec('blast0', 3.2), 300), 0.1, 1.1)
save('giant_begun', room(x, 2.4, .6, 900))

# The Longlight wakes: a fog horn of two voices, then steam and glass.
s = 7.5; x = np.zeros(int(s * R))
horn = lambda sec, f: np.tanh(2.2 * sum(tone(sec, f * k * (1 + 0.004 * np.exp(-t(sec) * 3))) / k for k in (1, 2, 3, 4, 5))) * swell(sec, .35, .8)
put(x, horn(2.4, 73.4), .1, .8); put(x, horn(3.6, 110), 2.7, .55); put(x, horn(3.6, 73.4), 2.7, .75)
put(x, cut(noise(4), [900, 5200], 'bp') * swell(4, .3, 3.2), .8, .28)
for k, f in enumerate((587, 880, 1174)): put(x, tone(3, f) * fade(3, .9) * swell(3, .05, 1), 4.6 + .28 * k, .10)
put(x, cut(rec('boat_down0', 2.6), 600), 1.6, .5)
save('giant_wakes_longlight', room(x, 1.9, .4))

# The Domna wakes: iron that grinds, a furnace that takes breath, and a blow.
s = 7.5; x = np.zeros(int(s * R))
grind = np.sign(tone(4.5, np.linspace(17, 31, int(4.5 * R)))) * cut(noise(4.5), [140, 900], 'bp'); put(x, grind * swell(4.5, .6, 1), .1, .55)
put(x, cut(noise(4.6), [60, 420], 'bp') * swell(4.6, 3.9, .4), .6, 1.2); put(x, tone(4.6, np.linspace(38, 70, int(4.6 * R))) * swell(4.6, 3.8, .5), .6, .8)
put(x, metal(3, 71, 1.1), 4.9, 1.0); put(x, thump(2, 95, 34, .6), 4.9, 1.5); put(x, cut(noise(2.4), [700, 4200], 'bp') * fade(2.4, .7), 5.0, .3); put(x, cut(rec('blast2', 2.4), 500), 4.9, .9)
save('giant_wakes_domna', room(x, 1.7, .4))

# Steps on land and in the sea.
for n in range(3):
    s = 1.9; x = np.zeros(int(s * R)); put(x, thump(s, 90 + 9 * n, 33 + 2 * n, .34), 0, 1.4); put(x, cut(rec(f'blast{n}', 1.9 + .15 * n), 420), 0, .9)
    put(x, metal(1.4, 88 + 11 * n, .28), .02, .22); put(x, cut(noise(1.1), [200, 1500], 'bp') * fade(1.1, .22), .05, .25); save(f'giant_step{n}', room(x, .9, .25, 900))
    s = 2.4; x = np.zeros(int(s * R)); put(x, thump(1.5, 70, 32, .4), 0, 1.0); put(x, rec(f'drown{n % 2}', 1.6 + .2 * n), .03, .9); put(x, cut(noise(2), [300, 2600], 'bp') * swell(2, .12, 1.8), .1, .4); save(f'giant_wade{n}', x)

# The hammer goes up with a hiss; what follows is a step of its own.
s = 1.3; x = np.zeros(int(s * R)); put(x, cut(noise(.5), [900, 6000], 'bp') * swell(.5, .03, .4), 0, .7); put(x, tone(.6, np.linspace(50, 130, int(.6 * R))) * swell(.6, .3, .1), 0, .7); put(x, metal(.7, 104, .3), .6, .9); put(x, thump(.7, 120, 36, .25), .6, 1.5)
save('giant_hammer', x)

# A part is torn off.
s = 3.2; x = np.zeros(int(s * R)); put(x, rec('blast1', 1.4), 0, 1.0); put(x, thump(1.6, 110, 36, .4), 0, 1.0)
tear = np.tanh(3 * tone(1.7, 190 + 60 * np.sin(2 * np.pi * 1.7 * t(1.7)) + 25 * cut(rng.standard_normal(int(1.7 * R)), 20) * 40)) * cut(noise(1.7), 60) * 9; put(x, cut(tear, [150, 2600], 'bp') * swell(1.7, .2, 1.2), .25, .5); put(x, metal(2.4, 63, 1.0), .1, .7)
save('giant_part', room(x, 1.2, .3))

# It falls: iron groans deeper and deeper, for eight seconds. Then it hits the ground.
s = 8.2; x = np.zeros(int(s * R)); at = 0
for f, begin, sec in ((210, 0.2, 2.2), (165, 1.9, 2.6), (128, 3.7, 2.6), (92, 5.2, 3.0)):
    groan = np.tanh(2.6 * tone(sec, f * np.linspace(1.12, .72, int(sec * R)) * (1 + .05 * cut(rng.standard_normal(int(sec * R)), 14) * 30), .4)); put(x, cut(groan, [80, 1300], 'bp') * swell(sec, .5, 1.1), begin, .5)
put(x, cut(noise(8), [50, 260], 'bp') * swell(8, 7.2, .5), 0, 1.7); put(x, tone(8, np.linspace(62, 29, 8 * R)) * swell(8, 6.5, .4), 0, .8)
for k in range(7): put(x, cut(rec(f'blast{k % 4}', 1.3), 1400), .1 + k * 1.05, .35)
save('giant_falls', room(x, 1.4, .3))
s = 6.5; x = np.zeros(int(s * R)); put(x, thump(4, 120, 27, 1.1), 0, 1.7); put(x, rec('blast0', 3.4), 0, 1.0); put(x, rec('blast3', 2.2), .12, .8); put(x, metal(5, 47, 1.7), .02, .8); put(x, metal(3, 83, .8), .35, .4)
put(x, cut(noise(5), [90, 900], 'bp') * fade(5, 1.3), .1, .6)
for k in range(9): put(x, metal(.8, 120 + 40 * rng.random(), .2), .9 + 2.6 * rng.random(), .12)
save('giant_down', room(x, 2.4, .5, 1200))

# What each of them can do.
s = 3.6; x = np.zeros(int(s * R)); put(x, tone(.9, np.linspace(90, 420, int(.9 * R))) * swell(.9, .8, .08), 0, .6)
for k, f in enumerate((293.7, 440, 587.3, 880)): put(x, tone(2.6, f) * fade(2.6, .8), .9, .4 / (1 + .5 * k))
put(x, thump(2, 130, 42, .5), .9, 1.0); put(x, cut(noise(2.4), [1200, 7000], 'bp') * fade(2.4, .5), .9, .25); save('giant_light', room(x, 1.8, .5, 3500))
s = 5; x = np.zeros(int(s * R)); put(x, cut(noise(4.8), [45, 700], 'bp') * swell(4.8, .25, 4), 0, 1.6); put(x, rec('blast2', 2.8), 0, 1.0); put(x, thump(3, 100, 30, .9), 0, 1.3)
for k in range(8): put(x, cut(rec(f'blast{k % 4}', 1.1 + .1 * k), 1200), .3 + .33 * k, .45)
save('giant_erupts', room(x, 1.5, .3))
s = 1.8; x = np.zeros(int(s * R)); hum = np.tanh(2 * (tone(1.2, np.linspace(330, 120, int(1.2 * R))) + .6 * tone(1.2, np.linspace(495, 180, int(1.2 * R))))); put(x, hum * fade(1.2, .3), 0, .7); put(x, thump(1, 140, 44, .3), 0, 1.0); put(x, cut(noise(1.2), [1500, 8000], 'bp') * fade(1.2, .22), 0, .35); save('shot_lantern-ray', x)
s = 1.9; x = np.zeros(int(s * R)); put(x, cut(noise(1.6), [120, 1600], 'bp') * swell(1.6, .1, 1.4), 0, .8); put(x, metal(1, 97, .3), 0, .6); put(x, thump(1, 90, 40, .25), 0, .8); save('shot_ladle-slag', x)
