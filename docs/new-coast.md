# New coast: a map from a number

"New coast" stands among the maps in the set-up. The game draws the land itself, from one number, in a few seconds, and it is meant to be as beautiful and as fair as a map made by hand. Send a friend the number, and they stand on the same beach.

![A chain of islands at Ebb](../design/shots/new-coast-isles.jpg)

![Six coasts, each at Ebb and at Flood](../design/shots/new-coast-plans.jpg)

## What the player sees

The card shows the coast as a small map with its start places. One button draws another one. The number can be typed in. Each coast has a made-up name, put together from letters alone, so that no language needs a translation for it. A coast has 4 or 8 start places: an even number gives 4, an odd one 8. The game picks a number with room for the players of the match. Five to eight who all play for themselves get a volcano or a lagoon, where everybody has two neighbours; the long coasts come by themselves only when there are teams. When players or teams change and the coast does not suit them any more, one that chance has drawn gives way to another. One whose number was typed stays, whoever plays. Whoever types a number in gets exactly that coast. Two players start on neighbouring places, allies on the same shore. Every fifth day from January 9, 2027 the daily challenge is on a coast.

## Eight stories

Each coast begins with a story, and the land follows from it. No two stories have the same plan.

| Story | What the land is | The great fortress | What the tide does | Climates |
| --- | --- | --- | --- | --- |
| Volcano | An island around a crater. Ridges of lava run down to black beaches | In the crater | Fills the crater; the beaches at the foot of the ridges are ways around them only at Ebb | ash, coral |
| Strait | Two mainlands with the sea between them | On an island in the strait | Joins the island to one shore. The ships pass it on the other side. Bars at both ends | storm, autumn, north |
| Bay | A long bay with mountains behind it, open to the sea on one side | One at its head, one on the island before its mouth | Leaves a wide floor of sand with one deep channel | coral, storm, ash |
| Chain | Islands of unequal size on a reef | On the island in the middle | Joins and parts all of them | coral, delta |
| River | It runs right across the land, bases on both banks | One at the mouth, one upstream | Fords | delta, desert, autumn |
| Peninsula | High land before a mainland, harbours on the outside | One on the cape, one at the neck | Opens beaches below the cliffs, with vents and salvage on them, and the small forts from the water. The ways over the land stay as they are | autumn, storm, desert |
| Fjord | Snow and mountains, deep water between | One at its head, one before its mouth | At Ebb there is ice on both sides of the open channel that carries tanks; at Rising it breaks | north |
| Lagoon | Desert around a salt lagoon | In the middle of the salt | The salt is the fastest ground, until the water comes | desert, coral |

The table tells of coasts for four. For eight the volcano and the lagoon are the same ring, only larger. On all others the water is twice as long, with two smaller fortresses, each in the middle of four bases, and a range of hills between the two halves.

## How a coast is made (src/NewCoast)

1. **The drawing** (`Sketch.cs`, `Story.cs`). Fair is not what looks alike but what is alike for everybody. Four bases stand at the corners of a cell, two on each side of its axis: each has a neighbour on its own shore, with a small fort between them, and one across. What the axis is makes the story: a strait, a river, the spine of a peninsula. The drawing is made flat, then bent like a river and turned. The volcano and the lagoon are rings that are stretched and sheared. A drawing costs a tenth of a millisecond, so hundreds are thrown away before one is worth making land of.
2. **The land** (`Raise.cs`, `Rain.cs`). Shores from noise that pushes the coordinates about; hills, on which rain then falls and cuts valleys; rivers; creeks in the flats, which find their way to deep water as real ones do; a hill for each base with two ramps, a low cliff around it and a harbour with deep water at every tide.
3. **People** (`Raise.People.cs`, `Stamps.cs`). Roads, fields, villages, woods, and the forts. The forts are those of tools/maps, made once in every style and direction by `tools/maps/stamps.py` and kept in `data/coast/forts.bin`. The gap in the wall of each small fort looks to the water: only the Ebb opens it.
4. **The judge** (`Measure.cs`, `Find.cs`). It counts as the rules do, in whole numbers, how many seconds everybody needs to everywhere. It lays vents and salvage where all have the same way to their own, and compares the ways to neighbours, forts, vents and by sea. The limits are those of `tools/maps/check_big.py`; what is wider for eight in a row stands under Decisions. A land that misses one is thrown away and the same story is drawn anew. The player never sees it. After ten such tries (five for eight players) the story becomes a strait, which nearly always succeeds: nobody shall wait half a minute for a chain of islands. After 24 tries the best one would be taken; that has not been seen yet.
5. **The painter** (`View.cs`). Colour, materials, plants and houses for each metre, only for the eye. It changes nothing for the rules.

**Whoever raises `Coast.Version` raises `OwnCoast.Version` too:** a drawing can lie on a new coast ([own-coast.md](own-coast.md)). The land of both comes from the same `Raise.cs`.

For everything else a coast is a map like the others: `MapFile.Coast.cs` gives the rules its plan and its ground, `Landscape` gives the game its picture.

**Matches together** (docs/together.md): only the title travels, and every computer draws the coast itself. When it is done it tells the host the print of its land (`Coast.Print`), and START rests until all prints are the same. Beside START stands who still draws, or who has another coast. The host types a number or draws by chance, as on the set-up. Only when a number has too little room for the persons at the table it is the next one: nobody is sent away by a number. The code of the coasts counts for `Pack.Rules`, so two versions that draw differently do not even meet.

## One number, one land, for ever

- The title is `New Coast VERSION.NUMBER`. Saves, replays and films keep only the title.
- **Whoever changes anything that makes another land from the same number raises `Coast.Version` by one.** An old save then says that it is from another version. `CoastLandTests` holds the print of one coast of each story and fails if the land changes. Colours and plants are free.
- Mac and Linux must count the same. The code uses only + − × ÷, roots and floor, which are exact everywhere, and its own sine and arc tangent (`Exact.cs`). A test looks for anything else. No result depends on the order in which threads finish. Four coasts were drawn on Intel and on an emulated ARM processor and were the same to the last millimetre; on a real Mac nobody has compared them yet.
- The speeds of the ground stand in `Measure.cs` once more on purpose: a change in ground.csv must not change the coasts that people have saved.

## Decisions

- **Plans that differ.** The first draft had one plan for all, a ring of bases with a fortress in the middle, in other colours. After three matches one would have known them all.
- **Only 4 and 8 start places.** Cells of four are fair by their shape. Six would need another shape, and five or six players have room on a coast for eight.
- **Wider limits for eight in a row.** Who lives at the end of a long coast is far from most others and has one neighbour less. So the best and the worst may be further apart there: the ways to all others 42% instead of 25%, to the second nearest start 40% instead of 25%, those of the ships to the second nearest 95% instead of 35% (Storm Coast has 89%), to the great fortress 35% for tanks and 37% for hovercraft instead of 25% and 30%, to the nearest vent of nobody 40% instead of 30%. Of those vents one may have twice as much within reach as another, else 1.7 times.
- **Those in the middle of a long coast get two fields of salvage more, close to home.** They have neighbours on both sides and are attacked from both. See Measured.
- **The ways slantwise between four bases are alike.** With one way of 890 m and the other of 640 the two at the blunt corners were near to everybody, everybody attacked them, and one of them won 11 of 12 matches or none.
- **What the first hovercraft sees is alike for all.** On Ember Island it decided duels, and here too: with the same driving time to its salvage one start had earned 500 from it after fifteen minutes and another 6700. Now the low vent, the first field of salvage and the home vent of each start lie together, and equally far as the crow flies.
- **The ways into a base are its two ramps.** At first the edge of the hill was soft and tanks climbed it anywhere, past the turret at the front. Now it is a low cliff.
- **Harbours are coves**, longer than wide and crooked. The fleets begin in them, out of reach of the one across.
- **The names of forts and vents are those of the maps made by hand.** They are good, and every language has them.

## Measured

December 28, 2026, with the balance of that day. 32 coasts, numbers 32 to 63, Medium computers, everybody against everybody (`teams 1v1v1v1 12 Medium` and `teams 1v1v1v1v1v1v1v1 6 Medium`, other seeds on each coast).

| | Matches, finished | Minutes | Wins from start 1, 2, 3 ... | Even would be |
| --- | --- | --- | --- | --- |
| 16 coasts for four | 192, 187 | 26.5 | 54, 38, 48, 47 | 47 |
| 16 coasts for eight | 96, 80 | 34.4 | 11, 8, 9, 15, 15, 3, 5, 14 | 10 |

- **Four places are even over all coasts, but not each coast for itself.** Before the ways slantwise were alike it was 54, 35, 63, 34. Coasts with one strong start are still among them: on 38, a chain of islands, start 1 won 9 of 10, on 60, a fjord, start 2 won 7 of 12. With the start places numbered another way the same land gave part of these wins to others, so it is partly the land and partly who attacks whom.
- **Weak for eight: starts 2, 3, 6 and 7, in the middle of a long coast.** On the 12 long coasts they won 14 of 62 matches; 31 would be even. Two more fields of salvage gave them more money and hardly more wins (12 of 64 before). So a long coast comes by itself only when there are teams: each side has two ends and two middles.
- **Eight on rings are even as far as 96 matches can say** (33, 47, 49, 63, 65 and 79, with the computers that finish their enemies): 7, 14, 13, 10, 8, 8, 9, 10 of 79, chi² 4.3 at 7. Start 6 won only once in the first 48 and 7 times in the next 48, where 5 would be even: that was chance. 17 of the 96 were not over after 45 minutes, where they are stopped.
- **4 against 4 on long coasts**: 16 matches on eight coasts, 15 finished, after 24 to 38 minutes. One side won 6 and the other 9. The sides sat on changing places, so this says that such matches end well and are not one-sided, and no more.
- **The game's own check** (`check`) finds nothing on 28 of the 32. On 46, 52 and 62 some neighbours are 111 to 118 s apart, and 110 is its limit; on 39 one harbour has 7 places for a shipyard, and it wants 8.
- **Time to draw** on four cores: most coasts 1 to 5 s, the longest about 10 s, and about 1 s more for the picture. 28 of these 32 coasts needed one or two tries. 39 became a strait because its chain of islands did not succeed.
- Not measured: `pairs`, the race for vents, Hard and Admiral, and the same number of matches on maps made by hand.

## Tools

- `dotnet run -c Release --project src/SpeedTest -- check "New Coast 1.24"`: the land as the rules see it. `teams` and `pairs` take it as `"map=New Coast 1.24"`.
- `tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME" 1280x720 --map="New Coast 1.24"`: pictures.
- `tools/maps/stamps.py`: makes the forts anew, when a style changes. That changes the land: raise the version.
