# Quick to start

How a match gets from START to its first picture, what was done to make it short, and how to keep it so. The numbers are in [speed.md](speed.md#from-start-to-the-first-picture).

## Who does what, and when

| When | What | Code |
| --- | --- | --- |
| In the menu, as soon as a map is chosen | The land for the rules, the ground for the eye, its triangles, the picture for the minimap | `game/Ahead.cs`, `Want` |
| In the menu, after the land | Who lives on the map: the way in passes the villages ([first-last.md](first-last.md)) | `LifeView.WorkOut` |
| In the menu, two files with each picture | The models and pictures of all units and buildings | `Ahead.LoadMore` |
| In the menu, once | The first save, for nothing: later ones are quick then | `Saves.WarmUp` |
| After START, beside the drawing | A copy of the land, the match on it | `Main.Build` |
| After START, with the drawing | The nodes of the world, and what goes to the graphics card | `Battle`, `Terrain`, `Hud` |

A new coast has to be drawn before anything else of it can be made ready. `game/CoastWork.cs` does that beside the menu, at most two at a time: for the set-up, for a replay in the list, for the challenge of the day. Until it is ready a `CoastSign` moves in the place of the picture. `Ahead` waits for it, and START draws only what is not drawn yet.

Nothing of what the menu does is needed. Who presses START at once waits for the step that is under way, and the rest is done then.

## What stays, and what goes

- **The land** (`src/Rules/Map.Land.cs`) depends on the map and the speed of the sea alone. It is worked out once, and every match gets a copy in which it may change everything. The last land stays in memory. A race for vents at another speed than the normal one also needs the land of the normal tide, for its vents, so two of the same map stay (90 MB each on a large map). At a slow or very slow sea every cell closes at the same moments of the tide: that land is the normal one with another clock, takes no work and hardly any room. `LandTests` compares the copy with the original, field by field, and looks whether two matches share anything that can change.
- **The ground** (`Landscape`) of the last map stays, now with its triangles and pictures.
- **Models and pictures** of units, buildings and scenery stay once they were loaded.

A new field in `Map` needs a place in `Map(Map land)`. The test names it when it is missing.

## Measure it

`godot --path game -- --loads="Salt Coast;Great Delta;Great Delta"` starts one match after the other from the first screen, goes back after each, and prints how long each part took, whether it went on beside the drawing, and the memory. Without `--wait` the map is chosen at the moment of START, which is the worst case; with `--wait=7` it was chosen 7 s before. Build with `--no-incremental -p:Optimize=true`, as players get it; without the first option nothing changes that is built already.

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
