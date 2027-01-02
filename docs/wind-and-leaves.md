# Wind and leaves

For 0.36. Trees, grass and fields come alive. For the eye only: where a tree stands, what it hides and what it stops is as before, and so are saves, replays and matches together. Before it: [nature.md](nature.md) for the plants, [rich-land.md](rich-land.md) for the fields.

![Wheat on Storm Coast, rice on Coral Isles, young corn on the Salt Coast and a wood of Storm Coast: before on the left, now on the right](wind-and-leaves/first.jpg)

## What one sees

- **The wind.** Gusts run over grass, reeds, rice and corn, 13 m in a second, the way that smoke, flags and waves go. Each has a front where stems bend down together and show their pale side, and a long tail where they come up again. In calm weather little moves between two gusts. A storm bends the trees, and they lose leaves.

![A gust goes over a field of Storm Coast, half a second from picture to picture](wind-and-leaves/gust.jpg)

- **Leaves let light through.** Who looks against the sun sees crowns glow at their edge. Crowns have gaps and an inside, and each kind has a young, a grown and an old shape.
- **Ripe corn is corn.** Ears with beards on thin stems, all nodding one way, a closed golden field from higher up. Young corn, rice, rape, clover and cane are green blades, young corn in its rows. Vegetables stand in beds where each has another kind, and vines in rows. Flowers grow at the edge, where no plough comes. The furrow follows the slope.
- **The war leaves marks.** Where a tank went through corn, two lanes lie flat and stay so. Boughs come down where a shell hit, trees beside a fire turn brown, and trunks fall away from what pushed them.
- **Green beds with narrow ditches** lie beside the villages of Great Delta and Sunken Harbour, and as before on the Nile.
- **Amber Estuary has a face of its own.** Sieves and troughs on the beach where people wash amber out of the sand, smoke houses, log houses under reed, a wooden church, birches.

![Amber Estuary: the village, and people at a washing place](wind-and-leaves/amber.jpg)

## Where it is

| File | What |
| --- | --- |
| `game/wind.gdshaderinc` | The way of the wind, and the gusts as a formula of place and time. Everything that bends asks it |
| `game/plant.gdshader` | Trees: bending, light through leaves, the brown of a crown beside a fire |
| `game/undergrowth_body.gdshaderinc` | Grass and fields from near. `undergrowth.gdshader` and `undergrowth_ears.gdshader` are its two versions |
| `game/ground_fields.gdshaderinc`, `ground_whole.gdshaderinc` | The same fields painted on the ground, for the height of play, with the sheen of a gust |
| `game/Scenery.Boughs.cs` | Boughs, leaves in the wind, crowns that dry |
| `game/Trails.cs` | Tracks that stay in corn and in grass |
| `game/LandPlan.cs`, `LandStyle.cs` | Furrows, vines, beds, and which coast has what |
| `tools/blender/nature/` | The plants, and `ears.py` for the picture of ears and blades |
| `tools/blender/models/land_amber.py` | Church, smoke house, log house and washing place |
| `tools/wind_strip.py` | The strip of pictures above, for any place |

## How it works

- **A gust costs no look into a picture.** It is a sum of two rows of tongues, worked out for each plant and not for each point. The ground works out the same formula, so the sheen that runs over a field from high above is where the stems bend from near.
- **What stands thick is a picture on cards.** Triangles were tried four times: they looked like paper, like birds and like strewn hay. A card turns to the camera, leans back from it, and is mirrored so that the ears nod with the wind. From far away it throws fewer of its points away, or stems thinner than a point would leave bare ground. While the camera is low, more cards stand between the others.
- **The ears are bright and dark only,** and the field gives the colour. So wheat and ripe rice share them, and all green crops share the blades beside them.
- **A track is told by the ground.** What is soft, corn or grass, keeps the least depth that it once had; paths and sand forget as before.

## Decided

- **Clouds went against the wind.** Their shadows too. Both go with it now.
- **Corn was black on the simple renderer** for old computers. It is golden there too now.
- **No sign of any faith** is on the church of Amber Estuary, as [countries.md](countries.md) asks. It has a tower with a lamp.
- **Beds only beside houses,** and their ditches are broken, narrow and quiet: from the height of play a drawn grid was louder than a tank.

## Judge

Somebody who knew nothing of this work saw 24 pairs: eight coasts (Storm Coast, Great Delta, Amber Estuary, Sunken Harbour, Nile Delta, Salt Coast, Coral Isles, Northern Fjords) from 15, 60 and 205 m. The lot decided which picture was above. Before is the shared game of the same day without this work.

| From | Now is better | Equal | Before is better | Mark before | Mark now |
| --- | --- | --- | --- | --- | --- |
| 15 m | 8 | 0 | 0 | 2.1 | 5.5 |
| 60 m | 5 | 3 | 0 | 5.9 | 6.6 |
| 205 m | 1 | 7 | 0 | 6.0 | 6.1 |

Where units, houses and roads stand out better: 9 times now, 8 equal, 7 before. Five of those seven are fields from 15 m, where the ground was bare before.

He called the clover of the Nile and the young corn of the Salt Coast loose green chips. Both have blades since then, and no judge has seen those. Seven of the eight views from 15 m show a field, because fields changed most, so the marks from there say little about a meadow or a wood.

## What it costs

Counted with `tools/costs.py`, Storm Coast, the best pictures, both states of the same day. In brackets the change.

| | Looks for each point | Drawn | Thousand corners | Thousand triangles | Drawings |
| --- | --- | --- | --- | --- | --- |
| Calm base | 18.52 (0%) | 1.45 (0%) | 624 (-11%) | 358 (-9%) | 442 (0%) |
| Battle of 300 | 27 (0%) | 3.23 (0%) | 1,744 (0%) | 877 (0%) | 359 (-1%) |
| Storm at night | 30 (0%) | 3.41 (+1%) | 1,773 (0%) | 885 (0%) | 342 (-1%) |
| Village | 18.52 (0%) | 1.46 (-1%) | 861 (-9%) | 506 (-6%) | 668 (+2%) |
| In the middle of a field of corn, from 60 m | 18.35 (-13%) | 1.34 (-11%) | 2,343 (-2%) | 1,196 (-6%) | 301 (-7%) |
| The same from 20 m | 15.63 (-9%) | 1.46 (-12%) | 2,961 (+3%) | 1,725 (-2%) | 174 (0%) |

**One thing is new:** the cards have holes, so points are worked out and thrown away: from 20 m in the middle of a field 7.6 for each point of the picture. That was 11.7 before the cards were thinned out. From 60 m it was 1.6 before that, and was not counted again; the line for 60 m is from then too. The old corn had none. From the height of play, and where no field is, there are none now either. `--budget` passes.

**Units stand out from 205 m as before.** `tools/land_contrast.py` in fields of Storm Coast, Great Delta, Amber Estuary and Sunken Harbour: the colour of a unit is 33.4 steps from its ground, before 33.5. The ground itself is a little more restless, 12.0 against 11.7.

## Limits, and what is not proven

- **From the height of play little is new to a still picture,** seven of eight pairs were equal. That was the order: calm from 205 m. The gusts are there, but a pair of pictures does not show them.
- **No picture was seen on a real graphics card,** and no time for a frame is known.
- **Dense corn hides the feet of men from near.** What the rules hide has not changed.
- **Thin cards show their straight lower edge** at the border of a field when one looks along it from 15 m.
- The crowns of planes look a little large and pale from 60 m; the judge saw it too.
- The simple renderer for old computers was looked at on Storm Coast only. Not looked at from near: the coasts Bay of the Mount, Ember Island, Strait of Malacca and Wadden Sea.
- Where the small railway of Storm Coast crosses a field of wheat, the corn hides half of the rails.
- Tracks in corn, boughs on the ground and brown crowns begin anew in a loaded match, as craters do.
