# The air: aircraft and sky

The brief: [next/sky-alive.md](next/sky-alive.md). Only for the eye. Where an aircraft is, when it fires and what it hits is as before, and so are saves, replays and matches together. No new sound and no new text. What was there before stands in [motion-two.md](motion-two.md).

Each pair of rows is one aircraft: above before, below now.

![Kestrel, Hammerhead and Lammergeier before and now](long-run/sky-alive-first.jpg)

## What a player sees

| What | Before | Now |
| --- | --- | --- |
| Jets in a curve | All lean by the same rule, and look where they fly from the first moment | They roll first, and then the nose comes around. Ailerons, rudder and tail move |
| Each jet | One way for all | 15 of their own: a Kestrel snaps over in a fifth of a second, a Swallow goes too far and swings back, a Nightjar leans wide, a Blizzard takes its time, a Night Crane trembles in its wires |
| Hard curves and wet air | Nothing | A thin line of cloud from each wing tip. With the afterburner a cone of cloud stands around the hull for a moment |
| Start | Level, with the same small flame | Nose up, a long flame with bright knots, and the wheels fold away one after the other |
| Landing | It sinks onto its pad | Wheels and flaps come down, the nose rises, the tyres smoke, the wing tips drop |
| Airfield by night | Dark pads | Blue lamps at the corners of each pad, and light on it |
| Helicopters | Nose and turn are one | They lean first, and the tail swings out behind |
| Lammergeier | Stiff | The wings bend and beat with their rotors, the head looks around, the legs lie back in flight, and the claws open over what it wants |
| Simurgh | Only the wings beat | The head looks around, and the tail steers |
| Iron Zeppelin | All engines always run | At rest they stop. They start one after the other, rudders and elevators move, and it sways with the wind |
| Hornets, Night Crane | They fly in step | Each has its own small way of staying there |
| Badly hurt | Smoke | It hangs on the side where it was hit, and is caught again and again |
| Shot down | All in the same spiral | Eight ways: fighters roll over the wing that was hit, flying wings slip from side to side like a leaf, heavy ones dive, rotors whirl, light ones flutter, a bird folds up, drones tumble, gas sinks. A dark line stays behind them. What falls on a house lies on its roof |
| Sky | Shadows of clouds, gulls at the sea | Now and then a flock crosses: starlings that turn like one body, geese in a wedge, flamingos on the Nile and the Salt Coast, egrets in the south. At the edge of a storm soft rays stand on the ground |

## How it works

| File | What it has |
| --- | --- |
| `tools/blender/surfaces.py` | Cuts ailerons, flaps, elevators, rudders, heads, legs and claws out of the finished models, and says around what they turn |
| `game/UnitModels.Surfaces.cs`, `UnitModels.Wings.cs` | Those hinges, and how an aircraft is steered: six small numbers that lie over its colour, where vehicles have the way of their wheels |
| `game/unit.gdshader` | Turns the parts, and bends the wings |
| `game/Soaring.Manners.cs` | The way of flying of each jet |
| `game/Battle.Aloft.cs`, `Effects.Aloft.cs` | Flames, lines and cones of cloud, smoke of tyres, lamps of an airfield, roofs for what falls |
| `game/Undercarriage.cs` | Wheels |
| `game/Collapse.Falls.cs` | Eight ways of falling |
| `game/Flock.cs`, `SunRays.cs` | Birds, and light at the edge of a storm |
| `game/Inspect.Flights.cs`, `tools/flights.py` | The film strips of this page |

`--old-air` after `--` shows how it was before (the models keep their new parts, but nothing moves them).
