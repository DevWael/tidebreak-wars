# Replays

Every match is kept by itself and can be watched again.

## For players

| What | How |
| --- | --- |
| The page | REPLAYS on the first screen: map, countries, result, length and date of each match |
| Which matches | The last 20. A locked one stays until you unlock or delete it, and does not count among the 20 |
| The whole match at one look | A press on the picture of the map: [story.md](story.md) |
| Watch | The button, Enter or a double click. Esc or the arrow at the left of the bar leads back |
| Stand still, slower, faster | The bar below, or the same keys as in a match. From half to 16 times the speed |
| Jump | A click on the line, or pull its handle. At the end the button plays it from the start |
| Important moments | The signs on the line: the first fight, a main building that is lost, a strike of a big weapon, a player or team that is out. A click goes to a few seconds before it and to its place. The key for the last event goes to the place of the last one |
| Look around | As in a match: edges, arrows, right button, wheel, small map |
| Who sees what | The eye shows everything. The signs beside it show what one team saw, with its fog |

- A match that you left is there as "Not finished". One that was left in its first minute is not kept.
- A match that you saved, left and went on with is one replay, from its first second on.
- A match that you left and can still go on with from a save shows only what your own team saw. Or a look at the enemy's base would be a cheat. When it is over, or its saves are gone, everything can be seen.
- When you load an earlier moment, the end that you only left goes, and the new one takes its place. An end that was won or lost stays beside the new one, and a locked replay always stays.
- Nothing of a replay counts: no record, no medals, no saves.
- A replay works in the version of the game it is from. The page says so for older ones. A new version whose rules and maps are the same still shows them.

## How it works

**What is kept** is the set-up and every order of everybody, each with its tick: `match.Log`. The orders of the computers are kept too and not thought out again. That is safer, because a replay then does not depend on how a computer thinks, and it is faster: a sixth to a half of the time of a match is their thinking.

**Beside them** the `Chronicle` writes down the important moments, and a fingerprint for each minute, taken right after a tick: an order of the player can change the match at once. It is a field of the battle that is kept in saves, so a loaded match has all of it.

**Watching** is a `Battle` whose match has no computers. A `Projector` gives it its orders before each tick. `Battle.Replay` says that it is one. Every minute the fingerprint is compared.

**Jumping:** a second match runs ahead beside the drawing (`Timeline`), as fast as it can, and leaves a state every minute, in memory only. A jump loads the last one before the wanted moment, plays on to it, and puts a new `Battle` in the place of the old one. That is the way of a loaded save, so nothing of the old moment can stay behind. View, speed and sight are handed on, and so is the ground, which is more than half of the work. The light part of the line shows how far the second match is. A jump behind that waits for it.

| Code | What it does |
| --- | --- |
| `src/Saves/Chronicle.cs` | The important moments and the fingerprints |
| `src/Saves/Replay.cs` | `Tape`: what is kept. `Projector`: plays it |
| `src/Saves/Timeline.cs` | The states to jump to |
| `src/Saves/ReplayFile.cs`, `ReplayShelf.cs` | The file, and the folder with the last 20 |
| `game/Battle.Replay.cs`, `game/Main.Replays.cs`, `game/Replays.cs` | Watching, jumping, keeping |
| `game/ReplayBar.cs`, `game/ReplaysScreen.cs` | The bar and the page |
| `tests/Rules.Tests/WatchTests.cs`, `ReplayFileTests.cs`, the part `replays` of the self-test | The tests |

`SpeedTest -- replays 1v1 Medium minutes=14 map="Storm Coast"` plays a match, plays it again and jumps in it.

## The file

`replays` in the user data folder of the game (`user://replays`), one file `*.tidereplay` for each. A locked one ends in `.locked.tidereplay`, so the lock is set at one blow. It begins like a save, with a head for the list, and has a sum at its end. It has no seal, because nothing of it counts. There is no name, path or address in it.

| What happens | What the game does |
| --- | --- |
| Another version of the rules | It says from which version it is. It is not opened |
| A byte is wrong, or the end is missing | "This replay is damaged" |
| It is whole, but shows another match than it says | It ends before the first minute that is not the same, and the bar says "The rest cannot be shown" |
| The game crashes in a match | There is no replay of it. When the match goes on from its save, it is there again from the start |

## Sizes and times

Measured on four slow processors, an optimised build without drawing:

| Match | Orders | File | Played again | A state |
| --- | --- | --- | --- | --- |
| Storm Coast, 2 computers, 25 minutes | 2,037 | 22 KB | 6 s | 3 MB packed |
| Great Delta, 8 computers, 30 minutes | 11,856 | 127 KB | 47 s | 9 MB packed |

- **Recording** costs less than a millionth of a second in most ticks, and once a minute one fingerprint, 3 ms with two players and 12 ms with eight, beside the drawing. With the first one of a program it was up to 26 ms.
- **All states together** have 200 MB of room. When it is full every second one goes, and from then on they are twice as far apart.
- **A jump** in the game on the largest map takes 0.3 to 3 s beside the drawing, and 0.5 s in which the picture stands still, in a build that is not optimised. Small maps take 0.8 s in all.

## For builders

- A new order needs nothing: it is in the log. Whatever changes a match without an order breaks replays, and the tests say so.
- A new part of the battle screen is not shown in a replay until `ReplayBar.Stays` names it.
- News that only matter to whoever played belong into `Battle.IsPrivate`.
- A new important moment is a new `HighlightKind`, with a line in `Chronicle.Note` and in `ReplayBar`.
