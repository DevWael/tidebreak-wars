# Saved matches

A match can be saved at any moment and goes on later exactly as if nothing had happened: units, shots in the air, a capture, a strike under way, what the computers think, what you know of the map, your camera and your groups, and the place and colour of everybody.

## For players

| What | How |
| --- | --- |
| Quick save | Ctrl + S, on a Mac Command + S, or F5. There is one quick save, and the next one replaces it |
| Quick load | Ctrl + O, on a Mac Command + O, or F9. The moment you leave is saved by itself first, so a wrong key loses nothing |
| With a name | Esc, Save. The same name asks before it replaces the old one |
| By itself | Every three minutes of play, when you leave a match, load another one or close the game. The last five are kept, in turn, and the newest one of a match that you left stays as long as it can |
| Go on | CONTINUE on the first screen: the newest save whose match is not over. One of a match with friends waits in Your matches, where it can go on together or alone: [together.md](together.md) |
| See, load, delete | YOUR MATCHES on the first screen, Saved matches, or Esc, Load |

- A loaded match goes on at once, also when it was saved in a pause: units that drove drive on, and what was being built is built on.
- When you have lost everything while other teams fight on, the match is decided for you. It counts, and it cannot be saved any more.
- When a match is over, its saves by itself are deleted. Those you made stay, but CONTINUE does not offer them.
- A match can only go on in the version of the game it was saved in: with other rules it would become another match.
- Only your own saves can be loaded, because a match counts in your record.

### What counts

- **A match counts once.** All saves of a match have the same number. The first end is the one that counts: whoever loses, loads and wins has lost, and winning the same save twice is one win.
- **Going on is not going back.** To load the last moment that you reached changes nothing. To load an earlier one is counted in `PlayedMatch.WentBack`, also when the later saves were deleted.
- **A match in which you went back sets no best time.** It counts as played, won or lost, and for a row of wins like every other.
- **Medals:** a medal that asks for skill in one go must ask for `WentBack == 0`. Medals that add up over many matches need nothing, because a match counts once.

## Which way, and why

| Way | Good | Bad |
| --- | --- | --- |
| The whole state | Loads in the time it takes to make a new match. Does not care how long the match was | Every field has to be in it |
| The set-up and all orders, played again | Small and exact | Takes longer the longer the match was, and more with more players |

Measured on four slow processors, other work beside it:

| Match | Save | Load | All orders played again |
| --- | --- | --- | --- |
| Wadden Sea, 2 computers, 12 minutes | 30 ms | 0.3 s | 1.3 s |
| Nile Delta, 6 computers, 25 minutes | 36 ms | 0.4 s | 6.5 s |
| The largest map (2 km), 2 computers, 2 minutes | 45 ms | 2.6 s | not measured |
| The largest map, 8 computers, 14 minutes, about 1,800 units and buildings | 250 ms | 1.1 s | not measured |

Saving runs beside the drawing, between two steps of the match. So the picture never stops, but all units stand still meanwhile: since 0.35 about 15 to 30 ms with eight players and 1,900 units and buildings, the first save too. In 0.34 it was 45 to 70, and before that 130 to 350 ([lighter-two.md](lighter-two.md), [smooth.md](smooth.md#what-stops-the-world)). The table was measured before that. `SpeedTest -- saves [matches] [minutes]` plays matches with everything drawn by chance (map, players, teams, countries, sea, moment), saves and loads each, and plays both on: 36 matches with 2 to 8 players on all maps, each played on for up to 5 minutes, were the same as their loaded copies in every field. Loading takes as long as starting that match: at most 1.7 seconds, except for the large practice map without bases, where a new match takes more than half a minute too. The game does not offer that one.

We save the whole state, and the orders of the match are a part of it (`Match.Log`). The bad side of the first way is gone, because nobody lists the fields: the program finds them.

## How it works

`MatchState.Begin(match)` takes hold of a match before its first tick. It walks through all objects of the match, gives each a number, and keeps a print of every piece of the large lists. `Save` walks through them again and writes every field. A large list is only written where it has changed since the start, so the map costs nearly nothing. `Load` makes a new match with the same set-up, which has the same objects in the same order, and puts the saved values into them. At the end it compares the fingerprint.

| Code | What it does |
| --- | --- |
| `src/Saves/MatchState.cs` | A match to bytes and back, and `Difference`: the name of the first thing in which two matches are not the same |
| `src/Saves/Form.cs`, `Body.cs` | How each type is written, read and compared, made from the types themselves |
| `src/Saves/Taking.cs` | How several processors copy the large lists while the match stands, and how the bytes are put together afterwards |
| `src/Saves/Origin.cs` | The match as it was at its start |
| `src/Saves/LeftOut.cs` | The only list of what is **not** saved, each with its reason |
| `src/Saves/Things.cs` | The same for any object of the screen |
| `src/Saves/SaveFile.cs`, `SaveShelf.cs` | The file, and the folder with all of them |
| `game/BattleMemory.cs` | What the screen remembers: camera, groups, waypoints, the chart, the witness for medals, the commanders. The self-test names every field of `Battle` that is neither there nor in `Battle.NotKept` |
| `tests/Rules.Tests/StateTests.cs`, `SaveTests.cs` | The tests |

## A new field

**You have nothing to do.** A new field in `World`, `Match`, `Map`, `Bot` or any class they use is found, saved, loaded and compared by itself: numbers, enums, structs, records, arrays, `List`, `Queue`, `HashSet`, `Dictionary` and classes of our own, also in one another and shared between several places.

| A test says | What to do |
| --- | --- |
| `Every_field_of_a_match_can_be_saved`: "World._x: Func cannot be saved" | Give the field one of the types above. If a new match makes it again exactly as it was at every moment, name it in `LeftOut.cs` with the reason |
| `Nothing_of_a_match_lies_outside_of_it` | A static field that changes, or a shared table that was changed by a match. Put it into the match |
| `It_goes_on_in_the_same_way`: "World.Mines[3] is 5 and 0" | The field is named. It is saved, so something changes it while the match is made or loaded |

Rules that this needs:
- The constructor of a match makes the same objects in the same order for the same set-up. No threads, except where each writes only into lists of its own (`Map`, `Blocks`), and no `Dictionary` that is filled in another order.
- Nothing that all matches share (`Catalogue`, `Country`, `Power`, `GroundKind`, `MapPlan`) changes during a match.
- A class of which a part is left out is only made by the constructor of a match (`World`), or `LeftOut.cs` has a `Part` that makes it whole again (`PathFinder`).

**Bytes that belong to no number.** Three `int` in a tuple take 16 bytes and not 12, and what is in the last four is left from other work. So two equal ones can differ byte by byte. That was the fault behind "A difference for the save of tick 625: World._patient[5]._field", seen once in the full test on December 27, 2026: nothing was wrong with the match or the save, only with the comparison. The same trap was in `Origin`: it made a print of `Duty[]`, a list with such holes, so a good save could have been refused by chance. Now things with holes are compared as what they are and no print is made of them (`Plain.HasHoles`), and `A_print_is_only_made_of_lists_without_holes` watches over it.

## For replays

How replays use this: [replays.md](replays.md).

- `match.Log` has all orders of the match, of the player and of the computers, each with its tick.
- `state.Save(orders: false)` is a state without them, for a replay that has the orders already.
- `MatchState.Load(bytes, watch: true)` gives a match in which nobody thinks. Go on with order number `OrdersBefore` of the log, and give each one before the step of its tick.
- To jump to a minute: load the last state before it and step on. Loading costs as much as making a new match, so keep a state for every minute or two.

## The file

`saves` in the user data folder of the game (`user://saves`), one file `*.tidesave` for each save. The names that players type are in the file and not in its name.

| Part | What for |
| --- | --- |
| `TBWSAVE1` | The layout of the file |
| Head, as JSON | What the list shows: name, map, countries, levels, time, date, version of the game, number of the match, and a number that counts up with every save |
| Picture | For the list |
| Sum | The list reads only up to here |
| Match and screen, packed | |
| Seal | Made with 32 bytes that were drawn by chance on this computer (`saves/key`). It says whether the save is from here, and it says nothing about you. Whoever takes the whole folder to a new computer takes their seal along |
| Sum of everything | Always the last 32 bytes, in every version |

| What happens | What the game does |
| --- | --- |
| The computer stops while it writes | The new file is written beside the old one and takes its place at one blow. The old one stays whole |
| The disk is full | It says so. Older saves are whole |
| A byte is wrong, or the end is missing | "This save is damaged and cannot be loaded" |
| Another version of the game or of the file | It says which version the save is from, and which this is |
| A coast that the player has drawn | The title of the map is the whole drawing, so the save is whole when the coast is changed or deleted. One that this version would draw otherwise is refused like a new coast (`OwnCoast.Version`): [own-coast.md](own-coast.md) |
| A new coast that this version would draw otherwise | The same. The number of a coast is saved and not its land, so `Coast.Version` is a part of its title (`MapFile.IsGone`). Replays too |
| A save of another person or computer | "This save was made on another computer or by another player" |
| Wild numbers | Nothing is read before the sums and the seal are right. Behind them every length and every link is checked, then the fingerprint, and whether what the screen remembers fits the match (`BattleMemory.Fits`) |
| The clock was set back | The number says which save is the newest, not the date |
| The game is closed while it opens another match | The one that ran is saved first |
| The key is gone or damaged | A new one is drawn. The saves from before cannot be loaded any more, unless the old key comes back |
| Somebody with the key changes a number inside the match on purpose | It is only noticed when it breaks a rule from above. A match with such a number may stop later with a fault, and then it can still be left |

Two small lists lie beside the saves: `ended.txt` has the numbers of the matches that are over, `reached.txt` how far each match has come.

**The small files that a player has earned** (missions, record, most waves, both wars, evenings, name and key, own coasts) are written twice, the second one with `.copy` or `-copy` in its name. When the first one is damaged the second takes its place, and the damaged one is kept as `.old`: `game/KeptFile.cs`, `src/Record/RecordBook.cs`, [breaker.md](breaker.md).

There is no path, name or address in a save but the name that the player typed for it.

## The keys that end a match say it before the press

A stranger took the red LEAVE THE MATCH for a loss, and it saves. Now red is only what is really lost, and a small second line says what happens (`PauseScreen`, `Battle.IsLostWithoutSave`):

| Match | Leave | Begin anew |
| --- | --- | --- |
| Alone, a mission, a daily, survival, conquest | usual colour, "Saved by itself" | the same: it is saved first |
| Sharp battle | usual colour, "Saved by itself" | red: that try is thrown away |
| With friends | usual colour, "Saved by itself": the own save is played on alone, and he can come back while the match runs | not there |
| A race at the table, a turning point tried once more | red, "This match is not saved" | red |
| Less than ten seconds old and without an order, only watched, or lost already | usual colour, no line: there is nothing to save | usual colour |
