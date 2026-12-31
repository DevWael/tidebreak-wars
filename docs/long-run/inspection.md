# The inspection

One tool takes the same pictures of every unit and building, and judges who have never seen them give marks. It is the measure for the long run: [../long-run.md](../long-run.md).

- **Marks:** [pieces.md](pieces.md). **The worst thing of each piece, and what would help most:** [found.md](found.md). **The worst fifty, in the order of the work:** [worst.md](worst.md).
- **What a sheet looks like:** [first.jpg](first.jpg).

## How to take a sheet

```sh
. /opt/tidebreak/env.sh
tools/inspect.sh FOLDER halberd bastion       # names as in data/game/units.csv
tools/inspect.sh FOLDER                       # everything: 175 pieces, about 75 minutes
tools/inspect.sh FOLDER --missing             # goes on after a stop
QUIET=1 tools/inspect.sh FOLDER halberd --only=grass     # no build and no import, and only the pictures on grass
```

FOLDER gets one sheet for each piece, and the single pictures in FOLDER/pictures (960 x 540). Keep the folder of before: the same names from a second folder are the after.

## What is on a sheet

| Pictures | From where | Question |
| --- | --- | --- |
| Front, behind | 15 m from its nearest side, High, with the shapes of the photo mode | 1 |
| From 205 m | The camera of the match. One point of the picture is one point of a screen with 1440 lines | 2 |
| Does nothing, 4 s later | From the side, the same place twice | 3 |
| Starts, curve | 0.35 s after it begins to move, and 1.3 s later. Buildings: how they are put up | 4 |
| At night, night from 205 m, on sand, on snow | Storm Coast, Salt Coast, White Sea. Ships lie in deep water there | 5 |
| Shot, five moments | 0.05, 0.13, 0.27, 0.5 and 1 s after the first shot, from behind it, with the target. What has no weapon is seen falling instead: 0.1, 0.4, 0.9, 1.8 and 3.5 s | 6, 7 |
| Half broken | 42% of its health, after 2.5 s. | 7 |
| In the menu | The picture of its card | 10 |

## Decided

- **Always the same place and the same light.** The tool looks for the most even open place far from trees, houses and glowing salvage, and it always finds the same one. The camera stands 30 degrees beside the sun. After each piece, craters, tracks and wrecks are taken away.
- **The coat of its own country,** and the USA and Russia for what everybody has. The companions of a country (dogs, balloons, snow) stay away.
- **Left out:** the 6 parts of the walking island, which only stand on the island, and the Boar and the Stork on the ground, which are bodies for the rules that nobody sees. A line in [pieces.md](pieces.md) is a question that does not fit, an empty place is not marked yet.
- **Enough power:** each side has four power plants more, or the big buildings would stand there with their lights off.
- **A submarine is photographed when it has gone down** to where it lies in a match: only tower and gun are seen. That is what a player sees, so it is what counts.
- **Two programs at once,** not four: each takes up to 4.3 GB, and with three the computer stopped one of them. What is lost is taken again by itself.
- **The clock stands still for each picture,** so a slow computer gets the same pictures as a quick one.
- Aircraft that cannot stand still are photographed in flight; the camera turns with them.

- **A small wreck can stay beside the next piece.** Seen once after the last merge (Sun Chariot after Halberd). It does not belong to the piece.

## The marks

20 judges, each with a clean head, had nine to thirteen sheets, mixed from all kinds. They knew only the questions in [judge.md](judge.md). Each of the first twenty pieces had two judges, all others one.

What the judges wrote is in `docs/long-run/judges`. With a new file there, `tools/inspect_marks.py` writes the three lists again; marks for sound, use, hits and falls stay as they are.

**How often a player sees a piece** is counted: 16 matches of 2 against 2 with computers (Hard, Great Delta, 30 minutes), 64 players. [built.csv](built.csv) has how many one player builds. It is what computers build, on one coast, so ships and heavy tanks may be too low. The six pieces of the brief count full for that reason.

| Question | Mean of 175 | Two judges apart by |
| --- | --- | --- |
| 1 From near | 5.9 | 0.6 |
| 2 From above | 6.1 | 0.5 |
| 3 Doing nothing | **3.2** | 0.5 |
| 4 Movement, or being put up | 4.4 | 0.4 |
| 5 In the world | 4.4 | 0.3 |
| 6 Shot | 5.6 | 0.8 |
| 10 In the menu | 7.3 | 0.5 |

Two judges were never more than 2 apart. A difference under 1 therefore says nothing about a single piece.

**What the marks do not say**

- Hits and falls (7), sound (8) and use (9) are not marked. The pictures of falls and of the half broken piece are on the sheets.
- Movement is judged from two still pictures, so it is only a first mark.
- The pictures for the marks were taken before the new daylight, grass and ground came in. The marks for "in the world" are the first to look at again.
- 13 of the 16 counted matches were not finished after 30 minutes, so what is built late counts too little.

## What comes back in many pieces

One repair here helps more than ten single pieces.

| What | Where | What is known |
| --- | --- | --- |
| **Nothing moves at rest** | Nearly all, the weakest question by far | The two pictures 4 s apart are the same. Crew in the hatch, a turret that looks around, lamps, fans, aerials |
| **Buildings come down from the sky, finished** | All buildings, named for about 50 | `BuildingModels.Draw`: 22 m above, in the first moments |
| **Light at night does not reach what is near** | About 60 | Windows, fires and glowing balls shine, but not on ground and wall |
| **No snow on roofs, no dust in the desert** | All; named for about 25 | The same picture on grass, sand and snow |
| **Shots of rifles are drops as big as a man** | Riflemen, Conscripts, Summit Guard, Sky Trooper | Checked in a real fight: the same. A thrown charge of the Wind Rider makes the flash of a rocket |
| **A flash ends in a straight line at the ground** | About 20, most of them buildings that fall, 0.1 s | The sheet of light is cut by the ground. It needs a soft edge where it meets something |
| **The body leans, the wheels stay** | 11 with wheels, at the start: Mule, Steppe Raider, Markhor, Cuirassier, Sun Chariot, Gold Runner, Wagon Fort, Lightkeeper, Refractor, Gun Truck, Crossing Rig | `UnitModels.Weight.cs`: up to 11 degrees around a line 1.6 m under the ground. On wheels about half would do |
| **No line where the hull meets the water** | 17 ships and boats | No foam, no wet edge, and little wake at the start |
| **The sea at night is white from above** | 8 ships | The road of the moon in `water.gdshader`: right in the middle of the screen, where one looks |
| **The lamp shines from the air** | About 15 | The cone on the ground begins beside aircraft, and the searchlight of small towers has no lamp |

## Repaired on the way

- **Units, buildings, walls and shots were gone along the eastern 90 m of a large coast** when one looked along the ground, and in a strip in the south. The box in which the engine looks for them ended before the map did (`Landscape.Field`). Found because an extractor was missing in its own picture.
- **The pictures in the menus** were cut off or too small, because the distance of the camera was chosen for each by hand, and the build menu then cut another third off, above and below. `tools/portraits.sh` now measures the outline of each piece and moves the camera until all of it is in the picture. The pictures are twice as wide as high, `game/PortraitFrames.cs` (written by the tool) knows where the piece stands, and every tile takes the part that shows it whole. A new model needs no numbers. All 191 are taken anew in the coat that is worn on the field. Together they are as large as before, 6.4 MB. The lava of the Casting Pit glows, and the two giants stand before the same evening as all others. After `tools/portraits.sh` the game has to be built once.

![Before and now, as the build menu shows them](menu-pictures.jpg)
