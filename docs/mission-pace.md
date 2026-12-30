# Missions without waiting

People who played the missions wrote that most of The Mount was waiting, that The Parcel asks for a hold of nine minutes, and that the box of the speaker lies over the place of the goal. This page says how waiting was measured, what was changed, and what is not known.

## What a player notices

- **The Parcel** takes 8 minutes and not 14. The hold in the fortress is half as long. The goal counts the crates, the first crate and your army stand in the middle of the picture, and the truck can no longer be cut off by the sea.
- **The Mount** takes six minutes and not eleven. When the Mount wakes nobody holds and waits for the sea: two ships are yours, an arrow stands over them, a press on the goal takes both, and you go for the mast at high water. If they do not manage it, the tanks do when the sea leaves.
- **Nine Arms** takes 11 minutes and not 13. The day manager comes after 1:40 of your shift and not after 3:45, and the submarine begins half way up the river.
- **First Shift** has an end that one sees: the last wave crosses the sand, Station Ten starts the sea alone, and they stand in it.
- **This Seat Is Taken** and **After You** begin with 50 seconds of a falling sea, and not with almost two minutes.
- **Whoever speaks makes room.** If the place of the goal would lie under his box, the box stands beside the corner until he is done. This is so in every mission.

No line is new and none is gone, and no text is new. The voices are the ones that were recorded.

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
| Nine Arms | 13:26 | 10:56 | 36 s | 20 s | 73% | 52% | 6:20 Be the night shift | 3:45 Be the night shift |
| First Shift | 13:51 | 12:07 | 38 s | 24 s | 80% | 81% | 3:54 Hold the lever until low water | 3:54 Hold on until the sea comes |
| This Seat Is Taken | 12:47 | 10:38 | 80 s | 41 s | 0% | 4% | 2:50 Keep three chairs | 2:50 Keep three chairs |
| After You | 12:35 | 10:53 | 80 s | 41 s | 0% | 0% | 2:45 Guard the door while both pull | 2:45 Guard the door while both pull |

First Shift still stands for four fifths of its time: it is a mission about a lever, and somebody has to be at it.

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
| And the missions for two? | They stay as they were. What they took from a changed mission stands in their own file now. Four matches on Medium end with the same fingerprint as before | There each person has work of his own, and the numbers were measured with two |
| A mission that was saved before? | It does not go on in the new version, and the game says so | That is so with every save of another version: [saves.md](saves.md) |

![The first seconds of The Parcel: the goal, the crate and the army in one picture](../design/shots/mission-pace-parcel.jpg)

![First Shift: the last wave stands on the sand, and the sea comes in](../design/shots/mission-pace-shift.jpg)

![The Mount at high water: the ships are yours](../design/shots/mission-pace-mount.jpg)

## What was measured

The pilot of the tests with its whole army and six dice on each level: how many it won, and in what time.

| | Easy | Medium | Hard | Admiral |
| --- | --- | --- | --- | --- |
| The Parcel | 6 of 6, 7:46 to 7:59 | 6 of 6, 7:49 to 8:01 | 6 of 6, 7:50 to 8:08 | 5 of 6, 8:02 to 8:21 |
| The Mount | 6 of 6, 5:23 to 5:51 | 6 of 6, 5:47 to 6:14 | 6 of 6, 7:22 to 7:38 | 6 of 6, 7:25 to 8:17 |
| Nine Arms | 6 of 6, 8:57 to 13:53 | 6 of 6, 9:17 to 10:56 | 6 of 6, 9:21 to 23:37 | 4 of 6, 15:41 to 25:31 |
| First Shift | 6 of 6, 12:06 to 12:11 | 6 of 6, 12:07 to 12:08 | 6 of 6, 12:07 to 12:08 | 6 of 6, 12:07 to 12:10 |
| This Seat Is Taken | 6 of 6, 9:59 to 11:14 | 6 of 6, 10:32 to 11:41 | 6 of 6, 11:30 to 12:09 | 5 of 6, 12:31 to 13:03 |
| After You | 6 of 6, 10:22 to 10:45 | 6 of 6, 10:20 to 10:54 | 5 of 6, 10:22 to 11:08 | 6 of 6, 10:23 to 11:41 |

Before, on Admiral with the same six dice: The Mount 4 of 6, This Seat Is Taken 4 of 6, After You 6 of 6.

Whoever does nothing loses each of them, on Easy and on Admiral. A save in the middle goes on in the same way, and a replay shows the same.

Nine Arms had a fault that luck decided: with some dice the soldiers did not get into the boats before the sea rose, more than six minutes. Camp and pier lie a little further west now, and with eight dice the first boat is across after 30 to 37 seconds.

## The code

| | |
| --- | --- |
| `src/SpeedTest/Pace.cs` | The measure |
| `game/CommanderCard.cs` | The box that makes room |
| `game/GoalPanel.cs`, `Battle.SelectWith` | A press on the goal takes all of a kind that stand together, also the four post trucks of Cold Post |
| `src/Rules/MissionPilot.cs` | Who is needed for a goal that is an enemy attacks it |
| `src/Rules/MissionStars.cs` | `"counts": "Opened"`: how many crates are open |
| `data/missions/station-*.json` | Everything else |

## Not proven

- **Whether it feels short to a person.** The Mount was played by hand up to the ships, everything else only by the pilot. A person needs longer to look and to decide, above all in the first mission, where the sea now comes after 3:20 and not after 3:50. If he is late he still has 90 seconds on Easy and 60 on the other levels.
- **Nine Arms** can still take over 20 minutes with other dice on Hard and Admiral, when the pilot does not get hold of both gates. The dice of the game are fixed, and with them it takes the time of the table.
- **The missions for two** wait where they waited before. The worst is Nine Arms for two: 7 of its 25 minutes are empty.
- **Next in line** are Hush! (50 seconds at the start) and This Way, Please (58 seconds at the start).
