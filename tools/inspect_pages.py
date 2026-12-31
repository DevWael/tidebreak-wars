#!/usr/bin/env python3
"""Takes every page and panel as a player sees it and puts four pictures of each on one sheet, to be judged side by side:
English and Arabic at 1920 x 1080, and both again at 1280 x 720 with the largest letters.
  tools/inspect_pages.py FOLDER [NAME ...] [--jobs=2] [--sheets]
Without a name: all of them. --sheets makes only the sheets again. NAME is what tools/screens.sh calls it, for example home or base.
The pictures lie in FOLDER/en, ar, en-small and ar-small, the sheets as FOLDER/NAME.jpg. A game takes about 3 GB: two at once.
It needs the same as tools/look.sh, and Pillow. The questions for the judges are in docs/long-run/judge-pages.md."""
import concurrent.futures, os, pathlib, re, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont

root = pathlib.Path(__file__).resolve().parent.parent
words = [a for a in sys.argv[1:] if not a.startswith('--')]
if not words:
    sys.exit(__doc__)
folder, wanted = pathlib.Path(words[0]).resolve(), words[1:]
jobs = next((int(a[7:]) for a in sys.argv if a.startswith('--jobs=')), 2)
KINDS = {'en': ('1920x1080', 'en', []), 'ar': ('1920x1080', 'ar', []),
         'en-small': ('1280x720', 'en', ['--set=InterfaceSize:4']), 'ar-small': ('1280x720', 'ar', ['--set=InterfaceSize:4'])}

# The menus go in one game, in their order, because some choices stay. Each line after them is a game with the matches of these names.
menus = re.findall(r'"([a-z0-9-]+)"', re.search(r'string\[\] Previews = \[(.*?)\];', (root / 'game/Main.cs').read_text(), re.S).group(1))
MATCHES = ['place,strike,rebuild,short', 'base,structures,unit,commander', 'late-base,late-army,late-chosen,late-giant,late-base-night,late-army-night',
           'army,fleet,patrol,replay,allies', 'pause,options,saves-name,victory,defeat,victory-best,rival-won,rival-lost', 'shared,isle,power,parts-battle,plan-setup,plan-loading',
           'sharp-battle,sharp-won,sharp-lost,victory-medals']
groups = [','.join(menus)] + MATCHES
if wanted:
    groups = [','.join(n for n in g.split(',') if n in wanted) for g in groups]
    groups = [g for g in groups if g]


def take(job):
    kind, names = job
    size, language, more = KINDS[kind]
    out = folder / kind
    out.mkdir(parents=True, exist_ok=True)
    log = out / f"log-{names.split(',')[0]}.txt"
    with tempfile.TemporaryDirectory() as home, open(log, 'w') as told:
        subprocess.run(['xvfb-run', '-a', '-s', f'-screen 0 {size}x24', 'timeout', '-k', '5', '1700', os.environ['GODOT'], '--path', str(root / 'game'), '--audio-driver', 'Dummy', '--fixed-fps', '15',
                        '--rendering-method', 'forward_plus', '--windowed', '--resolution', size, '--', '--rough', f'--screens={out}', f'--only={names}', f'--language={language}', *more],
                       stdout=told, stderr=told, env={**os.environ, 'XDG_DATA_HOME': home})
    wrong = sorted({line.strip()[:160] for line in log.read_text(errors='replace').splitlines() if re.search(r'Exception|SCRIPT ERROR', line)})
    print(kind, names[:60], 'done', *wrong, flush=True)


if '--sheets' not in sys.argv:
    with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
        list(pool.map(take, [(k, g) for g in groups for k in KINDS]))

letters = ImageFont.truetype(next(iter(sorted(root.glob('game/assets/fonts/*.ttf')))), 22) if list(root.glob('game/assets/fonts/*.ttf')) else ImageFont.load_default(22)
made = sorted({f.stem for k in KINDS for f in (folder / k).glob('*.png')})
for name in made:
    sheet = Image.new('RGB', (2 * 1280 + 6, 2 * (720 + 30)), (20, 24, 34))
    draw = ImageDraw.Draw(sheet)
    for n, (kind, (size, language, more)) in enumerate(KINDS.items()):
        x, y = n % 2 * 1286, n // 2 * 750
        draw.text((x + 6, y + 2), f"{name}   {'English' if language == 'en' else 'Arabic'}, {size.replace('x', ' x ')}{', largest letters' if more else ''}", (235, 235, 235), letters)
        file = folder / kind / f'{name}.png'
        if file.exists():
            sheet.paste(Image.open(file).convert('RGB').resize((1280, 720), Image.LANCZOS), (x, y + 30))
        else:
            draw.text((x + 500, y + 350), 'no picture', (255, 120, 90), letters)
            print('LACKS', kind, name)
    sheet.save(folder / f'{name}.jpg', quality=88)
print(len(made), 'pages in', folder)
