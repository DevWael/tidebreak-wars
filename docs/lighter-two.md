# No stop while a match saves itself, and a lighter battle

January 1, 2027, for version 0.35. What a save does step by step, what of it is needed at one moment, and what a battle asks of the processor. The pages before this one: [lighter.md](lighter.md), [smooth.md](smooth.md), [speed.md](speed.md).

## What one save did in 0.34

A war of eight full bases on Great Delta, 1,997 units and buildings, in the cloud with four processors, with the settings of `tools/play.sh`. The save has 41.6 MB, and 4.8 MB on the disk.

| Step | ms | Who waits |
| --- | --- | --- |
| The head of the save and what the screen remembers | 0.5, the first one 25 | the picture |
| The large lists of the map, 153 MB: each piece is compared with the beginning of the match, and what is new is copied. Four processors | 16 | the world |
| The smaller lists, 31 MB, the same by one processor | 6 | the world |
| The blocks for the long ways, 15,000 in each of four tables | 8 | the world |
| All orders of the match so far; it grows with the match | 3.5 | the world |
| The ways of all units | 2.8 | the world |
| Everything else: units, sight, computers, 16,000 small lists | 8 | the world |
| The number of the match, beside all this | 12 | nobody |
| **All of it, while the world stands** | **43 to 52** | the world |
| The bytes are copied away | 13 | nobody |
| They are packed | 55 | nobody |
| Two sums over the file | 11 | nobody |
| It is written | 5 | nobody |

A tick has 50 ms and needs 10 to 20 of them in such a war, so the units stood still for the rest: 10 to 25 ms after each save. In the first save it is the picture itself that stops.
