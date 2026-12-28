# The commanders of the enemy

Each country has an invented commander who speaks to the player at the start of a match and at its end. They are strong, polite and a little hammy; [Respect](countries.md#respect) holds for every word. They only speak: how the computer plays does not depend on them.

## Where things are

| Place | What it holds |
| --- | --- |
| `data/commanders/commanders.csv` | Name, woman or man, and one sentence about how he plays, which is not shown now |
| `data/commanders/lines.csv` | The 120 lines: country, event, number, what must be true for it, and the words |
| `src/Commanders` | `Talk` decides who speaks and when. No Godot, so tests can listen to whole matches |
| `game/Battle.Commanders.cs`, `CommanderCard.cs`, `CommanderVoice.cs`, `CommanderFace.cs` | The card, the voice and the portrait |
| `game/sounds/e_<country>_<event><number>.ogg` | A voice, for example `e_north-korea_tide_bad0.ogg` |
| `game/assets/commanders/<country>.webp` | A portrait, upright, and beside it the parts for its moods: see [faces.md](faces.md) |

**A new voice or portrait** needs no code. Put the file into its folder under that name, run `godot --headless --path game --import` once and commit the file together with its `.import`. What is missing is only written, or shows the flag with three stars. Portraits come from `tools/faces`, see [faces.md](faces.md). Voices are mono, 44.1 kHz, about -16 LUFS (`tools/sounds/level.py`) and dry: the channel "Commanders" makes them sound like a radio.

## When they speak

**In the game: the greeting, and the last word** (`Talk.Used`): defeat or victory on the result, and the goodbye of one who is out while others fight on. The other 90 lines were too many words in the middle of a fight. They stay in `lines.csv` and in `game/sounds` and are not used. To bring an event back, add it to `Talk.Used`. The rules below for them still work, and the tests play them with `everything: true`.

A line knows nothing that the player does not know. `Talk` looks at an enemy only through the `TeamView` of the player and hears only events that he notices. A test plays the same match with and without a hidden fleet, and every word comes at the same moment.

| Event | When |
| --- | --- |
| greeting | 9 seconds after the start, after the announcer. Of several enemies only one greets |
| contact | The first shots between him and the player, where the player sees both sides. A fight of an ally does not count |
| winning, losing | For the vents: an eighth of all points ahead, and not fewer vents. With bases: in four minutes one side lost at least 3,000 money of what the player saw fall, twice as much as the other, and ground as well. It has to stay so for 10 seconds. Some losses count without that: a bridge, an extractor, three vehicles, ships or aircraft at almost the same time |
| tide_good, tide_bad | The sea is as the words say, and the player has seen the ships, tanks or aircraft that they speak of. In a sea that stands still only lines that fit it |
| weapon | His own national weapon is on its way, and there is still time to run. A nuclear missile gets no words, and the minute after it is silent |
| respect | The player took a vent or a large building from him, or won a fight three to one. What the sea or a third side destroyed is not praised |
| free | Small talk, while nobody shoots |
| defeat, victory | On the result |

The column `needs` in `lines.csv` ties a line to what it speaks of: "My bridge!" needs a bridge that fell. The words for it are in `src/Commanders/Cue.cs`; a test refuses unknown ones.

**Pauses.** At least 45 seconds between two lines, in the time of the match and in that of the player. With bases the pauses grow with each line. No line comes twice in a match, and there are at most 7, with the warning of the weapon and the last word on top. Nobody speaks while the announcer does, shortly before or after the sea turns, during a strike, or in the first seconds of bad news. If the announcer has something grave to say later, the commander breaks off and his words stay on the card; everything else is not announced then. The last word is always written on the result, and it is spoken when the line before it is 20 seconds old.

**Several enemies** share these lines: seven speak no more than one would. Each speaks for his own country, who has said least comes first, and the sign of his team stands before his name. Two of the same country have the same commander, and he does not repeat himself. Who is out while others fight on says his last word then, if he fought the player. When the player is out, all are silent until the end.

`dotnet run -c Release --project src/SpeedTest -- talk 20 story` plays matches of computers and prints every line with its minute. Add `vents`, `sea=Slow` or `map="White Sea"`. It shows what the game says: two lines in a match against one enemy.

## For saved matches

`Battle.Said` is a `TalkMemory` with plain public fields. Save it as it is, and give it to the constructor of `Talk`.

## Settings

Gameplay, "Enemy commanders": voice and text, text only, or off. Off also takes them from the loading screen and the result. Sound has a volume of their own.

## What is open

- The voice of Egypt has its greeting, defeat and victory; its other lines are only written.
- How the computer plays does not follow the temper of its commander yet.
