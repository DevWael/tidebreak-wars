# Speed

The goal: 60 frames a second in a battle with 300 units on every map, the slowest 1% not below 45, on an Apple M1 Pro with its own screen (3456 x 2168) and with a large one (6720 x 3780), at the preset that the game chooses by itself. A frame then has 16.7 ms.

## Measured

Version 0.13, December 24, 2026, Apple M1 Pro, 300 units on Wadden Sea:

| Preset | 6720 x 3780 window | 3456 x 2168 window |
| --- | --- | --- |
| High | 12 fps, 3D 3840 x 2160 | 14 fps, 3D 3456 x 2168 |
| Medium | 16 fps, 3D 3840 x 2160 | 21 fps, 3D 3110 x 1951 |
| Low | 24 fps, 3D 3840 x 2160 | 45 fps, 3D 2419 x 1518 |

600 units cost no more than 300. The time goes with the number of points: about 9.5 ms for each million at High, 7 at Medium and 4 at Low, and 6 to 7 ms always. `Easing` works with these numbers to find a picture that a slow computer can draw. When a part gets cheaper, measure again and change them.

## What a picture asks of the graphics card

December 31, 2026. `tools/costs.py FOLDER` counts it, without a graphics card. A small layer below the software renderer (`tools/looks/looks.c`) teaches every shader to count its own points and looks, with the branches that were really taken. So it counts what runs and not what stands in the file, and it can count old versions too. The four scenes at High take five to six minutes on a machine of the cloud, one scene one to two (`--scenes=base`). The first time is slower. The minute that was wanted is not reached: the software renderer has to make some hundred programs. `--shaders` names each shader. The numbers of 0.28 are in [long-run/costs.json](long-run/costs.json), and each run is compared with them.

High on Storm Coast, usual height, for each point of the picture. "Before" is the shared branch of the same morning, with the new ground, sea and plants.

| Scene | | 0.28 | Before | Now |
| --- | --- | --- | --- | --- |
| Calm base | looks into pictures | 31 | 24 | 18.7 |
| Battle of 300 | looks | 43 | 39 | 31 |
| | see-through layers | 1.74 | 2.24 | 1.48 |
| | points of paint that throws some away, hidden ones too | 0.96 | 0.95 | 0.10 |
| Storm at night | looks | 50 | 46 | 37 |
| | see-through layers | 1.74 | 2.24 | 1.46 |
| Village | looks | 30 | not counted | 18.9 |
| All four | looks after the 3D picture, mostly glow | 16 to 20 | 16 to 20 | 7 to 11 |
| | MB between the card and its memory for one picture with 1440 lines | 1,180 | 1,180 | 730 |

At Low: looks 13.7 to 10.9 in the base, 25 to 19.8 in the storm, and 376 to 263 MB. Triangles 307,000 (0.28) and 389,000 (now) in the base, 759,000 and 848,000 in the battle. Drawings 360 and 416, 287 and 337. Memory for pictures and lists 737 and 1,018 MB in the base: most of what came is the painted ground.

**What was found, and left out:**

- **The sky was a round of its own.** For it an Apple card writes the whole picture with four points for each and their depth into the memory and reads it back: 450 MB of the 1,180. Whoever looks down on a battle sees no sky, so then it is not drawn (`Terrain.Horizon.cs`). Light and mirrors of the sky stay.
- **The world was worked out behind the panels.** The steel at the right edge alone covers a sixth of the picture, and it is 97 % opaque. A flat piece in the shape of the panels lies right before the camera now and hides what is behind it (`BehindPanels.cs`). In the glass the picture differs by 2 to 3 of 255.
- **Tanks and soldiers could throw points away,** only because an enemy who leaves sight dissolves. A card then cannot sort out what is hidden. Now they have a paint without that, and a kind wears the other one only while one of it is leaving (`UnitModels.Solid.cs`).
- **Glow** took 12 looks for each point to enlarge three small soft pictures, now 3 (`environment/glow/upscale_mode` in the project).
- **The water behind a ship** was a wide piece of which more than half was thrown away again. Now it is as narrow as what one sees.

**The same picture:** the calm base with and without the first three is 0.09 of 255 apart on average, all of it behind glass or in something that moves. Glow looked the same by day; a battle cannot be compared point by point, because its smoke falls by chance.

**After the living vehicles, the rich land and the new sea were joined** (the same evening, High):

| Scene | Looks before them | With them | Now | See-through layers | Triangles | Drawings |
| --- | --- | --- | --- | --- | --- | --- |
| Calm base | 18.7 | 18.4 | 18.4 | 0.24 to 0.24 | 389,000 to 319,000 | 416 to 389 |
| Battle of 300 | 31.3 | 32.2 | 31.1 | 1.48 to 1.67 | 848,000 to 830,000 | 337 to 303 |
| Storm at night | 36.8 | 37.6 | 36.3 | 1.46 to 1.63 | 849,000 to 832,000 | 314 to 281 |
| Village | 18.9 | 18.3 | 18.3 | 0.10 to 0.11 | 687,000 to 475,000 | 701 to 609 |

- **What they cost in a battle:** mud and dust on the vehicles 0.55 looks, the wet line where a hull meets the sea 0.56, more marks on the sea 0.2, wider wakes 0.16. The village got cheaper, because small things of the land are no longer drawn from far away.
- **What was saved again:** the wakes (1.57 to 0.82), the line at the hulls (0.56 to 0.29) and the craters (0.44 to 0.34) worked out light for points of which nothing is seen. Such a point ends now as soon as that is known. What is left out is less than 0.3 % opaque, below one step of the screen.
- **Weed carpets** end in the same way, and under more than 3.3 m of water, where the sea hides them, they end before their first look. For each of their points in the village 5.1 looks and not 6.9; 4.8 in the battle, where they are 1.2 of 31.
- What is still dear: the ground (12 to 16 looks for each point of the picture) and the water (8 to 11 in a battle at sea).

### A smaller picture, for the version after 0.30

**What one picture moves between the card and its memory** on a screen of 3840 x 2160 with HDR, 1440 lines, calm base at High (`tools/costs.py FOLDER --scenes=base --screen --more="--hdr"`). An M1 Pro has one memory for everything, so this is what binds it first.

| Way | MB for each picture | Points worked out | Likeness to the full picture, camera still / moving |
| --- | --- | --- | --- |
| Now: 4 points at each edge, then enlarged | 844 (781 without HDR) | 100 % | 0.890 / 0.891 |
| 2 points at each edge | about 650, worked out and not counted | 100 % | cannot be seen here |
| Fast: edges smoothed afterwards | 451 | 100 % | 0.882 / not looked at |
| Gathered over several pictures, 1440 lines | 690 | 100 % | 0.925 / 0.923 |
| Gathered, 1080 lines | about 555, worked out | 56 % | 0.897 / not looked at |
| **Everything in one round** (below), 4 points at each edge | **418** | 100 % | 0.998 before it is enlarged |

- **The likeness is a weak judge of enlarging.** It likes what is soft: one picture enlarged softly got 0.944 where Fsr got 0.904, and the soft one is plainly worse to look at. So look at the pictures too.
- **Where it goes:** 562 of the 844 MB only because the solid things and the see-through ones are two rounds, and between them all four points of each place are written and read again. HDR costs 63.
- What the enlarging itself moves is not in it, and it is dearest with the gathering way. The likeness is of Fsr2 and one moment on land (`tools/twelve.sh`, two thirds and half of the lines of a small window); Apple's own way may look different.
- The software renderer knows 4 points at an edge or 1. When it is asked for 2 it takes 1, so nothing about 2 can be judged from its pictures.
- **After the way in one round, the most to win** has the gathering one with 1080 lines: about half of the work, and as near to the full picture as now. Rotors do not fall into dots any more, since they are soft rings ([light.md](light.md)), and vehicles on the move are whole. What is still worse than now: the rim of a rotor is jagged, and turning wheels are crumbly. So it stays off until the Mac has shown it.
- **The safe step** is 2 points at each edge in High: nothing can smear, and about a quarter less to move. The owner can try it today in the settings, Anti-aliasing 2x. What he would see: thin edges, such as masts and fences, a little rougher.

### Everything in one round

The usual renderer of the engine (Forward+) draws solid things in one round and see-through ones in the next. Nothing in it can put the two together, or go on with one point after the first. The engine has a second renderer, Mobile, that does both in one round. An Apple card then keeps the four points in its own small memory and writes only the finished picture: 28 MB and not 562. In all 418 MB and not 844, the same in the base and in a battle of 300, and each point has the same looks as before.

- **The same picture:** four moments (night with lamps, a base, the sea, the snow) with a clock that stands still: 0.3 to 0.5 of 255 apart on average, and 0.1 to 0.4 % of the points by more than 8. Only gold and one platform glow a little differently. Clouds seemed to differ at first, because they drift with the clock of the program (`TIME`); two starts of the usual renderer differ in the same way. For such a comparison set `rendering/limits/time/time_rollover_secs=0.001` in a copy of the game.
- **Light above 2.0:** without HDR this renderer has 10 bits for each colour and cuts what is brighter. So with it the window always keeps the full range (`Hdr.Apply`), as with HDR on a plain screen: the curve and the colours stay the old ones, and only a screen that was asked for it shines brighter than white. That costs 63 MB, and they are in the 418.
- **What it does not have:** contact shading (off at High). Fsr is refused, so on Windows and Linux it enlarges softly and is no use there. Apple's enlarging is not among what it refuses, but only the Mac can show that.
- **Shaders:** all are ready before a battle, at Low and High (`METHOD=mobile tools/shaders.sh`). At first 51 came too late at High: the engine makes them ready for the light that stands in the project when it starts, and to change that later does not help. So `game/project.godot` says `viewport/hdr_2d.arm64=true`, for the build of the M chips only.
- **What was broken there and is repaired:** a camera under water got no picture of the depths (one shader asked for what only the usual renderer writes down), photos and films had no soft background, the program never ended when a battle was running, and behind the menu the glow of the little picture was drawn into nothing, hundreds of times.
- **What was looked at:** the parts photo, film, under, weather, ends, evening, land and cleanup of the self-test, drawn in one round with `METHOD=mobile PARTS=photo tools/selftest.sh 480x270`. They are well. Under water the pictures are 2 to 6 of 255 apart, the small picture of a save 3. Some checks of other parts fail with both renderers, because they were written for the simple one, in which the whole self-test runs. `tools/parts.py` always takes the simple one and says nothing about this way.
- **Memory of the program:** pictures and shapes are 1,199 MB, and 1,231 in the usual way (night, High). But here the program takes 1 to 4 GB more in all, and the part wrecks of the self-test does not fit into 15 GB. The numbers of the engine do not show where; most likely the software driver keeps more for each shader. On the Mac look at it once in the Activity Monitor, both ways, after ten minutes of a match.
- **The speed test** comes to its tables in one round, without an error of the engine. Its table by parts is left out there, because the stopwatch between the parts would cut the round.
- **Only the Mac can tell** how many ms the 426 MB are. It is the first thing to try: nothing in it can smear.

**To try both ways on the Mac:** `tools/mac_speed.sh --ways` measures as now, in one round, and gathered with three quarters of the lines (`--gather`), and says which was the fastest. It takes about ten minutes, fifteen at most. `tools/mac_speed.sh --play=round`, `--play=gather` and `--play=now` start the game to look at it. No player gets either by himself.

**A proposal: how the game chooses it by itself.** Not built. It waits until the Mac has said how much it wins, and the owner has seen it.

1. **Only the Macs with an M chip.** One line in `game/project.godot`: `renderer/rendering_method.arm64="mobile"`. The engine reads it before it opens the window, and of our four builds only the one for M chips is `arm64`. Tried in an empty project, with the name of the chip here: the line counts on that chip and on no other. Intel Macs, Windows and Linux stay as they are, because their cards win little and lose the sharp enlarging.
2. **The way back in one word.** A setting on the page of the picture, seen only on such a Mac: "Drawing: Quick / Usual", from the next start on. The game writes it as `renderer/rendering_method.arm64="forward_plus"` into `user://window.cfg`, which the engine already reads first. The key must have the name of the chip in it: without it the line of the project wins. In a terminal `--rendering-method forward_plus` wins over both.
3. **Contact shading** does not exist there. With "Quick" that setting has to be grey and say why, and Ultra goes without it.
4. **When:** if `tools/mac_speed.sh --ways` says at least 3 ms less at High with 1440 lines, and the owner sees nothing worse in a battle, at night and at sea.

### Shade that is kept: not done

What stands still could throw its shade into a picture that stays. Then ground, sea, units and houses would have to look into two pictures of the shade and not one, for every point. It would save triangles, which are cheap, and none of the 96 MB that the picture of the shade moves. So it would most likely be slower on an Apple card. If the row "shadows" of the speed test says more than 3 ms on the Mac, look again.

### Hidden things, and far ones

Far shapes and pictures of trees would save triangles only. The base has 389,000 of them with all shadows, so nothing was done there. Plants throw no points away: their leaves are cut out as triangles.

### Only the Mac can tell

- How many ms all of this brings. Everything here is counted.
- Whether the piece before the camera hides things with Metal as it does with Vulkan.

**One command, less than five minutes:** `tools/mac_speed.sh`. It says in three lines what a picture takes at High with 1440 lines and whether that is below 17 ms, what costs most, and what the sky, the world behind the panels and the dissolving paint would cost if they were still there. `-- --always-sky`, `--panels-hide-nothing` and `--grain` bring each of them back in a match.

## The speed test

"Speed test" in Settings, Graphics, when no match is running. It takes about two minutes and copies its report. On a Mac the game ends and begins again by itself twice in the middle. PASS means 40 pictures a second, the slowest 1% not below 30. Nothing waits for the screen while it measures. A clock gives each part its share of the minute. A slow computer leaves out what is least important, and the report says what that was.

| Part | Until second | What it does |
| --- | --- | --- |
| Loading | | Storm Coast with bases, 300 units and 24 buildings around a vent, all panels on |
| The best picture | 20 | From High at 1440p. What one picture takes tells what the others will take, so two or three tries are enough. 21 ms are the limit while the battle stands still |
| A battle that goes on | | 9 s. Every picture is noted. When it is too slow, 4 s more with fewer points, until second 34 |
| What costs most | 45 | The battle stands still, at High with 1440 lines, and one thing at a time is switched off for an eighth of a second, up to three rounds. The eight parts of the table come first |
| What stops the pictures | | 1,200 units from far away, with the settings of the player, 5 s for each way: V-Sync on and off, plain enlarging, and each kind of change in the middle of a battle timed alone |
| Part 2, after a new start | | The same battle with the other number of points for the window, V-Sync on and off. Only on a very large screen of a Mac |
| Part 3, after a new start | | The better number of points, with three pictures on their way and not two |

The report, in its order:

- **The computer**, its window and screen, and the settings of the player.
- **PASS, CLOSE or FAIL.** PASS is the goal above. Then how many pictures took more than 1.5 times and twice the usual time.
- **What stops the pictures** (`game/SpeedTest.Causes.cs`): "held up" is how many ms of each second pictures took beyond 34 ms, two turns of a 60 Hz screen. The last lines say in plain words what was best. The points of the window and the pictures on their way are set by the test. V-Sync and enlarging stay as the player has them. "NONE OF THESE" means that the cause is elsewhere: the rules, the clean-up of C# or saving. When the test breaks off, the next start takes its trials back.
- **The longest pictures**, when they came, and what each is made of. "Scripts" is the work of the game, with its two largest parts. "Setup" is the engine that gets ready what has changed. "Clean-up" is the memory of C# and lies inside the others. "New programs" are shaders that were made at that moment. "Waiting" is mostly the graphics card.
- **Processor**: the parts of the game (`game/Spent.cs`), the dearest first. The rules run beside the drawing, so their ticks are not a part of a picture.
- **TABLE**: what each part of the picture costs, see below.
- **Of the processor**: the same things, what each saves there.
- **"ms for each million points and ms always"** are the two numbers from which `Easing` starts.
- **The graphics card by its order**: depth and normals (only with contact shading), shadows with ground and units, sky, water and effects, and all that comes after the 3D picture.
- **Memory**, triangles and calls, the check that the rules give the same as everywhere, and one sentence at the end: what costs most here.

### The table

`game/SpeedTest.Table.cs`, from version 0.28 on. It names the ms of the graphics card for ground, sea, units, plants, shadows, ambient shading, smoke and shots, and glow, then for buildings, smooth edges, panels and half of the points. Always in this order.

- **With and without** are the same moment of the same battle: each part is compared with the picture before and after it, so a computer that gets warmer does not matter. "±" is how much the rounds differ, "?" that there was time for one round only. What two parts save together is not the sum of both.
- **Ambient shading is off at High.** There "with" is the picture with it, so one knows what it would cost. The same for glow when it is off.
- **Ground** is the look of the ground beside one plain colour. The triangles and the light stay.
- **One can compare versions** because the picture is always the same: High with 1440 lines on Storm Coast, whatever is best for the computer. Only when such a picture takes more than 70 ms the test measures with the picture that it has found. The line above the table says which it was.
- **The version before** stands in the last column, when this computer has measured one at the same picture. The game keeps the table of each version (`user://speed-tables.cfg`). `tools/speed_tables.py OLD.txt NEW.txt` lays reports side by side.
- **When a part is measured in another way,** give the table another number (`Edition`), or old and new are compared that cannot be.
- **It takes no longer.** The test still stops with this part at second 45. On a slow computer the parts of the table are measured first, and what is below them is left out.

"Find the best for me" does the first three parts and keeps the result. It takes at most 40 s.

For development: `--speedtest --quick --quit` measures one or two pictures of everything, to see that it works; `--map=NAME` takes another map, `--choose` does what "Find the best for me" does, `--shot=FOLDER` keeps two pictures. Without a graphics card use a small window. With `--headless` all of it runs in its real time, but the graphics card has nothing to tell.

## What a slow computer loses

**What a player chose stays** (the owner, December 29, 2026: "the game switches the quality on its own, I was setting it to High, and it was playable!"). Once somebody has chosen a preset or any setting of the graphics (`Video.Picked`, also in the file), the game never takes lines or another preset from him. While a battle has fewer than 40 pictures a second it may take Effects to Medium and Scenery to Some (`Easing.ForChosen`): nobody misses them, and nothing is made anew for it. Both come back when the battle is over or the settings are opened, and the settings never show it. A file of a version before 0.20 counts as chosen, and what the game had lowered there is forgotten.

**Where nobody ever chose anything** the game looks for the right level. `Graphics` looks at the pictures of 1.5 s at a time, and Godot tells how long the graphics card and the processor worked at each. `Easing` decides (`game/Easing.cs`):

- **It aims at 40 pictures a second** (`Graphics.Aim`), not at 58 as before: High with 1440 lines takes 28 ms on the Mac of the owner, and he calls it playable.
- **Not in a battle.** What a battle asks for waits until it pauses or ends (`Graphics.Fights`). In the first 20 s of a match nobody fights, so it may happen there. Only under 20 pictures a second it happens at once.
- **From the one who is slow.** Fewer points do nothing for a processor.
- **Little by little.** No more goes than is needed. The player is only told when one can see it. Before it is late only what nobody misses goes.
- **Far too slow** (less than 70% of the wanted rate, and the graphics card is the reason): at once to a preset and a number of points that fit, `Graphics.Easier`.
- **Pictures are late, but nobody is busy:** then they wait for the screen or for another program, and a plainer picture does not help. Nothing goes. Before, the third time counted as the graphics card. That took the game down to 743 lines without need.
- **At a high speed of the game** the pictures can wait for the rules. No setting helps there, so nothing is lowered for it (`Strain.Wait`).
- It never goes up again by itself, so it cannot swing.

**Every step was a freeze.** `DirectionalSoftShadowFilterSetQuality` throws away all finished programs of all 3D shaders, also when the value is the same (Godot 4.8: `renderer_scene_render_rd.cpp`, `scene_shader_forward_clustered.cpp`, `set_default_specialization`). The next picture waits until each shader has its large program again. `Graphics.Apply` called it at every change of any setting, at each step down and at the start of each match. Now only when the value is another one.

| Order | For the graphics card | For the processor |
| --- | --- | --- |
| Nobody misses it | Points: 8% of the lines. Shadows less soft. Points: 15% of the lines | Effects Medium. Scenery Some |
| Hardly | Contact shading. Detail of far units. Effects Medium. Scenery Some. Points: 28% of the lines | Contact shading |
| One sees it | Water Simple. Bloom. Anti-aliasing Fast. Shadows Low. Points: 40% of the lines. Effects, scenery, unit detail and filtering at their lowest. 540 lines. No shadows | Effects Low. Scenery Few. No shadows |

Plants and people go one by one over some seconds. The setting V-Sync was set anew with every change, which made all pictures of the window anew; now only when it is another one. Another number of lines still makes the pictures of the 3D view anew once. So a step is at least 5%, and there are few of them. Anti-aliasing and contact shading need other shaders, so they come late.

How much each thing costs is an estimate from the measurements of version 0.13. The next report of the speed test says it for the new game: put its numbers into `Easing.Points`, `Easing.Always` and `Easing.Chores`.

## A very large window of a Mac

The screen of the owner has 6720 x 3780 points: 25 million. The panels, the enlarging of the 3D picture and the way to the screen paint all of them in every picture, and the system has to join the window with the others. A picture for the window takes about 100 MB, and there are three. So with more than about 3840 x 2160 the game asks for half of the points along each side, 3360 x 1890 here, and macOS makes the window large (`game/WindowPoints.cs`). The 3D picture keeps its own number of lines, at most those of the window: Ultra has 1890 there and not 2160.

- **How.** Godot reads `display/window/dpi/allow_hidpi` once, before the window opens (`main.cpp`, `display_server_macos.mm`), and never again. So it stands in `user://window.cfg`, which `config/project_settings_override` names. On such a screen the first start writes the file, ends and begins once more by itself. When the file cannot be written nothing happens, and a start that finds the right file never begins again.
- **Beginning again** works for the finished program and from a checkout (`Godot --path game`): there the folder is given first, or the engine would show its list of projects. Arguments that the engine uses itself (`--resolution`) are lost, `Godot --path game` has none. `tools/begin-again.sh` makes up such a screen on Linux: the second start is the game, and there is no third. In Godot's source the Mac opens the same bundle with the same arguments and adds the folder once more at the end, which does no harm.
- **Who wants all points:** the switch "Sharpest text" on the page Video. Only a Mac with such a screen shows it, and it counts from the next start.
- **The Mac's own screen** (3456 x 2168) stays as it is.
- **How it looks:** the settings were drawn with 6720 x 3780 and with 3360 x 1890 and then enlarged softly. Only from very near a letter is a little softer.
- **Proven:** the file is read before the window opens (tried with the engine), and the sizes (source). **Not proven, there was no Mac:** how much time it saves, that macOS enlarges it softly, and that the program begins again by itself. If that fails, the second start by hand is right.
- **Not taken:** the stretch mode "viewport" leaves the window at 25 million points and enlarges with hard squares. Making the layer smaller behind the back of the engine breaks its sizes.

## What Godot does with our settings

Read in the source of Godot 4.8 (`render_forward_clustered.cpp`):

- **Contact shading** makes the first round work out the bumps and roughness of every point, so the ground shader runs twice. With edge smoothing both are kept four times for each point and then put together.
  From the normal height it cannot be seen: with and without it the pictures differ by 0.02 of 255, from near by 0.14, because it fades out between 50 and 300 m. So since version 0.13.2 only Ultra has it.
- **Without contact shading** there is no first round on Apple cards at all: they sort out by themselves what is hidden.
- **The time of the graphics card** is measured with Metal, and a `CompositorEffect` can note the time between the rounds.
- **Shadows.** With `LightAngularDistance` above 0 Godot looks for what stands between a point and the sun, and then for how soft the edge is, in both shadow maps: 24 to 48 looks for each point at High, and again for the water over the ground. The edge that this made 10 m under an object was 7 cm wide. Without it there are 4 looks, and the pictures differ by 0.2 of 255 on average.

## What is in a point of the ground

Counted in the map files, on the playable part: a place has 1.2 materials on average on Wadden Sea and the White Sea, 1.3 on Bay of the Mount, 1.4 on Malacca and 2.1 in the Nile Delta. More than three are on less than 1% of the ground, except in the Nile Delta (9%).

What was done about it after version 0.13.1:

- The ground shader kept a list of eight materials in memory for every point. A graphics card then works at fewer points at once. Now it takes the three largest into three variables. The picture differs by 0.4 to 0.7 of 255.
- The materials are looked up once at the fitting size instead of with filtering at an angle. From the normal height a point covers 1.24 times as much ground one way as the other, which made every look two.
- The ground had one point for each metre, 1.1 to 1.2 million triangles. `GroundShape` leaves out what is flat to 5 cm (10 cm where the sea never ends), which leaves 220,000 to 300,000. How the ground leans now comes from a picture (`Landscape.FormPicture`), so the light stays the same. The triangles lie a little too low and the sea ends where the picture of the heights says; they stand above the real ground less often than before.
- The 6,200 smallest shrubs of Wadden Sea had 546 triangles each and are a few points wide. They kept every fourth leaf, twice as large (now they have a shape of their own: [nature.md](nature.md)). The fullest view there went from 1,150,000 to 564,000 triangles.

## A map of 2 km

Measured on December 25, 2026 without a graphics card, on four processors, with the plain map of 1024 x 1024 cells (`--map=practice-eight`) beside Wadden Sea:

| What | Wadden Sea | 2 km |
| --- | --- | --- |
| Start of a match with bases | 4.6 s | 30 s |
| Memory of the whole program, software graphics included | 2.6 GB | 3.2 GB |
| Fog, 60 units drive in 60 places, each frame | 0.2 ms | 2.3 ms |
| The land of the minimap, four times a second | 2.6 ms | 1.8 ms |
| Tracks of 300 tanks, each tick | 5 ms | 11 ms |

The fog and the tracks only work on what changes now. That helps small maps too: at 16 times the usual speed this computer plays about four times as many ticks in the same time as before. The start of a match on 2 km was measured again on the same day, with four teams and before the first picture: 11.6 s in a Debug build, of which 7.3 s are the rules (`new Match`: the map works out where everybody can drive) and 2.3 s the land, and 8.2 s with an optimised one, as players get it. The first two pictures then take some 10 s more without a graphics card, because the shaders are made then.

Until December 28 a match on a map for eight took 4 to 8 s to load. What it takes since then:

### From START to the first picture

**Memory on the way to another map, December 31, 2026.** Great Delta after Salt Coast asked for 1,395 to 1,447 MB, and 1,250 is the limit. The plan of the richer land (189 MB) and the waves (107 MB) had made lists again and again. Each part of the loading says now how much it asks for (`LoadClock.cs`, `--loads`). The plan keeps one byte for each cell and shares its lists, and the waves write into the memory of the step before: 94 and 85 MB, 1,195 MB in all. The plans of all 13 maps are the same as before (`--landmap=FOLDER` prints a fingerprint of each). The objects of the engine were over their limit of 9,000 too (11,269), because each of some two thousand groups of fences and bales was a node. `LandView.cs` gives them to the renderer itself: 8,391. The time is the same within what two runs differ, 5.4 to 6.0 s for Great Delta on a machine of the cloud.

December 28, 2026, in the cloud: four processors, no graphics card, an optimised build, both versions in turn on the same machine. "World" is from START to the moment when the world of the match stands, before the first picture. How it works and how to measure it: [quick.md](quick.md).

| What | World, before | Now | Memory of the program, most, before | Now |
| --- | --- | --- | --- | --- |
| The first match of the program, Salt Coast, chosen 7 s before START | 7.7 s | 3.4 s | 3.5 GB | 3.1 GB |
| After it another map, Great Delta, chosen 7 s before | 5.3 s | 1.8 s | 4.1 GB | 3.7 GB |
| The same, chosen at the moment of START | 5.3 s | 3.1 s | | |
| The same map again | 4.2 s | 1.2 s | | |

With the giants, the destruction and all new models that came in after it, measured once more: Salt Coast 3.4 s, Great Delta 1.7 s, the same again 1.2 s, and Amber Estuary, the newest map for eight, 1.5 s.

Before, nothing of the rules was prepared in the menu, so there it made no difference when the map was chosen. The memory is that of the programs with all their matches in the row, software graphics included. Each number is from one run.

Where the time was, and what became of it:

| Step | Before | Now |
| --- | --- | --- |
| Working out the land of Great Delta for the rules, alone | 2.1 s for every match | 0.5 s once, in the menu, and 0.05 s for a copy. 1.2 s of it were the bridges: each asked every cell of the map whether it lies under it |
| The same for Salt Coast | 1.6 s | 1.0 to 1.2 s once, and 0.05 s for a copy |
| Models of units and buildings, the first time | 1.0 s | 0.15 s, and the rest while the menu is open |
| Triangles and pictures of the ground | 0.5 to 0.8 s | 0.25 s, the same map again 0.02 s |
| The rest of the world: minimap, fog, panels | 1.1 s | 0.2 s for another map, 0.8 s in the first match |

All maps, both kinds of match and three speeds of the sea, 78 in all, have the same land in every field as before, and those that were played (52) the same fingerprint after 300 ticks.

The computers of a race measure the way from everywhere to every vent (`Roads`), some 60 times on a map for eight. They put the cells into lists by distance, which is many times faster than a sorted queue, with the same result. A list now holds all distances of one shortest step (2 m) and not of one millimetre, what a step costs and where it is allowed is worked out once for all vents, and the vents are measured side by side. The distances are the same on all maps that were compared (10 maps, two speeds of the sea):

| Ways to all vents, alone, best of three | Before | Now |
| --- | --- | --- |
| Salt Coast | 2.5 s | 0.4 to 0.7 s |
| Great Delta | 2.5 s | 0.6 to 0.7 s |
| Practice for eight | 4.4 s | 0.8 s |

The rules of a race on such a map take 220 to 240 MB, those of a match with bases 110 to 120 MB, before and now.

The rules on this map (December 25, 2026, one processor):

| What | Before | Now |
| --- | --- | --- |
| Map | 4.2 to 4.9 s | 0.8 to 1.4 s |
| Match with eight bases, map included | 4.3 s | 0.8 to 0.9 s |
| Whether a building cuts the ground, worst | 154 ms | 3 ms |
| 30 units sent across the map: all on their way | | 1.2 to 1.6 s for tanks |

**Ways** (`PathFinder.Far.cs`, `Blocks.cs`): first over blocks of 16 x 16 cells with the tide, then cell by cell beside that way. Whoever follows another unit of his group looks only beside its way. When the quick search is not sure, a second one looks at all cells with what is left of the time, and the unit changes to the better way (`World.LookAgain`). Against a search over all cells (`ways 40 1000 map="Practice for eight"`) no way was missed; the quick ones arrive 0.5 to 4.5% later on average. The worst are mostly 10 to 25% later, and about one in 300 up to 100%, where the tide just closes the way. A search that is under way begins again when the ground changes, but only when it changes for who moves like that (`Blocks.VersionFor`): a house on land is nothing to a ship.

**The computers** note once for each round of thinking which enemies they know (`Builder.LookAround`), and on a map for many they do not all think in the same tick. Eight of them on Medium, 20 minutes with bases: 0.7 ms a tick on average, 99% below 2.9 ms, the worst 59 ms (before: 1.2, 17.6 and 154 ms). Since computers finish what they begin, on Salt Coast, both measured on one slower machine: 0.53 ms on average (before 0.72), 99% below 2.0 ms (before 2.3), and the worst as before, 88 to 95 ms.

## The full test

`tools/test_all.sh`, December 28, 2026, in the cloud, four processors, 16 GB of which one group of programs may take 14. How it works now: [quick.md](quick.md#the-full-test).

| What | Before | Now |
| --- | --- | --- |
| All of it | 67 minutes | 25.5 minutes |
| The rules | 14.5 minutes, alone on the machine | 14 minutes beside other parts, 10.5 alone |
| The three language parts | 26 minutes, two at a time | 5.5 to 7.5 minutes each, beside the rules |

The time before is the sum of two runs on the same machine: the first ended after 6 of 13 groups, and the second did the others.

| Step | Measured | Before | Now |
| --- | --- | --- | --- |
| Draw one picture in a hundred, and one tick of the rules for each | Part `orders`, and the longest of the others, `saves`, each beside three or four more | 71 s and 254 s | 19 s and 94 s |
| Names of the keys asked once for a language, and not for every text | The end of each language | 37 s | 0.4 s |
| Photographs packed quickly | Each | 0.3 s | 0.06 s |
| Lands of the maps kept for the tests of the rules, the ways to the vents, a smaller nursery for the collector | 114 tests of the rules on large maps | 3 min 23 s | 2 min 35 s |
| The game built with optimisation, as players get it (not yet in the 25.5 minutes above) | Work of six parts of the self-test | 361 s | 274 s |
| A queue instead of groups | Nobody waits for the slowest of a group any more | | |

**Why a language part took 5.4 GB.** Nothing leaks: after each language it comes back to the same. It plays on four maps in turn and opens 82 pages. At its most there were 1.5 GB of the C# program, two thirds of that already free but not given back, 1.1 GB of textures, which lie in the memory of the program only because there is no graphics card, 0.6 GB of the engine and 0.2 GB of triangles. Parts of the test now make the collector give memory back sooner (`DOTNET_GCConserveMemory`): 3.6 to 3.8 GB.

**What did not help:** a hard limit of 3 GB for the rules, with which nine tests had no memory left.

**What is left** is work: about 39 minutes of one processor for the rules, 20 for the languages, 32 for all other parts. The processors are busy nearly all the time, so another arrangement would gain little. In the rules it is real matches, spread over many tests; the search for ways is the largest single piece, about a sixth.

## The budget

`godot --headless --fixed-fps 60 --path game -- --budget --battle` counts what the graphics card is asked for and fails when it is too much. It takes 20 seconds, needs no graphics card, and is part of `tools/selftest.sh`. The limits are in `game/Budget.cs`. It also fails when there is a distance at which neither the near nor the far shape of a wall, rock or house is drawn: both need the same `CustomAabb`, because the engine measures to its middle.

| What | Limit | Now | If it fails |
| --- | --- | --- | --- |
| Looks into pictures for one point of the ground as a battle shows it ([ground.md](ground.md)), every branch taken | 26 | 23 |
| The same worked out for each point: simple renderer, a camera under water | 46 | 46 | Put two pictures into the channels of one, or look only where it can be seen |
| The same for the sea | 32 | 32 | |
| Units and buildings | 9 | 8 | |
| Any other shader | 12 | | |
| Lists in a shader, `textureGrad` | none | none | Use single variables; `textureLod` with the size worked out once |
| Triangles of the ground of a map. On a map larger than 640 m the ground may be up to 6 times less exact to get there, see `GroundShape.Fit` | 330,000 | up to 298,000 | Smooth away small bumps in the map file, or allow more error in `GroundShape.Allowed` where nobody sees it |
| The coarser ground that throws the shadows | 120,000 | up to 103,000 | |
| Triangles of plants, rocks and houses in the fullest view | 650,000 | up to 558,000, Strait of Malacca | A coarser last level for the model, or fewer of them |
| Triangles of one unit or building from near | 37,000 | up to 36,129, Halberd | Leave out what nobody sees |
| The same from far, when hundreds are on the screen | 1,800 | up to 1,757, the Codebreaker | `with m.only(0, 2)` in its script in `tools/models` |

**A night** costs the ground, the sea, units and houses one look more, into the picture of all lights (384 to 896 points a side, one drawing with up to 1,500 lights). By day neither the picture nor the look is there. Nobody has measured on a real graphics card yet what it costs.

These limits keep things from getting worse. They do not say how many ms something takes; only the speed test on a real computer does. The table with the ms for each part follows from the first report.

**Life in the world** (December 28, 2026, [life.md](life.md)), Storm Coast with bases after 4.5 minutes from the normal height, over two villages: 2,013,530 triangles in 2,026 calls with it and 1,985,618 in 1,954 without it, shadows included. That is 1.4% and 3.7% more. The rules pay nothing. Where nobody is in view it takes 0.13 to 0.22 ms for a picture (Amber Estuary and Great Delta, no graphics card, two at once). The plan of a map takes 1.0 to 2.2 s once, beside the loading (four at once). A model of a living thing may have 1,800 triangles from near and 420 from far; the budget counts them. Not measured on a real graphics card yet. A later look at the same map after 4.2 minutes, without bases, with boats leaving at Flood and a village that hides: 409,977 triangles in 1,892 calls with it and 399,415 in 1,859 without it. In a match with bases of about seven minutes, with nobody in view, it took 0.1 to 0.5 ms. The first picture of a match costs some tens of ms once, for models and places. Not measured on a real graphics card. While a match loads, the plan asks for 13 MB on Great Delta, and asked for 83 MB before it used its working memory again.

Smoke of chimneys only comes while fewer than a third of the 1,400 puffs are in use, so it takes nothing away from a battle.

## The sea and the sky

What they cost now stands in the first table. From the work of December 28 ([sea-sky.md](sea-sky.md)):

- The ground under more than 3.3 m of water is not worked out: the sea is opaque there. One look finds that out.
- The small waves end 520 m from the camera. Rills are only looked up at the edge of the sea, torn foam only in a storm. Gulls are only moved near the view.
- Pieces of spray whose crest is not there have no size.
- Water on Simple leaves out the rills, the lace, the clouds in the water and all their shadows. The setting Effects thins out the spray.

## Shots and hits

December 28, 2026: the battle of the speed test, 300 units on Wadden Sea, 24 seconds long, without a picture (`--headless`), both versions in turns, two times each, with the final look. "Layers" is how often all that is transparent would cover the whole picture if it were all in view.

| | Before | After |
| --- | --- | --- |
| Lists for the graphics card | 1 | 2, one drawing each |
| Puffs, streaks and rings alive | 602 to 883 | 597 to 1,052 |
| Most of them | 1,400; what came later was left out | 4,800; the oldest makes place |
| Layers over the picture | 0.10 to 0.15, 0.12 to 0.13 on average | 0.11 to 0.20, 0.14 to 0.15 on average |
| A whole picture of the game, without the graphics card | 3.9 to 4.1 ms on average | 3.7 ms on average |
| Who moves them | the game, each one in each picture | the graphics card. The game writes each one once |
| Looks of the shader into pictures | 2 for one point | 1 for one point in each way through it; the budget counts 5 of 12 with all ways |

400 hits of heavy rockets in one moment cost 6 to 8 ms, once. What nobody sees is not drawn, so battles elsewhere cost nothing here. **Not measured:** the time of a real graphics card.

`--speedtest --heavy --headless` with `--fixed-fps 30` measures it again in 15 seconds.

## Trees, bushes and grass

From near a view has up to twice the triangles that it had before the work of December 28 ([nature.md](nature.md)), about 1.4 to 1.5 million, because crowns have single leaves and the ground has grass. From the usual height it is a quarter more at most. A leaf covers few points and is never see-through. Loading takes as long as before and the most memory is the same: plants are put together in the menu with their map, and the files are read straight into the lists for the graphics card.

## Large armies

An army has no limit. A match with bases has room for 4,000 units and buildings of all players together (`Match.MostThings`); there the factories wait and say so, and nothing is paid. The lists for the graphics card grow by themselves: see `game/Crowds.cs`. Time of the rules for one tick on the computer of the development, of 50 ms that it may take (December 2026):

| | average | 99% under | worst |
| --- | --- | --- | --- |
| `crowd` 600, 3 minutes | 2.1 ms | 13 ms | 27 ms |
| `crowd` 1000, 3 minutes | 3.7 ms | 12 ms | 39 ms |
| `war` 600, 1 minute | 3.6 ms | 12 ms | 47 ms |
| `war` 1000, 1 minute | 5.7 ms | 15 ms | 83 ms |

With 1,300 units on the screen and all of them chosen, the game itself needs about 25 ms for a frame that also plays a tick: 9 to take over the tick, 7 to place the units, 4 for the small map, 2 for the bars and 3 for the panels. No real graphics card has shown that many yet. A slow tick does not hold up the picture at normal speed; at 16x the match then runs slower than asked.

## The rules, December 28, 2026

A tick has 50 ms, and the pictures need some of them. The heaviest match we know is six rich Admirals, everybody for himself, on the map for eight (`ticks` of `src/SpeedTest`). One program alone on a machine of the cloud, the same match with the same end before and after:

| Mean of a tick in the worst half minute | Before | Now |
| --- | --- | --- |
| Seed 5, 14 minutes | 21.1 ms | 14.5 ms |
| Seed 3, 25 minutes | 30.3 ms | 16.9 ms |

**What took so long, and what became of it.** Nothing of it changes a match: 48 matches of every kind (`prints`) end with the same fingerprints.

- **Ships without a quick way.** When the first look over the blocks gives no way, the distance of the whole map to the goal is measured. In the worst half minutes this happened 2.4 times in each tick, at 5 ms. Half of them only wanted to know whether there is a way at all: that is known for each part of the map now (`Blocks.Joins`). And a ship is as quick at every tide, so what was measured for one is right for all with the same goal and speed until somebody builds (`Blocks.Known`).
- **Ways** keep what belongs together in one place: the time, the way back and the marks of a cell, and for a part of a block when the sea closes it and how quick one is there. (`PathFinder`, `Map.Shores.cs`)
- **Sight.** A view goes out from the eye branch by branch. Where one is closed all behind it is left out at once (`Sightlines.Tree`).
- **The commander** plays no plan twice while he thinks, asks eight groups at once who is near, and does not ask for the sea where it never comes (`Forecast`, `Bot.Foresee`).
- **Roots** need two divisions and not up to 31 steps (`Numbers.Sqrt`).
- **What follows from the land alone** is worked out once for all matches on it (`Map.Once`): the ways to the vents, of trucks, to harbours and places. A slow and a very slow sea have the same land as the normal one.

**December 30, 2026: who searched for nothing.** Eight Admirals, nine minutes, four coasts with a moving sea, one seed each, alone on the machine. These matches change, so a part of the difference is luck.

| Mean of a tick | Before | Now |
| --- | --- | --- |
| Earned money, four coasts together | 1.74 ms | 1.22 ms |
| Of these Great Delta alone | 3.12 ms | 1.36 ms |
| Money without end, four coasts together | 5.80 ms | 5.14 ms |
| The worst half minute of all eight | 13.7 ms | 8.6 ms |

- **A place under a wall of one's own side.** A gold truck had its place at the gold there. Nobody gets to it, so it looked over the whole map, a million cells, and was sent out again, 18 times in one match. Now it stops beside, as with a house (`World.GoBeside`).
- **A ship aground** measured the whole map before it was told that it cannot move. That is known at once now (`PathFinder.Begin`).
- **The long second search** began again whenever somebody built anything. Now it goes on, and only the way that it has found is looked at in the end (`PathFinder.CanDrive`).
- With the sea standing still, as at low water, none of this happens and nothing is won: four matches there have the same fingerprints before and after.
- **What the front costs** ([veteran.md](veteran.md)): 5.6 ms a tick and not 5.2 in four rich matches of eleven minutes at low water, with 1 % more units. 0.2 ms of it are the looks for a lane beside the way; they ask less now, and give the same lanes (0.05 ms won). To look every eighth tick and not every fourth would win a little more and change matches: not done.
- **Sight, December 30, with the same matches.** An army that goes side by side steps on more places, so fewer could take over the view of the one before them: four of five were made anew. Now eight times as many views are kept (about 27 MB). Smoke anywhere made every eye on the map look again; now only those do whose view reaches it. And what all see together who have not moved for two seconds is kept, so it is put together only for the others. The first two bring sight from 1.44 to 1.29 ms a tick (four rich matches at low water), the third wins another 0.08. Together that is a little more than half of what the front costs. The test `Smoke_far_away_or_near_never_leaves_an_old_view` compares each kept view with a new one.
- **Single ticks of 70 to 300 ms in `ticks`** (December 30) are not in the game: 150 and 300 ms at the ticks 0 and 20 were translating the program, and 70 to 100 ms later were the collector of memory, which the game sets to small pieces. `ticks` does both as the game now, and names each tick of more than 40 ms (`over=40`) with its parts. The match that showed 294, 183, 99 and 72 ms has none over 36 now, with the same fingerprint. What the game itself does is in [smooth.md](smooth.md#no-stutters).
- **Looks for a lane every eighth tick and not every fourth** were tried: 435 fights won and 429 lost, but at most 1 % of a tick to win. It stays at four.

**How to change something here:** `prints` before and after, and compare the lists. `ticks` alone on the machine, because the times of a cloud machine differ by half from one minute to the next.

## What version 0.33 costs

January 1, 2027, in the cloud, without a graphics card. Version 0.32 and the joined 0.33 in turns on one machine, six times each (`--weigh=town,fight,stormnight --headless --fixed-fps 60`), and four times each with `--parts`.

| Work of the processor for one picture, the middle | 0.32 | 0.33 |
| --- | --- | --- |
| A base | 2.46 ms | 2.21 ms |
| Battle of 220 | 2.28 ms | 2.42 ms |
| The same in a storm at night | 2.05 ms | 2.48 ms |
| Heavy battle (`--speedtest --heavy --headless`), all of the picture | 8.79 ms | 9.21 ms |

- **The base did not get quicker.** Its average is the same (2.52 and 2.49 ms), and runs differ by more than that.
- **Where it goes:** units 0.10 to 0.17 ms (weight, springs, feet that stand), at night 0.22 ms for effects. Of these 0.12 ms are the lamps of machines, and the beams in the air next to nothing.
- **Tried and thrown away:** to look up ring, turn and colours once for a machine and not for each lamp. Four runs each in turns showed no gain that one could tell from chance.
- **For the next version:** 0.3 to 0.4 ms more in each version would be too much in the long run. What comes next should bring some back. Version 0.34 did: [lighter.md](lighter.md).

## What version 0.34 costs

January 1, 2027, in the cloud, without a graphics card. Version 0.33 and the joined 0.34 side by side, started in the same moment, each with the settings of its own `tools/play.sh` (`--weigh=town,fight,stormnight,war` on Wadden Sea six times, `--weigh=late` on Great Delta three times, `--headless --fixed-fps 60 --parts`). Each number is the middle of the runs.

| Work of the processor for one picture | The middle, 0.33 → 0.34 | The slowest 1 of 100 | The longest of all |
| --- | --- | --- | --- |
| A base | 1.61 → 0.90 ms | 3.8 → 2.7 ms | 41.9 → 6.5 ms |
| Battle of 220 | 2.09 → 1.98 ms | 6.6 → 5.7 ms | 11.1 → 10.9 ms |
| The same in a storm at night | 2.24 → 2.18 ms | 6.9 → 4.4 ms | 13.3 → 8.7 ms |
| Battle of 800 | 3.29 → 3.39 ms | 8.1 → 5.6 ms | 11.5 → 9.3 ms |
| Late game of eight, Great Delta | 3.19 → 2.24 ms | 7.4 → 4.7 ms | 23.1 → 7.6 ms |

- **Less than [lighter.md](lighter.md) says for battles.** That was measured before people, land and clear battles were joined. Units ask for 0.04 ms more in the battle of 220 and 0.09 ms more in that of 800 than in 0.33, so what was saved there is used up. Which of the new things uses how much was not measured.
- **How one starts the game matters.** Started bare, without the settings of `tools/play.sh`, both versions are slower and stutter more. The game says so in its first lines.
- One of the six runs of 0.33 stopped early: the measuring tool played a tick while the game was still at the one before. Only the tool does that.

## What version 0.35 costs

January 1, 2027, in the cloud, without a graphics card, measured in the same way: 0.34 and 0.35 before the villages were joined, side by side, each started as `tools/play.sh` does.

| Work of the processor for one picture | The middle, 0.34 → 0.35 | The slowest 1 of 100 |
| --- | --- | --- |
| A base | 0.97 → 1.05 ms | 3.5 → 2.5 ms |
| Battle of 220 | 1.96 → 1.98 ms | 6.1 → 5.9 ms |
| The same in a storm at night | 2.27 → 2.20 ms | 5.3 → 5.5 ms |
| Battle of 800 | 3.30 → 3.35 ms | 8.5 → 9.1 ms |
| Late game of eight, Great Delta | 2.15 → 2.82 ms | 6.5 → 7.4 ms |

- **All of it is chance but the last row, and that is another match:** computers build main tanks now, so after 20 minutes other armies stand there and more burns. With the rules of 0.34 and the aircraft and repairs of 0.35 the same match costs 2.20 ms, against 2.21 ms in 0.34.
- **Villages** were measured apart: [villages.md](villages.md). At most 1.1 % more triangles in a view with a village.

## What version 0.36 costs

January 2, 2027, in the cloud, without a graphics card, measured in the same way: 0.35 and 0.36 before the last two parts were joined, side by side, each started as `tools/play.sh` does.

| Work of the processor for one picture | The middle, 0.35 → 0.36 | The slowest 1 of 100 |
| --- | --- | --- |
| A base | 1.06 → 1.04 ms | 3.7 → 2.3 ms |
| Battle of 220 | 1.94 → 1.79 ms | 5.2 → 5.6 ms |
| The same in a storm at night | 2.25 → 2.09 ms | 5.7 → 5.3 ms |
| Battle of 800 | 3.42 → 3.17 ms | 7.9 → 5.2 ms |
| Late game of eight, Great Delta | 3.06 → 3.02 ms | 5.1 → 5.0 ms |

- **Battles cost 7 to 8 % less**, and the slow pictures of the largest one are a third shorter: [lighter-two.md](lighter-two.md). The late game is the same, and the slowest pictures of the battle of 220 differ by chance.
- Walls and guns with their new shapes are in it: [strongholds.md](strongholds.md).

## What version 0.37 costs

January 2, 2027, in the cloud, without a graphics card, measured in the same way: the finished 0.36 and 0.37 side by side, each started as `tools/play.sh` does, both with the newly repaired library of the engine. The middle of four runs, three for the late game.

| Work of the processor for one picture | The middle, 0.36 → 0.37 | The slowest 1 of 100 |
| --- | --- | --- |
| A base | 1.02 → 0.98 ms | 3.0 → 2.9 ms |
| Battle of 220 | 1.84 → 1.71 ms | 5.5 → 5.6 ms |
| The same in a storm at night | 2.12 → 2.05 ms | 5.0 → 5.0 ms |
| Battle of 800 | 2.92 → 2.96 ms | 8.0 → 8.1 ms |
| Late game of eight, Great Delta | 2.78 → 2.48 ms | 7.0 → 7.2 ms |

- **The late game is a tenth lighter:** all three runs of 0.37 lie below all of 0.36. Which parts a damaged house has is looked up once and not in each picture.
- The other differences are smaller than those between two runs of the same version. So the nights of each coast, the heavy steps of giants, the signs of the big weapons and the new abilities cost the processor nothing that one can measure. What they cost a graphics card nobody has measured.
