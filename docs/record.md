# Your record

Every match that you play to its end is saved on your computer. The page Record of YOUR MATCHES on the first screen counts them.

## What counts

- A match that somebody won. The player must have played it: a match of two computers does not count.
- With more than two teams: when your team is out while others play on, the match is lost and saved at that moment, once, whether you then watch or leave. As long as an ally fights on, nothing is decided.
- A match that you leave or start again does not count, not as lost either.
- "New record" on the result compares only what can be compared: the time of a win is measured against wins of the same kind of match, on the same map, against computers of the same levels, with as many players, and with the same rules for money and the sea. A second less is better, a part of a second is not.
- "New record" also says your first win, your first win at a level, and a row of three or more wins that is longer than every row before.
- A match that was [saved and loaded](saves.md#what-counts) counts once: its first end is the one that counts. If you went back to an earlier moment it sets no best time.
- Time is the time of the match. Pauses do not count, and the game speed changes nothing.
- [Survival](survival.md) counts as won from wave 20 on. Your best wave counts for each map and level, and "New record" says when it is a new one.
- The [daily challenge](daily.md) keeps the best of each day, and its times are measured only against the same day.
- The favourite country is the one you played most. Of two equal ones it is the one you played last.

## The settings

Settings, Gameplay has the line "Your record". It also works in the middle of a match, because it counts at its end.

| Choice | What it does |
| --- | --- |
| With praise | Every finished match is saved, and the result says what is a new best and which medals are new. So it is at first |
| No praise | It is saved, and medals are won, but the result says nothing about it |
| Off | New matches are not saved, so no medals are won. Those that are there stay, and the page says that it is off |

Deleting stays on the page, where you see what you delete. It also deletes what the rivals remember and the score against them: they are counted from the same file ([rivals.md](rivals.md)).

## The file

`record.jsonl` in the user data folder of the game (`user://`). The first line says the version of the file. Then each match has one line of JSON with facts, never with totals: country, level, map, kind, result, time, and what each team took and lost. So whatever is counted later can be counted for old matches too.

| What happens | What the game does |
| --- | --- |
| A match ends | It adds one line at the end. What is there already is not touched |
| The computer stops in the middle of that | The next match starts on a new line, and the broken one is treated as below |
| Some lines make no sense | It copies the file to `record-damaged-DATE.jsonl`, keeps every good line, and tells you on the page |
| The file is from a newer version of the game | It shows the matches it understands and removes nothing. Before it adds a line it copies the file to `record-version-N.jsonl` |
| The file cannot be opened | It leaves it alone, says so, and tries again whenever you come to the first screen or to the page. Until then it calls nothing "new best" and deletes nothing |
| A match cannot be saved | The result says so. It tries again on the first screen and after the next match |
| You delete the record | The file goes after a question. Copies of damaged files stay, and a file from a newer version is copied first |

Tests and development pictures use `record-test.jsonl`, never your file.

## For builders

| Code | What it does |
| --- | --- |
| `src/Record/PlayedMatch.cs` | The facts of one match, read from a `Match` that is over or that the team of the player has lost, and its line in the file |
| `src/Record/Tally.cs` | All totals, and what is new about a match (`Best`) |
| `src/Record/RecordBook.cs` | The file. It never throws |
| `game/Records.cs` | The one book that the game uses |
| `game/RecordScreen.cs` | The page. `game/SampleRecord.cs` invents matches for its pictures and tests |
| `tests/Rules.Tests/RecordTests.cs` | The tests |

**Medals** are counted from the same matches: see [medals.md](medals.md).

**A new fact** (best wave, day of the challenge) is a new property of `PlayedMatch` whose first value means "not known". Old lines stay readable, and old games pass over it. `RecordBook.Version` goes up only when an old game would misread the new file.

**The same match again.** `PlayedMatch.Id` is drawn by chance when a match begins and is the same in all its saves. `RecordBook` takes each number once. `WentBack` says how often the player loaded an earlier moment.

**Survival** has a fact of its own, `Waves`: how many were survived. `Best.WavesOf` looks for the most on a map and level, apart for alone and with a friend, for earned and unlimited money, and without matches in which the player went back. At wave 20 the match is saved as a victory with `GoesOn`. When it ends later, its line replaces that one, so it counts once.

**The daily challenge** has the fact `Day` (20261227). `Days.Of` finds the best of each day and `Days.Row` the row of won days. `Course` holds the day, so its times stay apart.

**A new kind of match** needs a name of its own in `Kind`. It gets its own line in the table by itself. A result other than `won` and `lost` counts as played only.

**Several teams** fit into the file: it holds any number of players and teams, with the most vents of each, and times are compared only between equal sides and levels. When the player's team is out while others play on, `Battle.SideFell` calls `Records.Save` at that moment, and `PlayedMatch.Of` takes the match as lost. `Battle.Saved` keeps it from being counted again at the end.

**The speed of the sea** has its place in `PlayedMatch.Sea`, "Normal" until there is a choice. `PlayedMatch.Of` then has to fill it. Wins with another sea are already kept apart.
