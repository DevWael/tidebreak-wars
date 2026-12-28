# The wild land

Once or twice in a match the land itself does something great. Everybody is told at the same moment, nobody dies who heeds it, and it leaves something behind.

| Map | What happens | What it leaves |
| --- | --- | --- |
| **Ember Island** | **A volcano wakes.** A thread of smoke, trembling ground, then fire, a tower of ash with lightning in it, glowing rocks, and a stream of lava that runs down a ridge and into the boiling sea | Black ground that no tide covers: a way around the ridge between two neighbours, with gold on it |
| **Northern Fjords** | **The side of a mountain falls.** Snow and pebbles run down again and again, then rock fills the sound in ten seconds, and a round wave runs away from it | A way over the sound that stays when the ice breaks, with gold on it. What was a way for ships is closed |
| **Coral Isles** | **A whirlwind.** The sea begins to turn. Then it stands there, 90 m high, and goes its way between the islands for a minute and a half | Gold from the bottom, on the reef between two neighbours |
| **Salt Coast** | **A wall of sand** goes over the whole land. It harms nobody. For half a minute who is in it sees 45% as far, and aircraft do 35% of their damage | Old gold that the wind has dug out between two neighbours |

![First signs](../design/shots/wild-volcano-1-smoke.jpg) ![The volcano wakes](../design/shots/wild-volcano-2-wakes.jpg) ![Lava runs into the sea](../design/shots/wild-volcano-3-sea.jpg) ![The new ground](../design/shots/wild-volcano-4-new-ground.jpg) ![A mountain falls](../design/shots/wild-rockfall.jpg) ![The new way](../design/shots/wild-rockfall-after.jpg) ![A whirlwind](../design/shots/wild-whirlwind.jpg) ![A wall of sand](../design/shots/wild-sand.jpg)

Amber Estuary, Great Delta and Storm Coast have none yet: four great ones are better than seven small ones.

## Rules

- **When.** The first begins between minute 8 and 12. A second one can follow at another place, at least five minutes later and never after minute 20. The seed decides.
- **Where.** Each map has three or four places, each between two neighbours. A match takes those that are about as far from the two nearest sides (at most 30% further for one than for the other). Two sides that sit far from each other often have none. Then two places happen that make up for each other, one nearer to each side. None comes nearer than 90 m to a start place, none covers a vent or a house, and all that burns or falls is inside of what the small map shows in red. Tests check that.
- **Told 75 seconds before,** to everybody. First the land shows it. The sign beside the tide clock says what comes and in how long, and then how long it lasts. A click looks there. The small map shows what is in danger in red. There is no message, no voice and no card.
- **Units step aside.** 40 seconds before, idle units of a person drive out of the danger and come back afterwards, as before a big weapon. Whoever has an order keeps it. Computers take everybody out who is not on his way out already, and gold trucks drive home. Aircraft leave the way of a whirlwind.
- **What it does to those who stay.** Lava takes 12% of the health in a second, falling rock 70%. A glowing rock is 260 hit points in 9 m. The wave takes up to 60% from vehicles on low ground and 30% from ships, and nothing from who stands high or behind a hill. The whirlwind takes 30% a second at its foot. All of it hits everybody in the same way and counts for nobody.
- **New ground** is ground like any other when it is over: one can drive and build on it. Until then nobody can enter it.
- **New gold lies loose.** A truck is full in a third of the time. It is a large field between two neighbours, so it is worth a fight. Only the sand leaves a small one.
- **The switch** is "Wild land" in the rules of the match, on for a new player. It is there on the four maps in a match with bases. Matches against waves, the daily challenge, missions and the war for the coast have none. With the switch off nothing at all is different: the fingerprint is the same as before.

## How it is made

| File | What it does |
| --- | --- |
| `src/Rules/WildPlan.cs` | What each map can do and where: streams, ways, gold. Written by hand |
| `src/Rules/WildClock.cs` | `Upheaval`: one event of one match, with all cells, times, heights and rocks. `WildClock`: which ones, by the seed. All of it is known when the match begins and never changes. A computer may only ask for `Known(tick)` |
| `src/Rules/Match.Wild.cs` | What happens in each tick: lava, rocks, the wave, the whirlwind, who steps aside, the gold |
| `src/Rules/Map.Wild.cs` | Cells that cannot be entered, and ground that becomes higher. Regions, retreat times and the map of blocks are made anew once, when it is over |
| `src/Rules/World.Sky.cs` | `IsInSand`: what the wall of sand leaves of sight |
| `game/WildView*.cs` | How it looks: one file for each of the others, the volcano in the first. All of it follows from the tick, so a loaded match and a replay show the same |
| `game/WildPuffs.cs`, `ash.gdshader` | Heavy clouds that roll: ash, steam, dust, sand, the hose of the whirlwind |
| `game/LavaModel.cs`, `lava.gdshader`, `slide.gdshader` | The new ground. A sheet that rises when its time comes |
| `game/surge.gdshader`, `whirl.gdshader`, `swirl.gdshader` | The round wave, the dark heart of the whirlwind, the foam around its foot |
| `game/Landscape.Wild.cs` | Gives the drawn land its new heights, and the old ones back for the next match |
| `game/Battle.Wild.cs`, `WildSign.cs`, `Minimap.Wild.cs` | Events, sound, birds and people who run; the sign; the small map |
| `tools/sounds/wild.py` | Makes the roll of the mountain and the blow out of numbers |
| `tests/Rules.Tests/WildTests.cs`, `game/SelfTest.Wild.cs` | Tests. Part `wild` of the self-test |

To look at one: `tools/look.sh FOLDER "2450,890,470,205,name" 1600x900 --map="Ember Island" --teams=1v1 --wake=0,90` wakes place 0 at second 90. In the game: `--wild`.

`dotnet run -c Release --project src/SpeedTest -- wild 12 Medium map="Ember Island" teams=2v2 threads=3` checks every place and plays 12 matches with it and without it. With 0 matches it only checks the places.

**A new map** needs a line in `WildPlan.Of` and three or four places. The heights along a line are the first thing to look at. The check says how far the gold is from both neighbours and whether the way is open at high water.

## Decided

- **The lava runs down a ridge that nobody can climb.** So it is seen from everywhere, and only its last part, on the shore, is dangerous for an army.
- **It fills a gap instead of cutting the land in two.** A way that opens makes a match richer. A wall in the middle of a front would make it longer.
- **The volcano is no single great mountain in the middle.** Each ridge of Ember Island can open, so nobody knows which one it will be, and the ground between two neighbours changes, not the ground of all.
- **The fjord to a harbour is never closed.** The two finest slopes of the Fjords stand over the only way out of a harbour. They stay up.
- **No voice.** The sign and the world say it. A volcano needs no announcer.
- **Computers like new gold more than old,** by half. Without that they never took it in nine matches.
- **The top of the whirlwind is thin,** so that one always sees what is under it.
- **The wall of sand harms nobody.** It is the moment to cross the salt unseen, or to leave.

## Measured

Matches of Medium computers, the same seeds with the switch on and off. "Longer" is the average difference of a pair with its standard error.

| Map | Pairs | Minutes with, without | Longer | Units lost to the land in a match | New gold taken |
| --- | --- | --- | --- | --- | --- |
| Ember Island, 1v1, seeds 201-214 | 14 | 25.9, 22.0 | **+3.9 ± 1.5** | 2.4 | 7,200 |
| Ember Island, 1v1, seeds 301-342 | 42 | 27.8, 26.9 | +0.9 ± 1.1, median 0 | 1.3, at most 6 | 7,100 |
| Northern Fjords, 1v1 | 14 | 29.8, 33.6 | -3.8 ± 3.0 | 0.2 | 6,000 |
| Coral Isles, 1v1 | 14 | 30.1, 34.7 | -4.6 ± 3.0 | 0.1 | 1,300 |
| Salt Coast, 2v2 | 20 | 27.8, 29.5 | -1.9 ± 1.7 | 0 | 8,600 |

- **Length.** The first 14 pairs on Ember Island said that matches get longer, so 42 more with new seeds were played, and they did not repeat it. All 56 together: about +1.7 ± 0.9. A small effect there is possible. Matches that were not over after 45 minutes count as 45.
- **Losses.** Of about 180 to 440 units lost in a match the land takes one or two, and no building in any of these matches.
- **Sides** win about as often as without: 17 to 24 against 16 to 23 on Ember Island. For the eight start places there are far too few matches to say anything.
- **Coral Isles:** the gold lies on the reef, where only low water lets trucks go. In 4 of 14 matches nobody took any.
- **Time.** One tick takes up to 0.22 s, once in each event, when the ground hardens and all ways are made anew.
- **Not measured:** other levels than Medium, 2v2 and larger on the first three maps with the rules of now, other speeds of the sea, and people.

In `wild`, take no more than about 20 matches at once: the tool keeps all of them in memory.
