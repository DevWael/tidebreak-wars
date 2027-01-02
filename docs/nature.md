# Trees, bushes and grass

Everything here is for the eye. The map file still says where a plant stands and how large it is, and the rules still read only that. What a wood blocks and hides, the fingerprint of a match and the saves are the same as before.

![Great Delta, Storm Coast and Amber Estuary, before and after](../design/shots/nature-before-after.jpg)

![The usual height, Great Delta](../design/shots/nature-usual.jpg)

## What one sees

- **Each coast has its own plants.** Tropical woods with coconut palms, bamboo and mangroves on stilts in the south; date palms and acacias on the Nile and the Salt Coast, with olives and papyrus on the Nile; oaks, poplars, planes and gorse on the Channel; umbrella pines and heath on Storm Coast; spruces, birches and heath in the north; golden larches and birches on Amber Estuary; small birch woods on the lava of Ember Island; marram grass on the dunes of the Wadden Sea. Dead trunks stand in the White Sea.
- **No wood looks stamped.** A kind has two to four shapes, young and old, straight and leaning. Each plant is a little wider, higher and warmer or cooler than the next. Neighbours are often alike, so a wood has quarters, as real ones have.
- **Ground between them.** From near there are grass, ferns and flowers in a few meadows. It grows where the ground says so, never on roads, tracks or under buildings (the 24 nearest), nor under the highest water on sand.
- **The line of high water.** Driftwood and weed lie in heaps where the highest sea ends. Rocks have the colour of their coast, are dark and wet below that line, and carry a belt of weed.
![Driftwood, weed and flowers on Great Delta, rocks on Storm Coast](../design/shots/nature-small.jpg)

- **Wind** goes through woods and grass in gusts that one can follow: [wind-and-leaves.md](wind-and-leaves.md). A storm bends them, and a helicopter presses down what is under it.
- **Weather.** Leaves shine and get darker in rain, and snow lies on top of them. What stood in the tide is wet and dries.
- **War.** Bushes and grass are pressed flat under vehicles. Trees fall away from a blast and lose leaves in it. Most of what burns falls, some stands. What burnt stays black and bare to the end of the match.

![Snow on the White Sea, and the heath of the fjords at the end of winter](../design/shots/nature-weather.jpg)

## Where it is

| File | What |
| --- | --- |
| `game/Flora.cs` | What grows on which map, how large, and which shape |
| `game/Planting.cs` | Puts all plants of a map together for the graphics card, beside the menu |
| `game/PlantShapes.cs` | Reads the shapes |
| `game/Scenery.Plants.cs`, `Scenery.Trees.cs` | Draws them; what falls, burns and loses leaves |
| `game/plant.gdshader`, `wind.gdshaderinc` | How they look, turn into simpler shapes and move |
| `game/Scenery.Boughs.cs` | Boughs that break off, leaves that the wind takes, crowns that dry near a fire |
| `game/Undergrowth.cs`, `undergrowth.gdshader`, `undergrowth_ears.gdshader` | Grass, ferns, flowers, and what stands on the fields |
| `game/Battle.Nature.cs` | Which helicopters blow and who presses the grass |
| `game/SelfTest.Nature.cs` | The part `nature` of the self-test |
| `tools/blender/nature/` | Makes all shapes and pictures |

## How it works

- **Leaves are triangles.** No picture has holes, so nothing is drawn twice or thrown away behind another leaf, and edges are clean without edge smoothing. All plants share one shader and one stack of pictures (`leaves.webp`). Only ripe corn is a picture with holes, because no triangle is as thin as an ear: [wind-and-leaves.md](wind-and-leaves.md).
- **Three levels of detail without a jump.** Each leaf knows the point where it is fixed and how large it is on the next level. On the way there some leaves shrink to nothing and the others grow, so when the shape is changed both look the same. The same number takes the leaves off a burnt tree.
- **The middle level throws the shadow** for the finest one too. Small bushes throw none.
- **Pieces.** The plants of one shape in 128 x 128 m are one drawing (240 m for small ones). Where fewer than twelve of a shape stand, they take the shape that is most common there.
- **Grass is one square around the view** that repeats without end. Each blade asks the pictures of the ground whether it grows there. So a map of 2 km has grass everywhere and nothing is kept for it. It fades out between zoom 95 and 150, and with the setting Scenery on its lowest it is off.
- **No value of its own for a drawing.** The shader finds the middle of a piece from where a plant stands, because old graphics cards have room for few such values.
- **Beside the menu.** Reading and planting follow from the map alone, so they are done when a map is chosen, and once for all matches on it.

## How to add a plant

1. Write a function for it in `tools/blender/nature/grow.py` with `tree`, `bush`, `column`, `palm`, `tuft`, `conifer` or `blades`, and add its name to the list there.
2. `python3 tools/blender/nature/grow.py NAME` writes `game/assets/nature/NAME.plant`. It needs numpy, scipy and pillow, not Blender. The same input always makes the same file.
3. Name it in `game/Flora.cs` for the maps where it grows, with its share. A map without a row takes the first one, so a new map works at once.
4. Look at it: `tools/look.sh FOLDER "20,300,250,60,near;20,300,250,205,usual" 1280x720 --nursery` puts every kind in all its shapes in rows. Judge it at 205, the usual height.

The order of the pictures in `tiles.py` is part of every `.plant` file. Whoever changes it grows all kinds again.

## Decided

- **Units come first.** Crowns are calm and rather dark, flowers are few, and no plant is as bright as the colour of a team. Crowns are as wide as before, so they hide no more.
- **One calm body from the usual height.** There a crown is darker than the ground around it, has light only on its upper side, and its leaves differ less. So a wood lies back and units of both sides stand out: `tools/look.sh ... --meet` puts tanks and men of two sides into the view to judge it.
- **A little too large.** A spray of leaves is about a metre wide from near, and nearly two from the usual height, where smaller ones would be noise. The first version had three metres there: crowns looked like five leaves of a maple, and tanks beside them like toys.
- **"Few" leaves out no wood.** The setting Scenery thins palms, conifers and bushes. Jungle, mangroves and reeds block or hide, so they are always drawn in full, as before.
- **Palms are feathers at every distance.** Each frond keeps its single leaflets, only fewer of them; as flat sheets they looked like bananas. The same holds for the boughs of conifers.
- **Nothing grows back.** A burnt wood stays burnt in this match. A loaded match and a replay after a jump begin with whole woods, like ruins and craters: [destruction.md](destruction.md).
- **Grass gives nothing away.** What nobody has seen yet has none, and only units that are drawn press it down.

## Limits, and what is not proven

- Measured without a graphics card only. Draws and triangles are counted; the time for one frame on a real one is not known.
- There are more triangles than before: from near (zoom 60) 1.9 times as many on Great Delta and 2.4 times on Storm Coast, from the usual height 4% to 26% more. All maps stay inside the budget.
- At most four helicopters blow at the same time: those that matter most from where one looks, by size and distance.
- What it costs: [speed.md](speed.md#trees-bushes-and-grass).
