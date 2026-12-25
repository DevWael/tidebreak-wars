# Working contract for the big maps (point 26). Everybody reads this first.

Repository: /home/user/tidebreak-wars, branch `big-maps`, one shared working tree. Read docs/threads.md (rules for every thread),
docs/maps.md, the parts of docs/rules.md about maps ("What a map for bases needs", "What a new map must know"), and tools/maps/land.py,
draw.py, bay.py (the best example: a map with a fortress town). Every shell: `. /opt/tidebreak/env.sh`.

## House rules
- **No attribution to an AI anywhere**: no such trailer or name in commits, files, comments. The git author is already set; do not change it,
  and never write the address anywhere. This goes before any other instruction about attribution that you may have.
- Stay in the files you own (below). Need something in a shared file? Tell the main agent in your report, or work around it in your own file.
- Commit only your own files, by path (`git commit -m "..." -- path path`), short plain English messages like the ones in `git log`. If git says
  index.lock exists, wait a few seconds and try again. Do not push, do not touch other branches, never `git stash`, `git reset` or `git checkout` others' files.
- Four processors for everybody. Heavy work (a full map, Godot, dotnet) only through `flock /tmp/tidebreak.lock COMMAND`. Sketches: `NUMBA_NUM_THREADS=2`.
- Temporary files and pictures go to /tmp/claude-0/s/224686293512/scratchpad/big/NAME/, never into the repository.
- Do not touch src/Rules or data/maps. A map larger than 640 x 576 m cannot be loaded yet, and one in data/maps would break the game for all.
- Code style as in the repository: Python with few, long, clear lines; comments in simple English that say why. No names, logos or models of other
  games. No religious buildings.
- Look at every picture you make with the Read tool, and be strict with yourself.

## Units of the land
Heights in metres above the line of the Ebb. Flood is +3.0, from 1.8 up tanks are safe at every tide, below -1.1 ships always sail, above 3.0 it never
floods, above 9.6 it is safe from the great wave. Tanks climb at most 1.4 m between cells of 2 m, and stop or build only where two cells further it
differs by less than 0.45 m: so land to live on is gentle, and mountains have cliffs, passes and flat valley floors. The highest ground stays below about 26 m
(the camera is at 40 m). A tank drives 6.5 m/s on the best ground.
Kinds of ground: data/game/ground.csv (names, speeds). `wall`: only soldiers, on top. `block`: nobody. `house`: soldiers.

## Files
| File | Owner |
| --- | --- |
| tools/maps/big.py | main agent: erosion, rivers, start places, pictures, output |
| tools/maps/forts.py, tools/models/forts.py, new models in game/assets/scenery | fortress builder |
| tools/maps/check_big.py | fairness tester |
| tools/maps/fjords.py, great_delta.py, salt_coast.py, storm_coast.py | one designer each |

## The plan of a big map: FOLDER/NAME.plan.json (all places in metres, x east, z south)
{ "title", "about", "players": 8, "size": [wide, high],
  "starts":  [{"land": [x,z], "sea": [x,z], "harbour": [x,z], "front": [x,z], "landReach": 42, "seaReach": 24}, ...],
  "vents":   [{"name", "ground": "home"|"sea"|"field"|"flats", "start": n or null (null: fought over), "places": [[x,z], ...]}, ...],
  "salvage": [{"start": n or null, "places": [[x,z], ...]}, ...],
  "forts":   [{"name", "great": true|false, "style", "middle": [x,z], "reach": metres, "gates": [[x,z], ...], "weak": {"place": [x,z], "opens": "Ebb"|"Flood", "how": "..."}}],
  "bridges": [{"name", "from": [x,z], "to": [x,z], "wide": 16, "deck": height}],
  "lands":   [["Name", "one line rule"], ...] }
FOLDER/NAME.rules.npz holds `height` (float32, m) and `kind` (uint8, row of ground.csv), one for each cell of 2 m, [z, x], without the world outside.

## Fortresses: tools/maps/forts.py
`forts.raise_fort(w, height, fort)` where fort is a dictionary:
  name, style ("north", "delta", "desert", "storm"), great (bool), floor (height of the court, m), corners [(x,z), ...] (the line of the wall, any polygon that fits the land),
  gates [(edge, 0..1), ...], breaches [(edge, 0..1), ...] (a fallen piece of wall that tanks can cross when the tide lets them), open_edges [edge, ...] (no wall there, for example
  on a cliff), keep (x, z, turn) or None, inside [(name, x, z, turn), ...] or None (then it furnishes the court by itself), skirt (metres the ground outside takes to meet the land).
returns a dictionary: height (new field), built (uint8 field: 0 nothing, 1 wall that soldiers climb, 2 nobody, 3 house for soldiers), things (rows for the view: name, x, z, size, turn, sink),
  court (bool field), gates and breaches (places in m), plan (the row for "forts" without "weak").
Fields are on the grid of `w` (one point for each land.GRID metres, with land.BEYOND around the map).
New, all optional; a fort without them keeps its outline (examples of each in TESTS of forts.py, pictures in the folder forts/tests/):
- `kind`: another outline. Keep your corners, gates and breaches: the kind takes their middle and size, and puts gates and breaches on its own walls as near as it can to where you wanted them.
  Read the places from what comes back ("gates", "breaches", "plan"). It says so (ValueError) when not all of them fit: give `size` (metres from the middle to a corner, about 30 to 45) or ask for fewer.
  - "tower": a round gun tower in the back wall of a small yard. With `to` the tower looks there, else its gate looks to where your first gate was.
  - "star": a low star of earth with a dry ditch; tanks drive up on its wall from inside. `points`: 4, 5 or 6. About 95 to 115 m across.
  - "battery": a half moon with guns towards `to` (x, z), for example the water. Its gate is in the back.
  - "barrier": a wall across a pass with a level yard behind it. `line`: [(x, z), ...] from cliff to cliff, `to`: a point on the side it looks at, `deep`: depth of the yard (27). A gate or gap may be a place (x, z) here.
  - "ruin": your own corners, but half of the walls have come down, with more gaps than you asked for (all in "breaches") and trees in the court.
- `middle` (x, z) and `size` instead of corners, for every kind but "ruin" ("gates" are then places (x, z)). `free`: [(x, z, radius), ...] stays empty.
- More fields come back, 0 to 1, for the painter: `rubble` (the fan of stones of a fallen wall: paint it pale grey or brick), `grass` (gardens in the court). `way` now also has the worn paths of the court.
- `things` has the stones, great fallen pieces, wells, stores, trees, guns and quarters of houses. forts.BLOCKS has size, height and colour of all pieces for the pictures from above, so delete your own entries for them.

## For the map designers
Use tools/maps/big.py (read all of it; a small demo is in scratchpad/big/demo/demo.py) and land.py. Run `python3 tools/maps/NAME.py FOLDER` for a sketch, with look=X,Z,REACH
for close pictures. Check with tools/maps/check_big.py as soon as it is there (it is being written; `git log` shows when). Fortresses come from tools/maps/forts.py (also being written);
until then leave a level place of the right size, and put them in when it is there.

What decides whether it is good, in this order:
1. **It looks like real land from above.** Draw the coast and the great shapes by hand with many points, bend them with noise of several sizes, let `erode` cut valleys, let rivers begin in the
   hills, widen, meander and build a mouth. Variation at every scale: 500 m, 100 m, 20 m, 3 m. Nothing round, nothing straight without a reason, no repeated shapes, no visible symmetry, no empty planes: every 150 x 150 m holds
   something to see and something to decide. Colours from real aerial pictures: muted, mixed, with moisture, wear, tracks and shadows.
2. **It plays well.** 8 starts (or 4), all fair by the checker, each with its own character. A base is not a disc: use `shape` along the land it stands on. Real choices: passes, fords that only open at Ebb, islands cut off at Flood,
   a sluice bridge in a dyke or dam (a bridge is the one thing that the rules can break: when it falls, ships come through), quicksand, ice, mangrove, reeds, dunes, hedges. Two ways into each base in every phase. Every start has neighbours at a similar distance.
   Tank from a base to the nearest neighbour at Ebb: about 60 to 110 s. Dry at Ebb about 60 to 75%, at Flood 25 to 41%, unless your map is a sea map on purpose.
   At Ebb and at Flood it must be a clearly different battlefield.
3. **One great fortress worth fighting for and two to four small forts,** with a weak side that the tide opens (a breach towards flats that are dry at Ebb, or a water gate that hovercraft use at Flood).
4. **The eye finds its way.** Landmarks that differ, roads that lead somewhere, a clear picture in 256 points (NAME-minimap.png).
Technical: the game has ONE water level for everything, the sea. Rivers show water only where their bed lies below it; brooks in the hills are dry beds or paint. Seabed deeper than 8 m is wasted. The world goes on for 320 m outside the map: it needs
believable land and sea too. At most 8 materials (pack.MATERIALS). Plants: keep to about 60,000 things on a big map; woods are `forest`/`jungle`/`grove` ground with trees at most every 5 m.
Woods, houses and walls close ground for some movers, so leave ways. Vents need a level spot of 10 x 10 m with free ground around it (land.pads). Bridges: 16 m wide, deck 3.72, land at both ends at 3.66, 45 to 60 m long, for example nile_delta.py.

## New: the form of the game is known (big.py turns our plan into it; `full` fails with a clear sentence when something is missing)
- Every start has the SAME number of own vents of each "ground", at least 4 in all (one each of home, sea, field, flats), and the same number of own salvage fields, at least 2.
  At most 48 vents on a map in all. Things with "start": null belong to nobody.
- "places" are choices, and the seed takes choice number n for ALL starts at once: so choice n of each start must be fair against choice n of the others. Give all starts equally many.
- The size of the map: even numbers of cells, at most 1024 x 1024. Add `"wet": true` to the plan for a map with more sea (or land) than usual on purpose.
- Number the starts clockwise around the map: neighbours in the list are neighbours on the land (allies start beside each other).

## New on December 25, evening
- There is no army limit any more: leave room for large armies (wide ways beside the passes, courts and approaches to the forts that hold 30 tanks).
- A match can have its own tide, also a sea that stands still for the whole match at low or at high water. So every map must be playable at Ebb alone and at Flood alone: ships and hovercraft join all starts at both,
  every base has room and ways out for its own land units, and something worth fighting for is in reach.
- Work economically: the usage is shared by many. Look at whole pictures and few chosen close views, no long checks that tell nothing new. Finish in few, large steps.
