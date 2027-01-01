# Light and fire

Fire that stands on what burns, jets that each fire something of their own, and lamps that light what is before them. Only for the eye: no rule, no save and no match is different. Jobs 10, 6 and 7 of [the second inspection](long-run/second.md).

## Fire stands on what burns

Each model had one height for its smoke, and the flames flew around it at that height. Beside a mast, a turret or the fuselage of a jet they hung in the air.

- **One rule for all, and no number for any model.** `Hull.cs` looks at a model from straight above and keeps how high its top is at each place, in cells of 20 cm or more. It uses the pieces into which `CutModel` cuts every model anyway, beside the drawing. What is thinner than a cell, such as an aerial, is not there, and where most of the surroundings are air there is no top either.
- **Each flame** asks for the height where it is born (`Pyre` in `Hull.cs`). Where there is only air it goes to the nearest place that has a top. It turns with the turret, and leans with the aircraft.
- **In a building** the fire stands on what is left beside the hole: on a floor, a wall, the edge of the roof. Neither on the roof above it nor at the foot of the tower.
- **What still stands around a hole** keeps the fire in it: it burns inside and comes out. Its smoke leaves through the hole above, so the building can still be seen.
- **Embers** glow along the torn edges, bright beside the flames and dark further away, and on giants bright in some places. Before, they were orange spots of equal size over the whole hull, like paint. The two looks are the same as before.
- **What moves fast turns away under its flames.** So they are shorter there and come more often, and there are as many at a time as before.

| 142 models, 12,216 flames | Before | Now |
| --- | --- | --- |
| More than 1 m away from the hull | 26.5 % | 0.0 % |
| Buildings alone | 34.4 % | 0.0 % |

![Four that burn, before and now](long-run/light-and-fire-hulls.jpg)

`PARTS=lightfire tools/selftest.sh` counts it again, for new models too. Reading the heights of a model takes 1.4 ms, beside the drawing.

## Each jet has a shot of its own

![Five that fire, before and now](long-run/light-and-fire-jets.jpg)

**What was wrong in the measure.** In both inspections the jet circled on while the tool waited, so its target lay behind it, and the missile left the picture backwards. The judges never saw it, nor its hit: the 4.7 for shots of aircraft is in part a mark for the tool. In `game/Inspect.Parts.cs` the target now lies before its nose. With that one sees: the missiles were better than their mark, but all alike, and bombs were all the same bomb.

| | Now (`Effects.Jets.cs`) |
| --- | --- |
| Kestrel | A slim missile, a white line that stays two seconds |
| Comet | A heavy rocket with a long orange flame that screws through the air, thick warm smoke, a great hit |
| Swallow | A missile that splits into two, which fly around each other, violet |
| Wren | A small one with a beaded line |
| Nightjar | Three bombs in a row, three blasts |
| Ghost Bomber | One bomb with a blue lamp. It drops like a stone, then opens its wings and glides in flat |
| Arrow | A white-hot spear with rings of air, and a jet of fire straight up |
| Night Owl | A dark bomb under a parachute |
| Blizzard | Blocks of ice that lose snow |
| Night Crane | A handful of small bombs with burning fuses |
| Dragon Kite | A tongue of fire out of the mouth |
| Simurgh | A fan of golden and turquoise feathers |
| Sky Carrier | Guns along the deck, one after the other, with shells that one can follow |
| Cloudbreaker | Four side guns in a row, falling cases |

- **What was fired is gone from under the wing,** and is back when the jet has loaded again. So one sees how many shots it has left, its enemy too. Each missile leaves from its own place.

![What hangs there, and what is gone](long-run/light-and-fire-stores.jpg)

| | |
| --- | --- |
| One for each shot | Kestrel 6, Comet 5, Swallow 5, Wren 2, Arrow 1 |
| A pair under each aircraft for each shot | Night Crane 2 |
| Nothing to see, the bombs are inside | Ghost Bomber, Nightjar, Night Owl, Blizzard |

- **`tools/blender/stores.py`** writes into the finished models what leaves with which shot, and hangs the fifth missile under the Comet, which had only four. **Run it again after `make.py` has made one of them.** It stops when a jet has more or fewer shots in `units.csv` than missiles.
- **A missile falls free of its wing** for about two metres, then its engine lights and it goes faster and faster. It lands in the same tick as before.
- **Two missiles, three bombs, a handful:** one of them is the one that counts, and lands where the rules say. The others land within its blast.
- **Smoke in curves:** a missile goes five metres from one picture to the next, so its smoke gets points in between, and each piece begins where the last one ends.

## Lamps light what is before them

![Lamps at night and in rain, before and now](long-run/light-and-fire-lamps.jpg)

`tools/unit_lamps.py` finds what shines in the paint of every model and writes it to `assets/units/places.lamps` (and what shines on turning parts of buildings to `assets/buildings/turning.lamps`). **Run it again after a change to a model.** `Battle.Lamps.cs` paints their light into the one picture of all lamps, so no shader asks for anything more.

| What it is | What it does |
| --- | --- |
| Head lamp: small, white, looks ahead | Two beams, a pool where they meet the ground, the hull around them |
| Great lamp: large, and aimed | A broad beam in its colour that turns with it, a pool, and light in the air |
| Sun, glass, furnace, fire in a bowl | A pool around it. A fire breathes, and its light is gold |
| Red warning lamp | A small red spot |

- **Of their own:** the Lamplighter and a Lighthouse that somebody owns have turning beams (cool light at sea, where warm light is brown), the Crystal Spire breathes light and no longer has a searchlight beside its tip, and the High Dam's bowls of fire light its yard.
- **No white spot:** light in one place adds up slowly and keeps its colour, as before (`night.gdshaderinc`).
- **Small lamps close together are one light,** and a large pool ends in a paler one. Otherwise they add up to a flat disc with an edge.
- **No fog of beams:** the beams of all machines together cover no more than four single ones would (`NightView.BeamAmong`). Up to two Lamplighters have them whole; in an army each is shorter.
- **Who hides shows no lamp,** as before.

## What it costs

Counted with `tools/costs.py`, 300 units, before and now.

| | Looks | Drawn | See-through |
| --- | --- | --- | --- |
| High, battle by day | 32, +0 % | 3.16, +0 % | 1.67, -0 % |
| High, storm at night | 35.6, -0 % | 3.31, +2 % | 1.81, +4 % |
| Low, battle by day | 16.3, +0 % | 2.15, -1 % | 1.15, -2 % |
| Low, storm at night | 19.0, +0 % | 2.21, +2 % | 1.21, +3 % |

- **What is new are the beams alone:** with High 0.05 points for each point of the picture, which is +1.6 % of all that is drawn and +3 % of what is see-through. At first they were 0.42, because 30 Lamplighters had two whole beams each. **Low has none,** and only lights the ground.
- **The rest is chance:** waves and shots differ from run to run. The old state differs from itself by 2 % (drawn) and 4 % (see-through); "before" is the middle of its two runs with High, and one run with Low.
- **By day** the last small changes were not counted again. None of them asks for more by day.
- **Processor,** storm at night, three times each in turns: 3.07 ms for a picture before, 3.15 ms now. That is within the spread of the runs (3.02 to 3.25).
- **No shader program is made in a battle:** `tools/shaders.sh` passes with Low and with High.

## What blind judges said

Old and new as A and B, drawn by lot for each sheet, without a word about which is which. 49 pairs, marks from 1 to 10.

| | Pairs | Before | Now | Prefers new | Same | Prefers old |
| --- | --- | --- | --- | --- | --- | --- |
| Fire | 15 | 4.2 | 6.1 | 13 | | 2 |
| Shots of aircraft | 14 | 4.8 | 6.9 | 12 | 2 | |
| Lamps at night | 14 | 5.2 | 6.7 | 11 | 3 | |
| Lamps in rain | 6 | 5.3 | 6.8 | 6 | | |
| All | 49 | 4.8 | 6.6 | 42 | 5 | 2 |

- **The first judge** preferred the new one in 41 of 49. What lost was repaired or taken out, and a second judge saw those pairs again, some of them three times. The table has the last word on each pair, so for the repaired ones the second judge was no longer quite fresh.
- **Found by the judges:** gaps in the smoke of every missile (its last piece was measured from the picture before), smoke that hid burning buildings, a brown beam at sea, and five colours around the Refractor. Those colours are out again.
- **Still preferred as it was,** by one mark each: Winter Tower and High Dam Sluice. The Winter Tower is hollow, so its fire stands at the foot while the smoke leaves at the top.

## Not proven

- **No real graphics card** has shown this. The costs are counted, and the pictures come from the software renderer.
- **In motion** nobody but the counts has seen it: judges had pictures in a row, no film.
- **The missing missiles, the bomb of the Ghost Bomber, the Swallow's missile that splits and the embers of giants** came after the judges. Only their maker looked at them.
- **The two sheets in rain** of the Sun Chariot and the Refractor were judged before their light became softer and plainer.

## For later

- Stoker, Siege Mortar and Windmill Coil have pale balls at their lamps, as before.
