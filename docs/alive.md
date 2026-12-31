# Alive

Vehicles live while they wait, move with weight, and carry the ground on them. All of it is only for the eye: no rule, save, replay or print knows of it, and matches run as before. How they lean and roll is on the page [weight.md](weight.md); this page has what came later.

![Halberd, bulwark and mule, before and now: at rest, starting, on sand, on snow](../design/shots/alive-1.jpg)

![Gold runner, thunderhead and furnace, before and now](../design/shots/alive-2.jpg)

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

On a machine of the cloud without a graphics card, December 31, 2026. "Before" is the shared branch of the same hour.

`--weigh=fight --headless --fixed-fps 60 "--map=Storm Coast"`, 150 units on each side seen from 205 m, five runs each in turns, middle of the five:

| | Script of a picture |
| --- | --- |
| Before | 3.93 ms (3.73 to 4.20) |
| Now | 4.04 ms (3.88 to 4.37) |
| Now with `--lifeless` | 3.99 ms (3.78 to 4.18) |

That is 3 %, just what was allowed, and less than one run differs from the next. A first version took 7 % more: more dust also from far away, a look by name for each vehicle, and thinking in every picture for who is too far to be seen moving.

- **Smoke and dust:** 0.23 to 0.30 layers over the picture in the battle of the speed test, before 0.26 to 0.40. One run each.
- **Looks into pictures:** a sound machine takes 6 to 9 for a point and not 5, and one that is hit 12 at most. The limit of `unit` in `game/Budget.cs` went from 10 to 14, because it counts every branch, also those that never come together.
- **New drawings:** one for all shades, and up to six for people and lids when somebody is near.
- **A tick** costs the same: no rule was touched.

## Decisions

- **Only a few seconds until the lid opens,** and nobody looks out for longer than half a minute. Not all at once: each has its own time.
- **The turret looks at most 35 degrees aside** and never follows anything, so that nobody takes it for an attack.
- **Mud on glass went out again:** it looked like broken windows.
- **Within 105 m for people, 130 m for breath and tools, 420 m for the shade.** From the usual height one sees dirt, shade, tracks and dust.
- **What a machine carries is not saved.** After loading it has a little of the ground on which it stands.
- **A limit for leaning:** in hard curves the track of the halberd came up through its fender.

## What the judge said

Two judges who knew nothing of the game marked sheets of the same vehicles from before and now, with neutral names in mixed order, by [judge.md](long-run/judge.md). Both preferred the new one each time: 16 of 16, then 8 of 8. One can tell the new one by its dirt, so they did not know which was newer, but they could tell the two kinds apart.

| | Before | Now, first judge (16) | Before | Now, second judge (8) |
| --- | --- | --- | --- | --- |
| At rest | 2.8 | 5.8 | 2.1 | 5.6 |
| Moving | 3.2 | 5.8 | 3.0 | 5.8 |
| In the world | 4.1 | 6.8 | 3.9 | 5.9 |
| From near | 6.9 | 7.5 | 6.8 | 6.8 |
| From above | 6.9 | 6.9 | 7.5 | 7.5 |

**The goal of 7 is not reached.** What the first one found and was repaired before the second: snow made tracks look like glass, mud was flat and bit pieces out of wheels, hulls slid aside from their wheels, guns looked around too late. What the second one found and was repaired after it: the shade lay over the lower track, clouds of dust were cut by the hull, the man of the mule stood beside his hatch. Nobody has marked that last state.

## Not reached

- **The gun truck** has nobody who looks out: its gun lies over the only free roof. It turns its gun.
- **The lookout of the markhor** is half hidden behind the eye of its radar.
- **Puffs of snow** still hide the last wheels of a machine that has just stopped.
- **From the front** one sees little of the tracks and the dust behind a machine, and leaning is hard to see in single pictures. Nobody has judged it as a film.
- **No real graphics card yet.** The cost of the dirt for each point is only counted, not measured.
- **The older renderer** (`gl_compatibility`) shows neither dirt nor lids that open: its numbers are too short for that.
- **No pictures were looked at** of sea tigers, coil crawler, colossus, magnet crane, longhorn, cuirassier, workshop walker, indus, wagon fort, icebreaker, sun chariot, turtle, mirror tank and drone truck. The self-test moves them.
- **Seen by the judges, older than this work:** the number 214 on the panther is mirrored, the flash of the gun truck covers its cab, and the beam of the skiff lancer begins between its barrels.

## To look at it

```sh
tools/inspect.sh FOLDER halberd mule                       # a sheet for each: at rest, moving, on sand and snow, at night
python3 tools/pairs.py OUT.jpg BEFORE NOW halberd,mule     # two folders of sheets side by side
PARTS="alive weight" tools/selftest.sh
```

`--lifeless` leaves all of this out, for pictures of before.
