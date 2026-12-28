# Close-ups

The camera goes down to the ground, and there are a photo mode and an armoury. So everything has to stand a look from 15 to 25 m. This page says how all of it was looked at, what was plain, what was made better, and what was decided on the way.

## How to look

```sh
. /opt/tidebreak/env.sh
tools/near.sh FOLDER                                  # everything: about 190 things, 12 minutes
tools/near.sh FOLDER bulwark,sun-dishes               # some of them. Upgrades have names too: they are shown on a unit that wears them
python3 tools/near_sheets.py FOLDER OUT.jpg before/bulwark after/bulwark
```

Each thing stands in the same plain daylight, 18 m from its nearest side: from the front, from the side, and from behind and above. Aircraft are seen from below in the third picture. It is `game/Portraits.Near.cs`.

## What was plain

Judged beside the best of the game itself: Halberd, Kestrel, Lamplighter, Lenj, Saltkeep, the two headquarters. First how bad it is, then how often one sees it. The ten worst: [close-ups-worst-ten.jpg](../design/shots/close-ups-worst-ten.jpg).

| | What | What is plain |
| --- | --- | --- |
| 1 | All parts of upgrades | Discs, tubes, rings and balls of one colour. They sit on every vehicle of a side, so they are seen most |
| 2 | `thunderhead` | Cab and launcher are blue boxes, with a blotch of paint on the side |
| 3 | `drone-truck` | Brown boxes: the bed and its walls have nothing on them |
| 4 | `bulwark` | The front is one smooth plate, the tracks have long bare covers |
| 5 | `coil-crawler` | A bare hull under a fine tower |
| 6 | `static` | The same cab as a toy: no doors, no handles, one blue |
| 7 | `gull` | An egg with four rings, the oldest of the aircraft |
| 8 | `splinter` | Sides of the hulls are flat bands |
| 9 | `storm-glider` | One dark surface from below |
| 10 | `carrier-hunter` | Two plain tubes on a plain truck |
| 11 | `lenj-boat` | A blue wedge with a tube |
| 12 | `colossus`, `zeppelin` | Large even fields; a patch on the turret; the box under the cabin |
| 13 | `magnet-crane`, `crawling-bastion`, `furnace` | Large plates in the colour of the side in front |
| 14 | `vanishing-gun`, `thunder-gun`, `field-turret`, `crystal-spire` | Smooth walls and lids, little between the large and the small forms |
| 15 | `arrow`, `ghost`, `night-owl` | Nearly black from below |

Soldiers, ships, buildings of both unions and giants are good enough: nothing of them is on the list.

## What was made better

**Parts of upgrades** (`tools/blender/models/upgrade_parts.py`, `game/UpgradeModels.cs`, `game/parts.gdshader`). 22 parts for 16 upgrades, all in one model with one picture of 1536 points, 2 MB together. The game cuts them apart and puts them on the units as before, so nobody has to change a vehicle for them. Each has a shape for near and one for far; the far one is drawn from 62 m on (40 to 50 m for what is small). Triangles on one vehicle or man:

| Upgrade | Before | From near | From far |
| --- | --- | --- | --- |
| Sun Dishes | 270 | 2417 | 327 |
| Arc Rounds | 1120 | 2452 | 812 |
| Fire Shells | 880 | 2966 | 748 |
| Shock Shells | 500 | 1344 | 254 |
| Marker Shells, Salt Shells | 1688 | 3496 | 532 |
| Sky Flares | 928 | 1512 | 416 |
| Blast Plates | 352 | 3110 | 800 |
| Spare Parts | 264 | 2064 | 342 |
| Water Jets | 360 | 2016 | 134 |
| Repair Arms | 332 | 1083 | 431 |
| Dust Wheels | 384 | 1392 | 324 |
| Leaf Nets | 396 | 1936 | 440 |
| Wing Drones | 936 | 1715 | 532 |
| Swim Vests, each man | 564 | 590 | 108 |
| Shield Packs, each man | 464 | 712 | 82 |

From far ten of them have fewer triangles than before. Blast Plates have more than twice as many, because they are bricks now, and Sun Dishes, Spare Parts, Repair Arms and Leaf Nets a little more.

**Models.** Triangles of the four levels and KB of the files; levels 2 and 3 are what one sees from the normal height.

| Model | Before | Now |
| --- | --- | --- |
| `bulwark` | 6989, 5424, 2173, 746; 1240 KB | 7092, 5507, 2080, 749; 1295 KB |
| `thunderhead` | 5445, 4191, 1541, 721; 1009 KB | 6250, 4807, 1503, 723; 1195 KB |
| `splinter` | 2425, 2299, 1107, 548; 680 KB | 3045, 2385, 1081, 548; 775 KB |
| `storm-glider` | 5155, 4679, 2181, 635; 776 KB | 6085, 5090, 2181, 635; 888 KB |
| `zeppelin` | 5867, 4618, 1857, 833; 993 KB | 6935, 5434, 1857, 833; 1168 KB |
| `colossus` | 9386, 7338, 2896, 1140; 1575 KB | 10802, 8470, 2916, 1158; 1865 KB |
| `gull` | 2076, 1676, 1166, 659; 537 KB | 2916, 2273, 1166, 659; 732 KB |
| `carrier-hunter` | 7562, 5905, 1974, 1284; 1287 KB | 8426, 6593, 2030, 1340; 1434 KB |
| `lenj-boat` | 274, 264, 140, 60; 102 KB | 988, 764, 140, 60; 216 KB |
| `static` | 7498, 6230, 2162, 900; 1318 KB | 8509, 6671, 2170, 900; 1471 KB |
| `drone-truck` | 4431, 3459, 905, 571; 794 KB | 4995, 3845, 905, 571; 963 KB |
| `coil-crawler` | 7063, 5491, 2114, 812; 1216 KB | 7696, 6025, 2114, 812; 1369 KB |
| `magnet-crane` | 5383, 4205, 1853, 828; 1133 KB | 5860, 4592, 1853, 828; 1237 KB |
| `crawling-bastion` | 7691, 6003, 2445, 1010; 1351 KB | 8331, 6521, 2432, 1010; 1481 KB |
| `furnace` | 6374, 4962, 1907, 632; 1134 KB | 6738, 5276, 1907, 632; 1242 KB |
| `vanishing-gun` | 1765, 1765, 1005, 481; 473 KB | 2918, 2918, 1101, 481; 693 KB |
| `thunder-gun` | 3074, 3074, 2247, 1385; 809 KB | 4232, 4232, 2247, 1385; 1034 KB |
| `field-turret` | 1089, 1089, 581, 565; 327 KB | 1412, 1412, 581, 565; 383 KB |
| `crystal-spire` | 1116, 1116, 666, 380; 521 KB | 1497, 1497, 666, 380; 678 KB |
| `arrow` | 2213, 2213, 848, 302; 382 KB | 2346, 2346, 856, 302; 404 KB |
| `ghost` | 2200, 2016, 508, 468; 274 KB | 2376, 2140, 496, 456; 305 KB |
| `night-owl` | 4038, 4038, 1902, 348; 685 KB | 4735, 4735, 1994, 348; 792 KB |


**All paint at once.** `unit.gdshader` and `building.gdshader` cut off everything brighter than three quarters, so the wear, seams and dust that Blender had measured were lost in the fields of the side's colour and on white coats. Now they reach up to full brightness. The colour as a whole is the same: pictures of four models differ by less than 1% on average.

Looked at again from the normal height (distance 205), before and after, each time with ten units and five buildings of both sides (`design/shots/close-ups-coat.jpg`, before above, after below; day, night, snow):

| | Blue: brightness, colour | Red: brightness, colour |
|---|---|---|
| Day | 45.8 → 43.7, 0.84 → 0.83 | 94.5 → 93.8, 0.56 → 0.56 |
| Night | 64.1 → 59.9, 0.81 → 0.81 | 51.7 → 49.5, 0.75 → 0.74 |
| White Sea (snow) | 67.7 → 67.2, 0.59 → 0.59 | 56.3 → 55.0, 0.67 → 0.66 |

Measured over all points that are clearly blue or red; brightness goes from 0 to 255, colour from 0 (grey) to 1. By day and in snow these points also hold some ground, sea and shade. Nobody becomes paler: the sides are 1 to 7 % darker and as strong in colour as before. By eye the two sides are told apart as easily, in all three.

Before and after of five of the second round: [close-ups-second-round.jpg](../design/shots/close-ups-second-round.jpg).

**Spruces and larches.** The dark cone inside was nearly as wide as the boughs, with needles so small that they shimmered: from near a lampshade. From near it is slim, dark and torn now, and the boughs are broader. As many triangles as before, and nothing changed from 98 m on.

## Decided

- **Wheels in the air stay.** A steeper tilt was tried on paper at 160,000 places of four maps: slopes that are steep and free to drive on are less than 0.3% of them, and there the gap stays the same. It comes from vehicles that reach over the edge of a cliff. Only the rules could keep them away from it.
- **Upgrades throw shadows in the photo mode only.** In a battle nobody would see them.
- **The parts are no units.** They have two levels and are read on their own, because `UnitModels.LoadLevels` wants a last level. The first try went through it, and every match stopped at the start.
- **Many small shapes in one model** crashed Blender while it laid out the picture. From 300 shapes on `kit.py` puts them in a block and not in a row.
- **Colossus and Zeppelin are 18% larger as files** and not 15%. They are few, and the large even fields needed real edges.
- **The four guns grew most from near** (`vanishing-gun` by 65%, `thunder-gun` by 38%): they had the fewest triangles of all defences, and one stands alone on its place. From the normal height three of them are as before and `vanishing-gun` has 10% more.
- **Aircraft show the colour of their side from below too.** `arrow`, `ghost` and `night-owl` were black there, and nobody could tell whose they were. From above nothing changed.
- **Pictures for the cards of buildings: take a few units with them.** A building wears the paint of the unit before it, and a gun that rises needs some seconds. `MODELS=halberd,bulwark,panther,vanishing-gun`, then put the pictures of the others back.
- **One cab for three trucks.** `cab_fittings()` in `soviet_units.py` puts doors, mirrors, rivets, a step and frames of the windows on `thunderhead`, `static` and `drone-truck`. `nose()` in `soviet_vehicles.py` does the same for the front of `coil-crawler`, `magnet-crane` and `furnace`.
- **`drone-truck` is 21% larger as a file.** Its boxes had no detail at all, and it stays one of the smallest trucks.
- **Still plain, and left so:** the front deck of `crawling-bastion` and the upper half of the nose of `magnet-crane`, which its magnet mostly hides.
