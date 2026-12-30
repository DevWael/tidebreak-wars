# Soldiers

Everybody who walks: 27 kinds, from the riflemen to the guards of clay. They are made with Blender like the buildings ([models.md](models.md)), but they have bones, and they move like people. Nothing here changes a rule: a squad is one unit, and what each man of it does is only for the eye.

## What a player should see

1. **What he does, at once.** A fat white tube is a missile, a red pointed rocket is a rocket, a case and a bright vest is an engineer, a dish or a loop of brass is somebody who listens, a tall shield is a wall that walks.
2. **Which union.** NATO: white plates, dark glass, blue light, short smooth weapons. Soviet Union: long coats, leather, brass, wood and warm steel, round helmets. The four kinds that all Soviet countries share keep half of their khaki under the coat of the country, or a Russian in snow colours would look like NATO.
3. **Whose he is.** The colour of the side lies on the helmet, the shoulders and the back: that is what one sees from 205 m.
4. **Heads, hands and weapons are a little too large,** and all soldiers are drawn 1.65 to 2.6 times larger than life, much as before.

## Files

| File | What it has |
| --- | --- |
| `tools/soldiers/rig.py` | The 24 bones, and how a pose is put together: feet and hands are given, knees and elbows follow |
| `tools/soldiers/moves.py` | Every movement of every style, worked out in Python. Writes `game/assets/units/moves/STYLE.bin` |
| `tools/soldiers/body.py`, `gear.py`, `paint.py` | Bodies, heads, cloth with folds, boots; weapons and packs; cloth, leather, brass, skin |
| `tools/soldiers/nato.py`, `soviet.py`, `countries.py` | The soldiers themselves, one function each |
| `tools/soldiers/recruit.py` | Makes them: shape, bake, paint, bones |
| `tools/soldiers/look.py` | Shows them in seconds, in any moment of any movement, without the game |
| `game/SoldierMoves.cs` | Reads a style. The same numbers tell where a barrel ends and where a pack sits |
| `game/UnitModels.Soldiers.cs` | What each man does now |
| `game/Battle.Soldiers.cs` | What the squad does: it works, swims, flies, lies low, uses its ability, has won |
| `game/soldier.gdshader` | Bends the body and paints it |

```sh
python3 tools/soldiers/moves.py [STYLE ...]                                        # a second for each style
/opt/blender/bin/python tools/soldiers/recruit.py --quick --out=/tmp/q riflemen    # a rough one, 40 seconds
/opt/blender/bin/python tools/soldiers/look.py /tmp/q out.png riflemen:rifle/run/0.3 riflemen:rifle/kneel/0
/opt/blender/bin/python tools/soldiers/recruit.py riflemen                         # the finished one, one to three minutes
MODELS=riflemen tools/portraits.sh                                                 # its picture
```

A new soldier needs:

1. A function in `nato.py`, `soviet.py` or `countries.py`, and its name in the list `MEN` at the end of that file.
2. A line in `Models` of `game/UnitModels.cs`: `Soldier(...)` or `Warrior(...)` with its style.
3. That name as `model` in its row of `data/game/units.csv`.
4. A portrait.

A new way to hold something needs a class in `moves.py` and its name in `STYLES` there. Afterwards run `$GODOT --headless --path game --import` once.

**From the normal height** the shader makes a man a little stouter (up to 4.5 cm on each side of the model) and his colours stronger. Without this the new, slimmer bodies were harder to see than the old blocks.

## How they move

**A style is what the hands do:** rifle, old (the long rifle with a drum), long (the sniper), launcher, rocket, tool, sneak (the spies), pad, staff, disc, fan, gloves, lance, drill, exo, sword, shield, rider, drums, bird, clay. Each has 20 to 24 movements: standing in three ways (he breathes, looks around, puts his helmet right), walk, run, ahead with the weapon at the shoulder, aim and fire standing, on a knee, lying, and up at aircraft, work, swim, fly, jump down from a ship, slide down a rope, cheer, four ways to fall, and going under.

**Nobody slides.** A foot on the ground goes back exactly as fast as the man goes ahead: the game counts his way in m, not in seconds, so his steps fit every speed.

**Nobody is like his neighbour.** Each man follows his own place in the squad, a little closer or farther behind; he has his own pace, his own size (4% more or less), his own moment to look around, and half of them kneel to shoot. In a squad the first has the radio, the second and third carry something else. Men stand where the squad put them and do not run around each other when it turns.

**Out of a helicopter they slide down ropes,** one after another, and the helicopter stays 8 m over the ground until the last one is down. The rules put a squad on the ground right under it; before, the helicopter came down on their heads. With a vehicle aboard it still lands. Only the picture is different: in the rules a squad is out as soon as before.

**After a leap they land on bent knees,** and get up again.

**Spies** go on their toes with one hand on the collar, look over both shoulders when they stand, hold their hat when they run, and kneel before a lock (`work`, and the same as `special`). When it is won they bow.

**Engineers** move the tool along the seam, look up now and then, and sparks fly from the end of the tool.

**Nobody stands in a wall.** Beside a house a squad is drawn a step away from it, and who would stand in the wall goes around to the free side.

**They fall in their own way:** back, on the knees and then the face, turned aside, and thrown through the air when something goes up beside them (`Effects.Felt` tells where). They lie there for 11 seconds, 220 at most.

## What it costs

- **The processor** moves no bones. For each man in sight it works out one place and four numbers.
- **The graphics card** draws all men of one kind and one level of detail in one call, as before. The movements of a style are one picture of 64 x 500 points; each corner of a body reads it 2 to 8 times.
- **Triangles** are fewer than before: from the normal height a man has about 1200, before 1500 to 1800; from near 3000 to 5400, before 4400 to 5700.
- **The download** gets about 34 MB smaller: the finished files of all soldiers were 150 MB and are 116 MB. All of `moves` is 5 MB, and 2 MB when packed.
- **Measured** with 890 men in sight, without waiting for the graphics card: 0.55 ms for each picture, before 0.70 ms.

## The file of a style

`MOVE`, the length of the head, the head as JSON (each movement: first row, rows, seconds, whether it goes round, how far one round goes), then half numbers: a row for each moment, two points for each bone. The first is its turn as a quaternion, the second where a point at the origin comes to. Neighbouring rows are mixed by the graphics card itself. In a model, UV2 says which two bones a corner follows, how much, what the face is made of and which man of a squad has it (see the head of `soldier.gdshader`).

## Decisions

- **Sappers have a body of their own.** Before, both unions had the same engineers. Only the name of the model changed in `units.csv`.
- **Skin** is a little different on each man, around what is common in his country: people of all kinds serve everywhere.
- **Bodies are baked with their arms a little away** and with weapons far from the body, so nothing throws a shade that would be wrong in the next pose.
- **Hits come from the barrel that fires:** a squad lets its men shoot in turn.

## To look at it from near

`tools/strips.sh FOLDER SCENE` plays a scene in a real match, follows one squad and puts the pictures side by side: `leap`, `transport`, `ship`, `house`, `walk`, `aim`, `work`, `shots` (game/Stage.Strips.cs). `--who=grenadiers,sappers` takes other soldiers. A flash of a rifle lasts 0.05 s: take `FPS=60` and `--every=1` for it.

The pictures: `design/shots/39-leap.jpg`, `39-transport.jpg`, `39-house.jpg`, `39-aim.jpg`, `39-work.jpg`, `39-shots.jpg`.
