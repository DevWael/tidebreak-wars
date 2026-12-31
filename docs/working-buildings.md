# Buildings that rise, work and glow

How a new building is put together, what moves on it, and how it lies in the night, in snow, dust and rain. Only for the eye: when a building counts as there, what it blocks and when it can be hit is a matter of the rules. The brief: [next/working-buildings.md](next/working-buildings.md). How buildings are hit and fall: [hits-buildings.md](hits-buildings.md).

![New buildings at six moments, then at night and in snow](long-run/buildings-now.jpg)

Before, and a first state of it:

![Before and a first state](long-run/buildings-first.jpg)

## What one sees

| | |
| --- | --- |
| **NATO rises** | A flat packet slides open. The walls fold up out of it, storey by storey, and the roof closes over them. Masts, dishes and chimneys push up, small things pop out, and the lamps go on one after the other, each with a flicker |
| **The Soviet Union rises** | A frame of steel pushes out of the ground. Plates are lifted beside it and slammed on, with sparks and hot seams, from below to above. Chimneys come through the roof and let off steam |
| **How long** | 1.5 s for a small defence, 4.2 s for the largest building, 5 s for the main building. A base that unfolds from its vehicle rises in the same way in the ten seconds of the rules. Walls came up quickly before and still do |
| **When it is done** | One short proud moment: NATO lights a row of lamps around the foot of the house, the Soviet Union lets off steam under a red star |
| **Sound** | Servos and latches for NATO, hammers and steam for the Soviet Union (`tools/sounds/site.py`). Quieter when many are built at once |
| **Selling** | The same way back, in about two thirds of the time |
| **Work** | Cranes that swing a crate over, fans, laundry, crews on decks, roofs and walls, smoke from the chimneys, furnaces that flicker. Quick while something is made, slow while it waits, still without power |
| **Night** | Each window, lamp and furnace throws its own light on the ground and on the foot of its wall, in its own colour |
| **Weather** | Snow lies on roofs in patches, on the coasts with snow always and elsewhere as long as the weather brings it. Dust lies on the roofs of Salt Coast and the Nile Delta and in a sandstorm. Roofs are dark and shiny in rain |

## How it works

1. **`RiseModel.cs`** cuts a model into the parts it is put together from, beside the drawing: what is small stays whole, walls and roofs are cut along straight lines into plates, what is high and thin pushes up. A new model needs no line there. Each part carries its joint, when it begins and how long it takes. The frame of the Soviet Union is the one of [hits-buildings.md](hits-buildings.md) (`CutFrame.cs`).
2. **`building.gdshader`** moves all parts from one number, how far the building is. These lines stand between `#ifdef RISES`, so a finished building does not pay for them. `BuildingModels.Rising.cs` makes that second shader and its lists.
3. **`Battle.Rising.cs`** has dust, sparks and sounds, and the sold buildings on their way back. How far a building is follows from the tick in which it was placed: so nothing is saved, and a loaded match goes on in the middle.
4. **`tools/stands.py`** says whether every crane, fan and worker stands on something and can be seen. **Run it after a change to a model**, `--find` names a better place. **`BuildingWork.cs`** and `busy.gdshader`: cranes, fans, laundry and lamps on masts. A table says what stands where. **`LifeView.Decks.cs`** has the people who work on a building itself, and those who walk along its walls when the camera is near.
5. **`BuildingLamps.cs`**: `tools/building_lamps.py` finds what shines in each model and writes `game/assets/buildings/places.lamps`. **After a change to a model, run it again.** The lamps go into the picture of all lights ([night in `NightView.cs`](speed.md)), so no shader has more to do.
6. **Snow, dust and rain** on roofs are some lines in `building.gdshader`. `dust_cover` says how much dust a coast always has: `Terrain.cs`.

**To look at it:** `tools/rising.py FOLDER [ID,ID,ID,ID] [--night]` draws four buildings at six moments, `tools/rising.py sheet OUT.jpg TITLE=FOLDER ...` puts them on a sheet. **To test it:** `PARTS=rising tools/selftest.sh`.

## Decided

- **The parts come from the model.** A crane and scaffolding of its own for each building would be more work for 60 models, and nothing would fit.
- **A building works while it rises,** because the rules say so. A turret that shoots in its first second does it half finished.
- **Sold is sold:** for the rules the building is gone at once. What sinks away blocks nothing and cannot be hit.
- **The coat of a country is thin on walls** and strong on roofs. The splinters of Russia looked like broken shading on stone.
- **The inspection** ([long-run.md](long-run.md)) took the night right after it had shot away half of the building, so most of its lamps were out. It now takes the night first, and waits until a new building stands.

## The judges

Two fresh judges saw ten buildings, before and now, without being told which was which. The first preferred the new ones in 9 of 10, the second, after the repairs, in **10 of 10**.

| Mean of ten | First judge: before | Now | Second judge: before | Now |
| --- | --- | --- | --- | --- |
| From near | 5.6 | 6.7 | 6.0 | 6.8 |
| From above | 7.1 | 6.2 | 7.4 | 7.4 |
| At rest | 3.8 | 6.0 | 4.7 | 6.2 |
| Is put up | 1.0 | 7.5 | 3.2 | 7.5 |
| In the world | 3.8 | 7.4 | 4.3 | 7.5 |
| Card | 7.5 | 8.0 | 7.4 | 6.3 |

- **From above** the first judge disliked dust and misplaced things. Without them nothing is lost any more, but of the ten the second one still found five calmer before, three now, and two the same. For that reason the washing on the Barracks and the Bastion, the fans of the Heat Plant and the crane of the War Hangar are gone, and cranes are of bare, worn steel instead of a plain colour. **Nobody has judged that again.**
- **The card** lost because the pictures of the menu still show the old paint. They have to be drawn again when the models are finished.

## What it costs

60 buildings in view, old and new way switched to and fro inside one program (software graphics, all processors counted):

| | Old way | New way | |
| --- | --- | --- | --- |
| Drawing, by night | 1608 and 1485 ms | 1645 and 1501 ms | +2.3 and +1.1 % |
| Drawing, by day | 1417 ms | 1410 ms | none |
| Without a picture, by night | 2.82 and 2.69 ms | 2.63 and 2.78 ms | none |

The limit was 3 %. The cranes and fans were there both times in the first two rows, so they are only in the last one. **Two runs of the program cannot be compared:** on the same computer they differ by 15 %, and a first measure said +8 to 14 % for that reason.

Twenty buildings put down at once: 0.7 ms of a picture on average, 5.4 ms at most. Each point of a building looks into 26 pictures at most, as before (`--budget`).

## Not reached, not proven

- **At rest** has 6.2, and the goal is 7.
- All times come from a computer without a graphics card. Nothing was measured on a real one, on a Mac or on a phone.
- The sounds were made and tested by the program, but nobody has listened to them.
- Ten buildings were looked at closely. For the others only the self-test says that they are cut and put together.
