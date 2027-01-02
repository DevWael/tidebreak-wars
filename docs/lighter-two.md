# No stop while a match saves itself, and a lighter battle

January 1, 2027, for version 0.36. What a save does step by step, what of it is needed at one moment, and what a battle asks of the processor. The pages before this one: [lighter.md](lighter.md), [smooth.md](smooth.md), [speed.md](speed.md).

## What one save did in 0.34

A war of eight full bases on Great Delta, 1,997 units and buildings, in the cloud with four processors, with the settings of `tools/play.sh`. The save has 41.6 MB, and 4.8 MB on the disk.

| Step | ms | Who waits |
| --- | --- | --- |
| The head of the save and what the screen remembers | 0.5, the first one 25 | the picture |
| The large lists of the map, 153 MB: each piece is compared with the beginning of the match, and what is new is copied. Four processors | 16 | the world |
| The smaller lists, 31 MB, the same by one processor | 6 | the world |
| The blocks for the long ways, 15,000 in each of four tables | 8 | the world |
| All orders of the match so far; it grows with the match | 3.5 | the world |
| The ways of all units | 2.8 | the world |
| Everything else: units, sight, computers, 16,000 small lists | 8 | the world |
| The number of the match, beside all this | 12 | nobody |
| **All of it, while the world stands** | **43 to 52** | the world |
| The bytes are copied away | 13 | nobody |
| They are packed | 55 | nobody |
| Two sums over the file | 11 | nobody |
| It is written | 5 | nobody |

A tick has 50 ms and needs 10 to 20 of them in such a war, so the units stood still for the rest: 10 to 25 ms after each save. In the first save it is the picture itself that stops.

## What came of it

Measured in the cloud with four processors and the settings of `tools/play.sh`. Version 0.34 and the joined game, as 0.35 was nearly finished, with this work ran side by side, started in the same moment, six times. Each number is the middle of the six runs, in brackets the lowest and the highest.

### A save

Six saves in each run, 36 for each version, in the war of the table above (`--weigh=saving --times=6`, in real time). With two games at once everything takes longer than in the table.

| | 0.34 | Now |
| --- | --- | --- |
| The world waits for the save | 69 ms (43 to 127) | 30 ms (18 to 49) |
| From one tick to the next with a save in between; without one it is 60 | 95 ms (68 to 153) | 63 ms (56 to 92) |
| The thread that draws works for the first save | 25 ms (24 to 29) | 8.3 ms (7.4 to 14.4) |
| The same for all others | 0.5 ms | 0.4 ms |
| The longest picture beside a save | 11.4 ms (7 to 67) | 9.4 ms (5 to 27) |
| Pictures over 10 ms in the seconds with a save, and in as many without | 41 and 51 | 20 and 19 |

So a save can no longer be told from any other moment: the units stand 3 ms longer than without it, and long pictures are as frequent with it as without. **The goal "no picture over 10 ms because of a save" is reached for the work of the game and not for the clock:** beside 16 of the 36 saves there was one over 10 ms, as there are some without a save on a machine that two games share. On a quiet machine the world waits 15 to 27 ms. The save that the player asks for and the one at the end of a match go the same way.

### A battle

`--weigh=fight,war --headless --fixed-fps 60 --many=1200 --parts`, 20 seconds of each from its first second, on Wadden Sea. Of the 800 some 550 are left at the end.

| Work of the processor for one picture, ms | Battle of 220, 0.34 | Now | Battle of 800, 0.34 | Now |
| --- | --- | --- | --- | --- |
| Middle | 2.12 (2.03 to 2.23) | **1.88** (1.78 to 1.99) | 3.63 (3.51 to 3.77) | **3.21** (2.99 to 3.28) |
| Average | 2.34 | 2.06 | 4.05 | 3.33 |
| The longest 1 of 100 | 6.7 | 6.3 | 9.7 | 5.6 |
| The longest of all | 14.4 | 11.2 | 15.3 | 9.5 |
| Pictures over 10 ms, of 1,200 | 1 | 1 | 9 | 0 |
| Units | 0.81 | 0.70 | 1.58 | 1.43 |
| Effects and marks | 0.23 | 0.20 | 0.41 | 0.34 |
| Panels | 0.44 | 0.42 | 0.76 | 0.74 |
| of them the bars over the units | 0.19 | 0.18 | 0.47 | 0.38 |

**The goal of a quarter is not reached: it is 12 percent in both, by the average 12 and 18.** No row is dear any more. Of a battle 28 percent is the engine itself without our code, and the largest thing of ours is 3 percent. What is left has to come from asking the engine for less, or from letting .NET learn (see below).

A tick of the rules takes what it took: 0.79 and 0.73 ms in the small battle, 3.31 and 3.25 in the large one. Nothing in the rules was changed but how the print of a match is counted, and it is the same number.

### Memory

| KB for a picture | 0.34 | Now |
| --- | --- | --- |
| Battle of 220, with putting it up | 143 | 110 |
| Battle of 800, with putting it up | 99 | 34 |

Without putting up the battle, and alone on the machine, it was 47 and 74 KB in the middle of this work, and is 20 and 27 now. The panels ask for 10 of them (4 the list of what can be built), the thread of the rules and the others for 5 to 10, all units together for 0.8. Before, five parcels for each unit were 7 to 12 KB, and the lists of the wrecks and of the light on the ground most of 20 to 30 more.

### The first 60 seconds of a match against seven computers

`--firsts=match --minutes=1 "--map=Storm Coast" --teams=1v1v1v1v1v1v1v1 --over=10`, six times side by side, 3,600 pictures each. All over 10 ms, in six runs together:

| Cause | 0.34 | Now |
| --- | --- | --- |
| The loading ends: the memory is cleaned up while the loading screen still stands, 240 to 290 ms. On purpose, or it would come in the battle | 6 | 6 |
| The first picture after it: first pieces of the program, the end of the loading, all panels at once | 6, of 25 ms | 6, of 20 ms |
| A large clean-up, 8 to 10 ms, once in half a minute | 7 | 6 |
| The game itself, 7 to 10 ms of work | 1 | 3 |
| The machine: the game worked less than 5 ms, and the system says that it neither waited for anything nor gave its processor away. The machine in the cloud stood still | 12 | 8 |

So about one picture a minute is left that a player could feel, the large clean-up, and it is shorter than one picture of a screen with 60.

### Looked at

Same seed, same moment, 1600 x 900, drawn without a graphics card: a base, the battle, and the same in a storm at night. The joined version without this work twice, and with it. Difference on average, of 255:

| | Without and without | Without and with |
| --- | --- | --- |
| Base | 0.89 | 0.85 and 0.81 |
| Battle | 2.23 | 2.14 and 2.23 |
| Storm at night | 1.05 | 0.90 and 0.99 |

![A battle at sea, without this work above and with it below](lighter-two/battle.jpg)

![The same in a storm at night, without this work above and with it below](lighter-two/storm.jpg)

## What was done

**The save**

- **Several processors copy the match, and they copy less.** The thread of the rules goes through the match once and only writes down what stands where. Up to four others copy the large lists in pieces of 64 at the same time, and compare them with the beginning of the match while they are at it (`src/Saves/Taking.cs`).
- **What can never change any more is written afterwards:** the orders that were given, the types, the map. While the match goes on, it is still as it was at the moment of the save.
- **The numbers of the things in the file** are given when everything is put in order, and not while the world waits.
- **The save stays one moment of the match.** `SpeedTest -- peaks save` and a test of the rules save a war while it goes on, let seven ticks pass before the bytes are put together, and compare them with a save that one thread has made in turn: the same bytes. Two runs of the program never gave the same bytes, in 0.34 neither, because the unused places between numbers hold what lay there before.
- **The first save** did all the looking up of what a match consists of in the thread that draws. That is done beside the menu now.

**The battle**

- **Small steps with Godot's numbers** (places, turns, colours) are built into the place that needs them. The step of the build that goes through the C# library of Godot anyway marks them (`src/Holder/Close.cs`).
- **Gulls, puffs, splashes and pieces go to the graphics card as one list**, and only when something has changed. Before, each of them asked the engine by itself.
- **Who stands still keeps the slope he stands on.** It is asked again every 16 pictures, and at once when he moves.
- **A flock out of the picture** is not worked out, and who was hit is only looked at when he can be seen.
- **Nothing is made for a unit that does not need it.** A short function inside a longer one takes what it needs with it, and C# packs that parcel at the beginning of the longer one, also when nobody opens it. Five such parcels were made for each unit in each picture.
- **Wrecks use the long lists of the last one again**, and the light on the ground is written into the list of the step before.

**The beginning of a match**

- **The queries of .NET are translated beside the menu.** The rehearsal followed what our code calls. But a query is only made by our code, and then the library itself asks it for the next thing, so its steps were missing. They come last, so nobody who presses START early waits longer for the rest.
- **Who lives on the land begins at the end of the loading** (24 ms of it) and not in the first eight pictures of the match.
- `--firsts=match --pieces` names each piece that is still translated in a match, each clean-up and what asks for memory. `--weigh=fight --parts --wants` does it for a battle, for each panel too.

## Tried and thrown away

- **All small methods of the game built into their callers:** the battle of 220 became 12 percent slower and the one of 550 by 4, because the code no longer fits into the nearest memory of the processor.
- **No clearing of the memory of a method before it runs:** 2 to 3 percent, which is no more than chance.
- **A program that is translated before it is shipped, and .NET learns from the battle:** the second battle took 2.58 ms in place of 3.17, but the first ten seconds 6.1 in place of 2.3 with pictures of 43 ms, and the packed program grows from 13.6 to 32.8 MB. Six other settings of .NET were bad at the beginning too. A battle that runs for the first time decides, so this was not taken. Here lies more than in everything else: who finds a way to let .NET learn without the bad beginning gets about 15 percent.
- **All steps of all queries in the rehearsal:** 258,000 pieces in place of 120,000, twice as long beside the menu. The nine usual steps are enough.

## What it costs

- **The work beside the menu is a quarter longer:** 147,000 pieces in place of 120,000, 36 s in place of 28 with two games side by side. It has the lowest right to work, and the new part comes last.
- **The loading is 24 ms longer.**

## Not proven

- **A Mac and a real graphics card.** All of this was measured in the cloud without a screen. `tools/mac_speed.sh` tells on a Mac.
- **A match together** was only played by the tests, not by people over a slow line.
- **The large clean-up of 8 to 10 ms** was not looked into further: which lists live long enough to get into it is not known.
- **The six rounds were measured before two small repairs and before the new walls and guns were joined.** After both, one round alone showed nothing worse than before, and one round says little.
