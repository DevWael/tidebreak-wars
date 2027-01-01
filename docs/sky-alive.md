# The air: aircraft and sky

The brief: [next/sky-alive.md](next/sky-alive.md). Only for the eye. Where an aircraft is, when it fires and what it hits is as before, and so are saves, replays and matches together. No new sound and no new text. What was there before stands in [motion-two.md](motion-two.md).

Each pair of rows is one aircraft: above before, below now.

![Kestrel, Hammerhead and Lammergeier before and now](long-run/sky-alive-first.jpg)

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
