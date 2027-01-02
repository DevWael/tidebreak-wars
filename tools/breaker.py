#!/usr/bin/env python3
"""Tries to break a match together: real programs on this machine, and between them a network that this tool makes bad.
  tools/breaker.py [--seed=1] [--at-once=2] [--list] [CASE ...]      without a case: all that take about a minute
Each case says what goes wrong and what has to be true at the end. The last line is BREAKER PASS or BREAKER FAIL.
First: dotnet build -c Release src/TogetherTest. The reports of a case stay in build/breaker/CASE. docs/breaker.md
  --game      the whole game in place of the rules alone, without a window, and what its person sees. It needs GODOT and the built game"""
import heapq, os, random, selectors, shutil, signal, socket, subprocess, sys, threading, time

here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
program = f'{here}/src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest'
options = dict((a[2:].split('=') + [''])[:2] for a in sys.argv[1:] if a.startswith('--'))
seed = int(options.get('seed', 1))
GAME = 'game' in options


class Net(threading.Thread):
    """Everybody talks to the doors of this network and never to each other. So it works for the search of a new host too."""

    def __init__(self, delay=0, wobble=0, lost=0, twice=0, dice=1):
        super().__init__(daemon=True)
        self.bad, self.dice = (delay, wobble, lost, twice), random.Random(dice)
        self.lock, self.eyes = threading.Lock(), selectors.DefaultSelector()
        self.doors, self.homes = {}, {}     # port of a person -> his door, and the way back
        self.cut, self.alive, self.under, self.number = set(), True, [], 0
        self.carried = self.dropped = 0

    def door(self, port):
        """The address under which all others know the program at this port."""
        if port not in self.doors:
            s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            s.setsockopt(socket.SOL_SOCKET, socket.SO_RCVBUF, 1 << 20)
            s.bind(('127.0.0.1', 0))
            s.setblocking(False)
            self.doors[port] = s
            self.homes[s] = port
            self.eyes.register(s, selectors.EVENT_READ)
        return self.doors[port].getsockname()[1]

    def run(self):
        while self.alive:
            now = time.monotonic()
            wait = min(0.01, max(0, self.under[0][0] - now)) if self.under else 0.01
            for key, _ in self.eyes.select(wait):
                while True:
                    try:
                        letter, (_, port) = key.fileobj.recvfrom(2048)
                    except (BlockingIOError, ConnectionError):
                        break
                    self.take(letter, port, self.homes[key.fileobj])
            now = time.monotonic()
            while self.under and self.under[0][0] <= now:
                _, _, letter, own, to = heapq.heappop(self.under)
                if own in self.cut or to in self.cut:
                    continue
                try:
                    self.doors[own].sendto(letter, ('127.0.0.1', to))
                    self.carried += 1
                except OSError:
                    pass

    def take(self, letter, own, to):
        self.door(own)
        delay, wobble, lost, twice = self.bad
        if own in self.cut or to in self.cut or self.dice.random() * 100 < lost:
            self.dropped += 1
            return
        for _ in range(2 if self.dice.random() * 100 < twice else 1):
            self.number += 1
            heapq.heappush(self.under, (time.monotonic() + (delay + self.dice.random() * wobble) / 1000, self.number, letter, own, to))


class Person:
    """One program."""

    def __init__(self, name, folder, words, net, port=0):
        self.name, self.folder, self.lines, self.net, self.known = name, folder, [], net, port
        self.began = time.monotonic()
        self.out = f'{folder}/{name}.prints'
        if os.path.exists(self.out):
            os.remove(self.out)
        env = dict(os.environ)
        call = [program, *words, '--breathe']
        if GAME:
            own = f'{folder}/user-{name}'
            shutil.rmtree(own, True)
            env.update(XDG_DATA_HOME=own)
            to = words[0] if words[0] == 'host' else next(w for w in words if w.startswith('--at='))[5:]
            at = 'host:' + next(w for w in words if w.startswith('--port='))[7:] if to == 'host' else 'join:' + to
            call = [os.environ['GODOT'], '--headless', '--path', f'{here}/game', '--audio-driver', 'Dummy', '--', f'--break-play={at}', *words[1:]]
        self.process = subprocess.Popen([*call, f'--name={name}', f'--out={self.out}'], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, env=env)
        threading.Thread(target=self.read, daemon=True).start()

    def read(self):
        with open(f'{self.folder}/{self.name}.txt', 'w') as file:
            for line in self.process.stdout:
                self.lines.append(line.rstrip())
                file.write(line)

    def fact(self, word, usual=-1):
        for line in reversed(self.lines):
            words = line.split()
            if len(words) > 2 and words[1] == 'tick' and word in words[1:]:
                return int(words[words.index(word) + 1]) if word != 'led' else words[-1] == 'True'
        return usual

    tick = property(lambda self: self.fact('tick'))
    told = property(lambda self: ' '.join(l for l in self.lines if ' news ' in l or ' stage ' in l or ' sees ' in l))

    def port(self):
        """Where its letters come from, as the system says."""
        inodes = {os.readlink(f'/proc/{self.process.pid}/fd/{fd}') for fd in os.listdir(f'/proc/{self.process.pid}/fd') if os.path.exists(f'/proc/{self.process.pid}/fd/{fd}')}
        ports = []
        for table in 'udp', 'udp6':
            for line in open(f'/proc/net/{table}').read().splitlines()[1:] if os.path.exists(f'/proc/net/{table}') else []:
                words = line.split()
                if f'socket:[{words[9]}]' in inodes:
                    ports.append(int(words[1].split(':')[1], 16))
        return next(p for p in ports if p == self.known or p in self.net.doors)

    def prints(self):
        """What it saw: the fingerprint of every hundredth tick of every match."""
        try:
            return {(int(a), int(b)): c for a, b, c in (l.split() for l in open(self.out) if not l.startswith('#'))}
        except FileNotFoundError:
            return {}


class Case:
    def __init__(self, name, bad=(0, 0, 0, 0), people=2, computers=2, ticks=2400, speed=2, host='', guest='', again=1, longest=150, act=None, last=None, long=False, apart=None):
        self.__dict__.update(locals())
        self.people_wanted = people

    def play(self, port):
        folder = f'{here}/build/breaker/{self.name}'
        os.makedirs(folder, exist_ok=True)
        net = Net(*self.bad, dice=seed)
        net.start()
        usual = [f'--people={self.people_wanted}', f'--computers={self.computers}', f'--ticks={self.ticks}', f'--speed={self.speed}', f'--seed={seed}', f'--again={self.again}', f'--longest={self.longest + (40 if GAME else 0)}']
        self.net, self.port, self.usual, self.wrong = net, port, usual, []
        self.all = [Person('Lina', folder, ['host', f'--port={port}', *usual, *self.host.split()], net, port)]
        time.sleep(0.7)
        for n in range(1, self.people_wanted):
            self.all.append(self.join(['Omar', 'Nour', 'Sami'][n - 1], self.guest if n == 1 else ''))
        end = time.monotonic() + self.longest + (100 if GAME else 20)
        try:
            if self.act:
                self.act(self)
            for one in self.all:
                one.process.wait(max(1, end - time.monotonic()))
        except subprocess.TimeoutExpired:
            self.wrong.append('a program does not end')
        except (Stuck, StopIteration, OSError) as problem:
            self.wrong.append(str(problem) or 'no such door')
        for one in self.all:
            if one.process.poll() is None:
                one.process.send_signal(signal.SIGCONT)
                one.process.kill()
                one.process.wait()
        net.alive = False
        time.sleep(0.2)
        self.look()
        ends = ' | '.join(next((l.split(' ', 1)[1] for l in reversed(o.lines) if ' print ' in l), f'{o.name}: {o.lines[-1] if o.lines else "nothing"}') for o in self.all)
        print(f"{'FAIL' if self.wrong else 'PASS'} {self.name}: {'; '.join(self.wrong) + '. ' if self.wrong else ''}{ends}", flush=True)
        return not self.wrong

    def join(self, name, words=''):
        return Person(name, f'{here}/build/breaker/{self.name}', ['join', f'--at=127.0.0.1:{self.net.door(self.port)}', *self.usual, *words.split()], self.net)

    def look(self):
        """The same match for all: every fingerprint that two of them have is the same."""
        for one in self.all:
            for line in one.lines:
                if 'FAIL' in line or 'xception' in line:
                    self.wrong.append(f'{one.name}: {line}')
                    break
        for n, one in enumerate(self.all):
            for other in self.all[n + 1:]:
                a, b = one.prints(), other.prints()
                same = [k for k in a if k in b]
                away = [k for k in sorted(same) if a[k] != b[k] and (self.apart is None or k[1] <= self.apart)]
                if away:
                    self.wrong.append(f'{one.name} and {other.name} see two matches from {away[0]} on')
                elif not same and self.last is None:
                    self.wrong.append(f'{one.name} and {other.name} have nothing in common')
        if self.last:
            self.last(self)
        elif not self.wrong:
            for one in self.all:
                rounds = {k[0] for k in one.prints() if k[1] >= self.ticks // 100 * 100 - 100}
                if len(rounds) < self.again:
                    self.wrong.append(f'{one.name} has only {len(rounds)} of {self.again} matches to the end')

    # --- Words for the cases ---

    def until(self, what, true, seconds=60):
        end = time.monotonic() + seconds
        while not true():
            if time.monotonic() > end:
                raise Stuck(f'after {seconds} s still not: {what}')
            time.sleep(0.05)

    def at(self, tick, one=0):
        self.until(f'tick {tick}', lambda: self.all[one].tick >= tick, 90)

    def cable(self, one, out):
        port = self.all[one].port()
        (self.net.cut.add if out else self.net.cut.discard)(port)

    def need(self, true, what):
        if not true:
            self.wrong.append(what)


class Stuck(Exception):
    pass


def cut(seconds, who=1):
    def act(c):
        c.at(400)
        c.cable(who, True)
        time.sleep(seconds)
        c.cable(who, False)
    return act


def cut_long(c):
    """Both have to go on without the other."""
    c.at(400)
    c.cable(1, True)
    at = [p.tick for p in c.all]
    c.until('both play on alone', lambda: all(p.tick > a + 300 for p, a in zip(c.all, at)), 60)
    time.sleep(20)
    c.cable(1, False)


def stands_alone(c):
    c.need('ComputerPlays' in c.all[0].told or 'card:gear' in c.all[0].told, 'the host does not hear that a computer plays')
    c.need('Alone' in c.all[1].told or 'card:person' in c.all[1].told, 'the guest does not hear that he plays alone')
    if not GAME:  # nobody is left to wait for: it goes on as soon as he has heard that he is alone
        told = next((int(l.split()[0]) for l in c.all[1].lines if 'news Alone' in l), 0)
        ticks = [(int(l.split()[0]), int(l.split()[2])) for l in c.all[1].lines if ' tick ' in l]
        stood = [t for at, t in ticks if told <= at <= told + 3500]
        c.need(len(set(stood)) > 1, 'the guest is told that he plays alone, and then he waits')
    for one in c.all:
        c.need(max(k[1] for k in one.prints()) >= c.ticks - 100, f'{one.name} did not come to the end')


def cut_and_back(c):
    """There are two matches, and then the network is there again: he goes back to his friends."""
    cut_long(c)
    if GAME:
        c.until('he is back', lambda: any('is back with the others' in l for l in c.all[1].lines), 60)


def is_back(c, who=1, other=0):
    lines = c.all[who].lines
    began = next((n for n, l in enumerate(lines) if 'is back with the others' in l), None)
    c.need(began is not None, 'he does not come back')
    if began is None:
        return
    c.need(any(f' here {len(c.all)} ' in l and ' led False' in l for l in lines[began:]), 'he does not lead his army again')
    c.need(max((k[1] for k in c.all[who].prints()), default=0) >= c.ticks - 100, 'he did not come to the end')
    a, b = c.all[other].prints(), c.all[who].prints()
    late = [k for k in a if k in b and k[1] > c.ticks - 400]
    c.need(late and all(a[k] == b[k] for k in late), 'after that they do not see the same match')


def sleeps_and_back(c):
    """The computer of the host sleeps. The two others play on, and he goes back to them: two are more than one."""
    freeze(0, 40)(c)
    c.until('he is back', lambda: any('is back with the others' in l for l in c.all[0].lines), 90)


def cut_forever(c):
    c.at(390)
    c.cable(1, True)


def closes(c):
    """He wished to close, and the program was gone a moment later."""
    wish = next((int(l.split()[0]) for l in c.all[1].lines if 'wishes to close' in l), None)
    end = next((int(l.split()[2]) for l in c.all[1].lines if l.startswith('closed after')), None)
    c.need(wish and end is not None, 'the window does not close')
    stays(0)(c)


def end_of(who, how):
    def act(c):
        c.at(400)
        c.all[who].process.send_signal(how)
    return act


def stays(who):
    def last(c):
        one = c.all[who]
        c.need(max((k[1] for k in one.prints()), default=0) >= c.ticks - 100, f'{one.name}, who stayed, did not come to the end')
    return last


def soon(who):
    """One is gone before the match has begun. The other may wait for him, but not for a minute."""
    def last(c):
        lines = c.all[who].lines
        ready = next((int(l.split()[0]) for l in lines if 'stage Playing' in l), None)
        goes = next((int(l.split()[0]) for l in lines if ' tick ' in l and int(l.split()[2]) > 10), None)
        c.need(ready and goes and goes - ready < 30_000, f'he stands before the first picture for {(goes or 0) - (ready or 0)} ms')
        stays(who)(c)
    return last


def freeze(who, seconds):
    def act(c):
        c.at(400)
        c.all[who].process.send_signal(signal.SIGSTOP)
        time.sleep(seconds)
        c.all[who].process.send_signal(signal.SIGCONT)
    return act


def new_program(who):
    """His program dies, and he comes back with a new one while the match runs."""
    def act(c):
        c.at(400)
        c.all[who].process.kill()
        time.sleep(3)
        c.all.append(c.join('Omar2', f'--key=77'))
    return act


def late(c):
    c.at(400)
    c.all.append(c.join('Late'))


def robbed(c):
    """Spies were at work, and everybody saw the same thefts."""
    ends = [next((l for l in reversed(o.lines) if ' print ' in l), '') for o in c.all]
    thefts = [int(e.split(' thefts,')[0].split()[-1]) if ' thefts,' in e else -1 for e in ends]
    c.need(min(thefts) > 0 and len(set(thefts)) == 1, f'thefts {thefts}')
    c.need(all(len(o.prints()) > 100 for o in c.all), 'too few fingerprints')


def refused(what):
    def last(c):
        c.need(f'Refused {what}' in c.all[-1].told, f'the last one does not hear {what}')
    return last


def full(c):
    c.until('the table is full', lambda: 'Table' in c.all[1].told, 10)
    c.all.append(c.join('Late'))


bad = (80, 60, 3, 2)
CASES = [
    Case('spies', (20, 5, 1, 1), ticks=24000, speed=8, longest=420, last=robbed, long=True),
    Case('good', ticks=4000, speed=4),
    Case('far', (300, 0, 0, 0), speed=1, ticks=1000),
    Case('near', (20, 5, 1, 1)),
    Case('uneven', (60, 240, 0, 0), speed=2, ticks=2000),
    Case('storm', (120, 120, 15, 15), speed=2, ticks=2000),
    Case('cut5', bad, speed=2, act=cut(5)),
    Case('cut5host', bad, speed=2, act=cut(5, 0)),
    Case('cut60', speed=1, ticks=1800, act=cut_long, last=stands_alone, apart=400),
    Case('cutshort', bad, people=3, speed=2, act=lambda c: [cut(n, 1 + n % 2)(c) for n in (1, 2, 3)]),
    Case('guestleaves', bad, speed=2, guest='--do=400:close' if GAME else '--do=400:leave', last=stays(0)),
    Case('hostleaves', bad, speed=2, host='--do=400:close' if GAME else '--do=400:leave', last=stays(1)),
    Case('hostleaves3', bad, people=3, speed=2, host='--do=400:close' if GAME else '--do=400:leave', last=lambda c: (stays(1)(c), stays(2)(c))),
    Case('guestdies', bad, speed=2, act=end_of(1, signal.SIGKILL), last=stays(0)),
    Case('hostdies', bad, speed=2, act=end_of(0, signal.SIGKILL), last=stays(1)),
    Case('hostdies3', bad, people=3, speed=2, act=end_of(0, signal.SIGKILL), last=lambda c: (stays(1)(c), stays(2)(c))),
    Case('back', bad, speed=2, guest='--key=77', act=new_program(1), last=lambda c: (stays(0)(c), stays(2)(c))),
    Case('slow', speed=1, ticks=1500, guest='--tick=70'),
    Case('slowhost', speed=1, ticks=1500, host='--tick=70'),
    Case('veryslow', speed=4, ticks=1500, guest='--tick=60'),
    Case('version', guest='--stranger', longest=20, act=lambda c: (c.until('he is refused', lambda: 'Refused' in c.all[1].told, 10), c.all[0].process.kill()), last=refused('OtherVersion' if GAME else 'OtherVersion test')),
    Case('late', bad, speed=1, ticks=1500, act=late, last=lambda c: (stays(0)(c), stays(2)(c))),
    Case('full', computers=0, ticks=1000, act=full, last=lambda c: (stays(0)(c), stays(1)(c))),
    Case('pause', bad, speed=2, ticks=2600, host='--do=500:pause;501:go=2000;1500:pause;1501:go=1000', guest='--do=1000:pause;1001:go=2000;1500:pause;2000:pause;2001:go=500'),
    Case('speeds', bad, speed=1, ticks=5000, host='--do=300:speed=400;900:speed=50;950:speed=800;2500:speed=1600', guest='--do=600:speed=200;910:speed=1600;930:speed=100;2500:speed=50;2550:speed=800'),
    Case('rematch', bad, speed=8, ticks=1500, again=4),
    Case('rematch3', bad, people=3, speed=8, ticks=1200, again=4),
    Case('freeze5', bad, speed=2, act=freeze(1, 5)),
    Case('freeze30', bad, speed=2, act=freeze(1, 30)),
    Case('freeze30host', bad, speed=2, act=freeze(0, 30), last=lambda c: (stays(0)(c), stays(1)(c)), apart=400),
    Case('dieloading', guest='--builds=4000', act=lambda c: (c.until('he loads', lambda: 'Loading' in c.all[1].told, 30), c.all[1].process.kill()), last=soon(0), ticks=600),
    Case('hostdieloading', host='--builds=4000', guest='--builds=4000', act=lambda c: (c.until('he loads', lambda: 'Loading' in c.all[1].told, 30), c.all[0].process.kill()), last=soon(1), ticks=600),
    Case('hour', (40, 30, 2, 1), people=2, computers=2, ticks=72000, speed=4, longest=1500, long=True),
]


# Only with the whole game: what closing the window does while nothing goes on.
CLOSES = [
    Case('closecut', ticks=1200, guest='--do=390:close=5000', act=cut_forever, last=closes),
    Case('hands', bad, ticks=1500, host=f'--monkey={seed}', guest=f'--monkey={seed}', longest=140),
    Case('closepause', ticks=1200, guest='--do=390:pause;391:close=3000', last=closes),
    Case('cutback', speed=1, ticks=3600, longest=280, guest='--do=390:reunite', act=cut_and_back, last=is_back, apart=400),
    Case('sleepback', people=3, computers=1, speed=1, ticks=3600, longest=280, host='--do=390:reunite', act=lambda c: sleeps_and_back(c), last=lambda c: is_back(c, 0, 1), apart=400),
]
if GAME:
    CASES[-1:-1] = CLOSES
    CASES[:] = [c for c in CASES if not c.name.startswith('rematch')]  # the whole game plays only one match here


def main():
    wanted = [a for a in sys.argv[1:] if not a.startswith('--')]
    if 'list' in options:
        print('\n'.join(f"{c.name:14} {c.bad}{' long' if c.long else ''}" for c in CASES))
        return 0
    todo = [c for c in CASES if (c.name in wanted if wanted else not c.long)]
    good, lock, port = [], threading.Lock(), [48100 + os.getpid() % 500 * 20]

    def work():
        while True:
            with lock:
                if not todo:
                    return
                case, port[0] = todo.pop(0), port[0] + 1
                own = port[0]
            good.append(case.play(own))

    hands = [threading.Thread(target=work) for _ in range(int(options.get('at-once', 2)))]
    [h.start() for h in hands]
    [h.join() for h in hands]
    print(f"BREAKER {'PASS' if all(good) else 'FAIL'} {sum(good)} of {len(good)}, seed {seed}")
    return 0 if all(good) else 1


if __name__ == '__main__':
    sys.exit(main())
