#!/usr/bin/env python3
"""Two friends in one house, with the finished game as players get it: two computers of their own, each with its own network
card, settings folder and window. Unlike tools/two.py nothing stands still between two looks, and nothing is switched on
that a player does not have: whoever wants to think presses pause in the match. docs/two-friends.md

  tools/friends.py build                     makes the finished game for Linux from what is in the folder: build/friends/
  tools/friends.py start [a|b]               a fresh start of both, or of one
  tools/friends.py do a:STEP b:STEP STEP ..  steps of the first, of the second, or of both; then one picture of both
  tools/friends.py kill a|b | stop | wipe    a program dies | both end | and forget settings and saves
  tools/friends.py cut | mend                the cable between the two
  tools/friends.py slow a|b PERCENT          so much of one processor (0: as much as there is)
  tools/friends.py prints                    the fingerprints in the newest replay of both, compared
Steps are those of tools/hand.py (click, right, double, move, drag, key, type, wait ...), and for both at once: cut, mend,
look:FILE and run:SECONDS. That one is for a match in a pause: both windows are tiny, the first presses P, and after so long P
again. Without a graphics card nothing else keeps the speed of the match.
Needs root, and . /opt/tidebreak/env.sh first. GAME=/path/to/TidebreakWars.x86_64 takes another build.
"""
import glob, os, shutil, signal, subprocess, sys, time

os.environ.setdefault("HAND", "/tmp/friends")
os.environ.setdefault("HAND_SIZE", "1280x720")
import hand
from hand import Hand, HERE, ROOT, SIZE

GAME = os.environ.get("GAME", HERE + "/build/friends/TidebreakWars.x86_64")
GROUP = "/sys/fs/cgroup/cpu/friends-"
USER = "/home/data/godot/app_userdata/Tidebreak Wars Tide Test"


FRAMELESS = """<?xml version="1.0"?><openbox_config xmlns="http://openbox.org/3.4/rc"><applications>
<application class="*"><decor>no</decor><position force="yes"><x>0</x><y>0</y></position></application></applications></openbox_config>"""


def run(*words, check=True):
    return subprocess.run(list(map(str, words)), check=check, capture_output=True, text=True).stdout


def network():
    """A bridge is the router of the house, and each computer hangs on it with a card of its own."""
    if "house-a" in run("ip", "netns"):
        return
    run("ip", "link", "add", "house", "type", "bridge")
    run("ip", "link", "set", "house", "up")
    for n, who in enumerate("ab"):
        space = "house-" + who
        run("ip", "netns", "add", space)
        run("ip", "link", "add", "card-" + who, "type", "veth", "peer", "name", "eth0", "netns", space)
        run("ip", "link", "set", "card-" + who, "master", "house", "up")
        inside = ("ip", "-n", space)
        run(*inside, "addr", "add", f"192.168.7.{11 + n}/24", "brd", "+", "dev", "eth0")
        run(*inside, "link", "set", "lo", "up")
        run(*inside, "link", "set", "eth0", "up")


def cable(there):
    # The card of the second goes dead at the side of the router, as when somebody pulls the plug there: both still have their address.
    run("bridge", "link", "set", "dev", "card-b", "state", "3" if there else "0")


class Friend(Hand):
    def away(self, goes):
        """A tiny window costs next to nothing to draw, so the match keeps its speed without a graphics card."""
        window = self.window()
        self.x("windowsize", window, *((256, 144) if goes else SIZE.split("x")))
        self.x("windowmove", window, 0, 0)

    def tell(self, key):
        self.x("key", "--delay", "90", key)

    def env(self):
        env = super().env()
        env.pop("TIDE_JUMPS")
        return env

    def start(self, words=()):
        self.stop()
        number = next(n for n in range({"a": 300, "b": 400}[self.name], 500) if not os.path.exists(f"/tmp/.X11-unix/X{n}"))
        self.s = {"display": f":{number}", "played": 0, "shots": self.s.get("shots", 0), "slow": self.s.get("slow", 0)}
        user = self.dir + USER
        os.makedirs(user, exist_ok=True)
        if not os.path.exists(user + "/graphics.cfg"):
            open(user + "/graphics.cfg", "w").write(hand.PLAIN + "Mode=2\nWindowSize=0\n") # only a plain window can be made tiny: see away
        os.makedirs(self.dir + "/home/config/openbox", exist_ok=True)
        open(self.dir + "/home/config/openbox/rc.xml", "w").write(FRAMELESS)
        # As tools/hand.py does: a slow picture may still move the match on by its whole length.
        open(os.path.dirname(GAME) + "/override.cfg", "w").write("[physics]\n\ncommon/max_physics_steps_per_frame=240\n")
        quiet = dict(stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        self.s["screen"] = subprocess.Popen(["Xvfb", f":{number}", "-screen", "0", SIZE + "x24", "-nolisten", "tcp"], **quiet).pid
        time.sleep(1)
        self.s["frame"] = subprocess.Popen(["openbox"], env=self.env(), **quiet).pid
        time.sleep(.5)
        group = GROUP + self.name
        os.makedirs(group, exist_ok=True)
        log = open(self.dir + "/log.txt", "a")
        log.write(f"--- start {time.strftime('%H:%M:%S')}\n")
        log.flush()
        command = ["ip", "netns", "exec", "house-" + self.name, GAME, "--audio-driver", "Dummy", "--resolution", SIZE, *words]
        self.s["game"] = subprocess.Popen(command, env=self.env(), stdin=subprocess.DEVNULL, stdout=log, stderr=log, start_new_session=True).pid
        open(group + "/cgroup.procs", "w").write(str(self.s["game"]))
        self.save()
        self.slow(self.s["slow"])

    def slow(self, percent):
        open(GROUP + self.name + "/cpu.cfs_quota_us", "w").write(str(int(percent) * 1000 if int(percent) else -1))
        self.s["slow"] = int(percent)
        self.save()

    def kill(self):
        os.killpg(self.s["game"], signal.SIGKILL)

    def newest(self, pattern):
        return max(glob.glob(self.dir + USER + "/" + pattern, recursive=True), key=os.path.getmtime, default=None)


HANDS = {"a": Friend("a"), "b": Friend("b")}


def both(do):
    import concurrent.futures
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        for job in [pool.submit(do, h) for h in HANDS.values()]:
            job.result()


def step(word):
    who, _, rest = word.partition(":")
    if who in HANDS:
        HANDS[who].step(rest)
    elif who in ("cut", "mend"):
        cable(who == "mend")
    elif who == "wait":
        time.sleep(float(rest))
    elif who == "run":
        # It goes and stands still while nothing is drawn: a computer that draws slowly slows the match down for both.
        seconds, _, speed = rest.partition(",")
        both(lambda h: h.away(True))
        time.sleep(1)
        HANDS["a"].tell("p")
        time.sleep(float(seconds))
        HANDS["a"].tell("p")
        time.sleep(.7)
        both(lambda h: h.away(False))
    elif who == "look":
        look(rest or None)
    else:
        both(lambda h: h.step(word))


def look(to=None):
    both(lambda h: subprocess.run(["import", "-window", "root", "-quality", "88", h.dir + "/now.jpg"], env=h.env(), check=True))
    HANDS["a"].s["shots"] += 1
    HANDS["a"].save()
    to = to or f"{ROOT}/{HANDS['a'].s['shots']:04}.jpg"
    subprocess.run(["convert", HANDS["a"].dir + "/now.jpg", HANDS["b"].dir + "/now.jpg", "+append", "-quality", "85", to], check=True)
    print(time.strftime("%H:%M:%S"), to)


def prints():
    """What the files of both say after a match. While it runs the game compares every 5 seconds by itself, and writes together-report.txt when something differs."""
    for h in HANDS.values():
        if os.path.exists(h.dir + USER + "/together-report.txt"):
            print(f"{h.name} DID NOT AGREE: " + open(h.dir + USER + "/together-report.txt").read())
    files = [h.newest("replays/*.tidereplay") for h in HANDS.values()]
    if None in files:
        sys.exit("No replay yet")
    print(run("dotnet", HERE + "/src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest.dll", "prints", *files, check=False).strip())


def build():
    out = os.path.dirname(GAME)
    os.makedirs(out, exist_ok=True)
    log = out + "/build.log"
    done = subprocess.run([os.environ["GODOT"], "--headless", "--path", HERE + "/game", "--export-release", "Linux", GAME], stdout=open(log, "w"), stderr=subprocess.STDOUT)
    if done.returncode or "\nTight: " not in open(log).read() or not os.path.exists(GAME):
        sys.exit("The build did not work: " + log)
    subprocess.run(["python3", HERE + "/tools/note_last.py", GAME], check=True)
    print(GAME, os.path.getsize(GAME) // 1000000, "MB")


def main():
    what, rest = sys.argv[1] if len(sys.argv) > 1 else "", sys.argv[2:]
    if what == "build":
        build()
    elif what == "start":
        network()
        for name in rest or "ab":
            HANDS[name].start()
    elif what in ("stop", "wipe"):
        both(lambda h: h.stop())
        if what == "wipe":
            for h in HANDS.values():
                shutil.rmtree(h.dir)
                os.makedirs(h.dir)
    elif what == "kill":
        HANDS[rest[0]].kill()
    elif what in ("cut", "mend"):
        cable(what == "mend")
    elif what == "slow":
        HANDS[rest[0]].slow(rest[1])
    elif what == "prints":
        prints()
    elif what == "do":
        for word in rest:
            step(word)
        look()
        for h in HANDS.values():
            h.save()
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
