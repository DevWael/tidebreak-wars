# Land full of things

December 31, 2026. Step D4, D6 and D8 of [the long run](long-run.md): the land between the bases is worked and lived in, on each coast in its own way.

![Storm Coast before and after, from 205 m and from 60 m](long-run/land-first.jpg)

Everything here is for the eye. No rule knows of it, no map file has changed, and a match and its saves are the same as before.

## What one sees

- **Fields** in a patchwork: ploughed, corn, stubble, hay, young corn, vegetables, rape, orchards, meadows with a trough; rice in the south, salt pans on the Salt Coast. They follow the ways and end at woods and shores.
- **Between them** hedges with leaves, stone walls, fences, canes or walls of clay, with a gate.
- **Villages:** each house of a map file is drawn as one of several shapes with the same ground. Neighbours are not alike. Gardens, sheds, wood, stalls and a hall with a tower stand between them.
- **Ways:** poles with wires from village to village, signposts where ways meet, milestones, small chapels.
- **Woods and shores:** fern, stumps, fallen trees; boats that swim when the sea comes, nets, driftwood, old hulls, and what an older war has left.

## Where it is

| File | What |
| --- | --- |
| `game/LandPlan.cs`, `LandPlan.Homes.cs` | Where everything lies. It follows from the map alone and is worked out beside the menu |
| `game/LandStyle.cs` | What each coast grows, builds and leaves lying about |
| `game/ground_fields.gdshaderinc` | Paints the fields into the [pages of the ground](ground.md), once |
| `game/LandShapes.cs` | Cuts the families of shapes apart |
| `game/LandView.cs`, `land.gdshader`, `land_wire.gdshader` | Draw the small things and the wires |
| `game/Undergrowth.cs` | The corn that stands, from near |
| `tools/blender/land.py`, `models/land_*.py` | Make the shapes: `make.py land-things`, `land-west-small` and so on |

`godot --headless --path game -- --landmap=FOLDER [--map=NAME]` draws a plan of each map and counts. `--bare-land` leaves all of it out, to compare. The self-test is the part `land`.

## Decided

- **It gives way.** The shader reads the tracks in the ground: what a tank has driven over lies flat, and where a building stands nothing is left. Fruit trees and trees in hedges fall before a vehicle (`Scenery.DriveOver`) and go where somebody builds (`Scenery.MakeRoom`).
- **Nothing stands in a base, on a vent, or in a fort** at the beginning.
- **No sign of a faith** is on any building ([countries.md](countries.md), Respect). The hall with a tower, the hall with a dome and the hall with two roofs are the largest houses of their villages.
- **Colours of the land stay dull,** so that red and blue belong to the sides.
- **Battles have plain ground:** within 85 m of a vent or of what can be salvaged, and 55 m around a fort, few hedges stand, no bales and no bright crops (`LandPlan.IsCalm`). The corners of a map are rich.
- **The land around a base is calm:** within 60 m of it there are no borders, no bright crops and nothing in rows.
- **From high above** a field has soft edges, bright crops stay small, and small things are a little nearer to the colour of the ground.
- **Under snow** only the lines of the work show.
- **Black earth is farmed although it floods.** What the map calls farm land lies low, between the arms of a river: that is where the green belongs. Great Delta is rice from bank to bank, and the desert of the Nile Delta is empty.
- **The Nile Delta** has narrow strips of clover, cotton, cane, rice and wheat up to the edge of each canal, date palms, dovecotes of clay with pegs, sakias, shadufs, feluccas, donkeys and a coffee house.
- **Each coast has what it is known for** (`LandStyle.Known`): oysters and sheep in the Bay, sheep on the Wadden Sea, reindeer at the White Sea, horses on Ember, smokehouses at the Estuary, nets on stakes at Malacca, boats with an outrigger at Coral, camels in the desert.
- **Signs of shops** are written in the language of the coast. They are part of the picture and are not translated.
- **Ripe corn, stubble and hay burn** where a shell lands or a wreck falls (`LandFire.cs`): the fire creeps some metres, stays in its field and leaves black ground. Rain puts it out. No rule knows of it.
- **The simple renderer** has its fields painted into the colours of the map (`LandPlan.Picture.cs`), for a look more for each point is too much for old computers.
- **A field needs a shape:** corners and slivers stay grass, and a hedge stands only around a field of 420 m² or more.
- **The walled city of Great Delta** is a fortress and a town: markets and yards stand in its streets, its middle and its gates stay free.

![Four coasts before and now](long-run/land-now.jpg)

![Tanks and a barracks in the fields, and the village at night](long-run/land-tanks.jpg)

![Amber Estuary, Ember Island, Coral Isles and Bay of the Mount](long-run/land-coasts.jpg)

## Judged

A new judge, who had seen nothing of it before, was given eight pairs without being told which is which. Marks 0 to 10. Only one pair shows armies: calm in the others is a guess of the judge.

| View | Rich, before | Rich, now | Calm, before | Calm, now | Better |
| --- | --- | --- | --- | --- | --- |
| Nile Delta, 205 m | 5 | 7 | 6 | 6 | now, clearly |
| Nile Delta, a village, 70 m | 5 | 7 | 6 | 5 | now, clearly |
| Great Delta, 205 m | 4 | 7 | 6 | 6 | now, clearly |
| Storm Coast with two armies, 205 m | 4 | 7 | 8 | 6 | now, slightly |
| Coral Isles, 150 m | 5 | 7 | 6 | 6 | now, clearly |
| Amber Estuary, 150 m | 5 | 7 | 5 | 5 | now, clearly |
| Ember Island, 150 m | 4 | 7 | 6 | 5 | now, clearly |
| Sunken Harbour, 205 m | 4 | 7 | 7 | 5 | now, clearly |

**Goal 8 is not reached,** and calm is not back at 7. Tanks are found at once before and now, infantry a little faster on the empty land. After these marks the worst fault was repaired: walls no longer follow stones and dips, furrows are quieter from above, paddies show water, and there are fewer carts. **That repair was not judged again.**

Then the land became calmer where battles happen, and the same judge saw seven more pairs, among them the five coasts that had not been judged:

| View | Rich, before | Rich, now | Calm, before | Calm, now | Better |
| --- | --- | --- | --- | --- | --- |
| Wadden Sea, 205 m | 5 | 6 | 8 | 7 | now, slightly |
| Bay of the Mount, 150 m | 5 | 7 | 7 | 6 | now, clearly |
| Strait of Malacca, 150 m | 6 | 7 | 5 | 5 | now, slightly |
| White Sea, 150 m | 6 | 5 | 7 | 5 | **before,** slightly |
| Salt Coast, 150 m | 5 | 7 | 7 | 6 | now, clearly |
| Storm Coast with two armies, 205 m | 4 | 6 | 8 | 7 | now, slightly |
| Great Delta with some units, 205 m | 4 | 6 | 6 | 6 | now, clearly |

Calm is 6.0 on the whole and 7 where two armies stand. **The White Sea lost,** so its fields, fences and hay racks went out again; that, and thin fences that end at 225 m, was not judged any more.

## What it costs

- **Triangles** (`--budget`): the fullest view has 623,754 of 650,000 on the Strait of Malacca. No look for a point was added.
- **A village of Storm Coast** (`tools/costs.py`, with and without the land): 18.37 looks for a point against 18.20 on High and 10.05 against 10.08 on Low, 475,000 triangles against 410,000 on High, 609 drawings against 485 on High and 598 against 474 on Low, 40 MB more memory. After that count the smallest things went out on Low; it was not counted again.
- **Loading,** a Debug build without a picture, four processors, for somebody who starts at once: Nile Delta 6.6 s against 6.0, Storm Coast 7.8 against 7.5 (means of three), Great Delta 10.1 against 9.2 (mean of two). Single runs lie up to 1.6 s apart. After five seconds in the menu, measured shortly before the last gain, it was 0.1 s, and 0.5 s once.
- **The plan** of a map takes 50 to 600 ms beside the menu.

## Not reached, not proven

- How long a frame takes on a real graphics card. All pictures come from software Vulkan.
- **The Wadden Sea has no village on a mound:** units drive there, and the rules stay as they are. It has mills, sheep and small harbours, the mills and harbours beyond the edge of the map.
- High water takes nothing away: what lies loose stands above it. Only boats swim.
- The figures of the red infantry are mostly white, so they are hard to find on any ground. That is a matter of the units.
- Houses stand where the map files put them, so they do not line up along lanes.
- Calm of 6.5 on the whole. The richer the land, the less calm it is: what is left are loose carts on meadows, edges of fields that are cut out too clearly, and short ends of hedges.
- Low, the simple renderer and night were looked at on Storm Coast only.
