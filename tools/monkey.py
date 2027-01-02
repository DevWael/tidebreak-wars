#!/usr/bin/env python3
"""Hands that do nonsense in the whole game: random clicks and keys, sizes of the window, lost focus, wishes to close. docs/breaker.md
  tools/monkey.py [--seed=1] [--runs=8] [--actions=2000] [--at-once=3] [--window] [FROM ...]
FROM is where it begins: home match teams survival isle harbour wild gates name mission start settings ... (else all of these in turn). Each run has the next seed, and the same
seed with the same place gives the same deeds; loading takes real time, so what they meet differs a little. --window: with a real window (xvfb), of which one picture in twenty is drawn, else without one. Needs GODOT and the built game.
The reports stay in build/monkey. The last line is MONKEY PASS or MONKEY FAIL."""
import concurrent.futures, os, re, shutil, subprocess, sys, tempfile

here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
godot = os.environ.get('GODOT') or sys.exit('set GODOT to the path of the Godot program')
options = dict((a[2:].split('=') + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
places = [a for a in sys.argv[1:] if not a.startswith('--')] or ['home', 'match', 'teams', 'survival', 'mission', 'isle', 'harbour', 'wild', 'gates', 'name', 'together-host', 'start', 'settings', 'coast-new', 'own-new']
first, runs, actions = (int(options.get(k, v)) for k, v in (('seed', 1), ('runs', len(places)), ('actions', 2000)))
out = f'{here}/build/monkey'
os.makedirs(out, exist_ok=True)
# What the engine says when it is taken down in a hurry, and what a machine without a sound or a picture says.
QUIET = re.compile(r'Clipboard is not supported|resources still in use|ObjectDB instances|at: clear|at: cleanup|leaked at exit')


def run(seed, place):
    home = tempfile.mkdtemp(prefix='monkey')
    call = [godot, '--path', f'{here}/game', '--audio-driver', 'Dummy', '--fixed-fps', '30']
    call = ['xvfb-run', '-a', '-s', '-screen 0 1920x1080x24', *call, '--rendering-method', 'gl_compatibility', '--windowed', '--resolution', '1280x720'] if 'window' in options else [call[0], '--headless', *call[1:]]
    report = f'{out}/{place}-{seed}.txt'
    with open(report, 'w') as file:
        try:
            code = subprocess.run(['/usr/bin/env', *call, '--', f'--monkey={seed}', f'--from={place}', f'--actions={actions}', *(['--seldom'] if 'window' in options else [])], env={**os.environ, 'XDG_DATA_HOME': home}, stdout=file, stderr=subprocess.STDOUT, timeout=int(options.get('limit', 400))).returncode
        except subprocess.TimeoutExpired:
            code = 'it does not end'
    shutil.rmtree(home, True)
    lines = open(report, errors='replace').read().splitlines()
    faults, last = {}, []
    for n, line in enumerate(lines):
        if line.startswith('MONKEY') and ' FAIL' not in line and ' home from ' not in line:
            last = (last + [line[7:]])[-6:]
        elif re.search(r'^ERROR|^SCRIPT ERROR|xception|MONKEY .* FAIL', line) and not QUIET.search(line) and not line.startswith('   '):
            where = next((l.strip() for l in lines[n + 1:n + 14] if re.search(r' in .*\.cs:line', l) or '.cs:' in l and 'at:' in l), '')
            key = re.sub(r'\d+', '#', line)[:160] + re.sub(r'.* in .*/', ' ', where)
            faults.setdefault(key, [line[:300], where[:200], list(last), 0])[3] += 1
    end = next((l for l in reversed(lines) if ' END pages' in l), None)
    if code != 0 or end is None:
        faults['end'] = [f'the program ended with {code}', lines[-1] if lines else '', last, 1]
    text = f"{'FAIL' if faults else 'PASS'} {place} seed {seed}: {end.split('END ')[1] if end else 'no end'}"
    for told, where, before, count in faults.values():
        text += f'\n    {count} x {told}\n        {where}\n        after: ' + ' | '.join(before)
    return text, not faults


with concurrent.futures.ThreadPoolExecutor(int(options.get('at-once', 3))) as hands:
    good = []
    for done in concurrent.futures.as_completed([hands.submit(run, first + n, places[n % len(places)]) for n in range(runs)]):
        text, well = done.result()
        good.append(well)
        print(text, flush=True)
print(f"MONKEY {'PASS' if all(good) else 'FAIL'} {sum(good)} of {len(good)}")
sys.exit(not all(good))
