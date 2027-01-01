# Models made with Blender

Point 27: buildings, and later ships, whose light and wear are baked into their pictures. Each shape is made three times: a dense one with bolts, seams and round edges that never reaches the game, a near one and a far one. Blender measures the dense one and writes its shade, edges and dirt into the pictures of the light ones. So a building looks rich from the normal height and costs no more than before.

Ships and aircraft have a page of their own: [fleet.md](fleet.md).

## What makes a model better

It is judged from 205 m, the normal height, and there roofs are what one sees.

1. **A silhouette that says what it does.** The factory has a wide gate and a furnace or a vault, the shipyard a crane over water, the power plant glows.
2. **Three sizes of form,** and roofs with depth: sunken courts, fans, tanks, saw teeth. Small parts only in the dense shape.
3. **Light walls, darker roofs, black openings.** Walls that are too dark sink into wet mud.
4. **The colour of the side in large fields** that are seen from above, 20 to 30% of the roof.
5. **One thing that turns,** windows that glow, and chimneys that smoke while the building works.
6. A model that does not become clearly better stays as it is.

**The two unions.** NATO: white cast walls with buttresses, vaults and domes, blue glass, white light. Soviet Union: raw concrete ribs, brick and riveted steel, steps and saw teeth, brass gears, chimneys and orange embers. Large smooth domes belong to NATO alone. Gears have more than four spokes, so that no sign looks like a cross.

## How to make one

```sh
python3 -m venv /opt/blender && /opt/blender/bin/pip install bpy numpy pillow scipy    # once, 1 GB
/opt/blender/bin/python tools/blender/make.py --quick concord-hq                 # half a minute, a rough one
/opt/blender/bin/python tools/blender/make.py concord-hq                         # the finished one
/opt/blender/bin/python tools/blender/make.py --paint concord-hq                 # only new paint
/opt/blender/bin/python tools/blender/make.py --old missile-silo                 # a script of tools/models, with the new light
tools/model_views.sh FOLDER concord-hq                                           # look at it: front, back, above, and from the field
python3 tools/blender/compare.py BEFORE AFTER OUT concord-hq                     # two such folders side by side
python3 tools/blender/growth.py FOLDER_OF_MAIN                                   # how much larger the download gets
```

The words for shapes are in `tools/blender/kit.py`, details in `details.py`, paint in `paints.py`; `models/nato.py` and `models/soviet.py` are good examples. Afterwards:

- Add the name to `_fine` in `game/UnitModels.cs`, or the shader takes its shade for dark steel.
- `Axle`, `Chimneys`, `Ring` and `Muzzle` stand in the table of `game/BuildingModels.cs`.
- Keep the footprint, the height, the doors, pads, berths and muzzles of the old model.
- Take a new portrait: `MODELS=concord-hq tools/portraits.sh`.
- If Blender crashes while it sets normals (`_object` in `kit.py`), a shape has triangles with two equal corners. Change its number of sides or its radius a little.
- Red that glows stays red on Soviet models; other red paint takes the colour of the side.
- Give windows and lamps a glow (the fourth value of a paint). At night the game paints rows of lit windows on other buildings, but not on fine ones: these show only their own.
- The searchlight of a defence stands just above its gun (`Ring` and `Muzzle`), so keep that place free.

## Decisions

- **Soldiers are made in their own way,** with bones: [soldiers.md](soldiers.md). The trial model of the riflemen is gone.
- **The 26 weapons and defences of the big arsenal and the countries are new too**, and so are the five places on the maps. First they stayed, because a new light alone changed nearly nothing. New shapes do: each is built round one strong idea that is known from the height of play. They lie in `{nato,soviet}_defences.py`, `{nato,soviet}_weapons.py` and `places.py`. [All 31 before and after](../design/shots/POINT-27-weapons.jpg).
- **The light of a great weapon shows its state** (`Surge` in `BuildingModels.cs`): low while it charges, bright when it is ready, beating while it strikes.
- **Before a model is finished**, run `inside_out.py NAME`: a face the wrong way round is not drawn. Fourteen tanks had such a wall behind their wheels, seen only in the level of a match.
- **Soviet vehicles are dark at first sight:** warm steel that no country paints over, and the coat of the country on about a tenth of what is seen from above. With more of it, a Bulwark in the white of Russia looked like a tank of NATO.
- **All 35 vehicles are new.** The 28 of the second round lie in `{nato,soviet}_vehicles.py` and `{nato,soviet}_countries.py`. Each has one strong outline and one to three large fields in the colour of the side.
- **As many tubes as shots:** the Furnace shows eight tubes and the Drone Truck four drones, which is what they fire. Before, there were 24 and six.
- **The Post Truck** wears the shape of the Gold Runner. After a change to that one, run `make.py post-truck` too and delete its `.glb`.
- **For the look from near** six plain models got more on them: Bulwark, Thunderhead, Splinter, Storm Glider, Zeppelin and Colossus. What was learnt: a shape that hides less than 12 cm behind a wall leaves a stain on its paint; what is only in the dense shape may stand out 3 cm at most, or the baking looks past it; on a field in the colour of the side only dark things show, because light ones take its colour; and level 1 leaves out the smallest shapes first, so new small ones belong to level 0 alone.
- **Shipyards:** only the trolley of the crane runs. Before, the whole crane did, and its legs walked over water.
- **Smoke** is only for the eye and follows what the player may know: a remembered building does not smoke.
