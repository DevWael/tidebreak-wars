# The war for the coast

A war for one player without an end: 18 regions of an invented coast on a living 3D map, two to four computer powers, and in each round one real match. "Conquest" on the first screen.

## The rules

| | |
|---|---|
| **Regions** | 18. The player begins with two (sometimes one or three, where a dead end lies behind him). `data/conquest/coast.json` has them all: land, map, sea, neighbours, gift. |
| **A round** | One match. He attacks a neighbour, or defends a region that is under attack. The match is on the map of the region, with its sea, its weather and the hour of the round. |
| **Hour** | Day, day, dusk, night, and from the start again. The light on the map shows it. |
| **Weather** | Two storms wander over the coast. Where one stands, the match has bad weather often. |
| **He wins an attack** | The region is his. Regions of the same power beside it that have no army, or that are cut off then, fall along: at most four, never the last one. |
| **He wins a defence** | The region from which the attack came is his, and what falls along with it. |
| **He loses** | An attack: nothing but the round. A defence: that region. The last region of the player is never lost. |
| **He does not defend** | The armies on the map decide. |
| **Capital** | The last region of a power, with a star: one level better, and more gifts in its base. The later it comes to that, the more. |
| **Level** | It begins where the player says. After a win +16, after a loss -45 hundredths of a level, between -150 and +130 from the start. Below Easy no computer plays worse, so the player gets a tank, money and a wall, and the enemy brings one gift only. |
| **Others** | They recruit, attack where they are strong, prefer the largest one, and remember who took regions from them. Rules decide those fights, with one die. |
| **Memory** | Each commander has five lines: new, lost one region, lost two, is winning, last region. `data/conquest/lines.csv`. |
| **The end** | All regions are his. The map plays the whole war once more in a few seconds, and the panel tells who fell when and to whom. |

Everything comes from one seed. The same seed and the same results give the same war.

## What a region gives

| | First region | Second | Third |
|---|---|---|---|
| **Money** | 2,000 | 1,500 more | 1,000 more |
| **Tanks** | 2 | 1 more | 1 more |
| **Aircraft** | An airfield with a fighter. Soviet Union: a drone | A bomber. Soviet Union: a fighter | Two drones. Soviet Union: a bomber |
| **Warship** | A warship | Another vessel | A warship |
| **Walls and turrets** | Two turrets and a wall with a gate | An anti-air turret | One more turret and wall |
| **Map open** | The map is known, a radar, and the middle is always in sight | The front of the enemy too | His base too |

From the fourth of a kind on each gives 500 money. Buildings from a region need no power at the start.

The player has the gifts of all his regions. An enemy has those of the region he fights from and of its neighbours that are his. A sign on the map and in the panel shows each one, and there are three regions of each kind.

## Decisions

- **No peace talks and no trade.** The brief left it open. They would bring lists and questions, and the map says everything with one click now.
- **A defence that is won takes the region it came from.** Without it a round of defending is a round lost, and whoever defends would never get on.
- **Regions fall along.** Without it a war takes 17 won matches or more. With it, 8 to 15.
- **Nobody can lose the war.** The last region holds. Who is in trouble meets easier enemies soon.
- **No best times.** Both sides begin with gifts, so a match of the war counts in the record and for medals, but not among the best times.
- **One war at a time**, in `war.json` in the user data folder, written after every step. A file that cannot be read is kept as `war.json.old`.
- **A match that was left** is found again by its mark (`MatchSetup.War`, also in the head of the save). An old save of a round that is over changes nothing.
- **Colours of the powers** lie on the land like glass. Bright ground takes more of it: a little purple on sand is pink.

## Where it is

| | |
|---|---|
| `src/Conquest/` | The rules, without Godot: `War.cs`, `Coast.cs`, `Words.cs` |
| `src/Rules/Match.Aids.cs` | What the gifts do in a match |
| `game/CoastView.cs`, `coast_*.gdshader` | The map: land, sea, ships, storms, armies, arrows, hits, fireworks |
| `game/CoastScreen*.cs` | Signs and panels, the news, the end |
| `game/Conquests.cs`, `Main.Conquest.cs` | The file, and the way into a match and back |
| `tools/coast/land.py` | Makes `game/maps/conquest.view` from `coast.json`: 20 seconds. Run it again after a change of the regions. |
| `tools/coast/look.sh` | Pictures of the map: hour, region, or one of the screens |
| `dotnet run --project src/SpeedTest -c Release -- wars 200` | Whole wars without matches: how long, how many lost, does one get stuck |
| `tests/Rules.Tests/WarTests.cs`, `AidTests.cs`; self-test part `conquest` | The tests |
