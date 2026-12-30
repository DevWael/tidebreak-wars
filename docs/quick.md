# Quick to start

How a match gets from START to its first picture, what was done to make it short, and how to keep it so. The numbers are in [speed.md](speed.md#from-start-to-the-first-picture).

## Who does what, and when

| When | What | Code |
| --- | --- | --- |
| In the menu, as soon as a map is chosen | The land for the rules, the ground for the eye, its triangles, the picture for the minimap | `game/Ahead.cs`, `Want` |
| In the menu, with the land | What the land can do by itself ([wild.md](wild.md)): on Storm Coast that search was a third of the wait | `WildPlan.Of` |
| In the menu, once, after the first land | A match begins for nothing. The first one of the program is slower than all others, because tables are read and each piece of the program is used for the first time | `Ahead.TryOne` |
| In the menu, after the land | Who lives on the map: the way in passes the villages ([first-last.md](first-last.md)) | `LifeView.WorkOut` |
| In the menu, two files with each picture | The models and pictures of all units and buildings | `Ahead.LoadMore` |
| In the menu, a little with each picture | What has to be done with a model besides reading it: levels of detail, the parts of upgrades, the moves of soldiers, what breaks. Also the picture and the faces of the loading screen, so that it is there at once | `game/Ahead.Shapes.cs` |
| In the menu, once | The shaders: see below | `game/Ahead.Shaders.cs` |
| In the menu, once | The first save, for nothing: later ones are quick then | `Saves.WarmUp` |
| After START, beside the drawing | A copy of the land, the match on it | `Main.Build` |
| After START, with the drawing | The nodes of the world, and what goes to the graphics card | `Battle`, `Terrain`, `Hud` |

When the first button is CONTINUE, the menu prepares the map of that save. When the player takes another country, its models come too.

A new coast has to be drawn before anything else of it can be made ready. `game/CoastWork.cs` does that beside the menu, at most two at a time: for the set-up, for a replay in the list, for the challenge of the day. Until it is ready a `CoastSign` moves in the place of the picture. `Ahead` waits for it, and START draws only what is not drawn yet.

Nothing of what the menu does is needed. Who presses START at once waits for the step that is under way, and the rest is done then.

## Shaders

A graphics card wants every shader made ready for itself. The engine keeps what it has made in the folder of the player, but the first match after an installation has nothing of it, and a part is done each time the game starts. Behind the menu there is a picture of 16 x 16 points with a camera, a sun and a sky, and hidden in its world one thing after the other: a tank, a squad, a building, their broken pieces, and a small surface with each shader of the game. Nothing of it is drawn, but the engine makes its shaders ready on threads of its own. Then the little picture goes. `--cold` leaves it out.

- **A new shader** needs its name in `Files` of `game/Ahead.Shaders.cs`, or it stops the picture when it is seen for the first time.
- A shader whose text the program puts together (`new Shader { Code = ... }`) is made once and kept in a static field. A new one for each match is made ready for each match.
- Tests and tools do not do it: only a player starts the program without words of his own.
- When a match has begun the engine makes faster versions of its shaders for some seconds more. If the program ends just then, Godot 4.8 waits for ever. `Beside.Quit` therefore waits until that is done, behind a black picture.

**The anti-aliasing has to be the same.** Godot makes shaders ahead only for the anti-aliasing that stands in `project.godot`, 4x. With any other, each thing needed one or two more in the moment in which it was seen for the first time, whatever the menu had prepared: found in version 0.23.1, with a separate little project that hides a thing, waits, and shows it. Two for each solid thing and one for each that is clear, and none when both are the same. `Ahead.SameEdges` now tells the project what the player has chosen. Only the running program knows it, nothing is written to a file. When the player changes it in the pause menu, the engine makes those of all things that are there again on its own threads. `tools/shaders.sh` fails when it is not so; it needs a renderer, so it is no part of the headless test.

**For the releases:** Godot can translate the shaders while the game is built (export option "Shader Baker"), which is said to help most on a Mac. It does nothing with `--headless`, and `tools/release.sh` builds so. Shaders for a Mac can only be made on a Mac. Not tried yet.

## What stays, and what goes

- **The land** (`src/Rules/Map.Land.cs`) depends on the map and the speed of the sea alone. It is worked out once, and every match gets a copy in which it may change everything. The last land stays in memory. A race for vents at another speed than the normal one also needs the land of the normal tide, for its vents, so two of the same map stay (90 MB each on a large map). At a slow or very slow sea every cell closes at the same moments of the tide: that land is the normal one with another clock, takes no work and hardly any room. `LandTests` compares the copy with the original, field by field, and looks whether two matches share anything that can change.
- **The ground** (`Landscape`) of the last map stays, now with its triangles and pictures.
- **Models and pictures** of units, buildings and scenery stay once they were loaded.

A new field in `Map` needs a place in `Map(Map land)`. The test names it when it is missing.

## Measure it

`godot --path game -- --loads="Salt Coast;Great Delta;Great Delta"` starts one match after the other from the first screen, goes back after each, and prints how long each part took, whether it went on beside the drawing, and the memory. Without `--wait` the map is chosen at the moment of START, which is the worst case; with `--wait=7` it was chosen 7 s before. Build with `--no-incremental -p:Optimize=true`, as players get it; without the first option nothing changes that is built already.

- `"Storm Coast;save 10"` plays that match to minute 10, saves it and loads it. `"continue"` loads the newest save, as the first button does. `"quit"` ends the program from the menu.
- `--eight` is with eight sides that are chosen in the menu.
- `dotnet run -c Release --project src/SpeedTest -- begins` is the match alone, without the game.
- The numbers of shaders are those that a picture has to wait for.

Without a graphics card the first pictures take many seconds, because the processor makes the shaders and draws. That part says nothing about a real computer, so compare the line "the world of the battle".

## The watch

The part `loading` of the self-test counts work and not time: how often a land and a ground are made, how many files come from the disk, how much memory the program asks for on the way, and how many objects the engine makes. These are the same on a busy computer. If a limit is passed, `--loads` shows which part has grown.

## The full test

`tools/test_all.sh` builds, checks the documents and gives everything else to `tools/parts.py`: the rules, the sound, the graphics budget and all parts that `tools/selftest.sh` names. It keeps a queue and not groups. Whatever ends makes room for the next one at once, the longest begin first, and a part only begins when the memory has room for it. `tools/parts.txt` says what each part takes; copy `times.txt` of a run into it when much has changed. A new part needs an entry in `tools/selftest.sh` only. `AT_ONCE=3 tools/test_all.sh` runs no more than three side by side.

Without a graphics card a picture of a battle takes the processor longer than everything else. So the self-test:

- goes on by a fixed 1/20 s for each picture, which is one tick of the rules (`--fixed-fps 20`, from the script);
- draws one picture in a hundred, and every one that it photographs. `--every-picture` draws them all;
- writes its photographs with little packing (`game/QuickPng.cs`).

**The rules tests** (`tools/rules_test.sh`) are the longest part. A class of tests runs on one thread and the classes side by side, so:

- The longest classes begin first (`tests/Rules.Tests/Order.cs`). By chance the longest had been the last and ran alone for ten minutes. Whole missions are a class for each campaign (`MissionPlayTests.cs`).
- A match that several tests need is played once: see `Medium` there.
- A test that asks for "at least" stops when it has that, and one that adds up stops when nothing can change the answer any more.
- A fingerprint costs more than a tick. Not one for every tick.
- What a test looks for on the map is often dearer than its match. One helper went through the whole map for each cell of the map, and that was nine tenths of the tests of the national weapons. Look for it once (`Lazy`), or with `Today.Nearest`.
- The land of all maps stays in memory (`Lands.cs`). With ten it was worked out 804 times for 83 different ones.
- `<TieredCompilation>false</TieredCompilation>` in the project: whole missions take a third less, because each piece of the program is translated well at once.

**Write a test that does not depend on the clock:**

- Wait for what should happen, with `Until(() => ..., pictures)` or `Done(() => ...)`. `Until` also waits as long as so many pictures take on a screen, because a picture that is not drawn is over at once, and loading beside it is not.
- Never wait a number of pictures for something that another thread does. The start of a match is such a thing: `Done`, not `Until`.
- For the cost of something, count what it does (`WorkClock` for the time of the processor in one thread, the memory that was asked for, files, objects). `CheckCost` and `SelfTest.Loading.cs` show how.

## Decided on the way

- Only one map is prepared at a time, and only the last one that was chosen. Somebody who goes through the maps with the arrow keys does not start ten of them.
- The models are not freed between matches. The menu holds more memory for it, a match does not hold more than before.
- The save format did not change.
