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

## Round two

A fresh helper who knew nothing played the same six games on the repaired game. Repairs went on meanwhile, so the later games had more of them.

| | Round one | Round two |
| --- | --- | --- |
| 1 | won at 12:15 | won at 12:12 |
| 2 | Germany, lost at about 16:30 | USA, lost at 16:51 |
| 3 | lost at 14:06, Grandma not brought home in time | won at 14:04 |
| 4 | left at 8:46 | left at about 11:15, clearly losing |
| 5 | played only seconds | played only 32 seconds: two windows are too much for this machine |
| 6 | 39 vehicles, left at 15:09, no enemy found | first lost its base at 5:23 on Medium; again on Easy: enemy found, 83 units sent, nearly all lost, left at 18:28 |

### What became of the twenty

| Round one | Round two |
| --- | --- |
| 1, 2 base hit out of sight | One case: the naval yard stood in the clock at 10:28, at 10:34 the player was there (28 s in round one). The sign is "the likely reason, not proven". |
| 3 where is the enemy | Gone. The first scout found him at 3:15 and 2:54. |
| 4 Grandma | The arrow and the click worked at once. Before that goal nobody still knows who she is. |
| 5 the pencil | Gone: "understood at once". |
| 6 a vent has to be held | Solved in 30 s by the hint. |
| 7 the naval yard | Still there with 26 m: 8 places, 46 s. Since then it looks 60 m far. |
| 9 a press before READY | Still there, three times. So it is no fault of the machine alone. Repaired since then. |
| 10 what waits behind a READY building | Met once more, then: "Barracks shows a small hangar = it waits for that one". |
| 11, 12, 13, 15, 17, 18 | Not met again. |
| 14 long waiting on The Mount | Still there: twice, 2.5 and 4 minutes. |
| 16 signs without words beside the clock | Still there: two radiation signs, 12 s. |

### The twenty worst moments of round two

| | Game, minute | What happened | What it cost |
| --- | --- | --- | --- |
| 1 | 6, 12:26 | 83 units sent at an Easy enemy, nearly all lost, and nothing said why. | about 100 vehicles |
| 2 | 2, 15:34 | An airship and helicopters, and nothing against aircraft. | the match |
| 3 | 6, 4:10 | Ten hovercraft on Medium at minute four, with unlimited money. | the match |
| 4 | 6, 4:35 | Three power plants ordered, none came in 48 s, no time and no reason. | the turrets |
| 5 | 2, 7:55 | Power at -30: the turrets are silent, only a small red number says so. | hangar, truck, boats |
| 6 | 4, 9:30 | Ships shell the base from where nobody sees them. | 1,500 and more |
| 7 | 6, 13:21 | 50 vehicles wait for the sea inside each other, and some at the front drown. | 2 tanks |
| 8 | 6, 14:01 | One order for all: the hovercraft arrive alone while the tanks wait. | 20 units |
| 9 | 2, 10:28 | Boats that shoot further than everything on the shore. | about 6,000 |
| 10 | 2, 5:52 | Where can a naval yard stand? | 46 s |
| 11 | 2, 11:50 | Attack-move at the beach: soldiers swim out and cannot shoot. | 2 tanks |
| 12 | 2, 8:20 | "Work stopped" stands where the income was: what eats the money? | 85 s |
| 13 | 4, 6:11 | Attack from the open side; the friend comes 90 s after the call. | 2,950 |
| 14 | 3, 4:07 | The first chair is lost because nobody stayed there. | 50 s |
| 15 | 1, 2:24 | Waiting. | 6 min |
| 16 | 4, 8:29 | A building of the friend called as if it were the own. | 12 s |
| 17 | 5, 0:20 | A gear at the name of a friend who left, without a word. | |
| 18 | 5 | After READY the key says NOT READY: read as a state. | 85 s |
| 19 | 3, 9:52 | A minute without a goal; who is Grandma? | |
| 20 | 6, 2:54 | A press just before READY orders one more. | 1,750 each |

### Repaired after round two

- **7: a large army waits well.** Tanks that waited for the sea counted as if they drove: all pressed onto the one dry spot at the front, and since they were "on the way to safety" they could be pushed into the water. Now nobody on ground that stays dry is pushed in, and whoever stands behind a friend who waits for the same water waits there too. 50 tanks on Wadden Sea: 15 drowned before and none now, 58 % stood inside each other before and none now; they arrive 8 s later on average. `ShoreCrowdTests`
- 10, 16, 17 and 20: a yard looks 60 m far; only an own building calls; a pointer at the name of a friend who left says that a computer plays for him; a press in the last two seconds takes the building up.
- From the thread evenings: the first picture shows the own main building on open ground, and the fall of the enemy's is written.
- Vehicles that make room for each other (new in 0.23) no longer do so when they are locked down, out of a wood that hides them, or into mines that their side knows. `StandCloseTests`

- 4 and 5: a power plant that is ordered while power is short goes before everything else (`PlantFirstTests`). Defences without power are dark, their guns hang, and the sign of power stands over them, from near and from far (`--only=arsenal`).
- Whoever broke off his first mission and then got a new version found an unusable save and was no longer offered the mission. He is.

### In Arabic

The first mission up to about 6 minutes and the screens of `--only=newplayer`, looked at in Arabic: everything fits, and the call in the clock even has room for the whole sentence there. Of the 421 mission lines that have a recording, all show on the screen what the recording is meant to say, but for the spelling of one word in five of them. That compares texts: nobody has listened. A whole match with a base was not played in Arabic.

### Open, for others or for later

- 1 is repaired since: a beginner wins about two of three matches against Easy now. [first-hour.md](first-hour.md#easy-for-a-beginner)
- 14 and 15 belong to the missions, 16 and 18 to the screens.

### 25 tanks, once more

Two tries, and neither is a clean measurement. In the first the player went home for another reason before anything was hit. In the second the attack was on in the first picture: it was noticed in that picture, and 10 seconds later the player was at the base. But this player had been asked about such a sign before. The main building fell 26 seconds after that picture all the same. Whoever wants the number needs a person who has never heard of the sign.

## Round three

| Before | Now |
| --- | --- |
| Nobody says why a match was lost | One line on the table after a lost match with a base: what destroyed most of the army and what answers it, both with a picture. The answer is fought out for equal money, not looked up. [story.md](story.md) |
| A beginner wins 8 % of his matches against Easy | 68 % in 30 minutes (256 matches of a pilot that plays like him, coasts with two start places). Together with all of this round, in 64 new matches with both of his styles: 61 % won, none lost, the rest open. On large coasts half of 48 matches in 45 minutes, but on Great Delta only 2 of 16. [first-hour.md](first-hour.md#easy-for-a-beginner) |
| Turrets without power look as if they were on | They are dark, the gun hangs, and the sign of power stands over them |
| A power plant waits behind everything | It goes first while power is short |
| One order: skiffs arrive 117 s before the tanks | They wait on the shore and come together, 1 s apart. Not in missions |

Easy was too strong as a whole and not by one weapon: more extractors, a larger army, and two hovercraft that killed the first extractor of the beginner before minute five in 113 of 256 matches. Vehicles did 43 % of the harm to his army, aircraft 32 %, soldiers 14 %, turrets 9 %. Walls did next to nothing.

### 25 tanks, the third time

A new helper who had never heard of the sign got five tanks far away and a job there. The base was hit about 70 s later. He saw red marks at his base on the small map at 9:06, went there with his second click at 9:17, and only then the first shots fell. So the sign in the clock never had anything to say, and there is still no number for it. The small map was enough to call him, but not early enough: he had built nothing, and the base fell at 10:05.

What held his eyes for half a minute was something else: **three orders to a vent in the deep channel, to which tanks never get.** They drove to the shore and stopped, and the mouse spoke of mud. Now it says "no way there" wherever tanks would only stop at the nearest shore, and the floor of a channel is no longer called mud.

The extractor that stayed READY after two clicks was refused rightly: nobody held the vent. The words beside the mouse were "Needs a vent that you hold", and he never learned how to hold one. Over a free vent they are "Send a unit here first" now. When he pressed Esc to put it away it was no longer in his hand, because the key A had put it away before; so the pause page came, and that is right.

Open: on Great Delta a beginner seldom breaks Easy in 45 minutes: his units arrive over several minutes. Easy in the conquest and in QUICK MATCH is gentler too, and nobody has measured it. No person has played against the new Easy yet.

### The last building is sold only on a second press

One press on SELL at the main building ended a whole match. Selling stays one press, but for the one sale that would lose the match at that moment: then SELL and the ground of the building turn red, and "If you go on, this match is lost." stands at the mouse. The next press sells, Esc, a right-click or five seconds take it back, and a double-click is no answer. `Battle.IsLastSale` follows the rules of each kind of match: in survival, on the island and in missions with friends nobody is asked while a friend still stands, for the match goes on; with a computer as ally he is asked, for he would be out.

A base that he sold himself was "destroyed by wave 4", which had not come, or by the enemy. The page says "Your base is lost" now, also when what was left over from a wave took it between two waves.
