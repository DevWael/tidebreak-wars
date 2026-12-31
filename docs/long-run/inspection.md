# The inspection

One tool takes the same pictures of every unit and building, and judges who have never seen them give marks. It is the measure for the long run: [../long-run.md](../long-run.md).

- **Marks:** [pieces.md](pieces.md). **The worst thing of each piece, and what would help most:** [found.md](found.md). **The worst fifty, in the order of the work:** [worst.md](worst.md).
- **What a sheet looks like:** [first.jpg](first.jpg).

## How to take a sheet

```sh
. /opt/tidebreak/env.sh
tools/inspect.sh FOLDER halberd bastion       # names as in data/game/units.csv
tools/inspect.sh FOLDER                       # everything: 177 pieces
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
| Half broken | 42% of its health, after 2.5 s | 7 |
| In the menu | The picture of its card | 10 |

## Decided

- **Always the same place and the same light.** The tool looks for the most even open place far from trees, houses and glowing salvage, and it always finds the same one. The camera stands 30 degrees beside the sun. After each piece, craters, tracks and wrecks are taken away.
- **The coat of its own country,** and the USA and Russia for what everybody has. The companions of a country (dogs, balloons, snow) stay away.
- **The parts of the walking island are left out** (6): they only stand on the island.
- **Two programs at once,** not four: each takes 4.3 GB, and with three the computer stopped one of them. What is lost is taken again by itself.
- **The clock stands still for each picture,** so a slow computer gets the same pictures as a quick one.
- Aircraft that cannot stand still are photographed in flight; the camera turns with them.
