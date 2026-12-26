# The narrator

Harbour Control tells the player what happens. Every country has its own narrator with 105 lines. This page says when a line comes, how he is kept from talking too much, and how to add one. The enemy commanders are another matter: see [commanders.md](commanders.md).

## Where things are

| Place | What it holds |
| --- | --- |
| `src/Commanders/Narrator.cs` | Every line: how much it matters, its pause, what is said instead. And the rules that choose. No Godot, so tests and counts use the same rules as the game |
| `game/Voices.cs` | Finds the files and plays them |
| `game/Battle*.cs`, `game/Alerts.cs` | `Voices.Announce("name")` where something happens, `AnnounceWhile("name", now)` for something that lasts |
| `game/sounds/a_<country>_<name><number>.ogg` | The voices, for example `a_north-korea_vent_lost2.ogg` |
| `tools/sounds/Narrator-Voice-Prompt.md`, `Narrator-Voice-Prompt-2.md`, `Narrator-Voice-Prompt-4.md` (not recorded yet) | All the words |

**Which file is played.** First the file of the player's country, then the old one that fits everybody (`a_flood.ogg`), then the line that comes nearest: without "we have lost our command structure" it is "we have lost a building". When there is nothing, nothing is said, and the sound and the message on the screen are there as always. A match without countries has the old voice.

## When he speaks

| Matter | What | Rule |
| --- | --- | --- |
| First | A strike, a launch, victory, defeat | Cuts off everything below |
| Urgent | The sea turns in ten seconds | Cuts off everything below. Waits 4 s at most |
| Grave | Base attacked, building lost, headquarters in danger, hacked, units about to drown, too little power, great weapons, an ally or an enemy is out | Is always said, after what he is saying now. Waits 6 s at most. Each has a pause of its own, mostly 20 to 90 s |
| News | Vents, attacks out of sight, high and low water, a finished building, no money, a submarine, aircraft | Only after 8 s of silence, and only when he has spoken less than 3 times in the last 60 s. Pauses mostly 30 to 240 s |
| Small | New units, a new building on the map, a unit lost, promoted, an order for a building or a unit | Only after 15 s of silence, and only when he has spoken less than twice in the last 60 s. Pauses 30 to 90 s |
| Answer | To a click or a key: a refused place with its reason, the queue is full, choose a target, the pause | At once or never, one in 4 s at most, and the same one after 6 to 60 s |

- **Old news is wrong news.** What cannot be said soon is dropped. It still stands in the list of news on the screen.
- **Something that lasts is told once.** "No free place for more aircraft" comes when it begins, and again only after it was over.
- **Different ways to say the same** follow each other in turn.
- **An enemy commander and the narrator never speak at the same time.** A commander does not begin while the narrator speaks. While a commander speaks, news, small things and answers are dropped. For something grave he breaks off within half a second, and his words stay on the card.
- **The pauses count in the time of the player,** not in that of the match: at 4x he does not speak four times as much.
- **Settings, Sound:** the announcer can be switched off. "How much the announcer says" is All or Few. Few leaves First, Urgent and Grave.
- **Saves:** what he has said and when is in the save (`BattleMemory.Narrator`), so a loaded match tells no old news.

"We have lost a vent" now comes only when it was ours. Before, it also came when an enemy took a vent that was nobody's.

## Every line has an event

All 105 lines are used, `Narrator.Unused` is empty. A test compares the files, the list, the texts and the calls in the code. What is not plain from the names:

| Line | Event |
| --- | --- |
| `start_search`, `start_vents`, `still_sea` | Directly after the welcome, one of the three |
| `attacked`, `base_attacked` | A unit, or a building, is hit where the player does not look |
| `hq_danger` | The command structure is hit and has less than 35% of its health. Again only after it had 60% |
| `submarine` | An enemy submarine comes into sight |
| `ship_aground` | A ship of ours stands where it cannot float |
| `special_ready` | The special unit of the country arrives |
| `map_full`, `no_pad`, `waits_ebb` | Something in the queue waits for this |
| `power_held` | The countdown of our great weapon stands still, or the player clicks on it then |
| `own_risk` | Something of ours stands where the mouse aims, before the click |
| `strike_over` | A strike of an enemy has ended, and nobody has stopped it |
| `paused`, `go`, `planning`, `planning_go` | The keys for the pause and for planning |

**Not recorded yet:** `enemy_out0` and `ally_out0`, 20 texts in `Narrator-Voice-Prompt-2.md`. The game uses them as soon as the files are there. Until then only the sound plays.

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
