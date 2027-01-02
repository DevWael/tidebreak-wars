# A game one can leave running all evening

For version 0.38, on the way to 1.0. Read [rules.md](rules.md) first, then [../breaker.md](../breaker.md) (it was tried once, in version 0.24, and has all the tools), [../smooth.md](../smooth.md), [../lighter-two.md](../lighter-two.md), [../sound.md](../sound.md) (the thread that mixes) and [../fifth-evening.md](../fifth-evening.md).

The owner's first wish has always been a game that never stops or stutters. Since the breaker, twelve versions have brought new villages, walls, wind, pennants, saves beside the drawing and much more. Nobody has tried to break those.

1. **Everything that the breaker did, again,** on the newest shared branch: bad networks, damaged files, a killed game, random hands on every page and in every kind of match. What is new since then gets its own cases: names and crests, walls and gates, the gate of the refinery, tracks in corn.
2. **Long.** A match of eight for three hours of its time, twenty matches of different kinds in one program, survival to wave 40. After each: memory of the game, of the engine and of the pictures, number of nodes and objects. Nothing may grow without end.
3. **The once-a-minute picture.** About once a minute one picture takes 8 to 10 ms and nobody knows why ([lighter-two.md](../lighter-two.md) says what was ruled out). Find it: a trace of the runtime (events of the garbage collector with reason, generation and pause), the saves beside the drawing, timers of the engine. Then take it away or make it short.
4. **Slow pictures on a real start.** From the press on PLAY to minute 3, and at the first time of everything: first tank, first shot, first explosion, first giant, first strike, first rain, first evening. Whatever is made or loaded in that moment is made before.
5. **The edges of the system:** the window goes to the other screen and comes back, full screen and window, another size in the middle of a match, the computer sleeps and wakes, headphones come and go, the disk is full, the folder of saves cannot be written. What a Mac does there cannot be tried here: read how Godot does it and say what is only reasoned.

**Goal:** no crash in the whole programme, each fault with a test, and a table in `docs/steady.md`: how long, how many, what broke, what it is now.

**First sign of life:** the breaker's old programme on the new state, and the first trace of point 3.
