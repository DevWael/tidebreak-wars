# Vehicles that hold a look from near

The brief is [next/vehicle-skins.md](next/vehicle-skins.md). This page says what was done, how it works, what it costs and what is still open.

## What a player sees

- **Large empty faces have a reason.** Hatches with hinges and handles, spare links as armour, spare wheels, cans, tools in clamps, trunks to put under the tracks, nets, ropes, steps where one climbs up, mudflaps, rings to lift it. What stands out is a real shape, the rest is fine relief in the picture.
- **Materials one believes.** Paint flakes off at edges and where boots and hands go, and bare steel or primer comes out below it. Rust runs down from what is screwed on. Rubber is dull, cloth is woven, wood has grain, brass and gold shine like metal.
- **A story.** Every machine has its own number, joke, tally and chalk marks: eight of each, picked by the machine, so that two of a kind side by side differ. Each of the ten countries has a habit of its own on its coat (a rooster, a sunflower, a painted flower wheel, an eye on the bow of a boat ...). There is no word to translate, no sign of a real unit, and nothing that offends.
- **Faults that are gone.** The number of the Panther is no longer seen in a mirror. The launcher of the Thunderhead rises before it fires, and its rockets leave the raised tubes.

Three things on each that one finds only when one looks, for example: the bird in its cage on the Gold Crawler, the rubber duck on the box of the Panther's gunner, the seagull on the panel of the Lightkeeper, the nest on the boom of the crane, the umbrella on the jammer that nobody may open.

## How it works

- `tools/blender/gear.py` has what a crew hangs on its machine. A model has a function `NAME_gear` that places it. `tools/blender/details.py` has the parts of the machine itself.
- `m.told = True` in a model turns the new way on. Then the second number of the second UV says **what a point is made of**, and the shader need not guess: code / 32, plus 0.5 for the colour of the side.

| Code | Material | Code | Material |
| --- | --- | --- | --- |
| 1 | paint | 6 | gold and brass |
| 2 | bare metal | 7 | glass |
| 3 | cloth | 13 | a sign that is always the same |
| 4 | wood | 14 | a sign that each machine picks out of eight |
| 5 | rubber | 15 | the habit of its country |

- 0 and 16 are the old models. They look as before.
- `m.sign(name, at, normal, high)` puts a sign just above a flat place. `m.tread(at, radius)` says where paint is worn off.
- `tools/blender/skins.py` makes two pictures that **all** vehicles share: `skin.webp` (paint, metal, cloth and wood, each 2.4 m wide) and `signs.webp` (8 × 8 signs). So detail from very near costs once and not for each vehicle.
- `game/unit_skin.gdshaderinc` reads them. From high above it reads neither: the coat of the side stays the first thing one sees, and nothing glitters.
- After a model is remade: `make.py NAME`, `rolls.py NAME`, `limbs.py NAME`.

## Decisions

- Signs are real small faces with their own picture, not paint in the picture of the model. A picture of a model is used on both sides, and writing on it is seen in a mirror on one of them.
- A triangle that has one point twice after rounding brings Blender down without a word. `kit._object` gives it points of its own.
- The refractor and the Lightkeeper keep the cut glass of [air-sea-guns](air-sea-guns.md), which is drawn over the model.
- Signs have a mesh of their own in each file, `signs`, and their own paint (`UnitModels.Skin.cs`). A sign lets what is below shine through, so its shader throws points away, and an Apple card would then draw everything that is hidden. Now only 16 to 80 triangles of each machine do that, and only from near. So `signs.py` is the last step after `limbs.py`.
- What runs down and flakes off makes paint darker. From afar the shader lifts it again and leaves out the bare metal at worn edges, which made the colour of the side pale. Measured from 205 m: the colour of the Cuirassier is 4% stronger than before, that of the Mule 3% weaker.
- `m.weary` asks for more wear, for machines with large clean plates (Chameleon 1.7, Longhorn 1.5).

## Before and after

![Mule, Wagon Fort and Gold Runner, before and now](long-run/skins-first.jpg)

![The Thunderhead raises its launcher, and the beams of the Skiff Lancer and the Halberd leave their own barrels](long-run/skins-shots.jpg)

A fresh judge saw nine pairs without knowing which was new ([judge.md](long-run/judge.md)). The new one was preferred nine times out of nine.

| | Near, before | Near, now | From 205 m, before | From 205 m, now |
| --- | --- | --- | --- | --- |
| Mule | 4 | 7 | 6 | 6 |
| Chameleon | 5 | 7 | 6 | 6 |
| Wagon Fort | 4 | 7 | 6 | 6 |
| Thunderhead | 6 | 7 | 6 | 6 |
| Gold Runner | 4 | 7 | 7 | 7 |
| Gold Crawler | 5 | 7 | 7 | 7 |
| Cuirassier | 4 | 7 | 6 | 6 |
| Halberd | 5 | 7 | 7 | 7 |
| Bulwark | 5 | 7 | 7 | 7 |

The goals were 8 from near and 7 from above: near reaches 7, and from above four of the nine reach 7. The ground behind the old and the new pictures differs a little, because fields came to the map in between. The judge was told to ignore that, but the test is not perfectly blind. The pictures are from before the last step that makes the coat brighter from afar.

## What it costs

| | Before | Now |
| --- | --- | --- |
| Looks into pictures for one point of a machine (`--budget`, 14 allowed) | not measured | 12 |
| Triangles of the Mule, finest to coarsest | 5,592 / 4,282 / 1,202 / 766 | 10,647 / 8,324 / 1,447 / 806 |
| Triangles of the Halberd | 6,950 / 5,426 / 1,945 / 930 | 9,946 / 7,792 / 2,027 / 950 |
| Triangles of the Panther | 8,261 / 6,466 / 2,159 / 793 | 11,541 / 8,987 / 2,225 / 793 |
| Files of 23 machines and the shared pictures | 24 MB | 44 MB |

With a window 1080 points high and the detail of units at its usual setting, a Mule shows its finest shape up to 27 m, the second up to 62 m and the third up to 154 m; a Halberd up to 30, 69 and 168 m. Handles, hinges and rings go after the finest shape. Cans, tools, nets and all signs go after the second. From the usual height of 205 m the coarsest shape is drawn, which has up to 90 triangles more than before.
