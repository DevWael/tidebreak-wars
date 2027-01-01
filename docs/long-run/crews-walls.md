# Walls with a reason, and weapons that show their load

Raw notes of the part of [next/crews.md](../next/crews.md) that is not about people: point 2 (smooth, empty faces) and point 3 (what 0.33 left weak). Only for the eye. All of it is in the models and their shader: no new drawings, no texts.

![Skyguard Battery and Oil Rig, before and now](crews-walls-first.jpg)

![The Ash Mast loaded to a tenth, half and nine tenths](crews-walls-load.jpg)

## What changed

| Piece | Larger shapes | From near | Moves |
| --- | --- | --- | --- |
| **Skyguard Battery** | A lid that stands open over each launcher, frames around the boxes, the eye of the gunner and a cooler with two pipes between them, spare missiles at the wall, two whips | Doors with hinges, slats, bolts, cables, the axle with its cap, four burnt mouths at the back; ribs and struts of the dish | as before |
| **Oil Rig** | A cabin of two floors with a stair and a mast, a crane with a crate on its hook, a boat to get away, a balcony high in the derrick, a lattice arm for the flame, a landing for boats below | Ladder in a cage, valves, pipes for the drill, drums, rails, windows, rust and tar where it runs | The flame licks and leans, with thin dark smoke; ropes go with the house of the drillers |
| **Ash Mast** | Eight bowls of fire around the mouth, two stacks of brick, a gallery with a stair, rock with ledges in place of a smooth pipe | Slots in the ribs, pipes, rivets, slag, barrels, crates | See below |
| **High Dam Sluice** | A bridge with two winches over the gate, screws that pull it up, courses of blocks, pillars, lamps along the crown | Beams and the old sign for water on the gate, windows and pipes at the back, a small boat on the lake | White runs down the falls, lines of foam go out from a white foot, more spray |
| **Thousand Wings** | Two towers that catch the wind, a rail with a drone on it, a mast with a small house | Posts, belts, ends of beams and fields of tiles on every cell, ladders | as before |
| **Orbital Uplink** (its weapon is the Orbital Hammer: one and the same wish) | Twelve horns on the edge of the bowl, ribs below it, shields on the fins | A walk with a rail, balls of cold gas, boxes for the current, ladder, cables on the arms, joints of the plates | as before |
| **Submarine Pen** (its weapon is the Strike Submarine) | A crane, a bridge to the boat, pillars and a great fan on the white wall behind | The boat: plates, hatch, holes in a row, a line of weed and one of paint, steps, windows, more masts, ropes to the quay. The quays: nets, drums of cable, barrels, pipes | as before |
| **Crystal Spire** | none | none | The wave of light is much stronger, with dark salt before and behind it |
| **Ricochet** | Tanks below the wings, fences on them, a mast with a radar | Joints, rivets, hinges, a grip to walk on, round windows, a rail and the anchor at the bow, rafts, whips | Each wing in the water throws up a sheet behind itself, and the small ones at the bow too |
| **Lenj boat** | An arch with lamps and a radar, old tyres on its sides, a whip | Cans, a net with floats, a rope, an anchor, weed at the line of the water | as before |

## How one sees how far the Ash Mast is loaded

Three things, all ruled by the load (`lives == 8` in `game/building_life.gdshaderinc`), so they cost no picture and no drawing:

1. Fire climbs in the cracks of the rock and in the slots of the eight ribs, from foot to top. What it has not reached is black. Before, all cracks glowed all the time.
2. Eight bowls around the mouth: one is lit with each eighth, first the two in front, then to the back on both sides. This is what one counts from 205 m.
3. The mouth is a dark crust that tears open, and the column of ash (`Breath.Ash`) gets more, larger and faster.

It tells nothing new: the countdown of every player stands beside the clock for all.

## Decided

- **Hand-made, not `furnish.py`,** for Ash Mast, High Dam and Oil Rig: a judge had not preferred their automatic dressing. They are `m.told = m.stood = True` now, with less of the broad dirt (`m.clean`).
- **Pictures stay at 1024.** With 2048 the Ash Mast and the dam alone cost 15 MB more, and the picture that all walls share gives the fine grain anyway.
- **The two stacks of the Ash Mast** stand on corners of its ground that were empty. Lids of the Skyguard are in the colour of the side on both sides, or from above there would be less of it than before.
- **No lump of foam in the middle of a fall:** they looked like balls.
- **Glazed tiles count as dull,** or whole fields of them turn white in the mirror of the sky.

## What it costs

| | Before | Now |
| --- | --- | --- |
| Download of the nine models as the game packs them (`tools/blender/growth.py`) | 36.8 MB | 44.3 MB (+ 7.6) |
| Looks of `building.gdshader` | 26 | 26, `BUDGET PASS` |
| Drawings | | the same: everything is in the same meshes |
| Triangles from near / from 205 m: Skyguard | 2,385 / 580 | 6,573 / 932 |
| Oil Rig | 2,270 / 649 | 11,073 / 1,010 |
| Ash Mast | 2,154 / 888 | 11,460 / 1,692 (1,800 are allowed) |
| High Dam | 3,162 / 1,230 | 8,463 / 1,737 |
| Thousand Wings | 3,958 / 1,636 | 13,924 / 1,662 |
| Orbital Uplink | 4,320 / 797 | 8,942 / 1,224 |
| Submarine Pen | 5,223 / 1,455 | 14,585 / 1,568 |
| Ricochet | 2,309 / 868 | 3,275 / 868 |
| Lenj boat | 988 / 60 | 2,636 / 84 |

The ash, the spray and the smoke of the flame are single puffs as before, up to 300 m away and not with Effects on Low. At full load the Ash Mast gives 7 puffs and 16 embers in a second.

