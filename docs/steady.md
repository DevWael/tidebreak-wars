# Steady

Does the game stay up, for hours, in everything that goes wrong around it? [breaker.md](breaker.md) tells of the first round and of the tools. This is the second one, on version 0.38.
All of it ran on one machine with 4 processors and no graphics card, against our own game.

**In short.** One fault could end the program for any player at any moment, rarely: it lies in the C# library of the engine and is repaired. The smaller ones in the table are repaired too, each with a test where one is possible. One more, in the engine itself, can also end the program, and stays: see the end of this page.

## The table

| What | How long, how many | What broke | What it is now |
| --- | --- | --- | --- |
| **Bad networks**, the rules alone | 31 cases, twice; an hour-long match; 24,000 ticks with spies | After a program had stood still for 30 s two matches went on | One match. 31 of 31, and both long ones |
| The same with the whole game | 34 cases | Nothing in the game. Four times the tool was wrong: it asked for a second match, which the whole game does not play here, gave too little time, and its hands gave up the match | All pass, two of them only when they were tried again with the tool put right |
| **Damaged files** | 97 cases: cut, empty, zeros, other letters, a folder in their place, killed while writing, two games at once | A letter in the line of the check sum itself was changed: then the damaged file was believed, and three won missions were gone | The second copy counts |
| A whole match on a full disk, and with no right to write | 1 each, 900 deeds | It said every three minutes that it cannot save | It says so once, and again when it had worked in between |
| **Hands that do nonsense**, on 15 kinds of pages and matches, also names, gates and walls, the isle, the harbour and wild weather | 34 runs of 2,000 deeds, and 3 of 800 with a real window and other sizes of it. Four were ended by a full memory of this machine and begun again; one with a window ran out of time after 700 | A picture in a narrow tile ended the drawing of its page. A long name of faces was cut through the middle of a face | Repaired. |
| **Orders without sense** in the rules | 60 seeds, in two kinds of matches | Nothing. But the old test was nearly empty: most of its matches were over after a few seconds, because somebody gave up | 137 tests of at least 75 s of a match |
| **Eight sides for three hours** | 3 h of the match, 51 minutes of ours | A building that is hit before its first picture broke off the drawing | Three hours, no fault. The whole program stays at 2.5 GB from minute 50 on |
| **Survival to wave 40** | 148 minutes of the match, 47 of ours | Nothing. Twice before it was lost fairly, at wave 18 and 27, so the main buildings got 50 times their health and the side ten more of them | Wave 40, the whole program 2.1 GB from wave 12 on |
| **Forty matches of ten kinds** in one program | 6 minutes each, 21 minutes of ours | The program got about 10 MB larger with each match, for good | About 6 MB. What the engine counts stops growing after 20 matches. See below |
| **The clean-up of C# without a pause**, pages and matches | 14 runs of 5 minutes | It died in 3 of 6 | 7 of 8 live. The eighth died of the fault that stays, see below |

## The fault that could end the game

The program died in a stress test, and once in a long match, there most likely of the same. What was left of it after the stress test told where: the engine learns about a class, and the library of C# tells it *where* the name of each field's class lies, inside an object of C#. The engine reads it a moment later. When the clean-up of C# moves the object in between, the engine reads whatever lies there now and counts it up. Then the game ends at once, or later and somewhere else.

It is the only such place in the library. Our copy of the library puts the name where nothing moves (`src/Holder/Library.cs`, [hunt.md](hunt.md)). The part `cleanup` moves everything about while the engine reads:

| | Names read from a wrong place |
| --- | --- |
| Before | 93 and 123 of 265 |
| Now | 0 of 265 |

How often a player has met it cannot be said: it needs a clean-up in exactly the moment in which a page or a kind of thing opens for the first time.

## What stays in the memory

![Eight sides for three hours: the whole program, the engine and C#, every ten minutes](steady/hours.jpg)

From minute 50 to the end C# grew from 1.01 to 1.05 GB, the nodes from 9,980 to 10,025 and the objects from 27,699 to 27,795. LONG PASS allows each of them 10 percent in the second half.

![Forty matches in one program: memory after each, before and now](steady/matches.jpg)

After a match a part of its memory lies in holes between pieces that are still used, and the C library of the system keeps the holes. `GiveBack.cs` asks it to return them behind the loading screen. Most of the gain comes at once:

| In MB, the middle of ten matches | 1 to 10 | 11 to 20 | 21 to 30 | 31 to 40 | More with each match, from the second ten to the fourth |
| --- | --- | --- | --- | --- | --- |
| Before | 2,594 | 2,951 | 3,090 | 3,164 | 10.6 |
| Now | 2,517 | 2,760 | 2,860 | 2,886 | 6.3 |

Where the rest comes from is not known: neither the engine nor C# counts it as theirs.

## The stop once a minute

Once a minute a picture came 8 to 10 ms late. `--firsts=memory --traces` writes down what .NET says about each clean-up. It was one of the middle depth: about 5 MB were still in use, and to mark and move them took 8.2 ms.

`Broom.cs` now sweeps itself as soon as 2 MB have come together, in the gap behind a picture that had time to spare. It leaves out a sweep that would not fit.

| Great Delta, eight sides, minutes 8 to 18, 36,000 pictures, without drawing | Without | With |
| --- | --- | --- |
| Pictures that took over 16 ms because of a clean-up | 8 | 4 |
| Pictures that took over 16 ms for any reason | 144 | 102 |
| The next picture came more than 20 ms after the last one | 168 | 165 |

So the stop is rarer, but it was never the main reason for a late picture here. 1,039 sweeps took 1.6 ms each, the longest 19.5; on a machine with four other games one took 72. Both ran side by side on a busy machine, which makes most of the late ones.

**When the memory of the computer is full.** From 90 percent on, whoever uses it, .NET cleans up everything at once, and the battle stood still for 44 to 104 ms. The bound is 97 percent now.

## The first time of everything

`--firsts=start|kinds|powers|wild|gifts|air` on Storm Coast with eight sides. In ms of work for one picture, without drawing:

| | Before | Now |
| --- | --- | --- |
| The flight over the coast, second 5.6 | 25 | under 9 |
| The match is handed over, second 9.6 | 13 to 17 | 10 |
| A ship lands, wild weather | 16 | 11 |
| A building of a kind is put up for the first time, late in the match on Great Delta | 27 to 32 | under 12 |
| A strike | 43, of these most was the full memory | 9 |

Shapes of rising and breaking buildings are packed beside the drawing, their shader is made in the menu, and about 14,000 more pieces of the program are translated there. That work beside the menu still takes about 25 s.

## The edges of the system

| | Tried | |
| --- | --- | --- |
| The sound goes to another device, the device is taken away, a new one comes | on Linux, with PulseAudio | It follows |
| The sound server dies | the same | The game goes on without sound until the next start: the engine gives up there. What should have played was kept in the memory for good, about 350 things for each minute of the match; nothing begins to play any more then, and 20 minutes of a match leave as many things as with sound |
| The program stands still for 90 s, as in sleep | yes | It goes on |
| The window goes over to a screen of another scale | with a made-up screen, in the part `size` | It stayed as sharp or coarse as the screen before. Now the game looks for itself, twice a second |
| Full disk, no right to write | yes | See the table |

**A Mac, only read in the source of Godot 4.8:** the sound follows the chosen device by itself. Clocks stand still while it sleeps, so a sleep is no long picture. A window that goes from a sharp screen to another one may keep its size, and then the engine tells nobody: that is why the game looks for itself.

## Not reached, not proven

- **One fault of the engine stays.** The sound thread copies a small record that the main thread gives back two pictures later. When it loses the processor in the middle of that for more than two pictures, the game dies. With 60 pictures a second that means 17 ms or more within a few steps of the machine; the tests without drawing make a picture in about 1 ms, and there it came once in 8 runs of five minutes. It is in the C++ of the engine, where we change nothing.
- The sweep behind the picture was only measured without drawing. On Windows the game cannot tell its own work from waiting for the screen, so there it will seldom sweep, and the old stop stays.
- Full screen and back was not tried: there is no window manager here. The first rain and the first evening were not looked at by themselves.
- No exported game was started. The export for Mac, Windows and Linux was built, with the repaired library in it (`tools/publish_check.sh`).
- Nothing was tried on a Mac, on Windows, with a graphics card, with two real screens or a computer that really slept.
- In the three-hour match sides that lost their bases got new ones, 827 in all, or it would have ended. Still six of eight were out at the end.
- Memory of pictures and shapes on the card was not counted: nothing was drawn in the long runs.
- Play over the internet is the work of another thread and was left out.

## How to look again

| | |
| --- | --- |
| `--long=eight --hours=3`, `--long=kinds --matches=40`, `--long=waves --waves=40` | The long runs. The last line is LONG PASS or LONG FAIL |
| `--selftest --only=cleanup --seconds=300` | The clean-up without a pause |
| `--firsts=memory --traces`, and the same with `--no-broom` | What .NET says about its clean-ups |
| `tools/breaker.py`, `tools/breaker_files.py`, `tools/monkey.py` | [breaker.md](breaker.md) |
