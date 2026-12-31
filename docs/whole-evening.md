# One evening with 0.30

Everything new of 0.30 was played together, by eye, with [`tools/hand.py`](player.md). The task: [next/whole-evening.md](next/whole-evening.md). Pictures as on High, but with few lines and simple shadows, because there is no graphics card here.

## What was played

| | Match | How far |
| --- | --- | --- |
| 1 | Egypt against France, Hard, Great Delta, from the first building | left at 4:20 with a running base, not played to its end |
| 2 | Germany against Egypt, Admiral, Storm Coast, unlimited money | taken over at 9:00 with 1,127 units, one attack with all of them, to 14:09 |
| 3 | Russia against Pakistan, Hard, White Sea, night and rain | taken over in its last seconds, lost |
| 4 | Germany against Egypt, Hard, Northern Fjords | the same |
| 5 | Eight teams, Hard, Great Delta | the player was out, so it was only watched |

In 2 to 5 a computer led the own army until then (`--skirmish --from=9`). It has none of the money that Hard and Admiral get, so it lost 3, 4 and 5 before anybody could play.

## The list so far, worst first

| | Where | What | State |
| --- | --- | --- | --- |
| 1 | 5 | Whoever is out and watches still has an empty build menu, "Save for the Harbour Command" and three times "None of yours in danger" | repaired |
| 2 | 2, 12:00 | The base is hit while the sea endangers units: the sign for them lies over the time of the sea | repaired |
| 3 | 2, 9:00 | 30 ships in a small bay look like one heap. In the rules they only touch: ships are left out of the rule that keeps air between friends | open, it changes matches |
| 4 | 2, 11:29 | About twelve hovering tanks lie over each other on a shoal while the sea comes | open |
| 5 | 5 | Great Delta: deep and shallow water meet in a dead straight line | for the sea or the map |
| 6 | 2 | In the build menu and the panel vehicles are sand-coloured or in camouflage, on the field they are nearly all in the colour of the side | for the pictures |
| 7 | 2 | With 500 units selected the green rings cover the units | open |
| 8 | 1, start | A block of stone hangs half in the air over the shore of the first base | for the land |

![Before: the time of the sea is covered](../design/shots/evening30-clock.jpg)
![Out and watching, before and now](../design/shots/evening30-watching.jpg)
![Thirty ships](../design/shots/evening30-ships.jpg)
![Tanks on a shoal](../design/shots/evening30-tanks.jpg)
![A straight line in the water](../design/shots/evening30-water.jpg)

## Time of a tick

Six Admirals with unlimited money, 20 minutes, up to 1,520 units: 6.9 ms on average in the worst half minute. Five ticks took more than 40 ms, the longest 52.7. Three of them fell to the translator or the collector of memory, two (18:24 big weapons, 18:30 aiming) to neither. The machine imported the game beside it, so this has to be measured again.
