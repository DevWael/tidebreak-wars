# Smooth

December 28, 2026. In three days the game got new art everywhere: giants, soldiers, pieces that break, life in the world, sea and sky, shots and hits. This page says what all of it together costs, what was cut, and what was decided on the way. How the speed test works and the older numbers are in [speed.md](speed.md).

## What costs most

Counted, because there is no graphics card here: `--weigh=base,town,fight,war,late,night,storm,giant --map="Storm Coast"` (`game/Weigh.cs`). It puts up the same scenes in every version of the game, at the normal height, with models chosen as for 1440 lines. `--pieces` hides one thing after the other and says what each is worth, `--headless` times the work of the processor without the noise of a renderer.

Draws and triangles for one picture, shadows included. "Before the new art" is #156, "before" the state of December 28 that this work began with:

| Scene | Before the new art | Before | Now |
| --- | --- | --- | --- |
| Storm Coast, empty base | 1,814 / 1.82 M | 1,871 / 1.80 M | 316 / 0.24 M |
| A base with 40 buildings more | | 1,874 / 1.94 M | 317 / 0.32 M |
| Battle of 300 | | 1,804 / 3.24 M | 264 / 0.68 M |
| Battle of 800 | 1,729 / 6.43 M | 1,804 / 5.53 M | 266 / 1.54 M |
| Eight players, after 20 minutes | | 1,814 / 1.57 M | 286 / 0.33 M |
| Two giants in a battle of 300 | | 1,894 / 3.33 M | 294 / 0.76 M |
| Great Delta, empty base | 1,762 / 1.27 M | 1,834 / 1.27 M | 286 / 0.24 M |
| Great Delta, battle of 800 | 1,785 / 6.38 M | 1,913 / 5.40 M | 334 / 1.75 M |
| Coral Isles, battle of 800 | | 1,823 / 6.04 M | 287 / 1.84 M |
| Ember Island, battle of 800 | | 1,835 / 5.71 M | 297 / 1.67 M |

Night and storm cost the same as the battle by day (before: 1,767 / 3.23 M and 1,805 / 3.25 M).

| Also | Before the new art | Before | Now |
| --- | --- | --- | --- |
| Pictures and lists in the memory of the graphics card, one match | 935 + 138 MB | 779 + 130 MB | 640 + 67 MB |
| Draws of the panels, battle of 300 | | 1,219 | 795 |
| The game's own work for a picture, battle of 300, in the middle | | 9.3 ms | 5.2 ms |
| Memory asked for with each picture | | 985 KB | 440 KB |
| Memory of the program after three maps, without a renderer | | 2.7 GB | 1.9 GB |

The newest trees and the undergrowth came after this count. With them the empty base of Storm Coast has 337 draws and 0.28 M triangles, and the battle of 300 has 269 draws and 0.69 M without the panels.

So three days of new art cost little. What was dear was older than that.

**The five largest pieces, and what became of them**

1. **Heaps of salvage: 80% of all triangles of an empty base.** All heaps of the whole map were one list with one shape of 2,435 triangles, drawn in every picture and once more in each of the two pictures of the shadows, wherever one looked. Now only those in view are drawn, with 591 triangles from the normal height.
2. **Two pictures of shadows.** The sun drew everything twice, a sharp picture near the camera and a coarse one far away. When the camera looks down as usual, everything is about equally far away: one picture has the same points for each metre. Only the low view has two. (`Terrain.Shade.cs`) Under the new woods both look the same: 0.4 of 255 apart on average.
3. **Empty lists.** Each model has a list for each of its four shapes and two for its shadow, some four hundred in all, and each was given to the graphics card also with nobody in it. Now an empty one is hidden. (`Throng.cs`)
4. **Soldiers.** A man is 20 points high from the normal height and had 1,190 triangles, five to a squad. From there he has about 260 now. The shape is made while the game loads (`Coarser.cs`): each piece of him becomes a box. The first way left corners out of the whole man, and nearly all lost their legs and many their head; nobody saw it until the second stranger looked at the last picture of a match (docs/second-stranger.md).
5. **The work of the program for a picture**, next section.

Before and after look the same: the empty base from the normal height differs by 0.15 of 255 on average, only in single points at the edges of shadows.

## The work of the program

Measured once more with the new trees, on a quiet machine of the cloud and without a renderer: the empty base of Storm Coast takes 2.6 ms for a picture (6.1 before), the battle of 300 5.3 ms (9.0 before). A battle asked for 694 KB with each picture then, more than the 440 KB of the table: a third of it was one question, whether a bar over a unit lies under a panel, asked with a small function made anew for each unit and each of the 36 panels. The small map and the search for giants did the same. Now it is 224 KB, and the collector comes 13 times in 20 seconds and not 50 times. Godot rests 6.9 ms after each picture without a screen, but not with `--fixed-fps 60`, and all times here were taken with it.

What was done:

- Models are written into one list and go to the graphics card in one piece. Each number on its own was a call into the engine (`Throng.cs`).
- What is in view is worked out here and not asked of the engine for each unit (`Edges` in `Throng.cs`, `Sight.cs` for the panels).
- A panel is painted 10 to 20 times a second and not 60 times. It answers mouse and keys at once all the same (`HudPart.Rests`). Bars over units, the frame of the view on the small map and everything that moves is painted for each picture.
- Names of the numbers that shaders know are kept (`Tell.cs`), and a vent is told only what is new.
- What can be built is asked a fifth at a time.

## No stutters

- **The program is translated beside the menu.** .NET translates each piece when it is needed for the first time. In the first 20 seconds of a battle these were 3,000 small stops, 1.2 s together. `Rehearsal.cs` goes through the code once while somebody looks at the menu, on a thread of its own and with the lowest right to work: 5 to 14 s of work, 45 MB. After that 0.4 s are left. With `TieredCompilationQuickJitForLoops` off in the project it was 0.15 s. That setting is in the project; when the game starts from the Godot editor it is not taken. Since 0.34 `TieredCompilationQuickJit` is off too, so what was gone through is finished and not a first draft; it takes longer beside the menu: [lighter.md](lighter.md).
- **The first ticks are practised.** Whoever pressed START right after the menu had come had two ticks of 165 and 296 ms, the first one and the first thought of the computers after a second: nearly all of it was translating, because `Rehearsal.cs` had not come so far. In a tick of more than 50 ms all units stand still. Now the first three seconds of a match that nobody sees are played, on the map that is loaded anyway, beside the menu or at the latest beside the loading (`Rehearsal.FirstTicks`). The longest tick is 20 ms then, and 2 ms for who has waited in the menu. The loading does not wait for it: 0 ms in six measured starts.
- **Made while loading or beside the drawing** instead of in the battle: models that break (`Breakage`), the first house that falls, tracks in the sand, spray on the coast, the people of the land (one part with each picture).
- **Shaders.** The menu has made them already ([quick.md](quick.md#shaders)). Each list is drawn for the first four pictures behind the loading screen, too small to see, so that its shader is ready. After that an empty one is hidden.

**The single long pictures**, measured on December 29 with `--firsts` (`game/Firsts.cs`): in real time, eight sides on Storm Coast, on a machine of the cloud with four processors and without a renderer. A computer like an M1 Pro needs about half as long.

| What | Pictures | Middle | Over 16 ms | Longest |
| --- | --- | --- | --- | --- |
| The first two minutes of a match | 7,197 | 1.3 ms | 4 | 26 ms, the first picture of the match |
| Eight big weapons, one after the other | 15,209 | 1.6 ms | 13 | 45 ms, the flash of the Tsar Bomb |
| The ghost ship, from its horn to its wreck | 10,978 | 1.7 ms | 1 | 18 ms |

**The long ticks of the rules**, December 30, told by the same `--firsts` (`TICKS`), in the game without a renderer:

| What | Ticks | Middle | Over 33 ms | Longest |
| --- | --- | --- | --- | --- |
| Eight rich Admirals, 12 minutes | 14,402 | 5.3 ms | 2 | 54 ms, once |
| Eight big weapons | 11,316 | 0.1 ms | 0 | 5 ms |
| Every unit, building and giant comes, fires and falls | 4,836 | 0.3 ms | 0 | 8 ms |
| Fifty units come at once and are sent over the map, three times (`crowd`) | 884 | 0.6 ms | 0 | 9 ms |

Once a minute the number of the match for its replay is taken: 18 ms with 1,500 units. `--hasty=0.1` is a player who presses START at once.

So the program has no long pictures left there. What is left is the graphics card, which makes a shader ready when it sees it for the first time. Those are made beside the menu now ([quick.md](quick.md#shaders)). `--shaders` lists the pictures in which some were still made: 19 with eight big weapons before, 8 now.

**The arrows on the way of the selected units** stopped the game, from December 26 until version 0.23.1. One was drawn for each 64 points of the screen, and a place just before the eye lies millions of points away. So whenever the way of selected units ran below the camera, pictures took from a tenth of a second to minutes. The match of the owner at minute 8, 113 units with five orders in a row, seen from the usual height: 384 of 928 pictures took over 100 ms, the middle one of these 400 ms. Now only what is on the picture is drawn (`OrderLines.OnPicture`) and none of 1,800 takes over 33 ms. The dashed line from a factory to its flag had the same fault, once 886 ms. **Whoever draws along a line on the screen, piece by piece, has to cut it to the picture first,** also with `DrawDashedLine`.

No test had found it: without a renderer `--firsts` ended a picture before the panels were painted. It counts them now, and `--firsts=hand` selects an army, gives it orders and flies over it (`game/Firsts.Hand.cs`). `stalls.txt` says which panel took longest.

**What was behind the freezes on Low** (December 30): the engine made its shaders ahead only for the anti-aliasing in the project, and Low has another one ([quick.md](quick.md#shaders)). So each thing was made ready when it was first seen. Counted with a renderer, after the first picture of the match:

| | Late on Low | Late on High |
| --- | --- | --- |
| First picture | 51 before, none now | none |
| Eight big weapons | 3 | 2 |
| Gifts, by day or by night | 5 | 4 |
| All weather, by day or by night | none | none |
| Volcano, landslide, ghost ship | 4, 4, 1 | 4, 4, 1 |
| Sandstorm, whirlpool | none | not counted |
| Every unit and building, firing, falling, as a giant | 5 | 2 |
| Five minutes of four against four | not counted | 3 |

The engine counts all of them as made for a new thing, and none as missing while it draws. When Low and High are changed in a match, 111 are asked for in the next picture, and none in the minute after. How long they take on a Mac is not measured.

## Stops in a long match

On the owner's Mac a match with many units stopped again and again. What was found:

- **Every step down of the graphics made all shaders anew.** `Graphics.Apply` set the softness of the shadows each time, and Godot then throws all shaders of the 3D picture away, also for the value that it has already. With two players on Storm Coast that were 45 shaders for *any* setting that changed. Now it is only set for another value, and when the game goes down by itself the softness waits for the next match. `--firsts=settings` with a renderer lists every setting: water, glow, filtering, units and effects make none now. The smoothing of edges still makes 32 of 45, because the picture itself gets another format.
- **A computer that chose a target for its big weapon held up the rules for 0.8 s.** It weighed thousands of places against everything on the map (`PowerMind.Worth`), and for a wave it looked for the nearest sea from each of them (`Match.CountDeep`). It chooses the same places as before.
- **What a computer asks many times while it thinks once is worked out once**: `Builder.Once.cs`. It decides the same.
- **When lava becomes ground, or a bridge falls, the map finds out anew what hangs together.** On a new coast for eight that took 0.24 s. Now it is one sweep over the map (`Map.FindRegions`), with the same numbers as before: 0.05 to 0.08 s.
- **The small map asked for nearly 1 MB at each paint** with a thousand units, 16 times a second: three lists were copied for the engine. Only the large clean-ups of C# take pieces of that size away. Now it reads the lists themselves (`MapMarks.Draw`), and a picture asks for 200 KB and not 430. `--firsts=owner` plays that match and tells what each part takes and asks for.
- With eight players and money without end there are still some ticks of 40 to 60 ms on a slow computer, when more than a thousand units are there.

### The last quarter of an hour

Measured on December 31, before 0.31, with `--firsts=whole`: eight rich Admirals on Great Delta, minutes 15 to 30, and two against two on Storm Coast for 40 minutes. No graphics card, four processors. By their own work 11 of 53,573 pictures of the first match took more than 33 ms and the longest 53; in the second match 3 of 142,814, the longest 37. By the clock it were 425 and 663, because this machine takes the processor away now and then. So the tool counts both.

What made all units stand still, and what became of it:

| | Before | Now |
| --- | --- | --- |
| The match is saved by itself, every three minutes: Great Delta, minute 12 | 130 ms, the first time 276 | 71 ms, the first time 143 |
| A computer aims its big weapon: the same two ticks of the same match, on a busy machine | 156 and 162 ms | 77 and 39 ms |
| A bridge falls: the same tick | 160 to 254 ms | 84 ms |

- **The save** copies large lists on several processors, takes the number of the match beside the writing, and leaves out what everybody sees again in the next tick anyway. The file is 58 MB and was 82.
- **The big weapon**: each idea only reads, so they are weighed side by side, and those that cannot be worth as much as the best so far are not weighed.
- **The bridge**: the times to safe ground were measured for all 920,000 cells, though a bridge changes few of them. Now only those are measured again whose way led over it, or over ground that changed since (`Map.Retreat.cs`). A test compares them with all measured anew.
- **The power bar** ended 5,046 pictures in a row in an error, each with a report of 10 lines for the log, when the base had too little power and the bar was nearly full.
- **Helicopters that keep apart** ask 105 times a tick with 300 of them in the air: 0.5 ms before they had a list of their own. Nobody felt it.

A match of 30 minutes ends with the same number before and after all of this.

**The long searches for a way**, after 0.31. When the quick search over the blocks finds nothing, the distance from the goal to all 29,205 pieces of land on Great Delta was measured, in one tick: 12 to 21 ms. Of 139 such searches 124 found a way after all, and they needed an eighth of what was measured. Now it measures only as far as the search asks (`PathFinder.Settle`), and the rest only when the sea, a road, a wood or a bridge is about to change, or before a save. It counts as much work as before, so everything happens in the same tick: 48 matches of every kind end with the same fingerprints. In 30 minutes of eight rich Admirals 8 ticks took more than 30 ms, and it were 15.

**The five worst moments that are left**, in the same match on a quiet machine with four processors, without what .NET translates at its first use (the game has done that beside the menu):

| | How long | How often |
| --- | --- | --- |
| 1. The match is saved: all units stand still | 50 to 75 ms, the first time twice as long | every three minutes |
| 2. A bridge falls or stands again | 40 to 60 ms | once in 30 minutes |
| 3. A computer aims its big weapon | 25 to 35 ms | three times |
| 4. Somebody looks twice over all blocks, once with the best and once with the worst that the tide can do | 25 to 27 ms | three times |
| 5. C# cleans up its memory: the pictures stop too | 2 ms, at most 15 | once a second |

The first two are longer than a tick of 50 ms, or as long. The others fit into one. Since 0.35 a save takes 15 to 30 ms, the first one too ([lighter-two.md](lighter-two.md)), so only the bridge is left.

**What grows** in 40 minutes: from minute 20 to 40 the memory of C# goes from 787 to 835 MB. Nearly half of that are the lists of the measuring tool itself, the rest the tracks in the ground and the pieces of models that break, which have an end. Nodes, objects and the memory of the engine stay as they are from minute 10 on.

**The watch**: `dotnet run -c Release --project src/SpeedTest -- peaks` puts up a war of eight full bases at once, about 2,000 units and buildings, and measures these moments one by one, the long search too. It takes a little more than a minute, and `tools/test_all.sh` runs it. `show` names the parts of each tick. It counts the shortest of four tries, so that another program on the machine does not make it fail.

### Clean-ups of the memory

C# cleans up its memory by itself, and the program stands still for it. "Freezing every some seconds" could have been that, so it was measured: the match of the owner (4v4, money without end, New Coast 1.81025, `--seed=6`), minute 7 to 27, 710 to 960 units, 60 pictures a second, 72,000 pictures, without a renderer, four processors of the cloud, December 29.

| | Before | Now |
| --- | --- | --- |
| Asked for in a second | 13.4 MB | 3.4 MB |
| Small clean-ups | 852, 3.8 ms each, most 15.9 | 876, 2.2 ms each, most 11.5 |
| Middle ones | 118, 8.5 ms each, most 22.1 | 128, 4.5 ms each, most 9.7 |
| Large ones, beside the game | 10, a stop of at most 6.0 ms | 11, at most 3.0 ms |
| Stops over 8 ms | 62 | 3 |
| Pictures over 16.7 ms because of it | 144 | 65 |
| Pictures over 33.4 ms because of it | 3 of 17 | 0 of 11 |

**So the memory made small hitches, and no freeze that one would call one**: not one stop was longer than 22 ms. The 11 long pictures that are left (35 to 63 ms) are the work of the game after a tick with much shooting: reading the world, units, orders and sounds. A second match (`--seed=9`, 13 minutes) had one stop over 8 ms, of 10.1. More than a thousand units for that long were not reached.

- **C# cleans up after 4 MB** (`System.GC.Gen0MaxBudget` in the project of the game). By itself it waits for more, the more the larger the processor is, and what it finds then takes longer. **Only a downloaded game has this.** Who starts it from the repository gets the settings of Godot; there `DOTNET_GCGen0MaxBudget=400000` (hexadecimal) before the start does the same. The report of the speed test says which of the two it was. Loading takes as long as before.
- **The drawing asks for a quarter of what it asked for.** The largest were small functions that remember a unit: C# makes the thing they remember at the start of the block around them, for each unit in each picture, also where the function is never needed. They have a method of their own now, or are loops. A house that falls writes its way into arrays that are used again.
- **Names for the engine are made once** (`Telling.Name`, `Tell`). A text that is given as a name makes two things that have to be cleared away one by one: 2,300 waited at each clean-up, now 170.

Tried and left, three minutes each:

| Setting | What it did |
| --- | --- |
| Clean-ups never beside the game | one stop of 119 ms |
| After 64 MB | small ones of 20 ms, most 49, and one large stop of 124 ms |
| After 256 MB | 113 ms each, most 170 |
| Conserve memory, 5 | no difference |
| Low latency, sustained | no difference |

The program needs about 2.5 GB in such a match, 1.1 to 1.2 of them C#. With 17 GB that the graphics card shares there is room for that, so no setting was chosen for less memory. There is no clean-up at a pause: a large one beside the game stops it for 3 ms at most, so nothing would be won.

`--firsts=memory --teams=4v4 --from=7 --minutes=20 --seed=6 "--map=New Coast 1.81025"` measures it. On a computer of a player `Stalls` writes one line for each match of more than a minute into `stalls.txt`: how many clean-ups of each kind, how long, and how many pictures were long because of them. The report of the speed test shows the newest 20, and the same for its own battle.

### What the picture does after each tick

Counted in a match of eight on New Coast 1.81025 with about 1,000 units, middle of all ticks, without a graphics card.

| Part | Before | Now | Why |
| --- | --- | --- | --- |
| Reading the units (`Snapshot.Read`) | about 3.5 ms | 2.6 ms | Rigs are listed once. The ground under a building, 26 points, is looked for once and again only when the ground changes |
| Tracks and foam (`Trails`) | 2.1 ms | 0.2 ms | A tick only writes down what is to be painted. The list is handed over whole and painted beside the drawing, in the same order |
| What can be built (`BaseView`) | 0.6 ms, 97 KB | 0.4 ms, 53 KB | Types of other countries are not looked for in the whole army |

`Snapshot.Read` stays with the drawing: what is left is short and spread over about 80 lists, and a second owner of a snapshot would be a risk for little. The self-test compares: floors with the ground (`wild`), and tracks painted late with tracks painted at once (`wild`).

In the menu, work that cannot be divided (shaders, questions to the graphics card) waits until the player has done nothing for a second (`Ahead.Rest.cs`).

### At high speeds

At 16x a tick may take 3.1 ms. With 1,000 units and eight players it takes 10 to 18 ms here, so the game reaches about 2.7 to 3x, whether 4x, 8x or 16x is chosen, and a picture takes about 24 ms and not 16, because it waits up to 14 ms for the rules (`Battle.MostWork`). Together the slowest computer sets the speed for all. In the simulated network it was not the way of the letters. `--firsts=owner --from=2,8,14 --paces=4,8,16` measures it.

### What stops the world

A tick has 50 ms. If one takes longer, or a save comes in between, everything on the map stands still while the pictures go on. Somebody at the screen calls that a freeze too. Measured on December 29 with `SpeedTest -- rhythm` and `--firsts=memory`, four processors of the cloud, eight Admirals with money without end on New Coast 1.81025, 700 to 1,300 units, minute 5 to 20.

- **The save that the game makes by itself every three minutes was the longest stop: 130 to 350 ms** (32 to 38 MB). Most of it was fresh memory: the list of bytes grew by copying from 1 to 64 MB, and was then copied once more. Now it is written into room that is made while the match loads and used again, the last copy is made when the world goes on already, and the largest lists are looked through by several processors (`MatchState.Hold`). In the drawn game it stands for 107, 81 and 83 ms. A save has the same bytes as before.
- **Nearly no tick was over 50 ms**: none in the thirty minutes of two matches, where the longest took 41 and 48 ms, and one of 50.3 in seven minutes of the drawn game. Some of the longest came with new walls at minute 5 (16 to 25 ms for one order), others with a computer that sends its circling aircraft (up to 25 ms). It looked at every gun on the way to every enemy, also for places that would lose without them. Now only for the others, and it decides the same.
- With the computers of 0.23, which came later on the same day, it is one tick over 50 ms in each of the two matches, 57 and 62 ms, both with ships and landings of a computer (24 ms).
- **No rhythm of some seconds was found in the rules.** Computers think on different ticks. The dearest beat of any length from 0.2 to 60 s is 17 ms on average, against 6 to 7 for all.

`rhythm` tells the longest ticks and what each was made of. The rules know no clock: they only say which part begins (`Steps`), and who listens looks at one.

### The game notes its own stops

`Stalls.cs` looks at every match, on every computer. A picture of more than 100 ms, or a world that stands for more than 150 ms although it should go on, goes into `stalls.txt` in the folder of the game: when, how long, why, on which map, and with how many units. It keeps the newest 200, and the report of the speed test shows them, counted by their reason. Loading, pauses, scenes and a window in the background do not count. What the words mean:

| Reason | What it was |
| --- | --- |
| the game itself, ... | the scripts, and which part of them: see `Spent` |
| the engine waits while it draws | between the scripts and the finished picture: the graphics card, or a buffer that is not free yet |
| the engine waits after the drawing | the screen, the system, or a limit of pictures |
| new shaders | they were made in this picture |
| the graphics were changed | the game went down by itself, or the player chose something, less than 1.5 s before |
| memory came back from the disk | the system had moved memory of the game into a swap file. Not known on Windows |
| clean-up of the memory | the collector of C# |
| a long tick of the rules, saving | the world stood, the pictures went on |

Each line names all of it, also when it is 0: scripts with their largest parts, drawing, what came after it, the longest tick beside it with its largest parts, a save, new shaders, a clean-up, and the graphics card. When a match of more than a minute is over it writes one line for the whole match, and the five longest pictures between 50 and 100 ms that came after the first ten seconds. The file:

- Mac: `~/Library/Application Support/Godot/app_userdata/Tidebreak Wars Tide Test/stalls.txt`
- Linux: `~/.local/share/godot/app_userdata/Tidebreak Wars Tide Test/stalls.txt`

In the Finder of a Mac: Go, Go to Folder, and the path without the name of the file. The match has to be left, or the game ended, before its last lines are there.

For development: `--firsts=late --from=10 --minutes=5` looks at a late part of a match, `--stall=0.4` notes shorter stops too, and `--firsts=heap` tells what the memory of C# is full of.

## The usual tick

The aim is half the time of a usual tick with 1,000 units. Minute 10 to 15 of three matches, rules alone, four processors, December 29, 2026. Rich 4v4 is the match of the owner on New Coast 1.81025, the others are on Storm Coast with computers on Hard.

| | Rich 4v4 | 2v2 | Survival with a friend |
| --- | --- | --- | --- |
| Units and buildings | 1,251 | 296 | 229 |
| Mean tick at the beginning | 10.2 ms | 1.7 ms | 1.2 ms |
| Garbage a tick | 90 KB | 39 KB | 43 KB |

Where it goes, in percent of the tick, by samples of what runs (so to about two percent):

| Part | Rich 4v4 | 2v2 | Survival |
| --- | --- | --- | --- |
| What each side sees (`TeamView.Look`) | 21 | 24 | 19 |
| Moving (`World.Move`), pushing each other included | 19 | 9 | 12 |
| Finding ways (`World.FindPaths`) | 15 | 27 | 31 |
| Shooting and choosing a target (`World.Fight`) | 11 | 3 | 2 |
| The computers (`Builder.Think`) | 8 | 9 | 4 |
| Looking around and answering (`World.Mind`) | 6 | 2 | 2 |
| Is my way still open (`World.Think`) | 4 | 4 | 3 |
| Waves of survival | | | 11 |
| Everything else, in many small parts | 16 | 22 | 16 |

The order: first what gives the same match (`prints` before and after), then finding ways, where matches may change. Several processors only where each one writes what belongs to it alone and reads what nobody writes meanwhile.

**What came of it.** The same minute from the 10th on, played seven times, the best one, December 29, 2026:

| | Rich 4v4 | 2v2 | Survival with a friend |
| --- | --- | --- | --- |
| Before | 8.5 ms | 1.14 ms | 0.82 ms |
| Now | 5.5 ms (-35 %) | 1.06 ms (-7 %) | 0.68 ms (-18 %) |

That is a third and not a half. What is left is spread over many parts, and none takes a tenth of the tick.

The same matches as before (48 of 48 `prints`):

- Who can touch whom stands in one list for the time of a move, and only squares that hulls reach are read.
- Far enemies are left out before anything else is asked about them. Who saw somebody last is asked first in the next tick.
- An eye over open ground marks a circle and sends no rays. In a column the next unit takes over what the one before it saw from the same place.
- Hidden enemies, circling aircraft, vents and whatever makes something stand in lists, so nobody goes through all units for them.
- The row of a cell is found without a division.

Matches change:

- **A unit that came out of its factory looked for its whole way again every two seconds** until it was outside, because it stood on the ground of a building. That was a quarter of all searching in the rich match.
- **Who follows another one takes over its way** (`PathFinder.Join.cs`). It looks only until it stands on that way, and again near its own goal. Each step is asked for anew, with its own time, the tide, walls and mines. In the rich match all searches together look at 44 % fewer cells, and the ways take as long as before (0.04 % longer).

24 matches with the old rules and 24 with the new ones: won by the first and by the second side 8 and 9 before, 7 and 7 now, the others were not over when the time was up; without a way 0.063 and 0.059 % of the time; stuck 0.50 and 0.54 %; pace towards the goal 66.2 % of the best both times. Of 11,520 tanks that crossed the tide in groups, 496 drowned before and 491 now.

Some tests hung on how one match goes. Cold Post, Nine Arms and the mortars have other seeds now. With 24 seeds on four levels Cold Post was won 81 times of 96 before and 80 now, Cold Post for two 82 and 82, Nine Arms 81 and 85, Nine Arms for two 67 and 66. The mortars went right 173 times of 240 before and 164 now. So nothing became easier or harder that one could tell from luck.

Tried and left out:

- Several processors for what each side sees: waking them takes as long as they save.
- Searches that head for the goal more greedily: 20 to 30 % fewer cells, but everybody comes about 1 % later.
- Eight ways to follow and not one: 10 % fewer cells, and more units come late.
- Followers side by side in lanes: slower, and no fewer drown at the fords.

## Memory

- Only the models of the unions and countries that play are loaded (`Cast.cs`); another one comes when somebody sees it.
- Giants are 50 MB. They come from the disk when a dock for one stands.
- `Main.Hud` held the whole last match until the next one stood. Now it goes before the next one is made, and what the loading left is tidied up behind the loading screen.
- 400 lines of voices came from the disk before each match. Each comes now when it is spoken.

## Decided on the way

- **No ReadyToRun.** The game could be translated when it is built. The first picture came no sooner, and a tick of the rules took two to three times as long, because the finished code is made for every processor and is replaced late.
- **The short sounds are packed now,** two of three of them, and the speech takes less room: [download-sound.md](download-sound.md). The game read them to know how long each is heard; a list says it now.
- **The pictures of the ground stay as fine as they are.** Half as fine would save 40 MB of memory and could be seen.
- The rules (`src/Rules`) were not touched by this. What was done there later is in [speed.md](speed.md#the-rules-december-28-2026). The match of the speed test ends with the same fingerprint with and without this work.
- **When a computer is still too slow**, what one misses least goes first, early and a little at a time: [the order](speed.md#what-a-slow-computer-loses).

## Bugs that were found

- When two armies reached a free vent in the same tick, the names over the vents ran into an error in every picture until one of them had it (`VentLabels.cs`).
- In a replay the gold fields kept the look of the first team when one changed to the eyes of another (`GoldModels.LookAgain`).
- On a very busy computer the thread that mixes the sound could end the program: [the sound](sound.md#the-thread-that-mixes).
- The test of saved matches failed by luck at "it can be loaded with less than 8 s of work": it also counted the first pictures of the world, and without a graphics card one of them can take seconds. It counts only the loading now; the limit is the same.

## How to look again

`--weigh=fight --map="Storm Coast"` with a window of 320 x 180, one scene in one program: without a graphics card it takes 4 to 5 GB. `--pieces` first: that is how the heaps of salvage were found. `--headless` says how long the program works, how much memory it asks for and what is translated in the way of a picture. When other programs run beside it, trust the counts and not the times.
