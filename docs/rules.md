# The rules, for whoever builds on them

A short map of `src/Rules` for the threads that add to it. The code says how; this page says what to use and what not to do.

## Units

- A unit lives in a **slot**: `world.X[i]`, `world.Health[i]` and so on. `Alive[i]` first, always.
- What it is: `world.TypeOf(i)`, a row of `data/game/units.csv`. How it moves: `world.Kind[i]` (land, hover, ship, or fixed for a building). Do not ask "is it a tank"; ask what you mean: `Kind == Mover.Land`, `TypeOf(i).Ability == Ability.LockDown`, `TypeOf(i).Damage == 0`.
- Who commands it: `world.Player[i]` (up to 6). Whose side it is on: `world.Team[i]` (0 or 1). Allies share a side: sight, vents and points go by side; orders, money and army limits go by player.
- **Slots are used again** 10 seconds after a unit is lost. Whoever keeps something about a unit for longer than a tick has two ways: remember its **id** (`world.IdOf(slot)`; `world.SlotOf(id)` is -1 once the unit is gone), or start afresh when `world.Generation[slot]` changes.
- A new list for each unit is made with `Each<T>()` in the constructor of `World`. Then it is emptied for a new unit and counts in the fingerprint by itself.

### Add a unit

1. Add a row to `data/game/units.csv`. All cells are whole numbers; the heading says the unit of measure. `turn` is in 1/1000 of a radian for each tick. `hull_mm` lists the middles of the circles that make up the hull, and `reach_mm` is the length from the middle to the bow. `prefer_*` is how much it likes a target of that armour, in percent, and 0 means that its weapon cannot hit it.
2. Name a model that `game/UnitModels.cs` knows. Several types may share one.
3. Run `python3 tools/check.py`: it compares the row with the object reference.

## Buildings

A building is a unit whose mover is `fixed` and whose speed is 0: one more row in `units.csv` with `width_m`, `depth_m` and `power`. Health, damage, targets, weapons and sight work as for any unit, and damage also counts the `structure` column of `damage.csv`. What differs:

- `world.Add(type, player, cell, legs)` puts the middle of the building right there, and nobody drives over the cells under it (`Map.Under`) until it is gone. A unit that stands there drives out by itself.
- It ignores orders to move, does not count for the army or lost units, and holds no vent.
- `reach_mm` keeps the ground around it free of parked units.
- The screen must know the fourth value of `Mover`. `Snapshot.Army` leaves buildings out.
- The path planner goes round every building, also round one that the side has not seen yet. That is the one thing a route can give away.

**The sea.** `Map.FootingOf` says what a building would stand on: dry, floods, deep or uneven. `world.Legs[i]`: it stands on sea legs. `world.Offline[i]`: the sea stops it now. `world.IsFlooded(i, tick)` says it for any tick, because the tide is a schedule. A building that does something must ask `Offline` first.

**Where it may stand.** `Map.SiteFor` asks the ground, the sea and the neighbours, `match.CheckPlace` adds sight, distance, vents and money. Both answer with a reason (`Site`). `Map.Cuts` makes sure that nobody is shut in: it looks at the ring of cells around the new building and only searches further when the ring falls apart. An average check takes 0.04 ms.

## Matches with bases

`MatchSetup.Bases(seed, blue, red)` starts one: `Mode` is `Bases` and the map is `Map.Harbour`. There are no points and no free waves. A side loses when none of its buildings makes anything (`UnitType.IsCore`).

| File | What is in it |
| --- | --- |
| `data/game/units.csv` | Price, time, supply, `made_by` (any of them), `needs` (all of them), `build_range_m`, `income`, `stands_on` (ground, water or vent), `tab` of the build menu |
| `Match.Bases.cs` | `PlayerState`, `Job`, the questions of the build menu, and the orders |
| `Match.Production.cs` | Income, power, work on the queues, new units, repairs, who has lost |
| `Match.Salvage.cs` | Salvage fields (`match.Fields`) and wrecks (`match.Wrecks`) |
| `Map.Placement.cs` | Where a building may stand |
| `Builder.cs` | The first opponent: a fixed list of buildings, honest sight and money |

| Order | Units | Type | Cell | What it does |
| --- | --- | --- | --- | --- |
| `Build` | the building that makes it | what | | Adds a job to the queue. Ask `match.MakerFor` for the building |
| `Cancel` | the building that makes it | what | | Takes the newest such job out and gives back what was paid |
| `Place` | | what | where | Puts a `Ready` job on the map; `Legs` adds sea legs. A `Refused` event when it cannot |
| `Sell` | buildings | | | Pays half the price of the health that is left, and removes them |
| `Repair` | buildings | | 1 or 0 | Repairs for money, or stops |
| `SetRally` | buildings | | where | Sets `world.Rally[i]`, where new units go |

**In a job's way.** `job.State` says why it does not go on: no money, army full, a needed building was lost, or a tank that waits inside for the Ebb.

**Countries.** `PlayerSetup.Country` is the id of a row in `data/game/countries.csv`, and `Bonus` (Country.cs) lists what a country can do better. The world works it out once for each player and type, so always ask `world.SpeedOf`, `RangeOf` and `SightOf`, never `UnitType.Speed`, `Range` and `Sight`, and `Blow(i, enemy)` for damage. Ask `match.PriceOf(player, type)` and `match.LegsCost(player, type)`, never `UnitType.Cost`. `MatchSetup.Forbidden` lists what nobody can make in a match; `match.Offers(maker)` leaves it out.

A tick does 100 parts of work on a job, times the speed of the player, or half of that when power is short. The questions (`WhyNot`, `Missing`, `CheckPlace`, `TicksFor`, `TicksLeft`, `Progress`) may only be asked between two ticks.

`bases 24 Medium Medium story` of the match tool plays whole matches and prints the first one minute by minute.

## What a map for bases needs

A new map is checked against this list. "Never floods" and so on is what `Map.FootingOf` says, for the whole building.

- **Home ground** for each player: high ground that never floods, room for the Harbour Command and at least 12 more buildings with their streets of 6 m (about 15,000 m²), level enough that two cells side by side differ by less than 0.45 m.
- **Two ways up**, each at least 34 m wide. Nobody can build within 8 m of them.
- **A harbour**: water that stays at least 1.1 m deep at Ebb, with room for a 30 x 26 m yard and ships around it, joined to the open sea at every tide. The yard must fit within 90 m of the walls of the Harbour Command, and the command must see it.
- **Four natural vents for each player**: one on the home ground, one in deep water, one on the lowland and one on the flats. The first is in sight at the start. An extractor needs 10 x 10 m of one kind of ground right at the vent, with 6 m free around it.
- **Two salvage fields for each player**, on flats that are dry at Ebb and flooded at Flood, nearer to the middle than the vents.
- **Way between the bases** at Ebb: 45 to 70 seconds for a tank.
- Ground on which something stands counts with its bumps: `FootingOf` answers "uneven" where slopes begin. A map with too little even lowland takes the choice of sea legs away.
- Vents and salvage in mirrored order: thing n of one side is thing Length - 1 - n of the other.

## Orders

`match.Give(new Command(player, kind, cell, target, units))`. Units and target are ids. The order is carried out at the start of the next tick, and it is ignored for units that are gone or belong to somebody else. The screen thinks in slots and turns them into ids in one place, `Snapshot.WithIds`.

## Sight

Each **side** has a `TeamView`: `world.Views[side]`. Whatever decides or shows something for a side asks the view and never the world.

- Now: `view.CanSee(slot)` for a unit, `view.Sees(cell)` for a place. Before: `view.Knows(cell)`, `view.Remembers(slot)`, `view.LastSeen(slot)`, `view.HasMet(slot)`. `view.Notices(event)` says whether a side hears of something.
- Units open their eyes by themselves, with the `Sight` of their type. **To give sight** in another way (a building, a sweep, a flare, an aircraft that looks over everything) call `view.Light(source, x, y, height, reach, until)`; `TeamView.FromAbove` is a height that sees over everything.
- **To block sight** (smoke, a fog bank) call `view.Land.Smoke(x, y, radius, on)`. Both sides share it.
- Eyes are kept as bits and only look again when they move by 4 m or the sea has lifted them, so 300 units cost about 0.1 ms a tick.
- In the crowd test `world.Views` is empty and everybody sees everything.
- `HiddenTests` moves an enemy that nobody sees and checks that nothing changes for the other side. If you add something that reads the enemy, run it.
- Enemy buildings stay as last seen: the rules remember the building (its slot is not used again before somebody has looked), and `Snapshot.Remembered[i]` holds its last picture. It can be attacked; the units go there and look.
- The screen gets everything from `Snapshot`, where an enemy out of sight is not `Alive`. Do not read `Match` for anything about the enemy. For ground, ask `Snapshot.Knows` before a text, line or pointer says something about a place.

## What a new map must know about places, sight and the chart

**Choosing places (`Places.cs`).**

- A match gives its seed to the map: `new Map(setup.Map, setup.Seed)`. `new Places(map, seed)` then draws from its own dice, so it never disturbs the match. Give each kind of thing its own seed (`seed + 1` for salvage), or a change to one moves all others.
- `Seabed(room)` lists the cells that will do: level, open to tanks at Ebb and to ships at Flood, in one piece with both bases, with that much room around, and not visible from where the armies start. That last part uses fixed distances (118 m from the base, 131 m from the fleet). A map where armies start in another formation, or with buildings that see 150 m, needs other numbers; `PlacesTests.At_the_start_no_side_sees_a_vent` tells you.
- `Pair(cells, gap)` takes a cell and its mirror image (`Mirror(cell)` = turned by 180 degrees), away from everything placed before. **Fairness comes from the mirror alone.** A natural map that is not the same when turned has to say itself which place belongs to which: give `Pair` another `Mirror`, or choose pairs by equal travel time for tanks at Ebb and ships at Flood, and check it with 100 bot matches.
- Lists such as `map.Vents` are in mirrored order: thing n of one side is thing `Length - 1 - n` of the other. The bot counts on it. Nothing may assume three vents, or one in the middle.
- On today's map the bases cannot move, because there are only two plateaus. With more start places, choose them here too and hand them to `Map.Home`. `Bot.GuessTheRest` and `Bot.Foresee` take the enemy's `Map.Home` as known; with several start places the bot has to find it first.

**What sight needs from a map (`Sightlines` in `Vision.cs`).**

- Only `map.Ground`. It makes cells of 4 m out of it, each the mean of four map cells, rounded down to half metres. So a bump below half a metre never blocks a view, and a wall one map cell thick may vanish: make cliffs, ridges and dunes that should hide something at least 4 m wide.
- The rule is: ground more than 3 m above the eye is a wall, and the eye is 2 m above the ground, or above the water for what floats. So a step of more than 5 m hides a base from tanks. A ship sees over everything up to 5 m above the water: 8 m at Flood. Hills of 5 to 8 m are the ones that the tide opens and closes, and they make the best scouting. Above 8 m nobody but aircraft looks over.
- Gentle slopes hide nothing from somebody on them. Forests do not block sight yet; `Land.Smoke` can do that for a place, at the price of looking again through all eyes.
- `Sightlines.Wide` and `High` come from `Map.Width` and `Map.Height`. A larger map needs `FOG_SIZE` in `game/fog.gdshaderinc` and `CHART_PLACE` in `game/chart.gdshaderinc` as well: they are constants in m.
- A look from low ground costs about 5 microseconds, one from high ground much less. Hilly maps cost more than today's; `VisionTests.Looking_is_cheap_with_300_units` measures it.

**How the fog and the chart are drawn.**

- `Fog.cs` paints one small picture, a point for each 4 m: red is "ever seen", green is "in sight now", both faded over time. It is a global shader value (`fog_map`), so every material can read it. `fog_on` is 0 where nothing is hidden.
- A new shader on the battlefield takes three lines: `#include "res://fog.gdshaderinc"`, then `fog_of(root)` for a whole object (in `vertex`) or `fog_at(place.xz)` for ground and water, and `remembered(colour, sight)` for the grey of ground out of sight. Objects of the scenery also grow out of the chart: see `scenery.gdshader`. **Whatever stands on the map without this betrays hidden ground.**
- The chart itself (`chart.gdshaderinc`) is drawn by ground and water alike on one flat sheet 1 m above the zero level (`on_sheet`), so no hill shows through. Keep the ground of all maps well below the camera, whose lowest eye is about 40 m up. The drawings are `chart.webp`, made by `tools/make_chart.py` as a distance field, and it must never show anything real. It covers -320 to 768 m by -320 to 720 m.
- Paper and ink are colours at the top of `chart.gdshaderinc`. They were chosen to stand apart from today's sand; check them against snow, desert and jungle ground, and against remembered ground.
- `tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME" 960x540 --fog` shows what the blue side would see.
- `Whereabouts.cs` ("where can he be now?") works out how far a lost enemy can have come. It is tested but not on the screen yet.

## Match

- `new Match(setup)`, where `MatchSetup` says everything that is decided before the match: seed, players with side and computer level, points to win, start money, whether the map is known, and the map. `MatchSetup.Duel(seed, blue, red)` is one against one.
- **Play it again:** `new Match(setup, replay: true)` and give it the orders in `match.Log` at their ticks.
- **Vents lie elsewhere in every match.** `new Map(name, seed)` lets `Places` choose them: three with one in the middle, or four without. Whatever else should be hidden and fair (salvage, things to capture) goes through `Places` too, always in mirrored pairs. A `Map` without a seed has fixed vents, for tests.
- Vents are a list on the map, `world.Map.Vents`. `match.Owner`, `Capture` and `Contested` have one entry for each of them.
- `match.Fingerprint()` covers everything that can differ between two computers. If you keep something new in `Match` or `PlayerState` that can change the result, add it there.

## The rules of the rules

- Whole numbers, one seeded generator (`world.Random`), no clocks, and no loops over things without an order.
- What a unit does must not depend on the number of its slot.
- `crowd 300 5 1` prints the fingerprint that `Expected` in `game/SpeedTest.cs` must have. `bots` prints one for whole matches. Only one branch at a time changes them.
- Before a merge: rule tests, self-test, crowd test, and `bots 100 Hard Hard` and `ladder 40` when the fights can change.
