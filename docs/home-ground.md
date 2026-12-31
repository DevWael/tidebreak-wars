# The ground of the home

December 31, 2026. What a player builds on was one wide empty plain on all 13 coasts. Now each base has worn ways, a grain from near and from 205 m, and something that only this coast has.

![Sunken Harbour, Wadden Sea and Ember Island, before and now](long-run/home-first.jpg)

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

On all of them: wheel ways that lead to the harbour, the front, the nearest vents, the neighbour and the road, with pieces of older ones between them; soft rises that only the light shows; dry and moist places. The green plants in rows, which stood in every base with dark soil, are gone from the bases. Steep banks of earth have layers and crumbs instead of a stretched picture.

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

