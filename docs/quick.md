# Quick to start

How a match gets from START to its first picture, what was done to make it short, and how to keep it so. The numbers are in [speed.md](speed.md#from-start-to-the-first-picture).

## Who does what, and when

| When | What | Code |
| --- | --- | --- |
| In the menu, as soon as a map is chosen | The land for the rules, the ground for the eye, its triangles, the picture for the minimap | `game/Ahead.cs`, `Want` |
| In the menu, two files with each picture | The models and pictures of all units and buildings | `Ahead.LoadMore` |
| In the menu, once | The first save, for nothing: later ones are quick then | `Saves.WarmUp` |
| After START, beside the drawing | A copy of the land, the match on it | `Main.Build` |
| After START, with the drawing | The nodes of the world, and what goes to the graphics card | `Battle`, `Terrain`, `Hud` |

Nothing of what the menu does is needed. Who presses START at once waits for the step that is under way, and the rest is done then.

## What stays, and what goes

- **The land** (`src/Rules/Map.Land.cs`) depends on the map and the speed of the sea alone. It is worked out once, and every match gets a copy in which it may change everything. The last land stays in memory. `LandTests` compares the copy with the original, field by field, and looks whether two matches share anything that can change.
- **The ground** (`Landscape`) of the last map stays, now with its triangles and pictures.
- **Models and pictures** of units, buildings and scenery stay once they were loaded.

A new field in `Map` needs a place in `Map(Map land)`. The test names it when it is missing.

## Measure it

`godot --path game -- --loads="Salt Coast;Great Delta;Great Delta"` starts one match after the other from the first screen, goes back after each, and prints how long each part took, whether it went on beside the drawing, and the memory. Without `--wait` the map is chosen at the moment of START, which is the worst case; with `--wait=7` it was chosen 7 s before. Build with `-p:Optimize=true`, as players get it.

Without a graphics card the first pictures take many seconds, because the processor makes the shaders and draws. That part says nothing about a real computer, so compare the line "the world of the battle".

## The watch

The part `loading` of the self-test counts work and not time: how often a land and a ground are made, how many files come from the disk, how much memory the program asks for on the way, and how many objects the engine makes. These are the same on a busy computer. If a limit is passed, `--loads` shows which part has grown.

## Decided on the way

- Only one map is prepared at a time, and only the last one that was chosen. Somebody who goes through the maps with the arrow keys does not start ten of them.
- The models are not freed between matches. The menu holds more memory for it, a match does not hold more than before.
- The save format did not change.
