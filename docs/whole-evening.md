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
| 7 | 3 | Great Delta: deep and shallow water meet in a dead straight line | gone: seen again from above in the second round, in three quarters of the map, the fords have soft bent edges |
| 8 | 2 | In the build menu and the panel vehicles of the Soviet countries and of Germany are sand-coloured or in camouflage, on the field they are nearly all in the colour of the side | told |
| 9 | 1, start | A block of stone hangs half in the air over the shore of the first base | told |
| 10 | 2, 14:09 | "28/29" lies over the picture of Lock Down | repaired: with two large numbers only the first stands there. Not seen again in the game |
| 11 | 5 | At the edge of what is explored huts and palms stand on the clouds | repaired in the second round |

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

## The second round: whole matches by hand (December 31, afternoon)

Everything built and led by hand, Egypt on Storm Coast with a slow sea. The hand looks every 5 to 30 seconds, so it is slower than a person.

| Match | End |
| --- | --- |
| Against Hard (United States), no soldiers | lost at 10:07. Four Skiff Lancers took the foundry in 16 seconds at 4:34 |
| Against Hard (Pakistan), with Grenadiers as the end page said | lost at 7:57. They drove off six lancers, then 19 came at once and the main building fell in 10 seconds |
| Against Medium (United States) | lost at 17:46. At 8:46 seven lancers took the main building in 20 seconds, with five tanks 100 m away. A second one was built, and ships took that |
| Mission The Mount, Medium | won at 7:50 (the page says about 8:00). At no moment was it unclear what to do |
| Fleets at night in fog, Admiral, unlimited money, taken over at 9:00 | lost at 10:32, up to 481 units |
| Storm Coast at night with rain and fog, France against Medium | lost at 10:23. My eleven lancers met their army on the way, then nine Mules took the whole base in 55 seconds |
| Survival, Coral Isles, Easy, day and night, up to 8 times as fast | lost to wave 12 of 20 at 44:31 |
| In Arabic from the menu to the last page, Egypt against Easy | won at 13:14 |
| Two people, 640x360, Low, against each other | both saw the same end at 11:26 |

### Where I did not know what to do, or something was in the way

| | What I saw | |
| --- | --- | --- |
| 1 | **The base is overrun and the clock goes grey.** Seven seconds after the first loss the alarm lost its red, and a power plant that fell took the place of the main building that was being shot at. So I saw nothing for the 34 seconds in which I lost everything | repaired: `Alerts.Own`, `Alarms`. Two new checks fail without it |
| 2 | "Enough money in 0:40", in red, on a building that is ready and paid | repaired |
| 3 | A place for the extractor: the sign of eight soldiers covers the reason, only "eeds a vent that you hold" is left | repaired: `PlacementWords` lies above the signs |
| 4 | Three metres into the water: "no way back before the sea turns", but soldiers swim | repaired |
| 5 | "Beeline aims: move aside" over a power plant | repaired: a building only learns who aims |
| 6 | The end page says Grenadiers answer the Skiff Lancer, their card says fast vehicles are their weakness. The end page is right: for the same money they win against Skiff Lancer by 79 of 100, against Mule by 85, against Sun Chariot by 70 | repaired: the card |
| 7 | On the small map the round sign of a group of own soldiers looks like a vent | repaired: each vent has its flame, not only a free one |
| 8 | In the weather Fog explored land looks nearly like land that nobody has seen | repaired: the clouds of the unknown are dark then |
| 9 | A building that is ready and not placed stops all others behind it. It happened to me three times in two matches: once a missile silo held back four turrets, and the next wave broke through. Each card shows the picture of what it waits for, but only on its own page | open, a decision |
| 10 | Towers, huts, trees, people, gold, vents and lamps stand on the clouds | repaired: they come up when the clouds have left |
| 11 | Enemy buildings that were seen from their edge stand on the clouds | repaired: they bring the ground under them with them. A new check fails without it |
| 12 | Great Delta: an old bunker hangs over the edge of the rock, half in the air | repaired: nothing is put where the ground falls away under it |
| 13 | On the page of the end the frame rate lies over "Send feedback" | repaired |

**For the balance:** the main building has 6,000 points and falls in 10 seconds to 16 Skiff Lancers (Hard, 7:26) and in 20 seconds to 7 (Medium, 8:46). One of them costs 750. Whoever is not beside it cannot be back in time. The card of the foundry says "weak against engineers, bombers, artillery", and four lancers need 16 seconds.

![After 34 seconds](../design/shots/evening31-base-flat.jpg)
![Fleets at night](../design/shots/evening31-night-battle.jpg)
![Sixty ships in a small bay](../design/shots/evening31-fleet-pile.jpg)
![The reason is covered, before](../design/shots/evening31-reason-covered.jpg)

![Seen and unseen land in fog: the clouds of the unknown are dark](../design/shots/evening32-fog-edge.jpg)
![Survival: its last page, and the clock in the last minute](../design/shots/evening32-survival-end.jpg)
![The victory in Arabic](../design/shots/evening32-arabic-victory.jpg)
![Two people: what is seen brings its ground with it](../design/shots/evening32-two-players.jpg)

**The red alarm in a real defeat** (the last picture but two, nine looks two seconds apart): Fusion Plant, Fusion Plant lost, Sentinel Turret, Harbour Command three times, 7, 8, 9 buildings lost. It never went grey. What lies on the screen shows nothing in the clock, only the main building does. That is meant so.

**In Arabic** I went through the menu, the guide, settings, matches, armoury, missions, war of the coast, rivals, the day, play together, the set-up, a whole match and its last page. Nothing overlaps, nothing is cut off, nothing is English that should not be.

**Two people at 640x360:** all can be used. Names and prices in the build menu are just readable, the small words on the cards are not. The list of window sizes begins at 1280x720, so this is only the test of the smallest screen.

### Helicopters: does the change move the balance?

The United States (aircraft cost 8 % less) on one side, Hard on both, the same 40 matches with and without the change:

| | Without | With |
| --- | --- | --- |
| Storm Coast | 17 of 40 won, 4 open after an hour | 19 of 40 won, 3 open |
| Wadden Sea | 24 of 40 | 24 of 40 |

No difference that such a number could show. In these usual matches there are only two to six helicopters at a time, and how often two hang inside each other stays the same (4 to 6 %): the change helps where there are many.

## How units stand, seen in a match

The new rows, berths and columns ([drills](drills.md#how-units-stand)), played by hand: United States on Storm Coast, start 7, unlimited money, 28 vehicles in the yard and 13 ships.

**Good:** the yard at 4:18 looks tidy and not like a parade. A single click was met exactly, by three units too, and nobody turned round afterwards. 28 vehicles left the yard in seven seconds without a jam. A fleet sent into the bay turned its bows the same way, with air between the hulls, and lay still after half a minute.

| | When | What I saw |
| --- | --- | --- |
| 1 | from 5:19 | After the first small fight the rows are gone. Who drove at the enemy stays where he stopped, new ones fill the places in between, and at 8:12 the yard is mixed again and two stand right before the door |
| 2 | 11:07 to 11:29 | On the way to a gap about ten vehicles stood in a riverbed for 20 seconds while the sea came: "6 vehicles in danger". They all got out |
| 3 | 11:29 to 13:35 | Sent into a fort, four vehicles stayed outside behind its wall for good. They are near the point, but on the wrong side |
| 4 | 12:02 to about 13:00 | One vehicle stood in rising water beside dry ground for a minute before it left |
| 5 | 7:17 to 8:00 | New ships fill the west of the bay from the dock up into its mouth, more than half of the bay beside them is empty |
| 6 | 5:29 | Skiff Lancers from the naval yard have no berths: they lie anywhere between the ships, and one stood on the grass above the cliff |
| 7 | 5:36 to 7:17 | A submarine that lay still moved by about its own length without an order |

![The yard at 4:18 and at 8:12](../design/shots/evening33-yard.jpg)
![New ships at about 8:00, and the same fleet after a click into the bay](../design/shots/evening33-bay.jpg)
![Waiting in the riverbed, and the four behind the wall](../design/shots/evening33-fort.jpg)

### The computer, a gathering point, two columns

Two Hard computers against each other (China and the United States, Storm Coast and Amber Estuary, pictures without fog), one match by hand against Hard (Amber Estuary, unlimited money, lost at 4:57), and the match of before went on from 11:55.

| | When | What I saw |
| --- | --- | --- |
| 1 | 15:30, 16:00 | **The fleet of the computer is still a heap.** Five to seven ships around the dock, bows in all directions, one bow in the side of another ship, one ship against the dock |
| 2 | 19:00 | Its army waits beside a vent as one tight ball, ten vehicles and soldiers with four aircraft right above them. At 9:00 another one stood loosely in a fort and looked good |
| 3 | 8:00, 11:00 | The yards of the computers are empty, because everybody leaves at once. So their rows are never seen |
| 4 | 4:15 | A gathering point: seven Skiff Lancers in one row on both sides of the flag, the lane free. All with the same gap and the same bow: this one does look like a parade |
| 5 | 11:55 to 12:22 | Two columns against each other in the gap of a fort, about ten vehicles each way: a knot for ten seconds, then all were through. Good |
| 6 | 12:22 to 12:42 | Of those who went out two got a place where the sea was coming, and one still stood there in danger 20 seconds later |

![The computer: an army that waits, and its fleet at the dock](../design/shots/evening34-computer.jpg)
![A gathering point](../design/shots/evening34-gathering.jpg)
![Two columns in one gap](../design/shots/evening34-two-columns.jpg)

## Not reached

Nobody has seen any of it move: pictures of this machine take up to half a minute with 1,000 units. Survival went to minute 44, not to the hour, because I lost. Units on the shoal were not looked at again: the thread `drills` counts them.
