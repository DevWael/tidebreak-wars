# Land one would like to walk on

January 1, 2027, for 0.34. Judges gave the land 6 on twelve of thirteen coasts. This is the work on what one sees between units and buildings: [home-ground.md](home-ground.md) and [coast-mistakes.md](coast-mistakes.md) come before it.

![0.33 on the left, now on the right: Amber Estuary, Salt Coast, Northern Fjords, Storm Coast](long-run/land-two-first.jpg)

Everything here is for the eye. No rule knows of it and no map file has changed: heights, ways, places to build, cover, sight, saves and replays are the same.

## What one sees

**From the height of play:** calm inside, rich at the edges.

- Where two kinds of ground meet there is a fringe of taller plants with a dark foot, here thick and there open.
- Fields have a ditch, and beside it the light earth that was dug out.
- Slopes have low steps, each with a light lip and a shaded side, so one sees how the land lies.
- Hollows are moist and crests are dry, as the heights of the map say.
- Tracks lead somewhere: wheels from a vent to the nearest road or the next vent, feet from a remembered place to the road.

**From near:**

- Short thick grass, and the tall tufts stand together, where the ground has long grass. Every fifth one is dry and has seed. On dry coasts all of it is straw.
- Stones lie in the ground: earth on one side, a crack or moss on the other.
- Twigs, dead leaves, roots under single trees, small flowers in the short grass.
- Puddles only where wheels have pressed a way down.
- The line that the last high water left is torn, with straw and bits of wood in it.

**One place on each coast that one remembers.** Small and old, on open ground beside the ways, and everybody drives over it. Large maps have it up to three times.

| Coast | Place |
| --- | --- |
| Bay of the Mount | Old stones, most of their ring gone, and an oak in a meadow of flowers |
| Coral Isles | Clear pool in white sand, under palms |
| Ember Island | Warm spring in the crust that its water leaves behind, with a little steam |
| Amber Estuary | One old birch, and all its leaves on the ground |
| Northern Fjords | Ship of stones |
| Great Delta | Pond full of lotus, a boat and a shelter |
| Strait of Malacca | Spring between the palms, with stones to step across |
| Nile Delta | Board for an old game, three rows of ten, half under the sand |
| Salt Coast | Pale rose pool between heaps of salt |
| Storm Coast | What is left of a croft: two rooms, a tree in its lee, and nettles |
| Sunken Harbour | Corner of a room, its floor made of little stones |
| Wadden Sea | Ribs of an old ship in their own pool |
| White Sea | Labyrinth of stones, half under snow |

![The places of Bay, Storm Coast, Estuary, Coral, Malacca and Nile Delta from the height of play](long-run/land-two-places.jpg)

## Where it is

| File | What |
| --- | --- |
| `game/ground_worn.gdshaderinc` | Moisture, steps, long grass, edges, tracks, roots, stones, twigs. One row for each coast at its top |
| `game/ground_place.gdshaderinc` | Paints the places |
| `game/LandPlan.Place.cs` | Looks for a spot, puts stones, trees and boats around it, draws the tracks, marks the shade of trees |
| `game/Undergrowth.cs` | The short grass, only while the camera is low |
| `tools/land_views.py` | The same views of every coast from 15, 60 and 205 m. `--sheet` puts before and now side by side |
| `tools/land_contrast.py` | How well units stand out from the ground |

`--no-places` leaves out the places, `--bare-home` all of it. `--landmap=FOLDER --places` prints where they lie.

## Decided

- **Painted once.** All of it is in the [pages of the ground](ground.md), so a picture needs not one look more: `ground_pages` 27 and `ground` 50, as before.
- **Plants in rows are gone** where nobody has sown. They stood on all dark soil outside of fields. Their triangles pay for a part of the short grass.
- **Nothing large in the middle.** From the height of play all large differences are weaker than in 0.33. The repair of the thread third-evening is in it.

- **No place is a mark.** Each of the thirteen was taken for a target, a vent or a place to capture when a stranger first saw it from 205 m: an even ring, a star, concentric lines, one bright round pool. Now no outline is whole, water has the colour of the land around it, and nothing stands at even distances. The rose of winds on Storm Coast went out and a ruined croft came. On Ember a path is a crack with fire in it, so none leads to the spring.
- **Small edges stay flat.** Low steps and old edges had their own slope for the light. At sunset they became black scraps that looked like cracks, and by day soot. They are weaker now, and from the height of play they are only painted.

## What a judge said

A judge who knew nothing saw each view twice side by side, 0.33 and now, with the sides mixed anew for each picture, 205 m first. 6 is decent, 7 is good, 8 is really beautiful. Second round, after the repairs:

| Coast | 205 m | Base, 60 m | Evening, 60 m |
| --- | --- | --- | --- |
| Bay of the Mount | 6.5 → 6.5 | 6 → 6 | 6 → 6.5 |
| Coral Isles | 6.5 → 7 | 5.5 → 6.5 | 6 → 6.5 |
| Ember Island | 6 → 6 | 6.5 → 6.5 | 6.5 → 6.5 |
| Amber Estuary | 5.5 → 7 | 5 → 6.5 | 6 → 6.5 |
| Northern Fjords | 6 → 6.5 | 5.5 → 6.5 | 6 → 7 |
| Great Delta | 7 → 7 | 6 → 6.5 | 6 → 6.5 |
| Strait of Malacca | 7.5 → 7.5 | 6 → 6.5 | 6.5 → 7 |
| Nile Delta | 7.5 → 7.5 | 6 → 6.5 | 6 → 6.5 |
| Salt Coast | 5.5 → 6.5 | 6 → 6.5 | 6 → 6.5 |
| Storm Coast | 6.5 → 7 | 6 → 6.5 | 6 → 6.5 |
| Sunken Harbour | 6.5 → 6.5 | 6.5 → 7 | 6.5 → 6.5 |
| Wadden Sea | 7 → 7 | 6 → 7 | 6 → 7 |
| White Sea | 7 → 7 | 6.5 → 6.5 | 7 → 7 |

Of 39 pairs 25 are better now, 14 equal, none worse. A part of the gain of Amber Estuary comes from the calmer leaves of the shared state. From 15 m the judge saw them in the first round only: the mean went from 5 to 6, twelve coasts are better and Nile Delta is equal.

**Units.** The same judge said for each pair where units stand out better: 23 times now, 15 times equal, once before (Salt Coast from 205 m). `tools/land_contrast.py` on eight coasts: the colour of a unit is as far from the ground as before (36.1 and 36.8), and the ground around it is quieter (7.0 and 6.4). Far through quiet went from 5.67 to 6.45; of 24 views 21 are better. Bay in the evening (6.29 and 6.21) and the base of White Sea by day and in the evening (10.82 and 10.40, 3.54 and 3.35) are a little worse. Ember, Great Delta, Malacca, Sunken Harbour and Wadden Sea were not measured.

## What it costs

`tools/costs.py`, calm base on Storm Coast, 0.33 and now:

| | Looks | Triangles | Corners | Drawings | MB between card and memory |
| --- | --- | --- | --- | --- | --- |
| High | 18.49 → 18.52 | 370 → 393 thousand | 660 → 697 thousand | 415 → 427 | 729 → 729 |
| Low | 10.91 → 10.90 | 336 → 345 thousand | 602 → 615 thousand | 404 → 416 | 263 → 263 |

The budget has the same number of looks for each shader (`ground_pages` 27, `ground` 50). Bushes at the edges first cost 29 % more triangles, most of it for their shadows. Now each is drawn in its simplest shape without a shadow, its shade is painted, and there are half as many. **6 % more triangles on High and 3 % on Low stay**, so the rule "not above 0.33" is kept for looks and memory and missed for triangles. Battle, storm at night and village were not counted.

## Not reached, not proven

- **7 on every coast, 8 on three: not reached.** From 205 m eight coasts have 7 or more, and none has 8. Bay, Ember, Fjords, Salt Coast and Sunken Harbour stay below 7.
- The judge still names: a flaky patch of bare soil in the base of the Bay, moss like camouflage on Ember (as in 0.33), and weakly a mark in the pools of Coral, Salt Coast and Wadden Sea and in the croft of Storm Coast.
- White Sea, Nile Delta and Ember had a place that the judge took for a mark in the second round too. They were repaired after it and only the author has looked at them since; the floor of Sunken Harbour was bleached after the last picture.
- The bushes became simpler and half as many after the judge. Only Storm Coast was photographed again, before the halving.
- Nobody has looked at rain. The views from 15 m and of the open land from 60 m were not taken again after the last repairs.
- Nothing ran on a real graphics card. How long one page takes to paint was not measured, and the painter does more than in 0.33.
