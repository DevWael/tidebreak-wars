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

- `world.CanPlace(type, cell)` says whether the ground is level, free and clear of every vent, so that vents can be captured. An extractor will need an exception there. Then `world.Add(type, player, cell)` puts the middle of the building right there, and nobody drives over the cells under it (`Map.Under`) until it is gone. A unit that stands there drives out by itself.
- It ignores orders to move. It is not repaired for nothing, does not count for the army limit or lost units, and holds no vent.
- The sea never closes it. Which building may stand where, and what the Flood does to it, is still to be decided.
- `reach_mm` keeps the ground around it free of parked units.
- The screen asks for the type of a unit, never for a list by `Mover`: buildings are a fourth kind. `Snapshot.Army` leaves buildings out.

**The frame for bases** is in `Match.Bases.cs`. Each player of the set-up has a `PlayerState` in `match.Players`: `Money`, `PowerMade`, `PowerUsed`, `LowPower` and `Queue`, a list of jobs. The orders:

| Order | Units | Type | Cell | What it does today |
| --- | --- | --- | --- | --- |
| `Build` | the building that makes it | what | | Adds a job to the queue |
| `Cancel` | the building that makes it | what | | Takes the newest such job out and gives back what was paid |
| `Place` | | what | where | Puts a `Ready` job on the map, when the ground allows |
| `Sell` | buildings | | | Pays half the price of the health that is left, and removes them |
| `SetRally` | buildings | | where | Sets `world.Rally[i]` |

Left for the thread that builds money and bases: income, paying and working on the jobs (`Paid`, `Ready`), what may make what, the distance to the base, a check that a building never shuts a base in, what low power does, and new units that leave a building for the rally point. The computer player does not build and leaves its buildings alone; it counts armed enemy buildings as groups that stand still.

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
- The screen gets everything from `Snapshot`, where an enemy out of sight is not `Alive`. Do not read `Match` for anything about the enemy. For ground, ask `Snapshot.Knows` before a text, line or pointer says something about a place.

## Match

- `new Match(setup)`, where `MatchSetup` says everything that is decided before the match: seed, players with side and computer level, points to win, start money, whether the map is known, and the map. `MatchSetup.Duel(seed, blue, red)` is one against one.
- **Play it again:** `new Match(setup, replay: true)` and give it the orders in `match.Log` at their ticks.
- **Vents lie elsewhere in every match.** `new Map(seed)` lets `Places` choose them: three with one in the middle, or four without. Whatever else should be hidden and fair (salvage, things to capture) goes through `Places` too, always in mirrored pairs. A `Map` without a seed has fixed vents, for tests.
- Vents are a list on the map, `world.Map.Vents`. `match.Owner`, `Capture` and `Contested` have one entry for each of them.
- `match.Fingerprint()` covers everything that can differ between two computers. If you keep something new in `Match` or `PlayerState` that can change the result, add it there.

## The rules of the rules

- Whole numbers, one seeded generator (`world.Random`), no clocks, and no loops over things without an order.
- What a unit does must not depend on the number of its slot.
- `crowd 300 5 1` prints the fingerprint that `Expected` in `game/SpeedTest.cs` must have. `bots` prints one for whole matches. Only one branch at a time changes them.
- Before a merge: rule tests, self-test, crowd test, and `bots 100 Hard Hard` and `ladder 40` when the fights can change.
