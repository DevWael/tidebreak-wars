# One evening with 0.30

Everything new of 0.30 was played together, by eye, with [`tools/hand.py`](player.md). The task: [next/whole-evening.md](next/whole-evening.md). Pictures as on High, but with few lines and simple shadows, because there is no graphics card here.

## What was played

| | Match | How far |
| --- | --- | --- |
| 1 | Egypt against France, Hard, Great Delta, from the first building | left at 4:20 with a running base |
| 2 | Germany against Egypt, Admiral, Storm Coast, unlimited money | taken over at 9:00 with 1,127 units, one attack with all of them, to 14:09 |
| 3 | Eight teams, Hard, Great Delta | the player was out, so it was only watched |
| 4 | The same as 2 against North Korea | saved at 8:02 with 1,205 units, attacked, loaded |
| 5 | USA against Iran, Medium, Coral Isles, high water without a tide | from 11:00 to 15:52 |
| 6 | Survival, France, Hard, Storm Coast | waves 5 and 6 |
| 7 | Mission "This Way, Please" | its first half minute |
| 8 | Russia against Ukraine, Medium, night, fog, unlimited money | from 9:00 to 10:43 |
| 9 | Two players, unlimited money, Storm Coast | joined and begun |

Two more, on White Sea and on the Northern Fjords, were lost before anybody could play. **None was played to its end by hand.** In 2 to 6 and in 8 a computer led the own army until then (`--skirmish --from=9`). It gets none of the money that Hard and Admiral get, and lost 15 of 15 matches against Hard, where a real Admiral lost none of 14. The same computer plays for a friend who leaves. That is so on purpose ([together.md](together.md)).

## The list, worst first

Eleven things and not twenty: more was not found in this time.

| | Match | What | State |
| --- | --- | --- | --- |
| 1 | 8, 10:42 | 30 and more helicopters hang in one heap, inside each other | repaired for the most part: `World.IsTakenInAir`. **Matches with helicopters go another way than before** |
| 2 | 3 | Whoever is out and watches still has an empty build menu, "Save for the Harbour Command" and three times "None of yours in danger" | repaired: `Battle.OnlyWatches` |
| 3 | 2, 12:00 | The base is hit while the sea endangers units: the sign for them lies over the time of the sea | repaired, not seen again in the game |
| 4 | 9 | Storm Coast: a wooden jetty and two boats stand in a meadow in the middle of a base | repaired: `Landscape.IsStranded`, for all coasts |
| 5 | 2 | With 500 units chosen the green rings hide the units | repaired: they step back from 40 units on |
| 6 | 2, 9:00 | 30 ships in a small bay look like one heap. In the rules they only touch: ships are left out of the rule that keeps air between friends | open, it changes matches |
| 7 | 3 | Great Delta: deep and shallow water meet in a dead straight line | told to the sea, which has changed its edges since. Not looked at again |
| 8 | 2 | In the build menu and the panel vehicles of the Soviet countries and of Germany are sand-coloured or in camouflage, on the field they are nearly all in the colour of the side | told |
| 9 | 1, start | A block of stone hangs half in the air over the shore of the first base | told |
| 10 | 2, 14:09 | "28/29" lies over the picture of Lock Down | repaired: with two large numbers only the first stands there. Not seen again in the game |
| 11 | 5 | At the edge of what is explored huts and palms stand on the clouds | open, small |

Looked wrong and is not: tanks over each other on a shoal (they drive close together), a white cloud that hides a fight (the power Smoke), the time under the curve after a lost match (it counts up while the story is made).

### Helicopters

Ground units may only choose a place that nobody has. For aircraft every place counted as free, and since all look at the same enemy, all found the same place good. Hammerhead, Shrike and Hush in six matches of Admiral against Medium with unlimited money, looked at every half minute from minute 6 to 14, nearer to a friend than half of what both need:

| | Before | Now |
| --- | --- | --- |
| In each other | 104 of 2,790 | 44 of 2,834 |
| At most at once | 23 | 10 |

In 36 staged fights of 16 and 24 Hammerheads up to 12 of 24 hung in each other before, and 0.4 at most now (`FlyerTests`: 8.9 of 16 without the change). What is left in whole matches is mostly on an attack-move. Whether countries with helicopters win more often now was not measured.

![A heap of helicopters, before](../design/shots/evening30-helicopters.jpg)
![Out and watching, before and now](../design/shots/evening30-watching.jpg)
![Before: the time of the sea is covered](../design/shots/evening30-clock.jpg)
![A jetty in the meadow, before](../design/shots/evening30-jetty.jpg)
![Thirty ships](../design/shots/evening30-ships.jpg)
![A straight line in the water](../design/shots/evening30-water.jpg)

## Save, load, replay, two players

- **Save and load:** the same fight, the same choice, the same camera. In the match tool 12 of 12 saves went on the same (`saves 6 3 14 300`, `320`).
- **Replays:** three matches of 12 to 20 minutes, all jumps the same (`replays`). No replay was watched to its end in the game.
- **Two players:** four presses until both sit at the table. Then this machine drew so slowly that each computer took both for gone. Not proven here.

## Time of a tick

Six Admirals with unlimited money, 20 minutes, up to 1,651 units, nothing beside it: the longest 37 ms of 50, 5.6 ms on average in the worst half minute. After the last join and the change for the helicopters, 13 minutes: 37.8 and 7.6 ms. It is another match by then, so this does not say what the change costs.

## Not reached

A whole match by hand to its end, an hour of survival, a whole mission, a battle of fleets, a storm at night, and everything in Arabic. Pictures of this machine take up to half a minute with 1,000 units, so nobody has seen any of it move.
