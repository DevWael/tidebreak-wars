# Villages that somebody lives in

January 1, 2027, for 0.35. Step D8 of [the long run](long-run.md). Before it: [rich-land.md](rich-land.md) for the land, [life.md](life.md) for its people.

Everything here is for the eye. No rule knows of it and no map file has changed: where a house stands, how large it is, which way it looks and what it holds are the same. So are saves, replays and matches.

## What one sees

**Each coast builds as its people do.** 52 new houses, four for each coast. No two roofs of a coast are alike, because the roof is what one sees from the height of play.

| Coast | Houses |
| --- | --- |
| Bay of the Mount | Beams over granite, the cider shop with its stair tower, the long farm under reed, granite with a stair outside |
| Storm Coast | White cottage with a roof tied down by ropes, the grocer, a farm in a row behind its wall, the sailmaker |
| Wadden Sea | Long house with a pointed gable, the great farm with one roof like a hill, the fish smoker, the captain's house |
| Northern Fjords | Red house on posts at the water, storehouse on stones under grass, yellow house with a carved gallery, three boat sheds |
| Ember Island | Row of gables under turf, house of corrugated iron, house half in the earth, black boards with a green roof |
| Amber Estuary | Red farmhouse with a glass porch, bath house with boards to the water, granary, baker |
| White Sea | House of logs with painted frames, house and barn under one roof, net shed, shop |
| Great Delta | Three narrow town houses, house of three bays with a lotus pond, hut over the ditch, rice merchant |
| Strait of Malacca | House with a stair of tiles, house with horns, shop with a covered walk, fisher's house over the water |
| Coral Isles | Rice barn like a horseshoe, house with a high hat, shop with a veranda, boat builder's roof |
| Nile Delta | Mud brick with straw and corn on the roof and a tower for doves, two vaults in pale blue and pink, ochre farm around a yard, white baker and grocer. Between the houses a ditch with green beds |
| Sunken Harbour | Stone house with three arches and a red roof, fish market under vaults, rooms between old columns, white steps with a blue dome |
| Salt Coast | House with a wind tower, merchant's house with bays of wood, huts of palm fronds, coffee house with a round tower |

**In the streets:** paths from door to door down to the well and the water, a market around the well, under large cloths in the south, ovens, nets on lines, boats under repair, tables with fruit, fish and cloth, rugs, tea tables, sacks, firewood, flower pots, yards with walls, hens, and a dog that sleeps before its door. Shops have their signs in the writing of the coast.

**A day.** In the morning every hearth smokes and some people sweep. At noon they are at the market. In the evening one house after the other lights its lamps, then the street lamps, and the lamp on the tower. A match whose light stays the same has hours too: eight minutes for a day.

**When the war comes** open doors fall shut, people run in, and the lamps go out one after the other. When it has been quiet for a while, the first who come out have brooms.

## Before and now

![Six villages from 60 m, before on the left and now on the right](long-run/villages-before-now.jpg)

![Evening on Storm Coast, the same street 15 seconds after a shot, evening on the Nile, and the signs of a bakery and a grocer](long-run/villages-evening.jpg)

![All 13 villages on one sheet](long-run/villages-all.jpg)

![Six villages from 205 m](long-run/villages-high.jpg)

Each in the same second of the same match, made with `tools/village_views.py`.

## Decided

- **No house moves and none turns.** What makes a village of them is the ground between: each door has a path to the nearest neighbour who is closer to the well. That is how villages grow, and the map decides it.
- **Only four houses for each coast, in a file of their own.** A match loads those of its coast and no others.
- **Doors and flues are measured, not guessed:** `tools/blender/doors.py` writes `game/LandDoors.cs` from the same words that make the houses. So smoke comes out of chimneys and doors open where doors are.
- **Strait of Malacca, Wadden Sea and White Sea have no houses inside of the map,** and the rules stay as they are. Their villages stand beyond the edge, where one sees them and nobody drives. Now they have doors, smoke, lamps and people too. At Malacca they stand on posts in the water, and there nobody walks.
- **Paths come before things,** for from the height of play they are what makes a village of houses. Through grass a path is bare earth and a little lighter than the grass. On the almost white sand of the Salt Coast and Sunken Harbour it is the firm darker ground below, as on the roads, because lighter feet on light sand did not show.
- **Beyond the edge of the map a village has a clearing in the wood.** Inside the map no tree has moved.
- **No sign of a faith** on any house ([countries.md](countries.md), Respect). The hall of each village, with its dome or its tower, stays as it was and has a lamp in the evening.
- **Small things end at 225 m from the camera.** From the height of play a village is roofs, paths and trees.
- **Things in the street are 1.2 times as large as life,** as people are 1.3 times.
- **Clothes have more quiet colours,** another set for the Nile, the Gulf and the south. None is the blue or the red of a side.
- **Nobody sweeps up anything bad.** They sweep dust before their doors, and nobody is ever hurt.

## Where it is

| File | What |
| --- | --- |
| `tools/blender/models/land_homes.py` | The houses: `make.py land-home-nile` and so on |
| `tools/blender/models/land_street.py` | What stands in the streets: `make.py land-street` |
| `game/LandStyle.cs` | Which houses and things each coast has |
| `game/LandPlan.Street.cs` | Paths, market, landing, yards |
| `game/LifePlan.Village.cs`, `LifeView.Village.cs` | Doors, smoke, hens, dogs, sweepers, the hours of the day |
| `tools/village_views.py` | The largest village of each coast from 60 m and 205 m |

## The judge

A fresh judge who knew nothing saw 26 pairs, two for each coast, one above the other in an order drawn by lot for each pair: from 60 m and from 205 m. For the villages beyond the edge the near picture is from 102 m, because the camera stays over the map.

| | Now | Before | No difference |
| --- | --- | --- | --- |
| Near | 12 | 1 (Strait of Malacca) | 0 |
| Far | 12 | 0 | 1 (Strait of Malacca) |

Of the 24, four were sure (Nile Delta and Salt Coast near, Sunken Harbour near and far) and six had the lowest mark, four of them from 205 m: from there the gain is real but quiet. The judge called Storm Coast, Nile Delta and Great Delta the best, and White Sea, Strait of Malacca and Bay of the Mount the weakest.

What the judge disliked, and what was done after the verdict. Nobody has judged these repairs:

- Ditch and beds on the Nile lay there like carpets: now the ditch bends, the banks are wider and of mud, and the beds differ in size and are less green.
- Paths ended like stains: their edges are softer.
- A brown ball in the street, a round stack of firewood, is now two rows of logs. Nets on lines are green and no longer red. The red panel in the Great Delta that the judge named is older than this work, and it stays.

Left as it is: the houses of White Sea stand so close that roofs touch, for the map puts them there. Strait of Malacca has no landing stage and no boats of its own. The court of the Bay is wide and empty, because there is an ether spring in it that armies fight for.

## Costs

`--weigh=village` on Storm Coast, 640 x 360, the state before this work against the state that the judge saw:

| | Before | Now |
| --- | --- | --- |
| Triangles of the picture, High | 239,702 | 238,609 (-0.5 %) |
| Triangles of the picture, Low | 208,958 | 208,509 (-0.2 %) |
| Triangles of the shadows, High | 301,577 | 302,071 (+0.2 %) |
| Drawings, picture and shadows, High | 258 and 374 | 264 and 379 |
| Pictures in the memory of the card, High | 996 MB | 1005 MB |

On the Nile Delta, High, with the repairs after the judge and the newest shared branch in it: 415,401 triangles against 410,734 (+1.1 %), 621,618 against 624,655 in the shadows (-0.5 %), 289 drawings against 277 and 348 against 342. `--budget` passes.

The new models and their pictures are 13.4 MB together. A match loads those of its own coast and the things of the street, 1.7 MB.

## Not proven

- **Looks for each point** were not counted for a view of a village: the counting ran out of memory on this machine.
- **No real graphics card** has shown this, only the software renderer.
- **Triangles were counted on Storm Coast and the Nile Delta,** on the other eleven coasts not.
- **The parts `rules` and `languages` were stopped:** together they take more than 20 minutes here. Nothing under `src/` or `data/` and no text has changed.
- **Nobody has judged the last repairs,** and most pictures of the sheets are from before them.
- **Boats and the tide** are as they were; nothing was added to them.
- **Lamps one after the other** were seen in pictures of single moments, never as a film.

## Tests that passed

`alive`, `bases`, `budget`, `companions`, `evening`, `fast`, `film`, `friends`, `gameplay`, `gold`, `houses`, `land`, `life`, `nature`, `night`, `photo`, `places`, `replays`, `rising`, `scenes`, `size`, `survival`, `together`, `weather`. Two of them learned something: `life` looks for shut doors and for somebody who sweeps after the fight, and `nature` knows the clearings beyond the edge and insists on every tree inside the map. After the newest shared branch was joined only `evening`, `fast`, `gameplay`, `houses`, `land`, `life`, `nature` and `scenes` ran again.
