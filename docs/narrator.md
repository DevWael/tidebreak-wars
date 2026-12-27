# The narrator

Harbour Control tells the player what happens. Every country has its own narrator with 52 lines. In the game he is called the announcer. This page says when a line comes, how he is kept from talking too much, and how to add one. The enemy commanders are another matter: see [commanders.md](commanders.md).

## Where things are

| Place | What it holds |
| --- | --- |
| `src/Commanders/Narrator.cs` | Every line: how much it matters, its pause, what is said instead. And the rules that choose. No Godot, so tests and counts use the same rules as the game |
| `game/Voices.cs` | Finds the files and plays them |
| `game/Battle*.cs`, `game/Alerts.cs` | `Voices.Announce("name")` where something happens, `AnnounceWhile("name", now)` for something that lasts |
| `game/sounds/a_<country>_<name><number>.ogg` | The voices, for example `a_north-korea_vent_lost1.ogg` |
| `tools/sounds/Narrator-Voice-Prompt.md` | The words of the old recordings |

**Which file is played.** First the file of the player's country, then the old one that fits everybody (`a_flood.ogg`), then the line that comes nearest: without "main building lost" it is "building lost". When there is nothing, nothing is said, and a sound tells it. A match without countries has the old voice.

## When he speaks

| Matter | What | Rule |
| --- | --- | --- |
| First | A strike, a launch, victory, defeat | Cuts off everything below |
| Urgent | The sea turns in ten seconds | Cuts off everything below. Waits 4 s at most |
| Grave | Base attacked, building lost, main building in danger, hacked, units about to drown, too little power, big weapons | Is always said, after what he is saying now. Waits 6 s at most. Each has a pause of its own, mostly 20 to 120 s |
| News | Vents, attacks out of sight, high and low water, a finished building, no money, a submarine, aircraft | One in 60 s, and only after 20 s of silence. Warnings are not counted, they only break the silence. Pauses mostly 60 to 240 s |
| Small | A unit lost | One in 120 s, and not when there was news in that time. Only after 20 s of silence |
| Answer | To a click: a refused place, cancelled, sold, repair, choose a target | At once or never, one in 4 s at most, and the same one after 6 to 60 s |

- **Old news is wrong news.** What cannot be said soon is dropped. It still stands in the list of news on the screen.
- **One event, one channel.** `Announce` returns at once whether he will say it. If not, the game plays a sound instead: `Battle.Hear(line, sound)`. There is no text for what he says, except for big weapons. See [wording.md](wording.md).
- **Units keep silent** while he or a commander speaks, and stop when he begins. They answer once in ten seconds at most (`Voices.BetweenCrews`).
- **Something that lasts is told once.** "Ship aground" comes when it begins, and again only after it was over.
- **Different ways to say the same** follow each other in turn.
- **An enemy commander and the narrator never speak at the same time.** A commander does not begin while the narrator speaks. While a commander speaks, news, small things and answers are dropped. For something grave he breaks off within half a second, and his words stay on the card.
- **The pauses count in the time of the player,** not in that of the match: at 4x he does not speak four times as much.
- **Settings, Sound:** the announcer can be switched off. "How much the announcer says" is All or Few. Few leaves First, Urgent and Grave.
- **Saves:** what he has said and when is in the save (`BattleMemory.Narrator`), so a loaded match tells no old news.

## The 52 lines

`Narrator.All` has them with their rules. A test compares the files, the list, the texts and the calls in the code. The words of the old recordings differ a little from country to country. The words here are those of the new, short set that is being recorded; where another text quotes a line, it uses these.

| Line | Words | When |
| --- | --- | --- |
| `welcome` | Harbour Control. | The match begins |
| `winning`, `losing` | We are close to winning! / The enemy is close to winning! | 85% of the points, once each |
| `victory`, `defeat` | each country has its own | The end. `victory` also after the last wave that counts |
| `flood_soon`, `ebb_soon` | The sea returns in ten seconds! / The sea leaves in ten seconds! | With the siren |
| `flood`, `ebb` | High water. / Low water. | The sea has come, or gone |
| `tide_risk`, `ship_risk` | Vehicles in danger. Pull back! / Ships in danger. Pull back! | Units stand still where the sea will catch them |
| `ice_risk`, `ice_ship_risk` | The ice is breaking! / The sea is freezing! | The same on sea ice |
| `ship_aground` | Ship aground! | A ship of ours stands where it cannot float |
| `tank_drowned`, `ice_broken` | Vehicle lost to the sea. / Vehicle lost under the ice. | |
| `sea_stopped` | Building flooded. | The first building that the water stops, once in each high water |
| `vent_taken` 0, 1 | Vent captured. / The vent is ours. | |
| `vent_lost` 0, 1 | Vent lost! / They took our vent! | Only when it was ours |
| `vent_threat` | Enemy at our vent! | |
| `attacked`, `base_attacked` | Unit under attack. / Our base is under attack! | Hit where the player does not look |
| `hq_danger` | Main building in danger! | It is hit and has less than 35% of its health. Again only after it had 60% |
| `building_lost`, `command_lost` | Building lost. / Main building lost! | |
| `unit_lost`, `ship_lost`, `air_lost` | Unit lost. / Ship lost. / Aircraft lost. | Together once in 2 minutes |
| `air_raid`, `submarine` | Enemy aircraft! / Enemy submarine! | One comes into sight |
| `bridge_down` | Bridge destroyed. | |
| `capturing`, `captured` | They are taking our building! / Building captured. | |
| `hacked` | Building hacked. | |
| `ready` | Building ready. | It can be placed |
| `special_ready` | Special unit ready. | The first special unit of the country, once in a match |
| `no_money`, `low_power` | Not enough money. / Not enough power. | |
| `bad_place` | Cannot build there. | A refused place. The reason stands beside the mouse |
| `job_cancelled`, `sold`, `repair_start` | Cancelled. / Building sold. / Repairing. | |
| `enemy_power`, `enemy_ready` | Warning. Enemy weapon built. / Warning. Enemy weapon ready. | |
| `strike`, `strike_stopped` | Strike incoming! / Enemy strike stopped. | |
| `power_ready`, `choose_target`, `launched` | Weapon ready. / Choose a target. / Weapon launched. | |
| `our_strike_stopped` | Our strike was stopped. | |

**Not used.** 53 more recordings of each country lie in `game/sounds` and are listed in `Narrator.Unused` with the reason: he said too much. To bring one back, take it out of that list and give it a row and a call. The 70 later lines of `Narrator-Voice-Prompt-2.md`, `-3.md` and `-4.md` were never recorded and will not be.

**Cut lines.** Until the new set is there, 195 of the old recordings end after their first words, in the pause behind them: `data/commanders/cuts.csv` has the second, and `Cuts` stops the player there. The files are whole. Lines without a clear pause are left whole. A new recording has another length than the table says, so it plays to its end by itself. When all are replaced, delete the table and `src/Commanders/Cuts.cs`.

## How much he says

Whole matches of Medium computers, heard as the first player: `tools/narrator.py [MATCHES] [vents|teams] [few]`. A **grave minute** has at least one line that is Grave or First; all others are normal minutes. Answers are not in these minutes.

| Matches | Minutes each | Lines in a minute | Normal minute: mean, most | Grave minute: mean, most | Over a commander |
| --- | --- | --- | --- | --- | --- |
| 20 with bases | 26 | 2.65 | 2.18, 3 | 3.08, 7 | never |
| 12 for the vents | 9 | 2.61 | 2.37, 4 | 2.91, 4 | never |
| 4 with four teams, on the largest map | 58 | 2.38 | 1.35, 3 | 3.27, 9 | never |
| 8 with bases, "Few" | 25 | 0.90 | 0.17, 1 | 1.88, 6 | never |

- The game asks for about 80 lines in a minute of a match with bases. Nearly all are dropped.
- In the 20 matches with bases 185 of 289 normal minutes had two lines or fewer, and none had more than three. A fourth line in a normal minute is the warning of the sea, which is always said.
- Most often in a match with bases: a building is ready (8), attacked out of sight (8), base attacked (6), no money (5), building lost (5).
- **What this count does not show.** A computer does not click, so refused places and most other answers are missing. The camera stands still at the base, and a player who looks at his fights hears less of attacks out of sight.

## Adding a line

1. A row in `Narrator.All`, with its matter and its pause.
2. `_sounds.Voices.Announce("name")` where it happens.
3. The words in a file in `tools/sounds`, and the voices `a_<country>_<name>0.ogg` in `game/sounds`. Then `godot --headless --path game --import`, and commit the files with their `.import`.
4. `tools/rules_test.sh NarratorTests` says what is missing. `tools/narrator.py` counts whether he talks too much now.
