# The war for the coast with friends

Two to four friends win the 18 regions of the coast together, over several evenings. The rules of the war are those of [conquest.md](conquest.md); how computers play together is in [together.md](together.md). This page says what happens at the table, why, and what was measured.

## One evening

1. **The host** presses PLAY TOGETHER, then CONQUEST. The first time he chooses a level; later the war stands there with its round, and one press goes on with it.
2. **The coast is the table.** Whoever joins sees the same map at once: the regions, the threat, the storms, and a plate for each friend at the lower edge with his flag, colour and name. Nobody has to press READY.
3. **Everybody points.** The pointer of each friend moves over the map with his name. A click on a region puts his flag there and opens what both sides bring. That is his proposal: another click elsewhere moves the flag.
4. **The host decides.** He presses ATTACK or DEFEND on the region that he has open, and everybody's computer builds the match. There is no vote. Where the flags stand is seen by all, and is enough to talk about.
5. **The gifts are dealt out in the open.** The panel has a row for each friend and a column for each kind of help. On the map each of our regions wears the colour of the friend who gets its gift this round.
6. **The match:** all friends on one side, each with his own base, against as many armies of the power that holds the region.
   **The last battle.** With 12 regions everybody who is left stands together, as in the war for one: a base for each commander, and never fewer than friends. The commander who fell last comes to their side as long as the map has a place for him. Four friends against four have none, and whoever leads the others plays one level lower for it. `Alliance.Last.cs`, [whole-war.md](whole-war.md).
7. **Back on the map** all see the same news, played one after the other: what was taken, who attacks next, who is out of the war. Then the next round begins at 3.
8. **Who wants to go goes.** The war is written down after every round. Next evening it goes on with whoever is there, with one more, one fewer, or alone.
9. **The end:** the whole war once more on the map, with the flags of those who fought each round, and what each one did.

## Decisions

- **One power for all friends, no rivals.** Rival friends on one coast was thought through and left out. A round is one match: two friends would fight and the others would watch, or each would fight a computer alone, and that is the war for one with a neighbour. Whoever loses early would lose for three evenings and stay away. Who is missing tonight would lose regions in his bed. And matches against each other are already one press away. A war lasts only when everybody wants the next round.
- **The regions belong to all.** Only the gifts of this round are dealt out. So nobody owns a region that he can lose alone, and a friend who comes back after a week has lost nothing.
- **The deal is the same for everybody and needs no hand.** The regions are dealt by kind, one after the other, always to whoever has the fewest, and of these to whoever has none of the kind. Who begins changes with the round. Nobody can trade: a trade would be the quarrel that this war avoids.
- **The host has the last word, and nobody votes.** A vote needs a rule for a tie, a clock and a button more. The flags say the same.
- **As many armies as friends.** A power sends one army for each friend who plays this round. All its armies have its country. The gifts of the enemy are dealt out like ours.
- **A round that breaks off is played again.** The fight is not written down until it is over. After a crash everybody is on the map as before the round, and nothing is lost but the match. That goes for the first round too: the war is written down when its first battle begins. While one goes on, its round stands beside PLAY TOGETHER on the first screen.
- **Every computer keeps the war**, not only that of the host. When he leaves, the next host goes on with it the same evening. Whoever opens it another day, the copy in which more was fought counts: a friend who brings such a copy of the same war brings all up to it.
- **A round counts for each friend who was in it.** One friend alone can play six rounds in an evening, while three friends play three. If the later round counted, he would take the evening away from them. So their three rounds are nine and his are six, and his are gone. Who wants to go on alone without a risk begins a war of his own.
- **Who comes back after two evenings has lost nothing.** He finds his country and what he did, and his colour too: whoever is new does not get the colour of a friend who is away, as long as another one is free. The first map plays what he missed, a region at a time with the flags of those who fought there, and then the last round as for everybody.
- **It is another war than the one for one person.** Both can go on beside each other.

## Not in it

- No computers beside the friends: alone it is a war for one, with the same file.
- Whoever comes in the middle of a round waits until it is over.

## How it works

- `Alliance` holds the `War` as it always was, the friends, and every round that was played. The power 0 of the war is all friends together, so nothing in the rules of the war had to change.
- **Every computer has the whole war.** It goes over the network once before the first table or match that needs it, as a message of its own; the table only says that there is one. After a match each computer counts the round by itself with the same result, and the host sends his. The two prints are compared, and that of the host counts. `Session.WarsApart` counts the differences; none was ever seen that a test did not make on purpose.
- **The match of a round** comes out of the war on the computer of the host. Its set-up travels with the gifts of every player and the mark of the round, as every match does.
- **Pointers and flags** go to the referee at most twenty times a second, and from him to all. A pointer is a place of the coast and not of the screen, so it is on the same town for everybody.
- **When the host goes in a match** the next host has the war already and lays the table after it. When he goes at the map the others are at the door, and any of them can open the war again.
- **The file** is `wars/NUMBER.json` in the user data folder, one for each war, twelve at most. A copy in which less was fought is never written over one with more. A file that cannot be read stays as `.old`.

| Where | |
| --- | --- |
| `src/Conquest/Alliance.cs`, `Alliance.Seats.cs` | The friends, the deal of the gifts, the match, the file. Start places for three and four |
| `src/Together/Table.War.cs`, `Referee.War.cs`, `Session.War.cs` | The table, the word of the host, pointers and flags, the round after the match |
| `game/CoastScreen.Friends.cs`, `CoastFriends.cs` | What the map shows of the friends, how a war begins and ends |
| `game/TogetherScreen.War.cs`, `Wars.cs`, `Main.War.cs`, `ResultScreen.War.cs` | The door, the files, giving up, the result |
| `src/TogetherTest/WarVillages.cs`, `tools/wars.sh` | Wars without a window, with all that can go wrong |
| `src/SpeedTest/WarTogether.cs` | How strong the enemy is |
| `game/WarShow.cs`, `tools/war-together.sh` | Two to four windows play rounds and take pictures |
| `tests/Rules.Tests/WarTogetherTests.cs`; self-test part `alliance` | The tests |


## Measured

**How strong the enemy is** (`together 24 friends=2` of `src/SpeedTest`). Computers on Medium play for the friends, and the enemy is on Medium too. The war is 0 to 7 rounds old, and any region that is open then is fought for, but no last region of a power. Whole matches:

| Friends against armies | Matches | Won | Lost | Not over after 60 minutes | Length on average |
| --- | --- | --- | --- | --- | --- |
| 1 against 1 | 24 | 16 (67%) | 8 | 0 | 22 min |
| 2 against 2 | 24 | 16 (67%) | 8 | 0 | 29 min |
| 3 against 3 | 16 | 9 (60%) | 6 | 1 | 37 min |
| 4 against 4 | 16 | 12 (75%) | 4 | 0 | 36 min |

The shares are of the matches that came to an end, and each can be 10 to 13 points off, so no difference between the four was found. One army for each friend stays. The friends win more than half because they bring more gifts, about 6 to 3.6 for all together.

**Does it stay a war?** (`together whole 3 friends=4 level=Hard`) Three whole wars of four computers on Hard in the place of the friends, from the first round to the last, every match played to its end. They fight where one win brings the most regions.

| War | Rounds | Won | Regions of 18 after 5 and 10 rounds | Last lost round | Matches together |
| --- | --- | --- | --- | --- | --- |
| 1 | 13 | 9 | 10, 15 | 10 | 5.5 hours |
| 2 | 15 | 11 | 8, 13 | 14 | 7.2 hours |
| 3 | 13 | 10 | 10, 16 | 12 | 6.3 hours |

It stays one: after five rounds they had about half of the coast, and each war had a lost round among its last four. The enemy follows them: two wars began with two lost rounds, then he played on Medium until they had won some, and the friends who won all their first rounds met him on Admiral in the fifth. Against Medium they won all 12 matches, against Hard 18 of 25, and against Admiral none of 4. A lost round costs one region or none, so a war goes on until it is won; what is open is how long it takes.

Without matches, by dice (`together whole 400 win=60`), half of the wars are over after:

| Rounds won of 100 | 40 | 50 | 60 | 75 | 90 |
| --- | --- | --- | --- | --- | --- |
| Rounds | 33 | 23 | 18 | 13 | 10 |

Only at 90 of 100 was a war ever over after five rounds, and fewer than one in a hundred; for friends who win nine of ten the coast is theirs after about ten.

**On a bad network** (`tools/wars.sh`): 9 wars of 5 rounds, eight of them with letters that are late, lost or doubled. A friend leaves in a match or at the map and comes back, the host leaves or crashes, a program begins anew in the middle, all but one go. After every round all computers had the same war, and a war that was made another one on purpose was noticed. The matches there stop after 25 seconds and are decided by their number: this proves the war and the table, not whole matches. Those are proven in [together.md](together.md).

## Not proven

- People. All strength was measured with computers in their place: single rounds on Medium, three whole wars of four on Hard.
- Two real computers and a real network, as for all matches together.
- How many evenings a war takes with people. Computers needed 13 to 15 matches of about half an hour.
