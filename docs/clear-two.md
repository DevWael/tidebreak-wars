# The last faults of a big fight

January 1, 2027, for version 0.34. The task: [next/clear-two.md](next/clear-two.md). Everything here is for the eye: no rule knows of it, and there is no new word on the screen.

![Armies on five grounds, before and now](../design/shots/clear-two-grounds.jpg)

## What was done

| | Fault | Now | Where |
| --- | --- | --- | --- |
| 1 | Units on ground of their own colour | Who stands on land has a soft dark ground under him, as a machine keeps the light of the sky from it. From the usual height each roof is told by its side more than by its coat, and dark ones catch the sky. No edge, no ring | `UnderUnits.cs`, `under_unit.gdshader`, `unit.gdshader` |
| 2 | The wall of red bars over a river | A hull in the sea has pale water around it. A tank that is under is seen through the water with its real hull, in the colour of its side, as submarines are (`Sailing.Below`). In a great fight (more than 20 bars that only tell of a hit) those bars go, unless less than 40% is left. Who is chosen or under the mouse keeps his, own ones that drown too | the same, `UnitBars.cs` |
| 3 | The dark field | Burnt vehicles turn to pale ash after four seconds and settle to two thirds of their height. Where many fall the dead lie 5.5 s and not 11, and where much has burnt new burnt places are smaller and heal sooner | `Breakage.cs`, `Scars.cs`, `UnitModels.Soldiers.cs` |
| 4 | Trees hide who stands below | Three of four sprays draw back into their boughs in front of a living unit that the player sees, within a second, and come again within two. The wood stays | `Clearings.cs`, `plant.gdshader` |
| 5 | The balloon of France | It flies 6 m beyond its tank, seen from the camera, and not straight above it | `Battle.Companions.cs` |
| 6 | Water over the stern deck | The height of the deck is read from each model, and the stern goes down no further than that allows | `Sailing.cs` |
| 7 | Fallen soldiers in walls | Who falls looks for a side without a wall, and who is thrown stops in front of it | `UnitModels.Soldiers.cs` |
| 8 | Blue rice fields at night | The repair for rain holds in every night too, where it is not always winter. They were blue in clear nights as well | `ground_whole.gdshaderinc` |
| 9 | A blue army in the pictures | The blue paint in them is found by its hue and painted over: in the small ones beside the game while the match loads, in the large one by a small shader. No new pictures and no masks | `CoatPictures.cs`, `coat_picture.gdshader` |

## Decided

- **The shade is dark on every ground.** It does not ask what ground is there: on snow and sand it is a shadow, on a meadow the hull is lighter than it.
- **The shades of neighbours do not add up.** In the first version tight rows stood on one black patch, which looked dirty. Now each gives as much less as others lie over it. It is not exactly the darkest of them, but about as dark as one.
- **Purple stays deep.** Lifted like the others it was taken for pink.
- **The shade is reckoned in turns.** How much of its neighbours lies over each one is asked anew every eighth picture. Asked in every picture, it cost about 0.15 ms in a battle of 440.
- **No light edge.** It would have been a drawing around the unit, and the shade does the work.
- **Not at night.** There the pools of light under the machines do it already, and both together cancelled each other.
- **A hole in a tree tells nothing:** it opens only for whom the player sees anyway.
- **Enemies that drown have no bar for it any more** in a great fight. It is their trouble, and their roof is seen.

## Measured

`tools/clear.py`: how far a unit as a whole is from the ground around it (Delta E 76 in Lab), old and now at the same moment, 205 m, 42 a side. The worst quarter are those one has to look for.

| | All, old → now | The worst quarter |
| --- | --- | --- |
| Meadow: green and yellow | 20.7 → 27.7 | 9.0 → 13.4 |
| Mud: brown and green | 13.2 → 16.5 | 5.1 → 7.0 |
| Sand: yellow and green | 20.4 → 24.2 | 11.4 → 13.8 |
| Snow: mint and brown | 17.0 → 16.4 | 11.0 → 11.2 |
| Rice: green and red | 19.2 → 21.7 | 11.9 → 14.5 |
| Meadow: blue and purple | 20.6 → 24.5 | 9.6 → 15.0 |
| Mud: purple and pink | 19.7 → 21.7 | 9.7 → 14.8 |
| Sand: pink and blue | 19.6 → 23.5 | 12.2 → 14.6 |
| Snow: pink and blue | 21.3 → 20.6 | 13.7 → 14.1 |
| Rice: purple and blue | 28.0 → 26.6 | 20.5 → 16.0 |

**On snow nothing was won** that one could call more than chance. **Purple and blue on rice fields lost a little,** because purple stays deep; they are still easier to find than most others. The rows of sand and snow with pink and blue are from a version a little before the last one.

![High water, a fight of 500 and the night, before and now](../design/shots/clear-two-river.jpg)

**The time of a picture.** `--weigh`, four times each, old and new side by side, in the middle: a battle of about 180 units 5.12 → 5.00 ms, one of about 440 4.07 → 4.10 ms. Both within chance. The names of these battles in the tool are fight and war; the brief called them 300 and 800. The units alone took 0.07 ms more in the larger one. `--budget` passes.

## The blind judge

A judge who knew nothing of the work saw pairs at the size of a player, twice.

- **First round, nine pairs:** units found sooner now in seven, the same in two (snow, winter). Clearly on the meadow, in the mud and at night; by a hair in the river, in the field of 500 and in the fight of 50. Whose a unit is was told sooner in the same pictures. The colours look slightly flat and chalky, lilac most. Red stains over drowned tanks were the worst fault: replaced by their real hulls.
- **Second round, five pairs with the last version:** now sooner in all five. The river "much", the fights of 200 and 500 "clearly", night and sand by a hair. Bars over empty water were called the worst fault of the old pictures.
- **Price that stays:** hulls under water look a little flat, like cut-outs, and the own dark ones are still faint in foam. At night the old pictures looked a hair more natural.
- **The counts are no proof.** The judge counted the living in four scenes, old and new, and recognised the scenes. The numbers were about the same both times.

## Not reached, not proven

- Snow. Units there are as easy or hard to find as before.
- Own units that drown still have their bars and signs, so the own half of a flooded river is not calm.
- The balloon no longer covers its own tank, but may cover the one beside it.
- That sterns stay dry and the fallen keep out of walls is tested or reckoned, not seen in a picture of just that.
- The test `rising` measures single pauses and fails now and then, before this work too..
- No graphics card was there: the cost of the soft ground on one is not measured.
