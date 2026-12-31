# Buildings that are hit, burn and fall

How buildings, turrets, walls, houses of the land and bridges look when they are hit, when little of them is left, when they fall, and what stays. Only for the eye: no rule, save or fingerprint knows of it. Fire, smoke and pieces: [hits-units.md](hits-units.md). How things fall apart: [destruction.md](destruction.md). The brief: [next/hits.md](next/hits.md).

![Before and now](../design/shots/hits-buildings.jpg)

## What one sees

| | |
| --- | --- |
| **What hit it** | Each weapon leaves its own mark where it hit, until somebody repairs the building: a shell a hole with a pale rim, a rocket a larger one with soot, a beam a cut that glows for some seconds, lightning blue branches, fire a black patch with embers, cold a coat of ice that grows and thaws, bullets small holes |
| **Below 75 %** | A piece of the roof is gone. It lies beside the building, and a thin thread of smoke rises |
| **Below 50 %** | A bite out of roof and walls. One sees columns and floors inside, and it burns there |
| **Below 25 %** | More than half of the roof and the upper walls is gone, every second chimney has broken off, and it burns from end to end |
| **Repaired** | The same way back |
| **The fall** | The blow, a short breath in which it trembles, then storey after storey from the side of the blow. What burns inside shines out between the walls. Large buildings have a last blast half way down; that of a command building is the largest |
| **The ruin** | Some walls with their windows, corners, stumps of chimneys, bent columns, and a heap of rubble. What stands keeps its paint, what fell is black and grey. It burns for about a minute and lies there for 100 seconds |
| **Walls** | Three steps, then stones where the piece stood |
| **Houses of the land** | The same three states and a ruin of pale stone. A round tower in a castle now falls too: before, it was lost and went on standing |
| **Bridges** | Black and broken places on the roadway, fires, then it breaks and its pieces stick out of the water |

## How it works

1. **`CutFrame.cs`** makes what no model has: columns, beams, floors and the heap, from the shape of the roof. `CutModel` calls it when it cuts a building, beside the drawing. If a building has many triangles, there are fewer columns, so that no building in pieces has more than 16,000.
2. **`Collapse.Buildings.cs`** works out where each piece goes, beside the drawing too: `Wound` for the three states, `Fold` for the fall, `Remain` for what stands.
3. **`Battle.Ruins.cs`** decides when: the thresholds (`Worse`), how many buildings may stand with holes at once (10, 20 or 32, by the setting Effects), the smoke and fire in the holes, and all that belongs to the fall.
4. **`HitMarks.cs`** keeps the newest eight marks of 31 buildings in a small picture that `hit_marks.gdshaderinc` reads. Which row belongs to a building lies in the colour of its instance. The renderer for old computers has too few digits for that and shows no marks.
5. **`Breakage.cs`** paints the pieces: what is torn, what is inside, soot on what moved.

**To look at it:** `tools/ruins.py FOLDER [SCENE,SCENE]` draws the scenes of `tools/ruins.txt`, always the same ones. `tools/ruins.py sheet OUT.jpg BEFORE NOW` puts them side by side.

## What it costs

The battle of the speed test (`--speedtest --heavy --headless --fixed-fps 30`), 300 units, before and now in turns, three times each, December 31, 2026:

| | Before | Now |
| --- | --- | --- |
| A picture of the game, without the graphics card | 6.57 ms | 6.48 ms |
| Layers of transparency over the picture | 0.306 | 0.307 |
| Puffs that cover | 1,010 | 1,000 |
| Puffs that shine | 569 | 570 |

These differences are not larger than luck. Twelve large buildings that are hit in the same moment take at most 6.4 ms of a picture, and twelve that are lost at most 3.8 ms, the slowest of three runs (`PARTS=breaking tools/selftest.sh` says it). To cut a model takes 36 ms on average, beside the drawing.

On Low (`--quality=Low`, two runs each) a picture takes 6.86 ms instead of 6.75, and there are 0.319 layers instead of 0.304: not larger than luck either. All three states are there. If more than ten buildings are hit, the worst ones have the holes and the others only burn.

**Not measured:** the time of a real graphics card, and the picture of the renderer for old computers.

## The climb

A fresh judge in each round sees only the pictures and the questions, both versions without knowing which is new.

| Question | Round 0 | Round 1 | Round 2 | Round 3 | Round 4 | Round 5 |
| --- | --- | --- | --- | --- | --- | --- |
| Which one is hit, and by what | 3 | 5 → 6 | 5 → 6 | 5.5 → 6.5 | 6 → 6 | 6 → 6 |
| How hard | 3 | 5 → 6 | 6 → 6 | 5.5 → 6 | 6 → 6 | 6 → 6 |
| What is left, in three steps | 4 | 3 → 8 | 7 → 7 | 6.5 → 7 | 7 → 7 | 7 → 7 |
| Fire is fire, smoke is smoke | 4 | 4 → 6 | 4 → 6.5 | 6.5 → 7 | 7 → 7 | 7 → 7 |
| The loss is a moment | 6 | 5 → 6 | 6 → 5.5 | 5 → 7 | 6 → 7 | 7 → 6.5 |
| What stays | 4 | 4 → 7 | 4 → 5 | 4.5 → 5 | 5 → 6 | 6 → 6.5 |
| One can still read the scene | 5 | 4 → 6 | 5 → 6.5 | 6 → 6 | 6 → 5.5 | 5.5 → 6 |
| **Mean** | **4.1** | **4.3 → 6.4** | **5.3 → 6.1** | **5.6 → 6.4** | **6.1 → 6.4** | **6.4 → 6.4** |

Each judge is a new one with a scale of its own, so only the two numbers of one round can be compared. The new version was chosen in rounds 1 to 4. In round 5 the old one was chosen, narrowly: the ruin of the white hall looked as if it still stood. After that fewer walls stay standing again, and no judge has seen that last state. Round 3 was judged twice: in the first pictures the film of fire had not been imported, and fire was white blocks. In round 3 the scene of the weapons got other targets and in rounds 3 and 4 others were added or began at another second, so the sheets do not show the same moment everywhere.

**The goal was 8 in every question. It is not reached.** What the last judge still names, the heaviest first:

1. Ruins of the red side look alike from the usual height: dark and of small pieces.
2. In the middle of a great battle red tanks, wrecks and rubble have one tone.
3. Rocket, beam and shell leave marks that are too much alike from the usual height. Ice hides the wall under it.
4. A great fireball falls into several clouds.
5. The first step is weak on dark red roofs.
6. The gap in a wall does not say clearly that one can drive through.

Sheets: [round 0](../design/shots/hits-buildings-0.jpg), [1](../design/shots/hits-buildings-1.jpg), [2](../design/shots/hits-buildings-2.jpg), [3](../design/shots/hits-buildings-3.jpg), [4](../design/shots/hits-buildings-4.jpg), [5](../design/shots/hits-buildings-5.jpg) (5 is against round 0).
