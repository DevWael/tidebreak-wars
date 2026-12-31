#!/usr/bin/env python3
"""Two hands for two friends in one house: two computers of tools/hand.py that run and stand still together.

  tools/two.py start | stop | wipe
  tools/two.py do a:STEP b:STEP STEP ...   steps of the first, of the second, or of both; then a picture of each
Steps are those of tools/hand.py, only "jump:SECONDS" is for both: the match goes 16 times as fast for so long. Nothing is drawn but the pictures.
The time in which both stand still does not count for the network (Main.HandClock).
"""
import concurrent.futures, fcntl, os, signal, sys, time
import hand
from hand import Hand

HANDS = {"a": Hand("a"), "b": Hand("b")}


def both(do):
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        for job in [pool.submit(do, h) for h in HANDS.values()]:
            job.result()


def look():
    """Without a graphics card two drawn windows take all the time, so both games draw only when a picture is wanted."""
    for h in HANDS.values():
        open(h.dir + "/jump.look", "w").close()
    end = time.time() + 90
    while time.time() < end and any(os.path.exists(h.dir + "/jump.look") for h in HANDS.values()):
        time.sleep(.05)
    time.sleep(.3)


def jump(seconds):
    for h in HANDS.values():
        open(h.dir + "/jump.new", "w").write(seconds)
        os.rename(h.dir + "/jump.new", h.dir + "/jump")
    began, end = time.time(), time.time() + 110
    while time.time() < end and any(os.path.exists(h.dir + "/jump") for h in HANDS.values()):
        time.sleep(.1)
    for h in HANDS.values():
        if os.path.exists(h.dir + "/jump"):
            os.remove(h.dir + "/jump")
            print("The jump did not come to its end")
    print(f"jumped in {time.time() - began:.0f} s")


def step(word):
    who, _, rest = word.partition(":")
    if who in HANDS:
        HANDS[who].step(rest)
    elif who == "jump":
        jump(rest)
    elif who == "wait":
        time.sleep(float(rest))
    else:
        both(lambda h: h.step(word))


def main():
    lock = open(hand.ROOT + "/lock", "w")
    fcntl.flock(lock, fcntl.LOCK_EX)                                # two calls at once would stop the games under each other
    what, rest = sys.argv[1] if len(sys.argv) > 1 else "", sys.argv[2:]
    if what == "start":
        for h in HANDS.values():                                    # one after the other: both write the same small file
            open(h.dir + "/jump.dark", "w").close()
            h.start(rest)
    elif what == "stop":
        both(lambda h: h.stop())
    elif what == "wipe":
        for h in HANDS.values():
            h.stop()
            hand.shutil.rmtree(h.dir)
    elif what == "do":
        for h in HANDS.values():
            open(h.dir + "/jump.dark", "w").close()
        both(lambda h: h.signal(signal.SIGCONT))
        try:
            for word in rest:
                step(word)
            began = time.time()
            look()
            print(f"drawn in {time.time() - began:.0f} s")
            both(lambda h: h.shot(h.dir + "/now.jpg"))
        finally:
            both(lambda h: h.signal(signal.SIGSTOP))
            both(lambda h: h.save())
        # One picture of both, the first above
        both_now = hand.ROOT + f"/{HANDS['a'].s['shots']:04}.jpg"
        hand.subprocess.run(["convert", *(h.dir + "/now.jpg" for h in HANDS.values()), "-append", "-quality", "85", both_now], check=True)
        print(both_now)
    else:
        sys.exit(__doc__)


main()
