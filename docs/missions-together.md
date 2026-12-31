# Missions with a friend

Every campaign has a partner of the player: Loretta Tarbrook, Gleb Zalivnov, Hatem Elgisrawy, Ryu. In a mission together the friend is nearly always this partner. This page says which missions two can play, who does what, how such a file is written, what was decided and what was measured. How a mission works at all stands in [missions.md](missions.md), and how a match together works in [together.md](together.md).

## For players

- At the table of PLAY TOGETHER the host chooses **Mission**, then the mission and the level. The host needs to have it open, the friend needs nothing.
- Each of the two has other work, and the table says which. **Swap** changes the two.
- Your goal stands at the upper left. The goal of your friend stands under it, with a flag, and its ring on the small map has the colour of the friend.
- A line that is meant for one of you has a name beside it. Both hear it.
- Won together, the next mission is open for both, also alone.

## Which missions, and who does what

Two people must have different work, or it is one army cut in halves. Each of the 15 missions was asked: what can only the first do, what can only the second do, and when does one fail without the other?

| Mission | For two | The player | The friend | Where they need each other |
| --- | --- | --- | --- | --- |
| Nine 1, The Mount | yes | storms the Mount and holds its walls | blocks the road at low water, then stops the boats with ships at high water | at the end there is fog: her ships shell the mast, but only while the player sees it |
| Nine 2, The Toll | **no** | | | three bases side by side: two people would do the same thing twice |
| Nine 3, Cold Post | yes | drives the post and holds the fortress | clears the ice of mines, then brings the ship | the post cannot drive where nobody has cleared |
| Nine 4, Nine Arms | yes | lands with boats and takes the west gate | flies with helicopters, takes the big guns and the east gate | the guns on the hill sink every boat; the switch of the flak that keeps the helicopters away is in the west gate; both gates at one moment |
| Nine 5, Relieved | yes | a base, an army and the car of Hatem | a fleet and the car of Loretta | both cars at one moment: at arm one, at the twin arms two and three, and in the fortress |
| Ten 1, The Parcel | yes | opens the crates, drives the parcel up and holds the yard | takes the fortress, then guns and boats | the parcel only gets in when he has the fortress; his rockets reach the big gun, and the player sees it |
| Ten 2, Half a Handbook | **no** | | | two equal bases again |
| Ten 3, Trial Day | yes | stands at the lever, which starts and stops the sea | brings the ship, which needs water, and the tank, which needs ground | he can only move when the other gives him water or takes it away |
| Ten 4, Hide and Seek | yes | keeps the guards away | looks for Ten and stands beside it | it comes out only when the friend is there and no guard is near |
| Ten 5, First Shift | yes | holds the lever | fights on the sand, and has to be off it before the sea comes | the lever drowns friends too; the Inspector only stops while the friend is near him, and only the sea stops him for good |
| Eleven 1, The Wrong Light | yes | boats that hover and drive on land, then walks with the light | France: submarines and the heavy ship | only the first can stand on the island and take the guns, only the second sees what comes under water; the light walks when the way west is free |
| Eleven 2, The Stove | yes | builds, and stands in the way of the stove | France: guards the beach, the light and the switch | only the first stops the stove, only the second keeps the switch; later each has a giant, and none may fall |
| Eleven 3, This Way, Please | yes | lights the lamps ahead, and holds them | France: walks with the giant | it walks only while a lamp burns ahead and somebody is beside it |
| Eleven 4, Return to Sender | yes | vehicles, from stop to stop in the storm | Ryu: people on foot at the switches | some guns are never blind, and their switch is on the side of the other |
| Eleven 5, The Last One Home | yes | builds, and holds the light | Ryu: finds her boats and brings them home, the last one herself | boats only answer while somebody stands at the light; at the end the office comes by land and by sea at once |

## How a file is written

A mission for two is a small file in `data/missions/together`. It is laid over the mission for one, so the story is written once.

- `"of"`: the id of the mission for one. `"id"`: its own id, which is that one and `two`.
- `"friend"`: the number of the player whom the second person leads. He has to be on the side of the first.
- `"parts"`: two texts of a few words, what each does. They stand at the table.
- `"tight"`: true where vehicles have to stand exactly where they are sent, and do not find themselves room ([drills.md](drills.md), how units stand).
- `"lasts"`: the minutes that two need on each level, measured with two pilots. The table shows that of the chosen level.
- `"goals"` and `"events"`: one with an id that is there already takes its place, any other is added. `"without"` takes some away by their ids.
- `"places"`: added one by one. **Everything else** (units, briefing, players, things…) replaces all that was there.
- In a deed, `"for": 0` or `"for": 1` gives a goal to one of the two, or says a line to one. Left out, it is for both. Each person has one goal at a time.
- `"who"` knows `"first"` and `"second"`, for the units of each. `"own"` are the units of both.
- `"holds": "tag"`: these stop shooting. `"fights": "tag"`: they shoot again.
- New lines are text only, because no new voices are recorded. A line that is word for word as in the mission for one has its voice.
- `dotnet …SpeedTest.dll missions nine4two Hard story` plays it with two pilots, and `ground "Great Delta" 900 600 1200 900 10` prints the land.


## Decisions

- **The friend is the partner of the story,** never a second player from nowhere. So the voices, the faces and the jokes stay right.
- **In Station Eleven the friend is France** (missions 1 to 3), who made friends with Hatem in Station Nine, and then Ryu, who changes sides in the story. The player is Hatem himself, and his face must not stand at the table twice.
- **Exactly two.** No mission has honest work for three. When the friend leaves, the pilot of the tests leads his army for his goal, so the one who stays can still win. The computers of other matches would build a base and know nothing of a goal.
- **A small file over the old one,** not a copy. The mission for one is not touched: every one of them has the same fingerprints as before.
- **Two people get other work, and more enemies.** The numbers are measured with two pilots.
- **Won together opens the next one, for both and also alone.** The time is kept apart, because two are quicker or slower than one.
- **The host needs to have a mission open,** the friend does not. What the host has open alone is open together.
- **A person who has lost everything gets help.** In a mission for one that would be the end, but a friend must not sit and watch.
- **The mission is lost for both** when nobody of the two can go on, when the only base is lost, or when the story says so.
- **A film and a save** work as in every match together. In a save that is played on alone the pilot leads the friend.
- **The Mount for two keeps its own sea and view.** For one the sea comes after 2:20, for two later: the road has to be fought for first, and the ships come with the water. With the short sea two pilots lost it on Admiral. Since December 30, 2026 the waits in the middle of The Mount, Nine Arms and First Shift are shorter for two as well: [mission-pace.md](mission-pace.md).
- **The camera begins at your first units.** This was promised for all missions without a base and did not happen; now it does, also for one person.

## Measured

Two pilots play in place of the people (`missions NAMEtwo LEVEL skill=70 friend=70`). At 100 % they use their whole army all the time, at 70 % they use less of it. Each number is one match, and the losses are ours and theirs together for both people.

| | Easy | Medium | Hard | Admiral | 70 % and 70 % | A friend who does nothing |
| --- | --- | --- | --- | --- | --- | --- |
| Nine 1, The Mount | 13:05, 13/52 | 12:38, 23/81 | 13:24, 72/99 | 14:05, 94/105 | won up to Medium | lost from Medium on; Easy can be won |
| Nine 3, Cold Post | 12:46, 17/42 | 13:43, 36/66 | 16:05, 95/85 | 16:24, 169/102 | won up to Hard | always lost |
| Nine 4, Nine Arms | 9:49, 36/45 | 10:14, 55/79 | 14:43, 155/91 | 12:18, 174/94 | won on Medium and Hard | lost (Medium and Hard) |
| Nine 5, Relieved | 15:19, 34/45 | 18:09, 75/103 | 19:24, 87/149 | 27:15, 141/289 | won up to Hard | always lost |
| Ten 1, The Parcel | 13:40, 13/59 | 13:40, 40/106 | 13:40, 86/140 | 13:40, 110/96 | won up to Medium | always lost |
| Ten 3, Trial Day | 13:30, 18/53 | 13:58, 31/89 | 13:59, 88/110 | 14:01, 165/143 | won up to Hard | always lost |
| Ten 4, Hide and Seek | 12:11, 13/32 | 13:37, 32/64 | 12:52, 60/80 | 13:22, 110/110 | won up to Hard | always lost |
| Ten 5, First Shift | 11:39, 21/40 | 11:37, 21/49 | 11:37, 83/91 | 11:34, 131/84 | won up to Hard | always lost |
| Eleven 1, The Wrong Light | 10:40, 15/34 | 10:51, 17/48 | 14:14, 73/88 | 17:03, 137/146 | won up to Hard | always lost |
| Eleven 2, The Stove | 16:30, 59/69 | 16:30, 63/125 | 16:30, 97/187 | 16:30, 172/267 | won up to Hard | always lost |
| Eleven 3, This Way, Please | 14:05, 23/48 | 13:24, 48/61 | 17:47, 116/116 | 22:18, 256/144 | won up to Hard | always lost |
| Eleven 4, Return to Sender | 16:50, 63/61 | 16:17, 72/70 | 16:02, 135/84 | 15:22, 192/102 | always won, 3 minutes later | always lost |
| Eleven 5, The Last One Home | 12:58, 20/50 | 12:42, 52/74 | 14:29, 72/152 | 17:17, 128/236 | always won, up to 5 minutes later | always lost |

In Hide and Seek and The Last One Home a few places moved by some metres after these numbers were taken; both were won again on every level. The other way round, with the player idle and the friend at work, Hide and Seek and The Last One Home can be won on Easy.

Each of them was also played to its end over a bad network (40 ms, 30 ms uneven, 3 % lost, 2 % twice), and both computers agreed.

## Seen on the screen

All thirteen were looked at in two windows. For Nine Arms, Relieved, Trial Day and The Last One Home that was the first minutes. The other nine were played by pilots on Medium from the first second to the page of the result, and won. What was changed after that:

- **Names and goals in dark colours are lighter.** The dark green of Russia could hardly be read on the panels.
- **The arrow to the goal is never hidden.** When the goal lay straight behind the clock of the sea there was no arrow at all. It now comes in as far as it has to.

`tools/together.sh FOLDER 1280x720 --mission=nine1two --robots --pace=300 --follow` makes these pictures, with `AT` for the ticks.

## Not proven

- No two people have played any of it. The pilots do not talk, wait badly for each other, and never have an idea.
- Nine Arms on Admiral depends on luck: of four matches with other dice the pilots win three.
- Where the sea sets the clock (all of Station Ten, The Stove) a higher level is not longer, only bloodier.
- Return to Sender and The Last One Home may still be too easy for two good players on Hard and Admiral. They were made harder there once, and pilots at 70 % win them, only later.
- In Relieved one can wait up to three minutes for the other at an arm. Its times change by minutes with small changes of the file.
