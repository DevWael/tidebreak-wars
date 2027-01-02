# The rules, for whoever builds on them

A short map of `src/Rules` for the threads that add to it. The code says how; this page says what to use and what not to do.

## Units

- A unit lives in a **slot**: `world.X[i]`, `world.Health[i]` and so on. `Alive[i]` first, always.
- What it is: `world.TypeOf(i)`, a row of `data/game/units.csv`. How it moves: `world.Kind[i]`. Do not ask "is it a tank"; ask what you mean: `Kind == Mover.Land`, `TypeOf(i).Ability.Holds`, `TypeOf(i).Damage == 0`, `TypeOf(i).Role`.
- Who commands it: `world.Player[i]` (up to 8). Whose side it is on: `world.Team[i]` (0 to 7; `world.Sides` says how many there can be). Allies share a side: sight, vents and points go by side; orders and money go by player.
- **Slots are used again** 10 seconds after a unit is lost. Whoever keeps something about a unit for longer than a tick has two ways: remember its **id** (`world.IdOf(slot)`; `world.SlotOf(id)` is -1 once the unit is gone), or start afresh when `world.Generation[slot]` changes.
- A new list for each unit is made with `Each<T>()` in the constructor of `World`. Then it is emptied for a new unit and counts in the fingerprint by itself.

### Sides, players and start places

Three numbers that were the same for a long time and are not any more:

| What | Ask | For |
| --- | --- | --- |
| **Player** | `world.Player[i]` | Orders, money, queues, country |
| **Side**, or team | `world.Team[i]`, `world.SideOf(player)` | Who is a friend, sight, vents, points, who wins |
| **Start place** | `world.StartOf(player)` | `Map.Home`, `Harbour`, `Front`, `VentCell`, `IsAtStart` |

- Never write `1 - team` or "the enemy": there can be seven. Compare `Team[a] != Team[b]`, go through `world.Views` and leave out the own one, or ask `world.IsSeenByEnemy(i)`.
- `Map.InBase(side, cell)`, `InEnemyBase(side, cell)`, `IsSafe(side, ...)` and `RetreatTime(side, ...)` take a **side** and know who sits where. `Map.Home`, `Front` and `Harbour` take a **start place**. With two start places both numbers are the same, so a mistake only shows on a large map: test there.
- Whatever has an order (first the nearest place, then from one corner on) begins at the other end for a player whose base looks north: `world.IsTurned(i)`, `Map.IsTurned(start)`. That took the place of `Team == 1`.
- `Match.Taker[v]` is the side that has brought a vent as far as `Match.Capture[v]` says (0 to `CaptureTime`). Another side has to undo that first. Several sides at a vent: `Contested`.
- **Who is out:** a player when he has nothing left that makes buildings or units. An ally takes over what he had, and `EventKind.PlayerOut` tells everybody. When a whole side is out and more than one is left, everything it still has goes with it, its vents are free, and `EventKind.SideOut` tells everybody. `match.IsOut(side)`. The last side wins.
- **Last buildings:** a side that has had nothing that makes units for two minutes, and had something before, shows its buildings to its enemies until it makes units again. `Match.LastStand.cs`; `EventKind.LastShown` marks each once on the small map.
- `MatchSetup.Teams(seed, map, "2v2v2")` makes a match for tests; `teams 1v1v1v1 story` of the match tool plays it. `PlayerSetup.Side` can be any mix, and `PlayerSetup.Start` chooses a start place. Without it `Seating.Deal` lets the seed decide, with allies beside each other. On a map with two start places there are exactly two sides, and allies share a place. How the screen tells the teams apart: [teams.md](teams.md).

### Add a unit

1. Add a row to `data/game/units.csv`. All cells are whole numbers; the heading says the unit of measure. `turn` is in 1/1000 of a radian for each tick. `hull_mm` lists the middles of the circles that make up the hull, and `reach_mm` is the length from the middle to the bow. `army` is the union, `role` is what it is for: code asks `types.Find("nato", Role.Tank)` and never for a name.
2. Its weapons are rows of `weapons.csv` (up to two: it fires the one that does more to its target), its ability is a row of `abilities.csv`, and small rules are words in `traits`:

| Trait | What it does |
| --- | --- |
| `figures=3` | A squad: one unit, drawn as three. The fewer are left, the less it does |
| `crushes` | Drives over enemy infantry |
| `repairs` | A crew of engineers: takes and repairs buildings, repairs machines |
| `flies=8` | For aircraft: m above the ground. A weapon hits it when its `ceiling_m` is as high: rifles reach drones and no jets |
| `jet` | It never stands still: it circles, attacks in runs and goes home to its field |
| `ammo=2` `rearm=14` | Volleys that it carries, and seconds on its field to load again. It needs a free pad to be made |
| `pads=3` | An airfield with room for three. With `pads=2` they lie 13 m to the left and right of the middle, as beside the Airship Mast: `World.PadAt` |
| `lasts=90` | It only works for so many seconds |
| `dives=15` | A submarine. In 2.5 m of water and more nobody finds it from further than 15 m |
| `sonar=40` | Hears submarines under water up to 40 m away |
| `quiet=65` | For a submarine: sonar hears it only from 65% of its reach. A sweep finds it like every other |
| `hacks=75` | A hacker: stops enemy buildings up to 75 m away for a while |
| `robs=30` | A spy: he wears a mask, and works for 30 tenths of a second at the door of an enemy building. See [spies.md](spies.md) |
| `comesback` | For a spy: he lives on after a theft. Without it he is gone |
| `sinks=10` | For who walks: in deep water nobody finds him from further than 10 m, but sonar does |
| `fins=300` | Swims at 300% of the speed of other soldiers |
| `jams=48` | Enemy drones within so many m fail and fall, and missiles at its friends lose half of their hit chance. Whoever has a radar sees it wherever it is |
| `dome=30` `store=3000` `refill=60` | A dome that reaches 30 m to each side and swallows shells, rockets, missiles and bombs from outside until its store (hit points) is empty. It then has to fill up before it stands again. Beams, lightning, flames and torpedoes pass |
| `aura=salt:20` | Puts every enemy within 20 m into a condition of `effects.csv` |
| `returns=35` `returns_m=45` | Gives 35% of a hit back to whoever shot from within 45 m |
| `buried=45` | A gun that lies under the ground between its shots: there it takes only 45% of a hit, and is seen only from near |
| `tunnel` | Soldiers of its side who are sent to it come out at the next one of the same player |
| `leaps=42` `climbs=40` `digs=420` | Crosses so many m in a straight line where the way round is much longer: see [Jumps, climbs and tunnels](#jumps-climbs-and-tunnels) |
| `skates` | Walks over the water, and does not swim |
| `rides` | Drives on with an order to attack-move, and shoots while it goes past |
| `still=20` | Whoever does not move or shoot for 2 seconds is seen only from 20 m |
| `stout` | Nothing drives over him |
| `charms=55` `calls=62` | Takes over one enemy crew within 55 m, or one enemy drone within 62 m: see [Taking over](#taking-over) |
| `loyal` | Nobody can take it over. Give it to everything that exists once only |
| `low` | Of an aircraft: hills and cliffs hide it like a tank |
| `pops` | The same until it shoots: it looks for a cliff by itself, comes up, shoots and goes down again |
| `circles=38` | A jet that needs no field: it flies around a place, 38 m from it, and fires all the time |
| `dodges=50` | So many of 100 shots miss it, besides those that miss everybody |
| `photo=44` | The ground 44 m around its way stays in sight for 12 seconds |
| `glides=42` | On the way to a target nobody hears it from further than this, until it drops something. Scouts and radar do |
| `overwater=150` | Percent of its fire while it is over water |
| `brood=wren:4`, `launches=95` | Carries so many small jets of that type and sends them at enemies within so many metres |
| `lifts=2` | Lifts light vehicles of so much supply |
| `grounded=ID` | It lands anywhere, and is this other type there: other weapons reach it |
| `serves=26` | On the ground it repairs all friends within so many metres |
| `chain` | With `figures`: they are drawn one behind the other |
| `uncrewed` | A robot: jammers and whoever `calls` drones work on it |
| `screen=13` `screens=65` | Friends within 13 m behind him take 65% less from what comes from the front, except from above, flames and lightning |
| `cheers=drums:26` | Puts every friend within 26 m into a condition of `effects.csv` |
| `poses` `ambush=80` | With `still`: looks like a tree, a rock or a wreck while it lies still, and its first shot from there does 80% more. It needs 4 seconds for that |
| `joins=15` `joint=14` | Each of its kind that stands within 15 m takes 14% off a direct shot at it, three at most |
| `paves` | The shallow sea freezes around it: see [Roads of ice](#roads-of-ice) |
| `mirrors=75` | Three quarters of a beam, a bolt of light or lightning go back to who shot |
| `swims=60` | For `hover`: it swims with 60% of its speed and takes a quarter more damage there |
| `stilts` | For `hover`: it stands on the ground of the sea and not on the water. Only for the eye |
| `single` | Its player has one at a time. No magnet moves it |
| `tends=24` `tending=150` | Repairs the machines of friends within 24 m, 1.5% of their health a second |
| `raises=ID` | The building that its ability `raise` puts up beside it |

   A weapon has a column for what it does to its target (`effect`, a row of `effects.csv`) and `traits` of its own:

| Trait of a weapon | What it does |
| --- | --- |
| `jumps=3` `over=18` `keeps=70` | Lightning: goes on to three more targets, each within 18 m of the last, each time with 70% of the damage. `over` is at most 26 |
| `splits=3` `over=14` `keeps=45` | A beam that hits up to three more beside its target, each with 45% |
| `heats=8` `hottest=300` | Each shot at the same target does 8% more, up to 300% |
| `returns` | Only for the eye: its drones fly home after the hit |
| `flushes` | Woods, houses and digging in do not help against it |
| `edge` | For whoever fights hand to hand: its reach counts from hull to hull |
| `hunts=200` | Does this many percent to whatever dives |
| `razes=70` | Does this many percent of its damage to buildings, turrets too |
| `leaves=cold:13:18` | Leaves a field on the ground: 13 m around, for 18 seconds, whoever is in it gets the condition |

   `effects.csv` has the conditions: how long, how long nobody can get it again, whether it grows by steps (`steps`) and what it becomes then (`then`), what it leaves of the speed, what more damage it means, whether everything stops, what it takes from aircraft, and how it looks. `bonds.csv` says who makes a building near him stronger. New ways of flying: `lightning` and `flame` hit at once, a flame everybody on its way, and `lob` is a very high arc. Whoever is in no condition costs no time. A condition with a `speed` above 100 or a `reload` below 100 helps. `World.Defences.cs` and `World.Conditions.cs` have the rules, `ArsenalTests`, `WarriorTests` and `VehicleTests` the tests.

3. Say in `words.txt` what it does, which enemies it is strong and weak against, and what the sea does to it, in simple words: the rules for them stand at the top of the file. The game shows it, and `python3 tools/army_page.py` writes [armies.md](armies.md) from it.
4. Give it a model in `UnitModels.Models` (a function in `tools/models`, made with `tools/make_models.py`, or in `tools/blender/models`, see [models.md](models.md); `tools/pack_models.py` packs one from the asset pack), a picture (`MODELS=name tools/portraits.sh`), a crew voice (`Voices.CrewOf`), and look at it in a fight with `tools/stage.sh`.
5. Run `python3 tools/check.py` and the self-test part `units`: they name what is missing. Then `bases 40 Medium Medium change`: the computer builds it by itself when it is worth its money (`Builder.Worth`, and for a defence `Builder.GoodFor`: `dotnet run -c Release --project src/SpeedTest -- defences` shows what it thinks of each, and `countries 30 Medium plain why` how often each is built).

### Ships

- **`Role.Vessel`** is for the ships of the arsenal. Like a `Warrior`, a ship of one country comes on top of those of its union and replaces none.
- **The effect `flare`** of an ability sends a light over the nearest enemy building that the side knows of and that its own gun reaches. The place is seen as long as the light burns. `EventKind.FlareUp` tells both sides, and the light and its edge are drawn for both. It fires by itself when the gun is ready and has nothing to shoot at.
- **At high water** whatever floats, ships and piers, reaches 25% further: `world.IsHighWater`, `world.RangeAtHighWater(player, type)`. `world.RangeOf(i)` has it in already. See [sea-power.md](sea-power.md).
- **The wake** follows `reach_mm`, so a small boat draws a small one.
- **No hull has a radius of more than 4.5 m:** the narrowest lane at low water is 14 m wide.

The ships of the countries can do more, in `World.Vessels.cs`. All of it hangs on words in `traits` of `units.csv`, only for `Mover.Ship`:

| Word | Meaning |
| --- | --- |
| `foils` | While it sails, everything with the flight `torpedo` passes below it: torpedoes, harpoons, charges and snares. `world.IsOnFoils(i)`. Drag of 40% or more takes the wings away |
| `settles=50` `settled_reload=60` | Where the water leaves it, it sits on the ground: it takes 50% of a hit and loads in 60% of the time. No flat is a trap for it. `world.IsSettled(i)` |
| `seats=8` | A transport with so many places. See the chapter Transports. `world.PassengersOf(i)`, `world.SeatsTaken(i)` |
| `plugs=110` | While it lies still within 110 m of a building of its player that makes something, the cell `power` counts for him. `world.IsPluggedIn(i)` |
| `breaks=ID:3` | When it is destroyed, three ships of that type come up where its parts were, in the next tick. `EventKind.BrokeOff` |
| `boats=ID:4` `boat_s=14` | Makes up to four boats of that type, one in 14 seconds, and each escorts it. `world.KeeperOf(i)`, `EventKind.Hatched` |
| `raises=ID` with a ship | The ability `raise` lays it into the water behind the stern. A ship with `lasts` is a **snare** (`type.IsSnare`): it takes no orders, belongs to no fleet, and goes away by itself. No two of a side lie within 14 m |

- `aura`, `dome`, `tends` and `stealth` work on ships as on everything else.
- **The computer** leads neither snares nor boats that have a mother. When she is gone, her boats join the fleet.

### What units do by themselves

`World.Mind.cs` chooses a place, `World.Combat.cs` a target. Around that:

| File | What |
| --- | --- |
| `World.March.cs` | A group with an attack-move goes together, with ranks, and closes up on the last 400 m: [arrive-together.md](arrive-together.md) |
| `World.Answer.cs` | Fire from out of reach, and buildings that are shot at |
| `World.Care.cs`, `Match.Care.cs` | Out of red areas, and home for repairs (`SetCare`) |
| `World.Wits.cs` | A switch for each of these, for each player. Only the match tool uses it |

- Whatever a unit has in mind by itself ends in `ForgetPlans`, which every order calls. A new list of that kind belongs there.
- **Is a change better?** `minds 50 24 without=Answers` lets crews with all of it fight against crews of before, the same army on both sides and each place both ways round. `march`, `home` and `whole` measure the way, an idle player's base, and whole matches. Measure at least with 10, 50 and 200 units.

**Measured on December 27, 2026,** crews with all of it against crews of before, on Wadden Sea, Storm Coast, Salt Coast and Great Delta. The points are what is left of the new army less what is left of the old one, in percent.

| Units on each side | Both attack, new : old | Points | One stands, one attacks, both ways round |
| --- | --- | --- | --- |
| 10 | 34 : 23 | +8 | +7 |
| 50 | 24 : 4 | +17 | +18 |
| 200 | 7 : 0 | +22 | +5 |

**What did not help,** so that nobody tries it again: to weigh targets by the harm they would still do, to help every friend who is shot at and not only buildings (the army came in pieces and lost), to join a fight with less caution. What helped most was not to count on friends to draw the fire. To change place only for a much better one (30 points in `ChoosePlace` and not 10) won even more fights, but the countries lost by it: the USA fell from 48% to 39% and Russia from 48% to 38% against their own union without a country. So measure `countries` too, with `less=Careful` to find out which habit it was.

Whole matches of two equal computers are even, 60 : 59: there it decides more what is built and when.

### Ways of moving

`Mover` says how it moves: `Land`, `Hover`, `Ship`, `Fixed` (a building), `Foot` and `Air`.

- **Foot** goes everywhere a hovercraft does, but wades at 70% and swims at 40% of its speed, and a swimmer cannot fight or work (`world.IsSwimming(i)`). It takes no harm. `Map.Shore(mover)` is the mover whose closed times say where it is in trouble: Land for Foot. Idle infantry leaves low ground like tanks do; with an order it swims.
- **Air** ignores the ground, the sea and all buildings, and uses no path search: a drone flies straight and otherwise behaves like any other unit. An **airship** (no jet, and its weapon is a bomb) bombs what is near it by itself: `World.Airships.cs` sends it over the best target within 75 m of its post, 110 m when it is aggressive, what can shoot at it first, and no two to the same target when there is another. Then it goes back. Hold ground and hold fire keep it where it is. Two airships never hang inside each other: from 5.5 m of radius on (`World.Airships.cs`, `DriftFrom`) they push each other apart by how deep their long hulls overlap, softly and with their own speed as the limit, and small aircraft give way to them. What circles all the time drifts away from others on the same round until they fly on two sides of it (`Berths`). Who flies 8 m lower or higher passes. `SpacingTests` measures the overlap and the jolts. Shot down, it falls for 1.6 s and hits everybody within 16 m, whoever he belongs to, and the ground burns for 8 s (`airship-wreck` and `wreck-fire` in weapons.csv, which no unit carries). **Jets** are flown by `World.Air.cs` (`Pilot` decides, `Fly` moves); `world.Air[i]` is Flying, Returning or Landed. An attack order goes on, sortie after sortie, until the target is gone. Fighters rise by themselves when something comes near their field. The computer makes one or two when it has seen bombers, airships, attack drones or jammers (`Builder._aloft`). A jet is repaired on every field where it has a place. Aircraft hold no vent and take no salvage. Every enemy within its sight sees an aircraft, whatever hill is between them.
- **Friends keep a little air between them** (`World.Room.cs`, `Wit.Room`), so that one can count them. Aircraft stay 1.2 times as far apart as both are long from the middle to the bow, foes in sight too, and whoever flies higher or lower as well: from above one sees no heights. Vehicles leave 1.7 m between two hulls. It is a soft step, 2 to 3 m a second for one that stands and a fifth of its speed on the way, there only sideways. It counts as no drive, so nobody is harder to hit for it; whoever is held up makes no room, and where the way is narrow it just does not happen. Nobody steps to where the sea comes earlier, nor on a bridge or on ice, nor out of a wood that hides him, nor among mines that his side knows. Who is locked down does not move at all (`StandCloseTests`). Soldiers, ships, jets, giants and escorts are left out, and all missions. Whoever waits on dry ground for the sea counts as parked, and so does who stands behind him and waits for the same water (`ShoreCrowdTests`); nobody on ground that never floods is pushed into the water.
- **One attack for units that cross the water at different times** (`World.March.cs`, `Muster`, `Wit.Musters`): when at least a quarter of a group, by its price, has to wait for the ebb on its way, the others go no further than the shore on which those wait, and all come together. Only on an attack-move of several, and only on ground that stays dry. Who was shot at in the last five seconds or meets an enemy does not wait. On Wadden Sea skiffs and soldiers came 117 s before the tanks, now 1 s after them. Between equal computers it changes nothing that can be measured (112 of 240 won).
- **A group goes as a front** (`World.Lanes.cs`, `Wit.Abreast`): from five units on, each has a lane beside the way for a move, an attack-move and a way home. The lanes are 3.5 m apart at least and 32 m from the first to the last at most. Whose place at the goal is on the left goes on the left. A kind with five and more takes the whole breadth for itself, the few of all others share it. A lane is only used on good ground that stays dry for a minute; 24 stops before a bridge or ice the lanes begin to close, and over it everybody keeps to the way. Who gets stuck keeps to the way too, and wagons that join their armour have no lanes. The ground is looked at every fourth tick (`_laneAt`): every tick cost half a millisecond with eight Admirals.
- **Where it is narrow one goes after the other** (`World.Queues.cs`, `Wit.Queues`, [drills.md](drills.md)). Of two friends who are both on their way, one goes first: who is nearer to the next narrow place on his way, and before all others who is just coming out of it. The other slows down from 1.5 m on and stands before he touches him. It is an order among all of them, so somebody can always go on. Friends who come towards each other do not wait, both go to their right. On a bridge that is wide enough for two every vehicle keeps to the right half when friends come the other way, else they go two abreast. Who is in front of a group gets a place at the far end of its block. Soldiers do not queue, nor does anybody who runs from the sea or stands where it comes within 90 seconds. Two hulls side by side share their push between all circles that touch, or they would bounce. Who stands and shoots is not pushed aside by those who come up behind him. A ship under way leaves water that is about to run off for deep water, and a vehicle that the sea has caught or cut off goes to dry ground; both keep their order and go on from there. Jets of one side slip aside from each other. It holds in missions too. Whoever changes how units move runs `drills` before and after.
- **It does what it was told, or what its card says** (`Wit.Obeys`, [drills.md](drills.md)). In an attack each takes a free place of its own in reach of the target. A mixed group shares one line. Hovercraft go home on a retreat. Crews repair from a free place beside the hull. On an attack-move nobody walks away from a target in reach just because the goal lies there. Jets use Afterburner and Low Pass by themselves, and an ability that could do nothing for anybody stays ready (`IsWasted`).
- **It finds room to stand** (`Wit.Parks`, `Wit.Berths`, [drills.md](drills.md), how units stand). Ships lie at berths by their length, in rows with the bows the same way, and wait outside when a bay is full. Nobody anchors in a narrow water. New vehicles stand in rows by kind in front of their factory, with the way out free. When the sea comes and all level places are taken, a slope or a tight place will do. Too many before a river bed that the sea takes soon wait on the bank, until the same order comes again (`Wit.Insists`). Near a goal means near by the way, so nobody stops behind the wall of a fort.
- Vehicles push infantry aside and never the other way round. A tank that moves over enemy infantry kills a squad in 0.7 s. Infantry on guard jumps aside once in five seconds.

### Jumps, climbs and tunnels

One rule for all three, in `World.Crossings.cs`, for everything that stands on the ground. A way is found as for everybody else. When a straight line saves enough of it, a shortcut is put into it: two stops that do not touch. At the first one the unit sets off, at the second one it is there again.

- `world.CrossingOf(i)` says how it crosses now, `CrossedOf(i)` how far it has come. `CellOf(i)` is already the place where it comes down, so whoever asks where it stands gets one answer.
- **A jump** takes a second or two, then it rests for 8 seconds. Only what shoots at aircraft hits it on the way.
- **A climb** goes over dry rock and is slow. Everybody can shoot at the climber.
- **A tunnel** is only for the order to move, on ground that stays dry, from 25 m on. Nothing hits him there. The enemy sees the furrow from 22 m, and for the last 3 seconds from everywhere: then it is known where he comes up, and he needs a second and a half to climb out.
- A crossing unit holds no vent and no place: ask `world.Holds(i)`.

### Taking over

`World.Charms.cs`. Whoever has `charms` or `calls` looks at an enemy for three seconds and leads him then, as long as he lives, sees and stays within one and a half times his reach. A hit on him makes him begin again. After that nobody takes the same unit for 10 seconds.

- Never: buildings, jets, whoever is `loyal`, and with `charms` drones and all aircraft. `calls` takes nothing but drones.
- The unit keeps its number and stays in the groups of its player. `world.NativeOf(i)` is whose it is, `world.Player[i]` who leads it now. A loss counts for whose it is.
- The side that lost it sees the one who did it all the time.

### Charging, magnets, mirrors and fire

`World.Vehicles.cs`. These are words in the `traits` of a weapon (`weapons.csv`), so any unit can have them.

| Word | Meaning |
| --- | --- |
| `charge_ms=2000` | The last two seconds of its loading time it has to stand and aim at the same target. Everybody sees the line. `ChargeOf(i)` says how far it is |
| `pierces` | Hits everybody on the line, as far as it reaches. `blast_mm` is how wide the line is |
| `pulls` | Whoever gets its condition is pulled to it in a straight line and held for as long as the condition lasts. Let go when the one who pulls is gone, switched off or has to move. Soldiers, aircraft, buildings and whoever is `single` are not pulled |
| `around` | Hits every enemy around it |
| `embers=4` `burns=60` | The ground where it hits burns for 4 seconds and does 60% of a shot in each |
| `spares` | Its blast hurts nobody of its own side |

- **What is pulled** never lands where it could not drive home again: the same rule as for a jump (`Crossing.Haul`).
- **What is thrown back** does to the shooter what it would do to one like him, so lightning does little to a Coil Crawler and much to a soldier. A splitting beam does not split at a mirror.

### Roads of ice

`Map.Roads.cs`. A road lies only on ground that is dry at low water, so it changes when a tank can go somewhere and never where: regions and ways stay as they are. It lasts 50 seconds after the last one who froze it. Ships break it, fire melts it. Whoever stands on it then is in the sea. Ask `map.IsClosed` and `map.IsFrozen` with the tick, and roads are in the answer.

### Aircraft of the big arsenal

Who flies how is a trait, never a type. `World.Flight.cs` has the low ones, the circling ones, the fast and the silent ones.

- **What a weapon hits** is `Body(i)`: the type itself, or on the ground the one that `grounded` names. `IsUp(i)` says whether it is in the air. Do not ask `Kind[i] == Mover.Air` when you mean that.
- **Landing** (`World.Landing.cs`) takes 24 ticks. Somebody has to be able to stand there; who `serves` lands on water too. A hurt crew with `set-down` lands by itself, away from the fight.
- **Small ones** (`World.Broods.cs`) are jets whose field is the large one. `IsYoung(i)`: they take no orders, count for no army and no loss, and nobody can choose them. A lost one comes again after 11 seconds. Without their mother they fall after 5.
- **Lifting** (`World.Lifts.cs`): the order to attack somebody it can lift, also a friend. It hangs over him for 2 seconds, and everybody sees that. A friend comes down softly where the next order says. An enemy falls: 55% of his health, and in deep water he is gone. Who shoots the aircraft down gets his vehicle back. `IsLifted(i)`: nobody reaches him, and he does nothing.
- **Fields** (`World.Fields.cs`) are places that put whoever is there into a condition: the ice of a bomb (`leaves=ID:METRES:SECONDS` of a weapon), or a crate for friends. They end by themselves.
- **What falls** from 1,200 health on hurts and burns who is below, like an airship: `World.FallsHard(type)`.

### Copies and storms

`World.Copies.cs`. The other side is told nothing about either, so the computer is fooled like a person. Whatever you write for the computer or the screen: **never ask `IsCopy` about an enemy.**

- **A copy** looks and moves like the unit beside it, obeys the orders that the real one gets, does no damage, holds nothing and counts for nothing. It goes with the first hit, after its time, or when a drone on a sweep looks at it.
- **A storm** hides everybody of its side from further than 9 m and slows the others. Over water it is half as wide.

### The two unions

`army` in `units.csv` is `nato`, `soviet`, `all`, or the id of a country. `PlayerSetup.Union` says whose army a player has: that of the union of his country, NATO without a country.

- Ask `match.Own(player, Role.Factory)` for the building or unit that somebody has for a job, and `TypeOf(i).Role` for what something is. A name such as `war-hangar` belongs to one union only.
- What belongs to a country or to everybody (`missile-silo`, the special units) names the NATO building in `made_by` and `needs`. The same kind of building of the Soviet Union counts as well.
- `oneway`: each shot is one drone of the group, which does not come back.
- `bases 100 Medium Medium soviet=1` plays NATO against the Soviet Union with the sides changed. `soviet=2` is Soviet against Soviet. The first light vehicles decide a lot: 10% on the Mule moved the result from 40% to 90%.

## Mines

`World.Mines.cs`, `MineField.cs`, `Map.Mines.cs`, `Match.Mines.cs`, and `Builder.Mines.cs` for the computer. Only in matches with bases.

- **Who lays them:** everybody with the trait `repairs` on land, every ship with a weapon in the water (`World.LaysMines`, `LaysAtSea`). A new ship can do it by itself. A mine on land costs 40, one at sea 80, paid when it is put down. Without money the crew waits.
- **The order** is `LayMines` with `Cell` and `CellEnd`: a line, or with `Target` 1 the rectangle between them. One cell alone is a small patch of five. `MineField.Places` says where they go, for the rules and for the screen. One order lays 24 at most, and 60 of a player can lie at the same time. Several crews share the field. In the plan of a unit each mine is a step of its own.
- **The hit:** three seconds after it was laid it goes off under the first enemy who touches it. One on land waits for everybody who drives or walks, one at sea for keels only: hovercraft and swimmers pass over it. The rows `land-mine` and `sea-mine` of `weapons.csv` say what it does. It slows its victim for three seconds. Own units and allies never set one off.
- **The tide clears them.** High water washes away what lies on low ground, and a sea mine that falls dry is gone too. What no tide reaches lasts 15 minutes, so there is an end where the sea stands still as well. The mines of a side that is out go with it.
- **Who knows of one:** `Mine.IsKnownTo(side)`. The side that laid it, whoever saw it laid, whoever finds it, and whoever is hit: then all within 24 m are known. Engineers find them within 26 m, drones within 30 m, sonar those at sea within 40 m at most. **Never use one that a side does not know** for the computer or the screen.
- **Ways lead round them:** each cell near a mine that the side knows costs time in the search for a way, few ticks for an own one and three seconds for one of an enemy. When there is no other way it leads through. Whoever drives towards a field when it is found looks for a new way once. `Map.MineCost` is null until the first mine lies, so other matches ask no further.
- **Clearing:** engineers on land, drones everywhere, one mine a second within 11 m. A drone has to hover for that; one that flies past only finds them. Who has nothing to do goes to those within 30 m of his post, unless he holds ground or holds fire. A blast on the ground sets them off too, so guns can clear a field.
- **A mine does not tell who laid it.** Its shot has a negative number in place of a shooter, `OwnerOf` knows the player from it, and nobody is shown.
- **The computer** counts where enemies drive near its buildings and lays a line across the place where most has passed, when it has money that waits. It never lays one within 160 m of where an enemy started or 80 m of what he has built, and none in the first 5 minutes (Admiral) to 10 (Easy). When it was hit, or knows of a field on its side of the map, it sends a drone or a crew, Easy only after three hits. `mines 1v1 40 Medium` of the match tool counts all of this and lets computers with mines play against some without: `who=half`, then `who=other` for the same matches with the sides changed. Always play both, one alone can be far off by chance. A mine that nobody could clear in 90 seconds is left alone for a while. On Wadden Sea they lay next to none, because they never have money that waits there; when they were made to, the mines hit nobody and only cost.

## Weapons and shots

- A volley is decided when it is fired: `Launch` draws the dice, puts a `Shot` for each round into `world.Shots`, and `Land` does the harm when its tick has come. So a match can be played again, and a shot still lands when its gunner has fallen.
- `flight` in `weapons.csv`: `instant` and `beam` are there at once; `bolt` and `shell` are quick; `missile`, `torpedo` and `drone` follow their target; `rocket` and `bomb` fly to a place, so whoever has moved on is not there. `Weapon.CanBeStopped` says what can be shot down.
- `blast_mm` hurts everybody in a circle, in full within 30% of it and a quarter at the edge. **Friends take 25%**, the gunner nothing. A shot that was ordered at a place (force attack) spares nobody but the gunner.
- `moving` is what the weapon loses in hit chance while its unit moves; 100 means it has to stand still.
- Ask `world.ReachOf(i, enemy)` for the reach against somebody, `Types.GunFor(type, enemy)` for the weapon, `Blow(i, enemy)` for what a volley does with everything that counts now, and `SpeedOf(i)` for its speed. Never the table: abilities, countries and ranks change these.

## Veterans

`World.Veterans.cs`. A crew rises at 2, 4 and 7 times its own price of what it has destroyed.

- `world.Rank[i]` is the level, from 0 to 3. `DeedsOf(i)` is what it has destroyed: its share of the harm times the price of the victim, so it does not matter who fires the last shot. Buildings count half. Buildings and one-way drones learn nothing.
- Damage rises to 106, 112 and 120%, the harm it takes falls to 95, 90 and 84%. The highest level also repairs 1% a second when it is left in peace. Both numbers are inside `Blow` and `Taken`, so units and the computer count with them already.
- The steps are small on purpose: two new tanks still beat the best one. In 80 matches of the computer, who led after 14 minutes won 65 of 73 with these bonuses and 68 of 72 without them, so they do not decide a match.

## Drones, lasers and jamming

`World.Drones.cs`. They answer each other, so that no army of one kind wins.

- **A drone** is whatever flies with the role `scout` or `drone` (`UnitType.IsDrone`). It moves and thinks like any other unit, only over everything. The sea does not matter to it, so the computer raids with it while the tanks stay at home.
- **A laser** (`guards`, and `shield` or `shield_ms` for the time it needs) stops one shot after another. The Lightkeeper takes 0.4 s for each, so it covers a tank against one or two missile teams, and many missiles at once come through. Its weapon reaches 15 m high: drones, no jets.
- **A jammer** (`jams`): `world.IsJammed(i)` says whether a drone obeys. It does not shoot, is slow, and loses 7% of its health a second. The place counts, not the sight, so nobody has to see anybody.
- Who only protects others (`Guards > 0`) holds back on an attack-move: it goes as far as it is safe, and never at the enemy.
- `EventKind.Intercepted` tells the screen of a shot that never arrives.

## Submarines

`World.Submarines.cs`. The tide decides where they can hide.

- `world.IsUnder(i)` says whether one is under water, `DepthOf(i)` why not. It needs `World.DiveDepth` (2.5 m) of water and three seconds. Less water lifts it up at once, whatever it is doing. Ask `world.IsDeep(cell, tick)` for any place and time.
- **Who finds it:** everybody within `dives`, whoever has `sonar` within that, and an active `Effect.Sweep` within its radius (a scout drone looks everywhere, a ship only on and under the sea). It is all in `World.FindsWithin`, and `TeamView.FoundWithin` is still the one place that says who hides. Somebody of that side must also have the place in sight. Whoever is found can be shot at by everything that hits ships.
- **Two kinds.** The Soviet Pike has a gun for the shore. The Moray of NATO has none (`UnitType.OnlySinks`), but it is quiet (`UnitType.Loud`), hears further, and one volley of two boats sinks a Pike. It loses against the same money of frigates by a little and can do nothing about anybody on land, so it is an answer and not a fleet.
- A torpedo that hits shows the submarine for 3 s, like every other shot. Silent Running (`Effect.Dive`) ends that at once and halves all distances for 10 s, but it is slow and unarmed then.
- Its gun only works above the water. Where it can hide it does not use the gun by itself, only on an attack-move or an order; then it comes up for 5 s after each shot.
- Crews think of it by themselves: `Judge` counts little harm at a place where nobody would find them, an idle one goes to deep water before the sea falls (`StayDeep`), and drones and frigates search when their side has met somebody who hides and cannot have gone far (`Suspects`). Nobody searches without such a reason, or the search would tell the player something.
- The computer (`Builder.Sea.cs`) lets its own lie in wait beside ships and harbours at every tide, and sends frigates and a drone to where it saw an enemy one last.
- The computer makes up to two that only sink ships when it knows of enough ships and yards that they can sail to (`Afloat`: with the sea off at low water often none), and leaves them out of attacks on land: they lie in wait like the others.
- `duels 4000 eyes` plays duels in which each side only shoots at what it sees.

## Hackers

`World.Hackers.cs`. The order `Attack` on an enemy building means "break into it".

- Breaking in takes 4 s within `hacks`; then the building stands still for 15 s (`IsHacked`, `HackerOf`, `HackLeft`): no weapon, power, income, work, sonar, radar or countdown. What an extractor earns meanwhile goes to the hacker's player. After that it has new passwords for 25 s (`PasswordsLeft`), so nobody can hold a building down for ever.
- **What stops them:** every hit on the hacker ends the link or the breaking in, and so does walking. A friend who pushes him aside does not. In the water he cannot work, so he goes on to dry land. A jammer beside the building seals it (`IsSealed`).
- While the link is up the other side sees where the hacker stands. Cover Tracks (`Effect.Hide`) stops that for 10 s. It does not hide him from who stands near him.
- On an attack-move they keep back like all who cannot shoot (`KeepsBack`) and take what is worth most within reach (`HackValue`). The reach is longer than that of every turret.
- `Snapshot.Hacks` has what the player may know: links to his own buildings, of his own hackers, and what he sees.
- The computer (`Builder.Hackers.cs`) sends one or two along with its army and to vents that nobody guards, and its nearest guards go for a hacker who has shown himself.

## Spies

`World.Spies.cs`, `Match.Spies.cs`, `Builder.Spies.cs`. All about them is in [spies.md](spies.md).

- For the rules a masked spy is **not seen** by his enemies (`TeamView.FoundWithin`), so nobody aims at him and no computer knows of him. What a person sees instead, one of his own riflemen, is only a picture: `Snapshot.PutOnMask`.
- `World.Unmask` shows him for 10 s. What calls it is the whole list of what gives a spy away.
- The order `Attack` on an enemy building means "rob it". What it gives hangs on the role of the building: `Match.LootOf`.
- A computer never asks whether somebody is a masked spy. It counts how often a mask has slipped where it can see (`Builder.CatchSpies`).

## Abilities

One on every unit, on F, a row of `abilities.csv`. `hold` stays on until it is let go and the unit cannot move; `burst` works for some seconds. While it works (`world.IsActive(i)`), the columns `speed`, `range`, `damage`, `reload` and `taken` count in percent. `effect` is for what numbers cannot say: see `World.Abilities.cs`. `auto` is whether units use it by themselves from the start; how they decide is in `ConsiderLock` and `ConsiderBurst`, for jets in `Pilot`.

**One key for a group** (`UseInTurn` in `World.Turns.cs`): a boost is for everybody. Where the work of one does for all around it (repairs, a storm, a crate, a sweep, a jammer, a flare) only as many begin as there is work for, and the others stay ready for the next key. What it looks and sounds like is in `game/Battle.Abilities.cs`: [abilities.md](abilities.md). A new effect belongs into `RunAbilities` or has a method of its own like `RunFireWalls`, and into `WorksAt`, which tells the screen where it would work.

## Engineers

The order `Attack` on an enemy building means "take it", and on a damaged friend "repair it" (`world.HasWorkAt`). A building can be taken below half of its health, a main building below a quarter; it takes five seconds, every hit makes the crew start again, and the crew stays inside. The match removes the building and adds it again for the new owner (`Match.HandOver`), so it gets a new id and the old queue is paid back.

## Buildings

A building is a unit whose mover is `fixed` and whose speed is 0: one more row in `units.csv` with `width_m`, `depth_m` and `power`. Health, damage, targets, weapons and sight work as for any unit, and damage also counts the `structure` column of `damage.csv`. What differs:

- `world.Add(type, player, cell, legs)` puts the middle of the building right there, and nobody drives over the cells under it (`Map.Under`) until it is gone. A unit that stands there drives out by itself.
- It ignores orders to move, does not count for the army or lost units, and holds no vent.
- `reach_mm` keeps the ground around it free of parked units.
- The screen must know the fourth value of `Mover`. `Snapshot.Army` leaves buildings out.
- The path planner goes round every building, also round one that the side has not seen yet. That is the one thing a route can give away.

**The sea.** `Map.FootingOf` says what a building would stand on: dry, floods, deep or uneven. `world.Legs[i]`: it stands on sea legs. `world.Offline[i]`: the sea stops it now. `world.IsFlooded(i, tick)` says it for any tick, because the tide is a schedule. A building that does something must ask `world.IsStopped(i)` first: the sea stands around it, or somebody has hacked it.

**Where it may stand.** `Map.SiteFor` asks the ground, the sea and the neighbours, `match.CheckPlace` adds sight, distance, vents and money. Both answer with a reason (`Site`). `Map.Cuts` makes sure that nobody is shut in: it looks at the ring of cells around the new building and only searches further when the ring falls apart. An average check takes 0.04 ms.

## Walls and gates

`Wall.cs`, `Map.Walls.cs`, `World.Walls.cs`, `Match.Walls.cs`, `PathFinder.Walls.cs`, `Builder.Walls.cs`. Walls are **no units**: they lie on the map like bridges, in pieces of 2 x 2 cells. So they take no slot, nobody aims at them by himself, and a hundred of them cost a tick next to nothing.

| Order | Cell | CellEnd | What it does |
| --- | --- | --- | --- |
| `Wall` | from | to | Builds a line, paid at once. `Legs`: with a gate in any case, as the computers want it |
| `Gate` | a piece | | The wall becomes a gate there, or the gate a wall |
| `SellWall`, `MendWall` | a piece | | Sells or repairs the whole line. Half the price of what is left or missing. Nobody repairs a piece that was hit in the last 5 seconds |

- **A line** is straight or has one corner. `match.PlanWall(player, from, to)` says before what it would be: each piece with the reason why it cannot stand, the gate, the price and the length. What cannot stand is left out, so a line may run up to a cliff or a building. It ends where the money ends.
- **Where:** the rules for buildings (own bases and those of allies, ground in sight, no vent, gold or place to capture), but also on slopes, ramps and the flats. The sea does not harm it. Factories, the main building and gold refineries keep four cells free.
- **Nobody is shut in.** `Map.CutsWalls` looks whether ground that belongs together would fall apart, for tanks, hovercraft and ships, and for tanks at high water too. Then the line gets a gate by itself, near its middle. Without room for one nothing is built. A gate cannot be made a wall again when that would shut somebody in.
- **Who gets through:** its own side through gates, soldiers of everybody over all walls with 14% of their speed, everybody else by breaking it. Ask `map.IsWalled(side, cell)`. `map.IsBlocked` does not know walls.
- **The way:** a wall of the enemy costs the search the time to break it, a third of what one unit needs (`World.BreakTime`). So who does much harm to buildings goes through more often, and others go round. Whoever comes to a wall on his way stops where his gun reaches it and shoots. On an attack-move enemies in reach come first. When a piece falls, all beside it go through the hole.
- **Harm:** as to a building. A shot at a unit does a quarter to walls inside its blast. Big weapons break walls too.
- **Who knows of it:** `Wall.IsKnownTo(side)`. `SeenAs(side)` is how it looked then. Whoever saw it believes in it until he sees that it is gone. As with buildings, a way can give away a wall that nobody has seen.
- **The computers** look for narrow places near their base that a line of up to 64 m closes from cliff to cliff, and otherwise put a line before a gun, on the side where enemies came from. Always with a gate. They repair and close gaps when it is quiet. `walls` of the match tool shows the narrow places of each map.

## Upgrades

Something that a player buys once and that all his units of some kinds have from then on: three for each union, one for each country. Each row of `data/game/upgrades.csv` is one.

| Column | What it is |
| --- | --- |
| `army` | `nato`, `soviet` or the id of a country, as in units.csv |
| `tab`, `for` | Who gets it: all units of that page of the build menu. `for` makes them fewer: `armed`, `light`, `heavy`, or `boats` for ships and hovercraft of every page |
| `gift` | What it does: one word of the enum `Gift` (`Upgrade.cs`), with its numbers in `percent`, `amount`, `reach_m`, `time_ms`, and a condition (`puts`) or a weapon |
| `cost`, `build_ms`, `made_by` | As for a unit |

- **How it is bought:** as a unit is. After all units the catalogue has one more `UnitType` for each upgrade, with `type.Upgrade` set, so orders, queue, price, replays and saves know it already. `Types.All` and `Types.Count` are units only; `Types.Kinds` has both. A second one is refused with `Lack.OnlyOne`. The price is the same for every country: a discount on units does not count.
- **Who has it:** `world.Upgrades[player]`, a bit for each row. A unit has what the player has who leads it now, so nothing is put on, and it stays when the technology building falls. Units that change hands change what they have: those that an ally inherits have only what he has bought. Ask `world.GiftOf(i, Gift.Arc)`. In a match without upgrades each of these questions costs one look, and the match is the same as before to the last bit.
- **A new row** with a gift that exists needs no code: parts, shots, computers and the menu follow. It needs a picture (`MODELS=ID tools/portraits.sh`, and a line in `Portraits.Upgrades.cs`) and its two texts in the languages. A new gift needs its rule in `World.Upgrades.cs`, a line in `Builder.Improve`, and a part in `UpgradeModels.cs`.

| Upgrade | Whose | What it does | What is seen |
| --- | --- | --- | --- |
| Arc Rounds | NATO | A hit of a vehicle whose shots have no blast jumps to one more enemy within 14 m, with 30% | Two coils, violet shots, lightning |
| Shield Packs | NATO | Soldiers take 60% less until 8% of their health is used up. Full again after 15 s of peace | A pack that shines and goes dark |
| Water Jets | NATO | Ships and hovercraft 14% faster | Two nozzles with jets of water |
| Fire Shells | Soviet Union | The ground burns for 6 s where a shot of a vehicle lands | Red drums, red shots, fire |
| Blast Plates | Soviet Union | The first 4 hits of 3% or more of its health do 65% less to a tank. New after 10 s of peace | Four plates that fall off one by one |
| Swim Vests | Soviet Union | Soldiers shoot while they swim, as fast as on land | Orange vests, higher in the water |
| Sky Flares | United States | After the first strong hit nothing hits an aircraft for 2 s, every 9 s. Not against light and lightning | Flares |
| Marker Shells | France | Who is hit takes 25% more for 6 s. Not aircraft and buildings | Green tips, green shots |
| Repair Arms | Germany | Vehicles repair themselves by 0.8% a second, also in battle | An arm that works, sparks |
| Salt Shells | Pakistan | Who is hit is 45% slower and takes 15% more for 3 s. Not aircraft and buildings | White tips, white shots |
| Dust Wheels | Ukraine | 28% of the shots at light vehicles that drive miss | Wheels with blades, a wall of dust |
| Shock Shells | Russia | A shot of a tank (one without a blast of its own) also hurts all enemies within 7 m, with 55% | A drum of rings, a ring that runs outwards |
| Spare Parts | China | A lost vehicle gives 20% of its price back | Yellow crates, "+300" |
| Sun Dishes | Egypt | Who is hit shoots 40% slower for 5 s | A golden dish, golden shots |
| Leaf Nets | North Korea | Vehicles that stand still are seen from 26 m only, and their first shot does 80% more | Leaves that spread when it stands |
| Wing Drones | Iran | A small drone beside each armed vehicle shoots too | The drone and its green shots |

- **The computers** (`Builder.Upgrades.cs`) ask every 12 s what their army would be worth with each upgrade, with the same question with which they choose units (`Compare`). They buy one when that is more than its price. A better level thinks further ahead, because later units have it too. A building that waits for money comes first. What they see on enemies they reckon with.
- **Measure it:** `upgrades` of the match tool lets an army with an upgrade fight one with more units for the same money, and `upgrades matches` whole matches in which only one of two computers may buy.

**No must, measured on December 27, 2026, on Wadden Sea.** Whole matches of two equal computers of one country, of which only one may buy: with upgrades 245 won and 223 lost of 480 (Easy 58:55, Medium 60:60, Hard 62:56, Admiral 65:52), 52% ± 2. That was with 28% for spare parts; with 20% China won 38 and lost 40.

These numbers and the table are from before December 28, 2026, when Arc Rounds went from 40 to 30%, Water Jets from 22 to 14% and Fire Shells from 4 to 6 seconds.

An army for 8,000 with an upgrade against the same army with more units for that money, 40 places both ways round. Points are what is left of one less what is left of the other, in percent; each is ± 3 to 5. Below 8,000 more units are better, above it the upgrade.

| | Against its own union | Against the other, better by |
| --- | --- | --- |
| Arc Rounds | -1 | -6 |
| Shield Packs | +21 | -9 |
| Water Jets | +3 | +1 |
| Fire Shells | -5 | +2 |
| Blast Plates | -4 | +3 |
| Marker Shells | 0 | +3 |
| Repair Arms | +7 | -1 |
| Salt Shells | -4 | +2 |
| Dust Wheels | +5 | -6 |
| Shock Shells | +5 | -8 |
| Spare Parts | -5 | -9 |
| Sun Dishes | +1 | -3 |
| Leaf Nets | -4 | -8 |
| Wing Drones | -1 | 0 |
| Sky Flares | aircraft do not fight each other here | +7 |

Shield Packs are strong against soldiers and weak against tanks. Leaf Nets are for who waits, and here both attack. Swim Vests do nothing on land, so only the matches say something about them.

**The countries** on that day (`countries 200 Medium plain`; [countries.md](countries.md) has the newest): United States 54%, France 48%, Germany 46%, Pakistan 58%, Ukraine 52%, Russia 58%, China 53%, Egypt 65%, North Korea 53%, Iran 61%. Before upgrades Germany had 46%, Egypt 61% and Iran 62%, so these three were outside of 47 to 60% already. The Soviet Union won 109 of 200 matches (107 before). **A tick** with eight computers takes 1.7 ms on average, as before.

## Matches with bases

`MatchSetup.Bases(seed, blue, red)` starts one: `Mode` is `Bases`. Every map works for both kinds of match. There are no points and no free waves. A side loses when none of its buildings makes anything (`UnitType.IsCore`); with more than two sides the others go on.

| File | What is in it |
| --- | --- |
| `data/game/units.csv` | Price, time, supply, `made_by` (any of them), `needs` (all of them), `build_range_m` (only base buildings have one: the circle around them, from middle to middle), `income`, `stands_on` (ground, water or vent), `tab` of the build menu |
| `Match.Bases.cs` | `PlayerState`, `Job`, the questions of the build menu, and the orders |
| `Match.Production.cs` | Income, power, work on the queues, new units, repairs, who has lost |
| `Match.Salvage.cs` | Salvage fields (`match.Fields`) and wrecks (`match.Wrecks`) |
| `Map.Placement.cs` | Where a building may stand |
| `Builder.cs` | The first opponent: a fixed list of buildings, honest sight and money |
| `Builder.Fleet.cs`, `Match.Seaways.cs` | Its ships: what the sea of a map is worth, how early it builds a yard, where a fleet stands to reach a target, who goes along to protect it, and what it does against ships |
| `Builder.Press.cs` | How it ends a match of more than two players: how large an attack must be, where it gathers, when it goes for the last buildings. After minute 18, with three or four players left, all go for the weakest together and stay with him (`Decides`); a person is not chosen because others attack him. Against the last enemy, when it is clearly stronger, it gathers twice his strength before it attacks (`Finishes`). `match.Road(start, to)` gives the dry way between two start places in m, or -1 |

| Order | Units | Type | Cell | What it does |
| --- | --- | --- | --- | --- |
| `Build` | the building that makes it | what | | Adds a job at the end of the queue, a power plant during a shortage at the front (`Match.Enqueue`). Ask `match.MakerFor` for the building |
| `Cancel` | the building that makes it | what | | Takes the newest such job out and gives back what was paid |
| `Place` | | what | where | Puts a `Ready` job on the map; `Legs` adds sea legs. A `Refused` event when it cannot |
| `Sell` | buildings | | | Pays half the price of the health that is left, and removes them |
| `Repair` | buildings | | 1 or 0 | Repairs for money, or stops |
| `SetAtOnce` | | | how many | On how many jobs each building of the player works at the same time, 1 at first. Defences count for themselves |
| `SetRally` | buildings | | where | Sets `world.Rally[i]`, where new units go |

**A lost main building.** Only the main building makes buildings, so a player who loses his last one may order a new one from anything he has that makes something (`IsCore`), at the usual price and time and without its `needs`. `match.LacksCommand(player)` says whether that is so now; `MakerFor`, `WhyNot`, `Missing` and `CheckPlace` answer for it by themselves, so nobody has to ask twice. What we decided about it:

- One at a time. It has a line of its own in the building that makes it, as defences do, and goes over to another when that one falls, is sold or captured, or stands still because of the sea or a hacker. It gets its money first: while it waits for some, units wait too. Who takes his old one back gets the money for an unfinished new one back.
- It may stand within 130 m of any building (`Match.RebuildReach`), on ground that the player knows but does not see now: from a yard in the harbour that is the old high ground, on every map.
- Buildings that the old one had begun stop, and what was paid comes back. One that was finished waits in another building until there is a base again, and keeps nobody from working. `CommandLost` tells the player.
- The staff goes on earning the 150 a minute of the lost structure, so nobody is stuck for good without money and extractors. That is also so for who sells it himself: he gets half the price, and a new one costs all of it. A side is beaten when nothing it has makes anything, as before.
- One of the other union does not count: it cannot make his buildings. But it makes something, so it can make his own main building.
- While one stands nothing of this is so: a second one is made by the first, with its needs.
- The computer orders it before everything else, on every level, and saves for it.

**Where one builds, and the base vehicle.** Everything but an extractor stands in the circle of 120 m around a base building of the player **or of an ally** (`UnitType.BuildRange`, measured from middle to middle). What stands beside an ally stays when his base falls. The computers do not use the ground of allies on purpose: they look for places around their own bases. No other building carries the base further, so nobody creeps over the map with turrets. Checked on every map: each start place has room for 22 to 47 factories, a yard, and six piers or more in that one circle.

- **`Match.BaseVehicle.cs`** has the rules, `World.Folding.cs` the time that it takes, `Builder.Settle.cs` what computers do with it. `Role.BaseVehicle` is the vehicle, `match.BaseOf(type)` and `match.VehicleOf(type)` say what becomes what.
- **`Unfold`** (one vehicle, a cell, `Legs`): it drives there and unfolds in `World.FoldTicks` (10 s). From the first moment it is a building with the same share of health that stands still (`IsFolding`, `UnfoldedOf`). `match.CheckUnfold` answers like `CheckPlace`, only that no base has to be near, that known ground is enough, and that the vehicle must be able to drive there (`Site.NoWay`). `match.Settlers` has those who are under way. Every new order ends it.
- **`FoldUp`** (base buildings, cell 1, or 0 to stay): the same the other way round. Who turns back halfway needs only the time that has passed. What the base was making is paid back, what it has built stays. It is refused when the vehicle would come out into the sea (`match.CheckFoldUp`).
- **It drives on land** like a tank and wades to 1.2 m, and drowns at high water like a tank. We kept it that way instead of letting it swim: so the tide decides when one moves house, and islands stay something for ships and hovercraft. At high water it only gets around on its own high ground.
- **It is loyal:** no Mesmer takes it over (trait `loyal`), or a base would change hands for good.
- **Who is out:** a player with a base vehicle is not (`UnitType.KeepsAlive`). While he has one he does not lack a main building either: he unfolds it instead of buying a new one.
- **Computers** grow with it: from minute 6 (Admiral), 8 (Hard), 10 (Medium) or 16 (Easy) on, with 3, 2, 2 and 2 bases at most, and until minute 18, 18, 20 or 30: with new bases all the time no match would end. The last two of a match build none any more. They wait until the army is large enough, nobody stands at their walls and no enemy they know of is stronger (who is behind needs an army first), look for a place with vents and places to capture around it that is nearer to them than to any enemy, send guards ahead, turn back when somebody stronger comes, and build a turret, a barracks and from Hard on a battery and a factory there. A computer without buildings unfolds its vehicle where it stands. With unlimited money there is no limit of bases or time: they send one whenever it is safe (`IsSafeToSpread` in `Builder.Growth.cs`).

**Gold and oil.** Matches with bases on a map with more than two start places have both (`match.HasGold`), unless money is unlimited. `player.EarnedFrom(Source.Gold)` says what each source has brought.

- **Fields** (`match.Gold`, `GoldPlan.cs` lays them from the seed): two small ones near each start place, a large one between every two neighbours, one very large one, or two with more than four players. The plan is drawn eight times and the most even one stays. `dotnet run -c Release --project src/SpeedTest -- gold 8 map="Storm Coast"` shows how far each player has it. A new map needs nothing for it: the plan keeps away from bases, vents, salvage, forts and places to capture.
- **A field** has `Left` and `Seen`, what each side saw there last. It grows again slowly (`Grows` a minute). Use `Seen` for whatever a player or a computer may know: it grows like the field itself, because everybody knows that gold grows.
- **Trucks** (`match.Trucks`, `Match.Gold.cs`, `Role.GoldTruck`, trait `holds=` in units.csv) work by themselves: the field that brings most for the time, no field with armed enemies at it, off low ground before the sea comes, home when shot at. An order of the player comes first; after a move the truck waits eight seconds and works again, after Stop it waits until it is told. `OrderKind.Harvest` sends it to the field at a cell, or to unload. A wreck holds half of its gold, for whoever comes.
- **A gold refinery** (`Role.GoldRefinery`) comes with one truck. It may stand up to 60 m outside the circle of a base when that is beside gold, but only where the truck can drive out: never in deep water, and on low ground only while it is dry.
- **An oil refinery** (`Role.OilRefinery`, `Match.Oil.cs`) earns by itself, each further one of the same base less: 100, 75, 55, 40, then 30 percent (`match.OilShareOf`, `NextOilShare`). Where there is gold an extractor earns 75% of what it does elsewhere (`IncomeOf` says how much), so that all sources together bring about as much as vents alone did. When it falls it hurts everything within 13 m of its walls at once and burns there for nine seconds (`match.Blazes`). One can light the next.
- **Computers** (`Builder.Gold.cs`) build a gold refinery behind the first extractor, or before it when there is no vent to have, and oil later. Medium and better send guards after whoever hunts a truck, and raid trucks of others that they have seen a moment ago. A computer without a vent that has gold or oil is not ruined: it goes on as usual.

**When money is short** (below 60) one job gets it until it is ready, `player.Turn`: a new main building, then what earns, then the base, then all else by turns (`Match.Purse.cs`). Only people have this rule: for computers, and for people before 0.27, all share it and crawl: [arrive-together.md](arrive-together.md).

**In a job's way.** `job.State` says why it does not go on: no money, no place left in the match (`Match.MostThings`, 4,000 units and buildings of all players; an army itself has no limit), a needed building was lost, or a tank that waits inside for low water.

**Unlimited money.** `MatchSetup.UnlimitedMoney` fills every player up to `Match.Plenty` in each tick. Prices are still paid and counted in `Spent`. Ask `match.UnlimitedMoney`, which is false in a match without bases.

**Countries.** `PlayerSetup.Country` is the id of a row in `data/game/countries.csv`, and `Bonus` (Country.cs) lists what a country can do better. The world works it out once for each player and type, so always ask `world.SpeedOf`, `RangeOf` and `SightOf`, never `UnitType.Speed`, `Range` and `Sight`, and `Blow(i, enemy)` for damage. Ask `match.PriceOf(player, type)` and `match.LegsCost(player, type)`, never `UnitType.Cost`. `MatchSetup.Forbidden` lists what nobody can make in a match; `match.Offers(maker)` leaves it out.

**Big weapons.** `match.PowersOf(player)`, `Countdown`, `IsHeld` and `CanStrike` say what a player has; `match.Strikes` what is in the air. Order `Strike` with the type of the building and a cell; a line and a way take `CellEnd` as well, several places take cells in `Units`. Order `Steer` moves what is steered. `Match.FromDanger(strike, x, y)` is the distance to the red area. All of this is public: everybody may read it, also about the enemy.

A tick does 100 parts of work on a job, times the speed of the player, or half of that when power is short. The questions (`WhyNot`, `Missing`, `CheckPlace`, `TicksFor`, `TicksLeft`, `Progress`) may only be asked between two ticks.

`bases 24 Medium Medium story` of the match tool plays whole matches and prints the first one minute by minute. With `without=airfield,skyguard` nobody can make those, which shows what a unit does to the matches, and `from=1000` plays other ones.

## Allies who help each other

Point 33 of [threads.md](threads.md). Nobody talks: the marks of [teams.md](teams.md#marks-of-allies) are all that a player sees. Who asks whom is in `Match.Allies.cs`, what a computer does about it in `Builder.Allies.cs`.

- **To ask is an order:** `AskAllies` with `Target` (destroy this) or `Cell` (go there and hold it), and `Type` for one ally, or -1 for all. The same again takes it back: the same target, or a place within 25 m. Something new takes the place of the old. Without `Target` and `Cell` everything is taken back. `match.Calls` has what everybody wants now. Only computers can be asked by a person.
- **A base that may fall asks by itself.** Every two seconds each player who has allies is looked at: armed enemies in sight within 200 m of a building that makes something, for at least 3,300 brine-fire and a quarter more than the friends within 130 m. It ends when they are gone.
- **When a computer goes.** It counts the units that get there in time over land and sea: 2 minutes to save a base, 5.5 minutes for the rest. Tanks only go when the way stays dry until they are there, ships only where they float, and hovercraft and drones at any tide. What it needs at home stays there. It goes when that is a real army, and together with the one who asks and with the other allies as strong as what is known there. Until then it says nothing, and there is no mark. It keeps on looking for 5 minutes when a person has asked.

| | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| Thinks about it after | 8 s | 2 s | 1 s | 0.5 s |
| Lends at most, of its army | 45% | 65% | 75% | 85% |
| Smallest army, in units of strength | 4 | 8 | 10 | 10 |
| Holds a place for | 1 min | 2 min | 2.5 min | 3 min |

- **On the way** it gathers on dry ground 170 to 300 m before the enemy, waits there up to 100 seconds for the army of whoever asked when that is near, and goes earlier when he has begun or the sea comes. Bombers strike when the army is there, or alone when nobody else gets there and they can finish it. It turns round when its own base is in danger, when it is beaten, when far more enemies are there than it knew of, or when it is taken back.
- **A computer asks** when it is too weak for its rival alone and the armies of its allies are what is missing, and when it goes anyway, so that all are there at the same time. It asks a person only when the computers are not enough. One ring at a time, for 30 seconds, and then none for 2 minutes after a base and 5 minutes after an attack.
- **What it brings:** `allies 2v2 30 Hard map="Great Delta"` plays teams with help against teams without, `asked 3v3 4 Hard` counts how often a person gets help. Results: point 33 of [threads.md](threads.md).
- **Fog:** allies share what they see. An ally goes to what his side knows, and an enemy who drives out of sight is given up after 25 seconds. What fell where nobody saw it still counts as there, until somebody looks.
- In a match without allies nothing of this happens, and its fingerprint is what it was.

## Places to capture

`MatchSetup.Landmarks` gives a match with bases on a map with more than two start places neutral places, `match.Landmarks`. Without it, on the small maps and in the race for vents there are none, and such a match has the fingerprint it always had. In the code they are called landmarks, because `Places` already chooses where vents lie.

| Place | How many | What it gives to whoever holds it |
| --- | --- | --- |
| Oil rig | Two for two players, one for each pair of neighbours with more: 2 for four players, 4 for eight, and with an odd number as many as players | 300 money a minute. Most stand on low ground, so soldiers reach them only at low water |
| Lighthouse | 1 | Sees 170 m far, over hills and walls |
| Field hospital | 1 | Heals all soldiers of the side by 1% a second in peace, within 45 m by 5% |
| Radio mast | 1 | Every 60 s it shows the largest group of enemies that the side does not see, for 10 s |
| Fort | Where the map has one | One or two guns, sight of 100 m, repairs everybody of the side within 45 m by 2.5% a second, 5 s after the last hit |
| Fortress | Where the map has one | Four guns, sight of 140 m, repairs in the same way by 4% a second, as far as the fortress reaches |

![Free places on the left, held ones on the right](../design/shots/places-to-capture.jpg) ![The fortress of Storm Coast in the hands of Germany](../design/shots/places-fortress.jpg)

- **Soldiers take a place by standing within 16 m of it for 12 seconds, engineers three times as fast.** We chose standing and not going in: it is what players know from the vents, it needs no new order, and nobody loses a crew. An enemy in the ring stops it, a tank too, but only people on foot take it. What was begun falls back when nobody is there.
- **A place belongs to a player** and helps his whole side. When he falls, an ally gets it, or it is free again.
- **It cannot be destroyed or sold.** Otherwise the one who is behind would burn it down, and the reason to go out would be gone. The guns of a fort can be shot down, which is how one gets in; they come back after 90 s, with half their health, when no enemy on the ground or the sea is within 60 m. At a change of owner the guns that stand change sides, and missing ones come one by one, every 30 s: with all four at once whoever is first at a fortress had won too much.
- **Everybody hears who takes which place,** and the plate and the small map show it. When a player falls and an ally gets his places, or they are free again, there is no news of its own. How a fight for it goes only shows to who sees it.
- **Where they lie** is decided by `LandmarkPlan.cs` with the seed: level ground, at least 165 m from every base and 48 m from every vent, and about equally far on foot for the start places that are played. When one pair of neighbours has no room for a rig, nobody gets one. The forts of the map lie where it has them, and they are not equally near.
- **The computer** (`Builder.Landmarks.cs`) sends squads of its own, but not while somebody attacks its base. When a party is lost it leaves that place alone, longer each time. Easy begins after 5 minutes, takes only free places and defends none. Medium begins after 3 minutes and takes them from others too. Hard begins after 2 minutes with two parties and an escort, Admiral after a minute and a half with three.

| File | What is in it |
| --- | --- |
| `Landmark.cs` | One place: kind, cell, owner, how far somebody is with taking it |
| `LandmarkPlan.cs` | Where they lie |
| `Match.Landmarks.cs` | Taking, guns, healing, the radio mast |
| `data/game/units.csv` | Their buildings and the gun, army `none` (`UnitType.IsOfPlace`). The buildings are only drawn, the gun is a unit |
| `game/Battle.Places.cs`, `PlaceMark.cs`, `PlaceLabels.cs` | Ring, building, flag, plate and card |

`places 5` of the match tool lists how far every start has it to them, `places 1 story` plays one match for each map with the news about them, and the word `places` turns them on in `teams`.

**Survival** is a match with bases against a player without one: see [survival.md](survival.md). `Match.Survival` is null in every other match. Several people can hold the shore together: [with friends](survival.md#with-friends).

**A mission** is a match with a story from a file: see [missions.md](missions.md). `Match.Mission` is null in every other match. Two people can play some of them: [missions-together.md](missions-together.md).

**The walking island** is a match with bases against one enemy as large as a coast: see [walking-island.md](walking-island.md). `Match.Isle` is null in every other match.

**King of the harbour** is a match with bases about one place: see [harbour.md](harbour.md). `Match.Harbour` is null in every other match.

## What a map for bases needs

A new map is checked against this list. "Never floods" and so on is what `Map.FootingOf` says, for the whole building.

- **Home ground** for each player: high ground that never floods, room for the Harbour Command and at least 12 more buildings with their streets of 6 m (about 15,000 m²), level enough that two cells side by side differ by less than 0.45 m.
- **Two ways up**, each at least 34 m wide. Nobody can build within 8 m of them.
- **A harbour**: water that stays at least 1.1 m deep at low water, with room for a 30 x 26 m yard and ships around it, joined to the open sea at every tide. The yard must fit into the circle of 120 m around the Harbour Command, and the command must see it. `circle map="NAME"` of the match tool counts the places for factories, yards and piers.
- Which entries of the map file say all this, also for more than two players: [maps.md](maps.md#the-map-file).
- **Four natural vents for each player**: one on the home ground, one in deep water, one on the lowland and one on the seabed. The first is in sight at the start. An extractor needs 10 x 10 m of one kind of ground right at the vent, with 6 m free around it.
- **Two salvage fields for each player**, on ground that is dry at low water and flooded at high water, nearer to the middle than the vents.
- **Way between the bases** at low water: 45 to 70 seconds for a tank.
- Ground on which something stands counts with its bumps: `FootingOf` answers "uneven" where slopes begin. A map with too little even lowland takes the choice of sea legs away.
- With two start places, vents and salvage in mirrored order: thing n of one side is thing Length - 1 - n of the other. With more, `Vent.Start` says whose a vent is.

## Orders

`match.Give(new Command(player, kind, cell, target, units))`. Units and target are ids. The order is carried out at the start of the next tick, and it is ignored for units that are gone or belong to somebody else. The screen thinks in slots and turns them into ids in one place, `Snapshot.WithIds`.

### Patrol and escort

`World.Patrol.cs` and `World.Escort.cs`. Both are standing orders: they do not end by themselves. `world.OrderOf(i)` says what a unit was told to do, `world.Order[i]` what it does for that at this moment.

- **Patrol** adds the point `Cell` to the way. The first point is where the unit stands when the patrol begins. It goes there and back; a Patrol with a `CellEnd` adds no point and closes the way into a circle (three points or more). `world.PatrolOf(i)` has the points, whether it is a circle, and where it goes now. With other orders behind it, it goes round once and then on.
- **Every leg is an attack-move,** so whatever holds for those holds for patrols: fights, abilities, ammunition and landing of jets. Three things differ. Nobody goes further from where he left his way than his stance allows (30 m, with Chase 60 m). Hold Fire does not shoot. Submarines keep their gun silent.
- **The group stays together:** it travels at the speed of the slowest who is still alive, and whoever comes to a point first waits up to 15 s. Jets do not wait, and nobody waits for them.
- **The sea.** A point is left out when the sea has closed it, will soon, or would hold the unit up for more than 15 s on the way (`World.Refuses`). Only when all other points are left out too it waits, on safe ground. Who cannot go on never waits on low ground. Units on patrol leave low ground 10 s earlier than others (`IsLate`), because somebody who comes there again and again is caught by every small delay. `IsTrap` alone is not enough for a time in the future: for a place that is closed then it speaks about the next time.
- Who cannot fight turns round before the reach of an enemy, unless that is the only way left.
- **Escort** goes with the unit or building `Target` (`world.WardOf(i)`). It keeps a place of its own beside him at his speed. When somebody attacks, that place is its post, and it fights like every unit that guards a post.

| The friend | What the escort does |
| --- | --- |
| falls, is sold or taken | guards the place where it is, or goes on with its other orders |
| goes where it cannot follow, or the sea comes between | waits on safe ground as near as it can, and follows again when it can |
| is a jet | guards his airfield. A jet flies around him, lands when he has landed and rises with him |
| dives | ships keep 12 m more distance. A submarine as escort looks for deep water beside its friend |
| is told to escort his escort | the newer order counts, the older one ends, also over others in between. The escort of an ally keeps his order, and the new one comes to nothing |
| is in the group that gets the order | he goes on with what he does, the others go with him |

- Their lists are not made with `Each`: they count in the fingerprint only for units that have such an order, so all other matches keep their number.
- **The computer does not give these orders.** They are the player's. It was built and measured in duels of Medium against Medium, one with the orders and one without: with a patrol between its extractors it won 207 of 400 matches, with escorts for artillery and runners 187 of 400, with both 193 of 400. And with scouts that flew rounds its Morays sank ships in 12 of 60 matches at high water instead of 34. So a match against the computer is the same as before.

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

## Powers of the commander

Smoke, repairs, a photo, a sea that is held, and three more: [powers.md](powers.md). In the code each is a `Boon`. Two things for whoever builds beside them:

- **The sea can be held.** The tick of a match and the tide are not the same any more: ask `Map.Clock` and never count the tide from `World.Tick % Cycle`. `Clock.HeldUntil(tick)` is the difference.
- **Smoke** lies in `World.Smokes` and blocks the sight of everybody on the ground.

## The speed of the sea

`MatchSetup.Sea` is `Normal`, `Slow`, `VerySlow`, `LowWater` or `HighWater`. The rules take Normal when nobody says anything, so tests and measurements are about the eight-minute tide. The game chooses Slow (`MatchChoice.UsualSea`).

- **The map carries the tide of its match:** `world.Map.Clock`, a `SeaClock` (SeaClock.cs). Ask it for `Phase`, `Level`, `TicksUntil`, `TicksToNextPhase` and `SinceLeft`, and never the static class `Tide`: that one holds the numbers of the normal tide only. Matches with different tides run side by side in one process.
- **Where the tide begins:** `MatchSetup.SeaFrom`, a second of the normal tide. The rules take 0, low water. The game takes 300 for the usual match (`MatchChoice.SeaBegins`): the sea leaves from minute 3, and the low ground is open from minute 6 to 11. A coast for two takes 420: the sea leaves at once, and the low ground is open from minute 2 to 7. When no computer there is stronger than Easy it stays 300. All stands in `src/Rules/UsualMatch.cs`. Why: [middle-game.md](middle-game.md).
- The map keeps its closed times in ticks of the normal tide, and the clock turns them into real ticks and back, to the tick.
- **A sea that stands still never opens what it closes.** The map marks each cell as always or never closed when it is made, so `EverOpen`, `NeverCloses`, `Region`, routes and the way to safety are right by themselves. Times to wait are `SeaClock.Never`, which is `int.MaxValue`: ask `Clock.Still` before you add something to one. `Map.IsTidal` still says where the low ground is.
- **Wait for the sea** is done at once when the sea stands still. The game does not even give the order, and says why.
- **Salvage:** the sea brings 1,000 to each field every eight minutes at every speed, also when it stands still. A field holds as many times 1,500 as the tide is slower, because it lies under water longer. Wrecks stay for one whole tide. At high water nothing is ever dry, so everything floats and hovercraft fish it out.
- **Buildings** on low ground need no sea legs at low water, and always need them at high water. A factory for vehicles does not stand there then.
- **A race for vents** has its vents at the same places as with the normal tide: those are fair at low and at high water. `Map` measures them on a map with the normal tide. When the sea stands still, tanks come instead of ships at low water, and ships instead of tanks at high water, for both sides.
- **The computer** attacks in the rhythm of the normal tide when the sea stands still. When it sent its army whenever it was large enough, it lost its units one by one, and Medium won only 3 of 9 matches against Easy at low water. What can never get to the enemy (`Builder.CrossesOver`) only guards the base, and it buys little of it.
- **Crossing Rig:** at high water no tank gets onto its floats, because the ground around them never opens. It still repairs.
- **High Dam:** at low water the wave sweeps the low ground and does not reach the high ground. The computer does not wait for high water that never comes.
- The match tool takes `sea=LowWater` and so on in most modes. `check sea=HighWater` lists who gets to the enemy and to the vents on each map.

**Measured on December 25, 2026.** `bases 100 Medium Medium change soviet=1` on Wadden Sea:

| Sea | First side : second side | Not over after 45 minutes | The Soviet Union wins | Length |
| --- | --- | --- | --- | --- |
| Slow | 45 : 50 | 5 | 51 | 25 min |
| Very slow | 46 : 49 | 5 | 48 | 28 min |
| Low water | 51 : 48 | 1 | 61 | 22 min |
| High water | 49 : 49 | 2 | 44 | 26 min |

The same with 40 matches on each of the other maps, first side : second side:

| Map | Slow | Low water | High water |
| --- | --- | --- | --- |
| Bay of the Mount | 24 : 14 | 24 : 13 | 24 : 15 |
| Strait of Malacca | 25 : 14 | 24 : 15 | 24 : 16 |
| Nile Delta | 16 : 21 | 23 : 17 | 19 : 21 |
| White Sea | 17 : 23 | 22 : 17 | 22 : 17 |

**What is not even.**

- At low water the Soviet Union wins 61 of 100: probably because a match without high water is one of tanks.
- Bay of the Mount and Malacca lean to the first side. Each result alone is within chance, all of them together are not quite.
- **Races for vents** (`bots 40 Hard Hard`) are uneven on some maps. The first side wins 95% on the Nile Delta and 72% on Malacca at high water, and 82% on Bay of the Mount at low water. The ways are equally long and both sides start equally far away. But one side slowly wins the fights there, for a reason in the land that nobody has found yet, and no tide takes the vent in the middle away from it again. With the slow sea the first side wins 61 of 100 on Malacca and 33 of 100 on the White Sea.

## The wild land

`MatchSetup.Wild`: once or twice in a match on every large map and every new coast the land does something great, the same for everybody and told 75 seconds before. All about it: [wild.md](wild.md).

## Weather

`MatchSetup.Weather` is `None`, `Sometimes` or `Often`. The same weather comes over the whole map for everybody, and everybody is told a minute before.

| | Sight | Speed on the ground | Aircraft | Lasers |
| --- | --- | --- | --- | --- |
| Fog | -35% | | -20% | -15% |
| Rain | -15% | -5% | -10% | -25% |
| Snowstorm | -25% | -10% | -25% | -10% |
| Sandstorm | -35% | -8% | -35% | -30% |

- **Sight:** units and buildings, aircraft too. What a vent, a place to capture or a flare lights stays as it is, and whoever shoots still shows himself, so a turret that is hit from out of its sight answers.
- **Speed:** soldiers, vehicles and hovercraft. Ships and aircraft go on as always. It never takes more than 10%, because units leave the low ground with a third of their time to spare.
- **Aircraft:** what their weapons do. **Lasers:** what beams and bolts of energy do, to walls too; lightning does not care.

| | First | Then one in every | It lasts |
| --- | --- | --- | --- |
| Sometimes | 3:30 to 7:30 | 10 minutes | 2:30 to 3:30 |
| Often | 2:00 to 3:00 | 5:30 | 2:00 to 3:00 |

The times are real minutes at every speed of the sea. Which weather can come depends on the map: `WeatherClock.ClimateOf`. The fjords and the White Sea have snow, fog and rain; the Salt Coast and the Nile Delta sand and fog; the Great Delta rain, fog and sand; all others fog and rain. A new map has fog and rain until it is named there. The same kind never comes twice in a row where there is a choice.

| Code | What it does |
| --- | --- |
| `WeatherClock.cs` | When which weather comes. It follows from the seed, the map and the tick, like the tide, so it needs no place in a save or a fingerprint. `At(tick)` is what lasts, `Known(tick)` what everybody has been told: a computer may ask for nothing else |
| `Toll` | The first table |
| `World.Sky.cs` | Puts it on sight and speed. Damage: `PowerOf` and `Taken` in `World.Combat.cs`. All eyes would look again in one tick when it begins, so they notice it one after the other, within three seconds |
| `game/WeatherView.cs`, `weather.gdshaderinc` | How it looks. The rules know nothing of it |
| `game/WeatherSign.cs` | The sign beside the tide clock |

**What the computers do** (`Builder.Sky.cs`). None of it names a weather: it reads `Toll`, so a new kind needs no line there.

- **Aircraft** on raids stay at home, or turn round, when less than 80% of their damage is left (snow, sand). What comes near their own base they fight in any weather. When it clears they go again. In fog and rain their harm counts for less.
- **An army** that arrives in bad sight needs less strength to go: half of the sight that is missing. From Medium on. Nobody waits for fog: nearly every way takes longer than the minute of the warning.
- **Ways** count longer when bad ground comes, so nobody stands on the flats when the sea returns.
- **What to build:** aircraft and lasers count for less by the share of a match that has weather on this map, for their own units and for those of the enemy.

**Measured** (Wadden Sea, `Often` against `None`; only fog and rain come there). A tick with eight Hard computers on the Salt Coast: 1.2 ms on average with and without. The Soviet Union against NATO in 800 matches: 61.1% and 60.6%, so what is uneven there is not the weather. Countries: every difference is within chance. Computers that look at the weather against those that do not, with an earlier build: 210 to 184 wins, so it does no harm and is not proven to help.

In `src/SpeedTest`: `weather=Often`, and `skyless=half` for computers that look at the weather against those that do not.

**How it looks.** It comes over the map as a wall from the side with the most sea (sand from the other side) in the 35 seconds before it counts, and leaves in the same way. The mist is drawn by the ground, the sea and the trees with the clouds of the unknown ground, so it costs three looks into a picture and only while it is there; units wear a breath of it and stand out. Rain leaves puddles that dry in a minute and a half, snow lies for two minutes and more after the storm and never on roads, tracks go through it. Everything follows from the tick, so a loaded match looks as it did. "Weather: Calm" in the settings of the graphics shows half of it and no lightning.

For pictures: `tools/look.sh` and `tools/stage.sh` with `--weather=Rain:60` (60 seconds after it began), `Rain:-20` (20 after its end) or `Rain:20:before`; with several, `Rain:60,Fog:60`, look.sh takes each picture in each weather.

## Day and night

`MatchSetup.Hour` is `Day`, `Dusk`, `Night` or `Changing`. A match by day is exactly what it was before there was a night, with the same fingerprint. The daily challenge is always by day.

| | Sight | How near one must be to find who hides | Aircraft against a target without light |
| --- | --- | --- | --- |
| Dusk and morning | -15% | -20% | -20% |
| Night | -30% | -40% | -40% |

- **Sight:** units, aircraft too. A building with power has searchlights and sees as by day. Fog at night leaves at least 45%.
- **Who hides:** submarines under water, stealth, spies in their cover, whoever glides with his engine off or stands in a dust storm, soldiers in a wood. The cards show the distance of now. Sonar, radar and the sweep of a scout find them from as far as always.
- **Light on a target:** a building with power, whatever stands within 45 m of one, 80 m of the Pharos of Egypt, 150 m of a lighthouse to capture (for everybody, whoever holds it), under a flare or under a scout drone that searches, and whoever has fired in the last three seconds. Aircraft in the air see each other. The lamp of the harbour, lit houses and lighthouses of the scenery are only to look at.
- **Lamps go out** when the player has too little power, and in a building that the sea or a hacker has stopped. Then the base lies in the dark, sees less, and bombers do less to it.

**Changing** begins by day: day 5:00, dusk 1:15, night 4:30, morning 1:15, and then the next day. These are real minutes at every speed of the sea. Everybody knows the hour, so the computers may look ahead.

| Code | What it does |
| --- | --- |
| `DayClock.cs` | What time it is. It follows from the tick, like the tide |
| `Gloom` | The table above |
| `World.Night.cs` | Puts it on sight and aircraft, and knows where light falls: a grid of 16 m, made anew once a second. Who hides: `TeamView.FoundWithin` |
| `Builder.Night.cs` | What the computers do |
| `game/NightView.cs`, `night.gdshaderinc` | How it looks |
| `game/Battle.Night.cs`, `Effects.Night.cs` | Who has a lamp, and that shots and fires give light |
| `game/Terrain.Night.cs` | Sun, moon and sky |
| `game/Palettes.cs` | The colours of day, evening and night on each coast: [night-and-colour.md](night-and-colour.md) |
| `game/DaySign.cs` | The sign beside the tide clock |

**What the computers do,** from Medium on: bombers and gunships look for a target with light on it, and leave those in the dark alone unless they are at their own door. Raiders go out at night at low water too. An army needs less strength for an attack that arrives in the dark: a quarter of the sight that is missing. Aircraft are worth a little less to them in a match with a night. They only know that a target is dark when they see it; of a building that they remember they take for granted that its lamps burn.

**Measured** on December 27, 2026. A tick with eight Hard computers on the Salt Coast, 12 minutes: 1.0 ms on average at night, 1.1 by day. The Soviet Union against NATO, Medium, Wadden Sea, 400 matches each: it wins 212 by day, 193 at night and 213 with the time going on. At night 28 of 400 were not over after 45 minutes. Computers that look at the hour against those that do not: 295 to 295 in 600 matches on Hard, so it does no harm and is not proven to help. Countries at night (`countries 200 Medium plain day=Night`): 44% to 64%. Iran 61%, Ukraine 46% and North Korea 44% have nearly the same by day (63, 44 and 47%), so the night does not make that. The United States has 64% at night and 54% by day, twice what chance would do. Its bonus is 30% more sight, which is worth more when everybody sees less; that is the likely reason, not a proven one. No number of a country was changed for it.

In `src/SpeedTest`: `day=Night`, `Dusk` or `Changing`, and `skyless=half` for the comparison.

**How it looks.** The sun goes down and gets red, and when it has nearly no strength left the same lamp becomes the moon, so there is never more than one that throws shadows. All other lights are painted into one small picture of the ground in view (`NightView`), and the ground, the sea, units, houses and smoke look into it once: headlights, searchlights that follow what a turret aims at, windows, lighthouses that turn, vents, flares, and every shot, blast and fire. So a hundred lights cost as much as one, and none of them is a real light. Units keep a little light of their own and their marks more, and the lines of the sea shine, so that both can be read at once. A new effect gives light by itself when it adds a `Kind.Light` or a `Kind.Fire`. A new building with a searchlight needs a role in `Battle.LightBuilding`, and a new house of the land its name in `Scenery.HasWindows`. The lighthouses that belong to the scenery are only a picture: the rules do not know their light.

For pictures: `--day=Night`, `Dusk`, `Changing`, or a number from 0 to 1 for any moment between, with `tools/look.sh` and `tools/stage.sh`, also together with `--weather=`.

## What a new map must know about places, sight and the clouds

**A map is a file.**

- `data/maps/NAME.json` says in words where everything is: start places, vents, salvage, and the text for the map card. `data/maps/NAME.land` holds height and kind of ground for each cell of 2 m. `game/maps/NAME.view` is what the player sees, one point for each metre, also outside the map. The tool draws all three from the same land, and `Landscape.Check` in the self-test proves that they agree. A map without a `.view`, such as the practice maps, gets a plain picture made from its `.land` (`PlainLand.cs`), so it can be played at once: `godot --path game -- --skirmish --map=practice-eight`, and `--map=` works for `tools/look.sh` as well.
- `python3 tools/maps/wadden_sea.py FOLDER` draws a quick sketch into FOLDER in about 20 seconds, `... FOLDER full` writes the real files, and `... FOLDER again full` keeps the land of the last run and only paints and places anew. It needs numpy, scipy, numba and Pillow. `tools/maps/land.py` is the toolbox: noise, shores, channels, creeks that drain like real ones, dunes, dykes, fair places.
- `map.Wide` and `map.High` are the size of this map: 64 to 1024 cells a side, and it need not be square. `map.Width` and `map.Height` are the size of its grid, in which a cell is `y * map.Width + x`: as large as the map, but never smaller than 320 x 288. The rest of the grid of a smaller map is closed to everybody. Both belong to the map, so whatever works with cells needs the map. Ask `map.Has(cell)`, and use `map.Mirror(cell)` for the place on the other side: the map turned half around, or with left and right exchanged where the plan says `facing`. Never work it out yourself. Whatever searches in an order (rings, neighbours, a grid from a corner) starts for the second side from the opposite place: `Map.Opposite`, `Map.South`.
- `new Map(name, seed, mode)`: the names are in `MapFile.All`. Those with `Practice` are for tests only. The rule tests play on them (`Today.Duel`, `Today.Bases`), and `MapTests` goes over the real ones.
- **Route searches are spread out.** In a match each side looks at 6,000 cells a tick at most; a longer search goes on in the next tick, and until then the unit keeps its old way. The crowd test still finishes every search at once.
- `dotnet run -c Release --project src/SpeedTest -- check` measures every rule of [maps.md](maps.md) and prints WRONG where a map breaks one. All other modes take `map="Wadden Sea"`.

**Kinds of ground.** `data/game/ground.csv` has a row for each kind with the speed for feet, wheels, tracks and hovercraft in percent, and the words that the player reads. `map.Kind[cell]` is its number. `PathFinder.SpeedOn` is the one place that turns it into a speed; routes, forecasts, the way home before high water and the computer all use it. `UnitType.Tread` says what a unit moves on.

- **Closed to some.** A speed of 0 in the table closes that ground to whoever moves like this (`map.IsBarred(mover, cell)`): woods to hovercraft, mangrove to tanks and ships. Closed times are only about the sea. So each lane has its own ways and regions: land, hover, ship and foot.
- **Woods.** `tall_m` above 0 stops the view like a wall of that height. The edge of a wood is seen, and one sees 16 m into it (`TeamView.WoodSight`). A unit in a wood only shows to somebody that near, or when it fires.
- **Mud.** `wet` is the speed for `dries_s` seconds after the sea has left the ground, in percent of the speed there when dry (`map.Clock.SinceLeft`). It is a function of height and tick alone, so routes and forecasts know it beforehand. Before the first high water of a match everything is dry.
- **Cover.** `cover` is how much less soldiers suffer there, in percent. It is in `World.Taken`. Big weapons do not ask.
- **Quicksand.** `map.IsQuicksand(cell)`. Who stands still on it for three seconds sinks and loses 8% a second (`World.Sink`, `World.SinkingOf` from 0 to 1000 for the picture). Nobody parks there, nobody builds there, and units on it fire without stopping. Under deep water it holds nobody.
- **Houses.** Every piece of ground of the kind `house` or `wall` (`GroundKind.IsRoof`) that hangs together is one house in `Map.Houses` (`Map.Houses.cs`): its windows (`Room` = how many squads: one for 8 cells of a house, for 14 of a wall), its doors and its health. A fort wall has no health and never falls. `block` is for buildings that nobody enters. Whole cells of 2 m belong to a house, so the tool puts its corners on even numbers. The next chapter says what soldiers do in them.
- **Who is hard to see** is known in one place, `TeamView.FoundWithin(slot)`: how near somebody has to be, in mm.
- **Bridges.** The map file lists them (`bridges`: both ends, width, height of the road). `map.IsDeck(cell)` is the road of a bridge that stands. It carries land units at every tide and closes the river to ships; nobody parks or builds on it. `World.Bridges.cs` has their health. All harm comes through `World.HurtBridge(bridge, harm)`, also that of big weapons: fire at the ground does full harm, stray fire 15%. A bridge that falls takes along who is on it, and lets ships through. Engineers with nothing to do repair a bridge within 28 m, and at half its health it carries again. `Map.SetBridge` measures ways, regions and the way to safety anew. A map with bridges needs fords, so that nobody is cut off for ever.
- **Sea ice.** `map.IsIce(cell)` is sea that freezes at low water, `map.IsFrozen(cell, tick)` whether it carries now. `map.Floor` is what land units stand on: the ice, or the ground. It breaks at `Map.IceBreaks`; after that tanks on it are in deep water and lose 12% a second. Nothing can be built there (`Site.OnIce`).

**Soldiers in buildings (`World.Houses.cs`).** There is one rule for houses, bunkers and fort walls. A squad inside stays a unit at a window, so sight, fog, targets, veterans and weapons work as always.

- **In and out.** `OrderKind.Enter` with a cell of the house, `OrderKind.Leave` for whoever is inside. Any other order to go somewhere takes them out as well. Who ends his way on a roof goes in by himself. Only people on foot fit (`World.FitsInside`): no riders, no walking statues, no vehicles. `RoomFor(side, house)` counts those on their way too; who finds no room, or a fire, stops at the door. Allies share a house.
- **What it is good for.** They shoot 20% further, see 25% further and suffer 75% less (`WindowRange`, `WindowSight`, `InsideCover`). Weapons with `flushes` do not care about the cover.
- **Storm it.** Enemies who are ordered in fight inside, hand to hand. Each side counts its price, health and rank (`Fists`), and who was there first counts 25% more. Equal sides need 6 seconds. Meanwhile nobody shoots from a window (`IsStormed`).
- **Burn it.** A hit with fire sets the house alight for 8 seconds. Everybody runs out and loses 6% a second until he is outside, and nobody gets in.
- **Shoot it down.** Hits on somebody inside, and shots ordered at the house, take health from it. At 0 it falls, takes half of the health of everybody inside, and stays a ruin for the whole match: a little cover (30%), no room. Stray fire does nothing to a house. A ruin still blocks the view and the way as the house did, so routes never have to be measured again.
- **The fog** hides who is inside until somebody sees them, and a house that fell out of sight still looks whole (`TeamView.KnowsRuin`, `RoomIn`). The player and the computer both ask there.
- **The computer (`Builder.Houses.cs`)** puts guards into houses beside fords, bridges, its vents and captured places while enemies are known within 220 m, and calls them back after two quiet minutes (guards who sat there for a whole match cost it matches on the Great Delta), takes cover in a house when its soldiers are shot at beside one, and clears houses: fire first, then what breaks walls, then a storm when it is clearly stronger. `HouseHabits` has the numbers of each level. The more enemies it sees in houses, the more fire is worth to it (`OutOfHouses` in `Worth`).
- **Measure it:** `SpeedTest -- houses 12 Medium map="Storm Coast"` lets one side use houses and the other not, and changes sides after each match.

**Choosing places (`Places.cs`).**

- A match gives its seed to the map. `new Places(map, seed)` then draws from its own dice, so it never disturbs the match. Give each kind of thing its own seed (`seed + 1` for salvage), or a change to one moves all others.
- `Seabed(room)` lists the cells that will do: level, open to tanks at low water and to ships at high water, in one piece with both bases, with that much room around, and not visible from where the armies start. That last part uses fixed distances (118 m from the base, 131 m from the fleet).
- `Pair(cells, gap)` takes a cell and its partner for the other side, away from everything placed before. On natural land the partner is the place near the mirror image that takes the other side just as long to reach: at most 5% apart, for tanks at low water, for tanks when the sea has risen by a third, and for ships at high water, to the own place and to the other's. And after high water both are back at their places within 7 seconds of each other. What the sea does on the way matters: on the Bay of the Mount one side's short way went under water a minute before the other's, and that side lost 86 of 100 races. The vents of a pair are also as far from dry ground as the map allows, within two and a half seconds for a tank, or five where there is no such pair: on the White Sea those of one side lay 14 m nearer to its shore, tanks on the shore held them better through high water and the time when the sea leaves, and that side won 125 of 200. `Difference(a, b)` measures all of it.
- With bases, vents and salvage come from the file: pairs with one or more places each, and the seed chooses. The tool finds fair partners in the same way.
- On a map with two start places, lists such as `map.Vents` are in mirrored order: thing n of one side is thing `Length - 1 - n` of the other. The bot counts on it. Nothing may assume three vents, or one in the middle.
- `map.Home(start, mover)`, `map.Harbour(start)` (where a yard fits) and `map.Front(start)` (towards the enemy: turrets and new units) come from the file. `Bot.GuessTheRest` and `Bot.Foresee` take the enemy's `Home` as known; with several start places the bot has to find it first.

**What sight needs from a map (`Sightlines` in `Vision.cs`).**

- Only `map.Ground`. It makes cells of 4 m out of it, each the mean of four map cells, rounded down to half metres. So a bump below half a metre never blocks a view, and a wall one map cell thick may vanish: make cliffs, ridges and dunes that should hide something at least 4 m wide.
- The rule is: ground more than 3 m above the eye is a wall, and the eye is 2 m above the ground, or above the water for what floats. So a step of more than 5 m hides a base from tanks. A ship sees over everything up to 5 m above the water: 8 m at high water. Hills of 5 to 8 m are the ones that the tide opens and closes, and they make the best scouting. Above 8 m nobody but aircraft looks over.
- Gentle slopes hide nothing from somebody on them. Forests do not block sight yet; `Land.Smoke` can do that for a place, at the price of looking again through all eyes.
- `Wide` and `High` of a `Sightlines` follow the grid of its map. The screen follows too: `Fog.cs` tells the shaders the size of the map in m with the global value `fog_size`. The clouds repeat without a seam, so they fit every size.
- A look from low ground costs about 5 microseconds, one from high ground much less. Hilly maps cost more than today's; `VisionTests.Looking_is_cheap_with_300_units` measures it.

**How the fog and the clouds are drawn.**

- `Fog.cs` paints one small picture of the map, a point for each 4 m and only the rows that change: red is "ever seen" (it falls off a few cells before the rim, so that wisps of cloud hang over it), green is "in sight now", both faded over time. It is a global shader value (`fog_map`), so every material can read it. `fog_on` is 0 where nothing is hidden.
- A new shader on the battlefield takes three lines: `#include "res://fog.gdshaderinc"`, then `fog_of(root)` for a whole object (in `vertex`) or `fog_at(place.xz)` for ground and water, and `remembered(colour, sight)` for the grey of ground out of sight. Objects of the scenery also grow out of the clouds: see `scenery.gdshader`. **Whatever stands on the map without this betrays hidden ground.**
- The clouds (`clouds.gdshaderinc`) are drawn by ground and water alike on one flat sheet 14 m above the zero level (`on_sheet`), so no hill, cliff or shore shows through. Keep the ground of all maps well below the camera, whose lowest eye is about 40 m up. The picture is `clouds.webp`, made by `tools/make_clouds.py`: red is how high a cloud stands, green how much light it gives back. Two layers of it drift over each other. They must never show anything real.
- What stands on the ground comes up with `uncovered(fog.x)` in a shader and with `Fog.Bares(place)` in code: earlier it would stand on top of the clouds. A building that was seen brings the ground under it with it (`Fog.LayUnder`), however little is known around it. In thick fog, where the known land is white too, `unknown` makes the clouds dark.
- `cloud_cover` says how much cloud lies over a place: they pull back in round heads, not along a straight line. `under_clouds` puts the ground beside them into their shadow. The minimap has the same clouds, painted by `Fog.PaintClouds`.
- The colours are at the top of `clouds.gdshaderinc`. Check them against snow, desert and jungle ground, and against remembered ground.
- `tools/look.sh FOLDER "TICK,X,Z,ZOOM,NAME" 960x540 --fog` shows what the blue side would see.
- `Whereabouts.cs` ("where can he be now?") works out how far a lost enemy can have come. It is tested but not on the screen yet.


## Transports

A landing ship and a helicopter for each union (`World.Transports.cs`). It works like soldiers and houses: a right click on it loads, X lets everybody out. No new keys.

- **Places.** A squad takes one, every vehicle two, in a ship and in a helicopter alike (`World.SeatsFor`). Gold trucks, base vehicles, ships, aircraft, other transports, units of which there is only one, and those that nobody can take over stay outside. Only units of the same player get in. Nobody can take a transport over: that would be a whole army for one trick.
- **In.** `OrderKind.Enter` with the transport as `Target`. When it has nothing to do it comes: a ship to the shore that is best for both, a helicopter to where they are. When some of them do not reach the door, they walk to a free place beside it, and only when there is none does the transport move, to the nearest first. A ship that sits on the ground stays and they come to it. For whom there is no room, he waits beside it. What is planned behind the loading (Shift) waits for those on their way, 90 seconds at most. Engineers alone repair a hurt transport first. Who is under a spell stays outside.
- **Out.** `OrderKind.Leave`, at once or as a step of a plan (Shift). It works while the transport moves: a helicopter that crosses a base drops one after the other. A ship puts them on ground up to 13 m away and up to 3 m above the water. With no ground here, a transport that has nothing to do goes to the nearest within 90 m; when there is none, they stay inside. Nobody is put where he would drown now.
- **Inside** they are safe: nobody sees, hits, repairs or orders them, no weapon of mass destruction reaches them, and they see nothing. The number over the transport is for everybody who sees it. So a full one is worth more to whoever aims (`CargoCost`).
- **When it is lost,** every second one inside gets out with half of his health at most, if there is ground beside it. The others go down with it, and at sea all of them do. A full transport is a prize, but not a coffin for everybody.
- **A ship** has a flat bottom (`settles=100`): the falling sea leaves it on the ground unharmed, and it is no fort there.
- **Rules inside:** who is inside hangs on the transport like a vehicle on a hook (`_lifter`), so every question about hooks holds for him too. `IsAboard(i)` asks for it. The screen has him as not alive, with `Snapshot.Aboard`.

**The computer (`Builder.Landings.cs`)** has one transport at Easy and Medium and two at Hard and Admiral, from the 10th, 8th, 7th and 6th minute, once it has an army. It takes the best of those who stand near, at most about a third of its army. The goal is what earns or makes most, where it knows of few guns; near a command building it counts on a garrison that it has not seen. A ship loads shortly before Flood and only goes for what it reaches before the sea falls. A helicopter goes when the army is at the front. Who floats or flies attacks at the front in the same moment. Ashore they go from one building to the next. When there is nothing left, or too much, they are fetched; when nobody comes, they go home by land if they can, and else for the nearest thing that they reach. So nobody stands at a shore for ever. There are no landings in survival. Against landings: ships with somebody inside are met like ships that shell the base, and flying transports count as aircraft against which it wants a defence.

**Measure it:** `SpeedTest -- landings 24 Medium map="Storm Coast"` lets one side land and the other not, and changes sides after each match; `story` tells what happens. `SpeedTest -- shores` shows how near to each base a ship gets.

## Match

- `new Match(setup)`, where `MatchSetup` says everything that is decided before the match: seed, players with side and computer level, points to win, start money or unlimited money, whether the map is known, and the map. `MatchSetup.Duel(seed, blue, red)` is one against one.
- **Play it again:** `new Match(setup, replay: true)` and give it the orders in `match.Log` at their ticks.
- **Vents lie elsewhere in every match.** In the race for vents `Places` chooses them: three with one in the middle, or four without. With bases the seed chooses among the places of the map file. Two vents never lie so close that one place holds both. The mouth of the Nile has no room for two such pairs, so there it is always three. Whatever else should be hidden and fair (salvage, things to capture) goes through `Places` too, always in mirrored pairs. A `Map` without a seed has fixed vents, for tests.
- Vents are a list on the map, `world.Map.Vents`. `match.Owner`, `Taker`, `Capture` and `Contested` have one entry for each of them.
- `match.Fingerprint()` covers everything that can differ between two computers. If you keep something new in `Match` or `PlayerState` that can change the result, add it there.

## The rules of the rules

- Whole numbers, one seeded generator (`world.Random`), no clocks, and no loops over things without an order.
- What a unit does must not depend on the number of its slot. Whatever it does only now and then goes by `_beat[i]`, never by `i`: with the slot, the side that was set up first lost the first fight of nearly every match.
- **Neither side has an edge.** What is searched from a corner is searched from the own corner (`Map.Mirror`, `Builder.Turn`), a vent between four cells has one for each side (`Map.VentCell`), the middle of a building is `Map.MiddleX`, and who is served first is `_first`, which the seed draws. `FairTests` plays a match with the other player first and wants the same match the other way round: it names the tick and the unit where a side is favoured. `sides 100` of the match tool shows what each side has and when.
- **An equal land is not enough.** A computer that always opens in the same way turns the smallest difference of the land into the same lead in every match. On Wadden Sea one side saw salvage earlier on its way and had 10% more money after two and a half minutes, on Hard the one side and on Medium the other. So what the computer does without a reason to prefer it (where to explore first) differs from match to match: `Builder.Whim`. To tell land from code, play the same matches on the map turned half around: if the lead changes sides it is the land.
- `crowd 300 8 1` prints the fingerprint that `Expected` in `game/SpeedTest.cs` must have. `bots` prints one for whole matches. Only one branch at a time changes them.
- Before a merge: rule tests, self-test, crowd test, and `bots 100 Hard Hard` and `ladder 40` when the fights can change.
