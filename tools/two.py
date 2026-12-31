#!/usr/bin/env python3
"""Two hands for two friends in one house: two computers of tools/hand.py that run and stand still together.

  tools/two.py start | stop | wipe
  tools/two.py do a:STEP b:STEP STEP ...   steps of the first, of the second, or of both; then a picture of each
Steps are those of tools/hand.py. "jump" is only for a match alone. A match together is hurried with the speed keys of the game:
  fast:N    both windows are tiny for N real seconds, so that the speed that was chosen is reached
The time in which both stand still does not count for the network (Main.HandClock).
"""
import concurrent.futures, signal, sys, time
import hand
from hand import Hand

HANDS = {"a": Hand("a"), "b": Hand("b")}


def both(do):
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        for job in [pool.submit(do, h) for h in HANDS.values()]:
            job.result()


def resize(h, wide, high):
    window = h.window()
    h.x("windowsize", window, wide, high)
    h.x("windowmove", window, 0, 0)


def step(word):
    who, _, rest = word.partition(":")
    if who in HANDS:
        HANDS[who].step(rest)
    elif who == "fast":
        both(lambda h: resize(h, 256, 144))
        time.sleep(float(rest))
        both(lambda h: resize(h, *hand.SIZE.split("x")))
        time.sleep(3)
    elif who == "wait":
        time.sleep(float(rest))
    else:
        both(lambda h: h.step(word))


def main():
    what, rest = sys.argv[1] if len(sys.argv) > 1 else "", sys.argv[2:]
    if what == "start":
        for h in HANDS.values():                                    # one after the other: both write the same small file
            h.start(rest)
    elif what == "stop":
        both(lambda h: h.stop())
    elif what == "wipe":
        for h in HANDS.values():
            h.stop()
            hand.shutil.rmtree(h.dir)
    elif what == "do":
        both(lambda h: h.signal(signal.SIGCONT))
        try:
            for word in rest:
                step(word)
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
