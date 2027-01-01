# Weight

Vehicles, ships, aircraft and buildings move as if they were heavy. What came later, bikes that lie down, knees that bend and the wind below rotors, stands in [motion-two.md](motion-two.md). All of it is only for the eye: a unit is where the rules say, its circle and its bar do not rock, and matches, saves, prints and replays are the same as before.

![One tank before and after](../design/shots/weight-tank.jpg)

![A light truck, the magnet crane and a helicopter](../design/shots/weight-others.jpg)

## What looked stiff

Seen in strips of single moments, from near and from the usual height, most often seen first:

| What | Who | Now |
| --- | --- | --- |
| It starts and stops like a stone that is pushed | All 35 vehicles | The body sits on springs: the nose comes up at the start and dips at the end, and it leans out of a curve |
| Its own shot and a hit do nothing to it | Vehicles, turrets, ships | It is thrown back or aside and rocks until it is still. A hit throws aircraft aside too, and a blast near by all vehicles around |
| Wheels and tracks stand still while it drives | 31 vehicles | They turn as fast as the ground goes by, each side for itself. Front wheels steer |
| Turrets turn like the hand of a clock | All with a turret, buildings too | They begin slowly and brake in time. A barrel goes back at once and forward slowly |
| Aircraft hang level, or tilted by the same angle all the time | All aircraft | Nose down to go faster, up to stop; wings lie far into a curve; airships hardly lean at all |
| Ships of all sizes lean by the same little | All ships | A small boat lifts its bow and lies down into a curve. A large ship leans out of it, slowly. One that lies dry lies on its side |
| Dust only from near and only behind tanks | All that drives | A cloud in the colour of the ground, most when it starts, brakes or turns. Clods out of mud, spray in shallow water |
| Dishes and cranes of buildings jump when the power goes or the work ends | Buildings | They run down and start up. Lights flicker when they go out and when they come back. A gate stays open for what comes out |

## How it works

| File | What it has |
| --- | --- |
| `game/UnitModels.Weight.cs` | The springs of vehicles, turrets, and what the shader is told |
| `game/unit.gdshader` | Wheels, belts and aerials |
| `game/UnitModels.Rolls.cs` | Where the wheels of each model are. Written by the next one |
| `tools/blender/rolls.py` | Finds wheels, belts and aerials in the finished models |
| `game/Soaring.cs` | Aircraft, and ships on dry ground |
| `game/Sailing.cs` | Ships on the water: [fleet.md](fleet.md#on-the-water) |
| `game/BuildingModels.Weight.cs` | What turns on buildings, and how they shake |
| `game/Battle.Weight.cs`, `game/Effects.Weight.cs` | Who is hit from where, and dust |

**The body leans, the wheels do not.** The whole model is drawn leaning, so smoke, barrels and upgrades lean with it by themselves. The shader puts back what runs on the ground.

**No new numbers for the graphics card.** Each unit has eight numbers for its colour and its moving parts. One or two whole numbers lie, twice, over five of them, and 32 times over the one that says whose paint it is: how far each side has rolled, how the body leans, how an aerial bends, how the ground bends under it, how the wheels steer. The older renderer (`gl_compatibility`) keeps too few digits for that; there the wheels lean with the body and do not turn.

**No model was made again.** `rolls.py` looks at the finished shape: what is round and stands on the ground is a wheel, what goes around several wheels is a belt, what is thin and high is an aerial. It writes that into the second UV of the file. After a vehicle is made anew, run `python3 tools/blender/rolls.py NAME`, then `limbs.py NAME` ([alive.md](alive.md)), and import the project.

**The row of wheels follows the ground:** over a crest the first and the last one hang down. In a hollow they come up only 9 cm, because of the mudguards over them. A ditch narrower than the tank is bridged.

**At a high speed of the game** a picture is up to a quarter of a second long. Speeds are measured over all of it, and springs and turrets go through it in short steps.

**From the usual height everything leans up to twice as far,** or nobody would see it. Farther than 420 m from the eye it fades out.

## What it costs

On a machine of the cloud without a graphics card, `--weigh=fight` and `--weigh=war` on Storm Coast, the last 600 pictures of each:

| Battle | Vehicles | Springs | Telling the shader | Dust | Together |
| --- | --- | --- | --- | --- | --- |
| 198 units left of the battle of 300 | 117 | 0.12 ms | 0.04 ms | 0.05 ms | 0.20 ms |
| 561 units left of the battle of 800 | 360 | 0.21 ms | 0.08 ms | 0.07 ms | 0.36 ms |

In the first ten seconds, with more vehicles alive and the code still being translated, it was 0.38 ms with 163 vehicles and 0.63 ms with 431.

No new drawing. Who stands still or is out of view costs next to nothing. With more than 260 vehicles each is worked out in every second picture, except from near. Aircraft, ships and buildings were not timed alone.

## Decisions

- **A shot leaves in the direction of its target at once,** as the rules want it, and the barrel is there a tenth of a second later. Before, the barrel jumped a part of the way.
- **Long vehicles lean less:** the land battleship and the vehicles that become a base would lift their tracks out of the ground.
- **Radio trucks, boats on wheels and walkers** have the same springs. Walkers have no wheels to turn.
- **Rotors run down in three seconds** after an aircraft has set down, and are at full speed one second after it goes.
- **The speed of a type is in mm for each tick,** not for each second. The first version had that wrong, and light trucks reared up like horses. The test found it.

## To look at it

```sh
tools/weight.sh FOLDER halberd,mule --far=11 --turn=160                  # one unit starts, turns, brakes, shoots and is hit
tools/weight.sh FOLDER halberd --stiff                                   # the same without weight
tools/weight.sh FOLDER halberd --far=205 --steep=54 --fov=6              # from the usual height, enlarged
PARTS=weight tools/selftest.sh                                           # do all of them lean, and come to rest?
```

`--stiff` switches off springs, turrets, aircraft, ships and dust. What buildings do stays.

## Not reached

- Landing legs do not move: they are no parts of their own in the models. Hatches do since [alive.md](alive.md), which also made starts, brakes and curves stronger.
- Belts have links that run around, but no slack.
- Nobody has seen it on a real graphics card yet: all pictures come from a renderer without one, and as single moments, not as a film.
