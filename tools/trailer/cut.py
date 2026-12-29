#!/usr/bin/env python3
"""Joins the pictures and the sounds of the trailer: tools/trailer/cut.py LIST PICTURES SOUNDS OUT.mp4 [--size 1920] [--sheet SHEET.jpg]

LIST has a line for each piece, in order:
  shot NAME SECONDS [from=SECOND] [gain=DB] [fade=in,out in s] [flip] [every=N]       pictures of tools/trailer/shots.txt
  black SECONDS
  card SECONDS words...                                       words on black, | begins a new line
  name SECONDS over=SHOT [from=SECOND]                         the name of the game, over the pictures of a shot
and lines that lie under them, with their time in s, or +N for that long after the piece before:
  music FILE at=TIME from=SECOND long=SECONDS [gain=DB] [fade=in,out] [low=HZ]
  sound FILE at=TIME [from=SECOND] [long=SECONDS] [gain=DB] [fade=in,out] [speed=N] [low=HZ]
--still PICTURE.jpg OUT.jpg instead makes the picture for the start: the name low in one picture of the game.
It needs ffmpeg, numpy and pillow. Sounds come from game/sounds, the sound of a shot from SOUNDS/NAME.wav.
"""
import subprocess, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = Path(__file__).resolve().parents[2]
RATE, HZ, WIDE = 24, 48000, 2.39
args = sys.argv[1:]
def option(name, other):
    if name not in args: return other
    n = args.index(name); value = args[n + 1]; del args[n:n + 2]; return value
size, sheet, still = int(option('--size', '1920')), option('--sheet', None), option('--still', None)
if still: args = ['/dev/null', '', '', args[0]]
plan, pictures, sounds, out = args[0], Path(args[1]), Path(args[2]), args[3]
W, H = size, size * 9 // 16
OPEN = round(W / WIDE / 2) * 2

pieces, under, now = [], [], 0.0
for line in Path(plan).read_text().splitlines():
    line = line.split('#')[0].strip()
    if not line: continue
    kind, *rest = line.split(' ')
    words = dict(w.split('=', 1) for w in rest if '=' in w)
    if kind in ('music', 'sound'):
        at = words.get('at', '+0')
        under.append(dict(kind=kind, file=rest[0], at=now + float(at[1:]) if at[0] in '+-' and at[0] == '+' else now - float(at[1:]) if at[0] == '-' else float(at), words=words)); continue
    piece = dict(kind=kind, words=words, plain=[w for w in rest if '=' not in w])
    piece['seconds'] = float(piece['plain'][1] if kind == 'shot' else piece['plain'][0])
    piece['name'] = piece['plain'][0] if kind == 'shot' else kind
    # Whole pictures: the end of each piece is rounded, not its length, so nothing drifts from the music.
    piece['at'], now = now, now + piece['seconds']
    piece['first'], piece['last'] = round(piece['at'] * RATE), round(now * RATE)
    pieces.append(piece)
total = round(now * RATE)
print(f'{now:.2f} s, {total} pictures')

def font(name, high): return ImageFont.truetype(str(HERE / 'game/fonts' / name), round(high * H / 1080))
def spaced(draw, at, text, face, gap, fill):
    wide = sum(draw.textlength(c, font=face) + gap for c in text) - gap
    x = at[0] - wide / 2
    for c in text: draw.text((x, at[1]), c, font=face, fill=fill, anchor='ls'); x += draw.textlength(c, font=face) + gap
def words_on_black(text, high=58):
    picture = Image.new('RGB', (W, H)); draw = ImageDraw.Draw(picture); lines = text.split('|')
    for n, one in enumerate(lines): spaced(draw, (W / 2, H / 2 + (n - (len(lines) - 1) / 2) * high * 1.6 * H / 1080 + high * 0.36 * H / 1080), one.strip().upper(), font('Barlow-SemiBold.ttf', high), high * 0.26 * H / 1080, (226, 232, 236))
    return picture
def name_picture(credit=True):
    """The name as it stands on the first screen of the game, larger."""
    big = 3; picture = Image.new('RGBA', (W * big, H * big), (0, 0, 0, 0)); draw = ImageDraw.Draw(picture); u = H * big / 1080
    face, small = ImageFont.truetype(str(HERE / 'game/fonts/BarlowCondensed-Bold.ttf'), round(230 * u)), ImageFont.truetype(str(HERE / 'game/fonts/BarlowCondensed-Bold.ttf'), round(96 * u))
    wide = draw.textlength('TIDEBREAK', font=face); left = (W * big - wide) / 2
    draw.text((left, 560 * u), 'TIDEBREAK', font=face, fill=(240, 244, 246), anchor='ls')
    gap = 78 * u; x = (W * big - 3 * gap - sum(draw.textlength(c, font=small) for c in 'WARS')) / 2
    for c in 'WARS': draw.text((x, 672 * u), c, font=small, fill=(245, 166, 52), anchor='ls'); x += draw.textlength(c, font=small) + gap
    if credit: draw.text((W * big / 2, 1040 * u), 'Music: Kevin MacLeod (incompetech.com), CC BY 4.0, shortened', font=ImageFont.truetype(str(HERE / 'game/fonts/Barlow-Medium.ttf'), round(19 * u)), fill=(112, 120, 126), anchor='ms')
    return picture.resize((W, H), Image.Resampling.LANCZOS)

if still:
    # The picture for the start: one picture of the game, 16 to 9, with the name low in it, where the ground gets darker.
    one = np.asarray(Image.open(still).convert('RGB').resize((W, H), Image.Resampling.LANCZOS)).astype(np.float32)
    down = np.clip((np.arange(H) / H - 0.52) / 0.36, 0, 1)[:, None, None]; one *= 1 - 0.62 * down * down * (3 - 2 * down)
    picture = Image.fromarray(one.astype(np.uint8)); name = name_picture(False); picture.paste(name, (0, round(H * 0.30)), name)
    picture.save(out, quality=93, subsampling=0); sys.exit()

def pictures_of(piece):
    many = piece['last'] - piece['first']
    if piece['kind'] == 'name':
        # The picture gets darker while the name comes, so that nothing fights with it. In the last second all of it goes.
        name = name_picture(); clear = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        below = pictures_of(dict(piece, kind='shot', name=piece['words']['over'], plain=[]))
        for n, (picture, _) in enumerate(below):
            there = min(1, n / RATE / 0.9); there = there * there * (3 - 2 * there)
            dark = Image.eval(picture, lambda v: int(v * (1 - 0.45 * there)))
            dark.paste(name.convert('RGB'), (0, 0), Image.eval(name.getchannel('A'), lambda v: int(v * there)))
            yield dark, min(1, (many - n - 1) / RATE / 1.0)
        return
    if piece['kind'] != 'shot':
        whole = Image.new('RGB', (W, H)) if piece['kind'] == 'black' else words_on_black(' '.join(piece['plain'][1:]))
        ins, outs = [float(v) for v in piece['words'].get('fade', '0,0').split(',')]
        for n in range(many): yield whole, min(1, (n + 1) / RATE / ins if ins else 1, (many - n) / RATE / outs if outs else 1)
        return
    start = round(float(piece['words'].get('from', 0)) * RATE); known = sorted((pictures / piece['name']).glob('*.jpg'))
    if not known: raise SystemExit(f'no pictures of {piece["name"]}')
    numbers = np.array([int(k.stem) for k in known]); ins, outs = [float(v) for v in piece['words'].get('fade', '0,0').split(',')]
    if start + many - 1 > numbers[-1] + 24: print(f'  {piece["name"]} is too short: {numbers[-1]} of {start + many}')
    last = (None, None)
    for n in range(many):
        k = int(np.searchsorted(numbers, start + n, 'right')) - 1; k = max(0, k)
        if last[0] != k:
            one = Image.open(known[k]).convert('RGB')
            if 'flip' in piece['plain']: one = one.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            zoom = float(piece['words'].get('zoom', 1)); wide = round(W * zoom); high = round(one.height * wide / one.width)
            if one.width != wide: one = one.resize((wide, high), Image.Resampling.LANCZOS)
            left, top = (one.width - W) // 2, (one.height - OPEN) // 2
            whole = Image.new('RGB', (W, H)); whole.paste(one.crop((left, top, left + W, top + OPEN)), (0, (H - OPEN) // 2)); last = (k, whole)
        yield last[1], min(1, (n + 1) / RATE / ins if ins else 1, (many - n) / RATE / outs if outs else 1)

def load(path):
    if not Path(path).exists(): print(f'  no sound {path}'); return np.zeros((1, 2), np.float32)
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(path), '-ac', '2', '-ar', str(HZ), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).copy()
def find(name):
    for end in ('.wav', '.ogg'):
        if (HERE / 'game/sounds' / (name + end)).exists(): return HERE / 'game/sounds' / (name + end)
    raise SystemExit(f'no sound {name}')
def duller(sound, hz):
    f = np.fft.rfftfreq(len(sound), 1 / HZ); keep = 1 / np.sqrt(1 + (f / hz) ** 4)
    return np.fft.irfft(np.fft.rfft(sound, axis=0) * keep[:, None], len(sound), axis=0).astype(np.float32)
def shaped(sound, words, usual):
    gain = 10 ** (float(words.get('gain', 0)) / 20); ins, outs = [float(v) for v in words.get('fade', usual).split(',')]
    if 'low' in words: sound = duller(sound, float(words['low']))
    shape = np.ones(len(sound), np.float32); a, b = min(len(sound), int(ins * HZ)), min(len(sound), int(outs * HZ))
    if a: shape[:a] *= np.sin(np.linspace(0, np.pi / 2, a))
    if b: shape[-b:] *= np.cos(np.linspace(0, np.pi / 2, b))
    return sound * shape[:, None] * gain

mix = np.zeros((int(now * HZ) + HZ, 2), np.float32)
def lay(sound, at):
    a = max(0, int(at * HZ)); n = min(len(sound), len(mix) - a)
    if n > 0: mix[a:a + n] += sound[:n]
for piece in pieces:
    if piece['kind'] != 'shot' or piece['words'].get('gain') == 'off' or not (sounds / f'{piece["name"]}.wav').exists(): continue
    whole = load(sounds / f'{piece["name"]}.wav'); a = int(float(piece['words'].get('from', 0)) * HZ); tail = float(piece['words'].get('tail', 0.08))
    lay(shaped(whole[a:a + int((piece['seconds'] + tail) * HZ)], dict(piece['words'], fade=f'0.03,{tail + 0.02}'), '0.03,0.1'), piece['at'])
for one in under:
    words, whole = one['words'], load(find(one['file'])); a = int(float(words.get('from', 0)) * HZ)
    if 'speed' in words:
        s = float(words['speed']); x = np.arange(0, len(whole) - 1, s); whole = np.stack([np.interp(x, np.arange(len(whole)), whole[:, c]) for c in (0, 1)], 1).astype(np.float32)
    long = int(float(words.get('long', 999)) * HZ)
    if words.get('loop'): whole = np.concatenate([whole] * (1 + (a + long) // len(whole)))
    lay(shaped(whole[a:a + long], words, '0.005,0.02'), one['at'])
mix = mix[:int(now * HZ)]
# Nothing is cut off hard: above 0.7 it bends.
over = np.abs(mix) > 0.7
mix[over] = np.sign(mix[over]) * (0.7 + 0.28 * np.tanh((np.abs(mix[over]) - 0.7) / 0.28))

with tempfile.TemporaryDirectory() as folder:
    wav = f'{folder}/mix.f32'; mix.astype(np.float32).tofile(wav)
    run = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(RATE), '-i', '-', '-f', 'f32le', '-ar', str(HZ), '-ac', '2', '-i', wav,
        '-c:v', 'libx264', '-preset', 'slow' if W > 1300 else 'veryfast', '-crf', '17' if W > 1300 else '23', '-maxrate', '10M', '-bufsize', '20M', '-profile:v', 'high', '-pix_fmt', 'yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-vf', 'scale=out_color_matrix=bt709',
        '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', '-shortest', out], stdin=subprocess.PIPE)
    cells, seen = [], 0
    for piece in pieces:
        shown = piece['last'] - piece['first']; wanted = {shown // 2} if shown < 40 else {shown // 5, shown * 4 // 5}
        for n, (picture, light) in enumerate(pictures_of(piece)):
            run.stdin.write(picture.tobytes() if light >= 1 else Image.fromarray((np.asarray(picture) * light).astype(np.uint8)).tobytes())
            if sheet and n in wanted and piece['kind'] != 'black': cells.append((picture, (piece['first'] + n) / RATE, piece['name']))
    run.stdin.close()
    if run.wait(): raise SystemExit('ffmpeg failed')
if sheet:
    across, w = 5, 384; h = round(w / WIDE); rows = -(-len(cells) // across); page = Image.new('RGB', (across * (w + 6), rows * (h + 24)), (16, 18, 20)); draw = ImageDraw.Draw(page); face = ImageFont.truetype(str(HERE / 'game/fonts/Barlow-Medium.ttf'), 15)
    for n, (picture, at, name) in enumerate(cells):
        x, y = n % across * (w + 6), n // across * (h + 24)
        page.paste(picture.crop((0, (H - OPEN) // 2, W, (H + OPEN) // 2)).resize((w, h), Image.Resampling.LANCZOS), (x, y + 20)); draw.text((x + 3, y + 2), f'{at:.1f} s' + ('  ' + name if '--names' in args else ''), font=face, fill=(200, 206, 210))
    page.save(sheet, quality=86)
print(out, Path(out).stat().st_size // 1000, 'kB')
