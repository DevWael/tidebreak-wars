# Wind and leaves

For 0.36. Trees, grass and fields come alive. For the eye only: where a tree stands, what it hides and what it stops is as before, and so are saves, replays and matches together. Before it: [nature.md](nature.md) for the plants, [rich-land.md](rich-land.md) for the fields.

![Before on the left and now on the right](wind-and-leaves/first.jpg)

## What one sees

- **The wind.** Gusts run over grass, reeds, rice and corn, 13 m in a second, the way that smoke, flags and waves go. Each has a front where stems bend down together and show their pale side, and a long tail where they come up again. In calm weather little moves between two gusts. A storm bends the trees, and they lose leaves.

![A gust goes over a field of Storm Coast, half a second from picture to picture](wind-and-leaves/gust.jpg)

- **Leaves let light through.** Who looks against the sun sees crowns glow at their edge. Crowns have gaps and an inside, and each kind has a young, a grown and an old shape.
- **Ripe corn is corn.** Ears with beards on thin stems, all nodding one way, a closed golden field from higher up. Young corn, rice, rape, clover and cane stand as stalks, vegetables in beds where each has another kind, vines in rows. Flowers grow at the edge, where no plough comes. The furrow follows the slope.
- **The war leaves marks.** Where a tank went through corn, two lanes lie flat and stay so. Boughs come down where a shell hit, trees beside a fire turn brown, and trunks fall away from what pushed them.
- **Green beds with narrow ditches** lie beside the villages of Great Delta and Sunken Harbour, and as before on the Nile.
- **Amber Estuary has a face of its own.** Sieves and troughs on the beach where people wash amber out of the sand, smoke houses with open roofs, log houses under reed, a wooden church, birches.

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
| `tools/blender/nature/` | The plants, and `ears.py` for the picture of corn |
| `tools/blender/models/land_amber.py` | Church, smoke house, log house and washing place |
| `tools/wind_strip.py` | The strip of pictures above, for any place |

## How it works

- **A gust costs no look into a picture.** It is a sum of two rows of tongues, worked out for each plant and not for each point. The ground works out the same formula, so the sheen that runs over a field from high above is where the stems bend from near.
- **Ripe corn is a picture on cards.** Triangles were tried four times: they looked like paper, like birds and like strewn hay. A card turns to the camera, leans back from it, and is mirrored so that the ears nod with the wind. From far away it throws fewer of its points away, or stems thinner than a point would leave bare ground. While the camera is low, more cards stand between the others.
- **The ears are bright and dark only,** and the field gives the colour. So wheat and ripe rice share them.
- **A track is told by the ground.** What is soft, corn or grass, keeps the least depth that it once had; paths and sand forget as before.

## Decided

- **Clouds went against the wind.** Their shadows too. Both go with it now.
- **No sign of any faith** is on the church of Amber Estuary, as [countries.md](countries.md) asks. It has a tower with a lamp.
- **Beds only beside houses,** and their ditches are broken, narrow and quiet: from the height of play a drawn grid was louder than a tank.

## Judge

JUDGE

## What it costs

COSTS

## Limits, and what is not proven

LIMITS
