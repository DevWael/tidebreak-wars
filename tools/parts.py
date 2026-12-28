#!/usr/bin/env python3
"""Runs the parts of the full test side by side: as many as the processors can carry and the memory has room for.
Whatever ends makes room for the next one at once, so nobody waits for the slowest of a group.
  tools/parts.py FOLDER [PART ...]     without a part: all parts of tools/selftest.sh, the rules, the sound and the budget
FOLDER gets a report for each part, its pictures in shots-PART, and times.txt. The last line is ALL PASS or NOT READY.
AT_ONCE=3 runs no more than three. The times and the memory in tools/parts.txt only decide who begins: a part that is not there is
taken for a middling one. Copy the numbers of times.txt into it now and then."""
import os, re, subprocess, sys, time

here = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = os.path.abspath(sys.argv[1])
os.makedirs(out, exist_ok=True)
cores = os.cpu_count()
at_once = int(os.environ.get('AT_ONCE', cores + 1))
SPARE = 1500  # MB that stay free for everything else
godot = os.environ.get('GODOT') or sys.exit('set GODOT to the path of the Godot program')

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
    'budget': ([godot, '--headless', '--path', 'game', '--', '--budget'], r'^BUDGET PASS', {}),
}
wanted = sys.argv[2:] or list(others) + listed + os.environ.get('MORE', '').split()


def memory_free():
    for line in open('/proc/meminfo'):
        if line.startswith('MemAvailable'):
            return int(line.split()[1]) // 1024
    return 0


def family(root):
    """All processes that a part has started, with the memory that each has for itself, in MB."""
    parents, sizes = {}, {}
    for pid in filter(str.isdigit, os.listdir('/proc')):
        try:
            fields = open(f'/proc/{pid}/stat').read().rsplit(')', 1)[1].split()
            parents.setdefault(int(fields[1]), []).append(int(pid))
            resident, shared = open(f'/proc/{pid}/statm').read().split()[1:3]
            sizes[int(pid)] = (int(resident) - int(shared)) * 4 // 1024
        except (OSError, IndexError):
            pass
    total, todo = 0, [root]
    while todo:
        one = todo.pop()
        total += sizes.get(one, 0)
        todo += parents.get(one, [])
    return total


class Part:
    def __init__(self, name):
        self.name = name
        self.seconds, self.memory, self.load = known.get(name, (90, 3500, 1.5))
        self.most = 0

    def start(self):
        env = dict(os.environ)
        if self.name in others:
            command, self.well, more = others[self.name]
            env.update(more)
        else:
            shots = f'{out}/shots-{self.name}'
            os.makedirs(shots, exist_ok=True)
            env.update(PARTS=self.name, LIMIT=env.get('LIMIT', '900'))
            command, self.well = ['tools/selftest.sh', '1600x900', f'--shots={shots}'], r'^SELFTEST PASS'
        self.report = f'{out}/{self.name}.txt'
        self.began = time.time()
        self.used = os.times()
        self.process = subprocess.Popen(command, cwd=here, env=env, stdout=open(self.report, 'w'), stderr=subprocess.STDOUT)

    def look(self):
        """Whether it is over."""
        self.most = max(self.most, family(self.process.pid))
        if self.name in others and time.time() - self.began > 1800:
            self.process.kill()
        return self.process.poll() is not None

    def tell(self):
        text = open(self.report, errors='replace').read()
        self.good = re.search(self.well, text, re.M) is not None
        took = time.time() - self.began
        print(f"{'PASS' if self.good else 'FAIL'} {self.name} ({took:.0f} s, {self.most / 1024:.1f} GB)", flush=True)
        if self.good and self.name != 'rules':
            return took
        for line in re.findall(r'^(?:FAIL|Passed!|Failed).*', text, re.M)[:20]:
            print('    ' + line, flush=True)
        return took


waiting = sorted((Part(name) for name in wanted), key=lambda p: -p.seconds)
running, done, start = [], [], time.time()
while waiting or running:
    for part in [p for p in running if p.look()]:
        running.remove(part)
        part.took = part.tell()
        done.append(part)
    # The longest first, and a short one in between when only that has room. One alone may always run.
    for part in list(waiting):
        if len(running) >= at_once:
            break
        promised = sum(max(0, p.memory - p.most) for p in running)  # what the others have not taken yet
        fits = memory_free() - promised - SPARE > part.memory and sum(p.load for p in running) + part.load <= cores * 1.3
        if fits or not running:
            waiting.remove(part)
            part.start()
            running.append(part)
    time.sleep(0.5)
with open(f'{out}/times.txt', 'w') as file:
    for part in sorted(done, key=lambda p: -p.took):
        print(f'{part.name} {part.took:.0f} {part.most} {part.load:g}', file=file)
bad = [p.name for p in done if not p.good]
print(f'{len(done)} parts in {(time.time() - start) / 60:.1f} minutes', f"NOT READY: {' '.join(bad)}, reports in {out}" if bad else 'ALL PASS', sep='\n')
sys.exit(len(bad) > 0)
