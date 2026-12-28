# New coast: a map from a number

"New coast" stands among the maps in the set-up. The game draws the land itself, from one number, in a few seconds, and it is meant to be as beautiful and as fair as a map made by hand. Send a friend the number, and they stand on the same beach.

## What the player sees

The card shows the coast as a small map with its start places. One button draws another one. The number can be typed in. Each coast has a made-up name, put together from letters alone, so that no language needs a translation for it. A coast has 4, 6 or 8 start places; the game picks a number with room for the players of the match, and two or three players start on neighbouring places.

## Eight stories

Each coast begins with a story, and the land follows from it.

| Story | What the land is | What the tide does | Climates |
| --- | --- | --- | --- |
| Volcano | A crater with the great fortress in it. Ridges of lava run down to black beaches | Fills the crater, and the beaches at the foot of the ridges are ways around them only at Ebb | ash, coral |
| Islands | One island for each base, on one great reef | Joins and parts all of them | coral, delta |
| Fjords | Snowy land around a sound | At Ebb the sound is ice that carries tanks; at Rising it breaks | north |
| Delta | Rice fields between arms of a river, with bridges | Floods the low fields and the bowl in the middle; the dykes stay dry | delta, storm |
| Cliffs | High land cut in pieces by wide sandy straits | The straits are roads at Ebb and sea at Flood | storm, autumn, desert |
| Estuary | A river comes into a bay | Two arms of deep water stay, the sands between them come and go | autumn, storm, north |
| Lagoon | Desert around a salt lagoon | The salt is the fastest ground, until the water comes | desert, coral |
| Bay | Fields and hedges around a bay | As in the estuary, with water meadows | storm, ash, delta |

## How a coast is made (src/NewCoast)

1. **The drawing** (`Story.cs`). Start places lie on a ring that is bent, stretched and sheared until nothing of a circle is left; the bases then move along it until each is equally far from its neighbours. The middle of the great fortress is where all are equally far away. This costs almost nothing, so thousands of drawings are thrown away before one is worth making land of.
2. **The land** (`Raise.cs`, `Rain.cs`). Shores from noise that pushes the coordinates about; hills, on which rain then falls and cuts valleys; rivers; creeks in the flats, which find their way to deep water as real ones do; a hill for each base with two ramps, a low cliff around it and a harbour with deep water at every tide.
3. **People** (`Raise.People.cs`, `Stamps.cs`). Roads, fields, villages, woods, and the forts. The forts are those of tools/maps, made once in every style and direction by `tools/maps/stamps.py` and kept in `data/coast/forts.bin`. The gap in the wall of each small fort looks to the water: only the Ebb opens it.
4. **The judge** (`Measure.cs`, `Find.cs`). It counts as the rules do, in whole numbers, how many seconds everybody needs to everywhere. It lays vents and salvage where all have the same way to their own, and compares the ways to neighbours, forts, vents and by sea. The limits are those of `tools/maps/check_big.py`. A land that misses one is thrown away and the same story is drawn anew. The player never sees it.
5. **The painter** (`View.cs`). Colour, materials, plants and houses for each metre, only for the eye. It changes nothing for the rules.

For everything else a coast is a map like the others: `MapFile.Coast.cs` gives the rules its plan and its ground, `Landscape` gives the game its picture.

## One number, one land, for ever

- The title is `New Coast VERSION.NUMBER`. Saves, replays and films keep only the title.
- **Whoever changes anything that makes another land from the same number raises `Coast.Version` by one.** An old save then says that it is from another version. `CoastLandTests` holds the prints of three coasts and fails if the land changes. Colours and plants are free.
- Mac and Linux must count the same. The code uses only + − × ÷, roots and floor, which are exact everywhere, and its own sine and arc tangent (`Exact.cs`). A test looks for anything else. No result depends on the order in which threads finish.
- The speeds of the ground stand in `Measure.cs` once more on purpose: a change in ground.csv must not change the coasts that people have saved.

## Decisions

- **Only 4, 6 and 8 start places.** With an even number each base has one neighbour behind a dry neck with a small fort and one behind the tide, and nobody has two of the same.
- **The ways into a base are its two ramps.** At first the edge of the hill was soft and tanks climbed it anywhere, past the turret at the front. Now it is a low cliff.
- **The deep water of a bay goes all around**, with fords that both tanks and ships can pass at Ebb: without it some fleets lay locked in half of the time.
- **The names of forts and vents are those of the maps made by hand.** They are good, and every language has them.

## Measured

MEASURED

## Tools

- `dotnet run -c Release --project src/SpeedTest -- check "map=New Coast 1.24"`: the land as the rules see it. `teams`, `pairs` and `room` take the same title.
- `tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME" 1280x720 --map="New Coast 1.24"`: pictures.
- `tools/maps/stamps.py`: makes the forts anew, when a style changes. That changes the land: raise the version.
