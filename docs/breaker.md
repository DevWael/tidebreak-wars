# Trying to break it

December 30, 2026. Somebody tried on purpose to bring the game down: bad networks, damaged files, hands that do nonsense, many matches in a row. Everything here has a seed and can be done again. One Linux machine with 4 processors, no graphics card and no Mac.

## The tools

| Tool | What it does |
| --- | --- |
| `tools/breaker.py [CASE ...]` | Real programs (2 or 3) play one match, and all letters go through a network that the tool makes bad, cuts, or mends. It kills programs, freezes them, and lets them come back. In the end it compares every fingerprint. 31 cases, about a minute each; `hour` only by its name |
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
| A double click beside an open window of the set-up | An error in the log, nothing to see | None | `monkey.py --seed=10 home` |

None of it changes how a match runs (no other fingerprint, `Crowd.Expected` stays). Two players need the same version, as always.

## What held

