# Missions without waiting

People who played the missions wrote that most of The Mount was waiting, that The Parcel asks for a hold of nine minutes, and that the box of the speaker lies over the place of the goal. This page says how waiting was measured, what was changed, and what is not known.

## What a player notices

- **The Parcel** takes 8 minutes and not 14. The hold in the fortress is half as long. The goal counts the crates, the first crate and your army stand in the middle of the picture, and the truck can no longer be cut off by the sea.
- **The Mount** takes six minutes and not eleven. When the Mount wakes nobody holds and waits for the sea: two ships are yours, an arrow stands over them, a press on the goal takes both, and you go for the mast at high water. If they do not manage it, the tanks do when the sea leaves.
- **Nine Arms** takes ten minutes and not 13. The sea waits 1:40 for your boats, and the mark of the landing lies in the water, where a boat can go. The day manager comes after 1:40 of your shift and not after 3:45, and the submarine begins half way up the river.
- **First Shift** takes under ten minutes and not 14, and there is something to do at once: a gun stands beyond the sand, and you have more than two minutes to destroy it before the sea is back. Every goal says that somebody has to be at the lever. At the end the last wave crosses the sand, Station Ten starts the sea alone, and they stand in it.
- **Nine Arms, First Shift and The Mount for two** are shorter too: 25 minutes became 10, 14 became 12, 15 became 13.
- **Hush! and This Way, Please** begin half a minute earlier.
- **This Seat Is Taken** and **After You** begin with 50 seconds of a falling sea, and not with almost two minutes.
- **Whoever speaks makes room.** If the place of the goal would lie under his box, the box stands beside the corner until he is done. This is so in every mission.

No line is new and none is gone: the voices are the ones that were recorded. Five goals have a new text, in all twelve languages.

## How it is measured

`dotnet run -c Release --project src/SpeedTest -- pace [ID] [LEVEL] [long] [luck=N] [file=PLAN.json]` plays the missions with the pilot of the tests. For each second it asks whether the player has something to do, to decide or to see: a shot by or at his units, a new goal, help that arrives, a new enemy in sight, another sea or other weather. Words alone do not count.

- **Empty minutes**: fewer than 15 such seconds.
- **Longest gap**: the longest time without one.
- **Stands**: how much of the mission most of the army has not moved 15 m in half a minute. With a base this says nothing.
- **Longest hold**: the longest time with a goal that only a clock ends.

**The first two did not find what people complained about.** The Mount had no empty minute, because somebody always shoots. Its army stood for 85 % of the time. So the last two numbers chose the missions.

## All missions before, on Medium

"Tell a friend" is the one thing for which a mission is there.

| Mission | Tell a friend | Length | Empty minutes | Longest gap | Stands | Longest hold |
| --- | --- | --- | --- | --- | --- | --- |
| The Mount | The man you have just beaten knocks: his men are wet, may they come in? | 10:49 | 0 of 10 | 45 s | 85% | 4:34 |
| The Toll | You save up for the toll, and it was the toll for one. You are three | 18:13 | 0 of 18 | 34 s | base | 6:52 |
| Cold Post | Trucks full of mail over ice with mines in it, and then the letter has no stamp | 16:08 | 0 of 16 | 28 s | 38% | 3:26 |
| Nine Arms | You break in at night, and the station takes you for the night shift. Then the day manager comes: a giant | 13:26 | 0 of 13 | 36 s | 73% | 6:20 |
| Relieved | Both commanders in one car, and they drive it into the middle of a battle | 23:06 | 0 of 22 | 19 s | base | 0:00 |
| The Parcel | The parcel says good morning and starts the sea, while you stand in it | 13:40 | 0 of 13 | 11 s | 53% | 8:34 |
| Half a Handbook | You fetch half a handbook, and the machine gives its own half away, because somebody said please | 16:25 | 0 of 16 | 7 s | base | 6:40 |
| Trial Day | A lever that moves the sea. You stand at it, and a ship and a tank take turns | 13:01 | 0 of 12 | 27 s | 36% | 3:55 |
| Hide and Seek | The one you look for calls "Warmer!" itself | 18:05 | 2 of 17 | 121 s | 45% | 2:00 |
| First Shift | The last wave stands on the sand when the sea comes in | 13:51 | 0 of 13 | 38 s | 80% | 3:54 |
| The Wrong Light | The lighthouse stands up and walks away | 11:52 | 0 of 11 | 24 s | 0% | 3:10 |
| The Stove | A walking stove goes out in the sea, and then it is yours | 16:30 | 0 of 16 | 13 s | base | 6:50 |
| This Way, Please | You lead a giant with street lamps | 13:33 | 1 of 13 | 58 s | 0% | 3:30 |
| Return to Sender | You drive past guns in a sandstorm | 11:22 | 0 of 11 | 19 s | 0% | 4:35 |
| The Last One Home | Eight boats to bring home, and the light goes out before the last one | 14:02 | 0 of 13 | 19 s | base | 5:30 |
| This Seat Is Taken | Your chair stands there, so it is yours. Then Grandma brings her own | 12:47 | 1 of 13 | 80 s | 0% | 2:50 |
| Hush! | You rob her on tiptoe, with tanks, while she robs you | 12:38 | 1 of 12 | 50 s | 20% | 3:00 |
| Tea Break | Where Sesame pours tea nobody shoots, so you drive past the guns behind his tray | 21:54 | 0 of 22 | 25 s | base | 5:30 |
| Sit! | An island on six legs sits down, because she says so | 21:45 | 0 of 22 | 15 s | base | 5:43 |
| After You | Twelve glasses in the middle of a battle, and every hit breaks one | 12:35 | 1 of 12 | 80 s | 0% | 2:45 |

The gap of two minutes in Hide and Seek is the pilot's: it waits for the mark, and a person looks for the station meanwhile. In The Toll, Half a Handbook, The Stove, The Last One Home and Tea Break the longest hold is the time in which one builds an army.

## The six that were changed

| Mission | Length | now | Longest gap | now | Stands | now | Longest hold | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| The Parcel | 13:40 | 7:58 | 11 s | 4 s | 53% | 24% | 8:34 Hold it until the sea leaves | 3:52 Hold it until the sea leaves |
| The Mount | 10:49 | 6:02 | 45 s | 14 s | 85% | 56% | 4:34 Hold until the sea leaves | 2:11 Hold the Mount until high water |
| Nine Arms | 13:26 | 9:36 | 36 s | 19 s | 73% | 35% | 6:20 Be the night shift | 4:00 Be the night shift (3:45 until 0.30) |
| First Shift | 13:51 | 9:47 | 38 s | 24 s | 80% | 61% | 3:54 Hold the lever until low water | 2:34 Hold the lever until water comes |
| This Seat Is Taken | 12:47 | 10:38 | 80 s | 41 s | 0% | 4% | 2:50 Keep three chairs | 2:50 Keep three chairs |
| After You | 12:35 | 10:53 | 80 s | 41 s | 0% | 0% | 2:45 Guard the door while both pull | 2:45 Guard the door while both pull |

First Shift was changed twice: first only its end, then the rest (see below).

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| Fill the holds, or cut them? | Cut. In The Parcel and The Mount the sea runs at normal speed and not at half | A shorter hold with the same enemies is a better one |
| What does one do on an island at high water? | Sail. The ships that Loretta sent to look on belong to the player | The mast stood in sight for four minutes, and nobody could do anything about it |
| Can the mast fall before the sea leaves? | Yes, on Easy it mostly does. Then Hatem's line about the sea is not heard | Whoever finds a way of his own is right |
| How does one see that the ships are there? | The goal is given once more when they come, with an arrow over them. A press on it takes them and shows them | Played by hand they were only a dot on the small map. The pilot had never noticed |
| May one leave the Mount for the mast? | Not with everybody: if nobody is there and the machine takes it, the mission is lost, as before | Two places at once is the decision |
| Why did the truck come back at the hill? | On its old place the sea cut it off, and one waited three minutes for a defeat | Nobody may wait for something that cannot happen any more |
| Why do the last ones in First Shift walk into the sea? | They are `bold`: they never look at it | It is what the mission is about, and until now nobody saw it |
| And the missions for two? | The three longest waits are shorter: Nine Arms, First Shift, The Mount. The others stay as they were | There each person has work of his own. What a friend must do to win stays the same |
| A mission that was saved before? | It does not go on in the new version, and the game says so | That is so with every save of another version: [saves.md](saves.md) |

## Played by hand

Somebody who knew nothing played First Shift, and then Nine Arms and the first minutes of First Shift were played in the drawn game, order by order. The pilot had won all of it. This is what only a hand found:

| What happened | What it is now |
| --- | --- |
| First Shift: "Take the guns" came 45 seconds before the sea. Three tries, and none got there | There are more than two minutes for it. Three tanks that are sent at once arrive with the sea still out |
| First Shift: an attack destroys the gun, so nobody could ever take it. The pilot never had one either | "Destroy the guns, guard the lever", and it counts when the last gun falls |
| First Shift: everybody left the lever, the sea stood still, and nothing said why | Each goal names the lever |
| First Shift: the goal of the guns stayed until high water, when nobody could go there any more, and then it was crossed off as if it were done | 40 seconds after the sea turns the goal is the lever again |
| First Shift: did one have to attack the last wave? | "Stay here, the sea stops them" |
| First Shift: nothing to do for a minute at the end | The last words come closer together: 43 seconds |
| Nine Arms: a boat that was sent to the mark waited five minutes for high water | The mark lies in the channel, and the sea stays as it is for the first 1:40 |
| This Seat Is Taken: it began over empty water, with the army and the goal outside the picture | It begins at the beach, with both in it |
| Nine Arms: "Land" was crossed off while everybody still sat in the boat | It counts who has got out |

Nine Arms by hand on Medium took 12:30, with half the first army lost because the tanks were not taken along.

![The first seconds of The Parcel: the goal, the crate and the army in one picture](../design/shots/mission-pace-parcel.jpg)

![Nine Arms: the day manager comes through the south gate](../design/shots/mission-pace-arms.jpg)

![First Shift: the last wave stands on the sand, and the sea comes in](../design/shots/mission-pace-shift.jpg)

![The Mount at high water: the ships are yours](../design/shots/mission-pace-mount.jpg)

## What was measured

The pilot of the tests with its whole army and six dice on each level: how many it won, and in what time.

| | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| The Parcel | 6 of 6, 7:46 to 7:59 | 6 of 6, 7:49 to 8:01 | 6 of 6, 7:50 to 8:08 | 5 of 6, 8:02 to 8:21 |
| The Mount | 6 of 6, 5:23 to 5:51 | 6 of 6, 5:47 to 6:14 | 6 of 6, 7:22 to 7:38 | 6 of 6, 7:25 to 8:17 |
| Nine Arms | 6 of 6, 8:17 to 10:57 | 6 of 6, 9:12 to 12:44 | 6 of 6, 9:58 to 25:18 | 6 of 6, 9:24 to 15:15 |
| First Shift | 6 of 6, 9:46 to 9:51 | 6 of 6, 9:47 to 9:48 | 6 of 6, 9:47 to 9:48 | 6 of 6, 9:47 to 9:48 |
| This Seat Is Taken | 6 of 6, 9:59 to 11:14 | 6 of 6, 10:32 to 11:41 | 6 of 6, 11:30 to 12:09 | 5 of 6, 12:31 to 13:03 |
| After You | 6 of 6, 10:22 to 10:45 | 6 of 6, 10:20 to 10:54 | 5 of 6, 10:22 to 11:08 | 6 of 6, 10:23 to 11:41 |

Before, on Admiral with the same six dice: The Mount 4 of 6, This Seat Is Taken 4 of 6, After You 6 of 6.

Whoever does nothing loses each of them, on Easy and on Admiral. A save in the middle goes on in the same way, and a replay shows the same.

Nine Arms had two faults that luck decided. With some dice the soldiers did not get into the boats before the sea rose; camp and pier lie a little further west now. And a boat that left late was caught by low water half way; now the sea waits.

## In Arabic

Each of the twenty missions was looked at in Arabic at three moments: its longest goal, its longest line, its last line. No text is missing, cut off or under another one.

## The code

| | |
| --- | --- |
| `src/SpeedTest/Pace.cs` | The measure |
| `src/Rules/SeaClock.cs` | `{"skip": 80}`: the high or low water that is now is so many seconds shorter |
| `game/CommanderCard.cs` | The box that makes room |
| `game/GoalPanel.cs`, `Battle.SelectWith` | A press on the goal takes all of a kind that stand together, also the four post trucks of Cold Post |
| `src/Rules/MissionPilot.cs` | Who is needed for a goal that is an enemy attacks it. The pilot brings everybody ashore, also when the goal has changed meanwhile |
| `src/Rules/MissionStars.cs` | `"counts": "Opened"`: how many crates are open |
| `data/missions/station-*.json` | Everything else |

## Not proven

- **Whether it feels short to a person.** Five missions were played by hand at least in part, four of them by somebody who had written them. No player has seen any of this.
- **First Shift to its end by hand** in its last form: its first three minutes were played, and the rest by the pilot.
- **Nine Arms** can still take 25 minutes on Hard, one time in six, when the pilot does not get hold of both gates.
- **This Seat Is Taken** was played by hand up to the first chair, **After You** not at all. The pilot plays both to the end.
- **The missions for two** were only played by pilots. This Way, Please for two still has a gap of 90 seconds before the last lamp, and Hide and Seek for two one of 47.
