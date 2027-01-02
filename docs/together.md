# Matches together

Two to eight people, each on his own computer, against each other, side by side against computers, up to four together against the waves of [survival](survival.md#with-friends) or [the walking island](walking-island.md), or two in a [mission](missions-together.md). No account and no server of ours.

## Play with a friend

**In the same house**

1. Both have the same version of the game and are in the same network.
2. You: **PLAY TOGETHER**, then **OPEN A MATCH**. Choose the coast.
3. Your friend: **PLAY TOGETHER**. Your match stands in the list. **JOIN**, choose a country, **READY**.
4. You: **START**.

Is the list empty? Your friend types the code that stands at the foot of your table.

**What the Mac asks**

- *Find devices on your local network?* **Allow**, on both computers. Refused by mistake: System Settings, Privacy & Security, Local Network, switch Tidebreak Wars on, start the game again.
- *Accept incoming network connections?* Only when the firewall of the Mac is on. **Allow**.

**A friend elsewhere:** the same code, and nothing else. [far-friends.md](far-friends.md) has the steps, what to do when it fails, and how it works. When you leave in the middle your friends play on, far away too.

None of this has been tried on real computers yet: the words of the Mac are from its usual questions.

## How it works

- **Every computer plays the whole match.** Only orders travel. The rules use whole numbers only, so the same orders bring the same match on every machine.
- **Computer players think on every machine.** It costs no letters, and nobody has to trust the host with them. The rules know no floating point numbers, and a fingerprint every 5 seconds proves it.
- **A referee gives out the turns.** He sits in the program of the host (`src/Together/Referee.cs`), collects the orders of all and puts them into numbered turns, one for each tick. A tick is played when its turn is there. He knows nothing of the match itself. The host talks to him in the same way as everybody else.
- **An order feels at once:** sound, mark, line and answer come with the click. The deed follows when the order comes back in a turn. How many turns a computer keeps in hand follows from how unevenly they arrive, and changes slowly.
- **Nobody has quicker hands.** Every order says which tick its person saw when he gave it. The referee lets it wait until the time is over that the one with the longest way needs too, but never more than 300 ms. Before this, two equal computers played on a bad network and the host won every time.
- **Speed and pause are for all.** Everybody may change them. The flag of who paused is shown, and everybody may go on.

| File | What is in it |
| --- | --- |
| `src/Together/Carrier.cs` | Letters over UDP, and the bad network of the tests |
| `src/Together/Link.cs` | Makes a sure way out of letters that come late, twice, in the wrong order or never |
| `src/Together/Words.cs` | All messages, with a limit for every number and length |
| `src/Together/Referee.cs` | The table, the turns, who is away, who comes back |
| `src/Together/Session.cs` | What the game talks to, and how a new host is found |
| `src/Together/HouseCall.cs` | Finds the matches in the house |
| `src/Together/Far/` | Friends in other houses: the code, the phone book, the ways, the locks. [far-friends.md](far-friends.md). Open matches: [open-matches.md](open-matches.md) |
| `game/TogetherScreen*.cs`, `game/Main.Together.Door.cs` | The door and the table |
| `src/Rules/Match.Together.cs` | A computer takes over an army, and gives it back |
| `game/Battle.Together.cs`, `game/Main.Together.cs` | Turns and orders in the battle, loading, leaving, one more match |
| `game/FriendsPanel.cs` | Flags: who plays, who is awaited, who has paused |
| `src/TogetherTest` | Whole matches without a window |

## The door

- **PLAY TOGETHER** on the first screen shows the matches in the house, a field for the own name and one for a code. An address in the house or in a private network can be typed there too.
- Who looks for a match calls once a second over UDP 47815: to the whole network, to each network card and to this computer. Only a program with an open or running match listens. It answers only addresses of the house, at most 40 times a second.
- The answer holds the host's name, the map, the places, the rules number and whether the match runs. A match that is silent for 3.5 s leaves the list.
- The match itself uses UDP 47816, or one of the next seven when that is taken. At the foot of the table stands its code, and who may join: everybody near by, only with the code, or [everybody](open-matches.md). Only with the code, the table stands in no list, and everybody new knocks.
- Name and key are in `user://together.cfg`. The key is never shown. It is how a person gets his own army back.
- The host chooses the map, the rules, the places and the computers. A guest chooses his country, colour, team and start place, and presses READY. A change of the map or the rules takes READY back. Beside START stands what is still missing. On a coast that the game draws every computer draws it for itself, and nobody can start before all have the same: docs/new-coast.md. A coast that the host has drawn goes the same way. Its drawing comes once as a message of its own, and the table only names it: docs/own-coast.md.

## When something goes wrong

| What | What happens |
| --- | --- |
| Somebody is silent for 1.5 s | The match waits and shows his flag. When he is heard again it goes on by itself |
| He is away for 10 s more, or he leaves | A computer (Hard, without the help that a level gets) leads his army. The match goes on |
| His program dies while the world is still built | The others wait for 20 s, then a computer plays for him |
| He gives up | Only against other persons, in the menu, after one question. Between two the other one has won at once and gets the cup. While a friend of his side still plays a computer leads his army on and he looks on, also after he was away. When the last person of a side gives up the side is beaten: its computers do not go on for nobody (`Match.GiveUp.cs`) |
| He comes back | From a short break: the missing turns. In a new program: the state as in a save, then the missing turns, played quickly. When he is up to date the army is his again. A key in his settings says who he is |
| A slow computer | The referee measures how old the turn is that it plays, and finds the speed that it can do. All clocks run at that speed, so nobody sees a jump, and its person gives orders into the present. When it gets quicker the match does too. A picture that hangs once slows nobody down: how quickly he plays what he missed tells how quick his computer is |
| His program answers, but his match stands still for 20 s, less than a tick in a second | As if he were away: a computer plays until he has caught up |
| The host leaves | The person with the lowest number goes on as the host. All know who that is, and where he is. An order that was on its way is said again, once. This also works while the others still build the world |
| The host is silent | The same after 13 s. Longer than he waits for others: else a short break would make two matches out of one |
| The host leaves the table between two matches | The person with the next chair is the host at once, and the table stands as it was. Before the first match the table closes |
| Somebody comes while the match runs | He watches, through the eyes of one side, and can ask for the army of a computer: [evening.md](evening.md). The match never waits for him |
| Nobody else can be found | He plays on alone, with computers in place of the others, at once and without another wait |
| After a long break the others can be reached again | The host of each half asks every 1.5 s where the lost ones were. The half with fewer persons sees IS BACK with a key that leads to the others (`Session.Reunion.cs`) |
| He wants to save | He can. In the middle of the match no other one can be loaded: it would take him away from all others |
| Two persons have the same name | The second becomes "Player 2". A key, not the name, says who somebody is. Each keeps his crest: [own-name.md](own-name.md) |
| Two computers do not agree | Both keep their state of the same tick. The one of the host counts. The other loads it, everybody waits for him, and `together-report.txt` in the user data folder says in which field they differed |

While others still load, the short way in over the coast is flown, and it is cut when all are there. After the last tick everybody sees the end of the match, then his result: docs/first-last.md.

After the match "To the table" brings back whoever presses it, and nobody else: [evening.md](evening.md). The match counts in no record and wins no medal. Only the most waves survived together are kept, in a file of their own. Everybody has the replay, the film and his own saves. A save can be gone on with together, or alone: then computers lead the armies of the others.

## Going on with a saved match together

In Your matches the large key of such a save is **PLAY TOGETHER**, and beside it stands Play alone. The names of the friends are there. The newest one also stands at the top of the page PLAY TOGETHER, where a friend who comes back looks first.

- **Whoever opens it is the host,** also when he was a guest. The match stands still at the moment of the save, and no computer touches the army of a friend meanwhile (`Referee.Rests`). Any friend finds it under PLAY TOGETHER with COME BACK, takes his old army, and gets the state as everybody does who was away. Somebody presses play, and it goes on.
- **A friend is missing:** press play all the same. A computer leads his army until he comes.
- **Both have a save and both press:** the second one looks for 1.5 seconds and goes to the first, whose moment counts. When they press within the same 1.5 seconds each opens his own. Then one of them goes back and presses again.
- **Somebody else** can watch, and may ask for the army that nobody leads, as in every match. Who is who is known by the print of the key of his computer, never by the name.
- **Another version:** the save cannot be opened, as every other save. A friend with another version is not let in, and it says so.
- **A battle of the war together** is not gone on with. The war is, and this round is played again from the map: [war-together.md](war-together.md). Its save can be played alone and counts for nothing.
- **How it is made** (`Session.Saved.cs`): as if the host had been lost and this computer had become the new one. Everything behind that was there already. The persons stand in the head of the save (`SaveHead.Friends`).

**Two in one house who have both opened a match** would wait for each other for ever. Whoever is alone at his table looks for others too, and when somebody has a match open his large key becomes JOIN. When both are alone only one of them gets it (`TogetherScreen.LookBeside`). As long as the first one waits for somebody START rests, also with computers at the table. Whoever wants no friend closes the chair.

**Friends on one side help each other up** (`Match.Friends.cs`), as in survival: money and units with one key in the row of the friend, and a base vehicle for whoever has lost the last base. He plays on as long as a friend of his can still give him one. The match knows it by `MatchSetup.Shared`, set at the start when two persons are on one side, so every other match and every old replay stays as it was.

**The menu** of a match together stops nothing: its clock of the sea runs on, and Pause in it stops the match for all.

**The next table** of friends who played side by side against computers has as many of them again, as strong (`TableKept.cs`, `user://together-table.cfg`).

**More money for the weaker friend.** The host presses on a person: 25, 50 or 100 percent more income (`PlayerSetup.Extra`). It stands beside the name for all. **A computer added to two who fight each other** goes to the friend of the host.

**Colours.** Whoever has not chosen one gets mint or green beside a friend, and red when the two are enemies.

## Safe

- The door is open only while a match is.
- Whatever comes in is read with limits (`Unpacking`). No type and no file is ever taken from it. The state of a match comes only from the host and is read by the same reader that opens damaged saves.
- The referee writes the number of the sender into every order. The rules check each order as they always do; a test gives them thousands of wild ones.
- Each side draws a number of 64 bits for a link, and letters without it are not heard.
- Two games play together only when their rules are the same: a number made from the code and the data of the rules, the coasts, the saves and the matches together (`Pack.Rules`).
- Whoever knocks and says nothing, or sends more than he may, is forgotten after a few seconds. He cannot fill the memory and cannot close the door for others.
- **What others can see:** the players of one match know each other's internet address, because they talk directly. The phone book of the torrents sees that somebody at an address looks for a name, and not what it is. While no chair is open for a person nobody outside is asked.
- Every letter of a table with a code is locked. The code is short, so it only finds the table: whoever is new knocks, and the host lets him in or not. **What a stranger who tries codes can still learn:** that a match is open, the name of its host and the internet address of the host. [far-friends.md](far-friends.md#safe).

## Decisions

- **UDP and not TCP.** A lost letter must not hold up the ones behind it, and the next one brings its orders again anyway.
- **The computer that stands in plays Hard**, but its army keeps the values of a person.
- **Survival** is one of the kinds of match in the head. The waves have no chair: their level and country are in `Table.Waves`. With one person and computers it is the mode for one person, and with two and more it is `MatchSetup.Shared`.
- **Missions** for two stand in the head beside the other kinds of match. The mission travels as its name, with its level and who is whom (`Table.Story`); both have the file. Nobody chooses a country, a colour or a place there: they belong to the story.
- **King of the harbour, races for vents and tournaments** are played together too, and the war for the coast: [evening.md](evening.md), [war-together.md](war-together.md).
- **No chat**, only the marks for allies.

## To try it

    dotnet build -c Release src/TogetherTest
    src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest village --people=4 --matches=10 --weather=40,30,30,20
    tools/together.sh FOLDER            # two windows of the game play one match, with pictures
    tools/friends.py build; tools/friends.py start   # the finished game twice, on two computers of their own: docs/two-friends.md
    tools/two.py start                  # two windows for two players who see only pictures: tools/hand.py twice, docs/fourth-stranger.md

`--story="3000:cut=1;3100:mend=1;5000:leave=0"` makes things go wrong at a tick: cut, mend, leave, crash, back, cheat, pause, slow, freeze, thaw, crawl (a tick takes 70 ms), loads (needs 4 s to build the world). The tick -2 is the moment when all build the world.

`--waves=Medium` lets all play survival together, and with `--hurry` everybody is always ready. `tools/together.sh FOLDER --waves=Medium --plan` shows it in two windows.

`--people=2 --mission=nine4two --level=Hard` plays a mission for two, and with `--turned` the host is the friend of the story. `tools/together.sh FOLDER 1600x900 --mission=nine4two --robots` shows it, and `--looks=860/690/110,…` says where each picture is taken.

## Measured

| What | Result |
| --- | --- |
| Whole matches that agree to the end | 50 of 50 and, with newer rules, giants, much weather and night, 54 of 54: 2 to 5 players on five maps, all on a bad network and at 8 times the speed. 17 of the 104 were stopped after 45 minutes of the match without a winner, and agreed until then |
| Letters at normal speed, 3 people | guest 0.7 to 0.8 KB a second, host 1.4 KB in a house, 2.5 KB on a bad network |
| From an order to its deed, normal speed | 100 ms in a house; about 240 ms for everybody at 30 to 55 ms one way; 300 to 420 ms at 80 to 140 ms with 5 % lost |
| Standing still for want of turns, 6 minutes | 0.01 s in a house, 0.1 s at 30 to 55 ms, 0.25 s at 80 to 140 ms |
| One computer that can do only 71 % of normal speed, 4 people | the match runs at about that speed; the others stand still for 0.4 s in 3 minutes; his orders take 0.6 s, those of the others 0.4 s |
| Standing still in a long match, four people, survival on Medium, 40 ms one way with up to 30 ms more and 3 % lost | normal speed: 0.14 s in the first hour (17 waves). 4 times: 0.2 to 0.4 s in 31 minutes. 16 times: 35 s in 8 minutes, only the guests |

**Why at 16 times:** a guest keeps at most 12 turns in hand. At normal speed they last 0.6 s, at 16 times only 37 ms, about as long as a letter may be late there. Tried for the first 50 minutes of that match: with at most 48 turns a guest stood still for 0.9 s instead of 7 s, but orders took 0.27 s instead of about 0.18 s. On an even network it was 0.1 s. It stays at 12: the match agrees all the same, and 16 times is for skipping quiet time. 8 times was not measured for this.

## Not proven

- Two real computers, a real wireless network and a Mac. All tests ran on one machine, with a bad network made by the program. macOS asks once whether the game may talk to the house.
- A controller moves through the screens and types a code on a pad of digits, but cannot type a name.
