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
