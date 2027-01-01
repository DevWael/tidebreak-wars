# The base works, and the great weapons wait

What moves, breathes and carries in a base while one looks at it, and how a great weapon shows that it is nearly loaded. Only for the eye: prices, times, sight and ways are as before. Jobs 5 and 9 of [long-run/second.md](long-run/second.md). How a building is put up, and its lamps, snow and rain: [working-buildings.md](working-buildings.md). The people of a base: [life.md](life.md).

![Brine Extractor, Extractor Bunker and Dragon Battery, before and now](long-run/bases-work-first.jpg)

## What one sees

| Building | What is new |
| --- | --- |
| **Brine Extractor** | A heavy piston comes up out of the tank and goes down, two collars on the pipe go against each other, steam on each stroke. One stroke in 3.5 seconds, each extractor at its own beat |
| **Extractor Bunker** | The drill is screwed up slowly and falls: glowing stones and steam |
| **Harbour Command** | Guards at the door and on the roof, steam from its back. A lorry leaves from here |
| **Command Bastion** | Two turrets look over the land, each for itself. Four more guards on the walls |
| **Foundry** | Ore, some of it glowing, runs up the belt. Its crane does not stand quite still while it waits. Embers at the furnace |
| **War Hangar, Airfield** | More crew. The fuel truck drives to the next place and back, the wind sock turns |
| **Oil Refinery, Oil Rig** | Steam from the cooler, the block goes up and down in its tower, men on deck |
| **Airship Mast** | The great lamp looks for its ship, and its cable goes along. Two men on the balcony |
| **Barracks, Drill Hall** | Six soldiers and the one who shouts at them: they march while others are trained, else they stretch their arms |
| **Field Hospital** | Nurses, and laundry on a line |
| **The lorry** | One for each base, two in a large one. It brings crates from the main building to the works. Gates open for it, and two men unload |
| **What is ready** | drives out of the open gate, and the warm air of the hall comes out with it |

| Weapon | Its slow thing | The more it is loaded |
| --- | --- | --- |
| **Sunflower Array** | leans to the sun | its petals open, light runs up its stem |
| **Dragon Battery** | a breath runs through its coil, the head sways | a glow wanders through the coil to its throat, the head rises, the mouth opens, embers come from its nose |
| **High Dam Sluice** | white water runs down the falls, lines of foam go out from a white foot, spray | the wheels of the gate turn faster, more spray |
| **Thousand Wings** | one drone tries its wings | up to ten fly around the hive |
| **Ash Mast** | the fire at its gates burns, a thin thread of ash | the fire fills the cracks and the slots in its ribs from foot to top; around the mouth one bowl of fire after the other is lit, one for each eighth; the mouth tears open; the column of ash grows |
| **Tsar Bomb** | the crew walks around the bomber | steam, then one pair of propellers after the other |
| **Missile Silo** | guards, a little steam | much steam, and in the last fifth the lid stands open a little |
| **Thunder Gun** | looks around | the lightning between its rails winds, more sparks |
| **Orbital Uplink** | rings of light run in | its needle rises, the rings run faster |
| **Crystal Spire** | a wave of light climbs through the crystal, dark salt before and behind it | (it is never loaded) |
| **Casting Pit, Deep Cradle** | a crust that drifts and tears, water with rings | while a giant is made: brighter, embers and bubbles |

![A base of each side at work, and the lorry](long-run/bases-work-base.jpg)

## How it works

1. **`BuildingLife.cs`** has one table: which building moves how, how fast while it waits and while it works, and where it breathes. A new building needs a line there.
2. **`building_life.gdshaderinc`** moves the parts of a model, by their place on it. No new models, no new drawings. How far a weapon is loaded goes into the same number as the clock, so nothing more is sent to the graphics card.
3. **`BuildingWork.cs`**: the belt, the laundry and the drones. **`LifeView.Decks.cs`**: people. **`LifeView.Trucks.cs`**: the lorry. It looks for its way beside the game and keeps out of the way of the army.
4. **`Battle.BaseLife.cs`**: steam, foam and sparks, up to 300 m away.

**To look at it:** `tools/base_life.py FOLDER brine-extractor,foundry --busy`, `... dragon-rain --loaded=0.9`, with `--old=GAME` for another state beside it. A whole base: `--inspect=FOLDER --town=4 --with=russia,usa`. `--still-bases` switches all of it off. **To test it:** `PARTS=life tools/selftest.sh`.

## Decided

- **The load tells nobody anything new.** The countdown of every player stands beside the clock for all. What is only remembered keeps the load it had when it was last seen.
- **Without power all of it stands still,** as the lamps and fans do. So a base without power is seen at once.
- **The lorry is only for the player's own side.** One would take it for a target elsewhere. It waits for tanks, turns back when it is stuck, and hides when there is a fight.
- **With Effects on Low** there is no steam, no belt, no drones and no lorry; the models themselves still move.
- **Calm:** nothing blinks, nothing is fast, steam is pale and thin.

- **The tank of the Brine Extractor stands still.** In the first state the whole head went up and down. A heavy tank does not hop.
- **The dam keeps its old water.** The first judge saw a net in the new one.

## The judges

Two fresh judges saw each building in two versions, without names, in random order: three moments from near and three from the height of play.

| | Pairs | New preferred | Same | Old preferred | Life, before and now | Calm, before and now |
| --- | --- | --- | --- | --- | --- | --- |
| **First** | 22 | 20 | 0 | 2 (main building, dam) | 4.8, 6.6 | 7.6, 7.4 |
| **Second**, after repairs | 16 | 15 | 1 (dam) | 0 | 4.8, 6.6 | 7.7, 7.4 |

**The first one was too kind to the buildings:** in the pictures of the old state they stood idle, and in those of the new one they worked. For the second both worked, and the builders had gone. The great weapons were loaded to 90 % in both.

**Best:** Thousand Wings 3 to 8, Dragon Battery 4 to 7, Field Hospital 3 to 6. **Least:** Command Bastion 6 to 6, War Hangar 4 to 5, Airship Mast 4 to 5.

## What it costs

| | Before | Now |
| --- | --- | --- |
| **Graphics card,** base and 40 buildings, High and Low: looks, points, triangles, drawings, bytes | | + 0 % (`tools/costs.py`) |
| **Processor,** 40 buildings from 205 m, scripts of a picture, middle of ten runs in turn | 2.34 ms | 2.46 ms, + 5 % |
| The same, average | 2.55 ms | 2.66 ms, + 4 % |
| With `--still-bases` | 2.47 ms | 2.43 ms |

- **The processor is only just inside the 5 %** that were allowed, and the runs lie farther apart than that (2.1 to 3.1 ms on both sides). In one and the same run, switched on and off (`--weigh=town --parts --blink`), it was 1 to 3 %.
- **The count of the graphics card** looks at the first pictures of a scene. A lorry on its way and a full cloud of steam are not in it.

## Not proven

- On a real graphics card nobody has looked at it. All pictures come from a software renderer.
- How calm it is for an hour: judges saw stills, no film.
- The last repairs (calmer dragon and hive, the squad farther from the runners, fire that climbs in the Ash Mast, the corner of the landing pad) came after the second judge. I have only looked at them myself.
- The Ash Mast, the dam and the Crystal Spire were made clearer after these judges: [long-run/crews-walls.md](long-run/crews-walls.md).
- Two dark marks of wheels are painted on the ground of the Airfield, and stay there when the fuel truck drives off.
