# Your record

Every match that you play to its end is saved on your computer. The page YOUR RECORD on the first screen counts them.

## What counts

- A match that somebody won. The player must have played it: a match of two computers does not count.
- A match that you leave or start again does not count, not as lost either.
- "New best" on the result compares only what can be compared: the time of a win is measured against wins of the same kind of match, on the same map, at the same level, with as many players, and with the same money rule. A second less is better, a part of a second is not.
- "New best" also says your first win, your first win at a level, and a row of three or more wins that is longer than every row before.
- Time is the time of the match. Pauses do not count, and the game speed changes nothing.
- The favourite country is the one you played most. Of two equal ones it is the one you played last.

## The file

`record.jsonl` in the user data folder of the game (`user://`). The first line says the version of the file. Then each match has one line of JSON with facts, never with totals: country, level, map, kind, result, time, and what each team took and lost. So whatever is counted later can be counted for old matches too.

| What happens | What the game does |
| --- | --- |
| A match ends | It adds one line at the end. What is there already is not touched |
| The computer stops in the middle of that | The next match starts on a new line, and the broken one is treated as below |
| Some lines make no sense | It copies the file to `record-damaged-DATE.jsonl`, keeps every good line, and tells you on the page |
| The file is from a newer version of the game | It shows the matches it understands and removes nothing. Before it adds a line it copies the file to `record-version-N.jsonl` |
| The file cannot be opened | It leaves it alone, says so, and tries again after the next match. Until then it calls nothing "new best" |
| A match cannot be saved | It says so, and tries again after the next match |
| You delete the record | The file goes after a question. Copies of damaged files stay |

Tests and development pictures use `record-test.jsonl`, never your file.

## For builders

| Code | What it does |
| --- | --- |
| `src/Record/PlayedMatch.cs` | The facts of one match, read from a finished `Match`, and its line in the file |
| `src/Record/Tally.cs` | All totals, and what is new about a match (`Best`) |
| `src/Record/RecordBook.cs` | The file. It never throws |
| `game/Records.cs` | The one book that the game uses |
| `game/RecordScreen.cs` | The page |
| `tests/Rules.Tests/RecordTests.cs` | The tests |

**A new fact** (medals, best wave, day of the challenge) is a new property of `PlayedMatch` whose first value means "not known". Old lines stay readable, and old games pass over it. `RecordBook.Version` goes up only when an old game would misread the new file.

**A new kind of match** needs a name of its own in `Kind`. It gets its own line in the table by itself. A result other than `won` and `lost` counts as played only.

**Several teams** need nothing: the facts hold any number of players and teams, and "1v1" or "2v3v3" keeps their times apart.

## Still open (take this chapter out before the pull request)

Core, page, result line, self-test part `record` and 146 rules tests are there and pass. A judge gave the page 82.1. Not done yet:

1. Words: foot "Only finished matches count. A match that you leave early is not recorded."; the empty page likewise; result "6:56 (old best 8:41)" instead of "before"; a failed deletion says that nothing was changed and what to do.
2. Countries: played ones first, most played on top. Show whole rows only when the table scrolls (`Fit` in `RecordScreen`).
3. Chart: say that it covers all matches, label the zero line. Table: "Fastest win" instead of "Best time", wider time columns at the largest text, a neutral sign for unknown levels.
4. Favourite country: "Last played" instead of the specialty. The two buttons of the question equally wide.
5. Small flags are rough: `mipmaps/generate=true` in `game/assets/flags/*.import`, then import again.
6. The review of the whole change with fresh eyes and the try to break the running game were stopped before they reported: do them again.
7. Merge `main`, new pictures, `tools/test_all.sh`, pictures in `design/shots/record-*.jpg`, pull request, report.
