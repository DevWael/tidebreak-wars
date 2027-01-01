# Light and fire

Fire that stands on what burns, jets that each fire something of their own, and lamps that light what is before them. Only for the eye: no rule, no save and no match is different. Jobs 10, 6 and 7 of [the second inspection](long-run/second.md).

![Fire, a jet and a lamp, before and now](long-run/light-and-fire-first.jpg)

## Fire stands on what burns

Each model had one height for its smoke, and the flames flew around it at that height. Beside a mast, a turret or the fuselage of a jet they hung in the air.

- **One rule for all, and no number for any model.** `Hull.cs` looks at a model from straight above and keeps how high its top is at each place, in cells of 20 cm or more. It uses the pieces into which `CutModel` cuts every model anyway, beside the drawing. What is thinner than a cell, such as an aerial, is not there, and where most of the surroundings are air there is no top either.
- **Each flame** asks for the height where it is born (`Pyre` in `Hull.cs`). Where there is only air it goes to the nearest place that has a top. It turns with the turret, and leans with the aircraft.
- **In a building** the fire stands on what is left beside the hole: on a floor, a wall, the edge of the roof. Neither on the roof above it nor at the foot of the tower.
- **What still stands around a hole** keeps the fire in it: it burns inside and comes out.
- **Embers** glow along the torn edges, bright beside the flames and dark further away. Before, they were orange spots of equal size over the whole hull, like paint. The two looks are the same as before.
- **What moves fast turns away under its flames.** So they are shorter there and come more often, and there are as many at a time as before.

| 142 models, 12,216 flames | Before | Now |
| --- | --- | --- |
| More than 1 m away from the hull | 26.5 % | 0.0 % |
| Buildings alone | 34.4 % | 0.0 % |

![Four that burn, before and now](long-run/light-and-fire-hulls.jpg)

`PARTS=lightfire tools/selftest.sh` counts it again, for new models too. Reading the heights of a model takes 1.4 ms, beside the drawing.

## Each jet has a shot of its own

**What was wrong in the measure.** In both inspections the jet circled on while the tool waited, so its target lay behind it, and the missile left the picture backwards. The judges never saw it, nor its hit: the 4.7 for shots of aircraft is in part a mark for the tool. In `game/Inspect.Parts.cs` the target now lies before its nose. With that one sees: the missiles were better than their mark, but all alike, and bombs were all the same bomb.

| | Now (`Effects.Jets.cs`) |
| --- | --- |
| Kestrel | A slim missile, a white line that stays two seconds |
| Comet | A heavy rocket with a long orange flame that screws through the air, thick warm smoke, a great hit |
| Swallow | Two missiles, one from each wing, that fly around each other, violet |
| Wren | A small one with a beaded line |
| Nightjar | Three bombs in a row, three blasts |
| Ghost Bomber | One bomb with a blue lamp by which it is steered |
| Arrow | A white-hot spear with rings of air, and a jet of fire straight up |
| Night Owl | A dark bomb under a parachute |
| Blizzard | Blocks of ice that lose snow |
| Night Crane | A handful of small bombs with burning fuses |
| Dragon Kite | A tongue of fire out of the mouth |
| Simurgh | A fan of golden and turquoise feathers |
| Sky Carrier | Guns along the deck, one after the other, with shells that one can follow |
| Cloudbreaker | Four side guns in a row, falling cases |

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

- **Of their own:** the Lamplighter and a Lighthouse that somebody owns have turning beams, the Refractor throws five colours, the Crystal Spire breathes light and no longer has a searchlight beside its tip, and the High Dam's bowls of fire light its yard.
- **No white spot:** light in one place adds up slowly and keeps its colour, as before (`night.gdshaderinc`).
- **No fog of beams:** the beams of all machines together cover no more than four single ones would (`NightView.BeamAmong`). Up to two Lamplighters have them whole; in an army each is shorter.
- **Who hides shows no lamp,** as before.
