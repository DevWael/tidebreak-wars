# Brief: vehicles that live, move with weight and touch the world

Read [rules.md](rules.md) first, then [../long-run.md](../long-run.md), [../long-run/inspection.md](../long-run/inspection.md), [../hits-units.md](../hits-units.md), [../speed.md](../speed.md). The owner wants **the level of detail** to impress on a Mac with M1 Pro.

The first judges of the inspection say where units are weakest: **they stand still like toys (3.7 of 10), they do not touch the world (4.6), and they move without weight (4.7)**. Near, from above and in the menu they are fair already. So this comes before new models.

Begin with the machines one meets most: the tanks, transports, collectors and base vehicles of both unions, then the own ones of the ten countries. Ships, aircraft and soldiers come later, unless something you make serves them too.

1. **At rest:** the engine runs, so the hull trembles a little and the exhaust breathes; antennas sway after a stop and in the wind; a hatch opens after a while and somebody looks around, and is inside before the first shot; the turret looks around slowly, each at another time; lamps, fans, radar, tools. Something different for each machine, that tells what it is for. Nothing that one could take for an order or an attack.
2. **With weight:** it digs in when it starts, dips when it brakes, leans in a curve, rocks when it fires, follows the ground with each corner, and springs give way at a bump. A heavy tank is slow in all of it and a scout quick. Wheels and tracks run as fast as the ground goes by, each side for itself in a curve.
3. **In the world:** a close dark shade under the hull and at each wheel, tracks in mud, sand and snow that stay for a while, dust, mud or snow thrown up by the kind of ground, spray in shallow water. **Machines remember:** wet to the height of the water they came through and then drying, mud from the shore, dust from the desert, snow. One picture of dirt for all, a few numbers for each unit.

Rules of this work:

- Only for the eye: no rule, save or fingerprint changes.
- What moves is moved by the shader from numbers that are there anyway, or by the program for units near the camera only. 300 units in battle must not cost more than 3 % on either side: measure as in [../hits-units.md](../hits-units.md). A shader has room for 32 varyings, and `game/unit.gdshader` is full: pack two numbers in one.
- From 205 m a battle must stay calm and readable.
- `tools/inspect.sh FOLDER halberd bastion ...` takes the pictures of before and after. A fresh judge who does not know which is which must prefer the new ones, with [../long-run/judge.md](../long-run/judge.md); the goal is 7 for rest, move and world. What nobody notices goes out again.

**First sign of life:** the tank and the collector of both unions, before and after, as `docs/long-run/alive-first.jpg`. Tell the coordinating session the hash. The page of this work is `docs/alive.md`.
