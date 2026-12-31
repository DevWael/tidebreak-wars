#!/usr/bin/env python3
"""Runs the parts of the full test side by side: as many as the processors can carry and the memory has room for.
Whatever ends makes room for the next one at once, so nobody waits for the slowest of a group.
  tools/parts.py FOLDER [PART ...] [--pictures]     without a part: all parts of tools/selftest.sh, the rules, the sound and the budget
FOLDER gets a report for each part and times.txt. The last line is ALL PARTS PASS or NOT READY. The pictures of a part that failed are in
shots-PART; those of the others are thrown away, because all of them take 4 GB. --pictures keeps them.
When the disk is full a part says so: it could not write its report, and that is no fault of the game.
AT_ONCE=3 runs no more than three. The times and the memory in tools/parts.txt only decide who begins: a part that is not there is
taken for a middling one. Copy the numbers of times.txt into it now and then."""
import hashlib, os, re, shutil, signal, subprocess, sys, tempfile, time

here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
words = [a for a in sys.argv[1:] if a != '--pictures']
pictures = '--pictures' in sys.argv
if not words or words[0].startswith('-'):
    sys.exit(__doc__)
out = os.path.abspath(words[0])
os.makedirs(out, exist_ok=True)
cores = os.cpu_count()
at_once = int(os.environ.get('AT_ONCE', cores + 1))
SPARE = 1500  # MB that stay free for everything else
ALONE = {'rising', 'sound'}  # they measure milliseconds and parts of them, and another program beside them takes those away. These come first, one after the other
godot = os.environ.get('GODOT') or sys.exit('set GODOT to the path of the Godot program')


def repaired(program):
    """A copy of Godot whose C# library has the repair that players get: docs/hunt.md. Without it a test dies now and then of a fault that no player has.
    It is made once and stays in ~/.cache/tidebreak. AS_IT_COMES=1 takes Godot as it is; so does a Mac, where the copy was never tried."""
    folder = os.path.dirname(os.path.realpath(program))
    library = f'{folder}/GodotSharp/Api/Debug/GodotSharp.dll'
    if os.environ.get('AS_IT_COMES') or not sys.platform.startswith('linux') or not os.path.exists(library):
        return program
    found = open(library, 'rb').read()
    if b'GivenBackFromItsPlace' in found:
        return program
    mark = hashlib.sha256(found + open(f'{here}/src/Holder/Library.cs', 'rb').read()).hexdigest()[:12]
    copy = os.path.expanduser(f'~/.cache/tidebreak/godot-{mark}')
    if not os.path.isdir(copy):
        os.makedirs(os.path.dirname(copy), exist_ok=True)
        making = f'{copy}-{os.getpid()}'
        made = subprocess.run([f'{here}/tools/repaired_engine.sh', folder, making], capture_output=True, text=True)
        try:
            if made.returncode:
                raise OSError((made.stdout + made.stderr).strip()[-300:])
            os.rename(making, copy)
        except OSError as problem:
            shutil.rmtree(making, ignore_errors=True)
            if not os.path.isdir(copy):  # nobody else has made it meanwhile either
                print(f'The tests run with Godot as it comes, and may die of its own fault (docs/hunt.md): {problem}', flush=True)
                return program
    return f'{copy}/{os.path.basename(os.path.realpath(program))}'


godot = os.environ['GODOT'] = repaired(godot)

listed = re.search(r'^for part in \$\{PARTS:-(.*)\}; do$', open(f'{here}/tools/selftest.sh').read(), re.M).group(1).split()
known = {}
for line in open(f'{here}/tools/parts.txt'):
    if line.strip() and not line.startswith('#'):
        name, seconds, memory, load = line.split()
        known[name] = (int(seconds), int(memory), float(load))

# What is no part of the self-test: the command, and the line that says it is well.
others = {
    'rules': (['tools/rules_test.sh'], r'^Passed!', {'LINES_SHOWN': '100000'}),
    'sound': ([godot, '--headless', '--path', 'game', '--', '--soundtest'], r'^SOUNDTEST PASS', {}),
    'music': ([godot, '--headless', '--path', 'game', '--', '--soundtest', '--music'], r'^SOUNDTEST PASS', {}),
    'budget': ([godot, '--headless', '--path', 'game', '--', '--budget'], r'^BUDGET PASS', {}),
}
wanted = words[1:] or list(others) + listed + os.environ.get('MORE', '').split()


def memory_free():
    """In MB: what the machine has left, or what the group of processes that this one belongs to may still take, if that is less."""
    for line in open('/proc/meminfo'):
        if line.startswith('MemAvailable'):
            free = int(line.split()[1]) // 1024
    group = next((line.strip().split(':')[2] for line in open('/proc/self/cgroup') if ':memory:' in line), None)
    if group:
        try:
            folder = f'/sys/fs/cgroup/memory{group}'
            limit, taken = (int(open(f'{folder}/memory.{name}_in_bytes').read()) for name in ('limit', 'usage'))
            files = next(int(line.split()[1]) for line in open(f'{folder}/memory.stat') if line.startswith('total_inactive_file'))
            free = min(free, (limit - taken + files) // 1024 // 1024)
        except OSError:
            pass
    return free


def is_full():
    """Whether nothing more can be written where the reports are, or where the game keeps its files meanwhile. df is not asked: it does not know every limit."""
    for folder in {out, tempfile.gettempdir()}:
        try:
            with tempfile.TemporaryFile(dir=folder) as file:
                file.write(bytes(4_000_000))
                file.flush()
        except OSError:
            return True
    return False


def family(root):
    """All processes that a part has started, and the memory that they have for themselves, in MB."""
    parents, sizes = {}, {}
    for pid in filter(str.isdigit, os.listdir('/proc')):
        try:
            fields = open(f'/proc/{pid}/stat').read().rsplit(')', 1)[1].split()
            parents.setdefault(int(fields[1]), []).append(int(pid))
            resident, shared = open(f'/proc/{pid}/statm').read().split()[1:3]
            sizes[int(pid)] = (int(resident) - int(shared)) * 4 // 1024
        except (OSError, IndexError):
            pass
    members = [root]
    for one in members:
        members += parents.get(one, [])
    return members, sum(sizes.get(one, 0) for one in members)


class Part:
    def __init__(self, name):
        self.name = name
        self.seconds, self.memory, self.load = known.get(name, (60, 3200, 1.2))
        self.most, self.members, self.full, self.checked = 0, [], False, 0

    def start(self):
        env = dict(os.environ)
        if self.name in others:
            command, self.well, more = others[self.name]
            env.update(more)
        else:
            shots = f'{out}/shots-{self.name}'
            os.makedirs(shots, exist_ok=True)
            # The collector of C# gives memory back sooner than in a game: 0.6 GB less for a language part.
            env.update(DOTNET_GCgen0size='0x6000000', DOTNET_GCConserveMemory='7')
            env.update(PARTS=self.name, LIMIT=env.get('LIMIT', '900'))
            command, self.well = ['tools/selftest.sh', '1600x900', f'--shots={shots}'], r'^SELFTEST PASS'
        self.report = f'{out}/{self.name}.txt'
        self.began = time.time()
        self.process = subprocess.Popen(command, cwd=here, env=env, stdout=open(self.report, 'w'), stderr=subprocess.STDOUT)

    def stop(self):
        """The whole family: `timeout` gives the game a group of its own, and the game does not listen to a polite request."""
        # Who was there a moment ago too: when the shell between has ended first, nothing leads to the game any more.
        members = {*self.members, *family(self.process.pid)[0]}
        for how in signal.SIGTERM, signal.SIGKILL:
            for one in members:
                try:
                    os.kill(one, how)
                except ProcessLookupError:
                    pass
            time.sleep(0.5)

    def look(self):
        """Whether it is over."""
        if time.time() - self.checked > 5:  # when it is over its files are gone, and there may be room again
            self.checked = time.time()
            self.full = self.full or is_full()
        self.members, memory = family(self.process.pid)
        self.most = max(self.most, memory)
        if self.name in others and time.time() - self.began > 2700:
            self.stop()
        pid, _, used = os.wait4(self.process.pid, os.WNOHANG)
        if pid:
            self.worked = used.ru_utime + used.ru_stime  # of all its processes together
            self.process.returncode = 0  # nobody may wait for it again
        return pid != 0

    def tell(self):
        text = open(self.report, errors='replace').read()
        self.good = re.search(self.well, text, re.M) is not None and not re.search(r'^(?:Failed!|SELFTEST FAIL)', text, re.M)  # a run of the rules that was broken off says both, and so does a game that dies while it closes
        took = time.time() - self.began
        self.full = not self.good and (self.full or is_full() or 'No space left on device' in text)
        shots = f'{out}/shots-{self.name}'
        if self.good and not pictures and self.name not in others:
            shutil.rmtree(shots, ignore_errors=True)
        if self.full:
            print(f'DISK FULL {self.name} ({took:.0f} s): its report or its files could not be written, so it says nothing about the game', flush=True)
            return took
        print(f"{'PASS' if self.good else 'FAIL'} {self.name} ({took:.0f} s, {self.most / 1024:.1f} GB)", flush=True)
        if self.good and self.name != 'rules':
            return took
        for line in re.findall(r'^(?:FAIL|Passed!|Failed).*', text, re.M)[:20]:
            print('    ' + line, flush=True)
        return took


waiting = sorted((Part(name) for name in wanted), key=lambda p: (p.name not in ALONE, -p.seconds))
running, done, start = [], [], time.time()


def give_up(*_):
    """Whoever stops the test stops its parts too, or they would go on by themselves."""
    for part in running:
        part.stop()
    sys.exit('stopped')


signal.signal(signal.SIGTERM, give_up)
signal.signal(signal.SIGINT, give_up)
while waiting or running:
    for part in [p for p in running if p.look()]:
        running.remove(part)
        part.took = part.tell()
        done.append(part)
    # The longest first, and a short one in between when only that has room. One alone may always run.
    for part in list(waiting):
        if len(running) >= at_once or any(p.name in ALONE for p in running):
            break
        if part.name in ALONE and running:
            continue
        promised = sum(max(0, p.memory - p.most) for p in running)  # what the others have not taken yet
        fits = memory_free() - promised - SPARE > part.memory and sum(p.load for p in running) + part.load <= cores * 1.3
        if fits or not running:
            waiting.remove(part)
            part.start()
            running.append(part)
    time.sleep(0.5)
times = ''.join(f'{p.name} {p.took:.0f} {p.most} {p.worked / p.took if p.worked > p.took / 2 else p.load:.1f}\n' for p in sorted(done, key=lambda p: -p.took))
try:
    with open(f'{out}/times.txt', 'w') as file:
        file.write(times)
except OSError as problem:
    print(f'times.txt could not be written: {problem.strerror}')
bad = [p.name for p in done if not p.good and not p.full]
full = [p.name for p in done if p.full]
print(f'{len(done)} parts in {(time.time() - start) / 60:.1f} minutes')
if full:
    print(f"THE DISK WAS FULL: make room, then once more: {' '.join(full)}")
print('NOT READY: ' + ' '.join(bad + full) + f', reports in {out}' if bad or full else 'ALL PARTS PASS')
sys.exit(len(bad + full) > 0)
