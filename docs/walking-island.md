# The walking island

One enemy as large as a coast, for one to four people together. A match of its own, 15 to 25 minutes.

**State: done.** PLAY, "The walking island"; with friends at the table of PLAY TOGETHER. What is not proven stands [at the end](#not-proven).

**In one line:** the quiet island before your shore stands up and walks to you. At high water it walks. At low water it kneels in the mud, and you can go up on it.

![It walks: a foot comes down in the sea](../design/shots/isle-rises.jpg)

## Three acts

1. **It comes.** An island lies in the sea, with a wood, a village and a lighthouse. When the sea rises for the first time two lights open under its cliff, and it stands up. Water runs off it for a long time. It walks with the high water, a tide at a time.
2. **It is hurt.** After a third of its parts the rock breaks off and falls into the sea, and stays there. Below is a fortress: steel, steps, rows of lit windows. It walks lighter and shoots faster, and it burns.
3. **It runs.** After two thirds the peak splits and the heart lies open. It waits for no tide any more: it goes straight for the nearest base. Now it is a race.

**The end:** the heart goes out, then one row of windows after the other. Legs give way, the island leans, breaks and sinks to its terraces in a great wave. It stays for ever, an island before your shore. Its lighthouse goes on again.

## The parts

| Part | What it does | When it is gone |
| --- | --- | --- |
| Terrace guns | Shell bases and ships from far. A red ring shows where, seconds before | That side is quiet |
| Hangar | Aircraft come out of it | None come |
| Yard | Boats at high water, tanks down the ramps at low water | None come |
| Shield | Swallows shots from outside while it stands in the sea. At low water it is off | It never comes back |
| Six legs | Carry it | It is slower with each one, and leans |
| Heart | Beats behind the rock, light shows through the cracks | You have won |

- **At high water** ships, aircraft and long guns reach it. **At low water** ramps come down, and soldiers and tanks drive up into the village.
- **The same clock as always:** the ground on it is as dangerous as the flats around it. Units leave in time by themselves. What is still there when it stands up falls.
- **It always shows before** what it does: red rings, its two lights that look where it goes, a horn before it stands up, dust before it kneels.
- **Everybody sees it from far,** also through the clouds. What its parts do shows only from near.

## Won and lost

**Won:** the heart is out. **Lost:** it has trampled the last base. Nothing else counts.

## The shape: three ideas

A fresh judge who knew nothing of our opinion gave marks from 1 to 10 for awe, how well one reads it, how new it is, its story, and its end.

| Idea | Marks of 50 | What the judge said |
| --- | --- | --- |
| A. A fortress on four piers | 27 | Guns and hangar are clearest, but it looks parked, and one knows it from other games |
| **B. A torn piece of coast on six legs** | **39** | Peaceful above, a machine below. Best story and best end |
| C. Something old from the sea floor | 30 | Best face. From the usual height a brown field with spikes |

![A](../design/shots/island-idea-a-fortress.jpg)
![B](../design/shots/island-idea-b-torn-coast.jpg)
![C](../design/shots/island-idea-c-old-one.jpg)

In each: the usual height of the player on the left, a soldier on the beach and the view from far on the right. They are quick block models, made in Blender and not in the game.

**B is built, with these repairs:**

- A bare ring around each gun, half as many trees, and one colour for all that shoots.
- Knees higher than the rim, joints that glow, large splashes: one must see from above that it walks.
- Shield, yard and heart get an outline and a light of their own. The heart shows through cracks from the start.
- Ramps that one sees.
- From C it takes the face, from A the fortress inside.

## How it goes

The map is Skerry Bay (`src/NewCoast/Own/SkerryBay.cs`), a bay with skerries that is drawn for this match: bases on the south shore, side by side, the island in the north. It is the same bay for one player and for four.

| When | What |
| --- | --- |
| 0:00 | It lies in the bay and sleeps. Nobody can hurt it |
| 2:30 | The sea comes. It stands up |
| Each high water | It walks. Its guns shoot, its boats and aircraft come |
| Each low water | It kneels. Four ramps come down, and its tanks. Its shield is off, its guns shoot less than half as often |
| 5 of 14 parts gone | Second act: the rock breaks off |
| 9 parts gone, or it is ashore | Third act: the heart is open. It waits for no tide |

- **The sign at the upper left** is the island seen from above, turned as on the small map. Each part has a ring that is its health. One line says when it kneels down or stands up. A click shows a part, a right click sends the selected units against it.
- **On the small map** it has its own outline, dots that run where it goes, and the places it will hit.
- **It is never hidden.** Under clouds one sees it too, and its parts can be shot at by whoever reaches so far. What it sends out is hidden like every other unit.
- **It keeps 310 m away** from the nearest base until it goes ashore, so its first shells hit outposts and ships, not the command.
- **Money, units, powers and giants** are those of the usual match. The sea always goes at the normal pace, because everything here hangs on it.

![It kneels: ramps on the mud, and the sign at the upper left](../design/shots/isle-kneels.jpg)

## The rules

- `src/Rules/Isle.cs` has its plan and the table of the levels, `Match.Isle.cs` what it does, `World.Isle.cs` how it is hurt, `Map.Isle.cs` the ground on it, `Builder.Isle.cs` how computers fight it. `Match.Isle` and `World.Isle` are null in every other match, and those stay exactly as they were.
- Its parts are units without a drive that the island carries. So every gun, order and picture knows them already.
- All in whole numbers, and the same on every computer. A save in the middle goes on exactly alike (`IsleTests`).
- **When its heart opens while it kneels** it stays down for 12 seconds more and shakes for another 12. Who stands on it can use that moment for the heart. Then his units get off by themselves.
- **No advice cards** in this match.
- **Friends can give each other** money and units, and who has lost his base stays in the match, as in [survival](survival.md#with-friends).
- When the heart is out the match goes on for 17 seconds (`IslePlan.FallsFor`), so that everybody sees it fall, and only then it is won.

| Level | mm a tick | Parts take | Money of the first tide | Between two salvos | Harm |
| --- | --- | --- | --- | --- | --- |
| Easy | 58 | 28% | 700 | 30 s | 45% |
| Medium | 68 | 75% | 2,600 | 18 s | 85% |
| Hard | 72 | 195% | 5,200 | 15 s | 100% |
| Admiral | 76 | 310% | 9,500 | 12 s | 120% |

| Players | 1 | 2 | 3 | 4 |
| --- | --- | --- | --- | --- |
| Its parts take | 100% | 200% | 220% | 250% |
| Its money | 100% | 185% | 190% | 210% |

The second player counts most, because two can do two things at once. **From the fourth high water on** (after 26:30) it walks half as fast again, so a long match comes to its end.

## How it is made

- **The model** is a program: `tools/blender/isle.py` makes `game/assets/scenery/isle.glb` (149,000 triangles in 30 pieces that move by themselves) and the picture of its deck. `game/IsleModel.cs` hangs them together: legs with two joints, ramps, the crane, the ball of the shield, the peak that opens.
- **`game/isle.gdshader`** paints it: rock in layers, grass, steel with rust, windows, fire in the cracks. Weed grows as high as the sea reaches. A point looks into 11 pictures at most; the first version needed 23.
- **`game/Battle.Isle.cs`** has the water that runs off it, the steps, the waves, its end and the view that watches it. **170 gulls** live on it and fly up before anything happens (`Battle.Isle.Birds.cs`). They are 2 m wide, because larger ones make it small.
- **The sea at its legs** (`LegWater.cs`, `leg_water.gdshader`): it piles up before each leg and runs off behind it. A foot that comes down makes the largest splash of the game.
- **Its eyes** are warm lamps behind glass. They are bright only at night, before it gets up and before they burn a line.
- **The view** goes up over the island when one looks from near, so nobody is inside the rock.
- **Music:** it stands up and breaks with the piece of the giants, and with an open heart the last piece plays. When it is won the night is over.
- **The film** of a match has three scenes of its own: it stands up, it breaks, it falls. No camera stands in its rock. The air is clearer than in other films, because every camera is far away from it.

![Six pictures from the film of a match that was really played](../design/shots/isle-film.jpg)

## Measured

Computers in place of the players, each of the same level as the island, 12 matches for each cell, seeds 1 to 12 (December 29, 2026). Won matches of 12, and the minutes on average with the shortest and the longest:

| Level | 1 player | 2 players | 3 players | 4 players |
| --- | --- | --- | --- | --- |
| Easy | 6, 19 (14 to 25) | 12, 24 (19 to 27) | 12, 21 (20 to 25) | 12, 22 (19 to 27) |
| Medium | 10, 21 (17 to 24) | 12, 21 (18 to 24) | 12, 23 (20 to 29) | 12, 25 (21 to 31) |
| Hard | 7, 23 (19 to 27) | 11, 25 (21 to 28) | 12, 26 (24 to 32) | 12, 28 (25 to 37) |
| Admiral | 8, 24 (18 to 26) | 5, 28 (23 to 32) | 6, 29 (25 to 36) | 6, 33 (28 to 40) |

- **What it says:** every level can be won with every number of players, and the island can win too. Below Admiral friends make it much easier.
- **What it does not say:** 12 matches are few. 6 of 12 can be a chance of a fourth or of three fourths. An Easy computer also plays badly by itself, so 6 of 12 there says little about a person.
- **Longer than planned:** the plan was 15 to 25 minutes. Alone that is so. Three or four on Hard and Admiral need 25 to 40, because the island goes from base to base.
- **Who does nothing** loses on Easy after 8 to 32 minutes (`IsleTests`).
- **Time of the rules:** at most 0.7 ms a tick on average with four matches at once. The longest single tick was 125 ms, also with four at once.
- **A bad network:** three programs with a fourth player led by a computer, 120 ms one way, up to 60 ms more, 10% lost; and two programs of which one crashes, comes back, and is then made to differ. Both ended alike on every machine (`TogetherTest village --isle=Medium`).

## Not proven

- **No person has played it.** Computers say whether a level can be won at all and how long it takes, not whether it is fun or whether one is surprised in a bad way.
- **No real graphics card.** Not one of our machines has one. The numbers of triangles and looks stay within [speed.md](speed.md), but nobody has measured frames on the M1 Pro.
- **With friends** it was played by programs over a bad network, also with everybody leaving and coming back in each act ([hunt.md](hunt.md)), not by people in two houses.
- The computers seldom go up on it with soldiers. How good that is for a person nobody knows.
