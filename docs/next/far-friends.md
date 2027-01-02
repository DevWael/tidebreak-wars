# Friends anywhere, with a code

For version 0.37, a wish of the owner (January 2, 2027). Read [rules.md](rules.md) first, then [../together.md](../together.md), [../two-friends.md](../two-friends.md) and [../arrive-together.md](../arrive-together.md).

Friends play together over the internet without an account, without a server of ours and without a word about routers. In one match some may sit in the same house and others far away. And two groups in one house can play two matches without meeting each other.

## What a player does

1. He opens a match. At the table stands a code, with one key that copies it.
2. He tells it to his friends in a call, or sends it.
3. They press PLAY TOGETHER, type or paste it, and sit at his table. Who is in the same house sees the match in the list as today, or types the same code.

**Who may join** is one switch at the table, kept for the next time:

- **Everybody near me:** as today. The match stands in the list of the house, and whoever has the code can come too.
- **Only with the code:** it stands in no list, nobody can join, watch or take an army without the code, and the large key of somebody else never points to it (`TogetherScreen.LookBeside`).
- **Everybody:** the match stands in a list of open matches for everybody in the world with the same version. One press joins, without a code and without a knock. Built last, and only when codes work well. Strangers see each other's internet address, so the page asks once before the first time. The host can send somebody away. No chat. The host starts at once with computers, the match stays in the list while it runs, and whoever joins chooses one of the computers and takes over its army. When he leaves a computer leads it on.

## How they find each other

- **The code is six digits with a rhythm** that one can say in a call and keep in mind, such as 772 234: two groups of three, and each has a pair, a mirror, three alike or a run. There are 87,616 of them. What is looked for in the phone book is worked out from it and the day with a slow hash. One click copies it, and a pasted message may hold more than the code. A group can keep its code for the next evening.
- **Such a code finds a table and protects nothing, so whoever is new knocks.** The host sees the name with LET IN and NO. Before that nobody learns who else sits at the table or where they are. Whom he has let in once is known by the key of his game and comes in directly the next time.
- **The phone book is the public network of the torrents** (the Mainline DHT, BEP 5; BEP 44 if what is stored shall be locked with the code). A small reader and writer of our own, no large library. It speaks through the same UDP socket as the match, so that the router opens the door that the friends need. At most what the rules of that network ask for: few questions, no role as a store for others, and it ends when the table is full, closed or the match begins and nobody is missing.
- **Nothing of this runs before somebody opens a match that can be joined from outside, or types a code.** A match in the house alone asks nobody outside.
- **The ways, tried at the same time:** the same house, IPv6, a door that the router opens by itself (UPnP, NAT-PMP, PCP; closed again at the end), and both calling each other at the same moment. The quickest that works is taken, and a better one later without a stop.
- **When no way works** the page says so in few plain words within 20 s, and what helps: another person opens the match, or a private network between them. No server of ours is planned. Write down what one would cost and do, as an open question.
- **All letters of a match that was found by a code are locked** with a fresh key for each match, bound to the known keys of the games. Use what .NET has, nothing of our own making.

## Near and far in one match

- Everybody learns all addresses of everybody, those of the house and those outside, and ways are opened between **all** of them, not only to the host. Two in the same house talk directly.
- **When the host leaves** the one goes on whom all can reach. Nobody is left alone because of a router.
- **Orders stay fair:** the wait for the one with the longest way is there already (at most 300 ms). Look how it feels with 150 ms and some lost letters, and keep the sound, the mark and the answer at once.
- Coming back after a break, a saved match, survival, missions, Conquest, tournament evenings and watching work with a code as they do in the house.

## Safe

The door is open to the whole internet now. Every letter from outside is suspicious: limits for number, length and rate for each address, no answer that is longer than the question before the code was shown to be right, and no memory for somebody who has not shown it. Throw nonsense at it for an hour. Say in docs/together.md what others can see: friends see each other's internet address, and the phone book sees that somebody at an address uses it.

## Tests

- **Imitated routers on one machine** (network namespaces with the rules of Linux, or a carrier in the test when that is not allowed here): open, the usual kinds of home router, one that gives every friend another door, and a provider that shares one address. All pairs of them, with a table which pairs meet.
- **The mix:** two in one house and two outside, each behind a router of his own, a whole match; the host leaves in the middle; one outside comes back; two groups in one house with two codes, who never see each other.
- **A phone book of our own** of some twenty nodes for the tests. Do not use the public one for tests by the hundred. If this machine lets UDP out, one single real search and entry. If not, do not look for a way around it, and write it under "not proven".
- 50 matches in a row that agree to the end, with 150 ms and 3 % lost letters.
- The game with the windows: table, switch, code, copying, a wrong code, no way found; by keyboard, mouse and controller, in Arabic too.

## The page

`docs/far-friends.md`: how it works, the table of the routers, what is not proven, and **a short plan for the owner**: what he and a friend in another house do step by step, and which file of notes they send if it fails. The game writes that file (`together.txt`) with the ways that were tried and no address in full.

No circles of waiting without an end, no cards, no helper lines: one line that says what happens now.

**First sign of life:** two games behind two imitated home routers meet by a code.
