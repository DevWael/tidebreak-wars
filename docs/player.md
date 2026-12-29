# A player who knows nothing

Somebody who had read nothing about the game played it by looking at pictures of the window, with a mouse and a keyboard: `tools/hand.py`. The game stood still while they thought. The task: [next/player.md](next/player.md).

## Round one

| | Game | How it ended |
| --- | --- | --- |
| 1 | First start, first mission, Easy | won at 12:15; about 9 minutes of it were waiting |
| 2 | Germany on Storm Coast, Medium | lost at about 16:30 |
| 3 | Station Twelve, first mission | lost at 14:06 |
| 4 | Two against two, Hard, with a plan | left at 8:46, before its end |
| 5 | PLAY TOGETHER, two windows | joined with four presses; played only seconds, the second window needed three minutes to load here |
| 6 | Unlimited money, 39 vehicles | left at 15:09, no enemy found |

Times are those of the match clock. Sound was off, so what only a voice says was missed.

### The twenty worst moments

| | Game, minute | What happened | What it cost |
| --- | --- | --- | --- |
| 1 | 2, 14:43 | About 25 enemy tanks drive into the base while I look at my own tanks. The picture shows nothing; a thin red ring on the small map is all. | the match |
| 2 | 2, 12:06 | Two warships sink the naval yard. I notice because the power number goes **up**. | 28 s, 1,600 |
| 3 | 2, 7:12 and 6, 11:53 | An army stands ready and nobody knows where the enemy is. The small map is all cloud, though the page before the match showed eight numbered places. | 4 min and 3 min |
| 4 | 3, 12:12 | "Drive Grandma home": I think she drives by herself. Q takes everybody but her, and she is as small as a soldier among twenty. | 37 s, then the mission |
| 5 | 4, 0:40 | DRAW A PLAN is lit, I drag, and a green box selects my tanks. | 5 tries, 45 s |
| 6 | 4, 2:26 | The extractor is READY and a click on the vent does nothing, without a reason: the vent has to be held first. | 3 tries, 95 s, the whole queue waits |
| 7 | 2, 4:15 and 6, 7:57 | The naval yard over open water: "Ground is not flat". Nothing shows where it can stand. | 7 tries, 27 s |
| 8 | 2, 5:30 | A power plant on open grass: "Too near to the vent". How far is far enough is not shown. | 4 clicks, 85 s without power |
| 9 | 2, 6 and 4, 2:26, 6:30 | A press on a picture a moment before READY orders one more of it. | 4 extractors, 2 radars, 3 plants; about 5,000 |
| 10 | 2, 1:19 and 6, 4:49 | A finished building waits to be placed and all behind it stands still. Only a green edge says so. | 20 s and 90 s |
| 11 | 2, 9:30 | A (attack-move), then a click on the small map: the picture jumps, no order goes out. | 25 s, the army stood |
| 12 | 4, 5:03 | ASK FOR HELP, a click on the enemy: no mark, no sign that I asked. | 2 tries |
| 13 | match page | START with the list of countries open only closes the list. | 40 s |
| 14 | 1, 1:02 and 5:25 | Holding the Mount: 4:18, then "The Mount is ours!", then 4:48 more. Almost nobody comes. | 9 min |
| 15 | first page | Whoever leaves the first mission early never gets it offered again: PLAY opens the match page. | the lesson |
| 16 | 2, 11:03 | An enemy missile is announced by a small grey sign beside the clock of the sea. I take it for part of the clock. | 60 s |
| 17 | 4, 0:24 | Where is my friend? A click on the face does not go there. | open for 2 min |
| 18 | 2, 5:12 and 14:31 | No way found back to my base or to my army; I guess on the small map. | 2 to 3 clicks, each time |
| 19 | 2, 12:42 and 1, 11:00 | Two or three signs lie over each other at the target, and one says "the sea is there first" while the other says they would wait. | not read |
| 20 | 4, 0:30 | The keys of DRAW A PLAN and ASK FOR HELP both look like an empty box with a dot. | not used |

**Four of these twenty were not, or not wholly, the fault of the game.** The machine drew two to four pictures a second, and the game asks once per picture whether the mouse is over a panel; a quick press could therefore go to the wrong one. Played again slowly on the unchanged game: number 5 (the pencil) draws at once. Number 6 does say its reason, "Needs a vent that you hold". Number 9 is partly my own double presses. Number 15 came from killing the program: whoever leaves by the menu finds CONTINUE. The presses are now asked about at the moment they come, so a slow computer no longer does this to anybody.

Also seen: "F without legs" while placing (what legs?). The guide is gone in the second match. A second Harbour Command for 3,500 ordered by mistake. After it fell the picture says "Click to build it" and the card "You need more money". "Put up three chairs" does not say how. After "Look at the door" there is no goal for a minute. A full queue gives every other vehicle a lock. "Buildings cost 1% less" as the strength of a country.

![The base falls and the picture shows nothing of it](../design/shots/player-base-falls.jpg)

### For the thread one-game

- The end of a match on Medium shows that the enemy's army was four times mine, and offers PLAY AGAIN on the same level.
- PLAY TOGETHER: both players are called "Player" until somebody types a name.
- A friend who leaves turns grey with a small gear in the corner. Whether the match goes on, and against whom, is not said.

## What was repaired

Small things, from the top. No text was added that explains anything: a picture, a better place or a shorter way.

| Moment | Now |
| --- | --- |
| 1, 2 | The own base is hit out of sight: the picture of the building stands in the clock, where the eye already looks for the sea, red as the first of the alarms, together with the voice. A press there or Space goes to it. It beats for the main building and for a loss, and goes five seconds after the last hit. On the small map a red disc beats over all other marks. `Alerts.BaseHit`, `TideClock.PaintHit` |
| 3 | Every start place that was not seen yet is a "?" on the small map, as the page before the match shows them. It goes as soon as its ground was seen, whether somebody is there or not. `game/Minimap.Starts.cs` |
| 4 | An arrow stands over whoever has to be brought to the goal until he is on his way or selected, and a press on the goal takes him and looks there. `game/GoalPanel.cs` |
| 5, 6 | A press asks what is under the mouse now, and not at the last picture. |
| 7, 8 | A building that does not fit by a few metres slips to the nearest place where it does, up to 26 m, as an extractor does to its vent. What floats looks for wide deep water up to 60 m away, and where there is none it says so instead of "Ground is not flat". What is too far or not explored is refused with its reason as before. `Battle.FindPlace` |
| 10 | Whatever waits behind a building that is ready and has no place yet shows that building, small and edged in green. `BuildMenu.WaitsFor` |
| 11 | With an order waiting for its place (attack-move, patrol, guard) a press on the small map gives it there. |
| 12 | What was asked for keeps its ring for six seconds, on the ground and on the small map. |
| 13 | START starts, also with the list of countries open. |
| 15 | A first mission that was broken off is offered again until it was won. |
| 17, 18 | A double press on the face of a friend looks at his base, one on the picture of a unit looks at that unit. Home is a second key for the own base. |
| 19 | The sign of the target is silent while the sign at the mouse speaks. |
| 20 | The two keys with a stroke on them are drawn twice as large. |
| found in round two | Only an own building calls in the clock. At first one of an ally did too. |
| "without legs" | "without sea legs" |

Left as they are, on purpose: 14 (the pace of the first mission belongs to its story) and 16 (the sign of the enemy's weapon belongs to the panels of the thread one-game).

Proof: `--only=newplayer` in the self-test plays 1, 3, 4, 7, 10 and 11.

![The base is hit while the tanks explore elsewhere](../design/shots/player-base-calls.jpg)

## Round two, not finished

A fresh helper who knew nothing plays the same six games. Four are played, games 5 and 6 and the attack of 25 tanks are still to come.

| | Round one | Round two |
| --- | --- | --- |
| 1 | won at 12:15 | won at 12:12 |
| 2 | Germany, lost at about 16:30 | USA, lost at 16:51 |
| 3 | lost at 14:06, Grandma not brought home in time | won at 14:04; "arrow now marks Grandma", click and right-click on the small map worked at once |
| 4 | left at 8:46 | left at about 11:15, all but beaten; the plan was understood at once and the friend followed it |

The naval yard under fire out of sight cost 28 seconds in round one. In round two it stood in the clock at 10:28, and at 10:34 the helper looked at the base; the yard was lost all the same. Asked later, the helper called the sign "the likely reason, not proven": there was no note about it.
