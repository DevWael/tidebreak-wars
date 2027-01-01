# The air: aircraft and sky

The brief: [next/sky-alive.md](next/sky-alive.md). Only for the eye. Where an aircraft is, when it fires and what it hits is as before, and so are saves, replays and matches together. No new sound and no new text. What was there before stands in [motion-two.md](motion-two.md).

Each pair of rows is one aircraft: above before, below now.

![Kestrel, Hammerhead and Lammergeier before and now](long-run/sky-alive-first.jpg)

## What a player sees

| What | Before | Now |
| --- | --- | --- |
| Jets in a curve | All lean by the same rule, and look where they fly from the first moment | They roll first, and then the nose comes around. Ailerons, rudder and tail move |
| Each jet | One way for all | 15 of their own: a Kestrel snaps over in a fifth of a second, a Swallow goes too far and swings back, a Nightjar leans wide, a Blizzard takes its time, a Night Crane trembles in its wires |
| Hard curves and wet air | Nothing | A thin line of cloud from each wing tip, gone after a second. Slow and wide curves leave none. With the afterburner a cone of cloud stands around the hull for a moment |
| Start | Level, with the same small flame | Nose up, a long flame with bright knots, and the wheels fold away one after the other |
| Landing | It sinks onto its pad | Wheels and flaps come down and the nose rises. It touches the field a few metres short, the tyres smoke, it rolls to its place with the nose up, and the wing tips drop. On a deck or a field on sea legs too |
| Airfield by night | Dark pads | Blue lamps at the corners of each pad, and light on it |
| Helicopters | Nose and turn are one, and at the start the nose hangs down 45 degrees | They lean first, and the tail swings out behind. The nose goes down by 16 degrees, that of the Lammergeier by 10 |
| Lammergeier | Stiff | The wings bend and beat with their rotors, the head looks around, the legs lie back in flight, and the claws open over what it wants |
| Simurgh | Only the wings beat | The head looks around, and the tail steers |
| Iron Zeppelin | All engines always run | At rest they stop. They start one after the other, rudders and elevators move, and it sways with the wind. At rest its ropes hang down and swing |
| Balloons of France | They stand upright | The wind leans on each, and lets go |
| Dragon Kite | Fire with lines of shots in it | Only fire, in one stream |
| Hornets, Night Crane | They fly in step | Each has its own small way of staying there |
| Badly hurt | Smoke | It hangs on the side where it was hit, and is caught again and again |
| Shot down | All in the same spiral | Eight ways: fighters roll over the wing that was hit, flying wings slip from side to side like a leaf, heavy ones dive, rotors whirl, light ones flutter, a bird folds up, drones tumble, gas sinks. A dark line stays behind them. What falls on a house lies on its roof |
| Sky | Shadows of clouds, gulls at the sea | Now and then a flock crosses: starlings that turn like one body, geese in a wedge, flamingos on the Nile and the Salt Coast, egrets in the south. At the edge of a storm soft rays stand on the ground. In the evening the low sun lies in a high haze, in the colour of each coast |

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

## Decisions

- **Nothing of it is in the rules.** All of it is worked out between two ticks from what the picture knows anyway. Nothing of it is saved: after loading an aircraft hangs level for a moment.
- **No new look into a picture.** Lines, cones and smoke are pieces of the effects that were there, rays are beams of searchlights, birds are gulls in another coat.
- **The roll after landing is only drawn.** For the rules an aircraft stands on its pad from the moment it touches down.
- **Birds and rays are rare on purpose.** A flock comes every one or two minutes, a ray needs seconds to come and go, and none of them throws a shadow on a unit.
- **The simple renderer** (`gl_compatibility`) shows lines, wheels and falls, but the parts of the wings stay still: it has no room for the six numbers.
- **A model that is made anew** has no hinges. Run `tools/blender/surfaces.py` on it and import it. The tool refuses a model that is cut already: take the whole one first.

`--old-air` after `--` shows how it was before (the models keep their new parts, but nothing moves them).

![Six more, before and now](long-run/sky-alive-each.jpg)

## The judge

A fresh eye saw twelve pairs drawn by lot from 41, without being told which was which, in mixed order. **Now was better in six, before in three, three were equal.**

| Pair | Before | Now | |
| --- | --- | --- | --- |
| Nightjar, start | 4 | 8 | wheels, long flames, raised nose |
| Kestrel, curve | 6 | 8 | steeper, and the lines draw the turn |
| Blizzard, start | 5 | 7 | wheels and thrust |
| Night Owl, landing | 5 | 7 | legs down, wings tilted, smoke |
| Night Crane, start | 5 | 6 | |
| Zeppelin, curve | 4 | 5 | |
| Boar, landing | 6 | 6 | nothing to tell apart |
| Kestrel, fall | 6 | 6 | |
| Boar, start | 5 | 5 | both hang by the tail as on a string. *Repaired: 4 to 7* |
| Hornets, start | 6 | 5 | too tame. *Repaired: 6 to 6* |
| Hammerhead, fall | 7 | 5 | the rotor hung upright in the air. *Repaired: 5 to 7* |
| Night Crane, fall | 7 | 5 | it blew up before one saw it fall. *Repaired: 5 to 5* |

A second fresh eye saw the last four again after the repair, in the same way: two are better now, two are equal. So of the twelve none is worse than before, and four are no better. These marks come from pictures, six for each strip, and not from a film.

## Costs

- A battle of 300 with 40 aircraft in it (Kestrel, Hammerhead, Nightjar, Lammergeier), measured with everything of this page on and off by turns in one run: **1.1 % more** work for the scripts of a picture, 3.54 in the place of 3.50 ms. That is the middle of eight runs, and the numbers jump: a single run said anything from 3.7 % less to 8.8 % more. Of two runs one always begins with "on" and one with "off", because the same stretches of a battle cost differently. The limit was 3 %.
- So it is measured: `--weigh=fight --map="Storm Coast" --headless --fixed-fps 60 --parts --blink-air --kinds=...`, and once more with `--swap`. "Off" still has the finer models, so their part is not in it.
- `--budget --battle` passes.
- Beyond zoom 150 the bright knots in a flame are left out, beyond 330 the lines at the wing tips and the cone.

## Not done, or not proven

- **Crews** run to an aircraft with fuel, go back before it leaves and wave after it: that was there, and nothing is new in it. On a field on sea legs and on a deck there are still none.
- **Hot air** is steam and light behind the jets. The ground behind them does not shimmer: that needs one more look into the picture.
- **A look for each coast and hour:** the birds and the colour of rays and haze are of each coast. The clouds and their shade are as they were.
- **Decks:** how high an aircraft is over the deck of its mother ship is counted now, and nobody has looked at a picture of it.
- **Hornets** lean all at the same moment. They fly apart, and not in step, but their start still looks like one block.
- **Simurgh** looks nearly as before. What moves is small.
- **Rays at the edge of a storm** are very faint.
- **No graphics card** was there: pictures come from a processor, and what it costs a graphics card is only counted by `--budget`.
- **Tests:** after the newest shared state was joined, weight, breaking, flyers, units, night, weather, nature, life, replays, saves, lightfire, land and budget pass. The rules were not touched, so their tests were not run, nor was the full test. Costs and strips were taken just before that.
