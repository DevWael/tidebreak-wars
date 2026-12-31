# Buildings that hold a look from near

What walls, roofs and yards of buildings and defences are made of, what rain and work have done to them, and what stands at their feet. Only for the eye. The brief: [next/building-skins.md](next/building-skins.md). Vehicles: [next/vehicle-skins.md](next/vehicle-skins.md). How buildings rise, work and glow: [working-buildings.md](working-buildings.md). How they are hit and fall: [hits-buildings.md](hits-buildings.md).

![Six buildings before and now: from the front, from behind and from 205 m](long-run/building-skins.jpg)

## What one sees

| | |
| --- | --- |
| **The two main buildings** | Harbour Command: a glass front with the hall of the staff behind it, a gallery around the tower, a mast with dishes, beams of steel, a stair outside, a dome of riveted plates. Command Bastion: red brick with courses of stone, windows deep in arches of stone, stones below the parapets, a balcony over the gate, chains, steam pipes as thick as a man |
| **Materials** | Bricks with mortar, no two of one colour, some walls mended with newer ones; concrete with the lines of its boards; smooth cast walls with fine cracks; rough stone; tiles; felt on flat roofs; corrugated iron with rust; steel, wood and glass |
| **The two unions** | NATO: light cast walls, glass, painted plates. The Soviet Union: brick, raw concrete, cast iron, soot |
| **Time and work** | Rain below edges and sills, rust below bolts, soot at chimneys and fires, tyre marks at gates, oil, damp and green at the foot of walls and on the north side, weed and a line of salt on what stands in the sea |
| **The feet** | Barrels on pallets, crates, cable drums, benches, a bicycle, flower pots, a dog's kennel with its bowl, drains, pipes that go into the ground |
| **On walls and roofs** | Doors with a lamp, downpipes, ladders, coolers that drip, boxes for the current, aerials, dishes |
| **Countries** | A plate with the habit of the country hangs at the front: the same picture that its vehicles wear |
| **From 205 m** | As calm as before. Nothing of the fine relief is left there, so nothing can crawl |

## How it works

1. **One picture for all buildings:** `game/assets/buildings/walls.webp`, made by `tools/blender/walls.py` in 20 seconds. 4 x 3 squares of 4.8 m that repeat: eight for walls, roofs and yards, and the four of the machines once more. So a point of a building needs one look, whatever it is made of.
2. **`UV2.y` says what a face is made of,** as on vehicles. 8 to 12 are walls and roofs: `HOUSE` in `tools/blender/weathered.py`. What looks up takes another square than what stands: brick becomes tiles, corrugated iron becomes felt, stone becomes slabs. `game/building_skin.gdshaderinc` reads it.
3. **Every material shines in its own way:** `SHINE` in the same file. Slate is wet, brick is dull, sheet iron is metal. It costs no look.
4. **It fades with distance:** a point wider than 3 cm shows less of it, one wider than 10 cm nothing. Brick and rough stone stay until 7 to 13 cm, because their courses are large.
5. **`weathered.py`** paints what years have done. `m.stain("rust", at, long, wide)` puts something at one place; the rest follows from the shape: rain below edges, damp at the foot, green in the north.
6. **`yard.py`** has the things, each with its hooks, feet and stains, and the larger shapes: buttress stones, anchors, chains, thick pipes, a lattice mast, a stair.
7. **`furnish.py`** finds places for them by itself: free ground beside a wall, and free wall. It keeps away from gates, pads, moving parts, and from where the game has cranes and people. `PLAN` says how many things a building gets. Eight buildings were furnished by hand.

**A new building:** `m.told = m.stood = True` in its model, or a line in `PLAN`. Then `make.py NAME`, `tools/building_lamps.py NAME`, a new portrait. A paint with a name of its own that is not paint needs its place in the list at the top of `weathered.py`, or it wears off like paint.

**To look at it:** `tools/inspect.sh FOLDER NAME ... --only=grass --still` takes five pictures of each: front, behind, 205 m, and two from very near. `tools/skins_sheet.py` puts before and now side by side.

## What a judge said

Four judges, each one who had not seen the game before, and did not know which was new. Marks from 0 to 10, before and now.

| | near | from 205 m | he prefers |
| --- | --- | --- | --- |
| Harbour Command | 5 → 6.5 | 7 → 7 | the new one, clearly |
| Command Bastion | 4.5 → 6.5 | 6.5 → 7 | the new one, clearly |
| Heat Plant | 5 → 6.5 | 7 → 7.5 | the new one, clearly |
| Bunker Extractor | 5 → 6.5 | 6 → 6 | the new one, clearly |
| Barracks | 6 → 7 | 6.5 → 6.5 | the new one, clearly |
| Drill Hall | 5 → 6.5 | 7 → 7 | the new one, clearly |
| Foundry | 5.5 → 6.5 | 7 → 7.5 | the new one, clearly |
| Flak Tower | 5 → 6 | 6 → 6 | the new one, clearly |
| Pillbox | 5 → 6.5 | 6 → 6.5 | the new one, clearly |
| Dry Dock | 5.5 → 6.5 | 6.5 → 7 | the new one, clearly |
| Fusion Plant | 5 → 6 | 7 → 7 | the new one, slightly |
| Brine Extractor | 5 → 5.5 | 6 → 6 | the new one, slightly |
| War Hangar | 5.5 → 6 | 7 → 7.5 | the new one, slightly |
| Skyguard | 5 → 6 | 5 → 5 | the new one, slightly |
| Sentinel Turret | 5 → 6 | 5.5 → 5.5 | the new one, slightly |
| Radar Uplink | 5 → 6 | 7 → 7 | the new one, slightly |
| Tech Works | 5.5 → 6 | 7 → 7 | the new one, slightly |
| Airfield | 6 → 6.5 | 8 → 8 | the new one, slightly |
| Naval Yard | 6 → 6.5 | 7 → 7 | the new one, slightly |
| Mast | 6 → 5 | 7.5 → 5 | **the old one, clearly**: its landing pads had turned pink. It keeps its old look |

A third judge compared the two main buildings once more, after they had got larger parts (lift, white balls, chimneys in threes, bays, metal roofs), with the ones above. He is stricter, so his marks count only beside each other: Harbour Command 5 → 6 near and 6.5 → 7 from above, clearly the new one; Command Bastion 5.5 → 6 and 6.5 → 6.5, slightly the new one.

A fourth judge looked at 39 defences, forts and places. He prefers the new look for 28 (12 clearly, 16 slightly), the old one for 5, and sees no difference for 6. **What he did not prefer has its old look again:** Sunflower, Field Turret, Pharos, High Dam, Crystal Spire, Lens Tower, Falcon Loft, Monsoon, Ash Storm, Lighthouse, Oil Rig (and the Mast, see above). `PLAN` does not name them any more. Marks near for the 28: 4.5 to 6.5 before, 5.5 to 7.5 now; the Fort Gun has 8, most of it because the whole gun was made anew by others. From 205 m nearly nothing changes. The Lens Tower and the Shield Dome were falling apart in their pictures, so what he says about those two proves little.

**The goal is about 7 near, not 8.** He says that 8 is not within reach with models of this kind, and that more things on them would not help: what counts are the surfaces. So only the two main buildings got larger parts, and all buildings got better surfaces instead: brick that does not smear on slanted walls, glass that mirrors the sky, paint without fog. No judge has seen those yet. What the judges took for mistakes was mended after them: smeared bricks, a crooked canopy, a dome without plates, and signs, pipes and ladders over windows.

## Decided

- **A light wall must not get darker.** Dirt always takes light away. So NATO gets less of the broad dirt (`m.clean`), and a little light back (`m.gain`).
- **Each brick gets its colour from the picture of walls,** not from the paint of the model: there a point is as large as a brick, and the bricks smeared.

- **Things are part of the model,** not things of the game. They cannot be clicked, block nothing that the building does not block, and fall with it.
- **A sign on a building is a plate that hangs there.** On vehicles the paint of a sign is cut out point by point; an Apple card then draws what is hidden too. A plate needs no such cut.
- **Small things are only in the nearest shape** (level 0). In level 1 they would double the file.
- **Bricks are browner than the red of the Soviet Union,** and no country paints over them any more. Before, the white of Russia turned brick into plaster.
- **The marks of shots share a look** with soot, snow and puddles. Their large lumps lie a little differently than before.

## What it costs

| | | Limit |
| --- | --- | --- |
| Download | 32.6 MB more for all buildings; 16.9 of them are the picture of the walls | 40 MB |
| Memory of the card | about 30 MB more if every building of the game stood on one map (worked out from the files, not measured on a card) | 60 MB |
| Looks of `building.gdshader` | 26 | 26 |

## Open

- **Dark upright stripes on round walls,** where light turns to shade. They were there before this work. They do not come from the shadow (`ShadowNormalBias` 5 in place of 1.5 changes nothing), not from the shape (on plain white they are gone) and not from the slope of the bricks. What is left is the baked picture of slopes (`_detail`) of the round parts; nobody has proved it.
- **Sun on the green roofs** of the Command Bastion nearly turns one of them white from behind.
- **No judge has seen** the last repairs: glass that mirrors the sky, bricks on slanted walls and calmer paint on Harbour Command, Command Bastion and the first 17 buildings. For the forts he saw them.
