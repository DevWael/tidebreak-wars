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
