# Trying to break it

December 30, 2026. Somebody tried on purpose to bring the game down: bad networks, damaged files, hands that do nonsense, many matches in a row. Everything here has a seed: the deeds are the same again, but loading takes real time, so what they meet differs a little. One Linux machine with 4 processors, no graphics card and no Mac.

## The tools

| Tool | What it does |
| --- | --- |
| `tools/breaker.py [CASE ...]` | Real programs (2 or 3) play one match, and all letters go through a network that the tool makes bad, cuts, or mends. It kills programs, freezes them, and lets them come back. In the end it compares every fingerprint. 32 cases, about a minute each; `hour` only by its name |
| `tools/breaker.py --game [CASE ...]` | The same with the whole game in place of the rules alone, and it notes what its person sees each second |
| `tools/breaker_files.py` | Damages each file of a player in five ways, kills the game while it writes, opens two games, fills the disk, takes the rights away. Then it asks a new start of the game what the player still has |
| `tools/monkey.py` | Random clicks, keys, drags, sizes of the window (320 x 200 to 3840 x 2160), lost focus, a second of sleep, wishes to close. It must find the way back to the first screen in the end |
| `--many-matches=20` | Matches one after another in one program, and what is left in the memory after each |

## What broke, and is repaired

| What | Before | Now | The test |
| --- | --- | --- | --- |
| A damaged `missions.cfg` | All won missions and stars could be gone; empty or full of zeros it was not even noticed | What the player has earned is written twice: missions, record, waves, both wars, evenings, name and key, own coasts. A sum in the first line says whether it is whole. The second file takes the place of a damaged one | `breaker_files.py damage` |
| A damaged `record.jsonl` | The lines that could not be read were lost, and medals with them | They come back from `record-copy.jsonl`. When nothing is lost, nothing is said | `What_is_damaged_comes_back_from_the_second_file` |
| Two games open at once | The one that wrote last deleted the missions that the other had won. The war for the coast went back to an earlier round | Before it writes, a game looks what the other one has won. In a war the later round counts | `breaker_files.py two` |
| Save, in a match with friends | The page to save had a key to load, and a double click on an old save was enough: he was out of the match and could only come back by the list | Nothing can be loaded there | `friends`: "no save can be loaded in the middle of a match with friends" |
| The other one is gone, and nobody else is there | "You play on alone", and then he waited 8 s more for the one who was gone | It goes on after 0.7 s | `breaker.py cut60` |
| The program of a friend dies while all build the world | The others stood before the first picture for 58 s | 20 s. His letters are answered beside that work, so who is silent for longer is gone | `breaker.py dieloading` |
| Another window comes while a mouse button is held | The box, the wall or the camera stayed on the mouse without a button | Nothing is held afterwards | `gameplay`: "a mouse button that is held when another window comes" |
| The network is away for a minute, or a computer sleeps, and then all is there again | Two matches for ever, and nobody said that the friends could be reached | The side with fewer persons sees IS BACK with a key. It saves what he played alone and brings him to the others, where his army is his again: 3 s. With the same number the one with the lower number stays. Nobody is taken away: he may play on alone | `After_a_long_break_all_can_come_together_again`, `breaker.py --game cutback`, `friends` |
| Photo mode before the first tick of a match, and then a key for an earlier moment | An error in the log, nothing to see | None | `photo`: "the photo mode before the first tick bears every key" |
| The window of the rules opened again and again | "Handle is not initialized" in the log, twice in one run of the test | The pages keep their pictures (`Handed.Picture`). It could not be made to happen on purpose, before or after: the cause is read from the stack | `cleanup --again=rules,help` |
| A double click beside an open window of the set-up | An error in the log, nothing to see | None | `monkey.py --seed=10 home` |

None of it changes how a match runs (no other fingerprint, `Crowd.Expected` stays). Two players need the same version, as always.

## What held

**The network** (seed 1, real programs, 2 or 3 people and 2 computers; "agree" means that every fingerprint which both have is the same)

| What | Result |
| --- | --- |
| 300 ms one way; 20 ms; 60 ms with up to 240 more; 120 ms with up to 120 more, 15 % lost, 15 % twice | Agree to the end |
| A match of an hour, 40 ms with up to 30 more, 2 % lost, at 4 times the speed | 72,000 ticks, 16,805 orders, agree. An order takes 0.18 s |
| The cable is out for 5 s, at the guest or at the host | WAITING with his flag, then it goes on by itself. Agree |
| Out for 60 s | The host hears after 11 s that a computer plays for the friend. The friend hears after 13 s that he plays on alone. Both come to an end, each in a match of his own, or he takes the key back to the others and they agree from there on |
| The guest or the host closes the window, or his program dies | The other plays on. With three, the two who stay find each other and agree |
| He comes back with a new program | He gets his army back and agrees |
| A computer that needs 70 ms for a tick of 50, at the guest or at the host | The match gets slower for both. Agree |
| His program stands still for 5 or 30 s | The guest comes back and agrees. When it is the host for 30 s, both play on, each for himself. With three people the host stood still for 40 s: the two others played on together, and he took the key back to them. All three agree (`--game sleepback`) |
| Another version | "Other version", at once |
| Too late | He watches |
| Pause by one, by the other, by both at once; the speed changed by both at once, 0.5 to 16 | Agree |
| Four matches in a row with two and with three | Agree |
| The window is closed in a pause or while the cable is out | It closes at once, and the match is saved |
| Two hands that press anything at random in one match for 75 s of it, 4 seeds | Agree |

**Files.** Seven kinds of damage to each file (cut, empty, zeros, half zeros, single letters, a folder in its place, no right to read), four times killed while it writes in each of 6 runs, a full disk, no right to write: the game always starts. A damaged file of settings gives the usual settings, and the old one is kept as `.old`. A damaged save says so and the others stay.

**Hands.** 22 whole runs with 1,200 to 1,500 deeds each, from nine places, and one of 800 with a real window: every time there was a way back to the first screen, and the only faults were those above. The game held 2.1 to 2.8 GB afterwards.

**Orders.** Matches on all kinds of coasts, 2.5 minutes each, up to three wild orders a tick for everybody: `OrderChaosTests`, 4 seeds in the usual tests, `CHAOS=60` for all. What stood here before was worth little: among the wild orders was the one that gives up, and most of these matches were over after a few seconds. [steady.md](steady.md) tells of the new ones.

**Memory.** Twenty matches (2 against 2, two coasts, one minute each), after each one back to the first screen:

| After | C# | Engine | All of the program | Things of the engine |
| --- | --- | --- | --- | --- |
| 2 matches | 649 MB | 1,062 MB | 2,059 MB | 9,698 |
| 10 | 391 MB | 1,059 MB | 2,148 MB | 7,443 |
| 18 | 455 MB | 1,059 MB | 2,225 MB | 7,477 |

What the game holds does not grow. The whole program grows by about 10 MB a match: pieces between other pieces, which the system does not get back.

## What stays open

- After a long break of the network, what the smaller side has played alone is only in its save: the match of the others counts. When the router has given somebody another address meanwhile, no key appears, and he takes the match in the list.
- **Nothing was tried on a Mac**, with a real wireless network, with a real screen of another scale, or with a computer that really slept. A program that stands still for 30 s stood for sleep.
- Two games of one player that write the same small file in the same thousandth of a second: the later one wins.
- The sum says that a `.cfg` file was changed. The files of the wars and evenings have none: a digit that the disk has changed there is not noticed.
