# Land one would like to walk on

January 1, 2027, for 0.34. Judges gave the land 6 on twelve of thirteen coasts. This is the work on what one sees between units and buildings: [home-ground.md](home-ground.md) and [coast-mistakes.md](coast-mistakes.md) come before it.

![Storm Coast and Sunken Harbour, before and now](long-run/land-two-first.jpg)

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
| Ember Island | Warm spring in the rings of what its water leaves behind, with a little steam |
| Amber Estuary | One old birch, and all its leaves on the ground |
| Northern Fjords | Ship of stones |
| Great Delta | Pond full of lotus, a boat and a shelter |
| Strait of Malacca | Spring between the palms, with stones to step across |
| Nile Delta | Board for an old game, three rows of ten, half under the sand |
| Salt Coast | Rose red pool with white rims |
| Storm Coast | What is left of a croft: two rooms, a tree in its lee, and nettles |
| Sunken Harbour | Floor of a hall, made of little stones |
| Wadden Sea | Ribs of an old ship in their own pool |
| White Sea | Labyrinth of stones |

None of them has a closed thin ring or a bright colour of a team, so nobody takes one for a target, a vent or a place to capture.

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

## State on January 1, 13:40 UTC: not finished

- No judge has seen it yet, so there are no marks.
- The state before the last two repairs was photographed on ten coasts. Sunken Harbour, Wadden Sea and Salt Coast are missing in it, and rain on all of them.
- The labyrinth of White Sea and the spring of Ember Island still look a little like a target from 205 m. The home of the Bay is still plain from 60 m, and in the fjords the long edges are too dark from 60 m.
- `land`, `nature` and `budget` passed on an earlier state of this day, before the groups of bushes and the tracks. `tools/costs.py`, `tools/land_contrast.py` and the time to paint a page are not measured yet.
