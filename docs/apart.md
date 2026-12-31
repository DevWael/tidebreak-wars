# Who is who in a crowd

Does one know the vehicles apart from the height at which people play? `tools/apart.py` measures it.

## How it is measured

- `--apart=FOLDER --plan=FILE` (`game/KnownApart.cs`) puts up a mixed battle on a real coast, lets both sides fight for 2.5 seconds and takes the picture at 205 m and at 130 m, 1920 × 1080, High. It writes down where each unit stands in the picture.
- Six battles: 20, 40 and 80 units by day, 40 by night, in snow and in a storm. All 35 vehicles come equally often, with some men and aircraft. Any kind fights on either side, so nobody can guess the side from the kind.
- `tools/apart.py sheets` marks up to 20 units in each picture with four corners. A fresh judge has seen only the pictures of the menu, and says for each mark which kind it is and which side. One judge for each height, so that the nearer picture does not help.
- `tools/apart.py count` compares.

## First measurement

| | Marks | Kind right | Side right |
| --- | --- | --- | --- |
| Vehicles, 205 m | 89 | 87 % | 99 % |
| Vehicles, 130 m | 89 | 84 % | 100 % |
| Men, 205 m | 17 | 59 % | 94 % |
| Men, 130 m | 17 | 94 % | 100 % |
| Aircraft, 205 m | 11 | 82 % | 100 % |
| Aircraft, 130 m | 11 | 73 % | 100 % |

The goal (kind 80 %, side 95 % at 205 m) is reached for vehicles before anything is changed. Each kind was marked only one to three times at each height, so the share of a single kind says little.

![All 39 wrong answers](long-run/apart-wrong-1.jpg)

What was wrong for vehicles, 26 answers of 178, sorted by looking at each picture:

- **Something lies over it, about 21**: flames on its own roof (Markhor, Skiff Lancer, Chameleon), an explosion or thick smoke (Refractor, Lightkeeper, Mirror Tank, Sun Chariot, Halberd, Panther), the Zeppelin (Mule, Colossus, Base Carrier), trees (Gold Crawler), another unit (Crossing Rig, Gold Runner).
- **It looks like another, about 5**: Halberd for Bulwark, Halberd for Panther, Thunderhead for Drone Truck, Lightkeeper for Chameleon (the star of its own shot covers its lens), Mule for Lightkeeper.

## Before the first shot

`tools/apart.py plan FOLDER --calm`: four pictures from 205 m with every kind three to five times, taken before the smoke. 144 marks, one fresh judge: **kind right 96 %, side 100 %**. Four of the six wrong answers were covered by a hit, lightning or trees; the Refractor and the Markhor were each taken once for the Lightkeeper. The Halberd was right four times of four. So the forms are clear, and **no vehicle was remade**: what mixes them up in battle is what lies on top.

## What was changed

- **A damaged unit burns at the edge of its stern when it is seen from high up** (`Battle.Hurt.cs`), at the edge farthest from the eye, because flames and smoke rise up the picture. The roof and the colour of the side stay free. Where the stern faces the eye the smoke is thin and goes off to the side. From near (below 100 m) it is as before, and so are ships and lost units.
- **Who stands below an airship shines through it** (`UnitModels.Beneath.cs`, `beneath.gdshader`): a faint form with a bright edge in the colour of its side, only where the airship covers it. For Zeppelin, Sky Carrier, Solar Ibis and Cloudbreaker, from 60 m up.

![Before and now: lightly, badly and nearly lost](long-run/apart-flames.jpg)

![Below an airship by day, at night and from 130 m; the last column has nobody below](long-run/apart-airship.jpg)

A judge of looks saw both before the last step. Flames, before and new: who is nearly lost 8 and 7, which kind and whose 7 and 8, believable 7 and 5; the judge preferred the old ones, because the new fire stood beside the hull. Airship: 6, 9 and 5, not to be shipped without a bright edge. Then the fire was moved back onto the stern, the smoke got a foot, and the edge was made. **No judge of looks has seen that last state.**

## Second measurement

New battles (`--seed=77`), 205 m only. The same battles were taken twice, with the old and the new effects: the same 118 units at the same places, one fresh judge for each.

| | Marks | Kind, old effects | Kind, new effects | Side, old | Side, new |
| --- | --- | --- | --- | --- | --- |
| Vehicles | 89 | 73 % | 76 % | 98 % | 100 % |
| Men | 17 | 76 % | 71 % | 94 % | 100 % |
| Aircraft | 12 | 92 % | 83 % | 100 % | 100 % |

- **The goal for the side is reached, the one for the kind is not in these battles** (76 % of 80 %). In the first battles it was 87 %. These are harder, whatever the effects.
- **The changes do not show in the numbers.** Three vehicles more of 89 is no more than luck. An earlier state of the new effects got 73 % in the same battles from another judge.

The 21 vehicles that were wrong with the new effects:

- **6: the flash of a hit or lightning** in the moment of the picture (Panther, Skiff Lancer, Furnace, Gold Runner, Mirror Tank, Markhor). It lasts about a tenth of a second, so a player sees the unit again at once; a still picture does not.
- **6: another unit** over it or close beside it. **2: below the Zeppelin**: the side is right now, but two forms that overlap there are not told apart. **1: thick smoke. 1: trees.**
- **5: hardly covered**: Lightkeeper twice, Thunderhead, Longhorn, Gun Truck. The Gun Truck was wrong three times of three here and right five times of five before the first shot.

![All 28 wrong answers with the new effects](long-run/apart-wrong-2.jpg)

## What it costs, and what is not proven

- 300 vehicles in battle, `--weigh=fight`, without the graphics card, with the new shapes: 4.36 ms of scripts in the middle of five runs (4.49 before). Drawn: 155 calls, 501,887 triangles, and 388,883 for shadows. With the new flames: 4.22, 4.35, 4.32, 4.31, 4.76, so 4.35 ms. No airship was in that battle.
- Not measured: the time of a real graphics card. The shapes below an airship read the picture and its depth, but only while somebody is below one.
- In motion: eight pictures, every second frame, about half a second, one airship by day over a vehicle of its own side: the shape stays steady. Longer flights were not watched.
- Not looked at: the renderer for old computers, and the airship over snow or in a storm.
