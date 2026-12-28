# Missions with a friend

Every campaign has a partner of the player: Loretta Tarbrook, Gleb Zalivnov, Hatem Elgisrawy, Ryu. In a mission together the friend is this partner. This page says which missions two can play, who does what, how such a file is written, what was decided and what was measured. How a mission works at all stands in [missions.md](missions.md), and how a match together works in [together.md](together.md).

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
| Nine 1, The Mount | yes | storms the Mount and holds its walls | blocks the road at low water, then stops the boats with ships at high water | her ships can shell the mast, but only while the player sees it |
| Nine 2, The Toll | **no** | | | three bases side by side: two people would do the same thing twice |
| Nine 3, Cold Post | yes | drives the post and holds the fortress | clears the ice of mines, then brings the ship | the post cannot drive where nobody has cleared |
| Nine 4, Nine Arms | yes | lands with boats and takes the west gate | flies with helicopters, takes the big guns and the east gate | the guns on the hill sink every boat; the switch of the flak that keeps the helicopters away is in the west gate; both gates at one moment |
| Nine 5, Relieved | yes | leads one car and one commander by land | leads the other car and commander, by sea | both stand at the arm at one moment |
| Ten 1, The Parcel | yes | opens the crates | takes the fortress, opens it and covers the drive | the parcel only gets through under his guns |
| Ten 2, Half a Handbook | **no** | | | two equal bases again |
| Ten 3, Trial Day | yes | stands at the lever, which starts and stops the sea | brings the ship, which needs water, and the tank, which needs ground | he can only move when the other gives him water or takes it away |
| Ten 4, Hide and Seek | yes | keeps the guards away | stands beside Ten | they come from two sides at once |
| Ten 5, First Shift | yes | holds the lever | fights on the sand, and has to be off it before the sea comes | the lever drowns friends too |
| Eleven 1, The Wrong Light | yes | boats that hover and fight | submarines that see, and the heavy ship that shoots | the ship only hits what somebody sees |
| Eleven 2, The Stove | yes | builds, and stands in the way | guards Eleven and the coast | later each has a giant, and one alone is not enough |
| Eleven 3, This Way, Please | yes | lights the lamps ahead | walks with the giant | it goes where a lamp burns, and only there |
| Eleven 4, Return to Sender | yes | vehicles | people on foot under the guns, at the switches | each switch blinds the guns that stop the other |
| Eleven 5, The Last One Home | yes | builds, and holds the light | brings the boats home by sea | no boat finds home without the light |

## How a file is written

A mission for two is a small file in `data/missions/together`. It is laid over the mission for one, so the story is written once.

- `"of"`: the id of the mission for one. `"id"`: its own id, which is that one and `two`.
- `"friend"`: the number of the player whom the second person leads. He has to be on the side of the first.
- `"parts"`: two texts of a few words, what each does. They stand at the table.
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
- **Exactly two.** No mission has honest work for three. When the friend leaves, the pilot of the tests leads his army for his goal, so the one who stays can still win. The computers of other matches would build a base and know nothing of a goal.
- **A small file over the old one,** not a copy. The mission for one is not touched: every one of them has the same fingerprints as before.
- **Two people get other work, and more enemies.** The numbers are measured with two pilots.
- **Won together opens the next one, for both and also alone.** The time is kept apart, because two are quicker or slower than one.
- **The host needs to have a mission open,** the friend does not. What the host has open alone is open together.
- **A person who has lost everything gets help.** In a mission for one that would be the end, but a friend must not sit and watch.
- **The mission is lost for both** when nobody of the two can go on, or when the story says so.
- **A film and a save** work as in every match together. In a save that is played on alone the pilot leads the friend.
- **The camera begins at your first units.** This was promised for all missions without a base and did not happen; now it does, also for one person.

## Measured

Two pilots play in place of the people (`missions NAMEtwo LEVEL skill=70 friend=70`). At 100 % they use their whole army all the time, at 70 % they use less of it. Each number is one match, and the losses are ours and theirs together for both people.

| | Easy | Medium | Hard | Admiral | 70 % and 70 % | A friend who does nothing |
| --- | --- | --- | --- | --- | --- | --- |
| Nine 1, The Mount | 14:49, 9/62 | 14:51, 18/94 | 15:07, 93/105 | 16:50, 144/121 | won up to Medium | lost from Medium on; Easy can be won |
| Nine 3, Cold Post | 12:46, 17/42 | 13:43, 36/66 | 16:05, 95/85 | 16:24, 169/102 | won up to Hard | always lost |
| Nine 4, Nine Arms | 14:10 | 14:27 | 22:54, 186/137 | 34:19, 478/164 | won on Medium and Hard | lost (Medium and Hard) |
| Nine 5, Relieved | 15:19, 34/45 | 18:09, 75/103 | 19:24, 87/149 | 27:15, 141/289 | won up to Hard | always lost |

Each of them was also played to its end over a bad network (40 ms, 30 ms uneven, 3 % lost, 2 % twice), and both computers agreed.

## Not proven

- No two people have played any of it. The pilots do not talk, wait badly for each other, and never have an idea.
- Nine Arms on Admiral is on the edge: of three pairs of pilots (100, 95 and 90 %) two won, in more than half an hour.
- In Relieved one can wait up to three minutes for the other at an arm. Its times change by minutes with small changes of the file.
