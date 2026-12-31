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

A judge who did not know which picture was which saw eight pairs, marks 0 to 10. Then three of them were repaired and shown to the same judge again, which is less than a fresh look.

| View | Rich, before | Rich, now | Calm, before | Calm, now | Better |
| --- | --- | --- | --- | --- | --- |
| Storm Coast, village, 205 m | 5 | 7 | 7.5 | 6.5 | now, clearly |
| Storm Coast, village, 60 m | 5 | 7 | 6 | 6 | now, clearly |
| Storm Coast, fields with two armies, 205 m (repaired) | 4.5 | 7 | 8.5 | 7.5 | now, clearly |
| Great Delta, 205 m | 5.5 | 6 | 6.5 | 6.5 | now, slightly |
| Great Delta, city, 60 m | 5 | 6.5 | 6.5 | 6 | now, clearly |
| Northern Fjords, 205 m (repaired) | 6 | 6.5 | 6 | 6 | now, slightly |
| Northern Fjords, village, 60 m | 4.5 | 6.5 | 7 | 6 | now, clearly |
| Nile Delta, 205 m (repaired) | 5 | 6.5 | 8 | 7 | now, clearly |

**Goal 8 is not reached:** 7 is the best, and the land is a little less calm than the empty one. Tanks are found at once in both; a single squad of red infantry was slightly harder to find now.

## What it costs

- **Triangles** (`--budget`): the fullest view has 638,488 of 650,000 on the Strait of Malacca, 510,849 on Great Delta and 357,372 on Storm Coast. On Malacca nothing more fits.
- **Loading,** a Debug build without a picture, four processors, with and without `--bare-land`: Great Delta 8.96 s against 8.82 s (mean of three each, 8.5 to 9.8 and 8.6 to 9.1). In runs of several maps Storm Coast took 0.2 and 0.4 s longer in two pairs. In two single pairs it was 4.7 s (Storm Coast, the first run of all) and 3.0 s (Great Delta), which did not come again. Measured before the last repairs.
- **The plan** of a map takes 50 to 600 ms beside the menu.

## Not reached, not proven

- How long a frame takes on a real graphics card. All pictures come from software Vulkan.
- Fire does not take hay or dry corn, and high water takes nothing away but the boats swim.
- No ditches, no canals beside the fields, no small bridges (`footbridge` is modelled and stands nowhere), no signs in the language of a coast.
- Houses stand where the map files put them, so they do not line up along lanes. That is a matter of the maps.
- Some short pieces of hedge are left where fields meet ways.
- The other nine coasts were looked at in one picture each and not judged. The picture of the Wadden Sea shows its salt meadows, not a village. Ember has the most loose pieces of wall.
- Low was looked at on Storm Coast only, and so were night and the simple renderer.
