# Rivals who remember

After a match each enemy commander takes home a few notes about how **you** play. The next time you meet they come prepared, and say so in one line. Whoever plays in another way than usual has the advantage.

## What a rival remembers

Only what its own side has seen in the match (`Builder.Memory.cs`), as whole numbers, for each match one note (`Meeting` in `src/Rules/Recall.cs`):

| Note | How it is counted |
| --- | --- |
| The first attack: when, and with what | The first time that units worth 1,500 come within 110 m of its buildings |
| What came to its buildings | Money of the units on the ground, at sea and in the air. Each unit counts once |
| What it met of you | Money of all armed units it has seen, and of those how much flies and swims |
| Guns | Money of the defences it has seen |

From this it makes **four habits**, each from 0 to 100. A player can understand all four:

| Habit | 0 | 100 |
| --- | --- | --- |
| Always by air | a fifth of what came flew | half |
| Always by sea | 15% of what came were ships | 45% |
| A rush | the first attack on the ground after 6:30 | before 3:30 |
| Behind walls | a quarter of what it saw were guns, or an early attack | 55% |

**How sure it is.** The last three matches count, the newest half, then a third, then a sixth. After one match it is 70% as sure, after two 85%.

**It gets careless.** After a win it is 80% as sure, after two in a row 60%, after three 40%. After a defeat it prepares with all it has. So nobody runs away over many matches.

**Words and deeds.** From 25 on it says something, from 30 on it does something. Before that the level counts (Easy 20%, Medium 85%, Hard and Admiral 100%) and the character (`data/game/rivals.csv`: Zalivnov, who never turns round, 60%, Stepovenko 80%, all others 100%). So on Easy it only talks.

## What follows from it

It sees no more, gets no money, and none of its numbers is better.

| Habit | What it does |
| --- | --- |
| Air | A gun against aircraft after 3 minutes, a second after 5, a third after 7 when it is sure (75). An extractor before the barracks, because somebody who gathers aircraft comes late. No gun against the ground at first. When it attacks and knows where an airfield stands, it goes there |
| Rush | One gun more at the door until minute 9, even before the factory, a wall before it, and long guns are worth up to 30% more |
| Sea | A gun at the shore after 5 minutes, two when it is sure, mines before its harbour, no gun against the ground at first |
| Walls | Long guns are worth up to 30% more, no gun against the ground at first |

**You can fool it.** When your first real attack comes in another way than expected, it keeps only a third of what it expected and stops. What it has built until then stands there for nothing, and that is your advantage.

**What was tried and left out.** Each preparation was measured alone, against somebody with the habit and against somebody without.

- To expect whole armies that nobody has seen yet: 3 to 23 points weaker. It buys the wrong units.
- A yard at once against a fleet: 4 to 8 points weaker.
- An earlier extractor, a stronger liking for long guns or fewer guards against sea and walls: 15 to 35 points stronger, and just as much against somebody without any habit. That is no memory but hidden strength. It went to the thread `balance` instead.
- Your second base, what beat whom and how long it took: nothing follows from them, so they are not kept.

**The final measurements are being made.**

## Where it is kept

In the record ([record.md](record.md)): each match has the notes of its rivals in its own line. So there is no second file. Deleting the record deletes them, a broken line is a match that nobody remembers, and matches from before count for the score.

**The same match everywhere.** The memory is worked out once, before the match, and stands in the set-up as five whole numbers (`PlayerSetup.Memory`). Saves, replays and films have it from there. Matches together, missions, sharp battles, survival, the daily challenge, the conquest and matches of computers have none. Without a memory every match is what it was, to the last number.

## The page

The page RIVALS shows the ten commanders and how it stands between each of them and the player. One press on a portrait starts that match.

![The page](../design/shots/rivals-page.jpg)

### What a card says

| Seen | It means |
| --- | --- |
| No corner with a score | Not met yet. He says nothing: nothing remembered, nothing said |
| REVENGE!, fire around the card | He lost the last match. Whoever lost last also speaks first, before the mouse is on anybody |
| The face | Sad: he lost the last match. Glad: he won it |
| Two numbers | Wins of the player, then of the rival. Who leads has the large number, and the colour of the corner and of the edge. The corner of a rival who leads has dark bars, as everything of an enemy, so it needs no colour |
| Four stars | The highest level at which the player has beaten him alone |

The small line says the map and what is not as usual, in the words of the set-up.

Everything is counted from the record (`src/Record/Rivalry.cs`), so there is no second file. Level and switch belong to this page, the country is the one of the usual match. All three are kept.

### The match of each rival

The last columns of `data/game/rivals.csv`, read by `src/Rules/RivalMatch.cs`. Everything else is as in the first match of a new player. All maps are big ones, and both start near each other.

| Rival | Match | Why |
| --- | --- | --- |
| Loretta Tarbrook | Storm Coast, high water | She likes open water and aircraft |
| Solène Courvallon | Storm Coast, dusk | White cliffs, long guns, and an evening |
| Henning Brinkwerth | Salt Coast, low water | A dry white plain for his tanks |
| Sarmad Tanoli | Great Delta, very slow sea | He is in no hurry |
| Nazar Stepovenko | Salt Coast, sandstorms | Fast ground, and gone before one sees him |
| Gleb Zalivnov | Northern Fjords, snow | He keeps to the road |
| Qiao Ruolan | Amber Estuary, unlimited money | Each of her waves is larger than the last |
| Hatem Elgisrawy | Great Delta, fast sea | He moves when the water moves |
| Ryu Hae-sol | Coral Isles, king of the harbour | Ships, and a harbour that is hers |
| Golnar Karvandi | Ember Island, night | Small stings in the dark |

## In every match

**The memory.** `Main.LoadMatch` gives it to every new match (`WithRivals`), after the last one was saved: so a match that is played again at once knows that one too. Saves, replays and films keep what stands in their set-up. "They remember" off: nobody knows or says anything, also not in a match that begins again. Rivals still count the score.

**Before it.** On the loading screen the line stands beside the poster as speech, with the score in the corner of the picture. Of several enemies one speaks, the one with the most to say: who was fooled, then who wants a revenge, then who is surest (`game/RivalTalk.cs`).

**After it.** Under the last words of the commander stand his line about this match and the new score. The number that has just grown jumps once. After the match of a rival "Play again" and "Play on Hard" keep this rival and his rules, and "Rivals" stands in the place of "Change set-up". The match is known by its rules (`RivalMatch.Is`), so this also works after a save was loaded.

**The words.** `data/commanders/remarks.csv`: ten words at most, only written. With the commanders switched off (Settings) there are none. In Arabic the lines avoid forms that ask whether the player is a man or a woman, and Hatem speaks Egyptian.

`tools/look.sh` shows the pages as "rivals", "rivals-new", "rivals-revenge", "home-rivals", "loading-rival", "loading-rivals"; `--screens=FOLDER --only=rival-won,rival-lost` shows both ends. The test is the part `rivals`.

![Before a match](../design/shots/rivals-loading.jpg)
![After it](../design/shots/rivals-result.jpg)
![The page in Arabic](../design/shots/rivals-page-arabic.jpg)
