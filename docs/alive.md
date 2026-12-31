# Alive

Vehicles live while they wait, move with weight, and carry the ground on them. All of it is only for the eye: no rule, save, replay or print knows of it, and matches run as before. How they lean and roll is on the page [weight.md](weight.md); this page has what came later.

@PICTURES@

## What one sees

| | |
| --- | --- |
| **At rest** | The engine trembles and breathes in strokes, white in the cold. After a few seconds a lid opens and somebody looks around, some with field glasses, in the overalls of his country. The turret looks a little to one side, then ahead again. The drum of the gold crawler, the shovel of the gold truck and the crane of the crossing rig are tried out now and then |
| **In danger** | With a target, a hit, an enemy near or less than half of its health the man goes in and the lid shuts, before the first shot |
| **On the move** | It digs in at the start with a dark breath and dust from under the tracks, dips when it brakes, leans in the curve and throws clods. A heavy one does it slowly, a scout quickly. Wheels roll over every bump |
| **On the ground** | A close dark shade under the hull, under each track and at each wheel. Tracks as far apart and as broad as those of the model |
| **On the skin** | Mud on what runs and low on the hull, splashes that rise to the back, runs, dust, snow on what looks up, a line of silt where the water stood. It depends on where the machine has been, and it changes slowly. Rain and fords wash it |

**Whose it is comes first.** The colour of the side keeps nearly all dirt off, turrets stay clean and so does glass. The first tries had dirt everywhere: from above one had to look twice at every tank.

## How it works

| File | What it has |
| --- | --- |
| `game/Alive.cs` | What each vehicle does now, and what it remembers of the ground |
| `game/Battle.Alive.cs` | Tells it who is in danger, who digs, who swims |
| `game/Crew.cs` | The people in the hatches, and round lids for roofs that have none that opens |
| `game/UnitModels.Alive.cs` | What the shader is told |
| `game/unit_dirt.gdshaderinc` | Mud, dust, snow and water on the skin |
| `game/under.gdshader` | The close shade |
| `tools/blender/limbs.py` | Which pieces of a model are a lid, a drum or a tool, and where its engine breathes out. It writes `game/UnitModels.Limbs.cs` |

**One small picture tells the shader what does not fit into the numbers of a unit.** It has two points for each: mud, dust, snow and height of the water; how wet, how far the lid is open, how far the drum and the tool have turned. It is sent when something moves, and for dirt alone in every sixth picture.

**No model was made again.** `limbs.py` marks the pieces of the finished file, as `rolls.py` does with wheels. After a vehicle is made anew, run first `rolls.py NAME`, then `limbs.py NAME`, then import the project. `limbs.py --list NAME` shows the pieces.

**A new vehicle needs nothing.** It has dirt, shade, a trembling engine and breath from the back. For somebody who looks out give it a line in `limbs.py`: with `hatch(...)` if the model has a lid, or only the place on the roof.

**Ten eastern models had lost their wheels:** bulwark, carrier hunter, coil crawler, colossus, crawling bastion, drone truck, furnace, magnet crane, static and thunderhead were made anew after `rolls.py` had run. Their wheels stood still and their tracks tilted with the hull. They roll again, and the self-test now names each vehicle without wheels.

## What it costs

@COST@

## Decisions

- **Only a few seconds until the lid opens,** and nobody looks out for longer than half a minute. Not all at once: each has its own time.
- **The turret looks at most 35 degrees aside** and never follows anything, so that nobody takes it for an attack.
- **Within 105 m for people, 130 m for breath and tools, 420 m for the shade.** From the usual height one sees dirt, shade, tracks and dust.
- **What a machine carries is not saved.** After loading it has a little of the ground on which it stands.
- **A limit for leaning:** in hard curves the track of the halberd came up through its fender.

## What the judge said

@JUDGE@

## To look at it

```sh
tools/inspect.sh FOLDER halberd mule                       # a sheet for each: at rest, moving, on sand and snow, at night
python3 tools/pairs.py OUT.jpg BEFORE NOW halberd,mule     # two folders of sheets side by side
PARTS="alive weight" tools/selftest.sh
```

`--lifeless` leaves all of this out, for pictures of before.
