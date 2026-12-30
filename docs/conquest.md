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
| **The last battle** | With 12 regions everybody who is left stands together, and one battle is about the whole coast. On the large map of that part of the coast, with everything the game has: [whole-war.md](whole-war.md), `War.Last.cs`. |
| **Capital** | The last region of a power, with a star: one level better, and more gifts in its base. The later it comes to that, the more. |
| **Level** | It begins where the player says. After a win +16, after a loss -45 hundredths of a level, between -200 and +130 from the start, and never below one level under Easy or above Admiral. Below Easy no computer plays worse, so the player gets a tank, money and a wall, and the enemy brings one gift only. |
| **Big weapons** | None as long as the enemy of the match plays on Easy: one missile razed the whole base of a beginner. From Medium on all of them. |
| **Others** | They recruit, attack where they are strong, prefer the largest one, and remember who took regions from them. Rules decide those fights, with one die. |
| **Memory** | Each commander has eight lines: new, lost one fight, lost two, is winning, last region, the last battle, his farewell, and at the side of the player. `data/conquest/lines.csv`. |
| **The end** | The last battle is won. One after the other falls with a farewell, the map plays the whole war once more in a few seconds, and the panel tells who fell when. A star stays on the flag of his country (`wars-won.json`). |

Everything comes from one seed. The same seed and the same results give the same war.

## What a region gives

| | First region | Second | Third |
|---|---|---|---|
| **Money** | 2,000 | 1,500 more | 1,000 more |
| **Tanks** | A tank | 1 more | 1 more |
| **Aircraft** | An airfield with a fighter. Soviet Union: a drone | A bomber. Soviet Union: a fighter | Two drones. Soviet Union: a bomber |
| **Warship** | A warship | Another vessel | A warship |
| **Walls and turrets** | Two turrets and a wall with a gate | An anti-air turret | One more turret and wall |
| **Map open** | The map is known, a radar, and the middle is always in sight | The front of the enemy too | His base too |

From the fourth of a kind on each gives 500 money. Buildings from a region need no power at the start.

The player has the gifts of all his regions. An enemy has those of the region he fights from and of its neighbours that are his, and never less than half as many as the player: with three of each against nothing a match is won before it begins (100% of 20). A sign on the map and in the panel shows each one, and there are three regions of each kind.

## Measured

**Length of a war**: [whole-war.md](whole-war.md) has whole wars with every battle played. Before there was a last battle (`wars 60`, no matches, chance of winning from level and gifts): an even player needs 12 to 14 matches in the middle, a stronger one 10 to 11, a weaker one 15 to 16, and 23 when he began on Easy. There 2 of 60 were not over after 60 rounds. All others came to an end.

**One gift against none** (`aids`, Medium against Medium, neighbours, sides swapped):

| Ship | Money | Walls | Sight | Aircraft | Tanks | One of each | Three of each |
|---|---|---|---|---|---|---|---|
| 62% of 140 | 66% of 74 | 54% of 73 | 57% of 100 | 56% of 60 | 65% of 120 | 95% of 20 | 100% of 20 |

- Tanks are at the upper edge of the 55 to 65% that were wanted: 63% in the first 60 matches, 67% in 60 others. A light vehicle beside the tank made it 71% in the same 120, a light vehicle alone 72% of 60, two tanks 79%.
- Only aircraft and tanks were measured on late code, the others on earlier builds.
- The unions differ: the first aircraft won 16 of 36 for NATO and 16 of 21 for the Soviet Union.
- Only Medium, one against one, was measured. The other levels were checked for building on as usual.
- A match without gifts is the same as before to the last bit: 84 matches (60 Medium with both unions, 24 Medium against Hard) have the same fingerprint with and without this code.
- A tick with eight computers: 0.56 ms without gifts, 1.11 ms with three of each for all (489 instead of 321 units and buildings).

**Computers with gifts** hold their attacks back for five minutes if they got tanks, aircraft or ships. A person can still come early.

## Decisions

- **No peace talks and no trade.** The brief left it open. They would bring lists and questions, and the map says everything with one click now.
- **A defence that is won takes the region it came from.** Without it a round of defending is a round lost, and whoever defends would never get on.
- **Regions fall along.** Without it a war takes 17 won matches or more. With it, 8 to 15.
- **Nobody can lose the war.** The last region holds. Who is in trouble meets easier enemies soon.
- **No best times.** Both sides begin with gifts, so a match of the war counts in the record and for medals, but not among the best times.
- **One war at a time**, in `war.json` in the user data folder, written after every step. A file that cannot be read is kept as `war.json.old`.
- **A match that was left** is found again by its mark (`MatchSetup.War`, also in the head of the save). An old save of a round that is over changes nothing.
- **Faces.** A commander looks the way the war goes for them: glad while winning, beaten after two lost fights, with the last region, and when out of the war.
- **No giants** before the last battle. The gifts were measured without them.
- **The sea looks 12 times into pictures for one point**, which is what docs/speed.md allows. For that `CoastLand.cs` puts height, slope, ice and borders into one picture.
- **Colours of the powers** lie on the land like glass. Bright ground takes more of it: a little purple on sand is pink.

## Where it is

| | |
|---|---|
| `src/Conquest/` | The rules, without Godot: `War.cs`, `War.Last.cs`, `Coast.cs`, `Words.cs` |
| `src/Rules/Match.Aids.cs` | What the gifts do in a match |
| `game/CoastView.cs`, `coast_*.gdshader` | The map: land, sea, ships, storms, armies, arrows, hits, fireworks |
| `game/CoastScreen*.cs` | Signs and panels, the news, the end |
| `game/Conquests.cs`, `Main.Conquest.cs` | The file, and the way into a match and back |
| `game/CoastScreen.Last.cs`, `game/Victories.cs` | The last battle on the map, and the wars that were won |
| `tools/coast/land.py` | Makes `game/maps/conquest.view` from `coast.json`: 20 seconds. Run it again after a change of the regions, and then `tools/maps/tight.sh`. |
| `tools/coast/look.sh` | Pictures of the map: hour, region, or one of the screens |
| `dotnet run --project src/SpeedTest -c Release -- wars 200` | Whole wars without matches: how long, how many lost, does one get stuck |
| `tests/Rules.Tests/WarTests.cs`, `AidTests.cs`; `LastBattleTests.cs`; self-test parts `conquest`, `last-battle` | The tests |
