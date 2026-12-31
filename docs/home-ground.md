# The ground of the home

December 31, 2026. What a player builds on was one wide empty plain on all 13 coasts. Now each base has worn ways, a grain from near and from 205 m, and something that only this coast has.

![Five coasts from 205 m, before and now](long-run/home-now.jpg)

![Four coasts from near, before and now](long-run/home-near.jpg)

Everything here is for the eye. No rule knows of it, no map file has changed: heights, ways, places, saves and replays are the same.

## What one sees

| Coast | Its own |
| --- | --- |
| Sunken Harbour | The old town goes on under the sand: walls of houses, floors and streets of slabs, cracked soil, fallen columns at the rim |
| Wadden Sea | Ditches that wind and run together, puddles in the colour of the sky, water in the ruts, reeds |
| Ember Island | Black lava in ropes, moss, cracks with fire that breathe a little steam and glow at night |
| Great Delta | Paddies behind low dykes: stubble, new green, water |
| Northern Fjords, Storm Coast | Heather in broad drifts, stones, boulders |
| Amber Estuary | Leaves that have gathered in drifts, dry grass |
| White Sea | Snow in waves; the roads lose themselves in it and no longer end round |
| Nile Delta | Low dunes, scrub |
| Salt Coast | Crust of salt over cracked ground |
| Coral Isles | Sand between the grass, young palms |
| Bay, Malacca | Long grass, bushes, trodden places, puddles on Malacca |

On all of them: wheel ways that lead to the harbour, the front, the nearest vents, the neighbour and the road, with a piece of an older one between them; soft rises that only the light shows; dry and moist places. The green plants in rows, which stood in every base with dark soil, are gone from the bases. Steep banks of earth have layers and crumbs instead of a stretched picture.

## Where it is

| File | What |
| --- | --- |
| `game/ground_home.gdshaderinc` | Paints it into the [pages of the ground](ground.md), once. The tables at its top have one row for each coast |
| `game/LandPlan.Base.cs` | Where ways, ditches and cracks run, and where small things lie |
| `game/HomeStyle.cs` | What lies about on each coast |
| `game/Battle.Home.cs`, `Effects.Home.cs` | Steam and light of the cracks on Ember |
| `tools/home_sheet.py` | Puts before and now on one sheet |

`--bare-home` leaves all of it out, to compare. `--home-kinds` prints what the rules call the ground around the first base.

## Decided

- **Painted, not put up.** Nearly all of it is in the pages, so it needs no further look for a point of the picture.
- **It makes way.** Small things go by the marks in the ground when somebody builds (`land.gdshader`), bushes and palms by `Scenery.MakeRoom` and `DriveOver`. A building closes a crack.
- **Within 33 m of the middle nothing stands,** and what is large lies at the rim.
- **No red on Ember.** The first lava was red from above and looked like the enemy, and like ground that burns a tank. Now it is black, and only few cracks glow.
- **Outside of a base there is a breath of it** (0.42), so that no base is a disc.
- **Ice, water and what floods** are left alone.

## Judged

Two judges, one after the other, each with a clean head, saw all 13 coasts from near and from 205 m at noon, before and now side by side, without being told which is which. Means, 0 to 10:

| | Land, before | now | Own, before | now | Calm, before | now | Better |
| --- | --- | --- | --- | --- | --- | --- | --- |
| First judge | 4.1 | 6.5 | 4.8 | 7.2 | 8.2 | 6.5 | now, on all 13 |
| Second judge, after repairs | 3.6 | 6.1 | 5.4 | 7.2 | 7.8 | 6.5 | now, on all 13 |

After the first one: no weave and no grid of dots from above, ways that no longer make a star, three small fires instead of five long ones, creeks that join, fewer pools, weaker waves in the snow. After the second one: quiet parts between full ones, so that small stones and tufts are no pepper, and no ghost of the old roads on the White Sea. **Nobody has judged that last repair.**

## What it costs

- **For each point** of the calm base at High: 18.49 looks into pictures against 18.44 without it (`tools/costs.py`, `--more=--bare-home`), 0.3 % more. The shader of the ground is untouched.
- **What stands there:** 369,000 triangles against 340,000 and 413 drawings against 394 in the same view. The fullest view of all maps has 626,927 of 650,000 triangles (Malacca).
- **Loading:** the way to another map stays below its limit of 1,250 MB.

## Not reached, not proven

- **Land 7 on every coast is not reached:** 6 on twelve, 7 on the Wadden Sea.
- **Calm is about one and a half lower** than on the empty plain, though not below 6 on the whole. Ember is the lowest (5): cracks with fire can look like ground that burns.
- **It is flat paint.** Heather, slabs and creeks have no height, and from near one sees it. That needs real shapes.
- On the Wadden Sea a creek may look like a barrier. It is none.
- The steep bank beside the base of Sunken Harbour is still a soft smear from near.
- How long the graphics card paints a page now: only counted in pictures without a graphics card. If a jump of the camera is slow on the Mac, lower `EachPicture` in `GroundPages.cs`.
- Evening and storm were not looked at, night on five coasts only.
- The simple renderer and a camera under water show the ground as it was, but with the small things on it.
