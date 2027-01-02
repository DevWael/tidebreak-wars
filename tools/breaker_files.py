#!/usr/bin/env python3
"""Damages the files of a player, kills the game while it writes, takes the disk away, opens two games at once, and looks what is left.
  tools/breaker_files.py [--seed=1] [--at-once=4] [damage] [kill] [two] [full] [noright] [played]      without a word: all
The game always has to start, and what the player has earned has to be there. It plays in folders of its own. Needs GODOT, the built game, and root
for `full` and `noright`. The last line is FILES PASS or FILES FAIL. docs/breaker.md"""
import concurrent.futures, os, random, re, shutil, signal, subprocess, sys, tempfile, time

here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
godot = os.environ.get('GODOT') or sys.exit('set GODOT to the path of the Godot program')
options = dict((a[2:].split('=') + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
wanted = [a for a in sys.argv[1:] if not a.startswith('--')]
seed = int(options.get('seed', 1))
work = tempfile.mkdtemp(prefix='breaker')
bad, good = [], 0


def user(home):
    folder = f'{home}/godot/app_userdata'
    return f'{folder}/{os.listdir(folder)[0]}'


def start(home, what, more=(), before=()):
    return subprocess.Popen([*before, readable() if before else godot, '--headless', '--path', f'{here}/game', '--audio-driver', 'Dummy', '--', f'--earned={what}', *more], env={**os.environ, 'XDG_DATA_HOME': home, 'HOME': home}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)


def told(game, word='EARNED '):
    """What the game says of the player, and what went wrong."""
    try:
        text = game.communicate(timeout=60)[0]
    except subprocess.TimeoutExpired:
        game.kill()
        return {}, 'it does not end: ' + game.communicate()[0][-300:]
    line = next((l for l in text.splitlines() if l.startswith(word)), None)
    wrong = next((l for l in text.splitlines() if 'xception' in l or 'EARNED FAIL' in l), '')
    if line is None or game.returncode:
        return {}, f'it does not start, code {game.returncode}: {wrong or text[-300:]}'
    return dict(re.findall(r'(\w+)=(\S*)', line)), wrong


def say(name, wrong):
    global good
    print(f"{'FAIL' if wrong else 'PASS'} {name}{': ' + '; '.join(wrong) if wrong else ''}", flush=True)
    if wrong:
        bad.append(name)
    else:
        good += 1


def other(a, b, but=(), more=False):
    if more:  # some of it could be written
        b = {k: a[k] if a[k].isdigit() and int(v) > int(a[k]) else v for k, v in b.items()}
    return [f'{k} was {a[k]} and is {b.get(k)}' for k in a if k not in but and a[k] != b.get(k)]


# What may be gone with a damaged file: what nobody has earned. All else has to stay.
MAY = {'settings.cfg': ['volume'], 'graphics.cfg': ['size'], 'match.cfg': ['country'], 'own/one.coast': ['own'], 'saves/quick.tidesave': ['saves'], 'saves/key': ['saves'], 'evenings': ['evenings']}


def damage(first):
    base = f'{work}/base'
    files = sorted(os.path.relpath(f'{d}/{f}', user(base)) for d, _, fs in os.walk(user(base)) for f in fs if '/logs' not in d and '/shader' not in d and not f.endswith('.copy') and not f.endswith('.webp'))
    dice = random.Random(seed)

    def one(name, how):
        home = f'{work}/{name.replace("/", "-")}-{how}'
        shutil.copytree(base, home)
        path = f'{user(home)}/{name}'
        data = open(path, 'rb').read()
        new = {'cut': data[:len(data) * dice.randint(20, 80) // 100], 'empty': b'', 'zeros': bytes(len(data)), 'tail': data[:len(data) // 2] + bytes(len(data) - len(data) // 2), 'letters': bytes(b ^ (0x15 if dice.random() < 0.02 else 0) for b in data)}.get(how)
        os.remove(path)
        if how == 'folder':
            os.mkdir(path)
        else:
            open(path, 'wb').write(new)
        now, wrong = told(start(home, 'tell'))
        again, more = told(start(home, 'tell')) # what the first start has repaired or made worse
        may = list(first) if how == 'folder' else MAY.get(name) or MAY.get(name.split('/')[0], [])  # nobody gets a folder by accident: the game only has to start
        return f'{name} {how}', [w for w in [wrong, more] if w] + (other(first, now, may) + [f'the second start: {o}' for o in other(now, again)] if now else [])

    with concurrent.futures.ThreadPoolExecutor(int(options.get('at-once', 4))) as hands:
        for done in concurrent.futures.as_completed([hands.submit(one, f, h) for f in files for h in ('cut', 'empty', 'zeros', 'tail', 'letters', 'folder') if not f.endswith('-copy.jsonl')]):
            say(*done.result())


def kill(first):
    dice = random.Random(seed)

    def one(n, wait):
        home = f'{work}/kill{n}'
        shutil.copytree(f'{work}/base', home)
        wrong, last = [], {}
        for turn in range(4):
            game = start(home, 'more')
            lines = []
            for line in game.stdout:
                if line.startswith('MORE'):
                    lines.append(line)
                    if len(lines) == 1:
                        end = time.time() + wait / (turn + 1)
                    if time.time() > end:
                        game.send_signal(signal.SIGKILL)
                        break
            lines += [l for l in game.stdout if l.startswith('MORE') and l.endswith('\n')]
            game.wait()
            last = dict(re.findall(r'(\w+)=(\S*)', lines[-1])) if lines else {}
            now, fault = told(start(home, 'tell'))
            if fault:
                wrong.append(fault)
            for k in 'waves', 'record':
                if now and last and int(now[k]) < int(last[k]):
                    wrong.append(f'{k} was {last[k]} and is {now[k]}')
            if now and int(now['missions']) < 4:
                wrong.append(f"missions {now['missions']}")
        left = [f for d, _, fs in os.walk(user(home)) for f in fs if f.endswith('.old')]
        return f'killed {n}', wrong + ([f'set aside: {left}'] if left else [])

    with concurrent.futures.ThreadPoolExecutor(3) as hands:
        for done in [hands.submit(one, n, dice.uniform(0.3, 2.5)) for n in range(6)]:
            say(*done.result())


def two(first):
    """Both are open. The one wins a mission and goes on to round 8 of its war, then the other wins another mission and goes on to round 7."""
    home = f'{work}/two'
    shutil.copytree(f'{work}/base', home)
    late = start(home, 'one:7:5:7')
    time.sleep(1.5)
    quick = start(home, 'one:0:4:8')
    (_, a), (_, b) = told(quick), told(late)
    now, c = told(start(home, 'tell'))
    wrong = [w for w in (a, b, c) if w]
    for k, v in ('missions', 6), ('round', 8), ('record', 39):
        if int(now.get(k, 0)) != v:
            wrong.append(f'{k} is {now.get(k)} and not {v}')
    say('two games at once', wrong)


def full(first):
    home = f'{work}/full'
    os.mkdir(home)
    if subprocess.run(['mount', '-t', 'tmpfs', '-o', 'size=2m', 'tmpfs', home]).returncode:
        return print('SKIP full: a small disk cannot be made here')
    try:
        shutil.copytree(f'{work}/base/godot', f'{home}/godot')
        with open(f'{home}/filler', 'wb') as file:
            try:
                while True:
                    file.write(bytes(4096))
                    file.flush()
            except OSError:
                pass
        game = start(home, 'one:0:4:8')
        now, a = told(game)
        os.remove(f'{home}/filler')
        after, b = told(start(home, 'tell'))
        say('the disk is full', [w for w in (a, b) if w] + other(first, after, more=True))
    finally:
        subprocess.run(['umount', '-l', home])


def readable():
    """The engine lies where only its owner may look (the home of root). The other person gets one of his own."""
    to = f'{work}/engine'
    if not os.path.exists(to):
        shutil.copytree(os.path.dirname(godot), to)
        subprocess.run(['chmod', '-R', 'a+rX', to])
    return f'{to}/{os.path.basename(godot)}'


def noright(first):
    """Another person of this computer, who may only read."""
    os.chmod(work, 0o755)
    for how, mode in ('no right to write', 'a+rX'), ('no right to read', 'go-rwx'):
        home = f"{work}/{how.replace(' ', '-')}"
        shutil.copytree(f'{work}/base', home)
        subprocess.run(['chmod', '-R', mode, user(home) if 'read' in how else home])
        now, wrong = told(start(home, 'one:0:4:8', before=['setpriv', '--reuid=65534', '--regid=65534', '--clear-groups']))
        after, more = told(start(home, 'tell'))
        say(how, [w for w in (wrong, more) if w] + other(first, after))


def played(first):
    """A whole match with saves, replays and pictures while nothing can be written: a full disk, and a folder that is only for reading. Nothing may stop it."""
    for how in 'full', 'noright':
        home = f'{work}/played-{how}'
        os.mkdir(home)
        small = how == 'full' and not subprocess.run(['mount', '-t', 'tmpfs', '-o', 'size=3m', 'tmpfs', home]).returncode
        if how == 'full' and not small:
            print('SKIP played full: a small disk cannot be made here')
            continue
        try:
            shutil.copytree(f'{work}/base/godot', f'{home}/godot')
            if small:
                with open(f'{home}/filler', 'wb') as file:
                    try:
                        while True:
                            file.write(bytes(4096))
                            file.flush()
                    except OSError:
                        pass
            else:
                os.chmod(work, 0o755)
                subprocess.run(['chmod', '-R', 'a+rX', home])
            call = [godot, '--headless', '--path', f'{here}/game', '--audio-driver', 'Dummy', '--fixed-fps', '30', '--', f'--monkey={seed}', '--from=match', '--actions=900']
            if not small:
                call = ['setpriv', '--reuid=65534', '--regid=65534', '--clear-groups', readable(), *call[1:]]
            game = subprocess.run(call, env={**os.environ, 'XDG_DATA_HOME': home, 'HOME': home}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors='replace', timeout=400)
            # the engine says that it cannot write its own report, and it is right
            wrong = [l[:200] for l in game.stdout.splitlines() if ('xception' in l or l.startswith('ERROR') or ' FAIL' in l) and not re.search('Clipboard|still in use|ObjectDB|leaked|user://logs/', l)]
            end = ' END pages' in game.stdout
            open(f'{here}/build/played-{how}.txt', 'w').write(game.stdout)
            say(f'played with {"a full disk" if small else "no right to write"}', sorted(set(wrong))[:5] + ([] if end and not game.returncode else [f'it ended with {game.returncode}']))
        finally:
            if small:
                subprocess.run(['umount', '-l', home])


def main():
    base = f'{work}/base'
    first, wrong = told(start(base, 'fill'))
    say('fill', [wrong] if wrong else [])
    print('    ' + ' '.join(f'{k}={v}' for k, v in first.items()))
    for name, case in ('damage', damage), ('kill', kill), ('two', two), ('full', full), ('noright', noright), ('played', played):
        if not wanted or name in wanted:
            case(first)
    shutil.rmtree(work, True)
    print(f"FILES {'FAIL' if bad else 'PASS'} {good} of {good + len(bad)}, seed {seed}")
    return len(bad) > 0


if __name__ == '__main__':
    sys.exit(main())
