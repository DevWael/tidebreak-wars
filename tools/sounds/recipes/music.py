"""Builds the music of Tidebreak Wars from Kevin MacLeod's catalogue (CC BY 4.0). music.py [names ...]
Each track: decode, cut at the given places, trim dead silence, fade, gain to -18 LUFS, evened out slowly, OGG Vorbis quality 6. Also writes music_sources.tsv."""
import json, os, subprocess, sys, numpy as np, soundfile as sf, pyloudnorm, scipy.ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); BASE = os.path.dirname(HERE); SRC, OUT = BASE + '/dl/music/', BASE + '/out/'; R = 44100
# name: (title, [(from, to) seconds pieces joined on the beat], fade-out seconds or 0 for the piece's own ending, why)
TRACKS = json.load(open(HERE + '/music_tracks.json'))
db = lambda v: 10 ** (v / 20)
def load(title):
    p = subprocess.run(['ffmpeg', '-v', 'error', '-i', SRC + title + '.mp3', '-ar', str(R), '-ac', '2', '-f', 'f32le', '-'], capture_output=True, check=True); return np.frombuffer(p.stdout, np.float32).reshape(-1, 2).astype(np.float64)
def even(y):
    """A slow hand on the volume: brings long quiet stretches up and long loud ones down by at most 5 dB, then softens single peaks."""
    y = y * db(-18 - pyloudnorm.Meter(R).integrated_loudness(y)); hop = R // 4; m = pyloudnorm.Meter(R); k = y.copy()
    for f in m._filters.values():
        for c in range(2): k[:, c] = f.apply_filter(k[:, c])
    e = nd.uniform_filter1d((k ** 2).sum(1), 3 * R, mode='nearest')[::hop]; l = -.691 + 10 * np.log10(e + 1e-9)
    g = nd.gaussian_filter1d(np.clip(-18 - l, -5, 5), 4, mode='nearest'); y = y * db(np.interp(np.arange(len(y)), np.arange(len(g)) * hop, g))[:, None]
    y *= db(-18 - m.integrated_loudness(y)); n = int(.004 * R) | 1; q = np.minimum(1, db(-1.6) / np.maximum(np.abs(y).max(1), 1e-9)); return y * nd.uniform_filter1d(nd.minimum_filter1d(q, 2 * n + 1), n)[:, None]
def build(name):
    title, pieces, fade, _ = TRACKS[name]; x = load(title); y = np.zeros((0, 2)); n = int(.012 * R)
    for a, b in pieces or [(0, None)]:
        part = x[int(a * R):None if b is None else int(b * R)].copy()
        if len(y):  # equal-power join of 12 ms, right before the new beat
            w = np.sin(np.linspace(0, np.pi / 2, n))[:, None]; pre = x[int(a * R) - n:int(a * R)]; y[-n:] = y[-n:] * w[::-1] + pre * w
        y = np.concatenate([y, part])
    y -= y.mean(0); level = nd.maximum_filter1d(np.abs(y).max(1), 441); top = np.percentile(level, 99); on = np.flatnonzero(level > top * db(-32 if not name in ('music_win', 'music_loss') else -44)); y = y[max(0, on[0] - int(.004 * R)):on[-1] + int(.05 * R)]
    if name not in ('music_win', 'music_loss'): y = even(y)
    y[:200] *= np.linspace(0, 1, 200)[:, None]; n = int((fade or 1.2) * R); y[-n:] *= (np.cos(np.linspace(0, np.pi / 2, n)) ** (2 if fade else 1))[:, None]
    y *= min(db(-18 - pyloudnorm.Meter(R).integrated_loudness(y)), db(-1.5) / np.abs(y).max())
    p = subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(R), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '6', '-metadata', f'title={title}', '-metadata', 'artist=Kevin MacLeod', '-metadata', 'license=CC BY 4.0', OUT + name + '.ogg'], input=y.astype(np.float32).tobytes(), check=True)
    z, r = sf.read(OUT + name + '.ogg', always_2d=True); print(f"{name} '{title}' {len(z)/r:.1f}s {r}Hz {z.shape[1]}ch L{pyloudnorm.Meter(r).integrated_loudness(z):.1f} pk{20*np.log10(np.abs(z).max()):.1f} {os.path.getsize(OUT+name+'.ogg')/1e6:.1f}MB")
for t in sys.argv[1:] or TRACKS: build(t)
with open(HERE + '/music_sources.tsv', 'w') as f:
    f.write('sound\ttitle\tauthor\tlicence\tsource\tcredit text\n')
    for n, (title, pieces, fade, _) in TRACKS.items():
        import urllib.parse as u
        credit = f'"{title}" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 / http://creativecommons.org/licenses/by/4.0/'
        f.write(f'{n}\t{title}\tKevin MacLeod\tCC BY 4.0\thttps://incompetech.com/music/royalty-free/mp3-royaltyfree/{u.quote(title)}.mp3\t{credit} (changed: level, trimmed ends{", shortened" if pieces else ""})\n')
    f.write('v_*, a_*\tKokoro-82M v1.0 speech model\thexgrad\tApache 2.0\thttps://huggingface.co/hexgrad/Kokoro-82M\tSpeech made with Kokoro-82M by hexgrad, Apache License 2.0\n')
