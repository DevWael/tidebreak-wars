# The narrator

Harbour Control tells the player what happens. Every country has its own narrator with 52 lines. In the game he is called the announcer. This page says when a line comes, how he is kept from talking too much, and how to add one. The enemy commanders are another matter: see [commanders.md](commanders.md).

## Where things are

| Place | What it holds |
| --- | --- |
| `src/Commanders/Narrator.cs` | Every line: how much it matters, its pause, what is said instead. And the rules that choose. No Godot, so tests and counts use the same rules as the game |
| `game/Voices.cs` | Finds the files and plays them |
| `game/Battle*.cs`, `game/Alerts.cs` | `Voices.Announce("name")` where something happens, `AnnounceWhile("name", now)` for something that lasts |
| `game/sounds/a_<country>_<name><number>.ogg` | The voices, for example `a_north-korea_vent_lost1.ogg` |
| `tools/sounds/Narrator-Voice-Prompt.md` | The words of the first recordings, no longer in the game |

**Which file is played.** The one of the player's country in the language of the voices, then the line of the same speaker that comes nearest: without "main building lost" it is "building lost". When there is nothing, he is silent, and the game plays its sound for the event. Another country or language never speaks for him. What is still missing: `tools/sounds/voices/later/`.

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

`Narrator.All` has them with their rules. A test compares the files, the list, the texts and the calls in the code. The words are the same for every country, except at the end of a match.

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

**The recordings.** All 52 lines were recorded again for every country, short and with these words: `tools/sounds/short-voices.csv` has the words, the mood and the voice of each file. The files that are not used are still the old, longer ones, with other speakers.

## How much he says

Whole matches of Medium computers, heard as the first player: `tools/narrator.py [MATCHES] [vents|teams] [few]`. A **grave minute** has at least one line that is Grave or First; all others are normal minutes. Answers are not in these minutes.

| Matches | Minutes each | Lines in a minute | Normal minute: mean, most | Grave minute: mean, most | Over a commander |
| --- | --- | --- | --- | --- | --- |
| 20 with bases | 28 | 1.64 (2.65 before) | 0.95, 2 | 2.40, 6 | never |
| 12 for the vents | 9 | 1.39 (2.61 before) | 0.97, 2 | 1.94, 3 | never |
| 8 with bases, "Few" | 30 | 1.00 (0.90 before) | 0.21, 1 | 1.89, 6 | never |

- Measured on December 27, 2026. The lines are also shorter: less than two seconds on average.
- In 57 of 313 normal minutes of the matches with bases he said nothing, in 215 one line, in 41 two. The second one is the warning of the sea, which is always said.
- More than half of what is left with bases are warnings. Most often: base attacked (6 in a match), a building is ready (5), building lost (5), attacked out of sight (4), no money (4).
- "Few" was not cut: it had only warnings before, and warnings always come. "Before" was measured in the matches without gold and the sixteen later vehicles, which were shorter.
- **What this count does not show.** A computer does not click, so refused places and most other answers are missing. The camera stands still at the base, and a player who looks at his fights hears less of attacks out of sight.

## Adding a line

1. A row in `Narrator.All`, with its matter and its pause.
2. `_sounds.Voices.Announce("name")` where it happens.
3. The words in a file in `tools/sounds`, and the voices `a_<country>_<name>0.ogg` in `game/sounds`. Then `godot --headless --path game --import`, and commit the files with their `.import`.
4. `tools/rules_test.sh NarratorTests` says what is missing. `tools/narrator.py` counts whether he talks too much now.
