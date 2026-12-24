"""Builds the music of Tidebreak Wars from Kevin MacLeod's catalogue (CC BY 4.0). music.py [names ...]
Each track: decode, cut on the beat, trim dead silence, equalise (battle tracks only), gain to -18 LUFS, fade, OGG Vorbis quality 6. Also writes music_sources.tsv.
Level: one fixed gain for the whole piece. Where the table asks for it, a section gets its own fixed gain ("steps") or a slow hand moves the volume by at most
"ride" or "even" dB. No compressor. Single peaks above -1.6 dBFS are held down over 4 ms; the printout says by how much."""
import json, os, subprocess, sys, numpy as np, soundfile as sf, pyloudnorm, scipy.ndimage as nd, scipy.signal as sig
HERE = os.path.dirname(os.path.abspath(__file__)); BASE = os.path.dirname(HERE); SRC, OUT = BASE + '/dl/music/', BASE + '/out/'; R = 44100
# name: (title, [(from, to) seconds pieces joined on the beat], fade-out seconds or 0 for the piece's own ending, why, {options})
# options: ride = most dB of the slow volume hand; steps = fixed dB for each piece; eq = [dB of a low shelf under 110 Hz, dB of a broad lift around 1.3 kHz]
TRACKS = json.load(open(HERE + '/music_tracks.json'))
db = lambda v: 10 ** (v / 20)
def load(title):
    p = subprocess.run(['ffmpeg', '-v', 'error', '-i', SRC + title + '.mp3', '-ar', str(R), '-ac', '2', '-f', 'f32le', '-'], capture_output=True, check=True); return np.frombuffer(p.stdout, np.float32).reshape(-1, 2).astype(np.float64)
loud = lambda y: pyloudnorm.Meter(R).integrated_loudness(y)
def ride(y, most):
    """A slow hand on the volume, by at most this many dB: 10 seconds of music decide, and the change is smoothed over about 10 more. The composer's builds and drops stay."""
    k = y.copy(); hop = R // 4
    for f in pyloudnorm.Meter(R)._filters.values():
        for c in range(2): k[:, c] = f.apply_filter(k[:, c])
    l = -.691 + 10 * np.log10(nd.uniform_filter1d((k ** 2).sum(1), 10 * R, mode='nearest')[::hop] + 1e-9)
    g = nd.gaussian_filter1d(np.clip((loud(y) - l) * .6, -most, most), 16, mode='nearest'); return y * db(np.interp(np.arange(len(y)), np.arange(len(g)) * hop, g))[:, None]
def even(y, most):
    """The owner wants every moment equally loud: 3 seconds of music decide, and long quiet or loud stretches move by at most this many dB."""
    k = y.copy(); hop = R // 4
    for f in pyloudnorm.Meter(R)._filters.values():
        for c in range(2): k[:, c] = f.apply_filter(k[:, c])
    l = -.691 + 10 * np.log10(nd.uniform_filter1d((k ** 2).sum(1), 3 * R, mode='nearest')[::hop] + 1e-9)
    g = nd.gaussian_filter1d(np.clip((loud(y) - l) * .85, -most, most), 4, mode='nearest'); return y * db(np.interp(np.arange(len(y)), np.arange(len(g)) * hop, g))[:, None]
def tone(y, low, mid):
    """Low shelf at 110 Hz and a broad bell at 1.3 kHz, so a battle is clear on small speakers and leaves the deep end to the guns."""
    A = 10 ** (low / 40); w = 2 * np.pi * 110 / R; c = np.cos(w); q = 2 * A ** .5 * np.sin(w) / 2 * 2 ** .5
    y = sig.lfilter([A * (A + 1 - (A - 1) * c + q), 2 * A * (A - 1 - (A + 1) * c), A * (A + 1 - (A - 1) * c - q)], [A + 1 + (A - 1) * c + q, -2 * (A - 1 + (A + 1) * c), A + 1 + (A - 1) * c - q], y, axis=0)
    A = 10 ** (mid / 40); w = 2 * np.pi * 1300 / R; al = np.sin(w) / (2 * .5); return sig.lfilter([1 + al * A, -2 * np.cos(w), 1 - al * A], [1 + al / A, -2 * np.cos(w), 1 - al / A], y, axis=0)
def hold(y):
    """Holds single peaks under -1.6 dBFS."""
    n = int(.004 * R) | 1; q = np.minimum(1, db(-1.6) / np.maximum(np.abs(y).max(1), 1e-9)); g = nd.uniform_filter1d(nd.minimum_filter1d(q, 2 * n + 1), n)
    return y * g[:, None], f'peaks held {-20 * np.log10(g.min()):.1f} dB at most, {100 * (g < .97).mean():.2f}% of the time'
def build(name):
    title, pieces, fade, _, *more = TRACKS[name]; more = more[0] if more else {}; steps = more.get('steps', [0] * 9); x = load(title); y = np.zeros((0, 2)); n = int(.012 * R)
    for (a, b), up in zip(pieces or [(0, None)], steps):
        part = x[int(a * R):None if b is None else int(b * R)] * db(up)
        if len(y):  # equal-power join of 12 ms, right before the new beat
            w = np.sin(np.linspace(0, np.pi / 2, n))[:, None]; pre = x[int(a * R) - n:int(a * R)] * db(up); y[-n:] = y[-n:] * w[::-1] ** (2 if a == last else 1) + pre * w ** (2 if a == last else 1)  # the same music on both sides: a straight crossfade
        y = np.concatenate([y, part]); last = b
    y -= y.mean(0); level = nd.maximum_filter1d(np.abs(y).max(1), 441); top = np.percentile(level, 99); on = np.flatnonzero(level > top * db(-32 if not name in ('music_win', 'music_loss') else -44)); y = y[max(0, on[0] - int(.004 * R)):on[-1] + int(.05 * R)]
    if 'eq' in more: y = tone(y, *more['eq'])
    if 'ride' in more: y = ride(y, more['ride'])
    if 'even' in more: y = even(y, more['even'])
    y[:200] *= np.linspace(0, 1, 200)[:, None]; n = int((fade or 1.2) * R); y[-n:] *= (np.cos(np.linspace(0, np.pi / 2, n)) ** (2 if fade else 1))[:, None]
    y, held = hold(y * db(-18 - loud(y)))
    p = subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(R), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '6', '-metadata', f'title={title}', '-metadata', 'artist=Kevin MacLeod', '-metadata', 'license=CC BY 4.0', OUT + name + '.ogg'], input=y.astype(np.float32).tobytes(), check=True)
    z, r = sf.read(OUT + name + '.ogg', always_2d=True); print(f"{name} '{title}' {len(z)/r:.1f}s {r}Hz {z.shape[1]}ch L{pyloudnorm.Meter(r).integrated_loudness(z):.1f} pk{20*np.log10(np.abs(z).max()):.1f} {os.path.getsize(OUT+name+'.ogg')/1e6:.1f}MB, {held}")
for t in sys.argv[1:] or TRACKS: build(t)
with open(HERE + '/music_sources.tsv', 'w') as f:
    f.write('sound\ttitle\tauthor\tlicence\tsource\tcredit text\n')
    for n, (title, pieces, fade, _, *more) in TRACKS.items():
        import urllib.parse as u
        credit = f'"{title}" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 / http://creativecommons.org/licenses/by/4.0/'
        f.write(f'{n}\t{title}\tKevin MacLeod\tCC BY 4.0\thttps://incompetech.com/music/royalty-free/mp3-royaltyfree/{u.quote(title)}.mp3\t{credit} (changed: {"level of sections" if set(*more) & {"ride", "steps", "even"} else "level"}{", equalised" if "eq" in dict(*more) else ""}, trimmed ends{", rearranged" if len(pieces or []) > 1 else ", shortened" if pieces and pieces[0][0] else ""})\n')
    f.write('v_*, a_*\tKokoro-82M v1.0 speech model\thexgrad\tApache 2.0\thttps://huggingface.co/hexgrad/Kokoro-82M\tSpeech made with Kokoro-82M by hexgrad, Apache License 2.0\n')
