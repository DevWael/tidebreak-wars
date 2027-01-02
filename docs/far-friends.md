# Friends anywhere, with a code

Friends play together over the internet with a short code: no account, no server of ours, no word about routers. Some may sit in one house and others far away, in the same match. The task: [next/far-friends.md](next/far-friends.md).

![The code at the table, and who may join](../design/shots/far-table.jpg)

## For the player

1. **OPEN A MATCH.** At the foot of the table stands a code like `KXQ7-M4TR-9WBG`. One press copies it.
2. Send it to your friends.
3. They press **PLAY TOGETHER**, paste or type it, **JOIN**.

Beside the code stands who may join. One press changes it, and it stays for the next time.

- **Everybody near me:** the match stands in the list of the house, and whoever has the code can come too.
- **Only with the code:** it stands in no list. Two groups in one house do not see each other.

![A controller spells the code](../design/shots/far-letters.jpg)

With a controller JOIN opens the letters. Who fell out of a match finds the last code still in the field, for 20 hours.

## To try it: the owner and a friend in another house

Both have the same version and are in their own network, no cable, no VPN.

1. You: PLAY TOGETHER, OPEN A MATCH, press the code, send it.
2. Friend: PLAY TOGETHER, paste, JOIN. He should sit at your table within 20 seconds. Write down how long it took.
3. READY, START. Play ten minutes. Do orders feel at once? Does the match stand still?
4. You leave in the middle (menu, Leave the match). Your friend should play on within a few seconds.
5. You: PLAY TOGETHER. The code stands in the field. JOIN. You should get your army back.
6. The other way round: your friend opens a match, you come.
7. If one of the two uses his telephone as the network, try that too: it is the hardest case.

**If something fails** both send the file `together.txt`. It lies beside the saves: on a Mac in `~/Library/Application Support/Godot/app_userdata/Tidebreak Wars/`, on Windows in `%APPDATA%\Godot\app_userdata\Tidebreak Wars\`. It is written when a table is left, when nobody was found and when the match begins. It names the ways that were tried and how quick they were. It has no address in full and no code.

## How they find each other

- **The code** has twelve letters from 32 (no 0 and O, no 1 and I). Eleven are chance: 55 bits. The twelfth shows at once that one was typed wrong. From the code 600,000 rounds of PBKDF2 make the keys, about a third of a second beside the game, so trying out codes is hopeless.
- **The phone book is the Mainline DHT** of the torrents (BEP 5, and BEP 32 for IPv6). The host stands there under one name and his guests under another, both made from the code. A name leads back to nothing. `PhoneBook.cs` is a small reader and writer of our own, through the same socket as the match, so what stands there is the door that the router has opened for the match.
- **It asks little:** about 30 to 60 letters to find the place, then one every two seconds while somebody is missing. It says that it only asks (BEP 43), so nobody counts on it. Joining a match out of the list of the house asks nobody outside. It ends when no chair is open, and it runs again when somebody is missing in a match.
- **No locked content in the book (BEP 44).** That would need signatures (Ed25519) that .NET does not have. What stands there is only an address under a name of 160 bits that nobody can guess, so there is nothing to lock.
- **Then both call each other,** every quarter of a second at first. A letter that leaves opens the own router for the answer. All ways are tried at once: the house, IPv6, the door that the router opens when it is asked (PCP, NAT-PMP, UPnP), and the address that others see.
- **The quickest way that works is taken,** and a better one later without a stop. When it is silent for a second the next one is taken.
- **Everybody gets a way to everybody.** Who knows two that do not reach each other tells both at the same moment, and both call.
- **Through a friend:** when two have no way of their own their letters go through a third who reaches both. He cannot read them. And when the host cannot reach a guest all at the table write themselves into the phone book for 25 seconds: perhaps one of them can.

For the match all this is one carrier like every other (`FarCarrier`, an `ICarrier`). Each friend has a name that looks like an address and stays the same, whatever way is taken below it. So the table, the referee, saves and everything else did not have to learn anything new.

| File | What is in it |
| --- | --- |
| `src/Together/Far/TableCode.cs` | The code, and the keys that follow from it |
| `src/Together/Far/FarLock.cs` | The key for every two friends; no letter is heard twice |
| `src/Together/Far/FarCarrier*.cs` | The ways: letters, which way is taken, the house, the notes |
| `src/Together/Far/PhoneBook.cs`, `Ben.cs` | The phone book and its writing |
| `src/Together/Far/HomeDoor.cs` | The router is asked to open a door |
| `src/Together/Session.Far.cs`, `Referee.Far.cs` | When it is looked for somebody; who goes on when the host leaves |
| `game/FarDoor.cs` | What the game keeps: the switch, the last code, the notes |
| `src/TogetherTest/Town.cs`, `BookNode.cs`, `FarPairs.cs` | Imitated routers and a phone book of our own, on a clock of their own |
| `tools/routers.py` | The same with real programs and the rules of Linux |

## Who meets

Real programs, real sockets, each house in a network of its own with the address rules of Linux (`tools/routers.py meet`). Each pair found each other by the code. The times are those of twelve pairs at once on four processors; two alone need about 1 s.

ROUTERS

**How to read it.** "Usual" is most home routers: only who was called may answer. "Provider" is a usual one behind another one that shares an address among many. "Another door" gives every friend a new door and tells nobody its number: some telephones as a network, some companies. UPnP and NAT-PMP are such a router that opens a door when it is asked. Only "another door" fails, against a usual one, a provider and its own kind. A third friend who reaches both mends it.

The imitated town (`TogetherTest routers`) has more kinds. There routers that count their doors meet the usual ones too, because the next numbers are called as well. IPv6 on both sides mends every pair.

## When no way works

Within 20 seconds the page says **Nobody is at this table**, or **No way to this table. Let another friend open it, or use a VPN**. Without an answer from the phone book the host reads **No internet: only friends near you**.

**An open question: a server of ours that passes letters on.** It would mend the last pairs. A match takes about 2 KB a second for each guest, up to 6 KB/s for the host: 20 MB an hour. The smallest rented computer (about 5 euros a month, 20 TB) carries a thousand matches at once. But somebody has to keep it alive, guard it against misuse and answer for it, and the game would hang on it. The letters are locked, so it could read nothing. Nothing of it is built.

## Safe

The door is open to the whole internet, so every letter is suspicious. A fresh judge read the code as somebody who wants to break in and found 15 things; all but the two named under "What stays open" are repaired.

- **Who does not have the code hears nothing** from outside. Every letter is locked with AES-GCM. The first ones with a key made from the code, all others with a key for these two (ECDH on P-256, drawn anew for each table). Who learns the code later cannot read what was said before.
- **No answer is longer than its question,** and each address gets at most six in a second. So nobody can use a player against somebody else.
- **No memory for strangers.** Somebody is known only after the third letter, which shows that he reads what is sent to his address. A recorded knock that is sent again gets one short answer and leaves nothing behind.
- **Sent again does nothing:** each letter between two friends has a number that counts once.
- **The phone book is not believed.** Only answers to own questions are read, from whom was asked. What one of them says alone about my own address does not count. Each of them can name six addresses at most. An address that is named gets about 37 letters of 130 bytes in 25 seconds, then one every three seconds while it is still named; never one in the own house or below port 1024. All addresses together get at most 90 letters a second.
- **A friend can send nobody far:** at most 40 new addresses a minute count, and those of a house only when this computer is in that house.
- **The router** is the only one in the house that is asked for a door, and it is closed again when the table is left.

**The switch.** On "Everybody near me" the host tells the code to whoever in the house presses JOIN. "In the house" means at the same cable or radio as this computer: neighbours at the same provider are not meant. Switched to "Only with the code" before anybody sits there, the table draws a new code when the old one was told to somebody. When friends sit there already the code stays.

**What stays open.**

- **Who has the code is trusted.** A friend with a changed program can pretend to be the host and so learn the number by which another friend is known, and take his chair later. Nobody can do it from outside.
- **Somebody sent away** can come again with a changed program, as long as he has the code. A new table has a new one.

**What others can see.** Friends see each other's internet address: without it they could not call. The phone book sees that somebody at an address looks for a name, but not that it is this game's match, with whom, or what is said. Somebody on the way sees that two addresses send each other locked letters.

## Decisions

- **A table with an open chair stands in the phone book at once,** also on "Everybody near me", because whoever has the code can come. Whoever wants nobody from outside closes the chairs: then nobody outside is asked.
- **The phone book is closed while a match runs and nobody is missing.** So somebody from outside who only wants to watch has to come before the start, or the host's router has opened a door (UPnP). A friend who was in the match and left is missed, and finds back.
- **The host leaves:** the one goes on who reaches the most of the others himself, and among those the one with the lowest number. The order is told beforehand.
- **A saved match** keeps the code of its table when somebody far away was there. Each opens his own save, or types the code. When two have opened it at the same moment the smaller side is told and can go over with one key.
- **An address can still be typed:** in the house or in a private network (VPN). The computer there is asked for its code. The address stands under the mouse at the code.

## Measured

MEASURED

## Not proven

- **The public phone book.** This machine lets no letters of this kind out: three of its first computers were asked once and none answered. All tests used a phone book of our own that follows the same papers. Whether the real one answers as quickly, and whether the names of the first computers are still right, nobody has seen.
- **Real routers.** The rules of Linux are those of many of them, but not of all. The three ways of asking a router were only tried with one of our own.
- Two real houses, a real Mac and its questions about the network, a telephone as the network, IPv6 on a real line.
