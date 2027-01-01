# The same picture for less

January 1, 2027, for version 0.34. What a battle asks of the processor and of the graphics card, what was taken away from it, and what was tried and thrown away. Nothing in the picture, in the rules and in the settings changed for it. The pages before this one: [speed.md](speed.md), [smooth.md](smooth.md).

## The dearest things

Shares of all the work of the thread that draws, in version 0.33, looked at 4,000 times a second for ten seconds with the program warm. The engine without our code is another 20 to 45 percent.

| | Battle of 300 | Storm at night | Battle of 800 | Late game of eight |
| --- | --- | --- | --- | --- |
| Soldiers of a squad: steps, feet, heads | 6.7 | 5.6 | 10.7 | 3.0 |
| A new tick is read and shown | 6.8 | 6.2 | 7.8 | 9.2 |
| Lamps of machines and houses | | 6.0 | | |
| Life in the world | 1.3 | 0.9 | 1.1 | 9.0 |
| Buildings, half of it who sleeps where | 1.2 | 0.8 | 0.9 | 8.0 |
| Machines: put into the lists | 3.3 | 2.0 | 4.2 | 0.5 |
| Machines: how they stand on the ground | 2.7 | 2.4 | 4.2 | 2.1 |
| Where the living stand, so that smoke is thin there | 2.0 | 1.6 | 2.5 | |
| Who was hit shakes, glows, breaks | 3.7 | 3.2 | 5.2 | 2.3 |
| Panels | 10 | 8 | 9 | 10 |

Of the panels the bars over the units are the dearest (0.18 ms of a picture), then the list of what can be built (0.10 to 0.13), the small map (0.05 to 0.14) and the clock of the tide (0.04).

**The dearest thing of all is in none of these rows.** .NET first translates a program quickly and badly and does it well only after a while. In 0.33 about 40 percent of all work in the first half minute of a battle was done by code that was not translated well yet, and the longest pictures were there.

## The noise

Two runs of the same program differ by up to 15 percent when they run one after the other in the cloud, because the machine has neighbours. So old and new always run **side by side**, and change places in each round. Two such runs of the same program differ by 2 to 4 percent. What is smaller than that is not claimed here.
