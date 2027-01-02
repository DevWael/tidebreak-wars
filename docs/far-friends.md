# Friends anywhere, with a code

Friends play together over the internet with six digits: no account, no server of ours, no word about routers. Some may sit in one house and others far away, in the same match. The task: [next/far-friends.md](next/far-friends.md).

![The code at the table, and who may join](../design/shots/far-table.jpg)

## For the player

1. **OPEN A MATCH.** At the foot of the table stands a code like `772 234`. Say it on the telephone, or press it: then it is copied.
2. Your friend presses **PLAY TOGETHER** and types it. The sixth digit goes to the table. **PASTE** finds the code inside a longer message too.
3. At your table stands who knocks: **LET IN** or **NO**. Whom you have let in once comes in by himself from then on. At his table you knock once too.

![Somebody knocks](../design/shots/far-knock.jpg)

- **The code is easy to keep:** each group of three has a pair (772, 288), a mirror (474), three alike (555) or a run (234, 876). A group without one is a typing mistake, and the page says so at once. Digits of other scripts are taken too.
- **The same code all evening.** The pin keeps it for the next evenings, the round arrow draws another one.
- **Who may join:** *everybody near me* puts the match into the list of the house, and nobody from there has to knock. *Only with the code* puts it into no list, and everybody new knocks. One press changes it, and it stays. *Everybody* is the third choice: [open-matches.md](open-matches.md).
- **A friend from before** stands in the list of PLAY TOGETHER. One press goes to his table, without digits.
- **Copy and paste:** Cmd+C or Ctrl+C and Cmd+V or Ctrl+V do the same anywhere on the page, and the upper button of a controller. With a controller JOIN opens a pad of digits. The clipboard is read only when somebody asks for it.
- **Two tables with one code** are possible: the friend sees both hosts and chooses.
- **While the match runs** the code stands in the menu of the pause. Who comes late chooses the army of a computer, and sees nothing of the battle before that. Who gives it back can take another one of the same side only.
- **At most three knocks** are shown, small and at the edge, with one soft sound. A no holds until the game is closed, for the game and for the internet address of that person. After five times no the table takes only known friends, until the host presses that key again.

![Who comes late chooses an army](../design/shots/far-armies.jpg)

## To try it: the owner and a friend in another house

Both have the same version and are in their own network, no cable, no VPN.

0. Both, the day before: `tools/far_check.sh`, one command, less than a minute. It says whether this network finds friends far away.
1. You: PLAY TOGETHER, OPEN A MATCH, say the code.
2. Friend: PLAY TOGETHER, type it. Within 20 seconds his name should stand at your table. LET IN. Write down how long it took.
3. READY, START. Play ten minutes. Do orders feel at once? Does the match stand still?
4. You leave in the middle (menu, Leave the match). Your friend should play on within a few seconds.
5. You: PLAY TOGETHER. The code stands in the field. JOIN, and your friend lets you in. You should get your army back.
6. The other way round: your friend opens a match, you come.
7. If one of the two uses his telephone as the network, try that too: it is the hardest case.

**If something fails** both send the file `together.txt`. It lies beside the saves: on a Mac in `~/Library/Application Support/Godot/app_userdata/Tidebreak Wars/`, on Windows in `%APPDATA%\Godot\app_userdata\Tidebreak Wars\`. It is written when a table is left, when nobody was found and when the match begins. It names the ways that were tried and how quick they were. It has no address in full and no code.

## How they find each other

- **The code** is six digits. There are 296 groups with a rhythm, so 87,616 codes. It only finds a table.
- **From the code to the phone book** go 600,000 rounds of PBKDF2, together with the day in UTC: about a third of a second. Yesterday and tomorrow are looked up too, because clocks are wrong and evenings go on after midnight.
- **Before a new code is shown** the game looks whether somebody else has it, and draws another one then.
- **The phone book is the Mainline DHT** of the torrents (BEP 5, and BEP 32 for IPv6). The host stands there under one name and his guests under another, both made from the code. A name leads back to nothing. `PhoneBook.cs` is a small reader and writer of our own, through the same socket as the match, so what stands there is the door that the router has opened for the match.
- **It asks little:** about 30 to 60 letters to find the place, then one every two seconds while somebody is missing. It says that it only asks (BEP 43), so nobody counts on it. Joining a match out of the list of the house asks nobody outside. It ends when no chair is open, and it runs again when somebody is missing in a match.
- **No locked content in the book (BEP 44).** That would need signatures (Ed25519) that .NET does not have. What stands there is only an address. Whoever tries all codes can find it: see "Safe".
- **Then both call each other,** every quarter of a second at first. A letter that leaves opens the own router for the answer. All ways are tried at once: the house, IPv6, the door that the router opens when it is asked (PCP, NAT-PMP, UPnP), and the address that others see.
- **The quickest way that works is taken,** and a better one later without a stop. When it is silent for a second the next one is taken.
- **Everybody gets a way to everybody.** Who knows two that do not reach each other tells both at the same moment, and both call.
- **Through a friend:** when two have no way of their own their letters go through a third who reaches both. He cannot read them. And when somebody with the code does not get through to the host, the host is asked whether another friend may connect them. Only then all at the table write themselves into the phone book for 25 seconds, because then whoever comes sees their addresses too.

For the match all this is one carrier like every other (`FarCarrier`, an `ICarrier`). Each friend has a name that looks like an address and stays the same, whatever way is taken below it. So the table, the referee, saves and everything else did not have to learn anything new.

| File | What is in it |
| --- | --- |
| `src/Together/Far/TableCode.cs` | The code, and the keys that follow from it |
| `src/Together/Far/FarCarrier.Door.cs`, `FarGuests.cs` | Knocking, who is let in, whom this game knows, the key by which friends know it again |
| `src/Together/Far/FarLock.cs` | The key for every two friends; no letter is heard twice |
| `src/Together/Far/FarCarrier*.cs` | The ways: letters, which way is taken, the house, the notes |
| `src/Together/Far/PhoneBook.cs`, `Ben.cs` | The phone book and its writing |
| `src/Together/Far/HomeDoor.cs` | The router is asked to open a door |
| `src/Together/Session.Far.cs`, `Referee.Far.cs` | When it is looked for somebody; who goes on when the host leaves |
| `game/FarDoor.cs` | What the game keeps: the switch, the codes, the friends, the notes |
| `game/FarBell.cs`, `TogetherScreen.Code.cs`, `ArmyChoice.cs` | The knock, the code at the table and where it is typed, the armies for who comes late |
| `src/TogetherTest/Town.cs`, `BookNode.cs`, `FarPairs.cs` | Imitated routers and a phone book of our own, on a clock of their own |
| `tools/far_check.sh`, `src/TogetherTest/FarCheck.cs` | Does this network find a friend? Asks the real phone book |
| `tools/routers.py` | The same with real programs and the rules of Linux |

## Who meets

Real programs, real sockets, each house in a network of its own with the address rules of Linux (`tools/routers.py meet`). Each pair found each other by the code. The times run from JOIN until both sit at one table, with four pairs at once on four processors. In them are the slow key (about half a second) and a second and a half in which the game waits whether another table has the same code. Everybody was let in by himself here; a host needs a moment for LET IN.

| host \ friend | open | door kept open | usual | provider | another door | upnp | natpmp |
| --- | --- | --- | --- | --- | --- | --- | --- |
| open | 4.5 s | 4.6 s | 4.6 s | 4.7 s | 2.9 s | 3.5 s | 4.1 s |
| door kept open | 3.9 s | 4.1 s | 6.5 s | 7.1 s | 6.5 s | 2.9 s | 2.8 s |
| usual | 5.6 s | 4.8 s | 3.6 s | 5.2 s | – | 5.4 s | 5.1 s |
| provider | 5.1 s | 5.5 s | 4.9 s | 3.1 s | – | 5.0 s | 5.8 s |
| another door | 3.6 s | 4.9 s | – | – | – | 4.5 s | 4.8 s |
| upnp | 2.7 s | 3.2 s | 2.9 s | 3.0 s | 3.1 s | 3.0 s | 2.8 s |
| natpmp | 3.0 s | 2.8 s | 3.4 s | 3.4 s | 2.6 s | 2.7 s | 2.6 s |

**How to read it.** "Usual" is most home routers: only who was called may answer. "Provider" is a usual one behind another one that shares an address among many. "Another door" gives every friend a new door and tells nobody its number: some telephones as a network, some companies. UPnP and NAT-PMP are such a router that opens a door when it is asked. Only "another door" fails, against a usual one, a provider and its own kind. A third friend who reaches both mends it.

The imitated town (`TogetherTest routers`) has more kinds. There routers that count their doors meet the usual ones too, because the next numbers are called as well. IPv6 on both sides mends every pair.

## When no way works

Within 20 seconds the page says **Nobody is at this table**. When the host stands in the phone book and does not answer it is 45 seconds, because his game may just ask him whether a friend can help: **No answer. If the table is open, try a phone as the network, or UPnP in the router**. The phone book keeps an entry for about half an hour, so the second one also comes when the host has just left. Without an answer from the phone book the host reads **No internet: only friends near you**.

**An open question: a server of ours that passes letters on.** It would mend the last pairs. A match takes about 2 KB a second for each guest, up to 6 KB/s for the host: 20 MB an hour. The smallest rented computer (about 5 euros a month, 20 TB) carries a thousand matches at once. But somebody has to keep it alive, guard it against misuse and answer for it, and the game would hang on it. The letters are locked, so it could read nothing. Nothing of it is built.

## Safe

The door is open to the whole internet, so every letter is suspicious. And the code is no secret: a stranger can try all 87,616.

**What it costs to try them all.** One code costs a third of a second on one processor core, so all of them about eight hours, or roughly a minute on one large graphics card. They have to be worked out anew each day. Then every one has to be looked up in the phone book. So count on it: whoever wants to can find out that a table is open.

**So the code protects nothing. The host does, by letting somebody in.** Before that a stranger learns:

- that a match is open, and the name of its host,
- the internet address of the host,
- the lasting key of the host's game, by which it is the same one tomorrow.

- the internet addresses of those who look for this table with the code: they stand in the phone book for about half an hour, like the host.

He does not learn from the game: the coast, who sits there, their names, the addresses inside the house. Who sits at a table is silent for strangers, and the others do not hear of him either.

- **Who somebody is:** each game draws a pair of keys once (ECDSA on P-256) and keeps it. For each table there is a fresh pair besides (ECDH on P-256). With the lasting key each signs both fresh ones. So nobody can come in the name of a friend, and nobody can stand in the middle between two who know each other. When the host has a known name and another key, the page says so and waits for a press, before the guest has said who he is.
- **The first time counts,** as with SSH: whom the host lets in is remembered. When a known name comes with another key, the knock says so.
- **Every letter is locked** with AES-GCM, with a key that only these two have. Who records everything and learns the code later cannot read it. No letter counts twice.
- **No** holds for that key and for that internet address, so also for others in the same house, but never for somebody who is known. Who wants to can take another key and another address: then he knocks again, and after five times no the door is shut for all new ones.
- **Strangers have twelve places** at a door and three from one address. Nobody who sits at the table goes for them, and a known friend gets a place also when all are taken.
- **Somebody sent away** is forgotten by all at the table, so the next host does not let him in either. The secret that leads friends to this host without a code is drawn anew. Those at the table get the new one at once, others when they come the next time with a code.
- **No answer is longer than its question,** and an address that has not answered itself gets at most six in a second. So nobody can use a player against somebody else.
- **No memory for strangers.** Somebody is known only after the third letter, which shows that he reads what is sent to his address.
- **The phone book is not believed.** Only answers to own questions are read, from whom was asked. What one of them says alone about my own address does not count. Each of them can name six addresses at most. For a router that counts its doors twelve more are called, for one address at a time. An address that is named gets about 37 letters of 130 bytes in 25 seconds, then one every three seconds while it is still named; never one in the own house or below port 1024. All addresses together get at most 90 letters a second.
- **A stranger sends nobody anywhere:** what he tells about addresses is not heard. **A friend can send nobody far:** at most 40 new addresses a minute count, and those of a house only when this computer is in that house.
- **The router** is the only one in the house that is asked for a door, and it is closed again when the table is left.

**What is left to a liar at the first meeting.** Two who meet for the first time have nothing but the code. Whoever tries all codes can write himself into the phone book as a host too, with the same name. Then the guest sees two tables with that name, or only the false one when the right host is not reached. He could pass the guest's name on to the right host and sit between the two. The guest's game remembers a host only as somebody it has met, so he still has to knock there. From the second time on the key gives him away. Against the first time helps what friends do anyway: to talk to each other while one knocks.

"In the house" means at the same cable or radio as this computer: neighbours at the same provider are not meant.

**What stays open.**

- **Who sits at the table is trusted.** Every computer knows the whole match, so a friend with a changed program can see through the fog. The host learns the number by which a guest gets his chair back.
- **Who sits at the table can lie to the others about who somebody is** until that one has shown it himself.
- **A friend from before** who was never sent away can find out on which evenings the host has a table.

**What others can see.** Friends see each other's internet address: without it they could not call. The phone book sees that somebody at an address looks for a name, but not that it is this game's match, with whom, or what is said. Somebody on the way sees that two addresses send each other locked letters.

## Decisions

- **A table with an open chair stands in the phone book at once,** also on "Everybody near me", because a friend with the code can knock. Whoever wants nobody from outside closes the chairs: then nobody outside is asked.
- **The phone book stays open while a match runs** as long as somebody is missing or a computer leads an army that a late friend could take. Else it is closed.
- **In the house all still have to agree** when somebody who only walked in asks for an army. Whom the host has let in at the door takes one with one press.
- **Open matches for strangers** have a door of their own, without a code and without a knock. What was not safe enough for them, also in the files above, was repaired then: [open-matches.md](open-matches.md#was-the-door-safe).
- **The host leaves:** the one goes on who reaches the most of the others himself, and among those the one with the lowest number. The order is told beforehand.
- **A saved match** keeps the code of its table when somebody far away was there. Each opens his own save, or types the code. When two have opened it at the same moment the smaller side is told and can go over with one key.
- **An address can still be typed:** in the house or in a private network (VPN). The computer there is asked for its code. The address stands under the mouse at the code.

## Measured

- **50 matches from many houses** (`TogetherTest village --homes`): two to five friends, each house behind a router of its own, 150 ms each way and 25 ms more between the towns, 3 % of the letters lost, on four coasts at eight times the speed, until somebody won or for 20 to 45 minutes of play. All 50 ended the same on every computer, and every replay came out the same.
- **Two in one house and two outside,** as real programs behind the rules of Linux (`tools/routers.py mix`): the host goes in the middle, somebody outside dies and comes back, another group in the same house sees nothing. All had the same match.
- **Nonsense at an open table** (`TogetherTest nonsense`): 30 minutes, and 35 more in a run that was cut off by a restart of the machine: more than 20 million random, damaged and repeated letters, and 1.3 million with the right lock from four strangers who know the code and lie. Both players kept their places. One look took 0.14 to 0.24 ms on average and 22 ms at most, the memory stayed at 2.4 MB.
- **What it costs** with three people over two routers, 75 ms with 20 ms of wobble, 3 % lost, at the usual speed: 6.2 KB a second for the host and 2.3 for each guest, about twice as much as in the house without locks. An order is done after 0.30 to 0.36 s, as in the house in the same weather. The match stood still for less than 0.25 s in all. This was measured before the knock was built, which adds nothing once somebody sits at the table.

## Not proven

- **The public phone book.** This machine lets no letters of this kind out: three of its first computers were asked once and none answered. All tests used a phone book of our own that follows the same papers. Whether the real one answers as quickly, and whether the names of the first computers are still right, nobody has seen.
- **Real routers.** The rules of Linux are those of many of them, but not of all. The three ways of asking a router were only tried with one of our own.
- Two real houses, a real Mac and its questions about the network, a telephone as the network, IPv6 on a real line.
