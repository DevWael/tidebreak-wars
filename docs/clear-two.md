# The last faults of a big fight

January 1, 2027, for version 0.34. The task: [next/clear-two.md](next/clear-two.md). Everything here is for the eye: no rule knows of it, and there is no new word on the screen.

![Armies on five grounds, before and now](../design/shots/clear-two-grounds.jpg)

## What was done

| | Fault | Now | Where |
| --- | --- | --- | --- |
| 1 | Units on ground of their own colour | Who stands on land has a soft dark ground under him, as a machine keeps the light of the sky from it. Roofs of dark paint catch the sky and tell their side. No edge, no ring | `UnderUnits.cs`, `under_unit.gdshader`, `unit.gdshader` |
| 2 | The wall of red bars over a river | A hull in the sea has pale water around it. Of a tank that is under, one sees the roof through the water in the colour of its side. In a great fight (more than 20 bars that only tell of a hit) those bars go, unless less than 40% is left. Who is chosen or under the mouse keeps his, own ones that drown too | the same, `UnitBars.cs` |
| 3 | The dark field | Burnt vehicles turn to pale ash after four seconds and settle to two thirds of their height. Where many fall the dead lie 5.5 s and not 11, and where much has burnt new burnt places are smaller and heal sooner | `Breakage.cs`, `Scars.cs`, `UnitModels.Soldiers.cs` |
| 4 | Trees hide who stands below | Three of four sprays draw back into their boughs in front of a living unit that the player sees, within a second, and come again within two. The wood stays | `Clearings.cs`, `plant.gdshader` |
| 5 | The balloon of France | It flies 6 m beyond its tank, seen from the camera, and not straight above it | `Battle.Companions.cs` |
| 6 | Water over the stern deck | The height of the deck is read from each model, and the stern goes down no further than that allows | `Sailing.cs` |
| 7 | Fallen soldiers in walls | Who falls looks for a side without a wall, and who is thrown stops in front of it | `UnitModels.Soldiers.cs` |
| 8 | Blue rice fields at night | The repair for rain holds at night too. They were blue in clear nights as well | `ground_whole.gdshaderinc` |
| 9 | A blue army in the pictures | The blue paint in them is found by its hue and painted over: in the small ones beside the game while the match loads, in the large one by a small shader. No new pictures and no masks | `CoatPictures.cs`, `coat_picture.gdshader` |

## Decided

- **The shade is dark on every ground.** It does not ask what ground is there: on snow and sand it is a shadow, on a meadow the hull is lighter than it.
- **No light edge.** It would have been a drawing around the unit, and the shade does the work.
- **Not at night.** There the pools of light under the machines do it already, and both together cancelled each other.
- **A hole in a tree tells nothing:** it opens only for whom the player sees anyway.
- **Enemies that drown have no bar for it any more** in a great fight. It is their trouble, and their roof is seen.

