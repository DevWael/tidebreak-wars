#!/usr/bin/env python3
"""A hand for somebody who plays by looking: starts the game in a window nobody sees, takes pictures, clicks and types.

The game stands still between two calls (SIGSTOP) and runs only as long as a person would have looked (wait).
  tools/hand.py [-n NAME] start [-- WORDS FOR THE GAME]   a fresh computer: settings and saves in a folder of their own
  tools/hand.py [-n NAME] do STEP STEP ...                 the steps below, then a picture, then it stands still
  tools/hand.py [-n NAME] stop | wipe                      end the game | end it and forget settings and saves
Steps: click:X,Y  right:X,Y  double:X,Y  move:X,Y  drag:X,Y,X,Y  rdrag:X,Y,X,Y  wheel:X,Y,N (N above zero: up)
       key:NAME (F1, Escape, ctrl+1)  hold:NAME,SECONDS  down:NAME  up:NAME  type:TEXT  wait:SECONDS  shot:FILE
       until:SECONDS (goes on as soon as the picture is another one, at the latest after so many seconds)
       skip:SECONDS (pure waiting: the window is tiny meanwhile, so the match keeps its speed on a slow machine)
       jump:SECONDS (the match plays so many seconds ahead without a picture: quick, but its alarms are lost)
Two hands with two names are two computers; both live on this machine and can find each other.
Needs xvfb, openbox, xdotool and imagemagick, and . /opt/tidebreak/env.sh first.
"""
import fcntl, json, os, shutil, signal, subprocess, sys, time

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROOT = os.environ.get("HAND", "/tmp/hand")
OVERRIDE = HERE + "/game/override.cfg"
SIZE = os.environ.get("HAND_SIZE", "1600x900")


# The least of everything that is drawn: without it the software renderer needs seconds for one picture
PLAIN = """[video]

SharpText=0
VSync=0
Resolution=0
Upscaling=0
Smoothing=0
Shadows=0
Water=1
Shade=0
Glow=0
Hdr=0
Filtering=0
UnitDetail=0
Scenery=0
Effects=0
Weather=0
KeepSmooth=0
Version=5
Picked=true
"""


class Hand:
    def __init__(self, name):
        self.name, self.dir = name, os.path.join(ROOT, name)
        self.state = os.path.join(self.dir, "state.json")
        os.makedirs(self.dir, exist_ok=True)
        self.s = json.load(open(self.state)) if os.path.exists(self.state) else {}

    def env(self):
        return dict(os.environ, DISPLAY=self.s["display"], HOME=self.dir + "/home",
                    XDG_DATA_HOME=self.dir + "/home/data", XDG_CONFIG_HOME=self.dir + "/home/config",
                    XDG_CACHE_HOME=self.dir + "/home/cache", TIDE_JUMPS=self.dir + "/jump")

    def save(self):
        json.dump(self.s, open(self.state, "w"))

    def x(self, *words):
        subprocess.run(["xdotool", *map(str, words)], env=self.env(), check=True, timeout=60)

    def signal(self, what):
        try:
            os.killpg(self.s["game"], what)
        except (ProcessLookupError, KeyError):
            sys.exit("The game is not running. Its last words: " + self.dir + "/log.txt")

    def start(self, words):
        self.stop()
        number = next(n for n in range(70, 200) if not os.path.exists(f"/tmp/.X11-unix/X{n}"))
        self.s = {"display": f":{number}", "played": 0, "shots": self.s.get("shots", 0)}
        os.makedirs(self.dir + "/home/data", exist_ok=True)
        user = self.dir + "/home/data/godot/app_userdata/Tidebreak Wars Tide Test"
        os.makedirs(user, exist_ok=True)
        if not os.path.exists(user + "/graphics.cfg"):
            open(user + "/graphics.cfg", "w").write(PLAIN)
        quiet = dict(stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        self.s["screen"] = subprocess.Popen(["Xvfb", f":{number}", "-screen", "0", SIZE + "x24"], **quiet).pid
        time.sleep(1.5)
        self.s["frame"] = subprocess.Popen(["openbox"], env=self.env(), **quiet).pid
        time.sleep(.7)
        # A slow picture may still move the match on by its whole length (else it runs in slow motion). Gone after the start.
        if not os.path.exists(OVERRIDE):
            open(OVERRIDE, "w").write("[physics]\n\ncommon/max_physics_steps_per_frame=240\n")
            self.s["override"] = True
        log = open(self.dir + "/log.txt", "w")
        command = [os.environ["GODOT"], "--path", HERE + "/game", "--audio-driver", "Dummy", "--resolution", SIZE, *words]
        self.s["game"] = subprocess.Popen(command, env=self.env(), stdin=subprocess.DEVNULL, stdout=log, stderr=log,
                                          start_new_session=True).pid
        self.save()
        time.sleep(4)
        if self.s.pop("override", False):
            os.remove(OVERRIDE)
        self.save()

    def stop(self):
        for who in ("game", "frame", "screen"):
            try:
                os.killpg(self.s[who], signal.SIGKILL)
            except (KeyError, ProcessLookupError):
                pass
        self.s = {"shots": self.s.get("shots", 0)}
        self.save()

    def shot(self, to=None):
        self.s["shots"] += 1
        to = to or f"{self.dir}/{self.s['shots']:04}.jpg"
        subprocess.run(["import", "-window", "root", "-quality", "80", to], env=self.env(), check=True, timeout=60)
        print(f"{to}  played {self.s['played'] / 60:.1f} min")

    def small(self):
        return subprocess.run(["import", "-window", "root", "-resize", "64x36!", "-depth", "8", "gray:-"],
                              env=self.env(), check=True, capture_output=True, timeout=60).stdout

    def window(self):
        return subprocess.run(["xdotool", "search", "--name", "Tidebreak"], env=self.env(),
                              capture_output=True, text=True, timeout=60).stdout.split()[-1]

    def step(self, word):
        what, _, rest = word.partition(":")
        at = rest.split(",")
        if what in ("click", "right", "double"):
            self.x("mousemove", at[0], at[1])
            self.wait(.35)
            for _ in range(2 if what == "double" else 1):
                button = 3 if what == "right" else 1
                self.x("mousedown", button)
                self.wait(.08)
                self.x("mouseup", button)
                self.wait(.08)
            self.wait(.25)
        elif what == "move":
            self.x("mousemove", at[0], at[1])
            self.wait(.3)
        elif what in ("drag", "rdrag"):
            button, (a, b, c, d) = 3 if what == "rdrag" else 1, map(int, at)
            self.x("mousemove", a, b)
            self.wait(.3)
            self.x("mousedown", button)
            for i in range(1, 9):
                self.x("mousemove", a + (c - a) * i // 8, b + (d - b) * i // 8)
                self.wait(.07)
            self.wait(.1)
            self.x("mouseup", button)
            self.wait(.3)
        elif what == "wheel":
            self.x("mousemove", at[0], at[1])
            for _ in range(abs(int(at[2]))):
                self.x("click", 4 if int(at[2]) > 0 else 5)
                self.wait(.1)
            self.wait(.4)
        elif what == "key":
            self.x("key", "--delay", "90", rest)
            self.wait(.3)
        elif what == "hold":
            self.x("keydown", at[0])
            self.wait(float(at[1]))
            self.x("keyup", at[0])
        elif what in ("down", "up"):
            self.x("key" + what, rest)
            self.wait(.1)
        elif what == "type":
            self.x("type", "--delay", "70", rest)
            self.wait(.3)
        elif what == "wait":
            self.wait(float(rest))
        elif what == "until":
            before, end = self.small(), time.time() + float(rest)
            while time.time() < end:
                self.wait(1)
                now = self.small()
                if sum(abs(a - b) for a, b in zip(before, now)) / len(now) > 12:
                    self.wait(1)
                    break
        elif what == "skip":
            window = self.window()
            self.x("windowsize", window, 256, 144)
            self.wait(float(rest))
            self.x("windowsize", window, *SIZE.split("x"))
            self.x("windowmove", window, 0, 0)
            self.wait(4)
        elif what == "jump":
            jump = self.dir + "/jump"
            open(jump + ".new", "w").write(rest)
            os.rename(jump + ".new", jump)
            end = time.time() + float(os.environ.get("HAND_JUMP", 300))
            while os.path.exists(jump) and time.time() < end:
                self.wait(.2)
            if os.path.exists(jump):
                os.remove(jump)
                sys.exit("No jump: no match is running, or it is paused")
        elif what == "shot":
            self.shot(rest or None)
        else:
            sys.exit("Unknown step: " + word)

    def wait(self, seconds):
        time.sleep(seconds)
        self.s["played"] += seconds

    def do(self, words):
        self.signal(signal.SIGCONT)
        try:
            for word in words:
                self.step(word)
            self.shot()
        finally:
            self.signal(signal.SIGSTOP)
            self.save()


def main():
    words = sys.argv[1:]
    name = "one"
    if words[:1] == ["-n"]:
        name, words = words[1], words[2:]
    if not words:
        sys.exit(__doc__)
    # Two calls at once: the second waits, or the first to end would stop the game under the other.
    os.makedirs(os.path.join(ROOT, name), exist_ok=True)
    lock = open(os.path.join(ROOT, name, "lock"), "w")
    fcntl.flock(lock, fcntl.LOCK_EX)
    hand, what, rest = Hand(name), words[0], words[1:]
    if what == "start":
        hand.start(rest[1:] if rest[:1] == ["--"] else rest)
    elif what == "do":
        hand.do(rest)
    elif what == "stop":
        hand.stop()
    elif what == "wipe":
        hand.stop()
        shutil.rmtree(hand.dir)
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
