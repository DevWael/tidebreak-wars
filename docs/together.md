# Matches together

Two to eight people, each on his own computer, against each other or side by side against computers. No account and no server of ours.

## How it works

- **Every computer plays the whole match.** Only orders travel. The rules use whole numbers only, so the same orders bring the same match on every machine.
- **Computer players think on every machine.** It costs no letters, and nobody has to trust the host with them. The rules know no floating point numbers, and a fingerprint every 5 seconds proves it.
- **A referee gives out the turns.** He sits in the program of the host (`src/Together/Referee.cs`), collects the orders of all and puts them into numbered turns, one for each tick. A tick is played when its turn is there. He knows nothing of the match itself. The host talks to him in the same way as everybody else.
- **An order feels at once:** sound, mark, line and answer come with the click. The deed follows when the order comes back in a turn. How many turns a computer keeps in hand follows from how unevenly they arrive, and changes slowly. The host waits as long as the others, so that he has no quicker hands.
- **Speed and pause are for all.** Everybody may change them. The flag of who paused is shown, and everybody may go on.

| File | What is in it |
| --- | --- |
| `src/Together/Carrier.cs` | Letters over UDP, and the bad network of the tests |
| `src/Together/Link.cs` | Makes a sure way out of letters that come late, twice, in the wrong order or never |
| `src/Together/Words.cs` | All messages, with a limit for every number and length |
| `src/Together/Referee.cs` | The table, the turns, who is away, who comes back |
| `src/Together/Session.cs` | What the game talks to, and how a new host is found |
| `src/Rules/Match.Together.cs` | A computer takes over an army, and gives it back |
| `game/Battle.Together.cs`, `game/Main.Together.cs` | Turns and orders in the battle, loading, leaving, one more match |
| `game/FriendsPanel.cs` | Flags: who plays, who is awaited, who has paused |
| `src/TogetherTest` | Whole matches without a window |

## When something goes wrong

| What | What happens |
| --- | --- |
| Somebody is silent for 1.5 s | The match waits and shows his flag. When he is heard again it goes on by itself |
| He is away for 10 s more, or he leaves | A computer (Hard, without the help that a level gets) leads his army. The match goes on |
| He comes back | From a short break: the missing turns. In a new program: the state as in a save, then the missing turns, played quickly. When he is up to date the army is his again. A key in his settings says who he is |
| A slow computer | The match gets slower by degrees, and nobody sees a jump. Its person has a small sign |
| His program answers, but his match stands still for 10 s | As if he were away: a computer plays until he has caught up |
| The host leaves | The person with the lowest number goes on as the host. All know who that is, and where he is. An order that was on its way is said again |
| The host is silent | The same after 13 s. Longer than he waits for others: else a short break would make two matches out of one |
| Nobody else can be found | He plays on alone, with computers in place of the others |
| Two computers do not agree | Both keep their state of the same tick. The one of the host counts. The other loads it, everybody waits for him, and `together-report.txt` in the user data folder says in which field they differed |

After the match "Again" brings all who are still there back to the table. The match counts in no record and wins no medal. Everybody has the replay, the film and his own saves. A save is played on alone: computers lead the armies of the others.

## Safe

- The door is open only while a match is.
- Whatever comes in is read with limits (`Unpacking`). No type and no file is ever taken from it. The state of a match comes only from the host and is read by the same reader that opens damaged saves.
- The referee writes the number of the sender into every order. The rules check each order as they always do; a test gives them thousands of wild ones.
- Each side draws a number of 64 bits for a link, and letters without it are not heard.
- Two games play together only when their rules are the same: a number made from the code and the data of the rules (`Pack.Rules`).
- The addresses of the players are known to the players of the same match, because one of them may have to become the host.

## Decisions

- **UDP and not TCP.** A lost letter must not hold up the ones behind it, and the next one brings its orders again anyway.
- **The computer that stands in plays Hard**, but its army keeps the values of a person.
- **Without bases** (a race for vents), survival, missions and the conquest are not played together in the first version.
- **No chat**, only the marks for allies.

## To try it

    dotnet build -c Release src/TogetherTest
    src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest village --people=4 --matches=10 --weather=40,30,30,20
    tools/together.sh FOLDER            # two windows of the game play one match, with pictures

`--story="3000:cut=1;3100:mend=1;5000:leave=0"` makes things go wrong at a tick: cut, mend, leave, crash, back, cheat, pause, slow, freeze, thaw.
