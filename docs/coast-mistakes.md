# What looked like a mistake on the coasts

January 1, 2027, for 0.33. Judges who do not know the game had named places that look broken: [long-run/coasts.md](long-run/coasts.md). Each was photographed again at the hour they named, with the newest ground and the light of the thread storms. Everything here is for the eye: heights, ways, places, saves and replays are the same.

![Before and now: banks, white grass, rock](long-run/mistakes-first.jpg)

## What was still there

| Coast | Place | Hour | State before this work | Cause |
| --- | --- | --- | --- | --- |
| Bay | Shore and harbour at Flood | all | There | A: edge of the shallows |
| Bay | Plots of sand in home and harbour | noon | Gone with the new ground of the home | |
| Coral Isles | Wood in the water | noon | Meant: mangroves | |
| Ember | Bright spots on the tips of sand | evening | There | C: light on the floor under shallow water |
| Estuary | White patches at the left border | all | There | D: rim of the ice |
| Estuary | Spot on dry land | evening | Gone with storms | C |
| Fjords | Yellow patches on walls and roofs | evening, night | Gone: only windows shine | |
| Fjords | Grass in the fortress, white | noon | There, new | C: dry ground that shines |
| Fjords, White Sea | Pattern in the ice from high up | all | There | D: one picture laid side by side |
| Great Delta | Glaring spots on dry banks | noon | There | C |
| Great Delta | Glaring spots on dry banks | evening | Gone with storms | C |
| Great Delta | Edge of the sand at the harbour | noon | The sand is gone, the bank looked like hay | B |
| Malacca | Brown bank | noon | There, and on all rocks | B: steep ground |
| Malacca | Dots in a grid | noon | Gone with the new ground of the home | |
| Nile Delta | Smooth ramp beside a rough cliff | all | There | B |
| Nile Delta | Straight edge of pale water | all | There | A |
| Nile Delta | Mesh from high up at the left border | noon | Meant: the foot of a pyramid, cut off by the edge of the picture | |
| Nile Delta | Edges in the sand at home | night | Gone with the new ground of the home | |
| Salt Coast | Beam cut off, streaks | evening, night | Softer with storms | Light: left to storms |
| Salt Coast, Sunken Harbour | Palms in rows | noon | A planted grove, as it is meant | |
| Storm Coast | White spot on the grass | noon | There | C |
| Storm Coast | White spot on the grass | evening | Gone with storms | C |
| Storm Coast | Moire and zigzag of the field | noon | Gone | |
| Storm Coast | Beam lies on the ground as a cone | night | There, weaker | Light: left to storms |
| Sunken Harbour | Dark smeared strips on slopes | noon, evening | There | B |
| Sunken Harbour | Milky light of the ships | evening, night | Weaker | Light: left to storms |
| Wadden Sea | Mud burnt out | evening | There: carpets of weed on it | C |
| Wadden Sea | Brown glow under water | evening, night | Light of a vent, as it is meant | |
| Wadden Sea | Moire on the ploughed field | noon | Hardly seen | |
| Wadden Sea | Creeks look like a barrier | all | There | E |
| White Sea | Roads end round and blunt | noon, evening | There outside of the first home | F |
| White Sea | Beam is a white streak on the ice | evening, night | There | D: white ice under a lamp |
| Malacca, Wadden Sea | Ships and tanks stick into each other | all | There | Where units stand is a matter of the rules |

## The causes, and what was done

- **A, the edge of the shallows.** Maps are made of cells of 2 m, so a shelf ran straight and had corners. The colour now winds up to 3.4 m out over the deep and fades over some metres (`SeaField.Shelves`). Below a dry bank the rim stays narrow. It never looks too deep where a tank can go.
- **B, steep ground.** The picture of the ground lies on it from above, so on a bank it was drawn out like hay. The painter now gives a bank a large shape first: a few layers, gullies between ribs, and a soft foot of fallen earth with a dark line where the sea reaches (`bank_at` in `ground_home.gdshaderinc`). Only then comes a little grain. Each coast has its own: clay and roots on Great Delta, layered sandstone on Nile Delta, rock with moss in the fjords. On gentle slopes the gullies are weak, or a low sun would make them black scratches. The pyramids of Nile Delta keep calm sides, so their courses of stone stay.
- **C, burnt white.** Dry grass and sand were as smooth as wet ones. Now only what is wet shines. Carpets of wet weed were mirrors in the low sun: these were the white spots on the mud of Wadden Sea. The light that dances on the floor of shallow water is weak in the evening, and pale sand keeps its colour in the low sun.
- **D, sea ice.** Its rim, some metres wide, is broken into small pieces. Its picture is pulled about, so no tile comes back from high up. Under a lamp it does not burn out.
- **E, creeks.** They are flatter and have fords: trodden mud across them, where the water is only a shine. The water goes on through them, or the creek would be in pieces.
- **F, roads in the snow** lose themselves bit by bit near a base. Where a road of White Sea ends on open land, snow has blown over it.
- **The middle of each coast** had 0.42 of the ground of the home, now about 0.74, more here and less there. So one no longer sees where a base ends.
- **Lines of foam on flat mud** looked like lines of height on a map. They are only on beaches now.

All of it is painted once into the pages of the ground, or changes numbers that the shaders had before: no more looks into pictures.

![Before and now: creek, ice from high up, weed in the low sun](long-run/mistakes-ice-creek.jpg)

![Before and now: the middle of Ember Island, Amber Estuary and Sunken Harbour](long-run/mistakes-middles.jpg)

## What it costs

Counted with `tools/costs.py`, calm base on High, before and now: Storm Coast 18.49 looks for each point of the picture, White Sea 31, both the same as before (0 %). The edge of the shallows is worked out once while a coast loads; the test of the sea, which builds them all, takes no longer than before.

## What two judges said

Two judges who did not know the game saw each place twice, the sides mixed by chance.

| | Now is better | Before is better | No difference | Mean mark before | Mean mark now |
| --- | --- | --- | --- | --- | --- |
| First judge, 56 places | 42 | 11 | 3 | 5.6 | 6.3 |
| Second judge, 24 places after the repairs | 14 | 5 | 5 | 5.7 | 6.4 |

What the first judge did not like was repaired or taken out: desert earth in spots on the green banks of the Nile, a rim of the sea that was a painted stripe, a creek in pieces, cracks in the ice cut to a comb. The bank of Coral Isles, which both liked better before, has its foot of clean sand again. A later judge likes the new one better.

The creek of Wadden Sea is a choice: the second judge finds the old one more real, but says that a tank could hardly drive through it, and through the new one it could. The second was the aim.

## Tests

After the last change to the game all of these pass: sea, budget, wild, weather, loading, land, nature and night. The rules were not touched, so their tests were not run. Costs were counted once more at the end, on Storm Coast: calm base and storm at night, both 0 % more.

## Not reached

- The marks are between 5 and 7.5. 8 was the wish.
- A beam of light that ends hard, and the milky light of the ships: a matter of the light.
- Ships and tanks that stick into each other: a matter of the rules.

## The second round: rain, yards, ice

![Before and now in the rain: Ember Island, Bay of the Mount, Great Delta](long-run/mistakes-rain.jpg)

- **Dark ground in the rain.** What is nearly black sank into the ground. Now the flat tops of walls and towers mirror the grey sky, and the edges of banks a little. Slate and pale stone stay dark and wet: in a first try they were lit too, and a judge called them chalk.
- **Water on land in the rain.** Creeks, puddles, ditches and rice fields had the blue of a clear sky painted into them. In the rain they are grey.
- **The grid in empty yards** was small paving stones, each as clean as the next. Dust lies on them now, and they only show in patches (`painted` in `ground_paint.gdshaderinc`).
- **Ice** is bluer than snow.

| Judge, who did not know the game | Now is better | Before is better | No difference |
| --- | --- | --- | --- |
| Rain, 15 places | 14 | 1 | 0 |
| Yards, 4 places | 3 | 0 | 1 |
| Ice and road, 4 places | 2 | 1 | 1 |
| Coral Isles, 2 places | 2 | 0 | 0 |

In the rain walls, houses and banks are told from the ground faster: 6.9 instead of 5.8 of 10.

**Looks.** This work asks for not one look more: `ground_pages` 27, `ground` 50 and `water` 34 before and after it. What is over the old table came with the storms, and only works in bad weather: one look for the clouds that lie in puddles, and up to two for rain, sand and snow that fly.

## The third round: the sea in bad weather

![Before and now: Coral Isles, Ember Island and Great Delta in the rain, White Sea in a snowstorm](long-run/mistakes-sea-rain.jpg)

- **Rain.** Sea and rivers are grey-green and dark, and the crests have the light of the grey sky. A hint of the coast's own colour stays: Coral Isles are warmer than White Sea.
- **Deep and shallow.** Where a tank can go, the water stays turquoise and a little brighter. Where it stops, the water is darker. The line between them is the same as before.
- **Sandstorm.** The water takes a little of the colour of the sand. **Snowstorm.** The sea is dark as steel, and ice is bluer and darker than the snow on land.
- **It comes and goes** with the front of the weather, within some seconds at one place: about five on Coral Isles, where it was looked at.
- **Rice fields** of Great Delta are grey up to their edge.

| Judge, who did not know the game | Now is better | Before is better | No difference | Water fits the weather, before and now | Edge of deep and shallow is clear, before and now |
| --- | --- | --- | --- | --- | --- |
| First, 23 places on ten coasts | 23 | 0 | 0 | 5.9, 7.6 | 7.3, 7.1 |
| Second, 9 places, shallows brighter | 8 | 0 | 1 | 6.6, 8.0 | 7.6, 7.6 |
| Third, 13 places in rain and snow, deep darker | 13 | 0 | 0 | 5.9, 7.4 | 6.9, 8.3 |

Each judge pointed at the same edge in both pictures of every place. The sandstorm was only seen by the first judge, who was unsure there. The third said that the sea of Bay of the Mount is nearly black in the troughs of the waves.

It is worked out from numbers that the water had before: not one more look into a picture. Counted against the state before this round, Storm Coast and White Sea, calm base and storm at night: 0 % more looks. Sea, budget, weather, land, night and wild pass with the game built anew.

The water was also looked at together with the work on ships of the branch `ships-alive`, on Coral Isles in rain: both fit, as far as two views with a few ships at rest can show it.
