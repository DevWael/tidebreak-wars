# A player who knows nothing

No person has played most of what came in the last days. The self-test presses keys by their names, so it never finds out that somebody does not see a key, does not understand a word, or waits and does not know for what. You are to be that somebody.

**Play, do not read.** Until the first round is over, read no page about the game, none of its code and no test, only `docs/next/rules.md`, `docs/threads.md` and what you need to build it. You see pictures of the window, and you have a mouse and a keyboard. Build a small hand for that first (`tools/hand.py`): it starts the game in a window without a screen, takes a picture, moves and clicks at a point of the picture, drags, presses keys, waits. The game runs on while you think, so the hand stops the program between two of your steps (SIGSTOP and SIGCONT), and lets it run for as long as a person would have looked.

**What to play**, each from the first screen and only by what you see:
1. The first start of a fresh computer, to the end of the first match on Easy.
2. A match on Medium with a country you choose, to its end. Build a base, defend it, use the sea, win or lose.
3. The first mission of Station Twelve.
4. Two against two with a computer as friend, on Hard, with a plan drawn on the ground.
5. PLAY TOGETHER with a second window on the same machine.
6. Unlimited money, a large army, 15 minutes in.

**While you play, write down at once:** what you wanted, what you pressed, what happened, how long it took you. Above all each moment in which you did not know what to do, pressed the wrong thing, missed something that mattered (an attack, a lost building, money at zero), or waited with nothing to do. A picture of each.

**Then the list:** the twenty worst moments, worst first, with minute, picture and how many presses or seconds they cost. Only then read the pages of the design (docs/design-system.md, docs/first-hour.md, docs/interface.md) and repair from the top, small and in the style of the game. No helper lines and no messages: what is not understood gets a better picture, a better place or a shorter way. Leave alone what the thread one-game works on now: the busy battle's panels, the end of a match and the first page of PLAY TOGETHER. What you find there you write down for it.

**Then play the same six again** with a fresh helper who knows nothing, and compare the list.

Your page is `docs/player.md`: the list before and after, with numbers. The software renderer is slow: smoothness is not your subject, and what looks slow is no fault.
