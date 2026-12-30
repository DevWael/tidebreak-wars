# A player who knows Red Alert 3 by heart

Somebody with years of Red Alert 3 in their hands plays by looking at pictures of the window, with a mouse and a keyboard: `tools/hand.py`. The task: [next/veteran.md](next/veteran.md).

## The front against the single file

Number 2 of the list below, with number 14. The same armies on both sides, one with `Wit.Abreast` and one without, every place played both ways round: `minds ... old=-1025`, `bridge` and `narrow` for places with such a way between them.

| Units a side | Fights | Both go | The front stands | The front attacks |
| --- | --- | --- | --- | --- |
| 14 | 720 | 120 : 90 | 109 : 116 | 127 : 92 |
| 30 | 360 | 71 : 37 | 53 : 59 | 62 : 49 |
| 20, over a bridge | 240 | 34 : 37 | 54 : 19 | 20 : 53 |
| 20, through a narrow place | 240 | 40 : 34 | 42 : 34 | 43 : 32 |
| 100 | 96 | 20 : 9 | 18 : 12 | 17 : 12 |
| **All** | **1656** | **285 : 207** | **276 : 240** | **269 : 238** |

![An army of 55 on its way, before](../design/shots/veteran-single-file.jpg) ![16 tanks and their escort now](../design/shots/veteran-front.jpg)

- **In all** 830 : 685. At a bridge whoever stands wins, with and without a front.
- **How the lanes are dealt.** The first version went by the place at the goal alone. There every kind has a corner for itself, so 16 tanks still went two abreast: seen in the game, not in the numbers. The second gave every kind the whole breadth and won more fights, but small squads wove through one another and lost missions (21 of 72 and not 40). Now only a kind with five and more takes the whole breadth.
- **On the way**, 60 units: nine of ten are there after 177 s and not 189 s, over a bridge after 206 s and not 211 s. Nobody drowned.
- **Through the ebb**, 50 and 80 tanks on five coasts: all come over, nobody drowns, 82 to 95% of them with somebody beside them on the flats. That was measured with the second version; the rules tests check it for this one.
- **A tick** with eight Admirals, eight matches of nine minutes: 2.35 ms with the front and 2.21 ms without. In six of them it is the same. In two it is more. The walls that a computer raises were blamed for it first, but in other matches they made less than 1 % of the search for ways; what did cost so much there is told in [speed.md](speed.md#the-rules-december-28-2026). These two were not measured again.
- **Powers** of computers, 60 matches on Hard each: 3.45 uses a match with and without the front.
- **Not measured:** ships, and what a front does in matches of more than two sides.

**Missions.** The same pilot, 12 matches each with other dice, with the front. So many are won:

| Mission | | Hard | Admiral |
| --- | --- | --- | --- |
| The Mount | nine1 | 12 | 9 |
| The Toll | nine2 | 12 | 12 |
| Cold Post | nine3 | 8 | 7 |
| Nine Arms | nine4 | 10 | 9 |
| Relieved | nine5 | 12 | 12 |
| The Parcel | ten1 | 9 | 10 |
| Half a Handbook | ten2 | 9 | 12 |
| Trial Day | ten3 | 12 | 12 |
| Hide and Seek | ten4 | 8 | 5 |
| First Shift | ten5 | 12 | 12 |
| The Wrong Light | xi1 | 12 | 9 |
| The Stove | xi2 | 12 | 12 |
| This Way, Please | xi3 | 12 | 12 |
| Return to Sender | xi4 | 12 | 9 |
| The Last One Home | xi5 | 12 | 11 |
| This Seat Is Taken | xii1 | 10 | 10 |
| Hush! | xii2 | 12 | 3 |
| Tea Break | xii3 | 12 | 12 |
| Sit! | xii4 | 12 | 12 |
| After You | xii5 | 11 | 10 |
| The Mount (two) | nine1two | 11 | 8 |
| Cold Post (two) | nine3two | 11 | 5 |
| Nine Arms (two) | nine4two | 8 | 6 |
| Relieved (two) | nine5two | 12 | 11 |
| The Parcel (two) | ten1two | 11 | 7 |
| Trial Day (two) | ten3two | 12 | 12 |
| Hide and Seek (two) | ten4two | 12 | 12 |
| First Shift (two) | ten5two | 12 | 11 |
| The Wrong Light (two) | xi1two | 12 | 9 |
| The Stove (two) | xi2two | 11 | 11 |
| This Way, Please (two) | xi3two | 11 | 12 |
| Return to Sender (two) | xi4two | 12 | 8 |
| The Last One Home (two) | xi5two | 11 | 9 |

With 72 dice each, front against single file: Hush! on Admiral 51 : 50, Cold Post on Admiral 43 : 37, Nine Arms for two on Hard 21 : 23. So one is under one in three: Nine Arms for two on Hard, and it was before. It was always lost at the clock, with the gates still closed. On Hard three soldiers and not four now guard the big guns, and it is won 85 times of 144. One match says little: on Hard and Admiral the tests take a mission as winnable when one of four dice wins it (one of six for two people). It may last 38 minutes and not 32: The Toll on Easy and Relieved on Admiral take up to 36, in single file as well.

**Seen on the way, not repaired:** in "Hush!" on Admiral 15 soldiers shot at a gold truck for 50 minutes, because it was mended as fast as they hurt it.

## Round four, on version 0.24: aircraft

Three matches against Admirals, all to their end and all lost: Storm Coast alone at 16:14 (their missile took the base), Storm Coast with an ally at about 21:30, Sunken Harbour alone at 13:34. A computer led the army for the first eight minutes. The picture comes about once in two seconds, so quick fights are lost here that a person might win.

| | What happened | |
| --- | --- | --- |
| 1 | Three bombers on their way home look as if they still attack: the line points at the target and the panel says "Attacking". | repaired: the line starts at the pad, the panel says "Flies home to load". `units` |
| 2 | How many bombs has a group left? Only a single jet says so. | repaired: a part for each shot below the bar of the own jets, filling up on the pad. `units` |
| 3 | The silo of my ally is called THE ENEMY, "Destroy it in time". | repaired: it has the name of his country. `allies` |
| 4 | The last minute of an enemy weapon stood there grey: at the same time a building on the screen was hit, and that alarm took the red and showed nothing. | repaired. `alarms` |
| 5 | Weapon and picture of what is hit together hid the time of the sea. | repaired: the weapon keeps only its time when there is no room. `alarms` |
| 6 | "35 of yours in danger", and it fell on my ally. | repaired: only the own ones count |
| 7 | My missile, five minutes of waiting, was sent by the small map, and their base stood there unhurt. Nothing said why. Air defence can shoot it down. | repaired: "The missile was shot down", also for a bomber. `powers` |
| 8 | A sale puts its tool away by itself. The right-click that ends it in Red Alert sent my bombers away from their target. | repaired: within a second after a sale or a repair it gives no order. Shift keeps the tool, as before. `bases` |
| 9 | A box over tanks also takes the jets on their pads. | left: Red Alert does it too |
| 10 | Tanks that wait on the shore stand in the fire. | repaired in 0.26: [clever.md](clever.md) |

**Three bombers do not break a silo.** A flight takes half of it, and the computer mends 60 points a second, so it is whole again before they come back. Six at once do it. That is as in Red Alert, and left.

Good as it is: a click on the clock of a weapon goes to its building, selling, repairing and the flag of a factory are done in a second, fighters look after the base by themselves, a double click takes all jets.

## Round three, on version 0.23.1

Hard on the Northern Fjords with ships, giants and special weapons, once lost at about 25 minutes; Admiral there, lost at 17:21; Admiral on Storm Coast with unlimited money and more than 200 units of my own, to minute 10, not to its end. A computer led the army for the first minutes, then it was mine.

| | What happened | |
| --- | --- | --- |
| 1 | With 60 units chosen the game stood still for minutes. A part of their way lay just before the camera, millions of points away on the screen, and each 64 points had an arrow. | repaired: only arrows on the picture are drawn, for ways, patrols and dashes. `orders` |
| 2 | What I put down in the pause was nowhere to be seen, and its picture still said READY. I put it down twice. | repaired: its ghost stands there until the match goes on, and a second click moves it. `bases` |
| 3 | An extractor is ready. Which of my vents is still free? The small map shows all alike. | repaired: while it hangs on the mouse, the free ones are large and light on the small map, and only they have a ring |
| 4 | The headquarters is gone. H goes to an extractor on an island, and so does B, retreat. | repaired: to another building of the base, to an extractor only when nothing else stands. `vehicle` |
| 5 | Two atomic silos at the top with the same sign: which is mine? | repaired: when both sides have one, the enemy's has his colour |
| 6 | My silo stood still for want of power for four minutes, and I noticed late. | repaired: its time is red as long as it stands still |
| 7 | An army of 100 filled the right edge with fifteen signs, "×1", "×2", for those behind the panel. | repaired: more than eight chosen ones have one sign, "×27". `vehicle` |
| 8 | The own giant stood idle 120 m beside the headquarters while five ships shot it down. | repaired for 0.25: see below |
| 9 | The second factory in the queue held up the power plants after the first were bombed. | left: a right click takes it out |

Good as it is: a fleet beaten from the shore by missile soldiers, the base carrier and a comeback with it, the sign "waits 5:30 for the sea", several hundred units of both sides at once (25 seconds of that match are worked out in less than ten).

### Help from 100 m, for 0.25 (changes matches)

Idle units help a building that is shot at within 100 m of them and no longer 60 m, and an idle giant goes to whoever shoots at it. Whoever was on the way to help when nobody needs it any more turns round, and whose post is taken stands beside it. Missions and sharp battles have none of it: with the new way home the plain way lost "Give and Take", which is laid out by hand.

- **Main building** shot at from its other side, 16 places: better in 6, worse in none.
- **A computer's base is not harder to take.** Real matches to minute 7 or 11, then 8, 12 or 18 tanks go for the main building, the same moment with 100 m and with 60 m. On Hard it fell in 150 of 282 with both, on Easy in 42 and 41 of 62. A computer calls its army home by itself. Only the reach of the help was compared here, not the way home.
- **Whole matches** on Hard, Wadden Sea, 100 m against 60 m: 61 of 120 won, and 30 of 60 with the final rules. Sunken Harbour was not finished.
- **Special weapons**, 60 matches a level: under two uses on Easy 9 (60 m: 12), Medium 14 (15), Hard 19 (18), Admiral 9 (12). `BoonTests` plays another seed on Easy.
- **Missions**, the ten that are lost most, 36 dice each, against 0.24, when the way home was still new there: Hard 295 and 295 of 360, Admiral 247 and 256. Now they play as in 0.24.

**Tried and taken back:** tanks that wait on the shore for the sea stand in the fire of guns that they cannot reach (seen by thread evenings). In a test of 24 tanks against three guns at six places, 60 of 144 were left after two minutes and 40 came over. With stepping back 52 and 16, with answering as well 42 and 16. What helped in 0.26 is not to go there before it is time: [clever.md](clever.md).

## Round two, on version 0.23.1

Hard alone on Sunken Harbour (opening), two against two on Hard with unlimited money (base lost at 4:00), alone with 62 units and planes on Storm Coast.

| | What happened | |
| --- | --- | --- |
| new | A building hangs on the mouse. Q, A and a click: the building takes the click, and the army stands still while the base falls. | repaired: an order key puts the building away, it stays READY |
| 7 | The finished extractor has no vent yet and holds up foundry and smelter for 70 s. | repaired: it holds up nobody while there is no vent for it |
| 13 | The ring around what I asked for is gone after 6 s, and the ally comes a minute later. | repaired: on the small map it stays until he is on his way |
| 12, 16, 17, 20 | not found any more | |
| 15 | as in Red Alert 3, left | |
| planes | nothing to complain about: one box, A, a click on the small map | |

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

**Repaired here:** 1 (trucks unload at another side; at 9 of 235 places on two coasts none ever did), 2, 3 (B sends them home, from the flats first to safety), 4, 5 (when chance gives the colours), 11. 7, 13. **By others:** 6, 17 and 19 (player), 18 (one-game). **Gone:** 12, 16, 20. **Left as it is:** 15. **Open:** 8, though trucks no longer get stuck there; 14, where thread player lets those wait who cross the sea first.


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
