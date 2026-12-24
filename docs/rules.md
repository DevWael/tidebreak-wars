# The rules, for whoever builds on them

A short map of `src/Rules` for the threads that add to it. The code says how; this page says what to use and what not to do.

## Units

- A unit lives in a **slot**: `world.X[i]`, `world.Health[i]` and so on. `Alive[i]` first, always.
- What it is: `world.TypeOf(i)`, a row of `data/game/units.csv`. How it moves: `world.Kind[i]` (land, hover, ship). Do not ask "is it a tank"; ask what you mean: `Kind == Mover.Land`, `TypeOf(i).Ability == Ability.LockDown`, `TypeOf(i).Damage == 0`.
- Who commands it: `world.Player[i]` (up to 6). Whose side it is on: `world.Team[i]` (0 or 1). Allies share a side: sight, vents and points go by side; orders, money and army limits go by player.
- **Slots are used again** 10 seconds after a unit is lost. Whoever keeps something about a unit for longer than a tick has two ways: remember its **id** (`world.IdOf(slot)`; `world.SlotOf(id)` is -1 once the unit is gone), or start afresh when `world.Generation[slot]` changes.
- A new list for each unit is made with `Each<T>()` in the constructor of `World`. Then it is emptied for a new unit and counts in the fingerprint by itself.

### Add a unit

1. Add a row to `data/game/units.csv`. All cells are whole numbers; the heading says the unit of measure. `turn` is in 1/1000 of a radian for each tick. `hull_mm` lists the middles of the circles that make up the hull, and `reach_mm` is the length from the middle to the bow. `prefer_*` is how much it likes a target of that armour, in percent, and 0 means that its weapon cannot hit it.
2. Name a model that `game/UnitModels.cs` knows. Several types may share one.
3. Run `python3 tools/check.py`: it compares the row with the object reference.

Keep the first three rows where they are until `MoverData` is gone.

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
- Vents are a list on the map, `world.Map.Vents`. `match.Owner`, `Capture` and `Contested` have one entry for each of them.
- `match.Fingerprint()` covers everything that can differ between two computers. If you keep something new in `Match` that can change the result, add it there.

## The rules of the rules

- Whole numbers, one seeded generator (`world.Random`), no clocks, and no loops over things without an order.
- What a unit does must not depend on the number of its slot.
- `crowd 300 5 1` prints the fingerprint that `Expected` in `game/SpeedTest.cs` must have. `bots` prints one for whole matches. Only one branch at a time changes them.
- Before a merge: rule tests, self-test, crowd test, and `bots 100 Hard Hard` and `ladder 40` when the fights can change.
