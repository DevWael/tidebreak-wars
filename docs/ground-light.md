# Light from around

December 31, 2026. Step F2 of [the long run](long-run.md). The M1 Pro has no part for light rays, so what rays would show is worked out before, in Blender, and only read while one plays.

![Storm Coast without and with it: noon, dusk and night](long-run/light-around.jpg)

## What it is

Two things for each place of a map: **how much of the sky it sees**, and **what sunlight walls, cliffs and rocks throw back** on it, with their colour. In a yard, between houses and at the foot of a cliff the light of the sky is weaker. In front of a wall in the sun there is a breath of its colour.

| Part | Where |
| --- | --- |
| Works it out | `tools/blender/light.py things` (198 buildings, houses, towers and wrecks together in 45 s) and `light.py land` (20 to 100 s for a map) |
| The land of each map with its rocks, one point for each 2 m | `game/maps/NAME.light`, a picture of 29 to 140 KB |
| A stamp for each thing that can fall | `game/maps/things.light` |
| Puts both together, one point for each m | `game/GroundLight.cs` |
| Reads it | `game/light_around.gdshaderinc`, for the ground, buildings, houses, units, soldiers, plants and grass |

- **A broken building leaves no dark place.** It is never part of the picture of the land. Its stamp is taken away when it falls, and the ground gets lighter over about a second. The same for houses of a village. New buildings bring theirs.
- **Enemies who are hidden stay hidden:** only a building that is drawn has a stamp.
- **Trees** have no stamp from Blender: a simple rule darkens the ground under each, until it falls.
- **The sun moves.** The stamps know it from four sides and take those that fit the map. In the morning and evening what comes back gets weaker, and by moonlight there is none; the sky stays.
- **It is a quiet effect.** One sees it most in yards and between houses. To be seen from above at all, what comes back is 1.8 times stronger than in truth, and the sun a little weaker beside a wall.
- **Work:** only squares of 160 m in which something changes are put together again, beside the drawing.

## What it costs

- One look more for a point of the ground (`--budget`: 23 of 26 for `ground_pages`, 46 for the simple renderer, whose limit went from 45 to 46). Everything else asks once for each corner and not for each point.
- Memory: 105 KB for each square, about 15 MB on a map of 2 km.
- **Not measured:** ms on the Mac.

## Not in it

- Coasts that the game draws itself and the practice maps have no picture of their land. Houses and buildings work there too.
- After a change of a map file its light must be worked out anew: `light.py land NAME`. The game only notices when the size is another.
