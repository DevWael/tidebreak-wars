# The same picture for less

January 1, 2027, for version 0.34. What a battle asks of the processor and of the graphics card, what was taken away from it, and what was tried and thrown away. Nothing in the picture, in the rules and in the settings changed for it. The pages before this one: [speed.md](speed.md), [smooth.md](smooth.md).

## The dearest things

Shares of all the work of the thread that draws, in version 0.33, looked at 4,000 times a second for ten seconds, with the program translated well from the start (see below), so that the table shows the game and not the translator. The engine without our code is another 19 to 22 percent.

| | Battle of 300 | Storm at night | Battle of 800 | Late game of eight |
| --- | --- | --- | --- | --- |
| Soldiers of a squad: steps, feet, heads | 6.7 | 5.6 | 10.7 | 3.0 |
| A new tick is read and shown | 6.8 | 6.2 | 7.8 | 9.2 |
| Lamps of machines and houses | | 6.0 | | |
| Life in the world | 1.3 | 0.9 | 1.1 | 9.0 |
| Buildings, half of it who sleeps where | 1.2 | 0.8 | 0.9 | 8.0 |
| Machines: put into the lists | 3.3 | 2.0 | 4.2 | 0.5 |
| Machines: how they stand on the ground | 2.7 | 2.4 | 4.2 | 2.1 |
| Where the living stand, so that smoke is thin there | 2.0 | 1.6 | 2.5 | |
| Who was hit shakes, glows, breaks, smokes | 4.2 | 3.8 | 6.2 | 3.8 |
| Panels | 11.6 | 8.5 | 12.2 | 9.9 |

Of the panels the bars over the units are the dearest (0.18 ms of a picture), then the list of what can be built (0.10 to 0.13), the small map (0.05 to 0.14) and the clock of the tide (0.04).

**The dearest thing of all is in none of these rows.** .NET first translates a program quickly and badly and does it well only after a while. In 0.33 about 40 percent of all work in the first half minute of a battle was done by code that was not translated well yet, and the longest pictures were there.

Of the graphics card (`tools/costs.py FOLDER --scenes=fight --shaders`, High, looks into pictures for each point of the picture), the battle of 300:

| | Looks | Share of the picture |
| --- | --- | --- |
| The ground | 12.2 | 0.78 |
| The sea | 8.8 | 0.42 |
| Units and buildings | 5.5 | 0.40 |
| Tones, after the 3D picture | 4.0 | all |
| Glow | 1.4 | 0.34 |
| Weed on the ground that falls dry | 1.2 | 0.25 |
| The engine puts pictures together | 1.0 | all |
| The wave before a hull | 0.9 | 0.33 |
| Units, their depth alone | 0.7 | 0.09 |
| Shots, smoke and fire | 0.7 | 0.45 |

Soldiers are 0.4 and everything else less. Nothing of this was touched.

## The noise

Two runs of the same program differ by up to 15 percent when they run one after the other in the cloud, because the machine has neighbours. So old and new always run **side by side**, started in the same moment, in the same order of scenes.

## What came of it

This is the work on speed alone. What is left of it in the finished 0.34, with everything that was joined later, stands at the end of [speed.md](speed.md).

Six rounds, 0.33 and 0.34 side by side, `--weigh=... --headless --fixed-fps 60 --many=1200 --parts`, 20 seconds of each battle from its first second. Each is the middle of the six runs, in brackets the lowest and the highest.

| Work of the processor for one picture, ms | Middle, 0.33 | Middle, now | Average | The longest 1 of 100 | The longest of all | Warm, seconds 10 to 20 |
| --- | --- | --- | --- | --- | --- | --- |
| Battle of 300 | 2.76 (2.59 to 3.91) | 1.88 (1.76 to 1.93) | 3.62 → 2.00 | 13.1 → 4.8 | 18.9 → 11.2 | 2.08 → 1.70 |
| Storm at night | 3.07 (2.98 to 3.53) | 2.16 (1.97 to 2.22) | 4.04 → 2.24 | 14.6 → 5.1 | 22.9 → 10.9 | 2.42 → 1.96 |
| Storm at night, after another battle | 2.47 (2.24 to 2.67) | 2.12 (2.04 to 2.37) | 2.71 → 2.21 | 7.5 → 5.0 | 13.8 → 10.1 | 2.30 → 1.98 |
| Battle of 800 | 4.50 (4.19 to 4.67) | 3.81 (3.46 to 3.98) | 5.87 → 3.92 | 22.4 → 6.8 | 35.0 → 10.2 | 3.73 → 3.63 |
| Late game of eight, Great Delta | 4.49 (3.92 to 5.44) | 2.87 (2.57 to 3.39) | 4.62 → 2.93 | 9.6 → 5.2 | 13.6 → 9.2 | 3.87 → 2.79 |
| Town of 40 buildings | 0.98 (0.97 to 1.01) | 0.82 (0.80 to 0.88) | 1.08 → 0.91 | 5.0 → 1.6 | 9.9 → 6.8 | 0.97 → 0.81 |

- **In the battle of 800 only the beginning got better.** Once everything is translated, the 3 percent are no more than chance. Its work is many small things of 1 to 2 percent each, most of them soldiers.
- **A tick of the rules** takes what it took: 1.35 and 1.33 ms in the late game with eight computers, 4.00 and 3.79 ms in the battle of 800.
- **The graphics card** is asked for the same in the battle of 300, counted: 32 looks for each point, drawn 3.24 times, 848,000 triangles, 325 drawings, 729 MB. In the storm at night too: 36 looks, drawn 3.39 times before and 3.42 now, 856,000 triangles, 308 drawings, 735 MB.

### What it costs

- **The first screen comes 0.3 s later:** 2.15 s before and 2.42 s now, the middle of six starts each in turns (2.03 to 2.22, and 2.35 to 2.49). Without `Once.cs` it would be 0.75 s.
- **The work beside the menu takes longer:** 32 s in place of 22 s with two games side by side on four processors. It has the lowest right to work. Whoever pressed START half a second after the first screen had pictures as long as before (single runs: 217 and 231, 104 and 110, 84 and 92 ms).

### Looked at

Same seed, same moment, 1600 x 900: a battle at sea, the same in a storm at night, a battle around a castle, a base, and swimmers off a coast. Old and new differ as much as old and old do, because flames, puffs, pieces and the shake of the camera are thrown by chance: 19 and 16 of 255 in the battle at sea, 9.7 and 9.8 at the castle, 1.4 and 1.5 for the swimmers, 0.4 in the base. Somebody who did not know which was which looked at seven pairs, two of them old beside old: no difference beyond chance in any.

![A battle around a castle, version 0.33 above and the lighter one below](lighter/castle.jpg)

![A battle at sea in a storm at night, version 0.33 above and the lighter one below](lighter/storm.jpg)

## What was done

Each line does the same as before, and only the way there is shorter.

- **The program is translated well at once** (`TieredCompilationQuickJit` off in the project). `Rehearsal.cs` goes through our code beside the menu as before, and now it is finished after that and not a first draft. The library of .NET still starts with its finished code and is made better on the way.
- **What runs a single time is translated quickly all the same:** the starting values of classes, `_Ready`, and the lists with which each class tells the engine what it has. The step of the build that goes through our program and Godot's C# library anyway marks them, 2,512 in the game (`src/Holder/Once.cs`).
- **The list of a tick is read beside the drawing.** After each tick the thread of the rules writes the list that the drawing looks at (`Snapshot.ReadAhead`). Nobody looks at that list before it is done. What happened in the tick is still taken by the thread that draws. A replay and a match together can go back or change eyes, so there everything is as before.
- **Looked up once and remembered:** the model of a unit, whose colours lie on it, where the people of a building sleep, the height of the sea of this tick, which panel is which, what can be built until the next tick, and how soldiers stand who do not move.
- **Who is out of the picture lives in steps of four pictures:** people and boats of the land. They come to the same places in the same time.
- **The smoke over the living** is cleared in the picture after a tick and not in the same one, which has the most to do.
- **Tracks go to the graphics card** at most ten times a second, and a list with nothing in it is not sent again and again. Most of that work was copying.
- **The list of what can be built, the clock of the tide and the points** are painted ten times a second and not 15 or 20. What is under the mouse or pressed is painted at once, as before.

## Tried and thrown away

- **No second translation at all** (`TieredCompilation` off): the first ten seconds are as good, but warm code is about 10 percent slower, because .NET then never learns what really happens in a battle.
- **No waiting before the second translation** (`TieredCompilation.CallCountingDelay=0`) and **no learning** (`TieredPGO=0`): between the two, so not taken.
- **Asking the engine whether a list was empty** before it is sent: the question is right only if nobody else asked for something in between. A note of our own does it.

## A limit for the processor

Time cannot be a limit: by chance it is up to 15 percent longer. What can be counted is how much memory the program asks for in one picture, and that is what brings clean-ups, which are long pictures. `--budget --battle` (with `--headless --fixed-fps 60`, as `tools/parts.py` starts it) plays a battle of 300 for 20 seconds and fails above 160 KB for a picture. Two runs beside two other programs gave 143 and 143. In the measure above, where the rehearsal goes before, it is 109 KB now and 124 in version 0.33.

## Not proven

- **A Mac and a real graphics card.** All of this was measured in the cloud, without a screen. `tools/mac_speed.sh` tells on a Mac.
