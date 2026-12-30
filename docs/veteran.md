# A player who knows Red Alert 3 by heart

Somebody with years of Red Alert 3 in their hands plays by looking at pictures of the window, with a mouse and a keyboard: `tools/hand.py`. The task: [next/veteran.md](next/veteran.md).

## The front against the single file

Number 2 of the list below, with number 14. The same armies on both sides, one with `Wit.Abreast` and one without, every place played both ways round: `minds ... old=-1025`, `bridge` and `narrow` for places with such a way between them.

| Units a side | Fights | Both go | The front stands | The front attacks |
| --- | --- | --- | --- | --- |
| 14 | 720 | 115 : 96 | 109 : 116 | 121 : 109 |
| 30 | 360 | 57 : 47 | 51 : 65 | 54 : 55 |
| 20, over a bridge | 240 | 30 : 44 | 58 : 19 | 24 : 47 |
| 20, through a narrow place | 240 | 41 : 34 | 41 : 33 | 47 : 28 |
| 100 | 96 | 19 : 6 | 17 : 12 | 16 : 15 |
| **All** | **1656** | **262 : 227** | **276 : 245** | **262 : 254** |

- **In all** the front wins 800 and the single file 726. When both go, it keeps 2 to 9 points more of its army. That is a small gain and no new strength. At a bridge whoever stands wins; over three times 80 fights in which both go there, it was 115 : 110.
- **On the way**, 60 units: nine of ten are there after 156 s and not 172 s, over a bridge after 196 s and not 217 s (the first version; the second was measured without a bridge, with the same time). Nobody drowned, and fewer are stuck (3.2% and not 4.0% of the time).
- **A tick** with eight Admirals: 2.5 ms on average with and without it, 3.4 and 3.9 ms in the worst half minute. They are not the same match, so this only says that it is not slower.
- **Whole matches**, Hard against Hard: 10 : 11, 3 open.
- **Not measured:** ships, and matches of more than two sides.

**Missions.** The first version, with fronts of three, lost the mission tests of small squads. From five units on it is even: 272 missions on Hard and Admiral, each with other dice, are won 178 times with the front and 181 times without. But the same pilot wins only two of three, with or without it, and the tests played one match each. So on Hard and Admiral a mission now counts as winnable when one of four dice wins it (one of six for two people), and two missions of Station Eleven may end after 11 minutes and not 12.

**Seen on the way, not repaired:** in "Hush!" on Admiral 15 soldiers shoot at a gold truck for 50 minutes, because it is mended as fast as they hurt it.

## Round one

This round was played on version 0.22 by mistake, so its numbers on strength and on computers (9, 10) say nothing about today. In the newest state 1 to 4 and 11 were found again, in the code or by a test.

| | Game | How it ended |
| --- | --- | --- |
| 1 | Egypt against France, Sunken Harbour, Medium, bases | headquarters lost at 11:53, left at 13:21 |
| 2 | Egypt against Ukraine, the same, Medium | left at 12:21 after two lost armies |
| 3 | two against two, Sunken Harbour, Hard | left at 5:13, the friend's base was falling |
| 4 | four against four, Storm Coast, Hard, unlimited money | 75 units at 6:34, not played to its end |

**Not reached:** Hard alone, Admiral, an army of more than 100, planes, special weapons, a match to its last building. With eight sides this machine runs the match at about a sixth of its speed.

### The twenty worst

Sure: seen in the game, and the first three also in the rules. "Once" means seen once, so look again before you repair it.

| | Match, minute | What happened | What it cost |
| --- | --- | --- | --- |
| 1 | 1, from 7:00 on | Both gold trucks stand full beside the smelter and never unload. "Unload here" changes nothing. | most of the income, and so the match |
| 2 | 2, 9:00; 4, 6:34 | A group walks and fights in single file, on open ground too. Three shoot, the rest stand behind them out of reach. | 21 units, the match |
| 3 | 2, 9:58 | B, retreat: on dry ground the order is dropped at once. They stand where they are and die. | the last five |
| 4 | 1, 1:20; 2, 2:10 | The strip PLACE THE ... lies over building ground and eats the click. | twice half a minute |
| 5 | 3, 3:29 | The friend is amber and an enemy is yellow. On the small map they are one colour. | I took his army for the enemy's |
| 6 | 2, 8:00 | A, then a left click on the small map: only the picture moves. A right click works. Asking a friend for help takes the left one. | 20 s, the army stood |
| 7 | 2, 6:20 | A finished extractor without a vent holds up the power plant that I need now. | 40 s at half speed |
| 8 | 1, 7:00 to 11:20 | Nothing says that a truck is stuck: its card says "Brings gold home". | 4 min until I looked |
| 9 | 1, 11:41 | The headquarters falls 12 s after the first shot at it, to about 15 squads on Medium. | the base |
| 10 | 3, 5:02 | The friend on Hard is overrun after five minutes. | the match |
| 11 | 1, 13:00 | Shift and a click orders ten, Shift and a right click takes only one back (once). | ten clicks |
| 12 | 2, 12:05 | D, Shift and right click, Shift and A: only the mark of the last order is to be seen (once, paused). | I did not trust the chain |
| 13 | 3, 3:41 | I ask for help and see no sign that anybody was asked. | asked twice |
| 14 | 2, 9:00 | Fast vehicles reach the enemy first and alone, although the group should go together. | 6 vehicles |
| 15 | 1, 0:30 | While a building hangs on the pointer no unit can be selected. | 5 s each time |
| 16 | 4, 2:18 | With a drill hall READY, clicking on the next picture orders one more of it instead of telling me what waits. | one foundry too many, 30 s |
| 17 | 2, 5:42 | With my picture elsewhere I learnt from the power number that the plant was gone. Space then goes there at once. | the plant and a turret |
| 18 | 1 to 3 | How the vents stand (2 against 18) is only on the pause page. | I noticed at the end |
| 19 | 1, 3:30; 3, 2:26 | A smelter beside the gold: "Ground is not flat", "Gold lies here", "Too near to the vent". | 30 to 60 s |
| 20 | 4, 5:43 | New units stop right at the door of the factory and stand there in a heap. | untidy, slow to leave |

**Repaired here:** 1 (trucks unload at another side; at 9 of 235 places on two coasts none ever did), 2, 3 (B sends them home, from the flats first to safety), 4, 5 (when chance gives the colours), 11. **By others:** 6 and 19 (player), 18 (one-game). **Open:** the rest.

![An army of 55 on its way, before](../design/shots/veteran-single-file.jpg)

### What happened, minute by minute

Minutes are those of the match. The picture comes about once in two seconds on this machine; that is no fault and not counted.

#### Match 1: Egypt, Sunken Harbour, Medium, with bases

| Minute | I wanted | I pressed | What happened |
| --- | --- | --- | --- |
| 0:15 | the scouts to see the enemy | right click on the small map | they go, with a line on the small map: as it should be |
| 0:30 | a unit to move while a building waits to be placed | click on the unit | "Something is in the way"; nobody can be selected until the building is placed or put away |
| 1:20 | a power plant below the base | click on its picture, click on the ground | nothing: the strip PLACE THE HEAT PLANT lies over the ground there and eats the click |
| 3:30 | a smelter beside the gold | five clicks | "Ground is not flat", "Gold lies here", nothing built for half a minute (thread player has mended it) |
| 9:37 | five tanks | Shift and a click | ten; the tooltip says so |
| 7:00 to 11:20 | gold | nothing, trucks work by themselves | **both gold trucks stand full before the smelter for more than four minutes, "Brings gold home"; the order "unload here" changes nothing. Sent away and back, they unload at once.** No sign anywhere that they are stuck |
| 11:20 | to hold the base | Q, A, a click | about 15 squads of French infantry; the headquarters falls within 12 seconds, two tanks and two Mules do nothing against them |
| 13:00 | to clear a queue of ten | Shift and right click | one less; Shift adds ten and takes one |
| 13:20 | the end | | left: 2 vents against 18 |

#### Match 2: Egypt against Ukraine, Sunken Harbour, Medium

| Minute | I wanted | I pressed | What happened |
| --- | --- | --- | --- |
| 2:10 | a drill hall below the base | picture, ground | the strip PLACE THE ... eats the click for the second time |
| 6:20 | power, after the plant was shot | picture | a finished extractor waits for a vent and blocks the power plant; put away, then the plant waits behind the tech building, at half speed |
| 8:00 | 21 units to attack-move far away | A, left click on the small map | only the camera jumps, the army stays, A stays armed. A right click works |
| 9:00 to 9:50 | to win the first fight | attack-move | **fourteen squads walk in single file and stop in single file: the first three shoot, the others stand behind them out of reach while the vehicles in front die. 21 units lost against about 10** |
| 9:58 | to save the last four | B, retreat | **the line leads through the enemy to a point behind him; all four die** |
| 11:20 | the vent back | Q, A, right click | thirteen squads share one path line around the headquarters, again in single file, also on open ground |
| 12:05 | three orders in a row | D, Shift and right click, Shift and A | only the mark of the last one is to be seen |
| 12:20 | the end | | left, with two power plants gone |

Good as it is: Space goes to the last event at once, W and a double click take the same kind, right drag scrolls, the small map takes orders, "there in 0:06" beside an order, pause and give orders, the tooltips.

#### Match 3: two against two, Sunken Harbour, Hard

The friend asks for help with a mark of his own on the small map and on his face: quiet and clear. But he stands beside an enemy of nearly the same colour.

#### Match 4: four against four, Storm Coast, Hard, unlimited money

Several factories take one order and one rally point together. The army of 55 leaves in two long columns.
