# Rivals who remember

After a match each enemy commander takes home a few notes about how **you** play. The next time you meet they come prepared, and say so in one line. Whoever plays in another way than usual has the advantage.

## What a rival remembers

Only what its own side has seen in the match (`Builder.Memory.cs`), as whole numbers, for each match one note (`Meeting` in `src/Rules/Recall.cs`):

| Note | How it is counted |
| --- | --- |
| The first attack: when, and with what | The first time that units worth 1,500 come within 110 m of its buildings |
| What came to its buildings | Money of the units on the ground, at sea and in the air. Each unit counts once |
| What it met of you | Money of all armed units it has seen, and of those how much flies and swims |
| Guns and walls | Money of the defences it has seen |
| Your second base | When it saw it first |
| What beat it, what beat you | What came to its buildings most in the last minutes, and with what it came to yours |

From this it makes **four habits**, each from 0 to 100. A player can understand all four:

| Habit | 0 | 100 |
| --- | --- | --- |
| Always by air | a fifth of what came flew | half |
| Always by sea | 15% of what came were ships | 45% |
| A rush | the first attack on the ground after 6:30 | before 3:30 |
| Behind walls | a quarter of what it saw were guns, or an early attack | 55% |

**How sure it is.** The last three matches count, the newest half, then a third, then a sixth. After one match it is 70% as sure, after two 85%. Below 25 it is no habit: it says and does nothing.

**It gets careless.** After a win it prepares with 80%, after two in a row 60%, after three 40%. After a defeat with all it has. So nobody runs away over many matches.

## What follows from it

A memory is an expectation. The computer always asked what it may meet; now it knows something before it has seen it. It sees no more, gets no money, and none of its numbers is better.

| Habit | What it does, at 45 and more |
| --- | --- |
| all | It expects units worth up to 5,000 of that kind and builds what is good against them, by its own taste. This fades to nothing in 14 minutes |
| Air | A gun against aircraft from minute 2, from 75 on a second one from minute 5 |
| Sea | The yard comes right after the factory, a gun at the shore from minute 5, mines before the harbour, more ships |
| Rush | One gun more in the first 9 minutes, from 75 on two, before the factory stands if need be, and a wall before them |
| Walls | Long guns are worth up to half as much more, and fewer guards stay at home |

**You can fool it.** When your first real attack comes in another way than expected, it lets go of half of what it expected. What it has built until then stands in the wrong place, and that is your advantage.

**Level:** on Easy a fifth of all this, on Medium 85%, on Hard and Admiral all of it. The words are the same everywhere.

**Character:** `data/game/rivals.csv` says how much each commander lets a memory change how they fight.

## Where it is kept

In the record ([record.md](record.md)): each match has the notes of its rivals in its own line. So there is no second file. Deleting the record deletes them, a broken line is a match that nobody remembers, and matches from before count for the score.

**The same match everywhere.** The memory is worked out once, before the match, and stands in the set-up as five whole numbers (`PlayerSetup.Memory`). Saves, replays and films have it from there. Matches together, missions, sharp battles, survival, the daily challenge, the conquest and matches of computers have none. Without a memory every match is what it was, to the last number.

## The page

The page RIVALS shows the ten commanders and how it stands between each of them and the player. One press on a portrait starts that match.

![The page](../design/shots/rivals-page.jpg)

### What a card says

| Seen | It means |
| --- | --- |
| Cold blue light | Not met yet. Nothing is locked |
| REVENGE!, fire around the card | He lost the last match. Whoever lost last also speaks first, before the mouse is on anybody |
| The face | Sad: he lost the last match. Glad: he won it |
| Blue and red number | Wins of the player and of the rival. Who leads has the large number, the colour of the corner and of the edge |
| Four stars | The highest level at which the player has beaten him alone |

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
