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
| **High Dam Sluice** | foam rises at the sluice | the wheels of the gate turn faster, more foam |
| **Thousand Wings** | one drone tries its wings | up to ten fly around the hive |
| **Ash Mast** | the fire in its cracks climbs | faster and brighter, more embers |
| **Tsar Bomb** | the crew walks around the bomber | steam, then one pair of propellers after the other |
| **Missile Silo** | guards, a little steam | much steam, and in the last fifth the lid stands open a little |
| **Thunder Gun** | looks around | the lightning between its rails winds, more sparks |
| **Orbital Uplink** | rings of light run in | its needle rises, the rings run faster |
| **Crystal Spire** | light climbs through the crystal | (it is never loaded) |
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

@@REST@@
