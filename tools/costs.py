#!/usr/bin/env python3
"""What one picture of the game asks of a graphics card, counted and not timed, in about a minute. No graphics card is needed.

  tools/costs.py FOLDER                          counts the game, writes FOLDER/costs.json and says what changed since docs/long-run/costs.json
  tools/costs.py FOLDER --game=/path/to/another  counts another checkout (built and imported) that has this Weigh.cs
  tools/costs.py --compare OLD.json NEW.json     two that were counted before
  Also: --against=OLD.json  --levels=High,Medium,Low (High without a word)  --scenes=base,fight,fleet  --shaders (which shader asks for how much)  --map="Storm Coast"  --at-once=2 (needs 14 GB)
  --more="--hdr --set=Smoothing:2 --enlarge=Fsr2"  words for the game   --screen  which part of a picture moves how many MB on a screen of 3840 x 2160 with 1440 lines   --method=mobile  the other renderer of the engine

The game puts up each scene (game/Weigh.cs), and a layer below the software renderer counts (tools/looks/looks.c). What the numbers mean:
  looks     into pictures, for each point of the 3D picture, with the branches that were taken; the ground and the sea, units, shadows and all
  drawn     how often a point is worked out: 1.0 is once. An Apple card sorts out what is hidden by itself, but not behind what throws points away
  clear     layers that are see-through, for each point
  thrown    points of shaders that throw some away (discard), all layers, seen or not: an Apple card works out each of them
  shade     points of the same shaders in the picture of the shadows, for each point of the picture. The others only have a depth there, which costs next to nothing
  corners   that are worked out, in thousands
  bytes     MB that go between the card and its memory for the pictures it draws into, at 2560 x 1440. Pictures that are looked into come on top
  after     looks of what comes after the 3D picture (glow, enlarging, fog, pages of the ground)
"""
import json, os, re, shutil, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AT = 2560 * 1440 # points of the picture that everything is told for
LEVELS, SCENES = ['High', 'Medium', 'Low'], ['base', 'fight', 'stormnight', 'village']
WORDS = {'base': 'calm base', 'fight': 'battle of 300', 'stormnight': 'storm at night', 'village': 'village', 'fleet': 'twenty ships'}
COLUMNS = ['looks', 'drawn', 'clear', 'thrown', 'shade', 'corners', 'triangles', 'drawings', 'panels', 'bytes', 'after', 'memory']
option = dict((a[2:].split('=', 1) + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
rest = [a for a in sys.argv[1:] if not a.startswith('--')]


def layer(folder):
    """Builds the layer, once."""
    so, source = f'{folder}/liblooks.so', f'{ROOT}/tools/looks/looks.c'
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(source):
        subprocess.run(['gcc', '-O2', '-shared', '-fPIC', '-o', so, source, '-lpthread'], check=True)
    call = 'vkNegotiateLoaderLayerInterfaceVersion'
    json.dump({'file_format_version': '1.1.2', 'layer': {'name': 'VK_LAYER_TIDEBREAK_looks', 'type': 'GLOBAL', 'library_path': so, 'api_version': '1.4.0', 'implementation_version': '1', 'description': 'counts', 'functions': {call: call}}}, open(f'{folder}/looks.json', 'w'))


def marked(folder, game):
    """The game once more, made of links, in which each shader carries a number: so the layer knows which one it counts. Gives back the names."""
    here = f'{folder}/game'
    shutil.rmtree(here, ignore_errors=True)
    subprocess.run(['cp', '-rs', f'{game}/game', here], check=True)
    names = []
    for file in sorted(f for f in os.listdir(here) if f.endswith(('.gdshader', '.gdshaderinc'))):
        text = open(f'{here}/{file}').read()
        head = 'void fragment() {'
        if head not in text or 'shader_type canvas_item' in text or 'shader_type sky' in text: continue
        names.append((file.split('.')[0], 'discard' in re.sub('//.*', '', text)))
        number = 2003000000 + len(names)
        text = text.replace(head, f'{head} if (int(FRAGCOORD.x) == {number}) ROUGHNESS = 0.0;', 1)
        # Only where the corners are moved anyway: otherwise the engine would give the shader a program of its own for the shadows, which it has not in truth.
        if 'void vertex() {' in text and re.search(r'\bVERTEX(\.\w+)? *[-+*/]?= ', text): text = text.replace('void vertex() {', f'void vertex() {{ if (int(VERTEX.x) == {number}) VERTEX.y = 0.0;', 1)
        os.remove(f'{here}/{file}')
        open(f'{here}/{file}', 'w').write(text)
    return here, names


def start(folder, game, scenes, levels, land):
    name = '-'.join(scenes)
    os.makedirs(f'{folder}/home-{name}', exist_ok=True)
    asks = f'{folder}/asks-{name}'
    os.makedirs(asks, exist_ok=True)
    env = dict(os.environ, VK_LAYER_PATH=folder, VK_INSTANCE_LAYERS='VK_LAYER_TIDEBREAK_looks', LOOKS_FOLDER=asks, DOTNET_GCConserveMemory='7', XDG_DATA_HOME=f'{folder}/home-{name}')
    call = ['xvfb-run', '-a', '-s', '-screen 0 640x360x24', 'timeout', '-k', '5', '600', os.environ['GODOT'], '--path', game, '--resolution', '640x360', '--windowed', '--audio-driver', 'Dummy', '--fixed-fps', '15', '--verbose', '--rendering-method', option.get('method', 'forward_plus'), '--',
            f'--weigh={",".join(scenes)}', f'--map={land}', '--unrehearsed', '--warm=2', f'--levels={",".join(levels)}', '--village=1146,801', f'--shot={asks}'] + option.get('more', '').split() + (['--scale=0.6667'] if 'screen' in option else [])
    return asks, subprocess.Popen(call, env=env, stdout=open(f'{folder}/{name}.log', 'w'), stderr=subprocess.STDOUT)


def single(lines):
    """The mobile renderer draws the solid and the see-through things in one round without a name: it is the one with most shaders. '' for the usual renderer."""
    rounds = [l.split('\t')[2] for l in lines if l.startswith('S')]
    if any('Opaque' in r for r in rounds): return ''
    return max({r for r in rounds if 'hadow' not in r}, key=rounds.count)


def kind(shader, where, colours):
    """Which part of the picture a shader belongs to."""
    if colours < 0: return 'after'
    if colours == 0: return 'shade' if 'hadow' in where else 'before'
    if 'Transparent' in where: return 'clear'
    if 'Opaque' in where or 'Render Pass' in where: return 'solid'
    return 'after'


def read(path, said, names):
    size, all_, memory = said
    points = size[0] * size[1]
    shaders, one = {}, dict.fromkeys(COLUMNS, 0.0)
    lines = open(path).read().splitlines()
    if whole := single(lines): lines = [l.replace(whole, 'Render Opaque Pass' + whole.replace('Command Graph', '')) for l in lines]
    turn = lambda where: int((re.findall(r'\(L(\d+)\)', where) or ['99'])[0])
    opaque = max(turn(l.split('\t')[2]) for l in lines if l.startswith('S') and 'Opaque' in l.split('\t')[2])
    for line in lines:
        part = line.rstrip('\n').split('\t')
        if part[0] == 'S':
            (name, where), (colours, samples, ran, looks, corners) = part[1:3], map(int, part[3:8])
            what = kind(name, where, colours)
            uber, number = name.endswith(' !'), int(name.split()[0])
            name, throws = names[number - 1] if number else (f'the engine, {re.sub(r"  *[(].*", "", where)}', False)
            throws = throws and uber # units wear one paint with it and one without
            if uber and not throws: name += ' (not yet its own program)'
            # Pictures that are made before the picture have a size of their own: of shadows, of lamps.
            of = AT if what == 'shade' or what == 'after' and turn(where) < opaque else points
            one['corners'] += corners / 1000 * (what != 'before')
            if what in ('solid', 'clear'): one['looks'] += looks / of; one['drawn'] += ran / of
            if what == 'clear': one['clear'] += ran / of
            if what == 'before' and throws: one['thrown'] += ran / of
            if what == 'shade' and throws: one['shade'] += ran / of
            if what == 'after': one['after'] += looks / of
            if what in ('shade', 'before') and not throws: ran = looks = 0 # nobody asks for a colour there, so the compiler leaves all of it out
            s = shaders.setdefault(f'{what}: {name}', [0, 0, 0])
            s[0] += ran / of; s[1] += looks / of; s[2] += corners
        else:
            if 'Pre-Pass' in part[1]: continue # an Apple card has none
            loads = 0 if 'Opaque' in part[1] else float(part[3])
            one['bytes'] += (loads + float(part[4])) / 1048576 * (1 if turn(part[1]) < opaque else AT / points)
    one['triangles'], one['drawings'], one['panels'], one['memory'] = (all_[1] + all_[3]) / 1000, all_[0] + all_[2], all_[4], sum(memory)
    return {'costs': one, 'shaders': {k: v for k, v in sorted(shaders.items(), key=lambda s: -s[1][1])}}


def screen(path, wide, high):
    """What each part of the picture moves between the card and its memory, for a window of 3840 x 2160."""
    # Parts before the picture have a size of their own; all others grow with the window.
    rows, turn = {}, lambda where: int((re.findall(r'\(L(\d+)\)', where) or ['99'])[0])
    lines = open(path).read().splitlines()
    if whole := single(lines): lines = [l.replace(whole, 'Render Opaque Pass, all in one' + whole.replace('Command Graph', '')) for l in lines]
    parts = [l.split('\t') for l in lines if l.startswith('T')]
    first = min(turn(p[1]) for p in parts if 'Opaque' in p[1])
    for p in parts:
        if 'Pre-Pass' in p[1]: continue
        share = (1 if turn(p[1]) < first else 3840 * 2160 / wide / high) / 1048576
        name = re.sub(r' *\((Draw|Copy[+]Draw)\)', '', p[1])
        reads, writes = rows.get(name, (0, 0))
        rows[name] = reads + (0 if 'Opaque' in name else float(p[3]) * share), writes + float(p[4]) * share
    print(f'\n{os.path.basename(path)[:-4]}: MB for one picture, window 3840 x 2160, 1440 lines')
    for name, (reads, writes) in rows.items():
        if reads + writes > 0.5: print(f'  {name:<44}reads {reads:6.0f}   writes {writes:6.0f}')
    print(f'  {"together":<44}{sum(map(sum, rows.values())):12.0f}')


def count(folder, game, scenes, levels, land):
    folder = os.path.abspath(folder)
    os.makedirs(folder, exist_ok=True)
    layer(folder)
    rows, waits, running = {}, [scenes[i::2] for i in range(2)] if int(option.get('at-once', 1)) > 1 and len(scenes) > 1 else [scenes], []
    began = time.time()
    game, names = marked(folder, os.path.abspath(game))
    running = [start(folder, game, some, levels, land) + (some,) for some in waits]
    for asks, program, some in running:
        program.wait()
        log = open(f'{folder}/{"-".join(some)}.log', errors='replace').read()
        for name, numbers in re.findall(r'^COSTS (\S+) ([\d ]+)', log, re.M):
            n = [int(v) for v in numbers.split()]
            if 'screen' in option and os.path.exists(f'{asks}/{name}.txt'): screen(f'{asks}/{name}.txt', *n[:2])
            if os.path.exists(f'{asks}/{name}.txt'): rows[name] = read(f'{asks}/{name}.txt', (n[:2], n[2:7], n[7:9]), names)
        if len([r for r in rows if r.split('-')[0] in some]) < len(some) * len(levels): print(f'Not all scenes were counted: see {folder}/{"-".join(some)}.log')
    print(f'Counted in {time.time() - began:.0f} s.')
    return rows


def table(new, old=None):
    order = sorted(new, key=lambda r: (LEVELS.index(r.split('-')[1]), SCENES.index(r.split('-')[0]) if r.split('-')[0] in SCENES else 9))
    print(f'{"":<24}' + ''.join(f'{c:>16}' for c in COLUMNS))
    for row in order:
        cells = []
        for c in COLUMNS:
            v = new[row]['costs'][c]
            text = f'{v:.2f}' if v < 20 and c in ('looks', 'drawn', 'clear', 'thrown', 'shade', 'after') else f'{v:,.0f}'
            before = old.get(row, {}).get('costs', {}).get(c) if old else None
            if before is not None: text += f' ({(v / before - 1) * 100:+.0f}%)' if before > 0.005 else ' (new)' if v > 0.005 else ''
            cells.append(f'{text:>16}')
        scene, level = row.split('-')
        print(f'{level + ", " + WORDS.get(scene, scene):<24}' + ''.join(cells))


def shaders(new, old=None):
    for row in new:
        print(f'\n{row}: points and looks for each point of the picture')
        names = list(new[row]['shaders'])[:22]
        for name in names:
            v = new[row]['shaders'][name]
            b = (old or {}).get(row, {}).get('shaders', {}).get(name)
            print(f'  {name:<60}{v[0]:8.3f}{v[1]:9.2f}{v[2]:10,}' + (f'   before{b[0]:8.3f}{b[1]:9.2f}{b[2]:10,}' if b else ''))


if 'compare' in option:
    old, new = (json.load(open(f)) for f in rest[:2])
elif rest:
    new = count(rest[0], option.get('game', ROOT), option['scenes'].split(',') if option.get('scenes') else SCENES, option['levels'].split(',') if option.get('levels') else ['High'], option.get('map') or 'Storm Coast')
    json.dump(new, open(f'{rest[0]}/costs.json', 'w'), indent=0)
    past = option.get('against') or f'{ROOT}/docs/long-run/costs.json'
    old = json.load(open(past)) if os.path.exists(past) else None
else:
    sys.exit(__doc__)
table(new, old)
if 'shaders' in option: shaders(new, old)
